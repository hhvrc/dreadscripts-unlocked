// Reconstructed from: reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/ControllerEditor.cs
//   nested class ControllerEditorWindow -> lifted to a top-level type, line 3124
//
// Despite the name this is the tool's *settings* window, not its main view: the Controller Editor
// proper lives entirely in Harmony patches on Unity's own Animator window, and this EditorWindow
// exists only to edit EditorSettings. Its two entry points into the rest of the assembly say as
// much -- the menu item "DreadTools/Controller Editor/Settings" (line 3307) and the "Settings"
// item the shared hamburger menu adds (line 7800).
//
// The nested private enum NodeColor (decompiled line 3191) is lifted to a top-level type of its
// own and is mapped by the file that declares it, NodeColor.cs; it is not claimed here.
//
// Member mapping, with the decompiled line:
//   targetAnimator                         -> targetAnimator, line 3137
//   alwaysUseTargetAnimator                -> alwaysUseTargetAnimator, line 3139
//   selectedTab                            -> selectedTab, line 3141
//   tabLabels                              -> tabLabels, line 3143
//   selectedDefaultsTab                    -> selectedDefaultsTab, line 3145
//   defaultsTabLabels                      -> defaultsTabLabels, line 3147
//   emptyDropdownOptions                   -> emptyDropdownOptions, line 3149
//   stateObject                            -> stateObject, line 3151
//   stateName                              -> stateName, line 3153
//   stateSpeed                             -> stateSpeed, line 3155
//   stateCycleOffset                       -> stateCycleOffset, line 3157
//   stateIkOnFeet                          -> stateIkOnFeet, line 3159
//   stateWriteDefaults                     -> stateWriteDefaults, line 3161
//   stateMirror                            -> stateMirror, line 3163
//   stateSpeedParameterActive              -> stateSpeedParameterActive, line 3165
//   stateMirrorParameterActive             -> stateMirrorParameterActive, line 3167
//   stateCycleOffsetParameterActive        -> stateCycleOffsetParameterActive, line 3169
//   stateTimeParameterActive               -> stateTimeParameterActive, line 3171
//   stateMotion                            -> stateMotion, line 3173
//   stateTag                               -> stateTag, line 3175
//   stateSpeedParameter                    -> stateSpeedParameter, line 3177
//   stateMirrorParameter                   -> stateMirrorParameter, line 3179
//   stateCycleOffsetParameter              -> stateCycleOffsetParameter, line 3181
//   stateTimeParameter                     -> stateTimeParameter, line 3183
//   transitionObject                       -> transitionObject, line 3185
//   transitionSolo                         -> transitionSolo, line 3187
//   transitionMute                         -> transitionMute, line 3189
//   transitionDuration                     -> transitionDuration, line 3191
//   transitionOffset                       -> transitionOffset, line 3193
//   transitionExitTime                     -> transitionExitTime, line 3195
//   transitionHasExitTime                  -> transitionHasExitTime, line 3197
//   transitionHasFixedDuration             -> transitionHasFixedDuration, line 3199
//   transitionInterruptionSource           -> transitionInterruptionSource, line 3201
//   transitionOrderedInterruption          -> transitionOrderedInterruption, line 3203
//   transitionCanTransitionToSelf          -> transitionCanTransitionToSelf, line 3205
//   scrollPosition                         -> scrollPosition, line 3209
//   animationWindowExpanded                -> animationWindowExpanded, line 3211
//   animatorWindowExpanded                 -> animatorWindowExpanded, line 3213
//   layersExpanded                         -> layersExpanded, line 3215
//   parametersExpanded                     -> parametersExpanded, line 3217
//   typeIndicatorExpanded                  -> typeIndicatorExpanded, line 3219
//   nodesExpanded                          -> nodesExpanded, line 3221
//   transitionsExpanded                    -> transitionsExpanded, line 3223
//   graphColorsExpanded                    -> graphColorsExpanded, line 3225
//   nodeColorsExpanded                     -> nodeColorsExpanded, line 3227
//   defaultLayerOptionsExpanded            -> defaultLayerOptionsExpanded, line 3229
//   colorsExpanded                         -> colorsExpanded, line 3231
//   transitionColorsExpanded               -> transitionColorsExpanded, line 3233
//   IsProSkin                              -> IsProSkin (property), line 3236
//   ShowWindow                             -> ShowWindow, line 3242
//   OnGUI                                  -> OnGUI, line 3247
//   DrawBehavioursAndCosmeticsTab          -> DrawBehavioursAndCosmeticsTab, line 3270 (ControllerEditorWindow.Cosmetics.cs)
//   DrawDefaultsTab                        -> DrawDefaultsTab, line 3551 (ControllerEditorWindow.Defaults.cs)
//   DrawTransitionDefaults                 -> DrawTransitionDefaults, line 3569 (ControllerEditorWindow.Defaults.cs)
//   DrawStateDefaults                      -> DrawStateDefaults, line 3631 (ControllerEditorWindow.Defaults.cs)
//   DrawOtherDefaults                      -> DrawOtherDefaults, line 3735 (ControllerEditorWindow.Defaults.cs)
//   OnEnable                               -> OnEnable, line 3782
//   RebuildTransitionSerializedObject      -> RebuildTransitionSerializedObject, line 3792 (ControllerEditorWindow.SerializedDefaults.cs)
//   RebuildStateSerializedObject           -> RebuildStateSerializedObject, line 3811 (ControllerEditorWindow.SerializedDefaults.cs)
//   DrawNodeColorField                     -> DrawNodeColorField, line 3538 (ControllerEditorWindow.Defaults.cs)
// Line numbers are relative to the decompiled snapshot at the time of the port; the type and
// member names are the durable reference.
//
// NOT PORTED
// The license gate and everything behind it, because the vendor's server is gone (README.md, "No
// licence check"):
//   DrawLicenseGate(this) at 3314, defined at 9350. It hid the window body without a license, or while the
//   feedback or bug report view was open. OnGUI always draws the settings here.
//   DrawLicenseHolderInfo() at 3328, defined at 9330. Replaced by Common.LicenseFooter.Draw with fixed text.
//   DrawToolFooter() at 3329, defined at 9802. Replaced by a boxed Common.LicenseFooter.DrawToolbar
//   without the update button and the update panel (DrawUpdateBanner, 9943). The menu (ShowContextMenu, 9852)
//   loses its update, feedback and verification items.
// EditorUtils.dreadBanner.DrawFitted(this) at 3330 is replaced by Common.ToolBanner.Draw.
//
// DELIBERATE DEVIATION
// OnEnable rebuilds both SerializedObjects every time. The original does so once per domain, guarded by
// initialized (3272), which has no counterpart here. The result is the same. Both draw methods call
// Update first and ApplyModifiedProperties last, so no edit is pending between frames. The one-time
// rename clears its own flag, and nothing sets it again. Both restore buttons rebuild for themselves.
//
// NOTES
// displayedVersion, footer and banner are additions that belong to the replaced footer.
// IsProSkin carries [SpecialName] in the export, so it is a property again.
//
// Audit status: VERIFIED -- compared again with export lines 3124-3268 and 3782-3790 on 2026-12-28, including the reset button. The
// fields match in name, order, type and initializer except initialized. IsProSkin and ShowWindow match.
// OnGUI matches through the separator apart from the SettingBase.resetButton hook, which gives the rows
// the shipped reset icon. Its footer and banner calls keep the original order inside
// the scroll view. The other partials, LicenseFooter.cs and ToolBanner.cs carry their own audits. The
// banner's omitted placeholder box is recorded in ToolBanner.cs. Compared from source only.

