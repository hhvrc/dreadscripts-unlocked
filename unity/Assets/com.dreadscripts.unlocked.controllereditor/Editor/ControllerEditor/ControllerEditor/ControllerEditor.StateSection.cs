// Reconstructed from: reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/ControllerEditor.cs
//
//   DrawStateSection                  -> DrawStateSection, line 10925
//   GetVisitor                        -> DrawStateSelection, line 10949
//   CalcVisitor                       -> DrawStateSettings, line 11227
//   PrepareMapper                     -> DrawStateParameter, line 17556
//   DrawParameterDriverElement        -> DrawCompactDriverRow, line 7973
//   DrawParameterDriverHeader         -> DrawDriverControls, line 8115
//   OnAddParameterDriver              -> AppendDriverParameter, line 8186
//   IncludeVisitor                    -> dissolved into DrawBehaviours, line 11269
//   DrawParameterDriverList           -> dissolved into DrawBehaviours, line 11318
//   AlignSelectedNodesToMaxX          -> dissolved into AlignNodes, line 13440
//   AlignSelectedNodesToMinY          -> dissolved into AlignNodes, line 13473
//
// Line numbers are relative to the decompiled snapshot audited on 2026-12-27; the member names are
// the durable reference.
//
// PARTIAL PORT
// * The licence check in DrawStateSection (lines 10932-10936) is not ported.
// * BehaviourPropertyMultiEditor (line 234), BuildSharedParameterDriverEditors (line 7812) and
//   ParameterDriverEntriesMatch (line 7845) are replaced by driver rows matched while drawing. There
//   is no cached binding list to refresh (lines 7930 and 7963).
//
// NOTES
// In on a state row covers the whole layer. The export reads the graph node's input edges (line 11024);
// IncomingTransitions collects the same transitions from the assets, following Unity's Graph.CreateEdges.
// Unity draws no edge for the open machine's own exit transitions, so they are left out too. The scan
// runs in the layout pass and the event that follows reuses it.
//
// The parameter field and the export's EditorGUILayout.TextFieldDropDown end in the same internal
// EditorGUI.TextFieldDropDown. An empty suggestion list shows "--empty--" in both.
//
// A Bool driver value of 1 or more is shown as True, as in the export, which truncates and clamps it.
// The export then writes the 1 back. Here the stored value stays until the field is edited.
//
// DELIBERATE DEVIATION
// * Driver matching also compares Copy settings and invalid operations, and pairs repeated entries by
//   occurrence. The export matches nothing without an active controller. Partial matches can be shown.
// * The export can rewrite driver values while drawing (lines 8078 and 8084). Values here change only
//   on an edit, so invalid legacy entries stay visible and unchanged.
// * Align, nudge and creating a missing driver parameter record Undo. In the export, special nodes
//   move before Undo is recorded, the two align labels are swapped, and nudging records nothing.
// * Align works when only Entry, Any State or Exit is selected. The export takes the maximum or
//   minimum of an empty list there.
// * Out in the header, with Any State selected, leaves out layer tags, which are Any State transitions
//   without a destination. In a sub-machine it takes the layer's Any State transitions that the graph
//   shows there. SelectOutTransitions (line 13926) reads the open machine's own list, which includes tags
//   and which Unity leaves empty in a sub-machine because the Any State node adds to the root.
// * A blank state rename is rejected. The motion field accepts only Motion.
// * Copy editing, preventRepeats, the SDK list, the narrow layout and Quick Toggle are additions.
//
// Audit status: VERIFIED -- every mapped member, the driver add, remove and Local Only paths and the
// text field were compared on 2026-12-28 with the lines above, ParameterDriverBinding and
// RemoveBehaviourAt. This covers the ported part only: the code that replaces the unported members under
// PARTIAL PORT has no original. Not run in Unity for this audit.

using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using DreadScripts.Common;

namespace DreadScripts.ControllerEditor
{
    internal partial class ControllerEditor
    {
        private static void DrawStateSection()
        {
            if (!stateSectionVisible) return;
            var settings = EditorSettings.Instance;
            var states = selectedStates.Where(s => s).ToArray();
            int nodes = states.Length + (entryNodeSelected ? 1 : 0) + (anyStateNodeSelected ? 1 : 0) + (exitNodeSelected ? 1 : 0);
            DrawCollapsibleSection(() => DrawStateSelection(states, nodes), $"State Count: {nodes}",
                settings.showStateCount, boxed: true, index: 3);
            DrawCollapsibleSection(() => DrawStateSettings(states), "State Settings",
                settings.showStateSettings, boxed: true, index: 4);
            if (!AnimatorTypeCache.IsVRCSDKAvailable()) return;
            DrawCollapsibleSection(() => DrawBehaviours(AnimatorTypeCache.ParameterDriverType),
                "VRC Parameter Drivers", settings.showVRCDrivers, boxed: false, index: 5);
            DrawCollapsibleSection(() => DrawBehaviours(AnimatorTypeCache.TrackingControlType),
                "VRC Tracking Control", settings.showVRCTracking, boxed: false, index: 6);
        }

        internal static void DeselectStateNodes(AnimatorStateMachine machine)
        {
            var states = machine ? machine.states.Select(c => c.state).ToHashSet() : null;
            var entry = AnimatorGraphReflection.TypeResolvers.entryNode.ResolvedType;
            var any = AnimatorGraphReflection.TypeResolvers.anyStateNode.ResolvedType;
            var exit = AnimatorGraphReflection.TypeResolvers.exitNode.ResolvedType;
            Selection.objects = Selection.objects.Where(o => o && o.GetType() != entry &&
                o.GetType() != any && o.GetType() != exit &&
                !(o is AnimatorState state && states != null && states.Contains(state))).ToArray();
        }

