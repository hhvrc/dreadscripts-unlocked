// Reconstructed from: reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/ControllerEditor.cs
//
//   LayerPathNode             -> LayerPathNode, lines 3020-3157
//     name       -> unchanged
//     depth      -> unchanged
//     fullPath   -> unchanged
//     children   -> unchanged
//     layers     -> unchanged
//     baseCategoryNode -> unchanged
//   CategoryPath()            -> CategoryPath (restored to a property; see NOTES), line 3035
//   .ctor(v, result, dirPtr)  -> LayerPathNode(name, fullPath, categoryDelimiter, baseCategoryName, depth), line 3040
//   AddLayer(key, selection, positionc) -> AddLayer(path, layer, layerIndex), line 3047
//   AddEntry(res)             -> AddEntry(entry),                      line 3072
//   FindClosest(info)         -> FindClosest(path),                    line 3080
//   FindNode(def)             -> FindNode(path),                       line 3097
//   GetOrCreateBaseCategory() -> GetOrCreateBaseCategory,              line 3114
//   WalkPath(param, selection, isres) -> WalkPath(path, action, includeSelf), line 3128
//   StripRootPrefix(item)     -> StripRootPrefix(path) (now an instance method), line 3153
//
// Line numbers are relative to the decompiled snapshot at the time of the port;
// the member names are the durable reference.
//
// NOTES
// The ported region is the `private class LayerPathNode` nested in the static ControllerEditor
// class. It is lifted out of ControllerEditor to a top-level internal type, following the
// convention already used for PhysBoneEditor.
//
// CategoryPath carried [SpecialName] in the decompiled output with no arguments and no return-value
// side effects, which is how ILSpy renders a property getter whose `get_` prefix the deobfuscator
// has already stripped. It is restored here as a property; the outer class's call sites read it as
// `node.CategoryPath()`, so a property is what the original source had.
//
// SplitPath is new. It stands in for the outer class's static SplitCategoryPath (decompiled line
// 16120, `task.Split(EditorUtils.Args<string>(GetCategoryDelimiter()), StringSplitOptions.None)`).
// Its empty-delimiter guard returns the whole path as one segment, which is also what string.Split
// does with an empty separator, so the guard changes nothing.
//
// DELIBERATE DEVIATION
// 1. The delimiter and base-category name are constructor arguments stored per node. The shipped
//    class reads EditorSettings live on every call through the outer class's GetCategoryDelimiter
//    (15353) and GetCategoryBaseName (15307). The root snapshots both and children inherit them.
//    Both port-side constructors of a root were checked: ControllerEditor.BuildLayerTree builds a
//    fresh root from current settings on each call, and HarmonyPatchManager.LayerTreeChanged
//    rebuilds the cached tree when either setting changes, so a stale snapshot is not reachable.
// 2. AddLayer recurses when the remainder is not null-or-whitespace. The shipped test for the
//    terminal branch is `text2.IsNullOrEmpty()` (3065) while the node is only created when the
//    remainder is not whitespace (3060), so a whitespace-only remainder with no existing node
//    dereferences null at 3074. Here that path files the layer in the base category instead.
// 3. WalkPath splits on the configured delimiter. The shipped body splits on a literal '/' (3143)
//    although every caller passes a CategoryPath joined with the configured delimiter (16062), so
//    with any other delimiter it visited only the deepest node. Identical for the default "/".
// 4. StripRootPrefix is a plain prefix test. The shipped regex is
//    "^Root" + Regex.Escape(delimiter) + "?" (3160), whose `?` binds to the last character only,
//    so a multi-character delimiter left the root's own path as "Root" instead of "". Identical
//    for any single-character delimiter.
//
// Audit status: VERIFIED -- all six fields and all nine members diffed statement by statement
// against decompiled lines 3025-3162 of the current snapshot, with the three outer-class helpers
// they call (15307, 15353, 16120) and the IsNullOrEmpty/IsNullOrWhiteSpace string extensions
// (EditorUtils.cs 2480, 2485). AddEntry, FindClosest, FindNode and GetOrCreateBaseCategory are
// statement-equivalent. The four differences are the ones listed under DELIBERATE DEVIATION and
// none changes behaviour at the default "/" delimiter with a non-blank path. Callers compared on
// both sides: decompiled 15633-15634, 15803-15817, 15984-16031 and 16062-16108 against
// ControllerEditor.LayerCategory.cs and HarmonyPatchManager.Graph.cs lines 298-338. All cited
// line numbers land on the named member. Not run in Unity.

