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
            settings.showStateCount.value = EditorGUILayout.Foldout(settings.showStateCount, $"State Count: {nodes}", true);
            if (settings.showStateCount) DrawStateSelection(states, nodes);
            settings.showStateSettings.value = EditorGUILayout.Foldout(settings.showStateSettings,
                $"State settings ({states.Length})", true);
            if (settings.showStateSettings) DrawStateSettings(states);
            if (!AnimatorTypeCache.IsVRCSDKAvailable()) return;
            settings.showVRCDrivers.value = EditorGUILayout.Foldout(settings.showVRCDrivers, "VRC Parameter Drivers", true);
            if (settings.showVRCDrivers) DrawBehaviours(AnimatorTypeCache.ParameterDriverType);
            settings.showVRCTracking.value = EditorGUILayout.Foldout(settings.showVRCTracking, "VRC Tracking Control", true);
            if (settings.showVRCTracking) DrawBehaviours(AnimatorTypeCache.TrackingControlType);
        }

        private static void DrawStateSelection(AnimatorState[] states, int nodes)
        {
            if (nodes == 0)
            {
                GUILayout.Label("Selected 0 States", EditorUtils.styles.centeredBoldRichLabel);
                EditorGUILayout.Space();
                GUILayout.Space(37f);
                return;
            }
            var machine = ActiveStateMachine;
            using (new GUILayout.HorizontalScope())
            {
                GUILayout.FlexibleSpace();
                using (new EditorGUI.DisabledScope(!machine))
                    if (GUILayout.Button("Out", GUILayout.Width(34f)))
                    {
                        var outgoing = states.SelectMany(s => s.transitions).Cast<AnimatorTransitionBase>();
                        if (entryNodeSelected) outgoing = outgoing.Concat(machine.entryTransitions);
                        if (anyStateNodeSelected) outgoing = outgoing.Concat(AnyStateTransitionsInto(machine));
                        AddToSelection(outgoing);
                    }
                GUILayout.Label($"Selected {nodes} States", EditorUtils.styles.centeredBoldRichLabel, GUILayout.Width(140f));
                using (new EditorGUI.DisabledScope(!machine))
                    if (GUILayout.Button("In", GUILayout.Width(34f)))
                        AddToSelection(machine.states.SelectMany(c => c.state.transitions)
                            .Where(t => (t.destinationState && states.Contains(t.destinationState)) || (exitNodeSelected && t.isExit)));
                GUILayout.FlexibleSpace();
            }

            foreach (var state in states)
                using (new GUILayout.HorizontalScope(GUI.skin.box))
                {
                    if (DeselectButton()) Selection.objects = Selection.objects.Where(o => o != state).ToArray();
                    using (new EditorGUI.DisabledScope(!state.motion))
                        if (EditorUtils.Button(EditorUtils.contents.animationClip, EditorUtils.styles.paddedBox, GUILayout.Width(17f)))
                            EditorGUIUtility.PingObject(state.motion);
                    var incoming = !machine ? new AnimatorTransitionBase[0] : machine.states
                        .SelectMany(c => c.state.transitions).Cast<AnimatorTransitionBase>()
                        .Concat(AnyStateTransitionsInto(machine))
                        .Concat(machine.entryTransitions)
                        .Concat(machine.stateMachines.SelectMany(c => machine.GetStateMachineTransitions(c.stateMachine)))
                        .Where(t => t.destinationState == state).ToArray();
                    DrawNodeLinks(state.name, state.transitions, incoming);
                }

            if (entryNodeSelected) DrawSpecialNode("Entry", AnimatorGraphReflection.TypeResolvers.entryNode.ResolvedType,
                ref entryNodeSelected, machine ? machine.entryTransitions : null, null);
            if (anyStateNodeSelected) DrawSpecialNode("Any State", AnimatorGraphReflection.TypeResolvers.anyStateNode.ResolvedType,
                ref anyStateNodeSelected, machine ? AnyStateTransitionsInto(machine) : null, null);
            if (exitNodeSelected) DrawSpecialNode("Exit", AnimatorGraphReflection.TypeResolvers.exitNode.ResolvedType,
                ref exitNodeSelected, null, exitNodeIncomingTransitions);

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
            return root.anyStateTransitions
                .Where(t => machine.states.Any(c => c.state == t.destinationState))
                .Cast<AnimatorTransitionBase>().ToArray();
        }

        private static void AddToSelection(System.Collections.Generic.IEnumerable<AnimatorTransitionBase> transitions)
        {
            Selection.objects = Selection.objects.Concat(transitions.Cast<UnityEngine.Object>()).Distinct().ToArray();
        }

        private static bool DeselectButton() =>
            EditorUtils.Button(EditorUtils.contents.deselect, EditorUtils.styles.centeredIcon, GUILayout.Width(17f));

        private static void DrawNodeLinks(string name, AnimatorTransitionBase[] outgoing, AnimatorTransitionBase[] incoming)
        {
            GUILayout.FlexibleSpace();
            using (new EditorGUI.DisabledScope(outgoing == null || outgoing.Length == 0))
                if (GUILayout.Button("Out", GUILayout.Width(34f))) AddToSelection(outgoing);
            GUILayout.Label(new GUIContent(name.Length <= 18 ? name : name.Substring(0, 15) + "...", name),
                EditorUtils.styles.centeredBoldRichLabel, GUILayout.Width(140f));
            using (new EditorGUI.DisabledScope(incoming == null || incoming.Length == 0))
                if (GUILayout.Button("In", GUILayout.Width(34f))) AddToSelection(incoming);
            GUILayout.FlexibleSpace();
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
                DrawNodeLinks(name, outgoing, incoming);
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
            var tool = AnimatorGraphReflection.GraphAccessors.Tool;
            if (tool) rebuildGraphMethod?.Invoke(tool, new object[] { false });
        }

        private static void DrawStateSettings(AnimatorState[] states)
        {
            var serialized = selectedStatesSerialized;
            if (states.Length == 0 || serialized == null || states.Length != selectedStates.Count)
            {
                using (new EditorGUI.DisabledScope(true))
                {
                    EditorGUILayout.TextField("Name", "");
                    EditorGUILayout.TextField("Tag", "");
                    EditorGUILayout.ObjectField("Motion", null, typeof(Motion), false);
                }
                return;
            }

            serialized.Update();
            var stateName = serialized.FindProperty("m_Name");
            using (new MixedValueScope(stateName))
            {
                EditorGUI.BeginChangeCheck();
                string renamed = EditorGUILayout.DelayedTextField("Name", stateName.stringValue);
                if (EditorGUI.EndChangeCheck() && !string.IsNullOrWhiteSpace(renamed) && ActiveStateMachine)
                {
                    RenameStates(ActiveStateMachine, states, renamed);
                    serialized.Update();
                }
            }
            EditorGUILayout.PropertyField(serialized.FindProperty("m_Tag"), new GUIContent("Tag"));
            EditorGUILayout.PropertyField(serialized.FindProperty("m_Motion"), new GUIContent("Motion"));
            EditorGUILayout.PropertyField(serialized.FindProperty("m_Speed"), new GUIContent("Speed"));
            DrawStateParameter(serialized, "Multiplier", null, "m_SpeedParameter", floatParameterNames);
            DrawStateParameter(serialized, "Motion Time", null, "m_TimeParameter", floatParameterNames);
            DrawStateParameter(serialized, "Mirror", "m_Mirror", "m_MirrorParameter", boolParameterNames);
            DrawStateParameter(serialized, "Cycle Offset", "m_CycleOffset", "m_CycleOffsetParameter", floatParameterNames);
            EditorGUILayout.PropertyField(serialized.FindProperty("m_WriteDefaultValues"), new GUIContent("Write Defaults"));
            EditorGUILayout.PropertyField(serialized.FindProperty("m_IKOnFeet"), new GUIContent("Foot IK"));
            serialized.ApplyModifiedProperties();
            if (GUILayout.Button("Quick Toggle")) QuickToggleWindow.Open(selectedStates.ToArray());
        }

        private static void DrawStateParameter(SerializedObject serialized, string label, string valuePath,
            string parameterPath, string[] suggestions)
        {
            var parameter = serialized.FindProperty(parameterPath);
            var active = serialized.FindProperty(parameterPath + "Active");
            using (new GUILayout.HorizontalScope())
            {
                if (active.boolValue || active.hasMultipleDifferentValues)
                {
                    using (new MixedValueScope(parameter))
                    {
                        EditorGUI.BeginChangeCheck();
                        string picked = EditorUtils.TextFieldDropDown(EditorGUILayout.GetControlRect(), label,
                            parameter.stringValue, suggestions ?? new string[0]);
                        if (EditorGUI.EndChangeCheck()) parameter.stringValue = picked;
                    }
                }
                else if (valuePath != null)
                    EditorGUILayout.PropertyField(serialized.FindProperty(valuePath), new GUIContent(label));
                else
                    EditorGUILayout.LabelField(label);

                using (new MixedValueScope(active))
                {
                    EditorGUI.BeginChangeCheck();
                    bool use = EditorGUILayout.ToggleLeft("Parameter", active.boolValue, GUILayout.Width(90f));
                    if (EditorGUI.EndChangeCheck()) active.boolValue = use;
                }
            }
        }

        internal static void DrawBehaviours(Type type)
        {
            if (type == null) return;
            var states = selectedStates.Where(s => s).ToArray();
            var groups = states.Select(s => s.behaviours.Where(b => b && b.GetType() == type).ToArray()).ToArray();
            bool tracking = type == AnimatorTypeCache.TrackingControlType;
            if (states.Length == 0 || groups.Any(g => g.Length == 0))
            {
                using var disabled = new EditorGUI.DisabledScope(states.Length == 0);
                if (!tracking && GUILayout.Button("Add Parameter"))
                {
                    AppendDriverParameter(states, ActiveController);
                    GUIUtility.ExitGUI();
                }
                using var header = new GUILayout.HorizontalScope("in bigtitle");
                if (GUILayout.Button(tracking ? "Add Tracking to Selected States" : "Add to missing states"))
                {
                    for (int i = 0; i < states.Length; i++)
                        if (groups[i].Length == 0) CreateBehaviour(states[i], type);
                    GUIUtility.ExitGUI();
                }
                return;
            }
            var targets = groups.SelectMany(g => g).Distinct().ToArray();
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
            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Add driver parameter");
            try
            {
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
                Undo.CollapseUndoOperations(group);
            }
            catch
            {
                Undo.RevertAllDownToGroup(group);
                throw;
            }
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
            foreach (var entry in entries)
                entry.FindPropertyRelative("name").stringValue = name;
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

        private static string[] DriverOperations(SerializedProperty op, AnimatorControllerParameterType? type)
        {
            if (type != AnimatorControllerParameterType.Bool && type != AnimatorControllerParameterType.Trigger)
                return op.enumNames;
            return op.enumNames.Where(n => n != "Add" && (n != "Copy" || type != AnimatorControllerParameterType.Trigger)).ToArray();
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
            var options = DriverOperations(operation, type);
            int choice = EditorGUI.Popup(rect, Array.IndexOf(options, mode), options);
            if (choice >= 0 && options[choice] != mode)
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
                    else value = (BoolModes)EditorGUI.EnumPopup(rect, current == 1 ? BoolModes.True : BoolModes.False) == BoolModes.True ? 1 : 0;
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
                    string picked = EditorUtils.TextFieldDropDown(EditorGUILayout.GetControlRect(),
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
                    var options = DriverOperations(field, parameter.type);
                    int choice = EditorGUILayout.Popup("Type", Array.IndexOf(options, mode), options);
                    if (!change.changed || choice < 0) continue;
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
                        value = (BoolModes)EditorGUILayout.EnumPopup("Value", field.floatValue == 1f ? BoolModes.True : BoolModes.False) == BoolModes.True ? 1f : 0f;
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

        internal static void DrawDriverControls(StateMachineBehaviour[] targets, AnimatorState[] states, AnimatorController controller)
        {
            var drivers = targets.Select(t => new SerializedObject(t)).ToArray();
            try
            {
                var lists = drivers.Select(d => d.FindProperty("parameters")).ToArray();
                var names = controller ? controller.parameters.Select(p => p.name).ToArray() : Array.Empty<string>();
                using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
                {
                    GUILayout.Label("Shared VRCParameter Drivers", EditorStyles.boldLabel, GUILayout.MinWidth(0));
                    var locals = drivers.Select(d => d.FindProperty("localOnly")).ToArray();
                    bool allLocal = locals.All(l => l.boolValue);
                    using (new GUIColorScope(GUIColorScope.ColoringType.BG,
                        allLocal ? 2 : locals.Any(l => l.boolValue) ? 1 : 0, Color.red, Color.yellow, Color.green))
                        if (GUILayout.Button("Local Only", GUILayout.Width(90)))
                            foreach (var local in locals) local.boolValue = !allLocal;
                }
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
                var rows = targets.Length > 1 && includePartialDrivers
                    ? DriverRows(lists, true) : MatchingDriverRows(lists, controller);
                foreach (var (name, entries) in rows.ToArray())
                {
                    var first = entries[0];
                    var op = first.FindPropertyRelative("type");
                    string mode = op.enumValueIndex >= 0 ? op.enumNames[op.enumValueIndex] : "";
                    bool compact = (targets.Length == 1 || !includePartialDrivers) &&
                        names.Contains(first.FindPropertyRelative("name").stringValue) &&
                        (mode == "Set" || mode == "Random" || mode == "Add");
                    var row = EditorGUILayout.GetControlRect(false, 22);
                    // GetControlRect returns a placeholder during Layout. Use the view width in
                    // every event so Layout and Repaint allocate the same controls. Reserve
                    // space for the editor margins and the vertical scrollbar.
                    compact &= EditorGUIUtility.currentViewWidth >= 410;
                    if (compact) DrawCompactDriverRow(row, entries, controller, names);
                    else first.isExpanded = EditorGUI.Foldout(new Rect(row.x, row.y, row.width - 38, row.height),
                        first.isExpanded, name, true);
                    var remove = new Rect(row.xMax - 32, row.y + 2, 32, EditorGUIUtility.singleLineHeight);
                    if (GUI.Button(remove, new GUIContent("-", "Remove this entry from the matching drivers")))
                    {
                        foreach (var entry in entries)
                        {
                            var list = entry.serializedObject.FindProperty("parameters");
                            int at = Enumerable.Range(0, list.arraySize).First(i =>
                                list.GetArrayElementAtIndex(i).propertyPath == entry.propertyPath);
                            list.DeleteArrayElementAtIndex(at);
                        }
                        foreach (var driver in drivers) driver.ApplyModifiedProperties();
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
                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.FlexibleSpace();
                    if (GUILayout.Button("Add Parameter", GUILayout.Width(110)))
                    {
                        AppendDriverParameter(states, controller, targets.Length > 1 && includePartialDrivers);
                        GUIUtility.ExitGUI();
                    }
                }
                foreach (var driver in drivers) driver.ApplyModifiedProperties();
            }
            finally { foreach (var driver in drivers) driver.Dispose(); }
        }
    }
}
