// Reconstructed from: reverse-engineering/export/ADOverhaul2022/DreadScripts/ADOverhaul/ADOverhaul.cs
// Historical port notes and mappings are archived at Git revision 306bc36.
// Audit status: UNAUDITED -- recheck against the export before verifying.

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
        /// Set when a collider inspector commits a change during test mode. Collider changes cannot
        /// be picked up by the running simulation, so this triggers the restart prompt.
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
