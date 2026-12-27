// Stage only in Assets/Editor in the disposable graphics test project.
using System;
using System.IO;
using DreadScripts.ADOverhaul;
using DreadScripts.ControllerEditor;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class LiveParityRunner
{
    private const string Request = "Library/DreadLive.txt";
    private static double next;
    private static bool busy;

    static LiveParityRunner()
    {
        EditorApplication.update += Poll;
        Debug.Log("Parity session ready");
    }

    private static void Poll()
    {
        if (busy || EditorApplication.timeSinceStartup < next || EditorApplication.isCompiling ||
            EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
        next = EditorApplication.timeSinceStartup + .25;
        if (!File.Exists(Request)) return;
        string command;
        try
        {
            command = File.ReadAllText(Request).Trim();
            if (command.Length == 0) return;
            File.Delete(Request);
        }
        catch (IOException) { return; }

        Debug.Log("Parity session running " + command);
        busy = true;
        try
        {
            switch (command)
            {
                case "refresh":
                    busy = false;
                    AssetDatabase.Refresh();
                    return;
                case "compact": SceneOverlayProbe.Start(false, Finish, true); break;
                case "overlay":
                case "dock": SceneOverlayProbe.Start(command == "dock", Finish); break;
                case "handle": HandleGestureProbe.Start(Finish); break;
                case "idleapply": PhysBoneMotionProbe.Start(Finish, true); break;
                case "motion": PhysBoneMotionProbe.Start(Finish); break;
                case "wake": SimulationTraceProbe.Start(Finish, true, true); break;
                case "idle": SimulationTraceProbe.Start(Finish, true); break;
                case "trace": SimulationTraceProbe.Start(Finish); break;
                case "capsule":
                case "collision":
                    // A background editor can stop advancing player frames after closing Prefab Mode.
                    var collisionView = ScriptableObject.CreateInstance<SceneView>();
                    collisionView.ShowUtility();
                    collisionView.position = new Rect(150, 150, 700, 600);
                    collisionView.Focus();
                    try
                    {
                        CollisionProbe.Start(code =>
                        {
                            if (collisionView) collisionView.Close();
                            Finish(code);
                        }, command == "capsule");
                    }
                    catch
                    {
                        if (collisionView) collisionView.Close();
                        throw;
                    }
                    break;
                case "drivers": DriverInspectorProbe.Start(Finish); break;
                case "drivercopy": DriverCopyProbe.Start(Finish); break;
                case "conversion":
                    ControllerDefaultsSmoke.CheckLayerAndParameterMenus();
                    Finish(0);
                    break;
                case "previewstorage":
                    ControllerDefaultsSmoke.CheckPreviewStorage();
                    Finish(0);
                    break;
                case "autosave": PrefabPreviewProbe.Start(Finish, true); break;
                case "prefab": PrefabPreviewProbe.Start(Finish); break;
                case "opacity": MixedOpacityProbe.Start(Finish); break;
                case "apply": PreviewButtonProbe.Start(Finish); break;
#if UNITY_EDITOR_WIN
                case "twoanimatorsnative": AnimatorOwnershipProbe.Start(Finish, true, true); break;
                case "twoanimatorsprimary": AnimatorOwnershipProbe.Start(Finish, true); break;
                case "nativeleft": AnimationRowProbe.Start(false, Finish, true, true); break;
                case "nativeprimary": AnimationRowProbe.Start(false, Finish, false, true); break;
                case "nativedock": AnimationRowProbe.Start(true, Finish, false, true); break;
                case "display": DisplayFitProbe.Start(Finish); break;
                case "quick": QuickTogglePlacementProbe.Start(Finish); break;
#endif
                case "twoanimatorsfields": AnimatorOwnershipProbe.Start(Finish, checkFields: true); break;
                case "twoanimators": AnimatorOwnershipProbe.Start(Finish); break;
                case "sync": SyncedLayerProbe.Start(Finish); break;
                case "conditions": ConditionRemovalProbe.Start(Finish); break;
                case "template": TemplateImportProbe.Start(Finish); break;
                case "dragadd": HierarchyDropProbe.Start(true, Finish); break;
                case "dragrow": HierarchyDropProbe.Start(false, Finish); break;
                case "dragaddprimary": HierarchyDropProbe.Start(true, Finish, HierarchyDropProbe.Layout.Primary); break;
                case "dragrowprimary": HierarchyDropProbe.Start(false, Finish, HierarchyDropProbe.Layout.Primary); break;
                case "dragadddock": HierarchyDropProbe.Start(true, Finish, HierarchyDropProbe.Layout.Docked); break;
                case "dragrowdock": HierarchyDropProbe.Start(false, Finish, HierarchyDropProbe.Layout.Docked); break;
                case "rows":
                case "leftrows": AnimationRowProbe.Start(false, Finish, true); break;
                case "drows": AnimationRowProbe.Start(command == "drows", Finish); break;
                case "special": SpecialNodeProbe.Start(Finish); break;
                case "gestures": AnimatorGestureProbe.Start(Finish); break;
                case "switchclips": AnimatorGestureProbe.Start(Finish, true); break;
                case "styles": NodeStyleProbe.Start(Finish); break;
                case "folder": ClipFolderProbe.Start(Finish); break;
                case "ownership": AnimationOwnershipProbe.Start(Finish); break;
                case "over": AnimationOverrideProbe.Start(Finish); break;
                case "gui": ControllerDefaultsSmoke.Start(Finish); break;
                default: throw new ArgumentException("Unknown live test " + command);
            }
        }
        catch (Exception error)
        {
            Debug.LogException(error);
            Finish(1);
        }
    }

    private static void Finish(int code)
    {
        busy = false;
        Debug.Log("Live probe finished " + code);
    }
}
