// Reconstructed from: reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/ControllerEditor.cs
// Audit status: UNAUDITED

using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using Mode = UnityEditor.Animations.AnimatorConditionMode;
using Kind = UnityEngine.AnimatorControllerParameterType;
using Object = UnityEngine.Object;

namespace DreadScripts.ControllerEditor
{
    internal partial class ControllerEditor
    {
        internal static void ParameterMenu(AnimatorController controller, string name, GenericMenu.MenuFunction delete = null)
        {
            if (!controller) return;
            var parameter = controller.parameters.FirstOrDefault(p => p.name == name);
            if (parameter == null) return;
            var menu = new GenericMenu();
            if (delete != null)
            {
                menu.AddItem(new GUIContent("Delete"), false, delete);
            }
            if (parameter.type == Kind.Float)
            {
                var window = ActiveAnimationWindow();
                var clip = window ? window.animationClip : null;
                var label = new GUIContent("Animate");
                if (ClipBindingEditor.CanEdit(clip) &&
                    AnimationUtility.GetEditorCurve(clip, ParameterBinding(name)) == null)
                    menu.AddItem(label, false, () =>
                    {
                        if (!window || !clip || window.animationClip != clip ||
                            !controller || !controller.parameters.Any(p => p.name == name && p.type == Kind.Float)) return;
                        AnimateParameter(clip, parameter);
                        window.Repaint();
                    });
                else menu.AddDisabledItem(label);
            }
            if (menu.GetItemCount() > 0) menu.AddSeparator("");
            foreach (Kind type in new[] { Kind.Bool, Kind.Int, Kind.Float, Kind.Trigger })
            {
                var label = new GUIContent("Convert/" + type);
                if (parameter.type == type) menu.AddDisabledItem(label, true);
                else menu.AddItem(label, false, () =>
                {
                    if (!controller || !controller.parameters.Any(p => p.name == name && p.type == parameter.type)) return;
                    if (parameter.type == Kind.Float && FloatUsage(controller, name) is string usage &&
                        !EditorUtility.DisplayDialog("Float parameter in use",
                            $"Converting {name} can break playback in [{usage}].", "Continue", "Cancel")) return;
                    if (EditorSettings.Instance.warnParameterConversion)
                    {
                        int choice = EditorUtility.DisplayDialogComplex("Convert parameter",
                            $"Convert {name} to {type}? Numeric thresholds may lose precision. Check drivers and expression parameters separately. You can undo this conversion.",
                            "Continue", "Always Continue", "Cancel");
                        if (choice == 2) return;
                        if (choice == 1) EditorSettings.Instance.warnParameterConversion.value = false;
                    }
                    ConvertParameter(controller, name, type, true);
                    if (ActiveController == controller) RefreshParameterNames();
                });
            }
            menu.ShowAsContext();
        }

        private static EditorCurveBinding ParameterBinding(string name) =>
            EditorCurveBinding.FloatCurve("", typeof(Animator), name);

        internal static void AnimateParameter(AnimationClip clip, AnimatorControllerParameter parameter)
        {
            if (!ClipBindingEditor.CanEdit(clip) || parameter == null || parameter.type != Kind.Float) return;
            var binding = ParameterBinding(parameter.name);
            if (AnimationUtility.GetEditorCurve(clip, binding) != null) return;
            Undo.RecordObject(clip, "Animate parameter");
            AnimationUtility.SetEditorCurve(clip, binding, AnimationCurve.Constant(0,
                Mathf.Max(clip.length, 1f / Mathf.Max(1, clip.frameRate)), parameter.defaultFloat));
        }

        // A tree keeps serialized values for inactive axes when its blend type changes.
        // Only warn for fields that actually drive playback.
        internal static string FloatUsage(AnimatorController controller, string name)
        {
            var visited = new HashSet<BlendTree>();
            bool UsesTree(Motion motion)
            {
                if (!(motion is BlendTree tree) || !tree || !visited.Add(tree)) return false;
                bool direct = tree.blendType == BlendTreeType.Direct;
                if (!direct && (tree.blendParameter == name ||
                    tree.blendType != BlendTreeType.Simple1D && tree.blendParameterY == name)) return true;
                foreach (var child in tree.children)
                    if ((direct && child.directBlendParameter == name) || UsesTree(child.motion)) return true;
                return false;
            }

            var layers = controller.layers;
            foreach (var layer in layers)
            {
                int sync = layer.syncedLayerIndex;
                if (sync >= layers.Length) continue;
                var machine = sync >= 0 ? layers[sync].stateMachine : layer.stateMachine;
                if (!machine) continue;
                string usage = null;
                if (machine.AnyState(state =>
                {
                    if (!state) return false;
                    var motion = sync >= 0 ? layer.GetOverrideMotion(state) : state.motion;
                    if (!(state.speedParameterActive && state.speedParameter == name ||
                          state.timeParameterActive && state.timeParameter == name ||
                          state.cycleOffsetParameterActive && state.cycleOffsetParameter == name ||
                          UsesTree(motion))) return false;
                    usage = layer.name + " -> " + state.name;
                    return true;
                })) return usage;
            }
            return null;
        }

