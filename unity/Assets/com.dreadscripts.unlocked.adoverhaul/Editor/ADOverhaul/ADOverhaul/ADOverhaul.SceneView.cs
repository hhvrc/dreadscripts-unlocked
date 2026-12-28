// Reconstructed from: reverse-engineering/export/ADOverhaul2022/DreadScripts/ADOverhaul/ADOverhaul.cs
//
//   CalculateConfiguration -> DrawShapeEditOverlay,       line 5667
//   CalcConfiguration      -> DrawShapeEditToggles,       line 5697
//   DeleteConfiguration    -> DrawTestModeOverlay,        line 5714
//   DefineConfiguration    -> TickTestSimulation,         line 5794
//   DestroyConfiguration   -> ResolvePhysBoneReflection,  line 5865
//   NewConfiguration       -> ToggleTestMode,             line 5881
//   CompareConfiguration   -> RestartTestMode,            line 5899
//   VerifyConfiguration    -> StartTestMode,              line 5908
//   SetConfiguration       -> StopTestMode,               line 5980
//   SortConfiguration      -> SetShapeCapabilities,       line 6002
//   CustomizeConfiguration -> DrawCollisionTagElement,    line 6044
//   ConcatConfiguration    -> DrawCollisionTagsHeader,    line 6085
//   OnPlayModeStateChanged -> StopTestModeOnEnteringPlayMode, line 6099
//   InsertConfiguration    -> PromptForColliderRestart,   line 6589
//   ViewIdentifier         -> the local function RecordClonePairs, line 8237
//   ListAuthentication     -> dissolved into ResolvePhysBoneReflection, line 8519
//
// Line numbers are relative to the decompiled snapshot at the time of the port;
// the member names are the durable reference.
//
// NOTES
// The region is export lines 5667-6089 of the outer ADOverhaul class and holds four things: the
// shape-edit overlay (5667-5712), the PhysBone test-mode driver and its overlay (5714-6000), the
// shape capability flags (6002-6019) and the two ReorderableList callbacks of the contact
// "Collision Tags" list (6044-6089). InvokeConfiguration (6021) lies in the same range and
// belongs to ADOverhaul.PhysBoneDrawing.cs.
// The two lambdas DrawTestModeOverlay passes to DrawOverlay are named methods here:
// DrawTestingHeader (export 5727-5751) and DrawTestModeButtons (5751-5791).
// The fields are in ADOverhaul.State.cs. The shared overlay frame (DrawTitledOverlay 8076,
// DrawOverlay 8093, DrawSettingsButton 8117) is in ADOverhaul.Menus.cs, and DrawToggleButton,
// the export's DrawColoredToggleButton (6383), is in ADOverhaul.AvatarSelection.cs.
// ListAuthentication is a one-line type.GetMethod(name, flags) wrapper with no other caller.
// _003C_003Ec__DisplayClass54_0 (5171) and the ref parameter of ViewIdentifier are the capture of
// one local List<Transform>, which is the clonesToSelect local again.
// TransformHandles receives the same six flags in the same positions as the export (5725).
// Scene-GUI registration: DrawShapeEditOverlay is subscribed only by SetShapeEditOverlayActive
// (ADOverhaul.Lifecycle.cs). DrawTestModeOverlay is subscribed in StartTestMode and removed in
// StopTestMode, remove-then-add as in the export (5971-5972, 5983).
//
// NOT PORTED
// The licence gates in DrawShapeEditOverlay (5674-5678) and DrawCollisionTagElement (6062-6069).
// With the first gate failing the export sets Tools.hidden and draws nothing.
//
// DELIBERATE DEVIATION
// Only four members are still statement-level transcriptions: DrawShapeEditToggles,
// ResolvePhysBoneReflection, DrawCollisionTagElement (minus its gate) and
// DrawCollisionTagsHeader, plus StopTestModeOnEnteringPlayMode and PromptForColliderRestart,
// whose bodies equal OnPlayModeStateChanged (6099-6105) and InsertConfiguration (6589-6604).
// Everything else was reworked after the original port. Per member:
// 1. DrawShapeEditOverlay calls HandleShapeExit and SetToolsHidden(Shape, EditingShape) where
//    the export writes Tools.hidden = true (5673). Row count and panel size are unchanged.
// 2. Tools.hidden is managed everywhere through SetToolsHidden and the ToolOwner flags, which
//    remember the user's own setting and restore it when the last owner lets go. The export
//    writes Tools.hidden directly (5673, 5720, 5741).
// 3. ToggleTestMode ends a running session first, refuses to start in or on the way into play
//    mode, and ends the session if StartTestMode throws. The export flips isTesting, forces it
//    false in play mode and then always calls StopTestMode or StartTestMode (5883-5896), so a
//    toggle in play mode runs StopTestMode with no session.
// 4. RestartTestMode asks before discarding unapplied preview edits. The export is
//    `if (isTesting) ToggleTestMode(); ToggleTestMode();` (5901-5905) in both builds.
// 5. StartTestMode: ignores project assets and unloaded scenes when collecting roots; logs and
//    returns without a session when there is no root or the active object is outside them (the
//    export logs but leaves isTesting true, 5976, and dereferences the active object unchecked,
//    5933); sets isTesting itself; saves and later restores PhysBoneManager.Inst; does not look
//    for and destroy a leftover "Physbone Tester" (5924-5928); moves the tester to a preview
//    scene in Prefab Mode; records transform pairs; remaps references between separately cloned
//    roots; captures preview baselines; hides sources through HidePreviewSource where the export
//    calls SetActive(false) (5955); and subscribes assembly-reload, scene-save, prefab-stage,
//    play-mode, undo and modification callbacks the export does not have. The cloning loop, the
//    MapComponents calls, the active-selection choice, the manager setup and the six test arrays
//    still follow 5934-5966.
// 6. StopTestMode removes those subscriptions, guards the OnDestroy invoke, restores each
//    source's previous active state where the export calls SetActive(true) on all of them
//    (5992-5995), and closes the preview scene. The export's order is unsubscribe, restore
//    selection, invoke OnDestroy, destroy the tester, reactivate (5982-5999).
// 7. TickTestSimulation is one shared TickComponents loop for both arrays. It ends the session
//    when the manager is gone (the export toggles, 5861), skips a null entry, swallows a
//    MissingReferenceException from OnDisable on a destroyed component and tolerates a missing
//    Start method. VRCPhysBoneColliderBase has none in the SDK source read here, so the export's
//    collider Start call (5849) would throw there. The enable, start and disable order per component follows 5799-5857.
// 8. DrawTestModeOverlay subscribes the play-mode handler in StartTestMode. The export re-adds it
//    on every scene-GUI event and never removes it (5721-5722). It also tracks toolExitKey so the
//    key that closed a nested tool does not also stop the preview, and passes the panel size and
//    resize handle to DrawOverlay.
// 9. DrawTestModeButtons only stops on Enter or Escape when no nested tool, shape edit or text
//    field is active. "Apply All Changes" calls ApplyPendingChanges (ADOverhaul.MultiObjectApply.cs)
//    where the export copies each changed clone onto its original with CopySerialized
//    (5773-5786), which also copied references into the temporary hierarchy.
// 10. SetShapeCapabilities takes the SerializedObject, commits it and derives the three flags
//    itself. The export's member takes three bools (6002) computed by per-inspector callbacks
//    (1808, 2038, 2292). The mapping is the same: radius for sphere and capsule, height for
//    capsule, rotation for anything but a sphere.
// 11. ToggleTestMode, RestartTestMode, SetShapeCapabilities, DrawCollisionTagElement and
//    DrawCollisionTagsHeader are internal where the export has private.
// Members with no decompiled counterpart: HasPendingPreviewEdits, WarnIfPreviewContact,
// BeforePreviewSceneSave, AfterPreviewSceneSave, OnPreviewPrefabClosing, HidePreviewSource,
// ToolOwner, SetToolsHidden, RestoreNativeTools, EndTestSession, TickComponents, EditingShape,
// RecordToolExit, HandleShapeExit, TestPanelBounds and their backing fields.
//
// 2019 vs 2022
// No divergence in the export region. DrawShapeEditOverlay (2019 line 5669),
// DrawShapeEditToggles (5699), DrawTestModeOverlay (5716), RestartTestMode (5902), StopTestMode
// (2019 PushSystem, 5983), SetShapeCapabilities (6005), DrawCollisionTagElement (6047),
// DrawCollisionTagsHeader (6088), OnPlayModeStateChanged (6102) and ViewIdentifier (2019
// DisableStruct, 8240) are identical apart from local names. StartTestMode (2019 DefineSystem,
// 5911) and ResolvePhysBoneReflection (5868) differ only in the names of two fields.
// ToggleTestMode (5884) has its last branch inverted. TickTestSimulation (2019 SelectSystem,
// 5796) has the destroyed-component arm of the PhysBone loop and the enable arm of the collider
// loop the other way round, with the same calls in the same order.
//
// Audit status: PARTIAL -- every member was compared with export 5667-6089, 6099-6105, 6589-6604 and
// 8237-8249 in the 2022 build. The six members named at the top of DELIBERATE DEVIATION match
// statement for statement. The shape flags match all three export callbacks, including mixed
// selections and shapes other than sphere and capsule. The baseline, pending-edit and header checks in
// ADOverhaul.MultiObjectApply.cs and SceneViewPanel.Measure were read with their callers here, and no
// fault was found. Every reflected PhysBone method except the collider Start exists in the SDK. Open: the
// preview scene, save callbacks, reference remapping and tool-visibility ownership have no original to
// compare with, and they depend on native Scene view and serialization behaviour that source reading
// cannot confirm. tests/COVERAGE.md records earlier live runs. Several XML comments in the body still
// describe the earlier transcription.

