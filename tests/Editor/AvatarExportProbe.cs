using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using VRC.Core;
using VRC.SDKBase.Editor;
using VRC.SDK3.Avatars.Components;

public static class AvatarExportProbe
{
    static void Call(string name, params object[] args)
    {
        const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Static |
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
        typeof(VRC_SdkBuilder).GetMethod(name, flags).Invoke(null, args);
    }

    public static void Run()
    {
        if (!Application.isBatchMode) throw new InvalidOperationException("Use a disposable batch project");
        var scene = EditorSceneManager.OpenScene(Environment.GetEnvironmentVariable("DREAD_TEST_SCENE"));
        var candidates = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<VRCAvatarDescriptor>(true)).ToArray();
        foreach (var candidate in candidates) Debug.Log("Avatar candidate " + candidate.name);
        var avatar = candidates.Single(c => c.name == Environment.GetEnvironmentVariable("DREAD_TEST_AVATAR"));
        avatar.gameObject.SetActive(true);
        string bundle = null, failure = null;
        Call("ClearCallbacks");
        try
        {
            VRC_SdkBuilder.shouldBuildUnityPackage = false;
            Call("RegisterBuildErrorCallback", new EventHandler<string>((sender, error) => failure = error));
            Call("RegisterBuildSuccessCallback", new EventHandler<(string, string)>((sender, result) => bundle = result.Item1));
            VRC_SdkBuilder.RunExportAvatarBlueprint(avatar.gameObject);
            if (failure != null || !File.Exists(bundle)) throw new Exception(failure ?? "No exported bundle");
            var loaded = AssetBundle.LoadFromFile(bundle);
            if (!loaded) throw new InvalidDataException("Unity could not reopen the exported bundle");
            try
            {
                var prefab = loaded.LoadAllAssets<GameObject>().Single(o => o.GetComponent<VRCAvatarDescriptor>());
                var renderers = prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                var animators = prefab.GetComponentsInChildren<Animator>(true);
                if (!renderers.Any(r => r.sharedMesh) || animators.Length == 0)
                    throw new InvalidDataException("Missing avatar mesh or animator in exported prefab");
                var descriptor = prefab.GetComponent<VRCAvatarDescriptor>();
                var controllers = descriptor.baseAnimationLayers.Select(layer => layer.animatorController)
                    .Where(c => c).Distinct().ToArray();
                if (controllers.Length == 0) throw new InvalidDataException("No playable layer controllers in exported prefab");
                Debug.Log($"Bundle reload passed with {renderers.Length} skinned renderers, {animators.Length} animators, " +
                    $"{controllers.Length} playable controllers and {controllers.SelectMany(c => c.animationClips).Distinct().Count()} unique clips");
            }
            finally { loaded.Unload(true); }
            Debug.Log($"Local avatar export passed {new FileInfo(bundle).Length} bytes");
        }
        finally { Call("ClearCallbacks"); }
    }
}
