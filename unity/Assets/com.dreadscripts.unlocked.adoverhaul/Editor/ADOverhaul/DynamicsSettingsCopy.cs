// Reconstructed from: e19f263:unity/Assets/com.dreadscripts.unlocked.adoverhaul/Editor/ADOverhaul/DynamicsSettingsCopy.cs
//
// NOTES
// Dynamics component settings transfer. Local implementation without a one-to-one export mapping.
// Audit status: UNAUDITED

using UnityEditor;
using UnityEngine;

namespace DreadScripts.ADOverhaul
{
    internal static class DynamicsSettingsCopy
    {
        private static Component source;

        [MenuItem("CONTEXT/VRCPhysBone/ADOverhaul/Use as settings source")]
        [MenuItem("CONTEXT/VRCPhysBoneCollider/ADOverhaul/Use as settings source")]
        [MenuItem("CONTEXT/VRCContactSender/ADOverhaul/Use as settings source")]
        [MenuItem("CONTEXT/VRCContactReceiver/ADOverhaul/Use as settings source")]
        private static void SelectSource(MenuCommand command)
        {
            source = command.context as Component;
        }

        [MenuItem("CONTEXT/VRCPhysBone/ADOverhaul/Copy values from source", true)]
        [MenuItem("CONTEXT/VRCPhysBoneCollider/ADOverhaul/Copy values from source", true)]
        [MenuItem("CONTEXT/VRCContactSender/ADOverhaul/Copy values from source", true)]
        [MenuItem("CONTEXT/VRCContactReceiver/ADOverhaul/Copy values from source", true)]
        private static bool CanCopy(MenuCommand command)
        {
            return source && command.context && command.context != source && source.GetType() == command.context.GetType();
        }

        [MenuItem("CONTEXT/VRCPhysBone/ADOverhaul/Copy values from source")]
        [MenuItem("CONTEXT/VRCPhysBoneCollider/ADOverhaul/Copy values from source")]
        [MenuItem("CONTEXT/VRCContactSender/ADOverhaul/Copy values from source")]
        [MenuItem("CONTEXT/VRCContactReceiver/ADOverhaul/Copy values from source")]
        private static void Copy(MenuCommand command)
        {
            if (!CanCopy(command)) return;
            using (var from = new SerializedObject(source))
            using (var to = new SerializedObject(command.context))
            {
                // Keep the destination's hierarchy, collider lists and nested data.
                // Only copy top-level values, including radius curves and shape vectors.
                var property = from.GetIterator();
                bool enter = true;
                while (property.Next(enter))
                {
                    enter = false;
                    if (property.name.StartsWith("m_") || !property.editable) continue;
                    var field = source.GetType().GetField(property.name);
                    if (field == null || field.IsNotSerialized) continue;
                    switch (property.propertyType)
                    {
                        case SerializedPropertyType.Generic:
                        case SerializedPropertyType.ObjectReference:
                        case SerializedPropertyType.ExposedReference:
                        case SerializedPropertyType.ManagedReference:
                            continue;
                    }
                    to.CopyFromSerializedProperty(property);
                }
                ADOverhaul.CommitEdits(to);
            }
        }
    }
}