using System;
using UnityEditor;
using UnityEngine;

namespace DreadScripts.ControllerEditor
{
    /// <summary>
    /// The Controller Editor's settings window: every persisted preference of the tool, split
    /// across a behaviours-and-cosmetics tab and a defaults tab.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Almost all of its state is <c>static</c>, including the scroll position and every foldout
    /// flag. That is not an oversight in the reconstruction -- the shipped class is written that
    /// way, and the effect is that closing and reopening the window restores the exact view the
    /// user left, at the cost of two windows never being independently scrollable. Only
    /// <see cref="OnGUI"/> and <see cref="OnEnable"/> are instance members.
    /// </para>
    /// <para>
    /// The two <c>SerializedObject</c>s are the reason this window needs a lifecycle at all. The
    /// default state and default transition are real Unity objects rather than settings values, so
    /// they are edited through <see cref="SerializedProperty"/> fields the way the Animator
    /// window's own inspectors edit them -- which is what makes the fields below look like a
    /// transcription of <c>AnimatorState</c>'s serialised layout, because they are.
    /// </para>
    /// </remarks>
    internal partial class ControllerEditorWindow : EditorWindow
    {
        private static string displayedVersion;
        private readonly DreadScripts.Common.LicenseFooter footer = new DreadScripts.Common.LicenseFooter();

        // ---- Animator targeting, read from elsewhere in the assembly ----

        /// <summary>
        /// The avatar Animator that mask building and the quick-input window target by default.
        /// </summary>
        /// <remarks>
        /// Read by the mask builders and by the quick-input window (decompiled lines 9806, 16690,
        /// 16732), which is why it is <c>internal</c> rather than private despite only ever being
        /// assigned here and by those same builders when they resolve an animator themselves.
        /// </remarks>
        internal static Animator targetAnimator;

        /// <summary>
        /// When set, <see cref="targetAnimator"/> is used even where the caller could have inferred
        /// an animator from the current selection.
        /// </summary>
        internal static bool alwaysUseTargetAnimator;

        // ---- Tab selection ----

        private static int selectedTab;

        private static readonly string[] tabLabels = new string[2] { "Behaviours & Cosmetics", "Defaults" };

        private static int selectedDefaultsTab;

        private static readonly string[] defaultsTabLabels = new string[3] { "Transition", "State", "Other" };

