// Reconstructed from: reverse-engineering/export/ADOverhaul2022/DreadScripts/ADOverhaul/ADOEditorUtility.cs
//   reverse-engineering/export/ADOverhaul2019/DreadScripts/ADOverhaul/ADOEditorUtility.cs
//
//   GetPopulatedPlayableLayers -> same, line 3467
//   TryGetAnimatorController -> GetPlayableLayerController, line 3494, in AvatarSelection.cs
//
// Line numbers are relative to the decompiled snapshot at the time of the port; the member names
// are the durable reference.
//
// DELIBERATE DEVIATION
// The shipped lookup takes the first layer of the requested type, casts its controller and never
// reads isDefault. The Common lookup is called with includeDefault: false, so a layer marked default
// is skipped even when it still holds a controller, and a later layer of the same type can win.
// This matches the filter the shipped RefreshAvatarParameterNames already applies to the parameter
// dropdown beside this menu (ADOverhaul.cs line 6141, 2019 line 6145).
// The Common lookup treats null layer arrays as empty, where the shipped Concat would throw.
//
// 2019 vs 2022
// Both bodies agree (2019 lines 3685 and 3712).
//
// NOTES
// RefreshAvatarTables is the only caller in both trees. The arrays feed the Add menu in
// DrawAvatarParameterField, which looks the controller up again with the same includeDefault: false,
// so a listed layer cannot be rejected by a different default rule when it is picked.
// The avatar SDK 3.10.7 inspector clears the controller when it resets a slot to default and clears
// isDefault when a controller is assigned. A default slot that still holds a controller therefore has
// to come from a script or other data edit. Only those avatars, and ones with repeated layer types,
// can list different layers here than in the shipped tool.
// ControllerDefaultsSmoke has a check that expects default slots to be skipped. It was not run for
// this audit.
//
// Audit status: VERIFIED -- both builds diffed in full. The name table, index mapping, null descriptor
// path and output arrays match. The default-layer filter is the one behavioural change. Its callers
// and its effect on the Add menu were traced in source, not checked in the editor.

using DreadScripts.Common;
using System;
using System.Collections.Generic;
using UnityEditor.Animations;
using VRC.SDK3.Avatars.Components;

namespace DreadScripts.ADOverhaul
{
    internal static partial class ADOEditorUtility
    {
        /// <summary>
        /// Builds the parallel name/value arrays for a playable-layer popup, listing only the layers
        /// <paramref name="descriptor"/> actually has a controller on.
        /// </summary>
        /// <param name="names">Receives the display names, in fixed layer order.</param>
        /// <param name="values">
        /// Receives the matching <see cref="VRCAvatarDescriptor.AnimLayerType"/> values, as ints
        /// because that is what <c>EditorGUI.IntPopup</c> takes.
        /// </param>
        /// <remarks>
        /// The eight names are hard-coded in layer order and the enum value is derived from the
        /// index, skipping 1: the SDK's AnimLayerType numbers Base as 0 and then leaves 1 unused, so
        /// index 0 maps to 0 and every later index maps to index + 1. That coupling to the SDK's
        /// numbering is why the table cannot simply be Enum.GetNames.
        /// </remarks>
        internal static void GetPopulatedPlayableLayers(VRCAvatarDescriptor descriptor, ref string[] names, ref int[] values)
        {
            string[] allNames = { "Base", "Additive", "Gesture", "Action", "FX", "Sitting", "TPose", "IKPose" };

            if (!(bool)(UnityEngine.Object)descriptor)
            {
                names = Array.Empty<string>();
                values = Array.Empty<int>();
                return;
            }

            List<(string name, int value)> populated = new List<(string, int)>();
            for (int i = 0; i < allNames.Length; i++)
            {
                int layerValue = (i != 0) ? (i + 1) : i;
                if (descriptor.GetPlayableLayerController((VRCAvatarDescriptor.AnimLayerType)layerValue, includeDefault: false))
                {
                    populated.Add((allNames[i], layerValue));
                }
            }

            names = new string[populated.Count];
            values = new int[populated.Count];
            for (int i = 0; i < populated.Count; i++)
            {
                names[i] = populated[i].name;
                values[i] = populated[i].value;
            }
        }
    }
}
