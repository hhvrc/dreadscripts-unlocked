using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using VRC.SDK3.Dynamics.PhysBone.Components;
using VRC.SDK3.Dynamics.Contact.Components;
using Object = UnityEngine.Object;

// Use in two disposable projects. This fixture has no dependency on either implementation.
public static class SideBySideProbe
{
    const BindingFlags All = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    static EditorWindow animator, current;
    static AnimatorController controller;
    static GameObject go;
    static bool failed;
    static int step, drawRetries;
    static double next;
    static void Log(string line)
    {
        if (line.Contains(" failed ") || line.StartsWith("Diagnostic ") || line.Contains("window=missing"))
            failed = true;
        File.AppendAllText("comparison.txt", line + "\n");
    }

    public static void Run()
    {
        File.WriteAllText("comparison.txt", Application.unityVersion + "\n");
        Application.logMessageReceived += (text, stack, type) =>
        {
            if (type == LogType.Exception || type == LogType.Error || type == LogType.Assert)
                Log("Diagnostic " + type + " " + text.Split('\n')[0].Split(':')[0]);
        };
        EditorApplication.update += Tick;
    }

    static void Open(string path, string type)
    {
        drawRetries = 0;
        bool result = EditorApplication.ExecuteMenuItem(path);
        current = Resources.FindObjectsOfTypeAll<EditorWindow>().FirstOrDefault(w => w.GetType().Name == type || (type == "ADOverhaulWindow" && w.titleContent.text == "Avatar Dynamics Overhaul"));
        Log(path + " command=" + result + " window=" + (current ? current.GetType().FullName : "missing"));
        if (!current) return;
        var position = new Rect(80,80,560,660);
#if UNITY_EDITOR_WIN
        if (Environment.GetEnvironmentVariable("DREAD_CAPTURE_UI") == "1")
        {
            if (!FindSideDisplay()) throw new InvalidOperationException("No secondary 1440p display");
            position.position = new Vector2(side.left + 120, side.top + 120);
        }
#endif
        current.position = position;
        current.Focus();
#if UNITY_EDITOR_WIN
        if (CaptureEnabled())
            SetForegroundWindow(GetActiveWindow());
#endif
        var view = typeof(EditorWindow).GetField("m_Parent",All).GetValue(current);
        Debugger("DebugWindow", view);
        current.Repaint();
    }

    static void Debugger(string method, params object[] args)
    {
        typeof(EditorWindow).Assembly.GetType("UnityEditor.GUIViewDebuggerHelper")
            .GetMethod(method,BindingFlags.Static | BindingFlags.NonPublic).Invoke(null,args);
    }

#if UNITY_EDITOR_WIN
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern IntPtr GetForegroundWindow();
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern IntPtr GetActiveWindow();
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern bool SetForegroundWindow(IntPtr window);
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern uint GetWindowThreadProcessId(IntPtr window, out uint pid);
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern bool GetWindowRect(IntPtr window, out BoundsRect bounds);
    struct BoundsRect { public int left, top, right, bottom; }

    static BoundsRect side;
    static string resized;
    delegate bool MonitorCallback(IntPtr monitor, IntPtr dc, ref BoundsRect bounds, IntPtr data);
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern bool EnumDisplayMonitors(IntPtr dc, IntPtr clip, MonitorCallback callback, IntPtr data);

    static bool FindSideDisplay()
    {
        side = default;
        bool Visit(IntPtr monitor, IntPtr dc, ref BoundsRect bounds, IntPtr data)
        {
            if (bounds.right - bounds.left != 2560 || bounds.bottom - bounds.top != 1440 ||
                (bounds.left == 0 && bounds.top == 0)) return true;
            side = bounds;
            return false;
        }
        EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, Visit, IntPtr.Zero);
        return side.right > side.left;
    }

    static bool CaptureEnabled() =>
        Environment.GetEnvironmentVariable("DREAD_CAPTURE_UI") == "1" &&
        (current.GetType().Assembly.GetName().Name == "DreadScripts.ControllerEditor" ||
         current.GetType().Assembly.GetName().Name == "DreadScripts.ADOverhaul");

    // Opt in only on a dedicated desktop. Never capture another process or a docked tab.
    static void CaptureWindow(string label)
    {
        if (!CaptureEnabled()) return;
        var window = GetForegroundWindow();
        GetWindowThreadProcessId(window, out var pid);
        var rect = current.position;
        float scale = EditorGUIUtility.pixelsPerPoint;
        if (pid != System.Diagnostics.Process.GetCurrentProcess().Id || current.docked ||
            EditorWindow.focusedWindow != current || !GetWindowRect(window, out var bounds) ||
            bounds.left < side.left || bounds.top < side.top || bounds.right > side.right || bounds.bottom > side.bottom ||
            rect.xMin * scale < bounds.left || rect.yMin * scale < bounds.top ||
            rect.xMax * scale > bounds.right || rect.yMax * scale > bounds.bottom)
        {
            Log("Skipped capture " + label + " focus=" + (EditorWindow.focusedWindow == current) + " docked=" + current.docked);
            return;
        }
        Log($"Verified secondary display {label} frame={bounds.left},{bounds.top},{bounds.right},{bounds.bottom}");
        int width = (int)rect.width, height = (int)rect.height;
        var pixels = UnityEditorInternal.InternalEditorUtility.ReadScreenPixel(rect.position, width, height);
        if (GetForegroundWindow() != window) return;
        var texture = new Texture2D(width, height, TextureFormat.RGB24, false);
        try
        {
            texture.SetPixels(pixels);
            texture.Apply();
            File.WriteAllBytes(label + ".png", texture.EncodeToPNG());
        }
        finally { Object.DestroyImmediate(texture); }
    }
