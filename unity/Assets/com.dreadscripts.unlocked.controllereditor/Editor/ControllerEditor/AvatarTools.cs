// Reconstructed from: 6254291:unity/Assets/com.dreadscripts.unlocked.controllereditor/Editor/ControllerEditor/AvatarTools.cs
//
// NOTES
// Avatar controller maintenance. Local implementation without a one-to-one export mapping.
// The export has no counterpart for this window or for most of what it does. Searched in
// reverse-engineering/export/ControllerEditor on 2026-12-27: no "Avatar tools" menu item (the only
// DreadTools items are Settings, ControllerEditor.cs line 3306, and Window, line 7239), no reference
// to VRCAnimatorLayerControl or VRC_AnimatorLayerControl, no eye-bone or viseme blend shape lookup,
// no generated PhysBone parameter suffixes, and no merge command (the nearest is the layer Copy
// action).
// Two export paths are replaced by members here and are claimed by no header.
// 1. Removing tagged layers (ControllerAction.RemoveLayersWithTag, export lines 11974-11984) walks
//    every layer from the last to index 0 and calls RemoveLayer directly. The port calls
//    LayerRemovalOrder and RemoveLayer from ControllerEditor.Actions.cs, which refuse the base
//    layer, remove synced followers before their leaders, renumber syncedLayerIndex and then repair
//    layer controls on loaded avatars. tests/PORT-AUDIT.md lists this as intended.
// 2. The layer context menu Delete (DeleteContextLayer, export line 15840) invokes Unity's own
//    remove handler by reflection. ControllerEditor.LayerMenus.cs disables the item through
//    CanDeleteLayer, asks for confirmation and calls RemoveLayer.
// PreserveSelectedLayer reads and writes selectedLayerIndex and calls AddBreadCrumb, the same Unity
// internals the export reaches at lines 8248, 8254 and 15096. Unity 2022.3.22 source confirms its
// comment: LayerControllerView.selectedLayerIndex always calls ResetUI, which rebuilds the
// breadcrumbs. It also shows that the public AnimatorController.RemoveLayer does not renumber
// syncedLayerIndex, so RemoveLayer here has to. RemoveLayer registers no Undo before its first layer
// write. Both callers register the controller first.
// Viewpoint stores the eye midpoint relative to the root, in the root's axes and without its scale. The SDK
// draws transform.position + ViewPosition and ignores rotation, so on a root that is rotated in the scene
// the SDK's gizmo is off while the stored value stays right for the avatar. The client's own handling is not
// in the SDK source.
// Rename follows the names a PhysBone, VRCRaycast or contact receiver generates from its base name and refuses
// to rename a generated name alone. VRCRaycast is matched by type name because older supported SDKs lack it,
// and the advanced parameters of a receiver are read by field name for the same reason. The receiver's
// names and conditions follow AvatarDynamicsSetup.cs in SDK 3.10.7. A receiver that writes to materials
// without a separate shader name also gets new shader property names. Rename does not edit shaders.
// Merge adds no expression entries for the built-in names in AvatarVocabulary.ControllerParameters.
// Rename, layer control edits, expression sync, viewpoint and visemes refuse locked files and name them.
// Inserting or deleting a layer does too, before it changes anything, when a layer control that has to
// follow is in a locked file. Merge into a new copy refuses a destination with unsaved edits, because
// CopyAsset copies the saved file.
//
// Audit status: PARTIAL -- local code, so there is no export text to diff. On 2026-12-28 the export
// was searched again and the file was read against the Unity and VRChat SDK source. Not settled:
// whether Unity drops a synced follower whose index becomes its own, because
// SetLayers is native. Nothing was run.

using DreadScripts.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using VRC.SDK3.Avatars.Components;
using VRC.SDK3.Avatars.ScriptableObjects;
using VRC.SDK3.Dynamics.Contact.Components;
using VRC.SDK3.Dynamics.PhysBone.Components;
using Object = UnityEngine.Object;
using Avatar = VRC.SDK3.Avatars.Components.VRCAvatarDescriptor;
using Params = VRC.SDK3.Avatars.ScriptableObjects.VRCExpressionParameters;

namespace DreadScripts.ControllerEditor
{
    internal sealed class AvatarTools : EditorWindow
    {
        [SerializeField] Avatar avatar;
        string oldName = "", newName = "", status;
        Vector2 scroll;
        AnimatorController source, destination;
        bool sync;
        VRC.SDKBase.VRC_AnimatorLayerControl.BlendableLayer playable = VRC.SDKBase.VRC_AnimatorLayerControl.BlendableLayer.FX;
        readonly Dictionary<string,string> names = new Dictionary<string,string>();
        readonly Dictionary<VRCAnimatorLayerControl, AnimatorStateMachine> links = new Dictionary<VRCAnimatorLayerControl, AnimatorStateMachine>();
        int tab;

        [MenuItem("DreadTools/Controller Editor/Avatar tools")]
        static void Open()
        {
            var w = GetWindow<AvatarTools>("Avatar tools");
            if (Selection.activeGameObject) w.avatar = Selection.activeGameObject.GetComponentInParent<Avatar>();
            w.links.Clear();
        }

        static IEnumerable<Avatar.CustomAnimLayer> Slots(Avatar a) => a.PlayableLayers()
                .Where(l => !l.isDefault && l.animatorController);
        static IEnumerable<AnimatorController> Controllers(Avatar a) =>
            Slots(a).Select(l => l.animatorController).OfType<AnimatorController>().Distinct();

