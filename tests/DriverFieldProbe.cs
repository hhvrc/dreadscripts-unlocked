using System;
using HarmonyLib;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// Disposable projects only. Send identical IMGUI events to both implementations.
public sealed class DriverFieldProbe : EditorWindow
{
    const BindingFlags Flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
    static readonly Rect Row = new Rect(12, 10, 600, 22);
    AnimatorController controller;
    StateMachineBehaviour[] drivers;
    MethodInfo draw, refresh;
    int step;
    double next;

    static string requested;
    static Action select;

    // Capture the menu only during a synthetic click. Dispatch the real Unity selection callback.
    static bool Capture(Rect __0, GUIContent[] __1, EditorUtility.SelectMenuItemFunction __4, object __5)
    {
        if (requested == null) return true;
        var names = __1.Select(c => c.text).ToArray();
        int index = Array.IndexOf(names, requested);
        Debug.Log(FormattableString.Invariant($"Driver anchor {requested} {__0.x} {__0.y} {__0.width} {__0.height}"));
        Debug.Log("Driver popup " + string.Join(",", names));
        var callback = __4;
        if (index >= 0) select = () => callback(__5, names, index);
        return false;
    }

    void Pick(float x, string label)
    {
        requested = label;
        select = null;
        try { Click(x); }
        finally { requested = null; }
        if (select == null) throw new Exception("No menu choice " + label);
        select();
    }

    void VerifyPopup(string name, string mode)
    {
        foreach (var driver in drivers)
        {
            using var so = new SerializedObject(driver);
            var entry = so.FindProperty("parameters").GetArrayElementAtIndex(0);
            var op = entry.FindPropertyRelative("type");
            if (entry.FindPropertyRelative("name").stringValue != name || op.enumNames[op.enumValueIndex] != mode)
                throw new Exception($"Step {step} expected {name} {mode}, got " +
                    entry.FindPropertyRelative("name").stringValue + " " + op.enumNames[op.enumValueIndex]);
        }
    }

#if UNITY_EDITOR_WIN
    static bool native;
    public static void RunNative()
    {
        native = true;
        StartFixture();
    }

    void OpenNative(float x)
    {
        NativeMenuObserver.Begin();
        Click(x);
    }

    void NativeStep()
    {
        NativeMenuObserver.Bounds bounds;
        switch (step++)
        {
            case 0: OpenNative(150); return;
            case 1:
                bounds = NativeMenuObserver.Read();
                Debug.Log($"Native target bounds {bounds.left} {bounds.top} {bounds.right} {bounds.bottom}");
                OpenNative(350);
                return;
            default:
                bounds = NativeMenuObserver.Read();
                Debug.Log($"Native mode bounds {bounds.left} {bounds.top} {bounds.right} {bounds.bottom}");
                VerifyPopup("Speed", "Set");
                EditorApplication.update -= Tick;
                drivers = null;
                AssetDatabase.DeleteAsset(AssetDatabase.GetAssetPath(controller));
                Debug.Log("Native driver menus cancelled without mutation");
                EditorApplication.Exit(0);
                break;
        }
    }
#endif

    public static void Run()
    {
        var menu = typeof(EditorUtility).GetMethods(Flags).Single(m => m.Name == "DisplayCustomMenu" &&
            m.GetParameters().Length == 7 && m.GetParameters()[1].ParameterType == typeof(GUIContent[]));
        new Harmony("tests.driver.popup").Patch(menu, prefix: new HarmonyMethod(typeof(DriverFieldProbe), nameof(Capture)));
        StartFixture();
    }

    static void StartFixture()
    {
        var panel = CreateInstance<DriverFieldProbe>();
        var editor = AppDomain.CurrentDomain.GetAssemblies()
            .Select(a => a.GetType("DreadScripts.ControllerEditor.ControllerEditor")).First(t => t != null);
        panel.refresh = editor.GetMethod("CallAnnotation", Flags);
        panel.draw = editor.GetMethod(panel.refresh != null ? "CountAnnotation" : "DrawCompactDriverRow", Flags);
        var c = panel.controller = AnimatorController.CreateAnimatorControllerAtPath(
            AssetDatabase.GenerateUniqueAssetPath("Assets/DriverFields.controller"));
        c.AddParameter("Speed", AnimatorControllerParameterType.Float);
        c.AddParameter("Count", AnimatorControllerParameterType.Int);
        c.AddParameter("Hat", AnimatorControllerParameterType.Bool);
        var graph = c.layers[0].stateMachine;
        var states = new List<AnimatorState> { graph.AddState("A"), graph.AddState("B") };
        var type = TypeCache.GetTypesDerivedFrom<StateMachineBehaviour>().Single(t => t.Name == "VRCAvatarParameterDriver");
        panel.drivers = states.Select(s => s.AddStateMachineBehaviour(type)).ToArray();
        if (panel.refresh != null)
            foreach (var field in editor.GetFields(Flags).Where(f => !f.IsInitOnly))
            {
                if (field.FieldType == typeof(AnimatorController)) field.SetValue(null, c);
                if (field.FieldType == typeof(List<AnimatorState>)) field.SetValue(null, states);
                if (field.FieldType == typeof(string[])) field.SetValue(null, c.parameters.Select(p => p.name).ToArray());
            }
        panel.Setup("Speed", "Set");
        panel.ShowUtility();
        panel.position = new Rect(120, 140, 630, 110);
        panel.Focus();
        panel.next = EditorApplication.timeSinceStartup + 2;
        EditorApplication.update += panel.Tick;
    }

