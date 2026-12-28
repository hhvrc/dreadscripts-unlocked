// Reconstructed from: reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/ControllerEditor.cs
//
//   RefreshComponentTypes -> BindingTypes, line 11565
//   GetShaderPropertyNames -> dissolved into DiscoverBindings, line 11574
//   StripMaterialPrefix -> NOT PORTED, line 11600 -- no caller in the export
//   GetAnimatablePropertyNames -> DiscoverBindings, line 11606
//   HasAnimatableProperties -> NOT PORTED, line 11633 -- reads a cache the port does not keep
//   AddBindingContextMenuItems -> AddBindingCommands, line 14660
//   ModifyCurveBinding -> MoveBinding, line 14795
//
// Line numbers are relative to the decompiled snapshot at the time of the port;
// the member names are the durable reference.
//
// NOTES
// Clip binding inspection and repair. The mapped members are redesigns, not transcriptions. The rest
// of the file is local and was added in dbfdbf6.
// The window itself has no export counterpart: the export declares no "Animation Properties" menu
// item and no EditorWindow for curve bindings. Edit, Open, OnGUI, BeginEdit, ResolveNode,
// DrawShaderNames, CanEdit, BindingKey, MoveSelection, MergeKeys, Bindings and DuplicatesAgree are
// local. TargetBindings and MatchesPickerEntry are helpers of the commands compared below.
// 1. AddBindingCommands covers AddBindingContextMenuItems (export line 14665). Kept: the two labels
//    "Set Property Name" and "Set Type", the picker titles, the bold label with link cursor, the
//    type entry's name, tooltip and icon fallback, and Set Property Name being disabled for mixed
//    types. Changed: the separator is added only to a non-empty menu; both items also need one
//    writable clip; property names come from the bindings Unity reports for the animated objects,
//    intersected across the selection, instead of from a cached per-type list plus every shader on
//    the node; type choices are the types common to the selection instead of the first row's
//    components; a type change prefers the same property name, then the m_IsActive and m_Enabled
//    pair, then the first, where the export has no m_IsActive and m_Enabled step; the destination
//    keeps the source's object-reference and discrete flags, which the export drops by building a
//    bare EditorCurveBinding; and the whole selection moves or none of it does.
// 2. MoveBinding covers ModifyCurveBinding (export line 14800). Kept: the same-binding no-op, the
//    merge warning text behind aw_warnPropertyMerge, and source keys winning ties at equal times.
//    Changed: it returns whether it moved anything and refuses a missing source, mixed curve kinds,
//    an occupied destination when merge is false, more than one destination row, and duplicate
//    source rows that disagree; it registers a complete-object undo named "Move animation property"
//    instead of RecordObject "[CE] Modify Binding"; merged keys are ordered by time; a merged float
//    curve keeps the source curve's wrap modes instead of starting from a new AnimationCurve; the
//    destination is written before the source is cleared; and the clip is marked dirty.
// 3. DiscoverBindings covers GetAnimatablePropertyNames (export line 11611) and, with
//    TargetBindings, GetShaderPropertyNames (export line 11579). Kept: GameObject yields m_IsActive
//    and Behaviour yields m_Enabled. Changed: the probe object lives in a throwaway preview scene
//    instead of the shared preview root, nothing is cached, and shader properties are read from the
//    node's own materials instead of a new Material per shader. Both versions ask
//    AnimationUtility.GetAnimatableBindings. The export asks about a blank object, the port about the
//    animated object. Unity's native code (2022.3.22f1, disassembled) reads blend shapes from
//    the renderer's mesh and material properties from its materials, so a blank object has neither. The
//    port therefore also offers the object's own blend shapes, which the export never lists.
// 4. BindingTypes covers RefreshComponentTypes, used when a row's object cannot be found. Kept:
//    concrete non-generic components plus GameObject, ordered by name. Changed: types come from
//    TypeCache, and obsolete types and UnityEditor assemblies are left out. The export hides types
//    already known to have no animatable properties (14715, 14720). Here such a type is listed and
//    choosing it logs a warning, where the export logs "has no animatable properties" (14727).
// 5. MatchesPickerEntry keeps the case-insensitive substring search of both pickers (6129, 6158). The
//    type search still matches the short name, and a query with a dot also searches the full name.
// The row drag in export AnimationWindowHierarchyNodeGUIPrefix (line 14595) reaches MoveBinding
// through HandleBindingDrop in HarmonyPatchManager.Graph.cs, which is outside this file.
//
// DuplicatesAgree works on a clone. If clearing one row does not expose an equal row, it returns false
// and MoveBinding changes nothing, so a wrong guess about duplicate rows refuses the move and
// loses no keys. Unity's AnimationWindowUtility.RenameCurvePath moves rows with the same calls.
//
// Audit status: VERIFIED -- on 2026-12-28 the mapped members were compared again with export lines
// 11569-11648 and 14665-14835, and no regression was found. The rest of the file is local code
// with no export text to diff. No test reaches DuplicatesAgree. Not run in Unity.

