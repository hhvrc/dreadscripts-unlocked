// Reconstructed from: reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/AnimatorGraphReflection.cs
//   nested class GraphEdgeRef -> GraphEdgeRef, line 587
//     edge                      -> edge,                     line 589
//     edgeInfoCached / edgeInfo -> edgeInfoCached / edgeInfo, lines 591-593
//     GetFromNode()             -> FromNode,                 line 596
//     GetToNode()               -> ToNode,                   line 602
//     GetFromSlot()             -> FromSlot,                 line 608
//     GetToSlot()               -> ToSlot,                   line 614
//     GetEdgeInfo()             -> EdgeInfo,                 line 620
//     HasTransition()           -> HasTransition,            line 631
//     HasMultipleTransitions()  -> HasMultipleTransitions,   line 636
//     GetTransitions()          -> Transitions,              line 642
//     GraphEdgeRef(Edge)        -> GraphEdgeRef(Edge),       line 648
//     implicit operator Edge    -> unchanged,                line 653
// Line numbers are relative to the decompiled snapshot at the time of the port; the type and
// member names are the durable reference.
//
// NOTES
// The [SpecialName] methods in the decompiled source are property accessors the deobfuscation pass
// left as methods; they are restored to properties here. MoveSerializer (line 659) is the
// compiler-generated body of the Transitions projection and has no separate port.
//
// DELIBERATE DEVIATION
// EdgeInfo asks the graph that owns the edge, from either slot's node. The export always asks
// GraphAccessors.StateMachineGraph(), which can belong to another open Animator window.
// Transitions returns an empty sequence when there is no EdgeInfo, where the export passes null to
// the reflected getter. It also omits the temporary transition behind this package's visual
// connections, which must not be edited as a controller transition.
//
// Audit status: VERIFIED -- 2026-12-28: every member was compared with export lines 587-663. GetEdgeInfo,
// HasTransition(AnimatorTransitionBase), hasMultipleTransitions and transitions match the decompiled
// UnityEditor.Graphs source. Its edge keys are node instance IDs, so only the owning graph can find an
// edge. Not run in Unity.

using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEditor.Animations;
using UnityEditor.Graphs;

namespace DreadScripts.ControllerEditor
{
    internal static partial class AnimatorGraphReflection
    {
        /// <summary>
        /// Refers to one arrow in the Animator graph, and to the transitions drawn on it.
        /// </summary>
        /// <remarks>
        /// An edge is not a transition: Unity collapses every transition between the same two nodes
        /// onto a single arrow, and keeps the list of them in a separate <c>EdgeInfo</c> record that
        /// only the graph can produce. That record is what <see cref="Transitions"/>,
        /// <see cref="HasTransition"/> and <see cref="HasMultipleTransitions"/> read, so it is fetched
        /// once per edge and remembered.
        /// </remarks>
        internal class GraphEdgeRef
        {
            public readonly Edge edge;

            private bool edgeInfoCached;

            private object edgeInfo;

            public GraphEdgeRef(Edge edge)
            {
                this.edge = edge;
            }

            /// <summary>The node this arrow leaves.</summary>
            public GraphNodeRef FromNode
            {
                get
                {
                    return new GraphNodeRef(edge.fromSlot.node);
                }
            }

            /// <summary>The node this arrow arrives at.</summary>
            public GraphNodeRef ToNode
            {
                get
                {
                    return new GraphNodeRef(edge.toSlot.node);
                }
            }

            public GraphSlotRef FromSlot
            {
                get
                {
                    return new GraphSlotRef(edge.fromSlot);
                }
            }

            public GraphSlotRef ToSlot
            {
                get
                {
                    return new GraphSlotRef(edge.toSlot);
                }
            }

            /// <summary>
            /// The graph's <c>EdgeInfo</c> record for this edge, asked for once and then remembered
            /// even if it came back null.
            /// </summary>
            internal object EdgeInfo
            {
                get
                {
                    if (!edgeInfoCached)
                    {
                        edgeInfoCached = true;
                        // EdgeInfo is local to the graph that drew this arrow. Unity's
                        // cached Animator can still point to another open controller.
                        var graph = edge.fromSlot?.node?.graph ?? edge.toSlot?.node?.graph;
                        if (graph) edgeInfo = MemberRefs.GetEdgeInfo.Member.Invoke(graph, new object[] { edge });
                    }

                    return edgeInfo;
                }
            }

            /// <summary>True when the given transition is one of those drawn on this arrow.</summary>
            public bool HasTransition(AnimatorTransitionBase transition)
            {
                return (bool)MemberRefs.HasTransition.Member.Invoke(EdgeInfo, new object[] { transition });
            }

            /// <summary>True when this arrow stands for more than one transition.</summary>
            public bool HasMultipleTransitions()
            {
                return (bool)MemberRefs.hasMultipleTransitions.Member.GetValue(EdgeInfo);
            }

            /// <summary>Every transition drawn on this arrow, in the order the graph lists them.</summary>
            public IEnumerable<TransitionEditionInfo> Transitions
            {
                get
                {
                    if (EdgeInfo == null) return Enumerable.Empty<TransitionEditionInfo>();
                    return ((IList)MemberRefs.transitions.Member.GetValue(EdgeInfo))
                        .Cast<object>()
                        .Select(context => new TransitionEditionInfo(context, this))
                        .Where(info => !HarmonyPatchManager.IsVisualTransition(info.transition));
                }
            }

            public static implicit operator Edge(GraphEdgeRef reference)
            {
                return reference.edge;
            }
        }
    }
}
