// Reconstructed from: reverse-engineering/export/HierarchyPlus/DreadScripts/HierarchyPlus/HierarchyPlus.cs
//
//   _003C_003Ec__DisplayClass27_0 -> the locals of DrawIcons, line 134
//   adapter -> generalColor, line 173
//   _Request -> contentColor, line 175
//   printer -> backgroundColor, line 177
//   param -> NOT PORTED, line 179 -- only used by CalcInitializer
//   InstantiateInitializer -> DrawRow, line 380
//   IncludeInitializer -> RestoreColors, line 530
//   DeleteInitializer -> DrawGameObjectIcon, line 581
//   InterruptInitializer -> DrawComponentIcon, line 592
//   RunInitializer -> the DrawIcon call in DrawComponentIcon, line 628
//   PublishInitializer -> DrawIcon, line 650
//   NewInitializer -> NOT PORTED, line 690 -- no callers
//   CalcInitializer -> NOT PORTED, line 711 -- only called by NewInitializer
//   PrepareInitializer -> NOT PORTED, line 724 -- no callers
//   ReflectInitializer -> NOT PORTED, line 729 -- only called by PrepareInitializer
//   DestroyInitializer -> Clicked, line 740
//   ForgotInitializer -> NOT PORTED, line 759 -- no callers
//   CountInitializer -> Install, line 778
//   PushInitializer -> DrawLine, line 887
//   FlushInitializer -> the TakeIconSlot function in DrawIcons, line 893
//
// Reconstructed from: reverse-engineering/packages/com.dreadscripts.hierarchyplus/Editor/HierarchyPlus.cs
//
//   DRAG_TOGGLE_HOT_CONTROL_ID -> dragControl, line 21
//   dragToggledObjects -> dragToggled, line 28
//   dragToggleNewState -> dragState, line 29
//   ranOnceThisFrame -> newFrame, line 38
//   lastMaxIconCount -> lastIconColumns, line 39
//   maxIconCount -> iconColumns, line 40
//   MouseDraggedOver -> ToggleRequested, line 772
//   StartDragToggling -> ToggleRequested, line 778
//   OnCustomUpdate -> the update callback in Install, line 800
//
// Line numbers are relative to the decompiled snapshot at the time of the port;
// the member names are the durable reference.
//
// DELIBERATE DEVIATION
// RestoreColors forgets each scope after disposing it. The original keeps them, so after turning
// colors off every row goes on restoring the GUI colors saved by the last colored row.
// Two VRLabs bugs are fixed. Labels are drawn when both colors and icons are off. The dots for hidden
// icons are drawn once instead of once for each icon.
// Dragging over something that already has the new state doesn't record an Undo step.
//
// NOTES
// guiXOffset is from the published 1.1.0 source. Icon placement, backgrounds, drag toggling and undo
// names are from the VRLabs source.
// The Misc colors deliberately stay active after DrawRow returns. The next row restores them, so
// they also color what other tools draw for the row.
//
// LICENCE
// GPL-3.0-only, as the original. See LICENSE in this package.
//
// Audit status: VERIFIED -- compared with the export, the published 1.1.0 source and the VRLabs source
// on 2026-12-28. The differences are listed above.

using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using DreadScripts.Common;

namespace DreadScripts.HierarchyPlus
{
    /// <summary>Draws the guide lines, row colors, icons and labels in the Hierarchy window.</summary>
    internal static class HierarchyRows
    {
        private const int IndentWidth = 14;
        private const int IconWidth = 18;

        private static readonly MethodInfo showContextMenu = typeof(EditorUtility).GetMethod(
            "DisplayObjectContextMenu", BindingFlags.Static | BindingFlags.NonPublic, null,
            new[] { typeof(Rect), typeof(Object[]), typeof(int) }, null);

        private static readonly int dragControl = "HierarchyPlusDragToggleId".GetHashCode();
        private static readonly HashSet<Object> dragToggled = new HashSet<Object>();
        private static bool dragState;

        // Labels are lined up to the left of the longest row of icons in the previous frame.
        private static bool newFrame;
        private static int lastIconColumns;
        private static int iconColumns;

        private static GUIColorScope generalColor;
        private static GUIColorScope contentColor;
        private static GUIColorScope backgroundColor;

        private static HierarchySettings Settings => HierarchySettings.Instance;

