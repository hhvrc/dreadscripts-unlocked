using System;
using HarmonyLib;
using UnityEditor;
using UnityEngine;

namespace DreadScripts.ControllerEditor
{
    // Run only in a disposable graphics-enabled project. Send events directly to our own SceneView.
    public static class HandleGestureProbe
    {
        public static void Run() => Start(EditorApplication.Exit);

        public static void Start(Action<int> complete)
        {
            var root = new GameObject("Gesture probe");
            var bone = root.AddComponent(AccessTools.TypeByName("VRCPhysBone"));
            var fields = new[] { "pull", "spring", "stiffness", "immobile", "gravity", "gravityFalloff", "radius",
                "maxAngleX", "maxAngleZ", "limitRotation.x", "limitRotation.y", "limitRotation.z",
                "stretchMotion", "maxStretch", "maxSquish" };
            var ranges = new[] { 1f,1,1,1,2,1,1,180,90,360,360,360,1,1,1 };
            int binding = 0;
            float start = .35f;
            float Read()
            {
                using var so = new SerializedObject(bone);
                return so.FindProperty(fields[binding]).floatValue;
            }
            void Set(float next)
            {
                using var so = new SerializedObject(bone);
                so.FindProperty(fields[binding]).floatValue = next;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            Set(start);
            var scales = new[] { Vector3.one, new Vector3(.1f, 2f, .5f), new Vector3(-2f, .5f, 1.25f) };
            int sample = 0;
            Selection.activeGameObject = root;
            var view = ScriptableObject.CreateInstance<SceneView>();
            view.ShowUtility();
            view.position = new Rect(150, 150, 700, 600);
            view.orthographic = true;
            view.LookAtDirect(Vector3.zero, Quaternion.identity, 1f);
            view.Focus();
            var editor = AccessTools.TypeByName("DreadScripts.ADOverhaul.PhysBoneEditor");
            double next = EditorApplication.timeSinceStartup + 1;
            int step = 0;
            Vector2 point = default, projected = default, correction = default;
            int errors = 0;
            Application.LogCallback capture = (message, trace, type) =>
            {
                if (type == LogType.Error || type == LogType.Assert || type == LogType.Exception) errors++;
            };
            Application.logMessageReceived += capture;
            SceneView.duringSceneGui += Measure;
            EditorApplication.update += Tick;

            void Measure(SceneView current)
            {
                if (current != view) return;
                // A SceneView toolbar shifts incoming window events relative to the camera.
                if (Event.current.rawType == EventType.MouseMove && step == 2)
                    correction = projected - Event.current.mousePosition;
                if (Event.current.type != EventType.Repaint || step > 1) return;
                var p = root.transform.position;
                float size = HandleUtility.GetHandleSize(p);
                if (binding == 6 && step == 1) { start = size * .35f; ranges[6] = size; Set(start); }
                var handle = p + root.transform.right * size * .35f;
                projected = HandleUtility.WorldToGUIPoint(handle);
                point = GUIUtility.GUIToScreenPoint(projected) - view.position.position;

            }

            void Send(EventType type, float offset, float delta = 0)
            {
                var e = new Event { type = type, button = 0, mousePosition = point + Vector2.right * offset,
                    delta = Vector2.right * delta };
                view.SendEvent(e);
            }

            void Tick()
            {
                if (EditorApplication.timeSinceStartup < next) return;
                next = EditorApplication.timeSinceStartup + .4;
                try
                {
                    switch (step++)
                    {
                        case 0:
                            Tools.current = Tool.None;
                            root.transform.localScale = scales[sample];
                            start = ranges[binding] * .35f - (binding == 4 ? 1 : 0);
                            Set(start);
                            if (sample == 0) AccessTools.Method(editor, "SetPropertyEditTarget").Invoke(null, new object[] { binding });
                            break;
                        case 1:
                            Send(EventType.MouseMove, 0);
                            point += correction;
                            Send(EventType.MouseMove, 0);
                            break;
                        case 2: Send(EventType.MouseDown, 0); break;
                        case 3: Send(EventType.MouseDrag, 16, 16); break;
                        case 4: Send(EventType.MouseUp, 16); break;
                        default:
                            float value = Read();
                            Debug.Log($"Gesture result scale={root.transform.localScale} {fields[binding]}={value} errors={errors}");
                            if (Mathf.Abs(value - start - ranges[binding] * .2f) > .025f * ranges[binding] || errors != 0) throw new Exception("Scene handle drag failed");
                            Undo.PerformUndo();
                            if (!Mathf.Approximately(Read(), start)) throw new Exception("Drag undo failed");
                            Undo.PerformRedo();
                            if (!Mathf.Approximately(Read(), value)) throw new Exception("Drag redo failed");
                            if (binding == 0 && ++sample < scales.Length)
                            {
                                step = 0;
                                break;
                            }
                            if (++binding < fields.Length)
                            {
                                sample = step = 0;
                                break;
                            }
                            EditorApplication.update -= Tick;
                            SceneView.duringSceneGui -= Measure;
                            view.Close();
                            UnityEngine.Object.DestroyImmediate(root);
                            Debug.Log("Scene handle drag passed");
                            Application.logMessageReceived -= capture;
                            complete(0);
                            return;
                    }
                    view.Repaint();
                }
                catch (Exception error)
                {
                    EditorApplication.update -= Tick;
                    Application.logMessageReceived -= capture;
                    SceneView.duringSceneGui -= Measure;
                    view.Close();
                    UnityEngine.Object.DestroyImmediate(root);
                    Debug.LogException(error);
                    complete(1);
                }
            }
        }
    }
}
