// Reconstructed from: reverse-engineering/export/ADOverhaul2022/DreadScripts/ADOverhaul/ADOverhaul.cs
//
//   MapConfiguration     -> BeginShapeInspectorSession,  line 6091
//   OnPlayModeStateChanged -> StopTestModeOnEnteringPlayMode, line 6099, in ADOverhaul.SceneView.cs
//   CancelConfiguration  -> SetShapeEditOverlayActive,    line 6107
//   LogoutConfiguration  -> RefreshAvatarTables,          line 6120
//   SetupConfiguration   -> RefreshAvatarParameterNames,  line 6137
//   SelectConfiguration  -> ResetFoldouts,                line 6149
//
// Line numbers are relative to the decompiled snapshot at the time of the port;
// the member names are the durable reference.
//
// NOTES
// This file ports the avatar-refresh and shape-overlay plumbing of the outer ADOverhaul class,
// export lines 6091-6163. Members of the same region that live elsewhere:
// OnPlayModeStateChanged (6099) is in ADOverhaul.SceneView.cs, beside its only subscription.
// WriteConfiguration (6166), the [DidReloadScripts] hook that waits for Unity's custom-editor
// table and re-installs the four replacement inspectors, is ADOverhaul.InspectorInstall.cs.
// In the export, SetShapeEditOverlayActive is called with false from the three shape inspectors'
// OnDisable (1870, 2094, 2344) and with true only from MapConfiguration (6093), which the same
// three inspectors call from OnEnable (1865, 2089, 2339). In the port the two contact inspectors
// share ContactEditor.cs, so there are two call sites of each.
//
// NOT PORTED
// Both [InitializeOnLoadMethod] hooks of the class. Neither has a MAP entry here because neither
// falls in this file's region; they are recorded here because this file is the lifecycle file.
// DisableConfiguration (6704) is the licence gate. It calls RateConfiguration (6893), which loads
// the stored key from EditorPrefs "No1lKII9IzcBAbihub6nCg==LK" (6897), sets
// licenseKeyEntryRequired and licenseCheckedThisSession, and, when a key is present and
// a_VerifyOnProjectLoad is on, queues AssetConfiguration (6729). That path runs four `wmic ... get
// *` commands through ProcessRunner (6938-6950; ProcessRunner starts powershell.exe or cmd.exe
// with /c, export 490-520), caches the result in EditorPrefs "DSLICINF" (6918, 7073), keeps an
// install id in EditorPrefs "DreadScriptssid" (6883), adds a "HWID" field to the request (7233)
// and posts to https://us-central1-dreadscripts-c6b62.cloudfunctions.net/receiveCommand (7593).
// a_VerifyOnProjectLoad defaults to false (1491).
// MapIdentifier (7921) is the update check. When the cached day is today (ConnectSerializer,
// 7723) and a version is cached it calls ApplyCachedUpdateInfo (8007), which is local. Otherwise
// it queues CancelIdentifier (7939), which posts command "getdownloadinfo", the product id and
// the tool version to the same endpoint and stores the reply in the u_* settings.
// ApplyCachedUpdateInfo is ported in ADOverhaul.Menus.cs. No startup hook calls it in the port,
// and ConnectSerializer and CancelIdentifier are not ported.
//
// DELIBERATE DEVIATION
// 1. SetShapeEditOverlayActive(false) calls SetToolsHidden(ToolOwner.Shape, false) where the
//    export writes Tools.hidden = false (6112). SetToolsHidden (ADOverhaul.SceneView.cs) restores
//    the native tools only when no other owner, a PhysBone tool or a running preview, still wants
//    them hidden.
// 2. BeginShapeInspectorSession takes the inspector's SerializedObject and calls
//    SetShapeCapabilities(shape). MapConfiguration takes an Action and invokes it at the same
//    point (6094). The three callbacks the export passes (UpdateShapeCapabilities 1808 and 2038,
//    RecomputeShapeCapabilities 2292) differ only in the cast and are merged into
//    SetShapeCapabilities in ADOverhaul.SceneView.cs.
// 3. RefreshAvatarTables calls RefreshAvatarParameterNames before its null check, and that method
//    has a null check of its own. The export checks once, in RefreshAvatarTables (6123-6128), and
//    its RefreshAvatarParameterNames would throw on a null avatar. Same results for both paths.
// 4. The tables read Common's AvatarVocabulary (the same 23 collision tags and 23 reserved
//    parameter names as ADOEditorUtility.cs 1747-1759) and Common's PlayableLayers(), which also
//    tolerates a null layer array.
// 5. RefreshAvatarTables, RefreshAvatarParameterNames, ResetFoldouts and
//    SetShapeEditOverlayActive are internal where the export has private; PhysBoneEditor and the
//    shape inspectors are lifted-out types.
//
// 2019 vs 2022
// MapConfiguration (2019 ManageSystem, line 6094), OnPlayModeStateChanged (6102),
// RefreshAvatarParameterNames (6142) and ResetFoldouts (6154) are identical apart from local
// names. SetShapeEditOverlayActive (2019 ResolveSystem, 6110) and RefreshAvatarTables (2019
// VerifySystem, 6123) have their two arms in the opposite order and are otherwise identical.
//
// Audit status: VERIFIED -- re-diffed on 2026-12-27: the five members declared here were compared
// statement by statement with export lines 6091-6097 and 6107-6163 of the current 2022 snapshot
// and with their 2019 counterparts, and the only differences are the five deviations above. The
// call sites and the lines quoted in NOT PORTED were read in the current snapshot. Not run in
// Unity.

