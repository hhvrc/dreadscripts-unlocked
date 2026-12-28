// Reconstructed from: reverse-engineering/export/ADOverhaul2019/DreadScripts/ADOverhaul/ADOEditorUtility.cs
//
//   AddLinkCursor -> same, line 2640
//   AddCursorRect -> AddCursorRect, line 2652
//   Separator -> Separator, line 2693
//   centeredBoldRichLabel -> CreateCenteredTitle, line 657, in ToolStyles.cs
//   deferredCursorRects -> NOT PORTED, line 1539 -- cursor deferral was removed
//   deferringCursorRects -> NOT PORTED, line 1541 -- cursor deferral was removed
//   BeginDeferredCursorRects -> NOT PORTED, line 2471 -- cursor deferral was removed
//   ClearDeferredCursorRects -> NOT PORTED, line 2480 -- cursor deferral was removed
//   EndDeferredCursorRects -> NOT PORTED, line 2485 -- cursor deferral was removed
//
// Line numbers are relative to the decompiled snapshot at the time of the audit; the member
// names are the durable reference.
//
// DELIBERATE DEVIATION
// AddCursorRect always registers immediately. ADOverhaul 2022 opens a deferral at ADOverhaul.cs
// 3235 and closes it at 3340, so cursors requested by its scene panels were stored in screen space,
// shifted 46 pixels on Unity 2022 and replayed after the panels closed. SceneViewPanel now does an
// equivalent late registration for the title's pan cursor only. ControllerEditor never opens a
// deferral, so this changes nothing there.
// ControllerEditor's Separator (5725) has a third, maximum-width argument. No call in the export
// passes it, so it is omitted.
// PanelTitle caches one style for the shared scene panels instead of reading a tool's style table.
//
// NOTES
// The ADOverhaul2022 copies are at 2808, 2820 and 2862. The ControllerEditor copies are at 5596,
// 5657 and 5725. Apart from the points above, all three builds agree.
// The InternalsVisibleTo attributes belong to this package's assembly split.
//
// Audit status: VERIFIED -- all three methods were compared again on 2026-12-28 and match the 2019, 2022 and
// ControllerEditor copies apart from the deferral. Disassembling Unity.exe 2022.3.22f1 on 2026-12-28 settled what it changes.
// GUIView::ActivateChosenCursor takes the first registered rect under the pointer. ADOverhaul replays
// deferred requests last one first, and the port registers in call order. Within one panel this
// cannot matter: the grips end where the content area starts, and the title and buttons are separate
// layout items. The full-view pan area drawn while dragging a panel does overlap them, so
// PhysBoneEditor.Scene.cs registers it before the panels. A rect registered at once goes through
// GUIClip.Unclip, as Unity's own controls do, and lands on its control without the 46 pixel shift.
// The export needs that shift only because it also moves its panels down by 46. Not run in Unity.

using System.Runtime.CompilerServices;
using UnityEditor;
using UnityEngine;

[assembly: InternalsVisibleTo("DreadScripts.ControllerEditor")]
[assembly: InternalsVisibleTo("DreadScripts.ADOverhaul")]
[assembly: InternalsVisibleTo("DreadScripts.HierarchyPlus")]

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
