// Reconstructed from: reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/ControllerEditor.cs
//
//   DrawBehavioursAndCosmeticsTab -> DrawBehavioursAndCosmeticsTab, line 3270
//
// Line numbers are relative to the decompiled snapshot audited on 2026-12-27; the member names are
// the durable reference.
//
// DELIBERATE DEVIATION
// * The single export method is split into one method per box, with DrawToggleHeader shared by the
//   five headers that have an Enabled button. The export's returns at lines 3383-3386, 3479-3482 and
//   3594 all end the method, so the early returns here skip nothing.
// * Animation overrides are also cleared on every draw while the Animation Window section is
//   disabled. The export clears them only when Overriding changes (lines 3356-3363).
// * ClearAnimationOverrides also destroys the preview object and refreshes the overridden window.
// * Toggling Graph Colors calls EditorSettings.onGraphBackgroundChanged, which requests a repaint. The
//   export calls ApplyGraphBackground (line 15049).
//
// NOTES
// DrawNodeColorField is in ControllerEditorWindow.Defaults.cs.
//
// Audit status: VERIFIED -- diffed statement by statement against lines 3335-3603 (2026-12-27): every
// setting, label, tooltip, range, disabled group, foldout and their order. ClearAnimationOverrides and
// the background hook were read. Source comparison only; not run in Unity.

using DreadScripts.Common;
using UnityEditor;
using UnityEngine;

namespace DreadScripts.ControllerEditor
{
    internal partial class ControllerEditorWindow
    {
        /// <summary>
        /// Draws the first tab: which of the tool's editor-window behaviours are active, and how the
        /// Animator window is decorated.
        /// </summary>
        private static void DrawBehavioursAndCosmeticsTab()
        {
            DrawAnimationWindowSection();
            DrawAnimatorWindowSection();
        }

        /// <summary>
        /// The Animation window integrations, behind a master on/off switch. Unlike every other
        /// section here these change what the *Animation* window does, not how the Animator window
        /// looks, which is why they sit apart at the top.
        /// </summary>
        private static void DrawToggleHeader(ref bool expanded, string title, BoolSetting setting, System.Action onChange = null)
        {
            using (new GUILayout.HorizontalScope())
            {
                expanded = EditorGUILayout.Foldout(expanded, title);
                GUILayout.FlexibleSpace();
                bool active = setting.value;
                using (new GUIColorScope(GUIColorScope.ColoringType.BG, active, Color.green, Color.grey))
                {
                    void Toggle() => setting.value = Common.EditorGuiUtils.ToggleButton(active, active ? "Enabled" : "Disabled");
                    if (onChange != null)
                    {
                        using (new SettingsChangeScope(onChange)) Toggle();
                    }
                    else Toggle();
                }
            }
        }