using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using DreadScripts.Common;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using VRC.Dynamics;
using VRC.SDK3.Dynamics.PhysBone.Components;

namespace DreadScripts.ADOverhaul
{
    internal sealed partial class ADOverhaul
    {
        #region Shape-handle overlay

        /// <summary>
        /// Scene-view overlay listing the shape properties currently being edited by hand, drawn
        /// while any of the four edit toggles is on.
        /// </summary>
        /// <remarks>
        /// A <c>SceneView.duringSceneGui</c> handler, subscribed and unsubscribed by
        /// <see cref="SetShapeEditOverlayActive"/> (ADOverhaul.Lifecycle.cs). It hides Unity's own
        /// transform tools for as long as an edit toggle is on, because the tool's handles and
        /// Unity's would otherwise overlap on the same object; the last active tool restores
        /// the previous visibility setting through SetToolsHidden.
        /// <para>
        /// The panel is sized from the number of rows <see cref="DrawShapeEditToggles"/> will
        /// actually draw: a base of one for the always-present Position row, plus one for each shape
        /// capability the current component has, at 20 pixels a row over a 45-pixel frame.
        /// </para>
        /// </remarks>
        private static void DrawShapeEditOverlay(SceneView sceneView)
        {
            HandleShapeExit();
            SetToolsHidden(ToolOwner.Shape, EditingShape);
            if (!EditingShape)
            {
                return;
            }

            int rows = 1;
            if (shapeHasRadius)
            {
                rows++;
            }

            if (shapeHasHeight)
            {
                rows++;
            }

            if (shapeHasRotation)
            {
                rows++;
            }

            DrawTitledOverlay(sceneView, "Editing", DrawShapeEditToggles, 200f, 45 + 20 * rows);
        }

        /// <summary>
        /// The body of <see cref="DrawShapeEditOverlay"/>: one toggle per editable shape property,
        /// tinted green when on and red when off.
        /// </summary>
        /// <remarks>
        /// Position has no capability flag and so is always offered; the other three appear only
        /// when the shape being drawn supports them. The row order -- radius, height, position,
        /// rotation -- is the order the properties appear in the inspector, not the field order.
        /// </remarks>
        private static void DrawShapeEditToggles()
        {
            if (shapeHasRadius)
            {
                DrawToggleButton("Radius", ref editingRadius);
            }

            if (shapeHasHeight)
            {
                DrawToggleButton("Height", ref editingHeight);
            }

            DrawToggleButton("Position", ref editingPosition);

            if (shapeHasRotation)
            {
                DrawToggleButton("Rotation", ref editingRotation);
            }
        }

