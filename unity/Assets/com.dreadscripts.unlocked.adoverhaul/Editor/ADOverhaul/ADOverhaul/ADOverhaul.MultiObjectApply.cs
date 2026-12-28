// Reconstructed from: reverse-engineering/export/ADOverhaul2022/DreadScripts/ADOverhaul/ADOverhaul.cs
//
//   ReadConfiguration    -> DrawTestModeToolbar,        line 6512
//   TestConfiguration<T> -> ApplyModifiedProperties<T>, line 6566
//
// Line numbers are relative to the decompiled snapshot at the time of the port;
// the member names are the durable reference.
//
// DELIBERATE DEVIATION
// ApplyModifiedProperties commits first and reports what SerializedObject.ApplyModifiedProperties
// returned. The export samples hasModifiedProperties, runs the callback and flags each target,
// and only then applies (lines 6572-6586). The callback therefore runs after the commit here and
// before it in the export. The one shipped callback sets configHasUpdated on a PhysBone (line
// 3199). RefreshSimulation does that here, so no caller passes a callback any more.
// CommitEdits also passes its targets to RefreshSimulation, and so does the shape handle write in
// ADOverhaul.PhysBoneDrawing.cs. It sets configHasUpdated on PhysBones and calls UpdateShape on
// colliders and contacts, which is what the SDK's own three inspectors do after a write. The export
// only flags PhysBones, from its PhysBone inspector. RefreshAfterUndo repeats it after Undo and Redo.
// During a test, RefreshSimulation leaves a PhysBone alone when an edit changed which transforms it moves.
// UpdateChains reads bones[j] for the bone count from the start of the test, and the SDK gizmo rebuilds
// that list from the edited settings, so the update could throw or move the wrong transforms. The export
// sets the flag regardless. A Scene view message asks for a restart instead.
// DrawTestModeToolbar returns after a Restart that could not start a new session. The export creates
// the clone dictionary before it checks for source roots, so its filter runs on an empty one.
// Marking moved into CommitEdits and MarkUnapplied. They flag serialized.targetObjects, where the
// export flags the targets argument. MarkPreviewComponent also sets colliderChangedDuringTest for
// collider targets, which the export does at the collider inspector's call site (line 2219).
// The Apply Changes action no longer copies the whole clone. The export wraps each original in a
// ReflectionRestoreScope for rootTransform, ignoreTransforms and colliders, records Undo and
// calls EditorUtility.CopySerialized (lines 6547-6557). The port copies only fields that differ
// from the last applied baseline, translates references into the preview hierarchy back to the
// originals, keeps a field whose reference cannot be resolved and warns about it, and marks the
// scene dirty.
// The button is also enabled when only a clone's enabled checkbox changed (HeaderChanged). The
// export looks at cloneHasUnappliedChanges alone (line 6540).
// Colours come from Common EditorPalette and buttons from Common EditorGuiUtils.
//
// 2019 vs 2022
// Both shipped members are token-identical in the 2019 build (2019 lines 6517 and 6571).
//
// NOTES
// ReadConfiguration is the name this member had when the file was ported. The current snapshot
// calls it DrawTestModeButton.
// PreviewBaseline, previewBaselines, CapturePreviewBaselines, StageTestValues,
// RefreshPendingChanges, ApplyTestValues, CopyReferences, SameMissingReference, WriteReference,
// TryResolveReference, CommitEdits, ChainOf, previewChains, RefreshSimulation, WatchUndo, RefreshAfterUndo,
// TrackPreviewEdits, MarkPreviewComponent, MarkUnapplied, HeaderChanged and ApplyPendingChanges have no
// shipped counterpart. They cannot be checked against the export.
// UpdateShape is public in the SDK releases read for this: 3.0.9 (the oldest one VRChat lists), 3.1.0,
// 3.5.0, 3.7.0, 3.7.5, 3.8.0 to 3.8.2, 3.9.0, 3.10.0, 3.10.1 and 3.10.7. ApplyConfigurationChanges is
// not used, because contacts lack it up to 3.9.0 and colliders up to 3.10.1. UpdateShape does nothing
// until the simulation has initialised the component. It does not refresh a collider's root, insideBounds, bonesAsSpheres or
// global collision setting, or a contact's root. Those still need a restart, and so does a PhysBone's root,
// ignore list or anything else that changes which transforms it moves.
// The remarks on ApplyModifiedProperties still mention a CopySerialized on apply.
// The collider restart prompt lives in ADOverhaul.SceneView.cs. Field references go through
// ADOverhaul.State.cs.
//
// Audit status: PARTIAL -- DrawTestModeToolbar and ApplyModifiedProperties were compared with export
// lines 6512-6564 and 6566-6587 and with the 2019 build. The deviations above are the only
// differences. Most of this file is the port-only code listed above, which has no export
// source. tests/COVERAGE.md (RC24, RC31 and RC32) records earlier runs of Apply, Undo, Redo, prefab
// saves and scene reload. Not covered there: deeper prefab nesting and a partial Apply in a live
// session. Nothing was run for this audit.

