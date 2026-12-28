// Reconstructed from: reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/AnimatorGraphReflection.cs
//   nested readonly struct GraphSlotRef -> GraphSlotRef, line 775
//     slot        -> slot,        line 777
//     Node()      -> Node,        line 782
//     Edges()     -> Edges,       line 788
//     constructor -> GraphSlotRef(Slot), line 793
//   TestStruct    -> NOT PORTED, line 779 -- obfuscator scaffolding: a never-assigned object field,
//                    read only by IncludeStruct below. It carries no behaviour.
//   IncludeStruct -> NOT PORTED, line 798 -- obfuscator scaffolding: returns `TestStruct == null`,
//                    a constant true, and nothing calls it.
// Line numbers are relative to the decompiled snapshot at the time of the port; the type and
// member names are the durable reference.
//
// Audit status: VERIFIED -- rechecked 2026-12-27 against the current export, lines 781-808. The
// field, both accessors and the constructor match statement for statement. All seven line numbers
// were one too low: the dce177d re-snapshot left the file one line longer above this struct (840 to
// 841 lines) and the struct itself byte-identical. Each number now lands on its declaration.
// TestStruct is never assigned and IncludeStruct has no caller anywhere in the export.

using System.Collections.Generic;
using System.Linq;
using UnityEditor.Graphs;

namespace DreadScripts.ControllerEditor
{
    internal static partial class AnimatorGraphReflection
    {
        /// <summary>
        /// Refers to one connection point on a graph node — the stub an arrow is anchored to.
        /// </summary>
        internal readonly struct GraphSlotRef
        {
            public readonly Slot slot;

            public GraphSlotRef(Slot slot)
            {
                this.slot = slot;
            }

            /// <summary>The node this slot belongs to.</summary>
            public Node Node
            {
                get
                {
                    return slot.node;
                }
            }

            /// <summary>The arrows anchored to this slot.</summary>
            public List<GraphEdgeRef> Edges
            {
                get
                {
                    return new List<GraphEdgeRef>(slot.edges.Select(e => new GraphEdgeRef(e)));
                }
            }
        }
    }
}
