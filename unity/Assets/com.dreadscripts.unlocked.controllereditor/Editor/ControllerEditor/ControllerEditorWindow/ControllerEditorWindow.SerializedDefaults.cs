// Reconstructed from: reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/ControllerEditor.cs
//   ControllerEditorWindow.DeleteTests -> RebuildTransitionSerializedObject, line 3853
//   ControllerEditorWindow.CreateTests -> RebuildStateSerializedObject,      line 3875
// Line numbers are relative to the decompiled snapshot at the time of the port; the member names
// are the durable reference. See ControllerEditorWindow.cs for the full member map.
//
// Audit status: UNAUDITED

using UnityEditor;
using UnityEditor.Animations;

namespace DreadScripts.ControllerEditor
{
    internal partial class ControllerEditorWindow
    {
        /// <summary>
        /// Rebinds every <see cref="SerializedProperty"/> the transition-defaults tab draws, after
        /// the template transition has been created or replaced.
        /// </summary>
        internal static void RebuildTransitionSerializedObject()
        {
            if (EditorSettings.Instance.defaultTransition == null)
            {
                EditorSettings.Instance.defaultTransition = new AnimatorStateTransition();
            }

            EditorSettings.Instance.defaultTransition.hideFlags = UnityEngine.HideFlags.HideAndDontSave;
            transitionObject?.Dispose();
            transitionObject = new SerializedObject(EditorSettings.Instance.defaultTransition);
            transitionSolo = transitionObject.FindProperty("m_Solo");
            transitionMute = transitionObject.FindProperty("m_Mute");
            transitionDuration = transitionObject.FindProperty("m_TransitionDuration");
            transitionOffset = transitionObject.FindProperty("m_TransitionOffset");

            transitionExitTime = transitionObject.FindProperty("m_ExitTime");
            transitionHasExitTime = transitionObject.FindProperty("m_HasExitTime");
            transitionHasFixedDuration = transitionObject.FindProperty("m_HasFixedDuration");
            transitionInterruptionSource = transitionObject.FindProperty("m_InterruptionSource");
            transitionOrderedInterruption = transitionObject.FindProperty("m_OrderedInterruption");
            transitionCanTransitionToSelf = transitionObject.FindProperty("m_CanTransitionToSelf");
        }

        /// <summary>
        /// Rebinds every <see cref="SerializedProperty"/> the state-defaults tab draws, after the
        /// template state has been created or replaced.
        /// </summary>
        /// <remarks>
        /// The rename step exists because a template created from scratch elsewhere in the tool
        /// carries whatever name Unity gave it. <c>requiresStateRename</c> is a one-shot flag: it is
        /// set when a template is made and cleared here, and the write is applied
        /// <em>without</em> undo, so the rename never appears as a user edit that Ctrl+Z could take
        /// back to a name the user never chose.
        /// </remarks>
        internal static void RebuildStateSerializedObject()
        {
            if (EditorSettings.Instance.defaultState == null)
            {
                EditorSettings.Instance.defaultState = new AnimatorState
                {
                    name = "New State"
                };
            }

            EditorSettings.Instance.defaultState.hideFlags = UnityEngine.HideFlags.HideAndDontSave;
            stateObject?.Dispose();
            stateObject = new SerializedObject(EditorSettings.Instance.defaultState);
            stateName = stateObject.FindProperty("m_Name");

            if (stateName != null && EditorSettings.Instance.requiresStateRename)
            {
                stateName.stringValue = "New State";
                EditorSettings.Instance.requiresStateRename.value = false;
                stateObject.ApplyModifiedPropertiesWithoutUndo();
            }

            stateSpeed = stateObject.FindProperty("m_Speed");
            stateCycleOffset = stateObject.FindProperty("m_CycleOffset");
            stateIkOnFeet = stateObject.FindProperty("m_IKOnFeet");
            stateWriteDefaults = stateObject.FindProperty("m_WriteDefaultValues");
            stateMirror = stateObject.FindProperty("m_Mirror");
            stateSpeedParameterActive = stateObject.FindProperty("m_SpeedParameterActive");
            stateMirrorParameterActive = stateObject.FindProperty("m_MirrorParameterActive");
            stateCycleOffsetParameterActive = stateObject.FindProperty("m_CycleOffsetParameterActive");
            stateTimeParameterActive = stateObject.FindProperty("m_TimeParameterActive");
            stateMotion = stateObject.FindProperty("m_Motion");
            stateTag = stateObject.FindProperty("m_Tag");
            stateSpeedParameter = stateObject.FindProperty("m_SpeedParameter");
            stateMirrorParameter = stateObject.FindProperty("m_MirrorParameter");
            stateCycleOffsetParameter = stateObject.FindProperty("m_CycleOffsetParameter");
            stateTimeParameter = stateObject.FindProperty("m_TimeParameter");
        }
    }
}