using System;
using System.Collections.Generic;
using System.Linq;
using DreadScripts.Common;
using UnityEditor;
using UnityEngine;

namespace DreadScripts.ADOverhaul
{
    internal sealed partial class ADOverhaul
    {
        // A SerializedObject keeps its own snapshot until Update is called. Store the
        // last applied clone values so untouched fields cannot overwrite newer source edits.
        // Only the snapshot index participates in Undo, alongside the original component.
        private sealed class PreviewBaseline : ScriptableObject
        {
            [SerializeField] private int current;
            private readonly List<(SerializedObject data, bool enabled, Dictionary<string, SerializedObject> retained)>
                snapshots = new List<(SerializedObject, bool, Dictionary<string, SerializedObject>)>();

            // A failed reference still compares against its last successful Apply, even
            // across repeated failures. The referenced snapshots are owned by this list.
            internal SerializedObject ForField(string path)
            {
                var snapshot = snapshots[current];
                return snapshot.retained != null && snapshot.retained.TryGetValue(path, out var prior)
                    ? prior : snapshot.data;
            }

            internal bool WasEnabled => snapshots[current].enabled;

            internal void Capture(UnityEngine.Object clone, Dictionary<string, SerializedObject> retained = null)
            {
                if (snapshots.Count != 0)
                {
                    Undo.RegisterCompleteObjectUndo(this, "Apply preview changes");
                    current = snapshots.Count;
                }
                snapshots.Add((new SerializedObject(clone), clone is Behaviour component && component.enabled, retained));
            }

            internal void Release()
            {
                foreach (var snapshot in snapshots) snapshot.data.Dispose();
                snapshots.Clear();
                DestroyImmediate(this);
            }
        }

        private static readonly Dictionary<UnityEngine.Object, PreviewBaseline> previewBaselines =
            new Dictionary<UnityEngine.Object, PreviewBaseline>();

        private static void CapturePreviewBaselines()
        {
            foreach (var clone in cloneHasUnappliedChanges.Keys)
            {
                var baseline = ScriptableObject.CreateInstance<PreviewBaseline>();
                baseline.hideFlags = HideFlags.HideAndDontSave;
                previewBaselines.Add(clone, baseline);
                baseline.Capture(clone);
                if (clone is VRC.Dynamics.VRCPhysBoneBase bone) previewChains[bone] = ChainOf(bone);
            }
        }

        // The transforms each PhysBone moved when the test started.
        private static readonly Dictionary<VRC.Dynamics.VRCPhysBoneBase, List<Transform>> previewChains =
            new Dictionary<VRC.Dynamics.VRCPhysBoneBase, List<Transform>>();

