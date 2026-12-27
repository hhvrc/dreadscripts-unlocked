// Shared by both tools: VRChat parameter names and collision tags used in both editors.
// Audit status: UNAUDITED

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
