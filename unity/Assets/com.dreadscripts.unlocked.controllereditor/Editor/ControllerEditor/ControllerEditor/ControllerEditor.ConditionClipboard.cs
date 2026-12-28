// Reconstructed from: reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/ControllerEditor.cs
//
//   CopyConditions  -> CopyConditions, line 10079
//   PasteConditions -> PasteConditions, line 10084
//
// Line numbers are relative to the decompiled snapshot at the time of the port;
// the member names are the durable reference.
//
// DELIBERATE DEVIATION
// PasteConditions records an Undo entry per target. The shipped method records none.
// Without focus it also pastes to transition assets selected outside the graph. SyncSelection
// combines those with graph arrows and removes destroyed entries and duplicates. The export
// visits selectedTransitionEdits (11861) as they are. Focus restricts both to one transition.
// It does not append a ConditionMultiEditor row per pasted condition (11856, 11866). It calls
// RefreshSharedConditions, which rebuilds the rows from the selection. The shipped tail is
// BuildSharedConditionEditors, RefreshAllConditionEditors, RebuildConditionList (11871-11873). RefreshAllConditionEditors (11826) orders
// rows by first appearance in the existing row list, so a transition that had no conditions before
// the paste sorts last there and in selection order here.
//
// NOTES
// CopyConditions matches 11847 on all three arms. The shared and all arms go through
// CurrentConditionEditors in ControllerEditor.ConditionMatching.cs.
// ConditionTargets has no export counterpart. ControllerEditor.ConditionList.cs also uses it.
// Both export callers are the header buttons at 10214 and 10223 (focused) and 10252 and 10264
// (selection). Neither export range contains a licence predicate.
// Earlier notes for this file are in Git revision 306bc36. Its note that paste records no Undo
// entry no longer describes the port.
//
// Audit status: VERIFIED -- both methods compared against 11845-11874, including the rebuild.
// CopyConditions is equivalent for the same input rows. After paste, RefreshSharedConditions
// rebuilds All in selectedTransitions order and intersects the rows for Shared. RebuildConditionList
// recreates focused rows from the focused asset. For A initially empty and B populated, selected
// in that order, All now shows A then B after paste. RefreshAllConditionEditors instead sees B's old row first
// and orders B before A. This is display order only. Both append conditions in clipboard order
// within each target. Source trace only, without exercising the editor.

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
            copiedConditions = HasFocusedTransition
                ? focusedTransition.transition.conditions.ToList()
                : CurrentConditionEditors.Select(editor => editor.condition).ToList();
        }

        private static IEnumerable<AnimatorTransitionBase> ConditionTargets =>
            HasFocusedTransition ? new[] { focusedTransition.transition } : selectedTransitions.Where(t => t).Distinct();

        /// <summary>Appends the copied conditions to each target with Undo support, then refreshes the shared conditions.</summary>
        private static void PasteConditions()
        {
            foreach (var target in ConditionTargets)
            {
                Undo.RecordObject(target, "Paste conditions");
                foreach (var condition in copiedConditions)
                    target.AddCondition(condition.mode, condition.threshold, condition.parameter);
            }

            RefreshSharedConditions();
        }

        #endregion
    }
}
