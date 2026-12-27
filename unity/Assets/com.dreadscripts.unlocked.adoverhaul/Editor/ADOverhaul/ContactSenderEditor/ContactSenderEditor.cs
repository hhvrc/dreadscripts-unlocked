// Reconstructed from: reverse-engineering/export/ADOverhaul2022/DreadScripts/ADOverhaul/ADOverhaul.cs
// Historical port notes and mappings are archived at Git revision 306bc36.
// Audit status: UNAUDITED -- recheck against the export before verifying.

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