        #endregion

        #region PhysBone test mode

        /// <summary>
        /// Looks up the private Unity messages that PhysBone test mode has to invoke by hand, once
        /// per domain load.
        /// </summary>
        /// <remarks>
        /// Test mode runs the VRChat PhysBone simulation inside the editor, outside play mode, which
        /// means Unity never sends <c>Start</c>, <c>OnEnable</c>, <c>OnDisable</c> or the manager's
        /// <c>LateUpdate</c> to the duplicated components. The driver synthesises them, and the SDK
        /// exposes none of the four publicly, so each is fetched reflectively here and cached.
        /// <para>
        /// The lookups go against the <c>Base</c> types rather than <c>VRCPhysBone</c> /
        /// <c>VRCPhysBoneCollider</c> because that is where the SDK declares the messages; a lookup
        /// on the concrete type with <see cref="System.Reflection.BindingFlags.NonPublic"/> would not
        /// see an inherited private member.
        /// </para>
        /// </remarks>
        private static void ResolvePhysBoneReflection()
        {
            if (physBoneReflectionResolved)
            {
                return;
            }

            physBoneReflectionResolved = true;

            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;

            physBoneManagerLateUpdate = typeof(PhysBoneManager).GetMethod("LateUpdate", flags);
            physBoneManagerOnDestroy = typeof(PhysBoneManager).GetMethod("OnDestroy", flags);

            physBoneStart = typeof(VRCPhysBoneBase).GetMethod("Start", flags);
            physBoneOnEnable = typeof(VRCPhysBoneBase).GetMethod("OnEnable", flags);
            physBoneOnDisable = typeof(VRCPhysBoneBase).GetMethod("OnDisable", flags);

            physBoneColliderStart = typeof(VRCPhysBoneColliderBase).GetMethod("Start", flags);
            physBoneColliderOnEnable = typeof(VRCPhysBoneColliderBase).GetMethod("OnEnable", flags);
            physBoneColliderOnDisable = typeof(VRCPhysBoneColliderBase).GetMethod("OnDisable", flags);
        }

        /// <summary>
        /// Starts test mode if it is off and stops it if it is on, and is the single entry point for
        /// both. Never starts while the editor is playing, where the real simulation already runs.
        /// </summary>
        internal static void ToggleTestMode()
        {
            if (isTesting)
            {
                EndTestSession();
                return;
            }
            if (Application.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode) return;

            ResolvePhysBoneReflection();
            try { StartTestMode(); }
            catch
            {
                EndTestSession();
                throw;
            }
        }

        /// <summary>
        /// Restarts test mode, so that changes the running simulation cannot pick up -- collider
        /// edits, chiefly -- take effect.
        /// </summary>
        /// <remarks>
        /// Pending edits require an explicit decision. A partial apply leaves the
        /// current session open so the user can resolve missing references.
        /// </remarks>
        internal static void RestartTestMode()
        {
            if (isTesting && HasPendingPreviewEdits)
            {
                int choice = EditorUtility.DisplayDialogComplex("Restart PhysBone testing?",
                    "Restarting discards unapplied edits on the preview. Apply them to the original first?",
                    "Apply All and Restart", "Cancel", "Discard and Restart");
                if (choice == 1) return;
                if (choice == 0)
                {
                    ApplyPendingChanges(null);
                    // A reference may still point at an object that exists only in preview.
                    if (HasPendingPreviewEdits) return;
                }
            }
            EndTestSession();
            ToggleTestMode();
        }

        private static bool HasPendingPreviewEdits => HasUnappliedTestChanges ||
            (cloneHasUnappliedChanges != null && cloneHasUnappliedChanges.Keys.Any(HeaderChanged));

        internal static void WarnIfPreviewContact(UnityEngine.Object[] inspected)
        {
            if (isTesting && testRoot && inspected.OfType<Component>().Any(c => c && c.transform.IsChildOf(testRoot.transform)))
                EditorGUILayout.HelpBox("Contact edits on the preview are temporary. Edit the original to keep them.", MessageType.Info);
        }

        private static Dictionary<GameObject, bool> previousRootStates;
        private static readonly HashSet<Scene> savingPreviewScenes = new HashSet<Scene>();

        // The originals are disabled only for preview. Never serialize that temporary state.
        private static void BeforePreviewSceneSave(Scene scene, string path)
        {
            if (!isTesting || previousRootStates == null) return;
            foreach (var pair in previousRootStates)
            {
                if (!pair.Key || !pair.Value || pair.Key.scene != scene) continue;
                savingPreviewScenes.Add(scene);
                pair.Key.SetActive(true);
            }
        }

        private static void AfterPreviewSceneSave(Scene scene)
        {
            if (!savingPreviewScenes.Remove(scene) || !isTesting || previousRootStates == null) return;
            foreach (var pair in previousRootStates)
                if (pair.Key && pair.Value && pair.Key.scene == scene) pair.Key.SetActive(false);
        }

        // Prefab Mode saves its root directly. Toggling activation even after a save
        // dirties the prefab again. Only hide objects that the user had visible.
        private static PrefabStage previewStage;
        private static Scene prefabSimulationScene;
        private static readonly List<GameObject> hiddenPrefabObjects = new List<GameObject>();

        private static void OnPreviewPrefabClosing(PrefabStage stage)
        {
            if (stage == previewStage) EndTestSession();
        }

