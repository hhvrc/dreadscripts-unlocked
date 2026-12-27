// Reconstructed from: reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/ControllerEditor.cs
// Historical port notes and mappings are archived at Git revision 306bc36.
// Audit status: UNAUDITED -- recheck against the export before verifying.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;

namespace DreadScripts.ControllerEditor
{
    internal partial class ControllerEditor : EditorWindow
    {
        #region Category tree

        /// <summary>
        /// The category tags written on a layer by this tool -- its system tags of the form
        /// <c>_category:Name</c>, with the prefix stripped.
        /// </summary>
        /// <remarks>
        /// A layer may carry several, which is why the tag view can file one layer under more than
        /// one category. A layer carrying none is filed under <see cref="EditorSettings.Instance.categoryBaseName.Value"/>.
        /// </remarks>
        private static IEnumerable<string> GetCategoryTags(UnityEditor.Animations.AnimatorControllerLayer layer)
        {
            foreach (string tag in layer.GetSystemTags())
            {
                Match match = Regex.Match(tag, "^_category:(.+)$");
                if (match.Success)
                {
                    yield return match.Groups[1].Value;
                }
            }
        }

        /// <summary>Builds a category tree for the supplied layers and grouping mode. Sorts subcategories before the base category and optionally sorts layers by name.</summary>
        internal static LayerPathNode BuildLayerTree(UnityEditor.Animations.AnimatorControllerLayer[] layers, LayerViewViewType mode)
        {
            var root = new LayerPathNode("Root", "Root", EditorSettings.Instance.categoryDelimiter.Value, EditorSettings.Instance.categoryBaseName.Value);

            if (mode == LayerViewViewType.CategoryByName)
            {
                for (int i = 0; i < layers.Length; i++)
                {
                    UnityEditor.Animations.AnimatorControllerLayer layer = layers[i];
                    root.AddLayer(layer.name, layer, i);
                }
            }
            else if (mode == LayerViewViewType.CategoryByTag)
            {
                for (int i = 0; i < layers.Length; i++)
                {
                    UnityEditor.Animations.AnimatorControllerLayer layer = layers[i];
                    string[] tags = layer.stateMachine ? GetCategoryTags(layer).ToArray() : Array.Empty<string>();
                    if (tags.Any())
                    {
                        foreach (string tag in tags)
                        {
                            // The last segment of a path names the layer rather than a category,
                            // so the tag needs a throwaway segment after it to become a folder.
                            root.AddLayer(tag + EditorSettings.Instance.categoryDelimiter.Value + "DUMMY", layer, i);
                        }
                    }
                    else
                    {
                        root.AddLayer(EditorSettings.Instance.categoryBaseName.Value, layer, i);
                    }
                }
            }

            Stack<LayerPathNode> pending = new Stack<LayerPathNode>();
            pending.Push(root);
            while (pending.Count > 0)
            {
                LayerPathNode node = pending.Pop();
                foreach (LayerPathNode child in node.children)
                {
                    pending.Push(child);
                }

                node.children.Sort((c1, c2) => string.Compare(c1.name, c2.name, StringComparison.Ordinal));
                if (EditorSettings.Instance.sortCategoryViewLayers)
                {
                    node.layers.Sort((l1, l2) => string.Compare(l1.layer.name, l2.layer.name, StringComparison.Ordinal));
                }

                // The base category is sorted like any other child and then moved to the end, so
                // a category's own layers always read below its sub-categories.
                LayerPathNode baseCategory = node.baseCategoryNode;
                if (baseCategory != null)
                {
                    node.children.Remove(baseCategory);
                    node.children.Add(baseCategory);
                }
            }
            return root;
        }

        #endregion

    }
}