using System;
using System.Collections.Generic;
using System.Linq;

using UnityEditor.Animations;

namespace DreadScripts.ControllerEditor
{
    /// <summary>
    /// One folder in the category view's layer tree: the layers filed directly under it, and the
    /// sub-categories below it.
    /// </summary>
    /// <remarks>
    /// A tree is built by feeding every layer of the controller to <see cref="AddLayer"/> on a root
    /// node named <c>"Root"</c>. The path handed in is either the layer's own name (for
    /// <see cref="LayerViewViewType.CategoryByName"/>, so <c>"Locomotion/Idle"</c> files the layer
    /// under <c>Locomotion</c>) or a tag followed by a dummy trailing segment (for
    /// <see cref="LayerViewViewType.CategoryByTag"/>).
    ///
    /// The last segment of a path is always treated as the layer's own name rather than as a
    /// category, which is why the tag view has to append a throwaway <c>"/DUMMY"</c> segment to make
    /// the tag itself become a folder.
    ///
    /// <see cref="layers"/> is cumulative rather than exclusive: a node lists every layer beneath it
    /// at any depth, not just those filed directly under it, because <see cref="AddLayer"/> records
    /// the entry on each node it descends through.
    /// </remarks>
    internal class LayerPathNode
    {
        /// <summary>This category's own name, without any of its ancestors.</summary>
        internal readonly string name;

        /// <summary>Distance from the root node, which is zero.</summary>
        internal readonly int depth;

        /// <summary>Delimiter-joined path from the root node inclusive, so it begins with <c>"Root"</c>.</summary>
        internal readonly string fullPath;

        internal readonly List<LayerPathNode> children = new List<LayerPathNode>();

        /// <summary>Every layer at or below this node, in the order it was added.</summary>
        internal readonly List<LayerIndexEntry> layers = new List<LayerIndexEntry>();

        /// <summary>
        /// The child category that collects layers filed directly under this node rather than under
        /// one of its sub-categories. Created lazily by <see cref="GetOrCreateBaseCategory"/>.
        /// </summary>
        internal LayerPathNode baseCategoryNode;

        /// <summary>The configured separator between category names, from the tool's settings.</summary>
        private readonly string categoryDelimiter;

        /// <summary>The configured display name of the uncategorised bucket, from the tool's settings.</summary>
        private readonly string baseCategoryName;

        /// <summary><see cref="fullPath"/> with the leading <c>"Root"</c> removed, for display.</summary>
        internal string CategoryPath
        {
            get
            {
                return StripRootPrefix(fullPath);
            }
        }

        internal LayerPathNode(string name, string fullPath, string categoryDelimiter, string baseCategoryName, int depth = 0)
        {
            this.name = name;
            this.depth = depth;
            this.fullPath = fullPath;
            this.categoryDelimiter = categoryDelimiter;
            this.baseCategoryName = baseCategoryName;
        }

        /// <summary>
        /// Files a layer under <paramref name="path"/>, creating the intermediate categories it names,
        /// and returns the node the layer's own segment resolved to.
        /// </summary>
        /// <remarks>
        /// The final segment names the layer, not a category, so it is never turned into a folder:
        /// once the remainder of the path is empty the layer lands in this node's base category
        /// instead. The one exception is a final segment that happens to match a category that
        /// already exists, in which case the layer is recorded both on that category and on the base
        /// category — a layer named <c>"A"</c> added after <c>"A/B"</c> shows up in both places.
        ///
        /// Uses the configured separator, including multi-character separators.
        /// </remarks>
        internal LayerPathNode AddLayer(string path, AnimatorControllerLayer layer, int layerIndex)
        {
            LayerIndexEntry entry = new LayerIndexEntry(layer, layerIndex);
            AddEntry(entry);

            string[] segments = SplitPath(path);
            string head = segments[0];
            string remainder = string.Join(categoryDelimiter, segments, 1, segments.Length - 1);

            LayerPathNode node = FindNode(head);
            if (node == null && !string.IsNullOrWhiteSpace(remainder))
            {
                node = new LayerPathNode(head, fullPath + categoryDelimiter + head, categoryDelimiter, baseCategoryName, depth + 1);
                children.Add(node);
            }

            if (!string.IsNullOrWhiteSpace(remainder))
            {
                return node.AddLayer(remainder, layer, layerIndex);
            }

            node?.AddEntry(entry);
            if (node != GetOrCreateBaseCategory())
            {
                GetOrCreateBaseCategory().AddEntry(entry);
            }

            return node;
        }

