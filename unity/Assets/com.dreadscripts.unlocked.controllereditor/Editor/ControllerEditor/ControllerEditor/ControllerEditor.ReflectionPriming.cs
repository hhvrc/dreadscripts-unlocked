// Reconstructed from: reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/ControllerEditor.cs
// Historical port notes and mappings are archived at Git revision 306bc36.
// Audit status: UNAUDITED -- recheck against the export before verifying.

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
