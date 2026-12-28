// Reconstructed from: reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/AnimatorGraphReflection.cs
//
//    TransitionEditionInfo -> unchanged, line 659
//    m_DisplayNameRef -> unchanged, line 661
//    m_FullNameRef -> unchanged, line 663
//    sourceStateRef -> unchanged, line 665
//    sourceStateMachineRef -> unchanged, line 667
//    ownerStateMachineRef -> unchanged, line 669
//    transitionRef -> unchanged, line 671
//    isAnyStateTransitionRef -> unchanged, line 673
//    isDefaultTransitionRef -> unchanged, line 675
//    context -> unchanged, line 677
//    edge -> unchanged, line 679
//    transition -> unchanged, line 681
//    stateTransition -> unchanged, line 683
//    animatorTransition -> unchanged, line 685
//    sourceState -> unchanged, line 687
//    sourceStateMachine -> unchanged, line 689
//    ownerStateMachine -> unchanged, line 691
//    destinationState -> unchanged, line 693
//    destinationStateMachine -> unchanged, line 695
//    destinationType -> unchanged, line 697
//    sourceType -> unchanged, line 699
//    isAnyStateTransition -> unchanged, line 701
//    isDefaultTransition -> unchanged, line 703
//    isExplicitEntryTransition -> unchanged, line 705
//    isExitTransition -> unchanged, line 707
//    LogoutStruct -> NOT PORTED, line 709 -- obfuscator scaffolding: a static that is never assigned
//    DisplayName() -> DisplayName, line 712
//    FullName() -> FullName, line 718
//    constructor -> TransitionEditionInfo(object, GraphEdgeRef), line 723
//    Remove() -> Remove, line 744
//    FindStruct() -> NOT PORTED, line 769 -- the null test on LogoutStruct; nothing calls it
//
// Line numbers are relative to the decompiled snapshot at the time of the port;
// the member names are the durable reference.
//
// DELIBERATE DEVIATION
// The constructor is not a transcription. Three of its statements differ from export lines 734-742.
// 1. isDefaultTransition. Export line 734 reads isAnyStateTransitionRef a second time, so the shipped
//    flag always equals isAnyStateTransition and isDefaultTransitionRef is never read (recorded in
//    reverse-engineering/notes/RE_NOTES.md). This file reads isDefaultTransitionRef, since dbfdbf6.
// 2. sourceStateMachine. Export line 741 takes ownerStateMachine when either flag is set and the
//    context's own sourceStateMachine otherwise. This file takes the context's sourceStateMachine
//    when it is non-null and ownerStateMachine otherwise, whatever the flags say.
// 3. sourceType. Export line 742 tests in the order state, unknown (source machine null), any,
//    entry (default flag set or owner non-null), machine. This file tests state, any, machine
//    (context source machine non-null), entry (owner non-null), unknown, since e0f3a44. A context
//    with both a source machine and an owner is entry in the export and machine here. A context
//    that is not Any State and has an owner but neither source is unknown in the export, entry here.
// Export lines 743-747 are unchanged but consume the three values above.
// The reason is how Unity's AnimationStateMachine.Graph fills the context (transition, source state,
// source machine, owner):
//   state arrow    transition, state, null, null        same result in both
//   Any State      transition, null, null, root         same source; the export also sets the default flag
//   Entry          transition, null, null, active       export: unknown
//   default Entry  null, null, null, active             export: unknown, default flag false
//   child machine  transition, null, child, parent      export: entry
// In the export, Remove therefore does nothing for the Entry arrows, and calls RemoveEntryTransition on
// the child for a child machine arrow. Here it makes the same calls as TransitionEditionContext.Remove.
//
// NOTES
// The [SpecialName] methods in the decompiled source are property accessors the deobfuscation pass
// left as methods; they are restored to properties here. GetMember() is the Member property of
// ReflectionMemberRef.
// ControllerDefaultsSmoke.cs 250-261 builds contexts by hand with the same arguments Unity uses.
//
// Audit status: VERIFIED -- 2026-12-28: every member was compared with export lines 665-779, and all
// eight reflected members and every place Unity constructs a context were read in the decompiled
// UnityEditor.Graphs source. The rewritten constructor is right for all five arrow kinds in the table.
// Not run in Unity.

