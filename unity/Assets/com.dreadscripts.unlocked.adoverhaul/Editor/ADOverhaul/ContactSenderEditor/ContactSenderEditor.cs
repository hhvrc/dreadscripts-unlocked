// Reconstructed from: reverse-engineering/export/ADOverhaul2022/DreadScripts/ADOverhaul/ADOverhaul.cs
//
//   ContactSenderEditor   -> ContactSenderEditor, lines 1962-2159
//   sectionFoldouts       -> foldouts, line 1964
//   editorOverrideEnabled -> Inspector, line 1970
//   OnInspectorGUI        -> OnInspectorGUI, line 1992
//   OnSceneGUI            -> OnSceneGUI, line 2028
//   OnEnable              -> OnEnable, line 2086
//   ConvertToReceiver     -> ConvertToReceiver, line 2098
//   ConvertToCollider     -> ConvertToCollider, line 2109
//   ToggleEditor          -> ToggleEditorOverride, line 2120
//   SetEditorOverride     -> NOT PORTED, line 2125 -- replaced by InspectorOverride.SetEnabled in ADOverhaul.InspectorInstall.cs
//   CustomizeProperty     -> NOT PORTED, line 2140 -- compiler-generated copy of the "Shape" lambda, drawn by ContactEditor.BeginContactInspector
//   ConcatProperty        -> NOT PORTED, line 2146 -- compiler-generated copy of the "Filtering" lambda, drawn by ContactEditor.DrawFiltering
//   LogoutProperty        -> NOT PORTED, line 2155 -- accessor returning base.target, inlined as target
//
// Line numbers are relative to the decompiled snapshot at the time of the port;
// the member names are the durable reference.
//
// NOTES
// Historical port notes and mappings are archived at Git revision 306bc36.
// DrawCollisionTag, UpdateShapeCapabilities, CacheProperties and OnDisable of this class are
// claimed by ContactEditor.cs, along with the seven SerializedProperty fields and the list field.
//
// DELIBERATE DEVIATION
// Licence gate. OnInspectorGUI (FlushConfiguration, the inline HMACSHA256 check and the
// EnableConfiguration fallback) and both conversion commands (MoveConfiguration) are gated in the
// export. Nothing is gated here.
// Conversions. The export body is obj.SetVal(obj.gameObject) or obj.CustomizeVal(obj.gameObject)
// followed by Undo.DestroyObjectImmediate(obj), with no shape or state check. Here both go through
// ADOEditorUtility.ReplaceContact, which refuses persistent objects, preview mode, play mode and a
// Box contact converting to a collider, wraps the pair in one Undo group, and also copies size,
// localOnly and contentTypes.
// CanConvertContact and CanConvertCollider are menu validators with no export counterpart.
// Toggle Editor. The export keeps a static bool that starts true and flips it through
// SetEditorOverride(editorOverrideEnabled). Here the state is InspectorOverride.Enabled.
// A failed override leaves Enabled unchanged, while the export flips its bool before the call.
// Filtering. The export draws only the avatar selector and the tag list. The shared DrawFiltering
// also draws contentTypes and localOnly when the SDK has them.
// ContactBase in deps/vrchat declares both, so both appear for senders with that SDK.
//
// 2019 vs 2022
// Same statements in both builds. Differences are obfuscated names and the if/else order of the
// licence gate.
//
// Audit status: VERIFIED -- source comparison only. Every member of the export class is accounted for
// above and every statement here was compared with ADOverhaul2022 lines 1962-2159 and ADOverhaul2019
// lines 1964-2164. OnInspectorGUI draws Shape then Filtering from two foldouts that start open and
// closed, and OnSceneGUI passes kind 1 and Color.yellow. The menu paths and priorities 897, 898 and
// 899 match. ReplaceContact, AddShape and PhysBoneColliderSnapshot were compared field by field with
// the shipped converters and ShapeSnapshot: radius, height, position, rotation, shapeType,
// rootTransform with self mapped to null, and collisionTags between contacts all carry over.
// OverrideCustomEditor is the shipped method, and InspectorOverride.SetEnabled calls it with the same
// type pair. The differences are the deviations above. tests/ControllerDefaultsSmoke.cs covers both
// conversions, the box refusal, the box size and Undo of the collider conversion. It does not check
// that tags, localOnly or contentTypes survive, and it was not run in this pass.

using UnityEditor;
using UnityEditor.AnimatedValues;
using UnityEngine;
using VRC.SDK3.Dynamics.Contact.Components;

namespace DreadScripts.ADOverhaul
{
    /// <summary>ADOverhaul's replacement inspector for <see cref="VRCContactSender"/>.</summary>
    internal sealed class ContactSenderEditor : ContactEditor
    {
        /// <summary>
        /// Expansion animation for the "Shape" and "Filtering" sections, in that order. Shape starts
        /// open, Filtering closed.
        /// </summary>
        private static readonly AnimBool[] foldouts = { new AnimBool(true), new AnimBool() };

        internal static readonly InspectorOverride Inspector = new InspectorOverride(typeof(VRCContactSender), typeof(ContactSenderEditor));

        public override void OnInspectorGUI()
        {
            BeginContactInspector(foldouts[0]);
            DrawFiltering(foldouts[1]);
            EndContactInspector(ToggleEditorOverride);
        }

        /// <summary>Draws the sender's shape handles in the scene view. Component kind 1.</summary>
        private void OnSceneGUI()
        {
            ADOverhaul.DrawShapeHandles(target, targets, 1, Color.yellow);
        }

        private void OnEnable()
        {
            BeginContactSession(foldouts);
        }

        [MenuItem("CONTEXT/VRCContactSender/ADOverhaul/To Receiver", true)]
        private static bool CanConvertContact(MenuCommand command) =>
            ADOEditorUtility.CanReplaceShape(command.context as VRCContactSender, false);

        [MenuItem("CONTEXT/VRCContactSender/ADOverhaul/To Collider", true)]
        private static bool CanConvertCollider(MenuCommand command) =>
            ADOEditorUtility.CanReplaceShape(command.context as VRCContactSender, true);

        [MenuItem("CONTEXT/VRCContactSender/ADOverhaul/To Receiver", false, 897)]
        private static void ConvertToReceiver(MenuCommand command) =>
            ADOEditorUtility.ReplaceContact<VRCContactReceiver>(command);

        [MenuItem("CONTEXT/VRCContactSender/ADOverhaul/To Collider", false, 898)]
        private static void ConvertToCollider(MenuCommand command) =>
            ADOEditorUtility.ReplaceContact<VRC.SDK3.Dynamics.PhysBone.Components.VRCPhysBoneCollider>(command);

        [MenuItem("CONTEXT/VRCContactSender/ADOverhaul/Toggle Editor", false, 899)]
        private static void ToggleEditorOverride()
        {
            Inspector.SetEnabled(!Inspector.Enabled);
        }
    }
}
