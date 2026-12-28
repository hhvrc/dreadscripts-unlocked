// Reconstructed from: reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/ControllerEditor.cs
//
//   ToggleMakeMultipleTransitionsMode -> StartMultiple, line 13227
//   ApplyMakeMultipleTransitions -> FinishGraphEdit, line 13242
//   ToggleSelectAllStates -> ToggleGraphSelection, line 13501
//   CopyTransitionData -> dissolved into FinishGraphEdit, line 13832
//   CloneAsAnyStateTransition -> AddMatchingAnyTransition, line 13848
//   CloneAsEntryTransition -> AddMatchingEntryTransition, line 13856
//   ToggleSelectAllTransitions -> ToggleGraphSelection, line 13887
//   ToggleReplaceTransitionsDefault -> dissolved into TransitionMenu, line 13981
//   ToggleRedirectTransitionsMode -> StartGraphEdit, line 13986
//   ApplyRedirectTransitions -> FinishGraphEdit, line 13998
//   ReverseTransitions -> same, line 14060
//   ToggleReplicateTransitionsMode -> StartGraphEdit, line 14109
//   ApplyReplicateTransitions -> FinishGraphEdit, line 14121
//   ConvertFromToAnyStateTransitions -> ToggleAny, line 14147
//
// Line numbers are relative to the decompiled snapshot at the time of the port;
// the member names are the durable reference.
//
// DELIBERATE DEVIATION
// This file is a rewrite. The shipped code keeps one global mode per kind and reads the live
// selection when the mode is toggled off. The port stores the machine and edges the edit started
// in (editMachine, editEdges) and finishes only in that machine, from the clicked or selected
// nodes. tests/PORT-AUDIT.md records graph edits staying in the starting machine as intended.
// Redirect and replicate select the new edges. The shipped code leaves the selection alone.
// Redirect: shipped clones the transition and repoints the clone without clearing a sub-machine
// destination (14018-14021). The port adds a new transition, then copies settings, conditions, name,
// mute and solo. Shipped replace removes the source even when only Exit was chosen and an Any State
// edge got no copy (14043). The port removes a source only when a copy was made.
// Replicate: shipped adds the Any State copy to ActiveStateMachine (14135), where Unity does not draw
// it in a child machine. The port adds it to the layer root. The per-state closure AddThread (6593)
// copies the whole transition onto a new one. The result is the same for every edge with a
// destination or Exit. The port skips dangling edges.
// Source kinds: TransitionEditionInfo reads isAnyStateTransition for its default flag too
// (AnimatorGraphReflection 734, same in IL). Shipped then sees an Entry edge as unknown, so redirect
// skips it and replace never removes it, and sees a sub-machine edge as Entry. The port resolves both
// from their real owner. tests/COVERAGE.md records this for replicate.
// Make Multiple: Any State, Entry, state and machine sources are fixed at the start in both. Default
// settings go to AnimatorStateTransition results only in both (13886), but useTransitionDefaults,
// which the shipped build lacks, can turn them off here.
// ReverseTransitions: shipped stops at the first transition without a destination state
// (14077-14093). The port skips it and self loops, and goes through the machine's states instead of
// the selection order. The settings, name, conditions and inversion are the same.
// ToggleAny: the port keeps an Any State edge with no eligible source (tests/COVERAGE.md) and skips
// an edge that no state of the open machine owns. Shipped copies the latter and leaves the original.
// ToggleGraphSelection reads Selection. Shipped tests selectedStates and selectedStateTransitions,
// which SyncSelection fills from it (7411, 7450). Neither recurses into child machines.
// AddNodeCommands takes the clicked node. CalculateMapper takes a node kind index and reads the
// global selection (16521-16624).
//
// Finishing through the edge menu uses the replace choice of that right-click, which the (Replacing)
// tick shows. Shipped stores it as soon as the menu opens (15222), so there a dismissed menu also
// changes a later finish by key or node menu.
//
// NOTES
// TransitionMenu passes the Unity selection, which can hold layer tags. A tag is an Any State exit
// without a destination and has no graph edge, so shipped edits never see one. GraphEditSources, the
// Pin transitions button and MoveAnyTransitions leave tags out.
// Undo: AddTransition, AddAnyStateTransition, AddEntryTransition, RemoveTransition and
// their machine counterparts register the owner and the created or destroyed transition themselves
// in Unity 2022.3.22f1. The extra RecordObject calls in the shipped code (14094, 14101, 14166, 14184)
// add nothing that is missing here. The Add methods also set the HideInHierarchy flag.
// DrawGraphActions, DrawParameters, CopyStates, ConnectStates, Replicate, Redirect,
// MoveAnyTransitions, CloneFrom, AddMatchingTransition, GraphEditSources, RefreshEdges,
// SelectNewEdges, CancelGraphEdit, EditingGraph and the pin fields have no export counterpart.
// MoveAnyTransitions is called only by tests/ControllerDefaultsSmoke.cs. The Unsupported methods and
// signatures used by Copy states and Paste states exist in Unity 2022.3.22f1.
// GraphKey and TransitionMenu port the KeyDown and ContextClick arms of GraphGUIContextMenuPrefix
// (export 15158, arms at 15174-15234). That method is not claimed here because its hook and its
// double-click arm are not in this file. The menu labels, order, separator and modifiers match.
// AddNodeCommands is the entry point for the node menu built by CalculateMapper (export 16521),
// which ControllerEditor.StateActions.cs claims. The insert index, order and separators match for
// the items added here. GraphStatus has the three label strings of GraphGUIBottomBarPost (15258).
//
// Audit status: VERIFIED -- every mapped member was compared with export on 2026-12-28, including the
// closures AddThread and QueryThread, IsExitOrDangling, CopyStateTransitionSettings, InvertCondition
// and both Remove methods. No finding is open. This covers the ported part only: the Graph actions and
// Parameters panels have no original. Not run in Unity.

