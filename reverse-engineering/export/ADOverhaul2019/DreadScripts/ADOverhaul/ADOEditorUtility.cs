using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.AnimatedValues;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Networking;
using VRC.Dynamics;
using VRC.SDK3.Avatars.Components;
using VRC.SDK3.Dynamics.Contact.Components;
using VRC.SDK3.Dynamics.PhysBone.Components;

namespace DreadScripts.ADOverhaul;

internal static class ADOEditorUtility
{
	[Flags]
	internal enum PositionFlag
	{
		Middle = 1,
		Right = 2,
		Left = 4,
		Top = 8,
		Bottom = 0x10,
		TopRight = 0x20,
		TopLeft = 0x40,
		BottomRight = 0x80,
		BottomLeft = 0x100,
		All = -1
	}

	internal class ResizeHandle
	{
		private struct ResizeZone
		{
			internal PositionFlag position;

			internal Rect rect;

			internal int index;
		}

		private int m_MapperTemplate;

		private Vector2 productTemplate = Vector2.zero;

		private readonly int _SetterTemplate = GUIUtility.GetControlID("ResizeStateControlID".GetHashCode(), FocusType.Passive);

		public Action _ObjectTemplate;

		public float m_VisitorTemplate;

		public float m_StatusTemplate;

		public float tokenTemplate;

		public float stateTemplate;

		private bool helperTemplate;

		private bool pageTemplate;

		[SpecialName]
		public bool GetRequest()
		{
			return helperTemplate;
		}

		[SpecialName]
		public void VisitRequest(bool ignoreinfo)
		{
			if (helperTemplate == ignoreinfo)
			{
				return;
			}
			helperTemplate = ignoreinfo;
			if (ignoreinfo)
			{
				if (m_VisitorTemplate != 0f)
				{
					m_StatusTemplate = m_VisitorTemplate;
				}
				else if (m_StatusTemplate != 0f)
				{
					m_VisitorTemplate = m_StatusTemplate;
				}
				else if (tokenTemplate != 0f)
				{
					stateTemplate = tokenTemplate;
				}
				else if (stateTemplate != 0f)
				{
					tokenTemplate = stateTemplate;
				}
			}
		}

		public ResizeHandle(bool evaluatesetup = false)
		{
			helperTemplate = evaluatesetup;
		}

		public void ResolveRequest()
		{
			m_VisitorTemplate = 0f;
			m_StatusTemplate = 0f;
			tokenTemplate = 0f;
			stateTemplate = 0f;
			_ObjectTemplate?.Invoke();
		}

		public Rect VerifyRequest(Rect init, PositionFlag vis = PositionFlag.Middle, Rect proc = default(Rect))
		{
			if (proc == default(Rect))
			{
				proc = new Rect(-1f, -1f, -1f, -1f);
			}
			bool flag = proc.x != -1f && proc.width != -1f;
			bool flag2 = proc.y != -1f && proc.height != -1f;
			float num = 10f;
			float num2 = init.width + m_VisitorTemplate + m_StatusTemplate;
			float num3 = init.height + tokenTemplate + stateTemplate;
			float num4 = init.x - (num2 - init.width) * CompareRequest(vis);
			float num5 = init.y - (init.height + tokenTemplate + stateTemplate - init.height) * InterruptRequest(vis);
			init.x = (flag ? Mathf.Clamp(num4, proc.x, proc.x + proc.width - num) : num4);
			init.width = (flag ? Mathf.Clamp(num2, num, proc.width - init.x) : num2);
			init.y = (flag2 ? Mathf.Clamp(num5, proc.y, proc.y + proc.height - num) : num5);
			init.height = (flag2 ? Mathf.Clamp(num3, num, proc.height - init.y) : num3);
			return init;
		}

		public void ConnectRequest(Rect ident, PositionFlag b = PositionFlag.Right | PositionFlag.Left, PositionFlag util = PositionFlag.Middle, float selection2 = 4f)
		{
			Event current = Event.current;
			if (pageTemplate && current.type == EventType.MouseUp)
			{
				if (GUIUtility.hotControl == _SetterTemplate)
				{
					GUIUtility.hotControl = 0;
				}
				ResolveRequest();
				current.Use();
				pageTemplate = false;
			}
			float num = selection2 * 2f;
			ResizeZone[] array = new ResizeZone[8]
			{
				new ResizeZone
				{
					position = PositionFlag.Left,
					index = 0,
					rect = new Rect(ident.x - selection2, ident.y + selection2, num, ident.height - num)
				},
				new ResizeZone
				{
					position = PositionFlag.TopLeft,
					index = 1,
					rect = new Rect(ident.x - selection2, ident.y - selection2, num, num)
				},
				new ResizeZone
				{
					position = PositionFlag.Top,
					index = 2,
					rect = new Rect(ident.x + selection2, ident.y - selection2, ident.width - num, num)
				},
				new ResizeZone
				{
					position = PositionFlag.TopRight,
					index = 3,
					rect = new Rect(ident.x + ident.width - selection2, ident.y - selection2, num, num)
				},
				new ResizeZone
				{
					position = PositionFlag.Right,
					index = 4,
					rect = new Rect(ident.x + ident.width - selection2, ident.y + selection2, num, ident.height - num)
				},
				new ResizeZone
				{
					position = PositionFlag.BottomRight,
					index = 5,
					rect = new Rect(ident.x + ident.width - selection2, ident.y + ident.height - selection2, num, num)
				},
				new ResizeZone
				{
					position = PositionFlag.Bottom,
					index = 6,
					rect = new Rect(ident.x + selection2, ident.y + ident.height - selection2, ident.width - num, num)
				},
				new ResizeZone
				{
					position = PositionFlag.BottomLeft,
					index = 7,
					rect = new Rect(ident.x - selection2, ident.y + ident.height - selection2, num, num)
				}
			};
			bool flag = current.button == 0;
			ResizeZone[] array2 = array;
			int num2 = 0;
			while (true)
			{
				ResizeZone resizeZone;
				MouseCursor pred;
				if (num2 < array2.Length)
				{
					resizeZone = array2[num2];
					if ((resizeZone.position & b) < resizeZone.position)
					{
						goto IL_03fb;
					}
					PositionFlag position = resizeZone.position;
					if (position > PositionFlag.Bottom)
					{
						if (position > PositionFlag.TopLeft)
						{
							if (position == PositionFlag.BottomRight)
							{
								goto IL_0344;
							}
							if (position == PositionFlag.BottomLeft)
							{
								goto IL_0348;
							}
						}
						else
						{
							if (position == PositionFlag.TopRight)
							{
								goto IL_0348;
							}
							if (position == PositionFlag.TopLeft)
							{
								goto IL_0344;
							}
						}
					}
					else
					{
						switch (position)
						{
						case PositionFlag.Middle:
						case PositionFlag.Middle | PositionFlag.Right:
							break;
						case PositionFlag.Right:
						case PositionFlag.Left:
							goto IL_036e;
						default:
							goto IL_077d;
						}
					}
					pred = MouseCursor.Arrow;
					goto IL_0370;
				}
				if (current.type != EventType.MouseDrag || GUIUtility.hotControl != _SetterTemplate)
				{
					break;
				}
				PositionFlag position2 = array[m_MapperTemplate].position;
				Vector2 vector = GUIUtility.GUIToScreenPoint(current.mousePosition) - productTemplate;
				if (pageTemplate)
				{
					if (!(vector.sqrMagnitude > new Vector2(15f, 15f).sqrMagnitude))
					{
						break;
					}
					pageTemplate = false;
				}
				if (vector != Vector2.zero)
				{
					if (position2 <= PositionFlag.Bottom)
					{
						switch (position2)
						{
						case PositionFlag.Right:
							break;
						case PositionFlag.Left:
							goto IL_0520;
						default:
							goto IL_0656;
						case PositionFlag.Middle:
						case PositionFlag.Middle | PositionFlag.Right:
							goto IL_077d;
						}
						m_StatusTemplate += vector.x;
						if (GetRequest())
						{
							if (!util.HasFlag(PositionFlag.Bottom))
							{
								stateTemplate += vector.x;
							}
							else
							{
								tokenTemplate += vector.x;
							}
						}
					}
					else if (position2 <= PositionFlag.TopLeft)
					{
						if (position2 == PositionFlag.TopRight)
						{
							m_StatusTemplate += vector.x;
							if (!GetRequest())
							{
								tokenTemplate -= vector.y;
							}
							else if (util.HasFlag(PositionFlag.Left))
							{
								m_StatusTemplate -= vector.y;
							}
							else
							{
								m_VisitorTemplate -= vector.y;
							}
						}
						else if (position2 == PositionFlag.TopLeft)
						{
							m_VisitorTemplate -= vector.x;
							if (!GetRequest())
							{
								tokenTemplate -= vector.y;
							}
							else
							{
								if (!util.HasFlag(PositionFlag.Bottom))
								{
									goto IL_0656;
								}
								tokenTemplate -= vector.x;
							}
						}
					}
					else
					{
						switch (position2)
						{
						case PositionFlag.BottomLeft:
							m_VisitorTemplate -= vector.x;
							if (!GetRequest())
							{
								stateTemplate += vector.y;
							}
							else if (!util.HasFlag(PositionFlag.Bottom))
							{
								stateTemplate += vector.x;
							}
							else
							{
								tokenTemplate += vector.x;
							}
							break;
						case PositionFlag.BottomRight:
							m_StatusTemplate += vector.x;
							if (!GetRequest())
							{
								stateTemplate += vector.y;
							}
							else if (util.HasFlag(PositionFlag.Top))
							{
								stateTemplate += vector.x;
							}
							else
							{
								tokenTemplate += vector.x;
							}
							break;
						}
					}
					goto IL_077d;
				}
				goto IL_078e;
				IL_0520:
				m_VisitorTemplate -= vector.x;
				if (GetRequest())
				{
					if (util.HasFlag(PositionFlag.Bottom))
					{
						tokenTemplate -= vector.x;
					}
					else
					{
						stateTemplate -= vector.x;
					}
				}
				goto IL_077d;
				IL_0370:
				CallManager(resizeZone.rect, pred);
				Rect rect = resizeZone.rect;
				if (m_AlgoTemplate)
				{
					rect.y += 46f;
				}
				if (flag && current.type == EventType.MouseDown && rect.Contains(current.mousePosition))
				{
					if (current.clickCount == 2)
					{
						pageTemplate = true;
					}
					m_MapperTemplate = resizeZone.index;
					GUIUtility.hotControl = _SetterTemplate;
					productTemplate = GUIUtility.GUIToScreenPoint(current.mousePosition);
					current.Use();
				}
				goto IL_03fb;
				IL_03fb:
				num2++;
				continue;
				IL_036e:
				pred = MouseCursor.ResizeHorizontal;
				goto IL_0370;
				IL_0656:
				stateTemplate -= vector.x;
				goto IL_077d;
				IL_078e:
				productTemplate = GUIUtility.GUIToScreenPoint(current.mousePosition);
				break;
				IL_077d:
				_ObjectTemplate?.Invoke();
				goto IL_078e;
				IL_0344:
				pred = MouseCursor.ResizeUpLeft;
				goto IL_0370;
				IL_0348:
				pred = MouseCursor.ResizeUpRight;
				goto IL_0370;
			}
		}

		public static float CompareRequest(PositionFlag instance, bool tokenclose = false)
		{
			if (!tokenclose)
			{
				if (instance.PrintAccount())
				{
					return 1f;
				}
				if (instance.FindAccount())
				{
					return 0f;
				}
			}
			else
			{
				if (instance.PrintAccount())
				{
					return 0f;
				}
				if (instance.FindAccount())
				{
					return 1f;
				}
			}
			return 0.5f;
		}

		public static float InterruptRequest(PositionFlag task, bool isattr = false)
		{
			bool flag = task.CollectAccount();
			bool flag2 = task.ValidateAccount();
			if (isattr)
			{
				if (flag)
				{
					return 1f;
				}
				if (flag2)
				{
					return 0f;
				}
			}
			else
			{
				if (flag2)
				{
					return 1f;
				}
				if (flag)
				{
					return 0f;
				}
			}
			return 0.5f;
		}
	}

	internal class SceneViewPanel : IDisposable
	{
		public readonly bool widthIsPercentage;

		public readonly bool consumeMouseDown = true;

		private readonly Rect area;

		public SceneViewPanel(SceneView spec, string second, float consumer, int key2, float setup3 = 20f, PositionFlag col4 = PositionFlag.BottomRight, ResizeHandle def5 = null)
			: this(spec, consumer, key2 + 2, setup3, col4, def5)
		{
			GUILayout.Label(second, ManageRequest()._WriterTemplate);
			RemoveManager(2, 0);
		}

		public SceneViewPanel(SceneView init, float cust, int position_third, float map2 = 20f, PositionFlag v3 = PositionFlag.BottomRight, ResizeHandle caller4 = null)
		{
			Handles.BeginGUI();
			Rect rect = init.ExcludeManager();
			Rect proc = new Rect(rect)
			{
				x = rect.x + 4f,
				y = rect.y + 4f,
				width = rect.width - 8f,
				height = rect.height - 8f
			};
			Rect rect2 = GetAnchoredRect(rect, cust, position_third, map2, v3, widthIsPercentage);
			if (caller4 != null)
			{
				rect2 = caller4.VerifyRequest(rect2, v3, proc);
				caller4.ConnectRequest(rect2, v3.RestartAccount(isreg: true));
			}
			area = ViewAccount(rect2);
			if (m_AlgoTemplate)
			{
				area.y += 46f;
			}
			GUILayout.BeginArea(area);
		}

		public SceneViewPanel(SceneView key, float cust, float state = 20f, PositionFlag config2 = PositionFlag.BottomRight, ResizeHandle map3 = null)
			: this(key, cust, 1, state, config2, map3)
		{
		}

		public void Dispose()
		{
			if (consumeMouseDown)
			{
				Event current = Event.current;
				if (current.type == EventType.MouseDown && !area.Contains(current.mousePosition))
				{
					current.Use();
					GUIUtility.hotControl = 0;
				}
			}
			GUILayout.EndArea();
			Handles.EndGUI();
		}

		private static Rect GetAnchoredRect(Rect reference, float result, int template_end, float instance2 = 20f, PositionFlag param3 = PositionFlag.Bottom, bool isident4 = false)
		{
			Rect result2 = reference;
			reference.x += 4f;
			reference.width -= 8f;
			float num = (isident4 ? (result * reference.width / 100f) : result);
			float num2 = (float)template_end * instance2;
			bool flag = param3.PrintAccount();
			bool num3 = param3.FindAccount();
			bool flag2 = param3.CollectAccount();
			bool flag3 = param3.ValidateAccount();
			float x = (num3 ? reference.x : (flag ? (reference.x + reference.width - num) : (reference.x + reference.width / 2f - num / 2f)));
			float y = (flag2 ? reference.y : (flag3 ? (reference.y + reference.height - num2) : (reference.y + reference.height / 2f - num2 / 2f)));
			result2.x = x;
			result2.y = y;
			result2.width = num;
			result2.height = num2;
			return result2;
		}
	}

