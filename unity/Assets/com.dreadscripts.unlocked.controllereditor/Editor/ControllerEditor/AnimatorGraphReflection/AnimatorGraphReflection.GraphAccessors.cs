// Reconstructed from: reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/AnimatorGraphReflection.cs
//   nested static class GraphAccessors -> GraphAccessors, line 114
//     cachedTool -> NOT PORTED, line 116 -- Tool reads Unity's active window on every access
//     static Tool() / Tool(EditorWindow)   -> Tool { get; set; },       lines 119, 129
//     static AnimatorController()          -> AnimatorController,       line 135
//     static StateMachineGraph()           -> StateMachineGraph,        line 145
//     static BlendTreeGraph()              -> BlendTreeGraph,           line 155
//     static StateMachineGraphGUI()        -> StateMachineGraphGUI,     line 165
//     static BlendTreeGraphGUI()           -> BlendTreeGraphGUI,        line 175
//     static ActiveGraph()                 -> ActiveGraph,              line 185
//     static ActiveGraphGUI()              -> ActiveGraphGUI,           line 199
//     static EdgeGUI()                     -> EdgeGUI,                  line 213
//     static ActiveStateMachine()          -> ActiveStateMachine,       line 223
//     static RootStateMachine()            -> RootStateMachine,         line 233
//     static ParentStateMachine()          -> ParentStateMachine,       line 243
//     static EntryNode()                   -> EntryNode,                line 253
//     static ExitNode()                    -> ExitNode,                 line 263
//     static AnyStateNode()                -> AnyStateNode,             line 273
//     static Nodes()                       -> Nodes,                    line 283
//     static Edges()                       -> Edges,                    line 294
//     static SelectedNodes()               -> SelectedNodes,            line 305
//     static SelectedEdges()               -> SelectedEdges,            line 316
//     static GraphDirtyCallback() / (Action) -> GraphDirtyCallback { get; set; }, lines 340, 346
//     static IsInBlendTree()               -> IsInBlendTree,            line 352
//     GetBreadCrumbs() -> NOT PORTED, line 362 -- inlined into IsInBlendTree and GetBreadCrumbTargets
//     static GetBreadCrumbTargets()        -> GetBreadCrumbTargets,     line 367
//     static GetTransitionToEdgeMap()      -> GetTransitionToEdgeMap,   line 382
// Line numbers are relative to the decompiled snapshot at the time of the port; the type and
// member names are the durable reference.
//
// Everything marked [SpecialName] in the decompiled source is a property accessor that the
// deobfuscation pass left as a method; those are restored to properties here, which is why the
// call sites read Tool rather than Tool().
//
// DELIBERATE DEVIATION
// Tool is not cached. The export keeps the first live window it found even after Unity's static tool
// moves to another Animator.
// SelectedEdges is empty while a blend tree is open. Unity keeps the state machine GUI's selected indices when
// a state's tree is opened. The export looks them up in the active graph (lines 294, 316-337), which is then
// the blend tree graph, so it can pick a blend tree edge and throw.
// ActiveStateMachine and RootStateMachine are null when the window has no breadcrumbs. Unity then leaves the
// previous layer's machines in the graph, and the export returns those (lines 223-241).
// SelectedEdges yields edges in selection order, skips repeated and out-of-range indices, and is empty
// when no graph is available. The export fills an unordered ConcurrentBag and returns null.
// GetBreadCrumbTargets takes its window as an argument instead of using Tool.
// GetTransitionToEdgeMap skips the default Entry arrow's null transition. The export indexes the
// dictionary with it, which throws. The port has no caller for this map.
//
// NOTES
// GuiFor and EdgesFor find the Animator window that owns a graph. ControllerFor, StateGraphFor, RootFor,
// MachineFor and SelectionFor are the original reads for a supplied window, graph or GUI. None has an
// export counterpart. Each Animator window owns its graphs and GUIs, so the lookup by graph is exact.
// Unity's graphDirtyCallback is static, so the window passed as its target is ignored.
//
// Audit status: VERIFIED -- 2026-12-28: every accessor was compared with export lines 114-394, and every
// reflected name and type was found in the decompiled UnityEditor.Graphs source. Not run in Unity.

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.Graphs;

