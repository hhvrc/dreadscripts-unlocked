// Reconstructed from: reverse-engineering/export/ADOverhaul2022/DreadScripts/ADOverhaul/ADOEditorUtility.cs
//   reverse-engineering/export/ADOverhaul2019/DreadScripts/ADOverhaul/ADOEditorUtility.cs
//
//   Toggle -> same, line 2335
//   ForEach -> same, line 2393
//   And -> same, line 2401
//
// Line numbers are relative to the decompiled snapshot at the time of the port; the member names
// are the durable reference.
//
// 2019 vs 2022
// All three bodies agree (2019 lines 2418, 2476 and 2484). 2019 names And as ReadManager.
//
// NOTES
// CastOrGetComponent and GetFlags (2022 lines 2369 and 2383) used to be ported here as As and
// GetFlags. They were removed from this file. Callers now use Common.DropArea.AsComponentOrAsset and
// Common.EnumExtensions.GetFlags, which carry their own audit status.
//
// Audit status: VERIFIED -- the three remaining methods diffed in full against both builds. Their
// code is unchanged since the earlier sign-off. The only code change was the removal of the two
// methods named above.

using System;
using System.Collections.Generic;

namespace DreadScripts.ADOverhaul
{
    internal static partial class ADOEditorUtility
    {
        /// <summary>Flips <paramref name="value"/> in place and returns its new state.</summary>
        /// <remarks>
        /// Lets a toggle be flipped and acted on in one expression -- <c>if (flag.Toggle())</c> --
        /// which is why it takes a <c>ref</c> rather than returning a new value.
        /// </remarks>
        internal static bool Toggle(this ref bool value)
        {
            return value = !value;
        }

        /// <summary>Runs <paramref name="action"/> for each element, eagerly.</summary>
        /// <remarks>
        /// Unlike the LINQ operators this is not deferred: it enumerates on call. There is no
        /// <c>Select</c>-style counterpart in the shipped build.
        /// </remarks>
        internal static void ForEach<T>(this IEnumerable<T> source, Action<T> action)
        {
            foreach (T item in source)
            {
                action(item);
            }
        }

        /// <summary>
        /// A predicate that holds only when both <paramref name="predicate"/> and
        /// <paramref name="other"/> hold.
        /// </summary>
        /// <remarks>
        /// For building up a filter across call sites that each know about one condition -- the
        /// drag-and-drop and object-picker helpers both take a single <c>Func&lt;T, bool&gt;</c>.
        /// Neither operand is null-checked, so both must be non-null.
        /// </remarks>
        public static Func<T, bool> And<T>(this Func<T, bool> predicate, Func<T, bool> other)
        {
            return arg => predicate(arg) && other(arg);
        }
    }
}