using System;
using System.Linq;
using System.Collections.Generic;
using HarmonyLib;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using Object = UnityEngine.Object;
using NodeKind = DreadScripts.ControllerEditor.AnimatorGraphReflection.GraphNodeRef.NodeType;

namespace DreadScripts.ControllerEditor
{
    internal partial class ControllerEditor
    {
        private bool graphActionsExpanded, parametersExpanded;
        private string parameterFilter = "", newParameterName = "";
        private AnimatorControllerParameterType newParameterType = AnimatorControllerParameterType.Bool;
        private AnimatorState[] sources = Array.Empty<AnimatorState>();
        private AnimatorStateTransition[] redirects = Array.Empty<AnimatorStateTransition>();
        private AnimatorStateMachine pinnedMachine;

        private void DrawGraphActions()
        {
            graphActionsExpanded = EditorGUILayout.Foldout(graphActionsExpanded, "Graph actions", true);
            if (!graphActionsExpanded) return;
            using (new GUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Find transitions...")) TransitionSearch.Open(ActiveController);
                if (GUILayout.Button("Import clips...")) ClipFolderImport.Open(ActiveController, ActiveStateMachine);
            }
            var machine = ActiveStateMachine;
            var states = machine.states.Where(c => selectedStates.Contains(c.state)).ToArray();
            int layer = Array.FindIndex(ActiveController.layers, l => l.stateMachine == RootStateMachine);
            if (layer < 0) return;
            using (new GUILayout.HorizontalScope())
            {
                using (new EditorGUI.DisabledScope(states.Length == 0))
                    if (GUILayout.Button("State actions..."))
                        StateMenu(machine, states.Select(c => c.state).ToArray());
                using (new EditorGUI.DisabledScope(machine.stateMachines.Length == 0))
                    if (GUILayout.Button("Group actions...")) GroupMenu(RootStateMachine, machine);
            }
            using (new GUILayout.HorizontalScope())
            {
                using (new EditorGUI.DisabledScope(states.Length == 0))
                    if (GUILayout.Button("Copy states"))
                        CopyStates(ActiveController, machine, states, layer);
                using (new EditorGUI.DisabledScope(!Unsupported.HasStateMachineDataInPasteboard()))
                    if (GUILayout.Button("Paste states"))
                    {
                        var position = machine.states.Length == 0 ? new Vector3(300, 100) :
                            new Vector3(300, machine.states.Max(c => c.position.y) + 80);
                        Unsupported.PasteToStateMachineFromPasteboard(machine, ActiveController, layer, position);
                    }
            }
            using (new GUILayout.HorizontalScope())
            {
                using (new EditorGUI.DisabledScope(states.Length == 0))
                    if (GUILayout.Button("Pin source states"))
                    {
                        sources = states.Select(c => c.state).ToArray();
                        redirects = Array.Empty<AnimatorStateTransition>();
                        pinnedMachine = machine;
                    }
                using (new EditorGUI.DisabledScope(selectedStateTransitions.Count == 0))
                    if (GUILayout.Button("Pin transitions"))
                    {
                        var tags = RootStateMachine.anyStateTransitions.Where(t => t && IsLayerTag(t)).ToArray();
                        redirects = selectedStateTransitions.Where(t => t && !tags.Contains(t)).ToArray();
                        sources = Array.Empty<AnimatorState>();
                        pinnedMachine = machine;
                    }
            }
            if (selectedStateTransitions.Count > 0 && GUILayout.Button("Create reverse transitions"))
                ReverseTransitions(machine, selectedStateTransitions.ToArray(), EditorSettings.Instance.autoReverseModes);
            if (pinnedMachine != machine) return;
            using (new GUILayout.HorizontalScope())
            {
                if (sources.Length > 0)
                {
                    using (new EditorGUI.DisabledScope(states.Length == 0))
                        if (GUILayout.Button($"Connect {sources.Length} sources to selection"))
                            ConnectStates(sources, states.Select(c => c.state).ToArray());
                }
                else
                {
                    using (new EditorGUI.DisabledScope(states.Length == 0))
                        if (GUILayout.Button("Replicate from selection"))
                            Replicate(redirects, states.Select(c => c.state).ToArray());
                    using (new EditorGUI.DisabledScope(states.Length != 1))
                        if (GUILayout.Button($"Redirect {redirects.Length} transitions to selection"))
                            Redirect(redirects, states[0].state);
                }
                if (GUILayout.Button("Clear pins")) pinnedMachine = null;
            }
        }

