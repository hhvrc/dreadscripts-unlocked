// Reconstructed from: reverse-engineering/export/ADOverhaul2022/DreadScripts/ADOverhaul/ADOverhaul.cs
//   reverse-engineering/export/ADOverhaul2019/DreadScripts/ADOverhaul/ADOverhaul.cs
//
//   editedBindingIndex -> same, line 2793
//   toolModes -> same, line 2795
//   toolModeNames -> same, line 2797
//   activeBinding -> same, line 2810
//   isEditingProperty -> same, line 2820
//   isEditingEndpoints -> same, line 2830
//   SetEditingEndpoints -> isEditingEndpoints, line 2836
//   isSelectingIgnoreTransforms -> same, line 2842
//   SetSelectingIgnoreTransforms -> isSelectingIgnoreTransforms, line 2848
//   isCopyingIgnoreTransforms -> same, line 2854
//   SetCopyingIgnoreTransforms -> isCopyingIgnoreTransforms, line 2860
//   isSelectingColliders -> same, line 2866
//   SetSelectingColliders -> isSelectingColliders, line 2872
//   isCopyingColliders -> same, line 2878
//   SetCopyingColliders -> isCopyingColliders, line 2884
//   SetPropertyEditTarget -> same, line 3857
//   ExitTool -> same, line 3872
//
// Line numbers are relative to the decompiled snapshot at the time of the port; the member names
// are the durable reference.
//
// DELIBERATE DEVIATION
// SetToolMode is new. All five setters and both branches of SetPropertyEditTarget go through it. The
// shipped setters call toolModes.SetSelected directly, and SetPropertyEditTarget arms with Select(6).
// SetToolMode returns early when the requested state is already current. In the shipped
// ExclusiveSelectionState those calls leave activeIndex unchanged, so the mode outcome is the same.
// Before a real change SetToolMode calls FinishIgnoreSelection when Ignore Selection is active or
// Ignore Copy is being armed. The shipped build prunes in the else branch of
// RefreshIgnoreTransformStates (2022 line 3936), reached when the inspector toggle leaves Ignore
// Selection (line 2943) or the overlay popup picks Ignore Copy (line 3387). Both points are kept. The
// port also prunes on every other mode change that leaves Ignore Selection and when the inspector
// arms Ignore Copy. tests/CLEANUP.md ("Consolidated inspector and scene tool transitions" and
// "restored direct Ignore Copy entry cleanup") and tests/COVERAGE.md record the decision.
//
// DEOBF-BUG
// The [SpecialName] methods are property accessors the decompiler did not recombine. They are
// properties here. activeBinding and isEditingProperty have no setter in either build.
//
// 2019 vs 2022
// Every member agrees, including the seven mode names and their order (2019 lines 2797-2888, 3864
// and 3879).
//
// Audit status: VERIFIED -- every member compared with both builds on 2026-12-28. The fields, getters,
// mode index each setter writes, both branches of SetPropertyEditTarget with its trailing
// SceneView.RepaintAll, and ExitTool match. SetToolMode gives the same mode as the shipped
// ExclusiveSelectionState for every requested state. The extra prune points are the only difference.
// Not run in Unity.

using UnityEditor;

namespace DreadScripts.ADOverhaul
{
    internal sealed partial class PhysBoneEditor
    {
        /// <summary>
        /// Which of the scene-view tools is armed, if any. Index 0 is the inert "None" entry, so an
        /// <c>activeIndex</c> of 0 or below means no tool is running.
        /// </summary>
        /// <remarks>
        /// The tools are mutually exclusive because they all claim scene-view clicks, and an
        /// <see cref="ExclusiveSelectionState"/> is used rather than a plain enum so each mode can
        /// be bound to its own toggle button in the inspector: setting one selected clears whichever
        /// other was.
        /// </remarks>
        private static readonly ExclusiveSelectionState toolModes = new ExclusiveSelectionState(7);

        /// <summary>
        /// Display names for the tool dropdown in the scene-view overlay, indexed by
        /// <see cref="ExclusiveSelectionState.activeIndex"/>.
        /// </summary>
        private static readonly string[] toolModeNames = new string[7]
        {
            "None",
            "End Position Edit",
            "Ignore Selection",
            "Ignore Copy",
            "Collision Selection",
            "Collision Copy",
            "Property Edit"
        };

