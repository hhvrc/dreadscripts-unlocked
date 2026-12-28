// Reconstructed from: reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/ControllerEditor.cs
//
//   methodAlgo        -> harmonyInstances,   line 2556
//   _ProxyAlgo        -> patchingFailed,     line 2562
//   _StateAlgo        -> hasRetried,         line 2568
//   _GlobalAlgo       -> patchErrorLog,      line 2570
//   _TaskAlgo         -> patchAppliers,      line 2572
//   AddTests          -> defaultHarmony,     line 2575
//   ConnectReg        -> ApplyPatches,       line 2581
//   CalculateReg      -> RemoveAllPatches,   line 2596
//   ReflectReg        -> RetryPatching,      line 2770
//   DeleteReg         -> GetHarmony,         line 2779
//
//   PatchSwapEntry    -> PatchSwapEntry, line 2403, in HarmonyPatchManager.DeferredPatches.cs
//   m_SchemaAlgo      -> deferredPatches, line 2558, in HarmonyPatchManager.DeferredPatches.cs
//   IncludeReg        -> DeferPatch(string, Type, ...), line 2687, in HarmonyPatchManager.DeferredPatches.cs
//   RunReg            -> DeferPatch(string, MethodInfo, ...), line 2694, in HarmonyPatchManager.DeferredPatches.cs
//   CloneReg          -> ApplyDeferredPatch, line 2708, in HarmonyPatchManager.DeferredPatches.cs
//   RefAction<T>      -> RefAction<T>, line 2435, in HarmonyPatchManager.Delegates.cs
//
//   _003C_003Ec       -> NOT PORTED, line 2497 -- compiler-generated closure cache; see NOT PORTED
//   m_BroadcasterAlgo -> NOT PORTED, line 2560 -- written once at 2775, never read
//   _StructAlgo       -> NOT PORTED, line 2564 -- auto-retry-pending flag of the unported banner
//   _ServiceAlgo      -> NOT PORTED, line 2566 -- banner-dismissed flag of the unported banner
//   TestReg           -> NOT PORTED, line 2617 -- no caller left; see NOT PORTED
//   MapReg            -> NOT PORTED, line 2630 -- no caller left; see NOT PORTED
//   ValidateReg       -> NOT PORTED, line 2635 -- no caller left; see NOT PORTED
//   CustomizeReg      -> NOT PORTED, line 2640 -- no caller left; see NOT PORTED
//   RateReg           -> NOT PORTED, line 2645 -- no caller left; see NOT PORTED
//   DestroyReg        -> NOT PORTED, line 2661 -- no caller left; see NOT PORTED
//   GetReg            -> NOT PORTED, line 2666 -- no caller left; see NOT PORTED
//   CalcReg           -> NOT PORTED, line 2671 -- no caller left; see NOT PORTED
//   LoginReg          -> QueueAutomaticRetry, line 2715 -- the banner itself is replaced; see DELIBERATE DEVIATION
//   CreateReg         -> NOT PORTED, line 2797 -- first of the 44 MethodOf-style helpers; see NOT PORTED
//
// Line numbers are relative to the decompiled snapshot at the time of the port;
// the member names are the durable reference.
//
// NOTES
// The source is the nested type ControllerEditor.HarmonyPatchManager, decompiled lines 2401-3016,
// lifted to top level following the precedent set by PhysBoneEditor. The left column keeps the
// names the members had when first ported. In the current snapshot the same members read
// harmonyInstances, patchingFailed, hasRetried, patchErrorLog, patchAppliers, defaultHarmony,
// ApplyPatches, RemoveAllPatches, RetryPatching and GetHarmony.
//
// defaultHarmony carries [SpecialName] in the decompiled output (2574): a property getter the
// decompiler could not re-associate because the obfuscator renamed it off get_*. It is a property
// here.
//
// Despite the name, HarmonyPatchManager patches nothing in particular in this file. It owns the
// Harmony instances and the apply/remove lifecycle and accumulates patch failures. The patch
// targets are named in HarmonyPatchManager.CreationDefaults.cs, HarmonyPatchManager.Graph.cs and
// ControllerEditor.AnimationOverrides.cs. In the decompiled source they are named in eight
// registration routines at 14503-14515, 14896-14904, 15103-15107, 15374-15383, 16249, 16308,
// 16336-16351 and 17130-17134, all reached from RevertWrapper (7548).
//
// HarmonyLib is a real assembly reference. The bundled copy is
// unity/Assets/com.dreadscripts.unlocked.controllereditor/Editor/Dependencies/0Harmony.dll, whose
// importer carries defineConstraints '!VRC_SDK_VRCSDK3', so it is excluded whenever the VRChat SDK,
// which ships its own 0Harmony, is installed.
//
// The comment block after the namespace ("What actually gets patched") still cites line numbers
// from an older snapshot and describes the shipped patch set, not the one this package installs.
//
// NOT PORTED
// The registration helpers TestReg, MapReg, PatchByParameterType, PatchBySignature, RateReg,
// DestroyReg, GetReg and CalcReg (2617-2685) and the 44 delegate-to-MethodInfo helpers (2797-3015)
// were once ported as .Patching.cs and .MethodOf.cs and have since been removed. Nothing in the
// package or in tests/ calls them: the three installers resolve targets with AccessTools and call
// Harmony.Patch directly. The shipped behaviour they carried, which TryInstallPatch replaces: a
// missing target type logged "Couldn't find patch target type" (2622), a missing method threw out
// of the registration routine from Enumerable.First (2632), and a Harmony failure set
// patchingFailed and appended ex.Message to patchErrorLog (2656-2657).
//
// _003C_003Ec (2497-2554) holds the `p => p.ParameterType` lambdas of PatchBySignature and GetReg
// and the two retry lambdas of LoginReg, which AutomaticRetry replaces. The other owners are unported.
//
// PatchSwapEntry.ConnectProduct (2417) and ViewProduct (2429) are an always-null static and a test
// of it. See HarmonyPatchManager.DeferredPatches.cs.
//
// DELIBERATE DEVIATION
// 1. The default Harmony id is "com.dreadscripts.unlocked.controllereditor.tool". Shipped:
//    "com.dreadscripts.controllereditor.tool" (2577). HarmonyPatchManager.Graph.cs records that both
//    assemblies shared one owner id in 0.3.0 and detects the original's patches by method instead.
// 2. patchAppliers holds InstallCreationDefaults and InstallGraphTools. Shipped: the single entry
//    RevertWrapper (2572), which gates everything on the licence HMAC (7550-7554). The gate is not
//    reproduced.
// 3. ApplyPatches also carries [InitializeOnLoadMethod], so patches install at editor load. The
//    shipped trigger is the [CallbackMethod(0)] attribute, dispatched by ResolveAnnotation
//    (decompiled 8617). That dispatcher is not in the package, so [CallbackMethod(0)] and
//    [ControllerCallback(0)] are kept here but nothing reads them.
// 4. RemoveAllPatches first unsubscribes itself from AssemblyReloadEvents.beforeAssemblyReload and
//    SwitchClip and ControllerEditor.CommitStateRename from Selection.selectionChanged, and
//    ControllerEditor.CancelStateRename from Undo.undoRedoPerformed. The port's installers make these
//    subscriptions. The rest of the body matches 2596-2615.
// 5. RetryPatching is internal, clears patchErrorLog and calls ApplyPatches. Shipped (2770-2777):
//    private, leaves patchErrorLog untouched, writes the dead m_BroadcasterAlgo and calls
//    RevertWrapper directly.
// 6. TryInstallPatch and ReportPatchFailure are new. A failure records the full exception text and
//    also logs a Unity warning. Shipped RateReg and CalcReg record ex.Message only and log nothing.
//    Each hook is installed on its own here. In the shipped build a missing method throws and skips
//    the rest of its registration routine.
// 7. The failure banner LoginReg (2715-2768) is replaced by a HelpBox and a "Retry Animator
//    integration" button in ControllerEditor.Window.cs. The Hide button and the tooltip about
//    special characters in the project path are gone, and the retry button is there from the start.
//    QueueAutomaticRetry keeps the one automatic retry, four seconds after the message is first drawn,
//    and the "Retrying..." label. It waits on EditorApplication.update instead of a Task, and does
//    nothing if the button was used in the meantime.
//
// Audit status: VERIFIED -- every member of decompiled 2401-3016 is accounted for above. The five
// fields, defaultHarmony, ApplyPatches (2581-2593), RemoveAllPatches (2596-2615), RetryPatching
// (2770-2777) and GetHarmony (2779-2795) were compared statement by statement on 2026-12-28 and
// differ only as listed. LoginReg (2715-2768) was compared with QueueAutomaticRetry and the message in
// ControllerEditor.Window.cs. Not run in Unity for this audit.

