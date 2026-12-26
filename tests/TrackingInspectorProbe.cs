using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEditor.Animations;

namespace DreadScripts.ControllerEditor
{
    // Only use in the disposable test project. Drive the multi-state tracking controls.
    public sealed class TrackingInspectorProbe : EditorWindow
    {
        private AnimatorController controller;
        private AnimatorState[] states;
        private MethodInfo draw;
        private Type trackingType;
        private bool original;
        private double next;
        private int step;

        public static void Run()
        {
            var panel = CreateInstance<TrackingInspectorProbe>();
            panel.controller = AnimatorController.CreateAnimatorControllerAtPath(
                AssetDatabase.GenerateUniqueAssetPath("Assets/TrackingInspector.controller"));
            var graph = panel.controller.layers[0].stateMachine;
            panel.states = new[] { graph.AddState("A"), graph.AddState("B") };
            const BindingFlags flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            panel.trackingType = TypeCache.GetTypesDerivedFrom<StateMachineBehaviour>()
                .Single(t => t.Name == "VRCAnimatorTrackingControl");
            for (int i = 0; i < 2; i++) panel.states[0].AddStateMachineBehaviour(panel.trackingType);
            var editor = AppDomain.CurrentDomain.GetAssemblies().Select(a =>
                a.GetType("DreadScripts.ControllerEditor.ControllerEditor")).First(t => t != null);
            panel.original = editor.GetMethod("CloneVisitor", flags) != null;
            panel.draw = editor.GetMethod(panel.original ? "CloneVisitor" : "DrawBehaviours", flags);
            foreach (var field in editor.GetFields(flags).Where(f => !f.IsInitOnly))
                if (field.FieldType == typeof(System.Collections.Generic.List<AnimatorState>))
                    field.SetValue(null, panel.states.ToList());
            Selection.objects = panel.states;
            if (panel.original) editor.GetMethod("MoveAnnotation", flags).Invoke(null, null);
            panel.ShowUtility();
            panel.position = new Rect(150, 200, 520, 600);
            panel.Focus();
            panel.next = EditorApplication.timeSinceStartup + 2;
            EditorApplication.update += panel.Tick;
        }

        private void OnGUI()
        {
            if (states == null) return;
            try { draw.Invoke(null, original ? null : new object[] { trackingType }); }
            catch (TargetInvocationException error) when (error.InnerException is ExitGUIException)
            {
                throw error.InnerException;
            }
        }

        private void Verify(int head, int rest)
        {
            if (states[0].behaviours.Length != 2 || states[1].behaviours.Length != 1)
                throw new Exception($"Step {step} tracking counts {states[0].behaviours.Length}, {states[1].behaviours.Length}");
            foreach (var target in states.SelectMany(s => s.behaviours))
            {
                using var so = new SerializedObject(target);
                var prop = so.GetIterator();
                int checkedFields = 0;
                while (prop.NextVisible(true))
                {
                    if (!prop.name.StartsWith("tracking") || prop.propertyType != SerializedPropertyType.Enum) continue;
                    if (prop.enumValueIndex != (prop.name == "trackingHead" ? head : rest))
                        throw new Exception($"Step {step} {prop.name} got {prop.enumValueIndex}");
                    checkedFields++;
                }
                if (checkedFields != 10) throw new Exception("Unexpected tracking field count " + checkedFields);
            }
        }

        private static void Debugger(string method, params object[] args)
        {
            typeof(EditorWindow).Assembly.GetType("UnityEditor.GUIViewDebuggerHelper")
                .GetMethod(method, BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, args);
        }

        private Rect Find(string label)
        {
            var type = typeof(EditorWindow).Assembly.GetType("UnityEditor.IMGUIDrawInstruction");
            var rows = (IList)Activator.CreateInstance(typeof(System.Collections.Generic.List<>).MakeGenericType(type));
            Debugger("GetDrawInstructions", rows);
            var row = rows.Cast<object>().FirstOrDefault(r => (type.GetField("usedGUIContent").GetValue(r) as GUIContent)?.text == label);
            if (row == null) throw new Exception("Missing inspector control " + label);
            return (Rect)type.GetField("rect").GetValue(row);
        }

        private void Click(Rect rect, int button = 0)
        {
            foreach (var kind in new[] { EventType.MouseDown, EventType.MouseUp })
                SendEvent(new Event { type = kind, mousePosition = rect.center, button = button, clickCount = 1 });
        }

        private void Tick()
        {
            if (EditorApplication.timeSinceStartup < next) return;
            next = EditorApplication.timeSinceStartup + .6;
            try
            {
                switch (step++)
                {
                    case 0:
                        Debugger("DebugWindow", typeof(EditorWindow).GetField("m_Parent", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(this));
                        Repaint();
                        return;
                    case 1:
                        Click(Find("Add Tracking to Selected States"));
                        Repaint();
                        return;
                    case 2:
                        Verify(0, 0);
                        Click(Find("All"));
                        return;
                    case 3:
                        Verify(1, 1);
                        Click(Find("Head"), 1);
                        return;
                    case 4:
                        Verify(2, 1);
                        Undo.PerformUndo();
                        return;
                    case 5:
                        Verify(1, 1);
                        Undo.PerformUndo();
                        return;
                    case 6:
                        Verify(0, 0);
                        Debug.Log("Tracking fields All, right-click and Undo passed");
                        if (!original) Undo.PerformUndo();
                        return;
                    default:
                        if (!original && (states[1].behaviours.Length != 0 || states[0].behaviours.Length != 2))
                            throw new Exception("Undo of tracking creation failed");
                        Debugger("StopDebugging");
                        EditorApplication.update -= Tick;
                        states = null;
                        AssetDatabase.DeleteAsset(AssetDatabase.GetAssetPath(controller));
                        if (!original) Debug.Log("Tracking inspector missing, All, right-click and Undo passed");
                        EditorApplication.Exit(0);
                        break;
                }
            }
            catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
        }
    }
}
