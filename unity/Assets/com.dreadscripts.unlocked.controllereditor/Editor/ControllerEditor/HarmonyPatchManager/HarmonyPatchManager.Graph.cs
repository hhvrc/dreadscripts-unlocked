using System;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using Graph = UnityEditor.Graphs.Graph;
using IEdgeGUI = UnityEditor.Graphs.IEdgeGUI;
using HarmonyLib;
using UnityEditor;
using UnityEditor.Animations;
using ReorderableList = UnityEditorInternal.ReorderableList;
using UnityEngine;

namespace DreadScripts.ControllerEditor
{
    internal static partial class HarmonyPatchManager
    {
        private static void InstallGraphTools()
        {
            const string state = "AnimationStateMachine.";
            void Hook(string type, string method, string prefix, string finalizer = null, string transpiler = null)
            {
                try
                {
                    var target = Type.GetType("UnityEditor.Graphs." + type + ", UnityEditor.Graphs", true);
                    var original = AccessTools.DeclaredMethod(target, method);
                    defaultHarmony.Patch(original, prefix: new HarmonyMethod(typeof(HarmonyPatchManager), prefix),
                        transpiler: transpiler == null ? null : new HarmonyMethod(typeof(HarmonyPatchManager), transpiler),
                        finalizer: finalizer == null ? null : new HarmonyMethod(typeof(HarmonyPatchManager), finalizer));
                }
                catch (Exception ex) { ReportPatchFailure($"Controller Editor could not patch {type}.{method}: {ex}"); }
            }
            try
            {
                var view = Type.GetType("UnityEditor.Graphs.LayerControllerView, UnityEditor.Graphs", true);
                defaultHarmony.Patch(AccessTools.DeclaredMethod(view, "OnSelectLayer"),
                    prefix: new HarmonyMethod(typeof(HarmonyPatchManager), nameof(BeforeLayerSelection)),
                    postfix: new HarmonyMethod(typeof(HarmonyPatchManager), nameof(AfterLayerSelection)));
                defaultHarmony.Patch(AccessTools.DeclaredMethod(view, "OnMouseUpLayer"),
                    postfix: new HarmonyMethod(typeof(HarmonyPatchManager), nameof(SelectHostMachine)));
                defaultHarmony.Patch(AccessTools.DeclaredMethod(view, "OnToolbarGUI"),
                    postfix: new HarmonyMethod(typeof(HarmonyPatchManager), nameof(LayerToolbar)));
                defaultHarmony.Patch(AccessTools.DeclaredMethod(view, "RenameEnd"),
                    postfix: new HarmonyMethod(typeof(HarmonyPatchManager), nameof(AfterLayerRename)));
            }
            catch (Exception error) { ReportPatchFailure(error.Message); }
            try
            {
                var view = Type.GetType("UnityEditor.Graphs.LayerControllerView, UnityEditor.Graphs", true);
                if (AccessTools.Field(view, "m_LayerScroll")?.FieldType == typeof(Vector2))
                    defaultHarmony.Patch(AccessTools.DeclaredMethod(view, "ResetUI"),
                        prefix: new HarmonyMethod(typeof(HarmonyPatchManager), nameof(SaveLayerScroll)),
                        postfix: new HarmonyMethod(typeof(HarmonyPatchManager), nameof(RestoreLayerScroll)));
            }
            catch (Exception error) { ReportPatchFailure(error.Message); }
            Hook("LayerControllerView", "OnGUI", nameof(LayerPanel));
            Hook("LayerControllerView", "OnDrawLayer", nameof(LayerNumber));
            Hook("ParameterControllerView", "OnDrawParameter", nameof(ParameterContext));
            try
            {
                var parameters = Type.GetType("UnityEditor.Graphs.ParameterControllerView, UnityEditor.Graphs", true);
                foreach (var type in new[] { "IntElement", "FloatElement" })
                    defaultHarmony.Patch(AccessTools.DeclaredMethod(AccessTools.Inner(parameters, type), "OnSpecializedGUI"),
                        postfix: new HarmonyMethod(typeof(HarmonyPatchManager), nameof(ParameterIndicator)));
                defaultHarmony.Patch(AccessTools.DeclaredMethod(parameters, "AddParameterMenu"),
                    postfix: new HarmonyMethod(typeof(HarmonyPatchManager), nameof(ScrollToParameter)));
                defaultHarmony.Patch(AccessTools.DeclaredMethod(parameters, "RenameEnd"),
                    prefix: new HarmonyMethod(typeof(HarmonyPatchManager), nameof(BeforeParameterRename)),
                    postfix: new HarmonyMethod(typeof(HarmonyPatchManager), nameof(AfterParameterRename)));
            }
            catch (Exception error) { ReportPatchFailure(error.Message); }
            Hook("GraphGUI", "get_gridMinorColor", nameof(GridColor));
            Hook("GraphGUI", "get_gridMajorColor", nameof(GridColor));
            Hook("GraphGUI", "DrawGrid", nameof(GridBackground));
            foreach (var name in new[] { "selectedEdgeColor", "selectorTransitionColor", "defaultTransitionColor" })
                Hook(state + "EdgeGUI", "get_" + name, nameof(EdgeColor));
            Hook(state + "EdgeGUI", "DrawEdge", nameof(NormalEdgeColor));
            Hook(state + "EdgeGUI", "DrawArrows", nameof(PositionArrows));
            try
            {
                var graph = Type.GetType("UnityEditor.Graphs.AnimationStateMachine.GraphGUI, UnityEditor.Graphs", true);
                defaultHarmony.Patch(AccessTools.DeclaredMethod(graph, "HandleContextMenu"),
                    prefix: new HarmonyMethod(typeof(HarmonyPatchManager), nameof(GraphContext)),
                    transpiler: new HarmonyMethod(typeof(HarmonyPatchManager), nameof(ExtendGraphMenu)));
            }
            catch (Exception error) { ReportPatchFailure(error.Message); }
            foreach (var nodeName in new[] { "StateNode", "StateMachineNode", "AnyStateNode", "EntryNode" })
            {
                try
                {
                    var node = Type.GetType("UnityEditor.Graphs.AnimationStateMachine." + nodeName + ", UnityEditor.Graphs", true);
                    defaultHarmony.Patch(AccessTools.DeclaredMethod(node, "NodeUI"),
                        prefix: new HarmonyMethod(typeof(HarmonyPatchManager), nameof(NodeGesture)),
                        transpiler: new HarmonyMethod(typeof(HarmonyPatchManager), nameof(ExtendGraphMenu)));
                }
                catch (Exception error) { ReportPatchFailure(error.Message); }
            }
            Hook(state + "Graph", "BuildGraphFromStateMachine", nameof(CancelSwitchedDrag));
            Hook(state + "ExitNode", "NodeUI", nameof(ExitContext));
            Hook(state + "GraphGUI", "OnGraphGUI", nameof(StyleGraph), nameof(RestoreGraph));
            Hook("AnimationBlendTree.GraphGUI", "HandleNodeInput", nameof(HandleMotionDrop), transpiler: nameof(ExtendGraphMenu));
            try
            {
                defaultHarmony.Patch(AccessTools.Method(Type.GetType(
                    "UnityEditor.Graphs.AnimationStateMachine.StateNode, UnityEditor.Graphs"), "NodeUI"),
                    prefix: new HarmonyMethod(typeof(HarmonyPatchManager), nameof(StateControls)) { priority = Priority.First },
                    postfix: new HarmonyMethod(typeof(HarmonyPatchManager), nameof(StateExtras)));
                var edge = Type.GetType("UnityEditor.Graphs.AnimationStateMachine.EdgeGUI, UnityEditor.Graphs", true);
                defaultHarmony.Patch(AccessTools.DeclaredMethod(edge, "EndSlotDragging"),
                    postfix: new HarmonyMethod(typeof(HarmonyPatchManager), nameof(ResumeNodeDrag)));
                defaultHarmony.Patch(AccessTools.DeclaredMethod(edge, "EndDragging"),
                    postfix: new HarmonyMethod(typeof(HarmonyPatchManager), nameof(ClearNodeDrag)));
            }
            catch (Exception error) { ReportPatchFailure(error.Message); }
            try
            {
                var hierarchy = typeof(AnimationWindow).Assembly.GetType("UnityEditorInternal.AnimationWindowHierarchyGUI", true);
                defaultHarmony.Patch(AccessTools.Method(hierarchy, "DoAddCurveButton"),
                    postfix: new HarmonyMethod(typeof(HarmonyPatchManager), nameof(AnimationDrop)));
                defaultHarmony.Patch(AccessTools.Method(hierarchy, "GenerateMenu"),
                    postfix: new HarmonyMethod(typeof(HarmonyPatchManager), nameof(AnimationPropertyMenu)));
                defaultHarmony.Patch(AccessTools.Method(hierarchy, "DoNodeGUI"),
                    prefix: new HarmonyMethod(typeof(HarmonyPatchManager), nameof(AnimationRowDrop)),
                    finalizer: new HarmonyMethod(typeof(HarmonyPatchManager), nameof(RestoreAnimationLabel)));
            }
            catch (Exception error) { ReportPatchFailure(error.Message); }
            try
            {
                var tool = Type.GetType("UnityEditor.Graphs.AnimatorControllerTool, UnityEditor.Graphs", true);
                defaultHarmony.Patch(AccessTools.DeclaredMethod(tool, "DoGraphBottomBar"),
                    postfix: new HarmonyMethod(typeof(HarmonyPatchManager), nameof(ControllerFooter)));
                defaultHarmony.Patch(AccessTools.Method(typeof(Unsupported), "PasteToStateMachineFromPasteboard"),
                    prefix: new HarmonyMethod(typeof(HarmonyPatchManager), nameof(BeforeStatePaste)),
                    postfix: new HarmonyMethod(typeof(HarmonyPatchManager), nameof(AfterStatePaste)));
            }
            catch (Exception error) { ReportPatchFailure(error.Message); }
            try { ControllerEditor.InstallAnimationOverrides(defaultHarmony); }
            catch (Exception error) { ReportPatchFailure("Animation overrides: " + error); }
            Selection.selectionChanged += SwitchClip;
        }

