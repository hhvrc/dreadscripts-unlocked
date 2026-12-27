// Reconstructed from: reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/ControllerEditor.cs
// Historical port notes and mappings are archived at Git revision 306bc36.
// Audit status: UNAUDITED -- recheck against the export before verifying.

using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace DreadScripts.ControllerEditor
{
    internal partial class ControllerEditor : EditorWindow
    {
        #region Transition merge and split

        // Explicit selections can include a route into a deeper child machine.
        /// <summary>Filters the root machine's Any State transitions by the supplied list or the current selection.</summary>
        private static List<AnimatorStateTransition> SelectedAnyStateTransitions(
            List<AnimatorStateTransition> transitions = null)
        {
            var selected = transitions ?? selectedStateTransitions;
            return RootStateMachine.anyStateTransitions.Where(selected.Contains).ToList();
        }

        private static IEnumerable<AnimatorStateTransition> VisibleAnyStateTransitions()
        {
            var root = RootStateMachine;
            var machine = ActiveStateMachine;
            if (!root || !machine) yield break;
            var states = machine.states;
            var children = machine.stateMachines;
            foreach (var edge in root.anyStateTransitions)
                if ((edge.destinationState && states.Any(s => s.state == edge.destinationState)) ||
                    (edge.destinationStateMachine && children.Any(c => c.stateMachine == edge.destinationStateMachine)))
                    yield return edge;
        }

        /// <summary>The selected transitions that are entry transitions of the machine on screen.</summary>
        /// <param name="transitions">The set to filter; the current transition selection when omitted.</param>
        private static List<AnimatorTransitionBase> SelectedEntryTransitions(
            List<AnimatorTransitionBase> transitions = null)
        {
            if (transitions == null)
            {
                transitions = selectedTransitions;
            }

            return transitions.Where(t => ActiveStateMachine.entryTransitions.Contains(t)).ToList();
        }

        /// <summary>
        /// Buckets <paramref name="transitions"/> by the state they leave, dropping states that own
        /// none of them.
        /// </summary>
        /// <param name="transitions">The set to bucket; the current state-transition selection when omitted.</param>
        /// <remarks>
        /// Each transition lands in exactly one bucket: the working set has each bucket's contents
        /// removed from it as the bucket is filled, so a transition already claimed cannot be
        /// claimed again by a later state. Only states of the machine on screen are considered.
        /// </remarks>
        private static (AnimatorState, List<AnimatorStateTransition>)[] GroupStateTransitionsBySource(
            List<AnimatorStateTransition> transitions = null)
        {
            var remaining = (transitions ?? selectedStateTransitions).Where(t => t).Distinct().ToList();
            var groups = new List<(AnimatorState, List<AnimatorStateTransition>)>();
            foreach (var child in ActiveStateMachine.states)
            {
                if (remaining.Count == 0) break;
                if (!child.state) continue;
                var edges = child.state.transitions.ToHashSet();
                var owned = remaining.Where(edges.Contains).ToList();
                if (owned.Count == 0) continue;
                groups.Add((child.state, owned));
                remaining.RemoveAll(edges.Contains);
            }
            return groups.ToArray();
        }

        /// <summary>
        /// A new <see cref="AnimatorStateTransition"/> with the same serialised state as
        /// <paramref name="transition"/>, added to the same asset and registered for undo.
        /// </summary>
        /// <remarks>
        /// The copy is not attached to anything; the caller decides where it goes. Its
        /// <see cref="UnityEngine.Object.hideFlags"/> are re-applied after the copy because CopySerialized does
        /// not carry them.
        /// </remarks>
        private static AnimatorStateTransition DuplicateAsStateTransition<T>(T transition)
            where T : AnimatorTransitionBase
        {
            AnimatorStateTransition copy = new AnimatorStateTransition();
            EditorUtility.CopySerialized(transition, copy);
            Undo.RegisterCreatedObjectUndo(copy, "DuplicatedTransition");
            AssetDatabase.AddObjectToAsset(copy, AssetDatabase.GetAssetPath(transition));
            copy.hideFlags = transition.hideFlags;
            return copy;
        }

        internal static List<T>[] GroupByDestination<T>(IEnumerable<T> transitions) where T : AnimatorTransitionBase =>
            transitions.GroupBy(t => (t.destinationState, t.destinationStateMachine, t.isExit))
                .Select(group => group.ToList()).ToArray();

        private static AnimatorTransitionBase CopyRoute(AnimatorTransitionBase edge, bool anyState)
        {
            AnimatorTransitionBase copy = anyState
                ? AddMatchingAnyTransition(RootStateMachine, edge)
                : (AnimatorTransitionBase)AddMatchingEntryTransition(ActiveStateMachine, edge);
            EditorUtility.CopySerialized(edge, copy);
            return copy;
        }

        // Preserve the first edge's identity, position, settings and destination.
        // Only remove redundant routes after all their conditions have been copied.
        /// <summary>Combines conditions on the first transition of a nonempty route group and removes the other transitions. A single transition is returned unchanged.</summary>
        internal static T MergeRoute<T>(List<T> group, Action<T> remove) where T : AnimatorTransitionBase
        {
            var first = group[0];
            if (group.Count == 1) return first;
            Undo.RecordObject(first, "Merge transition conditions");
            first.conditions = group.SelectMany(edge => edge.conditions).ToArray();
            for (int i = 1; i < group.Count; i++) remove(group[i]);
            return first;
        }

        /// <summary>
        /// Collapse matching routes while preserving first-seen order and every condition.
        /// </summary>
        private static void MergeTransitions()
        {
            List<AnimatorTransitionBase> merged = new List<AnimatorTransitionBase>();

            (AnimatorState, List<AnimatorStateTransition>)[] bySource =
                GroupStateTransitionsBySource(selectedStateTransitions);
            List<AnimatorStateTransition> anyStateTransitions = SelectedAnyStateTransitions();
            List<AnimatorTransitionBase> entryTransitions = SelectedEntryTransitions();

            // Snapshot every route before removing any edges. Exit and submachine
            // transitions both have a null destinationState.
            var byEndpoints = bySource.Select(pair =>
                (source: pair.Item1, groups: GroupByDestination(pair.Item2))).ToArray();
            var root = RootStateMachine;
            var active = ActiveStateMachine;
            var anyGroups = GroupByDestination(anyStateTransitions);
            var entryGroups = GroupByDestination(entryTransitions);

            foreach (var pair in byEndpoints)
                foreach (var group in pair.groups)
                    merged.Add(MergeRoute(group, pair.source.RemoveTransition));
            foreach (var group in anyGroups)
                merged.Add(MergeRoute(group, edge => root.RemoveAnyStateTransition(edge)));
            foreach (var group in entryGroups)
                merged.Add(MergeRoute(group, edge => active.RemoveEntryTransition((AnimatorTransition)edge)));

            FinishMergeOrSplit(merged);
        }

        private static void FinishMergeOrSplit(List<AnimatorTransitionBase> results)
        {
            RefreshEdges(ActiveStateMachine);
            Selection.objects = Selection.objects.Concat(results).Where(item => item).Distinct().ToArray();
            EditorUtility.SetDirty(ActiveController);
        }

        /// <summary>
        /// Replaces one transition with one copy per condition it carries, each keeping a
        /// single condition.
        /// </summary>
        /// <param name="transition">The transition to split. Left alone if it has no conditions.</param>
        /// <param name="created">Collects what the operation ends up selecting.</param>
        /// <param name="duplicate">Creates each copy.</param>
        /// <param name="remove">Removes the original once every copy exists.</param>
        /// <param name="attach">Attaches a copy after its condition is set, when <paramref name="duplicate"/> does not.</param>
        private static void SplitTransition<T>(AnimatorTransitionBase transition, List<AnimatorTransitionBase> created,
            Func<T> duplicate, Action remove, Action<T> attach = null) where T : AnimatorTransitionBase
        {
            // Nothing to split a conditionless transition along, and removing it would lose it.
            var conditions = transition.conditions;
            if (conditions.Length == 0) return;

            foreach (var condition in conditions)
            {
                T copy = duplicate();
                copy.conditions = new[] { condition };
                attach?.Invoke(copy);
                created.Add(copy);
            }

            remove();
        }

        /// <summary>Splits an entry transition in the active state machine and collects the resulting routes.</summary>
        private static void SplitEntryTransition(AnimatorTransitionBase transition, List<AnimatorTransitionBase> created) =>
            SplitTransition(transition, created, () => CopyRoute(transition, anyState: false),
                () => ActiveStateMachine.RemoveEntryTransition((AnimatorTransition)transition));

        /// <summary>Splits an Any State transition in the root state machine and collects the resulting routes.</summary>
        private static void SplitAnyStateTransition(AnimatorStateTransition transition, List<AnimatorTransitionBase> created) =>
            SplitTransition(transition, created, () => CopyRoute(transition, anyState: true),
                () => RootStateMachine.RemoveAnyStateTransition(transition));

        /// <param name="source">The state the transition leaves, which the copies are added to.</param>
        private static void SplitStateTransition(AnimatorStateTransition transition, AnimatorState source,
            List<AnimatorTransitionBase> created) =>
            SplitTransition(transition, created, () => DuplicateAsStateTransition(transition),
                () => source.RemoveTransition(transition), copy => source.AddTransition(copy));

        /// <summary>
        /// Splits every selected transition into one transition per condition, and selects the
        /// results.
        /// </summary>
        /// <remarks>
        /// With a transition focused, only that one is split, and the kind test in front of it is
        /// what decides which of the three helpers applies: an entry transition of the current
        /// machine, an Any State transition of it, or -- failing both -- a state transition, whose
        /// source state is found by searching the machine's states for the one that owns it.
        /// </remarks>
        private static void SplitTransitions()
        {
            List<AnimatorTransitionBase> created = new List<AnimatorTransitionBase>();

            if (HasFocusedTransition)
            {
                var edge = focusedTransition.transition;
                if (ActiveStateMachine.entryTransitions.Contains(edge))
                    SplitEntryTransition(edge, created);
                else if (edge is AnimatorStateTransition stateEdge)
                {
                    if (RootStateMachine.anyStateTransitions.Contains(stateEdge))
                        SplitAnyStateTransition(stateEdge, created);
                    else
                    {
                        var source = ActiveStateMachine.states.FirstOrDefault(c => c.state.transitions.Contains(stateEdge)).state;
                        if (source) SplitStateTransition(stateEdge, source, created);
                    }
                }
            }
            else
            {
                (AnimatorState, List<AnimatorStateTransition>)[] bySource =
                    GroupStateTransitionsBySource(selectedStateTransitions);
                List<AnimatorStateTransition> anyStateTransitions =
                    SelectedAnyStateTransitions(selectedStateTransitions);
                List<AnimatorTransitionBase> entryTransitions = SelectedEntryTransitions(selectedTransitions);

                foreach (var (source, edges) in bySource)
                    foreach (var edge in edges)
                        SplitStateTransition(edge, source, created);
                foreach (var edge in anyStateTransitions) SplitAnyStateTransition(edge, created);
                foreach (var edge in entryTransitions) SplitEntryTransition(edge, created);
            }

            FinishMergeOrSplit(created);
        }

        #endregion
    }
}
