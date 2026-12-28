// Shared by both tools: Avatar choices and playable layer lookup.
// Reconstructed from: reverse-engineering/export/ADOverhaul2022/DreadScripts/ADOverhaul/ADOEditorUtility.cs
//   TryGetAnimatorController -> GetPlayableLayerController, line 3638
//
// Reconstructed from: reverse-engineering/export/ADOverhaul2022/DreadScripts/ADOverhaul/ADOverhaul.cs
//   DrawAvatarPopup -> DrawPopup, line 6264
//   DrawPlayableLayerWarning -> DrawActionLayerWarning, line 6322
//
// Reconstructed from: reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/EditorUtils.cs
//   TryGetPlayableLayerController -> GetPlayableLayerController, line 7431
//   GetPlayableLayerController -> same, line 7439
//
// Reconstructed from: reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/AvatarDescriptorHelper.cs
// AvatarDescriptorHelper.cs maps DrawAvatarPopup at line 103. Its wrapper delegates to DrawPopup here.
//   DrawActionLayerWarning -> same, line 143
//
// Line numbers are relative to the decompiled snapshot at the time of the port;
// the member names are the durable reference.
//
// DELIBERATE DEVIATION
// Both shipped lookups take the first layer of the requested type and never read isDefault.
// ADOverhaul now passes includeDefault: false, which hides default layers even if they hold a
// controller and lets a later layer of the same type match. Controller Editor passes true and
// keeps the shipped selection. Null layer arrays are treated as empty.
//
// The shipped Action test is Length > 3 and slot 3 type == slot 4 type. It throws at length 4
// and also flags equal types other than FX. The port needs five layers with both typed FX.
// Fix now records Undo. For ADOverhaul it also gains a link cursor.
//
// The shipped popup filters destroyed descriptors out of the labels but indexes the unfiltered
// array, so a pick can select the wrong avatar. The port filters both and guards the index.
//
// 2019 vs 2022
// The lookup, popup and warning logic agree (2019 ADOEditorUtility.cs line 3712, ADOverhaul.cs
// lines 6279 and 6340).
//
// NOTES
// The non-humanoid branch and return polarity remain with each tool's caller. PlayableLayers
// factors out the base and special layer Concat that both products repeat.
// ControllerDefaultsSmoke expects these differences: it checks both includeDefault values, four
// layers, and duplicate FX and non-FX types. It was not run for this audit.
//
// Audit status: VERIFIED -- all listed bodies and callers compared, including both popup paths.
// The default rule follows the caller. ADOverhaul filters both the Add menu and the lookup,
// consistent with its parameter dropdown (ADOverhaul.cs 6141). Controller Editor keeps defaults.
// ControllerDefaultsSmoke.cs 1027-1042 explicitly tests the flag even with an assigned controller.
// The stricter FX check avoids changing unrelated duplicate layers. Fix records Undo before
// assigning slot 3 and still calls SetDirty. Source review only, including the smoke assertions.

using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using Avatar = VRC.SDK3.Avatars.Components.VRCAvatarDescriptor;

namespace DreadScripts.Common
{
    internal static class AvatarSelection
    {
        internal static IEnumerable<Avatar.CustomAnimLayer> PlayableLayers(this Avatar avatar) =>
            (avatar.baseAnimationLayers ?? Array.Empty<Avatar.CustomAnimLayer>())
                .Concat(avatar.specialAnimationLayers ?? Array.Empty<Avatar.CustomAnimLayer>());

        /// <summary>Finds the controller for the first matching base or special layer, optionally skipping default layers.</summary>
        internal static AnimatorController GetPlayableLayerController(this Avatar avatar,
            Avatar.AnimLayerType type, bool includeDefault)
        {
            foreach (var layer in avatar.PlayableLayers())
            {
                if (layer.type != type || (!includeDefault && layer.isDefault)) continue;
                var controller = layer.animatorController as AnimatorController;
                return controller ? controller : null;
            }
            return null;
        }

        internal static bool HasMislabelledAction(Avatar avatar)
        {
            var layers = avatar ? avatar.baseAnimationLayers : null;
            return layers != null && layers.Length >= 5 &&
                layers[3].type == Avatar.AnimLayerType.FX && layers[4].type == Avatar.AnimLayerType.FX;
        }

        /// <summary>Shows a repair option when both Action and FX slots are marked as FX. Returns whether the warning was shown.</summary>
        internal static bool DrawActionLayerWarning(Avatar avatar)
        {
            if (!HasMislabelledAction(avatar)) return false;
            EditorGUILayout.HelpBox("Your Avatar's Action playable layer is set as FX. This is an uncommon bug.", MessageType.Error);
            if (EditorGuiUtils.Button("Fix"))
            {
                Undo.RecordObject(avatar, "Fix Action playable layer");
                avatar.baseAnimationLayers[3].type = Avatar.AnimLayerType.Action;
                EditorUtility.SetDirty(avatar);
            }
            return true;
        }

        /// <summary>Draws the avatar selector, invokes the change callback on selection and allows extra controls on the same row.</summary>
        internal static void DrawPopup(ref Avatar avatar, Avatar[] descriptors, string label, string tooltip,
            Action onChanged, Action drawExtra = null)
        {
            using var row = new GUILayout.HorizontalScope();
            var content = new GUIContent(label, tooltip);
            var choices = descriptors ?? Array.Empty<Avatar>();
            // Keep indices and labels aligned if a descriptor was destroyed since the last refresh.
            if (Array.Exists(choices, item => !item)) choices = Array.FindAll(choices, item => item);
            if (choices.Length == 0)
                EditorGUILayout.LabelField(content, new GUIContent("No Avatar Descriptors Found"));
            else
            {
                using var change = new EditorGUI.ChangeCheckScope();
                int selected = EditorGUILayout.Popup(content, avatar ? Array.IndexOf(choices, avatar) : -1,
                    Array.ConvertAll(choices, item => item.name));
                if (change.changed && selected >= 0 && selected < choices.Length)
                {
                    avatar = choices[selected];
                    EditorGUIUtility.PingObject(avatar);
                    onChanged?.Invoke();
                }
            }
            drawExtra?.Invoke();
        }
    }
}