        internal static IEnumerable<StateMachineBehaviour> Behaviours(AnimatorControllerLayer[] layers, AnimatorControllerLayer only = null)
        {
            var result = new HashSet<StateMachineBehaviour>();
            foreach (var layer in layers)
            {
                if (only != null && layer != only) continue;
                var leader = ControllerEditor.SyncLeader(layers, layer);
                if (leader) leader.ForEachState(state =>
                {
                    var overrides = layer.GetOverrideBehaviours(state);
                    if (overrides != null) result.UnionWith(overrides);
                });
                if (layer.stateMachine) layer.stateMachine.ForEachStateMachine(m =>
                {
                    result.UnionWith(m.behaviours);
                    foreach (var s in m.states) result.UnionWith(s.state.behaviours);
                });
            }
            return result.Where(b => b);
        }

        static IEnumerable<VRCAnimatorLayerControl> Controls(Avatar a, AnimatorController target)
        {
            var types = Slots(a).GroupBy(l => l.type).Where(g => g.Count() == 1 && g.First().animatorController == target)
                .Select(g => g.Key.ToString()).ToHashSet();
            return Controllers(a).SelectMany(controller => Behaviours(controller.layers)).OfType<VRCAnimatorLayerControl>()
                .Where(c => types.Contains(c.playable.ToString())).Distinct();
        }

        // VRLabs' Control <layer name> convention can recover a stale index without a snapshot.
        internal static Dictionary<VRCAnimatorLayerControl, int> NamedTargets(Avatar avatar, AnimatorController target)
        {
            const string prefix = "Control ";
            var allowed = Controls(avatar, target).ToHashSet();
            var targets = target.layers;
            var result = new Dictionary<VRCAnimatorLayerControl, int>();
            var seen = new HashSet<VRCAnimatorLayerControl>();
            foreach (var layers in Controllers(avatar).Select(c => c.layers))
            foreach (var layer in layers)
            {
                if (!layer.name.StartsWith(prefix, StringComparison.Ordinal)) continue;
                string name = layer.name.Substring(prefix.Length);
                if (string.IsNullOrWhiteSpace(name)) continue;
                int index = Array.FindIndex(targets, l => l.name == name);
                if (index >= 0 && Array.FindLastIndex(targets, l => l.name == name) != index) index = -1;
                foreach (var control in Behaviours(layers, layer).OfType<VRCAnimatorLayerControl>())
                {
                    if (!allowed.Contains(control)) continue;
                    if (!seen.Add(control)) result.Remove(control);
                    else if (index >= 0 && index != control.layer) result.Add(control, index);
                }
            }
            return result;
        }

        internal static Dictionary<VRCAnimatorLayerControl, int> BatchTargets(IEnumerable<Avatar> avatars)
        {
            var changes = new Dictionary<VRCAnimatorLayerControl, int>();
            var blocked = new HashSet<VRCAnimatorLayerControl>();
            foreach (var current in avatars.Where(a => a).Distinct())
            {
                var controllers = Controllers(current).ToArray();
                var proposals = controllers.SelectMany(target => NamedTargets(current, target))
                    .ToDictionary(p => p.Key, p => p.Value);
                foreach (var control in controllers.SelectMany(controller => Behaviours(controller.layers)).OfType<VRCAnimatorLayerControl>().Distinct())
                {
                    if (!proposals.TryGetValue(control, out int index) ||
                        (changes.TryGetValue(control, out int previous) && previous != index) ||
                        !AssetDatabase.IsOpenForEdit(control))
                        blocked.Add(control);
                    else changes[control] = index;
                }
            }
            foreach (var control in blocked) changes.Remove(control);
            return changes;
        }

        internal static void RepairBatch(Dictionary<VRCAnimatorLayerControl, int> changes) =>
            Common.UndoGroup.Run(() =>
            {
                foreach (var pair in changes) SetTarget(pair.Key, pair.Value);
            });

