// Reconstructed from: e19f263:unity/Assets/com.dreadscripts.unlocked.controllereditor/Editor/ControllerEditor/TransitionSearch.cs
//
// NOTES
// Transition search and editing. Local implementation without an export counterpart. No transition
// search window, menu entry or query was found in the ControllerEditor export. Its closest feature
// edits the selected transitions through a SerializedObject (RefreshTransitionProperties,
// ControllerEditor.cs line 11551) and exposes the same ten settings: mute, solo, exit time and its
// flag, duration and its fixed flag, offset, interruption source, ordered interruption and self
// transition.
// This window differs by design. It applies only the checked settings to checked rows that pass the
// current filter, clamps duration and exit time to zero or more, and changes only mute and solo on
// entry and machine transitions. Synced layers are skipped because they reuse another layer's graph.
// Apply records Undo and marks assets dirty for mute, exit time flag and duration. OnGUI writes the
// other seven settings straight after it in the same event, so the same Undo record covers them.
// The Apply button is disabled when the controller is not open for edit. Apply itself does not check.
//
// Audit status: PARTIAL -- local code with no exported method to diff. On 2026-12-28 the export was
// searched again and Find, Apply, OnGUI and the ForEachTransition traversal were read in full.
// ControllerDefaultsSmoke covers a parameter search and a mute edit.
// No test was found for the seven settings written in OnGUI, the filters or the checked rows.
// Nothing was run.