        internal static void CopyStates(AnimatorController controller, AnimatorStateMachine machine,
            ChildAnimatorState[] states, int layer)
        {
            var copy = AccessTools.Method(typeof(Unsupported), "CopyStateMachineDataToPasteboard",
                new[] { typeof(Object[]), typeof(AnimatorStateMachine), typeof(Vector3[]), typeof(AnimatorController), typeof(int) });
            copy.Invoke(null, new object[] { states.Select(c => (Object)c.state).ToArray(), machine,
                states.Select(c => c.position).ToArray(), controller, layer });
        }

        internal static void ConnectStates(AnimatorState[] from, AnimatorState[] to)
        {
            foreach (var source in from.Where(s => s))
                foreach (var target in to.Where(t => t && t != source))
                    if (!source.transitions.Any(t => t && t.destinationState == target))
                        HarmonyPatchManager.ApplyTransitionDefaults(source.AddTransition(target));
        }

        private static AnimatorStateMachine editMachine;
        private static AnimatorTransitionBase[] editEdges = Array.Empty<AnimatorTransitionBase>();

        internal static bool EditingGraph(AnimatorStateMachine machine) => machine && machine == editMachine;

        internal static string GraphStatus => !editMachine ? null : redirectTransitionsMode ? "Redirecting Transitions" :
            replicateTransitionsMode ? "Replicating Transitions" :
            makeMultipleTransitionsMode ? "Making Transitions" : null;

        private static void CancelGraphEdit()
        {
            redirectTransitionsMode = replicateTransitionsMode = makeMultipleTransitionsMode = false;
            editEdges = Array.Empty<AnimatorTransitionBase>();
            multipleFromAny = multipleFromEntry = false;
            editMachine = null;
        }

        internal static void StartGraphEdit(AnimatorStateMachine machine, AnimatorTransitionBase[] edges,
            bool replicate, bool replace)
        {
            CancelGraphEdit();
            editMachine = machine;
            editEdges = edges;
            replaceTransitions = replace;
            replicateTransitionsMode = replicate;
            redirectTransitionsMode = !replicate;
        }

        private static bool multipleFromAny, multipleFromEntry;

        private static bool SelectedNode(NodeKind kind) =>
            AnimatorGraphReflection.GraphAccessors.SelectedNodes?.Any(n => n.nodeType == kind) == true;

