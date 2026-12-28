// Reconstructed from: reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/ControllerEditor.cs
//   nested class MotionRenamerWindow -> lifted to a top-level type, lines 3913-3989
//     _ManagerMapper       -> motions
//     _ItemMapper          -> newName
//     _SpecificationMapper -> focusPending
//   OnGUI                -> OnGUI,        line 3921
//   OnLostFocus          -> OnLostFocus,  line 3985
// Line numbers are relative to the decompiled snapshot at the time of the port; the type and
// member names are the durable reference.
//
// NOTES
// The three sub-entries give the fields' earlier obfuscated names. The export now shows the ported
// ones. The only caller is MotionEmbedMenu.RenameMotion (line 2332), ported in MotionEmbedMenu.cs.
// See the remarks on OnGUI for what can be undone and which name collisions are possible.
//
// DELIBERATE DEVIATION
// Undo covers embedded and unsaved motions only. The export records every motion, but undoing a
// recorded name cannot undo a file rename and would leave the two out of step.
// A blank name does nothing and leaves the window open. The export would blank an embedded name,
// or pass the blank to GenerateUniqueName for a file.
// Read-only motions, including clips inside imported models, are skipped and reported, as are
// errors from RenameAsset. The export ignores RenameAsset's result and can list a rename that
// failed.
// An unsaved motion is renamed directly. The export treats it as a standalone file with no path.
// Motions that already have the name are skipped. Scenes are no longer marked dirty, since a
// motion rename changes no scene data.
//
// Audit status: VERIFIED -- the three fields, OnGUI and OnLostFocus were diffed statement by
// statement against export/ on 2026-12-27. The input handling, first focus, Cancel and Ok flow,
// null and duplicate filtering, unique naming and final dialog match. The rename loop differs only
// as listed above.

using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace DreadScripts.ControllerEditor
{
    /// <summary>
    /// A one-field utility window that renames a batch of motions to the same new name. Opened from
    /// the animator state's Motion context menu, it collects every selected motion and applies the
    /// typed name to all of them at once.
    /// </summary>
    /// <remarks>
    /// This window predates <see cref="UtilityWindowBase{T}"/> and does not use it: it is created
    /// through <c>GetWindow</c> rather than a factory, precisely so that a second invocation while
    /// it is already open finds the same instance and appends to <see cref="motions"/> — that is how
    /// a multi-selection rename accumulates. Deriving it from the base class, which closes any
    /// existing window before creating a new one, would break that.
    /// </remarks>
    internal class MotionRenamerWindow : EditorWindow
    {
        /// <summary>
        /// Everything to be renamed. The caller adds one motion per invocation; nulls and repeats
        /// are tolerated and filtered out when the rename is applied.
        /// </summary>
        public List<Motion> motions = new List<Motion>();

        /// <summary>The name to apply, seeded by the caller from the first motion added.</summary>
        public string newName = "";

        /// <summary>
        /// True until the text field has been focused once. The field can only be focused after it
        /// has been drawn, so the focus is taken on the frame following its first layout rather than
        /// when the window is created.
        /// </summary>
        private bool focusPending = true;

        /// <summary>
        /// Draws the name field and the Cancel/Ok pair, and applies the rename when the user
        /// confirms with either Ok or Return.
        /// </summary>
        /// <remarks>
        /// <para>
        /// Only embedded names participate in Undo. A file rename cannot be undone
        /// by recording the object name, which would leave it out of sync with its path.
        /// </para>
        /// <para>
        /// Overwrites: a standalone clip cannot clobber an existing asset. The target name is put
        /// through <see cref="MotionEmbedMenu.GenerateUniqueName"/> first, so a collision is resolved
        /// by numbering, and every clip that had to be renumbered is listed in a dialog afterwards.
        /// An embedded motion gets the typed string verbatim — no uniqueness check and no file-name
        /// sanitising — so renaming several embedded motions at once deliberately leaves them all
        /// sharing one name, which is legal for sub-assets but makes them indistinguishable in the
        /// animator window.
        /// </para>
        /// <para>
        /// A standalone clip whose name already equals the typed name is skipped entirely, so it is
        /// never renumbered into "Name 1" by a rename that was a no-op.
        /// </para>
        /// </remarks>
        public void OnGUI()
        {
            bool confirmed = false;

            const string controlName = "Rename Field";
            GUI.SetNextControlName(controlName);
            newName = EditorGUILayout.TextField(newName);

            if (focusPending)
            {
                focusPending = false;
                GUI.FocusControl(controlName);
            }

            Event current = Event.current;
            if (current.isKey && (current.keyCode == KeyCode.Return || current.keyCode == KeyCode.KeypadEnter)
                && GUI.GetNameOfFocusedControl() == controlName)
            {
                confirmed = true;
                current.Use();
            }

            using (new GUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Cancel"))
                {
                    Close();
                }

                confirmed |= GUILayout.Button("Ok");
            }

            if (!confirmed)
            {
                return;
            }

            Motion[] targets = motions.Where(m => m != null).Distinct().ToArray();
            if (string.IsNullOrWhiteSpace(newName)) return;
            var errors = new StringBuilder();

            // Collects the clips whose requested name was already taken, to report at the end.
            StringBuilder renumbered = new StringBuilder();

            foreach (Motion motion in targets)
            {
                if (motion.name == newName) continue;
                string assetPath = AssetDatabase.GetAssetPath(motion);
                if ((motion.hideFlags & HideFlags.NotEditable) != 0 ||
                    (!string.IsNullOrEmpty(assetPath) && (!AssetDatabase.IsOpenForEdit(motion) ||
                        AssetImporter.GetAtPath(assetPath) is ModelImporter)))
                {
                    errors.AppendLine(motion.name + " is read-only.");
                    continue;
                }
                if (string.IsNullOrEmpty(assetPath) || !AssetDatabase.IsMainAsset(motion))
                {
                    Undo.RecordObject(motion, "Rename motion");
                    motion.name = newName;
                    EditorUtility.SetDirty(motion);
                }
                else
                {
                    string previousName = motion.name;
                    string uniqueName = MotionEmbedMenu.GenerateUniqueName(assetPath, newName);

                    var error = AssetDatabase.RenameAsset(assetPath, uniqueName);
                    if (!string.IsNullOrEmpty(error))
                    {
                        errors.AppendLine(previousName + ": " + error);
                        continue;
                    }
                    if (newName != uniqueName)
                    {
                        renumbered.AppendLine(previousName + " -> " + uniqueName);
                    }
                }
            }

            Close();
            if (errors.Length > 0)
                EditorUtility.DisplayDialog("Motion Rename", errors.ToString(), "OK");

            if (renumbered.Length > 0)
            {
                EditorUtility.DisplayDialog(
                    "Motion Rename",
                    $"The following clips are not embedded and have been renamed accordingly:\n{renumbered}",
                    "Ok");
            }
        }

        /// <summary>
        /// Closes the window as soon as it loses focus, discarding whatever was typed.
        /// </summary>
        /// <remarks>
        /// The window is a click-through rename prompt positioned next to the inspector, so clicking
        /// anywhere else is read as dismissing it. The cost is that the rename is lost if the user
        /// clicks away to check a name.
        /// </remarks>
        public void OnLostFocus()
        {
            Close();
        }
    }
}
