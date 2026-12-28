// Reconstructed from: reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/ControllerEditor.cs
//
//   PackIntoStateMachine      -> Pack, line 13324
//   UnpackStateMachine        -> UnpackContents, line 13381
//   PasteBehaviours           -> PasteBehaviours, line 13613
//   CopyBehaviours            -> dissolved into AddStyleAndBehaviourCommands, line 13607
//   HasCopiedBehaviours       -> dissolved into AddStyleAndBehaviourCommands, line 13638
//   RemoveBehaviours          -> dissolved into AddStyleAndBehaviourCommands, line 13647
//   SelectSharedTransitions   -> dissolved into NodeTransitions, line 13942
//   CalculateMapper           -> dissolved into AddStateCommands and AddNodeSelectionCommands, line 16521
//   AddBlendTreeBreadcrumb    -> dissolved into AddStateCommands, line 16791
//
// Line numbers are relative to the decompiled snapshot audited on 2026-12-27; the member names are
// the durable reference.
//
// DELIBERATE DEVIATION
// * Pack rebuilds the child arrays, keeps the default state, selects the new machine and collapses
//   Undo. The export uses MoveState and redirects routes to the packed group (lines 13354-13359).
//   Routes on nested machines stay inside the new machine here.
// * Unpack first tries a route-preserving path, which UnpackBlocker can refuse. A refused group needs
//   confirmation and then goes through UnpackContents, the closest match to the export.
// * UnpackSelection takes every selected group, as the export does (line 13388), in one Undo group.
//   Groups that keep their routes go first. A selected group inside another selected group is unpacked
//   once it has moved to the open machine. The export throws at 13391 when that group comes first.
// * A style command keeps the state's other comma-separated tags. The export replaces the whole tag
//   (lines 16610-16617).
// * Removing behaviours asks first and records complete Undo. Copy drops null behaviours.
// * Transition selection removes duplicates and is computed when the menu opens, not on click. Select
//   Out Transitions leaves out layer tags, which the export selects. The graph does not draw them, and
//   a bulk edit such as clearing Mute would stop them from being recognised as tags.
//
// NOTES
// With several states selected, Edit BlendTree opens the tree of the active one, as in the export,
// which follows Selection.activeObject (line 16536). Add Root Tree needs a single state.
//
// Route check for Unpack, by reading: links into the group go to its unconditional entry or default
// state, Exit edges take the group's one unconditional route, and nested and Any State transitions
// keep their objects. Two cases depend on Unity's native fallback and are not blocked: an Exit edge
// when the group has no outgoing route, and a nested group without a route inside the group. The
// export leaves both to the same fallback. For Pack, the export moves nested routes to the new group,
// while here they stay on the nested machine with the same destinations.
//
// The state menu shortcut, AlignSelected, GroupMenu, Quick Toggle, Add Root Tree and the Any State
// transition commands have no counterpart in the export regions above. SelectOutTransitions and
// SelectInTransitions (lines 13913 and 13931) share NodeTransitions with StateSection. The available
// styles come from RebuildNodeStyles (line 7612), which also hides Tiny and Dot.
//
// Audit status: VERIFIED -- the mapped export bodies and the menu callers were compared on 2026-12-28.
// The native moves were read by disassembling Unity.exe 2022.3.22f1. MoveState only takes the state out
// of one list and appends it to the other at position zero: no renaming, no transition or default-state
// change, no Undo. MoveStateMachine does the same and carries that machine's own route list along,
// which the export's Pack has already cleared (13354-13359). Rebuilding the arrays gives the same
// lists. RemoveStateMachine is the same call in both. ControllerDefaultsSmoke covers incoming, exit,
// nested and Any State routes, Undo, Redo and reimport. It was read, not run.

using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using NodeKind = DreadScripts.ControllerEditor.AnimatorGraphReflection.GraphNodeRef.NodeType;

namespace DreadScripts.ControllerEditor
{
    internal partial class ControllerEditor
    {
        [MenuItem("DreadTools/Controller Editor/State Actions %#g")]
        private static void SelectedStateMenu()
        {
            var graph = AnimatorGraphReflection.GraphAccessors.StateMachineGraph;
            var machine = AnimatorGraphReflection.GraphAccessors.MachineFor(graph);
            if (!machine) return;
            var states = SelectedStatesIn(machine);
            if (states.Length > 0) StateMenu(machine, states);
            else if (machine.stateMachines.Any(c => Selection.Contains(c.stateMachine))) GroupMenu(AnimatorGraphReflection.GraphAccessors.RootFor(graph), machine);
        }

