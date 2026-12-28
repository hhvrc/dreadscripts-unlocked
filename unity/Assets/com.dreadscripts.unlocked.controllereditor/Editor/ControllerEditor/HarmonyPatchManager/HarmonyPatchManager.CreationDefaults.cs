// Reconstructed from: reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/ControllerEditor.cs
//
//   applyDefaultStateSettingsMethod -> NOT PORTED, line 4943 -- cached MethodInfo of ApplyDefaultStateSettings
//   ApplyDefaultStateSettings       -> ApplyStateDefaults, line 11792
//   AddNewLayerPrefix               -> dissolved into SetLayerNodePositions, line 14071, in ControllerEditor.Templates.cs
//   AddEmptyStatePrefix             -> AddEmptyState, line 14666
//   HandleObjectDraggingTranspiler  -> InjectDefaults, line 14675
//   StateNodeConnectPost            -> dissolved into InjectDefaults, line 15335
//   AnyStateNodeConnectPost         -> dissolved into InjectDefaults, line 15374
//
// Line numbers are relative to the decompiled snapshot at the time of the port;
// the member names are the durable reference.
//
// NOTES
// This partial holds the patches that apply the configured defaults to layers, states and
// transitions created from the Animator window. It is a reimplementation: no method here is a
// transcription of its decompiled counterpart.
//
// AddNewLayerPrefix is claimed by ControllerEditor.Templates.cs for its entry/any/exit position
// writes. The rest of that prefix (15799-15821) is replaced here by BeforeNewLayer and
// AfterNewLayer, with the category naming and tagging delegated to ControllerEditor.FileNewLayer.
//
// InstallCreationDefaults, Install, BeforeNewLayer, AfterNewLayer and ApplyTransitionDefaults have
// no decompiled member of their own. The shipped registrations they stand in for are the
// AddNewLayer line of PatchLayerView (15382) and the AddStateEmptyCallback and two Connect lines
// of PatchGraphNodes (16339, 16347-16348) plus the HandleObjectDragging line of
// PatchStateMachineGraphGUI (15106).
//
// DELIBERATE DEVIATION
// 1. Gates. useLayerDefaults, useStateDefaults and useTransitionDefaults are additions, on by
//    default (EditorSettings.Fields.cs). The shipped handlers always apply their defaults.
// 2. Copy method. Shipped CopyStateSettings (13535-13543) and CopyTransitionSettings (13868-13882)
//    copy the whole object and restore some fields. Here fourteen state and ten transition
//    properties are copied by name. For transitions the result is the same: the fields left out are
//    conditions, destination, isExit and name, which the shipped method restores on the target. For
//    states the fields left out are behaviours, transitions and the legacy position. The shipped
//    template editor (3686-3795, 3865-3896) has no control for any of them.
// 3. Empty state. Shipped AddEmptyStatePrefix (16394-16401) replaces Unity's callback: it adds the
//    state itself under defaultState.name at the position rounded to 10, copies defaults, assigns
//    defaultState.motion, calls RebuildGraph and returns false. Here Unity's callback still runs
//    and InjectDefaults swaps its AddState(string, Vector3) call for AddEmptyState, which uses the
//    template name only when defaults are on and the name is not blank, and passes it through
//    MakeUniqueStateName. Rounding matches (Mathf.Round(v / 10) * 10 against RoundToNearest(10)).
// 4. Dragged motions. The shipped transpiler (16403-16430) inserts ldloc + call after the stloc
//    that follows each callvirt to a non-void AnimatorStateMachine.AddState. InjectDefaults emits
//    dup + ldc + call directly after any call returning AnimatorState named AddState, and is also
//    installed on AddStateFromNewBlendTreeCallback and AddStateFromSelectedMotionCallback, which
//    the shipped build does not patch.
// 5. Transitions. The shipped build postfixes StateNode.Connect and AnyStateNode.Connect and
//    restyles the last transition (17054-17120). For a sub-state machine it also opens a second
//    GenericMenuForStateMachineNode after Unity's own. Here InjectDefaults follows each
//    AddTransition, AddExitTransition and AddAnyStateTransition call inside Connect and its lambdas,
//    so there is one menu. canTransitionToSelf is forced true for the StateNode calls, as shipped
//    (17080, 17089), and taken from the template for any-state transitions.
//    Unity opens no menu from Any State to the "(Up)" node: AnyStateNode.Connect tests for the parent
//    machine first. The shipped second menu skips that test and could add an any-state transition into
//    the parent machine. That came from always opening a second menu, so Unity's rule is kept here.
// 6. New layer. The shipped prefix replaces AnimatorControllerTool.AddNewLayer and returns false:
//    it builds the name with the open category prefix, calls AddLayer(name, weight, mask), selects
//    the new layer, scrolls to layers * 40, writes the three node positions, adds the
//    "_category:" tag in tag view and rebuilds the category tree. Here Unity adds and selects the
//    layer and AfterNewLayer edits it afterwards, only when exactly one layer was added. The scroll
//    uses CurrentLayerRowHeight (20 or 40) instead of the fixed 40. Category filing additionally
//    requires the category view to be enabled, to belong to this controller, and the open category
//    to still exist. That check rebuilds the panel's tree from the current layers, so nested base
//    categories such as "A/Base" count and get "A/Base/New Layer" or the matching tag, as shipped.
// 7. Failure handling. A missing type or callback is reported per callback through
//    ReportPatchFailure. The shipped PatchByName throws from Enumerable.First on a missing method.
// 8. InstallCreationDefaults subscribes RemoveAllPatches to beforeAssemblyReload. The shipped
//    build has no such subscription.
//
// Audit status: VERIFIED -- every method was compared on 2026-12-28 with 13530-13543, 13868-13882,
// 15799-15821, 16394-16430 and 17054-17120. The injection points were checked in the IL of
// UnityEditor.Graphs: AddStateEmptyCallback, both AddState(string, Vector3) calls in
// HandleObjectDragging, the blend tree and selected-motion callbacks, and both Connect methods. The
// lambdas there are named `<Connect>b__18_0` and `<Connect>b__7_0`, so the prefix match finds them,
// and each replacement keeps the stack balanced. Not run in Unity for this audit.

