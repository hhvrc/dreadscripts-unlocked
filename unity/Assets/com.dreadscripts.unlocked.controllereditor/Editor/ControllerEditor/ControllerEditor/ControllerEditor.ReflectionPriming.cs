// Reconstructed from: reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/ControllerEditor.cs
//
//   previewAnimatorField  -> previewAnimatorField, line 6728
//   liveLinkProperty      -> liveLinkProperty, line 6730
//   rebuildGraphMethod    -> rebuildGraphMethod, line 7006
//   showAtPositionMethod  -> showAtPositionMethod, line 7022
//   advancedPopupMethod   -> advancedPopupMethod, line 7154
//
// Line numbers are relative to the decompiled snapshot audited on 2026-12-27; the member names are
// the durable reference.
//
// DELIBERATE DEVIATION
// The export fills these fields while priming its patches: rebuildGraphMethod at line 15095,
// showAtPositionMethod at line 15368, and the other three at lines 16284-16293. Here each consumer
// resolves its member on first use: LayerWeight and DrawCompactLayer in ControllerEditor.LayerBrowser.cs,
// RebuildAnimatorGraph in ControllerEditor.Refresh.cs, and the parameter popup in
// ControllerEditor.ConditionRow.cs. A missing member disables that use instead of failing at startup.
// RebuildGraph is additionally matched by its bool parameter.
//
// NOTES
// PrimingBindingFlags holds the flag set repeated in the GetAnyMethod, GetAnyField and GetAnyProperty
// helpers, EditorUtils.cs lines 6566-6584. The priming methods and their other handles are not claimed
// here. This file declares no methods.
//
// Historical port notes and mappings are archived at Git revision 306bc36.
//
// Audit status: VERIFIED -- the five fields were diffed against their declarations, and the flag set
// against the four lookup helpers. Each member name and declaring type was compared between the
// export assignment and the downstream lookup, and every read was followed (2026-12-27). This covers
// the declarations in this file, not the export's whole priming region. Source comparison only; the
// lookups were not run in Unity.

using System.Reflection;

namespace DreadScripts.ControllerEditor
{
    /// <summary>Caches reflection bindings for Unity editor internals used by Controller Editor.</summary>
    internal partial class ControllerEditor
    {
        /// <summary>
        /// The binding flags every lookup in this file uses: any member, public or not, instance or
        /// static.
        /// </summary>
        /// <remarks>
        /// Deliberately unselective. The members being bound are internals whose accessibility and
        /// staticness are not contracted and have in fact changed between Unity versions; matching on
        /// the name alone is what keeps a lookup working across such a change.
        /// </remarks>
        private const BindingFlags PrimingBindingFlags =
            BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        // Resolve private Unity members only when their feature is used.
        /// <summary><c>AnimatorControllerTool.RebuildGraph</c>, called to force a redraw after edits.</summary>
        private static MethodInfo rebuildGraphMethod;
        /// <summary><c>LayerSettingsWindow.ShowAtPosition</c>, called to open the settings popup at the tool's own rect.</summary>
        private static MethodInfo showAtPositionMethod;
        /// <summary><c>EditorGUI.AdvancedPopup(Rect, int, string[])</c>, the searchable popup with no public entry point.</summary>
        private static MethodInfo advancedPopupMethod;
        /// <summary><c>AnimatorControllerTool.m_PreviewAnimator</c>.</summary>
        private static FieldInfo previewAnimatorField;
        /// <summary>Indicates whether the Animator window mirrors a playing animator.</summary>
        private static PropertyInfo liveLinkProperty;
    }
}
