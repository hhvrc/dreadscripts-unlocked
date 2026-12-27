// Reconstructed from: reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/ControllerEditor.cs
// Audit status: UNAUDITED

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
