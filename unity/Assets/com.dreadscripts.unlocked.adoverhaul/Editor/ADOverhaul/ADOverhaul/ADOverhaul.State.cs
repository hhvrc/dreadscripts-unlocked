// Reconstructed from: reverse-engineering/export/ADOverhaul2022/DreadScripts/ADOverhaul/ADOverhaul.cs
//
//   physBoneReflectionResolved -> same, line 3973
//   physBoneManagerLateUpdate -> same, line 3975
//   physBoneManagerOnDestroy -> same, line 3977
//   physBoneStart -> same, line 3979
//   physBoneOnEnable -> same, line 3981
//   physBoneOnDisable -> same, line 3983
//   physBoneColliderStart -> same, line 3985
//   physBoneColliderOnEnable -> same, line 3987
//   physBoneColliderOnDisable -> same, line 3989
//   isTesting -> same, line 3991
//   testPhysBoneManager -> same, line 3993
//   testRoot -> same, line 3995
//   testSourceRoots -> same, line 3997
//   selectedObjectsBeforeTest -> same, line 3999
//   activeObjectBeforeTest -> same, line 4001
//   testPhysBones -> same, line 4003
//   testPhysBoneEnabled -> same, line 4005
//   testPhysBoneStarted -> same, line 4007
//   testColliders -> same, line 4009
//   testColliderEnabled -> same, line 4011
//   testColliderStarted -> same, line 4013
//   handleControlIdBase -> NOT PORTED, line 4015 -- no reader in the port; its only shipped use is the hotControl reset at line 3337
//   selectedAvatar -> same, line 4017
//   sceneAvatars -> same, line 4019
//   avatarParameterNames -> same, line 4021
//   avatarCollisionTags -> same, line 4023
//   avatarPlayableLayerNames -> same, line 4025
//   avatarPlayableLayerTypes -> same, line 4027
//   @event -> NOT PORTED, line 4029 -- declared and never read in the 2022 build
//   editingRadius -> same, line 4031
//   editingHeight -> same, line 4033
//   editingPosition -> same, line 4035
//   editingRotation -> same, line 4037
//   shapeHasRadius -> same, line 4039
//   shapeHasHeight -> same, line 4041
//   shapeHasRotation -> same, line 4043
//   sceneViewPanelResizeHandle -> same, line 4045
//   tooltipDragControlId -> tooltipDragHint, line 4047
//   originalToClone -> same, line 4049
//   cloneToOriginal -> same, line 4051
//   cloneHasUnappliedChanges -> same, line 4053
//   hasUnappliedTestChanges -> HasUnappliedTestChanges, line 4055
//   colliderChangedDuringTest -> same, line 4057
//   hasShownColliderRestartPrompt -> same, line 4059
//   bugReporterOpen -> NOT PORTED, line 4061 -- bug-reporter panel state, removed with the vendor endpoint
//   isSendingBugReport -> NOT PORTED, line 4063 -- bug-reporter panel state, removed with the vendor endpoint
//   bugReportText -> NOT PORTED, line 4065 -- bug-reporter panel state, removed with the vendor endpoint
//   feedbackPanelOpen -> NOT PORTED, line 4067 -- feedback panel state, removed with the vendor endpoint
//   isSendingFeedback -> NOT PORTED, line 4069 -- feedback panel state, removed with the vendor endpoint
//   feedbackText -> NOT PORTED, line 4071 -- feedback panel state, removed with the vendor endpoint
//   licenseUsername -> NOT PORTED, line 4073 -- licence and transfer state, removed with the licence code
//   licensedToDisplayName -> NOT PORTED, line 4075 -- licence and transfer state, removed with the licence code
//   licenseVariant -> NOT PORTED, line 4077 -- licence and transfer state, removed with the licence code
//   licenseKey -> NOT PORTED, line 4079 -- licence and transfer state, removed with the licence code
//   transferVerificationCode -> NOT PORTED, line 4081 -- licence and transfer state, removed with the licence code
//   transferTargetEmail -> NOT PORTED, line 4083 -- licence and transfer state, removed with the licence code
//   sessionId -> NOT PORTED, line 4085 -- licence and transfer state, removed with the licence code
//   serverWarnedTooManyAttempts -> NOT PORTED, line 4087 -- licence and transfer state, removed with the licence code
//   licenseKeyEntryRequired -> NOT PORTED, line 4089 -- licence and transfer state, removed with the licence code
//   licenseCheckRetryOffered -> NOT PORTED, line 4091 -- licence and transfer state, removed with the licence code
//   licenseCheckedThisSession -> NOT PORTED, line 4093 -- licence and transfer state, removed with the licence code
//   retryAllowedAtRealtime -> NOT PORTED, line 4095 -- licence and transfer state, removed with the licence code
//   currentDateStamp -> NOT PORTED, line 4097 -- licence and transfer state, removed with the licence code
//   isActivatingLicense -> NOT PORTED, line 4099 -- licence and transfer state, removed with the licence code
//   isVerifyingLicense -> NOT PORTED, line 4101 -- licence and transfer state, removed with the licence code
//   unreadDeviceDateFingerprint -> NOT PORTED, line 4103 -- licence and transfer state, removed with the licence code
//   hardwareId -> NOT PORTED, line 4105 -- licence and transfer state, removed with the licence code
//   licenseToken -> NOT PORTED, line 4107 -- licence and transfer state, removed with the licence code
//   isLicensed -> NOT PORTED, line 4109 -- licence and transfer state, removed with the licence code
//   licenseRestoredFromCache -> NOT PORTED, line 4111 -- licence and transfer state, removed with the licence code
//   licensedCallbacksFlushed -> NOT PORTED, line 4113 -- licence and transfer state, removed with the licence code
//   pendingLicensedCallbacks -> NOT PORTED, line 4115 -- licence and transfer state, removed with the licence code
//   showingTransferPanel -> NOT PORTED, line 4117 -- licence and transfer state, removed with the licence code
//   transferCodeSent -> NOT PORTED, line 4119 -- licence and transfer state, removed with the licence code
//   isRequestingTransferCode -> NOT PORTED, line 4121 -- licence and transfer state, removed with the licence code
//   isConfirmingTransfer -> NOT PORTED, line 4123 -- licence and transfer state, removed with the licence code
//   isDownloadingUpdate -> same, line 4125
//   isCheckingForUpdate -> same, line 4127
//   hasCheckedForUpdate -> same, line 4129
//   updateAvailable -> same, line 4131
//   updateFoldout -> same, line 4133
//   announcementFoldout -> same, line 4135
//   version -> same, line 4137
//   extraMenuLinks -> NOT PORTED, line 4139 -- empty in both builds and read only by ShowContextMenu, which LicenseFooter.BuildMenu replaces
//
// Line numbers are relative to the decompiled snapshot at the time of the port;
// the member names are the durable reference.
//
// DELIBERATE DEVIATION
// tooltipDragControlId was a control ID taken once from GUIUtility.GetControlID in the static
// initialiser, outside any IMGUI event. tooltipDragHint keeps only the hash and
// SceneViewPanel.CaptureTitle asks for the ID inside the event.
// hasUnappliedTestChanges was a flag set at line 6581 and cleared at 4558, 5786, 5916 and 5999.
// HasUnappliedTestChanges derives the same answer from cloneHasUnappliedChanges, so it cannot
// fall out of step with the per-clone flags.
// shapePanelResizeHandle has no shipped counterpart. The export sizes every DrawOverlay panel
// with sceneViewPanelResizeHandle (line 8098).
// version uses the SemVer constructor in place of the implicit string conversion.
// isTesting, colliderChangedDuringTest, selectedAvatar, sceneAvatars and avatarParameterNames are
// internal instead of private, for the inspectors lifted out to top-level types.
//
// 2019 vs 2022
// The 2019 build declares the same 84 fields in the same order with the same types and the same
// initialisers (2019 lines 5192-5358). Only the obfuscated names differ.
//
// NOTES
// isDownloadingUpdate, isCheckingForUpdate and hasCheckedForUpdate are declared here but nothing
// in the port reads or writes them. updateAvailable is only assigned by ApplyCachedUpdateInfo,
// which has no caller in the port.
// The summaries on cloneHasUnappliedChanges and HasUnappliedTestChanges still name an "Apply All
// Changes" button, and the one on originalToClone says the map is null outside test mode although
// it is initialised here as shipped.
// Historical port notes and mappings are archived at Git revision 306bc36.
//
// Audit status: VERIFIED -- all 84 fields at export lines 5190-5356 were compared by name, type
// and initialiser against the 2022 build and positionally against the 2019 build. 47 are declared
// here, 2 are replaced as described above and 35 are listed as NOT PORTED. This is a source
// comparison of declarations. No reader or writer of these fields is covered by this stamp.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using DreadScripts.Common;
using UnityEditor.AnimatedValues;
using UnityEngine;
using VRC.Dynamics;
using VRC.SDK3.Avatars.Components;
using VRC.SDK3.Dynamics.PhysBone.Components;