using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEngine;

namespace DreadScripts.ControllerEditor
{
    internal sealed class ClipBindingEditor : EditorWindow
    {
        [SerializeField] private AnimationClip clip;
        [SerializeField] private Transform root;
        private Vector2 scroll;
        private EditorCurveBinding? editing;
        private string path, property, filter = "";
        private EditorCurveBinding? destination;

        private bool inline;
        private Rect? sourceAnchor;

        internal static void Edit(AnimationClip asset, EditorCurveBinding binding, GameObject avatar, GameObject target = null,
            Rect? anchor = null)
        {
            if (!asset) return;
            var window = anchor.HasValue ? CreateInstance<ClipBindingEditor>() : GetWindow<ClipBindingEditor>("Animation Properties");
            window.inline = anchor.HasValue;
            window.sourceAnchor = anchor;
            window.clip = asset;
            window.root = avatar ? avatar.transform : null;
            window.filter = "";
            window.scroll = Vector2.zero;
            window.BeginEdit(binding, target && avatar
                ? AnimationUtility.CalculateTransformPath(target.transform, avatar.transform) : binding.path);
            if (anchor.HasValue) window.ShowAsDropDown(anchor.Value, PickerSize);
            window.Repaint();
        }

        [MenuItem("DreadTools/Controller Editor/Animation Properties")]
        private static void Open()
        {
            var window = GetWindow<ClipBindingEditor>("Animation Properties");
            var selected = Selection.activeObject;
            window.clip = selected as AnimationClip ?? (selected as UnityEditor.Animations.AnimatorState)?.motion as AnimationClip
                ?? Resources.FindObjectsOfTypeAll<AnimationWindow>().FirstOrDefault()?.animationClip;
            if (Selection.activeTransform) window.root = Selection.activeTransform;
            window.editing = null;
        }

        private static readonly Vector2 PickerSize = new(410, 238);

        private void BeginEdit(EditorCurveBinding binding, string newPath = null)
        {
            destination = null;
            editing = binding;
            path = newPath ?? binding.path;
            property = binding.propertyName;
        }

        private static Transform ResolveNode(Transform root, string path) =>
            !root || string.IsNullOrEmpty(path) ? root : root.Find(path);

