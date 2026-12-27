// Shared by both tools: Shared icon definitions with separate mutable contents per tool.
// Audit status: UNAUDITED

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