	internal class Contents
	{
		internal readonly CachedIcon _ItemTemplate = StopParam("CollabConflict Icon", "ds-icon-updateAvailable", "Update Available");

		internal readonly CachedIcon m_DecoratorTemplate = StopParam("Refresh", "ds-icon-checkForUpdate", "Check For Update");

		internal readonly CachedIcon _InvocationTemplate = StopParam("console.infoicon.sml", "ds-icon-announcement");

		internal readonly CachedIcon exporterTemplate = StopParam("console.warnicon.sml", "ds-icon-warning");

		internal readonly CachedIcon fieldTemplate = StopParam("console.erroricon.sml", "ds-icon-error");

		internal readonly CachedIcon m_CallbackTemplate = StopParam("VerticalLayoutGroup Icon", "ds-icon-hamMenu");

		internal readonly CachedIcon m_FilterTemplate = StopParam("_Help", "ds-icon-help");

		internal readonly GUIContent _ProxyTemplate = PatchManager("TestPassed", "Up to Date!");

		internal readonly GUIContent m_ComparatorTemplate = PatchManager("UnityEditor.InspectorWindow");

		internal readonly GUIContent adapterTemplate = PatchManager("Refresh", "Reset");

		internal readonly GUIContent m_ThreadTemplate = PatchManager("FolderOpened Icon", "Select a folder");

		internal readonly GUIContent m_PrinterTemplate = PatchManager("editicon.sml");

		internal readonly GUIContent m_ComposerTemplate = PatchManager("settings");

		internal readonly GUIContent codeTemplate = PatchManager("Selectable Icon");

		internal readonly GUIContent _FacadeTemplate = PatchManager("eyeDropper.Large");

		internal readonly GUIContent m_ProcessTemplate = PatchManager("Toolbar Minus", "Remove selection from list");

		internal readonly GUIContent _ConnectionTemplate = PatchManager("CollabCreate Icon");

		internal readonly GUIContent _CustomerTemplate = PatchManager("IN LockButton");

		internal readonly GUIContent queueTemplate = PatchManager("IN LockButton on");

		internal readonly GUIContent _AnnotationTemplate = PatchManager("d_scenepicking_pickable_hover@2x");

		internal readonly GUIContent m_ValueTemplate = PatchManager("d_scenepicking_notpickable@2x");

		internal readonly GUIContent repositoryTemplate = PatchManager("d_CustomTool@2x");

		internal readonly GUIContent refTemplate = new GUIContent("X", "Clear");

		internal readonly GUIContent _CandidateTemplate = new GUIContent("Handle Size", "The size multiplier of the custom ADO gizmos");

		internal readonly GUIContent m_ExpressionTemplate = new GUIContent("Animated Foldouts", "Enable animated foldouts in the editor");

		internal readonly GUIContent m_StubTemplate = new GUIContent("Show Name Labels", "Show names of transforms when toggling or selecting");

		internal readonly GUIContent m_MockTemplate = new GUIContent("Label Color", "The color of text displayed in the scene view");

		internal readonly GUIContent _InstanceTemplate = new GUIContent("General Color", "The color of the handles used for editing");

		internal readonly GUIContent m_ListenerTemplate = new GUIContent("Active Color", "The color of handles that are selected");

		internal readonly GUIContent observerTemplate = new GUIContent("Inactive Color", "The color of handles that are not selected");

		internal readonly GUIContent m_ParameterTemplate = new GUIContent("Mixed Color", "The color of handles that are active in some of the currently selected PhysBones but not others");

		internal readonly GUIContent importerTemplate = new GUIContent("Selection Color", "The color of handles when selecting");

		internal readonly GUIContent m_RegTemplate = new GUIContent("Function", "What you'd like to set up on the avatar");

		internal readonly GUIContent messageTemplate = new GUIContent("Property & Tip Overlay", "Displays the overlay for tooltips and property selection on the scene view");

		internal readonly GUIContent bridgeTemplate = new GUIContent("Tooltips", "Displays tooltips on how to use the current tool");

		internal Contents()
		{
			_AnnotationTemplate.tooltip = "Scene view clicks are allowed while editing.";
			m_ValueTemplate.tooltip = "Scene view clicks are ignored while editing.";
			m_ComposerTemplate.tooltip = "Open ADO Settings";
			_FacadeTemplate.tooltip = "Copy from another component of the same type";
			codeTemplate.tooltip = "Select through the scene view";
			m_PrinterTemplate.tooltip = "Edit through the scene view";
		}
	}

	internal class Styles
	{
		internal static readonly Color m_IdentifierTemplate = new Color(0.357f, 0.357f, 0.357f);

		internal readonly GUILayoutOption[] m_GlobalTemplate = new GUILayoutOption[2]
		{
			GUILayout.Width(EditorGUIUtility.singleLineHeight),
			GUILayout.Height(EditorGUIUtility.singleLineHeight)
		};

		internal readonly GUIStyle policyTemplate = new GUIStyle(GUI.skin.label)
		{
			fontStyle = FontStyle.Bold,
			fontSize = 18,
			alignment = TextAnchor.MiddleLeft
		};

		internal readonly GUIStyle _DispatcherTemplate = new GUIStyle(GUI.skin.label)
		{
			fontStyle = FontStyle.Bold,
			fontSize = 14,
			alignment = TextAnchor.MiddleLeft
		};

		internal readonly GUIStyle m_CollectionTemplate = new GUIStyle(GUI.skin.label)
		{
			fontStyle = FontStyle.Bold,
			fontSize = 12,
			alignment = TextAnchor.MiddleLeft
		};

		internal readonly GUIStyle m_ReaderTemplate = new GUIStyle(GUI.skin.label)
		{
			padding = new RectOffset(1, 1, 1, 1),
			fixedWidth = 18f,
			fixedHeight = 18f
		};

		internal readonly GUIStyle poolTemplate = new GUIStyle(GUI.skin.label)
		{
			alignment = TextAnchor.MiddleCenter,
			richText = true
		};

		internal readonly GUIStyle _WriterTemplate = new GUIStyle(GUI.skin.label)
		{
			alignment = TextAnchor.MiddleCenter,
			fontStyle = FontStyle.Bold,
			richText = true
		};

		internal readonly GUIStyle _InterpreterTemplate = new GUIStyle(GUI.skin.label)
		{
			padding = new RectOffset(),
			margin = new RectOffset(1, 1, 1, 1)
		};

		internal readonly GUIStyle attributeTemplate = new GUIStyle(GUI.skin.label)
		{
			fontStyle = FontStyle.Bold,
			richText = true,
			wordWrap = true
		};

		internal readonly GUIStyle issuerTemplate = new GUIStyle(GUI.skin.button)
		{
			fontSize = 18,
			fontStyle = FontStyle.Bold
		};

		internal readonly GUIStyle m_WatcherTemplate = new GUIStyle(GUI.skin.label)
		{
			name = "Toggle"
		};

		internal readonly GUIStyle contextTemplate = new GUIStyle(GUI.skin.label)
		{
			richText = true
		};

		internal readonly GUIStyle m_SchemaTemplate = "AssetLabel";

		internal readonly GUIStyle _ReponseTemplate = "in bigtitle";

		internal readonly GUIStyle processorTemplate = new GUIStyle(GUI.skin.label)
		{
			alignment = TextAnchor.MiddleLeft,
			fontStyle = FontStyle.Italic,
			richText = true,
			fontSize = 11,
			normal = 
			{
				textColor = (EditorGUIUtility.isProSkin ? Color.gray : m_IdentifierTemplate)
			}
		};

		internal readonly GUIStyle _SingletonTemplate = new GUIStyle(GUI.skin.label)
		{
			alignment = TextAnchor.MiddleCenter,
			fontStyle = FontStyle.Italic,
			richText = true,
			fontSize = 11,
			normal = 
			{
				textColor = (EditorGUIUtility.isProSkin ? Color.gray : m_IdentifierTemplate)
			}
		};

		internal readonly GUIStyle procTemplate = new GUIStyle(GUI.skin.label)
		{
			alignment = TextAnchor.MiddleRight,
			fontStyle = FontStyle.Italic,
			richText = true,
			fontSize = 11,
			normal = 
			{
				textColor = (EditorGUIUtility.isProSkin ? Color.gray : m_IdentifierTemplate)
			}
		};

		internal readonly GUIStyle m_SystemDic = new GUIStyle(GUI.skin.label)
		{
			alignment = TextAnchor.MiddleLeft,
			fontStyle = FontStyle.Italic,
			richText = true,
			fontSize = 11,
			normal = 
			{
				textColor = (EditorGUIUtility.isProSkin ? Color.gray : m_IdentifierTemplate)
			},
			contentOffset = new Vector2(-3f, 1.5f)
		};

		internal readonly GUIStyle _StructDic = new GUIStyle(GUI.skin.label)
		{
			alignment = TextAnchor.MiddleLeft,
			fontStyle = FontStyle.Italic,
			richText = true,
			fontSize = 11,
			normal = 
			{
				textColor = (EditorGUIUtility.isProSkin ? Color.gray : m_IdentifierTemplate)
			},
			name = "Toggle",
			hover = 
			{
				textColor = new Color(0.3f, 0.7f, 1f)
			}
		};

		internal readonly Color[] configDic = new Color[3] { infoTemplate, m_InitializerTemplate, _AuthenticationTemplate };

		internal readonly GUIStyle modelDic = new GUIStyle(GUI.skin.button)
		{
			margin = new RectOffset(0, 0, 2, 0),
			padding = new RectOffset(1, 1, 1, 1)
		};

		internal readonly GUIStyle templateDic = new GUIStyle(GUI.skin.label)
		{
			stretchWidth = true,
			fontSize = 15,
			richText = true,
			margin = new RectOffset(10, 0, 0, 0),
			fontStyle = FontStyle.Bold
		};

		internal readonly GUIStyle dicDic = new GUIStyle("RL FooterButton");
	}

	internal enum EventCommands
	{
		Copy,
		Cut,
		Paste,
		Duplicate,
		Delete,
		SoftDelete,
		SelectAll,
		Find,
		FrameSelected,
		FrameSelectedWithLock,
		FocusProjectWindow
	}

	internal struct SphereHandle
	{
		internal string _ErrorDic;

		internal GUIStyle m_TaskDic;

		internal Vector3 producerDic;

		internal Quaternion methodDic;

		internal Vector3 m_ResolverDic;

		internal float _IteratorDic;

		internal float[] rulesDic;

		internal int m_TokenizerDic;

		internal Action _SpecificationDic;

		internal Func<SphereHandle, float[]> _AccountDic;

		internal Action<SphereHandle> managerDic;

		private static object NewCandidate;

		internal static SphereHandle CountWrapper(Vector3 instance, string token = "", float dic = 0.05f, int position_asset2 = -1, Action init3 = null)
		{
			return new SphereHandle
			{
				managerDic = NewWrapper,
				m_TaskDic = new GUIStyle(EditorStyles.boldLabel),
				_AccountDic = (SphereHandle sc) => new float[1] { HandleUtility.DistanceToCircle(sc.producerDic, sc._IteratorDic / 2f) },
				producerDic = instance,
				_IteratorDic = dic,
				_ErrorDic = token,
				m_TokenizerDic = position_asset2,
				_SpecificationDic = init3
			};
		}

		internal void SetWrapper()
		{
			managerDic(this);
		}

		internal float[] DeleteWrapper()
		{
			return _AccountDic(this);
		}

		internal static void NewWrapper(SphereHandle value)
		{
			Handles.SphereHandleCap(value.m_TokenizerDic, value.producerDic, Quaternion.identity, value._IteratorDic, EventType.Repaint);
			if (!string.IsNullOrWhiteSpace(value._ErrorDic))
			{
				LogoutManager(value._ErrorDic, value.producerDic, value._IteratorDic, value.m_TaskDic);
			}
		}

		internal static bool CalculateCandidate()
		{
			return NewCandidate == null;
		}
	}

	internal sealed class BannerDownloader
	{
		private Texture2D testsDic;

		private bool m_RequestDic = true;

		private readonly string m_WrapperDic;

		private readonly bool algoDic;

		private readonly string mappingDic;

		internal bool _ParserDic;

		internal bool definitionDic;

		private bool _InitializerDic;

		private bool m_InfoDic;

		[SpecialName]
		internal Texture2D ChangeWrapper()
		{
			if (!_ParserDic)
			{
				if (definitionDic)
				{
					return null;
				}
				if (algoDic && !_InitializerDic)
				{
					_InitializerDic = true;
					definitionDic = true;
					UpdateWrapper();
					return null;
				}
				return null;
			}
			if (m_RequestDic && !testsDic)
			{
				InsertWrapper();
			}
			return testsDic;
		}

		internal BannerDownloader(string i, bool requiresvisitor, string proc, bool isfirst2 = false)
		{
			m_WrapperDic = i;
			algoDic = requiresvisitor;
			mappingDic = proc;
		}

		internal void UpdateWrapper()
		{
			if (InsertWrapper())
			{
				return;
			}
			UnityWebRequest authenticationDic = new UnityWebRequest(m_WrapperDic)
			{
				downloadHandler = new DownloadHandlerBuffer()
			};
			authenticationDic.SendWebRequest().completed += delegate
			{
				if (authenticationDic.isDone && !authenticationDic.isHttpError && !authenticationDic.isNetworkError)
				{
					try
					{
						byte[] data = authenticationDic.downloadHandler.data;
						testsDic = new Texture2D(0, 0);
						testsDic.LoadImage(data);
						testsDic.Apply();
						_ParserDic = true;
						if (!string.IsNullOrWhiteSpace(mappingDic))
						{
							CachedIcon.SaveToCache(data, mappingDic);
							m_RequestDic = true;
						}
						return;
					}
					finally
					{
						authenticationDic.Dispose();
					}
				}
				authenticationDic.Dispose();
			};
			definitionDic = false;
		}

		internal bool InsertWrapper()
		{
			if (m_RequestDic && !string.IsNullOrWhiteSpace(mappingDic))
			{
				m_RequestDic = false;
				Texture2D texture2D = CachedIcon.LoadFromCache(mappingDic);
				if (texture2D != null)
				{
					testsDic = texture2D;
					_ParserDic = true;
					definitionDic = false;
					m_RequestDic = true;
				}
			}
			return testsDic;
		}

		internal void PrepareWrapper()
		{
			if (ResolveWrapper())
			{
				Rect aspectRect = GUILayoutUtility.GetAspectRect((float)ChangeWrapper().width / (float)ChangeWrapper().height);
				ReadWrapper(aspectRect);
			}
		}

		internal void ListWrapper(EditorWindow setup, float cust = 0f, float dir = 60f)
		{
			if (ResolveWrapper())
			{
				if (setup == null)
				{
					PrepareWrapper();
				}
				else
				{
					ManageWrapper(setup.position.width, setup.position.height, cust, dir);
				}
			}
		}

