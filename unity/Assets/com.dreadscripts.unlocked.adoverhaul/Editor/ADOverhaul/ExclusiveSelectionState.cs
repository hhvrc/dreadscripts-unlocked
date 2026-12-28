// Reconstructed from: reverse-engineering/export/ADOverhaul2022/DreadScripts/ADOverhaul/ExclusiveSelectionState.cs
//   reverse-engineering/export/ADOverhaul2019/DreadScripts/ADOverhaul/ExclusiveSelectionState.cs
//
//   ExclusiveSelectionState -> ExclusiveSelectionState, lines 3-79
//   toggles                 -> count, line 5
//   activeIndex             -> activeIndex, line 7
//   .ctor(int)              -> ExclusiveSelectionState(int), line 9
//   Resize                  -> Resize, line 14
//   Select                  -> Select, line 33
//   SetSelected             -> SetSelected, line 46
//   Clear                   -> Clear, line 71
//
// Line numbers are relative to the decompiled snapshot at the time of the port;
// the member names are the durable reference.
//
// NOTES
// Only the active index was ever read. Keep the toggle count for range checks.
// Historical port notes and mappings are archived at Git revision 306bc36.
//
// DELIBERATE DEVIATION
// The export keeps a private bool[] with one true element. It is written by every member and read
// by none; only its Length is used, as the range bound. It is replaced by an int count.
// Three edges differ, none reachable from the one instance, toolModes, built with 7 and never
// resized:
// Resize. The export tests activeIndex > 0 before the range check, so index 0 survives a resize to
// 0. Here activeIndex >= count clears it. A negative count throws ArgumentOutOfRangeException here
// and OverflowException from the array allocation there.
// SetSelected. The export returns first when the index is out of range. Here an out-of-range
// index equal to activeIndex with selected false clears the selection.
// Clear. The export indexes the array with activeIndex and throws if a caller assigned the field
// a value past the end. Here it cannot throw.
//
// 2019 vs 2022
// Parameter names differ, and the two arms of the range check in Resize are written in the
// opposite order. The statements are otherwise identical.
//
// Audit status: VERIFIED -- all five members diffed statement by statement against both exports.
// For indices inside the range every member leaves activeIndex with the same value as the export:
// Select sets it; SetSelected(i, true) sets it; SetSelected(i, false) clears it only when i is the
// active index; Clear sets -1; the constructor leaves -1. The differences are the three edges
// listed under DELIBERATE DEVIATION.
namespace DreadScripts.ADOverhaul
{
    /// <summary>Tracks one selected toggle by index, or no selection.</summary>
    internal sealed class ExclusiveSelectionState
    {
        private int count;
        /// <summary>Index of the selected toggle, or -1 when nothing is selected.</summary>
        internal int activeIndex = -1;

        internal ExclusiveSelectionState(int count)
        {
            Resize(count);
        }

        /// <summary>Updates the toggle count and clears a selection that is now out of range.</summary>
        internal void Resize(int count)
        {
            if (count < 0) throw new System.ArgumentOutOfRangeException(nameof(count));
            this.count = count;
            if (activeIndex >= count) Clear();
        }

        /// <summary>Selects a valid index and ignores indices outside the current range.</summary>
        internal void Select(int index)
        {
            if (index >= 0 && index < count) activeIndex = index;
        }

        /// <summary>Selects the requested toggle or clears it if it is currently active.</summary>
        internal void SetSelected(int index, bool selected)
        {
            if (selected) Select(index);
            else if (index == activeIndex) Clear();
        }

        /// <summary>Clears the selection without changing the number of toggles.</summary>
        internal void Clear() => activeIndex = -1;
    }
}
