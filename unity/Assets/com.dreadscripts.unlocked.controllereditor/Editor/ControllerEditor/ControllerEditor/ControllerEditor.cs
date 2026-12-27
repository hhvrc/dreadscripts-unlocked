// Reconstructed from: reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/ControllerEditor.cs
// Audit status: UNAUDITED

using UnityEditor;

namespace DreadScripts.ControllerEditor
{
    internal partial class ControllerEditor : EditorWindow, IHasCustomMenu
    {
        internal const string ManualUrl = "https://notes.sleightly.dev/controllereditor/";

        internal static void AddHelpLinks(GenericMenu menu)
        {
            menu.AddItem(new UnityEngine.GUIContent("Documentation"), false, () => UnityEngine.Application.OpenURL(ManualUrl));
            foreach (var (label, url) in extraMenuLinks)
                menu.AddItem(new UnityEngine.GUIContent(label), false, () => UnityEngine.Application.OpenURL(url));
            menu.AddItem(new UnityEngine.GUIContent("Changelog"), false,
                () => UnityEngine.Application.OpenURL("https://github.com/hhvrc/dreadscripts-unlocked/blob/main/CHANGELOG.md"));
        }

        public void AddItemsToMenu(GenericMenu menu)
        {
            menu.AddItem(new UnityEngine.GUIContent("Instructions"), false, () => UnityEngine.Application.OpenURL(ManualUrl));
            menu.AddSeparator("");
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
            var host = AnimatorGraphReflection.GraphAccessors.Tool;
            ActiveController = AnimatorGraphReflection.GraphAccessors.ControllerFor(host);
            if (ActiveController)
            {
                var graph = AnimatorGraphReflection.GraphAccessors.StateGraphFor(host);
                RootStateMachine = AnimatorGraphReflection.GraphAccessors.RootFor(graph);
                ActiveStateMachine = AnimatorGraphReflection.GraphAccessors.MachineFor(graph);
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