        internal static bool OpenStateMenu(AnimatorState clicked)
        {
            var graph = AnimatorGraphReflection.GraphAccessors.StateMachineGraph;
            var machine = AnimatorGraphReflection.GraphAccessors.MachineFor(graph);
            if (!machine || !machine.states.Any(c => c.state == clicked)) return false;
            StateMenu(machine, ClickedStates(machine, clicked));
            return true;
        }

        private static AnimatorState[] ClickedStates(AnimatorStateMachine machine, AnimatorState clicked) =>
            Selection.Contains(clicked) ? SelectedStatesIn(machine) : new[] { clicked };

        private static AnimatorState[] SelectedStatesIn(AnimatorStateMachine machine) =>
            machine.states.Select(c => c.state).Where(s => Selection.Contains(s)).ToArray();

        internal static AnimatorTransitionBase[] Related(AnimatorStateMachine root, AnimatorState[] states, bool incoming, bool outgoing)
        {
            var selection = new HashSet<AnimatorState>(states);
            var result = new List<AnimatorTransitionBase>();
            root.ForEachTransition(edge =>
            {
                if ((!incoming || selection.Contains(edge.transition.destinationState)) &&
                    (!outgoing || selection.Contains(edge.sourceState))) result.Add(edge.transition);
            });
            return result.Distinct().ToArray();
        }

        internal static readonly string[] StateStyleNames =
            { "Note Sticky", "Note", "Note Big", "Mini", "Square", "Square Big", "Big", "Tiny", "Dot" };

        // Tiny and Dot still render on existing states but are hidden in the original menu.
        /// <summary>Style names offered in the state menu, sorted alphabetically and excluding Tiny and Dot.</summary>
        private static readonly string[] VisibleStateStyles = StateStyleNames
            .Where(name => name != "Tiny" && name != "Dot").OrderBy(name => name, System.StringComparer.Ordinal).ToArray();

        private static bool IsStyle(string value) =>
            value.StartsWith("ce_", System.StringComparison.Ordinal) && StateStyleNames.Contains(value.Substring(3));

        internal static string StyleTag(string tags) =>
            string.IsNullOrEmpty(tags) ? "" : tags.Split(',').LastOrDefault(IsStyle) ?? "";

        internal static string WithStyle(string tags, string style)
        {
            var retained = (tags ?? "").Split(',').Where(tag => tag.Length > 0 && !IsStyle(tag));
            return string.Join(",", string.IsNullOrEmpty(style) ? retained : retained.Append(style));
        }

        internal static void StateMenu(AnimatorStateMachine machine, AnimatorState[] states)
        {
            var menu = new GenericMenu();
            var root = AnimatorGraphReflection.GraphAccessors.RootStateMachine;
            bool finish = EditingGraph(machine) && makeMultipleTransitionsMode;
            menu.AddItem(new GUIContent("Make Multiple Transitions"), finish, () =>
            {
                if (finish) FinishGraphEdit(root, machine,
                    states.Select(state => new AnimatorGraphReflection.GraphNodeRef(state)).ToArray());
                else StartMultiple(machine, states);
            });
            AddStateCommands(menu, root, machine, states);
            menu.ShowAsContext();
        }

