// Reconstructed from: reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/ControllerEditor.cs
//
// The three accessors that answer "what is the tool looking at right now": which controller, which
// layer's state machine, and which sub-machine the graph has been navigated into. Almost every other
// member of the god class starts by asking one of them.
//
//   ActiveController   -> ActiveController,   line 7174
//   PatchMapper        -> the ActiveController setter,   line 7184
//   RootStateMachine   -> RootStateMachine,   line 7194
//   PrintMapper        -> the RootStateMachine setter,   line 7204
//   ActiveStateMachine -> ActiveStateMachine, line 7214
//   OrderInitializer   -> the ActiveStateMachine setter, line 7224
//   RemoveAnnotation   -> dissolved into the ActiveStateMachine getter, line 8353
//   SetStateMachinesPost -> SyncGraphContext, line 15110
//
// Line numbers are relative to the decompiled snapshot at the time of the port;
// the member names are the durable reference.
//
// DELIBERATE DEVIATION
// The ActiveController setter does not rebuild the layer categories. The shipped setter calls
// RebuildLayerCategories (7189, body at 15970). HarmonyPatchManager.Graph.cs owns the tree here:
// LayerPanel resets it when the controller or view changes, and LayerTreeChanged rebuilds it on
// layout when layer names, machines, tags or the category settings change. That covers the other
// shipped callers (15424-15819). The compact view toggle (15409) does not affect the tree. The names
// from RefreshCategoryNames (16048) are read when the layer menu opens. One result differs: a
// controller change closes the open category here, while the shipped rebuild reopens the same path
// if the new controller has it. No reason is recorded for that.
// The ActiveStateMachine getter pulls inline. SyncActiveStateMachine (8353-8356) is a one-statement
// helper with no other caller. The write still goes through the setter, so RepaintContextViewers
// still fires on a change.
//
// SyncGraphContext ignores every graph but the one in Unity's active Animator window
// (AnimatorControllerTool.tool). The shipped postfix (15110-15115) takes the machines from whichever
// window called it and the controller from the active one, so two open windows could mix. Its
// ApplyGraphBackground call is replaced by HarmonyPatchManager.Graph.GridBackground.
// SyncOpenGraph has no shipped counterpart. A layer change only resets the breadcrumbs, and Unity moves
// the graph when the Animator next draws, which a hidden tab does not do. SyncSelection calls it so the
// layer browser, which runs OnSelectionChange right after choosing a layer, sees the new layer at once.
//
// NOTES
// The getters refresh a value only when it is null or destroyed, as shipped. Changes arrive from three
// places: the Graph.SetStateMachines postfix in HarmonyPatchManager.Graph.cs, SyncOpenGraph, and
// OnSelectionChange, which also runs on focus. Unity calls SetStateMachines for each graph GUI event and
// when a sub-machine or breadcrumb is opened. The setters act only on a changed value, so the repeated
// calls do not repaint anything.
// The shipped members are properties that ILSpy renders as [SpecialName] methods. ActiveController
// is internal and the other two are private, as shipped.
// Setting the root machine to null is safe here because the notifier reads the field. That
// departure is recorded in ControllerEditor.LayerCategoryNotifications.cs.
//
// Audit status: PARTIAL -- the six accessors were compared with export 7174-7231 on 2026-12-28 and
// match except for the setter call above. SyncGraphContext was compared with 15110-15115, and
// SetStateMachines and UpdateStateMachineSelection were read in the decompiled 2022.3.22f1
// UnityEditor.Graphs. The closed category on a controller change is open. Not run in Unity.

using HarmonyLib;
using UnityEditor;
using UnityEditor.Animations;

namespace DreadScripts.ControllerEditor
{
    internal partial class ControllerEditor : EditorWindow
    {
        #region Controller context

        /// <summary>
        /// The controller the tool is editing: whatever the Animator window currently has open.
        /// </summary>
        /// <remarks>
        /// <para>
        /// This is the class's root question. The tool does not own a controller field that the user
        /// assigns -- it follows Unity's own Animator window, so that editing in the graph and
        /// editing in this window always act on the same asset. Everything downstream (the layer
        /// list, the parameter caches, every batch action) is derived from this value, which is why
        /// so many members open by testing it.
        /// </para>
        /// <para>
        /// It is written as a Unity object test rather than an explicit null comparison at the call
        /// sites -- <c>if (ActiveController)</c> -- so a controller that has been destroyed but whose
        /// C# wrapper is still alive reads as absent, which is the behaviour wanted here.
        /// </para>
        /// <para>
        /// The layer view detects changes to the active controller when drawing.
        /// </para>
        /// </remarks>
        internal static UnityEditor.Animations.AnimatorController ActiveController
        {
            get
            {
                if (!currentController)
                {
                    PullControllerFromGraph();
                }

                return currentController;
            }
            set
            {
                if (currentController != value)
                {
                    currentController = value;
                }
            }
        }

