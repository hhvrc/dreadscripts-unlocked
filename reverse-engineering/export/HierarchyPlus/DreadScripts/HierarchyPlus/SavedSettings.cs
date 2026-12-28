using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace DreadScripts.HierarchyPlus;

[Serializable]
internal class SavedSettings
{
	internal class SaveOnChange : IDisposable
	{
		private readonly Action OnChange;

		private readonly bool wasPaused;

		private readonly EditorGUI.ChangeCheckScope changeScope;

		[SpecialName]
		internal bool GetChanged()
		{
			return changeScope.changed;
		}

		public SaveOnChange(Action reference = null)
		{
			OnChange = reference;
			wasPaused = GetSavePaused();
			SetSavePaused(loadinfo: true);
			changeScope = new EditorGUI.ChangeCheckScope();
		}

		public void Dispose()
		{
			bool changed = changeScope.changed;
			changeScope.Dispose();
			if (changed)
			{
				OnChange?.Invoke();
				Save();
			}
			SetSavePaused(wasPaused);
		}

		public static implicit operator bool(SaveOnChange spec)
		{
			return spec.changeScope.changed;
		}
	}

	internal class SavePauseScope : IDisposable
	{
		private readonly bool wasPaused;

		public SavePauseScope()
		{
			wasPaused = GetSavePaused();
			SetSavePaused(loadinfo: true);
		}

		public void Dispose()
		{
			SetSavePaused(wasPaused);
		}
	}

	[Serializable]
	internal class NameMatchGroup
	{
		[SerializeField]
		internal SavedObject icon = new SavedObject(typeof(Texture2D));

		[SerializeField]
		internal SavedString groupName = new SavedString();

		[SerializeField]
		internal SavedString[] matchNames = Array.Empty<SavedString>();

		[SerializeField]
		internal SavedColor color = new SavedColor(Color.black);

		[SerializeField]
		internal SavedBool useColor = new SavedBool(isparam: false);

		[SerializeField]
		internal SavedBool caseSensitive = new SavedBool(isparam: false);

		internal bool MatchesName(string first)
		{
			StringComparison watcher = (caseSensitive ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase);
			return matchNames.Any((SavedString m) => m.GetValue().Equals(first, watcher));
		}
	}

	[Serializable]
	internal class SavedBool : SavedValue
	{
		[SerializeField]
		private bool _value;

		internal readonly Action OnChanged;

		[SpecialName]
		internal bool GetValue()
		{
			return _value;
		}

		[SpecialName]
		internal void SetValue(bool islast)
		{
			if (_value != islast)
			{
				_value = islast;
				OnChanged?.Invoke();
				Save();
			}
		}

		internal SavedBool(bool isparam, Action col = null)
		{
			defaultValue = isparam;
			_value = isparam;
			OnChanged = col;
		}

		internal void Toggle()
		{
			SetValue(!_value);
		}

		internal void DrawField(string setup, GUIStyle pol = null, params GUILayoutOption[] options)
		{
			DrawField(new GUIContent(setup), pol, options);
		}

		internal void DrawField(GUIContent param, GUIStyle result = null, params GUILayoutOption[] options)
		{
			if (result != null)
			{
				SetValue(EditorGUILayout.Toggle(param, GetValue(), result, options));
			}
			else
			{
				SetValue(EditorGUILayout.Toggle(param, GetValue(), options));
			}
		}

		internal void DrawToggle(string key, string pol = null, GUIStyle pool = null, Color? attr2 = null, Color? def3 = null, params GUILayoutOption[] options)
		{
			DrawToggle(string.IsNullOrEmpty(key) ? GUIContent.none : new GUIContent(key), string.IsNullOrEmpty(pol) ? GUIContent.none : new GUIContent(pol), pool, attr2, def3, options);
		}

		internal void DrawToggle(GUIContent def, GUIContent second = null, GUIStyle third = null, Color? res2 = null, Color? v3 = null, params GUILayoutOption[] options)
		{
			res2 = res2 ?? GUI.backgroundColor;
			v3 = v3 ?? GUI.backgroundColor;
			Color backgroundColor = GUI.backgroundColor;
			GUI.backgroundColor = (GetValue() ? res2.Value : v3.Value);
			SetValue(GUILayout.Toggle(GetValue(), (GetValue() || second == null) ? def : second, (third == null) ? GUI.skin.button : third, options));
			GUI.backgroundColor = backgroundColor;
		}

		internal bool DrawFoldout(string var1)
		{
			return DrawFoldout(new GUIContent(var1));
		}

