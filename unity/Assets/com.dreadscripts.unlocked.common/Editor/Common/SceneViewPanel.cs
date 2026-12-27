// Shared by both tools: ADOverhaul and ControllerEditor shipped their own copy of this type.
// Reconstructed from:
//   reverse-engineering/export/ADOverhaul2022/DreadScripts/ADOverhaul/ADOEditorUtility.cs,   lines 503-582
//   reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/EditorUtils.cs, lines 985-1058
// Line numbers are relative to the decompiled snapshot at the time of the port; the type and
// member names are the durable reference. The class is nested inside EditorUtils /
// ADOEditorUtility in the shipped assemblies; it is lifted to the namespace here.
//
// The two copies agree on Dispose, on the inset arithmetic, on the 46-pixel 2022 nudge and on the
// anchoring rules, but they parameterise the panel's height differently:
//   ADOverhaul  -- (row count, row height); panel height = rows * rowHeight.
//   ControllerEditor -- (height); panel height = height.
// The ADOverhaul form is the general one: ControllerEditor's height constructor is exactly
// ADOverhaul's rows = 1 case, and ADOverhaul ships that convenience constructor itself. Both are
// kept below. The one place they part company is the titled constructor, which reserves room for
// the title and its separator: ControllerEditor adds a flat 40 pixels, ADOverhaul adds two rows.
// These coincide at the default 20-pixel row height -- every shipped call site -- and diverge only
// for a caller that passes a different row height, so both are ported as shipped rather than
// unified.
//
// Mapping, by ADOverhaul member name (see the ADOverhaul line range at the top of this header):
//   ctor(SceneView, float, int, float, PositionFlag, ResizeHandle)         -> the primary constructor
//   ctor(SceneView, float, float, PositionFlag, ResizeHandle)              -> single-row constructor
//   ctor(SceneView, string, float, int, float, PositionFlag, ResizeHandle) -> titled constructor
//   GetAnchoredRect                                                       -> GetAnchoredRect
//   Dispose                                                               -> Dispose
//   ControllerEditor's ctor(SceneView, string, float, float, ...)          -> titled constructor (flat 40px)
//
// Depends on three members of the same source files that were unported when this file was written,
// and are now in place:
//   PositionFlag (enum) and its predicates -- Common/ResizeHandle/PositionFlag.cs and
//     Common/ResizeHandle/PositionFlagExtensions.cs. The predicates named IsRight/IsLeft/IsTop/
//     IsBottom/GetResizeEdges when this file was drafted landed as IsAnchoredRight/IsAnchoredLeft/
//     IsAnchoredTop/IsAnchoredBottom/GetResizeEdges, and are called by those names below.
//   ResizeHandle (class) -- Common/ResizeHandle/, GetResizedRect and HandleResize.
// The rounded background (ADOverhaul ResetProcess / ControllerEditor SetResolver) is a thin wrapper
// over the already-ported EditorGuiUtils.DrawRoundedBox, so it is called directly with the shipped
// colours instead.
//
// 2019 vs 2022: identical apart from obfuscated names.
//
// Audit status: PARTIAL -- the ADOverhaul source range (ADOEditorUtility.cs 503-582, class
// SceneViewPanel and its three constructors) was re-checked against reverse-engineering/export/; the
// ControllerEditor copy and the constructor bodies were not re-diffed.

using System;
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

            area = EditorGuiUtils.DrawRoundedBox(panelRect, new Color(0.03f, 0.03f, 0.03f, 0.5f), new Color(0.137f, 0.137f, 0.137f, 0.5f), 2f, alphaBlend: true);

            GUILayout.BeginArea(area);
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

        private Rect? hoveredTitle;

        internal bool CaptureTitle(Rect rect, int hint)
        {
            int controlID = GUIUtility.GetControlID(hint, FocusType.Passive);
            // A combined panel can draw two titles. Only the hovered one needs
            // a cursor, and the area origin changes when we leave BeginArea.
            if (Event.current.type == EventType.Repaint && rect.Contains(Event.current.mousePosition))
                hoveredTitle = new Rect(GUIUtility.GUIToScreenPoint(rect.position), rect.size);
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
            // Mouse coordinates are local to BeginArea until EndArea runs.
            Event current = Event.current;
            if (consumeMouseDown && current.type == EventType.MouseDown &&
                new Rect(Vector2.zero, area.size).Contains(current.mousePosition))
                current.Use();

            GUILayout.EndArea();
            if (hoveredTitle is Rect title)
            {
                title.position = GUIUtility.ScreenToGUIPoint(title.position);
                SharedEditorUtils.AddCursorRect(title, MouseCursor.Pan);
            }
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
