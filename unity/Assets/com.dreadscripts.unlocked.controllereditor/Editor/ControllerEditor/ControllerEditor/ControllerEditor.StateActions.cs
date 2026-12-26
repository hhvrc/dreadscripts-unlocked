using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace DreadScripts.ControllerEditor
{
    internal partial class ControllerEditor
    {
        [MenuItem("DreadTools/Controller Editor/State Actions %#g")]
        private static void SelectedStateMenu()
        {
            var machine = ActiveStateMachine;
            if (!machine) return;
            var states = machine.states.Select(c => c.state).Where(s => Selection.Contains(s)).ToArray();
            if (states.Length > 0) StateMenu(machine, states);
            else if (machine.stateMachines.Any(c => Selection.Contains(c.stateMachine))) GroupMenu(RootStateMachine, machine);
        }

        internal static bool OpenStateMenu(AnimatorState clicked)
        {
            var machine = ActiveStateMachine;
            if (!machine || !machine.states.Any(c => c.state == clicked)) return false;
            StateMenu(machine, Selection.Contains(clicked)
                ? machine.states.Select(c => c.state).Where(s => Selection.Contains(s)).ToArray()
                : new[] { clicked });
            return true;
        }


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

        private static bool IsStyle(string value) =>
            value.StartsWith("ce_", System.StringComparison.Ordinal) && StateStyleNames.Contains(value.Substring(3));

        internal static string StyleTag(string tags) =>
            string.IsNullOrEmpty(tags) ? "" : tags.Split(',').FirstOrDefault(IsStyle) ?? "";

        internal static string WithStyle(string tags, string style)
        {
            var retained = (tags ?? "").Split(',').Where(tag => tag.Length > 0 && !IsStyle(tag));
            return string.Join(",", string.IsNullOrEmpty(style) ? retained : retained.Append(style));
        }

        internal static void StateMenu(AnimatorStateMachine machine, AnimatorState[] states)
        {
            var menu = new GenericMenu();
            if (states.Length == 1 && states[0].motion is BlendTree tree)
            {
                var tool = AnimatorGraphReflection.GraphAccessors.Tool;
                if (tool) menu.AddItem(new GUIContent("Edit BlendTree"), false, () =>
                    HarmonyLib.AccessTools.Method(tool.GetType(), "AddBreadCrumb").Invoke(tool, new object[] { states[0], true }));
                menu.AddItem(new GUIContent("Add Root Tree"), false, () => HarmonyPatchManager.WrapTree(tree));
            }
            var root = RootStateMachine;
            void SelectEdges(string label, bool incoming, bool outgoing)
            {
                var edges = Related(root, states, incoming, outgoing);
                if (edges.Length == 0) menu.AddDisabledItem(new GUIContent(label));
                else menu.AddItem(new GUIContent(label), false, () => Selection.objects = edges);
            }
            SelectEdges("Select In Transitions", true, false);
            SelectEdges("Select Out Transitions", false, true);
            SelectEdges("Select Shared Transitions", true, true);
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
            var groups = machine.stateMachines.Where(c => Selection.Contains(c.stateMachine)).Select(c => c.stateMachine).ToArray();
            menu.AddItem(new GUIContent("Pack into StateMachine"), false, () => Pack(machine, states, groups));
            foreach (string style in StateStyleNames.Prepend("Default"))
            {
                string tag = style == "Default" ? "" : "ce_" + style;
                menu.AddItem(new GUIContent("Styles/" + style), states.All(s => StyleTag(s.tag) == tag), () =>
                {
                    Undo.RecordObjects(states, "Set state style");
                    foreach (var state in states) state.tag = WithStyle(state.tag, tag);
                });
            }
            menu.AddItem(new GUIContent("Quick Toggle"), false, () => QuickToggleWindow.Open(states));
            if (states.Length == 1)
                menu.AddItem(new GUIContent("Behaviours/Copy"), false, () =>
                    copiedBehaviours = states[0].behaviours.Where(b => b).ToArray());
            if (copiedBehaviours != null && copiedBehaviours.Any(b => b))
                menu.AddItem(new GUIContent("Behaviours/Paste"), false, () => PasteBehaviours(states, copiedBehaviours));
            menu.AddItem(new GUIContent("Behaviours/Remove"), false, () =>
            {
                if (!EditorUtility.DisplayDialog("Remove behaviours", $"Remove all behaviours from {states.Length} states?", "Remove", "Cancel")) return;
                foreach (var state in states)
                    for (int i = state.behaviours.Length - 1; i >= 0; i--) state.RemoveBehaviourAt(i, true);
            });
            menu.ShowAsContext();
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

        internal static void PasteBehaviours(AnimatorState[] states, StateMachineBehaviour[] originals)
        {
            foreach (var state in states)
                foreach (var original in originals.Where(b => b))
                {
                    var copy = state.AddStateMachineBehaviour(original.GetType());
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
                var states = parent.states.Select(c => c.state).Where(s => Selection.Contains(s)).ToArray();
                menu.AddItem(new GUIContent("Pack selection"), false, () => Pack(parent, states, selected));
                if (selected.Length > 1 && selected.All(g => CanUnpack(root, parent, g)))
                    menu.AddItem(new GUIContent("Unpack selection"), false, () =>
                    {
                        Undo.IncrementCurrentGroup();
                        int undo = Undo.GetCurrentGroup();
                        foreach (var group in selected) Unpack(root, parent, group);
                        Undo.CollapseUndoOperations(undo);
                    });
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
                        if (EditorUtility.DisplayDialog("Unpack contents only",
                            $"{blocker}. Moving the contents of {child.name} removes the group, its behaviours and its routing rules. Playback may change.",
                            "Move contents and remove group", "Cancel")) UnpackContents(parent, child);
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
