// Reconstructed from: reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/ControllerEditor.cs
//   (nested type ControllerEditor.HarmonyPatchManager)
//   PatchSwapEntry -> PatchSwapEntry,                      line 2403
//   m_SchemaAlgo   -> deferredPatches,                     line 2558
//   IncludeReg     -> DeferPatch(string, Type, ...),       line 2687
//   RunReg         -> DeferPatch(string, MethodInfo, ...), line 2694
//   CloneReg       -> ApplyDeferredPatch,                  line 2708
// Line numbers are relative to the decompiled snapshot at the time of the port; the type and
// member names are the durable reference. See HarmonyPatchManager.cs for the type-level header.
//
// Not ported from PatchSwapEntry: the static field ConnectProduct (line 2417) and the method
// ViewProduct (line 2429), which returns whether it is null. Nothing anywhere in the assembly
// assigns ConnectProduct, so ViewProduct is a constant true. Obfuscator/licensing scaffolding
// with no behaviour behind it.
//
// DELIBERATE DEVIATION
// Two failure paths report differently from the shipped build. What gets patched is unchanged.
//   * RunReg wraps the trigger patch in try/catch and calls Debug.LogException. The port passes it
//     to TryInstallPatch (HarmonyPatchManager.cs), so a failure sets patchingFailed, appends to
//     patchErrorLog and logs a warning, which puts it in the window's patch-failure banner.
//   * ApplyDeferredPatch calls RateReg(target, prefix, postfix, transpiler). RateReg's catch sets
//     patchingFailed and appends only ex.Message. The port inlines the same null-guarded
//     HarmonyMethod construction against defaultHarmony and reports through ReportPatchFailure,
//     which adds the key and the full exception text and also logs a warning.
//
// Audit status: VERIFIED -- re-diffed in full on 2026-12-27 against the current snapshot of
// reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/ControllerEditor.cs,
// after the two edits made since the a81abe4 stamp. PatchSwapEntry with its six fields and
// constructor (2403-2427), deferredPatches (2558), IncludeReg (2687-2692) and the entry store in
// RunReg (2696-2697) match statement for statement, as do the dictionary read and the Unpatch call
// in ApplyDeferredPatch (2710-2711). The two edited failure paths are the deviations listed above
// and were read on both sides: RateReg (2645-2659) passes an empty id to GetHarmony (2779-2795),
// which returns defaultHarmony() for it, so the inlined defaultHarmony.Patch reaches the same
// instance, and its three null guards match RateReg's. ConnectProduct (2417) is still read only by ViewProduct
// (2431) and assigned nowhere in the export. `readonly` on deferredPatches remains the only other
// difference. Not covered: whether a failed deferred patch actually shows in the banner at
// runtime, which needs the editor.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace DreadScripts.ControllerEditor
{
    internal static partial class HarmonyPatchManager
    {
        /// <summary>
        /// A patch that has been registered but not applied, together with the method whose first
        /// execution should apply it.
        /// </summary>
        internal struct PatchSwapEntry
        {
            /// <summary>The method watched for a first call.</summary>
            internal readonly MethodInfo triggerMethod;

            /// <summary>
            /// The postfix placed on <see cref="triggerMethod"/>, whose job is to call
            /// <see cref="ApplyDeferredPatch"/> and then remove itself.
            /// </summary>
            internal readonly MethodInfo triggerPatch;

            /// <summary>The method that is actually meant to be patched.</summary>
            internal readonly MethodInfo targetMethod;

            internal readonly MethodInfo prefix;

            internal readonly MethodInfo postfix;

            internal readonly MethodInfo transpiler;

            internal PatchSwapEntry(MethodInfo triggerMethod, MethodInfo triggerPatch, MethodInfo targetMethod,
                MethodInfo prefix = null, MethodInfo postfix = null, MethodInfo transpiler = null)
            {
                this.triggerMethod = triggerMethod;
                this.triggerPatch = triggerPatch;
                this.targetMethod = targetMethod;
                this.prefix = prefix;
                this.postfix = postfix;
                this.transpiler = transpiler;
            }
        }

        /// <summary>
        /// Patches registered for later application, keyed by the name the trigger postfix passes
        /// back to <see cref="ApplyDeferredPatch"/>.
        /// </summary>
        /// <remarks>
        /// A plain string key rather than the trigger method itself because the postfix that fires
        /// the swap is a static method with no access to the entry it belongs to; a literal name is
        /// the only thing it can carry.
        /// </remarks>
        private static readonly Dictionary<string, PatchSwapEntry> deferredPatches = new Dictionary<string, PatchSwapEntry>();

        /// <summary>
        /// Registers a patch to be applied the first time <paramref name="triggerMethodName"/> on
        /// <paramref name="triggerType"/> runs, resolving both methods by name.
        /// </summary>
        /// <param name="key">The name <paramref name="triggerPatch"/> will pass back.</param>
        /// <param name="triggerPatch">
        /// The postfix to install on the trigger. It is expected to call
        /// <see cref="ApplyDeferredPatch"/> with <paramref name="key"/>.
        /// </param>
        internal static void DeferPatch(string key, Type triggerType, string triggerMethodName, MethodInfo triggerPatch,
            Type targetType, string targetMethodName, MethodInfo prefix = null, MethodInfo postfix = null,
            MethodInfo transpiler = null)
        {
            MethodInfo triggerMethod = AccessTools.GetDeclaredMethods(triggerType).First(m => m.Name == triggerMethodName);
            MethodInfo targetMethod = AccessTools.GetDeclaredMethods(targetType).First(m => m.Name == targetMethodName);
            DeferPatch(key, triggerMethod, triggerPatch, targetMethod, prefix, postfix, transpiler);
        }

        /// <summary>
        /// Registers a patch to be applied the first time <paramref name="triggerMethod"/> runs.
        /// </summary>
        /// <remarks>
        /// <para>
        /// The indirection exists because some of the tool's targets are only reachable once the
        /// window that owns them has been constructed: patching them at startup would either fail or
        /// force the editor to load a window the user has not opened. Watching a cheap, always-hit
        /// method on that window -- its <c>OnGUI</c> -- and swapping the real patch in on the first
        /// frame it draws costs nothing until the feature is actually wanted.
        /// </para>
        /// <para>
        /// The entry is recorded before the trigger is patched, so that a trigger patch which
        /// somehow fires during <see cref="Harmony.Patch"/> still finds its entry.
        /// </para>
        /// </remarks>
        internal static void DeferPatch(string key, MethodInfo triggerMethod, MethodInfo triggerPatch,
            MethodInfo targetMethod, MethodInfo prefix = null, MethodInfo postfix = null, MethodInfo transpiler = null)
        {
            deferredPatches[key] = new PatchSwapEntry(triggerMethod, triggerPatch, targetMethod, prefix, postfix, transpiler);

            TryInstallPatch(key + " trigger", () =>
                defaultHarmony.Patch(triggerMethod, null, new HarmonyMethod(triggerPatch)));
        }

        /// <summary>
        /// Removes the trigger patch registered under <paramref name="key"/> and applies the real
        /// patch it was standing in for.
        /// </summary>
        /// <remarks>
        /// Called from the trigger postfix itself, which means Harmony is asked to unpatch a method
        /// that is currently executing. That is supported -- the running invocation finishes against
        /// the already-emitted body and only subsequent calls see the restored method -- but it does
        /// mean the postfix runs exactly once more than a reader might expect on the frame of the
        /// swap.
        /// <para>
        /// Throws <see cref="KeyNotFoundException"/> for an unregistered key, and the entry is left
        /// in the dictionary after the swap, so a second call re-unpatches an already-unpatched
        /// trigger (a no-op) and applies the target patch a second time on top of the first. Nothing
        /// in the tool calls it twice. Ported as shipped.
        /// </para>
        /// </remarks>
        internal static void ApplyDeferredPatch(string key)
        {
            PatchSwapEntry entry = deferredPatches[key];
            defaultHarmony.Unpatch(entry.triggerMethod, entry.triggerPatch);
            try
            {
                defaultHarmony.Patch(entry.targetMethod,
                    entry.prefix == null ? null : new HarmonyMethod(entry.prefix),
                    entry.postfix == null ? null : new HarmonyMethod(entry.postfix),
                    entry.transpiler == null ? null : new HarmonyMethod(entry.transpiler));
            }
            catch (System.Exception error)
            {
                ReportPatchFailure($"Deferred patch {key} failed: {error}");
            }
        }
    }
}