        private void OnGUI()
        {
            EditorUtils.KeepOnSourceDisplay(this, ref sourceAnchor);
            using (new EditorGUI.DisabledScope(inline))
            {
                EditorGUI.BeginChangeCheck();
                clip = (AnimationClip)EditorGUILayout.ObjectField("Clip", clip, typeof(AnimationClip), false);
                if (EditorGUI.EndChangeCheck()) editing = null;
            }
            root = (Transform)EditorGUILayout.ObjectField("Avatar root", root, typeof(Transform), true);
            if (!clip) return;
            var s = EditorSettings.Instance;
            if (!inline) filter = EditorGUILayout.TextField(filter, EditorStyles.toolbarSearchField);
            bool editable = s.aw_active && s.aw_enablePropertyEditing && CanEdit(clip);
            if (!editable) EditorGUILayout.HelpBox("Enable Animation property editing and select a writable standalone or controller-embedded clip.", MessageType.Info);
            scroll = EditorGUILayout.BeginScrollView(scroll);
            foreach (var binding in Bindings(clip))
            {
                if (inline && (!editing.HasValue || !editing.Value.Equals(binding))) continue;
                var label = $"{binding.path}  /  {binding.type?.Name}  /  {binding.propertyName}";
                if (label.IndexOf(filter, StringComparison.OrdinalIgnoreCase) < 0) continue;
                using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                using (new EditorGUI.DisabledScope(!editable))
                {
                    var row = EditorGUILayout.GetControlRect(false, EditorGUIUtility.singleLineHeight);
                    var e = Event.current;
                    if (editable && row.Contains(e.mousePosition))
                    {
                        if (e.type == EventType.ContextClick)
                        {
                            var menu = new GenericMenu();
                            menu.AddItem(new GUIContent("Edit Property"), false, () =>
                            {
                                BeginEdit(binding);
                                Repaint();
                            });
                            menu.AddItem(new GUIContent("Copy Path"), false, () => EditorGUIUtility.systemCopyBuffer = binding.path);
                            menu.ShowAsContext();
                            e.Use();
                        }
                        if (root && s.aw_enableGameObjectDND && (e.type == EventType.DragUpdated || e.type == EventType.DragPerform)
                            && DragAndDrop.objectReferences.FirstOrDefault() is GameObject go && go.transform.IsChildOf(root))
                        {
                            DragAndDrop.visualMode = DragAndDropVisualMode.Link;
                            if (e.type == EventType.DragPerform)
                            {
                                DragAndDrop.AcceptDrag();
                                BeginEdit(binding, AnimationUtility.CalculateTransformPath(go.transform, root));
                            }
                            e.Use();
                        }
                    }
                    if (GUI.Button(row, label, EditorStyles.miniButton))
                    {
                        BeginEdit(binding);
                    }
                    if (!editing.HasValue || !editing.Value.Equals(binding)) continue;
                    path = EditorGUILayout.TextField("Path", path);
                    if (root && s.aw_enableGameObjectDND)
                    {
                        var target = (Transform)EditorGUILayout.ObjectField("Retarget to", null, typeof(Transform), true);
                        if (target && target.IsChildOf(root)) path = AnimationUtility.CalculateTransformPath(target, root);
                    }
                    property = EditorGUILayout.TextField("Property", property);
                    var node = ResolveNode(root, path);
                    var componentType = (destination ?? binding).type;
                    if (node && GUILayout.Button($"Choose property ({componentType?.Name})"))
                    {
                        var menu = new GenericMenu();
                        foreach (var candidate in AnimationUtility.GetAnimatableBindings(node.gameObject, root.gameObject)
                            .Where(c => c.isPPtrCurve == binding.isPPtrCurve))
                        {
                            menu.AddItem(new GUIContent($"{candidate.type.Name}/{candidate.propertyName}"), false, () =>
                            {
                                destination = candidate;
                                property = candidate.propertyName;
                                Repaint();
                            });
                        }
                        menu.ShowAsContext();
                    }
                    if (node && typeof(Renderer).IsAssignableFrom(componentType))
                        DrawShaderNames(node, componentType);
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        if (GUILayout.Button("Cancel"))
                        {
                            editing = null;
                            if (inline) Close();
                        }
                        if (!GUILayout.Button("Apply") || string.IsNullOrWhiteSpace(property)) continue;
                        var next = destination ?? binding;
                        next.path = path;
                        next.propertyName = property;
                        if (MoveBinding(clip, binding, next, true))
                        {
                            editing = null;
                            if (inline) Close();
                        }
                        else ShowNotification(new GUIContent("Missing source, conflicting duplicates"));
                    }
                }
            }
            EditorGUILayout.EndScrollView();
        }

        private void DrawShaderNames(Transform node, Type type)
        {
            if (!node || !(node.GetComponent(type) is Renderer renderer)) return;
            foreach (var material in renderer.sharedMaterials)
            {
                if (!material || !material.shader) continue;
                var shader = material.shader;
                string name = property.Split('.').Skip(1).FirstOrDefault();
                if (string.IsNullOrEmpty(name)) continue;
                int index = shader.FindPropertyIndex(name);
                if (index >= 0)
                    EditorGUILayout.LabelField(material.name, shader.GetPropertyDescription(index));
            }
        }

        internal static bool CanEdit(AnimationClip asset, bool pathRepair = false)
        {
            if (!asset || (asset.hideFlags & HideFlags.NotEditable) != 0) return false;
            if (!EditorUtility.IsPersistent(asset)) return true;
            var path = AssetDatabase.GetAssetPath(asset);
            if (string.IsNullOrEmpty(path) || !AssetDatabase.IsOpenForEdit(asset)) return false;
            // Batch repair also supports writable clips embedded in other native assets.
            if (pathRepair) return !(AssetImporter.GetAtPath(path) is ModelImporter);
            // Hidden clips can report IsSubAsset == false. Check the owning asset instead.
            return AssetDatabase.IsMainAsset(asset) ||
                AssetDatabase.GetMainAssetTypeAtPath(path) == typeof(UnityEditor.Animations.AnimatorController);
        }

