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
        static bool ignored;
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

        internal static Rect Find(string label, bool visible = true)
        {
            var type = typeof(EditorWindow).Assembly.GetType("UnityEditor.IMGUIDrawInstruction");
            var rows = (IList)Activator.CreateInstance(typeof(System.Collections.Generic.List<>).MakeGenericType(type));
            Debugger("GetDrawInstructions", rows);
            var row = rows.Cast<object>().FirstOrDefault(r => (type.GetField("usedGUIContent").GetValue(r) as GUIContent) is GUIContent c && (c.text == label || c.tooltip == label));
            if (!visible && row == null) return default;
            if (!visible) throw new Exception("Unexpected control " + label);
            if (row == null) throw new Exception("Missing inspector control " + label);
            return (Rect)type.GetField("rect").GetValue(row);
        }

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
                    typeof(PhysBoneEditor).GetMethod("SelectSceneTool", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, new object[] { 6 });
                }
                else if (step <= anchors.Length)
                {
                    var title = Find("ADO Tool:");
                    var gear = Find("Open ADO Settings");
                    var hint = Find("Hold Alt to edit the curve");
                    Debug.Log($"Overlay {anchors[step-1]} title={title} hint={hint} view={view.position} camera={view.camera.pixelRect} scale={EditorGUIUtility.pixelsPerPoint}");
                    float bottom = view.cameraViewport.height;
                    if (gear.Overlaps(hint) || gear.xMax > view.cameraViewport.width || gear.yMax > bottom)
                        throw new Exception($"Clipped or overlapping settings button {gear} hint {hint}");
                    if (title.yMax > bottom || title.yMin < 0 || hint.yMax > bottom ||
                        title.xMin < 0 || title.xMax > view.position.width || title.Overlaps(hint))
                        throw new Exception("Clipped or overlapping overlay");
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
