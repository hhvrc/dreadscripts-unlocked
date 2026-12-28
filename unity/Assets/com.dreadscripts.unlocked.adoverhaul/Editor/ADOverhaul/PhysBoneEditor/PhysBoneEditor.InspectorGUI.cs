// Reconstructed from: reverse-engineering/export/ADOverhaul2022/DreadScripts/ADOverhaul/ADOverhaul.cs
//
//   _AnnotationIdentifier -> foldouts,                     line 2641
//   m_CodeIdentifier      -> parameterReadoutSplitState,   line 2643
//   threadAuthentication  -> parameterReadoutSplitStateBuilt, line 2797
//   OnInspectorGUI        -> unchanged,                    line 2879
//   ConcatSingleton       -> HandleShortcuts,              line 3562
//   CollectSingleton      -> BuildParameterReadoutSplitState, line 3996
//   OnEnable              -> unchanged,                    line 4010
//   OnDisable             -> unchanged,                    line 4027
//   ViewSingleton         -> DrawIntegrationTypeToggle,    line 4145
//   PostSingleton         -> DrawBindingRow,               line 4160
//   ListSingleton         -> DrawBindingRowIfPresent,      line 4186
//   ForgotSingleton       -> NOT PORTED, line 4194 -- DrawPropertyWithCurveAndToggle in the current snapshot, a variant of DrawBindingRow with no caller in either build
//   UpdateSingleton       -> DrawCurveField,               line 4204
//
// Line numbers are relative to the decompiled snapshot at the time of the port;
// the member names are the durable reference.
//
// NOTES
// The eight foldout bodies and the header actions are lambdas inside OnInspectorGUI in the export
// (2909-3196). The port lifts each into a named method: DrawTransformsSection 2910-2953,
// DrawForcesSection 2957-2972, DrawLimitsSection 2974-3001, DrawCollisionsSection 3012-3040,
// DrawGrabPoseSection 3051-3059, DrawStretchSquishSection 3061-3068, DrawOptionsSection
// 3070-3165 (with DrawAvatarParameterNameField 3079-3140 and DrawLiveParameterReadout
// 3146-3164), DrawGizmoScopeToggle 3167-3184 and DrawGizmosSection 3185-3196.
// The foldout indices are written out as 0..7. The export uses a running counter with two
// literal resets; the sequence it produces is 0,1,2,3,4,5,6,7 in draw order.
// The three limit-rotation curves are cleared by one chained assignment that shares a single
// AnimationCurve, as in the export (2993-2997).
// DrawToolHeader is drawn last, after the commit, as in the export (3202).
// Equivalences checked while diffing: the suggestion filter uses Contains for the three suffixes
// where the export uses LastIndexOf(..., Ordinal) >= 0; DrawBindingRow passes a null label to
// PropertyField where the export branches on null; its tint tests activeBinding == binding where
// the export also tests isEditingProperty(), and activeBinding is null unless that holds (export
// 2810-2817); contents.copyFromComponent and contents.select are the export's eyeDropper and
// selectable icons (ADOEditorUtility.cs 574-576, 623-624) and styles.toggleStateColors is its
// validationColors (779); PlayableLayers() is the base layers followed by the special layers.
//
// NOT PORTED
// The licence gate. The shipped OnInspectorGUI is `if (FlushConfiguration()) { if (!<inline HMAC
// check>()) return; <the layout> } else if (!isLicensed) EnableConfiguration(ToggleEditorOverride);`
// (2891-2900 and 3204-3207). FlushConfiguration (7341) draws the activation panel, and
// EnableConfiguration (6606) draws its Locate, Info and Switch Editor buttons. All of it is
// dropped and the layout runs unconditionally.
// GetConfiguration (7321), the "License: ..." and "Authorized For: ..." labels drawn before
// DrawToolHeader (3201).
// The `activeEditor = this` assignment in OnEnable (4022). The export's static scene callback
// repaints through it (3300-3328); the port's instance callback does not need it.
//
// DELIBERATE DEVIATION
// Each item below is a place where the body differs from both builds.
// 1. footer.Draw() stands where GetConfiguration() was. LicenseFooter is new code in Common.
// 2. DrawToolHeader gets an extra "Switch Editor" menu item that calls ToggleEditorOverride. The
//    export passes no arguments here; its Switch Editor button was on the activation panel
//    (6640), which is gone.
// 3. OnEnable and OnDisable subscribe the instance method DrawSceneOverlay and track the owner in
//    sceneEditor, where the export subscribes the static DuringSceneGUI. OnEnable first removes
//    the previous owner's subscription. The shared part of OnEnable is ClaimScene. OnInspectorGUI
//    calls it again when the owner has closed, so a second open inspector gets the overlay and the
//    membership handles back. The export loses them until the next enable. OnDisable only clears the tool when this instance is
//    still the owner, and calls UpdateToolVisibility() where the export writes Tools.hidden =
//    false (4037-4042). The export calls ExitTool() on every disable.
// 4. "Set to Self" disposes the SerializedObject, and commits through ADOverhaul.CommitEdits, which
//    updates a running simulation. The export calls ApplyModifiedProperties and nothing
//    else (2922-2924).
// 5. The ignore-selection toggle only calls RefreshIgnoreTransformStates when the tool has just
//    been armed. In the export the same method also prunes the ignore list when the tool is
//    disarmed (3936-4004); the port moved that pruning to FinishIgnoreSelection, reached from the
//    mode setter in PhysBoneEditor.ToolModes.cs and from HandleShortcuts.
// 6. HandleShortcuts calls ADOverhaul.RecordToolExit and FinishIgnoreSelection before ExitTool
//    on Enter and Escape. The export calls only ExitTool (3609-3613).
// 7. The local opacity sliders use the SerializedProperty overload of EditorGUILayout.Slider. The
//    export assigns floatValue from the float overload on every repaint (3188-3189), which also
//    flattens differing values across a multi-selection.
// 8. The parameter field reserves its rect before the reflection lookup. The export reserves it
//    only when Unity has TextFieldDropDown (ADOEditorUtility.cs 2910-2918). Unity 2022.3 declares
//    that overload, so both take the same path.
// 9. The add-parameter menu calls Common's TryAddParameter where the export calls
//    AddParameterIfMissing (ADOEditorUtility.cs 1930), and logs through EditorLog.
//
// SHIPPED BUG
// Two labels are misspelled in both builds and reproduced: "Allow Collsion" (3008) and "Limit
// Opacitiy" on all four opacity sliders (3189, 3194).
//
// DEOBF-BUG
// None left. An earlier 2022 snapshot rendered the Grab & Pose permission rows as an endless
// `while (true)`. The current snapshot renders a plain `if` (3052-3056), the same as 2019.
//
// 2019 vs 2022
// No behavioural difference in the members this file ports. OnInspectorGUI (2019 line 2893) has
// the licence branch and the gizmo opacity branch inverted and is otherwise identical.
// HandleShortcuts (3579) has its arms and switch cases in the other order. DrawBindingRow (4171)
// has the label test inverted. BuildParameterReadoutSplitState (4013), OnEnable (4027),
// OnDisable (4044), DrawIntegrationTypeToggle (4156), DrawBindingRowIfPresent (4197),
// DrawPropertyWithCurveAndToggle (4205) and DrawCurveField (4215) are identical apart from
// parameter names.
//
// Audit status: VERIFIED -- every member and lifted section body compared with the 2022 regions above
// on 2026-12-28, and the 2019 IL makes the same calls and field accesses. OnEnable runs the same
// setup, once per enable, in both. The differences are the nine deviations listed. For 5 and 6 the
// mode setter and every caller of FinishIgnoreSelection were traced, and the extra pruning is a
// decision recorded in tests/COVERAGE.md. Unity's source confirms that a null PropertyField label
// falls back to the property's name and tooltip. Not run in Unity.

