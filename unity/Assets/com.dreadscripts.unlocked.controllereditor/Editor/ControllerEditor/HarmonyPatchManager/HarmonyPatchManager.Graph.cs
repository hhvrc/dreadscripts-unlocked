using System;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace DreadScripts.ControllerEditor
{
    internal static partial class HarmonyPatchManager
    {
        private static void InstallGraphTools()
        {
            const string state = "AnimationStateMachine.";
            void Hook(string type, string method, string prefix, string finalizer = null)
            {
                try
                {
                    var target = Type.GetType("UnityEditor.Graphs." + type + ", UnityEditor.Graphs", true);
                    var original = AccessTools.DeclaredMethod(target, method);
                    defaultHarmony.Patch(original, prefix: new HarmonyMethod(typeof(HarmonyPatchManager), prefix),
                        finalizer: finalizer == null ? null : new HarmonyMethod(typeof(HarmonyPatchManager), finalizer));
                }
                catch (Exception ex) { ReportPatchFailure($"Controller Editor could not patch {type}.{method}: {ex}"); }
            }
            Hook("LayerControllerView", "OnToolbarGUI", nameof(LayerToolbar));
            Hook("LayerControllerView", "OnGUI", nameof(LayerPanel));
            Hook("LayerControllerView", "OnDrawLayer", nameof(LayerNumber));
            Hook("ParameterControllerView", "OnDrawParameter", nameof(ParameterLabel));
            Hook("AnimatorControllerTool", "set_selectedLayerIndex", nameof(FrameSelectedLayer));
            Hook("GraphGUI", "get_gridMinorColor", nameof(GridColor));
            Hook("GraphGUI", "get_gridMajorColor", nameof(GridColor));
            Hook("GraphGUI", "DrawGrid", nameof(GridBackground));
            foreach (var name in new[] { "selectedEdgeColor", "selectorTransitionColor", "defaultTransitionColor" })
                Hook(state + "EdgeGUI", "get_" + name, nameof(EdgeColor));
            Hook(state + "EdgeGUI", "DrawEdge", nameof(NormalEdgeColor));
            Hook(state + "EdgeGUI", "DrawArrows", nameof(PositionArrows));
            Hook(state + "GraphGUI", "HandleContextMenu", nameof(GraphContext));
            Hook(state + "GraphGUI", "OnGraphGUI", nameof(StyleGraph), nameof(RestoreGraph));
            Hook("AnimationBlendTree.GraphGUI", "HandleNodeInput", nameof(HandleMotionDrop));
            try
            {
                defaultHarmony.Patch(AccessTools.Method(typeof(AnimationWindow), "OnGUI"),
                    prefix: new HarmonyMethod(typeof(HarmonyPatchManager), nameof(AnimationDrop)));
                defaultHarmony.Patch(AccessTools.Method(Type.GetType(
                    "UnityEditor.Graphs.AnimationStateMachine.StateNode, UnityEditor.Graphs"), "NodeUI"),
                    prefix: new HarmonyMethod(typeof(HarmonyPatchManager), nameof(StateDoubleClick)),
                    postfix: new HarmonyMethod(typeof(HarmonyPatchManager), nameof(StateExtras)));
            }
            catch (Exception error) { ReportPatchFailure(error.Message); }
            try
            {
                var hierarchy = typeof(AnimationWindow).Assembly.GetType("UnityEditorInternal.AnimationWindowHierarchyGUI", true);
                defaultHarmony.Patch(AccessTools.Method(hierarchy, "GenerateMenu"),
                    postfix: new HarmonyMethod(typeof(HarmonyPatchManager), nameof(AnimationPropertyMenu)));
                defaultHarmony.Patch(AccessTools.Method(hierarchy, "DoNodeGUI"),
                    prefix: new HarmonyMethod(typeof(HarmonyPatchManager), nameof(AnimationRowDrop)),
                    finalizer: new HarmonyMethod(typeof(HarmonyPatchManager), nameof(RestoreAnimationLabel)));
            }
            catch (Exception error) { ReportPatchFailure(error.Message); }
            Selection.selectionChanged += SwitchClip;
        }

        private static int layerView;
        private static AnimatorController categoryController;
        private static string openCategory;
        private static int categoryMode;

        private static Vector2 layerScroll;
        private static string layerQuery = "";
        private static readonly string[] LayerViews = { "Native", "Names", "Tags" };

        private static void LayerToolbar()
        {
            var settings = EditorSettings.Instance;
            if (settings.displayCategoryView)
                layerView = EditorGUILayout.Popup(layerView, LayerViews, EditorStyles.toolbarPopup, GUILayout.Width(65));
            if (settings.displayLayerCompactView)
                settings.layerCompactView.value = GUILayout.Toggle(settings.layerCompactView,
                    new GUIContent("≡", "Compact layers"), EditorStyles.toolbarButton, GUILayout.Width(23));
        }

        private static void LayerNumber(ref Rect __0, int __1)
        {
            if (GUI.enabled && __0.Contains(Event.current.mousePosition) &&
                (Event.current.type == EventType.ContextClick || Event.current.type == EventType.MouseUp && Event.current.button == 1))
            {
                ControllerEditor.LayerMenu(AnimatorGraphReflection.GraphAccessors.AnimatorController, __1);
                Event.current.Use();
            }
            if (!EditorSettings.Instance.displayLayerIndex || __0.width < 65) return;
            GUI.Label(new Rect(__0.x, __0.y + 3, 26, 18), __1.ToString(), EditorStyles.miniLabel);
            __0.xMin += 26;
        }

        private static bool LayerPanel(object ___m_Host)
        {
            var settings = EditorSettings.Instance;
            int mode = settings.displayCategoryView ? layerView : 0;
            bool compact = settings.displayLayerCompactView && settings.layerCompactView;
            if (mode == 0 && !compact) return true;
            if (!(___m_Host is EditorWindow host) ||
                !(AccessTools.Property(host.GetType(), "animatorController")?.GetValue(host) is AnimatorController controller))
                return true;
            var selection = AccessTools.Property(host.GetType(), "selectedLayerIndex");
            if (selection == null) return true;
            int selected = (int)selection.GetValue(host);
            layerQuery = EditorGUILayout.TextField(layerQuery, EditorStyles.toolbarSearchField);
            var layers = controller.layers;
            if (controller != categoryController || categoryMode != mode)
            {
                categoryController = controller;
                categoryMode = mode;
                openCategory = null;
            }
            if (mode != 0)
                openCategory = ControllerEditor.PickCategory(openCategory, ControllerEditor.CategoryPaths(layers, mode == 2));
            var entries = layers.Select((layer, index) => (layer, index))
                .Where(item => item.layer.name.IndexOf(layerQuery, StringComparison.OrdinalIgnoreCase) >= 0);
            if (mode != 0 && settings.sortCategoryViewLayers)
                entries = entries.OrderBy(item => item.layer.name, StringComparer.OrdinalIgnoreCase);
            layerScroll = EditorGUILayout.BeginScrollView(layerScroll);
            foreach (var group in entries.SelectMany(item => (mode == 0 ? new[] { "" } :
                ControllerEditor.LayerCategories(item.layer, mode == 2)).Select(category => (category, item)))
                .Where(row => ControllerEditor.InCategory(row.category, openCategory)).GroupBy(row => row.category))
            {
                if (mode != 0) GUILayout.Label(group.Key, EditorStyles.boldLabel);
                foreach (var row in group)
                {
                    int index = row.item.index;
                    string name = (settings.displayLayerIndex ? index + "  " : "") + row.item.layer.name;
                    if (GUILayout.Toggle(index == selected, name, EditorStyles.miniButton, GUILayout.Height(compact ? 19 : 32))
                        && index != selected)
                    {
                        selection.SetValue(host, index);
                        host.Repaint();
                    }
                    if (Event.current.type == EventType.ContextClick && GUILayoutUtility.GetLastRect().Contains(Event.current.mousePosition))
                    {
                        ControllerEditor.LayerMenu(controller, index);
                        Event.current.Use();
                    }
                }
            }
            EditorGUILayout.EndScrollView();
            return false;
        }

        private static GUIStyle parameterStyle;
        private static void ParameterLabel(UnityEditorInternal.ReorderableList ___m_ParameterList, ref Rect __0, int __1)
        {
            var s = EditorSettings.Instance;
            if (!s.displayParameterType || ___m_ParameterList?.list == null ||
                __1 < 0 || __1 >= ___m_ParameterList.list.Count) return;
            var row = ___m_ParameterList.list[__1];
            if (row == null || !(AccessTools.Field(row.GetType(), "m_Parameter")?.GetValue(row)
                is AnimatorControllerParameter parameter)) return;
            var label = new Rect(__0.x, __0.y, 15, __0.height);
            if (GUI.enabled && Event.current.type == EventType.MouseDown && label.Contains(Event.current.mousePosition))
            {
                ControllerEditor.ParameterMenu(AnimatorGraphReflection.GraphAccessors.AnimatorController, parameter.name);
                Event.current.Use();
            }
            __0.xMin += label.width;
            if (Event.current.type != EventType.Repaint) return;
            parameterStyle ??= new GUIStyle(EditorStyles.miniLabel) { alignment = TextAnchor.MiddleCenter };
            parameterStyle.fontStyle = s.parameterLabelFontStyle.GetEnumValue<FontStyle>();
            parameterStyle.normal.textColor = s.parameterLabelColor.value;
            string initial = parameter.type.ToString().Substring(0, 1);
            GUI.Label(label, s.capitalParameterIndicator ? initial : initial.ToLowerInvariant(), parameterStyle);
        }

        private static void FrameSelectedLayer(EditorWindow __instance)
        {
            if (!EditorSettings.Instance.autoFrameLayer || Application.isBatchMode || !__instance) return;
            EditorApplication.delayCall += () =>
            {
                if (!__instance || !AnimatorGraphReflection.GraphAccessors.ActiveStateMachine) return;
                AccessTools.Method(__instance.GetType(), "FrameAll")?.Invoke(__instance, null);
            };
        }

        private static bool StateDoubleClick(UnityEditor.Graphs.Node __instance)
        {
            var e = Event.current;
            if (e.type == EventType.ContextClick && e.shift &&
                new Rect(Vector2.zero, __instance.position.size).Contains(e.mousePosition) &&
                ControllerEditor.OpenStateMenu(AccessTools.Field(__instance.GetType(), "state").GetValue(__instance) as AnimatorState))
            {
                e.Use();
                return false;
            }
            if (e.type != EventType.MouseDown || e.button != 0 || e.clickCount != 2 ||
                !(EditorSettings.Instance.switchDoubleClick ^ e.control) ||
                !new Rect(Vector2.zero, __instance.position.size).Contains(e.mousePosition)) return true;
            var state = AccessTools.Field(__instance.GetType(), "state").GetValue(__instance) as AnimatorState;
            if (!state) return true;
            Selection.activeObject = state;
            if (state.motion) EditorGUIUtility.PingObject(state.motion);
            else QuickToggleWindow.Open(new[] { state });
            e.Use();
            return false;
        }

        private static IEnumerable<(AnimationClip clip, EditorCurveBinding binding, GameObject root)> RowCurves(object node)
        {
            if (node == null || !(AccessTools.Field(node.GetType(), "curves")?.GetValue(node) is Array curves)) yield break;
            foreach (var curve in curves)
            {
                if (curve == null) continue;
                var type = curve.GetType();
                if (AccessTools.Property(type, "clip")?.GetValue(curve) is AnimationClip clip &&
                    AccessTools.Property(type, "binding")?.GetValue(curve) is EditorCurveBinding binding)
                    yield return (clip, binding, AccessTools.Property(type, "rootGameObject")?.GetValue(curve) as GameObject);
            }
        }

        internal static void AnimationPropertyMenu(System.Collections.IEnumerable __0, bool __1, GenericMenu __result)
        {
            var settings = EditorSettings.Instance;
            if (!__1 || __result == null || !settings.aw_active || !settings.aw_enablePropertyEditing) return;
            var rows = __0.Cast<object>().SelectMany(RowCurves).Distinct().ToArray();
            foreach (var row in rows)
            {
                string label = rows.Length == 1 ? "Edit Property" : $"Edit Property/{row.binding.path}/{row.binding.propertyName}";
                Rect? anchor = Event.current == null ? (Rect?)null :
                    GUIUtility.GUIToScreenRect(new Rect(Event.current.mousePosition, Vector2.one));
                __result.AddItem(new GUIContent(label), false, () => ClipBindingEditor.Edit(row.clip, row.binding, row.root, anchor: anchor));
            }
        }

        internal static string MaterialLabel(EditorCurveBinding binding, GameObject root)
        {
            if (!root || binding.type == null || !typeof(Renderer).IsAssignableFrom(binding.type) ||
                !binding.propertyName.StartsWith("material.", StringComparison.Ordinal)) return null;
            var node = string.IsNullOrEmpty(binding.path) ? root.transform : root.transform.Find(binding.path);
            if (!node || !(node.GetComponent(binding.type) is Renderer renderer)) return null;
            var parts = binding.propertyName.Split('.');
            foreach (var material in renderer.sharedMaterials)
            {
                if (!material || !material.shader) continue;
                int index = material.shader.FindPropertyIndex(parts[1]);
                if (index < 0) continue;
                string description = material.shader.GetPropertyDescription(index);
                if (!string.IsNullOrWhiteSpace(description)) return description;
            }
            return null;
        }

        private static void RestoreAnimationLabel(object __1, string __state)
        {
            if (__state != null) AccessTools.Property(__1.GetType(), "displayName").SetValue(__1, __state);
        }

        private static void AnimationRowDrop(Rect __0, object __1, out string __state)
        {
            __state = null;
            var e = Event.current;
            if (e.type == EventType.Repaint && EditorSettings.Instance.aw_active)
            {
                var row = RowCurves(__1).FirstOrDefault();
                var description = MaterialLabel(row.binding, row.root);
                if (description == null) return;
                var property = AccessTools.Property(__1.GetType(), "displayName");
                if (property?.CanWrite == true && property.GetValue(__1) is string original && !original.Contains(description))
                {
                    __state = original;
                    property.SetValue(__1, description + "  " + original);
                }
                return;
            }
            if (!e.shift || (e.type != EventType.DragUpdated && e.type != EventType.DragPerform) ||
                !__0.Contains(e.mousePosition)) return;
            var settings = EditorSettings.Instance;
            if (!settings.aw_active || !settings.aw_enablePropertyEditing || !settings.aw_enableGameObjectDND ||
                DragAndDrop.objectReferences.Length != 1 || !(DragAndDrop.objectReferences[0] is GameObject target)) return;
            var rows = RowCurves(__1).Take(2).ToArray();
            if (rows.Length != 1 || !rows[0].root || !target.transform.IsChildOf(rows[0].root.transform)) return;
            DragAndDrop.visualMode = DragAndDropVisualMode.Link;
            if (e.type == EventType.DragPerform)
            {
                DragAndDrop.AcceptDrag();
                var row = rows[0];
                var anchor = GUIUtility.GUIToScreenRect(__0);
                EditorApplication.delayCall += () => ClipBindingEditor.Edit(row.clip, row.binding, row.root, target, anchor);
            }
            e.Use();
        }

        private static void AnimationDrop(AnimationWindow __instance)
        {
            var e = Event.current;
            if (e.shift || (e.type != EventType.DragUpdated && e.type != EventType.DragPerform)) return;
            var s = EditorSettings.Instance;
            if (!s.aw_active || !s.aw_enableGameObjectDND || !__instance.animationClip) return;
            var clip = __instance.animationClip;
            if (AssetDatabase.IsSubAsset(clip) || !AssetDatabase.IsOpenForEdit(clip)) return;
            var state = AccessTools.Property(typeof(AnimationWindow), "state").GetValue(__instance);
            if (state == null || !(AccessTools.Property(state.GetType(), "activeRootGameObject").GetValue(state) is GameObject root)) return;
            var targets = DragAndDrop.objectReferences.OfType<GameObject>()
                .Where(go => go.transform.IsChildOf(root.transform)).ToArray();
            if (targets.Length == 0 || targets.Length != DragAndDrop.objectReferences.Length) return;
            DragAndDrop.visualMode = DragAndDropVisualMode.Copy;
            if (e.type == EventType.DragPerform)
            {
                Undo.RegisterCompleteObjectUndo(clip, "Animate active objects");
                foreach (var go in targets)
                {
                    var binding = EditorCurveBinding.FloatCurve(AnimationUtility.CalculateTransformPath(
                        go.transform, root.transform), typeof(GameObject), "m_IsActive");
                    var curve = AnimationUtility.GetEditorCurve(clip, binding) ?? new AnimationCurve();
                    var key = new Keyframe(__instance.time, go.activeSelf ? 1 : 0);
                    int index = Array.FindIndex(curve.keys, k => Mathf.Approximately(k.time, key.time));
                    index = index < 0 ? curve.AddKey(key) : curve.MoveKey(index, key);
                    if (index >= 0) AnimationUtility.SetKeyRightTangentMode(curve, index, AnimationUtility.TangentMode.Constant);
                    AnimationUtility.SetEditorCurve(clip, binding, curve);
                }
                DragAndDrop.AcceptDrag();
                __instance.Repaint();
            }
            e.Use();
        }

        private static void StateExtras(UnityEditor.Graphs.Node __instance)
        {
            var s = EditorSettings.Instance;
            if (!s.cosmeticNodesActive) return;
            var state = AccessTools.Field(__instance.GetType(), "state").GetValue(__instance) as AnimatorState;
            if (!state) return;
            var tag = ControllerEditor.StyleTag(state.tag);
            if (tag.StartsWith("ce_Note") || tag == "ce_Square" || tag == "ce_Dot" || tag == "ce_Tiny") return;
            var options = s.GetStateCosmetics();
            bool Enabled(StateCosmeticOptions bit) => (options & bit) != 0;
            var size = __instance.position.size;
            if (Enabled(StateCosmeticOptions.motionName) && state.motion)
                GUI.Label(new Rect(6, size.y - 16, size.x - 12, 15), state.motion.name, EditorStyles.centeredGreyMiniLabel);
            if (Enabled(StateCosmeticOptions.motionIcon) && state.motion)
                GUI.Label(new Rect(3, 3, 16, 16), AssetPreview.GetMiniThumbnail(state.motion));
            if (Enabled(StateCosmeticOptions.coordinates))
                GUI.Label(new Rect(22, 0, size.x - 50, 14), __instance.position.position.ToString("F0"), EditorStyles.miniLabel);
            if (Enabled(StateCosmeticOptions.indicators))
            {
                string flags = state.writeDefaultValues ? "WD" : Enabled(StateCosmeticOptions.inactiveIndicators) ? "–" : "";
                if (state.behaviours.Length > 0) flags += " B";
                GUI.Label(new Rect(size.x - 34, 0, 34, 14), flags, EditorStyles.miniLabel);
            }
            if (!state.motion && Enabled(StateCosmeticOptions.quickNewClip) &&
                GUI.Button(new Rect(size.x - 24, size.y - 18, 21, 16), "+", EditorStyles.miniButton))
            {
                var clip = new AnimationClip { name = state.name };
                AssetDatabase.CreateAsset(clip, EditorUtils.PrepareAssetPath(s.saveFolder, state.name + ".anim", true));
                Undo.RegisterCreatedObjectUndo(clip, "Create state clip");
                Undo.RecordObject(state, "Assign state clip");
                state.motion = clip;
            }
        }

        private static void SwitchClip()
        {
            var clip = (Selection.activeObject as AnimatorState)?.motion as AnimationClip;
            if (!clip) return;
            FocusClip(clip);
        }

        private static void FocusClip(AnimationClip clip)
        {
            var settings = EditorSettings.Instance;
            if (!settings.aw_active || !settings.aw_autoSwitchClip) return;
            foreach (var window in Resources.FindObjectsOfTypeAll<AnimationWindow>())
            {
                var tracker = AccessTools.Field(typeof(AnimationWindow), "m_LockTracker")?.GetValue(window);
                if (tracker == null || AccessTools.Property(tracker.GetType(), "isLocked")?.GetValue(tracker) is not false) continue;
                if (!window.recording && !window.playing && window.animationClip != clip)
                    window.animationClip = clip;
            }
        }

        private static bool GridColor(MethodBase __originalMethod, ref Color __result)
        {
            var s = EditorSettings.Instance;
            if (!s.cosmeticGraphActive) return true;
            bool major = __originalMethod.Name == "get_gridMajorColor";
            __result = EditorGUIUtility.isProSkin
                ? (major ? s.gridMajorDarkColor : s.gridMinorDarkColor).value
                : (major ? s.gridMajorLightColor : s.gridMinorLightColor).value;
            return false;
        }

        private static void GridBackground(Rect __0)
        {
            var s = EditorSettings.Instance;
            if (!s.cosmeticGraphActive || Event.current.type != EventType.Repaint) return;
            if (s.graphBackgroundIsTexture && s.graphBackgroundTexture.value is Texture2D texture)
                GUI.DrawTexture(__0, texture);
            else EditorGUI.DrawRect(__0, s.gridBackgroundColor.value);
        }

        private static bool GraphContext(object __instance)
        {
            var e = Event.current;
            if (e.type != EventType.ContextClick && !(e.type == EventType.MouseDown && e.button == 0 && e.clickCount == 2))
                return true;
            var machine = AnimatorGraphReflection.GraphAccessors.ActiveStateMachine;
            var root = AnimatorGraphReflection.GraphAccessors.RootStateMachine;
            if (!machine || !root) return true;
            var edgeGUI = AccessTools.Property(__instance.GetType(), "edgeGUI")?.GetValue(__instance);
            if (edgeGUI == null) return true;
            var edge = AccessTools.Method(edgeGUI.GetType(), "FindClosestEdge")?.Invoke(edgeGUI, null) as UnityEditor.Graphs.Edge;
            if (e.type == EventType.MouseDown)
            {
                if (edge != null || !(e.control ^ EditorSettings.Instance.switchDoubleClick)) return true;
                if (AccessTools.Field(__instance.GetType(), "m_Graph")?.GetValue(__instance) is UnityEditor.Graphs.Graph graph &&
                    graph.nodes.Any(n => n.position.Contains(e.mousePosition))) return true;
                var origin = e.mousePosition - new Vector2(100, 20);
                var state = machine.AddState("New State", new Vector3(Mathf.Round(origin.x / 10) * 10, Mathf.Round(origin.y / 10) * 10));
                ApplyStateDefaults(state, true);
                Selection.activeObject = state;
                e.Use();
                return false;
            }
            if (edge == null) return true;
            var info = new AnimatorGraphReflection.GraphEdgeRef(edge).EdgeInfo;
            if (info == null || !(AccessTools.Field(info.GetType(), "transitions")?.GetValue(info) is System.Collections.IList rows))
                return true;
            var clicked = rows.Cast<object>().Where(c => c != null)
                .Select(c => AccessTools.Field(c.GetType(), "transition")?.GetValue(c)).OfType<AnimatorStateTransition>().ToArray();
            if (clicked.Length == 0) return true;
            var selected = Selection.objects.OfType<AnimatorStateTransition>().ToArray();
            var edges = clicked.Intersect(selected).Any() ? selected : clicked;
            ControllerEditor.TransitionMenu(root, machine, edges);
            e.Use();
            return false;
        }

        // The standard Animator node is 200 by 40. The visible edge stops at its border.
        internal static Vector3 ArrowOffset(Vector3 direction, float ratio)
        {
            float span = Mathf.Max(Mathf.Abs(direction.x) / 100f, Mathf.Abs(direction.y) / 20f);
            if (span <= 2) return Vector3.zero;
            return direction * ((.5f - 1f / span) * Mathf.Clamp(ratio, -1f, 1f));
        }

        private static void PositionArrows(ref Vector3[] __2, object __3, bool __4)
        {
            var settings = EditorSettings.Instance;
            if (__4 || !settings.cosmeticTransitionsActive || __2 == null || __2.Length != 2) return;
            float ratio = settings.arrowLerpRatio.Value;
            if (__3 != null && Selection.activeObject &&
                AccessTools.Field(__3.GetType(), "transitions")?.GetValue(__3) is System.Collections.IList rows &&
                rows.Count > 0 && rows[0] != null)
            {
                foreach (var context in rows)
                {
                    if (context == null) continue;
                    var source = AccessTools.Field(context.GetType(), "sourceState")?.GetValue(context) as AnimatorState;
                    var edge = AccessTools.Field(context.GetType(), "transition")?.GetValue(context) as AnimatorTransitionBase;
                    if ((source && Selection.Contains(source) && settings.animateOutboundEdges) ||
                        (edge && edge.destinationState && Selection.Contains(edge.destinationState) && settings.animateInboundEdges))
                    {
                        ratio = Mathf.Repeat((float)EditorApplication.timeSinceStartup, 2f) - 1;
                        AnimatorGraphReflection.GraphAccessors.Tool?.Repaint();
                        break;
                    }
                }
            }
            // Unity centers its arrow on these two points. Leave the actual edge untouched.
            var offset = ArrowOffset(__2[1] - __2[0], ratio);
            __2 = new[] { __2[0] + offset, __2[1] + offset };
        }

        private static void NormalEdgeColor(ref Color __2)
        {
            var settings = EditorSettings.Instance;
            if (settings.cosmeticTransitionsActive && __2 == Color.white)
                __2 = settings.normalTransitionColor.value;
        }

        private static bool EdgeColor(MethodBase __originalMethod, ref Color __result)
        {
            var s = EditorSettings.Instance;
            if (!s.cosmeticTransitionsActive) return true;
            __result = __originalMethod.Name switch
            {
                "get_selectedEdgeColor" => s.selectedTransitionColor.value,
                "get_selectorTransitionColor" => s.baseTransitionColor.value,
                _ => s.entryTransitionColor.value
            };
            return false;
        }

        private static readonly FieldInfo NodeColor = AccessTools.Field(typeof(UnityEditor.Graphs.Node), "color");

        // Unity resolves the window style before invoking NodeGUI.
        private static void StyleGraph(UnityEditor.Graphs.Graph ___m_Graph,
            out List<(UnityEditor.Graphs.Node node, object color, string style)> __state)
        {
            __state = null;
            if (!EditorSettings.Instance.cosmeticNodesActive || !___m_Graph || NodeColor == null) return;
            __state = new List<(UnityEditor.Graphs.Node, object, string)>();
            foreach (var node in ___m_Graph.nodes)
            {
                if (!node) continue;
                __state.Add((node, NodeColor.GetValue(node), node.style));
                StyleNode(node);
            }
        }

        private static void RestoreGraph(List<(UnityEditor.Graphs.Node node, object color, string style)> __state)
        {
            if (__state == null) return;
            foreach (var saved in __state)
                if (saved.node)
                {
                    saved.node.style = saved.style;
                    NodeColor.SetValue(saved.node, saved.color);
                }
        }

        // Unity initializes this cache from the current GUI skin. Access it only during OnGraphGUI.
        private static readonly FieldInfo GraphStyles = AccessTools.Field(
            Type.GetType("UnityEditor.Graphs.Styles, UnityEditor.Graphs"), "m_NodeStyleCache");

        private static void RegisterTaggedStyle(string tag, int color)
        {
            if (!(GraphStyles?.GetValue(null) is Dictionary<string, GUIStyle> cache)) return;
            foreach (string suffix in new[] { "", " on" })
            {
                string key = $"flow {tag} {color}{suffix}";
                if (cache.ContainsKey(key)) continue;
                var original = GUI.skin.FindStyle($"flow node {color}{suffix}");
                if (original != null) cache[key] = TaggedStyle(tag, original);
            }
        }

        private static Texture2D stickyPaper;

        internal static GUIStyle TaggedStyle(string tag, GUIStyle original)
        {
            var style = new GUIStyle(original);
            switch (tag)
            {
                case "ce_Note Sticky":
                case "ce_Note":
                case "ce_Note Big":
                    bool sticky = tag == "ce_Note Sticky";
                    style.fixedHeight = style.fixedWidth = tag == "ce_Note Big" ? 200 : 100;
                    style.alignment = TextAnchor.UpperLeft;
                    style.clipping = TextClipping.Overflow;
                    style.fontStyle = FontStyle.Bold;
                    style.overflow = new RectOffset();
                    style.contentOffset = Vector2.zero;
                    style.padding = new RectOffset(2, 2, sticky ? 20 : 2, 2);
                    style.wordWrap = true;
                    if (sticky && !stickyPaper)
                    {
                        stickyPaper = new Texture2D(1, 64, TextureFormat.RGBA32, false)
                            { hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Bilinear };
                        for (int y = 0; y < 64; y++)
                            stickyPaper.SetPixel(0, y, y <= 40 ? new Color(.973f, .757f, .267f) : new Color(.961f, .655f, .176f));
                        stickyPaper.Apply();
                        AssemblyReloadEvents.beforeAssemblyReload += () => UnityEngine.Object.DestroyImmediate(stickyPaper);
                    }
                    var texture = sticky ? stickyPaper : Texture2D.blackTexture;
                    style.normal.background = texture;
                    style.normal.scaledBackgrounds = new[] { texture };
                    if (sticky) style.normal.textColor = Color.black;
                    break;
                case "ce_Mini": style.fixedWidth = 100; style.fixedHeight = 40; break;
                case "ce_Square": style.fixedWidth = style.fixedHeight = 40; break;
                case "ce_Square Big":
                    style.fixedWidth = style.fixedHeight = 80;
                    style.alignment = TextAnchor.MiddleCenter;
                    break;
                case "ce_Big": style.fixedWidth = 400; style.fixedHeight = 80; style.fontSize = 20; break;
                case "ce_Tiny":
                case "ce_Dot":
                    style.fixedWidth = style.fixedHeight = tag == "ce_Tiny" ? 20 : 10;
                    style.clipping = TextClipping.Clip;
                    break;
            }
            return style;
        }

        private static void StyleNode(UnityEditor.Graphs.Node __0)
        {
            var s = EditorSettings.Instance;
            if (!s.cosmeticNodesActive || NodeColor == null || !__0) return;
            int color;
            switch (__0.GetType().Name)
            {
                case "EntryNode": color = s.entryStateNodeColor; break;
                case "ExitNode": color = s.exitStateNodeColor; break;
                case "AnyStateNode": color = s.anyStateNodeColor; break;
                case "StateMachineNode": color = s.machineStateNodeColor; break;
                case "StateNode":
                    var machine = AnimatorGraphReflection.GraphAccessors.ActiveStateMachine;
                    var state = AccessTools.Field(__0.GetType(), "state").GetValue(__0) as AnimatorState;
                    color = machine && state == machine.defaultState ? s.defaultStateNodeColor : s.normalStateNodeColor;
                    string tag = state ? ControllerEditor.StyleTag(state.tag) : "";
                    if (tag.Length > 0)
                    {
                        RegisterTaggedStyle(tag, color);
                        __0.style = tag;
                    }
                    break;
                default: return;
            }
            NodeColor.SetValue(__0, Enum.ToObject(NodeColor.FieldType, color));
        }



        internal static BlendTree WrapTree(BlendTree tree)
        {
            string path = AssetDatabase.GetAssetPath(tree);
            if (string.IsNullOrEmpty(path) || !AssetDatabase.IsOpenForEdit(tree))
                throw new InvalidOperationException("Save the tree in an editable asset first.");
            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            var inner = EditorUtils.CloneSerialized(tree);
            inner.name = tree.name + " (children)";
            try
            {
                // The child retains the authored axes, thresholds, direct weights and 2D positions.
                if (AssetDatabase.LoadAssetAtPath<AnimatorController>(path))
                {
                    AssetDatabase.AddObjectToAsset(inner, tree);
                    inner.hideFlags = HideFlags.HideInHierarchy;
                }
                else
                {
                    inner.hideFlags = HideFlags.None;
                    AssetDatabase.CreateAsset(inner, AssetDatabase.GenerateUniqueAssetPath(path + ".asset"));
                }
                Undo.RegisterCreatedObjectUndo(inner, "Add Root Tree");
                Undo.RegisterCompleteObjectUndo(tree, "Add Root Tree");
                tree.children = new[] { new ChildMotion { motion = inner, timeScale = 1, directBlendParameter = tree.blendParameter } };
                EditorUtility.SetDirty(tree);
                EditorUtility.SetDirty(inner);
                Undo.CollapseUndoOperations(group);
                return inner;
            }
            catch
            {
                Undo.RevertAllDownToGroup(group);
                if (inner && !AssetDatabase.Contains(inner)) UnityEngine.Object.DestroyImmediate(inner);
                throw;
            }
        }

        internal static bool DropMotions(BlendTree tree, int slot, Motion[] motions, bool perform)
        {
            if (!tree || slot < -1 || slot >= tree.children.Length || motions.Length == 0 ||
                motions.Any(m => !m || ContainsTree(m, tree, new HashSet<BlendTree>()))) return false;
            if (!perform) return true;
            Undo.RegisterCompleteObjectUndo(tree, "Edit blend tree motions");
            if (slot < 0)
                foreach (var motion in motions) tree.AddChild(motion);
            else
            {
                var children = tree.children;
                children[slot].motion = motions[0];
                tree.children = children;
            }
            EditorUtility.SetDirty(tree);
            return true;
        }

        private static void HandleMotionDrop(object __instance, UnityEditor.Graphs.Node __0)
        {
            var e = Event.current;
            if (e.type != EventType.DragUpdated && e.type != EventType.DragPerform && e.type != EventType.MouseDown) return;
            if (!new Rect(Vector2.zero, __0.position.size).Contains(e.mousePosition)) return;
            var nodeType = __0.GetType();
            var motionField = AccessTools.Field(nodeType, "motion");
            var motionAsset = motionField.GetValue(__0);
            var tree = motionAsset as BlendTree;
            if (e.type == EventType.MouseDown)
            {
                if (e.button == 0 && motionAsset is AnimationClip clip) FocusClip(clip);
                if (e.button != 1 || !tree) return;
                var menu = new GenericMenu();
                void Native(string name, string callback, object arg)
                {
                    var method = AccessTools.Method(__instance.GetType(), callback);
                    if (method != null) menu.AddItem(new GUIContent(name), false, () => method.Invoke(__instance, new[] { arg }));
                }
                Native("Add Motion", "CreateMotionCallback", tree);
                Native("Add Blend Tree", "CreateBlendTreeCallback", tree);
                if (AccessTools.Property(nodeType, "parent").GetValue(__0) != null)
                    Native("Delete", "DeleteNodeCallback", __0);
                if (AssetDatabase.Contains(tree) && AssetDatabase.IsOpenForEdit(tree))
                    menu.AddItem(new GUIContent("Add Root Tree"), false, () => WrapTree(tree));
                else menu.AddDisabledItem(new GUIContent("Add Root Tree"));
                menu.ShowAsContext();
                e.Use();
                return;
            }
            int slot = -1;
            if (!tree)
            {
                var parent = AccessTools.Property(nodeType, "parent").GetValue(__0);
                if (parent == null) return;
                var nodes = (System.Collections.IList)AccessTools.Field(nodeType, "children").GetValue(parent);
                slot = nodes.IndexOf(__0);
                tree = motionField.GetValue(parent) as BlendTree;
                if (slot < 0 || !tree || slot >= tree.children.Length || tree.children[slot].motion != motionAsset as Motion) return;
            }
            var motions = DragAndDrop.objectReferences.OfType<Motion>().ToArray();
            if (!DropMotions(tree, slot, motions, e.type == EventType.DragPerform)) return;
            DragAndDrop.visualMode = DragAndDropVisualMode.Copy;
            if (e.type == EventType.DragPerform) DragAndDrop.AcceptDrag();
            e.Use();
        }

        internal static bool ContainsTree(Motion motion, BlendTree target, HashSet<BlendTree> visited)
        {
            return motion is BlendTree tree && (tree == target || visited.Add(tree) &&
                tree.children.Any(child => ContainsTree(child.motion, target, visited)));
        }
    }
}
