#if UNITY_EDITOR_WIN
using System;
using UnityEditor;
using UnityEngine;

namespace DreadScripts.ControllerEditor
{
    // Use the same two displays as QuickTogglePlacementProbe. A utility window
    // stays open when the OS changes focus, so placement can be checked alone.
    public sealed class DisplayFitProbe : EditorWindow
    {
        private Rect? anchor;
        private Vector2? click;
        private double next;
        private int step;
        private Action<int> complete;

        public static void Start(Action<int> done)
        {
            var probe = CreateInstance<DisplayFitProbe>();
            probe.complete = done;
            probe.minSize = probe.maxSize = new Vector2(340, 200);
            probe.ShowUtility();
            probe.position = new Rect(300, 300, 340, 200);
            probe.next = EditorApplication.timeSinceStartup + 2;
            EditorApplication.update += probe.Tick;
        }

        private void OnGUI()
        {
            EditorUtils.KeepOnSourceDisplay(this, ref anchor, click);
            GUILayout.Label("Animation picker placement test");
        }

        private void ExpectPosition(float x, float y)
        {
            if (Mathf.Abs(position.x - x) > 2 || Mathf.Abs(position.y - y) > 2)
                throw new Exception($"Expected ({x}, {y}), got {position} at step {step}");
        }

        private void Tick()
        {
            if (EditorApplication.timeSinceStartup < next) return;
            next = EditorApplication.timeSinceStartup + 1.5;
            try
            {
                if (anchor.HasValue) throw new Exception("No repaint for placement test");
                Debug.Log($"Display probe step {step} {position}");
                if (Mathf.Abs(position.width - 340) > 2 || Mathf.Abs(position.height - 200) > 2)
                    throw new Exception($"Fixed picker size changed across displays: {position}");
                switch (step++)
                {
                    case 0:
                        ExpectPosition(300, 300);
                        anchor = new Rect(-2250, 970, 1, 1);
                        break;
                    case 1:
                        ExpectPosition(-2250, 971);
                        anchor = new Rect(460, 311, 1, 1);
                        break;
                    case 2:
                        ExpectPosition(460, 312);
                        anchor = new Rect(810, 420, 1, 1);
                        break;
                    case 3:
                        ExpectPosition(460, 312);
                        click = new Vector2(-400, 310);
                        anchor = new Rect(-400, 360, 900, 20);
                        break;
                    default:
                        ExpectPosition(-400, 380);
                        Debug.Log("Wide Animation row preserved the click display and shifted placement");
                        Debug.Log("Both cross-display moves and same-display preservation passed");
                        Finish(0);
                        return;
                }
                Repaint();
            }
            catch (Exception error)
            {
                Debug.LogException(error);
                Finish(1);
            }
        }

        private void Finish(int result)
        {
            EditorApplication.update -= Tick;
            var done = complete;
            Close();
            done(result);
        }
    }
}
#endif