using System;
using System.Linq;
using DreadScripts.Common;
using UnityEditor;
using UnityEditor.AnimatedValues;
using UnityEditor.Animations;
using UnityEngine;
using VRC.Dynamics;
using VRC.SDK3.Avatars.Components;
using VRC.SDK3.Dynamics.PhysBone.Components;

namespace DreadScripts.ADOverhaul
{
    internal sealed partial class PhysBoneEditor
    {
        private readonly DreadScripts.Common.LicenseFooter footer = new DreadScripts.Common.LicenseFooter();

        // Foldout indices, in draw order. The array is sized 8 in the shipped build and all eight
        // are used.
        private const int TransformsFoldout = 0;
        private const int ForcesFoldout = 1;
        private const int LimitsFoldout = 2;
        private const int CollisionsFoldout = 3;
        private const int GrabPoseFoldout = 4;
        private const int StretchSquishFoldout = 5;
        private const int OptionsFoldout = 6;
        private const int GizmosFoldout = 7;

        /// <summary>
        /// Expansion animation for the eight sections, in the order the constants above give.
        /// </summary>
        /// <remarks>
        /// Static, like the rest of this type's state, so the sections stay open across selection
        /// changes. The entries start null and are seeded by <see cref="ADOverhaul.ResetFoldouts"/>
        /// on every enable, which is also what re-points their repaint callback at the current
        /// inspector instance.
        /// </remarks>
        private static readonly AnimBool[] foldouts = new AnimBool[8];