		internal bool DrawFoldout(GUIContent var1)
		{
			return _value = EditorGUILayout.Foldout(_value, var1);
		}

		public static implicit operator bool(SavedBool def)
		{
			return def._value;
		}

		internal override void Reset()
		{
			SetValue((bool)defaultValue);
		}
	}

	[Serializable]
	internal class SavedFloat : SavedValue
	{
		[SerializeField]
		private float _value;

		internal readonly Action OnChanged;

		[SpecialName]
		internal float GetValue()
		{
			return _value;
		}

		[SpecialName]
		internal void SetValue(float param)
		{
			if (_value != param)
			{
				_value = param;
				OnChanged?.Invoke();
				Save();
			}
		}

		internal SavedFloat(float param, Action cust = null)
		{
			defaultValue = param;
			_value = param;
			OnChanged = cust;
		}

		internal override void Reset()
		{
			SetValue((float)defaultValue);
		}

		public static implicit operator int(SavedFloat res)
		{
			return (int)res._value;
		}

		public static implicit operator float(SavedFloat info)
		{
			return info._value;
		}
	}

	[Serializable]
	internal class SavedInt : SavedFloat
	{
		[SerializeField]
		internal int IntValue
		{
			get
			{
				return (int)GetValue();
			}
			set
			{
				SetValue(value);
			}
		}

		internal SavedInt(int next_instance, Action counter = null)
			: base(next_instance, counter)
		{
		}

		internal T GetEnumValue<T>() where T : Enum
		{
			return (T)(object)IntValue;
		}

		internal void DrawField(GUIContent init, GUIStyle cfg = null, params GUILayoutOption[] options)
		{
			IntValue = ((cfg != null) ? EditorGUILayout.IntField(init, IntValue, cfg, options) : EditorGUILayout.IntField(init, IntValue, options));
		}

		internal void DrawField(string asset, GUIStyle ord = null, params GUILayoutOption[] options)
		{
			DrawField(new GUIContent(asset), ord, options);
		}

		internal void DrawEnumField<T>(GUIContent reference, bool isord = false, GUIStyle comp = null, params GUILayoutOption[] options) where T : Enum
		{
			if (isord)
			{
				IntValue = ((comp == null) ? ((int)(object)EditorGUILayout.EnumFlagsField(reference, (T)(object)IntValue, options)) : ((int)(object)EditorGUILayout.EnumFlagsField(reference, (T)(object)IntValue, comp, options)));
			}
			else
			{
				IntValue = ((comp == null) ? ((int)(object)EditorGUILayout.EnumPopup(reference, (T)(object)IntValue, options)) : ((int)(object)EditorGUILayout.EnumPopup(reference, (T)(object)IntValue, comp, options)));
			}
		}

		internal void DrawEnumField<T>(string v, bool rejectvisitor = false, GUIStyle rule = null, params GUILayoutOption[] options) where T : Enum
		{
			DrawEnumField<T>(new GUIContent(v), rejectvisitor, rule, options);
		}

		internal static SavedInt FromEnum<T>(T last, Action ord = null) where T : Enum
		{
			return new SavedInt((int)(object)last, ord);
		}

		public static implicit operator int(SavedInt info)
		{
			return info.IntValue;
		}

		public static implicit operator float(SavedInt info)
		{
			return info.IntValue;
		}
	}

	[Serializable]
	internal class SavedVector : SavedValue
	{
		[SerializeField]
		private float _valueX;

		[SerializeField]
		private float _valueY;

		[SerializeField]
		private float _valueZ;

		internal Action OnChanged;

		internal bool isCached;

		internal Vector3 cachedValue;

		[SpecialName]
		internal Vector3 GetValue()
		{
			if (!isCached)
			{
				isCached = true;
				cachedValue = new Vector3(_valueX, _valueY, _valueZ);
			}
			return cachedValue;
		}

		[SpecialName]
		internal void SetValue(Vector3 instance)
		{
			if (cachedValue != instance)
			{
				cachedValue = instance;
				_valueX = instance.x;
				_valueY = instance.y;
				_valueZ = instance.z;
				OnChanged?.Invoke();
				Save();
			}
		}

		internal void Initialize(Vector3 var1, Action selection)
		{
			defaultValue = var1;
			OnChanged = selection;
			_valueX = var1.x;
			_valueY = var1.y;
			_valueZ = var1.z;
		}

		internal SavedVector(Vector3 info, Action caller = null)
		{
			Initialize(info, caller);
		}