        internal static void AddBindingCommands(GenericMenu menu,
            (AnimationClip clip, EditorCurveBinding binding, GameObject root)[] rows, Rect pickerRect, Rect click)
        {
            var first = rows[0];
            var sources = rows.Select(row => row.binding).Distinct().ToArray();
            bool editable = rows.All(row => row.clip == first.clip) && CanEdit(first.clip);
            var names = new GUIContent("Set Property Name");
            var types = new GUIContent("Set Type");
            if (menu.GetItemCount() > 0) menu.AddSeparator("");
            if (editable && sources.All(b => b.type == first.binding.type))
                menu.AddItem(names, false, () => Pick(false));
            else menu.AddDisabledItem(names);
            if (editable) menu.AddItem(types, false, () => Pick(true));
            else menu.AddDisabledItem(types);

            void Pick(bool changeType)
            {
                if (!CanEdit(first.clip)) return;
                var nodes = sources.Select(b => !first.root ? null : ResolveNode(first.root.transform, b.path)).ToArray();
                var choices = sources.Select((b, i) =>
                {
                    if (!nodes[i]) return null;
                    var available = TargetBindings(nodes[i], first.root, b, changeType);
                    // The hierarchy path can resolve even after the animated component was removed.
                    if (!changeType && !available.Any(c => c.type == b.type)) return null;
                    return available.Append(b).Where(c => c.type != null && c.isPPtrCurve == b.isPPtrCurve).ToArray();
                }).ToArray();
                var types = changeType ? BindingTypes(choices) : Array.Empty<Type>();
                if (!changeType) FillMissing(first.binding.type);
                var labels = changeType ? types.Select(t => t.FullName).ToArray() :
                    choices.Select(options => options.Where(b => b.type == first.binding.type).Select(b => b.propertyName))
                        .Aggregate((left, right) => left.Intersect(right)).Distinct().OrderBy(name => name).ToArray();

                void FillMissing(Type selected)
                {
                    if (choices.All(c => c != null)) return;
                    var discovered = DiscoverBindings(selected).Concat(Bindings(first.clip).Where(b => b.type == selected)).ToArray();
                    for (int i = 0; i < choices.Length; i++)
                    {
                        if (choices[i] != null) continue;
                        var source = sources[i];
                        choices[i] = discovered.Append(source)
                            .Where(b => b.type == selected && b.isPPtrCurve == source.isPPtrCurve)
                            .Select(b => { b.path = source.path; return b; }).Distinct().ToArray();
                    }
                }
                if (labels.Length == 0)
                {
                    Debug.LogWarning("The selected animation curves have no compatible destinations in common.");
                    return;
                }
                var popup = new SearchablePickerPopup<string>(changeType ? "Type" : "Property Name", labels,
                    entry =>
                    {
                        if (entry.content == null)
                        {
                            var content = new GUIContent(entry.value);
                            if (changeType)
                            {
                                var type = types[entry.index];
                                content.text = type.Name;
                                content.tooltip = type.AssemblyQualifiedName;
                                content.image = EditorGUIUtility.ObjectContent(null, type).image ??
                                    EditorGUIUtility.ObjectContent(null, typeof(MonoBehaviour)).image;
                            }
                            entry.content = content;
                        }
                        GUILayout.Label(entry.content, EditorStyles.boldLabel, GUILayout.Height(EditorGUIUtility.singleLineHeight));
                        Common.SharedEditorUtils.AddLinkCursor();
                    }, (index, label) =>
                    {
                        if (!CanEdit(first.clip)) return;
                        if (changeType) FillMissing(types[index]);
                        if (choices.Any(c => c.Length == 0))
                        {
                            Debug.LogWarning("This type has no compatible animatable properties.");
                            return;
                        }
                        var destinations = sources.Select((source, i) => choices[i]
                            .Where(b => changeType ? b.type == types[index] :
                                b.type == source.type && b.propertyName == label)
                            .OrderByDescending(b => b.propertyName == source.propertyName)
                            .ThenByDescending(b => source.propertyName == "m_IsActive" && b.propertyName == "m_Enabled" ||
                                                   source.propertyName == "m_Enabled" && b.propertyName == "m_IsActive")
                            .First()).ToArray();
                        if (!MoveSelection(first.clip, sources, destinations))
                            Debug.LogWarning("The animation selection changed or the destinations conflict. No curves were moved.");
                    });
                popup.EnableSearch((label, query) => MatchesPickerEntry(label, query, changeType));
                popup.ShowAtScreenRect(pickerRect, click);
            }
        }

