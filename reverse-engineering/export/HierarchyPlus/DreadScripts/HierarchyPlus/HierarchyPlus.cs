using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEngine;

namespace DreadScripts.HierarchyPlus;

public class HierarchyPlus : EditorWindow
{
	internal enum CustomLogType
	{
		Regular,
		Warning,
		Error
	}

	internal sealed class IndentScope : IDisposable
	{
		internal IndentScope()
		{
			GUILayout.BeginHorizontal();
			GUILayout.Space(15f);
			GUILayout.BeginVertical();
		}

		public void Dispose()
		{
			GUILayout.EndVertical();
			GUILayout.Space(15f);
			GUILayout.EndHorizontal();
		}
	}

	internal sealed class ColoredScope : IDisposable
	{
		internal enum ColoringType
		{
			BG = 1,
			FG = 2,
			General = 4,
			All = 7
		}

		private readonly Color[] ogColors = new Color[3];

		private readonly ColoringType coloringType;

		private bool changedAnyColor;

		private void MemorizeColor()
		{
			changedAnyColor = true;
			ogColors[0] = GUI.backgroundColor;
			ogColors[1] = GUI.contentColor;
			ogColors[2] = GUI.color;
		}

		private void SetColors(Color value)
		{
			MemorizeColor();
			if (coloringType.HasFlag(ColoringType.BG))
			{
				GUI.backgroundColor = value;
			}
			if (coloringType.HasFlag(ColoringType.FG))
			{
				GUI.contentColor = value;
			}
			if (coloringType.HasFlag(ColoringType.General))
			{
				GUI.color = value;
			}
		}

		internal ColoredScope(ColoringType def, Color counter)
		{
			coloringType = def;
			SetColors(counter);
		}

		internal ColoredScope(ColoringType i, bool createpred, Color rule)
		{
			coloringType = i;
			if (createpred)
			{
				SetColors(rule);
			}
		}

		internal ColoredScope(ColoringType var1, bool excludeb, Color proc, Color reg2)
		{
			coloringType = var1;
			SetColors(excludeb ? proc : reg2);
		}

		internal ColoredScope(ColoringType item, int visLow, params Color[] colors)
		{
			coloringType = item;
			if (visLow >= 0)
			{
				MemorizeColor();
				SetColors(colors[visLow]);
			}
		}

		public void Dispose()
		{
			if (changedAnyColor)
			{
				if (coloringType.HasFlag(ColoringType.BG))
				{
					GUI.backgroundColor = ogColors[0];
				}
				if (coloringType.HasFlag(ColoringType.FG))
				{
					GUI.contentColor = ogColors[1];
				}
				if (coloringType.HasFlag(ColoringType.General))
				{
					GUI.color = ogColors[2];
				}
			}
		}
	}

	[StructLayout(LayoutKind.Auto)]
	[CompilerGenerated]
	private struct _003C_003Ec__DisplayClass27_0
	{
		public float rule;

		public Rect _Property;
	}

	private static readonly Dictionary<Type, GUIContent> iconCache = new Dictionary<Type, GUIContent>();

	private static readonly Dictionary<string, GUIContent> customIconCache = new Dictionary<string, GUIContent>();

	private static readonly Texture2D[] defaultTextures = new Texture2D[3];

	private static MethodInfo GetGameObjectIconMethod;

	private static GUIContent gameObjectContent;

	private static GUIContent missingScriptContent;

	private static GUIContent defaultContent;

	private static string iconFolderPath;

	private static Vector2 scroll;

	private static bool colorsFoldout;

	private static bool mainColorsFoldout;

	private static bool miscColorsFolddout;

	private static bool iconsFoldout;

	private static bool coloredItemsFoldout;

	private static bool hiddenIconsFoldout;

	private static bool rowShadingFolout;

	private static ColoredScope colorScope;

	private static ColoredScope colorScope2;

	private static ColoredScope colorScope3;

	private static Texture2D _temporaryTexture;

	internal static Color pastelBlueColor = new Color(0.5f, 0.8f, 1f);

	internal static Color pastelGreenColor = new Color(0.56f, 0.94f, 0.47f);

	internal static Color pastelRedColor = new Color(1f, 0.25f, 0.25f);

	internal static Color pastelYellowColor = new Color(0.99f, 0.95f, 0f, 6f);

	internal static Color linkColor = new Color(0.3f, 0.7f, 1f);

