using System.Linq;
using DreadScripts.Common;
using UnityEditor;
using UnityEngine;
using VRC.SDK3.Dynamics.PhysBone.Components;

namespace DreadScripts.ADOverhaul
{
    internal sealed partial class PhysBoneEditor
    {
        private void OnSceneGUI()
        {
            if (!(target is VRCPhysBone bone)) return;
            if (selectedPhysBones != null && bone == selectedPhysBones.FirstOrDefault())
                DrawSceneTools(SceneView.currentDrawingSceneView);
            if (toolModes.activeIndex <= 0) return;
            if (Event.current.type == EventType.KeyDown && !EditorGUIUtility.editingTextField &&
                (Event.current.keyCode == KeyCode.Escape || Event.current.keyCode == KeyCode.Return || Event.current.keyCode == KeyCode.KeypadEnter))
            {
                ExitTool();
                Event.current.Use();
                Repaint();
                return;
            }
            var view = SceneView.currentDrawingSceneView;
            if (view && !view.drawGizmos)
            {
                if (bone == selectedPhysBones.FirstOrDefault())
                {
                    Handles.BeginGUI();
                    if (GUI.Button(new Rect(10, 140, 155, 26), "Enable Gizmos")) view.drawGizmos = true;
                    Handles.EndGUI();
                }
                return;
            }
            serializedObject.Update();
            CacheProperties();
            var root = bone.GetRootTransform();
            if (!root) return;
            if (isEditingEndpoints)
            {
                foreach (var tip in root.GetComponentsInChildren<Transform>(true))
                {
                    if (tip.childCount != 0 || Ignored(bone, tip, root)) continue;
                    var point = tip.TransformPoint(bone.endpointPosition);
                    Handles.DrawLine(tip.position, point);
                    EditorGUI.BeginChangeCheck();
                    var moved = Handles.PositionHandle(point, tip.rotation);
                    if (EditorGUI.EndChangeCheck())
                        ApplyEndpointOffset(tip.InverseTransformPoint(moved) - bone.endpointPosition, selectedPhysBones, bone);
                }
            }
            else if (isEditingProperty && activeBinding.hasValue)
                DrawPropertyHandle(bone, root, activeBinding);
            else if (bone == selectedPhysBones.FirstOrDefault())
                DrawMembershipHandles();
        }

        private void DrawSceneTools(SceneView view)
        {
            if (!view || bindings == null) return;
            var settings = ADOSettings.instance;
            bool selector = settings.onSceneToolSelection &&
                (settings.onSceneToolSelectionAlwaysVisible || toolModes.activeIndex > 0);
            bool details = settings.onSceneEditingOverlay && toolModes.activeIndex > 0;
            if (!selector && !details) return;
            var left = settings.toolSelectionOverlayAlignment.GetEnumValue<PositionFlag>();
            var right = settings.toolOverlayAlignment.GetEnumValue<PositionFlag>();
            bool combined = selector && details && left == right;
            void DrawDetails()
            {
                if (isEditingProperty)
                {
                    var indices = Enumerable.Range(0, bindings.Length).Where(i => bindings[i].hasValue).ToArray();
                    int index = EditorGUILayout.IntPopup(editedBindingIndex,
                        indices.Select(i => bindings[i].label).ToArray(), indices);
                    if (index != editedBindingIndex && index >= 0) SetPropertyEditTarget(index);
                }
                else GUILayout.Label(toolModeNames[toolModes.activeIndex], EditorStyles.boldLabel);
                if (settings.onSceneTooltip)
                    GUILayout.Label(isEditingProperty || isEditingEndpoints ? "Shift applies one value. Alt isolates." :
                        "Click a scene marker to edit.", EditorStyles.miniLabel);
                if (GUILayout.Button("Done")) ExitTool();
            }
            if (selector)
            {
                using (new SceneViewPanel(view, 245f, combined ? 115f : 36f, left))
                {
                    int mode = EditorGUILayout.Popup("PhysBone", Mathf.Max(0, toolModes.activeIndex), toolModeNames);
                    if (mode != Mathf.Max(0, toolModes.activeIndex))
                    {
                        if (mode == 0) ExitTool();
                        else if (mode == 6) SetPropertyEditTarget(Mathf.Max(0, editedBindingIndex));
                        else toolModes.Select(mode);
                        Repaint();
                        view.Repaint();
                    }
                    if (combined && toolModes.activeIndex > 0) DrawDetails();
                }
            }
            if (details && !combined && toolModes.activeIndex > 0)
                using (new SceneViewPanel(view, 245f, 85f, right)) DrawDetails();
        }

        private static bool Ignored(VRCPhysBone bone, Transform node, Transform root)
        {
            for (var current = node; current && current != root; current = current.parent)
                if (bone.ignoreTransforms != null && bone.ignoreTransforms.Contains(current)) return true;
            return false;
        }

        internal static void ApplyScalar(VRCPhysBone[] bones, VRCPhysBone dragged, string path,
            float next, float min, float max, bool same, bool single)
        {
            using var source = new SerializedObject(dragged);
            float delta = next - source.FindProperty(path).floatValue;
            foreach (var bone in bones)
            {
                if (!bone || single && bone != dragged) continue;
                EditProperty(bone, path, property =>
                    property.floatValue = Mathf.Clamp(same ? next : property.floatValue + delta, min, max));
                bone.configHasUpdated = true;
            }
        }

