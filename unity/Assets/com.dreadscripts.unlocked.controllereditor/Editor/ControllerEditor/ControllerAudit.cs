// Reconstructed from: reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/ControllerEditor.cs
//
//   RemoveUnusedSubAssets -> Cleanup, line 10422
//   SetAllWriteDefaults -> SetWriteDefaults, line 9035
//   SetWriteDefaults -> ApplyWriteDefaults, line 9045
//
// Line numbers are relative to the decompiled snapshot at the time of the port;
// the member names are the durable reference.
//
// NOTES
// Controller dependency and sub-asset checks. The mapped members are redesigns, not transcriptions.
// The rest of the file is local and was added in dbfdbf6.
// The "Controller Audit" window (Open, OpenFor, OnEnable, OnDisable, Refresh, Collect, OnGUI) has
// no export counterpart. The static helpers do: ControllerEditor.ControllerSection.cs calls them
// from the port of the export's controller panel. That file claims DrawControllerTools (10789) and
// DrawSubAssetRow (10893).
// 1. DrawAssetActions covers the two icon buttons of DrawSubAssetRow (export line 10893). Visibility:
//    both record undo, flip HideInHierarchy and force-reimport the file; this also marks the
//    asset dirty. Removal: the export asks
//    "Delete <name>? Use cautiously! May result in unintended behavior!" and then calls
//    RemoveObjectFromAsset and DestroyObjectImmediate; this refuses an asset the controller still
//    references, scans saved project assets for references, asks with a different text, and calls
//    DestroyObjectImmediate only.
//    It also stops when an open scene, the open prefab or an unsaved asset uses the sub-asset.
//    Both buttons work on hidden assets, which is how Unity stores the graph objects it creates.
//    IsRemovable compares with the main asset because AssetDatabase.IsSubAsset returned false for a
//    hidden controller clip (tests/COVERAGE.md).
// 2. Cleanup, UnusedAssets, RemoveUnused and BrokenTransitionOwners cover RemoveUnusedSubAssets (export line
//    12165). The export marks what it reaches by walking each layer's state machine (states,
//    transitions that have a destination or exit, behaviours, motions, child machines) and destroys
//    every other object in the controller file at once, with no prompt; then it rewrites the
//    transition arrays of every state and machine, logs the count and calls SaveAssets. Here
//    reachability follows every serialized object reference from the controller, plus machine
//    transitions through the API and EditorUtility.CollectDependencies, so a transition
//    with no destination is kept where the export deletes it, and so is a sub-asset held only by a
//    synced layer override, which the export's walk never visits; assets referenced from other saved
//    files are kept; a dialog lists what
//    will go, with counts per type, the first 20 names and the full list in the Console when there
//    are more; only owners that hold a missing transition are rewritten; and there is no log line
//    and no SaveAssets. Neither version repairs missing entries in state machine transitions. The
//    export repairs only what the layers reach. This repairs every state and machine in the file.
//    Bulk removal uses the same call as the export, Undo.DestroyObjectImmediate without
//    RemoveObjectFromAsset (12181). Only the single-asset button of DrawSubAssetRow removes first.
//    Unity's own RemoveLayer and transition removal also destroy sub-assets with that call alone.
//    Without SaveAssets the file on disk keeps the assets until the project is saved.
//    Also kept, unlike the export: anything an open scene, the open prefab or an unsaved asset uses
//    (HeldInMemory), hidden animation clips, which other tools store for their own use and which can still be
//    removed one at a time, assets named in the saved text of a behaviour whose script is
//    missing, hidden objects that are not animator graph types (another tool may look them up without a
//    reference), and everything when the controller is not the main asset of its file.
// 3. SetWriteDefaults, BulkWriteDefaultsTargets and ApplyWriteDefaults cover SetAllWriteDefaults (export
//    line 17526) and SetWriteDefaults (line 17538). Kept: states whose name contains "(wd on)" or
//    "(wd off)", ignoring case, are skipped by the bulk action and not by the single toggle.
//    Changed: a confirmation dialog, direct property writes with Undo.RecordObjects instead of a
//    SerializedObject on m_WriteDefaultValues, only states that actually change are touched, and
//    the "Set N States' Write Defaults" log line is gone.
// FileReferences and MayContainReference are also used by MotionEmbedMenu.cs.
// The window's Write Defaults controls are disabled when the controller is not open for edit, as in the
// panel.
//
// Audit status: VERIFIED -- on 2026-12-28 the mapped members were compared again with export lines
// 10789-10923, 12165-12241 and 17525-17543. That the forced reimport keeps unsaved edits was read from
// Unity.exe 2022.3.22f1, not run: the native-format importer lists the objects already in memory, unloads
// only unmodified materials, textures, audio clips and terrain data, and native assets reload only
// when the file or a script type changed. Which objects Unity loads for a missing script was not checked;
// it affects only the port's own extra protection. Lookups by name at runtime cannot be seen; the
// dialog says so. The window and the project reference scan are local code with no export text.

