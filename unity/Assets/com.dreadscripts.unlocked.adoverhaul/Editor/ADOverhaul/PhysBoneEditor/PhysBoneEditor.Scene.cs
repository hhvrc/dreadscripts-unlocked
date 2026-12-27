using System.Linq;
using DreadScripts.Common;
using UnityEditor;
using UnityEngine;
using VRC.SDK3.Dynamics.PhysBone.Components;

namespace DreadScripts.ADOverhaul
{
    internal sealed partial class PhysBoneEditor
    {
        private static readonly int endpointSliderHash = "ADOEndpointSlider".GetHashCode();
        private static readonly int sceneClickControl = "ADOPhysBoneSceneClick".GetHashCode();
        private static int activeEndpointSlider;
        private static Vector3 endpointSliderDirection;

        private static PhysBoneEditor sceneEditor;
        private static readonly ResizeHandle selectorResize = new ResizeHandle();
        private static readonly ResizeHandle detailsResize = new ResizeHandle();

        internal static bool HasActiveTool => toolModes.activeIndex > 0;

        private void OnSceneGUI()
        {
            if (!(target is VRCPhysBone bone) || !bone) return;
            if (HasActiveTool) DrawActiveTool(bone);
        }

        private void DrawSceneOverlay(SceneView view)
        {
            if (!this || !target || selectedPhysBones == null) return;
            if (Event.current.type == EventType.KeyDown && !EditorGUIUtility.editingTextField)
            {
                HandleShortcuts();
                if (Event.current.type == EventType.Used)
                {
                    UpdateToolVisibility();
                    Repaint();
                    SceneView.RepaintAll();
                    return;
                }
            }
            DrawSceneTools(view);
            UpdateToolVisibility();
            ConsumeSceneClick();
        }

        private static void UpdateToolVisibility() =>
            ADOverhaul.SetToolsHidden(ADOverhaul.ToolOwner.PhysBone, HasActiveTool);

        // Call after every handle has had a chance to claim the press.
        private static void ConsumeSceneClick()
        {
            var current = Event.current;
            if (GUIUtility.hotControl == sceneClickControl)
            {
                if (current.rawType != EventType.MouseUp) return;
                GUIUtility.hotControl = 0;
                current.Use();
                return;
            }
            if (toolModes.activeIndex <= 0 || Tools.current == Tool.View || current.alt ||
                !ADOSettings.instance.ignoreSceneClicks || current.type != EventType.MouseDown || current.button != 0) return;
            GUIUtility.hotControl = sceneClickControl;
            current.Use();
        }

        private void DrawActiveTool(VRCPhysBone bone)
        {
            var view = SceneView.currentDrawingSceneView;
            if (view && !view.drawGizmos) return;
            serializedObject.Update();
            CacheProperties();
            var root = bone.GetRootTransform();
            if (!root) return;
            if (isEditingEndpoints)
            {
                DrawEndpointHandles(bone);
            }
            else if (isEditingProperty && activeBinding.hasValue)
            {
                var binding = activeBinding;
                DrawPropertyHandle(bone, root, binding);
                DrawNodePropertyHandles(bone, binding);
            }
            else if (bone == selectedPhysBones.FirstOrDefault())
                DrawMembershipHandles();
        }

        private static void SelectSceneTool(int mode)
        {
            if (mode != 2 && isSelectingIgnoreTransforms) FinishIgnoreSelection();
            if (mode == 0) ExitTool();
            else if (mode == 6) SetPropertyEditTarget(0);
            else
            {
                toolModes.Select(mode);
                editedBindingIndex = -1;
                if (isSelectingIgnoreTransforms || isCopyingIgnoreTransforms) RefreshIgnoreTransformStates();
                else RefreshColliderStates();
            }
            SceneView.RepaintAll();
        }

