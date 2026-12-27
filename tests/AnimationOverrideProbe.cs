using System;
using HarmonyLib;
using System.Collections;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEditor.Animations;

namespace DreadScripts.ControllerEditor
{
    public static class AnimationOverrideProbe
    {
        static AnimationWindow window;
        static AnimatorController controller;
        static GameObject root, target;
        static AnimationClip clip, alternate;
        static double next, drawDeadline;
        static int step;
        static string folder;

        private static Action<int> complete;
        public static void Run() => Start(EditorApplication.Exit);
        public static void Start(Action<int> onComplete)
        {
            complete = onComplete;
            step = 0;
            folder = AssetDatabase.GUIDToAssetPath(AssetDatabase.CreateFolder("Assets", "Override_" + Guid.NewGuid().ToString("N")));
            controller = AnimatorController.CreateAnimatorControllerAtPath(folder + "/Source.controller");
            clip = new AnimationClip();
            AssetDatabase.CreateAsset(clip, folder + "/Override.anim");
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("Target", typeof(GameObject), "m_IsActive"),
                AnimationCurve.Constant(0, 1, 1));
            controller.layers[0].stateMachine.AddState("Override").motion = clip;
            alternate = new AnimationClip();
            AssetDatabase.CreateAsset(alternate, folder + "/Second.anim");
            controller.layers[0].stateMachine.AddState("Second").motion = alternate;
            root = new GameObject("Separate Root");
            target = new GameObject("Target");
            target.transform.parent = root.transform;
            Selection.activeGameObject = root;
            window = EditorWindow.GetWindow<AnimationWindow>();
            window.position = new Rect(100, 100, 1050, 620);
            window.Focus();
            next = EditorApplication.timeSinceStartup + 3;
            EditorApplication.update += Tick;
        }

        private static void Debugger(string method, params object[] args)
        {
            typeof(EditorWindow).Assembly.GetType("UnityEditor.GUIViewDebuggerHelper")
                .GetMethod(method, BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, args);
        }

        private static Rect Find(string label, bool waitForLayout = false)
        {
            var type = typeof(EditorWindow).Assembly.GetType("UnityEditor.IMGUIDrawInstruction");
            var rows = (IList)Activator.CreateInstance(typeof(System.Collections.Generic.List<>).MakeGenericType(type));
            Debugger("GetDrawInstructions", rows);
            var row = rows.Cast<object>().FirstOrDefault(r => (type.GetField("usedGUIContent").GetValue(r) as GUIContent)?.text == label);
            if (waitForLayout && row == null && EditorApplication.timeSinceStartup < drawDeadline) return default;
            if (row == null)
            {
                var labels = rows.Cast<object>().Select(r => (type.GetField("usedGUIContent").GetValue(r) as GUIContent)?.text)
                    .Where(t => !string.IsNullOrEmpty(t)).Distinct().Take(12);
                throw new Exception($"Missing inspector control {label} at step {step}, drew {rows.Count} instructions: {string.Join(", ", labels)}");
            }
            return (Rect)type.GetField("rect").GetValue(row);
        }

        static void Drop(Rect field, UnityEngine.Object value)
        {
            Debug.Log($"Dropping {value} at {field} in {window.position}");
            DragAndDrop.PrepareStartDrag();
            DragAndDrop.objectReferences = new[] { value };
            foreach (var kind in new[] { EventType.DragUpdated, EventType.DragPerform })
                window.SendEvent(new Event { type = kind, mousePosition = field.center });
        }

        static void VerifyController()
        {
            Debug.Log($"Controller active={ControllerEditor.HasAnimationControllerOverride} clip={window.animationClip} preview={window.canPreview} record={window.canRecord}");
            if (!ControllerEditor.HasAnimationControllerOverride || window.animationClip != clip ||
                window.canPreview || window.canRecord || root.GetComponent<Animator>())
                throw new Exception($"Controller selection or playback failed at step {step}: {window.animationClip}");
        }

