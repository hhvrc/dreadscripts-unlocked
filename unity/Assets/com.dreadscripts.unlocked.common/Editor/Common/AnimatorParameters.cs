// Reconstructed from: reverse-engineering/export/ADOverhaul2022/DreadScripts/ADOverhaul/ADOEditorUtility.cs
//   AddParameterIfMissing -> TryAddParameter, line 1930
// Reconstructed from: reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/EditorUtils.cs
//   AddNewParameter -> AddNewParameter, line 3401
//   GetOrAddParameter -> TryAddParameter, line 3457
//
// NOTES
// Controller Editor reports type mismatches at its call site.
// Audit status: PARTIAL -- checked named entry points and default conversions.

using UnityEditor.Animations;
using UnityEngine;

namespace DreadScripts.Common
{
    internal static class AnimatorParameters
    {
        /// <summary>
        /// Finds the first parameter named <paramref name="name"/>, adding one when there is none.
        /// </summary>
        /// <param name="parameter">The existing or newly added parameter.</param>
        /// <returns>True if the parameter was added, false if it was already there.</returns>
        /// <remarks>
        /// Matching is by name only. A parameter of the right name but the wrong type is left alone,
        /// so callers that care must check its type. <paramref name="defaultValue"/> is ignored when
        /// the parameter already exists.
        /// </remarks>
        internal static bool TryAddParameter(this AnimatorController controller, string name,
            AnimatorControllerParameterType type, float defaultValue, out AnimatorControllerParameter parameter)
        {
            foreach (AnimatorControllerParameter existing in controller.parameters)
            {
                if (existing.name == name)
                {
                    parameter = existing;
                    return false;
                }
            }

            parameter = controller.AddNewParameter(name, type, defaultValue);
            return true;
        }

        /// <summary>
        /// Adds a parameter without checking whether one of that name is already there.
        /// </summary>
        /// <remarks>
        /// <paramref name="defaultValue"/> fills all three typed defaults: any non-zero value is true
        /// for the bool, and the int is truncated toward zero, not rounded. No
        /// <see cref="UnityEditor.Undo"/> step is registered here.
        /// </remarks>
        internal static AnimatorControllerParameter AddNewParameter(this AnimatorController controller,
            string name, AnimatorControllerParameterType type, float defaultValue = 0f)
        {
            AnimatorControllerParameter parameter = new AnimatorControllerParameter
            {
                name = name,
                type = type,
                defaultBool = defaultValue != 0f,
                defaultInt = (int)defaultValue,
                defaultFloat = defaultValue
            };

            controller.AddParameter(parameter);
            return parameter;
        }
    }
}
