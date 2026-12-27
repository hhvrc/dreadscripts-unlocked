using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using VRC.SDK3.Dynamics.PhysBone.Components;
using static DreadScripts.ADOverhaul.SceneOverlayProbe;

namespace DreadScripts.ADOverhaul
{
    public sealed class PreviewButtonProbe : EditorWindow
    {
        private Editor inspector;
        private SceneView scene;
        private VRCPhysBone source, clone;
        private Action<int> done;
        private double next;
        private int step;
        private readonly FieldInfo editing = typeof(ADOverhaul).GetField("editingPosition", BindingFlags.Static | BindingFlags.NonPublic);
        private bool testingShape;
        private UnityEngine.Object[] prior;

        public static void Start(Action<int> complete)
        {
            if (ADOverhaul.isTesting) throw new Exception("Preview already active");
            var panel = CreateInstance<PreviewButtonProbe>();
            panel.done = complete;
            panel.prior = Selection.objects;
            panel.source = new GameObject("Preview buttons").AddComponent<VRCPhysBone>();
            panel.source.pull = .1f;
            panel.source.endpointPosition = Vector3.down * .2f;
            Selection.activeGameObject = panel.source.gameObject;
            panel.inspector = Editor.CreateEditor(panel.source);
            panel.scene = CreateInstance<SceneView>();
            panel.scene.ShowUtility();
            panel.scene.position = new Rect(100, 150, 700, 600);
            panel.scene.drawGizmos = true;
            panel.ShowUtility();
            panel.position = new Rect(840, 150, 520, 600);
            panel.Focus();
            panel.next = EditorApplication.timeSinceStartup + 2;
            EditorApplication.update += panel.Tick;
        }

        private void OnGUI()
        {
            if (inspector && inspector.target) inspector.OnInspectorGUI();
        }

        private static void Measure(EditorWindow window)
        {
            Debugger("DebugWindow", typeof(EditorWindow).GetField("m_Parent",
                BindingFlags.Instance | BindingFlags.NonPublic).GetValue(window));
            window.Repaint();
        }

        private static void Click(EditorWindow window, string label)
        {
            var button = Find(label);
            var point = button.center;
            if (window is SceneView) point += window.rootVisualElement.worldBound.position;
            Debug.Log($"Preview button {label} {button}");
            foreach (var type in new[] { EventType.MouseDown, EventType.MouseUp })
                window.SendEvent(new Event { type = type, mousePosition = point, button = 0, clickCount = 1 });
        }

        private int HeaderCapture(string title)
        {
            int pressed = 0, released = -1;
            void Observe(SceneView current)
            {
                if (current != scene) return;
                if (Event.current.rawType == EventType.MouseDown) pressed = GUIUtility.hotControl;
                if (Event.current.rawType == EventType.MouseUp) released = GUIUtility.hotControl;
            }
            SceneView.duringSceneGui += Observe;
            try { Click(scene, title); }
            finally { SceneView.duringSceneGui -= Observe; }
            if (pressed == 0 || released != 0)
                throw new Exception($"{title} header capture failed ({pressed}, {released})");
            return pressed;
        }

        private void Edit(float value)
        {
            PhysBoneEditor.ApplyScalar(new[] { clone }, clone, "pull", value, 0, 1, true, true);
            Undo.FlushUndoRecordObjects();
            Repaint();
            scene.Repaint();
        }

