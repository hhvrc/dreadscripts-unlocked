// Explicit batch-mode integration test for the local avatar project.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HarmonyLib;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.SceneManagement;
using VRC.SDK3.Avatars.Components;

namespace DreadScripts.ControllerEditor
{
    public static class AvatarProjectProbe
    {
        private const string Report = "Library/DreadParityTest_72f8.txt";
        private const string Scratch = "Assets/DreadParityTest_72f8/";
        private static readonly string ScenePath = Environment.GetEnvironmentVariable("DREAD_TEST_SCENE");
        private static readonly string ControllerFolder = Environment.GetEnvironmentVariable("DREAD_TEST_CONTROLLERS");

        private static void Log(string text) => File.AppendAllText(Report, text + Environment.NewLine);

        public static void Run()
        {
            if (!Application.isBatchMode) throw new InvalidOperationException("Use a separate batch session");
            File.WriteAllText(Report, "");
            if (!AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) || !AssetDatabase.IsValidFolder(ControllerFolder) ||
                !AssetDatabase.IsValidFolder(Scratch.TrimEnd('/'))) throw new Exception("Missing avatar project test fixtures");
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene(ScenePath);
            Check();
            TestTemplates();
            if (File.ReadAllText(Report).Contains("FAIL")) throw new Exception("Integration checks failed");
            UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene);
            TestModelScan();
            TestAvatarCopies();
            TestClipMoves();
            ControllerDefaultsSmoke.Run();
            if (File.ReadAllText(Report).Contains("FAIL")) throw new Exception("Round trip failed");
            Log("Regression suite passed");
        }

        private static readonly List<string> samples = new List<string>();

        public static void TestFbx()
        {
            const string path = "Assets/DreadProbeAnimation/MovingCube.fbx";
            var clips = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
                .Where(c => !c.legacy && !c.name.StartsWith("__preview__")).ToArray();
            if (clips.Length == 0) throw new Exception("Missing animated FBX fixture");
            var file = AssetDatabase.GenerateUniqueAssetPath("Assets/FBXTest.controller");
            var controller = AnimatorController.CreateAnimatorControllerAtPath(file);
            try
            {
                var machine = controller.layers[0].stateMachine;
                var found = ClipFolderImport.Scan("Assets/DreadProbeAnimation", machine);
                if (clips.Except(found).Any()) throw new Exception("Missed embedded motion");
                ClipFolderImport.Import(controller, machine, found, true);
                if (clips.Any(clip => machine.states.Count(s => s.state.motion == clip) != 1) ||
                    ClipFolderImport.Scan("Assets/DreadProbeAnimation", machine).Any()) throw new Exception("Duplicate FBX import");
                Debug.Log("Embedded FBX clip discovery, import and duplicate prevention passed");
            }
            finally { AssetDatabase.DeleteAsset(file); }
        }

        private static void TestModelScan()
        {
            foreach (var path in AssetDatabase.FindAssets("t:Model", new[] { "Assets" }).Select(AssetDatabase.GUIDToAssetPath)
                .Where(p => p.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase) && AssetImporter.GetAtPath(p) is ModelImporter importer &&
                    importer.importAnimation && importer.defaultClipAnimations.Length > 0))
            {
                var clip = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
                    .FirstOrDefault(c => !c.legacy && !c.name.StartsWith("__preview__"));
                if (!clip) continue;
                var machine = new AnimatorStateMachine();
                try
                {
                    string folder = path.Substring(0,path.LastIndexOf('/'));
                    if (!ClipFolderImport.Scan(folder, machine).Contains(clip)) throw new Exception("Missing embedded clip in " + path);
                    Log("Embedded FBX clip found by folder scan");
                }
                finally { UnityEngine.Object.DestroyImmediate(machine); }
                return;
            }
            Log("No compatible embedded animation fixture found");
        }

        private static void TestAvatarCopies()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:AnimatorController", new[] { ControllerFolder }))
            {
                var source = AssetDatabase.LoadAssetAtPath<AnimatorController>(AssetDatabase.GUIDToAssetPath(guid));
                var path = AssetDatabase.GenerateUniqueAssetPath(Scratch + "AvatarCopy.controller");
                try
                {
                    var clone = AnimatorController.CreateAnimatorControllerAtPath(path);
                    ControllerEditor.CopySelectedLayers(source, clone, source.layers, "_probe", true);
                    AssetDatabase.SaveAssetIfDirty(clone);
                    AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                    clone = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
                    if (clone.layers.Length != source.layers.Length + 1) throw new Exception("Layer count mismatch");
                    var copies = new List<AnimatorState>();
                    var originals = new List<AnimatorState>();
                    var any = new List<AnimatorStateTransition>();
                    ControllerAudit.Collect(source, originals, any);
                    ControllerAudit.Collect(clone, copies, any);
                    if (copies.Count != originals.Count || copies.Intersect(originals).Any()) throw new Exception("Shared or missing states");
                    int count = 0;
                    foreach (var layer in clone.layers)
                        layer.stateMachine.ForEachTransition(set =>
                        {
                            var edge = set.transition;
                            if (edge.destinationState && !copies.Contains(edge.destinationState))
                                throw new Exception("Transition points outside copy");
                            if (edge.conditions.Any(c => !c.parameter.EndsWith("_probe")))
                                throw new Exception("Condition parameter was not remapped");
                            count++;
                        });
                    int expected = 0;
                    foreach (var layer in source.layers) layer.stateMachine.ForEachTransition(_ => expected++);
                    if (count != expected) throw new Exception($"Transition count {count} expected {expected}");
                    Log($"PASS copy {source.name} layers={source.layers.Length} states={copies.Count} edges={count}");
                }
                finally { AssetDatabase.DeleteAsset(path); }
            }
        }

        private static void TestClipMoves()
        {
            int tested = 0;
            foreach (var path in samples)
            {
                var sample = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<AnimationClip>(path));
                try
                {
                    var bindings = AnimationUtility.GetCurveBindings(sample)
                        .Concat(AnimationUtility.GetObjectReferenceCurveBindings(sample)).ToArray();
                    foreach (var binding in bindings)
                    {
                        var moved = binding;
                        moved.path = "Probe/" + binding.path;
                        if (!ClipBindingEditor.MoveBinding(sample, binding, moved, false))
                            throw new Exception($"Forward move failed for {binding.path} {binding.propertyName}");
                        if (!ClipBindingEditor.MoveBinding(sample, moved, binding, false))
                            throw new Exception($"Return move failed for {binding.path} {binding.propertyName}");
                        if (!(binding.isPPtrCurve ? AnimationUtility.GetObjectReferenceCurveBindings(sample) :
                            AnimationUtility.GetCurveBindings(sample)).Contains(binding)) throw new Exception("Lost binding");
                        if (++tested % 1000 == 0) Log($"Checked {tested} bindings");
                    }
                }
                catch (Exception ex) { Log($"FAIL {path} {ex}"); }
                finally { Undo.ClearUndo(sample); UnityEngine.Object.DestroyImmediate(sample); }
            }
            Log($"Clip binding round trips {tested}");
        }

        private static void TestTemplates()
        {
            var scene = SceneManager.GetActiveScene();
            var avatar = scene.GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<VRCAvatarDescriptor>(true))
                .FirstOrDefault(a => a.VisemeSkinnedMesh && a.VisemeSkinnedMesh.sharedMesh);
            if (avatar)
            {
                Log("Viseme auto-detection " + AvatarTools.Visemes(avatar, false) + "/15");
                var controllers = avatar.baseAnimationLayers.Where(l => l.animatorController is AnimatorController)
                    .Select(l => (AnimatorController)l.animatorController).Distinct().ToArray();
                int rows = 0, machines = 0, fixes = 0;
                foreach (var c in controllers)
                {
                    rows += TransitionSearch.Find(c, "").Count();
                    foreach (var l in c.layers)
                        if (l.stateMachine) l.stateMachine.ForEachStateMachine(m =>
                        {
                            var plan = ControllerBatch.Arrange(m);
                            if (plan.positions.Count != plan.old.Count || plan.Overlaps(plan.positions) != 0) throw new Exception("Layout preview");
                            machines++;
                        });
                    fixes += ControllerBatch.Scan(c.animationClips, avatar.transform, "", "", true).Count(r => r.problem == null);
                }
                Log($"Avatar preview checked {machines} machines, {rows} transitions, {fixes} candidate path changes");
            }
            var templates = ControllerEditor.Templates().Where(t => AssetDatabase.GetAssetPath(t.controller)
                .Contains("com.dreadscripts.unlocked.controllereditor/Controller Templates/")).ToArray();
            if (templates.Length != 13) Log("FAIL template count " + templates.Length);
            foreach (var template in templates)
            {
                var path = AssetDatabase.GenerateUniqueAssetPath(Scratch + "TemplateTest.controller");
                try
                {
                    var target = AnimatorController.CreateAnimatorControllerAtPath(path);
                    ControllerEditor.AddTemplate(template.controller, target, avatar);
                    AssetDatabase.SaveAssetIfDirty(target);
                    if (target.layers.Length != template.controller.layers.Length + 1) throw new Exception("Layer count");
                    if (template.name == "VRC/Lipsync")
                    {
                        var clips = target.layers[1].stateMachine.states.Select(s => s.state.motion as AnimationClip).ToArray();
                        if (clips.Length != 15 || clips.Any(c => !c || AnimationUtility.GetCurveBindings(c).Length == 0))
                            throw new Exception("Missing viseme clips or bindings");
                        Log($"Generated {clips.Length} viseme clips with {AnimationUtility.GetCurveBindings(clips[0]).Length} curves each");
                    }
                    Log("PASS template " + template.name);
                }
                catch (Exception ex) { Log($"FAIL {template.name} {ex}"); }
                finally { AssetDatabase.DeleteAsset(path); }
            }
        }

        private static void Check()
        {
            var scene = SceneManager.GetActiveScene();
            Log($"START {Application.unityVersion} {scene.path} dirty={scene.isDirty}");
            if (HarmonyPatchManager.patchingFailed) Log("FAIL " + HarmonyPatchManager.patchErrorLog);
            var lookup = AccessTools.Method(typeof(Editor).Assembly.GetType("UnityEditor.CustomEditorAttributes"),
                "FindCustomEditorTypeByType");
            foreach (var name in new[] { "PhysBone", "PhysBoneCollider", "ContactSender", "ContactReceiver" })
            {
                var type = AccessTools.TypeByName("VRC" + name);
                var instances = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren(type, true)).ToArray();
                foreach (bool multi in new[] { false, true })
                {
                    var editor = (Type)lookup.Invoke(null, new object[] { type, multi });
                    if (editor?.FullName != "DreadScripts.ADOverhaul." + name + "Editor") Log($"FAIL {name} multi={multi} {editor}");
                }
                Log($"{name} {instances.Length}");
            }

            int controllers = 0, total = 0, transitions = 0, clips = 0, curves = 0, references = 0;
            var states = new List<AnimatorState>();
            var any = new List<AnimatorStateTransition>();
            foreach (var guid in AssetDatabase.FindAssets("t:AnimatorController", new[] { "Assets" }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (path.StartsWith(Scratch)) continue;
                if (!path.EndsWith(".controller", StringComparison.OrdinalIgnoreCase)) continue;
                try
                {
                    var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
                    states.Clear();
                    any.Clear();
                    ControllerAudit.Collect(controller, states, any);
                    total += states.Count;
                    transitions += any.Count + states.Sum(s => s.transitions.Length);
                    controllers++;
                }
                catch (Exception error) { Log($"FAIL {path} {error}"); }
            }
            Log($"Controllers {controllers} states {total} state and Any State transitions {transitions}");
            foreach (var guid in AssetDatabase.FindAssets("t:AnimationClip", new[] { "Assets" }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (path.StartsWith(Scratch)) continue;
                if (!path.EndsWith(".anim", StringComparison.OrdinalIgnoreCase)) continue;
                try
                {
                    var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
                    curves += AnimationUtility.GetCurveBindings(clip).Length;
                    references += AnimationUtility.GetObjectReferenceCurveBindings(clip).Length;
                    samples.Add(path);
                    clips++;
                }
                catch (Exception error) { Log($"FAIL {path} {error}"); }
            }
            Log($"Clips {clips} numeric curves {curves} object curves {references}");
            Log($"FINISHED {scene.path} dirty={scene.isDirty}");
        }
    }
}