        internal static void AddNodeCommands(GenericMenu menu, AnimatorStateMachine machine,
            AnimatorGraphReflection.GraphNodeRef clicked)
        {
            if (!machine) return;
            var root = AnimatorGraphReflection.GraphAccessors.RootFor(clicked.Node.graph);
            var kind = clicked.nodeType;
            bool exit = kind == NodeKind.exit;
            var gui = AnimatorGraphReflection.GraphAccessors.GuiFor(clicked.Node.graph);
            var selected = AnimatorGraphReflection.GraphAccessors.SelectionFor(gui)?.ToArray();
            var nodes = selected != null && selected.Any(n => n.Node == clicked.Node)
                ? selected : new[] { clicked };
            int nativeCount = menu.GetItemCount();
            bool editingHere = EditingGraph(machine);
            // Exit can receive a redirect, but has no outgoing side to replicate or connect from.
            if (editingHere && (redirectTransitionsMode || replicateTransitionsMode && !exit))
            {
                if (nativeCount > 0) menu.AddSeparator("");
                menu.AddItem(new GUIContent(redirectTransitionsMode ? "Redirect Transitions" : "Replicate Transitions"), true, () => FinishGraphEdit(root, machine, nodes));
            }
            if (!exit || editingHere && makeMultipleTransitionsMode)
            {
                menu.AddItem(new GUIContent("Make Multiple Transitions"), editingHere && makeMultipleTransitionsMode, () =>
                {
                    if (editingHere && makeMultipleTransitionsMode) { FinishGraphEdit(root, machine, nodes); return; }
                    StartMultiple(machine, nodes.Where(n => n.state).Select(n => n.state).ToArray(),
                        nodes.Where(n => n.stateMachine).Select(n => n.stateMachine).ToArray(),
                        nodes.Any(n => n.nodeType == NodeKind.any), nodes.Any(n => n.nodeType == NodeKind.entry));
                });
                // Keep Make Multiple Transitions next to Unity's Make Transition command.
                var items = menu.GetMenuItems();
                int at = exit || nativeCount == 0 ? 0 : 1;
                if (items != null && items.Count - 1 > at)
                {
                    var command = items[items.Count - 1];
                    items.RemoveAt(items.Count - 1);
                    items.Insert(at, command);
                }
            }
            if (!root) return;
            if (kind != NodeKind.state && kind != NodeKind.machine && menu.GetItemCount() > nativeCount) menu.AddSeparator("");

            if (kind == NodeKind.state)
            {
                if (machine.states.Any(c => c.state == clicked.state))
                    AddStateCommands(menu, root, machine, ClickedStates(machine, clicked.state), nodes);
                return;
            }
            if (kind != NodeKind.machine && kind != NodeKind.entry && kind != NodeKind.any && !exit) return;

            // A sub-machine view also shows its parent as a node, which cannot be packed or unpacked here.
            if (kind == NodeKind.machine && machine.stateMachines.Any(c => c.stateMachine == clicked.stateMachine))
            {
                var states = nodes.Where(n => n.state).Select(n => n.state).ToArray();
                var groups = nodes.Where(n => n.stateMachine).Select(n => n.stateMachine).ToArray();
                menu.AddItem(new GUIContent("Pack into StateMachine"), false, () => Pack(machine, states, groups));
                menu.AddSeparator("");
                var children = groups.Where(group =>
                    machine.stateMachines.Any(child => child.stateMachine == group)).ToArray();
                AddUnpackCommand(menu, "Unpack StateMachine", root, machine, children);
                menu.AddSeparator("");
                AddStyleAndBehaviourCommands(menu, states, children);
            }
            if (kind != NodeKind.machine) AddNodeSelectionCommands(menu, machine, nodes, kind);
        }

        internal static void StartMultiple(AnimatorStateMachine machine, AnimatorState[] states) =>
            StartMultiple(machine, states, Selection.objects.OfType<AnimatorStateMachine>().ToArray(),
                SelectedNode(NodeKind.any), SelectedNode(NodeKind.entry));

        internal static void StartMultiple(AnimatorStateMachine machine, AnimatorState[] states,
            AnimatorStateMachine[] groups, bool fromAny, bool fromEntry)
        {
            CancelGraphEdit();
            editMachine = machine;
            multiTransitionStates = states.ToList();
            multiTransitionStateMachines = groups;
            multipleFromAny = fromAny;
            multipleFromEntry = fromEntry;
            makeMultipleTransitionsMode = true;
        }

        internal static void ToggleGraphSelection(AnimatorStateMachine root, AnimatorStateMachine machine, bool transitions)
        {
            var selection = Selection.objects;
            var states = machine.states.Select(c => c.state).ToHashSet();
            if (transitions)
                Selection.objects = selection.OfType<AnimatorStateTransition>().Any()
                    ? selection.Where(o => !(o is AnimatorStateTransition)).ToArray()
                    : selection.Concat(states.SelectMany(s => s.transitions))
                        .Concat(root.anyStateTransitions.Where(t => states.Contains(t.destinationState))).ToArray();
            else
                Selection.objects = selection.OfType<AnimatorState>().Any()
                    ? selection.Where(o => !(o is AnimatorState)).ToArray()
                    : selection.Concat(states).ToArray();
        }

