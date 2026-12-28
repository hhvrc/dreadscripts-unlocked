using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using UnityEditor;
using UnityEngine;

namespace DreadScripts.ADOverhaul;

internal static class GUILayoutUtils
{
	private static readonly Color defaultLineColor = new Color(0.33f, 0.33f, 0.33f);

	public static Type splitterGUILayoutType;

	private static Type splitterStateType;

	private static ConstructorInfo splitterStateConstructor;

	private static MethodInfo beginSplitMethod;

	private static MethodInfo endLayoutGroupMethod;

	[SpecialName]
	public static Type SplitterGUILayoutType()
	{
		return splitterGUILayoutType ?? (splitterGUILayoutType = Type.GetType("UnityEditor.SplitterGUILayout, UnityEditor, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null"));
	}

	[SpecialName]
	public static Type SplitterStateType()
	{
		return splitterStateType ?? (splitterStateType = Type.GetType("UnityEditor.SplitterState, UnityEditor, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null"));
	}

	[SpecialName]
	public static ConstructorInfo SplitterStateConstructor()
	{
		if (splitterStateConstructor == null)
		{
			splitterStateConstructor = SplitterStateType().GetConstructor(new Type[1] { typeof(float[]) });
		}
		return splitterStateConstructor;
	}

	[SpecialName]
	public static MethodInfo BeginSplitMethod()
	{
		if (beginSplitMethod == null)
		{
			beginSplitMethod = SplitterGUILayoutType().GetMethod("BeginSplit", new Type[4]
			{
				SplitterStateType(),
				typeof(GUIStyle),
				typeof(bool),
				typeof(GUILayoutOption[])
			});
		}
		return beginSplitMethod;
	}

	[SpecialName]
	public static MethodInfo EndLayoutGroupMethod()
	{
		if (endLayoutGroupMethod == null)
		{
			endLayoutGroupMethod = VisitIterator(typeof(GUILayoutUtility), "EndLayoutGroup", BindingFlags.Static | BindingFlags.NonPublic);
		}
		return endLayoutGroupMethod;
	}

	public static object CreateSplitterState(params float[] relativeSizes)
	{
		return SplitterStateConstructor().Invoke(new object[1] { relativeSizes });
	}

	public static void BeginHorizontalSplit(object var1, GUIStyle counter = null, params GUILayoutOption[] options)
	{
		BeginSplit(var1, counter, iscomp: false, options);
	}

	public static void BeginVerticalSplit(object reference, GUIStyle pred = null, params GUILayoutOption[] options)
	{
		BeginSplit(reference, pred, iscomp: true, options);
	}

	public static void BeginSplit(object var1, GUIStyle cfg = null, bool iscomp = true, params GUILayoutOption[] options)
	{
		BeginSplitMethod().Invoke(null, new object[4]
		{
			var1,
			cfg ?? GUIStyle.none,
			iscomp,
			options
		});
	}

	public static void EndSplit()
	{
		EndLayoutGroupMethod().Invoke(null, null);
	}

	public static void DrawTitle(string task)
	{
		DrawTitle(new GUIContent(task));
	}

	public static void DrawTitle(GUIContent v)
	{
		EditorGUILayout.LabelField(v, EditorStyles.boldLabel);
		DrawHorizontalLine();
		GUILayout.Space(7f);
	}

	public static void DrawVerticalLine(Rect param = default(Rect), Color token = default(Color))
	{
		if (token == default(Color))
		{
			token = defaultLineColor;
		}
		if (param == default(Rect))
		{
			param = GUILayoutUtility.GetLastRect();
		}
		param.width = 1.5f;
		param.x -= 2f;
		EditorGUI.DrawRect(param, token);
	}

	public static void DrawHorizontalLine(Color info = default(Color))
	{
		if (info == default(Color))
		{
			info = defaultLineColor;
		}
		float height = 1.5f;
		Rect controlRect = EditorGUILayout.GetControlRect(GUILayout.Height(3.5f));
		controlRect.height = height;
		controlRect.y += 1f;
		controlRect.x -= 2f;
		controlRect.width += 6f;
		EditorGUI.DrawRect(controlRect, info);
	}

	public static void DrawUnderline(Rect reference = default(Rect), Color pol = default(Color), float dic = 1.5f)
	{
		if (pol == default(Color))
		{
			pol = defaultLineColor;
		}
		if (reference == default(Rect))
		{
			reference = GUILayoutUtility.GetLastRect();
		}
		reference.y += reference.height + dic;
		reference.height = dic;
		EditorGUI.DrawRect(reference, pol);
		GUILayout.Space(dic * 3f);
	}

	static MethodInfo VisitIterator(Type type_0, string def, BindingFlags pol)
	{
		return type_0.GetMethod(def, pol);
	}
}
