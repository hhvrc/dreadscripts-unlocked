using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.AnimatedValues;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEditorInternal;
using UnityEngine;
using UnityEngine.Animations;
using VRC.SDK3.Avatars.Components;
using VRC.SDK3.Avatars.ScriptableObjects;
using VRC.SDK3.Dynamics.Contact.Components;
using VRC.SDK3.Dynamics.PhysBone.Components;

namespace DreadScripts.ControllerEditor;

internal static class EditorUtils
{
	internal sealed class Contents
	{
		internal readonly GUIContent simpleMode = new GUIContent(EditorGUIUtility.IconContent("Prefab Icon"))
		{
			tooltip = "Simple Mode"
		};

		internal readonly GUIContent advancedMode = new GUIContent(EditorGUIUtility.IconContent("GameObject Icon"))
		{
			tooltip = "Advanced Mode"
		};

		internal readonly GUIContent defaultMergeClip = new GUIContent(EditorGUIUtility.IconContent("NetworkStartPosition Icon"))
		{
			tooltip = "Default Merge Clip"
		};

		internal readonly GUIContent defaultReplaceClip = new GUIContent(EditorGUIUtility.IconContent("CompositeCollider2D Icon"))
		{
			tooltip = "Default Replace Clip"
		};

		internal readonly GUIContent keyframeSemiSelected = EditorGUIUtility.IconContent("curvekeyframesemiselectedoverlay");

		internal readonly GUIContent keyframeWeighted = EditorGUIUtility.IconContent("curvekeyframeweighted");

		internal readonly GUIContent linear = new GUIContent(EditorGUIUtility.IconContent("EditCollider"))
		{
			tooltip = "Linear"
		};

		internal readonly GUIContent loopingClip = new GUIContent(EditorGUIUtility.IconContent("preAudioLoopOff"))
		{
			tooltip = "Looping Clip"
		};

		internal readonly GUIContent copy = new GUIContent(EditorGUIUtility.IconContent("SaveActive"))
		{
			tooltip = "Copy"
		};

		internal readonly GUIContent paste = new GUIContent(EditorGUIUtility.IconContent("Clipboard"))
		{
			tooltip = "Paste"
		};

		internal readonly GUIContent restoreDefaults = new GUIContent(EditorGUIUtility.IconContent("Refresh"))
		{
			tooltip = "Restore Defaults"
		};

		internal readonly GUIContent animatorStates = new GUIContent(EditorGUIUtility.IconContent("AnimatorState Icon"))
		{
			tooltip = "Animator States"
		};

		internal readonly GUIContent switchLayer = new GUIContent(EditorGUIUtility.IconContent("UnityEditor.VersionControl"))
		{
			tooltip = "Switch"
		};

		internal readonly GUIContent separate = new GUIContent(EditorGUIUtility.IconContent("BlendTree Icon"))
		{
			tooltip = "Separate"
		};

		internal readonly GUIContent merge = new GUIContent(EditorGUIUtility.IconContent("AnimatorStateTransition Icon"))
		{
			tooltip = "Merge"
		};

		internal readonly GUIContent shared = new GUIContent(EditorGUIUtility.IconContent("Animation.Record"))
		{
			tooltip = "Shared?"
		};

		internal readonly GUIContent animationClip = new GUIContent(EditorGUIUtility.IconContent("Animation.Play"))
		{
			tooltip = "Animation Clip"
		};

		internal readonly GUIContent removeCondition = new GUIContent(EditorGUIUtility.IconContent("Toolbar Minus"))
		{
			tooltip = "Remove Condition"
		};

		internal readonly GUIContent deselect = new GUIContent(EditorGUIUtility.IconContent("winbtn_win_close"))
		{
			tooltip = "Deselect"
		};

		internal readonly GUIContent settings = new GUIContent(EditorGUIUtility.IconContent("_Popup"))
		{
			tooltip = "Settings"
		};

		internal readonly GUIContent blendTrees = new GUIContent(EditorGUIUtility.IconContent("BlendTree Icon"))
		{
			tooltip = "BlendTrees"
		};

		internal readonly GUIContent stateMachines = new GUIContent(EditorGUIUtility.IconContent("AnimatorStateMachine Icon"))
		{
			tooltip = "StateMachines"
		};

		internal readonly GUIContent stateMachineBehaviours = new GUIContent(EditorGUIUtility.IconContent("dll Script Icon"))
		{
			tooltip = "StateMachine Behaviors"
		};

		internal readonly GUIContent transitions = new GUIContent(EditorGUIUtility.IconContent("AnimatorStateTransition Icon"))
		{
			tooltip = "Transitions"
		};

		internal readonly Texture bodySilhouette = EditorGUIUtility.IconContent("BodySilhouette").image;

		internal readonly Texture trash = EditorGUIUtility.IconContent("TreeEditor.Trash").image;

		internal readonly GUIContent invalidPattern = new GUIContent(EditorGUIUtility.IconContent("CollabError"))
		{
			tooltip = "Invalid Pattern"
		};

		internal readonly GUIContent folderOpened = EditorGUIUtility.IconContent("FolderOpened Icon");

		internal readonly GUIContent removeElement = new GUIContent(EditorGUIUtility.IconContent("Toolbar Minus"))
		{
			tooltip = "Remove element from list"
		};

		internal readonly GUIContent[] animatorElementTypes;

		internal readonly CachedTextureContent updateAvailable = CachedIcon("CollabConflict Icon", "ds-icon-updateAvailable", "Update Available");

		internal readonly CachedTextureContent reset = CachedIcon("Refresh", "ds-icon-refresh", "Reset");

		internal readonly CachedTextureContent announcement = CachedIcon("console.infoicon.sml", "ds-icon-announcement");

		internal readonly CachedTextureContent warning = CachedIcon("console.warnicon.sml", "ds-icon-warning");

		internal readonly CachedTextureContent note = CachedIcon("console.warnicon.inactive.sml", "ds-icon-note");

		internal readonly CachedTextureContent error = CachedIcon("console.erroricon.sml", "ds-icon-error");

		internal readonly CachedTextureContent hamburgerMenu = CachedIcon("VerticalLayoutGroup Icon", "ds-icon-hamMenu");

		internal readonly CachedTextureContent ping = CachedIcon("Lightmapping", "ds-icon-light", "Ping");

		internal readonly CachedTextureContent help = CachedIcon("_Help", "ds-icon-help");

		internal readonly CachedTextureContent visible = CachedIcon("scenevis_visible_hover", "ds-icon-visible", "Visible");

		internal readonly CachedTextureContent hidden = CachedIcon("scenevis_hidden_hover", "ds-icon-hidden", "Hidden");

		internal readonly CachedTextureContent mirror = CachedIcon("Mirror", "ds-icon-mirror", "Mirror");

		internal readonly GUIContent upToDate = IconContent("TestPassed", "Up to Date!");

		internal readonly GUIContent inspectorWindow = IconContent("UnityEditor.InspectorWindow");

		internal readonly GUIContent selectFolder = IconContent("FolderOpened Icon", "Select a folder");

		internal readonly GUIContent edit = IconContent("editicon.sml");

		internal readonly GUIContent settingsGear = IconContent("settings");

		internal readonly GUIContent selectable = IconContent("Selectable Icon");

		internal readonly GUIContent eyeDropper = IconContent("eyeDropper.Large");

		internal readonly GUIContent removeSelection = IconContent("Toolbar Minus", "Remove selection from list");

		internal readonly GUIContent create = IconContent("CollabCreate Icon");

		internal readonly GUIContent addNew = IconContent("d_CreateAddNew@2x");

		internal readonly GUIContent lockOff = IconContent("IN LockButton");

		internal readonly GUIContent lockOn = IconContent("IN LockButton on");

		internal readonly GUIContent pickable = IconContent("d_scenepicking_pickable_hover@2x");

		internal readonly GUIContent notPickable = IconContent("d_scenepicking_notpickable@2x");

		internal readonly GUIContent customTool = IconContent("d_CustomTool@2x");

		internal readonly GUIContent close = IconContent("winbtn_win_close");

		internal readonly GUIContent search = IconContent("Search Icon");

		internal readonly GUIContent blendTree = IconContent("BlendTree Icon");

		internal readonly GUIContent findDependencies = IconContent("UnityEditor.FindDependencies");

		internal readonly GUIContent sceneHierarchy = IconContent("UnityEditor.SceneHierarchyWindow");

		internal readonly GUIContent folderAdded = IconContent("Collab.FolderAdded");

		internal readonly GUIContent sort = IconContent("AlphabeticalSorting", "Sort");

		internal Contents()
		{
			animatorElementTypes = new GUIContent[6] { stateMachines, animatorStates, transitions, blendTrees, stateMachineBehaviours, animationClip };
		}
	}

	internal class Styles
	{
		internal MethodInfo textFieldDropDown;

		internal readonly GUIStyle centeredMiniLabel = new GUIStyle(EditorStyles.miniLabel)
		{
			alignment = TextAnchor.MiddleCenter
		};

		internal readonly GUIStyle linkLabel = new GUIStyle(GUI.skin.label)
		{
			normal = 
			{
				textColor = Color.cyan
			},
			hover = 
			{
				textColor = Color.cyan
			}
		};

		internal readonly GUIStyle centeredIcon = new GUIStyle
		{
			margin = new RectOffset(4, 4, 4, 4),
			alignment = TextAnchor.MiddleCenter
		};

		internal readonly GUIContent remove = new GUIContent(EditorGUIUtility.IconContent("TreeEditor.Trash"))
		{
			tooltip = "Remove"
		};

		internal readonly GUIContent behaviours = new GUIContent("B", "Behaviours");

		internal readonly GUIContent writeDefaults = new GUIContent("WD", "Write Defaults");

		internal readonly GUIStyle paddedBox = new GUIStyle
		{
			padding = new RectOffset(2, 2, 2, 2),
			margin = new RectOffset()
		};

		internal readonly GUIStyle dropDownButton = new GUIStyle(GUI.skin.GetStyle("DropDownButton"))
		{
			alignment = TextAnchor.MiddleLeft,
			contentOffset = new Vector2(2.5f, 0f),
			fixedHeight = 0f
		};

		internal readonly GUIStyle footerButton = GUI.skin.GetStyle("RL FooterButton");

		internal readonly GUIStyle inlineNoteRight;

		internal readonly GUIStyle inlineNoteLeft;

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

