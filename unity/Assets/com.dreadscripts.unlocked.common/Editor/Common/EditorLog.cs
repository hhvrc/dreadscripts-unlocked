// Shared by both tools: Tool-specific logging with shared message formatting.
// Audit status: UNAUDITED

using UnityEngine;

namespace DreadScripts.Common
{
    internal sealed class EditorLog
    {
        internal static readonly EditorLog ControllerEditor = new EditorLog("Controller Editor");
        internal static readonly EditorLog ADOverhaul = new EditorLog("ADOverhaul");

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
