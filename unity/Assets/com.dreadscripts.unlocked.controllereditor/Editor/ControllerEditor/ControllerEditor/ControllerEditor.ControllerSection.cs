using System.Collections.Generic;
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
                            // The text field and the 12px popup beside it are one composite control:
                            // "textfielddropdowntext" is the body, "textfielddropdown" the arrow. The
                            // popup is drawn with no selection (-1) so it never shows a current value --
                            // it exists only to write a parameter name into the field.
                            EditorGUIUtility.labelWidth = 40f;
                            actionSourceName = EditorGUILayout.TextField(string.Empty, actionSourceName, "textfielddropdowntext");
                            EditorGUIUtility.labelWidth = 0f;

                            EditorGUI.BeginChangeCheck();
                            int picked = EditorGUILayout.Popup(-1, parameterNames ?? new string[0], "textfielddropdown", GUILayout.Width(12f));
                            if (EditorGUI.EndChangeCheck())
                            {
                                actionSourceName = parameterNames[picked];
                            }
                        }

                        if (needsTagField && actionScope != ActionMode.LayersTaggedWith)
                        {
                            actionFilterText = EditorGUILayout.TextField(actionFilterText);
                        }

                        if (needsReplacementName)
                        {
                            GUILayout.Label("With", GUILayout.Width(32f));

                            EditorGUIUtility.labelWidth = 40f;
                            actionReplacementName = EditorGUILayout.TextField(string.Empty, actionReplacementName, "textfielddropdowntext");
                            EditorGUIUtility.labelWidth = 0f;

                            EditorGUI.BeginChangeCheck();
                            int picked = EditorGUILayout.Popup(-1, parameterNames ?? new string[0], "textfielddropdown", GUILayout.Width(12f));
                            if (EditorGUI.EndChangeCheck())
                            {
                                actionReplacementName = parameterNames[picked];
                            }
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

                        bool blocked = (needsSourceName && string.IsNullOrWhiteSpace(actionSourceName))
                            || (needsReplacementName && string.IsNullOrWhiteSpace(actionReplacementName))
                            || (needsTagField && string.IsNullOrWhiteSpace(actionFilterText))
                            || (selectedAction == ControllerAction.Copy && copyDestination == MoveDestination.Controller
                                && !actionTargetController);
                        using (new EditorGUI.DisabledScope(blocked))
                            if (GUILayout.Button("Apply", EditorStyles.miniButton, GUILayout.Width(140))) ApplyControllerAction();
                    }
                    EditorGUILayout.Space();
                    EditorUtils.Separator();
                    EditorGUILayout.Space();
                    DrawControllerInventory(ActiveController);
                    if (GUILayout.Button("Controller Audit"))
                        ControllerAudit.OpenFor(ActiveController);
                }
            }
        }

        private static AnimatorController inventoryOwner;

        private static void InvalidateInventory()
        {
            inventoryOwner = null;
            assetInventory = default;
        }

        private void DrawControllerInventory(AnimatorController controller)
        {
            bool editable = controller && AssetDatabase.IsOpenForEdit(controller);
            using (new GUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                bool defaults = EditorUtils.ToggleButton(writeDefaultsPanelOpen, "Write Defaults", EditorStyles.toolbarButton);
                if (defaults != writeDefaultsPanelOpen)
                {
                    writeDefaultsPanelOpen = defaults;
                    subAssetPanelOpen = false;
                    InvalidateInventory();
                }
                bool assets = EditorUtils.ToggleButton(subAssetPanelOpen, "Explore Controller Sub-Assets", EditorStyles.toolbarButton);
                if (assets != subAssetPanelOpen)
                {
                    subAssetPanelOpen = assets;
                    writeDefaultsPanelOpen = false;
                    InvalidateInventory();
                }
                using (new EditorGUI.DisabledScope(!editable))
                    if (GUILayout.Button("Cleanup unused Sub-Assets", EditorStyles.toolbarButton))
                        ControllerAudit.Cleanup(this, controller, InvalidateInventory);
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

            subAssetTabIndex = GUILayout.Toolbar(Mathf.Max(0, subAssetTabIndex),
                EditorUtils.contents.animatorElementTypes, EditorStyles.toolbarButton);
            IEnumerable<Object> items = subAssetTabIndex switch
            {
                0 => assetInventory.stateMachines,
                1 => assetInventory.states,
                2 => assetInventory.transitions,
                3 => assetInventory.blendTrees,
                4 => assetInventory.behaviours,
                _ => assetInventory.others
            };
            foreach (var asset in items)
            {
                if (!asset) continue;
                using var row = new GUILayout.HorizontalScope();
                string label = string.IsNullOrEmpty(asset.name) ? asset.GetType().Name : asset.name;
                bool selected = Selection.activeObject == asset;
                if (GUILayout.Button("- " + label, selected ? EditorUtils.styles.linkLabel : GUI.skin.label))
                    Selection.activeObject = selected ? null : asset;
                GUILayout.FlexibleSpace();
                using var disabled = new EditorGUI.DisabledScope(!editable || !AssetDatabase.IsSubAsset(asset));
                ControllerAudit.DrawAssetActions(this, controller, asset, label, InvalidateInventory, true);
            }
        }

        private static void DrawDefaultsColumn(AnimatorController controller, bool enabled)
        {
            using var column = new GUILayout.VerticalScope();
            if (GUILayout.Button(enabled ? "Set All On" : "Set All Off"))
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
                if (GUILayout.Button(enabled ? ">" : "<", GUILayout.Width(22)))
                {
                    ControllerAudit.ApplyWriteDefaults(new[] { state }, !enabled);
                    GUIUtility.ExitGUI();
                }
                if (!enabled) EditorGUILayout.ObjectField(state, typeof(AnimatorState), false);
            }
        }
    }
}