		internal void ManageWrapper(float ident, float col, float rule = 0f, float cfg2 = 60f)
		{
			float num = (float)ChangeWrapper().height / (float)ChangeWrapper().width;
			float num2 = ident;
			float num3 = num2 * num;
			float num4 = col - cfg2;
			if (num3 > num4)
			{
				num3 = num4;
				num2 = num3 / num;
			}
			Rect rect = GUILayoutUtility.GetRect(num2, num3, GUILayout.ExpandWidth(expand: false));
			rect.x += (ident - num2) / 2f + rule;
			ReadWrapper(rect);
		}

		private void ReadWrapper(Rect last)
		{
			Event current = Event.current;
			if (current.type == EventType.MouseDown && last.Contains(current.mousePosition) && current.button == 0)
			{
				Application.OpenURL("https://dreadrith.com/links");
				current.Use();
			}
			if (Event.current.type == EventType.Repaint)
			{
				EditorGUIUtility.AddCursorRect(last, MouseCursor.Link);
			}
			GUI.DrawTexture(last, ChangeWrapper());
		}

		internal bool ResolveWrapper()
		{
			if (m_InfoDic)
			{
				return true;
			}
			if (!(ChangeWrapper() == null))
			{
				if (Event.current.type == EventType.Layout)
				{
					m_InfoDic = true;
				}
				return true;
			}
			return false;
		}
	}

	internal sealed class ReadableTexture : IDisposable
	{
		internal bool isTemporary;

		internal Texture2D texture;

		internal ReadableTexture(Texture2D param)
		{
			try
			{
				param.GetPixel(0, 0);
				isTemporary = false;
				texture = param;
			}
			catch
			{
				int width = param.width;
				int height = param.height;
				isTemporary = true;
				param.filterMode = FilterMode.Point;
				RenderTexture temporary = RenderTexture.GetTemporary(width, height);
				temporary.filterMode = FilterMode.Point;
				RenderTexture.active = temporary;
				Graphics.Blit(param, temporary);
				Texture2D texture2D = new Texture2D(width, height);
				texture2D.ReadPixels(new Rect(0f, 0f, width, height), 0, 0);
				RenderTexture.active = null;
				texture = texture2D;
			}
		}

		public void Dispose()
		{
			if (isTemporary)
			{
				UnityEngine.Object.DestroyImmediate(texture);
			}
		}

		public static implicit operator Texture2D(ReadableTexture ident)
		{
			return ident.texture;
		}
	}

	internal sealed class CachedIcon
	{
		private bool canResolve = true;

		private GUIContent content;

		private Texture2D texture;

		private readonly string cacheKey;

		private readonly string tooltip;

		[SpecialName]
		private GUIContent GetContent()
		{
			if (content.image == null && canResolve)
			{
				content = new GUIContent(GetTexture())
				{
					tooltip = tooltip
				};
			}
			return content;
		}

		[SpecialName]
		internal Texture2D GetTexture()
		{
			if (canResolve && texture == null)
			{
				canResolve = false;
				ResolveTexture();
				canResolve = texture != null;
			}
			return texture;
		}

		public CachedIcon(Texture2D i, string visitor, string template = "")
		{
			texture = i;
			cacheKey = visitor;
			tooltip = template;
			if (texture == null)
			{
				ResolveTexture();
			}
			else
			{
				SaveToCache(i.EncodeToPNG(), visitor);
			}
			content = new GUIContent(i)
			{
				tooltip = template
			};
		}

		private void ResolveTexture()
		{
			texture = LoadFromCache(cacheKey);
		}

		private static byte[] ToBytes(int[] item)
		{
			byte[] array = new byte[item.Length];
			for (int i = 0; i < item.Length; i++)
			{
				array[i] = (byte)item[i];
			}
			return array;
		}

		private static int[] ToInts(byte[] v)
		{
			int num = v.Length;
			int[] array = new int[num];
			for (int i = 0; i < num; i++)
			{
				array[i] = v[i];
			}
			return array;
		}

		internal static Texture2D LoadFromCache(string item)
		{
			int[] intArray = SessionState.GetIntArray(item, null);
			if (intArray != null)
			{
				try
				{
					byte[] data = ToBytes(intArray);
					Texture2D texture2D = new Texture2D(0, 0);
					texture2D.LoadImage(data);
					texture2D.Apply();
					return texture2D;
				}
				catch (Exception exception)
				{
					UnityEngine.Debug.LogException(exception);
					SessionState.EraseIntArray(item);
				}
			}
			return null;
		}

		internal static void SaveToCache(byte[] setup, string map)
		{
			int[] value = ToInts(setup);
			SessionState.SetIntArray(map, value);
		}

		public static implicit operator GUIContent(CachedIcon last)
		{
			return last.GetContent();
		}
	}

	internal struct ShapeSnapshot
	{
		internal readonly UnityEngine.Object target;

		internal bool isCollider;

		internal readonly Transform rootTransform;

		internal readonly int shapeType;

		internal float radius;

		internal float height;

		internal Vector3 position;

		internal Quaternion rotation;

		internal static object GetCandidate;

		internal ShapeSnapshot(VRCPhysBoneColliderBase item)
		{
			target = item;
			isCollider = true;
			rootTransform = item.GetRootTransform();
			shapeType = (int)item.shapeType;
			radius = item.radius;
			height = item.height;
			position = item.position;
			rotation = item.rotation;
		}

		internal ShapeSnapshot(ContactBase config)
		{
			target = config;
			isCollider = false;
			rootTransform = config.GetRootTransform();
			shapeType = (int)config.shapeType;
			radius = config.radius;
			height = config.height;
			position = config.position;
			rotation = config.rotation;
		}

		internal void Apply()
		{
			if (!isCollider)
			{
				ContactBase obj = (ContactBase)target;
				obj.radius = radius;
				obj.height = height;
				obj.position = position;
				obj.rotation = rotation;
				obj.shapeType = (ContactBase.ShapeType)shapeType;
			}
			else
			{
				VRCPhysBoneColliderBase obj2 = (VRCPhysBoneColliderBase)target;
				obj2.radius = radius;
				obj2.height = height;
				obj2.position = position;
				obj2.rotation = rotation;
			}
		}

		internal void ApplyTo(ContactBase v)
		{
			v.radius = radius;
			v.height = height;
			v.position = position;
			v.rotation = rotation;
			v.shapeType = (ContactBase.ShapeType)shapeType;
		}

		internal void ApplyTo(VRCPhysBoneCollider ident)
		{
			ident.radius = radius;
			ident.height = height;
			ident.position = position;
			ident.rotation = rotation;
			ident.shapeType = (VRCPhysBoneColliderBase.ShapeType)shapeType;
		}

		internal static bool CustomizeCandidate()
		{
			return GetCandidate == null;
		}
	}

	internal class BoneChainTree
	{
		internal readonly VRCPhysBone physBone;

		internal readonly Transform rootTransform;

		internal readonly List<BoneNode> nodes;

		internal readonly int maxDepth;

		internal List<List<BoneNode>> chains;

		[SpecialName]
		internal IEnumerable<Matrix4x4> GetNodeMatrices()
		{
			return nodes.Select((BoneNode b) => b.matrix);
		}

		internal BoneChainTree(VRCPhysBone item)
		{
			physBone = item;
			rootTransform = item.GetRootTransform();
			nodes = new List<BoneNode>();
			BuildNodes(rootTransform, 0);
			maxDepth = nodes.Max((BoneNode b) => b.depth);
		}

		internal void BuildNodes(Transform def, int pred_Y)
		{
			bool flag = false;
			BoneNode boneNode = new BoneNode();
			BoneNode child = null;
			BoneNode boneNode2 = null;
			Quaternion q = def.rotation;
			List<Transform> list = new List<Transform>();
			for (int i = 0; i < def.childCount; i++)
			{
				Transform child2 = def.GetChild(i);
				if (!physBone.ignoreTransforms.Contains(child2))
				{
					list.Add(child2);
				}
			}
			bool isLeaf;
			if (!(isLeaf = list.Count == 0))
			{
				if (list.Count > 1)
				{
					if (physBone.multiChildType == VRCPhysBoneBase.MultiChildType.Average)
					{
						Vector3 zero = Vector3.zero;
						foreach (Transform item in list)
						{
							zero += item.position;
						}
						zero /= (float)list.Count;
						Vector3 toDirection = zero - def.position;
						q = def.rotation * Quaternion.FromToRotation(def.up, toDirection);
						boneNode2 = (child = new BoneNode
						{
							tree = this,
							rootTransform = rootTransform,
							matrix = Matrix4x4.TRS(zero, q, def.lossyScale),
							depth = pred_Y + 1,
							isVirtual = true,
							isLeaf = true,
							parent = boneNode
						});
					}
					else if (physBone.multiChildType == VRCPhysBoneBase.MultiChildType.Ignore)
					{
						flag = true;
					}
				}
			}
			else if (!(physBone.endpointPosition != Vector3.zero))
			{
				if (nodes.Count != 0)
				{
					q = nodes[nodes.Count - 1].matrix.rotation;
				}
			}
			else
			{
				Vector3 pos = def.TransformPoint(physBone.endpointPosition);
				q = def.rotation * Quaternion.FromToRotation(Vector3.up, Vector3.Normalize(physBone.endpointPosition));
				BoneNode obj = new BoneNode
				{
					tree = this,
					rootTransform = rootTransform,
					matrix = Matrix4x4.TRS(pos, q, def.lossyScale),
					depth = pred_Y + 1,
					isVirtual = true,
					isLeaf = true,
					parent = boneNode
				};
				child = obj;
				boneNode2 = obj;
			}
			if (!flag)
			{
				boneNode.tree = this;
				boneNode.rootTransform = rootTransform;
				boneNode.transform = def;
				boneNode.matrix = Matrix4x4.TRS(def.position, q, def.lossyScale);
				boneNode.depth = pred_Y;
				boneNode.isLeaf = isLeaf;
				boneNode.child = child;
				BoneNode boneNode3 = nodes.LastOrDefault();
				if (boneNode3 != null && !boneNode3.isLeaf && boneNode3.child == null)
				{
					boneNode3.child = boneNode;
					boneNode.parent = boneNode3;
				}
				nodes.Add(boneNode);
			}
			if (boneNode2 != null)
			{
				nodes.Add(boneNode2);
			}
			foreach (Transform item2 in list)
			{
				BuildNodes(item2, pred_Y + 1);
			}
		}

		internal void BuildChains()
		{
			HashSet<BoneNode> hashSet = new HashSet<BoneNode>();
			chains = new List<List<BoneNode>>();
			foreach (BoneNode node in nodes)
			{
				if (!hashSet.Contains(node))
				{
					List<BoneNode> list = new List<BoneNode>();
					for (BoneNode boneNode = node; boneNode != null; boneNode = boneNode.child)
					{
						list.Add(boneNode);
						hashSet.Add(boneNode);
					}
					chains.Add(list);
				}
			}
		}
	}

	internal class BoneNode
	{
		internal BoneChainTree tree;

		internal Transform rootTransform;

		internal Transform transform;

		internal Matrix4x4 matrix;

		internal bool isVirtual;

		internal bool isLeaf;

		internal int depth;

		internal BoneNode child;

		internal BoneNode parent;

		[SpecialName]
		internal Vector3 GetPosition()
		{
			return matrix.GetColumn(3);
		}

		[SpecialName]
		internal float GetScale()
		{
			return Mathf.Max(matrix.lossyScale.x, matrix.lossyScale.y, matrix.lossyScale.z);
		}

		[SpecialName]
		internal float GetNormalizedDepth()
		{
			return 1f / (float)tree.maxDepth * (float)depth;
		}

		internal float EvaluateCurve(AnimationCurve key)
		{
			if (key != null && key.length >= 2)
			{
				return key.Evaluate(GetNormalizedDepth());
			}
			return 1f;
		}
	}

	internal readonly struct PhysBoneParameter
	{
		internal readonly string suffix;

		internal readonly AnimatorControllerParameterType parameterType;

		internal readonly bool hasBackingField;

		private readonly FieldInfo valueField;

		internal static object CreateCandidate;

		internal PhysBoneParameter(string ident, AnimatorControllerParameterType cont, string temp)
		{
			suffix = ident;
			parameterType = cont;
			valueField = (string.IsNullOrWhiteSpace(temp) ? null : typeof(VRCPhysBoneBase).GetField(temp, BindingFlags.Instance | BindingFlags.Public));
			hasBackingField = valueField != null;
		}

		internal float GetFloat(VRCPhysBoneBase reference)
		{
			return (float)valueField.GetValue(reference);
		}

		internal bool GetBool(VRCPhysBoneBase res)
		{
			return (bool)valueField.GetValue(res);
		}

		public string GetValueString(VRCPhysBoneBase asset)
		{
			if (parameterType != AnimatorControllerParameterType.Bool)
			{
				return GetFloat(asset).ToString();
			}
			return GetBool(asset).ToString();
		}

		internal static bool CancelCandidate()
		{
			return CreateCandidate == null;
		}
	}

	[Serializable]
	[CompilerGenerated]
	private sealed class _003C_003Ec
	{
		public static readonly _003C_003Ec advisorDic = new _003C_003Ec();

		public static Func<ParameterInfo, Type> _ConsumerDic;

		public static Func<Type, string> attrDic;

		public static Func<Type, string> recordDic;

		public static Func<VRCAvatarDescriptor.CustomAnimLayer, RuntimeAnimatorController> m_ItemDic;

		internal Type RemoveAlgo(ParameterInfo p)
		{
			return p.ParameterType;
		}

		internal string DestroyAlgo(Type ht)
		{
			return ht.Name;
		}

		internal string CreateAlgo(Type ht)
		{
			return ht.Name;
		}

		internal RuntimeAnimatorController CloneAlgo(VRCAvatarDescriptor.CustomAnimLayer l)
		{
			return l.animatorController;
		}
	}

	[CompilerGenerated]
	private sealed class _003C_003Ec__DisplayClass19_0<T> where T : UnityEngine.Object
	{
		public Func<T, bool> acceptConditions;

		internal static object ComputeCandidate;

		internal bool SetMapping(T c)
		{
			if (NewMapping((UnityEngine.Object)c, (UnityEngine.Object)null))
			{
				return acceptConditions?.Invoke(c) ?? true;
			}
			return false;
		}

		internal bool DeleteMapping(T el)
		{
			return acceptConditions?.Invoke(el) ?? true;
		}

		internal static bool NewMapping(UnityEngine.Object object_0, UnityEngine.Object object_1)
		{
			return object_0 != object_1;
		}

		internal static bool InitCandidate()
		{
			return ComputeCandidate == null;
		}
	}

	[CompilerGenerated]
	private sealed class _003C_003Ec__DisplayClass20_0<T> where T : UnityEngine.Object
	{
		public Func<T, bool> acceptConditions;

		private static object EnableCandidate;

		internal bool SelectMapping(T c)
		{
			if (RunMapping((UnityEngine.Object)c, (UnityEngine.Object)null))
			{
				return acceptConditions?.Invoke(c) ?? true;
			}
			return false;
		}

		internal static bool RunMapping(UnityEngine.Object object_0, UnityEngine.Object object_1)
		{
			return object_0 != object_1;
		}

		internal static bool ForgotCandidate()
		{
			return EnableCandidate == null;
		}
	}

