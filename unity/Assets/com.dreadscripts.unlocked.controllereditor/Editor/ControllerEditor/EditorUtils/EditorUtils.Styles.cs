// Reconstructed from: reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/EditorUtils.cs
//   Styles -> same, lines 236-514
//   stylesInstance -> same, line 1837
//   styles -> same, line 5956
//
// Line numbers are relative to the decompiled snapshot at the time of the port;
// the member names are the durable reference.
//
// NOT PORTED
// These members of the export's Styles are absent here and from Common ToolStyles.
// No reader in the export: iconButtonSize, subtitle, boldLabel, centeredTitle, centeredRichLabel,
// compactButton, wrappedBoldRichLabel, largeButton, hugeButton, richLabel, richTextArea, assetLabel
// and accentLinkLabel. inlineNoteRight and inlineNoteLeft are only assigned in the constructor, which
// is dropped with them.
// Read in the export: miniNote (ControllerEditor.cs line 9847, inside DrawCompactToolHeader, which nothing
// calls, in C# or IL), wrappedRichLabel (lines 9965 and 10013), toggleLabel (EditorUtils.cs line 5463) and the TextFieldDropDown lookup with its cache
// field (ControllerEditor.cs line 17600). Common EditorGuiUtils.TextFieldDropDown replaces the last.
// The version label uses noteLeftTight here and in the export's live toolbar (line 9816). The two
// wrappedRichLabel readers display the update and announcement text, both absent here.
// toggleLabel belongs to LinkButton. Its sole ControllerEditor caller is the transfer panel
// at 9548, so no replacement style is needed for it.
//
// NOTES
// title, iconButton, centeredBoldRichLabel, noteLeft, noteCenter, noteLeftTight, linkNote and
// lightSkinNoteColor are inherited from Common ToolStyles. noteRight is built with its Note helper,
// which sets the same five properties as line 429.
// The class is sealed here. The export's is not, and nothing there derives from it. stylesInstance is
// private here and internal in the export, where only the accessor reads it.
// Historical port notes and mappings are archived at Git revision 306bc36.
//
// Audit status: VERIFIED -- on 2026-12-28 the twelve fields declared here were compared property by
// property with export lines 237-487 and match, including skin names, the trash icon and its tooltip.
// The inherited styles were compared the same way against Common ToolStyles. The accessor matches line
// 6041. Every dropped member was checked for readers in the export. How each caller uses a style
// belongs to the audit of the calling file.

using DreadScripts.Common;
using UnityEditor;
using UnityEngine;

namespace DreadScripts.ControllerEditor
{
    internal static partial class EditorUtils
    {
        private static Styles stylesInstance;
        /// <summary>Builds the shared Controller Editor styles on first use.</summary>
        internal static Styles styles => stylesInstance ??= new Styles();

        /// <summary>Controller Editor styles that extend the shared editor styles.</summary>
        internal sealed class Styles : ToolStyles
        {
            internal readonly GUIStyle centeredMiniLabel = new GUIStyle(EditorStyles.miniLabel)
            {
                alignment = TextAnchor.MiddleCenter
            };

            internal readonly GUIStyle linkLabel = new GUIStyle(GUI.skin.label)
            {
                normal = { textColor = Color.cyan },
                hover = { textColor = Color.cyan }
            };
            internal readonly GUIStyle tightLabel = new GUIStyle(GUI.skin.label)
            {
                padding = new RectOffset(),
                margin = new RectOffset(1, 1, 1, 1)
            };
            internal readonly GUIStyle dropDownButton = new GUIStyle(GUI.skin.GetStyle("DropDownButton"))
            {
                alignment = TextAnchor.MiddleLeft,
                contentOffset = new Vector2(2.5f, 0f),
                fixedHeight = 0f
            };

            internal readonly GUIStyle footerButton = GUI.skin.GetStyle("RL FooterButton");
            internal readonly GUIStyle centeredIcon = new GUIStyle
            {
                margin = new RectOffset(4, 4, 4, 4),
                alignment = TextAnchor.MiddleCenter
            };

            internal readonly GUIStyle paddedBox = new GUIStyle
            {
                padding = new RectOffset(2, 2, 2, 2),
                margin = new RectOffset()
            };
            internal readonly GUIStyle bigTitleBackground = "in bigtitle";
            internal readonly GUIStyle noteRight = Note(TextAnchor.MiddleRight);
            internal readonly GUIContent remove = ToolContents.IconContent("TreeEditor.Trash", "Remove");
            internal readonly GUIContent behaviours = new GUIContent("B", "Behaviours");
            internal readonly GUIContent writeDefaults = new GUIContent("WD", "Write Defaults");
        }
    }
}
