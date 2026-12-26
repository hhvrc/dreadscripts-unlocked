// Shared by both tools: ADOverhaul and ControllerEditor shipped their own copy of these helpers.
// Reconstructed from both, which are identical apart from obfuscated names:
//   reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/EditorUtils.cs
//     SortQueue     -> GetSceneViewRect,        line 6471
//     RegisterQueue -> SubtractSceneViewChrome, line 6476
//   reverse-engineering/export/ADOverhaul2022/DreadScripts/ADOverhaul/ADOEditorUtility.cs
//     AddStatus     -> GetSceneViewRect,        line 3634
//     ValidateStatus-> SubtractSceneViewChrome, line 3639
// The ADOverhaul2019 build declares the same pair at lines 3650 and 3655
// (ExcludeManager / AddManager) with identical bodies; no divergence between the three snapshots.
// Line numbers are relative to the decompiled snapshot at the time of the port; the member names
// are the durable reference.
//
// DEOBF-BUG(resolved): ControllerEditor's copy of the y-offset comes out as
// `while (true) { rect.y += 40f; }` -- an infinite loop that cannot be what shipped, and that both
// ADOverhaul snapshots render as the plain `if` reproduced here. Two independent builds of the same
// method disagreeing is what settles it. The same de4dot fault is confirmed on
// AnimatorTypeCache.ParameterEntry.Source, where tracing the original Reactor IL showed a plain `if`
// turned into a `while`. reverse-engineering/export/ keeps the loop until that recovery is fixed; do not restore it.
//
// On Unity 2022, cameraViewport supplies local bounds directly and keeps
// Layout and Repaint in the same coordinate space.

using UnityEditor;
using UnityEngine;

namespace DreadScripts.Common
{
    /// <summary>
    /// Scene view geometry helpers shared by the floating-panel code.
    /// </summary>
    internal static class SceneViewExtensions
    {
        /// <summary>
        /// The area of <paramref name="sceneView"/> that a floating panel may occupy, in GUI space:
        /// the window rect converted out of screen coordinates and with the editor chrome subtracted.
        /// </summary>
        internal static Rect GetSceneViewRect(this SceneView sceneView)
        {
#if UNITY_2022_1_OR_NEWER
            return sceneView.cameraViewport;
#else
            return SubtractSceneViewChrome(GUIUtility.ScreenToGUIRect(sceneView.position));
#endif
        }

        /// <summary>
        /// Trims the chrome a scene view draws around its viewport out of <paramref name="rect"/>.
        /// </summary>
        internal static Rect SubtractSceneViewChrome(Rect rect)
        {
            bool isUnity2022 = SharedEditorUtils.isUnity2022;

            if (!isUnity2022)
            {
                rect.y += 40f;
            }

            rect.height -= isUnity2022 ? 27f : 21f;
            return rect;
        }
    }
}
