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
    public sealed class DriverCopyProbe : EditorWindow
    {
        private AnimatorController controller;
        private AnimatorState[] states;
        private StateMachineBehaviour[] drivers;
        private double next;
        private int step;

        private Action<int> complete;
        public static void Run() => Start(EditorApplication.Exit);
        public static void Start(Action<int> done)
        {
            var panel = CreateInstance<DriverCopyProbe>();
            panel.complete = done;
            var c = panel.controller = AnimatorController.CreateAnimatorControllerAtPath(
                AssetDatabase.GenerateUniqueAssetPath("Assets/DriverInspector.controller"));
            c.AddParameter("Speed", AnimatorControllerParameterType.Float);
            c.AddParameter("Weight", AnimatorControllerParameterType.Float);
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
                mode.enumValueIndex = Array.IndexOf(mode.enumNames, "Copy");
                entry.FindPropertyRelative("source").stringValue = "Weight";
                entry.FindPropertyRelative("convertRange").boolValue = false;
                entry.FindPropertyRelative("sourceMin").floatValue = -1;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            panel.ShowUtility();
            panel.position = new Rect(150, 200, 290, 600);
            panel.Focus();
            panel.next = EditorApplication.timeSinceStartup + 2;
            EditorApplication.update += panel.Tick;
        }

        private void OnGUI()
        {
            if (drivers != null) ControllerEditor.DrawDriverControls(drivers, states, controller);
        }

        private void Verify(bool convert, float min)
        {
            foreach (var driver in drivers)
            {
                using var so = new SerializedObject(driver);
                var entry = so.FindProperty("parameters").GetArrayElementAtIndex(0);
                if (entry.FindPropertyRelative("convertRange").boolValue != convert ||
                    entry.FindPropertyRelative("sourceMin").floatValue != min ||
                    entry.FindPropertyRelative("source").stringValue != "Weight" ||
                    entry.FindPropertyRelative("name").stringValue != "Speed")
                    throw new Exception("Copy mismatch at step " + step);
            }
        }

        private static void Debugger(string method, params object[] args)
        {
            typeof(EditorWindow).Assembly.GetType("UnityEditor.GUIViewDebuggerHelper")
                .GetMethod(method, BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, args);
        }

        private Rect Find(string label, bool visible = true)
        {
            var type = typeof(EditorWindow).Assembly.GetType("UnityEditor.IMGUIDrawInstruction");
            var rows = (IList)Activator.CreateInstance(typeof(System.Collections.Generic.List<>).MakeGenericType(type));
            Debugger("GetDrawInstructions", rows);
            var row = rows.Cast<object>().FirstOrDefault(r => (type.GetField("usedGUIContent").GetValue(r) as GUIContent)?.text == label);
            if (!visible && row == null) return default;
            if (!visible) throw new Exception("Unexpected control " + label);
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
                        Verify(false, -1);
                        Find("Source");
                        Find("Destination");
                        Find("Value", false);
                        Find("Source Min", false);
                        var toggle = Find("Convert Range");
                        Click(new Rect(toggle.xMax + 5, toggle.center.y, 1, 1));
                        Repaint();
                        return;
                    case 2:
                        Verify(true, -1);
                        Find("Dest Max");
                        var min = Find("Source Min");
                        if (min.xMax > position.width - 35) throw new Exception("No room for narrow numeric field");
                        Click(new Rect(position.width - 32, min.center.y, 1, 1));
                        SendEvent(Event.KeyboardEvent("^a"));
                        SendEvent(new Event { type = EventType.KeyDown, character = '2' });
                        SendEvent(Event.KeyboardEvent("return"));
                        return;
                    case 3:
                        Verify(true, 2);
                        Undo.PerformUndo();
                        return;
                    default:
                        Verify(true, -1);
                        Debug.Log("Narrow Copy inspector range, source minimum and Undo passed");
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
            drivers = null;
            if (controller) AssetDatabase.DeleteAsset(AssetDatabase.GetAssetPath(controller));
            var done = complete;
            Close();
            done(result);
        }
    }
}
