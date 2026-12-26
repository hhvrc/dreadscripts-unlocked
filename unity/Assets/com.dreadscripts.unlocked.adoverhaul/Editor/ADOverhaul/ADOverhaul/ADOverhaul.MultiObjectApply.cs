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
        // The simulation owns a temporary hierarchy. Keep the original scene references,
        // including arrays whose contents would otherwise be lost when the clone is destroyed.
        internal static void ApplyTestValues(UnityEngine.Object clone, UnityEngine.Object original)
        {
            if (!clone || !original || original.GetType() != clone.GetType()) return;
            using var source = new SerializedObject(clone);
            using var destination = new SerializedObject(original);
            var field = source.GetIterator();
            for (bool enter = true; field.Next(enter); enter = false)
            {
                if (field.name.StartsWith("m_") || field.name == "rootTransform" ||
                    field.name == "ignoreTransforms" || field.name == "colliders" ||
                    field.propertyType == SerializedPropertyType.ObjectReference) continue;
                destination.CopyFromSerializedPropertyIfDifferent(field);
            }
            if (!destination.ApplyModifiedProperties() || !(original is Component component)) return;

            // Stop can destroy the preview before Unity's next Undo flush. Make the
            // original scene eligible for Save immediately, including prefab overrides.
            if (PrefabUtility.IsPartOfPrefabInstance(component))
                PrefabUtility.RecordPrefabInstancePropertyModifications(component);
            var scene = component.gameObject.scene;
            if (scene.IsValid() && scene.isLoaded)
                UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
        }

        // Scene handles, table cells and inspector controls use separate SerializedObjects.
        // Track the actual targets of each successful commit before an Apply or Stop event.
        internal static bool CommitEdits(SerializedObject serialized)
        {
            if (!serialized.ApplyModifiedProperties()) return false;
            if (!isTesting || cloneHasUnappliedChanges == null) return true;
            foreach (var target in serialized.targetObjects)
            {
                if (!target || !cloneHasUnappliedChanges.ContainsKey(target)) continue;
                cloneHasUnappliedChanges[target] = true;
                hasUnappliedTestChanges = true;
            }
            return true;
        }

        internal static void ApplyPendingChanges(IEnumerable<UnityEngine.Object> selection)
        {
            if (!isTesting || cloneHasUnappliedChanges == null) return;
            foreach (var clone in (selection ?? cloneHasUnappliedChanges.Keys).ToArray())
            {
                if (!clone || !cloneHasUnappliedChanges.TryGetValue(clone, out bool changed) || !changed ||
                    !cloneToOriginal.TryGetValue(clone, out var original) || !original) continue;
                ApplyTestValues(clone, original);
                cloneHasUnappliedChanges[clone] = false;
            }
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
        /// Applying copies the clone back over the original with
        /// <see cref="EditorUtility.CopySerialized"/>, which would otherwise carry the clone's
        /// <c>rootTransform</c>, <c>ignoreTransforms</c> and <c>colliders</c> across with it -- all
        /// three point into the temporary hierarchy. The <see cref="ReflectionRestoreScope"/> saves
        /// the original's own values for those three and puts them back afterwards.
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