using DreadScripts.Common;
using System;
using System.Linq;
using UnityEditor;
using UnityEditor.AnimatedValues;
using UnityEditor.Animations;
using UnityEngine.Events;
using VRC.SDK3.Dynamics.Contact.Components;

namespace DreadScripts.ADOverhaul
{
    internal sealed partial class ADOverhaul
    {
        /// <summary>
        /// Registers or unregisters <see cref="DrawShapeEditOverlay"/> as a scene-GUI handler, and
        /// hands Unity's own transform tools back when it unregisters.
        /// </summary>
        /// <remarks>
        /// <para>
        /// The unsubscribe is unconditional and the re-subscribe only follows it. That idiom is what
        /// keeps the overlay registered exactly once however many inspectors ask for it: three of
        /// them -- <c>ContactReceiverEditor</c>, <c>ContactSenderEditor</c> and
        /// <c>PhysBoneColliderEditor</c> -- reach it with <see langword="false"/> directly from every
        /// <c>OnDisable</c> and with <see langword="true"/> from every <c>OnEnable</c> by way of
        /// <c>MapConfiguration</c>, and Unity enables an inspector again on each selection change, so
        /// a bare <c>+=</c> would accumulate a subscription per enable and draw the panel that many
        /// times over.
        /// </para>
        /// <para>
        /// Unregistering releases the shape editor's claim on the native tools.
        /// A PhysBone tool or a running preview may still need them hidden.
        /// </para>
        /// <para>
        /// All three shape inspectors reach this now: each <c>OnDisable</c> calls it directly with
        /// <see langword="false"/>, and each <c>OnEnable</c> reaches it with <see langword="true"/>
        /// through <see cref="BeginShapeInspectorSession"/>. That is why the unsubscribe above is
        /// unconditional rather than paired -- three inspectors enabling in succession would
        /// otherwise stack three subscriptions.
        /// </para>
        /// </remarks>
        internal static void SetShapeEditOverlayActive(bool active)
        {
            SceneView.duringSceneGui -= DrawShapeEditOverlay;

            if (active)
            {
                SceneView.duringSceneGui += DrawShapeEditOverlay;
            }
            else
            {
                SetToolsHidden(ToolOwner.Shape, false);
            }
        }

