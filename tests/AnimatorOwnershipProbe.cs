// Disposable Controller Editor assembly. Exercise two native graph hosts at once.
using System;
using System.Collections;
using System.Linq;
using HarmonyLib;
using DreadScripts.Common;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace DreadScripts.ControllerEditor
{
    public static class AnimatorOwnershipProbe
    {
        const string Patch = "tests.two.animators";
        static EditorWindow first, second;
        static AnimatorController left, right;
        static AnimationClip clip;
        static Vector2 entry, source, target;
        static bool capture, native;
        static Vector2 menuOrigin;
        static float menuScale;
        static bool fields, priorColors, priorFrame, priorSuppression;
        static float priorMask;
        static Vector2 coordinate, baseLayer, otherLayer;
        static int defaultColor, normalColor, leftFrames, rightFrames;
        static AnimatorStateMachine framedMachine;
        static GenericMenu.MenuFunction action;
        static Action<int> complete;
        static int step;
        static double next;

        public static void Start(Action<int> done, bool showNative = false, bool sideDisplay = false, bool checkFields = false)
        {
            complete = done;
            native = showNative;
            fields = checkFields;
            step = sideDisplay ? -1 : 0;
            entry = source = target = default;
            try
            {
                var patch = new Harmony(Patch);
                if (fields)
                {
                    var settings = EditorSettings.Instance;
                    priorSuppression = SettingsPersistence.suppressSave;
                    SettingsPersistence.suppressSave = true;
                    priorColors = settings.cosmeticNodesActive.value;
                    priorFrame = settings.autoFrameLayer.value;
                    priorMask = settings.stateCosmetics.Value;
                    settings.cosmeticNodesActive.value = settings.autoFrameLayer.value = true;
                    settings.stateCosmetics.Value = (float)StateCosmeticOptions.all;
                    defaultColor = normalColor = -1;
                    coordinate = baseLayer = otherLayer = default;
                    patch.Patch(AccessTools.DeclaredMethod(Type.GetType("UnityEditor.Graphs.LayerControllerView, UnityEditor.Graphs", true), "OnDrawLayer"),
                        postfix: new HarmonyMethod(typeof(AnimatorOwnershipProbe), nameof(MeasureLayer)));
                    patch.Patch(AccessTools.Method(AnimatorGraphReflection.TypeResolvers.animatorControllerTool.ResolvedType, "FrameAutofit"),
                        postfix: new HarmonyMethod(typeof(AnimatorOwnershipProbe), nameof(Framed)));
                }
                foreach (var kind in new[] { "EntryNode", "StateNode" })
                    patch.Patch(AccessTools.DeclaredMethod(Type.GetType(
                        "UnityEditor.Graphs.AnimationStateMachine." + kind + ", UnityEditor.Graphs", true), "NodeUI"),
                        postfix: new HarmonyMethod(typeof(AnimatorOwnershipProbe), nameof(Measure)));
                patch.Patch(AccessTools.Method(typeof(GenericMenu), "ShowAsContext"),
                    prefix: new HarmonyMethod(typeof(AnimatorOwnershipProbe), nameof(CaptureMenu)));
                first = Open(20, out left);
                if (AnimatorGraphReflection.GraphAccessors.Tool != first) throw new Exception("Unexpected initial graph owner");
                second = Open(sideDisplay ? -2150 : 740, out right);
                second.Focus();
                next = EditorApplication.timeSinceStartup + (sideDisplay ? 1 : 4);
                EditorApplication.update += Tick;
            }
            catch (Exception e) { Debug.LogException(e); Finish(1); }
        }

        static EditorWindow Open(int x, out AnimatorController controller)
        {
            controller = AnimatorController.CreateAnimatorControllerAtPath(AssetDatabase.GenerateUniqueAssetPath("Assets/Window.controller"));
            var machine = controller.layers[0].stateMachine;
            machine.entryPosition = new Vector3(40, 140);
            var start = machine.AddState("Default", new Vector3(245, 60));
            var end = machine.AddState("Target", new Vector3(245, 200));
            start.AddTransition(end).name = "Direction";
            controller.AddLayer("Other");
            var window = (EditorWindow)ScriptableObject.CreateInstance(AnimatorGraphReflection.TypeResolvers.animatorControllerTool.ResolvedType);
            window.Show();
            window.position = new Rect(x, x < 0 ? 600 : 120, 820, 630);
            AccessTools.Property(window.GetType(), "animatorController").SetValue(window, controller);
            return window;
        }

        static void Measure(UnityEditor.Graphs.Node __instance)
        {
            if (!second || Event.current.type != EventType.Repaint ||
                __instance.graph != (UnityEditor.Graphs.Graph)AnimatorGraphReflection.MemberRefs.stateMachineGraph.Member.GetValue(second)) return;
            var center = GUIUtility.GUIToScreenPoint(__instance.position.size * .5f) - second.position.position;
            if (__instance.GetType().Name == "EntryNode") entry = center;
            else if (new AnimatorGraphReflection.GraphNodeRef(__instance).state == right.layers[0].stateMachine.states[1].state)
            {
                target = center;
                if (fields)
                {
                    normalColor = Convert.ToInt32(AccessTools.Field(typeof(UnityEditor.Graphs.Node), "color").GetValue(__instance));
                    coordinate = GUIUtility.GUIToScreenPoint(new Vector2(7, __instance.position.height - 4)) - second.position.position;
                }
            }
            else if (new AnimatorGraphReflection.GraphNodeRef(__instance).state == right.layers[0].stateMachine.states[0].state)
            {
                source = center;
                if (fields) defaultColor = Convert.ToInt32(AccessTools.Field(typeof(UnityEditor.Graphs.Node), "color").GetValue(__instance));
            }
        }

        static string command;
        static GenericMenu.MenuFunction Menu(Vector2 point, string name)
        {
            command = name;
            action = null;
            capture = true;
            try { second.SendEvent(new Event { type = EventType.ContextClick, button = 1, mousePosition = point }); }
            finally { capture = false; }
            return action ?? throw new Exception("No command " + name);
        }

        static bool CaptureMenu(GenericMenu __instance)
        {
            if (!capture) return true;
            var items = (IEnumerable)AccessTools.Field(typeof(GenericMenu), "m_MenuItems").GetValue(__instance);
            if (command == "Reverse Transitions")
            {
                var labels = items.Cast<object>().Select(item =>
                    ((GUIContent)AccessTools.Field(item.GetType(), "content").GetValue(item))?.text ?? "");
                Debug.Log("Animator edge menu " + string.Join("|", labels));
            }
            foreach (var item in items)
            {
                var label = (GUIContent)AccessTools.Field(item.GetType(), "content").GetValue(item);
                if (label?.text == command)
                    action = (GenericMenu.MenuFunction)AccessTools.Field(item.GetType(), "func").GetValue(item);
            }
#if UNITY_EDITOR_WIN
            if (native && command == "Reverse Transitions" && action != null)
            {
                menuOrigin = GUIUtility.GUIToScreenPoint(Event.current.mousePosition);
                menuScale = EditorGUIUtility.pixelsPerPoint;
                NativeMenuObserver.Begin();
                return true;
            }
#endif
            return false;
        }

        static void CheckDirection(AnimatorController controller, bool reversed)
        {
            var states = controller.layers[0].stateMachine.states;
            var outgoing = states[0].state.transitions;
            var incoming = states[1].state.transitions;
            if (outgoing.Length != 1 || outgoing[0].destinationState != states[1].state ||
                incoming.Length != (reversed ? 1 : 0) ||
                reversed && (incoming[0].destinationState != states[0].state || incoming[0].name != "Direction"))
                throw new Exception($"Unexpected edges on {controller.name}: {outgoing.Length}/{incoming.Length}");
        }

        static bool Dragging(EditorWindow owner)
        {
            var gui = AnimatorGraphReflection.MemberRefs.stateMachineGraphGUI.Member.GetValue(owner);
            var host = AnimatorGraphReflection.MemberRefs.edgeGUI.Member.GetValue(gui);
            return AccessTools.Field(host.GetType(), "m_DraggingEdge").GetValue(host) != null;
        }

        static void Click(Vector2 point, int count)
        {
            if (!new Rect(Vector2.zero, second.position.size).Contains(point))
                throw new Exception($"Click outside second Animator: {point} in {second.position}");
            foreach (var kind in new[] { EventType.MouseDown, EventType.MouseUp })
                second.SendEvent(new Event { type = kind, mousePosition = point, button = 0, clickCount = count });
        }

        static void Tick()
        {
            if (EditorApplication.timeSinceStartup < next) return;
            next = EditorApplication.timeSinceStartup + .8;
            try
            {
                if (fields) { CheckFields(step++); return; }
                switch (step++)
                {
                    case -1:
                        // Unity adjusts the window size after moving it between displays.
                        second.position = new Rect(-2150, 600, 1100, 770);
                        second.Focus();
                        second.Repaint();
                        next = EditorApplication.timeSinceStartup + 4;
                        break;
                    case 0:
                        if (entry == default || target == default) throw new Exception("Missing node positions");
                        Debug.Log($"Animator positions {second.position} entry={entry} target={target}");
                        Click(entry, 2);
                        break;
                    case 1:
                        if (!Dragging(second) || Dragging(first)) throw new Exception("Entry drag reached wrong Animator");
                        var firstGraph = (UnityEditor.Graphs.Graph)AnimatorGraphReflection.MemberRefs.stateMachineGraph.Member.GetValue(first);
                        var firstEntry = firstGraph.nodes.Select(n => new AnimatorGraphReflection.GraphNodeRef(n))
                            .Single(n => n.nodeType == AnimatorGraphReflection.GraphNodeRef.NodeType.entry);
                        if (!HarmonyPatchManager.StartNodeDrag(firstEntry) || !Dragging(first) || !Dragging(second))
                            throw new Exception("Could not hold both Entry drags");
                        AnimatorGraphReflection.GraphAccessors.EdgesFor(firstGraph).EndDragging();
                        if (Dragging(first) || !Dragging(second)) throw new Exception("Cancel crossed Animator windows");
                        Click(target, 1);
                        break;
                    case 2:
                        var machine = right.layers[0].stateMachine;
                        if (!Dragging(second) || Dragging(first) || left.layers[0].stateMachine.entryTransitions.Length != 0 ||
                            machine.entryTransitions.Length != 1 || machine.entryTransitions[0].destinationState != machine.states[1].state)
                            throw new Exception($"Unexpected chained drag first={Dragging(first)} second={Dragging(second)} entries={left.layers[0].stateMachine.entryTransitions.Length}/{machine.entryTransitions.Length} selected={Selection.activeObject}");
                        Debug.Log("Two Animators kept the Entry transition and chained drag on the second graph");
                        Debug.Log("Cancelling a simultaneous first-window drag preserved the second chain");
                        AccessTools.Property(second.GetType(), "selectedLayerIndex").SetValue(second, 1);
                        second.Repaint();
                        break;
                    case 3:
                        if (Dragging(first) || Dragging(second)) throw new Exception("Layer switch left an active drag");
                        Debug.Log("Layer switch cancelled the second Animator drag");
                        AccessTools.Property(second.GetType(), "selectedLayerIndex").SetValue(second, 0);
                        source = target = default;
                        second.Repaint();
                        break;
                    case 4:
                        second.Focus();
                        second.Repaint();
                        break;
                    case 5:
                        if (source == default || target == default) throw new Exception("State nodes missing after layer change");
                        var expected = right.layers[0].stateMachine.states[0].state.transitions[0];
                        var point = (source + target) * .5f;
                        foreach (float offset in new[] { 0f, -4f, 4f, -8f, 8f })
                        {
                            point = (source + target) * .5f + Vector2.right * offset;
                            Click(point, 1);
                            if (Selection.Contains(expected)) break;
                        }
                        if (!Selection.Contains(expected)) throw new Exception("Wrong edge selected");
                        Menu(point, "Reverse Transitions");
                        break;
                    case 6:
#if UNITY_EDITOR_WIN
                        if (native)
                        {
                            var bounds = NativeMenuObserver.Read();
                            Debug.Log($"Edge popup at {menuOrigin} scale={menuScale} bounds={bounds.left},{bounds.top},{bounds.right},{bounds.bottom}");
                            if (bounds.right <= bounds.left || bounds.bottom <= bounds.top ||
                                Vector2.Distance(menuOrigin * menuScale, new Vector2(bounds.left, bounds.top)) > 3)
                                throw new Exception("Native edge menu missed click");
                            CheckDirection(right, false);
                        }
#endif
                        first.Focus();
                        break;
                    case 7:
                        Undo.IncrementCurrentGroup();
                        action();
                        Undo.FlushUndoRecordObjects();
                        CheckDirection(left, false);
                        CheckDirection(right, true);
                        Debug.Log("Second Animator edge menu reversed only its own edge after focus changed");
                        Undo.PerformUndo();
                        break;
                    case 8:
                        CheckDirection(left, false);
                        CheckDirection(right, false);
                        Debug.Log("Second Animator reverse Undo preserved both original edges");
                        second.Focus();
                        second.Repaint();
                        break;
                    case 9:
                        Click(source, 1);
                        Menu(source, "Select Out Transitions")();
                        if (!Selection.Contains(right.layers[0].stateMachine.states[0].state.transitions[0]) ||
                            Selection.Contains(left.layers[0].stateMachine.states[0].state.transitions[0]))
                            throw new Exception("Node menu selected the wrong outgoing edge");
                        Debug.Log("Second Animator node menu selected its own outgoing edge");
                        break;
                    case 10:
                        Selection.objects = Array.Empty<UnityEngine.Object>();
                        Menu(target + Vector2.up * 85, "Select All States")();
                        var states = right.layers[0].stateMachine.states;
                        if (Selection.objects.Length != 2 || !Selection.Contains(states[0].state) || !Selection.Contains(states[1].state))
                            throw new Exception("Background menu selected the wrong controller");
                        Debug.Log("Second Animator background menu selected its own states");
                        break;
                    case 11:
                        clip = new AnimationClip { name = "Two Animator Drop" };
                        AssetDatabase.AddObjectToAsset(clip, right);
                        DragAndDrop.PrepareStartDrag();
                        DragAndDrop.objectReferences = new UnityEngine.Object[] { clip };
                        foreach (var kind in new[] { EventType.DragUpdated, EventType.DragPerform })
                            second.SendEvent(new Event { type = kind, mousePosition = target });
                        Undo.FlushUndoRecordObjects();
                        CheckMotions(clip);
                        Undo.PerformUndo();
                        break;
                    default:
                        CheckMotions(null);
                        Debug.Log("Second Animator motion drop and Undo affected only its selected states");
                        Finish(0);
                        break;
                }
            }
            catch (Exception e) { Debug.LogException(e); Finish(1); }
        }

        static void MeasureLayer(Rect __0, int __1, object ___m_Host)
        {
            if (!ReferenceEquals(___m_Host, second) || Event.current.type != EventType.Repaint) return;
            var center = GUIUtility.GUIToScreenPoint(__0.center) - second.position.position;
            if (__1 == 0) baseLayer = center;
            if (__1 == 1) otherLayer = center;
        }

        static void Framed(EditorWindow __instance)
        {
            if (__instance == first) leftFrames++;
            if (__instance != second) return;
            rightFrames++;
            var graph = (UnityEditor.Graphs.Graph)AnimatorGraphReflection.MemberRefs.stateMachineGraph.Member.GetValue(second);
            framedMachine = AnimatorGraphReflection.GraphAccessors.MachineFor(graph);
        }

        static void CheckFields(int index)
        {
            var settings = EditorSettings.Instance;
            switch (index)
            {
                case 0:
                    if (normalColor != settings.normalStateNodeColor.Value || defaultColor != settings.defaultStateNodeColor.Value ||
                        normalColor == defaultColor) throw new Exception($"Unexpected node colors {normalColor}/{defaultColor}");
                    Debug.Log($"Second Animator rendered normal={normalColor} default={defaultColor}");
                    Click(coordinate, 1);
                    second.SendEvent(Event.KeyboardEvent("^a"));
                    foreach (char c in "385") second.SendEvent(new Event { type = EventType.KeyDown, character = c });
                    second.SendEvent(Event.KeyboardEvent("return"));
                    Undo.FlushUndoRecordObjects();
                    break;
                case 1:
                    Position(385);
                    Undo.PerformUndo();
                    break;
                case 2:
                    Position(245);
                    Undo.PerformRedo();
                    break;
                case 3:
                    Position(385);
                    AssetDatabase.SaveAssetIfDirty(right);
                    Debug.Log("Second Animator coordinate edit, Undo and Redo preserved first machine");
                    leftFrames = rightFrames = 0;
                    if (otherLayer == default) throw new Exception("No second layer row");
                    Click(otherLayer, 1);
                    break;
                case 4:
                    second.Repaint();
                    break;
                case 5:
                    if ((int)AccessTools.Property(second.GetType(), "selectedLayerIndex").GetValue(second) != 1)
                        throw new Exception($"Layer row missed at {otherLayer}");
                    if (leftFrames != 0 || rightFrames != 1 || framedMachine != right.layers[1].stateMachine)
                        throw new Exception($"Unexpected framing calls {leftFrames}/{rightFrames}");
                    if (Selection.activeObject != right.layers[1].stateMachine)
                        throw new Exception($"Wrong selected machine after layer switch: {Selection.activeObject}");
                    Debug.Log("Second Animator selected its own layer machine");
                    Debug.Log("Only second Animator framed the selected layer");
                    leftFrames = rightFrames = 0;
                    Click(otherLayer, 1);
                    break;
                case 6:
                    second.Repaint();
                    break;
                case 7:
                    if (leftFrames != 0 || rightFrames != 0) throw new Exception($"Same layer reframed {leftFrames}/{rightFrames}");
                    Debug.Log("Repeated click left layer framing unchanged");
                    settings.autoFrameLayer.value = false;
                    Click(baseLayer, 1);
                    break;
                case 8:
                    second.Repaint();
                    break;
                case 9:
                    if (leftFrames != 0 || rightFrames != 0 ||
                        (int)AccessTools.Property(second.GetType(), "selectedLayerIndex").GetValue(second) != 0)
                        throw new Exception("Disabled auto-frame changed the view or missed layer selection");
                    if (Selection.activeObject != right.layers[0].stateMachine)
                        throw new Exception("Disabled auto-frame selected the wrong machine");
                    Debug.Log("Disabled auto-frame allowed a layer change without framing");
                    Undo.IncrementCurrentGroup();
                    Menu(otherLayer, "Duplicate")();
                    Undo.FlushUndoRecordObjects();
                    if (left.layers.Length != 2 || right.layers.Length != 3)
                        throw new Exception($"Layer menu duplicated on wrong controller: {left.layers.Length}/{right.layers.Length}");
                    Undo.PerformUndo();
                    break;
                default:
                    if (left.layers.Length != 2 || right.layers.Length != 2)
                        throw new Exception("Layer menu Undo did not restore both layer lists");
                    Debug.Log("Second Animator layer menu duplicated and undid only its own layer");
                    var path = AssetDatabase.GetAssetPath(right);
                    AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                    right = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
                    Position(385);
                    Debug.Log("Second Animator coordinates survived reimport");
                    var selected = AccessTools.Property(second.GetType(), "selectedLayerIndex");
                    var nested = right.layers[1].stateMachine.AddStateMachine("Nested");
                    selected.SetValue(second, 1);
                    AccessTools.Method(second.GetType(), "AddBreadCrumb").Invoke(second, new object[] { nested, true });
                    ControllerEditor.InsertLayer(right, right.layers[0], right, 0);
                    VerifyNested(2);
                    AvatarTools.RemoveLayer(right, 1);
                    VerifyNested(1);
                    Debug.Log("Second Animator preserved its nested path after insertion and removal");

                    void VerifyNested(int expected)
                    {
                        var graph = (UnityEditor.Graphs.Graph)AnimatorGraphReflection.MemberRefs.stateMachineGraph.Member.GetValue(second);
                        if ((int)selected.GetValue(first) != 0 || (int)selected.GetValue(second) != expected ||
                            AnimatorGraphReflection.GraphAccessors.MachineFor(graph) != nested)
                            throw new Exception($"Wrong nested selection after layer shift: expected {expected}, got {selected.GetValue(second)}");
                    }
                    Finish(0);
                    break;
            }

            void Position(float x)
            {
                var original = left.layers[0].stateMachine.states[1].position;
                var edited = right.layers[0].stateMachine.states[1].position;
                if (original != new Vector3(245, 200) || edited != new Vector3(x, 200))
                    throw new Exception($"Coordinate edit at {coordinate} expected {x}, got {original}/{edited}");
            }
        }

        static void CheckMotions(AnimationClip expected)
        {
            foreach (var child in left.layers[0].stateMachine.states)
                if (child.state.motion) throw new Exception("Motion reached first Animator");
            foreach (var child in right.layers[0].stateMachine.states)
                if (child.state.motion != expected) throw new Exception($"Unexpected motion on {child.state.name}: {child.state.motion}");
        }

        static void Finish(int code)
        {
            EditorApplication.update -= Tick;
            action = null;
            if (fields)
            {
                var settings = EditorSettings.Instance;
                settings.cosmeticNodesActive.value = priorColors;
                settings.autoFrameLayer.value = priorFrame;
                settings.stateCosmetics.Value = priorMask;
                SettingsPersistence.suppressSave = priorSuppression;
            }
            new Harmony(Patch).UnpatchAll(Patch);
            if (clip && DragAndDrop.objectReferences.Length == 1 && DragAndDrop.objectReferences[0] == clip)
                DragAndDrop.objectReferences = Array.Empty<UnityEngine.Object>();
            if (second) second.Close();
            if (first) first.Close();
            if (right) AssetDatabase.DeleteAsset(AssetDatabase.GetAssetPath(right));
            if (left) AssetDatabase.DeleteAsset(AssetDatabase.GetAssetPath(left));
            complete(code);
        }
    }
}
