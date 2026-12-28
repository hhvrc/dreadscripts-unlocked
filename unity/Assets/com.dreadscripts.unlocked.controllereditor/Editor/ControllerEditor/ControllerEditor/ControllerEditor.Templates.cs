// Reconstructed from: reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/ControllerEditor.cs
//
//   ParameterRenameWindow -> ParameterRenameWindow, line 3924
//     CreateFor      -> Open
//     MakeNameUnique -> Unique
//   RefreshLayerTemplates              -> Templates, line 10501
//   ShowTemplateParameterRenameWindow  -> OpenLayerTemplate, line 10531
//   ImportTemplateLayers               -> AddTemplate, line 10551
//   OnToolbarGUIPost                   -> DrawLayerTemplatePicker, line 13702
//   AddNewLayerPrefix                  -> dissolved into SetLayerNodePositions, line 14071
//
// Line numbers are relative to the decompiled snapshot audited on 2026-12-27; the member names are
// the durable reference.
//
// DELIBERATE DEVIATION
// * Templates searches animator controllers and checks their label. It skips the destination and
//   entries with an empty name. Picker state is held per window and refreshed on pointer entry.
// * A blank layer gets a unique name, the default node positions and Undo. The export adds "New
//   Layer" with only the default weight and mask. Unity's own AddLayer(string) makes the name unique.
// * Import refuses a parameter whose type conflicts, where the export logs a warning and reuses the
//   existing one. The imported conditions are made for the template's type, so the layer would look
//   imported and not work. Import rolls back on failure. The export has no Undo or rollback.
// * Layer names are made unique again after placeholders are expanded. The export makes only the raw
//   name unique, so importing "Toggle/%Toggle%" twice with shared names gives two "Toggle/Toggle"
//   layers. The port names the second "Toggle/Toggle 1". Its state machine keeps the plain name. Unity
//   matches layers by name when it remaps synced layers (LayerControllerView.RemapIndices).
// * All parameters are renamed in one pass. The export renames them in turn, so A to B and then B to C
//   turns A into C as well.
// * TemplateMotions clones motions with a cache and cycle check. It remaps blend parameters on the
//   copy, where the export edits the tree through ReplaceParameterInStateMachine, including a
//   standalone tree that the template shares.
// * Generating viseme clips from an avatar has no counterpart in ImportTemplateLayers. The bundled
//   Lipsync template has empty motions. The export imports it that way; the port refuses it without an
//   avatar that has a viseme mesh, because a layer without motions does nothing. README.md describes the clip generation.
// * The rename window also rejects whitespace-only names. Without a parent window it centres on the
//   main editor window, not on the screen.
//
// SHIPPED BUG
// Turning off "Unique Parameters" in the rename window still makes the names unique, as in the export.
//
// NOTES
// The shipped MakeNameUnique repeats two passes, over the sibling names and then the destination names. Unique tests one
// combined set. Both only move up the same number series, so they stop at the same first free name, and
// MakeNameUnique and its helpers match export 5265-5307.
// Rollback reverts the Undo group and deletes the standalone files it created. CopySelectedLayers
// registers partial clones in a finally block, so they are part of that group. A new, empty
// "Animation Clips/<controller>" folder is left behind.
//
// Audit status: VERIFIED -- the mapped bodies, the unique-name path and the rollback path were compared
// with lines 3991-4142, 12244-12451, 12453-12566 and 15430-15459 (2026-12-28). tests/COVERAGE.md
// records an earlier editor run of tests/TemplateImportProbe.cs that covers rollback, Undo, Redo and
// viseme clips; it was not rerun. The native part of Undo and the shared rewriting in ControllerEditor.Actions.cs are outside
// this comparison.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using DreadScripts.Common;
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
                // Reading labels by GUID avoids loading every controller when the toolbar is hovered.
                foreach (var label in AssetDatabase.GetLabels(new GUID(guid)))
                {
                    if (!label.StartsWith("Template:", StringComparison.Ordinal) || label.Length <= 9) continue;
                    var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(AssetDatabase.GUIDToAssetPath(guid));
                    if (controller)
                        yield return (Regex.Replace(label.Substring(9), "(?<!%)%(?!%)", " ").Replace("%%", "%"), controller);
                    break;
                }
            }
        }

        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<EditorWindow, LayerTemplatePicker>
            LayerTemplatePickers = new System.Runtime.CompilerServices.ConditionalWeakTable<EditorWindow, LayerTemplatePicker>();

        internal static void DrawLayerTemplatePicker(EditorWindow host, Rect rect, AnimatorController destination)
        {
            if (host) LayerTemplatePickers.GetOrCreateValue(host).Draw(rect, destination);
        }

        private sealed class LayerTemplatePicker
        {
            private bool hovered, unique;
            private AnimatorController owner, openedFor;
            private AnimatorController[] templates = Array.Empty<AnimatorController>(), openedTemplates;
            private string[] names = { "Blank Layer" };

            internal void Draw(Rect rect, AnimatorController destination)
            {
                var e = Event.current;
                // Layout supplies a dummy rect. Refresh only on real pointer entry.
                if (e.type == EventType.Repaint || e.type == EventType.MouseDown || e.type == EventType.MouseMove)
                {
                    bool inside = destination && rect.Contains(e.mousePosition);
                    if (inside && (!hovered || owner != destination))
                    {
                        owner = destination;
                        var entries = Templates().Where(item => item.controller != destination).ToArray();
                        templates = entries.Select(item => item.controller).ToArray();
                        names = entries.Select(item => item.name).Prepend("Blank Layer").ToArray();
                    }
                    hovered = inside;
                    if (inside && e.type == EventType.MouseDown)
                    {
                        openedFor = destination;
                        openedTemplates = templates;
                        unique = !e.control && !e.shift;
                    }
                }

                int index = EditorGUI.Popup(rect, -1, names);
                if (index < 0 || !destination || destination != openedFor || openedTemplates == null) return;
                // Unity returns the picked index in a later command event.
                openedFor = null;
                if (index == 0) AddBlankLayer(destination);
                else if (index <= openedTemplates.Length) OpenLayerTemplate(openedTemplates[index - 1], destination, unique);
            }
        }

        private static void OpenLayerTemplate(AnimatorController template, AnimatorController destination, bool unique)
        {
            if (!destination || !template || template == destination) return;
            var avatar = ControllerEditorWindow.targetAnimator
                ? ControllerEditorWindow.targetAnimator.GetComponent<VRCAvatarDescriptor>() : null;
            if (!avatar)
            {
                var avatars = UnityEngine.Object.FindObjectsOfType<VRCAvatarDescriptor>(true);
                if (avatars.Length == 1) avatar = avatars[0];
            }
            ParameterRenameWindow.Open(template, destination, avatar, unique);
        }

        internal static void SetLayerNodePositions(AnimatorStateMachine machine)
        {
            var settings = EditorSettings.Instance;
            machine.entryPosition = settings.defaultEntryPosition.value;
            machine.anyStatePosition = settings.defaultAnyPosition.value;
            machine.exitPosition = settings.defaultExitPosition.value;
        }

        internal static void AddBlankLayer(AnimatorController destination)
        {
            var settings = EditorSettings.Instance;
            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            Undo.RegisterCompleteObjectUndo(destination, "Add blank layer");
            var layer = destination.AddLayer(destination.MakeUniqueLayerName("New Layer"),
                settings.defaultLayerWeight.Value, settings.defaultLayerMask.value as AvatarMask);
            SetLayerNodePositions(layer.stateMachine);
            Undo.RegisterCreatedObjectUndo(layer.stateMachine, "Add blank layer");
            EditorUtility.SetDirty(destination);
            Undo.CollapseUndoOperations(group);
        }

        internal static void ShowLayerTemplates(AnimatorController destination)
        {
            bool unique = Event.current == null || !(Event.current.control || Event.current.shift);
            var menu = new GenericMenu();
            menu.AddItem(new GUIContent("Blank Layer"), false, () => AddBlankLayer(destination));
            foreach (var entry in Templates().OrderBy(item => item.name))
            {
                if (entry.controller == destination) continue;
                if (menu.GetItemCount() == 1) menu.AddSeparator("");
                menu.AddItem(new GUIContent(entry.name), false, () => OpenLayerTemplate(entry.controller, destination, unique));
            }
            menu.ShowAsContext();
        }

        internal static void AddTemplate(AnimatorController template, AnimatorController destination, VRCAvatarDescriptor avatar,
            IDictionary<string, string> mapping = null, int writeDefaults = 0)
        {
            if (!template || !destination || template == destination || !AssetDatabase.IsOpenForEdit(destination))
                throw new InvalidOperationException("Choose a different, editable destination controller.");
            var parameterNames = template.parameters.ToDictionary(p => p.name, p =>
                !Common.AvatarVocabulary.ControllerParameters.Contains(p.name) && mapping != null &&
                mapping.TryGetValue(p.name, out string value) ? value : p.name);
            if (parameterNames.Values.Any(string.IsNullOrWhiteSpace))
                throw new InvalidOperationException("Parameter must not be empty");
            string Expand(string text) => Regex.Replace(text, "%(.+?)%", match =>
                parameterNames.TryGetValue(match.Groups[1].Value, out var name) ? name : match.Groups[1].Value);
            bool lipSync = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(template)) == LipSyncTemplate;
            if (lipSync && (!avatar || !avatar.VisemeSkinnedMesh || !avatar.VisemeSkinnedMesh.sharedMesh ||
                !avatar.VisemeSkinnedMesh.transform.IsChildOf(avatar.transform) ||
                avatar.VisemeBlendShapes == null || avatar.VisemeBlendShapes.Length < VisemeStates.Length))
                throw new InvalidOperationException("Choose an avatar with a viseme mesh under Settings → Defaults → Other.");
            var motions = new TemplateMotions(destination);
            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            try
            {
                Undo.RegisterCompleteObjectUndo(destination, "Add template layers");
                int first = destination.layers.Length;
                foreach (var parameter in template.parameters)
                    AddParameterStrict(destination, parameter, parameterNames[parameter.name]);
                CopySelectedLayers(template, destination, template.layers, "", false, parameterNames, motions);
                // CopyLayer has registered creation. Record the edits that follow so Redo
                // also restores expanded names, Write Defaults and generated visemes.
                Undo.RegisterCompleteObjectUndo(destination, "Configure template layers");
                var layers = destination.layers;
                var taken = new HashSet<string>(layers.Take(first).Select(l => l.name));
                foreach (var layer in layers.Skip(first))
                {
                    layer.name = EditorUtils.MakeNameUnique(Expand(layer.name), taken);
                    taken.Add(layer.name);
                    var machine = layer.stateMachine;
                    Undo.RegisterCompleteObjectUndo(machine, "Configure template state machine");
                    machine.name = Expand(machine.name);
                    EditorUtility.SetDirty(machine);
                    machine.ForEachState(state =>
                    {
                        Undo.RegisterCompleteObjectUndo(state, "Configure template state");
                        state.name = Expand(state.name);
                        if (writeDefaults != 0) state.writeDefaultValues = writeDefaults == 1;
                        EditorUtility.SetDirty(state);
                    });
                }
                destination.layers = layers;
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
                motions.Rollback();
                throw;
            }
        }
    }

    // The original template importer keeps standalone motions in the generated assets
    // folder and embeds copies of sub-assets. One cache spans all imported layers.
    internal sealed class TemplateMotions
    {
        internal readonly Dictionary<AnimationClip, AnimationClip> clips = new Dictionary<AnimationClip, AnimationClip>();
        private readonly Dictionary<BlendTree, BlendTree> trees = new Dictionary<BlendTree, BlendTree>();
        private readonly HashSet<BlendTree> visiting = new HashSet<BlendTree>();
        private readonly List<(string path, string guid)> created = new List<(string, string)>();
        private readonly AnimatorController destination;

        internal TemplateMotions(AnimatorController destination) => this.destination = destination;

        internal void Store(Motion original, Motion copy)
        {
            if (AssetDatabase.IsMainAsset(original))
            {
                string folder = EditorSettings.Instance.saveFolder + "/Animation Clips/" +
                    EditorUtils.SanitizeFileName(destination.name);
                string path = EditorUtils.PrepareAssetPath(folder,
                    original.name + (original is AnimationClip ? ".anim" : ".asset"), true);
                AssetDatabase.CreateAsset(copy, path);
                if (!AssetDatabase.Contains(copy)) throw new InvalidOperationException("Could not create " + path);
                created.Add((path, AssetDatabase.AssetPathToGUID(path)));
            }
            else EditorUtils.AddSubAsset(copy, destination);
            Undo.RegisterCreatedObjectUndo(copy, "Copy template motion");
        }

        internal BlendTree ResolveTree(BlendTree source, Func<string, string> map, Func<Motion, Motion> visit)
        {
            if (trees.TryGetValue(source, out var existing)) return existing;
            if (!visiting.Add(source)) throw new InvalidOperationException("Cyclic template blend tree: " + source.name);
            var children = source.children;
            var x = map(source.blendParameter);
            var y = map(source.blendParameterY);
            bool changed = source.name.StartsWith("T_", StringComparison.Ordinal) ||
                x != source.blendParameter || y != source.blendParameterY;
            for (int i = 0; i < children.Length; i++)
            {
                var child = visit(children[i].motion);
                var direct = map(children[i].directBlendParameter);
                changed |= child != children[i].motion || direct != children[i].directBlendParameter;
                children[i].motion = child;
                children[i].directBlendParameter = direct;
            }
            visiting.Remove(source);
            if (!changed) return trees[source] = source;
            var copy = EditorUtils.CloneSerialized(source);
            copy.blendParameter = x;
            copy.blendParameterY = y;
            copy.children = children;
            Store(source, copy);
            return trees[source] = copy;
        }

        internal void Rollback()
        {
            foreach (var entry in created)
                if (AssetDatabase.AssetPathToGUID(entry.path) == entry.guid)
                    AssetDatabase.DeleteAsset(entry.path);
        }
    }

    internal sealed class ParameterRenameWindow : UtilityWindowBase<ParameterRenameWindow>
    {
        private static readonly string[] Modes = { "No Change", "Force On", "Force Off" };
        private AnimatorController template, destination;
        private VRCAvatarDescriptor avatar;
        internal Dictionary<string, string> names;
        internal int writeDefaults;
        private bool unique;
        internal override string Title => "Parameter Rename";

        internal static ParameterRenameWindow Open(AnimatorController source, AnimatorController target,
            VRCAvatarDescriptor descriptor, bool unique)
        {
            var window = Create();
            window.template = source;
            window.destination = target;
            window.avatar = descriptor;
            window.unique = unique;
            window.names = source.parameters.Where(p => !Common.AvatarVocabulary.ControllerParameters.Contains(p.name))
                .ToDictionary(p => p.name, p => p.name);
            if (unique) window.MakeUnique();
            var size = new Vector2(350, 60 + window.names.Count * (EditorGUIUtility.singleLineHeight + 7));
            var host = AnimatorGraphReflection.GraphAccessors.Tool;
            var center = host ? host.position.center : EditorGUIUtility.GetMainWindowPosition().center;
            window.ShowAt(center - size / 2, size);
            return window;
        }

        private string Unique(string key)
        {
            string name = names[key];
            if (string.IsNullOrWhiteSpace(name) || Common.AvatarVocabulary.ControllerParameters.Contains(name)) return name;
            var taken = destination.parameters.Select(p => p.name)
                .Concat(names.Where(pair => pair.Key != key).Select(pair => pair.Value));
            return EditorUtils.MakeNameUnique(name, taken);
        }

        internal void MakeUnique()
        {
            foreach (var key in names.Keys.ToArray()) names[key] = Unique(key);
        }

        internal override void OnCustomGUI()
        {
            if (!template || !destination || names == null) { canConfirm = false; Close(); return; }
            using (new GUIColorScope(GUIColorScope.ColoringType.BG, unique, Color.green, Color.grey))
            {
                if (GUILayout.Toggle(unique, "Unique Parameters", GUI.skin.button) != unique)
                {
                    unique = !unique;
                    MakeUnique();
                }
            }
            canConfirm = true;
            foreach (var key in names.Keys.ToArray())
            {
                using (new GUILayout.HorizontalScope(EditorStyles.helpBox))
                {
                    string label = key.Length > 17 ? key.Substring(0, 9) + "..." + key.Substring(key.Length - 5) : key;
                    GUILayout.Label(new GUIContent(label, key), GUILayout.Width(125));
                    string name = EditorGUILayout.TextField(names[key]);
                    if (name != names[key])
                    {
                        names[key] = name;
                        if (unique) names[key] = Unique(key);
                    }
                    if (string.IsNullOrWhiteSpace(names[key]))
                    {
                        canConfirm = false;
                        GUILayout.Label(EditorGUIUtility.IconContent("console.warnicon.sml", "|Parameter must not be empty"),
                            GUILayout.Width(18));
                    }
                }
            }
            using (new GUILayout.VerticalScope(EditorStyles.helpBox))
                writeDefaults = EditorGUILayout.Popup("Write Defaults", writeDefaults, Modes);
        }

        internal override void OnCustomConfirm()
        {
            try { ControllerEditor.AddTemplate(template, destination, avatar, names, writeDefaults); }
            catch (Exception error) { EditorUtility.DisplayDialog("Layer template", error.Message, "OK"); }
        }
    }
}
