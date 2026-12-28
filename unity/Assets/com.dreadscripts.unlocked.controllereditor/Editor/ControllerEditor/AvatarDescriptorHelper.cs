// Reconstructed from: reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/AvatarDescriptorHelper.cs
//
//    selectedAvatars -> unchanged, line 12
//    isHumanoid -> unchanged, line 14
//    hasActionLayerBug -> unchanged, line 16
//    sceneAvatars -> unchanged, line 18
//    onAvatarChanged -> unchanged, line 20
//    Avatar() -> Avatar, line 23
//    Avatar(VRCAvatarDescriptor) -> Avatar, line 29
//    RefreshAvatars -> unchanged, line 34
//    RefreshIssues -> unchanged, line 74
//    DrawAvatarSelector -> unchanged, line 93
//    DrawAvatarPopup -> unchanged, line 103
//    DrawWarnings -> unchanged, line 130
//    DrawActionLayerWarning -> DrawActionLayerWarning, line 143, in AvatarSelection.cs
//    DrawHumanoidWarning -> unchanged, line 168
//    IsHumanoid -> unchanged, line 182
//
// Line numbers are relative to the decompiled snapshot at the time of the port;
// the member names are the durable reference.
//
// DELIBERATE DEVIATION
// Three bodies moved into Common/AvatarSelection.cs, which ADOverhaul also uses, and changed there.
// 1. Action-layer test (export lines 79 and 155). The export flags the avatar when it has more than
//    three base layers and slots 3 and 4 have the same type, whatever that type is, and reads slot 4
//    of a four-slot array. HasMislabelledAction needs a non-null array of at least five slots and
//    both types equal to FX. Two equal non-FX types are flagged by the export and not here. The
//    ADOverhaul2022 export (ADOverhaul.cs line 6341) also tests plain equality, so the FX
//    requirement comes from neither shipped build. tests/ControllerDefaultsSmoke.cs expects it.
// 2. Popup (export lines 105-126). The export builds its labels from the live descriptors only but
//    looks the selection up, and applies the picked index, in the unfiltered sceneAvatars array, so
//    a destroyed descriptor shifts every later choice by one. DrawPopup filters the array once and
//    uses it for both, ignores an out-of-range pick, and shows "No Avatar Descriptors Found" when
//    every descriptor is destroyed, where the export draws an empty popup. Ping and both callbacks
//    keep their order.
// 3. Fix button (export lines 158-162). DrawActionLayerWarning adds Undo.RecordObject before the
//    write. Message, button label, assigned value and SetDirty are the same.
// IsHumanoid also returns false for a null baseAnimationLayers array, where export line 184 throws.
//
// NOTES
// The get/set pair at lines 23 and 29 carries [SpecialName] in the decompiled source, i.e. it is the
// accessor pair of a property ILSpy could not recombine; it is restored as a property here.
// VRChat SDK dependency: written against com.vrchat.avatars, a hard vpmDependency of the package.
// Without the SDK the file does not compile, and the shipped assembly referenced it unconditionally.
// Nothing outside this class refers to it, in the export or in the port. The export has no caller
// of any member here, IsHumanoid included, and the port has none either.
//
// Audit status: VERIFIED -- the whole 186-line export file was diffed against this file and against
// the three Common.AvatarSelection members it calls on 2026-12-27; the header previously mapped
// only the Avatar accessor pair. The five fields, Avatar, RefreshAvatars, DrawAvatarSelector and
// DrawHumanoidWarning match the export statement for statement; RefreshIssues and DrawWarnings
// match except where they call the shared action-layer test and warning. AvatarSelection.cs
// accounts for the three moved bodies. The FX requirement is a port correction covered by
// ControllerDefaultsSmoke.cs 1027-1032. No external caller was found in either tree.
// This verifies the source comparison only. The smoke assertions were read, not run.

using System;
using System.Linq;
using DreadScripts.Common;
using UnityEditor;
using UnityEngine;
using VRC.SDK3.Avatars.Components;