#endif

    static void Capture(string label)
    {
        if (!current) return;
#if UNITY_EDITOR_WIN
        // Unity converts the initial size using the previous monitor's DPI.
        if (CaptureEnabled() && resized != label && FindSideDisplay())
        {
            resized = label;
            current.position = new Rect(side.left + 120, side.top + 120, 560, 660);
            current.Focus();
            SetForegroundWindow(GetActiveWindow());
            Debugger("StopDebugging");
            Debugger("DebugWindow", typeof(EditorWindow).GetField("m_Parent", All).GetValue(current));
            current.Repaint();
            step--;
            return;
        }
#endif
        bool retry = false;
        try
        {
            var type = typeof(EditorWindow).Assembly.GetType("UnityEditor.IMGUIDrawInstruction");
            var rows = (System.Collections.IList)Activator.CreateInstance(typeof(System.Collections.Generic.List<>).MakeGenericType(type));
            Debugger("GetDrawInstructions",rows);
            // A utility window can be reparented on its first layout. Attach to the
            // current view again and allow a repaint before declaring the draw empty.
            if (rows.Count == 0 && drawRetries++ < 3)
            {
                retry = true;
                step--;
                current.Focus();
                current.Repaint();
                return;
            }
            var labels = rows.Cast<object>().Select(row => (type.GetField("usedGUIContent").GetValue(row) as GUIContent)?.text)
                .Where(t => !string.IsNullOrWhiteSpace(t)).ToArray();
#if UNITY_EDITOR_WIN
            if (labels.Length > 0 && !labels.Any(l => l.IndexOf("license", StringComparison.OrdinalIgnoreCase) >= 0 ||
                l.IndexOf("activate", StringComparison.OrdinalIgnoreCase) >= 0))
                CaptureWindow(label);
#endif
            var markers = new[] { "License", "Activate", "Verification", "Transition", "State", "Layer", "PhysBone", "Settings", "Defaults", "Parameter", "Tracking", "Contact", "Collider", "Controller", "Update", "Error" };
            Log(label + " draw calls=" + rows.Count + " labels=" + labels.Length + " markers=" +
                string.Join(",",markers.Where(m => labels.Any(l => l.IndexOf(m,StringComparison.OrdinalIgnoreCase) >= 0))));
        }
        finally
        {
            Debugger("StopDebugging");
            if (retry)
                Debugger("DebugWindow", typeof(EditorWindow).GetField("m_Parent", All).GetValue(current));
        }
    }

    static void CheckCommand(Type source, string action)
    {
        var container = new GameObject("Container");
        var fixture = new GameObject("Source");
        fixture.transform.SetParent(container.transform, false);
        var path = "CONTEXT/" + source.Name + "/ADOverhaul/" + action;
        try
        {
            var component = fixture.AddComponent(source);
            var serialized = new SerializedObject(component);
            serialized.FindProperty("radius").floatValue = .123f;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            var bone = fixture.AddComponent<VRCPhysBone>();
            if (component is VRCPhysBoneCollider collider) bone.colliders.Add(collider);
            var command = new MenuCommand(component);
            var handlers = (from method in TypeCache.GetMethodsWithAttribute<MenuItem>()
                            from item in method.GetCustomAttributes<MenuItem>()
                            where item.menuItem == path
                            select new { method, item.validate }).ToArray();
            object Invoke(MethodInfo m) => m.Invoke(null, m.GetParameters().Length == 0 ? null : new object[] {command});
            if (handlers.Where(h => h.validate).Any(h => !(bool)Invoke(h.method)))
            {
                Log(path + " unavailable");
                return;
            }
            Undo.ClearAll();
            Undo.IncrementCurrentGroup();
            Invoke(handlers.Single(h => !h.validate).method);
            Undo.FlushUndoRecordObjects();
            string Snapshot() => string.Join(",",container.GetComponentsInChildren<Component>(true)
                .Where(c => c && !(c is Transform) && c != bone)
                .Select(c => c.GetType().Name + "@" + (c.gameObject == fixture ? "source" : c.transform.parent == container.transform ? "sibling" : "child") +
                    "=" + new SerializedObject(c).FindProperty("radius")?.floatValue)) +
                " refs=" + bone.colliders.Count(c => c);
            Log(path + " " + Snapshot());
            Undo.PerformUndo();
            Log("Undo " + Snapshot());
        }
        catch (Exception e) { Log(path + " failed " + e.GetBaseException().GetType().Name); }
        finally { Object.DestroyImmediate(container); }
    }

    static void Tick()
    {
        if (EditorApplication.timeSinceStartup < next) return;
        next = EditorApplication.timeSinceStartup + 1.2;
        try
        {
            switch(step++)
            {
                case 0:
                    controller = AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/AvatarFX.controller");
                    Log("Avatar FX layers=" + controller.layers.Length + " parameters=" + controller.parameters.Length);
                    var tool = Type.GetType("UnityEditor.Graphs.AnimatorControllerTool, UnityEditor.Graphs");
                    animator = EditorWindow.GetWindow(tool);
                    tool.GetProperty("animatorController",All).SetValue(animator,controller);
                    Selection.activeObject = controller.layers.SelectMany(l => l.stateMachine.states).First().state;
                    break;
                case 1: Open("DreadTools/Controller Editor/Window","ControllerEditor"); break;
                case 2: Capture("controller"); break;
                case 3: Open("DreadTools/Controller Editor/Settings","ControllerEditorWindow"); break;
                case 4: Capture("settings"); break;
                case 5: Open("DreadTools/ADOverhaul","ADOverhaulWindow"); break;
                case 6: Capture("dynamics"); break;
                case 7:
                    go = new GameObject("Fixture");
                    foreach(var type in new[] {typeof(VRCPhysBone),typeof(VRCPhysBoneCollider),typeof(VRCContactSender),typeof(VRCContactReceiver)})
                    {
                        var component = go.AddComponent(type);
                        var editor = Editor.CreateEditor(component);
                        Log(type.Name + " inspector=" + editor.GetType().FullName);
                        Object.DestroyImmediate(editor);
                    }
                    break;
                case 8:
                    var c = AnimatorController.CreateAnimatorControllerAtPath(AssetDatabase.GenerateUniqueAssetPath("Assets/Defaults.controller"));
                    animator.GetType().GetProperty("animatorController",All).SetValue(animator,c);
                    animator.GetType().GetMethod("AddLayer",All).Invoke(animator,new object[]{"Probe"});
                    Log("Added layer count=" + c.layers.Length + " weight=" + c.layers.Last().defaultWeight);
                    animator.GetType().GetMethod("AddNewLayer",All).Invoke(animator,null);
                    Log("New Layer count=" + c.layers.Length + " weight=" + c.layers.Last().defaultWeight);
                    var root = c.layers.Last().stateMachine;
                    var a = root.AddState("A");
                    var b = root.AddState("B");
                    var edge = a.AddTransition(b);
                    Log($"State defaults write={a.writeDefaultValues} speed={a.speed} exit={edge.hasExitTime} duration={edge.duration}");
                    break;
                case 9:
                    foreach (var action in new[] {"To Sender", "To Receiver", "Move To Empty"})
                        CheckCommand(typeof(VRCPhysBoneCollider), action);
                    CheckCommand(typeof(VRCContactReceiver), "To Sender");
                    CheckCommand(typeof(VRCContactReceiver), "To Collider");
                    CheckCommand(typeof(VRCContactSender), "To Receiver");
                    CheckCommand(typeof(VRCContactSender), "To Collider");
                    break;
                default:
                    EditorApplication.update -= Tick;
                    if (go) Object.DestroyImmediate(go);
                    Log("Finished");
                    EditorApplication.Exit(failed ? 1 : 0);
                    break;
            }
        }
        catch(Exception e) { Log("Step " + (step-1) + " failed " + e.GetBaseException().GetType().Name); }
    }
}
