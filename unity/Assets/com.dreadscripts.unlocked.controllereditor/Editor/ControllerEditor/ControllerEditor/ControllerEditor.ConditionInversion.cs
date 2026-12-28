// Reconstructed from: reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/ControllerEditor.cs
//   ResolveAlgo     -> InvertCondition(AnimatorCondition),       line 14311
//   ListAlgo        -> InvertCondition(AnimatorCondition, bool), line 14316
//   CollectAlgo     -> InvertMode,                               line 14298
//   ResetAnnotation -> FindParameter,                            line 8367
//   AwakeAnnotation -> NOT PORTED, line 8361 -- FindParameter minus its index; nothing calls it
// Line numbers are relative to the decompiled snapshot at the time of the port;
// the member names are the durable reference.
//
// Reversing a transition condition. `x > 0.5` becomes `x < 0.5`, and -- when the user has asked for
// it -- the threshold is nudged as well, so that the reversed condition covers exactly the values
// the original did not rather than leaving the boundary value satisfying neither. Three of the four
// members below are that operation at three levels: one mode in, one mode out; one condition with
// the caller stating whether to move the threshold; and the entry point that answers that question
// from the user's settings.
//
// The names come from the behaviour, not from the obfuscated identifiers, which are noise even by
// this assembly's standards: nothing here collects, lists or resolves anything, and ResetAnnotation
// resets nothing -- it is a lookup.
//
// ================================ DELIBERATE DEVIATION ========================================
//
// InvertCondition(AnimatorCondition) is `internal` where the shipped member is `private static`.
// Its caller ConditionMultiEditor.Invert (export 211-215) could reach a private static of this class
// while ConditionMultiEditor was nested inside it, and cannot now that the port lifts that type to
// top level (MultiEditors/ConditionMultiEditor.cs). The other three members keep the shipped
// `private static`: every one of their call sites is inside this class.
//
// ======================================== NOTES ================================================
//
// CURRENT EXPORT NAMES. The left-hand MAP column keeps the names these members had when the file
// was ported. The snapshot has since been renamed and renumbered; the same four members are now
// InvertConditionUsingSettings (14316-14319), InvertCondition (14321-14359), InvertMode
// (14303-14314) and FindParameter (8372-8385). The MAP lines this header carried before
// (15115, 15120, 15102, 9717) were the pre-re-snapshot numbers and no longer pointed at these
// members; two of them landed on unrelated statements.
//
// WHY THE THRESHOLD MOVES, AND BY HOW MUCH. Unity's AnimatorConditionMode has Greater and Less but
// no >= or <=, so the exact complement of `x > t` is not expressible. InvertCondition compensates by
// moving the boundary just past t: by 1 for an Int parameter, where the next representable value is
// one away, and by 0.008 for every other parameter type, which is the vendor's chosen epsilon and is
// hardcoded -- the shipped test is on Int alone (export 14335), not `type == Float`, so a Bool or
// Trigger compared with Greater/Less (which the editor permits and controllers do contain) takes the
// 0.008 step. The direction follows the *original* mode -- Greater inverts to Less with the
// threshold raised, Less to Greater with it lowered -- which is why both branches test
// `condition.mode` rather than the already-inverted `result.mode`.
//
// This only happens for Greater and Less. Equals/NotEqual and If/IfNot are exact complements
// already, and their thresholds are untouched (If/IfNot do not have one).
//
// WHEN IT HAPPENS. The one-argument entry point computes the flag as the persisted setting
// EditorSettings.Instance.reverseModifiesValues XOR the control key -- the tooltip on that setting
// in ControllerEditorWindow.Cosmetics.cs says so outright ("Hold CTRL to temporarily flip this
// setting while reversing"). Its two export callers are ConditionMultiEditor.Invert (213-214) and
// the condition list header (10279). The bulk transition-reversal path (export 14089) does not call
// it; it passes the ControllerEditor.reverseModifiesValues field, which export 15223 assigns the
// same expression once when the graph context menu is raised. The port's bulk path
// (ControllerEditor.GraphActions.cs) passes a flag its menu handler computes the same way, or the
// bare setting when its caller supplies none; that call site belongs to that file's audit.
//
// FindParameter IS NOT PART OF THIS REGION and was ported here because it was the single unported
// dependency of the threshold arithmetic above. It is a class-wide helper: the export calls it from
// 7856, 7981, 10353, 11703-11704, 12063-12149 and 14332. In the port it is now also called from
// ControllerEditor.ConditionRow.cs and ControllerEditor.ConditionMatching.cs. If a partial covering
// the class's parameter caches lands, move it there and take its MAP entry with it rather than
// porting it a second time. Its out-parameter-less wrapper (FindParameterByName, export 8366-8370,
// `AwakeAnnotation` at port time) is not ported; it is this method with the index discarded, and no
// call to it exists in the current export or in the port.
//
// THE CONTROLLER LOOKUP IS LIVE. An earlier revision of this header warned that FindParameter
// returned null because ControllerEditor.ControllerContext.cs ported ActiveController without its
// lazy pull. That is no longer so: the getter there calls PullControllerFromGraph when the cached
// controller is unset, as export 7174-7181 calls SyncCurrentController.
//
// NO LICENCE CODE. None of the four members touches the HWID/HMAC validation the class carries
// elsewhere, so nothing was stripped from them.
//
// NO DECOMPILER DAMAGE. All four bodies decompile as straight-line code -- no `while (true)` switch
// dispatch, no unreachable arm, nothing to attribute to the known de4dot control-flow fault. The
// rewrites below are these: the two `bool flag`/`bool flag2` temporaries are given names; the unused
// `out` index at the FindParameter call site is written `out _` where the export declares a
// discarded local; the type test is written `!= Int` with the 0.008 arms first, where export
// 14335-14353 tests `== Int` with the 1f arms first and then `else if (!flag)` -- the same four arms
// under the same conditions; InvertMode lists the same six switch-expression arms in a different
// order, which cannot matter because the five patterns are distinct constants; and FindParameter
// tests `!TryGetIndex(...)` and returns null first where export 8380-8384 tests the hit first.
// TryGetIndex is the port's name for EditorUtils.TryFindIndex (EditorUtils.cs 2387), and the
// IndexOf it calls has the same body as FindIndex (2370), including the null-element skip.
//
// ==================================== 2019 vs 2022 =============================================
//
// ControllerEditor ships a single build, so there is no second decompilation to diff this against.
//
// Audit status: VERIFIED -- all four bodies re-diffed 2026-12-27 statement by statement against the
// current export at 8372-8385, 14303-14314, 14316-14319 and 14321-14359. Every constant (0.008f,
// 1f, -1), every branch direction and the six-arm switch's fall-through to Greater are as shipped.
// The differences are the accessibility of the one-argument overload and the spellings listed under
// NO DECOMPILER DAMAGE. Static comparison only; nothing was run in Unity.

