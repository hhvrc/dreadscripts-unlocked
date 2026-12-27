// Stage in the disposable Controller Editor assembly.
using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace DreadScripts.ControllerEditor
{
    public static class SyncedLayerProbe
    {
        public static void Start(Action<int> done)
        {
            string folder = AssetDatabase.GUIDToAssetPath(AssetDatabase.CreateFolder("Assets", "Sync" + Guid.NewGuid().ToString("N")));
            int result = 1;
            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            try
            {
                var source = AnimatorController.CreateAnimatorControllerAtPath(folder + "/Source.controller");
                source.AddLayer("Spacer");
                source.AddLayer("Leader");
                source.AddLayer("Follower");
                var layers = source.layers;
                var state = layers[2].stateMachine.AddStateMachine("Nested").AddState("Walk");
                var clip = new AnimationClip { name = "Alternate" };
                AssetDatabase.CreateAsset(clip, folder + "/Alternate.anim");
                var type = TypeCache.GetTypesDerivedFrom<StateMachineBehaviour>().Single(t => t.Name == "VRCAvatarParameterDriver");
                var driver = (StateMachineBehaviour)ScriptableObject.CreateInstance(type);
                driver.name = "Override";
                AssetDatabase.AddObjectToAsset(driver, source);
                layers[3].syncedLayerIndex = 2;
                layers[3].syncedLayerAffectsTiming = true;
                layers[3].SetOverrideMotion(state, clip);
                layers[3].SetOverrideBehaviours(state, new[] { driver });
                source.layers = layers;
                Save(source);
                Check(source, 2, 3, false);
                var target = AnimatorController.CreateAnimatorControllerAtPath(folder + "/Target.controller");
                Undo.IncrementCurrentGroup();
                Undo.RegisterCompleteObjectUndo(target, "Copy synced layers");
                ControllerEditor.CopySelectedLayers(source, target, source.layers.Skip(2).ToArray(), "", true);
                Inspect(target, 1, 2);
                Check(target, 1, 2, true);
                Undo.PerformUndo();
                if (target.layers.Length != 1) throw new Exception("Undo left copied layers");
                Undo.PerformRedo();
                Check(target, 1, 2, true);
                ControllerEditor.LayerCommand(source, 3, "Copy");
                Undo.IncrementCurrentGroup();
                Undo.RegisterCompleteObjectUndo(source, "Delete layer");
                AvatarTools.RemoveLayer(source, 1);
                Inspect(source, 1, 2);
                Check(source, 1, 2, false);
                Undo.PerformUndo();
                Check(source, 2, 3, false);
                Undo.PerformRedo();
                Check(source, 1, 2, false);
                Debug.Log("Synced layer deletion, Undo and Redo passed");
                Check(target, 1, 2, true);
                Save(target);
                Check(target, 1, 2, true);
                Debug.Log("Synced nested motion and behaviour overrides survived copy and reimport");
                ControllerEditor.LayerCommand(source, 0, "Paste");
                Check(source, 2, 1, true);
                Check(source, 2, 3, false);
                Save(source);
                Check(source, 2, 1, true);
                Check(source, 2, 3, false);
                Debug.Log("Synced clipboard followed leader after deletion and insertion");
                var reversed = AnimatorController.CreateAnimatorControllerAtPath(folder + "/Reverse.controller");
                ControllerEditor.CopySelectedLayers(source, reversed, source.layers.Skip(2).Reverse().ToArray(), "", true);
                Save(reversed);
                Check(reversed, 2, 1, true);
                Debug.Log("Synced follower-first copy and reimport passed");
                // Rename a parameter used only by an override motion and its driver.
                source.AddParameter("Drive", AnimatorControllerParameterType.Float);
                var tree = new BlendTree { name = "Nested Override", blendParameter = "Drive" };
                AssetDatabase.AddObjectToAsset(tree, source);
                tree.AddChild(clip);
                using (var so = new SerializedObject(driver))
                {
                    var rows = so.FindProperty("parameters");
                    rows.arraySize = 1;
                    rows.GetArrayElementAtIndex(0).FindPropertyRelative("name").stringValue = "Drive";
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
                var updated = source.layers;
                updated[3].SetOverrideMotion(state, tree);
                source.layers = updated;
                var mapped = AnimatorController.CreateAnimatorControllerAtPath(folder + "/Mapped.controller");
                ControllerEditor.CopySelectedLayers(source, mapped, updated.Skip(2).ToArray(), "_copy", true);
                Save(mapped);
                var mappedLayers = mapped.layers;
                var mappedState = mappedLayers[1].stateMachine.stateMachines.Single().stateMachine.states.Single().state;
                var mappedTree = mappedLayers[2].GetOverrideMotion(mappedState) as BlendTree;
                var mappedDriver = mappedLayers[2].GetOverrideBehaviours(mappedState).Single();
                if (!mappedTree || mappedTree == tree || mappedTree.blendParameter != "Drive_copy" ||
                    mappedTree.children.Single().motion != clip || tree.blendParameter != "Drive" ||
                    mapped.parameters.Single().name != "Drive_copy" ||
                    ParameterName(mappedDriver) != "Drive_copy" || ParameterName(driver) != "Drive")
                    throw new Exception("Synced parameter remapping failed");
                Debug.Log("Synced blend tree and driver rename survived reimport without editing source");
                Undo.IncrementCurrentGroup();
                int renameGroup = Undo.GetCurrentGroup();
                Undo.RegisterCompleteObjectUndo(mapped, "Rename override parameter");
                ControllerEditor.RewriteLayerParameters(mappedLayers, mappedLayers,
                    name => name == "Drive_copy" ? "Renamed" : name, new System.Collections.Generic.HashSet<string> { "Drive_copy" });
                mapped.layers = mappedLayers;
                Undo.CollapseUndoOperations(renameGroup);
                CheckRename("Renamed");
                Undo.PerformUndo();
                CheckRename("Drive_copy");
                Undo.PerformRedo();
                CheckRename("Renamed");
                Save(mapped);
                CheckRename("Renamed");

                void CheckRename(string expected)
                {
                    var current = mapped.layers;
                    var leader = current[1].stateMachine.stateMachines.Single().stateMachine.states.Single().state;
                    var overrideTree = current[2].GetOverrideMotion(leader) as BlendTree;
                    var overrideDriver = current[2].GetOverrideBehaviours(leader).Single();
                    if (!overrideTree || overrideTree.blendParameter != expected || ParameterName(overrideDriver) != expected ||
                        tree.blendParameter != "Drive" || ParameterName(driver) != "Drive")
                        throw new Exception("In-place synced rename or source isolation failed");
                }
                result = 0;

                string ParameterName(StateMachineBehaviour behaviour)
                {
                    using var so = new SerializedObject(behaviour);
                    return so.FindProperty("parameters").GetArrayElementAtIndex(0).FindPropertyRelative("name").stringValue;
                }

                void Save(AnimatorController controller)
                {
                    EditorUtility.SetDirty(controller);
                    AssetDatabase.SaveAssetIfDirty(controller);
                    AssetDatabase.ImportAsset(AssetDatabase.GetAssetPath(controller), ImportAssetOptions.ForceUpdate);
                }

                void Inspect(AnimatorController controller, int leader, int follower)
                {
                    var current = controller.layers;
                    var key = current[leader].stateMachine.stateMachines.Single().stateMachine.states.Single().state;
                    Debug.Log($"Sync {controller.name} index={current[follower].syncedLayerIndex} motion={current[follower].GetOverrideMotion(key)} behaviours={current[follower].GetOverrideBehaviours(key)?.Length}");
                }

                void Check(AnimatorController controller, int leader, int follower, bool copied)
                {
                    var current = controller.layers;
                    var key = current[leader].stateMachine.stateMachines.Single().stateMachine.states.Single().state;
                    var layer = current[follower];
                    var overrides = layer.GetOverrideBehaviours(key);
                    if (layer.syncedLayerIndex != leader || !layer.syncedLayerAffectsTiming ||
                        layer.GetOverrideMotion(key) != clip || overrides?.Length != 1 || !overrides[0] ||
                        overrides[0].GetType() != type || (overrides[0] == driver) == copied ||
                        AssetDatabase.GetAssetPath(overrides[0]) != AssetDatabase.GetAssetPath(controller))
                        throw new Exception("Incorrect synced layer on " + controller.name + " index=" + layer.syncedLayerIndex);
                }
            }
            catch (Exception error) { Debug.LogException(error); }
            finally
            {
                Undo.RevertAllDownToGroup(group);
                AssetDatabase.DeleteAsset(folder);
            }
            done(result);
        }
    }
}