        internal static void ResetLayerView() => SetLayerView(0);

        private static void SetLayerView(int mode)
        {
            layerView = mode;
            openCategory = null;
            tree = null;
            revealLayer = null;
            renamedLayer = -1;
            layerScroll = Vector2.zero;
            ControllerEditor.RequestAnimatorRepaint();
        }

        private static int layerView;
        private static AnimatorController categoryController;
        private static string openCategory;
        private static int categoryMode;

        private static Vector2 layerScroll;
        private static AnimatorStateMachine revealLayer;

        // Let Unity reset selection and the list, preserving only the scroll offset.
        private static void SaveLayerScroll(Vector2 ___m_LayerScroll, out Vector2 __state) =>
            __state = ___m_LayerScroll;
        private static void RestoreLayerScroll(ref Vector2 ___m_LayerScroll, Vector2 __state) =>
            ___m_LayerScroll = __state;
        private static ReorderableList categoryRows;
        private static RenameOverlayWrapper rename;
        private static object layerViewInstance;
        private static LayerPathNode tree;
        private static int renamedLayer = -1;
        private static (string name, AnimatorStateMachine machine, int revision)[] treeSources;
        private static (string delimiter, string bucket, bool sorted) treeOptions;

        private static bool LayerTreeChanged(AnimatorControllerLayer[] layers, int mode)
        {
            var settings = EditorSettings.Instance;
            var options = (settings.categoryDelimiter.Value, settings.categoryBaseName.Value, settings.sortCategoryViewLayers.value);
            bool changed = tree == null || treeOptions != options || treeSources == null || treeSources.Length != layers.Length;
            treeOptions = options;
            if (treeSources == null || treeSources.Length != layers.Length)
                treeSources = new (string, AnimatorStateMachine, int)[layers.Length];
            for (int i = 0; i < layers.Length; i++)
            {
                var machine = layers[i].stateMachine;
                var source = (layers[i].name, machine, mode == 2 && machine ? EditorUtility.GetDirtyCount(machine) : 0);
                changed |= treeSources[i] != source;
                treeSources[i] = source;
            }
            return changed;
        }
        private static readonly string[] LayerViews = { "Default View", "Category By Name", "Category By Tag" };
        private static readonly bool HasOriginalEditor =
            Type.GetType("DreadScripts.ControllerEditor.ControllerEditor, ControllerEditor") != null;
        private static bool originalLayerRows, originalLayerToolbar, originalLayerPanel;

        // Both assemblies used the same Harmony owner in 0.3.0. Check actual installed
        // methods, not the owner string or the mere presence of an old DLL.
        private static bool OriginalPrefix(MethodBase method, string name) =>
            Harmony.GetPatchInfo(method)?.Prefixes.Any(p => p.PatchMethod.Name == name &&
                p.PatchMethod.DeclaringType?.Assembly.GetName().Name == "ControllerEditor") == true;

        private static void LayerToolbar(MethodBase __originalMethod, object ___m_Host)
        {
            if (HasOriginalEditor && Event.current.type == EventType.Layout)
            {
                var view = __originalMethod.DeclaringType;
                originalLayerToolbar = OriginalPrefix(__originalMethod, "OnToolbarGUIPrefix");
                originalLayerRows = OriginalPrefix(AccessTools.DeclaredMethod(view, "OnDrawLayer"), "OnDrawLayerPrefix");
                originalLayerPanel = OriginalPrefix(AccessTools.DeclaredMethod(view, "OnGUI"), "OnLayerViewGUIPrefix");
            }
            if (originalLayerToolbar) return;

            // Unity anchors + to the right edge of its last layout rect. Leave that
            // hit target intact and allocate a separate dropdown after it.
            Rect native = GUILayoutUtility.GetLastRect();
            Rect templates = GUILayoutUtility.GetRect(20, 18, GUILayout.Width(20));
            templates.x -= 1;
            templates.y += 1;
            var host = ___m_Host as EditorWindow;
            var controller = host ? AccessTools.Property(host.GetType(), "animatorController")?.GetValue(host) as AnimatorController : null;
            using (new EditorGUI.DisabledScope(!controller))
                ControllerEditor.DrawLayerTemplatePicker(host, templates, controller);

            var settings = EditorSettings.Instance;
            bool categories = settings.displayCategoryView;
            bool compact = settings.displayLayerCompactView;
            float available = Mathf.Max(0, native.xMax - 34);
            var label = new GUIContent(LayerViews[layerView], "Layer view");
            float width = categories ? Mathf.Min(EditorStyles.toolbarDropDown.CalcSize(label).x + 4,
                Mathf.Max(0, available - (compact ? 40 : 20))) : 0;
            var rect = new Rect(0, native.y, width, 18);
            if (categories && GUI.Button(rect, label, EditorStyles.toolbarDropDown))
            {
                var menu = new GenericMenu();
                for (int i = 0; i < LayerViews.Length; i++)
                {
                    int choice = i;
                    menu.AddItem(new GUIContent(LayerViews[i]), choice == layerView, () => SetLayerView(choice));
                }
                menu.DropDown(rect);
            }
            rect.x = rect.xMax;
            rect.width = Mathf.Min(20, available / (categories && compact ? 2 : 1));
            if (compact)
            {
                if (GUI.Toggle(rect, settings.layerCompactView, new GUIContent(EditorUtils.contents.hamburgerMenu)
                    { tooltip = "Compact View" }, EditorStyles.toolbarButton) != settings.layerCompactView.value)
                    settings.layerCompactView.Toggle();
                rect.x += rect.width;
            }
            if (categories)
            {
                using (new EditorGUI.DisabledScope(layerView == 0))
                    if (GUI.Toggle(rect, settings.sortCategoryViewLayers, EditorUtils.contents.sort,
                        EditorStyles.toolbarButton) != settings.sortCategoryViewLayers.value)
                        settings.sortCategoryViewLayers.Toggle();
            }
        }

        private static bool LayerNumber(Rect __0, int __1, ReorderableList ___m_LayerList, object ___m_Host)
        {
            if (originalLayerRows) return true;
            var e = Event.current;
            if (GUI.enabled && __0.Contains(e.mousePosition) &&
                (e.type == EventType.ContextClick || e.type == EventType.MouseUp && e.button == 1))
            {
                ControllerEditor.LayerMenu(HostController(___m_Host), __1);
                e.Use();
            }
            var settings = EditorSettings.Instance;
            var layer = (AnimatorControllerLayer)___m_LayerList.list[__1];
            if (settings.displayLayerCompactView && settings.layerCompactView && rename != null)
            {
                if (rename.IsRenaming && rename.UserData == __1 && !rename.IsWaitingForDelay)
                {
                    __0.x -= 2;
                    rename.EditFieldRect = __0;
                    if (!rename.OnGUI())
                        AccessTools.Method(layerViewInstance.GetType(), "RenameEnd").Invoke(layerViewInstance, null);
                    return false;
                }
                var controller = (AnimatorController)AccessTools.Property(___m_Host.GetType(), "animatorController").GetValue(___m_Host);
                __0.xMin -= 20;
                ControllerEditor.DrawCompactLayer(__0, controller, __1, layer, ___m_Host);
                return false;
            }
            if (!layer.stateMachine && __0.width >= 60)
                ControllerEditor.DrawLayerWarning(__0, layer);
            if (settings.displayLayerIndex && __0.width >= 65 && __0.height >= 10)
                GUI.Label(new Rect(__0.x - 20, __0.y + 10, 22, __0.height - 10),
                    new GUIContent(__1.ToString(), "Layer index (zero-based)"), EditorUtils.styles.noteCenter);
            return true;
        }

