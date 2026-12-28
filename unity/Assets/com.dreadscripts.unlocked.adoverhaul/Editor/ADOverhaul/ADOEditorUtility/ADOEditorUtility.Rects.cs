// Reconstructed from: reverse-engineering/export/ADOverhaul2022/DreadScripts/ADOverhaul/ADOEditorUtility.cs
//   reverse-engineering/export/ADOverhaul2019/DreadScripts/ADOverhaul/ADOEditorUtility.cs
//
//   DrawDefaultBorderedRect -> DrawRoundedBox, line 1690
//
// Line numbers are relative to the decompiled snapshot at the time of the port; the member names
// are the durable reference.
//
// 2019 vs 2022
// The wrapper, DrawBorderedRect and SolidColorTexture agree (2019 lines 1918, 1923 and 3585).
//
// NOTES
// DrawBorderedRect (2022 line 1836) is now Common.EditorGuiUtils.DrawRoundedBox. alphaBlend: true
// restores the value hard-coded in both ADOverhaul builds. This wrapper currently has no caller.
// SceneViewPanel passes the same colors and width directly to the Common method.
//
// Audit status: VERIFIED -- the wrapper, the Common drawing body and its color texture were diffed in
// full against both builds. Colors, default width, outline growth, draw order and content inset match.

using UnityEngine;

namespace DreadScripts.ADOverhaul
{
    internal static partial class ADOEditorUtility
    {
        /// <summary>
        /// Draws the tool's standard rounded panel background into <paramref name="rect"/> and
        /// returns the area left for content.
        /// </summary>
        /// <remarks>
        /// The two default colours are a near-black fill and the slightly lighter grey the editor
        /// uses for a raised surface, both at half alpha so whatever is behind still shows through.
        /// </remarks>
        internal static Rect DrawRoundedBox(Rect rect, float borderWidth = 2f)
        {
            return Common.EditorGuiUtils.DrawRoundedBox(rect, new Color(0.03f, 0.03f, 0.03f, 0.5f), new Color(0.137f, 0.137f, 0.137f, 0.5f), borderWidth, alphaBlend: true);
        }
    }
}