using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace DreadScripts.ControllerEditor
{
    internal sealed class TransitionSearch : EditorWindow
    {
        [SerializeField] private AnimatorController controller;
        private readonly HashSet<AnimatorTransitionBase> selection = new HashSet<AnimatorTransitionBase>();
        private string query = "";
        private Vector2 scroll;
        private bool editMute, mute, editExit, exit, editDuration;
        private float duration;
        private int filter;
        private bool editSolo, solo, editFixed, fixedTime, editSelf, self, editOffset, editTime, editInterrupt, editOrder, order;
        private float offset, exitTime;
        private TransitionInterruptionSource interruption;

        internal static void Open(AnimatorController target)
        {
            var window = GetWindow<TransitionSearch>("Find transitions");
            window.controller = target;
            window.selection.Clear();
            window.Show();
        }

        internal static IEnumerable<(AnimatorTransitionBase edge, string text, bool any)> Find(AnimatorController target, string filter)
        {
            var rows = new List<(AnimatorTransitionBase, string, bool)>();
            foreach (var layer in target.layers)
            {
                if (!layer.stateMachine || layer.syncedLayerIndex >= 0) continue;
                layer.stateMachine.ForEachTransition(item =>
                {
                    var edge = item.transition;
                    if (!edge) return;
                    string text = $"{layer.name} / {item.SourceName} → {item.DestinationName}  {edge.name}  " +
                        string.Join(", ", edge.conditions.Select(c => c.parameter));
                    if (text.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0) rows.Add((edge, text, item.sourceType == AnimatorStateTransitionSet.TransitionSourceType.AnyTransition));
                });
            }
            return rows;
        }

        internal static void Apply(AnimatorTransitionBase[] edges, bool? muted, bool? hasExit, float? seconds)
        {
            Undo.RecordObjects(edges, "Edit transitions");
            foreach (var edge in edges)
            {
                if (muted.HasValue) edge.mute = muted.Value;
                if (edge is AnimatorStateTransition state)
                {
                    if (hasExit.HasValue) state.hasExitTime = hasExit.Value;
                    if (seconds.HasValue) state.duration = Mathf.Max(0, seconds.Value);
                }
                EditorUtility.SetDirty(edge);
            }
        }

        private void OnGUI()
        {
            if (!controller) return;
            GUILayout.Label(controller.name, EditorStyles.boldLabel);
            query = EditorGUILayout.TextField(query, EditorStyles.toolbarSearchField);
            filter = EditorGUILayout.Popup("Filter", filter, new[] { "All", "State", "Any State", "Entry or machine", "Muted", "Solo", "No conditions", "Exit" });
            var rows = Find(controller, query).Where(r => filter switch
            {
                1 => r.edge is AnimatorStateTransition && !r.any,
                2 => r.any,
                3 => r.edge is AnimatorTransition,
                4 => r.edge.mute,
                5 => r.edge.solo,
                6 => r.edge.conditions.Length == 0,
                7 => r.edge.isExit,
                _ => true
            }).ToArray();
            using (new GUILayout.HorizontalScope())
            {
                if (GUILayout.Button($"Select visible ({rows.Length})")) selection.UnionWith(rows.Select(r => r.edge));
                if (GUILayout.Button("Clear")) selection.Clear();
            }
            scroll = EditorGUILayout.BeginScrollView(scroll);
            foreach (var row in rows)
            {
                using (new GUILayout.HorizontalScope())
                {
                    if (GUILayout.Toggle(selection.Contains(row.edge), row.text)) selection.Add(row.edge);
                    else selection.Remove(row.edge);
                    if (GUILayout.Button("Inspect", GUILayout.Width(60))) Selection.activeObject = row.edge;
                }
            }
            EditorGUILayout.EndScrollView();
            using (new GUILayout.HorizontalScope())
            {
                editMute = GUILayout.Toggle(editMute, "Change mute");
                mute = GUILayout.Toggle(mute, "Muted");
            }
            using (new GUILayout.HorizontalScope())
            {
                editExit = GUILayout.Toggle(editExit, "Change exit time flag");
                exit = GUILayout.Toggle(exit, "Has exit time");
            }
            using (new GUILayout.HorizontalScope())
            {
                editDuration = GUILayout.Toggle(editDuration, "Change duration");
                duration = EditorGUILayout.FloatField(duration, GUILayout.Width(90));
            }
            void Flag(string name, ref bool edit, ref bool value)
            {
                using var row = new GUILayout.HorizontalScope();
                edit = GUILayout.Toggle(edit, "Change " + name);
                value = GUILayout.Toggle(value, name);
            }
            Flag("solo", ref editSolo, ref solo);
            Flag("fixed duration", ref editFixed, ref fixedTime);
            Flag("self transition", ref editSelf, ref self);
            Flag("ordered interruption", ref editOrder, ref order);
            using (new GUILayout.HorizontalScope())
            {
                editTime = GUILayout.Toggle(editTime, "Exit time");
                exitTime = EditorGUILayout.FloatField(exitTime, GUILayout.Width(60));
                editOffset = GUILayout.Toggle(editOffset, "Offset");
                offset = EditorGUILayout.FloatField(offset, GUILayout.Width(60));
            }
            using (new GUILayout.HorizontalScope())
            {
                editInterrupt = GUILayout.Toggle(editInterrupt, "Interruption");
                interruption = (TransitionInterruptionSource)EditorGUILayout.EnumPopup(interruption);
            }
            GUILayout.Label("Timing applies to state transitions in their existing units.", EditorStyles.wordWrappedMiniLabel);
            var visible = rows.Select(r => r.edge).Where(selection.Contains).Distinct().ToArray();
            bool editable = AssetDatabase.IsOpenForEdit(controller);
            if (!editable) EditorGUILayout.HelpBox("This controller is not open for edit.", MessageType.Info);
            using (new EditorGUI.DisabledScope(!editable || visible.Length == 0 || !(editMute || editExit || editDuration || editSolo || editFixed || editSelf || editOrder || editTime || editOffset || editInterrupt)))
                if (GUILayout.Button($"Apply to {visible.Length} checked visible transitions"))
                {
                    Apply(visible, editMute ? mute : (bool?)null, editExit ? exit : (bool?)null, editDuration ? duration : (float?)null);
                    foreach (var edge in visible)
                    {
                        if (editSolo) edge.solo = solo;
                        if (!(edge is AnimatorStateTransition s)) continue;
                        if (editFixed) s.hasFixedDuration = fixedTime;
                        if (editSelf) s.canTransitionToSelf = self;
                        if (editTime) s.exitTime = Mathf.Max(0, exitTime);
                        if (editOffset) s.offset = offset;
                        if (editInterrupt) s.interruptionSource = interruption;
                        if (editOrder) s.orderedInterruption = order;
                    }
                }
        }
    }
}