        private static void HidePreviewSource(GameObject root)
        {
            if (!previewStage || root.scene != previewStage.scene)
            {
                previousRootStates[root] = root.activeSelf;
                root.SetActive(false);
                return;
            }

            var visibility = SceneVisibilityManager.instance;
            foreach (var item in root.GetComponentsInChildren<Transform>(true))
                if (!visibility.IsHidden(item.gameObject)) hiddenPrefabObjects.Add(item.gameObject);
            if (hiddenPrefabObjects.Count != 0) visibility.Hide(hiddenPrefabObjects.ToArray(), false);
        }

        private static PhysBoneManager previousManager;
        [System.Flags]
        internal enum ToolOwner { Shape = 1, PhysBone = 2, Preview = 4 }

        private static ToolOwner hiddenBy;
        private static bool previousToolsHidden;

        // Scene views share native tools. Capture the original setting once,
        // even when a preview and an inspector tool overlap.
        internal static void SetToolsHidden(ToolOwner owner, bool hide)
        {
            var next = hide ? hiddenBy | owner : hiddenBy & ~owner;
            if (next == hiddenBy) return;
            if (hiddenBy == 0)
            {
                previousToolsHidden = Tools.hidden;
                AssemblyReloadEvents.beforeAssemblyReload += RestoreNativeTools;
            }
            hiddenBy = next;
            if (hiddenBy == 0) RestoreNativeTools();
            else Tools.hidden = true;
        }

        private static void RestoreNativeTools()
        {
            AssemblyReloadEvents.beforeAssemblyReload -= RestoreNativeTools;
            hiddenBy = 0;
            Tools.hidden = previousToolsHidden;
        }

        private static void EndTestSession()
        {
            if (!isTesting) return;
            isTesting = false;
            StopTestMode();
        }