using System;
using System.Collections.Generic;
using HarmonyLib;

namespace DreadScripts.ControllerEditor
{
    /// <summary>
    /// Owns the tool's Harmony instances and the apply/remove lifecycle around them, and records
    /// patch failures rather than letting them escape.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Everything this tool changes about the animator, animation and layer windows is a runtime
    /// patch over UnityEditor internals: those windows expose no extension points, so the only way
    /// to draw into them, recolour them or veto their behaviour is to intercept their private
    /// methods. That makes the whole feature set contingent on internals Unity is free to rename
    /// between versions, which is why a failed patch is recorded rather than thrown: the failure is
    /// appended to <see cref="patchErrorLog"/> and flagged in <see cref="patchingFailed"/>, and the
    /// tool runs with that one feature missing instead of failing to load.
    /// </para>
    /// <para>
    /// That safety net has a hole worth knowing about on a Unity version whose internals differ.
    /// It only covers the patching itself; the reflection lookups that find the targets are
    /// evaluated as arguments to the patch calls, so a renamed or removed internal throws
    /// <see cref="InvalidOperationException"/> out of the registration routine that named it and
    /// takes the rest of that routine's patch set with it. Renamed internals therefore fail in
    /// groups, and only failures inside Harmony itself degrade one feature at a time. See the
    /// remarks on the patch helpers.
    /// </para>
    /// <para>
    /// The Animator creation defaults are installed at editor load so the settings also
    /// work with the Controller Editor window closed. Unpatch before each domain reload.
    /// </para>
    /// </remarks>
    internal static partial class HarmonyPatchManager
    {
        internal static void TryInstallPatch(string target, System.Action install)
        {
            try { install(); }
            catch (System.Exception error)
            {
                ReportPatchFailure($"Controller Editor could not patch {target}: {error}");
            }
        }

