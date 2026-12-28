// Reconstructed from: reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/ControllerEditor.cs
//
//   DrawDefaultsTab -> DrawDefaultsTab, line 3551
//   DrawTransitionDefaults -> DrawTransitionDefaults, line 3569
//   DrawStateDefaults -> DrawStateDefaults, line 3631
//   DrawOtherDefaults -> DrawOtherDefaults, line 3735
//   DrawNodeColorField -> DrawNodeColorField, line 3538
//
// Line numbers are relative to the decompiled snapshot audited on 2026-12-27; the member names are
// the durable reference.
//
// DELIBERATE DEVIATION
// * The "Apply to new" toggles for states, transitions and layers are additions. All three are on by
//   default, and HarmonyPatchManager.CreationDefaults.cs reads them.
// * Copy and Paste are text buttons. Paste uses the Undo label "Paste Transition Defaults", then
//   updates the serialized object and saves. The export only records Undo and copies.
// * Restoring defaults destroys the old temporary template before the rebuild creates a new one.
// * The layer sample button stays enabled and shows a message when no state machine is open. The export
//   disables it. The three positions are saved together.
// * The repeated parameter field, toggle and confirmation code is in helpers.
//
// NOTES
// DrawNodeColorField is used by the cosmetics tab, in ControllerEditorWindow.Cosmetics.cs.
//
// Audit status: VERIFIED -- diffed statement by statement against lines 3605-3834 and 3900-3910
// (2026-12-27): every field, label, width, disabled group and save. ReleaseTemplate and the code that
// reads the added toggles were also read. Source comparison only; not run in Unity.