namespace DreadScripts.ControllerEditor
{
    internal static partial class AnimatorGraphReflection
    {
        /// <summary>
        /// Reads the state of the open Animator window: which controller and state machine it is
        /// showing, the graph and graph GUI behind it, and what the user has selected.
        /// </summary>
        /// <remarks>
        /// Every accessor tolerates the window being closed by returning null rather than throwing,
        /// so callers can ask about the graph unconditionally and act only when there is one.
        /// </remarks>
        internal static class GraphAccessors
        {
            // Unity changes its active tool when focus moves between open Animators.
            /// <summary>Gets or sets the Animator window reference held by Unity.</summary>
            public static EditorWindow Tool
            {
                get => (EditorWindow)MemberRefs.tool.Member.GetValue(null);
                set => MemberRefs.tool.Member.SetValue(null, value);
            }

            /// <summary>The controller the window is showing, or null if it is closed.</summary>
            public static AnimatorController AnimatorController => ControllerFor(Tool);

            internal static AnimatorController ControllerFor(EditorWindow host) =>
                host ? (AnimatorController)MemberRefs.animatorController.Member.GetValue(host) : null;

            public static Graph StateMachineGraph => StateGraphFor(Tool);

            internal static Graph StateGraphFor(EditorWindow host) =>
                host ? (Graph)MemberRefs.stateMachineGraph.Member.GetValue(host) : null;

            public static Graph BlendTreeGraph
            {
                get
                {
                    if (Tool == null)
                    {
                        return null;
                    }

                    return (Graph)MemberRefs.blendTreeGraph.Member.GetValue(Tool);
                }
            }

            public static GraphGUI StateMachineGraphGUI
            {
                get
                {
                    if (Tool == null)
                    {
                        return null;
                    }

                    return (GraphGUI)MemberRefs.stateMachineGraphGUI.Member.GetValue(Tool);
                }
            }

            public static GraphGUI BlendTreeGraphGUI
            {
                get
                {
                    if (Tool == null)
                    {
                        return null;
                    }

                    return (GraphGUI)MemberRefs.blendTreeGraphGUI.Member.GetValue(Tool);
                }
            }

            /// <summary>
            /// Whichever of the two graphs the window is currently drawing.
            /// </summary>
            /// <remarks>
            /// The window keeps both graphs alive at once and swaps which one is drawn as the user
            /// walks into and out of a blend tree, so "the graph" always has to go through
            /// <see cref="IsInBlendTree"/>.
            /// </remarks>
            public static Graph ActiveGraph
            {
                get
                {
                    if (Tool == null)
                    {
                        return null;
                    }

                    if (IsInBlendTree)
                    {
                        return BlendTreeGraph;
                    }

                    return StateMachineGraph;
                }
            }

            /// <inheritdoc cref="ActiveGraph"/>
            public static GraphGUI ActiveGraphGUI
            {
                get
                {
                    if (Tool == null)
                    {
                        return null;
                    }

                    if (IsInBlendTree)
                    {
                        return BlendTreeGraphGUI;
                    }

                    return StateMachineGraphGUI;
                }
            }

            // Unity's static tool can refer to a different Animator window. Match the
            // actual graph, including immediately after a rebuild before node.graphGUI exists.
            internal static GraphGUI GuiFor(Graph graph)
            {
                if (!graph) return null;
                if (graph == StateMachineGraph) return StateMachineGraphGUI;
                foreach (var owner in UnityEngine.Resources.FindObjectsOfTypeAll(TypeResolvers.animatorControllerTool.ResolvedType))
                {
                    if (graph != (Graph)MemberRefs.stateMachineGraph.Member.GetValue(owner)) continue;
                    return (GraphGUI)MemberRefs.stateMachineGraphGUI.Member.GetValue(owner);
                }
                return null;
            }

            internal static IEdgeGUI EdgesFor(Graph graph)
            {
                var gui = GuiFor(graph);
                return gui ? (IEdgeGUI)MemberRefs.edgeGUI.Member.GetValue(gui) : null;
            }

