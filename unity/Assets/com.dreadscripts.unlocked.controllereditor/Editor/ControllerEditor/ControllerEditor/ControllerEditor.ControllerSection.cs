// Reconstructed from: reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/ControllerEditor.cs
//
//   DrawControllerSection -> same, line 8771
//   DrawControllerTools -> DrawControllerInventory, line 8914
//   DrawSubAssetRow -> dissolved into DrawControllerInventory, line 9053
//   ResetAssetInventory -> CloseInventory, line 9028
//   RefreshSubAssetPanel -> dissolved into DrawControllerInventory, line 9016
//   RefreshWriteDefaultsPanel -> dissolved into DrawControllerInventory, line 9022
//
// Line numbers are relative to the decompiled snapshot at the time of the port;
// the member names are the durable reference.
//
// DELIBERATE DEVIATION
// DrawControllerSection draws the layer browser first when a controller is loaded, and a
// Controller Audit button after the inventory. Neither exists in the shipped method.
// The two identical text field and popup blocks at 10697-10709 and 10716-10726 are one helper,
// ParameterNameField.
// DrawControllerInventory is a rewrite of DrawControllerTools. The button row uses the toolbar style.
// Cleanup is disabled when the asset is not open for edit and goes to ControllerAudit.Cleanup; the
// shipped button calls RemoveUnusedSubAssets then ResetAssetInventory (10805-10808). CloseInventory closes both panels
// and clears the tab as ResetAssetInventory does (17501-17507), but only after a cleanup that changed something.
// The shipped button does it even when nothing was found. Undo and project changes call
// InvalidateInventory, which only drops the cached list.
// If both panel flags were set the port would draw Write Defaults and the shipped code the sub-asset
// list (10811). Each toggle clears the other flag in both, and nothing else writes them.
// The inventory is rebuilt when the controller changes. The shipped code rebuilds on toggle, after
// cleanup, and when the controller is null with Write Defaults open (10842-10845).
// Sub-asset rows: the hide toggle and delete button of DrawSubAssetRow (10906-10916) are drawn by
// ControllerAudit.DrawAssetActions and disabled for a main asset. IsSubAsset is not used because Unity
// can report false for hidden sub-assets, which are the ones the hide toggle must reach. A destroyed entry is skipped;
// the shipped code resets the tab to 0 and repaints (10921-10922).
// Write Defaults columns: DrawCenteredTitle, the Space before it and DrawVerticalSeparator (10868)
// are replaced by a bold label. Set All and the per-state buttons call ControllerAudit and then
// ExitGUI. The per-state button is 22 wide; the shipped one does not expand (10861, 10881). The
// state field is an ObjectField in place of ObjectLinkButton.
//
// NOTES
// Matching export 10646-10787 in DrawControllerSection: the editingController test, the disabled
// scope on a null controller, the box, the four operand flags per action, every label, width and
// tooltip, the order of the fields, the MoveMode and MoveDestination popups, the second row and the
// four terms of the Apply disable test. Apply, Cleanup, the Write Defaults buttons and the sub-asset
// name buttons use Common.EditorGuiUtils.Button, a false-valued toggle with a link cursor like the
// shipped EditorUtils.Button (5523, 5554). The licence predicate at 10656-10663 is not ported.
// SetAllWriteDefaults (export 17526) and SetWriteDefaults (17538) are replaced by ControllerAudit.SetWriteDefaults
// and ApplyWriteDefaults. See ControllerAudit.cs for both mappings and the state name comparison.
// DrawDefaultsColumn and the inventoryOwner field have no export counterpart.
//
// Audit status: VERIFIED -- DrawControllerSection was compared statement by statement with export
// 10646-10787 and DrawControllerInventory and DrawDefaultsColumn with 10789-10923 and 17501-17523
// (2026-12-28). ForTab matches the six cases at 10816-10833. Not run in Unity.
// ControllerAudit.cs and ControllerEditor.LayerBrowser.cs have their own reviews.

