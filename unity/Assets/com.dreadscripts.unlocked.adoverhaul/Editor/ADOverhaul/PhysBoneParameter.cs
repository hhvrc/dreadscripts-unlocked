// Reconstructed from: reverse-engineering/export/ADOverhaul2022/DreadScripts/ADOverhaul/ADOEditorUtility.cs
//
//   PhysBoneParameter                                                 -> same, lines 1501-1544
//   suffix                                                            -> same, line 1503
//   parameterType                                                     -> same, line 1505
//   hasBackingField                                                   -> same, line 1507
//   valueField                                                        -> _valueField, line 1509
//   CallDescriptor                                                    -> NOT PORTED, line 1511 -- licence-check scaffolding, never assigned
//   PhysBoneParameter(string, AnimatorControllerParameterType, string) -> same, line 1513
//   GetFloat(VRCPhysBoneBase)                                         -> same, line 1521
//   GetBool(VRCPhysBoneBase)                                          -> same, line 1526
//   GetValueString(VRCPhysBoneBase)                                   -> same, line 1531
//   QueryDescriptor()                                                 -> NOT PORTED, line 1540 -- constant true, no caller
//
// Line numbers are relative to the decompiled snapshot at the time of the port;
// the member names are the durable reference.
//
// NOT PORTED
// The private static CallDescriptor field and QueryDescriptor(), which only tests it for null.
// Nothing in the 2022 export assigns the field or calls the method (the only three occurrences of
// either name are lines 1511, 1540 and 1542), so the method is a constant true with no caller.
// The 2019 build carries the same pair as CreateCandidate (an internal static field, 2019 line
// 1500) and CancelCandidate() (2019 line 1529), likewise with no other occurrence.
//
// NOTES
// The decompiled struct is nested in the static class ADOEditorUtility and is lifted to a
// top-level type in the same namespace; call sites in the export read
// ADOEditorUtility.PhysBoneParameter.
// GetValueString tests for Bool first where both exports test for not-Bool first. Same two arms.
//
// 2019 vs 2022
// Identical apart from parameter names and the name and access modifier of the unported field
// (2019 lines 1490-1533). Both builds write the constructor's ternary and GetValueString the same
// way round.
//
// Audit status: VERIFIED -- re-diffed on 2026-12-27 against lines 1501-1544 of the current 2022
// snapshot and 2019 lines 1490-1533: the four fields, the constructor (including the
// IsNullOrWhiteSpace guard and the Instance | Public lookup on VRCPhysBoneBase) and the three
// accessors agree statement for statement, and the two unported members have no reader in either
// build.

using System.Reflection;
using UnityEngine;
using VRC.Dynamics;

namespace DreadScripts.ADOverhaul
{
    /// <summary>
    /// One of the animator parameters a <see cref="VRCPhysBoneBase"/> drives, paired with the
    /// component field that holds its live value.
    /// </summary>
    /// <remarks>
    /// A PhysBone exposes its state through a set of animator parameters named by appending a fixed
    /// suffix to the component's <c>parameter</c> string — <c>_IsGrabbed</c>, <c>_Stretch</c> and so
    /// on. Two things need that mapping: the "add missing parameter" menu, which needs the suffix and
    /// the parameter's type, and the play-mode readout, which needs the current value.
    /// <para>
    /// The value is reached by reflection over a field name rather than a direct member access
    /// because the fields backing these parameters (<c>param_IsGrabbedValue</c>,
    /// <c>param_IsPosedValue</c>, <c>param_StretchValue</c>, <c>param_SquishValue</c>,
    /// <c>param_AngleValue</c>) are public instance fields on <see cref="VRCPhysBoneBase"/> that
    /// VRChat has added to over successive SDK releases. Looking them up by name lets a table entry
    /// for a parameter the installed SDK does not have yet degrade to
    /// <see cref="hasBackingField"/> = false instead of failing to compile. Callers filter on that
    /// flag before asking for a value.
    /// </para>
    /// <para>
    /// The package references the VRChat SDK unconditionally; there is no compilation symbol guarding
    /// SDK types anywhere in it, and this type does not introduce one.
    /// </para>
    /// </remarks>
    internal readonly struct PhysBoneParameter
    {
        /// <summary>Appended to the PhysBone's <c>parameter</c> string to form the animator parameter name.</summary>
        internal readonly string suffix;

        /// <summary>
        /// The animator parameter type this maps to. Only <see cref="AnimatorControllerParameterType.Bool"/>
        /// is distinguished; everything else is read as a float.
        /// </summary>
        internal readonly AnimatorControllerParameterType parameterType;

        /// <summary>
        /// Whether the installed SDK actually has the field this entry names. When false, the value
        /// accessors below will throw — callers are expected to check this first.
        /// </summary>
        internal readonly bool hasBackingField;

        private readonly FieldInfo _valueField;

        /// <param name="valueFieldName">
        /// Name of the public instance field on <see cref="VRCPhysBoneBase"/> holding this
        /// parameter's live value, or null/blank for a parameter with no readable backing field.
        /// </param>
        internal PhysBoneParameter(string suffix, AnimatorControllerParameterType parameterType, string valueFieldName)
        {
            this.suffix = suffix;
            this.parameterType = parameterType;

            _valueField = string.IsNullOrWhiteSpace(valueFieldName)
                ? null
                : typeof(VRCPhysBoneBase).GetField(valueFieldName, BindingFlags.Instance | BindingFlags.Public);

            hasBackingField = _valueField != null;
        }

        /// <summary>
        /// Reads the parameter's current value off <paramref name="physBone"/> as a float. Valid only
        /// while <see cref="hasBackingField"/> is true and the avatar is in play mode; outside play
        /// mode these fields hold no meaningful state.
        /// </summary>
        internal float GetFloat(VRCPhysBoneBase physBone)
        {
            return (float)_valueField.GetValue(physBone);
        }

        /// <summary>Reads the parameter's current value off <paramref name="physBone"/> as a bool.</summary>
        internal bool GetBool(VRCPhysBoneBase physBone)
        {
            return (bool)_valueField.GetValue(physBone);
        }

        /// <summary>
        /// The current value formatted for display, reading it as whichever of bool or float
        /// <see cref="parameterType"/> calls for.
        /// </summary>
        public string GetValueString(VRCPhysBoneBase physBone)
        {
            if (parameterType == AnimatorControllerParameterType.Bool)
            {
                return GetBool(physBone).ToString();
            }

            return GetFloat(physBone).ToString();
        }
    }
}