        /// <summary>
        /// Builds the throwaway simulation scene: duplicates the selected avatars under a hidden
        /// "Physbone Tester" object, deactivates the originals, wires up a
        /// <see cref="PhysBoneManager"/>, and subscribes the editor update and scene GUI that drive
        /// and frame it.
        /// </summary>
        /// <remarks>
        /// <para>
        /// Working on duplicates rather than the originals is what makes the whole feature safe: the
        /// simulation moves transforms every frame, and doing that to the real hierarchy outside play
        /// mode would dirty the scene irrecoverably. The originals are deactivated so the two copies
        /// do not overlap visually, and <see cref="cloneToOriginal"/> is what lets an edit made on a
        /// duplicate be copied back afterwards.
        /// </para>
        /// <para>
        /// <see cref="testRoot"/> carries <see cref="HideFlags.DontSaveInEditor"/> and
        /// <see cref="HideFlags.DontSaveInBuild"/> but is deliberately not hidden in the hierarchy --
        /// the user has to be able to select the duplicates to inspect them. Cleanup uses the
        /// session reference so unrelated objects with the same name survive.
        /// </para>
        /// <para>
        /// The selection is remapped onto the duplicates so the inspector keeps showing "the same"
        /// component: the active object is matched by its PhysBone first and its collider second, and
        /// every other selected object is matched positionally by
        /// <see cref="ADOEditorUtility.MapComponents{T}"/> walking the two hierarchies together.
        /// </para>
        /// </remarks>
        private static void StartTestMode()
        {
            // Seeded, not assigned: a prompt already dismissed earlier in this domain stays dismissed
            // even when the persisted "don't ask again" is off.
            hasShownColliderRestartPrompt |= ADOSettings.instance.hasReadColliderTestingWarning;

            selectedObjectsBeforeTest = Selection.gameObjects;
            activeObjectBeforeTest = Selection.activeGameObject;

            // Project assets may be selected alongside scene instances. Never deactivate an asset.
            testSourceRoots = Selection.transforms.Where(t => t && !EditorUtility.IsPersistent(t) &&
                t.gameObject.scene.IsValid() && t.gameObject.scene.isLoaded)
                .Select(t => t.root.gameObject).Distinct().ToArray();
            if (testSourceRoots.Length == 0 || !activeObjectBeforeTest ||
                !testSourceRoots.Contains(activeObjectBeforeTest.transform.root.gameObject))
            {
                EditorLog.ADOverhaul.Write("No Active Objects with PhysBones found in the scene.", UnityEngine.LogType.Error);
                return;
            }

            previousManager = PhysBoneManager.Inst;
            isTesting = true;
            previousRootStates = new Dictionary<GameObject, bool>();
            originalToClone = new Dictionary<UnityEngine.Object, UnityEngine.Object>();
            cloneToOriginal = new Dictionary<UnityEngine.Object, UnityEngine.Object>();
            cloneHasUnappliedChanges = new Dictionary<UnityEngine.Object, bool>();
            var clonesToSelect = new List<Transform>();

            VRCPhysBone[] sourcePhysBones = testSourceRoots
                .SelectMany(o => o.GetComponentsInChildren<VRCPhysBone>(true))
                .ToArray();
            VRCPhysBoneColliderBase[] sourceColliders = testSourceRoots
                .SelectMany(o => o.GetComponentsInChildren<VRCPhysBoneColliderBase>(true))
                .ToArray();

            AssemblyReloadEvents.beforeAssemblyReload += EndTestSession;
            EditorSceneManager.sceneSaving += BeforePreviewSceneSave;
            EditorSceneManager.sceneSaved += AfterPreviewSceneSave;
            PrefabStage.prefabStageClosing += OnPreviewPrefabClosing;
            EditorApplication.playModeStateChanged += StopTestModeOnEnteringPlayMode;
            testRoot = new GameObject("Physbone Tester")
            {
                hideFlags = HideFlags.DontSaveInEditor | HideFlags.DontSaveInBuild
            };
            previewStage = PrefabStageUtility.GetPrefabStage(activeObjectBeforeTest);
            if (previewStage)
            {
                // Keep the tester out of the prefab asset and visible in its isolated Scene view.
                prefabSimulationScene = EditorSceneManager.NewPreviewScene();
                EditorSceneManager.SetSceneCullingMask(prefabSimulationScene, activeObjectBeforeTest.sceneCullingMask);
                SceneManager.MoveGameObjectToScene(testRoot, prefabSimulationScene);
            }
            testRoot.transform.position = activeObjectBeforeTest.transform.position;

            previewClone = null;
            foreach (GameObject sourceRoot in testSourceRoots)
            {
                GameObject clonedRoot = UnityEngine.Object.Instantiate(
                    sourceRoot,
                    sourceRoot.transform.position,
                    sourceRoot.transform.rotation,
                    testRoot.transform);
                if (testSourceRoots.Length == 1) previewClone = clonedRoot.transform;

                RecordTransformPairs(sourceRoot.transform, clonedRoot.transform);

                Dictionary<VRCPhysBone, VRCPhysBone> physBoneMap =
                    ADOEditorUtility.MapComponents(sourceRoot.transform, clonedRoot.transform, true, sourcePhysBones);
                Dictionary<VRCPhysBoneColliderBase, VRCPhysBoneColliderBase> colliderMap =
                    ADOEditorUtility.MapComponents(sourceRoot.transform, clonedRoot.transform, true, sourceColliders);

                VRCPhysBone activePhysBone = activeObjectBeforeTest.GetComponent<VRCPhysBone>();
                if (activePhysBone != null && physBoneMap.TryGetValue(activePhysBone, out VRCPhysBone clonedPhysBone) && clonedPhysBone != null)
                {
                    Selection.activeGameObject = clonedPhysBone.gameObject;
                }
                else
                {
                    VRCPhysBoneColliderBase activeCollider = activeObjectBeforeTest.GetComponent<VRCPhysBoneColliderBase>();
                    if (activeCollider != null && colliderMap.TryGetValue(activeCollider, out VRCPhysBoneColliderBase clonedCollider) && clonedCollider != null)
                    {
                        Selection.activeGameObject = clonedCollider.gameObject;
                    }
                }

                RecordClonePairs(physBoneMap);
                RecordClonePairs(colliderMap);

                HidePreviewSource(sourceRoot);
            }

            // Instantiate remaps references within one hierarchy. Resolve links between
            // separately cloned roots after all pairs exist, before the SDK reads them.
            if (testSourceRoots.Length > 1)
            {
                T InPreview<T>(T value) where T : UnityEngine.Object =>
                    value && originalToClone.TryGetValue(value, out var mapped) ? (T)mapped : value;

                foreach (var bone in testRoot.GetComponentsInChildren<VRCPhysBone>(true))
                {
                    bone.rootTransform = InPreview(bone.rootTransform);
                    if (bone.ignoreTransforms != null)
                        for (int i = 0; i < bone.ignoreTransforms.Count; i++)
                            bone.ignoreTransforms[i] = InPreview(bone.ignoreTransforms[i]);
                    if (bone.colliders != null)
                        for (int i = 0; i < bone.colliders.Count; i++)
                            bone.colliders[i] = InPreview(bone.colliders[i]);
                }
                foreach (var shape in testRoot.GetComponentsInChildren<VRCPhysBoneColliderBase>(true))
                    shape.rootTransform = InPreview(shape.rootTransform);
            }

            CapturePreviewBaselines();
            testPhysBoneManager = testRoot.AddComponent<PhysBoneManager>();
            PhysBoneManager.Inst = testPhysBoneManager;
            testPhysBoneManager.IsSDK = true;
            testPhysBoneManager.Init();

            testPhysBones = testRoot.GetComponentsInChildren<VRCPhysBone>(true);
            testPhysBoneEnabled = new bool[testPhysBones.Length];
            testPhysBoneStarted = new bool[testPhysBones.Length];

            testColliders = testRoot.GetComponentsInChildren<VRCPhysBoneCollider>(true);
            testColliderEnabled = new bool[testColliders.Length];
            testColliderStarted = new bool[testColliders.Length];

            Selection.objects = clonesToSelect.Select(t => t.gameObject).ToArray();

            // Remove-then-add, so that starting a session while one is somehow already registered
            // still leaves exactly one subscription.
            EditorApplication.update -= TickTestSimulation;
            EditorApplication.update += TickTestSimulation;
            Undo.undoRedoPerformed -= RefreshPendingChanges;
            Undo.undoRedoPerformed += RefreshPendingChanges;
            Undo.postprocessModifications -= TrackPreviewEdits;
            Undo.postprocessModifications += TrackPreviewEdits;

            SceneView.duringSceneGui -= DrawTestModeOverlay;
            SceneView.duringSceneGui += DrawTestModeOverlay;

            // Lets edited transform references be applied back. Matched by sibling index because
            // sibling names need not be unique.
            void RecordTransformPairs(Transform source, Transform clone)
            {
                cloneToOriginal.Add(clone, source);
                if (testSourceRoots.Length > 1) originalToClone.Add(source, clone);
                int count = Mathf.Min(source.childCount, clone.childCount);
                for (int i = 0; i < count; i++)
                    RecordTransformPairs(source.GetChild(i), clone.GetChild(i));
            }

            // ViewIdentifier (8410), restored from its capture-struct form: records both directions
            // of the mapping and remembers which duplicates the user had selected the originals of.
            void RecordClonePairs<T>(Dictionary<T, T> map) where T : Component
            {
                foreach (KeyValuePair<T, T> pair in map)
                {
                    originalToClone.Add(pair.Key, pair.Value);
                    cloneToOriginal.Add(pair.Value, pair.Key);
                    cloneHasUnappliedChanges.Add(pair.Value, false);

                    if (selectedObjectsBeforeTest.Contains(pair.Key.gameObject))
                    {
                        clonesToSelect.Add(pair.Value.transform);
                    }
                }
            }
        }