		internal SavedVector(float task, float counter, float dir, Action var12 = null)
		{
			Initialize(new Vector3(task, counter, dir), var12);
		}

		internal SavedVector(float config, float pol, Action third = null)
		{
			Initialize(new Vector3(config, pol), third);
		}

		internal void DrawVector2Field(GUIContent spec, params GUILayoutOption[] options)
		{
			using (new GUILayout.HorizontalScope())
			{
				GUILayout.Label(spec, GUILayout.MaxWidth(117f));
				SetValue(EditorGUILayout.Vector2Field(GUIContent.none, GetValue(), options));
				if (GUILayout.Button(ContentContainer.GetContent().resetIcon, StylesContainer.GetStyles().labelButton, GUILayout.Width(18f), GUILayout.Height(18f)))
				{
					Reset();
				}
			}
		}

		internal void DrawVector2Field(string last, params GUILayoutOption[] options)
		{
			DrawVector2Field(new GUIContent(last), options);
		}

		internal void DrawVector3Field(GUIContent value, params GUILayoutOption[] options)
		{
			SetValue(EditorGUILayout.Vector3Field(value, GetValue(), options));
		}

		internal void DrawVector3Field(string instance, params GUILayoutOption[] options)
		{
			DrawVector3Field(new GUIContent(instance), options);
		}

		internal override void Reset()
		{
			SetValue((Vector3)defaultValue);
		}

		public static implicit operator Vector3(SavedVector value)
		{
			return value.GetValue();
		}

		public static implicit operator Vector2(SavedVector reference)
		{
			return reference.GetValue();
		}
	}

	[Serializable]
	internal class SavedString : SavedValue
	{
		[SerializeField]
		private string _value;

		internal readonly Action OnChanged;

		[SpecialName]
		internal string GetValue()
		{
			return _value;
		}

		[SpecialName]
		internal void SetValue(string spec)
		{
			if (_value != spec)
			{
				_value = spec;
				OnChanged?.Invoke();
				Save();
			}
		}

		internal SavedString(string var1 = "", Action caller = null)
		{
			defaultValue = var1;
			_value = var1;
			OnChanged = caller;
		}

		internal override void Reset()
		{
			SetValue((string)defaultValue);
		}

		public override string ToString()
		{
			return GetValue();
		}

		public void DrawField(string last, GUIStyle pred = null, params GUILayoutOption[] options)
		{
			DrawField(new GUIContent(last), pred, options);
		}

		public void DrawField(GUIContent var1, GUIStyle b = null, params GUILayoutOption[] options)
		{
			SetValue(EditorGUILayout.DelayedTextField(var1, GetValue()));
		}

		public static implicit operator string(SavedString config)
		{
			return config._value;
		}
	}

	[Serializable]
	internal class SavedColor : SavedValue
	{
		internal readonly Action OnChanged;

		[SerializeField]
		private float r;

		[SerializeField]
		private float g;

		[SerializeField]
		private float b;

		[SerializeField]
		private float a;

		[SpecialName]
		internal Color GetColor()
		{
			return new Color(r, g, b, a);
		}

		[SpecialName]
		internal void SetColor(Color asset)
		{
			r = asset.r;
			g = asset.g;
			b = asset.b;
			a = asset.a;
			OnChanged?.Invoke();
			Save();
		}

		internal SavedColor(float asset, float pol, float pool, float token2 = 1f, Action asset3 = null)
		{
			Color color = new Color(asset, pol, pool, token2);
			defaultValue = color;
			r = asset;
			g = pol;
			b = pool;
			a = token2;
			OnChanged = asset3;
		}

		internal SavedColor(Color res, Action reg = null)
		{
			defaultValue = res;
			r = res.r;
			g = res.g;
			b = res.b;
			a = res.a;
			OnChanged = reg;
		}

		internal void DrawField(string value, bool isivk = true, params GUILayoutOption[] options)
		{
			DrawField(new GUIContent(value), isivk, options);
		}

		internal void DrawField(GUIContent ident, bool isreg = true, params GUILayoutOption[] options)
		{
			using (new GUILayout.HorizontalScope())
			{
				SetColor(EditorGUILayout.ColorField(ident, GetColor(), options));
				if (isreg)
				{
					if (GUILayout.Button(ContentContainer.GetContent().resetIcon, StylesContainer.GetStyles().labelButton, GUILayout.Width(18f), GUILayout.Height(18f)))
					{
						Reset();
					}
					HierarchyPlus.MakeRectLinkCursor();
				}
			}
		}

