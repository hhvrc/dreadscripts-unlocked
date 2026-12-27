// Reconstructed from: reverse-engineering/export/ADOverhaul2022/DreadScripts/ADOverhaul/ADOEditorUtility.cs
// Historical port notes and mappings are archived at Git revision 306bc36.
// Audit status: UNAUDITED -- recheck against the export before verifying.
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