namespace DreadScripts.ControllerEditor
{
    /// <summary>
    /// Shared avatar selection for the editor windows: which descriptors are in the scene, which the
    /// user is working on, and the standard popup and warning boxes for both.
    /// </summary>
    /// <remarks>
    /// The state is static and array-shaped so that every window agrees on the current avatar, and so
    /// that a tool comparing two avatars can enlarge the arrays and address the slots by index. The
    /// three arrays are parallel — enlarging one without the others will throw on the next refresh.
    /// </remarks>
    internal static class AvatarDescriptorHelper
    {
        /// <summary>The avatar occupying each selection slot. Slot 0 is the one single-avatar tools use.</summary>
        internal static VRCAvatarDescriptor[] selectedAvatars = new VRCAvatarDescriptor[1];

        /// <summary>Per slot, the result of the last <see cref="RefreshIssues"/> humanoid check.</summary>
        internal static bool[] isHumanoid = new bool[1];

        /// <summary>Per slot, the result of the last <see cref="RefreshIssues"/> Action-layer check.</summary>
        internal static bool[] hasActionLayerBug = new bool[1];

        /// <summary>Every descriptor found in the scene by the last <see cref="RefreshAvatars"/>; null until then.</summary>
        internal static VRCAvatarDescriptor[] sceneAvatars;

        /// <summary>Raised with the slot index whenever a slot's avatar changes.</summary>
        internal static Action<int> onAvatarChanged;

        /// <summary>The avatar in slot 0.</summary>
        public static VRCAvatarDescriptor Avatar
        {
            get { return selectedAvatars[0]; }
            set { selectedAvatars[0] = value; }
        }

        /// <summary>
        /// Rescans the scene and fills any empty selection slot.
        /// </summary>
        /// <param name="preferred">
        /// Picks the avatar a caller would rather have — the one it was last used on, say. Slots fall
        /// back to any unselected scene avatar when this finds nothing.
        /// </param>
        /// <param name="onChanged">Runs once, before <see cref="onAvatarChanged"/>, if any slot was filled.</param>
        /// <remarks>
        /// Deactivated avatars are cleared first: hiding an avatar in the hierarchy is how users
        /// switch between them, and a hidden one should release its slot to whatever is now visible.
        /// Note that <see cref="onAvatarChanged"/> is raised for slot 0 regardless of which slot
        /// actually changed, which is how the decompiled source has it.
        /// </remarks>
        public static void RefreshAvatars(Func<VRCAvatarDescriptor, bool> preferred = null, Action onChanged = null)
        {
            for (int i = 0; i < selectedAvatars.Length; i++)
            {
                VRCAvatarDescriptor selected = selectedAvatars[i];
                if (selected != null && !selected.gameObject.activeInHierarchy)
                {
                    selectedAvatars[i] = null;
                }
            }

            bool anyAssigned = false;
            sceneAvatars = UnityEngine.Object.FindObjectsOfType<VRCAvatarDescriptor>();
            if (sceneAvatars.Length == 0)
            {
                return;
            }

            for (int i = 0; i < selectedAvatars.Length; i++)
            {
                if (selectedAvatars[i] != null)
                {
                    continue;
                }

                if (preferred != null)
                {
                    selectedAvatars[i] = sceneAvatars.FirstOrDefault(preferred);
                    anyAssigned |= (bool)selectedAvatars[i];
                }

                if (!selectedAvatars[i])
                {
                    // Skip avatars already held by another slot, so two slots never show the same one.
                    selectedAvatars[i] = sceneAvatars.FirstOrDefault(a => !selectedAvatars.Contains(a));
                    anyAssigned |= (bool)selectedAvatars[i];
                }
            }

            if (anyAssigned)
            {
                onChanged?.Invoke();
                onAvatarChanged?.Invoke(0);
            }
        }

