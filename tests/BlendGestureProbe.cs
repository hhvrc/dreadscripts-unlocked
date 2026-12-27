using System;
using System.Linq;
using HarmonyLib;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace DreadScripts.ControllerEditor
{
    // Disposable Unity project only. Measure each node inside Unity's own zoom transform.
    public static class BlendGestureProbe
    {
        private static EditorWindow window;
        private static BlendTree tree;
        private static AnimationClip clip, replacement;
        private static Vector2 root, leaf, menuOrigin;
        private static string path;
        private static bool observingMenu;
        private static GenericMenu.MenuFunction wrap;

        private static bool CaptureMenu(GenericMenu __instance)
        {
            if (!observingMenu) return true;
            var items = (System.Collections.IEnumerable)AccessTools.Field(typeof(GenericMenu), "m_MenuItems").GetValue(__instance);
            var rows = items.Cast<object>().ToArray();
            bool Native(int index, string method)
            {
                var row = rows[index];
                return AccessTools.Field(row.GetType(), "func2").GetValue(row) is GenericMenu.MenuFunction2 callback &&
                    callback.Method.Name == method && ReferenceEquals(AccessTools.Field(row.GetType(), "userData").GetValue(row), tree);
            }
            if (rows.Length != 3 || !Native(0, "CreateMotionCallback") || !Native(1, "CreateBlendTreeCallback") ||
                ((GUIContent)AccessTools.Field(rows[2].GetType(), "content").GetValue(rows[2])).text != "Add Root Tree")
                throw new Exception("Blend Tree menu lost native callbacks or changed order");
            wrap = (GenericMenu.MenuFunction)AccessTools.Field(rows[2].GetType(), "func").GetValue(rows[2]);
            return false;
        }
        private static int step;
        private static double next;

        public static void Run()
        {
            path = AssetDatabase.GenerateUniqueAssetPath("Assets/BlendGestures.controller");
            var controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            controller.AddParameter("Other", AnimatorControllerParameterType.Float);
            controller.AddParameter("Weight", AnimatorControllerParameterType.Float);
            var state = controller.layers[0].stateMachine.AddState("Blend");
            tree = new BlendTree { name = "Root", blendParameter = "Weight", useAutomaticThresholds = false };
            clip = new AnimationClip { name = "Repeat" };
            replacement = new AnimationClip { name = "Replacement" };
            foreach (var asset in new Motion[] { tree, clip, replacement }) AssetDatabase.AddObjectToAsset(asset, controller);
            state.motion = tree;
            tree.children = new[] {
                new ChildMotion { timeScale = 1, threshold = 0 },
                new ChildMotion { motion = clip, timeScale = 1, threshold = 2 },
                new ChildMotion { motion = clip, timeScale = .75f, threshold = 4, mirror = true }
            };
            var gui = Type.GetType("UnityEditor.Graphs.AnimationBlendTree.GraphGUI, UnityEditor.Graphs", true);
            new Harmony("tests.blend.gestures").Patch(AccessTools.Method(gui, "HandleNodeInput"),
                postfix: new HarmonyMethod(typeof(BlendGestureProbe), nameof(Measure)));
            new Harmony("tests.blend.popup").Patch(AccessTools.Method(typeof(GenericMenu), "ShowAsContext"),
                prefix: new HarmonyMethod(typeof(BlendGestureProbe), nameof(CaptureMenu)));
            window = EditorWindow.GetWindow(Type.GetType("UnityEditor.Graphs.AnimatorControllerTool, UnityEditor.Graphs"));
            window.position = new Rect(-2150, 600, 1100, 770);
            AccessTools.Property(window.GetType(), "animatorController").SetValue(window, controller);
            window.Focus();
            next = EditorApplication.timeSinceStartup + 3;
            EditorApplication.update += Tick;
        }

        private static void Measure(UnityEditor.Graphs.Node __0)
        {
            if (Event.current.rawType == EventType.DragPerform || Event.current.rawType == EventType.DragUpdated)
                Debug.Log($"Blend input {__0.title} {Event.current.type} at {Event.current.mousePosition} size={__0.position.size}");
            if (Event.current.type != EventType.Repaint || !window) return;
            var center = GUIUtility.GUIToScreenPoint(__0.position.size * .5f) - window.position.position;
            var asset = AccessTools.Field(__0.GetType(), "motion").GetValue(__0);
            if (asset == (object)tree) root = center;
            else if (asset == (object)clip && (int)AccessTools.Property(__0.GetType(), "childIndex").GetValue(__0) == 1)
                leaf = center;
        }

        private static void Drop(Vector2 point, params Motion[] motions)
        {
            if (point == Vector2.zero) throw new Exception("Missing blend node");
            DragAndDrop.PrepareStartDrag();
            DragAndDrop.objectReferences = motions;
            foreach (var kind in new[] { EventType.DragUpdated, EventType.DragPerform })
                window.SendEvent(new Event { type = kind, mousePosition = point });
        }

        private static void Tick()
        {
            if (EditorApplication.timeSinceStartup < next) return;
            next = EditorApplication.timeSinceStartup + .7;
            try
            {
                Debug.Log($"Blend step {step} root={root} leaf={leaf}");
                switch (step++)
                {
                    case 0:
                        var state = AnimatorGraphReflection.GraphAccessors.ActiveStateMachine.states.Single().state;
                        AccessTools.Method(window.GetType(), "AddBreadCrumb").Invoke(window, new object[] { state, true });
                        return;
                    case 1:
                        AccessTools.Method(window.GetType(), "FrameAutofit").Invoke(window, null);
                        return;
                    case 2:
                        Undo.IncrementCurrentGroup();
                        Drop(leaf, replacement, tree);
                        return;
                    case 3:
                        var children = tree.children;
                        Debug.Log("Blend children " + string.Join(",", children.Select(c => $"{c.motion?.name}/{c.timeScale}/{c.mirror}")));
                        if (children.Length != 3 || children[0].motion || children[1].motion != clip ||
                            children[2].motion != replacement || children[2].timeScale != .75f || !children[2].mirror)
                            throw new Exception("Wrong blend leaf or metadata");
                        Undo.PerformUndo();
                        return;
                    case 4:
                        if (tree.children[2].motion != clip) throw new Exception("Leaf Undo failed");
                        Undo.IncrementCurrentGroup();
                        Drop(root, clip, replacement);
                        return;
                    case 5:
                        var added = tree.children.Skip(3).ToArray();
                        Debug.Log("Dropped motions " + string.Join(",", added.Select(c => $"{c.motion.name}/{c.threshold}/{c.directBlendParameter}")));
                        if (added.Length != 2 || added[0].motion != clip || added[1].motion != replacement ||
                            added.Any(c => c.threshold != 0 || c.timeScale != 1 || c.directBlendParameter != "Weight"))
                            throw new Exception("Dropped motion defaults failed");
                        Undo.PerformUndo();
                        return;
                    case 6:
                        if (tree.children.Length != 3) throw new Exception("Multi-drop Undo failed");
                        Undo.PerformRedo();
                        if (tree.children.Length != 5) throw new Exception("Multi-drop Redo failed");
                        return;
                    case 7:
#if UNITY_EDITOR_WIN
                        menuOrigin = window.position.position + root;
                        NativeMenuObserver.Begin();
                        window.SendEvent(new Event { type = EventType.MouseDown, mousePosition = root, button = 1, clickCount = 1 });
                        return;
                    case 8:
                        var bounds = NativeMenuObserver.Read();
                        if (bounds.right <= bounds.left || bounds.bottom <= bounds.top || tree.children.Length != 5)
                            throw new Exception("Native menu failed to open or cancel");
                        if (Vector2.Distance(menuOrigin, new Vector2(bounds.left, bounds.top)) > 3)
                            throw new Exception($"Blend popup missed {menuOrigin} at {bounds.left}, {bounds.top}");
                        Debug.Log($"Native blend menu bounds {bounds.left} {bounds.top} {bounds.right} {bounds.bottom}");
#endif
                        observingMenu = true;
                        try
                        {
                            window.SendEvent(new Event { type = EventType.MouseDown, mousePosition = root, button = 1, clickCount = 1 });
                        }
                        finally { observingMenu = false; }
                        if (wrap == null) throw new Exception("Root menu was missing Add Root Tree");
                        wrap();
                        return;
                    default:
                        if (!(tree.children.Single().motion is BlendTree inner) || inner.children.Length != 5)
                            throw new Exception("Root menu did not wrap all children");
                        Undo.PerformUndo();
                        if (tree.children.Length != 5) throw new Exception("Root menu Undo failed");
                        Debug.Log("Blend Tree context menu and Add Root Tree passed");
                        EditorApplication.update -= Tick;
                        window.Close();
                        AssetDatabase.DeleteAsset(path);
                        Debug.Log("Blend Tree node drops, exported defaults and Undo passed");
                        EditorApplication.Exit(0);
                        break;
                }
            }
            catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }
    }
}
