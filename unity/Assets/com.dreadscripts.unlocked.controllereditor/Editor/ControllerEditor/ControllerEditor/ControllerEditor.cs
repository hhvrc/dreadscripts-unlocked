// Reconstructed from: reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/ControllerEditor.cs
//
//   AddItemsToMenu -> same, line 7788
//   GetAnnotation -> SetTabs, line 8480
//
// Line numbers are relative to the decompiled snapshot at the time of the port;
// the member names are the durable reference.
//
// DELIBERATE DEVIATION
// AddItemsToMenu: the shipped menu has a separator between Legacy Dropdown and Settings (export
// 7799). The port has none there, so the two items share a group. Labels, order, the checked state
// and the four callbacks otherwise match 7788-7810.
// SetTabs: shipped as a static method that writes the ten settings inside one
// EditorSettings.SettingsChangeScope (8482). The port is an instance method, writes the same ten
// settings inside a SettingsDeferScope, also sets graphActionsExpanded, parametersExpanded and
// browseLayers, and repaints. Both scopes collapse the writes into one save. The change check is not
// needed, because each setting requests a save itself. The ten settings are the same set as 8484-8511.
//
// NOTES
// AddHelpLinks covers only the Documentation, extra link and Changelog items of ReadVisitor (export
// 9852, items at 9887-9927). It is not claimed above because the rest of that method is not ported
// here. The isLicensed test around the extra links and Changelog is gone, the Changelog URL points
// at this repository instead of the vendor one, and the Samples/ submenu branch for more than one
// extra link is flattened. extraMenuLinks has one entry, so that branch is not reachable today.
// OnSelectionChange has no counterpart in the export, which subscribes SyncSelection to
// Selection.selectionChanged (7556-7557) and calls it from OnFocus (7473). Unity sends
// OnSelectionChange only to a visible tab and sends OnFocus when a hidden tab is shown, so the window
// resyncs before it is used.
//
// Audit status: PARTIAL -- 2026-12-28: AddItemsToMenu, SetTabs and AddHelpLinks were compared with
// export 7788-7810, 8480-8513 and 9887-9927. Not run in Unity. Open:
// * No reason is recorded for the missing separator before Settings (export 7799).

using DreadScripts.Common;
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
            using (new SettingsDeferScope())
            {
                foreach (var setting in new[] { s.editingTransitions, s.editingStates, s.editingController,
                    s.showTransitionSettings, s.showTransitionConditions, s.showTransitionsCount,
                    s.showStateCount, s.showStateSettings, s.showVRCDrivers, s.showVRCTracking })
                    setting.value = expanded;
            }
            graphActionsExpanded = parametersExpanded = browseLayers = expanded;
            Repaint();
        }

        private void OnSelectionChange()
        {
            var host = AnimatorGraphReflection.GraphAccessors.Tool;
            ActiveController = AnimatorGraphReflection.GraphAccessors.ControllerFor(host);
            if (ActiveController)
            {
                RootStateMachine = AnimatorGraphReflection.GraphAccessors.RootStateMachine;
                ActiveStateMachine = AnimatorGraphReflection.GraphAccessors.ActiveStateMachine;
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
