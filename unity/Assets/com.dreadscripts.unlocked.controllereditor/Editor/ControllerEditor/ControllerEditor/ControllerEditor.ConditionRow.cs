// Reconstructed from: reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/ControllerEditor.cs
//
//   TestVisitor    -> DrawConditionRow, line 10339
//     _003C_003Ec__DisplayClass285_0 -> dissolved into DrawConditionRow
//     _IteratorDefinition       -> the local renaming
//     publisherDefinition       -> the local controlName
//     m_ConfigurationDefinition -> the local condition
//     m_ProcDefinition          -> the local parameterChanged
//     wrapperReg, _AnnotationReg, _VisitorReg, m_AlgoReg -> not ported, cached-delegate fields
//     CompareServer             -> the local function DrawParameterNameField
//     SetServer, PostServer, SetupServer -> the lambdas of the strict-match select button
//     EnableServer, PublishServer, PopServer, ComputeServer -> the rest of the same three predicates
//
// Line numbers are relative to the decompiled snapshot at the time of the port;
// the member names are the durable reference.
//
// ==================================== NOTES ===================================================
//
// One row of the condition editor: the element callback all three condition ReorderableLists share
// (see ControllerEditor.ConditionList.cs). It edits a ConditionMultiEditor, which may stand for the
// same condition on many transitions at once, so every field is wrapped in a MixedValueScope keyed
// on that row's per-field disagreement flags and the writes go through the row's setters rather
// than onto the transition.
//
// The row draws one of two layouts. If the condition names a parameter the controller does not
// have, it gets a parameter picker, the stored name, a "Parameter not found in Controller!" notice
// and a type dropdown that creates the missing parameter. Otherwise it gets the pick/select pair,
// the parameter dropdown, a mode dropdown typed to the parameter, and a threshold field.
//
// The three enums BoolModes / IntModes / FloatModes exist to give each parameter type a dropdown
// with only the comparisons that type admits; all three are cast straight to and from
// AnimatorConditionMode, whose values they share.
//
// The tail of the row -- after both layouts -- is where the edits are committed. The three change
// flags are read there and turned into SetParameter / SetMode / SetThreshold calls on the row, each
// of which rewrites every target in one undo step. Nothing before that point touches a transition,
// which is what lets the mode-coercion block below fix up a nonsensical mode (a Float condition
// left on Equals, say) and have the fix committed by the same mechanism as a user edit.
//
// THE CLOSURE, AS THE SNAPSHOT NOW RENDERS IT. The current export no longer contains
// `_003C_003Ec__DisplayClass285_0` as a type: its captured fields are rendered as locals of
// DrawConditionElement and CompareServer as a local function at 10588-10604, inside the method's
// own range. The display-class entry above therefore carries no line range any more -- the old one,
// 6776-6846, now lands on unrelated field declarations -- and it and its members are sub-entries of
// the method. The paragraph below describes the port-time rendering.
//
// THE CLOSURE. The decompiled body threads a compiler-generated display class through itself
// because four of its locals are captured -- by the LINQ predicates in the two selection buttons
// and by the parameter-name field, which is a captured method rather than a lambda. It is dissolved
// here: the four fields become locals and CompareServer becomes a local function, which is what the
// source must have been for the compiler to have emitted a display class with a method on it.
//
// THE THRESHOLD CONTROL NAMES. Each threshold field is given the control name "Threshold{n}" from a
// counter that is incremented here and reset elsewhere per frame. Only Float and Int rows take a
// number, so the numbering is over threshold fields rather than over rows, which is what
// ControllerEditor.ConditionSection.cs's up/down arrow handling walks.
//
// =========================== LICENCE GATE, NOT PORTED =========================================
//
// Two, both the scattered inline `(Func<bool>)delegate { HMACSHA256 over the licence key, compared
// against licenseToken }` with `if (!that()) return;` in front of what follows, and both dropped on
// the package-wide basis recorded in ControllerEditor.TransitionSection.cs:
//
//   * decompiled 11528-11535, before the row draws anything at all. Under it an unlicensed row
//     would be blank -- the ReorderableList would still reserve its height and draw its background,
//     with no controls in it.
//   * decompiled 11712-11719, between the two layouts and the commit tail. Under it a row would
//     draw and respond normally and then discard every edit, including the remove button.
//
// Both are removed and the code they guarded is kept. Nothing else in decompiled 11510-11761 is
// licence-related.
//
// ============================== DELIBERATE DEVIATION ==========================================
//
// The dead `int num3 = -1;` at decompiled 10538 (`num2`, 11602 at port time) is dropped: the very next statement overwrites it
// with the EnumPopup result and nothing reads it in between.
//
// `(int)(AnimatorControllerParameterType)(object)EditorGUI.EnumPopup(...)` is written without the
// `(object)`, which is ILSpy's rendering of the unbox and not a conversion the source can have
// contained.
//
// Four inverted tests are written the way round the source must have had them, all ILSpy renderings
// of a branch-if-true: `(!num) ? Rect.zero : new Rect(source){...}`, `(!_Iterator) ? Rect.zero :
// targetRect`, `(type != Trigger) ? 50 : 100` and `(type != Bool) ? 50 : 100`. The mode-coercion
// block's `if (type <= Int || mode <= IfNot) { if (type != Float) { ... } else { ... } } else { ... }`
// is written as the equivalent three-armed chain; the arms and their guards are unchanged.
//
// SIX PLACES WHERE THE BEHAVIOUR DIFFERS from the shipped body, not just the spelling:
//   * Both selection buttons go through the private helper SelectTransitionsWithCondition, which
//     has no decompiled counterpart. The shipped code (10386-10409) writes the same gather out
//     twice: every state's transitions, then the active machine's anyStateTransitions, then its
//     entryTransitions, filtered by the predicate and unioned into Selection.objects. The helper
//     takes the any-state transitions from VisibleAnyStateTransitions
//     (ControllerEditor.ConditionMergeSplit.cs) instead -- the ROOT machine's, restricted to those
//     whose destination is a state or child machine of the active one. The other two sources and
//     the Concat/Distinct into the selection (AddToSelection, ControllerEditor.StateSection.cs) are
//     as shipped.
//   * The strict-match button calls the four-argument ConditionsMatch with `out _`; the shipped
//     three-argument wrapper (11739) is not ported.
//   * The parameter dropdown resolves `advancedPopupMethod` on first use and falls back to
//     EditorGUI.Popup when it cannot be found. Shipped (10414-10434) the method is only ever
//     assigned by the reflection priming (16284) and is invoked unguarded.
//   * The same dropdown accepts a pick only when the returned index is in range and differs from
//     the current one, for both dropdown kinds. Shipped, the searchable arm tests `!= index` alone,
//     and the legacy arm assigns `GetParameterName(Popup(..))` unconditionally and takes the change
//     from EditorGUI.EndChangeCheck -- which indexes the controller's parameters with whatever the
//     popup returned.
//   * The picked name is read from the cached `parameterNames[picked]`, where the shipped code
//     calls GetParameterName (8426), i.e. `ActiveController().parameters[i].name`. The
//     missing-parameter picker still reads the controller, as shipped.
//   * The remove button's tail. Shipped (10577-10587): RemoveFromAll; then, only with no transition
//     focused, either RefreshSharedConditionEditors (shared view) or `allConditionEditors.RemoveAt
//     (index)` plus RebuildConditionList (whole-selection view); with a transition focused, nothing
//     further. Here every case calls RefreshSharedConditions and then GUIUtility.ExitGUI(), so the
//     rows are rebuilt from the transitions in all three views and the rest of the current GUI
//     event is abandoned.
//
// The decompiled `EditorUtils.contents()` / `styles()` are read as properties, and
// `def2.SliceLeft(3f, isfield: true)` as `SliceLeft(3f, absolute: true)` -- the ported parameter
// name. Both are recorded in the EditorUtils files that own those members.
//
// ==================================== 2019 vs 2022 =============================================
//
// ControllerEditor ships a single build, so there is no second decompilation to diff this against.
//
// Audit status: VERIFIED -- re-audited 2026-12-27 against the current export, ControllerEditor.cs
// 10339-10605, after the code changes of the three commits since the a81abe4 stamp. Compared
// statement for statement: the early outs, the remove / add-type / fields rects, both layouts in
// full with every SliceLeft width and its absolute flag, all three MixedValueScope indices, the
// parameter-name field against the local function at 10588-10604, the missing-parameter picker
// and its "Add" type dropdown with the "New Parameter" fallback and the ArrayUtility.Add, the mode
// dropdown's three typed enums, the threshold field's Float/Int split and its control-name
// counter, the mode-coercion chain (shipped as an `if` plus a two-case `switch`, here the same
// three arms), and the three commit calls. The differences are the six listed under DELIBERATE
// DEVIATION plus the spelling-only ones beside them, and nothing else. Callees read in both
// trees: GetParameterName (8426), the shipped three-argument ConditionsMatch (11739), and the
// port's AddToSelection and VisibleAnyStateTransitions. No `goto`, residual dispatch `switch`,
// `while (true)` or unresolved `smethod_N` in the range; the two licence delegates (10356-10363
// and 10553-10560) are the only things removed. Not followed on this pass: ConditionMultiEditor's
// SetParameter / SetMode / SetThreshold / RemoveFromAll and MixedValueScope, which other files
// own. Line numbers in the NOTES and LICENCE GATE prose above are from the port-time snapshot.

