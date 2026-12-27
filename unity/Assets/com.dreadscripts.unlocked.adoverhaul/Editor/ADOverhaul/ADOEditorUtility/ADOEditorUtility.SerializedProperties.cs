// Reconstructed from: reverse-engineering/export/ADOverhaul2022/DreadScripts/ADOverhaul/ADOEditorUtility.cs
// Historical port notes and mappings are archived at Git revision 306bc36.
// Audit status: UNAUDITED -- recheck against the export before verifying.

using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace DreadScripts.ADOverhaul
{
    internal static partial class ADOEditorUtility
    {
        /// <summary>
        /// The label and tooltip Unity would draw for <paramref name="property"/>, as a
        /// <see cref="GUIContent"/>.
        /// </summary>
        /// <remarks>
        /// For drawing a property with a custom control while keeping the inspector label and the
        /// tooltip from its <c>[Tooltip]</c> attribute.
        /// </remarks>
        internal static GUIContent GetContent(this SerializedProperty property)
        {
            return new GUIContent(property.displayName, property.tooltip);
        }
        /// <summary>
        /// Runs <paramref name="action"/> against <paramref name="property"/>, or -- when the
        /// selection disagrees about its value -- against the same property on each target
        /// separately.
        /// </summary>
        /// <remarks>
        /// A multi-object <see cref="SerializedProperty"/> cannot express per-target array edits: it
        /// reports <c>hasMultipleDifferentValues</c> and refuses to enumerate. Re-resolving the same
        /// property path against a fresh single-target <see cref="SerializedObject"/> per target
        /// sidesteps that, at the cost of one SerializedObject per target.
        /// </remarks>
        internal static void ForEachTarget(this SerializedProperty property, Action<SerializedProperty> action)
        {
            if (!property.hasMultipleDifferentValues)
            {
                action(property);
                return;
            }

            string propertyPath = property.propertyPath;
            UnityEngine.Object[] targets = property.serializedObject.targetObjects;
            for (int i = 0; i < targets.Length; i++)
            {
                action(new SerializedObject(targets[i]).FindProperty(propertyPath));
            }
        }

        /// <summary>
        /// The index of the last element of the array <paramref name="property"/> for which
        /// <paramref name="match"/> holds, or -1.
        /// </summary>
        /// <param name="match">Given the element and its index.</param>
        /// <remarks>
        /// Searches backwards, which is what makes it safe to delete the returned index and search
        /// again without the remaining indices shifting under the caller.
        /// </remarks>
        internal static int FindLastIndex(this SerializedProperty property, Func<SerializedProperty, int, bool> match)
        {
            for (int i = property.arraySize - 1; i >= 0; i--)
            {
                if (match(property.GetArrayElementAtIndex(i), i))
                {
                    return i;
                }
            }

            return -1;
        }

        /// <summary>
        /// Appends every element of <paramref name="values"/> that the array
        /// <paramref name="property"/> does not already hold, and applies the change.
        /// </summary>
        /// <remarks>
        /// Applied per target through <see cref="ForEachTarget"/>, so a multi-object edit adds the
        /// values to each object's own list rather than overwriting all of them with one list.
        /// </remarks>
        internal static void AddToArray<T>(this SerializedProperty property, IEnumerable<T> values) where T : UnityEngine.Object
        {
            // Materialised once, outside the per-target callback, so a lazy source is not enumerated
            // repeatedly.
            T[] elements = (values as T[]) ?? values.ToArray();

            property.ForEachTarget(delegate(SerializedProperty target)
            {
                foreach (T element in elements)
                {
                    if (target.FindLastIndex((SerializedProperty existing, int index) => existing.objectReferenceValue == element) < 0)
                    {
                        int newSize = target.arraySize + 1;
                        target.arraySize = newSize;
                        target.GetArrayElementAtIndex(newSize - 1).objectReferenceValue = element;
                    }
                }

                ADOverhaul.CommitEdits(target.serializedObject);
            });
        }
    }
}
