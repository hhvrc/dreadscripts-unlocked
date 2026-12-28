// Reconstructed from: reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/ControllerEditor.cs
//
//   WriteVisitor   -> ConditionsMatch(AnimatorCondition, AnimatorCondition, bool, out bool[]), line 11693
//   ForgotVisitor  -> NOT PORTED, line 11739 -- a three-argument wrapper that discards the out array; its callers pass `out _` to the four-argument form
//   StopVisitor    -> CurrentConditionEditors, line 11745
//   CheckVisitor   -> IntersectConditionEditors, line 11758
//   PrepareVisitor -> BuildConditionEditors, line 11785
//   AssetVisitor   -> BuildSharedConditionEditors, line 11795
//   UpdateVisitor  -> RefreshSharedConditions, line 11820
//   ChangeVisitor  -> RebuildAllConditionEditors, line 11826
//
// Line numbers are relative to the decompiled snapshot at the time of the port;
// the member names are the durable reference.
//
// ==================================== NOTES ===================================================
//
// This file is the bottom of the condition-editor region: the matching rule that decides whether
// two AnimatorConditions are "the same condition", the three list builders on top of it, and the
// two refresh entry points the rest of the region calls. Nothing here draws anything.
//
// The obfuscated names carry no information -- WriteVisitor writes nothing, AssetVisitor touches no
// asset -- so every name below is derived from the body.
//
// UPDATEVISITOR NOW CARRIES ITS LINE NUMBER. Its MAP entry used to be a sub-entry with none, because
// EditorSettings.ChangeHooks.cs claimed the same decompiled line for the settings seam
// `onMatchingOptionsChanged`. That file's header no longer claims any line, and no other header in
// the package claims 11820, so the entry here is a full one. The seam is also no longer unassigned:
// ChangeHooks.cs initialises `onMatchingOptionsChanged = ControllerEditor.RefreshSharedConditions`,
// so toggling "show matching options" does refresh the condition rows.
//
// The three list builders are what make the condition editor multi-edit. BuildConditionEditors
// turns one transition's conditions into one row each; IntersectConditionEditors keeps only the
// rows a second transition also has, marking the fields the two disagree on; and
// BuildSharedConditionEditors folds a whole selection down by repeating that. The matched flag is
// used as scratch space by the intersection pass and is cleared again before it returns, which is
// why ConditionMultiEditor documents it as "survived matching" rather than as state.
//
// CurrentConditionEditors is a method in the decompiled source and a property here, matching the
// treatment ControllerEditor.State.cs already gave HasFocusedTransition and
// ControllerEditor.ControllerContext.cs gave ActiveController.
//
// =========================== LICENCE GATE, NOT PORTED =========================================
//
// None of the members in this file carries one. The scattered HMACSHA256 predicate that the rest of
// this region is peppered with (see ControllerEditor.ConditionList.cs, .ConditionListHeader.cs and
// .ConditionRow.cs) does not appear anywhere between decompiled lines 12859 and 13004.
//
// ============================== DELIBERATE DEVIATION ==========================================
//
// ConditionsMatch DOES NOT THROW ON A ONE-SIDED LOOKUP. After the "both lookups null -> match"
// return, the shipped body (11705-11709) goes straight to
//
//     if (animatorControllerParameter.type == animatorControllerParameter2.type)
//
// which throws a NullReferenceException when exactly one of the two names is missing from the
// controller. This file used to transcribe that under a SHIPPED BUG heading; it now returns false
// for the one-sided case (`parameter == null || otherParameter == null || types differ`), i.e.
// "no match". The case is reachable only with Match Parameter off and one condition naming a
// parameter the controller lacks.
//
// RefreshSharedConditions DOES MORE THAN THE SHIPPED ONE. Shipped (11820-11824) it is two
// statements: rebuild the shared rows from selectedTransitions, then RebuildConditionList. Here it
// first removes destroyed transitions from selectedTransitions and calls
// RebuildAllConditionEditors, then does those two. Every shipped caller that wanted the
// whole-selection rows current had to call ChangeVisitor itself, and several did not.
//
// RebuildAllConditionEditors REBUILDS FROM THE SELECTION, NOT FROM THE OLD ROWS. Shipped
// (11826-11843) it walks the existing allConditionEditors, takes each row's first target
// transition, de-duplicates by transition and makes one row per condition. Here it makes one row
// per condition of each live transition in selectedTransitions. The two agree while every selected
// transition has at least one row in the old set. They differ when one has none -- shipped, a
// transition whose last condition was removed drops out of the set for good, which is what the
// in-code comment about Undo refers to -- and when selectedTransitions lists a transition twice,
// which the shipped de-duplication absorbed and this does not.
//
// ConditionsMatch is also written as a chain of early returns where the decompiled body nests four
// `if`s and returns from the tail of each. The predicates are the same ones under De Morgan:
// decompiled `if ((!isres && !matchParameter) || matches[0]) { ...body... } return false;` is
// `if ((strict || matchParameter) && !matches[0]) return false;` followed by the body, and the mode
// test collapses the decompiled
//
//     (!isres && (type != Bool || !matchValue) && (type == Bool || !matchMode)) || matches[1]
//
// into the local `modeMatters`, which is exactly its negation's left half. Short-circuiting is
// preserved: with `strict` set, neither matchValue nor matchMode is read, as in the shipped IL.
//
// ==================================== 2019 vs 2022 =============================================
//
// ControllerEditor ships a single build, so there is no second decompilation to diff this against.
//
// Audit status: VERIFIED -- re-audited 2026-12-27 against the current C# export after the code
// changes since the a81abe4 stamp; the IL was not re-read on this pass. ConditionsMatch was
// compared branch by branch with 11693-11737: the controller guard, `strict |=
// !showMatchingOptions`, each of the three fieldMatches slots and the predicate gating it, the
// Trigger and Bool early matches, and the short-circuit order that keeps matchValue/matchMode
// unread under `strict`; it differs only in the one-sided null case. CurrentConditionEditors
// (11745-11756), IntersectConditionEditors (11758-11783, including the scratch `matched` flag
// being cleared for every row) and BuildConditionEditors (11785-11793) match statement for
// statement. BuildSharedConditionEditors matches 11795-11818, whose `while (true)` is a rendered
// `for` with a normal exit on both paths. RefreshSharedConditions (11820-11824) and
// RebuildAllConditionEditors (11826-11843) differ as listed under DELIBERATE DEVIATION. The
// removed three-argument overload (11739-11743) had two shipped call sites, both in the condition
// row, which now use the four-argument form. No `goto`, residual `switch` dispatch or unresolved
// `smethod_N` in 11693-11843. Line numbers in the LICENCE GATE and De Morgan prose above are from
// the port-time snapshot.

