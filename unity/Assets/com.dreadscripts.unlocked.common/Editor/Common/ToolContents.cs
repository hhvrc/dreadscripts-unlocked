// Shared by both tools: Shared icon definitions with separate mutable contents per tool.
//   reverse-engineering/export/ADOverhaul2022/DreadScripts/ADOverhaul/ADOEditorUtility.cs, class Contents
//   reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/EditorUtils.cs, class Contents
//
// Original members, ADOverhaul2022 line / ControllerEditor line. Field names are unchanged:
//   Contents 546 / 29              -> ToolContents
//   updateAvailable 548 / 163      -> same
//   announcement 552 / 167         -> same
//   warning 554 / 169              -> same
//   error 556 / 173                -> same
//   hamburgerMenu 558 / 175        -> same
//   help 560 / 179                 -> same
//   upToDate 562 / 187             -> same
//   inspectorWindow 564 / 189      -> same
//   selectFolder 568 / 191         -> same
//   removeSelection 578 / 201      -> same
//   create 580 / 203               -> same
//   lockOff 582 / 207              -> same
//   lockOn 584 / 209               -> same
//   customTool 590 / 215           -> same
//   IconContent 2935 / 6026        -> same
//
// Line numbers are relative to the decompiled snapshot at the time of the audit; the member
// names are the durable reference.
//
// NOTES
// Only definitions identical in both tools live here. Each tool's Contents class holds the rest.
// The refreshIcons argument selects the original icon order: ADOverhaul's TrimmedIcon (3526) reads
// the editor skin first, while ControllerEditor's CachedIcon (7175) tries the session copy first.
// The loading itself belongs to CachedIcon.cs and is audited there.
//
// Audit status: VERIFIED -- all fourteen definitions were compared with both originals for icon
// name, session key and tooltip, and IconContent was compared statement by statement. Both derived
// constructors pass the refreshIcons value that matches their original load order.

using UnityEditor;
using UnityEngine;

namespace DreadScripts.Common
{
    internal abstract class ToolContents
    {
            internal readonly GUIContent upToDate = IconContent("TestPassed", "Up to Date!");
            internal readonly GUIContent inspectorWindow = IconContent("UnityEditor.InspectorWindow");
            internal readonly GUIContent selectFolder = IconContent("FolderOpened Icon", "Select a folder");
            internal readonly GUIContent removeSelection = IconContent("Toolbar Minus", "Remove selection from list");
            internal readonly GUIContent create = IconContent("CollabCreate Icon");
            internal readonly GUIContent lockOff = IconContent("IN LockButton");
            internal readonly GUIContent lockOn = IconContent("IN LockButton on");
            internal readonly GUIContent customTool = IconContent("d_CustomTool@2x");

        internal readonly CachedIcon updateAvailable;
        internal readonly CachedIcon announcement;
        internal readonly CachedIcon warning;
        internal readonly CachedIcon error;
        internal readonly CachedIcon hamburgerMenu;
        internal readonly CachedIcon help;

        protected ToolContents(bool refreshIcons)
        {
            updateAvailable = new CachedIcon("CollabConflict Icon", "ds-icon-updateAvailable", "Update Available", refresh: refreshIcons);
            announcement = new CachedIcon("console.infoicon.sml", "ds-icon-announcement", refresh: refreshIcons);
            warning = new CachedIcon("console.warnicon.sml", "ds-icon-warning", refresh: refreshIcons);
            error = new CachedIcon("console.erroricon.sml", "ds-icon-error", refresh: refreshIcons);
            hamburgerMenu = new CachedIcon("VerticalLayoutGroup Icon", "ds-icon-hamMenu", refresh: refreshIcons);
            help = new CachedIcon("_Help", "ds-icon-help", refresh: refreshIcons);
        }

        // Unity shares its GUIContent. Copy before assigning a tooltip.
        /// <summary>Copies a Unity icon before setting its tooltip so the shared icon stays unchanged.</summary>
        internal static GUIContent IconContent(string name, string tooltip = null) =>
            new GUIContent(EditorGUIUtility.IconContent(name)) { tooltip = tooltip };
    }
}
