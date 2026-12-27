// Disposable project only. A real Hierarchy drag must supply all events and object references.
using System;
using System.Linq;
using HarmonyLib;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public static class HierarchyDropProbe
{
    const string Id = "tests.hierarchy.animation.drop";
    static EditorWindow hierarchy;
    static AnimationWindow animation;
    static GameObject root, hat;
    static AnimationClip clip;
    static string clipPath, controllerPath;
    static Vector2 source, target;
    static float sourceScale, targetScale;
    public enum Layout { Left, Primary, Docked }
    static Layout layout;
    static bool add, ready, started, updated, performed, undo;
    static double start, next;
    static Action<int> complete;
    static UnityEngine.Object[] prior;

    public static void Start(bool addCurve, Action<int> done, Layout placement = Layout.Left)
    {
        complete = done;
        prior = Selection.objects;
        add = addCurve;
        layout = placement;
        ready = started = updated = performed = undo = false;
        source = target = default;
        clipPath = AssetDatabase.GenerateUniqueAssetPath("Assets/HierarchyDrop.anim");
        controllerPath = AssetDatabase.GenerateUniqueAssetPath("Assets/HierarchyDrop.controller");
        try
        {
            clip = new AnimationClip { frameRate = 30 };
            AssetDatabase.CreateAsset(clip, clipPath);
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("", typeof(GameObject), "m_IsActive"),
                AnimationCurve.Constant(0, 1, 1));
            var controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            controller.layers[0].stateMachine.AddState("Clip").motion = clip;
            root = new GameObject("Native drop fixture");
            root.AddComponent<Animator>().runtimeAnimatorController = controller;
            hat = new GameObject("Hat");
            hat.transform.SetParent(root.transform, false);
            Selection.activeGameObject = hat;
            var harmony = new Harmony(Id);
            var gui = typeof(AnimationWindow).Assembly.GetType("UnityEditorInternal.AnimationWindowHierarchyGUI", true);
            harmony.Patch(AccessTools.Method(typeof(DragAndDrop), "StartDrag"),
                prefix: new HarmonyMethod(typeof(HierarchyDropProbe), nameof(ObserveStart)));
            harmony.Patch(AccessTools.Method(gui, add ? "DoAddCurveButton" : "DoNodeGUI"),
                prefix: new HarmonyMethod(typeof(HierarchyDropProbe), add ? nameof(ObserveAdd) : nameof(ObserveRow)) { priority = Priority.First });
            EditorApplication.hierarchyWindowItemOnGUI += ObserveSource;
            hierarchy = (EditorWindow)ScriptableObject.CreateInstance(
                typeof(AnimationWindow).Assembly.GetType("UnityEditor.SceneHierarchyWindow", true));
            hierarchy.ShowUtility();
            if (layout == Layout.Docked)
            {
                animation = EditorWindow.CreateWindow<AnimationWindow>("Animation", typeof(SceneView));
                if (!animation.docked) throw new Exception("No Scene tab available for the docked drag");
            }
            else
            {
                animation = ScriptableObject.CreateInstance<AnimationWindow>();
                animation.ShowUtility();
            }
            Place();
            start = EditorApplication.timeSinceStartup;
            next = start + 1;
            EditorApplication.update += Tick;
        }
        catch (Exception e) { Finish(e); }
    }

    static void Place()
    {
        // For a docked target, keep the source clear of the tab by using the other display.
        bool left = layout == Layout.Docked ? animation.position.center.x >= 0 : layout == Layout.Left;
        hierarchy.position = left ? new Rect(-2420, 820, 350, 520) : new Rect(80, 220, 350, 520);
        if (layout != Layout.Docked)
            animation.position = left ? new Rect(-2020, 820, 900, 520) : new Rect(480, 220, 900, 520);
        source = target = default;
        hierarchy.Repaint();
        animation.Repaint();
    }

    static void ObserveSource(int id, Rect rect)
    {
        if (!hat || id != hat.GetInstanceID() || Event.current.type != EventType.Repaint) return;
        var center = GUIUtility.GUIToScreenPoint(rect.center);
        if (!hierarchy.position.Contains(center)) return;
        sourceScale = EditorGUIUtility.pixelsPerPoint;
        source = center * sourceScale;
    }

    static void ObserveStart()
    {
        if (!ready || DragAndDrop.objectReferences.Length != 1 || DragAndDrop.objectReferences[0] != hat) return;
        updated = false;
        started = true;
        Debug.Log("Hierarchy started native Hat drag");
    }

    static void ObserveAdd(object __instance, Rect __0) =>
        ObserveTarget(__instance, new Rect(0, __0.yMax - 6, __0.width, 14));

    static void ObserveRow(object __instance, Rect __0, object __1)
    {
        var curves = AccessTools.Field(__1.GetType(), "curves")?.GetValue(__1) as Array;
        if (curves?.Length == 1 && AccessTools.Field(__1.GetType(), "binding")?.GetValue(__1) is EditorCurveBinding)
            ObserveTarget(__instance, __0);
    }

    static void ObserveTarget(object hierarchyGui, Rect rect)
    {
        if (!animation || !ReferenceEquals(AccessTools.Property(hierarchyGui.GetType(), "state").GetValue(hierarchyGui),
            AccessTools.Property(typeof(AnimationWindow), "state").GetValue(animation))) return;
        var center = GUIUtility.GUIToScreenPoint(rect.center);
        if (!animation.position.Contains(center)) return;
        var e = Event.current;
        if (e.type == EventType.Repaint)
        {
            targetScale = EditorGUIUtility.pixelsPerPoint;
            target = center * targetScale;
        }
        if (!started || performed || !rect.Contains(e.mousePosition) || DragAndDrop.objectReferences.Length != 1 || DragAndDrop.objectReferences[0] != hat) return;
        if (e.type == EventType.DragUpdated) updated = true;
        if (e.type == EventType.DragPerform && updated)
        {
            var drop = GUIUtility.GUIToScreenPoint(e.mousePosition) * EditorGUIUtility.pixelsPerPoint;
            Debug.Log($"Animation received native Hat drag update and perform at {drop.x:F0} {drop.y:F0}");
            performed = true;
            next = EditorApplication.timeSinceStartup + .5;
        }
    }

    static bool Matches(EditorCurveBinding binding, string path, float end)
    {
        if (binding.type != typeof(GameObject) || binding.path != path || binding.propertyName != "m_IsActive") return false;
        var keys = AnimationUtility.GetEditorCurve(clip, binding).keys;
        return keys.Length == 2 && keys[0].time == 0 && Mathf.Approximately(keys[1].time, end) &&
               keys.All(key => key.value == 1);
    }

    static void Tick()
    {
        try
        {
            double now = EditorApplication.timeSinceStartup;
            if (now - start > 75) throw new Exception($"Native drag timed out: {source} to {target}, {started}/{updated}/{performed}");
            if (now < next) return;
            if (!ready)
            {
                if (animation.docked != (layout == Layout.Docked)) throw new Exception("Animation layout changed");
                bool targetLeft = animation.position.center.x < 0, sourceLeft = hierarchy.position.center.x < 0;
                if (layout == Layout.Docked ? targetLeft == sourceLeft :
                    targetLeft != (layout == Layout.Left) || sourceLeft != targetLeft) Place();
                if (source == default || target == default || animation.animationClip != clip)
                {
                    Selection.activeGameObject = hat;
                    AccessTools.Method(hierarchy.GetType(), "FrameObject", new[] { typeof(int), typeof(bool) })
                        ?.Invoke(hierarchy, new object[] { hat.GetInstanceID(), false });
                    animation.animationClip = clip;
                    hierarchy.Repaint();
                    animation.Repaint();
                    next = now + .5;
                    return;
                }
                ready = true;
                Debug.Log(FormattableString.Invariant($"Native drag layout {layout} docked={animation.docked} sourceScale={sourceScale:F2} targetScale={targetScale:F2}"));
                Debug.Log($"Native drag ready {source.x:F0} {source.y:F0} {target.x:F0} {target.y:F0} add={add}");
                return;
            }
            if (!performed) return;
            var bindings = AnimationUtility.GetCurveBindings(clip);
            if (undo)
            {
                if (bindings.Length != 1 || !Matches(bindings.Single(), "", 1))
                    throw new Exception("Undo did not restore original active curve");
                Finish(null);
                return;
            }
            if (bindings.Length != (add ? 2 : 1) || !bindings.Any(b => Matches(b, "Hat", add ? 1f / 30 : 1)) ||
                (add && !bindings.Any(b => Matches(b, "", 1))))
                throw new Exception("Unexpected curves after native drop");
            Undo.PerformUndo();
            undo = true;
            next = now + .5;
        }
        catch (Exception e) { Finish(e); }
    }

    static void Finish(Exception error)
    {
        EditorApplication.update -= Tick;
        EditorApplication.hierarchyWindowItemOnGUI -= ObserveSource;
        new Harmony(Id).UnpatchAll(Id);
        if (animation) animation.Close();
        if (hierarchy) hierarchy.Close();
        if (root) UnityEngine.Object.DestroyImmediate(root);
        Selection.objects = prior;
        AssetDatabase.DeleteAsset(controllerPath);
        AssetDatabase.DeleteAsset(clipPath);
        if (error != null) Debug.LogException(error);
        else Debug.Log($"Native Hierarchy to Animation {(add ? "add" : "retarget")} and Undo passed");
        complete(error == null ? 0 : 1);
    }
}