using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace DreadScripts.ControllerEditor
{
    internal partial class ControllerEditor : EditorWindow
    {
        #region Condition inversion

        /// <summary>
        /// <paramref name="condition"/> reversed, moving its threshold as well if the user's
        /// "Reverse Adjusts Values" setting says so.
        /// </summary>
        /// <remarks>
        /// <para>
        /// The entry point the interactive reverse commands use, as opposed to the overload that
        /// takes the flag outright. The setting is read live and combined with the control key, so
        /// holding Ctrl reverses with the opposite behaviour to whatever is configured -- a
        /// deliberate escape hatch rather than a modifier that only ever adds.
        /// </para>
        /// <para>
        /// Because the flag is read from <see cref="Event.current"/>, this may only be called from
        /// inside a GUI callback; the shipped code has the same constraint and both of its call
        /// sites are inspector button handlers.
        /// </para>
        /// </remarks>
        internal static AnimatorCondition InvertCondition(AnimatorCondition condition)
        {
            return InvertCondition(condition,
                (bool)EditorSettings.Instance.reverseModifiesValues ^ Event.current.control);
        }

        /// <summary>
        /// <paramref name="condition"/> with its comparison reversed, and, when
        /// <paramref name="adjustThreshold"/> is set, its threshold nudged past the boundary so the
        /// result is the exact complement of the original.
        /// </summary>
        /// <param name="adjustThreshold">
        /// Whether to move the threshold as well as the comparison. Only affects Greater and Less;
        /// the other modes are exact complements of one another already.
        /// </param>
        /// <remarks>
        /// <para>
        /// Without the adjustment, reversing <c>x &gt; 0.5</c> gives <c>x &lt; 0.5</c> and the value
        /// 0.5 itself satisfies neither, so a parameter sitting exactly on the boundary stops
        /// matching any of the transitions that used to partition it. With it, the threshold moves
        /// to the far side of the boundary instead: by one for an Int parameter, and by 0.008 -- the
        /// vendor's hardcoded epsilon -- for anything else.
        /// </para>
        /// <para>
        /// The parameter is looked up to decide which of those two steps to take, and when it cannot
        /// be found the threshold is left alone rather than guessed at.
        /// </para>
        /// </remarks>
        private static AnimatorCondition InvertCondition(AnimatorCondition condition, bool adjustThreshold)
        {
            AnimatorCondition result = condition;
            result.mode = InvertMode(condition.mode);

            if (adjustThreshold)
            {
                // Both tests are against the incoming mode, not the inverted one: a Greater is what
                // needs its threshold raised, and it has already become a Less in `result`.
                bool wasGreater = condition.mode == AnimatorConditionMode.Greater;
                bool wasLess = condition.mode == AnimatorConditionMode.Less;

                if (wasGreater || wasLess)
                {
                    AnimatorControllerParameter parameter = FindParameter(condition.parameter, out _);
                    if (parameter != null)
                    {
                        if (parameter.type != AnimatorControllerParameterType.Int)
                        {
                            if (wasGreater)
                            {
                                result.threshold += 0.008f;
                            }
                            else
                            {
                                result.threshold -= 0.008f;
                            }
                        }
                        else if (wasGreater)
                        {
                            result.threshold += 1f;
                        }
                        else
                        {
                            result.threshold -= 1f;
                        }
                    }
                }
            }

            return result;
        }

        /// <summary>The comparison that accepts everything <paramref name="mode"/> rejects.</summary>
        /// <remarks>
        /// Greater and Less are each other's opposite here only in the loose sense -- the boundary
        /// value belongs to neither -- which is what the threshold adjustment in
        /// <see cref="InvertCondition(AnimatorCondition, bool)"/> exists to repair. Note also that
        /// the final arm is a catch-all rather than a Less case: any mode that is not one of the
        /// five named, including a value Unity might add later, comes back as Greater. That is as
        /// shipped.
        /// </remarks>
        private static AnimatorConditionMode InvertMode(AnimatorConditionMode mode)
        {
            return mode switch
            {
                AnimatorConditionMode.NotEqual => AnimatorConditionMode.Equals,
                AnimatorConditionMode.Equals => AnimatorConditionMode.NotEqual,
                AnimatorConditionMode.If => AnimatorConditionMode.IfNot,
                AnimatorConditionMode.IfNot => AnimatorConditionMode.If,
                AnimatorConditionMode.Greater => AnimatorConditionMode.Less,
                _ => AnimatorConditionMode.Greater,
            };
        }

        /// <summary>
        /// The parameter named <paramref name="name"/> on <see cref="ActiveController"/>, or null
        /// when there is no controller or no such parameter.
        /// </summary>
        /// <param name="index">
        /// Its position in the controller's parameter array, or -1 on either kind of miss. Callers
        /// that go on to edit the array need the position, since writing a parameter back means
        /// assigning the whole array.
        /// </param>
        /// <remarks>
        /// A class-wide helper rather than part of the inversion region; see the file header for why
        /// it is parked here and where it should end up.
        /// </remarks>
        private static AnimatorControllerParameter FindParameter(string name, out int index)
        {
            if (!ActiveController)
            {
                index = -1;
                return null;
            }

            AnimatorControllerParameter[] parameters = ActiveController.parameters;
            if (!parameters.TryGetIndex(p => p.name == name, out index))
            {
                return null;
            }

            return parameters[index];
        }

        #endregion
    }
}
