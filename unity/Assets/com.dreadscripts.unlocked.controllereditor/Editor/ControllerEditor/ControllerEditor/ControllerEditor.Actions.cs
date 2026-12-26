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
            var chosen = layers.Where(l => l.stateMachine && (scope == ActionMode.CurrentController ||
                (scope == ActionMode.LayersTaggedWith ? l.HasTag(actionFilterText) : l.stateMachine == RootStateMachine))).ToArray();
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
                $"Apply to {chosen.Length} layer(s) in {destination.name}? Parameter removal also removes matching transition conditions.",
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
                        for (int i = layers.Length - 1; i > 0; i--)
                            if (chosen.Contains(layers[i])) AvatarTools.RemoveLayer(source, i);
                        break;
                    case ControllerAction.TagCurrentLayerWith:
                        chosen[0].AddTag(actionFilterText);
                        break;
                    case ControllerAction.RemoveTag:
                        foreach (var layer in chosen)
                            if (layer.HasTag(actionSourceName)) layer.RemoveTag(actionSourceName);
                        break;
                    default:
                        bool remove = selectedAction == ControllerAction.RemoveParameter;
                        string Rename(string name)
                        {
                            if (string.IsNullOrEmpty(name) || (matchWholeWord ? name != actionSourceName : !name.Contains(actionSourceName))) return name;
                            return remove ? "" : name.Replace(actionSourceName, actionReplacementName);
                        }
                        var parameters = source.parameters.ToList();
                        foreach (var parameter in source.parameters)
                        {
                            string name = Rename(parameter.name);
                            if (name == parameter.name) continue;
                            var existing = parameters.Find(p => p.name == name);
                            if (existing != null && existing.type != parameter.type)
                                throw new InvalidOperationException($"Parameter type conflict for {name}");
                            if (scope == ActionMode.CurrentController)
                                parameters.RemoveAll(p => p.name == parameter.name);
                            if (!remove && existing == null)
                            {
                                var replacement = parameter.Clone();
                                replacement.name = name;
                                parameters.Add(replacement);
                            }
                        }
                        var animated = source.parameters.Select(p => p.name).ToHashSet();
                        foreach (var layer in chosen)
                            RewriteParameters(scope == ActionMode.CurrentStatemachine ? ActiveStateMachine : layer.stateMachine,
                                Rename, false, animated);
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
            RebuildLayerCategories();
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
                required.Add(name);
                return mapping != null && mapping.TryGetValue(name, out var mapped) ? mapped : name + suffix;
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
                        animated, template, clone, leader);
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
            {
                var copy = p.Clone();
                copy.name = Map(p.name);
                var existing = destination.parameters.FirstOrDefault(v => v.name == copy.name);
                if (existing == null) destination.AddParameter(copy);
                else if (existing.type != copy.type) throw new InvalidOperationException("Parameter type conflict for " + copy.name);
            }
        }

        internal static void RewriteParameters(AnimatorStateMachine root, Func<string, string> map, bool collectOnly = false,
            HashSet<string> animated = null, TemplateMotions template = null,
            AnimatorControllerLayer follower = null, AnimatorStateMachine leader = null)
        {
            if (!root) return;
            var copies = template?.clips ?? new Dictionary<AnimationClip, AnimationClip>();
            var seen = new HashSet<BlendTree>();
            Motion Visit(Motion motion, bool external = false)
            {
                if (motion is AnimationClip clip && animated != null)
                {
                    if (copies.TryGetValue(clip, out var existing) && !external) return existing;
                    var bindings = AnimationUtility.GetCurveBindings(clip);
                    var changes = bindings.Where(b => b.type == typeof(Animator) && b.path == "" && animated.Contains(b.propertyName))
                        .Select(b => (binding: b, target: map(b.propertyName))).Where(c => c.binding.propertyName != c.target).ToArray();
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
                    if (template == null) AssetDatabase.AddObjectToAsset(local, root);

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
                if (template != null && AssetDatabase.GetAssetPath(tree) != AssetDatabase.GetAssetPath(root))
                    return template.ResolveTree(tree, map, child => Visit(child));
                if (!seen.Add(tree)) return motion;
                if (collectOnly || external || AssetDatabase.GetAssetPath(tree) != AssetDatabase.GetAssetPath(root))
                {
                    var names = tree.children.Select(c => c.directBlendParameter)
                        .Concat(new[] { tree.blendParameter, tree.blendParameterY });
                    foreach (var name in names)
                        if (map(name) != name)
                            throw new InvalidOperationException("This operation would edit an external blend tree. Make a local copy first.");
                    foreach (var child in tree.children) Visit(child.motion, true);
                    return tree;
                }
                Undo.RegisterCompleteObjectUndo(tree, "Edit blend parameters");
                tree.blendParameter = map(tree.blendParameter);
                tree.blendParameterY = map(tree.blendParameterY);
                var children = tree.children;
                for (int i = 0; i < children.Length; i++)
                {
                    children[i].directBlendParameter = map(children[i].directBlendParameter);
                    children[i].motion = Visit(children[i].motion);
                }
                tree.children = children;
                return tree;
            }
            void Drivers(StateMachineBehaviour[] behaviours)
            {
                foreach (var b in behaviours)
                {
                    if (b is VRC.SDK3.Avatars.Components.VRCAnimatorPlayAudio audio)
                    {
                        string mapped = map(audio.ParameterName);
                        if (mapped != audio.ParameterName)
                        {
                            Undo.RecordObject(audio, "Rename Play Audio parameter");
                            audio.ParameterName = mapped;
                            EditorUtility.SetDirty(audio);
                        }
                    }
                    if (!b || b.GetType() != AnimatorTypeCache.ParameterDriverType) continue;
                    using var so = new SerializedObject(b);
                    var list = so.FindProperty("parameters");
                    if (list == null) continue;
                    for (int i = list.arraySize - 1; i >= 0; i--)
                    {
                        var row = list.GetArrayElementAtIndex(i);
                        var name = row.FindPropertyRelative("name");
                        var source = row.FindPropertyRelative("source");
                        name.stringValue = map(name.stringValue);
                        if (source != null) source.stringValue = map(source.stringValue);
                        if (name.stringValue == "") list.DeleteArrayElementAtIndex(i);
                    }
                    so.ApplyModifiedProperties();
                }
            }
            if (leader)
                leader.ForEachState(state =>
                {
                    var motion = follower.GetOverrideMotion(state);
                    if (motion) follower.SetOverrideMotion(state, Visit(motion));
                    var behaviours = follower.GetOverrideBehaviours(state);
                    if (behaviours != null) Drivers(behaviours);
                });
            root.ForEachStateMachine(machine =>
            {
                Drivers(machine.behaviours);
                foreach (var child in machine.states)
                {
                    var state = child.state;
                    Undo.RegisterCompleteObjectUndo(state, "Edit state parameters");
                    state.speedParameter = map(state.speedParameter);
                    state.timeParameter = map(state.timeParameter);
                    state.mirrorParameter = map(state.mirrorParameter);
                    state.cycleOffsetParameter = map(state.cycleOffsetParameter);
                    if (string.IsNullOrEmpty(state.speedParameter)) state.speedParameterActive = false;
                    if (string.IsNullOrEmpty(state.timeParameter)) state.timeParameterActive = false;
                    if (string.IsNullOrEmpty(state.mirrorParameter)) state.mirrorParameterActive = false;
                    if (string.IsNullOrEmpty(state.cycleOffsetParameter)) state.cycleOffsetParameterActive = false;
                    Drivers(state.behaviours);
                    var replacement = Visit(state.motion);
                    if (replacement != state.motion) state.motion = replacement;
                }
            });
            root.ForEachTransition(item =>
            {
                var transition = item.transition;
                var conditions = transition.conditions;
                for (int i = 0; i < conditions.Length; i++)
                    conditions[i].parameter = map(conditions[i].parameter);
                Undo.RegisterCompleteObjectUndo(transition, "Edit conditions");
                transition.conditions = conditions.Where(c => !string.IsNullOrEmpty(c.parameter)).ToArray();
            });
        }
    }
}