        internal static bool GraphKey(AnimatorStateMachine root, AnimatorStateMachine machine, Event e,
            UnityEditor.Graphs.GraphGUI gui = null)
        {
            if (e.type != EventType.KeyDown || EditorGUIUtility.editingTextField) return false;
            if (e.control && e.keyCode == KeyCode.A)
            {
                ToggleGraphSelection(root, machine, e.shift);
                return true;
            }
            if (GraphStatus == null || machine != editMachine) return false;
            if (e.keyCode == KeyCode.Escape) CancelGraphEdit();
            else if (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter)
                FinishGraphEdit(root, machine, AnimatorGraphReflection.GraphAccessors.SelectionFor(gui)?.ToArray());
            else return false;
            return true;
        }

        /// <summary>Whether an Any State transition stores a layer tag. A state's own exit has the same shape, so only pass Any State transitions.</summary>
        private static bool IsLayerTag(AnimatorTransitionBase anyEdge) =>
            anyEdge.isExit && !anyEdge.destinationState && !anyEdge.destinationStateMachine;

        // Resolve membership before adding or replacing routes. A plain AnimatorTransition
        // may belong to Entry or to a child machine, and each has a different removal API.
        private static IEnumerable<AnimatorStateTransitionSet> GraphEditSources(
            AnimatorStateMachine root, AnimatorStateMachine machine, AnimatorTransitionBase[] edges)
        {
            var sources = new Dictionary<AnimatorTransitionBase, AnimatorStateTransitionSet>();
            machine.ForEachTransition(item =>
            {
                if (item.transition) sources[item.transition] = item;
            }, false);
            if (root != machine)
                foreach (var edge in root.anyStateTransitions)
                    if (edge) sources[edge] = new AnimatorStateTransitionSet(edge,
                        AnimatorStateTransitionSet.TransitionSourceType.AnyTransition, root);

            foreach (var edge in edges.Distinct())
                if (edge && sources.TryGetValue(edge, out var item) &&
                    !(item.sourceType == AnimatorStateTransitionSet.TransitionSourceType.AnyTransition && IsLayerTag(edge)))
                    yield return item;
        }

        private static void FinishGraphEdit(AnimatorStateMachine root, AnimatorStateMachine machine,
            AnimatorGraphReflection.GraphNodeRef[] nodes = null)
        {
            if (!machine || machine != editMachine) return;
            var states = machine.states.Select(c => c.state).ToArray();
            var children = machine.stateMachines.Select(c => c.stateMachine).ToArray();
            // A context click can target an unselected node. Its menu owns that
            // selection even if another Animator gains focus before the callback.
            var targets = states.Where(s => nodes == null ? Selection.Contains(s) : nodes.Any(n => n.state == s)).ToArray();
            var machines = children.Where(s => nodes == null ? Selection.Contains(s) : nodes.Any(n => n.stateMachine == s)).ToArray();
            bool Has(NodeKind kind) => nodes == null ? SelectedNode(kind) : nodes.Any(n => n.nodeType == kind);
            bool toExit = Has(NodeKind.exit);
            bool fromAny = replicateTransitionsMode && Has(NodeKind.any);
            bool fromEntry = replicateTransitionsMode && Has(NodeKind.entry);
            var added = new List<AnimatorTransitionBase>();
            try
            {
                if (makeMultipleTransitionsMode)
                {
                    foreach (var source in multiTransitionStates.Intersect(states))
                    {
                        foreach (var target in targets) added.Add(source.AddTransition(target));
                        foreach (var target in machines) added.Add(source.AddTransition(target));
                        if (toExit) added.Add(source.AddExitTransition());
                    }
                    if (multipleFromAny)
                    {
                        foreach (var target in targets) added.Add(root.AddAnyStateTransition(target));
                        foreach (var target in machines) added.Add(root.AddAnyStateTransition(target));
                    }
                    if (multipleFromEntry)
                    {
                        foreach (var target in targets) added.Add(machine.AddEntryTransition(target));
                        foreach (var target in machines) added.Add(machine.AddEntryTransition(target));
                    }
                    foreach (var source in multiTransitionStateMachines.Intersect(children))
                    {
                        foreach (var target in targets) added.Add(machine.AddStateMachineTransition(source, target));
                        foreach (var target in machines) added.Add(machine.AddStateMachineTransition(source, target));
                        if (toExit) added.Add(machine.AddStateMachineExitTransition(source));
                    }
                    foreach (var transition in added.OfType<AnimatorStateTransition>())
                        HarmonyPatchManager.ApplyTransitionDefaults(transition);
                }
                else foreach (var route in GraphEditSources(root, machine, editEdges))
                {
                    var edge = route.transition;
                    var typed = route.stateTransition;
                    var source = route.sourceState;
                    bool any = route.sourceType == AnimatorStateTransitionSet.TransitionSourceType.AnyTransition;
                    if (redirectTransitionsMode && route.sourceType == AnimatorStateTransitionSet.TransitionSourceType.MachineTransition)
                        continue;
                    int start = added.Count;
                    if (redirectTransitionsMode)
                    {
                        foreach (var target in targets)
                            added.Add(source ? source.AddTransition(target) : any ?
                                root.AddAnyStateTransition(target) : (AnimatorTransitionBase)machine.AddEntryTransition(target));
                        if (toExit && source) added.Add(source.AddExitTransition());
                    }
                    else if (edge.isExit || edge.destinationState || edge.destinationStateMachine)
                    {
                        foreach (var target in targets)
                            added.Add(AddMatchingTransition(target, edge));
                        if (!edge.isExit && fromAny)
                            added.Add(AddMatchingAnyTransition(root, edge));
                        if (!edge.isExit && fromEntry)
                            added.Add(AddMatchingEntryTransition(machine, edge));
                    }
                    for (int i = start; i < added.Count; ++i)
                    {
                        var clone = added[i];
                        if (typed && clone is AnimatorStateTransition stateEdge) CopyTransitionSettings(typed, stateEdge);
                        clone.conditions = edge.conditions;
                        clone.name = edge.name;
                        clone.mute = edge.mute;
                        clone.solo = edge.solo;
                    }
                    if (!replaceTransitions || added.Count == start) continue;
                    route.Remove();
                }
            }
            finally { CancelGraphEdit(); }
            SelectNewEdges(machine, added);
        }

