// Reconstructed from: reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/ControllerEditor.cs
//
// Ported region: the four helpers that sit either side of the three context accessors in
// ControllerEditor.ControllerContext.cs -- the two that pull a fresh value off the Animator
// window's graph when the cached one has gone stale, and the two change notifications the setters
// fire. The native layer view maintains its own category tree.
//
//   InstantiateAnnotation -> PullControllerFromGraph,         line 8353
//   DefineAnnotation      -> PullRootStateMachineFromGraph,   line 8305
//   FlushAnnotation       -> RefreshExitTransitionNames,      line 8382
//   RestartVisitor        -> RepaintContextViewers,           line 9655
//
// Line numbers are relative to the decompiled snapshot at the time of the port;
// the member names are the durable reference.
//
// ======================================== NOTES ================================================
//
// THE FILE NAME. This port wave requires new partials of ControllerEditor to be named
// ControllerEditor.LayerCategory*.cs so that two people adding files to this folder at once cannot
// collide. What the file actually holds is the context-change notifications; only their third
// sibling is about layer categories. The name is a collision rule, not a description.
//
// PullControllerFromGraph TESTS THE WINDOW BY REFERENCE, NOT BY UnityEngine.Object's OPERATOR. The
// decompiled body is `if ((object)GraphAccessors.Tool() != null)`, and the `(object)` is not ILSpy
// hedging: the IL does a plain reference comparison here, where the neighbouring members (8331,
// for one) call UnityEngine.Object's op_Inequality. The distinction is visible in exactly one case,
// a window that has been destroyed but whose managed wrapper is still alive: Unity's operator calls
// that null and a reference test does not. Transcribed as the IL has it, because the alternative
// silently changes which branch runs during a domain reload.
//
// RepaintContextViewers REPAINTS BY TYPE, NOT BY INSTANCE. It walks `repaintTargetTypes` -- the two
// window types this tool owns, declared in ControllerEditor.State.cs -- and repaints every live
// object of each, testing for EditorWindow first and Editor second because
// Resources.FindObjectsOfTypeAll returns both and neither derives from the other. It is called
// whenever the shown state machine changes, since both windows put that machine's name in their own
// chrome and neither is otherwise watching for it.
//
// ================================ DELIBERATE DEVIATION =========================================
//
// RefreshExitTransitionNames READS THE FIELD AND TOLERATES NULL. The shipped body (8387-8392) is
//
//     exitTransitionNames = (from t in RootStateMachine().anyStateTransitions
//                            where t.isExit select t.name).ToArray();
//
// -- it goes back through the property. The port reads the `rootStateMachine` field and yields an
// empty array when it is null. ApplyControllerAction calls it after an edit. The other caller is the RootStateMachine setter, immediately after it
// assigns that field, so for a non-null assignment the two read the same object and build the same
// array, except that the port skips missing transitions. They differ otherwise only when null is assigned over a non-null root: shipped, the property
// re-pulls from the graph, and either re-enters the setter with the graph's root or throws on
// `.anyStateTransitions` when the graph has none; here the names become empty and nothing is
// re-pulled until the next read of the property. The one reader, ControllerEditor.Window.cs's
// exit-transition strip, tests `RootStateMachine &&` first, which is that next read.
//
// THE ActiveStateMachine PULL HAS MOVED. SyncActiveStateMachine (8353-8356, RemoveAnnotation at
// port time) was ported here as PullActiveStateMachineFromGraph and is now inlined into the getter
// in ControllerEditor.ControllerContext.cs, which carries its MAP entry.
//
// Audit status: VERIFIED -- re-audited 2026-12-27 against the current export after the two code
// changes since the a81abe4 stamp (the removed pull and the null-tolerant notifier). Each member
// was compared statement for statement: PullControllerFromGraph with 8358-8364, including the
// `(object)` reference test on GraphAccessors.Tool; PullRootStateMachineFromGraph with 8310-8316;
// RepaintContextViewers with 9660-9678, EditorWindow tested before Editor, over the two-entry
// repaintTargetTypes at 6801; and RefreshExitTransitionNames with 8387-8392, where the only
// difference is the one under DELIBERATE DEVIATION. Each MAP line was confirmed to land on its
// member in the current snapshot.

using System.Linq;
using UnityEditor;
using UnityEngine;

namespace DreadScripts.ControllerEditor
{
    internal partial class ControllerEditor : EditorWindow
    {
        #region Pulling context off the graph

        /// <summary>
        /// Re-reads the edited controller from the Animator window.
        /// </summary>
        /// <remarks>
        /// Guarded on the window existing rather than on the controller being non-null, so closing
        /// the Animator window is *not* what clears the cached controller -- switching it to a
        /// different asset, or to none, is.
        /// </remarks>
        private static void PullControllerFromGraph()
        {
            if ((object)AnimatorGraphReflection.GraphAccessors.Tool != null)
            {
                ActiveController = AnimatorGraphReflection.GraphAccessors.AnimatorController;
            }
        }

        /// <summary>
        /// Re-reads the selected layer's state machine from the graph, which refreshes the
        /// exit-transition name cache if it has changed.
        /// </summary>
        /// <remarks>
        /// Reading <see cref="ActiveController"/> first is not just a guard: its own getter is what
        /// pulls the controller off the window, so this ordering is what makes a cold read of
        /// <see cref="RootStateMachine"/> resolve both values in one call.
        /// </remarks>
        private static void PullRootStateMachineFromGraph()
        {
            if (ActiveController)
            {
                RootStateMachine = AnimatorGraphReflection.GraphAccessors.RootStateMachine;
            }
        }

        #endregion

        #region Context change notifications

        /// <summary>
        /// Rebuilds <see cref="exitTransitionNames"/> from the root state machine's Any State
        /// transitions that target Exit. Fired when the root state machine changes.
        /// </summary>
        /// <remarks>
        /// These are the transitions that leave the layer altogether, and the window draws their
        /// names as a label strip so that behaviour reachable only from Any State is not invisible.
        /// </remarks>
        private static void RefreshExitTransitionNames()
        {
            exitTransitionNames = !rootStateMachine ? System.Array.Empty<string>() : rootStateMachine.anyStateTransitions
                .Where(t => t && t.isExit)
                .Select(t => t.name)
                .ToArray();
        }

        /// <summary>
        /// Repaints every live window and inspector of the tool's own types, so that anything showing
        /// the current state machine's name updates with it.
        /// </summary>
        private static void RepaintContextViewers()
        {
            foreach (System.Type targetType in repaintTargetTypes)
            {
                foreach (UnityEngine.Object found in Resources.FindObjectsOfTypeAll(targetType))
                {
                    if (found is EditorWindow window)
                    {
                        window.Repaint();
                    }
                    else if (found is Editor editor)
                    {
                        editor.Repaint();
                    }
                }
            }
        }

        #endregion
    }
}