        // Copy per avatar. Two avatars may share a source controller but use
        // different FX controllers, so a single repaired copy can be wrong.
        internal static int RepairCopies(IEnumerable<Avatar> avatars, string folder)
        {
            if (!AssetDatabase.IsValidFolder(folder) || !(folder == "Assets" || folder.StartsWith("Assets/", StringComparison.Ordinal)))
                throw new InvalidOperationException("Choose a folder inside Assets.");
            var created = new List<string>();
            try
            {
                Common.UndoGroup.Run(() =>
                {
                    foreach (var current in avatars.Where(a => a && a.isActiveAndEnabled).Distinct())
                    {
                        var controllers = Controllers(current).ToArray();
                        var changes = controllers.SelectMany(target => NamedTargets(current, target))
                            .ToDictionary(p => p.Key, p => p.Value);
                        if (changes.Count == 0) continue;
                        RequireOpenForEdit(new[] { current });
                        var copies = new Dictionary<AnimatorController, AnimatorController>();
                        foreach (var source in controllers)
                        {
                            var edits = Behaviours(source.layers).OfType<VRCAnimatorLayerControl>().Where(changes.ContainsKey).ToArray();
                            if (edits.Length == 0) continue;
                            string path = AssetDatabase.GetAssetPath(source);
                            if (string.IsNullOrEmpty(path) || !AssetDatabase.IsMainAsset(source) ||
                                AssetDatabase.LoadAllAssetsAtPath(path).Any(o => o && EditorUtility.IsDirty(o)))
                                throw new InvalidOperationException($"Save {source.name} as a controller asset before copying.");
                            var file = AssetDatabase.GenerateUniqueAssetPath(folder + "/" +
                                System.IO.Path.GetFileNameWithoutExtension(path) + " Repaired.controller");
                            if (!AssetDatabase.CopyAsset(path, file))
                                throw new InvalidOperationException("Could not copy " + path);
                            created.Add(file);
                            var copy = AssetDatabase.LoadAssetAtPath<AnimatorController>(file);
                            var byId = Behaviours(copy.layers).OfType<VRCAnimatorLayerControl>()
                                .Where(c => AssetDatabase.GetAssetPath(c) == file).ToDictionary(LocalId);
                            foreach (var control in edits)
                            {
                                if (AssetDatabase.GetAssetPath(control) != path ||
                                    !byId.TryGetValue(LocalId(control), out var cloned) || cloned == control)
                                    throw new InvalidOperationException("Could not isolate control in " + path);
                                cloned.layer = changes[control];
                                EditorUtility.SetDirty(cloned);
                                AssetDatabase.SaveAssetIfDirty(cloned);
                            }
                            copies.Add(source, copy);
                        }
                        if (copies.Count == 0) continue;
                        Undo.RegisterCompleteObjectUndo(current, "Assign repaired controllers");
                        void Reassign(Avatar.CustomAnimLayer[] slots)
                        {
                            if (slots == null) return;
                            for (int i = 0; i < slots.Length; ++i)
                                if (!slots[i].isDefault && slots[i].animatorController is AnimatorController original &&
                                    copies.TryGetValue(original, out var copy))
                                    slots[i].animatorController = copy;
                        }
                        Reassign(current.baseAnimationLayers);
                        Reassign(current.specialAnimationLayers);
                        if (PrefabUtility.IsPartOfPrefabInstance(current))
                            PrefabUtility.RecordPrefabInstancePropertyModifications(current);
                    }
                });
                return created.Count;
            }
            catch
            {
                foreach (string file in created) AssetDatabase.DeleteAsset(file);
                throw;
            }

            long LocalId(VRCAnimatorLayerControl control)
            {
                if (!AssetDatabase.TryGetGUIDAndLocalFileIdentifier(control, out string _, out long id))
                    throw new InvalidOperationException("Save the source controller before copying.");
                return id;
            }
        }

        static Avatar[] LoadedAvatars() => Resources.FindObjectsOfTypeAll<Avatar>()
            .Where(a => a && a.gameObject.scene.isLoaded && !EditorUtility.IsPersistent(a) &&
                (a.transform.root.gameObject.hideFlags & HideFlags.DontSaveInEditor) == 0 &&
                !UnityEditor.SceneManagement.EditorSceneManager.IsPreviewScene(a.gameObject.scene)).ToArray();

        static void RequireOpenForEdit(IEnumerable<Object> assets)
        {
            // Objects that are not saved yet count as open.
            var locked = assets.Where(asset => !AssetDatabase.IsOpenForEdit(asset)).Select(AssetDatabase.GetAssetOrScenePath).Distinct().ToArray();
            if (locked.Length > 0) throw new InvalidOperationException("Not open for edit: " + string.Join(", ", locked));
        }

        static void SetTarget(VRCAnimatorLayerControl control, int index)
        {
            RequireOpenForEdit(new[] { control });
            Undo.RecordObject(control, "Change layer target");
            control.layer = index;
            EditorUtility.SetDirty(control);
        }

        internal static void Remap(Avatar a, AnimatorController target, AnimatorControllerLayer[] before)
        {
            RemapControls(Controls(a, target), target.layers, before);
        }

        static void RemapControls(IEnumerable<VRCAnimatorLayerControl> controls, AnimatorControllerLayer[] after, AnimatorControllerLayer[] before)
        {
            var changes = new Dictionary<VRCAnimatorLayerControl, int>();
            foreach (var c in controls)
            {
                if (c.layer < 0 || c.layer >= before.Length) continue;
                var machine = before[c.layer].stateMachine;
                if (!machine || after.Count(l => l.stateMachine == machine) != 1) continue;
                var index = Array.FindIndex(after, l => l.stateMachine == machine);
                if (index != c.layer) changes[c] = index;
            }
            RequireOpenForEdit(changes.Keys);
            foreach (var pair in changes)
            {
                Undo.RecordObject(pair.Key, "Repair layer index");
                pair.Key.layer = pair.Value;
                EditorUtility.SetDirty(pair.Key);
            }
        }

        // Plan against the original indices. Removing a lower-index follower shifts
        // every remaining index, including that of its own leader.
        internal static int[] LayerRemovalOrder(AnimatorControllerLayer[] layers, IEnumerable<int> indices)
        {
            var pending = indices.ToHashSet();
            if (pending.Any(i => i <= 0 || i >= layers.Length))
                throw new InvalidOperationException("Cannot remove the base layer or a missing layer.");
            var remaining = Enumerable.Range(0, layers.Length).ToList();
            var order = new List<int>();
            while (pending.Count > 0)
            {
                var leaders = remaining.Select(i => layers[i].syncedLayerIndex).ToHashSet();
                int next = remaining.FindLastIndex(i => pending.Contains(i) && !leaders.Contains(i));
                if (next < 0)
                    throw new InvalidOperationException("Retarget synced layers outside the selection before removing their leaders.");
                order.Add(next);
                pending.Remove(remaining[next]);
                remaining.RemoveAt(next);
            }
            return order.ToArray();
        }

