// Reconstructed from: reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/ControllerEditor.cs
//
//   GetAnimationWindow -> ActiveAnimationWindow, line 12623
//   GetAnimationWindowState -> WindowState, line 12638
//   GetCurrentAnimationRoot -> dissolved into AnimationBindingRoot, line 12667
//   GetAnimationRootGameObject -> AnimationBindingRoot, line 12672
//   GetPreviewRoot -> dissolved into SetAnimationControllerFor, line 12686
//   SetPreviewRoot -> dissolved into SetAnimationControllerFor, line 12700
//   GetPreviewAnimator -> dissolved into SetAnimationControllerFor, line 12706
//   SetOverrideAnimationController -> SetAnimationControllerFor, line 12716
//   PrimeAnimationWindowReflection -> dissolved into InstallAnimationOverrides, line 12739
//   ApplyAnimationWindowFieldsPatch -> EnableAnimationFields, line 12756
//   PatchAnimationWindow -> InstallAnimationOverrides, line 12764
//   PlayControlsOnGUIPrefix -> DrawAnimationOverrides, line 12780
//   InterruptIfOverridingControllerPrefix -> AllowAnimationPlayback, line 13109
//   ShouldUpdateAnimationSelectionPrefix -> AllowAnimationSelection, line 13114
//   GetEditorCurveValueTypePost -> EndAnimationBinding, line 13119
//   CurvesPopupFetchDataPost -> EndAnimationBinding, line 13124
//   GetEditorCurveValueTypePrefix -> BeginAnimationBinding, line 13129
//   CurvesPopupFetchDataPrefix -> BeginPopupBinding, line 13134
//   ShouldUpdateGameObjectSelectionPrefix -> AllowAnimationSelection, line 13139
//   AnimationWindowSelectionItemGetRootGameObjectPrefix -> UseAnimationRoot, line 13149
//
// Line numbers are relative to the decompiled snapshot at the time of the port;
// the member names are the durable reference.
//
// DELIBERATE DEVIATION
// The shipped override is global: one controller, one root, applied to the first AnimationWindow
// that Resources.FindObjectsOfTypeAll returns (14462). The port binds the override to one owning
// window and every hook tests that owner. tests/COVERAGE.md (RC21) records why: the global getters
// also disabled Preview and Record in a second Animation window. OwnsSelection, SequencerLinked,
// WatchAnimationOwner, CheckAnimationOwner, OnAnimationPlayModeChanged,
// ReleaseForSequencer and ClearAnimationOverrides have no export counterpart.
// InstallAnimationOverrides patches the same targets as 14504-14512 and adds
// AnimationWindow.EditSequencerClip. Each patch is installed through TryInstallPatch so one missing
// target does not stop the rest. It also subscribes reload and play mode cleanup.
// The three hooks at 14513-14515 (DoNodeGUI, GenerateMenu, DoAddCurveButton) are installed and claimed
// in HarmonyPatchManager.Graph.cs.
// PrimeAnimationWindowReflection caches its lookups in fields. The port resolves each member where it
// is used, here and in HarmonyPatchManager.Graph.cs.
// ActiveAnimationWindow prefers the focused Animation window. The fallback is the shipped lookup.
// An active controller override also needs a live preview object here. The shipped tests read only
// overrideAnimationController.
// AllowAnimationSelection serves both selection hooks. For ShouldUpdateSelection the shipped prefix
// ignores forceGameObjectSelectionUpdate (14844). Here that flag forces true on both.
// EndAnimationBinding is a finalizer that restores the previous flag. The shipped postfixes set the
// flag to false (14849, 14854).
// BeginAnimationBinding and BeginPopupBinding only enable the alternate root for the owning
// window's selection or popup state. The shipped prefixes enable it whenever a root is set.
// SetAnimationControllerFor: clearing also calls OnSelectionChange on the window and stops the
// owner watch. A failed apply clears the override and rethrows. The shipped setter has no error
// path and assigns overrideAnimationController last in both branches (14473).
// DrawAnimationOverrides: the picker passes both the selection changed and the closed callback.
// The shipped call passes the selection changed callback only (14539, 14568), the last delegate of
// ShowObjectPicker (EditorUtils 6483). The closed callback restores the first selection on Escape. A
// click on a label is consumed here and not in the shipped ClickArea (EditorUtils 5581). A drag
// without a usable object is left alone here and consumed in the shipped handler. Drag and drop
// is handled inline in place of EditorUtils.HandleMultiDragAndDrop (14544, 14573).
// It returns early for a sequencer linked window and for a window that does not own the active override.
// AnimationBindingRoot takes the fallback root from its caller. The shipped method reads
// activeRootGameObject from the window state itself (14416).
//
// NOTES
// Matching the export: the preview object name and its four hide flags (14428-14431), the
// EditGameObjectInternal call with the preview root and null (14462-14466), the Layout event test
// in EnableAnimationFields (14496), both labels, the noteLeft style, MinWidth 1 and the overlay
// label widths of 80 and 50 plus 6.5 per character (14529-14564).
// The owning window is stored in the animationWindow field in ControllerEditor.State.cs.
// Every patched method, and every private field, property and method named here, exists exactly once
// in the UnityEditor.CoreModule.dll reference assembly used for the export, so lookup by name is not
// ambiguous.
// TryInstallPatch replaces both PatchByName overloads (2617, 2630). The shipped First throws out of
// PatchAnimationWindow on a missing method. Here the failure is recorded and the next hook installs.
// DeferPatch and ApplyDeferredPatch match RegisterDeferredPatch (2687) and its counterpart apart from error
// reporting, as HarmonyPatchManager.DeferredPatches.cs describes.
// EditorUtils.OverlayLabel has the shipped width test, 2.5 offset and styles (EditorUtils 5699).
// The two AnimationBindingRoot calls in HarmonyPatchManager.Graph.cs (RowCurves and AnimationDrop)
// give the shipped result for each case: override root, null with only a controller, or the
// window's own root.
// HasAnimationControllerOverride, HasAnimationOverride, SetAnimationRoot and SetAnimationController
// are port conveniences. Callers outside this file are HarmonyPatchManager.Graph.cs and
// ControllerEditorWindow.Cosmetics.cs.
//
// Audit status: VERIFIED -- export 14361-14586 and 14837-14885, the two override fields' callers and
// the helpers under NOTES were read in full on 2026-12-27, and every mapped member was compared with
// its counterpart. Every difference found is listed above. This was a source comparison without a
// Unity run. AnimationOverrideProbe.cs and tests/Editor/AnimationOwnershipProbe.cs exercise drops, the
// selection lock, playback guards, window ownership and cleanup, and tests/COVERAGE.md records passing
// runs for earlier builds. Sequencer packages other than Timeline remain untested there.

