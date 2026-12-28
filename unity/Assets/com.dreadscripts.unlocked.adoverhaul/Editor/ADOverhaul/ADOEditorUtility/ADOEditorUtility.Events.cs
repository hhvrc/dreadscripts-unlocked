// Reconstructed from: reverse-engineering/export/ADOverhaul2022/DreadScripts/ADOverhaul/ADOEditorUtility.cs
//   reverse-engineering/export/ADOverhaul2019/DreadScripts/ADOverhaul/ADOEditorUtility.cs
//
//   KeyPressed -> same, line 2829
//   SubmitPressed -> same, line 2844
//   CancelPressed -> same, line 2853
//   CommandIssued -> NOT PORTED, line 2810 -- only DeletePressed calls it
//   DeletePressed -> NOT PORTED, line 2858 -- no caller in either build
//   SubmitOrCancel -> NOT PORTED, line 2867 -- only SubmitOrCancelAndDefocus calls it
//   SubmitOrCancelAndDefocus -> NOT PORTED, line 2882 -- no caller in either build
//
// Line numbers are relative to the decompiled snapshot at the time of the port; the member names
// are the durable reference.
//
// 2019 vs 2022
// The three ported methods have the same behavior (2019 lines 3050, 3065 and 3074). The decompiler
// only inverted the focus guard and the submit branch. The unported four are also uncalled in 2019.
//
// Audit status: VERIFIED -- all three methods diffed in full against both builds, including defaults,
// event consumption and the Return before KeypadEnter order.

using System;
using DreadScripts.Common;
using UnityEngine;

namespace DreadScripts.ADOverhaul
{
    internal static partial class ADOEditorUtility
    {
        /// <summary>Checks for a key press, optionally requiring a focused control and consuming the event.</summary>
        internal static bool KeyPressed(KeyCode key, string controlName = "", bool consumeEvent = true)
        {
            if (!string.IsNullOrEmpty(controlName) && GUI.GetNameOfFocusedControl() != controlName)
            {
                return false;
            }

            Event current = Event.current;
            bool matched = current.type == EventType.KeyDown && current.keyCode == key;
            if (matched && consumeEvent)
            {
                current.Use();
            }

            return matched;
        }

        /// <summary>Whether either Enter key went down -- the main one or the numpad's.</summary>
        /// <param name="controlName">When supplied, only match while this control has focus.</param>
        /// <param name="consumeEvent">Consume the key event when it matches.</param>
        internal static bool SubmitPressed(string controlName = "", bool consumeEvent = true)
        {
            return KeyPressed(KeyCode.Return, controlName, consumeEvent)
                || KeyPressed(KeyCode.KeypadEnter, controlName, consumeEvent);
        }

        /// <summary>Whether Escape went down.</summary>
        /// <param name="controlName">When supplied, only match while this control has focus.</param>
        /// <param name="consumeEvent">Consume the key event when it matches.</param>
        internal static bool CancelPressed(string controlName = "", bool consumeEvent = true)
        {
            return KeyPressed(KeyCode.Escape, controlName, consumeEvent);
        }
    }
}