        private static bool LayerPanel(object __instance, object ___m_Host, ReorderableList ___m_LayerList)
        {
            if (originalLayerPanel || ___m_LayerList == null) return true;
            var native = ___m_LayerList;
            var settings = EditorSettings.Instance;
            int mode = settings.displayCategoryView ? layerView : 0;
            bool compact = settings.displayLayerCompactView && settings.layerCompactView;
            if (layerViewInstance != __instance)
            {
                layerViewInstance = __instance;
                rename = new RenameOverlayWrapper(AccessTools.Property(__instance.GetType(), "renameOverlay").GetValue(__instance));
                revealLayer = null;
                categoryRows = null;
                tree = null;
            }
            // Keep Unity's reorder, synced-layer remapping, selection and Undo callbacks.
            SetRowHeight(native, compact ? 20 : 40);
            if (!(___m_Host is EditorWindow host) || !host ||
                !(AccessTools.Property(host.GetType(), "animatorController")?.GetValue(host) is AnimatorController controller) || !controller)
                return true;
            var layers = controller.layers;
            if (categoryController != controller || categoryMode != mode)
            {
                categoryMode = mode;
                categoryController = controller;
                revealLayer = null;
                openCategory = null;
                renamedLayer = -1;
                layerScroll = Vector2.zero;
                tree = null;
            }
            var e = Event.current;
            if (mode == 0)
            {
                LayerShortcut(native, native, layers);
                return true;
            }

            native.list = layers;
            if (tree == null || e.type == EventType.Layout)
            {
                if (LayerTreeChanged(layers, mode))
                    tree = ControllerEditor.BuildLayerTree(layers, (LayerViewViewType)mode);
                if (mode == 1 && renamedLayer >= 0 && renamedLayer < layers.Length && !rename.IsRenaming)
                {
                    openCategory = tree.FindClosest(layers[renamedLayer].name).CategoryPath;
                    renamedLayer = -1;
                }
            }
            if (rename.IsRenaming) renamedLayer = rename.UserData;
            var current = string.IsNullOrEmpty(openCategory) ? tree : tree.FindNode(openCategory) ?? tree;
            openCategory = current == tree ? null : current.CategoryPath;
            bool firstRow = true;
            tree.WalkPath(current.CategoryPath, parent =>
            {
                int count = parent.children.Count(child => child.layers.Count > 0);
                if (count < 2) return;
                Rect row = EditorGUILayout.GetControlRect(false, 24, GUIStyle.none, GUILayout.ExpandWidth(true));
                if (!firstRow) row.y -= 4;
                firstRow = false;
                float width = row.width / count;
                foreach (var child in parent.children)
                {
                    if (child.layers.Count == 0) continue;
                    bool active = ControllerEditor.InCategory(current.CategoryPath, child.CategoryPath);
                    using var tint = new DreadScripts.Common.GUIColorScope(
                        DreadScripts.Common.GUIColorScope.ColoringType.BG, active, EditorUtils.validColor, Color.gray);
                    if (EditorUtils.Button(new Rect(row.x, row.y, width, row.height),
                        new GUIContent(child.name, child.CategoryPath), EditorStyles.toolbarButton))
                    {
                        var next = child == current ? parent : child;
                        openCategory = next == tree ? null : next.CategoryPath;
                        layerScroll = Vector2.zero;
                        native.index = next.layers[0].layerIndex;
                        native.onSelectCallback(native);
                        host.Repaint();
                    }
                    row.x += width;
                }
            });

            // A sorted or filtered list must never pass its visible row index to Unity.
            if (categoryRows == null)
            {
                categoryRows = new ReorderableList(current.layers, typeof(LayerIndexEntry), false, false, false, false)
                {
                    headerHeight = 0, footerHeight = 0, showDefaultBackground = false,
                    drawElementBackgroundCallback = native.drawElementBackgroundCallback,
                    drawElementCallback = (rect, i, active, focused) =>
                    {
                        int index = ((LayerIndexEntry)categoryRows.list[i]).layerIndex;
                        if (index >= native.count) return;
                        rect.xMin += 20;
                        native.drawElementCallback(rect, index, active, focused);
                    },
                    onSelectCallback = list =>
                    {
                        if (list.index < 0 || list.index >= list.count) return;
                        native.index = ((LayerIndexEntry)list.list[list.index]).layerIndex;
                        native.onSelectCallback(native);
                    },
                    onMouseUpCallback = list =>
                    {
                        if (list.index < 0 || list.index >= list.count) return;
                        native.index = ((LayerIndexEntry)list.list[list.index]).layerIndex;
                        native.onMouseUpCallback(native);
                    }
                };
            }
            categoryRows.list = current.layers;
            SetRowHeight(categoryRows, native.elementHeight);
            int selected = current.layers.FindIndex(item => item.layerIndex == native.index);
            if (revealLayer && e.type == EventType.Layout)
            {
                if (selected >= 0 && layers[native.index].stateMachine == revealLayer)
                    layerScroll = new Vector2(0, selected * categoryRows.elementHeight);
                revealLayer = null;
            }
            if (categoryRows.index != selected) categoryRows.index = selected;
            if (e.type == EventType.MouseDown)
                AccessTools.Field(__instance.GetType(), "m_HadKeyFocusAtMouseDown").SetValue(__instance, categoryRows.HasKeyboardControl());
            LayerShortcut(categoryRows, native, layers);
            layerScroll = EditorGUILayout.BeginScrollView(layerScroll);
            categoryRows.DoLayoutList();
            EditorGUILayout.HelpBox("Category view may have missing interactions or unhandled issues.", MessageType.None);
            EditorGUILayout.EndScrollView();
            return false;
        }

        // Unity hands focus back to its own list, which the category view keeps off screen.
        private static void AfterLayerRename(object __instance)
        {
            if (layerViewInstance == __instance && categoryMode != 0 && !originalLayerPanel)
                categoryRows?.GrabKeyboardFocus();
        }

        private static void SetRowHeight(ReorderableList list, float height)
        {
            if (list.elementHeight == height) return;
            list.elementHeight = height;
            AccessTools.Method(typeof(ReorderableList), "InvalidateCache")?.Invoke(list, null);
        }

        private static void LayerShortcut(ReorderableList visible, ReorderableList native, AnimatorControllerLayer[] layers)
        {
            var e = Event.current;
            int index = native.index;
            if (!visible.HasKeyboardControl() || visible.index < 0 || index < 0 || index >= layers.Length ||
                rename.IsRenaming || EditorGUIUtility.editingTextField) return;
            if (e.type == EventType.ExecuteCommand || e.type == EventType.ValidateCommand)
            {
                string command = e.commandName;
                if (command != "Copy" && command != "Paste" && command != "Duplicate" &&
                    !(visible != native && (command == "Delete" || command == "SoftDelete"))) return;
                if (e.type == EventType.ExecuteCommand)
                    ControllerEditor.LayerCommand(categoryController, index, command == "SoftDelete" ? "Delete" : command);
                e.Use();
                return;
            }
            if (e.type != EventType.KeyDown) return;
            if (e.keyCode == KeyCode.F2)
            {
                rename.BeginRename(layers[index].name, index, .1f);
                e.Use();
            }
            else if (visible != native && (e.keyCode == KeyCode.Home || e.keyCode == KeyCode.End))
            {
                visible.index = e.keyCode == KeyCode.Home ? 0 : visible.count - 1;
                visible.onSelectCallback(visible);
                layerScroll = new Vector2(0, visible.index * visible.elementHeight);
                e.Use();
            }
            else if (visible != native && e.keyCode == KeyCode.Delete)
            {
                ControllerEditor.LayerCommand(categoryController, index, "Delete");
                e.Use();
            }
            else if (!e.alt && !e.control && !e.command && !char.IsControl(e.character))
            {
                for (int offset = 1; offset <= visible.count; offset++)
                {
                    int row = (visible.index + offset) % visible.count;
                    int target = visible == native ? row : ((LayerIndexEntry)visible.list[row]).layerIndex;
                    if (target >= layers.Length || string.IsNullOrEmpty(layers[target].name) ||
                        char.ToUpperInvariant(layers[target].name[0]) != char.ToUpperInvariant(e.character)) continue;
                    visible.index = row;
                    visible.onSelectCallback(visible);
                    var scroll = new Vector2(0, row * visible.elementHeight);
                    if (visible == native)
                        AccessTools.Field(layerViewInstance.GetType(), "m_LayerScroll").SetValue(layerViewInstance, scroll);
                    else layerScroll = scroll;
                    e.Use();
                    break;
                }
            }
        }

        private static void ScrollToParameter(ref Vector2 ___m_ScrollPosition) =>
            ___m_ScrollPosition.y = int.MaxValue;

        private static AnimatorController HostController(object host) =>
            AccessTools.Property(host.GetType(), "animatorController")?.GetValue(host) as AnimatorController;

        private static void BeforeParameterRename(object ___m_Host, out (AnimatorController controller, string[] names) __state)
        {
            var controller = HostController(___m_Host);
            __state = (controller, controller ? controller.parameters.Select(p => p.name).ToArray() : null);
        }

