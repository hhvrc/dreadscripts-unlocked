// Reconstructed from: e19f263:unity/Assets/com.dreadscripts.unlocked.adoverhaul/Editor/ADOverhaul/DynamicsTable.cs
//
// NOTES
// Bulk editing of avatar dynamics. Local implementation without a one-to-one export mapping.
// previewClone and PreviewAvatar are declared here as a partial of ADOverhaul. The field is
// assigned in ADOverhaul.SceneView.cs. Neither name exists in either export.
// PreviewAvatar is set only when the simulation has one source root. With several roots the motion
// controls stay disabled and Tick stops playback.
// Row.Read stores float, integer, enum, bool, Vector3 and curve fields. It leaves out the parameter
// string, rootTransform, ignoreTransforms and colliders. The three PermissionFilter structs are stored
// field by field, because allowCollision, allowGrabbing and allowPosing read them when set to Other.
// Cell, restore and bulk edits go through ADOverhaul.CommitEdits, which sets configHasUpdated so that the
// running motion follows the stored value in Play Mode.
//
// Audit status: PARTIAL -- local feature with no body to diff. Neither ADOverhaul build contains its
// strings, previewClone, MinMaxSlider or SampleAnimation, or an EditorWindow besides ADOverhaulWindow
// and FloatingActionWindow. All eleven Columns are float fields on VRCPhysBoneBase. The filter
// structs were checked in the decompiled VRC.Dynamics source.
// Restore resolves every row before writing and rejects missing or duplicate targets, and UndoGroup
// reverts a write that throws. tests/Dynamics/DynamicsPlayProbe.cs and tests/ControllerDefaultsSmoke.cs
// cover capture, Restore, Undo, scene reload, playback isolation and ghosts. tests/COVERAGE.md records
// earlier passes. Neither was run in this pass. The table cells, bulk edit, sorting, negative speed
// and saved loop ranges have no test.

using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Bone = VRC.SDK3.Dynamics.PhysBone.Components.VRCPhysBone;

namespace DreadScripts.ADOverhaul
{
    internal sealed partial class ADOverhaul
    {
        private static Transform previewClone;
        internal static Transform PreviewAvatar => isTesting && testRoot && previewClone &&
            previewClone.IsChildOf(testRoot.transform) ? previewClone : null;
    }

    internal sealed class DynamicsTable : EditorWindow
    {
        [Serializable] internal class Value
        {
            public string path;
            public SerializedPropertyType type;
            public float number;
            public int integer;
            public Vector3 vector;
            public AnimationCurve curve;
            internal static Value Read(SerializedProperty p)
            {
                var v = new Value { path = p.propertyPath, type = p.propertyType };
                switch (p.propertyType)
                {
                    case SerializedPropertyType.Float: v.number = p.floatValue; break;
                    case SerializedPropertyType.Integer:
                    case SerializedPropertyType.Enum: v.integer = p.intValue; break;
                    case SerializedPropertyType.Boolean: v.integer = p.boolValue ? 1 : 0; break;
                    case SerializedPropertyType.Vector3: v.vector = p.vector3Value; break;
                    case SerializedPropertyType.AnimationCurve: v.curve = p.animationCurveValue; break;
                    default: return null;
                }
                return v;
            }
            internal void Write(SerializedObject so)
            {
                var p = so.FindProperty(path);
                if (p == null || p.propertyType != type) throw new InvalidOperationException("Settings changed. Capture again.");
                switch (type)
                {
                    case SerializedPropertyType.Float: p.floatValue = number; break;
                    case SerializedPropertyType.Integer:
                    case SerializedPropertyType.Enum: p.intValue = integer; break;
                    case SerializedPropertyType.Boolean: p.boolValue = integer != 0; break;
                    case SerializedPropertyType.Vector3: p.vector3Value = vector; break;
                    case SerializedPropertyType.AnimationCurve: p.animationCurveValue = curve; break;
                }
            }
        }

