// Reconstructed from: reverse-engineering/export/ADOverhaul2022/DreadScripts/ADOverhaul/ADOEditorUtility.cs
// Historical port notes and mappings are archived at Git revision 306bc36.
// Audit status: UNAUDITED -- recheck against the export before verifying.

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
