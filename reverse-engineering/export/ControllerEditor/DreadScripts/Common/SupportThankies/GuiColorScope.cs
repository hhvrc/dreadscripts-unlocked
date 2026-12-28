using System;
using UnityEngine;

namespace DreadScripts.Common.SupportThankies;

internal sealed class GuiColorScope : IDisposable
{
	internal enum ColoringType
	{
		BG = 1,
		FG = 2,
		General = 4,
		All = 7
	}

	private readonly Color[] savedColors = new Color[3];

	private readonly ColoringType channels;

	private bool captured;

	private void Capture()
	{
		captured = true;
		savedColors[0] = GUI.backgroundColor;
		savedColors[1] = GUI.contentColor;
		savedColors[2] = GUI.color;
	}

	private void ApplyColor(Color asset)
	{
		Capture();
		if (channels.HasFlag(ColoringType.BG))
		{
			GUI.backgroundColor = asset;
		}
		if (channels.HasFlag(ColoringType.FG))
		{
			GUI.contentColor = asset;
		}
		if (channels.HasFlag(ColoringType.General))
		{
			GUI.color = asset;
		}
	}

	internal GuiColorScope(ColoringType ident, Color selection)
	{
		channels = ident;
		ApplyColor(selection);
	}

	public void Dispose()
	{
		if (captured)
		{
			if (channels.HasFlag(ColoringType.BG))
			{
				GUI.backgroundColor = savedColors[0];
			}
			if (channels.HasFlag(ColoringType.FG))
			{
				GUI.contentColor = savedColors[1];
			}
			if (channels.HasFlag(ColoringType.General))
			{
				GUI.color = savedColors[2];
			}
		}
	}
}