	[MenuItem("DreadTools/HierarchyPlus", false, 366)]
	private static void OpenSettings()
	{
		EditorWindow.GetWindow<HierarchyPlus>("HierarchyPlus Settings");
	}

	private void OnGUI()
	{
		EditorGUI.BeginChangeCheck();
		scroll = EditorGUILayout.BeginScrollView(scroll);
		using (new GUILayout.VerticalScope(EditorStyles.helpBox))
		{
			using (new IndentScope())
			{
				using (new GUILayout.HorizontalScope())
				{
					SavedSettings.GetSettings().enabled.DrawField("HierarchyPlus Enabled", null);
					GUILayout.FlexibleSpace();
					GUILayout.Button(new GUIContent("Refresh Icons", "Use this to update the icons in the hierarchy window."), GUI.skin.button, GUILayout.ExpandWidth(expand: false));
					InitializeAll();
					MakeRectLinkCursor();
				}
				using (new GUILayout.VerticalScope(EditorStyles.helpBox))
				{
					using (new GUILayout.HorizontalScope())
					{
						Foldout("Colors", ref colorsFoldout);
						GUILayout.FlexibleSpace();
						SavedSettings.GetSettings().colorsEnabled.DrawToggle("Enabled", "Disabled", null, Color.green, Color.red);
						MakeRectLinkCursor();
					}
					if (colorsFoldout)
					{
						using (new IndentScope())
						{
							using (new EditorGUI.DisabledScope(!SavedSettings.GetSettings().GetColorsEnabled()))
							{
								using (new GUILayout.VerticalScope(EditorStyles.helpBox))
								{
									if (Foldout("Main", ref mainColorsFoldout))
									{
										using (new IndentScope())
										{
											DrawColorSetting("Active Icon Tint", SavedSettings.GetSettings().iconTintColor);
											DrawColorSetting("Inactive Icon Tint", SavedSettings.GetSettings().iconFadedTintColor);
											DrawColorSetting("Guide Lines", SavedSettings.GetSettings().guideLinesColor, SavedSettings.GetSettings().guideLinesEnabled);
										}
									}
								}
								using (new GUILayout.VerticalScope(EditorStyles.helpBox))
								{
									Foldout("Row Coloring", ref rowShadingFolout);
									if (rowShadingFolout)
									{
										using (new IndentScope())
										{
											DrawColorSetting("Odd Color", SavedSettings.GetSettings().rowOddColor, SavedSettings.GetSettings().rowColoringOddEnabled);
											DrawColorSetting("Even Color", SavedSettings.GetSettings().rowEvenColor, SavedSettings.GetSettings().rowColoringEvenEnabled);
										}
									}
								}
								using (new GUILayout.VerticalScope(EditorStyles.helpBox))
								{
									Foldout("Misc", ref miscColorsFolddout);
									if (miscColorsFolddout)
									{
										using (new IndentScope())
										{
											DrawColorSetting("Misc 1", SavedSettings.GetSettings().colorOne, SavedSettings.GetSettings().colorOneEnabled);
											DrawColorSetting("Misc 2", SavedSettings.GetSettings().colorTwo, SavedSettings.GetSettings().colorTwoEnabled);
											DrawColorSetting("Misc 3", SavedSettings.GetSettings().colorThree, SavedSettings.GetSettings().colorThreeEnabled);
										}
									}
								}
							}
						}
					}
				}
				using (new GUILayout.VerticalScope(EditorStyles.helpBox))
				{
					using (new GUILayout.HorizontalScope())
					{
						Foldout("Components", ref iconsFoldout);
						GUILayout.FlexibleSpace();
						SavedSettings.GetSettings().iconsEnabled.DrawToggle("Enabled", "Disabled", null, Color.green, Color.red);
						MakeRectLinkCursor();
					}
					using (new IndentScope())
					{
						using (new EditorGUI.DisabledScope(!SavedSettings.GetSettings().GetIconsEnabled()))
						{
							if (iconsFoldout)
							{
								using (new GUILayout.VerticalScope(EditorStyles.helpBox))
								{
									EditorGUIUtility.labelWidth = 200f;
									SavedSettings.GetSettings().enableContextClick.DrawField("Enable Context Click", null);
									SavedSettings.GetSettings().showGameObjectIcon.DrawField("Show GameObject Icon", null);
									using (new EditorGUI.DisabledScope(!SavedSettings.GetSettings().showGameObjectIcon))
									{
										SavedSettings.GetSettings().useCustomGameObjectIcon.DrawField("Use Custom GameObject Icon", null);
									}
									SavedSettings.GetSettings().showTransformIcon.DrawField("Show Transform Icon", null);
									SavedSettings.GetSettings().showNonBehaviourIcons.DrawField("Show Non-Toggleable Icons", null);
									SavedSettings.GetSettings().linkCursorOnHover.DrawField("Link Cursor On Hover", null);
									using (new GUILayout.VerticalScope(EditorStyles.helpBox))
									{
										Foldout(new GUIContent("Hidden Types", "Hover over an icon to see its type name.\nWrite the type name here to hide the icon from the hierarchy view."), ref hiddenIconsFoldout);
										if (hiddenIconsFoldout)
										{
											using (new IndentScope())
											{
												for (int i = 0; i < SavedSettings.GetSettings().hiddenIconTypes.Length; i++)
												{
													using (new EditorGUILayout.HorizontalScope())
													{
														SavedSettings.GetSettings().hiddenIconTypes[i].DrawField(GUIContent.none, null);
														if (GUILayout.Button("X", EditorStyles.boldLabel, GUILayout.ExpandWidth(expand: false)))
														{
															SavedSettings.SavedString[] array = SavedSettings.GetSettings().hiddenIconTypes;
															ArrayUtility.RemoveAt(ref array, i);
															SavedSettings.GetSettings().hiddenIconTypes = array;
															SavedSettings.Save();
															i--;
														}
														MakeRectLinkCursor();
													}
												}
												if (GUILayout.Button("+", EditorStyles.toolbarButton))
												{
													SavedSettings.SavedString[] array2 = SavedSettings.GetSettings().hiddenIconTypes;
													ArrayUtility.Add(ref array2, new SavedSettings.SavedString());
													SavedSettings.GetSettings().hiddenIconTypes = array2;
													SavedSettings.Save();
												}
												MakeRectLinkCursor();
											}
										}
									}
									EditorGUIUtility.labelWidth = 0f;
								}
							}
						}
					}
				}
			}
		}
		EditorGUILayout.EndScrollView();
		using (new GUILayout.HorizontalScope())
		{
			GUILayout.FlexibleSpace();
			w_Credit();
		}
		if (EditorGUI.EndChangeCheck())
		{
			EditorApplication.RepaintHierarchyWindow();
		}
	}

