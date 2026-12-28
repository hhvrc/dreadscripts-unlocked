// Reconstructed from: reverse-engineering/export/HierarchyPlus/DreadScripts/HierarchyPlus/HierarchyPlus.cs
//
//   scroll -> scroll, line 146
//   colorsFoldout -> showColors, line 148
//   mainColorsFoldout -> showMainColors, line 150
//   miscColorsFolddout -> showMiscColors, line 152
//   iconsFoldout -> showComponents, line 154
//   coloredItemsFoldout -> NOT PORTED, line 156 -- unused
//   hiddenIconsFoldout -> showHiddenTypes, line 158
//   rowShadingFolout -> showRowColors, line 160
//   OpenSettings -> Open, line 180
//   OnGUI -> OnGUI, line 186
//   w_Credit -> DrawCredit, line 339
//   Foldout -> the foldout in DrawHiddenTypes, line 554
//   Foldout -> Foldout, line 559
//   DrawColorSetting -> DrawColor, line 564
//
// Reconstructed from: reverse-engineering/packages/com.dreadscripts.hierarchyplus/Editor/HierarchyPlus.cs
//
//   DrawFoldoutTitle -> DrawSectionHeader, line 584
//
// Line numbers are relative to the decompiled snapshot at the time of the port;
// the member names are the durable reference.
//
// DELIBERATE DEVIATION
// - Refresh Icons reloads the icons when clicked. The original ignores the click and reloads them on
//   every GUI event while the window is open.
// - Indented rows use the shared IndentedLayoutScope, which moves them a few pixels.
// - The credit link does not name the author, who has asked not to be named. It opens the same page.
//
// NOTES
// Icons X Offset is from the published 1.1.0 source. The layout, the Labels section and the other
// newer settings are from the VRLabs source.
//
// LICENCE
// GPL-3.0-only, as the original. See LICENSE in this package.
//
// Audit status: VERIFIED -- compared with the export, the published 1.1.0 source and the VRLabs source
// on 2026-12-28. Layout, labels and menu path match VRLabs. The differences are listed above.

using UnityEditor;
using UnityEngine;
using DreadScripts.Common;

namespace DreadScripts.HierarchyPlus
{
    /// <summary>The settings window.</summary>
    internal sealed class HierarchyPlusWindow : EditorWindow
    {
        private static Vector2 scroll;
        private static bool showColors = true;
        private static bool showMainColors;
        private static bool showRowColors;
        private static bool showMiscColors;
        private static bool showComponents = true;
        private static bool showHiddenTypes;
        private static bool showLabels;
        private static bool showLayerLabel;
        private static bool showTagLabel;

        private static HierarchySettings Settings => HierarchySettings.Instance;

        [MenuItem("DreadTools/HierarchyPlus", false, 366)]
        private static void Open() => GetWindow<HierarchyPlusWindow>("HierarchyPlus Settings");

        private void OnGUI()
        {
            using var defer = new SettingsDeferScope();
            EditorGUI.BeginChangeCheck();
            scroll = EditorGUILayout.BeginScrollView(scroll);
            using (new GUILayout.HorizontalScope())
            {
                Settings.enabled.DrawCheckbox("HierarchyPlus Enabled");
                GUILayout.FlexibleSpace();
                if (GUILayout.Button(new GUIContent("Refresh Icons", "Use this to update the icons in the hierarchy window."),
                        GUILayout.ExpandWidth(false)))
                    ComponentIcons.Refresh();
                SharedEditorUtils.AddLinkCursor();
            }

            using (new GUILayout.VerticalScope(GUI.skin.box)) DrawColors();
            using (new GUILayout.VerticalScope(GUI.skin.box)) DrawComponents();
            using (new GUILayout.VerticalScope(GUI.skin.box)) DrawLabels();

            EditorGUILayout.EndScrollView();
            using (new GUILayout.HorizontalScope())
            {
                GUILayout.FlexibleSpace();
                DrawCredit();
            }

            if (EditorGUI.EndChangeCheck()) EditorApplication.RepaintHierarchyWindow();
        }