        private static void AfterParameterRename((AnimatorController controller, string[] names) __state)
        {
            var controller = __state.controller;
            if (!controller) return;
            var updated = controller.parameters;
            if (updated.Length != __state.names.Length) return;
            for (int i = 0; i < updated.Length; i++)
            {
                string before = __state.names[i], after = updated[i].name;
                if (before != after && !updated.Any(p => p.name == before))
                    RenameDriverReferences(controller, before, after);
            }
        }

        internal static void RenameDriverReferences(AnimatorController controller, string before, string after)
        {
            if (string.IsNullOrEmpty(before) || string.IsNullOrEmpty(after)) return;
            foreach (var behaviour in AvatarTools.Behaviours(controller))
            {
                if (behaviour.GetType() != AnimatorTypeCache.ParameterDriverType) continue;
                using var driver = new SerializedObject(behaviour);
                var entries = driver.FindProperty("parameters");
                if (entries == null) continue;
                for (int i = 0; i < entries.arraySize; i++)
                {
                    var entry = entries.GetArrayElementAtIndex(i);
                    var name = entry.FindPropertyRelative("name");
                    var source = entry.FindPropertyRelative("source");
                    if (name?.stringValue == before) name.stringValue = after;
                    if (source?.stringValue == before) source.stringValue = after;
                }
                if (driver.hasModifiedProperties) driver.ApplyModifiedProperties();
            }
        }

        private static void ParameterContext(object __instance, object ___m_Host, ReorderableList ___m_ParameterList,
            Rect __0, int __1)
        {
            var e = Event.current;
            if (!GUI.enabled || e.type != EventType.MouseUp || e.button != 1 || !__0.Contains(e.mousePosition) ||
                ___m_ParameterList?.list == null || __1 < 0 || __1 >= ___m_ParameterList.list.Count) return;
            var row = ___m_ParameterList.list[__1];
            if (row == null || !(AccessTools.Field(row.GetType(), "m_Parameter")?.GetValue(row)
                is AnimatorControllerParameter parameter)) return;
            var controller = HostController(___m_Host);
            ControllerEditor.ParameterMenu(controller, parameter.name, () =>
            {
                if (!controller || HostController(___m_Host) != controller) return;
                int index = ___m_ParameterList.list.IndexOf(row);
                if (index >= 0)
                    AccessTools.Method(__instance.GetType(), "OnRemoveParameter").Invoke(__instance, new object[] { index });
            });
            e.Use();
        }

        private static void ParameterIndicator(MethodBase __originalMethod, Rect __0)
        {
            if (Event.current.type != EventType.Repaint || !EditorSettings.Instance.displayParameterType) return;
            if (HasOriginalEditor && Harmony.GetPatchInfo(__originalMethod).Postfixes.Any(p =>
                p.PatchMethod.DeclaringType?.Assembly.GetName().Name == "ControllerEditor")) return;
            if (EditorSettings.parameterLabelStyle == null) EditorSettings.RebuildParameterLabelStyle();
            string label = __originalMethod.DeclaringType.Name == "IntElement" ? "i" : "f";
            if (EditorSettings.Instance.capitalParameterIndicator) label = label.ToUpperInvariant();
            __0.x -= 3.5f;
            using (new DreadScripts.Common.GUIColorScope(DreadScripts.Common.GUIColorScope.ColoringType.FG,
                EditorSettings.Instance.parameterLabelColor.value))
                GUI.Label(__0, label, EditorSettings.parameterLabelStyle);
        }

        // The footer runs after Unity has rebuilt the selected layer's graph.
        // A closed Animator must not leave a request for another window.
        private static readonly ConditionalWeakTable<EditorWindow, Action> PendingFrames =
            new ConditionalWeakTable<EditorWindow, Action>();

        // Native and category rows both call LayerControllerView.OnSelectLayer.
        // The AnimatorControllerTool setter is bypassed on real row clicks.
        private static void BeforeLayerSelection(object ___m_Host, out int __state)
        {
            __state = ___m_Host is EditorWindow host && host
                ? (int)AccessTools.Property(host.GetType(), "selectedLayerIndex").GetValue(host) : -1;
        }

        private static void AfterLayerSelection(object ___m_Host, int __state)
        {
            if (__state < 0 || Application.isBatchMode ||
                !(___m_Host is EditorWindow host) || !host) return;
            var index = AccessTools.Property(host.GetType(), "selectedLayerIndex");
            int selected = (int)index.GetValue(host);
            if (selected == __state) return;
            SelectHostMachine(host);
            PendingFrames.Remove(host);
            if (!EditorSettings.Instance.autoFrameLayer) return;
            var controller = HostController(host);
            PendingFrames.Add(host, () =>
            {
                if (controller && HostController(host) == controller && (int)index.GetValue(host) == selected)
                    AccessTools.Method(host.GetType(), "FrameAutofit")?.Invoke(host, null);
            });
            host.Repaint();
        }

        // Both callbacks select AnimatorControllerTool.tool's machine, even
        // when the layer row belongs to another window. Keep nested paths.
        private static void SelectHostMachine(object ___m_Host)
        {
            if (!(___m_Host is EditorWindow host) || !host || !(Selection.activeObject is AnimatorStateMachine selected))
                return;
            var machine = AnimatorGraphReflection.GraphAccessors.GetBreadCrumbTargets(host).OfType<AnimatorStateMachine>().LastOrDefault();
            if (machine && selected != machine) Selection.activeObject = machine;
        }

        // Unity rebuilds graph nodes after connecting an edge. Keep the source asset
        // and resolve its new node before starting the next connection.
        private sealed class PendingDrag
        {
            internal IEdgeGUI host;
            internal AnimatorStateMachine machine;
            internal AnimatorGraphReflection.GraphNodeRef source;
            internal UnityEditor.Graphs.Node visualSource;
            internal bool chained;
        }

        // Each Animator has its own unfinished edge. A closed graph must not keep its controller alive.
        private static readonly ConditionalWeakTable<Graph, PendingDrag> Drags = new();

        private static AnimatorStateTransition visualTransition;

        // A Ctrl+Shift double-click creates a graph-only connection. Unity's edge inspector
        // needs a transition context, but this transition must never enter the controller.
        private static bool VisualConnection(UnityEditor.Graphs.Node node, Event e)
        {
            if (e.type != EventType.MouseDown || e.button != 0) return false;
            var graph = node.graph;
            if (!graph) return false;
            Drags.TryGetValue(graph, out var pending);
            var source = pending?.visualSource;
            if (!source && !(e.control && e.shift && e.clickCount == 2)) return false;
            var host = AnimatorGraphReflection.GraphAccessors.EdgesFor(graph);
            if (host == null) return false;
            if (source && ReferenceEquals(host, pending.host))
            {
                host.EndDragging();
                if (graph.nodes.Contains(source) && source.outputSlots.Any() && node.inputSlots.Any() &&
                    !graph.edges.Any(edge => edge.fromSlot?.node == source && edge.toSlot?.node == node))
                {
                    if (!visualTransition)
                    {
                        visualTransition = new AnimatorStateTransition
                        {
                            hideFlags = HideFlags.HideAndDontSave,
                            destinationState = new AnimatorState { hideFlags = HideFlags.HideAndDontSave, name = "Visual connection" }
                        };
                        AssemblyReloadEvents.beforeAssemblyReload += ReleaseVisualTransition;
                    }
                    var context = Activator.CreateInstance(AnimatorGraphReflection.TypeResolvers.transitionEditionContext.ResolvedType,
                        visualTransition, null, null, null, null);
                    var create = graph.GetType().GetMethods(BindingFlags.NonPublic | BindingFlags.Instance)
                        .Single(m => m.Name == "CreateEdges" && m.GetParameters().Length == 3);
                    create.Invoke(graph, new object[] { source, node, context });
                }
            }
            else
            {
                var slot = node.inputSlots.FirstOrDefault();
                if (slot == null || !e.control || !e.shift || e.clickCount != 2) return false;
                host.BeginSlotDragging(slot, true, true);
                Drags.Remove(graph);
                Drags.Add(graph, new PendingDrag
                {
                    host = host, visualSource = node, machine = AnimatorGraphReflection.GraphAccessors.MachineFor(graph)
                });
            }
            e.Use();
            return true;
        }

        internal static bool IsVisualTransition(AnimatorTransitionBase transition) =>
            visualTransition && transition == visualTransition;

        private static void ReleaseVisualTransition()
        {
            if (!visualTransition) return;
            UnityEngine.Object.DestroyImmediate(visualTransition.destinationState);
            UnityEngine.Object.DestroyImmediate(visualTransition);
        }

        private static bool ExitContext(UnityEditor.Graphs.Node __instance)
        {
            var e = Event.current;
            if (!new Rect(Vector2.zero, __instance.position.size).Contains(e.mousePosition)) return true;
            if (VisualConnection(__instance, e)) return false;
            // Exit has no outgoing transition. Unity's SelectNode skips a second
            // click, but DragNodes still registers Undo for the old selection.
            if (e.type == EventType.MouseDown && e.button == 0 && e.clickCount == 2)
            {
                e.Use();
                return false;
            }
            if (e.type != EventType.ContextClick) return true;
            var menu = new GenericMenu();
            AddGraphNodeItems(menu, __instance);
            if (menu.GetItemCount() == 0) return true;
            menu.ShowAsContext();
            e.Use();
            return false;
        }