        /// <summary>
        /// Brings up the shared state a shape inspector needs on enable: the scene-view overlay, the
        /// selection's shape capabilities, and the avatar tables its fields read from.
        /// </summary>
        /// <remarks>
        /// Shared by the three shape inspectors -- collider, contact sender and contact receiver.
        /// The capabilities have to be set before anything draws and after the overlay is live.
        /// </remarks>
        internal static void BeginShapeInspectorSession(SerializedObject shape)
        {
            SetShapeEditOverlayActive(true);
            SetShapeCapabilities(shape);
            RefreshSceneAvatars(ref selectedAvatar, ref sceneAvatars);
            RefreshAvatarTables();
        }

        /// <summary>
        /// Rebuilds everything the inspectors derive from <see cref="selectedAvatar"/>: the playable
        /// layer lists, the animator parameter names and the collision tag list. Called whenever the
        /// target avatar changes.
        /// </summary>
        internal static void RefreshAvatarTables()
        {
            ADOEditorUtility.GetPopulatedPlayableLayers(selectedAvatar, ref avatarPlayableLayerNames, ref avatarPlayableLayerTypes);
            RefreshAvatarParameterNames();
            if (!selectedAvatar)
            {
                avatarCollisionTags = Array.Empty<string>();
                return;
            }

            // VRChat's built-in tags are removed and re-added under a "Default/" prefix so the
            // dropdown separates them from the avatar's own tags; the prefix is stripped again when
            // a default tag is picked.
            avatarCollisionTags = selectedAvatar.GetComponentsInChildren<VRCContactSender>()
                .SelectMany(sender => sender.collisionTags)
                .Concat(selectedAvatar.GetComponentsInChildren<VRCContactReceiver>()
                    .SelectMany(receiver => receiver.collisionTags))
                .Except(Common.AvatarVocabulary.CollisionTags)
                .Concat(Common.AvatarVocabulary.CollisionTags.Select(tag => "Default/" + tag))
                .Distinct()
                .ToArray();
        }

        /// <summary>
        /// Collects the animator parameter names the avatar's own playable layers declare, for the
        /// parameter-name dropdown next to contact receiver parameter fields.
        /// </summary>
        /// <remarks>
        /// Default layers are skipped -- their parameters are VRChat's, not the user's -- and so are
        /// the reserved parameter names, which a contact must never drive. Each controller is
        /// re-loaded from its asset path rather than used directly, because a descriptor may hold a
        /// runtime controller or a scene instance, and only the asset carries the parameter list the
        /// dropdown should offer.
        /// </remarks>
        internal static void RefreshAvatarParameterNames()
        {
            if (!selectedAvatar)
            {
                avatarParameterNames = Array.Empty<string>();
                return;
            }
            avatarParameterNames = selectedAvatar.PlayableLayers()
                .Where(layer => !layer.isDefault && layer.animatorController)
                .Select(layer => AssetDatabase.LoadAssetAtPath<AnimatorController>(AssetDatabase.GetAssetPath(layer.animatorController)))
                .Where(controller => controller)
                .SelectMany(controller => controller.parameters)
                .Select(parameter => parameter.name)
                .Where(name => !Common.AvatarVocabulary.DynamicsParameters.Contains(name))
                .Distinct()
                .ToArray();
        }

        /// <summary>
        /// Replaces every entry of a foldout-animation array with a fresh <see cref="AnimBool"/>
        /// carrying the same open/closed target, and subscribes <paramref name="onValueChanged"/> to
        /// each.
        /// </summary>
        /// <remarks>
        /// The inspectors keep their foldout animations in static arrays that outlive any one
        /// inspector instance, so the repaint callback has to be re-pointed at the current one every
        /// time an inspector is enabled. Rebuilding rather than re-subscribing is what avoids
        /// accumulating listeners onto destroyed editors; the target is carried across so the user's
        /// foldouts do not snap shut on every selection change. A null entry is a first run and
        /// starts closed.
        /// </remarks>
        internal static void ResetFoldouts(AnimBool[] foldouts, UnityAction onValueChanged)
        {
            for (int i = 0; i < foldouts.Length; i++)
            {
                if (foldouts[i] == null)
                {
                    foldouts[i] = new AnimBool();
                }
                else
                {
                    foldouts[i] = new AnimBool(foldouts[i].target);
                }

                foldouts[i].valueChanged.AddListener(onValueChanged);
            }
        }
    }
}
