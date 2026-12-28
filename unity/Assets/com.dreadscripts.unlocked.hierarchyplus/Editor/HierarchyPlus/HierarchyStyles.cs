// Reconstructed from: reverse-engineering/export/HierarchyPlus/DreadScripts/HierarchyPlus/StylesContainer.cs
//
//   _styles -> styles, line 9
//   iconButtonSize -> NOT PORTED, line 11 -- unused
//   compactButton -> NOT PORTED, line 17 -- unused
//   title -> NOT PORTED, line 22 -- unused
//   subtitle -> NOT PORTED, line 29 -- unused
//   boldLabel -> NOT PORTED, line 36 -- unused
//   iconButton -> NOT PORTED, line 43 -- unused
//   centeredRichLabel -> NOT PORTED, line 50 -- unused
//   labelButton -> resetStyle, line 56, in SettingBase.cs
//   faintLabel -> Note, line 62, in ToolStyles.cs
//   wrappedBoldRichLabel -> NOT PORTED, line 73 -- unused
//   largeBoldButton -> NOT PORTED, line 80 -- unused
//   toggleLabel -> NOT PORTED, line 86 -- unused
//   richLabel -> NOT PORTED, line 91 -- unused
//   assetLabel -> assetLabel, line 96
//   bigTitle -> sectionTitle, line 98
//   centeredBoldRichLabel -> NOT PORTED, line 100 -- unused
//   faintLabelRight -> NOT PORTED, line 102 -- unused
//   faintLabelLeft -> NOT PORTED, line 104 -- unused
//   faintLabelLeftTight -> NOT PORTED, line 106 -- unused
//   faintLinkLabel -> linkNote, line 108, in ToolStyles.cs
//   GetStyles -> Styles, line 111
//   StylesContainer (constructor) -> linkNote, line 116, in ToolStyles.cs
//
// Reconstructed from: reverse-engineering/export/HierarchyPlus/DreadScripts/HierarchyPlus/ContentContainer.cs
//
//   _contentContainer -> NOT PORTED, line 9 -- the contents are static
//   checkmarkIcon -> NOT PORTED, line 11 -- unused
//   infoIcon -> NOT PORTED, line 16 -- unused
//   resetIcon -> resetContent, line 18, in SettingBase.cs
//   folderIcon -> NOT PORTED, line 23 -- unused
//   _tempContent -> NOT PORTED, line 28 -- only used by Temp
//   GetContent -> NOT PORTED, line 31 -- the contents are static
//   Temp -> NOT PORTED, line 36 -- no callers
//
// Reconstructed from: reverse-engineering/export/HierarchyPlus/DreadScripts/HierarchyPlus/HierarchyPlus.cs
//
//   IndentScope -> IndentedLayoutScope, line 21, in IndentedLayoutScope.cs
//   ColoredScope.ColoringType -> ColoringType, line 40, in GUIColorScope.cs
//   ogColors -> previousBackground, line 48, in GUIColorScope.cs
//   coloringType -> channels, line 50, in GUIColorScope.cs
//   changedAnyColor -> captured, line 52, in GUIColorScope.cs
//   MemorizeColor -> Apply, line 54, in GUIColorScope.cs
//   SetColors -> Apply, line 62, in GUIColorScope.cs
//   ColoredScope(ColoringType, Color) -> GUIColorScope, line 79, in GUIColorScope.cs
//   ColoredScope(ColoringType, bool, Color) -> GUIColorScope, line 85, in GUIColorScope.cs
//   ColoredScope(ColoringType, bool, Color, Color) -> NOT PORTED, line 94 -- its only caller picks the color itself
//   ColoredScope(ColoringType, int, Color[]) -> NOT PORTED, line 100 -- no callers
//   ColoredScope.Dispose -> Dispose, line 110, in GUIColorScope.cs
//   pastelBlueColor -> NOT PORTED, line 170 -- unused
//   pastelGreenColor -> Valid, line 172, in EditorPalette.cs
//   pastelRedColor -> Error, line 174, in EditorPalette.cs
//   pastelYellowColor -> Warning, line 176, in EditorPalette.cs
//   linkColor -> Secondary, line 178, in EditorPalette.cs
//   w_UnderlineLastRectOnHover -> UnderlineLastRectOnHover, line 351
//   MakeRectLinkCursor -> AddLinkCursor, line 542, in SharedEditorUtils.cs
//
// Reconstructed from: reverse-engineering/export/HierarchyPlus/DreadScripts/HierarchyPlus/RegexComparison.cs
//
//   RegexComparison            -> NOT PORTED, line 13 -- text matching helper that nothing uses
//
// Line numbers are relative to the decompiled snapshot at the time of the port;
// the member names are the durable reference.
//
// DELIBERATE DEVIATION
// Shared controls come from DreadScripts.Common. Link cursors are skipped on disabled controls, and
// the credit is centred vertically.
//
// LICENCE
// GPL-3.0-only, as the original. See LICENSE in this package.
//
// Audit status: VERIFIED -- compared with the exports, the published 1.1.0 sources and the VRLabs
// StylesContainer.cs on 2026-12-28.

using UnityEditor;
using UnityEngine;
using DreadScripts.Common;

namespace DreadScripts.HierarchyPlus
{
    /// <summary>The tool's styles. They can only be read while drawing GUI.</summary>
    internal sealed class HierarchyStyles : ToolStyles
    {
        private static HierarchyStyles styles;
        internal static HierarchyStyles Styles => styles ??= new HierarchyStyles();

        /// <summary>The rounded label Unity uses for asset labels.</summary>
        internal readonly GUIStyle assetLabel = "AssetLabel";
        internal readonly GUIStyle sectionTitle = "in bigtitle";

        internal static void UnderlineLastRectOnHover()
        {
            if (Event.current.type != EventType.Repaint) return;

            Rect rect = GUILayoutUtility.GetLastRect();
            if (rect.Contains(Event.current.mousePosition))
                EditorGUI.DrawRect(new Rect(rect.x, rect.yMax - 1, rect.width, 1), EditorPalette.Secondary);
            SharedEditorUtils.AddLinkCursor(rect);
        }
    }
}
