#if UNITY_EDITOR_WIN
using System;
using System.Collections.Generic;
using System.Linq;
using DreadScripts.Common;
using HarmonyLib;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace DreadScripts.ControllerEditor
{
    public static class QuickTogglePlacementProbe
    {
        public static void Start(Action<int> done)
        {
            if (Resources.FindObjectsOfTypeAll<QuickToggleWindow>().Any())
                throw new InvalidOperationException("Close existing Quick Toggle before measuring");
            var settings = EditorSettings.Instance;
            bool advanced = settings.advancedQuickToggle.value;
            bool suppressed = SettingsPersistence.suppressSave;
            SettingsPersistence.suppressSave = true;
            settings.advancedQuickToggle.value = false;
            var root = new GameObject("Drop fixture");
            root.AddComponent<Animator>();
            var hat = new GameObject("Hat");
            hat.transform.SetParent(root.transform);
            var mesh = hat.AddComponent<MeshRenderer>();
            var state = new AnimatorState { name = "B" };
            var left = new Vector2(-2400, 880);
            var primary = new Vector2(280, 320);
            var positions = new[] { left, primary, primary, left, left };
            QuickToggleWindow panel = null;
            PopupWindow popup = null;
            int step = 0, display = 0;
            double next = 0;
            EditorApplication.update += Tick;

            void Tick()
            {
                if (EditorApplication.timeSinceStartup < next) return;
                next = EditorApplication.timeSinceStartup + .8;
                try
                {
                    switch (step++)
                    {
                        case 0:
                            QuickToggleWindow.Open(new[] { state }, new[] { hat }, positions[display]);
                            panel = Resources.FindObjectsOfTypeAll<QuickToggleWindow>().Single();
                            panel.Focus();
                            break;
                        case 1:
                            Debug.Log($"Quick natural {display} {panel.position}");
                            panel.position = new Rect(positions[display], new Vector2(390, 205));
                            panel.Repaint();
                            break;
                        case 2:
                            Debug.Log($"Quick owner {display} {panel.position}");
                            Click(panel, 275, 60);
                            break;
                        case 3:
                            popup = EditorWindow.focusedWindow as PopupWindow;
                            if (!popup) throw new Exception("Component menu did not open");
                            Debug.Log($"Quick picker {display} {popup.position}");
                            Click(popup, 70, 93);
                            break;
                        case 4:
                            var items = (List<ComponentQueue>)AccessTools.Field(typeof(QuickToggleWindow), "targets").GetValue(panel);
                            if (items.Single().target != mesh) throw new Exception("Wrong picker selection");
                            panel.Close();
                            if (++display < positions.Length) step = 0;
                            else
                            {
                                Debug.Log("Quick Toggle selected MeshRenderer on both displays");
                                End(0);
                            }
                            break;
                    }
                }
                catch (Exception error)
                {
                    Debug.LogException(error);
                    End(1);
                }
            }

            void End(int code)
            {
                EditorApplication.update -= Tick;
                if (popup) popup.Close();
                if (panel) panel.Close();
                UnityEngine.Object.DestroyImmediate(state);
                UnityEngine.Object.DestroyImmediate(root);
                settings.advancedQuickToggle.value = advanced;
                SettingsPersistence.suppressSave = suppressed;
                done(code);
            }
        }

        static void Click(EditorWindow window, int x, int y)
        {
            foreach (var kind in new[] { EventType.MouseDown, EventType.MouseUp })
                window.SendEvent(new Event { type = kind, button = 0, clickCount = 1, mousePosition = new Vector2(x, y) });
        }
    }
}
#endif
