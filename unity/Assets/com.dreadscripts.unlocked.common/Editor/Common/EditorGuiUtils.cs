// Reconstructed from: reverse-engineering/export/ControllerEditor/DreadScripts/Common/SupportThankies/EditorGuiUtils.cs
// Historical port notes and mappings are archived at Git revision 306bc36.
// Audit status: UNAUDITED -- recheck against the export before verifying.

using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace DreadScripts.Common
{
    /// <summary>
    /// Small immediate-mode GUI helpers used by the support window: rect maths, rounded boxes,
    /// click detection, and byte-array storage in <see cref="SessionState"/>.
    /// </summary>
    internal static class EditorGuiUtils
    {
        // Amount and offset are percentages unless marked absolute. The gap advances
        // the origin but does not reduce remaining width, matching the original rows.
        /// <summary>Takes a slice from the left edge using a percentage or fixed width and optionally advances the remaining rectangle.</summary>
        internal static Rect SliceLeft(this ref Rect rect, float amount, bool absolute = false,
            float offset = -1f, bool offsetAbsolute = false, bool consume = true)
        {
            Rect result = rect;
            result.width = absolute ? amount : amount * rect.width / 100f;
            if (offset != -1f) result.x += offsetAbsolute ? offset : offset * rect.width / 100f;
            if (consume)
            {
                rect.x = result.xMax;
                rect.width -= result.width;
            }
            return result;
        }

        private static Texture2D colorTexture;
        /// <summary>Cached binding for the internal EditorGUI text field with suggestions.</summary>
        private static readonly MethodInfo DropDown = typeof(EditorGUI).GetMethod(
            "TextFieldDropDown", BindingFlags.Static | BindingFlags.NonPublic, null,
            new[] { typeof(Rect), typeof(GUIContent), typeof(string), typeof(string[]) }, null);

        /// <summary>Draws a labelled text field with suggestions, returning the original text when Unity lacks the dropdown method.</summary>
        internal static string TextFieldDropDown(Rect rect, string label, string text, string[] suggestions) =>
            DropDown == null ? text : (string)DropDown.Invoke(null, new object[] { rect, new GUIContent(label), text, suggestions });

        /// <summary>
        /// Draws a rounded fill and/or a rounded border around <paramref name="rect"/> and returns
        /// the rect inset by the border, i.e. the area safe to put content in.
        /// </summary>
        /// <remarks>
        /// Both passes go through <see cref="GUI.DrawTexture(Rect, Texture, ScaleMode, bool, float, Color, float, float)"/>,
        /// which is the only GUI entry point that knows how to round corners; the texture itself is
        /// irrelevant since the colour argument tints it wholesale. <see cref="Color.clear"/> is the
        /// caller's way of saying "skip this pass".
        /// </remarks>
        internal static Rect DrawRoundedBox(Rect rect, Color fillColor = default(Color), Color borderColor = default(Color), float borderWidth = 3f, bool alphaBlend = false)
        {
            bool hasFill = fillColor != Color.clear;
            bool hasBorder = borderColor != Color.clear;

            if (hasFill || hasBorder)
            {
                // The border is drawn on a rect grown by its own width, so that it sits around the
                // fill rather than on top of it.
                float growth = borderWidth + 2f;
                Rect borderRect = rect;
                borderRect.x -= growth / 2f;
                borderRect.width += growth;
                borderRect.y -= growth / 2f;
                borderRect.height += growth;

                if (hasFill)
                {
                    GUI.DrawTexture(rect, GetColorTexture(fillColor), ScaleMode.StretchToFill, alphaBlend, 0f, fillColor, 0f, 8f);
                }

                if (hasBorder)
                {
                    GUI.DrawTexture(borderRect, GetColorTexture(borderColor), ScaleMode.StretchToFill, alphaBlend, 0f, borderColor, borderWidth, 8f);
                }
            }

            Rect content = rect;
            content.x += 4f;
            content.width -= 8f;
            content.y += 4f;
            content.height -= 8f;
            return content;
        }

        /// <summary>A shared 1x1 texture, repainted to <paramref name="color"/> on every call.</summary>
        /// <remarks>
        /// Because the instance is shared and mutated in place, only the most recent colour is ever
        /// really uploaded; callers therefore pass the colour to
        /// <see cref="GUI.DrawTexture(Rect, Texture, ScaleMode, bool, float, Color, float, float)"/>
        /// as a tint as well and rely on this only for the texture's shape.
        /// </remarks>
        internal static Texture2D GetColorTexture(Color color)
        {
            // DEOBF-BUG(resolved): reverse-engineering/export/ has `while (true) { colorTexture = new Texture2D(...); }`
            // here, which would hang the editor on the first call and so cannot be what shipped --
            // the support window demonstrably draws. Ported as the one-shot lazy initialisation the
            // surrounding code requires. The same de4dot fault is confirmed elsewhere: on
            // AnimatorTypeCache.ParameterEntry.Source, tracing the original Reactor IL showed a
            // plain `if` that de4dot had turned into a `while`. Recheck if that recovery is fixed.
            if (colorTexture == null)
            {
                colorTexture = new Texture2D(1, 1, TextureFormat.RGBAFloat, false)
                {
                    filterMode = FilterMode.Point,
                    anisoLevel = 0
                };
            }

            colorTexture.SetPixel(0, 0, color);
            colorTexture.Apply();
            return colorTexture;
        }

        /// <summary>
        /// Stashes raw image bytes for the rest of the editor session under <paramref name="key"/>.
        /// </summary>
        /// <remarks>
        /// <see cref="SessionState"/> offers no byte-array channel, so each byte is widened to an
        /// int -- four times the memory, in exchange for a cache that survives domain reloads
        /// without touching disk.
        /// </remarks>
        internal static void SaveTextureToSession(byte[] data, string key)
        {
            SessionState.SetIntArray(key, Array.ConvertAll(data, value => (int)value));
        }

        /// <summary>
        /// Decodes an image previously stored by <see cref="SaveTextureToSession"/>, or null when
        /// there is none. A corrupt entry is erased so it cannot fail twice.
        /// </summary>
        internal static Texture2D LoadTextureFromSession(string key)
        {
            int[] stored = SessionState.GetIntArray(key, null);
            if (stored == null) return null;
            var image = DecodeTexture(Array.ConvertAll(stored, value => (byte)value));
            if (!image) SessionState.EraseIntArray(key);
            return image;
        }

        internal static Texture2D DecodeTexture(byte[] bytes)
        {
            var image = new Texture2D(2, 2);
            try
            {
                if (image.LoadImage(bytes)) return KeepUntilReload(image);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
            }
            UnityEngine.Object.DestroyImmediate(image);
            return null;
        }

        private static readonly List<Texture2D> ownedTextures = new List<Texture2D>();

        private static Texture2D KeepUntilReload(Texture2D image)
        {
            if (ownedTextures.Count == 0)
                AssemblyReloadEvents.beforeAssemblyReload += () =>
                {
                    foreach (var owned in ownedTextures)
                        if (owned) UnityEngine.Object.DestroyImmediate(owned);
                    ownedTextures.Clear();
                };
            image.hideFlags = HideFlags.HideAndDontSave;
            ownedTextures.Add(image);
            return image;
        }

        /// <summary>Draws a text button using the inactive toggle style and returns whether it was clicked.</summary>
        internal static bool Button(string text, GUIStyle style = null, params GUILayoutOption[] options)
        {
            return ToggleButton(false, new GUIContent(text), style, options);
        }

        /// <inheritdoc cref="Button(string, GUIStyle, GUILayoutOption[])"/>
        internal static bool Button(GUIContent content, GUIStyle style = null, params GUILayoutOption[] options)
        {
            return ToggleButton(false, content, style, options);
        }

        /// <summary>
        /// A layout button that stays visibly held down while <paramref name="value"/> is true.
        /// Returns the toggle's new value, so it reads true for as long as it is on rather than
        /// only on the click.
        /// </summary>
        internal static bool ToggleButton(bool value, string text, GUIStyle style = null, params GUILayoutOption[] options)
        {
            return ToggleButton(value, new GUIContent(text), style, options);
        }

        /// <inheritdoc cref="ToggleButton(bool, string, GUIStyle, GUILayoutOption[])"/>
        internal static bool ToggleButton(bool value, GUIContent content, GUIStyle style = null, params GUILayoutOption[] options)
        {
            if (style == null)
            {
                style = GUI.skin.button;
            }

            // A toggle drawn with the button style, rather than GUILayout.Button, so that the same
            // method covers both the plain and the held-down case.
            bool result = GUILayout.Toggle(value, content, style, options);
            SharedEditorUtils.AddLinkCursor();
            return result;
        }

        /// <summary>
        /// A button placed at an explicit <paramref name="rect"/> rather than by the layout system,
        /// for use inside manually laid out rows.
        /// </summary>
        internal static bool Button(Rect rect, string text, GUIStyle style = null)
        {
            return Button(rect, new GUIContent(text), style);
        }

        /// <inheritdoc cref="Button(Rect, string, GUIStyle)"/>
        internal static bool Button(Rect rect, GUIContent content, GUIStyle style = null)
        {
            if (style == null)
            {
                style = GUI.skin.button;
            }

            bool result = GUI.Button(rect, content, style);
            SharedEditorUtils.AddLinkCursor(rect);
            return result;
        }
        /// <summary>Crops to pixels meeting the alpha threshold and adds padding. Returns null if no pixels qualify.</summary>
        internal static Texture2D TrimTransparentBorder(Texture2D texture, float alphaThreshold = 0.2f, int padding = 1)
        {
            if (texture == null)
            {
                throw new ArgumentNullException(nameof(texture));
            }

            // Built-in icons are not import-flagged readable, so go through a readback copy.
            using (ReadableTextureScope readable = new ReadableTextureScope(texture))
            {
                Texture2D source = readable.texture;
                int width = source.width;
                int height = source.height;

                int minX = width, maxX = 0, minY = height, maxY = 0;
                for (int y = 0; y < height; y++)
                {
                    for (int x = 0; x < width; x++)
                    {
                        if (source.GetPixel(x, y).a < alphaThreshold)
                        {
                            continue;
                        }

                        if (x < minX) minX = x;
                        if (x > maxX) maxX = x;
                        if (y < minY) minY = y;
                        if (y > maxY) maxY = y;
                    }
                }

                int trimmedWidth = maxX - minX + 1;
                int trimmedHeight = maxY - minY + 1;

                if (trimmedWidth < 1 || trimmedHeight < 1)
                {
                    Debug.LogError("Trimmed texture has zero size.");
                    return null;
                }

                int resultWidth = trimmedWidth + padding * 2;
                int resultHeight = trimmedHeight + padding * 2;

                Texture2D result = new Texture2D(resultWidth, resultHeight);

                // A fresh Texture2D holds whatever the graphics driver left there, so the padding
                // ring has to be written explicitly. default(Color) is (0,0,0,0), so one bulk clear
                // costs less than the per-pixel border loop the shipped build used.
                result.SetPixels(new Color[resultWidth * resultHeight]);
                result.SetPixels(padding, padding, trimmedWidth, trimmedHeight,
                                 source.GetPixels(minX, minY, trimmedWidth, trimmedHeight));
                result.Apply();

                return KeepUntilReload(result);
            }
        }
    }
}