        // The same walk as VRCPhysBoneBase.InitTransforms, without touching the component.
        internal static List<Transform> ChainOf(VRC.Dynamics.VRCPhysBoneBase bone)
        {
            var chain = new List<Transform>();
            var root = bone.GetRootTransform();
            var skipped = new HashSet<Transform>();
            if (bone.ignoreTransforms != null) skipped.UnionWith(bone.ignoreTransforms.Where(item => item));
            // Older supported SDKs do not have this field.
            using (var serialized = new SerializedObject(bone))
                if (serialized.FindProperty("ignoreOtherPhysBones")?.boolValue == true)
                    skipped.UnionWith(root.root.GetComponentsInChildren<VRC.Dynamics.VRCPhysBoneBase>(true)
                        .Where(other => other != bone).Select(other => other.GetRootTransform()));
            void Visit(Transform item)
            {
                chain.Add(item);
                foreach (Transform child in item)
                    if (!skipped.Contains(child)) Visit(child);
            }
            Visit(root);
            return chain;
        }

        // The simulation owns a temporary hierarchy, so references into it are translated to the
        // originals. A field holding a reference with no original keeps its previous value.
        // Returns false when such a field was edited and could not be written back.
        private static bool StageTestValues(UnityEngine.Object clone, SerializedObject destination,
            Dictionary<string, SerializedObject> retained = null)
        {
            bool complete = true;
            previewBaselines.TryGetValue(clone, out var baseline);
            using var source = new SerializedObject(clone);
            var field = source.GetIterator();
            for (bool enter = true; field.Next(enter); enter = false)
            {
                if (field.name.StartsWith("m_") && field.name != "m_Enabled") continue;
                if (baseline)
                {
                    using var prior = baseline.ForField(field.propertyPath).FindProperty(field.propertyPath);
                    if (prior != null && SerializedProperty.DataEquals(field, prior)) continue;
                }
                bool isReferenceArray = field.isArray && field.arrayElementType.StartsWith("PPtr<");
                if (isReferenceArray || field.propertyType == SerializedPropertyType.ObjectReference)
                {
                    using var target = destination.FindProperty(field.propertyPath);
                    if (CopyReferences(field, target, clone)) continue;
                    complete = false;
                    if (baseline && retained != null)
                        retained.Add(field.propertyPath, baseline.ForField(field.propertyPath));
                }
                else
                    destination.CopyFromSerializedPropertyIfDifferent(field);
            }
            return complete;
        }

        // Undo can restore either side of an Apply. Compare the same mapped fields as
        // writeback, but discard the staged changes so Undo never edits the scene.
        private static void RefreshPendingChanges()
        {
            if (!isTesting || cloneHasUnappliedChanges == null) return;
            foreach (var clone in cloneHasUnappliedChanges.Keys.ToArray())
            {
                bool pending = false;
                if (clone && cloneToOriginal.TryGetValue(clone, out var original) && original)
                {
                    using var destination = new SerializedObject(original);
                    pending = !StageTestValues(clone, destination) || destination.hasModifiedProperties;
                }
                cloneHasUnappliedChanges[clone] = pending;
            }
            SceneView.RepaintAll();
        }

        internal static bool ApplyTestValues(UnityEngine.Object clone, UnityEngine.Object original)
        {
            if (!clone || !original || original.GetType() != clone.GetType()) return false;
            using var destination = new SerializedObject(original);
            previewBaselines.TryGetValue(clone, out var baseline);
            var retained = baseline ? new Dictionary<string, SerializedObject>() : null;
            bool complete = StageTestValues(clone, destination, retained);
            bool applied = destination.ApplyModifiedProperties();
            if (baseline && (complete || applied))
                baseline.Capture(clone, complete ? null : retained);
            if (!applied || !(original is Component component)) return complete;

            // Stop can destroy the preview before Unity's next Undo flush. Make the
            // original scene eligible for Save immediately, including prefab overrides.
            if (PrefabUtility.IsPartOfPrefabInstance(component))
                PrefabUtility.RecordPrefabInstancePropertyModifications(component);
            var scene = component.gameObject.scene;
            if (scene.IsValid() && scene.isLoaded)
                UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
            return complete;
        }