        /// <summary>
        /// Splitter state for the play-mode parameter readout: one column per PhysBone parameter
        /// that has a readable backing field, all equally wide to start with.
        /// </summary>
        /// <remarks>
        /// Opaque because <c>UnityEditor.SplitterState</c> is internal; see
        /// <see cref="GUILayoutUtils"/>. It has to outlive a frame, since it carries the widths the
        /// user has dragged the columns to.
        /// </remarks>
        private static object parameterReadoutSplitState;

        /// <summary>
        /// One-shot guard for <see cref="BuildParameterReadoutSplitState"/>: the column count
        /// depends only on the installed SDK, which cannot change without a domain reload.
        /// </summary>
        private static bool parameterReadoutSplitStateBuilt;

        /// <summary>
        /// Builds <see cref="parameterReadoutSplitState"/> on first use, with one equal-width column
        /// per readable PhysBone parameter.
        /// </summary>
        private static void BuildParameterReadoutSplitState()
        {
            if (parameterReadoutSplitStateBuilt)
            {
                return;
            }

            parameterReadoutSplitStateBuilt = true;

            float[] columnWidths = new float[ADOEditorUtility.physBoneParameters.Count(p => p.hasBackingField)];
            for (int i = 0; i < columnWidths.Length; i++)
            {
                columnWidths[i] = 1f / columnWidths.Length;
            }

            parameterReadoutSplitState = GUILayoutUtils.CreateSplitterState(columnWidths);
        }

        private void OnEnable()
        {
            BuildParameterReadoutSplitState();
            ADOverhaul.ResetFoldouts(foldouts, Repaint);
            ApplyGlobalGizmoSettings();
            ADOverhaul.RefreshSceneAvatars(ref ADOverhaul.selectedAvatar, ref ADOverhaul.sceneAvatars);
            ADOverhaul.RefreshAvatarTables();

            ClaimScene();
        }

        private void ClaimScene()
        {
            Transform root = ((VRCPhysBone)target).transform.root;
            selectedPhysBones = targets.Cast<VRCPhysBone>().ToArray();
            if (sceneEditor) SceneView.duringSceneGui -= sceneEditor.DrawSceneOverlay;
            sceneEditor = this;
            SceneView.duringSceneGui += DrawSceneOverlay;
            sceneColliders = root.GetComponentsInChildren<VRCPhysBoneCollider>();
            scenePhysBones = root.GetComponentsInChildren<VRCPhysBone>();
            candidateTransforms = selectedPhysBones
                .SelectMany(pb => pb.GetRootTransform().GetComponentsInChildren<Transform>())
                .ToArray();
        }

        private void OnDisable()
        {
            SceneView.duringSceneGui -= DrawSceneOverlay;
            if (sceneEditor != this) return;
            sceneEditor = null;
            ExitTool();
            UpdateToolVisibility();
        }

