// Shared by both tools: Optional artwork cached across editor windows.
// Audit status: UNAUDITED

using UnityEditor;
using UnityEngine;
using UnityEngine.Networking;

namespace DreadScripts.Common
{
    // Both settings windows use the same optional artwork and session cache.
    internal sealed class ToolBanner
    {
        private const string Url = "https://raw.githubusercontent.com/Dreadrith/DreadScripts/main/Other/DreadBanner.png";
        private const string CacheKey = "DreadBanner.png";
        private static Texture2D texture;
        private static bool requested;
        private bool visible;

        internal void Draw(EditorWindow window)
        {
            // Introduce the layout control only at a Layout event, never mid-repaint.
            if (Event.current.type == EventType.Layout)
            {
                if (!texture && !requested)
                {
                    requested = true;
                    texture = EditorGuiUtils.LoadTextureFromSession(CacheKey);
                    if (!texture) Download(window);
                }
                visible = texture && texture.height > 0;
            }
            if (!visible || !texture) return;

            float aspect = (float)texture.width / texture.height;
            float width = Mathf.Clamp((window.position.height - 60f) * aspect, 0, window.position.width);
            var rect = GUILayoutUtility.GetRect(width, width / aspect, GUILayout.ExpandWidth(false));
            rect.x += (window.position.width - width) * .5f;
            SharedEditorUtils.AddLinkCursor(rect);
            if (Event.current.type == EventType.MouseDown && Event.current.button == 0 && rect.Contains(Event.current.mousePosition))
            {
                Application.OpenURL("https://dreadrith.com/links");
                Event.current.Use();
            }
            GUI.DrawTexture(rect, texture);
        }

        private static void Download(EditorWindow window)
        {
            var request = UnityWebRequest.Get(Url);
            request.SendWebRequest().completed += _ =>
            {
                using (request)
                {
                    if (request.result != UnityWebRequest.Result.Success) return;
                    var bytes = request.downloadHandler.data;
                    texture = EditorGuiUtils.DecodeTexture(bytes);
                    if (!texture) return;
                    EditorGuiUtils.SaveTextureToSession(bytes, CacheKey);
                    if (window) window.Repaint();
                }
            };
        }
    }
}