        /// <summary>
        /// Tears the simulation scene down and puts the scene back the way it was.
        /// </summary>
        /// <remarks>
        /// Order matters here. The selection is restored before the duplicates are destroyed, so no
        /// inspector is left pointing at an object that is about to vanish; the manager's
        /// <c>OnDestroy</c> is invoked by hand before <see cref="testRoot"/> goes, because Unity will
        /// not send it outside play mode and the SDK uses it to release the simulation's buffers. The
        /// source roots are reactivated last, and are filtered for null on the way -- a root the user
        /// deleted during the session is skipped rather than throwing.
        /// <para>
        /// Unapplied edits are discarded silently: the dictionaries are dropped without consulting
        /// <see cref="HasUnappliedTestChanges"/>. That is what shipped, and it is why the overlay
        /// puts "Apply All Changes" next to "Stop Testing".
        /// </para>
        /// </remarks>
        private static void StopTestMode()
        {
            toolExitKey = KeyCode.None;
            EditorApplication.update -= TickTestSimulation;
            Undo.undoRedoPerformed -= RefreshPendingChanges;
            Undo.postprocessModifications -= TrackPreviewEdits;
            SceneView.duringSceneGui -= DrawTestModeOverlay;

            AssemblyReloadEvents.beforeAssemblyReload -= EndTestSession;
            EditorSceneManager.sceneSaving -= BeforePreviewSceneSave;
            EditorSceneManager.sceneSaved -= AfterPreviewSceneSave;
            PrefabStage.prefabStageClosing -= OnPreviewPrefabClosing;
            savingPreviewScenes.Clear();
            EditorApplication.playModeStateChanged -= StopTestModeOnEnteringPlayMode;
            SetToolsHidden(ToolOwner.Preview, false);
            Selection.objects = selectedObjectsBeforeTest;
            Selection.activeObject = activeObjectBeforeTest;

            try
            {
                if (testPhysBoneManager) physBoneManagerOnDestroy?.Invoke(testPhysBoneManager, null);
            }
            finally
            {
                foreach (var baseline in previewBaselines.Values) baseline.Release();
                previewBaselines.Clear();
                previewChains.Clear();
                if (testRoot) UnityEngine.Object.DestroyImmediate(testRoot);
                previewClone = null;
                testRoot = null;
                testPhysBoneManager = null;
                PhysBoneManager.Inst = previousManager;
                previousManager = null;
                if (previousRootStates != null)
                    foreach (var pair in previousRootStates)
                        if (pair.Key) pair.Key.SetActive(pair.Value);
                previousRootStates = null;
                if (prefabSimulationScene.IsValid()) EditorSceneManager.ClosePreviewScene(prefabSimulationScene);
                prefabSimulationScene = default;
                if (hiddenPrefabObjects.Count != 0)
                    SceneVisibilityManager.instance.Show(hiddenPrefabObjects.Where(item => item).ToArray(), false);
                hiddenPrefabObjects.Clear();
                previewStage = null;
            }

            originalToClone = cloneToOriginal = null;
            cloneHasUnappliedChanges = null;
            colliderChangedDuringTest = false;
        }

        /// <summary>
        /// One simulation step, run from <see cref="EditorApplication.update"/>: pumps the PhysBone
        /// manager and synthesises the Unity messages the duplicated components would otherwise never
        /// receive.
        /// </summary>
        /// <remarks>
        /// <para>
        /// Outside play mode Unity does not run <c>Start</c>, <c>OnEnable</c> or <c>OnDisable</c> on
        /// anything, so the driver tracks each component's enabled-and-active state itself and calls
        /// the matching private message whenever it changes. <c>Start</c> is invoked once per
        /// component, on its first enable, which is the order Unity itself guarantees and which the
        /// SDK's OnEnable depends on.
        /// </para>
        /// <para>
        /// A previously enabled component that was destroyed still needs to leave the SDK manager.
        /// </para>
        /// <para>
        /// The missing-manager early exit is what makes a session survive its own scene being
        /// deleted: rather than throwing every frame, it toggles test mode, which lands in
        /// <see cref="StopTestMode"/> and unsubscribes this method.
        /// </para>
        /// </remarks>
        private static void TickTestSimulation()
        {
            // A failed save may not send sceneSaved. Resume on the next editor tick.
            if (savingPreviewScenes.Count != 0)
                foreach (var scene in savingPreviewScenes.ToArray()) AfterPreviewSceneSave(scene);
            // An update already queued before StopTestMode can still arrive.
            if (!isTesting) return;
            if (!testPhysBoneManager)
            {
                EndTestSession();
                return;
            }

            physBoneManagerLateUpdate.Invoke(testPhysBoneManager, null);

            TickComponents(testPhysBones, testPhysBoneEnabled, testPhysBoneStarted,
                physBoneOnEnable, physBoneOnDisable, physBoneStart);
            TickComponents(testColliders, testColliderEnabled, testColliderStarted,
                physBoneColliderOnEnable, physBoneColliderOnDisable, physBoneColliderStart);
        }

        private static void TickComponents(Behaviour[] components, bool[] enabled, bool[] started,
            MethodInfo onEnable, MethodInfo onDisable, MethodInfo start)
        {
            for (int i = 0; i < components.Length; i++)
            {
                var component = components[i];
                bool active = component && component.enabled && component.gameObject.activeInHierarchy;
                if (enabled[i] == active) continue;
                enabled[i] = active;
                if (!active)
                {
                    // The managed wrapper retains the chain and shape IDs used by the
                    // SDK removal queues, even after Unity destroys the native object.
                    if (ReferenceEquals(component, null)) continue;
                    try { onDisable.Invoke(component, null); }
                    catch (TargetInvocationException error) when (!component && error.InnerException is MissingReferenceException)
                    {
                        // Older SDK callbacks may also access the destroyed native object.
                    }
                    continue;
                }

                onEnable.Invoke(component, null);
                if (started[i]) continue;
                started[i] = true;
                // Recent SDK colliders initialize in OnEnable and have no Start callback.
                start?.Invoke(component, null);
            }
        }

        /// <summary>
        /// Stops test mode when the editor is about to enter play mode.
        /// </summary>
        /// <remarks>
        /// The simulation scene is made of scene objects, so it would otherwise be carried into play
        /// mode alongside the real avatars -- both simulating, and the originals still deactivated.
        /// <c>ExitingEditMode</c> is the last callback that can still touch the edit-mode scene.
        /// <para>
        /// This is decompiled <c>FillConfiguration</c> (6488), which belongs to
        /// ADOverhaul.Lifecycle.cs's region; the name is deliberately distinct so the two can coexist
        /// if that region lands its own copy. See the file header.
        /// </para>
        /// </remarks>
        private static void StopTestModeOnEnteringPlayMode(PlayModeStateChange stateChange)
        {
            if (stateChange == PlayModeStateChange.ExitingEditMode && isTesting)
            {
                ToggleTestMode();
            }
        }