        // Copies an object reference, or an array of them. Every reference is resolved before
        // anything is written, so a failure leaves the destination field untouched.
        private static bool CopyReferences(SerializedProperty source, SerializedProperty destination,
            UnityEngine.Object clone)
        {
            if (!source.isArray)
            {
                if (!TryResolveReference(source, clone, out var value))
                    return SameMissingReference(source, destination);
                WriteReference(destination, value);
                return true;
            }

            var values = new (UnityEngine.Object value, bool preserve)[source.arraySize];
            for (int i = 0; i < values.Length; i++)
            {
                using var element = source.GetArrayElementAtIndex(i);
                if (TryResolveReference(element, clone, out values[i].value)) continue;
                if (i >= destination.arraySize) return false;
                using var prior = destination.GetArrayElementAtIndex(i);
                if (!SameMissingReference(element, prior)) return false;
                values[i].preserve = true;
            }

            if (destination.arraySize != values.Length) destination.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
            {
                if (values[i].preserve) continue;
                using var element = destination.GetArrayElementAtIndex(i);
                WriteReference(element, values[i].value);
            }
            return true;
        }

        // Missing and cleared references both read as null. Preserve only the same
        // missing ID, and write an explicit clear even if the old object is gone.
        private static bool SameMissingReference(SerializedProperty source, SerializedProperty destination) =>
            !source.objectReferenceValue && !destination.objectReferenceValue &&
            source.objectReferenceInstanceIDValue != 0 &&
            source.objectReferenceInstanceIDValue == destination.objectReferenceInstanceIDValue;

        private static void WriteReference(SerializedProperty destination, UnityEngine.Object value)
        {
            if (!value)
            {
                if (destination.objectReferenceInstanceIDValue != 0) destination.objectReferenceInstanceIDValue = 0;
            }
            else if (destination.objectReferenceValue != value) destination.objectReferenceValue = value;
        }

        // Cleared references and references outside the preview are valid as they are. Missing
        // references, and preview objects without a living original, cannot be resolved.
        private static bool TryResolveReference(SerializedProperty property, UnityEngine.Object clone,
            out UnityEngine.Object value)
        {
            value = property.objectReferenceValue;
            if (!value)
            {
                value = null;
                return property.objectReferenceInstanceIDValue == 0;
            }

            if (cloneToOriginal != null && cloneToOriginal.TryGetValue(value, out var original))
            {
                value = original ? original : null;
                return value;
            }

            var transform = value is Component component ? component.transform : (value as GameObject)?.transform;
            if (!transform) return true;
            bool insidePreview = testRoot && transform.IsChildOf(testRoot.transform) ||
                clone is Component owner && transform.IsChildOf(owner.transform.root);
            if (insidePreview) value = null;
            return !insidePreview;
        }

        // Scene handles, table cells and inspector controls use separate SerializedObjects.
        // Track the actual targets of each successful commit before an Apply or Stop event.
        internal static bool CommitEdits(SerializedObject serialized)
        {
            if (!serialized.ApplyModifiedProperties()) return false;
            MarkUnapplied(serialized.targetObjects);
            RefreshSimulation(serialized.targetObjects);
            return true;
        }

        // A running simulation works on copies of the serialized values. These are the calls the
        // SDK inspectors make after a write. They do nothing to components that are not simulated.
        internal static void RefreshSimulation(IEnumerable<UnityEngine.Object> targets)
        {
            bool needsRestart = false;
            foreach (var target in targets)
                switch (target)
                {
                    case VRC.Dynamics.VRCPhysBoneBase bone:
                        bool sameChain = !bone || !previewChains.TryGetValue(bone, out var chain) ||
                            chain.SequenceEqual(ChainOf(bone));
                        bone.configHasUpdated = sameChain;
                        needsRestart |= !sameChain;
                        break;
                    case VRC.Dynamics.VRCPhysBoneColliderBase collider when VRC.Dynamics.PhysBoneManager.Inst:
                        collider.UpdateShape();
                        break;
                    case VRC.Dynamics.ContactBase contact: contact.UpdateShape(); break;
                }
            if (needsRestart && SceneView.lastActiveSceneView)
                SceneView.lastActiveSceneView.ShowNotification(
                    new GUIContent("Restart testing to simulate the changed PhysBone transforms"));
        }

        [InitializeOnLoadMethod]
        private static void WatchUndo() => Undo.undoRedoPerformed += RefreshAfterUndo;