        // A narrow pair of strict bounds can contain exactly one integer.
        private static AnimatorCondition[] RestoreEqualities(AnimatorCondition[] conditions, string name)
        {
            var rules = conditions.ToList();
            for (int i = 0; i < rules.Count; i++)
            {
                var a = rules[i];
                if (a.parameter != name || (a.mode != Mode.Less && a.mode != Mode.Greater)) continue;
                for (int j = i + 1; j < rules.Count; j++)
                {
                    var b = rules[j];
                    if (b.parameter != name || b.mode != (a.mode == Mode.Less ? Mode.Greater : Mode.Less)) continue;
                    float lower = a.mode == Mode.Greater ? a.threshold : b.threshold;
                    float upper = a.mode == Mode.Less ? a.threshold : b.threshold;
                    float integer = Mathf.Floor(lower) + 1;
                    if (upper - lower > .9f || integer >= upper) continue;
                    a.mode = Mode.Equals;
                    a.threshold = integer;
                    rules[i] = a;
                    rules.RemoveAt(j);
                    break;
                }
            }
            return rules.ToArray();
        }

        private static bool SameTransitionSettings(AnimatorTransitionBase left, AnimatorTransitionBase right)
        {
            if (!right || right == left || left.GetType() != right.GetType()) return false;
            using var a = new SerializedObject(left);
            using var b = new SerializedObject(right);
            using var field = a.GetIterator();
            for (bool enter = true; field.Next(enter); enter = false)
            {
                // Unity can reset hide flags when it recreates a split edge on Redo.
                // They affect editor visibility, not the transition's behavior.
                if (field.name == "m_Conditions" || field.name == "m_ObjectHideFlags") continue;
                using var other = b.FindProperty(field.propertyPath);
                if (other == null || !SerializedProperty.DataEquals(field, other)) return false;
            }
            return true;
        }

        // Reassemble only a complete run of adjacent intervals. Crossing another
        // transition would change its priority, even if the two outer edges match.
        private static int RejoinIntervals<T>(T[] edges, int start, string name, ref AnimatorCondition[] conditions)
            where T : AnimatorTransitionBase
        {
            int prefix = conditions.Length - 1;
            var upper = conditions[prefix];
            if (upper.parameter != name || upper.mode != Mode.Less) return start;
            var restored = conditions.Take(prefix).ToList();
            for (int i = start + 1; i < edges.Length; i++)
            {
                if (!edges[i]) break;
                var next = edges[i].conditions;
                if (next.Length < prefix + 1 || next.Length > prefix + 2) break;
                var lower = next[prefix];
                if (lower.parameter != name || lower.mode != Mode.Greater) break;
                float gap = lower.threshold - upper.threshold;
                float excluded = Mathf.Round((upper.threshold + lower.threshold) * .5f);
                if (gap < 0 || gap > .032f || excluded < upper.threshold || excluded > lower.threshold ||
                    !conditions.Take(prefix).SequenceEqual(next.Take(prefix)) ||
                    !SameTransitionSettings(edges[start], edges[i])) break;
                restored.Add(new AnimatorCondition { parameter = name, mode = Mode.NotEqual, threshold = excluded });
                if (next.Length == prefix + 1)
                {
                    conditions = restored.ToArray();
                    return i;
                }
                upper = next[prefix + 1];
                if (upper.parameter != name || upper.mode != Mode.Less || upper.threshold <= lower.threshold) break;
            }
            return start;
        }