        /// <summary>
        /// Deliberately empty: the popups it feeds are always drawn disabled, purely so the
        /// parameter text fields get the same dropdown chrome the Animator window's own state
        /// inspector has.
        /// </summary>
        private static readonly string[] emptyDropdownOptions = Array.Empty<string>();

        // ---- The default AnimatorState, and its serialised properties ----

        private static SerializedObject stateObject;

        private static SerializedProperty stateName;

        private static SerializedProperty stateSpeed;

        private static SerializedProperty stateCycleOffset;

        private static SerializedProperty stateIkOnFeet;

        private static SerializedProperty stateWriteDefaults;

        private static SerializedProperty stateMirror;

        private static SerializedProperty stateSpeedParameterActive;

        private static SerializedProperty stateMirrorParameterActive;

        private static SerializedProperty stateCycleOffsetParameterActive;

        private static SerializedProperty stateTimeParameterActive;

        private static SerializedProperty stateMotion;

        private static SerializedProperty stateTag;

        private static SerializedProperty stateSpeedParameter;

        private static SerializedProperty stateMirrorParameter;

        private static SerializedProperty stateCycleOffsetParameter;

        private static SerializedProperty stateTimeParameter;

        // ---- The default AnimatorStateTransition, and its serialised properties ----

        private static SerializedObject transitionObject;

        private static SerializedProperty transitionSolo;

        private static SerializedProperty transitionMute;

        private static SerializedProperty transitionDuration;

        private static SerializedProperty transitionOffset;

        private static SerializedProperty transitionExitTime;

        private static SerializedProperty transitionHasExitTime;

        private static SerializedProperty transitionHasFixedDuration;

        private static SerializedProperty transitionInterruptionSource;

        private static SerializedProperty transitionOrderedInterruption;

        private static SerializedProperty transitionCanTransitionToSelf;

        // ---- View state ----

        private static Vector2 scrollPosition;

        private static bool animationWindowExpanded;

        private static bool animatorWindowExpanded;

        private static bool layersExpanded;

        private static bool parametersExpanded;

        private static bool typeIndicatorExpanded;

        private static bool nodesExpanded;

        private static bool transitionsExpanded;

        private static bool graphColorsExpanded;

        private static bool nodeColorsExpanded;

        private static bool defaultLayerOptionsExpanded;

        private static bool colorsExpanded;

        private static bool transitionColorsExpanded;

        /// <summary>
        /// Whether the editor is running the dark skin, and so which of the paired light/dark grid
        /// colours applies.
        /// </summary>
        /// <remarks>
        /// Lives on this type only because the settings it disambiguates do. Its real callers are
        /// the Harmony patches that supply the Animator window's grid colours (decompiled lines
        /// 15836 and 15846), which is why it is <c>internal</c>.
        /// </remarks>
        internal static bool IsProSkin
        {
            get
            {
                return EditorGUIUtility.isProSkin;
            }
        }

        private readonly Common.ToolBanner banner = new Common.ToolBanner();

        /// <summary>
        /// Opens the settings window, focusing it if it is already open.
        /// </summary>
        [MenuItem("DreadTools/Controller Editor/Settings", false, 4950)]
        internal static void ShowWindow()
        {
            GetWindow<ControllerEditorWindow>(utility: false, "Controller Editor Settings", focus: true);
        }

        /// <remarks>
        /// The original sets <c>initialized</c> after both rebuilds and skips them on later enables
        /// in the same domain. This port rebuilds on every enable. The file header says why that is safe.
        /// </remarks>
        private void OnEnable()
        {
            RebuildTransitionSerializedObject();
            RebuildStateSerializedObject();
        }

        private void OnGUI()
        {
            scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition);

            selectedTab = GUILayout.Toolbar(selectedTab, tabLabels, "toolbarbutton");
            // ADOverhaul's settings rows share this hook, so put it back even if a tab throws or exits.
            var previousReset = Common.SettingBase.resetButton;
            Common.SettingBase.resetButton = () => EditorUtils.styles.IconButton(EditorUtils.contents.reset);
            try
            {
                switch (selectedTab)
                {
                    case 0:
                        DrawBehavioursAndCosmeticsTab();
                        break;
                    case 1:
                        DrawDefaultsTab();
                        break;
                }
            }
            finally { Common.SettingBase.resetButton = previousReset; }

            Common.SharedEditorUtils.Separator();
            footer.Draw();
            using (new GUILayout.VerticalScope(GUI.skin.box))
            {
                displayedVersion ??= Common.LicenseFooter.InstalledVersion(
                    typeof(ControllerEditorWindow), "90b87351376a4134ab174852bb2b84f0");
                Common.LicenseFooter.DrawToolbar(EditorUtils.styles, EditorUtils.contents.hamburgerMenu,
                    displayedVersion, ControllerEditor.AddHelpLinks);
            }
            banner.Draw(this);

            EditorGUILayout.EndScrollView();
        }
    }
}
