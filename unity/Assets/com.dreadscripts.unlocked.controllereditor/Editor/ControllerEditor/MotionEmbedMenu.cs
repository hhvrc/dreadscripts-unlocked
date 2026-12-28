// Reconstructed from: reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/ControllerEditor.cs
//
//   static ValidateEmbed(MenuCommand)   -> ValidateEmbed,               line 2220
//   static EmbedMotion(MenuCommand)     -> EmbedMotion(MenuCommand),    line 2226
//   static CanEmbed(AnimatorState)      -> CanEmbed,                    line 2231
//   static EmbedMotion(AnimatorState)   -> EmbedMotion(AnimatorState),  line 2240
//   static ValidateExtract(MenuCommand) -> ValidateExtract,             line 2262
//   static CanExtract(AnimatorState)    -> CanExtract,                  line 2267
//   static ExtractMotion(MenuCommand)   -> ExtractMotion(MenuCommand),  line 2277
//   static ExtractMotion(AnimatorState) -> ExtractMotion(AnimatorState),line 2282
//   static RemoveFromAsset(Motion)      -> NOT PORTED, line 2297 -- its two callers were rewritten; see DELIBERATE DEVIATION
//   static ValidateRename(MenuCommand)  -> ValidateRename,              line 2312
//   static RenameMotion(MenuCommand)    -> RenameMotion(MenuCommand),   line 2323
//   static RenameMotion(Motion)         -> RenameMotion(Motion),        line 2332
//   static MarkScenesDirty()            -> NOT PORTED, line 2358 -- one-line wrapper; see PARTIAL PORT
//   static SanitizeFileName(string)     -> NOT PORTED, line 2363 -- duplicate of EditorUtils.SanitizeFileName; see NOT PORTED
//   static IsEmbedded(Object)           -> IsEmbedded,                  line 2373
//   static GenerateUniqueName(s, s)     -> GenerateUniqueName,          line 2387
//
// Line numbers are relative to the decompiled snapshot at the time of the port;
// the member names are the durable reference.
//
// NOTES
// The source is the nested static class MotionEmbedMenu, decompiled lines 2217-2399, lifted to a
// top-level type (same treatment PhysBoneEditor received in the ADOverhaul assembly).
//
// The three Rename members were deferred on the first pass, when MotionRenamerWindow (decompiled
// line 3913) was not yet in the package; that window is now ported as
// MotionRenamerWindow.cs and they are restored above. RenameMotion(Motion) writes the shipped
// foreach-with-break over Resources.FindObjectsOfTypeAll (2345-2355) as FirstOrDefault.
// RenameMotion(MenuCommand) drops the shipped `motion == null` test (2326) because the overload it
// forwards to opens with the same test (2334).
//
// CanEdit and HasOtherReferences are new and have no decompiled counterpart.
//
// NOT PORTED
// SanitizeFileName (2363-2371) is the same body as EditorUtils.SanitizeFileName (decompiled
// EditorUtils.cs line 6911), compared line for line. The two call sites here delegate to the
// package's EditorUtils.SanitizeFileName. That method is itself rewritten as a Split/Join over the
// invalid characters, which is outside this file.
//
// DELIBERATE DEVIATION
// Embed and Extract are replacement implementations, not transcriptions.
//    The reasons are in tests/COVERAGE.md under "RC36 motion ownership and release validation".
// 1. CanEmbed and CanExtract add CanEdit: the state must sit in an AnimatorController asset under
//    Assets/ that is open for edit. The shipped tests are only non-null state, non-null motion and
//    IsEmbedded (2233-2235, 2269-2271).
// 2. Shipped EmbedMotion (2240-2259) moves the motion object itself: RemoveFromAsset, then
//    AddObjectToAsset. RemoveFromAsset (2297-2309) deletes the source file when the motion was its
//    only asset. Here a saved motion is cloned, the state is repointed at the clone, and the source
//    file is deleted only when it was a standalone .anim or .asset with no other reference, the
//    owner saved cleanly and the user confirms. The shipped DisplayDialog at 2247 is unreachable,
//    because CanEmbed has already returned false for an embedded motion, and is not reproduced.
// 3. Shipped ExtractMotion (2282-2295) removes the motion from the controller and CreateAssets the
//    same object at "<folder>/<sanitized name>.anim", overwriting any file already there and using
//    .anim for blend trees as well. Here a clone is written to a GenerateUniqueAssetPath result,
//    with .asset for non-clips, and the embedded original is removed only when it was the selected
//    state's private child.
// 4. Neither rewrite calls EditorSceneManager.MarkAllScenesDirty or AssetDatabase.Refresh, which
//    the shipped bodies do at 2256 and 2292-2293. They save the owner with SaveAssetIfDirty. The
//    edits are to the controller and motion assets, so no scene has to be saved to keep them.
// 5. EmbedMotion(AnimatorState) and ExtractMotion(AnimatorState) are internal, not private. The
//    callers are tests/ControllerDefaultsSmoke.cs and tests/AvatarProjectProbe.cs.
//
// PARTIAL PORT
// MarkScenesDirty only calls EditorSceneManager.MarkAllScenesDirty. Its one shipped caller is
// MotionRenamerWindow at decompiled line 3976. The package never calls MarkAllScenesDirty.
// tests/CLEANUP.md says the scene dirtying accessor was replaced with direct calls, but no such call
// exists. The visible effect is that open scenes are not marked as changed after a rename, embed or
// extract.
//
// Audit status: PARTIAL -- all members of decompiled 2217-2399 were compared on 2026-12-28.
// Equivalent apart from NOTES: ValidateEmbed, EmbedMotion(MenuCommand), ValidateExtract,
// ExtractMotion(MenuCommand), ValidateRename, both RenameMotion overloads, IsEmbedded and
// GenerateUniqueName. The Embed and Extract rewrite has a recorded reason, and tests/COVERAGE.md
// records a Unity run of it on 0.3.2-rc.12. Open: whether dropping MarkAllScenesDirty is intended,
// since the only record of it contradicts the code. Not run in Unity for this audit.

using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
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
            if (ControllerAudit.FileReferences(controllerPath, state.motion, except: state)) return true;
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
            var embedded = string.IsNullOrEmpty(path) ? source : EditorUtils.CloneSerialized(source);
            embedded.name = source.name;
            AssetDatabase.AddObjectToAsset(embedded, owner);
            if (AssetDatabase.GetAssetPath(embedded) != owner)
            {
                if (embedded != source && !AssetDatabase.Contains(embedded)) Object.DestroyImmediate(embedded);
                return;
            }
            if (embedded != source) embedded.hideFlags = HideFlags.HideInHierarchy;
            else embedded.hideFlags |= HideFlags.HideInHierarchy;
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
            var copy = EditorUtils.CloneSerialized(motion);
            copy.name = motion.name;
            copy.hideFlags = HideFlags.None;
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

            if (state != null)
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