        /// <summary>Marks patching as failed, records the message and logs a Unity warning.</summary>
        private static void ReportPatchFailure(string message)
        {
            patchingFailed = true;
            patchErrorLog += message + "\n";
            UnityEngine.Debug.LogWarning(message);
        }

        private const string defaultHarmonyId = "com.dreadscripts.unlocked.controllereditor.tool";

        /// <summary>
        /// Every Harmony instance created so far, keyed by id, so that <see cref="RemoveAllPatches"/>
        /// can unpatch each id's patches without knowing which methods they landed on.
        /// </summary>
        /// <remarks>
        /// Left null until the first <see cref="GetHarmony"/> call rather than initialised inline:
        /// creating the dictionary is the only work that happens before any patch is requested, and
        /// <see cref="RemoveAllPatches"/> uses the null to mean "nothing was ever patched".
        /// </remarks>
        internal static Dictionary<string, Harmony> harmonyInstances;

        /// <summary>
        /// Set when a patch fails so the editor window displays the warning and retry button.
        /// </summary>
        internal static bool patchingFailed;

        /// <summary>
        /// Records whether a retry has run, by the button or automatically. The automatic one runs once.
        /// </summary>
        internal static bool hasRetried;

        private static bool retryQueued;
        private static double retryTime;

        /// <summary>Queues the one automatic retry when the failure is first drawn. Returns whether it is still waiting.</summary>
        internal static bool QueueAutomaticRetry()
        {
            if (!hasRetried && !retryQueued && UnityEngine.Event.current.type == UnityEngine.EventType.Layout)
            {
                retryQueued = true;
                retryTime = UnityEditor.EditorApplication.timeSinceStartup + 4;
                UnityEditor.EditorApplication.update += AutomaticRetry;
            }
            return retryQueued;
        }

        private static void AutomaticRetry()
        {
            if (UnityEditor.EditorApplication.timeSinceStartup < retryTime) return;
            UnityEditor.EditorApplication.update -= AutomaticRetry;
            retryQueued = false;
            try
            {
                if (patchingFailed && !hasRetried) RetryPatching();
            }
            catch (Exception error) { UnityEngine.Debug.LogException(error); }
            UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
        }

        /// <summary>
        /// Patch failures shown in the editor warning. <see cref="RetryPatching"/> clears
        /// these messages before installing the patches again.
        /// </summary>
        internal static string patchErrorLog;