namespace DreadScripts.ADOverhaul
{
    /// <summary>
    /// The body of the Avatar Dynamics Overhaul tool: the replacement inspectors' shared drawing
    /// code, the scene-view shape handles, the PhysBone test-mode driver, and the update and
    /// licensing panels that frame them.
    /// </summary>
    /// <remarks>
    /// Every member of the original is static, and almost all of the state below is shared between
    /// the inspectors, the scene-view callbacks and the window rather than owned by any one of them.
    /// This file declares that shared state and nothing else; the members that read and write it are
    /// ported into sibling <c>ADOverhaul.*.cs</c> files.
    /// </remarks>
    internal sealed partial class ADOverhaul
    {
        #region PhysBone driver reflection

        /// <summary>
        /// Whether the <see cref="MethodInfo"/> fields below have been looked up yet. The lookup is
        /// done once, lazily, the first time test mode is entered.
        /// </summary>
        private static bool physBoneReflectionResolved;

        /// <summary>
        /// <c>PhysBoneManager.LateUpdate</c>. Test mode drives the VRChat PhysBone simulation by
        /// hand from an editor update, so it has to call the runtime's private Unity messages
        /// itself; nothing in the SDK exposes them.
        /// </summary>
        private static MethodInfo physBoneManagerLateUpdate;