	[CompilerGenerated]
	private sealed class _003C_003Ec__DisplayClass24_0<T> where T : UnityEngine.Object
	{
		public T[] enumerable;

		internal static object RevertCandidate;

		internal void WriteMapping(SerializedProperty sp)
		{
			T[] array = enumerable;
			for (int i = 0; i < array.Length; i++)
			{
				_003C_003Ec__DisplayClass24_1<T> _003C_003Ec__DisplayClass24_ = new _003C_003Ec__DisplayClass24_1<T>
				{
					e = array[i]
				};
				if (sp.WriteManager(_003C_003Ec__DisplayClass24_.ManageMapping) < 0)
				{
					int num = DefineMapping(sp) + 1;
					PushMapping(sp, num);
					InsertMapping(UpdateMapping(sp, num - 1), (UnityEngine.Object)_003C_003Ec__DisplayClass24_.e);
				}
			}
			ListMapping(PrepareMapping(sp));
		}

		internal static int DefineMapping(SerializedProperty serializedProperty_0)
		{
			return serializedProperty_0.arraySize;
		}

		internal static void PushMapping(SerializedProperty serializedProperty_0, int int_0)
		{
			serializedProperty_0.arraySize = int_0;
		}

		internal static SerializedProperty UpdateMapping(SerializedProperty serializedProperty_0, int int_0)
		{
			return serializedProperty_0.GetArrayElementAtIndex(int_0);
		}

		internal static void InsertMapping(SerializedProperty serializedProperty_0, UnityEngine.Object object_0)
		{
			serializedProperty_0.objectReferenceValue = object_0;
		}

		internal static SerializedObject PrepareMapping(SerializedProperty serializedProperty_0)
		{
			return serializedProperty_0.serializedObject;
		}

		internal static bool ListMapping(SerializedObject serializedObject_0)
		{
			return serializedObject_0.ApplyModifiedProperties();
		}

		internal static bool CalcDatabase()
		{
			return RevertCandidate == null;
		}
	}

	[CompilerGenerated]
	private sealed class _003C_003Ec__DisplayClass24_1<T> where T : UnityEngine.Object
	{
		public T e;

		private static object AwakeDatabase;

		internal bool ManageMapping(SerializedProperty e2, int _)
		{
			return ResolveMapping(ReadMapping(e2), (UnityEngine.Object)e);
		}

		static UnityEngine.Object ReadMapping(SerializedProperty serializedProperty_0)
		{
			return serializedProperty_0.objectReferenceValue;
		}

		static bool ResolveMapping(UnityEngine.Object object_0, UnityEngine.Object object_1)
		{
			return object_0 == object_1;
		}

		internal static bool SortDatabase()
		{
			return AwakeDatabase == null;
		}
	}

	[CompilerGenerated]
	private sealed class _003C_003Ec__DisplayClass26_0<T> where T : UnityEngine.Object
	{
		public T[] enumerable;

		internal static object NewDatabase;

		internal void VerifyMapping(SerializedProperty sp)
		{
			T[] array = enumerable;
			for (int i = 0; i < array.Length; i++)
			{
				int num = sp.WriteManager(new _003C_003Ec__DisplayClass26_1<T>
				{
					e = array[i]
				}.ComputeMapping);
				if (num >= 0)
				{
					ConnectMapping(sp, num);
				}
			}
			InterruptMapping(CompareMapping(sp));
		}

		internal static void ConnectMapping(SerializedProperty serializedProperty_0, int int_0)
		{
			serializedProperty_0.DeleteArrayElementAtIndex(int_0);
		}

		internal static SerializedObject CompareMapping(SerializedProperty serializedProperty_0)
		{
			return serializedProperty_0.serializedObject;
		}

		internal static bool InterruptMapping(SerializedObject serializedObject_0)
		{
			return serializedObject_0.ApplyModifiedProperties();
		}

		internal static bool CalculateDatabase()
		{
			return NewDatabase == null;
		}
	}

	[CompilerGenerated]
	private sealed class _003C_003Ec__DisplayClass26_1<T> where T : UnityEngine.Object
	{
		public T e;

		internal static object TestDatabase;

		internal bool ComputeMapping(SerializedProperty e2, int i)
		{
			return InitMapping(StartMapping(e2), (UnityEngine.Object)e);
		}

		static UnityEngine.Object StartMapping(SerializedProperty serializedProperty_0)
		{
			return serializedProperty_0.objectReferenceValue;
		}

		static bool InitMapping(UnityEngine.Object object_0, UnityEngine.Object object_1)
		{
			return object_0 == object_1;
		}

		internal static bool LoginDatabase()
		{
			return TestDatabase == null;
		}
	}

	[StructLayout(LayoutKind.Auto)]
	[CompilerGenerated]
	private struct _003CHandleTask_003Ed__18<T> : IAsyncStateMachine
	{
		public int _003C_003E1__state;

		public AsyncTaskMethodBuilder<T> _003C_003Et__builder;

		public Task<T> taskHandle;

		public Action onComplete;

		public Action<Exception> onFailure;

		public Action OnCancelled;

		public Action<T> onSuccess;

		public Action onFinale;

		private TaskAwaiter<T> _003C_003Eu__1;

		private void MoveNext()
		{
			int num = _003C_003E1__state;
			T result;
			try
			{
				object obj;
				try
				{
					TaskAwaiter<T> awaiter;
					if (num != 0)
					{
						awaiter = taskHandle.GetAwaiter();
						if (!awaiter.IsCompleted)
						{
							num = 0;
							_003C_003E1__state = 0;
							_003C_003Eu__1 = awaiter;
							_003C_003Et__builder.AwaitUnsafeOnCompleted(ref awaiter, ref this);
							return;
						}
					}
					else
					{
						awaiter = _003C_003Eu__1;
						_003C_003Eu__1 = default(TaskAwaiter<T>);
						num = -1;
						_003C_003E1__state = -1;
					}
					obj = awaiter.GetResult();
				}
				catch
				{
					obj = default(T);
				}
				if (!smethod_0((Task)taskHandle))
				{
					smethod_1((object)"FATAL ERROR! Task not completed?");
				}
				else
				{
					if (onComplete != null)
					{
						try
						{
							onComplete();
						}
						catch (Exception exception_)
						{
							smethod_2(exception_);
							throw;
						}
					}
					if (smethod_3((Task)taskHandle) && !smethod_4((Task)taskHandle))
					{
						Exception ex = smethod_6((Exception)smethod_5((Task)taskHandle));
						if (onFailure != null)
						{
							try
							{
								onFailure(ex);
							}
							catch (Exception ex2)
							{
								smethod_2(ex2);
								throw ex2;
							}
						}
						else
						{
							smethod_2(ex);
						}
					}
					else if (smethod_3((Task)taskHandle) || !smethod_4((Task)taskHandle))
					{
						try
						{
							onSuccess((T)obj);
						}
						catch (Exception ex3)
						{
							smethod_2(ex3);
							throw ex3;
						}
					}
					else if (OnCancelled != null)
					{
						try
						{
							OnCancelled();
						}
						catch (Exception ex4)
						{
							smethod_2(ex4);
							throw ex4;
						}
					}
					if (onFinale != null)
					{
						try
						{
							onFinale();
						}
						catch (Exception ex5)
						{
							smethod_2(ex5);
							throw ex5;
						}
					}
				}
				result = (T)obj;
			}
			catch (Exception exception)
			{
				_003C_003E1__state = -2;
				_003C_003Et__builder.SetException(exception);
				return;
			}
			_003C_003E1__state = -2;
			_003C_003Et__builder.SetResult(result);
		}

		void IAsyncStateMachine.MoveNext()
		{
			//ILSpy generated this explicit interface implementation from .override directive in MoveNext
			this.MoveNext();
		}

		[DebuggerHidden]
		private void SetStateMachine(IAsyncStateMachine stateMachine)
		{
			_003C_003Et__builder.SetStateMachine(stateMachine);
		}

		void IAsyncStateMachine.SetStateMachine(IAsyncStateMachine stateMachine)
		{
			//ILSpy generated this explicit interface implementation from .override directive in SetStateMachine
			this.SetStateMachine(stateMachine);
		}

		internal static bool smethod_0(Task task_0)
		{
			return task_0.IsCompleted;
		}

		internal static void smethod_1(object object_0)
		{
			UnityEngine.Debug.LogError(object_0);
		}

		internal static void smethod_2(Exception exception_0)
		{
			UnityEngine.Debug.LogException(exception_0);
		}

		internal static bool smethod_3(Task task_0)
		{
			return task_0.IsFaulted;
		}

		internal static bool smethod_4(Task task_0)
		{
			return task_0.IsCanceled;
		}

		internal static AggregateException smethod_5(Task task_0)
		{
			return task_0.Exception;
		}

		internal static Exception smethod_6(Exception exception_0)
		{
			return exception_0.GetBaseException();
		}
	}

	private static readonly Queue<Action> m_RequestTemplate = new Queue<Action>();

	internal static string m_WrapperTemplate = Application.unityVersion;

	internal static bool m_AlgoTemplate = m_WrapperTemplate.Contains("2022");

	private static readonly Stack<(Rect, MouseCursor)> m_MappingTemplate = new Stack<(Rect, MouseCursor)>();

	private static bool m_ParserTemplate;

	private static MethodInfo m_DefinitionTemplate;

	internal static Color m_InitializerTemplate = new Color(0.56f, 0.94f, 0.47f);

	internal static Color infoTemplate = new Color(1f, 0.25f, 0.25f);

	internal static Color _AuthenticationTemplate = new Color(0.99f, 0.95f, 0f);

	internal static Color _ClientTemplate = new Color(0.3f, 0.7f, 1f);

	internal static Color workerTemplate = new Color(0.7f, 0.3f, 1f);

	internal static Color _ContainerTemplate = new Color(1f, 0.65f, 0f);

	internal static Color m_ExceptionTemplate = new Color(1f, 0.5f, 0.7f);

	internal static Contents _PropertyTemplate;

	internal static Styles m_DescriptorTemplate;

	private static Mesh m_FactoryTemplate;

	private static Material _TagTemplate;

	private static readonly int configurationTemplate = Shader.PropertyToID("_Color");

	private static readonly int m_ParamsTemplate = "RadiusHandleHash".GetHashCode();

	internal static MethodInfo m_SerializerTemplate;

	internal static Type m_InterceptorTemplate;

	internal static bool _DatabaseTemplate;

	internal static Type m_ValTemplate;

	internal static Type m_MerchantTemplate;

	internal static FieldInfo _ClassTemplate;

	internal static FieldInfo m_PredicateTemplate;

	internal static Type m_ServerTemplate;

	internal static MethodInfo _RuleTemplate;

	internal static readonly BannerDownloader m_RoleTemplate = new BannerDownloader("https://raw.githubusercontent.com/Dreadrith/DreadScripts/main/Other/DreadBanner.png", requiresvisitor: true, "DreadBanner.png");

	private static Texture2D registryTemplate;

	internal static readonly string[] strategyTemplate = new string[23]
	{
		"IsLocal", "Viseme", "Voice", "GestureLeft", "GestureRight", "GestureLeftWeight", "GestureRightWeight", "AngularY", "VelocityX", "VelocityY",
		"VelocityZ", "VelocityMagnitude", "Upright", "Grounded", "Seated", "AFK", "TrackingType", "VRMode", "MuteSelf", "InStation",
		"Earmuffs", "IsOnFriendsList", "AvatarVersion"
	};

	internal static readonly string[] m_IndexerTemplate = new string[23]
	{
		"Head", "Torso", "Hand", "Foot", "Finger", "FingerIndex", "FingerMiddle", "FingerRing", "FingerLittle", "HandL",
		"FootL", "FingerL", "FingerIndexL", "FingerMiddleL", "FingerRingL", "FingerLittleL", "HandR", "FootR", "FingerR", "FingerIndexR",
		"FingerMiddleR", "FingerRingR", "FingerLittleR"
	};

	internal static PhysBoneParameter[] _BroadcasterTemplate = new PhysBoneParameter[5]
	{
		new PhysBoneParameter("_IsGrabbed", AnimatorControllerParameterType.Bool, "param_IsGrabbedValue"),
		new PhysBoneParameter("_IsPosed", AnimatorControllerParameterType.Bool, "param_IsPosedValue"),
		new PhysBoneParameter("_Stretch", AnimatorControllerParameterType.Float, "param_StretchValue"),
		new PhysBoneParameter("_Squish", AnimatorControllerParameterType.Float, "param_SquishValue"),
		new PhysBoneParameter("_Angle", AnimatorControllerParameterType.Float, "param_AngleValue")
	};

	internal static bool PrintAccount(this PositionFlag setup)
	{
		if (setup.HasFlag(PositionFlag.Right) || setup.HasFlag(PositionFlag.TopRight))
		{
			return true;
		}
		return setup.HasFlag(PositionFlag.BottomRight);
	}

	internal static bool FindAccount(this PositionFlag ident)
	{
		if (!ident.HasFlag(PositionFlag.Left) && !ident.HasFlag(PositionFlag.TopLeft))
		{
			return ident.HasFlag(PositionFlag.BottomLeft);
		}
		return true;
	}

	internal static bool CollectAccount(this PositionFlag v)
	{
		if (!v.HasFlag(PositionFlag.Top) && !v.HasFlag(PositionFlag.TopLeft))
		{
			return v.HasFlag(PositionFlag.TopRight);
		}
		return true;
	}

	internal static bool ValidateAccount(this PositionFlag info)
	{
		if (!info.HasFlag(PositionFlag.Bottom) && !info.HasFlag(PositionFlag.BottomLeft))
		{
			return info.HasFlag(PositionFlag.BottomRight);
		}
		return true;
	}

	public static PositionFlag RestartAccount(this PositionFlag reference, bool isreg = false, bool isc = false)
	{
		PositionFlag positionFlag = reference switch
		{
			PositionFlag.Right => PositionFlag.Left | PositionFlag.Top | PositionFlag.Bottom,
			PositionFlag.Left => PositionFlag.Right | PositionFlag.Top | PositionFlag.Bottom,
			PositionFlag.Bottom => PositionFlag.Right | PositionFlag.Left | PositionFlag.Top,
			PositionFlag.Top => PositionFlag.Right | PositionFlag.Left | PositionFlag.Bottom,
			PositionFlag.BottomRight => PositionFlag.Left | PositionFlag.Top,
			PositionFlag.BottomLeft => PositionFlag.Right | PositionFlag.Top,
			PositionFlag.TopLeft => PositionFlag.Right | PositionFlag.Bottom,
			PositionFlag.TopRight => PositionFlag.Left | PositionFlag.Bottom,
			_ => PositionFlag.Middle,
		};
		if (isreg)
		{
			positionFlag &= ~(PositionFlag.Top | PositionFlag.Bottom);
		}
		if (isc)
		{
			positionFlag &= ~(PositionFlag.Right | PositionFlag.Left);
		}
		return positionFlag;
	}

