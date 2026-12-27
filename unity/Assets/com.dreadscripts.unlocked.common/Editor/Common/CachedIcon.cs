// Shared by both tools: Session-backed copies of trimmed editor icons.
// Audit status: UNAUDITED

using UnityEditor;
using UnityEngine;

namespace DreadScripts.Common
{
    /// <summary>Caches a trimmed editor icon and its tooltip, using session storage to recover the texture.</summary>
    internal sealed class CachedIcon
    {
        private readonly string key;
        private readonly string tooltip;
        private GUIContent content;
        private bool cached;

        internal CachedIcon(string name, string key, string tooltip = "", bool refresh = false)
        {
            this.key = key;
            this.tooltip = tooltip;
            // Controller Editor prefers the session copy. ADOverhaul refreshes it from the skin.
            Texture2D image = refresh ? null : EditorGuiUtils.LoadTextureFromSession(key);
            if (!image && EditorGUIUtility.IconContent(name)?.image is Texture2D source && source)
            {
                image = EditorGuiUtils.TrimTransparentBorder(source);
                if (image) EditorGuiUtils.SaveTextureToSession(image.EncodeToPNG(), key);
            }
            if (!image && refresh) image = EditorGuiUtils.LoadTextureFromSession(key);
            content = new GUIContent(image, tooltip);
            cached = image != null;
        }

        // Unity may destroy a texture while its managed GUIContent survives.
        private GUIContent Content
        {
            get
            {
                if (cached && !content.image)
                {
                    var image = EditorGuiUtils.LoadTextureFromSession(key);
                    content = new GUIContent(image, tooltip);
                    cached = image != null;
                }
                return content;
            }
        }

        internal Texture2D Texture => Content.image as Texture2D;

        public static implicit operator GUIContent(CachedIcon icon) => icon.Content;
    }
}
