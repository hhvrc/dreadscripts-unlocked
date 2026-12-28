// Reconstructed from: reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/ControllerEditor.cs
//   nested class QuickToggleWindow, line 4144
//   UtilityWindowBase<QuickToggleWindow>.OnCustomGUI -> OnCustomGUI, line 4650
// Line numbers are relative to the decompiled snapshot at the time of the port; the member name is
// the durable reference.
//
// CreateFor in QuickToggleWindow.ClipWriting.cs builds the row callbacks corresponding to
// AssetTests at line 4492. This file draws the window body.
//
// DELIBERATE DEVIATION
// After targetList.Draw() the port sets canConfirm from ValidTargets() and shows an info box when
// it is false. The shipped method has neither statement and never assigns canConfirm, so its
// Confirm button is always enabled. ValidTargets lives in QuickToggleWindow.ClipWriting.cs and has
// no counterpart in the export.
//
// Audit status: VERIFIED -- OnCustomGUI is the only member this file declares. It was re-diffed in
// full on 2026-12-27 against lines 4650-4738 of the current snapshot of export ControllerEditor.cs,
// after the edits made since the a81abe4 stamp. The
// null-targetList self-close, the root ObjectField, targetList.Draw(), the early return when no
// state has a clip, the foldout header and tooltip text, the three-way summary and its
// GUIColorScope, and the per-clip rows with their two skip conditions and RefreshMergeMode call
// match statement for statement. The mode cycle is rewritten: the shipped switch (4675-4696) sets
// every flag false and mergeMode to 1 from merge, and every flag true and mergeMode to 0 from
// replace or mixed. The port sets every flag to `mergeMode != 0` and recomputes mergeMode through
// RefreshMergeMode (4796-4799), which gives the same values whenever mergePerState is non-empty.
// For an empty array the shipped code would leave mergeMode at 1 and the port at 0, and whether
// that array can be empty while hasExistingClips is true was not traced. The canConfirm gate is
// the deviation listed above. `help.texture()` is the Texture property of the Common CachedIcon
// here, and the Button calls moved to Common.EditorGuiUtils, whose forwarding to ToggleButton was
// compared with the shipped EditorUtils.Button chain. The ternaries are written as conditional
// expressions in the same order and the loop variables are renamed.

using DreadScripts.Common;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace DreadScripts.ControllerEditor
{
    internal partial class QuickToggleWindow
    {
        /// <summary>
        /// Draws the path root, the list of objects to toggle, and — when any of the selected states
        /// already has a clip — the per-state merge/replace choices.
        /// </summary>
        /// <remarks>
        /// The list helper is only ever built by the factory, so finding it null means Unity revived
        /// the window across a domain reload with none of its state. There is nothing to draw and
        /// nothing to recover, so the window closes itself.
        /// </remarks>
        internal override void OnCustomGUI()
        {
            if (targetList == null)
            {
                Close();
                return;
            }

            using (new GUILayout.VerticalScope(EditorStyles.helpBox))
            {
                root = (Transform)EditorGUILayout.ObjectField(labels[0], root, typeof(Transform), true);
            }

            targetList.Draw();
            canConfirm = ValidTargets();
            if (!canConfirm)
                EditorGUILayout.HelpBox("Choose a root and valid targets under it. Exclude blend trees and use Replace for read-only clips.", MessageType.Info);

            if (!hasExistingClips)
            {
                return;
            }

            using (new GUILayout.VerticalScope(EditorStyles.helpBox))
            {
                using (new GUILayout.HorizontalScope())
                {
                    existingClipsExpanded = EditorGUILayout.Foldout(existingClipsExpanded,
                        new GUIContent($"Existing Clips ({existingClipCount})"));

                    GUILayout.FlexibleSpace();

                    GUILayout.Label(
                        new GUIContent(EditorUtils.contents.help.Texture,
                            "Merge: Adds the properties to the existing clips on states. Creates a new clip if no clip exists.\n\nReplace: Replaces the existing clips on states with new clips and adds the properties to them."),
                        GUILayout.Width(14f), GUILayout.Height(18f));

                    string summary = mergeMode == 0 ? "Merge" : mergeMode == 1 ? "Replace" : "Mixed";
                    using (new GUIColorScope(GUIColorScope.ColoringType.BG, mergeMode,
                        mergeModeColors[0], mergeModeColors[1], mergeModeColors[2]))
                    {
                        if (Common.EditorGuiUtils.Button(summary))
                        {
                            // The button cycles merge -> replace -> merge, and a mixed selection
                            // collapses to merge rather than to whichever mode is in the majority.
                            bool merge = mergeMode != 0;
                            for (int i = 0; i < mergePerState.Length; i++)
                            {
                                mergePerState[i] = merge;
                            }

                            RefreshMergeMode();
                        }
                    }
                }

                if (!existingClipsExpanded)
                {
                    return;
                }

                using (new IndentedLayoutScope())
                {
                    for (int i = 0; i < states.Count; i++)
                    {
                        AnimatorState state = states[i];
                        if (!state)
                        {
                            continue;
                        }

                        AnimationClip clip = state.motion as AnimationClip;
                        if (!clip)
                        {
                            continue;
                        }

                        using (new GUILayout.HorizontalScope(GUI.skin.box))
                        {
                            GUILayout.Label(clip.name);
                            GUILayout.FlexibleSpace();

                            string mode = mergePerState[i] ? "Merge" : "Replace";
                            using (new GUIColorScope(GUIColorScope.ColoringType.BG, mergePerState[i],
                                mergeModeColors[0], mergeModeColors[1]))
                            {
                                if (Common.EditorGuiUtils.Button(mode))
                                {
                                    mergePerState[i] = !mergePerState[i];
                                    RefreshMergeMode();
                                }
                            }
                        }
                    }
                }
            }
        }
    }
}