        internal static GenericMenu TransitionMenu(AnimatorStateMachine root, AnimatorStateMachine machine,
            AnimatorTransitionBase[] selected, Event click)
        {
            var menu = new GenericMenu();
            var edges = selected.OfType<AnimatorStateTransition>().ToArray();
            bool replace = replaceTransitionsDefault ^ click.shift;
            bool adjust = (bool)EditorSettings.Instance.reverseModifiesValues ^ click.control;
            menu.AddItem(new GUIContent("Reverse Transitions"), false, () =>
                ReverseTransitions(machine, edges, EditorSettings.Instance.autoReverseModes, replace, adjust));
            bool editingHere = EditingGraph(machine);
            void Toggle(bool replicate)
            {
                if (editingHere && (replicate ? replicateTransitionsMode : redirectTransitionsMode))
                {
                    replaceTransitions = replace;
                    FinishGraphEdit(root, machine);
                }
                else StartGraphEdit(machine, selected, replicate, replace);
            }
            menu.AddItem(new GUIContent("Redirect Transitions"), editingHere && redirectTransitionsMode, () => Toggle(false));
            menu.AddItem(new GUIContent("Replicate Transitions"), editingHere && replicateTransitionsMode, () => Toggle(true));
            menu.AddItem(new GUIContent("From\\To Any Transition"), false, () => ToggleAny(root, machine, edges));
            menu.AddSeparator("");
            menu.AddItem(new GUIContent("(Replacing)"), replace, () => replaceTransitionsDefault = !replaceTransitionsDefault);
            return menu;
        }

        // Unity can miss edits that replace one edge with another without changing the count.
        private static void RefreshEdges(AnimatorStateMachine machine)
        {
            if (!machine) return;
            // New edges must exist before the following Selection.objects assignment.
            try
            {
                var tool = AnimatorGraphReflection.GraphAccessors.Tool;
                if (tool && AnimatorGraphReflection.GraphAccessors.ActiveStateMachine == machine)
                {
                    RebuildAnimatorGraph(tool);
                    RequestAnimatorRepaint();
                    return;
                }
            }
            catch (Exception error) { Debug.LogException(error); }
            RequestAnimatorRebuild();
        }

        private static void SelectNewEdges(AnimatorStateMachine machine, IReadOnlyCollection<Object> edges)
        {
            if (edges.Count == 0) return;
            RefreshEdges(machine);
            Selection.objects = edges.ToArray();
        }

