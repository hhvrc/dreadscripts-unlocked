// Reconstructed from: reverse-engineering/export/ADOverhaul2019/DreadScripts/ADOverhaul/ADOEditorUtility.cs
// Historical port notes and mappings are archived at Git revision 306bc36.
// Audit status: UNAUDITED -- recheck against the export before verifying.

using System.Runtime.CompilerServices;
using UnityEditor;
using UnityEngine;

[assembly: InternalsVisibleTo("DreadScripts.ControllerEditor")]
[assembly: InternalsVisibleTo("DreadScripts.ADOverhaul")]

namespace DreadScripts.Common
{
    internal static class SharedEditorUtils
    {
        private static GUIStyle panelTitle;
        internal static GUIStyle PanelTitle => panelTitle ??= ToolStyles.CreateCenteredTitle();

        internal static void AddLinkCursor(Rect rect = default, bool evenWhenDisabled = false)
        {
            if (Event.current.type != EventType.Repaint) return;
            AddCursorRect(rect == default ? GUILayoutUtility.GetLastRect() : rect, MouseCursor.Link, evenWhenDisabled);
        }

        /// <summary>Registers the cursor rectangle during repaint, skipping disabled controls unless requested.</summary>
        internal static void AddCursorRect(Rect rect, MouseCursor cursor, bool evenWhenDisabled = false)
        {
            if ((GUI.enabled || evenWhenDisabled) && Event.current.type == EventType.Repaint)
                EditorGUIUtility.AddCursorRect(rect, cursor);
        }

        /// <summary>Draws a horizontal rule centred in its own block of vertical space.</summary>
        /// <param name="thickness">Height of the rule in pixels.</param>
        /// <param name="spacing">Total vertical padding around it; the rule is centred in it.</param>
        /// <remarks>
        /// The greys are the ones the editor's own separators use, one per skin. The 2-pixel
        /// leftward nudge and 6 extra pixels of width let the rule reach past the inspector's
        /// content margins.
        /// </remarks>
        internal static void Separator(int thickness = 2, int spacing = 10)
        {
            Rect rect = EditorGUILayout.GetControlRect(GUILayout.Height(thickness + spacing));
            rect.height = thickness;
            rect.y += (float)spacing / 2f;
            rect.x -= 2f;
            rect.width += 6f;

            ColorUtility.TryParseHtmlString(EditorGUIUtility.isProSkin ? "#595959" : "#858585", out Color color);
            EditorGUI.DrawRect(rect, color);
        }
    }
}