        /// <summary>
        /// <c>PhysBoneManager.OnDestroy</c>, invoked when test mode tears its temporary scene down.
        /// </summary>
        private static MethodInfo physBoneManagerOnDestroy;

        /// <summary><c>VRCPhysBoneBase.Start</c>.</summary>
        private static MethodInfo physBoneStart;

        /// <summary><c>VRCPhysBoneBase.OnEnable</c>.</summary>
        private static MethodInfo physBoneOnEnable;

        /// <summary><c>VRCPhysBoneBase.OnDisable</c>.</summary>
        private static MethodInfo physBoneOnDisable;

        /// <summary><c>VRCPhysBoneColliderBase.Start</c>.</summary>
        private static MethodInfo physBoneColliderStart;

        /// <summary><c>VRCPhysBoneColliderBase.OnEnable</c>.</summary>
        private static MethodInfo physBoneColliderOnEnable;

        /// <summary><c>VRCPhysBoneColliderBase.OnDisable</c>.</summary>
        private static MethodInfo physBoneColliderOnDisable;

        #endregion

        #region PhysBone test mode

        /// <summary>Whether test mode is currently running.</summary>
        /// <remarks>
        /// Test mode duplicates the selected avatars into a throwaway "Physbone Tester" object and
        /// simulates their PhysBones in the editor, so changes can be previewed without entering
        /// play mode. It is force-disabled while the editor is playing.
        /// </remarks>
        internal static bool isTesting;

        /// <summary>
        /// The <see cref="PhysBoneManager"/> added to <see cref="testRoot"/>, which owns the
        /// simulation the editor update pumps by hand.
        /// </summary>
        private static PhysBoneManager testPhysBoneManager;

        /// <summary>
        /// The temporary "Physbone Tester" GameObject holding the duplicated hierarchy. Any
        /// pre-existing object of that name is destroyed first, so a leftover from a crashed session
        /// does not accumulate.
        /// </summary>
        private static GameObject testRoot;

