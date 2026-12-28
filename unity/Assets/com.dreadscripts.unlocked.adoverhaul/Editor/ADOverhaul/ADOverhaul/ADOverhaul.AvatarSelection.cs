// Reconstructed from: reverse-engineering/export/ADOverhaul2022/DreadScripts/ADOverhaul/ADOverhaul.cs
//
//   RequireLicense -> NOT PORTED, line 5108 -- licence gate, it only reports whether a licence is active
//   BuildLayerParameterOptions -> dissolved into DrawAvatarParameterField, line 5114
//   SplitDigits -> dissolved into DrawAvatarParameterField, line 5130
//   RefreshSceneAvatars -> same, line 5143
//   DrawAvatarSelector -> same, line 5164
//   DrawAvatarPopup -> DrawPopup, line 5173, in AvatarSelection.cs
//   DrawAvatarWarnings -> same, line 5200
//   DrawPrefabWarning -> same, line 5213
//   GetMaxLossyScale -> same, line 5259
//   DrawPropertyWithEditToggle -> same, line 5264
//   DrawIconToggle -> same, line 5273
//   DrawColoredToggleButton(string, ref bool, GUILayoutOption[]) -> DrawToggleButton(string, ref bool, GUILayoutOption[]), line 5282
//   DrawColoredToggleButton(GUIContent, ref bool, GUILayoutOption[]) -> DrawToggleButton(GUIContent, ref bool, GUILayoutOption[]), line 5287
//   DrawPropertyToggleButton(SerializedProperty, string, Action, GUILayoutOption[]) -> same, line 5295
//   DrawPropertyToggleButton(SerializedProperty, GUIContent, Action, GUILayoutOption[]) -> same, line 5300
//   DrawOptionalProperty -> same, line 5316
//   DrawSelfOthersToggles -> same, line 5324
//   DrawTargetAvatarSelector -> same, line 5353
//   DrawAvatarParameterField -> same, line 5358
//   LogParameterAddResult -> the local function ReportParameterAdd, line 5406
//
// Line numbers are relative to the decompiled snapshot at the time of the port;
// the member names are the durable reference.
//
// DELIBERATE DEVIATION
// DrawAvatarParameterField is rewritten around one flat popup. The export builds "layer/kind"
// labels with integer values of the form layer type followed by kind index
// (BuildLayerParameterOptions) and splits the picked value back into two digits (SplitDigits).
// SplitDigits loops over the length of the number's text, so a value with a leading zero decodes
// as 0 and 0. In both builds that makes Base/Int and Base/Float add a Bool. The port indexes the
// layer and kind directly and adds the kind that was picked. The shipped bug is not reproduced.
// The controller comes from GetPlayableLayerController with includeDefault false, which skips
// layers flagged isDefault. The export's TryGetAnimatorController (ADOEditorUtility.cs line 3638)
// takes the first layer of the type whatever that flag says.
// The add goes through Common TryAddParameter in place of AddParameterIfMissing
// (ADOEditorUtility.cs line 1930). EditorGUI.IntPopup inside a change check is now
// EditorGUI.Popup with a test for a non-negative result.
// DrawAvatarSelector calls Common AvatarSelection.DrawPopup. It drops destroyed descriptors
// before building the names and bounds-checks the result, where DrawAvatarPopup indexes the
// unfiltered array with an index taken from the filtered names.
// DrawPlayableLayerWarning guards a null layer array and hands the Action layer test to
// AvatarSelection.DrawActionLayerWarning. That helper needs five layers with both slots 3 and 4
// typed FX, records Undo and draws the Fix button through EditorGuiUtils. The export compares
// slot 3 with slot 4 for equality behind a Length > 3 guard, so exactly four layers throw, and it
// writes the fix without Undo.
// Messages go through EditorLog.ADOverhaul in place of ADOverhaul.Log. Colours come from Common
// EditorPalette, and ShowMixedValueScope is Common MixedValueScope.
// DrawTargetAvatarSelector, DrawAvatarParameterField, DrawPropertyWithEditToggle, DrawIconToggle,
// both DrawPropertyToggleButton overloads and DrawSelfOthersToggles are internal instead of
// private, for the inspectors lifted out to top-level types.
//
// SHIPPED BUG
// DrawSelfOthersToggles sets EditorGUIUtility.labelWidth to 160 after drawing instead of
// restoring the previous width (line 6444). Kept.
// RefreshSceneAvatars invokes its callback whenever no avatar was set on entry, including when
// the scene has no descriptor to pick (line 6263). Kept.
//
// 2019 vs 2022
// No behavioural difference. Sixteen of the twenty members are token-identical under different
// obfuscated names (2019 lines 6236-6515 and 8255). BuildLayerParameterOptions,
// RefreshSceneAvatars, DrawAvatarSelector, DrawAvatarPopup, DrawPrefabWarning and
// DrawPlayableLayerWarning differ only in which branch the decompiler printed first.
//
// NOTES
// DrawPlayableLayerWarning (line 6332) is claimed by AvatarSelection.cs for its Action layer half. The
// humanoid half and the entry point are here:
//   DrawPlayableLayerWarning -> same
// ParameterKinds is new. It replaces the inline Bool, Int, Float label array at line 6480.
// Historical port notes and mappings are archived at Git revision 306bc36.
//
// Audit status: VERIFIED -- every member was diffed statement by statement against export lines
// 6209-6510 and 8252 in the 2022 build and matched structurally against the 2019 build.
// RefreshSceneAvatars, DrawAvatarWarnings, DrawPrefabWarning, GetMaxLossyScale,
// DrawPropertyWithEditToggle, DrawIconToggle, both DrawToggleButton and both
// DrawPropertyToggleButton overloads, DrawOptionalProperty, DrawSelfOthersToggles and
// DrawTargetAvatarSelector agree with the export apart from the renamed helpers.
// AvatarSelection.cs covers the popup, Action warning and default-layer rule. TryAddParameter
// and AddNewParameter together match ADOEditorUtility.cs 1930, including name-only duplicate
// detection and all three typed defaults. The flat menu decodes the layer by quotient and the
// kind by remainder, preserving Base/Int and Base/Float. ToggleButton follows 2782 through
// GUILayout.Toggle and cursor registration. Both tint arrays use error, valid, warning in
// that order. See EditorPalette.cs, GUIColorScope.cs and MixedValueScope.cs for the colour
// and scope comparisons. These checks cover source only.