        [InitializeOnLoadMethod]
        private static void Install()
        {
            // First in the list, so other tools draw on top of the row colors.
            EditorApplication.hierarchyWindowItemOnGUI -= DrawRow;
            EditorApplication.hierarchyWindowItemOnGUI = DrawRow + EditorApplication.hierarchyWindowItemOnGUI;
            EditorApplication.update += () => newFrame = true;
        }

        private static void DrawRow(int instanceId, Rect rect)
        {
            if (newFrame)
            {
                newFrame = false;
                lastIconColumns = iconColumns;
                iconColumns = 0;
            }

            RestoreColors();
            if (Settings.ColorsActive)
            {
                generalColor = new GUIColorScope(GUIColorScope.ColoringType.General, Settings.colorOneEnabled, Settings.colorOne);
                contentColor = new GUIColorScope(GUIColorScope.ColoringType.FG, Settings.colorTwoEnabled, Settings.colorTwo);
                backgroundColor = new GUIColorScope(GUIColorScope.ColoringType.BG, Settings.colorThreeEnabled, Settings.colorThree);
            }

            bool drawColors = Settings.ColorsActive && (Settings.guideLinesEnabled || Settings.RowColoringActive);
            if (!drawColors && !Settings.IconsActive && !Settings.LabelsActive) return;
            if (!(EditorUtility.InstanceIDToObject(instanceId) is GameObject gameObject)) return;

            if (drawColors) DrawBackground(gameObject.transform, rect);

            // The space between the name and the right edge.
            float nameWidth = GUI.skin.label.CalcSize(new GUIContent(gameObject.name)).x + 18;
            var free = new Rect(rect.x + nameWidth, rect.y,
                rect.width - 32 + Settings.guiXOffset.Value - nameWidth, rect.height);
            if (Settings.IconsActive) DrawIcons(gameObject, free);
            if (Settings.LabelsActive)
            {
                free.width -= IconWidth * (lastIconColumns + 1);
                HierarchyLabels.Draw(gameObject, free);
            }
        }

        private static void RestoreColors()
        {
            backgroundColor?.Dispose();
            contentColor?.Dispose();
            generalColor?.Dispose();
            backgroundColor = contentColor = generalColor = null;
        }

        private static void DrawBackground(Transform transform, Rect rect)
        {
            bool hasChildren = transform.childCount > 0;

            // For each level from the root down, whether its line continues below this row.
            var continues = new List<bool>();
            for (Transform child = transform; child.parent; child = child.parent)
                continues.Insert(0, !IsLastChild(child));

            int margin = hasChildren ? 14 : 2;
            int indent = IndentWidth * continues.Count + 34;
            var lineRect = new Rect(rect.x - indent, rect.y, indent - margin, rect.height);

            if (Settings.RowColoringActive && Event.current.type == EventType.Repaint)
            {
                var row = new Rect(lineRect.x + 5, lineRect.y, lineRect.width + rect.width + margin + 12, lineRect.height);
                bool odd = row.y % 32 > 15;
                if (odd && Settings.rowColoringOddEnabled) EditorGUI.DrawRect(row, Settings.rowOddColor);
                if (!odd && Settings.rowColoringEvenEnabled) EditorGUI.DrawRect(row, Settings.rowEvenColor);
            }

            if (!transform.parent || !Settings.guideLinesEnabled) return;

            Handles.color = Settings.guideLinesColor;
            GUI.BeginClip(lineRect);

            float right = indent - margin;
            float corner = right - (hasChildren ? 0 : 12) - 8;
            float middle = rect.height / 2;
            DrawLine(right, middle, corner, middle);
            if (IsLastChild(transform)) DrawLine(corner, middle, corner, 0);

            for (int i = 0; i < continues.Count; i++)
            {
                if (!continues[i]) continue;
                float x = lineRect.x + IndentWidth * i;
                DrawLine(x, 0, x, rect.height);
            }

            GUI.EndClip();
        }

        private static bool IsLastChild(Transform transform) =>
            transform.GetSiblingIndex() == transform.parent.childCount - 1;

        private static void DrawLine(float x1, float y1, float x2, float y2) =>
            Handles.DrawAAPolyLine(1, 2, new Vector3(x1, y1), new Vector3(x2, y2));