        /// <summary>
        /// The patch-application entry points, each paired with whether it has already run.
        /// </summary>
        /// <remarks>
        /// The flag is what makes <see cref="ApplyPatches"/> idempotent: the callback pipeline that
        /// invokes it runs on every tool window that opens, and applying a Harmony patch twice would
        /// stack two copies of every prefix.
        /// <para>
        /// Register only implemented editor integrations.
        /// </para>
        /// </remarks>
        internal static readonly (Action apply, bool applied)[] patchAppliers = { (InstallCreationDefaults, false), (InstallGraphTools, false) };

        /// <summary>The Harmony instance every patch that does not name an id lands on.</summary>
        private static Harmony defaultHarmony
        {
            get
            {
                return GetHarmony(defaultHarmonyId);
            }
        }

        /// <summary>
        /// Runs every patch-application entry point that has not run yet.
        /// </summary>
        [UnityEditor.InitializeOnLoadMethod]
        [CallbackMethod(0)]
        internal static void ApplyPatches()
        {
            for (int i = 0; i < patchAppliers.Length; i++)
            {
                (Action apply, bool applied) entry = patchAppliers[i];
                if (!entry.applied)
                {
                    // The flag is written before the call, not after, so an entry point that throws
                    // is not retried by the next ApplyPatches -- a half-applied patch set is left
                    // half-applied rather than being applied twice on top of itself.
                    patchAppliers[i] = (entry.apply, true);
                    patchAppliers[i].apply();
                }
            }
        }

        /// <summary>
        /// Unpatches everything this tool applied and re-arms the entry points, restoring the editor
        /// to stock behaviour.
        /// </summary>
        [ControllerCallback(0)]
        internal static void RemoveAllPatches()
        {
            UnityEditor.AssemblyReloadEvents.beforeAssemblyReload -= RemoveAllPatches;
            UnityEditor.Selection.selectionChanged -= SwitchClip;
            UnityEditor.Selection.selectionChanged -= ControllerEditor.CommitStateRename;
            UnityEditor.Undo.undoRedoPerformed -= ControllerEditor.CancelStateRename;
            if (harmonyInstances != null)
            {
                foreach (KeyValuePair<string, Harmony> instance in harmonyInstances)
                {
                    instance.Value.UnpatchAll(instance.Key);
                }

                harmonyInstances.Clear();
            }

            for (int i = 0; i < patchAppliers.Length; i++)
            {
                (Action apply, bool applied) entry = patchAppliers[i];
                if (entry.applied)
                {
                    patchAppliers[i] = (entry.apply, false);
                }
            }
        }

        /// <summary>
        /// Tears down every patch and applies them again from scratch, for when the first attempt
        /// partly failed.
        /// </summary>
        /// <remarks>
        /// <para>
        /// A retry is worth offering because the common cause of failure is transient rather than
        /// structural: patching runs early, and a target type whose assembly had not finished
        /// loading resolves fine a few seconds later.
        /// </para>
        /// <para>
        /// The deferred-patch registry is deliberately not cleared here, so a lazy patch that had
        /// already swapped in stays swapped in across a retry -- but its trigger patch was just
        /// removed by <see cref="RemoveAllPatches"/>, so the <see cref="ApplyDeferredPatch"/> call
        /// that would fire it can no longer happen. A retry therefore permanently disarms any
        /// deferred patch that had not triggered yet. Ported as shipped.
        /// </para>
        /// </remarks>
        internal static void RetryPatching()
        {
            hasRetried = true;
            RemoveAllPatches();
            patchingFailed = false;
            patchErrorLog = "";

            ApplyPatches();
        }

        /// <summary>
        /// Returns the Harmony instance for <paramref name="harmonyId"/>, creating it on first use.
        /// </summary>
        /// <param name="harmonyId">
        /// The id to group the patch under. Null, empty or whitespace means the tool's default id.
        /// </param>
        /// <remarks>
        /// Instances are shared per id rather than created per patch because <c>UnpatchAll</c> works
        /// by id: a patch applied through a throwaway instance would still be removable, but only by
        /// an instance that remembered the same id, so keeping one instance per id is what makes
        /// <see cref="RemoveAllPatches"/> complete.
        /// </remarks>
        private static Harmony GetHarmony(string harmonyId)
        {
            if (string.IsNullOrWhiteSpace(harmonyId))
            {
                return defaultHarmony;
            }

            if (harmonyInstances == null)
            {
                harmonyInstances = new Dictionary<string, Harmony>();
            }

            if (!harmonyInstances.TryGetValue(harmonyId, out Harmony harmony))
            {
                harmony = new Harmony(harmonyId);
                harmonyInstances.Add(harmonyId, harmony);
            }

            return harmony;
        }
    }
}