using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace DreadScripts.ControllerEditor
{
    internal partial class ControllerEditor : EditorWindow
    {
        private void DrawControllerSection()
        {
            if (!EditorSettings.Instance.editingController)
            {
                return;
            }

            if (ActiveController) DrawLayerBrowser();

            // The whole section is greyed out with no controller loaded. EditorGUI.DisabledScope
            // is self-balancing, so this is a scope rather than the Begin/End pair used further
            // down; see the file header for why it was omitted until ActiveController landed.
            using (new EditorGUI.DisabledScope(ActiveController == null))
            {
                using (new GUILayout.VerticalScope(GUI.skin.box))
                {
                    // The licence gate sat here, inside the box and before anything else. Dropped.

                    // Which operands the chosen action needs. Named for what they gate rather than for
                    // the flag/flag2/flag3/flag4 the decompiler produced.
                    bool needsSourceName = false;      // the "from" parameter name
                    bool needsReplacementName = false; // the "to" parameter name, plus the word "With"
                    bool needsTagField = false;        // the free-text tag
                    bool needsScopeSelector = false;   // the word "In" and the ActionMode popup

                    using (new GUILayout.HorizontalScope())
                    {
                        selectedAction = (ControllerAction)EditorGUILayout.EnumPopup(
                            selectedAction, GUILayout.Width(selectedAction.GetTextWidth() + 28f));

                        switch (selectedAction)
                        {
                            case ControllerAction.ReplaceParameter:
                                needsSourceName = true;
                                needsReplacementName = true;
                                needsScopeSelector = true;
                                break;

                            case ControllerAction.RemoveParameter:
                                needsSourceName = true;
                                needsScopeSelector = true;
                                break;

                            case ControllerAction.RemoveTag:
                                needsSourceName = true;
                                needsScopeSelector = true;
                                break;

                            case ControllerAction.Copy:
                                // Copy carries its own source and destination pickers, below.
                                break;

                            case ControllerAction.RemoveLayersWithTag:
                                // Always runs over the whole controller, so it takes a tag and no scope.
                                needsTagField = true;
                                break;

                            default:
                                // TagCurrentLayerWith: a tag, applied to the selected layer.
                                needsTagField = true;
                                break;
                        }

                        // A scoped action pointed at tagged layers needs somewhere to type the tag too.
                        if (needsScopeSelector && actionScope == ActionMode.LayersTaggedWith)
                        {
                            needsTagField = true;
                        }

                        if (needsSourceName)
                        {
                            actionSourceName = ParameterNameField(actionSourceName);
                        }

                        if (needsTagField && actionScope != ActionMode.LayersTaggedWith)
                        {
                            actionFilterText = EditorGUILayout.TextField(actionFilterText);
                        }

                        if (needsReplacementName)
                        {
                            GUILayout.Label("With", GUILayout.Width(32f));

                            actionReplacementName = ParameterNameField(actionReplacementName);
                        }

                        if (needsScopeSelector)
                        {
                            GUILayout.Label("In", GUILayout.Width(15f));
                            actionScope = (ActionMode)EditorGUILayout.EnumPopup(actionScope, GUILayout.Width(140f));
                        }

                        // The other half of the tag field: after the scope popup, so the row reads
                        // "In [Layers Tagged With] [tag]".
                        if (needsTagField && actionScope == ActionMode.LayersTaggedWith)
                        {
                            actionFilterText = EditorGUILayout.TextField(actionFilterText);
                        }

                        if (selectedAction == ControllerAction.Copy)
                        {
                            // Copy uses MoveMode rather than ActionMode for its source -- the same first
                            // three scopes, minus the state-machine one, which has no meaning when whole
                            // layers are being copied. See MoveMode's header on the shared ordinals.
                            copySourceScope = (MoveMode)EditorGUILayout.EnumPopup(
                                copySourceScope, GUILayout.Width(copySourceScope.GetTextWidth() + 28f));

                            if (copySourceScope == MoveMode.LayersTaggedWith)
                            {
                                needsTagField = true;
                                actionFilterText = EditorGUILayout.TextField(actionFilterText);
                            }

                            GUILayout.Label("To", GUILayout.Width(20f));

                            // copyDestination is the one instance field in this method; the Copy panel's
                            // destination is per-window and resets with it. See ControllerEditor.State.cs.
                            copyDestination = (MoveDestination)EditorGUILayout.EnumPopup(
                                copyDestination, GUILayout.Width(copyDestination.GetTextWidth() + 28f));

                            if (copyDestination == MoveDestination.Controller)
                            {
                                actionTargetController = (UnityEditor.Animations.AnimatorController)EditorGUILayout.ObjectField(
                                    actionTargetController, typeof(UnityEditor.Animations.AnimatorController), false);
                            }
                        }
                    }

                    using (new GUILayout.HorizontalScope())
                    {
                        if (selectedAction == ControllerAction.RemoveParameter || selectedAction == ControllerAction.ReplaceParameter)
                        {
                            matchWholeWord = EditorGUILayout.Toggle(
                                new GUIContent("Match Whole Word", "Apply to parameters that match exactly. Otherwise apply to parameters that contain it"),
                                matchWholeWord);
                        }
                        else if (selectedAction == ControllerAction.Copy)
                        {
                            addRequiredParameters = EditorGUILayout.Toggle(
                                new GUIContent("Add Required Parameters", "Add the parameters used by the Source to the destination Controller. Adds Suffix if Suffix isn't empty."),
                                addRequiredParameters, GUILayout.Width(180f));

                            GUILayout.FlexibleSpace();

                            EditorGUIUtility.labelWidth = 50f;
                            copiedParameterSuffix = EditorGUILayout.TextField(
                                new GUIContent("Suffix:", "Add a Suffix to all the Parameters in the newly copied layers. Adds a Suffix to the added parameters if enabled."),
                                copiedParameterSuffix);
                            EditorGUIUtility.labelWidth = 0f;
                        }
                        else
                        {
                            // No options for this action; the flexible space is what right-aligns the
                            // Apply button in the shipped layout.
                            GUILayout.FlexibleSpace();
                        }

                        bool blocked = (needsSourceName && string.IsNullOrEmpty(actionSourceName))
                            || (needsReplacementName && string.IsNullOrEmpty(actionReplacementName))
                            || (needsTagField && string.IsNullOrEmpty(actionFilterText))
                            || (selectedAction == ControllerAction.Copy && copyDestination == MoveDestination.Controller
                                && !actionTargetController);
                        using (new EditorGUI.DisabledScope(blocked))
                            if (Common.EditorGuiUtils.Button("Apply", EditorStyles.miniButton, GUILayout.Width(140))) ApplyControllerAction();
                    }
                    EditorGUILayout.Space();
                    Common.SharedEditorUtils.Separator();
                    EditorGUILayout.Space();
                    DrawControllerInventory(ActiveController);
                    if (GUILayout.Button("Controller Audit"))
                        ControllerAudit.OpenFor(ActiveController);
                }
            }
        }

        private static string ParameterNameField(string value)
        {
            // The text field and the 12px popup beside it are one composite control:
            // "textfielddropdowntext" is the body, "textfielddropdown" the arrow. The
            // popup is drawn with no selection (-1) so it never shows a current value --
            // it exists only to write a parameter name into the field.
            EditorGUIUtility.labelWidth = 40f;
            value = EditorGUILayout.TextField(string.Empty, value, "textfielddropdowntext");
            EditorGUIUtility.labelWidth = 0f;

            EditorGUI.BeginChangeCheck();
            int picked = EditorGUILayout.Popup(-1, parameterNames ?? new string[0], "textfielddropdown", GUILayout.Width(12f));
            return EditorGUI.EndChangeCheck() ? parameterNames[picked] : value;
        }

        private static AnimatorController inventoryOwner;

        private static void InvalidateInventory()
        {
            inventoryOwner = null;
            assetInventory = default;
        }

        private static void CloseInventory()
        {
            InvalidateInventory();
            subAssetTabIndex = -1;
            subAssetPanelOpen = writeDefaultsPanelOpen = false;
        }

        private void DrawControllerInventory(AnimatorController controller)
        {
            bool editable = controller && AssetDatabase.IsOpenForEdit(controller);
            using (new GUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                bool defaults = Common.EditorGuiUtils.ToggleButton(writeDefaultsPanelOpen, "Write Defaults", EditorStyles.toolbarButton);
                if (defaults != writeDefaultsPanelOpen)
                {
                    subAssetTabIndex = -1;
                    writeDefaultsPanelOpen = defaults;
                    subAssetPanelOpen = false;
                    InvalidateInventory();
                }
                bool assets = Common.EditorGuiUtils.ToggleButton(subAssetPanelOpen, "Explore Controller Sub-Assets", EditorStyles.toolbarButton);
                if (assets != subAssetPanelOpen)
                {
                    subAssetTabIndex = -1;
                    subAssetPanelOpen = assets;
                    writeDefaultsPanelOpen = false;
                    InvalidateInventory();
                }
                using (new EditorGUI.DisabledScope(!editable))
                    if (Common.EditorGuiUtils.Button(new GUIContent("Cleanup unused Sub-Assets",
                        "Some Controllers have residue in their Sub-Assets that may be unused, may happen when using this tool. Use this button to clean it up."),
                        EditorStyles.toolbarButton))
                        ControllerAudit.Cleanup(this, controller, CloseInventory);
            }
            if (!controller || !(writeDefaultsPanelOpen || subAssetPanelOpen)) return;
            if (inventoryOwner != controller)
            {
                assetInventory = new ControllerAssetInventory(controller);
                inventoryOwner = controller;
            }
            if (writeDefaultsPanelOpen)
            {
                using var disabled = new EditorGUI.DisabledScope(!editable);
                using var columns = new GUILayout.HorizontalScope();
                DrawDefaultsColumn(controller, true);
                DrawDefaultsColumn(controller, false);
                return;
            }

            subAssetTabIndex = GUILayout.Toolbar(subAssetTabIndex,
                EditorUtils.contents.animatorElementTypes, EditorStyles.toolbarButton);
            var items = assetInventory.ForTab(subAssetTabIndex);
            foreach (var asset in items)
            {
                if (!asset) continue;
                using var row = new GUILayout.HorizontalScope();
                string label = string.IsNullOrEmpty(asset.name) ? asset.GetType().Name : asset.name;
                bool selected = Selection.activeObject == asset;
                if (Common.EditorGuiUtils.Button("- " + label, selected ? EditorUtils.styles.linkLabel : GUI.skin.label))
                    Selection.activeObject = selected ? null : asset;
                GUILayout.FlexibleSpace();
                using var disabled = new EditorGUI.DisabledScope(!editable || AssetDatabase.IsMainAsset(asset));
                ControllerAudit.DrawAssetActions(this, controller, asset, label, InvalidateInventory, true);
            }
        }

        private static void DrawDefaultsColumn(AnimatorController controller, bool enabled)
        {
            using var column = new GUILayout.VerticalScope();
            if (Common.EditorGuiUtils.Button(enabled ? "Set All On" : "Set All Off"))
            {
                ControllerAudit.SetWriteDefaults(controller, new ControllerAssetInventory(controller).states, enabled);
                GUIUtility.ExitGUI();
            }
            GUILayout.Label(enabled ? "Write Defaults On" : "Write Defaults Off", EditorStyles.boldLabel);
            foreach (var state in assetInventory.states)
            {
                if (!state || state.writeDefaultValues != enabled) continue;
                using var row = new GUILayout.HorizontalScope();
                if (enabled) EditorGUILayout.ObjectField(state, typeof(AnimatorState), false);
                if (Common.EditorGuiUtils.Button(enabled ? ">" : "<", null, GUILayout.Width(22)))
                {
                    ControllerAudit.ApplyWriteDefaults(new[] { state }, !enabled);
                    GUIUtility.ExitGUI();
                }
                if (!enabled) EditorGUILayout.ObjectField(state, typeof(AnimatorState), false);
            }
        }
    }
}
