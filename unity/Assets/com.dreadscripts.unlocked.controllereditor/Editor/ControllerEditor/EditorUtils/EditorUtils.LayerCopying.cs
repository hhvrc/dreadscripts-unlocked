// Reconstructed from: reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/EditorUtils.cs
//
//   static CalculatePredicate -> CopyLayer,                 line 3223
//   static TestPredicate      -> CopyLayerSettings,         line 3252
//   static InstantiateError   -> CopyLayer/Clone            (local function), line 8121
//   static AwakeError         -> CopyLayer/CopyNestedTrees  (local function), line 8144
//   static ResetError         -> CopyLayer/CloneAll         (local function), line 8162
//   static FlushError         -> CopyLayer/CloneTransitions (local function), line 8173
//   static ConnectError       -> CopyLayer/CopyMachineTree  (local function), line 8186
//   static CalculateError     -> CopyLayer/RemapStates      (local function), line 8208
//   static TestError          -> CopyLayer/RemapTransitions (local function), line 8234
//   static CompareRules       -> CloneSerialized, line 3971, in EditorUtils.Assets.cs
//   static ResetPredicate     -> NOT PORTED, line 3161 -- CopyLayers; its template import caller now uses CopySelectedLayers
//   static FlushPredicate     -> NOT PORTED, line 3180 -- CopyLayersAndParameters; no caller in the export
//
// Line numbers are relative to the decompiled snapshot at the time of the port; the type and
// member names are the durable reference.
//
// DELIBERATE DEVIATION
//   * RemapTransitions reads machine-to-machine edges from the original machine. The shipped loop asks
//     the copy for edges keyed by the copied child, while the serialized entry is still keyed by the
//     original child. The port clears that entry and stores the cloned edges under the copied child.
//   * CopyNestedTrees returns the existing copy when a tree is reached twice. The shipped code walks
//     the already remapped children again and clones the nested copies a second time.
//   * RemapStates leaves the sub-asset test to CopyNestedTrees. A standalone tree is assigned back to
//     the copied state unchanged, where the shipped code skips the assignment.
//   * cloneSharedTrees, created, copiedStates and syncRoot are additions. With their defaults the
//     added branches do nothing. ControllerEditor.CopySelectedLayers passes created and copiedStates
//     on every call, so Undo registration happens there after rewiring instead of inside Clone.
//     Otherwise Redo recreates the source graph. It sets cloneSharedTrees when parameters are renamed,
//     so the rename does not edit a tree asset the source still uses.
//   * With syncRoot set, the copy is added unsynced and its override motions and behaviours are cloned
//     afterwards. The shipped code copies only syncedLayerIndex and no overrides. Unity rejected a
//     follower added before its index was remapped (tests/COVERAGE.md, Synced layers).
//
// NOTES
// The seven copy helpers are compiler-generated siblings in the export, each taking the by-ref capture
// struct _003C_003Ec__DisplayClass128_0 (line 1863). That is the compiled form of local functions, so
// they are local functions of CopyLayer here and the struct is not ported. Its fields map to locals:
// iteratorObserver is clones, _ProcObserver is sources, m_PublisherObserver is destination,
// configurationObserver is registerUndo, m_WrapperServer is source and annotationServer is copy.
//
// ControllerEditor.Actions handles layer selection and parameter mapping.
// EditorUtils.AnimatorLayers.CopyParameters handles parameters-only copies.
//
// The original's edge loop finds nothing to copy as long as Unity looks edges up by the child machine
// passed in. That lookup is native.
//
// Audit status: VERIFIED -- CopyLayer, CopyLayerSettings and all seven helpers were compared statement by
// statement with the current export on 2026-12-28. Everything outside the deviations above matches.
// Unity's AnimatorControllerLayer.cs compares override keys by state and stores pairs on the managed
// layer, so overrides set on the detached copy stay there until CopySelectedLayers moves them.
// Earlier editor runs cover the changed paths: the copied outgoing edge of a nested machine
// (ControllerDefaultsSmoke.cs, "Nested outgoing edge"), synced overrides, follower-first order, Undo and
// Redo (SyncedLayerProbe.cs), and a tree shared by two states (the RC29 template check in
// tests/COVERAGE.md). tests/PORT-AUDIT.md records the first two passing. None was rerun for this audit.