using System;
using System.Collections.Generic;
using System.Linq;
using DreadScripts.Common;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using VRC.SDK3.Avatars.Components;

namespace DreadScripts.ADOverhaul
{
    internal sealed partial class ADOverhaul
    {
        #region Avatar selection

        /// <summary>
        /// Rescans the open scenes for avatar descriptors and, if <paramref name="avatar"/> is not
        /// set, picks one.
        /// </summary>
        /// <param name="avatar">The current selection, assigned only when it is null.</param>
        /// <param name="sceneDescriptors">Receives every descriptor found, always.</param>
        /// <param name="onChanged">Runs after a pick was attempted, to rebuild the derived tables.</param>
        /// <param name="preferred">
        /// Picks out the avatar the caller would rather have. The first scene descriptor is used
        /// when it matches nothing.
        /// </param>
        /// <remarks>
        /// <paramref name="sceneDescriptors"/> is refreshed before the early exit, so a caller that
        /// already has an avatar still gets an up-to-date list for its popup. Conversely
        /// <paramref name="onChanged"/> fires whenever the avatar was null on entry -- including when
        /// the scene holds no descriptors at all and nothing was assigned -- and never fires when it
        /// was already set. That is deliberate on the second count: the derived tables only need
        /// rebuilding when the avatar might have changed.
        /// </remarks>
        internal static void RefreshSceneAvatars(ref VRCAvatarDescriptor avatar, ref VRCAvatarDescriptor[] sceneDescriptors, Action onChanged = null, Func<VRCAvatarDescriptor, bool> preferred = null)
        {
            sceneDescriptors = UnityEngine.Object.FindObjectsOfType<VRCAvatarDescriptor>();
            if (avatar)
            {
                return;
            }

            if (sceneDescriptors.Length != 0)
            {
                if (preferred == null)
                {
                    avatar = sceneDescriptors[0];
                }
                else
                {
                    avatar = sceneDescriptors.FirstOrDefault(preferred) ?? sceneDescriptors[0];
                }
            }

            onChanged?.Invoke();
        }

