// Shared by both tools: Rollback on failure and a single undo step on success.
//
// NOTES
// New in this restoration. None of the three exports calls IncrementCurrentGroup, GetCurrentGroup,
// CollapseUndoOperations or RevertAllDownToGroup, so there is no original method to map. The
// original commands either recorded separate Undo operations or made no Undo call. Callers now get
// one step on success, and a full revert followed by the same exception on failure.
//
// Callers that replace an exported command:
// * ReplaceContact and the PhysBone "Move To Empty" command. The export registers the added and
//   destroyed objects separately (ADOverhaul.cs lines 1873-1891, 2097-2115 and 2232-2268).
// * ConvertParameter. The export records each object and has no rollback on an exception
//   (ControllerEditor.cs lines 12892-13073).
// * AppendDriverParameter and RemoveDriverEntries. The export applies each driver through its own
//   SerializedObject (lines 8186 and 265). Creating a missing driver records no Undo there.
// * InsertLayer. The export's paste and duplicate make no Undo call of their own (lines 15845-15875),
//   but they go through AnimatorController.AddLayer, which records the controller.
// The callers in AvatarTools, ClipFolderImport, ControllerBatch and DynamicsTable are additions with
// no exported command. Undo does not remove asset files, so a caller that creates them must clean up.
//
// Unity's own animator methods, read in 2022.3.22f1: adding or removing layers, parameters, states,
// machines, transitions and conditions records Undo, as do BlendTree's child methods. None of them
// starts a new group. Assigning layers, parameters, states, transitions, conditions or motion, calling
// SetStateMachineTransitions and AddStateMachineBehaviour go straight to native code with no
// managed Undo call, so callers must record those themselves.
//
// Audit status: PARTIAL -- local code with no original body, so VERIFIED does not apply. The missing
// counterpart was confirmed in all three exports and their IL. tests/Editor/SideBySideProbe.cs covers the
// contact and "Move To Empty" commands with Undo, and tests/COVERAGE.md records that run for RC10.
// ControllerDefaultsSmoke.cs covers Undo of driver edits, and rollback when an in-place merge finds a
// type conflict. Group collapse and revert are native. Nothing was run for this audit.

using System;
using UnityEditor;

namespace DreadScripts.Common
{
    internal static class UndoGroup
    {
        internal static void Run(Action apply)
        {
            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            try
            {
                apply();
                Undo.CollapseUndoOperations(group);
            }
            catch
            {
                Undo.RevertAllDownToGroup(group);
                throw;
            }
        }
    }
}
