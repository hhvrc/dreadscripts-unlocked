// Stage in the disposable Controller Editor assembly. Never edit a bundled template.
using System;
using System.Linq;
using DreadScripts.Common;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace DreadScripts.ControllerEditor
{
    public static class TemplateImportProbe
    {
        public static void Start(Action<int> done)
        {
            var path = AssetDatabase.GenerateUniqueAssetPath("Assets/TemplateDestination.controller");
            var fixture = AssetDatabase.GenerateUniqueAssetPath("Assets/TemplateSource.controller");
            var prior = Selection.objects;
            var target = AnimatorController.CreateAnimatorControllerAtPath(path);
            var source = AssetDatabase.LoadAssetAtPath<AnimatorController>(
                AssetDatabase.GUIDToAssetPath("e45f0badf3f42c04ca3210721300f18d"));
            ParameterRenameWindow dialog = null;
            double next = EditorApplication.timeSinceStartup + 5;
            try
            {
                target.AddParameter("Toggle", AnimatorControllerParameterType.Bool);
                dialog = ParameterRenameWindow.Open(source, target, null, true);
                EditorApplication.update += Tick;
            }
            catch (Exception error) { Finish(error); }

            void Tick()
            {
                if (EditorApplication.timeSinceStartup < next) return;
                EditorApplication.update -= Tick;
                try
                {
                    if (!dialog || dialog.titleContent.text != "Parameter Rename" ||
                        dialog.names["Toggle"] != "Toggle 1" || target.layers.Length != 1)
                        throw new Exception("Dialog default or early template mutation");
                    Debug.Log("Template dialog " + dialog.position);
                    dialog.names["Toggle"] = "Hat";
                    dialog.writeDefaults = 1;
                    foreach (var kind in new[] { EventType.MouseDown, EventType.MouseUp })
                        dialog.SendEvent(new Event { type = kind, button = 0, clickCount = 1,
                            mousePosition = new Vector2(dialog.position.width / 2, dialog.position.height - 11) });
                    if (target.layers.Length != 2) throw new Exception("Confirm button did not import");
                    Debug.Log("Template dialog Confirm click passed");
                    CheckSimple();
                    Undo.PerformUndo();
                    if (target.layers.Length != 1 || target.parameters.Length != 1)
                        throw new Exception("Undo left template values");
                    Undo.PerformRedo();
                    CheckSimple();
                    AssetDatabase.SaveAssetIfDirty(target);
                    AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                    target = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
                    CheckSimple();
                    Debug.Log("Template Simple unique names, Force On, Undo, Redo and reimport passed");
                    dialog = ParameterRenameWindow.Open(source, target, null, false);
                    if (dialog.names["Toggle"] != "Toggle") throw new Exception("Shared name modifier ignored");
                    dialog.Close();
                    if (target.layers.Length != 2) throw new Exception("Cancelling added a template");
                    CheckCustom();
                    CheckExternal();
                    ControllerDefaultsSmoke.WithTemplateOutput("Assets", CheckBundled);
                    CheckSharedTree();
                    Finish(null);
                }
                catch (Exception error) { Finish(error); }
            }

            void CheckSimple()
            {
                var layer = target.layers.Last();
                var states = layer.stateMachine.states.Select(s => s.state).ToArray();
                var conditions = states.SelectMany(s => s.transitions).SelectMany(t => t.conditions).ToArray();
                if (target.layers.Length != 2 || layer.name != "Toggle/Hat" || layer.stateMachine.name != "Toggle/Hat" ||
                    !states.Any(s => s.name == "Hat On") || !states.Any(s => s.name == "Hat Off") ||
                    states.Any(s => !s.writeDefaultValues) || !conditions.Any() || conditions.Any(c => c.parameter != "Hat") ||
                    target.parameters.Count(p => p.name == "Hat") != 1 || source.layers.Single().name != "Toggle/%Toggle%")
                    throw new Exception($"Simple import mismatch: {layer.name}, {layer.stateMachine.name}, " +
                        string.Join(",", states.Select(s => s.name)) + " conditions=" + conditions.Length);
            }

            void CheckSharedTree()
            {
                var custom = AssetDatabase.LoadAssetAtPath<AnimatorController>(fixture);
                var layer = custom.layers[0];
                var parent = new BlendTree { name = "Shared parent" };
                var child = new BlendTree { name = "Shared child" };
                AssetDatabase.AddObjectToAsset(parent, custom);
                AssetDatabase.AddObjectToAsset(child, custom);
                parent.AddChild(child);
                layer.stateMachine.AddState("First").motion = parent;
                layer.stateMachine.AddState("Second").motion = parent;
                var created = new System.Collections.Generic.List<UnityEngine.Object>();
                var copy = EditorUtils.CopyLayer(layer, target, created: created);
                var states = copy.stateMachine.states.ToDictionary(c => c.state.name, c => c.state.motion);
                var copied = states["First"] as BlendTree;
                var count = created.OfType<BlendTree>().Count();
                if (!copied || states["Second"] != copied || copied == parent || count != 2 ||
                    !created.Contains(copied.children.Single().motion) || parent.children.Single().motion != child)
                    throw new Exception($"Shared tree copy created {count} trees or lost identity");
                Debug.Log("Shared nested tree copied exactly once per asset");
            }

            void CheckCustom()
            {
                var custom = AnimatorController.CreateAnimatorControllerAtPath(fixture);
                custom.AddParameter("Weight", AnimatorControllerParameterType.Float);
                custom.AddParameter("IsLocal", AnimatorControllerParameterType.Bool);
                custom.AddParameter("Unused", AnimatorControllerParameterType.Int);
                var clip = new AnimationClip { name = "T_Drive" };
                AssetDatabase.AddObjectToAsset(clip, custom);
                AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("", typeof(Animator), "Weight"),
                    AnimationCurve.Constant(0, 1, .75f));
                var machine = custom.layers[0].stateMachine;
                var a = machine.AddState("%Weight%");
                var b = machine.AddStateMachine("Nested").AddState("B");
                a.motion = b.motion = clip;
                a.writeDefaultValues = b.writeDefaultValues = true;
                a.speedParameter = "Weight";
                a.speedParameterActive = true;
                dialog = ParameterRenameWindow.Open(custom, target, null, true);
                if (dialog.names.ContainsKey("IsLocal")) throw new Exception("Reserved parameter editable");
                dialog.names["Weight"] = "Strength";
                dialog.writeDefaults = 2;
                dialog.Confirm();
                var imported = target.layers.Last().stateMachine;
                var state = imported.states.Single().state;
                var nested = imported.stateMachines.Single().stateMachine.states.Single().state;
                var local = state.motion as AnimationClip;
                if (!local || local == clip || nested.motion != local || state.speedParameter != "Strength" ||
                    state.name != "Strength" || state.writeDefaultValues || nested.writeDefaultValues ||
                    !target.parameters.Any(p => p.name == "IsLocal") || !target.parameters.Any(p => p.name == "Unused") ||
                    AnimationUtility.GetCurveBindings(local).Single().propertyName != "Strength" ||
                    AnimationUtility.GetCurveBindings(clip).Single().propertyName != "Weight" ||
                    !a.writeDefaultValues || !b.writeDefaultValues)
                    throw new Exception("Custom import changed the template or missed a reference");
                Debug.Log("Template Force Off, reserved and unused parameters, nested state and isolated shared clip passed");
            }

            void CheckExternal()
            {
                string guid = AssetDatabase.CreateFolder("Assets", "TemplateMotion" + Guid.NewGuid().ToString("N"));
                string folder = AssetDatabase.GUIDToAssetPath(guid);
                if (string.IsNullOrEmpty(folder)) throw new Exception("Failed to create scratch folder");
                string priorFolder = EditorSettings.Instance.saveFolder;
                bool suppressed = SettingsPersistence.suppressSave;
                try
                {
                    SettingsPersistence.suppressSave = true;
                    EditorSettings.Instance.saveFolder.Value = folder;
                    var custom = AnimatorController.CreateAnimatorControllerAtPath(folder + "/External.controller");
                    custom.AddParameter("Drive", AnimatorControllerParameterType.Float);
                    var clip = new AnimationClip { name = "Drive" };
                    AssetDatabase.CreateAsset(clip, folder + "/Drive.anim");
                    AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("", typeof(Animator), "Drive"),
                        AnimationCurve.Constant(0, 1, .8f));
                    var forced = new AnimationClip { name = "T_Pose" };
                    AssetDatabase.CreateAsset(forced, folder + "/T_Pose.anim");
                    var shared = new AnimationClip { name = "Shared" };
                    AssetDatabase.CreateAsset(shared, folder + "/Shared.anim");
                    var tree = new BlendTree { name = "ExternalTree", blendParameter = "Drive" };
                    tree.AddChild(clip);
                    tree.AddChild(shared);
                    AssetDatabase.CreateAsset(tree, folder + "/ExternalTree.asset");
                    var machine = custom.layers[0].stateMachine;
                    machine.AddState("Tree").motion = tree;
                    machine.AddState("Drive").motion = clip;
                    machine.AddState("Pose").motion = forced;
                    var untouched = new BlendTree { name = "Unchanged", blendParameter = "Existing" };
                    untouched.AddChild(shared);
                    AssetDatabase.CreateAsset(untouched, folder + "/Unchanged.asset");
                    machine.AddState("Shared").motion = untouched;
                    var output = folder + "/Animation Clips/" + target.name + "/";
                    var sentinel = new AnimationClip();
                    AssetDatabase.CreateAsset(sentinel, EditorUtils.PrepareAssetPath(output, "Drive.anim", true));
                    var priorLayers = target.layers.Length;
                    ControllerEditor.AddTemplate(custom, target, null,
                        new System.Collections.Generic.Dictionary<string, string> { ["Drive"] = "DriveCopy" });
                    Verify();
                    Undo.PerformUndo();
                    if (target.layers.Length != priorLayers) throw new Exception("External template Undo failed");
                    Undo.PerformRedo();
                    Verify();
                    AssetDatabase.SaveAssetIfDirty(target);
                    AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                    target = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
                    Verify();
                    Debug.Log("Standalone template motions, shared references, unique paths, Undo, Redo and reimport passed");

                    // A later layer can fail after the first already copied external motions.
                    var collision = new AnimationClip { name = "Conflict" };
                    AssetDatabase.AddObjectToAsset(collision, custom);
                    foreach (string name in new[] { "Drive", "Occupied" })
                        AnimationUtility.SetEditorCurve(collision, EditorCurveBinding.FloatCurve("", typeof(Animator), name),
                            AnimationCurve.Constant(0, 1, 1));
                    custom.AddLayer("Conflict");
                    custom.layers.Last().stateMachine.AddState("Conflict").motion = collision;
                    var before = AssetDatabase.FindAssets("", new[] { output.TrimEnd('/') }).OrderBy(id => id).ToArray();
                    var count = target.layers.Length;
                    try
                    {
                        ControllerEditor.AddTemplate(custom, target, null,
                            new System.Collections.Generic.Dictionary<string, string> { ["Drive"] = "Occupied" });
                        throw new Exception("Conflicting animated parameters accepted");
                    }
                    catch (InvalidOperationException e) when (e.Message.Contains("Animated parameter collision")) { }
                    if (target.layers.Length != count || target.parameters.Any(p => p.name == "Occupied") ||
                        !before.SequenceEqual(AssetDatabase.FindAssets("", new[] { output.TrimEnd('/') }).OrderBy(id => id)))
                        throw new Exception("Partial template import left layers, parameters or standalone assets");
                    Verify();
                    Debug.Log("Failed template import rolled back standalone assets, parameters and layers");

                    void Verify()
                    {
                        var states = target.layers.Last().stateMachine.states.ToDictionary(c => c.state.name, c => c.state.motion);
                        var imported = states["Tree"] as BlendTree;
                        var drive = states["Drive"] as AnimationClip;
                        var pose = states["Pose"];
                        if (!imported || !drive || !pose || imported == tree || pose == forced || drive == clip || drive == sentinel ||
                            states["Shared"] != untouched || imported.children[0].motion != drive ||
                            imported.children[1].motion != shared || imported.blendParameter != "DriveCopy" ||
                            tree.blendParameter != "Drive" || tree.children[0].motion != clip ||
                            AssetDatabase.GetAssetPath(imported) != output + "ExternalTree.asset" ||
                            AssetDatabase.GetAssetPath(pose) != output + "T_Pose.anim" ||
                            AssetDatabase.GetAssetPath(drive) != output + "Drive 1.anim" ||
                            AssetDatabase.LoadAssetAtPath<AnimationClip>(output + "Drive.anim") != sentinel ||
                            AnimationUtility.GetCurveBindings(drive).Single().propertyName != "DriveCopy" ||
                            AnimationUtility.GetCurveBindings(clip).Single().propertyName != "Drive")
                            throw new Exception("External template motion references or generated paths changed");
                    }
                }
                finally
                {
                    EditorSettings.Instance.saveFolder.Value = priorFolder;
                    SettingsPersistence.suppressSave = suppressed;
                    if (AssetDatabase.AssetPathToGUID(folder) == guid) AssetDatabase.DeleteAsset(folder);
                }
            }

            void CheckBundled()
            {
                var actor = new GameObject("Template avatar");
                actor.SetActive(false);
                var mesh = new Mesh { vertices = new[] { Vector3.zero } };
                try
                {
                    var avatar = actor.AddComponent<VRC.SDK3.Avatars.Components.VRCAvatarDescriptor>();
                    avatar.VisemeSkinnedMesh = actor.AddComponent<SkinnedMeshRenderer>();
                    avatar.VisemeBlendShapes = Enumerable.Range(0, 15).Select(i => "Shape" + i).ToArray();
                    foreach (string shape in avatar.VisemeBlendShapes)
                        mesh.AddBlendShapeFrame(shape, 100, new[] { Vector3.up }, null, null);
                    avatar.VisemeSkinnedMesh.sharedMesh = mesh;
                    var bundled = ControllerEditor.Templates().Where(entry => AssetDatabase.GetAssetPath(entry.controller)
                        .Contains("com.dreadscripts.unlocked.controllereditor/Controller Templates/")).ToArray();
                    if (bundled.Length != 13) throw new Exception("Bundled template count " + bundled.Length);
                    foreach (var entry in bundled)
                    {
                        string copyPath = AssetDatabase.GenerateUniqueAssetPath("Assets/TemplateCopy.controller");
                        try
                        {
                            var copy = AnimatorController.CreateAnimatorControllerAtPath(copyPath);
                            ControllerEditor.AddTemplate(entry.controller, copy, avatar);
                            if (copy.layers.Length != 1 + entry.controller.layers.Length ||
                                entry.controller.parameters.Any(p => !copy.parameters.Any(q => q.name == p.name && q.type == p.type)))
                                throw new Exception("Missing parameters or layers for " + entry.name);
                            if (entry.name == "VRC/Lipsync")
                            {
                                var clips = copy.layers[1].stateMachine.states.Select(s => s.state.motion as AnimationClip).ToArray();
                                if (clips.Length != 15 || clips.Any(c => !c || AnimationUtility.GetCurveBindings(c).Length != 15))
                                    throw new Exception("Viseme generation failed");
                                Debug.Log("Template Lipsync generated 15 clips with 15 curves each");
                            }
                        }
                        finally { AssetDatabase.DeleteAsset(copyPath); }
                    }
                    Debug.Log("All 13 bundled templates retained parameters and layer counts");
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(actor);
                    UnityEngine.Object.DestroyImmediate(mesh);
                }
            }

            void Finish(Exception error)
            {
                EditorApplication.update -= Tick;
                if (dialog) dialog.Close();
                Selection.objects = prior;
                AssetDatabase.DeleteAsset(path);
                AssetDatabase.DeleteAsset(fixture);
                if (error != null) Debug.LogException(error);
                done(error == null ? 0 : 1);
            }
        }
    }
}