        internal static void ConvertParameter(AnimatorController controller, string name, Kind type, bool showProgress = false)
        {
            var parameters = controller.parameters;
            var p = parameters.Single(v => v.name == name);
            if (p.type == type) return;
            bool restoreInteger = p.type == Kind.Float && type == Kind.Int;
            float value = p.type == Kind.Float ? p.defaultFloat : p.type == Kind.Int ? p.defaultInt : p.defaultBool ? 1 : 0;
            try
            {
                Common.UndoGroup.Run(ApplyConversion);
            }
            finally
            {
                if (showProgress) EditorUtility.ClearProgressBar();
            }

            void ApplyConversion()
            {
                Undo.RegisterCompleteObjectUndo(controller, "Convert parameter");
                p.type = type;
                p.defaultFloat = value;
                p.defaultInt = Mathf.RoundToInt(value);
                p.defaultBool = type != Kind.Trigger && value > .5f;
                controller.parameters = parameters;
                var seen = new HashSet<AnimatorStateMachine>();
                var layers = controller.layers;
                for (int i = 0; i < layers.Length; i++)
                {
                    var layer = layers[i];
                    if (showProgress)
                        EditorUtility.DisplayProgressBar("Converting Parameter", $"{layer.name} ({i + 1}/{layers.Length})",
                            (i + 1f) / layers.Length);
                    if (!layer.stateMachine) continue;
                    layer.stateMachine.ForEachStateMachine(machine =>
                    {
                        if (!seen.Add(machine)) return;
                        Rewrite(machine, machine.entryTransitions, t => machine.entryTransitions = t);
                        Rewrite(machine, machine.anyStateTransitions, t => machine.anyStateTransitions = t);
                        foreach (var child in machine.stateMachines)
                            Rewrite(machine, machine.GetStateMachineTransitions(child.stateMachine),
                                t => machine.SetStateMachineTransitions(child.stateMachine, t));
                        foreach (var child in machine.states)
                            Rewrite(child.state, child.state.transitions, t => child.state.transitions = t);
                    });
                }
                EditorUtility.SetDirty(controller);
            }

            void Rewrite<T>(Object owner, T[] edges, Action<T[]> assign) where T : AnimatorTransitionBase
            {
                var result = new List<T>();
                var joined = new List<T>();
                for (int index = 0; index < edges.Length; index++)
                {
                    var edge = edges[index];
                    if (!edge) { result.Add(edge); continue; }
                    var conditions = edge.conditions;
                    if (!conditions.Any(c => c.parameter == name)) { result.Add(edge); continue; }
                    if (restoreInteger)
                    {
                        int end = RejoinIntervals(edges, index, name, ref conditions);
                        while (index < end) joined.Add(edges[++index]);
                        conditions = RestoreEqualities(conditions, name);
                    }
                    var rules = conditions.Where(c => c.parameter != name).ToList();
                    var excluded = new SortedSet<float>();
                    AnimatorCondition Rule(Mode mode, float threshold) =>
                        new AnimatorCondition { parameter = name, mode = mode, threshold = threshold };
                    const float tolerance = .008f;
                    foreach (var c in conditions.Where(c => c.parameter == name))
                    {
                        var mode = c.mode;
                        float n = c.threshold;
                        if (mode == Mode.If || mode == Mode.IfNot)
                        {
                            n = mode == Mode.If ? 1 : 0;
                            mode = Mode.Equals;
                            if (type == Kind.Float)
                            {
                                rules.Add(n == 1 ? Rule(Mode.Greater, 1 - tolerance) : Rule(Mode.Less, tolerance));
                                continue;
                            }
                        }
                        if (type == Kind.Trigger || type == Kind.Bool)
                        {
                            bool high = mode == Mode.Equals ? n >= 1 : mode == Mode.NotEqual ? n != 1 :
                                n > 1 || n >= 0 && mode == Mode.Greater;
                            rules.Add(Rule(type == Kind.Trigger || high ? Mode.If : Mode.IfNot, 0));
                        }
                        else if (type == Kind.Int)
                            rules.Add(Rule(mode, mode == Mode.Greater ? Mathf.Floor(n) :
                                mode == Mode.Less ? Mathf.Ceil(n) : Mathf.Round(n)));
                        else if (mode == Mode.NotEqual) excluded.Add(n);
                        else if (mode == Mode.Equals)
                        {
                            rules.Add(Rule(Mode.Greater, n - tolerance));
                            rules.Add(Rule(Mode.Less, n + tolerance));
                        }
                        else rules.Add(c);
                    }
                    // Each excluded value splits the ordered number line into one more interval.
                    Undo.RegisterCompleteObjectUndo(edge, "Convert conditions");
                    float? lower = null;
                    foreach (float? upper in excluded.Cast<float?>().Concat(new float?[] { null }))
                    {
                        var current = edge;
                        if (lower.HasValue)
                        {
                            current = Object.Instantiate(edge);
                            current.name = edge.name;
                            if (AssetDatabase.Contains(controller)) AssetDatabase.AddObjectToAsset(current, controller);
                            current.hideFlags = edge.hideFlags;
                            Undo.RegisterCreatedObjectUndo(current, "Split transition");
                        }
                        var conditionsForInterval = new List<AnimatorCondition>(rules);
                        if (lower.HasValue) conditionsForInterval.Add(Rule(Mode.Greater, lower.Value + tolerance));
                        if (upper.HasValue) conditionsForInterval.Add(Rule(Mode.Less, upper.Value - tolerance));
                        current.conditions = conditionsForInterval.ToArray();
                        EditorUtility.SetDirty(current);
                        result.Add(current);
                        lower = upper;
                    }
                }
                if (result.Count == edges.Length) return;
                Undo.RegisterCompleteObjectUndo(owner, "Convert transitions");
                assign(result.ToArray());
                foreach (var obsolete in joined)
                    if (obsolete && !result.Contains(obsolete) && AssetDatabase.IsSubAsset(obsolete) &&
                        AssetDatabase.GetAssetPath(obsolete) == AssetDatabase.GetAssetPath(controller))
                        Undo.DestroyObjectImmediate(obsolete);
                EditorUtility.SetDirty(owner);
            }
        }
    }
}