	private static void w_Credit()
	{
		using (new ColoredScope(ColoredScope.ColoringType.BG, Color.clear))
		{
			if (GUILayout.Button(new GUIContent("Made By @Dreadrith ♡", "https://dreadrith.com/links"), StylesContainer.GetStyles().faintLinkLabel))
			{
				Application.OpenURL("https://dreadrith.com/links");
			}
			w_UnderlineLastRectOnHover();
		}
	}

	internal static void w_UnderlineLastRectOnHover(Color? asset = null)
	{
		if (!asset.HasValue)
		{
			asset = new Color(0.3f, 0.7f, 1f);
		}
		if (Event.current.type == EventType.Repaint)
		{
			Rect lastRect = GUILayoutUtility.GetLastRect();
			Vector2 mousePosition = Event.current.mousePosition;
			if (lastRect.Contains(mousePosition))
			{
				EditorGUI.DrawRect(new Rect(lastRect.x, lastRect.yMax - 1f, lastRect.width, 1f), asset.Value);
			}
			EditorGUIUtility.AddCursorRect(lastRect, MouseCursor.Link);
		}
	}

	private static void OnHierarchyItemGUI(int offset_reference, Rect visitor)
	{
		DisposeOfColorScopes();
		if (SavedSettings.GetSettings().GetColorsEnabled())
		{
			colorScope = new ColoredScope(ColoredScope.ColoringType.General, SavedSettings.GetSettings().colorOneEnabled, SavedSettings.GetSettings().colorOne);
			colorScope2 = new ColoredScope(ColoredScope.ColoringType.FG, SavedSettings.GetSettings().colorTwoEnabled, SavedSettings.GetSettings().colorTwo);
			colorScope3 = new ColoredScope(ColoredScope.ColoringType.BG, SavedSettings.GetSettings().colorThreeEnabled, SavedSettings.GetSettings().colorThree);
		}
		bool flag = SavedSettings.GetSettings().GetColorsEnabled() && ((bool)SavedSettings.GetSettings().guideLinesEnabled || SavedSettings.GetSettings().GetRowColoringEnabled());
		bool iconsEnabled = SavedSettings.GetSettings().GetIconsEnabled();
		if ((!flag && !iconsEnabled) || !(EditorUtility.InstanceIDToObject(offset_reference) is GameObject gameObject))
		{
			return;
		}
		if (flag)
		{
			Transform transform = gameObject.transform;
			Transform parent = transform.parent;
			bool flag2 = parent;
			bool flag3 = flag2 && transform.GetSiblingIndex() == parent.childCount - 1;
			bool flag4 = transform.childCount > 0;
			List<bool> list = new List<bool>();
			int num = 0;
			if (!SavedSettings.GetSettings().guideLinesEnabled)
			{
				while ((bool)parent)
				{
					num++;
					transform = parent;
					parent = parent.parent;
				}
			}
			else
			{
				while ((bool)parent)
				{
					list.Insert(0, transform.GetSiblingIndex() != parent.childCount - 1);
					num++;
					transform = parent;
					parent = parent.parent;
				}
			}
			int num2 = (flag4 ? 14 : 2);
			int num3 = 14 * num + 34;
			Rect source = new Rect(visitor.x - (float)num3, visitor.y, num3 - num2, visitor.height);
			if (SavedSettings.GetSettings().GetRowColoringEnabled() && Event.current.type == EventType.Repaint)
			{
				Rect rect = new Rect(source);
				rect.width += visitor.width + (float)num2 + 12f;
				rect.x += 5f;
				if (rect.y % 32f <= 15f)
				{
					if ((bool)SavedSettings.GetSettings().rowColoringEvenEnabled)
					{
						EditorGUI.DrawRect(rect, SavedSettings.GetSettings().rowEvenColor);
					}
				}
				else if ((bool)SavedSettings.GetSettings().rowColoringOddEnabled)
				{
					EditorGUI.DrawRect(rect, SavedSettings.GetSettings().rowOddColor);
				}
			}
			if (flag2 && (bool)SavedSettings.GetSettings().guideLinesEnabled)
			{
				int num4 = (flag4 ? 0 : 12);
				Handles.color = SavedSettings.GetSettings().guideLinesColor;
				GUI.BeginClip(source);
				float num5 = num3 - num2;
				Vector3 setup = new Vector3(num5, visitor.height / 2f);
				Vector3 vector = new Vector3(num5 - (float)num4 - 8f, visitor.height / 2f);
				Line(setup, vector);
				if (flag3)
				{
					Vector3 counter = new Vector3(num5 - (float)num4 - 8f, 0f);
					Line(vector, counter);
				}
				for (int i = 0; i < list.Count; i++)
				{
					if (list[i])
					{
						float x = source.x + (float)(14 * i);
						Vector3 setup2 = new Vector3(x, 0f);
						Vector3 counter2 = new Vector3(x, visitor.height);
						Line(setup2, counter2);
					}
				}
				GUI.EndClip();
			}
		}
		if (!SavedSettings.GetSettings().GetIconsEnabled())
		{
			return;
		}
		_003C_003Ec__DisplayClass27_0 value = default(_003C_003Ec__DisplayClass27_0);
		value._Property = visitor;
		value._Property.x = visitor.xMax - 32f;
		value._Property.width = 18f;
		value.rule = visitor.width - 32f - (float)gameObject.name.Length * 6.1f;
		if ((bool)SavedSettings.GetSettings().showGameObjectIcon && CanDrawIcon(ref value))
		{
			value._Property = DrawIconToggle(value._Property, gameObject);
		}
		bool flag5 = true;
		Component[] components = gameObject.GetComponents<Component>();
		foreach (Component _Mapping in components)
		{
			if (_Mapping != null)
			{
				if (!flag5 && !SavedSettings.GetSettings().showNonBehaviourIcons && !(_Mapping is Behaviour) && !(_Mapping is Renderer) && !(_Mapping is Collider))
				{
					continue;
				}
				if (flag5)
				{
					flag5 = false;
					if (!SavedSettings.GetSettings().showTransformIcon)
					{
						continue;
					}
				}
				if (!flag5 && SavedSettings.GetSettings().hiddenIconTypes.Any((SavedSettings.SavedString ss) => ss.GetValue() == _Mapping.GetType().Name))
				{
					continue;
				}
			}
			if (CanDrawIcon(ref value))
			{
				Rect rect2 = value._Property;
				value._Property = DrawIconToggle(value._Property, _Mapping);
				Event current = Event.current;
				if ((bool)SavedSettings.GetSettings().enableContextClick && current.type == EventType.MouseDown && current.button == 1 && rect2.Contains(current.mousePosition))
				{
					typeof(EditorUtility).GetMethod("DisplayObjectContextMenu", BindingFlags.Static | BindingFlags.NonPublic, null, new Type[3]
					{
						typeof(Rect),
						typeof(UnityEngine.Object[]),
						typeof(int)
					}, null).Invoke(null, new object[3]
					{
						rect2,
						new UnityEngine.Object[1] { (_Mapping == null) ? (_Mapping as MonoBehaviour) : _Mapping },
						0
					});
					current.Use();
				}
			}
		}
	}

