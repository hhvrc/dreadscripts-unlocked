using System.Runtime.CompilerServices;
using UnityEditor;
using UnityEngine;

namespace DreadScripts.HierarchyPlus;

internal class StylesContainer
{
	internal static StylesContainer _styles;

	internal readonly GUILayoutOption[] iconButtonSize = new GUILayoutOption[2]
	{
		GUILayout.Width(EditorGUIUtility.singleLineHeight),
		GUILayout.Height(EditorGUIUtility.singleLineHeight)
	};

	internal readonly GUIStyle compactButton = new GUIStyle(GUI.skin.button)
	{
		padding = new RectOffset(1, 1, 1, 1)
	};

	internal readonly GUIStyle title = new GUIStyle(GUI.skin.label)
	{
		fontStyle = FontStyle.Bold,
		fontSize = 18,
		alignment = TextAnchor.MiddleLeft
	};

	internal readonly GUIStyle subtitle = new GUIStyle(GUI.skin.label)
	{
		fontStyle = FontStyle.Bold,
		fontSize = 14,
		alignment = TextAnchor.MiddleLeft
	};

	internal readonly GUIStyle boldLabel = new GUIStyle(GUI.skin.label)
	{
		fontStyle = FontStyle.Bold,
		fontSize = 12,
		alignment = TextAnchor.MiddleLeft
	};

	internal readonly GUIStyle iconButton = new GUIStyle(GUI.skin.label)
	{
		padding = new RectOffset(1, 1, 1, 1),
		fixedWidth = 18f,
		fixedHeight = 18f
	};

	internal readonly GUIStyle centeredRichLabel = new GUIStyle(GUI.skin.label)
	{
		alignment = TextAnchor.MiddleCenter,
		richText = true
	};

	internal readonly GUIStyle labelButton = new GUIStyle(GUI.skin.label)
	{
		padding = new RectOffset(),
		margin = new RectOffset(1, 1, 1, 1)
	};

	internal readonly GUIStyle faintLabel = new GUIStyle(GUI.skin.label)
	{
		fontStyle = FontStyle.Italic,
		richText = true,
		fontSize = 11,
		normal = 
		{
			textColor = (EditorGUIUtility.isProSkin ? Color.gray : new Color(0.357f, 0.357f, 0.357f))
		}
	};

	internal readonly GUIStyle wrappedBoldRichLabel = new GUIStyle(GUI.skin.label)
	{
		fontStyle = FontStyle.Bold,
		richText = true,
		wordWrap = true
	};

	internal readonly GUIStyle largeBoldButton = new GUIStyle(GUI.skin.button)
	{
		fontSize = 18,
		fontStyle = FontStyle.Bold
	};

	internal readonly GUIStyle toggleLabel = new GUIStyle(GUI.skin.label)
	{
		name = "Toggle"
	};

	internal readonly GUIStyle richLabel = new GUIStyle(GUI.skin.label)
	{
		richText = true
	};

	internal readonly GUIStyle assetLabel = "AssetLabel";

	internal readonly GUIStyle bigTitle = "in bigtitle";

	internal readonly GUIStyle centeredBoldRichLabel;

	internal readonly GUIStyle faintLabelRight;

	internal readonly GUIStyle faintLabelLeft;

	internal readonly GUIStyle faintLabelLeftTight;

	internal readonly GUIStyle faintLinkLabel;

	[SpecialName]
	internal static StylesContainer GetStyles()
	{
		return _styles ?? (_styles = new StylesContainer());
	}

	internal StylesContainer()
	{
		centeredBoldRichLabel = new GUIStyle(centeredRichLabel)
		{
			fontStyle = FontStyle.Bold
		};
		faintLabelRight = new GUIStyle(faintLabel)
		{
			alignment = TextAnchor.MiddleRight
		};
		faintLabelLeft = new GUIStyle(faintLabel)
		{
			alignment = TextAnchor.MiddleLeft
		};
		faintLabelLeftTight = new GUIStyle(faintLabelLeft)
		{
			contentOffset = new Vector2(-3f, 1.5f)
		};
		faintLinkLabel = new GUIStyle(faintLabel)
		{
			name = "Toggle",
			hover = 
			{
				textColor = new Color(0.3f, 0.7f, 1f)
			}
		};
	}
}
