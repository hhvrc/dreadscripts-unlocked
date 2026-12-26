// Disposable ADOverhaul assembly. Exercise Unity's actual Prefab Stage save callbacks.
using System;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using VRC.SDK3.Dynamics.PhysBone.Components;

namespace DreadScripts.ADOverhaul
{
    public static class PrefabPreviewProbe
    {
        public static void Start(Action<int> done, bool automatic = false)
        {
            if (PrefabStageUtility.GetCurrentPrefabStage() || ADOverhaul.isTesting)
                throw new InvalidOperationException("A stage or preview is already active");
            var prior = Selection.objects;
            var path = AssetDatabase.GenerateUniqueAssetPath("Assets/PreviewFixture.prefab");
            var root = new GameObject(System.IO.Path.GetFileNameWithoutExtension(path));
            var bone = root.AddComponent<VRCPhysBone>();
            bone.endpointPosition = Vector3.down * .2f;
            bone.pull = .2f;
            new GameObject("Already hidden").transform.SetParent(root.transform, false);
            PrefabUtility.SaveAsPrefabAsset(root, path);
            UnityEngine.Object.DestroyImmediate(root);
            string basePath = path;
            if (automatic)
            {
                path = AssetDatabase.GenerateUniqueAssetPath("Assets/PreviewVariant.prefab");
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(basePath));
                instance.name = System.IO.Path.GetFileNameWithoutExtension(path);
                PrefabUtility.SaveAsPrefabAsset(instance, path);
                UnityEngine.Object.DestroyImmediate(instance);
                if (PrefabUtility.GetPrefabAssetType(AssetDatabase.LoadAssetAtPath<GameObject>(path)) != PrefabAssetType.Variant)
                    throw new Exception("Expected prefab variant");
            }
            PrefabStage stage = null;
            VRCPhysBone clone = null;
            var autoSave = typeof(PrefabStage).GetProperty("autoSave", BindingFlags.NonPublic | BindingFlags.Instance);
            bool? priorAutoSave = null;
            int saves = 0;
            double deadline = 0;
            void CountSave(GameObject saved)
            {
                if (saved == root) saves++;
            }
            int step = 0;
            double next = EditorApplication.timeSinceStartup;
            EditorApplication.update += Tick;

            bool Dirty() => (bool)typeof(PrefabStage).GetProperty("hasUnsavedChanges",
                BindingFlags.NonPublic | BindingFlags.Instance).GetValue(stage);

            void Save()
            {
                var save = typeof(PrefabStage).GetMethod("SavePrefab", BindingFlags.NonPublic | BindingFlags.Instance);
                if (!(bool)save.Invoke(stage, null)) throw new Exception("Prefab Stage save failed");
            }

            void Verify(float expected)
            {
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                Debug.Log($"Prefab saved active={asset.activeSelf} pull={asset.GetComponent<VRCPhysBone>().pull} children={asset.transform.childCount}");
                if (!asset.activeSelf || asset.GetComponent<VRCPhysBone>().pull != expected || asset.transform.childCount != 1 || !asset.transform.Find("Already hidden"))
                    throw new Exception("Prefab stored temporary preview state");
            }