        /// <summary>
        /// The state machine of the layer the Animator window has selected -- the top of that layer,
        /// not wherever the user has since navigated to.
        /// </summary>
        /// <remarks>
        /// <para>
        /// The distinction from <see cref="ActiveStateMachine"/> is the whole point of having both.
        /// A layer's machine can contain sub-machines nested arbitrarily deep, and double-clicking
        /// one moves the graph inside it. Operations that mean "this layer" -- listing the
        /// transitions that leave it, auditing write-defaults across it -- must use this one, or they
        /// would silently narrow to whichever sub-machine happened to be open.
        /// </para>
        /// <para>
        /// Writing it is what refreshes <see cref="exitTransitionNames"/>, so the "these transitions
        /// leave this layer" strip tracks the selected layer without anything polling for it.
        /// </para>
        /// </remarks>
        private static AnimatorStateMachine RootStateMachine
        {
            get
            {
                if (!rootStateMachine)
                {
                    PullRootStateMachineFromGraph();
                }

                return rootStateMachine;
            }
            set
            {
                if (rootStateMachine != value)
                {
                    rootStateMachine = value;
                    RefreshExitTransitionNames();
                }
            }
        }

        /// <summary>
        /// The state machine the graph is actually showing, which is <see cref="RootStateMachine"/>
        /// until the user walks into a sub-machine and one of its descendants after that.
        /// </summary>
        /// <remarks>
        /// <para>
        /// This is the "you are here" value: it is what the window's title bar names, and what
        /// anything that adds or arranges nodes has to target, because a new state belongs to the
        /// machine on screen rather than to the layer as a whole. When it is null there is no graph
        /// open at all, and the title bar says so.
        /// </para>
        /// <para>
        /// Writing it repaints every window and inspector of the tool's own types, which is how both
        /// windows' chrome follows the graph without either of them subscribing to anything.
        /// </para>
        /// </remarks>
        private static AnimatorStateMachine ActiveStateMachine
        {
            get
            {
                if (!activeStateMachine)
                {
                    ActiveStateMachine = AnimatorGraphReflection.GraphAccessors.ActiveStateMachine;
                }

                return activeStateMachine;
            }
            set
            {
                if (activeStateMachine != value)
                {
                    activeStateMachine = value;
                    RepaintContextViewers();
                }
            }
        }

        /// <summary>
        /// Follows <paramref name="graph"/> if it belongs to Unity's active Animator window.
        /// Runs for every graph GUI event, so it must stay a no-op while nothing changed.
        /// </summary>
        internal static void SyncGraphContext(UnityEditor.Graphs.Graph graph)
        {
            var host = AnimatorGraphReflection.GraphAccessors.Tool;
            if (!graph || graph != AnimatorGraphReflection.GraphAccessors.StateGraphFor(host)) return;
            ActiveController = AnimatorGraphReflection.GraphAccessors.ControllerFor(host);
            if (!currentController) return;
            RootStateMachine = AnimatorGraphReflection.GraphAccessors.RootStateMachine;
            ActiveStateMachine = AnimatorGraphReflection.GraphAccessors.ActiveStateMachine;
        }

        /// <summary>
        /// Moves the active window's graph to its breadcrumbs without waiting for it to draw, then
        /// reads the context from it. Unity leaves the graph alone when it is already there.
        /// </summary>
        private static void SyncOpenGraph()
        {
            var host = AnimatorGraphReflection.GraphAccessors.Tool;
            if (!AnimatorGraphReflection.GraphAccessors.ControllerFor(host)) return;
            AccessTools.Method(host.GetType(), "UpdateStateMachineSelection")?.Invoke(host, null);
            SyncGraphContext(AnimatorGraphReflection.GraphAccessors.StateGraphFor(host));
        }

        #endregion
    }
}
