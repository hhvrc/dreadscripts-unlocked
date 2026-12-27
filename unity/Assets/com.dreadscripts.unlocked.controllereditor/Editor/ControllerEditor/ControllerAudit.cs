// Reconstructed from: e19f263:unity/Assets/com.dreadscripts.unlocked.controllereditor/Editor/ControllerEditor/ControllerAudit.cs
//
// NOTES
// Controller dependency and sub-asset checks. Local implementation without a one-to-one export mapping.
// Audit status: UNAUDITED

using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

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
                using (new EditorGUI.DisabledScope(!AssetDatabase.IsOpenForEdit(controller)))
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
                        using (new EditorGUI.DisabledScope(!AssetDatabase.IsSubAsset(asset) || !AssetDatabase.IsOpenForEdit(controller)))
                        {
                            DrawAssetActions(this, controller, asset, name, Refresh, false);
                        }
                    }
                }
            }
            EditorGUILayout.EndScrollView();
        }

        // Start with the controller and externally referenced assets. Walk serialized
        // links so an unused cycle can be removed without deleting a live child.
        internal static Object[] UnusedAssets(AnimatorController owner, IEnumerable<Object> protectedAssets)
        {
            string path = AssetDatabase.GetAssetPath(owner);
            var unused = AssetDatabase.LoadAllAssetsAtPath(path).Where(o => o && AssetDatabase.IsSubAsset(o)).ToHashSet();
            var pending = new Stack<Object>();
            pending.Push(owner);
            foreach (var asset in protectedAssets)
                if (unused.Remove(asset)) pending.Push(asset);
            while (pending.Count > 0)
            {
                using var data = new SerializedObject(pending.Pop());
                var property = data.GetIterator();
                while (property.Next(true))
                    if (property.propertyType == SerializedPropertyType.ObjectReference &&
                        unused.Remove(property.objectReferenceValue)) pending.Push(property.objectReferenceValue);
            }
            return unused.ToArray();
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
                EditorApplication.RepaintProjectWindow();
            }
            bool remove = compact
                ? Common.EditorGuiUtils.Button(EditorUtils.contents.deselect, EditorUtils.styles.centeredIcon, GUILayout.Width(18))
                : GUILayout.Button("Remove...", GUILayout.Width(70));
            if (!remove) return;
            if (IsReferenced(controller, asset))
                window.ShowNotification(new GUIContent("Still referenced by this controller"));
            else if (CheckProjectReferences(controller, asset) && EditorUtility.DisplayDialog("Remove sub-asset",
                $"Delete {name}? No saved project references were found. Unsaved edits and runtime lookups cannot be checked.", "Delete", "Cancel"))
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
                var paths = AssetDatabase.GetAllAssetPaths();
                try
                {
                    for (int i = 0; i < paths.Length; ++i)
                    {
                        if (i % 128 == 0 && EditorUtility.DisplayCancelableProgressBar("Checking saved asset references",
                            paths[i], (float)i / paths.Length)) return;
                        if (!DependsOn(paths[i], controller)) continue;
                        foreach (var asset in candidates)
                            if (!keep.Contains(asset) && MayContainReference(paths[i], asset)) keep.Add(asset);
                    }
                }
                finally { EditorUtility.ClearProgressBar(); }
            }
            // Never delete an asset that appeared after the dependency scan started.
            var scanned = candidates.ToHashSet();
            var unused = UnusedAssets(controller, keep).Where(scanned.Contains).ToArray();
            var broken = BrokenTransitionOwners(controller).ToArray();
            if (unused.Length == 0 && broken.Length == 0)
            {
                window.ShowNotification(new GUIContent("No unused sub-assets or missing transitions"));
                return;
            }
            var names = unused.Select(o => $"{o.GetType().Name}  {o.name}");
            if (!EditorUtility.DisplayDialog("Cleanup unused Sub-Assets",
                $"Delete {unused.Length} unused sub-assets and repair {broken.Length} transition lists? " +
                "Unsaved references and runtime lookups cannot be checked.\n\n" + string.Join("\n", names),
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

        internal static bool MayContainReference(string path, Object asset)
        {
            // Unity dependencies identify files. Narrow text references to the exact sub-asset.
            // A binary asset or package path that cannot be inspected stays protected.
            if (!System.IO.File.Exists(path) ||
                !AssetDatabase.TryGetGUIDAndLocalFileIdentifier(asset, out string guid, out long id)) return true;
            using var reader = System.IO.File.OpenText(path);
            if (reader.ReadLine()?.StartsWith("%YAML") != true) return true;
            string token = "fileID: " + id.ToString(System.Globalization.CultureInfo.InvariantCulture) + ",";
            bool foundGuid = false;
            bool foundId = false;
            while (reader.ReadLine() is string line)
            {
                foundGuid |= line.Contains(guid);
                foundId |= line.Contains(token);
                if (foundGuid && foundId) return true;
            }
            return !foundGuid;
        }

        internal static bool IsReferenced(AnimatorController owner, Object asset)
        {
            var path = AssetDatabase.GetAssetPath(owner);
            if (!asset || !AssetDatabase.IsSubAsset(asset) || AssetDatabase.GetAssetPath(asset) != path) return true;
            return FileReferences(path, asset);
        }

        internal static bool FileReferences(string path, Object asset, Object except = null)
        {
            foreach (var item in AssetDatabase.LoadAllAssetsAtPath(path))
            {
                if (!item || item == asset || item == except) continue;
                using var data = new SerializedObject(item);
                var property = data.GetIterator();
                while (property.Next(true))
                    if (property.propertyType == SerializedPropertyType.ObjectReference && property.objectReferenceValue == asset)
                        return true;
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