	internal static Rect ViewAccount(Rect instance, float attr = 2f)
	{
		return SearchAccount(instance, new Color(0.03f, 0.03f, 0.03f, 0.5f), new Color(0.137f, 0.137f, 0.137f, 0.5f), attr);
	}

	internal static Rect SearchAccount(Rect v, Color cont, Color third, float def2 = 3f)
	{
		float num = def2 + 2f;
		Rect position = v;
		position.x -= num / 2f;
		position.width += num;
		position.y -= num / 2f;
		position.height += num;
		if (cont != Color.clear)
		{
			GUI.DrawTexture(v, RunParam(cont), ScaleMode.StretchToFill, alphaBlend: true, 0f, cont, 0f, 8f);
		}
		if (third != Color.clear)
		{
			GUI.DrawTexture(position, RunParam(third), ScaleMode.StretchToFill, alphaBlend: true, 0f, third, def2, 8f);
		}
		Rect result = v;
		result.x += 4f;
		result.width -= 8f;
		result.y += 4f;
		result.height -= 8f;
		return result;
	}

	internal static bool QueryAccount(this AnimationCurve res, float visitor, out Keyframe state, out Keyframe selection2)
	{
		state = default(Keyframe);
		selection2 = default(Keyframe);
		if (res.length == 0)
		{
			return false;
		}
		if (res.length != 1)
		{
			int num = 0;
			Keyframe keyframe;
			while (true)
			{
				if (num < res.length)
				{
					keyframe = res[num];
					if (keyframe.time == visitor)
					{
						break;
					}
					if (!(keyframe.time >= visitor))
					{
						state = keyframe;
						num++;
						continue;
					}
					selection2 = keyframe;
					return true;
				}
				return false;
			}
			state = (selection2 = keyframe);
			return true;
		}
		state = res[0];
		return false;
	}

	internal static bool OrderAccount(this AnimationCurve init, float map, out float template)
	{
		template = 0f;
		if (!init.QueryAccount(map, out var state, out var selection))
		{
			return false;
		}
		if (state.time == selection.time)
		{
			template = state.outTangent;
			return true;
		}
		template = ConcatAccount(state, selection, map);
		return true;
	}

	internal static float EnableAccount(float config, float pol, float serv, float def2, float pred3)
	{
		float num = 2f * pol;
		float num2 = serv - config;
		float num3 = 2f * config - 5f * pol + 4f * serv - def2;
		float num4 = 0f - config + 3f * pol - 3f * serv + def2;
		return 0.5f * (num + num2 * pred3 + num3 * pred3 * pred3 + num4 * pred3 * pred3 * pred3);
	}

	internal static float ConcatAccount(Keyframe last, Keyframe token, float proc)
	{
		float num = token.time - last.time;
		float num2 = 57.29578f * Mathf.Atan(last.outTangent);
		float num3 = 57.29578f * Mathf.Atan(token.inTangent);
		float value = last.value;
		float value2 = token.value;
		float config = last.value + Mathf.Tan(num2 + 180f) * num;
		float def = token.value + Mathf.Tan(num3 + 180f) * num;
		float num4 = EnableAccount(config, value, value2, def, proc);
		return (EnableAccount(config, value, value2, def, proc + 1E-05f) - num4) / 1E-05f;
	}

	internal static bool LogoutAccount(this AnimatorController init, string token, AnimatorControllerParameterType comp, float last2)
	{
		bool num = init.parameters.All((AnimatorControllerParameter p) => p.name != token);
		if (num)
		{
			init.AddParameter(new AnimatorControllerParameter
			{
				name = token,
				type = comp,
				defaultBool = (last2 != 0f),
				defaultInt = (int)last2,
				defaultFloat = last2
			});
		}
		return num;
	}

	internal static void ExcludeAccount(Action last)
	{
		bool num = m_RequestTemplate.Count == 0;
		m_RequestTemplate.Enqueue(last);
		if (num)
		{
			EditorApplication.delayCall = (EditorApplication.CallbackFunction)Delegate.Remove(EditorApplication.delayCall, new EditorApplication.CallbackFunction(AddAccount));
			EditorApplication.delayCall = (EditorApplication.CallbackFunction)Delegate.Combine(EditorApplication.delayCall, new EditorApplication.CallbackFunction(AddAccount));
		}
	}

	private static void AddAccount()
	{
		while (m_RequestTemplate.Count != 0)
		{
			Action action = m_RequestTemplate.Dequeue();
			try
			{
				action();
			}
			catch (Exception exception)
			{
				UnityEngine.Debug.LogException(exception);
			}
		}
		EditorApplication.delayCall = (EditorApplication.CallbackFunction)Delegate.Remove(EditorApplication.delayCall, new EditorApplication.CallbackFunction(AddAccount));
	}

	internal static async Task<T> PublishAccount<T>(this Task<T> spec, Action<T> ivk, Action<Exception> c = null, Action ident2 = null, Action item3 = null, Action ident4 = null)
	{
		object obj;
		try
		{
			obj = await spec;
		}
		catch
		{
			obj = default(T);
		}
		if (!_003CHandleTask_003Ed__18<T>.smethod_0((Task)spec))
		{
			_003CHandleTask_003Ed__18<T>.smethod_1((object)"FATAL ERROR! Task not completed?");
		}
		else
		{
			if (item3 != null)
			{
				try
				{
					item3();
				}
				catch (Exception exception_)
				{
					_003CHandleTask_003Ed__18<T>.smethod_2(exception_);
					throw;
				}
			}
			if (_003CHandleTask_003Ed__18<T>.smethod_3((Task)spec) && !_003CHandleTask_003Ed__18<T>.smethod_4((Task)spec))
			{
				Exception ex = _003CHandleTask_003Ed__18<T>.smethod_6((Exception)_003CHandleTask_003Ed__18<T>.smethod_5((Task)spec));
				if (c != null)
				{
					try
					{
						c(ex);
					}
					catch (Exception ex2)
					{
						_003CHandleTask_003Ed__18<T>.smethod_2(ex2);
						throw ex2;
					}
				}
				else
				{
					_003CHandleTask_003Ed__18<T>.smethod_2(ex);
				}
			}
			else if (_003CHandleTask_003Ed__18<T>.smethod_3((Task)spec) || !_003CHandleTask_003Ed__18<T>.smethod_4((Task)spec))
			{
				try
				{
					ivk((T)obj);
				}
				catch (Exception ex3)
				{
					_003CHandleTask_003Ed__18<T>.smethod_2(ex3);
					throw ex3;
				}
			}
			else if (ident2 != null)
			{
				try
				{
					ident2();
				}
				catch (Exception ex4)
				{
					_003CHandleTask_003Ed__18<T>.smethod_2(ex4);
					throw ex4;
				}
			}
			if (ident4 != null)
			{
				try
				{
					ident4();
				}
				catch (Exception ex5)
				{
					_003CHandleTask_003Ed__18<T>.smethod_2(ex5);
					throw ex5;
				}
			}
		}
		return (T)obj;
	}

	internal static void InstantiateAccount<T>(Rect instance, Action<T> pol, Func<T, bool> temp = null, Action token2 = null) where T : UnityEngine.Object
	{
		Event current = Event.current;
		if ((current.type == EventType.DragPerform || current.type == EventType.DragUpdated) && instance.Contains(current.mousePosition))
		{
			T val = (typeof(T).IsSubclassOf(typeof(Component)) ? DragAndDrop.objectReferences.Select(delegate(UnityEngine.Object o)
			{
				GameObject obj = o as GameObject;
				return ((object)obj == null) ? null : obj.GetComponent<T>();
			}).FirstOrDefault((T c) => _003C_003Ec__DisplayClass19_0<T>.NewMapping((UnityEngine.Object)c, (UnityEngine.Object)null) && (temp?.Invoke(c) ?? true)) : DragAndDrop.objectReferences.OfType<T>().FirstOrDefault((T el) => temp?.Invoke(el) ?? true));
			bool flag;
			if (flag = val != null)
			{
				token2?.Invoke();
				DragAndDrop.visualMode = DragAndDropVisualMode.Copy;
			}
			if (current.type == EventType.DragPerform && flag)
			{
				DragAndDrop.AcceptDrag();
				pol(val);
			}
			current.Use();
		}
	}

	internal static void RevertAccount<T>(Rect res, Action<IEnumerable<T>> vis, Func<T, bool> dir = null, Action item2 = null) where T : UnityEngine.Object
	{
		Event current = Event.current;
		if ((current.type == EventType.DragPerform || current.type == EventType.DragUpdated) && res.Contains(current.mousePosition))
		{
			T[] array = (typeof(T).IsSubclassOf(typeof(Component)) ? (from c in DragAndDrop.objectReferences.Select(delegate(UnityEngine.Object o)
				{
					GameObject obj = o as GameObject;
					return ((object)obj == null) ? null : obj.GetComponent<T>();
				})
				where _003C_003Ec__DisplayClass20_0<T>.RunMapping((UnityEngine.Object)c, (UnityEngine.Object)null) && (dir?.Invoke(c) ?? true)
				select c).ToArray() : DragAndDrop.objectReferences.OfType<T>().ToArray());
			bool flag;
			if (flag = array.Length != 0)
			{
				item2?.Invoke();
				DragAndDrop.visualMode = DragAndDropVisualMode.Copy;
			}
			if (current.type == EventType.DragPerform && flag)
			{
				DragAndDrop.AcceptDrag();
				vis(array);
			}
			current.Use();
		}
	}

	internal static PositionFlag ReflectManager(PositionFlag asset, Rect ivk, PositionFlag third = PositionFlag.All)
	{
		CallManager(ivk, MouseCursor.Pan);
		float num = ivk.width / 3f;
		float num2 = ivk.height / 3f;
		foreach (PositionFlag item in PositionFlag.All.ListManager())
		{
			if (item == (PositionFlag)0 || (item & (item - 1)) != 0)
			{
				continue;
			}
			Rect rect = ivk;
			if (item.PrintAccount())
			{
				rect.x += num * 2f;
			}
			else if (!item.FindAccount())
			{
				rect.x += num;
			}
			if (item.ValidateAccount())
			{
				rect.y += num2 * 2f;
			}
			else if (!item.CollectAccount())
			{
				rect.y += num2;
			}
			rect.width = num;
			rect.height = num2;
			float num3 = 3f;
			float num4 = 1.5f;
			Rect v = rect;
			v.x += num4;
			v.y += num4;
			v.width -= num3;
			v.height -= num3;
			SearchAccount(v, Color.clear, Color.grey);
			if (third.HasFlag(item))
			{
				if (Event.current.type == EventType.Repaint)
				{
					if (!rect.Contains(Event.current.mousePosition))
					{
						SearchAccount(rect, new Color(0.5f, 0.5f, 0.5f, 0.3f), Color.clear);
						continue;
					}
					asset = item;
					SearchAccount(rect, new Color(0.5f, 1f, 0.5f, 0.33f), Color.clear);
				}
			}
			else
			{
				SearchAccount(rect, new Color(1f, 0.5f, 0.5f, 0.5f), Color.clear);
			}
		}
		return asset;
	}

	internal static void CountManager<T>(SerializedProperty setup) where T : UnityEngine.Object
	{
		bool hasMultipleDifferentValues;
		if (!(hasMultipleDifferentValues = setup.hasMultipleDifferentValues))
		{
			for (int i = 0; i < setup.arraySize; i++)
			{
				SerializedProperty arrayElementAtIndex = setup.GetArrayElementAtIndex(i);
				if (arrayElementAtIndex == null)
				{
					continue;
				}
				if (arrayElementAtIndex.objectReferenceValue == null)
				{
					setup.DeleteArrayElementAtIndex(i);
					i--;
					continue;
				}
				using (new GUILayout.HorizontalScope())
				{
					EditorGUILayout.PropertyField(arrayElementAtIndex, GUIContent.none);
					if (AwakeManager(PrepareRequest().m_ProcessTemplate, ManageRequest().m_ReaderTemplate))
					{
						setup.DeleteArrayElementAtIndex(i);
					}
				}
			}
		}
		Rect controlRect = EditorGUILayout.GetControlRect(GUILayout.ExpandWidth(expand: true));
		GUIContent content = (hasMultipleDifferentValues ? new GUIContent("Editing Multiple Lists", "Editing multiple lists with different values is not supported.") : new GUIContent("[Drag And Drop Or Click Here]"));
		GUI.Label(controlRect, content, ManageRequest()._SingletonTemplate);
		if (hasMultipleDifferentValues)
		{
			return;
		}
		RevertAccount<T>(controlRect, setup.DeleteManager<T>);
		if (CalculateManager(controlRect))
		{
			InstantiateManager(null, typeof(T), null, null, createitem3: true, null, delegate(UnityEngine.Object o)
			{
				setup.SetManager<T>(o.PrepareManager<T>());
			});
		}
	}

	internal static void SetManager<T>(this SerializedProperty last, params T[] elements) where T : UnityEngine.Object
	{
		last.DeleteManager(elements);
	}

	internal static void DeleteManager<T>(this SerializedProperty setup, IEnumerable<T> ord) where T : UnityEngine.Object
	{
		T[] enumerable = (ord as T[]) ?? ord.ToArray();
		setup.DefineManager(delegate(SerializedProperty sp)
		{
			T[] array = enumerable;
			for (int i = 0; i < array.Length; i++)
			{
				_003C_003Ec__DisplayClass24_1<T> _003C_003Ec__DisplayClass24_ = new _003C_003Ec__DisplayClass24_1<T>();
				_003C_003Ec__DisplayClass24_.e = array[i];
				if (sp.WriteManager(_003C_003Ec__DisplayClass24_.ManageMapping) < 0)
				{
					int num = _003C_003Ec__DisplayClass24_0<T>.DefineMapping(sp) + 1;
					_003C_003Ec__DisplayClass24_0<T>.PushMapping(sp, num);
					_003C_003Ec__DisplayClass24_0<T>.InsertMapping(_003C_003Ec__DisplayClass24_0<T>.UpdateMapping(sp, num - 1), (UnityEngine.Object)_003C_003Ec__DisplayClass24_.e);
				}
			}
			_003C_003Ec__DisplayClass24_0<T>.ListMapping(_003C_003Ec__DisplayClass24_0<T>.PrepareMapping(sp));
		});
	}

	internal static void NewManager<T>(this SerializedProperty asset, params T[] elements) where T : UnityEngine.Object
	{
		asset.SelectManager(elements);
	}

	internal static void SelectManager<T>(this SerializedProperty var1, IEnumerable<T> vis) where T : UnityEngine.Object
	{
		T[] enumerable = (vis as T[]) ?? vis.ToArray();
		var1.DefineManager(delegate(SerializedProperty sp)
		{
			T[] array = enumerable;
			for (int i = 0; i < array.Length; i++)
			{
				_003C_003Ec__DisplayClass26_1<T> _003C_003Ec__DisplayClass26_ = new _003C_003Ec__DisplayClass26_1<T>();
				_003C_003Ec__DisplayClass26_.e = array[i];
				int num = sp.WriteManager(_003C_003Ec__DisplayClass26_.ComputeMapping);
				if (num >= 0)
				{
					_003C_003Ec__DisplayClass26_0<T>.ConnectMapping(sp, num);
				}
			}
			_003C_003Ec__DisplayClass26_0<T>.InterruptMapping(_003C_003Ec__DisplayClass26_0<T>.CompareMapping(sp));
		});
	}

