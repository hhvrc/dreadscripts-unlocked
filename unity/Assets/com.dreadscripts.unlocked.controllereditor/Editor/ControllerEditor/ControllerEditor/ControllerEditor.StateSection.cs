using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace DreadScripts.ControllerEditor
{
    internal partial class ControllerEditor
    {
        private static void DrawStateSection()
        {
            if (!stateSectionVisible || selectedStatesSerialized == null || selectedStates.Count == 0) return;
            var settings = EditorSettings.Instance;
            settings.showStateSettings.value = EditorGUILayout.Foldout(settings.showStateSettings,
                $"State settings ({selectedStates.Count})", true);
            if (settings.showStateSettings)
            {
                selectedStatesSerialized.Update();
                foreach (var path in new[] { "m_Name", "m_Tag", "m_Motion", "m_Speed", "m_SpeedParameterActive",
                    "m_SpeedParameter", "m_Mirror", "m_MirrorParameterActive", "m_MirrorParameter", "m_CycleOffset",
                    "m_CycleOffsetParameterActive", "m_CycleOffsetParameter", "m_TimeParameterActive", "m_TimeParameter",
                    "m_IKOnFeet", "m_WriteDefaultValues" })
                {
                    var property = selectedStatesSerialized.FindProperty(path);
                    if (property != null) EditorGUILayout.PropertyField(property);
                }
                selectedStatesSerialized.ApplyModifiedProperties();
                if (GUILayout.Button("Quick Toggle")) QuickToggleWindow.Open(selectedStates.ToArray());
            }
            if (!AnimatorTypeCache.IsVRCSDKAvailable()) return;
            settings.showVRCDrivers.value = EditorGUILayout.Foldout(settings.showVRCDrivers, "VRC Parameter Drivers", true);
            if (settings.showVRCDrivers) DrawBehaviours(AnimatorTypeCache.ParameterDriverType);
            settings.showVRCTracking.value = EditorGUILayout.Foldout(settings.showVRCTracking, "VRC Tracking Control", true);
            if (settings.showVRCTracking) DrawBehaviours(AnimatorTypeCache.TrackingControlType);
        }

        private static void DrawBehaviours(Type type)
        {
            if (type == null) return;
            var groups = selectedStates.Select(s => s.behaviours.Where(b => b && b.GetType() == type).ToArray()).ToArray();
            int shared = groups.Min(g => g.Length);
            if (groups.Any(g => g.Length != shared))
                EditorGUILayout.HelpBox("Only behaviours shared by all selected states are shown, matched by order.", MessageType.Info);
            for (int i = 0; i < shared; i++)
            {
                var targets = groups.Select(g => g[i]).ToArray();
                if (type == AnimatorTypeCache.TrackingControlType)
                {
                    using var tracking = new TrackingControlEditor(targets);
                    tracking.Draw();
                    continue;
                }
                using var serialized = new SerializedObject(targets);
                var property = serialized.GetIterator();
                bool enter = true;
                while (property.NextVisible(enter))
                {
                    enter = false;
                    if (property.name == "parameters" && targets.Length > 1)
                    {
                        DrawSharedParameters(targets);
                        continue;
                    }
                    if (property.name != "m_Script") EditorGUILayout.PropertyField(property, true);
                }
                serialized.ApplyModifiedProperties();
            }
            if (GUILayout.Button(shared == 0 ? "Add to missing states" : "Add to all states"))
                for (int i = 0; i < groups.Length; i++)
                    if (shared > 0 || groups[i].Length == 0) selectedStates[i].AddStateMachineBehaviour(type);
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
                    if (includePartial) label += $" ({occurrence.Count()}/{lists.Length} drivers)";
                    yield return (label, occurrence.Select(r => r.entry).ToArray());
                }
            }
        }

        private static bool includePartialDrivers;

        private static void DrawSharedParameters(StateMachineBehaviour[] targets)
        {
            var drivers = targets.Select(t => new SerializedObject(t)).ToArray();
            try
            {
                var lists = drivers.Select(d => d.FindProperty("parameters")).ToArray();
                EditorGUILayout.LabelField("Shared driver parameters", EditorStyles.boldLabel);
                includePartialDrivers = EditorGUILayout.ToggleLeft("Include unmatched and repeated entries", includePartialDrivers);
                if (includePartialDrivers)
                    EditorGUILayout.HelpBox("Repeated names match by occurrence. Edits affect only the drivers containing that row.", MessageType.Info);
                foreach (var (name, entries) in DriverRows(lists, includePartialDrivers))
                {
                    var first = entries[0];
                    first.isExpanded = EditorGUILayout.Foldout(first.isExpanded, name, true);
                    if (!first.isExpanded) continue;
                    using (new EditorGUI.IndentLevelScope())
                    {
                        var field = first.Copy();
                        var end = first.GetEndProperty();
                        for (bool more = field.NextVisible(true); more && !SerializedProperty.EqualContents(field, end); more = field.NextVisible(false))
                        {
                            if (field.name == "name") continue;
                            var others = entries.Skip(1).Select(entry => entry.FindPropertyRelative(field.name)).ToArray();
                            bool mixed = EditorGUI.showMixedValue;
                            EditorGUI.showMixedValue = others.Any(other => !SerializedProperty.DataEquals(field, other));
                            EditorGUI.BeginChangeCheck();
                            EditorGUILayout.PropertyField(field);
                            if (EditorGUI.EndChangeCheck())
                                foreach (var other in others) other.boxedValue = field.boxedValue;
                            EditorGUI.showMixedValue = mixed;
                        }
                    }
                }
                foreach (var driver in drivers) driver.ApplyModifiedProperties();
            }
            finally { foreach (var driver in drivers) driver.Dispose(); }
        }
    }
}
