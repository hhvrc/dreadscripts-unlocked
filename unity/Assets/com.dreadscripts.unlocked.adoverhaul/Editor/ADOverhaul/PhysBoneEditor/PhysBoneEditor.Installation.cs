// Reconstructed from: reverse-engineering/export/ADOverhaul2022/DreadScripts/ADOverhaul/ADOverhaul.cs
// Historical port notes and mappings are archived at Git revision 306bc36.
// Audit status: UNAUDITED -- recheck against the export before verifying.
using UnityEditor;
using VRC.SDK3.Dynamics.PhysBone.Components;

namespace DreadScripts.ADOverhaul
{
    internal sealed partial class PhysBoneEditor
    {
        internal static readonly InspectorOverride Inspector = new InspectorOverride(typeof(VRCPhysBone), typeof(PhysBoneEditor));

        /// <summary>Switches between the built-in PhysBone inspector and the replacement inspector.</summary>
        [MenuItem("CONTEXT/VRCPhysBone/[ADO] Toggle Editor", false, 899)]
        private static void ToggleEditorOverride()
        {
            Inspector.SetEnabled(!Inspector.Enabled);
        }
    }
}
