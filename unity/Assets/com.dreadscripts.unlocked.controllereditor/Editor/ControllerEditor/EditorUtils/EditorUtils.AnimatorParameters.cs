// Reconstructed from: reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/EditorUtils.cs
//   static IncludePredicate -> GetOrAddParameter(AnimatorController, string, type, float, out bool), line 3547
//   static DestroyPredicate -> GetOrAddParameter(AnimatorController, AnimatorControllerParameter, out bool), line 3511
//   static GetPredicate     -> Clone(AnimatorControllerParameter),                                           line 3529
// Line numbers are relative to the decompiled snapshot at the time of the port; the type and
// member names are the durable reference.
//
// Finding or adding by name is shared with ADOverhaul in Common/AnimatorParameters.cs; this file adds
// the type-mismatch warning. RatePredicate and CalcPredicate, which only discarded the out flag, are
// not ported: callers pass `out _`.
//
// Audit status: UNAUDITED -- recheck against the export before verifying.

using DreadScripts.Common;
using UnityEditor.Animations;
using UnityEngine;

namespace DreadScripts.ControllerEditor
{
    internal static partial class EditorUtils
    {
        /// <summary>
        /// Returns the parameter named <paramref name="name"/> on <paramref name="controller"/>,
        /// adding it when it is not there.
        /// </summary>
        /// <param name="defaultValue">
        /// The starting value for a newly added parameter, written into all three of the typed
        /// default fields so that whichever one matches <paramref name="type"/> is correct. A
        /// non-zero value therefore means <c>true</c> for a bool and is truncated, not rounded, for
        /// an int. Ignored when the parameter already exists.
        /// </param>
        /// <param name="wasAdded">True when the parameter did not exist and has just been created.</param>
        /// <remarks>
        /// <para>
        /// An existing parameter is returned even when its type is wrong; the mismatch is only
        /// reported to the console. That is deliberate on the original's part -- the alternative,
        /// replacing the parameter, would break every transition condition and driver already
        /// pointing at it -- but it does mean a caller can be handed a parameter it cannot use, and
        /// callers that care have to check the type themselves.
        /// </para>
        /// <para>
        /// Nothing here registers an <see cref="UnityEditor.Undo"/> operation, so adding a parameter
        /// through this method is not undoable; callers that want it to be must record the
        /// controller themselves beforehand. Nor does the asset get marked dirty here -- Unity's own
        /// <c>AddParameter</c> handles the serialisation.
        /// </para>
        /// </remarks>
        internal static AnimatorControllerParameter GetOrAddParameter(this AnimatorController controller,
            string name, AnimatorControllerParameterType type, float defaultValue, out bool wasAdded)
        {
            wasAdded = controller.TryAddParameter(name, type, defaultValue, out AnimatorControllerParameter parameter);
            if (!wasAdded && parameter.type != type)
            {
                $"Type mismatch! Parameter {name} already exists in {controller.name} but with type {parameter.type} rather than {type}"
                    .LogColored(LogType.Warning);
            }

            return parameter;
        }

        /// <summary>
        /// Reproduces <paramref name="template"/> on <paramref name="controller"/>: returns the
        /// controller's own parameter of that name, creating one to match when it has none.
        /// </summary>
        /// <remarks>
        /// The template's default is flattened to a single float before being handed on -- bool
        /// becomes 1 or 0 -- because that is the one shape
        /// <see cref="GetOrAddParameter(AnimatorController, string, AnimatorControllerParameterType, float, out bool)"/>
        /// takes. The round trip is lossless for the type actually in use.
        /// <para>
        /// A trigger gets a default of 0, which is the right answer for it: a trigger has no persistent value.
        /// </para>
        /// </remarks>
        internal static AnimatorControllerParameter GetOrAddParameter(this AnimatorController controller,
            AnimatorControllerParameter template, out bool wasAdded)
        {
            return controller.GetOrAddParameter(template.name, template.type, template.GetDefaultValue(), out wasAdded);
        }

        /// <summary>
        /// A detached copy of <paramref name="parameter"/>, unattached to any controller.
        /// </summary>
        /// <remarks>
        /// <see cref="AnimatorControllerParameter"/> is a reference type that a controller hands out
        /// by reference, so editing the object returned by <c>controller.parameters</c> mutates the
        /// controller. This exists for the cases that need a value to edit freely first -- the
        /// rename and duplicate flows -- and commit deliberately afterwards. Every field is copied,
        /// including the two defaults that do not apply to the parameter's type, so the copy stays
        /// faithful if the type is later changed.
        /// </remarks>
        internal static AnimatorControllerParameter Clone(this AnimatorControllerParameter parameter)
        {
            return new AnimatorControllerParameter
            {
                name = parameter.name,
                type = parameter.type,
                defaultBool = parameter.defaultBool,
                defaultInt = parameter.defaultInt,
                defaultFloat = parameter.defaultFloat
            };
        }
    }
}