// ── What actually gets patched ───────────────────────────────────────────────────────────────
// Recorded here because the call sites are spread through the unported god class and are the only
// place the targets are named. Decompiled line numbers are for the current snapshot; the target
// types are resolved there from assembly-qualified name strings, listed at lines 15282-15287,
// 15694-15695, 15892-15896, 16166, 17121 and 17981.
//
// Animation window -- UnityEditor / UnityEditorInternal (applied at lines 15301-15318):
//   AnimationWindow.ShouldUpdateGameObjectSelection, .ShouldUpdateSelection   prefix
//   AnimationWindowControl.get_canPlay / get_canPreview / get_canRecord       prefix
//   AnimationWindowSelectionItem.GetEditorCurveValueType                      prefix + postfix
//   AnimationWindowSelectionItem.get_rootGameObject                           prefix
//   AddCurvesPopupHierarchyDataSource.FetchData                               prefix + postfix
//   AnimationWindowHierarchyGUI.DoNodeGUI                                     prefix + postfix
//   AnimationWindowHierarchyGUI.GenerateMenu, .DoAddCurveButton               postfix
//   AnimEditor.TabSelectionOnGUI                                              prefix, deferred
//     behind a postfix on AnimationWindow.OnGUI -- see .DeferredPatches.cs.
//   The get_can* prefixes and the two selection prefixes are the ones that return a substituted
//   value or veto the call outright; the rest add drawing and menu entries.
//
// Animator graph -- UnityEditor.Graphs (applied at lines 15701-15709, 15906-15910, 17136-17151):
//   AnimationStateMachine.EdgeGUI.get_selectedEdgeColor, .get_defaultTransitionColor,
//     .get_selectorTransitionColor                                            prefix
//   GraphGUI.get_gridMajorColor, .get_gridMinorColor                          prefix
//     -- six property getters replaced outright, which is how the tool recolours the graph.
//   Edge..ctor(Slot, Slot)                                                    postfix
//   AnimationStateMachine.EdgeGUI.DrawArrows, .EndSlotDragging, .EndDragging
//   Graph.AddNode (the bool overload)                                         postfix
//   AnimationStateMachine.Graph.SetStateMachines, .CreateNodeFromState,
//     .CreateNodeFromStateMachine, .CreateNodes
//   AnimatorControllerTool.DoGraphBottomBar, .AddNewLayer, .AddParameterMenu
//     (the last via ParameterControllerView, line 17987)
//   AnimationStateMachine.GraphGUI.OnGraphGUI, .HandleContextMenu, .NodeGUI,
//     .AddStateEmptyCallback
//   AnimationStateMachine.GraphGUI.HandleObjectDragging                       transpiler
//   AnimationBlendTree.GraphGUI.HandleNodeInput, .NodeGUI
//   StateNode / StateMachineNode / EntryNode / ExitNode / AnyStateNode .NodeUI and .Connect,
//     reached through AnimatorGraphReflection.TypeResolvers rather than by name.
//
// Layer list -- UnityEditor.Graphs.LayerControllerView (applied at lines 16180-16189):
//   .OnToolbarGUI, .OnGUI, .Init, .OnDrawLayer, .OnRemoveLayer, .RenameEnd, .OnSelectLayer
//   .ResetUI                                                                  transpiler
//   UnityEditorInternal.ReorderableList.DoLayoutList                          prefix
//     -- the only patch in the whole set on a public type.
//
// Miscellaneous:
//   UnityEditor.Unsupported.PasteToStateMachineFromPasteboard  prefix + postfix, line 17049
//   UnityEditor.GenericMenu.ShowAsContext                      postfix,          line 17108
//
// The three transpilers are the most version-fragile of the lot: a prefix that fails to resolve
// its target is caught and logged, but a transpiler that resolves and then fails to find the IL
// pattern it rewrites produces a method that compiles and misbehaves.