	private static void DisposeOfColorScopes()
	{
		colorScope3?.Dispose();
		colorScope2?.Dispose();
		colorScope?.Dispose();
	}

	internal static void MakeRectLinkCursor(Rect asset = default(Rect))
	{
		if (Event.current.type == EventType.Repaint)
		{
			if (asset == default(Rect))
			{
				asset = GUILayoutUtility.GetLastRect();
			}
			EditorGUIUtility.AddCursorRect(asset, MouseCursor.Link);
		}
	}

	private static bool Foldout(GUIContent item, ref bool cfg)
	{
		return cfg = EditorGUILayout.Foldout(cfg, item);
	}

	private static bool Foldout(string asset, ref bool cont)
	{
		return cont = EditorGUILayout.Foldout(cont, asset);
	}

	private static void DrawColorSetting(string var1, SavedSettings.SavedColor cfg, SavedSettings.SavedBool temp = null)
	{
		using (new GUILayout.HorizontalScope())
		{
			if (temp != null)
			{
				GUIContent def = (temp ? new GUIContent("", "Enabled") : new GUIContent("", "Disabled"));
				temp.DrawToggle(def, null, EditorStyles.radioButton, linkColor, pastelRedColor, GUILayout.Width(18f), GUILayout.Height(18f));
				EditorGUIUtility.AddCursorRect(GUILayoutUtility.GetLastRect(), MouseCursor.Link);
			}
			else
			{
				using (new EditorGUI.DisabledScope(disabled: true))
				{
					GUILayout.Toggle(true, " ", EditorStyles.radioButton, GUILayout.Width(18f), GUILayout.Height(18f));
				}
			}
			EditorGUILayout.PrefixLabel(var1);
			cfg.DrawField(GUIContent.none, true);
		}
	}