        // Create a route with the same destination. Callers copy the settings they need.
        private static AnimatorStateTransition AddMatchingTransition(AnimatorState source, AnimatorTransitionBase edge) =>
            edge.isExit ? source.AddExitTransition() :
            edge.destinationState ? source.AddTransition(edge.destinationState) :
            edge.destinationStateMachine ? source.AddTransition(edge.destinationStateMachine) : null;

        private static AnimatorStateTransition AddMatchingAnyTransition(AnimatorStateMachine root, AnimatorTransitionBase edge) =>
            edge.destinationState ? root.AddAnyStateTransition(edge.destinationState) :
                root.AddAnyStateTransition(edge.destinationStateMachine);

        private static AnimatorTransition AddMatchingEntryTransition(AnimatorStateMachine machine, AnimatorTransitionBase edge) =>
            edge.destinationState ? machine.AddEntryTransition(edge.destinationState) :
                machine.AddEntryTransition(edge.destinationStateMachine);

        internal static void ToggleAny(AnimatorStateMachine root, AnimatorStateMachine machine,
            AnimatorStateTransition[] edges)
        {
            var added = new List<AnimatorStateTransition>();
            var states = machine.states.Select(c => c.state).Where(s => s).Distinct().ToArray();
            foreach (var edge in edges.Where(t => t && !t.isExit && (t.destinationState || t.destinationStateMachine)))
            {
                if (root.anyStateTransitions.Contains(edge))
                {
                    // The layer root owns the Any State edge. Only the open graph
                    // supplies replacement sources, even when it is a child machine.
                    var sources = states.Where(s => s != edge.destinationState || edge.canTransitionToSelf).ToArray();
                    if (sources.Length == 0) continue;
                    foreach (var source in sources) added.Add(CloneFrom(source, edge));
                    root.RemoveAnyStateTransition(edge);
                }
                else
                {
                    var source = states.FirstOrDefault(s => s.transitions.Contains(edge));
                    if (!source) continue;
                    var clone = AddMatchingAnyTransition(root, edge);
                    EditorUtility.CopySerialized(edge, clone);
                    added.Add(clone);
                    source.RemoveTransition(edge);
                }
            }
            SelectNewEdges(machine, added);
        }

        private static AnimatorStateTransition CloneFrom(AnimatorState source, AnimatorStateTransition edge)
        {
            var clone = AddMatchingTransition(source, edge);
            if (clone) EditorUtility.CopySerialized(edge, clone);
            return clone;
        }

        internal static void MoveAnyTransitions(AnimatorStateMachine root, AnimatorStateMachine machine,
            AnimatorStateTransition[] selected, AnimatorState destinationSource)
        {
            var any = root.anyStateTransitions.ToList();
            Undo.RegisterCompleteObjectUndo(root, "Move Any State transitions");
            if (destinationSource)
            {
                var moved = any.Where(t => selected.Contains(t) && !IsLayerTag(t)).ToArray();
                Undo.RegisterCompleteObjectUndo(destinationSource, "Move Any State transitions");
                any.RemoveAll(t => moved.Contains(t));
                destinationSource.transitions = destinationSource.transitions.Concat(moved).ToArray();
            }
            else
            {
                foreach (var item in machine.states)
                {
                    var source = item.state;
                    var moved = source.transitions.Where(t => !t.isExit && selected.Contains(t)).ToArray();
                    if (moved.Length == 0) continue;
                    Undo.RegisterCompleteObjectUndo(source, "Move Any State transitions");
                    source.transitions = source.transitions.Except(moved).ToArray();
                    any.AddRange(moved);
                }
            }
            root.anyStateTransitions = any.ToArray();
            RefreshEdges(machine);
        }

        internal static void Replicate(AnimatorStateTransition[] edges, AnimatorState[] sources)
        {
            foreach (var source in sources)
                foreach (var edge in edges.Where(e => e))
                    CloneFrom(source, edge);
        }

