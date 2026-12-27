using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using VRC.SDK3.Dynamics.PhysBone.Components;
using DreadScripts.Common;

namespace DreadScripts.ADOverhaul
{
    public static class SceneOverlayProbe
    {
        static SceneView view;
        static GameObject root;
        static double next;
        static int step, resizeStep;
        static float originalTitleX;
        static int anchor, other;
        static bool ignored, hints, gizmos, selector, details;
        static readonly PositionFlag[] anchors = { PositionFlag.BottomLeft, PositionFlag.BottomRight,
            PositionFlag.TopLeft, PositionFlag.TopRight, PositionFlag.Bottom, PositionFlag.Top,
            PositionFlag.Left, PositionFlag.Middle, PositionFlag.Right };

        private static Action<int> complete;
        public static void Run() => Start(false, EditorApplication.Exit);
        public static void RunDocked() => Start(true, EditorApplication.Exit);

        public static void Start(bool docked, Action<int> onComplete, bool compact = false)
        {
            complete = onComplete;
            step = resizeStep = 0;
            var settings = ADOSettings.instance;
            anchor = settings.toolSelectionOverlayAlignment.IntValue;
            other = settings.toolOverlayAlignment.IntValue;
            ignored = settings.ignoreSceneClicks;
            hints = settings.onSceneTooltip;
            selector = settings.onSceneToolSelection;
            details = settings.onSceneEditingOverlay;
            root = new GameObject("Overlay test");
            root.AddComponent<VRCPhysBone>();
            new GameObject("Tip").transform.SetParent(root.transform);
            Selection.activeGameObject = root;
            view = docked ? EditorWindow.GetWindow<SceneView>() : ScriptableObject.CreateInstance<SceneView>();
            if (docked && !view.docked) throw new Exception("Expected docked Scene view");
            if (!docked)
            {
                view.ShowUtility();
                view.position = compact ? new Rect(150, 150, 420, 330) : new Rect(150, 150, 700, 600);
            }
            gizmos = view.drawGizmos;
            settings.onSceneTooltip.value = true;
            settings.onSceneToolSelection.value = true;
            settings.onSceneEditingOverlay.value = true;
            view.drawGizmos = true;
            view.Focus();
            next = EditorApplication.timeSinceStartup + 2;
            EditorApplication.update += Tick;
        }

        internal static void Debugger(string method, params object[] args)
        {
            typeof(EditorWindow).Assembly.GetType("UnityEditor.GUIViewDebuggerHelper")
                .GetMethod(method, BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, args);
        }

        static Rect[] FindAll(string label)
        {
            var type = typeof(EditorWindow).Assembly.GetType("UnityEditor.IMGUIDrawInstruction");
            var rows = (IList)Activator.CreateInstance(typeof(System.Collections.Generic.List<>).MakeGenericType(type));
            Debugger("GetDrawInstructions", rows);
            return rows.Cast<object>().Where(r => type.GetField("usedGUIContent").GetValue(r) is GUIContent c &&
                (c.text == label || c.tooltip == label)).Select(r => (Rect)type.GetField("rect").GetValue(r)).Distinct().ToArray();
        }

        internal static Rect Find(string label, bool visible = true)
        {
            var matches = FindAll(label);
            if (!visible && matches.Length == 0) return default;
            if (!visible) throw new Exception("Unexpected control " + label);
            if (matches.Length == 0) throw new Exception("Missing inspector control " + label);
            return matches[0];
        }

        static void CheckSettingsButtons(Rect[] titles, params Rect[] hints)
        {
            var gears = FindAll("Open ADO Settings");
            if (gears.Length != titles.Length) throw new Exception($"Expected {titles.Length} settings buttons, got {gears.Length}");
            var viewport = view.cameraViewport.size;
            foreach (var rect in gears.Concat(titles).Concat(hints))
                if (rect.width <= 0 || rect.height <= 0 || rect.xMin < 0 || rect.yMin < 0 ||
                    rect.xMax > viewport.x || rect.yMax > viewport.y)
                    throw new Exception("Clipped overlay control " + rect);
            foreach (var gear in gears)
                if (titles.Concat(hints).Any(rect => gear.Overlaps(rect)) ||
                    gears.Any(other => other != gear && gear.Overlaps(other)))
                    throw new Exception("Overlapping settings button " + gear);
            if (titles.Any(title => hints.Any(hint => title.Overlaps(hint))))
                throw new Exception("Overlapping overlay title and hint");
        }

