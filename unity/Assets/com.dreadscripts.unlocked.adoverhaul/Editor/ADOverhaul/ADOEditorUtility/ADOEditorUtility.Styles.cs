// Reconstructed from: reverse-engineering/export/ADOverhaul2022/DreadScripts/ADOverhaul/ADOEditorUtility.cs
// Historical port notes and mappings are archived at Git revision 306bc36.
// Audit status: UNAUDITED -- recheck against the export before verifying.

using DreadScripts.Common;
using UnityEditor;
using UnityEngine;

namespace DreadScripts.ADOverhaul
{
    internal static partial class ADOEditorUtility
    {
        private static Styles stylesInstance;
        /// <summary>Builds the shared ADOverhaul styles on first use.</summary>
        internal static Styles styles => stylesInstance ??= new Styles();

        /// <summary>ADOverhaul styles that extend the shared editor styles.</summary>
        internal sealed class Styles : ToolStyles
        {
        /// <summary>Section heading for the support and changelog panels, indented off the left edge.</summary>
            internal readonly GUIStyle indentedHeaderLabel = new GUIStyle(GUI.skin.label)
            {
                stretchWidth = true,
                fontSize = 15,
                richText = true,
                margin = new RectOffset(10, 0, 0, 0),
                fontStyle = FontStyle.Bold
            };
        /// <summary>A button trimmed down to sit inline in a toolbar row.</summary>
            internal readonly GUIStyle compactIconButton = new GUIStyle(GUI.skin.button)
            {
                margin = new RectOffset(0, 0, 2, 0),
                padding = new RectOffset(1, 1, 1, 1)
            };

            internal readonly GUIStyle footerButton = new GUIStyle("RL FooterButton");
            /// <summary>Colors for off, on and mixed toggle states, in that order.</summary>
            internal readonly Color[] toggleStateColors = { EditorPalette.Error, EditorPalette.Valid, EditorPalette.Warning };
        }
    }
}