        static void CheckAutoSwitch(string mode)
        {
            var focus = AccessTools.Method(typeof(HarmonyPatchManager), "FocusClip");
            if (window.animationClip != clip) throw new Exception("Missing initial clip for " + mode);
            focus.Invoke(null, new object[] { alternate });
            if (window.animationClip != alternate) throw new Exception("Auto-switch skipped " + mode);
            focus.Invoke(null, new object[] { clip });
            if (window.animationClip != clip) throw new Exception("Could not switch back in " + mode);
            Debug.Log("Auto-switch changed both clips under " + mode);
        }

        static void CheckMerge()
        {
            var a = EditorCurveBinding.FloatCurve("Target", typeof(GameObject), "m_IsActive");
            var b = a;
            b.path = "Other";
            AnimationUtility.SetEditorCurve(clip, b, AnimationCurve.Constant(0, 2, 0));
            var source = EditorCurveBinding.PPtrCurve("Target", typeof(MeshRenderer), "m_Materials.Array.data[0]");
            var dest = source;
            dest.path = "Other";
            var material = new Material(Shader.Find("Standard"));
            AssetDatabase.CreateAsset(material, folder + "/Target.mat");
            AnimationUtility.SetObjectReferenceCurve(clip, source, new[] { new ObjectReferenceKeyframe { value = material } });
            AnimationUtility.SetObjectReferenceCurve(clip, dest, new[] { new ObjectReferenceKeyframe(),
                new ObjectReferenceKeyframe { time = 2, value = material } });
            if (!ClipBindingEditor.MoveSelection(clip, new[] { a, source }, new[] { b, dest }))
                throw new Exception("Compatible selection could not merge");
            void Verify()
            {
                var curve = AnimationUtility.GetEditorCurve(clip, b);
                var references = AnimationUtility.GetObjectReferenceCurve(clip, dest);
                if (curve.length != 3 || curve[0].value != 1 || curve[2].value != 0 ||
                    references.Length != 2 || references[0].value != material || references[1].time != 2 ||
                    AnimationUtility.GetEditorCurve(clip, a) != null || AnimationUtility.GetObjectReferenceCurve(clip, source) != null)
                    throw new Exception("Source priority or destination-only keys lost");
            }
            Verify();
            Undo.PerformUndo();
            if (AnimationUtility.GetEditorCurve(clip, a)?.length != 2 ||
                AnimationUtility.GetObjectReferenceCurve(clip, dest)[0].value != null ||
                AnimationUtility.GetObjectReferenceCurve(clip, source)[0].value != material)
                throw new Exception("Merge Undo failed");
            Undo.PerformRedo();
            Verify();
            Debug.Log("Float and object curve merge, source priority and grouped Undo/Redo passed");
        }

