// ADOverhaul 2022, original menu at lines 8143–8210. The restoration omits
// discontinued update and account actions and links to this project's issue tracker.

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
        /// entries. See <see cref="ShowContextMenu"/>.
        /// </param>
        internal static void DrawToolHeader(Action trailingContent = null, Action<GenericMenu> extraMenuItems = null)
        {
            using (new GUILayout.VerticalScope(GUI.skin.box))
            {
                using (new GUILayout.HorizontalScope())
                {
                    if (ADOEditorUtility.IconButton(ADOEditorUtility.contents.hamburgerMenu))
                    {
                        ShowContextMenu(extraMenuItems);
                    }

                    // The toggle is offered only while the banner is collapsed: once the banner is
                    // showing, its own "Skip for Today" is what closes it again.
                    if (!ADOSettings.instance.u_updateHidden && updateAvailable &&
                        ADOEditorUtility.IconButton(ADOEditorUtility.contents.updateAvailable))
                    {
                        updateFoldout.target = !updateFoldout.target;
                    }

                    displayedVersion ??= LicenseFooter.InstalledVersion(typeof(ADOverhaul), "195eb909457e4e3f8044596d76ebebbf");
                    if (!string.IsNullOrEmpty(displayedVersion))
                        GUILayout.Label("v" + displayedVersion, ADOEditorUtility.styles.noteLeftTight, GUILayout.ExpandWidth(false));

                    if (trailingContent == null)
                    {
                        GUILayout.FlexibleSpace();
                        LicenseFooter.DrawCreditLink(ADOEditorUtility.styles.linkNote);
                    }
                    else
                    {
                        trailingContent();
                    }
                }

                if (updateAvailable)
                {
                    DrawUpdateBanner();
                }
            }
        }

        internal static void ShowContextMenu(Action<GenericMenu> extraMenuItems = null) =>
            BuildContextMenu(extraMenuItems).ShowAsContext();

        internal static GenericMenu BuildContextMenu(Action<GenericMenu> extraMenuItems)
        {
            return LicenseFooter.BuildMenu(extraMenuItems);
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
                    ADOEditorUtility.Separator();
                }

                EditorGUILayout.HelpBox(
                    $"Version {ADOSettings.instance.u_updateVersion}\n--------------\n{ADOSettings.instance.u_updateMessage}",
                    MessageType.Info);

                bool hasChangelog = !string.IsNullOrWhiteSpace(ADOSettings.instance.u_updateChangelog);

                using (new GUILayout.HorizontalScope())
                {
                    // The changelog URL doubles as the button's tooltip, so it can be read before
                    // it is followed.
                    if (hasChangelog && ADOEditorUtility.Button(
                        new GUIContent("Open Changelog", ADOSettings.instance.u_updateChangelog),
                        EditorStyles.toolbarButton))
                    {
                        Application.OpenURL(ADOSettings.instance.u_updateChangelog);
                    }

                    if (ADOEditorUtility.Button("Skip for Today", EditorStyles.toolbarButton))
                    {
                        ADOSettings.instance.u_updateHidden.value = true;
                    }
                }
            }, RepaintOpenWindows);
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
            if (ADOSettings.instance.u_announcementHidden || string.IsNullOrWhiteSpace(ADOSettings.instance.u_announcement))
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
                    ADOEditorUtility.Separator();
                    EditorGUILayout.HelpBox(ADOSettings.instance.u_announcement, MessageType.Info);

                    using (new GUILayout.HorizontalScope())
                    {
                        if (!string.IsNullOrWhiteSpace(ADOSettings.instance.u_announcementLink) &&
                            ADOEditorUtility.Button(ADOSettings.instance.u_announcementLinkName, EditorStyles.toolbarButton))
                        {
                            Application.OpenURL(ADOSettings.instance.u_announcementLink);
                        }

                        // Dismissal is stamped with the moment it happened, so
                        // ApplyCachedUpdateInfo can expire it a week later.
                        if (ADOEditorUtility.Button("Hide", EditorStyles.toolbarButton))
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
        /// thread. It is ported as shipped; <see cref="RepaintOpenWindowsDelayed"/> queues rather than repaints,
        /// which is what keeps the consequences invisible in practice.
        /// </para>
        /// </remarks>
        internal static void ApplyCachedUpdateInfo(bool userRequested)
        {
            if (ADOSettings.instance.u_announcementHidden)
            {
                if (DateTime.TryParse(ADOSettings.instance.u_announcementHiddenDate, CultureInfo.InvariantCulture,
                        DateTimeStyles.AssumeUniversal, out DateTime hiddenAt))
                {
                    ADOSettings.instance.u_announcementHidden.value = (DateTime.UtcNow - hiddenAt).TotalDays < 7.0;
                }
                else
                {
                    ADOSettings.instance.u_announcementHidden.value = false;
                }
            }

            if (!(version < new SemVer(ADOSettings.instance.u_updateVersion.Value)))
            {
                if (userRequested)
                {
                    Log("Up to date!");
                    Task.Run(async delegate
                    {
                        await Task.Delay(3000);
                        ADOSettings.instance.u_updateHidden.value = true;
                        RepaintOpenWindowsDelayed();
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
                Log($"Update Available! <b>(v{ADOSettings.instance.u_updateVersion})</b>");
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
        /// <para>
        /// Note that the picker only reports a cell on repaint events (see
        /// <see cref="ADOEditorUtility.AnchorPicker"/>), so what is stored is the cell hovered on
        /// the last repaint before the drag ended rather than the one under the cursor at
        /// mouse-up.
        /// </para>
        /// </remarks>
        internal static void DrawOverlay(SceneView sceneView, Func<Rect> drawHeader, Action body, float width, float height,
            ResizeHandle resizeHandle, Rect? avoid = null)
        {
            Rect sceneViewRect = sceneView.GetSceneViewRect();
            PositionFlag alignment = ADOSettings.instance.toolOverlayAlignment.GetEnumValue<PositionFlag>();

            bool isDragging;
            using (new SceneViewPanel(sceneView, width, height, alignment, resizeHandle, avoid))
            {
                Rect dragHandle = drawHeader();
                ADOEditorUtility.AddCursorRect(dragHandle, MouseCursor.Pan);
                // Editing and Testing may both be drawn in the same Scene view.
                int dragId = GUIUtility.GetControlID(tooltipDragHint, FocusType.Passive);
                isDragging = ADOEditorUtility.HasMouseCapture(dragHandle, dragId);

                if (body != null)
                {
                    ADOEditorUtility.Separator(2, 0);
                    body();
                }
            }

            if (isDragging)
            {
                Handles.BeginGUI();
                ADOSettings.instance.toolOverlayAlignment.IntValue = (int)ADOEditorUtility.AnchorPicker(alignment, sceneViewRect);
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
            if (ADOEditorUtility.IconButton(ADOEditorUtility.contents.settings))
            {
                ADOverhaulWindow.ShowWindow();
            }
        }

        /// <summary>
        /// Repaints every open <see cref="ADOverhaulWindow"/> on the next editor tick rather than
        /// immediately.
        /// </summary>
        /// <remarks>
        /// The deferral exists because the callers are response handlers and settings-change hooks
        /// that can run off the GUI thread, where repainting directly is not allowed.
        /// </remarks>
        private static void RepaintOpenWindowsDelayed()
        {
            ADOEditorUtility.DelayCall(RepaintOpenWindows);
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
