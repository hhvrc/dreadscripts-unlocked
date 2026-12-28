// Reconstructed from: reverse-engineering/export/ADOverhaul2022/DreadScripts/ADOverhaul/ADOEditorUtility.cs
//   reverse-engineering/export/ADOverhaul2019/DreadScripts/ADOverhaul/ADOEditorUtility.cs
//
//   customEditorAttributesType -> customEditorAttributesType, line 1590
//   monoEditorTypeType -> monoEditorTypeType, line 1592
//   customMultiEditorsField -> customMultiEditorsField, line 1594
//   inspectorTypeField -> inspectorTypeField, line 1596
//   inspectorWindowType -> inspectorWindowType, line 1598
//   refreshInspectorsMethod -> refreshInspectorsMethod, line 1600
//   OverrideCustomEditor -> same, line 3203
//   RefreshInspectors -> same, line 3217
//
// Line numbers are relative to the decompiled snapshot at the time of the port; the member names
// are the durable reference.
//
// DELIBERATE DEVIATION
// The six cache fields are private instead of internal. Neither build reads them outside these two
// methods.
//
// 2019 vs 2022
// Both methods agree, including every type name, member name and binding flag (2019 lines 3424 and
// 3438). Only kSCustomMultiEditors is written in either build.
//
// NOTES
// The text field dropdown and object selector helpers no longer live in this file and are not covered.
//
// Audit status: VERIFIED -- all six fields and both methods diffed statement by statement against
// both builds. This is a source comparison. The Unity internals were not exercised in this pass.

using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace DreadScripts.ADOverhaul
{
    internal static partial class ADOEditorUtility
    {
        private static Type customEditorAttributesType;

        private static Type monoEditorTypeType;

        /// <summary>Binding for Unity’s registry of custom editors that support multiple targets.</summary>
        private static FieldInfo customMultiEditorsField;

        /// <summary>Binding for the inspector type stored in each custom editor registration.</summary>
        private static FieldInfo inspectorTypeField;

        /// <summary>
        /// Repoints the inspector Unity draws for <paramref name="inspectedType"/> at
        /// <paramref name="editorType"/>, for the rest of the session.
        /// </summary>
        /// <remarks>
        /// This is how the tool takes over the built-in VRChat component inspectors without shipping
        /// a <c>[CustomEditor]</c> that would permanently claim them: it rewrites Unity's own
        /// editor-type table in memory, so the override can be turned back off from the settings.
        /// The table maps a type to a list of candidate editors; only the first entry is repointed,
        /// which is the one Unity picks. The write is not persisted -- a domain reload restores
        /// Unity's own mapping, and the caller re-applies it.
        /// </remarks>
        internal static void OverrideCustomEditor(Type inspectedType, Type editorType)
        {
            if (customEditorAttributesType == null)
            {
                customEditorAttributesType = Type.GetType("UnityEditor.CustomEditorAttributes, UnityEditor, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null");
                monoEditorTypeType = Type.GetType("UnityEditor.CustomEditorAttributes+MonoEditorType, UnityEditor, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null");
                customMultiEditorsField = customEditorAttributesType.GetField("kSCustomMultiEditors", BindingFlags.Static | BindingFlags.NonPublic);
                inspectorTypeField = monoEditorTypeType.GetField("m_InspectorType", BindingFlags.Instance | BindingFlags.Public);
            }

            IList candidates = (customMultiEditorsField.GetValue(null) as IDictionary)[inspectedType] as IList;
            inspectorTypeField.SetValue(candidates[0], editorType);

            RefreshInspectors();
        }

        private static Type inspectorWindowType;

        private static MethodInfo refreshInspectorsMethod;

        /// <summary>
        /// Makes every open inspector rebuild its editors, so a change to the editor-type table takes
        /// effect without the user reselecting.
        /// </summary>
        internal static void RefreshInspectors()
        {
            if (inspectorWindowType == null)
            {
                inspectorWindowType = Type.GetType("UnityEditor.InspectorWindow, UnityEditor, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null");
                refreshInspectorsMethod = inspectorWindowType.GetMethod("RefreshInspectors", BindingFlags.Static | BindingFlags.NonPublic);
            }

            refreshInspectorsMethod.Invoke(null, null);
        }
    }
}
