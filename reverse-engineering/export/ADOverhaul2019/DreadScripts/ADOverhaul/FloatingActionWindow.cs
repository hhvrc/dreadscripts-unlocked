using System;
using UnityEditor;
using UnityEngine;

namespace DreadScripts.ADOverhaul;

internal class FloatingActionWindow : EditorWindow
{
	private float measuredWidth;

	private float measuredHeight;

	private int passIndex;

	private Vector2 scrollPosition;

	private bool isInitialized;

	private Action drawAction;

	private Action measureAction;

	private float _TokenizerTemplate;

	private float specificationTemplate;

	private bool accountTemplate;

	private bool managerTemplate;

	public bool _ParamTemplate = true;

	public bool m_EventTemplate = true;

	private static FloatingActionWindow instance;

	private void Initialize(Action key, Action vis, float field = 100f, float selection2 = 100f, bool ignorepol3 = true, bool moveconfig4 = true, bool issecond5 = true)
	{
		drawAction = key;
		measureAction = vis;
		_TokenizerTemplate = field;
		specificationTemplate = selection2;
		accountTemplate = ignorepol3;
		managerTemplate = moveconfig4;
		_ParamTemplate = issecond5;
		isInitialized = true;
	}

	public void OnGUI()
	{
		if (isInitialized)
		{
			Event current = Event.current;
			using (new ScrollViewScope(ref scrollPosition))
			{
				EventType type = current.type;
				bool flag;
				bool flag2;
				switch (passIndex)
				{
				case 0:
					flag = true;
					flag2 = false;
					break;
				default:
					flag2 = false;
					flag = false;
					break;
				case 1:
					flag = false;
					flag2 = true;
					break;
				}
				passIndex++;
				using (new GUILayout.VerticalScope(GUILayout.ExpandWidth(expand: false)))
				{
					if (flag)
					{
						Color backgroundColor = GUI.backgroundColor;
						Color contentColor = GUI.contentColor;
						Color color = GUI.color;
						try
						{
							GUI.backgroundColor = (GUI.contentColor = (GUI.color = Color.clear));
							if (measureAction != null)
							{
								measureAction();
							}
							else
							{
								drawAction();
							}
						}
						finally
						{
							GUI.backgroundColor = backgroundColor;
							GUI.contentColor = contentColor;
							GUI.color = color;
						}
					}
					else
					{
						drawAction();
					}
				}
				if (type != EventType.Repaint)
				{
					return;
				}
				if (!flag)
				{
					if (flag2)
					{
						base.position = new Rect(base.position.x, base.position.y, measuredWidth, measuredHeight);
					}
				}
				else
				{
					Rect lastRect = GUILayoutUtility.GetLastRect();
					measuredWidth = lastRect.width;
					measuredHeight = lastRect.height;
				}
				return;
			}
		}
		Close();
	}

	private void OnLostFocus()
	{
		Close();
	}

	internal static void Open(Rect init, Action ord, Action res, float caller2 = 100f, float map3 = 100f, bool isresult4 = true, bool outputcont5 = true, bool isvisitor6 = true)
	{
		if (instance != null)
		{
			try
			{
				instance.Close();
			}
			catch
			{
				Debug.Log("Failed close");
				try
				{
					UnityEngine.Object.DestroyImmediate(instance);
				}
				catch
				{
					Debug.Log("Failed destroy??");
				}
			}
			instance = null;
		}
		instance = ScriptableObject.CreateInstance<FloatingActionWindow>();
		instance.Initialize(ord, res, caller2, map3, isresult4, outputcont5, isvisitor6);
		instance.ShowUtility();
		instance.position = init;
	}
}
