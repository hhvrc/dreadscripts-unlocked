using System;
using UnityEditor;
using UnityEngine;

namespace DreadScripts.ControllerEditor;

internal class AutoSizedPopupWindow : EditorWindow
{
	private float measuredWidth;

	private float measuredHeight;

	private int guiPassCount;

	private Vector2 scrollPosition;

	private bool initialized;

	private Action drawContent;

	private Action measureContent;

	private float invocationThread;

	private float m_RoleThread;

	private bool paramThread;

	private bool _ModelThread;

	public bool tokenizerThread = true;

	public bool decoratorThread = true;

	private static AutoSizedPopupWindow instance;

	private void Initialize(Action value, Action col, float pool = 100f, float reference2 = 100f, bool countinfo3 = true, bool isspec4 = true, bool rejectinfo5 = true)
	{
		drawContent = value;
		measureContent = col;
		invocationThread = pool;
		m_RoleThread = reference2;
		paramThread = countinfo3;
		_ModelThread = isspec4;
		tokenizerThread = rejectinfo5;
		initialized = true;
	}

	public void OnGUI()
	{
		if (initialized)
		{
			Event current = Event.current;
			using (new ScrollViewScope(ref scrollPosition))
			{
				EventType type = current.type;
				bool flag;
				bool flag2;
				switch (guiPassCount)
				{
				case 1:
					flag = false;
					flag2 = true;
					break;
				default:
					flag2 = false;
					flag = false;
					break;
				case 0:
					flag = true;
					flag2 = false;
					break;
				}
				guiPassCount++;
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
							if (measureContent != null)
							{
								measureContent();
							}
							else
							{
								drawContent();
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
						drawContent();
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

	internal static void ShowAt(Rect task, Action cont, Action temp, float col2 = 100f, float param3 = 100f, bool isselection4 = true, bool dores5 = true, bool isreference6 = true)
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
		instance = ScriptableObject.CreateInstance<AutoSizedPopupWindow>();
		instance.Initialize(cont, temp, col2, param3, isselection4, dores5, isreference6);
		instance.ShowUtility();
		instance.position = task;
	}
}