        private static void DrawStateSelection(AnimatorState[] states, int nodes)
        {
            var machine = ActiveStateMachine;
            var anyTransitions = machine && (states.Length > 0 || anyStateNodeSelected)
                ? AnyStateTransitionsInto(machine) : Array.Empty<AnimatorTransitionBase>();
            if (nodes == 0)
            {
                using (new GUILayout.HorizontalScope())
                {
                    GUILayout.FlexibleSpace();
                    GUILayout.Label("Selected 0 States", EditorUtils.styles.centeredBoldRichLabel, GUILayout.Width(140f));
                    GUILayout.FlexibleSpace();
                }
                EditorGUILayout.Space();
                GUILayout.Space(37f);
            }
            else using (new GUILayout.HorizontalScope())
            {
                GUILayout.Space(5f);
                if (DeselectButton()) DeselectStateNodes(machine);
                GUILayout.Space(18f);
                GUILayout.FlexibleSpace();
                using (new EditorGUI.DisabledScope(!machine))
                    if (GUILayout.Button("Out", GUILayout.Width(34f)))
                    {
                        var outgoing = states.SelectMany(s => s.transitions).Cast<AnimatorTransitionBase>();
                        if (entryNodeSelected) outgoing = outgoing.Concat(machine.entryTransitions);
                        if (anyStateNodeSelected) outgoing = outgoing.Concat(AnyStateTransitionsShown(machine));
                        AddToSelection(outgoing);
                    }
                GUILayout.Label($"Selected {nodes} States", EditorUtils.styles.centeredBoldRichLabel, GUILayout.Width(140f));
                using (new EditorGUI.DisabledScope(!machine))
                    if (GUILayout.Button("In", GUILayout.Width(34f)))
                        AddToSelection(machine.states.SelectMany(c => c.state.transitions)
                            .Where(t => (t.destinationState && states.Contains(t.destinationState)) || (exitNodeSelected && t.isExit)));
                GUILayout.FlexibleSpace();
                GUILayout.Space(42f);
            }
            if (nodes > 0) EditorGUILayout.Space();

            // Unity materializes the transition arrays on access. Index the layer once per layout
            // pass instead of scanning every state's edges for each selected row and event.
            if (Event.current.type == EventType.Layout || incomingTransitions == null)
                incomingTransitions = machine && states.Length > 0 ? IncomingTransitions(machine, states, anyTransitions) : null;
            foreach (var state in states)
                using (new GUILayout.HorizontalScope(GUI.skin.box))
                {
                    if (DeselectButton()) Selection.objects = Selection.objects.Where(o => o != state).ToArray();
                    using (new EditorGUI.DisabledScope(!state.motion))
                        if (Common.EditorGuiUtils.Button(EditorUtils.contents.animationClip, EditorUtils.styles.paddedBox, GUILayout.Width(17f)))
                            EditorGUIUtility.PingObject(state.motion);
                    DrawNodeLinks(state.name, state.transitions, incomingTransitions?[state].ToArray());
                }

            if (anyStateNodeSelected) DrawSpecialNode("Any State", AnimatorGraphReflection.TypeResolvers.anyStateNode.ResolvedType,
                ref anyStateNodeSelected, anyTransitions, null);
            if (entryNodeSelected) DrawSpecialNode("Entry", AnimatorGraphReflection.TypeResolvers.entryNode.ResolvedType,
                ref entryNodeSelected, machine ? machine.entryTransitions : null, null);
            if (exitNodeSelected) DrawSpecialNode("Exit", AnimatorGraphReflection.TypeResolvers.exitNode.ResolvedType,
                ref exitNodeSelected, null, exitNodeIncomingTransitions);

            EditorGUILayout.Space();
            EditorGUILayout.Space();
            using (new EditorGUI.DisabledScope(!machine || nodes < 2))
            using (new GUILayout.HorizontalScope())
            {
                // "Vertical" lines the nodes up in a column, "Horizontal" in a row.
                if (GUILayout.Button("Align Vertical", EditorStyles.toolbarButton)) AlignNodes(machine, states, true);
                if (GUILayout.Button("Align Horizontal", EditorStyles.toolbarButton)) AlignNodes(machine, states, false);
            }
            using (new EditorGUI.DisabledScope(!machine || nodes < 1))
            using (new GUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Up 0.25", EditorStyles.toolbarButton))
                    MoveNodes(machine, states, "Nudge Nodes Up", p => p + Vector3.down * 3f);
                if (GUILayout.Button("Right 0.25", EditorStyles.toolbarButton))
                    MoveNodes(machine, states, "Nudge Nodes Right", p => p + Vector3.right * 3f);
            }
        }

        private static AnimatorTransitionBase[] AnyStateTransitionsInto(AnimatorStateMachine machine)
        {
            var root = RootStateMachine ? RootStateMachine : machine;
            var destinations = machine.states.Select(c => c.state).ToHashSet();
            return root.anyStateTransitions
                .Where(t => t && t.destinationState && destinations.Contains(t.destinationState))
                .Cast<AnimatorTransitionBase>().ToArray();
        }

        // The Any State edges of the open graph. Layer tags have no destination and stay unselected.
        private static System.Collections.Generic.IEnumerable<AnimatorTransitionBase> AnyStateTransitionsShown(AnimatorStateMachine machine)
        {
            var root = RootStateMachine ? RootStateMachine : machine;
            var transitions = root.anyStateTransitions.Where(t => t && (t.destinationState || t.destinationStateMachine));
            if (machine == root) return transitions;
            var states = machine.states.Select(c => c.state).ToHashSet();
            var machines = machine.stateMachines.Select(c => c.stateMachine).Append(machine).ToHashSet();
            return transitions.Where(t => t.destinationStateMachine
                ? machines.Contains(t.destinationStateMachine) : states.Contains(t.destinationState));
        }

        private static ILookup<AnimatorState, AnimatorTransitionBase> incomingTransitions;

        /// <summary>Indexes the transitions into the given states from every machine of the layer.</summary>
        private static ILookup<AnimatorState, AnimatorTransitionBase> IncomingTransitions(AnimatorStateMachine machine,
            AnimatorState[] states, AnimatorTransitionBase[] anyTransitions)
        {
            var incoming = anyTransitions.Concat(machine.entryTransitions).ToList();
            var visited = new System.Collections.Generic.HashSet<AnimatorStateMachine>();
            void Visit(AnimatorStateMachine owner)
            {
                if (!owner || !visited.Add(owner)) return;
                foreach (var child in owner.states)
                    if (child.state) incoming.AddRange(child.state.transitions);
                foreach (var child in owner.stateMachines)
                {
                    if (!child.stateMachine) continue;
                    // The graph has no edge for transitions out of the open machine itself.
                    if (child.stateMachine != machine) incoming.AddRange(owner.GetStateMachineTransitions(child.stateMachine));
                    Visit(child.stateMachine);
                }
            }
            Visit(RootStateMachine);
            Visit(machine);
            var selected = states.ToHashSet();
            return incoming.Where(t => t && t.destinationState && selected.Contains(t.destinationState))
                .ToLookup(t => t.destinationState);
        }