        private static void DrawIcons(GameObject gameObject, Rect free)
        {
            var iconRect = new Rect(free.xMax - IconWidth, free.y, IconWidth, free.height);
            float available = free.width;
            int count = 0;
            bool drewDots = false;

            // Icons go from right to left. When they would cover the name, the setting decides whether
            // they are still drawn or replaced by dots.
            bool TakeIconSlot(out bool fill)
            {
                count++;
                bool overlaps = available < IconWidth;
                bool draw = Settings.alwaysShowIcons || available >= IconWidth * 2;
                fill = draw && Settings.colorsEnabled && Settings.iconBackgroundColorEnabled
                    && (overlaps || !Settings.iconBackgroundOverlapOnly);
                available -= IconWidth;
                if (!draw && !drewDots)
                {
                    drewDots = true;
                    GUI.Label(iconRect, "...", EditorStyles.centeredGreyMiniLabel);
                }

                return draw;
            }

            if (Settings.showGameObjectIcon && TakeIconSlot(out bool background))
            {
                DrawGameObjectIcon(iconRect, gameObject, background);
                iconRect.x -= IconWidth;
            }

            Component[] components = gameObject.GetComponents<Component>();
            for (int i = 0; i < components.Length; i++)
            {
                Component component = components[i];
                if (component != null && !IsShown(component, i == 0)) continue;
                if (!TakeIconSlot(out bool fillComponent)) continue;

                DrawComponentIcon(iconRect, component, fillComponent);
                if (Settings.enableContextClick && Clicked(iconRect, 1))
                    showContextMenu?.Invoke(null, new object[] { iconRect, new Object[] { component }, 0 });
                iconRect.x -= IconWidth;
            }

            iconColumns = Mathf.Max(iconColumns, count);
        }

        private static bool IsShown(Component component, bool isTransform)
        {
            if (isTransform && !Settings.showTransformIcon) return false;
            if (!isTransform && !Settings.showNonBehaviourIcons
                && !(component is Behaviour || component is Renderer || component is Collider)) return false;

            string typeName = component.GetType().Name;
            return Settings.hiddenIconTypes.All(hidden => hidden.Value != typeName);
        }

        private static void DrawGameObjectIcon(Rect rect, GameObject gameObject, bool background)
        {
            if (ToggleRequested(rect, gameObject, gameObject.activeSelf))
            {
                Undo.RecordObject(gameObject, "[H+] Toggle GameObject");
                gameObject.SetActive(dragState);
                EditorUtility.SetDirty(gameObject);
            }

            DrawIcon(rect, ComponentIcons.ForGameObject(gameObject), !gameObject.activeSelf, background);
        }

        private static void DrawComponentIcon(Rect rect, Component component, bool background)
        {
            bool enabled = true;
            if (component is Behaviour || component is Renderer || component is Collider)
            {
                if (ToggleRequested(rect, component, IsEnabled(component)))
                {
                    Undo.RecordObject(component, "[H+] Toggle Component");
                    EditorUtility.SetObjectEnabled(component, dragState);
                    EditorUtility.SetDirty(component);
                }

                enabled = IsEnabled(component);
            }

            DrawIcon(rect, ComponentIcons.ForComponent(component), !enabled, background);
        }

        private static bool IsEnabled(Component component) => EditorUtility.GetObjectEnabled(component) != 0;

        /// <summary>
        /// Whether a click on the icon, or a drag that started on another one, should change the target
        /// to <see cref="dragState"/>.
        /// </summary>
        private static bool ToggleRequested(Rect rect, Object target, bool active)
        {
            if (Clicked(rect, 0))
            {
                dragToggled.Clear();
                dragState = !active;
                if (Settings.enableDragToggle) GUIUtility.hotControl = dragControl;
            }
            else if (GUIUtility.hotControl != dragControl || Event.current.type == EventType.Layout
                || !rect.Contains(Event.current.mousePosition)) return false;

            return dragToggled.Add(target) && active != dragState;
        }

        private static void DrawIcon(Rect rect, GUIContent icon, bool faded, bool background)
        {
            using (new GUIColorScope(GUIColorScope.ColoringType.All, faded, Settings.iconFadedTintColor, Settings.iconTintColor))
            {
                if (background) EditorGUI.DrawRect(rect, Settings.iconBackgroundColor);
                GUI.Label(rect, icon);
                if (Settings.linkCursorOnHover) SharedEditorUtils.AddLinkCursor(rect);
            }
        }

        internal static bool Clicked(Rect rect, int button)
        {
            Event current = Event.current;
            if (current.type != EventType.MouseDown || current.button != button || !rect.Contains(current.mousePosition))
                return false;
            current.Use();
            return true;
        }
    }
}
