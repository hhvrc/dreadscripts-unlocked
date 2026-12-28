using System.Runtime.CompilerServices;
using UnityEditor;
using UnityEngine;
using UnityEngine.Networking;

namespace DreadScripts.Common.SupportThankies;

internal sealed class RemoteTexture
{
	internal enum TextureLayoutMethod
	{
		ScaleToFill,
		StretchToFill,
		ScaleToFit,
		Pattern
	}

	internal struct TextureDisplayParams
	{
		internal readonly bool isSpecified;

		internal readonly float scaleX;

		internal readonly float scaleY;

		internal readonly Vector2 offset;

		internal static object CustomizeIndexer;

		internal TextureDisplayParams(float init)
			: this(Vector2.zero, init, init)
		{
		}

		internal TextureDisplayParams(float def, float cfg)
			: this(Vector2.zero, def, cfg)
		{
		}

		internal TextureDisplayParams(Vector2 param, float reg)
			: this(param, reg, reg)
		{
		}

		internal TextureDisplayParams(Vector2 i, float selection, float template)
		{
			isSpecified = true;
			scaleX = selection;
			scaleY = template;
			offset = i;
		}

		internal static bool SearchIndexer()
		{
			return CustomizeIndexer == null;
		}
	}

	private Texture2D cachedTexture;

	private bool cacheLookupAllowed = true;

	private readonly string url;

	private readonly bool autoDownload;

	private readonly string sessionKey;

	internal bool isLoaded;

	internal bool isDownloading;

	private bool downloadAttempted;

	private bool layoutSettled;

	[SpecialName]
	internal Texture2D GetTexture()
	{
		if (!isLoaded)
		{
			if (!isDownloading)
			{
				if (autoDownload && !downloadAttempted)
				{
					downloadAttempted = true;
					isDownloading = true;
					Download();
					return null;
				}
				return null;
			}
			return null;
		}
		if (cacheLookupAllowed && !cachedTexture)
		{
			TryLoadFromCache();
		}
		return cachedTexture;
	}

	internal RemoteTexture(string var1, bool overridesecond, string control)
	{
		url = var1;
		autoDownload = overridesecond;
		sessionKey = control;
	}

	internal void Download()
	{
		if (TryLoadFromCache())
		{
			return;
		}
		UnityWebRequest creator = new UnityWebRequest(url)
		{
			downloadHandler = new DownloadHandlerBuffer()
		};
		creator.SendWebRequest().completed += delegate
		{
			if (creator.isDone && !creator.isHttpError && !creator.isNetworkError)
			{
				try
				{
					byte[] data = creator.downloadHandler.data;
					cachedTexture = new Texture2D(0, 0);
					cachedTexture.LoadImage(data);
					cachedTexture.Apply();
					isLoaded = true;
					if (!string.IsNullOrWhiteSpace(sessionKey))
					{
						EditorGuiUtils.SaveTextureToSession(data, sessionKey);
						cacheLookupAllowed = true;
					}
					return;
				}
				finally
				{
					creator.Dispose();
				}
			}
			creator.Dispose();
		};
		isDownloading = false;
	}

	internal void DrawPattern(Rect setup, TextureDisplayParams vis = default(TextureDisplayParams))
	{
		Draw(setup, TextureLayoutMethod.Pattern, vis);
	}

	internal void Draw(Rect setup)
	{
		Draw(setup, TextureLayoutMethod.StretchToFill);
	}

	internal void Draw(Rect spec, TextureLayoutMethod vis, TextureDisplayParams c = default(TextureDisplayParams))
	{
		if (IsReady())
		{
			if (vis != TextureLayoutMethod.Pattern)
			{
				GUI.DrawTexture(spec, GetTexture(), vis switch
				{
					TextureLayoutMethod.ScaleToFill => ScaleMode.ScaleAndCrop,
					TextureLayoutMethod.ScaleToFit => ScaleMode.ScaleToFit,
					_ => ScaleMode.StretchToFill,
				});
				return;
			}
			float num;
			float num2;
			Vector2 position;
			if (!c.isSpecified)
			{
				num = (num2 = ((float)GetTexture().width / 256f + (float)GetTexture().height / 256f) / 2f);
				position = new Vector2((float)GetTexture().width / 2f, (float)GetTexture().height / 2f);
			}
			else
			{
				num = c.scaleX;
				num2 = c.scaleY;
				position = c.offset;
			}
			float x = spec.width / (float)GetTexture().width * num;
			float y = spec.height / (float)GetTexture().height * num2;
			GUI.DrawTextureWithTexCoords(texCoords: new Rect(position, new Vector2(x, y)), position: spec, image: GetTexture());
		}
		else
		{
			DrawPlaceholder(spec);
		}
	}

	internal void Clear()
	{
		if (!string.IsNullOrEmpty(sessionKey))
		{
			SessionState.EraseIntArray(sessionKey);
		}
		cachedTexture = null;
		layoutSettled = false;
		downloadAttempted = false;
		isLoaded = false;
		isDownloading = false;
		cacheLookupAllowed = true;
	}

	internal bool TryLoadFromCache()
	{
		if (cacheLookupAllowed && !string.IsNullOrWhiteSpace(sessionKey))
		{
			cacheLookupAllowed = false;
			Texture2D texture2D = EditorGuiUtils.LoadTextureFromSession(sessionKey);
			if (texture2D != null)
			{
				cachedTexture = texture2D;
				isLoaded = true;
				isDownloading = false;
				cacheLookupAllowed = true;
			}
		}
		return cachedTexture;
	}

	private void DrawPlaceholder(Rect def)
	{
		GUI.Box(def, GUIContent.none);
	}

	internal bool IsReady()
	{
		if (layoutSettled)
		{
			return true;
		}
		if (GetTexture() == null)
		{
			return false;
		}
		if (Event.current.type == EventType.Layout)
		{
			layoutSettled = true;
		}
		return true;
	}
}
