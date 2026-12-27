// Reconstructed from: reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/ControllerEditor.cs
// Historical port notes and mappings are archived at Git revision 306bc36.
// Audit status: UNAUDITED -- recheck against the export before verifying.

using UnityEditor;

namespace DreadScripts.ControllerEditor
{
    internal partial class ControllerEditor : EditorWindow
    {
        #region Inspector property banks

        /// <summary>
        /// Re-reads the transition inspector's <see cref="SerializedProperty"/> bank from
        /// <see cref="transitionInspectorSerialized"/>.
        /// </summary>
        /// <remarks>
        /// Must run after <see cref="RebuildTransitionInspector"/> whenever that has re-pointed the
        /// SerializedObject, because the handles below are bound to the object they were taken
        /// from. Does nothing when the SerializedObject is null.
        /// </remarks>
        private static void RefreshTransitionProperties()
        {
            if (transitionInspectorSerialized == null)
            {
                return;
            }

            transitionHasExitTimeProperty = transitionInspectorSerialized.FindProperty("m_HasExitTime");
            transitionExitTimeProperty = transitionInspectorSerialized.FindProperty("m_ExitTime");
            transitionHasFixedDurationProperty = transitionInspectorSerialized.FindProperty("m_HasFixedDuration");
            transitionDurationProperty = transitionInspectorSerialized.FindProperty("m_TransitionDuration");
            transitionOffsetProperty = transitionInspectorSerialized.FindProperty("m_TransitionOffset");
            transitionInterruptionSourceProperty = transitionInspectorSerialized.FindProperty("m_InterruptionSource");
            transitionOrderedInterruptionProperty = transitionInspectorSerialized.FindProperty("m_OrderedInterruption");
            transitionCanTransitionToSelfProperty = transitionInspectorSerialized.FindProperty("m_CanTransitionToSelf");
            transitionSoloProperty = transitionInspectorSerialized.FindProperty("m_Solo");
            transitionMuteProperty = transitionInspectorSerialized.FindProperty("m_Mute");
        }

        /// <summary>
        /// Points <see cref="transitionInspectorSerialized"/> at whatever the transition inspector
        /// should currently be editing.
        /// </summary>
        /// <remarks>
        /// <para>
        /// Three cases, in priority order. A focused transition wins outright and is edited alone.
        /// Otherwise the inspector multi-edits every selected state transition. With neither, it
        /// falls back to <see cref="mixedValueTransitionSerialized"/> -- the pair of throwaway
        /// transitions built to disagree on every field, so that a disabled inspector shows every
        /// row as a mixed value instead of showing one arbitrary transition's settings.
        /// </para>
        /// <para>
        /// This invalidates the transition property bank, so <see cref="RefreshTransitionProperties"/>
        /// has to run afterwards.
        /// </para>
        /// </remarks>
        private static void RebuildTransitionInspector()
        {
            if (focusedTransition.transition != null)
            {
                transitionInspectorSerialized = new SerializedObject(focusedTransition.transition);
            }
            else if (selectedStateTransitions.Count > 0)
            {
                transitionInspectorSerialized = new SerializedObject(selectedStateTransitions.ToArray());
            }
            else
            {
                transitionInspectorSerialized = mixedValueTransitionSerialized;
            }
        }

        #endregion
    }
}