        public override void OnInspectorGUI()
        {
            // The inspector that owned the Scene view may have closed while this one stayed open.
            if (!sceneEditor) ClaimScene();
            HandleShortcuts();

            serializedObject.Update();
            CacheProperties();
            ADOverhaul.DrawTestModeToolbar(selectedPhysBones);

            EditorGUIUtility.labelWidth = 160f;

            ADOverhaul.DrawFoldoutBox("Transforms", foldouts[TransformsFoldout], null, DrawTransformsSection);
            ADOverhaul.DrawFoldoutBox("Forces", foldouts[ForcesFoldout], DrawIntegrationTypeToggle, DrawForcesSection);
            ADOverhaul.DrawFoldoutBox("Limits", foldouts[LimitsFoldout], null, DrawLimitsSection);

            // Every permission pair below is drawn one of two ways depending on the installed SDK.
            // The older shape is a plain bool that the section header carries as a toggle button; the
            // newer one is a tri-state enum plus a self/others filter struct, which needs a row of
            // its own inside the section. collisionFilter is the probe for both, since the three
            // filters arrived together.
            bool hasPermissionFilters = collisionFilter != null;

            Action collisionsHeader = null;
            if (!hasPermissionFilters)
            {
                collisionsHeader = () => ADOverhaul.DrawPropertyToggleButton(
                    allowCollision, "Allow Collsion", null, GUILayout.ExpandWidth(false));
            }

            ADOverhaul.DrawFoldoutBox("Collisions", foldouts[CollisionsFoldout], collisionsHeader,
                () => DrawCollisionsSection(hasPermissionFilters));

            Action grabPoseHeader = null;
            if (!hasPermissionFilters)
            {
                grabPoseHeader = () =>
                {
                    ADOverhaul.DrawPropertyToggleButton(allowGrabbing, "Allow Grabbing", null, GUILayout.ExpandWidth(false));
                    ADOverhaul.DrawPropertyToggleButton(allowPosing, "Allow Posing", null, GUILayout.ExpandWidth(false));
                };
            }

            ADOverhaul.DrawFoldoutBox("Grab & Pose", foldouts[GrabPoseFoldout], grabPoseHeader,
                () => DrawGrabPoseSection(hasPermissionFilters));

            ADOverhaul.DrawFoldoutBox("Stretch & Squish", foldouts[StretchSquishFoldout], null, DrawStretchSquishSection);
            ADOverhaul.DrawFoldoutBox("Options", foldouts[OptionsFoldout], null, DrawOptionsSection);
            ADOverhaul.DrawFoldoutBox("Gizmos", foldouts[GizmosFoldout], DrawGizmoScopeToggle, DrawGizmosSection);

            ADOverhaul.ApplyModifiedProperties(serializedObject, selectedPhysBones);
            footer.Draw();
            ADOverhaul.DrawToolHeader(extraMenuItems: menu =>
                menu.AddItem(new GUIContent("Switch Editor"), false, ToggleEditorOverride));
        }

        /// <summary>
        /// Root transform, endpoint position, multi-child handling and the ignore-transform list.
        /// </summary>
        private void DrawTransformsSection()
        {
            using (new GUILayout.HorizontalScope())
            {
                EditorGUILayout.PropertyField(rootTransform, new GUIContent("Root"));

                // Deliberately not routed through the cached property: this writes one target at a
                // time through a fresh SerializedObject, so each PhysBone in a multi-selection gets
                // its *own* transform rather than all of them getting the first one's.
                if (GUILayout.Button(new GUIContent("S", "Set to Self"), GUILayout.Width(18f), GUILayout.Height(18f)))
                {
                    foreach (UnityEngine.Object inspected in targets)
                    {
                        VRCPhysBone physBone = inspected as VRCPhysBone;
                        if (!physBone)
                        {
                            continue;
                        }

                        using var serialized = new SerializedObject(physBone);
                        serialized.FindProperty("rootTransform").objectReferenceValue = physBone.transform;
                        ADOverhaul.CommitEdits(serialized);
                    }
                }
            }

            isEditingEndpoints = ADOverhaul.DrawPropertyWithEditToggle(endpointPosition, isEditingEndpoints);
            EditorGUILayout.PropertyField(multiChildType);

            using (new GUILayout.VerticalScope("box"))
            {
                using (new GUILayout.HorizontalScope())
                {
                    GUILayout.Space(12f);
                    ignoreTransforms.isExpanded = EditorGUILayout.Foldout(
                        ignoreTransforms.isExpanded, "Ignore Transforms", toggleOnLabelClick: true);
                    GUILayout.FlexibleSpace();

                    isCopyingIgnoreTransforms = ADOverhaul.DrawIconToggle(
                        isCopyingIgnoreTransforms, ADOEditorUtility.contents.copyFromComponent);

                    EditorGUI.BeginChangeCheck();
                    isSelectingIgnoreTransforms = ADOverhaul.DrawIconToggle(
                        isSelectingIgnoreTransforms, ADOEditorUtility.contents.select);
                    if (EditorGUI.EndChangeCheck() && isSelectingIgnoreTransforms)
                        RefreshIgnoreTransformStates();
                }

                if (ignoreTransforms.isExpanded)
                {
                    EditorGUI.indentLevel++;
                    ADOEditorUtility.ObjectListField<Transform>(ignoreTransforms);
                    EditorGUI.indentLevel--;
                }
            }
        }

