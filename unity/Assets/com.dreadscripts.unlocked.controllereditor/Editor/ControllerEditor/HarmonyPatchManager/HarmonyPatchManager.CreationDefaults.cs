// Reconstructed from: reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/ControllerEditor.cs
// Audit status: UNAUDITED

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
                Array.IndexOf(ControllerEditor.CategoryPaths(layers, layerView == 2), openCategory) >= 0;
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
