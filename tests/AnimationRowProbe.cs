using System;
using System.Linq;
using System.Collections;
using HarmonyLib;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace DreadScripts.ControllerEditor
{
    public static class AnimationRowProbe
    {
        private static AnimationWindow window;
        private static GameObject root, child;
        private static AnimationClip clip;
        private static Vector2 point, correction, dropPoint;
        private static int step;
        private static float rowScale;
        private static Rect floatingBounds;
        private static bool native, waitingForMenu;
        private static double next;
        private static string controllerPath, clipPath;
        private static GenericMenu.MenuFunction property, type;
        private static bool capturing;
        private static bool awaitingDrop;
        private static double sent;

        private static Action<int> complete;
        public static void Run() => Start(false, EditorApplication.Exit);
        public static void RunDocked() => Start(true, EditorApplication.Exit);

        public static void Start(bool docked, Action<int> onComplete, bool secondary = false, bool nativeMenus = false)
        {
            waitingForMenu = false;
            native = nativeMenus;
            complete = onComplete;
            step = 0;
            correction = point = dropPoint = default;
            property = type = null;
            capturing = false;
            awaitingDrop = false;
            clipPath = AssetDatabase.GenerateUniqueAssetPath("Assets/RowGestures.anim");
            controllerPath = AssetDatabase.GenerateUniqueAssetPath("Assets/RowGestures.controller");
            clip = new AnimationClip();
            AssetDatabase.CreateAsset(clip, clipPath);
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("", typeof(GameObject), "m_IsActive"),
                AnimationCurve.Constant(0, 1, 1));
            var controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            controller.layers[0].stateMachine.AddState("Clip").motion = clip;
            root = new GameObject("Row fixture");
            root.AddComponent<Animator>().runtimeAnimatorController = controller;
            child = new GameObject("Hat");
            child.transform.SetParent(root.transform);
            child.AddComponent<MeshRenderer>();
            Selection.activeGameObject = root;
            var harmony = new Harmony("tests.animation.rows");
            var hierarchy = typeof(AnimationWindow).Assembly.GetType("UnityEditorInternal.AnimationWindowHierarchyGUI");
            harmony.Patch(AccessTools.Method(hierarchy, "DoAddCurveButton"),
                postfix: new HarmonyMethod(typeof(AnimationRowProbe), nameof(MeasureDrop)));
            harmony.Patch(AccessTools.Method(hierarchy, "DoNodeGUI"), postfix: new HarmonyMethod(typeof(AnimationRowProbe), nameof(Measure)));
            harmony.Patch(AccessTools.Method(typeof(GenericMenu), "ShowAsContext"), prefix: new HarmonyMethod(typeof(AnimationRowProbe), nameof(Capture)));
            if (docked)
            {
                foreach (var existing in Resources.FindObjectsOfTypeAll<AnimationWindow>()) existing.Close();
                window = EditorWindow.GetWindow<AnimationWindow>("Animation", true, typeof(SceneView));
                if (!window.docked) throw new Exception("Animation failed to dock beside Scene");
                Debug.Log("Animation docked beside Scene " + window.position);
            }
            else
            {
                window = EditorWindow.GetWindow<AnimationWindow>();
                floatingBounds = new Rect(secondary ? -2400 : 310, secondary ? 880 : 220, 900, 510);
                window.position = floatingBounds;
            }
            window.Focus();
            next = EditorApplication.timeSinceStartup + 3;
            EditorApplication.update += Tick;
        }

        private static void MeasureDrop(Rect __0)
        {
            if (Event.current.type != EventType.Repaint || !window) return;
            dropPoint = GUIUtility.GUIToScreenPoint(new Vector2(__0.center.x, __0.yMax + 1)) - window.position.position;
        }

        private static void Measure(Rect __0, object __1)
        {
            if (Event.current.rawType == EventType.MouseMove && step == 2)
                correction = __0.center - Event.current.mousePosition;
            if (Event.current.rawType == EventType.DragPerform)
                Debug.Log($"Row input {Event.current.type} {Event.current.mousePosition} rect={__0}");
            if (Event.current.type != EventType.Repaint || !window) return;
            var curves = AccessTools.Field(__1.GetType(), "curves")?.GetValue(__1) as Array;
            if (curves?.Length != 1) return;
            rowScale = EditorGUIUtility.pixelsPerPoint;
            point = GUIUtility.GUIToScreenPoint(__0.center) - window.position.position;
        }

        private static bool Capture(GenericMenu __instance)
        {
            if (!capturing) return true;
            var anchor = GUIUtility.GUIToScreenPoint(Event.current.mousePosition);
            Debug.Log($"Animation menu at {anchor} owner={window.position} scale={rowScale:F2}");
            var items = (IEnumerable)AccessTools.Field(typeof(GenericMenu), "m_MenuItems").GetValue(__instance);
            foreach (object row in items)
            {
                var label = (GUIContent)AccessTools.Field(row.GetType(), "content").GetValue(row);
                var action = (GenericMenu.MenuFunction)AccessTools.Field(row.GetType(), "func").GetValue(row);
                if (label.text == "Set Property Name") property = action;
                if (label.text == "Set Type") type = action;
            }
#if UNITY_EDITOR_WIN
            if (native && property != null && type != null)
            {
                // Limit keyboard selection to this one known, non-destructive command.
                var list = (IList)items;
                string command = (step == 5 || step == 10) ? "Set Type" : "Set Property Name";
                var callback = (step == 5 || step == 10) ? type : property;
                list.Clear();
                waitingForMenu = true;
                sent = EditorApplication.timeSinceStartup;
                __instance.AddItem(new GUIContent(command), false, () =>
                {
                    waitingForMenu = false;
                    Debug.Log($"Animation selected {command} scale={EditorGUIUtility.pixelsPerPoint:F2}");
                    callback();
                    next = EditorApplication.timeSinceStartup + 1.2;
                });
                NativeMenuObserver.Begin(acceptSingleItem: true);
                return true;
            }
#endif
            return false;
        }

        private static void Context()
        {
            capturing = true;
            try { window.SendEvent(new Event { type = EventType.ContextClick, mousePosition = point + correction, button = 1 }); }
            finally { capturing = false; }
        }

        private static void ReadMenu()
        {
#if UNITY_EDITOR_WIN
            if (native)
            {
                var active = NativeMenuObserver.ActiveBounds();
                Debug.Log($"Animation active {active.left} {active.top} {active.right} {active.bottom} {EditorWindow.focusedWindow}");
                var bounds = NativeMenuObserver.Read();
                Debug.Log($"Animation native menu {bounds.left} {bounds.top} {bounds.right} {bounds.bottom}");
            }
#endif
        }

        private static void AfterDrop()
        {
            awaitingDrop = false;
            Debug.Log($"Row callbacks processed after {EditorApplication.timeSinceStartup - sent:F3}s");
        }

        private static void AwaitDrop()
        {
            awaitingDrop = true;
            sent = EditorApplication.timeSinceStartup;
            EditorApplication.delayCall += AfterDrop;
            // SendEvent does not wake the player loop in an unfocused dock.
            EditorApplication.QueuePlayerLoopUpdate();
        }

        private static void Drop(GameObject target, bool preview)
        {
            DragAndDrop.PrepareStartDrag();
            DragAndDrop.objectReferences = new UnityEngine.Object[] { target };
            foreach (var kind in new[] { EventType.DragUpdated, EventType.DragPerform })
                window.SendEvent(new Event { type = kind, mousePosition = point + correction, shift = preview });
            Debug.Log($"Row drop point={point + correction}, correction={correction}, clip={window.animationClip}");
            AwaitDrop();
        }

        private static void Tick()
        {
            if (EditorApplication.timeSinceStartup < next) return;
            next = EditorApplication.timeSinceStartup + .8;
            try
            {
                if (waitingForMenu)
                {
                    if (EditorApplication.timeSinceStartup - sent > 8) throw new Exception("Native command never selected");
                    return;
                }
                if (awaitingDrop)
                {
                    EditorApplication.QueuePlayerLoopUpdate();
                    window.Repaint();
                    if (EditorApplication.timeSinceStartup - sent > 15) throw new Exception("Row callbacks never processed");
                    return;
                }
                var bindings = AnimationUtility.GetCurveBindings(clip);
                if (step == 16)
                {
                    var added = bindings.Single(b => b.path == "Hat" && b.propertyName == "m_IsActive");
                    if (bindings.Length != 2 || AnimationUtility.GetEditorCurve(clip, added).length != 2)
                        throw new Exception("Active drop did not add the two keys");
                    Undo.PerformUndo();
                    step++;
                    return;
                }
                var binding = bindings.Single();
                Debug.Log($"Row step {step} at {point} binding={binding.path}");
                switch (step++)
                {
                    case 0:
                        // Windows can apply a delayed DPI resize after moving a floating tab.
                        if (!window.docked) window.position = floatingBounds;
                        Selection.activeGameObject = root;
                        window.Focus();
                        window.animationClip = clip;
                        window.Repaint();
                        next = EditorApplication.timeSinceStartup + 3;
                        return;
                    case 1:
                        if (point == Vector2.zero) throw new Exception("Missing Animation row");
                        Debug.Log($"Animation row layout {window.position} scale={rowScale:F2}");
                        window.SendEvent(new Event { type = EventType.MouseMove, mousePosition = point });
                        Drop(child, false);
                        return;
                    case 2:
                        if (binding.path != "Hat") throw new Exception("Row drop did not retarget");
                        Context();
                        if (property == null || type == null) throw new Exception("Row menu incomplete");
                        if (!native) property();
                        return;
                    case 3:
                        ReadMenu();
                        if (!(EditorWindow.focusedWindow is PopupWindow names)) throw new Exception("No property picker");
                        Debug.Log("Property picker " + names.position);
                        names.Close();
                        window.Focus();
                        return;
                    case 4: if (native) Context(); else type(); return;
                    case 5:
                        ReadMenu();
                        if (!(EditorWindow.focusedWindow is PopupWindow types)) throw new Exception("No type picker");
                        Debug.Log("Type picker " + types.position);
                        var picker = AccessTools.Field(typeof(PopupWindow), "m_WindowContent").GetValue(types) as SearchablePickerPopup<string>;
                        var index = Array.FindIndex(picker.entries, item => item.value == typeof(MeshRenderer).FullName);
                        if (index < 0) throw new Exception("No renderer choice on Hat");
                        var rects = (Rect[])AccessTools.Field(picker.GetType(), "entryRects").GetValue(picker);
                        foreach (var kind in new[] { EventType.MouseDown, EventType.MouseUp })
                            types.SendEvent(new Event { type = kind, mousePosition = rects[index].center, button = 0, clickCount = 1 });
                        return;
                    case 6:
                        if (binding.type != typeof(MeshRenderer) || binding.propertyName != "m_Enabled" ||
                            AnimationUtility.GetEditorCurve(clip, binding).Evaluate(0) != 1)
                            throw new Exception("Type picker lost the toggle or its keys");
                        Undo.PerformUndo();
                        window.Focus();
                        return;
                    case 7:
                        if (binding.type != typeof(GameObject) || binding.propertyName != "m_IsActive")
                            throw new Exception("Type picker Undo failed");
                        Debug.Log("Animation row type change and Undo passed");
                        Drop(root, true);
                        return;
                    case 8:
                        var preview = Resources.FindObjectsOfTypeAll<ClipBindingEditor>().Single();
                        if (binding.path != "Hat" || (string)AccessTools.Field(typeof(ClipBindingEditor),"path").GetValue(preview) != "")
                            throw new Exception("Preview changed the clip or targeted the wrong root");
                        preview.Close();
                        child.name = "Temporarily missing";
                        window.Focus();
                        return;
                    case 9:
                        if (native) Context(); else type();
                        return;
                    case 10:
                        ReadMenu();
                        var detached = EditorWindow.focusedWindow as PopupWindow;
                        if (!detached) throw new Exception("Missing detached type picker");
                        foreach (char c in "UnityEngine.MeshRenderer")
                            detached.SendEvent(new Event { type = EventType.KeyDown, character = c });
                        detached.Repaint();
                        return;
                    case 11:
                        var filtered = EditorWindow.focusedWindow as PopupWindow;
                        var results = (SearchablePickerPopup<string>)AccessTools.Field(typeof(PopupWindow), "m_WindowContent").GetValue(filtered);
                        var visible = results.entries.Where(entry => entry.isVisible).ToArray();
                        if (results.entries.Length < 20 || visible.Length != 1 || visible[0].value != typeof(MeshRenderer).FullName)
                            throw new Exception($"Detached type search returned {visible.Length} of {results.entries.Length}");
                        var hits = (Rect[])AccessTools.Field(results.GetType(), "entryRects").GetValue(results);
                        foreach (var kind in new[] { EventType.MouseDown, EventType.MouseUp })
                            filtered.SendEvent(new Event { type = kind, mousePosition = hits[Array.IndexOf(results.entries, visible[0])].center, button = 0, clickCount = 1 });
                        return;
                    case 12:
                        if (binding.path != "Hat" || binding.type != typeof(MeshRenderer) || binding.propertyName != "m_Enabled" ||
                            AnimationUtility.GetEditorCurve(clip, binding).Evaluate(0) != 1)
                            throw new Exception("Missing target type change failed");
                        Debug.Log("Unresolved target search and type change passed");
                        child.name = "Hat";
                        UnityEngine.Object.DestroyImmediate(child.GetComponent<MeshRenderer>());
                        window.Focus();
                        window.Repaint();
                        return;
                    case 13:
                        property = null;
                        Context();
                        if (property == null) throw new Exception("Missing property command on unresolved component");
                        if (!native) property();
                        return;
                    case 14:
                        ReadMenu();
                        var props = EditorWindow.focusedWindow as PopupWindow;
                        var options = (SearchablePickerPopup<string>)AccessTools.Field(typeof(PopupWindow), "m_WindowContent").GetValue(props);
                        Debug.Log("Removed component choices: " + string.Join(",", options.entries.Select(entry => entry.value)));
                        int shadowIndex = Array.FindIndex(options.entries, entry => entry.value == "m_ReceiveShadows");
                        if (shadowIndex < 0) throw new Exception("Missing renderer properties after component removal");
                        var propertyRects = (Rect[])AccessTools.Field(options.GetType(), "entryRects").GetValue(options);
                        foreach (var kind in new[] { EventType.MouseDown, EventType.MouseUp })
                            props.SendEvent(new Event { type = kind, mousePosition = propertyRects[shadowIndex].center, button = 0, clickCount = 1 });
                        return;
                    default:
                        if (binding.path != "Hat" || binding.type != typeof(MeshRenderer) || binding.propertyName != "m_ReceiveShadows" ||
                            AnimationUtility.GetEditorCurve(clip, binding).Evaluate(0) != 1 || child.GetComponent<MeshRenderer>())
                            throw new Exception($"Step {step} unexpected binding {binding.path}/{binding.type}/{binding.propertyName}");
                        if (step == 16)
                        {
                            Debug.Log("Removed component property discovery passed");
                            window.Focus();
                            if (dropPoint == Vector2.zero) throw new Exception("No Add Property row");
                            DragAndDrop.PrepareStartDrag();
                            DragAndDrop.objectReferences = new UnityEngine.Object[] { child };
                            foreach (var kind in new[] { EventType.DragUpdated, EventType.DragPerform })
                                window.SendEvent(new Event { type = kind, mousePosition = dropPoint + correction });
                            AwaitDrop();
                            return;
                        }
                        Debug.Log("Active drop below Add Property and Undo passed");
                        Stop();
                        Debug.Log("Animation row drop, property picker, type picker and Shift preview passed");
                        complete(0);
                        break;
                }
            }
            catch (Exception error) { Stop(); Debug.LogException(error); complete(1); }
        }

        static void Stop()
        {
            EditorApplication.update -= Tick;
            EditorApplication.delayCall -= AfterDrop;
            new Harmony("tests.animation.rows").UnpatchAll("tests.animation.rows");
            if (window) window.Close();
            if (root) UnityEngine.Object.DestroyImmediate(root);
            AssetDatabase.DeleteAsset(controllerPath);
            AssetDatabase.DeleteAsset(clipPath);
        }
    }
}
