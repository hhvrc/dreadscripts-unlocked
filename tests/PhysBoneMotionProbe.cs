// Stage in the disposable project's ADOverhaul editor assembly only.
using System;
using UnityEditor;
using UnityEngine;
using VRC.SDK3.Dynamics.PhysBone.Components;

namespace DreadScripts.ADOverhaul
{
    public static class PhysBoneMotionProbe
    {
        public static void Start(Action<int> done, bool idle = false)
        {
            if (ADOverhaul.isTesting) throw new InvalidOperationException("Preview already active");
            var prior = Selection.objects;
            var root = new GameObject("Motion probe");
            var joint = new GameObject("Joint").transform;
            joint.SetParent(root.transform, false);
            var tip = new GameObject("Tip").transform;
            tip.SetParent(joint, false);
            tip.localPosition = Vector3.down * .3f;
            var source = joint.gameObject.AddComponent<VRCPhysBone>();
            source.pull = .2f;
            source.immobile = 0;
            source.endpointPosition = Vector3.down * .15f;
            var start = EditorApplication.timeSinceStartup;
            float peak = 0;
            int before = 0, after = 0;
            bool applied = false;
            int frame = Time.frameCount, lastFrame = -1, idleStep = 0;
            int[] signs = new int[4];
            VRCPhysBone clone = null;
            try
            {
                Selection.activeGameObject = joint.gameObject;
                ADOverhaul.ToggleTestMode();
                clone = Selection.activeGameObject?.GetComponent<VRCPhysBone>();
                if (!clone || clone == source || root.activeSelf) throw new Exception("No isolated clone");
                EditorApplication.update += Tick;
            }
            catch (Exception e) { End(e); }

            void Tick()
            {
                try
                {
                    float elapsed = (float)(EditorApplication.timeSinceStartup - start);
                    if (idle)
                    {
                        if (UnityEditorInternal.InternalEditorUtility.isApplicationActive || Time.frameCount != frame)
                            throw new Exception("Idle test requires an unfocused editor with no player frames");
                        if (elapsed < idleStep + .5f) return;
                        switch (idleStep++)
                        {
                            case 0:
                                PhysBoneEditor.ApplyScalar(new[] { clone }, clone, "pull", .65f, 0, 1, true, true);
                                return;
                            case 1:
                                if (source.pull != .2f || clone.pull != .65f) throw new Exception("Pending edit leaked or vanished");
                                ADOverhaul.ApplyPendingChanges(new UnityEngine.Object[] { clone });
                                return;
                            case 2:
                                if (source.pull != .65f) throw new Exception("Idle Apply failed");
                                ADOverhaul.RestartTestMode();
                                if (clone) throw new Exception("Idle restart kept the old clone");
                                clone = Selection.activeGameObject?.GetComponent<VRCPhysBone>();
                                if (!clone || clone == source || clone.pull != .65f || root.activeSelf)
                                    throw new Exception("Idle restart lost applied value");
                                return;
                            case 3:
                                PhysBoneEditor.ApplyScalar(new[] { clone }, clone, "pull", .35f, 0, 1, true, true);
                                return;
                            case 4:
                                if (source.pull != .65f || clone.pull != .35f) throw new Exception("Second edit leaked or vanished");
                                ADOverhaul.ApplyPendingChanges(null);
                                return;
                            case 5:
                                if (source.pull != .35f) throw new Exception("Idle Apply All failed");
                                ADOverhaul.ToggleTestMode();
                                return;
                            default:
                                if (clone || !root.activeSelf || source.pull != .35f || ADOverhaul.isTesting)
                                    throw new Exception("Idle Stop lost the applied value");
                                Debug.Log("Idle Apply, Restart, Apply All and Stop persisted without player frames");
                                End(null);
                                return;
                        }
                    }
                    EditorApplication.QueuePlayerLoopUpdate();
                    if (elapsed < .5f) return;
                    var pivot = clone.transform;
                    pivot.parent.position = Vector3.right * (.15f * Mathf.Sin((elapsed - .5f) * 7));
                    float angle = Quaternion.Angle(pivot.localRotation, Quaternion.identity);
                    if (float.IsNaN(angle) || joint.localRotation != Quaternion.identity || root.activeSelf)
                        throw new Exception("Invalid simulation or source moved");
                    peak = Mathf.Max(peak, angle);
                    if (lastFrame != Time.frameCount)
                    {
                        lastFrame = Time.frameCount;
                        float z = Mathf.DeltaAngle(0, pivot.localEulerAngles.z);
                        // Two complete one-second intervals on each side, excluding restart transients.
                        int index = (int)elapsed;
                        if (index == 1 || index == 2 || index == 4 || index == 5)
                            signs[index < 3 ? index - 1 : index - 2] |= z > .1f ? 1 : z < -.1f ? 2 : 0;
                    }
                    else angle = 0;
                    if (angle > .1f)
                    {
                        if (applied) after++;
                        else before++;
                    }
                    if (elapsed >= 3 && !applied)
                    {
                        PhysBoneEditor.ApplyScalar(new[] { clone }, clone, "pull", .65f, 0, 1, true, true);
                        ADOverhaul.ApplyPendingChanges(new UnityEngine.Object[] { clone });
                        if (source.pull != .65f) throw new Exception("Apply failed during motion");
                        ADOverhaul.RestartTestMode();
                        if (clone) throw new Exception("Restart retained the old joint");
                        clone = Selection.activeGameObject?.GetComponent<VRCPhysBone>();
                        if (!clone || clone == source || clone.pull != .65f)
                            throw new Exception("Restart lost applied value");
                        applied = true;
                    }
                    if (elapsed < 6) return;
                    ADOverhaul.ToggleTestMode();
                    if (clone || !root.activeSelf || source.pull != .65f || before < 5 || after < 5)
                        throw new Exception($"Motion or persistence failed: {peak} degrees, {before}/{after} samples, pull {source.pull}");
                    if (Array.Exists(signs, mask => mask != 3))
                        throw new Exception("Missing bidirectional motion: " + string.Join(",", signs));
                    Debug.Log("Both directions in four distinct one-second intervals across Restart");
                    Debug.Log(FormattableString.Invariant($"PhysBone motion passed: {peak:F2} degrees peak, {before}/{after} moving samples before/after restart, pull {source.pull}"));
                    End(null);
                }
                catch (Exception e) { End(e); }
            }

            void End(Exception error)
            {
                EditorApplication.update -= Tick;
                if (ADOverhaul.isTesting) ADOverhaul.ToggleTestMode();
                UnityEngine.Object.DestroyImmediate(root);
                Selection.objects = prior;
                if (error != null) Debug.LogException(error);
                done(error == null ? 0 : 1);
            }
        }
    }
}
