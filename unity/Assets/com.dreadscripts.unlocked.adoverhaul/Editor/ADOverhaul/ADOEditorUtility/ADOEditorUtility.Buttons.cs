// Reconstructed from: reverse-engineering/export/ADOverhaul2022/DreadScripts/ADOverhaul/ADOEditorUtility.cs
//   reverse-engineering/export/ADOverhaul2019/DreadScripts/ADOverhaul/ADOEditorUtility.cs
//
//   ClickArea -> same, line 2648
//
// Line numbers are relative to the decompiled snapshot at the time of the port; the member names
// are the durable reference.
//
// DELIBERATE DEVIATION
// AddLinkCursor now comes from Common.SharedEditorUtils. It keeps the repaint and GUI.enabled guards
// but drops the deferred cursor stack. The shipped stack is active only inside DuringSceneGUI. The
// three shipped ClickArea callers (object list, announcement and foldout box) are not reached there.
//
// 2019 vs 2022
// The ClickArea and AddLinkCursor bodies agree (2019 lines 2870 and 2885).
//
// NOTES
// Only ClickArea is audited here. The button, toggle and link helpers no longer live in this file.
//
// Audit status: VERIFIED -- ClickArea and its cursor call chain diffed in full against both builds.
// The only difference is the deferred stack described above.

using UnityEngine;

namespace DreadScripts.ADOverhaul
{
    internal static partial class ADOEditorUtility
    {

        /// <summary>
        /// Reports whether a left mouse press landed in <paramref name="rect"/>, and shows the link
        /// cursor over it. For making something that is not a control clickable -- a drawn texture,
        /// a label -- without giving it button chrome.
        /// </summary>
        /// <param name="rect">The area to test; the default means the rect of the control just drawn.</param>
        /// <remarks>
        /// The event is deliberately not consumed, so an enclosing control still sees the same press.
        /// </remarks>
        internal static bool ClickArea(Rect rect = default(Rect))
        {
            if (rect == default(Rect))
            {
                rect = GUILayoutUtility.GetLastRect();
            }

            Common.SharedEditorUtils.AddLinkCursor(rect);

            Event current = Event.current;
            if (current.type != EventType.MouseDown || current.button != 0)
            {
                return false;
            }

            return rect.Contains(current.mousePosition);
        }
    }
}
