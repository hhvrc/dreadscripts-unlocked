using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using VRC.SDK3.Avatars.Components;

namespace DreadScripts.ControllerEditor
{
    internal partial class ControllerEditor
    {
        private const string LipSyncTemplate = "fe30776f2f1bbff469f51d226e870637";
        private static readonly string[] VisemeStates =
            { "Sil", "PP", "FF", "TH", "DD", "KK", "CH", "SS", "NN", "RR", "AA", "EE", "IH", "OH", "OU" };

        internal static IEnumerable<(string name, AnimatorController controller)> Templates()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:AnimatorController"))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
                if (!controller) continue;
                foreach (var label in AssetDatabase.GetLabels(controller))
                    if (label.StartsWith("Template:", StringComparison.Ordinal) && label.Length > 9)
                        yield return (label.Substring(9).Replace('%', ' '), controller);
            }
        }

        internal static void AddBlankLayer(AnimatorController destination)
        {
            var settings = EditorSettings.Instance;
            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            Undo.RegisterCompleteObjectUndo(destination, "Add blank layer");
            var layer = destination.AddLayer(destination.MakeUniqueLayerName("New Layer"),
                settings.defaultLayerWeight.Value, settings.defaultLayerMask.value as AvatarMask);
            Undo.RegisterCreatedObjectUndo(layer.stateMachine, "Add blank layer");
            EditorUtility.SetDirty(destination);
            Undo.CollapseUndoOperations(group);
        }

        private static void ShowLayerTemplates(AnimatorController destination)
        {
            var menu = new GenericMenu();
            menu.AddItem(new GUIContent("Blank Layer"), false, () => AddBlankLayer(destination));
            foreach (var entry in Templates().OrderBy(item => item.name))
            {
                if (entry.controller == destination) continue;
                if (menu.GetItemCount() == 1) menu.AddSeparator("");
                menu.AddItem(new GUIContent(entry.name), false, () =>
                {
                    if (!destination || !entry.controller) return;
                    var avatar = ControllerEditorWindow.targetAnimator
                        ? ControllerEditorWindow.targetAnimator.GetComponent<VRCAvatarDescriptor>() : null;
                    if (!avatar)
                    {
                        var avatars = UnityEngine.Object.FindObjectsOfType<VRCAvatarDescriptor>(true);
                        if (avatars.Length == 1) avatar = avatars[0];
                    }
                    try { AddTemplate(entry.controller, destination, avatar); }
                    catch (Exception error) { EditorUtility.DisplayDialog("Layer template", error.Message, "OK"); }
                });
            }
            menu.ShowAsContext();
        }

        internal static void AddTemplate(AnimatorController template, AnimatorController destination, VRCAvatarDescriptor avatar)
        {
            bool lipSync = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(template)) == LipSyncTemplate;
            if (lipSync && (!avatar || !avatar.VisemeSkinnedMesh || !avatar.VisemeSkinnedMesh.sharedMesh ||
                !avatar.VisemeSkinnedMesh.transform.IsChildOf(avatar.transform) ||
                avatar.VisemeBlendShapes == null || avatar.VisemeBlendShapes.Length < VisemeStates.Length))
                throw new InvalidOperationException("Choose an avatar with a viseme mesh under Settings → Defaults → Other.");
            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            try
            {
                Undo.RegisterCompleteObjectUndo(destination, "Add template layers");
                int first = destination.layers.Length;
                CopySelectedLayers(template, destination, template.layers, "", true);
                if (lipSync)
                {
                    var mesh = avatar.VisemeSkinnedMesh;
                    var path = AnimationUtility.CalculateTransformPath(mesh.transform, avatar.transform);
                    var names = avatar.VisemeBlendShapes.Take(VisemeStates.Length).ToArray();
                    var valid = names.Where(n => !string.IsNullOrEmpty(n) && mesh.sharedMesh.GetBlendShapeIndex(n) >= 0).Distinct().ToArray();
                    if (valid.Length == 0) throw new InvalidOperationException("No mapped visemes exist on the selected mesh.");
                    foreach (var layer in destination.layers.Skip(first))
                        layer.stateMachine.ForEachState(state =>
                        {
                            int index = Array.IndexOf(VisemeStates, state.name);
                            if (index < 0) return;
                            var clip = new AnimationClip { name = "Viseme " + state.name };
                            foreach (string name in valid)
                            {
                                var binding = EditorCurveBinding.FloatCurve(path, typeof(SkinnedMeshRenderer), "blendShape." + name);
                                AnimationUtility.SetEditorCurve(clip, binding,
                                    AnimationCurve.Constant(0, 1f / 60f, name == names[index] ? 100 : 0));
                            }
                            AssetDatabase.AddObjectToAsset(clip, destination);
                            Undo.RegisterCreatedObjectUndo(clip, "Create viseme clip");
                            state.motion = clip;
                            EditorUtility.SetDirty(state);
                        });
                }
                EditorUtility.SetDirty(destination);
                Undo.CollapseUndoOperations(group);
            }
            catch
            {
                Undo.RevertAllDownToGroup(group);
                throw;
            }
        }
    }
}
