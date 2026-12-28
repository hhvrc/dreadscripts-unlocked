// Reconstructed from: reverse-engineering/export/ADOverhaul2022/DreadScripts/ADOverhaul/ADOverhaul.cs
//
//   editorOverrideEnabled -> Inspector, line 2333
//   physBoneType -> Inspector, line 2481
//   sdkPhysBoneEditorType -> Inspector, line 2483
//   ToggleEditorOverride -> same, line 3615
//   InstallEditorOverride -> InspectorOverride.SetEnabled, line 3620, in ADOverhaul.InspectorInstall.cs
//
// Line numbers are relative to the decompiled snapshot at the time of the port;
// the member names are the durable reference.
//
// DELIBERATE DEVIATION
// The export keeps a flag and two lazily resolved types per editor and looks both types up by name
// through ADOEditorUtility.FindType. The port holds them in one InspectorOverride built from typeof,
// which resolves only the SDK editor by name ("VRCPhysBoneEditor", the same string) and throws
// TypeLoadException where the export would pass null on.
// The export flag starts true, the port's Enabled starts false. They agree once the installer has
// run, which both builds do before the menu is reachable in practice: the export from its delayed
// installer (line 6196), the port from InstallInspectorOverrides on script reload.
//
// 2019 vs 2022
// Identical under identifier masking: 2019 lines 3886 and 3891, fields at 2659, 2807 and 2809.
//
// NOTES
// The MenuItem path "CONTEXT/VRCPhysBone/[ADO] Toggle Editor", validate flag false and priority 899
// match line 3878. ToggleEditorOverride passes the current state to be inverted in both.
// OverrideCustomEditor in ADOEditorUtility.EditorInternals.cs was read against ADOEditorUtility.cs
// line 3348: same cache field, same first-entry write, same inspector refresh.
//
// Audit status: VERIFIED -- both declarations diffed against lines 2655, 2803, 2805 and 3878-3896 of
// the 2022 build and the matching 2019 lines; the only differences are the two listed above.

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