	private static Rect DrawIconToggle(Rect task, GameObject cont)
	{
		if (LeftClicked(task))
		{
			Undo.RecordObject(cont, "[H+] Toggle GameObject");
			cont.SetActive(!cont.activeSelf);
			EditorUtility.SetDirty(cont);
		}
		return DrawIcon(task, cont, !cont.activeSelf);
	}

	private static Rect DrawIconToggle(Rect init, Component map)
	{
		bool excluderole = false;
		if (map is Behaviour behaviour)
		{
			excluderole = !behaviour.enabled;
			if (LeftClicked(init))
			{
				Undo.RecordObject(map, "[H+] Toggle Behaviour");
				behaviour.enabled = !behaviour.enabled;
				EditorUtility.SetDirty(map);
			}
		}
		else if (map is Renderer renderer)
		{
			excluderole = !renderer.enabled;
			if (LeftClicked(init))
			{
				Undo.RecordObject(map, "[H+] Toggle Renderer");
				renderer.enabled = !renderer.enabled;
				EditorUtility.SetDirty(map);
			}
		}
		else if (map is Collider collider)
		{
			excluderole = !collider.enabled;
			if (LeftClicked(init))
			{
				Undo.RecordObject(map, "[H+] Toggle Collider");
				collider.enabled = !collider.enabled;
				EditorUtility.SetDirty(map);
			}
		}
		return DrawIcon(init, map, excluderole);
	}

	private static Rect DrawIcon(Rect setup, Component connection, bool excluderole)
	{
		return DrawIcon(GetIcon(connection), setup, excluderole);
	}

