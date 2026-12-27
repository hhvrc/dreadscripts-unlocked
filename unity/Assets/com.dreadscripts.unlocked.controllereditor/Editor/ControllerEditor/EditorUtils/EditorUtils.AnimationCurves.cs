// Reconstructed from: reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/EditorUtils.cs
// Historical port notes and mappings are archived at Git revision 306bc36.
// Audit status: UNAUDITED -- recheck against the export before verifying.

using System.Linq;
using UnityEditor;
using UnityEngine;

namespace DreadScripts.ControllerEditor
{
    internal static partial class EditorUtils
    {
        /// <summary>
        /// A curve through the given (time, value) pairs, with every tangent set to
        /// <paramref name="tangentMode"/>.
        /// </summary>
        internal static AnimationCurve CreateCurve(
            AnimationUtility.TangentMode tangentMode = AnimationUtility.TangentMode.Free,
            params (float time, float value)[] timeValuePairs)
        {
            AnimationCurve curve = new AnimationCurve();
            for (int i = 0; i < timeValuePairs.Length; i++)
            {
                (float time, float value) = timeValuePairs[i];
                curve.AddKey(time, value);

                // The right tangent of the previous key and the left tangent of this one meet in
                // the same segment, so both have to be set as each key is added.
                if (i > 0)
                {
                    AnimationUtility.SetKeyRightTangentMode(curve, i - 1, tangentMode);
                }

                AnimationUtility.SetKeyLeftTangentMode(curve, i, tangentMode);
            }

            return curve;
        }

        /// <summary>
        /// The clip's length, or -- for a clip with no curves at all, whose reported length is
        /// zero -- one frame at its frame rate.
        /// </summary>
        /// <remarks>
        /// An empty clip is still meant to occupy a state for one frame, and a zero length would
        /// make every duration computed from it collapse. A clip with a frame rate of zero falls
        /// back to 60fps.
        /// </remarks>
        internal static float GetEffectiveLength(this AnimationClip clip)
        {
            if (AnimationUtility.GetCurveBindings(clip).Any()
                || AnimationUtility.GetObjectReferenceCurveBindings(clip).Any())
            {
                return clip.length;
            }

            return clip.frameRate > 0f ? 1f / clip.frameRate : 1f / 60f;
        }
    }
}
