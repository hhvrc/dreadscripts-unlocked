// Stage unchanged in Assets/Editor on original and restored test projects.
using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using VRC.SDK3.Dynamics.PhysBone.Components;
using VRC.SDK3.Dynamics.Contact.Components;

public static class CollisionProbe
{
    public static void Run()
    {
        if (!Application.isBatchMode) throw new InvalidOperationException("Use Start in the interactive editor");
        Start(EditorApplication.Exit);
    }

    public static void RunCapsule()
    {
        if (!Application.isBatchMode) throw new InvalidOperationException("Use Start in the interactive editor");
        Start(EditorApplication.Exit, true);
    }

    public static void RepeatCapsule()
    {
        if (!Application.isBatchMode) throw new InvalidOperationException("Batch only");
        int count = 0;
        void Next() => Start(code =>
        {
            if (code != 0 || ++count == 5) EditorApplication.Exit(code);
            else EditorApplication.delayCall += Next;
        }, true);
        Next();
    }

    public static void Start(Action<int> done, bool capsule = false)
    {
        Type Lookup(string name) => AppDomain.CurrentDomain.GetAssemblies()
            .Select(a => a.GetType("DreadScripts.ADOverhaul." + name)).FirstOrDefault(t => t != null);
        var original = Lookup("IdentifierSerializerConnector");
        var toggle = (original ?? Lookup("ADOverhaul")).GetMethod(original != null ? "NewConfiguration" : "ToggleTestMode",
            BindingFlags.Static | BindingFlags.NonPublic);
        if (toggle == null || GameObject.Find("Physbone Tester")) throw new Exception("Cannot start collision fixture");
        var prior = Selection.objects;
        var root = new GameObject("Collision probe");
        var ball = new GameObject(capsule ? "Capsule" : "Sphere").AddComponent<VRCPhysBoneCollider>();
        ball.transform.SetParent(root.transform, false);
        // Approach from below. Teleporting from +X to -X sweeps through the chain
        // and can trap the tip on the other side of the collider at low frame rates.
        var clear = Vector3.down;
        ball.transform.localPosition = clear;
        ball.radius = .14f;
        if (capsule)
        {
            ball.shapeType = VRCPhysBoneCollider.ShapeType.Capsule;
            ball.height = .8f;
            ball.rotation = Quaternion.Euler(90, 0, 0);
            // Offset beyond the sphere radius so a sphere fallback would miss the tip.
            ball.position = Vector3.forward * .2f;
        }
        Debug.Log("Fixture shape=" + ball.shapeType);
        var joint = new GameObject("Joint").transform;
        joint.SetParent(root.transform, false);
        var tip = new GameObject("Tip").transform;
        tip.SetParent(joint, false);
        tip.localPosition = Vector3.down * .3f;
        var source = joint.gameObject.AddComponent<VRCPhysBone>();
        source.pull = .4f;
        source.radius = .02f;
        source.colliders.Add(ball);
        // At rest the sender misses the receiver. Only the collider on the right
        // deflects the tip into it. Sample geometry and actual SDK state separately.
        var sender = tip.gameObject.AddComponent<VRCContactSender>();
        var receiver = new GameObject("Receiver").AddComponent<VRCContactReceiver>();
        receiver.transform.SetParent(root.transform, false);
        receiver.transform.localPosition = new Vector3(-.094f, -.285f, 0);
        sender.radius = receiver.radius = .02f;
        sender.collisionTags = new System.Collections.Generic.List<string> { "Fixture" };
        receiver.collisionTags = new System.Collections.Generic.List<string> { "Fixture" };
        receiver.parameter = "CollisionProbe";
        VRCContactSender previewSender = null;
        VRCContactReceiver previewReceiver = null;
        VRCPhysBone copy = null;
        Transform obstacle = null;
        int phase = 0, frames = 0, last = -1, samples = 0;
        double start = EditorApplication.timeSinceStartup;
        float sum = 0;
        var trace = new float[75];
        int overlaps = 0, events = 0;
        try
        {
            Selection.activeGameObject = joint.gameObject;
            toggle.Invoke(null, null);
            copy = Selection.activeGameObject.GetComponent<VRCPhysBone>();
            if (!copy || copy == source || root.activeSelf || copy.colliders.Count != 1 || copy.colliders[0] == ball)
                throw new Exception("Collider reference was not isolated");
            obstacle = copy.colliders[0].transform;
            previewSender = copy.GetComponentInChildren<VRCContactSender>();
            previewReceiver = copy.transform.parent.GetComponentInChildren<VRCContactReceiver>();
            if (!previewSender || !previewReceiver || previewSender == sender || previewReceiver == receiver ||
                !previewSender.collisionTags.SequenceEqual(new[] { "Fixture" }) ||
                !previewReceiver.collisionTags.SequenceEqual(previewSender.collisionTags) || previewReceiver.parameter != "CollisionProbe")
                throw new Exception("Preview contact setup changed");
            EditorApplication.update += Tick;
        }
        catch (Exception error) { End(error); }

        void Tick()
        {
            try
            {
                if (EditorApplication.timeSinceStartup - start > 120) throw new Exception("Timed out waiting for player frames");
                EditorApplication.QueuePlayerLoopUpdate();
                if (last == Time.frameCount) return;
                last = Time.frameCount;
                if (root.activeSelf || joint.localRotation != Quaternion.identity || ball.transform.localPosition != clear)
                    throw new Exception("Original hierarchy changed");
                var angle = Mathf.DeltaAngle(0, copy.transform.localEulerAngles.z);
                if (float.IsNaN(angle)) throw new Exception("Invalid collision angle");
                trace[frames] = angle;
                if (previewReceiver.IsColliding()) events++;
                if (++frames > 45)
                {
                    samples++;
                    sum += angle;
                    if (Vector3.Distance(previewSender.transform.position, previewReceiver.transform.position) <
                        previewSender.radius + previewReceiver.radius) overlaps++;
                }
                if (frames < 75) return;
                var mean = sum / samples;
                Debug.Log(FormattableString.Invariant($"Collision phase={phase} frames={samples} mean={mean:F4}"));
                int settled = Array.FindLastIndex(trace, value => Mathf.Abs(value - mean) > .5f) + 1;
                Debug.Log(FormattableString.Invariant($"Response phase={phase} min={trace.Min():F4} max={trace.Max():F4} settled={settled} overlaps={overlaps} colliding={events}"));
                float expected = phase == 1 ? -18.2485f : phase == 3 ? 18.2485f : 0;
                if (Mathf.Abs(mean - expected) > .5f || settled > 45)
                    throw new Exception("Unexpected settled angle or recovery time");
                if (overlaps != (phase == 1 ? 30 : 0)) throw new Exception("Unexpected contact geometry");
                overlaps = events = 0;
                if (phase == 4) { End(null); return; }
                phase++;
                frames = samples = 0;
                sum = 0;
                obstacle.localPosition = phase == 1 ? new Vector3(.07f, -.28f, 0) :
                    phase == 3 ? new Vector3(-.07f, -.28f, 0) : clear;
            }
            catch (Exception error) { End(error); }
        }

        void End(Exception error)
        {
            EditorApplication.update -= Tick;
            if (!root.activeSelf) toggle.Invoke(null, null);
            if (copy || !root.activeSelf) error = new Exception("Stop left a preview behind");
            Selection.objects = prior;
            UnityEngine.Object.DestroyImmediate(root);
            if (error != null) Debug.LogException(error);
            else Debug.Log("Collision trace passed " + (original != null ? "original" : "restored"));
            done(error == null ? 0 : 1);
        }
    }
}