		internal readonly GUIStyle centeredTitle = new GUIStyle(GUI.skin.label)
		{
			alignment = TextAnchor.MiddleCenter,
			richText = true,
			fontStyle = FontStyle.Bold,
			fontSize = 18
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

		internal readonly GUIStyle compactButton = new GUIStyle(GUI.skin.button)
		{
			padding = new RectOffset(0, 0, 2, 2)
		};

		internal readonly GUIStyle wrappedRichLabel = new GUIStyle(GUI.skin.label)
		{
			richText = true,
			wordWrap = true
		};

		internal readonly GUIStyle wrappedBoldRichLabel = new GUIStyle(GUI.skin.label)
		{
			fontStyle = FontStyle.Bold,
			richText = true,
			wordWrap = true
		};

		internal readonly GUIStyle largeButton = new GUIStyle(GUI.skin.button)
		{
			fontSize = 14,
			fixedHeight = 30f
		};

		internal readonly GUIStyle hugeButton = new GUIStyle(GUI.skin.button)
		{
			fontSize = 18,
			fixedHeight = 40f,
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

		internal readonly GUIStyle richTextArea = new GUIStyle(GUI.skin.textArea)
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

		internal readonly GUIStyle miniNote = new GUIStyle(EditorStyles.miniLabel)
		{
			alignment = TextAnchor.MiddleLeft,
			richText = true,
			contentOffset = new Vector2(-3f, 3f)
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

		internal readonly GUIStyle accentLinkLabel = new GUIStyle(GUI.skin.label)
		{
			alignment = TextAnchor.MiddleLeft,
			richText = true,
			name = "Toggle",
			hover = 
			{
				textColor = accentColor
			}
		};

		[SpecialName]
		internal MethodInfo TextFieldDropDown()
		{
			return textFieldDropDown ?? (textFieldDropDown = typeof(EditorGUILayout).GetMethods(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic).First((MethodInfo m) => m.Name == "TextFieldDropDown" && m.GetParameters().Length == 3));
		}

		internal Styles()
		{
			inlineNoteRight = new GUIStyle(noteRight)
			{
				contentOffset = new Vector2(-2.5f, 0f),
				normal = 
				{
					textColor = (EditorGUIUtility.isProSkin ? Color.gray : Grey(91f))
				}
			};
			inlineNoteLeft = new GUIStyle(inlineNoteRight)
			{
				alignment = TextAnchor.MiddleLeft,
				contentOffset = new Vector2(2.5f, 0f),
				normal = 
				{
					textColor = (EditorGUIUtility.isProSkin ? Color.gray : Grey(91f))
				}
			};
		}
	}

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

		private readonly int controlId = GUIUtility.GetControlID("ResizeStateControlID".GetHashCode(), FocusType.Passive);

		public Action onResize;

		public float left;

		public float right;

		public float top;

		public float bottom;

		private bool _RulesObserver;

		private bool isDoubleClick;

		[SpecialName]
		public bool ResolveError()
		{
			return _RulesObserver;
		}

		[SpecialName]
		public void ListError(bool isinit)
		{
			if (_RulesObserver == isinit)
			{
				return;
			}
			_RulesObserver = isinit;
			if (isinit)
			{
				if (left != 0f)
				{
					right = left;
				}
				else if (right != 0f)
				{
					left = right;
				}
				else if (top != 0f)
				{
					bottom = top;
				}
				else if (bottom != 0f)
				{
					top = bottom;
				}
			}
		}

		public ResizeHandle(bool usekey = false)
		{
			_RulesObserver = usekey;
		}

		public void Reset()
		{
			left = 0f;
			right = 0f;
			top = 0f;
			bottom = 0f;
			onResize?.Invoke();
		}

		public Rect Apply(Rect config, PositionFlag pred = PositionFlag.Middle, Rect field = default(Rect))
		{
			if (field == default(Rect))
			{
				field = new Rect(-1f, -1f, -1f, -1f);
			}
			bool flag = field.x != -1f && field.width != -1f;
			bool flag2 = field.y != -1f && field.height != -1f;
			float num = 10f;
			float num2 = config.width + left + right;
			float num3 = config.height + top + bottom;
			float num4 = config.x - (num2 - config.width) * GetHorizontalPivot(pred);
			float num5 = config.y - (config.height + top + bottom - config.height) * GetVerticalPivot(pred);
			config.x = (flag ? Mathf.Clamp(num4, field.x, field.x + field.width - num) : num4);
			config.width = (flag ? Mathf.Clamp(num2, num, field.width - config.x) : num2);
			config.y = (flag2 ? Mathf.Clamp(num5, field.y, field.y + field.height - num) : num5);
			config.height = (flag2 ? Mathf.Clamp(num3, num, field.height - config.y) : num3);
			return config;
		}

		public void DoResizeHandles(Rect info, PositionFlag pol = PositionFlag.Right | PositionFlag.Left, PositionFlag comp = PositionFlag.Middle, float param2 = 4f)
		{
			Event current = Event.current;
			if (isDoubleClick && current.type == EventType.MouseUp)
			{
				if (GUIUtility.hotControl == controlId)
				{
					GUIUtility.hotControl = 0;
				}
				Reset();
				current.Use();
				isDoubleClick = false;
			}
			float num = param2 * 2f;
			ResizeZone[] array = new ResizeZone[8]
			{
				new ResizeZone
				{
					position = PositionFlag.Left,
					index = 0,
					rect = new Rect(info.x - param2, info.y + param2, num, info.height - num)
				},
				new ResizeZone
				{
					position = PositionFlag.TopLeft,
					index = 1,
					rect = new Rect(info.x - param2, info.y - param2, num, num)
				},
				new ResizeZone
				{
					position = PositionFlag.Top,
					index = 2,
					rect = new Rect(info.x + param2, info.y - param2, info.width - num, num)
				},
				new ResizeZone
				{
					position = PositionFlag.TopRight,
					index = 3,
					rect = new Rect(info.x + info.width - param2, info.y - param2, num, num)
				},
				new ResizeZone
				{
					position = PositionFlag.Right,
					index = 4,
					rect = new Rect(info.x + info.width - param2, info.y + param2, num, info.height - num)
				},
				new ResizeZone
				{
					position = PositionFlag.BottomRight,
					index = 5,
					rect = new Rect(info.x + info.width - param2, info.y + info.height - param2, num, num)
				},
				new ResizeZone
				{
					position = PositionFlag.Bottom,
					index = 6,
					rect = new Rect(info.x + param2, info.y + info.height - param2, info.width - num, num)
				},
				new ResizeZone
				{
					position = PositionFlag.BottomLeft,
					index = 7,
					rect = new Rect(info.x - param2, info.y + info.height - param2, num, num)
				}
			};
			bool flag = current.button == 0;
			ResizeZone[] array2 = array;
			for (int i = 0; i < array2.Length; i++)
			{
				ResizeZone resizeZone = array2[i];
				if ((resizeZone.position & pol) < resizeZone.position)
				{
					continue;
				}
				PositionFlag position = resizeZone.position;
				if (position > PositionFlag.Bottom)
				{
					if (position <= PositionFlag.TopLeft)
					{
						if (position == PositionFlag.TopRight)
						{
							goto IL_0347;
						}
						if (position == PositionFlag.TopLeft)
						{
							goto IL_0339;
						}
					}
					else
					{
						if (position == PositionFlag.BottomRight)
						{
							goto IL_0339;
						}
						if (position == PositionFlag.BottomLeft)
						{
							goto IL_0347;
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
						goto IL_036f;
					default:
						continue;
					}
				}
				MouseCursor pred = MouseCursor.Arrow;
				goto IL_0372;
				IL_0339:
				pred = MouseCursor.ResizeUpLeft;
				goto IL_0372;
				IL_0347:
				pred = MouseCursor.ResizeUpRight;
				goto IL_0372;
				IL_036f:
				pred = MouseCursor.ResizeHorizontal;
				goto IL_0372;
				IL_0372:
				AddCursorRect(resizeZone.rect, pred);
				Rect rect = resizeZone.rect;
				if (isUnity2022)
				{
					rect.y += 46f;
				}
				if (flag && current.type == EventType.MouseDown && rect.Contains(current.mousePosition))
				{
					if (current.clickCount == 2)
					{
						isDoubleClick = true;
					}
					activeZoneIndex = resizeZone.index;
					GUIUtility.hotControl = controlId;
					lastMousePosition = GUIUtility.GUIToScreenPoint(current.mousePosition);
					current.Use();
				}
			}
			if (current.type != EventType.MouseDrag || GUIUtility.hotControl != controlId)
			{
				return;
			}
			PositionFlag position2 = array[activeZoneIndex].position;
			Vector2 vector = GUIUtility.GUIToScreenPoint(current.mousePosition) - lastMousePosition;
			if (isDoubleClick)
			{
				if (!(vector.sqrMagnitude > new Vector2(15f, 15f).sqrMagnitude))
				{
					return;
				}
				isDoubleClick = false;
			}
			if (vector != Vector2.zero)
			{
				if (position2 <= PositionFlag.Bottom)
				{
					switch (position2)
					{
					default:
						bottom += vector.y;
						if (ResolveError())
						{
							if (!comp.HasFlag(PositionFlag.Left))
							{
								left += vector.y;
							}
							else
							{
								right += vector.y;
							}
						}
						break;
					case PositionFlag.Right:
						right += vector.x;
						if (ResolveError())
						{
							if (comp.HasFlag(PositionFlag.Bottom))
							{
								top += vector.x;
							}
							else
							{
								bottom += vector.x;
							}
						}
						break;
					case PositionFlag.Left:
						left -= vector.x;
						if (ResolveError())
						{
							if (comp.HasFlag(PositionFlag.Bottom))
							{
								top -= vector.x;
							}
							else
							{
								bottom -= vector.x;
							}
						}
						break;
					case PositionFlag.Middle:
					case PositionFlag.Middle | PositionFlag.Right:
						break;
					}
				}
				else
				{
					switch (position2)
					{
					case PositionFlag.TopLeft:
						left -= vector.x;
						if (!ResolveError())
						{
							top -= vector.y;
						}
						else if (comp.HasFlag(PositionFlag.Bottom))
						{
							top -= vector.x;
						}
						else
						{
							bottom -= vector.x;
						}
						break;
					case PositionFlag.TopRight:
						right += vector.x;
						if (ResolveError())
						{
							if (!comp.HasFlag(PositionFlag.Left))
							{
								left -= vector.y;
							}
							else
							{
								right -= vector.y;
							}
						}
						else
						{
							top -= vector.y;
						}
						break;
					case PositionFlag.BottomRight:
						right += vector.x;
						if (ResolveError())
						{
							if (comp.HasFlag(PositionFlag.Top))
							{
								bottom += vector.x;
							}
							else
							{
								top += vector.x;
							}
						}
						else
						{
							bottom += vector.y;
						}
						break;
					case PositionFlag.BottomLeft:
						left -= vector.x;
						if (ResolveError())
						{
							if (comp.HasFlag(PositionFlag.Bottom))
							{
								top += vector.x;
							}
							else
							{
								bottom += vector.x;
							}
						}
						else
						{
							bottom += vector.y;
						}
						break;
					}
				}
				onResize?.Invoke();
			}
			lastMousePosition = GUIUtility.GUIToScreenPoint(current.mousePosition);
		}

		public static float GetHorizontalPivot(PositionFlag res, bool evaluateivk = false)
		{
			if (evaluateivk)
			{
				if (res.PrintPage())
				{
					return 0f;
				}
				if (res.SearchPage())
				{
					return 1f;
				}
			}
			else
			{
				if (res.PrintPage())
				{
					return 1f;
				}
				if (res.SearchPage())
				{
					return 0f;
				}
			}
			return 0.5f;
		}

		public static float GetVerticalPivot(PositionFlag i, bool forceattr = false)
		{
			bool flag = i.RevertPage();
			bool flag2 = i.OrderResolver();
			if (forceattr)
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

		public SceneViewPanel(SceneView res, string col, float pool = 200f, float item2 = 20f, PositionFlag v3 = PositionFlag.BottomRight, ResizeHandle v4 = null)
			: this(res, pool, item2 + 40f, v3, v4)
		{
			GUILayout.Label(col, styles().centeredBoldRichLabel);
			Separator(2, 0);
		}

		public SceneViewPanel(SceneView key, float map, float serv = 20f, PositionFlag config2 = PositionFlag.BottomRight, ResizeHandle ident3 = null)
		{
			Handles.BeginGUI();
			Rect rect = key.SortQueue();
			Rect field = new Rect(rect)
			{
				x = rect.x + 4f,
				y = rect.y + 4f,
				width = rect.width - 8f,
				height = rect.height - 8f
			};
			Rect rect2 = GetAnchoredRect(rect, map, serv, config2, widthIsPercentage);
			if (ident3 != null)
			{
				rect2 = ident3.Apply(rect2, config2, field);
				ident3.DoResizeHandles(rect2, config2.CompareResolver(loadreg: true));
			}
			area = SetResolver(rect2);
			if (isUnity2022)
			{
				area.y += 46f;
			}
			GUILayout.BeginArea(area);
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

		private static Rect GetAnchoredRect(Rect info, float token, float pool = 20f, PositionFlag ivk2 = PositionFlag.Bottom, bool testreg3 = false)
		{
			Rect result = info;
			info.x += 4f;
			info.width -= 8f;
			float num = (testreg3 ? (token * info.width / 100f) : token);
			bool flag = ivk2.PrintPage();
			bool num2 = ivk2.SearchPage();
			bool flag2 = ivk2.RevertPage();
			bool flag3 = ivk2.OrderResolver();
			float x = (num2 ? info.x : (flag ? (info.x + info.width - num) : (info.x + info.width / 2f - num / 2f)));
			float y = (flag2 ? info.y : (flag3 ? (info.y + info.height - pool) : (info.y + info.height / 2f - pool / 2f)));
			result.x = x;
			result.y = y;
			result.width = num;
			result.height = pool;
			return result;
		}
	}

	internal enum WriteDefaultSetSettings
	{
		Off,
		On,
		Automatic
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

	internal struct HandleSphere
	{
		internal string label;

		internal GUIStyle labelStyle;

		internal Vector3 position;

		internal Quaternion m_ExpressionObserver;

		internal Vector3 systemObserver;

		internal float size;

		internal float[] m_FilterObserver;

		internal int controlId;

		internal Action onClick;

		internal Func<HandleSphere, float[]> distanceFunc;

		internal Action<HandleSphere> onDraw;

		private static object TestCandidate;

		internal static HandleSphere Create(Vector3 spec, string token = "", float helper = 0.05f, int version_visitor2 = -1, Action map3 = null)
		{
			return new HandleSphere
			{
				onDraw = DrawDefault,
				labelStyle = new GUIStyle(EditorStyles.boldLabel),
				distanceFunc = (HandleSphere sc) => new float[1] { HandleUtility.DistanceToCircle(sc.position, sc.size / 2f) },
				position = spec,
				size = helper,
				label = token,
				controlId = version_visitor2,
				onClick = map3
			};
		}

		internal void Draw()
		{
			onDraw(this);
		}

		internal float[] GetDistances()
		{
			return distanceFunc(this);
		}

		internal static void DrawDefault(HandleSphere config)
		{
			Handles.SphereHandleCap(config.controlId, config.position, Quaternion.identity, config.size, EventType.Repaint);
			if (!string.IsNullOrWhiteSpace(config.label))
			{
				CreateQueue(config.label, config.position, config.size, config.labelStyle);
			}
		}

		internal static bool IncludeCandidate()
		{
			return TestCandidate == null;
		}
	}

	[DefaultMember("Item")]
	internal readonly struct ExporterObserver
	{
		private readonly string m_IdentifierObserver;

		private readonly Dictionary<string, RegistryObserver> m_AttrObserver;

		internal readonly bool _DispatcherObserver;

		internal static object MapCandidate;

		internal ExporterObserver(string ident)
		{
			m_IdentifierObserver = ident;
			MatchCollection matchCollection = Regex.Matches(ident, "\"(.*?)\":(?:(?:\"(.*?)\")|(?:(.*?)[,}]))");
			int count = matchCollection.Count;
			if (count == 0)
			{
				_DispatcherObserver = true;
				m_AttrObserver = null;
				return;
			}
			_DispatcherObserver = false;
			m_AttrObserver = new Dictionary<string, RegistryObserver>();
			for (int i = 0; i < count; i++)
			{
				Match match = matchCollection[i];
				string value = match.Groups[1].Value;
				string value2 = match.Groups[2].Value;
				if (string.IsNullOrWhiteSpace(value2))
				{
					value2 = match.Groups[3].Value;
				}
				if (!string.IsNullOrEmpty(value))
				{
					m_AttrObserver[value] = new RegistryObserver(value2);
				}
			}
		}

		[SpecialName]
		internal RegistryObserver UpdateError(string def)
		{
			m_AttrObserver.TryGetValue(def, out var value);
			return value;
		}

		public override string ToString()
		{
			return m_IdentifierObserver;
		}

		public string AssetError(bool isident)
		{
			if (isident)
			{
				StringBuilder stringBuilder = new StringBuilder();
				stringBuilder.AppendLine("{");
				foreach (KeyValuePair<string, RegistryObserver> item in m_AttrObserver)
				{
					stringBuilder.AppendLine($"{item.Key}: {item.Value},");
				}
				stringBuilder.Append("}");
				return stringBuilder.ToString();
			}
			return ToString();
		}

		internal static bool AddCandidate()
		{
			return MapCandidate == null;
		}
	}

	internal readonly struct RegistryObserver
	{
		internal readonly string _TagObserver;

		internal readonly string importerObserver;

		internal readonly bool _RequestObserver;

		internal readonly float _PrinterObserver;

		internal readonly bool m_WriterObserver;

		internal static object NewCandidate;

		internal RegistryObserver(string ident)
		{
			_TagObserver = ident;
			m_WriterObserver = true;
			if (ident.Length <= 1)
			{
				importerObserver = ident;
			}
			else if (ident.StartsWith("\"") && ident.EndsWith("\""))
			{
				importerObserver = ((ident.Length == 2) ? string.Empty : ident.Substring(1, ident.Length - 2));
			}
			else
			{
				importerObserver = ident;
			}
			_RequestObserver = importerObserver.ToLower() == "true";
			float.TryParse(importerObserver, out _PrinterObserver);
		}

		public override string ToString()
		{
			return importerObserver;
		}

		public static implicit operator string(RegistryObserver param)
		{
			return param.importerObserver;
		}

		public static implicit operator bool(RegistryObserver reference)
		{
			return reference._RequestObserver;
		}

		public static implicit operator float(RegistryObserver setup)
		{
			return setup._PrinterObserver;
		}

		internal static bool LoginCandidate()
		{
			return NewCandidate == null;
		}
	}

	internal enum PathOption
	{
		Normal,
		ForceFolder,
		ForceFile
	}

	internal enum PlaneAxis
	{
		None,
		YZ,
		XZ,
		XY
	}

	internal struct ControllerPicker
	{
		internal VRCAvatarDescriptor avatar;

		internal VRCAvatarDescriptor.AnimLayerType layerType;

		internal bool useAvatarLayer;

		internal UnityEditor.Animations.AnimatorController controller;

		internal ValidationResult validation;

		internal bool allowNull;

		internal static object AssetCandidate;

		[SpecialName]
		internal bool IsValid()
		{
			return validation.isValid;
		}

		internal ControllerPicker Set(VRCAvatarDescriptor value, VRCAvatarDescriptor.AnimLayerType token, bool dorole = false)
		{
			return Set(value, token, (value != null) ? value.GetPlayableLayerController(token) : null, dorole);
		}

		internal ControllerPicker Set(VRCAvatarDescriptor spec, VRCAvatarDescriptor.AnimLayerType connection, UnityEditor.Animations.AnimatorController pool, bool isdef2 = false)
		{
			validation = new ValidationResult(isparam: false, "Unknown Error");
			avatar = spec;
			layerType = connection;
			useAvatarLayer = true;
			allowNull = isdef2;
			return Set(pool, isdef2);
		}

		internal ControllerPicker Set(UnityEditor.Animations.AnimatorController task, bool istoken = false)
		{
			validation = new ValidationResult(isparam: false, "Unknown Error");
			allowNull = istoken;
			controller = task;
			return this;
		}

		internal ControllerPicker Process()
		{
			if (useAvatarLayer && avatar == null)
			{
				validation = new ValidationResult(isparam: false, "Avatar is not set (Null)");
				return this;
			}
			if (controller == null && !allowNull)
			{
				validation = (useAvatarLayer ? new ValidationResult(isparam: false, $"{layerType} Controller was not found") : new ValidationResult(isparam: false, "Controller is not set (Null)"));
				return this;
			}
			validation = new ValidationResult(isparam: true, "Check is valid");
			return this;
		}

		internal void Draw(Action<UnityEditor.Animations.AnimatorController> last, string ord = null)
		{
			VRCAvatarDescriptor vRCAvatarDescriptor = avatar;
			bool flag = vRCAvatarDescriptor == null;
			VRCAvatarDescriptor.AnimLayerType m_AdvisorObserver = layerType;
			string text = m_AdvisorObserver.ToString();
			UnityEditor.Animations.AnimatorController animatorController = (flag ? null : vRCAvatarDescriptor.GetPlayableLayerController(m_AdvisorObserver));
			_ = animatorController != null;
			bool flag2 = useAvatarLayer && !flag && animatorController == controller;
			if (ord == null)
			{
				ord = (useAvatarLayer ? ("Target " + text + ":") : "Target Controller");
			}
			bool cfg;
			string b = (controller.IsMissing(out cfg) ? (cfg ? (flag2 ? ("[Avatar's " + text + " Is Missing!]") : "Controller Is Missing!") : "No Controller Selected") : (flag2 ? ("[Avatar's " + text + "]") : controller.name));
			ControllerPicker _FacadeObserver = this;
			PopRules(ord, b, controller, delegate(UnityEditor.Animations.AnimatorController c)
			{
				_FacadeObserver.OnControllerSelected(c, m_AdvisorObserver, last);
			}, validation, null, OnControllerCreated, allowNull);
		}

		private void OnControllerSelected(UnityEditor.Animations.AnimatorController spec, VRCAvatarDescriptor.AnimLayerType cfg, Action<UnityEditor.Animations.AnimatorController> template)
		{
			template(spec);
			if (useAvatarLayer && avatar != null && avatar.GetPlayableLayerController(cfg) == null)
			{
				VRCAvatarDescriptor prototypeObserver = avatar;
				GenericMenu genericMenu = new GenericMenu();
				genericMenu.AddItem(new GUIContent($"Set As Avatar's {cfg}?/Yes"), on: false, delegate
				{
					prototypeObserver.SetPlayableLayerController(cfg, spec);
				});
				genericMenu.ShowAsContext();
			}
		}

		private void OnControllerCreated(UnityEditor.Animations.AnimatorController def)
		{
			def.AddLayer("Base Layer");
			EditorUtility.SetDirty(def);
		}

		internal static bool SelectCandidate()
		{
			return AssetCandidate == null;
		}
	}

	internal struct ParameterCostTracker
	{
		internal VRCAvatarDescriptor avatar;

		internal bool useAvatar;

		internal VRCExpressionParameters parameters;

		internal int availableCost;

		internal int requestedCost;

		internal int remainingCost;

		internal bool isWithinLimit;

		internal bool allowNull;

		internal ValidationResult validation;

		internal List<(string, int)> costs;

		internal string tooltip;

		internal static object CompareCandidate;

		[SpecialName]
		internal bool IsValid()
		{
			return validation.isValid;
		}

		internal void Set(VRCAvatarDescriptor ident, VRCExpressionParameters pred, bool comparedic = false)
		{
			avatar = ident;
			useAvatar = true;
			Set(pred);
		}

		internal void Set(VRCExpressionParameters task, bool iscust = false)
		{
			parameters = task;
			Set();
		}

		internal void Set(bool isasset = false)
		{
			costs = new List<(string, int)>();
			tooltip = string.Empty;
			validation = new ValidationResult(isparam: false, "Unknown Error", -1);
			allowNull = isasset;
		}

		internal void AddCost(string def, IEnumerable<VRCExpressionParameters> selection, bool excludeproc = true)
		{
			if (excludeproc)
			{
				AddCost(def, selection.Sum((VRCExpressionParameters p) => p.CalcTotalCost()));
			}
		}

		internal void AddCost(string def, VRCExpressionParameters col, bool hasfilter = true)
		{
			if (hasfilter)
			{
				AddCost(def, col.CalcTotalCost());
			}
		}

		internal void AddCost(string res, IEnumerable<VRCExpressionParameters.Parameter> map, bool appendfield = true)
		{
			if (appendfield)
			{
				AddCost(res, map.Sum((VRCExpressionParameters.Parameter p) => VRCExpressionParameters.TypeCost(p.valueType)));
			}
		}

		internal void AddCost(string res, int length_counter, bool isfield = true)
		{
			if (isfield)
			{
				costs.Add((res, length_counter));
			}
		}

		internal void Process(bool willCreateIfNull = false)
		{
			if (useAvatar && avatar == null)
			{
				isWithinLimit = false;
				validation = new ValidationResult(isparam: false, "Avatar is not set (Null)");
				return;
			}
			if (parameters == null)
			{
				isWithinLimit = false;
				validation = new ValidationResult(isparam: false, "Expression Parameters is not set (Null)", 1);
				return;
			}
			availableCost = parameters.GetRemainingCost(includesecond: true, willCreateIfNull);
			requestedCost = costs.Sum(((string, int) c) => c.Item2);
			remainingCost = availableCost - requestedCost;
			isWithinLimit = remainingCost >= 0;
			validation = (isWithinLimit ? new ValidationResult(isparam: true, "Success") : new ValidationResult(isparam: false, $"Adding {requestedCost} bits of parameters would exceed the maximum parameters memory of ${MaxParameterCost()}", 2));
			tooltip = $"Remaining: {remainingCost}\n" + string.Join("\n", costs.Select(((string, int) c) => c.Item1));
		}

		internal void Draw(Action<VRCExpressionParameters> spec, string connection = "Target Parameters:")
		{
			bool flag = useAvatar && avatar != null && avatar.expressionParameters == parameters;
			bool cfg;
			string b = (parameters.IsMissing(out cfg) ? (cfg ? (flag ? "[Avatar's Parameters Are Missing!]" : "Parameters Are Missing!") : "No Parameters Selected") : ((useAvatar && flag) ? "[Avatar's Parameters]" : parameters.name));
			ParameterCostTracker objectObserver = this;
			PopRules(connection, b, parameters, delegate(VRCExpressionParameters p)
			{
				objectObserver.OnParametersSelected(p, spec);
			}, validation, DrawCounter, OnParametersCreated, allowNull);
		}

		internal void DrawWarning()
		{
			if (!IsValid())
			{
				GUILayout.Label(new GUIContent(contents().warning)
				{
					tooltip = validation.message
				}, styles().iconButton);
			}
		}

		private void DrawCounter()
		{
			using (new GUIColorScope(GUIColorScope.ColoringType.FG, isWithinLimit, validColor, warningColor))
			{
				GUILayout.Label(new GUIContent($"{requestedCost}/{availableCost}", tooltip), styles().noteRight, GUILayout.ExpandWidth(expand: false));
			}
		}

		private void OnParametersSelected(VRCExpressionParameters last, Action<VRCExpressionParameters> connection)
		{
			connection(last);
			if (useAvatar && avatar != null && avatar.expressionParameters == null)
			{
				VRCAvatarDescriptor valueObserver = avatar;
				GenericMenu genericMenu = new GenericMenu();
				genericMenu.AddItem(new GUIContent("Set As Avatar's Parameters?/Yes"), on: false, delegate
				{
					valueObserver.SetExpressionParameters(last);
				});
				genericMenu.ShowAsContext();
			}
		}

		private void OnParametersCreated(VRCExpressionParameters reference)
		{
			reference.parameters = Array.Empty<VRCExpressionParameters.Parameter>();
			EditorUtility.SetDirty(reference);
		}

		internal static bool PublishCandidate()
		{
			return CompareCandidate == null;
		}
	}

	internal struct MenuClipboardState
	{
		internal VRCAvatarDescriptor avatar;

		internal bool useAvatar;

		internal VRCExpressionsMenu targetMenu;

		internal VRCExpressionsMenu sourceMenu;

		internal bool useSourceMenu;

		internal List<VRCExpressionsMenu.Control> sourceControls;

		internal bool useSourceControls;

		internal int controlsToAdd;

		internal int availableSlots;

		internal int remainingSlots;

		internal bool isWithinLimit;

		internal ValidationResult validation;

		private Action<VRCExpressionsMenu> onMenuSelected;

		private static object CancelField;

		[SpecialName]
		internal bool IsValid()
		{
			return validation.isValid;
		}

		internal MenuClipboardState Set(VRCAvatarDescriptor def, VRCExpressionsMenu token, VRCExpressionsMenu serv = null)
		{
			avatar = def;
			useAvatar = true;
			return Set(token, serv);
		}

		internal MenuClipboardState Set(VRCAvatarDescriptor last, List<VRCExpressionsMenu.Control> cfg, VRCExpressionsMenu temp = null)
		{
			avatar = last;
			useAvatar = true;
			sourceControls = cfg;
			useSourceControls = true;
			if (cfg == null)
			{
				targetMenu = temp;
				return this;
			}
			return Set(cfg.Count, temp);
		}

		internal MenuClipboardState Set(VRCAvatarDescriptor task, int bend, VRCExpressionsMenu template = null)
		{
			avatar = task;
			useAvatar = true;
			return Set(bend, template);
		}

		internal MenuClipboardState Set(VRCExpressionsMenu last, VRCExpressionsMenu ivk = null)
		{
			sourceMenu = last;
			useSourceMenu = true;
			if (last.controls == null)
			{
				last.controls = new List<VRCExpressionsMenu.Control>();
				EditorUtility.SetDirty(last);
			}
			if (!(last != null))
			{
				targetMenu = ivk;
				return this;
			}
			return Set(last.controls, ivk);
		}

		internal MenuClipboardState Set(List<VRCExpressionsMenu.Control> first, VRCExpressionsMenu cust = null)
		{
			sourceControls = first;
			useSourceControls = true;
			if (first != null)
			{
				return Set(first.Count, cust);
			}
			targetMenu = cust;
			return this;
		}

		internal MenuClipboardState Set(int position_ident, VRCExpressionsMenu second)
		{
			controlsToAdd = position_ident;
			targetMenu = second;
			return this;
		}

		internal MenuClipboardState Process()
		{
			if (!useAvatar || !(avatar == null))
			{
				if (!useSourceMenu || !(sourceMenu == null))
				{
					if (!useSourceControls || sourceControls != null)
					{
						if (targetMenu == null)
						{
							isWithinLimit = false;
							validation = new ValidationResult(isparam: false, "Target Menu is not set (Null)")
							{
								errorCode = 3
							};
							return this;
						}
						availableSlots = 8 - targetMenu.controls.Count;
						remainingSlots = availableSlots - controlsToAdd;
						isWithinLimit = remainingSlots >= 0;
						validation = (isWithinLimit ? new ValidationResult(isparam: true, "Adding Controls Validated") : new ValidationResult(isparam: false, $"Adding {controlsToAdd} controls to {targetMenu.name} would exceed the 8 controls limit")
						{
							errorCode = 4
						});
						return this;
					}
					isWithinLimit = false;
					validation = new ValidationResult(isparam: false, "Source Controls are null")
					{
						errorCode = 2
					};
					return this;
				}
				isWithinLimit = false;
				validation = new ValidationResult(isparam: false, "Source Menu is not set (Null)")
				{
					errorCode = 1
				};
				return this;
			}
			isWithinLimit = false;
			validation = (false, "Avatar is not set (Null)");
			return this;
		}

		internal void Draw(Action<VRCExpressionsMenu> value, bool nocol = false, string filter = "Target Menu:")
		{
			onMenuSelected = value;
			bool flag = useAvatar && avatar != null && avatar.expressionsMenu == targetMenu;
			bool cfg;
			string b = (targetMenu.IsMissing(out cfg) ? (cfg ? (flag ? "[Avatar's Menu Is Missing!]" : "Menu Is Missing!") : "No Menu Selected") : (flag ? "[Avatar's Main Menu]" : targetMenu.name));
			PopRules(filter, b, targetMenu, OnMenuSelected, validation, DrawCounter, OnMenuCreated, nocol);
		}

		private void DrawCounter()
		{
			using (new GUIColorScope(GUIColorScope.ColoringType.FG, isWithinLimit, validColor, warningColor))
			{
				GUILayout.Label(new GUIContent($"{controlsToAdd}/{availableSlots}", $"Remaining: {remainingSlots}"), styles().noteRight, GUILayout.ExpandWidth(expand: false));
			}
			using (new EditorGUI.DisabledScope(targetMenu == null))
			{
				if (Button(new GUIContent(contents().sceneHierarchy)
				{
					tooltip = "Select Menu From TreeView"
				}, styles().iconButton))
				{
					MenuSelector.Open(targetMenu, OnMenuSelected, controlsToAdd);
				}
			}
		}

		private void OnMenuSelected(VRCExpressionsMenu info)
		{
			onMenuSelected(info);
			if (useAvatar && avatar != null && avatar.expressionsMenu == null)
			{
				VRCAvatarDescriptor m_ClientObserver = avatar;
				GenericMenu genericMenu = new GenericMenu();
				genericMenu.AddItem(new GUIContent("Set As Avatar's Main Menu?/Yes"), on: false, delegate
				{
					m_ClientObserver.SetExpressionsMenu(info);
				});
				genericMenu.ShowAsContext();
			}
		}

		private void OnMenuCreated(VRCExpressionsMenu init)
		{
			if (init.controls == null)
			{
				init.controls = new List<VRCExpressionsMenu.Control>();
				EditorUtility.SetDirty(init);
			}
		}

		internal static bool RestartField()
		{
			return CancelField == null;
		}
	}

	[Serializable]
	[CompilerGenerated]
	private sealed class _003C_003Ec
	{
		public static readonly _003C_003Ec m_ConfigObserver = new _003C_003Ec();

		public static Func<Keyframe, (float, float)> m_DescriptorObserver;

		public static Func<AnimatorStateTransition, string> templateObserver;

		public static Func<string, bool> messageObserver;

		public static Func<string, bool> collectionObserver;

		public static Func<int, bool> _ParserObserver;

		public static Func<ChildAnimatorState, AnimatorState> managerObserver;

		public static Func<ChildAnimatorStateMachine, AnimatorStateMachine> _ItemObserver;

		public static Func<object, bool> _SpecificationObserver;

		public static Func<Vector3, Vector3, Vector3> methodObserver;

		public static Func<ParameterInfo, Type> m_SchemaObserver;

		public static Func<Type, string> _BroadcasterObserver;

		public static Func<Type, string> m_ProxyObserver;

		public static Func<VRCAvatarDescriptor.CustomAnimLayer, RuntimeAnimatorController> m_StructObserver;

		public static Func<VRCExpressionParameters, bool> _ServiceObserver;

		public static Func<VRCExpressionParameters, IEnumerable<VRCExpressionParameters.Parameter>> _StateObserver;

		public static Func<VRCExpressionParameters.Parameter, bool> globalObserver;

		internal (float, float) CalculateSetter(Keyframe k)
		{
			return (k.time, k.value);
		}

		internal string TestSetter(AnimatorStateTransition t)
		{
			return t.name;
		}

		internal bool MapSetter(string s)
		{
			return s[0] == '_';
		}

		internal bool ValidateSetter(string s)
		{
			return s[0] != '_';
		}

		internal bool CustomizeSetter(int c)
		{
			return c == 0;
		}

		internal AnimatorState RateSetter(ChildAnimatorState cs)
		{
			return cs.state;
		}

		internal AnimatorStateMachine DestroySetter(ChildAnimatorStateMachine cm)
		{
			return cm.stateMachine;
		}

		internal bool GetSetter(object e)
		{
			return e == null;
		}

		internal Vector3 CalcSetter(Vector3 current, Vector3 vec)
		{
			return current + vec;
		}

		internal Type IncludeSetter(ParameterInfo p)
		{
			return p.ParameterType;
		}

		internal string RunSetter(Type ht)
		{
			return ht.Name;
		}

		internal string CloneSetter(Type ht)
		{
			return ht.Name;
		}

		internal RuntimeAnimatorController LoginSetter(VRCAvatarDescriptor.CustomAnimLayer l)
		{
			return l.animatorController;
		}

		internal bool ReflectSetter(VRCExpressionParameters p)
		{
			return p != null;
		}

		internal IEnumerable<VRCExpressionParameters.Parameter> DeleteSetter(VRCExpressionParameters p)
		{
			return p.parameters;
		}

		internal bool CreateSetter(VRCExpressionParameters.Parameter p)
		{
			return p != null;
		}
	}

	[StructLayout(LayoutKind.Auto)]
	[CompilerGenerated]
	private struct _003C_003Ec__DisplayClass128_0
	{
		public Dictionary<UnityEngine.Object, UnityEngine.Object> iteratorObserver;

		public UnityEditor.Animations.AnimatorController m_PublisherObserver;

		public bool configurationObserver;

		public Dictionary<UnityEngine.Object, UnityEngine.Object> _ProcObserver;

		public UnityEditor.Animations.AnimatorControllerLayer m_WrapperServer;

		public UnityEditor.Animations.AnimatorControllerLayer annotationServer;
	}

	[CompilerGenerated]
	private sealed class _003C_003Ec__DisplayClass164_0
	{
		public Dictionary<UnityEngine.Object, AnimatorTransitionRef> m_SerializerServer;

		internal void InterruptSetter(AnimatorStateMachine m)
		{
			_003C_003Ec__DisplayClass164_1 _003C_003Ec__DisplayClass164_ = new _003C_003Ec__DisplayClass164_1
			{
				_ResolverServer = this,
				_PageServer = m
			};
			if (_003C_003Ec__DisplayClass164_._PageServer == null)
			{
				return;
			}
			_003C_003Ec__DisplayClass164_._PageServer.ForEachTransition(_003C_003Ec__DisplayClass164_.ManageSetter, moveserv: false);
			foreach (AnimatorState item in _003C_003Ec__DisplayClass164_._PageServer.states.Select(_003C_003Ec.m_ConfigObserver.RateSetter))
			{
				if (!m_SerializerServer.ContainsKey(item))
				{
					m_SerializerServer.Add(item, new AnimatorTransitionRef(item));
				}
			}
			foreach (AnimatorStateMachine item2 in _003C_003Ec__DisplayClass164_._PageServer.stateMachines.Select(_003C_003Ec.m_ConfigObserver.DestroySetter))
			{
				if (!m_SerializerServer.ContainsKey(item2))
				{
					m_SerializerServer.Add(item2, new AnimatorTransitionRef(_003C_003Ec__DisplayClass164_._PageServer, item2));
				}
			}
		}
	}

	[CompilerGenerated]
	private sealed class _003C_003Ec__DisplayClass164_1
	{
		public AnimatorStateMachine _PageServer;

		public _003C_003Ec__DisplayClass164_0 _ResolverServer;

		internal void ManageSetter(AnimatorStateTransitionSet et)
		{
			if (!et.transition)
			{
				return;
			}
			UnityEngine.Object obj = et.GetDestinationState();
			bool flag;
			if (!(flag = obj))
			{
				obj = et.GetDestinationStateMachine();
			}
			if ((bool)obj)
			{
				bool num = _ResolverServer.m_SerializerServer.ContainsKey(obj);
				AnimatorTransitionRef value = (num ? _ResolverServer.m_SerializerServer[obj] : (flag ? new AnimatorTransitionRef(et.GetDestinationState()) : new AnimatorTransitionRef(_PageServer, et.GetDestinationStateMachine())));
				if (!num)
				{
					_ResolverServer.m_SerializerServer.Add(obj, value);
				}
				value.incomingTransitions.Add(et.transition);
			}
		}
	}

	[CompilerGenerated]
	private sealed class _003C_003Ec__DisplayClass210_1<T> where T : UnityEngine.Object
	{
		public T e;

		internal static object GetAttribute;

		internal bool MoveConnection(SerializedProperty e2, int _)
		{
			return e2.objectReferenceValue == e;
		}

		internal static bool VisitAttribute()
		{
			return GetAttribute == null;
		}
	}

	[CompilerGenerated]
	private sealed class _003C_003Ec__DisplayClass212_1<T> where T : UnityEngine.Object
	{
		public T e;

		internal static object RateAttribute;

		internal bool CallConnection(SerializedProperty e2, int i)
		{
			return e2.objectReferenceValue == e;
		}

		internal static bool PostAttribute()
		{
			return RateAttribute == null;
		}
	}

	[CompilerGenerated]
	private sealed class _003C_003Ec__DisplayClass402_0
	{
		public ConcurrentDictionary<Transform, ConcurrentBag<Vector3>> _StubServer;

		internal void InvokeConnection(ConcurrentDictionary<Transform, ConcurrentBag<Vector3>> bag)
		{
			_003C_003Ec__DisplayClass402_1 _003C_003Ec__DisplayClass402_ = new _003C_003Ec__DisplayClass402_1
			{
				_BridgeServer = this,
				m_ReaderServer = bag
			};
			Parallel.ForEach(_003C_003Ec__DisplayClass402_.m_ReaderServer.Keys, _003C_003Ec__DisplayClass402_.FindConnection);
		}
	}

	[CompilerGenerated]
	private sealed class _003C_003Ec__DisplayClass402_1
	{
		public ConcurrentDictionary<Transform, ConcurrentBag<Vector3>> m_ReaderServer;

		public _003C_003Ec__DisplayClass402_0 _BridgeServer;

		internal void FindConnection(Transform t)
		{
			if (!_BridgeServer._StubServer.ContainsKey(t))
			{
				_BridgeServer._StubServer.TryAdd(t, m_ReaderServer[t]);
				return;
			}
			_003C_003Ec__DisplayClass402_2 _003C_003Ec__DisplayClass402_ = new _003C_003Ec__DisplayClass402_2
			{
				strategyServer = _BridgeServer._StubServer[t]
			};
			Parallel.ForEach(m_ReaderServer[t], _003C_003Ec__DisplayClass402_.ExcludeConnection);
		}
	}

	[CompilerGenerated]
	private sealed class _003C_003Ec__DisplayClass402_2
	{
		public ConcurrentBag<Vector3> strategyServer;

		internal void ExcludeConnection(Vector3 v)
		{
			strategyServer.Add(v);
		}
	}

	[StructLayout(LayoutKind.Auto)]
	[CompilerGenerated]
	private struct _003C_003Ec__DisplayClass446_0
	{
		public VRCAvatarDescriptor.AnimLayerType _PrinterServer;

		public RuntimeAnimatorController _WriterServer;

		public VRCAvatarDescriptor _ParamsServer;
	}

	[CompilerGenerated]
	private sealed class _003C_003Ec__DisplayClass465_1
	{
		public string _FacadeServer;

		internal bool FlushConnection(VRCExpressionParameters.Parameter p2)
		{
			if (p2 == null)
			{
				return false;
			}
			return p2.name == _FacadeServer;
		}
	}

	private static MethodInfo _parentActivatePreserve;

	private static MethodInfo _parentActivateZero;

	private static MethodInfo _rotationActivatePreserve;

	private static MethodInfo _rotationActivateZero;

	private static MethodInfo _positionActivatePreserve;

	private static MethodInfo _positionActivateZero;

	private static MethodInfo _aimActivatePreserve;

	private static MethodInfo _aimActivateZero;

	private static MethodInfo _scaleActivatePreserve;

	internal static readonly GUIContent sharedContent = new GUIContent();

	private static MethodInfo m_ParserProperty;

	private static bool managerProperty;

	internal static string lastAssetFolder = "Assets";

	internal static readonly Dictionary<Type, string> assetExtensions = new Dictionary<Type, string>
	{
		{
			typeof(UnityEditor.Animations.AnimatorController),
			"controller"
		},
		{
			typeof(AnimationClip),
			"anim"
		},
		{
			typeof(UnityEditor.Animations.BlendTree),
			"blendTree"
		},
		{
			typeof(Shader),
			"shader"
		},
		{
			typeof(Material),
			"mat"
		},
		{
			typeof(GameObject),
			"prefab"
		}
	};

	private static readonly Queue<Action> _MethodProperty = new Queue<Action>();

	private static readonly Queue<Action> _SchemaProperty = new Queue<Action>();

	internal static readonly string unityVersion = Application.unityVersion;

	internal static readonly bool isUnity2022 = unityVersion.Contains("2022");

	private static Dictionary<string, Type> structProperty;

	private static Dictionary<string, object> guiStateCache;

	private static readonly Stack<(Rect, MouseCursor)> deferredCursorRects = new Stack<(Rect, MouseCursor)>();

	private static bool deferringCursorRects;

	private static MethodInfo m_TaskProperty;

	private static Quaternion processProperty;

	private static bool m_ProducerProperty;

	private static readonly int iteratorProperty = "RadiusHandleHash".GetHashCode();

	internal static Color infoColor = new Color(0.5f, 0.8f, 1f);

	internal static Color validColor = new Color(0.56f, 0.94f, 0.47f);

	internal static Color errorColor = new Color(1f, 0.25f, 0.25f);

	internal static Color warningColor = new Color(0.99f, 0.95f, 0f);

	internal static Color highlightColor = new Color(0.7f, 0.3f, 1f);

	internal static Color attentionColor = new Color(1f, 0.65f, 0f);

	internal static Color accentColor = new Color(1f, 0.5f, 0.7f);

	internal static Color linkColor = new Color(0.3f, 0.7f, 1f);

	internal static Contents contentsInstance;

	internal static Styles stylesInstance;

	private static Mesh regProcessor;

	private static Material testsProcessor;

	private static readonly int _PropertyProcessor = Shader.PropertyToID("_Color");

	private static MethodInfo processorProcessor;

	private static Type observerProcessor;

	private static bool m_ServerProcessor;

	private static bool threadProcessor;

	private static Type m_PolicyProcessor;

	private static Type m_SerializerProcessor;

	private static FieldInfo _PageProcessor;

	private static FieldInfo resolverProcessor;

	internal static Type _PredicateProcessor;

	internal static MethodInfo _RulesProcessor;

	private static FieldInfo queueProcessor;

	private static bool errorProcessor;

	internal static readonly RemoteTextureView setterProcessor = new RemoteTextureView("https://raw.githubusercontent.com/Dreadrith/DreadScripts/main/Other/DreadBanner.png", checkselection: true, "DreadBanner.png");

	private static Texture2D connectionProcessor;

	private static Dictionary<GameObject, VRCAvatarDescriptor> m_ContextProcessor;

	private static int cachedMaxParameterCost;

	private static FieldInfo networkSyncedField;

	private static bool networkSyncedFieldResolved;

	internal static readonly string[] reservedAvatarParameters = new string[28]
	{
		"IsLocal", "Viseme", "Voice", "GestureLeft", "GestureRight", "GestureLeftWeight", "GestureRightWeight", "AngularY", "VelocityX", "VelocityY",
		"VelocityZ", "VelocityMagnitude", "Upright", "Grounded", "Seated", "AFK", "TrackingType", "VRMode", "MuteSelf", "InStation",
		"Earmuffs", "IsOnFriendsList", "AvatarVersion", "ScaleModified", "ScaleFactor", "ScaleFactorInverse", "EyeHeightAsMeters", "EyeHeightAsPercent"
	};

	internal static readonly string[] defaultCollisionTags = new string[23]
	{
		"Head", "Torso", "Hand", "Foot", "Finger", "FingerIndex", "FingerMiddle", "FingerRing", "FingerLittle", "HandL",
		"FootL", "FingerL", "FingerIndexL", "FingerMiddleL", "FingerRingL", "FingerLittleL", "HandR", "FootR", "FingerR", "FingerIndexR",
		"FingerMiddleR", "FingerRingR", "FingerLittleR"
	};

	internal static bool PrintPage(this PositionFlag ident)
	{
		if (!ident.HasFlag(PositionFlag.Right) && !ident.HasFlag(PositionFlag.TopRight))
		{
			return ident.HasFlag(PositionFlag.BottomRight);
		}
		return true;
	}

	internal static bool SearchPage(this PositionFlag item)
	{
		if (!item.HasFlag(PositionFlag.Left) && !item.HasFlag(PositionFlag.TopLeft))
		{
			return item.HasFlag(PositionFlag.BottomLeft);
		}
		return true;
	}

	internal static bool RevertPage(this PositionFlag var1)
	{
		if (!var1.HasFlag(PositionFlag.Top) && !var1.HasFlag(PositionFlag.TopLeft))
		{
			return var1.HasFlag(PositionFlag.TopRight);
		}
		return true;
	}

	internal static bool OrderResolver(this PositionFlag init)
	{
		if (!init.HasFlag(PositionFlag.Bottom) && !init.HasFlag(PositionFlag.BottomLeft))
		{
			return init.HasFlag(PositionFlag.BottomRight);
		}
		return true;
	}

	public static PositionFlag CompareResolver(this PositionFlag info, bool loadreg = false, bool isserv = false)
	{
		PositionFlag positionFlag = info switch
		{
			PositionFlag.Left => PositionFlag.Right | PositionFlag.Top | PositionFlag.Bottom,
			PositionFlag.Right => PositionFlag.Left | PositionFlag.Top | PositionFlag.Bottom,
			PositionFlag.Top => PositionFlag.Right | PositionFlag.Left | PositionFlag.Bottom,
			PositionFlag.Bottom => PositionFlag.Right | PositionFlag.Left | PositionFlag.Top,
			PositionFlag.TopRight => PositionFlag.Left | PositionFlag.Bottom,
			PositionFlag.TopLeft => PositionFlag.Right | PositionFlag.Bottom,
			PositionFlag.BottomRight => PositionFlag.Left | PositionFlag.Top,
			PositionFlag.BottomLeft => PositionFlag.Right | PositionFlag.Top,
			_ => PositionFlag.Middle,
		};
		if (loadreg)
		{
			positionFlag &= ~(PositionFlag.Top | PositionFlag.Bottom);
		}
		if (isserv)
		{
			positionFlag &= ~(PositionFlag.Right | PositionFlag.Left);
		}
		return positionFlag;
	}

	internal static Rect SetResolver(Rect v, float col = 2f)
	{
		return DrawRoundedRect(v, new Color(0.03f, 0.03f, 0.03f, 0.5f), new Color(0.137f, 0.137f, 0.137f, 0.5f), col);
	}

	internal static Rect DrawRoundedRect(Rect key, Color map, Color filter, float x2 = 3f)
	{
		float num = x2 + 2f;
		Rect position = key;
		position.x -= num / 2f;
		position.width += num;
		position.y -= num / 2f;
		position.height += num;
		if (map != Color.clear)
		{
			GUI.DrawTexture(key, SharedColorTexture(map), ScaleMode.StretchToFill, alphaBlend: true, 0f, map, 0f, 8f);
		}
		if (filter != Color.clear)
		{
			GUI.DrawTexture(position, SharedColorTexture(filter), ScaleMode.StretchToFill, alphaBlend: true, 0f, filter, x2, 8f);
		}
		Rect result = key;
		result.x += 4f;
		result.width -= 8f;
		result.y += 4f;
		result.height -= 8f;
		return result;
	}

	internal static Color WithAlpha(this Color asset, float second)
	{
		return new Color(asset.r, asset.g, asset.b, second);
	}

	internal static Color BlendOver(this Color init, Color visitor)
	{
		float num = visitor.a + init.a * (1f - visitor.a);
		float r = (visitor.r * visitor.a + init.r * init.a * (1f - visitor.a)) / num;
		float g = (visitor.g * visitor.a + init.g * init.a * (1f - visitor.a)) / num;
		float b = (visitor.b * visitor.a + init.b * init.a * (1f - visitor.a)) / num;
		return new Color(r, g, b, num);
	}

	internal static void SetSourceWeights(this IConstraint i, params float[] weights)
	{
		List<ConstraintSource> list = new List<ConstraintSource>();
		i.GetSources(list);
		for (int j = 0; j < weights.Length && j < list.Count; j++)
		{
			list[j] = new ConstraintSource
			{
				sourceTransform = list[j].sourceTransform,
				weight = weights[j]
			};
		}
		i.SetSources(list);
	}

	internal static void ActivateAndPreserveOffset(this ParentConstraint instance)
	{
		if (_parentActivatePreserve == null)
		{
			_parentActivatePreserve = typeof(ParentConstraint).GetMethod("ActivateAndPreserveOffset", BindingFlags.Instance | BindingFlags.NonPublic);
		}
		_parentActivatePreserve.Invoke(instance, null);
	}

	internal static void ActivateWithZeroOffset(this ParentConstraint v)
	{
		if (_parentActivateZero == null)
		{
			_parentActivateZero = typeof(ParentConstraint).GetMethod("ActivateWithZeroOffset", BindingFlags.Instance | BindingFlags.NonPublic);
		}
		_parentActivateZero.Invoke(v, null);
	}

	internal static void ActivateAndPreserveOffset(this RotationConstraint param)
	{
		if (_rotationActivatePreserve == null)
		{
			_rotationActivatePreserve = typeof(RotationConstraint).GetMethod("ActivateAndPreserveOffset", BindingFlags.Instance | BindingFlags.NonPublic);
		}
		_rotationActivatePreserve.Invoke(param, null);
	}

	internal static void ActivateWithZeroOffset(this RotationConstraint task)
	{
		if (_rotationActivateZero == null)
		{
			_rotationActivateZero = typeof(RotationConstraint).GetMethod("ActivateWithZeroOffset", BindingFlags.Instance | BindingFlags.NonPublic);
		}
		_rotationActivateZero.Invoke(task, null);
	}

	internal static void ActivateAndPreserveOffset(this PositionConstraint reference)
	{
		if (_positionActivatePreserve == null)
		{
			_positionActivatePreserve = typeof(PositionConstraint).GetMethod("ActivateAndPreserveOffset", BindingFlags.Instance | BindingFlags.NonPublic);
		}
		_positionActivatePreserve.Invoke(reference, null);
	}

	internal static void ActivateWithZeroOffset(this PositionConstraint config)
	{
		if (_positionActivateZero == null)
		{
			_positionActivateZero = typeof(PositionConstraint).GetMethod("ActivateWithZeroOffset", BindingFlags.Instance | BindingFlags.NonPublic);
		}
		_positionActivateZero.Invoke(config, null);
	}

	internal static void ActivateAndPreserveOffset(this AimConstraint ident)
	{
		if (_aimActivatePreserve == null)
		{
			_aimActivatePreserve = typeof(AimConstraint).GetMethod("ActivateAndPreserveOffset", BindingFlags.Instance | BindingFlags.NonPublic);
		}
		_aimActivatePreserve.Invoke(ident, null);
	}

	internal static void ActivateWithZeroOffset(this AimConstraint def)
	{
		if (_aimActivateZero == null)
		{
			_aimActivateZero = typeof(AimConstraint).GetMethod("ActivateWithZeroOffset", BindingFlags.Instance | BindingFlags.NonPublic);
		}
		_aimActivateZero.Invoke(def, null);
	}

	internal static void ActivateAndPreserveOffset(this ScaleConstraint info)
	{
		if (_scaleActivatePreserve == null)
		{
			_scaleActivatePreserve = typeof(ScaleConstraint).GetMethod("ActivateAndPreserveOffset", BindingFlags.Instance | BindingFlags.NonPublic);
		}
		_scaleActivatePreserve.Invoke(info, null);
	}

	private static void ActivateAndPreserveOffset(this IConstraint instance)
	{
		if (!(instance is ParentConstraint instance2))
		{
			if (instance is RotationConstraint param)
			{
				param.ActivateAndPreserveOffset();
			}
			else if (instance is PositionConstraint reference)
			{
				reference.ActivateAndPreserveOffset();
			}
			else if (instance is AimConstraint ident)
			{
				ident.ActivateAndPreserveOffset();
			}
		}
		else
		{
			instance2.ActivateAndPreserveOffset();
		}
	}

	private static void ActivateWithZeroOffset(this IConstraint var1)
	{
		if (!(var1 is ParentConstraint v))
		{
			if (!(var1 is RotationConstraint task))
			{
				if (!(var1 is PositionConstraint config))
				{
					if (var1 is AimConstraint def)
					{
						def.ActivateWithZeroOffset();
					}
				}
				else
				{
					config.ActivateWithZeroOffset();
				}
			}
			else
			{
				task.ActivateWithZeroOffset();
			}
		}
		else
		{
			v.ActivateWithZeroOffset();
		}
	}

	internal static bool AddResolver<T>(this IEnumerable<T> config, Func<T, bool> attr)
	{
		return config.Any(attr);
	}

	internal static void ForEach<T>(this IEnumerable<T> first, Action<T> visitor)
	{
		foreach (T item in first)
		{
			visitor(item);
		}
	}

	internal static int FindIndex<T>(this IEnumerable<T> var1, Func<T, bool> cont)
	{
		int num = -1;
		using (IEnumerator<T> enumerator = var1.GetEnumerator())
		{
			while (enumerator.MoveNext())
			{
				num = checked(num + 1);
				if (enumerator.Current != null && cont(enumerator.Current))
				{
					return num;
				}
			}
		}
		return -1;
	}

	internal static bool TryFindIndex<T>(this IEnumerable<T> param, Func<T, bool> caller, out int c)
	{
		c = param.FindIndex(caller);
		return c != -1;
	}

	internal static void SetDontSave(this UnityEngine.Object first, bool removetoken)
	{
		if (!(first == null))
		{
			if (removetoken)
			{
				first.hideFlags |= HideFlags.DontSaveInEditor | HideFlags.DontSaveInBuild;
			}
			else
			{
				first.hideFlags &= ~(HideFlags.DontSaveInEditor | HideFlags.DontSaveInBuild);
			}
		}
	}

	internal static void SetHidden(this UnityEngine.Object reference, bool isvisitor)
	{
		if (!(reference == null))
		{
			if (!isvisitor)
			{
				reference.hideFlags &= ~(HideFlags.HideInHierarchy | HideFlags.HideInInspector);
			}
			else
			{
				reference.hideFlags |= HideFlags.HideInHierarchy | HideFlags.HideInInspector;
			}
		}
	}

	internal static void SetDontSaveRecursively(this GameObject setup, bool getcfg)
	{
		Transform[] componentsInChildren = setup.GetComponentsInChildren<Transform>(includeInactive: true);
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			componentsInChildren[i].gameObject.SetDontSave(getcfg);
		}
	}

	internal static void ResetLocal(this Transform v)
	{
		v.localPosition = Vector3.zero;
		v.localRotation = Quaternion.identity;
		v.localScale = Vector3.one;
	}

	internal static Transform[] GetChildren(this Transform def)
	{
		Transform[] array = new Transform[def.childCount];
		for (int i = 0; i < def.childCount; i++)
		{
			array[i] = def.GetChild(i);
		}
		return array;
	}

	internal static void SetLossyScale(this Transform item, Vector3 counter)
	{
		item.localScale = Vector3.one;
		Matrix4x4 worldToLocalMatrix = item.worldToLocalMatrix;
		worldToLocalMatrix.SetColumn(3, new Vector4(0f, 0f, 0f, 1f));
		item.localScale = worldToLocalMatrix.MultiplyPoint(counter);
	}

	internal static bool Is<T>(this Type config)
	{
		if (!config.IsSubclassOf(typeof(T)))
		{
			return config == typeof(T);
		}
		return true;
	}

	internal static bool Is(this Type reference, Type attr)
	{
		if (!reference.IsSubclassOf(attr))
		{
			return reference == attr;
		}
		return true;
	}

	internal static bool Flip(this ref bool task)
	{
		return task = !task;
	}

	internal static bool IsNullOrEmpty(this string param)
	{
		return string.IsNullOrEmpty(param);
	}

	internal static bool IsNullOrWhiteSpace(this string item)
	{
		return string.IsNullOrWhiteSpace(item);
	}

	internal static string OrEmpty(this string instance)
	{
		return instance ?? "";
	}

	internal static string Or(this string def, string ord)
	{
		if (string.IsNullOrEmpty(def))
		{
			return ord;
		}
		return def;
	}

	internal static bool IsBetween(this float i, float cust, float dic)
	{
		if (i >= cust)
		{
			return i <= dic;
		}
		return false;
	}

	internal static bool IsBetween(this int ident, int indexvisitor, int thirdoffset)
	{
		if (ident >= indexvisitor)
		{
			return ident <= thirdoffset;
		}
		return false;
	}

	internal static bool IsValidIndex(this int end_param, IList pred)
	{
		if (end_param < 0)
		{
			return false;
		}
		return end_param < pred.Count;
	}

	internal static bool IsValidIndex(this int lastsize, Array ivk)
	{
		if (lastsize < 0)
		{
			return false;
		}
		return lastsize < ivk.Length;
	}

	internal static bool IsOutside(this float init, float pol, float third)
	{
		if (!(init < pol))
		{
			return init > third;
		}
		return true;
	}

	internal static bool IsOutside(this int offsetident, int countermin, int start_control)
	{
		if (offsetident >= countermin)
		{
			return offsetident > start_control;
		}
		return true;
	}

	internal static int RoundToNearest(this float spec, int counter_end)
	{
		return Mathf.RoundToInt(spec).RoundToNearest(counter_end);
	}

	internal static int RoundToNearest(this int minfirst, int ivkhigh)
	{
		return Mathf.RoundToInt((float)minfirst / (float)ivkhigh) * ivkhigh;
	}

	internal static string RunResolver(this string spec, Color reg)
	{
		return "<color=#" + ColorUtility.ToHtmlStringRGB(reg) + ">" + spec + "</color>";
	}

	internal static string CloneResolver(this string task, LogType caller)
	{
		switch (caller)
		{
		case LogType.Warning:
			return task.RunResolver(warningColor);
		default:
			return task.RunResolver(validColor);
		case LogType.Error:
		case LogType.Assert:
		case LogType.Exception:
			return task.RunResolver(errorColor);
		}
	}

	internal static void Log(this string param, LogType selection = LogType.Log)
	{
		switch (selection)
		{
		case LogType.Error:
			Debug.LogError(param);
			break;
		case LogType.Warning:
			Debug.LogWarning(param);
			break;
		default:
			Debug.Log(param);
			break;
		case LogType.Assert:
			break;
		case LogType.Exception:
			Debug.LogException(new Exception(param));
			break;
		}
	}

	internal static void LogColored(this string item, LogType connection = LogType.Log)
	{
		item.CloneResolver(connection).Log(connection);
	}

	internal static GUIContent DeleteResolver(this string param, bool tokenneeded)
	{
		return param.CreateResolver("", tokenneeded);
	}

	internal static GUIContent CreateResolver(this string var1, string cfg = "", bool wanthelper = false)
	{
		sharedContent.text = var1;
		sharedContent.tooltip = cfg;
		if (wanthelper)
		{
			return new GUIContent(sharedContent);
		}
		return sharedContent;
	}

	internal static string Humanize(this string key)
	{
		if (!string.IsNullOrEmpty(key))
		{
			StringBuilder stringBuilder = new StringBuilder();
			stringBuilder.Append(char.ToUpper(key[0]));
			for (int i = 1; i < key.Length; i++)
			{
				if (char.IsUpper(key[i]) && !char.IsUpper(key[i - 1]))
				{
					stringBuilder.Append(' ');
				}
				stringBuilder.Append(key[i]);
			}
			return stringBuilder.ToString();
		}
		return key;
	}

	internal static float PushResolver(this string param, GUIStyle visitor = null)
	{
		if (visitor == null)
		{
			visitor = GUI.skin.label;
		}
		return visitor.CalcSize(param.CreateResolver()).x;
	}

	internal static Rect CollapseToRightEdge(this Rect var1)
	{
		Rect result = new Rect(var1);
		result.x = var1.x + var1.width;
		return result;
	}

	public static Rect Shrink(this Rect init, float result)
	{
		return init.Expand(0f - result);
	}

	public static Rect ShrinkHorizontally(this Rect asset, float second)
	{
		return asset.ExpandHorizontally(0f - second);
	}

	public static Rect ShrinkVertically(this Rect reference, float attr)
	{
		return reference.ExpandVertically(0f - attr);
	}

	public static Rect Expand(this Rect def, float visitor)
	{
		def.x -= visitor;
		def.y -= visitor;
		def.width += visitor * 2f;
		def.height += visitor * 2f;
		return def;
	}

	public static Rect ExpandHorizontally(this Rect param, float pred)
	{
		param.x -= pred;
		param.width += pred * 2f;
		return param;
	}

	public static Rect ExpandVertically(this Rect instance, float ivk)
	{
		instance.y -= ivk;
		instance.height += ivk * 2f;
		return instance;
	}

	public static Rect MoveRight(this Rect info, float pol)
	{
		info.x += pol;
		return info;
	}

	public static Rect MoveDown(this Rect init, float pred)
	{
		init.y += pred;
		return init;
	}

	public static Rect InsetLeft(this Rect task, float token)
	{
		task.width -= token;
		task.x += token;
		return task;
	}

	public static Rect Widen(this Rect setup, float vis)
	{
		setup.width += vis;
		return setup;
	}

	public static Rect ExpandUp(this Rect v, float pol)
	{
		v.height += pol;
		v.y -= pol;
		return v;
	}

	public static Rect ExpandDown(this Rect last, float b)
	{
		last.height += b;
		return last;
	}

	public static Rect SliceLeftIf(this ref Rect key, bool isconnection, float template, bool issecond2 = false, float config3 = -1f, bool allowx4 = false, bool comparev5 = true)
	{
		if (!isconnection)
		{
			return key;
		}
		return key.SliceLeft(template, issecond2, config3, allowx4, comparev5);
	}

	public static Rect SliceLeft(this ref Rect def, float visitor, bool isfield = false, float vis2 = -1f, bool iscont3 = false, bool isattr4 = true)
	{
		Rect result = def;
		result.width = (isfield ? visitor : (visitor * def.width / 100f));
		result.height = def.height;
		float num = ((vis2 == -1f) ? 0f : (iscont3 ? vis2 : (vis2 * def.width / 100f)));
		result.x = def.x + num;
		result.y = def.y;
		if (isattr4)
		{
			def.x = result.x + result.width;
			def.width -= result.width;
		}
		return result;
	}

	public static Rect SliceTop(this ref Rect res, float b, bool comparetemp = false, float result2 = -1f, bool isord3 = false, bool compareconfig4 = true)
	{
		Rect result3 = res;
		result3.height = (comparetemp ? b : (b * res.height / 100f));
		float num = ((result2 == -1f) ? 0f : (isord3 ? result2 : (result2 * res.height / 100f)));
		result3.y = res.y + num;
		if (compareconfig4)
		{
			res.y = result3.y + result3.height;
			res.height -= result3.height;
		}
		return result3;
	}

	public static Rect SliceRightIf(this ref Rect def, bool updatecounter, float util, bool compareinit2 = false, float attr3 = -1f, bool acceptvalue4 = false, bool rejectpred5 = true)
	{
		if (updatecounter)
		{
			return def.SliceRight(util, compareinit2, attr3, acceptvalue4, rejectpred5);
		}
		return def;
	}

	public static Rect SliceRight(this ref Rect res, float map, bool isserv = false, float v2 = -1f, bool isvisitor3 = false, bool istoken4 = true)
	{
		Rect result = res;
		result.width = (isserv ? map : (map * res.width / 100f));
		float num = ((v2 == -1f) ? 0f : (isvisitor3 ? v2 : (v2 * res.width / 100f)));
		result.x = res.x + res.width - result.width - num;
		if (istoken4)
		{
			res.width -= result.width + num;
		}
		return result;
	}

	public static Rect WithWidth(this Rect asset, float connection)
	{
		asset.width = connection;
		return asset;
	}

	public static Rect WithHeight(this Rect param, float result)
	{
		param.height = result;
		return param;
	}

	public static Rect FitAspect(this Rect setup, float pol)
	{
		Rect result = setup;
		if (setup.width / setup.height > pol)
		{
			result.width = setup.height * pol;
			result.x += (setup.width - result.width) / 2f;
		}
		else
		{
			result.height = setup.width / pol;
			result.y += (setup.height - result.height) / 2f;
		}
		return result;
	}

	internal static void FadeGroup(this AnimBool key, Action visitor, Action role = null)
	{
		if (key.faded != 0f)
		{
			EditorGUILayout.BeginFadeGroup(key.faded);
			visitor();
			if (role != null && !(0f >= key.faded) && key.faded < 1f)
			{
				role();
			}
			EditorGUILayout.EndFadeGroup();
		}
	}

	internal static T AsComponentOrAsset<T>(this UnityEngine.Object last) where T : UnityEngine.Object
	{
		if (!typeof(T).IsSubclassOf(typeof(Component)))
		{
			return last as T;
		}
		GameObject obj = last as GameObject;
		if ((object)obj == null)
		{
			return null;
		}
		return obj.GetComponent<T>();
	}

	internal static void SaveToPrefs<T>(this T reference, string col, bool moverole = false) where T : EditorWindow
	{
		string value = JsonUtility.ToJson(reference, prettyPrint: false);
		if (moverole)
		{
			PlayerPrefs.SetString(col, value);
		}
		else
		{
			EditorPrefs.SetString(col, value);
		}
	}

	internal static void LoadFromPrefs<T>(this T task, string cfg, bool isthird = false) where T : EditorWindow
	{
		string defaultValue = JsonUtility.ToJson(task, prettyPrint: false);
		JsonUtility.FromJsonOverwrite(isthird ? PlayerPrefs.GetString(cfg, defaultValue) : EditorPrefs.GetString(cfg, defaultValue), task);
	}

	internal static Vector3 SetPredicate(this Vector3 item, int selectionLow)
	{
		return new Vector3(item.x.RoundToNearest(selectionLow), item.y.RoundToNearest(selectionLow), item.z.RoundToNearest(selectionLow));
	}

	internal static Vector2 PostPredicate(this Vector2 task, int b_Z)
	{
		return new Vector2(task.x.RoundToNearest(b_Z), task.y.RoundToNearest(b_Z));
	}

	internal static float MaxComponent(this Vector3 i)
	{
		return Mathf.Max(i.x, i.y, i.z);
	}

	internal static float MinComponent(this Vector3 last)
	{
		return Mathf.Min(last.x, last.y, last.z);
	}

	internal static float AverageComponent(this Vector3 info)
	{
		return (info.x + info.y + info.z) / 3f;
	}

	internal static Vector3 Negate(this Vector3 item, Axis cont = Axis.X)
	{
		float x = item.x * (float)(((cont & Axis.X) == 0) ? 1 : (-1));
		float y = item.y * (float)(((cont & Axis.Y) == 0) ? 1 : (-1));
		float z = item.z * (float)(((cont & Axis.Z) == 0) ? 1 : (-1));
		return new Vector3(x, y, z);
	}

	internal static Vector3 Mask(this Vector3 ident, Axis selection)
	{
		float x = ident.x * (float)(((selection & Axis.X) != Axis.None) ? 1 : 0);
		float y = ident.y * (float)(((selection & Axis.Y) != Axis.None) ? 1 : 0);
		float z = ident.z * (float)(((selection & Axis.Z) != Axis.None) ? 1 : 0);
		return new Vector3(x, y, z);
	}

	internal static Vector3 MovePredicate(this Vector3 item)
	{
		return new Vector3(item.x + 180f, item.y + 180f, item.z + 180f);
	}

	internal static Vector3 ConcatPredicate(this Vector3 v, Axis vis)
	{
		float x = v.x + (float)(((vis & Axis.X) != Axis.None) ? 180 : 0);
		float y = v.y + (float)(((vis & Axis.Y) != Axis.None) ? 180 : 0);
		float z = v.z + (float)(((vis & Axis.Z) != Axis.None) ? 180 : 0);
		return new Vector3(x, y, z);
	}

	internal static bool HasSelection(this ReorderableList key)
	{
		return key.index.IsValidIndex(key.list);
	}

	internal static IEnumerable<T> GetFlags<T>(this T asset) where T : Enum
	{
		return Enum.GetValues(typeof(T)).Cast<T>().Where(delegate(T value)
		{
			ref T reference = ref asset;
			object flag = value;
			return reference.HasFlag((Enum)flag);
		});
	}

	internal static T ObjectField<T>(this T ident, GUIContent map, bool haveutil = true, params GUILayoutOption[] options) where T : UnityEngine.Object
	{
		return (T)EditorGUILayout.ObjectField(map, ident, typeof(T), haveutil, options);
	}

	internal static bool TryGetSurroundingKeys(this AnimationCurve spec, float b, out Keyframe proc, out Keyframe result2)
	{
		proc = default(Keyframe);
		result2 = default(Keyframe);
		if (spec.length != 0)
		{
			if (spec.length == 1)
			{
				proc = spec[0];
				return false;
			}
			int num = 0;
			Keyframe keyframe;
			while (true)
			{
				if (num < spec.length)
				{
					keyframe = spec[num];
					if (keyframe.time != b)
					{
						if (keyframe.time >= b)
						{
							break;
						}
						proc = keyframe;
						num++;
						continue;
					}
					proc = (result2 = keyframe);
					return true;
				}
				return false;
			}
			result2 = keyframe;
			return true;
		}
		return false;
	}

	internal static bool TryGetTangentAt(this AnimationCurve spec, float reg, out float role)
	{
		role = 0f;
		if (spec.TryGetSurroundingKeys(reg, out var proc, out var result))
		{
			if (proc.time != result.time)
			{
				role = EstimateTangentBetween(proc, result, reg);
				return true;
			}
			role = proc.outTangent;
			return true;
		}
		return false;
	}

	internal static float CatmullRom(float reference, float col, float role, float result2, float result3)
	{
		float num = 2f * col;
		float num2 = role - reference;
		float num3 = 2f * reference - 5f * col + 4f * role - result2;
		float num4 = 0f - reference + 3f * col - 3f * role + result2;
		return 0.5f * (num + num2 * result3 + num3 * result3 * result3 + num4 * result3 * result3 * result3);
	}

	internal static float EstimateTangentBetween(Keyframe info, Keyframe pred, float control)
	{
		float num = pred.time - info.time;
		float num2 = 57.29578f * Mathf.Atan(info.outTangent);
		float num3 = 57.29578f * Mathf.Atan(pred.inTangent);
		float value = info.value;
		float value2 = pred.value;
		float reference = info.value + Mathf.Tan(num2 + 180f) * num;
		float result = pred.value + Mathf.Tan(num3 + 180f) * num;
		float num4 = CatmullRom(reference, value, value2, result, control);
		return (CatmullRom(reference, value, value2, result, control + 1E-05f) - num4) / 1E-05f;
	}

	private static AnimationCurve AddPredicate(AnimationUtility.TangentMode var1 = AnimationUtility.TangentMode.Free, params Keyframe[] keyFrames)
	{
		return InvokePredicate(var1, keyFrames.Select((Keyframe k) => (k.time, k.value)).ToArray());
	}

	internal static AnimationCurve InvokePredicate(AnimationUtility.TangentMode setup = AnimationUtility.TangentMode.Free, params (float, float)[] timeValuePair)
	{
		AnimationCurve animationCurve = new AnimationCurve();
		for (int i = 0; i < timeValuePair.Length; i++)
		{
			var (time, value) = timeValuePair[i];
			animationCurve.AddKey(time, value);
			if (i > 0)
			{
				AnimationUtility.SetKeyRightTangentMode(animationCurve, i - 1, setup);
			}
			AnimationUtility.SetKeyLeftTangentMode(animationCurve, i, setup);
		}
		return animationCurve;
	}

	internal static float GetEffectiveLength(this AnimationClip v)
	{
		if (AnimationUtility.GetCurveBindings(v).Any() || AnimationUtility.GetObjectReferenceCurveBindings(v).Any())
		{
			return v.length;
		}
		if (!(v.frameRate <= 0f))
		{
			return 1f / v.frameRate;
		}
		return 1f / 60f;
	}

	internal static bool ExcludePredicate(this AnimationClip task, EditorCurveBinding cfg, out EditorCurveBinding filter)
	{
		return (cfg.isDiscreteCurve ? AnimationUtility.GetCurveBindings(task) : AnimationUtility.GetObjectReferenceCurveBindings(task)).InitPredicate(cfg, out filter);
	}

	internal static bool InitPredicate(this IEnumerable<EditorCurveBinding> i, EditorCurveBinding attr, out EditorCurveBinding tag)
	{
		foreach (EditorCurveBinding item in i)
		{
			if (item.propertyName == attr.propertyName && item.type == attr.type && item.path == attr.path)
			{
				tag = item;
				return true;
			}
		}
		tag = default(EditorCurveBinding);
		return false;
	}

	internal static UnityEditor.Animations.AnimatorControllerLayer AddLayer(this UnityEditor.Animations.AnimatorController task, string selection, float field, AvatarMask asset2 = null)
	{
		UnityEditor.Animations.AnimatorControllerLayer animatorControllerLayer = new UnityEditor.Animations.AnimatorControllerLayer
		{
			name = selection,
			defaultWeight = field,
			avatarMask = asset2,
			stateMachine = new AnimatorStateMachine
			{
				name = selection,
				hideFlags = HideFlags.HideInHierarchy
			}
		};
		AssetDatabase.AddObjectToAsset(animatorControllerLayer.stateMachine, task);
		task.AddLayer(animatorControllerLayer);
		return animatorControllerLayer;
	}

	private static bool IsTagTransition(AnimatorStateTransition item)
	{
		if (item.isExit && item.mute && item.destinationState == null)
		{
			return item.destinationStateMachine == null;
		}
		return false;
	}

	internal static void AddTag(this UnityEditor.Animations.AnimatorControllerLayer info, string caller)
	{
		if (!info.HasTag(caller))
		{
			AnimatorStateTransition animatorStateTransition = info.stateMachine.AddAnyStateTransition((AnimatorState)null);
			animatorStateTransition.isExit = true;
			animatorStateTransition.mute = true;
			animatorStateTransition.name = caller;
		}
	}

	internal static void RemoveTag(this UnityEditor.Animations.AnimatorControllerLayer i, string visitor)
	{
		AnimatorStateTransition transition = i.stateMachine.anyStateTransitions.First((AnimatorStateTransition tr) => IsTagTransition(tr) && tr.name == visitor);
		i.stateMachine.RemoveAnyStateTransition(transition);
	}

	internal static bool HasTag(this UnityEditor.Animations.AnimatorControllerLayer def, string result, bool iscontrol = true)
	{
		return def.stateMachine.anyStateTransitions.Any(delegate(AnimatorStateTransition t)
		{
			if (!IsTagTransition(t))
			{
				return false;
			}
			if (iscontrol && t.name == result)
			{
				return true;
			}
			return !iscontrol && t.name.Contains(result);
		});
	}

	internal static IEnumerable<string> GetTags(this UnityEditor.Animations.AnimatorControllerLayer config)
	{
		return from t in config.stateMachine.anyStateTransitions.Where(IsTagTransition)
			select t.name;
	}

	internal static IEnumerable<string> GetSystemTags(this UnityEditor.Animations.AnimatorControllerLayer value)
	{
		return from s in value.GetTags()
			where s[0] == '_'
			select s;
	}

	internal static IEnumerable<string> GetUserTags(this UnityEditor.Animations.AnimatorControllerLayer res)
	{
		return from s in res.GetTags()
			where s[0] != '_'
			select s;
	}

	internal static void CopyLayers(UnityEditor.Animations.AnimatorController info, UnityEditor.Animations.AnimatorController cust, out UnityEditor.Animations.AnimatorControllerLayer[] dir)
	{
		try
		{
			UnityEditor.Animations.AnimatorControllerLayer[] layers = info.layers;
			int num = layers.Length;
			dir = new UnityEditor.Animations.AnimatorControllerLayer[num];
			for (int i = 0; i < num; i++)
			{
				EditorUtility.DisplayProgressBar("Copying Layers", $"Copying layer {i + 1} of {num}", (float)i / (float)num);
				dir[i] = CopyLayer(layers[i], cust);
			}
		}
		finally
		{
			EditorUtility.ClearProgressBar();
		}
	}

	internal static void CopyLayersAndParameters(UnityEditor.Animations.AnimatorController instance, UnityEditor.Animations.AnimatorController cont, out UnityEditor.Animations.AnimatorControllerLayer[] comp, out UnityEngine.AnimatorControllerParameter[] config2, bool isreference3 = false)
	{
		try
		{
			UnityEditor.Animations.AnimatorControllerLayer[] layers = instance.layers;
			UnityEngine.AnimatorControllerParameter[] parameters = instance.parameters;
			int num = layers.Length;
			comp = new UnityEditor.Animations.AnimatorControllerLayer[num];
			config2 = new UnityEngine.AnimatorControllerParameter[parameters.Length];
			for (int i = 0; i < num; i++)
			{
				EditorUtility.DisplayProgressBar("Copying Layers", $"Copying layer {i + 1} of {num}", (float)i / (float)num);
				comp[i] = CopyLayer(layers[i], cont);
			}
			for (int j = 0; j < parameters.Length; j++)
			{
				EditorUtility.DisplayProgressBar("Copying Parameters", $"Copying parameter {j + 1} of {parameters.Length}", (float)j / (float)parameters.Length);
				bool dir;
				UnityEngine.AnimatorControllerParameter animatorControllerParameter = cont.DestroyPredicate(parameters[j], out dir);
				config2[j] = ((dir || isreference3) ? animatorControllerParameter : null);
			}
		}
		finally
		{
			EditorUtility.ClearProgressBar();
		}
	}

	internal static UnityEngine.AnimatorControllerParameter[] CopyParameters(UnityEditor.Animations.AnimatorController asset, UnityEditor.Animations.AnimatorController selection, bool updatedic = false)
	{
		UnityEngine.AnimatorControllerParameter[] parameters = asset.parameters;
		UnityEngine.AnimatorControllerParameter[] array = new UnityEngine.AnimatorControllerParameter[parameters.Length];
		for (int i = 0; i < parameters.Length; i++)
		{
			EditorUtility.DisplayProgressBar("Copying Parameters", $"Copying parameter {i + 1} of {parameters.Length}", (float)i / (float)parameters.Length);
			bool dir;
			UnityEngine.AnimatorControllerParameter animatorControllerParameter = selection.DestroyPredicate(parameters[i], out dir);
			array[i] = ((dir || updatedic) ? animatorControllerParameter : null);
		}
		EditorUtility.ClearProgressBar();
		return array;
	}

	internal static UnityEditor.Animations.AnimatorControllerLayer CopyLayer(UnityEditor.Animations.AnimatorControllerLayer value, UnityEditor.Animations.AnimatorController ivk, int row_role = -1, bool iscfg2 = false)
	{
		_003C_003Ec__DisplayClass128_0 connection = default(_003C_003Ec__DisplayClass128_0);
		connection.m_PublisherObserver = ivk;
		connection.configurationObserver = iscfg2;
		connection.m_WrapperServer = value;
		connection.annotationServer = new UnityEditor.Animations.AnimatorControllerLayer
		{
			name = connection.m_PublisherObserver.MakeUniqueLayerName(connection.m_WrapperServer.name)
		};
		CopyLayerSettings(connection.m_WrapperServer, connection.annotationServer);
		connection.iteratorObserver = new Dictionary<UnityEngine.Object, UnityEngine.Object>();
		connection._ProcObserver = new Dictionary<UnityEngine.Object, UnityEngine.Object>();
		connection.annotationServer.stateMachine = ConnectError(connection.m_WrapperServer.stateMachine, ref connection);
		CalculateError(connection.annotationServer.stateMachine, ref connection);
		TestError(connection.annotationServer.stateMachine, ref connection);
		if (row_role < 0 || row_role > connection.m_PublisherObserver.layers.Length - 1)
		{
			connection.m_PublisherObserver.AddLayer(connection.annotationServer);
		}
		else
		{
			UnityEditor.Animations.AnimatorControllerLayer[] array = connection.m_PublisherObserver.layers;
			ArrayUtility.Insert(ref array, row_role, connection.annotationServer);
			connection.m_PublisherObserver.layers = array;
		}
		return connection.annotationServer;
	}

	internal static void CopyLayerSettings(UnityEditor.Animations.AnimatorControllerLayer key, UnityEditor.Animations.AnimatorControllerLayer ord)
	{
		UnityEditor.Animations.AnimatorController animatorController = AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>(AssetDatabase.GetAssetPath(key.stateMachine));
		float defaultWeight = key.defaultWeight;
		if ((bool)animatorController && animatorController.layers.Length != 0 && animatorController.layers[0].stateMachine == key.stateMachine)
		{
			defaultWeight = 1f;
		}
		ord.defaultWeight = defaultWeight;
		ord.avatarMask = key.avatarMask;
		ord.blendingMode = key.blendingMode;
		ord.iKPass = key.iKPass;
		ord.syncedLayerAffectsTiming = key.syncedLayerAffectsTiming;
		ord.syncedLayerIndex = key.syncedLayerIndex;
	}

	internal static float GetDefaultValue(this UnityEngine.AnimatorControllerParameter instance)
	{
		return instance.type switch
		{
			UnityEngine.AnimatorControllerParameterType.Float => instance.defaultFloat,
			UnityEngine.AnimatorControllerParameterType.Int => instance.defaultInt,
			UnityEngine.AnimatorControllerParameterType.Bool => instance.defaultBool ? 1 : 0,
			_ => 0f,
		};
	}

	internal static void SetDefaultValue(this UnityEngine.AnimatorControllerParameter setup, float cust)
	{
		switch (setup.type)
		{
		case UnityEngine.AnimatorControllerParameterType.Float:
			setup.defaultFloat = cust;
			break;
		case (UnityEngine.AnimatorControllerParameterType)2:
			break;
		case UnityEngine.AnimatorControllerParameterType.Int:
			setup.defaultInt = Mathf.RoundToInt(cust);
			break;
		case UnityEngine.AnimatorControllerParameterType.Bool:
			setup.defaultBool = cust > 0f;
			break;
		}
	}

	internal static UnityEngine.AnimatorControllerParameter AddNewParameter(this UnityEditor.Animations.AnimatorController init, string counter, UnityEngine.AnimatorControllerParameterType tag, float instance2 = 0f)
	{
		UnityEngine.AnimatorControllerParameter animatorControllerParameter = new UnityEngine.AnimatorControllerParameter
		{
			name = counter,
			type = tag,
			defaultBool = (instance2 != 0f),
			defaultInt = (int)instance2,
			defaultFloat = instance2
		};
		init.AddParameter(animatorControllerParameter);
		return animatorControllerParameter;
	}

	internal static UnityEngine.AnimatorControllerParameter RatePredicate(this UnityEditor.Animations.AnimatorController asset, UnityEngine.AnimatorControllerParameter map)
	{
		bool dir;
		return asset.DestroyPredicate(map, out dir);
	}

	internal static UnityEngine.AnimatorControllerParameter DestroyPredicate(this UnityEditor.Animations.AnimatorController var1, UnityEngine.AnimatorControllerParameter cust, out bool dir)
	{
		float attr = 0f;
		switch (cust.type)
		{
		case UnityEngine.AnimatorControllerParameterType.Float:
			attr = cust.defaultFloat;
			break;
		case UnityEngine.AnimatorControllerParameterType.Int:
			attr = cust.defaultInt;
			break;
		case UnityEngine.AnimatorControllerParameterType.Bool:
			attr = (cust.defaultBool ? 1 : 0);
			break;
		}
		return var1.IncludePredicate(cust.name, cust.type, attr, out dir);
	}

	internal static UnityEngine.AnimatorControllerParameter GetPredicate(this UnityEngine.AnimatorControllerParameter instance)
	{
		return new UnityEngine.AnimatorControllerParameter
		{
			name = instance.name,
			type = instance.type,
			defaultBool = instance.defaultBool,
			defaultInt = instance.defaultInt,
			defaultFloat = instance.defaultFloat
		};
	}

	internal static UnityEngine.AnimatorControllerParameter CalcPredicate(this UnityEditor.Animations.AnimatorController i, string connection, UnityEngine.AnimatorControllerParameterType helper, float map2)
	{
		bool pred;
		return i.IncludePredicate(connection, helper, map2, out pred);
	}

	internal static UnityEngine.AnimatorControllerParameter IncludePredicate(this UnityEditor.Animations.AnimatorController task, string pol, UnityEngine.AnimatorControllerParameterType proc, float attr2, out bool pred3)
	{
		UnityEngine.AnimatorControllerParameter[] parameters = task.parameters;
		foreach (UnityEngine.AnimatorControllerParameter animatorControllerParameter in parameters)
		{
			if (!(animatorControllerParameter.name != pol))
			{
				if (animatorControllerParameter.type != proc)
				{
					$"Type mismatch! Parameter {pol} already exists in {task.name} but with type {animatorControllerParameter.type} rather than {proc}".LogColored(LogType.Warning);
				}
				pred3 = false;
				return animatorControllerParameter;
			}
		}
		pred3 = true;
		UnityEngine.AnimatorControllerParameter animatorControllerParameter2 = new UnityEngine.AnimatorControllerParameter
		{
			name = pol,
			type = proc,
			defaultBool = (attr2 != 0f),
			defaultInt = (int)attr2,
			defaultFloat = attr2
		};
		task.AddParameter(animatorControllerParameter2);
		return animatorControllerParameter2;
	}

	internal static bool RunPredicate(this UnityEditor.Animations.AnimatorController ident, string selection, out UnityEngine.Object[] filter)
	{
		filter = null;
		if (!managerProperty)
		{
			managerProperty = true;
			m_ParserProperty = typeof(UnityEditor.Animations.AnimatorController).GetMethod("CollectObjectsUsingParameter", BindingFlags.Instance | BindingFlags.NonPublic);
			if (m_ParserProperty == null)
			{
				Debug.LogWarning("Parameter usage check method not found! Controller parameters may be deleted programmatically without getting checked for usage.");
			}
		}
		if (m_ParserProperty == null)
		{
			return false;
		}
		filter = (UnityEngine.Object[])m_ParserProperty.Invoke(ident, new object[1] { selection });
		return true;
	}

	internal static bool IsExitOrDangling(this AnimatorTransitionBase i)
	{
		if (!i.isExit)
		{
			if (!i.destinationState)
			{
				return !i.destinationStateMachine;
			}
			return false;
		}
		return true;
	}

	internal static int IndexOfBehaviour(this AnimatorState def, StateMachineBehaviour reg)
	{
		return def.behaviours.FindIndex((StateMachineBehaviour b) => b == reg);
	}

	internal static void RemoveBehaviourOfType(this AnimatorState key, Type counter, bool isstate = false)
	{
		if (key.behaviours.TryFindIndex((StateMachineBehaviour b) => b.GetType() == counter, out var c))
		{
			key.RemoveBehaviourAt(c, isstate);
		}
	}

	internal static void RemoveBehaviourAt(this AnimatorState spec, int visitor_Ptr, bool verifytemp = false)
	{
		if (visitor_Ptr >= 0)
		{
			if (verifytemp)
			{
				Undo.RecordObject(spec, "Delete Behaviour");
			}
			StateMachineBehaviour stateMachineBehaviour = spec.behaviours[visitor_Ptr];
			StateMachineBehaviour[] array = spec.behaviours;
			ArrayUtility.RemoveAt(ref array, visitor_Ptr);
			spec.behaviours = array;
			string assetPath = AssetDatabase.GetAssetPath(stateMachineBehaviour);
			if (AssetDatabase.LoadMainAssetAtPath(assetPath) == stateMachineBehaviour)
			{
				AssetDatabase.DeleteAsset(assetPath);
			}
			else if (!verifytemp)
			{
				UnityEngine.Object.DestroyImmediate(stateMachineBehaviour);
			}
			else
			{
				Undo.DestroyObjectImmediate(stateMachineBehaviour);
			}
			EditorUtility.SetDirty(spec);
		}
	}

	internal static bool ConditionSetsMatch(IEnumerable<AnimatorCondition> key, IEnumerable<AnimatorCondition> b)
	{
		Dictionary<AnimatorCondition, int> dictionary = new Dictionary<AnimatorCondition, int>();
		foreach (AnimatorCondition item in key)
		{
			if (dictionary.ContainsKey(item))
			{
				dictionary[item]++;
			}
			else
			{
				dictionary.Add(item, 1);
			}
		}
		foreach (AnimatorCondition item2 in b)
		{
			if (dictionary.ContainsKey(item2))
			{
				dictionary[item2]--;
				continue;
			}
			return false;
		}
		return dictionary.Values.All((int c) => c == 0);
	}

	internal static void Traverse(this UnityEditor.Animations.AnimatorController first, Action<AnimatorStateMachine> result, Action<AnimatorState> dic, Action<AnimatorStateTransitionSet> config2)
	{
		UnityEditor.Animations.AnimatorControllerLayer[] layers = first.layers;
		for (int i = 0; i < layers.Length; i++)
		{
			layers[i].stateMachine.ForEachGraphElement(result, dic, config2);
		}
	}

	internal static void ForEachGraphElement(this AnimatorStateMachine last, Action<AnimatorStateMachine> ivk, Action<AnimatorState> comp, Action<AnimatorStateTransitionSet> instance2, bool evaluateasset3 = true)
	{
		if (ivk != null)
		{
			last.ForEachStateMachine(ivk, evaluateasset3);
		}
		if (comp != null)
		{
			last.AssetPredicate(comp);
		}
		if (instance2 != null)
		{
			last.ForEachTransition(instance2);
		}
	}

	internal static void ForEachRootStateMachine(this UnityEditor.Animations.AnimatorController i, Action<AnimatorStateMachine> pred)
	{
		UnityEditor.Animations.AnimatorControllerLayer[] layers = i.layers;
		foreach (UnityEditor.Animations.AnimatorControllerLayer animatorControllerLayer in layers)
		{
			pred(animatorControllerLayer.stateMachine);
		}
	}

	internal static void ForEachStateMachine(this AnimatorStateMachine init, Action<AnimatorStateMachine> col, bool containsthird = true)
	{
		col(init);
		if (containsthird)
		{
			ChildAnimatorStateMachine[] stateMachines = init.stateMachines;
			foreach (ChildAnimatorStateMachine childAnimatorStateMachine in stateMachines)
			{
				childAnimatorStateMachine.stateMachine.ForEachStateMachine(col);
			}
		}
	}

	internal static void ForEachTransition(this AnimatorStateMachine asset, Action<AnimatorStateTransitionSet> attr, bool moveserv = true)
	{
		if (!asset)
		{
			return;
		}
		AnimatorTransition[] entryTransitions = asset.entryTransitions;
		foreach (AnimatorTransition init in entryTransitions)
		{
			attr(new AnimatorStateTransitionSet(init, AnimatorStateTransitionSet.TransitionSourceType.EntryTransition, asset));
		}
		AnimatorStateTransition[] anyStateTransitions = asset.anyStateTransitions;
		foreach (AnimatorStateTransition init2 in anyStateTransitions)
		{
			attr(new AnimatorStateTransitionSet(init2, AnimatorStateTransitionSet.TransitionSourceType.AnyTransition, asset));
		}
		ChildAnimatorState[] states = asset.states;
		for (int i = 0; i < states.Length; i++)
		{
			ChildAnimatorState childAnimatorState = states[i];
			anyStateTransitions = childAnimatorState.state.transitions;
			foreach (AnimatorStateTransition param in anyStateTransitions)
			{
				attr(new AnimatorStateTransitionSet(param, AnimatorStateTransitionSet.TransitionSourceType.StateTransition, childAnimatorState.state));
			}
		}
		ChildAnimatorStateMachine[] stateMachines = asset.stateMachines;
		for (int i = 0; i < stateMachines.Length; i++)
		{
			ChildAnimatorStateMachine childAnimatorStateMachine = stateMachines[i];
			entryTransitions = asset.GetStateMachineTransitions(childAnimatorStateMachine.stateMachine);
			foreach (AnimatorTransition item in entryTransitions)
			{
				attr(new AnimatorStateTransitionSet(item, AnimatorStateTransitionSet.TransitionSourceType.MachineTransition, childAnimatorStateMachine.stateMachine, asset));
			}
		}
		if (!moveserv)
		{
			return;
		}
		stateMachines = asset.stateMachines;
		for (int i = 0; i < stateMachines.Length; i++)
		{
			ChildAnimatorStateMachine childAnimatorStateMachine2 = stateMachines[i];
			if (childAnimatorStateMachine2.stateMachine != asset)
			{
				childAnimatorStateMachine2.stateMachine.ForEachTransition(attr);
			}
		}
	}

	internal static void ForEachClip(this UnityEditor.Animations.BlendTree var1, Action<AnimationClip> reg, bool dicreguired = true)
	{
		var1.AnyClip(delegate(AnimationClip c)
		{
			reg(c);
			return false;
		}, dicreguired);
	}

	internal static bool AnyClip(this UnityEditor.Animations.BlendTree reference, Func<AnimationClip, bool> cust, bool rejectrule = true)
	{
		ChildMotion[] children = reference.children;
		for (int i = 0; i < children.Length; i++)
		{
			ChildMotion childMotion = children[i];
			if (childMotion.motion == null)
			{
				continue;
			}
			if (!(childMotion.motion is AnimationClip arg))
			{
				if (rejectrule && childMotion.motion is UnityEditor.Animations.BlendTree reference2 && reference2.AnyClip(cust))
				{
					return true;
				}
			}
			else if (cust(arg))
			{
				return true;
			}
		}
		return false;
	}

	internal static void ForEachBlendTree(this UnityEditor.Animations.BlendTree res, Action<UnityEditor.Animations.BlendTree> ord, bool isserv = true, bool isvisitor2 = true)
	{
		res.AnyBlendTree(delegate(UnityEditor.Animations.BlendTree t)
		{
			ord(t);
			return false;
		}, isserv, isvisitor2);
	}

	internal static bool AnyBlendTree(this UnityEditor.Animations.BlendTree key, Func<UnityEditor.Animations.BlendTree, bool> cont, bool excludec = true, bool isident2 = true)
	{
		if (!isident2 || !cont(key))
		{
			return key.children.Any((ChildMotion c) => c.motion is UnityEditor.Animations.BlendTree blendTree && blendTree != null && (cont(blendTree) || (excludec && blendTree.AnyBlendTree(cont, excludec: true, isident2: false))));
		}
		return true;
	}

	internal static void ForgotPredicate(this Motion config, Action<Motion> ivk)
	{
		config.AnyMotion(delegate(UnityEditor.Animations.BlendTree t)
		{
			ivk(t);
			return false;
		}, delegate(AnimationClip c)
		{
			ivk(c);
			return false;
		});
	}

	internal static void StopPredicate(this Motion var1, Action<UnityEditor.Animations.BlendTree> vis, Action<AnimationClip> consumer)
	{
		var1.AnyMotion(delegate(UnityEditor.Animations.BlendTree t)
		{
			vis(t);
			return false;
		}, delegate(AnimationClip c)
		{
			consumer(c);
			return false;
		});
	}

	internal static bool AnyMotion(this Motion i, Func<UnityEditor.Animations.BlendTree, bool> result, Func<AnimationClip, bool> pool)
	{
		if (i == null)
		{
			return false;
		}
		if (i is UnityEditor.Animations.BlendTree blendTree)
		{
			if (result != null && result(blendTree))
			{
				return true;
			}
			ChildMotion[] children = blendTree.children;
			foreach (ChildMotion childMotion in children)
			{
				if (childMotion.motion.AnyMotion(result, pool))
				{
					return true;
				}
			}
		}
		else if (pool != null && i is AnimationClip arg && pool(arg))
		{
			return true;
		}
		return false;
	}

	internal static void PreparePredicate(this UnityEditor.Animations.AnimatorController i, Action<AnimatorState> pol)
	{
		UnityEditor.Animations.AnimatorControllerLayer[] layers = i.layers;
		for (int j = 0; j < layers.Length; j++)
		{
			layers[j].stateMachine.AssetPredicate(pol);
		}
	}

	internal static void AssetPredicate(this AnimatorStateMachine param, Action<AnimatorState> second, bool requiresc = true)
	{
		ChildAnimatorState[] states = param.states;
		foreach (ChildAnimatorState childAnimatorState in states)
		{
			second(childAnimatorState.state);
		}
		if (!requiresc)
		{
			return;
		}
		ChildAnimatorStateMachine[] stateMachines = param.stateMachines;
		for (int i = 0; i < stateMachines.Length; i++)
		{
			ChildAnimatorStateMachine childAnimatorStateMachine = stateMachines[i];
			if (childAnimatorStateMachine.stateMachine != param)
			{
				childAnimatorStateMachine.stateMachine.AssetPredicate(second);
			}
		}
	}

	internal static bool UpdatePredicate(this UnityEditor.Animations.AnimatorController ident, Func<AnimatorState, bool> ord)
	{
		UnityEditor.Animations.AnimatorControllerLayer[] layers = ident.layers;
		for (int i = 0; i < layers.Length; i++)
		{
			if (layers[i].stateMachine.ChangePredicate(ord))
			{
				return true;
			}
		}
		return false;
	}

	internal static bool ChangePredicate(this AnimatorStateMachine last, Func<AnimatorState, bool> second, bool containsdir = true)
	{
		if (last.states.Any((ChildAnimatorState cs) => second(cs.state)))
		{
			return true;
		}
		if (!containsdir)
		{
			return false;
		}
		return last.stateMachines.Where((ChildAnimatorStateMachine cm) => cm.stateMachine != last).Any((ChildAnimatorStateMachine cm) => cm.stateMachine.ChangePredicate(second));
	}

	internal static int GetWriteDefaultsMode(UnityEditor.Animations.AnimatorController i, bool extractselection = true)
	{
		if (!i)
		{
			if (extractselection)
			{
				return 1;
			}
			return 0;
		}
		bool _ThreadServer = true;
		int policyServer = 2;
		i.UpdatePredicate(delegate(AnimatorState s)
		{
			_ThreadServer = false;
			if (!s.writeDefaultValues)
			{
				switch (policyServer)
				{
				case 1:
					policyServer = 2;
					return true;
				case 2:
					policyServer = 0;
					break;
				}
			}
			else
			{
				int num = policyServer;
				if (num == 0)
				{
					policyServer = 2;
					return true;
				}
				if (num == 2)
				{
					policyServer = 1;
				}
			}
			return false;
		});
		if (_ThreadServer)
		{
			policyServer = (extractselection ? 1 : 0);
		}
		return policyServer;
	}

	internal static Dictionary<UnityEngine.Object, AnimatorTransitionRef> MapTransitionTargets(this AnimatorStateMachine def, Dictionary<UnityEngine.Object, AnimatorTransitionRef> cust = null, bool addtemplate = true)
	{
		if (cust == null)
		{
			cust = new Dictionary<UnityEngine.Object, AnimatorTransitionRef>();
		}
		_003C_003Ec__DisplayClass164_0 CS_0024_003C_003E8__locals0 = new _003C_003Ec__DisplayClass164_0 { m_SerializerServer = cust };
		def.ForEachStateMachine(delegate(AnimatorStateMachine m)
		{
			_003C_003Ec__DisplayClass164_1 _003C_003Ec__DisplayClass164_ = new _003C_003Ec__DisplayClass164_1();
			_003C_003Ec__DisplayClass164_._ResolverServer = CS_0024_003C_003E8__locals0;
			_003C_003Ec__DisplayClass164_._PageServer = m;
			if (!(_003C_003Ec__DisplayClass164_._PageServer == null))
			{
				_003C_003Ec__DisplayClass164_._PageServer.ForEachTransition(_003C_003Ec__DisplayClass164_.ManageSetter, moveserv: false);
				foreach (AnimatorState item in _003C_003Ec__DisplayClass164_._PageServer.states.Select(_003C_003Ec.m_ConfigObserver.RateSetter))
				{
					if (!cust.ContainsKey(item))
					{
						cust.Add(item, new AnimatorTransitionRef(item));
					}
				}
				foreach (AnimatorStateMachine item2 in _003C_003Ec__DisplayClass164_._PageServer.stateMachines.Select(_003C_003Ec.m_ConfigObserver.DestroySetter))
				{
					if (!cust.ContainsKey(item2))
					{
						cust.Add(item2, new AnimatorTransitionRef(_003C_003Ec__DisplayClass164_._PageServer, item2));
					}
				}
			}
		}, addtemplate);
		return cust;
	}

	internal static void DestroyAssetObject(UnityEngine.Object config, bool isattr = false)
	{
		string assetPath = AssetDatabase.GetAssetPath(config);
		UnityEngine.Object obj = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(assetPath);
		if (!obj)
		{
			return;
		}
		if (obj != config)
		{
			AssetDatabase.RemoveObjectFromAsset(config);
			if (isattr)
			{
				Undo.DestroyObjectImmediate(config);
			}
			else
			{
				UnityEngine.Object.DestroyImmediate(config);
			}
		}
		else
		{
			AssetDatabase.DeleteAsset(assetPath);
		}
	}

	internal static bool IsSubAsset(UnityEngine.Object param, out UnityEngine.Object result)
	{
		result = AssetDatabase.LoadMainAssetAtPath(AssetDatabase.GetAssetPath(param));
		return param != result;
	}

	internal static void AddSubAsset(UnityEngine.Object asset, UnityEngine.Object counter, bool isutil = true, bool removeinstance2 = false)
	{
		AssetDatabase.AddObjectToAsset(asset, counter);
		if (isutil)
		{
			asset.hideFlags |= HideFlags.HideInHierarchy;
			asset.hideFlags |= HideFlags.HideInInspector;
		}
		if (removeinstance2)
		{
			asset.hideFlags |= HideFlags.NotEditable;
		}
		EditorUtility.SetDirty(counter);
	}

	internal static void SetDirty(this UnityEngine.Object first)
	{
		EditorUtility.SetDirty(first);
	}

	internal static void MarkDirty(this UnityEngine.Object last)
	{
		try
		{
			if (!TryRecordPrefabModifications(last))
			{
				EditorUtility.SetDirty(last);
			}
			if (!(last is GameObject gameObject))
			{
				if (last is Component component)
				{
					EditorSceneManager.MarkSceneDirty(component.gameObject.scene);
				}
			}
			else
			{
				EditorSceneManager.MarkSceneDirty(gameObject.scene);
			}
		}
		catch
		{
		}
	}

	internal static T SearchPredicate<T>(string asset, long versioncaller) where T : UnityEngine.Object
	{
		T val = AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(asset));
		string guid;
		if (val != null)
		{
			if (versioncaller == 0L)
			{
				return val;
			}
			AssetDatabase.TryGetGUIDAndLocalFileIdentifier((UnityEngine.Object)val, out guid, out long localId);
			if (localId == versioncaller)
			{
				return val;
			}
		}
		UnityEngine.Object[] array = AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GUIDToAssetPath(asset));
		foreach (UnityEngine.Object obj in array)
		{
			AssetDatabase.TryGetGUIDAndLocalFileIdentifier(obj, out guid, out long localId2);
			if (localId2 == versioncaller && obj is T result)
			{
				return result;
			}
		}
		return null;
	}

	internal static T RevertPredicate<T>(string item, string result) where T : UnityEngine.Object
	{
		return SearchPredicate<T>(item, string.IsNullOrWhiteSpace(result) ? 0L : long.Parse(result));
	}

	internal static T OrderRules<T>(T setup, string pol) where T : UnityEngine.Object
	{
		string assetPath = AssetDatabase.GetAssetPath(setup);
		UnityEngine.Object obj = AssetDatabase.LoadMainAssetAtPath(assetPath);
		if ((bool)obj)
		{
			if (setup != obj)
			{
				T val = UnityEngine.Object.Instantiate(setup);
				AssetDatabase.CreateAsset(val, pol);
				return val;
			}
			AssetDatabase.CopyAsset(assetPath, pol);
			return AssetDatabase.LoadAssetAtPath<T>(pol);
		}
		return null;
	}

	internal static T CloneSerialized<T>(T task) where T : UnityEngine.Object
	{
		if (!task)
		{
			return null;
		}
		Type type = task.GetType();
		UnityEngine.Object obj = ((!type.IsSubclassOf(typeof(ScriptableObject)) && !(type == typeof(ScriptableObject))) ? ((UnityEngine.Object)Activator.CreateInstance(type)) : ScriptableObject.CreateInstance(type));
		EditorUtility.CopySerialized(task, obj);
		return (T)obj;
	}

	internal static T CloneToAsset<T>(T reference, string vis, out bool proc, bool isinfo2 = true) where T : UnityEngine.Object
	{
		proc = IsSubAsset(reference, out var _);
		T val = CloneSerialized(reference);
		if (!proc || isinfo2)
		{
			AssetDatabase.CreateAsset(val, vis);
		}
		return val;
	}

	internal static T CloneAsSubAsset<T>(T setup, UnityEngine.Object counter) where T : UnityEngine.Object
	{
		T val = CloneSerialized(setup);
		AddSubAsset(val, counter);
		return val;
	}

	internal static void CreateAssetViaSavePanel<T>(Action<T> key, string ord = "Create New File", string control = "New Asset", string asset2 = "asset") where T : UnityEngine.Object
	{
		if (!AssetDatabase.IsValidFolder(lastAssetFolder))
		{
			lastAssetFolder = "Assets";
		}
		control = Path.GetFileNameWithoutExtension(AssetDatabase.GenerateUniqueAssetPath(lastAssetFolder + "/" + control + "." + asset2));
		string text = EditorUtility.SaveFilePanel(ord, lastAssetFolder, control, asset2);
		if (!string.IsNullOrWhiteSpace(text))
		{
			text = FileUtil.GetProjectRelativePath(text);
			if (!text.StartsWith("Assets"))
			{
				"Path must be in the Assets folder!".CloneResolver(LogType.Warning).Log(LogType.Warning);
				return;
			}
			lastAssetFolder = Path.GetDirectoryName(text);
			Type typeFromHandle = typeof(T);
			UnityEngine.Object obj = ((!typeFromHandle.IsSubclassOf(typeof(ScriptableObject)) && !(typeFromHandle == typeof(ScriptableObject))) ? (Activator.CreateInstance(typeFromHandle) as UnityEngine.Object) : ScriptableObject.CreateInstance(typeFromHandle));
			AssetDatabase.CreateAsset(obj, text);
			key?.Invoke(obj as T);
		}
	}

	internal static string FolderField(string asset, string pol)
	{
		using (new GUILayout.HorizontalScope())
		{
			EditorGUILayout.PrefixLabel(pol);
			EditorGUILayout.SelectableLabel(asset, EditorStyles.objectField, GUILayout.Height(16f), GUILayout.ExpandWidth(expand: true));
			if (IconButton(contents().selectFolder))
			{
				string text = asset;
				if (!text.StartsWith("Assets"))
				{
					text = "Assets";
				}
				else
				{
					while (!AssetDatabase.IsValidFolder(text))
					{
						text = Path.GetDirectoryName(text);
					}
				}
				string text2 = EditorUtility.OpenFolderPanel(pol, text, string.Empty);
				if (string.IsNullOrEmpty(text2))
				{
					return asset;
				}
				string projectRelativePath = FileUtil.GetProjectRelativePath(text2);
				if (!projectRelativePath.StartsWith("Assets"))
				{
					"New Path must be a folder within Assets!".LogColored(LogType.Warning);
					return asset;
				}
				asset = projectRelativePath;
			}
			using (new EditorGUI.DisabledScope(!AssetDatabase.IsValidFolder(asset)))
			{
				if (IconButton(contents().ping))
				{
					EditorGUIUtility.PingObject(AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(asset));
				}
			}
		}
		return asset;
	}

	internal static void AddNoteSubAsset(UnityEngine.Object last, string second)
	{
		AssetDatabase.AddObjectToAsset(new TextAsset(second)
		{
			name = second,
			hideFlags = (HideFlags.HideInHierarchy | HideFlags.HideInInspector | HideFlags.NotEditable)
		}, last);
	}

	internal static void PopRules<T>(string asset, string b, T util, Action<T> param2, ValidationResult config3, Action counter4, Action<T> ivk5 = null, bool isord6 = true, string cust7 = null) where T : UnityEngine.Object
	{
		ComputeRules(new GUIContent(asset), b, util, param2, config3, counter4, ivk5, isord6, cust7);
	}

	internal static void ComputeRules<T>(GUIContent i, string attr, T state, Action<T> selection2, ValidationResult pol3, Action visitor4, Action<T> second5 = null, bool containstask6 = true, string asset7 = null) where T : UnityEngine.Object
	{
		if (asset7 == null)
		{
			TryGetAssetExtension(typeof(T), out asset7);
		}
		bool isSet = pol3.isSet;
		bool isValid = pol3.isValid;
		using (new GUILayout.HorizontalScope())
		{
			GUILayout.Label(i, GUILayout.MaxWidth(120f));
			using (new GUILayout.HorizontalScope(EditorStyles.objectField, GUILayout.ExpandHeight(expand: true)))
			{
				GUIColorScope gUIColorScope = (isSet ? new GUIColorScope(GUIColorScope.ColoringType.FG, isValid, validColor, warningColor) : null);
				GUILayout.Label(attr, styles().centeredBoldRichLabel);
				if (isSet)
				{
					gUIColorScope.Dispose();
				}
			}
			Rect def = GUILayoutUtility.GetLastRect();
			Texture2D miniTypeThumbnail = AssetPreview.GetMiniTypeThumbnail(typeof(T));
			if (miniTypeThumbnail == AssetPreview.GetMiniTypeThumbnail(typeof(ScriptableObject)))
			{
				miniTypeThumbnail = AssetPreview.GetMiniTypeThumbnail(typeof(GameObject));
			}
			GUI.DrawTexture(def.SliceLeft(18f, isfield: true, 2f, iscont3: true, isattr4: false).Expand(-1f), miniTypeThumbnail);
			if (isSet)
			{
				Texture image = (isValid ? contents().upToDate.image : contents().warning.texture());
				GUI.Label(def.SliceRight(18f, isserv: true, 4f, isvisitor3: true, istoken4: false).Expand(-1f), isValid ? new GUIContent(image)
				{
					tooltip = "All Good!"
				} : new GUIContent(image)
				{
					tooltip = pol3.message
				}, styles().iconButton);
			}
			AddLinkCursor(def);
			EventWrapper eventWrapper = new EventWrapper(Event.current).IsMouseDown().InRect(def);
			int controlID = GUIUtility.GetControlID(FocusType.Keyboard, def);
			if (containstask6 && GUIUtility.keyboardControl == controlID && DeletePressed())
			{
				selection2(null);
			}
			if (eventWrapper.isValid)
			{
				GUIUtility.keyboardControl = controlID;
				if (!(state == null) && !eventWrapper.IsDoubleClick().IsLeftButton() && !eventWrapper.IsRightButton())
				{
					FocusWindow("ProjectBrowser", isattr: true);
					EditorGUIUtility.PingObject(state);
				}
				else
				{
					ShowObjectPicker(state, typeof(T), null, null, loaddef3: false, null, null, delegate(UnityEngine.Object o)
					{
						if (containstask6 || o != null)
						{
							selection2((T)o);
						}
					});
				}
				eventWrapper.Use();
			}
			HandleDragAndDrop(def, selection2);
			using (new GUILayout.HorizontalScope(GUILayout.MaxWidth(90f)))
			{
				GUILayout.FlexibleSpace();
				visitor4?.Invoke();
				AssetButtons(selection2, state, second5, asset7, containstask6, loadpred4: false);
			}
		}
	}

	internal static void AssetButtons<T>(Action<T> instance, T second, Action<T> rule = null, string token2 = "asset", bool acceptconfig3 = true, bool loadpred4 = true) where T : UnityEngine.Object
	{
		if (instance != null)
		{
			string name = typeof(T).Name;
			if (IconButton(new GUIContent(contents().selectFolder)
			{
				tooltip = "Select from Project"
			}))
			{
				ShowObjectPicker(second, typeof(T), null, null, loaddef3: false, null, null, delegate(UnityEngine.Object o)
				{
					if (acceptconfig3 || o != null)
					{
						instance((T)o);
					}
				});
			}
			string text = "New " + name;
			using (new EditorGUI.DisabledScope(disabled: false))
			{
				if (IconButton(new GUIContent(contents().folderAdded)
				{
					tooltip = "Create " + text
				}))
				{
					CreateAssetViaSavePanel(delegate(T f)
					{
						rule?.Invoke(f);
						instance(f);
					}, "Create " + text, text, token2);
				}
			}
		}
		if (loadpred4)
		{
			PingButton(second);
		}
	}

	internal static bool IsNull(this UnityEngine.Object key)
	{
		return key == null;
	}

	internal static bool IsMissing(this UnityEngine.Object instance, out bool cfg)
	{
		bool flag = (object)instance != null;
		cfg = flag && instance == null;
		return !flag | cfg;
	}

	internal static bool TryGetAssetExtension(Type init, out string token)
	{
		if (assetExtensions.TryGetValue(init, out token))
		{
			return true;
		}
		token = "asset";
		return false;
	}

	internal static void DelayCall(Action spec)
	{
		bool num = _MethodProperty.Count == 0;
		_MethodProperty.Enqueue(spec);
		if (num)
		{
			EditorApplication.delayCall = (EditorApplication.CallbackFunction)Delegate.Remove(EditorApplication.delayCall, new EditorApplication.CallbackFunction(RunDelayedActions));
			EditorApplication.delayCall = (EditorApplication.CallbackFunction)Delegate.Combine(EditorApplication.delayCall, new EditorApplication.CallbackFunction(RunDelayedActions));
		}
	}

	internal static void DelayCallOnHierarchyGui(Action config, bool isb = true)
	{
		bool num = _SchemaProperty.Count == 0;
		_SchemaProperty.Enqueue(config);
		if (num)
		{
			EditorApplication.hierarchyWindowItemOnGUI = (EditorApplication.HierarchyWindowItemCallback)Delegate.Remove(EditorApplication.hierarchyWindowItemOnGUI, new EditorApplication.HierarchyWindowItemCallback(RunHierarchyDelayedCalls));
			EditorApplication.hierarchyWindowItemOnGUI = (EditorApplication.HierarchyWindowItemCallback)Delegate.Combine(EditorApplication.hierarchyWindowItemOnGUI, new EditorApplication.HierarchyWindowItemCallback(RunHierarchyDelayedCalls));
		}
		if (isb)
		{
			EditorApplication.RepaintHierarchyWindow();
		}
	}

	private static void RunDelayedActions()
	{
		while (_MethodProperty.Count != 0)
		{
			Action action = _MethodProperty.Dequeue();
			try
			{
				action();
			}
			catch (Exception exception)
			{
				Debug.LogException(exception);
			}
		}
		EditorApplication.delayCall = (EditorApplication.CallbackFunction)Delegate.Remove(EditorApplication.delayCall, new EditorApplication.CallbackFunction(RunDelayedActions));
	}

	private static void RunHierarchyDelayedCalls(int end_init, Rect connection)
	{
		while (_SchemaProperty.Count != 0)
		{
			Action action = _SchemaProperty.Dequeue();
			try
			{
				action();
			}
			catch (Exception exception)
			{
				Debug.LogException(exception);
			}
		}
		EditorApplication.hierarchyWindowItemOnGUI = (EditorApplication.HierarchyWindowItemCallback)Delegate.Remove(EditorApplication.hierarchyWindowItemOnGUI, new EditorApplication.HierarchyWindowItemCallback(RunHierarchyDelayedCalls));
	}

	internal static async Task<T> QueryRules<T>(this Task<T> config, Action<T> token, Action<Exception> c = null, Action last2 = null, Action connection3 = null, Action ident4 = null)
	{
		object obj;
		try
		{
			obj = await config;
		}
		catch
		{
			obj = default(T);
		}
		if (!config.IsCompleted)
		{
			Debug.LogError("FATAL ERROR! Task not completed?");
		}
		else
		{
			if (connection3 != null)
			{
				try
				{
					connection3();
				}
				catch (Exception exception)
				{
					Debug.LogException(exception);
					throw;
				}
			}
			if (config.IsFaulted && !config.IsCanceled)
			{
				Exception baseException = config.Exception.GetBaseException();
				if (c != null)
				{
					try
					{
						c(baseException);
					}
					catch (Exception ex)
					{
						Debug.LogException(ex);
						throw ex;
					}
				}
				else
				{
					Debug.LogException(baseException);
				}
			}
			else if (!config.IsFaulted && config.IsCanceled)
			{
				if (last2 != null)
				{
					try
					{
						last2();
					}
					catch (Exception ex2)
					{
						Debug.LogException(ex2);
						throw ex2;
					}
				}
			}
			else
			{
				try
				{
					token((T)obj);
				}
				catch (Exception ex3)
				{
					Debug.LogException(ex3);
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
					Debug.LogException(ex4);
					throw ex4;
				}
			}
		}
		return (T)obj;
	}

	internal static AvatarMask CreateBaseLayerMask(UnityEditor.Animations.AnimatorController setup)
	{
		bool flag;
		if ((flag = setup.layers[0].avatarMask != null) && EditorUtility.DisplayDialog("Existing Mask!", "The Base Layer already uses a mask! Continue Anyway?", "Continue", "Cancel"))
		{
			flag = false;
		}
		if (!flag)
		{
			AvatarMask avatarMask = CreateEmptyMask();
			avatarMask.EnsureRootTransformPath();
			for (int i = 1; i < setup.layers.Length; i++)
			{
				UnityEditor.Animations.AnimatorControllerLayer animatorControllerLayer = setup.layers[i];
				if ((bool)animatorControllerLayer.avatarMask)
				{
					avatarMask.MergeFrom(animatorControllerLayer.avatarMask);
				}
			}
			avatarMask.EnsureTransformPaths();
			return avatarMask;
		}
		return null;
	}

	internal static AvatarMask CreateCombinedMask(UnityEditor.Animations.AnimatorController asset, Transform cust)
	{
		AvatarMask avatarMask = CreateEmptyMask();
		avatarMask.EnsureRootTransformPath();
		UnityEditor.Animations.AnimatorControllerLayer[] layers = asset.layers;
		foreach (UnityEditor.Animations.AnimatorControllerLayer var in layers)
		{
			avatarMask.MergeFrom(CreateMaskForLayer(var, cust));
		}
		avatarMask.EnsureTransformPaths();
		return avatarMask;
	}

	internal static AvatarMask CreateMaskForLayer(UnityEditor.Animations.AnimatorControllerLayer var1, Transform reg)
	{
		AvatarMask m_PredicateServer = new AvatarMask();
		Transform transform = reg;
		if (!reg)
		{
			transform = new GameObject("Dummy").transform;
		}
		m_PredicateServer.AddTransformPath(transform, recursive: false);
		if (!reg)
		{
			UnityEngine.Object.DestroyImmediate(transform.gameObject);
		}
		for (int i = 0; i < 13; i++)
		{
			m_PredicateServer.SetHumanoidBodyPartActive((AvatarMaskBodyPart)i, value: false);
		}
		HashSet<string> m_QueueServer = new HashSet<string>();
		var1.stateMachine.AssetPredicate(delegate(AnimatorState s)
		{
			s.motion.StopPredicate(null, delegate(AnimationClip c)
			{
				foreach (EditorCurveBinding item in AnimationUtility.GetCurveBindings(c).Concat(AnimationUtility.GetObjectReferenceCurveBindings(c)))
				{
					if (item.path == string.Empty)
					{
						if (item.type == typeof(Animator) && TryGetBodyPart(item.propertyName, out var visitor))
						{
							m_PredicateServer.SetHumanoidBodyPartActive(visitor, value: true);
						}
					}
					else
					{
						TempGameObjectHierarchy tempGameObjectHierarchy = null;
						Transform transform2;
						if ((bool)reg)
						{
							transform2 = reg.Find(item.path);
						}
						else
						{
							tempGameObjectHierarchy = new TempGameObjectHierarchy(item.path);
							transform2 = tempGameObjectHierarchy.gameObjects.Last().transform;
						}
						if ((bool)transform2 && !m_QueueServer.Contains(item.path))
						{
							m_PredicateServer.AddTransformPath(transform2, recursive: false);
							m_QueueServer.Add(item.path);
						}
						tempGameObjectHierarchy?.Destroy();
					}
				}
			});
		});
		m_PredicateServer.EnsureTransformPaths();
		return m_PredicateServer;
	}

	internal static void EnsureRootTransformPath(this AvatarMask spec, bool compareselection = false)
	{
		if (compareselection || spec.transformCount == 0)
		{
			GameObject gameObject = new GameObject();
			spec.AddTransformPath(gameObject.transform);
			UnityEngine.Object.DestroyImmediate(gameObject);
		}
	}

	internal static void EnsureTransformPaths(this AvatarMask config, bool compareb = false)
	{
		config.EnsureRootTransformPath();
		if (compareb || config.transformCount <= 1)
		{
			GameObject gameObject = new GameObject();
			GameObject gameObject2 = new GameObject("Dummy Transform");
			gameObject2.transform.parent = gameObject.transform;
			config.AddTransformPath(gameObject2.transform);
			UnityEngine.Object.DestroyImmediate(gameObject);
			UnityEngine.Object.DestroyImmediate(gameObject2);
		}
	}

	internal static void AddTransformPath(this AvatarMask res, string connection)
	{
		TempGameObjectHierarchy tempGameObjectHierarchy = new TempGameObjectHierarchy(connection);
		res.AddTransformPath(tempGameObjectHierarchy.gameObjects.Last().transform);
		tempGameObjectHierarchy.Destroy();
	}

	internal static void MergeFrom(this AvatarMask v, AvatarMask token)
	{
		for (int i = 0; i < 13; i++)
		{
			if (token.GetHumanoidBodyPartActive((AvatarMaskBodyPart)i))
			{
				v.SetHumanoidBodyPartActive((AvatarMaskBodyPart)i, value: true);
			}
		}
		List<(string, bool)> transformPaths = token.GetTransformPaths();
		if (transformPaths.Count <= 0)
		{
			return;
		}
		HashSet<string> setterServer = v.GetTransformPathSet();
		foreach (var item2 in transformPaths.Where(((string, bool) s) => !setterServer.Contains(s.Item1) && s.Item2))
		{
			string item = item2.Item1;
			v.AddTransformPath(item);
			setterServer.Add(item);
		}
	}

	internal static List<(string, bool)> GetTransformPaths(this AvatarMask def)
	{
		List<(string, bool)> list = new List<(string, bool)>();
		int transformCount = def.transformCount;
		for (int i = 0; i < transformCount; i++)
		{
			list.Add((def.GetTransformPath(i), def.GetTransformActive(i)));
		}
		return list;
	}

	internal static HashSet<string> GetTransformPathSet(this AvatarMask task)
	{
		HashSet<string> hashSet = new HashSet<string>();
		int transformCount = task.transformCount;
		for (int i = 0; i < transformCount; i++)
		{
			hashSet.Add(task.GetTransformPath(i));
		}
		return hashSet;
	}

	internal static bool TryGetBodyPart(string setup, out AvatarMaskBodyPart visitor)
	{
		string[] source = new string[3] { "Arm", "Forearm", "Shoulder" };
		string[] source2 = new string[3] { "Leg", "Foot", "Toes" };
		string[] source3 = new string[4] { "Neck", "Head", "Eye", "Jaw" };
		string[] source4 = new string[2] { "Chest", "Spine" };
		bool flag = setup.Contains("Left");
		if (setup.Contains("Hand"))
		{
			visitor = (flag ? AvatarMaskBodyPart.LeftFingers : AvatarMaskBodyPart.RightFingers);
			return true;
		}
		if (setup.Contains("Root"))
		{
			visitor = AvatarMaskBodyPart.Root;
			return true;
		}
		if (source4.Any(setup.Contains))
		{
			visitor = AvatarMaskBodyPart.Body;
			return true;
		}
		if (!source.Any(setup.Contains))
		{
			if (!source2.Any(setup.Contains))
			{
				if (!source3.Any(setup.Contains))
				{
					visitor = AvatarMaskBodyPart.LastBodyPart;
					return false;
				}
				visitor = AvatarMaskBodyPart.Head;
				return true;
			}
			visitor = (flag ? AvatarMaskBodyPart.LeftLeg : AvatarMaskBodyPart.RightLeg);
			return true;
		}
		visitor = (flag ? AvatarMaskBodyPart.LeftArm : AvatarMaskBodyPart.RightArm);
		return true;
	}

	internal static AvatarMask CreateEmptyMask()
	{
		AvatarMask avatarMask = new AvatarMask();
		for (int i = 0; i < 13; i++)
		{
			avatarMask.SetHumanoidBodyPartActive((AvatarMaskBodyPart)i, value: false);
		}
		return avatarMask;
	}

	internal static void HandleDragAndDrop<T>(Rect ident, Action<T> ivk, Func<T, bool> control = null, Action ident2 = null) where T : UnityEngine.Object
	{
		Event current = Event.current;
		if ((current.type == EventType.DragPerform || current.type == EventType.DragUpdated) && ident.Contains(current.mousePosition))
		{
			T val = (typeof(T).IsSubclassOf(typeof(Component)) ? DragAndDrop.objectReferences.Select(delegate(UnityEngine.Object o)
			{
				GameObject obj = o as GameObject;
				return ((object)obj == null) ? null : obj.GetComponent<T>();
			}).FirstOrDefault((T c) => c != null && (control?.Invoke(c) ?? true)) : DragAndDrop.objectReferences.OfType<T>().FirstOrDefault((T el) => control?.Invoke(el) ?? true));
			bool flag;
			if (flag = val != null)
			{
				ident2?.Invoke();
				DragAndDrop.visualMode = DragAndDropVisualMode.Copy;
			}
			if (current.type == EventType.DragPerform && flag)
			{
				DragAndDrop.AcceptDrag();
				ivk(val);
			}
			current.Use();
		}
	}

	internal static void HandleMultiDragAndDrop<T>(Rect value, Action<IEnumerable<T>> ord, Func<T, bool> filter = null, Action asset2 = null) where T : UnityEngine.Object
	{
		Event current = Event.current;
		if ((current.type == EventType.DragPerform || current.type == EventType.DragUpdated) && value.Contains(current.mousePosition))
		{
			T[] array = (typeof(T).IsSubclassOf(typeof(Component)) ? (from c in DragAndDrop.objectReferences.Select(delegate(UnityEngine.Object o)
				{
					GameObject obj = o as GameObject;
					return ((object)obj == null) ? null : obj.GetComponent<T>();
				})
				where c != null && (filter?.Invoke(c) ?? true)
				select c).ToArray() : (from o in DragAndDrop.objectReferences.OfType<T>()
				where o != null && (filter?.Invoke(o) ?? true)
				select o).ToArray());
			bool flag;
			if (flag = array.Length != 0)
			{
				asset2?.Invoke();
				DragAndDrop.visualMode = DragAndDropVisualMode.Copy;
			}
			if (current.type == EventType.DragPerform && flag)
			{
				DragAndDrop.AcceptDrag();
				ord(array);
			}
			current.Use();
		}
	}

	internal static PositionFlag AnchorPicker(PositionFlag key, Rect vis, PositionFlag util = PositionFlag.All)
	{
		AddCursorRect(vis, MouseCursor.Pan);
		float num = vis.width / 3f;
		float num2 = vis.height / 3f;
		foreach (PositionFlag flag in PositionFlag.All.GetFlags())
		{
			if (flag == (PositionFlag)0 || (flag & (flag - 1)) != 0)
			{
				continue;
			}
			Rect rect = vis;
			if (!flag.PrintPage())
			{
				if (!flag.SearchPage())
				{
					rect.x += num;
				}
			}
			else
			{
				rect.x += num * 2f;
			}
			if (flag.OrderResolver())
			{
				rect.y += num2 * 2f;
			}
			else if (!flag.RevertPage())
			{
				rect.y += num2;
			}
			rect.width = num;
			rect.height = num2;
			float num3 = 3f;
			float num4 = 1.5f;
			Rect key2 = rect;
			key2.x += num4;
			key2.y += num4;
			key2.width -= num3;
			key2.height -= num3;
			DrawRoundedRect(key2, Color.clear, Color.grey);
			if (util.HasFlag(flag))
			{
				if (Event.current.type == EventType.Repaint)
				{
					if (rect.Contains(Event.current.mousePosition))
					{
						key = flag;
						DrawRoundedRect(rect, new Color(0.5f, 1f, 0.5f, 0.33f), Color.clear);
					}
					else
					{
						DrawRoundedRect(rect, new Color(0.5f, 0.5f, 0.5f, 0.3f), Color.clear);
					}
				}
			}
			else
			{
				DrawRoundedRect(rect, new Color(1f, 0.5f, 0.5f, 0.5f), Color.clear);
			}
		}
		return key;
	}

	internal static void FlushRules<T>(SerializedProperty init) where T : UnityEngine.Object
	{
		bool hasMultipleDifferentValues;
		if (!(hasMultipleDifferentValues = init.hasMultipleDifferentValues))
		{
			for (int i = 0; i < init.arraySize; i++)
			{
				SerializedProperty arrayElementAtIndex = init.GetArrayElementAtIndex(i);
				if (arrayElementAtIndex == null)
				{
					continue;
				}
				if (arrayElementAtIndex.objectReferenceValue == null)
				{
					init.DeleteArrayElementAtIndex(i);
					i--;
					continue;
				}
				using (new GUILayout.HorizontalScope())
				{
					EditorGUILayout.PropertyField(arrayElementAtIndex, GUIContent.none);
					if (Button(contents().removeSelection, styles().iconButton))
					{
						init.DeleteArrayElementAtIndex(i);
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
		HandleMultiDragAndDrop<T>(controlRect, init.AddToArray<T>);
		if (ClickArea(controlRect))
		{
			ShowObjectPicker(null, typeof(T), null, null, loaddef3: true, null, delegate(UnityEngine.Object o)
			{
				init.ConnectRules<T>(o.AsComponentOrAsset<T>());
			});
		}
	}

	internal static void ConnectRules<T>(this SerializedProperty last, params T[] elements) where T : UnityEngine.Object
	{
		last.AddToArray(elements);
	}

	internal static void AddToArray<T>(this SerializedProperty config, IEnumerable<T> second) where T : UnityEngine.Object
	{
		T[] enumerable = (second as T[]) ?? second.ToArray();
		config.ForEachTargetProperty(delegate(SerializedProperty sp)
		{
			T[] array = enumerable;
			for (int i = 0; i < array.Length; i++)
			{
				_003C_003Ec__DisplayClass210_1<T> _003C_003Ec__DisplayClass210_ = new _003C_003Ec__DisplayClass210_1<T>();
				_003C_003Ec__DisplayClass210_.e = array[i];
				if (sp.FindLastArrayIndex(_003C_003Ec__DisplayClass210_.MoveConnection) < 0)
				{
					sp.GetArrayElementAtIndex(++sp.arraySize - 1).objectReferenceValue = _003C_003Ec__DisplayClass210_.e;
				}
			}
			sp.serializedObject.ApplyModifiedProperties();
		});
	}

	internal static void TestRules<T>(this SerializedProperty reference, params T[] elements) where T : UnityEngine.Object
	{
		reference.RemoveFromArray(elements);
	}

	internal static void RemoveFromArray<T>(this SerializedProperty instance, IEnumerable<T> map) where T : UnityEngine.Object
	{
		T[] enumerable = (map as T[]) ?? map.ToArray();
		instance.ForEachTargetProperty(delegate(SerializedProperty sp)
		{
			T[] array = enumerable;
			for (int i = 0; i < array.Length; i++)
			{
				_003C_003Ec__DisplayClass212_1<T> _003C_003Ec__DisplayClass212_ = new _003C_003Ec__DisplayClass212_1<T>();
				_003C_003Ec__DisplayClass212_.e = array[i];
				int num = sp.FindLastArrayIndex(_003C_003Ec__DisplayClass212_.CallConnection);
				if (num >= 0)
				{
					sp.DeleteArrayElementAtIndex(num);
				}
			}
			sp.serializedObject.ApplyModifiedProperties();
		});
	}

	internal static void ValidateRules<T>(this SerializedProperty config, bool countsecond, params T[] elements) where T : UnityEngine.Object
	{
		config.CustomizeRules(elements, countsecond);
	}

	internal static void CustomizeRules<T>(this SerializedProperty first, IEnumerable<T> result, bool extractfilter) where T : UnityEngine.Object
	{
		if (extractfilter)
		{
			first.AddToArray(result);
		}
		else
		{
			first.RemoveFromArray(result);
		}
	}

	internal static int FindLastArrayIndex(this SerializedProperty asset, Func<SerializedProperty, int, bool> attr)
	{
		int num = asset.arraySize - 1;
		while (num >= 0)
		{
			SerializedProperty arrayElementAtIndex = asset.GetArrayElementAtIndex(num);
			if (!attr(arrayElementAtIndex, num))
			{
				num--;
				continue;
			}
			return num;
		}
		return -1;
	}

	internal static void ForEachTargetProperty(this SerializedProperty instance, Action<SerializedProperty> pred)
	{
		if (instance.hasMultipleDifferentValues)
		{
			string propertyPath = instance.propertyPath;
			UnityEngine.Object[] targetObjects = instance.serializedObject.targetObjects;
			for (int i = 0; i < targetObjects.Length; i++)
			{
				SerializedProperty obj = new SerializedObject(targetObjects[i]).FindProperty(propertyPath);
				pred(obj);
			}
		}
		else
		{
			pred(instance);
		}
	}

	internal static bool GetRules<T>(this T[] key, bool requiresord = false)
	{
		if (key != null && key.Length != 0)
		{
			if (requiresord)
			{
				return key.All((T e) => e == null);
			}
			return false;
		}
		return true;
	}

	internal static bool CalcRules(this IList last, bool dosecond = false)
	{
		if (last != null && last.Count != 0)
		{
			if (dosecond)
			{
				return last.Cast<object>().All((object e) => e == null);
			}
			return false;
		}
		return true;
	}

	internal static void LogEach<T>(this IEnumerable<T> v, Func<T, string> counter)
	{
		foreach (T item in v)
		{
			Debug.Log(counter(item));
		}
	}

	internal static IEnumerable<T> Distinct<T>(this IEnumerable<T> config, Func<T, T, bool> cont)
	{
		HashSet<T> seen = new HashSet<T>();
		foreach (T element in config)
		{
			if (!seen.Any((T seenElement) => cont(element, seenElement)))
			{
				seen.Add(element);
				yield return element;
			}
		}
	}

	internal static IEnumerable<T> WhereNotNull<T>(this IEnumerable<T> info)
	{
		return info.Where((T x) => x != null);
	}

	internal static IEnumerable<T> Except<T>(this IEnumerable<T> setup, IEnumerable<T> reg, Func<T, T, bool> temp)
	{
		T[] otherArr = (reg as T[]) ?? reg.ToArray();
		foreach (T element in setup)
		{
			if (!otherArr.Any((T otherElement) => temp(element, otherElement)))
			{
				yield return element;
			}
		}
	}

	internal static IEnumerable<T> Cast<T>(this IEnumerator init)
	{
		while (init.MoveNext())
		{
			yield return (T)init.Current;
		}
	}

	internal static IEnumerable<T> DeleteRules<T>(this IEnumerable key)
	{
		return key.Cast<T>();
	}

	internal static void ForEach<T>(this IEnumerable asset, Action<T> connection)
	{
		foreach (object item in asset)
		{
			connection((T)item);
		}
	}

	internal static TT GetValueOrDefault<T, TT>(this Dictionary<T, TT> ident, T pred, TT rule)
	{
		if (!ident.TryGetValue(pred, out var value))
		{
			return rule;
		}
		return value;
	}

	internal static GameObject InstantiatePrefab(GameObject spec, Transform cont, bool istemplate = true, bool isconnection2 = true, bool havex3 = false)
	{
		GameObject gameObject = (GameObject)PrefabUtility.InstantiatePrefab(spec, cont);
		if (istemplate)
		{
			PrefabUtility.UnpackPrefabInstance(gameObject, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
		}
		if (isconnection2)
		{
			Transform transform = gameObject.transform;
			transform.localPosition = Vector3.zero;
			transform.localRotation = Quaternion.identity;
			transform.localScale = Vector3.one;
		}
		if (havex3)
		{
			gameObject.hideFlags |= HideFlags.HideInHierarchy | HideFlags.DontSaveInEditor | HideFlags.DontSaveInBuild;
		}
		return gameObject;
	}

	internal static void RecordPrefabChange(GameObject var1)
	{
		if (PrefabUtility.IsPartOfAnyPrefab(var1))
		{
			PrefabUtility.RecordPrefabInstancePropertyModifications(PrefabUtility.GetOutermostPrefabInstanceRoot(var1));
		}
	}

	internal static Dictionary<Transform, Transform> MapTransformsTo(Transform asset, Transform col, bool usefield, params Transform[] transformsToFind)
	{
		Dictionary<Transform, Transform> dictionary = new Dictionary<Transform, Transform>();
		foreach (Transform transform in transformsToFind)
		{
			if (transform.IsChildOf(asset))
			{
				string n = AnimationUtility.CalculateTransformPath(transform, asset);
				Transform transform2 = col.Find(n);
				if (!(transform2 == null && usefield))
				{
					dictionary.Add(transform, transform2);
				}
			}
			else if (!usefield)
			{
				dictionary.Add(transform, null);
			}
		}
		return dictionary;
	}

	internal static Dictionary<T, T> MapComponentsTo<T>(Transform reference, Transform second, bool isutil, params T[] componentsToFind) where T : Component
	{
		Dictionary<T, T> dictionary = new Dictionary<T, T>();
		foreach (T val in componentsToFind)
		{
			if (val.transform.IsChildOf(reference))
			{
				string n = AnimationUtility.CalculateTransformPath(val.transform, reference);
				Transform transform = second.Find(n);
				if (transform == null)
				{
					if (!isutil)
					{
						dictionary.Add(val, null);
					}
					continue;
				}
				T[] components = val.GetComponents<T>();
				T[] components2 = transform.GetComponents<T>();
				int num = Array.IndexOf(components, val);
				if (!(num >= components2.Length && isutil))
				{
					dictionary.Add(val, components2[num]);
				}
			}
			else if (!isutil)
			{
				dictionary.Add(val, null);
			}
		}
		return dictionary;
	}

	internal static Component GetOrAddComponent(this GameObject var1, Type counter)
	{
		Component component = var1.GetComponent(counter);
		if (component == null)
		{
			component = var1.AddComponent(counter);
		}
		return component;
	}

	internal static T VerifyRules<T>(this GameObject v) where T : Component
	{
		T val = v.GetComponent<T>();
		if (val == null)
		{
			val = v.AddComponent<T>();
		}
		return val;
	}

	internal static Type RequireQualifiedType(string config)
	{
		Type type = Type.GetType(config);
		if (type == null)
		{
			throw new Exception("Type \"" + config + "\" not found.");
		}
		return type;
	}

	internal static Type RequireType(string param)
	{
		Type type = FindType(param);
		if (type == null)
		{
			throw new Exception("Type \"" + param + "\" not found.");
		}
		return type;
	}

	internal static Type FindType(string task)
	{
		Type type = Type.GetType(task);
		if (type != null)
		{
			return type;
		}
		Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
		int num = 0;
		while (true)
		{
			if (num < assemblies.Length)
			{
				Type[] types = assemblies[num].GetTypes();
				type = types.FirstOrDefault((Type t) => t.FullName == task);
				if (!(type != null))
				{
					type = types.FirstOrDefault((Type t) => t.Name == task);
					if (type != null)
					{
						break;
					}
					num++;
					continue;
				}
				return type;
			}
			return null;
		}
		return type;
	}

	internal static GUIContent ToContent(this SerializedProperty param)
	{
		return new GUIContent(param.displayName, param.tooltip);
	}

	internal static T[] Args<T>(params T[] arg)
	{
		return arg;
	}

	internal static object GetValue(this SerializedProperty asset)
	{
		SerializedPropertyType propertyType = asset.propertyType;
		switch (propertyType)
		{
		default:
			return null;
		case SerializedPropertyType.Integer:
			return asset.intValue;
		case SerializedPropertyType.Boolean:
			return asset.boolValue;
		case SerializedPropertyType.Float:
			return asset.floatValue;
		case SerializedPropertyType.String:
			return asset.stringValue;
		case SerializedPropertyType.Color:
			return asset.colorValue;
		case SerializedPropertyType.ObjectReference:
			return asset.objectReferenceValue;
		case SerializedPropertyType.LayerMask:
			return asset.intValue;
		case SerializedPropertyType.Enum:
			return asset.enumValueIndex;
		case SerializedPropertyType.Vector2:
			return asset.vector2Value;
		case SerializedPropertyType.Vector3:
			return asset.vector3Value;
		case SerializedPropertyType.Vector4:
			return asset.vector4Value;
		case SerializedPropertyType.Rect:
			return asset.rectValue;
		case SerializedPropertyType.ArraySize:
			return asset.arraySize;
		case SerializedPropertyType.Character:
			return (char)asset.intValue;
		case SerializedPropertyType.AnimationCurve:
			return asset.animationCurveValue;
		case SerializedPropertyType.Bounds:
			return asset.boundsValue;
		case SerializedPropertyType.Quaternion:
			return asset.quaternionValue;
		case SerializedPropertyType.ExposedReference:
			return asset.exposedReferenceValue;
		case SerializedPropertyType.FixedBufferSize:
			return asset.fixedBufferSize;
		case SerializedPropertyType.Vector2Int:
			return asset.vector2IntValue;
		case SerializedPropertyType.Vector3Int:
			return asset.vector3IntValue;
		case SerializedPropertyType.RectInt:
			return asset.rectIntValue;
		case SerializedPropertyType.BoundsInt:
			return asset.boundsIntValue;
		case SerializedPropertyType.Generic:
		case SerializedPropertyType.Gradient:
		case SerializedPropertyType.ManagedReference:
			Debug.LogWarning("Property type " + propertyType.ToString() + " does not support get value.");
			return null;
		}
	}

	internal static void SetValue(this SerializedProperty def, object ivk)
	{
		SerializedPropertyType propertyType = def.propertyType;
		switch (propertyType)
		{
		case SerializedPropertyType.Integer:
			def.intValue = (int)ivk;
			break;
		case SerializedPropertyType.Boolean:
			def.boolValue = (bool)ivk;
			break;
		case SerializedPropertyType.Float:
			def.floatValue = (float)ivk;
			break;
		case SerializedPropertyType.String:
			def.stringValue = (string)ivk;
			break;
		case SerializedPropertyType.Color:
			def.colorValue = (Color)ivk;
			break;
		case SerializedPropertyType.ObjectReference:
			def.objectReferenceValue = (UnityEngine.Object)ivk;
			break;
		case SerializedPropertyType.LayerMask:
			def.intValue = (int)ivk;
			break;
		case SerializedPropertyType.Enum:
			def.enumValueIndex = (int)ivk;
			break;
		case SerializedPropertyType.Vector2:
			def.vector2Value = (Vector2)ivk;
			break;
		case SerializedPropertyType.Vector3:
			def.vector3Value = (Vector3)ivk;
			break;
		case SerializedPropertyType.Vector4:
			def.vector4Value = (Vector4)ivk;
			break;
		case SerializedPropertyType.Rect:
			def.rectValue = (Rect)ivk;
			break;
		case SerializedPropertyType.ArraySize:
			def.arraySize = (int)ivk;
			break;
		case SerializedPropertyType.Character:
			def.intValue = (char)ivk;
			break;
		case SerializedPropertyType.AnimationCurve:
			def.animationCurveValue = (AnimationCurve)ivk;
			break;
		case SerializedPropertyType.Bounds:
			def.boundsValue = (Bounds)ivk;
			break;
		case SerializedPropertyType.Quaternion:
			def.quaternionValue = (Quaternion)ivk;
			break;
		case SerializedPropertyType.ExposedReference:
			def.exposedReferenceValue = (UnityEngine.Object)ivk;
			break;
		case SerializedPropertyType.Vector2Int:
			def.vector2IntValue = (Vector2Int)ivk;
			break;
		case SerializedPropertyType.Vector3Int:
			def.vector3IntValue = (Vector3Int)ivk;
			break;
		case SerializedPropertyType.RectInt:
			def.rectIntValue = (RectInt)ivk;
			break;
		case SerializedPropertyType.BoundsInt:
			def.boundsIntValue = (BoundsInt)ivk;
			break;
		case SerializedPropertyType.Generic:
		case SerializedPropertyType.Gradient:
		case SerializedPropertyType.FixedBufferSize:
		case SerializedPropertyType.ManagedReference:
			Debug.LogWarning("Property type " + propertyType.ToString() + " does not support set value.");
			break;
		}
	}

	internal static bool TryMakeNameUnique(string last, Func<string, bool> ivk, out string rule)
	{
		rule = SortRules(last, ivk);
		return rule != last;
	}

	internal static string ChangeRules(string setup, IEnumerable<string> ord)
	{
		HashSet<string> m_ConsumerServer = (ord as HashSet<string>) ?? new HashSet<string>(ord);
		return SortRules(setup, (string s) => !m_ConsumerServer.Contains(s));
	}

	internal static string SortRules(string instance, Func<string, bool> cfg)
	{
		if (cfg(instance))
		{
			return instance;
		}
		if (!TryGetTrailingNumber(instance, out var i))
		{
			i = 1;
		}
		string arg;
		for (arg = StripNumberSuffix(instance); !cfg($"{arg} {i}"); i++)
		{
		}
		return $"{arg} {i}";
	}

	internal static string StripNumberSuffix(string ident)
	{
		return Regex.Replace(ident, "(?=.*) \\d+$", string.Empty);
	}

	internal static bool TryGetTrailingNumber(string info, out int b)
	{
		b = 0;
		if (string.IsNullOrWhiteSpace(info))
		{
			return false;
		}
		Match match = Regex.Match(info, "(?=.*)(\\d+)$");
		if (match.Success)
		{
			b = int.Parse(match.Groups[1].Value);
			return true;
		}
		return false;
	}

	internal static void UnmaximizeAllWindows()
	{
		EditorWindow[] array = Resources.FindObjectsOfTypeAll<EditorWindow>();
		foreach (EditorWindow editorWindow in array)
		{
			if (!(editorWindow == null))
			{
				editorWindow.maximized = false;
			}
		}
	}

	internal static EditorWindow FindWindow(string v)
	{
		if (structProperty == null)
		{
			structProperty = new Dictionary<string, Type>();
		}
		if (!structProperty.ContainsKey(v))
		{
			Type type = FindType(v);
			if (type == null)
			{
				return null;
			}
			structProperty.Add(v, type);
		}
		return Resources.FindObjectsOfTypeAll(structProperty[v]).FirstOrDefault() as EditorWindow;
	}

	internal static bool TryFindWindow(string i, out EditorWindow pol)
	{
		pol = FindWindow(i);
		return pol != null;
	}

	internal static void FocusWindow(string config, bool isattr = false)
	{
		if (!TryFindWindow(config, out var pol))
		{
			return;
		}
		EditorWindow focusedWindow = EditorWindow.focusedWindow;
		if (!(focusedWindow == pol))
		{
			pol.Focus();
			if (isattr)
			{
				focusedWindow.Focus();
			}
		}
	}

	internal static void SetGuiState(string task, object cfg)
	{
		if (guiStateCache == null)
		{
			guiStateCache = new Dictionary<string, object>();
		}
		guiStateCache[task] = cfg;
	}

	internal static object GetGuiState(string first)
	{
		if (guiStateCache == null)
		{
			return null;
		}
		if (!guiStateCache.TryGetValue(first, out var value))
		{
			return null;
		}
		return value;
	}

	internal static T OrderQueue<T>(string last, T attr)
	{
		if (guiStateCache == null)
		{
			return attr;
		}
		object value;
		return (T)(guiStateCache.TryGetValue(last, out value) ? value : ((object)attr));
	}

	internal static void CompareQueue(string v, object vis, EventType dic)
	{
		SetQueue(v, vis, dic, Event.current.type);
	}

	internal static void SetQueue(string init, object attr, EventType proc, EventType var12)
	{
		if (var12 == proc)
		{
			SetGuiState(init, attr);
		}
	}

	internal static float PostQueue(Enum key, GUIStyle second = null)
	{
		return SetupQueue(key.ToString(), second);
	}

	internal static float SetupQueue(string res, GUIStyle cust = null)
	{
		if (cust == null)
		{
			cust = GUI.skin.label;
		}
		return cust.CalcSize(res.CreateResolver()).x;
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

	internal static bool ComputeQueue(string first, Color? cust = null)
	{
		return MoveQueue(new GUIContent(first), cust);
	}

	internal static bool MoveQueue(GUIContent item, Color? cont = null)
	{
		if (!cont.HasValue)
		{
			cont = linkColor;
		}
		using (new GUIColorScope(GUIColorScope.ColoringType.BG, Color.clear))
		{
			using (new GUIColorScope(GUIColorScope.ColoringType.FG, cont.Value))
			{
				bool result = Button(item, styles().toggleLabel, GUILayout.ExpandWidth(expand: false));
				DrawLinkUnderline(cont);
				return result;
			}
		}
	}

	internal static void DrawLinkUnderline(Color? v = null)
	{
		if (!v.HasValue)
		{
			v = new Color(0.3f, 0.7f, 1f);
		}
		if (Event.current.type == EventType.Repaint)
		{
			Rect lastRect = GUILayoutUtility.GetLastRect();
			Vector2 mousePosition = Event.current.mousePosition;
			if (lastRect.Contains(mousePosition))
			{
				EditorGUI.DrawRect(new Rect(lastRect.x, lastRect.yMax - 1f, lastRect.width, 1f), v.Value);
			}
			EditorGUIUtility.AddCursorRect(lastRect, MouseCursor.Link);
		}
	}

	internal static bool IconButton(GUIContent setup, float cust = -1f, float consumer = -1f)
	{
		if (cust == -1f)
		{
			cust = EditorGUIUtility.singleLineHeight;
		}
		if (consumer == -1f)
		{
			consumer = EditorGUIUtility.singleLineHeight;
		}
		bool result = GUILayout.Button(setup, styles().iconButton, GUILayout.Width(cust), GUILayout.Height(consumer));
		AddLinkCursor();
		return result;
	}

	internal static bool CancelQueue(Rect var1, string counter, GUIStyle control = null)
	{
		return QueryQueue(var1, new GUIContent(counter), control);
	}

	internal static bool Button(string info, GUIStyle result = null, params GUILayoutOption[] options)
	{
		return Button(new GUIContent(info), result, options);
	}

	internal static bool Button(string res, params GUILayoutOption[] options)
	{
		return Button(new GUIContent(res), null, options);
	}

	internal static bool Button(GUIContent var1, params GUILayoutOption[] options)
	{
		return Button(var1, null, options);
	}

	internal static bool Button(GUIContent item, GUIStyle selection = null, params GUILayoutOption[] options)
	{
		return ToggleButton(isfirst: false, item, selection, options);
	}

	internal static bool QueryQueue(Rect item, GUIContent second, GUIStyle helper = null)
	{
		if (helper == null)
		{
			helper = GUI.skin.button;
		}
		bool result = GUI.Button(item, second, helper);
		AddLinkCursor(item);
		return result;
	}

	internal static bool ToggleButton(bool extractparam, string vis, GUIStyle control = null, params GUILayoutOption[] options)
	{
		return ToggleButton(extractparam, new GUIContent(vis), control, options);
	}

	internal static bool ToggleButton(bool isident, string map, params GUILayoutOption[] options)
	{
		return ToggleButton(isident, new GUIContent(map), null, options);
	}

	internal static bool ToggleButton(bool isident, GUIContent reg, params GUILayoutOption[] options)
	{
		return ToggleButton(isident, reg, null, options);
	}

	internal static bool ToggleButton(bool isfirst, GUIContent visitor, GUIStyle consumer = null, params GUILayoutOption[] options)
	{
		if (consumer == null)
		{
			consumer = GUI.skin.button;
		}
		bool result = GUILayout.Toggle(isfirst, visitor, consumer, options);
		AddLinkCursor();
		return result;
	}

	internal static bool InitQueue(bool valuereguired, string ord, GUIStyle state = null, params GUILayoutOption[] options)
	{
		return VisitQueue(valuereguired, new GUIContent(ord), state, options);
	}

	internal static bool VisitQueue(bool writevalue, GUIContent cust, GUIStyle tag = null, params GUILayoutOption[] options)
	{
		if (tag == null)
		{
			tag = GUI.skin.button;
		}
		bool flag = GUILayout.Toggle(writevalue, cust, tag, options);
		AddLinkCursor();
		return writevalue != flag;
	}

	internal static bool ClickArea(Rect v = default(Rect))
	{
		if (v == default(Rect))
		{
			v = GUILayoutUtility.GetLastRect();
		}
		AddLinkCursor(v);
		Event current = Event.current;
		if (current.type == EventType.MouseDown && current.button == 0)
		{
			return v.Contains(current.mousePosition);
		}
		return false;
	}

	internal static void AddLinkCursor(Rect spec = default(Rect), bool containsvisitor = false)
	{
		if (Event.current.type == EventType.Repaint)
		{
			if (spec == default(Rect))
			{
				spec = GUILayoutUtility.GetLastRect();
			}
			AddCursorRect(spec, MouseCursor.Link, containsvisitor);
		}
	}

	internal static bool ReadQueue(Rect param = default(Rect))
	{
		bool selection;
		return RemoveQueue(param, out selection);
	}

	internal static bool SelectQueue(out bool init)
	{
		return RemoveQueue(default(Rect), out init);
	}

	internal static bool RemoveQueue(Rect res, out bool selection)
	{
		Event current = Event.current;
		selection = false;
		if (current.type == EventType.MouseDown && current.button == 0)
		{
			selection = current.clickCount == 2;
			if (res == default(Rect))
			{
				res = GUILayoutUtility.GetLastRect();
			}
			if (res.Contains(current.mousePosition))
			{
				current.Use();
				return true;
			}
		}
		return false;
	}

	internal static bool RightClicked(Rect reference = default(Rect))
	{
		Event current = Event.current;
		if (current.type == EventType.ContextClick)
		{
			if (reference == default(Rect))
			{
				reference = GUILayoutUtility.GetLastRect();
			}
			if (reference.Contains(current.mousePosition))
			{
				current.Use();
				return true;
			}
		}
		return false;
	}

	internal static void AddCursorRect(Rect ident, MouseCursor pred, bool hascontrol = false)
	{
		if (!GUI.enabled && !hascontrol)
		{
			return;
		}
		if (!deferringCursorRects)
		{
			if (Event.current.type == EventType.Repaint)
			{
				EditorGUIUtility.AddCursorRect(ident, pred);
			}
			return;
		}
		if (isUnity2022)
		{
			ident.y += 46f;
		}
		deferredCursorRects.Push((GUIUtility.GUIToScreenRect(ident), pred));
	}

	internal static void HandleScrollWheel(Rect config, Action<float> col)
	{
		Event current = Event.current;
		if (current.type == EventType.ScrollWheel)
		{
			if (config == default(Rect))
			{
				config = GUILayoutUtility.GetLastRect();
			}
			if (config.Contains(current.mousePosition))
			{
				col(current.delta.y);
			}
		}
	}

	internal static void FlushQueue(Rect res, string cfg, float dic = 0f, float pol2 = 0f, bool stripresult3 = true, GUIStyle cust4 = null)
	{
		ConnectQueue(res, cfg, overridethird: true, dic, pol2, stripresult3, cust4);
	}

	internal static void ConnectQueue(Rect key, string caller, bool overridethird = true, float second2 = 0f, float pred3 = 0f, bool isparam4 = true, GUIStyle pol5 = null)
	{
		if (overridethird && key.width > second2 + pred3)
		{
			if (!isparam4)
			{
				key.x -= pred3 + 2.5f;
			}
			else
			{
				key.x += pred3 + 2.5f;
			}
			GUI.Label(key, caller, pol5 ?? (isparam4 ? styles().noteLeft : styles().noteRight));
		}
	}

	internal static void CalculateQueue(string ident, float col = 0f, float template = 0f, bool isreg2 = true)
	{
		ConnectQueue(GUILayoutUtility.GetLastRect(), ident, overridethird: true, col, template, isreg2);
	}

	internal static void TestQueue(string res, bool iscfg = true, float tag = 0f, float def2 = 0f, bool isivk3 = true)
	{
		ConnectQueue(GUILayoutUtility.GetLastRect(), res, iscfg, tag, def2, isivk3);
	}

	internal static void Separator(int idx_var1 = 2, int contHigh = 10, int state_start = 0)
	{
		Rect rect = ((state_start > 0) ? EditorGUILayout.GetControlRect(GUILayout.Height(idx_var1 + contHigh), GUILayout.MaxWidth(state_start)) : EditorGUILayout.GetControlRect(GUILayout.Height(idx_var1 + contHigh)));
		rect.height = idx_var1;
		rect.y += (float)contHigh / 2f;
		rect.x -= 2f;
		rect.width += 6f;
		ColorUtility.TryParseHtmlString(EditorGUIUtility.isProSkin ? "#595959" : "#858585", out var color);
		EditorGUI.DrawRect(rect, color);
	}

	internal static bool CaptureHotControl(Rect def, int removeTOKENAt)
	{
		if (GUIUtility.hotControl == removeTOKENAt)
		{
			return true;
		}
		Event current = Event.current;
		if (current.type == EventType.MouseDown && def.Contains(current.mousePosition))
		{
			GUIUtility.hotControl = removeTOKENAt;
			current.Use();
		}
		return false;
	}

	public static Rect[] SplitIntoGrid(Rect ident, int visitorPosition)
	{
		Rect[] array = new Rect[visitorPosition];
		if (visitorPosition > 0)
		{
			int num = Mathf.CeilToInt(Mathf.Sqrt(visitorPosition));
			int num2 = Mathf.CeilToInt((float)visitorPosition / (float)num);
			float num3 = ident.width / (float)num;
			float num4 = ident.height / (float)num2;
			for (int i = 0; i < visitorPosition; i++)
			{
				int num5 = i / num;
				int num6 = i % num;
				float x = ident.x + (float)num6 * num3;
				float y = ident.y + (float)num5 * num4;
				array[i] = new Rect(x, y, num3, num4);
			}
			return array;
		}
		return array;
	}

	internal static void IconSpacer()
	{
		GUILayout.Label(GUIContent.none, GUILayout.Width(EditorGUIUtility.singleLineHeight));
	}

	[SpecialName]
	private static MethodInfo CustomizeError()
	{
		return m_TaskProperty ?? (m_TaskProperty = typeof(EditorGUI).GetMethod("TextFieldDropDown", BindingFlags.Static | BindingFlags.NonPublic, null, new Type[4]
		{
			typeof(Rect),
			typeof(GUIContent),
			typeof(string),
			typeof(string[])
		}, null));
	}

	internal static string DestroyQueue(string res, string second, string[] dir, params GUILayoutOption[] layoutOptions)
	{
		return GetQueue(new GUIContent(res), second, dir, layoutOptions);
	}

	internal static string GetQueue(GUIContent v, string b, string[] template, params GUILayoutOption[] layoutOptins)
	{
		if (!(CustomizeError() != null))
		{
			return b;
		}
		Rect rect = GUILayoutUtility.GetRect(GUIContent.none, EditorStyles.textField, layoutOptins);
		return (string)CustomizeError().Invoke(null, new object[4] { rect, v, b, template });
	}

	internal static string CalcQueue(Rect value, string map, string dic, string[] asset2)
	{
		if (!(CustomizeError() != null))
		{
			return dic;
		}
		return (string)CustomizeError().Invoke(null, new object[4]
		{
			value,
			new GUIContent(map),
			dic,
			asset2
		});
	}

	internal static void PingButton(UnityEngine.Object instance)
	{
		using (new EditorGUI.DisabledScope(instance == null))
		{
			if (IconButton(new GUIContent(contents().ping)
			{
				tooltip = "Ping in Project window"
			}, 10f))
			{
				EditorGUIUtility.PingObject(instance);
			}
		}
	}

	internal static void TransformHandles(Transform asset, TransformControlSettings caller)
	{
		if (asset == null)
		{
			return;
		}
		bool num = Tools.current == Tool.Transform;
		bool flag = num || Tools.current == Tool.Move;
		bool flag2 = num || (!flag && Tools.current == Tool.Rotate);
		bool islast = num || (!flag && !flag2 && Tools.current == Tool.Scale);
		PivotRotation pivotRotation = Tools.pivotRotation;
		bool num2 = caller.positionControl.IsEnabled(flag);
		bool flag3 = caller.rotationControl.IsEnabled(flag2);
		bool flag4 = caller.scaleControl.IsEnabled(islast);
		if (num2)
		{
			Vector3 position = asset.position;
			bool num3 = caller.positionControl.ResolvePivotRotation(pivotRotation) == PivotRotation.Global;
			EditorGUI.BeginChangeCheck();
			position = (num3 ? Handles.PositionHandle(position, Quaternion.identity) : Handles.PositionHandle(position, asset.localRotation));
			if (EditorGUI.EndChangeCheck())
			{
				Undo.RecordObject(asset, "Custom Tool Control");
				asset.position = position;
			}
		}
		if (flag3)
		{
			bool outputres = caller.rotationControl.ResolvePivotRotation(pivotRotation) == PivotRotation.Global;
			RotationHandles(asset, caller.rotationControl.axis, outputres);
		}
		if (flag4)
		{
			Vector3 localScale = asset.localScale;
			Vector3 position2 = asset.position;
			EditorGUI.BeginChangeCheck();
			localScale = Handles.ScaleHandle(localScale, position2, asset.rotation, HandleUtility.GetHandleSize(position2));
			if (EditorGUI.EndChangeCheck())
			{
				Undo.RecordObject(asset, "Custom Tool Control");
				asset.localScale = new Vector3(Mathf.Max(localScale.x, 0.0001f), Mathf.Max(localScale.y, 0.0001f), Mathf.Max(localScale.z, 0.0001f));
			}
		}
	}

	internal static void RotationHandles(Transform param, Axis attr = Axis.X | Axis.Y | Axis.Z, bool outputres = true)
	{
		if (attr == (Axis.X | Axis.Y | Axis.Z))
		{
			if (outputres)
			{
				int hotControl = GUIUtility.hotControl;
				bool flag = Event.current.type == EventType.MouseDrag;
				EditorGUI.BeginChangeCheck();
				Quaternion quaternion = Handles.RotationHandle(Quaternion.identity, param.position);
				if (hotControl == GUIUtility.hotControl)
				{
					if (hotControl == 0)
					{
						m_ProducerProperty = false;
					}
				}
				else
				{
					processProperty = param.rotation;
					m_ProducerProperty = true;
				}
				if (EditorGUI.EndChangeCheck() && m_ProducerProperty && flag)
				{
					Undo.RecordObject(param, "Custom Tool Control");
					param.rotation = quaternion * processProperty;
				}
			}
			else
			{
				EditorGUI.BeginChangeCheck();
				Quaternion rotation = Handles.RotationHandle(param.rotation, param.position);
				if (EditorGUI.EndChangeCheck())
				{
					Undo.RecordObject(param, "Custom Tool Control");
					param.rotation = rotation;
				}
			}
		}
		else
		{
			if (attr.HasFlag(Axis.X))
			{
				AxisRotationHandle(param, outputres ? Vector3.right : param.right);
			}
			if (attr.HasFlag(Axis.Y))
			{
				AxisRotationHandle(param, outputres ? Vector3.up : param.up);
			}
			if (attr.HasFlag(Axis.Z))
			{
				AxisRotationHandle(param, outputres ? Vector3.forward : param.forward);
			}
		}
	}

	internal static void LoginQueue(Vector3 info, Vector3 token, Axis serv = Axis.X | Axis.Y | Axis.Z)
	{
	}

	internal static void AxisRotationHandle(Transform first, Vector3 vis)
	{
		EditorGUI.BeginChangeCheck();
		Quaternion rotation = RotationDisc(first.position, first.rotation, vis);
		if (EditorGUI.EndChangeCheck())
		{
			Undo.RecordObject(first, "Custom Tool Control");
			first.rotation = rotation;
		}
	}

	internal static Quaternion RotationDisc(Vector3 instance, Quaternion ord, Vector3 c)
	{
		Handles.color = validColor;
		return Handles.Disc(ord, instance, c, HandleUtility.GetHandleSize(instance), cutoffPlane: false, 0f);
	}

	internal static void CreateQueue(string setup, Vector3 map, float comp = 0f, GUIStyle config2 = null)
	{
		if (config2 == null)
		{
			config2 = EditorStyles.boldLabel;
		}
		GUIContent content = new GUIContent(setup);
		float x = config2.CalcSize(content).x;
		Vector3 vector = HandleUtility.WorldToGUIPointWithDepth(map);
		if (vector.z > 0f)
		{
			Vector3 vector2 = vector - new Vector3(x * 0.5f, comp * 500f * 1f / vector.z + vector.z / (vector.z * 0.05f));
			Handles.BeginGUI();
			GUI.Label(new Rect(vector2, new Vector2(x, 20f)), content, config2);
			Handles.EndGUI();
		}
	}

	internal static float RadiusHandle(Quaternion key, Vector3 pol, float util, bool asset2reguired = true, float init3 = 1f)
	{
		float num = 90f;
		Vector3[] array = new Vector3[4]
		{
			key * Vector3.right,
			key * Vector3.forward,
			key * -Vector3.right,
			key * -Vector3.forward
		};
		Vector3 vector;
		if (Camera.current.orthographic)
		{
			vector = Camera.current.transform.forward;
		}
		else
		{
			vector = pol - Matrix4x4.Inverse(Handles.matrix).MultiplyPoint(Camera.current.transform.position);
			float sqrMagnitude = vector.sqrMagnitude;
			float num2 = util * util;
			float num3 = num2 * num2 / sqrMagnitude;
			num = (((double)(num3 / num2) < 1.0) ? (Mathf.Atan2(Mathf.Sqrt(num2 - num3), Mathf.Sqrt(num3)) * 57.29578f) : (-1000f));
		}
		Color color = Handles.color;
		for (int i = 0; i < 4; i++)
		{
			int controlID = GUIUtility.GetControlID(iteratorProperty, FocusType.Passive);
			float num4 = Vector3.Angle(array[i], -vector);
			if (((double)num4 > 5.0 && (double)num4 < 175.0) || GUIUtility.hotControl == controlID)
			{
				float a = (((double)num4 <= (double)num + 5.0) ? Mathf.Clamp01(color.a * 2f) : Mathf.Clamp01(0.2f * color.a * 2f));
				Color color2 = new Color(color.r, color.g, color.b, a);
				Handles.color = ((QualitySettings.activeColorSpace == ColorSpace.Linear) ? color2.linear : color2);
				Vector3 position = pol + util * array[i];
				bool changed = GUI.changed;
				GUI.changed = false;
				Vector3 a2 = Handles.Slider(controlID, position, array[i], HandleUtility.GetHandleSize(position) * 0.05f * init3, Handles.DotHandleCap, 0f);
				if (GUI.changed)
				{
					util = Vector3.Distance(a2, pol);
				}
				GUI.changed |= changed;
				Handles.color = color;
			}
			if (asset2reguired)
			{
				Handles.DrawWireArc(pol, array[i], array[(i + 1) % 4], 360f, util);
			}
		}
		return util;
	}

	internal static GUIContent IconContent(string config, string selection = null)
	{
		return new GUIContent(EditorGUIUtility.IconContent(config))
		{
			tooltip = selection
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

	internal static bool CommandIssued(EventCommands setup, string result = "", bool consumerinstall = true)
	{
		if (string.IsNullOrEmpty(result) || !(GUI.GetNameOfFocusedControl() != result))
		{
			Event current = Event.current;
			if (current.type != EventType.ExecuteCommand && current.type != EventType.ValidateCommand)
			{
				return false;
			}
			bool num = setup.ToString() == current.commandName;
			if (num && consumerinstall)
			{
				current.Use();
			}
			return num;
		}
		return false;
	}

	internal static bool KeyPressed(KeyCode var1, string visitor = "", bool iscomp = true)
	{
		if (string.IsNullOrEmpty(visitor) || !(GUI.GetNameOfFocusedControl() != visitor))
		{
			Event current = Event.current;
			bool num = current.type == EventType.KeyDown && current.keyCode == var1;
			if (num && iscomp)
			{
				current.Use();
			}
			return num;
		}
		return false;
	}

	internal static bool SubmitPressed(string ident = "", bool readattr = true)
	{
		if (KeyPressed(KeyCode.Return, ident, readattr))
		{
			return true;
		}
		return KeyPressed(KeyCode.KeypadEnter, ident, readattr);
	}

	internal static bool CancelPressed(string setup = "", bool addpol = true)
	{
		return KeyPressed(KeyCode.Escape, setup, addpol);
	}

	internal static bool DeletePressed(string last = "", bool havesecond = true)
	{
		if (CommandIssued(EventCommands.SoftDelete, last, havesecond))
		{
			return true;
		}
		return CommandIssued(EventCommands.Delete, last, havesecond);
	}

	internal static bool SubmitOrCancel(string config = "", Action reg = null, Action temp = null)
	{
		if (SubmitPressed(config))
		{
			reg?.Invoke();
			return true;
		}
		if (CancelPressed(config))
		{
			temp?.Invoke();
			return true;
		}
		return false;
	}

	internal static bool SubmitOrCancelAndDefocus(string task, Action counter = null, Action serv = null)
	{
		if (!SubmitOrCancel(task, counter, serv))
		{
			return false;
		}
		GUI.FocusControl(null);
		return true;
	}

	private static void ForgotQueue(Vector3 last, Vector3 pred, Vector3 c, int columnvis2 = -1, Color? selection3 = null)
	{
		if (!selection3.HasValue)
		{
			selection3 = Handles.color;
		}
		if (columnvis2 != -1 && GUIUtility.hotControl == columnvis2)
		{
			selection3 = Color.yellow;
		}
		if (regProcessor == null)
		{
			regProcessor = CreateArrowMesh();
		}
		if (testsProcessor == null)
		{
			testsProcessor = CreateArrowMaterial();
		}
		ConfigureArrowMaterial(testsProcessor);
		float num = Vector3.Distance(last, pred);
		Vector3 normalized = (pred - last).normalized;
		Matrix4x4 matrix = Matrix4x4.TRS(last, Quaternion.LookRotation(normalized, c), new Vector3(num, num, num));
		testsProcessor.SetColor(_PropertyProcessor, selection3.Value);
		testsProcessor.SetPass(0);
		Graphics.DrawMeshNow(regProcessor, matrix);
	}

	private static void StopQueue(Vector3 config, Quaternion cfg, float temp, int length_map2 = -1, Color? ident3 = null)
	{
		CheckQueue(Matrix4x4.TRS(config, cfg, new Vector3(temp, temp, temp)), length_map2, ident3);
	}

	private static void CheckQueue(Matrix4x4 config, int visitor = -1, Color? dic = null)
	{
		if (!dic.HasValue)
		{
			dic = Handles.color;
		}
		if (visitor != -1 && GUIUtility.hotControl == visitor)
		{
			dic = Color.yellow;
		}
		if (regProcessor == null)
		{
			regProcessor = CreateArrowMesh();
		}
		if (testsProcessor == null)
		{
			testsProcessor = CreateArrowMaterial();
		}
		ConfigureArrowMaterial(testsProcessor);
		testsProcessor.SetColor(_PropertyProcessor, dic.Value);
		testsProcessor.SetPass(0);
		Graphics.DrawMeshNow(regProcessor, config);
	}

	private static Mesh CreateArrowMesh()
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

	private static Material CreateArrowMaterial()
	{
		Material material = new Material(Shader.Find("UI/Unlit/Text"));
		ConfigureArrowMaterial(material);
		return material;
	}

	private static void ConfigureArrowMaterial(Material i)
	{
		i.hideFlags = HideFlags.DontSave;
		i.SetInt("_Cull", 2);
		i.SetInt("_ZWrite", 0);
		i.SetInt("_ZTest", 8);
	}

	internal static void DrawSphereHandle(HandleSphere key)
	{
		Event current = Event.current;
		key.onDraw?.Invoke(key);
		int controlId = key.controlId;
		switch (current.GetTypeForControl(controlId))
		{
		case EventType.Layout:
		{
			float[] distances = key.GetDistances();
			foreach (float distance in distances)
			{
				HandleUtility.AddControl(controlId, distance);
			}
			break;
		}
		case EventType.MouseDown:
			if (HandleUtility.nearestControl == controlId && current.button == 0)
			{
				key.onClick();
				current.Use();
			}
			break;
		}
	}

	internal static Rect SortQueue(this SceneView ident)
	{
		return RegisterQueue(GUIUtility.ScreenToGUIRect(ident.position));
	}

	internal static Rect RegisterQueue(Rect ident)
	{
		if (!isUnity2022)
		{
			ident.y += 40f;
		}
		ident.height -= (isUnity2022 ? 27f : 21f);
		return ident;
	}

	internal static void LogoutQueue(VRCAvatarDescriptor ident, IEnumerable<Vector3> cfg, bool calcserv, out Vector3 ivk2, out Quaternion last3, Vector3? counter4 = null, Vector3? item5 = null)
	{
		PatchQueue(ident, cfg.Aggregate(Vector3.zero, (Vector3 current, Vector3 vec) => current + vec) / cfg.Count(), calcserv, out ivk2, out last3, counter4, item5);
	}

	internal static void PatchQueue(VRCAvatarDescriptor setup, Vector3 visitor, bool isdir, out Vector3 caller2, out Quaternion visitor3, Vector3? x4 = null, Vector3? t5 = null)
	{
		setup.GetComponent<Animator>().GetHandRotation(out var b, isdir);
		Vector3 vector = b * Vector3.up;
		Vector3 vector2 = b * Vector3.right * (isdir ? 1 : (-1));
		visitor3 = b;
		float avatarHeight = setup.GetAvatarHeight();
		float num = avatarHeight * 0.02f;
		caller2 = visitor + vector * num + vector2 * num;
		if (x4.HasValue)
		{
			if (!isdir)
			{
				x4 = new Vector3(0f - x4.Value.x, x4.Value.y, x4.Value.z);
			}
			Quaternion value = visitor3;
			Vector3? vector3 = x4;
			x4 = value * vector3 * avatarHeight * 0.02f;
			caller2 += x4.Value;
		}
		if (t5.HasValue)
		{
			if (!isdir)
			{
				t5 = new Vector3(t5.Value.x, 0f - t5.Value.y, t5.Value.z);
			}
			visitor3 *= Quaternion.Euler(t5.Value);
		}
		if (!isdir)
		{
			visitor3 *= Quaternion.Euler(0f, 180f, 0f);
		}
	}

	internal static bool GetHandRotation(this Animator asset, out Quaternion b, bool ispool = true)
	{
		b = (ispool ? Quaternion.Euler(0f, 0f, -90f) : Quaternion.Euler(0f, 0f, 90f));
		try
		{
			Transform boneTransform = asset.GetBoneTransform(ispool ? HumanBodyBones.RightLowerArm : HumanBodyBones.LeftLowerArm);
			Vector3 normalized = (asset.GetBoneTransform(ispool ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand).position - boneTransform.position).normalized;
			float z = Vector3.SignedAngle(b * Vector3.up, normalized, asset.transform.forward);
			b *= Quaternion.Euler(0f, 0f, z);
		}
		catch
		{
		}
		return false;
	}

	internal static bool ManageQueue(this Animator init, out Dictionary<HumanBodyBones, Transform> pol, params HumanBodyBones[] bones)
	{
		bool v;
		return init.SearchQueue(iscfg: true, usecomp: false, null, out v, out pol, bones);
	}

	internal static bool PrintQueue(this Animator ident, bool removeconnection, out Dictionary<HumanBodyBones, Transform> temp, params HumanBodyBones[] bones)
	{
		bool v;
		return ident.SearchQueue(removeconnection, usecomp: false, null, out v, out temp, bones);
	}

	internal static bool SearchQueue(this Animator key, bool iscfg, bool usecomp, string spec2, out bool v3, out Dictionary<HumanBodyBones, Transform> info4, params HumanBodyBones[] bones)
	{
		v3 = false;
		info4 = new Dictionary<HumanBodyBones, Transform>();
		bool flag = true;
		HumanBodyBones[] array = bones;
		foreach (HumanBodyBones humanBodyBones in array)
		{
			Transform transform = (iscfg ? key.GetBoneTransformOrFallback(humanBodyBones) : key.GetBoneTransform(humanBodyBones));
			info4.Add(humanBodyBones, transform);
			if (transform == null)
			{
				flag = false;
			}
		}
		if (!flag && usecomp)
		{
			StringBuilder stringBuilder = new StringBuilder();
			array = bones;
			for (int i = 0; i < array.Length; i++)
			{
				HumanBodyBones connection = array[i];
				if (!key.HasBone(connection))
				{
					stringBuilder.AppendLine(connection.ToString());
				}
			}
			if (spec2 == null)
			{
				spec2 = "The following bones are missing from the avatar's rig:";
			}
			string message = $"{spec2}\n{stringBuilder}\n\nContinue anyway?";
			v3 = !EditorUtility.DisplayDialog("Missing Bones", message, "Continue", "Cancel");
		}
		return flag;
	}

	internal static Transform GetBoneTransformOrFallback(this Animator ident, HumanBodyBones attr, HumanBodyBones? role = null)
	{
		int num = (int)attr;
		Transform transform = ident.GetBoneTransform(attr);
		if ((bool)transform)
		{
			return transform;
		}
		if (attr.IsFinger() && num % 3 != 0)
		{
			transform = ident.GetBoneTransformOrFallback((HumanBodyBones)(--num));
		}
		else if (attr.IsToes())
		{
			num -= 14;
			transform = ident.GetBoneTransform((HumanBodyBones)num);
		}
		if (transform == null && role.HasValue)
		{
			transform = ident.GetBoneTransformOrFallback(role.Value);
		}
		return transform;
	}

	internal static bool HasBone(this Animator var1, HumanBodyBones connection)
	{
		return var1.GetBoneTransform(connection) != null;
	}

	internal static bool IsFinger(this HumanBodyBones asset)
	{
		if (asset >= HumanBodyBones.LeftThumbProximal)
		{
			return asset <= HumanBodyBones.RightLittleDistal;
		}
		return false;
	}

	internal static bool IsToes(this HumanBodyBones var1)
	{
		if (var1 != HumanBodyBones.LeftToes)
		{
			return var1 == HumanBodyBones.RightToes;
		}
		return true;
	}

	internal static bool IsLeft(this HumanBodyBones param)
	{
		return param.ToString().StartsWith("Left");
	}

	internal static bool IsRight(this HumanBodyBones last)
	{
		return last.ToString().StartsWith("Right");
	}

	internal static bool IsSided(this HumanBodyBones last)
	{
		string text = last.ToString();
		if (!text.StartsWith("Left"))
		{
			return text.StartsWith("Right");
		}
		return true;
	}

	internal static bool TryGetMirroredBoneIndex(int infoamount, out int ord)
	{
		ord = GetMirroredBoneIndex(infoamount);
		return ord != infoamount;
	}

	internal static int GetMirroredBoneIndex(int tasklow)
	{
		if (tasklow > 0)
		{
			int num = ((!tasklow.IsBetween(11, 22) && !tasklow.IsBetween(1, 6)) ? (tasklow.IsBetween(24, 38) ? 15 : (tasklow.IsBetween(39, 53) ? (-15) : 0)) : ((tasklow % 2 == 1) ? 1 : (-1)));
			return tasklow + num;
		}
		return tasklow;
	}

	internal static bool TryGetMirroredBone(this HumanBodyBones info, out HumanBodyBones map)
	{
		if (TryGetMirroredBoneIndex((int)info, out var ord))
		{
			map = (HumanBodyBones)ord;
			return true;
		}
		map = info;
		return false;
	}

	internal static void ShowObjectPicker(UnityEngine.Object info, Type pol, UnityEngine.Object role = null, SerializedProperty pol2 = null, bool loaddef3 = true, List<int> task4 = null, Action<UnityEngine.Object> result5 = null, Action<UnityEngine.Object> config6 = null, bool rejectresult7 = true)
	{
		if (observerProcessor == null)
		{
			observerProcessor = Type.GetType("UnityEditor.ObjectSelector, UnityEditor, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null");
		}
		if (processorProcessor == null)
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
			processorProcessor = observerProcessor.GetMethod("Show", BindingFlags.Instance | BindingFlags.NonPublic, null, types, null);
			m_ServerProcessor = processorProcessor != null;
			if (!m_ServerProcessor)
			{
				Type[] types2 = new Type[3]
				{
					typeof(UnityEngine.Object),
					typeof(Type),
					typeof(SerializedProperty)
				}.Concat(second).ToArray();
				processorProcessor = observerProcessor.GetMethod("Show", BindingFlags.Instance | BindingFlags.NonPublic, null, types2, null);
			}
		}
		EditorWindow window = EditorWindow.GetWindow(observerProcessor);
		object[] second2 = new object[4] { loaddef3, task4, result5, config6 };
		second2 = (m_ServerProcessor ? new object[3] { info, pol, role }.Concat(second2).Concat(new object[1] { rejectresult7 }).ToArray() : new object[3] { info, pol, pol2 }.Concat(second2).ToArray());
		processorProcessor.Invoke(window, second2);
	}

	internal static void OverrideCustomEditor(Type asset, Type visitor)
	{
		if (!threadProcessor)
		{
			threadProcessor = true;
			m_PolicyProcessor = RequireQualifiedType("UnityEditor.CustomEditorAttributes, UnityEditor, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null");
			m_SerializerProcessor = RequireQualifiedType("UnityEditor.CustomEditorAttributes+MonoEditorType, UnityEditor, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null");
			_PageProcessor = m_PolicyProcessor.GetAnyField("kSCustomMultiEditors");
			resolverProcessor = m_SerializerProcessor.GetAnyField("m_InspectorType");
		}
		IList list = (IList)((IDictionary)_PageProcessor.GetValue(null))[asset];
		resolverProcessor.SetValue(list[0], visitor);
		RefreshInspectors();
	}

	internal static void RefreshInspectors()
	{
		if (_PredicateProcessor == null)
		{
			_PredicateProcessor = Type.GetType("UnityEditor.InspectorWindow, UnityEditor, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null");
			_RulesProcessor = _PredicateProcessor.GetMethod("RefreshInspectors", BindingFlags.Static | BindingFlags.NonPublic);
		}
		_RulesProcessor.Invoke(null, null);
	}

	internal static IList GetMenuItems(this GenericMenu init)
	{
		if (!errorProcessor)
		{
			errorProcessor = true;
			queueProcessor = typeof(GenericMenu).GetAnyField("menuItems");
			if (queueProcessor == null)
			{
				queueProcessor = typeof(GenericMenu).GetAnyField("m_MenuItems");
			}
		}
		if (queueProcessor == null)
		{
			return null;
		}
		return (IList)queueProcessor.GetValue(init);
	}

	internal static MethodInfo DisableList(this Type i, string counter)
	{
		return i.GetMethod(counter, BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
	}

	internal static MethodInfo InsertList(this Type init, string result, Type[] template)
	{
		return init.GetMethod(result, BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic, null, template, null);
	}

	internal static FieldInfo GetAnyField(this Type i, string ord)
	{
		return i.GetField(ord, BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
	}

	internal static PropertyInfo GetAnyProperty(this Type i, string visitor)
	{
		return i.GetProperty(visitor, BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
	}

	internal static ConstructorInfo GetAnyConstructor(this Type param, Type[] selection)
	{
		return param.GetConstructor(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic, null, selection, null);
	}

	internal static string InvokeList(IEnumerable<(string, string)> config)
	{
		StringBuilder stringBuilder = new StringBuilder("{");
		bool flag = true;
		foreach (var (text, text2) in config)
		{
			if (!flag)
			{
				stringBuilder.Append(',');
			}
			stringBuilder.Append("\"" + text + "\":\"" + text2 + "\"");
			flag = false;
		}
		stringBuilder.Append("}");
		return stringBuilder.ToString();
	}

	internal static void FindList(Transform task, out ConcurrentDictionary<Transform, ConcurrentBag<Vector3>> cont)
	{
		ExcludeList(task, out var cfg, out var serv);
		cont = ReadList(new ConcurrentBag<ConcurrentDictionary<Transform, ConcurrentBag<Vector3>>> { cfg, serv });
	}

	internal static void ExcludeList(Transform v, out ConcurrentDictionary<Transform, ConcurrentBag<Vector3>> cfg, out ConcurrentDictionary<Transform, ConcurrentBag<Vector3>> serv)
	{
		InitList(v, out cfg);
		VisitList(v, out serv);
	}

	internal static void InitList(Transform v, out ConcurrentDictionary<Transform, ConcurrentBag<Vector3>> reg)
	{
		try
		{
			SkinnedMeshRenderer[] componentsInChildren = v.GetComponentsInChildren<SkinnedMeshRenderer>();
			ConcurrentBag<ConcurrentDictionary<Transform, ConcurrentBag<Vector3>>> concurrentBag = new ConcurrentBag<ConcurrentDictionary<Transform, ConcurrentBag<Vector3>>>();
			for (int i = 0; i < componentsInChildren.Length; i++)
			{
				SkinnedMeshRenderer skinnedMeshRenderer = componentsInChildren[i];
				if ((bool)skinnedMeshRenderer.sharedMesh)
				{
					EditorUtility.DisplayProgressBar("Gathering Mesh Vertices", skinnedMeshRenderer.name + " (" + (i + 1) + "/" + componentsInChildren.Length + ")", (float)(i + 1) / (float)componentsInChildren.Length);
					skinnedMeshRenderer.DefineList(out var map);
					concurrentBag.Add(map);
				}
			}
			reg = ReadList(concurrentBag);
		}
		finally
		{
			EditorUtility.ClearProgressBar();
		}
	}

	internal static void VisitList(Transform info, out ConcurrentDictionary<Transform, ConcurrentBag<Vector3>> selection)
	{
		try
		{
			MeshFilter[] componentsInChildren = info.GetComponentsInChildren<MeshFilter>();
			ConcurrentBag<ConcurrentDictionary<Transform, ConcurrentBag<Vector3>>> concurrentBag = new ConcurrentBag<ConcurrentDictionary<Transform, ConcurrentBag<Vector3>>>();
			for (int i = 0; i < componentsInChildren.Length; i++)
			{
				MeshFilter meshFilter = componentsInChildren[i];
				if ((bool)meshFilter.sharedMesh)
				{
					EditorUtility.DisplayProgressBar("Gathering Mesh Vertices", meshFilter.name + " (" + (i + 1) + "/" + componentsInChildren.Length + ")", (float)(i + 1) / (float)componentsInChildren.Length);
					meshFilter.StartList(out var ivk);
					concurrentBag.Add(ivk);
				}
			}
			selection = ReadList(concurrentBag);
		}
		finally
		{
			EditorUtility.ClearProgressBar();
		}
	}

	internal static void DefineList(this SkinnedMeshRenderer var1, out ConcurrentDictionary<Transform, ConcurrentBag<Vector3>> map)
	{
		Transform[] _ExpressionServer = var1.bones;
		Matrix4x4[] m_WatcherServer = new Matrix4x4[var1.bones.Length];
		Mesh sharedMesh = var1.sharedMesh;
		Vector3[] _AdapterServer = sharedMesh.vertices;
		ConcurrentDictionary<Transform, ConcurrentBag<Vector3>> m_ProductServer = new ConcurrentDictionary<Transform, ConcurrentBag<Vector3>>();
		if (_ExpressionServer.Length == 0)
		{
			Transform transform = var1.transform;
			ConcurrentBag<Vector3> m_SystemServer = new ConcurrentBag<Vector3>();
			Matrix4x4 workerServer = transform.localToWorldMatrix;
			Parallel.For(0, _AdapterServer.Length, delegate(int i)
			{
				m_SystemServer.Add(workerServer.MultiplyPoint3x4(_AdapterServer[i]));
			});
			m_ProductServer.TryAdd(transform, m_SystemServer);
			map = m_ProductServer;
			return;
		}
		int vertexCount = sharedMesh.vertexCount;
		Vector3[] m_CandidateServer = new Vector3[vertexCount];
		BoneWeight[] interpreterServer = sharedMesh.boneWeights;
		Matrix4x4[] bindposes = sharedMesh.bindposes;
		for (int num = 0; num < m_WatcherServer.Length; num++)
		{
			Transform transform2 = _ExpressionServer[num];
			if (!(transform2 == null))
			{
				m_WatcherServer[num] = transform2.localToWorldMatrix * bindposes[num];
				m_ProductServer.TryAdd(transform2, new ConcurrentBag<Vector3>());
			}
		}
		Parallel.For(0, _AdapterServer.Length, delegate(int i)
		{
			if (i < _AdapterServer.Length)
			{
				Matrix4x4 matrix4x = default(Matrix4x4);
				BoneWeight boneWeight = interpreterServer[i];
				Matrix4x4 matrix4x2 = m_WatcherServer[boneWeight.boneIndex0];
				Matrix4x4 matrix4x3 = m_WatcherServer[boneWeight.boneIndex1];
				Matrix4x4 matrix4x4 = m_WatcherServer[boneWeight.boneIndex2];
				Matrix4x4 matrix4x5 = m_WatcherServer[boneWeight.boneIndex3];
				float weight = boneWeight.weight0;
				float weight2 = boneWeight.weight1;
				float weight3 = boneWeight.weight2;
				float weight4 = boneWeight.weight3;
				matrix4x.m00 = matrix4x2.m00 * weight + matrix4x3.m00 * weight2 + matrix4x4.m00 * weight3 + matrix4x5.m00 * weight4;
				matrix4x.m01 = matrix4x2.m01 * weight + matrix4x3.m01 * weight2 + matrix4x4.m01 * weight3 + matrix4x5.m01 * weight4;
				matrix4x.m02 = matrix4x2.m02 * weight + matrix4x3.m02 * weight2 + matrix4x4.m02 * weight3 + matrix4x5.m02 * weight4;
				matrix4x.m03 = matrix4x2.m03 * weight + matrix4x3.m03 * weight2 + matrix4x4.m03 * weight3 + matrix4x5.m03 * weight4;
				matrix4x.m10 = matrix4x2.m10 * weight + matrix4x3.m10 * weight2 + matrix4x4.m10 * weight3 + matrix4x5.m10 * weight4;
				matrix4x.m11 = matrix4x2.m11 * weight + matrix4x3.m11 * weight2 + matrix4x4.m11 * weight3 + matrix4x5.m11 * weight4;
				matrix4x.m12 = matrix4x2.m12 * weight + matrix4x3.m12 * weight2 + matrix4x4.m12 * weight3 + matrix4x5.m12 * weight4;
				matrix4x.m13 = matrix4x2.m13 * weight + matrix4x3.m13 * weight2 + matrix4x4.m13 * weight3 + matrix4x5.m13 * weight4;
				matrix4x.m20 = matrix4x2.m20 * weight + matrix4x3.m20 * weight2 + matrix4x4.m20 * weight3 + matrix4x5.m20 * weight4;
				matrix4x.m21 = matrix4x2.m21 * weight + matrix4x3.m21 * weight2 + matrix4x4.m21 * weight3 + matrix4x5.m21 * weight4;
				matrix4x.m22 = matrix4x2.m22 * weight + matrix4x3.m22 * weight2 + matrix4x4.m22 * weight3 + matrix4x5.m22 * weight4;
				matrix4x.m23 = matrix4x2.m23 * weight + matrix4x3.m23 * weight2 + matrix4x4.m23 * weight3 + matrix4x5.m23 * weight4;
				m_CandidateServer[i] = matrix4x.MultiplyPoint3x4(_AdapterServer[i]);
				int num2 = SelectList(weight, weight2, weight3, weight4) switch
				{
					0 => boneWeight.boneIndex0,
					1 => boneWeight.boneIndex1,
					2 => boneWeight.boneIndex2,
					_ => boneWeight.boneIndex3,
				};
				m_ProductServer[_ExpressionServer[num2]].Add(m_CandidateServer[i]);
			}
		});
		map = m_ProductServer;
	}

	internal static void StartList(this MeshFilter key, out ConcurrentDictionary<Transform, ConcurrentBag<Vector3>> ivk)
	{
		ivk = new ConcurrentDictionary<Transform, ConcurrentBag<Vector3>>();
		Mesh sharedMesh = key.sharedMesh;
		Transform transform = key.transform;
		ivk.TryAdd(transform, new ConcurrentBag<Vector3>());
		for (int i = 0; i < sharedMesh.vertexCount; i++)
		{
			ivk[transform].Add(transform.TransformPoint(sharedMesh.vertices[i]));
		}
	}

	internal static ConcurrentDictionary<Transform, ConcurrentBag<Vector3>> ReadList(ConcurrentBag<ConcurrentDictionary<Transform, ConcurrentBag<Vector3>>> setup)
	{
		ConcurrentDictionary<Transform, ConcurrentBag<Vector3>> _StubServer = new ConcurrentDictionary<Transform, ConcurrentBag<Vector3>>();
		_003C_003Ec__DisplayClass402_0 CS_0024_003C_003E8__locals0 = new _003C_003Ec__DisplayClass402_0 { _StubServer = _StubServer };
		Parallel.ForEach(setup, delegate(ConcurrentDictionary<Transform, ConcurrentBag<Vector3>> bag)
		{
			_003C_003Ec__DisplayClass402_1 _003C_003Ec__DisplayClass402_ = new _003C_003Ec__DisplayClass402_1();
			_003C_003Ec__DisplayClass402_._BridgeServer = CS_0024_003C_003E8__locals0;
			_003C_003Ec__DisplayClass402_.m_ReaderServer = bag;
			Parallel.ForEach(_003C_003Ec__DisplayClass402_.m_ReaderServer.Keys, _003C_003Ec__DisplayClass402_.FindConnection);
		});
		return _StubServer;
	}

	internal static int SelectList(params float[] values)
	{
		int result = 0;
		float num = values[0];
		for (int i = 1; i < values.Length; i++)
		{
			if (values[i] > num)
			{
				result = i;
				num = values[i];
			}
		}
		return result;
	}

	internal static void EnsureDirectoryExists(string first)
	{
		if (!Directory.Exists(first))
		{
			Directory.CreateDirectory(first);
		}
	}

	internal static string InstantiateList(string var1, bool overridecust = false, PathOption filter = PathOption.Normal)
	{
		bool flag = filter == PathOption.ForceFolder;
		bool flag2;
		var1 = ((flag2 = filter == PathOption.ForceFile) ? SanitizeFileName(var1) : (flag ? SanitizeFolderPath(var1) : SanitizePath(var1)));
		if (flag || (!flag2 && string.IsNullOrEmpty(Path.GetExtension(var1))))
		{
			if (Directory.Exists(var1))
			{
				if (overridecust)
				{
					var1 = AssetDatabase.GenerateUniqueAssetPath(var1);
					Directory.CreateDirectory(var1);
					AssetDatabase.ImportAsset(var1);
				}
			}
			else
			{
				Directory.CreateDirectory(var1);
				AssetDatabase.ImportAsset(var1);
			}
		}
		else
		{
			string text = Path.GetDirectoryName(var1);
			string fileName = Path.GetFileName(var1);
			if (!string.IsNullOrEmpty(text))
			{
				if (!text.StartsWith(Application.dataPath) && !text.StartsWith("Assets"))
				{
					text = "Assets/" + text;
				}
			}
			else
			{
				text = "Assets";
			}
			if (text != "Assets" && !Directory.Exists(text))
			{
				Directory.CreateDirectory(text);
				AssetDatabase.ImportAsset(text);
			}
			var1 = text + "/" + fileName;
			if (overridecust)
			{
				var1 = AssetDatabase.GenerateUniqueAssetPath(var1);
			}
		}
		return var1;
	}

	internal static string AwakeList(string i, string reg, bool writestate = false)
	{
		if (string.IsNullOrEmpty(reg))
		{
			return InstantiateList(SanitizeFolderPath(i), writestate, PathOption.ForceFolder);
		}
		if (string.IsNullOrEmpty(i))
		{
			return InstantiateList(SanitizeFileName(reg), writestate, PathOption.ForceFile);
		}
		return InstantiateList(SanitizeFolderPath(i) + "/" + SanitizeFileName(reg), writestate);
	}

	internal static string PrepareSiblingAssetPath(UnityEngine.Object instance, string b = "", bool forcecomp = true)
	{
		string assetPath = AssetDatabase.GetAssetPath(instance);
		string directoryName = Path.GetDirectoryName(assetPath);
		if (string.IsNullOrEmpty(b))
		{
			b = Path.GetFileName(assetPath);
		}
		if (b.StartsWith("."))
		{
			b = (string.IsNullOrEmpty(instance.name) ? "SomeAsset" : instance.name) + b;
		}
		return AwakeList(directoryName, b, forcecomp);
	}

	internal static string SanitizePath(string param)
	{
		if (string.IsNullOrEmpty(param))
		{
			Debug.LogWarning("Legalizing empty path! Returned path as 'EmptyPath'");
			return "EmptyPath";
		}
		string extension = Path.GetExtension(param);
		if (!string.IsNullOrEmpty(extension))
		{
			string directoryName = Path.GetDirectoryName(param);
			string text = SanitizeFileName(Path.GetFileNameWithoutExtension(param));
			if (!string.IsNullOrEmpty(directoryName))
			{
				directoryName = SanitizeFolderPath(directoryName);
				return directoryName + "/" + text + extension;
			}
			return text + extension;
		}
		return SanitizeFolderPath(param);
	}

	internal static string SanitizeFolderPath(string init)
	{
		string _CustomerServer = Regex.Escape(new string(Path.GetInvalidPathChars()));
		init = init.Replace('\\', '/');
		if (init.IndexOf('/') > 0)
		{
			init = string.Join("/", from s in init.Split(new char[1] { '/' })
				select Regex.Replace(s, "[" + _CustomerServer + "]", "-"));
		}
		return init;
	}

	internal static string SanitizeFileName(string setup)
	{
		string text = Regex.Escape(new string(Path.GetInvalidFileNameChars()));
		if (!string.IsNullOrEmpty(setup))
		{
			return Regex.Replace(setup, "[" + text + "]", "-");
		}
		return "Unnamed";
	}

	internal static MethodInfo TestList(this Type info, string cust)
	{
		MethodInfo[] array = (from m in info.GetMethods(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
			where m.Name == cust
			select m).ToArray();
		switch (array.Length)
		{
		case 0:
			Debug.LogError("Method " + cust + " not found in " + info.Name);
			return null;
		default:
			Debug.LogError("Multiple methods named " + cust + " found in " + info.Name);
			return null;
		case 1:
			return array[0];
		}
	}

	internal static MethodInfo MapList(this Type ident, string pred, Type dic)
	{
		MethodInfo[] array = (from m in ident.GetMethods(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
			where m.Name == pred && m.GetParameters().Any((ParameterInfo p) => p.ParameterType == dic)
			select m).ToArray();
		switch (array.Length)
		{
		default:
			Debug.LogError("Multiple methods named " + pred + " found in " + ident.Name + " with parameter of type " + dic.Name);
			return null;
		case 1:
			return array[0];
		case 0:
			Debug.LogError("Method " + pred + " not found in " + ident.Name + " with parameter of type " + dic.Name);
			return null;
		}
	}

	internal static MethodInfo ValidateList(this Type setup, string ivk, Type[] temp)
	{
		MethodInfo[] array = (from m in setup.GetMethods(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
			where m.Name == ivk && !temp.Except(m.GetParameters().Select(_003C_003Ec.m_ConfigObserver.IncludeSetter)).Any()
			select m).ToArray();
		switch (array.Length)
		{
		case 1:
			return array[0];
		default:
			Debug.LogError("Multiple methods named " + ivk + " found in " + setup.Name + " with parameters of types " + string.Join(", ", temp.Select((Type ht) => ht.Name)));
			return null;
		case 0:
			Debug.LogError("Method " + ivk + " not found in " + setup.Name + " with parameters of types " + string.Join(", ", temp.Select((Type ht) => ht.Name)));
			return null;
		}
	}

	internal static MethodInfo CustomizeList(this Type res, string visitor, int serv_Low)
	{
		MethodInfo[] array = (from m in res.GetMethods(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
			where m.Name == visitor && m.GetParameters().Length == serv_Low
			select m).ToArray();
		switch (array.Length)
		{
		case 0:
			Debug.LogError($"Method {visitor} not found in {res.Name} with {serv_Low} parameters");
			return null;
		case 1:
			return array[0];
		default:
			Debug.LogError($"Multiple methods named {visitor} found in {res.Name} with {serv_Low} parameters");
			return null;
		}
	}

	internal static void RateList(Vector3 value, Vector3 pred, float res = 1.4f, bool stripres2 = false, bool isinstance3 = false)
	{
		Vector3 forward = value - (value + pred);
		GetList(value, res, Quaternion.LookRotation(forward), stripres2, isinstance3);
	}

	internal static void DestroyList(Vector3 instance, Vector3 b, bool loadrule = false, bool containssecond2 = false)
	{
		Vector3 forward = instance - (instance + b);
		GetList(instance, b.magnitude, Quaternion.LookRotation(forward), loadrule, containssecond2);
	}

	internal static void GetList(Vector3 value, float counter, Quaternion? dic = null, bool evaluatevis2 = true, bool issecond3 = false)
	{
		SceneView lastActiveSceneView = SceneView.lastActiveSceneView;
		if ((bool)lastActiveSceneView)
		{
			Camera camera = lastActiveSceneView.camera;
			if (!dic.HasValue)
			{
				dic = camera.transform.rotation;
			}
			float newSize = counter * Mathf.Sin(camera.fieldOfView * 0.5f * (MathF.PI / 180f));
			lastActiveSceneView.LookAt(value, dic.Value, newSize, issecond3, !evaluatevis2);
		}
	}

	internal static void FrameAvatar(this VRCAvatarDescriptor item, bool iscfg = false)
	{
		float avatarHeight = item.GetAvatarHeight();
		Transform transform = item.transform;
		Vector3 position = transform.position;
		Vector3 vector = position + Vector3.up * avatarHeight;
		RateList((position + vector * 5f) / 6f, transform.forward, avatarHeight * 0.66f, iscfg);
	}

	internal static float GetAvatarHeight(this VRCAvatarDescriptor first)
	{
		try
		{
			Vector3 position = first.transform.position;
			Animator component = first.GetComponent<Animator>();
			Transform boneTransform = component.GetBoneTransform(HumanBodyBones.Head);
			Transform boneTransform2 = component.GetBoneTransform(HumanBodyBones.Neck);
			Vector3 position2 = boneTransform.position;
			return (position2 + (position2 - boneTransform2.position) - position).y;
		}
		catch
		{
			return first.ViewPosition.y;
		}
	}

	internal static Vector3 ProjectOntoLine(Vector3 param, Vector3 selection, Vector3 third)
	{
		third = third.normalized;
		float num = Vector3.Dot(selection - param, third);
		return param + third * num;
	}

	private static Texture2D TrimTransparentBorder(Texture2D ident, float reg = 0.2f, int position_dic = 1)
	{
		if (ident == null)
		{
			throw new ArgumentNullException("texture");
		}
		using ReadableTextureScope readableTextureScope = new ReadableTextureScope(ident);
		Texture2D texture = readableTextureScope.texture;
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
				if (texture.GetPixel(j, i).a >= reg)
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
		int num7 = num5 + position_dic * 2;
		int num8 = num6 + position_dic * 2;
		if (num5 >= 1 && num6 >= 1)
		{
			Color[] pixels = texture.GetPixels(num, num3, num5, num6);
			Texture2D texture2D = new Texture2D(num7, num8);
			for (int k = 0; k < num8; k++)
			{
				for (int l = 0; l < num7; l++)
				{
					if (l < position_dic || l >= position_dic + num5 || k < position_dic || k >= position_dic + num6)
					{
						texture2D.SetPixel(l, k, Color.clear);
					}
				}
			}
			texture2D.SetPixels(position_dic, position_dic, num5, num6, pixels);
			texture2D.Apply();
			return texture2D;
		}
		Debug.LogError("Trimmed texture has zero size.");
		return null;
	}

	internal static Texture2D SharedColorTexture(Color res)
	{
		if (connectionProcessor == null)
		{
			connectionProcessor = new Texture2D(1, 1, TextureFormat.RGBAFloat, mipChain: false)
			{
				filterMode = FilterMode.Point,
				anisoLevel = 0
			};
		}
		connectionProcessor.SetPixel(0, 0, res);
		connectionProcessor.Apply();
		return connectionProcessor;
	}

	internal static Texture2D ColorTexture(Color instance)
	{
		Texture2D texture2D = new Texture2D(1, 1, TextureFormat.RGBA32, mipChain: false);
		texture2D.filterMode = FilterMode.Point;
		texture2D.anisoLevel = 0;
		texture2D.SetPixel(0, 0, instance);
		texture2D.Apply();
		return texture2D;
	}

	internal static Texture2D DeleteList(Color v, int start_ivk)
	{
		return CreateList(v, start_ivk, Color.clear);
	}

	internal static Texture2D CreateList(Color first, int vis_Position, Color dic)
	{
		Texture2D texture2D = new Texture2D(vis_Position, vis_Position, TextureFormat.RGBA32, mipChain: false)
		{
			filterMode = FilterMode.Point,
			anisoLevel = 0
		};
		for (int i = 0; i < vis_Position; i++)
		{
			for (int j = 0; j < vis_Position; j++)
			{
				Vector2 a = new Vector2(j, i);
				Vector2 b = new Vector2((float)vis_Position / 2f, (float)vis_Position / 2f);
				if (Vector2.Distance(a, b) > (float)vis_Position / 2f)
				{
					texture2D.SetPixel(j, i, dic);
				}
				else
				{
					texture2D.SetPixel(j, i, first);
				}
			}
		}
		texture2D.Apply();
		return texture2D;
	}

	internal static CachedTextureContent CachedIcon(string value, string vis, string template = "")
	{
		CachedTextureContent cachedTextureContent = new CachedTextureContent(vis, template);
		if (cachedTextureContent.texture() == null)
		{
			GUIContent gUIContent = EditorGUIUtility.IconContent(value);
			if (gUIContent != null && gUIContent.image != null)
			{
				cachedTextureContent.texture(TrimTransparentBorder(gUIContent.image as Texture2D));
			}
		}
		return cachedTextureContent;
	}

	internal static Color Grey(float i)
	{
		if (i > 1f)
		{
			i /= 255f;
		}
		return new Color(i, i, i, 1f);
	}

	internal static Texture2D ReadPixelsScaled(Texture2D task, int ivk_counter, int version_res, out Color[] asset2, bool applyattr3 = false)
	{
		task.filterMode = FilterMode.Point;
		RenderTexture temporary = RenderTexture.GetTemporary(ivk_counter, version_res);
		temporary.filterMode = FilterMode.Point;
		RenderTexture.active = temporary;
		Graphics.Blit(task, temporary);
		Texture2D texture2D = new Texture2D(ivk_counter, version_res);
		texture2D.ReadPixels(new Rect(0f, 0f, ivk_counter, version_res), 0, 0);
		Color[] pixels = texture2D.GetPixels();
		RenderTexture.active = null;
		asset2 = pixels;
		if (applyattr3)
		{
			UnityEngine.Object.DestroyImmediate(texture2D);
			return null;
		}
		return texture2D;
	}

	internal static void MirrorTransform(Transform asset, Transform ivk, Transform template, bool moveres2, bool isparam3, Axis vis4 = Axis.X, PlaneAxis reference5 = PlaneAxis.YZ, Axis vis6 = Axis.None)
	{
		if (moveres2 && asset != asset.root)
		{
			Animator componentInChildren = asset.root.GetComponentInChildren<Animator>();
			if (componentInChildren != null && (bool)componentInChildren.avatar && componentInChildren.isHuman && asset.IsChildOf(componentInChildren.transform))
			{
				for (int i = 0; i < 55; i++)
				{
					Transform boneTransform = componentInChildren.GetBoneTransform((HumanBodyBones)i);
					if ((bool)boneTransform && boneTransform == asset.parent)
					{
						if (!TryGetMirroredBoneIndex(i, out var ord))
						{
							break;
						}
						Transform boneTransform2 = componentInChildren.GetBoneTransform((HumanBodyBones)ord);
						if ((bool)boneTransform2)
						{
							Vector3 localPosition = asset.localPosition;
							Quaternion localRotation = asset.localRotation;
							Undo.SetTransformParent(asset, boneTransform2, "Mirror Transform");
							ivk.localPosition = localPosition;
							ivk.localRotation = localRotation;
							Debug.Log("Mirrored!");
							return;
						}
						Debug.LogWarning("Attempting to mirror through humanoid but mirror human bone can't be found!");
						break;
					}
				}
			}
		}
		if ((bool)template)
		{
			Vector3 position = asset.position;
			if (!isparam3)
			{
				Vector3 position2 = template.position;
				Vector3 ident = position2 + (position - position2).Negate(vis4) - position;
				ident = ident.Mask(vis4);
				position += ident;
				ivk.position = position;
			}
			else
			{
				Vector3 position3 = template.InverseTransformPoint(position).Negate(vis4);
				ivk.position = template.TransformPoint(position3);
			}
		}
		else
		{
			ivk.position = asset.position.Negate(vis4);
		}
		if (reference5 != PlaneAxis.None)
		{
			ivk.rotation = ListList(asset.rotation, reference5);
			if (vis6 != Axis.None)
			{
				ivk.Rotate(vis6.HasFlag(Axis.X) ? 180 : 0, vis6.HasFlag(Axis.Y) ? 180 : 0, vis6.HasFlag(Axis.Z) ? 180 : 0, Space.Self);
			}
		}
	}

	private static Quaternion ResolveList(Quaternion value, Vector3 ivk)
	{
		return Quaternion.LookRotation(Vector3.Reflect(value * Vector3.forward, ivk), Vector3.Reflect(value * Vector3.up, ivk));
	}

	private static Quaternion ListList(Quaternion def, PlaneAxis vis)
	{
		return ResolveList(def, vis switch
		{
			PlaneAxis.XZ => Vector3.up,
			PlaneAxis.XY => Vector3.forward,
			_ => Vector3.right,
		});
	}

	internal static void SetLocalScaleKeepingWorldPositions(Transform setup, Vector3 map, Transform[] res, bool forcekey2 = true)
	{
		if (forcekey2)
		{
			Undo.RecordObject(setup, "Scale and Preserve");
			foreach (Transform transform in res)
			{
				if (!(transform == null))
				{
					Undo.RecordObject(transform, "Scale and Preserve");
				}
			}
		}
		Vector3[] array = new Vector3[res.Length];
		for (int j = 0; j < res.Length; j++)
		{
			Transform transform2 = res[j];
			if (!(transform2 == null))
			{
				array[j] = transform2.position;
			}
		}
		setup.localScale = map;
		for (int k = 0; k < res.Length; k++)
		{
			Transform transform3 = res[k];
			if (!(transform3 == null))
			{
				transform3.position = array[k];
			}
		}
	}

	internal static VRCContactSender FillList(this VRCContactReceiver res, GameObject cfg)
	{
		VRCContactSender vRCContactSender = Undo.AddComponent<VRCContactSender>(cfg);
		new PhysBoneColliderSnapshot(res).Apply(vRCContactSender);
		vRCContactSender.collisionTags = res.collisionTags;
		vRCContactSender.rootTransform = res.rootTransform;
		if (vRCContactSender.rootTransform == vRCContactSender.transform)
		{
			vRCContactSender.rootTransform = null;
		}
		return vRCContactSender;
	}

	internal static VRCContactSender WriteList(this VRCPhysBoneCollider asset, GameObject selection)
	{
		VRCContactSender vRCContactSender = Undo.AddComponent<VRCContactSender>(selection);
		new PhysBoneColliderSnapshot(asset).Apply(vRCContactSender);
		vRCContactSender.rootTransform = asset.rootTransform;
		if (vRCContactSender.rootTransform == vRCContactSender.transform)
		{
			vRCContactSender.rootTransform = null;
		}
		return vRCContactSender;
	}

	internal static VRCContactReceiver ForgotList(this VRCContactSender init, GameObject result)
	{
		VRCContactReceiver vRCContactReceiver = Undo.AddComponent<VRCContactReceiver>(result);
		new PhysBoneColliderSnapshot(init).Apply(vRCContactReceiver);
		vRCContactReceiver.collisionTags = init.collisionTags;
		vRCContactReceiver.rootTransform = init.rootTransform;
		if (vRCContactReceiver.rootTransform == vRCContactReceiver.transform)
		{
			vRCContactReceiver.rootTransform = null;
		}
		return vRCContactReceiver;
	}

	internal static VRCContactReceiver StopList(this VRCPhysBoneCollider param, GameObject cfg)
	{
		VRCContactReceiver vRCContactReceiver = Undo.AddComponent<VRCContactReceiver>(cfg);
		new PhysBoneColliderSnapshot(param).Apply(vRCContactReceiver);
		vRCContactReceiver.rootTransform = param.rootTransform;
		if (vRCContactReceiver.rootTransform == vRCContactReceiver.transform)
		{
			vRCContactReceiver.rootTransform = null;
		}
		return vRCContactReceiver;
	}

	internal static VRCPhysBoneCollider CheckList(this VRCContactReceiver task, GameObject cont)
	{
		VRCPhysBoneCollider vRCPhysBoneCollider = Undo.AddComponent<VRCPhysBoneCollider>(cont);
		new PhysBoneColliderSnapshot(task).Apply(vRCPhysBoneCollider);
		vRCPhysBoneCollider.rootTransform = task.rootTransform;
		if (vRCPhysBoneCollider.rootTransform == vRCPhysBoneCollider.transform)
		{
			vRCPhysBoneCollider.rootTransform = null;
		}
		return vRCPhysBoneCollider;
	}

	internal static VRCPhysBoneCollider PrepareList(this VRCContactSender reference, GameObject selection)
	{
		VRCPhysBoneCollider vRCPhysBoneCollider = Undo.AddComponent<VRCPhysBoneCollider>(selection);
		new PhysBoneColliderSnapshot(reference).Apply(vRCPhysBoneCollider);
		vRCPhysBoneCollider.rootTransform = reference.rootTransform;
		if (vRCPhysBoneCollider.rootTransform == vRCPhysBoneCollider.transform)
		{
			vRCPhysBoneCollider.rootTransform = null;
		}
		return vRCPhysBoneCollider;
	}

	internal static void AssetList(VRCAvatarDescriptor spec, ref string[] caller, ref int[] res)
	{
		string[] array = new string[8] { "Base", "Additive", "Gesture", "Action", "FX", "Sitting", "TPose", "IKPose" };
		if (!spec)
		{
			caller = Array.Empty<string>();
			res = Array.Empty<int>();
			return;
		}
		List<(string, int)> list = new List<(string, int)>();
		for (int i = 0; i < array.Length; i++)
		{
			int num = ((i == 0) ? i : (i + 1));
			if (spec.TryGetPlayableLayerController((VRCAvatarDescriptor.AnimLayerType)num, out var _))
			{
				list.Add((array[i], num));
			}
		}
		caller = new string[list.Count];
		res = new int[list.Count];
		for (int j = 0; j < list.Count; j++)
		{
			caller[j] = list[j].Item1;
			res[j] = list[j].Item2;
		}
	}

	internal static bool TryGetPlayableLayerController(this VRCAvatarDescriptor item, VRCAvatarDescriptor.AnimLayerType cust, out UnityEditor.Animations.AnimatorController proc)
	{
		proc = (from l in item.baseAnimationLayers.Concat(item.specialAnimationLayers)
			where l.type == cust
			select l.animatorController).FirstOrDefault() as UnityEditor.Animations.AnimatorController;
		return proc != null;
	}

	internal static UnityEditor.Animations.AnimatorController GetPlayableLayerController(this VRCAvatarDescriptor def, VRCAvatarDescriptor.AnimLayerType cont)
	{
		if (!def.TryGetPlayableLayerController(cont, out var proc))
		{
			return null;
		}
		return proc;
	}

	internal static bool SetPlayableLayerController(this VRCAvatarDescriptor setup, VRCAvatarDescriptor.AnimLayerType attr, RuntimeAnimatorController role)
	{
		_003C_003Ec__DisplayClass446_0 map = default(_003C_003Ec__DisplayClass446_0);
		map._PrinterServer = attr;
		map._WriterServer = role;
		map._ParamsServer = setup;
		if (!TryAssignLayerController(map._ParamsServer.baseAnimationLayers, ref map))
		{
			return TryAssignLayerController(map._ParamsServer.specialAnimationLayers, ref map);
		}
		return true;
	}

	internal static int RegisterList(this VRCAvatarDescriptor instance, VRCAvatarDescriptor.AnimLayerType second)
	{
		return GetWriteDefaultsMode(instance.GetPlayableLayerController(second));
	}

	internal static VRCAvatarDescriptor LogoutList(GameObject item, Action pol = null)
	{
		if (m_ContextProcessor == null)
		{
			m_ContextProcessor = new Dictionary<GameObject, VRCAvatarDescriptor>();
		}
		m_ContextProcessor.TryGetValue(item, out var value);
		VRCAvatarDescriptor vRCAvatarDescriptor = item.transform.root.GetComponentsInChildren<VRCAvatarDescriptor>().FirstOrDefault((VRCAvatarDescriptor a) => item.transform.IsChildOf(a.transform));
		if (vRCAvatarDescriptor != value)
		{
			m_ContextProcessor[item] = vRCAvatarDescriptor;
			pol?.Invoke();
		}
		return vRCAvatarDescriptor;
	}

	[SpecialName]
	internal static int MaxParameterCost()
	{
		if (cachedMaxParameterCost == 0)
		{
			try
			{
				cachedMaxParameterCost = (int)FindType("VRCExpressionParameters").GetField("MAX_PARAMETER_COST", BindingFlags.Static | BindingFlags.Public).GetValue(null);
			}
			catch
			{
				Debug.LogWarning("Failed to dynamically get MAX_PARAMETER_COST. Falling back to 256");
				cachedMaxParameterCost = 256;
			}
		}
		return cachedMaxParameterCost;
	}

	internal static int CalcSyncedTotalCost(this VRCExpressionParameters def)
	{
		int num = 0;
		List<string> list = new List<string>();
		VRCExpressionParameters.Parameter[] parameters = def.parameters;
		foreach (VRCExpressionParameters.Parameter parameter in parameters)
		{
			if (!string.IsNullOrEmpty(parameter.name) && !list.Contains(parameter.name) && parameter.IsNetworkSynced())
			{
				list.Add(parameter.name);
				num += ((parameter.valueType == VRCExpressionParameters.ValueType.Bool) ? 1 : 8);
			}
		}
		return num;
	}

	internal static int GetRemainingCost(this VRCExpressionParameters var1, bool includesecond = true, bool istemp = true)
	{
		if (!(var1 == null))
		{
			int num = (includesecond ? var1.CalcSyncedTotalCost() : var1.CalcTotalCost());
			return MaxParameterCost() - num;
		}
		if (istemp)
		{
			return MaxParameterCost();
		}
		return 0;
	}

	internal static void RemoveInvalidParameters(this VRCExpressionParameters info)
	{
		if (!info)
		{
			return;
		}
		List<string> list = new List<string>();
		List<VRCExpressionParameters.Parameter> list2 = info.parameters.ToList();
		for (int num = info.parameters.Length - 1; num >= 0; num--)
		{
			VRCExpressionParameters.Parameter parameter = info.parameters[num];
			if (!string.IsNullOrEmpty(parameter.name) && !list.Contains(parameter.name))
			{
				list.Add(parameter.name);
			}
			else
			{
				list2.RemoveAt(num);
			}
		}
		info.parameters = list2.ToArray();
		EditorUtility.SetDirty(info);
	}

	internal static ValidationResult PrintList(this VRCAvatarDescriptor init, VRCExpressionParameters selection, bool validatedic = true, bool isparam2 = true)
	{
		return init.SearchList((selection == null) ? null : selection.parameters.ToList(), validatedic, isparam2);
	}

	internal static ValidationResult SearchList(this VRCAvatarDescriptor asset, IEnumerable<VRCExpressionParameters.Parameter> ivk, bool isproc = true, bool explicitx2 = true, bool iscol3 = false)
	{
		if (asset == null)
		{
			return (false, "Avatar is not set (Null)");
		}
		if (!iscol3 && asset.expressionParameters == null)
		{
			ValidationResult result = new ValidationResult(isparam: false, "Avatar Expression Parameters are not set (Null)");
			result.errorCode = 1;
			return result;
		}
		return asset.expressionParameters.CompareError(ivk, isproc, explicitx2, iscol3);
	}

	internal static ValidationResult RevertList(this VRCExpressionParameters init, VRCExpressionParameters pred, bool extractres = true, bool isident2 = true)
	{
		return init.CompareError(pred?.parameters.ToList(), extractres, isident2);
	}

	internal static ValidationResult OrderError(this VRCExpressionParameters spec, IEnumerable<VRCExpressionParameters> token, bool isrule = true, bool overridesetup2 = true)
	{
		return spec.CompareError((from p in token?.Where((VRCExpressionParameters p) => p != null).SelectMany((VRCExpressionParameters p) => p.parameters)
			where p != null
			select p), isrule, overridesetup2);
	}

	internal static ValidationResult CompareError(this VRCExpressionParameters var1, IEnumerable<VRCExpressionParameters.Parameter> map, bool isproc = true, bool moveresult2 = true, bool setconfig3 = false)
	{
		if (map == null)
		{
			return (false, "Expression Paramereters are not set (Null)");
		}
		bool flag = var1 == null;
		ValidationResult result;
		if (!(!setconfig3 && flag))
		{
			int num = (flag ? 0 : (isproc ? var1.CalcSyncedTotalCost() : var1.CalcTotalCost()));
			int num2 = 0;
			foreach (VRCExpressionParameters.Parameter item in map)
			{
				if (item != null && !string.IsNullOrEmpty(item.name) && item.IsNetworkSynced() && (flag || moveresult2 || var1.FindParameter(item.name) == null))
				{
					num2 += VRCExpressionParameters.TypeCost(item.valueType);
				}
			}
			if (num + num2 > MaxParameterCost())
			{
				result = new ValidationResult(isparam: false, $"Expression Parameters would exceed the {MaxParameterCost()} cost limit");
				result.errorCode = 2;
				return result;
			}
			return (true, string.Empty);
		}
		result = new ValidationResult(isparam: false, "Target Expression Parameters are not set (Null)");
		result.errorCode = 1;
		return result;
	}

	internal static VRCExpressionParameters.Parameter[] SetError(this VRCAvatarDescriptor i, VRCExpressionParameters pred, bool istag = true, bool applyinstance2 = true)
	{
		return i.PostError((pred == null) ? null : pred.parameters, istag, applyinstance2);
	}

	internal static VRCExpressionParameters.Parameter[] PostError(this VRCAvatarDescriptor spec, IEnumerable<VRCExpressionParameters.Parameter> vis, bool isstate = true, bool usekey2 = true)
	{
		if (spec == null)
		{
			throw new NullReferenceException("Avatar is not set (Null)");
		}
		if (spec.expressionParameters == null)
		{
			throw new NullReferenceException("Avatar Expression Parameters are not set (Null)");
		}
		return spec.expressionParameters.EnableError(vis, isstate, usekey2);
	}

	internal static VRCExpressionParameters.Parameter[] SetupError(this VRCExpressionParameters def, VRCExpressionParameters attr, bool procstop = true, bool istask2 = true)
	{
		return def.EnableError((attr == null) ? null : attr.parameters, procstop, istask2);
	}

	internal static VRCExpressionParameters.Parameter[] EnableError(this VRCExpressionParameters def, IEnumerable<VRCExpressionParameters.Parameter> b, bool ignorefield = true, bool useresult2 = true, string map3 = "", string connection4 = "")
	{
		if (b == null)
		{
			throw new NullReferenceException("Expression Paramereters are not set (Null)");
		}
		if (!(def == null))
		{
			if (map3 == null)
			{
				map3 = string.Empty;
			}
			if (connection4 == null)
			{
				connection4 = string.Empty;
			}
			string m_EventServer = string.Empty;
			VRCExpressionParameters.Parameter[] array = b.ToArray();
			VRCExpressionParameters.Parameter[] array2;
			if (!useresult2)
			{
				while (true)
				{
					array2 = array;
					int num = 0;
					string text2;
					while (num < array2.Length)
					{
						VRCExpressionParameters.Parameter parameter = array2[num];
						string text = map3 + parameter.name + connection4 + m_EventServer;
						text2 = SortRules(text, delegate(string s)
						{
							_003C_003Ec__DisplayClass465_1 _003C_003Ec__DisplayClass465_ = new _003C_003Ec__DisplayClass465_1();
							_003C_003Ec__DisplayClass465_._FacadeServer = s;
							return !def.parameters.Any(_003C_003Ec__DisplayClass465_.FlushConnection);
						});
						if (!(text2 != text))
						{
							num++;
							continue;
						}
						goto IL_00e4;
					}
					break;
					IL_00e4:
					TryGetTrailingNumber(text2, out var b2);
					m_EventServer = $" {b2}";
				}
			}
			if (map3 != connection4 || map3 != m_EventServer || map3 != string.Empty)
			{
				array = array.Select(delegate(VRCExpressionParameters.Parameter p)
				{
					VRCExpressionParameters.Parameter parameter2 = p.PublishError();
					parameter2.name = map3 + p.name + connection4 + m_EventServer;
					return parameter2;
				}).ToArray();
			}
			List<VRCExpressionParameters.Parameter> list = new List<VRCExpressionParameters.Parameter>();
			array2 = array;
			foreach (VRCExpressionParameters.Parameter _AdvisorServer in array2)
			{
				if (!def.parameters.Any((VRCExpressionParameters.Parameter p2) => p2.name == _AdvisorServer.name))
				{
					VRCExpressionParameters.Parameter item = _AdvisorServer.PublishError();
					list.Add(item);
				}
			}
			def.parameters = def.parameters.Concat(list).ToArray();
			if (ignorefield)
			{
				def.RemoveInvalidParameters();
			}
			EditorUtility.SetDirty(def);
			return list.ToArray();
		}
		throw new NullReferenceException("Target Expression Parameters are not set (Null)");
	}

	internal static VRCExpressionParameters.Parameter PublishError(this VRCExpressionParameters.Parameter asset)
	{
		VRCExpressionParameters.Parameter parameter = new VRCExpressionParameters.Parameter();
		asset.CopyTo(parameter);
		return parameter;
	}

	internal static void CopyTo(this VRCExpressionParameters.Parameter def, VRCExpressionParameters.Parameter pol)
	{
		pol.name = def.name;
		pol.valueType = def.valueType;
		pol.saved = def.saved;
		pol.defaultValue = def.defaultValue;
		pol.SetNetworkSynced(def.IsNetworkSynced());
	}

	internal static void SetNetworkSynced(this VRCExpressionParameters.Parameter res, bool appendpred)
	{
		if (res != null)
		{
			if (!networkSyncedFieldResolved)
			{
				networkSyncedFieldResolved = true;
				networkSyncedField = res.GetType().GetField("networkSynced", BindingFlags.Instance | BindingFlags.Public);
			}
			if (!(networkSyncedField == null))
			{
				networkSyncedField.SetValue(res, appendpred);
			}
		}
	}

	internal static bool IsNetworkSynced(this VRCExpressionParameters.Parameter ident)
	{
		if (ident != null)
		{
			if (!networkSyncedFieldResolved)
			{
				networkSyncedFieldResolved = true;
				networkSyncedField = ident.GetType().GetField("networkSynced", BindingFlags.Instance | BindingFlags.Public);
			}
			if (networkSyncedField == null)
			{
				return true;
			}
			return (bool)networkSyncedField.GetValue(ident);
		}
		return true;
	}

	internal static VRCExpressionParameters GetOrCreateExpressionParameters(this VRCAvatarDescriptor value, string pol, bool stripproc = false)
	{
		VRCExpressionParameters vRCExpressionParameters = value.expressionParameters;
		if (!vRCExpressionParameters)
		{
			vRCExpressionParameters = ScriptableObject.CreateInstance<VRCExpressionParameters>();
			vRCExpressionParameters.parameters = Array.Empty<VRCExpressionParameters.Parameter>();
			AssetDatabase.CreateAsset(vRCExpressionParameters, AwakeList(pol, value.name + " Parameters.asset"));
		}
		else if (stripproc)
		{
			vRCExpressionParameters = OrderRules(vRCExpressionParameters, AwakeList(pol, vRCExpressionParameters.name + ".asset"));
		}
		value.customExpressions = true;
		value.expressionParameters = vRCExpressionParameters;
		EditorUtility.SetDirty(value);
		return vRCExpressionParameters;
	}

	internal static void SetExpressionParameters(this VRCAvatarDescriptor instance, VRCExpressionParameters visitor)
	{
		instance.expressionParameters = visitor;
		if ((bool)visitor)
		{
			instance.customExpressions = true;
		}
		else if (!instance.expressionsMenu)
		{
			instance.customExpressions = false;
		}
		EditorUtility.SetDirty(instance);
	}

	internal static ValidationResult CancelError(this VRCExpressionParameters.Parameter ident, VRCExpressionParameters.Parameter second, bool countcomp = true)
	{
		if (ident == second)
		{
			return true;
		}
		if (ident != null && second != null)
		{
			if (!(ident.name == second.name))
			{
				return new ValidationResult(isparam: false, "Parameters don't match by name", 1);
			}
			if (ident.valueType == second.valueType)
			{
				return true;
			}
			if (!countcomp)
			{
				return new ValidationResult(isparam: false, "Parameters don't match by type.", 2);
			}
			return true;
		}
		return new ValidationResult(isparam: false, "One of the parameters is null");
	}

	internal static ValidationResult CountError(this VRCAvatarDescriptor i, VRCExpressionsMenu reg)
	{
		if (!(i == null))
		{
			if (i.expressionsMenu == null)
			{
				ValidationResult result = new ValidationResult(isparam: false, "Avatar Expressions Menu is not set (Null)");
				result.errorCode = 1;
				return result;
			}
			return i.expressionsMenu.DisableError(reg);
		}
		return (false, "Avatar is not set (Null)");
	}

	internal static ValidationResult DisableError(this VRCExpressionsMenu ident, VRCExpressionsMenu b)
	{
		if (!(b == null))
		{
			if (ident == null)
			{
				return new ValidationResult(isparam: false, "Target Expression Menu is not set (Null)");
			}
			return ident.QueryError(b.controls.Count);
		}
		return new ValidationResult(isparam: false, "Expression Menu is not set (Null)");
	}

	internal static ValidationResult InsertError(this VRCExpressionsMenu.Control i, VRCExpressionsMenu selection)
	{
		if (!(selection == null))
		{
			return i.RestartError(selection.controls.Count);
		}
		return (false, "Expression Menu is not set (Null)");
	}

	internal static ValidationResult RestartError(this VRCExpressionsMenu.Control ident, int startmap)
	{
		if (ident != null)
		{
			if (ident.type == VRCExpressionsMenu.Control.ControlType.SubMenu)
			{
				return ident.subMenu.QueryError(startmap);
			}
			return (false, "Control is not a SubMenu");
		}
		return (false, "Control is Null");
	}

	internal static ValidationResult QueryError(this VRCExpressionsMenu first, int remove_VISITORAt)
	{
		ValidationResult result;
		if (!(first == null))
		{
			if (first.controls.Count + remove_VISITORAt <= 8)
			{
				return (true, "Can add controls");
			}
			result = new ValidationResult(isparam: false, $"Adding {remove_VISITORAt} controls to {first.name} would exceed the 8 controls limit");
			result.errorCode = 2;
			return result;
		}
		result = new ValidationResult(isparam: false, "SubMenu is Null");
		result.errorCode = 1;
		return result;
	}

	internal static VRCExpressionsMenu.Control[] AddError(this VRCAvatarDescriptor config, VRCExpressionsMenu result)
	{
		if (config == null)
		{
			throw new NullReferenceException("Avatar is not set (Null)");
		}
		if (config.expressionsMenu == null)
		{
			throw new NullReferenceException("Avatar Expressions Menu is not set (Null)");
		}
		return config.expressionsMenu.InvokeError(result);
	}

	internal static VRCExpressionsMenu.Control[] InvokeError(this VRCExpressionsMenu var1, VRCExpressionsMenu reg)
	{
		if (!(var1 == null))
		{
			if (reg == null)
			{
				throw new NullReferenceException("Source Expression Menu is not set (Null)");
			}
			return var1.ExcludeError(reg.controls);
		}
		throw new NullReferenceException("Target Expression Menu is not set (Null)");
	}

	internal static VRCExpressionsMenu.Control[] FindError(this VRCExpressionsMenu.Control res, VRCExpressionsMenu ord)
	{
		if (res == null)
		{
			throw new ArgumentException("Control is Null");
		}
		if (res.type != VRCExpressionsMenu.Control.ControlType.SubMenu)
		{
			throw new ArgumentException("Control is not a SubMenu");
		}
		return res.subMenu.InvokeError(ord);
	}

	internal static VRCExpressionsMenu.Control[] ExcludeError(this VRCExpressionsMenu reference, IEnumerable<VRCExpressionsMenu.Control> col)
	{
		if (reference == null)
		{
			throw new NullReferenceException("Target Expression Menu is not set (Null)");
		}
		if (reference.controls == null)
		{
			reference.controls = new List<VRCExpressionsMenu.Control>();
		}
		if (col == null)
		{
			throw new NullReferenceException("New Controls are Null");
		}
		VRCExpressionsMenu.Control[] array = (col as VRCExpressionsMenu.Control[]) ?? col.ToArray();
		if (reference.controls.Count + array.Length <= 8)
		{
			VRCExpressionsMenu.Control[] array2 = array.Select(InitError).ToArray();
			VRCExpressionsMenu.Control[] array3 = array2;
			foreach (VRCExpressionsMenu.Control item in array3)
			{
				reference.controls.Add(item);
			}
			EditorUtility.SetDirty(reference);
			return array2;
		}
		throw new Exception($"Adding {array.Length} controls to {reference.name} would exceed the 8 controls limit");
	}

	internal static VRCExpressionsMenu.Control InitError(VRCExpressionsMenu.Control reference)
	{
		VRCExpressionsMenu.Control control = new VRCExpressionsMenu.Control
		{
			type = reference.type,
			value = reference.value,
			icon = reference.icon,
			name = reference.name,
			subMenu = reference.subMenu,
			parameter = VisitError(reference.parameter)
		};
		if (reference.subParameters == null)
		{
			control.subParameters = Array.Empty<VRCExpressionsMenu.Control.Parameter>();
		}
		else
		{
			int num = reference.subParameters.Length;
			control.subParameters = new VRCExpressionsMenu.Control.Parameter[num];
			for (int i = 0; i < num; i++)
			{
				control.subParameters[i] = VisitError(reference.subParameters[i]);
			}
		}
		return control;
	}

	internal static VRCExpressionsMenu.Control.Parameter VisitError(VRCExpressionsMenu.Control.Parameter def)
	{
		return new VRCExpressionsMenu.Control.Parameter
		{
			name = ((def != null) ? def.name : string.Empty)
		};
	}

	internal static bool AnyMenu(this VRCExpressionsMenu value, Func<VRCExpressionsMenu, bool> selection, HashSet<VRCExpressionsMenu> tag = null)
	{
		if (value == null)
		{
			return false;
		}
		if (tag == null)
		{
			tag = new HashSet<VRCExpressionsMenu>();
		}
		if (!tag.Add(value))
		{
			return false;
		}
		if (selection(value))
		{
			return true;
		}
		foreach (VRCExpressionsMenu.Control control in value.controls)
		{
			if (control.type != VRCExpressionsMenu.Control.ControlType.SubMenu || !control.subMenu.AnyMenu(selection, tag))
			{
				continue;
			}
			return true;
		}
		return false;
	}

	internal static VRCExpressionsMenu GetOrCreateExpressionsMenu(this VRCAvatarDescriptor asset, string cfg, bool isdic = false)
	{
		VRCExpressionsMenu vRCExpressionsMenu = asset.expressionsMenu;
		if (!vRCExpressionsMenu)
		{
			vRCExpressionsMenu = ScriptableObject.CreateInstance<VRCExpressionsMenu>();
			vRCExpressionsMenu.controls = new List<VRCExpressionsMenu.Control>();
			AssetDatabase.CreateAsset(vRCExpressionsMenu, AwakeList(cfg, asset.name + " Menu.asset"));
		}
		else if (isdic)
		{
			vRCExpressionsMenu = OrderRules(vRCExpressionsMenu, AwakeList(cfg, vRCExpressionsMenu.name + ".asset"));
		}
		asset.customExpressions = true;
		asset.expressionsMenu = vRCExpressionsMenu;
		EditorUtility.SetDirty(asset);
		return vRCExpressionsMenu;
	}

	internal static void SetExpressionsMenu(this VRCAvatarDescriptor task, VRCExpressionsMenu pred)
	{
		task.expressionsMenu = pred;
		if ((bool)pred)
		{
			task.customExpressions = true;
		}
		else if (!task.expressionParameters)
		{
			task.customExpressions = false;
		}
		EditorUtility.SetDirty(task);
	}

	internal static ValidationResult SelectError(this VRCExpressionsMenu.Control key, VRCExpressionsMenu.Control visitor)
	{
		if (key == visitor)
		{
			return true;
		}
		if (key != null && visitor != null)
		{
			if (key.type == visitor.type)
			{
				if (key.parameter.Matches(visitor.parameter))
				{
					switch (key.type)
					{
					case VRCExpressionsMenu.Control.ControlType.SubMenu:
						if (key.subMenu != visitor.subMenu)
						{
							return new ValidationResult(isparam: false, "SubMenus do not match", 3);
						}
						goto default;
					case VRCExpressionsMenu.Control.ControlType.TwoAxisPuppet:
					case VRCExpressionsMenu.Control.ControlType.FourAxisPuppet:
						if (!key.subParameters.GetRules() || !visitor.subParameters.GetRules() || key.subParameters?.Length != visitor.subParameters?.Length)
						{
							break;
						}
						if (key.subParameters != null && visitor.subParameters != null)
						{
							for (int i = 0; i < key.subParameters.Length; i++)
							{
								if (!key.subParameters[i].Matches(visitor.subParameters[i]))
								{
									return new ValidationResult(isparam: false, "SubParameters do not match", 4);
								}
							}
						}
						goto default;
					default:
						return true;
					}
					return new ValidationResult(isparam: false, "SubParameters do not match", 4);
				}
				return new ValidationResult(isparam: false, "Parameter does not match", 2);
			}
			return new ValidationResult(isparam: false, "Control types do not match", 1);
		}
		return new ValidationResult(isparam: false, "One of the controls is null");
	}

	internal static bool Matches(this VRCExpressionsMenu.Control.Parameter spec, VRCExpressionsMenu.Control.Parameter caller)
	{
		if ((spec == null) ^ (caller == null))
		{
			return false;
		}
		if (spec == null || (string.IsNullOrEmpty(spec.name) && string.IsNullOrEmpty(caller.name)))
		{
			return true;
		}
		return spec.name == caller.name;
	}

	[CompilerGenerated]
	private static T InstantiateError<T>(T def, ref _003C_003Ec__DisplayClass128_0 cfg) where T : UnityEngine.Object
	{
		if (!def)
		{
			return null;
		}
		if (!cfg.iteratorObserver.TryGetValue(def, out var value))
		{
			T val = CloneSerialized(def);
			AssetDatabase.AddObjectToAsset(val, cfg.m_PublisherObserver);
			if (cfg.configurationObserver)
			{
				Undo.RegisterCreatedObjectUndo(val, "Copy Layer");
			}
			val.hideFlags = def.hideFlags;
			cfg.iteratorObserver.Add(def, val);
			cfg._ProcObserver.Add(val, def);
			return val;
		}
		return (T)value;
	}

	[CompilerGenerated]
	private static T AwakeError<T>(T setup, ref _003C_003Ec__DisplayClass128_0 counter) where T : Motion
	{
		if (setup is UnityEditor.Animations.BlendTree blendTree && AssetDatabase.LoadMainAssetAtPath(AssetDatabase.GetAssetPath(blendTree)) != blendTree)
		{
			UnityEditor.Animations.BlendTree blendTree2 = InstantiateError(blendTree, ref counter);
			ChildMotion[] children = blendTree2.children;
			for (int i = 0; i < blendTree2.children.Length; i++)
			{
				children[i].motion = AwakeError(children[i].motion, ref counter);
			}
			blendTree2.children = children;
			EditorUtility.SetDirty(blendTree2);
			setup = blendTree2 as T;
		}
		return setup;
	}

	[CompilerGenerated]
	private static T[] ResetError<T>(T[] value, ref _003C_003Ec__DisplayClass128_0 reg) where T : UnityEngine.Object
	{
		T[] array = new T[value.Length];
		for (int i = 0; i < value.Length; i++)
		{
			array[i] = InstantiateError(value[i], ref reg);
		}
		return array;
	}

	[CompilerGenerated]
	private static T[] FlushError<T>(T[] v, ref _003C_003Ec__DisplayClass128_0 cont) where T : AnimatorTransitionBase
	{
		T[] array = ResetError(v, ref cont);
		T[] array2 = array;
		foreach (T val in array2)
		{
			val.destinationState = InstantiateError(val.destinationState, ref cont);
			val.destinationStateMachine = InstantiateError(val.destinationStateMachine, ref cont);
		}
		return array;
	}

	[CompilerGenerated]
	private static AnimatorStateMachine ConnectError(AnimatorStateMachine key, ref _003C_003Ec__DisplayClass128_0 connection)
	{
		AnimatorStateMachine animatorStateMachine = InstantiateError(key, ref connection);
		if ((bool)animatorStateMachine)
		{
			if (animatorStateMachine.name == connection.m_WrapperServer.name)
			{
				animatorStateMachine.name = connection.annotationServer.name;
			}
			animatorStateMachine.behaviours = ResetError(key.behaviours, ref connection);
			ChildAnimatorStateMachine[] stateMachines = key.stateMachines;
			for (int i = 0; i < stateMachines.Length; i++)
			{
				stateMachines[i].stateMachine = ConnectError(key.stateMachines[i].stateMachine, ref connection);
			}
			animatorStateMachine.stateMachines = stateMachines;
			return animatorStateMachine;
		}
		return null;
	}

	[CompilerGenerated]
	private static void CalculateError(AnimatorStateMachine ident, ref _003C_003Ec__DisplayClass128_0 token)
	{
		AnimatorStateMachine animatorStateMachine = (AnimatorStateMachine)token._ProcObserver[ident];
		ChildAnimatorState[] states = animatorStateMachine.states;
		for (int i = 0; i < states.Length; i++)
		{
			AnimatorState animatorState = InstantiateError(animatorStateMachine.states[i].state, ref token);
			if ((bool)animatorState)
			{
				states[i].state = animatorState;
				animatorState.behaviours = ResetError(animatorState.behaviours, ref token);
				if (animatorState.motion is UnityEditor.Animations.BlendTree blendTree && AssetDatabase.LoadMainAssetAtPath(AssetDatabase.GetAssetPath(blendTree)) != blendTree)
				{
					animatorState.motion = AwakeError(blendTree, ref token);
				}
			}
		}
		ident.states = states;
		ChildAnimatorStateMachine[] stateMachines = ident.stateMachines;
		foreach (ChildAnimatorStateMachine childAnimatorStateMachine in stateMachines)
		{
			CalculateError(childAnimatorStateMachine.stateMachine, ref token);
		}
	}

	[CompilerGenerated]
	private static void TestError(AnimatorStateMachine item, ref _003C_003Ec__DisplayClass128_0 reg)
	{
		item.entryTransitions = FlushError(((AnimatorStateMachine)reg._ProcObserver[item]).entryTransitions, ref reg);
		item.anyStateTransitions = FlushError(((AnimatorStateMachine)reg._ProcObserver[item]).anyStateTransitions, ref reg);
		ChildAnimatorState[] states = item.states;
		for (int i = 0; i < states.Length; i++)
		{
			ChildAnimatorState childAnimatorState = states[i];
			childAnimatorState.state.transitions = FlushError(((AnimatorState)reg._ProcObserver[childAnimatorState.state]).transitions, ref reg);
		}
		ChildAnimatorStateMachine[] stateMachines = item.stateMachines;
		for (int i = 0; i < stateMachines.Length; i++)
		{
			ChildAnimatorStateMachine childAnimatorStateMachine = stateMachines[i];
			item.SetStateMachineTransitions(childAnimatorStateMachine.stateMachine, FlushError(item.GetStateMachineTransitions(childAnimatorStateMachine.stateMachine), ref reg));
		}
		stateMachines = item.stateMachines;
		foreach (ChildAnimatorStateMachine childAnimatorStateMachine2 in stateMachines)
		{
			TestError(childAnimatorStateMachine2.stateMachine, ref reg);
		}
		item.defaultState = InstantiateError(((AnimatorStateMachine)reg._ProcObserver[item]).defaultState, ref reg);
	}

	[CompilerGenerated]
	internal static bool TryRecordPrefabModifications(UnityEngine.Object v)
	{
		if (PrefabUtility.GetPrefabAssetType(v) != PrefabAssetType.NotAPrefab)
		{
			PrefabUtility.RecordPrefabInstancePropertyModifications(v);
			return true;
		}
		return false;
	}

	[CompilerGenerated]
	private static bool TryAssignLayerController(VRCAvatarDescriptor.CustomAnimLayer[] def, ref _003C_003Ec__DisplayClass446_0 map)
	{
		int num = 0;
		while (true)
		{
			if (num < def.Length)
			{
				if (def[num].type == map._PrinterServer)
				{
					break;
				}
				num++;
				continue;
			}
			return false;
		}
		if ((bool)map._WriterServer)
		{
			map._ParamsServer.customizeAnimationLayers = true;
		}
		def[num].isDefault = !map._WriterServer;
		def[num].animatorController = map._WriterServer;
		EditorUtility.SetDirty(map._ParamsServer);
		return true;
	}
}
