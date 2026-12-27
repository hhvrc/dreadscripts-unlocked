// Reconstructed from: reverse-engineering/export/ADOverhaul2022/DreadScripts/ADOverhaul/ExclusiveSelectionState.cs
// Only the active index was ever read. Keep the toggle count for range checks.
// Historical port notes and mappings are archived at Git revision 306bc36.
// Audit status: UNAUDITED -- recheck against the export before verifying.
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
