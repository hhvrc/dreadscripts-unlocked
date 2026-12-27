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
using VRC.SDK3.Dynamics.PhysBone.Components;
using UnityEditor.SceneManagement;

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
            var folder = Scratch.TrimEnd('/');
            bool created = !AssetDatabase.IsValidFolder(folder);
            if (created && AssetDatabase.GUIDToAssetPath(AssetDatabase.CreateFolder("Assets", Path.GetFileName(folder))) != folder)
                throw new Exception("Could not create the integration scratch folder");
            var before = new HashSet<string>(AssetDatabase.GetAllAssetPaths().Where(p => p.StartsWith("Assets/")));
            try
            {
                RunChecks();
                var after = new HashSet<string>(AssetDatabase.GetAllAssetPaths().Where(p => p.StartsWith("Assets/")));
                if (!before.SetEquals(after))
                    throw new Exception("Asset inventory changed: " + string.Join(", ", after.Except(before).Concat(before.Except(after))));
                Log($"Asset inventory unchanged across {before.Count} paths");
            }
            finally
            {
                if (created && Directory.Exists(folder) && !Directory.EnumerateFileSystemEntries(folder).Any())
                    AssetDatabase.DeleteAsset(folder);
            }
        }

        static void RunChecks()
        {
            File.WriteAllText(Report, "");
            if (!AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) || !AssetDatabase.IsValidFolder(ControllerFolder) ||
                !AssetDatabase.IsValidFolder(Scratch.TrimEnd('/'))) throw new Exception("Missing avatar project test fixtures");
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene(ScenePath);
            Check();
            ControllerDefaultsSmoke.WithTemplateOutput(Scratch.TrimEnd('/'), TestTemplates);
            if (File.ReadAllText(Report).Contains("FAIL")) throw new Exception("Integration checks failed");
            TestPreviewCopy();
            UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene);
            TestModelScan();
            ControllerDefaultsSmoke.WithTemplateOutput(Scratch.TrimEnd('/'), TestAvatarCopies);
            TestClipMoves();
            ControllerDefaultsSmoke.Run();
            if (File.ReadAllText(Report).Contains("FAIL")) throw new Exception("Round trip failed");
            Log("Regression suite passed");
        }

        static void TestPreviewCopy()
        {
            var dynamics = AccessTools.TypeByName("DreadScripts.ADOverhaul.ADOverhaul");
            var toggle = AccessTools.Method(dynamics, "ToggleTestMode");
            var apply = AccessTools.Method(dynamics, "ApplyPendingChanges");
            var scalar = AccessTools.Method(AccessTools.TypeByName("DreadScripts.ADOverhaul.PhysBoneEditor"), "ApplyScalar");
            var path = AssetDatabase.GenerateUniqueAssetPath(Scratch + "PreviewCopy.unity");
            if (!AssetDatabase.CopyAsset(ScenePath, path)) throw new Exception("Could not copy preview scene");
            try
            {
                var scene = EditorSceneManager.OpenScene(path);
                VRCPhysBone[] AllBones(Scene loaded) => loaded.GetRootGameObjects()
                    .SelectMany(go => go.GetComponentsInChildren<VRCPhysBone>(true)).ToArray();
                var originalRoots = scene.GetRootGameObjects();
                var activation = originalRoots.Select(go => go.activeSelf).ToArray();
                var bones = AllBones(scene);
                if (bones.Length < 2) throw new Exception("Need two PhysBones for preview");
                var before = bones.Select(b => b.pull).ToArray();
                var selected = bones.GroupBy(b => b.transform.root).Select(group => group.First()).ToArray();
                var second = selected.Length > 1 ? Array.IndexOf(bones, selected[1]) : 1;
                var expected = before.ToArray();
                Selection.objects = selected.Select(b => b.gameObject).ToArray();
                toggle.Invoke(null, null);
                var map = (System.Collections.IDictionary)AccessTools.Field(dynamics, "originalToClone").GetValue(null);
                var clones = bones.Select(b => (VRCPhysBone)map[b]).ToArray();
                if (clones.Any(c => !c)) throw new Exception("Missing avatar preview clone");
                foreach (int i in new[] { 0, second })
                {
                    expected[i] = before[i] < .5f ? .81f : .19f;
                    scalar.Invoke(null, new object[] { clones, clones[i], "pull", expected[i], 0f, 1f, true, true });
                }
                var radius = bones[0].radius == .017f ? .019f : .017f;
                using (var sourceEdit = new SerializedObject(bones[0]))
                {
                    sourceEdit.FindProperty("radius").floatValue = radius;
                    sourceEdit.ApplyModifiedProperties();
                }
                Undo.FlushUndoRecordObjects();
                Undo.IncrementCurrentGroup();
                apply.Invoke(null, new object[] { new UnityEngine.Object[] { clones[0] } });
                if (bones[0].pull != expected[0] || bones[second].pull != before[second] || bones[0].radius != radius) throw new Exception("Avatar selected Apply scope");
                Undo.FlushUndoRecordObjects();
                Undo.PerformUndo();
                var dirty = (System.Collections.IDictionary)AccessTools.Field(dynamics, "cloneHasUnappliedChanges").GetValue(null);
                if (bones[0].radius != radius || !before.SequenceEqual(bones.Select(b => b.pull)) || clones.Where((c, i) => (bool)dirty[c] != (i == 0 || i == second)).Any())
                    throw new Exception("Avatar Apply Undo did not isolate both pending edits");
                apply.Invoke(null, new object[] { null });
                if (!EditorSceneManager.SaveScene(scene, path) || selected.Any(b => b.transform.root.gameObject.activeSelf))
                    throw new Exception("Avatar save interrupted live preview");
                toggle.Invoke(null, null);
                if (clones.Any(c => c) || !activation.SequenceEqual(originalRoots.Select(go => go.activeSelf)))
                    throw new Exception("Avatar copy stop failed");
                var reopened = EditorSceneManager.OpenScene(path);
                if (!activation.SequenceEqual(reopened.GetRootGameObjects().Select(go => go.activeSelf)) ||
                    !AllBones(reopened).Select(b => b.pull).SequenceEqual(expected))
                    throw new Exception("Avatar preview writeback changed after reopening copy");
                if (AllBones(reopened).First().radius != radius)
                    throw new Exception("Preview overwrote concurrent source radius in avatar copy");
                Log("Avatar concurrent radius survived Apply, Undo, Apply All and reload");
                Log($"Avatar preview saved during testing across {selected.Length} roots with original activation intact");
                Log($"Avatar preview Apply, Undo, Apply All, Stop and reload passed for {bones.Length} PhysBones");
            }
            finally
            {
                if ((bool)AccessTools.Field(dynamics, "isTesting").GetValue(null)) toggle.Invoke(null, null);
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
                AssetDatabase.DeleteAsset(path);
            }
        }

        private static readonly List<string> samples = new List<string>();

        public static void TestFbx()
        {
            const string path = "Assets/DreadProbeAnimation/MovingCube.fbx";
            var clips = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
                .Where(c => !c.legacy && !c.name.StartsWith("__preview__")).ToArray();
            if (clips.Length == 0) throw new Exception("Missing animated FBX fixture");
            var folder = AssetDatabase.GUIDToAssetPath(AssetDatabase.CreateFolder("Assets", "FbxProbe" + Guid.NewGuid().ToString("N")));
            if (string.IsNullOrEmpty(folder)) throw new Exception("Missing FBX probe folder");
            var file = folder + "/FBXTest.controller";
            var controller = AnimatorController.CreateAnimatorControllerAtPath(file);
            try
            {
                var machine = controller.layers[0].stateMachine;
                var found = ClipFolderImport.Scan("Assets/DreadProbeAnimation", machine);
                if (clips.Except(found).Any()) throw new Exception("Missed embedded motion");
                ClipFolderImport.Import(controller, machine, found, true);
                if (clips.Any(clip => machine.states.Count(s => s.state.motion == clip) != 1) ||
                    ClipFolderImport.Scan("Assets/DreadProbeAnimation", machine).Any()) throw new Exception("Duplicate FBX import");
                var original = clips[0];
                var flags = original.hideFlags;
                var state = machine.states.Single(s => s.state.motion == original).state;
                MotionEmbedMenu.ExtractMotion(state);
                var copy = state.motion as AnimationClip;
                var copyPath = AssetDatabase.GetAssetPath(copy);
                if (!copy || copy == original || !copyPath.StartsWith(folder + "/", StringComparison.Ordinal) ||
                    !ClipBindingEditor.CanEdit(copy)) throw new Exception("Extracted FBX clip is not editable");
                AssetDatabase.ImportAsset(copyPath, ImportAssetOptions.ForceSynchronousImport);
                if (!ClipBindingEditor.CanEdit(AssetDatabase.LoadAssetAtPath<AnimationClip>(copyPath)) ||
                    original.hideFlags != flags || AssetDatabase.GetAssetPath(original) != path)
                    throw new Exception("FBX extraction lost editability or modified the original");
                Debug.Log("Editable FBX extraction survived reimport");
                Debug.Log("Embedded FBX clip discovery, import and duplicate prevention passed");
            }
            finally { AssetDatabase.DeleteAsset(folder); }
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
            var simple = AssetDatabase.LoadAssetAtPath<AnimatorController>(
                AssetDatabase.GUIDToAssetPath("e45f0badf3f42c04ca3210721300f18d"));
            if (!simple) throw new Exception("Missing Toggle/Simple fixture");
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
                    var actualNames = new List<string>();
                    var expectedNames = new List<string>();
                    int count = 0;
                    foreach (var layer in clone.layers)
                        layer.stateMachine.ForEachTransition(set =>
                        {
                            var edge = set.transition;
                            if (edge.destinationState && !copies.Contains(edge.destinationState))
                                throw new Exception("Transition points outside copy");
                            actualNames.AddRange(edge.conditions.Select(c => c.parameter));
                            count++;
                        });
                    int expected = 0;
                    foreach (var layer in source.layers)
                        layer.stateMachine.ForEachTransition(set =>
                        {
                            foreach (var condition in set.transition.conditions)
                            {
                                var name = condition.parameter;
                                expectedNames.Add(string.IsNullOrEmpty(name) || Common.AvatarVocabulary.ControllerParameters.Contains(name)
                                    ? name : name + "_probe");
                            }
                            expected++;
                        });
                    if (count != expected) throw new Exception($"Transition count {count} expected {expected}");
                    if (!actualNames.OrderBy(x => x, StringComparer.Ordinal).SequenceEqual(expectedNames.OrderBy(x => x, StringComparer.Ordinal)))
                        throw new Exception("Condition parameters differ from the expected suffix mapping");
                    // Reuse the isolated copy to check that forcing defaults on template states
                    // does not change the avatar's existing layers, parameters or Write Defaults.
                    var previous = copies.Select(state => (state.name, state.writeDefaultValues)).ToArray();
                    var parameters = clone.parameters.Select(p => (p.name, p.type)).ToArray();
                    var layerNames = clone.layers.Select(l => l.name).ToArray();
                    string toggle = EditorUtils.MakeNameUnique("Fixture Toggle", clone.parameters.Select(p => p.name));
                    ControllerEditor.AddTemplate(simple, clone, null,
                        new Dictionary<string, string> { ["Toggle"] = toggle }, 1);
                    AssetDatabase.SaveAssetIfDirty(clone);
                    AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
                    clone = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
                    var retained = new List<(string, bool)>();
                    foreach (var layer in clone.layers.Take(layerNames.Length))
                        layer.stateMachine.ForEachState(state => retained.Add((state.name, state.writeDefaultValues)));
                    var imported = clone.layers.Last();
                    var added = imported.stateMachine.states.Select(child => child.state).ToArray();
                    var conditions = added.SelectMany(s => s.transitions).SelectMany(t => t.conditions).ToArray();
                    if (!previous.OrderBy(v => v).SequenceEqual(retained.OrderBy(v => v)) ||
                        clone.layers.Length != layerNames.Length + 1 ||
                        !clone.layers.Take(layerNames.Length).Select(l => l.name).SequenceEqual(layerNames) ||
                        !parameters.SequenceEqual(clone.parameters.Take(parameters.Length).Select(p => (p.name, p.type))) ||
                        clone.parameters.Length != parameters.Length + 1 ||
                        !clone.parameters.Any(p => p.name == toggle && p.type == AnimatorControllerParameterType.Bool) ||
                        imported.name != "Toggle/" + toggle || added.Length != 3 || added.Any(s => !s.writeDefaultValues) ||
                        !added.Any(s => s.name == toggle + " On") || !added.Any(s => s.name == toggle + " Off") ||
                        conditions.Length != 4 || conditions.Any(c => c.parameter != toggle))
                        throw new Exception("Mapped Toggle/Simple import failed on " + source.name);
                    Log($"PASS mapped template {source.name} after reimport");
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
                        var keys = binding.isPPtrCurve ? null : AnimationUtility.GetEditorCurve(sample, binding);
                        var references = binding.isPPtrCurve ? AnimationUtility.GetObjectReferenceCurve(sample, binding) : null;
                        void Verify(EditorCurveBinding present, EditorCurveBinding absent)
                        {
                            if (binding.isPPtrCurve)
                            {
                                var actual = AnimationUtility.GetObjectReferenceCurve(sample, present);
                                if (actual == null || !references.SequenceEqual(actual) ||
                                    AnimationUtility.GetObjectReferenceCurveBindings(sample).Contains(absent))
                                    throw new Exception($"Object keys changed moving {binding.propertyName} to {present.path}");
                            }
                            else
                            {
                                var actual = AnimationUtility.GetEditorCurve(sample, present);
                                if (actual == null || !keys.keys.SequenceEqual(actual.keys) ||
                                    keys.preWrapMode != actual.preWrapMode || keys.postWrapMode != actual.postWrapMode ||
                                    AnimationUtility.GetCurveBindings(sample).Contains(absent))
                                    throw new Exception($"Float keys changed moving {binding.propertyName} to {present.path}");
                            }
                        }
                        var moved = binding;
                        moved.path = "Probe/" + binding.path;
                        if (!ClipBindingEditor.MoveBinding(sample, binding, moved, false))
                            throw new Exception($"Forward move failed for {binding.path} {binding.propertyName}");
                        Verify(moved, binding);
                        if (!ClipBindingEditor.MoveBinding(sample, moved, binding, false))
                            throw new Exception($"Return move failed for {binding.path} {binding.propertyName}");
                        Verify(binding, moved);
                        if (++tested % 1000 == 0) Log($"Checked {tested} bindings");
                    }
                }
                catch (Exception ex) { Log($"FAIL {path} {ex}"); }
                finally { Undo.ClearUndo(sample); UnityEngine.Object.DestroyImmediate(sample); }
            }
            Log($"Clip binding round trips {tested}");
            Log($"Verified forward and return curve keys and old path removal {tested}");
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
