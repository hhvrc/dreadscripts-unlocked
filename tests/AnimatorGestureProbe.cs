using System;
using System.Linq;
using HarmonyLib;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace DreadScripts.ControllerEditor
{
    // Disposable project only. Locate the nodes during repaint so clicks follow Unity's zoom and pan.
    public static class AnimatorGestureProbe
    {
        private static EditorWindow window;
        private static AnimatorController controller;
        private static AnimatorStateMachine graph;
        private static Vector2 source, target;
        private static double next;
        private static int step;
        private static string path;
        private static AnimationClip first, second;
        private static GameObject dropped;
        private static AnimationWindow animation;

        static Action<int> complete;

        public static void Run() => Start(EditorApplication.Exit);
        public static void Start(Action<int> done, bool switchClips = false)
        {
            if (switchClips && Resources.FindObjectsOfTypeAll<AnimationWindow>().Any())
                throw new InvalidOperationException("Close Animation before the clip switch test");
            if (Resources.FindObjectsOfTypeAll<QuickToggleWindow>().Any())
                throw new InvalidOperationException("Close any open Quick Toggle before the gesture test");
            complete = done;
            source = target = default;
            path = AssetDatabase.GenerateUniqueAssetPath("Assets/AnimatorGestures.controller");
            controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            graph = controller.layers[0].stateMachine;
            var a = graph.AddState("A", new Vector3(250, 120));
            var b = graph.AddState("B", new Vector3(250, 240));
            a.AddTransition(b);
            var node = Type.GetType("UnityEditor.Graphs.AnimationStateMachine.StateNode, UnityEditor.Graphs", true);
            new Harmony("tests.animator.gestures").Patch(AccessTools.Method(node, "NodeUI"),
                postfix: new HarmonyMethod(typeof(AnimatorGestureProbe), nameof(Measure)));
            window = EditorWindow.GetWindow(Type.GetType("UnityEditor.Graphs.AnimatorControllerTool, UnityEditor.Graphs"));
            window.position = new Rect(-2150, 600, 950, 770);
            AccessTools.Property(window.GetType(), "animatorController").SetValue(window, controller);
            first = new AnimationClip { name = "First" };
            second = new AnimationClip { name = "Second" };
            AssetDatabase.AddObjectToAsset(first, controller);
            AssetDatabase.AddObjectToAsset(second, controller);
            dropped = new GameObject("Drop target");
            step = switchClips ? -18 : -13;
            window.Focus();
            next = EditorApplication.timeSinceStartup + 3;
            EditorApplication.update += Tick;
        }

        private static void Measure(UnityEditor.Graphs.Node __instance)
        {
            if (Event.current.type != EventType.Repaint || !window || !graph) return;
            var state = new AnimatorGraphReflection.GraphNodeRef(__instance).state;
            var center = GUIUtility.GUIToScreenPoint(__instance.position.size * .5f) - window.position.position;
            if (state == graph.states[0].state) source = center;
            if (state == graph.states[1].state) target = center;
        }

        private static void Click(Vector2 point, int count, bool ctrl, bool shift = false)
        {
            foreach (var type in new[] { EventType.MouseDown, EventType.MouseUp })
                window.SendEvent(new Event { type = type, button = 0, clickCount = count, control = ctrl, shift = shift, mousePosition = point });
        }

        private static bool Dragging()
        {
            var host = AnimatorGraphReflection.GraphAccessors.EdgeGUI;
            return AccessTools.Field(host.GetType(), "m_DraggingEdge").GetValue(host) != null;
        }

        private static void Drop(Vector2 point, params UnityEngine.Object[] objects)
        {
            DragAndDrop.PrepareStartDrag();
            DragAndDrop.objectReferences = objects;
            foreach (var kind in new[] { EventType.DragUpdated, EventType.DragPerform })
                window.SendEvent(new Event { type = kind, mousePosition = point });
        }

        private static void Tick()
        {
            if (EditorApplication.timeSinceStartup < next) return;
            next = EditorApplication.timeSinceStartup + .45;
            try
            {
                var a = graph.states[0].state;
                var b = graph.states[1].state;
                switch (step++)
                {
                    case -18:
                        a.motion = first;
                        b.motion = second;
                        animation = EditorWindow.GetWindow<AnimationWindow>();
                        animation.position = new Rect(100, 100, 1050, 620);
                        return;
                    case -17:
                        ControllerEditor.SetAnimationController(controller);
                        ControllerEditor.SetAnimationRoot(dropped);
                        window.Focus();
                        AccessTools.Method(window.GetType(), "FrameAutofit").Invoke(window, null);
                        return;
                    case -16:
                        if (animation.animationClip != first || source == target)
                            throw new Exception("Missing initial override clip or node geometry");
                        Click(target, 1, false);
                        return;
                    case -15:
                        CheckSwitch(b, second);
                        CheckArrowSelection(false);
                        Click(source, 1, false);
                        return;
                    case -14:
                        CheckSwitch(a, first);
                        CheckArrowSelection(true);
                        Finish(0);
                        return;
                    case -13:
                        AccessTools.Method(window.GetType(), "FrameAutofit").Invoke(window, null);
                        return;
                    case -12:
                        Click(source, 1, false);
                        Selection.objects = new UnityEngine.Object[] { a, b };
                        return;
                    case -11:
                        Undo.IncrementCurrentGroup();
                        Drop(source, dropped, first, second);
                        if (a.motion != first || b.motion != first || Resources.FindObjectsOfTypeAll<QuickToggleWindow>().Any())
                            throw new Exception("Mixed drag did not assign first motion to both selected states");
                        Undo.FlushUndoRecordObjects();
                        Undo.PerformUndo();
                        if (a.motion || b.motion) throw new Exception("Multi-state motion Undo failed");
                        Undo.PerformRedo();
                        if (a.motion != first || b.motion != first) throw new Exception("Multi-state motion Redo failed");
                        Debug.Log("Mixed drag selected first motion with grouped Undo and Redo");
                        Selection.objects = new UnityEngine.Object[] { a };
                        return;
                    case -10:
                        Undo.IncrementCurrentGroup();
                        Undo.RecordObject(a, "Edit speed before drop");
                        a.speed = 1.75f;
                        Undo.FlushUndoRecordObjects();
                        if (Selection.Contains(b)) throw new Exception("Unexpected selection before drop");
                        Drop(target, second);
                        if (a.motion != first || b.motion != second) throw new Exception($"Unselected drop scope failed a={a.motion} b={b.motion} selected={Selection.Contains(b)} target={target}");
                        Undo.FlushUndoRecordObjects();
                        Undo.PerformUndo();
                        if (a.motion != first || b.motion != first) throw new Exception("Single state drop Undo failed");
                        if (a.speed != 1.75f) throw new Exception("Drop Undo reverted the preceding speed edit");
                        Debug.Log("Unselected state motion drop and Undo preserved preceding edit");
                        b.tag = "ce_Note,ce_Big";
                        window.Repaint();
                        return;
                    case -9:
                        Drop(target, dropped);
                        if (Resources.FindObjectsOfTypeAll<QuickToggleWindow>().Any())
                            throw new Exception("Cosmetic tag allowed Quick Toggle");
                        b.tag = "ce_Square Big";
                        window.Repaint();
                        return;
                    case -8:
                        Drop(target, dropped);
                        return;
                    case -7:
                        var utility = Resources.FindObjectsOfTypeAll<QuickToggleWindow>().Single();
                        utility.Close();
                        Debug.Log("Cosmetic tag blocked Quick Toggle and Square Big accepted it");
                        a.motion = b.motion = null;
                        b.tag = "";
                        window.Focus();
                        return;
                    case -6:
                        AccessTools.Method(window.GetType(), "FrameAutofit").Invoke(window, null);
                        return;
                    case -5:
                        Click(source, 1, false);
                        Selection.objects = graph.states.Select(c => c.state).ToArray();
                        return;
                    case -4:
                        window.SendEvent(new Event { type = EventType.KeyDown, keyCode = KeyCode.F2, mousePosition = source });
                        return;
                    case -3:
                        foreach (char ch in "Jump")
                            window.SendEvent(new Event { type = EventType.KeyDown, character = ch, mousePosition = source });
                        window.SendEvent(new Event { type = EventType.KeyDown, keyCode = KeyCode.Return, mousePosition = source });
                        var names = graph.states.Select(c => c.state.name).ToArray();
                        if (!names.Contains("Jump") || names.Distinct().Count() != 2 || names.Any(n => !n.StartsWith("Jump")))
                            throw new Exception("F2 did not rename both selected states");
                        return;
                    case -2:
                        window.SendEvent(new Event { type = EventType.KeyDown, keyCode = KeyCode.F2, mousePosition = source });
                        return;
                    case -1:
                        window.SendEvent(new Event { type = EventType.KeyDown, character = 'X', mousePosition = source });
                        window.SendEvent(new Event { type = EventType.KeyDown, keyCode = KeyCode.Escape, mousePosition = source });
                        if (graph.states.Any(c => !c.state.name.StartsWith("Jump"))) throw new Exception("Escape committed rename");
                        Debug.Log("Animator F2 multi-rename and cancellation passed");
                        Click(new Vector2(810, 580), 1, false);
                        Selection.objects = Array.Empty<UnityEngine.Object>();
                        return;
                    case 0:
                        Debug.Log($"Transition gesture from {source} to {target}");
                        if (source == target) throw new Exception("Cannot locate the two graph nodes");
                        Click(source, 2, !EditorSettings.Instance.switchDoubleClick);
                        return;
                    case 1:
                    case 2:
                        if (!Dragging()) throw new Exception("Transition drag ended early");
                        Click(target, 1, false);
                        if (graph.states[0].state.transitions.Length != step || !Dragging())
                            throw new Exception("Repeated transition failed");
                        return;
                    case 3:
                        Click(target, 2, EditorSettings.Instance.switchDoubleClick);
                        var host = AnimatorGraphReflection.GraphAccessors.EdgeGUI;
                        var edge = AccessTools.Field(host.GetType(), "m_DraggingEdge").GetValue(host) as UnityEditor.Graphs.Edge;
                        if (edge?.fromSlot?.node == null || new AnimatorGraphReflection.GraphNodeRef(edge.fromSlot.node).state != b ||
                            a.transitions.Length != 3 || b.transitions.Length != 0)
                            throw new Exception("Destination double-click did not transfer the pending source");
                        Debug.Log("Destination double-click transferred the pending source without adding an edge");
                        window.SendEvent(new Event { type = EventType.KeyDown, keyCode = KeyCode.Escape, mousePosition = target });
                        return;
                    case 4:
                        if (Dragging()) throw new Exception("Escape did not end transition drag");
                        Click(target, 2, true, true);
                        return;
                    case 5:
                        if (!Dragging()) throw new Exception("Visual connection did not start");
                        window.SendEvent(new Event { type = EventType.KeyDown, keyCode = KeyCode.Escape, mousePosition = target });
                        return;
                    case 6:
                        if (Dragging()) throw new Exception("Escape did not cancel visual connection");
                        Click(target, 2, true, true);
                        return;
                    case 7:
                        Click(source, 1, false);
                        return;
                }
                if (Dragging() || graph.states[1].state.transitions.Length != 0 ||
                    !AnimatorGraphReflection.GraphAccessors.StateMachineGraph.edges.Any(edge =>
                        new AnimatorGraphReflection.GraphNodeRef(edge.fromSlot.node).state == graph.states[1].state &&
                        new AnimatorGraphReflection.GraphNodeRef(edge.toSlot.node).state == graph.states[0].state))
                    throw new Exception("Visual connection failed or modified real transitions");
                var map = AnimatorGraphReflection.GraphAccessors.GetTransitionToEdgeMap();
                if (map.Count != 3 || graph.states[0].state.transitions.Any(t => !map.ContainsKey(t)))
                    throw new Exception("Transition map must contain exactly the three real transitions");
                Debug.Log("Visual connection, cancellation and controller isolation passed");
                controller.AddLayer("Earlier");
                controller.AddLayer("Selected");
                var child = controller.layers[2].stateMachine.AddStateMachine("Child");
                var index = AccessTools.Property(window.GetType(), "selectedLayerIndex");
                index.SetValue(window, 2);
                AccessTools.Method(window.GetType(), "AddBreadCrumb").Invoke(window, new object[] { child, true });
                AvatarTools.RemoveLayer(controller, 1);
                if ((int)index.GetValue(window) != 1 || AnimatorGraphReflection.GraphAccessors.ActiveStateMachine != child)
                    throw new Exception("Layer removal changed the open graph");
                ControllerEditor.InsertLayer(controller, controller.layers[0], controller, 0);
                if ((int)index.GetValue(window) != 2 || AnimatorGraphReflection.GraphAccessors.ActiveStateMachine != child)
                    throw new Exception("Layer insertion changed the open graph");
                Debug.Log("Repeated transition drag, Escape and nested layer selection passed");
                Finish(0);
            }
            catch (Exception error)
            {
                Debug.LogException(error);
                Finish(1);
            }
        }

        static void CheckArrowSelection(bool sourceSelected)
        {
            var gui = AnimatorGraphReflection.GraphAccessors.ActiveGraphGUI;
            var selected = HarmonyPatchManager.SelectedEdgesForAnimation(gui, !sourceSelected, sourceSelected);
            if (selected?.Count != 1 || HarmonyPatchManager.SelectedEdgesForAnimation(gui, false, false) != null ||
                (!sourceSelected && HarmonyPatchManager.SelectedEdgesForAnimation(gui, false, true) != null))
                throw new Exception("Animation did not follow the selected node and edge direction");
        }

        static void CheckSwitch(AnimatorState state, AnimationClip clip)
        {
            if (Selection.activeObject != state || animation.animationClip != clip ||
                !ControllerEditor.HasAnimationControllerOverride || ControllerEditor.AnimationBindingRoot(null) != dropped)
                throw new Exception($"Click on {state} selected {Selection.activeObject} with {animation.animationClip}");
            Debug.Log($"State click switched to {clip.name} with both overrides");
        }

        static void Finish(int code)
        {
            EditorApplication.update -= Tick;
            if (animation)
            {
                ControllerEditor.ClearAnimationOverrides();
                animation.Close();
            }
            new Harmony("tests.animator.gestures").UnpatchAll("tests.animator.gestures");
            if (window) window.Close();
            QuickToggleWindow.CloseAll();
            UnityEngine.Object.DestroyImmediate(dropped);
            AssetDatabase.DeleteAsset(path);
            complete(code);
        }
    }
}
