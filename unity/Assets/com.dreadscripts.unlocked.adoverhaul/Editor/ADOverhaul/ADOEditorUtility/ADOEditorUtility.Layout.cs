// Reconstructed from: reverse-engineering/export/ADOverhaul2022/DreadScripts/ADOverhaul/ADOEditorUtility.cs
// Historical port notes and mappings are archived at Git revision 306bc36.
// Audit status: UNAUDITED -- recheck against the export before verifying.

using System;
using UnityEditor;
using UnityEditor.AnimatedValues;
using UnityEngine;

namespace DreadScripts.ADOverhaul
{
    internal static partial class ADOEditorUtility
    {
        /// <summary>
        /// Reserves the width of one icon button without drawing anything, so a row with no icon
        /// still lines up with the rows that have one.
        /// </summary>
        internal static void IconSpacer()
        {
            GUILayout.Label(GUIContent.none, GUILayout.Width(EditorGUIUtility.singleLineHeight));
        }

        /// <summary>
        /// Draws <paramref name="content"/> inside a fade group driven by <paramref name="value"/>,
        /// skipping the group entirely when it is fully collapsed.
        /// </summary>
        /// <param name="whileFading">
        /// Extra content drawn only while the group is part-way open. For anything that must not be
        /// visible in the settled open or closed state -- a clipping mask, a spinner.
        /// </param>
        /// <remarks>
        /// The zero check is not just an optimisation: a fully faded-out group still runs its body,
        /// so skipping it avoids laying out and hit-testing hidden controls.
        /// </remarks>
        internal static void FadeGroup(this AnimBool value, Action content, Action whileFading = null)
        {
            if (value.faded == 0f)
            {
                return;
            }

            EditorGUILayout.BeginFadeGroup(value.faded);
            content();

            if (whileFading != null && value.faded > 0f && value.faded < 1f)
            {
                whileFading();
            }

            EditorGUILayout.EndFadeGroup();
        }
    }
}