        // Shared by the Shift right-click menu and the native state node menu.
        /// <summary>Adds state actions to the menu, including navigation into the clicked or active state’s blend tree through the Animator breadcrumb trail.</summary>
        private static void AddStateCommands(GenericMenu menu, AnimatorStateMachine root,
            AnimatorStateMachine machine, AnimatorState[] states, AnimatorGraphReflection.GraphNodeRef[] nodes = null)
        {
            var edited = states.Length == 1 ? states[0] : states.FirstOrDefault(s => s == Selection.activeObject);
            if (edited && edited.motion is BlendTree tree)
            {
                var tool = AnimatorGraphReflection.GraphAccessors.Tool;
                if (tool)
                {
                    menu.AddItem(new GUIContent("Edit BlendTree"), false, () =>
                        HarmonyLib.AccessTools.Method(tool.GetType(), "AddBreadCrumb").Invoke(tool, new object[] { edited, true }));
                    // The original inserts this at index 3 before adding Make Multiple at index 1.
                    if (nodes != null && menu.GetMenuItems() is { Count: > 5 } items)
                    {
                        var edit = items[items.Count - 1];
                        items.RemoveAt(items.Count - 1);
                        items.Insert(4, edit);
                    }
                }
                if (nodes == null && states.Length == 1) menu.AddItem(new GUIContent("Add Root Tree"), false, () => HarmonyPatchManager.WrapTree(tree));
            }
            var groups = machine.stateMachines.Where(c => Selection.Contains(c.stateMachine)).Select(c => c.stateMachine).ToArray();
            menu.AddItem(new GUIContent("Pack into StateMachine"), false, () => Pack(machine, states, groups));
            menu.AddSeparator("");
            if (nodes != null) AddNodeSelectionCommands(menu, machine, nodes, NodeKind.state);
            else
            {
                AddSelectEdges(menu, "Select Shared Transitions", Related(root, states, true, true));
                AddSelectEdges(menu, "Select Out Transitions", Related(root, states, false, true));
                AddSelectEdges(menu, "Select In Transitions", Related(root, states, true, false));
            }
            menu.AddSeparator("");
            AddStyleAndBehaviourCommands(menu, states, groups);
            if (nodes != null) return;

            // Keep the extra shortcuts in the dedicated state actions menu.
            menu.AddSeparator("");
            if (states.Length > 1)
            {
                menu.AddItem(new GUIContent("Align Vertical"), false, () => AlignSelected(machine, states, true));
                menu.AddItem(new GUIContent("Align Horizontal"), false, () => AlignSelected(machine, states, false));
            }
            menu.AddItem(new GUIContent("Make AnyTransition"), false, () =>
            {
                foreach (var state in states)
                    if (!root.anyStateTransitions.Any(t => t.destinationState == state))
                        root.AddAnyStateTransition(state);
            });
            var any = root.anyStateTransitions.Where(t => states.Contains(t.destinationState)).ToArray();
            if (any.Length > 0)
                menu.AddItem(new GUIContent("Remove AnyTransition"), false, () =>
                {
                    if (EditorUtility.DisplayDialog("Remove Any State transitions", $"Remove {any.Length} transitions?", "Remove", "Cancel"))
                        foreach (var transition in any) root.RemoveAnyStateTransition(transition);
                });
            menu.AddItem(new GUIContent("Quick Toggle"), false, () => QuickToggleWindow.Open(states));
        }

        private static void AddStyleAndBehaviourCommands(GenericMenu menu, AnimatorState[] states,
            AnimatorStateMachine[] groups)
        {
            var targets = states.Cast<UnityEngine.Object>().Concat(groups).ToArray();
            if (targets.Length == 0) return;
            var first = Selection.objects.FirstOrDefault(targets.Contains) ?? targets[0];
            menu.AddItem(new GUIContent("Behaviours/Copy"), false, () =>
            {
                var behaviours = first is AnimatorState state && state ? state.behaviours :
                    first is AnimatorStateMachine group && group ? group.behaviours : null;
                copiedBehaviours = behaviours?.Where(b => b).ToArray();
            });
            if (copiedBehaviours != null && copiedBehaviours.Any(b => b))
                menu.AddItem(new GUIContent("Behaviours/Paste"), false, () => PasteBehaviours(states, copiedBehaviours, groups));
            else menu.AddDisabledItem(new GUIContent("Behaviours/Paste"));
            menu.AddItem(new GUIContent("Behaviours/Remove"), false, () =>
            {
                if (!EditorUtility.DisplayDialog("Remove behaviours",
                    $"Remove all behaviours from {targets.Length} selected nodes?", "Remove", "Cancel")) return;
                // Detach first. A behaviour can also be referenced by a synced layer or another asset.
                Undo.RegisterCompleteObjectUndo(targets, "Remove behaviours");
                foreach (var state in states) state.behaviours = System.Array.Empty<StateMachineBehaviour>();
                foreach (var group in groups) group.behaviours = System.Array.Empty<StateMachineBehaviour>();
            });

            if (states.Length > 0)
                foreach (string style in VisibleStateStyles)
                {
                    string tag = "ce_" + style;
                    bool active = states.All(s => StyleTag(s.tag) == tag);
                    menu.AddItem(new GUIContent("Styles/" + style), active, () =>
                    {
                        Undo.RecordObjects(states, "Set state style");
                        foreach (var state in states)
                        {
                            state.tag = WithStyle(state.tag, active ? "" : tag);
                            EditorUtility.SetDirty(state);
                        }
                        AnimatorGraphReflection.GraphAccessors.Tool?.Repaint();
                    });
                }
        }