	private static Rect DrawIcon(Rect setup, GameObject b, bool isstate)
	{
		GUIContent gUIContent = gameObjectContent;
		if ((bool)SavedSettings.GetSettings().useCustomGameObjectIcon && GetGameObjectIconMethod != null)
		{
			Texture2D texture2D = GetGameObjectIconMethod.Invoke(null, new object[1] { b }) as Texture2D;
			if (texture2D != null)
			{
				gUIContent = new GUIContent(gUIContent)
				{
					image = texture2D
				};
			}
		}
		return DrawIcon(gUIContent, setup, isstate);
	}

	private static Rect DrawIcon(GUIContent value, Rect map, bool isconsumer)
	{
		using (new ColoredScope(ColoredScope.ColoringType.All, isconsumer, SavedSettings.GetSettings().iconFadedTintColor, SavedSettings.GetSettings().iconTintColor))
		{
			GUI.Label(map, value);
			if ((bool)SavedSettings.GetSettings().linkCursorOnHover)
			{
				MakeRectLinkCursor(map);
			}
		}
		map.x -= 18f;
		return map;
	}

	private static GUIContent GetIcon(Component config)
	{
		if (config == null)
		{
			return missingScriptContent;
		}
		Type type = config.GetType();
		if (!customIconCache.TryGetValue(type.Name, out var value))
		{
			if (iconCache.TryGetValue(type, out value))
			{
				return value;
			}
			Texture2D _Map = AssetPreview.GetMiniThumbnail(config);
			if ((bool)_Map && !defaultTextures.Any((Texture2D t) => _Map == t))
			{
				value = new GUIContent(_Map, type.Name);
				iconCache.Add(type, value);
				return value;
			}
			defaultContent.tooltip = type.Name;
			return defaultContent;
		}
		return value;
	}

	internal static Texture2D GenerateColorTexture(float key, float token, float c, float task2 = 1f)
	{
		if (key > 1f)
		{
			key /= 255f;
		}
		if (token > 1f)
		{
			token /= 255f;
		}
		if (!(c <= 1f))
		{
			c /= 255f;
		}
		if (!(task2 <= 1f))
		{
			task2 /= 255f;
		}
		return GenerateColorTexture(new Color(key, token, c, task2));
	}

	internal static Texture2D GenerateColorTexture(Color spec)
	{
		if (_temporaryTexture == null)
		{
			_temporaryTexture = new Texture2D(1, 1);
			_temporaryTexture.anisoLevel = 0;
			_temporaryTexture.filterMode = FilterMode.Point;
		}
		_temporaryTexture.SetPixel(0, 0, spec);
		_temporaryTexture.Apply();
		return _temporaryTexture;
	}

	private static int GetDepth(GameObject config)
	{
		return GetDepth(config.transform);
	}

	private static int GetDepth(Transform var1)
	{
		int num = 0;
		while (var1.parent != null)
		{
			num++;
			var1 = var1.parent;
		}
		return num;
	}

	private static bool LeftClicked(Rect setup)
	{
		Event current = Event.current;
		int num;
		if (current.type == EventType.MouseDown && current.button == 0)
		{
			num = (setup.Contains(current.mousePosition) ? 1 : 0);
			if (num != 0)
			{
				current.Use();
			}
		}
		else
		{
			num = 0;
		}
		return (byte)num != 0;
	}

	private static bool RightClicked(Rect info)
	{
		Event current = Event.current;
		int num;
		if (current.type == EventType.MouseDown && current.button == 1)
		{
			num = (info.Contains(current.mousePosition) ? 1 : 0);
			if (num != 0)
			{
				current.Use();
			}
		}
		else
		{
			num = 0;
		}
		return (byte)num != 0;
	}

	[InitializeOnLoadMethod]
	private static void InitializeGUI()
	{
		InitializeAll();
		EditorApplication.hierarchyWindowItemOnGUI = (EditorApplication.HierarchyWindowItemCallback)Delegate.Remove(EditorApplication.hierarchyWindowItemOnGUI, new EditorApplication.HierarchyWindowItemCallback(OnHierarchyItemGUI));
		EditorApplication.hierarchyWindowItemOnGUI = (EditorApplication.HierarchyWindowItemCallback)Delegate.Combine(new EditorApplication.HierarchyWindowItemCallback(OnHierarchyItemGUI), EditorApplication.hierarchyWindowItemOnGUI);
	}