        private static void AddToSelection(System.Collections.Generic.IEnumerable<AnimatorTransitionBase> transitions)
        {
            Selection.objects = Selection.objects.Concat(transitions.Cast<UnityEngine.Object>()).Distinct().ToArray();
        }

        private static bool DeselectButton() =>
            Common.EditorGuiUtils.Button(EditorUtils.contents.deselect, EditorUtils.styles.centeredIcon, GUILayout.Width(17f));

        private static void DrawNodeLinks(string name, AnimatorTransitionBase[] outgoing, AnimatorTransitionBase[] incoming, float width = 34f)
        {
            GUILayout.FlexibleSpace();
            using (new EditorGUI.DisabledScope(outgoing == null || outgoing.Length == 0))
                if (GUILayout.Button("Out", GUILayout.Width(width))) AddToSelection(outgoing);
            GUILayout.Label(new GUIContent(name.Length <= 18 ? name : name.Substring(0, 15) + "...", name),
                EditorUtils.styles.centeredBoldRichLabel, GUILayout.Width(140f));
            using (new EditorGUI.DisabledScope(incoming == null || incoming.Length == 0))
                if (GUILayout.Button("In", GUILayout.Width(width))) AddToSelection(incoming);
            GUILayout.FlexibleSpace();
            GUILayout.Space(42f);
        }

        private static void DrawSpecialNode(string name, Type nodeType, ref bool selected,
            AnimatorTransitionBase[] outgoing, AnimatorTransitionBase[] incoming)
        {
            using (new GUILayout.HorizontalScope(GUI.skin.box))
            {
                if (DeselectButton())
                {
                    selected = false;
                    Selection.objects = Selection.objects.Where(o => o && o.GetType() != nodeType).ToArray();
                }
                GUILayout.Space(21f);
                DrawNodeLinks(name, outgoing, incoming, name == "Exit" ? 30f : 34f);
            }
        }

        private static void AlignNodes(AnimatorStateMachine machine, AnimatorState[] states, bool column)
        {
            var anchors = machine.states.Where(c => states.Contains(c.state)).Select(c => c.position).ToList();
            if (anchors.Count == 0)
            {
                if (entryNodeSelected) anchors.Add(machine.entryPosition);
                if (anyStateNodeSelected) anchors.Add(machine.anyStatePosition);
                if (exitNodeSelected) anchors.Add(machine.exitPosition);
            }
            if (anchors.Count == 0) return;
            float line = column ? anchors.Max(p => p.x) : anchors.Min(p => p.y);
            MoveNodes(machine, states, column ? "Align Vertical" : "Align Horizontal",
                p => column ? new Vector3(line, p.y) : new Vector3(p.x, line));
        }

        private static void MoveNodes(AnimatorStateMachine machine, AnimatorState[] states, string undo,
            Func<Vector3, Vector3> move)
        {
            // Every node position is stored on the machine, so one record covers the whole move.
            Undo.RecordObject(machine, undo);
            var children = machine.states;
            for (int i = 0; i < children.Length; i++)
                if (states.Contains(children[i].state)) children[i].position = move(children[i].position);
            machine.states = children;
            if (entryNodeSelected) machine.entryPosition = move(machine.entryPosition);
            if (anyStateNodeSelected) machine.anyStatePosition = move(machine.anyStatePosition);
            if (exitNodeSelected) machine.exitPosition = move(machine.exitPosition);
            EditorUtility.SetDirty(machine);
            RequestAnimatorRebuild();
        }

        /// <summary>Edits the selected states together. Resolves serialized properties from the current selection for name, tag, motion, speed, Write Defaults and Foot IK.</summary>
        private static void DrawStateSettings(AnimatorState[] states)
        {
            var serialized = selectedStatesSerialized;
            bool empty = states.Length == 0 || serialized == null || states.Length != selectedStates.Count;
            if (empty) serialized = null;
            else serialized.Update();

            using var disabled = new EditorGUI.DisabledScope(empty);
            using var mixed = new MixedValueScope(empty);
            using (new GUILayout.HorizontalScope())
            {
                GUILayout.Label(EditorUtils.contents.animatorStates, GUILayout.Width(35f), GUILayout.Height(35f));
                using (new GUILayout.VerticalScope())
                {
                    if (empty) GUILayout.TextField("");
                    else
                    {
                        var stateName = serialized.FindProperty("m_Name");
                        using var names = new MixedValueScope(stateName);
                        EditorGUI.BeginChangeCheck();
                        string renamed = EditorGUILayout.DelayedTextField(stateName.stringValue);
                        if (EditorGUI.EndChangeCheck() && !string.IsNullOrWhiteSpace(renamed) && ActiveStateMachine)
                        {
                            RenameStates(ActiveStateMachine, states, renamed);
                            serialized.Update();
                        }
                    }
                    float previous = EditorGUIUtility.labelWidth;
                    try
                    {
                        EditorGUIUtility.labelWidth = 35f;
                        if (empty) EditorGUILayout.TextField("Tag", "");
                        else EditorGUILayout.PropertyField(serialized.FindProperty("m_Tag"), new GUIContent("Tag"));
                    }
                    finally { EditorGUIUtility.labelWidth = previous; }
                }
            }
            EditorGUILayout.Space();
            if (empty)
            {
                EditorGUILayout.ObjectField("Motion", null, typeof(Motion), false);
                EditorGUILayout.IntField("Speed", 0);
            }
            else
            {
                EditorGUILayout.PropertyField(serialized.FindProperty("m_Motion"), new GUIContent("Motion"));
                EditorGUILayout.PropertyField(serialized.FindProperty("m_Speed"), new GUIContent("Speed"));
            }
            DrawStateParameter(serialized, "Multiplier", null, "m_SpeedParameter", floatParameterNames, true);
            DrawStateParameter(serialized, empty ? "Normalized Time" : "Motion Time", null, "m_TimeParameter", floatParameterNames);
            DrawStateParameter(serialized, "Mirror", "m_Mirror", "m_MirrorParameter", boolParameterNames);
            DrawStateParameter(serialized, "Cycle Offset", "m_CycleOffset", "m_CycleOffsetParameter", floatParameterNames);
            using (new GUILayout.HorizontalScope())
            {
                if (empty)
                {
                    EditorGUILayout.Toggle("Write Defaults", false);
                    EditorGUILayout.Toggle("Foot IK", false);
                }
                else
                {
                    EditorGUILayout.PropertyField(serialized.FindProperty("m_WriteDefaultValues"), new GUIContent("Write Defaults"));
                    EditorGUILayout.PropertyField(serialized.FindProperty("m_IKOnFeet"), new GUIContent("Foot IK"));
                }
            }
            if (empty) return;
            serialized.ApplyModifiedProperties();
            if (GUILayout.Button("Quick Toggle")) QuickToggleWindow.Open(states);
        }

