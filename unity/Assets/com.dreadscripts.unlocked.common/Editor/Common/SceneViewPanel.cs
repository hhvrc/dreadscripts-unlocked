// Reconstructed from: reverse-engineering/export/ADOverhaul2022/DreadScripts/ADOverhaul/ADOEditorUtility.cs
//   SceneViewPanel -> SceneViewPanel, lines 465-544
//   ctor(SceneView, string, float, int, float, PositionFlag, ResizeHandle) -> SceneViewPanel, line 473
//   ctor(SceneView, float, int, float, PositionFlag, ResizeHandle) -> SceneViewPanel, line 480
//   ctor(SceneView, float, float, PositionFlag, ResizeHandle) -> SceneViewPanel, line 505
//   Dispose -> Dispose, line 510
//   GetAnchoredRect -> GetAnchoredRect, line 525
// Reconstructed from: reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/EditorUtils.cs
//   SceneViewPanel -> SceneViewPanel, lines 952-1025
//   ctor(SceneView, string, float, float, PositionFlag, ResizeHandle) -> SceneViewPanel, line 960
//   ctor(SceneView, float, float, PositionFlag, ResizeHandle) -> SceneViewPanel, line 967
//   Dispose -> Dispose, line 992
//   GetAnchoredRect -> GetAnchoredRect, line 1007
//
// Line numbers are relative to the decompiled snapshot at the time of the port;
// the member names are the durable reference.
//
// DELIBERATE DEVIATION
// - Bounds come from SceneView.cameraViewport. Unity runs scene callbacks inside a group at that rect,
//   so the coordinates match. Both exports convert SceneView.position and add 46 pixels to the area's y
//   in Unity 2022. tests/COVERAGE.md (Scene overlay checks) records that offset clipping the panel.
// - GetAnchoredRect receives bounds inset by 4 pixels on both axes. The exports only inset x there. Top
//   anchors still end up 4 pixels in, because the resize handle clamps y and every shipped caller has one.
//   Bottom anchors sit 4 pixels higher within the bounds here.
// - Dispose leaves presses outside the panel to the scene. Both exports consume MouseDown when
//   area.Contains is false and clear hotControl. They compare the outer area with a mouse position that
//   is still local to BeginArea. The port tests the whole panel, including its 4 pixel margin, after
//   EndArea.
// - CaptureTitle requests the pan cursor for every title on each repaint, as the ADOverhaul callers did.
//   Dispose registers them after EndArea.
// - Measure, AvoidSceneToolbar, the avoid argument and CaptureTitle have no counterpart in this type.
//
// NOTES
// The titled constructors keep both shipped height rules, two extra rows in ADOverhaul and 40 pixels in
// ControllerEditor. Neither the exports nor the port calls them.
//
// 2019 vs 2022: the ADOverhaul copies match apart from parameter names.
//
// Audit status: VERIFIED -- 2026-12-28, both copies fully compared. Constructor chaining, height rules,
// colors, label style, separator, horizontal anchoring and percentage width match. The rest is listed
// above. tests/COVERAGE.md records Unity runs of placement, resizing and title drags for earlier builds.
// Custom overlay layouts, presses on the panel margin and the title cursor were not checked in Unity.

