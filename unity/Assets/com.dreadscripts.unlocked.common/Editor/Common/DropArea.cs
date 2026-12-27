// Shared by both tools: Drag targets and object picker component conversion.
// Audit status: UNAUDITED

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
                : objects.OfType<T>().ToArray();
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
