// Reconstructed from: reverse-engineering/export/ADOverhaul2022/DreadScripts/ADOverhaul/ADOverhaul.cs
//
//   ContactReceiverEditor -> ContactReceiverEditor, lines 1696-1960
//   sectionFoldouts       -> foldouts, line 1698
//   editorOverrideEnabled -> Inspector, line 1705
//   OnInspectorGUI        -> OnInspectorGUI, line 1739
//   OnSceneGUI            -> OnSceneGUI, line 1798
//   OnEnable              -> OnEnable, line 1862
//   ConvertToSender       -> ConvertToSender, line 1874
//   ConvertToCollider     -> ConvertToCollider, line 1885
//   ToggleEditor          -> ToggleEditorOverride, line 1896
//   SetEditorOverride     -> NOT PORTED, line 1901 -- replaced by InspectorOverride.SetEnabled in ADOverhaul.InspectorInstall.cs
//   TestPage              -> NOT PORTED, line 1916 -- compiler-generated copy of the "Shape" lambda, drawn by ContactEditor.BeginContactInspector
//   InsertPage            -> DrawReceiverSection, line 1922
//   EnablePage            -> NOT PORTED, line 1944 -- compiler-generated copy of the "Filtering" lambda, drawn by ContactEditor.DrawFiltering
//   AssetPage             -> NOT PORTED, line 1956 -- accessor returning base.target, inlined as target
//
// Line numbers are relative to the decompiled snapshot at the time of the port;
// the member names are the durable reference.
//
// NOTES
// Historical port notes and mappings are archived at Git revision 306bc36.
// DrawCollisionTag, UpdateShapeCapabilities, CacheProperties and OnDisable of this class are
// claimed by ContactEditor.cs. The shape, radius, height, position, rotation and collisionTags
// property fields went with them.
// ContactReceiver in deps/vrchat has a useFaceProximity field for Box receivers. Neither the export
// nor this inspector draws it, so it is only editable through Toggle Editor. Conversion to a sender or
// collider drops the receiver-only fields in both the export and the port.
//
// DELIBERATE DEVIATION
// Licence gate. OnInspectorGUI (FlushConfiguration, the inline HMACSHA256 check and the
// EnableConfiguration fallback) and both conversion commands (MoveConfiguration) are gated in the
// export. Nothing is gated here.
// Conversions. The export body is obj.CompareVal(obj.gameObject) or obj.InvokeVal(obj.gameObject)
// followed by Undo.DestroyObjectImmediate(obj), with no shape or state check. Here both go through
// ADOEditorUtility.ReplaceContact, which refuses persistent objects, preview mode, play mode and a
// Box contact converting to a collider, wraps the pair in one Undo group, and also copies size,
// localOnly and contentTypes. The export copies the shape snapshot, collisionTags and
// rootTransform (cleared when it is the component's own transform) for To Sender, and the snapshot
// and rootTransform for To Collider.
// CanConvertContact and CanConvertCollider are menu validators with no export counterpart.
// Toggle Editor. The export keeps a static bool that starts true and flips it through
// SetEditorOverride(editorOverrideEnabled), resolving both types by name with FindType. Here the
// state is InspectorOverride.Enabled, set true by the install path. A missing SDK editor type
// throws TypeLoadException here; the export would pass null to OverrideCustomEditor.
// A failed override leaves Enabled unchanged, while the export flips its bool before the call.
//
// 2019 vs 2022
// Same statements in both builds. Differences are obfuscated names, the if/else order of the
// licence gate and the switch arm order in UpdateShapeCapabilities.
//
// Audit status: VERIFIED -- source comparison only. Every member of the export class is accounted for
// above and every statement here was compared with ADOverhaul2022 lines 1696-1960 and ADOverhaul2019
// lines 1695-1962. DrawReceiverSection matches the Receiver lambda statement for statement, OnSceneGUI
// passes kind 2 and Color.cyan, and the three Filtering toggles match in order and arguments. The menu
// paths and priorities 897, 898 and 899 match. ReplaceContact, AddShape and PhysBoneColliderSnapshot
// were compared field by field with the shipped converters and ShapeSnapshot: radius, height,
// position, rotation, shapeType, rootTransform with self mapped to null, and collisionTags between
// contacts all carry over. OverrideCustomEditor is the shipped method, and
// InspectorOverride.SetEnabled calls it with the same type pair. The differences are the deviations
// above. tests/ControllerDefaultsSmoke.cs covers both conversions and the box size. It does not check
// that tags, localOnly or contentTypes survive, and it was not run in this pass.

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