using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DreadScripts.ControllerEditor
{
    internal sealed class ControllerAudit : EditorWindow
    {
        [SerializeField] private AnimatorController controller;
        private Vector2 scroll;
        private bool showDefaults;
        private string stateFilter = "";
        private bool showEmpty;
        private bool showAny;
        private bool showAssets;
        private int assetTab;
        private string assetSearch = "";
        private ControllerAssetInventory inventory;
        private static readonly string[] AssetTabs = { "States", "Machines", "Transitions", "Blend trees", "Behaviours", "Other" };
        private readonly List<AnimatorState> states = new List<AnimatorState>();
        private readonly List<AnimatorStateTransition> any = new List<AnimatorStateTransition>();

        [MenuItem("DreadTools/Controller Editor/Controller Audit")]
        private static void Open()
        {
            var window = GetWindow<ControllerAudit>("Controller Audit");
            if (Selection.activeObject is AnimatorController selected) window.controller = selected;
            window.Refresh();
        }

        internal static void OpenFor(AnimatorController target)
        {
            var window = GetWindow<ControllerAudit>("Controller Audit");
            window.controller = target;
            window.Refresh();
        }

        private void OnEnable()
        {
            Undo.undoRedoPerformed += Refresh;
            EditorApplication.projectChanged += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
            Undo.undoRedoPerformed -= Refresh;
            EditorApplication.projectChanged -= Refresh;
        }

        private void Refresh()
        {
            states.Clear();
            any.Clear();
            if (controller) Collect(controller, states, any);
            inventory = new ControllerAssetInventory(controller);
            Repaint();
        }

        internal static void Collect(AnimatorController target, List<AnimatorState> states,
            List<AnimatorStateTransition> any)
        {
            var visited = new HashSet<AnimatorStateMachine>();
            void Visit(AnimatorStateMachine machine)
            {
                if (!machine || !visited.Add(machine)) return;
                states.AddRange(machine.states.Select(child => child.state).Where(state => state));
                any.AddRange(machine.anyStateTransitions.Where(edge => edge));
                foreach (var child in machine.stateMachines) Visit(child.stateMachine);
            }
            foreach (var layer in target.layers) Visit(layer.stateMachine);
        }

        private void OnGUI()
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUI.BeginChangeCheck();
                controller = (AnimatorController)EditorGUILayout.ObjectField(controller, typeof(AnimatorController), false);
                if (EditorGUI.EndChangeCheck() || GUILayout.Button("Refresh", GUILayout.Width(70))) Refresh();
            }
            if (!controller) return;
            scroll = EditorGUILayout.BeginScrollView(scroll);
            int on = states.Count(state => state && state.writeDefaultValues);
            int off = states.Count(state => state && !state.writeDefaultValues);
            EditorGUILayout.LabelField($"Write Defaults    {on} on    {off} off", EditorStyles.boldLabel);
            if (on > 0 && off > 0)
                EditorGUILayout.HelpBox("Mixed Write Defaults. Check for intentional exceptions before changing states.", MessageType.Warning);
            bool editable = AssetDatabase.IsOpenForEdit(controller);
            if (!editable) EditorGUILayout.HelpBox("This controller is not open for edit.", MessageType.Info);
            using (new EditorGUI.DisabledScope(!editable))
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Set all on")) SetWriteDefaults(true);
                if (GUILayout.Button("Set all off")) SetWriteDefaults(false);
            }
            showDefaults = EditorGUILayout.Foldout(showDefaults, "Write Defaults by state", true);
            if (showDefaults)
            {
                stateFilter = EditorGUILayout.TextField(stateFilter, EditorStyles.toolbarSearchField);
                foreach (var state in states.Where(s => s && s.name.IndexOf(stateFilter, System.StringComparison.OrdinalIgnoreCase) >= 0))
                {
                    using var row = new EditorGUILayout.HorizontalScope();
                    EditorGUILayout.ObjectField(state, typeof(AnimatorState), false);
                    using var locked = new EditorGUI.DisabledScope(!editable);
                    bool next = GUILayout.Toggle(state.writeDefaultValues, "On", GUILayout.Width(45));
                    if (next != state.writeDefaultValues) ApplyWriteDefaults(new[] { state }, next);
                }
            }
            showEmpty = EditorGUILayout.Foldout(showEmpty, $"States without motion ({states.Count(s => s && !s.motion)})", true);
            if (showEmpty)
                foreach (var state in states)
                    if (state && !state.motion) EditorGUILayout.ObjectField(state, typeof(AnimatorState), false);
            showAny = EditorGUILayout.Foldout(showAny, $"Any State transitions ({any.Count})", true);
            if (showAny)
                foreach (var edge in any)
                    if (edge) EditorGUILayout.ObjectField(edge, typeof(AnimatorStateTransition), false);
            showAssets = EditorGUILayout.Foldout(showAssets, "Controller sub-assets", true);
            if (showAssets)
            {
                using (new EditorGUI.DisabledScope(!editable))
                    if (GUILayout.Button("Cleanup unused Sub-Assets")) Cleanup(this, controller, Refresh);
                assetTab = GUILayout.SelectionGrid(assetTab, AssetTabs, 3, EditorStyles.miniButton);
                assetSearch = EditorGUILayout.TextField(assetSearch, EditorStyles.toolbarSearchField);
                IEnumerable<Object> items = assetTab switch
                {
                    0 => inventory.states,
                    1 => inventory.stateMachines,
                    2 => inventory.transitions,
                    3 => inventory.blendTrees,
                    4 => inventory.behaviours,
                    _ => inventory.others
                };
                foreach (var asset in items)
                {
                    if (!asset) continue;
                    string name = string.IsNullOrWhiteSpace(asset.name) ? asset.GetType().Name : asset.name;
                    if (name.IndexOf(assetSearch, System.StringComparison.OrdinalIgnoreCase) < 0) continue;
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        EditorGUILayout.ObjectField(asset, asset.GetType(), false);
                        if (GUILayout.Button("Inspect", GUILayout.Width(60))) Selection.activeObject = asset;
                        using (new EditorGUI.DisabledScope(!editable || !IsRemovable(controller, asset)))
                        {
                            DrawAssetActions(this, controller, asset, name, Refresh, false);
                        }
                    }
                }
            }
            EditorGUILayout.EndScrollView();
        }

        // IsSubAsset can be false for a hidden object, and Unity hides the graph objects it creates.
        // Compare with the main asset instead.
        internal static bool IsRemovable(AnimatorController owner, Object asset)
        {
            string path = AssetDatabase.GetAssetPath(owner);
            return asset && asset != owner && !string.IsNullOrEmpty(path) &&
                AssetDatabase.GetAssetPath(asset) == path && AssetDatabase.LoadMainAssetAtPath(path) != asset;
        }

        // Other tools can hide their own data in the file and look it up without a reference.
        private static bool IsHiddenToolData(Object asset) => asset &&
            (asset.hideFlags & HideFlags.HideInHierarchy) != 0 &&
            !(asset is AnimatorState || asset is AnimatorStateMachine || asset is AnimatorTransitionBase ||
                asset is Motion || asset is StateMachineBehaviour || asset is AvatarMask);

        // Start with the controller, externally referenced assets and anything the walk cannot judge.
        // Walk serialized links so an unused cycle can be removed without deleting a live child.
        // A controller inside another asset's file is left alone, since that file has other owners.
        internal static Object[] UnusedAssets(AnimatorController owner, IEnumerable<Object> protectedAssets)
        {
            string path = AssetDatabase.GetAssetPath(owner);
            if (AssetDatabase.LoadMainAssetAtPath(path) != owner) return System.Array.Empty<Object>();
            var loaded = AssetDatabase.LoadAllAssetsAtPath(path);
            var unused = loaded.Where(o => o && o != owner).ToHashSet();
            var roots = protectedAssets.Concat(loaded.Where(IsHiddenToolData)).Concat(HeldByMissingScripts(path, loaded))
                .Where(unused.Contains).Append(owner).ToArray();
            var pending = new Stack<Object>();
            pending.Push(owner);
            // Unity's own dependency list also follows links that leave the file and come back.
            foreach (var asset in roots.Concat(EditorUtility.CollectDependencies(roots)))
                if (unused.Remove(asset)) pending.Push(asset);
            while (pending.Count > 0)
                foreach (var asset in References(pending.Pop()))
                    if (unused.Remove(asset)) pending.Push(asset);
            return unused.ToArray();
        }

        private static IEnumerable<Object> References(Object item)
        {
            // Machine transitions are stored in a map keyed by child, so read them through the API too.
            if (item is AnimatorStateMachine machine)
                foreach (var child in machine.stateMachines)
                    if (child.stateMachine)
                        foreach (var edge in machine.GetStateMachineTransitions(child.stateMachine)) yield return edge;
            using var data = new SerializedObject(item);
            var property = data.GetIterator();
            while (property.Next(true))
                if (property.propertyType == SerializedPropertyType.ObjectReference) yield return property.objectReferenceValue;
        }

        // Open scenes, the open prefab and changed assets can use a sub-asset without their files saying so yet.
        internal static HashSet<Object> HeldInMemory(AnimatorController owner)
        {
            string path = AssetDatabase.GetAssetPath(owner);
            var stage = PrefabStageUtility.GetCurrentPrefabStage();
            var holders = Enumerable.Range(0, SceneManager.sceneCount).Select(SceneManager.GetSceneAt)
                .Where(scene => scene.isLoaded).SelectMany(scene => scene.GetRootGameObjects())
                .Append(stage ? stage.prefabContentsRoot : null).Where(item => item)
                .Concat(Resources.FindObjectsOfTypeAll<Object>().Where(item => EditorUtility.IsPersistent(item) &&
                    EditorUtility.IsDirty(item) && AssetDatabase.GetAssetPath(item) != path));
            return EditorUtility.CollectDependencies(holders.ToArray()).ToHashSet();
        }

        private static bool IsHiddenClip(Object asset) => asset is AnimationClip &&
            (asset.hideFlags & HideFlags.HideInHierarchy) != 0;

        // A behaviour with a missing script does not load, so its references are only in the saved text.
        private static IEnumerable<Object> HeldByMissingScripts(string path, Object[] loaded)
        {
            // Without readable text, a missing entry could refer to anything in the file.
            var unknown = loaded.Any(o => !o) ? loaded : System.Array.Empty<Object>();
            if (!System.IO.File.Exists(path)) return unknown;
            using var reader = System.IO.File.OpenText(path);
            if (reader.ReadLine()?.StartsWith("%YAML") != true) return unknown;
            var ids = new Dictionary<long, Object>();
            foreach (var asset in loaded)
                if (asset && AssetDatabase.TryGetGUIDAndLocalFileIdentifier(asset, out string _, out long id)) ids[id] = asset;
            var held = new HashSet<Object>();
            bool missing = false;
            while (reader.ReadLine() is string line)
            {
                if (line.StartsWith("--- !u!"))
                {
                    var header = Regex.Match(line, @"^--- !u!114 &(-?\d+)");
                    missing = header.Success && !ids.ContainsKey(long.Parse(header.Groups[1].Value));
                }
                else if (missing)
                    foreach (Match match in Regex.Matches(line, @"fileID: (-?\d+)"))
                        if (ids.TryGetValue(long.Parse(match.Groups[1].Value), out var asset)) held.Add(asset);
            }
            return held;
        }

        internal static void DrawAssetActions(EditorWindow window, AnimatorController controller, Object asset,
            string name, System.Action refresh, bool compact)
        {
            bool hidden = (asset.hideFlags & HideFlags.HideInHierarchy) != 0;
            bool toggle = compact
                ? Common.EditorGuiUtils.Button(hidden ? EditorUtils.contents.hidden : EditorUtils.contents.visible,
                    EditorUtils.styles.centeredIcon, GUILayout.Width(14), GUILayout.Height(18))
                : GUILayout.Button(hidden ? "Show" : "Hide", GUILayout.Width(45));
            if (toggle)
            {
                Undo.RecordObject(asset, "Toggle sub-asset visibility");
                asset.hideFlags ^= HideFlags.HideInHierarchy;
                EditorUtility.SetDirty(asset);
                // The Project window lists sub-assets from the last import. Unsaved edits stay in memory.
                string path = AssetDatabase.GetAssetPath(asset);
                if (!string.IsNullOrEmpty(path)) AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            }
            bool remove = compact
                ? Common.EditorGuiUtils.Button(EditorUtils.contents.deselect, EditorUtils.styles.centeredIcon, GUILayout.Width(18))
                : GUILayout.Button("Remove...", GUILayout.Width(70));
            if (!remove) return;
            if (IsReferenced(controller, asset))
                window.ShowNotification(new GUIContent("Still referenced by this controller"));
            else if (CheckProjectReferences(controller, asset) && EditorUtility.DisplayDialog("Remove sub-asset",
                $"Delete {name}? No references were found in the project or the open scenes. Runtime lookups cannot be checked.", "Delete", "Cancel"))
            {
                Undo.DestroyObjectImmediate(asset);
                refresh();
                GUIUtility.ExitGUI();
            }
        }

        internal static void Cleanup(EditorWindow window, AnimatorController controller, System.Action refresh)
        {
            var candidates = UnusedAssets(controller, System.Array.Empty<Object>());
            var keep = new HashSet<Object>();
            if (candidates.Length > 0)
            {
                keep.UnionWith(HeldInMemory(controller));
                var paths = AssetDatabase.GetAllAssetPaths();
                try
                {
                    for (int i = 0; i < paths.Length; ++i)
                    {
                        if (i % 128 == 0 && EditorUtility.DisplayCancelableProgressBar("Checking saved asset references",
                            paths[i], (float)i / paths.Length)) return;
                        if (DependsOn(paths[i], controller)) keep.UnionWith(MayContainReferences(paths[i], candidates));
                    }
                }
                finally { EditorUtility.ClearProgressBar(); }
            }
            // Never delete an asset that appeared after the dependency scan started.
            var scanned = candidates.ToHashSet();
            var unused = UnusedAssets(controller, keep).Where(scanned.Contains).ToArray();
            // Other tools store hidden clips for their own use. Leave those to the Remove button.
            var hiddenClips = unused.Where(IsHiddenClip).ToArray();
            if (hiddenClips.Length > 0)
                unused = UnusedAssets(controller, keep.Concat(hiddenClips)).Where(scanned.Contains).ToArray();
            string skipped = hiddenClips.Length == 0 ? "" :
                $"{hiddenClips.Length} hidden animation clips without references were left alone.";
            var broken = BrokenTransitionOwners(controller).ToArray();
            if (unused.Length == 0 && broken.Length == 0)
            {
                window.ShowNotification(new GUIContent($"No unused sub-assets or missing transitions\n{skipped}".Trim()));
                return;
            }
            // Motions are the hardest to recreate, so list them first.
            var names = unused.OrderByDescending(o => o is Motion).Select(o => $"{o.GetType().Name}  {o.name}").ToArray();
            string listing = string.Join("\n", names.Take(20));
            if (names.Length > 20)
            {
                // A long list would push the buttons off the screen.
                listing = string.Join("\n", unused.GroupBy(o => o.GetType().Name).Select(g => $"{g.Count()} {g.Key}")) +
                    $"\n\n{listing}\n... and {names.Length - 20} more. The Console has the full list.";
                Debug.Log($"Unused sub-assets in {controller.name}:\n" + string.Join("\n", names), controller);
            }
            if (!EditorUtility.DisplayDialog("Cleanup unused Sub-Assets",
                $"Delete {unused.Length} unused sub-assets and repair {broken.Length} transition lists? " +
                $"Runtime lookups cannot be checked. {skipped}\n\n" + listing,
                "Clean up", "Cancel")) return;
            RemoveUnused(unused, broken);
            refresh();
            GUIUtility.ExitGUI();
        }

        internal static void RemoveUnused(Object[] unused, Object[] broken)
        {
            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Cleanup unused Sub-Assets");
            foreach (var item in broken)
            {
                Undo.RegisterCompleteObjectUndo(item, "Repair missing transitions");
                if (item is AnimatorState state) state.transitions = state.transitions.Where(t => t).ToArray();
                if (item is AnimatorStateMachine machine)
                {
                    machine.entryTransitions = machine.entryTransitions.Where(t => t).ToArray();
                    machine.anyStateTransitions = machine.anyStateTransitions.Where(t => t).ToArray();
                }
                EditorUtility.SetDirty(item);
            }
            foreach (var asset in unused)
                if (asset) Undo.DestroyObjectImmediate(asset);
            Undo.CollapseUndoOperations(group);
        }

        private static IEnumerable<Object> BrokenTransitionOwners(AnimatorController owner)
        {
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GetAssetPath(owner)))
            {
                if (asset is AnimatorState state && state.transitions.Any(t => !t)) yield return state;
                if (asset is AnimatorStateMachine machine &&
                    (machine.entryTransitions.Any(t => !t) || machine.anyStateTransitions.Any(t => !t))) yield return machine;
            }
        }

        private static bool CheckProjectReferences(AnimatorController owner, Object asset)
        {
            if (HeldInMemory(owner).Contains(asset))
            {
                EditorUtility.DisplayDialog("Sub-asset is in use",
                    $"An open scene, prefab or unsaved asset uses {asset.name}.", "OK");
                return false;
            }
            var paths = AssetDatabase.GetAllAssetPaths();
            try
            {
                for (int i = 0; i < paths.Length; i++)
                {
                    if (i % 128 == 0 && EditorUtility.DisplayCancelableProgressBar("Checking saved asset references",
                        paths[i], (float)i / paths.Length)) return false;
                    if (!MayReference(paths[i], owner, asset)) continue;
                    EditorUtility.DisplayDialog("Sub-asset may be in use",
                        $"Review {paths[i]} before removing {asset.name}.", "OK");
                    return false;
                }
                return true;
            }
            finally { EditorUtility.ClearProgressBar(); }
        }

        internal static bool MayReference(string path, AnimatorController owner, Object asset)
            => DependsOn(path, owner) && MayContainReference(path, asset);

        private static bool DependsOn(string path, AnimatorController owner)
        {
            string source = AssetDatabase.GetAssetPath(owner);
            return !string.IsNullOrEmpty(path) && path != source &&
                (path.StartsWith("Assets/") || path.StartsWith("Packages/")) &&
                !AssetDatabase.IsValidFolder(path) && AssetDatabase.GetDependencies(path, false).Contains(source);
        }

        internal static bool MayContainReference(string path, Object asset) =>
            MayContainReferences(path, new[] { asset }).Length > 0;

        // All assets must come from one file. The dependent file is read once for the whole batch.
        private static Object[] MayContainReferences(string path, Object[] assets)
        {
            // Unity dependencies identify files. Narrow text references to the exact sub-asset.
            // A binary asset or package path that cannot be inspected stays protected.
            string guid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(assets[0]));
            if (!System.IO.File.Exists(path) || string.IsNullOrEmpty(guid)) return assets;
            using var reader = System.IO.File.OpenText(path);
            if (reader.ReadLine()?.StartsWith("%YAML") != true) return assets;
            bool foundGuid = false;
            var ids = new HashSet<string>();
            while (reader.ReadLine() is string line)
            {
                foundGuid |= line.Contains(guid);
                foreach (Match match in Regex.Matches(line, @"fileID: (-?\d+),")) ids.Add(match.Groups[1].Value);
            }
            if (!foundGuid) return assets;
            return assets.Where(asset => !AssetDatabase.TryGetGUIDAndLocalFileIdentifier(asset, out string _, out long id) ||
                ids.Contains(id.ToString(System.Globalization.CultureInfo.InvariantCulture))).ToArray();
        }

        internal static bool IsReferenced(AnimatorController owner, Object asset)
        {
            if (!IsRemovable(owner, asset)) return true;
            var path = AssetDatabase.GetAssetPath(owner);
            return FileReferences(path, asset) ||
                HeldByMissingScripts(path, AssetDatabase.LoadAllAssetsAtPath(path)).Contains(asset);
        }

        internal static bool FileReferences(string path, Object asset, Object except = null)
        {
            foreach (var item in AssetDatabase.LoadAllAssetsAtPath(path))
            {
                if (!item || item == asset || item == except) continue;
                if (References(item).Any(reference => reference == asset)) return true;
            }
            return false;
        }

        internal static AnimatorState[] BulkWriteDefaultsTargets(IEnumerable<AnimatorState> source, bool value) =>
            source.Where(state => state && state.writeDefaultValues != value &&
                state.name.IndexOf("(wd on)", System.StringComparison.OrdinalIgnoreCase) < 0 &&
                state.name.IndexOf("(wd off)", System.StringComparison.OrdinalIgnoreCase) < 0).ToArray();

        private void SetWriteDefaults(bool value)
        {
            Refresh();
            SetWriteDefaults(controller, states, value);
        }

        internal static void SetWriteDefaults(AnimatorController controller, IEnumerable<AnimatorState> states, bool value)
        {
            var changed = BulkWriteDefaultsTargets(states, value);
            if (changed.Length == 0 || !EditorUtility.DisplayDialog("Change Write Defaults",
                $"Set Write Defaults { (value ? "on" : "off") } for {changed.Length} states in {controller.name}? Includes nested states. Names containing (WD On) or (WD Off) are skipped.",
                "Apply", "Cancel")) return;
            ApplyWriteDefaults(changed, value);
        }

        internal static void ApplyWriteDefaults(AnimatorState[] changed, bool value)
        {
            Undo.RecordObjects(changed, "Change Write Defaults");
            foreach (var state in changed)
            {
                state.writeDefaultValues = value;
                EditorUtility.SetDirty(state);
            }
        }
    }
}