using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace DreadScripts.Common
{
    /// <summary>
    /// Draws a floating panel over the scene view for the duration of a <c>using</c> block. The
    /// constructor opens the panel and the panel's contents are drawn by the block body with plain
    /// GUILayout calls.
    /// </summary>
    /// <remarks>
    /// <para>
    /// What the constructor pushes, and <see cref="Dispose"/> must pop, is:
    /// a <see cref="Handles.BeginGUI"/> / <see cref="Handles.EndGUI"/> pair, which switches the
    /// scene view from 3D handle drawing to 2D GUI space; and a
    /// <see cref="GUILayout.BeginArea(Rect)"/> / <see cref="GUILayout.EndArea"/> pair, which
    /// establishes the panel's own layout group. Nothing else is saved and restored -- in
    /// particular GUI.color, GUI.enabled and the Handles matrix are left exactly as the caller had
    /// them, so anything the block body changes is the body's own to put back.
    /// </para>
    /// <para>
    /// Skipping <see cref="Dispose"/> is not survivable. The layout group and the handles GUI block
    /// stay open past the end of the panel, so the rest of the scene view's GUI draws inside the
    /// panel's clip rect and every subsequent frame reports mismatched layout groups -- the usual
    /// symptom is a scene view that goes blank and a console full of "you are pushing more
    /// GUIClips than you are popping". Because the pairing is what matters, the block body must not
    /// return or throw past the end of the <c>using</c> in a way that skips it, and must leave the
    /// layout stack as it found it.
    /// </para>
    /// <para>
    /// Consume unused presses inside the panel. Outside presses belong to other
    /// overlays, scene handles or Unity selection, depending on the active tool.
    /// </para>
    /// </remarks>
    internal class SceneViewPanel : IDisposable
    {
        /// <summary>
        /// When set, the width passed to the constructor is a percentage of the scene view's width
        /// rather than a pixel count.
        /// </summary>
        public readonly bool widthIsPercentage;

        /// <summary>
        /// When set, a mouse press inside the panel is consumed on dispose rather than reaching the
        /// scene view underneath.
        /// </summary>
        public readonly bool consumeMouseDown = true;

        /// <summary>The final on-screen rect of the panel, after anchoring and resizing.</summary>
        private readonly Rect area;

        /// <summary>
        /// Opens a panel sized as a whole number of rows.
        /// </summary>
        /// <param name="width">Pixels, or percent of the scene view width when <see cref="widthIsPercentage"/> is set.</param>
        /// <param name="resizeHandle">Optional; when supplied it may override the anchored rect with the size the user dragged it to, and draws the drag edges.</param>
        public SceneViewPanel(SceneView sceneView, float width, int rows, float rowHeight = 20f, PositionFlag position = PositionFlag.BottomRight, ResizeHandle resizeHandle = null, Rect? avoid = null)
        {
            Handles.BeginGUI();

            Rect panelRect = Measure(sceneView, width, rows * rowHeight, position, resizeHandle, widthIsPercentage, avoid);
            resizeHandle?.HandleResize(panelRect, position.GetResizeEdges(true));

            area = panelRect;
            Rect content = EditorGuiUtils.DrawRoundedBox(panelRect, new Color(0.03f, 0.03f, 0.03f, 0.5f), new Color(0.137f, 0.137f, 0.137f, 0.5f), 2f, alphaBlend: true);

            GUILayout.BeginArea(content);
        }

        // Use the same bounds for collision checks and drawing, including user resizing.
        internal static Rect Measure(SceneView sceneView, float width, float height, PositionFlag position,
            ResizeHandle resizeHandle, bool widthIsPercentage = false, Rect? avoid = null)
        {
            // Use local camera bounds in both Layout and Repaint. ScreenToGUIRect
            // can include different tab/toolbar offsets between the two events.
            Rect sceneViewRect = sceneView.cameraViewport;

            // The area the panel is allowed to be dragged within: the scene view inset by the same
            // 4-pixel margin the anchoring uses, so a resized panel cannot be pushed against the edge.
            Rect dragBounds = new Rect(sceneViewRect)
            {
                x = sceneViewRect.x + 4f,
                y = sceneViewRect.y + 4f,
                width = sceneViewRect.width - 8f,
                height = sceneViewRect.height - 8f
            };

            Rect panelRect = GetAnchoredRect(dragBounds, width, height, position, widthIsPercentage);

            AvoidSceneToolbar(sceneView, position, ref panelRect);

            panelRect = resizeHandle?.GetResizedRect(panelRect, position, dragBounds) ?? panelRect;
            if (avoid is Rect obstacle && panelRect.Overlaps(obstacle))
            {
                float above = obstacle.yMin - panelRect.height - 4;
                float below = obstacle.yMax + 4;
                float left = obstacle.xMin - panelRect.width - 4;
                float right = obstacle.xMax + 4;
                if (above >= dragBounds.yMin) panelRect.y = above;
                else if (below + panelRect.height <= dragBounds.yMax) panelRect.y = below;
                else if (left >= dragBounds.xMin) panelRect.x = left;
                else if (right + panelRect.width <= dragBounds.xMax) panelRect.x = right;
            }
            return panelRect;
        }

        // The tool palette and orientation gizmo receive clicks before IMGUI.
        // Follow their actual docked bounds, including when the user hides them.
        private static void AvoidSceneToolbar(SceneView view, PositionFlag anchor, ref Rect panel)
        {
            if (!anchor.IsAnchoredTop() || (!anchor.IsAnchoredLeft() && !anchor.IsAnchoredRight())) return;
            var root = view.rootVisualElement;
            if (root.panel == null) return;
            bool left = anchor.IsAnchoredLeft();
            var point = new Vector2(left ? panel.xMin + 10 : panel.xMax - 10, panel.yMin + 10);
            var element = root.panel.Pick(root.worldBound.position + point);
            while (element != null && element.name != "unity-overlay") element = element.parent;
            if (element == null) return;
            Rect obstacle = element.worldBound;
            obstacle.position -= root.worldBound.position;
            float x = left ? obstacle.xMax + 4 : obstacle.xMin - panel.width - 4;
            float y = obstacle.yMax + 4;
            bool fitsBeside = x >= 4 && x + panel.width <= view.cameraViewport.width - 4;
            bool fitsBelow = y + panel.height <= view.cameraViewport.height - 4;
            if (fitsBeside && (!fitsBelow || obstacle.width < obstacle.height * .5f)) panel.x = x;
            else if (fitsBelow) panel.y = y;
        }


        /// <summary>Opens a single-row panel of the given pixel height.</summary>
        public SceneViewPanel(SceneView sceneView, float width, float height = 20f, PositionFlag position = PositionFlag.BottomRight, ResizeHandle resizeHandle = null, Rect? avoid = null)
            : this(sceneView, width, 1, height, position, resizeHandle, avoid)
        {
        }

        /// <summary>
        /// Opens a panel with <paramref name="title"/> drawn centred at the top above a separator,
        /// reserving two extra rows for it.
        /// </summary>
        /// <param name="rows">Rows of content; the title and its separator are added on top.</param>
        public SceneViewPanel(SceneView sceneView, string title, float width, int rows, float rowHeight = 20f, PositionFlag position = PositionFlag.BottomRight, ResizeHandle resizeHandle = null)
            : this(sceneView, width, rows + 2, rowHeight, position, resizeHandle)
        {
            GUILayout.Label(title, SharedEditorUtils.PanelTitle);
            SharedEditorUtils.Separator(2, 0);
        }

        /// <summary>
        /// Opens a titled panel of a given content height, reserving a flat 40 pixels for the title
        /// and separator. This is ControllerEditor's shape of the titled constructor; it agrees with
        /// the row-based one whenever a row is the default 20 pixels tall.
        /// </summary>
        public SceneViewPanel(SceneView sceneView, string title, float width = 200f, float height = 20f, PositionFlag position = PositionFlag.BottomRight, ResizeHandle resizeHandle = null)
            : this(sceneView, width, height + 40f, position, resizeHandle)
        {
            GUILayout.Label(title, SharedEditorUtils.PanelTitle);
            SharedEditorUtils.Separator(2, 0);
        }

        private readonly List<Rect> titles = new List<Rect>();

        internal bool CaptureTitle(Rect rect, int hint)
        {
            int controlID = GUIUtility.GetControlID(hint, FocusType.Passive);
            // A combined panel can draw two titles. Record both on every repaint, because moving
            // the pointer onto one may not cause another. The area origin changes when we leave BeginArea.
            if (Event.current.type == EventType.Repaint)
                titles.Add(new Rect(GUIUtility.GUIToScreenPoint(rect.position), rect.size));
            if (GUIUtility.hotControl == controlID)
            {
                if (Event.current.rawType != EventType.MouseUp) return true;
                GUIUtility.hotControl = 0;
                Event.current.Use();
                return false;
            }

            Event current = Event.current;
            if (current.type == EventType.MouseDown && current.button == 0 && rect.Contains(current.mousePosition))
            {
                GUIUtility.hotControl = controlID;
                current.Use();
            }

            return false;
        }

        public void Dispose()
        {
            GUILayout.EndArea();

            // Test after EndArea. Until then the mouse position is local to the content area, whose
            // clip leaves out the panel's margin.
            Event current = Event.current;
            if (consumeMouseDown && current.type == EventType.MouseDown && area.Contains(current.mousePosition))
                current.Use();

            foreach (Rect title in titles)
                SharedEditorUtils.AddCursorRect(
                    new Rect(GUIUtility.ScreenToGUIPoint(title.position), title.size), MouseCursor.Pan);
            Handles.EndGUI();
        }

        /// <summary>
        /// Places a panel of the requested size against the edge or corner of
        /// <paramref name="bounds"/> named by <paramref name="position"/>, centring it on any axis the
        /// position does not pin.
        /// </summary>
        private static Rect GetAnchoredRect(Rect bounds, float width, float height, PositionFlag position, bool widthIsPercentage)
        {
            float panelWidth = widthIsPercentage ? (width * bounds.width / 100f) : width;

            bool isRight = position.IsAnchoredRight();
            bool isLeft = position.IsAnchoredLeft();
            bool isTop = position.IsAnchoredTop();
            bool isBottom = position.IsAnchoredBottom();

            float x = isLeft
                ? bounds.x
                : (isRight ? (bounds.x + bounds.width - panelWidth) : (bounds.x + bounds.width / 2f - panelWidth / 2f));
            float y = isTop
                ? bounds.y
                : (isBottom ? (bounds.y + bounds.height - height) : (bounds.y + bounds.height / 2f - height / 2f));

            return new Rect(x, y, panelWidth, height);
        }
    }
}
