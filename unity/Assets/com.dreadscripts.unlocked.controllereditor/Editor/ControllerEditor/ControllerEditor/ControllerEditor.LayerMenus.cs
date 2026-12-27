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

        private static AnimatorControllerLayer ClipboardLayer(AnimatorController destination)
        {
            if (!clipboardController || copiedLayer == null || !copiedLayer.stateMachine) return null;
            // A sync index in the clipboard can go stale after a layer is inserted or removed.
            var current = clipboardController.layers.FirstOrDefault(l => l.stateMachine == copiedLayer.stateMachine);
            if (current == null || (current.syncedLayerIndex >= 0 && clipboardController != destination)) return null;
            return current;
        }

        private static bool CanDeleteLayer(AnimatorController controller, int index) =>
            index > 0 && !controller.layers.Any(layer => layer.syncedLayerIndex == index);

        internal static void LayerCommand(AnimatorController controller, int index, string command)
        {
            if (!controller || index < 0 || index >= controller.layers.Length) return;
            var layer = controller.layers[index];
            switch (command)
            {
                case "Copy":
                    if (!layer.stateMachine) return;
                    clipboardController = controller;
                    copiedLayer = layer;
                    break;
                case "Paste":
                    var pasted = ClipboardLayer(controller);
                    if (pasted != null) InsertLayer(clipboardController, pasted, controller, index);
                    break;
                case "Duplicate":
                    if (!layer.stateMachine) return;
                    InsertLayer(controller, layer, controller, index);
                    break;
                case "Delete":
                    if (!CanDeleteLayer(controller, index) ||
                        !EditorUtility.DisplayDialog("Delete layer", $"Delete {layer.name}?", "Delete", "Cancel")) return;
                    Undo.RegisterCompleteObjectUndo(controller, "Delete layer");
                    AvatarTools.RemoveLayer(controller, index);
                    break;
            }
        }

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
            Add("Delete", () => LayerCommand(controller, index, "Delete"), CanDeleteLayer(controller, index));
            Add("Duplicate", () => LayerCommand(controller, index, "Duplicate"), layer.stateMachine);
            Add("Copy", () => LayerCommand(controller, index, "Copy"), layer.stateMachine);
            Add("Paste", () => LayerCommand(controller, index, "Paste"), ClipboardLayer(controller) != null);

            menu.AddSeparator("");
            void Tag(string name, bool create = false)
            {
                if (!controller || !layer.stateMachine || string.IsNullOrWhiteSpace(name)) return;
                var tag = "_category:" + name.Trim();
                if (create && layer.HasTag(tag)) return;
                Undo.RegisterCompleteObjectUndo(layer.stateMachine, "Edit layer category");
                if (layer.HasTag(tag)) layer.RemoveTag(tag);
                else layer.AddTag(tag);
                EditorUtility.SetDirty(controller);
                RebuildLayerCategories();
            }
            var categories = controller.layers.Where(l => l.stateMachine).SelectMany(GetCategoryTags)
                .Distinct().OrderBy(n => n, StringComparer.Ordinal).ToArray();
            foreach (string category in categories)
                Add("Category Tag/" + category, () => Tag(category), layer.stateMachine, layer.stateMachine && layer.GetTags().Contains("_category:" + category));
            Add("Category Tag/[New Category]", () =>
            {
                var picker = QuickInputWindow.Create("New Category", new[] { QuickInputWindow.FieldType.String },
                    new[] { new GUIContent("Category Name") }, values => Tag((string)values[0], true),
                    values => new[] { string.IsNullOrWhiteSpace((string)values[0]) });
                picker.SetValue(0, EditorUtils.MakeNameUnique("New Category", categories));
                picker.ShowAt(mouse);
            }, layer.stateMachine);
            menu.AddSeparator("");

            var machine = layer.stateMachine;
            void Build(bool all, bool fromAnimator)
            {
                void Generate(Transform root)
                {
                    if (!controller) return;
                    var current = controller.layers;
                    int target = all ? 0 : MaskLayerIndex(current, machine);
                    if (target < 0 || target >= current.Length)
                    {
                        Debug.LogWarning("The mask target layer no longer exists or is ambiguous. Select the layer again.");
                        return;
                    }
                    var mask = all ? EditorUtils.CreateCombinedMask(controller, root) : EditorUtils.CreateMaskForLayer(current[target], root);
                    AssignMask(controller, target, mask, cumulative: all);
                }
                if (!fromAnimator) Generate(null);
                else PickMaskAnimator(mouse, Generate);
            }
            if (index == 0)
            {
                Add("Build Cumulative Mask/From Masks", () => AssignMask(controller, 0, EditorUtils.CreateBaseLayerMask(controller), cumulative: true));
                Add("Build Cumulative Mask/From Layers/From Animator", () => Build(true, true));
                Add("Build Cumulative Mask/From Layers/Generic", () => Build(true, false));
            }
            Add("Build Mask/From Animator", () => Build(false, true), layer.stateMachine);
            Add("Build Mask/Generic", () => Build(false, false), layer.stateMachine);
            menu.ShowAsContext();
        }

        internal static void PickMaskAnimator(Vector2 mouse, Action<Transform> generate)
        {
            var previous = ControllerEditorWindow.targetAnimator;
            if (ControllerEditorWindow.alwaysUseTargetAnimator && previous)
            {
                generate(previous.transform);
                return;
            }

            var picker = QuickInputWindow.Create("Animator QuickInput",
                new[] { QuickInputWindow.FieldType.Object, QuickInputWindow.FieldType.ToggleGroup, QuickInputWindow.FieldType.ToggleGroup },
                new[] { new GUIContent("Target Animator"), new GUIContent("Use Once"), new GUIContent("Always Use") },
                values =>
                {
                    var animator = values[0] as Animator;
                    if (!animator) return;
                    ControllerEditorWindow.targetAnimator = animator;
                    ControllerEditorWindow.alwaysUseTargetAnimator = (bool)values[2];
                    generate(animator.transform);
                }, values => new[] { !(values[0] as Animator), false, false });
            picker.SetObjectType(0, typeof(Animator));
            picker.SetValue(0, previous ? previous : UnityEngine.Object.FindObjectsOfType<Animator>().FirstOrDefault(a => a.avatar));
            picker.SetValue(1, true);
            picker.rowToggles = new[] { false, true, false };
            picker.ShowAt(mouse);
        }

        // The animator picker can stay open while layers are renamed, reordered or removed.
        internal static int MaskLayerIndex(AnimatorControllerLayer[] layers, AnimatorStateMachine machine)
        {
            if (!machine) return -1;
            int match = -1;
            for (int i = 0; i < layers.Length; i++)
            {
                if (layers[i].stateMachine != machine) continue;
                if (match >= 0) return -1;
                match = i;
            }
            return match;
        }

        internal static void AssignMask(AnimatorController controller, int index, AvatarMask mask, string directory = null,
            bool cumulative = false)
        {
            if (!mask) return;
            var layers = controller.layers;
            directory ??= EditorSettings.Instance.saveFolder + "/Generated Masks/" + EditorUtils.SanitizeFileName(controller.name);
            var name = cumulative ? controller.name : layers[index].name;
            string path = EditorUtils.PrepareAssetPath(directory, name + ".mask", true);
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
                AvatarTools.PreserveSelectedLayer(target, () =>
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
                });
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
