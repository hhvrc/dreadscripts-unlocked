// Shared by both tools: VRChat parameter names and collision tags used in both editors.
// Reconstructed from: reverse-engineering/export/ADOverhaul2022/DreadScripts/ADOverhaul/ADOEditorUtility.cs
//   reservedAvatarParameters -> DynamicsParameters, line 1747
//   defaultCollisionTags -> CollisionTags, line 1754
//
// Reconstructed from: reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/EditorUtils.cs
//   reservedAvatarParameters -> ControllerParameters, line 2091
//   defaultCollisionTags -> CollisionTags, line 2098
//
// Line numbers are relative to the decompiled snapshot at the time of the port;
// the member names are the durable reference.
//
// DELIBERATE DEVIATION
// The arrays are exposed as read-only lists. Controller Editor's 28 names are built from the 23
// ADOverhaul names plus the five scaling names. No shipped caller writes to any of the arrays.
//
// 2019 vs 2022
// Both ADOverhaul arrays are identical (2019 lines 1834 and 1841).
//
// NOTES
// Callers only use Contains, Except and Select, so the collection type does not affect them. The
// ADOverhaul tag and parameter tables (ADOverhaul.cs lines 6130 and 6139) use the same lists in the
// same way. Nothing in the Controller Editor export reads its copy of the collision tags.
//
// Audit status: VERIFIED -- all four shipped 2022 and Controller Editor arrays were compared by
// script with the port. Every string, its order and the counts (23, 28 and 23) match.

using System;
using System.Collections.Generic;
using System.Linq;

namespace DreadScripts.Common
{
    // Preserve each export's reserved names. Only Controller Editor includes avatar scaling.
    internal static class AvatarVocabulary
    {
        /// <summary>Built-in avatar parameter names reserved by ADOverhaul, excluding the controller-only scaling parameters.</summary>
        internal static readonly IReadOnlyList<string> DynamicsParameters = Array.AsReadOnly(new[]
        {
            "IsLocal", "Viseme", "Voice", "GestureLeft", "GestureRight", "GestureLeftWeight",
            "GestureRightWeight", "AngularY", "VelocityX", "VelocityY", "VelocityZ",
            "VelocityMagnitude", "Upright", "Grounded", "Seated", "AFK", "TrackingType", "VRMode",
            "MuteSelf", "InStation", "Earmuffs", "IsOnFriendsList", "AvatarVersion"
        });

        internal static readonly IReadOnlyList<string> ControllerParameters = Array.AsReadOnly(
            DynamicsParameters.Concat(new[]
            {
                "ScaleModified", "ScaleFactor", "ScaleFactorInverse", "EyeHeightAsMeters", "EyeHeightAsPercent"
            }).ToArray());

        /// <summary>Built-in contact tags, including side-specific hand, foot and finger tags.</summary>
        internal static readonly IReadOnlyList<string> CollisionTags = Array.AsReadOnly(new[]
        {
            "Head", "Torso", "Hand", "Foot", "Finger", "FingerIndex", "FingerMiddle", "FingerRing",
            "FingerLittle", "HandL", "FootL", "FingerL", "FingerIndexL", "FingerMiddleL",
            "FingerRingL", "FingerLittleL", "HandR", "FootR", "FingerR", "FingerIndexR",
            "FingerMiddleR", "FingerRingR", "FingerLittleR"
        });
    }
}