        private static IndentedLayoutScope Indent() => new IndentedLayoutScope(15, 15);

        private static void DrawColors()
        {
            DrawSectionHeader("Colors", ref showColors, Settings.colorsEnabled);
            if (!showColors) return;

            using (new EditorGUI.DisabledScope(!Settings.ColorsActive))
            {
                using (new GUILayout.VerticalScope(EditorStyles.helpBox))
                    if (Foldout("Main", ref showMainColors))
                        using (Indent())
                        {
                            DrawColor("Active Icon Tint", Settings.iconTintColor);
                            DrawColor("Inactive Icon Tint", Settings.iconFadedTintColor);
                            DrawColor("Guide Lines", Settings.guideLinesColor, Settings.guideLinesEnabled);
                            DrawColor("Icon Background", Settings.iconBackgroundColor, Settings.iconBackgroundColorEnabled);
                            using (new GUILayout.HorizontalScope())
                            {
                                DrawRadio(Settings.iconBackgroundOverlapOnly);
                                GUILayout.Label("Icon Background On Overlap Only", EditorStyles.label);
                            }
                        }

                using (new GUILayout.VerticalScope(EditorStyles.helpBox))
                    if (Foldout("Row Coloring", ref showRowColors))
                        using (Indent())
                        {
                            DrawColor("Odd Color", Settings.rowOddColor, Settings.rowColoringOddEnabled);
                            DrawColor("Even Color", Settings.rowEvenColor, Settings.rowColoringEvenEnabled);
                        }

                using (new GUILayout.VerticalScope(EditorStyles.helpBox))
                    if (Foldout("Misc", ref showMiscColors))
                        using (Indent())
                        {
                            DrawColor("Misc 1", Settings.colorOne, Settings.colorOneEnabled);
                            DrawColor("Misc 2", Settings.colorTwo, Settings.colorTwoEnabled);
                            DrawColor("Misc 3", Settings.colorThree, Settings.colorThreeEnabled);
                        }
            }
        }

        private static void DrawComponents()
        {
            DrawSectionHeader("Components", ref showComponents, Settings.iconsEnabled);
            if (!showComponents) return;

            using (new EditorGUI.DisabledScope(!Settings.IconsActive))
            using (new GUILayout.VerticalScope())
            {
                EditorGUIUtility.labelWidth = 200;
                Settings.enableContextClick.DrawCheckbox("Enable Context Click");
                Settings.enableDragToggle.DrawCheckbox("Enable Drag-Toggle");
                Settings.showGameObjectIcon.DrawCheckbox("Show GameObject Icon");
                using (new EditorGUI.DisabledScope(!Settings.showGameObjectIcon))
                    Settings.useCustomGameObjectIcon.DrawCheckbox("Use Custom GameObject Icon");
                Settings.showTransformIcon.DrawCheckbox("Show Transform Icon");
                Settings.showNonBehaviourIcons.DrawCheckbox("Show Non-Toggleable Icons");
                Settings.alwaysShowIcons.DrawCheckbox("Always Render Icons");
                Settings.linkCursorOnHover.DrawCheckbox("Link Cursor On Hover");
                Settings.guiXOffset.DrawField("Icons X Offset", false);
                using (new GUILayout.VerticalScope()) DrawHiddenTypes();
                EditorGUIUtility.labelWidth = 0;
            }
        }

