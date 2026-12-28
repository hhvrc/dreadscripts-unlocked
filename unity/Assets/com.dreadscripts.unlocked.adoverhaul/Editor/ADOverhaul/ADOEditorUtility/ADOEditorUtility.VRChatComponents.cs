// Reconstructed from: reverse-engineering/export/ADOverhaul2022/DreadScripts/ADOverhaul/ADOEditorUtility.cs
//   reverse-engineering/export/ADOverhaul2019/DreadScripts/ADOverhaul/ADOEditorUtility.cs
//
//   CompareVal -> AddShape, line 3537
//   VerifyVal -> AddShape, line 3550
//   SetVal -> AddShape, line 3562
//   SortVal -> AddShape, line 3575
//   InvokeVal -> AddShape, line 3587
//   CustomizeVal -> AddShape, line 3599
//
// Line numbers are relative to the decompiled snapshot at the time of the port; the member names
// are the durable reference.
//
// DELIBERATE DEVIATION
// One generic method replaces the six converters. CanReplaceShape rejects assets, unloaded scenes, test
// mode and play mode. The shipped menu commands had only a license check. It also rejects shape value 2
// between contacts and colliders, which the SDK defines as Box and Plane respectively. The shipped
// converters cast that value across.
// Contact conversions also copy size, localOnly and contentTypes. Collision tags are copied through
// serialization, where the shipped code assigned the same list instance to both components.
// ReplaceContact wraps the add and delete in UndoGroup. AddShape records prefab overrides.
//
// 2019 vs 2022
// The six converters agree (2019 lines 3611, 3624, 3636, 3649, 3661 and 3673). ShapeSnapshot names its
// typed copy method ApplyTo in 2019 and Apply in 2022, with the same bodies.
//
// Audit status: PARTIAL -- all six converters, their menu callers and ShapeSnapshot match both builds
// apart from the deviations above. tests/PORT-AUDIT.md records the Box and Plane guard and the extra
// contact fields. tests/COVERAGE.md ("Original DLL comparison") records an earlier run in which all six
// conversions matched the original on output type, location, radius, collider reference count and Undo.
// Open: no reason is recorded for refusing conversions in Play Mode, which the original allowed. Also
// untested: rollback after a failed conversion, prefab instances, and collision tags after a
// conversion. Those copies and Undo calls end in native Unity code.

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
