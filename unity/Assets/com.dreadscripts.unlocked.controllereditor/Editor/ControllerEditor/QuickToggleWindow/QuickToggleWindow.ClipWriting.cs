// Reconstructed from: reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/ControllerEditor.cs
// Audit status: UNAUDITED

using System.Linq;
using DreadScripts.Common;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace DreadScripts.ControllerEditor
{
    internal partial class QuickToggleWindow
    {
        internal static void Open(AnimatorState[] selection, GameObject[] dropped = null, Vector2? position = null)
        {
            var window = CreateFor(selection, dropped);
            if (position.HasValue)
                window.ShowAt(position.Value, Vector2.Max(window.minSize, window.CalculateWindowSize()));
            else window.ShowUtility();
        }

        internal static QuickToggleWindow CreateFor(AnimatorState[] selection, GameObject[] dropped)
        {
            var window = Create();
            window.states = selection.ToList();
            var objects = dropped ?? Selection.gameObjects;
            if (dropped != null && dropped.Length > 0)
            {
                var root = dropped[0].transform.root;
                var owner = root.GetComponentInChildren<Animator>();
                window.root = owner ? owner.transform : root;
                objects = dropped.Where(go => go && go.transform.IsChildOf(window.root)).Distinct().ToArray();
            }
            window.targets = objects.Select(go => new ComponentQueue(go)).ToList();
            if (window.targets.Count == 0) window.targets.Add(new ComponentQueue());
            var animator = Selection.activeGameObject ? Selection.activeGameObject.GetComponentInParent<Animator>() : null;
            if (dropped == null && animator) window.root = animator.transform;
            var defaultState = EditorSettings.Instance.defaultState;
            var defaultMotion = defaultState ? defaultState.motion : null;
            window.mergePerState = selection.Select(s => EditorSettings.Instance.mergeQuickToggle.value && s.motion != defaultMotion).ToArray();
            bool AllNamed(string token) => selection.Length > 0 &&
                selection.All(s => s.name.IndexOf(token, System.StringComparison.OrdinalIgnoreCase) >= 0);
            if (AllNamed("off")) window.targets.ForEach(t => t.value = 0);
            else if (AllNamed("on")) window.targets.ForEach(t => t.value = 1);
            window.existingClipCount = selection.Count(s => s.motion is AnimationClip);
            window.hasExistingClips = window.existingClipCount > 0;
            window.RefreshMergeMode();
            window.targetList = new ReorderableListHelper<ComponentQueue>(window.DrawTargetHeader,
                window.targets, list => window.targets.Add(new ComponentQueue()), window.DrawTarget) { drawWhenEmpty = true };
            window.minSize = new Vector2(370, 100);
            return window;
        }

        private void DrawTargetHeader()
        {
            targetList.DrawTitle("Target GameObjects", "The GameObjects that will be animated by the animation clip");
            GUILayout.FlexibleSpace();
            if (hasExistingClips && Common.EditorGuiUtils.Button(EditorSettings.Instance.mergeQuickToggle.value ? EditorUtils.contents.defaultMergeClip :
                EditorUtils.contents.defaultReplaceClip, EditorUtils.styles.iconButton, GUILayout.Width(20), GUILayout.Height(20)))
                EditorSettings.Instance.mergeQuickToggle.value = !EditorSettings.Instance.mergeQuickToggle.value;
            if (Common.EditorGuiUtils.Button(EditorSettings.Instance.advancedQuickToggle.value ? EditorUtils.contents.advancedMode : EditorUtils.contents.simpleMode,
                EditorUtils.styles.iconButton, GUILayout.Width(20), GUILayout.Height(20)))
                EditorSettings.Instance.advancedQuickToggle.value = !EditorSettings.Instance.advancedQuickToggle.value;
            targetList.DrawHeaderButtons(false, false);
        }

        private void PickComponent(Rect button, ComponentQueue item)
        {
            System.Type TypeAt(int index) => index < 0 ? typeof(GameObject) : item.components[index].GetType();
            // Animation bindings identify a component by type. Keep its real index after filtering.
            var choices = Enumerable.Range(-1, item.components.Length + 1)
                .Where(index => index < 0 || item.components[index] && (EditorSettings.Instance.advancedQuickToggle.value ||
                    ComponentQueue.toggleableTypes.Any(type => type.IsInstanceOfType(item.components[index]))))
                .GroupBy(TypeAt).Select(group => group.First());
            var popup = new SearchablePickerPopup<int>("Target Type", choices, entry =>
            {
                using (new GUILayout.HorizontalScope(EditorStyles.helpBox))
                    GUILayout.Label(entry.content, GUILayout.Height(EditorGUIUtility.singleLineHeight));
            }, (_, index) =>
            {
                item.ComponentIndex = index;
                Repaint();
            });
            foreach (var entry in popup.entries)
            {
                var type = TypeAt(entry.value);
                var icon = EditorGUIUtility.ObjectContent(null, type).image ??
                           EditorGUIUtility.ObjectContent(null, typeof(MonoBehaviour)).image;
                entry.content = new GUIContent(type.Name, icon, type.AssemblyQualifiedName);
            }
            // Keep the original compact picker when the title and all rows fit.
            float rowHeight = EditorGUIUtility.singleLineHeight + EditorStyles.helpBox.padding.vertical +
                              EditorGUIUtility.standardVerticalSpacing;
            if (popup.entries.Length * rowHeight + 2 * EditorGUIUtility.singleLineHeight > popup.GetWindowSize().y)
                popup.EnableSearch((index, query) => TypeAt(index).Name.IndexOf(query, System.StringComparison.OrdinalIgnoreCase) >= 0);
            PopupWindow.Show(button, popup);
        }

        private void DrawTarget(Rect r, int i, bool active, bool focused)
        {
            var item = targets[i];
            var e = Event.current;
            bool advanced = EditorSettings.Instance.advancedQuickToggle.value;
            float height = r.height;
            float width = r.width * (advanced ? .45f : .8f);
            var targetArea = new Rect(r.x, r.y, width, height);
            var button = new Rect(targetArea.xMax - 20, r.y, 20, height);
            if (targetArea.Contains(e.mousePosition))
            {
                if (e.type == EventType.DragUpdated || e.type == EventType.DragPerform)
                {
                    var objects = DragAndDrop.objectReferences.OfType<GameObject>().Where(go => go && go.scene.isLoaded).Distinct().ToArray();
                    if (objects.Length > 0)
                    {
                        DragAndDrop.visualMode = DragAndDropVisualMode.Copy;
                        if (e.type == EventType.DragPerform)
                        {
                            DragAndDrop.AcceptDrag();
                            item.GameObject = objects[0];
                            targets.InsertRange(i + 1, objects.Skip(1).Select(go => new ComponentQueue(go)));
                            e.Use();
                            GUIUtility.ExitGUI();
                        }
                        e.Use();
                    }
                }
                if (item.GameObject && (e.type == EventType.ScrollWheel ||
                    e.type == EventType.MouseDown && e.button == 1 && button.Contains(e.mousePosition)))
                {
                    if (e.type == EventType.ScrollWheel && e.delta.y > 0) item.Previous(!advanced);
                    else item.Next(!advanced);
                    Repaint();
                    e.Use();
                }
            }
            if (item.target) DrawTargetValue(r, item, advanced, targetArea, width);
            // The component menu occupies the native object selector's slot.
            if (item.GameObject && GUI.Button(button, GUIContent.none, GUIStyle.none))
                PickComponent(button, item);
            EditorGUI.BeginChangeCheck();
            var value = EditorGUI.ObjectField(targetArea, item.target, typeof(GameObject), true);
            if (EditorGUI.EndChangeCheck())
            {
                if (value is Component component)
                {
                    item.GameObject = component.gameObject;
                    item.ComponentIndex = System.Array.IndexOf(item.components, component);
                }
                else if (!value || value is GameObject) item.GameObject = value as GameObject;
            }
            if (item.GameObject)
                EditorGUI.DropdownButton(button, GUIContent.none, FocusType.Passive, EditorUtils.styles.dropDownButton);
            var content = EditorGUIUtility.ObjectContent(item.target, typeof(GameObject));
            float labelWidth = EditorStyles.label.CalcSize(new GUIContent(content.text)).x + 20;
            EditorUtils.OverlayLabel(targetArea, "Target", labelWidth + 65 < width, 200, 20, false);
        }

        private static void DrawTargetValue(Rect r, ComponentQueue item, bool advanced, Rect targetArea, float width)
        {
            var action = new Rect(targetArea.xMax, r.y, r.width - width, r.height);
            if (!advanced)
            {
                int toggle = System.Array.IndexOf(item.propertyNames, item.ComponentIndex < 0 ? "m_IsActive" : "m_Enabled");
                if (toggle < 0) { EditorGUI.LabelField(action, "N/A"); return; }
                item.propertyIndex = toggle;
                using (new GUIColorScope(GUIColorScope.ColoringType.BG, item.IsOn, Color.green, Color.red))
                    if (GUI.Button(action, item.IsOn ? "On" : "Off")) item.value = item.IsOn ? 0 : 1;
                return;
            }
            var property = new Rect(action.x, action.y, r.width * .4f, 20);
            using (new EditorGUI.DisabledScope(item.propertyNames.Length == 0))
                if (EditorGUI.DropdownButton(property, new GUIContent(item.PropertyName), FocusType.Keyboard, EditorStyles.toolbarDropDown))
                {
                    var picker = new SearchablePickerPopup<string>("Property", item.propertyNames,
                        entry => GUILayout.Label(entry.value), (index, _) => item.propertyIndex = index);
                    picker.EnableSearch((name, query) => name.IndexOf(query, System.StringComparison.OrdinalIgnoreCase) >= 0);
                    PopupWindow.Show(property, picker);
                }
            var number = new Rect(property.xMax, r.y, r.xMax - property.xMax, r.height);
            item.value = EditorGUI.FloatField(number, item.value);
            float propertyWidth = EditorStyles.toolbarDropDown.CalcSize(new GUIContent(item.PropertyName)).x;
            EditorUtils.OverlayLabel(property, "Property", item.propertyNames.Length > 0 && propertyWidth + 65 < property.width, 180, 15, false);
            EditorUtils.OverlayLabel(number, "Value", !EditorGUIUtility.editingTextField &&
                EditorStyles.numberField.CalcSize(new GUIContent(item.value.ToString())).x + 40 < number.width, 50, 0, false);
            EditorUtils.OverlayLabel(property, "No Valid Properties", item.propertyNames.Length == 0, 145);
        }

        private bool ValidTargets()
        {
            if (!root || states.Count == 0) return false;
            bool populated = false;
            foreach (var item in targets)
            {
                // The list can contain an unused add row. Validate every assigned
                // target before creating any clips, and skip empty rows at write time.
                if (!item.GameObject) continue;
                if (!item.target || !item.IsValid || !item.GameObject.transform.IsChildOf(root)) return false;
                if (!EditorSettings.Instance.advancedQuickToggle.value && item.PropertyName != "m_IsActive" && item.PropertyName != "m_Enabled") return false;
                populated = true;
            }
            if (!populated) return false;
            for (int i = 0; i < states.Count; i++)
            {
                var state = states[i];
                if (!state || state.motion is BlendTree) return false;
                if (mergePerState[i] && state.motion is AnimationClip clip && !ClipBindingEditor.CanEdit(clip)) return false;
            }
            return true;
        }

        internal override void OnCustomConfirm()
        {
            if (!ValidTargets()) return;
            var group = Undo.GetCurrentGroup();
            var written = new System.Collections.Generic.HashSet<AnimationClip>();
            for (int i = 0; i < states.Count; i++)
            {
                var state = states[i];
                var clip = state.motion as AnimationClip;
                if (!mergePerState[i] || !clip)
                {
                    clip = new AnimationClip { name = state.name };
                    var owner = EditorUtility.IsPersistent(state) ? AssetDatabase.LoadAssetAtPath<AnimatorController>(AssetDatabase.GetAssetPath(state)) : null;
                    string folder = EditorSettings.Instance.saveFolder;
                    if (owner) folder += "/Animation Clips/" + EditorUtils.SanitizeFileName(owner.name);
                    var path = EditorUtils.PrepareAssetPath(folder, state.name + ".anim", true);
                    AssetDatabase.CreateAsset(clip, path);
                    Undo.RegisterCreatedObjectUndo(clip, "Create toggle clip");
                    Undo.RecordObject(state, "Assign toggle clip");
                    state.motion = clip;
                    EditorUtility.SetDirty(state);
                }
                if (!written.Add(clip)) continue;
                Undo.RegisterCompleteObjectUndo(clip, "Write toggle curves");
                foreach (var item in targets)
                    if (item.GameObject) WriteCurve(clip, root, item);
                EditorUtility.SetDirty(clip);
            }
            Undo.CollapseUndoOperations(group);
        }

        internal static void WriteCurve(AnimationClip clip, Transform root, ComponentQueue item)
        {
            var path = AnimationUtility.CalculateTransformPath(item.GameObject.transform, root);
            var binding = EditorCurveBinding.FloatCurve(path, item.targetType, item.PropertyName);
            // A keyed pose can have zero duration. Keep it a pose when merging.
            var duration = clip.GetEffectiveLength();
            var curve = duration > 0
                ? EditorUtils.CreateCurve(AnimationUtility.TangentMode.Linear, (0f, item.value), (duration, item.value))
                : new AnimationCurve(new Keyframe(0, item.value));
            AnimationUtility.SetEditorCurve(clip, binding, curve);
        }
    }
}
