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
        private bool graphActionsExpanded, parametersExpanded;
        private string parameterFilter = "", newParameterName = "";
        private AnimatorControllerParameterType newParameterType = AnimatorControllerParameterType.Bool;
        private AnimatorState[] sources = Array.Empty<AnimatorState>();
        private AnimatorStateTransition[] redirects = Array.Empty<AnimatorStateTransition>();
        private AnimatorStateMachine pinnedMachine;

        private void DrawGraphActions()
        {
            graphActionsExpanded = EditorGUILayout.Foldout(graphActionsExpanded, "Graph actions", true);
            if (!graphActionsExpanded) return;
            using (new GUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Find transitions...")) TransitionSearch.Open(ActiveController);
                if (GUILayout.Button("Import clips...")) ClipFolderImport.Open(ActiveController, ActiveStateMachine);
            }
            var machine = ActiveStateMachine;
            var states = machine.states.Where(c => selectedStates.Contains(c.state)).ToArray();
            int layer = Array.FindIndex(ActiveController.layers, l => l.stateMachine == RootStateMachine);
            if (layer < 0) return;
            using (new GUILayout.HorizontalScope())
            {
                using (new EditorGUI.DisabledScope(states.Length == 0))
                    if (GUILayout.Button("State actions..."))
                        StateMenu(machine, states.Select(c => c.state).ToArray());
                using (new EditorGUI.DisabledScope(machine.stateMachines.Length == 0))
                    if (GUILayout.Button("Group actions...")) GroupMenu(RootStateMachine, machine);
            }
            using (new GUILayout.HorizontalScope())
            {
                using (new EditorGUI.DisabledScope(states.Length == 0))
                    if (GUILayout.Button("Copy states"))
                        CopyStates(ActiveController, machine, states, layer);
                using (new EditorGUI.DisabledScope(!Unsupported.HasStateMachineDataInPasteboard()))
                    if (GUILayout.Button("Paste states"))
                    {
                        var position = machine.states.Length == 0 ? new Vector3(300, 100) :
                            new Vector3(300, machine.states.Max(c => c.position.y) + 80);
                        Unsupported.PasteToStateMachineFromPasteboard(machine, ActiveController, layer, position);
                    }
            }
            using (new GUILayout.HorizontalScope())
            {
                using (new EditorGUI.DisabledScope(states.Length == 0))
                    if (GUILayout.Button("Pin source states"))
                    {
                        sources = states.Select(c => c.state).ToArray();
                        redirects = Array.Empty<AnimatorStateTransition>();
                        pinnedMachine = machine;
                    }
                using (new EditorGUI.DisabledScope(selectedStateTransitions.Count == 0))
                    if (GUILayout.Button("Pin transitions"))
                    {
                        redirects = selectedStateTransitions.Where(t => t).ToArray();
                        sources = Array.Empty<AnimatorState>();
                        pinnedMachine = machine;
                    }
            }
            if (selectedStateTransitions.Count > 0 && GUILayout.Button("Create reverse transitions"))
                ReverseTransitions(machine, selectedStateTransitions.ToArray(), EditorSettings.Instance.autoReverseModes);
            if (pinnedMachine != machine) return;
            using (new GUILayout.HorizontalScope())
            {
                if (sources.Length > 0)
                {
                    using (new EditorGUI.DisabledScope(states.Length == 0))
                        if (GUILayout.Button($"Connect {sources.Length} sources to selection"))
                            ConnectStates(sources, states.Select(c => c.state).ToArray());
                }
                else
                {
                    using (new EditorGUI.DisabledScope(states.Length == 0))
                        if (GUILayout.Button("Replicate from selection"))
                            Replicate(redirects, states.Select(c => c.state).ToArray());
                    using (new EditorGUI.DisabledScope(states.Length != 1))
                        if (GUILayout.Button($"Redirect {redirects.Length} transitions to selection"))
                            Redirect(redirects, states[0].state);
                }
                if (GUILayout.Button("Clear pins")) pinnedMachine = null;
            }
        }

        internal static void CopyStates(AnimatorController controller, AnimatorStateMachine machine,
            ChildAnimatorState[] states, int layer)
        {
            var copy = AccessTools.Method(typeof(Unsupported), "CopyStateMachineDataToPasteboard",
                new[] { typeof(Object[]), typeof(AnimatorStateMachine), typeof(Vector3[]), typeof(AnimatorController), typeof(int) });
            copy.Invoke(null, new object[] { states.Select(c => (Object)c.state).ToArray(), machine,
                states.Select(c => c.position).ToArray(), controller, layer });
        }

        internal static void ConnectStates(AnimatorState[] from, AnimatorState[] to)
        {
            foreach (var source in from.Where(s => s))
                foreach (var target in to.Where(t => t && t != source))
                    if (!source.transitions.Any(t => t && t.destinationState == target))
                        HarmonyPatchManager.ApplyTransitionDefaults(source.AddTransition(target));
        }

        internal static void TransitionMenu(AnimatorStateMachine root, AnimatorStateMachine machine, AnimatorStateTransition[] edges)
        {
            var menu = new GenericMenu();
            menu.AddItem(new GUIContent("Select transitions"), false, () => Selection.objects = edges);
            menu.AddItem(new GUIContent("Reverse transitions"), false, () =>
                ReverseTransitions(machine, edges, EditorSettings.Instance.autoReverseModes));
            foreach (var item in machine.states)
            {
                var state = item.state;
                menu.AddItem(new GUIContent("Redirect to/" + state.name), false, () => Redirect(edges, state));
                menu.AddItem(new GUIContent("Replicate from/" + state.name), false, () => Replicate(edges, new[] { state }));
                if (edges.Any(t => root.anyStateTransitions.Contains(t)))
                    menu.AddItem(new GUIContent("Move from Any State to/" + state.name), false, () =>
                        MoveAnyTransitions(root, machine, edges, state));
            }
            if (edges.Any(t => !t.isExit && !root.anyStateTransitions.Contains(t)))
                menu.AddItem(new GUIContent("Move to Any State"), false, () => MoveAnyTransitions(root, machine, edges, null));
            menu.ShowAsContext();
        }

        internal static void MoveAnyTransitions(AnimatorStateMachine root, AnimatorStateMachine machine,
            AnimatorStateTransition[] selected, AnimatorState destinationSource)
        {
            var any = root.anyStateTransitions.ToList();
            Undo.RegisterCompleteObjectUndo(root, "Move Any State transitions");
            if (destinationSource)
            {
                var moved = any.Where(t => selected.Contains(t)).ToArray();
                Undo.RegisterCompleteObjectUndo(destinationSource, "Move Any State transitions");
                any.RemoveAll(t => moved.Contains(t));
                destinationSource.transitions = destinationSource.transitions.Concat(moved).ToArray();
            }
            else
            {
                foreach (var item in machine.states)
                {
                    var source = item.state;
                    var moved = source.transitions.Where(t => !t.isExit && selected.Contains(t)).ToArray();
                    if (moved.Length == 0) continue;
                    Undo.RegisterCompleteObjectUndo(source, "Move Any State transitions");
                    source.transitions = source.transitions.Except(moved).ToArray();
                    any.AddRange(moved);
                }
            }
            root.anyStateTransitions = any.ToArray();
        }

        internal static void Replicate(AnimatorStateTransition[] edges, AnimatorState[] sources)
        {
            foreach (var source in sources)
                foreach (var edge in edges.Where(e => e))
                {
                    var clone = edge.isExit ? source.AddExitTransition() :
                        edge.destinationState ? source.AddTransition(edge.destinationState) :
                        edge.destinationStateMachine ? source.AddTransition(edge.destinationStateMachine) : null;
                    if (!clone) continue;
                    CopyTransitionSettings(edge, clone);
                    clone.conditions = edge.conditions;
                    clone.name = edge.name;
                }
        }

        internal static void ReverseTransitions(AnimatorStateMachine machine, AnimatorStateTransition[] edges, bool invert)
        {
            foreach (var child in machine.states)
            {
                foreach (var edge in child.state.transitions)
                {
                    if (!edges.Contains(edge) || !edge.destinationState || edge.destinationState == child.state) continue;
                    var reverse = edge.destinationState.AddTransition(child.state);
                    CopyTransitionSettings(edge, reverse);
                    reverse.conditions = invert
                        ? edge.conditions.Select(c => InvertCondition(c, EditorSettings.Instance.reverseModifiesValues)).ToArray()
                        : edge.conditions;
                }
            }
        }

        internal static void Redirect(AnimatorStateTransition[] edges, AnimatorState target)
        {
            foreach (var edge in edges.Where(t => t))
            {
                Undo.RecordObject(edge, "Redirect transition");
                edge.isExit = false;
                edge.destinationStateMachine = null;
                edge.destinationState = target;
            }
        }

        private void DrawParameters()
        {
            var parameters = ActiveController.parameters;
            parametersExpanded = EditorGUILayout.Foldout(parametersExpanded, $"Parameters ({parameters.Length})", true);
            if (!parametersExpanded) return;
            parameterFilter = EditorGUILayout.TextField(parameterFilter, EditorStyles.toolbarSearchField);
            using (new GUILayout.HorizontalScope())
            {
                newParameterName = EditorGUILayout.TextField(newParameterName);
                newParameterType = (AnimatorControllerParameterType)EditorGUILayout.EnumPopup(newParameterType, GUILayout.Width(85));
                using (new EditorGUI.DisabledScope(string.IsNullOrWhiteSpace(newParameterName) ||
                    parameters.Any(p => p.name == newParameterName.Trim())))
                    if (GUILayout.Button("Add", GUILayout.Width(50)))
                    {
                        Undo.RecordObject(ActiveController, "Add parameter");
                        ActiveController.AddParameter(newParameterName.Trim(), newParameterType);
                        newParameterName = "";
                        RefreshParameterNames();
                    }
            }
            int moveFrom = -1, moveTo = -1;
            EditorGUI.BeginChangeCheck();
            for (int index = 0; index < parameters.Length; index++)
            {
                var parameter = parameters[index];
                if (parameter.name.IndexOf(parameterFilter, StringComparison.OrdinalIgnoreCase) < 0) continue;
                using (new EditorGUILayout.HorizontalScope())
                {
                    using (new EditorGUI.DisabledScope(index == 0 || parameterFilter.Length != 0))
                        if (GUILayout.Button("▲", GUILayout.Width(23))) { moveFrom = index; moveTo = index - 1; }
                    using (new EditorGUI.DisabledScope(index == parameters.Length - 1 || parameterFilter.Length != 0))
                        if (GUILayout.Button("▼", GUILayout.Width(23))) { moveFrom = index; moveTo = index + 1; }
                    if (GUILayout.Button(parameter.name, EditorStyles.miniButton))
                    {
                        selectedAction = ControllerAction.ReplaceParameter;
                        actionSourceName = parameter.name;
                        matchWholeWord = true;
                    }
                    if (GUILayout.Button("Remove…", GUILayout.Width(76)))
                    {
                        selectedAction = ControllerAction.RemoveParameter;
                        actionSourceName = parameter.name;
                        matchWholeWord = true;
                    }
                    if (GUILayout.Button(parameter.type.ToString(), EditorStyles.miniPullDown, GUILayout.Width(65)))
                        ParameterMenu(ActiveController, parameter.name);
                    var width = GUILayout.Width(80);
                    switch (parameter.type)
                    {
                        case AnimatorControllerParameterType.Float: parameter.defaultFloat = EditorGUILayout.FloatField(parameter.defaultFloat, width); break;
                        case AnimatorControllerParameterType.Int: parameter.defaultInt = EditorGUILayout.IntField(parameter.defaultInt, width); break;
                        case AnimatorControllerParameterType.Bool: parameter.defaultBool = EditorGUILayout.Toggle(parameter.defaultBool, width); break;
                    }
                }
            }
            if (EditorGUI.EndChangeCheck() || moveFrom >= 0)
            {
                if (moveFrom >= 0)
                    (parameters[moveFrom], parameters[moveTo]) = (parameters[moveTo], parameters[moveFrom]);
                Undo.RecordObject(ActiveController, "Edit parameters");
                ActiveController.parameters = parameters;
                RefreshParameterNames();
            }
        }
    }
}