        private static void AddSelectEdges(GenericMenu menu, string label, AnimatorTransitionBase[] edges)
        {
            if (edges.Length == 0) menu.AddDisabledItem(new GUIContent(label));
            else menu.AddItem(new GUIContent(label), false, () => AddToSelection(edges));
        }

        // The clicked node controls which commands appear. Their operands are the
        // whole graph selection, including special nodes without a backing asset.
        private static void AddNodeSelectionCommands(GenericMenu menu, AnimatorStateMachine machine,
            AnimatorGraphReflection.GraphNodeRef[] nodes, NodeKind clicked)
        {
            void Add(string direction, bool incoming, bool outgoing)
            {
                var edges = NodeTransitions(machine, nodes, incoming, outgoing);
                menu.AddItem(new GUIContent($"Select {direction} Transitions"), false, () => AddToSelection(edges));
            }

            Add("Shared", true, true);
            if (clicked != NodeKind.exit) Add("Out", false, true);
            if (clicked == NodeKind.exit || clicked == NodeKind.state) Add("In", true, false);
        }

        private static AnimatorTransitionBase[] NodeTransitions(AnimatorStateMachine machine,
            AnimatorGraphReflection.GraphNodeRef[] nodes, bool incoming, bool outgoing)
        {
            var selected = nodes.Where(n => n.state).Select(n => n.state).ToArray();
            var states = new HashSet<AnimatorState>(selected);
            bool Has(NodeKind kind) => nodes.Any(n => n.nodeType == kind);
            bool exit = Has(NodeKind.exit);
            var result = new List<AnimatorTransitionBase>();
            // Select In scans ordinary sources in machine order. Out and Shared
            // follow selection order, then append the selected special sources.
            // Shared tests for a missing destination state, which also includes
            // sub-machine destinations. In tests specifically for an Exit transition.
            bool MatchesDestination(AnimatorStateTransition edge) =>
                states.Contains(edge.destinationState) || (exit && (outgoing ? edge.destinationState == null : edge.isExit));
            var sources = outgoing ? selected : machine.states.Select(child => child.state);
            foreach (var state in sources)
                foreach (var edge in state.transitions)
                    if (!incoming || MatchesDestination(edge)) result.Add(edge);

            // The original appends Entry before Any State for Out, and after it for Shared.
            if (outgoing && !incoming && Has(NodeKind.entry)) result.AddRange(machine.entryTransitions);
            if (outgoing && Has(NodeKind.any))
                result.AddRange(machine.anyStateTransitions.Where(t => incoming ? states.Contains(t.destinationState) : !IsLayerTag(t)));
            if (outgoing && incoming && Has(NodeKind.entry))
                result.AddRange(machine.entryTransitions.Where(t => states.Contains(t.destinationState)));
            return result.Distinct().ToArray();
        }

        private static void AddUnpackCommand(GenericMenu menu, string label, AnimatorStateMachine root,
            AnimatorStateMachine parent, AnimatorStateMachine[] groups)
        {
            var blocked = groups.Select(g => (group: g, reason: UnpackBlocker(root, parent, g)))
                .Where(b => b.reason != null).ToArray();
            if (blocked.Length == 0)
                menu.AddItem(new GUIContent(label), false, () => UnpackSelection(root, parent, groups));
            else
                menu.AddItem(new GUIContent(label + " (contents only)"), false, () =>
                {
                    if (ConfirmUnpackContents(blocked))
                        UnpackSelection(root, parent, groups, blocked.Select(b => b.group).ToArray());
                });
        }