        [Serializable] internal class Row
        {
            public string scene;
            public string path;
            public int component;
            public List<Value> values = new List<Value>();
            internal static string PathOf(Transform t)
            {
                var parts = new Stack<string>();
                for (; t; t = t.parent) parts.Push(t.GetSiblingIndex() + "-" + Uri.EscapeDataString(t.name));
                return string.Join("/", parts);
            }
            internal static Row Read(Bone b)
            {
                var row = new Row { scene = b.gameObject.scene.path, path = PathOf(b.transform), component = Array.IndexOf(b.GetComponents<Bone>(), b) };
                using var so = new SerializedObject(b);
                var field = so.GetIterator();
                for (bool enter = true; field.Next(enter); enter = false)
                {
                    var member = b.GetType().GetField(field.name);
                    if (field.name.StartsWith("m_") || !field.editable || member == null) continue;
                    if (member.FieldType.Name == "PermissionFilter")
                    {
                        using var child = field.Copy();
                        using var end = field.GetEndProperty();
                        while (child.Next(true) && !SerializedProperty.EqualContents(child, end))
                            if (Value.Read(child) is Value nested) row.values.Add(nested);
                        continue;
                    }
                    var value = Value.Read(field);
                    if (value != null) row.values.Add(value);
                }
                return row;
            }
            internal Bone Resolve()
            {
                Scene s = SceneManager.GetSceneByPath(scene);
                if (!s.IsValid() || !s.isLoaded || string.IsNullOrEmpty(scene)) return null;
                var t = s.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<Bone>(true))
                    .Where(b => PathOf(b.transform) == path).ToArray();
                return component >= 0 && component < t.Length ? t[component] : null;
            }
            internal void Apply(Bone b)
            {
                using var so = new SerializedObject(b);
                foreach (var v in values) v.Write(so);
                ADOverhaul.CommitEdits(so);
            }
        }

        [Serializable] internal class Snapshot { public List<Row> rows = new List<Row>(); }
        const string Key = "DreadScripts.DynamicsTable.PlaySnapshot";
        [SerializeField] GameObject avatar;
        [SerializeField] AnimationClip clip;
        [SerializeField] float start, end, speed = 1;
        float time, bulk;
        string filter = "", status = "", sort = "";
        bool descending, playing;
        double last;
        int column;
        Vector2 scroll;
        readonly Dictionary<Bone, Row> baseline = new Dictionary<Bone, Row>();
        readonly HashSet<Bone> checkedBones = new HashSet<Bone>();
        readonly List<(Vector3,Vector3)> ghost = new List<(Vector3,Vector3)>();
        static readonly string[] Columns = { "pull","spring","stiffness","gravity","gravityFalloff","immobile","radius","maxAngleX","maxStretch","maxSquish","stretchMotion" };

