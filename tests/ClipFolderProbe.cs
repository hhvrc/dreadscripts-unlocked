using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace DreadScripts.ControllerEditor
{
    public static class ClipFolderProbe
    {
        static ClipFolderImport window;
        static AnimatorController controller;
        static AnimatorStateMachine machine;
        static Action<int> complete;
        static double next;
        static int step;
        static string folder;
        static bool observing;

        public static void Run() => Start(EditorApplication.Exit);

        public static void Start(Action<int> onComplete)
        {
            complete = onComplete;
            step = 0;
            folder = AssetDatabase.GUIDToAssetPath(AssetDatabase.CreateFolder("Assets", "Import_" + Guid.NewGuid().ToString("N")));
            controller = AnimatorController.CreateAnimatorControllerAtPath(folder + "/Source.controller");
            machine = controller.layers[0].stateMachine;
            AssetDatabase.CreateAsset(new AnimationClip(), folder + "/First.anim");
            AssetDatabase.CreateFolder(folder, "Nested");
            AssetDatabase.CreateAsset(new AnimationClip(), folder + "/Nested/Second.anim");
            Open(machine);
            EditorApplication.update += Tick;
        }

        static void Open(AnimatorStateMachine target)
        {
            ClipFolderImport.Open(controller, target);
            window = Resources.FindObjectsOfTypeAll<ClipFolderImport>().Single();
            window.position = new Rect(160, 180, 440, 310);
            window.Focus();
            Debugger("DebugWindow", AccessTools.Field(typeof(EditorWindow), "m_Parent").GetValue(window));
            observing = true;
            next = EditorApplication.timeSinceStartup + 1;
        }

        private static void Debugger(string method, params object[] args)
        {
            typeof(EditorWindow).Assembly.GetType("UnityEditor.GUIViewDebuggerHelper")
                .GetMethod(method, BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, args);
        }

        private static Rect Find(string label, bool visible = true)
        {
            var type = typeof(EditorWindow).Assembly.GetType("UnityEditor.IMGUIDrawInstruction");
            var rows = (IList)Activator.CreateInstance(typeof(System.Collections.Generic.List<>).MakeGenericType(type));
            Debugger("GetDrawInstructions", rows);
            var row = rows.Cast<object>().FirstOrDefault(r => (type.GetField("usedGUIContent").GetValue(r) as GUIContent)?.text == label);
            if (!visible && row == null) return default;
            if (!visible) throw new Exception("Unexpected control " + label);
            if (row == null) throw new Exception("Missing inspector control " + label);
            return (Rect)type.GetField("rect").GetValue(row);
        }

        static void DropFolder()
        {
            var field = Find("Folder");
            var point = new Vector2(Find("Rescan").xMax - 48, field.center.y);
            DragAndDrop.PrepareStartDrag();
            DragAndDrop.objectReferences = new UnityEngine.Object[] { AssetDatabase.LoadAssetAtPath<DefaultAsset>(folder) };
            foreach (var kind in new[] { EventType.DragUpdated, EventType.DragPerform })
                window.SendEvent(new Event { type = kind, mousePosition = point });
            window.Repaint();
        }

        static void Click(string label, bool closes = false)
        {
            var point = Find(label).center;
            if (closes)
            {
                Debugger("StopDebugging");
                observing = false;
            }
            foreach (var kind in new[] { EventType.MouseDown, EventType.MouseUp })
                window.SendEvent(new Event { type = kind, mousePosition = point, button = 0, clickCount = 1 });
        }

        static void Finish(int result)
        {
            EditorApplication.update -= Tick;
            if (observing) Debugger("StopDebugging");
            observing = false;
            if (window) window.Close();
            AssetDatabase.DeleteAsset(folder);
            complete(result);
        }

        static void Tick()
        {
            if (EditorApplication.timeSinceStartup < next) return;
            next = EditorApplication.timeSinceStartup + .55;
            try
            {
                Debug.Log($"Folder step {step}: states={machine.states.Length}, any={machine.anyStateTransitions.Length}, parameters={controller.parameters.Length}, open={window != null}");
                switch (step++)
                {
                    case 0:
                        Find("Create 0 states");
                        DropFolder();
                        return;
                    case 1:
                        Find("First");
                        Find("Second");
                        Click("Create Any State triggers (root only)");
                        return;
                    case 2:
                        Click("Create 2 states", true);
                        return;
                    case 3:
                        if (machine.states.Length != 2 || machine.anyStateTransitions.Length != 2 ||
                            controller.parameters.Length != 2) throw new Exception("Import or trigger selection failed");
                        Undo.PerformUndo();
                        if (machine.states.Length != 0 || controller.parameters.Length != 0) throw new Exception("Import Undo failed");
                        Undo.PerformRedo();
                        if (machine.states.Length != 2 || controller.parameters.Length != 2 ||
                            machine.anyStateTransitions.Length != 2 || machine.anyStateTransitions.Any(edge => !edge ||
                            !edge.destinationState || edge.conditions.Length != 1 || edge.canTransitionToSelf ||
                            edge.hasExitTime || !controller.parameters.Any(param => param.name == edge.conditions[0].parameter)))
                            throw new Exception("Import Redo lost a state, parameter or transition");
                        Open(machine);
                        return;
                    case 4:
                        DropFolder();
                        return;
                    case 5:
                        Find("Create 0 states");
                        AssetDatabase.CreateAsset(new AnimationClip(), folder + "/Third.anim");
                        Click("Rescan");
                        return;
                    case 6:
                        Find("Third");
                        Click("Create 1 state", true);
                        return;
                    default:
                        if (machine.states.Length != 3 || machine.anyStateTransitions.Length != 2)
                            throw new Exception("Rescan added duplicates or unexpected triggers");
                        var path = AssetDatabase.GetAssetPath(controller);
                        AssetDatabase.SaveAssetIfDirty(controller);
                        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
                        var saved = AssetDatabase.LoadAssetAtPath<AnimatorController>(path).layers[0].stateMachine;
                        if (saved.states.Length != 3 || saved.states.Any(s => !s.state.motion) ||
                            saved.anyStateTransitions.Length != 2 || saved.anyStateTransitions.Any(t => !t || !t.destinationState ||
                            t.conditions.Length != 1 || t.conditions[0].parameter != t.destinationState.name) ||
                            saved.anyStateTransitions.Select(t => t.destinationState).Distinct().Count() != 2)
                            throw new Exception("Imported state or trigger lost after reimport");
                        Debug.Log("Clip folder state and trigger persistence passed");
                        Debug.Log("Clip folder drop, nested scan, triggers, Undo/Redo and rescan passed");
                        Finish(0);
                        break;
                }
            }
            catch (Exception error) { Debug.LogException(error); Finish(1); }
        }
    }
}
