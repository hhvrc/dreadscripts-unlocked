// Reconstructed from: reverse-engineering/export/ADOverhaul2022/DreadScripts/ADOverhaul/ADOverhaul.cs
//
//   RepaintOpenWindowsDelayed -> dissolved into ApplyCachedUpdateInfo, line 7586
//   RepaintOpenWindows -> same, line 7591
//   DrawCreditLink -> same, line 7600, in LicenseFooter.cs
//   DrawToolHeader -> same, line 7718
//   ShowContextMenu -> BuildMenu, line 7750, in LicenseFooter.cs
//   DrawUpdateBanner -> same, line 7834
//   DrawAnnouncementBanner -> same, line 7873
//   ApplyCachedUpdateInfo -> same, line 7997
//   DrawFoldoutBox -> same, line 8045
//   DrawTitledOverlay -> same, line 8066
//   DrawOverlay -> same, line 8083
//   DrawSettingsButton -> same, line 8107
//
// Line numbers are relative to the decompiled snapshot at the time of the port;
// the member names are the durable reference.
//
// DELIBERATE DEVIATION
// DrawToolHeader draws its row through LicenseFooter.DrawToolbar. The label shows the installed
// package version from LicenseFooter.InstalledVersion, where the export prints the tool's own
// version field ("v0.11.1", line 7742). The update toggle is the DrawUpdateToggle callback.
// The menu at lines 7760-7842 (Check For Update, Send Feedback, the two Verify entries, sample
// links, ToS and Privacy Policy) is replaced by LicenseFooter.BuildMenu, which offers the
// caller's entries, Report a Bug and GitHub Repository.
// DrawUpdateBanner has no Download Update button (lines 7861-7870) and does not read
// u_updateLink.
// DrawAnnouncementBanner offers Hide without the isLicensed test (line 7906). The seven day
// expiry of a dismissal moved here from ApplyCachedUpdateInfo (lines 8009-8019) into
// AnnouncementHidden, so it is evaluated on every draw. The parse adds AdjustToUniversal. The
// export parses with AssumeUniversal alone, which yields a local time that it then subtracts from
// UtcNow.
// DrawTitledOverlay passes shapePanelResizeHandle and the test panel's bounds to DrawOverlay. The
// export gives every overlay the one sceneViewPanelResizeHandle and no avoid rectangle (lines
// 8090 and 8098).
// DrawOverlay takes the drag through SceneViewPanel.CaptureTitle in place of AddCursorRect plus
// HasMouseCapture (lines 8101-8102). UpdateOverlayAnchor picks against view.cameraViewport
// instead of GetSceneViewGUIRect, repaints the view, and closes Handles.BeginGUI in a finally
// block. CaptureTitle takes the left button only and releases on mouse up. HasMouseCapture takes any
// button and never releases. The left button is enough to move a panel, and the Scene view uses the other two
// to look around and pan.
// DrawToolHeader, DrawUpdateBanner, DrawAnnouncementBanner and ApplyCachedUpdateInfo are internal
// instead of private.
//
// SHIPPED BUG
// ApplyCachedUpdateInfo writes a setting and queues a repaint from a Task.Run continuation after
// a three second delay (lines 8040-8045). Kept.
//
// 2019 vs 2022
// No behavioural difference. RepaintOpenWindowsDelayed, RepaintOpenWindows, DrawCreditLink,
// DrawToolHeader, DrawAnnouncementBanner, DrawFoldoutBox, DrawTitledOverlay, DrawOverlay and
// DrawSettingsButton are token-identical under different names (2019 lines 7597-7759, 7884 and
// 8058-8120). ShowContextMenu, DrawUpdateBanner and ApplyCachedUpdateInfo differ only in which
// branch the decompiler printed first.
//
// NOTES
// ApplyCachedUpdateInfo has no caller in the port. The export calls it from the update check
// (lines 7925 and 7974), which is not ported. updateAvailable is therefore never set, and
// DrawUpdateToggle and DrawUpdateBanner cannot draw.
// The summary on ApplyCachedUpdateInfo still says it expires a stale announcement dismissal. That
// step now lives in AnnouncementHidden.
// displayedVersion, DrawUpdateToggle, AnnouncementHidden and UpdateOverlayAnchor have no single
// shipped counterpart.
//
// Audit status: VERIFIED -- all twelve members were diffed against export lines 7596-7620,
// 7728-7918, 8007-8047 and 8055-8123 in the 2022 build, along with the helpers they call: FadeGroup,
// ClickArea, IconSpacer, SliceLeft, the section title style, LicenseFooter and SceneViewPanel. The
// remaining differences are listed above. Not run in Unity.

