using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace DreadScripts.ControllerEditor
{
    internal sealed class ClipBindingEditor : EditorWindow
    {
        [SerializeField] private AnimationClip clip;
        [SerializeField] private Transform root;
        private Vector2 scroll;
        private EditorCurveBinding? editing;
        private string path, property, filter = "";
        private EditorCurveBinding? destination;

        private bool inline;

        internal static void Edit(AnimationClip asset, EditorCurveBinding binding, GameObject avatar, GameObject target = null,
            Rect? anchor = null)
        {
            if (!asset) return;
            var window = anchor.HasValue ? CreateInstance<ClipBindingEditor>() : GetWindow<ClipBindingEditor>("Animation Properties");
            window.inline = anchor.HasValue;
            window.clip = asset;
            window.root = avatar ? avatar.transform : null;
            window.filter = "";
            window.scroll = Vector2.zero;
            window.editing = binding;
            window.destination = null;
            window.path = target && avatar ? AnimationUtility.CalculateTransformPath(target.transform, avatar.transform) : binding.path;
            window.property = binding.propertyName;
            if (anchor.HasValue) window.ShowAsDropDown(anchor.Value, new Vector2(410, 238));
            window.Repaint();
        }

        [MenuItem("DreadTools/Controller Editor/Animation Properties")]
        private static void Open()
        {
            var window = GetWindow<ClipBindingEditor>("Animation Properties");
            var selected = Selection.activeObject;
            window.clip = selected as AnimationClip ?? (selected as UnityEditor.Animations.AnimatorState)?.motion as AnimationClip
                ?? Resources.FindObjectsOfTypeAll<AnimationWindow>().FirstOrDefault()?.animationClip;
            if (Selection.activeTransform) window.root = Selection.activeTransform;
            window.editing = null;
        }

        private void OnGUI()
        {
            using (new EditorGUI.DisabledScope(inline))
            {
                EditorGUI.BeginChangeCheck();
                clip = (AnimationClip)EditorGUILayout.ObjectField("Clip", clip, typeof(AnimationClip), false);
                if (EditorGUI.EndChangeCheck()) editing = null;
            }
            root = (Transform)EditorGUILayout.ObjectField("Avatar root", root, typeof(Transform), true);
            if (!clip) return;
            var s = EditorSettings.Instance;
            if (!inline) filter = EditorGUILayout.TextField(filter, EditorStyles.toolbarSearchField);
            bool editable = s.aw_active && s.aw_enablePropertyEditing && AssetDatabase.IsOpenForEdit(clip)
                && !AssetDatabase.IsSubAsset(clip);
            if (!editable) EditorGUILayout.HelpBox("Editing requires an editable standalone clip and Animation property editing enabled.", MessageType.Info);
            scroll = EditorGUILayout.BeginScrollView(scroll);
            foreach (var binding in Bindings(clip))
            {
                if (inline && (!editing.HasValue || !editing.Value.Equals(binding))) continue;
                var label = $"{binding.path}  /  {binding.type?.Name}  /  {binding.propertyName}";
                if (label.IndexOf(filter, StringComparison.OrdinalIgnoreCase) < 0) continue;
                using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                using (new EditorGUI.DisabledScope(!editable))
                {
                    var row = EditorGUILayout.GetControlRect(false, EditorGUIUtility.singleLineHeight);
                    var e = Event.current;
                    if (editable && row.Contains(e.mousePosition))
                    {
                        if (e.type == EventType.ContextClick)
                        {
                            var menu = new GenericMenu();
                            menu.AddItem(new GUIContent("Edit Property"), false, () =>
                            {
                                destination = null;
                                editing = binding;
                                path = binding.path;
                                property = binding.propertyName;
                                Repaint();
                            });
                            menu.AddItem(new GUIContent("Copy Path"), false, () => EditorGUIUtility.systemCopyBuffer = binding.path);
                            menu.ShowAsContext();
                            e.Use();
                        }
                        if (root && s.aw_enableGameObjectDND && (e.type == EventType.DragUpdated || e.type == EventType.DragPerform)
                            && DragAndDrop.objectReferences.FirstOrDefault() is GameObject go && go.transform.IsChildOf(root))
                        {
                            DragAndDrop.visualMode = DragAndDropVisualMode.Link;
                            if (e.type == EventType.DragPerform)
                            {
                                DragAndDrop.AcceptDrag();
                                destination = null;
                                editing = binding;
                                path = AnimationUtility.CalculateTransformPath(go.transform, root);
                                property = binding.propertyName;
                            }
                            e.Use();
                        }
                    }
                    if (GUI.Button(row, label, EditorStyles.miniButton))
                    {
                        destination = null;
                        editing = binding;
                        path = binding.path;
                        property = binding.propertyName;
                    }
                    if (!editing.HasValue || !editing.Value.Equals(binding)) continue;
                    path = EditorGUILayout.TextField("Path", path);
                    if (root && s.aw_enableGameObjectDND)
                    {
                        var target = (Transform)EditorGUILayout.ObjectField("Retarget to", null, typeof(Transform), true);
                        if (target && target.IsChildOf(root)) path = AnimationUtility.CalculateTransformPath(target, root);
                    }
                    property = EditorGUILayout.TextField("Property", property);
                    var node = !root || string.IsNullOrEmpty(path) ? root : root.Find(path);
                    var componentType = (destination ?? binding).type;
                    if (node && GUILayout.Button($"Choose property ({componentType?.Name})"))
                    {
                        var menu = new GenericMenu();
                        foreach (var candidate in AnimationUtility.GetAnimatableBindings(node.gameObject, root.gameObject)
                            .Where(c => c.isPPtrCurve == binding.isPPtrCurve))
                        {
                            menu.AddItem(new GUIContent($"{candidate.type.Name}/{candidate.propertyName}"), false, () =>
                            {
                                destination = candidate;
                                property = candidate.propertyName;
                                Repaint();
                            });
                        }
                        menu.ShowAsContext();
                    }
                    if (node && typeof(Renderer).IsAssignableFrom(componentType))
                        DrawShaderNames(node, componentType);
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        if (GUILayout.Button("Cancel"))
                        {
                            editing = null;
                            if (inline) Close();
                        }
                        if (!GUILayout.Button("Apply") || string.IsNullOrWhiteSpace(property)) continue;
                        var next = destination ?? binding;
                        next.path = path;
                        next.propertyName = property;
                        bool replace = s.aw_enableOverride && (!s.aw_warnPropertyMerge ||
                            !Bindings(clip).Contains(next) || EditorUtility.DisplayDialog("Replace curve",
                                "Replace the existing destination curve?", "Replace", "Cancel"));
                        if (MoveBinding(clip, binding, next, replace))
                        {
                            editing = null;
                            if (inline) Close();
                        }
                        else ShowNotification(new GUIContent("Missing source, conflicting duplicates or occupied destination"));
                    }
                }
            }
            EditorGUILayout.EndScrollView();
        }

        private void DrawShaderNames(Transform node, Type type)
        {
            if (!node || !(node.GetComponent(type) is Renderer renderer)) return;
            foreach (var material in renderer.sharedMaterials)
            {
                if (!material || !material.shader) continue;
                var shader = material.shader;
                string name = property.Split('.').Skip(1).FirstOrDefault();
                if (string.IsNullOrEmpty(name)) continue;
                int index = shader.FindPropertyIndex(name);
                if (index >= 0)
                    EditorGUILayout.LabelField(material.name, shader.GetPropertyDescription(index));
            }
        }

        private static EditorCurveBinding[] Bindings(AnimationClip asset) =>
            AnimationUtility.GetCurveBindings(asset).Concat(AnimationUtility.GetObjectReferenceCurveBindings(asset)).ToArray();

        // Unity can import duplicate rows for one path/type/property. Its public API
        // exposes only the first. Peel them off a private clone before touching the asset.
        private static bool DuplicatesAgree(AnimationClip asset, EditorCurveBinding from, int count)
        {
            var probe = Instantiate(asset);
            try
            {
                for (int i = 1; i < count; i++)
                {
                    if (from.isPPtrCurve)
                    {
                        AnimationUtility.SetObjectReferenceCurve(probe, from, null);
                        var next = AnimationUtility.GetObjectReferenceCurve(probe, from);
                        if (next == null || !next.SequenceEqual(AnimationUtility.GetObjectReferenceCurve(asset, from))) return false;
                    }
                    else
                    {
                        AnimationUtility.SetEditorCurve(probe, from, null);
                        var next = AnimationUtility.GetEditorCurve(probe, from);
                        var first = AnimationUtility.GetEditorCurve(asset, from);
                        if (next == null || first == null || next.preWrapMode != first.preWrapMode ||
                            next.postWrapMode != first.postWrapMode || !next.keys.SequenceEqual(first.keys)) return false;
                    }
                }
                return true;
            }
            finally { DestroyImmediate(probe); }
        }

        internal static bool MoveBinding(AnimationClip asset, EditorCurveBinding from, EditorCurveBinding to, bool replace)
        {
            var bindings = Bindings(asset);
            if (!bindings.Contains(from) || from.isPPtrCurve != to.isPPtrCurve) return false;
            if (from.Equals(to)) return true;
            if (!replace && bindings.Contains(to)) return false;
            int count = bindings.Count(b => b.Equals(from));
            if (count > 1 && !DuplicatesAgree(asset, from, count)) return false;
            Undo.RegisterCompleteObjectUndo(asset, "Move animation property");
            if (from.isPPtrCurve)
            {
                var keys = AnimationUtility.GetObjectReferenceCurve(asset, from);
                AnimationUtility.SetObjectReferenceCurve(asset, to, keys);
                for (int i = 0; i < count; i++)
                    AnimationUtility.SetObjectReferenceCurve(asset, from, null);
            }
            else
            {
                var curve = AnimationUtility.GetEditorCurve(asset, from);
                AnimationUtility.SetEditorCurve(asset, to, curve);
                for (int i = 0; i < count; i++)
                    AnimationUtility.SetEditorCurve(asset, from, null);
            }
            EditorUtility.SetDirty(asset);
            return true;
        }
    }
}
