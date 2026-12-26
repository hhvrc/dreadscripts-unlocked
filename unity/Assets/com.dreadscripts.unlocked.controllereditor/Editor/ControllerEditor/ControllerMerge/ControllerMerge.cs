// Reconstructed from: reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/ControllerEditor.cs
//   static SetAlgo -> ControllerMerge.RenameParameter, line 13483
// Line numbers are relative to the decompiled snapshot at the time of the port; the type and
// member names are the durable reference.
//
// SetAlgo's captured-variable closure, _003C_003Ec__DisplayClass379_0 (line 7128), is not ported as
// a type; its contents are restored as the ParameterRewriter class in this folder. See that file's
// header for the mapping and for the list of things a rename does not reach.
//
// SetAlgo is a static member of the ControllerEditorWindow god class in the decompiled source, as is
// everything else in this family. It is given its own static class here rather than a partial of
// that window because it is not window code: it takes an animator object graph and edits it, has no
// GUI, and the window is only one of its callers.
//
// Audit status: VERIFIED -- RenameParameter is the only member this file declares, and its body was
// diffed statement by statement against export ControllerEditor.cs lines 13483-13545 on 2026-08-05:
// the IsVRCSDKAvailable guard around the driver rewrite, both walker calls with their recursion
// flags off, the early return on !recurse, and the recursion over stateMachines.Select(c =>
// c.stateMachine) with the three captured arguments forwarded. The three delegate bodies the
// decompilation shows inline belong to ParameterRewriter.cs, which claims and documents them; they
// were not re-derived here. The range contains no goto, no residual switch dispatch, no
// `while (true)` and no unresolved smethod_N, so no deobfuscator fault applies.
//
// The original OrderAlgo, ParameterRenameWindow and CompareAlgo are implemented by
// ShowLayerTemplates, ParameterRenameWindow and AddTemplate in ControllerEditor.Templates.cs.
// Template imports use CopySelectedLayers and RewriteParameters for simultaneous renames.

using System.Linq;
using UnityEditor.Animations;

namespace DreadScripts.ControllerEditor
{
    /// <summary>
    /// The engine behind merging one animator controller's layers into another.
    /// </summary>
    /// <remarks>
    /// For template imports with multiple parameter mappings, see ControllerEditor.AddTemplate.
    /// </remarks>
    internal static class ControllerMerge
    {
        /// <summary>
        /// Points every reference to <paramref name="oldName"/> within
        /// <paramref name="stateMachine"/> at <paramref name="newName"/> instead.
        /// </summary>
        /// <param name="exactMatch">
        /// True to rename only references equal to <paramref name="oldName"/>. False turns this into
        /// a substring replacement across every parameter reference in the machine, which is a much
        /// broader edit than a rename -- see <see cref="ParameterRewriter.Matches"/>. The merge flow
        /// passes true.
        /// </param>
        /// <param name="recurse">
        /// False confines the work to this machine's own states and transitions, for callers that are
        /// walking the nesting themselves.
        /// </param>
        /// <remarks>
        /// <para>
        /// This does not touch the controller's parameter list -- it only repairs the references. The
        /// caller is expected to have added or renamed the parameter itself; calling this alone
        /// leaves every rewritten reference pointing at a parameter that does not exist.
        /// </para>
        /// <para>
        /// The two walkers are asked not to recurse and the descent into nested machines is done here
        /// instead, because a nested machine needs its own state-machine-level behaviours rewritten
        /// -- something neither walker visits. Recursing through them instead would silently skip
        /// every parameter driver attached to a sub-state-machine.
        /// </para>
        /// <para>
        /// Undo is not registered; only <see cref="UnityEditor.EditorUtility.SetDirty"/> is called.
        /// A parameter rename performed through this method cannot be undone.
        /// </para>
        /// </remarks>
        internal static void RenameParameter(AnimatorStateMachine stateMachine, string oldName, string newName,
            bool exactMatch, bool recurse = true)
        {
            ParameterRewriter rewriter = new ParameterRewriter(oldName, newName, exactMatch);

            if (AnimatorTypeCache.IsVRCSDKAvailable())
            {
                rewriter.RewriteDrivers(stateMachine.behaviours);
            }

            stateMachine.ForEachState(rewriter.RewriteState, recurse: false);
            stateMachine.ForEachTransition(rewriter.RewriteTransition, recurse: false);

            if (!recurse)
            {
                return;
            }

            foreach (AnimatorStateMachine child in stateMachine.stateMachines.Select(c => c.stateMachine))
            {
                RenameParameter(child, oldName, newName, exactMatch);
            }
        }
    }
}