        /// <summary>
        /// Draws the avatar popup followed by any warning that applies to the avatar it selects, and
        /// reports whether that avatar is usable.
        /// </summary>
        /// <param name="warnNonHumanoid">
        /// Whether a non-humanoid descriptor counts as a problem. When false the warning is not drawn
        /// and the descriptor is accepted.
        /// </param>
        /// <param name="checkPrefab">Whether being part of a prefab counts as a problem.</param>
        /// <param name="checkPlayableLayers">Whether to run the playable-layer checks at all.</param>
        /// <param name="drawExtra">Drawn inside the popup's row, to the right of it.</param>
        /// <returns>
        /// True when an avatar is selected and passed every enabled check. Note that this is the
        /// opposite polarity from ControllerEditor's <c>AvatarDescriptorHelper.DrawAvatarSelector</c>,
        /// which returns whether a warning was shown.
        /// </returns>
        internal static bool DrawAvatarSelector(ref VRCAvatarDescriptor avatar, VRCAvatarDescriptor[] sceneDescriptors, Action onChanged = null, bool warnNonHumanoid = true, bool checkPrefab = true, bool checkPlayableLayers = true, string label = "Avatar", string tooltip = "The Targeted VRCAvatar", Action drawExtra = null)
        {
            AvatarSelection.DrawPopup(ref avatar, sceneDescriptors, label, tooltip, onChanged, drawExtra);
            return avatar && DrawAvatarWarnings(avatar, warnNonHumanoid, checkPrefab, checkPlayableLayers);
        }

        /// <summary>
        /// Draws whichever warning applies to <paramref name="avatar"/> and reports whether it came
        /// through clean.
        /// </summary>
        /// <remarks>
        /// At most one warning is drawn: a prefab has to be unpacked before anything else can be
        /// judged, so that check short-circuits the playable-layer ones.
        /// </remarks>
        private static bool DrawAvatarWarnings(VRCAvatarDescriptor avatar, bool warnNonHumanoid = true, bool checkPrefab = true, bool checkPlayableLayers = true)
        {
            if (checkPrefab && DrawPrefabWarning(avatar))
            {
                return false;
            }

            if (checkPlayableLayers)
            {
                return !DrawPlayableLayerWarning(avatar, warnNonHumanoid);
            }

            return true;
        }