        /// <summary>Pull, spring, stiffness, immobile and the two gravity rows.</summary>
        private void DrawForcesSection()
        {
            // Advanced integration renames spring to momentum and adds stiffness, which is inert
            // under the simple model.
            bool advanced = integrationType.enumValueIndex == 1;

            DrawBindingRow(0);
            DrawBindingRow(1, new GUIContent(advanced ? "Momentum" : "Spring", spring.tooltip));
            if (advanced)
            {
                DrawBindingRow(2);
            }

            DrawBindingRow(3);
            DrawBindingRow(4);
            DrawBindingRow(5);

            if (immobileType != null)
            {
                EditorGUILayout.PropertyField(immobileType);
            }
        }

        /// <summary>Limit type and, below it, whichever angle and rotation controls that type uses.</summary>
        private void DrawLimitsSection()
        {
            // Read before the field is drawn, so a change made this frame does not immediately
            // reveal or hide the controls under it -- the shipped behaviour.
            int limitTypeIndex = limitType.enumValueIndex;
            EditorGUILayout.PropertyField(limitType, new GUIContent("Type"));

            if (limitTypeIndex <= 0)
            {
                return;
            }

            DrawBindingRow(7);
            if (limitTypeIndex == 3)
            {
                DrawBindingRow(8);
            }

            EditorGUILayout.PropertyField(limitRotation);

            using (new GUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField("Limit Rotation Curves");
                DrawCurveField(limitRotationXCurve, "X", drawResetButton: false);
                DrawCurveField(limitRotationYCurve, "Y", drawResetButton: false);
                DrawCurveField(limitRotationZCurve, "Z", drawResetButton: false);

                if (Common.EditorGuiUtils.Button(ADOEditorUtility.contents.clear, GUI.skin.label, GUILayout.Width(14f)))
                {
                    limitRotationXCurve.animationCurveValue =
                        limitRotationYCurve.animationCurveValue =
                            limitRotationZCurve.animationCurveValue = new AnimationCurve();
                }
            }
        }

        /// <summary>Collision radius, the collision permission and the collider list.</summary>
        private void DrawCollisionsSection(bool hasPermissionFilters)
        {
            DrawBindingRow(6);

            if (hasPermissionFilters)
            {
                ADOverhaul.DrawSelfOthersToggles(allowCollision, collisionFilter);
            }

            using (new GUILayout.VerticalScope(GUI.skin.box))
            {
                using (new GUILayout.HorizontalScope())
                {
                    GUILayout.Space(12f);
                    colliders.isExpanded = EditorGUILayout.Foldout(
                        colliders.isExpanded, "Colliders", toggleOnLabelClick: true);
                    GUILayout.FlexibleSpace();

                    isCopyingColliders = ADOverhaul.DrawIconToggle(
                        isCopyingColliders, ADOEditorUtility.contents.copyFromComponent);

                    EditorGUI.BeginChangeCheck();
                    isSelectingColliders = ADOverhaul.DrawIconToggle(
                        isSelectingColliders, ADOEditorUtility.contents.select);
                    if (EditorGUI.EndChangeCheck())
                    {
                        RefreshColliderStates();
                    }
                }

                if (colliders.isExpanded)
                {
                    EditorGUI.indentLevel++;
                    ADOEditorUtility.ObjectListField<VRCPhysBoneCollider>(colliders);
                    EditorGUI.indentLevel--;
                }
            }
        }

        /// <summary>The grab and pose permissions, grab movement and snap-to-hand.</summary>
        private void DrawGrabPoseSection(bool hasPermissionFilters)
        {
            if (hasPermissionFilters)
            {
                ADOverhaul.DrawSelfOthersToggles(allowGrabbing, grabFilter);
                ADOverhaul.DrawSelfOthersToggles(allowPosing, poseFilter);
            }

            EditorGUILayout.PropertyField(grabMovement);
            EditorGUILayout.PropertyField(snapToHand);
        }

        /// <summary>Max stretch and squish, plus the stretch-motion row on SDKs that have it.</summary>
        private void DrawStretchSquishSection()
        {
            DrawBindingRowIfPresent(13);
            DrawBindingRowIfPresent(14);

            if (version.enumValueIndex > 0)
            {
                DrawBindingRowIfPresent(12);
            }
        }