using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DreadScripts.ControllerEditor
{
    internal static partial class EditorUtils
    {
        /// <summary>
        /// Deep-copies <paramref name="source"/> into <paramref name="destination"/>, duplicating
        /// every state machine, state, behaviour, transition and sub-asset blend tree it reaches and
        /// rewiring the copies to point at each other rather than at the originals.
        /// </summary>
        /// <param name="index">
        /// Where to place the new layer. A value outside the destination's existing layer range --
        /// including the default -1 -- appends instead.
        /// </param>
        /// <param name="registerUndo">
        /// Registers each created sub-asset with <see cref="Undo"/> under "Copy Layer". Note that
        /// this covers only the object creation: the layer's own addition to
        /// <see cref="AnimatorController.layers"/> is never recorded, so an undo of a copy leaves the
        /// destination holding a layer whose contents have been destroyed. Callers that want a
        /// cleanly undoable copy must record the controller themselves before calling.
        /// </param>
        /// <remarks>
        /// <para>
        /// ASSET MUTATION. The destination controller is modified in place and gains one sub-asset
        /// per copied object; nothing is overwritten, because every copy is newly created and layer
        /// names are made unique first. No <see cref="EditorUtility.SetDirty"/> or
        /// <see cref="AssetDatabase.SaveAssets"/> call is made on the destination controller here --
        /// <see cref="AnimatorController.AddLayer(AnimatorControllerLayer)"/> and the
        /// <c>layers</c> setter do their own serialisation. Blend trees reached through a state's
        /// motion are the one place a copy writes back with an explicit SetDirty.
        /// </para>
        /// <para>
        /// Nothing outside the copied subgraph is touched, so no existing transition, condition or
        /// parameter driver is left stale by this call. Parameters are a different matter: the copy
        /// carries over the *names* its conditions and drivers reference but does not create those
        /// parameters on the destination, so a layer copied into a controller that lacks them
        /// arrives with conditions bound to parameters that do not exist. The caller must
        /// map or copy the referenced parameters separately.
        /// </para>
        /// <para>
        /// The work is three passes over the graph rather than one, and the order matters. The first
        /// pass copies the state machine tree, which is enough to give every machine an identity in
        /// the two lookup tables. The second copies states and their behaviours, which transitions
        /// need to exist before they can be pointed at. Only then can the third pass copy
        /// transitions, since a transition's destination may be any state or machine anywhere in the
        /// layer, including one the walk has not reached yet. Merging the passes would leave forward
        /// references dangling.
        /// </para>
        /// </remarks>
        internal static AnimatorControllerLayer CopyLayer(AnimatorControllerLayer source,
            AnimatorController destination, int index = -1, bool registerUndo = false, bool cloneSharedTrees = false, List<Object> created = null,
            Dictionary<AnimatorState, AnimatorState> copiedStates = null, AnimatorStateMachine syncRoot = null)
        {
            AnimatorControllerLayer copy = new AnimatorControllerLayer
            {
                name = destination.MakeUniqueLayerName(source.name)
            };

            CopyLayerSettings(source, copy);

            // The two tables are inverses of each other and both are needed. `clones` makes the copy
            // idempotent -- a state reached twice, once through the tree walk and once as a
            // transition destination, must yield the same copy both times, or the graph would come
            // apart. `sources` is the lookup the remapping passes run in reverse: they are handed a
            // copy and need the original it came from in order to read the wiring still to be
            // translated.
            Dictionary<Object, Object> clones = new Dictionary<Object, Object>();
            Dictionary<Object, Object> sources = new Dictionary<Object, Object>();

            T Clone<T>(T original) where T : Object
            {
                if (!original)
                {
                    return null;
                }

                if (clones.TryGetValue(original, out Object existing))
                {
                    return (T)existing;
                }

                T clone = CloneSerialized(original);
                AssetDatabase.AddObjectToAsset(clone, destination);

                if (created != null) created.Add(clone);
                else if (registerUndo) Undo.RegisterCreatedObjectUndo(clone, "Copy Layer");

                // Carried over rather than forced: a state machine's children are hidden in the
                // project view by the animator editor, and a copy that showed them would litter the
                // controller asset.
                clone.hideFlags = original.hideFlags;

                clones.Add(original, clone);
                sources.Add(clone, original);
                return clone;
            }

            T[] CloneAll<T>(T[] originals) where T : Object
            {
                T[] result = new T[originals.Length];
                for (int i = 0; i < originals.Length; i++)
                {
                    result[i] = Clone(originals[i]);
                }

                return result;
            }

            T[] CloneTransitions<T>(T[] originals) where T : AnimatorTransitionBase
            {
                T[] result = CloneAll(originals);
                foreach (T transition in result)
                {
                    // The copy still points at the original's destination, because CopySerialized
                    // copied the reference verbatim. Clone() returns the already-made copy for
                    // anything the earlier passes reached, and makes one on the spot otherwise.
                    transition.destinationState = Clone(transition.destinationState);
                    transition.destinationStateMachine = Clone(transition.destinationStateMachine);
                }

                return result;
            }

            Motion CopyNestedTrees(Motion motion)
            {
                // Only blend trees stored *inside* a controller are copied. One saved as its own
                // asset is a shared, independently editable file, and duplicating it on every layer
                // copy would be wrong; the test is whether the tree is the main asset at its own
                // path. Animation clips are never copied. A clip embedded in the source
                // controller stays there and the copy refers to it.
                if (motion is BlendTree tree &&
                    (cloneSharedTrees || AssetDatabase.LoadMainAssetAtPath(AssetDatabase.GetAssetPath(tree)) != tree))
                {
                    // A repeated visit would walk the already remapped children and clone them again.
                    if (clones.TryGetValue(tree, out Object existing)) return (BlendTree)existing;
                    BlendTree treeCopy = Clone(tree);

                    ChildMotion[] children = treeCopy.children;
                    for (int i = 0; i < children.Length; i++)
                    {
                        children[i].motion = CopyNestedTrees(children[i].motion);
                    }

                    treeCopy.children = children;
                    EditorUtility.SetDirty(treeCopy);
                    return treeCopy;
                }

                return motion;
            }

            AnimatorStateMachine CopyMachineTree(AnimatorStateMachine original)
            {
                AnimatorStateMachine clone = Clone(original);
                if (!clone)
                {
                    return null;
                }

                // A layer's root machine is conventionally named after the layer, so a copy named
                // "Gesture" inside a layer now called "Gesture 1" would read as a stale leftover.
                // Only that one machine is renamed; nested machines keep their names, and a nested
                // machine that happens to share the layer's name is renamed too, which is a
                // cosmetic quirk of testing by name rather than by identity.
                if (clone.name == source.name)
                {
                    clone.name = copy.name;
                }

                clone.behaviours = CloneAll(original.behaviours);

                ChildAnimatorStateMachine[] children = original.stateMachines;
                for (int i = 0; i < children.Length; i++)
                {
                    children[i].stateMachine = CopyMachineTree(children[i].stateMachine);
                }

                clone.stateMachines = children;
                return clone;
            }

            void RemapStates(AnimatorStateMachine clone)
            {
                AnimatorStateMachine original = (AnimatorStateMachine)sources[clone];

                ChildAnimatorState[] states = original.states;
                for (int i = 0; i < states.Length; i++)
                {
                    AnimatorState originalState = states[i].state;
                    AnimatorState stateCopy = Clone(originalState);
                    if (!stateCopy)
                    {
                        continue;
                    }

                    if (copiedStates != null) copiedStates[originalState] = stateCopy;

                    // The position in the graph comes along with the ChildAnimatorState entry; only
                    // the state reference itself is swapped.
                    states[i].state = stateCopy;
                    stateCopy.behaviours = CloneAll(stateCopy.behaviours);

                    if (stateCopy.motion is BlendTree tree)
                    {
                        stateCopy.motion = CopyNestedTrees(tree);
                    }
                }

                clone.states = states;

                foreach (ChildAnimatorStateMachine child in clone.stateMachines)
                {
                    RemapStates(child.stateMachine);
                }
            }

            void RemapTransitions(AnimatorStateMachine clone)
            {
                AnimatorStateMachine original = (AnimatorStateMachine)sources[clone];

                clone.entryTransitions = CloneTransitions(original.entryTransitions);
                clone.anyStateTransitions = CloneTransitions(original.anyStateTransitions);

                foreach (ChildAnimatorState child in clone.states)
                {
                    child.state.transitions =
                        CloneTransitions(((AnimatorState)sources[child.state]).transitions);
                }

                // The serialized dictionary is keyed by the original child. Read it before
                // remapping the key, or edges leaving nested machines disappear on paste.
                foreach (ChildAnimatorStateMachine child in original.stateMachines)
                {
                    var edges = original.GetStateMachineTransitions(child.stateMachine);
                    if (edges.Length == 0) continue;
                    clone.SetStateMachineTransitions(child.stateMachine, System.Array.Empty<AnimatorTransition>());
                    clone.SetStateMachineTransitions(Clone(child.stateMachine), CloneTransitions(edges));
                }

                foreach (ChildAnimatorStateMachine child in clone.stateMachines)
                {
                    RemapTransitions(child.stateMachine);
                }

                // Last, because the default state must already have been copied by RemapStates for
                // the lookup to return the copy rather than create a second one.
                clone.defaultState = Clone(original.defaultState);
            }

            copy.stateMachine = CopyMachineTree(source.stateMachine);
            RemapStates(copy.stateMachine);
            RemapTransitions(copy.stateMachine);

            // Selected layers can arrive in either order. Resolve sync indices only once
            // every leader exists, or Unity can discard the newly added layer.
            if (syncRoot) copy.syncedLayerIndex = -1;
            if (index >= 0 && index <= destination.layers.Length - 1)
            {
                AnimatorControllerLayer[] layers = destination.layers;
                ArrayUtility.Insert(ref layers, index, copy);
                destination.layers = layers;
            }
            else
            {
                destination.AddLayer(copy);
            }

            // Keep overrides keyed by source state on the detached copy until the caller
            // can match them with cloned states, including states in nested machines.
            if (syncRoot)
                syncRoot.ForEachState(state =>
                {
                    var motion = source.GetOverrideMotion(state);
                    if (motion) copy.SetOverrideMotion(state, CopyNestedTrees(motion));
                    var behaviours = source.GetOverrideBehaviours(state);
                    if (behaviours != null) copy.SetOverrideBehaviours(state, CloneAll(behaviours));
                });
            return copy;
        }

        /// <summary>
        /// Copies every layer setting except the name and the state machine: weight, mask, blending
        /// mode, IK pass and the synced-layer pair.
        /// </summary>
        /// <remarks>
        /// The name is deliberately not copied -- callers have already chosen a unique one -- and
        /// neither is the state machine, which is the caller's job to deep-copy.
        /// <para>
        /// The weight is corrected rather than copied when <paramref name="source"/> turns out to be
        /// the *first* layer of the controller it came from. Unity ignores the stored weight of layer
        /// 0 and always plays it at full weight, so that field is routinely left at 0 in shipped
        /// controllers. Copying it verbatim into a non-first position would produce a layer that
        /// silently does nothing, which is the single most confusing outcome of a layer copy; a base
        /// layer is therefore taken to mean weight 1. The owning controller is found by asking the
        /// asset database which controller the source's state machine is a sub-asset of, so a layer
        /// that is not saved to disk yet -- or whose machine was reparented -- falls through to the
        /// stored value.
        /// </para>
        /// </remarks>
        internal static void CopyLayerSettings(AnimatorControllerLayer source, AnimatorControllerLayer destination)
        {
            AnimatorController owner =
                AssetDatabase.LoadAssetAtPath<AnimatorController>(AssetDatabase.GetAssetPath(source.stateMachine));

            float defaultWeight = source.defaultWeight;
            if (owner && owner.layers.Length != 0 && owner.layers[0].stateMachine == source.stateMachine)
            {
                defaultWeight = 1f;
            }

            destination.defaultWeight = defaultWeight;
            destination.avatarMask = source.avatarMask;
            destination.blendingMode = source.blendingMode;
            destination.iKPass = source.iKPass;
            destination.syncedLayerAffectsTiming = source.syncedLayerAffectsTiming;
            destination.syncedLayerIndex = source.syncedLayerIndex;
        }
    }
}
