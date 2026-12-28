// Shared by both tools: Optional artwork cached across editor windows.
//   reverse-engineering/export/ADOverhaul2022/DreadScripts/ADOverhaul/ADOEditorUtility.cs, class BannerDownloader
//   reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/RemoteTextureView.cs
//
// Original members, ADOverhaul2022 line / ControllerEditor line:
//   GetTexture 901 / texture 32                       -> the texture lookup in Draw
//   CanDraw 1042 / IsReady 195                        -> the visible check in Draw
//   Draw(EditorWindow) 996 / DrawFitted 140           -> Draw
//   Draw(float, float) 1011 / DrawFitted(float, float) 152 -> the aspect fitting in Draw
//   Draw(Rect) 1027 / DrawTexture 175                 -> the click and texture drawing in Draw
//   Download 932 / Download 72                        -> Download
//   TryLoadFromCache 970 / TryLoadFromCache 110       -> EditorGuiUtils.LoadTextureFromSession
//
// Line numbers are relative to the decompiled snapshot at the time of the audit; the member
// names are the durable reference.
//
// DELIBERATE DEVIATION
// ControllerEditor drew an empty 7:1 box until artwork was available. Nothing is drawn here, as in
// ADOverhaul. Visibility changes only on Layout, while both originals could first draw on another
// event. The width is also clamped at zero for windows shorter than the 60-pixel reserve.
// ADOverhaul added the link cursor even while the GUI was disabled. ControllerEditor did not, and
// its rule is used here. ControllerEditor did not consume the click. ADOverhaul did, as here.
// Both tools share one texture and one request per domain. The window repaints after a download,
// and data that does not decode is discarded instead of cached.
//
// NOTES
// The URL, session key, 60-pixel reserve and link target match both originals. A failed request is
// not retried before a domain reload, which also matches. The originals also drew the banner on
// their license panels (ADOverhaul.cs 7363, ControllerEditor.cs 9372), which are not ported.
//
// Audit status: PARTIAL -- both original classes and their settings-window calls were diffed against
// Draw and Download. The calls sit at the same point in both windows (ADOverhaul.cs line 81,
// ControllerEditor.cs line 3330). Fitted size and centering are arithmetically equal for windows
// taller than 60 pixels. By reading, the hidden texture survives until a domain reload and is then
// loaded from the session on the first Layout event. After a download only the requesting window
// repaints. Open: ControllerEditor keeps an empty 7:1 box when artwork is missing or fails to
// download. Leaving it out has no recorded reason and needs a decision.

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
