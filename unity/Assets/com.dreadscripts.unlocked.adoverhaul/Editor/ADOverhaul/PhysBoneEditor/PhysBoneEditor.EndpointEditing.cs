// Reconstructed from: reverse-engineering/export/ADOverhaul2022/DreadScripts/ADOverhaul/ADOverhaul.cs
//   reverse-engineering/export/ADOverhaul2019/DreadScripts/ADOverhaul/ADOverhaul.cs
//
//   ApplyEndpointOffset -> same, line 4232
//   OffsetEndpoint -> same, line 4275
//   EditProperty -> same, line 4287
//
// Line numbers are relative to the decompiled snapshot at the time of the port; the member names
// are the durable reference.
//
// DELIBERATE DEVIATION
// EditProperty commits through ADOverhaul.CommitEdits instead of calling ApplyModifiedProperties
// directly. CommitEdits makes that call, then marks preview components as unapplied and sets
// configHasUpdated so a running simulation reads the new values. The SerializedObject is also disposed, which the shipped code
// leaves to the finalizer.
//
// 2019 vs 2022
// All three bodies agree (2019 lines 4233, 4277 and 4289, named TestProducer, ResetProducer and
// GetProducer). 2019 inverts the Shift branch.
//
// NOTES
// The shipped ApplyEndpointOffset takes a ref to the capture struct _003C_003Ec__DisplayClass116_0
// (2022 line 2631). It holds the selection and the PhysBone under the handle and nothing else. Both
// are ordinary parameters here.
// The shipped branches nest as length, then Alt, then Shift. Here they are one chain: Alt or a single
// PhysBone first, then Shift, then the plain drag. The outcomes are the same in all four cases.
// The caller DrawEndpointHandles (2022 line 3513) is ported in PhysBoneEditor.Scene.cs.
// The snapshot marks OffsetEndpoint and EditProperty [CompilerGenerated] and internal. They are
// private here.
//
// Audit status: VERIFIED -- all three members and the capture struct diffed against both builds after
// the branch chain was flattened. The dragged-only, level and offset-all outcomes, the skip of the
// dragged PhysBone when levelling, the captured endpoint value and the UpdateIfRequiredOrScript,
// FindProperty, apply order match. The only differences are the two listed above.

using System;
using UnityEditor;
using UnityEngine;
using VRC.SDK3.Dynamics.PhysBone.Components;

namespace DreadScripts.ADOverhaul
{
    internal sealed partial class PhysBoneEditor
    {
        /// <summary>
        /// Applies an endpoint drag to the selection, honouring the modifier keys that decide how far
        /// the edit spreads.
        /// </summary>
        /// <param name="offset">
        /// The drag, expressed in the local space of the bone whose endpoint handle was moved. It is
        /// added to each PhysBone's <c>endpointPosition</c> as-is, which is only correct while the
        /// bones share an orientation — the same assumption the handle itself makes.
        /// </param>
        /// <param name="physBones">Every PhysBone being inspected.</param>
        /// <param name="draggedPhysBone">The one whose handle the user grabbed.</param>
        /// <remarks>
        /// With a single PhysBone selected the modifiers are irrelevant and the drag simply applies.
        /// With several: plain drag offsets every one of them by the same delta, Alt restricts the
        /// edit to the dragged PhysBone, and Shift offsets the dragged one and then assigns its
        /// resulting absolute endpoint to all the others, levelling them up rather than nudging them.
        /// <para>
        /// The dragged-only case comes first so that a single selection, or Alt, wins over Shift.
        /// </para>
        /// </remarks>
        internal static void ApplyEndpointOffset(Vector3 offset, VRCPhysBone[] physBones, VRCPhysBone draggedPhysBone)
        {
            Event current = Event.current;

            if (current.alt || physBones.Length == 1)
            {
                OffsetEndpoint(draggedPhysBone, offset);
            }
            else if (current.shift)
            {
                Vector3 endpoint = OffsetEndpoint(draggedPhysBone, offset);
                foreach (VRCPhysBone physBone in physBones)
                {
                    if (physBone != draggedPhysBone)
                    {
                        EditProperty(physBone, endpointPosition.propertyPath, delegate(SerializedProperty property)
                        {
                            property.vector3Value = endpoint;
                        });
                    }
                }
            }
            else
            {
                foreach (VRCPhysBone physBone in physBones)
                {
                    OffsetEndpoint(physBone, offset);
                }
            }
        }

        /// <summary>
        /// Adds <paramref name="offset"/> to one PhysBone's <c>endpointPosition</c> and returns the
        /// value it ended up at.
        /// </summary>
        private static Vector3 OffsetEndpoint(VRCPhysBone physBone, Vector3 offset)
        {
            Vector3 result = Vector3.zero;

            EditProperty(physBone, endpointPosition.propertyPath, delegate(SerializedProperty property)
            {
                property.vector3Value += offset;
                result = property.vector3Value;
            });

            return result;
        }

        /// <summary>
        /// Opens a <see cref="SerializedObject"/> over <paramref name="physBone"/>, hands
        /// <paramref name="edit"/> the property at <paramref name="propertyPath"/>, and applies the
        /// result.
        /// </summary>
        /// <remarks>
        /// The scene tools edit PhysBones that are not the inspected one, and so cannot reuse the
        /// editor's own <see cref="Editor.serializedObject"/>. Going through a throwaway
        /// SerializedObject per edit rather than assigning the component's fields directly is what
        /// records the change with the undo system and marks the scene dirty.
        /// </remarks>
        private static void EditProperty(VRCPhysBone physBone, string propertyPath, Action<SerializedProperty> edit)
        {
            using var serializedPhysBone = new SerializedObject(physBone);
            serializedPhysBone.UpdateIfRequiredOrScript();
            edit(serializedPhysBone.FindProperty(propertyPath));
            ADOverhaul.CommitEdits(serializedPhysBone);
        }
    }
}