        [MenuItem("DreadTools/PhysBone table and motion")]
        static void Open()
        {
            var w = GetWindow<DynamicsTable>("PhysBone table");
            if (Selection.activeGameObject) { w.avatar = Selection.activeGameObject.transform.root.gameObject; w.Refresh(); }
        }
        void OnEnable() { SceneView.duringSceneGui += DrawGhost; EditorApplication.update += Tick; }
        void OnDisable() { SceneView.duringSceneGui -= DrawGhost; EditorApplication.update -= Tick; playing = false; ghost.Clear(); }
        void DrawGhost(SceneView view)
        {
            if (!ADOverhaul.PreviewAvatar) return;
            using (new Handles.DrawingScope(new Color(.25f,.85f,1,.6f)))
                foreach (var line in ghost) Handles.DrawLine(line.Item1,line.Item2);
        }
        void Refresh()
        {
            baseline.Clear();
            checkedBones.Clear();
            if (avatar) foreach (var bone in avatar.GetComponentsInChildren<Bone>(true)) baseline.Add(bone, Row.Read(bone));
        }
        internal static float Loop(float current, float delta, float a, float b) => b <= a ? a : a + Mathf.Repeat(current + delta - a, b - a);
        void Tick()
        {
            if (!ADOverhaul.PreviewAvatar && ghost.Count > 0) ghost.Clear();
            if (!playing) return;
            var target = ADOverhaul.PreviewAvatar;
            if (!target || !clip || Application.isPlaying) { playing = false; return; }
            double now = EditorApplication.timeSinceStartup;
            time = Loop(time, (float)(now - last) * speed, start, end);
            last = now;
            clip.SampleAnimation(target.gameObject, time);
            SceneView.RepaintAll();
            Repaint();
        }
        internal static string LoopKey(AnimationClip motion)
        {
            return AssetDatabase.TryGetGUIDAndLocalFileIdentifier(motion, out var guid, out long id)
                ? Key + ".Loop." + guid + "." + id : null;
        }
        void CaptureGhost()
        {
            ghost.Clear();
            var root = ADOverhaul.PreviewAvatar;
            if (!root) return;
            foreach (var t in root.GetComponentsInChildren<Transform>())
                if (t != root) ghost.Add((t.parent.position,t.position));
            SceneView.RepaintAll();
        }
        void Motion()
        {
            using (new EditorGUI.DisabledScope(Application.isPlaying))
            {
                if (GUILayout.Button(ADOverhaul.isTesting ? "Stop simulation" : "Simulate selected root"))
                {
                    playing = false;
                    ghost.Clear();
                    if (!ADOverhaul.isTesting) Selection.objects = new UnityEngine.Object[] { avatar };
                    ADOverhaul.ToggleTestMode();
                }
                EditorGUI.BeginChangeCheck();
                clip = (AnimationClip)EditorGUILayout.ObjectField("Motion clip", clip, typeof(AnimationClip), false);
                if (EditorGUI.EndChangeCheck()) { playing = false; time = start = 0; end = clip ? clip.length : 0; }
                if (!clip) return;
                var key = LoopKey(clip);
                EditorGUILayout.MinMaxSlider($"Loop {start:F2} – {end:F2} s", ref start, ref end, 0, clip.length);
                using (new GUILayout.HorizontalScope())
                using (new EditorGUI.DisabledScope(key == null))
                {
                    if (GUILayout.Button("Save range"))
                    {
                        EditorPrefs.SetFloat(key + ".A",start);
                        EditorPrefs.SetFloat(key + ".B",end);
                    }
                    if (GUILayout.Button("Recall range"))
                    {
                        start = Mathf.Clamp(EditorPrefs.GetFloat(key + ".A",0),0,clip.length);
                        end = Mathf.Clamp(EditorPrefs.GetFloat(key + ".B",clip.length),start,clip.length);
                        time = start;
                    }
                }
                speed = EditorGUILayout.Slider("Speed", speed, -2, 2);
                using (new EditorGUI.DisabledScope(!ADOverhaul.PreviewAvatar))
                {
                    using (new GUILayout.HorizontalScope())
                    {
                        if (GUILayout.Button(playing ? "Pause" : "Loop")) { playing = !playing; last = EditorApplication.timeSinceStartup; }
                        if (GUILayout.Button("Capture ghost")) CaptureGhost();
                        if (GUILayout.Button("Clear ghost")) { ghost.Clear(); SceneView.RepaintAll(); }
                    }
                    EditorGUI.BeginChangeCheck();
                    time = EditorGUILayout.Slider("Time",time,0,clip.length);
                    if (EditorGUI.EndChangeCheck()) { playing = false; clip.SampleAnimation(ADOverhaul.PreviewAvatar.gameObject,time); }
                }
            }
        }

        internal static int Restore(string data)
        {
            var rows = JsonUtility.FromJson<Snapshot>(data).rows;
            var bones = rows.Select(r => r.Resolve()).ToArray();
            if (rows.Count == 0 || bones.Any(b => !b) || bones.Distinct().Count() != rows.Count)
                throw new InvalidOperationException("Open the original saved scene with the same hierarchy before applying.");
            Common.UndoGroup.Run(() =>
            {
                for (int i = 0; i < rows.Count; i++) rows[i].Apply(bones[i]);
            });
            return rows.Count;
        }

