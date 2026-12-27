// Reconstructed from: reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/EditorUtils.cs
// Historical port notes and mappings are archived at Git revision 306bc36.
// Audit status: UNAUDITED -- recheck against the export before verifying.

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
