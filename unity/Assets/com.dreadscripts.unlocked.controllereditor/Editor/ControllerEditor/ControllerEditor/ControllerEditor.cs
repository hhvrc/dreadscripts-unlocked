using UnityEditor;

namespace DreadScripts.ControllerEditor
{
    internal partial class ControllerEditor : EditorWindow, IHasCustomMenu
    {
        public void AddItemsToMenu(GenericMenu menu)
        {
            var settings = EditorSettings.Instance;
            menu.AddItem(new UnityEngine.GUIContent("Legacy Dropdown"), settings.useLegacyDropdown,
                () => settings.useLegacyDropdown.value = !settings.useLegacyDropdown);
            menu.AddItem(new UnityEngine.GUIContent("Settings"), false, ControllerEditorWindow.ShowWindow);
            menu.AddSeparator("");
            menu.AddItem(new UnityEngine.GUIContent("Expand Tabs"), false, () => SetTabs(true));
            menu.AddItem(new UnityEngine.GUIContent("Collapse Tabs"), false, () => SetTabs(false));
        }

        internal void SetTabs(bool expanded)
        {
            var s = EditorSettings.Instance;
            foreach (var setting in new[] { s.editingTransitions, s.editingStates, s.editingController,
                s.showTransitionSettings, s.showTransitionConditions, s.showTransitionsCount,
                s.showStateCount, s.showStateSettings, s.showVRCDrivers, s.showVRCTracking })
                setting.value = expanded;
            graphActionsExpanded = parametersExpanded = browseLayers = expanded;
            Repaint();
        }

        private void OnSelectionChange()
        {
            ActiveController = AnimatorGraphReflection.GraphAccessors.AnimatorController;
            if (ActiveController)
            {
                PullRootStateMachineFromGraph();
                PullActiveStateMachineFromGraph();
            }
            else
            {
                rootStateMachine = null;
                activeStateMachine = null;
            }
            SyncSelection();
        }
    }
}