        internal static bool CanDeleteLayer(AnimatorController target, int index)
        {
            var layers = target.layers;
            return index > 0 && index < layers.Length && !layers.Any(l => l.syncedLayerIndex == index) &&
                !LoadedAvatars().Any(a => Controls(a, target).Any(c => c.layer == index));
        }

        internal static void RemoveLayer(AnimatorController target, int index)
        {
            if (!CanDeleteLayer(target, index))
                throw new InvalidOperationException("Retarget layer controls and synced layers before deleting this layer.");
            RequireEditableControls(target, index);
            var before = target.layers;
            PreserveSelectedLayer(target, () =>
            {
                // Unity can silently drop a follower when its old index becomes a self-reference.
                // Submit the complete, renumbered array together for these deletions.
                if (before.Any(layer => layer.syncedLayerIndex > index))
                {
                    // Detach temporarily so native removal can clean up the deleted machine.
                    var detached = target.layers;
                    foreach (var layer in detached)
                        if (layer.syncedLayerIndex > index) layer.syncedLayerIndex = -1;
                    target.layers = detached;
                    target.RemoveLayer(index);
                    var remaining = before.Where((_, i) => i != index).ToArray();
                    foreach (var layer in remaining)
                        if (layer.syncedLayerIndex > index) layer.syncedLayerIndex--;
                    target.layers = remaining;
                }
                else target.RemoveLayer(index);
                RepairLoaded(target, before);
            });
        }

        // Inserting or deleting shifts indices under the Animator window, so follow the selected
        // state machine and have Unity rebuild the graph for wherever it ended up.
        internal static void PreserveSelectedLayer(AnimatorController target, Action mutate)
        {
            var type = AnimatorGraphReflection.TypeResolvers.animatorControllerTool.ResolvedType;
            var selection = HarmonyLib.AccessTools.Property(type, "selectedLayerIndex");
            var before = target.layers;
            var views = new List<(EditorWindow window, int index, Object[] crumbs)>();
            foreach (var window in Resources.FindObjectsOfTypeAll(type).OfType<EditorWindow>())
            {
                if (!window || AnimatorGraphReflection.MemberRefs.animatorController.Member.GetValue(window) as AnimatorController != target)
                    continue;
                views.Add((window, (int)selection.GetValue(window), AnimatorGraphReflection.GraphAccessors.GetBreadCrumbTargets(window)));
            }

            mutate();

            var after = target.layers;
            if (after.Length == 0) return;
            foreach (var (window, index, crumbs) in views)
            {
                if (!window || AnimatorGraphReflection.MemberRefs.animatorController.Member.GetValue(window) as AnimatorController != target)
                    continue;
                int found = -1;
                if (index >= 0 && index < before.Length)
                {
                    var layer = before[index];
                    found = Array.FindIndex(after, l => l.stateMachine == layer.stateMachine &&
                        (layer.stateMachine || l.name == layer.name));
                }
                // The setter resets breadcrumbs even if the index is unchanged.
                selection.SetValue(window, found >= 0 ? found : Mathf.Clamp(index, 0, after.Length - 1));
                if (found >= 0 && crumbs.Length > 1)
                {
                    var enter = HarmonyLib.AccessTools.Method(type, "AddBreadCrumb");
                    foreach (var crumb in crumbs.Skip(1))
                    {
                        if (!crumb) break;
                        enter.Invoke(window, new object[] { crumb, true });
                    }
                }
                window.Repaint();
            }
        }

        internal static void RepairLoaded(AnimatorController target, AnimatorControllerLayer[] before)
        {
            var controls = LoadedControls(target, out bool conflict);
            if (conflict)
                Debug.LogWarning("Skipped shared controls with conflicting playable targets. Review Avatar tools > Layers.", target);
            RemapControls(controls, target.layers, before);
        }

        // Call before inserting or deleting a layer. RepairLoaded will edit the controls of every layer that moves.
        internal static void RequireEditableControls(AnimatorController target, int firstMoved)
        {
            var layers = target.layers;
            RequireOpenForEdit(LoadedControls(target, out _).Where(c =>
                c.layer >= firstMoved && c.layer < layers.Length && layers[c.layer].stateMachine));
        }

        // Layer controls on loaded avatars that point into this controller for every avatar that uses them.
        static VRCAnimatorLayerControl[] LoadedControls(AnimatorController target, out bool conflict)
        {
            var avatars = LoadedAvatars().ToArray();
            var candidates = new HashSet<VRCAnimatorLayerControl>();
            var ambiguous = new HashSet<VRCAnimatorLayerControl>();
            foreach (var avatar in avatars)
            {
                var controls = Controllers(avatar).SelectMany(controller => Behaviours(controller.layers)).OfType<VRCAnimatorLayerControl>().ToHashSet();
                var affected = Controls(avatar, target).ToHashSet();
                candidates.UnionWith(affected);
                ambiguous.UnionWith(controls.Except(affected));
            }
            conflict = candidates.Overlaps(ambiguous);
            return candidates.Except(ambiguous).ToArray();
        }

