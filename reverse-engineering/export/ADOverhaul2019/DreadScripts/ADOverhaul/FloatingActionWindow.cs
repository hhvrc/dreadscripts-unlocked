using System;
using UnityEditor;
using UnityEngine;

namespace DreadScripts.ADOverhaul;

internal class FloatingActionWindow : EditorWindow
{
	private float _ErrorTemplate;

	private float taskTemplate;

	private int _ProducerTemplate;

	private Vector2 methodTemplate;

	private bool resolverTemplate;

	private Action _IteratorTemplate;

	private Action _RulesTemplate;

	private float _TokenizerTemplate;

	private float specificationTemplate;

	private bool accountTemplate;

	private bool managerTemplate;

	public bool _ParamTemplate = true;

	public bool m_EventTemplate = true;

	private static FloatingActionWindow _TestsTemplate;

	private void VisitAccount(Action key, Action vis, float field = 100f, float selection2 = 100f, bool ignorepol3 = true, bool moveconfig4 = true, bool issecond5 = true)
	{
		_IteratorTemplate = key;
		_RulesTemplate = vis;
		_TokenizerTemplate = field;
		specificationTemplate = selection2;
		accountTemplate = ignorepol3;
		managerTemplate = moveconfig4;
		_ParamTemplate = issecond5;
		resolverTemplate = true;
	}

	public void OnGUI()
	{
		if (resolverTemplate)
		{
			Event current = Event.current;
			using (new ScrollViewScope(ref methodTemplate))
			{
				EventType type = current.type;
				bool flag;
				bool flag2;
				switch (_ProducerTemplate)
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
				_ProducerTemplate++;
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
							if (_RulesTemplate != null)
							{
								_RulesTemplate();
							}
							else
							{
								_IteratorTemplate();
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
						_IteratorTemplate();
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
						base.position = new Rect(base.position.x, base.position.y, _ErrorTemplate, taskTemplate);
					}
				}
				else
				{
					Rect lastRect = GUILayoutUtility.GetLastRect();
					_ErrorTemplate = lastRect.width;
					taskTemplate = lastRect.height;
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

	internal static void AwakeAccount(Rect init, Action ord, Action res, float caller2 = 100f, float map3 = 100f, bool isresult4 = true, bool outputcont5 = true, bool isvisitor6 = true)
	{
		if (_TestsTemplate != null)
		{
			try
			{
				_TestsTemplate.Close();
			}
			catch
			{
				Debug.Log("Failed close");
				try
				{
					UnityEngine.Object.DestroyImmediate(_TestsTemplate);
				}
				catch
				{
					Debug.Log("Failed destroy??");
				}
			}
			_TestsTemplate = null;
		}
		_TestsTemplate = ScriptableObject.CreateInstance<FloatingActionWindow>();
		_TestsTemplate.VisitAccount(ord, res, caller2, map3, isresult4, outputcont5, isvisitor6);
		_TestsTemplate.ShowUtility();
		_TestsTemplate.position = init;
	}
}
