// Disposable ADOverhaul assembly. Draw both sliders in the registered multi-object inspector.
using System;
using System.Reflection;
using UnityEditor;
using UnityEditor.AnimatedValues;
using UnityEngine;
using VRC.SDK3.Dynamics.PhysBone.Components;
using static DreadScripts.ADOverhaul.SceneOverlayProbe;

namespace DreadScripts.ADOverhaul
{
    public sealed class MixedOpacityProbe : EditorWindow
    {
        private Editor inspector;
        private VRCPhysBone a, b;
        private bool global, measuring;
        private Action<int> complete;
        private double next;

        public static void Start(Action<int> done)
        {
            var panel = CreateInstance<MixedOpacityProbe>();
            panel.complete = done;
            panel.global = ADOSettings.instance.globalGizmo.value;
            try
            {
                ADOSettings.instance.globalGizmo.value = false;
                panel.a = new GameObject("Opacity A").AddComponent<VRCPhysBone>();
                panel.b = new GameObject("Opacity B").AddComponent<VRCPhysBone>();
                panel.a.boneOpacity = .2f;
                panel.a.limitOpacity = .3f;
                panel.b.boneOpacity = .8f;
                panel.b.limitOpacity = .9f;
                panel.inspector = Editor.CreateEditor(new UnityEngine.Object[] { panel.a, panel.b });
                var sections = (AnimBool[])typeof(PhysBoneEditor).GetField("foldouts",
                    BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);
                for (int i = 0; i < sections.Length; i++) sections[i].value = i == 7;
                panel.ShowUtility();
                panel.position = new Rect(300, 90, 540, 880);
                panel.Focus();
                panel.next = EditorApplication.timeSinceStartup + 2;
                EditorApplication.update += panel.Tick;
            }
            catch (Exception e) { Debug.LogException(e); panel.Finish(1); }
        }

        private void OnGUI()
        {
            if (inspector) inspector.OnInspectorGUI();
        }

        private void Tick()
        {
            if (EditorApplication.timeSinceStartup < next) return;
            try
            {
                if (!measuring)
                {
                    Debugger("DebugWindow", typeof(EditorWindow).GetField("m_Parent",
                        BindingFlags.Instance | BindingFlags.NonPublic).GetValue(this));
                    measuring = true;
                    next = EditorApplication.timeSinceStartup + 1;
                    Repaint();
                    return;
                }
                Find("Bone Opacity");
                Find("Limit Opacitiy");
                if (a.boneOpacity != .2f || a.limitOpacity != .3f || b.boneOpacity != .8f || b.limitOpacity != .9f)
                    throw new Exception($"Mixed opacity changed on repaint: {a.boneOpacity}/{a.limitOpacity}, {b.boneOpacity}/{b.limitOpacity}");
                Debug.Log("Mixed bone and limit opacities survived inspector repaint with both sliders visible");
                Finish(0);
            }
            catch (Exception e) { Debug.LogException(e); Finish(1); }
        }

        private void Finish(int code)
        {
            EditorApplication.update -= Tick;
            if (measuring) Debugger("StopDebugging");
            if (inspector) DestroyImmediate(inspector);
            if (a) DestroyImmediate(a.gameObject);
            if (b) DestroyImmediate(b.gameObject);
            ADOSettings.instance.globalGizmo.value = global;
            var done = complete;
            Close();
            done(code);
        }
    }
}
