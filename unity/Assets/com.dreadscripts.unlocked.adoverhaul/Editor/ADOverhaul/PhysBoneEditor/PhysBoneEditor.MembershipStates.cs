// Reconstructed from: reverse-engineering/export/ADOverhaul2022/DreadScripts/ADOverhaul/ADOverhaul.cs
//
//   membershipStates -> same, line 2665
//   RefreshColliderStates -> same, line 3898
//   RefreshIgnoreTransformStates -> same, line 3936
//   its cleanup half -> PruneIgnoredTransforms and FinishIgnoreSelection
//
// Line numbers are relative to the decompiled snapshot at the time of the port;
// the member names are the durable reference.
//
// DELIBERATE DEVIATION
// - RefreshMembershipStates is new. It merges the two loops at lines 3900-3933 and 3941-3974, which
//   differ only in the list read. Traced equivalent for every case: the first PhysBone writes 0 or 1,
//   a later one promotes a disagreeing entry to 2, and 2 is skipped from then on.
// - The export's RefreshIgnoreTransformStates is two unrelated routines behind one
//   isSelectingIgnoreTransforms test (line 3939): membership when selecting, list cleanup otherwise.
//   The port's method is the membership half only and runs without that test. The cleanup half
//   (lines 3977-4003) became PruneIgnoredTransforms, called from FinishIgnoreSelection.
// - Cleanup rule. The export walks each list backwards and drops an entry that is null, is the root,
//   is outside the root, or is a child of any other live entry. Because it tests against the list as
//   it stands, an entry above the root, or the root itself, also removes every valid entry that comes
//   after it. The port keeps an entry when no other ignored transform lies strictly between it and
//   the root, so list order does not matter. Both keep repeated copies of the same valid entry.
// - Cleanup write. The export mutates ignoreTransforms in place, calls EditorUtility.SetDirty on
//   every selected PhysBone whether or not anything changed, and has no Undo. The port writes through
//   EditProperty only when the list changed.
// - Log. "Optimized ignore transforms." is the export's text. The export logs only when a non-null
//   entry was dropped (flag2, line 3994); the port also logs when only null entries were dropped.
// - Null guards on the PhysBone, on ignoreTransforms and on selectedPhysBones are new. The export
//   dereferences ignoreTransforms unguarded at line 3981.
//
// 2019 vs 2022
// 2019 lines 3905 and 3943. Both methods differ only by inverted branches; the masked diff was read
// line by line and the assignments are the same in each arm.
//
// NOTES
// Cleanup runs more often than in the export, which reaches it when the inspector toggle switches
// Ignore Selection off (line 2943) and when the overlay popup picks Ignore Copy (line 3387). The port
// keeps both points and adds every other explicit exit from Ignore Selection, including Enter, Escape
// and "None", and arming Ignore Copy from the inspector. Closing the inspector cleans nothing in
// either. The decision is recorded in tests/COVERAGE.md ("Explicitly leaving ignore selection now
// prunes ...") and tests/CLEANUP.md ("Consolidated inspector and scene tool transitions").
//
// Audit status: VERIFIED -- the field and both export methods were compared with the 2022 build on
// 2026-12-28, and the 2019 IL makes the same calls and field accesses. The membership half is
// equivalent. The cleanup half differs only as listed, and all its call sites were traced. Not run
// in Unity.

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
