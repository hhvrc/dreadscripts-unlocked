// Reconstructed from: reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/EditorUtils.cs
// Historical port notes and mappings are archived at Git revision 306bc36.
// Audit status: UNAUDITED -- recheck against the export before verifying.

using System.Collections;
using System.Reflection;
using UnityEditor;

namespace DreadScripts.ControllerEditor
{
    internal static partial class EditorUtils
    {
        /// <summary>Binding for the internal list of items in a Unity context menu.</summary>
        private static readonly FieldInfo GenericMenuItems = typeof(GenericMenu).GetField("m_MenuItems", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);

        /// <summary>Returns the internal menu item list, or null when the reflected member is unavailable.</summary>
        internal static IList GetMenuItems(this GenericMenu menu) =>
            (IList)GenericMenuItems?.GetValue(menu);
    }
}
