// Reconstructed from: reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/EditorUtils.cs
// Historical port notes and mappings are archived at Git revision 306bc36.
// Audit status: UNAUDITED -- recheck against the export before verifying.

using System;
using System.Reflection;
using UnityEditor;
using UnityEditor.AnimatedValues;
using UnityEngine;
using DreadScripts.Common;

namespace DreadScripts.ControllerEditor
{
    internal static partial class EditorUtils
    {
        // Unity fits dropdowns to the pointer display, which can change while
        // a native context menu is open. Wait for the measured content size.
        internal static void KeepOnSourceDisplay(EditorWindow window, ref Rect? sourceAnchor, Vector2? sourcePoint = null)
        {
            if (!sourceAnchor.HasValue || Event.current.type != EventType.Repaint) return;
            var anchor = sourceAnchor.Value;
            sourceAnchor = null;
            var bounds = UnityEditorInternal.InternalEditorUtility.GetBoundsOfDesktopAtPoint(sourcePoint ?? anchor.center);
            var current = window.position;
            var fitted = FitPopup(current, anchor, bounds);
            if (fitted != current) window.position = fitted;
        }

        internal static Rect FitPopup(Rect position, Rect anchor, Rect bounds)
        {
            if (bounds.width <= 0 || bounds.height <= 0) return position;
            if (!bounds.Contains(position.center))
            {
                position.x = anchor.xMin;
                position.y = anchor.yMax + position.height <= bounds.yMax ? anchor.yMax : anchor.yMin - position.height;
            }
            // A picker can widen after its first repaint while its centre stays on screen.
            position.x = Mathf.Clamp(position.x, bounds.xMin, Mathf.Max(bounds.xMin, bounds.xMax - position.width));
            position.y = Mathf.Clamp(position.y, bounds.yMin, Mathf.Max(bounds.yMin, bounds.yMax - position.height));
            return position;
        }
    }
}
