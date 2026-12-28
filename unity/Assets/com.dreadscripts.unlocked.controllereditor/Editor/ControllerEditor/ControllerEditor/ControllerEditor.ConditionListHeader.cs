// Reconstructed from: reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/ControllerEditor.cs
//
//   CalculateVisitor -> DrawConditionListHeader, line 10177
//
// Line numbers are relative to the decompiled snapshot at the time of the port;
// the member names are the durable reference.
//
// ==================================== NOTES ===================================================
//
// The header row of the condition ReorderableList, and the only place in the condition editor with
// controls that act on the whole set rather than on one condition: copy, paste, invert all, the
// matching-options toggle, and the merge/split pair.
//
// It draws two quite different left-hand halves depending on whether a transition is focused. With
// one focused it is a copy/paste pair and the transition's name; with none it is the Shared/All
// toggle and its label. The right-hand half is then drawn unconditionally over both, which is why
// the rect arithmetic below looks like it is fighting itself: `clipboardRect` is offset a further
// 29px when the Shared/All toggle is showing, and the whole second copy/paste pair is skipped when
// a transition is focused because the first half already drew one.
//
// GUIDisabledScope(disabled: false) appears twice, which reads oddly until you notice the list is
// drawn inside a DisabledScope by ControllerEditor.ConditionSection.cs whenever nothing is
// selected. These two force-enable their contents inside it: the Shared/All toggle and the
// matching-options gear stay usable with an empty selection, since neither acts on the selection.
//
// The invert button is EditorUtils.contents.switchLayer, whose name is the icon's, not the
// button's. It reverses every condition in the current set, and which set that is decides what has
// to be rebuilt afterwards -- inverting the focused rows invalidates the shared set, inverting the
// shared rows invalidates the whole-selection set, and inverting the whole-selection rows
// invalidates the shared set. Each arm rebuilds exactly the other one.
//
// The focused arm is also the one arm that does not go through ConditionMultiEditor.Invert(): it
// inverts each row's condition itself and pushes the result with ApplyToAll. The two differ in
// that Invert() reverses each target from its own value while this reverses every target onto the
// row's value, so a focused row -- which has exactly one target -- gets the same result either
// way. Ported as shipped rather than unified.
//
// =========================== LICENCE GATE, NOT PORTED =========================================
//
// Two, both of the scattered inline `(Func<bool>)delegate { HMACSHA256 over the licence key,
// compared against licenseToken }` form, and both dropped on the package-wide basis recorded in
// ControllerEditor.TransitionSection.cs.
//
//   * decompiled 11349-11357, the first statement of the focused branch, guarding everything that
//     branch draws with an early `return`. Under it, a focused transition's header would draw
//     nothing at all -- no name, no copy, no paste -- and then fall through to the shared right-hand
//     half, which the same `return` also skips.
//   * decompiled 11482-11490, inside the invert button's focused arm, between the loop that
//     inverts the rows and the two calls that rebuild the other sets. Under it the rows would be
//     inverted and the shared set left stale.
//
// Both are removed and the code they guarded is kept, so the header behaves as though the check
// passed. Nothing else in decompiled 11345-11508 is licence-related.
//
// ============================== DELIBERATE DEVIATION ==========================================
//
// Three inverted tests, all ILSpy's rendering of a branch-if-true rather than anything the source
// can have said:
//   `if (!(focusedTransition.transition == null)) { A } else { B }`  -> `if (... != null) { A } else { B }`
//   `if (!(focusedTransition.transition != null)) { B } else { A }`  -> the same, in the invert handler
//   `(!showSharedConditions) ? "All Conditions" : "Shared Conditions"` -> the ternary the other way up
// The conditions, arms and pairings are unchanged.
//
// The decompiled `EditorUtils.contents()` and `EditorUtils.styles()` are read as properties and
// `focusedTransition.DisplayName()` as a property, per the decisions recorded in
// EditorUtils.Contents.cs, EditorUtils.Styles.cs and AnimatorGraphReflection.TransitionEditionInfo.cs.
// The shipped `EditorUtils.Button(Rect, GUIContent, GUIStyle)` (EditorUtils.cs 5528, `QueryQueue`
// at port time) is called as `Common.EditorGuiUtils.Button(Rect, GUIContent, GUIStyle)`, whose body
// is the same three steps: default the style to GUI.skin.button, GUI.Button, AddLinkCursor(rect).
//
// The two copy/paste pairs share the private helper DrawConditionClipboardButtons, which has no
// decompiled counterpart. The shipped body writes the pair out twice (10210-10228 and 10247-10266)
// with the same 20px step and the same `copiedConditions.Count == 0` test on paste; only the copy
// button's disabled test differs, and that is the helper's `canCopy` argument. The focused branch
// then steps its label rect 40px once where the shipped code steps 20px twice, and the dead
// `item3.x += 20f` of the shipped focused case (10243, overwritten at 10268 before any read) is
// dropped.
//
// THREE PLACES WHERE THE BEHAVIOUR DIFFERS, not just the spelling:
//   * The Shared/All toggle calls RefreshSharedConditions where the shipped code (10191) calls only
//     RebuildConditionList. The port's refresh also prunes destroyed transitions and rebuilds the
//     shared and whole-selection rows before rebuilding the list; see
//     ControllerEditor.ConditionMatching.cs.
//   * The invert button's disabled test is `CurrentConditionEditors.Count == 0`. With no transition
//     focused that is the shipped predicate exactly. With one focused the shipped test (10272) is
//     `focusedTransition.transition.conditions.Length < 1` -- the transition's own conditions --
//     where this counts the focused rows; the two can disagree for as long as the rows are out of
//     step with the transition.
//   * The second copy button's enabled test is `CurrentConditionEditors.Count > 0`, evaluated only
//     with no transition focused, where it equals the shipped shared-or-all predicate (10247).
// The invert handler's three arms are unchanged in what each inverts and which set each rebuilds;
// the shared and whole-selection arms are merged over CurrentConditionEditors.
//
// Two `EditorGUI.DisabledScope` uses that the decompiled body renders as an explicit
// try/finally around a local (ILSpy's rendering of `using` on a constrained value type) are written
// back as `using`, matching their four siblings in the same method that ILSpy did render as `using`.
//
// ==================================== 2019 vs 2022 =============================================
//
// ControllerEditor ships a single build, so there is no second decompilation to diff this against.
//
// Audit status: VERIFIED -- re-audited 2026-12-27 against the current export, ControllerEditor.cs
// 10177-10337, after the code changes since the a81abe4 stamp. Compared statement for statement:
// every rect construction and offset (16/-3/+2 toggle, +12/-12 label, +95 and +29 clipboard,
// width/2 + width/8 - 25 invert, width - 52 gear, +17 merge, +17 split), both halves of the
// left-hand branch, both copy/paste pairs through the helper, all three arms of the invert
// handler with their rebuild calls, the gear's tooltip string, and the disabled scope on merge
// only. The differences are the ones listed under DELIBERATE DEVIATION and nothing else. The
// range contains no `goto`, no residual `switch` dispatch, no `while (true)` and no unresolved
// `smethod_N`; the two licence delegates (10200-10207 and 10283-10290) are the only things
// removed. Not followed on this pass: MergeTransitions, SplitTransitions, CopyConditions and
// PasteConditions, which other files own. Line numbers in the LICENCE GATE prose above are from
// the port-time snapshot.

