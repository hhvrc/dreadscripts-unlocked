// Reconstructed from: reverse-engineering/export/ADOverhaul2022/DreadScripts/ADOverhaul/ADOEditorUtility.cs
//   reverse-engineering/export/ADOverhaul2019/DreadScripts/ADOverhaul/ADOEditorUtility.cs
//
//   MapTransforms -> same, line 2438
//   MapComponents -> same, line 2461
//
// Line numbers are relative to the decompiled snapshot at the time of the port; the member names
// are the durable reference.
//
// DELIBERATE DEVIATION
// MapComponents no longer finds the counterpart object by path. The shipped code calls
// AnimationUtility.CalculateTransformPath and Transform.Find, which cannot tell siblings with the same
// name apart. This port walks sibling indices from the source root instead, so it assumes the
// destination has the same child order as the source.
// The component ordinal is also bounds-checked. When the counterpart has too few components and
// skipMissing is false, the shipped code indexes past the end of the array and throws. This port
// maps the component to null. A negative ordinal is treated the same way.
//
// 2019 vs 2022
// Both bodies agree (2019 lines 2515 and 2537, named VerifyManager and ConnectManager). 2019 inverts
// the IsChildOf branch in each.
//
// NOTES
// Both shipped callers of MapComponents (ADOverhaul.cs lines 5938 and 5939) pass true for
// skipMissing, and so do both callers here, in ADOverhaul.StartTestMode. They run right after
// Object.Instantiate copies the source root, before the preview changes the clone, so child order and
// component order correspond. The bounds check is not needed on that path.
// MapTransforms has no caller in either export or in the port.
// The preview fixture in ControllerDefaultsSmoke has two children named Child, each with a collider,
// and checks that references to the second one survive Apply, Stop and scene reload.
// tests/COVERAGE.md records an earlier passing prefab preview run with same-named siblings. Neither
// was run for this audit.
//
// Audit status: VERIFIED -- both methods diffed against both builds. MapTransforms matches in
// behaviour. In MapComponents the IsChildOf test, the skipMissing outcomes and the component ordinal
// lookup match. The counterpart search is a deliberate rewrite, and its same-order assumption was
// traced through both callers.

using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace DreadScripts.ADOverhaul
{
    internal static partial class ADOEditorUtility
    {
        /// <summary>
        /// Pairs each of <paramref name="transformsToFind"/> with the transform at the same
        /// hierarchy path under <paramref name="destinationRoot"/>.
        /// </summary>
        /// <param name="sourceRoot">The root the paths are measured from.</param>
        /// <param name="destinationRoot">The root the paths are resolved against.</param>
        /// <param name="skipMissing">
        /// Leave a transform out of the result when it has no counterpart, instead of mapping it to
        /// null. Also drops anything that is not under <paramref name="sourceRoot"/> at all.
        /// </param>
        /// <remarks>
        /// For carrying a selection across from one avatar to a copy of it -- the two hierarchies
        /// have the same shape but no shared object identity, so the path is the only thing that
        /// relates them.
        /// </remarks>
        internal static Dictionary<Transform, Transform> MapTransforms(Transform sourceRoot, Transform destinationRoot, bool skipMissing, params Transform[] transformsToFind)
        {
            Dictionary<Transform, Transform> map = new Dictionary<Transform, Transform>();

            foreach (Transform transform in transformsToFind)
            {
                if (!transform.IsChildOf(sourceRoot))
                {
                    if (!skipMissing)
                    {
                        map.Add(transform, null);
                    }

                    continue;
                }

                string path = AnimationUtility.CalculateTransformPath(transform, sourceRoot);
                Transform counterpart = destinationRoot.Find(path);

                if (!(counterpart == null && skipMissing))
                {
                    map.Add(transform, counterpart);
                }
            }

            return map;
        }

        /// <summary>
        /// Match components on an instantiated hierarchy by sibling order and component
        /// order. Transform paths are ambiguous when an avatar has same-named siblings.
        /// </summary>
        internal static Dictionary<T, T> MapComponents<T>(Transform sourceRoot, Transform destinationRoot, bool skipMissing, params T[] componentsToFind) where T : Component
        {
            Dictionary<T, T> map = new Dictionary<T, T>();

            foreach (T component in componentsToFind)
            {
                if (!component.transform.IsChildOf(sourceRoot))
                {
                    if (!skipMissing)
                    {
                        map.Add(component, null);
                    }

                    continue;
                }

                var path = new Stack<int>();
                for (var current = component.transform; current != sourceRoot; current = current.parent)
                    path.Push(current.GetSiblingIndex());
                var counterpartTransform = destinationRoot;
                while (path.Count > 0 && counterpartTransform)
                {
                    int index = path.Pop();
                    counterpartTransform = index < counterpartTransform.childCount ? counterpartTransform.GetChild(index) : null;
                }

                if (counterpartTransform == null)
                {
                    if (!skipMissing)
                    {
                        map.Add(component, null);
                    }

                    continue;
                }

                T[] sourceComponents = component.GetComponents<T>();
                T[] counterpartComponents = counterpartTransform.GetComponents<T>();
                int ordinal = System.Array.IndexOf(sourceComponents, component);

                if (ordinal >= 0 && ordinal < counterpartComponents.Length)
                    map.Add(component, counterpartComponents[ordinal]);
                else if (!skipMissing) map.Add(component, null);
            }

            return map;
        }
    }
}
