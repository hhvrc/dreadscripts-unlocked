// Reconstructed from: reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/ControllerEditor.cs
//
//   RenameStates -> RenameStates, line 13518
//
// Line numbers are relative to the decompiled snapshot at the time of the port;
// the member names are the durable reference.
//
// NOTES
// RenameStates is called by DrawStateRename below and by the State Settings name field in
// ControllerEditor.StateSection.cs. MakeUniqueStateName runs inside the loop, after each earlier
// assignment, so several states given one name are numbered. A state that already has the typed name
// is skipped. All records share the export's "Rename States" label.
//
// DrawStateRename replaces the rename block of smethod_7 (lines 16944-16980) and the overlay setup at
// lines 16296-16303.
//
// A rename belongs to a state in one graph. The state survives a graph rebuild, which replaces every
// node. The graph check keeps a second Animator window from drawing the same field.
//
// InstallGraphTools subscribes CommitStateRename to Selection.selectionChanged and CancelStateRename to
// Undo.undoRedoPerformed, and RemoveAllPatches removes both. A selection change therefore commits with
// the Controller Editor window closed, as in the export, which subscribes SyncSelection there (lines
// 7556-7557). A click on empty graph space does not end the rename while the state stays selected,
// because Unity leaves Selection alone (GraphGUI.UpdateUnitySelection skips an empty list). The export
// has the same limit.
//
// DELIBERATE DEVIATION
// * Undo and Redo cancel the rename at once. RenameOverlay cancels only when the field is next drawn,
//   which never happens if the state is gone. The overlay is dropped because its private undo flag
//   outlives Clear and would cancel the next rename.
// * The machine and states are captured when the rename begins. The export reads the active machine
//   and selection when it ends.
// * F2 is ignored while a text field is active or the machine is being graph-edited, and a
//   whitespace-only name is rejected.
// * Return, KeypadEnter and Escape are consumed, as RenameOverlay.OnGUI does itself.
// * OnEvent runs before OnGUI, the order RenameOverlay asks for. The export runs OnGUI first and
//   restores the name around it for every selected node but the first.
// * When OnGUI or OnEvent ends the rename, the callback runs with UserAcceptedRename. The export
//   ignores the result, so a name the overlay itself accepts is lost there.
// * The typed "\n" becomes a newline on every accepted rename, not only on Return and KeypadEnter.
//
// Audit status: PARTIAL -- RenameStates matches lines 13518-13528. DrawStateRename and the wrapper were
// checked on 2026-12-28 against RenameOverlay in Unity 2022.3.22f1. The field rect equals the export's
// for the note, Square and Square Big styles. Open: for Big its y is fixed at 25, while the export uses
// 5 if the skin's node style is top aligned. That alignment is in Unity's skin asset. Not run in Unity.

using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;

namespace DreadScripts.ControllerEditor
{
    internal partial class ControllerEditor : EditorWindow
    {
        /// <summary>Graph whose node shows the rename field.</summary>
        private static UnityEditor.Graphs.Graph stateRenameGraph;

        /// <summary>Applies the typed name if a rename is in progress.</summary>
        internal static void CommitStateRename() => stateRenameOverlay?.EndRename(acceptChanges: true);

        /// <summary>Discards the rename in progress, if any, together with its overlay.</summary>
        internal static void CancelStateRename()
        {
            stateRenameOverlay?.EndRename(acceptChanges: false);
            stateRenameOverlay = null;
        }

        internal static bool DrawStateRename(AnimatorState state, Rect field, UnityEditor.Graphs.Node node)
        {
            var e = Event.current;
            if (e.type == EventType.KeyDown && e.keyCode == KeyCode.F2 && !EditorGUIUtility.editingTextField &&
                Selection.Contains(state))
            {
                var machine = AnimatorGraphReflection.GraphAccessors.MachineFor(node.graph);
                if (!machine || EditingGraph(machine)) return false;
                // The previous state may no longer be on screen. BeginRename refuses a second rename.
                CommitStateRename();
                var states = machine.states.Select(c => c.state).Where(s => s && Selection.Contains(s)).ToArray();
                stateRenameOverlay ??= new RenameOverlayWrapper();
                var overlay = stateRenameOverlay;
                overlay.onEndRename = accepted =>
                {
                    if (!accepted || !machine || string.IsNullOrWhiteSpace(overlay.Name)) return;
                    RenameStates(machine, states.Where(s => s), overlay.Name.Replace("\\n", "\n"));
                };
                overlay.BeginRename(field, state.name, state.GetInstanceID(), 0);
                stateRenameGraph = node.graph;
                e.Use();
            }
            var edit = stateRenameOverlay;
            if (edit == null || !edit.IsRenaming || edit.UserData != state.GetInstanceID() ||
                stateRenameGraph != node.graph) return false;
            if (e.type == EventType.KeyDown && (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter ||
                e.keyCode == KeyCode.Escape))
            {
                edit.EndRename(e.keyCode != KeyCode.Escape);
                e.Use();
                return true;
            }
            if (!edit.OnEvent() || !edit.OnGUI(GUI.skin.textArea))
            {
                edit.onEndRename?.Invoke(edit.UserAcceptedRename);
                edit.Clear();
            }
            return true;
        }

        #region State renaming

        /// <summary>
        /// Renames every state in <paramref name="states"/> to <paramref name="name"/>, made unique
        /// within <paramref name="stateMachine"/>.
        /// </summary>
        /// <param name="stateMachine">
        /// The machine the new names must be unique within -- the one the graph is showing, not
        /// necessarily the layer root.
        /// </param>
        /// <param name="states">The states to rename. Iterated in order, which decides which one
        /// gets the unnumbered name.</param>
        /// <param name="name">The name the user typed.</param>
        /// <remarks>
        /// States already carrying <paramref name="name"/> are skipped outright, so re-confirming a
        /// rename is a no-op rather than a numbering pass. See the file header.
        /// </remarks>
        private static void RenameStates(AnimatorStateMachine stateMachine, IEnumerable<AnimatorState> states, string name)
        {
            foreach (AnimatorState state in states)
            {
                if (state.name != name)
                {
                    Undo.RecordObject(state, "Rename States");

                    // Asked per state, inside the loop: each rename is visible to the next call,
                    // which is what numbers the duplicates instead of colliding them.
                    state.name = stateMachine.MakeUniqueStateName(name);
                }
            }
        }

        #endregion
    }
}
