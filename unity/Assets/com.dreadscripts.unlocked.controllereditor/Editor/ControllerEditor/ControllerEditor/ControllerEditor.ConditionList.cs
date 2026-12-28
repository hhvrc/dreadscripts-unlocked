// Reconstructed from: reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/ControllerEditor.cs
//
//   RebuildConditionList -> RebuildConditionList, line 8732
//   OnAddCondition -> AddCondition, line 9885
//
// Line numbers are relative to the decompiled snapshot at the time of the port;
// the member names are the durable reference.
//
// ==================================== NOTES ===================================================
//
// The condition editor is drawn by three separate ReorderableLists, one per row set -- focused,
// shared, whole-selection -- and only ever one of them at a time. RebuildConditionList is what
// creates whichever one is current; it is the member that ControllerEditor.TransitionSection.cs,
// ControllerEditor.SelectionSync.cs and ControllerEditor.Refresh.cs all named as their blocker.
//
// Why three lists rather than one re-pointed list: a ReorderableList binds to its backing IList at
// construction, and all three backing lists are replaced wholesale rather than mutated in place
// (see BuildSharedConditionEditors and RebuildAllConditionEditors in
// ControllerEditor.ConditionMatching.cs), so the list object has to be rebuilt every time its rows
// are. Keeping three fields rather than one means switching the header's Shared/All toggle does not
// discard the other set's list.
//
// The three share all three callbacks -- DrawConditionRow (ControllerEditor.ConditionRow.cs),
// DrawConditionListHeader (ControllerEditor.ConditionListHeader.cs) and AddCondition below -- and
// each of those re-derives which set it is working on from CurrentConditionEditors or from the
// same focused/shared flags, so none of them needs to know which list called it.
//
// They differ in exactly one flag: the whole-selection list shows its add button only when a single
// transition is selected, because adding a condition to several transitions at once through that
// list would append to each of them independently and immediately fall out of step with the rows.
// The shared list has no such problem -- adding there is meant to hit the whole selection -- and
// the focused list has only one transition to begin with.
//
// AddCondition seeds the new condition from the last shared row when there is one, so that adding a
// second condition next to an existing one starts from something the user has already set up rather
// than from the controller's first parameter. Note that it reads the *shared* rows even when the
// list being added to is the focused or whole-selection one; that is shipped.
//
// The `list` parameter of AddCondition is unused, as shipped -- the method works out its target
// from the focused/selection state rather than from the list that raised it. It is kept because it
// is the ReorderableList.AddCallbackDelegate signature.
//
// =========================== LICENCE GATE, NOT PORTED =========================================
//
// RebuildConditionList opens with the whole-body form of the scattered licence test: an inline
// `(Func<bool>)delegate { ... }` recomputing an HMACSHA256 over the licence key and the date/HWID
// stamp, compared against `licenseToken`, with `if (!that()) return;` in front of everything else.
// It is dropped on the package-wide basis recorded in ControllerEditor.TransitionSection.cs: the
// vendor's validation endpoint is gone, the predicate can only evaluate false, and an unlicensed
// RebuildConditionList leaves all three ReorderableLists null -- which does not merely hide the
// condition editor, it makes ControllerEditor.ConditionSection.cs throw on the first frame it
// draws. The port behaves as though the check passed.
//
// AddCondition carries no licence gate.
//
// ============================== DELIBERATE DEVIATION ==========================================
//
// RebuildConditionList builds its three lists through the private helper CreateConditionList, which
// has no decompiled counterpart: the shipped body (10607-10644) writes the same ReorderableList
// constructor and the same three callback assignments out three times, differing only in the
// displayAddButton argument, and that argument is the helper's one parameter.
//
// AddCondition departs from the shipped body (11651-11691) in its tail, after the new condition
// has been seeded:
//   * Each target is recorded with Undo.RecordObject(target, "Add condition") before the append.
//     The shipped code records nothing, so a shipped add could not be undone.
//   * The targets come from ConditionTargets (ControllerEditor.ConditionClipboard.cs): the focused
//     transition, or else the live, distinct members of selectedTransitions. The shipped loop walks
//     selectedTransitions by index with neither filter, so it appended twice to a transition listed
//     twice and threw on a destroyed one.
//   * It finishes with RefreshSharedConditions (ControllerEditor.ConditionMatching.cs) where the
//     shipped code assigns sharedConditionEditors and calls RebuildConditionList. The port's
//     refresh does both of those and additionally prunes destroyed transitions from the selection
//     and rebuilds the whole-selection rows; shipped, the whole-selection list was rebuilt around
//     rows that did not yet include the new condition.
//
// ==================================== 2019 vs 2022 =============================================
//
// ControllerEditor ships a single build, so there is no second decompilation to diff this against.
//
// Audit status: VERIFIED -- re-audited 2026-12-27 against the current export after the code
// changes since the a81abe4 stamp. RebuildConditionList was compared with 10607-10644: the
// focused / shared / whole-selection order, the focused arm rebuilding its rows first, all six
// ReorderableList constructor arguments as CreateConditionList passes them (add button true, true
// and `selectedTransitionEdits.Count == 1`), and the three callbacks. AddCondition was compared
// with 11651-11691: the seeding order (last shared row, then the controller's first parameter,
// then the "New Parameter" fallback), the If/Equals choice by parameter type and the zero
// threshold match; the tail differs exactly as listed under DELIBERATE DEVIATION. Neither range
// contains a `goto`, a residual `switch` dispatch, a `while (true)` or an unresolved `smethod_N`;
// the licence delegate at 10609-10613 is the only thing removed. Line numbers in the NOTES and
// LICENCE GATE prose above are from the port-time snapshot.