        void OnGUI()
        {
            EditorGUI.BeginChangeCheck();
            avatar = (GameObject)EditorGUILayout.ObjectField("Avatar root", avatar, typeof(GameObject), true);
            if (EditorGUI.EndChangeCheck()) Refresh();
            if (!string.IsNullOrEmpty(status)) EditorGUILayout.HelpBox(status, MessageType.Info);
            var pending = SessionState.GetString(Key,"");
            if (pending != "" && !Application.isPlaying)
            {
                using (new GUILayout.HorizontalScope())
                {
                    if (GUILayout.Button("Apply captured Play Mode values") && EditorUtility.DisplayDialog("Restore dynamics",
                        "Apply captured settings to the matching scene components? This replaces current values.", "Apply", "Cancel"))
                    {
                        try { status = "Applied to " + Restore(pending) + " PhysBones"; SessionState.EraseString(Key); }
                        catch (Exception e) { status = e.Message; }
                    }
                    if (GUILayout.Button("Discard capture")) SessionState.EraseString(Key);
                }
            }
            if (!avatar) return;
            if (baseline.Count == 0 || baseline.Keys.Any(b => !b)) Refresh();
            if (ADOverhaul.isTesting) EditorGUILayout.HelpBox("The table edits the selected root. Motion playback affects the simulation clone only.", MessageType.Info);
            Motion();
            filter = EditorGUILayout.TextField(filter, EditorStyles.toolbarSearchField);
            var rows = baseline.Keys.Where(b => Row.PathOf(b.transform).IndexOf(filter,StringComparison.OrdinalIgnoreCase) >= 0).ToArray();
            float Numeric(Bone b) { using var so = new SerializedObject(b); return so.FindProperty(sort)?.floatValue ?? 0; }
            rows = sort == "" ? rows.OrderBy(b => b.name).ToArray() : rows.OrderBy(Numeric).ToArray();
            if (descending) Array.Reverse(rows);
            using (new GUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Check visible")) checkedBones.UnionWith(rows);
                if (GUILayout.Button("Clear")) checkedBones.Clear();
                if (GUILayout.Button("New baseline")) Refresh();
                if (Application.isPlaying && GUILayout.Button("Capture checked"))
                {
                    var selected = rows.Where(checkedBones.Contains).ToArray();
                    if (selected.Length == 0 || selected.Any(b => string.IsNullOrEmpty(b.gameObject.scene.path))) status = "Check components in a saved scene.";
                    else
                    {
                        SessionState.SetString(Key,JsonUtility.ToJson(new Snapshot { rows = selected.Select(Row.Read).ToList() }));
                        status = $"Captured {selected.Length}. Exit Play Mode to apply.";
                    }
                }
            }
            using (new GUILayout.HorizontalScope())
            {
                column = EditorGUILayout.Popup(column, Columns);
                bulk = EditorGUILayout.FloatField(bulk);
                if (GUILayout.Button("Set checked visible"))
                    foreach (var b in rows.Where(checkedBones.Contains))
                    {
                        using var so = new SerializedObject(b);
                        var p = so.FindProperty(Columns[column]);
                        if (p == null || p.propertyType != SerializedPropertyType.Float) continue;
                        p.floatValue = bulk;
                        ADOverhaul.CommitEdits(so);
                    }
            }
            void Header(string field, int width)
            {
                if (GUILayout.Button(field == "" ? "PhysBone" : field, EditorStyles.toolbarButton, GUILayout.Width(width)))
                { descending = sort == field && !descending; sort = field; }
            }
            scroll = EditorGUILayout.BeginScrollView(scroll);
            using (new GUILayout.HorizontalScope())
            {
                Header("", 185);
                foreach (var field in Columns) Header(field, 104);
            }
            foreach (var b in rows)
            {
                using var so = new SerializedObject(b);
                using var line = new GUILayout.HorizontalScope();
                if (GUILayout.Toggle(checkedBones.Contains(b), new GUIContent(b.name,Row.PathOf(b.transform)), GUILayout.Width(185))) checkedBones.Add(b);
                else checkedBones.Remove(b);
                foreach (var field in Columns)
                {
                    var p = so.FindProperty(field);
                    var saved = baseline[b].values.Find(v => v.path == field);
                    if (p == null || saved == null || p.propertyType != SerializedPropertyType.Float) { GUILayout.Space(108); continue; }
                    bool changed = saved.number != p.floatValue;
                    var previous = GUI.backgroundColor;
                    if (changed) GUI.backgroundColor = Color.yellow;
                    EditorGUILayout.PropertyField(p,GUIContent.none,GUILayout.Width(75));
                    GUI.backgroundColor = previous;
                    using (new EditorGUI.DisabledScope(!changed))
                        if (GUILayout.Button(new GUIContent("↶", "Restore " + saved.number),GUILayout.Width(25))) saved.Write(so);
                }
                ADOverhaul.CommitEdits(so);
            }
            EditorGUILayout.EndScrollView();
        }
    }
}
