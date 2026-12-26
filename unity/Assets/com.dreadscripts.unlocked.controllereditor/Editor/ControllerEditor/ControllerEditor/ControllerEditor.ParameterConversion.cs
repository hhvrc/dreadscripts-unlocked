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
                menu.AddSeparator("");
            }
            foreach (Kind type in Enum.GetValues(typeof(Kind)))
            {
                var label = new GUIContent("Convert/" + type);
                if (parameter.type == type) menu.AddDisabledItem(label, true);
                else menu.AddItem(label, false, () =>
                {
                    if (EditorSettings.Instance.warnParameterConversion)
                    {
                        int choice = EditorUtility.DisplayDialogComplex("Convert parameter",
                            $"Convert {name} to {type}? Numeric thresholds may lose precision. Check drivers and expression parameters separately.",
                            "Convert", "Cancel", "Always Continue");
                        if (choice == 1) return;
                        if (choice == 2) EditorSettings.Instance.warnParameterConversion.value = false;
                    }
                    if (parameter.type == Kind.Float && NeedsFloat(controller, name) &&
                        !EditorUtility.DisplayDialog("Float parameter in use",
                            "Blend trees or state properties use this float. Converting it can break playback.", "Convert anyway", "Cancel")) return;
                    ConvertParameter(controller, name, type);
                    if (ActiveController == controller) RefreshParameterNames();
                });
            }
            if (parameter.type == Kind.Float)
            {
                var clip = Resources.FindObjectsOfTypeAll<AnimationWindow>().Select(w => w.animationClip).FirstOrDefault(c => c);
                var label = new GUIContent("Animate");
                if (clip && AssetDatabase.IsMainAsset(clip) && AssetDatabase.IsOpenForEdit(clip) &&
                    AnimationUtility.GetEditorCurve(clip, ParameterBinding(name)) == null)
                    menu.AddItem(label, false, () => AnimateParameter(clip, parameter));
                else menu.AddDisabledItem(label);
            }
            menu.ShowAsContext();
        }

        private static EditorCurveBinding ParameterBinding(string name) =>
            EditorCurveBinding.FloatCurve("", typeof(Animator), name);

        internal static void AnimateParameter(AnimationClip clip, AnimatorControllerParameter parameter)
        {
            var binding = ParameterBinding(parameter.name);
            if (AnimationUtility.GetEditorCurve(clip, binding) != null) return;
            Undo.RecordObject(clip, "Animate parameter");
            AnimationUtility.SetEditorCurve(clip, binding, AnimationCurve.Constant(0,
                Mathf.Max(clip.length, 1f / Mathf.Max(1, clip.frameRate)), parameter.defaultFloat));
        }

        private static bool NeedsFloat(AnimatorController controller, string name)
        {
            bool found = false;
            foreach (var layer in controller.layers)
                if (layer.stateMachine) layer.stateMachine.ForEachState(s =>
                    found |= s.speedParameterActive && s.speedParameter == name ||
                        s.timeParameterActive && s.timeParameter == name ||
                        s.cycleOffsetParameterActive && s.cycleOffsetParameter == name ||
                        s.motion.AnyMotion(tree => tree.blendParameter == name || tree.blendParameterY == name ||
                            tree.children.Any(c => c.directBlendParameter == name), null));
            return found;
        }

        internal static void ConvertParameter(AnimatorController controller, string name, Kind type)
        {
            var parameters = controller.parameters;
            var p = parameters.Single(v => v.name == name);
            if (p.type == type) return;
            float value = p.type == Kind.Float ? p.defaultFloat : p.type == Kind.Int ? p.defaultInt : p.defaultBool ? 1 : 0;
            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            try
            {
                Undo.RegisterCompleteObjectUndo(controller, "Convert parameter");
                p.type = type;
                p.defaultFloat = value;
                p.defaultInt = Mathf.RoundToInt(value);
                p.defaultBool = type != Kind.Trigger && value > .5f;
                controller.parameters = parameters;
                var seen = new HashSet<AnimatorStateMachine>();
                foreach (var layer in controller.layers)
                {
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
                Undo.CollapseUndoOperations(group);
            }
            catch
            {
                Undo.RevertAllDownToGroup(group);
                throw;
            }

            void Rewrite<T>(Object owner, T[] edges, Action<T[]> assign) where T : AnimatorTransitionBase
            {
                var result = new List<T>();
                foreach (var edge in edges)
                {
                    var conditions = edge.conditions;
                    if (!conditions.Any(c => c.parameter == name)) { result.Add(edge); continue; }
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
                            bool high = mode == Mode.Greater ? 1 > n : mode == Mode.Less ? 1 < n :
                                mode == Mode.Equals ? n > .5f : n <= .5f;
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
                Undo.RegisterCompleteObjectUndo(owner, "Split transitions");
                assign(result.ToArray());
                EditorUtility.SetDirty(owner);
            }
        }
    }
}
