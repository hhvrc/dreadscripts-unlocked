// Reconstructed from: reverse-engineering/export/ADOverhaul2022/DreadScripts/ADOverhaul/ADOverhaul.cs
//
//   EasyDynamicsFunctions -> same, lines 35-40
//   m_Param -> NOT PORTED, line 42 -- no reader in either build
//   prototype -> NOT PORTED, line 44 -- no reader in either build
//   banner -> same, line 46
//   selectedFunction -> same, line 48
//   m_Issuer -> NOT PORTED, line 50 -- no reader in either build
//   facade -> NOT PORTED, line 52 -- no reader in either build
//   m_Composer -> NOT PORTED, line 54 -- no reader in either build
//   m_Annotation -> NOT PORTED, line 56 -- no reader in either build
//   editorFoldout -> same, line 58
//   handlesFoldout -> same, line 60
//   overlayFoldout -> same, line 62
//   ShowWindow -> same, line 65
//   OnGUI -> same, line 70
//   DrawEasyDynamicsGUI -> same, line 83
//   DrawSettingsGUI -> same, line 96
//   OnEnable -> same, line 160
//
// Line numbers are relative to the decompiled snapshot at the time of the port;
// the member names are the durable reference.
//
// DELIBERATE DEVIATION
// The window is a top-level type. In the export it is nested in ADOverhaul (lines 35-166).
// OnGUI is not gated. The export draws only when DrawLicenseGate(this) reports a licence (line
// 74) and draws the licence strip with DrawLicenseHolderInfo between the separator and the tool header
// (line 78). footer.Draw() stands in that position.
// banner is a Common.ToolBanner instance field. The export holds a static
// ADOEditorUtility.BannerDownloader built with the DreadBanner.png address, a flag and a cache
// file name (line 48).
//
// 2019 vs 2022
// The whole class is token-identical in the 2019 build apart from obfuscated names (2019 lines
// 35-166).
//
// NOTES
// DrawEasyDynamicsGUI has no caller in either build or in the port.
// The setting calls map as DrawContent to Draw and DrawFieldContent to DrawField, with the
// explicit true and null arguments equal to the defaults of the Common overloads. The five toggles
// go through DrawToggle instead, which is the branch of DrawContent for a null style (line 850).
// BoolSetting.Draw always passes a style, which makes the whole row clickable. The eleven
// labels were matched by their literal text against ADOEditorUtility.cs lines 594-616:
// functionLabel is function, editingOverlayLabel is propertyAndTipOverlay, and the rest drop the
// Label suffix.
// Both editors use Common.ToolBanner and LicenseFooter for the settings footer.
// Historical port notes and mappings are archived at Git revision 306bc36.
//
// Audit status: VERIFIED -- the enum, the five ported fields, ShowWindow, OnGUI,
// DrawEasyDynamicsGUI, DrawSettingsGUI and OnEnable were diffed statement by statement against
// export lines 35-166 in the 2022 build and matched structurally against the 2019 build. DrawToggle
// was compared with export lines 846-856 and Unity's EditorGUI.Toggle on 2026-12-28. The menu
// path, priority and window title, the three foldouts, every setting row and both
// DrawEnumPopup<PositionFlag> sites agree. The three OnGUI differences are listed above. This
// stamp covers the statements in this file. ToolBanner, LicenseFooter and the settings classes
// they call were not diffed here, and nothing was run in Unity.

using DreadScripts.Common;
using UnityEditor;
using UnityEngine;

namespace DreadScripts.ADOverhaul
{
    /// <summary>
    /// The tool's main window: the settings pane for ADOverhaul's inspector, scene-view handles and
    /// scene-view overlays, under the shared DreadTools menu.
    /// </summary>
    internal sealed class ADOverhaulWindow : EditorWindow
    {
        private readonly DreadScripts.Common.LicenseFooter footer = new DreadScripts.Common.LicenseFooter();

