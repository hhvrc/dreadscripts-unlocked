using System;
using System.Linq;
using HarmonyLib;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace DreadScripts.ControllerEditor
{
    internal partial class ControllerEditor
    {
        internal static void DrawCompactLayer(Rect rect, AnimatorController controller, int index, AnimatorControllerLayer layer)
        {
            if (EditorSettings.Instance.displayLayerIndex)
            {
                var gutter = new Rect(rect.x, rect.y, 18, rect.height);
                EditorGUI.DrawRect(gutter, EditorGUIUtility.isProSkin ? new Color(.2f, .2f, .2f) : new Color(.78f, .78f, .78f));
                GUI.Label(gutter, new GUIContent(index.ToString(), "Layer index (zero-based)"), EditorUtils.styles.noteCenter);
            }
            rect.xMin += 20;
            var gear = new Rect(rect.xMax - 20, rect.y, 20, rect.height);
            showAtPositionMethod ??= AccessTools.Method(Type.GetType(
                "UnityEditor.Graphs.LayerSettingsWindow, UnityEditor.Graphs"), "ShowAtPosition");
            if (showAtPositionMethod != null && GUI.Button(gear, EditorUtils.contents.settingsGear, EditorUtils.styles.paddedBox) &&
                (bool)showAtPositionMethod.Invoke(null, new object[] { gear, layer, index, controller }))
                GUIUtility.ExitGUI();
            rect.xMax = gear.x;
            void Badge(string label, string tip)
            {
                float width = EditorStyles.miniBoldLabel.CalcSize(new GUIContent(label)).x + 3;
                if (rect.width < width + 30) return;
                rect.xMax -= width;
                GUI.Label(new Rect(rect.xMax, rect.y, width, rect.height), new GUIContent(label, tip), EditorStyles.miniBoldLabel);
            }
            if (layer.syncedLayerIndex >= 0) Badge(layer.syncedLayerAffectsTiming ? "S+T" : "S", "Synced layer");
            if (layer.iKPass) Badge("IK", "IK pass");
            if (layer.blendingMode == AnimatorLayerBlendingMode.Additive) Badge("A", "Additive blending");
            if (layer.avatarMask) Badge("M", layer.avatarMask.name);
            float weight = index == 0 ? 1 : layer.defaultWeight;
            if (weight > 0 && weight < 1) Badge(weight.ToString("F2"), "Default layer weight");
            using (new EditorGUI.DisabledScope(weight == 0))
                GUI.Label(rect, new GUIContent(layer.name, layer.name));
        }

        private bool browseLayers;
        private LayerViewViewType browseMode;
        private string layerFilter = "";
        private string categoryFilter = "";

        internal static string[] LayerCategories(AnimatorControllerLayer layer, bool tags)
        {
            if (tags)
                return layer.stateMachine ? GetCategoryTags(layer).Distinct().DefaultIfEmpty(BaseCategoryName).ToArray()
                    : new[] { BaseCategoryName };
            int split = string.IsNullOrEmpty(CategoryDelimiter) ? -1 :
                layer.name.LastIndexOf(CategoryDelimiter, StringComparison.Ordinal);
            return new[] { split > 0 ? layer.name.Substring(0, split) : BaseCategoryName };
        }

        internal static string[] CategoryPaths(AnimatorControllerLayer[] layers, bool tags)
        {
            var paths = new System.Collections.Generic.HashSet<string>();
            string delimiter = CategoryDelimiter;
            foreach (var layer in layers)
            foreach (string path in LayerCategories(layer, tags))
            {
                paths.Add(path);
                if (string.IsNullOrEmpty(delimiter)) continue;
                for (int i = path.IndexOf(delimiter, StringComparison.Ordinal); i >= 0;
                     i = path.IndexOf(delimiter, i + delimiter.Length, StringComparison.Ordinal))
                    if (i > 0) paths.Add(path.Substring(0, i));
            }
            return paths.OrderBy(path => path, StringComparer.OrdinalIgnoreCase).ToArray();
        }

        internal static bool InCategory(string path, string category) =>
            string.IsNullOrEmpty(category) || path == category ||
            (!string.IsNullOrEmpty(CategoryDelimiter) &&
             path.StartsWith(category + CategoryDelimiter, StringComparison.Ordinal));

        internal static string PickCategory(string current, string[] paths)
        {
            var labels = new[] { "All categories" }.Concat(paths.Select(p => p.Replace("/", " › "))).ToArray();
            int index = EditorGUILayout.Popup(Array.IndexOf(paths, current) + 1, labels);
            return index > 0 ? paths[index - 1] : null;
        }

        internal static void FileNewLayer(AnimatorController controller, AnimatorControllerLayer layer,
            string category, bool tags)
        {
            if (string.IsNullOrEmpty(category) || category == BaseCategoryName) return;
            if (tags)
                layer.AddTag("_category:" + category);
            else if (!string.IsNullOrEmpty(CategoryDelimiter))
                layer.name = controller.MakeUniqueLayerName(category + CategoryDelimiter + "New Layer");
        }

        private void DrawLayerBrowser()
        {
            var layers = ActiveController.layers;
            browseLayers = EditorGUILayout.Foldout(browseLayers, $"Layers ({layers.Length})", true);
            if (!browseLayers) return;
            if (GUILayout.Button("Add layers from template…")) ShowLayerTemplates(ActiveController);
            var s = EditorSettings.Instance;
            using (new EditorGUILayout.HorizontalScope())
            {
                layerFilter = EditorGUILayout.TextField(layerFilter, EditorStyles.toolbarSearchField);
                if (s.displayCategoryView)
                    browseMode = (LayerViewViewType)EditorGUILayout.EnumPopup(browseMode, GUILayout.Width(135));
                s.sortCategoryViewLayers.value = GUILayout.Toggle(s.sortCategoryViewLayers, "A–Z", EditorStyles.miniButton);
                if (s.displayLayerCompactView)
                    s.layerCompactView.value = GUILayout.Toggle(s.layerCompactView, "Compact", EditorStyles.miniButton);
            }
            var mode = s.displayCategoryView ? browseMode : LayerViewViewType.DefaultView;
            var entries = layers.Select((layer, index) => new LayerIndexEntry(layer, index))
                .Where(e => e.layer.name.IndexOf(layerFilter, StringComparison.OrdinalIgnoreCase) >= 0);
            if (mode != LayerViewViewType.DefaultView)
            {
                string[] Categories(AnimatorControllerLayer layer) => LayerCategories(layer, mode == LayerViewViewType.CategoryByTag);
                categoryFilter = PickCategory(categoryFilter, CategoryPaths(layers, mode == LayerViewViewType.CategoryByTag));
                if (categoryFilter != null)
                    entries = entries.Where(e => Categories(e.layer).Any(path => InCategory(path, categoryFilter)));
            }
            if (mode != LayerViewViewType.DefaultView && s.sortCategoryViewLayers)
                entries = entries.OrderBy(e => e.layer.name, StringComparer.Ordinal);
            categoryLayerScroll = EditorGUILayout.BeginScrollView(categoryLayerScroll, GUILayout.MaxHeight(260));
            foreach (var entry in entries)
            {
                var layer = entry.layer;
                string label = (s.displayLayerIndex ? entry.layerIndex + "   " : "") + layer.name;
                if (!s.layerCompactView && layer.stateMachine) label += "\n" + string.Join(", ", layer.GetUserTags());
                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button(label, EditorStyles.miniButton, GUILayout.Height(LayerListElementHeight)))
                    {
                        var tool = AnimatorGraphReflection.GraphAccessors.Tool;
                        if (tool)
                        {
                            AccessTools.Property(tool.GetType(), "selectedLayerIndex").SetValue(tool, entry.layerIndex);
                            tool.Repaint();
                            OnSelectionChange();
                        }
                    }
                    if (GUILayout.Button("⋮", EditorStyles.miniButton, GUILayout.Width(20)))
                        LayerMenu(ActiveController, entry.layerIndex);
                    using (new EditorGUI.DisabledScope(entry.layerIndex == 0))
                    {
                        EditorGUI.BeginChangeCheck();
                        float weight = EditorGUILayout.Slider(entry.layerIndex == 0 ? 1 : layer.defaultWeight, 0, 1, GUILayout.Width(115));
                        if (EditorGUI.EndChangeCheck())
                        {
                            Undo.RecordObject(ActiveController, "Edit layer weight");
                            layer.defaultWeight = weight;
                            ActiveController.layers = layers;
                        }
                    }
                }
            }
            EditorGUILayout.EndScrollView();
        }
    }
}
