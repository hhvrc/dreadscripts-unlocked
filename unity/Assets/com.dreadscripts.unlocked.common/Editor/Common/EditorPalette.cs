// Shared by both tools: Colors used by the editor controls.
// Reconstructed from: reverse-engineering/export/ADOverhaul2022/DreadScripts/ADOverhaul/ADOEditorUtility.cs
//   validColor -> Valid, line 1558
//   errorColor -> Error, line 1560
//   warningColor -> Warning, line 1562
//   secondaryActionColor -> Secondary, line 1564
//   highlightColor -> Highlight, line 1566
//   cautionColor -> NOT PORTED, line 1568 -- no shipped reader
//   accentColor -> NOT PORTED, line 1570 -- no shipped reader
//
// Reconstructed from: reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/EditorUtils.cs
//   infoColor -> NOT PORTED, line 1819 -- no shipped reader
//   validColor -> Valid, line 1821
//   errorColor -> Error, line 1823
//   warningColor -> Warning, line 1825
//   highlightColor -> Highlight, line 1827
//   attentionColor -> NOT PORTED, line 1829 -- no shipped reader
//   accentColor -> NOT PORTED, line 1831 -- read only by the unused accentLinkLabel style
//   linkColor -> Secondary, line 1833
//
// Line numbers are relative to the decompiled snapshot at the time of the port;
// the member names are the durable reference.
//
// DELIBERATE DEVIATION
// The fields are readonly. Nothing in either export assigns them after initialization.
//
// 2019 vs 2022
// All seven ADOverhaul colors are identical (2019 lines 1786-1798).
//
// Audit status: VERIFIED -- all fifteen shipped color fields and their readers were checked. The five
// ported values match every source exactly, including default alpha.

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
