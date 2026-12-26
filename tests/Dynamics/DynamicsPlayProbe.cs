// Stage only in the ADOverhaul editor assembly of a disposable project.
using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Bone = VRC.SDK3.Dynamics.PhysBone.Components.VRCPhysBone;

namespace DreadScripts.ADOverhaul
{
    [InitializeOnLoad]
    internal static class DynamicsPlayProbe
    {
        const string Key = "DreadTests.PlayProbe";
        static DynamicsPlayProbe() => EditorApplication.playModeStateChanged += Changed;

        public static void Run()
        {
            string path = AssetDatabase.GenerateUniqueAssetPath("Assets/DreadWriteback.unity");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var root = new GameObject("Test rig");
            for (int i = 0; i < 2; i++)
            {
                var child = new GameObject("Duplicate name");
                child.transform.parent = root.transform;
                child.AddComponent<Bone>().pull = .1f;
            }
            if (!EditorSceneManager.SaveScene(scene,path)) throw new Exception("Save fixture");
            if (Mathf.Abs(DynamicsTable.Loop(.9f,.3f,0,1) - .2f) > .001f) throw new Exception("Loop range");
            SessionState.SetString(Key,path);
            EditorApplication.EnterPlaymode();
        }

        static double started;
        static int updates;
        static Bone[] live;

        static void Exercise()
        {
            try
            {
                double elapsed = EditorApplication.timeSinceStartup - started;
                if (elapsed > 120) throw new Exception("Play Mode probe timed out");
                if (!EditorApplication.isPlaying || live.Any(b => !b)) throw new Exception("Lost live PhysBone");
                updates++;
                live[0].transform.localRotation = Quaternion.Euler(0, Mathf.Sin((float)elapsed * 2) * 20, 0);
                live[0].pull = .45f;
                live[1].pull = .75f;
                if (elapsed < 30 || updates < 100) return;
                EditorApplication.update -= Exercise;
                live[0].pullCurve = AnimationCurve.Linear(0, .2f, 1, .8f);
                live[1].endpointPosition = new Vector3(.1f, .2f, .3f);
                SessionState.SetString(Key + ".data", JsonUtility.ToJson(new DynamicsTable.Snapshot
                    { rows = live.Select(DynamicsTable.Row.Read).ToList() }));
                Debug.Log($"Extended play capture after {updates} updates over {elapsed:F1} seconds");
                EditorApplication.ExitPlaymode();
            }
            catch (Exception error)
            {
                EditorApplication.update -= Exercise;
                SessionState.EraseString(Key);
                Debug.LogException(error);
                EditorApplication.Exit(1);
            }
        }

        static void Verify(Bone[] result)
        {
            if (result.Length != 2 || result[0].pull != .45f || result[1].pull != .75f ||
                result[0].pullCurve == null || Mathf.Abs(result[0].pullCurve.Evaluate(.5f) - .5f) > .001f ||
                result[1].endpointPosition != new Vector3(.1f, .2f, .3f))
                throw new Exception("Scalar, curve or vector writeback mismatch");
        }

        static void Changed(PlayModeStateChange mode)
        {
            var path = SessionState.GetString(Key,"");
            if (path == "") return;
            try
            {
                if (mode == PlayModeStateChange.EnteredPlayMode)
                {
                    live = GameObject.Find("Test rig").GetComponentsInChildren<Bone>();
                    started = EditorApplication.timeSinceStartup;
                    updates = 0;
                    EditorApplication.update += Exercise;
                }
                if (mode != PlayModeStateChange.EnteredEditMode) return;
                SessionState.EraseString(Key);
                var count = DynamicsTable.Restore(SessionState.GetString(Key + ".data",""));
                var result = GameObject.Find("Test rig").GetComponentsInChildren<Bone>();
                if (count != 2) throw new Exception("Writeback count mismatch");
                Verify(result);
                Undo.FlushUndoRecordObjects();
                Undo.PerformUndo();
                if (result.Any(b => b.pull != .1f)) throw new Exception("Undo writeback");
                Undo.PerformRedo();
                Verify(result);
                if (!EditorSceneManager.SaveScene(result[0].gameObject.scene)) throw new Exception("Save writeback");
                EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                Verify(GameObject.Find("Test rig").GetComponentsInChildren<Bone>());
                Debug.Log("Extended play curve, vector, Redo and scene reload passed");
                SessionState.EraseString(Key + ".data");
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                AssetDatabase.DeleteAsset(path);
                Debug.Log("Play Mode exit, multi-target writeback and Undo passed");
                EditorApplication.Exit(0);
            }
            catch (Exception error)
            {
                SessionState.EraseString(Key);
                Debug.LogException(error);
                EditorApplication.Exit(1);
            }
        }
    }
}