            internal static AnimatorStateMachine RootFor(Graph graph) =>
                graph ? (AnimatorStateMachine)MemberRefs.rootStateMachine.Member.GetValue(graph) : null;

            internal static AnimatorStateMachine MachineFor(Graph graph) =>
                graph ? (AnimatorStateMachine)MemberRefs.m_ActiveStateMachine.Member.GetValue(graph) : null;

            /// <summary>
            /// The object that draws and selects transition arrows. Only the state machine graph has
            /// one; blend trees have no transitions.
            /// </summary>
            public static IEdgeGUI EdgeGUI
            {
                get
                {
                    if (StateMachineGraphGUI == null)
                    {
                        return null;
                    }

                    return (IEdgeGUI)MemberRefs.edgeGUI.Member.GetValue(StateMachineGraphGUI);
                }
            }

            /// <summary>The state machine the window is currently inside, or null if its layer has none.</summary>
            public static AnimatorStateMachine ActiveStateMachine => HasOpenMachine(Tool) ? MachineFor(StateMachineGraph) : null;

            /// <summary>The layer's own state machine, however deep the window has been navigated.</summary>
            public static AnimatorStateMachine RootStateMachine => HasOpenMachine(Tool) ? RootFor(StateMachineGraph) : null;

            // A layer without a state machine leaves the trail empty and the graph on the previous layer.
            internal static bool HasOpenMachine(EditorWindow host) =>
                host && ((IList)MemberRefs.m_BreadCrumbs.Member.GetValue(host)).Count > 0;

            /// <summary>The parent of <see cref="ActiveStateMachine"/>, or null at the root.</summary>
            public static AnimatorStateMachine ParentStateMachine
            {
                get
                {
                    if (StateMachineGraph == null)
                    {
                        return null;
                    }

                    return (AnimatorStateMachine)MemberRefs.parentStateMachine.Member.GetValue(StateMachineGraph);
                }
            }

            /// <summary>The Entry node of the state machine currently shown.</summary>
            public static GraphNodeRef EntryNode
            {
                get
                {
                    if (StateMachineGraph == null)
                    {
                        return null;
                    }

                    return new GraphNodeRef((Node)MemberRefs.m_EntryNode.Member.GetValue(StateMachineGraph));
                }
            }

            /// <inheritdoc cref="EntryNode"/>
            public static GraphNodeRef ExitNode
            {
                get
                {
                    if (StateMachineGraph == null)
                    {
                        return null;
                    }

                    return new GraphNodeRef((Node)MemberRefs.m_ExitNode.Member.GetValue(StateMachineGraph));
                }
            }

            /// <inheritdoc cref="EntryNode"/>
            public static GraphNodeRef AnyStateNode
            {
                get
                {
                    if (StateMachineGraph == null)
                    {
                        return null;
                    }

                    return new GraphNodeRef((Node)MemberRefs.m_AnyStateNode.Member.GetValue(StateMachineGraph));
                }
            }

            /// <summary>Every node drawn in the active graph, in the order the graph holds them.</summary>
            public static IEnumerable<GraphNodeRef> Nodes
            {
                get
                {
                    if (ActiveGraph == null)
                    {
                        return null;
                    }

                    return ((IList)MemberRefs.nodes.Member.GetValue(ActiveGraph))
                        .Cast<Node>()
                        .Select(n => new GraphNodeRef(n));
                }
            }

            /// <summary>
            /// Every edge in the active graph. The index of an edge here is what
            /// <see cref="IEdgeGUI.edgeSelection"/> refers to, so the order matters.
            /// </summary>
            public static IEnumerable<GraphEdgeRef> Edges
            {
                get
                {
                    if (ActiveGraph == null)
                    {
                        return null;
                    }

                    return ((IList)MemberRefs.edges.Member.GetValue(ActiveGraph))
                        .Cast<Edge>()
                        .Select(e => new GraphEdgeRef(e));
                }
            }

