// Reconstructed from: reverse-engineering/export/HierarchyPlus/DreadScripts/HierarchyPlus/StylesContainer.cs
//
//   _Config -> styles, line 9
//   m_Customer -> NOT PORTED, line 11 -- unused
//   m_Reg -> NOT PORTED, line 17 -- unused
//   _Connection -> NOT PORTED, line 22 -- unused
//   _Val -> NOT PORTED, line 29 -- unused
//   m_Tests -> NOT PORTED, line 36 -- unused
//   m_Importer -> NOT PORTED, line 43 -- unused
//   observer -> NOT PORTED, line 50 -- unused
//   info -> resetStyle, line 56, in SettingBase.cs
//   _Process -> Note, line 62, in ToolStyles.cs
//   _Serializer -> NOT PORTED, line 73 -- unused
//   m_Record -> NOT PORTED, line 80 -- unused
//   m_Message -> NOT PORTED, line 86 -- unused
//   m_Advisor -> NOT PORTED, line 91 -- unused
//   m_State -> assetLabel, line 96
//   _Instance -> sectionTitle, line 98
//   m_Interceptor -> NOT PORTED, line 100 -- unused
//   role -> NOT PORTED, line 102 -- unused
//   server -> NOT PORTED, line 104 -- unused
//   interpreter -> NOT PORTED, line 106 -- unused
//   m_Field -> linkNote, line 108, in ToolStyles.cs
//   SortDispatcher -> Styles, line 111
//   ReponseDispatcherDic (constructor) -> linkNote, line 116, in ToolStyles.cs
//
// Reconstructed from: reverse-engineering/export/HierarchyPlus/DreadScripts/HierarchyPlus/ContentContainer.cs
//
//   _Bridge -> NOT PORTED, line 9 -- the contents are static
//   _Issuer -> NOT PORTED, line 11 -- unused
//   wrapper -> NOT PORTED, line 16 -- unused
//   struct -> resetContent, line 18, in SettingBase.cs
//   global -> NOT PORTED, line 23 -- unused
//   descriptor -> NOT PORTED, line 28 -- only used by MoveDispatcher
//   PublishDispatcher -> NOT PORTED, line 31 -- the contents are static
//   MoveDispatcher -> NOT PORTED, line 36 -- no callers
//
// Reconstructed from: reverse-engineering/export/HierarchyPlus/DreadScripts/HierarchyPlus/HierarchyPlus.cs
//
//   Base -> IndentedLayoutScope, line 23, in IndentedLayoutScope.cs
//   AdvisorDispatcherDef.ColoringType -> ColoringType, line 42, in GUIColorScope.cs
//   _Decorator -> previousBackground, line 50, in GUIColorScope.cs
//   token -> channels, line 52, in GUIColorScope.cs
//   product -> captured, line 54, in GUIColorScope.cs
//   SetGetter -> Apply, line 56, in GUIColorScope.cs
//   EnableGetter -> Apply, line 64, in GUIColorScope.cs
//   AdvisorDispatcherDef(ColoringType, Color) -> GUIColorScope, line 81, in GUIColorScope.cs
//   AdvisorDispatcherDef(ColoringType, bool, Color) -> GUIColorScope, line 87, in GUIColorScope.cs
//   AdvisorDispatcherDef(ColoringType, bool, Color, Color) -> NOT PORTED, line 96 -- its only caller picks the color itself
//   AdvisorDispatcherDef(ColoringType, int, Color[]) -> NOT PORTED, line 102 -- no callers
//   AdvisorDispatcherDef.Dispose -> Dispose, line 112, in GUIColorScope.cs
//   setter -> NOT PORTED, line 181 -- unused
//   m_Item -> Valid, line 183, in EditorPalette.cs
//   factory -> Error, line 185, in EditorPalette.cs
//   _Visitor -> Warning, line 187, in EditorPalette.cs
//   m_Merchant -> Secondary, line 189, in EditorPalette.cs
//   RateInitializer -> UnderlineLastRectOnHover, line 362
//   CalculateInitializer -> AddLinkCursor, line 537, in SharedEditorUtils.cs
//
// Reconstructed from: reverse-engineering/export/HierarchyPlus/DreadScripts/HierarchyPlus/RegexComparison.cs
//
//   ListenerSpecificationQueue -> NOT PORTED, line 13 -- text matching helper that nothing uses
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