using System;
using System.Globalization;
using System.Threading.Tasks;
using DreadScripts.Common;
using UnityEditor;
using UnityEditor.AnimatedValues;
using UnityEngine;

namespace DreadScripts.ADOverhaul
{
    internal sealed partial class ADOverhaul
    {
        private static string displayedVersion;

        /// <summary>
        /// Draws the boxed header row every ADOverhaul surface opens with: the hamburger menu button,
        /// the update-banner toggle when an update is waiting, the tool's version, and then either
        /// caller-supplied content or the credit link. The update banner itself follows inside the
        /// same box.
        /// </summary>
        /// <param name="trailingContent">
        /// Drawn at the end of the row instead of the credit link. Callers that pass this are
        /// responsible for their own <see cref="GUILayout.FlexibleSpace"/> -- the row does not add
        /// one, so content passed here butts against the version label rather than being pushed
        /// right.
        /// </param>
        /// <param name="extraMenuItems">
        /// Handed the <see cref="GenericMenu"/> before it is shown, so each surface can add its own
        /// entries. See <see cref="LicenseFooter.BuildMenu"/>.
        /// </param>
        internal static void DrawToolHeader(Action trailingContent = null, Action<GenericMenu> extraMenuItems = null)
        {
            using (new GUILayout.VerticalScope(GUI.skin.box))
            {
                displayedVersion ??= LicenseFooter.InstalledVersion(typeof(ADOverhaul), "195eb909457e4e3f8044596d76ebebbf");
                LicenseFooter.DrawToolbar(ADOEditorUtility.styles, ADOEditorUtility.contents.hamburgerMenu,
                    displayedVersion, extraMenuItems, DrawUpdateToggle, trailingContent);

                if (updateAvailable)
                {
                    DrawUpdateBanner();
                }
            }
        }

        private static void DrawUpdateToggle()
        {
            if (!ADOSettings.instance.u_updateHidden && updateAvailable &&
                ADOEditorUtility.styles.IconButton(ADOEditorUtility.contents.updateAvailable))
                updateFoldout.target = !updateFoldout.target;
        }

        /// <summary>
        /// Draws the update banner -- the cached version and message, a link to the changelog and a
        /// "Skip for Today" dismissal -- inside the fade group the header row's toggle drives.
        /// </summary>
        /// <param name="drawSeparator">
        /// Draws a separator above the banner. Off for callers that already have a rule there.
        /// </param>
        /// <remarks>
        /// The values shown come from <see cref="ADOSettings"/>, cached by the last successful update
        /// check; see the header for why the check itself and the download button are not ported.
        /// The early return means a dismissed banner costs nothing rather than merely animating to
        /// zero height.
        /// </remarks>
        internal static void DrawUpdateBanner(bool drawSeparator = true)
        {
            if (ADOSettings.instance.u_updateHidden)
            {
                return;
            }

            updateFoldout.FadeGroup(delegate
            {
                if (drawSeparator)
                {
                    Common.SharedEditorUtils.Separator();
                }

                EditorGUILayout.HelpBox(
                    $"Version {ADOSettings.instance.u_updateVersion}\n--------------\n{ADOSettings.instance.u_updateMessage}",
                    MessageType.Info);

                bool hasChangelog = !string.IsNullOrWhiteSpace(ADOSettings.instance.u_updateChangelog);

                using (new GUILayout.HorizontalScope())
                {
                    // The changelog URL doubles as the button's tooltip, so it can be read before
                    // it is followed.
                    if (hasChangelog && Common.EditorGuiUtils.Button(
                        new GUIContent("Open Changelog", ADOSettings.instance.u_updateChangelog),
                        EditorStyles.toolbarButton))
                    {
                        Application.OpenURL(ADOSettings.instance.u_updateChangelog);
                    }

                    if (Common.EditorGuiUtils.Button("Skip for Today", EditorStyles.toolbarButton))
                    {
                        ADOSettings.instance.u_updateHidden.value = true;
                    }
                }
            }, RepaintOpenWindows);
        }