        private static bool ConfirmUnpackContents(params (AnimatorStateMachine group, string reason)[] blocked) =>
            EditorUtility.DisplayDialog("Unpack contents only", string.Join("\n", blocked.Select(b =>
                $"{b.reason}. Moving the contents of {b.group.name} removes the group, its behaviours and its routing rules.")) +
                " Playback may change.", "Move contents and remove group", "Cancel");

        /// <summary>
        /// Unpacks every group in one Undo step. A group that cannot keep its routes stays packed unless
        /// it is in <paramref name="contentsOnly"/>.
        /// </summary>
        internal static void UnpackSelection(AnimatorStateMachine root, AnimatorStateMachine parent,
            AnimatorStateMachine[] groups, AnimatorStateMachine[] contentsOnly = null)
        {
            var remaining = groups.Distinct().ToList();
            Common.UndoGroup.Run(() =>
            {
                while (true)
                {
                    // Look again each time. Unpacking a group moves its nested groups into the parent.
                    var available = remaining.Where(g => g && parent.stateMachines.Any(c => c.stateMachine == g)).ToArray();
                    var next = available.FirstOrDefault(g => CanUnpack(root, parent, g));
                    bool contents = !next;
                    if (contents) next = available.FirstOrDefault(g => contentsOnly != null && contentsOnly.Contains(g));
                    if (!next) return;
                    remaining.Remove(next);
                    if (contents) UnpackContents(parent, next);
                    else Unpack(root, parent, next);
                }
            });
        }

        internal static void AlignSelected(AnimatorStateMachine machine, AnimatorState[] states, bool vertical)
        {
            var children = machine.states;
            var indices = Enumerable.Range(0, children.Length).Where(i => states.Contains(children[i].state))
                .OrderBy(i => vertical ? children[i].position.y : children[i].position.x).ToArray();
            if (indices.Length < 2) return;
            var origin = children[indices[0]].position;
            Undo.RecordObject(machine, "Align states");
            for (int i = 1; i < indices.Length; i++)
                children[indices[i]].position = origin + (vertical ? Vector3.up * 80 : Vector3.right * 240) * i;
            machine.states = children;
        }

        internal static void PasteBehaviours(AnimatorState[] states, StateMachineBehaviour[] originals,
            AnimatorStateMachine[] groups = null)
        {
            var targets = states.Cast<UnityEngine.Object>().Concat(groups ?? System.Array.Empty<AnimatorStateMachine>()).ToArray();
            Undo.RegisterCompleteObjectUndo(targets, "Paste behaviours");
            foreach (var target in targets)
                foreach (var original in originals.Where(b => b))
                {
                    var copy = target is AnimatorState state ? state.AddStateMachineBehaviour(original.GetType()) :
                        ((AnimatorStateMachine)target).AddStateMachineBehaviour(original.GetType());
                    EditorUtility.CopySerialized(original, copy);
                    EditorUtility.SetDirty(copy);
                }
        }

        private static Vector3 Center(ChildAnimatorState[] states, ChildAnimatorStateMachine[] groups)
        {
            var total = Vector3.zero;
            foreach (var item in states) total += item.position;
            foreach (var item in groups) total += item.position;
            return total / Mathf.Max(1, states.Length + groups.Length);
        }

        internal static AnimatorStateMachine Pack(AnimatorStateMachine parent, AnimatorState[] selected,
            params AnimatorStateMachine[] selectedGroups)
        {
            var moving = parent.states.Where(c => selected.Contains(c.state)).ToArray();
            var nested = parent.stateMachines.Where(c => selectedGroups.Contains(c.stateMachine)).ToArray();
            if (moving.Length + nested.Length == 0) return null;
            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Pack states");
            Undo.RegisterCompleteObjectUndo(parent, "Pack states");
            var initial = parent.defaultState;
            var child = parent.AddStateMachine("New StateMachine", Center(moving, nested));
            child.states = moving;
            child.stateMachines = nested;
            foreach (var entry in nested)
            {
                var routes = parent.GetStateMachineTransitions(entry.stateMachine);
                parent.SetStateMachineTransitions(entry.stateMachine, System.Array.Empty<AnimatorTransition>());
                child.SetStateMachineTransitions(entry.stateMachine, routes);
            }
            parent.stateMachines = parent.stateMachines.Where(c => !selectedGroups.Contains(c.stateMachine)).ToArray();
            child.defaultState = selected.Contains(initial) ? initial :
                moving.Length > 0 ? moving[0].state : nested[0].stateMachine.defaultState;
            parent.states = parent.states.Where(c => !selected.Contains(c.state)).ToArray();
            if (initial) parent.defaultState = initial;
            Undo.CollapseUndoOperations(group);
            Selection.activeObject = child;
            return child;
        }

