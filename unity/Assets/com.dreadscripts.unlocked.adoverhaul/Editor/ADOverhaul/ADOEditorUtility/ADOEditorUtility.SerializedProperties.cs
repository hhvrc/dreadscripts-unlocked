// Reconstructed from: reverse-engineering/export/ADOverhaul2022/DreadScripts/ADOverhaul/ADOEditorUtility.cs
//   reverse-engineering/export/ADOverhaul2019/DreadScripts/ADOverhaul/ADOEditorUtility.cs
//
//   AddToArray(SerializedProperty, T[]) -> NOT PORTED, line 2090 -- only forwards to the overload below
//   AddToArray -> same, line 2095
//   RemoveFromArray(SerializedProperty, T[]) -> NOT PORTED, line 2112 -- forwards to the overload below
//   RemoveFromArray -> NOT PORTED, line 2117 -- PhysBoneEditor.SetMembership replaces it
//   AddOrRemoveFromArray(bool, T[]) -> NOT PORTED, line 2135 -- PhysBoneEditor.SetMembership replaces it
//   AddOrRemoveFromArray -> NOT PORTED, line 2140 -- PhysBoneEditor.SetMembership replaces it
//   FindLastIndex -> same, line 2152
//   ForEachTarget -> same, line 2172
//   GetContent -> same, line 2348
//   GetValue -> NOT PORTED, line 2353 -- no caller in either build
//   SetValue -> NOT PORTED, line 2414 -- no caller in either build
//
// Line numbers are relative to the decompiled snapshot at the time of the port; the member names
// are the durable reference.
//
// DELIBERATE DEVIATION
// AddToArray commits through ADOverhaul.CommitEdits instead of calling ApplyModifiedProperties
// directly. CommitEdits makes that call, then marks changed preview components as unapplied. Outside
// test mode the extra step does nothing.
//
// 2019 vs 2022
// All four ported bodies agree (2019 lines 2319, 2380, 2400 and 2570), as do the array helpers left
// out (2019 lines 2314-2378).
//
// NOTES
// The shipped array removal had two callers, the collider and ignore-transform scene pickers
// (ADOverhaul.cs lines 3249 and 3271). SetMembership in PhysBoneEditor.Scene.cs now serves both. It
// also adds only when absent and removes one entry per click, searching from the back like the shipped
// code. The smoke test for SetMembership covers a single entry only.
// Every other GetValue and SetValue call in the two exports is on a setting, a FieldInfo or a
// ReflectionAccessor, not on a SerializedProperty.
//
// Audit status: VERIFIED -- the four ported methods and the AddToArray closures were diffed in full
// against both builds and match apart from the commit call. The callers of every omitted helper were
// traced.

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