using System.Reflection;
using UnityEditor.Animations;

namespace DreadScripts.ControllerEditor
{
    internal static partial class AnimatorGraphReflection
    {
        /// <summary>
        /// One transition as the Animator graph sees it: the transition asset itself, both of its
        /// endpoints resolved to whatever kind of node they are, and the arrow it is drawn on.
        /// </summary>
        /// <remarks>
        /// A transition asset alone does not say where it starts — an <see cref="AnimatorStateTransition"/>
        /// could belong to a state or to Any State, and an <see cref="AnimatorTransition"/> to a
        /// sub-state-machine or to Entry — and it is the owner, not the transition, that has to remove
        /// it. Unity's graph works that out when it lays the arrows out, so this reads the answer back
        /// out of the graph's own record rather than trying to reconstruct it from the controller.
        /// </remarks>
        internal readonly struct TransitionEditionInfo
        {
            private static readonly ReflectionMemberRef<FieldInfo> m_DisplayNameRef =
                new ReflectionMemberRef<FieldInfo>(TypeResolvers.transitionEditionContext, "m_DisplayName");

            private static readonly ReflectionMemberRef<FieldInfo> m_FullNameRef =
                new ReflectionMemberRef<FieldInfo>(TypeResolvers.transitionEditionContext, "m_FullName");

            private static readonly ReflectionMemberRef<FieldInfo> sourceStateRef =
                new ReflectionMemberRef<FieldInfo>(TypeResolvers.transitionEditionContext, "sourceState");

            private static readonly ReflectionMemberRef<FieldInfo> sourceStateMachineRef =
                new ReflectionMemberRef<FieldInfo>(TypeResolvers.transitionEditionContext, "sourceStateMachine");

            private static readonly ReflectionMemberRef<FieldInfo> ownerStateMachineRef =
                new ReflectionMemberRef<FieldInfo>(TypeResolvers.transitionEditionContext, "ownerStateMachine");

            private static readonly ReflectionMemberRef<FieldInfo> transitionRef =
                new ReflectionMemberRef<FieldInfo>(TypeResolvers.transitionEditionContext, "transition");

            private static readonly ReflectionMemberRef<PropertyInfo> isAnyStateTransitionRef =
                new ReflectionMemberRef<PropertyInfo>(TypeResolvers.transitionEditionContext, "isAnyStateTransition");

            // The export reads the Any State flag twice. This lookup distinguishes default Entry.
            private static readonly ReflectionMemberRef<PropertyInfo> isDefaultTransitionRef =
                new ReflectionMemberRef<PropertyInfo>(TypeResolvers.transitionEditionContext, "isDefaultTransition");

            /// <summary>The graph's own <c>TransitionEditionContext</c> this was read from.</summary>
            public readonly object context;

            /// <summary>The arrow this transition is drawn on, shared with any sibling transitions.</summary>
            public readonly GraphEdgeRef edge;

            public readonly AnimatorTransitionBase transition;

            /// <summary>
            /// <see cref="transition"/> as a state transition, when it leaves a state or Any State;
            /// null otherwise.
            /// </summary>
            public readonly AnimatorStateTransition stateTransition;

            /// <summary>
            /// <see cref="transition"/> as a plain transition, when it leaves a sub-state-machine or
            /// Entry; null otherwise.
            /// </summary>
            public readonly AnimatorTransition animatorTransition;

            public readonly AnimatorState sourceState;

            public readonly AnimatorStateMachine sourceStateMachine;

            /// <summary>The state machine holding the transition, which is what can remove it.</summary>
            public readonly AnimatorStateMachine ownerStateMachine;

            public readonly AnimatorState destinationState;

            public readonly AnimatorStateMachine destinationStateMachine;

            public readonly GraphNodeRef.NodeType destinationType;

            public readonly GraphNodeRef.NodeType sourceType;

            public readonly bool isAnyStateTransition;

            public readonly bool isDefaultTransition;

            /// <summary>An Entry transition with a condition, as opposed to the default one.</summary>
            public readonly bool isExplicitEntryTransition;

            public readonly bool isExitTransition;

            public TransitionEditionInfo(object context, GraphEdgeRef edge)
            {
                this.context = context;
                this.edge = edge;

                isAnyStateTransition = (bool)isAnyStateTransitionRef.Member.GetValue(context);

                isDefaultTransition = (bool)isDefaultTransitionRef.Member.GetValue(context);

                transition = (AnimatorTransitionBase)transitionRef.Member.GetValue(context);

                bool hasTransition = transition != null;
                destinationState = hasTransition ? transition.destinationState : null;
                destinationStateMachine = hasTransition ? transition.destinationStateMachine : null;

                ownerStateMachine = (AnimatorStateMachine)ownerStateMachineRef.Member.GetValue(context);
                sourceState = (AnimatorState)sourceStateRef.Member.GetValue(context);

                // Unity leaves the source machine empty for both kinds of Entry and
                // Any State. A child-machine route has a source AND an owning parent.
                var child = (AnimatorStateMachine)sourceStateMachineRef.Member.GetValue(context);
                sourceStateMachine = child ? child : ownerStateMachine;
                sourceType =
                    sourceState ? GraphNodeRef.NodeType.state :
                    isAnyStateTransition ? GraphNodeRef.NodeType.any :
                    child ? GraphNodeRef.NodeType.machine :
                    ownerStateMachine ? GraphNodeRef.NodeType.entry :
                    GraphNodeRef.NodeType.unknown;

                // A transition with neither destination goes to Exit; Unity records that by leaving
                // both destinations null rather than by naming the exit node.
                destinationType =
                    destinationState != null ? GraphNodeRef.NodeType.state :
                    destinationStateMachine != null ? GraphNodeRef.NodeType.machine :
                    GraphNodeRef.NodeType.exit;

                isExplicitEntryTransition = sourceType == GraphNodeRef.NodeType.entry && !isDefaultTransition;
                isExitTransition = destinationType == GraphNodeRef.NodeType.exit;

                stateTransition = isAnyStateTransition || sourceType == GraphNodeRef.NodeType.state
                    ? (AnimatorStateTransition)transition
                    : null;

                animatorTransition = isExplicitEntryTransition || sourceType == GraphNodeRef.NodeType.machine
                    ? (AnimatorTransition)transition
                    : null;
            }

            /// <summary>The short label the graph shows on the arrow.</summary>
            public string DisplayName
            {
                get
                {
                    return (string)m_DisplayNameRef.Member.GetValue(context);
                }
            }

            /// <summary>The full "source -> destination" name.</summary>
            public string FullName
            {
                get
                {
                    return (string)m_FullNameRef.Member.GetValue(context);
                }
            }

            /// <summary>
            /// Deletes this transition from whatever holds it.
            /// </summary>
            /// <remarks>
            /// Which call removes a transition depends entirely on where it starts, and asking the
            /// wrong owner silently does nothing — hence the switch on <see cref="sourceType"/>. The
            /// default Entry transition is not removable at all: Unity keeps exactly one per state
            /// machine and rewrites it when the default state changes.
            /// </remarks>
            public void Remove()
            {
                switch (sourceType)
                {
                    case GraphNodeRef.NodeType.any:
                        sourceStateMachine.RemoveAnyStateTransition(stateTransition);
                        break;
                    case GraphNodeRef.NodeType.state:
                        sourceState.RemoveTransition(stateTransition);
                        break;
                    case GraphNodeRef.NodeType.machine:
                        ownerStateMachine.RemoveStateMachineTransition(sourceStateMachine, animatorTransition);
                        break;
                    case GraphNodeRef.NodeType.entry:
                        if (!isDefaultTransition)
                        {
                            sourceStateMachine.RemoveEntryTransition(animatorTransition);
                        }
                        break;
                    case GraphNodeRef.NodeType.tree:
                    case GraphNodeRef.NodeType.exit:
                        break;
                }
            }
        }
    }
}