        /// <summary>Draws the parameter binding and activation flag for speed multiplier, motion time, mirror or cycle offset. Mirror and cycle offset also expose a constant value.</summary>
        private static void DrawStateParameter(SerializedObject serialized, string label, string valuePath,
            string parameterPath, string[] suggestions, bool multiplier = false)
        {
            var active = serialized?.FindProperty(parameterPath + "Active");
            using (new GUILayout.HorizontalScope())
            {
                using (new EditorGUI.IndentLevelScope(multiplier ? 1 : 0))
                {
                    if (active == null)
                    {
                        if (multiplier) EditorGUILayout.TextField(label, "");
                        else if (valuePath == "m_Mirror") EditorGUILayout.Toggle(label, false);
                        else if (valuePath != null) EditorGUILayout.IntField(label, 0);
                        else EditorGUILayout.LabelField(label);
                    }
                    else if (multiplier || active.boolValue || active.hasMultipleDifferentValues)
                    {
                        var parameter = serialized.FindProperty(parameterPath);
                        using var inactive = new EditorGUI.DisabledScope(!active.boolValue && !active.hasMultipleDifferentValues);
                        using var mixed = new MixedValueScope(parameter);
                        EditorGUI.BeginChangeCheck();
                        string picked = Common.EditorGuiUtils.TextFieldDropDown(EditorGUILayout.GetControlRect(), label,
                            parameter.stringValue, suggestions ?? Array.Empty<string>());
                        if (EditorGUI.EndChangeCheck()) parameter.stringValue = picked;
                    }
                    else if (valuePath != null)
                        EditorGUILayout.PropertyField(serialized.FindProperty(valuePath), new GUIContent(label));
                    else EditorGUILayout.LabelField(label);
                }
                using (new MixedValueScope(active == null || active.hasMultipleDifferentValues))
                {
                    EditorGUI.BeginChangeCheck();
                    bool use = EditorGUILayout.ToggleLeft("Parameter", active?.boolValue ?? false, GUILayout.Width(active == null ? 90f : 100f));
                    if (EditorGUI.EndChangeCheck() && active != null) active.boolValue = use;
                }
            }
        }

        /// <summary>Collects matching behaviours on the selected states and draws their shared controls, including parameter drivers.</summary>
        internal static void DrawBehaviours(Type type)
        {
            if (type == null) return;
            var states = selectedStates.Where(s => s).ToArray();
            var groups = states.Select(s => s.behaviours.Where(b => b && b.GetType() == type).ToArray()).ToArray();
            var targets = groups.SelectMany(g => g).Distinct().ToArray();
            bool tracking = type == AnimatorTypeCache.TrackingControlType;
            if (states.Length == 0 || groups.Any(g => g.Length == 0))
            {
                using var disabled = new EditorGUI.DisabledScope(states.Length == 0);
                if (!tracking)
                    DrawDriverControls(targets, states, ActiveController, missingDrivers: true);
                using var header = new GUILayout.HorizontalScope("in bigtitle");
                if (GUILayout.Button(tracking ? "Add Tracking to Selected States" : "Add to missing states"))
                {
                    for (int i = 0; i < states.Length; i++)
                        if (groups[i].Length == 0) CreateBehaviour(states[i], type);
                    GUIUtility.ExitGUI();
                }
                return;
            }
            if (tracking)
            {
                using var editor = new TrackingControlEditor(targets);
                editor.Draw();
                return;
            }
            DrawDriverControls(targets, states, ActiveController);
            using var serialized = new SerializedObject(targets);
            var property = serialized.GetIterator();
            bool enter = true;
            while (property.NextVisible(enter))
            {
                enter = false;
                if (property.name == "localOnly" || property.name == "parameters") continue;
                if (property.name != "m_Script") EditorGUILayout.PropertyField(property, true);
            }
            serialized.ApplyModifiedProperties();
            if (GUILayout.Button("Add to all states"))
                foreach (var state in states) CreateBehaviour(state, type);
        }

        /// <summary>Groups driver entries by parameter name and occurrence. Unless partial matches are requested, skips unnamed, repeated or missing entries.</summary>
        internal static System.Collections.Generic.IEnumerable<(string label, SerializedProperty[] entries)>
            DriverRows(SerializedProperty[] lists, bool includePartial)
        {
            var rows = lists.SelectMany(list =>
            {
                var counts = new System.Collections.Generic.Dictionary<string, int>();
                return Enumerable.Range(0, list.arraySize).Select(index =>
                {
                    var entry = list.GetArrayElementAtIndex(index);
                    string name = entry.FindPropertyRelative("name").stringValue;
                    counts.TryGetValue(name, out int occurrence);
                    counts[name] = occurrence + 1;
                    return (name, occurrence, entry);
                });
            });
            foreach (var group in rows.GroupBy(r => r.name))
            {
                bool repeated = group.Any(r => r.occurrence > 0);
                if (!includePartial && (repeated || group.Count() != lists.Length || string.IsNullOrEmpty(group.Key))) continue;
                foreach (var occurrence in group.GroupBy(r => r.occurrence))
                {
                    var label = string.IsNullOrEmpty(group.Key) ? "(unnamed)" : group.Key;
                    if (repeated) label += $" #{occurrence.Key + 1}";
                    if (includePartial && lists.Length > 1) label += $" ({occurrence.Count()}/{lists.Length} drivers)";
                    yield return (label, occurrence.Select(r => r.entry).ToArray());
                }
            }
        }