        static void Tick()
        {
            if (EditorApplication.timeSinceStartup < next) return;
            next = EditorApplication.timeSinceStartup + .75;
            try
            {
                switch (step++)
                {
                    case 0:
                        Debugger("DebugWindow", AccessTools.Field(typeof(EditorWindow), "m_Parent").GetValue(window));
                        drawDeadline = EditorApplication.timeSinceStartup + 6;
                        window.Repaint();
                        return;
                    case 1:
                        // The first repaint after attaching the debugger can precede toolbar layout.
                        if (Find("[Override Root]", waitForLayout: true) == default)
                        {
                            step--;
                            window.Repaint();
                            return;
                        }
                        Drop(Find("[Override Controller]"), controller);
                        return;
                    case 2:
                        VerifyController();
                        if (ControllerEditor.AnimationBindingRoot(root)) throw new Exception("Leaked controller-only root");
                        Drop(Find("[Override Root]"), root);
                        return;
                    case 3:
                        VerifyController();
                        if (ControllerEditor.AnimationBindingRoot(null) != root) throw new Exception("Root drop failed");
                        Selection.activeGameObject = target;
                        return;
                    case 4:
                        VerifyController();
                        CheckAutoSwitch("controller and root overrides");
                        VerifyController();
                        Debugger("StopDebugging");
                        ControllerEditor.ClearAnimationOverrides();
                        return;
                    case 5:
                        if (ControllerEditor.HasAnimationControllerOverride || ControllerEditor.AnimationBindingRoot(target) != target)
                            throw new Exception("Clear failed");
                        ControllerEditor.SetAnimationController(controller);
                        return;
                    case 6:
                        VerifyController();
                        var proxyField = AccessTools.Field(typeof(ControllerEditor), "previewAnimator");
                        var proxy = (Animator)proxyField.GetValue(null);
                        var second = AnimatorController.CreateAnimatorControllerAtPath(folder + "/Second.controller");
                        second.layers[0].stateMachine.AddState("Alternate").motion = alternate;
                        ControllerEditor.SetAnimationController(second);
                        if (!proxy || proxy != (Animator)proxyField.GetValue(null) || proxy.runtimeAnimatorController != second)
                            throw new Exception("Controller switch replaced or failed to update the preview Animator");
                        ControllerEditor.SetAnimationController(controller);
                        VerifyController();
                        window.Close();
                        return;
                    case 7:
                        if (ControllerEditor.HasAnimationControllerOverride ||
                            Resources.FindObjectsOfTypeAll<Animator>().Any(a => a && a.name == "OverrideGameObject"))
                            throw new Exception("Proxy survived closing Animation");
                        window = EditorWindow.GetWindow<AnimationWindow>();
                        target.AddComponent<Animator>().runtimeAnimatorController = controller;
                        Selection.activeGameObject = target;
                        AccessTools.Method(typeof(AnimationWindow), "EditGameObjectInternal")
                            .Invoke(window, new object[] { target, null });
                        ControllerEditor.SetAnimationRoot(root);
                        return;
                    case 8:
                        if (ControllerEditor.AnimationBindingRoot(target) != root) throw new Exception("Root only failed");
                        CheckAutoSwitch("root only");
                        window.time = .5f;
                        window.recording = true;
                        return;
                    case 9:
                        if (!window.recording) throw new Exception("Root-only recording did not start");
                        Undo.RecordObject(target.transform, "Record test position");
                        target.transform.localPosition = new Vector3(3, 0, 0);
                        Undo.FlushUndoRecordObjects();
                        return;
                    case 10:
                        window.recording = false;
                        var position = AnimationUtility.GetCurveBindings(clip)
                            .Single(binding => binding.propertyName == "m_LocalPosition.x");
                        var curve = AnimationUtility.GetEditorCurve(clip, position);
                        if (position.path != "" || !curve.keys.Any(key =>
                            Mathf.Approximately(key.time, .5f) && Mathf.Approximately(key.value, 3)))
                            throw new Exception($"Unexpected recording path '{position.path}' or position key");
                        Debug.Log("Root-only recording wrote position at 0.5s relative to the Animator");
                        window.Close();
                        return;
                    default:
                        if (ControllerEditor.AnimationBindingRoot(target) != target)
                            throw new Exception("Root survived closing Animation");
                        EditorApplication.update -= Tick;
                        CheckMerge();
                        UnityEngine.Object.DestroyImmediate(root);
                        AssetDatabase.DeleteAsset(folder);
                        Debug.Log("Animation controller and root drop, selection lock, playback guard and cleanup passed");
                        complete(0);
                        break;
                }
            }
            catch (Exception error)
            {
                EditorApplication.update -= Tick;
                Debugger("StopDebugging");
                ControllerEditor.ClearAnimationOverrides();
                if (window) window.Close();
                if (root) UnityEngine.Object.DestroyImmediate(root);
                if (AssetDatabase.IsValidFolder(folder)) AssetDatabase.DeleteAsset(folder);
                Debug.LogException(error);
                complete(1);
            }
        }
    }
}