using System;
using System.Linq;
using HarmonyLib;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DreadScripts.ControllerEditor
{
    internal partial class ControllerEditor
    {
        internal static bool HasAnimationControllerOverride => overrideAnimationController && previewRoot;

        private static object WindowState(EditorWindow window) =>
            window ? AccessTools.Property(typeof(AnimationWindow), "state").GetValue(window) : null;

        private static bool OwnsSelection(object selection)
        {
            var state = WindowState(animationWindow);
            return state != null && selection != null &&
                ReferenceEquals(selection, AccessTools.Property(state.GetType(), "selection").GetValue(state));
        }

        internal static bool HasAnimationOverride => animationWindow && (overrideAnimationRoot || HasAnimationControllerOverride);

        internal static bool SequencerLinked(AnimationWindow window)
        {
            var state = WindowState(window);
            return state != null && (bool)AccessTools.Field(state.GetType(), "linkedWithSequencer").GetValue(state);
        }

        internal static GameObject AnimationBindingRoot(GameObject fallback, object selection = null)
        {
            if (selection != null && !OwnsSelection(selection)) return fallback;
            return overrideAnimationRoot ? overrideAnimationRoot : HasAnimationControllerOverride ? null : fallback;
        }

        internal static void InstallAnimationOverrides(Harmony harmony)
        {
            var assembly = typeof(AnimationWindow).Assembly;
            void Patch(string type, string method, string prefix, string finalizer = null)
            {
                HarmonyPatchManager.TryInstallPatch($"{type}.{method}", () =>
                {
                    var original = AccessTools.DeclaredMethod(assembly.GetType(type, true), method)
                        ?? throw new MissingMethodException(type, method);
                    harmony.Patch(original, prefix: new HarmonyMethod(typeof(ControllerEditor), prefix),
                        finalizer: finalizer == null ? null : new HarmonyMethod(typeof(ControllerEditor), finalizer));
                });
            }
            // TabSelectionOnGUI touches AnimationWindowStyles. Patching at domain load
            // can run its static initialiser before Unity has constructed EditorStyles.
            HarmonyPatchManager.TryInstallPatch("AnimationWindowFieldsPatch", () =>
                HarmonyPatchManager.DeferPatch("AnimationWindowFieldsPatch",
                    AccessTools.DeclaredMethod(typeof(AnimationWindow), "OnGUI"),
                    AccessTools.Method(typeof(ControllerEditor), nameof(EnableAnimationFields)),
                    AccessTools.DeclaredMethod(assembly.GetType("UnityEditor.AnimEditor", true), "TabSelectionOnGUI"),
                    AccessTools.Method(typeof(ControllerEditor), nameof(DrawAnimationOverrides))));
            Patch("UnityEditor.AnimationWindow", "EditSequencerClip", nameof(ReleaseForSequencer));
            Patch("UnityEditor.AnimationWindow", "ShouldUpdateGameObjectSelection", nameof(AllowAnimationSelection));
            Patch("UnityEditor.AnimationWindow", "ShouldUpdateSelection", nameof(AllowAnimationSelection));
            foreach (string property in new[] { "get_canPlay", "get_canPreview", "get_canRecord" })
                Patch("UnityEditorInternal.AnimationWindowControl", property, nameof(AllowAnimationPlayback));
            Patch("UnityEditorInternal.AnimationWindowSelectionItem", "get_rootGameObject", nameof(UseAnimationRoot));
            Patch("UnityEditorInternal.AnimationWindowSelectionItem", "GetEditorCurveValueType",
                nameof(BeginAnimationBinding), nameof(EndAnimationBinding));
            Patch("UnityEditorInternal.AddCurvesPopupHierarchyDataSource", "FetchData",
                nameof(BeginPopupBinding), nameof(EndAnimationBinding));
            AssemblyReloadEvents.beforeAssemblyReload -= ClearAnimationOverrides;
            AssemblyReloadEvents.beforeAssemblyReload += ClearAnimationOverrides;
            EditorApplication.playModeStateChanged -= OnAnimationPlayModeChanged;
            EditorApplication.playModeStateChanged += OnAnimationPlayModeChanged;
        }

        private static void OnAnimationPlayModeChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.ExitingEditMode || state == PlayModeStateChange.ExitingPlayMode)
                ClearAnimationOverrides();
        }

        private static void EnableAnimationFields()
        {
            if (Event.current.type != EventType.Layout)
                HarmonyPatchManager.ApplyDeferredPatch("AnimationWindowFieldsPatch");
        }

        private static bool AllowAnimationSelection(AnimationWindow __instance, ref bool __result)
        {
            if (__instance != animationWindow || (!forceGameObjectSelectionUpdate && !HasAnimationControllerOverride)) return true;
            __result = forceGameObjectSelectionUpdate;
            return false;
        }

        private static void ReleaseForSequencer(AnimationWindow __instance)
        {
            if (__instance == animationWindow) ClearAnimationOverrides();
        }

        private static bool AllowAnimationPlayback(object ___state) =>
            !HasAnimationControllerOverride || !ReferenceEquals(___state, WindowState(animationWindow));

        // Only property discovery should see the alternate root. Preserve outer scopes on nested calls.
        private static void BeginAnimationBinding(object __instance, out bool __state)
        {
            __state = overrideAnimationRootActive;
            overrideAnimationRootActive = overrideAnimationRoot && OwnsSelection(__instance);
        }

        private static void BeginPopupBinding(out bool __state)
        {
            __state = overrideAnimationRootActive;
            overrideAnimationRootActive = overrideAnimationRoot && animationWindow &&
                ReferenceEquals(WindowState(animationWindow), AccessTools.Field(
                    typeof(AnimationWindow).Assembly.GetType("UnityEditorInternal.AddCurvesPopup"), "s_State").GetValue(null));
        }

        private static void EndAnimationBinding(bool __state) => overrideAnimationRootActive = __state;

        private static bool UseAnimationRoot(ref GameObject __result)
        {
            if (!overrideAnimationRootActive || !overrideAnimationRoot) return true;
            __result = overrideAnimationRoot;
            return false;
        }

        private static AnimationWindow ActiveAnimationWindow() =>
            EditorWindow.focusedWindow is AnimationWindow focused ? focused :
                Resources.FindObjectsOfTypeAll<AnimationWindow>().FirstOrDefault();

        internal static void SetAnimationRoot(GameObject value) =>
            SetAnimationRootFor(ActiveAnimationWindow(), value);

        private static void SetAnimationRootFor(AnimationWindow owner, GameObject value)
        {
            if (!owner || SequencerLinked(owner) || (animationWindow && owner != animationWindow)) return;
            overrideAnimationRoot = value;
            animationWindow = owner;
            WatchAnimationOwner();
            owner.Repaint();
        }

        internal static void ClearAnimationOverrides()
        {
            overrideAnimationRoot = null;
            overrideAnimationRootActive = false;
            SetAnimationController(null);
        }

        private static void WatchAnimationOwner()
        {
            EditorApplication.update -= CheckAnimationOwner;
            if (overrideAnimationRoot || HasAnimationControllerOverride)
                EditorApplication.update += CheckAnimationOwner;
            else animationWindow = null;
        }

        private static void CheckAnimationOwner()
        {
            if (!animationWindow || (!HasAnimationControllerOverride && (previewRoot || !overrideAnimationRoot)))
                ClearAnimationOverrides();
        }

        internal static void SetAnimationController(AnimatorController controller) =>
            SetAnimationControllerFor(controller ? ActiveAnimationWindow() : animationWindow as AnimationWindow, controller);

        private static void SetAnimationControllerFor(AnimationWindow owner, AnimatorController controller)
        {
            if (!controller)
            {
                EditorApplication.update -= CheckAnimationOwner;
                var previous = animationWindow;
                overrideAnimationController = null;
                if (previewRoot) Object.DestroyImmediate(previewRoot);
                previewRoot = null;
                previewAnimator = null;
                WatchAnimationOwner();
                if (previous)
                {
                    AccessTools.Method(typeof(AnimationWindow), "OnSelectionChange").Invoke(previous, null);
                    previous.Repaint();
                }
                return;
            }
            if (controller == overrideAnimationController && HasAnimationControllerOverride) return;
            if (!owner || SequencerLinked(owner) || (animationWindow && owner != animationWindow)) return;
            try
            {
                animationWindow = owner;
                if (!previewRoot)
                {
                    // AnimationWindow refuses objects with NotEditable, including HideAndDontSave.
                    previewRoot = new GameObject("OverrideGameObject")
                    {
                        hideFlags = HideFlags.HideInHierarchy | HideFlags.HideInInspector |
                                    HideFlags.DontSaveInEditor | HideFlags.DontSaveInBuild
                    };
                }
                if (!previewAnimator) previewAnimator = previewRoot.AddComponent<Animator>();
                previewAnimator.runtimeAnimatorController = controller;
                forceGameObjectSelectionUpdate = true;
                AccessTools.Method(typeof(AnimationWindow), "EditGameObjectInternal")
                    .Invoke(owner, new object[] { previewRoot, null });
                overrideAnimationController = controller;
                WatchAnimationOwner();
                owner.Repaint();
            }
            catch
            {
                SetAnimationController(null);
                throw;
            }
            finally { forceGameObjectSelectionUpdate = false; }
        }

        private static void DrawAnimationOverrides(EditorWindow ___m_OwnerWindow)
        {
            var settings = EditorSettings.Instance;
            if (!settings.aw_active || !settings.aw_enableOverride || !(___m_OwnerWindow is AnimationWindow owner) ||
                SequencerLinked(owner) || (HasAnimationOverride && owner != animationWindow)) return;
            bool enabled = GUI.enabled;
            GUI.enabled = true;
            try
            {
                void Field<T>(string label, string caption, float reserve, T current, Action<T> apply) where T : Object
                {
                    if (current)
                    {
                        var value = (T)EditorGUILayout.ObjectField(current, typeof(T), true);
                        if (value) EditorUtils.OverlayLabel(caption, true, reserve + value.name.Length * 6.5f, 20, false);
                        if (current != value) apply(value);
                        return;
                    }
                    GUILayout.Label(label, EditorUtils.styles.noteLeft, GUILayout.MinWidth(1), GUILayout.ExpandWidth(false));
                    var rect = GUILayoutUtility.GetLastRect();
                    EditorGUIUtility.AddCursorRect(rect, MouseCursor.Link);
                    var e = Event.current;
                    if (!rect.Contains(e.mousePosition)) return;
                    if (e.type == EventType.MouseDown && e.button == 0)
                    {
                        // Selection changes preview immediately. The final callback also
                        // handles Escape restoring the picker's initial selection.
                        void Preview(Object obj)
                        {
                            if (!owner || (animationWindow && animationWindow != owner) ||
                                !settings.aw_active || !settings.aw_enableOverride || SequencerLinked(owner)) return;
                            apply(obj as T);
                        }
                        Common.ObjectPicker.Show(null, typeof(T),
                            onSelectorClosed: Preview, onSelectionChanged: Preview);
                        e.Use();
                    }
                    else if (e.type == EventType.DragUpdated || e.type == EventType.DragPerform)
                    {
                        var value = DragAndDrop.objectReferences.OfType<T>().FirstOrDefault();
                        if (!value) return;
                        DragAndDrop.visualMode = DragAndDropVisualMode.Copy;
                        if (e.type == EventType.DragPerform) { DragAndDrop.AcceptDrag(); apply(value); }
                        e.Use();
                    }
                }
                Field("[Override Controller]", "Controller", 80, overrideAnimationController, value => SetAnimationControllerFor(owner, value));
                Field("[Override Root]", "Root", 50, overrideAnimationRoot, value => SetAnimationRootFor(owner, value));
            }
            finally { GUI.enabled = enabled; }
        }
    }
}