        private void DrawSceneTools(SceneView view)
        {
            if (!view || bindings == null) return;
            var settings = ADOSettings.instance;
            int mode = Mathf.Max(0, toolModes.activeIndex);
            bool selector = settings.onSceneToolSelection && (settings.onSceneToolSelectionAlwaysVisible || mode > 0);
            bool hints = settings.onSceneTooltip;
            bool property = isEditingProperty;
            bool editing = property || isEditingEndpoints;
            bool multi = selectedPhysBones.Length > 1;
            bool warning = mode > 0 && !view.drawGizmos;
            bool details = mode > 0 && (warning || (settings.onSceneEditingOverlay && (property || hints)));
            var left = settings.toolSelectionOverlayAlignment.GetEnumValue<PositionFlag>();
            var right = settings.toolOverlayAlignment.GetEnumValue<PositionFlag>();
            var preview = ADOverhaul.TestPanelBounds(view, right);
            float width = warning ? 200 : multi ? 340 : 240;
            float height = warning ? 80 : !hints ? 33 : !editing ? 60 : multi ? 100 : property ? 80 : 60;
            // Stack temporarily without changing either saved anchor.
            bool combined = selector && details && (left == right ||
                SceneViewPanel.Measure(view, 250, 34, left, selectorResize, avoid: preview).Overlaps(
                    SceneViewPanel.Measure(view, width, height, right, detailsResize, avoid: preview)));
            var style = ADOEditorUtility.styles.centeredBoldRichLabel;
            int drag = 0;

            void Title(string label, int panel)
            {
                GUILayout.Label(label, style, GUILayout.ExpandWidth(false));
                Rect rect = GUILayoutUtility.GetLastRect();
                int id = GUIUtility.GetControlID(sceneClickControl + panel, FocusType.Passive);
                ADOEditorUtility.AddCursorRect(rect, MouseCursor.Pan);
                if (ADOEditorUtility.HasMouseCapture(rect, id)) drag = panel;
            }

            void Selector()
            {
                using (new GUILayout.HorizontalScope())
                {
                    using (new EditorGUI.DisabledScope(mode == 0))
                        if (ADOEditorUtility.IconButton(settings.ignoreSceneClicks ?
                            ADOEditorUtility.contents.notPickable : ADOEditorUtility.contents.pickable))
                            settings.ignoreSceneClicks.Toggle();
                    GUILayout.FlexibleSpace();
                    Title("ADO Tool:", 1);
                    float size = GUI.skin.label.CalcSize(new GUIContent(toolModeNames[mode])).x + 20;
                    int next = EditorGUILayout.Popup(GUIContent.none, mode, toolModeNames, GUILayout.Width(size));
                    if (next != mode)
                    {
                        SelectSceneTool(next);
                        Repaint();
                    }
                    GUILayout.FlexibleSpace();
                    ADOverhaul.DrawSettingsButton();
                }
            }

            void Details()
            {
                using (new GUILayout.HorizontalScope())
                {
                    ADOEditorUtility.IconSpacer();
                    GUILayout.FlexibleSpace();
                    bool copy = mode == 3 || mode == 5;
                    string action = editing ? "Editing" : copy ? "Copying" : "Selecting";
                    string subject = property ? ":" : mode == 1 ? " End Position" :
                        mode < 4 ? " Ignore Transforms" : " Colliders";
                    Title(warning ? "Gizmos Disabled" : (multi ? "Multi-" : "") + action + subject, 2);
                    if (!warning && property && bindingIndexToPopupValue.TryGetValue(editedBindingIndex, out int index))
                    {
                        float size = GUI.skin.label.CalcSize(bindingLabels[index]).x + 20;
                        int next = EditorGUILayout.IntPopup(GUIContent.none, index, bindingLabels, bindingPopupValues,
                            GUILayout.Width(size));
                        if (next != index) SetPropertyEditTarget(popupValueToBindingIndex[next]);
                    }
                    GUILayout.FlexibleSpace();
                    ADOverhaul.DrawSettingsButton();
                }
                ADOEditorUtility.Separator(2, 0);
                if (!warning && !hints) return;
                if (warning)
                {
                    GUILayout.Label("Handles are hidden.", style);
                    if (ADOEditorUtility.Button("Enable Gizmos")) view.drawGizmos = true;
                    return;
                }
                GUILayout.Label("Press Enter or Escape to exit", style);
                if (editing && multi)
                {
                    GUILayout.Label("Hold Alt to edit the target physbone only", style);
                    GUILayout.Label("Hold Shift to set the physbones to the same value", style);
                }
                else if (property) GUILayout.Label("Hold Alt to edit the curve", style);
            }

            // Stack panels when both anchors coincide so either title remains reachable.
            if (selector)
                using (new SceneViewPanel(view, combined ? Mathf.Max(250, width) : 250, combined ? 34 + height : 34f, left, selectorResize, preview))
                {
                    Selector();
                    if (combined) Details();
                }
            if (details && !combined)
                using (new SceneViewPanel(view, width, height, right, detailsResize, preview)) Details();
            if (drag == 0) return;
            Handles.BeginGUI();
            try
            {
                var anchor = drag == 1 ? settings.toolSelectionOverlayAlignment : settings.toolOverlayAlignment;
                anchor.IntValue = (int)ADOEditorUtility.AnchorPicker(drag == 1 ? left : right, view.GetSceneViewRect());
                view.Repaint();
            }
            finally { Handles.EndGUI(); }
        }