	private static void InitializeAll()
	{
		iconCache.Clear();
		InitializeIconFolderPath();
		InitializeCustomIcons();
		InitializeSpecialIcons();
	}

	private static void InitializeIconFolderPath()
	{
		iconFolderPath = string.Empty;
		UnityEditor.PackageManager.PackageInfo packageInfo = UnityEditor.PackageManager.PackageInfo.FindForAssembly(Assembly.GetExecutingAssembly());
		if (packageInfo == null)
		{
			CustomLog("Couldn't get package info for HierarchyPlus. Custom Icons are disabled. Is the script in Packages?", CustomLogType.Warning);
			return;
		}
		iconFolderPath = packageInfo.assetPath + "/CustomIcons";
		if (!AssetDatabase.IsValidFolder(iconFolderPath))
		{
			CustomLog("Custom Icon folder couldn't be found in " + iconFolderPath + ". Custom Icons are disabled.");
			iconFolderPath = string.Empty;
		}
	}

	private static void InitializeSpecialIcons()
	{
		GetGameObjectIconMethod = typeof(EditorGUIUtility).GetMethod("GetIconForObject", BindingFlags.Static | BindingFlags.NonPublic);
		defaultTextures[0] = EditorGUIUtility.IconContent("cs Script Icon")?.image as Texture2D;
		defaultTextures[1] = EditorGUIUtility.IconContent("d_cs Script Icon")?.image as Texture2D;
		defaultTextures[2] = EditorGUIUtility.IconContent("dll Script Icon")?.image as Texture2D;
		if (!customIconCache.TryGetValue("GameObject", out gameObjectContent))
		{
			gameObjectContent = new GUIContent(AssetPreview.GetMiniTypeThumbnail(typeof(GameObject)));
		}
		gameObjectContent.tooltip = "GameObject";
		if (!customIconCache.TryGetValue("Default", out defaultContent))
		{
			defaultContent = new GUIContent(AssetPreview.GetMiniTypeThumbnail(typeof(MonoScript)));
		}
		string tooltip = "Missing Script";
		if (customIconCache.ContainsKey("Missing"))
		{
			missingScriptContent = new GUIContent(customIconCache["Missing"])
			{
				tooltip = tooltip
			};
		}
		else
		{
			missingScriptContent = new GUIContent(defaultContent)
			{
				tooltip = tooltip
			};
		}
	}

	private static void InitializeCustomIcons()
	{
		customIconCache.Clear();
		if (string.IsNullOrWhiteSpace(iconFolderPath))
		{
			return;
		}
		foreach (string item in from p in Directory.GetFiles(iconFolderPath)
			where !p.EndsWith(".meta")
			select p)
		{
			if (AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(item) is Texture2D texture2D)
			{
				customIconCache.Add(texture2D.name, new GUIContent(texture2D, texture2D.name));
			}
		}
	}

	internal static bool CustomLog(string def, CustomLogType pred = CustomLogType.Regular, bool isres = true)
	{
		if (isres)
		{
			string message = "<color=#" + ColorUtility.ToHtmlStringRGB(pred switch
			{
				CustomLogType.Warning => pastelYellowColor,
				CustomLogType.Regular => pastelGreenColor,
				_ => pastelRedColor,
			}) + ">[HierarchyPlus]</color> " + def.Replace("\\n", "\n");
			switch (pred)
			{
			case CustomLogType.Regular:
				Debug.Log(message);
				break;
			case CustomLogType.Warning:
				Debug.LogWarning(message);
				break;
			case CustomLogType.Error:
				Debug.LogError(message);
				break;
			}
		}
		return isres;
	}

	[CompilerGenerated]
	internal static void Line(Vector3 setup, Vector3 counter)
	{
		Handles.DrawAAPolyLine(1f, 2, setup, counter);
	}

	[CompilerGenerated]
	private static bool CanDrawIcon(ref _003C_003Ec__DisplayClass27_0 value)
	{
		bool flag = value.rule < 36f;
		bool result;
		if ((result = value.rule > 18f) && flag)
		{
			GUI.Label(value._Property, "...", EditorStyles.centeredGreyMiniLabel);
			value.rule -= 18f;
			return false;
		}
		value.rule -= 18f;
		return result;
	}
}