        /// <summary>Draws the Animation window settings and clears overrides when the integration is disabled.</summary>
        private static void DrawAnimationWindowSection()
        {
            using (new GUILayout.VerticalScope(GUI.skin.box))
            {
                DrawToggleHeader(ref animationWindowExpanded, "Animation Window", EditorSettings.Instance.aw_active);
                if (!EditorSettings.Instance.aw_active) ControllerEditor.ClearAnimationOverrides();

                if (!animationWindowExpanded)
                {
                    return;
                }

                using (new EditorGUI.DisabledScope(!EditorSettings.Instance.aw_active))
                {
                    using (new IndentedLayoutScope())
                    {
                        using (new GUILayout.HorizontalScope())
                        {
                            EditorGUI.BeginChangeCheck();
                            EditorSettings.Instance.aw_enableOverride.Draw(new GUIContent("Overriding", "Allows you to explicitly set the controller for selecting clips, and explicitly set the root to change what the paths are relative to."));
                            if (EditorGUI.EndChangeCheck())
                            {
                                ControllerEditor.ClearAnimationOverrides();
                            }

                            EditorSettings.Instance.aw_enablePropertyEditing.Draw(new GUIContent("Edit Property", "Allows you to drag and drop objects to properties and to edit the properties of the curves with right-click context menu."));
                        }

                        using (new GUILayout.HorizontalScope())
                        {
                            EditorSettings.Instance.aw_enableGameObjectDND.Draw(new GUIContent("Drag & Drop", "Allows you to drag and drop GameObjects to the animation window to add them as a new curve."));
                            EditorSettings.Instance.aw_autoSwitchClip.Draw(new GUIContent("Auto-Switch Clip", "Automatically switch the clip in the animation window when selecting a state."));
                        }

                        using (new GUILayout.HorizontalScope())
                        {
                            EditorSettings.Instance.aw_warnPropertyMerge.Draw(new GUIContent("Property Merge Log", "Warn in the console when merging properties through property modification."));
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Everything the tool changes about the Animator window, grouped the way the window itself
        /// is: layers, parameters, transitions, nodes, colours.
        /// </summary>
        private static void DrawAnimatorWindowSection()
        {
            using (new GUILayout.VerticalScope(GUI.skin.box))
            {
                using (new FoldoutScope(ref animatorWindowExpanded, "Animator Window"))
                {
                    if (!animatorWindowExpanded)
                    {
                        return;
                    }

                    DrawLayerOptions();
                    DrawParameterOptions();
                    DrawTransitionOptions();
                    DrawNodeOptions();
                    DrawColorOptions();
                }
            }
        }

        private static void DrawLayerOptions()
        {
            using (new GUILayout.VerticalScope(GUI.skin.box))
            {
                using (new FoldoutScope(ref layersExpanded, "Layers"))
                {
                    if (!layersExpanded)
                    {
                        return;
                    }

                    EditorSettings.Instance.categoryBaseName.Draw(new GUIContent("Uncategorized Name", "Name of the category for layers without a category."), true, true);
                    EditorSettings.Instance.categoryDelimiter.Draw(new GUIContent("Category Delimiter", "The character used to separate categories in the layer view."), true, true);

                    using (new GUILayout.HorizontalScope())
                    {
                        EditorSettings.Instance.displayCategoryView.Draw(new GUIContent("Category View", "Displays options to view layers in categories."));
                        EditorSettings.Instance.displayLayerCompactView.Draw(new GUIContent("Compact View", "Displays a button to view layers in a compact manner."));
                    }

                    using (new GUILayout.HorizontalScope())
                    {
                        EditorSettings.Instance.displayLayerIndex.Draw(new GUIContent("Layer Index", "Shows a small number on the layer's GUI for the layer's index in the list of layers."));
                        EditorSettings.Instance.autoFrameLayer.Draw(new GUIContent("Auto-Frame Layer", "Upon selecting a layer, automatically frame the statemachine. Behaviour is similar to pressing 'A' after clicking the graph."));
                    }
                }
            }
        }

        private static void DrawParameterOptions()
        {
            using (new GUILayout.VerticalScope(GUI.skin.box))
            {
                using (new FoldoutScope(ref parametersExpanded, "Parameters"))
                {
                    if (!parametersExpanded)
                    {
                        return;
                    }

                DrawToggleHeader(ref typeIndicatorExpanded, "Type Indicator", EditorSettings.Instance.displayParameterType);

                    using (new EditorGUI.DisabledScope(!EditorSettings.Instance.displayParameterType))
                    {
                        if (typeIndicatorExpanded)
                        {
                            using (new IndentedLayoutScope())
                            {
                                EditorSettings.Instance.capitalParameterIndicator.Draw(new GUIContent("Capital Letters", "Changes 'f' to 'F' and 'i' to 'I'"));
                                EditorSettings.Instance.parameterLabelFontStyle.DrawEnumPopup<FontStyle>(new GUIContent("Font style", "The font style of the parameter indicators."));
                                EditorSettings.Instance.parameterLabelColor.Draw(new GUIContent("Font Color", "The color of the parameter indicators. Supports Alpha."), true);
                            }
                        }
                    }
                }
            }
        }

        private static void DrawTransitionOptions()
        {
            using (new GUILayout.VerticalScope(GUI.skin.box))
            {
                using (new FoldoutScope(ref transitionsExpanded, "Transitions"))
                {
                    if (!transitionsExpanded)
                    {
                        return;
                    }

                    using (new GUILayout.HorizontalScope())
                    {
                        using (new GUILayout.VerticalScope())
                        {
                            EditorSettings.Instance.autoReverseModes.Draw(new GUIContent("Auto Reverse Mode", "Reverse Transitions should also reverse the condition modes"));
                            EditorSettings.Instance.animateInboundEdges.Draw(new GUIContent("Animate In Transitions", "Incoming transitions to selected states get animated."));
                        }

                        using (new GUILayout.VerticalScope())
                        {
                            EditorSettings.Instance.reverseModifiesValues.Draw(new GUIContent("Reverse Adjusts Values", "Reversing a condition will also modify its values appropriately. Hold CTRL to temporarily flip this setting while reversing"));
                            EditorSettings.Instance.animateOutboundEdges.Draw(new GUIContent("Animate Out Transitions", "Outgoing transitions from selected states get animated."));
                        }
                    }

                    // The range is signed because the ratio is measured from the midpoint of the
                    // edge: -1 puts the arrowhead at the source end, +1 at the destination.
                    EditorSettings.Instance.arrowLerpRatio.DrawSlider(new GUIContent("Arrow Location", "Where the arrow exists on transitions."), -1f, 1f, true);
                }
            }
        }

        private static void DrawNodeOptions()
        {
            using (new GUILayout.VerticalScope(GUI.skin.box))
            {
                using (new FoldoutScope(ref nodesExpanded, "Nodes"))
                {
                    if (!nodesExpanded)
                    {
                        return;
                    }

                    using (new GUILayout.HorizontalScope())
                    {
                        EditorSettings.Instance.switchDoubleClick.Draw(new GUIContent("Alternate Double Click", "Switch Double click's behaviour on states. Ctrl Double Click will do the other behaviour"));
                        EditorSettings.Instance.stateCosmetics.DrawEnumPopup<StateCosmeticOptions>("State Extras", true);
                    }
                }
            }
        }

        private static void DrawColorOptions()
        {
            using (new GUILayout.VerticalScope(GUI.skin.box))
            {
                using (new FoldoutScope(ref colorsExpanded, "Colors"))
                {
                    if (!colorsExpanded)
                    {
                        return;
                    }

                    DrawTransitionColors();
                    DrawGraphColors();
                    DrawNodeColors();
                }
            }
        }

        private static void DrawTransitionColors()
        {
            using (new GUILayout.VerticalScope(GUI.skin.box))
            {
                DrawToggleHeader(ref transitionColorsExpanded, "Transition Colors", EditorSettings.Instance.cosmeticTransitionsActive);

                using (new EditorGUI.DisabledScope(!EditorSettings.Instance.cosmeticTransitionsActive))
                {
                    if (transitionColorsExpanded)
                    {
                        using (new IndentedLayoutScope())
                        {
                            EditorSettings.Instance.normalTransitionColor.Draw("Normal Transition", true);
                            EditorSettings.Instance.entryTransitionColor.Draw("Entry Transition", true);
                            EditorSettings.Instance.selectedTransitionColor.Draw("Selected Transition", true);
                            EditorSettings.Instance.baseTransitionColor.Draw("Base Transition", true);
                        }
                    }
                }
            }
        }

        private static void DrawGraphColors()
        {
            using (new GUILayout.VerticalScope(GUI.skin.box))
            {
                DrawToggleHeader(ref graphColorsExpanded, "Graph Colors", EditorSettings.Instance.cosmeticGraphActive, () => EditorSettings.onGraphBackgroundChanged?.Invoke());

                using (new EditorGUI.DisabledScope(!EditorSettings.Instance.cosmeticGraphActive))
                {
                    if (!graphColorsExpanded)
                    {
                        return;
                    }

                    using (new IndentedLayoutScope())
                    {
                        using (new GUILayout.HorizontalScope())
                        {
                            // The background is either a flat colour or a texture, never both, so
                            // the two settings share one row and the "T" toggle picks which is live.
                            if (EditorSettings.Instance.graphBackgroundIsTexture)
                            {
                                EditorSettings.Instance.graphBackgroundTexture.Draw("Background", false, GUILayout.Height(17f), GUILayout.ExpandWidth(expand: true));
                            }
                            else
                            {
                                EditorSettings.Instance.gridBackgroundColor.Draw("Background", false);
                            }

                            EditorSettings.Instance.graphBackgroundIsTexture.value = Common.EditorGuiUtils.ToggleButton(
                                EditorSettings.Instance.graphBackgroundIsTexture,
                                new GUIContent("T", "Use Texture"),
                                GUI.skin.button,
                                GUILayout.Width(18f),
                                GUILayout.Height(18f));

                            if (EditorUtils.styles.IconButton(EditorUtils.contents.reset))
                            {
                                if (EditorSettings.Instance.graphBackgroundIsTexture)
                                {
                                    EditorSettings.Instance.graphBackgroundTexture.Reset();
                                }
                                else
                                {
                                    EditorSettings.Instance.gridBackgroundColor.Reset();
                                }
                            }
                        }

                        // Only the pair matching the current skin is offered, because the Animator
                        // window's grid patch reads whichever pair the skin selects and the other
                        // two would be edits with no visible result.
                        if (EditorGUIUtility.isProSkin)
                        {
                            EditorSettings.Instance.gridMinorDarkColor.Draw("Minor Line", true);
                            EditorSettings.Instance.gridMajorDarkColor.Draw("Major Line", true);
                        }
                        else
                        {
                            EditorSettings.Instance.gridMinorLightColor.Draw("Minor Line", true);
                            EditorSettings.Instance.gridMajorLightColor.Draw("Major Line", true);
                        }
                    }
                }
            }
        }

        private static void DrawNodeColors()
        {
            using (new GUILayout.VerticalScope(GUI.skin.box))
            {
                DrawToggleHeader(ref nodeColorsExpanded, "Node Colors", EditorSettings.Instance.cosmeticNodesActive);

                using (new EditorGUI.DisabledScope(!EditorSettings.Instance.cosmeticNodesActive))
                {
                    if (!nodeColorsExpanded)
                    {
                        return;
                    }

                    using (new IndentedLayoutScope())
                    {
                        DrawNodeColorField(EditorSettings.Instance.normalStateNodeColor, "State Node");
                        DrawNodeColorField(EditorSettings.Instance.machineStateNodeColor, "Machine Node");
                        DrawNodeColorField(EditorSettings.Instance.defaultStateNodeColor, "Default Node");
                        DrawNodeColorField(EditorSettings.Instance.anyStateNodeColor, "AnyState Node");
                        DrawNodeColorField(EditorSettings.Instance.entryStateNodeColor, "Entry Node");
                        DrawNodeColorField(EditorSettings.Instance.exitStateNodeColor, "Exit Node");
                    }
                }
            }
        }
    }
}
