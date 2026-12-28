// Shared by both tools: Session-backed copies of trimmed editor icons.
// Reconstructed from: reverse-engineering/export/ADOverhaul2022/DreadScripts/ADOverhaul/ADOEditorUtility.cs
//   CachedIcon  -> same, lines 1105-1219
//   TrimmedIcon -> CachedIcon, line 3382
//
// Reconstructed from: reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/CachedTextureContent.cs
//   CachedTextureContent -> CachedIcon, lines 8-129
//
// Reconstructed from: reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/EditorUtils.cs
//   CachedIcon -> same, line 7093
//
// Line numbers are relative to the decompiled snapshot at the time of the port;
// the member names are the durable reference.
//
// DELIBERATE DEVIATION
// The factory and wrapper are merged into one constructor. refresh: true keeps ADOverhaul's order
// (skin, save, then session as fallback). refresh: false keeps Controller Editor's order (session,
// then skin and save).
//
// A skin image that is not a Texture2D is skipped. Both shipped factories pass the null cast to
// TrimTransparentBorder, which throws. Unity's IconContent only ever stores a Texture2D, so neither
// path runs. Controller Editor also wrote a session image back after each load. The port only writes
// newly trimmed images.
//
// After an initial miss in both sources, the port does not look again. ADOverhaul's canResolve
// starts true, so its first access retries the session once. That retry cannot find anything: only
// icon constructors write these keys, and each key shared by the two tools uses the same icon name,
// so the other tool misses too. Controller Editor does not retry.
// Once an image has loaded, all three reload a destroyed texture from the session and stop after
// a failed reload.
//
// 2019 vs 2022
// The ADOverhaul class and factory agree (2019 lines 1091 and 3600).
//
// NOTES
// The byte conversion, session storage and decoding helpers live in EditorGuiUtils.cs. All seven
// ADOverhaul and twelve Controller Editor definitions keep their icon name, key and tooltip.
//
// Audit status: VERIFIED -- the constructors, factories, accessors, conversions and icon definitions
// were diffed again on 2026-12-28. Texture loss and domain reload were traced by reading: textures
// are hidden and owned until reload, then new instances read the skin or session in each tool's
// order. Not run in Unity.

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