            void Tick()
            {
                if (EditorApplication.timeSinceStartup < next) return;
                next = EditorApplication.timeSinceStartup + .6;
                try
                {
                    switch (step++)
                    {
                        case 0:
                            stage = PrefabStageUtility.OpenPrefab(path);
                            if (automatic)
                            {
                                priorAutoSave = (bool)autoSave.GetValue(stage);
                                autoSave.SetValue(stage, true);
                                if (!(bool)autoSave.GetValue(stage)) throw new Exception("Auto Save unavailable");
                                PrefabStage.prefabSaved += CountSave;
                            }
                            break;
                        case 1:
                            root = stage.prefabContentsRoot;
                            bone = root.GetComponent<VRCPhysBone>();
                            SceneVisibilityManager.instance.Hide(root.transform.GetChild(0).gameObject, false);
                            Selection.activeGameObject = root;
                            ADOverhaul.ToggleTestMode();
                            clone = Selection.activeGameObject.GetComponent<VRCPhysBone>();
                            Debug.Log($"Prefab preview original={root.scene.handle} clone={clone.gameObject.scene.handle} active={root.activeSelf} hidden={SceneVisibilityManager.instance.IsHidden(root)} dirty={Dirty()}");
                            if (!clone || clone == bone || !root.activeSelf || !SceneVisibilityManager.instance.IsHidden(root) ||
                                root.sceneCullingMask != clone.gameObject.sceneCullingMask ||
                                SceneVisibilityManager.instance.IsHidden(clone.gameObject) || Dirty())
                                throw new Exception("Prefab preview failed");
                            PhysBoneEditor.ApplyScalar(new[] { clone }, clone, "pull", .65f, 0, 1, true, true);
                            if (automatic)
                            {
                                using var edited = new SerializedObject(bone);
                                edited.FindProperty("radius").floatValue = .17f;
                                edited.ApplyModifiedProperties();
                                deadline = EditorApplication.timeSinceStartup + 30;
                            }
                            else
                            {
                                Save();
                                Verify(.2f);
                            }
                            break;
                        case 2:
                            if (automatic)
                            {
                                if (WaitForSave(1)) return;
                                Verify(.2f);
                                VerifyRadius();
                            }
                            if (!root.activeSelf || !ADOverhaul.isTesting || clone.pull != .65f || Dirty())
                                throw new Exception("Save interrupted pending edit");
                            ADOverhaul.ApplyPendingChanges(new UnityEngine.Object[] { clone });
                            if (automatic)
                            {
                                if (bone.radius != .17f) throw new Exception("Apply overwrote newer original radius");
                                deadline = EditorApplication.timeSinceStartup + 30;
                            }
                            else
                            {
                                Save();
                                Verify(.65f);
                            }
                            Debug.Log("Prefab pending and applied values stayed separate across saves");
                            break;
                        case 3:
                            if (automatic)
                            {
                                if (WaitForSave(2)) return;
                                Verify(.65f);
                                VerifyRadius();
                                Debug.Log("Variant Auto Save preserved original radius and applied preview pull");
                            }
                            if (Dirty()) throw new Exception("Prefab save dirtied the stage again");
                            ADOverhaul.ToggleTestMode();
                            if (Dirty() || SceneVisibilityManager.instance.IsHidden(root))
                                throw new Exception("Stop left a dirty or hidden prefab");
                            if (!SceneVisibilityManager.instance.IsHidden(root.transform.GetChild(0).gameObject))
                                throw new Exception("Stop revealed a previously hidden child");
                            Debug.Log("Prefab Stop preserved previously hidden children");
                            Selection.activeGameObject = root;
                            ADOverhaul.ToggleTestMode();
                            clone = Selection.activeGameObject.GetComponent<VRCPhysBone>();
                            if (!clone || clone == bone || Dirty()) throw new Exception("Restart dirtied the stage");
                            Debug.Log("Prefab save, Stop and restart kept the stage clean");
                            RestoreAutoSave();
                            StageUtility.GoToMainStage();
                            break;
                        default:
                            if (PrefabStageUtility.GetCurrentPrefabStage() || ADOverhaul.isTesting || clone)
                                throw new Exception($"After closing stage: current={PrefabStageUtility.GetCurrentPrefabStage()} testing={ADOverhaul.isTesting} clone={clone} original={root}");
                            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                            Verify(.65f);
                            if (automatic)
                            {
                                VerifyRadius();
                                var parent = AssetDatabase.LoadAssetAtPath<GameObject>(basePath).GetComponent<VRCPhysBone>();
                                if (parent.pull != .2f || parent.radius == .17f || !parent.gameObject.activeSelf || saves != 2)
                                    throw new Exception("Preview changed base prefab or caused extra saves");
                                Debug.Log("Two automatic saves, variant reimport and untouched base prefab passed");
                            }
                            Debug.Log("Closing Prefab Stage stopped preview and preserved activation on reimport");
                            Finish(0);
                            break;
                    }
                }
                catch (Exception e) { Debug.LogException(e); Finish(1); }
            }

            bool WaitForSave(int count)
            {
                if (saves >= count && !Dirty()) return false;
                if (EditorApplication.timeSinceStartup > deadline) throw new Exception("No Auto Save " + count);
                step--;
                return true;
            }

            void VerifyRadius()
            {
                if (AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponent<VRCPhysBone>().radius != .17f)
                    throw new Exception("Variant lost the radius edit");
            }

            void RestoreAutoSave()
            {
                PrefabStage.prefabSaved -= CountSave;
                if (priorAutoSave.HasValue && stage)
                {
                    autoSave.SetValue(stage, priorAutoSave.Value);
                    priorAutoSave = null;
                }
            }

            void Finish(int code)
            {
                EditorApplication.update -= Tick;
                RestoreAutoSave();
                if (ADOverhaul.isTesting) ADOverhaul.ToggleTestMode();
                if (stage && PrefabStageUtility.GetCurrentPrefabStage() == stage)
                {
                    if (Dirty()) stage.ClearDirtiness();
                    StageUtility.GoToMainStage();
                }
                Selection.objects = prior;
                AssetDatabase.DeleteAsset(path);
                if (automatic) AssetDatabase.DeleteAsset(basePath);
                done(code);
            }
        }
    }
}
