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
                        redirects = selectedStateTransitions.Where(t => t).ToArray();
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

        internal static string GraphStatus => redirectTransitionsMode ? "Redirecting Transitions" :
            replicateTransitionsMode ? "Replicating Transitions" :
            makeMultipleTransitionsMode ? "Making Transitions" : null;

        private static void CancelGraphEdit()
        {
            redirectTransitionsMode = replicateTransitionsMode = makeMultipleTransitionsMode = false;
            editEdges = Array.Empty<AnimatorTransitionBase>();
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
            // Exit can receive a redirect, but has no outgoing side to replicate or connect from.
            if (redirectTransitionsMode || replicateTransitionsMode && !exit)
                menu.AddItem(new GUIContent(redirectTransitionsMode ? "Redirect Transitions" : "Replicate Transitions"), true, () => FinishGraphEdit(root, machine));
            if (!exit || makeMultipleTransitionsMode)
            {
                menu.AddItem(new GUIContent("Make Multiple Transitions"), makeMultipleTransitionsMode, () =>
                {
                    if (makeMultipleTransitionsMode) { FinishGraphEdit(root, machine); return; }
                    StartMultiple(machine, nodes.Where(n => n.state).Select(n => n.state).ToArray());
                    multiTransitionStateMachines = nodes.Where(n => n.stateMachine).Select(n => n.stateMachine).ToArray();
                    multipleFromAny = nodes.Any(n => n.nodeType == NodeKind.any);
                    multipleFromEntry = nodes.Any(n => n.nodeType == NodeKind.entry);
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
                AddUnpackCommand(menu, root, machine, clicked.stateMachine);
                menu.AddSeparator("");
                AddStyleAndBehaviourCommands(menu, states, groups.Where(group =>
                    machine.stateMachines.Any(child => child.stateMachine == group)).ToArray());
            }
            if (kind == NodeKind.machine) return;
            AddSelectEdges(menu, "Select Shared Transitions", NodeTransitions(root, machine, nodes, true, true));
            if (!exit)
                AddSelectEdges(menu, "Select Out Transitions", NodeTransitions(root, machine, nodes, false, true));
            if (exit)
                AddSelectEdges(menu, "Select In Transitions", NodeTransitions(root, machine, nodes, true, false));
        }

        internal static void StartMultiple(AnimatorStateMachine machine, AnimatorState[] states)
        {
            CancelGraphEdit();
            editMachine = machine;
            multiTransitionStates = states.ToList();
            multiTransitionStateMachines = Selection.objects.OfType<AnimatorStateMachine>().ToArray();
            multipleFromAny = SelectedNode(NodeKind.any);
            multipleFromEntry = SelectedNode(NodeKind.entry);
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

        internal static bool GraphKey(AnimatorStateMachine root, AnimatorStateMachine machine, Event e)
        {
            if (GraphStatus != null && editMachine != machine) CancelGraphEdit();
            if (e.type != EventType.KeyDown || EditorGUIUtility.editingTextField) return false;
            if (e.control && e.keyCode == KeyCode.A)
            {
                ToggleGraphSelection(root, machine, e.shift);
                return true;
            }
            if (GraphStatus == null) return false;
            if (e.keyCode == KeyCode.Escape) CancelGraphEdit();
            else if (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter)
                FinishGraphEdit(root, machine);
            else return false;
            return true;
        }

        private static void FinishGraphEdit(AnimatorStateMachine root, AnimatorStateMachine machine)
        {
            if (machine != editMachine) { CancelGraphEdit(); return; }
            var states = machine.states.Select(c => c.state).ToArray();
            var children = machine.stateMachines.Select(c => c.stateMachine).ToArray();
            var targets = states.Where(s => Selection.Contains(s)).ToArray();
            var machines = children.Where(s => Selection.Contains(s)).ToArray();
            bool toExit = SelectedNode(NodeKind.exit);
            bool fromAny = replicateTransitionsMode && SelectedNode(NodeKind.any);
            bool fromEntry = replicateTransitionsMode && SelectedNode(NodeKind.entry);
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
                    foreach (var source in multiTransitionStateMachines.Intersect(children))
                    {
                        foreach (var target in targets) added.Add(machine.AddStateMachineTransition(source, target));
                        foreach (var target in machines) added.Add(machine.AddStateMachineTransition(source, target));
                        if (toExit) added.Add(machine.AddStateMachineExitTransition(source));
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
                    foreach (var transition in added.OfType<AnimatorStateTransition>())
                        HarmonyPatchManager.ApplyTransitionDefaults(transition);
                }
                else foreach (var edge in editEdges.Where(t => t))
                {
                    var typed = edge as AnimatorStateTransition;
                    var source = typed ? states.FirstOrDefault(s => s.transitions.Contains(typed)) : null;
                    bool any = typed && root.anyStateTransitions.Contains(typed);
                    bool entry = edge is AnimatorTransition plain && machine.entryTransitions.Contains(plain);
                    if (!source && !any && !entry) continue;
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
                            added.Add(edge.isExit ? target.AddExitTransition() : edge.destinationState ?
                                target.AddTransition(edge.destinationState) : target.AddTransition(edge.destinationStateMachine));
                        if (!edge.isExit && fromAny)
                            added.Add(edge.destinationState ? root.AddAnyStateTransition(edge.destinationState) :
                                root.AddAnyStateTransition(edge.destinationStateMachine));
                        if (!edge.isExit && fromEntry)
                            added.Add(edge.destinationState ? machine.AddEntryTransition(edge.destinationState) :
                                machine.AddEntryTransition(edge.destinationStateMachine));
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
                    if (source) source.RemoveTransition(typed);
                    else if (any) root.RemoveAnyStateTransition(typed);
                    else machine.RemoveEntryTransition((AnimatorTransition)edge);
                }
            }
            finally { CancelGraphEdit(); }
            if (added.Count > 0)
            {
                RefreshEdges(machine);
                Selection.objects = added.ToArray();
            }
        }

        internal static void TransitionMenu(AnimatorStateMachine root, AnimatorStateMachine machine, AnimatorTransitionBase[] selected)
        {
            var menu = new GenericMenu();
            var edges = selected.OfType<AnimatorStateTransition>().ToArray();
            bool replace = replaceTransitionsDefault ^ Event.current.shift;
            bool adjust = (bool)EditorSettings.Instance.reverseModifiesValues ^ Event.current.control;
            menu.AddItem(new GUIContent("Reverse Transitions"), false, () =>
                ReverseTransitions(machine, edges, EditorSettings.Instance.autoReverseModes, replace, adjust));
            void Toggle(bool replicate)
            {
                if (replicate ? replicateTransitionsMode : redirectTransitionsMode) FinishGraphEdit(root, machine);
                else StartGraphEdit(machine, selected, replicate, replace);
            }
            menu.AddItem(new GUIContent("Redirect Transitions"), redirectTransitionsMode, () => Toggle(false));
            menu.AddItem(new GUIContent("Replicate Transitions"), replicateTransitionsMode, () => Toggle(true));
            if (edges.Length > 0)
                menu.AddItem(new GUIContent("From\\To Any Transition"), false, () => ToggleAny(root, machine, edges));
            menu.AddSeparator("");
            menu.AddItem(new GUIContent("(Replacing)"), replace, () => replaceTransitionsDefault = !replaceTransitionsDefault);
            menu.AddSeparator("");
            menu.AddItem(new GUIContent("Select transitions"), false, () => Selection.objects = selected);
            if (edges.Length == 0) { menu.ShowAsContext(); return; }
            foreach (var item in machine.states)
            {
                var state = item.state;
                menu.AddItem(new GUIContent("Redirect to/" + state.name), false, () => Redirect(edges, state));
                menu.AddItem(new GUIContent("Replicate from/" + state.name), false, () => Replicate(edges, new[] { state }));
                if (edges.Any(t => root.anyStateTransitions.Contains(t)))
                    menu.AddItem(new GUIContent("Move from Any State to/" + state.name), false, () =>
                        MoveAnyTransitions(root, machine, edges, state));
            }
            if (edges.Any(t => !t.isExit && !root.anyStateTransitions.Contains(t)))
                menu.AddItem(new GUIContent("Move to Any State"), false, () => MoveAnyTransitions(root, machine, edges, null));
            menu.ShowAsContext();
        }

        // Unity can miss edits that replace one edge with another without changing the count.
        private static void RefreshEdges(AnimatorStateMachine machine)
        {
            var tool = AnimatorGraphReflection.GraphAccessors.Tool;
            if (tool && machine == AnimatorGraphReflection.GraphAccessors.ActiveStateMachine)
                rebuildGraphMethod?.Invoke(tool, new object[] { false });
        }

        internal static void ToggleAny(AnimatorStateMachine root, AnimatorStateMachine machine,
            AnimatorStateTransition[] edges)
        {
            var added = new List<AnimatorStateTransition>();
            var states = machine.states.Select(c => c.state).ToArray();
            foreach (var edge in edges.Where(t => t && !t.isExit && (t.destinationState || t.destinationStateMachine)))
            {
                if (root.anyStateTransitions.Contains(edge))
                {
                    // Any State belongs to the whole layer, including nested machines.
                    var layerStates = new List<AnimatorState>();
                    var visited = new HashSet<AnimatorStateMachine>();
                    void Collect(AnimatorStateMachine current)
                    {
                        if (!current || !visited.Add(current)) return;
                        layerStates.AddRange(current.states.Select(c => c.state).Where(s => s));
                        foreach (var child in current.stateMachines) Collect(child.stateMachine);
                    }
                    Collect(root);
                    var sources = layerStates.Distinct().Where(s => s != edge.destinationState || edge.canTransitionToSelf).ToArray();
                    if (sources.Length == 0) continue;
                    foreach (var source in sources) added.Add(CloneFrom(source, edge));
                    root.RemoveAnyStateTransition(edge);
                }
                else
                {
                    var source = states.FirstOrDefault(s => s.transitions.Contains(edge));
                    if (!source) continue;
                    var clone = edge.destinationState ? root.AddAnyStateTransition(edge.destinationState) :
                        root.AddAnyStateTransition(edge.destinationStateMachine);
                    EditorUtility.CopySerialized(edge, clone);
                    added.Add(clone);
                    source.RemoveTransition(edge);
                }
            }
            if (added.Count > 0)
            {
                RefreshEdges(machine);
                Selection.objects = added.ToArray();
            }
        }

        private static AnimatorStateTransition CloneFrom(AnimatorState source, AnimatorStateTransition edge)
        {
            var clone = edge.isExit ? source.AddExitTransition() :
                edge.destinationState ? source.AddTransition(edge.destinationState) :
                edge.destinationStateMachine ? source.AddTransition(edge.destinationStateMachine) : null;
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
                var moved = any.Where(t => selected.Contains(t)).ToArray();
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
            if (reversed.Count > 0)
            {
                RefreshEdges(machine);
                Selection.objects = reversed.ToArray();
            }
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
