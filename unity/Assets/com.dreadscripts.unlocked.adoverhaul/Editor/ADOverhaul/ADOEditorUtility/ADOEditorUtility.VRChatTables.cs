// Reconstructed from: reverse-engineering/export/ADOverhaul2022/DreadScripts/ADOverhaul/ADOEditorUtility.cs
//   static m_VisitorSerializer -> physBoneParameters,      line 2124
// Historical port notes and mappings are archived at Git revision 306bc36.
// Audit status: UNAUDITED -- recheck against the export before verifying.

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