        /// <summary>
        /// Version, the animated and reset flags, the target avatar, the animator parameter name and
        /// -- in play mode -- the live parameter readout.
        /// </summary>
        private void DrawOptionsSection()
        {
            EditorGUILayout.PropertyField(version);
            EditorGUILayout.PropertyField(isAnimated);
            EditorGUILayout.PropertyField(resetWhenDisabled);
            ADOverhaul.DrawTargetAvatarSelector();

            using (new GUILayout.HorizontalScope())
            {
                if (ADOverhaul.selectedAvatar)
                {
                    DrawAvatarParameterNameField();
                }
                else
                {
                    // With no avatar to read parameter names off, the field degrades to a plain
                    // text property with no suggestions and no "add missing" button.
                    EditorGUILayout.PropertyField(parameter);
                }
            }

            DrawLiveParameterReadout();
        }

        /// <summary>
        /// The parameter-name field with a dropdown of names already on the avatar, and a button
        /// offering to add whichever of this PhysBone's parameters an animator is missing.
        /// </summary>
        /// <remarks>
        /// The suggestions are built by finding avatar parameters that end in one of the PhysBone
        /// suffixes and offering the *stem* -- everything before the last underscore -- because that
        /// stem is what the PhysBone's <c>parameter</c> field holds. Only three of the suffixes are
        /// probed, not the whole table; that is what the shipped build does.
        /// </remarks>
        private void DrawAvatarParameterNameField()
        {
            // Note the stem is cut at the *last* underscore rather than at the matched suffix, so a
            // parameter named "tail_Angle" suggests "tail" either way, but one named
            // "tail_Angle_extra" suggests "tail_Angle". Ported as the original has it.
            string[] suggestions = ADOverhaul.avatarParameterNames
                .Where(name => name.Contains("_IsGrabbed") || name.Contains("_Angle") || name.Contains("_Stretch"))
                .Select(name => name.Substring(0, name.LastIndexOf('_')))
                .Distinct()
                .ToArray();

            string value = parameter.stringValue;
            using (EditorGUI.ChangeCheckScope changeCheck = new EditorGUI.ChangeCheckScope())
            {
                value = Common.EditorGuiUtils.TextFieldDropDown(GUILayoutUtility.GetRect(GUIContent.none, EditorStyles.textField), "Parameter", value, suggestions);
                if (changeCheck.changed)
                {
                    parameter.stringValue = value;
                }
            }

            using (new EditorGUI.DisabledScope(
                ADOverhaul.selectedAvatar == null || string.IsNullOrEmpty(parameter.stringValue)))
            {
                if (!ADOEditorUtility.styles.IconButton(ADOEditorUtility.contents.create))
                {
                    return;
                }

                GenericMenu menu = new GenericMenu();

                foreach (VRCAvatarDescriptor.CustomAnimLayer layer in
                    ADOverhaul.selectedAvatar.PlayableLayers())
                {
                    AnimatorController controller = layer.animatorController as AnimatorController;
                    if (controller == null)
                    {
                        continue;
                    }

                    AnimatorControllerParameter[] existing = controller.parameters;

                    foreach (PhysBoneParameter physBoneParameter in ADOEditorUtility.physBoneParameters)
                    {
                        string parameterName = parameter.stringValue + physBoneParameter.suffix;

                        // Only the missing ones are offered; a parameter already on the controller
                        // simply does not appear in the menu.
                        if (existing.Any(p => p.name == parameterName))
                        {
                            continue;
                        }

                        menu.AddItem(new GUIContent($"{layer.type}/{parameterName}"), false, () =>
                        {
                            controller.TryAddParameter(parameterName, physBoneParameter.parameterType, 0f, out _);
                            EditorLog.ADOverhaul.Write($"Added {parameterName} to {layer.type} ({controller.name})");
                            ADOverhaul.RefreshAvatarParameterNames();
                        });
                    }
                }

                menu.ShowAsContext();
            }
        }

