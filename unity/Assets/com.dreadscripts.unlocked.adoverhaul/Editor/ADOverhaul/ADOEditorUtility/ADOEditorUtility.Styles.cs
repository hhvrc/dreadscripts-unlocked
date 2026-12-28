// Reconstructed from: reverse-engineering/export/ADOverhaul2022/DreadScripts/ADOverhaul/ADOEditorUtility.cs
//   reverse-engineering/export/ADOverhaul2019/DreadScripts/ADOverhaul/ADOEditorUtility.cs
//
//   Styles -> same, lines 629-797
//   _AttributeSerializer -> stylesInstance, line 1715
//   MapRef -> the styles accessor, line 2950
//
// Line numbers are relative to the decompiled snapshot at the time of the port; the member names
// are the durable reference.
//
// Fields renamed inside Styles:
//   sectionTitle -> indentedHeaderLabel
//   validationColors -> toggleStateColors
//
// DELIBERATE DEVIATION
// Common.ToolStyles supplies title, centeredBoldRichLabel, iconButton and four note styles. Its Note
// factory sets the same properties as the shipped initializers. The backing field is private. Nothing
// outside the accessor reads it in either build.
//
// NOT PORTED
// tightLabel is rebuilt with the same padding and margin in Common SettingBase for the reset button.
// noteRight, bigTitleBackground and toggleLabel were only reached from the excluded license panel.
// iconButtonSize, subtitle, boldLabel, centeredRichLabel, wrappedBoldRichLabel, largeBoldButton,
// richLabel and assetLabel have no reader in either build.
//
// 2019 vs 2022
// The class bodies are textually identical (2019 lines 615-783).
//
// Audit status: VERIFIED -- every shipped member compared with this class and ToolStyles in both
// builds. The retained styles, palette values and palette order match. Every omission is listed above.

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