        private void Tick()
        {
            if (EditorApplication.timeSinceStartup < next) return;
            next = EditorApplication.timeSinceStartup + .85;
            try
            {
                switch (step++)
                {
                    case 0: Measure(this); break;
                    case 1: Click(this, "Test PhysBones in Scene"); break;
                    case 2:
                        if (!ADOverhaul.isTesting) throw new Exception("Test button failed");
                        clone = Selection.activeGameObject.GetComponent<VRCPhysBone>();
                        if (!clone || clone == source) throw new Exception("Preview selection failed");
                        DestroyImmediate(inspector);
                        inspector = Editor.CreateEditor(clone);
                        Edit(.4f);
                        break;
                    case 3: Click(this, "Apply Changes"); break;
                    case 4:
                        if (source.pull != .4f) throw new Exception("Apply Changes failed");
                        Undo.PerformUndo();
                        if (source.pull != .1f || clone.pull != .4f) throw new Exception("Apply Undo failed");
                        Repaint();
                        break;
                    case 5: Click(this, "Apply Changes"); break;
                    case 6:
                        if (source.pull != .4f) throw new Exception("Reapply after Undo failed");
                        Debugger("StopDebugging");
                        Measure(scene);
                        typeof(PhysBoneEditor).GetMethod("SelectSceneTool", BindingFlags.NonPublic | BindingFlags.Static)
                            .Invoke(null, new object[] { 6 });
                        // Exercise the direct component edits made by a different inspector.
                        Undo.IncrementCurrentGroup();
                        Undo.RecordObject(clone, "External preview inspector");
                        clone.pull = .7f;
                        Undo.FlushUndoRecordObjects();
                        scene.Repaint();
                        break;
                    case 7:
                        var hint = Find("Hold Alt to edit the curve");
                        var apply = Find("Apply All Changes");
                        Debug.Log($"Preview hint {hint} apply {apply}");
                        if (hint.Overlaps(apply)) throw new Exception("Editing hint covers Apply All Changes");
                        Click(scene, "Apply All Changes");
                        break;
                    case 8:
                        if (source.pull != .7f) throw new Exception("Apply All missed external inspector edit");
                        Debug.Log("Preview Apply All captured external inspector pull");
                        Edit(.9f);
                        scene.position = new Rect(100, 150, 420, 330);
                        scene.Repaint();
                        break;
                    case 9:
                        var preview = ADOverhaul.TestPanelBounds(scene,
                            ADOSettings.instance.toolOverlayAlignment.GetEnumValue<DreadScripts.Common.PositionFlag>()).Value;
                        foreach (var label in new[] { "Hold Alt to edit the curve", "Editing:", "ADO Tool:" })
                            if (Find(label).Overlaps(preview)) throw new Exception("Compact preview covers " + label);
                        Debug.Log("Compact preview kept selector and editing hints clear");
                        scene.SendEvent(new Event { type = EventType.KeyDown, keyCode = KeyCode.Escape });
                        scene.SendEvent(new Event { type = EventType.KeyDown, keyCode = KeyCode.Escape });
                        scene.SendEvent(new Event { type = EventType.KeyUp, keyCode = KeyCode.Escape });
                        if (!ADOverhaul.isTesting || PhysBoneEditor.HasActiveTool || !clone || clone.pull != .9f || source.pull != .7f)
                            throw new Exception("Escape discarded the pending PhysBone edit");
                        Debug.Log("Escape left the PhysBone edit pending in preview");
                        testingShape = true;
                        editing.SetValue(null, true);
                        ADOverhaul.SetShapeEditOverlayActive(true);
                        scene.Repaint();
                        break;
                    case 10:
                        var title = Find("Editing");
                        var testing = Find("Testing");
                        var occupied = ADOverhaul.TestPanelBounds(scene, ADOSettings.instance.toolOverlayAlignment.GetEnumValue<DreadScripts.Common.PositionFlag>()).Value;
                        if (title.Overlaps(occupied) || Find("Position").Overlaps(occupied))
                            throw new Exception($"Shape panel covers preview: {title}, {testing}");
                        Debug.Log("Preview and shape panel titles separated");
                        if (HeaderCapture("Testing") == HeaderCapture("Editing"))
                            throw new Exception("Preview and shape headers share a drag control");
                        Debug.Log("Preview and shape headers captured and released distinct controls");
                        scene.SendEvent(new Event { type = EventType.KeyDown, keyCode = KeyCode.Return });
                        scene.SendEvent(new Event { type = EventType.KeyDown, keyCode = KeyCode.Return });
                        scene.SendEvent(new Event { type = EventType.KeyUp, keyCode = KeyCode.Return });
                        if (!ADOverhaul.isTesting || !clone || clone.pull != .9f || (bool)editing.GetValue(null))
                            throw new Exception("Enter did not leave shape editing with preview intact");
                        Debug.Log("Enter left shape mode without stopping preview");
                        Measure(scene);
                        break;
                    case 11:
                        Click(scene, "Stop Testing");
                        break;
                    case 12:
                        if (ADOverhaul.isTesting || clone || !source.gameObject.activeSelf || source.pull != .7f)
                            throw new Exception("Stop failed to preserve last applied value");
                        Debug.Log("Preview buttons Apply, Undo, reapply, Apply All and Stop passed");
                        End(0);
                        break;
                }
            }
            catch (Exception error) { Debug.LogException(error); End(1); }
        }

        private void End(int code)
        {
            EditorApplication.update -= Tick;
            Debugger("StopDebugging");
            if (testingShape)
            {
                editing.SetValue(null, false);
                ADOverhaul.SetShapeEditOverlayActive(false);
            }
            PhysBoneEditor.ExitTool();
            if (inspector) DestroyImmediate(inspector);
            if (ADOverhaul.isTesting) ADOverhaul.ToggleTestMode();
            DestroyImmediate(source.gameObject);
            Selection.objects = prior;
            scene.Close();
            var callback = done;
            Close();
            callback(code);
        }
    }
}
