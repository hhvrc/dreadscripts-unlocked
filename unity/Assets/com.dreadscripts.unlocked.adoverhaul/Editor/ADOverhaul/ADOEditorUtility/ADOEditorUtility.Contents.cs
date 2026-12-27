// Reconstructed from: reverse-engineering/export/ADOverhaul2022/DreadScripts/ADOverhaul/ADOEditorUtility.cs
// Historical port notes and mappings are archived at Git revision 306bc36.
// Audit status: UNAUDITED -- recheck against the export before verifying.

using DreadScripts.Common;
using UnityEditor;
using UnityEngine;

namespace DreadScripts.ADOverhaul
{
    internal static partial class ADOEditorUtility
    {
        private static Contents contentsInstance;

        /// <summary>
        /// The shared icon table, built on first use. Not built eagerly: every entry calls
        /// <see cref="EditorGUIUtility.IconContent(string)"/>, which is only valid once the editor
        /// skin has loaded.
        /// </summary>
        internal static Contents contents => contentsInstance ?? (contentsInstance = new Contents());

        /// <summary>
        /// Every icon and labelled content the tool draws. Field names come from each entry's label
        /// or tooltip where it has one, and from its built-in icon name otherwise.
        /// </summary>
        internal sealed class Contents : ToolContents
        {
            internal Contents() : base(refreshIcons: true) { }

            internal readonly CachedIcon checkForUpdate = new CachedIcon("Refresh", "ds-icon-checkForUpdate", "Check For Update", refresh: true);

            // ── Toolbar and window chrome ───────────────────────────────────────────────────
            internal readonly GUIContent reset = IconContent("Refresh", "Reset");
            internal readonly GUIContent settings = IconContent("settings", "Open ADO Settings");
            internal readonly GUIContent clear = new GUIContent("X", "Clear");

            // ── Scene view tools ────────────────────────────────────────────────────────────
            internal readonly GUIContent edit = IconContent("editicon.sml", "Edit through the scene view");
            internal readonly GUIContent select = IconContent("Selectable Icon", "Select through the scene view");
            internal readonly GUIContent copyFromComponent = IconContent("eyeDropper.Large", "Copy from another component of the same type");

            /// <summary>Scene picking is on: clicks in the scene view reach other objects.</summary>
            internal readonly GUIContent pickable = IconContent("d_scenepicking_pickable_hover@2x", "Scene view clicks are allowed while editing.");

            /// <summary>Scene picking is off, so a stray click cannot change the selection mid-edit.</summary>
            internal readonly GUIContent notPickable = IconContent("d_scenepicking_notpickable@2x", "Scene view clicks are ignored while editing.");

            // ── Settings window fields ──────────────────────────────────────────────────────
            internal readonly GUIContent handleSize = new GUIContent("Handle Size", "The size multiplier of the custom ADO gizmos");
            internal readonly GUIContent animatedFoldouts = new GUIContent("Animated Foldouts", "Enable animated foldouts in the editor");
            internal readonly GUIContent showNameLabels = new GUIContent("Show Name Labels", "Show names of transforms when toggling or selecting");
            internal readonly GUIContent labelColor = new GUIContent("Label Color", "The color of text displayed in the scene view");
            internal readonly GUIContent generalColor = new GUIContent("General Color", "The color of the handles used for editing");
            internal readonly GUIContent activeColor = new GUIContent("Active Color", "The color of handles that are selected");
            internal readonly GUIContent inactiveColor = new GUIContent("Inactive Color", "The color of handles that are not selected");
            internal readonly GUIContent mixedColor = new GUIContent("Mixed Color", "The color of handles that are active in some of the currently selected PhysBones but not others");
            internal readonly GUIContent selectionColor = new GUIContent("Selection Color", "The color of handles when selecting");
            internal readonly GUIContent function = new GUIContent("Function", "What you'd like to set up on the avatar");
            internal readonly GUIContent propertyAndTipOverlay = new GUIContent("Property & Tip Overlay", "Displays the overlay for tooltips and property selection on the scene view");
            internal readonly GUIContent tooltips = new GUIContent("Tooltips", "Displays tooltips on how to use the current tool");
        }
    }
}
