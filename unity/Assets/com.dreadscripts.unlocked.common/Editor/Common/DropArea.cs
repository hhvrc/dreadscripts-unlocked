// Shared by both tools: Drag targets and object picker component conversion.
// Reconstructed from: reverse-engineering/export/ADOverhaul2022/DreadScripts/ADOverhaul/ADOEditorUtility.cs
//   HandleDragAndDrop<T> -> Handle, line 1926
//   HandleMultiDragAndDrop<T> -> Handle, line 1951
//   CastOrGetComponent<T> -> AsComponentOrAsset, line 2224
//
// Reconstructed from: reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/EditorUtils.cs
//   HandleDragAndDrop<T> -> Handle, line 4514
//   HandleMultiDragAndDrop<T> -> Handle, line 4539
//
// Line numbers are relative to the decompiled snapshot at the time of the port;
// the member names are the durable reference.
//
// DELIBERATE DEVIATION
// The optional filter and pre-accept callback are gone. No shipped caller supplies either. The
// single-object handlers become callers that use the first item of the array.
// AsComponentOrAsset returns null for a destroyed GameObject. The shipped copies call GetComponent
// on it, which throws.
// Handle drops destroyed objects before choosing an item. The shipped single-object handlers choose the
// first asset and then reject the drag if it is destroyed. ADOverhaul's multi handler (line 2092) has
// no check for assets.
//
// 2019 vs 2022
// All three ADOverhaul bodies agree (2019 lines 2158, 2183 and 2452).
//
// NOTES
// The bounds test, event types, Copy cursor, accept and callback order, and Use on an incompatible
// drag match. Current callers are the ADOverhaul object list, the Controller Editor asset field and
// the two Animation window drop targets. The override fields, Quick Toggle and blend tree drops
// have their own handlers, which were not audited here.
//
// DragAndDrop.objectReferences is native (GetPPtrs), so Unity's managed source does not show whether it
// can return a destroyed object.
//
// Audit status: VERIFIED -- 2026-12-28, both methods and their direct callers were compared with all
// three exports. Handle never passes an empty array or a destroyed object. Not run in Unity.

using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace DreadScripts.Common
{
    internal static class DropArea
    {
        // The picker supplies a GameObject for a component request, including prefab picks.
        /// <summary>Resolves component requests on a picked GameObject and casts other assets directly.</summary>
        internal static T AsComponentOrAsset<T>(this UnityEngine.Object obj) where T : UnityEngine.Object
        {
            if (!typeof(T).IsSubclassOf(typeof(Component))) return obj as T;
            return obj is GameObject go && go ? go.GetComponent<T>() : null;
        }

        internal static void Handle<T>(Rect rect, Action<T[]> onDropped) where T : UnityEngine.Object
        {
            var current = Event.current;
            if (current.type is not (EventType.DragUpdated or EventType.DragPerform) ||
                !rect.Contains(current.mousePosition)) return;

            var objects = DragAndDrop.objectReferences;
            var targets = typeof(T).IsSubclassOf(typeof(Component))
                ? objects.Select(AsComponentOrAsset<T>).Where(item => item).ToArray()
                : objects.OfType<T>().Where(item => item).ToArray();
            if (targets.Length > 0)
            {
                DragAndDrop.visualMode = DragAndDropVisualMode.Copy;
                if (current.type == EventType.DragPerform)
                {
                    DragAndDrop.AcceptDrag();
                    onDropped(targets);
                }
            }
            current.Use();
        }
    }
}