        /// <summary>Records a layer on this node unless one with the same controller index is already there.</summary>
        internal void AddEntry(LayerIndexEntry entry)
        {
            if (layers.All(l => l.layerIndex != entry.layerIndex))
            {
                layers.Add(entry);
            }
        }

        /// <summary>
        /// Walks as far down <paramref name="path"/> as categories actually exist and returns the
        /// deepest node reached, which is this node when the very first segment does not match.
        /// </summary>
        /// <remarks>
        /// Used to keep a selection anchored when the tree is rebuilt: a category that has since
        /// disappeared resolves to its nearest surviving ancestor rather than to nothing.
        /// </remarks>
        internal LayerPathNode FindClosest(string path)
        {
            string[] segments = SplitPath(path);
            LayerPathNode current = this;
            foreach (string segment in segments)
            {
                LayerPathNode next = current.FindNode(segment);
                if (next == null)
                {
                    break;
                }

                current = next;
            }

            return current;
        }

        /// <summary>
        /// Resolves a delimiter-separated path below this node, or null if any segment is missing.
        /// </summary>
        internal LayerPathNode FindNode(string path)
        {
            string[] segments = SplitPath(path);
            string head = segments[0];
            string remainder = segments.Length > 1 ? string.Join(categoryDelimiter, segments, 1, segments.Length - 1) : "";

            LayerPathNode child = children.FirstOrDefault(c => c.name == head);
            if (child == null)
            {
                return null;
            }

            if (!string.IsNullOrEmpty(remainder))
            {
                return child.FindNode(remainder);
            }

            return child;
        }

        /// <summary>
        /// The child category that holds this node's own layers, created on first use.
        /// </summary>
        /// <remarks>
        /// The lookup by name runs before the field is trusted to be unset, so a base category that
        /// was created by an earlier <see cref="AddLayer"/> as an ordinary child — which happens when
        /// a layer is literally named after the configured base-category name — is adopted rather
        /// than duplicated.
        /// </remarks>
        internal LayerPathNode GetOrCreateBaseCategory()
        {
            if (baseCategoryNode != null)
            {
                return baseCategoryNode;
            }

            baseCategoryNode = FindNode(baseCategoryName);
            if (baseCategoryNode == null)
            {
                baseCategoryNode = new LayerPathNode(baseCategoryName, fullPath + categoryDelimiter + baseCategoryName, categoryDelimiter, baseCategoryName, depth + 1);
                children.Add(baseCategoryNode);
            }

            return baseCategoryNode;
        }

        /// <summary>
        /// Invokes <paramref name="action"/> on each node along <paramref name="path"/>, stopping at
        /// the first segment that does not exist.
        /// </summary>
        /// <param name="includeSelf">Whether this node is visited before descending.</param>
        /// <remarks>
        /// Uses the configured separator, including multi-character separators.
        /// </remarks>
        internal void WalkPath(string path, Action<LayerPathNode> action, bool includeSelf = true)
        {
            if (includeSelf)
            {
                action(this);
            }

            if (string.IsNullOrEmpty(path))
            {
                return;
            }

            string[] segments = SplitPath(path);
            LayerPathNode current = this;
            foreach (string segment in segments)
            {
                current = current.FindNode(segment);
                if (current == null)
                {
                    break;
                }

                action(current);
            }
        }

        private string[] SplitPath(string path)
        {
            return string.IsNullOrEmpty(categoryDelimiter) ? new[] { path } : path.Split(new[] { categoryDelimiter }, StringSplitOptions.None);
        }

        /// <summary>
        /// Drops the leading <c>"Root"</c>, and the delimiter after it, from a full path.
        /// </summary>
        /// <remarks>
        /// Uses the configured separator, including multi-character separators.
        /// </remarks>
        private string StripRootPrefix(string path)
        {
            if (path == "Root") return "";
            string prefix = "Root" + categoryDelimiter;
            return path.StartsWith(prefix, System.StringComparison.Ordinal) ? path.Substring(prefix.Length) : path;
        }
    }
}