        /// <summary>
        /// The avatar-dynamics setup the unfinished "Easy Dynamics" tab would generate.
        /// </summary>
        /// <remarks>
        /// The pane that selects it ends in an "Under Development" help box in both shipped builds,
        /// and nothing acts on the choice.
        /// </remarks>
        private enum EasyDynamicsFunctions
        {
            EasyGrab,
            EasyTouch,
            EasyPat
        }


        /// <summary>The setup chosen in the Easy Dynamics pane. Never read outside that pane.</summary>
        private static EasyDynamicsFunctions selectedFunction = EasyDynamicsFunctions.EasyGrab;

        /// <summary>Expansion state of the "Editor" settings group.</summary>
        /// <remarks>
        /// The three foldout flags are static rather than per-window so that the pane reopens in the
        /// state it was left in, including after a domain reload destroys the window instance.
        /// </remarks>
        private static bool editorFoldout;

        /// <summary>Expansion state of the "Handles" settings group.</summary>
        private static bool handlesFoldout;

        /// <summary>Expansion state of the "Overlay" settings group.</summary>
        private static bool overlayFoldout;

        /// <summary>
        /// Opens the window, focusing it if it is already open.
        /// </summary>
        /// <remarks>
        /// The menu path, priority and window title are user-facing and are reproduced exactly:
        /// priority 6 places this below the other DreadTools entries, and the docked tab reads
        /// "Avatar Dynamics Overhaul" rather than the shorter menu name.
        /// </remarks>
        [MenuItem("DreadTools/ADOverhaul", false, 6)]
        internal static void ShowWindow()
        {
            GetWindow<ADOverhaulWindow>(false, "Avatar Dynamics Overhaul", true);
        }

        /// <summary>Draws the artwork strip in the ADOverhaul settings pane.</summary>
        private readonly Common.ToolBanner banner = new Common.ToolBanner();

        /// <summary>
        /// Draws the settings pane, the horizontal rule beneath it, and the window's footer: the
        /// tool header row, the announcement banner and the artwork.
        /// </summary>
        /// <remarks>
        /// The shared cosmetic footer occupies the original licence strip's position.
        /// </remarks>
        private void OnGUI()
        {
            DrawSettingsGUI();
            Common.SharedEditorUtils.Separator();
            footer.Draw();
            ADOverhaul.DrawToolHeader();
            ADOverhaul.DrawAnnouncementBanner();
            banner.Draw(this);
        }

        /// <summary>
        /// The unfinished "Easy Dynamics" pane: a target-avatar row, a picker for the setup to
        /// generate, and a notice that neither does anything yet.
        /// </summary>
        /// <remarks>
        /// Dead in both shipped builds and kept only for completeness. It is never called: the sole
        /// body that would have reached it is the two-tab toolbar the unread <c>m_Param</c> and
        /// <c>prototype</c> fields belong to, which was never written.
        /// </remarks>
        private void DrawEasyDynamicsGUI()
        {
            using (new GUILayout.HorizontalScope(GUI.skin.box))
            {
                ADOverhaul.DrawTargetAvatarSelector();
            }

            using (new GUILayout.HorizontalScope(GUI.skin.box))
            {
                selectedFunction = (EasyDynamicsFunctions)EditorGUILayout.EnumPopup(
                    ADOEditorUtility.contents.function, selectedFunction);
            }

            EditorGUILayout.HelpBox("Under Development", MessageType.Info);
        }

