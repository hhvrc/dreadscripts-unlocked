using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace DreadScripts.ControllerEditor
{
    internal partial class QuickToggleWindow
    {
        internal static void Open(AnimatorState[] selection)
        {
            var window = Create();
            window.states = selection.ToList();
            window.targets = Selection.gameObjects.Select(go => new ComponentQueue(go)).ToList();
            if (window.targets.Count == 0) window.targets.Add(new ComponentQueue());
            var animator = Selection.activeGameObject ? Selection.activeGameObject.GetComponentInParent<Animator>() : null;
            if (animator) window.root = animator.transform;
            window.mergePerState = selection.Select(s => MergeByDefault && s.motion is AnimationClip).ToArray();
            window.existingClipCount = selection.Count(s => s.motion is AnimationClip);
            window.hasExistingClips = window.existingClipCount > 0;
            window.RefreshMergeMode();
            window.targetList = new ReorderableListHelper<ComponentQueue>("Targets", "Animated objects",
                window.targets, list => window.targets.Add(new ComponentQueue()), window.DrawTarget);
            window.minSize = new Vector2(490, 210);
            window.ShowUtility();
        }

        private void DrawTarget(Rect r, int i, bool active, bool focused)
        {
            var item = targets[i];
            var field = new Rect(r.x, r.y, r.width * .36f, EditorGUIUtility.singleLineHeight);
            item.GameObject = (GameObject)EditorGUI.ObjectField(field, item.GameObject, typeof(GameObject), true);
            if (!item.GameObject) return;
            field.x = field.xMax + 3;
            field.width = r.width * .24f;
            var options = new[] { "GameObject" }.Concat(item.components.Select(c => c ? c.GetType().Name : "Missing")).ToArray();
            item.ComponentIndex = EditorGUI.Popup(field, item.ComponentIndex + 1, options) - 1;
            field.x = field.xMax + 3;
            if (!item.target || item.propertyNames.Length == 0) return;
            if (AdvancedMode)
                item.propertyIndex = EditorGUI.Popup(field, item.propertyIndex, item.propertyNames);
            else
            {
                int toggle = System.Array.IndexOf(item.propertyNames, item.ComponentIndex < 0 ? "m_IsActive" : "m_Enabled");
                if (toggle < 0)
                {
                    EditorGUI.LabelField(field, "Use Advanced");
                    return;
                }
                item.propertyIndex = toggle;
                EditorGUI.LabelField(field, "Enabled");
            }
            field.x = field.xMax + 3;
            field.width = r.xMax - field.x;
            item.value = item.PropertyName == "m_IsActive" || item.PropertyName == "m_Enabled"
                ? (EditorGUI.Toggle(field, item.IsOn) ? 1f : 0f) : EditorGUI.FloatField(field, item.value);
        }

        private bool ValidTargets()
        {
            return root && targets.Count > 0 && targets.All(t => t.target && t.IsValid &&
                t.GameObject.transform.IsChildOf(root) &&
                (AdvancedMode || t.PropertyName == "m_IsActive" || t.PropertyName == "m_Enabled")) &&
                states.Select((s, i) => s && !(s.motion is BlendTree) &&
                    (!mergePerState[i] || !(s.motion is AnimationClip clip) ||
                     (!AssetDatabase.IsSubAsset(clip) && AssetDatabase.IsOpenForEdit(clip)))).All(valid => valid);
        }

        internal override void OnCustomConfirm()
        {
            if (!ValidTargets()) return;
            var group = Undo.GetCurrentGroup();
            for (int i = 0; i < states.Count; i++)
            {
                var state = states[i];
                var clip = state.motion as AnimationClip;
                if (!mergePerState[i] || !clip)
                {
                    clip = new AnimationClip { name = state.name };
                    var path = EditorUtils.PrepareAssetPath(EditorSettings.Instance.saveFolder, state.name + ".anim", true);
                    AssetDatabase.CreateAsset(clip, path);
                    Undo.RegisterCreatedObjectUndo(clip, "Create toggle clip");
                    Undo.RecordObject(state, "Assign toggle clip");
                    state.motion = clip;
                }
                Undo.RegisterCompleteObjectUndo(clip, "Write toggle curves");
                foreach (var item in targets)
                    WriteCurve(clip, root, item);
                EditorUtility.SetDirty(clip);
            }
            Undo.CollapseUndoOperations(group);
        }

        internal static void WriteCurve(AnimationClip clip, Transform root, ComponentQueue item)
        {
            var path = AnimationUtility.CalculateTransformPath(item.GameObject.transform, root);
            var binding = EditorCurveBinding.FloatCurve(path, item.targetType, item.PropertyName);
            AnimationUtility.SetEditorCurve(clip, binding,
                AnimationCurve.Constant(0, Mathf.Max(clip.length, 1f / clip.frameRate), item.value));
        }
    }
}