        /// <summary>
        /// Index into <see cref="bindings"/> of the property the Property Edit tool is currently
        /// driving, or -1 when none is chosen. Survives the tool being switched off, so re-arming
        /// the tool does not silently retarget it.
        /// </summary>
        private static int editedBindingIndex = -1;

        /// <summary>
        /// The binding the Property Edit tool is driving, or null when that tool is not the active
        /// one.
        /// </summary>
        /// <remarks>
        /// Deliberately null rather than simply reading <see cref="editedBindingIndex"/>: the index
        /// is remembered across tool switches, so it is only meaningful while the Property Edit tool
        /// actually holds the scene view.
        /// </remarks>
        private static PropertyBinding activeBinding =>
            isEditingProperty ? bindings[editedBindingIndex] : null;

        /// <summary>
        /// Whether the Property Edit tool is armed <em>and</em> pointed at a property. Both halves
        /// matter — the tool can be selected in the dropdown with no property chosen yet.
        /// </summary>
        private static bool isEditingProperty =>
            editedBindingIndex >= 0 && toolModes.activeIndex == 6;

        /// <summary>
        /// Whether the End Position Edit tool is armed: position handles on each chain's endpoint,
        /// writing back to <c>endpointPosition</c>.
        /// </summary>
        private static bool isEditingEndpoints
        {
            get => toolModes.activeIndex == 1;
            set => SetToolMode(1, value);
        }

        /// <summary>
        /// Whether the Ignore Selection tool is armed: click transforms in the scene to add or
        /// remove them from the ignore list.
        /// </summary>
        private static bool isSelectingIgnoreTransforms
        {
            get => toolModes.activeIndex == 2;
            set => SetToolMode(2, value);
        }

        /// <summary>
        /// Whether the Ignore Copy tool is armed: click another PhysBone to copy its whole ignore
        /// list onto the selection.
        /// </summary>
        private static bool isCopyingIgnoreTransforms
        {
            get => toolModes.activeIndex == 3;
            set => SetToolMode(3, value);
        }

        /// <summary>
        /// Whether the Collision Selection tool is armed: click colliders in the scene to add or
        /// remove them from the collider list.
        /// </summary>
        private static bool isSelectingColliders
        {
            get => toolModes.activeIndex == 4;
            set => SetToolMode(4, value);
        }

        /// <summary>
        /// Whether the Collision Copy tool is armed: click another PhysBone to copy its whole
        /// collider list onto the selection.
        /// </summary>
        private static bool isCopyingColliders
        {
            get => toolModes.activeIndex == 5;
            set => SetToolMode(5, value);
        }

        private static void SetToolMode(int mode, bool selected)
        {
            // Inspector toggles are assigned every repaint, including inactive ones.
            bool active = toolModes.activeIndex == mode;
            if (active == selected) return;
            // The scene picker also cleans the list when arming Ignore Copy directly.
            if (isSelectingIgnoreTransforms || (selected && mode == 3)) FinishIgnoreSelection();
            toolModes.SetSelected(mode, selected);
        }

        /// <summary>
        /// Points the Property Edit tool at <paramref name="bindingIndex"/>, or turns it off if it
        /// was already pointed there. A negative index turns it off unconditionally.
        /// </summary>
        /// <remarks>
        /// The re-click-to-dismiss behaviour is what makes the little edit button next to each
        /// property row act as a toggle. Dismissing leaves another armed tool alone, because
        /// <see cref="ExclusiveSelectionState.SetSelected"/> with false only clears its own mode.
        /// </remarks>
        private static void SetPropertyEditTarget(int bindingIndex)
        {
            if (bindingIndex < 0 || (isEditingProperty && editedBindingIndex == bindingIndex))
            {
                editedBindingIndex = -1;
                SetToolMode(6, false);
            }
            else
            {
                editedBindingIndex = bindingIndex;
                SetToolMode(6, true);
            }

            SceneView.RepaintAll();
        }

        /// <summary>
        /// Disarms every tool and forgets the Property Edit target. Called when the inspector is
        /// disabled and when the user presses Enter or Escape in the scene view.
        /// </summary>
        internal static void ExitTool()
        {
            toolModes.Clear();
            editedBindingIndex = -1;
        }
    }
}