        private static void DrawLabels()
        {
            DrawSectionHeader("Labels", ref showLabels, Settings.labelsEnabled);
            if (!showLabels) return;

            using (new EditorGUI.DisabledScope(!Settings.LabelsActive))
            using (new GUILayout.VerticalScope())
            {
                Settings.enableLabelContextClick.DrawCheckbox("Enable Context Click");
                using (new GUILayout.VerticalScope(EditorStyles.helpBox))
                    if (Foldout("Layer Label", ref showLayerLabel))
                        using (Indent())
                        {
                            Settings.layerLabelEnabled.DrawCheckbox("Show Layer Label");
                            Settings.displayDefaultLayerLabel.DrawCheckbox("Show Default Label");
                            Settings.displayLayerIndex.DrawCheckbox("Show Layer Index");
                            Settings.layerLabelWidth.DrawField("Layer Label Width", false);
                        }

                using (new GUILayout.VerticalScope(EditorStyles.helpBox))
                    if (Foldout("Tag Label", ref showTagLabel))
                        using (Indent())
                        {
                            Settings.tagLabelEnabled.DrawCheckbox("Show Tag Label");
                            Settings.displayUntaggedLabel.DrawCheckbox("Show Untagged Label");
                            Settings.tagLabelWidth.DrawField("Tag Label Width", false);
                        }
            }
        }

        private static void DrawHiddenTypes()
        {
            showHiddenTypes = EditorGUILayout.Foldout(showHiddenTypes, new GUIContent("Hidden Types",
                "Hover over an icon to see its type name.\nWrite the type name here to hide the icon from the hierarchy view."), true);
            if (!showHiddenTypes) return;

            using (Indent())
            {
                for (int i = 0; i < Settings.hiddenIconTypes.Length; i++)
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        Settings.hiddenIconTypes[i].Draw(GUIContent.none, false);
                        if (GUILayout.Button("X", EditorStyles.boldLabel, GUILayout.ExpandWidth(false)))
                        {
                            ArrayUtility.RemoveAt(ref Settings.hiddenIconTypes, i);
                            SettingsPersistence.Save();
                            i--;
                        }

                        SharedEditorUtils.AddLinkCursor();
                    }

                if (GUILayout.Button("+", EditorStyles.toolbarButton))
                {
                    ArrayUtility.Add(ref Settings.hiddenIconTypes, new StringSetting(string.Empty));
                    SettingsPersistence.Save();
                }

                SharedEditorUtils.AddLinkCursor();
            }
        }

        private static void DrawSectionHeader(string label, ref bool expanded, BoolSetting toggle)
        {
            using (new GUILayout.HorizontalScope())
            {
                Rect rect = EditorGUILayout.GetControlRect(false, 24, HierarchyStyles.Styles.sectionTitle, GUILayout.ExpandWidth(true));
                GUI.Label(rect, label, EditorStyles.whiteLargeLabel);
                toggle.DrawButton("Enabled", "Disabled", false, EditorPalette.Valid, EditorPalette.Error, GUILayout.ExpandWidth(false));
                SharedEditorUtils.AddLinkCursor();

                if (HierarchyRows.Clicked(rect, 0)) expanded = !expanded;
                SharedEditorUtils.AddLinkCursor(rect);
            }
        }

        private static bool Foldout(string label, ref bool expanded) =>
            expanded = EditorGUILayout.Foldout(expanded, label, true);

        private static void DrawColor(string label, ColorSetting color, BoolSetting toggle = null)
        {
            using (new GUILayout.HorizontalScope())
            {
                if (toggle != null) DrawRadio(toggle);
                else
                    using (new EditorGUI.DisabledScope(true))
                        GUILayout.Toggle(true, " ", EditorStyles.radioButton, GUILayout.Width(18), GUILayout.Height(18));

                EditorGUILayout.PrefixLabel(label);
                color.Draw(GUIContent.none);
            }
        }

        private static void DrawRadio(BoolSetting toggle)
        {
            toggle.DrawButton(new GUIContent("", "Enabled"), new GUIContent("", "Disabled"), EditorStyles.radioButton,
                EditorPalette.Valid, Color.grey, GUILayout.Width(18), GUILayout.Height(18));
            SharedEditorUtils.AddLinkCursor();
        }

        private static void DrawCredit()
        {
            using (new GUIColorScope(GUIColorScope.ColoringType.BG, Color.clear))
            {
                if (GUILayout.Button("Made by the original author ♡", HierarchyStyles.Styles.linkNote))
                    Application.OpenURL("https://dreadrith.com/links");
                HierarchyStyles.UnderlineLastRectOnHover();
            }
        }
    }
}
