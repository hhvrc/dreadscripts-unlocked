// Reconstructed from: reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/ControllerEditor.cs
//
//   ExecuteSelectedControllerAction -> ApplyControllerAction, line 10110
//   GetLayersForScope -> dissolved into ApplyControllerAction, line 10258
//   GetStateMachinesForActionScope -> dissolved into ApplyControllerAction, line 10277
//   CollectUsedParametersInLayer -> dissolved into CopySelectedLayers, line 10307
//   CollectUsedParametersInStateMachine -> dissolved into CopySelectedLayers, line 10312
//   ReplaceParameterInStateMachine -> RewriteParameters, line 10710
//   ReplaceParameterInParameterDrivers -> RewriteBehaviours, line 10825
//   RemoveParameterUsagesFromStateMachine -> dissolved into RewriteParameters, line 10883
//   AppendSuffixToLayerParameters -> dissolved into CopySelectedLayers, line 10987
//   MatchesActionSourceName -> dissolved into ApplyControllerAction, line 10232
//   ParameterMatchesActionSource -> dissolved into ApplyControllerAction, line 10244
//
// Line numbers are relative to the decompiled snapshot at the time of the port;
// the member names are the durable reference.
//
// DELIBERATE DEVIATION
// This file is a rewrite of the shipped controller actions, not a transcription. One map function
// drives replace, remove and suffix copies through RewriteParameters and RewriteBehaviours. The
// shipped code has a separate walker for each (12453, 12626, 12730).
// ApplyControllerAction adds a no-match dialog, a base layer guard, a confirmation dialog, one Undo
// group with rollback on exception, SetDirty and a repaint. The shipped method has none of these.
// Current Statemachine stays in the open machine. Shipped remove edits the states of nested machines
// too, because ForEachState recurses by default (12650, EditorUtils 3695). tests/PORT-AUDIT.md
// records the limit. The port also covers transitions between machines on remove (12668-12685).
// Shipped replace renames blend parameters in external trees in place and never renames a direct
// blend parameter (12545-12557). The port refuses external trees and renames direct parameters.
// Shipped replace touches a state parameter only while its Active flag is set (12461). The port
// maps all four always and clears the flag when the name becomes empty.
// Shipped remove leaves blend trees alone. The port maps blend parameters to an empty name in
// owned trees and throws for an external tree that uses the parameter.
// Shipped remove deletes a driver entry by name (12642). The port also maps the entry source.
// Animation clips, synced layer overrides and VRCAnimatorPlayAudio are handled only in the port.
// Replace merges onto a parameter of the same type and throws on a type mismatch. In Current Controller
// scope only a parameter that keeps its name, or one already renamed, can be merged onto. Shipped
// renames in place without checking (11897), which can leave two parameters with one name. Renamed
// parameters move to the end of the list here and keep their position there.
// In the narrower scopes the old parameters stay and the new names used by the scope are added. Shipped
// adds none (11888), which leaves the rewritten references without a parameter.
// Every slot is renamed, but only slots that Unity or the SDK reads count as used: state parameters
// with their Active flag set, blend axes and direct weights that the tree's blend type reads, the
// source of a driver entry set to Copy, and the Play Audio parameter in Parameter order. Used names
// decide what Replace and Add Required Parameters add, and what makes an external tree block an edit.
// Shipped counts states and trees the same way (12055-12163), except that it skips Direct trees. It
// passes no clip callback to ForEachMotion, which calls it anyway, so shipped Add Required Parameters
// throws at the first clip in a copied layer, before the suffix is applied. The port has no such call.
// Remove Layers With Tag: shipped removes every layer that has an Any State transition with that
// name, exit or not (11978-11980). The port uses HasTag, refuses the base layer and orders removal
// through AvatarTools.LayerRemovalOrder, as tests/PORT-AUDIT.md records. The other actions find a tag by
// name and exit only, as shipped (10198, 10267, 10292).
// Remove Parameter keeps a layer tag that had conditions. A tag is an Any State exit without a
// destination, so losing its conditions does not make it an empty route.
// Copy: names are collected while rewriting, a type mismatch throws and synced layers are relinked.
// Shipped also appends the suffix to every state machine name (12776). The port does not. The field's
// tooltip mentions parameters only. The shipped copy leaves blend tree parameters, driver sources
// and transitions between machines without the suffix (12055, 12730). The port handles them.
// Parameter window renames go through RenameDriverReferences in HarmonyPatchManager.Graph.cs instead
// of ReplaceParameterInParameterDrivers (17198).
//
// NOTES
// The tag strip is refreshed after every action. Shipped does it after the two tag actions (11971,
// 11995). Remove Tag has the shipped test and removes every match (11990).
// CopySelectedLayers, AddParameterStrict, RewriteBehaviours, SyncLeader, RewriteLayerParameters and
// RewriteParameters have no single export counterpart. AvatarTools.cs, ControllerEditor.LayerMenus.cs
// and ControllerEditor.Templates.cs also call into them. The second shipped caller of
// ReplaceParameterInStateMachine, the template import (12317), is ported in the last of these.
// The shipped caller of ExecuteSelectedControllerAction is the Apply button at 10775.
//
// Audit status: VERIFIED -- on 2026-12-28 the tag conditions were compared again after IsTagged was added.
// Before that, export 11876-12163, 12453-12818, 17198-17226 and 17629-17654 were compared with this file.
// No finding is open. This covers the ported part only: the clip,
// external tree and synced layer paths have no original. No test calls ApplyControllerAction and
// nothing was run in Unity.

