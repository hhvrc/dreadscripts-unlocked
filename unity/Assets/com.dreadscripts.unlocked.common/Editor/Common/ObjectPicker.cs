// Shared by both tools: Unity 2022.3 ObjectSelector callbacks for live updates and final selection.
//   reverse-engineering/export/ADOverhaul2022/DreadScripts/ADOverhaul/ADOEditorUtility.cs
//   reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/EditorUtils.cs
//
// Original methods, with their export lines:
//   ShowObjectSelector (ADOverhaul2022, 3308)   -> Show
//   ShowObjectPicker (ControllerEditor, 6483)   -> Show
//
// Line numbers are relative to the decompiled snapshot at the time of the audit; the member
// names are the durable reference.
//
// DELIBERATE DEVIATION
// Only the Object overload of ObjectSelector.Show is bound. The originals fell back to a
// SerializedProperty overload when it was missing. The packages require Unity 2022.3, so a
// missing overload now throws MissingMethodException. The type lookup also throws by itself.
// The edited object, allowed instance IDs and show-none arguments are fixed at null, null and
// true. No call to either original method passes anything else.
//
// NOTES
// ADOverhaul's object list (2224) uses the closed callback. ControllerEditor's asset field and
// asset buttons (4138, 4168) use the changed callback. Both ports keep those choices. The animation
// overrides (14539, 14568) used only the changed callback, and their port deliberately passes both.
// The remaining calls have no port: ControllerEditor's ObjectListField (4713) is never called, and
// MenuSelector is excluded as a dormant chain in tests/PORT-AUDIT.md.
//
// Audit status: VERIFIED -- both original bodies and every call to them were compared with Show.
// The overload types, binding flags, window lookup and argument order match on the Object path.
// The omitted fallback is justified by the package's Unity version. No Unity run in this audit.

using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using Object = UnityEngine.Object;

namespace DreadScripts.Common
{
    // Unity 2022.3 exposes callback-based selection only through its internal ObjectSelector.
    internal static class ObjectPicker
    {
        private static readonly Type Selector = typeof(EditorWindow).Assembly.GetType("UnityEditor.ObjectSelector", true);
        /// <summary>Binding for the object selector overload that takes an edited object and both picker callbacks.</summary>
        private static readonly MethodInfo ShowMethod = Selector.GetMethod("Show",
            BindingFlags.Instance | BindingFlags.NonPublic, null, new[]
            {
                typeof(Object), typeof(Type), typeof(Object), typeof(bool), typeof(List<int>),
                typeof(Action<Object>), typeof(Action<Object>), typeof(bool)
            }, null);

        /// <summary>Opens the Unity object picker and forwards selection changes and the final choice to the supplied callbacks.</summary>
        internal static void Show(Object current, Type requiredType, bool allowSceneObjects = true,
            Action<Object> onSelectorClosed = null, Action<Object> onSelectionChanged = null)
        {
            if (ShowMethod == null) throw new MissingMethodException(Selector.FullName, "Show");
            ShowMethod.Invoke(EditorWindow.GetWindow(Selector), new object[]
            {
                current, requiredType, null, allowSceneObjects, null, onSelectorClosed, onSelectionChanged, true
            });
        }
    }
}
