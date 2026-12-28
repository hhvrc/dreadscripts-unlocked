// Reconstructed from: reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/EditorUtils.cs
//   CloneParameter(VRCExpressionParameters.Parameter) -> Clone, line 7650
//   CopyTo -> same, line 7657
//   SetNetworkSynced -> NOT PORTED, line 7666 -- CopyTo was its only caller and now copies the field with the others
//
// Line numbers are relative to the decompiled snapshot at the time of the port;
// the member names are the durable reference.
//
// DELIBERATE DEVIATION
// The export's CopyTo assigns name, valueType, saved and defaultValue by name, then copies
// networkSynced through a cached reflection lookup that tolerates an SDK without that field. Here
// every public, writable, serialised instance field of the installed Parameter type is copied. The
// reference SDK (VRCSDK3A.dll) declares exactly those five fields, so the copies are the same there.
// A later SDK that adds fields gets them copied too, which the original would not do.
// A null source throws TargetException here and NullReferenceException in the export.
//
// NOTES
// In the export CloneParameter is called twice from AddParameters (lines 7691 and 7702).
// AddParameters is not ported, so Clone and CopyTo have no caller outside this file. The two Clone calls in
// ControllerEditor.Actions.cs bind to the AnimatorControllerParameter overload.
// IsNetworkSynced (line 7749) is ported in EditorUtils.Parameters.cs.
// Historical port notes and mappings are archived at Git revision 306bc36.
//
// Audit status: VERIFIED -- both bodies diffed against lines 7717-7731, and the field set checked
// against the reference SDK. Clone matches statement by statement. CopyTo differs only as described
// above.

using System;
using System.Linq;
using System.Reflection;
using VRC.SDK3.Avatars.ScriptableObjects;

namespace DreadScripts.ControllerEditor
{
    internal static partial class EditorUtils
    {
        /// <summary>A detached copy of the parameter.</summary>
        internal static VRCExpressionParameters.Parameter Clone(this VRCExpressionParameters.Parameter parameter)
        {
            VRCExpressionParameters.Parameter copy = new VRCExpressionParameters.Parameter();
            parameter.CopyTo(copy);
            return copy;
        }

        // Include the installed SDK's width, interpolation and representation fields when available.
        private static readonly FieldInfo[] ParameterFields = typeof(VRCExpressionParameters.Parameter)
            .GetFields(BindingFlags.Instance | BindingFlags.Public)
            .Where(field => !field.IsInitOnly && !field.IsDefined(typeof(NonSerializedAttribute), false)).ToArray();

        internal static void CopyTo(this VRCExpressionParameters.Parameter parameter,
            VRCExpressionParameters.Parameter destination)
        {
            foreach (var field in ParameterFields) field.SetValue(destination, field.GetValue(parameter));
        }
    }
}
