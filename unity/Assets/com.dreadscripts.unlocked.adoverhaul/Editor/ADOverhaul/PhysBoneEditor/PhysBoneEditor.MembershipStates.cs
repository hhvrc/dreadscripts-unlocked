// Reconstructed from: reverse-engineering/export/ADOverhaul2022/DreadScripts/ADOverhaul/ADOverhaul.cs
//
// NOTES
// Reference: ADOverhaul2022, PhysBoneEditor.RefreshIgnoreTransformStates.
// Keep cleanup separate from membership refresh, which also runs on repaint.
// Audit status: UNAUDITED

using System;
using System.Collections.Generic;
using UnityEngine;
using VRC.Dynamics;
using VRC.SDK3.Dynamics.PhysBone.Components;

using DreadScripts.Common;

namespace DreadScripts.ADOverhaul
{
    internal sealed partial class PhysBoneEditor
    {
        /// <summary>
        /// Per-entry membership of the scene list the armed selection tool is working over —
        /// <see cref="sceneColliders"/> for the collider tools, <see cref="candidateTransforms"/>
        /// for the ignore-transform tools — across the whole of <see cref="selectedPhysBones"/>.
        /// </summary>
        /// <remarks>
        /// Three states: 0 for "in none of the selected PhysBones", 1 for "in all of them", 2 for
        /// "in some but not all". The scene handles colour themselves by this value, which is what
        /// gives a multi-selection a visible mixed state instead of silently showing the first
        /// PhysBone's answer.
        /// <para>
        /// A byte array rather than an enum array because it indexes straight into the settings'
        /// three-colour table.
        /// </para>
        /// </remarks>
        private static byte[] membershipStates;

        /// <summary>
        /// Recomputes <see cref="membershipStates"/> over <see cref="sceneColliders"/>, for the
        /// Collision Selection handles.
        /// </summary>
        private static void RefreshColliderStates() =>
            RefreshMembershipStates<VRCPhysBoneColliderBase>(sceneColliders, bone => bone.colliders);

        /// <summary>
        /// Recomputes <see cref="membershipStates"/> over <see cref="candidateTransforms"/>, for the
        /// Ignore Selection handles.
        /// </summary>
        private static void RefreshIgnoreTransformStates() =>
            RefreshMembershipStates<Transform>(candidateTransforms, bone => bone.ignoreTransforms);

        /// <remarks>
        /// The first PhysBone establishes the baseline; any later disagreement promotes an entry to
        /// 2. That state is absorbing, so the entry is skipped for the rest of the pass.
        /// </remarks>
        private static void RefreshMembershipStates<T>(T[] candidates, Func<VRCPhysBone, List<T>> getMembers)
        {
            membershipStates = new byte[candidates.Length];

            bool isFirstPhysBone = true;
            foreach (VRCPhysBone physBone in selectedPhysBones)
            {
                List<T> members = getMembers(physBone);
                for (int i = 0; i < membershipStates.Length; i++)
                {
                    if (membershipStates[i] == 2)
                    {
                        continue;
                    }

                    byte state = (byte)(members != null && members.Contains(candidates[i]) ? 1 : 0);
                    if (isFirstPhysBone)
                    {
                        membershipStates[i] = state;
                    }
                    else if (membershipStates[i] != state)
                    {
                        membershipStates[i] = 2;
                    }
                }

                isFirstPhysBone = false;
            }
        }

        // Ignore lists belong to individual bones, even during multi-edit. A
        // discarded root or out-of-tree entry must not hide a valid descendant.
        internal static bool PruneIgnoredTransforms(VRCPhysBone bone)
        {
            if (!bone || bone.ignoreTransforms == null || bone.ignoreTransforms.Count == 0) return false;
            var root = bone.rootTransform ? bone.rootTransform : bone.transform;
            var ignored = new HashSet<Transform>(bone.ignoreTransforms);
            var keep = new List<Transform>();
            foreach (var item in bone.ignoreTransforms)
            {
                if (!item || item == root || !item.IsChildOf(root)) continue;
                var parent = item.parent;
                while (parent && parent != root && !ignored.Contains(parent)) parent = parent.parent;
                if (parent == root) keep.Add(item);
            }
            if (keep.Count == bone.ignoreTransforms.Count) return false;
            EditProperty(bone, "ignoreTransforms", list =>
            {
                list.arraySize = keep.Count;
                for (int i = 0; i < keep.Count; i++)
                    list.GetArrayElementAtIndex(i).objectReferenceValue = keep[i];
            });
            return true;
        }

        private static void FinishIgnoreSelection()
        {
            if (selectedPhysBones == null) return;
            bool changed = false;
            foreach (var bone in selectedPhysBones) changed |= PruneIgnoredTransforms(bone);
            if (changed) EditorLog.ADOverhaul.Write("Optimized ignore transforms.");
        }
    }
}
