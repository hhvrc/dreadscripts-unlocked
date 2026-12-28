// Reconstructed from: e19f263:unity/Assets/com.dreadscripts.unlocked.controllereditor/Editor/ControllerEditor/ControllerBatch.cs
//
// NOTES
// Batch path repair and graph layout. Local implementation without a one-to-one export mapping.
// No export counterpart was found. Searched reverse-engineering/export/ControllerEditor on
// 2026-12-27: no "Batch paths and layout" menu item, no folder scan for controllers, and no code
// that rewrites binding paths across clips. The export's only path edit is the single-row drag in
// the Animation window (ControllerEditor.cs line 14595), and its only node positioning is moving
// the Entry, Any State and Exit nodes (lines 11176-11214 and 13454-13495) and the
// default positions for new layers (lines 15812-15814); nothing arranges a whole state machine.
// Callers: its own menu item, and tests/ControllerDefaultsSmoke.cs and AvatarProjectProbe.cs. No
// other port file calls it. Scan and ApplyMoves depend on ClipBindingEditor.Bindings, BindingKey,
// CanEdit and MoveBinding.
// The file was added in dbfdbf6.
// What the code does, from reading it:
// * Arrange places nodes breadth first from the default state on a 300 by 110 grid, one node per
//   cell, so its own overlap test (210 by 60) always reports zero afterwards. Crossings are counted
//   and not minimised. Node size tags are ignored. Nodes the default state does not reach start new
//   rows in the first column.
// * Plan.Apply refuses a changed node set or a moved node. It does not notice changed transitions. It
//   also overwrites the Entry, Any State, Exit and parent positions, which the preview does not
//   show. The recorded Undo state covers them.
// * A folder layout skips controllers that are not open for edit. A single locked controller and
//   Plan.Apply on a locked machine refuse with a message. Path mode checks each clip instead.
// * Arrange ignores missing transitions.
// * Replacing an empty prefix leaves Animator curves on the root (muscles and animated parameters)
//   where they are, because they only apply there. The automatic mode skips all root paths.
// * Scan reports a collision when the new path is already taken, even if another move in the same
//   preview would free it. ApplyMoves throws on the first refused move and UndoGroup reverts all.
//
// Audit status: PARTIAL -- local code with no export text to diff against. On 2026-12-28 the export was
// searched again and the file was read against Unity's asset and state machine source.
// ControllerDefaultsSmoke.cs covers one layout and automatic path repair, not the prefix mode, a missing
// transition, a stale plan, Undo of a layout or a locked controller. Nothing was run.

