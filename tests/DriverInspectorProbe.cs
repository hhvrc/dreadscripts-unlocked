using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEditor.Animations;

namespace DreadScripts.ControllerEditor
{
    // Only use in the disposable test project. Drive the multi-state driver controls.
    public sealed class DriverInspectorProbe : EditorWindow
    {
        private AnimatorController controller;
        private AnimatorState[] states;
        private StateMachineBehaviour[] drivers;
        private double next;
        private int step;
        private Rect local, add;

        private static readonly FieldInfo Partial = typeof(ControllerEditor).GetField("includePartialDrivers",
            BindingFlags.Static | BindingFlags.NonPublic);
        private bool previousPartial;
        private Action<int> complete;
        public static void Run() => Start(EditorApplication.Exit);
        public static void Start(Action<int> done)
        {
            var panel = CreateInstance<DriverInspectorProbe>();
            panel.complete = done;
            var c = panel.controller = AnimatorController.CreateAnimatorControllerAtPath(
                AssetDatabase.GenerateUniqueAssetPath("Assets/DriverInspector.controller"));
            c.AddParameter("Hat", AnimatorControllerParameterType.Bool);
            var graph = c.layers[0].stateMachine;
            panel.states = new[] { graph.AddState("A"), graph.AddState("B") };
            ControllerEditor.AppendDriverParameter(panel.states, c);
            panel.drivers = panel.states.Select(s => s.behaviours.Single()).ToArray();
            for (int i = 0; i < 2; i++)
            {
                using var so = new SerializedObject(panel.drivers[i]);
                so.FindProperty("localOnly").boolValue = i == 0;
                var entry = so.FindProperty("parameters").GetArrayElementAtIndex(0);
                entry.isExpanded = true;
                var mode = entry.FindPropertyRelative("type");
                mode.enumValueIndex = Array.IndexOf(mode.enumNames, "Random");
                entry.FindPropertyRelative("chance").floatValue = i == 0 ? .25f : .75f;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            panel.previousPartial = (bool)Partial.GetValue(null);
            Partial.SetValue(null, false);
            panel.ShowUtility();
            panel.position = new Rect(150, 200, 520, 600);
            panel.Focus();
            panel.next = EditorApplication.timeSinceStartup + 2;
            EditorApplication.update += panel.Tick;
        }

        private void OnGUI()
        {
            if (drivers != null) ControllerEditor.DrawDriverControls(drivers, states, controller);
        }

        private void Verify(bool first, bool second, int count)
        {
            for (int i = 0; i < 2; i++)
            {
                using var so = new SerializedObject(drivers[i]);
                if (so.FindProperty("parameters").GetArrayElementAtIndex(0).FindPropertyRelative("chance").floatValue != (i == 0 ? .25f : .75f))
                    throw new Exception("Mixed chance changed during unrelated edit");
                if (so.FindProperty("localOnly").boolValue != (i == 0 ? first : second) ||
                    so.FindProperty("parameters").arraySize != count)
                    throw new Exception($"Driver {i} mismatch at step {step}");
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

        private void Click(Rect rect)
        {
            foreach (var kind in new[] { EventType.MouseDown, EventType.MouseUp })
                SendEvent(new Event { type = kind, mousePosition = rect.center, button = 0, clickCount = 1 });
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
                        Click(Find("Include unmatched and repeated entries"));
                        Repaint();
                        return;
                    case 2:
                        Verify(true, false, 1);
                        Find("Chance (%)");
                        local = Find("Local Only");
                        add = Find("Add Parameter");
                        Click(local);
                        return;
                    case 3:
                        Verify(true, true, 1);
                        Click(local);
                        return;
                    case 4:
                        Verify(false, false, 1);
                        Click(add);
                        Repaint();
                        return;
                    case 5:
                        Verify(false, false, 2);
                        Click(Find("-"));
                        return;
                    case 6:
                        Verify(false, false, 1);
                        Undo.PerformUndo();
                        return;
                    case 7:
                        Verify(false, false, 2);
                        Undo.PerformUndo();
                        return;
                    default:
                        Verify(false, false, 1);
                        Debug.Log("Driver inspector Local Only, add, remove and Undo passed");
                        Finish(0);
                        break;
                }
            }
            catch (Exception error) { Debug.LogException(error); Finish(1); }
        }

        private void Finish(int result)
        {
            EditorApplication.update -= Tick;
            Debugger("StopDebugging");
            Partial.SetValue(null, previousPartial);
            drivers = null;
            if (controller) AssetDatabase.DeleteAsset(AssetDatabase.GetAssetPath(controller));
            var done = complete;
            Close();
            done(result);
        }
    }
}
