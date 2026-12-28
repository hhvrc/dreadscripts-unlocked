// Copy to Assets/Editor of two disposable Unity projects, one with the VRLabs package and one with
// the port. Run both without -batchmode, because the windows have to draw:
// -executeMethod HierarchyPlusProbe.Run -hplusOut FOLDER [-hplusBlob FILE]
// The blob is a settings value saved by HierarchyPlusSmoke. Without one the defaults are used.
// It writes hierarchy.png, rows.txt with what each click changed, and settings.txt with the value
// the tool saves when its first settings checkbox is clicked. Compare the two folders. The images are upside down.
// This closes the docked Hierarchy, which Unity saves as the user's last layout. Back that up first.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class HierarchyPlusProbe
{
    private const string Key = "HierarchyPlusSettingsJSON";
    private static readonly string[] arguments = Environment.GetCommandLineArgs();
    private static readonly List<string> log = new List<string>();
    private static readonly Dictionary<string, Rect> rows = new Dictionary<string, Rect>();
    private static EditorWindow hierarchy;
    private static EditorWindow settings;
    private static bool existed;
    private static string previous;
    private static int step;
    private static double next;

    private static string Argument(string name)
    {
        int index = Array.IndexOf(arguments, name);
        return index < 0 ? null : arguments[index + 1];
    }

    // Before the first row is drawn, which is when the tools read their settings.
    [InitializeOnLoadMethod]
    private static void Prepare()
    {
        if (Argument("-hplusOut") == null) return;
        existed = EditorPrefs.HasKey(Key);
        previous = EditorPrefs.GetString(Key, string.Empty);
        string blob = Argument("-hplusBlob");
        if (blob == null) EditorPrefs.DeleteKey(Key);
        else EditorPrefs.SetString(Key, File.ReadAllText(blob));
        EditorApplication.quitting += Restore;
        EditorApplication.hierarchyWindowItemOnGUI += (id, rect) =>
        {
            var target = EditorUtility.InstanceIDToObject(id);
            if (target && Event.current.type == EventType.Repaint)
                rows[target.name] = new Rect(GUIUtility.GUIToScreenPoint(rect.position), rect.size);
        };
    }

    private static void Restore()
    {
        if (existed) EditorPrefs.SetString(Key, previous);
        else EditorPrefs.DeleteKey(Key);
    }

    public static void Run()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        GameObject root = Create("Root", null, typeof(Light), typeof(BoxCollider));
        GameObject first = Create("First", root, typeof(MeshFilter), typeof(MeshRenderer));
        Create("Deep", Create("Nested", first, typeof(Camera)), typeof(AudioSource));
        GameObject second = Create("Second", root, typeof(Rigidbody), typeof(SphereCollider), typeof(Light));
        second.GetComponent<Light>().enabled = false;
        second.GetComponent<SphereCollider>().enabled = false;
        Create("Inactive", root).SetActive(false);
        Create("A very long name that leaves little room for icons", root, typeof(Light), typeof(BoxCollider), typeof(AudioSource));
        Create("Last", null, typeof(Animator));
        root.layer = 5;
        second.layer = 2;
        second.tag = "MainCamera";
        first.tag = "Player";

        Type type = typeof(EditorWindow).Assembly.GetType("UnityEditor.SceneHierarchyWindow");
        hierarchy = (EditorWindow)ScriptableObject.CreateInstance(type);
        hierarchy.Show();
        hierarchy.position = new Rect(100, 100, 460, 300);
        EditorApplication.update += Tick;
    }

    private static GameObject Create(string name, GameObject parent, params Type[] components)
    {
        var created = new GameObject(name, components);
        if (parent) created.transform.SetParent(parent.transform);
        return created;
    }

    private static void Tick()
    {
        if (EditorApplication.timeSinceStartup < next) return;
        next = EditorApplication.timeSinceStartup + 1;
        try
        {
            switch (step++)
            {
                case 0:
                    // Rows of the docked Hierarchy have been recorded too. Keep only the test window's.
                    foreach (var window in Resources.FindObjectsOfTypeAll(hierarchy.GetType()).Where(w => w != hierarchy))
                        ((EditorWindow)window).Close();
                    hierarchy.Focus();
                    hierarchy.position = new Rect(100, 100, 460, 300);
                    break;
                case 1:
                    // The tree has to exist before it can be expanded.
                    hierarchy.GetType().GetMethod("SetExpandedRecursive", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                        .Invoke(hierarchy, new object[] { GameObject.Find("Root").GetInstanceID(), true });
                    rows.Clear();
                    hierarchy.Repaint();
                    break;
                case 2:
                    Capture(hierarchy, "hierarchy.png");
                    log.AddRange(rows.OrderBy(r => r.Value.y).Select(r => $"{r.Key}: {Local(r.Value)}"));
                    foreach (string name in new[] { "Root", "First", "Second", "Inactive", "Last" }) ClickIcons(name);
                    DragIcons();
                    break;
                case 3:
                    if (!EditorApplication.ExecuteMenuItem("DreadTools/HierarchyPlus")) throw new Exception("No settings menu");
                    settings = Resources.FindObjectsOfTypeAll<EditorWindow>().Single(w => w.titleContent.text == "HierarchyPlus Settings");
                    settings.position = new Rect(600, 100, 460, 300);
                    break;
                case 4:
                    settings.Focus();
                    settings.Repaint();
                    break;
                case 5:
                    Capture(settings, "settings.png");
                    Vector2 checkbox = new Vector2(161, 33);
                    Send(settings, EventType.MouseDown, checkbox, 0);
                    Send(settings, EventType.MouseUp, checkbox, 0);
                    settings.position = new Rect(600, 40, 460, 940);
                    foreach (FieldInfo field in settings.GetType().GetFields(BindingFlags.Static | BindingFlags.NonPublic))
                        if (field.FieldType == typeof(bool)) field.SetValue(null, true);
                    File.WriteAllText(Path.Combine(Argument("-hplusOut"), "settings.txt"), EditorPrefs.GetString(Key, "nothing saved"));
                    Send(settings, EventType.MouseDown, checkbox, 0);
                    Send(settings, EventType.MouseUp, checkbox, 0);
                    settings.Repaint();
                    break;
                case 6:
                    Capture(settings, "settings-open.png");
                    File.WriteAllLines(Path.Combine(Argument("-hplusOut"), "rows.txt"), log);
                    Debug.Log("HierarchyPlus probe finished");
                    EditorApplication.Exit(0);
                    break;
            }
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
            EditorApplication.Exit(1);
        }
    }

    // Clicks the seven slots from the right edge and logs which component each one toggles.
    private static void ClickIcons(string name)
    {
        GameObject target = Resources.FindObjectsOfTypeAll<GameObject>().Single(g => g.name == name && g.scene.IsValid());
        Rect row = Local(rows[name]);
        for (int slot = 0; slot < 7; slot++)
        {
            string before = State(target);
            var point = new Vector2(row.xMax - 32 + 9 - 18 * slot, row.center.y);
            Send(hierarchy, EventType.MouseDown, point, 0);
            Send(hierarchy, EventType.MouseUp, point, 0);
            string after = State(target);
            log.Add($"{name} slot {slot}: {(before == after ? "no change" : before + " to " + after + ", undo " + Undo.GetCurrentGroupName())}");
        }
    }

    // Drags from one GameObject icon over three others, then moves on after releasing the button.
    private static void DragIcons()
    {
        string[] names = { "Root", "First", "Second", "Inactive", "Last" };
        GameObject[] targets = names.Select(n => Resources.FindObjectsOfTypeAll<GameObject>().Single(g => g.name == n && g.scene.IsValid())).ToArray();
        Vector2 At(string name) => new Vector2(Local(rows[name]).xMax - 32 - 9, Local(rows[name]).center.y);
        string States() => string.Join(" ", targets.Select(t => t.activeSelf ? "on" : "off"));

        targets[0].SetActive(false);
        log.Add("Before drag: " + States());
        Send(hierarchy, EventType.MouseDown, At("Root"), 0);
        foreach (string name in new[] { "First", "Second", "Inactive" }) Send(hierarchy, EventType.MouseDrag, At(name), 0);
        log.Add("Dragged: " + States());
        Send(hierarchy, EventType.MouseUp, At("Inactive"), 0);
        targets[4].SetActive(false);
        Send(hierarchy, EventType.MouseMove, At("Last"), 0);
        log.Add("Moved after release: " + States());
        GUIUtility.hotControl = 0;
    }

    private static string State(GameObject target) => (target.activeSelf ? "on" : "off") + string.Concat(
        target.GetComponents<Component>().Select(c => $" {c.GetType().Name}={EditorUtility.GetObjectEnabled(c)}"));

    private static Rect Local(Rect screen) => new Rect(screen.position - hierarchy.position.position, screen.size);

    private static void Send(EditorWindow window, EventType type, Vector2 position, int button) =>
        window.SendEvent(new Event { type = type, mousePosition = position, button = button, clickCount = 1 });

    private static void Capture(EditorWindow window, string file)
    {
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        object view = typeof(EditorWindow).GetField("m_Parent", flags).GetValue(window);
        float scale = EditorGUIUtility.pixelsPerPoint;
        int width = (int)(window.position.width * scale), height = (int)(window.position.height * scale);
        var target = new RenderTexture(width, height, 0);
        Type guiView = typeof(EditorWindow).Assembly.GetType("UnityEditor.GUIView");
        guiView.GetMethod("RepaintImmediately", flags).Invoke(view, null);
        guiView.GetMethod("GrabPixels", flags).Invoke(view, new object[] { target, new Rect(0, 0, width, height) });
        RenderTexture.active = target;
        var image = new Texture2D(width, height, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
        RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(Argument("-hplusOut"), file), image.EncodeToPNG());
    }
}
