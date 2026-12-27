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
        /// The one place a rebuild is avoided is the condition editors: those are diffed rather than
        /// recreated, because each row carries per-row UI state (its mixed-value flags and the value
        /// being typed) that must survive a selection change which keeps the transition it edits.
        /// </para>
        /// <para>
        /// See the file header for the licence gate that wrapped this body and for the two calls
        /// still deferred on unported targets.
        /// </para>
        /// </remarks>
        private static void SyncSelection()
        {
            // A rename typed onto a graph node is committed, not discarded, when the selection moves
            // away from it -- so the overlay ends with acceptChanges: true.
            stateRenameOverlay?.EndRename(acceptChanges: true);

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

            // Transitions selected as objects, as opposed to selected as graph arrows. Only their
            // count is used, at the very end, to force the transition section open.
            AnimatorTransitionBase[] selectedTransitionAssets =
                Selection.GetFiltered<AnimatorTransitionBase>(SelectionMode.Editable);

            selectedTransitions = selectedTransitionEdits.Select(t => t.transition).Concat(selectedTransitionAssets).Where(t => t).Distinct().ToList();

            // The only writer of the "Shared Conditions" rows: the conditions every selected
            // transition has in common. The "All Conditions" rows are built inline further down.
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
