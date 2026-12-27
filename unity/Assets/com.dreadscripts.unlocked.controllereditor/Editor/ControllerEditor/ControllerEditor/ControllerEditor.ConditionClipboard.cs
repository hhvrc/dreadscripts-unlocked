// Reconstructed from: reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/ControllerEditor.cs
// Historical port notes and mappings are archived at Git revision 306bc36.
// Audit status: UNAUDITED -- recheck against the export before verifying.

using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;

namespace DreadScripts.ControllerEditor
{
    internal partial class ControllerEditor : EditorWindow
    {
        #region Condition clipboard

        /// <summary>
        /// Copies whatever set of conditions the condition list is currently showing onto the
        /// clipboard.
        /// </summary>
        /// <remarks>
        /// The focused transition's conditions are taken from the transition itself rather than from
        /// its rows, so a row the user has edited but not yet committed is copied in its stored
        /// state. The other two arms read the rows, which is the only place the shared set exists.
        /// </remarks>
        private static void CopyConditions()
        {
            List<AnimatorCondition> conditions;

            if (HasFocusedTransition)
            {
                conditions = focusedTransition.transition.conditions.ToList();
            }
            else if (showSharedConditions)
            {
                conditions = sharedConditionEditors.Select(e => e.condition).ToList();
            }
            else
            {
                conditions = allConditionEditors.Select(e => e.condition).ToList();
            }

            copiedConditions = conditions;
        }

        private static IEnumerable<AnimatorTransitionBase> ConditionTargets =>
            HasFocusedTransition ? new[] { focusedTransition.transition } : selectedTransitions.Where(t => t).Distinct();

        /// <summary>Appends the copied conditions to each target with Undo support, then refreshes the shared conditions.</summary>
        private static void PasteConditions()
        {
            foreach (var target in ConditionTargets)
            {
                Undo.RecordObject(target, "Paste conditions");
                foreach (var condition in copiedConditions)
                    target.AddCondition(condition.mode, condition.threshold, condition.parameter);
            }

            RefreshSharedConditions();
        }

        #endregion
    }
}
