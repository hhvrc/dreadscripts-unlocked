// Reconstructed from: e19f263:unity/Assets/com.dreadscripts.unlocked.adoverhaul/Editor/ADOverhaul/DynamicsSettingsCopy.cs
//
// NOTES
// Dynamics component settings transfer. Local implementation without a one-to-one export mapping.
// Fields copied with the SDK in deps/vrchat. Contacts: shapeType, radius, height, size, position,
// rotation, localOnly and contentTypes, plus allowSelf, allowOthers, useFaceProximity, receiverType,
// parameter and minVelocity on receivers. Colliders: shapeType, insideBounds, radius, height,
// position, rotation, bonesAsSpheres and globalCollisionFlags. PhysBones: every public scalar, enum,
// vector, curve and string, including version, parameter, the foldout flags and the gizmo settings.
// Fields kept: rootTransform, ignoreTransforms, colliders, collisionTags and the three
// PermissionFilter structs. All but rootTransform are Generic properties.
// Gap: allowCollision, allowGrabbing and allowPosing are copied without collisionFilter, grabFilter
// and poseFilter. PermissionFilter.IsAllowed reads the filter only when the setting is Other, so a
// copied Other applies the destination's old filter. The README says nested settings stay with the
// destination, so the omission is documented, but this effect is not.
// ADOverhaul.CommitEdits passes the change on to a running simulation. Its header lists the collider and
// contact settings that still need a restart.
//
// Audit status: PARTIAL -- local feature with no body to diff. Neither ADOverhaul build contains its
// menu text or any call to CopyFromSerializedProperty. The gap was confirmed in the decompiled
// VRC.Dynamics source and needs an owner decision.
// tests/ControllerDefaultsSmoke.cs checks that a collider copy moves the radius and keeps
// rootTransform. It was not run in this pass, and contact and PhysBone copies have no test.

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