        /// <summary>
        /// The settings form: three boxed foldouts over <see cref="ADOSettings"/> -- inspector,
        /// scene-view handles, scene-view overlays.
        /// </summary>
        /// <remarks>
        /// Each setting writes itself through on change, so there is no apply step; persistence is
        /// <see cref="SettingsPersistence"/>'s job. The label colour has no label of its own: it
        /// shares the "Show Name Labels" row and only appears while labels are on, since it has
        /// nothing to colour otherwise. The two overlay alignment popups follow the same idea, but
        /// stay visible and merely disabled when their overlay is off.
        /// </remarks>
        private void DrawSettingsGUI()
        {
            using (new GUILayout.VerticalScope(GUI.skin.box))
            {
                editorFoldout = EditorGUILayout.Foldout(editorFoldout, "Editor", true);
                if (editorFoldout)
                {
                    EditorGUI.indentLevel++;
                    DrawToggle(ADOSettings.instance.editorAnimatedFoldouts, ADOEditorUtility.contents.animatedFoldouts);
                    EditorGUI.indentLevel--;
                }
            }

            using (new GUILayout.VerticalScope(GUI.skin.box))
            {
                handlesFoldout = EditorGUILayout.Foldout(handlesFoldout, "Handles", true);
                if (handlesFoldout)
                {
                    EditorGUI.indentLevel++;

                    using (new GUILayout.HorizontalScope())
                    {
                        DrawToggle(ADOSettings.instance.onSceneNameLabels, ADOEditorUtility.contents.showNameLabels);
                        if (ADOSettings.instance.onSceneNameLabels)
                        {
                            ADOSettings.instance.labelColor.Draw(GUIContent.none);
                        }
                    }

                    ADOSettings.instance.generalColor.Draw(ADOEditorUtility.contents.generalColor);
                    ADOSettings.instance.activeColor.Draw(ADOEditorUtility.contents.activeColor);
                    ADOSettings.instance.inactiveColor.Draw(ADOEditorUtility.contents.inactiveColor);
                    ADOSettings.instance.mixedColor.Draw(ADOEditorUtility.contents.mixedColor);
                    ADOSettings.instance.selectionColor.Draw(ADOEditorUtility.contents.selectionColor);
                    ADOSettings.instance.handleSizeMultiplier.DrawField(ADOEditorUtility.contents.handleSize);

                    EditorGUI.indentLevel--;
                }
            }

            using (new GUILayout.VerticalScope(GUI.skin.box))
            {
                overlayFoldout = EditorGUILayout.Foldout(overlayFoldout, "Overlay", true);
                if (!overlayFoldout)
                {
                    return;
                }

                EditorGUI.indentLevel++;

                using (new GUILayout.HorizontalScope())
                {
                    // The one label in this pane built inline rather than taken from the shared
                    // content table, as shipped.
                    DrawToggle(ADOSettings.instance.onSceneToolSelection,
                        new GUIContent("Tool Overlay", "Displays the tool selection overlay on the scene view."));

                    using (new EditorGUI.DisabledScope(!ADOSettings.instance.onSceneToolSelection))
                    {
                        ADOSettings.instance.toolSelectionOverlayAlignment.DrawEnumPopup<PositionFlag>("Position");
                    }
                }

                using (new GUILayout.HorizontalScope())
                {
                    DrawToggle(ADOSettings.instance.onSceneEditingOverlay, ADOEditorUtility.contents.propertyAndTipOverlay);

                    using (new EditorGUI.DisabledScope(!ADOSettings.instance.onSceneEditingOverlay))
                    {
                        ADOSettings.instance.toolOverlayAlignment.DrawEnumPopup<PositionFlag>("Position");
                    }
                }

                DrawToggle(ADOSettings.instance.onSceneTooltip, ADOEditorUtility.contents.tooltips);

                EditorGUI.indentLevel--;
            }
        }

        /// <summary>Draws a toggle that reacts to clicks on its checkbox only, not on the rest of the row.</summary>
        private static void DrawToggle(BoolSetting setting, GUIContent label)
        {
            setting.value = EditorGUILayout.Toggle(label, setting.value);
        }

        /// <summary>
        /// Refreshes the shared avatar selection so the inspectors' dropdowns are populated by the
        /// time the user reaches them.
        /// </summary>
        private void OnEnable()
        {
            ADOverhaul.RefreshSceneAvatars(ref ADOverhaul.selectedAvatar, ref ADOverhaul.sceneAvatars,
                ADOverhaul.RefreshAvatarTables);
        }
    }
}