using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DreadScripts.ControllerEditor
{
    internal sealed class ControllerBatch : EditorWindow
    {
        [SerializeField] AnimatorController controller;
        [SerializeField] Transform root;
        string from = "", to = "", message = "";
        bool auto, layout;
        DefaultAsset folder;
        int planIndex;
        bool showPositions;
        Vector2 scroll;
        readonly List<Move> moves = new List<Move>();
        readonly List<Plan> plans = new List<Plan>();

        [MenuItem("DreadTools/Controller Editor/Batch paths and layout")]
        static void Open()
        {
            var w = GetWindow<ControllerBatch>("Paths and layout");
            if (Selection.activeObject is AnimatorController c) { w.controller = c; w.Clear(); }
        }

        internal sealed class Move
        {
            internal AnimationClip clip;
            internal EditorCurveBinding before, after;
            internal string problem;
        }

        internal static AnimatorController[] FolderControllers(DefaultAsset folder, bool editableOnly)
        {
            string path = AssetDatabase.GetAssetPath(folder);
            if (!AssetDatabase.IsValidFolder(path)) throw new InvalidOperationException("Choose a project folder.");
            return AssetDatabase.FindAssets("t:AnimatorController", new[] { path })
                .Select(AssetDatabase.GUIDToAssetPath).Select(AssetDatabase.LoadAssetAtPath<AnimatorController>)
                .Where(c => c && (!editableOnly || AssetDatabase.IsOpenForEdit(c))).ToArray();
        }

        internal static List<Move> Scan(IEnumerable<AnimationClip> clips, Transform root, string from, string to, bool auto)
        {
            var result = new List<Move>();
            var paths = root ? root.GetComponentsInChildren<Transform>(true).GroupBy(t => t.name)
                .Where(g => g.Count() == 1).ToDictionary(g => g.Key, g => AnimationUtility.CalculateTransformPath(g.First(), root)) : null;
            if (auto && !root) throw new InvalidOperationException("Choose the animation root first.");
            foreach (var clip in clips.Where(c => c).Distinct())
            {
                var bindings = ClipBindingEditor.Bindings(clip).Distinct().ToArray();
                var targets = bindings.Select(ClipBindingEditor.BindingKey).ToHashSet();
                bool locked = !ClipBindingEditor.CanEdit(clip, pathRepair: true);
                foreach (var binding in bindings)
                {
                    var next = binding;
                    string path = binding.path;
                    if (auto)
                    {
                        if (path.Length == 0 || root.Find(path)) continue;
                        if (!paths.TryGetValue(path.Split('/').Last(), out var candidate))
                        {
                            result.Add(new Move { clip = clip, before = binding, after = binding, problem = "No unique match" });
                            continue;
                        }
                        next.path = candidate;
                    }
                    else
                    {
                        // Muscles and animated parameters only work on the root Animator.
                        if (path.Length == 0 && binding.type == typeof(Animator)) continue;
                        if (path != from && !path.StartsWith(from + "/", StringComparison.Ordinal) && from.Length > 0) continue;
                        next.path = (to + "/" + path.Substring(from.Length).TrimStart('/')).Trim('/');
                        if (path == next.path) continue;
                    }
                    string problem = locked ? "Read-only" : root && next.path != "" && !root.Find(next.path) ? "Missing target" :
                        !targets.Add(ClipBindingEditor.BindingKey(next)) ? "Collision" : null;
                    result.Add(new Move { clip = clip, before = binding, after = next, problem = problem });
                }
            }
            return result;
        }

        internal static void ApplyMoves(IEnumerable<Move> changes)
        {
            Common.UndoGroup.Run(() =>
            {
                foreach (var m in changes.Where(m => m.problem == null))
                    if (!ClipBindingEditor.CanEdit(m.clip, pathRepair: true) || !ClipBindingEditor.MoveBinding(m.clip, m.before, m.after, false))
                        throw new InvalidOperationException("The preview is stale or duplicate curves disagree. Rescan.");
            });
        }

        internal sealed class Plan
        {
            internal AnimatorStateMachine machine;
            internal readonly Dictionary<Object,Vector3> old = new Dictionary<Object,Vector3>();
            internal readonly Dictionary<Object,Vector3> positions = new Dictionary<Object,Vector3>();
            internal readonly List<(Object a,Object b)> edges = new List<(Object,Object)>();
            internal int Overlaps(Dictionary<Object,Vector3> map)
            {
                var points = map.Values.ToArray();
                int count = 0;
                for (int i = 0; i < points.Length; i++)
                    for (int j = 0; j < i; j++)
                        if (Math.Abs(points[i].x - points[j].x) < 210 && Math.Abs(points[i].y - points[j].y) < 60) count++;
                return count;
            }
            internal int Crossings(Dictionary<Object,Vector3> map)
            {
                float Side(Vector3 a, Vector3 b, Vector3 c) => Vector3.Cross(b - a, c - a).z;
                int count = 0;
                for (int i = 0; i < edges.Count; i++)
                    for (int j = 0; j < i; j++)
                    {
                        var a = map[edges[i].a]; var b = map[edges[i].b];
                        var c = map[edges[j].a]; var d = map[edges[j].b];
                        if (Side(a,b,c) * Side(a,b,d) < 0 && Side(c,d,a) * Side(c,d,b) < 0) count++;
                    }
                return count;
            }
            internal void Apply()
            {
                if (!AssetDatabase.IsOpenForEdit(machine))
                    throw new InvalidOperationException(machine.name + " is not open for edit.");
                var states = machine.states;
                var children = machine.stateMachines;
                if (states.Length + children.Length != positions.Count ||
                    states.Any(s => !old.TryGetValue(s.state, out var p) || p != s.position) ||
                    children.Any(s => !old.TryGetValue(s.stateMachine, out var p) || p != s.position))
                    throw new InvalidOperationException("Graph changed. Preview again.");
                Undo.RegisterCompleteObjectUndo(machine, "Arrange state machine");
                for (int i = 0; i < states.Length; i++) states[i].position = positions[states[i].state];
                for (int i = 0; i < children.Length; i++) children[i].position = positions[children[i].stateMachine];
                machine.states = states;
                machine.stateMachines = children;
                machine.entryPosition = new Vector3(0,100);
                machine.anyStatePosition = new Vector3(0,0);
                machine.parentStateMachinePosition = new Vector3(0,200);
                machine.exitPosition = new Vector3(positions.Values.Select(v => v.x).DefaultIfEmpty(0).Max() + 300,100);
                EditorUtility.SetDirty(machine);
            }
            internal string summary;
        }

        internal static Plan Arrange(AnimatorStateMachine machine)
        {
            var plan = new Plan { machine = machine };
            foreach (var s in machine.states) plan.old[s.state] = s.position;
            foreach (var s in machine.stateMachines) plan.old[s.stateMachine] = s.position;
            machine.ForEachTransition(t =>
            {
                if (!t.transition) return;
                Object a = t.sourceState ? (Object)t.sourceState : t.sourceStateMachine;
                Object b = t.transition.destinationState ? (Object)t.transition.destinationState : t.transition.destinationStateMachine;
                if (a && b && a != b && plan.old.ContainsKey(a) && plan.old.ContainsKey(b)) plan.edges.Add((a,b));
            }, false);
            var queue = new Queue<(Object node,int depth)>();
            var rows = new Dictionary<int,int>();
            foreach (var start in plan.old.Keys.OrderByDescending(n => n == machine.defaultState))
            {
                queue.Enqueue((start,0));
                while (queue.Count > 0)
                {
                    var (n,depth) = queue.Dequeue();
                    if (plan.positions.ContainsKey(n)) continue;
                    rows.TryGetValue(depth, out int row);
                    plan.positions[n] = new Vector3(300 + depth * 300,100 + row * 110);
                    rows[depth] = row + 1;
                    foreach (var edge in plan.edges.Where(e => e.a == n)) queue.Enqueue((edge.b,depth+1));
                }
            }
            plan.summary = $"{machine.name}   {plan.old.Count} nodes   overlaps {plan.Overlaps(plan.old)} → {plan.Overlaps(plan.positions)}   crossings {plan.Crossings(plan.old)} → {plan.Crossings(plan.positions)}";
            return plan;
        }

        static void Diagram(Rect rect, Plan plan, Dictionary<Object,Vector3> points, string title)
        {
            if (Event.current.type != EventType.Repaint) return;
            EditorGUI.DrawRect(rect, new Color(.1f,.1f,.1f,.85f));
            GUI.Label(new Rect(rect.x+6,rect.y+2,rect.width-10,20),title,EditorStyles.whiteMiniLabel);
            if (points.Count == 0) return;
            var min = points.Values.Aggregate(Vector3.Min);
            var max = points.Values.Aggregate(Vector3.Max);
            Vector3 Pos(Object key)
            {
                var p = points[key];
                return new Vector3(rect.x + 14 + (rect.width-28)*Mathf.InverseLerp(min.x,max.x,p.x),
                    rect.y + 30 + (rect.height-44)*Mathf.InverseLerp(min.y,max.y,p.y));
            }
            Handles.BeginGUI();
            using (new Handles.DrawingScope(new Color(.7f,.75f,.85f,.7f)))
                foreach (var edge in plan.edges) Handles.DrawLine(Pos(edge.a), Pos(edge.b));
            Handles.EndGUI();
            foreach (var node in points.Keys)
            {
                if (!node) continue;
                var pos = Pos(node);
                EditorGUI.DrawRect(new Rect(pos.x-9,pos.y-4,18,8),node == plan.machine.defaultState ?
                    new Color(1,.62f,.15f) : new Color(.32f,.75f,.9f));
            }
        }

        void Clear() { plans.Clear(); moves.Clear(); message = ""; planIndex = 0; }
        void OnGUI()
        {
            EditorGUI.BeginChangeCheck();
            controller = (AnimatorController)EditorGUILayout.ObjectField("Controller", controller, typeof(AnimatorController), false);
            layout = GUILayout.Toolbar(layout ? 1 : 0, new[] { "Animation paths", "Graph layout" }) == 1;
            folder = (DefaultAsset)EditorGUILayout.ObjectField("Folder override", folder, typeof(DefaultAsset), false);
            if (!layout)
            {
                root = (Transform)EditorGUILayout.ObjectField("Animation root", root, typeof(Transform), true);
                auto = GUILayout.Toggle(auto, "Repair missing paths by unique transform name");
                if (!auto)
                {
                    from = EditorGUILayout.TextField("Replace prefix", from);
                    to = EditorGUILayout.TextField("With", to);
                }
                EditorGUILayout.HelpBox("This edits shared clips. Unresolved, read-only and conflicting bindings are skipped.", MessageType.Info);
            }
            if (EditorGUI.EndChangeCheck()) Clear();
            if (!controller && !folder) return;
            try
            {
                if (GUILayout.Button(folder ? "Preview folder" : "Preview controller"))
                {
                    Clear();
                    var controllers = folder ? FolderControllers(folder, layout) : new[] { controller };
                    if (layout)
                    {
                        if (!folder && !AssetDatabase.IsOpenForEdit(controller))
                            throw new InvalidOperationException(controller.name + " is not open for edit.");
                        var seen = new HashSet<AnimatorStateMachine>();
                        foreach (var ctrl in controllers)
                            foreach (var layer in ctrl.layers)
                                if (layer.stateMachine && layer.syncedLayerIndex < 0)
                                    layer.stateMachine.ForEachStateMachine(m =>
                                    {
                                        if (!seen.Add(m)) return;
                                        var plan = Arrange(m);
                                        plan.summary = ctrl.name + " / " + plan.summary;
                                        plans.Add(plan);
                                    });
                    }
                    else moves.AddRange(Scan(controllers.SelectMany(c => c.animationClips), root, from.Trim('/'), to.Trim('/'), auto));
                    message = layout ? $"{plans.Count} state machines" : $"{moves.Count(m => m.problem == null)} changes, {moves.Count(m => m.problem != null)} skipped";
                }
                GUILayout.Label(message);
                if (plans.Count > 0)
                {
                    planIndex = EditorGUILayout.Popup(planIndex,plans.Select(p => p.summary.Replace("/", "·")).ToArray());
                    var chosen = plans[planIndex];
                    var rect = GUILayoutUtility.GetRect(1,180,GUILayout.ExpandWidth(true));
                    rect.width = Mathf.Max(40, rect.width / 2 - 3);
                    Diagram(rect,chosen,chosen.old,"Current");
                    rect.x += rect.width + 6;
                    Diagram(rect,chosen,chosen.positions,"Proposed");
                    if (GUILayout.Button("Apply selected machine"))
                    {
                        chosen.Apply();
                        Clear();
                        return;
                    }
                    showPositions = EditorGUILayout.Foldout(showPositions, "Node positions");
                }
                scroll = EditorGUILayout.BeginScrollView(scroll);
                if (showPositions && plans.Count > 0)
                {
                    var plan = plans[planIndex];
                    GUILayout.Label(plan.summary, EditorStyles.boldLabel);
                    foreach (var item in plan.positions)
                        GUILayout.Label($"{item.Key.name}   {plan.old[item.Key]} → {item.Value}");
                }
                foreach (var m in moves)
                    GUILayout.Label($"{m.clip?.name} / {m.before.propertyName}   {m.before.path} → {m.after.path}   {m.problem}");
                EditorGUILayout.EndScrollView();
                if ((plans.Count > 0 || moves.Any(m => m.problem == null)) && GUILayout.Button(layout ? $"Apply all {plans.Count} machines" : "Apply preview"))
                {
                    if (layout) Common.UndoGroup.Run(() => plans.ForEach(p => p.Apply()));
                    else ApplyMoves(moves);
                    Clear();
                    message = "Applied. Use Undo to restore.";
                }
            }
            catch (Exception e) when (!(e is ExitGUIException)) { message = e.Message; }
        }
    }
}
