// Reconstructed from: reverse-engineering/export/ADOverhaul2022/DreadScripts/ADOverhaul/ADOverhaul.cs
//
// Ported region: the [DidReloadScripts] hook that reinstalls the replacement inspectors, and the
// captured-variable display class holding its body. Line numbers are relative to the current
// snapshot; the decompiled names are the durable reference.
//
//   WriteConfiguration              -> InstallInspectorOverrides,   line 6756
//
// Unity builds its editor cache lazily. Request a lookup before replacing entries.
// Audit status: UNAUDITED

using System;
using System.Reflection;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEngine;

namespace DreadScripts.ADOverhaul
{
    internal sealed partial class ADOverhaul
    {
        [DidReloadScripts]
        private static void InstallInspectorOverrides()
        {
            try
            {
                var cache = typeof(Editor).Assembly.GetType("UnityEditor.CustomEditorAttributes", true);
                var lookup = cache.GetMethod("FindCustomEditorTypeByType",
                    BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static);
                if (lookup == null) throw new MissingMethodException(cache.FullName, "FindCustomEditorTypeByType");
                lookup.Invoke(null, new object[] { typeof(Transform), false });
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                return;
            }

            Install(PhysBoneEditor.Inspector);
            Install(PhysBoneColliderEditor.Inspector);
            Install(ContactSenderEditor.Inspector);
            Install(ContactReceiverEditor.Inspector);
        }

        private static void Install(InspectorOverride inspector)
        {
            try
            {
                inspector.SetEnabled(true);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
            }
        }
    }

    internal sealed class InspectorOverride
    {
        private readonly Type component;
        private readonly Type replacement;
        private Type sdkEditor;
        internal bool Enabled { get; private set; }

        internal InspectorOverride(Type component, Type replacement)
        {
            this.component = component;
            this.replacement = replacement;
        }

        internal void SetEnabled(bool enabled)
        {
            // Only the SDK inspector is internal. Resolve it on the first switch back.
            var editor = enabled ? replacement : (sdkEditor ??= Common.EditorTypeLookup.Find(component.Name + "Editor"));
            if (editor == null) throw new TypeLoadException(component.Name + "Editor");
            ADOEditorUtility.OverrideCustomEditor(component, editor);
            Enabled = enabled;
        }
    }
}