	internal static void RunManager<T>(this SerializedProperty first, bool acceptivk, params T[] elements) where T : UnityEngine.Object
	{
		first.StopManager(elements, acceptivk);
	}

	internal static void StopManager<T>(this SerializedProperty first, IEnumerable<T> cont, bool istemplate) where T : UnityEngine.Object
	{
		if (istemplate)
		{
			first.DeleteManager(cont);
		}
		else
		{
			first.SelectManager(cont);
		}
	}

	internal static int WriteManager(this SerializedProperty info, Func<SerializedProperty, int, bool> result)
	{
		int num = info.arraySize - 1;
		while (true)
		{
			if (num >= 0)
			{
				SerializedProperty arrayElementAtIndex = info.GetArrayElementAtIndex(num);
				if (result(arrayElementAtIndex, num))
				{
					break;
				}
				num--;
				continue;
			}
			return -1;
		}
		return num;
	}

	internal static void DefineManager(this SerializedProperty reference, Action<SerializedProperty> selection)
	{
		if (reference.hasMultipleDifferentValues)
		{
			string propertyPath = reference.propertyPath;
			UnityEngine.Object[] targetObjects = reference.serializedObject.targetObjects;
			for (int i = 0; i < targetObjects.Length; i++)
			{
				SerializedProperty obj = new SerializedObject(targetObjects[i]).FindProperty(propertyPath);
				selection(obj);
			}
		}
		else
		{
			selection(reference);
		}
	}

	internal static bool PushManager(this ref bool init)
	{
		return init = !init;
	}

	internal static Rect UpdateManager(this ref Rect value, float second, bool allowpool = false, float cont2 = -1f, bool iscfg3 = false, bool removespec4 = true)
	{
		Rect result = value;
		result.width = (allowpool ? second : (second * value.width / 100f));
		result.height = value.height;
		result.x = ((cont2 == -1f) ? value.x : (iscfg3 ? cont2 : (value.x + cont2 * value.width / 100f)));
		result.y = value.y;
		if (removespec4)
		{
			value.x = result.x + result.width;
			value.width -= result.width;
		}
		return result;
	}

	internal static void InsertManager(this AnimBool def, Action pol, Action rule = null)
	{
		if (def.faded != 0f)
		{
			EditorGUILayout.BeginFadeGroup(def.faded);
			pol();
			if (rule != null && !(0f >= def.faded) && def.faded < 1f)
			{
				rule();
			}
			EditorGUILayout.EndFadeGroup();
		}
	}

	internal static T PrepareManager<T>(this UnityEngine.Object spec) where T : UnityEngine.Object
	{
		if (!typeof(T).IsSubclassOf(typeof(Component)))
		{
			return spec as T;
		}
		GameObject obj = spec as GameObject;
		if ((object)obj == null)
		{
			return null;
		}
		return obj.GetComponent<T>();
	}

	internal static IEnumerable<T> ListManager<T>(this T task) where T : Enum
	{
		return Enum.GetValues(typeof(T)).Cast<T>().Where(delegate(T value)
		{
			ref T reference = ref task;
			object flag = value;
			return reference.HasFlag((Enum)flag);
		});
	}

	internal static void ManageManager<T>(this IEnumerable<T> item, Action<T> ord)
	{
		foreach (T item2 in item)
		{
			ord(item2);
		}
	}

	public static Func<T, bool> ReadManager<T>(this Func<T, bool> first, Func<T, bool> col)
	{
		return (T arg) => first(arg) && col(arg);
	}

	internal static Type ResolveManager(string asset)
	{
		Type type = Type.GetType(asset);
		if (!(type != null))
		{
			Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
			for (int i = 0; i < assemblies.Length; i++)
			{
				Type[] types = assemblies[i].GetTypes();
				type = types.FirstOrDefault((Type t) => t.FullName == asset);
				if (!(type != null))
				{
					type = types.FirstOrDefault((Type t) => t.Name == asset);
					if (type != null)
					{
						return type;
					}
					continue;
				}
				return type;
			}
			return null;
		}
		return type;
	}

	internal static Dictionary<Transform, Transform> VerifyManager(Transform ident, Transform ivk, bool ignoreutil, params Transform[] transformsToFind)
	{
		Dictionary<Transform, Transform> dictionary = new Dictionary<Transform, Transform>();
		foreach (Transform transform in transformsToFind)
		{
			if (transform.IsChildOf(ident))
			{
				string n = AnimationUtility.CalculateTransformPath(transform, ident);
				Transform transform2 = ivk.Find(n);
				if (!(transform2 == null && ignoreutil))
				{
					dictionary.Add(transform, transform2);
				}
			}
			else if (!ignoreutil)
			{
				dictionary.Add(transform, null);
			}
		}
		return dictionary;
	}

	internal static Dictionary<T, T> ConnectManager<T>(Transform var1, Transform result, bool isrole, params T[] componentsToFind) where T : Component
	{
		Dictionary<T, T> dictionary = new Dictionary<T, T>();
		foreach (T val in componentsToFind)
		{
			if (!val.transform.IsChildOf(var1))
			{
				if (!isrole)
				{
					dictionary.Add(val, null);
				}
				continue;
			}
			string n = AnimationUtility.CalculateTransformPath(val.transform, var1);
			Transform transform = result.Find(n);
			if (!(transform == null))
			{
				T[] components = val.GetComponents<T>();
				T[] components2 = transform.GetComponents<T>();
				int num = Array.IndexOf(components, val);
				if (!(num >= components2.Length && isrole))
				{
					dictionary.Add(val, components2[num]);
				}
			}
			else if (!isrole)
			{
				dictionary.Add(val, null);
			}
		}
		return dictionary;
	}

	internal static GUIContent CompareManager(this SerializedProperty var1)
	{
		return new GUIContent(var1.displayName, var1.tooltip);
	}

	internal static object InterruptManager(this SerializedProperty setup)
	{
		SerializedPropertyType propertyType = setup.propertyType;
		switch (propertyType)
		{
		default:
			return null;
		case SerializedPropertyType.Integer:
			return setup.intValue;
		case SerializedPropertyType.Boolean:
			return setup.boolValue;
		case SerializedPropertyType.Float:
			return setup.floatValue;
		case SerializedPropertyType.String:
			return setup.stringValue;
		case SerializedPropertyType.Color:
			return setup.colorValue;
		case SerializedPropertyType.ObjectReference:
			return setup.objectReferenceValue;
		case SerializedPropertyType.LayerMask:
			return setup.intValue;
		case SerializedPropertyType.Enum:
			return setup.enumValueIndex;
		case SerializedPropertyType.Vector2:
			return setup.vector2Value;
		case SerializedPropertyType.Vector3:
			return setup.vector3Value;
		case SerializedPropertyType.Vector4:
			return setup.vector4Value;
		case SerializedPropertyType.Rect:
			return setup.rectValue;
		case SerializedPropertyType.ArraySize:
			return setup.arraySize;
		case SerializedPropertyType.Character:
			return (char)setup.intValue;
		case SerializedPropertyType.AnimationCurve:
			return setup.animationCurveValue;
		case SerializedPropertyType.Bounds:
			return setup.boundsValue;
		case SerializedPropertyType.Quaternion:
			return setup.quaternionValue;
		case SerializedPropertyType.ExposedReference:
			return setup.exposedReferenceValue;
		case SerializedPropertyType.FixedBufferSize:
			return setup.fixedBufferSize;
		case SerializedPropertyType.Vector2Int:
			return setup.vector2IntValue;
		case SerializedPropertyType.Vector3Int:
			return setup.vector3IntValue;
		case SerializedPropertyType.RectInt:
			return setup.rectIntValue;
		case SerializedPropertyType.BoundsInt:
			return setup.boundsIntValue;
		case SerializedPropertyType.Generic:
		case SerializedPropertyType.Gradient:
		case SerializedPropertyType.ManagedReference:
			UnityEngine.Debug.LogWarning("Property type " + propertyType.ToString() + " does not support get value.");
			return null;
		}
	}

	internal static void ComputeManager(this SerializedProperty instance, object pred)
	{
		SerializedPropertyType propertyType = instance.propertyType;
		switch (propertyType)
		{
		case SerializedPropertyType.Integer:
			instance.intValue = (int)pred;
			break;
		case SerializedPropertyType.Boolean:
			instance.boolValue = (bool)pred;
			break;
		case SerializedPropertyType.Float:
			instance.floatValue = (float)pred;
			break;
		case SerializedPropertyType.String:
			instance.stringValue = (string)pred;
			break;
		case SerializedPropertyType.Color:
			instance.colorValue = (Color)pred;
			break;
		case SerializedPropertyType.ObjectReference:
			instance.objectReferenceValue = (UnityEngine.Object)pred;
			break;
		case SerializedPropertyType.LayerMask:
			instance.intValue = (int)pred;
			break;
		case SerializedPropertyType.Enum:
			instance.enumValueIndex = (int)pred;
			break;
		case SerializedPropertyType.Vector2:
			instance.vector2Value = (Vector2)pred;
			break;
		case SerializedPropertyType.Vector3:
			instance.vector3Value = (Vector3)pred;
			break;
		case SerializedPropertyType.Vector4:
			instance.vector4Value = (Vector4)pred;
			break;
		case SerializedPropertyType.Rect:
			instance.rectValue = (Rect)pred;
			break;
		case SerializedPropertyType.ArraySize:
			instance.arraySize = (int)pred;
			break;
		case SerializedPropertyType.Character:
			instance.intValue = (char)pred;
			break;
		case SerializedPropertyType.AnimationCurve:
			instance.animationCurveValue = (AnimationCurve)pred;
			break;
		case SerializedPropertyType.Bounds:
			instance.boundsValue = (Bounds)pred;
			break;
		case SerializedPropertyType.Quaternion:
			instance.quaternionValue = (Quaternion)pred;
			break;
		case SerializedPropertyType.ExposedReference:
			instance.exposedReferenceValue = (UnityEngine.Object)pred;
			break;
		case SerializedPropertyType.Vector2Int:
			instance.vector2IntValue = (Vector2Int)pred;
			break;
		case SerializedPropertyType.Vector3Int:
			instance.vector3IntValue = (Vector3Int)pred;
			break;
		case SerializedPropertyType.RectInt:
			instance.rectIntValue = (RectInt)pred;
			break;
		case SerializedPropertyType.BoundsInt:
			instance.boundsIntValue = (BoundsInt)pred;
			break;
		case SerializedPropertyType.Generic:
		case SerializedPropertyType.Gradient:
		case SerializedPropertyType.FixedBufferSize:
		case SerializedPropertyType.ManagedReference:
			UnityEngine.Debug.LogWarning("Property type " + propertyType.ToString() + " does not support set value.");
			break;
		}
	}

	internal static void StartManager()
	{
		if (Event.current.type == EventType.Repaint)
		{
			m_ParserTemplate = true;
			InitManager();
		}
	}

	internal static void InitManager()
	{
		m_MappingTemplate.Clear();
	}

	internal static void CheckManager()
	{
		if (Event.current.type == EventType.Repaint)
		{
			m_ParserTemplate = false;
			while (m_MappingTemplate.Count > 0)
			{
				var (screenRect, mouse) = m_MappingTemplate.Pop();
				EditorGUIUtility.AddCursorRect(GUIUtility.ScreenToGUIRect(screenRect), mouse);
			}
		}
	}

	internal static bool CancelManager(string spec, Color? selection = null)
	{
		return DisableManager(new GUIContent(spec), selection);
	}

	internal static bool DisableManager(GUIContent key, Color? reg = null)
	{
		if (!reg.HasValue)
		{
			reg = new Color(0.3f, 0.7f, 1f);
		}
		using (new GUIColorScope(GUIColorScope.ColoringType.BG, Color.clear))
		{
			using (new GUIColorScope(GUIColorScope.ColoringType.FG, reg.Value))
			{
				bool result = AwakeManager(key, ManageRequest().m_WatcherTemplate, GUILayout.ExpandWidth(expand: false));
				IncludeManager(reg);
				return result;
			}
		}
	}

	internal static void IncludeManager(Color? setup = null)
	{
		if (!setup.HasValue)
		{
			setup = new Color(0.3f, 0.7f, 1f);
		}
		if (Event.current.type == EventType.Repaint)
		{
			Rect lastRect = GUILayoutUtility.GetLastRect();
			Vector2 mousePosition = Event.current.mousePosition;
			if (lastRect.Contains(mousePosition))
			{
				EditorGUI.DrawRect(new Rect(lastRect.x, lastRect.yMax - 1f, lastRect.width, 1f), setup.Value);
			}
			EditorGUIUtility.AddCursorRect(lastRect, MouseCursor.Link);
		}
	}

	internal static bool RateManager(GUIContent ident, float pol = -1f, float dic = -1f)
	{
		if (pol == -1f)
		{
			pol = EditorGUIUtility.singleLineHeight;
		}
		if (dic == -1f)
		{
			dic = EditorGUIUtility.singleLineHeight;
		}
		bool result = GUILayout.Button(ident, ManageRequest().m_ReaderTemplate, GUILayout.Width(pol), GUILayout.Height(dic));
		PopManager();
		return result;
	}

	internal static bool ForgotManager(Rect i, string cust, GUIStyle role = null)
	{
		return InvokeManager(i, new GUIContent(cust), role);
	}

	internal static bool AssetManager(Rect init, string selection)
	{
		return InvokeManager(init, new GUIContent(selection));
	}

	internal static bool TestManager(Rect var1, GUIContent selection)
	{
		return InvokeManager(var1, selection);
	}

	internal static bool ResetManager(string first, GUIStyle attr = null, params GUILayoutOption[] options)
	{
		return AwakeManager(new GUIContent(first), attr, options);
	}

	internal static bool GetManager(string v, params GUILayoutOption[] options)
	{
		return AwakeManager(new GUIContent(v), null, options);
	}

	internal static bool VisitManager(GUIContent first, params GUILayoutOption[] options)
	{
		return AwakeManager(first, null, options);
	}

	internal static bool AwakeManager(GUIContent ident, GUIStyle reg = null, params GUILayoutOption[] options)
	{
		return ChangeManager(isdef: false, ident, reg, options);
	}

	internal static bool InvokeManager(Rect item, GUIContent b, GUIStyle comp = null)
	{
		if (comp == null)
		{
			comp = GUI.skin.button;
		}
		bool result = GUI.Button(item, b, comp);
		PopManager();
		return result;
	}

	internal static bool CustomizeManager(bool identstop, string selection, GUIStyle role = null, params GUILayoutOption[] options)
	{
		return ChangeManager(identstop, new GUIContent(selection), role, options);
	}

	internal static bool MoveManager(bool lastinstall, string reg, params GUILayoutOption[] options)
	{
		return ChangeManager(lastinstall, new GUIContent(reg), null, options);
	}

	internal static bool FillManager(bool getlast, GUIContent reg, params GUILayoutOption[] options)
	{
		return ChangeManager(getlast, reg, null, options);
	}

