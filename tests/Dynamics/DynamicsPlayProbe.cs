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

        static void Changed(PlayModeStateChange mode)
        {
            var path = SessionState.GetString(Key,"");
            if (path == "") return;
            try
            {
                if (mode == PlayModeStateChange.EnteredPlayMode)
                {
                    var bones = GameObject.Find("Test rig").GetComponentsInChildren<Bone>();
                    bones[0].pull = .45f;
                    bones[1].pull = .75f;
                    SessionState.SetString(Key + ".data",JsonUtility.ToJson(new DynamicsTable.Snapshot
                        { rows = bones.Select(DynamicsTable.Row.Read).ToList() }));
                    EditorApplication.delayCall += EditorApplication.ExitPlaymode;
                }
                if (mode != PlayModeStateChange.EnteredEditMode) return;
                SessionState.EraseString(Key);
                var count = DynamicsTable.Restore(SessionState.GetString(Key + ".data",""));
                var result = GameObject.Find("Test rig").GetComponentsInChildren<Bone>();
                if (count != 2 || result[0].pull != .45f || result[1].pull != .75f) throw new Exception("Writeback mismatch");
                Undo.PerformUndo();
                if (result.Any(b => b.pull != .1f)) throw new Exception("Undo writeback");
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
