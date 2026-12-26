#if UNITY_EDITOR_WIN
using System;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using DreadScripts.Common;
using HarmonyLib;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace DreadScripts.ControllerEditor
{
    // Disposable project only. Locate the nodes during repaint so clicks follow Unity's zoom and pan.
    public static class NodeInteractionProbe
    {
        private static EditorWindow window;
        private static AnimatorController controller;
        private static AnimatorStateMachine graph;
        private static Vector2 source, target, plus, row, correction;
        private static UnityEngine.Object[] payload;

        // Keep the drag inside the test editor. Unity normally hands control to a native
        // mouse loop here, which cannot be driven by EditorWindow.SendEvent.
        private static bool CaptureDrag()
        {
            if (!DragAndDrop.objectReferences.Contains(child)) return true;
            payload = DragAndDrop.objectReferences;
            return false;
        }
        private static GameObject root, child;
        private static EditorWindow hierarchy;
        private static string clipName;
        private static volatile bool answered;
        private static volatile bool running;
        private static double next;
        private static int step;
        private static string path;

        public static void Run()
        {
            SettingsPersistence.suppressSave = true;
            clipName = "NodeProbe" + Guid.NewGuid().ToString("N");
            EditorSettings.Instance.lastAnimationPath.Value = "Assets";
            EditorSettings.Instance.lastAnimationName.Value = clipName;
            EditorSettings.Instance.saveFolder.Value = "Assets";
            EditorSettings.Instance.advancedQuickToggle.value = false;
            root = new GameObject("Drop fixture");
            root.AddComponent<Animator>();
            child = new GameObject("Hat");
            child.transform.SetParent(root.transform);
            child.AddComponent<MeshRenderer>();
            child.AddComponent<Light>();
            Selection.activeGameObject = child;
            hierarchy = EditorWindow.GetWindow(Type.GetType("UnityEditor.SceneHierarchyWindow, UnityEditor", true));
            hierarchy.position = new Rect(-2500, 600, 320, 600);
            EditorApplication.hierarchyWindowItemOnGUI += MeasureRow;
            new Harmony("tests.animator.drag").Patch(AccessTools.Method(typeof(DragAndDrop), "StartDrag"),
                prefix: new HarmonyMethod(typeof(NodeInteractionProbe), nameof(CaptureDrag)));
            path = AssetDatabase.GenerateUniqueAssetPath("Assets/AnimatorGestures.controller");
            controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            graph = controller.layers[0].stateMachine;
            var a = graph.AddState("A", new Vector3(250, 120));
            var b = graph.AddState("B", new Vector3(250, 240));
            a.AddTransition(b);
            var node = Type.GetType("UnityEditor.Graphs.AnimationStateMachine.StateNode, UnityEditor.Graphs", true);
            new Harmony("tests.animator.gestures").Patch(AccessTools.Method(node, "NodeUI"),
                postfix: new HarmonyMethod(typeof(NodeInteractionProbe), nameof(Measure)));
            window = EditorWindow.GetWindow(Type.GetType("UnityEditor.Graphs.AnimatorControllerTool, UnityEditor.Graphs"));
            window.position = new Rect(-2150, 600, 950, 770);
            AccessTools.Property(window.GetType(), "animatorController").SetValue(window, controller);
            step = 0;
            window.Focus();
            next = EditorApplication.timeSinceStartup + 3;
            EditorApplication.update += Tick;
        }

        private static void Measure(UnityEditor.Graphs.Node __instance)
        {
            if (Event.current.type != EventType.Repaint || !window || !graph) return;
            var state = new AnimatorGraphReflection.GraphNodeRef(__instance).state;
            var center = GUIUtility.GUIToScreenPoint(__instance.position.size * .5f) - window.position.position;
            if (state == graph.states[0].state)
            {
                source = center;
                plus = GUIUtility.GUIToScreenPoint(new Vector2(6, 6)) - window.position.position;
            }
            if (state == graph.states[1].state) target = center;
        }

        private static void Click(Vector2 point, int count, bool ctrl, EditorWindow receiver = null)
        {
            foreach (var type in new[] { EventType.MouseDown, EventType.MouseUp })
                (receiver ?? window).SendEvent(new Event { type = type, button = 0, clickCount = count, control = ctrl, mousePosition = point });
        }


        private static void MeasureRow(int id, Rect rect)
        {
            if (!child || id != child.GetInstanceID()) return;
            if (Event.current.type == EventType.Repaint)
                row = GUIUtility.GUIToScreenPoint(rect.center) - hierarchy.position.position;
            if (Event.current.rawType == EventType.MouseMove || Event.current.rawType == EventType.MouseDown ||
                Event.current.rawType == EventType.MouseDrag)
            {
                if (Event.current.rawType == EventType.MouseMove) correction = rect.center - Event.current.mousePosition;
                Debug.Log($"Hierarchy {Event.current.rawType} at {Event.current.mousePosition} rect={rect} correction={correction}");
            }
        }

        // Only answer this disposable editor's own dialog. The suggested filename is a fresh GUID.
        private delegate bool Visitor(IntPtr hwnd, IntPtr data);
        [DllImport("user32.dll")] private static extern bool EnumWindows(Visitor callback, IntPtr data);
        [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint pid);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetWindowText(IntPtr hwnd, System.Text.StringBuilder title, int size);
        [DllImport("user32.dll")] private static extern bool PostMessage(IntPtr hwnd, int message, IntPtr param, IntPtr data);

        private static void ChooseClip(bool save)
        {
            int process = System.Diagnostics.Process.GetCurrentProcess().Id;
            answered = false;
            running = true;
            var thread = new Thread(() =>
            {
                for (int attempt = 0; attempt < 200 && running; ++attempt)
                {
                    Thread.Sleep(100);
                    EnumWindows((h, _) =>
                    {
                        GetWindowThreadProcessId(h, out var pid);
                        if (pid != process) return true;
                        var title = new System.Text.StringBuilder(256);
                        GetWindowText(h, title, title.Capacity);
                        if (title.ToString() != "New Animation Path") return true;
                        Thread.Sleep(350);
                        if (running) answered = PostMessage(h, 0x111, new IntPtr(save ? 1 : 2), IntPtr.Zero);
                        return false;
                    }, IntPtr.Zero);
                    if (answered) return;
                }
            }) { IsBackground = true };
            thread.Start();
            try { Click(plus, 1, false); }
            finally { running = false; thread.Join(1000); }
            if (!answered) throw new Exception("Did not reach the save panel at " + plus);
        }

        private static void Tick()
        {
            if (EditorApplication.timeSinceStartup < next) return;
            next = EditorApplication.timeSinceStartup + .65;
            try
            {
                Debug.Log("Node interaction step " + step + " row=" + row + " plus=" + plus);
                switch (step++)
                {
                    case 0:
                        AccessTools.Method(window.GetType(), "FrameAutofit").Invoke(window, null);
                        EditorGUIUtility.PingObject(child);
                        hierarchy.Repaint();
                        return;
                    case 1:
                        ChooseClip(false);
                        if (graph.states[0].state.motion) throw new Exception("Cancel assigned a clip");
                        return;
                    case 2:
                        ChooseClip(true);
                        if (AssetDatabase.GetAssetPath(graph.states[0].state.motion) != "Assets/" + clipName + ".anim")
                            throw new Exception("Unexpected saved animation path");
                        Debug.Log("Native quick clip cancel and save passed");
                        return;
                    case 3:
                        if (row == Vector2.zero) throw new Exception("Missing hierarchy row");
                        hierarchy.Focus();
                        hierarchy.SendEvent(new Event { type = EventType.MouseMove, mousePosition = row });
                        row += correction;
                        hierarchy.SendEvent(new Event { type = EventType.MouseDown, button = 0, clickCount = 1, mousePosition = row });
                        hierarchy.SendEvent(new Event { type = EventType.MouseDrag, button = 0, mousePosition = row + Vector2.right * 30, delta = Vector2.right * 30 });
                        if (payload == null) throw new Exception("Hierarchy did not initiate a drag");
                        DragAndDrop.objectReferences = payload;
                        foreach (var type in new[] { EventType.DragUpdated, EventType.DragPerform })
                            window.SendEvent(new Event { type = type, mousePosition = target });
                        return;
                    case 4:
                        var simple = Resources.FindObjectsOfTypeAll<QuickToggleWindow>().Single();
                        simple.position = new Rect(simple.position.position, new Vector2(390, 205));
                        simple.Focus();
                        simple.Repaint();
                        return;
                    case 5:
                        var pickerOwner = Resources.FindObjectsOfTypeAll<QuickToggleWindow>().Single();
                        Click(new Vector2(275, 60), 1, false, pickerOwner);
                        return;
                    case 6:
                        var picker = EditorWindow.focusedWindow;
                        if (!(picker is PopupWindow)) throw new Exception("Target picker did not open");
                        Debug.Log("Target picker opened at " + picker.position);
                        Click(new Vector2(70, 93), 1, false, picker);
                        return;
                    case 7:
                        var panel = Resources.FindObjectsOfTypeAll<QuickToggleWindow>().Single();
                        var items = (System.Collections.Generic.List<ComponentQueue>)AccessTools.Field(typeof(QuickToggleWindow), "targets").GetValue(panel);
                        var item = items.Single();
                        if (item.target != child.GetComponent<MeshRenderer>())
                            throw new Exception("Target picker selected " + item.target);
                        panel.Focus();
                        foreach (int direction in new[] { 1, -1, 1 })
                        {
                            panel.SendEvent(new Event { type = EventType.ScrollWheel, mousePosition = new Vector2(105, 60), delta = Vector2.up * direction });
                            if (item.target != (direction < 0 ? (UnityEngine.Object)child.GetComponent<MeshRenderer>() : child))
                                throw new Exception("Quick Toggle wheel selected " + item.target);
                        }
                        Click(new Vector2(319, 60), 1, false, panel);
                        if (item.IsOn) throw new Exception("On button did not switch to Off");
                        Click(new Vector2(352, 39), 1, false, panel);
                        if (!EditorSettings.Instance.advancedQuickToggle.value) throw new Exception("Mode button did not switch to Advanced");
                        panel.Repaint();
                        return;
                    case 8:
                        var toggle = Resources.FindObjectsOfTypeAll<QuickToggleWindow>().Single();
                        Click(new Vector2(194, 193), 1, false, toggle);
                        var motion = graph.states[1].state.motion as AnimationClip;
                        if (!motion || !AssetDatabase.GetAssetPath(motion).StartsWith("Assets/Animation Clips/" + controller.name + "/"))
                            throw new Exception("Quick Toggle clip was not filed under its controller");
                        var binding = AnimationUtility.GetCurveBindings(motion).Single();
                        if (binding.path != "Hat" || binding.propertyName != "m_IsActive") throw new Exception("Wrong dropped object");
                        if (AnimationUtility.GetEditorCurve(motion, binding).keys.Any(key => key.value != 0))
                            throw new Exception("Off value was lost on mode change");
                        Debug.Log("Quick Toggle wheel, Off, Advanced and Confirm passed");
                        Debug.Log("Hierarchy drag to Animator Quick Toggle passed");
                        AssetDatabase.DeleteAsset(AssetDatabase.GetAssetPath(motion));
                        AssetDatabase.DeleteAsset("Assets/" + clipName + ".anim");
                        AssetDatabase.DeleteAsset(path);
                        UnityEngine.Object.DestroyImmediate(root);
                        EditorApplication.Exit(0);
                        break;
                }
            }
            catch (Exception error)
            {
                Debug.LogException(error);
                EditorApplication.Exit(1);
            }
        }
    }
}
#endif