	internal static bool ChangeManager(bool isdef, GUIContent cfg, GUIStyle role = null, params GUILayoutOption[] options)
	{
		if (role == null)
		{
			role = GUI.skin.button;
		}
		bool result = GUILayout.Toggle(isdef, cfg, role, options);
		PopManager();
		return result;
	}

	internal static bool CalculateManager(Rect var1 = default(Rect))
	{
		if (var1 == default(Rect))
		{
			var1 = GUILayoutUtility.GetLastRect();
		}
		PopManager(var1);
		Event current = Event.current;
		if (current.type != EventType.MouseDown || current.button != 0)
		{
			return false;
		}
		return var1.Contains(current.mousePosition);
	}

	internal static void PopManager(Rect first = default(Rect), bool isord = false)
	{
		if (Event.current.type == EventType.Repaint)
		{
			if (first == default(Rect))
			{
				first = GUILayoutUtility.GetLastRect();
			}
			CallManager(first, MouseCursor.Link, isord);
		}
	}

	internal static void CallManager(Rect i, MouseCursor pred, bool isstate = false)
	{
		if (!GUI.enabled && !isstate)
		{
			return;
		}
		if (m_ParserTemplate)
		{
			if (m_AlgoTemplate)
			{
				i.y += 46f;
			}
			m_MappingTemplate.Push((GUIUtility.GUIToScreenRect(i), pred));
		}
		else if (Event.current.type == EventType.Repaint)
		{
			EditorGUIUtility.AddCursorRect(i, pred);
		}
	}

	internal static void PostManager(Rect init, string attr, bool applythird = true, float t2 = 0f, float item3 = 0f, bool calckey4 = true, GUIStyle vis5 = null)
	{
		if (applythird && !(init.width <= t2 + item3))
		{
			if (calckey4)
			{
				init.x += item3 + 2.5f;
			}
			else
			{
				init.x -= item3 + 2.5f;
			}
			GUI.Label(init, attr, vis5 ?? (calckey4 ? ManageRequest().processorTemplate : ManageRequest().procTemplate));
		}
	}

	internal static void LoginManager(string ident, bool testtoken = true, float c = 0f, float asset2 = 0f, bool allowsetup3 = true)
	{
		PostManager(GUILayoutUtility.GetLastRect(), ident, testtoken, c, asset2, allowsetup3);
	}

	internal static void RemoveManager(int flags_reference = 2, int attr_length = 10)
	{
		Rect controlRect = EditorGUILayout.GetControlRect(GUILayout.Height(flags_reference + attr_length));
		controlRect.height = flags_reference;
		controlRect.y += (float)attr_length / 2f;
		controlRect.x -= 2f;
		controlRect.width += 6f;
		ColorUtility.TryParseHtmlString(EditorGUIUtility.isProSkin ? "#595959" : "#858585", out var color);
		EditorGUI.DrawRect(controlRect, color);
	}

	internal static bool DestroyManager(Rect first, int minb)
	{
		if (GUIUtility.hotControl == minb)
		{
			return true;
		}
		Event current = Event.current;
		if (current.type == EventType.MouseDown && first.Contains(current.mousePosition))
		{
			GUIUtility.hotControl = minb;
			current.Use();
		}
		return false;
	}

	internal static void CreateManager()
	{
		GUILayout.Label(GUIContent.none, GUILayout.Width(EditorGUIUtility.singleLineHeight));
	}

	[SpecialName]
	private static MethodInfo UpdateRequest()
	{
		return m_DefinitionTemplate ?? (m_DefinitionTemplate = QueryEvent(typeof(EditorGUI), "TextFieldDropDown", BindingFlags.Static | BindingFlags.NonPublic, (Binder)null, new Type[4]
		{
			typeof(Rect),
			typeof(GUIContent),
			typeof(string),
			typeof(string[])
		}, (ParameterModifier[])null));
	}

	internal static string CloneManager(string res, string cust, string[] c, params GUILayoutOption[] layoutOptions)
	{
		return FlushManager(new GUIContent(res), cust, c, layoutOptions);
	}

	internal static string FlushManager(GUIContent spec, string cust, string[] res, params GUILayoutOption[] layoutOptins)
	{
		if (!(UpdateRequest() != null))
		{
			return cust;
		}
		Rect rect = GUILayoutUtility.GetRect(GUIContent.none, EditorStyles.textField, layoutOptins);
		return (string)UpdateRequest().Invoke(null, new object[4] { rect, spec, cust, res });
	}

	internal static string RegisterManager(Rect config, string connection, string third, string[] token2)
	{
		if (UpdateRequest() != null)
		{
			return (string)UpdateRequest().Invoke(null, new object[4]
			{
				config,
				new GUIContent(connection),
				third,
				token2
			});
		}
		return third;
	}

	internal static GUIContent PatchManager(string asset, string attr = null)
	{
		return new GUIContent(EditorGUIUtility.IconContent(asset))
		{
			tooltip = attr
		};
	}

	[SpecialName]
	internal static Contents PrepareRequest()
	{
		return _PropertyTemplate ?? (_PropertyTemplate = new Contents());
	}

	[SpecialName]
	internal static Styles ManageRequest()
	{
		return m_DescriptorTemplate ?? (m_DescriptorTemplate = new Styles());
	}

	internal static bool CalcManager(EventCommands info, string pol = "", bool outputtemplate = true)
	{
		if (!string.IsNullOrEmpty(pol) && GUI.GetNameOfFocusedControl() != pol)
		{
			return false;
		}
		Event current = Event.current;
		if (current.type != EventType.ExecuteCommand && current.type != EventType.ValidateCommand)
		{
			return false;
		}
		bool num = info.ToString() == current.commandName;
		if (num && outputtemplate)
		{
			current.Use();
		}
		return num;
	}

	internal static bool MapManager(KeyCode var1, string selection = "", bool ispool = true)
	{
		if (string.IsNullOrEmpty(selection) || !(GUI.GetNameOfFocusedControl() != selection))
		{
			Event current = Event.current;
			bool num = current.type == EventType.KeyDown && current.keyCode == var1;
			if (num && ispool)
			{
				current.Use();
			}
			return num;
		}
		return false;
	}

	internal static bool SortManager(string var1 = "", bool applyselection = true)
	{
		if (!MapManager(KeyCode.Return, var1, applyselection))
		{
			return MapManager(KeyCode.KeypadEnter, var1, applyselection);
		}
		return true;
	}

	internal static bool SetupManager(string info = "", bool allowtoken = true)
	{
		return MapManager(KeyCode.Escape, info, allowtoken);
	}

	internal static bool PrintManager(string reference = "", bool isb = true)
	{
		if (CalcManager(EventCommands.SoftDelete, reference, isb))
		{
			return true;
		}
		return CalcManager(EventCommands.Delete, reference, isb);
	}

	internal static bool FindManager(string res = "", Action ord = null, Action rule = null)
	{
		if (!SortManager(res))
		{
			if (!SetupManager(res))
			{
				return false;
			}
			rule?.Invoke();
			return true;
		}
		ord?.Invoke();
		return true;
	}

	internal static bool CollectManager(string config, Action cust = null, Action field = null)
	{
		if (!FindManager(config, cust, field))
		{
			return false;
		}
		GUI.FocusControl(null);
		return true;
	}

	private static void ValidateManager(Vector3 def, Vector3 map, Vector3 serv, int int_0 = -1, Color? counter3 = null)
	{
		if (!counter3.HasValue)
		{
			counter3 = Handles.color;
		}
		if (int_0 != -1 && GUIUtility.hotControl == int_0)
		{
			counter3 = Color.yellow;
		}
		if (m_FactoryTemplate == null)
		{
			m_FactoryTemplate = SearchManager();
		}
		if (_TagTemplate == null)
		{
			_TagTemplate = QueryManager();
		}
		OrderManager(_TagTemplate);
		float num = Vector3.Distance(def, map);
		Vector3 normalized = (map - def).normalized;
		Matrix4x4 matrix = Matrix4x4.TRS(def, Quaternion.LookRotation(normalized, serv), new Vector3(num, num, num));
		_TagTemplate.SetColor(configurationTemplate, counter3.Value);
		_TagTemplate.SetPass(0);
		Graphics.DrawMeshNow(m_FactoryTemplate, matrix);
	}

	private static void RestartManager(Vector3 v, Quaternion cfg, float util, int int_0 = -1, Color? token3 = null)
	{
		ViewManager(Matrix4x4.TRS(v, cfg, new Vector3(util, util, util)), int_0, token3);
	}

	private static void ViewManager(Matrix4x4 item, int counter_max = -1, Color? helper = null)
	{
		if (!helper.HasValue)
		{
			helper = Handles.color;
		}
		if (counter_max != -1 && GUIUtility.hotControl == counter_max)
		{
			helper = Color.yellow;
		}
		if (m_FactoryTemplate == null)
		{
			m_FactoryTemplate = SearchManager();
		}
		if (_TagTemplate == null)
		{
			_TagTemplate = QueryManager();
		}
		OrderManager(_TagTemplate);
		_TagTemplate.SetColor(configurationTemplate, helper.Value);
		_TagTemplate.SetPass(0);
		Graphics.DrawMeshNow(m_FactoryTemplate, item);
	}

	private static Mesh SearchManager()
	{
		Mesh mesh = new Mesh();
		mesh.MarkDynamic();
		Vector3[] array = new Vector3[24]
		{
			new Vector3(0.1f, 0.1f, 0.1f),
			new Vector3(0.1f, -0.1f, 0.1f),
			Vector3.zero,
			new Vector3(0.1f, -0.1f, 0.1f),
			new Vector3(-0.1f, -0.1f, 0.1f),
			Vector3.zero,
			new Vector3(-0.1f, -0.1f, 0.1f),
			new Vector3(-0.1f, 0.1f, 0.1f),
			Vector3.zero,
			new Vector3(-0.1f, 0.1f, 0.1f),
			new Vector3(0.1f, 0.1f, 0.1f),
			Vector3.zero,
			new Vector3(0.1f, -0.1f, 0.1f),
			new Vector3(0.1f, 0.1f, 0.1f),
			Vector3.forward,
			new Vector3(-0.1f, -0.1f, 0.1f),
			new Vector3(0.1f, -0.1f, 0.1f),
			Vector3.forward,
			new Vector3(-0.1f, 0.1f, 0.1f),
			new Vector3(-0.1f, -0.1f, 0.1f),
			Vector3.forward,
			new Vector3(0.1f, 0.1f, 0.1f),
			new Vector3(-0.1f, 0.1f, 0.1f),
			Vector3.forward
		};
		int[] array2 = new int[array.Length];
		for (int i = 0; i < array.Length; i++)
		{
			array2[i] = i;
		}
		mesh.vertices = array;
		mesh.triangles = array2;
		mesh.RecalculateNormals();
		mesh.RecalculateBounds();
		mesh.UploadMeshData(markNoLongerReadable: true);
		mesh.hideFlags = HideFlags.DontSave;
		return mesh;
	}

	private static Material QueryManager()
	{
		Material material = new Material(Shader.Find("UI/Unlit/Text"));
		OrderManager(material);
		return material;
	}

	private static void OrderManager(Material asset)
	{
		asset.hideFlags = HideFlags.DontSave;
		asset.SetInt("_Cull", 2);
		asset.SetInt("_ZWrite", 0);
		asset.SetInt("_ZTest", 8);
	}

	internal static void EnableManager(SphereHandle setup)
	{
		Event current = Event.current;
		setup.managerDic?.Invoke(setup);
		int tokenizerDic = setup.m_TokenizerDic;
		switch (current.GetTypeForControl(tokenizerDic))
		{
		case EventType.Layout:
		{
			float[] array = setup.DeleteWrapper();
			foreach (float distance in array)
			{
				HandleUtility.AddControl(tokenizerDic, distance);
			}
			break;
		}
		case EventType.MouseDown:
			if (HandleUtility.nearestControl == tokenizerDic && current.button == 0)
			{
				setup._SpecificationDic();
				current.Use();
			}
			break;
		}
	}

	internal static void ConcatManager(Transform ident, bool stripmap = false, bool writetag = false, bool isres2 = false, bool isv3 = false, bool movecounter4 = false, bool insertasset5 = false)
	{
		if (ident == null)
		{
			return;
		}
		bool num = !isv3 && (stripmap || Tools.current == Tool.Move);
		bool flag = !movecounter4 && (writetag || Tools.current == Tool.Rotate);
		if (!insertasset5)
		{
			if (isres2)
			{
				_ = 1;
			}
			else
				_ = Tools.current == Tool.Scale;
		}
		else
			_ = 0;
		bool flag2 = Tools.pivotRotation == PivotRotation.Global;
		if (num)
		{
			if (flag2)
			{
				ident.position = Handles.PositionHandle(ident.position, ident.rotation);
			}
			else
			{
				ident.position = Handles.PositionHandle(ident.position, ident.localRotation);
			}
		}
		if (flag)
		{
			if (!flag2)
			{
				ident.localRotation = Handles.RotationHandle(ident.localRotation, ident.position);
			}
			else
			{
				ident.rotation = Handles.RotationHandle(ident.rotation, ident.position);
			}
		}
	}

	internal static void LogoutManager(string var1, Vector3 counter, float tag = 0f, GUIStyle param2 = null)
	{
		if (param2 == null)
		{
			param2 = EditorStyles.boldLabel;
		}
		GUIContent content = new GUIContent(var1);
		float x = param2.CalcSize(content).x;
		Vector3 vector = HandleUtility.WorldToGUIPointWithDepth(counter);
		if (!(vector.z <= 0f))
		{
			Vector3 vector2 = vector - new Vector3(x * 0.5f, tag * 500f * 1f / vector.z + vector.z / (vector.z * 0.05f));
			Handles.BeginGUI();
			GUI.Label(new Rect(vector2, new Vector2(x, 20f)), content, param2);
			Handles.EndGUI();
		}
	}

	internal static Rect ExcludeManager(this SceneView asset)
	{
		return AddManager(GUIUtility.ScreenToGUIRect(asset.position));
	}

	internal static Rect AddManager(Rect asset)
	{
		if (!m_AlgoTemplate)
		{
			asset.y += 40f;
		}
		asset.height -= (m_AlgoTemplate ? 27f : 21f);
		return asset;
	}