        // Match each occurrence once, in first-driver order, even when equal names are reordered.
        internal static System.Collections.Generic.IEnumerable<(string label, SerializedProperty[] entries)>
            MatchingDriverRows(SerializedProperty[] lists, AnimatorController controller)
        {
            var parameters = controller ? controller.parameters : Array.Empty<AnimatorControllerParameter>();
            (string name, int operation, object settings) Key(SerializedProperty entry)
            {
                string name = entry.FindPropertyRelative("name").stringValue;
                var parameter = parameters.FirstOrDefault(p => p.name == name);
                var mode = entry.FindPropertyRelative("type");
                float Value(string field) => entry.FindPropertyRelative(field).floatValue;
                object settings = null;
                switch (mode.enumValueIndex >= 0 ? mode.enumNames[mode.enumValueIndex] : "")
                {
                    case "Set": case "Add":
                        if (parameter?.type != AnimatorControllerParameterType.Trigger) settings = Value("value");
                        break;
                    case "Random":
                        if (parameter?.type == AnimatorControllerParameterType.Bool || parameter?.type == AnimatorControllerParameterType.Trigger)
                            settings = Value("chance");
                        else
                            settings = (Value("valueMin"), Value("valueMax"), parameter?.type == AnimatorControllerParameterType.Int &&
                                entry.FindPropertyRelative("preventRepeats")?.boolValue == true);
                        break;
                    case "Copy":
                        string source = entry.FindPropertyRelative("source").stringValue;
                        if (entry.FindPropertyRelative("convertRange").boolValue)
                            settings = (source, Value("sourceMin"), Value("sourceMax"), Value("destMin"), Value("destMax"));
                        else settings = source;
                        break;
                }
                return (name, mode.intValue, settings);
            }
            var matches = lists.Skip(1).Select(list => Enumerable.Range(0, list.arraySize)
                .Select(list.GetArrayElementAtIndex).GroupBy(Key).ToDictionary(g => g.Key,
                    g => new System.Collections.Generic.Queue<SerializedProperty>(g))).ToArray();
            for (int i = 0; i < lists[0].arraySize; i++)
            {
                var first = lists[0].GetArrayElementAtIndex(i);
                var key = Key(first);
                if (!matches.All(m => m.TryGetValue(key, out var queue) && queue.Count > 0)) continue;
                var entries = new[] { first }.Concat(matches.Select(m => m[key].Dequeue())).ToArray();
                yield return (string.IsNullOrEmpty(key.name) ? "(unnamed)" : key.name, entries);
            }
        }

        private static StateMachineBehaviour CreateBehaviour(AnimatorState state, Type type)
        {
            Undo.RegisterCompleteObjectUndo(state, "Add state behaviour");
            var behaviour = state.AddStateMachineBehaviour(type);
            Undo.RegisterCreatedObjectUndo(behaviour, "Add state behaviour");
            return behaviour;
        }

        private static bool includePartialDrivers;

        internal static void AppendDriverParameter(AnimatorState[] states, AnimatorController controller, bool includePartial = false)
        {
            var type = AnimatorTypeCache.ParameterDriverType;
            var targets = states.Select(s => s.behaviours.FirstOrDefault(b => b && b.GetType() == type)).ToArray();
            Common.UndoGroup.Run(() =>
            {
                Undo.SetCurrentGroupName("Add driver parameter");
                for (int i = 0; i < states.Length; i++)
                    if (!targets[i]) targets[i] = CreateBehaviour(states[i], type);
                // Match across every driver, but append only to the first on each selected state.
                var primary = targets.Distinct().ToArray();
                var drivers = primary.Concat(states.SelectMany(s => s.behaviours)
                    .Where(b => b && b.GetType() == type)).Distinct().Select(t => new SerializedObject(t)).ToArray();
                try
                {
                    var lists = drivers.Select(o => o.FindProperty("parameters")).ToArray();
                    var rows = includePartial ? DriverRows(lists, true) : MatchingDriverRows(lists, controller);
                    var shared = rows.Where(row => row.entries.Length == lists.Length)
                        .ToDictionary(row => row.entries[0].propertyPath, row => row.entries);
                    SerializedProperty[] last = null;
                    for (int i = lists[0].arraySize - 1; i >= 0; i--)
                        if (shared.TryGetValue(lists[0].GetArrayElementAtIndex(i).propertyPath, out last)) break;
                    string fallback = controller ? controller.parameters.FirstOrDefault()?.name ?? "" : "";
                    for (int i = 0; i < primary.Length; i++)
                    {
                        var list = lists[i];
                        int at = list.arraySize;
                        // Capture each driver's own entry before resizing invalidates the iterator.
                        object template = last?[i].boxedValue;
                        list.arraySize++;
                        list.isExpanded = true;
                        var entry = list.GetArrayElementAtIndex(at);
                        if (template != null) entry.boxedValue = template;
                        else
                        {
                            // Do not inherit an unrelated driver's last Copy source or range.
                            if (at > 0) entry.boxedValue = Activator.CreateInstance(entry.boxedValue.GetType());
                            entry.FindPropertyRelative("name").stringValue = fallback;
                        }
                        entry.isExpanded = true;
                        drivers[i].ApplyModifiedProperties();
                    }
                }
                finally { foreach (var driver in drivers) driver.Dispose(); }
            });
        }

        private static bool showRawDriverList;

        internal static void CreateDriverTarget(AnimatorController controller, SerializedProperty[] entries,
            AnimatorControllerParameterType type)
        {
            string name = entries[0].FindPropertyRelative("name").stringValue;
            if (string.IsNullOrEmpty(name)) name = controller.MakeUniqueParameterName("New Parameter");
            if (controller.parameters.Any(p => p.name == name)) return;
            Undo.RegisterCompleteObjectUndo(controller, "Create driver target");
            controller.AddParameter(name, type);
            SetDriverTarget(entries, name, controller);
            if (controller == currentController) RefreshParameterNames();
        }

        private static void SetDriverTarget(SerializedProperty[] entries, string name, AnimatorController controller)
        {
            var type = controller ? controller.parameters.FirstOrDefault(p => p.name == name)?.type : null;
            foreach (var entry in entries)
            {
                entry.FindPropertyRelative("name").stringValue = name;
                if (type != AnimatorControllerParameterType.Bool && type != AnimatorControllerParameterType.Trigger) continue;
                var op = entry.FindPropertyRelative("type");
                if (op.enumValueIndex == Array.IndexOf(op.enumNames, "Add"))
                    op.enumValueIndex = Array.IndexOf(op.enumNames, "Set");
            }
        }