        /// <summary>
        /// The distinct scene roots of the selection that test mode was started from -- the objects
        /// that get duplicated, not the duplicates.
        /// </summary>
        private static GameObject[] testSourceRoots;

        /// <summary>
        /// <c>Selection.gameObjects</c> as it was when test mode started, used to decide which of
        /// the duplicated transforms to re-select and to frame.
        /// </summary>
        private static GameObject[] selectedObjectsBeforeTest;

        /// <summary>
        /// <c>Selection.activeGameObject</c> as it was when test mode started. It supplies the
        /// position for <see cref="testRoot"/> and is restored as the active object on exit.
        /// </summary>
        private static GameObject activeObjectBeforeTest;

        /// <summary>Every PhysBone inside <see cref="testRoot"/>, including inactive ones.</summary>
        private static VRCPhysBone[] testPhysBones;

        /// <summary>
        /// Per-entry mirror of <see cref="testPhysBones"/>' enabled-and-active state as of the last
        /// simulation tick. The driver compares against it to synthesise OnEnable/OnDisable, which
        /// Unity will not send for a component it is not itself running.
        /// </summary>
        private static bool[] testPhysBoneEnabled;

        /// <summary>
        /// Whether <c>Start</c> has already been invoked on the matching entry of
        /// <see cref="testPhysBones"/>. Unity's contract is that Start runs once, before the first
        /// enable, and the driver reproduces that.
        /// </summary>
        private static bool[] testPhysBoneStarted;

        /// <summary>Every PhysBone collider inside <see cref="testRoot"/>, including inactive ones.</summary>
        private static VRCPhysBoneCollider[] testColliders;

        /// <summary>
        /// <see cref="testPhysBoneEnabled"/>'s counterpart for <see cref="testColliders"/>.
        /// </summary>
        private static bool[] testColliderEnabled;

        /// <summary>
        /// <see cref="testPhysBoneStarted"/>'s counterpart for <see cref="testColliders"/>.
        /// </summary>
        private static bool[] testColliderStarted;

        /// <summary>
        /// Maps each original scene object to its duplicate inside <see cref="testRoot"/>. Null
        /// while test mode is not running.
        /// </summary>
        private static Dictionary<UnityEngine.Object, UnityEngine.Object> originalToClone =
            new Dictionary<UnityEngine.Object, UnityEngine.Object>();

        /// <summary>
        /// The reverse of <see cref="originalToClone"/>, so an edit made on a duplicate can be
        /// copied back onto the object it came from.
        /// </summary>
        private static Dictionary<UnityEngine.Object, UnityEngine.Object> cloneToOriginal =
            new Dictionary<UnityEngine.Object, UnityEngine.Object>();

        /// <summary>
        /// Per duplicate, whether it has been edited since the last "Apply All Changes". Keyed by
        /// the duplicate, matching <see cref="cloneToOriginal"/>.
        /// </summary>
        private static Dictionary<UnityEngine.Object, bool> cloneHasUnappliedChanges =
            new Dictionary<UnityEngine.Object, bool>();

        /// <summary>
        /// Whether any entry of <see cref="cloneHasUnappliedChanges"/> is set. Drives the enabled
        /// state and the tint of the "Apply All Changes" button.
        /// </summary>
        private static bool HasUnappliedTestChanges =>
            cloneHasUnappliedChanges != null && cloneHasUnappliedChanges.Any(pair => pair.Key && pair.Value);

        /// <summary>
        /// Set when a collider inspector commits a change during test mode. Not every collider change
        /// can be picked up by the running simulation, so this triggers the restart prompt.
        /// </summary>
        internal static bool colliderChangedDuringTest;

        /// <summary>
        /// Whether the "Testing Restart Required" prompt has already been answered, so it is not
        /// raised again. Seeded from the persisted "don't ask again" setting when test mode starts.
        /// </summary>
        private static bool hasShownColliderRestartPrompt;

        #endregion

        #region Scene-view handle plumbing

        /// <summary>The drag-to-resize grip on the scene-view overlay panel.</summary>
        private static readonly ResizeHandle sceneViewPanelResizeHandle = new ResizeHandle();