        static IEnumerable<VRCExpressionsMenu> Menus(VRCExpressionsMenu root)
        {
            var pending = new Stack<VRCExpressionsMenu>();
            var seen = new HashSet<VRCExpressionsMenu>();
            pending.Push(root);
            while (pending.Count > 0)
            {
                var menu = pending.Pop();
                if (!menu || !seen.Add(menu)) continue;
                yield return menu;
                foreach (var c in menu.controls) if (c.subMenu) pending.Push(c.subMenu);
            }
        }

        static IEnumerable<Object> References(Avatar a)
        {
            if (a.expressionParameters) yield return a.expressionParameters;
            foreach (var menu in Menus(a.expressionsMenu)) yield return menu;
            foreach (var c in a.GetComponentsInChildren<VRCContactReceiver>(true)) yield return c;
            foreach (var b in a.GetComponentsInChildren<VRCPhysBone>(true)) yield return b;
            foreach (var r in a.GetComponentsInChildren<MonoBehaviour>(true)) if (IsRaycast(r)) yield return r;
        }

        // Older supported SDK versions have no VRCRaycast type to compile against.
        static bool IsRaycast(Object asset) =>
            asset && asset.GetType().FullName == "VRC.SDK3.Avatars.Components.VRCRaycast";

        // These components write the base name plus each suffix. Only a contact receiver writes the base name too.
        static string[] GeneratedSuffixes(Object asset) =>
            asset is VRCPhysBone ? new[] { "_Angle", "_Stretch", "_Squish", "_IsGrabbed", "_IsPosed" } :
            IsRaycast(asset) ? new[] { "_Hit", "_Ratio", "_Distance" } :
            asset is VRCContactReceiver receiver ? ReceiverSuffixes(receiver) : Array.Empty<string>();

        // Newer SDKs add ContactReceiver.advancedParameters, a flags field. Older ones have nothing to follow.
        static string[] ReceiverSuffixes(VRCContactReceiver receiver)
        {
            using var so = new SerializedObject(receiver);
            int flags = so.FindProperty("advancedParameters")?.intValue ?? 0;
            var suffixes = new List<string>();
            void Add(int flag, params string[] names) { if ((flags & flag) != 0) suffixes.AddRange(names); }
            Add(1, "_SenderType");
            Add(2, "_SenderLocalPositionX", "_SenderLocalPositionY", "_SenderLocalPositionZ");
            Add(4, "_SenderLossyScaleX", "_SenderLossyScaleY", "_SenderLossyScaleZ");
            Add(8, "_SenderVelocityX", "_SenderVelocityY", "_SenderVelocityZ", "_SenderVelocityMagnitude");
            Add(16, "_PointSeparation");
            if (receiver.receiverType == VRC.Dynamics.ContactReceiver.ReceiverType.Proximity) Add(32, "_ProximitySpeed");
            if (receiver.collisionTags != null)
                Add(int.MinValue, receiver.collisionTags.Where(tag => !string.IsNullOrWhiteSpace(tag))
                    .Select(tag => "_CollisionTag_" + tag).Distinct().ToArray());
            return suffixes.ToArray();
        }

        static int EditReferences(Object asset, string from, string to)
        {
            using var so = new SerializedObject(asset);
            int count = 0;
            var it = so.GetIterator();
            while (it.Next(true))
            {
                if (it.propertyType != SerializedPropertyType.String || it.stringValue != from) continue;
                bool match = asset is Params ? it.propertyPath.StartsWith("parameters.Array.") && it.name == "name" :
                    asset is VRCExpressionsMenu ? it.name == "name" && (it.propertyPath.EndsWith(".parameter.name") ||
                    it.propertyPath.Contains(".subParameters.Array.")) : it.name == "parameter";
                if (!match) continue;
                count++;
                if (to != null) it.stringValue = to;
            }
            if (to != null && count > 0) so.ApplyModifiedProperties();
            return count;
        }

        internal static void Rename(Avatar a, string from, string to)
        {
            if (string.IsNullOrWhiteSpace(from) || string.IsNullOrWhiteSpace(to) || from == to)
                throw new InvalidOperationException("Enter two different parameter names.");
            if (Slots(a).Any(s => !(s.animatorController is AnimatorController)))
                throw new InvalidOperationException("Resolve override controllers before renaming.");
            var controllers = Controllers(a).ToArray();
            var assets = References(a).ToArray();
            var names = new Dictionary<string,string> { [from] = to };
            var suffixes = assets.ToDictionary(asset => asset, GeneratedSuffixes);
            foreach (var asset in assets)
                foreach (var suffix in suffixes[asset])
                    if (from.Length > suffix.Length && from.EndsWith(suffix, StringComparison.Ordinal) &&
                        EditReferences(asset, from.Substring(0, from.Length - suffix.Length), null) > 0)
                        throw new InvalidOperationException($"{asset.name} generates {from}. Rename " +
                            from.Substring(0, from.Length - suffix.Length) + " instead.");
            // A receiver can take a name that another component generates, and generate more from it.
            var pending = new Queue<string>(names.Keys);
            while (pending.Count > 0)
            {
                string name = pending.Dequeue();
                foreach (var asset in assets)
                    if (suffixes[asset].Length > 0 && Renames(asset, name) && EditReferences(asset, name, null) > 0)
                        foreach (var suffix in suffixes[asset])
                            if (names.TryAdd(name + suffix, names[name] + suffix)) pending.Enqueue(name + suffix);
            }
            bool Renames(Object asset, string name) =>
                name == from || suffixes[asset].Length == 0 || asset is VRCContactReceiver;
            foreach (var target in names.Values)
                if (names.ContainsKey(target) || controllers.Any(c => c.parameters.Any(p => p.name == target)) ||
                    assets.Any(r => EditReferences(r, target, null) > 0))
                    throw new InvalidOperationException("The destination name is already in use: " + target);
            RequireOpenForEdit(controllers.Concat<Object>(assets.Where(r => names.Keys.Any(n => EditReferences(r, n, null) > 0))));
            string Map(string name) => name != null && names.TryGetValue(name, out var replacement) ? replacement : name;
            Common.UndoGroup.Run(() =>
            {
                foreach (var asset in assets)
                    foreach (var pair in names)
                        if (Renames(asset, pair.Key)) EditReferences(asset, pair.Key, pair.Value);
                foreach (var ctrl in controllers)
                {
                    Undo.RegisterCompleteObjectUndo(ctrl, "Rename avatar parameter");
                    var ps = ctrl.parameters;
                    var layers = ctrl.layers;
                    ControllerEditor.RewriteLayerParameters(layers, layers, Map, names.Keys.ToHashSet());
                    ctrl.layers = layers;
                    foreach (var p in ps) p.name = Map(p.name);
                    ctrl.parameters = ps;
                    EditorUtility.SetDirty(ctrl);
                }
            });
        }

