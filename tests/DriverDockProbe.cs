using System;
using HarmonyLib;
using System.Collections;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEditor.Animations;

namespace DreadScripts.ControllerEditor
{
    // Only use in the disposable test project. Drive the multi-state driver controls.
    public sealed class DriverDockProbe : EditorWindow
    {
        private AnimatorController controller;
        private AnimatorState[] states;
        private StateMachineBehaviour[] drivers;
        private double next;
        private int step;

        public static void Run()
        {
            foreach (var old in Resources.FindObjectsOfTypeAll<DriverDockProbe>()) old.Close();
            var panel = GetWindow<DriverDockProbe>("Driver Dock", true,
                typeof(EditorWindow).Assembly.GetType("UnityEditor.InspectorWindow"));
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
                entry.FindPropertyRelative("value").floatValue = .25f;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            panel.Focus();
            panel.next = EditorApplication.timeSinceStartup + 2;
            EditorApplication.update += panel.Tick;
        }

        private void OnGUI()
        {
            if (drivers != null) ControllerEditor.DrawDriverControls(drivers, states, controller);
        }

        private float narrow, originalWidth;

        private void Verify(bool local)
        {
            Debug.Log($"Dock step {step} width={position.width} docked={docked}");
            foreach (var driver in drivers)
            {
                using var so = new SerializedObject(driver);
                var entry = so.FindProperty("parameters").GetArrayElementAtIndex(0);
                if (entry.FindPropertyRelative("value").floatValue != .25f ||
                    so.FindProperty("localOnly").boolValue != local)
                    throw new Exception("Docked edit mismatch at step " + step);
            }
        }

        // Resize the actual horizontal split that contains the tab, leaving other splits alone.
        private void ResizeDock(float delta)
        {
            object child = AccessTools.Field(typeof(EditorWindow), "m_Parent").GetValue(this);
            while (child != null)
            {
                var parent = AccessTools.Property(child.GetType(), "parent").GetValue(child);
                if (parent == null) break;
                var type = parent.GetType();
                if (type.Name == "SplitView" && !(bool)AccessTools.Field(type, "vertical").GetValue(parent))
                {
                    var children = (Array)AccessTools.Property(type, "children").GetValue(parent);
                    int index = Array.IndexOf(children, child);
                    if (children.Length > 1 && index >= 0)
                    {
                        AccessTools.Method(type, "SetupSplitter").Invoke(parent, null);
                        var state = AccessTools.Field(type, "splitState").GetValue(parent);
                        bool right = index + 1 < children.Length;
                        AccessTools.Method(state.GetType(), "DoSplitter").Invoke(state,
                            new object[] { right ? index : index - 1, right ? index + 1 : index, right ? delta : -delta });
                        AccessTools.Method(state.GetType(), "RealToRelativeSizes").Invoke(state, null);
                        AccessTools.Method(type, "SetupRectsFromSplitter").Invoke(parent, null);
                        return;
                    }
                }
                child = parent;
            }
            throw new Exception("No horizontal dock split");
        }

        private void Observe()
        {
            Debugger("DebugWindow", typeof(EditorWindow).GetField("m_Parent", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(this));
            Repaint();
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
                        originalWidth = position.width;
                        ResizeDock(320 - originalWidth);
                        return;
                    case 1:
                        Debug.Log($"Initial dock width={position.width} docked={docked}");
                        if (!docked) throw new Exception("Expected a docked inspector tab");
                        narrow = position.width;
                        Observe();
                        return;
                    case 2:
                        Find("Parameter");
                        Click(Find("Local Only"));
                        return;
                    case 3:
                        Verify(true);
                        Debugger("StopDebugging");
                        ResizeDock(200);
                        return;
                    case 4:
                        Observe();
                        return;
                    case 5:
                        Verify(true);
                        if (position.width <= narrow) throw new Exception("Tab did not grow");
                        Find("Parameter", false);
                        Find("Value");
                        Click(Find("Local Only"));
                        return;
                    case 6:
                        Verify(false);
                        Debugger("StopDebugging");
                        ResizeDock(narrow - position.width);
                        return;
                    case 7:
                        Observe();
                        return;
                    default:
                        Verify(false);
                        Find("Parameter");
                        if (!docked || Mathf.Abs(position.width - narrow) > 3) throw new Exception("Dock width not restored");
                        Debugger("StopDebugging");
                        EditorApplication.update -= Tick;
                        drivers = null;
                        AssetDatabase.DeleteAsset(AssetDatabase.GetAssetPath(controller));
                        Debug.Log("Docked driver narrow, widen and restore passed");
                        ResizeDock(originalWidth - position.width);
                        Close();
                        EditorApplication.Exit(0);
                        break;
                }
            }
            catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
        }
    }
}
