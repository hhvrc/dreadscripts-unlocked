// Shared by both tools: Colors used by the editor controls.
// Audit status: UNAUDITED

using UnityEngine;

namespace DreadScripts.Common
{
    internal static class EditorPalette
    {
        internal static readonly Color Valid = new Color(0.56f, 0.94f, 0.47f);
        internal static readonly Color Error = new Color(1f, 0.25f, 0.25f);
        internal static readonly Color Warning = new Color(0.99f, 0.95f, 0f);
        internal static readonly Color Secondary = new Color(0.3f, 0.7f, 1f);
        internal static readonly Color Highlight = new Color(0.7f, 0.3f, 1f);
    }
}