using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace DreadScripts.ControllerEditor
{
    internal partial class ControllerEditor : EditorWindow
    {
        #region Condition list header

        /// <summary>
        /// Draws the condition list's header: the set-wide copy/paste and invert controls, the
        /// Shared/All toggle or the focused transition's name, and the matching-options,
        /// merge and split buttons.
        /// </summary>
        /// <param name="rect">The header strip. Consumed by value; the local offsets do not escape.</param>
        private static void DrawConditionListHeader(Rect rect)
        {
            if (focusedTransition.transition != null)
            {
                Rect focusedRect = new Rect(rect) { width = 18f };

                DrawConditionClipboardButtons(focusedRect, focusedTransition.transition.conditions.Length > 0);

                focusedRect.x += 40f;
                focusedRect.width = rect.width - 40f;
                GUI.Label(focusedRect, focusedTransition.DisplayName + "'s Conditions");
            }
            else
            {
                // Force-enabled: the toggle does not act on the selection, so it stays usable when
                // the list as a whole is disabled for having none.
                using (new GUIDisabledScope(disabled: false))
                {
                    Rect toggleRect = new Rect(rect)
                    {
                        width = 16f,
                        x = rect.x - 3f,
                        y = rect.y + 2f
                    };

                    if (Common.EditorGuiUtils.Button(toggleRect, EditorUtils.contents.shared, GUIStyle.none))
                    {
                        showSharedConditions = !showSharedConditions;
                        RefreshSharedConditions();
                    }
                }

                rect.x += 12f;
                GUI.Label(rect, showSharedConditions ? "Shared Conditions" : "All Conditions");
                rect.x -= 12f;
            }

            Rect clipboardRect = new Rect(rect);
            clipboardRect.x += 95f;
            if (showSharedConditions)
            {
                // Clear of the Shared/All label, which is the wider of the two.
                clipboardRect.x += 29f;
            }

            clipboardRect.width = 18f;

            // The focused branch above already drew a copy/paste pair.
            if (!focusedTransition.transition)
            {
                DrawConditionClipboardButtons(clipboardRect, CurrentConditionEditors.Count > 0);
            }

            Rect invertRect = new Rect(rect);
            invertRect.y += 2f;
            invertRect.x += rect.width / 2f + rect.width / 8f - 25f;
            invertRect.width = 15f;

            EditorGUI.BeginDisabledGroup(CurrentConditionEditors.Count == 0);

            if (Common.EditorGuiUtils.Button(invertRect, EditorUtils.contents.switchLayer, GUIStyle.none))
            {
                if (focusedTransition.transition != null)
                {
                    foreach (ConditionMultiEditor editor in focusedConditionEditors)
                    {
                        AnimatorCondition inverted = InvertCondition(editor.condition);
                        editor.ApplyToAll(inverted);
                        editor.condition = inverted;
                    }

                    RebuildAllConditionEditors();
                    sharedConditionEditors = BuildSharedConditionEditors(selectedTransitions);
                }
                else
                {
                    foreach (var editor in CurrentConditionEditors) editor.Invert();
                    if (showSharedConditions) RebuildAllConditionEditors();
                    else RefreshSharedConditions();
                }
            }

            EditorGUI.EndDisabledGroup();

            rect.x += rect.width - 52f;
            rect.width = 15f;

            // Also force-enabled: a preference, not an operation on the selection.
            using (new GUIDisabledScope(disabled: false))
            {
                if (Common.EditorGuiUtils.Button(rect,
                        new GUIContent(EditorUtils.contents.settings) { tooltip = "Toggles custom matching options" },
                        GUIStyle.none))
                {
                    EditorSettings.Instance.showMatchingOptions.Toggle();
                }
            }

            rect.x += 17f;
            using (new EditorGUI.DisabledScope(focusedTransition.transition))
            {
                if (Common.EditorGuiUtils.Button(rect, EditorUtils.contents.merge, GUIStyle.none))
                {
                    MergeTransitions();
                }
            }

            rect.x += 17f;
            if (Common.EditorGuiUtils.Button(rect, EditorUtils.contents.separate, GUIStyle.none))
            {
                SplitTransitions();
            }
        }

        /// <summary>Draws the copy button at <paramref name="rect"/> and the paste button 20px to its right.</summary>
        private static void DrawConditionClipboardButtons(Rect rect, bool canCopy)
        {
            using (new EditorGUI.DisabledScope(!canCopy))
            {
                if (Common.EditorGuiUtils.Button(rect, EditorUtils.contents.copy, GUI.skin.label))
                {
                    CopyConditions();
                }
            }

            rect.x += 20f;
            using (new EditorGUI.DisabledScope(copiedConditions.Count == 0))
            {
                if (Common.EditorGuiUtils.Button(rect, EditorUtils.contents.paste, GUI.skin.label))
                {
                    PasteConditions();
                }
            }
        }

        #endregion
    }
}
