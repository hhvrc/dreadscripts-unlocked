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
        private static Rect floatingBounds, expectedActivator;
        private static bool native, waitingForMenu;
        private static bool measureFullMenu;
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
            measureFullMenu = nativeMenus;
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
            harmony.Patch(AccessTools.Method(hierarchy, "DoNodeGUI"),
                prefix: new HarmonyMethod(typeof(AnimationRowProbe), nameof(MeasureActivator)),
                postfix: new HarmonyMethod(typeof(AnimationRowProbe), nameof(Measure)));
            harmony.Patch(AccessTools.Method(typeof(GenericMenu), "ShowAsContext"), prefix: new HarmonyMethod(typeof(AnimationRowProbe), nameof(Capture)));
            if (docked)
            {
                window = EditorWindow.CreateWindow<AnimationWindow>("Animation", typeof(SceneView));
                if (!window.docked) throw new Exception("Animation failed to dock beside Scene");
                Debug.Log("Animation docked beside Scene " + window.position);
            }
            else
            {
                window = EditorWindow.CreateWindow<AnimationWindow>();
                floatingBounds = new Rect(secondary ? -2400 : 310, secondary ? 880 : 220, 900, 510);
                window.position = floatingBounds;
            }
            window.Focus();
            next = EditorApplication.timeSinceStartup + 3;
            EditorApplication.update += Tick;
        }

        private static bool OwnsHierarchy(object hierarchy) => window && ReferenceEquals(
            AccessTools.Property(hierarchy.GetType(), "state").GetValue(hierarchy),
            AccessTools.Property(typeof(AnimationWindow), "state").GetValue(window));

        private static void MeasureDrop(object __instance, Rect __0)
        {
            if (Event.current.type != EventType.Repaint || !OwnsHierarchy(__instance)) return;
            dropPoint = GUIUtility.GUIToScreenPoint(new Vector2(__0.width / 2, __0.yMax + 1)) - window.position.position;
        }

        private static void MeasureActivator(object __instance, Rect __0)
        {
            var e = Event.current;
            if (!capturing || e.type != EventType.ContextClick || !__0.Contains(e.mousePosition) ||
                !OwnsHierarchy(__instance)) return;
            var row = GUIUtility.GUIToScreenRect(__0);
            if (native && !measureFullMenu)
                Debug.Log(FormattableString.Invariant($"Animation clicked row {row.xMin:F3} {row.yMin:F3} {row.width:F3} {row.height:F3}"));
            var origin = GUIUtility.GUIToScreenPoint(new Vector2(__0.x + e.mousePosition.x, __0.y + 60f));
            expectedActivator = new Rect(origin, __0.size);
        }

        private static void CheckActivator(PopupWindow popup, string command)
        {
            var actual = (Rect)AccessTools.Field(typeof(PopupWindow), "m_ActivatorRect").GetValue(popup);
            if (expectedActivator.width <= 0 || Vector2.Distance(actual.position, expectedActivator.position) > 1 ||
                Vector2.Distance(actual.size, expectedActivator.size) > 1)
                throw new Exception($"{command} activator {actual} expected {expectedActivator}");
            Debug.Log($"{command} picker matched the clicked Animation row");
        }

        private static void Measure(object __instance, Rect __0, object __1)
        {
            if (!OwnsHierarchy(__instance) ||
                !(AccessTools.Field(__1.GetType(), "binding")?.GetValue(__1) is EditorCurveBinding)) return;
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
            string labelPrefix = measureFullMenu ? "Animation full menu" : "Animation menu";
            Debug.Log($"{labelPrefix} at {anchor} owner={window.position} scale={rowScale:F2}");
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
                if (measureFullMenu)
                {
                    var labels = items.Cast<object>().Select(row =>
                        ((GUIContent)AccessTools.Field(row.GetType(), "content").GetValue(row))?.text ?? "");
                    Debug.Log("Animation full entries " + string.Join("|", labels));
                    NativeMenuObserver.Begin();
                    return true;
                }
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
                    next = EditorApplication.timeSinceStartup;
                });
                NativeMenuObserver.Begin(acceptSingleItem: true);
                return true;
            }
