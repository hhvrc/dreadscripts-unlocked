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
			endLayoutGroupMethod = DestroyMapping(typeof(GUILayoutUtility), "EndLayoutGroup", BindingFlags.Static | BindingFlags.NonPublic);
		}
		return endLayoutGroupMethod;
	}

	public static object CreateSplitterState(params float[] relativeSizes)
	{
		return SplitterStateConstructor().Invoke(new object[1] { relativeSizes });
	}

	public static void BeginHorizontalSplit(object ident, GUIStyle selection = null, params GUILayoutOption[] options)
	{
		BeginSplit(ident, selection, allowtemplate: false, options);
	}

	public static void BeginVerticalSplit(object spec, GUIStyle pred = null, params GUILayoutOption[] options)
	{
		BeginSplit(spec, pred, allowtemplate: true, options);
	}

	public static void BeginSplit(object var1, GUIStyle cont = null, bool allowtemplate = true, params GUILayoutOption[] options)
	{
		BeginSplitMethod().Invoke(null, new object[4]
		{
			var1,
			cont ?? GUIStyle.none,
			allowtemplate,
			options
		});
	}

	public static void EndSplit()
	{
		EndLayoutGroupMethod().Invoke(null, null);
	}

	public static void DrawTitle(string var1)
	{
		DrawTitle(new GUIContent(var1));
	}

	public static void DrawTitle(GUIContent def)
	{
		EditorGUILayout.LabelField(def, EditorStyles.boldLabel);
		DrawHorizontalLine();
		GUILayout.Space(7f);
	}

	public static void DrawVerticalLine(Rect def = default(Rect), Color cfg = default(Color))
	{
		if (cfg == default(Color))
		{
			cfg = defaultLineColor;
		}
		if (def == default(Rect))
		{
			def = GUILayoutUtility.GetLastRect();
		}
		def.width = 1.5f;
		def.x -= 2f;
		EditorGUI.DrawRect(def, cfg);
	}

	public static void DrawHorizontalLine(Color last = default(Color))
	{
		if (last == default(Color))
		{
			last = defaultLineColor;
		}
		float height = 1.5f;
		Rect controlRect = EditorGUILayout.GetControlRect(GUILayout.Height(3.5f));
		controlRect.height = height;
		controlRect.y += 1f;
		controlRect.x -= 2f;
		controlRect.width += 6f;
		EditorGUI.DrawRect(controlRect, last);
	}

	public static void DrawUnderline(Rect init = default(Rect), Color attr = default(Color), float dir = 1.5f)
	{
		if (attr == default(Color))
		{
			attr = defaultLineColor;
		}
		if (init == default(Rect))
		{
			init = GUILayoutUtility.GetLastRect();
		}
		init.y += init.height + dir;
		init.height = dir;
		EditorGUI.DrawRect(init, attr);
		GUILayout.Space(dir * 3f);
	}

	static MethodInfo DestroyMapping(Type type_0, string instance, BindingFlags vis)
	{
		return type_0.GetMethod(instance, vis);
	}
}