        /// <summary>
        /// Re-tests the selected avatar for the problems this helper knows how to report, and returns
        /// whether any of the enabled checks found one.
        /// </summary>
        /// <param name="index">Selection slot to test.</param>
        /// <param name="checkHumanoid">Whether a non-humanoid descriptor counts as an issue.</param>
        /// <param name="checkActionLayer">Whether the Action-layer bug counts as an issue.</param>
        /// <remarks>
        /// Both flags cache their result into <see cref="isHumanoid"/> and
        /// <see cref="hasActionLayerBug"/> regardless of whether the caller asked about them, so the
        /// warning drawers can rely on the values without repeating the work each repaint.
        /// </remarks>
        public static bool RefreshIssues(int index = 0, bool checkHumanoid = true, bool checkActionLayer = true)
        {
            if (!selectedAvatars[index])
            {
                return false;
            }

            isHumanoid[index] = selectedAvatars[index].IsHumanoid();

            hasActionLayerBug[index] = Common.AvatarSelection.HasMislabelledAction(selectedAvatars[index]);

            if (checkActionLayer && hasActionLayerBug[index])
            {
                return true;
            }

            return checkHumanoid && !isHumanoid[index];
        }

        /// <summary>
        /// Draws the avatar popup followed by any warnings for the avatar it selects, and returns
        /// whether a blocking warning was shown — a caller should stop drawing its own UI when so.
        /// </summary>
        public static bool DrawAvatarSelector(int index = 0, bool checkHumanoid = true, bool checkActionLayer = true, string label = "Avatar", string tooltip = "The Targeted VRCAvatar", Action onChanged = null)
        {
            selectedAvatars[index] = DrawAvatarPopup(index, label, tooltip, onChanged);
            if ((bool)selectedAvatars[index])
            {
                return DrawWarnings(index, checkHumanoid, checkActionLayer);
            }

            return false;
        }

        /// <summary>
        /// Draws the scene-avatar dropdown for one slot and returns the avatar it now holds.
        /// </summary>
        /// <remarks>
        /// Selecting an avatar pings it in the hierarchy, which is the quickest confirmation that the
        /// right one was picked when several share a name.
        /// </remarks>
        public static VRCAvatarDescriptor DrawAvatarPopup(int index = 0, string label = "Avatar", string tooltip = "The Targeted VRCAvatar", Action onChanged = null)
        {
            Common.AvatarSelection.DrawPopup(ref selectedAvatars[index], sceneAvatars, label, tooltip, () =>
            {
                onChanged?.Invoke();
                onAvatarChanged?.Invoke(index);
            });
            return selectedAvatars[index];
        }

        /// <summary>
        /// Draws whichever warning applies, and returns whether one was drawn.
        /// </summary>
        /// <remarks>
        /// At most one warning is shown: the Action-layer bug takes precedence and suppresses the
        /// humanoid warning, since a mislabelled layer is the more specific and more actionable of
        /// the two.
        /// </remarks>
        private static bool DrawWarnings(int index = 0, bool checkHumanoid = true, bool checkActionLayer = true)
        {
            if (checkActionLayer && Common.AvatarSelection.DrawActionLayerWarning(selectedAvatars[index]))
            {
                return true;
            }

            return checkHumanoid && DrawHumanoidWarning(index);
        }

        private static bool DrawHumanoidWarning(int index = 0)
        {
            if (!selectedAvatars[index])
            {
                return false;
            }

            if (!isHumanoid[index])
            {
                EditorGUILayout.HelpBox("Your Avatar's descriptor is set as Non-Humanoid! Please make sure that your Avatar's rig is Humanoid.", MessageType.Error);
                return true;
            }

            return false;
        }

        /// <summary>
        /// Whether the descriptor was built for a humanoid rig.
        /// </summary>
        /// <remarks>
        /// Read off the number of base playable layers rather than the animator's avatar: the SDK
        /// gives a humanoid descriptor five base layers (Base, Additive, Gesture, Action, FX) and a
        /// generic one only three, and the descriptor is what the rest of this helper works from.
        /// </remarks>
        public static bool IsHumanoid(this VRCAvatarDescriptor avatar)
        {
            return avatar.baseAnimationLayers != null && avatar.baseAnimationLayers.Length > 3;
        }
    }
}