using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditorInternal;

namespace DreadScripts.ControllerEditor
{
    internal partial class ControllerEditor : EditorWindow
    {
        #region Condition list

        /// <summary>
        /// Rebuilds whichever of the three condition <see cref="ReorderableList"/>s the editor is
        /// currently showing, around the row set that goes with it.
        /// </summary>
        /// <remarks>
        /// <para>
        /// Only the current one is rebuilt. The other two keep whatever they were last built with,
        /// which is why switching the header's Shared/All toggle calls this again rather than
        /// relying on the list already existing.
        /// </para>
        /// <para>
        /// The focused arm also rebuilds its rows, which the other two do not: the shared and
        /// whole-selection sets are maintained by the matching passes, whereas the focused set is
        /// just one transition's conditions and is cheaper to re-derive than to keep in step.
        /// </para>
        /// <para>
        /// None of the three is draggable or offers a remove button. Reordering conditions has no
        /// meaning to Unity's evaluator, and removal is done by the per-row button that
        /// <see cref="DrawConditionRow"/> draws, because a row can stand for a condition on several
        /// transitions at once and the list's own remove button would only know about the row.
        /// </para>
        /// </remarks>
        private static void RebuildConditionList()
        {
            if (HasFocusedTransition)
            {
                focusedConditionEditors = BuildConditionEditors(focusedTransition.transition);
                focusedConditionList = CreateConditionList(focusedConditionEditors);
            }
            else if (showSharedConditions)
            {
                sharedConditionList = CreateConditionList(sharedConditionEditors);
            }
            else
            {
                // The add button is offered only for a single transition; see the file header.
                allConditionList = CreateConditionList(allConditionEditors, selectedTransitionEdits.Count == 1);
            }
        }

        private static ReorderableList CreateConditionList(List<ConditionMultiEditor> editors, bool displayAddButton = true)
        {
            return new ReorderableList(editors, typeof(ConditionMultiEditor),
                draggable: false, displayHeader: true, displayAddButton: displayAddButton, displayRemoveButton: false)
            {
                drawElementCallback = DrawConditionRow,
                drawHeaderCallback = DrawConditionListHeader,
                onAddCallback = AddCondition
            };
        }

        /// <summary>
        /// The condition list's add button: appends a new condition to the focused transition, or to
        /// every selected transition when none is focused.
        /// </summary>
        /// <param name="list">
        /// Unused, as shipped -- the target is worked out from the window's state. Present because
        /// it is the callback signature.
        /// </param>
        /// <remarks>
        /// <para>
        /// The new condition copies the last shared row when there is one, so that adding beside an
        /// existing condition starts from a parameter the user is already working with. Failing
        /// that it takes the controller's first parameter, with the mode that parameter's type
        /// admits -- <see cref="AnimatorConditionMode.If"/> for bools and triggers, which have no
        /// comparison, and <see cref="AnimatorConditionMode.Equals"/> for numbers.
        /// </para>
        /// <para>
        /// With no parameters in the controller at all, the condition is left naming "New
        /// Parameter", which is not a parameter that exists; the row then draws its
        /// parameter-not-found state, whose type dropdown is how the user creates it.
        /// </para>
        /// </remarks>
        private static void AddCondition(ReorderableList list)
        {
            AnimatorCondition condition = default(AnimatorCondition);

            if (sharedConditionEditors.Count > 0)
            {
                condition = sharedConditionEditors.Last().condition;
            }
            else if (ActiveController != null)
            {
                if (ActiveController.parameters.Length == 0)
                {
                    condition.parameter = "New Parameter";
                }
                else
                {
                    UnityEngine.AnimatorControllerParameterType type = ActiveController.parameters[0].type;
                    condition.mode = type == UnityEngine.AnimatorControllerParameterType.Bool
                                     || type == UnityEngine.AnimatorControllerParameterType.Trigger
                        ? AnimatorConditionMode.If
                        : AnimatorConditionMode.Equals;
                    condition.parameter = ActiveController.parameters[0].name;
                    condition.threshold = 0f;
                }
            }

            foreach (var target in ConditionTargets)
            {
                Undo.RecordObject(target, "Add condition");
                target.AddCondition(condition.mode, condition.threshold, condition.parameter);
            }

            RefreshSharedConditions();
        }

        #endregion
    }
}
