// Reconstructed from: reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/EditorUtils.cs
//   static IncludePredicate -> TryAddParameter, line 3353, in AnimatorParameters.cs
//   static DestroyPredicate -> GetOrAddParameter(AnimatorController, AnimatorControllerParameter, out bool), line 3317
//   static GetPredicate -> Clone(AnimatorControllerParameter), line 3335
//   GetOrAddParameter(AnimatorController, AnimatorControllerParameter) -> NOT PORTED, line 3311 -- only discarded the out flag
//   GetOrAddParameter(AnimatorController, string, AnimatorControllerParameterType, float) -> NOT PORTED, line 3347 -- only discarded the out flag and has no caller in the export
//
// Line numbers are relative to the decompiled snapshot at the time of the port;
// the member names are the durable reference.
//
// NOTES
// IncludePredicate is the five-argument GetOrAddParameter. Its name lookup and creation are shared
// with ADOverhaul as Common TryAddParameter, which holds the claim on line 3353. The overload of the
// same name in this file keeps the original signature and the type-mismatch warning.
// The two overloads that are not ported were obfuscated as RatePredicate and CalcPredicate.
// The template overload calls GetDefaultValue where the export repeats that switch inline.
// Callers in the export: CopyLayers (line 3198) and CopyParameters (line 3216) use the template
// overload, and ImportTemplateLayers (ControllerEditor.cs lines 12300-12310) uses the overload without
// the flag together with CloneParameter. Here only CopyParameters calls GetOrAddParameter. The template
// import goes through ControllerEditor.AddParameterStrict, which throws on a type conflict where the
// original only warned. That change belongs to ControllerEditor.Actions.cs. Clone is called from
// ControllerEditor.Actions.cs lines 82 and 188.
//
// Audit status: VERIFIED -- all three bodies diffed statement by statement against lines 3317-3379,
// together with Common TryAddParameter and AddNewParameter, which they rely on. First match by name,
// the warning text and its condition, the out flag, the three typed defaults and the five copied
// fields match.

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