            /// <summary>The nodes the user has selected in the graph view.</summary>
            public static IEnumerable<GraphNodeRef> SelectedNodes => SelectionFor(ActiveGraphGUI);

            internal static IEnumerable<GraphNodeRef> SelectionFor(GraphGUI gui) =>
                gui ? ((IList)MemberRefs.selection.Member.GetValue(gui))
                    .Cast<Node>().Select(n => new GraphNodeRef(n)) : null;

            /// <summary>
            /// Resolve each selected transition arrow once, skipping stale indices after graph edits.
            /// The selection survives opening a blend tree, where no transition is shown, so it is empty there.
            /// </summary>
            public static IEnumerable<GraphEdgeRef> SelectedEdges
            {
                get
                {
                    var gui = EdgeGUI;
                    var graph = StateMachineGraph;
                    if (gui == null || !graph || IsInBlendTree) yield break;

                    var edges = (IList)MemberRefs.edges.Member.GetValue(graph);
                    var seen = new HashSet<int>();
                    foreach (int index in gui.edgeSelection)
                        if (index >= 0 && index < edges.Count && seen.Add(index))
                            yield return new GraphEdgeRef((Edge)edges[index]);
                }
            }

            /// <summary>
            /// The window's own callback for "the graph no longer matches the controller".
            /// </summary>
            /// <remarks>
            /// Exposed for both reading and writing so a caller can swap in its own handler, run a
            /// batch of edits, and put the original back — see the reflection restore scopes.
            /// </remarks>
            public static Action GraphDirtyCallback
            {
                get
                {
                    return (Action)MemberRefs.graphDirtyCallback.Member.GetValue(Tool);
                }
                set
                {
                    MemberRefs.graphDirtyCallback.Member.SetValue(Tool, value);
                }
            }

            /// <summary>
            /// True when the window has been navigated into a blend tree rather than a state machine.
            /// </summary>
            /// <remarks>
            /// Decided from the last breadcrumb, which is the only place the window records what it
            /// descended into. An empty trail means the window has nothing open at all.
            /// </remarks>
            public static bool IsInBlendTree
            {
                get
                {
                    var breadCrumbs = (IList)MemberRefs.m_BreadCrumbs.Member.GetValue(Tool);
                    if (breadCrumbs.Count == 0)
                    {
                        return false;
                    }

                    return !(MemberRefs.m_Target.Member.GetValue(breadCrumbs[breadCrumbs.Count - 1]) is AnimatorStateMachine);
                }
            }

            /// <summary>Reads the target of each breadcrumb in the supplied window, preserving navigation order.</summary>
            internal static UnityEngine.Object[] GetBreadCrumbTargets(EditorWindow host)
            {
                var breadCrumbs = (IList)MemberRefs.m_BreadCrumbs.Member.GetValue(host);
                if (breadCrumbs.Count == 0)
                {
                    return Array.Empty<UnityEngine.Object>();
                }

                UnityEngine.Object[] targets = new UnityEngine.Object[breadCrumbs.Count];
                for (int i = 0; i < breadCrumbs.Count; i++)
                {
                    targets[i] = (UnityEngine.Object)MemberRefs.m_Target.Member.GetValue(breadCrumbs[i]);
                }

                return targets;
            }

            /// <summary>
            /// Maps each transition in the active graph back to the edge it is drawn on.
            /// </summary>
            /// <remarks>
            /// Several transitions between the same two states share one arrow, so this is
            /// many-to-one; it exists because the graph only offers the opposite direction.
            /// </remarks>
            public static Dictionary<AnimatorTransitionBase, GraphEdgeRef> GetTransitionToEdgeMap()
            {
                Dictionary<AnimatorTransitionBase, GraphEdgeRef> map =
                    new Dictionary<AnimatorTransitionBase, GraphEdgeRef>();

                foreach (GraphEdgeRef edge in Edges)
                {
                    foreach (TransitionEditionInfo transition in edge.Transitions)
                    {
                        // Unity draws the default Entry arrow without a transition asset.
                        if (transition.transition) map[transition.transition] = edge;
                    }
                }

                return map;
            }
        }
    }
}
