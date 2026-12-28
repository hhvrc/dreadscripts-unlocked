// Reconstructed from: reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/ControllerEditor.cs
//
//   RefreshTransitionProperties() -> RefreshTransitionProperties, line 11546
//   RebuildTransitionInspector()  -> RebuildTransitionInspector, line 13962
//   RefreshInspectorProperties()  -> dissolved into its callers, line 8415
//
// Line numbers are relative to the decompiled snapshot audited on 2026-12-27; the member names are
// the durable reference.
//
// NOTES
// RefreshInspectorProperties called RefreshStateProperties and then RefreshTransitionProperties.
// The state half (line 11343) has no counterpart here: DrawStateSection in
// ControllerEditor.StateSection.cs reads selectedStatesSerialized directly. The three export
// callers at lines 7452, 7543 and 11436 therefore call RefreshTransitionProperties in SelectionSync,
// Window and TransitionList. SelectionSync and TransitionList keep the order rebuild, then refresh.
//
// The early return, the removed SerializedObject alias, the direct array argument and the reordered
// selection branches do not change behaviour.
//
// Audit status: VERIFIED -- both declared methods were diffed statement by statement against lines
// 11551-11567 and 13967-13984 (2026-12-27): the null guard, all ten property paths and their target
// fields, and the focused, selected and mixed-value cases in priority order. All three call sites
// were followed on both sides. Source comparison only; not run in Unity.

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