#endif
            return false;
        }

        private static void Context()
        {
            property = type = null;
            expectedActivator = default;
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

        private static void Drop(GameObject target, bool preview)
        {
            DragAndDrop.PrepareStartDrag();
            DragAndDrop.objectReferences = preview ? new UnityEngine.Object[] { target } :
                new UnityEngine.Object[] { clip, target, root };
            foreach (var kind in new[] { EventType.DragUpdated, EventType.DragPerform })
                window.SendEvent(new Event { type = kind, mousePosition = point + correction, shift = preview });
            Debug.Log($"Row drop point={point + correction}, correction={correction}, clip={window.animationClip}");
            awaitingDrop = true;
            sent = EditorApplication.timeSinceStartup;
        }

        private static void Tick()
        {
            bool openingPicker = step == 3 || step == 5 || step == 10 || step == 14;
            if (!openingPicker && EditorApplication.timeSinceStartup < next) return;
            try
            {
                if (waitingForMenu)
                {
                    if (EditorApplication.timeSinceStartup - sent > 8) throw new Exception("Native command never selected");
                    return;
                }
                if (openingPicker)
                {
                    var popup = EditorWindow.focusedWindow as PopupWindow;
                    var content = popup ? AccessTools.Field(typeof(PopupWindow), "m_WindowContent").GetValue(popup)
                        as SearchablePickerPopup<string> : null;
                    if (content == null || (bool)AccessTools.Field(content.GetType(), "isFirstFrame").GetValue(content) ||
                        AccessTools.Field(content.GetType(), "sourceAnchor").GetValue(content) != null)
                    {
                        if (EditorApplication.timeSinceStartup > next + 4)
                            throw new Exception($"Picker did not finish layout at step {step}");
                        return;
                    }
                }
                next = EditorApplication.timeSinceStartup + .8;
                if (awaitingDrop)
                {
                    bool completed = step == 2
                        ? AnimationUtility.GetCurveBindings(clip).Any(b => b.path == "Hat")
                        : Resources.FindObjectsOfTypeAll<ClipBindingEditor>().Length != 0;
                    if (!completed)
                    {
                        if (EditorApplication.timeSinceStartup - sent > 15)
                            throw new Exception($"Row drop did not produce the expected result at step {step}");
                        window.Repaint();
                        return;
                    }
                    awaitingDrop = false;
                    Debug.Log($"Row drop observed at step {step}");
                }
                var bindings = AnimationUtility.GetCurveBindings(clip);
                if (step == 16)
                {
                    if (bindings.Length != 3) throw new Exception("Expected the edited property and two active curves");
                    foreach (string path in new[] { "", "Hat" })
                    {
                        var added = bindings.Single(b => b.path == path && b.type == typeof(GameObject) && b.propertyName == "m_IsActive");
                        var keys = AnimationUtility.GetEditorCurve(clip, added).keys;
                        if (keys.Length != 2 || keys[0].time != 0 || !Mathf.Approximately(keys[1].time, 1f / clip.frameRate) ||
                            keys[0].value != 1 || keys[1].value != 1)
                            throw new Exception("Wrong active curve keys for " + path);
                    }
                    Undo.PerformUndo();
                    step++;
                    return;
                }
                var binding = bindings.Single();
#if UNITY_EDITOR_WIN
                if (native && step == 2)
                {
                    if (measureFullMenu)
                    {
                        Context();
                        if (property == null || type == null) throw new Exception("Full row menu incomplete");
                        measureFullMenu = false;
                        return;
                    }
                    var bounds = NativeMenuObserver.Read();
                    Debug.Log($"Animation full bounds {bounds.left} {bounds.top} {bounds.right} {bounds.bottom}");
                }
#endif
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
                        Debug.Log("Mixed row drag selected the first GameObject");
                        Context();
                        if (property == null || type == null) throw new Exception("Row menu incomplete");
                        if (!native) property();
                        return;
                    case 3:
                        ReadMenu();
                        if (!(EditorWindow.focusedWindow is PopupWindow names)) throw new Exception("No property picker");
                        CheckActivator(names, "Property");
                        Debug.Log("Property picker " + names.position);
                        names.Close();
                        window.Focus();
                        return;
                    case 4: if (native) Context(); else type(); return;
                    case 5:
                        ReadMenu();
                        if (!(EditorWindow.focusedWindow is PopupWindow types)) throw new Exception("No type picker");
                        CheckActivator(types, "Type");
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
                        var sourceDisplay = UnityEditorInternal.InternalEditorUtility.GetBoundsOfDesktopAtPoint(window.position.position + point);
                        if (!sourceDisplay.Contains(preview.position.center))
                            throw new Exception($"Shift preview left the Animation display: {preview.position}");
                        Debug.Log($"Shift preview on source display {preview.position}");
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
                        CheckActivator(detached, "Detached type");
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
                        if (!props) throw new Exception("Missing detached property picker");
                        CheckActivator(props, "Detached property");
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
                            DragAndDrop.objectReferences = new UnityEngine.Object[] { clip, child, root };
                            foreach (var kind in new[] { EventType.DragUpdated, EventType.DragPerform })
                                window.SendEvent(new Event { type = kind, mousePosition = dropPoint + correction });
                            // AddActiveCurves runs during DragPerform. No delayed row edit is queued.
                            if (!AnimationUtility.GetCurveBindings(clip).Any(b => b.path == "Hat" && b.propertyName == "m_IsActive"))
                                throw new Exception("Add Property did not create the active curve during DragPerform");
                            Debug.Log("Active drop applied during DragPerform");
                            return;
                        }
                        Debug.Log("Mixed Add Property drop added two active curves and one Undo restored the edited binding");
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
            new Harmony("tests.animation.rows").UnpatchAll("tests.animation.rows");
            if (window) window.Close();
            if (root) UnityEngine.Object.DestroyImmediate(root);
            AssetDatabase.DeleteAsset(controllerPath);
            AssetDatabase.DeleteAsset(clipPath);
        }
    }
}
