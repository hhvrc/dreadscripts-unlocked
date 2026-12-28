// Reconstructed from: reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/ControllerEditor.cs
//
//   SyncSelection -> SyncSelection, line 5178
//
// Line numbers are relative to the decompiled snapshot audited on 2026-12-27; the member names are
// the durable reference.
//
// DELIBERATE DEVIATION
// * The export's opening licence check (lines 7340-7347) is not ported.
// * Animation clip switching (lines 7348-7351) is a separate selectionChanged handler, SwitchClip in
//   HarmonyPatchManager.Graph.cs. It skips locked, sequencer-linked, recording and playing windows.
// * selectedTransitions also takes transition assets from Selection, drops nulls and removes
//   duplicates. The export reads only the selected graph edges (line 7408).
// * The Entry and Any State flags follow the live selection. The export keeps them latched while
//   making multiple transitions (lines 7362-7365 and 7388-7398). StartMultiple in GraphActions
//   captures the source states, machines, Any State and Entry when the mode starts.
// * Condition editors are rebuilt on each call and follow selection order. The export keeps the
//   editors of transitions that stay selected, lists them first and appends new ones (lines
//   7424-7448).
// * The state property bank and parameter driver bindings (lines 7452 and 7465) are not refreshed.
//   StateSection reads both while drawing.
// * SyncOpenGraph first moves the graph to the window's breadcrumbs. Right after a layer change the
//   export still reads the nodes and edges of the previous layer here.
//
// NOTES
// Rebuilding replaces row instances. ConditionMultiEditor.SetParameter, SetMode and SetThreshold
// write through ApplyToAll to transition.conditions. The constructor reads those values back.
// Matched flags are reset during intersection and mixed flags are derived from the selected rows.
//
// Text still being typed is not tied to a row instance. Unity's delayed text fields keep it by
// control ID, so it carries over when the layout is unchanged, as with the export's kept rows.
//
// Unity copies Selection to the graph's edge selection mostly while drawing the graph. Its Animator
// selection callback does so only for states and state transitions. After the selection is changed
// from this window to or from Entry or machine transitions, selectedTransitionEdits may describe
// the previous arrows until the next focus or selection event. The export reads the same data at
// the same point, so it has the same limit.
//
// The export stops partway here when a blend tree is open with an edge selected. SelectedEdges is
// empty there, so this method completes.
//
// Audit status: VERIFIED -- the whole method was compared with lines 7338-7471 on 2026-12-28. The order
// of native selection callbacks and repaints was not checked in Unity.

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
        #region Selection sync

        /// <summary>
        /// Re-reads everything the tool derives from the current selection: the graph's own node and
        /// edge selection, the Unity object selection, and the caches and editors built from both.
        /// </summary>
        /// <remarks>
        /// <para>
        /// This is the tool's single entry point for "the selection changed". It is called from
        /// <c>OnFocus</c> and from Unity's <see cref="Selection.selectionChanged"/>, and it is
        /// deliberately a full rebuild rather than an incremental update: the graph selection lives
        /// behind reflection into Unity's own <c>GraphGUI</c> and offers no change notification, so
        /// there is nothing to diff against except the previous answer.
        /// </para>
        /// <para>
        /// The graph selection and the Unity selection are not the same set and neither contains the
        /// other. Entry, Any State and Exit are graph nodes with no asset behind them, so they can
        /// never appear in <see cref="Selection.objects"/>; conversely a state selected from the
        /// Project window is in the Unity selection without the graph knowing. Both are read here,
        /// which is why the method is long.
        /// </para>
        /// <para>
        /// Condition rows are rebuilt from the selected transitions, including transitions
        /// that remain selected. The shared rows reflect the new selection's mixed values.
        /// </para>
        /// </remarks>
        private static void SyncSelection()
        {
            // A rename typed onto a graph node is committed, not discarded, when the selection moves
            // away from it -- so the overlay ends with acceptChanges: true.
            CommitStateRename();

            SyncOpenGraph();

            // --- the graph's own selection -------------------------------------------------------

            selectedNodes = AnimatorGraphReflection.GraphAccessors.SelectedNodes?.ToList()
                            ?? emptyNodeSelection;

            // One edge is drawn per pair of nodes and may carry several transitions, so the edit list
            // is generally longer than the edge list.
            selectedTransitionEdits = new List<AnimatorGraphReflection.TransitionEditionInfo>();
            foreach (var edge in AnimatorGraphReflection.GraphAccessors.SelectedEdges)
            {
                selectedTransitionEdits.AddRange(edge.Transitions);
            }

            hasStateTransitionSelected = false;
            hasPlainTransitionSelected = false;

            // StartMultiple owns the source snapshot. Panel actions always use the live selection.
            entryNodeSelected = selectedNodes.Any(n => n.Node == AnimatorGraphReflection.GraphAccessors.EntryNode.Node);
            anyStateNodeSelected = selectedNodes.Any(n => n.Node == AnimatorGraphReflection.GraphAccessors.AnyStateNode.Node);
            exitNodeSelected = selectedNodes.Any(
                n => n.Node == AnimatorGraphReflection.GraphAccessors.ExitNode.Node);

            // --- the Unity selection -------------------------------------------------------------

            // Whether the pinned transition is still selected. If it is not, the pin is dropped
            // below, so the condition editor falls back to the whole selection.
            bool focusedTransitionStillSelected = false;

            foreach (UnityEngine.Object selected in Selection.objects.WhereNotNull())
            {
                if (HasFocusedTransition)
                {
                    focusedTransitionStillSelected |= selected == focusedTransition.transition;
                }

                // Exact type tests, not `is`: AnimatorStateTransition derives from
                // AnimatorTransitionBase alongside AnimatorTransition, and the two drive different
                // inspectors, so the distinction has to be exact.
                Type type = selected.GetType();
                if (type == typeof(AnimatorStateTransition))
                {
                    hasStateTransitionSelected = true;
                }
                else if (type == typeof(AnimatorTransition))
                {
                    hasPlainTransitionSelected = true;
                }

                // Both kinds found and the pin accounted for: nothing further can change.
                if (hasStateTransitionSelected && hasPlainTransitionSelected
                    && (!HasFocusedTransition || focusedTransitionStillSelected))
                {
                    break;
                }
            }

            if (!focusedTransitionStillSelected)
            {
                focusedTransition = default(AnimatorGraphReflection.TransitionEditionInfo);
            }

            // The Exit node's incoming transitions back the "select every exit transition" shortcut.
            // Left at its previous value when there is no graph rather than cleared, as shipped.
            var exitNode = AnimatorGraphReflection.GraphAccessors.ExitNode;
            if (exitNode != null && exitNode.Node != null)
            {
                exitNodeIncomingTransitions = exitNode.IncomingTransitions.ToArray();
            }

            // Object selections also participate in condition editing and force the section open.
            AnimatorTransitionBase[] selectedTransitionAssets =
                Selection.GetFiltered<AnimatorTransitionBase>(SelectionMode.Editable);

            selectedTransitions = selectedTransitionEdits.Select(t => t.transition).Concat(selectedTransitionAssets).Where(t => t).Distinct().ToList();

            // Intersect the selected transitions here. RefreshSharedConditions repeats this after edits.
            sharedConditionEditors = BuildSharedConditionEditors(selectedTransitions);

            AnimatorState[] selectedStateAssets = Selection.GetFiltered<AnimatorState>(SelectionMode.Editable);
            selectedStates = selectedStateAssets.ToList();

            // A multi-object SerializedObject over the selected states, or null when there are none:
            // the state inspector's whole property bank hangs off this one object.
            selectedStatesSerialized = selectedStates.Count > 0
                ? new SerializedObject(selectedStateAssets)
                : null;

            selectedStateMachines = Selection.GetFiltered<AnimatorStateMachine>(SelectionMode.Editable);

            // A retained transition can have new conditions after merging or editing.
            RebuildAllConditionEditors();

            // Both row sets have just been replaced wholesale, and a ReorderableList binds to the
            // IList it was constructed from, so the list has to be rebuilt rather than repainted.
            RebuildConditionList();

            selectedStateTransitions =
                Selection.GetFiltered<AnimatorStateTransition>(SelectionMode.Editable).ToList();

            // In this order, and not the other way round: re-pointing the SerializedObject
            // invalidates every property handle taken from the old one.
            RebuildTransitionInspector();
            RefreshTransitionProperties();

            RefreshParameterNames();

            if (AnimatorTypeCache.IsVRCSDKAvailable())
            {
                RefreshTrackingControlEditor();
            }

            // Both sections are sticky: the setting forces them open, and so does having something
            // of that kind selected, but nothing here closes a section the setting has opened.
            transitionSectionVisible = (bool)EditorSettings.Instance.editingTransitions
                                       || selectedTransitionAssets.Length != 0;
            stateSectionVisible = (bool)EditorSettings.Instance.editingStates
                                  || selectedStates.Count > 0;

            RepaintWindow();
        }

        #endregion
    }
}
