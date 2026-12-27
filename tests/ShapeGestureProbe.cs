using System;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEditor;
using Object = UnityEngine.Object;

namespace DreadScripts.ControllerEditor
{
    // Disposable project only. Drive the same shape handles as the three SDK inspectors.
    public static class ShapeGestureProbe
    {
        public static void Run()
        {
            const BindingFlags flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            var editor = AppDomain.CurrentDomain.GetAssemblies()
                .Select(a => a.GetType("DreadScripts.ADOverhaul.ADOverhaul") ??
                             a.GetType("DreadScripts.ADOverhaul.IdentifierSerializerConnector"))
                .First(t => t != null);
            Editor inspector = null;
            MethodInfo draw = null;
            var previousPivot = Tools.pivotRotation;
            FieldInfo Mode(string name, string original) => editor.GetField(name, flags) ?? editor.GetField(original, flags);
            var modes = new[] { Mode("editingHeight", "_Resolver"), Mode("editingRadius", "record"),
                                Mode("editingPosition", "_Tag"), Mode("editingRotation", "filter") };

            var names = new[] { "VRCPhysBoneCollider", "VRCContactSender", "VRCContactReceiver" };
            EditorApplication.ExecuteMenuItem("DreadTools/ADOverhaul");
            var view = ScriptableObject.CreateInstance<SceneView>();
            view.ShowUtility();
            view.position = new Rect(150, 150, 700, 600);
            view.orthographic = true;
            view.LookAtDirect(Vector3.zero, Quaternion.identity, 1f);
            view.Focus();
            Tools.current = Tool.None;
            Selection.objects = Array.Empty<Object>();
            int sample = 0, step = 0, unchanged = 0;
            bool ShiftCapsules() => sample >= 54;
            int Kind() => ShiftCapsules() ? sample - 54 : sample >= 30 ? (sample - 30) / 4 % 3 : sample < 24 ? sample / 4 % 3 : sample % 3;
            int Handle() => ShiftCapsules() ? 1 : sample >= 30 ? (sample - 30) % 4 : sample < 24 ? sample % 4 : 2;
            Component active = null, peer = null;
            Vector2 point = default, correction = default, projected = default;
            double next = EditorApplication.timeSinceStartup + 7;
            SceneView.duringSceneGui += Draw;
            EditorApplication.update += Tick;

            void Draw(SceneView current)
            {
                if (current != view || !active) return;
                if (Event.current.rawType == EventType.MouseMove && step == 2)
                    correction = projected - Event.current.mousePosition;
                if (Event.current.type == EventType.Repaint && step == 1)
                {
                    float size = HandleUtility.GetHandleSize(Vector3.zero);
                    var location = Handle() switch
                    {
                        0 => Vector3.up * .4f,
                        1 => Vector3.right * .2f + (ShiftCapsules() ? Vector3.up * .2f : Vector3.zero),
                        2 => Vector3.right * (.6f * size),
                        _ => new Vector3(.707107f, .707107f, 0) * size
                    };
                    projected = HandleUtility.WorldToGUIPoint(location);
                    point = GUIUtility.GUIToScreenPoint(projected) - view.position.position;
                }
                draw.Invoke(inspector, null);
            }

            Component Make(float height, float radius)
            {
                var component = new GameObject("Shape fixture").AddComponent(TypeCache.GetTypesDerivedFrom<Component>().First(t => t.Name == names[Kind()]));
                using var so = new SerializedObject(component);
                so.FindProperty("shapeType").enumValueIndex = Handle() == 0 || Handle() == 3 || ShiftCapsules() ? 1 : 0;
                so.FindProperty("radius").floatValue = radius;
                so.FindProperty("height").floatValue = height;
                so.ApplyModifiedPropertiesWithoutUndo();
                return component;
            }

            float Read(Component c)
            {
                using var so = new SerializedObject(c);
                return Handle() switch
                {
                    0 => so.FindProperty("height").floatValue,
                    1 => so.FindProperty("radius").floatValue,
                    2 => sample >= 27 && sample < 30 && c == peer ? so.FindProperty("position").vector3Value.y : so.FindProperty("position").vector3Value.x,
                    _ => Quaternion.Angle(Quaternion.identity, so.FindProperty("rotation").quaternionValue)
                };
            }

            void CheckHeights(float delta)
            {
                if (!ShiftCapsules()) return;
                using var first = new SerializedObject(active);
                using var second = new SerializedObject(peer);
                float a = first.FindProperty("height").floatValue;
                float b = second.FindProperty("height").floatValue;
                if (Mathf.Abs(a - (.8f + 2 * delta)) > .0001f || Mathf.Abs(b - (.6f + 2 * delta)) > .0001f)
                    throw new Exception($"Shift radius changed capsule heights incorrectly: {a}, {b}, delta {delta}");
            }

            void Send(EventType type, float offset = 0, float delta = 0)
            {
                var direction = Handle() == 0 ? Vector2.down : Vector2.right;
                view.SendEvent(new Event { type = type, button = 0, mousePosition = point + direction * offset,
                    delta = direction * delta, shift = ShiftCapsules() || (sample >= 4 && sample < 12),
                    // Unity reserves Alt+mouse-down for scene navigation. Modify the active drag.
                    alt = sample >= 12 && sample < 24 && type == EventType.MouseDrag });
            }

            void Tick()
            {
                if (EditorApplication.timeSinceStartup < next) return;
                next = EditorApplication.timeSinceStartup + .2;
                try
                {
                    int handle = Handle();
                    float start = handle == 0 ? .8f : handle == 1 ? .2f : 0f;
                    float other = start * (handle == 0 ? .75f : .5f);
                    switch (step++)
                    {
                        case 0:
                            active = Make(.8f, .2f);
                            peer = Make(.6f, .1f);
                            Tools.pivotRotation = sample >= 27 && sample < 30 ? PivotRotation.Local : PivotRotation.Global;
                            if (sample >= 42 && !ShiftCapsules())
                                peer.transform.rotation = Quaternion.Euler(0, 0, 60);
                            else if (sample >= 30 && !ShiftCapsules())
                                peer.transform.localScale = new Vector3(-2, .5f, 1.25f);
                            else if (sample >= 27 && !ShiftCapsules())
                            {
                                using var so = new SerializedObject(peer);
                                so.FindProperty("rotation").quaternionValue = Quaternion.Euler(0, 0, 90);
                                so.ApplyModifiedPropertiesWithoutUndo();
                            }
                            else if (sample >= 24 && !ShiftCapsules()) peer.transform.localScale = new Vector3(2, 1, 1);
                            inspector = Editor.CreateEditor(new Object[] { active, peer });
                            draw = inspector.GetType().GetMethod("OnSceneGUI", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                            Debug.Log($"Shape inspector {sample} {inspector.GetType().FullName}");
                            if (draw == null) throw new Exception("No inspector Scene view callback");
                            for (int i = 0; i < modes.Length; i++) modes[i].SetValue(null, handle == i);
                            // Let Unity lay out the first inspector and Scene view before measuring.
                            if (sample == 0) next = EditorApplication.timeSinceStartup + 3;
                            view.Repaint();
                            break;
                        case 1:
                            Send(EventType.MouseMove);
                            point += correction;
                            Send(EventType.MouseMove);
                            break;
                        case 2: Send(EventType.MouseDown); break;
                        case 3: Send(EventType.MouseDrag, 22, 22); break;
                        case 4: Send(EventType.MouseUp, 22); break;
                        default:
                            float value = Read(active), second = Read(peer);
                            Debug.Log($"Shape gesture {sample} active={value} peer={second}");
                            float expected = sample switch
                            {
                                >= 54 => value,
                                < 4 => other + value - start,
                                < 12 => value,
                                < 24 => other,
                                < 27 => value / 2,
                                < 30 => value,
                                _ when handle == 2 => sample < 42 ? -value / 2 : value / 2,
                                _ => other + value - start
                            };
                            if (Mathf.Approximately(value, start) && Mathf.Approximately(second, other))
                            {
                                // No Undo here. An unchanged drag did not create an undo record.
                                Debug.Log($"Shape gesture unchanged {sample}");
                                unchanged++;
                            }
                            else
                            {
                                if (value <= start || Mathf.Abs(second - expected) > .0001f)
                                    throw new Exception("Shape drag or multi-selection failed");
                                CheckHeights(value - start);
                                Undo.PerformUndo();
                                CheckHeights(0);
                                if (!Mathf.Approximately(Read(active), start) || !Mathf.Approximately(Read(peer), other))
                                    throw new Exception("Shape Undo failed");
                                Undo.PerformRedo();
                                CheckHeights(value - start);
                                if (!Mathf.Approximately(Read(active), value) || !Mathf.Approximately(Read(peer), second))
                                    throw new Exception("Shape Redo failed");
                            }
                            Object.DestroyImmediate(inspector);
                            Object.DestroyImmediate(active.gameObject);
                            Object.DestroyImmediate(peer.gameObject);
                            step = 0;
                            if (++sample < 57) break;
                            Tools.pivotRotation = previousPivot;
                            SceneView.duringSceneGui -= Draw;
                            EditorApplication.update -= Tick;
                            if (unchanged != 0) throw new Exception($"{unchanged} of 57 shape gestures were unchanged");
                            Debug.Log("Shift capsule radius and height deltas passed for collider, sender and receiver");
                            Debug.Log("Collider and contact shape gestures passed");
                            EditorApplication.Exit(0);
                            break;
                    }
                }
                catch (Exception error) { Tools.pivotRotation = previousPivot; Debug.LogException(error); EditorApplication.Exit(1); }
            }
        }
    }
}
