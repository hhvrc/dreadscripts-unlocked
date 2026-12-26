// Copy unchanged to Assets/Editor in the original and restored disposable projects.
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;
using VRC.SDK3.Dynamics.PhysBone.Components;

public static class SimulationTraceProbe
{
    public static void Run()
    {
        if (!Application.isBatchMode) throw new InvalidOperationException("Use Start in the live editor");
        Start(EditorApplication.Exit);
    }

    public static void Start(Action<int> done, bool idle = false, bool wake = false)
    {
        const string prefix = "DreadScripts.ADOverhaul.";
        Type Lookup(string name) => AppDomain.CurrentDomain.GetAssemblies()
            .Select(assembly => assembly.GetType(prefix + name)).FirstOrDefault(type => type != null);
        var original = Lookup("IdentifierSerializerConnector");
        var ado = original ?? Lookup("ADOverhaul");
        var toggle = ado.GetMethod(original != null ? "NewConfiguration" : "ToggleTestMode",
            BindingFlags.Static | BindingFlags.NonPublic);
        if (toggle == null || GameObject.Find("Physbone Tester"))
            throw new InvalidOperationException("Missing test mode or an existing tester is present");
        SceneView view = null;
        if (!idle && !Application.isBatchMode)
        {
            view = ScriptableObject.CreateInstance<SceneView>();
            view.ShowUtility();
            view.position = new Rect(150, 150, 700, 600);
            view.Focus();
        }
        var prior = Selection.objects;
        var root = new GameObject("Trace root");
        var angles = new StringBuilder();
        var joints = new Transform[2];
        for (int i = 0; i < joints.Length; i++)
        {
            var joint = joints[i] = new GameObject("Joint" + i).transform;
            joint.SetParent(root.transform, false);
            joint.localPosition = Vector3.forward * (.4f * i);
            var tip = new GameObject("Tip").transform;
            tip.SetParent(joint, false);
            tip.localPosition = Vector3.down * .3f;
            var bone = joint.gameObject.AddComponent<VRCPhysBone>();
            bone.pull = i == 0 ? .2f : .65f;
            bone.immobile = 0;
            bone.endpointPosition = Vector3.down * .15f;
        }
        var label = original != null ? "original" : "restored";
        var file = idle ? $"Library/{(wake ? "Wake" : "Idle")}-{label}.csv" : $"Library/Simulation-{label}.csv";
        Transform copy = null;
        double start = 0;
        int count = 0, second = -1, warmupFrames = 0;
        int previousFrame = -1;
        double nextMove = 0;
        var directions = new int[6];
        bool active = false;
        try
        {
            Selection.activeGameObject = joints[0].gameObject;
            toggle.Invoke(null, null);
            active = !root.activeSelf;
            if (!active || Selection.activeGameObject == joints[0].gameObject)
                throw new Exception("No isolated simulation");
            copy = Selection.activeGameObject.transform.parent;
            if (copy.childCount != 2) throw new Exception("Expected two chains");
            start = EditorApplication.timeSinceStartup;
            EditorApplication.update += Tick;
        }
        catch (Exception e) { End(e); }

        void Tick()
        {
            try
            {
                if (!idle && warmupFrames < 10)
                {
                    if (previousFrame != Time.frameCount) warmupFrames++;
                    previousFrame = Time.frameCount;
                    if (EditorApplication.timeSinceStartup - start > 8) throw new Exception("Player loop did not start");
                    EditorApplication.QueuePlayerLoopUpdate();
                    if (view) view.Repaint();
                    if (warmupFrames == 10) start = EditorApplication.timeSinceStartup;
                    return;
                }
                double t = EditorApplication.timeSinceStartup - start;
                if (root.activeSelf || joints[0].localRotation != Quaternion.identity ||
                    joints[1].localRotation != Quaternion.identity)
                    throw new Exception("Source moved during simulation");
                double x = t < 1 || t >= 9 ? 0 : .15 * Math.Sin(2 * Math.PI * (t - 1));
                float Read(int i) => Mathf.DeltaAngle(0, copy.GetChild(i).localEulerAngles.z);
                float a = Read(0), b = Read(1);
                if (double.IsNaN(a) || double.IsNaN(b)) throw new Exception("Invalid joint angle");
                if (idle)
                {
                    // Keep the original 1 Hz drive. Change only whether a player loop is requested.
                    bool request = (t >= 4 && t < 9) || t >= 12;
                    int focused = UnityEditorInternal.InternalEditorUtility.isApplicationActive ? 1 : 0;
                    angles.AppendLine(FormattableString.Invariant(
                        $"{t:F7},{x:F7},{a:F6},{b:F6},{Time.frameCount},{focused},{(request ? 1 : 0)}"));
                    count++;
                    copy.position = Vector3.right * (float)x;
                    if (t >= 15) End(null);
                    else if (request)
                    {
                        EditorApplication.QueuePlayerLoopUpdate();
                        if (wake && SceneView.lastActiveSceneView && t >= nextMove)
                        {
                            nextMove = t + .05;
                            SceneView.lastActiveSceneView.Repaint();
                            SceneView.lastActiveSceneView.SendEvent(new Event { type = EventType.MouseMove,
                                mousePosition = new Vector2(50 + (float)x * 100, 50) });
                        }
                    }
                    return;
                }
                if (t >= 3 && t < 9)
                    directions[(int)t - 3] |= (a > .1f ? 1 : 0) | (a < -.1f ? 2 : 0) |
                                               (b > .1f ? 4 : 0) | (b < -.1f ? 8 : 0);
                angles.AppendLine(FormattableString.Invariant($"{t:F7},{x:F7},{a:F6},{b:F6}"));
                count++;
                if ((int)t > second)
                {
                    second = (int)t;
                    Debug.Log($"Trace state {second} delta={Time.deltaTime:F6} frame={Time.frameCount} focused={Application.isFocused} copy={copy.position.x:F3} a={a:F3} b={b:F3} enabled={copy.gameObject.activeInHierarchy}");
                }
                copy.position = Vector3.right * (float)x;
                if (t >= 11)
                {
                    if (directions.Any(mask => mask != 15) || Mathf.Abs(a) > .1f || Mathf.Abs(b) > .1f)
                        throw new Exception($"Incomplete oscillation or frozen pose: {string.Join(",", directions)}, {a}, {b}");
                    End(null);
                }
                else
                {
                    EditorApplication.QueuePlayerLoopUpdate();
                    if (Application.isBatchMode) return;
                    SceneView.RepaintAll();
                    if (t >= nextMove && SceneView.lastActiveSceneView)
                    {
                        nextMove = t + .05;
                        SceneView.lastActiveSceneView.SendEvent(new Event { type = EventType.MouseMove,
                            mousePosition = new Vector2(50 + (float)x * 100, 50) });
                    }
                }
            }
            catch (Exception e) { End(e); }
        }

        void End(Exception error)
        {
            EditorApplication.update -= Tick;
            try
            {
                if (active) toggle.Invoke(null, null);
                if (copy || !root.activeSelf) throw new Exception("Preview did not stop");
                if (error == null)
                {
                    File.WriteAllText(file, angles.ToString());
                    Debug.Log($"{(wake ? "Wake" : idle ? "Idle" : "Simulation")} trace {label} {count} samples, source isolated and restored");
                }
            }
            catch (Exception e) { error = e; }
            UnityEngine.Object.DestroyImmediate(root);
            if (view) view.Close();
            Selection.objects = prior;
            if (error != null) Debug.LogException(error);
            done(error == null ? 0 : 1);
        }
    }
}
