// Reconstructed from: reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/ControllerEditor.cs
//
//   RefreshGraph()     -> RequestAnimatorRebuild, line 13564
//   RebuildGraph(bool) -> RebuildAnimatorGraph, line 13569
//
// Line numbers are relative to the decompiled snapshot audited on 2026-12-27; the member names are
// the durable reference.
//
// DELIBERATE DEVIATION
// The export consumes its repaint and rebuild flags at the end of GraphGUIBottomBarPost, lines
// 15280-15289, and acts on the window returned by GraphAccessors.Tool. RefreshAnimatorWindows does
// this from one queued EditorApplication.update callback instead:
// * It covers every open Animator window and logs a failure per window. It skips the rebuild for a
//   window without a controller. A request no longer waits for the graph to draw.
// * RefreshGraph rebuilds immediately, including from settings callbacks. RequestAnimatorRebuild queues
//   the work and combines repeated requests. RefreshEdges calls RebuildAnimatorGraph directly when it
//   needs the new edges in the same event.
// * A rebuild always requests a repaint. RebuildGraph receives false, as in every export call.
// * Play mode changes request a repaint. The export runs ApplyGraphBackground (line 15049) on that
//   event to replace the shared background style. HarmonyPatchManager.Graph.GridBackground draws the
//   background here.
//
// NOTES
// RequestAnimatorRepaint replaces the direct repaintGraphRequested write in DrawArrowsPrefix (line
// 14958) and also handles settings changes. The remaining work in GraphGUIBottomBarPost belongs to
// other files.
//
// The export rebuilds after startup and style creation (lines 7563, 7721 and 16620) because it writes
// colours and styles when nodes and edges are created. HarmonyPatchManager.Graph applies them on each
// draw, so a repaint is enough there. The rebuilds that matter follow node moves and transition
// replacement, because Unity's own DisplayDirty check compares only counts and the default state.
//
// Audit status: VERIFIED -- 2026-12-28: both methods and the flag handling were compared with lines
// 15280-15304, and every rebuild request was traced. AnimatorControllerTool.RebuildGraph(bool) matches
// the decompiled UnityEditor.Graphs source. Not run in Unity.

using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace DreadScripts.ControllerEditor
{
    internal partial class ControllerEditor
    {
        // GridBackground draws the configured colour or texture during DrawGrid. A repaint
        // also restores the stock background when the hook is disabled. Keep settings callbacks
        // out of Unity's GUI and coalesce changes made together by the reset buttons.
        internal static void RequestAnimatorRepaint()
        {
            if (repaintGraphRequested) return;
            repaintGraphRequested = true;
            EditorApplication.update += RefreshAnimatorWindows;
        }

        internal static void RequestAnimatorRebuild()
        {
            rebuildGraphRequested = true;
            RequestAnimatorRepaint();
        }

        private static void OnAnimatorPlayModeChange(PlayModeStateChange _) => RequestAnimatorRepaint();

        private static void RebuildAnimatorGraph(EditorWindow window)
        {
            if (!window) return;
            // Graph tools can run before the Controller Editor window has initialized its reflection cache.
            rebuildGraphMethod ??= HarmonyLib.AccessTools.Method(window.GetType(), "RebuildGraph", new[] { typeof(bool) });
            rebuildGraphMethod?.Invoke(window, new object[] { false });
        }

        private static void RefreshAnimatorWindows()
        {
            EditorApplication.update -= RefreshAnimatorWindows;
            bool rebuild = rebuildGraphRequested;
            repaintGraphRequested = rebuildGraphRequested = false;
            var type = AnimatorGraphReflection.TypeResolvers.animatorControllerTool.ResolvedType;
            if (type == null) return;
            foreach (var obj in Resources.FindObjectsOfTypeAll(type))
            {
                if (!(obj is EditorWindow window) || !window) continue;
                try
                {
                    if (rebuild && AnimatorGraphReflection.MemberRefs.animatorController.Member.GetValue(window)
                        is AnimatorController controller && controller)
                        RebuildAnimatorGraph(window);
                    window.Repaint();
                }
                catch (System.Exception error) { Debug.LogException(error, window); }
            }
        }
    }
}