        /// <summary>
        /// The test-mode scene-view overlay: transform handles on the simulation root, a header with
        /// a "hide native tools" toggle, and the Stop / Restart / Apply All Changes buttons.
        /// </summary>
        /// <remarks>
        /// <para>
        /// A <c>SceneView.duringSceneGui</c> handler, subscribed by <see cref="StartTestMode"/> and
        /// unsubscribed by <see cref="StopTestMode"/>. Reload and play-mode hooks have the same lifetime.
        /// </para>
        /// <para>
        /// The transform handles are drawn for the simulation root itself, so the whole duplicated
        /// hierarchy can be dragged somewhere with room to swing. Scale is suppressed because scaling
        /// the root would rescale the simulation.
        /// </para>
        /// <para>
        /// "Stop Testing" also responds to Escape and Enter, in that order and short-circuiting, so a
        /// key press is consumed by the button's own handler and not by the scene view.
        /// </para>
        /// </remarks>
        private static void DrawTestModeOverlay(SceneView sceneView)
        {
            if (!isTesting)
            {
                return;
            }

            var input = Event.current;
            if (input.rawType == EventType.MouseDown ||
                (input.rawType == EventType.KeyUp && input.keyCode == toolExitKey))
                toolExitKey = KeyCode.None;
            HandleShapeExit();
            SetToolsHidden(ToolOwner.Preview, ADOSettings.instance.hideToolsDuringTesting);

            if (testRoot != null)
            {
                ADOEditorUtility.TransformHandles(
                    testRoot.transform,
                    forceMove: true,
                    forceRotate: true,
                    forceScale: false,
                    suppressMove: false,
                    suppressRotate: false,
                    suppressScale: true);
            }

            DrawOverlay(sceneView, DrawTestingHeader, DrawTestModeButtons, TestPanelWidth, TestPanelHeight,
                sceneViewPanelResizeHandle);
        }

        private static Rect DrawTestingHeader()
        {
            using (new GUILayout.HorizontalScope())
            {
                bool toolsHidden = ADOSettings.instance.hideToolsDuringTesting;
                string tooltip = toolsHidden
                    ? "Native tools are hidden during test."
                    : "Native tools are visible during test.";

                using (new GUIColorScope(GUIColorScope.ColoringType.FG, toolsHidden, EditorPalette.Valid, EditorPalette.Error))
                {
                    if (ADOEditorUtility.styles.IconButton(new GUIContent(ADOEditorUtility.contents.customTool) { tooltip = tooltip }))
                    {
                        ADOSettings.instance.hideToolsDuringTesting.Toggle();

                        SetToolsHidden(ToolOwner.Preview, ADOSettings.instance.hideToolsDuringTesting);
                    }
                }

                GUILayout.FlexibleSpace();
                GUILayout.Label("Testing", ADOEditorUtility.styles.centeredBoldRichLabel);
                var titleRect = GUILayoutUtility.GetLastRect();
                GUILayout.FlexibleSpace();
                DrawSettingsButton();
                return titleRect;
            }
        }

        private static bool EditingShape => editingPosition || editingRotation || editingRadius || editingHeight;

        // Scene callbacks run in subscription order. Whichever sees the key first must
        // consume it before clearing the tool, or the preview can also process it as Stop.
        // Ignore key repeat until the key that closed the nested editor is released.
        private static KeyCode toolExitKey;

        internal static void RecordToolExit(KeyCode key)
        {
            if (isTesting) toolExitKey = key;
        }

        private static void HandleShapeExit()
        {
            var key = Event.current.keyCode;
            if (!EditingShape || EditorGUIUtility.editingTextField ||
                !(ADOEditorUtility.CancelPressed() || ADOEditorUtility.SubmitPressed())) return;
            RecordToolExit(key);
            editingPosition = editingRotation = editingRadius = editingHeight = false;
            SetToolsHidden(ToolOwner.Shape, false);
            SceneView.RepaintAll();
        }

        private const float TestPanelWidth = 200f, TestPanelHeight = 104f;

        internal static Rect? TestPanelBounds(SceneView view, PositionFlag alignment) =>
            isTesting ? SceneViewPanel.Measure(view, TestPanelWidth, TestPanelHeight, alignment, sceneViewPanelResizeHandle) : (Rect?)null;

        /// <summary>
        /// The three buttons in the body of the test-mode overlay.
        /// </summary>
        private static void DrawTestModeButtons()
        {
            using (new GUIColorScope(GUIColorScope.ColoringType.BG, EditorPalette.Error))
            {
                bool canStopWithKey = Event.current.keyCode != toolExitKey &&
                    !PhysBoneEditor.HasActiveTool && !EditingShape && !EditorGUIUtility.editingTextField;
                if (Common.EditorGuiUtils.Button("Stop Testing") ||
                    (canStopWithKey && (ADOEditorUtility.CancelPressed() || ADOEditorUtility.SubmitPressed())))
                {
                    ToggleTestMode();
                }
            }

            using (new GUIColorScope(GUIColorScope.ColoringType.BG, EditorPalette.Secondary))
            {
                if (Common.EditorGuiUtils.Button("Restart"))
                {
                    RestartTestMode();
                }
            }

            bool pending = HasPendingPreviewEdits;
            using (new GUIColorScope(GUIColorScope.ColoringType.BG, pending, EditorPalette.Valid))
            using (new EditorGUI.DisabledScope(!pending))
            {
                if (Common.EditorGuiUtils.Button("Apply All Changes"))
                {
                    ApplyPendingChanges(null);
                    PromptForColliderRestart();
                }
            }
        }