        // Undo restores the serialized values without saying which components it touched.
        private static void RefreshAfterUndo()
        {
            if (!Application.isPlaying && !isTesting) return;
            RefreshSimulation(Resources.FindObjectsOfTypeAll<VRC.Dynamics.VRCPhysBoneBase>());
            RefreshSimulation(Resources.FindObjectsOfTypeAll<VRC.Dynamics.VRCPhysBoneColliderBase>());
            RefreshSimulation(Resources.FindObjectsOfTypeAll<VRC.Dynamics.ContactBase>());
        }

        // The SDK inspector and Unity's property editors do not call CommitEdits.
        // Observe only Undo-backed edits to mapped components, never simulated Transform motion.
        private static UndoPropertyModification[] TrackPreviewEdits(UndoPropertyModification[] edits)
        {
            if (!isTesting || cloneHasUnappliedChanges == null) return edits;
            bool repaint = false;
            foreach (var edit in edits)
            {
                var property = edit.currentValue ?? edit.previousValue;
                if (property == null || !property.target || string.IsNullOrEmpty(property.propertyPath) ||
                    property.propertyPath.StartsWith("m_", StringComparison.Ordinal) ||
                    !cloneHasUnappliedChanges.TryGetValue(property.target, out bool pending) || pending) continue;
                MarkPreviewComponent(property.target);
                repaint = true;
            }
            if (repaint) SceneView.RepaintAll();
            return edits;
        }

        private static void MarkPreviewComponent(UnityEngine.Object target)
        {
            cloneHasUnappliedChanges[target] = true;
            if (target is VRC.Dynamics.VRCPhysBoneColliderBase) colliderChangedDuringTest = true;
        }

        private static void MarkUnapplied(IEnumerable<UnityEngine.Object> targets)
        {
            if (!isTesting || cloneHasUnappliedChanges == null) return;
            foreach (var target in targets)
            {
                if (!target || !cloneHasUnappliedChanges.ContainsKey(target)) continue;
                MarkPreviewComponent(target);
            }
        }

        // Unity changes the component header outside CommitEdits. Compare against
        // the same undoable snapshot as writeback, even before the inspector repaints.
        private static bool HeaderChanged(UnityEngine.Object clone) =>
            clone is Behaviour component && component && previewBaselines.TryGetValue(clone, out var baseline) &&
            component.enabled != baseline.WasEnabled && cloneToOriginal.TryGetValue(clone, out var original) && original;

        internal static void ApplyPendingChanges(IEnumerable<UnityEngine.Object> selection)
        {
            if (!isTesting || cloneHasUnappliedChanges == null) return;
            foreach (var clone in (selection ?? cloneHasUnappliedChanges.Keys).ToArray())
            {
                if (!clone || !cloneHasUnappliedChanges.TryGetValue(clone, out bool changed) || (!changed && !HeaderChanged(clone))) continue;
                if (!cloneToOriginal.TryGetValue(clone, out var original) || !original)
                {
                    EditorLog.ADOverhaul.Write($"Cannot apply edits to {clone.name} because its original is missing. " +
                        "The preview remains open. Restore the original or discard these edits to restart.", UnityEngine.LogType.Warning);
                    continue;
                }
                bool complete = ApplyTestValues(clone, original);
                cloneHasUnappliedChanges[clone] = !complete;
                if (!complete)
                    EditorLog.ADOverhaul.Write($"Some references on {original.name} point to missing or preview-only objects and were not applied.",
                        UnityEngine.LogType.Warning);
            }
            // Prefab Stage may save in this same event. A delayed Undo flush would
            // otherwise mark the already saved prefab as modified again.
            if (previewStage) Undo.FlushUndoRecordObjects();
        }