        private static string[] DriverOperations(SerializedProperty op, AnimatorControllerParameterType? type,
            string mode, out int selected)
        {
            var options = op.enumNames;
            if (type == AnimatorControllerParameterType.Bool || type == AnimatorControllerParameterType.Trigger)
                options = options.Where(n => n != "Add" && (n != "Copy" || type != AnimatorControllerParameterType.Trigger)).ToArray();
            selected = Array.IndexOf(options, mode);
            if (selected >= 0) return options;
            // Show existing invalid data without silently changing it on repaint.
            selected = options.Length;
            return options.Append(mode + " (invalid)").ToArray();
        }

        private static void DrawMissingDriverTarget(Rect row, SerializedProperty[] entries,
            AnimatorController controller, string[] names)
        {
            var first = entries[0];
            var target = first.FindPropertyRelative("name").stringValue;
            var foldout = new Rect(row.x, row.y + 2, 14, EditorGUIUtility.singleLineHeight);
            first.isExpanded = EditorGUI.Foldout(foldout, first.isExpanded, GUIContent.none);
            var add = new Rect(row.xMax - 88, foldout.y, 50, foldout.height);
            float available = add.x - foldout.xMax - 6;
            var picker = new Rect(foldout.xMax, foldout.y, available * .47f, foldout.height);
            using (new EditorGUI.DisabledScope(names.Length == 0))
            {
                int selected = EditorGUI.Popup(picker, -1, names);
                if (selected >= 0 && selected < names.Length)
                    SetDriverTarget(entries, names[selected], controller);
            }
            GUI.Label(new Rect(picker.x + 4, picker.y, picker.width - 20, picker.height),
                new GUIContent(target, target), EditorStyles.miniLabel);
            const string missing = "Parameter not found in Controller!";
            var message = new Rect(picker.xMax + 3, picker.y, available - picker.width, picker.height);
            GUI.Label(message, new GUIContent(message.width >= 177 ? missing : "Parameter not found", missing),
                EditorStyles.miniLabel);
            EditorGUI.BeginChangeCheck();
            var type = (AnimatorControllerParameterType)EditorGUI.EnumPopup(add, (AnimatorControllerParameterType)(-1));
            if (EditorGUI.EndChangeCheck()) CreateDriverTarget(controller, entries, type);
            GUI.Label(new Rect(add.x + 4, add.y, add.width - 15, add.height), "Add", EditorStyles.miniLabel);
        }

        // The original row reserves half of the editable width for the controller parameter.
        internal static void DrawCompactDriverRow(Rect row, SerializedProperty[] entries, AnimatorController controller, string[] names)
        {
            var first = entries[0];
            var target = first.FindPropertyRelative("name");
            int index = Array.IndexOf(names, target.stringValue);
            var type = controller.parameters[index].type;
            bool trigger = type == AnimatorControllerParameterType.Trigger;
            bool boolean = trigger || type == AnimatorControllerParameterType.Bool;
            var operation = first.FindPropertyRelative("type");
            string mode = operation.enumNames[operation.enumValueIndex];
            var rect = new Rect(row.x, row.y + 2, (row.width - 42) / 2, row.height);
            int picked = EditorGUI.Popup(rect, index, names);
            if (picked >= 0 && picked != index) SetDriverTarget(entries, names[picked], controller);
            rect.x += rect.width;
            bool range = mode == "Random" && !boolean;
            rect.width /= range ? 3 : trigger && mode == "Set" ? 1 : 2;
            var options = DriverOperations(operation, type, mode, out int selectedOperation);
            int choice = EditorGUI.Popup(rect, selectedOperation, options);
            if (choice >= 0 && choice != selectedOperation)
                foreach (var entry in entries)
                    entry.FindPropertyRelative("type").enumValueIndex = Array.IndexOf(operation.enumNames, options[choice]);
            rect.x += rect.width;
            if (trigger && mode == "Set") return;
            // The original value field is shorter than the target and operation popups.
            rect.height -= 5;

            void Number(Rect area, string field, string label, float min, float max)
            {
                float current = first.FindPropertyRelative(field).floatValue;
                using var edit = new EditorGUI.ChangeCheckScope();
                float value = type == AnimatorControllerParameterType.Int
                    ? EditorGUI.IntField(area, label, (int)current)
                    : EditorGUI.FloatField(area, label, current);
                if (!edit.changed) return;
                foreach (var entry in entries)
                    entry.FindPropertyRelative(field).floatValue = Mathf.Clamp(value, min, max);
            }

            float previousWidth = EditorGUIUtility.labelWidth;
            try
            {
                if (boolean)
                {
                    string field = mode == "Random" ? "chance" : "value";
                    float current = first.FindPropertyRelative(field).floatValue;
                    using var edit = new EditorGUI.ChangeCheckScope();
                    float value;
                    if (mode == "Random")
                    {
                        EditorGUIUtility.labelWidth = 50;
                        rect.width -= 17;
                        value = EditorGUI.Slider(rect, "Chance", current * 100, 0, 100) / 100;
                        GUI.Label(new Rect(rect.xMax, rect.y, 17, rect.height), "%", EditorStyles.boldLabel);
                    }
                    else value = (BoolModes)EditorGUI.EnumPopup(rect, (int)current >= 1 ? BoolModes.True : BoolModes.False) == BoolModes.True ? 1 : 0;
                    if (edit.changed)
                        foreach (var entry in entries) entry.FindPropertyRelative(field).floatValue = value;
                    return;
                }
                bool integer = type == AnimatorControllerParameterType.Int;
                float upper = integer ? 255 : 1;
                EditorGUIUtility.labelWidth = range ? 27 : 37;
                if (!range)
                {
                    Number(rect, "value", "Value", integer && mode == "Set" ? 0 : -upper, upper);
                    return;
                }
                float oldMin = first.FindPropertyRelative("valueMin").floatValue;
                Number(rect, "valueMin", "Min", integer ? 0 : -1, upper);
                float lower = first.FindPropertyRelative("valueMin").floatValue;
                if (lower != oldMin)
                    foreach (var entry in entries)
                    {
                        var max = entry.FindPropertyRelative("valueMax");
                        if (max.floatValue < lower) max.floatValue = lower;
                    }
                rect.x += rect.width;
                Number(rect, "valueMax", "Max", lower, upper);
            }
            finally { EditorGUIUtility.labelWidth = previousWidth; }
        }