        internal static AnimatorController Merge(AnimatorController src, AnimatorController dst, Dictionary<string,string> mapping,
            Params expressions, string path,
            VRC.SDKBase.VRC_AnimatorLayerControl.BlendableLayer playable = VRC.SDKBase.VRC_AnimatorLayerControl.BlendableLayer.FX,
            bool inPlace = false)
        {
            if (inPlace && (src == dst || !AssetDatabase.GetAssetPath(dst).StartsWith("Assets/", StringComparison.Ordinal)
                || !AssetDatabase.IsOpenForEdit(dst)))
                throw new InvalidOperationException("Choose a separate editable controller in Assets.");
            if (expressions) RequireOpenForEdit(new[] { expressions });
            var ps = src.parameters;
            if (ps.Any(p => !mapping.ContainsKey(p.name) || string.IsNullOrWhiteSpace(mapping[p.name])) ||
                ps.Select(p => mapping[p.name]).Distinct().Count() != ps.Length)
                throw new InvalidOperationException("Every source parameter needs a unique destination name.");
            foreach (var p in ps)
                if (dst.parameters.Any(v => v.name == mapping[p.name] && v.type != p.type))
                    throw new InvalidOperationException("Type conflict for " + p.name);
            if (!inPlace && AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GetAssetPath(dst)).Any(o => o && EditorUtility.IsDirty(o)))
                throw new InvalidOperationException($"Save {dst.name} before merging into a copy.");
            if (!inPlace && (string.IsNullOrEmpty(path) || System.IO.File.Exists(path) || !AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(dst), path)))
                throw new InvalidOperationException("Choose a new controller path.");
            var copy = inPlace ? dst : AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            try
            {
                Common.UndoGroup.Run(() =>
                {
                    if (inPlace) Undo.RegisterCompleteObjectUndo(copy, "Merge controller layers");
                    int offset = copy.layers.Length;
                    var prior = Behaviours(copy.layers).ToHashSet();
                    ControllerEditor.CopySelectedLayers(src, copy, src.layers, "", true, mapping);
                    foreach (var c in Behaviours(copy.layers).Except(prior).OfType<VRCAnimatorLayerControl>())
                    {
                        if (c.playable != playable || c.layer < 0 || c.layer >= src.layers.Length) continue;
                        Undo.RegisterCompleteObjectUndo(c, "Offset merged layer control");
                        c.layer += offset;
                        EditorUtility.SetDirty(c);
                    }
                    var entries = expressions ? (expressions.parameters ?? Array.Empty<Params.Parameter>()).ToList() : null;
                    foreach (var p in ps)
                    {
                        string name = mapping[p.name];
                        ControllerEditor.AddParameterStrict(copy, p, name);
                        // VRChat drives its built-in parameters without an expression entry.
                        if (!expressions || p.type == AnimatorControllerParameterType.Trigger ||
                            AvatarVocabulary.ControllerParameters.Contains(name)) continue;
                        var type = (Params.ValueType)Enum.Parse(typeof(Params.ValueType), p.type.ToString());
                        if (entries.Any(e => e.name == name && e.valueType != type)) throw new InvalidOperationException("Expression type conflict for " + name);
                        if (!entries.Any(e => e.name == name))
                            entries.Add(new Params.Parameter { name = name, valueType = type, networkSynced = true,
                                defaultValue = p.GetDefaultValue() });
                    }
                    if (expressions)
                    {
                        Undo.RegisterCompleteObjectUndo(expressions, "Sync expressions");
                        expressions.parameters = entries.ToArray();
                        if (expressions.CalcTotalCost() > EditorUtils.MaxParameterCost) throw new InvalidOperationException("Expression budget exceeded.");
                        EditorUtility.SetDirty(expressions);
                    }
                    if (!inPlace) AssetDatabase.SaveAssetIfDirty(copy);
                });
                return copy;
            }
            catch { if (!inPlace) AssetDatabase.DeleteAsset(path); throw; }
        }

        internal static bool Viewpoint(Avatar a, Transform left, Transform right)
        {
            if (!left || !right) return false;
            RequireOpenForEdit(new[] { a });
            Undo.RecordObject(a, "Set viewpoint");
            // ViewPosition is in metres, so the root's scale stays in. Its rotation in the scene does not.
            a.ViewPosition = Quaternion.Inverse(a.transform.rotation) *
                ((left.position + right.position) * .5f - a.transform.position);
            EditorUtility.SetDirty(a);
            return true;
        }

        internal static int Visemes(Avatar a, bool apply)
        {
            var tokens = new[] { "sil","pp","ff","th","dd","kk","ch","ss","nn","rr","aa","e","ih","oh","ou" };
            var best = 0;
            SkinnedMeshRenderer renderer = null;
            string[] matches = null;
            foreach (var r in a.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(r => r.sharedMesh))
            {
                var shapes = Enumerable.Range(0, r.sharedMesh.blendShapeCount).Select(r.sharedMesh.GetBlendShapeName).ToArray();
                var names = tokens.Select(t => shapes.FirstOrDefault(n => new[] { "vrc.v_", "vrc_v_", "viseme_", "v_" }
                    .Any(prefix => n.EndsWith(prefix + t, StringComparison.OrdinalIgnoreCase)))).ToArray();
                int score = names.Count(n => n != null);
                if (score > best) { best = score; renderer = r; matches = names; }
            }
            if (apply && best == tokens.Length)
            {
                RequireOpenForEdit(new[] { a });
                Undo.RecordObject(a, "Assign visemes");
                a.VisemeSkinnedMesh = renderer;
                a.VisemeBlendShapes = matches;
                a.lipSync = VRC.SDKBase.VRC_AvatarDescriptor.LipSyncStyle.VisemeBlendShape;
                EditorUtility.SetDirty(a);
            }
            return best;
        }

        void OnGUI()
        {
            EditorGUI.BeginChangeCheck();
            avatar = (Avatar)EditorGUILayout.ObjectField("Avatar", avatar, typeof(Avatar), true);
            if (EditorGUI.EndChangeCheck()) { links.Clear(); status = ""; }
            tab = GUILayout.Toolbar(tab, new[] { "Rename", "Merge", "Layers", "Descriptor" });
            if (!string.IsNullOrEmpty(status)) EditorGUILayout.HelpBox(status, MessageType.Info);
            if (!avatar && tab != 1) return;
            scroll = EditorGUILayout.BeginScrollView(scroll);
            try
            {
                if (tab == 0)
                {
                    oldName = EditorGUILayout.TextField("Current", oldName);
                    newName = EditorGUILayout.TextField("Replacement", newName);
                    if (!string.IsNullOrWhiteSpace(oldName))
                    {
                        foreach (var ctrl in Controllers(avatar)) GUILayout.Label(ctrl.name + " • playable controller");
                        var references = References(avatar).ToArray();
                        if (references.Any(r => GeneratedSuffixes(r).Length > 0 && EditReferences(r, oldName, null) > 0))
                            EditorGUILayout.HelpBox("This also updates the generated PhysBone and raycast parameter names.", MessageType.Info);
                        foreach (var r in references)
                        {
                            int count = EditReferences(r, oldName, null);
                            if (count > 0) GUILayout.Label($"{r.name} • {r.GetType().Name} ({count})");
                        }
                    }
                    if (GUILayout.Button("Rename across avatar") && EditorUtility.DisplayDialog("Rename parameter",
                        "This edits shared controllers, menus, expressions and components. Other avatars may use these assets.", "Rename", "Cancel"))
                    { Rename(avatar, oldName, newName); status = "Renamed " + oldName; }
                }
                else if (tab == 1)
                {
                    EditorGUI.BeginChangeCheck();
                    source = (AnimatorController)EditorGUILayout.ObjectField("Source", source, typeof(AnimatorController), false);
                    destination = (AnimatorController)EditorGUILayout.ObjectField("Destination", destination, typeof(AnimatorController), false);
                    if (EditorGUI.EndChangeCheck()) names.Clear();
                    if (!source || !destination) return;
                    playable = (VRC.SDKBase.VRC_AnimatorLayerControl.BlendableLayer)EditorGUILayout.EnumPopup("Merged playable", playable);
                    foreach (var p in source.parameters)
                    {
                        if (!names.ContainsKey(p.name)) names[p.name] = p.name;
                        var existing = destination.parameters.FirstOrDefault(v => v.name == names[p.name]);
                        names[p.name] = EditorGUILayout.TextField(p.name + (existing == null ? "" : existing.type == p.type ? " (shared)" : " (conflict)"), names[p.name]);
                    }
                    using (new EditorGUI.DisabledScope(!avatar || !avatar.expressionParameters))
                        sync = EditorGUILayout.ToggleLeft("Add non-trigger parameters to the avatar expression asset", sync);
                    if (!avatar || !avatar.expressionParameters) sync = false;
                    if (GUILayout.Button("Merge into a new copy"))
                    {
                        string path = EditorUtility.SaveFilePanelInProject("Merged copy", destination.name + " merged", "controller", "Choose a new file");
                        if (path.Length > 0) { Selection.activeObject = Merge(source, destination, names, sync ? avatar.expressionParameters : null, path, playable); status = path; }
                    }
                    using (new EditorGUI.DisabledScope(source == destination))
                        if (GUILayout.Button("Merge into current destination…") &&
                            EditorUtility.DisplayDialog("Merge controller layers",
                                $"Append {source.layers.Length} layers to {AssetDatabase.GetAssetPath(destination)}? " +
                                "This affects every avatar using that controller.", "Merge", "Cancel"))
                        {
                            Merge(source, destination, names, sync ? avatar.expressionParameters : null, null, playable, inPlace: true);
                            status = "Merged into " + destination.name;
                        }
                }
                else if (tab == 2)
                {
                    foreach (var group in Slots(avatar).GroupBy(l => l.type).Where(g => g.Count() > 1))
                        EditorGUILayout.HelpBox("Multiple controllers assigned to " + group.Key + ". Resolve this before repair.", MessageType.Warning);
                    if (GUILayout.Button("Review named layer repairs across loaded avatars…"))
                    {
                        var changes = BatchTargets(LoadedAvatars());
                        status = $"{changes.Count} unambiguous Control layer repairs";
                        if (changes.Count > 0)
                        {
                            var summary = string.Join("\n", changes.Take(12).Select(p =>
                                $"{AssetDatabase.GetAssetPath(p.Key)} / {p.Key.playable} [{p.Key.layer}] → [{p.Value}]"));
                            if (changes.Count > 12) summary += $"\n… and {changes.Count - 12} more";
                            if (EditorUtility.DisplayDialog(status, "Edits shared controller assets.\n" + summary, "Repair all", "Cancel"))
                            {
                                RepairBatch(changes);
                                links.Clear();
                                status = $"Repaired {changes.Count} layer controls. Use Undo to restore.";
                            }
                        }
                    }
                    using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
                    if (GUILayout.Button("Create repaired copies for enabled avatars…"))
                    {
                        var targets = LoadedAvatars().Where(a => a.isActiveAndEnabled &&
                            Controllers(a).Any(c => NamedTargets(a, c).Count > 0)).ToArray();
                        status = $"{targets.Length} avatars with named repairs";
                        if (targets.Length > 0 && EditorUtility.DisplayDialog(status,
                            "Assign separate controller copies to " + string.Join(", ", targets.Select(a => a.name)) +
                            "? Undo restores assignments and keeps the generated files.", "Choose folder", "Cancel"))
                        {
                            var folder = EditorUtility.OpenFolderPanel("Repaired controllers", Application.dataPath, "");
                            if (!string.IsNullOrEmpty(folder))
                            {
                                var count = RepairCopies(targets, FileUtil.GetProjectRelativePath(folder));
                                links.Clear();
                                status = $"Assigned {count} repaired copies. Save the scene to keep them.";
                            }
                        }
                    }
                    if (GUILayout.Button("Remember targets before reordering"))
                    {
                        links.Clear();
                        foreach (var ctrl in Controllers(avatar))
                            foreach (var c in Controls(avatar, ctrl))
                                if (c.layer >= 0 && c.layer < ctrl.layers.Length) links[c] = ctrl.layers[c.layer].stateMachine;
                    }
                    foreach (var ctrl in Controllers(avatar))
                    {
                        var suggested = NamedTargets(avatar, ctrl);
                        foreach (var c in Controls(avatar, ctrl))
                        {
                            int index = links.TryGetValue(c, out var machine) && machine ? Array.FindIndex(ctrl.layers, l => l.stateMachine == machine) : -1;
                            GUILayout.Label($"{ctrl.name} / {c.playable} [{c.layer}] → " + (index < 0 ? "unknown" : ctrl.layers[index].name));
                            int next = EditorGUILayout.Popup("Target", c.layer, ctrl.layers.Select(l => l.name).ToArray());
                            if (next != c.layer) { SetTarget(c, next); links.Remove(c); }
                            else if (suggested.TryGetValue(c, out int match) &&
                                GUILayout.Button($"Use Control layer name → {ctrl.layers[match].name} [{match}]"))
                            {
                                SetTarget(c, match);
                                links.Remove(c);
                            }
                        }
                    }
                    if (GUILayout.Button("Repair remembered indices"))
                    {
                        var repairs = new Dictionary<VRCAnimatorLayerControl, int>();
                        foreach (var ctrl in Controllers(avatar))
                            foreach (var c in Controls(avatar, ctrl))
                                if (links.TryGetValue(c, out var m) && m)
                                {
                                    int i = Array.FindIndex(ctrl.layers, l => l.stateMachine == m);
                                    if (i >= 0 && i != c.layer && ctrl.layers.Count(l => l.stateMachine == m) == 1) repairs[c] = i;
                                }
                        // A locked control stops the repair and the shared Undo group reverts the others.
                        RepairBatch(repairs);
                    }
                }
                else
                {
                    if (GUILayout.Button("Place viewpoint between eyes"))
                    {
                        var animator = avatar.GetComponent<Animator>();
                        status = animator && animator.isHuman && Viewpoint(avatar, animator.GetBoneTransform(HumanBodyBones.LeftEye),
                            animator.GetBoneTransform(HumanBodyBones.RightEye)) ? "Viewpoint updated" : "Humanoid eye bones required";
                    }
                    if (GUILayout.Button("Assign matching visemes"))
                    {
                        int count = Visemes(avatar, true);
                        status = count == 15 ? "Assigned all visemes" : $"Matched {count}/15. Descriptor unchanged.";
                    }
                }
            }
            catch (Exception e) when (!(e is ExitGUIException)) { status = e.Message; }
            finally { EditorGUILayout.EndScrollView(); }
        }
    }
}
