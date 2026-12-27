// Shared by both tools: Common editor styles with tool-specific overrides.
// Audit status: UNAUDITED

using UnityEditor;
using UnityEngine;

namespace DreadScripts.Common
{
    // Constructed lazily by each tool inside OnGUI. Each owns its mutable style instances.
    internal abstract class ToolStyles
    {
        /// <summary>Text color for notes in the light editor skin.</summary>
        private static readonly Color lightSkinNoteColor = new Color(0.357f, 0.357f, 0.357f);
        internal readonly GUIStyle title = new GUIStyle(GUI.skin.label)
        {
            fontStyle = FontStyle.Bold,
            fontSize = 18,
            alignment = TextAnchor.MiddleLeft
        };
        internal readonly GUIStyle centeredBoldRichLabel = CreateCenteredTitle();

        internal static GUIStyle CreateCenteredTitle() => new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontStyle = FontStyle.Bold,
            richText = true
        };
        /// <summary>Compact label style with a one-pixel inset for toolbar icons.</summary>
        internal readonly GUIStyle iconButton = new GUIStyle(GUI.skin.label)
        {
            padding = new RectOffset(1, 1, 1, 1),
            fixedWidth = 18f,
            fixedHeight = 18f
        };
        internal readonly GUIStyle noteLeft = Note(TextAnchor.MiddleLeft);
        internal readonly GUIStyle noteCenter = Note(TextAnchor.MiddleCenter);
        internal readonly GUIStyle noteLeftTight = new GUIStyle(Note(TextAnchor.MiddleLeft))
        {
            contentOffset = new Vector2(-3f, 1.5f)
        };
        /// <summary>Left-aligned note with a distinct hover color for links.</summary>
        internal readonly GUIStyle linkNote = new GUIStyle(Note(TextAnchor.MiddleLeft))
        {
            name = "Toggle",
            hover = { textColor = EditorPalette.Secondary }
        };

        /// <summary>Draws an icon button with a link cursor. Unspecified dimensions default to one editor line.</summary>
        internal bool IconButton(GUIContent content, float width = -1f, float height = -1f)
        {
            if (width == -1f) width = EditorGUIUtility.singleLineHeight;
            if (height == -1f) height = EditorGUIUtility.singleLineHeight;
            bool clicked = GUILayout.Button(content, iconButton, GUILayout.Width(width), GUILayout.Height(height));
            SharedEditorUtils.AddLinkCursor();
            return clicked;
        }

        /// <summary>Creates a small italic rich-text style with the requested alignment and skin-dependent text color.</summary>
        protected static GUIStyle Note(TextAnchor alignment)
        {
            return new GUIStyle(GUI.skin.label)
            {
                alignment = alignment,
                fontStyle = FontStyle.Italic,
                richText = true,
                fontSize = 11,
                normal = { textColor = EditorGUIUtility.isProSkin ? Color.gray : lightSkinNoteColor }
            };
        }
    }
}