		internal override void Reset()
		{
			SetColor((Color)defaultValue);
		}

		public static implicit operator Color(SavedColor key)
		{
			return key.GetColor();
		}
	}

	[Serializable]
	internal class SavedObject : SavedValue
	{
		internal readonly Action OnChanged;

		internal readonly Type objectType;

		[SerializeField]
		internal string guid;

		[SerializeField]
		internal long localID;

		[SerializeField]
		internal string path;

		private string defaultGuid;

		private long defaultLocalID;

		private string defaultPath;

		private bool isCached;

		private UnityEngine.Object cachedObject;

		[SpecialName]
		internal UnityEngine.Object GetValue()
		{
			if (!isCached)
			{
				isCached = true;
				cachedObject = LoadAsset<UnityEngine.Object>(guid, localID);
				if ((object)cachedObject == null)
				{
					cachedObject = AssetDatabase.LoadAssetAtPath(path, objectType);
					AssetDatabase.TryGetGUIDAndLocalFileIdentifier(cachedObject, out guid, out localID);
					Save();
				}
				else if (path == string.Empty)
				{
					path = AssetDatabase.GetAssetPath(cachedObject);
					if (!string.IsNullOrWhiteSpace(path))
					{
						Save();
					}
				}
				return cachedObject;
			}
			return cachedObject;
		}

		[SpecialName]
		internal void SetValue(UnityEngine.Object config)
		{
			if (cachedObject != config)
			{
				cachedObject = config;
				if ((object)config != null)
				{
					AssetDatabase.TryGetGUIDAndLocalFileIdentifier(config, out guid, out localID);
					path = AssetDatabase.GetAssetPath(config);
				}
				else
				{
					guid = string.Empty;
					localID = 0L;
					path = string.Empty;
				}
				OnChanged?.Invoke();
				Save();
			}
		}

		internal SavedObject(Type info, string selection = "", string field = "", long caller2_offset = 0L, Action setup3 = null)
		{
			objectType = info;
			defaultPath = selection;
			defaultGuid = field;
			defaultLocalID = caller2_offset;
			path = selection;
			guid = field;
			localID = caller2_offset;
			OnChanged = setup3;
		}

		internal void DrawField(string spec, bool stripcounter = true, params GUILayoutOption[] options)
		{
			DrawField(new GUIContent(spec), stripcounter, options);
		}

		internal void DrawField(GUIContent last, bool iscounter = true, params GUILayoutOption[] options)
		{
			using (new GUILayout.HorizontalScope())
			{
				SetValue(EditorGUILayout.ObjectField(last, GetValue(), objectType, allowSceneObjects: false, options));
				if (iscounter && GUILayout.Button(ContentContainer.GetContent().resetIcon, StylesContainer.GetStyles().labelButton, GUILayout.Width(18f), GUILayout.Height(18f)))
				{
					Reset();
				}
			}
		}