        private void DrawPropertyHandle(VRCPhysBone bone, Transform root, PropertyBinding binding)
        {
            using var current = new SerializedObject(bone);
            var value = current.FindProperty(binding.valuePropertyPath);
            float size = HandleUtility.GetHandleSize(root.position);
            float range = float.IsInfinity(binding.maxValue) ? 1 : binding.maxValue - binding.minValue;
            Handles.Label(root.position + Vector3.up * size * .12f, $"{binding.label}  {value.floatValue:0.###}");
            EditorGUI.BeginChangeCheck();
            float next;
            if (binding.handleMode == 1)
            {
                using (new Handles.DrawingScope(root.localToWorldMatrix))
                    next = Handles.RadiusHandle(Quaternion.identity, Vector3.zero, value.floatValue);
            }
            else
            {
                var position = root.position + root.right * size * ((value.floatValue - binding.minValue) / range);
                Handles.DrawLine(root.position, position);
                var moved = Handles.Slider(position, root.right, size * .07f, Handles.SphereHandleCap, 0);
                next = binding.minValue + Vector3.Dot(moved - root.position, root.right) * range / size;
            }
            if (EditorGUI.EndChangeCheck())
            {
                ApplyScalar(selectedPhysBones, bone, binding.valuePropertyPath, next, binding.minValue,
                    binding.maxValue, Event.current.shift, Event.current.alt);
                serializedObject.Update();
            }
            if (!binding.hasCurve) return;
            var curve = current.FindProperty(binding.curvePropertyPath).animationCurveValue;
            if (curve == null || curve.length == 0)
            {
                if (!Event.current.alt) return;
                curve = AnimationCurve.Linear(0, 1, 1, 1);
            }
            var origin = root.position + root.up * size * .3f;
            var previous = origin;
            for (int i = 0; i < curve.length; i++)
            {
                var key = curve[i];
                var point = origin + (root.right * key.time + root.up * key.value * .3f) * size;
                if (i > 0) Handles.DrawLine(previous, point);
                previous = point;
                EditorGUI.BeginChangeCheck();
                var moved = Handles.Slider2D(point, root.forward, root.right, root.up, size * .04f,
                    Handles.DotHandleCap, Vector2.zero);
                if (!EditorGUI.EndChangeCheck()) continue;
                float left = i == 0 ? 0 : curve[i - 1].time + .0001f;
                float right = i == curve.length - 1 ? 1 : curve[i + 1].time - .0001f;
                if (left <= right) key.time = Mathf.Clamp(Vector3.Dot(moved - origin, root.right) / size, left, right);
                key.value = Vector3.Dot(moved - origin, root.up) / (.3f * size);
                curve.MoveKey(i, key);
                foreach (var targetBone in selectedPhysBones)
                {
                    if (!targetBone || targetBone != bone && !Event.current.shift) continue;
                    EditProperty(targetBone, binding.curvePropertyPath, property => property.animationCurveValue = curve);
                    targetBone.configHasUpdated = true;
                }
                serializedObject.Update();
                break;
            }
        }

        private void DrawMembershipHandles()
        {
            bool colliderMode = isSelectingColliders || isCopyingColliders;
            string path = colliderMode ? "colliders" : "ignoreTransforms";
            if (isCopyingColliders || isCopyingIgnoreTransforms)
            {
                foreach (var other in scenePhysBones)
                {
                    if (!other || selectedPhysBones.Contains(other)) continue;
                    var position = other.GetRootTransform().position;
                    if (!Pick(position, Color.cyan)) continue;
                    using var source = new SerializedObject(other);
                    serializedObject.CopyFromSerializedProperty(source.FindProperty(path));
                    ADOverhaul.CommitEdits(serializedObject);
                    ExitTool();
                    break;
                }
                return;
            }
            if (colliderMode) RefreshColliderStates();
            else RefreshIgnoreTransformStates();
            Component[] candidates = colliderMode ? (Component[])sceneColliders : candidateTransforms;
            for (int i = 0; i < candidates.Length; i++)
            {
                var item = candidates[i];
                if (!item) continue;
                var color = membershipStates[i] == 1 ? Color.green : membershipStates[i] == 2 ? Color.yellow : Color.gray;
                if (!Pick(item.transform.position, color)) continue;
                foreach (var bone in selectedPhysBones)
                    EditProperty(bone, path, list => SetMembership(list, item, membershipStates[i] != 1));
            }
        }

        internal static void SetMembership(SerializedProperty list, Component item, bool include)
        {
            for (int i = 0; i < list.arraySize; i++)
            {
                var element = list.GetArrayElementAtIndex(i);
                if (element.objectReferenceValue != item) continue;
                if (!include)
                {
                    element.objectReferenceValue = null;
                    list.DeleteArrayElementAtIndex(i);
                }
                return;
            }
            if (!include) return;
            int index = list.arraySize++;
            list.GetArrayElementAtIndex(index).objectReferenceValue = item;
        }

        private static bool Pick(Vector3 position, Color color)
        {
            float size = HandleUtility.GetHandleSize(position) * .065f;
            using (new Handles.DrawingScope(color))
                return Handles.Button(position, Quaternion.identity, size, size, Handles.SphereHandleCap);
        }
    }
}
