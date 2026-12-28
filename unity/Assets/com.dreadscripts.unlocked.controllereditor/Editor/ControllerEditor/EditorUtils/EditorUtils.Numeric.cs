// Reconstructed from: reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/EditorUtils.cs
//
//   static Flip           -> Flip(this ref bool),                   line 2475
//   static IsBetween      -> IsBetween(this float, float, float),   line 2504
//   static IsBetween      -> IsBetween(this int, int, int),         line 2513
//   static IsValidIndex   -> IsValidIndex(this int, IList),         line 2522
//   static IsValidIndex   -> IsValidIndex(this int, Array),         line 2531
//   static IsOutside      -> IsOutside(this float, float, float),   line 2540
//   static IsOutside      -> IsOutside(this int, int, int),         line 2549
//   static RoundToNearest -> RoundToNearest(this float, int),       line 2558
//   static RoundToNearest -> RoundToNearest(this int, int),         line 2563
//
// Line numbers are relative to the decompiled snapshot at the time of the port; the type and
// member names are the durable reference.
//
// NOTES
// Numeric range and rounding helpers plus the ref-bool flip. IsBetween is inclusive at both ends.
// IsOutside is its complement except for NaN, where both can return false. It is kept as a separate method because the original
// did. RoundToNearest(float, int) rounds to the nearest int first, then hands off to
// RoundToNearest(int, int) for the multiple-of-step step, matching the chain the original had.
//
// The members' earlier obfuscated spellings, in the order listed, were AwakeResolver, MapResolver,
// ValidateResolver, CustomizeResolver, RateResolver, DestroyResolver, GetResolver, CalcResolver and
// IncludeResolver.
//
// Audit status: VERIFIED -- all nine bodies compared with the export and its IL on 2026-12-28, including
// how the float range checks treat NaN. Nothing calls either float overload: the only call sites, in the
// IL and in this package, pass ints (the condition mode and the humanoid bone index).

using System;
using System.Collections;
using UnityEngine;

namespace DreadScripts.ControllerEditor
{
    internal static partial class EditorUtils
    {
        /// <summary>True if <paramref name="value"/> lies within [<paramref name="min"/>, <paramref name="max"/>] inclusive.</summary>
        internal static bool IsBetween(this float value, float min, float max)
        {
            // Not value < min: a NaN is not between anything.
            if (!(value >= min))
            {
                return false;
            }

            return value <= max;
        }

        /// <inheritdoc cref="IsBetween(float, float, float)"/>
        internal static bool IsBetween(this int value, int min, int max)
        {
            if (value < min)
            {
                return false;
            }

            return value <= max;
        }

        /// <summary>True if <paramref name="index"/> is a valid index into <paramref name="list"/>.</summary>
        internal static bool IsValidIndex(this int index, IList list)
        {
            if (index >= 0)
            {
                return index < list.Count;
            }

            return false;
        }

        /// <summary>True if <paramref name="index"/> is a valid index into <paramref name="array"/>.</summary>
        internal static bool IsValidIndex(this int index, Array array)
        {
            if (index >= 0)
            {
                return index < array.Length;
            }

            return false;
        }

        /// <summary>Complement of <see cref="IsBetween(float, float, float)"/>: value below min or above max.</summary>
        internal static bool IsOutside(this float value, float min, float max)
        {
            if (value < min)
            {
                return true;
            }

            return value > max;
        }

        /// <summary>Complement of <see cref="IsBetween(int, int, int)"/>: value below min or above max.</summary>
        internal static bool IsOutside(this int value, int min, int max)
        {
            if (value < min)
            {
                return true;
            }

            return value > max;
        }

        /// <summary>Rounds to the nearest int, then to the nearest multiple of <paramref name="step"/>.</summary>
        internal static int RoundToNearest(this float value, int step)
        {
            return Mathf.RoundToInt(value).RoundToNearest(step);
        }

        /// <summary>Rounds <paramref name="value"/> to the nearest multiple of <paramref name="step"/>.</summary>
        internal static int RoundToNearest(this int value, int step)
        {
            return Mathf.RoundToInt((float)value / (float)step) * step;
        }

        /// <summary>Inverts the boolean in place and returns the new value.</summary>
        internal static bool Flip(this ref bool value)
        {
            return value = !value;
        }
    }
}