	internal static float PublishManager(Quaternion value, Vector3 second, float tag, bool getvisitor2 = true, float last3 = 1f)
	{
		float num = 90f;
		Vector3[] array = new Vector3[4]
		{
			value * Vector3.right,
			value * Vector3.forward,
			value * -Vector3.right,
			value * -Vector3.forward
		};
		Vector3 vector;
		if (!Camera.current.orthographic)
		{
			vector = second - Matrix4x4.Inverse(Handles.matrix).MultiplyPoint(Camera.current.transform.position);
			float sqrMagnitude = vector.sqrMagnitude;
			float num2 = tag * tag;
			float num3 = num2 * num2 / sqrMagnitude;
			num = (((double)(num3 / num2) < 1.0) ? (Mathf.Atan2(Mathf.Sqrt(num2 - num3), Mathf.Sqrt(num3)) * 57.29578f) : (-1000f));
		}
		else
		{
			vector = Camera.current.transform.forward;
		}
		Color color = Handles.color;
		for (int i = 0; i < 4; i++)
		{
			int controlID = GUIUtility.GetControlID(m_ParamsTemplate, FocusType.Passive);
			float num4 = Vector3.Angle(array[i], -vector);
			if ((!((double)num4 <= 5.0) && !((double)num4 >= 175.0)) || GUIUtility.hotControl == controlID)
			{
				float a = (((double)num4 <= (double)num + 5.0) ? Mathf.Clamp01(color.a * 2f) : Mathf.Clamp01(0.2f * color.a * 2f));
				Color color2 = new Color(color.r, color.g, color.b, a);
				Handles.color = ((QualitySettings.activeColorSpace == ColorSpace.Linear) ? color2.linear : color2);
				Vector3 position = second + tag * array[i];
				bool changed = GUI.changed;
				GUI.changed = false;
				Vector3 a2 = Handles.Slider(controlID, position, array[i], HandleUtility.GetHandleSize(position) * 0.05f * last3, Handles.DotHandleCap, 0f);
				if (GUI.changed)
				{
					tag = Vector3.Distance(a2, second);
				}
				GUI.changed |= changed;
				Handles.color = color;
			}
			if (getvisitor2)
			{
				Handles.DrawWireArc(second, array[i], array[(i + 1) % 4], 360f, tag);
			}
		}
		return tag;
	}

	internal static void InstantiateManager(UnityEngine.Object task, Type cust, UnityEngine.Object dir = null, SerializedProperty config2 = null, bool createitem3 = true, List<int> result4 = null, Action<UnityEngine.Object> setup5 = null, Action<UnityEngine.Object> cust6 = null, bool isvisitor7 = true)
	{
		if (m_InterceptorTemplate == null)
		{
			m_InterceptorTemplate = Type.GetType("UnityEditor.ObjectSelector, UnityEditor, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null");
		}
		if (m_SerializerTemplate == null)
		{
			Type[] second = new Type[4]
			{
				typeof(bool),
				typeof(List<int>),
				typeof(Action<UnityEngine.Object>),
				typeof(Action<UnityEngine.Object>)
			};
			Type[] types = new Type[3]
			{
				typeof(UnityEngine.Object),
				typeof(Type),
				typeof(UnityEngine.Object)
			}.Concat(second).Concat(new Type[1] { typeof(bool) }).ToArray();
			m_SerializerTemplate = m_InterceptorTemplate.GetMethod("Show", BindingFlags.Instance | BindingFlags.NonPublic, null, types, null);
			_DatabaseTemplate = m_SerializerTemplate != null;
			if (!_DatabaseTemplate)
			{
				Type[] types2 = new Type[3]
				{
					typeof(UnityEngine.Object),
					typeof(Type),
					typeof(SerializedProperty)
				}.Concat(second).ToArray();
				m_SerializerTemplate = m_InterceptorTemplate.GetMethod("Show", BindingFlags.Static | BindingFlags.Public, null, types2, null);
			}
		}
		EditorWindow window = EditorWindow.GetWindow(m_InterceptorTemplate);
		object[] second2 = new object[4] { createitem3, result4, setup5, cust6 };
		second2 = (_DatabaseTemplate ? new object[3] { task, cust, dir }.Concat(second2).Concat(new object[1] { isvisitor7 }).ToArray() : new object[3] { task, cust, config2 }.Concat(second2).ToArray());
		m_SerializerTemplate.Invoke(window, second2);
	}

	internal static void RevertManager(Type value, Type connection)
	{
		if (m_ValTemplate == null)
		{
			m_ValTemplate = Type.GetType("UnityEditor.CustomEditorAttributes, UnityEditor, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null");
			m_MerchantTemplate = Type.GetType("UnityEditor.CustomEditorAttributes+MonoEditorType, UnityEditor, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null");
			_ClassTemplate = m_ValTemplate.GetField("kSCustomMultiEditors", BindingFlags.Static | BindingFlags.NonPublic);
			m_PredicateTemplate = m_MerchantTemplate.GetField("m_InspectorType", BindingFlags.Instance | BindingFlags.Public);
		}
		IList list = (_ClassTemplate.GetValue(null) as IDictionary)[value] as IList;
		m_PredicateTemplate.SetValue(list[0], connection);
		ReflectParam();
	}

	internal static void ReflectParam()
	{
		if (m_ServerTemplate == null)
		{
			m_ServerTemplate = Type.GetType("UnityEditor.InspectorWindow, UnityEditor, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null");
			_RuleTemplate = m_ServerTemplate.GetMethod("RefreshInspectors", BindingFlags.Static | BindingFlags.NonPublic);
		}
		_RuleTemplate.Invoke(null, null);
	}

	internal static MethodInfo CountParam(this Type i, string pol)
	{
		MethodInfo[] array = (from m in i.GetMethods(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
			where m.Name == pol
			select m).ToArray();
		switch (array.Length)
		{
		case 0:
			UnityEngine.Debug.LogError("Method " + pol + " not found in " + i.Name);
			return null;
		case 1:
			return array[0];
		default:
			UnityEngine.Debug.LogError("Multiple methods named " + pol + " found in " + i.Name);
			return null;
		}
	}

	internal static MethodInfo SetParam(this Type res, string visitor, Type helper)
	{
		MethodInfo[] array = (from m in res.GetMethods(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
			where m.Name == visitor && m.GetParameters().Any((ParameterInfo p) => p.ParameterType == helper)
			select m).ToArray();
		switch (array.Length)
		{
		default:
			UnityEngine.Debug.LogError("Multiple methods named " + visitor + " found in " + res.Name + " with parameter of type " + helper.Name);
			return null;
		case 1:
			return array[0];
		case 0:
			UnityEngine.Debug.LogError("Method " + visitor + " not found in " + res.Name + " with parameter of type " + helper.Name);
			return null;
		}
	}

	internal static MethodInfo DeleteParam(this Type instance, string visitor, Type[] res)
	{
		MethodInfo[] array = (from m in instance.GetMethods(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
			where m.Name == visitor && !res.Except(m.GetParameters().Select(_003C_003Ec.advisorDic.RemoveAlgo)).Any()
			select m).ToArray();
		switch (array.Length)
		{
		case 0:
			UnityEngine.Debug.LogError("Method " + visitor + " not found in " + instance.Name + " with parameters of types " + string.Join(", ", res.Select((Type ht) => ht.Name)));
			return null;
		case 1:
			return array[0];
		default:
			UnityEngine.Debug.LogError("Multiple methods named " + visitor + " found in " + instance.Name + " with parameters of types " + string.Join(", ", res.Select((Type ht) => ht.Name)));
			return null;
		}
	}

	internal static MethodInfo NewParam(this Type var1, string connection, int dic_max)
	{
		MethodInfo[] array = (from m in var1.GetMethods(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
			where m.Name == connection && m.GetParameters().Length == dic_max
			select m).ToArray();
		switch (array.Length)
		{
		case 0:
			UnityEngine.Debug.LogError($"Method {connection} not found in {var1.Name} with {dic_max} parameters");
			return null;
		case 1:
			return array[0];
		default:
			UnityEngine.Debug.LogError($"Multiple methods named {connection} found in {var1.Name} with {dic_max} parameters");
			return null;
		}
	}

	private static Texture2D SelectParam(Texture2D value, float caller = 0.2f, int serv = 1)
	{
		if (value == null)
		{
			throw new ArgumentNullException("texture");
		}
		using ReadableTexture readableTexture = new ReadableTexture(value);
		Texture2D texture = readableTexture.texture;
		int width = texture.width;
		int height = texture.height;
		int num = width;
		int num2 = 0;
		int num3 = height;
		int num4 = 0;
		for (int i = 0; i < height; i++)
		{
			for (int j = 0; j < width; j++)
			{
				if (!(texture.GetPixel(j, i).a < caller))
				{
					if (j < num)
					{
						num = j;
					}
					if (j > num2)
					{
						num2 = j;
					}
					if (i < num3)
					{
						num3 = i;
					}
					if (i > num4)
					{
						num4 = i;
					}
				}
			}
		}
		int num5 = num2 - num + 1;
		int num6 = num4 - num3 + 1;
		int num7 = num5 + serv * 2;
		int num8 = num6 + serv * 2;
		if (num5 >= 1 && num6 >= 1)
		{
			Color[] pixels = texture.GetPixels(num, num3, num5, num6);
			Texture2D texture2D = new Texture2D(num7, num8);
			for (int k = 0; k < num8; k++)
			{
				for (int l = 0; l < num7; l++)
				{
					if (l < serv || l >= serv + num5 || k < serv || k >= serv + num6)
					{
						texture2D.SetPixel(l, k, Color.clear);
					}
				}
			}
			texture2D.SetPixels(serv, serv, num5, num6, pixels);
			texture2D.Apply();
			return texture2D;
		}
		UnityEngine.Debug.LogError("Trimmed texture has zero size.");
		return null;
	}

	internal static Texture2D RunParam(Color init)
	{
		if (registryTemplate == null)
		{
			registryTemplate = new Texture2D(1, 1, TextureFormat.RGBAFloat, mipChain: false)
			{
				filterMode = FilterMode.Point,
				anisoLevel = 0
			};
		}
		registryTemplate.SetPixel(0, 0, init);
		registryTemplate.Apply();
		return registryTemplate;
	}

	internal static CachedIcon StopParam(string setup, string token, string comp = "")
	{
		Texture2D i = null;
		GUIContent gUIContent = EditorGUIUtility.IconContent(setup);
		if (gUIContent != null && gUIContent.image != null)
		{
			i = SelectParam(gUIContent.image as Texture2D);
		}
		return new CachedIcon(i, token, comp);
	}

	internal static VRCContactSender WriteParam(this VRCContactReceiver def, GameObject vis)
	{
		VRCContactSender vRCContactSender = Undo.AddComponent<VRCContactSender>(vis);
		new ShapeSnapshot(def).ApplyTo(vRCContactSender);
		vRCContactSender.collisionTags = def.collisionTags;
		vRCContactSender.rootTransform = def.rootTransform;
		if (vRCContactSender.rootTransform == vRCContactSender.transform)
		{
			vRCContactSender.rootTransform = null;
		}
		return vRCContactSender;
	}

	internal static VRCContactSender DefineParam(this VRCPhysBoneCollider v, GameObject ivk)
	{
		VRCContactSender vRCContactSender = Undo.AddComponent<VRCContactSender>(ivk);
		new ShapeSnapshot(v).ApplyTo(vRCContactSender);
		vRCContactSender.rootTransform = v.rootTransform;
		if (vRCContactSender.rootTransform == vRCContactSender.transform)
		{
			vRCContactSender.rootTransform = null;
		}
		return vRCContactSender;
	}

	internal static VRCContactReceiver PushParam(this VRCContactSender i, GameObject vis)
	{
		VRCContactReceiver vRCContactReceiver = Undo.AddComponent<VRCContactReceiver>(vis);
		new ShapeSnapshot(i).ApplyTo(vRCContactReceiver);
		vRCContactReceiver.collisionTags = i.collisionTags;
		vRCContactReceiver.rootTransform = i.rootTransform;
		if (vRCContactReceiver.rootTransform == vRCContactReceiver.transform)
		{
			vRCContactReceiver.rootTransform = null;
		}
		return vRCContactReceiver;
	}

	internal static VRCContactReceiver UpdateParam(this VRCPhysBoneCollider init, GameObject vis)
	{
		VRCContactReceiver vRCContactReceiver = Undo.AddComponent<VRCContactReceiver>(vis);
		new ShapeSnapshot(init).ApplyTo(vRCContactReceiver);
		vRCContactReceiver.rootTransform = init.rootTransform;
		if (vRCContactReceiver.rootTransform == vRCContactReceiver.transform)
		{
			vRCContactReceiver.rootTransform = null;
		}
		return vRCContactReceiver;
	}

	internal static VRCPhysBoneCollider InsertParam(this VRCContactReceiver task, GameObject cfg)
	{
		VRCPhysBoneCollider vRCPhysBoneCollider = Undo.AddComponent<VRCPhysBoneCollider>(cfg);
		new ShapeSnapshot(task).ApplyTo(vRCPhysBoneCollider);
		vRCPhysBoneCollider.rootTransform = task.rootTransform;
		if (vRCPhysBoneCollider.rootTransform == vRCPhysBoneCollider.transform)
		{
			vRCPhysBoneCollider.rootTransform = null;
		}
		return vRCPhysBoneCollider;
	}

	internal static VRCPhysBoneCollider PrepareParam(this VRCContactSender first, GameObject ivk)
	{
		VRCPhysBoneCollider vRCPhysBoneCollider = Undo.AddComponent<VRCPhysBoneCollider>(ivk);
		new ShapeSnapshot(first).ApplyTo(vRCPhysBoneCollider);
		vRCPhysBoneCollider.rootTransform = first.rootTransform;
		if (vRCPhysBoneCollider.rootTransform == vRCPhysBoneCollider.transform)
		{
			vRCPhysBoneCollider.rootTransform = null;
		}
		return vRCPhysBoneCollider;
	}

	internal static void ListParam(VRCAvatarDescriptor value, ref string[] token, ref int[] res)
	{
		string[] array = new string[8] { "Base", "Additive", "Gesture", "Action", "FX", "Sitting", "TPose", "IKPose" };
		if (!(UnityEngine.Object)(object)value)
		{
			token = Array.Empty<string>();
			res = Array.Empty<int>();
			return;
		}
		List<(string, int)> list = new List<(string, int)>();
		for (int i = 0; i < array.Length; i++)
		{
			int num = ((i == 0) ? i : (i + 1));
			if (value.ManageParam((VRCAvatarDescriptor.AnimLayerType)num, out var _))
			{
				list.Add((array[i], num));
			}
		}
		token = new string[list.Count];
		res = new int[list.Count];
		for (int j = 0; j < list.Count; j++)
		{
			token[j] = list[j].Item1;
			res[j] = list[j].Item2;
		}
	}

	internal static bool ManageParam(this VRCAvatarDescriptor config, VRCAvatarDescriptor.AnimLayerType caller, out AnimatorController tag)
	{
		tag = (from l in config.baseAnimationLayers.Concat(config.specialAnimationLayers)
			where l.type == caller
			select l.animatorController).FirstOrDefault() as AnimatorController;
		return tag != null;
	}

	internal static bool ReadParam(byte[] info, int vis_end, bool moverole = true)
	{
		switch (info[vis_end])
		{
		case 0:
			info[vis_end] = 1;
			return true;
		case 1:
			info[vis_end] = 0;
			return false;
		default:
			info[vis_end] = (moverole ? ((byte)0) : ((byte)1));
			return moverole;
		}
	}

	static MethodInfo QueryEvent(Type type_0, string info, BindingFlags pol, Binder serv, Type[] res2, ParameterModifier[] cont3)
	{
		return type_0.GetMethod(info, pol, serv, res2, cont3);
	}
}
