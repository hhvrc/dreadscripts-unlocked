// Reconstructed from: reverse-engineering/export/ADOverhaul2022/DreadScripts/ADOverhaul/ADOverhaul.cs
//
//   InstallEditorOverrides -> InstallInspectorOverrides, line 5065
//
// Line numbers are relative to the decompiled snapshot at the time of the port;
// the member names are the durable reference.
//
// DELIBERATE DEVIATION
// The export reads CustomEditorAttributes.s_Initialized in an async local function, polls it
// every 200 ms up to 31 times, installs the four overrides once it is true and otherwise logs
// "Failed to apply ADO's custom editors automatically." (lines 6168-6206). The port does not
// wait. It invokes CustomEditorAttributes.FindCustomEditorTypeByType for Transform so Unity
// builds its editor cache, then installs at once. That lookup is what sets s_Initialized, so the
// export was waiting for some other code to make the same call. The timeout message is gone. A failed
// lookup is logged as an exception and nothing is installed.
// The export installs all four inside one try block, so the first failure skips the rest. Install
// wraps each override separately.
// InspectorOverride replaces the four per-editor installers:
// ContactReceiverEditor.SetEditorOverride (line 1901), ContactSenderEditor.SetEditorOverride
// (line 2125), PhysBoneColliderEditor.InstallEditorOverride (line 2278) and
// PhysBoneEditor.InstallEditorOverride (line 3884). Those resolve the component type and the SDK
// editor type by name on every call and pass whatever FindType returns to OverrideCustomEditor.
// SetEnabled takes the component type from typeof, resolves the SDK editor only when switching
// back, and throws TypeLoadException when it is missing instead of writing null into Unity's
// table. The parameter polarity is flipped: the export's argument means "use the SDK editor".
//
// 2019 vs 2022
// InstallEditorOverrides and the four installers are token-identical in the 2019 build (2019 lines
// 6171, 1903, 2130, 2282 and 3891).
//
// NOTES
// The four installers are not claimed with line numbers here because the Inspector fields that
// construct each InspectorOverride live in the editor files.
//
// In Unity 2022.3.22, the package's minimum version, CustomEditorAttributes.cs has one
// FindCustomEditorTypeByType, static with (Type, bool) (line 36). Its first call runs Rebuild (line
// 40), which fills kSCustomEditors and kSCustomMultiEditors before returning. Nothing else calls
// Rebuild or clears s_Initialized. Both tables share one MonoEditorType object (lines 161 and 170), so
// changing the multi-edit entry also changes the single-object inspector.
// VRChat SDK 3.10.7 declares the four SDK editors under the names used here, each with a CustomEditor
// attribute for the exact component type and CanEditMultipleObjects, so each has a multi-edit entry.
//
// Audit status: VERIFIED -- InstallEditorOverrides (lines 6166-6207) and the four installers were compared
// with this file in both builds. The four targets and their order match. Every difference is listed
// above. The Unity and SDK behaviour was read from decompiled source, not run.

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