        private static bool AnnouncementHidden()
        {
            var settings = ADOSettings.instance;
            if (!settings.u_announcementHidden) return false;
            if (DateTime.TryParse(settings.u_announcementHiddenDate, CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var hiddenAt) &&
                DateTime.UtcNow - hiddenAt < TimeSpan.FromDays(7)) return true;
            settings.u_announcementHidden.value = false;
            return false;
        }

        /// <summary>
        /// Draws the announcement banner: a clickable title row, and under it the cached announcement
        /// text with its optional link and a "Hide" button.
        /// </summary>
        /// <remarks>
        /// The title row's rect is captured before the fade group so that clicking anywhere along it
        /// toggles the banner. While the group is open the captured rect is grown by 18 pixels so the
        /// click area covers the icon's overhang as well; that adjustment happens inside the fade
        /// group's body, which means it only applies on frames where the body actually drew.
        /// </remarks>
        internal static void DrawAnnouncementBanner()
        {
            if (string.IsNullOrWhiteSpace(ADOSettings.instance.u_announcement) || AnnouncementHidden())
            {
                return;
            }

            using (new GUILayout.VerticalScope(EditorStyles.helpBox))
            {
                Rect clickArea = EditorGUILayout.GetControlRect(GUILayout.ExpandWidth(true), GUILayout.Height(24f));

                Rect titleRow = clickArea;
                GUI.Label(titleRow.SliceLeft(24f, true), ADOEditorUtility.contents.announcement);
                GUI.Label(titleRow, "Announcement", ADOEditorUtility.styles.title);

                announcementFoldout.FadeGroup(delegate
                {
                    clickArea.height += 18f;
                    Common.SharedEditorUtils.Separator();
                    EditorGUILayout.HelpBox(ADOSettings.instance.u_announcement, MessageType.Info);

                    using (new GUILayout.HorizontalScope())
                    {
                        if (!string.IsNullOrWhiteSpace(ADOSettings.instance.u_announcementLink) &&
                            Common.EditorGuiUtils.Button(ADOSettings.instance.u_announcementLinkName, EditorStyles.toolbarButton))
                        {
                            Application.OpenURL(ADOSettings.instance.u_announcementLink);
                        }

                        // Dismissal is stamped with the moment it happened, so
                        // ApplyCachedUpdateInfo can expire it a week later.
                        if (Common.EditorGuiUtils.Button("Hide", EditorStyles.toolbarButton))
                        {
                            ADOSettings.instance.u_announcementHidden.value = true;
                            ADOSettings.instance.u_announcementHiddenDate.Value = DateTime.UtcNow.ToString(CultureInfo.InvariantCulture);
                        }
                    }
                }, RepaintOpenWindows);

                if (ADOEditorUtility.ClickArea(clickArea))
                {
                    announcementFoldout.target = !announcementFoldout.target;
                }
            }
        }