        /// <summary>
        /// A live column per readable PhysBone parameter, shown only while playing and only for a
        /// single PhysBone that actually drives parameters.
        /// </summary>
        private void DrawLiveParameterReadout()
        {
            VRCPhysBone physBone = target as VRCPhysBone;
            if (physBone == null
                || !Application.isPlaying
                || serializedObject.isEditingMultipleObjects
                || string.IsNullOrEmpty(physBone.parameter))
            {
                return;
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayoutUtils.BeginSplit(parameterReadoutSplitState, vertical: false);

                foreach (PhysBoneParameter physBoneParameter in
                    ADOEditorUtility.physBoneParameters.Where(p => p.hasBackingField))
                {
                    using (new EditorGUILayout.VerticalScope())
                    {
                        GUILayout.Label(physBoneParameter.suffix, EditorStyles.boldLabel, GUILayout.ExpandWidth(true));
                        GUILayoutUtils.DrawUnderline();
                        GUILayout.Label(physBoneParameter.GetValueString(physBone));
                    }

                    GUILayoutUtils.DrawVerticalSeparator();
                }

                GUILayoutUtils.EndSplit();
            }
        }

        /// <summary>
        /// The gizmo section header: the per-component "Show Gizmos" toggle and the global/local
        /// scope switch beside it.
        /// </summary>
        private void DrawGizmoScopeToggle()
        {
            ADOverhaul.DrawPropertyToggleButton(showGizmos, "Show Gizmos", () =>
            {
                // While the global setting owns gizmo visibility, toggling it on one component is
                // taken as a request to change it everywhere.
                if (ADOSettings.instance.globalGizmo)
                {
                    ADOSettings.instance.gizmosActive.value = showGizmos.boolValue;
                }
            }, GUILayout.ExpandWidth(false));

            bool global = ADOSettings.instance.globalGizmo;
            string label = global ? "Global Setting" : "Local Setting";

            using (new GUIColorScope(GUIColorScope.ColoringType.BG, global,
                EditorPalette.Valid, EditorPalette.Warning))
            {
                using (new SettingsChangeScope(ApplyGlobalGizmoSettings))
                {
                    ADOSettings.instance.globalGizmo.value =
                        GUILayout.Toggle(global, label, GUI.skin.button, GUILayout.ExpandWidth(false));
                }
            }
        }

        /// <summary>
        /// The two opacity sliders, reading and writing either the global settings or this
        /// component's own properties depending on which owns gizmos.
        /// </summary>
        /// <remarks>
        /// The global branch is deliberately not wrapped in a <see cref="SettingsChangeScope"/>: the
        /// two settings persist themselves on assignment. Only the scope switch above needs one,
        /// because it also has to re-apply the settings to every PhysBone in the scene.
        /// </remarks>
        private void DrawGizmosSection()
        {
            if (ADOSettings.instance.globalGizmo)
            {
                ADOSettings.instance.gizmoBoneOpacity.Value =
                    EditorGUILayout.Slider("Bone Opacity", ADOSettings.instance.gizmoBoneOpacity, 0f, 1f);
                ADOSettings.instance.gizmoLimitOpacity.Value =
                    EditorGUILayout.Slider("Limit Opacitiy", ADOSettings.instance.gizmoLimitOpacity, 0f, 1f);
            }
            else
            {
                EditorGUILayout.Slider(boneOpacity, 0f, 1f, "Bone Opacity");
                EditorGUILayout.Slider(limitOpacity, 0f, 1f, "Limit Opacitiy");
            }
        }

        /// <summary>
        /// The "Advanced" button in the Forces header, which switches the integration type between
        /// simple (0) and advanced (1).
        /// </summary>
        /// <remarks>
        /// A multi-selection that disagrees tints the button with the third (mixed) colour but still
        /// draws it as whichever state the property happens to report, since a two-state button has
        /// no way to show a third.
        /// </remarks>
        private void DrawIntegrationTypeToggle()
        {
            bool advanced = integrationType.enumValueIndex == 1;
            int tintIndex = integrationType.hasMultipleDifferentValues ? 2 : integrationType.enumValueIndex;

            using (EditorGUI.ChangeCheckScope changeCheck = new EditorGUI.ChangeCheckScope())
            {
                using (new GUIColorScope(GUIColorScope.ColoringType.BG, tintIndex, ADOEditorUtility.styles.toggleStateColors))
                {
                    advanced = GUILayout.Toggle(advanced, "Advanced", GUI.skin.button, GUILayout.ExpandWidth(false));
                }

                if (changeCheck.changed)
                {
                    integrationType.enumValueIndex = advanced ? 1 : 0;
                }
            }
        }