using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using DreadScripts.Common;

namespace DreadScripts.ControllerEditor
{
    internal partial class ControllerEditor : EditorWindow
    {
        #region Condition row

        /// <summary>
        /// Draws one condition of the condition editor and commits whatever the user changed to
        /// every transition that row stands for.
        /// </summary>
        /// <param name="rect">The row strip the list allotted.</param>
        /// <param name="index">The row's position in <see cref="CurrentConditionEditors"/>.</param>
        /// <param name="isActive">Unused, as shipped. Part of the element-callback signature.</param>
        /// <param name="isFocused">Unused, as shipped.</param>
        private static void DrawConditionRow(Rect rect, int index, bool isActive, bool isFocused)
        {
            if (!ActiveController)
            {
                return;
            }

            List<ConditionMultiEditor> editors = CurrentConditionEditors;

            // The list can outlive the set it was built around by a frame; drawing a row that is no
            // longer there would throw rather than merely look wrong.
            if (index >= editors.Count || index < 0)
            {
                return;
            }

            ConditionMultiEditor editor = editors[index];
            AnimatorCondition condition = editor.condition;
            AnimatorControllerParameter parameter = FindParameter(condition.parameter, out int parameterIndex);

            bool modeChanged = false;
            bool thresholdChanged = false;

            bool missing = parameter == null;
            string controlName = $"ConditionParameterField{index}";
            bool renaming = GUI.GetNameOfFocusedControl() == controlName;
            bool parameterChanged = false;

            // The shipped code carries this as a method on the row's closure. It is drawn on top of
            // whichever parameter control the layout below uses, and only while it has focus:
            // off-focus it is given Rect.zero, so the dropdown underneath shows through. A
            // right-click anywhere over that control is what gives it focus.
            void DrawParameterNameField(Rect targetRect)
            {
                Event fieldEvent = Event.current;
                if (renaming && fieldEvent.type == EventType.KeyDown && fieldEvent.keyCode == KeyCode.Escape)
                {
                    GUI.FocusControl(string.Empty);
                }

                EditorGUI.BeginChangeCheck();
                GUI.SetNextControlName(controlName);
                condition.parameter = EditorGUI.DelayedTextField(renaming ? targetRect : Rect.zero, condition.parameter);
                parameterChanged = EditorGUI.EndChangeCheck();

                if (fieldEvent.type == EventType.MouseUp && fieldEvent.button == 1
                    && targetRect.Contains(fieldEvent.mousePosition))
                {
                    GUI.FocusControl(controlName);
                    fieldEvent.Use();
                }
            }

            Rect removeRect = new Rect(rect.width - 22f, rect.y + 2f, 32f, 18f);
            Rect addTypeRect = missing
                ? new Rect(removeRect) { width = 60f, x = removeRect.x - 60f }
                : Rect.zero;
            Rect fieldsRect = new Rect(rect.x, rect.y + 2f, rect.width - addTypeRect.width - 40f,
                EditorGUIUtility.singleLineHeight);

            if (missing)
            {
                Rect pickerRect = fieldsRect.SliceLeft(50f);
                Rect nameRect = new Rect(pickerRect)
                {
                    x = pickerRect.x + 3f,
                    width = pickerRect.width - 3f
                };

                fieldsRect.SliceLeft(3f, absolute: true);
                Rect noticeRect = fieldsRect.SliceLeft(100f);

                DrawParameterNameField(pickerRect);

                if (!renaming)
                {
                    using (new MixedValueScope(editor.mixedValues[0]))
                    {
                        EditorGUI.BeginChangeCheck();
                        int picked = EditorGUI.Popup(pickerRect, -1, parameterNames);
                        if (EditorGUI.EndChangeCheck())
                        {
                            condition.parameter = ActiveController.parameters[picked].name;
                            parameterChanged = true;
                        }
                    }

                    // The dropdown is drawn with no selection, so the stored name is labelled over it.
                    GUI.Label(nameRect, condition.parameter);
                }

                GUI.Label(noticeRect, "Parameter not found in Controller!");

                EditorGUI.BeginChangeCheck();
                int addedType = (int)(AnimatorControllerParameterType)EditorGUI.EnumPopup(
                    addTypeRect, (AnimatorControllerParameterType)(-1));

                Rect addLabelRect = new Rect(addTypeRect) { x = addTypeRect.x + 3f };
                GUI.Label(addLabelRect, "Add");

                if (EditorGUI.EndChangeCheck())
                {
                    string added = string.IsNullOrEmpty(condition.parameter) ? "New Parameter" : condition.parameter;
                    ActiveController.AddParameter(added, (AnimatorControllerParameterType)addedType);

                    // Appended rather than re-read: the name cache is rebuilt elsewhere, and the
                    // dropdown has to show the new parameter on this frame.
                    ArrayUtility.Add(ref parameterNames, added);
                    condition.parameter = added;
                    parameterChanged = true;
                }
            }
            else
            {
                Rect pickRect = fieldsRect.SliceLeft(20f, absolute: true);
                Rect parameterRect = fieldsRect.SliceLeft(
                    parameter.type == AnimatorControllerParameterType.Trigger ? 100 : 50);
                Rect selectRect = new Rect(parameterRect)
                {
                    width = 20f,
                    x = parameterRect.x + parameterRect.width - 40f
                };
                Rect modeRect = fieldsRect.SliceLeft(
                    parameter.type == AnimatorControllerParameterType.Bool ? 100 : 50);
                Rect thresholdRect = fieldsRect.SliceLeft(100f);

                // Adds every transition carrying an equivalent condition to the selection. Matching
                // is strict here regardless of the user's matching options: this button means "this
                // condition", not "a condition I would group with this one".
                if (GUI.Button(pickRect, EditorUtils.contents.pickable, EditorUtils.styles.paddedBox))
                {
                    SelectTransitionsWithCondition(c => ConditionsMatch(condition, c, strict: true, out _));
                }

                // The same, by parameter name only: every transition that mentions this parameter
                // at all. Drawn as a bare invisible button, with its icon labelled over it below.
                if (GUI.Button(selectRect, GUIContent.none, GUIStyle.none))
                {
                    SelectTransitionsWithCondition(c => c.parameter == condition.parameter);
                }

                DrawParameterNameField(parameterRect);

                if (!parameterChanged && !renaming)
                {
                    using (new MixedValueScope(editor.mixedValues[0]))
                    {
                        // The Animator window can be opened before the other reflection caches.
                        // Resolve the searchable popup here and fall back to Unity's public API.
                        advancedPopupMethod ??= typeof(EditorGUI).GetMethod("AdvancedPopup",
                            PrimingBindingFlags, null, new[] { typeof(Rect), typeof(int), typeof(string[]) }, null);
                        int picked = EditorSettings.Instance.useLegacyDropdown || advancedPopupMethod == null
                            ? EditorGUI.Popup(parameterRect, parameterIndex, parameterNames)
                            : (int)advancedPopupMethod.Invoke(null, new object[] { parameterRect, parameterIndex, parameterNames });
                        if (picked >= 0 && picked < parameterNames.Length && picked != parameterIndex)
                        {
                            condition.parameter = parameterNames[picked];
                            parameterChanged = true;
                        }
                    }
                }

                GUI.Label(selectRect, EditorUtils.contents.pickable, GUIStyle.none);

                if (parameter.type != AnimatorControllerParameterType.Trigger)
                {
                    using (new MixedValueScope(editor.mixedValues[1]))
                    {
                        EditorGUI.BeginChangeCheck();

                        Enum selected;
                        if (parameter.type == AnimatorControllerParameterType.Int)
                        {
                            selected = (IntModes)condition.mode;
                        }
                        else if (parameter.type == AnimatorControllerParameterType.Bool)
                        {
                            selected = (BoolModes)condition.mode;
                        }
                        else
                        {
                            selected = (FloatModes)condition.mode;
                        }

                        selected = EditorGUI.EnumPopup(modeRect, selected);

                        if (EditorGUI.EndChangeCheck())
                        {
                            condition.mode = (AnimatorConditionMode)selected;
                            modeChanged = true;
                        }
                    }

                    using (new MixedValueScope(editor.mixedValues[2]))
                    {
                        EditorGUI.BeginChangeCheck();

                        if (parameter.type == AnimatorControllerParameterType.Float)
                        {
                            GUI.SetNextControlName("Threshold" + thresholdControlCounter);
                            thresholdControlCounter++;
                            condition.threshold = EditorGUI.FloatField(thresholdRect, condition.threshold);
                        }
                        else if (parameter.type == AnimatorControllerParameterType.Int)
                        {
                            GUI.SetNextControlName("Threshold" + thresholdControlCounter);
                            thresholdControlCounter++;
                            condition.threshold = EditorGUI.IntField(thresholdRect, (int)condition.threshold);
                        }

                        if (EditorGUI.EndChangeCheck())
                        {
                            thresholdChanged = true;
                        }
                    }
                }

                // Coerces a mode the parameter's type cannot express, which is how a condition
                // survives its parameter being retyped under it.
                if (parameter.type > AnimatorControllerParameterType.Int
                    && condition.mode > AnimatorConditionMode.IfNot)
                {
                    condition.mode = AnimatorConditionMode.If;
                    modeChanged = true;
                }
                else if (parameter.type == AnimatorControllerParameterType.Float)
                {
                    if (((int)condition.mode).IsOutside(3, 5))
                    {
                        condition.mode = AnimatorConditionMode.Greater;
                        modeChanged = true;
                    }
                }
                else if (parameter.type == AnimatorControllerParameterType.Int
                         && condition.mode < AnimatorConditionMode.Greater)
                {
                    condition.mode = AnimatorConditionMode.Equals;
                    modeChanged = true;
                }
            }

            // Nothing above has touched a transition; this is where the row's setters push each
            // changed field onto every target it stands for.
            if (parameterChanged)
            {
                editor.SetParameter(condition.parameter);
            }

            if (modeChanged)
            {
                editor.SetMode(condition.mode);
            }

            if (thresholdChanged)
            {
                editor.SetThreshold(condition.threshold);
            }

            if (!GUI.Button(removeRect, EditorUtils.contents.removeCondition, EditorUtils.styles.footerButton))
            {
                return;
            }

            editor.RemoveFromAll();
            RefreshSharedConditions();
            // The ReorderableList drawing this event still has the old row indices.
            GUIUtility.ExitGUI();
        }

        /// <summary>
        /// Adds to the selection every transition of the active state machine that carries a
        /// condition satisfying <paramref name="matches"/>.
        /// </summary>
        private static void SelectTransitionsWithCondition(Func<AnimatorCondition, bool> matches)
        {
            if (!ActiveStateMachine) return;
            AddToSelection(ActiveStateMachine.states
                .SelectMany(s => s.state.transitions).Cast<AnimatorTransitionBase>()
                .Concat(VisibleAnyStateTransitions())
                .Concat(ActiveStateMachine.entryTransitions)
                .Where(t => t.conditions.Any(matches)));
        }

        #endregion
    }
}
