// Reconstructed from: reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/ControllerEditor.cs
//   nested static class MotionEmbedMenu, lines 2207-2400, lifted to a top-level type
//   (same treatment PhysBoneEditor received in the ADOverhaul assembly).
//
//   static ValidateEmbed(MenuCommand)   -> ValidateEmbed,               line 2210
//   static EmbedMotion(MenuCommand)     -> EmbedMotion(MenuCommand),    line 2216
//   static CanEmbed(AnimatorState)      -> CanEmbed,                    line 2221
//   static EmbedMotion(AnimatorState)   -> EmbedMotion(AnimatorState),  line 2230
//   static ValidateExtract(MenuCommand) -> ValidateExtract,             line 2252
//   static CanExtract(AnimatorState)    -> CanExtract,                  line 2257
//   static ExtractMotion(MenuCommand)   -> ExtractMotion(MenuCommand),  line 2267
//   static ExtractMotion(AnimatorState) -> ExtractMotion(AnimatorState),line 2272
//   static ValidateRename(MenuCommand)  -> ValidateRename,              line 2304
//   static RenameMotion(MenuCommand)    -> RenameMotion(MenuCommand),   line 2315
//   static RenameMotion(Motion)         -> RenameMotion(Motion),        line 2324
//   static MarkScenesDirty()            -> MarkScenesDirty,             line 2359
//   static IsEmbedded(Object)           -> IsEmbedded,                  line 2374
//   static GenerateUniqueName(s, s)     -> GenerateUniqueName,          line 2388
// Line numbers are relative to the decompiled snapshot at the time of the port; the type and
// member names are the durable reference.
//
// The three Rename members were deferred on the first pass, when MotionRenamerWindow
// (ControllerEditor.cs line 3923) was not yet in the package; that window is now ported as
// MotionRenamerWindow.cs and they are restored above. The decompiler's `while (true)` at line 2340,
// inside RenameMotion(Motion), is control-flow flattening over a plain "first EditorWindow whose
// type is named InspectorWindow" search, and is written back as that search rather than as a loop.
//
// NOT PORTED — duplicate. SanitizeFileName (line 2364) is character-for-character the same method
// as EditorUtils.SanitizeFileName (decompiled EditorUtils.cs `CalculateList`, line 7115), which is
// already in the package as EditorUtils.Paths.cs. The two call sites here delegate to it instead.
//
// Keep shared and imported sources intact. Extract to a unique path and
// never detach a motion before Unity has accepted its destination.

