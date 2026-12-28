// Reconstructed from: reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/ControllerEditor.cs
//
// NOTES
// The five hooks have no declaration in the export. They stand in for the callbacks that its nested
// EditorSettings passes to setting constructors:
// * onMatchingOptionsChanged: RefreshSharedConditionEditors (lines 1196 and 11820).
// * onGraphBackgroundChanged: ApplyGraphBackground (lines 1262, 1265, 1353, 1374 and 15049).
// * onGraphRebuildRequested: PatchAlgo (lines 1268, 1271, 1308-1323 and 15292).
// * onLayerListLayoutChanged: UpdateLayerElementHeight (lines 1305 and 7780).
// * onCategoryViewReset: the layerViewType reset in displayCategoryView (lines 1289-1293).
//
// Line numbers are relative to the decompiled snapshot audited on 2026-12-27.
//
// DELIBERATE DEVIATION
// * RefreshSharedConditions also drops destroyed transitions and rebuilds all condition editors, so
//   that Undo can restore a deleted row (see ControllerEditor.ConditionMatching.cs).
// * A background change requests a repaint, and GridBackground in HarmonyPatchManager.Graph.cs draws
//   the colour or texture. With texture mode on and no texture set, it draws the colour. The export
//   assigns a null background. With graph colours off, Unity's own background shows. The export
//   assigns the default colour.
// * Graph rebuilds are queued and combined to keep them out of Unity's GUI (see
//   ControllerEditor.Refresh.cs). The export rebuilds immediately.
// * A layout change requests a repaint, and LayerPanel sets the row height while drawing. The heights
//   are the same 20 and 40 pixels, but compact rows also need displayLayerCompactView.
// * Resetting the category view also clears the open category, scroll position and layer rename.
//
// Audit status: PARTIAL -- all five hooks, their targets and every use in EditorSettings.Fields.cs were
// compared with the export callbacks (2026-12-28). Unity 2022.3.22f1 source settles the replacement
// drawing. Both graph views call DrawGrid with the visible viewport after the stock background and
// before any node, and LayerControllerView.OnGUI lays out the list after the prefix has set its row
// height. This file is port-only wiring with no original to diff, so it stays PARTIAL.

using System;

namespace DreadScripts.ControllerEditor
{
    internal partial class EditorSettings
    {
        internal static Action onMatchingOptionsChanged = ControllerEditor.RefreshSharedConditions;
        internal static Action onGraphBackgroundChanged = ControllerEditor.RequestAnimatorRepaint;
        internal static Action onGraphRebuildRequested = ControllerEditor.RequestAnimatorRebuild;
        internal static Action onLayerListLayoutChanged = ControllerEditor.RequestAnimatorRepaint;
        internal static Action onCategoryViewReset = HarmonyPatchManager.ResetLayerView;
    }
}
