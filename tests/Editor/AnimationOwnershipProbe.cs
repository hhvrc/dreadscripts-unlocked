using System;
using System.Linq;
using HarmonyLib;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.Timeline;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;
using Object = UnityEngine.Object;

// Run in Assets/Editor with Timeline installed, in a disposable graphics project.
public static class AnimationOwnershipProbe
{
    static AnimationWindow owner, peer;
    static TimelineEditorWindow timeline;
    static GameObject actor, alternate;
    static AnimatorController source;
    static AnimationClip clip, ordinary, sequence;
    static TimelineClip segment;
    static ScriptableObject timeControl;
    static Action<int> done;
    static int step;
    static double next;
    static string folder;
    static bool preview, record, openedTimeline;
    static readonly Type EditorType = AccessTools.TypeByName("DreadScripts.ControllerEditor.ControllerEditor");
    static object State(AnimationWindow w) => AccessTools.Property(typeof(AnimationWindow), "state").GetValue(w);
    static bool Linked(AnimationWindow w) => (bool)AccessTools.Field(State(w).GetType(), "linkedWithSequencer").GetValue(State(w));
    static void Call(string method, params object[] args) => AccessTools.Method(EditorType, method).Invoke(null, args);

    static AnimationClip MakeClip(string name)
    {
        var asset = new AnimationClip();
        AssetDatabase.CreateAsset(asset, folder + "/" + name + ".anim");
        AnimationUtility.SetEditorCurve(asset, EditorCurveBinding.FloatCurve("", typeof(Transform), "m_LocalPosition.x"),
            AnimationCurve.Linear(0, 0, 1, 1));
        return asset;
    }

    static AnimationWindow Open(int x)
    {
        var view = ScriptableObject.CreateInstance<AnimationWindow>();
        view.Show();
        view.position = new Rect(x, 120, 720, 480);
        return view;
    }

    public static void Start(Action<int> finish)
    {
        step = 0;
        done = finish;
        openedTimeline = false;
        folder = AssetDatabase.GUIDToAssetPath(AssetDatabase.CreateFolder("Assets", "Ownership_" + Guid.NewGuid().ToString("N")));
        source = AnimatorController.CreateAnimatorControllerAtPath(folder + "/Source.controller");
        clip = MakeClip("Overridden");
        ordinary = MakeClip("Ordinary");
        sequence = MakeClip("Sequence");
        source.layers[0].stateMachine.AddState("Overridden").motion = clip;
        var original = AnimatorController.CreateAnimatorControllerAtPath(folder + "/Ordinary.controller");
        original.layers[0].stateMachine.AddState("Ordinary").motion = ordinary;
        actor = new GameObject("Actor", typeof(Animator));
        actor.GetComponent<Animator>().runtimeAnimatorController = original;
        alternate = new GameObject("Separate root");
        var lamp = new GameObject("Only on alternate", typeof(Light));
        lamp.transform.SetParent(alternate.transform);
        Selection.activeGameObject = actor;
        peer = Open(800);
        owner = Open(70);
        owner.Focus();
        next = EditorApplication.timeSinceStartup + 2;
        EditorApplication.update += Tick;
    }