        private static void GroupMenu(AnimatorStateMachine root, AnimatorStateMachine parent)
        {
            var menu = new GenericMenu();
            var groups = parent.stateMachines.Select(c => c.stateMachine).ToArray();
            var selected = groups.Where(g => Selection.Contains(g)).ToArray();
            if (selected.Length > 0)
            {
                var states = SelectedStatesIn(parent);
                menu.AddItem(new GUIContent("Pack selection"), false, () => Pack(parent, states, selected));
                if (selected.Length > 1) AddUnpackCommand(menu, "Unpack selection", root, parent, selected);
                menu.AddSeparator("");
            }
            foreach (var child in groups)
            {
                var blocker = UnpackBlocker(root, parent, child);
                if (blocker == null)
                    menu.AddItem(new GUIContent(child.name), false, () => Unpack(root, parent, child));
                else
                {
                    menu.AddDisabledItem(new GUIContent($"{child.name} ({blocker})"));
                    menu.AddItem(new GUIContent($"Unpack contents only/{child.name}"), false, () =>
                    {
                        if (ConfirmUnpackContents((child, blocker))) UnpackContents(parent, child);
                    });
                }
            }
            menu.ShowAsContext();
        }

        // The original Unpack action delegates to Unity's native graph moves.
        // Keep this explicit for groups whose routing cannot be preserved.
        internal static void UnpackContents(AnimatorStateMachine parent, AnimatorStateMachine child)
        {
            if (!parent || !child || !parent.stateMachines.Any(c => c.stateMachine == child)) return;
            var move = HarmonyLib.AccessTools.Method(typeof(AnimatorStateMachine), "MoveState");
            var moveGroup = HarmonyLib.AccessTools.Method(typeof(AnimatorStateMachine), "MoveStateMachine");
            if (move == null || moveGroup == null) throw new System.MissingMethodException("Unity Animator move operations unavailable");
            var states = child.states;
            var groups = child.stateMachines;
            var offset = parent.stateMachines.First(c => c.stateMachine == child).position - Center(states, groups);
            var positions = states.ToDictionary(c => (Object)c.state, c => c.position + offset);
            foreach (var item in groups) positions.Add(item.stateMachine, item.position + offset);
            Undo.IncrementCurrentGroup();
            int undo = Undo.GetCurrentGroup();
            Undo.RegisterCompleteObjectUndo(new Object[] { parent, child }, "Unpack contents");
            try
            {
                foreach (var item in states) move.Invoke(child, new object[] { item.state, parent });
                foreach (var item in groups) moveGroup.Invoke(child, new object[] { item.stateMachine, parent });
                parent.RemoveStateMachine(child);
                var result = parent.states;
                var nested = parent.stateMachines;
                for (int i = 0; i < result.Length; i++)
                    if (positions.TryGetValue(result[i].state, out var point)) result[i].position = point;
                for (int i = 0; i < nested.Length; i++)
                    if (positions.TryGetValue(nested[i].stateMachine, out var location)) nested[i].position = location;
                parent.states = result;
                parent.stateMachines = nested;
                Undo.CollapseUndoOperations(undo);
                Selection.activeObject = parent;
            }
            catch
            {
                Undo.RevertAllDownToGroup(undo);
                throw;
            }
        }