using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace DreadScripts.ControllerEditor
{
    internal partial class ControllerEditor : EditorWindow
    {
        #region Condition matching

        /// <summary>
        /// Decides whether two conditions are close enough to be edited as one row, and reports
        /// which of their three fields actually agreed.
        /// </summary>
        /// <param name="condition">The condition an existing row holds.</param>
        /// <param name="other">A candidate condition from another transition.</param>
        /// <param name="strict">
        /// Ignore the user's matching options and require every field to agree. Also forced on
        /// whenever the matching options are hidden, so that a user who has never opened them gets
        /// exact matching regardless of what the individual toggles happen to say.
        /// </param>
        /// <param name="fieldMatches">
        /// Parameter / mode / threshold, true where the two agreed. A slot the rule never reaches
        /// stays false, so this is only meaningful for the fields the parameter's type has: a
        /// trigger has neither mode nor threshold, and a bool has no threshold.
        /// </param>
        /// <remarks>
        /// <para>
        /// The rule walks the three fields in order and stops at the first one that both matters
        /// and disagrees. Which fields matter depends on the parameter type as well as on the
        /// settings: a Trigger condition has nothing to compare beyond its parameter, a Bool's
        /// "mode" is its value so the Match Value toggle governs it rather than Match Mode, and only
        /// Int and Float conditions have a threshold at all.
        /// </para>
        /// <para>
        /// A pair naming parameters that are both absent from the controller is treated as matching:
        /// there is no type to compare, so the parameter names having already been accepted is all
        /// the agreement available. A single missing parameter cannot match a resolved one.
        /// </para>
        /// </remarks>
        private static bool ConditionsMatch(AnimatorCondition condition, AnimatorCondition other,
            bool strict, out bool[] fieldMatches)
        {
            fieldMatches = new bool[3];

            if (!ActiveController)
            {
                return false;
            }

            strict |= !EditorSettings.Instance.showMatchingOptions;

            fieldMatches[0] = condition.parameter == other.parameter;
            if ((strict || (bool)EditorSettings.Instance.matchParameter) && !fieldMatches[0])
            {
                return false;
            }

            AnimatorControllerParameter parameter = FindParameter(condition.parameter, out _);
            AnimatorControllerParameter otherParameter = FindParameter(other.parameter, out _);

            // Both names unresolvable: nothing left to compare.
            if (parameter == null && otherParameter == null)
            {
                return true;
            }

            if (parameter == null || otherParameter == null || parameter.type != otherParameter.type)
            {
                return false;
            }

            AnimatorControllerParameterType type = parameter.type;
            if (type == AnimatorControllerParameterType.Trigger)
            {
                return true;
            }

            fieldMatches[1] = condition.mode == other.mode;

            // A bool's mode is its value, so it is the Match Value toggle that governs it.
            bool modeMatters = strict || (bool)(type == AnimatorControllerParameterType.Bool
                ? EditorSettings.Instance.matchValue
                : EditorSettings.Instance.matchMode);

            if (modeMatters && !fieldMatches[1])
            {
                return false;
            }

            if (type == AnimatorControllerParameterType.Bool)
            {
                return true;
            }

            fieldMatches[2] = condition.threshold == other.threshold;
            if (strict || (bool)EditorSettings.Instance.matchValue)
            {
                return fieldMatches[2];
            }

            return true;
        }

        /// <summary>
        /// The rows the condition editor is currently showing: the focused transition's if one is
        /// pinned, otherwise the shared or the whole-selection set depending on the header toggle.
        /// </summary>
        private static List<ConditionMultiEditor> CurrentConditionEditors
        {
            get
            {
                if (HasFocusedTransition)
                {
                    return focusedConditionEditors;
                }

                if (showSharedConditions)
                {
                    return sharedConditionEditors;
                }

                return allConditionEditors;
            }
        }

        /// <summary>
        /// Narrows <paramref name="editors"/> to the rows <paramref name="transition"/> also has,
        /// attaching it to each survivor and marking the fields the two disagree on.
        /// </summary>
        /// <remarks>
        /// Each of the transition's conditions claims at most one row, and each row is claimed at
        /// most once, because the search skips rows already matched on this pass and stops at the
        /// first hit. Rows nothing claimed are dropped, which is what makes repeated application
        /// across a selection converge on the conditions every transition shares.
        /// </remarks>
        private static List<ConditionMultiEditor> IntersectConditionEditors(
            AnimatorTransitionBase transition, List<ConditionMultiEditor> editors)
        {
            for (int i = 0; i < transition.conditions.Length; i++)
            {
                foreach (ConditionMultiEditor editor in editors.Where(e => !e.matched))
                {
                    if (ConditionsMatch(editor.condition, transition.conditions[i], strict: false,
                            out bool[] fieldMatches))
                    {
                        editor.AddMatch(transition, i);
                        editor.MarkMixedValues(fieldMatches);
                        break;
                    }
                }
            }

            List<ConditionMultiEditor> unmatched = new List<ConditionMultiEditor>();
            foreach (ConditionMultiEditor editor in editors)
            {
                if (!editor.matched)
                {
                    unmatched.Add(editor);
                }

                // Cleared here rather than by the caller: the flag is scratch space for this pass
                // only, and the next transition must start from a clean set.
                editor.matched = false;
            }

            return editors.Except(unmatched).ToList();
        }

        /// <summary>One row per condition on <paramref name="transition"/>, matched to nothing yet.</summary>
        private static List<ConditionMultiEditor> BuildConditionEditors(AnimatorTransitionBase transition)
        {
            List<ConditionMultiEditor> editors = new List<ConditionMultiEditor>();
            for (int i = 0; i < transition.conditions.Length; i++)
            {
                editors.Add(new ConditionMultiEditor(transition, i));
            }

            return editors;
        }

        /// <summary>
        /// The rows for the conditions every transition in <paramref name="transitions"/> has: the
        /// first transition's rows, intersected with each of the rest in turn.
        /// </summary>
        private static List<ConditionMultiEditor> BuildSharedConditionEditors(List<AnimatorTransitionBase> transitions)
        {
            if (transitions.Count == 0)
            {
                return new List<ConditionMultiEditor>();
            }

            List<ConditionMultiEditor> editors = BuildConditionEditors(transitions[0]);
            for (int i = 1; i < transitions.Count; i++)
            {
                // Nothing survives an empty set, so stop rather than walk the rest of the selection.
                if (editors.Count == 0)
                {
                    return editors;
                }

                editors = IntersectConditionEditors(transitions[i], editors);
            }

            return editors;
        }

        /// <summary>
        /// Rebuilds the shared-condition rows from the current selection and re-points the list that
        /// draws them.
        /// </summary>
        /// <remarks>
        /// This is the entry point everything that can change what "shared" means calls: a changed
        /// selection, a changed matching option, an added or removed condition. See the file header
        /// for why it carries no decompiled line number of its own.
        /// </remarks>
        /// <remarks>
        /// <c>internal</c> rather than the shipped <c>private</c> so that
        /// <see cref="EditorSettings.onMatchingOptionsChanged"/> can be pointed at it. EditorSettings
        /// is a separate type here, where the shipped build reached this method from inside the same
        /// god class; the widening follows from that split, not from a change in intent.
        /// </remarks>
        internal static void RefreshSharedConditions()
        {
            selectedTransitions.RemoveAll(t => !t);
            RebuildAllConditionEditors();
            sharedConditionEditors = BuildSharedConditionEditors(selectedTransitions);
            RebuildConditionList();
        }

        // Rebuild from the selection so Undo can restore even a transition's last deleted row.
        private static void RebuildAllConditionEditors()
        {
            allConditionEditors = selectedTransitions.Where(t => t).SelectMany(BuildConditionEditors).ToList();
        }

        #endregion
    }
}
