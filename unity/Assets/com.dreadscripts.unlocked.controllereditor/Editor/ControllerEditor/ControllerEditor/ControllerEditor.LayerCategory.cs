// Reconstructed from: reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/ControllerEditor.cs
//
//   GetLayerCategoryTags(AnimatorControllerLayer) -> GetCategoryTags, line 16221
//   RebuildLayerCategories()                      -> BuildLayerTree, line 15970
//   GetCategoryBaseName()                         -> dissolved into EditorSettings.Instance reads, line 15307
//   GetCategoryDelimiter()                        -> dissolved into EditorSettings.Instance reads, line 15353
//
// Line numbers are relative to the decompiled snapshot audited on 2026-12-27; the member names are
// the durable reference.
//
// DELIBERATE DEVIATION
// BuildLayerTree covers only the tree construction and sorting, export lines 15985-16037. It takes
// the layers and mode as arguments and returns the root. The name and tag branches, the DUMMY
// segment, the ordinal sorts, the optional layer sort and moving the base category last all match.
// In tag view a layer without a state machine goes to the base category. The export passes it to
// GetSystemTags, which dereferences the state machine.
//
// NOTES
// HarmonyPatchManager.Graph.LayerPanel owns the rest of RebuildLayerCategories, the breadcrumb row
// (RestartMapper, line 16059) and the list setup (AddMapper, line 16125). It rebuilds when
// LayerTreeChanged reports a change, instead of after each edit, and restores the open category with
// FindNode, falling back to the root as the export does. RefreshCategoryNames (line 16048) is
// evaluated when LayerMenu opens. LayerTreeChanged compares the delimiter, base name, sort flag, layer
// names and state machines, and in tag view the dirty count of each machine. That covers every edit
// after which the export rebuilds.
//
// Open difference with no recorded reason: line 16045 gives the category list keyboard focus on every
// rebuild, so F2, Delete and type-ahead work right after a view change or a sort toggle. LayerPanel
// restores focus only after a rename, so a row must be clicked first. The list has a permanent control
// id from its constructor (Unity 2022.3 ReorderableList.InitList), so the shipped call takes effect.
// The export also catches and logs exceptions from the tree build. The guard for a missing state
// machine removes the one throw found in it.
//
// Historical port notes and mappings are archived at Git revision 306bc36.
//
// Audit status: PARTIAL -- GetCategoryTags was compared with lines 16221-16232, BuildLayerTree with
// lines 15985-16037 and LayerPathNode with lines 3025-3162 (2026-12-28). They match apart from the
// missing state machine case. RebuildLayerCategories, RestartMapper and AddMapper were compared with
// LayerPanel. Only the keyboard focus difference is open. Whether GetDirtyCount changes on Undo is
// decided in native code; the export does not rebuild on Undo.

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