using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace DreadScripts.ControllerEditor
{
    internal static partial class HarmonyPatchManager
    {
        // Patch the Animator UI call sites only. SDKs, paste and controller builders
        // must retain ownership of the values they assign through Unity's public API.
        private static void InstallCreationDefaults()
        {
            AssemblyReloadEvents.beforeAssemblyReload += RemoveAllPatches;
            const string graph = "AnimationStateMachine.";
            Install("AnimatorControllerTool", "AddNewLayer");
            Install(graph + "GraphGUI", "AddStateEmptyCallback", "AddStateFromNewBlendTreeCallback",
                "AddStateFromSelectedMotionCallback", "HandleObjectDragging");
            Install(graph + "StateNode", "Connect");
            Install(graph + "AnyStateNode", "Connect");
        }

        private static void Install(string name, params string[] callbacks)
        {
            var type = Type.GetType("UnityEditor.Graphs." + name + ", UnityEditor.Graphs");
            if (type == null)
            {
                ReportPatchFailure("Controller Editor cannot find " + name);
                return;
            }

            foreach (var callback in callbacks)
            {
                bool found = false;
                foreach (var method in AccessTools.GetDeclaredMethods(type))
                {
                    // Sub-state machine destination menus finish Connect in a lambda.
                    if (method.Name != callback && !method.Name.StartsWith("<" + callback + ">b__")) continue;
                    try
                    {
                        if (method.Name == "AddNewLayer")
                            defaultHarmony.Patch(method,
                                prefix: new HarmonyMethod(typeof(HarmonyPatchManager), nameof(BeforeNewLayer)),
                                postfix: new HarmonyMethod(typeof(HarmonyPatchManager), nameof(AfterNewLayer)));
                        else
                            defaultHarmony.Patch(method, transpiler: new HarmonyMethod(
                                typeof(HarmonyPatchManager), nameof(InjectDefaults)));
                        found = true;
                    }
                    catch (Exception error)
                    {
                        ReportPatchFailure($"Controller Editor could not patch {name}.{method.Name}: {error}");
                    }
                }
                if (!found) ReportPatchFailure($"Controller Editor defaults unavailable for {name}.{callback}");
            }
        }

        private static IEnumerable<CodeInstruction> InjectDefaults(IEnumerable<CodeInstruction> instructions,
            MethodBase __originalMethod)
        {
            foreach (var op in instructions)
            {
                if ((op.opcode != OpCodes.Call && op.opcode != OpCodes.Callvirt) || !(op.operand is MethodInfo call))
                {
                    yield return op;
                    continue;
                }

                if (__originalMethod.Name == "AddStateEmptyCallback" &&
                    call == AccessTools.Method(typeof(AnimatorStateMachine), "AddState", new[] { typeof(string), typeof(Vector3) }))
                {
                    op.opcode = OpCodes.Call;
                    op.operand = AccessTools.Method(typeof(HarmonyPatchManager), nameof(AddEmptyState));
                    yield return op;
                    continue;
                }

                yield return op;

                if (call.ReturnType == typeof(AnimatorState) && call.Name == "AddState")
                {
                    yield return new CodeInstruction(OpCodes.Dup);
                    yield return new CodeInstruction(__originalMethod.Name == "AddStateEmptyCallback"
                        ? OpCodes.Ldc_I4_1 : OpCodes.Ldc_I4_0);
                    yield return new CodeInstruction(OpCodes.Call, AccessTools.Method(
                        typeof(HarmonyPatchManager), nameof(ApplyStateDefaults)));
                }
                else if (call.ReturnType == typeof(AnimatorStateTransition) &&
                    (call.Name == "AddTransition" || call.Name == "AddExitTransition" || call.Name == "AddAnyStateTransition"))
                {
                    yield return new CodeInstruction(OpCodes.Dup);
                    // StateNode.Connect forces self transitions even for a destination
                    // chosen in the nested machine menu. AnyStateNode uses the template.
                    yield return new CodeInstruction(call.Name == "AddAnyStateTransition"
                        ? OpCodes.Ldc_I4_0 : OpCodes.Ldc_I4_1);
                    yield return new CodeInstruction(OpCodes.Call, AccessTools.Method(
                        typeof(HarmonyPatchManager), nameof(ApplyTransitionDefaults)));
                }
            }
        }

        // Only the toolbar command owns these defaults. Named layer additions
        // from other tools share Unity's AddLayer helper and must stay untouched.
        private static void BeforeNewLayer(object __instance, out (AnimatorController controller, int count) __state)
        {
            var controller = HostController(__instance);
            __state = (controller, controller ? controller.layers.Length : 0);
        }

        /// <summary>Reveals a newly added layer and applies the open category and configured defaults when applicable.</summary>
        private static void AfterNewLayer(object __instance, (AnimatorController controller, int count) __state)
        {
            var controller = __state.controller;
            if (!controller || controller.layers.Length != __state.count + 1) return;
            var settings = EditorSettings.Instance;
            var layers = controller.layers;
            bool categorize = settings.displayCategoryView && controller == categoryController &&
                categoryMode == layerView && layerView != 0 && !string.IsNullOrEmpty(openCategory) &&
                ControllerEditor.BuildLayerTree(layers, (LayerViewViewType)layerView).FindNode(openCategory) != null;
            var view = AccessTools.Field(__instance.GetType(), "m_LayerEditor")?.GetValue(__instance);
            if (view != null)
            {
                AccessTools.Field(view.GetType(), "m_LayerScroll")?.SetValue(view, new Vector2(0, layers.Length * CurrentLayerRowHeight));
                if (view == layerViewInstance && categoryMode != 0)
                    revealLayer = layers[layers.Length - 1].stateMachine;
            }
            if (!settings.useLayerDefaults && !categorize) return;
            var layer = layers[layers.Length - 1];
            if (categorize) ControllerEditor.FileNewLayer(controller, layer, openCategory, layerView == 2);
            if (settings.useLayerDefaults)
            {
                layer.defaultWeight = settings.defaultLayerWeight.Value;
                layer.avatarMask = settings.defaultLayerMask.value as AvatarMask;
                ControllerEditor.SetLayerNodePositions(layer.stateMachine);
            }
            controller.layers = layers;
        }

        internal static AnimatorState AddEmptyState(AnimatorStateMachine machine, string name, Vector3 position)
        {
            var settings = EditorSettings.Instance;
            if (settings.useStateDefaults && settings.defaultState && !string.IsNullOrWhiteSpace(settings.defaultState.name))
                name = settings.defaultState.name;
            position.x = Mathf.Round(position.x / 10) * 10;
            position.y = Mathf.Round(position.y / 10) * 10;
            var state = machine.AddState(machine.MakeUniqueStateName(name), position);
            ApplyStateDefaults(state, true);
            return state;
        }

        internal static void ApplyStateDefaults(AnimatorState state, bool empty)
        {
            var settings = EditorSettings.Instance;
            var source = settings.defaultState;
            if (!settings.useStateDefaults || !source || !state) return;
            if (empty) state.motion = source.motion;
            state.tag = source.tag;
            state.writeDefaultValues = source.writeDefaultValues;
            state.iKOnFeet = source.iKOnFeet;
            state.speed = source.speed;
            state.mirror = source.mirror;
            state.cycleOffset = source.cycleOffset;
            state.speedParameter = source.speedParameter;
            state.speedParameterActive = source.speedParameterActive;
            state.mirrorParameter = source.mirrorParameter;
            state.mirrorParameterActive = source.mirrorParameterActive;
            state.cycleOffsetParameter = source.cycleOffsetParameter;
            state.cycleOffsetParameterActive = source.cycleOffsetParameterActive;
            state.timeParameter = source.timeParameter;
            state.timeParameterActive = source.timeParameterActive;
        }

        internal static void ApplyTransitionDefaults(AnimatorStateTransition target, bool fromStateNode = false)
        {
            var settings = EditorSettings.Instance;
            var source = settings.defaultTransition;
            if (!settings.useTransitionDefaults || !source || !target) return;
            target.hasExitTime = source.hasExitTime;
            target.exitTime = source.exitTime;
            target.hasFixedDuration = source.hasFixedDuration;
            target.duration = source.duration;
            target.offset = source.offset;
            target.interruptionSource = source.interruptionSource;
            target.orderedInterruption = source.orderedInterruption;
            target.canTransitionToSelf = fromStateNode || source.canTransitionToSelf;
            target.mute = source.mute;
            target.solo = source.solo;
        }
    }
}