        // Real chain tips only: ignored branches and synthesised endpoints have no endpoint to edit.
        internal static ADOEditorUtility.BoneNode[] GetEndpointNodes(VRCPhysBone bone) =>
            new ADOEditorUtility.BoneChainTree(bone).nodes.Where(node => node.isEndBone && !node.isVirtual).ToArray();

        private static void DrawEndpointHandles(VRCPhysBone bone)
        {
            foreach (var node in GetEndpointNodes(bone))
            {
                var tip = node.transform;
                var point = tip.TransformPoint(bone.endpointPosition);
                if (!bone.showGizmos || bone.boneOpacity < .05f) Handles.DrawLine(tip.position, point);
                EditorGUI.BeginChangeCheck();
                var moved = Handles.PositionHandle(point,
                    Tools.pivotRotation == PivotRotation.Global ? Quaternion.identity : tip.rotation);
                bool changed = EditorGUI.EndChangeCheck();

                // Keep the axis fixed for the whole drag so passing through the joint cannot flip it.
                int slider = GUIUtility.GetControlID(endpointSliderHash, FocusType.Passive);
                bool dragging = GUIUtility.hotControl == slider && activeEndpointSlider == slider;
                var direction = dragging ? endpointSliderDirection : point - tip.position;
                if (!dragging && direction.magnitude < .01f)
                    direction = node.parent == null ? -tip.forward : point - node.parent.position;
                if (direction.sqrMagnitude < 1e-8f) direction = -tip.forward;
                EditorGUI.BeginChangeCheck();
                Vector3 slid;
                using (new Handles.DrawingScope(ADOEditorUtility.warningColor))
                    slid = Handles.Slider(slider, point, direction, HandleUtility.GetHandleSize(point),
                        Handles.ArrowHandleCap, 0);
                if (EditorGUI.EndChangeCheck())
                {
                    moved = slid;
                    changed = true;
                }
                if (GUIUtility.hotControl == slider)
                {
                    activeEndpointSlider = slider;
                    endpointSliderDirection = direction;
                }
                else if (activeEndpointSlider == slider) activeEndpointSlider = 0;
                if (changed)
                    ApplyEndpointOffset(tip.InverseTransformPoint(moved) - bone.endpointPosition, selectedPhysBones, bone);
            }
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

        // BoneNode.normalizedDepth is NaN for a chain with a single joint.
        internal static float GetNodeDepth(ADOEditorUtility.BoneNode node) =>
            node.tree.maxDepth == 0 ? 0 : (float)node.depth / node.tree.maxDepth;

        // The radius handle samples even a single key. The graph slider treats a
        // curve without a second key as an unweighted property.
        internal static float GetNodeWeight(float depth, AnimationCurve curve, bool radius) =>
            curve == null || curve.length < (radius ? 1 : 2) ? 1f : curve.Evaluate(depth);

        internal static AnimationCurve EditCurveAtDepth(AnimationCurve curve, float depth, float delta,
            float min, float max, ref float scalar)
        {
            var result = curve == null || curve.length < 2
                ? new AnimationCurve(new Keyframe(0, 1), new Keyframe(1, 1))
                : new AnimationCurve(curve.keys) { preWrapMode = curve.preWrapMode, postWrapMode = curve.postWrapMode };

            // FillSingleton uses the first key inside the snap distance, even if a
            // later one is closer. Keep an exact hit to avoid moving onto another key.
            int index = -1;
            for (int i = 0; i < result.length; i++)
            {
                if (result[i].time == depth) { index = i; break; }
                if (index < 0 && Mathf.Abs(result[i].time - depth) < .01f) index = i;
            }
            float sampled = result.Evaluate(depth);
            float current = index < 0 ? sampled : result[index].value;
            if (scalar * sampled < 0) delta = -delta;
            if (min >= 0 && Mathf.Approximately(scalar, 0)) return result;
            float weight = min < 0 ? current + delta / max : current * ((scalar + delta) / scalar);
            if (float.IsNaN(weight) || float.IsInfinity(weight)) return result;
            if (index < 0) index = result.AddKey(depth, sampled);
            if (index < 0) return result;

            if (weight > 1 && Mathf.Approximately(scalar, 0)) weight = 1;
            if (weight > 1)
            {
                float grown = Mathf.Clamp(scalar * weight, min, max);
                if (Mathf.Approximately(grown, 0)) grown = scalar;
                ScaleKeys(result, scalar / grown);
                scalar = grown;
                weight = 1;
            }
            result.MoveKey(index, new Keyframe(depth, Mathf.Max(weight, min < 0 ? -1 : 0)));

            float peak = result.keys.Max(key => Mathf.Abs(key.value));
            if (peak > .0001f && peak < .8f)
            {
                ScaleKeys(result, 1 / peak);
                scalar *= peak;
            }
            return result;
        }

        private static void ScaleKeys(AnimationCurve curve, float scale)
        {
            var keys = curve.keys;
            for (int i = 0; i < keys.Length; i++)
            {
                keys[i].value *= scale;
                keys[i].inTangent *= scale;
                keys[i].outTangent *= scale;
            }
            curve.keys = keys;
        }

        private static void ApplyCurveDrag(VRCPhysBone bone, string valuePath, string curvePath,
            float depth, float delta, float min, float max)
        {
            EditProperty(bone, valuePath, value =>
            {
                var curve = value.serializedObject.FindProperty(curvePath);
                float scalar = value.floatValue;
                curve.animationCurveValue = EditCurveAtDepth(curve.animationCurveValue, depth, delta, min, max, ref scalar);
                value.floatValue = scalar;
            });
            bone.configHasUpdated = true;
        }

        // The graph slider moves the scalar by the drag distance, reversing direction
        // for negative weights. Radius handles instead report an absolute radius.
        internal static float NodeDragDelta(float scalar, float weight, float movement, bool radius)
        {
            if (radius) return weight == 0 ? 0 : movement / weight - scalar;
            return weight < 0 ? -movement : movement;
        }

        private static void ApplyNodeDrag(VRCPhysBone[] bones, VRCPhysBone dragged, PropertyBinding binding,
            float depth, float scalar, float weight, float movement, bool shift, bool alt)
        {
            float delta = NodeDragDelta(scalar, weight, movement, binding.handleMode == 1);
            if (float.IsNaN(delta) || float.IsInfinity(delta) || delta == 0) return;
            if (alt && bones.Length == 1 && binding.hasCurve)
            {
                // Signed properties (gravity) edit the curve additively. Positive-only
                // properties scale the sampled weight by the relative scalar change.
                ApplyCurveDrag(dragged, binding.valuePropertyPath, binding.curvePropertyPath,
                    depth, delta, binding.minValue, binding.maxValue);
                return;
            }
            ApplyScalar(bones, dragged, binding.valuePropertyPath, scalar + delta,
                binding.minValue, binding.maxValue, shift, alt);
        }

        private void DrawNodePropertyHandles(VRCPhysBone bone, PropertyBinding binding)
        {
            using var current = new SerializedObject(bone);
            float value = current.FindProperty(binding.valuePropertyPath).floatValue;
            var curve = binding.hasCurve ? current.FindProperty(binding.curvePropertyPath).animationCurveValue : null;
            var settings = ADOSettings.instance;
            float multiplier = Mathf.Max(.01f, settings.handleSizeMultiplier);
            var tree = new ADOEditorUtility.BoneChainTree(bone);
            tree.BuildChains();

            void Apply(ADOEditorUtility.BoneNode node, float weight, float movement)
            {
                ApplyNodeDrag(selectedPhysBones, bone, binding, GetNodeDepth(node), value, weight, movement,
                    Event.current.shift, Event.current.alt);
                serializedObject.Update();
            }

            using (new Handles.DrawingScope(settings.generalColor.value))
            {
                if (binding.handleMode == 1)
                {
                    foreach (var node in tree.nodes)
                    {
                        var lossy = node.matrix.lossyScale;
                        float scale = Mathf.Max(Mathf.Abs(lossy.x), Mathf.Abs(lossy.y), Mathf.Abs(lossy.z));
                        if (scale < .0001f) continue;
                        float weight = GetNodeWeight(GetNodeDepth(node), curve, radius: true);
                        if (weight == 0) continue;
                        float size = value * weight * scale;
                        EditorGUI.BeginChangeCheck();
                        float next = ADOEditorUtility.RadiusHandle(node.matrix.rotation, node.position, size,
                            !bone.showGizmos, multiplier);
                        if (EditorGUI.EndChangeCheck()) Apply(node, weight, next / scale);
                        SphereHandle.DrawSceneLabel(size.ToString("F2"), node.position);
                    }
                    return;
                }

                float range = float.IsInfinity(binding.maxValue) ? 1 : binding.maxValue;
                float dot = Mathf.Clamp(HandleUtility.GetHandleSize(bone.transform.position) * .05f * multiplier,
                    .02f * multiplier, 2 * multiplier);
                foreach (var chain in tree.chains)
                {
                    var points = new Vector3[chain.Count];
                    for (int i = 0; i < chain.Count; i++)
                    {
                        var node = chain[i];
                        float weight = GetNodeWeight(GetNodeDepth(node), curve, radius: false);
                        float effective = value * weight;
                        var point = points[i] = node.position + Vector3.up * (multiplier * effective / range);
                        Handles.DrawDottedLine(node.position, point, 5);
                        SphereHandle.DrawSceneLabel(effective.ToString("F2"), point, dot + .01f);
                        EditorGUI.BeginChangeCheck();
                        var moved = Handles.Slider(point, Vector3.up, dot, Handles.DotHandleCap, 0);
                        if (EditorGUI.EndChangeCheck())
                            Apply(node, weight, (moved.y - point.y) / multiplier * range);
                    }
                    if (points.Length > 1) Handles.DrawAAPolyLine(3 * multiplier, points);
                }
            }
        }

        private void DrawPropertyHandle(VRCPhysBone bone, Transform root, PropertyBinding binding)
        {
            using var current = new SerializedObject(bone);
            var value = current.FindProperty(binding.valuePropertyPath);
            float size = HandleUtility.GetHandleSize(root.position);
            float range = float.IsInfinity(binding.maxValue) ? 1 : binding.maxValue - binding.minValue;
            Handles.Label(root.position + Vector3.up * size * .12f, $"{binding.label}  {value.floatValue:0.###}");
            // Radius is dragged on the joints themselves, including the root.
            if (binding.handleMode != 1)
            {
                EditorGUI.BeginChangeCheck();
                var position = root.position + root.right * size * ((value.floatValue - binding.minValue) / range);
                Handles.DrawLine(root.position, position);
                var moved = Handles.Slider(position, root.right,
                    size * .07f * Mathf.Max(.01f, ADOSettings.instance.handleSizeMultiplier), Handles.SphereHandleCap, 0);
                float next = binding.minValue + Vector3.Dot(moved - root.position, root.right) * range / size;
                if (EditorGUI.EndChangeCheck())
                {
                    ApplyScalar(selectedPhysBones, bone, binding.valuePropertyPath, next, binding.minValue,
                        binding.maxValue, Event.current.shift, Event.current.alt);
                    serializedObject.Update();
                }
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
                    if (!other || (selectedPhysBones.Length == 1 && selectedPhysBones[0] == other)) continue;
                    if (!Pick(other, ADOSettings.instance.selectionColor.value)) continue;
                    CopyMembership(other, selectedPhysBones, path);
                    ExitTool();
                    Repaint();
                    SceneView.RepaintAll();
                    break;
                }
                return;
            }
            if (colliderMode) RefreshColliderStates();
            else RefreshIgnoreTransformStates();
            Component[] candidates = colliderMode ? (Component[])sceneColliders : candidateTransforms;
            var colors = ADOSettings.instance.StateColors;
            for (int i = 0; i < candidates.Length; i++)
            {
                var item = candidates[i];
                if (!item) continue;
                if (!Pick(item, colors[membershipStates[i]])) continue;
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

        internal static void CopyMembership(VRCPhysBone source, VRCPhysBone[] selection, string path)
        {
            var destinations = selection.Where(bone => bone && bone != source).ToArray();
            if (destinations.Length == 0) return;
            using var from = new SerializedObject(source);
            using var to = new SerializedObject(destinations);
            to.CopyFromSerializedProperty(from.FindProperty(path));
            ADOverhaul.CommitEdits(to);
        }

        private static bool Pick(Component item, Color color)
        {
            var settings = ADOSettings.instance;
            var collider = item as VRCPhysBoneCollider;
            // The original picker anchors to the component even when its simulation root differs.
            var handle = new SphereHandle
            {
                controlId = GUIUtility.GetControlID(item.GetInstanceID(), FocusType.Passive),
                position = collider ? item.transform.TransformPoint(collider.position) : item.transform.position,
                size = (collider ? .05f : .25f) * settings.handleSizeMultiplier,
                label = settings.onSceneNameLabels ? item.name : string.Empty
            };
            using (new GUIColorScope(GUIColorScope.ColoringType.FG, settings.onSceneNameLabels, settings.labelColor.value))
            using (new Handles.DrawingScope(color))
                return ADOEditorUtility.DrawSphereHandle(handle);
        }
    }
}
