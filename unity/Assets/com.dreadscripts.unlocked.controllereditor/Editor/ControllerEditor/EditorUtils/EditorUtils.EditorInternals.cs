// Reconstructed from: reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/EditorUtils.cs
//   GetMenuItems -> same, line 6463
//   genericMenuItemsField -> GenericMenuItems, line 1865
//   genericMenuItemsFieldResolved -> NOT PORTED, line 1867 -- the binding is resolved once in a static initialiser
//
// Line numbers are relative to the decompiled snapshot at the time of the port;
// the member names are the durable reference.
//
// DELIBERATE DEVIATION
// The export looks for a field named menuItems first and falls back to m_MenuItems, resolving on the
// first call. Only m_MenuItems is looked up here, when the class loads. In the Unity 2022 reference
// assembly (UnityEditor.CoreModule) GenericMenu has the private field m_MenuItems, and menuItems is a
// property, so the first lookup finds nothing there and both versions bind the same field. An editor
// that still has a menuItems field would get null here.
// The lookup omits BindingFlags.Static, which GetAnyField (line 6576) includes. The field is an
// instance field.
//
// NOTES
// The export has one caller, ControllerEditor.cs line 16533. Here there are two,
// ControllerEditor.GraphActions.cs line 179 and ControllerEditor.StateActions.cs line 101. Both check
// for null before reordering.
// Historical port notes and mappings are archived at Git revision 306bc36.
//
// Audit status: VERIFIED -- diffed against lines 6548-6564 and the two fields it uses. The null result
// for a missing field and the IList cast match. The one difference is the dropped first lookup, which
// was checked against the reference assembly as described above.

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