        internal static EditorCurveBinding[] TargetBindings(Transform node, GameObject root, EditorCurveBinding source, bool changeType)
        {
            var available = AnimationUtility.GetAnimatableBindings(node.gameObject, root);
            if (changeType || source.isPPtrCurve || !typeof(Renderer).IsAssignableFrom(source.type)) return available;
            // Unity may expose only the first material. Query other shaders on an isolated renderer.
            var materials = node.GetComponents<Renderer>().SelectMany(r => r.sharedMaterials)
                .Where(m => m && m.shader).GroupBy(m => m.shader).Select(group => group.First()).ToArray();
            if (materials.Length < 2) return available;
            var extra = materials.SelectMany(material => DiscoverBindings(typeof(MeshRenderer), material))
                .Where(b => b.propertyName.StartsWith("material.", StringComparison.Ordinal))
                .Select(b => { b.path = source.path; b.type = source.type; return b; });
            return available.Concat(extra).Distinct().ToArray();
        }

        internal static bool MatchesPickerEntry(string label, string query, bool changeType)
        {
            // Match visible type names by default, while still allowing a qualified lookup.
            int start = changeType && !query.Contains(".") ? Math.Max(label.LastIndexOf('.'), label.LastIndexOf('+')) + 1 : 0;
            return label.IndexOf(query, start, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        internal static Type[] BindingTypes(EditorCurveBinding[][] choices)
        {
            var resolved = choices.Where(c => c != null).Select(c => c.Select(b => b.type)).ToArray();
            var types = resolved.Length > 0 ? resolved.Aggregate((a, b) => a.Intersect(b)) :
                TypeCache.GetTypesDerivedFrom<Component>().Where(t => !t.IsAbstract && !t.ContainsGenericParameters &&
                    !t.Assembly.GetName().Name.StartsWith("UnityEditor", StringComparison.Ordinal) &&
                    !Attribute.IsDefined(t, typeof(ObsoleteAttribute))).Append(typeof(GameObject));
            return types.Distinct().OrderBy(t => t.Name).ThenBy(t => t.FullName).ToArray();
        }

        // Resolve only the requested type. Never attach a probe component to the selected avatar.
        internal static EditorCurveBinding[] DiscoverBindings(Type type, Material material = null)
        {
            if (type == typeof(GameObject))
                return new[] { EditorCurveBinding.FloatCurve("", type, "m_IsActive") };
            if (type == typeof(Behaviour))
                return new[] { EditorCurveBinding.FloatCurve("", type, "m_Enabled") };
            if (type == null || type.IsAbstract || type.ContainsGenericParameters || !typeof(Component).IsAssignableFrom(type))
                return Array.Empty<EditorCurveBinding>();
            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                var probe = EditorUtility.CreateGameObjectWithHideFlags("Animation binding probe", HideFlags.HideAndDontSave);
                SceneManager.MoveGameObjectToScene(probe, scene);
                probe.SetActive(false);
                if (!probe.GetComponent(type) && !probe.AddComponent(type)) return Array.Empty<EditorCurveBinding>();
                if (material) probe.GetComponent<MeshRenderer>().sharedMaterial = material;
                return AnimationUtility.GetAnimatableBindings(probe, probe).Where(b => b.type == type)
                    .OrderBy(b => b.propertyName).ToArray();
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        // The picker and a recorded curve can disagree on discrete flags for the
        // same property. Never overwrite a differently flagged destination silently.
        internal static (string path, Type type, string property) BindingKey(EditorCurveBinding binding) =>
            (binding.path, binding.type, binding.propertyName);

        internal static bool MoveSelection(AnimationClip asset, EditorCurveBinding[] sources, EditorCurveBinding[] destinations)
        {
            if (!CanEdit(asset) || sources.Length == 0 || sources.Length != destinations.Length ||
                sources.Select(BindingKey).Distinct().Count() != sources.Length ||
                destinations.Select(BindingKey).Distinct().Count() != destinations.Length) return false;
            var existing = Bindings(asset);
            for (int i = 0; i < sources.Length; i++)
            {
                if (existing.Count(b => b.Equals(sources[i])) != 1 ||
                    sources[i].isPPtrCurve != destinations[i].isPPtrCurve ||
                    (BindingKey(sources[i]) != BindingKey(destinations[i]) && sources.Any(b => BindingKey(b) == BindingKey(destinations[i])))) return false;
            }
            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            try
            {
                for (int i = 0; i < sources.Length; i++)
                    if (!MoveBinding(asset, sources[i], destinations[i], true))
                    {
                        Undo.RevertAllDownToGroup(group);
                        return false;
                    }
                Undo.CollapseUndoOperations(group);
                return true;
            }
            catch
            {
                Undo.RevertAllDownToGroup(group);
                throw;
            }
        }

        // Source keys win ties, including when the destination already contains a key.
        private static T[] MergeKeys<T>(T[] source, T[] destination, Func<T, float> time) =>
            source.Concat(destination).GroupBy(time).OrderBy(group => group.Key).Select(group => group.First()).ToArray();

        internal static EditorCurveBinding[] Bindings(AnimationClip asset) =>
            AnimationUtility.GetCurveBindings(asset).Concat(AnimationUtility.GetObjectReferenceCurveBindings(asset)).ToArray();

        // Unity can import duplicate rows for one path/type/property. Its public API
        // exposes only the first. Peel them off a private clone before touching the asset.
        private static bool DuplicatesAgree(AnimationClip asset, EditorCurveBinding from, int count)
        {
            var probe = Instantiate(asset);
            try
            {
                for (int i = 1; i < count; i++)
                {
                    if (from.isPPtrCurve)
                    {
                        AnimationUtility.SetObjectReferenceCurve(probe, from, null);
                        var next = AnimationUtility.GetObjectReferenceCurve(probe, from);
                        if (next == null || !next.SequenceEqual(AnimationUtility.GetObjectReferenceCurve(asset, from))) return false;
                    }
                    else
                    {
                        AnimationUtility.SetEditorCurve(probe, from, null);
                        var next = AnimationUtility.GetEditorCurve(probe, from);
                        var first = AnimationUtility.GetEditorCurve(asset, from);
                        if (next == null || first == null || next.preWrapMode != first.preWrapMode ||
                            next.postWrapMode != first.postWrapMode || !next.keys.SequenceEqual(first.keys)) return false;
                    }
                }
                return true;
            }
            finally { DestroyImmediate(probe); }
        }

        internal static bool MoveBinding(AnimationClip asset, EditorCurveBinding from, EditorCurveBinding to, bool merge)
        {
            var bindings = Bindings(asset);
            if (!bindings.Contains(from) || from.isPPtrCurve != to.isPPtrCurve) return false;
            if (BindingKey(from) == BindingKey(to)) return true;
            var matches = bindings.Where(b => BindingKey(b) == BindingKey(to)).ToArray();
            int occupied = matches.Length;
            if (occupied > 1 || (occupied == 1 && !merge)) return false;
            if (occupied == 1)
            {
                if (matches[0].isPPtrCurve != from.isPPtrCurve) return false;
                to = matches[0];
            }
            if (bindings.Any(b => BindingKey(b) == BindingKey(from) && !b.Equals(from))) return false;
            int count = bindings.Count(b => b.Equals(from));
            if (count > 1 && !DuplicatesAgree(asset, from, count)) return false;
            if (occupied == 1 && EditorSettings.Instance.aw_warnPropertyMerge)
                Debug.LogWarning("Caution! Merging with pre-existing property.", asset);
            Undo.RegisterCompleteObjectUndo(asset, "Move animation property");
            if (from.isPPtrCurve)
            {
                var keys = AnimationUtility.GetObjectReferenceCurve(asset, from);
                if (occupied == 1)
                    keys = MergeKeys(keys, AnimationUtility.GetObjectReferenceCurve(asset, to), key => key.time);
                AnimationUtility.SetObjectReferenceCurve(asset, to, keys);
                for (int i = 0; i < count; i++)
                    AnimationUtility.SetObjectReferenceCurve(asset, from, null);
            }
            else
            {
                var curve = AnimationUtility.GetEditorCurve(asset, from);
                if (occupied == 1)
                    curve.keys = MergeKeys(curve.keys, AnimationUtility.GetEditorCurve(asset, to).keys, key => key.time);
                AnimationUtility.SetEditorCurve(asset, to, curve);
                for (int i = 0; i < count; i++)
                    AnimationUtility.SetEditorCurve(asset, from, null);
            }
            EditorUtility.SetDirty(asset);
            return true;
        }
    }
}