    void Setup(string name, string mode)
    {
        foreach (var driver in drivers)
        {
            using var so = new SerializedObject(driver);
            var list = so.FindProperty("parameters");
            list.arraySize = 1;
            var entry = list.GetArrayElementAtIndex(0);
            entry.FindPropertyRelative("name").stringValue = name;
            var op = entry.FindPropertyRelative("type");
            op.enumValueIndex = Array.IndexOf(op.enumNames, mode);
            foreach (string field in new[] { "value", "valueMin", "valueMax", "chance" })
                entry.FindPropertyRelative(field).floatValue = 0;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        refresh?.Invoke(null, null);
        Repaint();
    }

    void OnGUI()
    {
        if (drivers == null) return;
        if (refresh != null) draw.Invoke(null, new object[] { Row, 0, false, false });
        else
        {
            using var a = new SerializedObject(drivers[0]);
            using var b = new SerializedObject(drivers[1]);
            var entries = new[] { a, b }.Select(so => so.FindProperty("parameters").GetArrayElementAtIndex(0)).ToArray();
            draw.Invoke(null, new object[] { Row, entries, controller, controller.parameters.Select(p => p.name).ToArray() });
            a.ApplyModifiedProperties();
            b.ApplyModifiedProperties();
        }
    }

    void Click(float x)
    {
        foreach (var kind in new[] { EventType.MouseDown, EventType.MouseUp })
            SendEvent(new Event { type = kind, mousePosition = new Vector2(x, 21), button = 0, clickCount = 1 });
    }

    void Enter(float x, string value)
    {
        Click(x);
        SendEvent(Event.KeyboardEvent("^a"));
        foreach (char c in value) SendEvent(new Event { type = EventType.KeyDown, character = c });
        SendEvent(Event.KeyboardEvent("return"));
    }

    void Verify(string field, float expected)
    {
        foreach (var driver in drivers)
        {
            using var so = new SerializedObject(driver);
            float actual = so.FindProperty("parameters").GetArrayElementAtIndex(0).FindPropertyRelative(field).floatValue;
            if (!Mathf.Approximately(actual, expected)) throw new Exception($"Step {step} {field} expected {expected}, got {actual}");
        }
    }

    void Tick()
    {
        if (EditorApplication.timeSinceStartup < next) return;
        next = EditorApplication.timeSinceStartup + .5;
        try
        {
#if UNITY_EDITOR_WIN
            if (native) { NativeStep(); return; }
#endif
            switch (step++)
            {
                case 0: Enter(530, "2"); return;
                case 1: Verify("value", 1); Setup("Count", "Set"); return;
                case 2: Enter(530, "300"); return;
                case 3: Verify("value", 255); Setup("Count", "Add"); return;
                case 4: Enter(530, "-10"); return;
                case 5: Verify("value", -10); Setup("Count", "Random"); return;
                case 6: Enter(450, "33"); return;
                case 7: Verify("valueMin", 33); Verify("valueMax", 33); return;
                case 8: Enter(540, "75"); return;
                case 9: Verify("valueMax", 75); Setup("Hat", "Random"); return;
                case 10: Enter(535, "65"); return;
                case 11: Verify("chance", .65f); Setup("Speed", "Set"); return;
                case 12: Pick(150, "Count"); return;
                case 13: VerifyPopup("Count", "Set"); Pick(350, "Add"); return;
                case 14: VerifyPopup("Count", "Add"); Pick(350, "Set"); return;
                case 15: VerifyPopup("Count", "Set"); Pick(150, "Hat"); return;
                case 16: VerifyPopup("Hat", "Set"); Pick(510, "True"); return;
                case 17: Verify("value", 1); Pick(350, "Random"); return;
                case 18:
                    VerifyPopup("Hat", "Random");
                    if (refresh == null) { Setup("Count", "Add"); return; }
                    goto default;
                case 19: Pick(150, "Hat"); return;
                case 20:
                    VerifyPopup("Hat", "Set");
                    Debug.Log("Boolean target rejects Add passed");
                    goto default;
                default:
                    Debug.Log("Driver target, operation and Boolean popup callbacks passed");
                    Debug.Log("Driver fields float, int, add, random range and chance passed");
                    EditorApplication.update -= Tick;
                    drivers = null;
                    AssetDatabase.DeleteAsset(AssetDatabase.GetAssetPath(controller));
                    EditorApplication.Exit(0);
                    break;
            }
        }
        catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
    }
}
