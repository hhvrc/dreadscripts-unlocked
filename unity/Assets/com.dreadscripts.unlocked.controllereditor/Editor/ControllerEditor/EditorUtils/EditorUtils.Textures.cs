// Reconstructed from: reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/EditorUtils.cs
// Historical port notes and mappings are archived at Git revision 306bc36.
// Audit status: UNAUDITED -- recheck against the export before verifying.

using System;
using DreadScripts.Common;
using UnityEngine;

namespace DreadScripts.ControllerEditor
{
    internal static partial class EditorUtils
    {
        /// <summary>
        /// A 1x1 texture of a single colour, for use as a flat GUIStyle background.
        /// </summary>
        /// <remarks>
        /// Point filtering and no anisotropy because the texture is always stretched over a rect and
        /// there is nothing to interpolate; leaving the defaults would cost mip generation for a
        /// single pixel.
        /// <para>
        /// Every call allocates a new texture and nothing owns the result, so a caller that invokes
        /// this per frame leaks one texture per frame. The shipped build had no cache here and this
        /// port keeps that behaviour; call it once from a field or style initialiser, not from OnGUI.
        /// </para>
        /// </remarks>
        internal static Texture2D ColorTexture(Color color)
        {
            Texture2D texture = new Texture2D(1, 1, TextureFormat.RGBA32, mipChain: false)
            {
                filterMode = FilterMode.Point,
                anisoLevel = 0
            };

            texture.SetPixel(0, 0, color);
            texture.Apply();
            return texture;
        }
    }
}
