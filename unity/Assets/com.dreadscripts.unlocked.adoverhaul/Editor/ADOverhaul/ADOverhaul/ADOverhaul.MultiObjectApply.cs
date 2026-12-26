// Reconstructed from: reverse-engineering/export/ADOverhaul2022/DreadScripts/ADOverhaul/ADOverhaul.cs
//
// Ported region: the shared commit path that every replacement inspector routes its edits through
// (decompiled lines 6872-6964), and the test-mode toolbar they all draw above it (7076-7128).
//
//   TestConfiguration<T> -> ApplyModifiedProperties<T>, line 6926
//   ReadConfiguration    -> DrawTestModeToolbar,        line 7076
//
// Line numbers are relative to the current snapshot; the decompiled names are the durable
// reference. Field references go through the table in ADOverhaul.State.cs.
//
// Both Apply actions share the same reference-preserving writeback. The collider restart
// prompt lives in ADOverhaul.SceneView.cs.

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
            private readonly List<SerializedObject> snapshots = new List<SerializedObject>();

            internal SerializedObject Current => snapshots[current];

            internal void Capture(UnityEngine.Object clone)
            {
                if (snapshots.Count != 0)
                {
                    Undo.RegisterCompleteObjectUndo(this, "Apply preview changes");
                    current = snapshots.Count;
                }
                snapshots.Add(new SerializedObject(clone));
            }

            internal void Release()
            {
                foreach (var snapshot in snapshots) snapshot.Dispose();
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
            }
        }

        // The simulation owns a temporary hierarchy, so references into it are translated to the
        // originals. A field holding a reference with no original keeps its previous value.
        // Returns false when such a field was edited and could not be written back.
        private static bool StageTestValues(UnityEngine.Object clone, SerializedObject destination)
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
                    using var prior = baseline.Current.FindProperty(field.propertyPath);
                    if (prior != null && SerializedProperty.DataEquals(field, prior)) continue;
                }
                bool isReferenceArray = field.isArray && field.arrayElementType.StartsWith("PPtr<");
                if (isReferenceArray || field.propertyType == SerializedPropertyType.ObjectReference)
                    complete &= CopyReferences(field, destination.FindProperty(field.propertyPath), clone);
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
            hasUnappliedTestChanges = false;
            foreach (var clone in cloneHasUnappliedChanges.Keys.ToArray())
            {
                bool pending = false;
                if (clone && cloneToOriginal.TryGetValue(clone, out var original) && original)
                {
                    using var destination = new SerializedObject(original);
                    pending = !StageTestValues(clone, destination) || destination.hasModifiedProperties;
                }
                cloneHasUnappliedChanges[clone] = pending;
                hasUnappliedTestChanges |= pending;
            }
            SceneView.RepaintAll();
        }

        internal static bool ApplyTestValues(UnityEngine.Object clone, UnityEngine.Object original)
        {
            if (!clone || !original || original.GetType() != clone.GetType()) return false;
            using var destination = new SerializedObject(original);
            bool complete = StageTestValues(clone, destination);
            if (!destination.ApplyModifiedProperties() || !(original is Component component)) return complete;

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
                    return !source.objectReferenceValue && !destination.objectReferenceValue;
                if (destination.objectReferenceValue != value) destination.objectReferenceValue = value;
                return true;
            }

            var values = new UnityEngine.Object[source.arraySize];
            for (int i = 0; i < values.Length; i++)
            {
                var element = source.GetArrayElementAtIndex(i);
                if (TryResolveReference(element, clone, out values[i])) continue;

                // A reference that was already missing on the original is not an edit.
                if (element.objectReferenceValue || i >= destination.arraySize ||
                    destination.GetArrayElementAtIndex(i).objectReferenceValue) return false;
            }

            if (destination.arraySize != values.Length) destination.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
            {
                var element = destination.GetArrayElementAtIndex(i);
                if (element.objectReferenceValue != values[i]) element.objectReferenceValue = values[i];
            }
            return true;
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
            return true;
        }

        // For edits that write the component directly instead of through a SerializedObject.
        private static void MarkUnapplied(IEnumerable<UnityEngine.Object> targets)
        {
            if (!isTesting || cloneHasUnappliedChanges == null) return;
            foreach (var target in targets)
            {
                if (!target || !cloneHasUnappliedChanges.ContainsKey(target)) continue;
                cloneHasUnappliedChanges[target] = true;
                hasUnappliedTestChanges = true;
            }
        }

        internal static void ApplyPendingChanges(IEnumerable<UnityEngine.Object> selection)
        {
            if (!isTesting || cloneHasUnappliedChanges == null) return;
            foreach (var clone in (selection ?? cloneHasUnappliedChanges.Keys).ToArray())
            {
                if (!clone || !cloneHasUnappliedChanges.TryGetValue(clone, out bool changed) || !changed ||
                    !cloneToOriginal.TryGetValue(clone, out var original) || !original) continue;
                bool complete = ApplyTestValues(clone, original);
                if (complete && previewBaselines.TryGetValue(clone, out var baseline))
                    baseline.Capture(clone);
                cloneHasUnappliedChanges[clone] = !complete;
                if (!complete)
                    Log($"Some references on {original.name} point to missing or preview-only objects and were not applied.",
                        CustomLogType.Warning);
            }
            // Prefab Stage may save in this same event. A delayed Undo flush would
            // otherwise mark the already saved prefab as modified again.
            if (previewStage) Undo.FlushUndoRecordObjects();
            hasUnappliedTestChanges = cloneHasUnappliedChanges.Any(pair => pair.Key && pair.Value);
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
                using (new GUIColorScope(GUIColorScope.ColoringType.BG, isTesting, ADOEditorUtility.errorColor))
                {
                    bool isPlaying = Application.isPlaying;
                    string label = isPlaying
                        ? "Editor is in PlayMode"
                        : isTesting
                            ? "Stop Testing - ESC / Enter"
                            : "Test PhysBones in Scene";

                    using (new EditorGUI.DisabledScope(isPlaying))
                    {
                        if (ADOEditorUtility.Button(label))
                        {
                            ToggleTestMode();
                        }
                    }
                }

                if (!isTesting)
                {
                    return false;
                }

                using (new GUIColorScope(GUIColorScope.ColoringType.BG, ADOEditorUtility.secondaryActionColor))
                {
                    if (ADOEditorUtility.Button("Restart", null, GUILayout.ExpandWidth(false)))
                    {
                        RestartTestMode();
                    }
                }

                UnityEngine.Object[] clones = objects
                    .Where(o => o != null && cloneHasUnappliedChanges.ContainsKey(o) && cloneToOriginal[o] != null)
                    .ToArray();

                // Unity's own enabled checkbox in the component header does not go through CommitEdits.
                MarkUnapplied(clones.Where(clone => clone is Behaviour behaviour &&
                    behaviour.enabled != ((Behaviour)cloneToOriginal[clone]).enabled));

                bool anyUnapplied = clones.Any(clone => cloneHasUnappliedChanges[clone]);

                using (new GUIColorScope(GUIColorScope.ColoringType.BG, anyUnapplied, ADOEditorUtility.validColor))
                {
                    using (new EditorGUI.DisabledScope(!anyUnapplied))
                    {
                        if (ADOEditorUtility.Button("Apply Changes", null, GUILayout.ExpandWidth(false)))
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
