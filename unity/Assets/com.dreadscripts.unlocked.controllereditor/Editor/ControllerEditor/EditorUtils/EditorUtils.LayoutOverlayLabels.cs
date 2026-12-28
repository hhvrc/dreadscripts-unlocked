// Reconstructed from: reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/EditorUtils.cs
//
//   static CalculateQueue -> OverlayLabel(string, ...), line 5715
//   static TestQueue      -> OverlayLabel(string, ...), line 5720
//
// Line numbers are relative to the decompiled snapshot at the time of the port; the type and
// member names are the durable reference.
//
// NOTES
// These are the layout overloads of the Rect label in EditorUtils.OverlayLabels.cs. CalculateQueue
// has no draw parameter and forwards true, which is the default here, so the two collapse into one
// method. Its other four parameters are TestQueue's minus draw, in the same order. The form kept is
// TestQueue's, which all three shipped call sites use (ControllerEditor.cs 9501, 14529 and 14558). A
// call written against CalculateQueue has to skip draw by name.
//
// ADOverhaul has the same forward, AwakeStatus, now DrawOverlayLabelOnLastRect in the 2022 export of
// ADOEditorUtility.cs. It is not ported there.
//
// Audit status: VERIFIED -- both forwards were compared with the current export, argument for argument.

using UnityEngine;

namespace DreadScripts.ControllerEditor
{
    internal static partial class EditorUtils
    {
        /// <summary>
        /// Draws an overlay label on the control just emitted by the layout system.
        /// </summary>
        /// <remarks>
        /// <para>
        /// The rect comes from <see cref="GUILayoutUtility.GetLastRect"/>, so this must be called
        /// immediately after the control it annotates and from inside the same layout group.
        /// Anything drawn in between -- including a call that itself emits a control -- retargets the
        /// label onto the wrong rect, and the failure is silent because the label still draws, just
        /// somewhere else.
        /// </para>
        /// <para>
        /// See
        /// <see cref="OverlayLabel(Rect, string, bool, float, float, bool, GUIStyle)"/> for what the
        /// remaining parameters do; every one of them is forwarded unchanged.
        /// </para>
        /// </remarks>
        internal static void OverlayLabel(string text, bool draw = true, float reservedWidth = 0f,
            float inset = 0f, bool alignLeft = true)
        {
            OverlayLabel(GUILayoutUtility.GetLastRect(), text, draw, reservedWidth, inset, alignLeft);
        }
    }
}
