// Reconstructed from: reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/EditorUtils.cs
//   static MapPredicate -> GetDefaultValue, line 3268
//   static ValidatePredicate -> SetDefaultValue, line 3279
//
// Line numbers are relative to the decompiled snapshot at the time of the port;
// the member names are the durable reference.
//
// NOTES
// A parameter stores its default in one of three separate typed fields; these two pick the right one.
// CustomizePredicate (AddNewParameter) is in Common/AnimatorParameters.cs.
// The export's SetDefaultValue also carries an empty case for the undefined enum value 2. It does
// nothing there and falls out of the switch here, so it is not written out.
// Neither member has a caller in the export: its template GetOrAddParameter overload (line 3317)
// repeats the GetDefaultValue switch inline. Here that overload calls GetDefaultValue, and
// AvatarTools.cs also reads it when it creates an expression parameter. SetDefaultValue has no
// caller on either side.
//
// Audit status: VERIFIED -- both switches diffed arm by arm against lines 3268-3295. Bool reads as 1 or
// 0 and writes value > 0, Int reads the field and writes Mathf.RoundToInt, Float passes through, and a
// trigger reads 0 and is not written.

using UnityEditor.Animations;
using UnityEngine;

namespace DreadScripts.ControllerEditor
{
    internal static partial class EditorUtils
    {
        /// <summary>
        /// Reads a parameter's default value as a float, whichever of the three typed default fields
        /// actually holds it.
        /// </summary>
        /// <remarks>
        /// A bool reads back as 1 or 0 and a trigger as 0, which makes the result directly comparable
        /// with the float an <see cref="AnimatorCondition"/> threshold carries. The round trip
        /// through this method and <see cref="SetDefaultValue"/> is lossy for an int outside float's
        /// exact-integer range, which no realistic animator parameter reaches.
        /// </remarks>
        internal static float GetDefaultValue(this AnimatorControllerParameter parameter)
        {
            switch (parameter.type)
            {
                case AnimatorControllerParameterType.Bool:
                    return parameter.defaultBool ? 1f : 0f;
                case AnimatorControllerParameterType.Float:
                    return parameter.defaultFloat;
                case AnimatorControllerParameterType.Int:
                    return parameter.defaultInt;
                default:
                    return 0f;
            }
        }

        /// <summary>
        /// Writes <paramref name="value"/> into whichever default field matches the parameter's type.
        /// </summary>
        /// <remarks>
        /// <para>
        /// Only the matching field is written, so unlike the parameter *creation* helpers -- which
        /// fill all three -- this leaves the other two holding whatever they held before. That is
        /// visible if a parameter's type is later changed: the old type's default comes back.
        /// </para>
        /// <para>
        /// A bool takes any value greater than zero as true, so a negative value is false. A trigger
        /// is a no-op: it has no default to set.
        /// </para>
        /// <para>
        /// This mutates the parameter object only. If the parameter came from a controller's
        /// <c>parameters</c> array the change reaches the asset, because Unity hands out live
        /// references, but nothing here calls <see cref="UnityEditor.EditorUtility.SetDirty"/> or
        /// records an <see cref="UnityEditor.Undo"/> step, so the caller owns both.
        /// </para>
        /// </remarks>
        internal static void SetDefaultValue(this AnimatorControllerParameter parameter, float value)
        {
            switch (parameter.type)
            {
                case AnimatorControllerParameterType.Bool:
                    parameter.defaultBool = value > 0f;
                    break;
                case AnimatorControllerParameterType.Int:
                    parameter.defaultInt = Mathf.RoundToInt(value);
                    break;
                case AnimatorControllerParameterType.Float:
                    parameter.defaultFloat = value;
                    break;
            }
        }
    }
}
