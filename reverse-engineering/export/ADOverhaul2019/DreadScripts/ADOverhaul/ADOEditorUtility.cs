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

		private int activeZoneIndex;

		private Vector2 lastMousePosition = Vector2.zero;

		private readonly int controlID = GUIUtility.GetControlID("ResizeStateControlID".GetHashCode(), FocusType.Passive);

		public Action onResized;

		public float leftOffset;

		public float rightOffset;

		public float topOffset;

		public float bottomOffset;

		private bool uniformResize;

		private bool pendingReset;

		[SpecialName]
		public bool GetUniformResize()
		{
			return uniformResize;
		}

		[SpecialName]
		public void SetUniformResize(bool ignoreinfo)
		{
			if (uniformResize == ignoreinfo)
			{
				return;
			}
			uniformResize = ignoreinfo;
			if (ignoreinfo)
			{
				if (leftOffset != 0f)
				{
					rightOffset = leftOffset;
				}
				else if (rightOffset != 0f)
				{
					leftOffset = rightOffset;
				}
				else if (topOffset != 0f)
				{
					bottomOffset = topOffset;
				}
				else if (bottomOffset != 0f)
				{
					topOffset = bottomOffset;
				}
			}
		}

		public ResizeHandle(bool evaluatesetup = false)
		{
			uniformResize = evaluatesetup;
		}

		public void ResetSize()
		{
			leftOffset = 0f;
			rightOffset = 0f;
			topOffset = 0f;
			bottomOffset = 0f;
			onResized?.Invoke();
		}

		public Rect GetResizedRect(Rect init, PositionFlag vis = PositionFlag.Middle, Rect proc = default(Rect))
		{
			if (proc == default(Rect))
			{
				proc = new Rect(-1f, -1f, -1f, -1f);
			}
			bool flag = proc.x != -1f && proc.width != -1f;
			bool flag2 = proc.y != -1f && proc.height != -1f;
			float num = 10f;
			float num2 = init.width + leftOffset + rightOffset;
			float num3 = init.height + topOffset + bottomOffset;
			float num4 = init.x - (num2 - init.width) * GetHorizontalPivot(vis);
			float num5 = init.y - (init.height + topOffset + bottomOffset - init.height) * GetVerticalPivot(vis);
			init.x = (flag ? Mathf.Clamp(num4, proc.x, proc.x + proc.width - num) : num4);
			init.width = (flag ? Mathf.Clamp(num2, num, proc.width - init.x) : num2);
			init.y = (flag2 ? Mathf.Clamp(num5, proc.y, proc.y + proc.height - num) : num5);
			init.height = (flag2 ? Mathf.Clamp(num3, num, proc.height - init.y) : num3);
			return init;
		}

		public void HandleResize(Rect ident, PositionFlag b = PositionFlag.Right | PositionFlag.Left, PositionFlag util = PositionFlag.Middle, float selection2 = 4f)
		{
			Event current = Event.current;
			if (pendingReset && current.type == EventType.MouseUp)
			{
				if (GUIUtility.hotControl == controlID)
				{
					GUIUtility.hotControl = 0;
				}
				ResetSize();
				current.Use();
				pendingReset = false;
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
			for (int i = 0; i < array2.Length; i++)
			{
				ResizeZone resizeZone = array2[i];
				if ((resizeZone.position & b) < resizeZone.position)
				{
					continue;
				}
				MouseCursor pred;
				switch (resizeZone.position)
				{
				case PositionFlag.TopLeft:
				case PositionFlag.BottomRight:
					pred = MouseCursor.ResizeUpLeft;
					break;
				case PositionFlag.TopRight:
				case PositionFlag.BottomLeft:
					pred = MouseCursor.ResizeUpRight;
					break;
				case PositionFlag.Top:
				case PositionFlag.Bottom:
					pred = MouseCursor.ResizeVertical;
					break;
				default:
					pred = MouseCursor.Arrow;
					break;
				case PositionFlag.Right:
				case PositionFlag.Left:
					pred = MouseCursor.ResizeHorizontal;
					break;
				}
				AddCursorRect(resizeZone.rect, pred);
				Rect rect = resizeZone.rect;
				if (IsUnity2022)
				{
					rect.y += 46f;
				}
				if (flag && current.type == EventType.MouseDown && rect.Contains(current.mousePosition))
				{
					if (current.clickCount == 2)
					{
						pendingReset = true;
					}
					activeZoneIndex = resizeZone.index;
					GUIUtility.hotControl = controlID;
					lastMousePosition = GUIUtility.GUIToScreenPoint(current.mousePosition);
					current.Use();
				}
			}
			if (current.type != EventType.MouseDrag || GUIUtility.hotControl != controlID)
			{
				return;
			}
			PositionFlag position = array[activeZoneIndex].position;
			Vector2 vector = GUIUtility.GUIToScreenPoint(current.mousePosition) - lastMousePosition;
			if (pendingReset)
			{
				if (!(vector.sqrMagnitude > new Vector2(15f, 15f).sqrMagnitude))
				{
					return;
				}
				pendingReset = false;
			}
			if (vector != Vector2.zero)
			{
				switch (position)
				{
				case PositionFlag.Top:
					topOffset -= vector.y;
					if (GetUniformResize())
					{
						if (!util.HasFlag(PositionFlag.Left))
						{
							leftOffset -= vector.y;
						}
						else
						{
							rightOffset -= vector.y;
						}
					}
					break;
				case PositionFlag.Bottom:
					bottomOffset += vector.y;
					if (GetUniformResize())
					{
						if (util.HasFlag(PositionFlag.Left))
						{
							rightOffset += vector.y;
						}
						else
						{
							leftOffset += vector.y;
						}
					}
					break;
				case PositionFlag.Right:
					rightOffset += vector.x;
					if (GetUniformResize())
					{
						if (!util.HasFlag(PositionFlag.Bottom))
						{
							bottomOffset += vector.x;
						}
						else
						{
							topOffset += vector.x;
						}
					}
					break;
				case PositionFlag.Left:
					leftOffset -= vector.x;
					if (GetUniformResize())
					{
						if (util.HasFlag(PositionFlag.Bottom))
						{
							topOffset -= vector.x;
						}
						else
						{
							bottomOffset -= vector.x;
						}
					}
					break;
				case PositionFlag.TopRight:
					rightOffset += vector.x;
					if (!GetUniformResize())
					{
						topOffset -= vector.y;
					}
					else if (util.HasFlag(PositionFlag.Left))
					{
						rightOffset -= vector.y;
					}
					else
					{
						leftOffset -= vector.y;
					}
					break;
				case PositionFlag.TopLeft:
					leftOffset -= vector.x;
					if (!GetUniformResize())
					{
						topOffset -= vector.y;
					}
					else if (!util.HasFlag(PositionFlag.Bottom))
					{
						bottomOffset -= vector.x;
					}
					else
					{
						topOffset -= vector.x;
					}
					break;
				case PositionFlag.BottomLeft:
					leftOffset -= vector.x;
					if (!GetUniformResize())
					{
						bottomOffset += vector.y;
					}
					else if (!util.HasFlag(PositionFlag.Bottom))
					{
						bottomOffset += vector.x;
					}
					else
					{
						topOffset += vector.x;
					}
					break;
				case PositionFlag.BottomRight:
					rightOffset += vector.x;
					if (!GetUniformResize())
					{
						bottomOffset += vector.y;
					}
					else if (util.HasFlag(PositionFlag.Top))
					{
						bottomOffset += vector.x;
					}
					else
					{
						topOffset += vector.x;
					}
					break;
				}
				onResized?.Invoke();
			}
			lastMousePosition = GUIUtility.GUIToScreenPoint(current.mousePosition);
		}

		public static float GetHorizontalPivot(PositionFlag instance, bool tokenclose = false)
		{
			if (!tokenclose)
			{
				if (instance.IsRight())
				{
					return 1f;
				}
				if (instance.IsLeft())
				{
					return 0f;
				}
			}
			else
			{
				if (instance.IsRight())
				{
					return 0f;
				}
				if (instance.IsLeft())
				{
					return 1f;
				}
			}
			return 0.5f;
		}

		public static float GetVerticalPivot(PositionFlag task, bool isattr = false)
		{
			bool flag = task.IsTop();
			bool flag2 = task.IsBottom();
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
			GUILayout.Label(second, styles().centeredBoldRichLabel);
			Separator(2, 0);
		}

		public SceneViewPanel(SceneView init, float cust, int position_third, float map2 = 20f, PositionFlag v3 = PositionFlag.BottomRight, ResizeHandle caller4 = null)
		{
			Handles.BeginGUI();
			Rect sceneViewGUIRect = init.GetSceneViewGUIRect();
			Rect proc = new Rect(sceneViewGUIRect)
			{
				x = sceneViewGUIRect.x + 4f,
				y = sceneViewGUIRect.y + 4f,
				width = sceneViewGUIRect.width - 8f,
				height = sceneViewGUIRect.height - 8f
			};
			Rect rect = GetAnchoredRect(sceneViewGUIRect, cust, position_third, map2, v3, widthIsPercentage);
			if (caller4 != null)
			{
				rect = caller4.GetResizedRect(rect, v3, proc);
				caller4.HandleResize(rect, v3.GetOpposingFlags(isreg: true));
			}
			area = DrawDefaultBorderedRect(rect);
			if (IsUnity2022)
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
			bool flag = param3.IsRight();
			bool num3 = param3.IsLeft();
			bool flag2 = param3.IsTop();
			bool flag3 = param3.IsBottom();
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
		internal readonly CachedIcon updateAvailable = TrimmedIcon("CollabConflict Icon", "ds-icon-updateAvailable", "Update Available");

		internal readonly CachedIcon checkForUpdate = TrimmedIcon("Refresh", "ds-icon-checkForUpdate", "Check For Update");

		internal readonly CachedIcon announcement = TrimmedIcon("console.infoicon.sml", "ds-icon-announcement");

		internal readonly CachedIcon warning = TrimmedIcon("console.warnicon.sml", "ds-icon-warning");

		internal readonly CachedIcon error = TrimmedIcon("console.erroricon.sml", "ds-icon-error");

		internal readonly CachedIcon hamburgerMenu = TrimmedIcon("VerticalLayoutGroup Icon", "ds-icon-hamMenu");

		internal readonly CachedIcon help = TrimmedIcon("_Help", "ds-icon-help");

		internal readonly GUIContent upToDate = IconContent("TestPassed", "Up to Date!");

		internal readonly GUIContent inspectorWindow = IconContent("UnityEditor.InspectorWindow");

		internal readonly GUIContent reset = IconContent("Refresh", "Reset");

		internal readonly GUIContent selectFolder = IconContent("FolderOpened Icon", "Select a folder");

		internal readonly GUIContent edit = IconContent("editicon.sml");

		internal readonly GUIContent settingsGear = IconContent("settings");

		internal readonly GUIContent selectable = IconContent("Selectable Icon");

		internal readonly GUIContent eyeDropper = IconContent("eyeDropper.Large");

		internal readonly GUIContent removeSelection = IconContent("Toolbar Minus", "Remove selection from list");

		internal readonly GUIContent create = IconContent("CollabCreate Icon");

		internal readonly GUIContent lockOff = IconContent("IN LockButton");

		internal readonly GUIContent lockOn = IconContent("IN LockButton on");

		internal readonly GUIContent pickable = IconContent("d_scenepicking_pickable_hover@2x");

		internal readonly GUIContent notPickable = IconContent("d_scenepicking_notpickable@2x");

		internal readonly GUIContent customTool = IconContent("d_CustomTool@2x");

		internal readonly GUIContent clear = new GUIContent("X", "Clear");

		internal readonly GUIContent handleSizeLabel = new GUIContent("Handle Size", "The size multiplier of the custom ADO gizmos");

		internal readonly GUIContent animatedFoldoutsLabel = new GUIContent("Animated Foldouts", "Enable animated foldouts in the editor");

		internal readonly GUIContent showNameLabelsLabel = new GUIContent("Show Name Labels", "Show names of transforms when toggling or selecting");

		internal readonly GUIContent labelColorLabel = new GUIContent("Label Color", "The color of text displayed in the scene view");

		internal readonly GUIContent generalColorLabel = new GUIContent("General Color", "The color of the handles used for editing");

		internal readonly GUIContent activeColorLabel = new GUIContent("Active Color", "The color of handles that are selected");

		internal readonly GUIContent inactiveColorLabel = new GUIContent("Inactive Color", "The color of handles that are not selected");

		internal readonly GUIContent mixedColorLabel = new GUIContent("Mixed Color", "The color of handles that are active in some of the currently selected PhysBones but not others");

		internal readonly GUIContent selectionColorLabel = new GUIContent("Selection Color", "The color of handles when selecting");

		internal readonly GUIContent functionLabel = new GUIContent("Function", "What you'd like to set up on the avatar");

		internal readonly GUIContent editingOverlayLabel = new GUIContent("Property & Tip Overlay", "Displays the overlay for tooltips and property selection on the scene view");

		internal readonly GUIContent tooltipsLabel = new GUIContent("Tooltips", "Displays tooltips on how to use the current tool");

		internal Contents()
		{
			pickable.tooltip = "Scene view clicks are allowed while editing.";
			notPickable.tooltip = "Scene view clicks are ignored while editing.";
			settingsGear.tooltip = "Open ADO Settings";
			eyeDropper.tooltip = "Copy from another component of the same type";
			selectable.tooltip = "Select through the scene view";
			edit.tooltip = "Edit through the scene view";
		}
	}

	internal class Styles
	{
		internal static readonly Color lightSkinNoteColor = new Color(0.357f, 0.357f, 0.357f);

		internal readonly GUILayoutOption[] iconButtonSize = new GUILayoutOption[2]
		{
			GUILayout.Width(EditorGUIUtility.singleLineHeight),
			GUILayout.Height(EditorGUIUtility.singleLineHeight)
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

		internal readonly GUIStyle centeredBoldRichLabel = new GUIStyle(GUI.skin.label)
		{
			alignment = TextAnchor.MiddleCenter,
			fontStyle = FontStyle.Bold,
			richText = true
		};

		internal readonly GUIStyle tightLabel = new GUIStyle(GUI.skin.label)
		{
			padding = new RectOffset(),
			margin = new RectOffset(1, 1, 1, 1)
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

		internal readonly GUIStyle bigTitleBackground = "in bigtitle";

		internal readonly GUIStyle noteLeft = new GUIStyle(GUI.skin.label)
		{
			alignment = TextAnchor.MiddleLeft,
			fontStyle = FontStyle.Italic,
			richText = true,
			fontSize = 11,
			normal = 
			{
				textColor = (EditorGUIUtility.isProSkin ? Color.gray : lightSkinNoteColor)
			}
		};

		internal readonly GUIStyle noteCenter = new GUIStyle(GUI.skin.label)
		{
			alignment = TextAnchor.MiddleCenter,
			fontStyle = FontStyle.Italic,
			richText = true,
			fontSize = 11,
			normal = 
			{
				textColor = (EditorGUIUtility.isProSkin ? Color.gray : lightSkinNoteColor)
			}
		};

		internal readonly GUIStyle noteRight = new GUIStyle(GUI.skin.label)
		{
			alignment = TextAnchor.MiddleRight,
			fontStyle = FontStyle.Italic,
			richText = true,
			fontSize = 11,
			normal = 
			{
				textColor = (EditorGUIUtility.isProSkin ? Color.gray : lightSkinNoteColor)
			}
		};

		internal readonly GUIStyle noteLeftTight = new GUIStyle(GUI.skin.label)
		{
			alignment = TextAnchor.MiddleLeft,
			fontStyle = FontStyle.Italic,
			richText = true,
			fontSize = 11,
			normal = 
			{
				textColor = (EditorGUIUtility.isProSkin ? Color.gray : lightSkinNoteColor)
			},
			contentOffset = new Vector2(-3f, 1.5f)
		};

		internal readonly GUIStyle linkNote = new GUIStyle(GUI.skin.label)
		{
			alignment = TextAnchor.MiddleLeft,
			fontStyle = FontStyle.Italic,
			richText = true,
			fontSize = 11,
			normal = 
			{
				textColor = (EditorGUIUtility.isProSkin ? Color.gray : lightSkinNoteColor)
			},
			name = "Toggle",
			hover = 
			{
				textColor = new Color(0.3f, 0.7f, 1f)
			}
		};

		internal readonly Color[] validationColors = new Color[3] { errorColor, validColor, warningColor };

		internal readonly GUIStyle compactIconButton = new GUIStyle(GUI.skin.button)
		{
			margin = new RectOffset(0, 0, 2, 0),
			padding = new RectOffset(1, 1, 1, 1)
		};

		internal readonly GUIStyle sectionTitle = new GUIStyle(GUI.skin.label)
		{
			stretchWidth = true,
			fontSize = 15,
			richText = true,
			margin = new RectOffset(10, 0, 0, 0),
			fontStyle = FontStyle.Bold
		};

		internal readonly GUIStyle footerButton = new GUIStyle("RL FooterButton");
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
		internal string label;

		internal GUIStyle labelStyle;

		internal Vector3 position;

		internal Quaternion methodDic;

		internal Vector3 m_ResolverDic;

		internal float size;

		internal float[] rulesDic;

		internal int controlId;

		internal Action onClick;

		internal Func<SphereHandle, float[]> getDistances;

		internal Action<SphereHandle> onDraw;

		private static object NewCandidate;

		internal static SphereHandle Create(Vector3 instance, string token = "", float dic = 0.05f, int position_asset2 = -1, Action init3 = null)
		{
			return new SphereHandle
			{
				onDraw = DrawDefault,
				labelStyle = new GUIStyle(EditorStyles.boldLabel),
				getDistances = (SphereHandle sc) => new float[1] { HandleUtility.DistanceToCircle(sc.position, sc.size / 2f) },
				position = instance,
				size = dic,
				label = token,
				controlId = position_asset2,
				onClick = init3
			};
		}

		internal void Draw()
		{
			onDraw(this);
		}

		internal float[] GetDistances()
		{
			return getDistances(this);
		}

		internal static void DrawDefault(SphereHandle value)
		{
			Handles.SphereHandleCap(value.controlId, value.position, Quaternion.identity, value.size, EventType.Repaint);
			if (!string.IsNullOrWhiteSpace(value.label))
			{
				DrawWorldLabel(value.label, value.position, value.size, value.labelStyle);
			}
		}

		internal static bool CalculateCandidate()
		{
			return NewCandidate == null;
		}
	}

	internal sealed class BannerDownloader
	{
		private Texture2D texture;

		private bool canResolve = true;

		private readonly string url;

		private readonly bool autoDownload;

		private readonly string cacheKey;

		internal bool isLoaded;

		internal bool isDownloading;

		private bool hasRequestedDownload;

		private bool isReady;

		[SpecialName]
		internal Texture2D GetTexture()
		{
			if (!isLoaded)
			{
				if (isDownloading)
				{
					return null;
				}
				if (autoDownload && !hasRequestedDownload)
				{
					hasRequestedDownload = true;
					isDownloading = true;
					Download();
					return null;
				}
				return null;
			}
			if (canResolve && !texture)
			{
				TryLoadFromCache();
			}
			return texture;
		}

		internal BannerDownloader(string i, bool requiresvisitor, string proc, bool isfirst2 = false)
		{
			url = i;
			autoDownload = requiresvisitor;
			cacheKey = proc;
		}

		internal void Download()
		{
			if (TryLoadFromCache())
			{
				return;
			}
			UnityWebRequest authenticationDic = new UnityWebRequest(url)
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
						texture = new Texture2D(0, 0);
						texture.LoadImage(data);
						texture.Apply();
						isLoaded = true;
						if (!string.IsNullOrWhiteSpace(cacheKey))
						{
							CachedIcon.SaveToCache(data, cacheKey);
							canResolve = true;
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
			isDownloading = false;
		}

		internal bool TryLoadFromCache()
		{
			if (canResolve && !string.IsNullOrWhiteSpace(cacheKey))
			{
				canResolve = false;
				Texture2D texture2D = CachedIcon.LoadFromCache(cacheKey);
				if (texture2D != null)
				{
					texture = texture2D;
					isLoaded = true;
					isDownloading = false;
					canResolve = true;
				}
			}
			return texture;
		}

		internal void Draw()
		{
			if (CanDraw())
			{
				Rect aspectRect = GUILayoutUtility.GetAspectRect((float)GetTexture().width / (float)GetTexture().height);
				Draw(aspectRect);
			}
		}

		internal void Draw(EditorWindow setup, float cust = 0f, float dir = 60f)
		{
			if (CanDraw())
			{
				if (setup == null)
				{
					Draw();
				}
				else
				{
					Draw(setup.position.width, setup.position.height, cust, dir);
				}
			}
		}

		internal void Draw(float ident, float col, float rule = 0f, float cfg2 = 60f)
		{
			float num = (float)GetTexture().height / (float)GetTexture().width;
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
			Draw(rect);
		}

		private void Draw(Rect last)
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
			GUI.DrawTexture(last, GetTexture());
		}

		internal bool CanDraw()
		{
			if (isReady)
			{
				return true;
			}
			if (!(GetTexture() == null))
			{
				if (Event.current.type == EventType.Layout)
				{
					isReady = true;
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
		internal readonly UnityEngine.Object source;

		internal bool isPhysBoneCollider;

		internal readonly Transform rootTransform;

		internal readonly int shapeType;

		internal float radius;

		internal float height;

		internal Vector3 position;

		internal Quaternion rotation;

		internal static object GetCandidate;

		internal ShapeSnapshot(VRCPhysBoneColliderBase item)
		{
			source = item;
			isPhysBoneCollider = true;
			rootTransform = item.GetRootTransform();
			shapeType = (int)item.shapeType;
			radius = item.radius;
			height = item.height;
			position = item.position;
			rotation = item.rotation;
		}

		internal ShapeSnapshot(ContactBase config)
		{
			source = config;
			isPhysBoneCollider = false;
			rootTransform = config.GetRootTransform();
			shapeType = (int)config.shapeType;
			radius = config.radius;
			height = config.height;
			position = config.position;
			rotation = config.rotation;
		}

		internal void Apply()
		{
			if (!isPhysBoneCollider)
			{
				ContactBase obj = (ContactBase)source;
				obj.radius = radius;
				obj.height = height;
				obj.position = position;
				obj.rotation = rotation;
				obj.shapeType = (ContactBase.ShapeType)shapeType;
			}
			else
			{
				VRCPhysBoneColliderBase obj2 = (VRCPhysBoneColliderBase)source;
				obj2.radius = radius;
				obj2.height = height;
				obj2.position = position;
				obj2.rotation = rotation;
			}
		}

		internal void Apply(ContactBase v)
		{
			v.radius = radius;
			v.height = height;
			v.position = position;
			v.rotation = rotation;
			v.shapeType = (ContactBase.ShapeType)shapeType;
		}

		internal void Apply(VRCPhysBoneCollider ident)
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
			bool isEndBone;
			if (!(isEndBone = list.Count == 0))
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
							root = rootTransform,
							matrix = Matrix4x4.TRS(zero, q, def.lossyScale),
							depth = pred_Y + 1,
							isVirtual = true,
							isEndBone = true,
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
					root = rootTransform,
					matrix = Matrix4x4.TRS(pos, q, def.lossyScale),
					depth = pred_Y + 1,
					isVirtual = true,
					isEndBone = true,
					parent = boneNode
				};
				child = obj;
				boneNode2 = obj;
			}
			if (!flag)
			{
				boneNode.tree = this;
				boneNode.root = rootTransform;
				boneNode.transform = def;
				boneNode.matrix = Matrix4x4.TRS(def.position, q, def.lossyScale);
				boneNode.depth = pred_Y;
				boneNode.isEndBone = isEndBone;
				boneNode.child = child;
				BoneNode boneNode3 = nodes.LastOrDefault();
				if (boneNode3 != null && !boneNode3.isEndBone && boneNode3.child == null)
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

		internal Transform root;

		internal Transform transform;

		internal Matrix4x4 matrix;

		internal bool isVirtual;

		internal bool isEndBone;

		internal int depth;

		internal BoneNode child;

		internal BoneNode parent;

		[SpecialName]
		internal Vector3 GetPosition()
		{
			return matrix.GetColumn(3);
		}

		[SpecialName]
		internal float GetMaxScale()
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
	private sealed class _003C_003Ec__DisplayClass24_1<T> where T : UnityEngine.Object
	{
		public T e;

		private static object AwakeDatabase;

		internal bool ManageMapping(SerializedProperty e2, int _)
		{
			return e2.objectReferenceValue == e;
		}

		internal static bool SortDatabase()
		{
			return AwakeDatabase == null;
		}
	}

	[CompilerGenerated]
	private sealed class _003C_003Ec__DisplayClass26_1<T> where T : UnityEngine.Object
	{
		public T e;

		internal static object TestDatabase;

		internal bool ComputeMapping(SerializedProperty e2, int i)
		{
			return e2.objectReferenceValue == e;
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
				if (!taskHandle.IsCompleted)
				{
					UnityEngine.Debug.LogError("FATAL ERROR! Task not completed?");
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
							smethod_0(exception_);
							throw;
						}
					}
					if (taskHandle.IsFaulted && !taskHandle.IsCanceled)
					{
						Exception baseException = taskHandle.Exception.GetBaseException();
						if (onFailure != null)
						{
							try
							{
								onFailure(baseException);
							}
							catch (Exception ex)
							{
								smethod_0(ex);
								throw ex;
							}
						}
						else
						{
							smethod_0(baseException);
						}
					}
					else if (taskHandle.IsFaulted || !taskHandle.IsCanceled)
					{
						try
						{
							onSuccess((T)obj);
						}
						catch (Exception ex2)
						{
							smethod_0(ex2);
							throw ex2;
						}
					}
					else if (OnCancelled != null)
					{
						try
						{
							OnCancelled();
						}
						catch (Exception ex3)
						{
							smethod_0(ex3);
							throw ex3;
						}
					}
					if (onFinale != null)
					{
						try
						{
							onFinale();
						}
						catch (Exception ex4)
						{
							smethod_0(ex4);
							throw ex4;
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

		internal static void smethod_0(Exception exception_0)
		{
			UnityEngine.Debug.LogException(exception_0);
		}
	}

	private static readonly Queue<Action> delayedActions = new Queue<Action>();

	internal static string UnityVersion = Application.unityVersion;

	internal static bool IsUnity2022 = UnityVersion.Contains("2022");

	private static readonly Stack<(Rect, MouseCursor)> deferredCursorRects = new Stack<(Rect, MouseCursor)>();

	private static bool deferringCursorRects;

	private static MethodInfo textFieldDropDownMethodInstance;

	internal static Color validColor = new Color(0.56f, 0.94f, 0.47f);

	internal static Color errorColor = new Color(1f, 0.25f, 0.25f);

	internal static Color warningColor = new Color(0.99f, 0.95f, 0f);

	internal static Color secondaryActionColor = new Color(0.3f, 0.7f, 1f);

	internal static Color highlightColor = new Color(0.7f, 0.3f, 1f);

	internal static Color cautionColor = new Color(1f, 0.65f, 0f);

	internal static Color accentColor = new Color(1f, 0.5f, 0.7f);

	internal static Contents contentsInstance;

	internal static Styles stylesInstance;

	private static Mesh spindleMesh;

	private static Material spindleMaterial;

	private static readonly int colorPropertyId = Shader.PropertyToID("_Color");

	private static readonly int radiusHandleHash = "RadiusHandleHash".GetHashCode();

	internal static MethodInfo objectSelectorShowMethod;

	internal static Type objectSelectorType;

	internal static bool objectSelectorTakesEditedObject;

	internal static Type customEditorAttributesType;

	internal static Type monoEditorTypeType;

	internal static FieldInfo customMultiEditorsField;

	internal static FieldInfo inspectorTypeField;

	internal static Type inspectorWindowType;

	internal static MethodInfo refreshInspectorsMethod;

	internal static readonly BannerDownloader dreadBanner = new BannerDownloader("https://raw.githubusercontent.com/Dreadrith/DreadScripts/main/Other/DreadBanner.png", requiresvisitor: true, "DreadBanner.png");

	private static Texture2D sharedColorTexture;

	internal static readonly string[] reservedAvatarParameters = new string[23]
	{
		"IsLocal", "Viseme", "Voice", "GestureLeft", "GestureRight", "GestureLeftWeight", "GestureRightWeight", "AngularY", "VelocityX", "VelocityY",
		"VelocityZ", "VelocityMagnitude", "Upright", "Grounded", "Seated", "AFK", "TrackingType", "VRMode", "MuteSelf", "InStation",
		"Earmuffs", "IsOnFriendsList", "AvatarVersion"
	};

	internal static readonly string[] defaultCollisionTags = new string[23]
	{
		"Head", "Torso", "Hand", "Foot", "Finger", "FingerIndex", "FingerMiddle", "FingerRing", "FingerLittle", "HandL",
		"FootL", "FingerL", "FingerIndexL", "FingerMiddleL", "FingerRingL", "FingerLittleL", "HandR", "FootR", "FingerR", "FingerIndexR",
		"FingerMiddleR", "FingerRingR", "FingerLittleR"
	};

	internal static PhysBoneParameter[] physBoneParameters = new PhysBoneParameter[5]
	{
		new PhysBoneParameter("_IsGrabbed", AnimatorControllerParameterType.Bool, "param_IsGrabbedValue"),
		new PhysBoneParameter("_IsPosed", AnimatorControllerParameterType.Bool, "param_IsPosedValue"),
		new PhysBoneParameter("_Stretch", AnimatorControllerParameterType.Float, "param_StretchValue"),
		new PhysBoneParameter("_Squish", AnimatorControllerParameterType.Float, "param_SquishValue"),
		new PhysBoneParameter("_Angle", AnimatorControllerParameterType.Float, "param_AngleValue")
	};

	internal static bool IsRight(this PositionFlag setup)
	{
		if (setup.HasFlag(PositionFlag.Right) || setup.HasFlag(PositionFlag.TopRight))
		{
			return true;
		}
		return setup.HasFlag(PositionFlag.BottomRight);
	}

	internal static bool IsLeft(this PositionFlag ident)
	{
		if (!ident.HasFlag(PositionFlag.Left) && !ident.HasFlag(PositionFlag.TopLeft))
		{
			return ident.HasFlag(PositionFlag.BottomLeft);
		}
		return true;
	}

	internal static bool IsTop(this PositionFlag v)
	{
		if (!v.HasFlag(PositionFlag.Top) && !v.HasFlag(PositionFlag.TopLeft))
		{
			return v.HasFlag(PositionFlag.TopRight);
		}
		return true;
	}

	internal static bool IsBottom(this PositionFlag info)
	{
		if (!info.HasFlag(PositionFlag.Bottom) && !info.HasFlag(PositionFlag.BottomLeft))
		{
			return info.HasFlag(PositionFlag.BottomRight);
		}
		return true;
	}

	public static PositionFlag GetOpposingFlags(this PositionFlag reference, bool isreg = false, bool isc = false)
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

	internal static Rect DrawDefaultBorderedRect(Rect instance, float attr = 2f)
	{
		return DrawBorderedRect(instance, new Color(0.03f, 0.03f, 0.03f, 0.5f), new Color(0.137f, 0.137f, 0.137f, 0.5f), attr);
	}

	internal static Rect DrawBorderedRect(Rect v, Color cont, Color third, float def2 = 3f)
	{
		float num = def2 + 2f;
		Rect position = v;
		position.x -= num / 2f;
		position.width += num;
		position.y -= num / 2f;
		position.height += num;
		if (cont != Color.clear)
		{
			GUI.DrawTexture(v, SolidColorTexture(cont), ScaleMode.StretchToFill, alphaBlend: true, 0f, cont, 0f, 8f);
		}
		if (third != Color.clear)
		{
			GUI.DrawTexture(position, SolidColorTexture(third), ScaleMode.StretchToFill, alphaBlend: true, 0f, third, def2, 8f);
		}
		Rect result = v;
		result.x += 4f;
		result.width -= 8f;
		result.y += 4f;
		result.height -= 8f;
		return result;
	}

	internal static bool TryGetSurroundingKeyframes(this AnimationCurve res, float visitor, out Keyframe state, out Keyframe selection2)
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

	internal static bool TryEvaluateTangent(this AnimationCurve init, float map, out float template)
	{
		template = 0f;
		if (!init.TryGetSurroundingKeyframes(map, out var state, out var selection))
		{
			return false;
		}
		if (state.time == selection.time)
		{
			template = state.outTangent;
			return true;
		}
		template = TangentBetween(state, selection, map);
		return true;
	}

	internal static float CatmullRom(float config, float pol, float serv, float def2, float pred3)
	{
		float num = 2f * pol;
		float num2 = serv - config;
		float num3 = 2f * config - 5f * pol + 4f * serv - def2;
		float num4 = 0f - config + 3f * pol - 3f * serv + def2;
		return 0.5f * (num + num2 * pred3 + num3 * pred3 * pred3 + num4 * pred3 * pred3 * pred3);
	}

	internal static float TangentBetween(Keyframe last, Keyframe token, float proc)
	{
		float num = token.time - last.time;
		float num2 = 57.29578f * Mathf.Atan(last.outTangent);
		float num3 = 57.29578f * Mathf.Atan(token.inTangent);
		float value = last.value;
		float value2 = token.value;
		float config = last.value + Mathf.Tan(num2 + 180f) * num;
		float def = token.value + Mathf.Tan(num3 + 180f) * num;
		float num4 = CatmullRom(config, value, value2, def, proc);
		return (CatmullRom(config, value, value2, def, proc + 1E-05f) - num4) / 1E-05f;
	}

	internal static bool AddParameterIfMissing(this AnimatorController init, string token, AnimatorControllerParameterType comp, float last2)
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

	internal static void DelayCall(Action last)
	{
		bool num = delayedActions.Count == 0;
		delayedActions.Enqueue(last);
		if (num)
		{
			EditorApplication.delayCall = (EditorApplication.CallbackFunction)Delegate.Remove(EditorApplication.delayCall, new EditorApplication.CallbackFunction(RunDelayedCalls));
			EditorApplication.delayCall = (EditorApplication.CallbackFunction)Delegate.Combine(EditorApplication.delayCall, new EditorApplication.CallbackFunction(RunDelayedCalls));
		}
	}

	private static void RunDelayedCalls()
	{
		while (delayedActions.Count != 0)
		{
			Action action = delayedActions.Dequeue();
			try
			{
				action();
			}
			catch (Exception exception)
			{
				UnityEngine.Debug.LogException(exception);
			}
		}
		EditorApplication.delayCall = (EditorApplication.CallbackFunction)Delegate.Remove(EditorApplication.delayCall, new EditorApplication.CallbackFunction(RunDelayedCalls));
	}

	internal static async Task<T> HandleTask<T>(this Task<T> spec, Action<T> ivk, Action<Exception> c = null, Action ident2 = null, Action item3 = null, Action ident4 = null)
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
		if (!spec.IsCompleted)
		{
			UnityEngine.Debug.LogError("FATAL ERROR! Task not completed?");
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
					_003CHandleTask_003Ed__18<T>.smethod_0(exception_);
					throw;
				}
			}
			if (spec.IsFaulted && !spec.IsCanceled)
			{
				Exception baseException = spec.Exception.GetBaseException();
				if (c != null)
				{
					try
					{
						c(baseException);
					}
					catch (Exception ex)
					{
						_003CHandleTask_003Ed__18<T>.smethod_0(ex);
						throw ex;
					}
				}
				else
				{
					_003CHandleTask_003Ed__18<T>.smethod_0(baseException);
				}
			}
			else if (spec.IsFaulted || !spec.IsCanceled)
			{
				try
				{
					ivk((T)obj);
				}
				catch (Exception ex2)
				{
					_003CHandleTask_003Ed__18<T>.smethod_0(ex2);
					throw ex2;
				}
			}
			else if (ident2 != null)
			{
				try
				{
					ident2();
				}
				catch (Exception ex3)
				{
					_003CHandleTask_003Ed__18<T>.smethod_0(ex3);
					throw ex3;
				}
			}
			if (ident4 != null)
			{
				try
				{
					ident4();
				}
				catch (Exception ex4)
				{
					_003CHandleTask_003Ed__18<T>.smethod_0(ex4);
					throw ex4;
				}
			}
		}
		return (T)obj;
	}

	internal static void HandleDragAndDrop<T>(Rect instance, Action<T> pol, Func<T, bool> temp = null, Action token2 = null) where T : UnityEngine.Object
	{
		Event current = Event.current;
		if ((current.type == EventType.DragPerform || current.type == EventType.DragUpdated) && instance.Contains(current.mousePosition))
		{
			T val = (typeof(T).IsSubclassOf(typeof(Component)) ? DragAndDrop.objectReferences.Select(delegate(UnityEngine.Object o)
			{
				GameObject obj = o as GameObject;
				return ((object)obj == null) ? null : obj.GetComponent<T>();
			}).FirstOrDefault((T c) => c != null && (temp?.Invoke(c) ?? true)) : DragAndDrop.objectReferences.OfType<T>().FirstOrDefault((T el) => temp?.Invoke(el) ?? true));
			bool flag = val != null;
			if (flag)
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

	internal static void HandleMultiDragAndDrop<T>(Rect res, Action<IEnumerable<T>> vis, Func<T, bool> dir = null, Action item2 = null) where T : UnityEngine.Object
	{
		Event current = Event.current;
		if ((current.type == EventType.DragPerform || current.type == EventType.DragUpdated) && res.Contains(current.mousePosition))
		{
			T[] array = (typeof(T).IsSubclassOf(typeof(Component)) ? (from c in DragAndDrop.objectReferences.Select(delegate(UnityEngine.Object o)
				{
					GameObject obj = o as GameObject;
					return ((object)obj == null) ? null : obj.GetComponent<T>();
				})
				where c != null && (dir?.Invoke(c) ?? true)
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

	internal static PositionFlag AnchorPicker(PositionFlag asset, Rect ivk, PositionFlag third = PositionFlag.All)
	{
		AddCursorRect(ivk, MouseCursor.Pan);
		float num = ivk.width / 3f;
		float num2 = ivk.height / 3f;
		foreach (PositionFlag flag in PositionFlag.All.GetFlags())
		{
			if (flag == (PositionFlag)0 || (flag & (flag - 1)) != 0)
			{
				continue;
			}
			Rect rect = ivk;
			if (flag.IsRight())
			{
				rect.x += num * 2f;
			}
			else if (!flag.IsLeft())
			{
				rect.x += num;
			}
			if (flag.IsBottom())
			{
				rect.y += num2 * 2f;
			}
			else if (!flag.IsTop())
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
			DrawBorderedRect(v, Color.clear, Color.grey);
			if (third.HasFlag(flag))
			{
				if (Event.current.type == EventType.Repaint)
				{
					if (!rect.Contains(Event.current.mousePosition))
					{
						DrawBorderedRect(rect, new Color(0.5f, 0.5f, 0.5f, 0.3f), Color.clear);
						continue;
					}
					asset = flag;
					DrawBorderedRect(rect, new Color(0.5f, 1f, 0.5f, 0.33f), Color.clear);
				}
			}
			else
			{
				DrawBorderedRect(rect, new Color(1f, 0.5f, 0.5f, 0.5f), Color.clear);
			}
		}
		return asset;
	}

	internal static void ObjectListField<T>(SerializedProperty setup) where T : UnityEngine.Object
	{
		bool hasMultipleDifferentValues = setup.hasMultipleDifferentValues;
		if (!hasMultipleDifferentValues)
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
					if (ClickableButton(contents().removeSelection, styles().iconButton))
					{
						setup.DeleteArrayElementAtIndex(i);
					}
				}
			}
		}
		Rect controlRect = EditorGUILayout.GetControlRect(GUILayout.ExpandWidth(expand: true));
		GUIContent content = (hasMultipleDifferentValues ? new GUIContent("Editing Multiple Lists", "Editing multiple lists with different values is not supported.") : new GUIContent("[Drag And Drop Or Click Here]"));
		GUI.Label(controlRect, content, styles().noteCenter);
		if (hasMultipleDifferentValues)
		{
			return;
		}
		HandleMultiDragAndDrop<T>(controlRect, setup.AddToArray<T>);
		if (ClickArea(controlRect))
		{
			ShowObjectSelector(null, typeof(T), null, null, createitem3: true, null, delegate(UnityEngine.Object o)
			{
				setup.AddToArray<T>(o.CastOrGetComponent<T>());
			});
		}
	}

	internal static void AddToArray<T>(this SerializedProperty last, params T[] elements) where T : UnityEngine.Object
	{
		last.AddToArray((IEnumerable<T>)elements);
	}

	internal static void AddToArray<T>(this SerializedProperty setup, IEnumerable<T> ord) where T : UnityEngine.Object
	{
		T[] enumerable = (ord as T[]) ?? ord.ToArray();
		setup.ForEachTarget(delegate(SerializedProperty sp)
		{
			T[] array = enumerable;
			for (int i = 0; i < array.Length; i++)
			{
				_003C_003Ec__DisplayClass24_1<T> _003C_003Ec__DisplayClass24_ = new _003C_003Ec__DisplayClass24_1<T>();
				_003C_003Ec__DisplayClass24_.e = array[i];
				if (sp.FindLastIndex(_003C_003Ec__DisplayClass24_.ManageMapping) < 0)
				{
					sp.GetArrayElementAtIndex(++sp.arraySize - 1).objectReferenceValue = _003C_003Ec__DisplayClass24_.e;
				}
			}
			sp.serializedObject.ApplyModifiedProperties();
		});
	}

	internal static void RemoveFromArray<T>(this SerializedProperty asset, params T[] elements) where T : UnityEngine.Object
	{
		asset.RemoveFromArray((IEnumerable<T>)elements);
	}

	internal static void RemoveFromArray<T>(this SerializedProperty var1, IEnumerable<T> vis) where T : UnityEngine.Object
	{
		T[] enumerable = (vis as T[]) ?? vis.ToArray();
		var1.ForEachTarget(delegate(SerializedProperty sp)
		{
			T[] array = enumerable;
			for (int i = 0; i < array.Length; i++)
			{
				_003C_003Ec__DisplayClass26_1<T> _003C_003Ec__DisplayClass26_ = new _003C_003Ec__DisplayClass26_1<T>();
				_003C_003Ec__DisplayClass26_.e = array[i];
				int num = sp.FindLastIndex(_003C_003Ec__DisplayClass26_.ComputeMapping);
				if (num >= 0)
				{
					sp.DeleteArrayElementAtIndex(num);
				}
			}
			sp.serializedObject.ApplyModifiedProperties();
		});
	}

	internal static void AddOrRemoveFromArray<T>(this SerializedProperty first, bool acceptivk, params T[] elements) where T : UnityEngine.Object
	{
		first.AddOrRemoveFromArray(elements, acceptivk);
	}

	internal static void AddOrRemoveFromArray<T>(this SerializedProperty first, IEnumerable<T> cont, bool istemplate) where T : UnityEngine.Object
	{
		if (istemplate)
		{
			first.AddToArray(cont);
		}
		else
		{
			first.RemoveFromArray(cont);
		}
	}

	internal static int FindLastIndex(this SerializedProperty info, Func<SerializedProperty, int, bool> result)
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

	internal static void ForEachTarget(this SerializedProperty reference, Action<SerializedProperty> selection)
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

	internal static bool Toggle(this ref bool init)
	{
		return init = !init;
	}

	internal static Rect SliceLeft(this ref Rect value, float second, bool allowpool = false, float cont2 = -1f, bool iscfg3 = false, bool removespec4 = true)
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

	internal static void FadeGroup(this AnimBool def, Action pol, Action rule = null)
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

	internal static T CastOrGetComponent<T>(this UnityEngine.Object spec) where T : UnityEngine.Object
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

	internal static IEnumerable<T> GetFlags<T>(this T task) where T : Enum
	{
		return Enum.GetValues(typeof(T)).Cast<T>().Where(delegate(T value)
		{
			ref T reference = ref task;
			object flag = value;
			return reference.HasFlag((Enum)flag);
		});
	}

	internal static void ForEach<T>(this IEnumerable<T> item, Action<T> ord)
	{
		foreach (T item2 in item)
		{
			ord(item2);
		}
	}

	public static Func<T, bool> And<T>(this Func<T, bool> first, Func<T, bool> col)
	{
		return (T arg) => first(arg) && col(arg);
	}

	internal static Type FindType(string asset)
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

	internal static Dictionary<Transform, Transform> MapTransforms(Transform ident, Transform ivk, bool ignoreutil, params Transform[] transformsToFind)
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

	internal static Dictionary<T, T> MapComponents<T>(Transform var1, Transform result, bool isrole, params T[] componentsToFind) where T : Component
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

	internal static GUIContent GetContent(this SerializedProperty var1)
	{
		return new GUIContent(var1.displayName, var1.tooltip);
	}

	internal static object GetValue(this SerializedProperty setup)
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

	internal static void SetValue(this SerializedProperty instance, object pred)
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

	internal static void BeginDeferredCursorRects()
	{
		if (Event.current.type == EventType.Repaint)
		{
			deferringCursorRects = true;
			ClearDeferredCursorRects();
		}
	}

	internal static void ClearDeferredCursorRects()
	{
		deferredCursorRects.Clear();
	}

	internal static void EndDeferredCursorRects()
	{
		if (Event.current.type == EventType.Repaint)
		{
			deferringCursorRects = false;
			while (deferredCursorRects.Count > 0)
			{
				var (screenRect, mouse) = deferredCursorRects.Pop();
				EditorGUIUtility.AddCursorRect(GUIUtility.ScreenToGUIRect(screenRect), mouse);
			}
		}
	}

	internal static bool LinkButton(string spec, Color? selection = null)
	{
		return LinkButton(new GUIContent(spec), selection);
	}

	internal static bool LinkButton(GUIContent key, Color? reg = null)
	{
		if (!reg.HasValue)
		{
			reg = new Color(0.3f, 0.7f, 1f);
		}
		using (new GUIColorScope(GUIColorScope.ColoringType.BG, Color.clear))
		{
			using (new GUIColorScope(GUIColorScope.ColoringType.FG, reg.Value))
			{
				bool result = ClickableButton(key, styles().toggleLabel, GUILayout.ExpandWidth(expand: false));
				MarkAsLink(reg);
				return result;
			}
		}
	}

	internal static void MarkAsLink(Color? setup = null)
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

	internal static bool IconButton(GUIContent ident, float pol = -1f, float dic = -1f)
	{
		if (pol == -1f)
		{
			pol = EditorGUIUtility.singleLineHeight;
		}
		if (dic == -1f)
		{
			dic = EditorGUIUtility.singleLineHeight;
		}
		bool result = GUILayout.Button(ident, styles().iconButton, GUILayout.Width(pol), GUILayout.Height(dic));
		AddLinkCursor();
		return result;
	}

	internal static bool ClickableButton(Rect i, string cust, GUIStyle role = null)
	{
		return ClickableButton(i, new GUIContent(cust), role);
	}

	internal static bool ClickableButton(Rect init, string selection)
	{
		return ClickableButton(init, new GUIContent(selection), null);
	}

	internal static bool ClickableButton(Rect var1, GUIContent selection)
	{
		return ClickableButton(var1, selection, null);
	}

	internal static bool ClickableButton(string first, GUIStyle attr = null, params GUILayoutOption[] options)
	{
		return ClickableButton(new GUIContent(first), attr, options);
	}

	internal static bool ClickableButton(string v, params GUILayoutOption[] options)
	{
		return ClickableButton(new GUIContent(v), null, options);
	}

	internal static bool ClickableButton(GUIContent first, params GUILayoutOption[] options)
	{
		return ClickableButton(first, null, options);
	}

	internal static bool ClickableButton(GUIContent ident, GUIStyle reg = null, params GUILayoutOption[] options)
	{
		return ToggleButton(isdef: false, ident, reg, options);
	}

	internal static bool ClickableButton(Rect item, GUIContent b, GUIStyle comp = null)
	{
		if (comp == null)
		{
			comp = GUI.skin.button;
		}
		bool result = GUI.Button(item, b, comp);
		AddLinkCursor();
		return result;
	}

	internal static bool ToggleButton(bool identstop, string selection, GUIStyle role = null, params GUILayoutOption[] options)
	{
		return ToggleButton(identstop, new GUIContent(selection), role, options);
	}

	internal static bool ToggleButton(bool lastinstall, string reg, params GUILayoutOption[] options)
	{
		return ToggleButton(lastinstall, new GUIContent(reg), null, options);
	}

	internal static bool ToggleButton(bool getlast, GUIContent reg, params GUILayoutOption[] options)
	{
		return ToggleButton(getlast, reg, null, options);
	}

	internal static bool ToggleButton(bool isdef, GUIContent cfg, GUIStyle role = null, params GUILayoutOption[] options)
	{
		if (role == null)
		{
			role = GUI.skin.button;
		}
		bool result = GUILayout.Toggle(isdef, cfg, role, options);
		AddLinkCursor();
		return result;
	}

	internal static bool ClickArea(Rect var1 = default(Rect))
	{
		if (var1 == default(Rect))
		{
			var1 = GUILayoutUtility.GetLastRect();
		}
		AddLinkCursor(var1);
		Event current = Event.current;
		if (current.type != EventType.MouseDown || current.button != 0)
		{
			return false;
		}
		return var1.Contains(current.mousePosition);
	}

	internal static void AddLinkCursor(Rect first = default(Rect), bool isord = false)
	{
		if (Event.current.type == EventType.Repaint)
		{
			if (first == default(Rect))
			{
				first = GUILayoutUtility.GetLastRect();
			}
			AddCursorRect(first, MouseCursor.Link, isord);
		}
	}

	internal static void AddCursorRect(Rect i, MouseCursor pred, bool isstate = false)
	{
		if (!GUI.enabled && !isstate)
		{
			return;
		}
		if (deferringCursorRects)
		{
			if (IsUnity2022)
			{
				i.y += 46f;
			}
			deferredCursorRects.Push((GUIUtility.GUIToScreenRect(i), pred));
		}
		else if (Event.current.type == EventType.Repaint)
		{
			EditorGUIUtility.AddCursorRect(i, pred);
		}
	}

	internal static void DrawOverlayLabel(Rect init, string attr, bool applythird = true, float t2 = 0f, float item3 = 0f, bool calckey4 = true, GUIStyle vis5 = null)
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
			GUI.Label(init, attr, vis5 ?? (calckey4 ? styles().noteLeft : styles().noteRight));
		}
	}

	internal static void DrawOverlayLabelOnLastRect(string ident, bool testtoken = true, float c = 0f, float asset2 = 0f, bool allowsetup3 = true)
	{
		DrawOverlayLabel(GUILayoutUtility.GetLastRect(), ident, testtoken, c, asset2, allowsetup3);
	}

	internal static void Separator(int flags_reference = 2, int attr_length = 10)
	{
		Rect controlRect = EditorGUILayout.GetControlRect(GUILayout.Height(flags_reference + attr_length));
		controlRect.height = flags_reference;
		controlRect.y += (float)attr_length / 2f;
		controlRect.x -= 2f;
		controlRect.width += 6f;
		ColorUtility.TryParseHtmlString(EditorGUIUtility.isProSkin ? "#595959" : "#858585", out var color);
		EditorGUI.DrawRect(controlRect, color);
	}

	internal static bool HasMouseCapture(Rect first, int minb)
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

	internal static void IconSpacer()
	{
		GUILayout.Label(GUIContent.none, GUILayout.Width(EditorGUIUtility.singleLineHeight));
	}

	[SpecialName]
	private static MethodInfo textFieldDropDownMethod()
	{
		return textFieldDropDownMethodInstance ?? (textFieldDropDownMethodInstance = typeof(EditorGUI).GetMethod("TextFieldDropDown", BindingFlags.Static | BindingFlags.NonPublic, null, new Type[4]
		{
			typeof(Rect),
			typeof(GUIContent),
			typeof(string),
			typeof(string[])
		}, null));
	}

	internal static string TextFieldDropDown(string res, string cust, string[] c, params GUILayoutOption[] layoutOptions)
	{
		return TextFieldDropDown(new GUIContent(res), cust, c, layoutOptions);
	}

	internal static string TextFieldDropDown(GUIContent spec, string cust, string[] res, params GUILayoutOption[] layoutOptins)
	{
		if (!(textFieldDropDownMethod() != null))
		{
			return cust;
		}
		Rect rect = GUILayoutUtility.GetRect(GUIContent.none, EditorStyles.textField, layoutOptins);
		return (string)textFieldDropDownMethod().Invoke(null, new object[4] { rect, spec, cust, res });
	}

	internal static string TextFieldDropDown(Rect config, string connection, string third, string[] token2)
	{
		if (textFieldDropDownMethod() != null)
		{
			return (string)textFieldDropDownMethod().Invoke(null, new object[4]
			{
				config,
				new GUIContent(connection),
				third,
				token2
			});
		}
		return third;
	}

	internal static GUIContent IconContent(string asset, string attr = null)
	{
		return new GUIContent(EditorGUIUtility.IconContent(asset))
		{
			tooltip = attr
		};
	}

	[SpecialName]
	internal static Contents contents()
	{
		return contentsInstance ?? (contentsInstance = new Contents());
	}

	[SpecialName]
	internal static Styles styles()
	{
		return stylesInstance ?? (stylesInstance = new Styles());
	}

	internal static bool CommandIssued(EventCommands info, string pol = "", bool outputtemplate = true)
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

	internal static bool KeyPressed(KeyCode var1, string selection = "", bool ispool = true)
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

	internal static bool SubmitPressed(string var1 = "", bool applyselection = true)
	{
		if (!KeyPressed(KeyCode.Return, var1, applyselection))
		{
			return KeyPressed(KeyCode.KeypadEnter, var1, applyselection);
		}
		return true;
	}

	internal static bool CancelPressed(string info = "", bool allowtoken = true)
	{
		return KeyPressed(KeyCode.Escape, info, allowtoken);
	}

	internal static bool DeletePressed(string reference = "", bool isb = true)
	{
		if (CommandIssued(EventCommands.SoftDelete, reference, isb))
		{
			return true;
		}
		return CommandIssued(EventCommands.Delete, reference, isb);
	}

	internal static bool SubmitOrCancel(string res = "", Action ord = null, Action rule = null)
	{
		if (!SubmitPressed(res))
		{
			if (!CancelPressed(res))
			{
				return false;
			}
			rule?.Invoke();
			return true;
		}
		ord?.Invoke();
		return true;
	}

	internal static bool SubmitOrCancelAndDefocus(string config, Action cust = null, Action field = null)
	{
		if (!SubmitOrCancel(config, cust, field))
		{
			return false;
		}
		GUI.FocusControl(null);
		return true;
	}

	private static void DrawSpindle(Vector3 def, Vector3 map, Vector3 serv, int int_0 = -1, Color? counter3 = null)
	{
		if (!counter3.HasValue)
		{
			counter3 = Handles.color;
		}
		if (int_0 != -1 && GUIUtility.hotControl == int_0)
		{
			counter3 = Color.yellow;
		}
		if (spindleMesh == null)
		{
			spindleMesh = CreateSpindleMesh();
		}
		if (spindleMaterial == null)
		{
			spindleMaterial = CreateSpindleMaterial();
		}
		ConfigureHandleMaterial(spindleMaterial);
		float num = Vector3.Distance(def, map);
		Vector3 normalized = (map - def).normalized;
		Matrix4x4 matrix = Matrix4x4.TRS(def, Quaternion.LookRotation(normalized, serv), new Vector3(num, num, num));
		spindleMaterial.SetColor(colorPropertyId, counter3.Value);
		spindleMaterial.SetPass(0);
		Graphics.DrawMeshNow(spindleMesh, matrix);
	}

	private static void DrawSpindle(Vector3 v, Quaternion cfg, float util, int int_0 = -1, Color? token3 = null)
	{
		DrawSpindle(Matrix4x4.TRS(v, cfg, new Vector3(util, util, util)), int_0, token3);
	}

	private static void DrawSpindle(Matrix4x4 item, int counter_max = -1, Color? helper = null)
	{
		if (!helper.HasValue)
		{
			helper = Handles.color;
		}
		if (counter_max != -1 && GUIUtility.hotControl == counter_max)
		{
			helper = Color.yellow;
		}
		if (spindleMesh == null)
		{
			spindleMesh = CreateSpindleMesh();
		}
		if (spindleMaterial == null)
		{
			spindleMaterial = CreateSpindleMaterial();
		}
		ConfigureHandleMaterial(spindleMaterial);
		spindleMaterial.SetColor(colorPropertyId, helper.Value);
		spindleMaterial.SetPass(0);
		Graphics.DrawMeshNow(spindleMesh, item);
	}

	private static Mesh CreateSpindleMesh()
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

	private static Material CreateSpindleMaterial()
	{
		Material material = new Material(Shader.Find("UI/Unlit/Text"));
		ConfigureHandleMaterial(material);
		return material;
	}

	private static void ConfigureHandleMaterial(Material asset)
	{
		asset.hideFlags = HideFlags.DontSave;
		asset.SetInt("_Cull", 2);
		asset.SetInt("_ZWrite", 0);
		asset.SetInt("_ZTest", 8);
	}

	internal static void DrawSphereHandle(SphereHandle setup)
	{
		Event current = Event.current;
		setup.onDraw?.Invoke(setup);
		int controlId = setup.controlId;
		switch (current.GetTypeForControl(controlId))
		{
		case EventType.Layout:
		{
			float[] distances = setup.GetDistances();
			foreach (float distance in distances)
			{
				HandleUtility.AddControl(controlId, distance);
			}
			break;
		}
		case EventType.MouseDown:
			if (HandleUtility.nearestControl == controlId && current.button == 0)
			{
				setup.onClick();
				current.Use();
			}
			break;
		}
	}

	internal static void TransformHandles(Transform ident, bool stripmap = false, bool writetag = false, bool isres2 = false, bool isv3 = false, bool movecounter4 = false, bool insertasset5 = false)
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

	internal static void DrawWorldLabel(string var1, Vector3 counter, float tag = 0f, GUIStyle param2 = null)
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

	internal static Rect GetSceneViewGUIRect(this SceneView asset)
	{
		return AdjustSceneViewRectForToolbar(GUIUtility.ScreenToGUIRect(asset.position));
	}

	internal static Rect AdjustSceneViewRectForToolbar(Rect asset)
	{
		if (!IsUnity2022)
		{
			asset.y += 40f;
		}
		asset.height -= (IsUnity2022 ? 27f : 21f);
		return asset;
	}

	internal static float RadiusHandle(Quaternion value, Vector3 second, float tag, bool getvisitor2 = true, float last3 = 1f)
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
			int controlID = GUIUtility.GetControlID(radiusHandleHash, FocusType.Passive);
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

	internal static void ShowObjectSelector(UnityEngine.Object task, Type cust, UnityEngine.Object dir = null, SerializedProperty config2 = null, bool createitem3 = true, List<int> result4 = null, Action<UnityEngine.Object> setup5 = null, Action<UnityEngine.Object> cust6 = null, bool isvisitor7 = true)
	{
		if (objectSelectorType == null)
		{
			objectSelectorType = Type.GetType("UnityEditor.ObjectSelector, UnityEditor, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null");
		}
		if (objectSelectorShowMethod == null)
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
			objectSelectorShowMethod = objectSelectorType.GetMethod("Show", BindingFlags.Instance | BindingFlags.NonPublic, null, types, null);
			objectSelectorTakesEditedObject = objectSelectorShowMethod != null;
			if (!objectSelectorTakesEditedObject)
			{
				Type[] types2 = new Type[3]
				{
					typeof(UnityEngine.Object),
					typeof(Type),
					typeof(SerializedProperty)
				}.Concat(second).ToArray();
				objectSelectorShowMethod = objectSelectorType.GetMethod("Show", BindingFlags.Static | BindingFlags.Public, null, types2, null);
			}
		}
		EditorWindow window = EditorWindow.GetWindow(objectSelectorType);
		object[] second2 = new object[4] { createitem3, result4, setup5, cust6 };
		second2 = (objectSelectorTakesEditedObject ? new object[3] { task, cust, dir }.Concat(second2).Concat(new object[1] { isvisitor7 }).ToArray() : new object[3] { task, cust, config2 }.Concat(second2).ToArray());
		objectSelectorShowMethod.Invoke(window, second2);
	}

	internal static void OverrideCustomEditor(Type value, Type connection)
	{
		if (customEditorAttributesType == null)
		{
			customEditorAttributesType = Type.GetType("UnityEditor.CustomEditorAttributes, UnityEditor, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null");
			monoEditorTypeType = Type.GetType("UnityEditor.CustomEditorAttributes+MonoEditorType, UnityEditor, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null");
			customMultiEditorsField = customEditorAttributesType.GetField("kSCustomMultiEditors", BindingFlags.Static | BindingFlags.NonPublic);
			inspectorTypeField = monoEditorTypeType.GetField("m_InspectorType", BindingFlags.Instance | BindingFlags.Public);
		}
		IList list = (customMultiEditorsField.GetValue(null) as IDictionary)[value] as IList;
		inspectorTypeField.SetValue(list[0], connection);
		RefreshInspectors();
	}

	internal static void RefreshInspectors()
	{
		if (inspectorWindowType == null)
		{
			inspectorWindowType = Type.GetType("UnityEditor.InspectorWindow, UnityEditor, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null");
			refreshInspectorsMethod = inspectorWindowType.GetMethod("RefreshInspectors", BindingFlags.Static | BindingFlags.NonPublic);
		}
		refreshInspectorsMethod.Invoke(null, null);
	}

	internal static MethodInfo FindSingleMethod(this Type i, string pol)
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

	internal static MethodInfo FindSingleMethod(this Type res, string visitor, Type helper)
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

	internal static MethodInfo FindSingleMethod(this Type instance, string visitor, Type[] res)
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

	internal static MethodInfo FindSingleMethod(this Type var1, string connection, int dic_max)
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

	private static Texture2D TrimTransparentBorder(Texture2D value, float caller = 0.2f, int serv = 1)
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

	internal static Texture2D SolidColorTexture(Color init)
	{
		if (sharedColorTexture == null)
		{
			sharedColorTexture = new Texture2D(1, 1, TextureFormat.RGBAFloat, mipChain: false)
			{
				filterMode = FilterMode.Point,
				anisoLevel = 0
			};
		}
		sharedColorTexture.SetPixel(0, 0, init);
		sharedColorTexture.Apply();
		return sharedColorTexture;
	}

	internal static CachedIcon TrimmedIcon(string setup, string token, string comp = "")
	{
		Texture2D i = null;
		GUIContent gUIContent = EditorGUIUtility.IconContent(setup);
		if (gUIContent != null && gUIContent.image != null)
		{
			i = TrimTransparentBorder(gUIContent.image as Texture2D);
		}
		return new CachedIcon(i, token, comp);
	}

	internal static VRCContactSender CopyToContactSender(this VRCContactReceiver def, GameObject vis)
	{
		VRCContactSender vRCContactSender = Undo.AddComponent<VRCContactSender>(vis);
		new ShapeSnapshot(def).Apply(vRCContactSender);
		vRCContactSender.collisionTags = def.collisionTags;
		vRCContactSender.rootTransform = def.rootTransform;
		if (vRCContactSender.rootTransform == vRCContactSender.transform)
		{
			vRCContactSender.rootTransform = null;
		}
		return vRCContactSender;
	}

	internal static VRCContactSender CopyToContactSender(this VRCPhysBoneCollider v, GameObject ivk)
	{
		VRCContactSender vRCContactSender = Undo.AddComponent<VRCContactSender>(ivk);
		new ShapeSnapshot(v).Apply(vRCContactSender);
		vRCContactSender.rootTransform = v.rootTransform;
		if (vRCContactSender.rootTransform == vRCContactSender.transform)
		{
			vRCContactSender.rootTransform = null;
		}
		return vRCContactSender;
	}

	internal static VRCContactReceiver CopyToContactReceiver(this VRCContactSender i, GameObject vis)
	{
		VRCContactReceiver vRCContactReceiver = Undo.AddComponent<VRCContactReceiver>(vis);
		new ShapeSnapshot(i).Apply(vRCContactReceiver);
		vRCContactReceiver.collisionTags = i.collisionTags;
		vRCContactReceiver.rootTransform = i.rootTransform;
		if (vRCContactReceiver.rootTransform == vRCContactReceiver.transform)
		{
			vRCContactReceiver.rootTransform = null;
		}
		return vRCContactReceiver;
	}

	internal static VRCContactReceiver CopyToContactReceiver(this VRCPhysBoneCollider init, GameObject vis)
	{
		VRCContactReceiver vRCContactReceiver = Undo.AddComponent<VRCContactReceiver>(vis);
		new ShapeSnapshot(init).Apply(vRCContactReceiver);
		vRCContactReceiver.rootTransform = init.rootTransform;
		if (vRCContactReceiver.rootTransform == vRCContactReceiver.transform)
		{
			vRCContactReceiver.rootTransform = null;
		}
		return vRCContactReceiver;
	}

	internal static VRCPhysBoneCollider CopyToPhysBoneCollider(this VRCContactReceiver task, GameObject cfg)
	{
		VRCPhysBoneCollider vRCPhysBoneCollider = Undo.AddComponent<VRCPhysBoneCollider>(cfg);
		new ShapeSnapshot(task).Apply(vRCPhysBoneCollider);
		vRCPhysBoneCollider.rootTransform = task.rootTransform;
		if (vRCPhysBoneCollider.rootTransform == vRCPhysBoneCollider.transform)
		{
			vRCPhysBoneCollider.rootTransform = null;
		}
		return vRCPhysBoneCollider;
	}

	internal static VRCPhysBoneCollider CopyToPhysBoneCollider(this VRCContactSender first, GameObject ivk)
	{
		VRCPhysBoneCollider vRCPhysBoneCollider = Undo.AddComponent<VRCPhysBoneCollider>(ivk);
		new ShapeSnapshot(first).Apply(vRCPhysBoneCollider);
		vRCPhysBoneCollider.rootTransform = first.rootTransform;
		if (vRCPhysBoneCollider.rootTransform == vRCPhysBoneCollider.transform)
		{
			vRCPhysBoneCollider.rootTransform = null;
		}
		return vRCPhysBoneCollider;
	}

	internal static void GetPopulatedPlayableLayers(VRCAvatarDescriptor value, ref string[] token, ref int[] res)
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
			if (value.TryGetAnimatorController((VRCAvatarDescriptor.AnimLayerType)num, out var _))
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

	internal static bool TryGetAnimatorController(this VRCAvatarDescriptor config, VRCAvatarDescriptor.AnimLayerType caller, out AnimatorController tag)
	{
		tag = (from l in config.baseAnimationLayers.Concat(config.specialAnimationLayers)
			where l.type == caller
			select l.animatorController).FirstOrDefault() as AnimatorController;
		return tag != null;
	}

	internal static bool CycleToggleState(byte[] info, int vis_end, bool moverole = true)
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
}