		private static T LoadAsset<T>(string i, long predlow) where T : UnityEngine.Object
		{
			if (string.IsNullOrWhiteSpace(i))
			{
				return null;
			}
			if (predlow == 0L)
			{
				return AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(i));
			}
			UnityEngine.Object[] array = AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GUIDToAssetPath(i));
			int num = 0;
			UnityEngine.Object obj;
			while (true)
			{
				if (num < array.Length)
				{
					obj = array[num];
					AssetDatabase.TryGetGUIDAndLocalFileIdentifier(obj, out string _, out long localId);
					if (localId == predlow)
					{
						break;
					}
					num++;
					continue;
				}
				return null;
			}
			return (T)obj;
		}

		internal T GetValue<T>() where T : UnityEngine.Object
		{
			return (T)GetValue();
		}

		internal override void Reset()
		{
			SetValue(LoadAsset<UnityEngine.Object>(defaultGuid, defaultLocalID));
		}

		public static implicit operator bool(SavedObject i)
		{
			return i.GetValue();
		}
	}

	internal abstract class SavedValue
	{
		internal object defaultValue;

		internal abstract void Reset();
	}

	[AttributeUsage(AttributeTargets.Field)]
	internal class NonSerializedSettingAttribute : Attribute
	{
	}

	private static bool saveDisabled;

	private static bool _pendingSave;

	private static bool _savePaused;

	private static FieldInfo[] nonSerializedFields;

	private static SavedSettings _data;

	internal static Action onClear;

	[SerializeField]
	internal SavedString[] hiddenIconTypes = new SavedString[1]
	{
		new SavedString("MeshFilter")
	};

	[SerializeField]
	internal SavedColor rowOddColor = new SavedColor(new Color(0.5f, 0.5f, 1f, 0.07f));

	[SerializeField]
	internal SavedColor rowEvenColor = new SavedColor(new Color(0f, 0f, 0f, 0.07f));

	[SerializeField]
	internal SavedColor colorOne = new SavedColor(Color.white);

	[SerializeField]
	internal SavedColor colorTwo = new SavedColor(Color.white);

	[SerializeField]
	internal SavedColor colorThree = new SavedColor(Color.white);

	[SerializeField]
	internal SavedColor guideLinesColor = new SavedColor(Color.white);

	[SerializeField]
	internal SavedColor iconTintColor = new SavedColor(Color.white);

	[SerializeField]
	internal SavedColor iconFadedTintColor = new SavedColor(new Color(1f, 1f, 1f, 0.5f));

	[SerializeField]
	internal SavedBool enabled = new SavedBool(isparam: true);

	[SerializeField]
	internal SavedBool colorsEnabled = new SavedBool(isparam: true);

	[SerializeField]
	internal SavedBool iconsEnabled = new SavedBool(isparam: true);

	[SerializeField]
	internal SavedBool enableContextClick = new SavedBool(isparam: true);

	[SerializeField]
	internal SavedBool colorOneEnabled = new SavedBool(isparam: false);

	[SerializeField]
	internal SavedBool colorTwoEnabled = new SavedBool(isparam: false);

	[SerializeField]
	internal SavedBool colorThreeEnabled = new SavedBool(isparam: false);

	[SerializeField]
	internal SavedBool guideLinesEnabled = new SavedBool(isparam: true);

	[SerializeField]
	internal SavedBool rowColoringOddEnabled = new SavedBool(isparam: false);

	[SerializeField]
	internal SavedBool rowColoringEvenEnabled = new SavedBool(isparam: true);

	[SerializeField]
	internal SavedBool showGameObjectIcon = new SavedBool(isparam: true);

	[SerializeField]
	internal SavedBool useCustomGameObjectIcon = new SavedBool(isparam: true);

	[SerializeField]
	internal SavedBool showTransformIcon = new SavedBool(isparam: false);

	[SerializeField]
	internal SavedBool showNonBehaviourIcons = new SavedBool(isparam: true);

	[SerializeField]
	internal SavedBool linkCursorOnHover = new SavedBool(isparam: false);

	[SpecialName]
	internal static SavedSettings GetSettings()
	{
		return GetData();
	}

	[SpecialName]
	internal static bool GetSavePaused()
	{
		return _savePaused;
	}

	[SpecialName]
	internal static void SetSavePaused(bool loadinfo)
	{
		bool savePaused = _savePaused;
		_savePaused = loadinfo;
		if (savePaused && !_savePaused && _pendingSave)
		{
			Save();
		}
	}

	[SpecialName]
	internal static SavedSettings GetData()
	{
		if (_data == null)
		{
			Load();
		}
		return _data;
	}

	private SavedSettings()
	{
		nonSerializedFields = (from m in typeof(SavedSettings).GetFields(BindingFlags.Instance | BindingFlags.NonPublic)
			where m.IsDefined(typeof(NonSerializedSettingAttribute), inherit: false)
			select m).ToArray();
	}

	internal static void Save()
	{
		_pendingSave = false;
		if (!_savePaused)
		{
			if (saveDisabled)
			{
				return;
			}
			StringBuilder stringBuilder = new StringBuilder("MAIN[" + JsonUtility.ToJson(GetData()) + "]\u200b\u200b\u200b");
			FieldInfo[] array = nonSerializedFields;
			foreach (FieldInfo fieldInfo in array)
			{
				try
				{
					string text = EditorJsonUtility.ToJson(fieldInfo.GetValue(GetData()));
					stringBuilder.Append(fieldInfo.Name + "[" + text + "]\u200b\u200b\u200b");
				}
				catch (Exception message)
				{
					Debug.LogError(message);
				}
			}
			string value = CompressString(stringBuilder.ToString());
			EditorPrefs.SetString("HierarchyPlusSettingsJSON", value);
		}
		else
		{
			_pendingSave = true;
		}
	}

	private static void Load()
	{
		try
		{
			string text = string.Empty;
			if (EditorPrefs.HasKey("HierarchyPlusSettingsJSON"))
			{
				text = EditorPrefs.GetString("HierarchyPlusSettingsJSON", string.Empty);
			}
			if (!string.IsNullOrWhiteSpace(text))
			{
				text = DecompressString(text);
			}
			Dictionary<string, string> dictionary = new Dictionary<string, string>();
			if (!string.IsNullOrEmpty(text))
			{
				MatchCollection matchCollection = Regex.Matches(text, "(\\w+)\\[(.*?)\\]\\u200B\\u200B\\u200B");
				for (int i = 0; i < matchCollection.Count; i++)
				{
					Match match = matchCollection[i];
					dictionary.Add(match.Groups[1].Value, match.Groups[2].Value);
				}
			}
			if (dictionary.TryGetValue("MAIN", out var value))
			{
				_data = JsonUtility.FromJson<SavedSettings>(value);
			}
			if (_data == null)
			{
				_data = new SavedSettings();
			}
			FieldInfo[] array = nonSerializedFields;
			foreach (FieldInfo fieldInfo in array)
			{
				object obj = fieldInfo.GetValue(_data) ?? Activator.CreateInstance(fieldInfo.FieldType);
				if (dictionary.TryGetValue(fieldInfo.Name, out var value2))
				{
					EditorJsonUtility.FromJsonOverwrite(value2, obj);
				}
				fieldInfo.SetValue(_data, obj);
				if (fieldInfo.GetValue(_data) == null)
				{
					fieldInfo.SetValue(_data, Activator.CreateInstance(fieldInfo.FieldType));
				}
			}
		}
		catch (Exception arg)
		{
			HierarchyPlus.CustomLog($"There was an error loading settings. Settings have been reset.\n\n{arg}", HierarchyPlus.CustomLogType.Warning);
			_data = new SavedSettings();
			FieldInfo[] array = nonSerializedFields;
			foreach (FieldInfo fieldInfo2 in array)
			{
				object value3 = fieldInfo2.GetValue(_data) ?? Activator.CreateInstance(fieldInfo2.FieldType);
				fieldInfo2.SetValue(_data, value3);
				if (fieldInfo2.GetValue(_data) == null)
				{
					fieldInfo2.SetValue(_data, Activator.CreateInstance(fieldInfo2.FieldType));
				}
			}
		}
	}

	internal static void AskClear()
	{
		if (EditorUtility.DisplayDialog("Clearing Settings", "Are you sure you want to clear the settings?", "Clear", "Cancel"))
		{
			Clear();
		}
	}

	internal static void Clear()
	{
		_data = new SavedSettings();
		FieldInfo[] array = nonSerializedFields;
		foreach (FieldInfo fieldInfo in array)
		{
			fieldInfo.SetValue(_data, Activator.CreateInstance(fieldInfo.FieldType));
		}
		onClear?.Invoke();
		Save();
	}

	private static string CompressString(string key)
	{
		byte[] bytes = Encoding.UTF8.GetBytes(key);
		MemoryStream memoryStream = new MemoryStream();
		using (GZipStream gZipStream = new GZipStream(memoryStream, CompressionMode.Compress, leaveOpen: true))
		{
			gZipStream.Write(bytes, 0, bytes.Length);
		}
		memoryStream.Position = 0L;
		byte[] array = new byte[memoryStream.Length];
		memoryStream.Read(array, 0, array.Length);
		byte[] array2 = new byte[array.Length + 4];
		Buffer.BlockCopy(array, 0, array2, 4, array.Length);
		Buffer.BlockCopy(BitConverter.GetBytes(bytes.Length), 0, array2, 0, 4);
		return Convert.ToBase64String(array2);
	}

	private static string DecompressString(string setup)
	{
		byte[] array = Convert.FromBase64String(setup);
		using MemoryStream memoryStream = new MemoryStream();
		int num = BitConverter.ToInt32(array, 0);
		memoryStream.Write(array, 4, array.Length - 4);
		byte[] array2 = new byte[num];
		memoryStream.Position = 0L;
		using (GZipStream gZipStream = new GZipStream(memoryStream, CompressionMode.Decompress))
		{
			gZipStream.Read(array2, 0, array2.Length);
		}
		return Encoding.UTF8.GetString(array2);
	}

	internal bool GetColorsEnabled()
	{
		if ((bool)enabled)
		{
			return colorsEnabled;
		}
		return false;
	}

	internal bool GetIconsEnabled()
	{
		if (!enabled)
		{
			return false;
		}
		return iconsEnabled;
	}

	internal bool GetRowColoringEnabled()
	{
		if (!rowColoringOddEnabled)
		{
			return rowColoringEvenEnabled;
		}
		return true;
	}
}