using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace DreadScripts.ControllerEditor
{
    internal partial class ControllerEditor
    {
        private void ApplyControllerAction()
        {
            var source = ActiveController;
            var layers = source.layers;
            bool copy = selectedAction == ControllerAction.Copy;
            var scope = copy ? (ActionMode)copySourceScope : actionScope;
            if (selectedAction == ControllerAction.TagCurrentLayerWith) scope = ActionMode.CurrentLayer;
            if (selectedAction == ControllerAction.RemoveLayersWithTag) scope = ActionMode.LayersTaggedWith;
            bool editOverrides = scope == ActionMode.CurrentController &&
                selectedAction is ControllerAction.ReplaceParameter or ControllerAction.RemoveParameter;
            // Like the shipped actions, this also accepts a tag whose transition was unmuted.
            bool IsTagged(AnimatorControllerLayer layer) => selectedAction == ControllerAction.RemoveLayersWithTag ?
                layer.HasTag(actionFilterText) :
                layer.stateMachine.anyStateTransitions.Any(t => t && t.isExit && t.name == actionFilterText);
            var chosen = layers.Where(l => (l.stateMachine || (editOverrides && SyncLeader(layers, l))) && (scope == ActionMode.CurrentController ||
                (scope == ActionMode.LayersTaggedWith ? IsTagged(l) : l.stateMachine == RootStateMachine))).ToArray();
            var destination = copy && copyDestination == MoveDestination.Controller ? actionTargetController : source;
            if (chosen.Length == 0 || !destination)
            {
                EditorUtility.DisplayDialog("Controller Editor", "No matching layers or destination.", "OK");
                return;
            }
            if (selectedAction == ControllerAction.RemoveLayersWithTag && chosen.Contains(layers[0]))
            {
                EditorUtility.DisplayDialog("Controller Editor", "The selection includes the base layer. Remove its tag first.", "OK");
                return;
            }
            if (!EditorUtility.DisplayDialog(selectedAction.ToString(),
                $"Apply to {chosen.Length} layer(s) in {destination.name}? Parameter removal deletes matching conditions and transitions left without conditions.",
                "Apply", "Cancel")) return;
            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            try
            {
                Undo.RegisterCompleteObjectUndo(destination, selectedAction.ToString());
                switch (selectedAction)
                {
                    case ControllerAction.Copy:
                        CopySelectedLayers(source, destination, chosen, copiedParameterSuffix, addRequiredParameters);
                        break;
                    case ControllerAction.RemoveLayersWithTag:
                        var indices = Enumerable.Range(0, layers.Length).Where(i => chosen.Contains(layers[i]));
                        foreach (int index in AvatarTools.LayerRemovalOrder(layers, indices))
                            AvatarTools.RemoveLayer(source, index);
                        break;
                    case ControllerAction.TagCurrentLayerWith:
                        if (!IsTagged(chosen[0])) chosen[0].AddTag(actionFilterText);
                        break;
                    case ControllerAction.RemoveTag:
                        foreach (var layer in chosen)
                            foreach (var tag in layer.stateMachine.anyStateTransitions.Where(t => t && t.isExit && t.name == actionSourceName))
                                layer.stateMachine.RemoveAnyStateTransition(tag);
                        break;
                    default:
                        bool remove = selectedAction == ControllerAction.RemoveParameter;
                        string Rename(string name)
                        {
                            if (string.IsNullOrEmpty(name) || (matchWholeWord ? name != actionSourceName : !name.Contains(actionSourceName))) return name;
                            return remove ? "" : name.Replace(actionSourceName, actionReplacementName);
                        }
                        var originals = source.parameters;
                        var animated = originals.Select(p => p.name).ToHashSet();
                        var used = new HashSet<string>();
                        if (scope == ActionMode.CurrentStatemachine)
                            RewriteParameters(ActiveStateMachine, Rename, animated: animated, recurse: false, removeEmptyRoutes: remove, used: used);
                        else
                        {
                            RewriteLayerParameters(layers, chosen, Rename, animated, removeEmptyRoutes: remove, used: used);
                            source.layers = layers;
                        }
                        // A narrower scope keeps the old names for the rest of the controller. Otherwise a
                        // name that is itself renamed is not taken: A and AA can become AA and AAAA.
                        bool whole = scope == ActionMode.CurrentController;
                        var parameters = originals.Where(p => !whole || Rename(p.name) == p.name).ToList();
                        if (!remove)
                            foreach (var parameter in originals)
                            {
                                string name = Rename(parameter.name);
                                if (name == parameter.name || (!whole && !used.Contains(parameter.name))) continue;
                                var existing = parameters.Find(p => p.name == name);
                                if (existing != null)
                                {
                                    if (existing.type != parameter.type)
                                        throw new InvalidOperationException($"Parameter type conflict for {name}");
                                    continue;
                                }
                                var replacement = parameter.Clone();
                                replacement.name = name;
                                parameters.Add(replacement);
                            }
                        source.parameters = parameters.ToArray();
                        break;
                }
                EditorUtility.SetDirty(destination);
                Undo.CollapseUndoOperations(group);
            }
            catch (Exception error)
            {
                Undo.RevertAllDownToGroup(group);
                Debug.LogException(error);
            }
            RefreshParameterNames();
            RefreshExitTransitionNames();
            Repaint();
        }

        internal static void CopySelectedLayers(AnimatorController source, AnimatorController destination,
            AnimatorControllerLayer[] layers, string suffix, bool addParameters, IDictionary<string,string> mapping = null,
            TemplateMotions template = null)
        {
            var required = new HashSet<string>();
            string Map(string name)
            {
                if (string.IsNullOrEmpty(name)) return name;
                if (mapping != null && mapping.TryGetValue(name, out var mapped)) return mapped;
                return Common.AvatarVocabulary.ControllerParameters.Contains(name) ? name : name + suffix;
            }
            int start = destination.layers.Length;
            var original = source.layers;
            var parameters = source.parameters;
            var animated = parameters.Select(p => p.name).ToHashSet();
            var states = new Dictionary<AnimatorState, AnimatorState>();
            var copies = new List<AnimatorControllerLayer>();
            foreach (var layer in layers)
            {
                var sync = layer.syncedLayerIndex;
                if (sync >= original.Length)
                    throw new InvalidOperationException("The synced layer source no longer exists.");
                var leader = sync < 0 ? null : original[sync].stateMachine;
                // Capture creation after rewiring. Unity otherwise recreates the source
                // graph on Redo. Register partial clones too so rollback removes them.
                var created = new List<UnityEngine.Object>();
                try
                {
                    var clone = EditorUtils.CopyLayer(layer, destination,
                        cloneSharedTrees: template == null && (mapping != null || !string.IsNullOrEmpty(suffix)), created: created,
                        copiedStates: states, syncRoot: leader);
                    copies.Add(clone);
                    RewriteParameters(clone.stateMachine, Map, mapping == null && string.IsNullOrEmpty(suffix),
                        animated, template, clone, leader, used: required);
                }
                finally
                {
                    foreach (var item in created) Undo.RegisterCreatedObjectUndo(item, "Copy Layer");
                }
            }
            var result = destination.layers;
            for (int i = 0; i < layers.Length; i++)
            {
                int sync = layers[i].syncedLayerIndex;
                if (sync < 0) continue;
                int match = Array.FindIndex(layers, l => l.stateMachine == original[sync].stateMachine);
                if (match < 0 && source != destination)
                    throw new InvalidOperationException("Include the source layer of each synced layer.");
                var follower = result[start + i];
                follower.syncedLayerIndex = match < 0 ? sync : start + match;
                original[sync].stateMachine.ForEachState(state =>
                {
                    var key = match < 0 ? state : states[state];
                    var motion = copies[i].GetOverrideMotion(state);
                    if (motion) follower.SetOverrideMotion(key, motion);
                    var behaviours = copies[i].GetOverrideBehaviours(state);
                    if (behaviours != null) follower.SetOverrideBehaviours(key, behaviours);
                });
            }
            // On Redo Unity must restore the new states and behaviours before resolving
            // the layer references, otherwise it silently clears syncedLayerIndex.
            if (layers.Any(layer => layer.syncedLayerIndex >= 0))
                Undo.RegisterCompleteObjectUndo(destination, "Link synced layers");
            destination.layers = result;
            if (!addParameters) return;
            foreach (var p in parameters.Where(p => required.Contains(p.name)))
                AddParameterStrict(destination, p, Map(p.name));
        }

        internal static void AddParameterStrict(AnimatorController destination, AnimatorControllerParameter parameter, string name)
        {
            var existing = destination.parameters.FirstOrDefault(p => p.name == name);
            if (existing != null)
            {
                if (existing.type != parameter.type) throw new InvalidOperationException("Parameter type conflict for " + name);
                return;
            }
            var copy = parameter.Clone();
            copy.name = name;
            destination.AddParameter(copy);
        }

        // Maps one parameter slot. A slot that is not read at runtime is renamed but does not count as used.
        private static string MapSlot(string name, bool active, Func<string, string> map, HashSet<string> used)
        {
            if (active && !string.IsNullOrEmpty(name)) used?.Add(name);
            return map(name);
        }

        internal static void RewriteBehaviours(IEnumerable<StateMachineBehaviour> behaviours, Func<string, string> map,
            HashSet<string> used = null)
        {
            foreach (var b in behaviours)
            {
                if (!b) continue;
                if (b is VRC.SDK3.Avatars.Components.VRCAnimatorPlayAudio audio)
                {
                    string mapped = MapSlot(audio.ParameterName,
                        audio.PlaybackOrder == VRC.SDKBase.VRC_AnimatorPlayAudio.Order.Parameter, map, used);
                    if (mapped != audio.ParameterName)
                    {
                        Undo.RecordObject(audio, "Rename Play Audio parameter");
                        audio.ParameterName = mapped;
                        EditorUtility.SetDirty(audio);
                    }
                }
                if (b.GetType() != AnimatorTypeCache.ParameterDriverType) continue;
                using var so = new SerializedObject(b);
                var list = so.FindProperty("parameters");
                if (list == null) continue;
                for (int i = list.arraySize - 1; i >= 0; i--)
                {
                    var row = list.GetArrayElementAtIndex(i);
                    var name = row.FindPropertyRelative("name");
                    var source = row.FindPropertyRelative("source");
                    if (name == null) continue;
                    string previous = name.stringValue;
                    name.stringValue = MapSlot(previous, true, map, used);
                    if (source != null) source.stringValue = MapSlot(source.stringValue,
                        row.FindPropertyRelative("type")?.enumValueIndex == (int)VRC.SDKBase.VRC_AvatarParameterDriver.ChangeType.Copy, map, used);
                    if (!string.IsNullOrEmpty(previous) && name.stringValue == "") list.DeleteArrayElementAtIndex(i);
                }
                if (so.hasModifiedProperties) so.ApplyModifiedProperties();
            }
        }

        internal static AnimatorStateMachine SyncLeader(AnimatorControllerLayer[] layers, AnimatorControllerLayer layer)
        {
            int index = layer.syncedLayerIndex;
            return index >= 0 && index < layers.Length ? layers[index].stateMachine : null;
        }

        internal static void RewriteLayerParameters(AnimatorControllerLayer[] layers,
            IEnumerable<AnimatorControllerLayer> selected, Func<string, string> map, HashSet<string> animated,
            bool removeEmptyRoutes = false, HashSet<string> used = null)
        {
            var visitedTrees = new HashSet<BlendTree>();
            var clips = new Dictionary<AnimationClip, AnimationClip>();
            foreach (var layer in selected)
            {
                var leader = SyncLeader(layers, layer);
                RewriteParameters(layer.stateMachine, map, animated: animated, follower: layer,
                    leader: leader, visitedTrees: visitedTrees, rewrittenClips: clips, removeEmptyRoutes: removeEmptyRoutes,
                    used: used);
            }
        }

        internal static void RewriteParameters(AnimatorStateMachine root, Func<string, string> map, bool collectOnly = false,
            HashSet<string> animated = null, TemplateMotions template = null,
            AnimatorControllerLayer follower = null, AnimatorStateMachine leader = null, HashSet<BlendTree> visitedTrees = null,
            Dictionary<AnimationClip, AnimationClip> rewrittenClips = null, bool recurse = true, bool removeEmptyRoutes = false,
            HashSet<string> used = null)
        {
            if (!root && !leader) return;
            var owner = root ? root : leader;
            var copies = template?.clips ?? rewrittenClips ?? new Dictionary<AnimationClip, AnimationClip>();
            var seen = visitedTrees ?? new HashSet<BlendTree>();
            Motion Visit(Motion motion, bool external = false)
            {
                if (motion is AnimationClip clip && animated != null)
                {
                    if (copies.TryGetValue(clip, out var existing) && !external) return existing;
                    var bindings = AnimationUtility.GetCurveBindings(clip);
                    var changes = bindings.Where(b => b.type == typeof(Animator) && b.path == "" && animated.Contains(b.propertyName))
                        .Select(b => (binding: b, target: MapSlot(b.propertyName, true, map, used))).Where(c => c.binding.propertyName != c.target).ToArray();
                    if (changes.Length == 0 && (template == null ||
                        !clip.name.StartsWith("T_", StringComparison.Ordinal))) return clip;
                    if (external || collectOnly)
                        throw new InvalidOperationException("An external blend tree uses animated parameters. Make a local copy first.");
                    var names = bindings.Where(b => b.type == typeof(Animator) && b.path == "" &&
                        !changes.Any(c => c.binding.Equals(b))).Select(b => b.propertyName).ToHashSet();
                    if (changes.Any(c => !string.IsNullOrEmpty(c.target) && !names.Add(c.target)))
                        throw new InvalidOperationException("Animated parameter collision in " + clip.name);
                    var local = UnityEngine.Object.Instantiate(clip);
                    local.name = template == null ? clip.name + " (parameters)" : clip.name;
                    if (template == null) AssetDatabase.AddObjectToAsset(local, owner);

                    foreach (var change in changes) AnimationUtility.SetEditorCurve(local, change.binding, null);
                    foreach (var change in changes)
                    {
                        if (string.IsNullOrEmpty(change.target)) continue;
                        var binding = change.binding;
                        binding.propertyName = change.target;
                        AnimationUtility.SetEditorCurve(local, binding, AnimationUtility.GetEditorCurve(clip, change.binding));
                    }
                    if (template != null) template.Store(clip, local);
                    else Undo.RegisterCreatedObjectUndo(local, "Copy animated parameters");
                    copies.Add(clip, local);
                    return local;
                }
                if (!(motion is BlendTree tree)) return motion;
                if (template != null && AssetDatabase.GetAssetPath(tree) != AssetDatabase.GetAssetPath(owner))
                    return template.ResolveTree(tree, map, child => Visit(child));
                if (!seen.Add(tree)) return motion;
                // A tree keeps values for the axes and weights that its current blend type ignores.
                bool direct = tree.blendType == BlendTreeType.Direct;
                bool planar = !direct && tree.blendType != BlendTreeType.Simple1D;
                if (collectOnly || external || AssetDatabase.GetAssetPath(tree) != AssetDatabase.GetAssetPath(owner))
                {
                    var names = direct ? tree.children.Select(c => c.directBlendParameter) :
                        planar ? new[] { tree.blendParameter, tree.blendParameterY } : new[] { tree.blendParameter };
                    foreach (var name in names)
                        if (MapSlot(name, true, map, used) != name)
                            throw new InvalidOperationException("This operation would edit an external blend tree. Make a local copy first.");
                    foreach (var child in tree.children) Visit(child.motion, true);
                    return tree;
                }
                Undo.RegisterCompleteObjectUndo(tree, "Edit blend parameters");
                tree.blendParameter = MapSlot(tree.blendParameter, !direct, map, used);
                tree.blendParameterY = MapSlot(tree.blendParameterY, planar, map, used);
                var children = tree.children;
                for (int i = 0; i < children.Length; i++)
                {
                    children[i].directBlendParameter = MapSlot(children[i].directBlendParameter, direct, map, used);
                    children[i].motion = Visit(children[i].motion);
                }
                tree.children = children;
                return tree;
            }
            if (leader)
                leader.ForEachState(state =>
                {
                    var motion = follower.GetOverrideMotion(state);
                    if (motion) follower.SetOverrideMotion(state, Visit(motion));
                    var behaviours = follower.GetOverrideBehaviours(state);
                    if (behaviours != null) RewriteBehaviours(behaviours, map, used);
                });
            if (!root) return;
            root.ForEachStateMachine(machine =>
            {
                RewriteBehaviours(machine.behaviours, map, used);
                foreach (var child in machine.states)
                {
                    var state = child.state;
                    Undo.RegisterCompleteObjectUndo(state, "Edit state parameters");
                    state.speedParameter = MapSlot(state.speedParameter, state.speedParameterActive, map, used);
                    state.timeParameter = MapSlot(state.timeParameter, state.timeParameterActive, map, used);
                    state.mirrorParameter = MapSlot(state.mirrorParameter, state.mirrorParameterActive, map, used);
                    state.cycleOffsetParameter = MapSlot(state.cycleOffsetParameter, state.cycleOffsetParameterActive, map, used);
                    if (string.IsNullOrEmpty(state.speedParameter)) state.speedParameterActive = false;
                    if (string.IsNullOrEmpty(state.timeParameter)) state.timeParameterActive = false;
                    if (string.IsNullOrEmpty(state.mirrorParameter)) state.mirrorParameterActive = false;
                    if (string.IsNullOrEmpty(state.cycleOffsetParameter)) state.cycleOffsetParameterActive = false;
                    RewriteBehaviours(state.behaviours, map, used);
                    var replacement = Visit(state.motion);
                    if (replacement != state.motion) state.motion = replacement;
                }
            }, recurse);
            root.ForEachTransition(item =>
            {
                var transition = item.transition;
                var conditions = transition.conditions;
                bool removed = false;
                for (int i = 0; i < conditions.Length; i++)
                {
                    string previous = conditions[i].parameter;
                    conditions[i].parameter = MapSlot(previous, true, map, used);
                    removed |= !string.IsNullOrEmpty(previous) && string.IsNullOrEmpty(conditions[i].parameter);
                }
                var remaining = conditions.Where(c => !string.IsNullOrEmpty(c.parameter)).ToArray();
                bool tag = item.sourceType == AnimatorStateTransitionSet.TransitionSourceType.AnyTransition && IsLayerTag(transition);
                if (removeEmptyRoutes && removed && remaining.Length == 0 && !tag)
                {
                    UnityEngine.Object owner = item.sourceState ? (UnityEngine.Object)item.sourceState :
                        item.parentStateMachine ? item.parentStateMachine : item.sourceStateMachine;
                    Undo.RegisterCompleteObjectUndo(owner, "Remove empty transition");
                    item.Remove();
                    return;
                }
                Undo.RegisterCompleteObjectUndo(transition, "Edit conditions");
                transition.conditions = remaining;
            }, recurse);
        }
    }
}
