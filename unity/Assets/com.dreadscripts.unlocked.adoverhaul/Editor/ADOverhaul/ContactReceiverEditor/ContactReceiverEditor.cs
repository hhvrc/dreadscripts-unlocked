// Reconstructed from: reverse-engineering/export/ADOverhaul2022/DreadScripts/ADOverhaul/ADOverhaul.cs
// Historical port notes and mappings are archived at Git revision 306bc36.
// Audit status: UNAUDITED -- recheck against the export before verifying.

using UnityEditor;
using UnityEditor.AnimatedValues;
using UnityEngine;
using VRC.Dynamics;
using VRC.SDK3.Dynamics.Contact.Components;

namespace DreadScripts.ADOverhaul
{
    /// <summary>ADOverhaul's replacement inspector for <see cref="VRCContactReceiver"/>.</summary>
    internal sealed class ContactReceiverEditor : ContactEditor
    {
        /// <summary>
        /// Expansion animation for the "Shape", "Receiver" and "Filtering" sections, in that order.
        /// Shape starts open, the other two closed.
        /// </summary>
        private static readonly AnimBool[] foldouts = { new AnimBool(true), new AnimBool(), new AnimBool() };

        internal static readonly InspectorOverride Inspector = new InspectorOverride(typeof(VRCContactReceiver), typeof(ContactReceiverEditor));

        private SerializedProperty minVelocity;
        private SerializedProperty allowSelf;
        private SerializedProperty allowOthers;
        private SerializedProperty localOnly;
        private SerializedProperty receiverType;
        private SerializedProperty parameter;

        public override void OnInspectorGUI()
        {
            BeginContactInspector(foldouts[0]);
            allowSelf = serializedObject.FindProperty("allowSelf");
            allowOthers = serializedObject.FindProperty("allowOthers");
            localOnly = serializedObject.FindProperty("localOnly");
            receiverType = serializedObject.FindProperty("receiverType");
            parameter = serializedObject.FindProperty("parameter");
            minVelocity = serializedObject.FindProperty("minVelocity");

            ADOverhaul.DrawFoldoutBox("Receiver", foldouts[1], null, DrawReceiverSection);
            DrawFiltering(foldouts[2], () =>
            {
                ADOverhaul.DrawPropertyToggleButton(allowSelf, allowSelf.GetContent(), null);
                ADOverhaul.DrawPropertyToggleButton(allowOthers, allowOthers.GetContent(), null);
                ADOverhaul.DrawPropertyToggleButton(localOnly, localOnly.GetContent(), null);
            });
            EndContactInspector(ToggleEditorOverride);
        }

        /// <summary>
        /// Receiver type, the driven animator parameter, the velocity threshold where it applies, and
        /// -- while playing -- the parameter's live value.
        /// </summary>
        private void DrawReceiverSection()
        {
            ADOverhaul.DrawTargetAvatarSelector();
            EditorGUILayout.PropertyField(receiverType);
            ADOverhaul.DrawAvatarParameterField(parameter);

            // minVelocity only means anything to the OnEnter receiver type (index 1); a disagreeing
            // multi-selection shows it too, since one of them may be that type.
            if (receiverType.hasMultipleDifferentValues || receiverType.enumValueIndex == 1)
            {
                EditorGUILayout.PropertyField(minVelocity);
            }

            ContactReceiver receiver = target as ContactReceiver;
            if (receiver == null
                || !Application.isPlaying
                || serializedObject.isEditingMultipleObjects
                || string.IsNullOrEmpty(receiver.parameter))
            {
                return;
            }

            EditorGUI.indentLevel++;
            using (new EditorGUI.DisabledScope(true))
            {
                EditorGUILayout.FloatField(receiver.parameter, receiver.paramValue);
            }

            EditorGUI.indentLevel--;
        }

        /// <summary>Draws the receiver's shape handles in the scene view. Component kind 2.</summary>
        private void OnSceneGUI()
        {
            ADOverhaul.DrawShapeHandles(target, targets, 2, Color.cyan);
        }

        private void OnEnable()
        {
            BeginContactSession(foldouts);
        }

        [MenuItem("CONTEXT/VRCContactReceiver/ADOverhaul/To Sender", true)]
        private static bool CanConvertContact(MenuCommand command) =>
            ADOEditorUtility.CanReplaceShape(command.context as VRCContactReceiver, false);

        [MenuItem("CONTEXT/VRCContactReceiver/ADOverhaul/To Collider", true)]
        private static bool CanConvertCollider(MenuCommand command) =>
            ADOEditorUtility.CanReplaceShape(command.context as VRCContactReceiver, true);

        [MenuItem("CONTEXT/VRCContactReceiver/ADOverhaul/To Sender", false, 897)]
        private static void ConvertToSender(MenuCommand command) =>
            ADOEditorUtility.ReplaceContact<VRCContactSender>(command);

        [MenuItem("CONTEXT/VRCContactReceiver/ADOverhaul/To Collider", false, 898)]
        private static void ConvertToCollider(MenuCommand command) =>
            ADOEditorUtility.ReplaceContact<VRC.SDK3.Dynamics.PhysBone.Components.VRCPhysBoneCollider>(command);

        [MenuItem("CONTEXT/VRCContactReceiver/ADOverhaul/Toggle Editor", false, 899)]
        private static void ToggleEditorOverride()
        {
            Inspector.SetEnabled(!Inspector.Enabled);
        }
    }
}
