// Reconstructed from: reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/ControllerEditor.cs
// Audit status: UNAUDITED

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