    static void Tick()
    {
        if (EditorApplication.timeSinceStartup < next) return;
        next = EditorApplication.timeSinceStartup + .7;
        try
        {
            switch (step++)
            {
                case 0:
                    preview = peer.canPreview;
                    record = peer.canRecord;
                    Debug.Log($"Animation baseline {peer.animationClip} preview={preview} record={record}");
                    if (peer.animationClip != ordinary || !preview || !record) throw new Exception("Missing ordinary clip baseline");
                    owner.Focus();
                    Call("SetAnimationController", source);
                    Call("SetAnimationRoot", alternate);
                    return;
                case 1:
                    Debug.Log($"Animation peer {peer.animationClip} preview={peer.canPreview} record={peer.canRecord}");
                    if (owner.animationClip != clip || owner.canPreview || owner.canRecord) throw new Exception("Owner lost override");
                    if (peer.animationClip != ordinary || peer.canPreview != preview || peer.canRecord != record)
                        throw new Exception("Override changed peer playback");
                    GameObject BindingRoot(AnimationWindow w)
                    {
                        var current = State(w);
                        var selection = AccessTools.Property(current.GetType(), "selection").GetValue(current);
                        return (GameObject)AccessTools.Method(EditorType, "AnimationBindingRoot").Invoke(null, new[] { actor, selection });
                    }
                    if (BindingRoot(peer) != actor || BindingRoot(owner) != alternate)
                        throw new Exception("Override redirected another window's binding hierarchy");
                    var binding = EditorCurveBinding.FloatCurve("Only on alternate", typeof(Light), "m_Intensity");
                    Type Lookup(AnimationWindow w)
                    {
                        var current = State(w);
                        var selection = AccessTools.Property(current.GetType(), "selection").GetValue(current);
                        return (Type)AccessTools.Method(selection.GetType(), "GetEditorCurveValueType")
                            .Invoke(selection, new object[] { binding });
                    }
                    if (Lookup(owner) != typeof(float) || Lookup(peer) != null ||
                        !ReferenceEquals(AccessTools.Property(State(peer).GetType(), "activeRootGameObject").GetValue(State(peer)), actor))
                        throw new Exception("Property lookup leaked across Animation windows");
                    Debug.Log("Owner and peer use independent animation roots and property lookup");
                    var asset = ScriptableObject.CreateInstance<TimelineAsset>();
                    AssetDatabase.CreateAsset(asset, folder + "/Test.playable");
                    var track = asset.CreateTrack<AnimationTrack>(null, "Test");
                    segment = track.CreateClip(sequence);
                    var director = actor.AddComponent<PlayableDirector>();
                    director.playableAsset = asset;
                    director.SetGenericBinding(track, actor.GetComponent<Animator>());
                    openedTimeline = !TimelineEditor.GetWindow();
                    timeline = TimelineEditor.GetOrCreateWindow();
                    timeline.SetTimeline(director);
                    return;
                case 2:
                    var type = AccessTools.TypeByName("UnityEditor.Timeline.TimelineWindowTimeControl");
                    timeControl = ScriptableObject.CreateInstance(type);
                    var state = State(owner);
                    AccessTools.Method(type, "Init", new[] { state.GetType(), typeof(TimelineClip) })
                        .Invoke(timeControl, new object[] { state, segment });
                    AccessTools.Method(typeof(AnimationWindow), "EditSequencerClip")
                        .Invoke(owner, new object[] { sequence, actor, timeControl });
                    return;
                case 3:
                    Debug.Log($"Timeline owner {owner.animationClip} linked={Linked(owner)}");
                    if (!Linked(owner) || owner.animationClip != sequence || Resources.FindObjectsOfTypeAll<Animator>()
                        .Any(a => a && a.name == "OverrideGameObject")) throw new Exception("Timeline did not take ownership");
                    AccessTools.Method(typeof(AnimationWindow), "UnlinkSequencer").Invoke(owner, null);
                    Selection.activeGameObject = actor;
                    return;
                case 4:
                    if (Linked(owner) || owner.animationClip != ordinary ||
                        owner.canPreview != peer.canPreview || owner.canRecord != peer.canRecord)
                        throw new Exception("Unlinked owner diverged from ordinary window");
                    timeline.ClearTimeline();
                    return;
                default:
                    Debug.Log($"After unlink owner {owner.animationClip} linked={Linked(owner)} preview={owner.canPreview} record={owner.canRecord} selected={Selection.activeObject} peer={peer.animationClip}");
                    if (Linked(owner) || owner.animationClip != ordinary || owner.canPreview != preview ||
                        owner.canRecord != record) throw new Exception("Normal selection did not resume");
                    Debug.Log("Animation peer playback, Timeline takeover, unlink and proxy cleanup passed");
                    Stop(0);
                    break;
            }
        }
        catch (Exception ex) { Debug.LogException(ex); Stop(1); }
    }

    static void Stop(int code)
    {
        EditorApplication.update -= Tick;
        try
        {
            Call("ClearAnimationOverrides");
            if (owner) owner.Close();
            if (peer) peer.Close();
            if (openedTimeline && timeline) timeline.Close();
            if (timeControl) Object.DestroyImmediate(timeControl);
            Object.DestroyImmediate(actor);
            Object.DestroyImmediate(alternate);
            AssetDatabase.DeleteAsset(folder);
        }
        finally { done(code); }
    }
}
