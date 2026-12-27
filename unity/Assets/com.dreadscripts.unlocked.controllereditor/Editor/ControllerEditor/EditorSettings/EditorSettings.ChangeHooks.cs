// Reconstructed from: reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/ControllerEditor.cs
// Audit status: UNAUDITED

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
