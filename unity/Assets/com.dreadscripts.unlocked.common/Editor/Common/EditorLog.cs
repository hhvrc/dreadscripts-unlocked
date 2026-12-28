// Shared by both tools: Tool-specific logging with shared message formatting.
// Reconstructed from: reverse-engineering/export/ADOverhaul2022/DreadScripts/ADOverhaul/ADOverhaul.cs
//   Log -> Write, line 6820
//   LogWarning -> NOT PORTED, line 6810 -- unused wrapper around Log
//   LogError -> NOT PORTED, line 6815 -- unused wrapper around Log
//   ThrowError -> NOT PORTED, line 6846 -- no shipped caller
//
// Reconstructed from: reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/ControllerEditor.cs
//   Log -> Write, line 7829
//   LogWarning -> NOT PORTED, line 7819 -- unused wrapper around Log
//   LogError -> NOT PORTED, line 7824 -- unused wrapper around Log
//   ThrowError -> NOT PORTED, line 7855 -- no shipped caller
//
// Line numbers are relative to the decompiled snapshot at the time of the port;
// the member names are the durable reference.
//
// DELIBERATE DEVIATION
// Each tool's CustomLogType (Regular, Warning, Error) is replaced by UnityEngine.LogType, with Log
// as the default. The condition argument and its returned value are gone. Callers test the
// condition before logging. The shipped fallback for an unknown type picks the error color and
// writes nothing. Here other LogType values use the Regular path, but no caller passes one.
//
// 2019 vs 2022
// The formatting, colors and log calls agree (2019 line 7633).
//
// NOTES
// The tool name, color tag, trailing space and literal backslash-n replacement match both copies.
// The animation merge warning no longer uses this class. ClipBindingEditor.cs calls
// Debug.LogWarning directly, so that message lost its Controller Editor prefix.
// HierarchyPlus uses this class for its CustomLog (HierarchyPlus.cs line 866), which has the same format and
// colors.
//
// Audit status: VERIFIED -- both Log bodies and HierarchyPlus's CustomLog were diffed statement by statement
// on 2026-12-28, and the current calls were checked for tool, message type and condition. All differences
// are listed above.

using UnityEngine;

namespace DreadScripts.Common
{
    internal sealed class EditorLog
    {
        internal static readonly EditorLog ControllerEditor = new EditorLog("Controller Editor");
        internal static readonly EditorLog ADOverhaul = new EditorLog("ADOverhaul");
        internal static readonly EditorLog HierarchyPlus = new EditorLog("HierarchyPlus");

        private readonly string name;

        private EditorLog(string name) => this.name = name;

        internal void Write(string message, LogType type = LogType.Log)
        {
            Color color = type switch
            {
                LogType.Error => EditorPalette.Error,
                LogType.Warning => EditorPalette.Warning,
                _ => EditorPalette.Valid
            };
            string prefix = $"<color=#{ColorUtility.ToHtmlStringRGB(color)}>[{name}]</color> ";
            string text = prefix + message.Replace("\\n", "\n");
            switch (type)
            {
                case LogType.Error: Debug.LogError(text); break;
                case LogType.Warning: Debug.LogWarning(text); break;
                default: Debug.Log(text); break;
            }
        }
    }
}
