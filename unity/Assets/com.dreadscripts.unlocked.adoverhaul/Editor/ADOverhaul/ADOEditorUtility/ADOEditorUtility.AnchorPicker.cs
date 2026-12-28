// Reconstructed from: reverse-engineering/export/ADOverhaul2022/DreadScripts/ADOverhaul/ADOEditorUtility.cs
//   reverse-engineering/export/ADOverhaul2019/DreadScripts/ADOverhaul/ADOEditorUtility.cs
//
//   AnchorPicker -> same, line 2119
//
// Line numbers are relative to the decompiled snapshot at the time of the port; the member names
// are the durable reference.
//
// DELIBERATE DEVIATION
// The MouseDrag branch is new. Both builds change the anchor on Repaint only, so a drag released
// before the next repaint would keep the old anchor. SceneOverlayProbe sends MouseDown, MouseDrag and
// MouseUp to both panel titles without a repaint between them and expects the new anchor.
// AddCursorRect now comes from Common.SharedEditorUtils and registers the pan cursor immediately. The
// shipped helper (2022 line 2820) defers while DuringSceneGUI runs (ADOverhaul.cs lines 3235-3340):
// it pushes the rect in screen space, moved down 46 pixels on Unity 2022, and registers it at the end
// of the pass, last request first. The tool selection call site (ADOverhaul.cs line 3412) is reached
// inside that pass, so there the grid registers before the selector panel's own cursors and wins over
// them. Here it registers after them, so DrawSceneTools in PhysBoneEditor.Scene.cs registers the same
// pan rect before the panels while a title is dragged.
// The DrawOverlay call site (line 8112) is also reached from the shape edit and test mode handlers,
// which run outside it and already registered immediately.
//
// 2019 vs 2022
// The bodies agree (2019 line 2210). 2019 writes the two axis tests without inverted branches and
// names the cursor and flag helpers CallManager and ListManager.
//
// NOTES
// PositionFlag, its anchor predicates and GetFlags live in DreadScripts.Common. The shipped IsRight,
// IsLeft, IsTop and IsBottom (2022 lines 1770-1804) match the Common predicates. DrawBorderedRect
// (2022 line 1836) always blends alpha, which is why every Common.EditorGuiUtils.DrawRoundedBox call
// here passes alphaBlend: true. Border width 3, the growth of width plus 2 and corner radius 8 match.
// Both shipped call sites now go through ADOverhaul.UpdateOverlayAnchor, which passes cameraViewport
// where the export passes GetSceneViewGUIRect. ADOverhaul.Menus.cs records that change.
// The cells do not overlap and Rect.Contains excludes the far edges, so at most one cell can match and
// the order of the drag and repaint branches cannot change the result.
//
// Audit status: VERIFIED -- the body and the helpers it calls were diffed against both builds. Cell
// geometry, the single-bit filter, the 1.5 outline inset and all four colours match. In Unity
// 2022.3.22 cameraViewport is a local rect (SceneView.cs line 1128), the same one the Scene view
// opens its GUI group with (line 3034), so the cells fill the viewport. The cursor questions were
// settled on 2026-12-28 by disassembling Unity.exe 2022.3.22f1: the first registered rect under the
// pointer wins, and a rect registered at once is converted by GUIClip.Unclip like those of Unity's own
// controls, so it needs no 46 pixel offset. Not run in Unity.

using DreadScripts.Common;
using UnityEditor;
using UnityEngine;

namespace DreadScripts.ADOverhaul
{
    internal static partial class ADOEditorUtility
    {
        /// <summary>
        /// Draws a 3x3 grid of cells, one per corner/edge/centre anchor, and returns the anchor the
        /// pointer is over -- or <paramref name="current"/> when it is over none of them.
        /// </summary>
        /// <param name="current">The anchor to keep when nothing is hovered.</param>
        /// <param name="rect">The whole grid; each cell is a third of it on each axis.</param>
        /// <param name="selectable">
        /// Which anchors may be picked. The rest are still drawn, tinted red, so the user can see
        /// that the position exists but is unavailable rather than wondering where it went.
        /// </param>
        /// <remarks>
        /// <para>
        /// Selection follows the pointer on drag and repaint. The caller writes
        /// the returned value straight back to its setting, so hovering a cell selects it and moving
        /// off the grid leaves the last hovered one in place -- there is no commit step.
        /// </para>
        /// <para>
        /// Composite members of the enum are skipped: only values with exactly one bit set get a
        /// cell, which is what <c>value != 0 &amp;&amp; (value &amp; (value - 1)) == 0</c> tests.
        /// Without it <c>All</c> would draw a tenth cell on top of the others.
        /// </para>
        /// </remarks>
        internal static PositionFlag AnchorPicker(PositionFlag current, Rect rect, PositionFlag selectable = PositionFlag.All)
        {
            Common.SharedEditorUtils.AddCursorRect(rect, MouseCursor.Pan);

            float cellWidth = rect.width / 3f;
            float cellHeight = rect.height / 3f;

            foreach (PositionFlag anchor in PositionFlag.All.GetFlags())
            {
                if (anchor == (PositionFlag)0 || (anchor & (anchor - 1)) != 0)
                {
                    continue;
                }

                Rect cell = rect;

                if (anchor.IsAnchoredRight())
                {
                    cell.x += cellWidth * 2f;
                }
                else if (!anchor.IsAnchoredLeft())
                {
                    cell.x += cellWidth;
                }

                if (anchor.IsAnchoredBottom())
                {
                    cell.y += cellHeight * 2f;
                }
                else if (!anchor.IsAnchoredTop())
                {
                    cell.y += cellHeight;
                }

                cell.width = cellWidth;
                cell.height = cellHeight;

                // The outline is inset by half the border width on each side so neighbouring cells
                // share one grid line instead of drawing two side by side.
                Rect outline = cell;
                outline.x += 1.5f;
                outline.y += 1.5f;
                outline.width -= 3f;
                outline.height -= 3f;
                Common.EditorGuiUtils.DrawRoundedBox(outline, Color.clear, Color.grey, alphaBlend: true);

                if (!selectable.HasFlag(anchor))
                {
                    Common.EditorGuiUtils.DrawRoundedBox(cell, new Color(1f, 0.5f, 0.5f, 0.5f), Color.clear, alphaBlend: true);
                }
                else if (Event.current.type == EventType.MouseDrag && cell.Contains(Event.current.mousePosition))
                {
                    // A fast drag can finish before Unity sends the next repaint.
                    current = anchor;
                }
                else if (Event.current.type == EventType.Repaint)
                {
                    if (cell.Contains(Event.current.mousePosition))
                    {
                        current = anchor;
                        Common.EditorGuiUtils.DrawRoundedBox(cell, new Color(0.5f, 1f, 0.5f, 0.33f), Color.clear, alphaBlend: true);
                    }
                    else
                    {
                        Common.EditorGuiUtils.DrawRoundedBox(cell, new Color(0.5f, 0.5f, 0.5f, 0.3f), Color.clear, alphaBlend: true);
                    }
                }
            }

            return current;
        }
    }
}
