using System.Runtime.CompilerServices;
using UnityEditor;
using UnityEngine;

namespace DreadScripts.HierarchyPlus;

internal class ContentContainer
{
	internal static ContentContainer _contentContainer;

	internal readonly GUIContent checkmarkIcon = new GUIContent(EditorGUIUtility.IconContent("TestPassed"))
	{
		tooltip = "Up to Date!"
	};

	internal readonly GUIContent infoIcon = new GUIContent(EditorGUIUtility.IconContent("UnityEditor.InspectorWindow"));

	internal readonly GUIContent resetIcon = new GUIContent(EditorGUIUtility.IconContent("Refresh"))
	{
		tooltip = "Reset"
	};

	internal readonly GUIContent folderIcon = new GUIContent(EditorGUIUtility.IconContent("FolderOpened Icon"))
	{
		tooltip = "Select a folder"
	};

	private readonly GUIContent _tempContent = new GUIContent();

	[SpecialName]
	internal static ContentContainer GetContent()
	{
		return _contentContainer ?? (_contentContainer = new ContentContainer());
	}

	internal GUIContent Temp(string param, string cont = "", Texture2D serv = null)
	{
		_tempContent.text = param;
		_tempContent.tooltip = cont;
		_tempContent.image = serv;
		return _tempContent;
	}
}
