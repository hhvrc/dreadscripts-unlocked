// Reconstructed from: reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/EditorUtils.cs
//
// NOTES
// Neither member comes from the export. KeepOnSourceDisplay, FitPopup and
// InternalEditorUtility.GetBoundsOfDesktopAtPoint appear nowhere under reverse-engineering/export/ in
// any of the three trees. Both were added in this package to keep a popup on the display it was
// opened from. The first header line is kept because the header format requires it.
// Package callers are ClipBindingEditor.OnGUI and SearchablePickerPopup.OnGUI. FitPopup is only called
// from KeepOnSourceDisplay. tests/DisplayFitProbe.cs and tests/ControllerDefaultsSmoke.cs also call them.
//
// How the original places its popups, traced through every PopupWindow.Show, ShowUtility and
// EditorWindow.position assignment in the ControllerEditor export:
// - SearchablePickerPopup.Show (185) hands its rect to PopupWindow.Show and never moves the window. Its
//   call sites are ControllerEditor.cs 4292, 4342, 4552, 4600, 14703 and 14745.
// - AutoSizedPopupWindow uses the given rect (159). After measuring it changes only the size (114).
//   No caller was found.
// - UtilityWindowBase.ShowAt (64) uses the given point and size. The parameter rename caller centres the
//   window on the Animator, or on half of Screen.width and Screen.height if that fails (12275-12291).
// - RenameMotion (ControllerEditor.cs 2339) puts its window 50 pixels below an Inspector's top edge.
// None of them asks which display it is on or corrects the position afterwards. Picker placement was left to
// Unity, so these helpers replace no original logic.
//
// tests/COVERAGE.md records the reason for the addition: Unity's PopupLocationHelper.FitRect uses the
// screen under the mouse, and a simulated click on the left display opened the picker on the other one.
// Unity 2022.3.22f1 confirms this, and nothing moves the window back afterwards. PopupWindow places
// itself again only when the wanted size changes. SearchablePickerPopup changes size once, after its
// first repaint, and calls the helper only after that. ShowAsDropDown places ClipBindingEditor before
// its first repaint.
// Historical port notes and mappings are archived at Git revision 306bc36.
//
// Audit status: PARTIAL -- local code with no decompiled member to diff against, so VERIFIED does not
// apply. Static review: the anchor is consumed once, on the first Repaint that reaches the helper. A
// window centred on the source display keeps its position apart from edge clamping. Otherwise it moves
// below the anchor, or above when it does not fit. A window larger than the display is pinned to the top
// left, and empty bounds leave it alone. The three FitPopup cases in ControllerDefaultsSmoke.cs match
// this by hand calculation. DisplayFitProbe.cs covers moves both ways between displays, an already placed
// window and a click on a different display from its row. Neither test was run for this audit.
// Still open, both native: what GetBoundsOfDesktopAtPoint returns for a point on no display or over the
// task bar, and focus after a native context menu closes, which COVERAGE.md also leaves open.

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
