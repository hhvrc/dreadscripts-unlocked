// Reconstructed from: reverse-engineering/export/ADOverhaul2022/DreadScripts/ADOverhaul/ADOEditorUtility.cs
// Historical port notes and mappings are archived at Git revision 306bc36.
// Audit status: UNAUDITED -- recheck against the export before verifying.

using System;
using DreadScripts.Common;
using UnityEditor;
using UnityEngine;
using VRC.Dynamics;
using VRC.SDK3.Dynamics.PhysBone.Components;

namespace DreadScripts.ADOverhaul
{
    internal static partial class ADOEditorUtility
    {
        internal static bool CanReplaceShape(Component source, bool changeFamily)
        {
            if (!source || EditorUtility.IsPersistent(source) || !source.gameObject.scene.isLoaded ||
                ADOverhaul.isTesting || EditorApplication.isPlayingOrWillChangePlaymode) return false;
            if (!changeFamily) return true;
            // Only Sphere and Capsule are shared. Value 2 is Box on contacts and Plane on colliders.
            int shape = source is ContactBase contact ? (int)contact.shapeType : (int)((VRCPhysBoneCollider)source).shapeType;
            return shape == 0 || shape == 1;
        }

        internal static void ReplaceContact<T>(MenuCommand command) where T : Component
        {
            if (!(command.context is ContactBase source) ||
                !CanReplaceShape(source, typeof(T) == typeof(VRCPhysBoneCollider))) return;
            UndoGroup.Run(() =>
            {
                AddShape<T>(source);
                Undo.DestroyObjectImmediate(source);
            });
        }

        /// <summary>Adds a contact or PhysBone collider to the source object with Undo support, copying compatible shape settings and the root transform.</summary>
        internal static T AddShape<T>(Component source) where T : Component
        {
            var contact = source as ContactBase;
            var collider = source as VRCPhysBoneCollider;
            bool toCollider = typeof(T) == typeof(VRCPhysBoneCollider);
            if (!CanReplaceShape(source, toCollider != (collider != null)))
                throw new InvalidOperationException("Only spheres and capsules can convert between contacts and PhysBone colliders.");
            var snapshot = contact ? new PhysBoneColliderSnapshot(contact) : new PhysBoneColliderSnapshot(collider);
            var root = contact ? contact.rootTransform : collider.rootTransform;
            if (root == source.transform) root = null;
            var result = Undo.AddComponent<T>(source.gameObject);
            if (!result) throw new InvalidOperationException("Could not create the replacement component.");
            Undo.RecordObject(result, "Copy dynamics shape");
            if (result is ContactBase destination)
            {
                snapshot.ApplyTo(destination);
                destination.rootTransform = root;
                if (contact)
                {
                    using var from = new SerializedObject(contact);
                    using var to = new SerializedObject(destination);
                    foreach (var name in new[] { "collisionTags", "size", "localOnly", "contentTypes" })
                    {
                        var field = from.FindProperty(name);
                        if (field != null && to.FindProperty(name) != null)
                            to.CopyFromSerializedPropertyIfDifferent(field);
                    }
                    to.ApplyModifiedProperties();
                }
            }
            else if (result is VRCPhysBoneCollider target)
            {
                snapshot.ApplyTo(target);
                target.rootTransform = root;
            }
            else throw new InvalidOperationException("Unsupported dynamics component.");
            PrefabUtility.RecordPrefabInstancePropertyModifications(result);
            EditorUtility.SetDirty(result);
            return result;
        }
    }
}
