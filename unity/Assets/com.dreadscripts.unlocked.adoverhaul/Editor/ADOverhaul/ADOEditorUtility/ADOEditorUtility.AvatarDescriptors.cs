// Reconstructed from: reverse-engineering/export/ADOverhaul2022/DreadScripts/ADOverhaul/ADOEditorUtility.cs
// Historical port notes and mappings are archived at Git revision 306bc36.
// Audit status: UNAUDITED -- recheck against the export before verifying.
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
