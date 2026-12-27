// Shared by both tools: Rollback on failure and a single undo step on success.
// Audit status: UNAUDITED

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