        static void SelectTool(int mode) =>
            typeof(PhysBoneEditor).GetMethod("SelectSceneTool", BindingFlags.NonPublic | BindingFlags.Static)
                .Invoke(null, new object[] { mode });

        static void Click(Rect rect)
        {
            Debug.Log("Click " + rect);
            foreach (var kind in new[] { EventType.MouseDown, EventType.MouseUp })
                view.SendEvent(new Event { type = kind, mousePosition = rect.center + Vector2.up * (view.rootVisualElement.worldBound.y), button = 0, clickCount = 1 });
        }

        static void DragTitle(string title, Vector2 destination)
        {
            var offset = view.rootVisualElement.worldBound.position;
            var start = Find(title).center;
            view.SendEvent(new Event { type = EventType.MouseDown, button = 0, mousePosition = start + offset });
            view.SendEvent(new Event { type = EventType.MouseDrag, button = 0, mousePosition = destination + offset,
                delta = destination - start });
            view.SendEvent(new Event { type = EventType.MouseUp, button = 0, mousePosition = destination + offset });
        }

        static void Finish(int code)
        {
            EditorApplication.update -= Tick;
            Debugger("StopDebugging");
            var settings = ADOSettings.instance;
            settings.toolSelectionOverlayAlignment.IntValue = anchor;
            settings.toolOverlayAlignment.IntValue = other;
            settings.ignoreSceneClicks.value = ignored;
            settings.onSceneTooltip.value = hints;
            settings.onSceneToolSelection.value = selector;
            settings.onSceneEditingOverlay.value = details;
            view.drawGizmos = gizmos;
            PhysBoneEditor.ExitTool();
            if (!view.docked) view.Close();
            UnityEngine.Object.DestroyImmediate(root);
            complete(code);
        }