        private static bool NodeGesture(UnityEditor.Graphs.Node __instance)
        {
            var e = Event.current;
            if (e.type != EventType.ContextClick && e.type != EventType.MouseDown) return true;
            if (!new Rect(Vector2.zero, __instance.position.size).Contains(e.mousePosition)) return true;
            if (VisualConnection(__instance, e)) return false;
            var node = new AnimatorGraphReflection.GraphNodeRef(__instance);
            if (e.type == EventType.ContextClick && e.shift && node.state && ControllerEditor.OpenStateMenu(node.state))
            {
                e.Use();
                return false;
            }
            bool chained = e.clickCount == 2 && __instance.graph &&
                Drags.TryGetValue(__instance.graph, out var pending) && pending.chained;
            if (!TransitionGesture(node.nodeType, e, EditorSettings.Instance.switchDoubleClick, chained) ||
                !StartNodeDrag(node)) return true;
            e.Use();
            return false;
        }

        internal static bool TransitionGesture(AnimatorGraphReflection.GraphNodeRef.NodeType kind, Event e,
            bool alternate, bool chained = false)
        {
            if (e.type != EventType.MouseDown || e.button != 0 || e.clickCount != 2 || (e.control && e.shift)) return false;
            switch (kind)
            {
                case AnimatorGraphReflection.GraphNodeRef.NodeType.any:
                case AnimatorGraphReflection.GraphNodeRef.NodeType.entry: return true;
                case AnimatorGraphReflection.GraphNodeRef.NodeType.state:
                case AnimatorGraphReflection.GraphNodeRef.NodeType.machine: return chained || (e.control ^ alternate);
                default: return false;
            }
        }

        internal static bool StartNodeDrag(AnimatorGraphReflection.GraphNodeRef source, bool chained = false)
        {
            if (!source.Node) return false;
            var graph = source.Node.graph;
            var machine = AnimatorGraphReflection.GraphAccessors.MachineFor(graph);
            var host = AnimatorGraphReflection.GraphAccessors.EdgesFor(graph);
            if (!machine || host == null || !graph.nodes.Contains(source.Node)) return false;
            // Newly rebuilt nodes only receive graphGUI when Unity next draws them.
            // Their output slot and the owning edge GUI are already available here.
            var slot = source.Node.outputSlots.FirstOrDefault();
            if (slot == null) return false;
            host.BeginSlotDragging(slot, true, false);
            Drags.Remove(graph);
            Drags.Add(graph, new PendingDrag { host = host, source = source, machine = machine, chained = chained });
            return true;
        }

        private static void CancelSwitchedDrag(Graph __instance, AnimatorStateMachine __0)
        {
            // Cancel before the old slots disappear, preserving same-machine chain rebuilds.
            if (!Drags.TryGetValue(__instance, out var pending) || pending.machine == __0) return;
            Drags.Remove(__instance);
            if (pending.host.host && pending.host.host.graph == __instance) pending.host.EndDragging();
        }

        private static void ClearNodeDrag(IEdgeGUI __instance)
        {
            var graph = __instance.host ? __instance.host.graph : null;
            if (graph && Drags.TryGetValue(graph, out var pending) && ReferenceEquals(pending.host, __instance))
                Drags.Remove(graph);
        }

        private static void ResumeNodeDrag(IEdgeGUI __instance, UnityEditor.Graphs.Edge ___m_DraggingEdge)
        {
            var graph = __instance.host ? __instance.host.graph : null;
            if (___m_DraggingEdge != null || !graph || !Drags.TryGetValue(graph, out var pending) ||
                !ReferenceEquals(__instance, pending.host)) return;
            Drags.Remove(graph);
            var previous = pending.source;
            if (previous == null || !pending.machine ||
                pending.machine != AnimatorGraphReflection.GraphAccessors.MachineFor(graph)) return;
            var source = graph.nodes.Select(node => new AnimatorGraphReflection.GraphNodeRef(node)).FirstOrDefault(n =>
                n.nodeType == previous.nodeType && n.state == previous.state && n.stateMachine == previous.stateMachine);
            // The second click of a double-click on the destination can start the next
            // transition there, even without the modifier required for the initial gesture.
            if (source != null) StartNodeDrag(source, true);
        }

        private static IEnumerable<(AnimationClip clip, EditorCurveBinding binding, GameObject root)> PropertyCurves(object node)
        {
            // Master and group rows also carry curves, even a single curve in a
            // one-property clip. Only a property row owns a binding.
            if (node == null || !(AccessTools.Field(node.GetType(), "binding")?.GetValue(node) is EditorCurveBinding owned))
                yield break;
            foreach (var row in RowCurves(node))
                if (row.binding.Equals(owned)) yield return row;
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
                {
                    var root = AccessTools.Property(type, "rootGameObject")?.GetValue(curve) as GameObject;
                    if (ControllerEditor.HasAnimationOverride && AccessTools.Property(type, "selectionBinding")?.GetValue(curve) is object selection)
                        root = ControllerEditor.AnimationBindingRoot(root, selection);
                    yield return (clip, binding, root);
                }
            }
        }

        // GenerateMenu runs inside DoNodeGUI for both the context click and
        // the row dropdown. The clicked row can differ from the first selection.
        private static Rect? animationMenuRow;

        internal static Rect AnimationPickerRect(Rect row, float mouseX)
        {
            row.x += mouseX;
            row.y += 60f;
            return row;
        }

