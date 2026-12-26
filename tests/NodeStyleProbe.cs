using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace DreadScripts.ControllerEditor
{
    public static class NodeStyleProbe
    {
        const string Id = "tests.node.styles";
        static readonly string[] Names = { "Big", "Mini", "Note", "Note Big", "Note Sticky", "Square", "Square Big", "Tiny", "Dot" };
        static readonly int[] Width = { 400, 100, 100, 200, 100, 40, 80, 20, 10 };
        static readonly int[] Height = { 80, 40, 100, 200, 100, 40, 80, 20, 10 };
        static readonly Dictionary<string, Vector2> Sizes = new Dictionary<string, Vector2>();
        static readonly Harmony Patch = new Harmony(Id);
        static EditorWindow window;
        static AnimatorController controller;
        static AnimatorState first;
        static double next;
        static Action<int> finish;
        static bool capture;
        static GenericMenu menu;
        static int step;
        static Vector2 center, groupPoint, blendPoint;
        static AnimatorStateMachine group;
        static AnimatorState blend;
        static bool paper;

        public static void Run() => Start(EditorApplication.Exit);
        public static void Start(Action<int> done)
        {
            finish = done;
            step = 0;
            Sizes.Clear();
            paper = false;
            center = groupPoint = blendPoint = default;
            controller = AnimatorController.CreateAnimatorControllerAtPath(AssetDatabase.GenerateUniqueAssetPath("Assets/StyleProbe.controller"));
            var graph = controller.layers[0].stateMachine;
            graph.entryPosition = new Vector3(240, 20);
            graph.exitPosition = new Vector3(480, 20);
            var columns = new[] { 40, 480, 630 };
            for (int i = 0; i < Names.Length; i++)
            {
                var state = graph.AddState(Names[i], new Vector3(columns[i % 3], 100 + i / 3 * 215));
                state.tag = "Keep,ce_" + Names[i];
                if (i == 0) { first = state; first.tag = "Keep,ce_Tiny,ce_Big"; }
            }
            group = graph.AddStateMachine("Group", new Vector3(275, 310));
            group.AddState("Child");
            blend = graph.states.Single(s => s.state.name == "Mini").state;
            var tree = new BlendTree { name = "Motion" };
            AssetDatabase.AddObjectToAsset(tree, controller);
            blend.motion = tree;
            Patch.Patch(AccessTools.Method(Type.GetType("UnityEditor.Graphs.AnimationStateMachine.StateMachineNode, UnityEditor.Graphs", true), "NodeUI"),
                postfix: new HarmonyMethod(typeof(NodeStyleProbe), nameof(Measure)));
            var node = Type.GetType("UnityEditor.Graphs.AnimationStateMachine.StateNode, UnityEditor.Graphs", true);
            Patch.Patch(AccessTools.Method(node, "NodeUI"), postfix: new HarmonyMethod(typeof(NodeStyleProbe), nameof(Measure)));
            Patch.Patch(AccessTools.Method(typeof(GenericMenu), "ShowAsContext"),
                prefix: new HarmonyMethod(typeof(NodeStyleProbe), nameof(Capture)) { priority = Priority.Last });
            window = EditorWindow.GetWindow(Type.GetType("UnityEditor.Graphs.AnimatorControllerTool, UnityEditor.Graphs"));
            window.position = new Rect(120, 120, 1320, 850);
            AccessTools.Property(window.GetType(), "animatorController").SetValue(window, controller);
            window.Focus();
            Debug.Log($"Animator styles view={window.position} scale={EditorGUIUtility.pixelsPerPoint}");
            next = EditorApplication.timeSinceStartup + 3;
            EditorApplication.update += Tick;
        }

        static void Measure(UnityEditor.Graphs.Node __instance)
        {
            if (Event.current.type != EventType.Repaint) return;
            var node = new AnimatorGraphReflection.GraphNodeRef(__instance);
            var midpoint = GUIUtility.GUIToScreenPoint(__instance.position.size * .5f) - window.position.position;
            if (node.stateMachine == group) groupPoint = midpoint;
            var state = node.state;
            if (state == blend) blendPoint = midpoint;
            if (state && state.name == "Note Big")
            {
                var style = HarmonyPatchManager.TaggedStyle("ce_Note Big", new GUIStyle());
                var texture = style.normal.background;
                paper = texture && texture.isReadable && texture.GetPixel(0, 0) == Color.black;
            }
            if (state) Sizes[state.name] = __instance.position.size;
            if (state == first)
                center = GUIUtility.GUIToScreenPoint(__instance.position.size * .8f) - window.position.position;
        }

        static bool Capture(GenericMenu __instance)
        {
            if (!capture) return true;
            menu = __instance;
            return false;
        }

        static object[] Context(Vector2 point, UnityEngine.Object expected)
        {
            menu = null;
            capture = true;
            try
            {
                foreach (var kind in new[] { EventType.MouseDown, EventType.MouseUp })
                    window.SendEvent(new Event { type = kind, mousePosition = point, button = 0, clickCount = 1 });
                if (Selection.activeObject != expected) throw new Exception("Hit test failed for " + expected);
                window.SendEvent(new Event { type = EventType.ContextClick, mousePosition = point, button = 1 });
            }
            finally { capture = false; }
            if (menu == null) throw new Exception("Missing state menu");
            var items = ((IEnumerable)AccessTools.Field(typeof(GenericMenu), "m_MenuItems").GetValue(menu)).Cast<object>().ToArray();
            return items;
        }

        static object Field(object item, string field) => AccessTools.Field(item.GetType(), field).GetValue(item);
        static string Label(object item) => ((GUIContent)Field(item, "content"))?.text ?? "";

        static void Choose(string name, string active)
        {
            var items = Context(center, first);
            string order = string.Join("|", items.Select(Label));
            Debug.Log("State context " + order);
            if (!order.Contains("Pack into StateMachine||Select Shared Transitions|Select Out Transitions|Select In Transitions||Behaviours/Copy|Behaviours/Paste|Behaviours/Remove|Styles/Big"))
                throw new Exception("Unexpected state command order " + order);
            var styles = items.Where(i => Label(i).StartsWith("Styles/")).ToArray();
            if (!styles.Select(Label).SequenceEqual(Names.Take(7).Select(n => "Styles/" + n)) ||
                !styles.Where(i => (bool)Field(i, "on")).Select(Label).SequenceEqual(new[] { "Styles/" + active }) ||
                Array.FindIndex(items, i => Label(i) == "Behaviours/Remove") >= Array.IndexOf(items, styles[0]))
                throw new Exception("Unexpected style menu " + string.Join("|", items.Select(Label)));
            ((GenericMenu.MenuFunction)Field(styles.Single(i => Label(i) == "Styles/" + name), "func"))();
            Undo.FlushUndoRecordObjects();
        }

        static void Key(KeyCode key)
        {
            window.SendEvent(new Event { type = EventType.KeyDown, keyCode = key, mousePosition = center });
        }

        static void Tick()
        {
            if (EditorApplication.timeSinceStartup < next) return;
            next = EditorApplication.timeSinceStartup + .65;
            try
            {
                switch (step++)
                {
                    case 0:
                        Debug.Log("Rendered styles " + string.Join(", ", Sizes.Select(pair => pair.Key + "=" + pair.Value)));
                        for (int i = 0; i < Names.Length; i++)
                            if (!Sizes.TryGetValue(Names[i], out var size) || size != new Vector2(Width[i], Height[i]))
                                throw new Exception("Unexpected rendered size for " + Names[i]);
                        if (!paper) throw new Exception("Missing opaque black note texture");
                        var groupMenu = string.Join("|", Context(groupPoint, group).Select(Label));
                        Debug.Log("Machine context " + groupMenu);
                        if (!groupMenu.Contains("Pack into StateMachine||Unpack StateMachine||Behaviours/Copy") ||
                            groupMenu.Contains("Select Shared Transitions")) throw new Exception("Unexpected group commands");
                        var blendMenu = Context(blendPoint, blend).Select(Label).ToArray();
                        Debug.Log("Blend state context " + string.Join("|", blendMenu));
                        if (Array.IndexOf(blendMenu, "Edit BlendTree") != 4 ||
                            Array.IndexOf(blendMenu, "Make Multiple Transitions") != 1)
                            throw new Exception("Unexpected Blend Tree command position");
                        Undo.IncrementCurrentGroup();
                        Choose("Note Sticky", "Big");
                        break;
                    case 1:
                        if (first.tag != "Keep,ce_Note Sticky" || Sizes["Big"] != new Vector2(100,100))
                            throw new Exception("Failed to restyle live state " + first.tag + " " + Sizes["Big"]);
                        Undo.IncrementCurrentGroup();
                        Choose("Note Sticky", "Note Sticky");
                        break;
                    case 2:
                        if (first.tag != "Keep") throw new Exception("Toggle removed unrelated tags");
                        Undo.PerformUndo();
                        break;
                    case 3:
                        if (first.tag != "Keep,ce_Note Sticky" || Sizes["Big"] != new Vector2(100,100))
                            throw new Exception("Style Undo failed");
                        Undo.PerformRedo();
                        break;
                    case 4:
                        if (first.tag != "Keep" || Sizes["Big"] == new Vector2(100,100)) throw new Exception("Style Redo failed");
                        Undo.PerformUndo();
                        break;
                    case 5:
                        if (first.tag != "Keep,ce_Note Sticky") throw new Exception("Missing sticky note");
                        foreach (var kind in new[] { EventType.MouseDown, EventType.MouseUp })
                            window.SendEvent(new Event { type = kind, mousePosition = center, button = 0, clickCount = 1 });
                        break;
                    case 6:
                        if (Selection.activeObject != first) throw new Exception("Sticky note click failed");
                        Key(KeyCode.F2);
                        break;
                    case 7:
                        foreach (char ch in "Line 1\\nLine 2")
                            window.SendEvent(new Event { type = EventType.KeyDown, character = ch, mousePosition = center });
                        Key(KeyCode.KeypadEnter);
                        if (first.name != "Line 1\nLine 2") throw new Exception("Sticky note newline failed " + first.name);
                        break;
                    case 8:
                        Key(KeyCode.F2);
                        break;
                    default:
                        window.SendEvent(new Event { type = EventType.KeyDown, character = 'X', mousePosition = center });
                        Key(KeyCode.Escape);
                        if (first.name != "Line 1\nLine 2") throw new Exception("Escape committed a sticky note rename");
                        Debug.Log("Sticky note F2, multiline keypad commit and Escape passed");
                        Debug.Log("Nine rendered styles, seven ordered menu items, restyle, toggle and Undo/Redo passed");
                        Stop(0);
                        return;
                }
                window.Repaint();
            }
            catch (Exception error) { Debug.LogException(error); Stop(1); }
        }

        static void Stop(int code)
        {
            EditorApplication.update -= Tick;
            Patch.UnpatchAll(Id);
            window.Close();
            AssetDatabase.DeleteAsset(AssetDatabase.GetAssetPath(controller));
            finish(code);
        }
    }
}