        internal static void ReverseTransitions(AnimatorStateMachine machine, AnimatorStateTransition[] edges, bool invert,
            bool replace = false, bool? adjust = null)
        {
            var reversed = new List<AnimatorStateTransition>();
            foreach (var child in machine.states)
            {
                foreach (var edge in child.state.transitions)
                {
                    if (!edges.Contains(edge) || !edge.destinationState || edge.destinationState == child.state) continue;
                    var reverse = edge.destinationState.AddTransition(child.state);
                    CopyTransitionSettings(edge, reverse);
                    reverse.conditions = invert
                        ? edge.conditions.Select(c => InvertCondition(c, adjust ?? (bool)EditorSettings.Instance.reverseModifiesValues)).ToArray()
                        : edge.conditions;
                    reverse.name = edge.name;
                    reversed.Add(reverse);
                    if (replace) child.state.RemoveTransition(edge);
                }
            }
            SelectNewEdges(machine, reversed);
        }

        internal static void Redirect(AnimatorStateTransition[] edges, AnimatorState target)
        {
            foreach (var edge in edges.Where(t => t))
            {
                Undo.RecordObject(edge, "Redirect transition");
                edge.isExit = false;
                edge.destinationStateMachine = null;
                edge.destinationState = target;
            }
            if (ActiveStateMachine) RefreshEdges(ActiveStateMachine);
        }

        private void DrawParameters()
        {
            var parameters = ActiveController.parameters;
            parametersExpanded = EditorGUILayout.Foldout(parametersExpanded, $"Parameters ({parameters.Length})", true);
            if (!parametersExpanded) return;
            parameterFilter = EditorGUILayout.TextField(parameterFilter, EditorStyles.toolbarSearchField);
            using (new GUILayout.HorizontalScope())
            {
                newParameterName = EditorGUILayout.TextField(newParameterName);
                newParameterType = (AnimatorControllerParameterType)EditorGUILayout.EnumPopup(newParameterType, GUILayout.Width(85));
                using (new EditorGUI.DisabledScope(string.IsNullOrWhiteSpace(newParameterName) ||
                    parameters.Any(p => p.name == newParameterName.Trim())))
                    if (GUILayout.Button("Add", GUILayout.Width(50)))
                    {
                        Undo.RecordObject(ActiveController, "Add parameter");
                        ActiveController.AddParameter(newParameterName.Trim(), newParameterType);
                        newParameterName = "";
                        RefreshParameterNames();
                    }
            }
            int moveFrom = -1, moveTo = -1;
            EditorGUI.BeginChangeCheck();
            for (int index = 0; index < parameters.Length; index++)
            {
                var parameter = parameters[index];
                if (parameter.name.IndexOf(parameterFilter, StringComparison.OrdinalIgnoreCase) < 0) continue;
                using (new EditorGUILayout.HorizontalScope())
                {
                    using (new EditorGUI.DisabledScope(index == 0 || parameterFilter.Length != 0))
                        if (GUILayout.Button("▲", GUILayout.Width(23))) { moveFrom = index; moveTo = index - 1; }
                    using (new EditorGUI.DisabledScope(index == parameters.Length - 1 || parameterFilter.Length != 0))
                        if (GUILayout.Button("▼", GUILayout.Width(23))) { moveFrom = index; moveTo = index + 1; }
                    if (GUILayout.Button(parameter.name, EditorStyles.miniButton))
                    {
                        selectedAction = ControllerAction.ReplaceParameter;
                        actionSourceName = parameter.name;
                        matchWholeWord = true;
                    }
                    if (GUILayout.Button("Remove…", GUILayout.Width(76)))
                    {
                        selectedAction = ControllerAction.RemoveParameter;
                        actionSourceName = parameter.name;
                        matchWholeWord = true;
                    }
                    if (GUILayout.Button(parameter.type.ToString(), EditorStyles.miniPullDown, GUILayout.Width(65)))
                        ParameterMenu(ActiveController, parameter.name);
                    var width = GUILayout.Width(80);
                    switch (parameter.type)
                    {
                        case AnimatorControllerParameterType.Float: parameter.defaultFloat = EditorGUILayout.FloatField(parameter.defaultFloat, width); break;
                        case AnimatorControllerParameterType.Int: parameter.defaultInt = EditorGUILayout.IntField(parameter.defaultInt, width); break;
                        case AnimatorControllerParameterType.Bool: parameter.defaultBool = EditorGUILayout.Toggle(parameter.defaultBool, width); break;
                    }
                }
            }
            if (EditorGUI.EndChangeCheck() || moveFrom >= 0)
            {
                if (moveFrom >= 0)
                    (parameters[moveFrom], parameters[moveTo]) = (parameters[moveTo], parameters[moveFrom]);
                Undo.RecordObject(ActiveController, "Edit parameters");
                ActiveController.parameters = parameters;
                RefreshParameterNames();
            }
        }
    }
}