        internal static void AnimationPropertyMenu(System.Collections.IEnumerable __0, bool __1, GenericMenu __result)
        {
            var settings = EditorSettings.Instance;
            if (!__1 || __result == null || !settings.aw_active || !settings.aw_enablePropertyEditing) return;
            var rows = __0.Cast<object>().SelectMany(PropertyCurves).Distinct().ToArray();
            if (rows.Length == 0) return;
            var e = Event.current;
            Rect? anchor = e == null ? (Rect?)null :
                GUIUtility.GUIToScreenRect(new Rect(e.mousePosition, Vector2.one));
            // Capture before the native menu callback leaves the scrolled row GUI.
            var picker = e != null && animationMenuRow.HasValue
                ? GUIUtility.GUIToScreenRect(AnimationPickerRect(animationMenuRow.Value, e.mousePosition.x))
                : anchor.GetValueOrDefault();
            ClipBindingEditor.AddBindingCommands(__result, rows, picker, anchor.GetValueOrDefault());
            foreach (var row in rows)
            {
                string label = rows.Length == 1 ? "Edit Property" : $"Edit Property/{row.binding.path}/{row.binding.propertyName}";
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

        private static void RestoreAnimationLabel(object __1, (Rect? row, string label) __state)
        {
            animationMenuRow = __state.row;
            if (__state.label != null) AccessTools.Property(__1.GetType(), "displayName").SetValue(__1, __state.label);
        }

        private static void AnimationRowDrop(Rect __0, object __1, out (Rect? row, string label) __state)
        {
            __state = (animationMenuRow, null);
            animationMenuRow = __0;
            var e = Event.current;
            if (e.type == EventType.Repaint && EditorSettings.Instance.aw_active)
            {
                var row = RowCurves(__1).FirstOrDefault();
                var description = MaterialLabel(row.binding, row.root);
                if (description == null) return;
                var property = AccessTools.Property(__1.GetType(), "displayName");
                if (property?.CanWrite == true && property.GetValue(__1) is string original && !original.Contains(description))
                {
                    __state.label = original;
                    property.SetValue(__1, description + "  " + original);
                }
                return;
            }
            if ((e.type != EventType.DragUpdated && e.type != EventType.DragPerform) ||
                !__0.Contains(e.mousePosition)) return;
            var settings = EditorSettings.Instance;
            if (!settings.aw_active || !settings.aw_enablePropertyEditing) return;
            var rows = PropertyCurves(__1).Take(2).ToArray();
            if (rows.Length != 1 || !rows[0].root || !ClipBindingEditor.CanEdit(rows[0].clip)) return;
            HandleBindingDrop(__0, rows[0]);
        }

        private static void HandleBindingDrop(Rect rect, (AnimationClip clip, EditorCurveBinding binding, GameObject root) row)
        {
            // One binding has one destination. The original accepts the first GameObject
            // even when other scene objects or assets are part of the same drag.
            EditorUtils.HandleDragAndDrop<GameObject>(rect, target =>
            {
                if (!target.transform.IsChildOf(row.root.transform))
                {
                    ControllerEditor.LogWarning($"{target.name} is not a child of {row.root.name}");
                    return;
                }
                var anchor = GUIUtility.GUIToScreenRect(rect);
                bool preview = Event.current.shift;
                // A background Animation tab can keep receiving editor updates without
                // dispatching delayCall. Leave the row GUI before modifying its curves.
                EditorApplication.update += ApplyRowDrop;
                void ApplyRowDrop()
                {
                    EditorApplication.update -= ApplyRowDrop;
                    if (!row.root || !target || !target.transform.IsChildOf(row.root.transform) ||
                        !ClipBindingEditor.CanEdit(row.clip)) return;
                    var next = row.binding;
                    next.path = AnimationUtility.CalculateTransformPath(target.transform, row.root.transform);
                    if (preview || !ClipBindingEditor.MoveBinding(row.clip, row.binding, next, true))
                        ClipBindingEditor.Edit(row.clip, row.binding, row.root, target, anchor);
                }
            });
        }

        private static void ControllerFooter(EditorWindow __instance, Rect __0)
        {
            if (PendingFrames.TryGetValue(__instance, out var frame))
            {
                PendingFrames.Remove(__instance);
                frame();
            }
            var controller = HostController(__instance);
            if (!controller) return;
            const string hint = "Click to highlight Controller";
            var settings = EditorSettings.Instance;
            if (ControllerEditor.GraphStatus != null && ControllerEditor.EditingGraph(
                AnimatorGraphReflection.GraphAccessors.GetBreadCrumbTargets(__instance).OfType<AnimatorStateMachine>().LastOrDefault()))
            {
                var status = __0;
                status.y -= status.height + 5;
                GUI.Box(status, GUIContent.none, GUI.skin.box);
                GUI.Label(status, ControllerEditor.GraphStatus, EditorUtils.styles.centeredBoldRichLabel);
            }
            if (!settings.hasPingedController && __0.width > 160 +
                EditorStyles.miniLabel.CalcSize(new GUIContent(AssetDatabase.GetAssetPath(controller))).x)
                GUI.Label(__0, hint, EditorUtils.styles.noteLeft);
            EditorGUIUtility.AddCursorRect(__0, MouseCursor.Link);
            var e = Event.current;
            if (e.type != EventType.MouseDown || e.button != 0 || !__0.Contains(e.mousePosition)) return;
            EditorGUIUtility.PingObject(controller);
            settings.hasPingedController.value = true;
            e.Use();
        }

        private static void BeforeStatePaste(AnimatorStateMachine __0, out HashSet<AnimatorState> __state) =>
            __state = __0 ? new HashSet<AnimatorState>(__0.states.Select(c => c.state)) : null;

        private static void AfterStatePaste(AnimatorStateMachine __0, HashSet<AnimatorState> __state)
        {
            if (!__0 || __state == null) return;
            var added = __0.states.Select(c => c.state).Where(s => s && !__state.Contains(s)).ToArray();
            if (added.Length == 0) return;
            var taken = new HashSet<string>(__state.Where(s => s).Select(s => s.name));
            foreach (var state in added)
            {
                string stem = EditorUtils.StripNumberSuffix(state.name);
                string name = EditorUtils.MakeNameUnique(string.IsNullOrEmpty(stem) ? state.name : stem, taken);
                taken.Add(name);
                if (name == state.name) continue;
                Undo.RecordObject(state, "Name pasted state");
                state.name = name;
                EditorUtility.SetDirty(state);
            }
            Selection.objects = added;
        }

        private static void AnimationDrop(object __instance, Rect __0)
        {
            var settings = EditorSettings.Instance;
            if (!GUI.enabled || !settings.aw_active || !settings.aw_enableGameObjectDND) return;
            var state = AccessTools.Property(__instance.GetType(), "state").GetValue(__instance);
            if (state == null) return;
            var root = AccessTools.Property(state.GetType(), "activeRootGameObject").GetValue(state) as GameObject;
            if (ControllerEditor.HasAnimationOverride && AccessTools.Property(state.GetType(), "selection").GetValue(state) is object selection)
                root = ControllerEditor.AnimationBindingRoot(root, selection);
            var clip = AccessTools.Property(state.GetType(), "activeAnimationClip").GetValue(state) as AnimationClip;
            if (!root || !clip) return;

            var (button, target) = AnimationDropRects(__0, EditorGUIUtility.singleLineHeight);
            EditorUtils.AddLinkCursor(button);
            GUI.Label(new Rect(target.x, target.y, target.width, 14), "[Drag & Drop GameObjects]", EditorUtils.styles.noteCenter);
            var e = Event.current;
            if ((e.type != EventType.DragUpdated && e.type != EventType.DragPerform) ||
                !target.Contains(e.mousePosition) || !ClipBindingEditor.CanEdit(clip)) return;
            EditorUtils.HandleMultiDragAndDrop<GameObject>(target, objects =>
                AddActiveCurves(clip, root, objects, message => ControllerEditor.LogWarning(message)));
        }

        internal static (Rect button, Rect target) AnimationDropRects(Rect row, float lineHeight)
        {
            // Match Unity's DoAddCurveButton, including its fixed width in a narrow pane.
            var button = new Rect(row.center.x - 115f, row.y + 10f, 230f, row.height - 20f);
            return (button, new Rect(0f, button.yMax + 4f, row.width, lineHeight * 2f));
        }

        internal static int AddActiveCurves(AnimationClip clip, GameObject root, IEnumerable<GameObject> objects,
            Action<string> warn = null)
        {
            if (!clip || !root || clip.frameRate <= 0) return 0;
            var paths = new HashSet<string>(AnimationUtility.GetCurveBindings(clip)
                .Where(b => b.type == typeof(GameObject) && b.propertyName == "m_IsActive").Select(b => b.path));
            int count = 0;
            foreach (var go in objects)
            {
                if (!go) continue;
                if (!go.transform.IsChildOf(root.transform))
                {
                    warn?.Invoke($"{go.name} is not a child of {root.name}");
                    continue;
                }
                string path = AnimationUtility.CalculateTransformPath(go.transform, root.transform);
                if (!paths.Add(path))
                {
                    warn?.Invoke($"Matching binding already exists! {go.name} (m_IsActive)");
                    continue;
                }
                if (count++ == 0)
                {
                    // DragPerform can share the preceding property picker's Undo group.
                    Undo.IncrementCurrentGroup();
                    Undo.RegisterCompleteObjectUndo(clip, "Add active object curves");
                }
                var binding = EditorCurveBinding.FloatCurve(path, typeof(GameObject), "m_IsActive");
                float value = go.activeSelf ? 1 : 0;
                AnimationUtility.SetEditorCurve(clip, binding, new AnimationCurve(
                    new Keyframe(0, value), new Keyframe(1f / clip.frameRate, value)));
            }
            if (count > 0) EditorUtility.SetDirty(clip);
            return count;
        }

        // VisitAlgo checks every tag, even when a later tag determines the node size.
        private static bool CosmeticOnly(string tags)
        {
            bool Match(string tag) => tag == "ce_Note" || tag == "ce_Note Big" || tag == "ce_Note Sticky" ||
                tag == "ce_Square" || tag == "ce_Dot" || tag == "ce_Tiny";
            if (string.IsNullOrEmpty(tags)) return false;
            return tags.IndexOf(',') < 0 ? Match(tags) : tags.Split(',').Any(Match);
        }

        internal static void SetStatePosition(AnimatorStateMachine machine, AnimatorState state, Vector2 position)
        {
            if (!machine || !state) return;
            var children = machine.states;
            int index = Array.FindIndex(children, c => c.state == state);
            if (index < 0) return;
            Undo.RegisterCompleteObjectUndo(machine, "Set state position");
            children[index].position = position;
            machine.states = children;
            EditorUtility.SetDirty(machine);
        }

        internal static AnimatorState[] DropStates(AnimatorStateMachine machine, AnimatorState hovered)
        {
            if (!machine || !hovered) return Array.Empty<AnimatorState>();
            var states = machine.states.Select(c => c.state).Where(s => s).ToArray();
            if (!states.Contains(hovered)) return Array.Empty<AnimatorState>();
            return Selection.Contains(hovered) ? states.Where(s => Selection.Contains(s)).ToArray() : new[] { hovered };
        }

        internal static void AssignMotion(AnimatorState[] states, Motion motion)
        {
            if (!motion || states.Length == 0) return;
            Undo.RecordObjects(states, "Assign motion to states");
            foreach (var state in states)
            {
                state.motion = motion;
                EditorUtility.SetDirty(state);
            }
        }

        private static GUIStyle coordinateStyle;

        private static void StateControls(UnityEditor.Graphs.Node __instance)
        {
            var state = new AnimatorGraphReflection.GraphNodeRef(__instance).state;
            if (!state || CosmeticOnly(state.tag)) return;
            var e = Event.current;
            var size = __instance.position.size;
            if ((e.type == EventType.DragUpdated || e.type == EventType.DragPerform) &&
                new Rect(Vector2.zero, size).Contains(e.mousePosition))
            {
                var refs = DragAndDrop.objectReferences;
                var motion = refs.OfType<Motion>().FirstOrDefault(m => m);
                var objects = refs.OfType<GameObject>().Where(go => go && go.scene.isLoaded).ToArray();
                if (!motion && objects.Length == 0) return;
                DragAndDrop.visualMode = motion ? DragAndDropVisualMode.Link : DragAndDropVisualMode.Generic;
                if (e.type == EventType.DragPerform)
                {
                    var targets = DropStates(AnimatorGraphReflection.GraphAccessors.MachineFor(__instance.graph), state);
                    if (targets.Length == 0) return;
                    DragAndDrop.AcceptDrag();
                    if (motion)
                    {
                        // DragPerform may still share the preceding inspector edit's Undo group.
                        Undo.IncrementCurrentGroup();
                        AssignMotion(targets, motion);
                    }
                    else QuickToggleWindow.Open(targets, objects, GUIUtility.GUIToScreenPoint(e.mousePosition));
                }
                e.Use();
                return;
            }

            var settings = EditorSettings.Instance;
            var options = settings.GetStateCosmetics();
            if ((options & StateCosmeticOptions.coordinates) != 0)
            {
                coordinateStyle ??= new GUIStyle(EditorUtils.styles.noteLeft) { fontSize = 7, padding = new RectOffset() };
                var position = __instance.position.position;
                float width = position.x.ToString().Length * 4 + 4;
                var xRect = new Rect(1, size.y - 7, width, 7);
                var yRect = new Rect(xRect.xMax, xRect.y, position.y.ToString().Length * 4 + 4, 7);
                EditorGUI.BeginChangeCheck();
                float x = EditorGUI.DelayedFloatField(xRect, position.x, coordinateStyle);
                float y = EditorGUI.DelayedFloatField(yRect, position.y, coordinateStyle);
                if (EditorGUI.EndChangeCheck())
                {
                    SetStatePosition(AnimatorGraphReflection.GraphAccessors.MachineFor(__instance.graph), state, new Vector2(x, y));
                    __instance.position = new Rect(x, y, size.x, size.y);
                }
            }
            if ((options & StateCosmeticOptions.quickNewClip) == 0) return;
            var plus = new Rect(1, 1, 11, 11);
            GUI.Label(plus, new GUIContent("+", "Create and assign an animation clip"), EditorUtils.styles.centeredMiniLabel);
            if (e.type != EventType.MouseDown || e.button != 0 || !plus.Contains(e.mousePosition)) return;
            e.Use();
            string folder = settings.lastAnimationPath;
            if (!AssetDatabase.IsValidFolder(folder)) folder = "Assets";
            var suggested = AssetDatabase.GenerateUniqueAssetPath($"{folder}/{settings.lastAnimationName.Value}.anim");
            string path = EditorUtility.SaveFilePanelInProject("New Animation Path",
                System.IO.Path.GetFileNameWithoutExtension(suggested), "anim", "Choose a new animation clip", folder);
            if (string.IsNullOrEmpty(path)) return;
            if (!path.StartsWith("Assets/") || System.IO.File.Exists(path))
            {
                EditorUtility.DisplayDialog("New Animation Path", "Choose an unused file name inside Assets.", "OK");
                return;
            }
            var clip = new AnimationClip();
            AssetDatabase.CreateAsset(clip, path);
            if (!AssetDatabase.Contains(clip)) return;
            Undo.RegisterCreatedObjectUndo(clip, "Create state clip");
            AssignMotion(new[] { state }, clip);
            settings.lastAnimationPath.Value = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
            settings.lastAnimationName.Value = System.IO.Path.GetFileNameWithoutExtension(path);
        }

        private static void StateExtras(UnityEditor.Graphs.Node __instance)
        {
            var state = new AnimatorGraphReflection.GraphNodeRef(__instance).state;
            if (!state) return;
            var tag = ControllerEditor.StyleTag(state.tag);
            var size = __instance.position.size;
            bool compact = CosmeticOnly(state.tag);
            float y = size.y / 2 - 15;
            float height = tag == "ce_Big" ? 22 : 15;
            var field = compact ? new Rect(Vector2.zero, size) : new Rect(size.x * .15f, y, size.x * .7f, height);
            if (ControllerEditor.DrawStateRename(state, field, __instance) || compact) return;
            var options = EditorSettings.Instance.GetStateCosmetics();
            bool Enabled(StateCosmeticOptions bit) => (options & bit) != 0;
            if (Enabled(StateCosmeticOptions.indicators))
            {
                var styles = EditorUtils.styles;
                bool wd = state.writeDefaultValues, behaviours = state.behaviours.Length != 0;
                bool inactive = Enabled(StateCosmeticOptions.inactiveIndicators);
                if (wd || inactive) GUI.Label(new Rect(size.x - 20, 0, 20, 14), styles.writeDefaults,
                    wd ? styles.centeredMiniLabel : styles.noteCenter);
                if (behaviours || inactive) GUI.Label(new Rect(size.x - 30, 0, 10, 14), styles.behaviours,
                    behaviours ? styles.centeredMiniLabel : styles.noteCenter);
            }
            bool name = Enabled(StateCosmeticOptions.motionName);
            bool icon = Enabled(StateCosmeticOptions.motionIcon) && state.motion;
            if (!name && !icon) return;
            var label = name ? state.motion ? $"({state.motion.name})" : "(None)" : "";
            var image = !icon ? null : state.motion is AnimationClip clip ?
                (clip.isLooping ? EditorUtils.contents.loopingClip : EditorUtils.contents.animationClip).image :
                EditorUtils.contents.blendTrees.image;
            GUI.Label(new Rect(icon && name ? -9 : 0, y + height, size.x, 18),
                new GUIContent(label, image), EditorUtils.styles.centeredMiniLabel);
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
                if (ControllerEditor.SkipClipSwitch(window)) continue;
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

        // Extend only native Animator menus, without intercepting unrelated Unity menus.
        private static IEnumerable<CodeInstruction> ExtendGraphMenu(IEnumerable<CodeInstruction> instructions, MethodBase __originalMethod)
        {
            var show = AccessTools.Method(typeof(GenericMenu), nameof(GenericMenu.ShowAsContext));
            bool blendMenu = __originalMethod.Name == "HandleNodeInput";
            var extend = AccessTools.Method(typeof(HarmonyPatchManager),
                blendMenu ? nameof(AddBlendTreeItems) :
                __originalMethod.Name == "NodeUI" ? nameof(AddGraphNodeItems) : nameof(AddGraphSelectionItems));
            foreach (var instruction in instructions)
            {
                if (instruction.Calls(show))
                {
                    yield return new CodeInstruction(System.Reflection.Emit.OpCodes.Dup);
                    // HandleNodeInput receives the node as its first argument.
                    yield return new CodeInstruction(blendMenu ? System.Reflection.Emit.OpCodes.Ldarg_1 :
                        System.Reflection.Emit.OpCodes.Ldarg_0);
                    yield return new CodeInstruction(System.Reflection.Emit.OpCodes.Call, extend);
                }
                yield return instruction;
            }
        }

        private static void AddGraphNodeItems(GenericMenu menu, UnityEditor.Graphs.Node node)
        {
            ControllerEditor.AddNodeCommands(menu, AnimatorGraphReflection.GraphAccessors.MachineFor(node.graph),
                new AnimatorGraphReflection.GraphNodeRef(node));
        }

        private static void AddGraphSelectionItems(GenericMenu menu, UnityEditor.Graphs.GraphGUI gui)
        {
            var machine = AnimatorGraphReflection.GraphAccessors.MachineFor(gui.graph);
            var root = AnimatorGraphReflection.GraphAccessors.RootFor(gui.graph);
            if (!machine || !root) return;
            menu.AddSeparator("");
            string transitions = Selection.objects.OfType<AnimatorStateTransition>().Any() ? "Deselect" : "Select";
            string states = Selection.objects.OfType<AnimatorState>().Any() ? "Deselect" : "Select";
            menu.AddItem(new GUIContent(transitions + " All Transitions"), false,
                () => ControllerEditor.ToggleGraphSelection(root, machine, true));
            menu.AddItem(new GUIContent(states + " All States"), false,
                () => ControllerEditor.ToggleGraphSelection(root, machine, false));
        }

        private static bool GraphContext(object __instance, UnityEditor.Graphs.Graph ___m_Graph)
        {
            var e = Event.current;
            if (e.type != EventType.KeyDown && e.type != EventType.ContextClick && !(e.type == EventType.MouseDown && e.button == 0 && e.clickCount == 2))
                return true;
            var machine = AnimatorGraphReflection.GraphAccessors.MachineFor(___m_Graph);
            if (!machine) return true;
            var root = AnimatorGraphReflection.GraphAccessors.RootFor(___m_Graph);
            if (!root) return true;
            if (e.type == EventType.KeyDown)
            {
                if (!ControllerEditor.GraphKey(root, machine, e, __instance as UnityEditor.Graphs.GraphGUI)) return true;
                e.Use();
                GUI.changed = true;
                return false;
            }
            var edgeGUI = AccessTools.Property(__instance.GetType(), "edgeGUI")?.GetValue(__instance);
            if (edgeGUI == null) return true;
            var edge = AccessTools.Method(edgeGUI.GetType(), "FindClosestEdge")?.Invoke(edgeGUI, null) as UnityEditor.Graphs.Edge;
            if (e.type == EventType.MouseDown)
            {
                if (edge != null || !(e.control ^ EditorSettings.Instance.switchDoubleClick)) return true;
                if (___m_Graph.nodes.Any(n => n.position.Contains(e.mousePosition))) return true;
                var origin = e.mousePosition - new Vector2(100, 20);
                var state = AddEmptyState(machine, "New State", origin);
                Selection.activeObject = state;
                e.Use();
                return false;
            }
            if (edge == null) return true;
            var info = new AnimatorGraphReflection.GraphEdgeRef(edge).EdgeInfo;
            if (info == null || !(AccessTools.Field(info.GetType(), "transitions")?.GetValue(info) is System.Collections.IList rows))
                return true;
            var clicked = rows.Cast<object>().Where(c => c != null)
                .Select(c => AccessTools.Field(c.GetType(), "transition")?.GetValue(c)).OfType<AnimatorTransitionBase>().ToArray();
            if (clicked.Any(IsVisualTransition))
            {
                e.Use();
                return false;
            }
            if (clicked.Length == 0) return true;
            var selected = Selection.objects.OfType<AnimatorTransitionBase>().ToArray();
            var edges = clicked.Intersect(selected).Any() ? selected : clicked;
            ControllerEditor.TransitionMenu(root, machine, edges, e).ShowAsContext();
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

        // DrawArrows is static. Scope the selected edge identities to the graph currently drawing.
        private static HashSet<object> animatedEdges;

        internal static HashSet<object> SelectedEdgesForAnimation(UnityEditor.Graphs.GraphGUI gui, bool inbound, bool outbound)
        {
            if (!gui || (!inbound && !outbound) || gui.selection == null || gui.selection.Count == 0) return null;
            HashSet<object> selected = null;
            void Include(IEnumerable<UnityEditor.Graphs.Edge> edges)
            {
                foreach (var edge in edges)
                    if (edge?.fromSlot?.node && edge.toSlot?.node &&
                        new AnimatorGraphReflection.GraphEdgeRef(edge).EdgeInfo is object info)
                        (selected ??= new HashSet<object>()).Add(info);
            }
            foreach (var node in gui.selection)
            {
                if (!node) continue;
                if (inbound) Include(node.inputEdges);
                if (outbound) Include(node.outputEdges);
            }
            return selected;
        }

        private static void PositionArrows(ref Vector3[] __2, object __3, bool __4)
        {
            if (__4 || __2 == null || __2.Length != 2) return;
            float ratio = EditorSettings.Instance.arrowLerpRatio.Value;
            if (__3 != null && animatedEdges?.Contains(__3) == true)
            {
                ratio = Mathf.Repeat((float)EditorApplication.timeSinceStartup, 2f) - 1;
                HandleUtility.Repaint();
            }
            if (ratio == 0) return;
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
        private sealed class GraphDrawState
        {
            internal readonly HashSet<object> previousEdges = animatedEdges;
            internal readonly List<(UnityEditor.Graphs.Node node, object color, string style)> nodes = new();
        }

        private static void StyleGraph(UnityEditor.Graphs.GraphGUI __instance, UnityEditor.Graphs.Graph ___m_Graph,
            out GraphDrawState __state)
        {
            __state = new GraphDrawState();
            animatedEdges = null;
            if (!___m_Graph) return;
            if (Event.current.type == EventType.Repaint)
            {
                var settings = EditorSettings.Instance;
                animatedEdges = SelectedEdgesForAnimation(__instance, settings.animateInboundEdges, settings.animateOutboundEdges);
            }
            if (NodeColor == null) return;
            foreach (var node in ___m_Graph.nodes)
            {
                if (!node) continue;
                __state.nodes.Add((node, NodeColor.GetValue(node), node.style));
                StyleNode(node);
            }
        }

        private static void RestoreGraph(GraphDrawState __state)
        {
            if (__state == null) return;
            animatedEdges = __state.previousEdges;
            foreach (var saved in __state.nodes)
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

        private static Texture2D stickyPaper, notePaper;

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
                    if (!sticky && !notePaper)
                    {
                        // The built-in black texture can be transparent in the graph skin.
                        // Keep a dedicated opaque texel so shared drawing textures cannot recolor notes.
                        notePaper = new Texture2D(1, 1, TextureFormat.RGBA32, false)
                            { hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Point };
                        notePaper.SetPixel(0, 0, Color.black);
                        notePaper.Apply();
                        AssemblyReloadEvents.beforeAssemblyReload += () => UnityEngine.Object.DestroyImmediate(notePaper);
                    }
                    var texture = sticky ? stickyPaper : notePaper;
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
            if (NodeColor == null || !__0) return;
            if (!s.cosmeticNodesActive && __0.GetType().Name != "StateNode") return;
            int color;
            switch (__0.GetType().Name)
            {
                case "EntryNode": color = s.entryStateNodeColor; break;
                case "ExitNode": color = s.exitStateNodeColor; break;
                case "AnyStateNode": color = s.anyStateNodeColor; break;
                case "StateMachineNode": color = s.machineStateNodeColor; break;
                case "StateNode":
                    var machine = AnimatorGraphReflection.GraphAccessors.MachineFor(__0.graph);
                    var state = AccessTools.Field(__0.GetType(), "state").GetValue(__0) as AnimatorState;
                    color = !s.cosmeticNodesActive ? Convert.ToInt32(NodeColor.GetValue(__0)) :
                        machine && state == machine.defaultState ? s.defaultStateNodeColor : s.normalStateNodeColor;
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
            if (!tree || slot < -1 || motions == null || motions.Length == 0) return false;
            var children = tree.children;
            if (slot >= children.Length) return false;

            // A leaf consumes only the first motion. A tree consumes the entire
            // drag, so reject the whole append if any child would create a cycle.
            int count = slot < 0 ? motions.Length : 1;
            var visited = new HashSet<BlendTree>();
            for (int i = 0; i < count; i++)
                if (!motions[i] || ContainsTree(motions[i], tree, visited)) return false;
            if (!perform) return true;

            if (slot < 0)
            {
                int offset = children.Length;
                Array.Resize(ref children, offset + count);
                string parameter = tree.blendParameter;
                for (int i = 0; i < count; i++)
                    children[offset + i] = new ChildMotion
                    {
                        motion = motions[i], timeScale = 1f, threshold = 0f, directBlendParameter = parameter
                    };
            }
            else children[slot].motion = motions[0];

            Undo.IncrementCurrentGroup();
            Undo.RegisterCompleteObjectUndo(tree, "Edit blend tree motions");
            tree.children = children;
            EditorUtility.SetDirty(tree);
            return true;
        }

        private static void AddBlendTreeItems(GenericMenu menu, UnityEditor.Graphs.Node node)
        {
            var tree = AccessTools.Field(node.GetType(), "motion").GetValue(node) as BlendTree;
            if (!tree) return;
            var label = new GUIContent("Add Root Tree");
            if (AssetDatabase.Contains(tree) && AssetDatabase.IsOpenForEdit(tree))
                menu.AddItem(label, false, () => WrapTree(tree));
            else menu.AddDisabledItem(label);
        }

        private static void HandleMotionDrop(UnityEditor.Graphs.Node __0)
        {
            var e = Event.current;
            if (e.type != EventType.DragUpdated && e.type != EventType.DragPerform && e.type != EventType.MouseDown) return;
            // Each blend node is a GUILayout.Window. Unity routes pointer events to the
            // hit window but resets its auto-sized node rect to zero during those events.
            // Testing node.position here would discard drops and right clicks.
            var nodeType = __0.GetType();
            var motionField = AccessTools.Field(nodeType, "motion");
            var motionAsset = motionField.GetValue(__0);
            var tree = motionAsset as BlendTree;
            if (e.type == EventType.MouseDown)
            {
                if (e.button == 0 && motionAsset is AnimationClip clip) FocusClip(clip);
                return;
            }
            int slot = -1;
            if (!tree)
            {
                var parent = AccessTools.Property(nodeType, "parent").GetValue(__0);
                if (parent == null) return;
                // Unity emits an output slot for empty children, but no corresponding node.
                // Resolve the actual edge so repeated clips keep their distinct child metadata.
                var outputs = ((UnityEditor.Graphs.Node)parent).outputSlots.ToList();
                slot = outputs.FindIndex(output => output.edges.Any(edge => edge.toSlot?.node == __0));
                tree = motionField.GetValue(parent) as BlendTree;
                if (slot < 0 || !tree || slot >= tree.children.Length || tree.children[slot].motion != motionAsset as Motion) return;
            }
            var motions = DragAndDrop.objectReferences.OfType<Motion>().ToArray();
            if (motions.Length == 0 || !AssetDatabase.IsOpenForEdit(tree)) return;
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
