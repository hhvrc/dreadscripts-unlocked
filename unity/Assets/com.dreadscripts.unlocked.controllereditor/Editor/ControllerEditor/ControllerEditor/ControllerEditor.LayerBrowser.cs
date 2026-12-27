// Reconstructed from: reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/ControllerEditor.cs
// Audit status: UNAUDITED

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
        internal static void DrawLayerWarning(Rect rect, AnimatorControllerLayer layer)
        {
            float width = EditorStyles.label.CalcSize(new GUIContent(layer.name)).x;
            var icon = new Rect(Mathf.Min(rect.x + width, rect.xMax - 16), rect.y + (rect.height > 24 ? 6 : 2), 16, 14);
            GUI.Label(icon, new GUIContent(EditorUtils.contents.warning)
                { tooltip = "This layer has no state machine." });
        }

        private static float LayerWeight(object host, int index, AnimatorControllerLayer layer)
        {
            if (index == 0) return 1f;
            liveLinkProperty ??= AccessTools.Property(host.GetType(), "liveLink");
            if (liveLinkProperty?.GetValue(host) is true)
            {
                previewAnimatorField ??= AccessTools.Field(host.GetType(), "m_PreviewAnimator");
                if (previewAnimatorField?.GetValue(host) is Animator animator && animator &&
                    animator.isInitialized && index < animator.layerCount)
                    return animator.GetLayerWeight(index);
            }
            return layer.defaultWeight;
        }

        private static GUIStyle compactBadge;

        internal static void DrawCompactLayer(Rect rect, AnimatorController controller, int index, AnimatorControllerLayer layer, object host)
        {
            if (EditorSettings.Instance.displayLayerIndex)
            {
                var gutter = new Rect(rect.x, rect.y, 18, rect.height);
                EditorGUI.DrawRect(gutter, EditorGUIUtility.isProSkin ? new Color(.2f, .2f, .2f) : new Color(.78f, .78f, .78f));
                GUI.Label(gutter, new GUIContent(index.ToString(), "Layer index (zero-based)"), EditorUtils.styles.noteCenter);
            }
            rect.xMin += 20;
            var gear = new Rect(rect.xMax - 16, rect.y + 2, 16, rect.height);
            showAtPositionMethod ??= AccessTools.Method(Type.GetType(
                "UnityEditor.Graphs.LayerSettingsWindow, UnityEditor.Graphs"), "ShowAtPosition");
            if (showAtPositionMethod != null && GUI.Button(gear, EditorUtils.contents.settingsGear, EditorUtils.styles.paddedBox) &&
                showAtPositionMethod.Invoke(null, new object[] { gear, layer, index, controller }) is true)
                GUIUtility.ExitGUI();
            rect.xMax = gear.x;
            compactBadge ??= new GUIStyle(EditorStyles.miniBoldLabel)
            {
                margin = new RectOffset(), padding = new RectOffset(), alignment = TextAnchor.MiddleCenter
            };
            void Badge(string label, string tip, float width = 14)
            {
                if (rect.width < width + 30) return;
                rect.xMax -= width;
                GUI.Label(new Rect(rect.xMax, rect.y, width, rect.height), new GUIContent(label, tip), compactBadge);
            }
            if (layer.syncedLayerIndex >= 0)
            {
                bool timing = layer.syncedLayerAffectsTiming;
                Badge(timing ? "S+T" : "S", "Synced layer", timing ? 28 : 14);
            }
            if (layer.iKPass) Badge("IK", "IK pass");
            if (layer.blendingMode == AnimatorLayerBlendingMode.Additive) Badge("A", "Additive blending");
            if (layer.avatarMask) Badge("M", layer.avatarMask.name);
            float weight = LayerWeight(host, index, layer);
            if (weight > 0 && weight < 1 && rect.width >= 64)
            {
                rect.xMax -= 34;
                GUI.Label(new Rect(rect.xMax, rect.y - 1, 32, rect.height),
                    new GUIContent(weight.ToString("F2"), "Layer weight"), EditorUtils.styles.noteRight);
            }
            if (!layer.stateMachine && rect.width >= 16)
            {
                DrawLayerWarning(rect, layer);
                rect.xMax -= 16;
            }
            float tint = Mathf.Lerp(.5f, 1f, weight);
            using (new DreadScripts.Common.GUIColorScope(DreadScripts.Common.GUIColorScope.ColoringType.FG,
                weight < 1, new Color(tint, tint, tint)))
                GUI.Label(rect, new GUIContent(layer.name, layer.name));
        }

        private bool browseLayers;
        private LayerViewViewType browseMode;
        private string layerFilter = "";
        private string categoryFilter = "";

        internal static string[] LayerCategories(AnimatorControllerLayer layer, bool tags)
        {
            string baseName = EditorSettings.Instance.categoryBaseName.Value;
            if (tags)
                return layer.stateMachine ? GetCategoryTags(layer).Distinct().DefaultIfEmpty(baseName).ToArray()
                    : new[] { baseName };
            string delimiter = EditorSettings.Instance.categoryDelimiter.Value;
            int split = string.IsNullOrEmpty(delimiter) ? -1 : layer.name.LastIndexOf(delimiter, StringComparison.Ordinal);
            return new[] { split > 0 ? layer.name.Substring(0, split) : baseName };
        }

        /// <summary>Collects layer category paths and their ancestors, sorted without regard to case.</summary>
        internal static string[] CategoryPaths(AnimatorControllerLayer[] layers, bool tags)
        {
            var paths = new System.Collections.Generic.HashSet<string>();
            string delimiter = EditorSettings.Instance.categoryDelimiter.Value;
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
            (!string.IsNullOrEmpty(EditorSettings.Instance.categoryDelimiter.Value) &&
             path.StartsWith(category + EditorSettings.Instance.categoryDelimiter.Value, StringComparison.Ordinal));

        internal static string PickCategory(string current, string[] paths)
        {
            var labels = new[] { "All categories" }.Concat(paths.Select(p => p.Replace("/", " › "))).ToArray();
            int index = EditorGUILayout.Popup(Array.IndexOf(paths, current) + 1, labels);
            return index > 0 ? paths[index - 1] : null;
        }

        internal static void FileNewLayer(AnimatorController controller, AnimatorControllerLayer layer,
            string category, bool tags)
        {
            if (string.IsNullOrEmpty(category) || category == EditorSettings.Instance.categoryBaseName.Value) return;
            if (tags)
                layer.AddTag("_category:" + category);
            else if (!string.IsNullOrEmpty(EditorSettings.Instance.categoryDelimiter.Value))
                layer.name = controller.MakeUniqueLayerName(category + EditorSettings.Instance.categoryDelimiter.Value + "New Layer");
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
                bool tags = mode == LayerViewViewType.CategoryByTag;
                categoryFilter = PickCategory(categoryFilter, CategoryPaths(layers, tags));
                if (categoryFilter != null)
                    entries = entries.Where(e => LayerCategories(e.layer, tags).Any(path => InCategory(path, categoryFilter)));
                if (s.sortCategoryViewLayers)
                    entries = entries.OrderBy(e => e.layer.name, StringComparer.Ordinal);
            }
            categoryLayerScroll = EditorGUILayout.BeginScrollView(categoryLayerScroll, GUILayout.MaxHeight(260));
            foreach (var entry in entries)
            {
                var layer = entry.layer;
                string label = (s.displayLayerIndex ? entry.layerIndex + "   " : "") + layer.name;
                if (!s.layerCompactView && layer.stateMachine) label += "\n" + string.Join(", ", layer.GetUserTags());
                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button(label, EditorStyles.miniButton, GUILayout.Height(HarmonyPatchManager.CurrentLayerRowHeight)))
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
