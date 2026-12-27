// Reconstructed from: e19f263:unity/Assets/com.dreadscripts.unlocked.controllereditor/Editor/ControllerEditor/ClipFolderImport.cs
//
// NOTES
// Folder import for clips and trigger transitions. Local implementation without a one-to-one export mapping.
// Audit status: UNAUDITED

using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace DreadScripts.ControllerEditor
{
    internal sealed class ClipFolderImport : EditorWindow
    {
        [SerializeField] private AnimatorController controller;
        [SerializeField] private AnimatorStateMachine machine;
        private DefaultAsset folder;
        private bool triggers;
        private Vector2 scroll;
        private AnimationClip[] clips = Array.Empty<AnimationClip>();

        internal static void Open(AnimatorController controller, AnimatorStateMachine machine)
        {
            var window = CreateInstance<ClipFolderImport>();
            window.controller = controller;
            window.machine = machine;
            window.titleContent = new GUIContent("Import clips");
            window.ShowUtility();
        }

        internal static AnimationClip[] Scan(string path, AnimatorStateMachine machine)
        {
            if (!AssetDatabase.IsValidFolder(path)) return Array.Empty<AnimationClip>();
            var used = machine.states.Select(s => s.state.motion).ToHashSet();
            return AssetDatabase.FindAssets("t:AnimationClip t:Model", new[] { path })
                .Select(AssetDatabase.GUIDToAssetPath).Distinct().OrderBy(p => p, StringComparer.Ordinal)
                .SelectMany(AssetDatabase.LoadAllAssetsAtPath).OfType<AnimationClip>()
                .Where(c => c && !c.legacy && !c.name.StartsWith("__preview__") && !used.Contains(c))
                .Distinct().ToArray();
        }

        internal static void Import(AnimatorController controller, AnimatorStateMachine machine, AnimationClip[] clips, bool triggers)
        {
            Common.UndoGroup.Run(() =>
            {
                Undo.RegisterCompleteObjectUndo(new UnityEngine.Object[] { controller, machine }, "Import clips");
                var used = machine.states.Select(s => s.state.motion).ToHashSet();
                float y = machine.states.Length == 0 ? 100 : machine.states.Max(s => s.position.y) + 80;
                int count = 0;
                var routes = machine.anyStateTransitions.ToList();
                foreach (var clip in clips)
                {
                    if (!clip || !used.Add(clip)) continue;
                    var state = machine.AddState(machine.MakeUniqueStateName(clip.name),
                        new Vector3(300 + 260 * (count % 4), y + 80 * (count / 4)));
                    count++;
                    state.motion = clip;
                    if (!triggers) continue;
                    string parameter = controller.MakeUniqueParameterName(state.name);
                    controller.AddParameter(parameter, AnimatorControllerParameterType.Trigger);
                    var edge = new AnimatorStateTransition
                    {
                        destinationState = state,
                        hideFlags = HideFlags.HideInHierarchy,
                        hasFixedDuration = true,
                        duration = .25f,
                        exitTime = .75f,
                        canTransitionToSelf = false,
                        hasExitTime = false
                    };
                    edge.AddCondition(AnimatorConditionMode.If, 0, parameter);
                    if (AssetDatabase.Contains(machine)) AssetDatabase.AddObjectToAsset(edge, machine);
                    Undo.RegisterCreatedObjectUndo(edge, "Import clip trigger");
                    routes.Add(edge);
                }
                if (routes.Count != machine.anyStateTransitions.Length)
                {
                    // Register the array after the edges so Redo restores all targets
                    // before Unity deserializes and prunes missing references.
                    Undo.RegisterCompleteObjectUndo(machine, "Import clip triggers");
                    machine.anyStateTransitions = routes.ToArray();
                }
            });
        }

        private void OnGUI()
        {
            if (!machine || !controller) return;
            GUILayout.Label(controller.name + " / " + machine.name, EditorStyles.boldLabel);
            EditorGUI.BeginChangeCheck();
            folder = (DefaultAsset)EditorGUILayout.ObjectField("Folder", folder, typeof(DefaultAsset), false);
            bool changed = EditorGUI.EndChangeCheck();
            if (GUILayout.Button("Rescan") || changed)
                clips = Scan(AssetDatabase.GetAssetPath(folder), machine);
            bool root = controller.layers.Any(l => l.stateMachine == machine);
            using (new EditorGUI.DisabledScope(!root))
                triggers = GUILayout.Toggle(triggers && root, "Create Any State triggers (root only)");
            scroll = EditorGUILayout.BeginScrollView(scroll);
            foreach (var clip in clips)
                if (clip) GUILayout.Label(new GUIContent(clip.name, AssetDatabase.GetAssetPath(clip)));
            EditorGUILayout.EndScrollView();
            using (new EditorGUI.DisabledScope(clips.Length == 0))
                if (GUILayout.Button(clips.Length == 1 ? "Create 1 state" : $"Create {clips.Length} states"))
                {
                    Import(controller, machine, clips, triggers && root);
                    Close();
                }
        }
    }
}
