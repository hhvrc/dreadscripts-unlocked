using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using VRC.SDK3.Dynamics.PhysBone.Components;

namespace DreadScripts.ControllerEditor
{
    // Only use in the disposable test project. Drive the registered multi-object inspector.
    public sealed class ShapeInspectorProbe : EditorWindow
    {
        private Editor inspector;
        private VRCPhysBoneCollider first, second;
        private double next;
        private int step;
        private Rect self;

        public static void Run()
        {
            var panel = CreateInstance<ShapeInspectorProbe>();
            panel.first = new GameObject("A").AddComponent<VRCPhysBoneCollider>();
            panel.second = new GameObject("B").AddComponent<VRCPhysBoneCollider>();
            panel.second.insideBounds = true;
            panel.inspector = Editor.CreateEditor(new UnityEngine.Object[] { panel.first, panel.second });
            panel.ShowUtility();
            panel.position = new Rect(150, 200, 520, 600);
            panel.Focus();
            panel.next = EditorApplication.timeSinceStartup + 2;
            EditorApplication.update += panel.Tick;
        }

        private void OnGUI()
        {
            if (inspector) inspector.OnInspectorGUI();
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
                        if (first.insideBounds || !second.insideBounds) throw new Exception("Repaint overwrote mixed bounds");
                        self = Find("S");
                        Click(Find("Mixed Bounds"));
                        return;
                    case 2:
                        if (!first.insideBounds || !second.insideBounds) throw new Exception("Mixed bounds click failed");
                        Undo.PerformUndo();
                        return;
                    case 3:
                        if (first.insideBounds || !second.insideBounds) throw new Exception("Bounds Undo failed");
                        Click(self);
                        return;
                    case 4:
                        if (first.rootTransform != first.transform || second.rootTransform != second.transform)
                            throw new Exception("Root button failed");
                        Undo.PerformUndo();
                        return;
                    default:
                        if (first.rootTransform || second.rootTransform) throw new Exception("Root Undo failed");
                        Debugger("StopDebugging");
                        EditorApplication.update -= Tick;
                        Debug.Log("Mixed bounds and Set to Self inspector clicks passed");
                        EditorApplication.Exit(0);
                        break;
                }
            }
            catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
        }
    }
}