        private static void DrawDriverEntry(SerializedProperty[] entries, AnimatorController controller, string[] names)
        {
            var first = entries[0];
            string name = first.FindPropertyRelative("name").stringValue;
            var parameter = controller ? controller.parameters.FirstOrDefault(p => p.name == name) : null;
            if (controller && parameter == null)
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUILayout.LabelField("Parameter not found in Controller!", EditorStyles.miniLabel);
                    using var add = new EditorGUI.ChangeCheckScope();
                    var type = (AnimatorControllerParameterType)EditorGUILayout.EnumPopup(
                        (AnimatorControllerParameterType)(-1), GUILayout.Width(65));
                    if (add.changed) CreateDriverTarget(controller, entries, type);
                    else if (Event.current.type == EventType.Repaint)
                        GUI.Label(GUILayoutUtility.GetLastRect(), "Add", EditorStyles.miniLabel);
                }
            }
            var operation = first.FindPropertyRelative("type");
            bool sameMode = entries.All(e => e.FindPropertyRelative("type").intValue == operation.intValue);
            string mode = sameMode && operation.enumValueIndex >= 0 ? operation.enumNames[operation.enumValueIndex] : "";
            bool boolean = parameter?.type == AnimatorControllerParameterType.Bool ||
                           parameter?.type == AnimatorControllerParameterType.Trigger;
            bool integer = parameter?.type == AnimatorControllerParameterType.Int;
            bool typed = parameter != null && (mode == "Set" || mode == "Random" || mode == "Add" && !boolean);
            bool copy = mode == "Copy";
            bool trigger = parameter?.type == AnimatorControllerParameterType.Trigger;
            bool showRange = copy && !trigger && entries.All(e => e.FindPropertyRelative("convertRange").boolValue);
            if (copy && trigger)
                EditorGUILayout.HelpBox("Trigger parameters cannot be Copy destinations.", MessageType.Warning);
            if (copy && controller)
            {
                var sources = entries.Select(e => e.FindPropertyRelative("source").stringValue).Distinct().ToArray();
                var sourceTypes = controller.parameters.Where(p => sources.Contains(p.name)).Select(p => p.type).Distinct().ToArray();
                if (sourceTypes.Contains(AnimatorControllerParameterType.Trigger))
                    EditorGUILayout.HelpBox("Trigger parameters cannot be Copy sources.", MessageType.Warning);
                else if (parameter != null && !trigger && sourceTypes.Length == 1 && sourceTypes[0] != parameter.type)
                    EditorGUILayout.HelpBox($"Values convert from {sourceTypes[0]} to {parameter.type}.", MessageType.Info);
            }
            var field = first.Copy();
            var end = first.GetEndProperty();
            for (bool more = field.NextVisible(true); more && !SerializedProperty.EqualContents(field, end); more = field.NextVisible(false))
            {
                // Keep unknown SDK fields and mixed operations editable without guessing their semantics.
                if (copy)
                {
                    switch (field.name)
                    {
                        case "value": case "valueMin": case "valueMax": case "chance": case "preventRepeats": continue;
                        case "convertRange": if (trigger) continue; break;
                        case "sourceMin": case "sourceMax": case "destMin": case "destMax":
                            if (!showRange) continue;
                            break;
                    }
                }
                if (typed)
                {
                    switch (field.name)
                    {
                        case "preventRepeats": if (!integer || mode != "Random") continue; break;
                        case "value": if (mode == "Random" || parameter.type == AnimatorControllerParameterType.Trigger) continue; break;
                        case "chance": if (!boolean || mode != "Random") continue; break;
                        case "valueMin": case "valueMax": if (boolean || mode != "Random") continue; break;
                        case "source": case "convertRange": case "sourceMin": case "sourceMax":
                        case "destMin": case "destMax": continue;
                    }
                }
                var others = entries.Skip(1).Select(entry => entry.FindPropertyRelative(field.name)).ToArray();
                using var mixed = new MixedValueScope(others.Any(other => !SerializedProperty.DataEquals(field, other)));
                using var change = new EditorGUI.ChangeCheckScope();
                if (field.name == "name" || field.name == "source")
                {
                    string picked = Common.EditorGuiUtils.TextFieldDropDown(EditorGUILayout.GetControlRect(),
                        field.name == "name" ? (copy ? "Destination" : "Parameter") : "Source", field.stringValue, names);
                    if (!change.changed) continue;
                    if (field.name == "name")
                    {
                        SetDriverTarget(entries, picked, controller);
                        continue;
                    }
                    field.stringValue = picked;
                }
                else if (field.name == "type" && boolean)
                {
                    var options = DriverOperations(field, parameter.type, mode, out int selectedOperation);
                    int choice = EditorGUILayout.Popup("Type", selectedOperation, options);
                    if (!change.changed || choice < 0 || choice == selectedOperation) continue;
                    field.enumValueIndex = Array.IndexOf(field.enumNames, options[choice]);
                }
                else if (typed && field.name == "chance")
                {
                    float percent = EditorGUILayout.Slider("Chance (%)", field.floatValue * 100f, 0f, 100f);
                    if (!change.changed) continue;
                    field.floatValue = percent / 100f;
                }
                else if (typed && (field.name == "value" || field.name == "valueMin" || field.name == "valueMax"))
                {
                    float value;
                    if (boolean)
                        value = (BoolModes)EditorGUILayout.EnumPopup("Value", (int)field.floatValue >= 1 ? BoolModes.True : BoolModes.False) == BoolModes.True ? 1f : 0f;
                    else if (integer)
                        value = EditorGUILayout.IntSlider(field.displayName, (int)field.floatValue, mode == "Add" ? -255 : 0, 255);
                    else
                        value = EditorGUILayout.Slider(field.displayName, field.floatValue, -1f, 1f);
                    if (!change.changed) continue;
                    field.floatValue = value;
                }
                else
                {
                    EditorGUILayout.PropertyField(field);
                    if (!change.changed) continue;
                }
                foreach (var other in others) other.boxedValue = field.boxedValue;
                if (typed && mode == "Random" && (field.name == "valueMin" || field.name == "valueMax"))
                    foreach (var entry in entries)
                    {
                        var min = entry.FindPropertyRelative("valueMin");
                        var max = entry.FindPropertyRelative("valueMax");
                        if (max.floatValue < min.floatValue) max.floatValue = min.floatValue;
                    }
            }
        }

        private static void DrawAddDriverParameter(AnimatorState[] states, AnimatorController controller, bool includePartial)
        {
            using var footer = new EditorGUILayout.HorizontalScope();
            GUILayout.FlexibleSpace();
            if (!GUILayout.Button("Add Parameter", GUILayout.Width(110))) return;
            AppendDriverParameter(states, controller, includePartial);
            GUIUtility.ExitGUI();
        }

        internal static void RemoveDriverEntries(SerializedProperty[] entries, AnimatorState[] states)
        {
            foreach (var entry in entries)
            {
                var driver = entry.serializedObject;
                var list = driver.FindProperty("parameters");
                int index = Enumerable.Range(0, list.arraySize).First(i =>
                    list.GetArrayElementAtIndex(i).propertyPath == entry.propertyPath);
                list.DeleteArrayElementAtIndex(index);
                driver.ApplyModifiedProperties();
                if (list.arraySize != 0 || !(driver.targetObject is StateMachineBehaviour behaviour)) continue;
                // Keep standalone assets intact. Only remove a behaviour owned by a selected state.
                if (AssetDatabase.IsMainAsset(behaviour)) continue;
                foreach (var state in states)
                {
                    int at = state.IndexOfBehaviour(behaviour);
                    if (at < 0) continue;
                    state.RemoveBehaviourAt(at, true);
                    break;
                }
            }
        }

        /// <summary>Draws controls for editing parameter driver entries across selected states.</summary>
        internal static void DrawDriverControls(StateMachineBehaviour[] targets, AnimatorState[] states, AnimatorController controller,
            bool missingDrivers = false)
        {
            var drivers = targets.Select(t => new SerializedObject(t)).ToArray();
            try
            {
                using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
                {
                    GUILayout.Label("Shared VRCParameter Drivers", EditorStyles.boldLabel, GUILayout.MinWidth(0));
                    var locals = drivers.Select(d => d.FindProperty("localOnly")).ToArray();
                    bool allLocal = locals.Length > 0 && locals.All(l => l.boolValue);
                    int status = locals.Length == 0 ? 0 : allLocal ? 3 : locals.Any(l => l.boolValue) ? 2 : 1;
                    using (new EditorGUI.DisabledScope(locals.Length == 0))
                    using (new GUIColorScope(GUIColorScope.ColoringType.BG, status, Color.grey, Color.red, Color.yellow, Color.green))
                        if (GUILayout.Button(new GUIContent("Local Only", "Toggle Local Only on existing drivers in the selection"), GUILayout.Width(80)))
                            foreach (var local in locals) local.boolValue = !allLocal;
                }
                if (missingDrivers)
                {
                    foreach (var driver in drivers) driver.ApplyModifiedProperties();
                    DrawAddDriverParameter(states, controller, false);
                    return;
                }
                var lists = drivers.Select(d => d.FindProperty("parameters")).ToArray();
                var names = controller ? controller.parameters.Select(p => p.name).ToArray() : Array.Empty<string>();
                if (targets.Length == 1)
                {
                    showRawDriverList = EditorGUILayout.ToggleLeft("Show SDK list for reordering", showRawDriverList);
                    if (showRawDriverList)
                    {
                        EditorGUILayout.PropertyField(lists[0], true);
                        drivers[0].ApplyModifiedProperties();
                        return;
                    }
                }
                else
                {
                    includePartialDrivers = EditorGUILayout.ToggleLeft("Include unmatched and repeated entries", includePartialDrivers);
                    if (includePartialDrivers)
                        EditorGUILayout.HelpBox("Repeated names match by occurrence. Edits affect only the drivers containing that row.", MessageType.Info);
                }
                bool includePartial = targets.Length > 1 && includePartialDrivers;
                var rows = includePartial ? DriverRows(lists, true) : MatchingDriverRows(lists, controller);
                foreach (var (name, entries) in rows.ToArray())
                {
                    var first = entries[0];
                    var op = first.FindPropertyRelative("type");
                    string mode = op.enumValueIndex >= 0 ? op.enumNames[op.enumValueIndex] : "";
                    bool known = names.Contains(first.FindPropertyRelative("name").stringValue);
                    bool compact = !includePartial && known &&
                        (mode == "Set" || mode == "Random" || mode == "Add");
                    var row = EditorGUILayout.GetControlRect(false, 22);
                    // GetControlRect returns a placeholder during Layout. Use the view width in
                    // every event so Layout and Repaint allocate the same controls. Reserve
                    // space for the editor margins and the vertical scrollbar.
                    compact &= EditorGUIUtility.currentViewWidth >= 410;
                    if (compact) DrawCompactDriverRow(row, entries, controller, names);
                    else if (!known && controller && !first.isExpanded && EditorGUIUtility.currentViewWidth >= 410 && !includePartial)
                        DrawMissingDriverTarget(row, entries, controller, names);
                    else first.isExpanded = EditorGUI.Foldout(new Rect(row.x, row.y, row.width - 38, row.height),
                        first.isExpanded, name, true);
                    var remove = new Rect(row.xMax - 32, row.y + 2, 32, EditorGUIUtility.singleLineHeight);
                    if (GUI.Button(remove, new GUIContent("-", "Remove this entry from the matching drivers")))
                    {
                        Common.UndoGroup.Run(() => RemoveDriverEntries(entries, states));
                        GUIUtility.ExitGUI();
                    }
                    if (compact)
                    {
                        if (mode == "Random" && controller.parameters.Any(p => p.name == name && p.type == AnimatorControllerParameterType.Int))
                        {
                            var prevent = first.FindPropertyRelative("preventRepeats");
                            if (prevent != null)
                            {
                                using var edit = new EditorGUI.ChangeCheckScope();
                                EditorGUILayout.PropertyField(prevent);
                                if (edit.changed)
                                    foreach (var entry in entries.Skip(1))
                                        entry.FindPropertyRelative("preventRepeats").boolValue = prevent.boolValue;
                            }
                        }
                        continue;
                    }
                    if (!first.isExpanded) continue;
                    using (new EditorGUI.IndentLevelScope())
                        DrawDriverEntry(entries, controller, names);
                }
                DrawAddDriverParameter(states, controller, includePartial);
                foreach (var driver in drivers) driver.ApplyModifiedProperties();
            }
            finally { foreach (var driver in drivers) driver.Dispose(); }
        }
    }
}
