// Reconstructed from: reverse-engineering/export/ADOverhaul2022/DreadScripts/ADOverhaul/ADOEditorUtility.cs
//   static LogoutStatus -> MapTransforms, line 2829
//   static SetupStatus  -> MapComponents, line 2851
// Line numbers are relative to the decompiled snapshot at the time of the port; the type and
// member names are the durable reference.
// Audit status: VERIFIED against reverse-engineering/export/ -- every statement below was transcribed from the region
// above.
//
// The `transformsToFind` and `componentsToFind` parameters kept their original names through
// obfuscation -- they are the only parameters in either signature that read as English, while their
// neighbours are the protector's usual generated names (task/counter/isutil, param/connection/
// skipfilter). Both are preserved.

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
