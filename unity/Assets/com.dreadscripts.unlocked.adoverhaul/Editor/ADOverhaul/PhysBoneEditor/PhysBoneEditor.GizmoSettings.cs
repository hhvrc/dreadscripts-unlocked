// Reconstructed from: reverse-engineering/export/ADOverhaul2022/DreadScripts/ADOverhaul/ADOverhaul.cs
//
// Ported region: one member of the PhysBoneEditor class. Line numbers move with the snapshot; the
// member name below is the durable reference.
//
//   ApplyGlobalGizmoSettings -> same, line 4131
//
// NOTES
// Added out of order, ahead of the rest of PhysBoneEditor's inspector: this is the change callback
// on four of ADOSettings' settings fields (gizmosActive, globalGizmo, gizmoBoneOpacity,
// gizmoLimitOpacity, decompiled 1484/1487/1526/1529), so ADOSettings cannot be ported without it.
//
// The decompiled member used to read InterruptSingleton here; that was the obfuscator's name, and
// renames/ADOverhaul2022.json now maps it to ApplyGlobalGizmoSettings, so
// reverse-engineering/export/ and this file agree on the identifier.
//
// WIRING. The four settings do not name this method in this package: they raise the assignable seam
// ADOSettings.onGizmoSettingsChanged, declared in Editor/ADOverhaul/ADOSettings/ADOSettings.ChangeHooks.cs,
// and that field is initialised to this method. Changing a gizmo setting therefore reaches the
// scene's PhysBones exactly as it did in the shipped build.
//
// The other call sites are in PhysBoneEditor's inspector: the SettingsChangeScopes at decompiled
// lines 2530 and 3169 and the direct call from OnEnable at line 4015. That code belongs to
// PhysBoneEditor.InspectorGUI.cs.
//
// 2019 vs 2022
// The 2019 build has the same method, declared at line 4138 of
// reverse-engineering/export/ADOverhaul2019/DreadScripts/ADOverhaul/ADOverhaul.cs. The obfuscator called it
// CancelProducer there. The two are the same method, on five independent pieces of evidence:
//
//   1. Same signature and accessibility on the same type: `internal static void`, no parameters, on
//      PhysBoneEditor.
//   2. Same four use sites, in the same order and on the same fields: it is the change callback of
//      gizmosActive, globalGizmo, gizmoBoneOpacity and gizmoLimitOpacity (2019 lines
//      1483/1486/1525/1528; 2022 lines 1484/1487/1526/1529).
//   3. Same three remaining call sites, in identical surroundings: two ADOSettings.SettingsChangeScope
//      uses wrapping the "Global Setting"/"Local Setting" toggle (2019 2534 and 3180; 2022 2530 and
//      3169), and one direct call from OnEnable, at the same position in an otherwise
//      statement-for-statement identical prologue (2019 4022; 2022 4015).
//   4. Same position in the type: immediately after the binding-label builder and immediately
//      before the "Advanced" integration-type toggle in both builds.
//   5. Same body: both return early unless globalGizmo is on, then loop over
//      Object.FindObjectsOfType<VRCPhysBone>() and write the same three fields.
//
// Earlier 2019 exports lost the loop, which was a de4dot fault and not a difference between the
// builds. The current export has it.
//
// Audit status: VERIFIED -- the body and all seven use sites were compared with both builds on
// 2026-12-28. The 2019 and 2022 bodies are the same statements.

using UnityEngine;
using VRC.SDK3.Dynamics.PhysBone.Components;

namespace DreadScripts.ADOverhaul
{
    internal sealed partial class PhysBoneEditor
    {
        /// <summary>
        /// Pushes the user's gizmo preferences onto every PhysBone in the open scenes.
        /// </summary>
        /// <remarks>
        /// <para>
        /// VRChat stores gizmo visibility and opacity per component rather than as an editor
        /// preference, so "make this a global setting" has to mean "write it to all of them". This
        /// runs whenever one of the four gizmo settings changes, via
        /// <see cref="ADOSettings.onGizmoSettingsChanged"/>.
        /// </para>
        /// <para>
        /// Doing nothing when <see cref="ADOSettings.globalGizmo"/> is off is what makes the
        /// setting mean what it says: each PhysBone keeps whatever it was last given, including
        /// values written while the setting was still on.
        /// </para>
        /// <para>
        /// FindObjectsOfType skips inactive objects, so a PhysBone on a disabled avatar is not
        /// updated until it is enabled and something changes a setting again — as shipped.
        /// </para>
        /// </remarks>
        internal static void ApplyGlobalGizmoSettings()
        {
            if (!ADOSettings.instance.globalGizmo)
            {
                return;
            }

            foreach (VRCPhysBone physBone in Object.FindObjectsOfType<VRCPhysBone>())
            {
                physBone.showGizmos = ADOSettings.instance.gizmosActive;
                physBone.boneOpacity = ADOSettings.instance.gizmoBoneOpacity;
                physBone.limitOpacity = ADOSettings.instance.gizmoLimitOpacity;
            }
        }
    }
}