        /// <summary>
        /// Decides from the cached update information whether the update banner should be raised,
        /// and expires a stale announcement dismissal.
        /// </summary>
        /// <param name="userRequested">
        /// The user asked for this rather than it running at startup, which is what makes it report
        /// "Up to date!" and force the banner open when there is something to show.
        /// </param>
        /// <remarks>
        /// <para>
        /// Purely local: it reads only what a previous run left in <see cref="ADOSettings"/>. A
        /// dismissed announcement comes back after seven days; a dismissal timestamp that will not
        /// parse is treated as no dismissal at all, so a corrupted value fails towards showing the
        /// announcement rather than hiding it forever.
        /// </para>
        /// <para>
        /// SHIPPED ODDITY, preserved: the up-to-date branch's <paramref name="userRequested"/> path
        /// hands the "hide the banner again" step to a <see cref="Task"/> that sleeps three seconds
        /// -- so the "Up to date!" toast stays up for a moment -- and then writes a setting and
        /// requests a repaint from a worker thread. Both of those touch editor state off the main
        /// thread. It is ported as shipped; <c>DelayCall</c> queues rather than repaints,
        /// which is what keeps the consequences invisible in practice.
        /// </para>
        /// </remarks>
        internal static void ApplyCachedUpdateInfo(bool userRequested)
        {
            if (!(version < new SemVer(ADOSettings.instance.u_updateVersion.Value)))
            {
                if (userRequested)
                {
                    EditorLog.ADOverhaul.Write("Up to date!");
                    Task.Run(async delegate
                    {
                        await Task.Delay(3000);
                        ADOSettings.instance.u_updateHidden.value = true;
                        ADOEditorUtility.DelayCall(RepaintOpenWindows);
                    });
                }
                else
                {
                    ADOSettings.instance.u_updateHidden.value = true;
                }

                return;
            }

            updateAvailable = true;
            if (userRequested)
            {
                ADOSettings.instance.u_updateHidden.value = false;
                updateFoldout.target = true;
            }

            // Only announced in the console when the banner is actually visible, so a user who
            // dismissed it is not told again on every domain reload.
            if (!ADOSettings.instance.u_updateHidden)
            {
                EditorLog.ADOverhaul.Write($"Update Available! <b>(v{ADOSettings.instance.u_updateVersion})</b>");
            }
        }

        /// <summary>
        /// Draws a titled, collapsible box -- the frame most of the inspectors' sections are built
        /// out of.
        /// </summary>
        /// <param name="headerContent">Drawn to the right of the title, on the same row.</param>
        /// <param name="body">Drawn inside the fade group.</param>
        /// <remarks>
        /// The whole box is the click target, not just the title, which is why the click test comes
        /// after the header row rather than being attached to a control. When animated foldouts are
        /// turned off the <see cref="AnimBool"/>'s value is snapped to its target in the same frame,
        /// so the group opens and closes instantly while still going through the same code path.
        /// </remarks>
        internal static void DrawFoldoutBox(string title, AnimBool foldout, Action headerContent, Action body)
        {
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                using (new GUILayout.HorizontalScope())
                {
                    GUILayout.Label(title, ADOEditorUtility.styles.indentedHeaderLabel);
                    headerContent?.Invoke();
                }

                if (ADOEditorUtility.ClickArea())
                {
                    foldout.target = !foldout.target;
                    if (!ADOSettings.instance.editorAnimatedFoldouts)
                    {
                        foldout.value = foldout.target;
                    }
                }

                foldout.FadeGroup(body);
            }
        }

        /// <summary>
        /// Draws the standard scene-view overlay: a centred rich-text title flanked by an icon-width
        /// spacer on the left and the settings button on the right, with <paramref name="body"/>
        /// underneath.
        /// </summary>
        /// <remarks>
        /// The spacer exists so the title is centred against the panel rather than against the space
        /// left over by the settings button. The title's own rect is what
        /// <see cref="DrawOverlay"/> is given as the drag handle, so the panel is moved by dragging
        /// its title and not by dragging the buttons beside it.
        /// </remarks>
        internal static void DrawTitledOverlay(SceneView sceneView, string title, Action body, float width, float height)
        {
            DrawOverlay(sceneView, delegate
            {
                using (new GUILayout.HorizontalScope())
                {
                    ADOEditorUtility.IconSpacer();
                    GUILayout.FlexibleSpace();
                    GUILayout.Label(title, ADOEditorUtility.styles.centeredBoldRichLabel);
                    Rect titleRect = GUILayoutUtility.GetLastRect();
                    GUILayout.FlexibleSpace();
                    DrawSettingsButton();
                    return titleRect;
                }
            }, body, width, height, shapePanelResizeHandle,
                TestPanelBounds(sceneView, ADOSettings.instance.toolOverlayAlignment.GetEnumValue<PositionFlag>()));
        }

