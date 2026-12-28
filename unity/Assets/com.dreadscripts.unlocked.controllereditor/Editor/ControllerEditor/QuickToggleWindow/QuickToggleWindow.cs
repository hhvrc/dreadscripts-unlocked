// Reconstructed from: reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/ControllerEditor.cs
//   nested class QuickToggleWindow -> lifted to a top-level type, line 4061
//
//   root                            -> root, line 4063
//   targets                         -> targets, line 4065
//   states                          -> states, line 4067
//   targetList                      -> targetList, line 4069
//   mergeModeColors                 -> mergeModeColors, line 4071
//   mergeMode                       -> mergeMode, line 4078
//   existingClipCount               -> existingClipCount, line 4080
//   mergePerState                   -> mergePerState, line 4082
//   hasExistingClips                -> hasExistingClips, line 4084
//   existingClipsExpanded           -> existingClipsExpanded, line 4086
//   labels                          -> labels, line 4088
//   UtilityWindowBase<>.title       -> Title, line 4096
//   CalculateWindowSize             -> CalculateWindowSize, line 4451
//   RefreshMergeMode                -> RefreshMergeMode, line 4456
//   ShowAt                          -> ShowAt(Vector2), line 4461
//   CreateFor                       -> CreateFor, line 4122, in QuickToggleWindow.ClipWriting.cs
//   UtilityWindowBase<>.OnCustomGUI -> OnCustomGUI, line 4310, in QuickToggleWindow.Gui.cs
//   OnCustomConfirm                 -> same, line 4400, in QuickToggleWindow.ClipWriting.cs
//
// Line numbers are relative to the decompiled snapshot at the time of the port; the member names
// are the durable reference.
//
// NOTES
// ShowAt(Vector2) has no caller in the port. The exported drop handler used it at line 17048. Open
// now passes the calculated size, raised to the 370x100 minimum, to the two-argument base method.
// CalculateWindowSize matches the export and does not allow for the invalid-target help box that
// QuickToggleWindow.Gui.cs adds, so that box can make the body scroll.
//
// Audit status: VERIFIED -- the eleven fields, Title, CalculateWindowSize, RefreshMergeMode and
// ShowAt(Vector2) were diffed statement by statement against export lines 4433-4466 and 4791-4804,
// including the label text, color order and size constants. The nested ternary in RefreshMergeMode
// became an if/else. This covers only the members declared in this file, not the sibling partials,
// whose behavior differs from the export. Static comparison, not run in Unity.

using System.Collections.Generic;
using System.Linq;
using UnityEditor.Animations;
using UnityEngine;

namespace DreadScripts.ControllerEditor
{
    /// <summary>
    /// The Quick Toggle window: given a set of animator states the user selected in the graph, it
    /// collects a list of scene objects to toggle and writes a constant curve for each of them into
    /// the clip on every one of those states.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The window only ever touches clips and states that already exist. Despite the name it does
    /// not create a layer, an expression parameter or an expressions-menu control — the caller in
    /// the main editor has already made the states, and this window fills in their motions.
    /// </para>
    /// <para>
    /// Each selected state carries its own merge-or-replace choice (<see cref="mergePerState"/>):
    /// merge adds the curves to the clip already on the state, replace swaps in a brand new clip.
    /// See <see cref="OnCustomConfirm"/> for exactly what that writes to disk.
    /// </para>
    /// </remarks>
    internal partial class QuickToggleWindow : UtilityWindowBase<QuickToggleWindow>
    {
        /// <summary>
        /// The transform the animated paths are made relative to — normally the avatar root, since
        /// that is what the animator resolves paths against.
        /// </summary>
        private Transform root;

        /// <summary>The rows of the list: one object, component and property per row.</summary>
        private List<ComponentQueue> targets;

        /// <summary>The states whose motions will be written.</summary>
        private List<AnimatorState> states;

        private ReorderableListHelper<ComponentQueue> targetList;

        /// <summary>
        /// Backgrounds for the summary button, indexed by <see cref="mergeMode"/>: green for merge,
        /// cyan for replace, yellow for a mixed selection.
        /// </summary>
        private static readonly Color[] mergeModeColors =
        {
            Color.green,
            Color.cyan,
            Color.yellow
        };

        /// <summary>
        /// Summary of <see cref="mergePerState"/>: 0 when every state merges, 1 when every state
        /// replaces, 2 when they disagree. Kept in step by <see cref="RefreshMergeMode"/>.
        /// </summary>
        private int mergeMode;

        /// <summary>
        /// How many of the selected states already had an <see cref="AnimationClip"/> when the
        /// window was opened.
        /// </summary>
        /// <remarks>
        /// This is a snapshot taken at creation and is never recomputed, so the count in the foldout
        /// header can disagree with the number of rows drawn beneath it if a state's motion changes
        /// while the window is open. That is the shipped behaviour.
        /// </remarks>
        private int existingClipCount;

        /// <summary>Per-state merge (true) or replace (false), parallel to <see cref="states"/>.</summary>
        private bool[] mergePerState;

        /// <summary>Whether any selected state has a clip at all; the merge UI is hidden if none do.</summary>
        private bool hasExistingClips;

        private bool existingClipsExpanded;

        /// <summary>
        /// Column labels for the window and the list rows.
        /// </summary>
        /// <remarks>
        /// Only <c>labels[0]</c> ("Root") is used. The remaining three describe the list columns and
        /// are unreferenced in the shipped build — the row drawer spells its labels out inline — but
        /// they are kept here as they document what each column means.
        /// </remarks>
        private static readonly GUIContent[] labels =
        {
            new GUIContent("Root", "Relative path root of the animation"),
            new GUIContent("Target", "Target GameObject or GameObject containing target Component"),
            new GUIContent("Component Index", "Which component to toggle. -1 is GameObject. 0 is Transform (Not toggleable)"),
            new GUIContent("Enabled", "What the toggled state is when animated")
        };

        internal override string Title => "CEditor QuickToggle";

        /// <summary>
        /// The size the window wants: a fixed frame plus one row per target, plus the help box and
        /// the existing-clips strip when those are shown.
        /// </summary>
        /// <remarks>
        /// At least one row is always allowed for, so an empty list still leaves room for the list's
        /// own "nothing here" placeholder.
        /// </remarks>
        internal Vector2 CalculateWindowSize()
        {
            return new Vector2(370f, 48 + 22 * Mathf.Max(1, targets.Count) + 28
                + (!string.IsNullOrEmpty(helpMessage) ? 38 : 0)
                + (hasExistingClips ? 32 : 0));
        }

        /// <summary>
        /// Recomputes the merge/replace/mixed summary from the per-state flags.
        /// </summary>
        internal void RefreshMergeMode()
        {
            if (mergePerState.All(b => b))
            {
                mergeMode = 0;
            }
            else
            {
                mergeMode = mergePerState.All(b => !b) ? 1 : 2;
            }
        }

        /// <summary>Shows the window at a screen position, sized to its content.</summary>
        internal void ShowAt(Vector2 screenPosition)
        {
            ShowAt(screenPosition, CalculateWindowSize());
        }
    }
}