using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DreadScripts.ControllerEditor
{
    /// <summary>
    /// Context-menu commands on an animator state that move its motion between being a sub-asset of
    /// the controller and being a standalone file, and that rename it in place.
    /// </summary>
    /// <remarks>
    /// Embedding keeps a controller self-contained — one file to share, no loose clips to lose —
    /// while extracting is what you want when a clip should be reusable or version-controlled on its
    /// own. Unity offers no built-in way to go either direction, hence this menu. Rename is here for
    /// the same reason: an embedded motion has no Project-window entry to rename from at all.
    /// </remarks>
    internal static class MotionEmbedMenu
    {
        [MenuItem("CONTEXT/AnimatorState/Motion/Embed", true)]
        private static bool ValidateEmbed(MenuCommand command)
        {
            return CanEmbed(command.context as AnimatorState);
        }

        [MenuItem("CONTEXT/AnimatorState/Motion/Embed")]
        private static void EmbedMotion(MenuCommand command)
        {
            EmbedMotion(command.context as AnimatorState);
        }

        private static bool CanEdit(AnimatorState state)
        {
            if (!state || !state.motion) return false;
            string path = AssetDatabase.GetAssetPath(state);
            return path.StartsWith("Assets/", System.StringComparison.Ordinal) &&
                AssetDatabase.IsOpenForEdit(state) && AssetDatabase.LoadMainAssetAtPath(path) is AnimatorController;
        }

        private static bool CanEmbed(AnimatorState state) => CanEdit(state) && !IsEmbedded(state.motion);

        // Other states and blend trees can reference the same motion. Changing
        // its GUID or local ID would invalidate those references on reload.
        private static bool HasOtherReferences(AnimatorState state, string controllerPath, string motionPath)
        {
            foreach (var item in AssetDatabase.LoadAllAssetsAtPath(controllerPath))
            {
                if (!item || item == state || item == state.motion) continue;
                using var data = new SerializedObject(item);
                var field = data.GetIterator();
                while (field.Next(true))
                    if (field.propertyType == SerializedPropertyType.ObjectReference && field.objectReferenceValue == state.motion)
                        return true;
            }
            var paths = AssetDatabase.GetAllAssetPaths();
            try
            {
                for (int i = 0; i < paths.Length; i++)
                {
                    var path = paths[i];
                    if (!Application.isBatchMode && i % 128 == 0 && EditorUtility.DisplayCancelableProgressBar(
                        "Checking motion references", path, (float)i / paths.Length))
                        throw new System.OperationCanceledException();
                    if (path == controllerPath || path == motionPath || AssetDatabase.IsValidFolder(path)) continue;
                    if (!path.StartsWith("Assets/") && !path.StartsWith("Packages/")) continue;
                    if (!AssetDatabase.GetDependencies(path, false).Contains(motionPath)) continue;
                    if (controllerPath != motionPath || ControllerAudit.MayContainReference(path, state.motion)) return true;
                }
                return false;
            }
            finally { if (!Application.isBatchMode) EditorUtility.ClearProgressBar(); }
        }

        internal static void EmbedMotion(AnimatorState state)
        {
            if (!CanEmbed(state)) return;
            var source = state.motion;
            var owner = AssetDatabase.GetAssetPath(state);
            var path = AssetDatabase.GetAssetPath(source);
            var extension = Path.GetExtension(path);
            bool standalone = path.StartsWith("Assets/") && (extension == ".anim" || extension == ".asset") &&
                AssetDatabase.IsMainAsset(source) &&
                AssetDatabase.IsOpenForEdit(source) && AssetDatabase.LoadAllAssetsAtPath(path).Length == 1;
            bool move;
            try { move = standalone && !HasOtherReferences(state, owner, path); }
            catch (System.OperationCanceledException) { return; }
            var embedded = string.IsNullOrEmpty(path) ? source : Object.Instantiate(source);
            embedded.name = source.name;
            AssetDatabase.AddObjectToAsset(embedded, owner);
            if (AssetDatabase.GetAssetPath(embedded) != owner)
            {
                if (embedded != source && !AssetDatabase.Contains(embedded)) Object.DestroyImmediate(embedded);
                return;
            }
            embedded.hideFlags |= HideFlags.HideInHierarchy;
            state.motion = embedded;
            EditorUtility.SetDirty(embedded);
            EditorUtility.SetDirty(state);

            // Persist shared copies too so Extract sees the new sub-asset immediately.
            // Keep the original until the new owner is saved and no longer
            // depends on it. A rejected save must never cost the source file.
            AssetDatabase.SaveAssetIfDirty(state);
            if (!move || EditorUtility.IsDirty(state) || EditorUtility.IsDirty(embedded) ||
                AssetDatabase.GetDependencies(owner, false).Contains(path)) return;
            if (!Application.isBatchMode && EditorUtility.DisplayDialog("Embed Motion",
                $"The motion is embedded. Delete the original file at {path}? Unsaved references cannot be checked.",
                "Delete original", "Keep original") && AssetDatabase.LoadMainAssetAtPath(path) == source)
                AssetDatabase.DeleteAsset(path);
        }

        [MenuItem("CONTEXT/AnimatorState/Motion/Extract", true)]
        private static bool ValidateExtract(MenuCommand command)
        {
            return CanExtract(command.context as AnimatorState);
        }

        private static bool CanExtract(AnimatorState state) => CanEdit(state) && IsEmbedded(state.motion);

        [MenuItem("CONTEXT/AnimatorState/Motion/Extract")]
        private static void ExtractMotion(MenuCommand command) => ExtractMotion(command.context as AnimatorState);

        internal static void ExtractMotion(AnimatorState state)
        {
            if (!CanExtract(state)) return;
            var motion = state.motion;
            var owner = AssetDatabase.GetAssetPath(state);
            var source = AssetDatabase.GetAssetPath(motion);
            var folder = Path.GetDirectoryName(owner).Replace('\\', '/');
            var extension = motion is AnimationClip ? ".anim" : ".asset";
            var name = EditorUtils.SanitizeFileName(motion.name);
            var path = AssetDatabase.GenerateUniqueAssetPath($"{folder}/{name}{extension}");
            if (string.IsNullOrEmpty(path) || File.Exists(path)) return;

            bool shared;
            try { shared = source != owner || HasOtherReferences(state, owner, source); }
            catch (System.OperationCanceledException) { return; }
            // NativeFormatImporter cannot remap a controller clip with ExtractAsset.
            // Write and verify the standalone copy before changing the state.
            var copy = Object.Instantiate(motion);
            copy.name = motion.name;
            copy.hideFlags &= ~HideFlags.HideInHierarchy;
            AssetDatabase.CreateAsset(copy, path);
            if (AssetDatabase.LoadMainAssetAtPath(path) != copy)
            {
                if (!AssetDatabase.Contains(copy)) Object.DestroyImmediate(copy);
                return;
            }
            state.motion = copy;
            EditorUtility.SetDirty(state);
            AssetDatabase.SaveAssetIfDirty(state);
            if (shared || EditorUtility.IsDirty(state) || state.motion != copy ||
                !AssetDatabase.GetDependencies(owner, false).Contains(path)) return;

            // Only the selected state's private child can be removed. Imported and
            // shared motions retain their file IDs for other consumers.
            AssetDatabase.RemoveObjectFromAsset(motion);
            EditorUtility.SetDirty(state);
            AssetDatabase.SaveAssetIfDirty(state);
        }

        [MenuItem("CONTEXT/AnimatorState/Motion/Rename", true)]
        private static bool ValidateRename(MenuCommand command)
        {
            AnimatorState state = command.context as AnimatorState;

            if (state != null)
            {
                return state.motion != null;
            }

            return false;
        }

        [MenuItem("CONTEXT/AnimatorState/Motion/Rename")]
        private static void RenameMotion(MenuCommand command)
        {
            AnimatorState state = command.context as AnimatorState;

            if (!(state == null) && !(state.motion == null))
            {
                RenameMotion(state.motion);
            }
        }

        /// <summary>
        /// Opens the rename prompt for <paramref name="motion"/>, adding it to the batch if the
        /// prompt is already open.
        /// </summary>
        /// <remarks>
        /// <c>GetWindow</c> returns the existing window when one is already
        /// open, which is what makes a multi-selection rename accumulate: Unity invokes a context
        /// menu command once per selected object, so the first call creates the window and each
        /// later call appends to its list. Everything after the <c>Count != 1</c> guard is therefore
        /// first-motion-only setup — seeding the text field and placing the window — and must not be
        /// redone for the rest of the batch, or the field would be reset to the last motion's name.
        /// <para>
        /// The window is parked just below the inspector because that is where the motion field the
        /// user just right-clicked is: the inspector is found by type name rather than by type
        /// because <c>UnityEditor.InspectorWindow</c> is internal. If no inspector is open the method
        /// returns before sizing the window, leaving it at whatever size and position
        /// <c>GetWindow</c> chose — shipped behaviour, and harmless since the window is still usable.
        /// </para>
        /// </remarks>
        private static void RenameMotion(Motion motion)
        {
            if (motion == null)
            {
                return;
            }

            // Utility window: floating, always on top, and not dockable — it is a transient prompt.
            MotionRenamerWindow window = EditorWindow.GetWindow<MotionRenamerWindow>(true, "Motion Rename");
            window.motions.Add(motion);

            if (window.motions.Count != 1)
            {
                return;
            }

            window.newName = motion.name;

            EditorWindow inspector = Resources.FindObjectsOfTypeAll<EditorWindow>()
                .FirstOrDefault(w => w != null && w.GetType().Name == "InspectorWindow");

            if (inspector == null)
            {
                return;
            }

            Vector2 position = inspector.position.position + new Vector2(0f, 50f);
            Vector2 size = window.maxSize = window.minSize = new Vector2(300f, 50f);
            window.position = new Rect(position, size);
        }

        /// <summary>
        /// Marks every open scene dirty.
        /// </summary>
        /// <remarks>
        /// Called after a motion moves files. Nothing in a scene actually changed, but a scene may
        /// hold an Animator pointing at the affected controller, and dirtying the scenes is the
        /// blunt way to make sure the editor does not keep serving stale references from an
        /// unsaved-but-clean scene.
        /// </remarks>
        internal static void MarkScenesDirty()
        {
            EditorSceneManager.MarkAllScenesDirty();
        }

        /// <summary>
        /// True when <paramref name="asset"/> is stored inside another asset's file rather than
        /// being that file's main asset.
        /// </summary>
        /// <remarks>
        /// A file with a single asset in it cannot contain a sub-asset, so the count check short-
        /// circuits the more expensive main-asset load. An object that is not saved at all — a
        /// scene object or a freshly constructed one — is not embedded.
        /// </remarks>
        internal static bool IsEmbedded(Object asset)
        {
            string assetPath = AssetDatabase.GetAssetPath(asset);

            if (string.IsNullOrEmpty(assetPath))
            {
                return false;
            }

            if (AssetDatabase.LoadAllAssetsAtPath(assetPath).Length > 1)
            {
                return AssetDatabase.LoadMainAssetAtPath(assetPath) != asset;
            }

            return false;
        }

        /// <summary>
        /// Returns a file name, without extension, that does not collide with anything already in
        /// the folder of <paramref name="templatePath"/>.
        /// </summary>
        /// <param name="templatePath">
        /// An asset path supplying the target folder and the extension to test against; its file
        /// name is ignored.
        /// </param>
        /// <param name="desiredName">The name to start from; sanitised before use.</param>
        /// <remarks>
        /// The extension is taken from the template only so that
        /// <see cref="AssetDatabase.GenerateUniqueAssetPath"/> tests the right file name, and is
        /// then stripped again — callers want a name to assign to an object, not a path.
        /// <para>
        /// SIDE EFFECT: creates the target folder if it is missing, and imports it so it appears in
        /// the Project window immediately. GenerateUniqueAssetPath cannot report a collision-free
        /// name for a folder the AssetDatabase has never seen.
        /// </para>
        /// </remarks>
        internal static string GenerateUniqueName(string templatePath, string desiredName)
        {
            desiredName = EditorUtils.SanitizeFileName(desiredName);

            string directory = Path.GetDirectoryName(templatePath);
            string extension = Path.GetExtension(templatePath);

            if (!Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
                AssetDatabase.ImportAsset(directory);
            }

            return Path.GetFileNameWithoutExtension(AssetDatabase.GenerateUniqueAssetPath(directory + "/" + desiredName + extension));
        }
    }
}