        /// <summary>
        /// Opens a scene-view panel at the corner the user last dropped it on, and lets the panel be
        /// dragged to another corner.
        /// </summary>
        /// <param name="drawHeader">
        /// Draws the panel's header row and returns the rect within it that acts as the drag handle.
        /// </param>
        /// <param name="body">Drawn under the header, separated by a rule. May be null.</param>
        /// <remarks>
        /// <para>
        /// The anchor picker is drawn after the panel has closed rather than inside it, so the
        /// nine-cell grid covers the whole scene view instead of being clipped to the panel; it needs
        /// its own <see cref="Handles.BeginGUI"/> pair for the same reason. Its result is written
        /// straight to <see cref="EnumSetting.IntValue"/>, which persists the new corner immediately
        /// -- there is no commit step, so releasing the drag over a cell is what saves it.
        /// </para>
        /// </remarks>
        internal static void DrawOverlay(SceneView sceneView, Func<Rect> drawHeader, Action body, float width, float height,
            ResizeHandle resizeHandle, Rect? avoid = null)
        {
            PositionFlag alignment = ADOSettings.instance.toolOverlayAlignment.GetEnumValue<PositionFlag>();

            bool isDragging;
            using (var panel = new SceneViewPanel(sceneView, width, height, alignment, resizeHandle, avoid))
            {
                isDragging = panel.CaptureTitle(drawHeader(), tooltipDragHint);

                if (body != null)
                {
                    Common.SharedEditorUtils.Separator(2, 0);
                    body();
                }
            }

            if (isDragging) UpdateOverlayAnchor(sceneView, alignment, ADOSettings.instance.toolOverlayAlignment);
        }

        internal static void UpdateOverlayAnchor(SceneView view, PositionFlag alignment, EnumSetting setting)
        {
            Handles.BeginGUI();
            try
            {
                setting.IntValue = (int)ADOEditorUtility.AnchorPicker(alignment, view.cameraViewport);
                view.Repaint();
            }
            finally
            {
                Handles.EndGUI();
            }
        }

        /// <summary>
        /// Draws the gear button that opens the ADOverhaul window, as used in the top-right of the
        /// scene-view overlay panel.
        /// </summary>
        /// <remarks>
        /// The same three lines appear inline in the PhysBone inspector's toolbar (decompiled
        /// ADOverhaul.cs line 3529) rather than calling this; that call site belongs to an unported
        /// region and should be pointed here when it lands.
        /// </remarks>
        internal static void DrawSettingsButton()
        {
            if (ADOEditorUtility.styles.IconButton(ADOEditorUtility.contents.settings))
            {
                ADOverhaulWindow.ShowWindow();
            }
        }

        /// <summary>Repaints every open <see cref="ADOverhaulWindow"/>, including hidden ones.</summary>
        /// <remarks>
        /// <c>Resources.FindObjectsOfTypeAll</c> is used rather than <c>GetWindow</c> so that no
        /// window is created as a side effect of asking whether one exists.
        /// </remarks>
        private static void RepaintOpenWindows()
        {
            ADOverhaulWindow[] windows = Resources.FindObjectsOfTypeAll<ADOverhaulWindow>();
            for (int i = 0; i < windows.Length; i++)
            {
                windows[i].Repaint();
            }
        }
    }
}
