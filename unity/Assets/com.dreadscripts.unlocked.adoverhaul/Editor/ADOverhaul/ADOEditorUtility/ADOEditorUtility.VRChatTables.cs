// Reconstructed from: reverse-engineering/export/ADOverhaul2022/DreadScripts/ADOverhaul/ADOEditorUtility.cs
//   reverse-engineering/export/ADOverhaul2019/DreadScripts/ADOverhaul/ADOEditorUtility.cs
//
//   physBoneParameters  -> physBoneParameters, line 1620
//
// Line numbers are relative to the decompiled snapshot at the time of the port; the member names
// are the durable reference.
//
// 2019 vs 2022
// The five entries are identical and in the same order (2019 line 1848).
//
// NOTES
// The reserved parameter and collision tag tables moved to Common.AvatarVocabulary and are not covered.
// The element type is now the top-level PhysBoneParameter. Its constructor matches both nested copies.
//
// Audit status: VERIFIED -- every suffix, parameter type, backing field name and the entry order diffed
// against both builds. All five backing fields exist in the reference VRC.Dynamics.dll.

using UnityEngine;

namespace DreadScripts.ADOverhaul
{
    internal static partial class ADOEditorUtility
    {
        /// <summary>
        /// Every animator parameter a PhysBone can drive, paired with the runtime field that reports
        /// its current value.
        /// </summary>
        /// <remarks>
        /// Not readonly, matching the shipped build. Nothing reassigns it, but the field was left
        /// writable and callers are in the same assembly, so the accessibility is kept as it was.
        /// </remarks>
        internal static PhysBoneParameter[] physBoneParameters =
        {
            new PhysBoneParameter("_IsGrabbed", AnimatorControllerParameterType.Bool, "param_IsGrabbedValue"),
            new PhysBoneParameter("_IsPosed", AnimatorControllerParameterType.Bool, "param_IsPosedValue"),
            new PhysBoneParameter("_Stretch", AnimatorControllerParameterType.Float, "param_StretchValue"),
            new PhysBoneParameter("_Squish", AnimatorControllerParameterType.Float, "param_SquishValue"),
            new PhysBoneParameter("_Angle", AnimatorControllerParameterType.Float, "param_AngleValue")
        };
    }
}
