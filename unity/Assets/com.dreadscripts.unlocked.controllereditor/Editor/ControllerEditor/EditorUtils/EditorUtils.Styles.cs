// Reconstructed from: reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/EditorUtils.cs
// Historical port notes and mappings are archived at Git revision 306bc36.
// Audit status: UNAUDITED -- recheck against the export before verifying.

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