        // A machine's own entry/exit logic cannot simply be moved to the parent.
        // Resolve unconditional routes and retain transitions owned by its children.
        internal static string UnpackBlocker(AnimatorStateMachine root, AnimatorStateMachine parent, AnimatorStateMachine child)
        {
            if (!root || !parent || !child || !parent.stateMachines.Any(c => c.stateMachine == child))
                return "Group no longer present";
            if (child.behaviours.Length != 0) return "Group has behaviours";
            var entries = child.entryTransitions;
            if (entries.Length > 1 || entries.Any(t => t.conditions.Length != 0 || t.mute || t.solo ||
                t.isExit || !t.destinationState || !child.states.Any(s => s.state == t.destinationState)))
                return "Group has entry rules";
            if (child.anyStateTransitions.Length > 0 && root != parent) return "Any State needs a layer root";
            var routes = parent.GetStateMachineTransitions(child);
            if (routes.Length > 1 || routes.Any(t => t.conditions.Length != 0 || t.mute || t.solo ||
                t.destinationStateMachine == child || (!t.isExit && !t.destinationState && !t.destinationStateMachine)))
                return "Group has conditional exit routes";
            if (!child.defaultState && entries.Length == 0)
            {
                bool incoming = false;
                root.ForEachTransition(e => incoming |= e.transition.destinationStateMachine == child);
                if (incoming) return "Group has no default state for incoming transitions";
            }
            return null;
        }

        internal static bool CanUnpack(AnimatorStateMachine root, AnimatorStateMachine parent, AnimatorStateMachine child)
            => UnpackBlocker(root, parent, child) == null;

        internal static void Unpack(AnimatorStateMachine root, AnimatorStateMachine parent, AnimatorStateMachine child)
        {
            if (!CanUnpack(root, parent, child)) return;
            const string label = "Unpack states";
            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName(label);
            Undo.RegisterCompleteObjectUndo(new Object[] { parent, child }, label);
            var route = parent.GetStateMachineTransitions(child).FirstOrDefault();
            var initial = parent.defaultState;
            var states = child.states;
            var nested = child.stateMachines;
            var anchor = parent.stateMachines.First(c => c.stateMachine == child).position;
            var delta = anchor - Center(states, nested);
            for (int i = 0; i < states.Length; i++) states[i].position += delta;
            for (int i = 0; i < nested.Length; i++) nested[i].position += delta;
            var names = new HashSet<string>(parent.states.Select(c => c.state.name)
                .Concat(parent.stateMachines.Where(c => c.stateMachine != child).Select(c => c.stateMachine.name)));
            foreach (var item in states.Select(c => (Object)c.state).Concat(nested.Select(c => (Object)c.stateMachine)))
            {
                string name = item.name;
                int suffix = 1;
                while (!names.Add(name)) name = item.name + " " + suffix++;
                if (name == item.name) continue;
                Undo.RecordObject(item, label);
                item.name = name;
            }

            root.ForEachTransition(e =>
            {
                var edge = e.transition;
                if (edge.destinationStateMachine != child) return;
                Undo.RecordObject(edge, label);
                edge.destinationStateMachine = null;
                edge.destinationState = child.entryTransitions.FirstOrDefault()?.destinationState ?? child.defaultState;
            });
            if (route && !route.isExit)
                child.ForEachTransition(e =>
                {
                    var edge = e.transition;
                    if (!edge.isExit) return;
                    Undo.RecordObject(edge, label);
                    edge.isExit = false;
                    if (route.destinationState) edge.destinationState = route.destinationState;
                    else edge.destinationStateMachine = route.destinationStateMachine;
                }, false);

            parent.states = parent.states.Concat(states).ToArray();
            parent.stateMachines = parent.stateMachines.Concat(nested).ToArray();
            foreach (var entry in nested)
            {
                var machine = entry.stateMachine;
                var edges = child.GetStateMachineTransitions(machine);
                child.SetStateMachineTransitions(machine, System.Array.Empty<AnimatorTransition>());
                parent.SetStateMachineTransitions(machine, edges);
            }
            parent.anyStateTransitions = parent.anyStateTransitions.Concat(child.anyStateTransitions).ToArray();
            child.anyStateTransitions = System.Array.Empty<AnimatorStateTransition>();
            child.states = System.Array.Empty<ChildAnimatorState>();
            child.stateMachines = System.Array.Empty<ChildAnimatorStateMachine>();
            if (route) parent.RemoveStateMachineTransition(child, route);
            parent.RemoveStateMachine(child);
            if (initial) parent.defaultState = initial;
            Undo.CollapseUndoOperations(group);
            Selection.activeObject = parent;
        }
    }
}
