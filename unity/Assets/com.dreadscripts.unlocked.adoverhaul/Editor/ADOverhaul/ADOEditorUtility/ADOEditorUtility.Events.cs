// Reconstructed from: reverse-engineering/export/ADOverhaul2022/DreadScripts/ADOverhaul/ADOEditorUtility.cs
// Historical port notes and mappings are archived at Git revision 306bc36.
// Audit status: UNAUDITED -- recheck against the export before verifying.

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
        /// <inheritdoc cref="CommandIssued(EventCommands, string, bool)"/>
        internal static bool SubmitPressed(string controlName = "", bool consumeEvent = true)
        {
            return KeyPressed(KeyCode.Return, controlName, consumeEvent)
                || KeyPressed(KeyCode.KeypadEnter, controlName, consumeEvent);
        }

        /// <summary>Whether Escape went down.</summary>
        /// <inheritdoc cref="CommandIssued(EventCommands, string, bool)"/>
        internal static bool CancelPressed(string controlName = "", bool consumeEvent = true)
        {
            return KeyPressed(KeyCode.Escape, controlName, consumeEvent);
        }
    }
}
