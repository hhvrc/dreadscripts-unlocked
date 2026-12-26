using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEditor.Animations;

namespace DreadScripts.ControllerEditor
{
    // Exercise the same picker used by both From Animator mask commands.
    public static class MaskAnimatorProbe
    {
        static QuickInputWindow picker;
        static Animator animator;
        static int step, calls;
        static double next;

        public static void Run()
        {
            animator = new GameObject("Mask source").AddComponent<Animator>();
            ControllerEditorWindow.targetAnimator = animator;
            ControllerEditorWindow.alwaysUseTargetAnimator = false;
            next = EditorApplication.timeSinceStartup + 2;
            EditorApplication.update += Tick;
        }

        static void Pick()
        {
            ControllerEditor.PickMaskAnimator(new Vector2(200, 240), root =>
            {
                if (root != animator.transform) throw new Exception("Wrong mask animator");
                calls++;
            });
        }

        static void Observe()
        {
            picker = Resources.FindObjectsOfTypeAll<QuickInputWindow>().Single();
            Debugger("DebugWindow", typeof(EditorWindow).GetField("m_Parent", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(picker));
            picker.Repaint();
        }

        private static void Debugger(string method, params object[] args)
        {
            typeof(EditorWindow).Assembly.GetType("UnityEditor.GUIViewDebuggerHelper")
                .GetMethod(method, BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, args);
        }

        private static Rect Find(string label, bool visible = true)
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

        private static void Click(Rect rect)
        {
            foreach (var kind in new[] { EventType.MouseDown, EventType.MouseUp })
                picker.SendEvent(new Event { type = kind, mousePosition = rect.center, button = 0, clickCount = 1 });
        }

        static void Tick()
        {
            if (EditorApplication.timeSinceStartup < next) return;
            next = EditorApplication.timeSinceStartup + .55;
            try
            {
                switch (step++)
                {
                    case 0: Pick(); return;
                    case 1: Observe(); return;
                    case 2:
                        Find("Target Animator");
                        Find("Use Once");
                        Find("Always Use");
                        picker.SetValue(0, null);
                        picker.Repaint();
                        return;
                    case 3:
                        if (picker.canConfirm) throw new Exception("Missing animator accepted");
                        picker.SetValue(0, animator);
                        picker.Repaint();
                        return;
                    case 4:
                        Click(Find("Confirm"));
                        Debugger("StopDebugging");
                        return;
                    case 5:
                        if (calls != 1 || ControllerEditorWindow.alwaysUseTargetAnimator) throw new Exception("Use Once failed");
                        Pick();
                        return;
                    case 6: Observe(); return;
                    case 7:
                        var label = Find("Always Use");
                        Click(new Rect(label.xMax + 5, label.center.y, 1, 1));
                        return;
                    case 8:
                        Click(Find("Confirm"));
                        Debugger("StopDebugging");
                        return;
                    default:
                        if (calls != 2 || !ControllerEditorWindow.alwaysUseTargetAnimator) throw new Exception("Always Use failed");
                        Pick();
                        if (calls != 3) throw new Exception("Remembered animator prompted again");
                        EditorApplication.update -= Tick;
                        UnityEngine.Object.DestroyImmediate(animator.gameObject);
                        Debug.Log("Mask target validation, Use Once and Always Use passed");
                        EditorApplication.Exit(0);
                        break;
                }
            }
            catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
        }
    }
}
