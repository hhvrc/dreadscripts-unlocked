// Reconstructed from: reverse-engineering/packages/com.dreadscripts.hierarchyplus/Editor/HierarchyPlus.cs
//
//   OnHierarchyItemGUI -> the label part in Draw, line 280
//   UseRectEnd -> TakeEnd, line 559
//   RightClicked -> Clicked, line 764, in HierarchyRows.cs
//
// Line numbers are relative to the copy of the source in this repository.
//
// DELIBERATE DEVIATION
// The layer menu includes layer 31. The original stops at 30.
//
// NOTES
// The 1.0.2 assembly has no labels.
//
// LICENCE
// GPL-3.0-only, as the original. See LICENSE in this package.
//
// Audit status: VERIFIED -- compared with the VRLabs source on 2026-12-28. Sizes, colors, conditions and
// undo names match.

using System;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;
using DreadScripts.Common;

namespace DreadScripts.HierarchyPlus
{
    /// <summary>Draws a GameObject's layer and tag. Right-clicking one opens a menu to change it.</summary>
    internal static class HierarchyLabels
    {
        private const int MinWidth = 10;
        private const int Gap = 18;

        private static readonly Color backgroundColor = new Color(0, 0, 0, 0.4f);
        private static readonly Color textColor = new Color(0.7f, 0.7f, 0.7f);

        /// <param name="free">The space between the name and the icons.</param>
        internal static void Draw(GameObject gameObject, Rect free)
        {
            HierarchySettings settings = HierarchySettings.Instance;

            // The layer keeps its space when it is hidden, so the tags stay lined up.
            Rect layerRect = TakeEnd(ref free, settings.layerLabelWidth.Value);
            int layer = gameObject.layer;
            if (settings.layerLabelEnabled && (settings.displayDefaultLayerLabel || layer != 0))
            {
                string name = LayerMask.LayerToName(layer);
                DrawLabel(layerRect, settings.displayLayerIndex ? $"{layer}: {name}" : name, () => ShowLayerMenu(gameObject));
            }

            TakeEnd(ref free, Gap);
            Rect tagRect = TakeEnd(ref free, settings.tagLabelWidth.Value);
            if (settings.tagLabelEnabled && (settings.displayUntaggedLabel || !gameObject.CompareTag("Untagged")))
                DrawLabel(tagRect, gameObject.tag, () => ShowTagMenu(gameObject));
        }

        /// <summary>Cuts a piece off the right end. The piece is narrower when there isn't enough space.</summary>
        private static Rect TakeEnd(ref Rect rect, float width)
        {
            float taken = Mathf.Clamp(width, 0, Mathf.Max(0, rect.width));
            var end = new Rect(rect.xMax - taken, rect.y, taken, rect.height);
            rect.width -= width;
            return end;
        }

        private static void DrawLabel(Rect rect, string text, Action showMenu)
        {
            if (rect.width <= MinWidth) return;

            using (new GUIColorScope(GUIColorScope.ColoringType.BG, backgroundColor))
            using (new GUIColorScope(GUIColorScope.ColoringType.FG, textColor))
                GUI.Label(rect, text, HierarchyStyles.Styles.assetLabel);

            if (HierarchySettings.Instance.enableLabelContextClick && HierarchyRows.Clicked(rect, 1)) showMenu();
        }

        private static void ShowLayerMenu(GameObject gameObject)
        {
            var menu = new GenericMenu();
            for (int i = 0; i < 32; i++)
            {
                int layer = i;
                string name = LayerMask.LayerToName(layer);
                if (!string.IsNullOrEmpty(name))
                    menu.AddItem(new GUIContent($"{layer}: {name}"), gameObject.layer == layer,
                        () => Change(gameObject, "Change Layer", () => gameObject.layer = layer));
            }

            menu.ShowAsContext();
        }

        private static void ShowTagMenu(GameObject gameObject)
        {
            var menu = new GenericMenu();
            foreach (string tag in InternalEditorUtility.tags)
                if (!string.IsNullOrEmpty(tag))
                    menu.AddItem(new GUIContent(tag), gameObject.CompareTag(tag),
                        () => Change(gameObject, "Change Tag", () => gameObject.tag = tag));
            menu.ShowAsContext();
        }

        private static void Change(GameObject gameObject, string undoName, Action change)
        {
            if (!gameObject) return;
            Undo.RecordObject(gameObject, undoName);
            change();
            EditorUtility.SetDirty(gameObject);
        }
    }
}
