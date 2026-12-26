// Reconstructed from: reverse-engineering/export/ADOverhaul2022/DreadScripts/ADOverhaul/ADOverhaul.cs
//
// Ported region: the [DidReloadScripts] hook that reinstalls the replacement inspectors, and the
// captured-variable display class holding its body. Line numbers are relative to the current
// snapshot; the decompiled names are the durable reference.
//
//   WriteConfiguration              -> InstallInspectorOverrides,   line 6756
//
// Unity builds its editor cache lazily. Request a lookup before replacing entries.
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

            Install(PhysBoneEditor.InstallEditorOverride);
            Install(PhysBoneColliderEditor.InstallEditorOverride);
            Install(ContactSenderEditor.InstallEditorOverride);
            Install(ContactReceiverEditor.InstallEditorOverride);
        }

        private static void Install(Action<bool> install)
        {
            try
            {
                install(false);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
            }
        }
    }
}
