// Reconstructed from: reverse-engineering/export/ADOverhaul2022/DreadScripts/ADOverhaul/ADOEditorUtility.cs
//   reverse-engineering/export/ADOverhaul2019/DreadScripts/ADOverhaul/ADOEditorUtility.cs
//
//   ObjectListField -> same, line 2184
//
// Line numbers are relative to the decompiled snapshot at the time of the port; the member names
// are the durable reference.
//
// DELIBERATE DEVIATION
// Four shipped helpers are replaced by Common ones, each read against the shipped body:
// - ClickableButton (2022 line 2751) is Common.EditorGuiUtils.Button. Both are a GUILayout.Toggle
//   passed false, followed by the link cursor.
// - HandleMultiDragAndDrop (line 2092) is Common.DropArea.Handle. Same event test, component lookup,
//   visual mode, AcceptDrag and Use. The optional filter and callback are gone. This caller passed
//   neither.
// - ShowObjectSelector (line 3308) is Common.ObjectPicker.Show. The shipped call passes its delegate
//   as the sixth Show argument, the selector-closed callback, and so does this one. The Common
//   picker binds only the Unity 2022 instance overload. The shipped fallback to the static overload
//   is not kept.
// - CastOrGetComponent (line 2369) is AsComponentOrAsset, which returns null for a destroyed
//   GameObject where the shipped code would call GetComponent on it.
// The link cursor no longer goes through the deferred cursor stack. That stack is active only inside
// DuringSceneGUI. Both callers of this method are inspector code (ADOverhaul.cs lines 2949 and 3036).
//
// 2019 vs 2022
// The bodies agree (2019 line 2269). 2019 writes the null-entry test without the inverted branch and
// names the params overload of AddToArray as SetManager.
//
// Audit status: VERIFIED -- the body and all four replaced helpers diffed against both builds. Row
// loop, null pruning with the index step back, both prompt strings, the multiple-values early return
// and the single-element array handed to AddToArray match. The differences are the ones listed above.
// AddToArray itself is audited in ADOEditorUtility.SerializedProperties.cs.

using DreadScripts.Common;
using UnityEditor;
using UnityEngine;

namespace DreadScripts.ADOverhaul
{
    internal static partial class ADOEditorUtility
    {
        /// <summary>
        /// Draws an object-array property as a list of removable rows plus a drop target that also
        /// opens the object picker on click.
        /// </summary>
        /// <remarks>
        /// <para>
        /// A deliberately smaller thing than <c>ReorderableList</c>: no reordering, no headers and
        /// no per-element callbacks, so it can be dropped into a row of an inspector without owning
        /// the layout.
        /// </para>
        /// <para>
        /// Null entries are pruned as they are encountered rather than being drawn as empty slots,
        /// which is what keeps a list tidy after its referenced assets are deleted. The loop steps
        /// the index back after a prune so the shifted-down element is still visited.
        /// </para>
        /// <para>
        /// A multi-object selection whose lists disagree is refused rather than merged: the rows are
        /// not drawn and the drop target is inert, because there is no answer to "which list does
        /// this drop go into" that would not silently overwrite one of them.
        /// </para>
        /// </remarks>
        internal static void ObjectListField<T>(SerializedProperty property) where T : UnityEngine.Object
        {
            bool multipleValues = property.hasMultipleDifferentValues;

            if (!multipleValues)
            {
                for (int i = 0; i < property.arraySize; i++)
                {
                    SerializedProperty element = property.GetArrayElementAtIndex(i);
                    if (element == null)
                    {
                        continue;
                    }

                    if (element.objectReferenceValue == null)
                    {
                        property.DeleteArrayElementAtIndex(i);
                        i--;
                        continue;
                    }

                    using (new GUILayout.HorizontalScope())
                    {
                        EditorGUILayout.PropertyField(element, GUIContent.none);
                        if (Common.EditorGuiUtils.Button(contents.removeSelection, styles.iconButton))
                        {
                            property.DeleteArrayElementAtIndex(i);
                        }
                    }
                }
            }

            Rect dropArea = EditorGUILayout.GetControlRect(GUILayout.ExpandWidth(expand: true));
            GUIContent prompt = multipleValues
                ? new GUIContent("Editing Multiple Lists", "Editing multiple lists with different values is not supported.")
                : new GUIContent("[Drag And Drop Or Click Here]");
            GUI.Label(dropArea, prompt, styles.noteCenter);

            if (multipleValues)
            {
                return;
            }

            Common.DropArea.Handle<T>(dropArea, property.AddToArray);

            if (ClickArea(dropArea))
            {
                Common.ObjectPicker.Show(null, typeof(T), allowSceneObjects: true,
                    onSelectorClosed: selected => property.AddToArray(new T[] { selected.AsComponentOrAsset<T>() }));
            }
        }
    }
}
