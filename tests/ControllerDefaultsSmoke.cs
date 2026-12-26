// Copy into the ControllerEditor assembly in a disposable Unity project and run
// -executeMethod DreadScripts.ControllerEditor.ControllerDefaultsSmoke.Run
using System;
using System.Collections.Generic;
using System.Linq;
using DreadScripts.Common;
using HarmonyLib;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using VRC.SDK3.Avatars.Components;
using VRC.SDK3.Avatars.ScriptableObjects;
using VRC.SDK3.Dynamics.Contact.Components;
using VRC.SDK3.Dynamics.PhysBone.Components;
using Descriptor = VRC.SDK3.Avatars.Components.VRCAvatarDescriptor;

namespace DreadScripts.ControllerEditor
{
    public static class ControllerDefaultsSmoke
    {
        static void Check(bool ok, string message)
        {
            if (!ok) throw new Exception(message);
        }

        private static void CheckColliderCommands()
        {
            var root = new GameObject("Collider probe");
            try
            {
                var bone = root.AddComponent<VRCPhysBone>();
                var child = new GameObject("Source");
                child.transform.parent = root.transform;
                child.transform.localPosition = new Vector3(.23f, .6f, .4f);
                child.transform.localScale = new Vector3(.5f, 1f, 2f);
                var collider = child.AddComponent<VRCPhysBoneCollider>();
                collider.radius = .123f;
                collider.rootTransform = root.transform;
                bone.colliders.Add(collider);
                var editor = AccessTools.TypeByName("DreadScripts.ADOverhaul.PhysBoneColliderEditor");
                void Invoke(string action) => AccessTools.Method(editor, action).Invoke(null, new object[] { new MenuCommand(collider) });
                Invoke("MoveToEmpty");
                var moved = bone.colliders.Single();
                Check(!collider && moved && moved.transform.parent == root.transform && moved.radius == .123f &&
                    moved.rootTransform == root.transform && moved.transform.position == child.transform.position &&
                    moved.transform.localScale == child.transform.localScale, "Collider move and links");
                Undo.FlushUndoRecordObjects();
                Undo.PerformUndo();
                collider = child.GetComponent<VRCPhysBoneCollider>();
                Check(collider && bone.colliders.Single() == collider && !moved, "Undo collider move");
                Undo.PerformRedo();
                Check(bone.colliders.Single() && bone.colliders.Single().radius == .123f, "Redo collider move");
                Undo.PerformUndo();
                foreach (var action in new[] { "ConvertToSender", "ConvertToReceiver" })
                {
                    collider = child.GetComponent<VRCPhysBoneCollider>();
                    Invoke(action);
                    var contact = child.GetComponent(action == "ConvertToSender" ? typeof(VRCContactSender) : typeof(VRCContactReceiver));
                    Check(!collider && contact && bone.colliders.Count == 0, action + " membership");
                    using var so = new SerializedObject(contact);
                    Check(so.FindProperty("rootTransform").objectReferenceValue == root.transform &&
                        Mathf.Approximately(so.FindProperty("radius").floatValue, .123f), action + " shape");
                    Undo.PerformUndo();
                    Check(!contact && bone.colliders.Single() == child.GetComponent<VRCPhysBoneCollider>(), action + " undo");
                }
                Debug.Log("Collider move, contact conversions, reference repair and Undo passed");
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        private static void CheckBlendTreeCommands()
        {
            var path = AssetDatabase.GenerateUniqueAssetPath("Assets/BlendTreeRoundTrip.controller");
            var c = AnimatorController.CreateAnimatorControllerAtPath(path);
            var editor = ScriptableObject.CreateInstance<ControllerEditor>();
            try
            {
                var menu = new GenericMenu();
                editor.AddItemsToMenu(menu);
                Check(menu.GetItemCount() >= 4, "Window menu commands");
                editor.SetTabs(false);
                Check(!EditorSettings.Instance.showStateSettings && !EditorSettings.Instance.editingTransitions, "Collapse tabs");
                editor.SetTabs(true);
                Check(EditorSettings.Instance.showStateSettings && EditorSettings.Instance.editingTransitions, "Expand tabs");
                ControllerEditor.AddBlankLayer(c);
                ControllerEditor.AddBlankLayer(c);
                Check(c.layers.Length == 3 && c.layers[1].name != c.layers[2].name &&
                    c.layers[1].defaultWeight == EditorSettings.Instance.defaultLayerWeight.Value, "Blank layer defaults");
                Undo.PerformUndo();
                Check(c.layers.Length == 2 && c.layers[1].stateMachine, "Undo blank layer");
                c.AddParameter("Axis", AnimatorControllerParameterType.Float);
                var tree = new BlendTree { name = "Original", blendParameter = "Axis", useAutomaticThresholds = false };
                var a = new AnimationClip { name = "A" };
                var b = new AnimationClip { name = "B" };
                foreach (var asset in new UnityEngine.Object[] { tree, a, b }) AssetDatabase.AddObjectToAsset(asset,c);
                c.layers[0].stateMachine.AddState("Blend").motion = tree;
                tree.children = new[] { new ChildMotion { motion = a, timeScale = .75f, threshold = -1, mirror = true },
                    new ChildMotion { motion = b, timeScale = 1.5f, threshold = 3 } };
                var inner = HarmonyPatchManager.WrapTree(tree);
                Check(inner.blendParameter == "Axis" && tree.children.Single().motion == inner && inner.children.Length == 2,
                    "Root tree structure");
                Check(!HarmonyPatchManager.DropMotions(inner,0,new Motion[] { tree },true), "Cyclic motion dropped");
                Undo.IncrementCurrentGroup();
                Check(HarmonyPatchManager.DropMotions(inner,0,new Motion[] { b },true), "Replace leaf");
                var first = inner.children[0];
                Check(first.motion == b && first.timeScale == .75f && first.threshold == -1 && first.mirror, "Leaf metadata");
                Undo.PerformUndo();
                Check(inner.children[0].motion == a, "Undo leaf replacement");
                Undo.PerformUndo();
                Check(tree.children.Length == 2 && tree.children[1].motion == b, "Undo root insertion");
                Undo.PerformRedo();
                inner = tree.children.Single().motion as BlendTree;
                Check(inner && inner.children[0].motion == a, "Redo root insertion");
                AssetDatabase.SaveAssetIfDirty(c);
                var copyPath = AssetDatabase.GenerateUniqueAssetPath("Assets/ReloadTree.controller");
                try
                {
                    Check(AssetDatabase.CopyAsset(path,copyPath), "Copy tree controller");
                    var copy = AssetDatabase.LoadAssetAtPath<AnimatorController>(copyPath);
                    var saved = (BlendTree)copy.layers[0].stateMachine.states.Single().state.motion;
                    var nested = (BlendTree)saved.children.Single().motion;
                    Check(nested.children.Length == 2 && nested.children[1].threshold == 3 && nested.children[0].mirror, "Reload wrapped tree");
                }
                finally { AssetDatabase.DeleteAsset(copyPath); }
                Debug.Log("Window commands, root tree, leaf replacement, cycle guard and Undo passed");
            }
            finally { UnityEngine.Object.DestroyImmediate(editor); AssetDatabase.DeleteAsset(path); }
        }

        private static void CheckAvatarTools()
        {
            string name = "Tools" + Guid.NewGuid().ToString("N");
            AssetDatabase.CreateFolder("Assets", name);
            var folder = "Assets/" + name + "/";
            var go = new GameObject("Avatar tools test");
            try
            {
                var avatar = go.AddComponent<Descriptor>();
                var ctrl = AnimatorController.CreateAnimatorControllerAtPath(folder + "A.controller");
                var other = AnimatorController.CreateAnimatorControllerAtPath(folder + "B.controller");
                ctrl.AddParameter("Old", AnimatorControllerParameterType.Int);
                other.AddParameter("New", AnimatorControllerParameterType.Bool);
                ctrl.AddLayer("Clothes");
                var root = ctrl.layers[0].stateMachine;
                var a = root.AddState("A", new Vector3(1,1));
                var b = root.AddState("B", new Vector3(1,1));
                a.AddTransition(b).AddCondition(AnimatorConditionMode.Equals, 1, "Old");
                b.AddTransition(a);
                var audio = a.AddStateMachineBehaviour<VRCAnimatorPlayAudio>();
                audio.ParameterName = "Old";
                var control = b.AddStateMachineBehaviour<VRCAnimatorLayerControl>();
                control.playable = VRC.SDKBase.VRC_AnimatorLayerControl.BlendableLayer.FX;
                control.layer = 1;
                avatar.baseAnimationLayers = new[] { new Descriptor.CustomAnimLayer { animatorController = ctrl, type = Descriptor.AnimLayerType.FX } };
                var before = ctrl.layers;
                ctrl.AddLayer("Inserted");
                ctrl.layers = new[] { ctrl.layers[0],ctrl.layers[2],ctrl.layers[1] };
                var renamed = ctrl.layers;
                string previousName = renamed[0].name;
                renamed[0].name = "Control Clothes";
                ctrl.layers = renamed;
                Check(AvatarTools.NamedTargets(avatar, ctrl).TryGetValue(control, out var proposed) &&
                    proposed == 2 && control.layer == 1, "Control name preview changed source or missed target");
                var repairs = AvatarTools.BatchTargets(new[] { avatar });
                Check(repairs.Count == 1 && repairs[control] == 2, "Batch repair preview");
                AvatarTools.RepairBatch(repairs);
                Undo.FlushUndoRecordObjects();
                Check(control.layer == 2, "Batch repair");
                Undo.PerformUndo();
                Check(control.layer == 1, "Batch repair Undo");
                AssetDatabase.SaveAssetIfDirty(ctrl);
                var copiesFolder = folder.TrimEnd('/');
                Check(AvatarTools.RepairCopies(new[] { avatar }, copiesFolder) == 1, "Generate repaired controller");
                var fixedController = (AnimatorController)avatar.baseAnimationLayers[0].animatorController;
                Check(fixedController != ctrl && control.layer == 1 &&
                    fixedController.layers[0].stateMachine.states.Last().state.behaviours.OfType<VRCAnimatorLayerControl>().Single().layer == 2,
                    "Repaired controller isolation");
                Undo.PerformUndo();
                Check(avatar.baseAnimationLayers[0].animatorController == ctrl && fixedController, "Undo repaired assignment");
                var secondRoot = new GameObject("Other playable target");
                try
                {
                    var second = secondRoot.AddComponent<Descriptor>();
                    var alternate = AnimatorController.CreateAnimatorControllerAtPath(folder + "Alternate.controller");
                    alternate.AddLayer("One");
                    alternate.AddLayer("Two");
                    alternate.AddLayer("Clothes");
                    second.baseAnimationLayers = new[] { new Descriptor.CustomAnimLayer
                        { animatorController = alternate, type = Descriptor.AnimLayerType.FX } };
                    second.specialAnimationLayers = new[] { new Descriptor.CustomAnimLayer
                        { animatorController = ctrl, type = Descriptor.AnimLayerType.Sitting } };
                    var both = new[] { avatar, second };
                    Check(AvatarTools.BatchTargets(both).Count == 0, "In-place conflict should be skipped");
                    Check(AvatarTools.RepairCopies(both, copiesFolder) == 2, "Expected independent copies");
                    var firstCopy = (AnimatorController)avatar.baseAnimationLayers[0].animatorController;
                    var secondCopy = (AnimatorController)second.specialAnimationLayers[0].animatorController;
                    int Target(AnimatorController c) => c.layers[0].stateMachine.states.Last().state.behaviours
                        .OfType<VRCAnimatorLayerControl>().Single().layer;
                    Check(firstCopy != secondCopy && Target(firstCopy) == 2 && Target(secondCopy) == 3 &&
                        Target(ctrl) == 1 && second.baseAnimationLayers[0].animatorController == alternate,
                        "Per-avatar copies must respect distinct FX targets");
                    Undo.PerformUndo();
                    Check(avatar.baseAnimationLayers[0].animatorController == ctrl &&
                        second.specialAnimationLayers[0].animatorController == ctrl, "Grouped assignment Undo");
                }
                finally { UnityEngine.Object.DestroyImmediate(secondRoot); }
                Debug.Log("Repaired controller copies, separate playable targets and descriptor Undo passed");
                renamed[1].name = "Clothes";
                ctrl.layers = renamed;
                Check(!AvatarTools.NamedTargets(avatar, ctrl).ContainsKey(control), "Ambiguous control target");
                renamed[1].name = "Inserted";
                renamed[0].name = previousName;
                ctrl.layers = renamed;
                Check(!AvatarTools.NamedTargets(avatar, ctrl).ContainsKey(control), "Unnamed control target");
                AvatarTools.Remap(avatar, ctrl, before);
                Check(control.layer == 2, "Layer index repair");
                var expression = ScriptableObject.CreateInstance<VRCExpressionParameters>();
                expression.parameters = new[] { new VRCExpressionParameters.Parameter { name = "Old", valueType = VRCExpressionParameters.ValueType.Int } };
                AssetDatabase.CreateAsset(expression, folder + "Params.asset");
                avatar.expressionParameters = expression;
                var menu = ScriptableObject.CreateInstance<VRCExpressionsMenu>();
                menu.controls = new List<VRCExpressionsMenu.Control> { new VRCExpressionsMenu.Control { name = "Old", parameter =
                    new VRCExpressionsMenu.Control.Parameter { name = "Old" }, subMenu = menu } };
                AssetDatabase.CreateAsset(menu, folder + "Menu.asset");
                avatar.expressionsMenu = menu;
                var receiver = go.AddComponent<VRCContactReceiver>();
                receiver.parameter = "Old";
                var phys = go.AddComponent<VRC.SDK3.Dynamics.PhysBone.Components.VRCPhysBone>();
                phys.parameter = "Old";
                ctrl.AddParameter("Old_IsGrabbed", AnimatorControllerParameterType.Bool);
                AvatarTools.Rename(avatar, "Old", "New");
                Check(phys.parameter == "New" && ctrl.parameters.Any(p => p.name == "New_IsGrabbed"), "PhysBone derived name");
                Check(menu.controls[0].parameter.name == "New" && menu.controls[0].name == "Old" &&
                    expression.parameters[0].name == "New" && receiver.parameter == "New" && audio.ParameterName == "New" &&
                    ctrl.parameters[0].name == "New" && a.transitions[0].conditions[0].parameter == "New", "Avatar rename");
                var plan = ControllerBatch.Arrange(root);
                Check(plan.Overlaps(plan.old) == 1 && plan.Overlaps(plan.positions) == 0, "Layout preview");
                plan.Apply();
                Check(root.states[0].position != root.states[1].position && a.transitions[0].destinationState == b, "Layout preserves routing");
                AssetDatabase.SaveAssetIfDirty(other);
                var merged = AvatarTools.Merge(ctrl,other,new Dictionary<string,string> { ["New"] = "Merged", ["New_IsGrabbed"] = "Merged_IsGrabbed" }, expression,folder + "Merged.controller");
                Check(merged.parameters.Any(p => p.name == "Merged") && other.parameters.Length == 1 &&
                    expression.parameters.Any(p => p.name == "Merged") && merged.layers[1].stateMachine.states.First().state.transitions.First().conditions[0].parameter == "Merged",
                    "Merge mapping and sync");
                Check(merged.layers[1].stateMachine.states.Last().state.behaviours.OfType<VRCAnimatorLayerControl>().Single().layer == 3 &&
                    control.layer == 2, "Merge remaps copied playable controls only");
                var mapping = new Dictionary<string,string> { ["New"] = "Current", ["New_IsGrabbed"] = "Current_IsGrabbed" };
                int oldCount = other.layers.Length;
                Check(AvatarTools.Merge(ctrl, other, mapping, expression, null, inPlace: true) == other &&
                    other.layers.Length == oldCount + ctrl.layers.Length && expression.parameters.Any(p => p.name == "Current"),
                    "In-place merge");
                Undo.FlushUndoRecordObjects();
                Undo.PerformUndo();
                Check(other.layers.Length == oldCount && other.parameters.Length == 1 &&
                    !expression.parameters.Any(p => p.name == "Current"), "In-place merge Undo");
                Undo.PerformRedo();
                var restoredTransition = other.layers[oldCount].stateMachine.states.First().state.transitions.First();
                Check(restoredTransition.conditions[0].parameter == "Current", "Redo parameter was " + restoredTransition.conditions[0].parameter);
                Check(expression.parameters.Any(p => p.name == "Current"), "Redo missing expression");
                Check(restoredTransition.destinationState == other.layers[oldCount].stateMachine.states.Last().state,
                    "Redo retained source destination");
                Check(restoredTransition.destinationState.behaviours.OfType<VRCAnimatorLayerControl>().Single().layer == 3,
                    "Redo lost playable offset");
                var countAfterMerge = other.layers.Length;
                mapping["New"] = "Conflict";
                var conflict = ScriptableObject.CreateInstance<VRCExpressionParameters>();
                conflict.parameters = new[] { new VRCExpressionParameters.Parameter { name = "Conflict", valueType = VRCExpressionParameters.ValueType.Bool } };
                bool rejected = false;
                try { AvatarTools.Merge(ctrl, other, mapping, conflict, null, inPlace: true); }
                catch (InvalidOperationException) { rejected = true; }
                finally { UnityEngine.Object.DestroyImmediate(conflict); }
                Check(rejected && other.layers.Length == countAfterMerge && other.parameters.All(p => p.name != "Conflict") &&
                    AssetDatabase.LoadAssetAtPath<AnimatorController>(folder + "B.controller") == other,
                    "In-place merge conflict rollback");
                Debug.Log("In-place controller merge, expression sync, conflict rollback and Undo/Redo passed");
                var clip = new AnimationClip();
                AssetDatabase.CreateAsset(clip, folder + "Paths.anim");
                var target = new GameObject("Target").transform;
                target.parent = go.transform;
                var binding = EditorCurveBinding.FloatCurve("Missing/Target",typeof(GameObject),"m_IsActive");
                AnimationUtility.SetEditorCurve(clip,binding,AnimationCurve.Constant(0,1,1));
                var folderAsset = AssetDatabase.LoadAssetAtPath<DefaultAsset>(folder.TrimEnd('/'));
                a.motion = clip;
                other.layers[0].stateMachine.AddState("Shared clip").motion = clip;
                AssetDatabase.SaveAssetIfDirty(ctrl);
                AssetDatabase.SaveAssetIfDirty(other);
                var sources = ControllerBatch.FolderControllers(folderAsset, false);
                Check(sources.Contains(ctrl) && sources.Contains(other), "Folder controller discovery");
                var moves = ControllerBatch.Scan(sources.SelectMany(c => c.animationClips),go.transform,"","",true);
                Check(moves.Single().problem == null, "Automatic path preview");
                ControllerBatch.ApplyMoves(moves);
                Check(AnimationUtility.GetCurveBindings(clip).Single().path == "Target", "Apply path repair");
                AnimationUtility.SetEditorCurve(clip,binding,AnimationCurve.Constant(0,1,1));
                Check(ControllerBatch.Scan(new[] { clip },go.transform,"","",true).Single().problem == "Collision", "Path collision");
                Check(AvatarTools.Viewpoint(avatar,go.transform,target), "Descriptor viewpoint");
                Debug.Log("Avatar references, playable repair, merge sync, layout and path repair passed");
            }
            finally { UnityEngine.Object.DestroyImmediate(go); AssetDatabase.DeleteAsset(folder.TrimEnd('/')); }
        }

        private static void CheckLayerAndParameterMenus()
        {
            string folder = "Assets/Conversion_" + Guid.NewGuid().ToString("N");
            AssetDatabase.CreateFolder("Assets", folder.Substring(7));
            var avatar = new GameObject("Root");
            try
            {
                var descriptor = avatar.AddComponent<Descriptor>();
                descriptor.baseAnimationLayers = new Descriptor.CustomAnimLayer[4];
                Check(!AvatarDescriptorHelper.HasMislabelledAction(descriptor), "Four playable layers");
                descriptor.baseAnimationLayers = new Descriptor.CustomAnimLayer[5];
                descriptor.baseAnimationLayers[3].type = descriptor.baseAnimationLayers[4].type = Descriptor.AnimLayerType.FX;
                Check(AvatarDescriptorHelper.HasMislabelledAction(descriptor), "Duplicate FX layer");
                string path = folder + "/Test.controller";
                var controller = AnimatorController.CreateAnimatorControllerAtPath(path);
                controller.AddParameter(new AnimatorControllerParameter { name = "N", type = AnimatorControllerParameterType.Int, defaultInt = 2 });
                controller.AddParameter("Guard", AnimatorControllerParameterType.Bool);
                var root = controller.layers[0].stateMachine;
                var nested = root.AddStateMachine("Group");
                var start = nested.AddState("Start");
                var end = nested.AddState("End");
                var outside = root.AddState("Outside");
                var transition = start.AddTransition(end);
                transition.conditions = Array.Empty<AnimatorCondition>();
                transition.AddCondition(AnimatorConditionMode.If, 0, "Guard");
                transition.AddCondition(AnimatorConditionMode.NotEqual, 2, "N");
                transition.duration = .37f;
                nested.AddEntryTransition(end).AddCondition(AnimatorConditionMode.Equals, 2, "N");
                root.AddAnyStateTransition(outside).AddCondition(AnimatorConditionMode.Equals, 1, "N");
                root.AddStateMachineTransition(nested, outside).AddCondition(AnimatorConditionMode.Equals, 3, "N");
                ControllerEditor.ConvertParameter(controller, "N", AnimatorControllerParameterType.Float);
                Check(start.transitions.Length == 2, "Split NotEqual");
                Undo.PerformUndo();
                Check(start.transitions.Length == 1 && controller.parameters[0].type == AnimatorControllerParameterType.Int, "Undo split");
                Undo.PerformRedo();
                Check(start.transitions.Length == 2, "Redo split");
                var clip = new AnimationClip();
                AssetDatabase.CreateAsset(clip, folder + "/Test.anim");
                ControllerEditor.AnimateParameter(clip, controller.parameters[0]);
                foreach (string target in new[] { "Parent/Child", "Absent" })
                    AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(target, typeof(GameObject), "m_IsActive"),
                        AnimationCurve.Constant(0, 1, 1));
                var tree = new BlendTree { blendParameter = "N" };
                AssetDatabase.AddObjectToAsset(tree, controller);
                tree.AddChild(clip);
                start.motion = tree;
                new GameObject("Parent").transform.parent = avatar.transform;
                new GameObject("Child").transform.parent = avatar.transform.GetChild(0);
                var filtered = EditorUtils.CreateCombinedMask(controller, avatar.transform);
                Check(filtered.GetTransformPathSet().Contains("Parent/Child") && !filtered.GetTransformPathSet().Contains("Absent"), "Hierarchy mask");
                UnityEngine.Object.DestroyImmediate(filtered);
                var mask = EditorUtils.CreateMaskForLayer(controller.layers[0], null);
                ControllerEditor.AssignMask(controller, 0, mask, folder);
                controller.AddLayer("Source");
                controller.AddLayer("Synced");
                var layers = controller.layers;
                layers[2].syncedLayerIndex = 1;
                controller.layers = layers;
                ControllerEditor.InsertLayer(controller, layers[1], controller, 0);
                AssetDatabase.SaveAssetIfDirty(clip);
                AssetDatabase.SaveAssetIfDirty(controller);
                Check(AssetDatabase.CopyAsset(path, folder + "/Reload.controller"), "Copy converted controller");
                var copy = AssetDatabase.LoadAssetAtPath<AnimatorController>(folder + "/Reload.controller");
                Check(copy.layers.Length == 4 && copy.layers[3].syncedLayerIndex == 2, "Remap synced layer");
                Check(copy.layers[0].avatarMask.GetTransformPathSet().IsSupersetOf(new[] { "Parent/Child", "Absent" }), "Persistent generic mask");
                root = copy.layers[0].stateMachine;
                nested = root.stateMachines.Single().stateMachine;
                var edges = nested.states.Single(x => x.state.name == "Start").state.transitions;
                Check(edges.Length == 2 && edges.All(e => e.destinationState.name == "End" && e.duration == .37f &&
                    e.conditions.Any(c => c.parameter == "Guard")) &&
                    edges[0].conditions.Last().mode == AnimatorConditionMode.Less &&
                    edges[1].conditions.Last().mode == AnimatorConditionMode.Greater, "Persisted split and guard");
                Check(new AnimatorTransitionBase[] { nested.entryTransitions.Single(), root.anyStateTransitions.Single(),
                    root.GetStateMachineTransitions(nested).Single() }.All(e => e.conditions.Count(c => c.parameter == "N") == 2), "Machine conversions");
                Check(AnimationUtility.GetEditorCurve(clip, EditorCurveBinding.FloatCurve("", typeof(Animator), "N")).Evaluate(0) == 2, "Animate default");
                ControllerEditor.ConvertParameter(copy, "Guard", AnimatorControllerParameterType.Int);
                Check(edges[0].conditions.Any(c => c.parameter == "Guard" && c.mode == AnimatorConditionMode.Equals && c.threshold == 1), "Bool to int");
                ControllerEditor.ConvertParameter(copy, "Guard", AnimatorControllerParameterType.Trigger);
                Check(edges[0].conditions.Any(c => c.parameter == "Guard" && c.mode == AnimatorConditionMode.If), "Int to trigger");
                var hits = TransitionSearch.Find(copy, "guard").Select(row => row.edge).ToArray();
                Check(hits.Length == 2, "Filtered nested transitions");
                TransitionSearch.Apply(hits, true, null, null);
                Check(edges.All(e => e.mute && e.duration == .37f) && !root.anyStateTransitions.Single().mute, "Selective transition edit");
                var imported = copy.layers[1].stateMachine;
                var found = ClipFolderImport.Scan(folder, imported);
                Check(found.Contains(clip), "Find animation in folder");
                ClipFolderImport.Import(copy, imported, new[] { clip, clip }, true);
                Check(imported.states.Length == 1 && imported.anyStateTransitions.Single().conditions.Length == 1 &&
                    !ClipFolderImport.Scan(folder, imported).Contains(clip), "Duplicate-safe import");
                ControllerEditor.RewriteParameters(imported, n => n == "N" ? "Renamed" : n, false, new HashSet<string> { "N" });
                var renamed = (AnimationClip)imported.states.Single().state.motion;
                Check(renamed != clip && AnimationUtility.GetEditorCurve(renamed, EditorCurveBinding.FloatCurve("", typeof(Animator), "Renamed")).Evaluate(0) == 2 &&
                    AnimationUtility.GetEditorCurve(clip, EditorCurveBinding.FloatCurve("", typeof(Animator), "N")) != null, "Animated rename isolation");
                Debug.Log("Transition search, folder import and animated rename passed");
                Debug.Log("Layer mask, insertion, animation and conversion round trip passed");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(avatar);
                AssetDatabase.DeleteAsset(folder);
            }
        }

        // Invoke in a disposable project without -quit so Unity can repaint.
        static void CheckPreviewPersistence()
        {
            var dynamics = AccessTools.TypeByName("DreadScripts.ADOverhaul.ADOverhaul");
            var scalar = AccessTools.Method(AccessTools.TypeByName("DreadScripts.ADOverhaul.PhysBoneEditor"), "ApplyScalar");
            var toggle = AccessTools.Method(dynamics, "ToggleTestMode");
            var apply = AccessTools.Method(dynamics, "ApplyPendingChanges");
            bool Testing() => (bool)AccessTools.Field(dynamics, "isTesting").GetValue(null);
            var previous = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            bool standalone = string.IsNullOrEmpty(previous.path);
            if (standalone && previous.isDirty) throw new InvalidOperationException("Close unsaved scenes before testing");
            var scene = UnityEditor.SceneManagement.EditorSceneManager.NewScene(
                UnityEditor.SceneManagement.NewSceneSetup.EmptyScene, standalone ?
                    UnityEditor.SceneManagement.NewSceneMode.Single : UnityEditor.SceneManagement.NewSceneMode.Additive);
            var path = AssetDatabase.GenerateUniqueAssetPath("Assets/PreviewPersistence.unity");
            var prefab = AssetDatabase.GenerateUniqueAssetPath("Assets/PreviewPersistence.prefab");
            try
            {
                UnityEngine.SceneManagement.SceneManager.SetActiveScene(scene);
                var root = new GameObject("Preview fixture");
                var child = new GameObject("Child");
                child.transform.SetParent(root.transform);
                root.AddComponent<VRCPhysBone>().pull = .1f;
                child.AddComponent<VRCPhysBone>().pull = .2f;
                PrefabUtility.SaveAsPrefabAssetAndConnect(root, prefab, InteractionMode.AutomatedAction);
                Check(UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene, path), "Save preview fixture");
                var originals = root.GetComponentsInChildren<VRCPhysBone>();
                Selection.activeGameObject = root;
                toggle.Invoke(null, null);
                var map = (System.Collections.IDictionary)AccessTools.Field(dynamics, "originalToClone").GetValue(null);
                var clones = originals.Select(bone => (VRCPhysBone)map[bone]).ToArray();
                void Drag(float value, bool single) => scalar.Invoke(null, new object[] { clones, clones[0], "pull", value, 0f, 1f, true, single });
                Drag(.42f, false);
                var dirty = (System.Collections.IDictionary)AccessTools.Field(dynamics, "cloneHasUnappliedChanges").GetValue(null);
                Check(clones.All(clone => (bool)dirty[clone]), "Scene drag was not registered for Apply");
                apply.Invoke(null, new object[] { new UnityEngine.Object[] { clones[0] } });
                Check(originals[0].pull == .42f && originals[1].pull == .2f, "Selected preview Apply");
                Check(scene.isDirty, "Selected Apply left the original scene clean");
                Check(!(bool)dirty[clones[0]] && (bool)dirty[clones[1]], "Apply cleared another target");
                Drag(.73f, true);
                apply.Invoke(null, new object[] { null });
                Check(originals[0].pull == .73f && originals[1].pull == .42f, "Repeated preview Apply All");
                Drag(.83f, true);
                toggle.Invoke(null, null);
                Check(!Testing() && !clones[0], "Preview did not stop");
                Check(originals[0].pull == .73f, "Stop changed applied pull to " + originals[0].pull);
                bool dirtyOnStop = scene.isDirty;
                Debug.Log($"After Stop, scene dirty={dirtyOnStop}, pull={originals[0].pull}");
                Check(UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene), "Save edited prefab overrides");
                if (!standalone) UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene, true);
                scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(path, standalone ?
                    UnityEditor.SceneManagement.OpenSceneMode.Single : UnityEditor.SceneManagement.OpenSceneMode.Additive);
                var saved = scene.GetRootGameObjects().Single().GetComponentsInChildren<VRCPhysBone>();
                Check(saved[0].pull == .73f && saved[1].pull == .42f, "Preview values lost after scene reload");
                Check(dirtyOnStop, "Preview changes did not mark the scene dirty before Stop");
                Debug.Log("Preview selected Apply, repeated Apply All, Stop and prefab scene reload passed");
            }
            finally
            {
                if (Testing()) toggle.Invoke(null, null);
                if (standalone)
                    UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene);
                else
                {
                    UnityEngine.SceneManagement.SceneManager.SetActiveScene(previous);
                    if (scene.IsValid()) UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene, true);
                }
                AssetDatabase.DeleteAsset(path);
                AssetDatabase.DeleteAsset(prefab);
            }
        }

        public static void RunWindows()
        {
            try { CheckPreviewPersistence(); }
            catch (Exception ex) { Debug.LogException(ex); EditorApplication.Exit(1); return; }
            SettingsPersistence.suppressSave = true;
            int errors = 0;
            var messages = new HashSet<string>();
            Application.logMessageReceived += (message, trace, type) =>
            {
                if (type == LogType.Exception || type == LogType.Error || type == LogType.Assert)
                {
                    errors++;
                    messages.Add(message.Split('\n')[0]);
                }
            };
            var path = AssetDatabase.GenerateUniqueAssetPath("Assets/WindowSmoke.controller");
            var controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            var machine = controller.layers[0].stateMachine;
            var state = machine.AddState("Test");
            var other = machine.AddState("Other");
            other.tag = "Existing,ce_Note Sticky";
            Check(ControllerEditor.StyleTag(other.tag) == "ce_Note Sticky" &&
                ControllerEditor.WithStyle(other.tag, "ce_Big") == "Existing,ce_Big" &&
                ControllerEditor.WithStyle(other.tag, "") == "Existing", "Preserve non-style tags");
            var expected = new[] { (100,100), (100,100), (200,200), (100,40), (40,40), (80,80), (400,80), (20,20), (10,10) };
            for (int i = 0; i < expected.Length; i++)
            {
                var style = HarmonyPatchManager.TaggedStyle("ce_" + ControllerEditor.StateStyleNames[i], new GUIStyle());
                Check(style.fixedWidth == expected[i].Item1 && style.fixedHeight == expected[i].Item2, "State style dimensions");
            }
            var transition = state.AddTransition(other);
            controller.AddParameter("Test", AnimatorControllerParameterType.Bool);
            transition.AddCondition(AnimatorConditionMode.If, 0, "Test");
            var driver = state.AddStateMachineBehaviour(AnimatorTypeCache.ParameterDriverType);
            state.AddStateMachineBehaviour(AnimatorTypeCache.TrackingControlType);
            other.AddStateMachineBehaviour(AnimatorTypeCache.TrackingControlType);
            var otherDriver = other.AddStateMachineBehaviour(AnimatorTypeCache.ParameterDriverType);
            foreach (var behaviour in new[] { driver, otherDriver })
            {
                using var serialized = new SerializedObject(behaviour);
                var entries = serialized.FindProperty("parameters");
                entries.arraySize = 2;
                for (int i = 0; i < 2; i++)
                {
                    var entry = entries.GetArrayElementAtIndex(i);
                    entry.FindPropertyRelative("name").stringValue = (i == 0) == (behaviour == driver) ? "Test" : "Other";
                    entry.isExpanded = true;
                }
                serialized.ApplyModifiedProperties();
            }
            // The SDK performs this global lookup on inspector creation. Report
            // unrelated controller diagnostics separately before opening windows.
            var projectErrors = new List<string>();
            void CaptureProjectError(string message, string trace, LogType type)
            {
                if (type == LogType.Error && message.StartsWith("BlendTree ", StringComparison.Ordinal)
                    && message.Contains("does not exist.") && trace.Contains("FindStateMachineBehaviourContext")
                    && !message.Contains(controller.name))
                    projectErrors.Add(message);
            }
            Application.logMessageReceived += CaptureProjectError;
            try { AnimatorController.FindStateMachineBehaviourContext(driver); }
            finally { Application.logMessageReceived -= CaptureProjectError; }
            errors -= projectErrors.Count;
            foreach (string message in projectErrors.Distinct())
            {
                messages.Remove(message.Split('\n')[0]);
                Debug.Log("Project diagnostic " + message);
            }
            Debug.Log($"SDK lookup reported {projectErrors.Count} external BlendTree parameter errors");
            var settings = EditorSettings.Instance;
            settings.editingController.value = settings.editingStates.value = settings.editingTransitions.value = true;
            settings.showStateSettings.value = settings.showVRCDrivers.value = settings.showVRCTracking.value = true;
            settings.cosmeticGraphActive.value = settings.cosmeticNodesActive.value = settings.cosmeticTransitionsActive.value = true;
            var tool = Type.GetType("UnityEditor.Graphs.AnimatorControllerTool, UnityEditor.Graphs");
            var animator = EditorWindow.GetWindow(tool);
            AccessTools.Property(tool, "animatorController").SetValue(animator, controller);
            var editor = ScriptableObject.CreateInstance<ControllerEditor>();
            editor.ShowUtility();
            var audit = ScriptableObject.CreateInstance<ControllerAudit>();
            AccessTools.Field(typeof(ControllerAudit), "controller").SetValue(audit, controller);
            AccessTools.Field(typeof(ControllerAudit), "showAssets").SetValue(audit, true);
            AccessTools.Method(typeof(ControllerAudit), "Refresh").Invoke(audit, null);
            AccessTools.Field(typeof(ControllerAudit), "showDefaults").SetValue(audit,true);
            audit.ShowUtility();
            var prefs = ScriptableObject.CreateInstance<ControllerEditorWindow>();
            prefs.ShowUtility();
            foreach (var name in new[] { "browseLayers", "graphActionsExpanded", "parametersExpanded" })
                AccessTools.Field(typeof(ControllerEditor), name).SetValue(editor, true);
            var requestedScene = Environment.GetEnvironmentVariable("DREAD_TEST_SCENE");
            var originalScene = string.IsNullOrEmpty(requestedScene)
                ? UnityEngine.SceneManagement.SceneManager.GetActiveScene()
                : UnityEditor.SceneManagement.EditorSceneManager.OpenScene(requestedScene);
            var components = originalScene.GetRootGameObjects()
                .SelectMany(go => go.GetComponentsInChildren<Component>(true)).Where(c => c).ToArray();
            var temporaryScene = string.IsNullOrEmpty(originalScene.path) ? originalScene : UnityEditor.SceneManagement.EditorSceneManager.NewScene(
                UnityEditor.SceneManagement.NewSceneSetup.EmptyScene, UnityEditor.SceneManagement.NewSceneMode.Additive);
            UnityEngine.SceneManagement.SceneManager.SetActiveScene(temporaryScene);
            var root = new GameObject("Inspector test");
            var sample = new AnimationClip { name = "Binding test" };
            AssetDatabase.AddObjectToAsset(sample, controller);
            var sampleBinding = EditorCurveBinding.FloatCurve("", typeof(GameObject), "m_IsActive");
            AnimationUtility.SetEditorCurve(sample, sampleBinding, AnimationCurve.Constant(0, 1, 1));
            state.motion = sample;
            root.AddComponent<Animator>().runtimeAnimatorController = controller;
            var animationWindow = EditorWindow.GetWindow<AnimationWindow>();
            ClipBindingEditor.Edit(sample, sampleBinding, root);
            var bindingWindow = EditorWindow.GetWindow<ClipBindingEditor>();
            var unrelated = new GameObject("Physbone Tester");
            var inactive = new GameObject("Inactive fixture");
            inactive.SetActive(false);
            var avatarTools = ScriptableObject.CreateInstance<AvatarTools>();
            var pathsWindow = ScriptableObject.CreateInstance<ControllerBatch>();
            AccessTools.Field(typeof(ControllerBatch), "controller").SetValue(pathsWindow, controller);
            var tableType = AccessTools.TypeByName("DreadScripts.ADOverhaul.DynamicsTable");
            var table = (EditorWindow)ScriptableObject.CreateInstance(tableType);
            var dynamics = AccessTools.TypeByName("DreadScripts.ADOverhaul.ADOverhaul");
            void ToggleSimulation() => AccessTools.Method(dynamics, "ToggleTestMode").Invoke(null, null);
            int step = 0;
            double next = EditorApplication.timeSinceStartup;
            EditorApplication.update += Tick;
            void Tick()
            {
                if (EditorApplication.timeSinceStartup < next) return;
                next = EditorApplication.timeSinceStartup + .8;
                try
                {
                    if (step >= 5 && step <= 8)
                    {
                        AccessTools.Field(typeof(AvatarTools),"tab").SetValue(avatarTools,step - 5);
                        avatarTools.Repaint();
                    }
                    switch (step++)
                    {
                        case 0: Selection.activeObject = state; break;
                        case 1:
                            AccessTools.Property(tool, "currentEditor").SetValue(animator,
                                AccessTools.Field(tool, "sParameterTab").GetValue(null));
                            Selection.objects = new UnityEngine.Object[] { state, other };
                            QuickToggleWindow.Open(new[] { state });
                            break;
                        case 2:
                            settings.displayCategoryView.value = settings.displayLayerCompactView.value = true;
                            settings.layerCompactView.value = true;
                            AccessTools.Field(typeof(HarmonyPatchManager), "layerView").SetValue(null, 1);
                            AccessTools.Property(tool, "currentEditor").SetValue(animator,
                                AccessTools.Field(tool, "sLayerTab").GetValue(null));
                            Selection.activeObject = transition;
                            break;
                        case 3:
                            AccessTools.Field(typeof(HarmonyPatchManager), "layerView").SetValue(null, 2);
                            Selection.activeObject = root;
                            foreach (var name in new[] { "VRCPhysBone", "VRCPhysBoneCollider", "VRCContactReceiver", "VRCContactSender" })
                                root.AddComponent(AccessTools.TypeByName(name));
                            break;
                        case 4:
                            AccessTools.Field(typeof(HarmonyPatchManager), "layerView").SetValue(null, 0);
                            settings.layerCompactView.value = false;
                            var descriptor = root.AddComponent<Descriptor>();
                            AccessTools.Field(typeof(AvatarTools),"avatar").SetValue(avatarTools,descriptor);
                            AccessTools.Field(typeof(AvatarTools),"source").SetValue(avatarTools,controller);
                            AccessTools.Field(typeof(AvatarTools),"destination").SetValue(avatarTools,controller);
                            avatarTools.ShowUtility();
                            pathsWindow.ShowUtility();
                            AccessTools.Field(typeof(ControllerBatch),"layout").SetValue(pathsWindow,true);
                            ((List<ControllerBatch.Plan>)AccessTools.Field(typeof(ControllerBatch),"plans").GetValue(pathsWindow))
                                .Add(ControllerBatch.Arrange(machine));
                            AccessTools.Field(tableType,"avatar").SetValue(table,root);
                            table.ShowUtility();
                            TransitionSearch.Open(controller);
                            Selection.activeObject = state;
                            break;
                        case 5:
                            Selection.activeObject = root;
                            break;
                        case 6:
                            var pb = AccessTools.TypeByName("DreadScripts.ADOverhaul.PhysBoneEditor");
                            AccessTools.Method(pb, "SetPropertyEditTarget").Invoke(null, new object[] { 6 });
                            SceneView.RepaintAll();
                            break;
                        case 7:
                        case 8:
                        case 9:
                        case 10:
                            var componentName = new[] { "VRCPhysBone", "VRCPhysBoneCollider", "VRCContactSender", "VRCContactReceiver" }[step - 8];
                            var real = components.FirstOrDefault(c => c && c.GetType().Name == componentName);
                            if (real)
                            {
                                Selection.activeGameObject = real.gameObject;
                                Debug.Log("Inspecting " + componentName + " in " + originalScene.path);
                            }
                            break;
                        case 11:
                            ClipBindingEditor.Edit(sample, sampleBinding, root, anchor: new Rect(100, 100, 100, 20));
                            break;
                        case 12:
                            Selection.objects = new UnityEngine.Object[] { root, inactive };
                            ToggleSimulation();
                            Check(unrelated && !root.activeSelf, "Simulation isolation");
                            break;
                        case 13:
                            Check((bool)AccessTools.Field(dynamics, "isTesting").GetValue(null), "Simulation stopped");
                            ToggleSimulation();
                            Check(unrelated && root.activeSelf && !inactive.activeSelf, "Restore simulation roots");
                            Debug.Log("Simulation isolation passed");
                            Selection.objects = new UnityEngine.Object[] { root };
                            var joint = new GameObject("Animated joint").transform;
                            joint.SetParent(root.transform, false);
                            var motion = new AnimationClip();
                            AnimationUtility.SetEditorCurve(motion, EditorCurveBinding.FloatCurve("Animated joint",typeof(Transform),"m_LocalPosition.x"),
                                AnimationCurve.Constant(0,1,.25f));
                            ToggleSimulation();
                            var simulated = (Transform)AccessTools.Property(dynamics,"PreviewAvatar").GetValue(null);
                            Check(simulated && simulated != root.transform, "Single simulation clone, sources=" + ((GameObject[])AccessTools.Field(dynamics,"testSourceRoots").GetValue(null)).Length);
                            AccessTools.Field(tableType,"clip").SetValue(table,motion);
                            AccessTools.Field(tableType,"end").SetValue(table,1f);
                            AccessTools.Field(tableType,"playing").SetValue(table,true);
                            AccessTools.Method(tableType,"Tick").Invoke(table,null);
                            Check(Mathf.Approximately(simulated.Find("Animated joint").localPosition.x,.25f) &&
                                joint.localPosition.x == 0, "Playback isolation");
                            AccessTools.Method(tableType,"CaptureGhost").Invoke(table,null);
                            Check(((System.Collections.IList)AccessTools.Field(tableType,"ghost").GetValue(table)).Count > 0, "Ghost capture");
                            AccessTools.Field(tableType,"playing").SetValue(table,false);
                            AccessTools.Field(tableType,"clip").SetValue(table,null);
                            ToggleSimulation();
                            UnityEngine.Object.DestroyImmediate(motion);
                            Debug.Log("Motion sampling and ghost capture passed");
                            Selection.activeObject = null;
                            break;
                        case 14:
                            avatarTools.Close();
                            table.Close();
                            pathsWindow.Close();
                            EditorWindow.GetWindow<TransitionSearch>().Close();
                            QuickToggleWindow.CloseAll();
                            editor.Close();
                            prefs.Close();
                            audit.Close();
                            bindingWindow.Close();
                            animationWindow.Close();
                            animator.Close();
                            UnityEngine.Object.DestroyImmediate(unrelated);
                            UnityEngine.Object.DestroyImmediate(inactive);
                            UnityEngine.Object.DestroyImmediate(root);
                            UnityEngine.SceneManagement.SceneManager.SetActiveScene(originalScene);
                            if (temporaryScene != originalScene) UnityEditor.SceneManagement.EditorSceneManager.CloseScene(temporaryScene, true);
                            return;
                        default:
                            EditorApplication.update -= Tick;
                            AssetDatabase.DeleteAsset(path);
                            foreach (string message in messages.Take(8)) Debug.Log("Window issue " + message);
                            Debug.Log($"Window smoke finished with {errors} errors");
                            if (errors == 0 && Environment.GetEnvironmentVariable("DREAD_TEST_DRAG") == "1")
                                EditorApplication.delayCall += () => AccessTools.Method(
                                    AccessTools.TypeByName("DreadScripts.ControllerEditor.HandleGestureProbe"), "Run").Invoke(null, null);
                            else EditorApplication.Exit(errors == 0 ? 0 : 1);
                            return;
                    }
                    AccessTools.Field(typeof(ControllerEditorWindow), "selectedTab").SetValue(null, step == 1 ? 0 : 1);
                    AccessTools.Field(typeof(ControllerEditorWindow), "selectedDefaultsTab").SetValue(null, Math.Max(0, step - 2) % 3);
                    AccessTools.Field(typeof(ControllerAudit), "assetTab").SetValue(audit, step % 6);
                    audit.Repaint();
                    prefs.Repaint();
                    editor.Repaint();
                    animator.Repaint();
                }
                catch (Exception ex)
                {
                    Debug.LogException(ex);
                    EditorApplication.Exit(1);
                }
            }
        }

        public static void Run()
        {
            var path = AssetDatabase.GenerateUniqueAssetPath("Assets/DefaultsSmoke.controller");
            SettingsPersistence.suppressSave = true;
            EditorWindow window = null;
            try
            {
                var settings = EditorSettings.Instance;
                settings.useLayerDefaults.value = settings.useTransitionDefaults.value = settings.useStateDefaults.value = true;
                settings.defaultLayerWeight.Value = .37f;
                settings.defaultTransition = null;
                ControllerEditorWindow.RebuildTransitionSerializedObject();
                settings.defaultTransition.hasExitTime = false;
                settings.defaultTransition.duration = .125f;
                settings.defaultState = new AnimatorState { writeDefaultValues = false, speed = 2f };
                var controller = AnimatorController.CreateAnimatorControllerAtPath(path);
                var tool = Type.GetType("UnityEditor.Graphs.AnimatorControllerTool, UnityEditor.Graphs");
                window = EditorWindow.GetWindow(tool);
                AccessTools.Property(tool, "animatorController").SetValue(window, controller);
                AccessTools.Method(tool, "AddNewLayer").Invoke(window, null);
                var layer = controller.layers[1];
                Check(layer.defaultWeight == .37f, "Layer weight");
                var gui = AccessTools.Property(tool, "activeGraphGUI").GetValue(window);
                AccessTools.Method(gui.GetType(), "AddStateEmptyCallback").Invoke(gui, new object[] { Vector2.zero });
                var machine = (AnimatorStateMachine)AccessTools.Property(gui.GetType(), "activeStateMachine").GetValue(gui);
                var state = machine.states[0].state;
                Check(!state.writeDefaultValues && state.speed == 2f, "State defaults");
                var other = machine.AddState("Other");
                Check(other.speed == 1f, "Programmatic creation changed");
                var node = Type.GetType("UnityEditor.Graphs.AnimationStateMachine.StateNode, UnityEditor.Graphs");
                var a = ScriptableObject.CreateInstance(node);
                var b = ScriptableObject.CreateInstance(node);
                AccessTools.Field(node, "state").SetValue(a, state);
                AccessTools.Field(node, "state").SetValue(b, other);
                AccessTools.Field(node, "graphGUI").SetValue(a, gui);
                AccessTools.Method(node, "Connect").Invoke(a, new object[] { b, null });
                var edge = state.transitions[0];
                Check(!edge.hasExitTime && edge.duration == .125f && edge.destinationState == other, "Transition");
                Check(HarmonyPatchManager.ArrowOffset(new Vector3(400, 0), 1) == new Vector3(100, 0) &&
                    HarmonyPatchManager.ArrowOffset(new Vector3(0, 100), -1) == new Vector3(0, -30),
                    "Transition arrow stays outside nodes");
                ControllerEditor.MoveAnyTransitions(machine, machine, new[] { edge }, null);
                Check(machine.anyStateTransitions.Contains(edge) && !state.transitions.Contains(edge), "Move to Any State");
                ControllerEditor.MoveAnyTransitions(machine, machine, new[] { edge }, state);
                Check(!machine.anyStateTransitions.Contains(edge) && state.transitions.Contains(edge) &&
                    edge.destinationState == other, "Move from Any State");
                Check(ControllerAudit.IsReferenced(controller, state), "Protect referenced sub-assets");
                Check(ControllerEditor.Related(machine, new[] { state, other }, true, true).Contains(edge), "Shared transitions");
                Check(ControllerEditor.Related(machine, new[] { other }, true, false).Contains(edge), "Incoming transitions");
                Check(ControllerEditor.Related(machine, new[] { state }, false, true).Contains(edge), "Outgoing transitions");
                var packed = ControllerEditor.Pack(machine, new[] { other });
                Check(packed.states.Single().state == other && edge.destinationState == other, "Pack state with incoming transition");
                Check(ControllerEditor.CanUnpack(machine, machine, packed), "Unpack enabled");
                ControllerEditor.Unpack(machine, machine, packed);
                Check(machine.states.Any(c => c.state == other) && edge.destinationState == other, "Unpack state");
                var sourceDriver = state.AddStateMachineBehaviour(AnimatorTypeCache.ParameterDriverType);
                using (var so = new SerializedObject(sourceDriver))
                {
                    var entries = so.FindProperty("parameters");
                    entries.arraySize = 2;
                    entries.GetArrayElementAtIndex(0).FindPropertyRelative("name").stringValue = "First";
                    entries.GetArrayElementAtIndex(1).FindPropertyRelative("name").stringValue = "Second";
                    so.ApplyModifiedProperties();
                    Check(ControllerEditor.DriverRows(new[] { entries }, false).Last().label == "Second", "Driver lookup");
                    entries.MoveArrayElement(1, 0);
                    Check(ControllerEditor.DriverRows(new[] { entries }, false).First().label == "Second", "Driver order");
                    entries.GetArrayElementAtIndex(1).FindPropertyRelative("name").stringValue = "Second";
                    Check(!ControllerEditor.DriverRows(new[] { entries }, false).Any() && ControllerEditor.DriverRows(new[] { entries }, true).Count() == 2, "Ambiguous driver");
                }
                using (var so = new SerializedObject(sourceDriver))
                {
                    var second = state.AddStateMachineBehaviour(AnimatorTypeCache.ParameterDriverType);
                    using var so2 = new SerializedObject(second);
                    var one = so.FindProperty("parameters");
                    var two = so2.FindProperty("parameters");
                    one.arraySize = 3;
                    two.arraySize = 2;
                    void Name(SerializedProperty list, int i, string name) =>
                        list.GetArrayElementAtIndex(i).FindPropertyRelative("name").stringValue = name;
                    Name(one,0,"A"); Name(one,1,"B"); Name(one,2,"A"); Name(two,0,"B"); Name(two,1,"A");
                    var rows = ControllerEditor.DriverRows(new[] { one, two },true).ToArray();
                    Check(rows.Length == 3 && rows[0].label == "A #1 (2/2 drivers)" && rows[1].label == "A #2 (1/2 drivers)" &&
                        rows[0].entries[1].propertyPath == two.GetArrayElementAtIndex(1).propertyPath &&
                        ControllerEditor.DriverRows(new[] { one, two },false).Single().label == "B", "Driver occurrence alignment");
                    foreach (var entry in rows[1].entries) entry.FindPropertyRelative("value").floatValue = 9;
                    Check(one.GetArrayElementAtIndex(2).FindPropertyRelative("value").floatValue == 9 &&
                        two.GetArrayElementAtIndex(1).FindPropertyRelative("value").floatValue != 9, "Partial driver edit isolation");
                    Debug.Log("Driver occurrence matching and subset edits passed");
                }
                ControllerEditor.PasteBehaviours(new[] { other }, new[] { sourceDriver });
                Check(other.behaviours.Single() != sourceDriver, "Independent behaviour");
                using (var so = new SerializedObject(other.behaviours.Single()))
                    Check(so.FindProperty("parameters").arraySize == 2, "Pasted driver parameters");
                // Exercise the actual Animator command with a selected parent category.
                settings.categoryDelimiter.Value = "/";
                settings.displayCategoryView.value = true;
                controller.AddLayer("Wardrobe/Hats/Blue");
                var seed = controller.layers[2];
                seed.AddTag("ordinary");
                seed.AddTag("_category:Outfits/Hats");
                Check(ControllerEditor.LayerCategories(seed, true).SequenceEqual(new[] { "Outfits/Hats" }),
                    "User tags leaked into categories");
                Check(ControllerEditor.InCategory("Wardrobe/Hats", "Wardrobe") &&
                    !ControllerEditor.InCategory("WardrobeExtra", "Wardrobe"), "Category path boundary");
                void SetPanel(string field, object value) =>
                    AccessTools.Field(typeof(HarmonyPatchManager), field).SetValue(null, value);
                void OpenCategory(int mode, string category)
                {
                    SetPanel("categoryController", controller);
                    SetPanel("categoryMode", mode);
                    SetPanel("layerView", mode);
                    SetPanel("openCategory", category);
                }
                OpenCategory(1, "Wardrobe");
                AccessTools.Method(tool, "AddNewLayer").Invoke(window, null);
                AccessTools.Method(tool, "AddNewLayer").Invoke(window, null);
                Check(controller.layers[3].name == "Wardrobe/New Layer" &&
                    controller.layers[4].name.StartsWith("Wardrobe/New Layer") &&
                    controller.layers[3].name != controller.layers[4].name, "Category names and uniqueness");
                OpenCategory(2, "Outfits/Hats");
                AccessTools.Method(tool, "AddNewLayer").Invoke(window, null);
                Check(controller.layers[5].HasTag("_category:Outfits/Hats"), "New layer category tag");
                OpenCategory(0, null);
                for (int i = 5; i >= 2; --i) controller.RemoveLayer(i);
                Debug.Log("Nested layer categories, tag isolation and toolbar creation passed");
                AccessTools.Method(tool, "AddLayer").Invoke(window, new object[] { "Native" });
                Check(controller.layers[2].defaultWeight == 0f, "Named layer received toolbar defaults");
                controller.RemoveLayer(2);
                settings.useLayerDefaults.value = false;
                AccessTools.Method(tool, "AddNewLayer").Invoke(window, null);
                Check(controller.layers[2].defaultWeight == 0f, "Disabled layer defaults");
                var nested = machine.AddStateMachine("Nested");
                nested.AddAnyStateTransition(nested.AddState("Nested state"));
                machine.AddStateMachineTransition(nested, other);
                var states = new List<AnimatorState>();
                var any = new List<AnimatorStateTransition>();
                ControllerAudit.Collect(controller, states, any);
                Check(states.Count == 3 && any.Count == 1, "Nested audit");
                var inventory = new ControllerAssetInventory(controller);
                Check(inventory.states.Contains(state) && inventory.transitions.Contains(edge), "Sub-assets");
                Undo.IncrementCurrentGroup();
                ControllerAudit.ApplyWriteDefaults(new[] { state }, true);
                Undo.FlushUndoRecordObjects();
                Check(state.writeDefaultValues, "Write Defaults bulk edit");
                Undo.PerformUndo();
                Check(!state.writeDefaultValues, "Write Defaults undo");
                Undo.PerformRedo();
                Check(state.writeDefaultValues, "Write Defaults redo");

                controller.AddParameter("Gate", AnimatorControllerParameterType.Bool);
                edge.AddCondition(AnimatorConditionMode.If, 0, "Gate");
                var originalLayer = Array.Find(controller.layers, l => l.stateMachine == machine);
                ControllerEditor.CopySelectedLayers(controller, controller, new[] { originalLayer }, "_2", true);
                var copy = controller.layers[3].stateMachine;
                var copiedEdge = copy.states[0].state.transitions[0];
                Check(copiedEdge.destinationState == copy.states[1].state && copiedEdge.destinationState != other,
                    "Copy destination");
                Check(copiedEdge.conditions[0].parameter == "Gate_2" && edge.conditions[0].parameter == "Gate"
                    && Array.Exists(controller.parameters, p => p.name == "Gate_2"), "Parameter copy");
                Check(copy.stateMachines[0].stateMachine.anyStateTransitions[0].destinationState ==
                    copy.stateMachines[0].stateMachine.states[0].state, "Nested transition copy");
                var outgoing = copy.GetStateMachineTransitions(copy.stateMachines[0].stateMachine);
                Check(outgoing.Length == 1 && outgoing[0].destinationState == copy.states[1].state, "Nested outgoing edge");
                var parentTree = new BlendTree();
                var childTree = new BlendTree();
                parentTree.AddChild(childTree);
                Check(HarmonyPatchManager.ContainsTree(parentTree, childTree, new HashSet<BlendTree>()), "Tree cycle");
                UnityEngine.Object.DestroyImmediate(parentTree);
                UnityEngine.Object.DestroyImmediate(childTree);

                var end = machine.AddState("End");
                ControllerEditor.ConnectStates(new[] { state, other }, new[] { end });
                Check(other.transitions.Length == 1 && state.transitions.Length == 2, "Bulk connect");
                ControllerEditor.Redirect(new[] { edge }, end);
                Check(edge.destinationState == end && edge.conditions[0].parameter == "Gate", "Redirect");
                ControllerEditor.ReverseTransitions(machine, new[] { edge }, true);
                Check(end.transitions[0].destinationState == state &&
                    end.transitions[0].conditions[0].mode == AnimatorConditionMode.IfNot, "Reverse condition");
                ControllerEditor.Replicate(new[] { edge }, new[] { other });
                Check(other.transitions[1].destinationState == end && other.transitions[1].conditions[0].parameter == "Gate",
                    "Replicate conditions");
                ControllerEditor.CopyStates(controller, machine, machine.states, Array.FindIndex(controller.layers, l => l.stateMachine == machine));
                Check(Unsupported.HasStateMachineDataInPasteboard(), "State clipboard");
                var pasteTo = controller.layers[2].stateMachine;
                Unsupported.PasteToStateMachineFromPasteboard(pasteTo, controller, 2, new Vector3(300, 200));
                Check(pasteTo.states.Length == machine.states.Length, "State paste");
                AssetDatabase.SaveAssetIfDirty(controller);
                var fx = AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/AvatarFX.controller");
                if (fx)
                {
                    states.Clear();
                    any.Clear();
                    ControllerAudit.Collect(fx, states, any);
                    Check(states.Count > 0, "Avatar FX audit");
                    Debug.Log($"Avatar FX audit found {states.Count} states and {any.Count} Any State transitions");
                }

                var cache = typeof(Editor).Assembly.GetType("UnityEditor.CustomEditorAttributes");
                var lookup = AccessTools.Method(cache, "FindCustomEditorTypeByType");
                foreach (var name in new[] { "PhysBone", "PhysBoneCollider", "ContactSender", "ContactReceiver" })
                {
                    var component = AccessTools.TypeByName("VRC" + name);
                    foreach (bool multi in new[] { false, true })
                    {
                        var inspector = (Type)lookup.Invoke(null, new object[] { component, multi });
                        Check(inspector?.FullName == "DreadScripts.ADOverhaul." + name + "Editor",
                            $"Inspector for {component} (multi={multi}) was {inspector}");
                    }
                }
                Check(AnimatorGraphReflection.GraphAccessors.ActiveStateMachine, "Active graph");
                var editor = EditorWindow.GetWindow<ControllerEditor>();
                Selection.activeObject = state;
                AccessTools.Method(typeof(ControllerEditor), "OnSelectionChange").Invoke(editor, null);
                Check(ControllerEditor.ActiveController == controller, "Controller selection");
                editor.Close();
                EditorWindow.GetWindow<ControllerEditorWindow>().Close();
                var buildMenu = AccessTools.Method(AccessTools.TypeByName("DreadScripts.ADOverhaul.ADOverhaul"), "BuildContextMenu");
                GenericMenu Menu(Action<GenericMenu> add) => (GenericMenu)buildMenu.Invoke(null, new object[] { add });
                Check(Menu(null).GetItemCount() == 2 && Menu(m => { }).GetItemCount() == 2, "Empty hamburger section");
                Check(Menu(m => m.AddItem(new GUIContent("Switch Editor"), false, () => { })).GetItemCount() == 4,
                    "Inspector hamburger section");
                Debug.Log("Hamburger menu standalone and inspector sections passed");
                var root = new GameObject("Dynamics smoke");
                try
                {
                    var collider = AccessTools.TypeByName("VRCPhysBoneCollider");
                    var from = root.AddComponent(collider);
                    var child = new GameObject("Target");
                    child.transform.parent = root.transform;
                    var to = child.AddComponent(collider);
                    var temporary = new AnimatorState { name = "Toggle test" };
                    QuickToggleWindow.Open(new[] { temporary });
                    var toggle = Resources.FindObjectsOfTypeAll<QuickToggleWindow>()[0];
                    AccessTools.Field(typeof(QuickToggleWindow), "root").SetValue(toggle, root.transform);
                    AccessTools.Field(typeof(QuickToggleWindow), "targets").SetValue(toggle,
                        new List<ComponentQueue> { new ComponentQueue(child) });
                    settings.saveFolder.Value = "Assets";
                    toggle.OnCustomConfirm();
                    var generated = AssetDatabase.GetAssetPath(temporary.motion);
                    Check(temporary.motion is AnimationClip && generated.StartsWith("Assets/"), "Generated clip");
                    Check(AnimationUtility.GetCurveBindings((AnimationClip)temporary.motion).Length == 1, "Generated curve");
                    toggle.Close();
                    AssetDatabase.DeleteAsset(generated);
                    UnityEngine.Object.DestroyImmediate(temporary);
                    var clip = new AnimationClip();
                    QuickToggleWindow.WriteCurve(clip, root.transform, new ComponentQueue(child) { value = 0 });
                    var bindings = AnimationUtility.GetCurveBindings(clip);
                    Check(bindings.Length == 1 && bindings[0].path == "Target" && bindings[0].propertyName == "m_IsActive"
                        && AnimationUtility.GetEditorCurve(clip, bindings[0]).Evaluate(0) == 0, "Toggle curve");
                    var moved = bindings[0];
                    moved.path = "Moved";
                    var curveType = typeof(AnimationWindow).Assembly.GetType("UnityEditorInternal.AnimationWindowCurve", true);
                    var nodeType = typeof(AnimationWindow).Assembly.GetType("UnityEditorInternal.AnimationWindowHierarchyNode", true);
                    var row = Activator.CreateInstance(nodeType, 1, 0, null, bindings[0].type, bindings[0].propertyName, bindings[0].path, "Probe");
                    var curves = Array.CreateInstance(curveType, 1);
                    curves.SetValue(Activator.CreateInstance(curveType, clip, bindings[0], typeof(float)), 0);
                    AccessTools.Field(nodeType, "curves").SetValue(row, curves);
                    var menu = new GenericMenu();
                    settings.aw_active.value = settings.aw_enablePropertyEditing.value = true;
                    HarmonyPatchManager.AnimationPropertyMenu(new[] { row }, true, menu);
                    Check(menu.GetItemCount() == 1, "Animation row context menu");
                    Check(ClipBindingEditor.MoveBinding(clip, bindings[0], moved, false), "Move float binding");
                    Check(AnimationUtility.GetEditorCurve(clip, moved).Evaluate(0) == 0, "Float keys");
                    var reference = EditorCurveBinding.PPtrCurve("Target", typeof(MeshRenderer), "m_Materials.Array.data[0]");
                    var material = new Material(Shader.Find("Standard"));
                    var renderer = child.AddComponent<MeshRenderer>();
                    renderer.sharedMaterial = material;
                    var shaderBinding = EditorCurveBinding.FloatCurve("", typeof(MeshRenderer), "material._Color.r");
                    Check(!string.IsNullOrEmpty(HarmonyPatchManager.MaterialLabel(shaderBinding, child)), "Shader property label");
                    AnimationUtility.SetObjectReferenceCurve(clip, reference, new[] { new ObjectReferenceKeyframe { value = material } });
                    var dest = reference;
                    dest.path = "Moved";
                    Check(ClipBindingEditor.MoveBinding(clip, reference, dest, false), "Move object binding");
                    Check(AnimationUtility.GetObjectReferenceCurve(clip, dest)[0].value == material, "Material reference");
                    UnityEngine.Object.DestroyImmediate(material);
                    UnityEngine.Object.DestroyImmediate(clip);
                    var radius = AccessTools.Field(collider, "radius");
                    var transform = AccessTools.Field(collider, "rootTransform");
                    radius.SetValue(from, .23f);
                    transform.SetValue(from, root.transform);
                    transform.SetValue(to, child.transform);
                    var bone = root.AddComponent(AccessTools.TypeByName("VRCPhysBone"));
                    var secondBone = child.AddComponent(bone.GetType());
                    var applyScalar = AccessTools.Method(AccessTools.TypeByName("DreadScripts.ADOverhaul.PhysBoneEditor"), "ApplyScalar");
                    var bones = Array.CreateInstance(bone.GetType(), 2);
                    bones.SetValue(bone, 0);
                    bones.SetValue(secondBone, 1);
                    var pull = AccessTools.Field(bone.GetType(), "pull");
                    pull.SetValue(bone, .1f);
                    pull.SetValue(secondBone, .3f);
                    void Drag(float next, bool same, bool single) => applyScalar.Invoke(null,
                        new object[] { bones, bone, "pull", next, 0f, 1f, same, single });
                    Drag(.2f, false, false);
                    Check(Mathf.Approximately((float)pull.GetValue(secondBone), .4f), "Relative drag");
                    Drag(.6f, true, false);
                    Check(Mathf.Approximately((float)pull.GetValue(secondBone), .6f), "Shift drag");
                    Drag(.7f, false, true);
                    Check(Mathf.Approximately((float)pull.GetValue(secondBone), .6f), "Alt drag");
                    var membership = AccessTools.Method(AccessTools.TypeByName("DreadScripts.ADOverhaul.PhysBoneEditor"), "SetMembership");
                    using (var so = new SerializedObject(bone))
                    {
                        var list = so.FindProperty("colliders");
                        foreach (bool include in new[] { true, true, false })
                        {
                            membership.Invoke(null, new object[] { list, to, include });
                            so.ApplyModifiedProperties();
                            Check(list.arraySize == (include ? 1 : 0), "Collider membership");
                        }
                    }
                    using (var original = new SerializedObject(bone))
                    {
                        original.FindProperty("rootTransform").objectReferenceValue = child.transform;
                        foreach (string key in new[] { "ignoreTransforms", "colliders" })
                        {
                            var array = original.FindProperty(key);
                            array.arraySize = 1;
                            array.GetArrayElementAtIndex(0).objectReferenceValue = key == "colliders" ? to : child.transform;
                        }
                        original.ApplyModifiedProperties();
                        var simulationClone = UnityEngine.Object.Instantiate(root);
                        var clone = simulationClone.GetComponent(bone.GetType());
                        pull.SetValue(clone, .41f);
                        AccessTools.Method(AccessTools.TypeByName("DreadScripts.ADOverhaul.ADOverhaul"), "ApplyTestValues")
                            .Invoke(null, new object[] { clone, bone });
                        UnityEngine.Object.DestroyImmediate(simulationClone);
                        original.Update();
                        Check((float)pull.GetValue(bone) == .41f &&
                            original.FindProperty("rootTransform").objectReferenceValue == child.transform &&
                            original.FindProperty("ignoreTransforms").GetArrayElementAtIndex(0).objectReferenceValue == child.transform &&
                            original.FindProperty("colliders").GetArrayElementAtIndex(0).objectReferenceValue == to,
                            "Simulation writeback lost scene references");
                        Debug.Log("Simulation writeback survived clone destruction");
                    }
                    var copier = AccessTools.TypeByName("DreadScripts.ADOverhaul.DynamicsSettingsCopy");
                    AccessTools.Method(copier, "SelectSource").Invoke(null, new object[] { new MenuCommand(from) });
                    AccessTools.Method(copier, "Copy").Invoke(null, new object[] { new MenuCommand(to) });
                    Check((float)radius.GetValue(to) == .23f, $"Collider radius was {radius.GetValue(to)}");
                    Check((Transform)transform.GetValue(to) == child.transform, "Collider root changed");
                }
                finally { UnityEngine.Object.DestroyImmediate(root); }
                var wrapper = machine.AddStateMachine("Wrapper");
                var inner = wrapper.AddState(other.name);
                wrapper.defaultState = inner;
                var sub = wrapper.AddStateMachine("Inner");
                var leaf = sub.AddState("Leaf");
                var innerRoute = wrapper.AddStateMachineTransition(sub, inner);
                var enter = state.AddTransition(wrapper);
                var leave = inner.AddExitTransition();
                var outRoute = machine.AddStateMachineTransition(wrapper, other);
                var anyInner = wrapper.AddAnyStateTransition(leaf);
                outRoute.AddCondition(AnimatorConditionMode.If, 0, "Gate");
                Check(!ControllerEditor.CanUnpack(machine, machine, wrapper), "Conditional route guard");
                outRoute.conditions = Array.Empty<AnimatorCondition>();
                ControllerEditor.Unpack(machine, machine, wrapper);
                Check(machine.stateMachines.Any(c => c.stateMachine == sub) &&
                    machine.GetStateMachineTransitions(sub).Contains(innerRoute), "Unpack nested routing");
                Check(inner.name != other.name && enter.destinationState == inner &&
                    !leave.isExit && leave.destinationState == other && machine.anyStateTransitions.Contains(anyInner),
                    "Unpack incoming, exit and Any State links");
                Undo.FlushUndoRecordObjects();
                Undo.PerformUndo();
                Check(machine.stateMachines.Any(c => c.stateMachine == wrapper) && enter.destinationStateMachine == wrapper &&
                    leave.isExit && wrapper.GetStateMachineTransitions(sub).Contains(innerRoute), "Undo unpack");
                Undo.PerformRedo();
                Check(machine.GetStateMachineTransitions(sub).Contains(innerRoute) && leave.destinationState == other,
                    "Redo unpack");
                int layerIndex = Array.FindIndex(controller.layers, layer => layer.stateMachine == machine);
                var savedPath = AssetDatabase.GenerateUniqueAssetPath("Assets/UnpackPersistence.controller");
                try
                {
                    AssetDatabase.SaveAssetIfDirty(controller);
                    Check(AssetDatabase.CopyAsset(path, savedPath), "Persist unpacked controller");
                    AssetDatabase.ImportAsset(savedPath, ImportAssetOptions.ForceSynchronousImport);
                    var saved = AssetDatabase.LoadAssetAtPath<AnimatorController>(savedPath).layers[layerIndex].stateMachine;
                    var savedSub = saved.stateMachines.Single(c => c.stateMachine.name == sub.name).stateMachine;
                    var savedInner = saved.states.Single(c => c.state.name == inner.name).state;
                    Check(saved.GetStateMachineTransitions(savedSub).Single().destinationState == savedInner &&
                        savedInner.transitions.Single().destinationState.name == other.name &&
                        saved.anyStateTransitions.Any(t => t.destinationState == savedSub.defaultState),
                        "Unpacked routes survive reimport");
                }
                finally { AssetDatabase.DeleteAsset(savedPath); }
                var area = machine.AddStateMachine("Layout");
                var first = area.AddState("First", new Vector3(100, 100));
                var branch = area.AddStateMachine("Branch", new Vector3(300, 200));
                branch.AddState("Inside");
                var route = area.AddStateMachineTransition(branch, first);
                var mixed = ControllerEditor.Pack(area, new[] { first }, branch);
                Check(area.stateMachines.Single().position == new Vector3(200, 150) &&
                    mixed.GetStateMachineTransitions(branch).Contains(route), "Mixed selection pack");
                var movedGroups = area.stateMachines;
                movedGroups[0].position = new Vector3(500, 500);
                area.stateMachines = movedGroups;
                ControllerEditor.Unpack(machine, area, mixed);
                Check(area.states.Single().position == new Vector3(400, 450) &&
                    area.stateMachines.Single().position == new Vector3(600, 550), "Unpack around moved group");
                var simple = area.AddStateMachine("Entry override");
                simple.AddState("Default");
                var chosenEntry = simple.AddState("Explicit entry");
                simple.AddEntryTransition(chosenEntry);
                var incomingEntry = area.states.First().state.AddTransition(simple);
                ControllerEditor.Unpack(machine, area, simple);
                Check(incomingEntry.destinationState == chosenEntry, "Unconditional entry was lost");
                Debug.Log("Batch layer repair, shared folder clip and unconditional entry passed");
                var complex = area.AddStateMachine("Conditional");
                var target = complex.AddState("Target");
                var subgroup = complex.AddStateMachine("Subgroup");
                complex.AddEntryTransition(target).AddCondition(AnimatorConditionMode.If, 0, "Gate");
                Check(!ControllerEditor.CanUnpack(machine, area, complex), "Entry protection");
                ControllerEditor.UnpackContents(area, complex);
                Check(area.states.Any(c => c.state == target) && area.stateMachines.Any(c => c.stateMachine == subgroup),
                    "Unpack contents only");
                Undo.FlushUndoRecordObjects();
                Undo.PerformUndo();
                Check(area.stateMachines.Any(c => c.stateMachine == complex) && complex.entryTransitions.Length == 1 &&
                    complex.states.Single().state == target, "Undo contents-only unpack");
                var externalPath = AssetDatabase.GenerateUniqueAssetPath("Assets/ReferenceProbe.controller");
                try
                {
                    var animation = new AnimationClip { name = "External reference" };
                    AssetDatabase.AddObjectToAsset(animation, controller);
                    AssetDatabase.SaveAssetIfDirty(controller);
                    var consumer = AnimatorController.CreateAnimatorControllerAtPath(externalPath);
                    consumer.layers[0].stateMachine.AddState("Uses clip").motion = animation;
                    AssetDatabase.SaveAssetIfDirty(consumer);
                    AssetDatabase.ImportAsset(externalPath, ImportAssetOptions.ForceSynchronousImport);
                    Check(ControllerAudit.MayReference(externalPath, controller, animation), "External reference guard");
                }
                finally { AssetDatabase.DeleteAsset(externalPath); }
                CheckLayerAndParameterMenus();
                CheckAvatarTools();
                CheckBlendTreeCommands();
                CheckColliderCommands();
                Debug.Log("Controller defaults smoke passed");
            }
            finally
            {
                if (window) window.Close();
                AssetDatabase.DeleteAsset(path);
                SettingsPersistence.suppressSave = false;
            }
        }
    }
}
