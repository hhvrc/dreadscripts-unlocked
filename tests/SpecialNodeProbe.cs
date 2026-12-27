// Run in Assets/Editor in both disposable Unity projects.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public static class SpecialNodeProbe
{
    const string Graph = "UnityEditor.Graphs.AnimationStateMachine.";
    static readonly string[] Kinds = { "EntryNode", "AnyStateNode", "ExitNode" };
    static readonly (string kind, bool shared, bool fromState)[] SelectionCases =
        (from fromState in new[] { false, true }
         from shared in new[] { false, true }
         from kind in Kinds
         select (kind, shared, fromState))
        .Concat(new[] { ("EntryAndAny", false, true), ("EntryAndAny", true, true) }).ToArray();
    static readonly Dictionary<string, Vector2> Centers = new Dictionary<string, Vector2>();
    static readonly Dictionary<string, UnityEditor.Graphs.Node> Nodes = new Dictionary<string, UnityEditor.Graphs.Node>();
    static EditorWindow window;
    static AnimatorController controller;
    static AnimatorController alternate;
    static int step;
    static double next;
    static object edgeGUI;
    static bool capturing;
    static bool editorError;
    static int nativeDrags;
    static string menu;
    static readonly Dictionary<string, GenericMenu.MenuFunction> Commands = new Dictionary<string, GenericMenu.MenuFunction>();

    static Action<int> complete;

    public static void Run() => Start(EditorApplication.Exit);
    public static void Start(Action<int> done)
    {
        complete = done;
        editorError = false;
        Application.logMessageReceived += OnLog;
        step = 0;
        alternate = null;
        Centers.Clear();
        Nodes.Clear();
        edgeGUI = null;
        EditorApplication.ExecuteMenuItem("DreadTools/Controller Editor/Window");
        controller = AnimatorController.CreateAnimatorControllerAtPath(
            AssetDatabase.GenerateUniqueAssetPath("Assets/SpecialNode.controller"));
        var graph = controller.layers[0].stateMachine;
        graph.entryPosition = new Vector3(60, 180);
        graph.anyStatePosition = new Vector3(60, 60);
        graph.exitPosition = new Vector3(60, 310);
        graph.AddState("Default", new Vector3(340, 60));
        graph.AddState("Target", new Vector3(340, 180));
        var patch = new Harmony("tests.special.nodes");
        patch.Patch(AccessTools.DeclaredMethod(Type.GetType(Graph + "Node, UnityEditor.Graphs", true), "BeginDrag"),
            prefix: new HarmonyMethod(typeof(SpecialNodeProbe), nameof(ObserveDrag)));
        foreach (var kind in Kinds.Concat(new[] { "StateNode" }))
            patch.Patch(AccessTools.DeclaredMethod(Type.GetType(Graph + kind + ", UnityEditor.Graphs", true), "NodeUI"),
                postfix: new HarmonyMethod(typeof(SpecialNodeProbe), nameof(Measure)));
        patch.Patch(AccessTools.Method(Type.GetType(Graph + "EdgeGUI, UnityEditor.Graphs", true), "BeginSlotDragging"),
            postfix: new HarmonyMethod(typeof(SpecialNodeProbe), nameof(Began)));
        patch.Patch(AccessTools.Method(typeof(GenericMenu), "ShowAsContext"),
            prefix: new HarmonyMethod(typeof(SpecialNodeProbe), nameof(Capture)) { priority = Priority.Last });
        window = EditorWindow.GetWindow(Type.GetType("UnityEditor.Graphs.AnimatorControllerTool, UnityEditor.Graphs"));
        window.position = new Rect(150, 150, 1050, 740);
        AccessTools.Property(window.GetType(), "animatorController").SetValue(window, controller);
        window.Focus();
        next = EditorApplication.timeSinceStartup + 4;
        EditorApplication.update += Tick;
    }

    static void Measure(UnityEditor.Graphs.Node __instance)
    {
        if (Event.current.type != EventType.Repaint || !window) return;
        var key = __instance.GetType().Name;
        if (key == "StateNode")
        {
            var state = (AnimatorState)AccessTools.Field(__instance.GetType(), "state").GetValue(__instance);
            if (!state) return;
            key = state.name;
        }
        Nodes[key] = __instance;
        Centers[key] = GUIUtility.GUIToScreenPoint(__instance.position.size * .5f) - window.position.position;
    }

    static void OnLog(string message, string trace, LogType type)
    {
        if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
            editorError = true;
    }

    static void ObserveDrag(UnityEditor.Graphs.Node __instance)
    {
        nativeDrags++;
        var owner = AccessTools.Property(__instance.GetType(), "undoableObject").GetValue(__instance);
        var tool = AccessTools.Field(window.GetType(), "tool").GetValue(null);
        Debug.Log($"Special native drag {__instance.GetType().Name} owner={owner} toolIsWindow={ReferenceEquals(tool, window)}");
    }

    static void Began(object __instance) => edgeGUI = __instance;
    static bool Dragging() => edgeGUI != null && AccessTools.Field(edgeGUI.GetType(), "m_DraggingEdge").GetValue(edgeGUI) != null;
    static bool Capture(GenericMenu __instance)
    {
        if (!capturing) return true;
        var items = (IEnumerable)AccessTools.Field(typeof(GenericMenu), "m_MenuItems").GetValue(__instance);
        Commands.Clear();
        foreach (var item in items)
        {
            var label = (GUIContent)AccessTools.Field(item.GetType(), "content").GetValue(item);
            if (label != null && AccessTools.Field(item.GetType(), "func").GetValue(item) is GenericMenu.MenuFunction callback)
                Commands[label.text] = callback;
        }
        menu = string.Join("|", items.Cast<object>().Select(item =>
            ((GUIContent)AccessTools.Field(item.GetType(), "content").GetValue(item))?.text));
        return false;
    }

    static void Click(string kind, int count, bool visual = false, bool extend = false)
    {
        foreach (var type in new[] { EventType.MouseDown, EventType.MouseUp })
            window.SendEvent(new Event { type = type, button = 0, clickCount = count,
                control = visual || extend, shift = visual, mousePosition = Centers[kind] });
    }

    static void CheckCommand(string kind, bool shared, bool fromState)
    {
        var machine = controller.layers[0].stateMachine;
        var target = machine.states.Single(s => s.state.name == "Target").state;
        var entry = machine.entryTransitions.Cast<AnimatorTransitionBase>();
        var any = machine.anyStateTransitions.Cast<AnimatorTransitionBase>();
        var exits = target.transitions.Cast<AnimatorTransitionBase>();
        var expected = kind == "EntryAndAny" ? (shared ? any.Concat(entry) : exits.Concat(entry).Concat(any)) :
            kind == "EntryNode" ? entry : kind == "AnyStateNode" ? any : exits;
        if (fromState && !shared && (kind == "EntryNode" || kind == "AnyStateNode"))
            expected = exits.Concat(expected);
        string origin = fromState ? "Target" : kind;
        string label = shared ? "Select Shared Transitions" :
            kind == "ExitNode" ? "Select In Transitions" : "Select Out Transitions";
        Commands.Clear();
        capturing = true;
        string SelectionNames() => string.Join(",", Selection.objects.Select(o => o.name + "#" + o.GetInstanceID()));
        Debug.Log($"Special selection before {kind} {label}: {SelectionNames()}");
        try { window.SendEvent(new Event { type = EventType.ContextClick, button = 1, mousePosition = Centers[origin] }); }
        finally { capturing = false; }
        if (!Commands.TryGetValue(label, out var invoke)) throw new Exception($"Missing or disabled {kind} {label}");
        invoke();
        Debug.Log($"Special selection after {kind} {label}: {SelectionNames()}, expected {string.Join(",", expected.Select(t => t.GetInstanceID()))}");
        if (!expected.Any() || !expected.SequenceEqual(Selection.objects.OfType<AnimatorTransitionBase>()) ||
            ((shared || fromState) && !Selection.Contains(target)))
            throw new Exception($"Wrong {kind} selection after {label}");
        if (fromState)
            Debug.Log($"Mixed state menu {kind} {label} selected {expected.Count()}");
        else Debug.Log($"Special command {kind} {label} selected {expected.Count()}");
    }

    static void CompleteLinks(int index)
    {
        var machine = controller.layers[0].stateMachine;
        if (index < 9)
        {
            var kind = Kinds[index / 3];
            switch (index % 3)
            {
                case 0: Click(kind, 2, true); break;
                case 1:
                    if (!Dragging()) throw new Exception("Visual link did not begin on " + kind);
                    Click("Target", 1);
                    break;
                case 2:
                    var from = Nodes[kind];
                    if (Dragging() || !from.graph.edges.Any(e => e.fromSlot.node == from && e.toSlot.node == Nodes["Target"]))
                        throw new Exception($"Missing visual link from {kind}, outputs={from.outputSlots.Count()}");
                    if (machine.entryTransitions.Length + machine.anyStateTransitions.Length != 0 ||
                        machine.states.Any(s => s.state.transitions.Length != 0))
                        throw new Exception("Visual link wrote a real transition");
                    Debug.Log("Special visual link reached Target without serialization from " + kind);
                    break;
            }
            return;
        }
        if (index < 17)
        {
            var kind = index < 13 ? "EntryNode" : "AnyStateNode";
            switch ((index - 9) % 4)
            {
                case 0: Click(kind, 2); break;
                case 1: Click("Target", 1); break;
                case 2:
                    if (!Dragging()) throw new Exception("Did not resume after " + kind);
                    Click("Target", 1);
                    break;
                case 3:
                    window.SendEvent(new Event { type = EventType.KeyDown, keyCode = KeyCode.Escape });
                    if (Dragging()) throw new Exception("Escape failed after " + kind);
                    break;
            }
            return;
        }
        if (index == 17)
        {
            machine.states.Single(s => s.state.name == "Target").state.AddExitTransition();
            window.Repaint();
            return;
        }
        int commandStep = index - 18;
        if (commandStep < SelectionCases.Length * 2)
        {
            var (kind, shared, fromState) = SelectionCases[commandStep / 2];
            if (commandStep % 2 == 0)
            {
                bool extend = shared || fromState;
                if (extend)
                {
                    Click("Default", 1);
                    Click("Target", 1);
                }
                if (kind == "EntryAndAny")
                {
                    Click("EntryNode", 1, extend: true);
                    Click("AnyStateNode", 1, extend: true);
                }
                else Click(kind, 1, extend: extend);
            }
            else CheckCommand(kind, shared, fromState);
            return;
        }
        CheckControllerSwitch(commandStep - SelectionCases.Length * 2);
    }

    static void CheckControllerSwitch(int index)
    {
        if (index == 0)
        {
            alternate = AnimatorController.CreateAnimatorControllerAtPath(
                AssetDatabase.GenerateUniqueAssetPath("Assets/AlternateSpecialNode.controller"));
            alternate.layers[0].stateMachine.AddState("Alternate", new Vector3(340, 180));
            Click("EntryNode", 1);
            if (!Selection.Contains(Nodes["EntryNode"])) throw new Exception("Entry selection missing before switch");
            Click("EntryNode", 2);
            if (!Dragging()) throw new Exception("No pending Entry drag before controller switch");
            AccessTools.Property(window.GetType(), "animatorController").SetValue(window, alternate);
            window.Repaint();
            return;
        }
        if (index == 1 || index == 3)
        {
            if (Dragging()) throw new Exception("Pending edge survived controller switch at " + index);
            Debug.Log("Controller switch cancelled " + (index == 1 ? "Entry" : "visual") + " drag");
            var expected = index == 1 ? alternate : controller;
            var exit = Nodes["ExitNode"];
            var owner = AccessTools.Property(exit.GetType(), "undoableObject").GetValue(exit);
            if (!ReferenceEquals(owner, expected.layers[0].stateMachine))
                throw new Exception("Exit points at the wrong Undo owner after controller switch");
            Click("ExitNode", 2);
            if (Dragging()) throw new Exception("Exit started a transition after controller switch");
            return;
        }
        if (index == 2)
        {
            Click("Alternate", 1);
            if (Selection.activeObject != alternate.layers[0].stateMachine.defaultState)
                throw new Exception("Alternate state selection missing before switch");
            Click("EntryNode", 2, true);
            if (!Dragging()) throw new Exception("No pending visual drag before controller switch");
            AccessTools.Property(window.GetType(), "animatorController").SetValue(window, controller);
            window.Repaint();
            return;
        }
        Debug.Log("Exit Undo owner followed both controller switches");
        Selection.objects = Array.Empty<UnityEngine.Object>();
        window.Close();
        var path = AssetDatabase.GetAssetPath(controller);
        AssetDatabase.SaveAssetIfDirty(controller);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        var saved = AssetDatabase.LoadAssetAtPath<AnimatorController>(path).layers[0].stateMachine;
        var target = saved.states.Single(s => s.state.name == "Target").state;
        if (saved.entryTransitions.Length != 2 || saved.anyStateTransitions.Length != 2 ||
            saved.entryTransitions.Any(t => t.destinationState != target) ||
            saved.anyStateTransitions.Any(t => t.destinationState != target) ||
            target.transitions.Length != 1 || !target.transitions[0].isExit ||
            saved.defaultState.transitions.Length != 0 || saved.defaultState.name != "Default")
            throw new Exception($"Special transition persistence failed Entry={saved.entryTransitions.Length} Any={saved.anyStateTransitions.Length}");
        Debug.Log("Two Entry and two Any State transitions persisted without visual links");
        Debug.Log("Special node gesture probe finished");
        Finish(0);
    }

    static void Tick()
    {
        if (EditorApplication.timeSinceStartup < next) return;
        next = EditorApplication.timeSinceStartup + .45;
        try
        {
            if (step == Kinds.Length * 6)
            {
                var graph = controller.layers[0].stateMachine;
                if (graph.entryTransitions.Length + graph.anyStateTransitions.Length + graph.states[0].state.transitions.Length != 0)
                    throw new Exception("Cancelled drag changed the controller");
            }
            if (step >= Kinds.Length * 6)
            {
                CompleteLinks(step++ - Kinds.Length * 6);
                return;
            }
            string kind = Kinds[step / 6];
            Vector2 point = Centers[kind];
            int action = step++ % 6;
            if (kind == "ExitNode" && action == 0)
            {
                // Unity only refreshes graph selection on a single click. The second
                // click must not begin moving a previously selected node.
                Click("Target", 1);
                if (!Selection.Contains(controller.layers[0].stateMachine.states.Single(s => s.state.name == "Target").state))
                    throw new Exception("Target selection was not established");
                int before = nativeDrags;
                Click(kind, 2);
                if (nativeDrags != before) throw new Exception("Exit double-click began dragging the previous selection");
                Click(kind, 1);
                if (nativeDrags <= before) throw new Exception("Normal Exit node drag did not start");
                before = nativeDrags;
                Click(kind, 2);
                if (nativeDrags != before) throw new Exception("Exit double-click began a second native drag");
                Debug.Log("Exit single-click kept native dragging and double-click skipped stale selection Undo");
                return;
            }
            switch (action)
            {
                case 0: case 2:
                    foreach (var type in new[] { EventType.MouseDown, EventType.MouseUp })
                        window.SendEvent(new Event { type = type, button = 0, clickCount = 2, control = action == 2,
                            shift = action == 2, mousePosition = point });
                    break;
                case 1: case 3:
                    Debug.Log($"Special gesture {kind} {action} dragging={Dragging()}");
                    window.SendEvent(new Event { type = EventType.KeyDown, keyCode = KeyCode.Escape, mousePosition = point });
                    break;
                case 4:
                    if (Dragging()) throw new Exception("Escape did not cancel " + kind);
                    capturing = true;
                    menu = null;
                    try { window.SendEvent(new Event { type = EventType.ContextClick, button = 1, mousePosition = point }); }
                    finally { capturing = false; }
                    break;
                default:
                    Debug.Log($"Special menu {kind} {menu ?? "(none)"}");
                    break;
            }
        }
        catch (Exception e) { Debug.LogException(e); Finish(1); }
    }

    static void Finish(int code)
    {
        EditorApplication.update -= Tick;
        new Harmony("tests.special.nodes").UnpatchAll("tests.special.nodes");
        if (window) window.Close();
        if (alternate) AssetDatabase.DeleteAsset(AssetDatabase.GetAssetPath(alternate));
        AssetDatabase.DeleteAsset(AssetDatabase.GetAssetPath(controller));
        Application.logMessageReceived -= OnLog;
        complete(editorError ? 1 : code);
    }
}