using DreadScripts.Common;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace DreadScripts.ControllerEditor
{
    internal partial class ControllerEditorWindow
    {
        /// <summary>
        /// Draws the second tab: the template state and transition new ones are cloned from, plus
        /// the assorted defaults that belong to neither.
        /// </summary>
        private static void DrawDefaultsTab()
        {
            selectedDefaultsTab = GUILayout.Toolbar(selectedDefaultsTab, defaultsTabLabels, "toolbarbutton");
            Common.SharedEditorUtils.Separator();

            switch (selectedDefaultsTab)
            {
                case 0:
                    DrawTransitionDefaults();
                    break;
                case 1:
                    DrawStateDefaults();
                    break;
                case 2:
                    DrawOtherDefaults();
                    break;
            }
        }

        /// <summary>
        /// The template <see cref="AnimatorStateTransition"/>, laid out the way Unity's own
        /// transition inspector lays it out.
        /// </summary>
        /// <remarks>
        /// Edited through a <see cref="SerializedObject"/> rather than through the settings
        /// framework because the template is a real Unity object, which buys undo support and the
        /// stock property drawers for free. The settings block only stores a reference to it, so a
        /// modification has to be pushed to <c>SettingsPersistence</c> explicitly -- hence the
        /// <c>hasModifiedProperties</c> read below, which must happen *before*
        /// <see cref="SerializedObject.ApplyModifiedProperties"/> clears the flag.
        /// </remarks>
        private static void DrawTransitionDefaults()
        {
            EditorSettings.Instance.useTransitionDefaults.value = EditorGUILayout.ToggleLeft("Apply to new transitions", EditorSettings.Instance.useTransitionDefaults.value);
            transitionObject.Update();

            using (new GUILayout.HorizontalScope())
            {
                GUILayout.FlexibleSpace();

                if (GUILayout.Button("Copy", EditorStyles.miniButton))
                {
                    if (!ControllerEditor.copiedTransitionSettings)
                        ControllerEditor.copiedTransitionSettings = new AnimatorStateTransition();
                    ControllerEditor.CopyTransitionSettings(EditorSettings.Instance.defaultTransition,
                        ControllerEditor.copiedTransitionSettings);
                }
                using (new EditorGUI.DisabledScope(!ControllerEditor.copiedTransitionSettings))
                {
                    if (GUILayout.Button("Paste", EditorStyles.miniButton))
                    {
                        Undo.RecordObject(EditorSettings.Instance.defaultTransition, "Paste Transition Defaults");
                        ControllerEditor.CopyTransitionSettings(ControllerEditor.copiedTransitionSettings,
                            EditorSettings.Instance.defaultTransition);
                        transitionObject.Update();
                        SettingsPersistence.Save();
                    }
                }

                if (ConfirmRestoreDefaults())
                {
                    EditorSettings.ReleaseTemplate(EditorSettings.Instance.defaultTransition);
                    EditorSettings.Instance.defaultTransition = null;
                    RebuildTransitionSerializedObject();
                    SettingsPersistence.Save();
                }
            }

            using (new GUILayout.HorizontalScope())
            {
                EditorGUILayout.PropertyField(transitionHasExitTime);
                using (new EditorGUI.DisabledScope(!transitionHasExitTime.boolValue))
                {
                    EditorGUILayout.PropertyField(transitionExitTime);
                }
            }

            using (new GUILayout.HorizontalScope())
            {
                EditorGUILayout.PropertyField(transitionHasFixedDuration);
                EditorGUILayout.PropertyField(transitionDuration);
            }

            EditorGUILayout.PropertyField(transitionOffset);
            EditorGUILayout.PropertyField(transitionInterruptionSource);

            using (new GUILayout.HorizontalScope())
            {
                EditorGUILayout.PropertyField(transitionOrderedInterruption);
                EditorGUILayout.PropertyField(transitionMute);
            }

            using (new GUILayout.HorizontalScope())
            {
                EditorGUILayout.PropertyField(transitionCanTransitionToSelf);
                EditorGUILayout.PropertyField(transitionSolo);
            }

            bool hasModifiedProperties = transitionObject.hasModifiedProperties;
            transitionObject.ApplyModifiedProperties();
            if (hasModifiedProperties)
            {
                SettingsPersistence.Save();
            }
        }

        /// <summary>
        /// The template <see cref="AnimatorState"/>, laid out the way Unity's own state inspector
        /// lays it out.
        /// </summary>
        /// <remarks>
        /// Four of the state's fields -- speed, normalized time, mirror and cycle offset -- can each
        /// be driven either by a literal or by an animator parameter, and the serialised object
        /// carries both a value and a parameter name for each. The "Parameter" toggle on the right
        /// of each row picks which is live, and the row redraws as a parameter-name field when it is
        /// on. The disabled dropdown button beside those name fields is chrome only: Unity's own
        /// inspector offers a parameter picker there, and this reproduces its shape without its
        /// contents, which is why <see cref="emptyDropdownOptions"/> is empty.
        /// </remarks>
        private static void DrawStateDefaults()
        {
            EditorSettings.Instance.useStateDefaults.value = EditorGUILayout.ToggleLeft("Apply to new states", EditorSettings.Instance.useStateDefaults.value);
            stateObject.Update();

            using (new GUILayout.HorizontalScope())
            {
                GUILayout.Label(EditorUtils.contents.animatorStates, GUILayout.Width(35f), GUILayout.Height(35f));

                using (new GUILayout.VerticalScope())
                {
                    EditorGUILayout.PropertyField(stateName, new GUIContent(string.Empty));

                    using (new GUILayout.HorizontalScope())
                    {
                        EditorGUIUtility.labelWidth = 35f;
                        EditorGUILayout.PropertyField(stateTag);
                        EditorGUIUtility.labelWidth = 0f;

                        if (ConfirmRestoreDefaults())
                        {
                            EditorSettings.ReleaseTemplate(EditorSettings.Instance.defaultState);
                            EditorSettings.Instance.defaultState = null;
                            RebuildStateSerializedObject();
                            SettingsPersistence.Save();
                        }
                    }
                }
            }

            EditorGUILayout.Space();
            EditorGUILayout.PropertyField(stateMotion);
            EditorGUILayout.PropertyField(stateSpeed);

            using (new GUILayout.HorizontalScope())
            {
                // The indent is applied and removed by hand because only the left-hand field is
                // meant to sit under it; the toggle on the right stays flush.
                EditorGUI.indentLevel++;
                using (new EditorGUI.DisabledScope(!stateSpeedParameterActive.boolValue))
                {
                    stateSpeedParameter.stringValue = EditorGUILayout.TextField("Multiplier", stateSpeedParameter.stringValue, "textfielddropdowntext");
                }
                EditorGUI.indentLevel--;

                DrawInactiveParameterPicker();

                DrawParameterToggle(stateSpeedParameterActive);
            }

            using (new GUILayout.HorizontalScope())
            {
                if (stateTimeParameterActive.boolValue)
                {
                    stateTimeParameter.stringValue = EditorGUILayout.TextField("Normalized Time", stateTimeParameter.stringValue, "textfielddropdowntext");
                    DrawInactiveParameterPicker();
                }
                else
                {
                    // There is no literal to edit: normalized time only exists as a parameter, so
                    // the off state is a bare label rather than a field.
                    GUILayout.Label("Normalized Time");
                }

                DrawParameterToggle(stateTimeParameterActive);
            }

            using (new GUILayout.HorizontalScope())
            {
                if (stateMirrorParameterActive.boolValue)
                {
                    stateMirrorParameter.stringValue = EditorGUILayout.TextField("Mirror", stateMirrorParameter.stringValue, "textfielddropdowntext");
                    DrawInactiveParameterPicker();
                }
                else
                {
                    EditorGUILayout.PropertyField(stateMirror);
                }

                DrawParameterToggle(stateMirrorParameterActive);
            }

            using (new GUILayout.HorizontalScope())
            {
                if (stateCycleOffsetParameterActive.boolValue)
                {
                    stateCycleOffsetParameter.stringValue = EditorGUILayout.TextField("Cycle Offset", stateCycleOffsetParameter.stringValue, "textfielddropdowntext");
                    DrawInactiveParameterPicker();
                }
                else
                {
                    stateCycleOffset.floatValue = EditorGUILayout.Slider("Cycle Offset", stateCycleOffset.floatValue, 0f, 1f);
                }

                DrawParameterToggle(stateCycleOffsetParameterActive);
            }

            using (new GUILayout.HorizontalScope())
            {
                EditorGUILayout.PropertyField(stateWriteDefaults, new GUIContent("Write Defaults"));
                EditorGUILayout.PropertyField(stateIkOnFeet, new GUIContent("Foot IK"));
            }

            bool hasModifiedProperties = stateObject.hasModifiedProperties;
            stateObject.ApplyModifiedProperties();
            if (hasModifiedProperties)
            {
                SettingsPersistence.Save();
            }
        }

        private static void DrawInactiveParameterPicker()
        {
            using (new EditorGUI.DisabledScope(disabled: true))
            {
                EditorGUILayout.Popup(-1, emptyDropdownOptions, "textfielddropdown", GUILayout.Width(12f));
            }
        }

        private static void DrawParameterToggle(SerializedProperty active)
        {
            active.boolValue = EditorGUILayout.ToggleLeft("Parameter", active.boolValue, GUILayout.Width(90f));
        }

        /// <summary>Draws the restore button and, when clicked, asks before anything is discarded.</summary>
        private static bool ConfirmRestoreDefaults()
        {
            return Common.EditorGuiUtils.Button(EditorUtils.contents.restoreDefaults, GUI.skin.label, GUILayout.Width(20f), GUILayout.Height(20f))
                && EditorUtility.DisplayDialog("Restoring Default Settings", "Are you sure you want to restore the default settings?", "Restore", "Cancel");
        }

        /// <summary>
        /// The defaults that belong to neither template: which animator is targeted, and how a newly
        /// created layer's state machine is laid out.
        /// </summary>
        private static void DrawOtherDefaults()
        {
            using (new GUILayout.HorizontalScope(GUI.skin.box))
            {
                // The shipped code routes this through the EditorUtils extension CountPredicate
                // (decompiled EditorUtils.cs line 3139), whose entire body is this ObjectField call.
                // It is inlined rather than added to the shared EditorUtils partials.
                targetAnimator = (Animator)EditorGUILayout.ObjectField(
                    new GUIContent("Targeted Animator", "The Animator that should be targeted by default when building Masks"),
                    targetAnimator,
                    typeof(Animator),
                    true);

                alwaysUseTargetAnimator = Common.EditorGuiUtils.ToggleButton(alwaysUseTargetAnimator, new GUIContent("Always Use"), null, GUILayout.Width(85f));
            }

            using (new GUILayout.VerticalScope(GUI.skin.box))
            {
                EditorSettings.Instance.useLayerDefaults.value = EditorGUILayout.ToggleLeft("Apply to new layers", EditorSettings.Instance.useLayerDefaults.value);
                defaultLayerOptionsExpanded = EditorGUILayout.Foldout(defaultLayerOptionsExpanded, "Default Layer Options");
                if (defaultLayerOptionsExpanded)
                {
                    using (new IndentedLayoutScope())
                    {
                        EditorSettings.Instance.defaultLayerWeight.Value = EditorGUILayout.Slider("Default Layer Weight", EditorSettings.Instance.defaultLayerWeight.Value, 0f, 1f);
                        EditorSettings.Instance.defaultLayerMask.Draw("Default Layer Mask", false);

                        using (new EditorGUILayout.HorizontalScope(GUI.skin.box))
                        {
                            EditorSettings.Instance.defaultEntryPosition.DrawVector2Field("Entry Position");
                        }

                        using (new EditorGUILayout.HorizontalScope(GUI.skin.box))
                        {
                            EditorSettings.Instance.defaultAnyPosition.DrawVector2Field("AnyState Position");
                        }

                        using (new EditorGUILayout.HorizontalScope(GUI.skin.box))
                        {
                            EditorSettings.Instance.defaultExitPosition.DrawVector2Field("Exit Position");
                        }

                        if (GUILayout.Button("Sample from active state machine"))
                        {
                            var machine = AnimatorGraphReflection.GraphAccessors.ActiveStateMachine;
                            if (machine)
                            {
                                using (new SettingsDeferScope())
                                {
                                    EditorSettings.Instance.defaultEntryPosition.value = machine.entryPosition;
                                    EditorSettings.Instance.defaultAnyPosition.value = machine.anyStatePosition;
                                    EditorSettings.Instance.defaultExitPosition.value = machine.exitPosition;
                                }
                            }
                            else EditorUtility.DisplayDialog("Layer Defaults", "Open a state machine in the Animator first.", "OK");
                        }
                    }
                }
            }

            // Where the tool writes anything it generates. The setting is passed by its implicit
            // string conversion and written back explicitly, because the field is drawn by a helper
            // that deliberately owns no storage -- see EditorUtils.FolderField.
            string pickedFolder = EditorUtils.FolderField(EditorSettings.Instance.saveFolder, "Generated Assets Path");
            if (!string.IsNullOrEmpty(pickedFolder))
            {
                EditorSettings.Instance.saveFolder.Value = pickedFolder;
            }
        }

        /// <summary>
        /// One row of the node-colour table: a popup over Unity's node palette, plus a revert button.
        /// </summary>
        /// <remarks>
        /// The double cast is what bridges the stored float to the enum in both directions; see
        /// <see cref="NodeColor"/> for why the setting is a float in the first place.
        /// </remarks>
        internal static void DrawNodeColorField(FloatSetting setting, string label)
        {
            using (new GUILayout.HorizontalScope())
            {
                setting.Value = (float)(NodeColor)EditorGUILayout.EnumPopup(label, (NodeColor)setting.Value);

                if (Common.EditorGuiUtils.Button(EditorUtils.contents.reset, EditorUtils.styles.tightLabel, GUILayout.Width(18f), GUILayout.Height(18f)))
                {
                    setting.Reset();
                }
            }
        }
    }
}