        /// <summary>
        /// One row of the layout: a value property, its curve beside it, and the button that arms
        /// the scene-view editor for that property.
        /// </summary>
        /// <param name="bindingIndex">Position in <see cref="bindings"/>.</param>
        /// <param name="label">Overrides the property's own display name and tooltip.</param>
        private static void DrawBindingRow(int bindingIndex, GUIContent label = null)
        {
            PropertyBinding binding = bindings[bindingIndex];

            using (new GUILayout.HorizontalScope())
            {
                // A null label falls back to the property's own display name and tooltip.
                EditorGUILayout.PropertyField(binding.valueProperty, label);
                DrawCurveField(binding.curveProperty, string.Empty);

                using (new GUIColorScope(GUIColorScope.ColoringType.BG,
                    activeBinding == binding,
                    EditorPalette.Valid, EditorPalette.Error))
                {
                    if (Common.EditorGuiUtils.Button(ADOEditorUtility.contents.edit,
                        ADOEditorUtility.styles.compactIconButton, GUILayout.ExpandWidth(false)))
                    {
                        SetPropertyEditTarget(bindingIndex);
                    }
                }
            }
        }

        /// <summary>
        /// <see cref="DrawBindingRow"/> for a binding whose value property may be absent on the
        /// installed SDK, drawing nothing when it is.
        /// </summary>
        private static void DrawBindingRowIfPresent(int bindingIndex)
        {
            if (bindings[bindingIndex].hasValue)
            {
                DrawBindingRow(bindingIndex);
            }
        }

        /// <summary>
        /// A compact curve field, hatched over while the curve is flat, optionally preceded by a
        /// label and followed by a reset button.
        /// </summary>
        /// <param name="label">Drawn before the field; skipped when blank.</param>
        /// <param name="drawResetButton">
        /// Whether to draw the trailing "X". The three limit-rotation curves are drawn without one
        /// and share a single reset button instead.
        /// </param>
        /// <remarks>
        /// A curve with fewer than two keys does not modulate anything, so the field is overdrawn
        /// with slashes rather than showing a flat line the user might read as meaningful. The
        /// hatching is a label over the field's own rect, so the field underneath stays clickable.
        /// </remarks>
        private static void DrawCurveField(SerializedProperty curveProperty, string label, bool drawResetButton = true)
        {
            if (!string.IsNullOrWhiteSpace(label))
            {
                GUILayout.Label(label, GUILayout.ExpandWidth(false));
            }

            EditorGUILayout.CurveField(curveProperty, Color.cyan, new Rect(0f, 0f, 1f, 1f),
                GUIContent.none, GUILayout.MaxWidth(85f));

            if (curveProperty.animationCurveValue == null || curveProperty.animationCurveValue.length < 2)
            {
                GUI.Label(GUILayoutUtility.GetLastRect(), "///////////////////////////////",
                    ADOEditorUtility.styles.noteLeft);
            }

            if (drawResetButton
                && Common.EditorGuiUtils.Button(ADOEditorUtility.contents.clear, GUI.skin.label, GUILayout.Width(14f)))
            {
                curveProperty.animationCurveValue = new AnimationCurve();
            }
        }

        /// <summary>
        /// The inspector's keyboard shortcuts: Enter or Escape leaves whichever tool is armed, and
        /// Ctrl+E / Ctrl+T arm the property editor and test mode when none is.
        /// </summary>
        /// <remarks>
        /// Ctrl+E additionally stops test mode when arming the property editor, because the two edit
        /// different objects -- the tool would otherwise be editing the original while the user
        /// watches the clone.
        /// </remarks>
        private static void HandleShortcuts()
        {
            Event current = Event.current;
            if (current.type != EventType.KeyDown)
            {
                return;
            }

            KeyCode key = current.keyCode;

            if (toolModes.activeIndex >= 0)
            {
                if (key == KeyCode.Return || key == KeyCode.KeypadEnter || key == KeyCode.Escape)
                {
                    if (HasActiveTool) ADOverhaul.RecordToolExit(key);
                    if (isSelectingIgnoreTransforms) FinishIgnoreSelection();
                    ExitTool();
                    current.Use();
                }

                return;
            }

            if (!current.control)
            {
                return;
            }

            switch (key)
            {
                case KeyCode.E:
                    if (!isEditingProperty)
                    {
                        SetPropertyEditTarget(0);
                    }
                    else
                    {
                        ExitTool();
                    }

                    if (ADOverhaul.isTesting)
                    {
                        ADOverhaul.ToggleTestMode();
                    }

                    current.Use();
                    break;

                case KeyCode.T:
                    ADOverhaul.ToggleTestMode();
                    current.Use();
                    break;
            }
        }
    }
}