        /// <summary>
        /// The test-mode toolbar every replacement inspector draws above its own content: the
        /// test-mode toggle, a restart button and an "Apply Changes" button.
        /// </summary>
        /// <param name="objects">
        /// The objects the calling inspector is editing. Only those that are test-mode clones with
        /// an original still alive are considered by "Apply Changes"; anything else is ignored, so
        /// an inspector can pass its whole selection.
        /// </param>
        /// <returns>
        /// True on the frame "Apply Changes" was pressed, so the caller can rebuild anything it
        /// derived from the objects it just overwrote.
        /// </returns>
        /// <remarks>
        /// Only the toggle is drawn outside test mode; the other two buttons appear once test mode
        /// is running. The toggle is disabled and relabelled while the editor is playing, because
        /// test mode builds a temporary scene hierarchy and play mode owns the scene.
        /// <para>
        /// Applying copies the clone's values and enabled state back onto the original. References
        /// into the temporary hierarchy are translated by <see cref="ApplyTestValues"/>.
        /// </para>
        /// </remarks>
        internal static bool DrawTestModeToolbar(IEnumerable<UnityEngine.Object> objects)
        {
            using (new GUILayout.HorizontalScope())
            {
                using (new GUIColorScope(GUIColorScope.ColoringType.BG, isTesting, EditorPalette.Error))
                {
                    bool isPlaying = Application.isPlaying;
                    string label = isPlaying
                        ? "Editor is in PlayMode"
                        : isTesting
                            ? "Stop Testing - ESC / Enter"
                            : "Test PhysBones in Scene";

                    using (new EditorGUI.DisabledScope(isPlaying))
                    {
                        if (Common.EditorGuiUtils.Button(label))
                        {
                            ToggleTestMode();
                        }
                    }
                }

                if (!isTesting)
                {
                    return false;
                }

                using (new GUIColorScope(GUIColorScope.ColoringType.BG, EditorPalette.Secondary))
                {
                    if (Common.EditorGuiUtils.Button("Restart", null, GUILayout.ExpandWidth(false)))
                    {
                        RestartTestMode();
                        // The new session cannot start if the tested avatar is gone.
                        if (!isTesting) return false;
                    }
                }

                UnityEngine.Object[] clones = objects
                    .Where(o => o != null && cloneHasUnappliedChanges.ContainsKey(o) && cloneToOriginal[o] != null)
                    .ToArray();

                bool anyUnapplied = clones.Any(clone => cloneHasUnappliedChanges[clone] || HeaderChanged(clone));

                using (new GUIColorScope(GUIColorScope.ColoringType.BG, anyUnapplied, EditorPalette.Valid))
                {
                    using (new EditorGUI.DisabledScope(!anyUnapplied))
                    {
                        if (Common.EditorGuiUtils.Button("Apply Changes", null, GUILayout.ExpandWidth(false)))
                        {
                            ApplyPendingChanges(clones);
                            return true;
                        }
                    }
                }
            }

            return false;
        }

        /// <summary>
        /// Commits an inspector's pending edits and reports whether there were any, marking each of
        /// <paramref name="targets"/> as needing to be applied back to its original if test mode is
        /// running.
        /// </summary>
        /// <param name="serializedObject">
        /// The inspector's serialized object. A destroyed target is treated as "nothing changed"
        /// and nothing is applied, which is what happens when an inspector repaints one frame after
        /// its object was deleted.
        /// </param>
        /// <param name="targets">
        /// The objects the edit affects. During test mode these are the duplicates inside the
        /// "Physbone Tester" hierarchy, and each one that has an original recorded gets flagged for
        /// the "Apply Changes" button.
        /// </param>
        /// <param name="onChanged">
        /// Per-target follow-up work, run only when something actually changed -- rebuilding a
        /// cached table, say. Runs after the serialized edit is committed.
        /// </param>
        /// <remarks>
        /// Every target is flagged, not only the ones whose values differ: a multi-object edit sets
        /// the same property on all of them, and the tool has no cheap way to tell which were
        /// already at that value. The result is at worst a redundant CopySerialized on apply.
        /// </remarks>
        internal static bool ApplyModifiedProperties<T>(SerializedObject serializedObject, IEnumerable<T> targets,
            Action<T> onChanged = null) where T : UnityEngine.Object
        {
            if (!serializedObject.targetObject)
            {
                return false;
            }

            if (!CommitEdits(serializedObject)) return false;
            if (onChanged != null)
                foreach (T target in targets) onChanged(target);
            return true;
        }
    }
}