        /// <summary>
        /// Offers to restart the session when a collider was edited during it, at most once per
        /// session.
        /// </summary>
        /// <remarks>
        /// The running simulation takes over a collider's shape, radius, height, position and rotation
        /// as they change. Its root, inside bounds, bones as spheres and global collision settings
        /// have no visible effect until test mode is restarted. The flag is set before the
        /// dialog is shown, so dismissing it -- including with Escape, which maps to "No" -- silences
        /// it for the rest of the session; "Don't ask again" additionally persists that answer.
        /// <para>
        /// This is decompiled <c>InsertConfiguration</c> (6949), which belongs to
        /// ADOverhaul.MultiObjectApply.cs's region and is deferred there. It is reproduced here under
        /// a distinct name because this file's overlay is one of its three call sites and it cannot
        /// be declared twice; see the file header. Nothing on any path is destructive.
        /// </para>
        /// </remarks>
        internal static void PromptForColliderRestart()
        {
            if (!isTesting || !colliderChangedDuringTest || hasShownColliderRestartPrompt)
            {
                return;
            }

            hasShownColliderRestartPrompt = true;

            switch (EditorUtility.DisplayDialogComplex(
                "Testing Restart Required",
                "Collider changes require a restart of the testing process. Do you want to restart testing?",
                "Yes",
                "No",
                "Don't ask again"))
            {
                case 0:
                    RestartTestMode();
                    break;

                case 2:
                    ADOSettings.instance.hasReadColliderTestingWarning.value = true;
                    break;
            }
        }

        #endregion

        #region Shape-handle capabilities

        /// <summary>
        /// Commits pending edits, works out which shape properties the selection supports, and clears
        /// the matching edit toggle for any it does not. A mixed selection gets the union.
        /// </summary>
        /// <remarks>
        /// The commit comes first because the shapes are read from the components themselves.
        /// Called from the inspectors as the shape type changes -- a sphere has a radius but no
        /// height and no meaningful orientation, a plane has neither radius nor height. Clearing the
        /// toggle alongside the capability is what stops a handle the user left switched on for a
        /// capsule from reappearing when they switch that collider to a sphere. Position is
        /// unconditional and so has no capability flag.
        /// </remarks>
        internal static void SetShapeCapabilities(SerializedObject serialized)
        {
            CommitEdits(serialized);

            shapeHasRadius = shapeHasHeight = shapeHasRotation = false;
            foreach (var target in serialized.targetObjects)
            {
                int shape = target is VRCPhysBoneCollider collider
                    ? (int)collider.shapeType : (int)((ContactBase)target).shapeType;
                // Contacts and PhysBone colliders use the same sphere and capsule ordinals.
                shapeHasRadius |= shape == Sphere || shape == Capsule;
                shapeHasHeight |= shape == Capsule;
                shapeHasRotation |= shape != Sphere;
                if (shapeHasHeight) break;
            }

            editingRadius &= shapeHasRadius;
            editingHeight &= shapeHasHeight;
            editingRotation &= shapeHasRotation;
        }

        #endregion

        #region Collision tag list

        /// <summary>
        /// Draws one row of a contact component's collision-tag list: a tag picker, the editable tag
        /// string, and a delete button.
        /// </summary>
        /// <remarks>
        /// This is a <c>ReorderableList</c> element callback, which is why it takes the list property
        /// and an index rather than the element -- and why it has to bounds-check them itself: the
        /// list can be drawn for one more frame after an element is removed, with an index that no
        /// longer exists.
        /// <para>
        /// The picker is a <see cref="EditorGUI.Popup(Rect, int, string[])"/> held permanently at
        /// index -1 so that it shows no current value and acts purely as a menu; picking an entry
        /// writes it into the string field and the popup falls back to -1 on the next frame. Its
        /// options come from <see cref="avatarCollisionTags"/>, where VRChat's built-in tags carry a
        /// "Default/" prefix to group them into a submenu -- the prefix is a display device only, so
        /// it is stripped before the tag is stored. The whole picker is disabled when no target
        /// avatar is set, since the tag list is gathered from that avatar.
        /// </para>
        /// </remarks>
        internal static void DrawCollisionTagElement(SerializedProperty collisionTags, Rect rowRect, int index)
        {
            if (index >= collisionTags.arraySize || index < 0)
            {
                return;
            }

            SerializedProperty element = collisionTags.GetArrayElementAtIndex(index);

            rowRect.y += 1f;
            rowRect.height = 18f;
            rowRect.width -= 44f;

            Rect pickerRect = rowRect;
            pickerRect.width = 21f;

            Rect fieldRect = rowRect;
            fieldRect.x += 22f;
            fieldRect.width -= 12f;

            Rect deleteRect = fieldRect;
            deleteRect.x += fieldRect.width;
            deleteRect.width = 28f;

            using (new EditorGUI.DisabledScope(!selectedAvatar))
            {
                int picked = EditorGUI.Popup(pickerRect, -1, avatarCollisionTags);
                if (picked != -1)
                {
                    element.stringValue = Regex.Replace(avatarCollisionTags[picked], "^Default/", string.Empty);
                }
            }

            EditorGUI.PropertyField(fieldRect, element, GUIContent.none);

            if (GUI.Button(deleteRect, ADOEditorUtility.contents.removeSelection, ADOEditorUtility.styles.footerButton))
            {
                collisionTags.DeleteArrayElementAtIndex(index);
            }
        }

        /// <summary>
        /// Draws the header row of the collision-tag list.
        /// </summary>
        /// <remarks>
        /// The style is rebuilt on every call, which for a <c>ReorderableList</c> header means once
        /// per repaint. That is what the shipped build does and it is reproduced rather than hoisted
        /// into the shared style table, so that the port stays a faithful mirror of the original;
        /// the cost is a small per-frame allocation, not a behavioural difference.
        /// </remarks>
        internal static void DrawCollisionTagsHeader(Rect headerRect)
        {
            GUIStyle style = new GUIStyle("boldlabel");
            GUI.Label(headerRect, "Collision Tags", style);
        }

        #endregion
    }
}
