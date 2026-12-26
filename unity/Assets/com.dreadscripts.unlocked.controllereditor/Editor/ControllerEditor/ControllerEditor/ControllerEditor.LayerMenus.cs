using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace DreadScripts.ControllerEditor
{
    internal partial class ControllerEditor
    {
        private static AnimatorController clipboardController;

        internal static void LayerMenu(AnimatorController controller, int index)
        {
            if (!controller || index < 0 || index >= controller.layers.Length) return;
            var layer = controller.layers[index];
            var mouse = GUIUtility.GUIToScreenPoint(Event.current.mousePosition);
            var menu = new GenericMenu();
            void Add(string title, GenericMenu.MenuFunction command, bool enabled = true, bool check = false)
            {
                var label = new GUIContent(title);
                if (enabled) menu.AddItem(label, check, command);
                else menu.AddDisabledItem(label);
            }
            Add("Copy", () => { clipboardController = controller; copiedLayer = layer; });
            Add("Duplicate", () => InsertLayer(controller, layer, controller, index));
            Add("Paste", () => InsertLayer(clipboardController, copiedLayer, controller, index),
                clipboardController && copiedLayer != null && copiedLayer.stateMachine);
            Add("Delete", () =>
            {
                if (!EditorUtility.DisplayDialog("Delete layer", $"Delete {layer.name}?", "Delete", "Cancel")) return;
                Undo.RegisterCompleteObjectUndo(controller, "Delete layer");
                AvatarTools.RemoveLayer(controller, index);
            }, index > 0 && !controller.layers.Any(l => l.syncedLayerIndex == index));

            void Tag(string name)
            {
                if (string.IsNullOrWhiteSpace(name)) return;
                var tag = "_category:" + name.Trim();
                Undo.RegisterCompleteObjectUndo(layer.stateMachine, "Edit layer category");
                if (layer.HasTag(tag)) layer.RemoveTag(tag);
                else layer.AddTag(tag);
                EditorUtility.SetDirty(controller);
                RebuildLayerCategories();
            }
            foreach (string category in controller.layers.Where(l => l.stateMachine).SelectMany(GetCategoryTags).Distinct().OrderBy(n => n))
                Add("Category Tag/" + category, () => Tag(category), layer.stateMachine, layer.stateMachine && layer.GetTags().Contains("_category:" + category));
            Add("Category Tag/New category...", () =>
                QuickInputWindow.Create("New Category", new[] { QuickInputWindow.FieldType.String },
                    new[] { new GUIContent("Category name") }, values => Tag((string)values[0])).ShowAt(mouse), layer.stateMachine);

            void Build(bool all, bool fromAnimator)
            {
                void Generate(Transform root)
                {
                    var mask = all ? EditorUtils.CreateCombinedMask(controller, root) : EditorUtils.CreateMaskForLayer(layer, root);
                    AssignMask(controller, index, mask);
                }
                if (!fromAnimator) Generate(null);
                else if (ControllerEditorWindow.alwaysUseTargetAnimator && ControllerEditorWindow.targetAnimator)
                    Generate(ControllerEditorWindow.targetAnimator.transform);
                else
                {
                    var picker = QuickInputWindow.Create("Mask source", new[] { QuickInputWindow.FieldType.Object },
                        new[] { new GUIContent("Animator or root") }, values =>
                        {
                            var target = values[0] is GameObject go ? go.transform : (values[0] as Component)?.transform;
                            if (target) Generate(target);
                        });
                    picker.SetObjectType(0, typeof(UnityEngine.Object));
                    picker.ShowAt(mouse);
                }
            }
            Add("Build Mask/Generic", () => Build(false, false), layer.stateMachine);
            Add("Build Mask/From Animator", () => Build(false, true), layer.stateMachine);
            if (index == 0)
            {
                Add("Build Cumulative Mask/From Masks", () => AssignMask(controller, 0, EditorUtils.CreateBaseLayerMask(controller)));
                Add("Build Cumulative Mask/From Layers/Generic", () => Build(true, false));
                Add("Build Cumulative Mask/From Layers/From Animator", () => Build(true, true));
            }
            menu.ShowAsContext();
        }

        internal static void AssignMask(AnimatorController controller, int index, AvatarMask mask, string directory = null)
        {
            if (!mask) return;
            var layers = controller.layers;
            directory ??= EditorSettings.Instance.saveFolder + "/Generated Masks/" + EditorUtils.SanitizeFileName(controller.name);
            string path = EditorUtils.PrepareAssetPath(directory, layers[index].name + ".mask", true);
            AssetDatabase.CreateAsset(mask, path);
            if (!AssetDatabase.Contains(mask)) throw new InvalidOperationException("Mask creation failed");
            Undo.RegisterCreatedObjectUndo(mask, "Create layer mask");
            Undo.RecordObject(controller, "Assign layer mask");
            layers[index].avatarMask = mask;
            controller.layers = layers;
            EditorUtility.SetDirty(controller);
        }

        internal static void InsertLayer(AnimatorController source, AnimatorControllerLayer layer, AnimatorController target, int after)
        {
            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            Undo.RegisterCompleteObjectUndo(target, "Insert layer");
            try
            {
                var before = target.layers;
                CopySelectedLayers(source, target, new[] { layer }, "", true);
                var layers = target.layers.ToList();
                var added = layers.Last();
                layers.RemoveAt(layers.Count - 1);
                layers.Insert(after + 1, added);
                foreach (var entry in layers)
                    if (entry.syncedLayerIndex > after) entry.syncedLayerIndex++;
                target.layers = layers.ToArray();
                AvatarTools.RepairLoaded(target, before);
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
