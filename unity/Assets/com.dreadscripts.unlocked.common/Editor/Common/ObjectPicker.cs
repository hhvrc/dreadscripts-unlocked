// Shared by both tools: Unity 2022.3 ObjectSelector callbacks for live updates and final selection.
//   reverse-engineering/export/ADOverhaul2022/DreadScripts/ADOverhaul/ADOEditorUtility.cs
//   reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/EditorUtils.cs
// Audit status: UNAUDITED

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
