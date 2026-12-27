// Reconstructed from: reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/ControllerEditor.cs
//
//   SortVisitor     -> CopyConditions, line 13005
//   RegisterVisitor -> PasteConditions, line 13022
//
// Line numbers are relative to the decompiled snapshot at the time of the port;
// the member names are the durable reference.
//
// ==================================== NOTES ===================================================
//
// The condition clipboard: the pair behind the copy and paste icons in the condition list's header
// (ControllerEditor.ConditionListHeader.cs). The clipboard itself is the static
// `copiedConditions`, owned by ControllerEditor.State.cs.
//
// Copy takes whatever the header is showing -- the focused transition's conditions, or the shared
// set, or the whole selection's set -- and paste puts them on whatever the header is showing,
// except that paste never distinguishes shared from all: with no focused transition it appends to
// every selected transition. That asymmetry is shipped, not a porting choice. Pasting the shared
// set back onto the selection it came from therefore duplicates those conditions on every
// transition, which is what "paste" has to mean when the target is a multi-selection.
//
// Both are static, as shipped, and neither records an Undo entry -- also as shipped.
//
// =========================== LICENCE GATE, NOT PORTED =========================================
//
// Neither member carries one; decompiled lines 13005-13049 contain no HMACSHA256 predicate.
//
// The regenerated export confirms all three CopyConditions branches, including
// the All Conditions path that was missing from the initial decompilation.

using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;

namespace DreadScripts.ControllerEditor
{
    internal partial class ControllerEditor : EditorWindow
    {
        #region Condition clipboard

        /// <summary>
        /// Copies whatever set of conditions the condition list is currently showing onto the
        /// clipboard.
        /// </summary>
        /// <remarks>
        /// The focused transition's conditions are taken from the transition itself rather than from
        /// its rows, so a row the user has edited but not yet committed is copied in its stored
        /// state. The other two arms read the rows, which is the only place the shared set exists.
        /// </remarks>
        private static void CopyConditions()
        {
            List<AnimatorCondition> conditions;

            if (HasFocusedTransition)
            {
                conditions = focusedTransition.transition.conditions.ToList();
            }
            else if (showSharedConditions)
            {
                conditions = sharedConditionEditors.Select(e => e.condition).ToList();
            }
            else
            {
                conditions = allConditionEditors.Select(e => e.condition).ToList();
            }

            copiedConditions = conditions;
        }

        /// <summary>
        /// Appends every condition on the clipboard to the focused transition, or to every selected
        /// transition when none is focused.
        /// </summary>
        /// <remarks>
        /// <para>
        /// Rows are appended alongside the conditions as they are added, rather than the whole set
        /// being rebuilt afterwards, so that the newly pasted conditions are editable on the same
        /// frame. The three refresh calls that follow then put the other two row sets back in step:
        /// the shared set is recomputed from the selection, the whole-selection set is re-derived
        /// from its transitions -- which is what fixes up the indices the append invalidated -- and
        /// the reorderable list is rebuilt around whichever set is now current.
        /// </para>
        /// <para>
        /// No Undo entry is recorded, as shipped, so a paste cannot be undone in one step.
        /// </para>
        /// </remarks>
        private static void PasteConditions()
        {
            if (HasFocusedTransition)
            {
                foreach (AnimatorCondition condition in copiedConditions)
                {
                    focusedTransition.transition.AddCondition(condition.mode, condition.threshold, condition.parameter);
                    focusedConditionEditors.Add(new ConditionMultiEditor(
                        focusedTransition.transition, focusedTransition.transition.conditions.Length - 1));
                }
            }
            else
            {
                foreach (AnimatorGraphReflection.TransitionEditionInfo edit in selectedTransitionEdits)
                {
                    foreach (AnimatorCondition condition in copiedConditions)
                    {
                        edit.transition.AddCondition(condition.mode, condition.threshold, condition.parameter);
                        allConditionEditors.Add(new ConditionMultiEditor(
                            edit.transition, edit.transition.conditions.Length - 1));
                    }
                }
            }

            sharedConditionEditors = BuildSharedConditionEditors(selectedTransitions);
            RebuildAllConditionEditors();
            RebuildConditionList();
        }

        #endregion
    }
}