        private static readonly ResizeHandle shapePanelResizeHandle = new ResizeHandle();
        private static readonly int tooltipDragHint = "ADOTooltipDragControlID".GetHashCode();

        #endregion

        #region Avatar selection

        /// <summary>
        /// The avatar the inspectors resolve parameter names, collision tags and playable layers
        /// against. Chosen from <see cref="sceneAvatars"/> by the "Target Avatar" picker.
        /// </summary>
        internal static VRCAvatarDescriptor selectedAvatar;

        /// <summary>Every avatar descriptor in the open scenes, refreshed alongside the selection.</summary>
        internal static VRCAvatarDescriptor[] sceneAvatars;

        /// <summary>
        /// Animator parameter names gathered from <see cref="selectedAvatar"/>'s non-default
        /// playable layers, minus the VRChat-reserved ones. Feeds the parameter-name dropdown next
        /// to contact receivers' parameter fields.
        /// </summary>
        internal static string[] avatarParameterNames;

        /// <summary>
        /// Collision tags in use anywhere under <see cref="selectedAvatar"/>, with VRChat's default
        /// tags folded in under a "Default/" prefix so the dropdown groups them.
        /// </summary>
        private static string[] avatarCollisionTags;

        /// <summary>
        /// Display names of the playable layers <see cref="selectedAvatar"/> actually has a
        /// controller for -- "Base", "Gesture", "FX" and so on.
        /// </summary>
        private static string[] avatarPlayableLayerNames;

        /// <summary>
        /// The <c>VRCAvatarDescriptor.AnimLayerType</c> value matching each entry of
        /// <see cref="avatarPlayableLayerNames"/>, positionally. The two are always rebuilt together.
        /// </summary>
        private static int[] avatarPlayableLayerTypes;

        #endregion

        #region Shape-handle toggles

        /// <summary>Whether the scene-view radius handle is active for the current shape.</summary>
        private static bool editingRadius;

        /// <summary>Whether the scene-view height handle is active for the current shape.</summary>
        private static bool editingHeight;

        /// <summary>Whether the scene-view position handle is active for the current shape.</summary>
        private static bool editingPosition;

        /// <summary>Whether the scene-view rotation handle is active for the current shape.</summary>
        private static bool editingRotation;

        /// <summary>
        /// Whether the shape type being drawn has a radius at all, and so whether
        /// <see cref="editingRadius"/> may be offered. Cleared toggles follow their capability flag
        /// down: turning the capability off also turns the toggle off.
        /// </summary>
        private static bool shapeHasRadius;

        /// <summary>Whether the shape type being drawn has a height. Gates <see cref="editingHeight"/>.</summary>
        private static bool shapeHasHeight;

        /// <summary>
        /// Whether the shape type being drawn is orientable. Gates <see cref="editingRotation"/>.
        /// </summary>
        private static bool shapeHasRotation;

        #endregion

        #region Update and announcement banner

        /// <summary>
        /// Whether the update package is downloading, which disables the download button. The
        /// download writes Assets/ADOverhaul.unitypackage and imports it.
        /// </summary>
        private static bool isDownloadingUpdate;

        /// <summary>Whether an update check is in flight.</summary>
        private static bool isCheckingForUpdate;

        /// <summary>
        /// Whether an update check has already completed this session, which suppresses further
        /// automatic checks regardless of the cached-for-today test.
        /// </summary>
        private static bool hasCheckedForUpdate;

        /// <summary>
        /// Whether the cached remote version is newer than <see cref="version"/>. Gates the update
        /// banner and its menu entry.
        /// </summary>
        private static bool updateAvailable;

        /// <summary>Expansion state of the update banner.</summary>
        private static readonly AnimBool updateFoldout = new AnimBool();

        /// <summary>Expansion state of the announcement banner.</summary>
        private static readonly AnimBool announcementFoldout = new AnimBool();

        /// <summary>
        /// The tool's own version, compared against the version the update check reports.
        /// </summary>
        private static readonly SemVer version = new SemVer("0.11.1");

        #endregion
    }
}