        static void Tick()
        {
            if (EditorApplication.timeSinceStartup < next) return;
            next = EditorApplication.timeSinceStartup + .5;
            var settings = ADOSettings.instance;
            try
            {
                if (step == 0)
                {
                    Debugger("DebugWindow", typeof(EditorWindow).GetField("m_Parent", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(view));
                    settings.toolSelectionOverlayAlignment.IntValue = (int)anchors[0];
                    settings.toolOverlayAlignment.IntValue = (int)PositionFlag.BottomRight;
                    Debug.Log($"Scene overlay ready {view.docked} view={view.position} scale={EditorGUIUtility.pixelsPerPoint}");
                    next += 2;
                    SelectTool(6);
                }
                else if (step <= anchors.Length)
                {
                    var title = Find("ADO Tool:");
                    var editing = Find("Editing:");
                    var hint = Find("Hold Alt to edit the curve");
                    Debug.Log($"Overlay {anchors[step-1]} title={title} hint={hint} view={view.position} camera={view.camera.pixelRect} scale={EditorGUIUtility.pixelsPerPoint}");
                    CheckSettingsButtons(new[] { title, editing }, hint);
                    if (step == 1 && resizeStep < 3)
                    {
                        var edge = new Vector2(resizeStep == 1 ? 294 : 254, title.center.y) +
                            view.rootVisualElement.worldBound.position;
                        if (resizeStep == 0) originalTitleX = title.x;
                        if (resizeStep == 1 && title.x < originalTitleX + 10) throw new Exception("Resize drag failed");
                        if (resizeStep == 2)
                        {
                            if (Mathf.Abs(title.x - originalTitleX) > 1) throw new Exception("Double-click reset failed");
                            Debug.Log("Scene tool resize and double-click reset passed");
                        }
                        else
                        {
                            view.SendEvent(new Event { type = EventType.MouseDown, button = 0,
                                mousePosition = edge, clickCount = resizeStep + 1 });
                            if (resizeStep == 0)
                            {
                                edge.x += 40;
                                view.SendEvent(new Event { type = EventType.MouseDrag, button = 0,
                                    mousePosition = edge, delta = new Vector2(40, 0) });
                            }
                            view.SendEvent(new Event { type = EventType.MouseUp, button = 0, mousePosition = edge });
                            resizeStep++;
                            view.Repaint();
                            return;
                        }
                    }
                    if (step < anchors.Length) settings.toolSelectionOverlayAlignment.IntValue = (int)anchors[step];
                    else Click(Find(ignored ? "Scene view clicks are ignored while editing." : "Scene view clicks are allowed while editing."));
                }
                else if (step == anchors.Length + 1)
                {
                    if (settings.ignoreSceneClicks.value == ignored) throw new Exception("Scene picking toggle failed");
                    DragTitle("ADO Tool:", view.cameraViewport.size * .2f);
                }
                else if (step == anchors.Length + 2)
                {
                    if (settings.toolSelectionOverlayAlignment.IntValue != (int)PositionFlag.TopLeft)
                        throw new Exception("Tool anchor drag failed");
                    DragTitle("Editing:", new Vector2(view.cameraViewport.width * .8f, view.cameraViewport.height * .2f));
                }
                else if (step == anchors.Length + 3)
                {
                    if (settings.toolOverlayAlignment.IntValue != (int)PositionFlag.TopRight)
                        throw new Exception("Detail anchor drag failed");
                    Debug.Log("Both scene titles dragged and released");
                    view.drawGizmos = false;
                }
                else if (step == anchors.Length + 4)
                {
                    Find("Gizmos Disabled");
                    Click(Find("Enable Gizmos"));
                }
                else if (step == anchors.Length + 5)
                {
                    if (!view.drawGizmos) throw new Exception("Enable Gizmos failed");
                    settings.onSceneTooltip.value = false;
                }
                else if (step == anchors.Length + 6)
                {
                    Find("Press Enter or Escape to exit", false);
                    CheckSettingsButtons(new[] { Find("ADO Tool:"), Find("Editing:") });
                    settings.toolSelectionOverlayAlignment.IntValue = (int)PositionFlag.BottomLeft;
                    SelectTool(4);
                }
                else if (step == anchors.Length + 7)
                {
                    Find("Selecting Colliders", false);
                    var popup = Find("Collision Selection");
                    CheckSettingsButtons(new[] { Find("ADO Tool:") }, popup);
                    var gear = Find("Open ADO Settings");
                    // Four points of viewport margin and four of panel padding on each side.
                    var bounds = new Rect(8, view.cameraViewport.height - 34, 250 - 8, 34 - 8);
                    Debug.Log(FormattableString.Invariant($"Collision selector bounds {bounds.xMin:F2} {bounds.yMin:F2} {bounds.xMax:F2} {bounds.yMax:F2} gear {gear.xMin:F2} {gear.yMin:F2} {gear.xMax:F2} {gear.yMax:F2}"));
                    if (gear.xMin < popup.xMax || gear.xMax > bounds.xMax + 1 || gear.yMin < bounds.yMin - 1 || gear.yMax > bounds.yMax + 1)
                        throw new Exception($"Clipped Collision Selection gear {gear} popup {popup} bounds {bounds}");
                    Debug.Log("Scene settings buttons, hidden hints and bottom-left Collision Selection passed");
                    settings.onSceneTooltip.value = true;
                }
                else if (step == anchors.Length + 8)
                {
                    Find("Selecting Colliders");
                    view.SendEvent(new Event { type = EventType.KeyDown, keyCode = KeyCode.Escape });
                }
                else
                {
                    Find("Press Enter or Escape to exit", false);
                    Debug.Log("Scene overlay anchors, picking toggle, gizmos and Escape passed");
                    Finish(0);
                    return;
                }
                step++;
                view.Repaint();
            }
            catch (Exception error) { Debug.LogException(error); Finish(1); }
        }
    }
}