        /// <summary>
        /// Reports that the avatar is a prefab instance and offers to unpack it, returning whether
        /// it is one.
        /// </summary>
        /// <remarks>
        /// The tool edits components on the avatar directly; on a prefab instance those edits become
        /// overrides that the next prefab apply or revert can undo without warning, so unpacking is
        /// required rather than merely advised.
        /// </remarks>
        private static bool DrawPrefabWarning(VRCAvatarDescriptor avatar)
        {
            if (!avatar)
            {
                return false;
            }

            bool isPrefab = PrefabUtility.IsPartOfAnyPrefab(avatar.gameObject);
            if (isPrefab)
            {
                EditorGUILayout.HelpBox("Target Avatar is a part of a prefab. Prefab unpacking is required.", MessageType.Error);
                if (GUILayout.Button("Unpack"))
                {
                    PrefabUtility.UnpackPrefabInstance(avatar.gameObject, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                }
            }

            return isPrefab;
        }

        /// <summary>
        /// Reports whichever playable-layer problem the descriptor has -- a non-humanoid rig, or the
        /// Action layer mistyped as FX -- and returns whether one was found.
        /// </summary>
        /// <param name="warnNonHumanoid">
        /// Whether a non-humanoid descriptor counts. It gates both the warning box and the return
        /// value, so passing false makes a non-humanoid avatar report as problem-free; that is what
        /// the tools which only care about the Action-layer bug pass.
        /// </param>
        /// <remarks>
        /// Humanoid-ness is read off the base playable layer count: the SDK gives a humanoid
        /// descriptor five (Base, Additive, Gesture, Action, FX) and a generic one three.
        /// </remarks>
        private static bool DrawPlayableLayerWarning(VRCAvatarDescriptor avatar, bool warnNonHumanoid = true)
        {
            if (!avatar)
            {
                return false;
            }

            VRCAvatarDescriptor.CustomAnimLayer[] baseAnimationLayers = avatar.baseAnimationLayers;
            if (baseAnimationLayers == null || baseAnimationLayers.Length <= 3)
            {
                if (warnNonHumanoid)
                {
                    EditorGUILayout.HelpBox("Your Avatar's descriptor is set as Non-Humanoid! Please make sure that your Avatar's rig is Humanoid.", MessageType.Error);
                }

                return warnNonHumanoid;
            }

            return AvatarSelection.DrawActionLayerWarning(avatar);
        }

        /// <summary>
        /// The "Target Avatar" row the inspectors draw: the shared selection, refreshing the derived
        /// parameter, tag and playable-layer tables whenever it changes.
        /// </summary>
        /// <remarks>
        /// Neither the humanoid nor the prefab check is enabled. The inspectors use the avatar only
        /// to populate dropdowns, so an avatar that would block a full tool is still perfectly
        /// serviceable here; only the Action-layer bug, which would send a parameter to the wrong
        /// controller, is worth reporting.
        /// </remarks>
        internal static void DrawTargetAvatarSelector()
        {
            DrawAvatarSelector(ref selectedAvatar, sceneAvatars, RefreshAvatarTables, warnNonHumanoid: false, checkPrefab: false, checkPlayableLayers: true, "Target Avatar");
        }

        private static readonly AnimatorControllerParameterType[] ParameterKinds =
        {
            AnimatorControllerParameterType.Bool, AnimatorControllerParameterType.Int, AnimatorControllerParameterType.Float
        };

        /// <summary>Draws the parameter name field and lets the user pick a parameter from the selected avatar.</summary>
        internal static void DrawAvatarParameterField(SerializedProperty parameterName)
        {
            // Restored from a compiler-lifted local function; the decompiler emitted it as a static
            // method taking two capture structs by ref, which are artifacts and are not ported.
            void ReportParameterAdd(bool added, AnimatorController controller)
            {
                EditorLog.ADOverhaul.Write(added
                    ? parameterName.stringValue + " added to " + controller.name
                    : parameterName.stringValue + " already exists in " + controller.name);
            }

            using (new GUILayout.HorizontalScope())
            {
                EditorGUILayout.PropertyField(parameterName);

                using (EditorGUI.ChangeCheckScope changeCheck = new EditorGUI.ChangeCheckScope())
                {
                    int selectedIndex = EditorGUILayout.Popup(-1, avatarParameterNames, "textfielddropdown", GUILayout.Width(18f));
                    if (changeCheck.changed)
                    {
                        parameterName.stringValue = avatarParameterNames[selectedIndex];
                    }
                }

                if (parameterName.hasMultipleDifferentValues || string.IsNullOrEmpty(parameterName.stringValue))
                {
                    return;
                }

                Rect addRect = EditorGUILayout.GetControlRect(GUILayout.Width(50f));
                var options = avatarPlayableLayerNames.SelectMany(layer =>
                    ParameterKinds.Select(kind => layer + "/" + kind)).ToArray();
                int selection = EditorGUI.Popup(addRect, -1, options);
                if (selection >= 0)
                {
                    var layer = (VRCAvatarDescriptor.AnimLayerType)avatarPlayableLayerTypes[selection / ParameterKinds.Length];
                    var kind = ParameterKinds[selection % ParameterKinds.Length];
                    var controller = selectedAvatar.GetPlayableLayerController(layer, includeDefault: false);
                    if (controller)
                        ReportParameterAdd(controller.TryAddParameter(parameterName.stringValue, kind, 0f, out _), controller);
                    else
                    {
                        EditorLog.ADOverhaul.Write("Couldn't fetch selected playable layer!", UnityEngine.LogType.Error);
                    }
                }

                addRect.x += 3f;
                GUI.Label(addRect, "Add");
            }
        }

        #endregion

        #region GUI field helpers

        /// <summary>
        /// The largest of a transform's three world-space scale components.
        /// </summary>
        /// <remarks>
        /// The shape handles are drawn as spheres and capsules, which have one radius rather than
        /// three. Under a non-uniform parent scale the largest axis is the one that has to be
        /// matched, otherwise the drawn shape would sit inside the volume it represents.
        /// </remarks>
        private static float GetMaxLossyScale(Transform transform)
        {
            return Mathf.Max(transform.lossyScale.x, transform.lossyScale.y, transform.lossyScale.z);
        }

        /// <summary>
        /// A property field with the small "edit through the scene view" toggle beside it, and
        /// returns the toggle's new state.
        /// </summary>
        internal static bool DrawPropertyWithEditToggle(SerializedProperty property, bool editing)
        {
            using (new GUILayout.HorizontalScope())
            {
                EditorGUILayout.PropertyField(property);
                return DrawIconToggle(editing, ADOEditorUtility.contents.edit);
            }
        }

        /// <summary>
        /// A square 18px icon toggle, tinted green while on and red while off, for the scene-view
        /// editing switches that sit at the end of a field row.
        /// </summary>
        internal static bool DrawIconToggle(bool value, GUIContent content)
        {
            using (new GUIColorScope(GUIColorScope.ColoringType.BG, value, EditorPalette.Valid, EditorPalette.Error))
            {
                value = Common.EditorGuiUtils.ToggleButton(value, content, ADOEditorUtility.styles.compactIconButton, GUILayout.Width(18f), GUILayout.Height(18f));
                return value;
            }
        }

        /// <summary>
        /// A labelled toggle drawn as a button, tinted green while on and red while off, writing
        /// straight back through <paramref name="value"/>.
        /// </summary>
        private static void DrawToggleButton(string label, ref bool value, params GUILayoutOption[] options)
        {
            DrawToggleButton(new GUIContent(label), ref value, options);
        }

        /// <inheritdoc cref="DrawToggleButton(string, ref bool, GUILayoutOption[])"/>
        private static void DrawToggleButton(GUIContent content, ref bool value, params GUILayoutOption[] options)
        {
            using (new GUIColorScope(GUIColorScope.ColoringType.BG, value, EditorPalette.Valid, EditorPalette.Error))
            {
                value = Common.EditorGuiUtils.ToggleButton(value, content, GUI.skin.button, options);
            }
        }

        /// <summary>
        /// <see cref="DrawToggleButton(GUIContent, ref bool, GUILayoutOption[])"/> over a boolean
        /// serialized property, with a third tint for a multi-selection that disagrees.
        /// </summary>
        /// <param name="onChanged">Runs after the property is written, only when it changed.</param>
        internal static void DrawPropertyToggleButton(SerializedProperty property, string label, Action onChanged = null, params GUILayoutOption[] options)
        {
            DrawPropertyToggleButton(property, new GUIContent(label), onChanged, options);
        }

        /// <inheritdoc cref="DrawPropertyToggleButton(SerializedProperty, string, Action, GUILayoutOption[])"/>
        /// <remarks>
        /// The tint index and the drawn value are read from the property separately: the index
        /// distinguishes the mixed case, which the button itself cannot show, so the button falls
        /// back to drawing the property's own (arbitrary) value in the mixed colour.
        /// </remarks>
        internal static void DrawPropertyToggleButton(SerializedProperty property, GUIContent content, Action onChanged = null, params GUILayoutOption[] options)
        {
            int tintIndex = property.hasMultipleDifferentValues ? 2 : (property.boolValue ? 1 : 0);

            using (EditorGUI.ChangeCheckScope changeCheck = new EditorGUI.ChangeCheckScope())
            {
                bool value;
                using (new GUIColorScope(GUIColorScope.ColoringType.BG, tintIndex, ADOEditorUtility.styles.toggleStateColors))
                {
                    value = Common.EditorGuiUtils.ToggleButton(property.boolValue, content, GUI.skin.button, options);
                }

                if (changeCheck.changed)
                {
                    property.boolValue = value;
                    onChanged?.Invoke();
                }
            }
        }

        /// <summary>
        /// Draws <paramref name="property"/> if it exists, so a caller can pass the result of a
        /// <c>FindPropertyRelative</c> that may miss on an older SDK without guarding it.
        /// </summary>
        private static void DrawOptionalProperty(SerializedProperty property)
        {
            if (property != null)
            {
                EditorGUILayout.PropertyField(property);
            }
        }

        /// <summary>
        /// Draws one of VRChat's allow-self/allow-others permission pairs as two plain checkboxes,
        /// collapsing the underlying tri-state enum and its filter struct into the two answers a user
        /// actually gives.
        /// </summary>
        /// <param name="permission">
        /// The tri-state enum property: 0 = nobody, 1 = everybody, 2 = defer to
        /// <paramref name="filter"/>.
        /// </param>
        /// <param name="filter">The struct property holding <c>allowSelf</c> and <c>allowOthers</c>.</param>
        /// <remarks>
        /// Editing either checkbox forces the enum to 2 and writes both flags, because "self only" and
        /// "others only" are not expressible any other way. The mixed-value marker is shown when the
        /// enum itself disagrees across the selection, and additionally when the enum agrees on 2 but
        /// the flag behind it does not -- a flag under a 0 or 1 enum is not being read, so a
        /// disagreement there is invisible to the user and is not reported.
        /// <para>
        /// Shipped quirk preserved: <see cref="EditorGUIUtility.labelWidth"/> is narrowed to 50 for
        /// the two checkboxes and then set to a hard-coded 160 rather than restored to whatever it
        /// was. 160 is the width the tool's inspectors use, so this reads correctly there and would
        /// silently widen the labels of anything else drawing afterwards.
        /// </para>
        /// </remarks>
        internal static void DrawSelfOthersToggles(SerializedProperty permission, SerializedProperty filter)
        {
            using (new GUILayout.HorizontalScope())
            {
                EditorGUILayout.PrefixLabel(new GUIContent(permission.displayName, permission.tooltip));

                SerializedProperty allowSelf = filter.FindPropertyRelative("allowSelf");
                SerializedProperty allowOthers = filter.FindPropertyRelative("allowOthers");

                bool self = permission.enumValueIndex == 1 || (permission.enumValueIndex != 0 && allowSelf.boolValue);
                bool others = permission.enumValueIndex == 1 || (permission.enumValueIndex != 0 && allowOthers.boolValue);

                EditorGUI.BeginChangeCheck();
                EditorGUIUtility.labelWidth = 50f;

                using (new MixedValueScope(permission.hasMultipleDifferentValues || (permission.enumValueIndex == 2 && allowSelf.hasMultipleDifferentValues)))
                {
                    self = EditorGUILayout.Toggle("Self", self);
                }

                using (new MixedValueScope(permission.hasMultipleDifferentValues || (permission.enumValueIndex == 2 && allowOthers.hasMultipleDifferentValues)))
                {
                    others = EditorGUILayout.Toggle("Others", others);
                }

                EditorGUIUtility.labelWidth = 160f;

                if (EditorGUI.EndChangeCheck())
                {
                    permission.enumValueIndex = 2;
                    allowSelf.boolValue = self;
                    allowOthers.boolValue = others;
                }
            }
        }

        #endregion
    }
}
