// Shared by both tools: Avatar choices and playable layer lookup. Each inspector controls its default-layer policy.
// Audit status: UNAUDITED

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
