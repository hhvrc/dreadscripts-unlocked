using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using DreadScripts.Common.SupportThankies;
using HarmonyLib;
using UnityEditor;
using UnityEditor.AnimatedValues;
using UnityEditor.Animations;
using UnityEditor.Compilation;
using UnityEditor.Graphs;
using UnityEditor.IMGUI.Controls;
using UnityEditor.SceneManagement;
using UnityEditorInternal;
using UnityEngine;
using UnityEngine.Networking;

namespace DreadScripts.ControllerEditor;

internal sealed class ControllerEditor : EditorWindow, IHasCustomMenu
{
	private struct ControllerAssetInventory
	{
		internal readonly List<UnityEditor.Animations.BlendTree> blendTrees;

		internal readonly List<StateMachineBehaviour> behaviours;

		internal readonly List<AnimatorStateMachine> stateMachines;

		internal readonly List<AnimatorTransitionBase> transitions;

		internal readonly List<AnimatorState> states;

		internal readonly List<UnityEngine.Object> otherAssets;

		private static object DisableIndexer;

		internal ControllerAssetInventory(UnityEditor.Animations.AnimatorController instance)
		{
			blendTrees = new List<UnityEditor.Animations.BlendTree>();
			behaviours = new List<StateMachineBehaviour>();
			stateMachines = new List<AnimatorStateMachine>();
			transitions = new List<AnimatorTransitionBase>();
			states = new List<AnimatorState>();
			otherAssets = new List<UnityEngine.Object>();
			if (!instance)
			{
				return;
			}
			UnityEngine.Object[] array = AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GetAssetPath(instance));
			for (int i = 0; i < array.Length; i++)
			{
				if (!(array[i] is AnimatorTransitionBase item))
				{
					if (!(array[i] is AnimatorState item2))
					{
						if (!(array[i] is UnityEditor.Animations.BlendTree item3))
						{
							if (array[i] is StateMachineBehaviour item4)
							{
								behaviours.Add(item4);
							}
							else if (array[i] is AnimatorStateMachine item5)
							{
								stateMachines.Add(item5);
							}
							else if (array[i] != ActiveController())
							{
								otherAssets.Add(array[i]);
							}
						}
						else
						{
							blendTrees.Add(item3);
						}
					}
					else
					{
						states.Add(item2);
					}
				}
				else
				{
					transitions.Add(item);
				}
			}
		}

		internal static bool VerifyIndexer()
		{
			return DisableIndexer == null;
		}
	}

	private class ConditionMultiEditor
	{
		internal bool matched;

		internal AnimatorCondition condition;

		internal readonly List<(AnimatorTransitionBase, int)> targets;

		internal readonly bool[] mixedValues = new bool[3];

		internal ConditionMultiEditor(AnimatorTransitionBase asset, int ivk_low)
		{
			matched = false;
			condition = asset.conditions[ivk_low];
			targets = new List<(AnimatorTransitionBase, int)> { (asset, ivk_low) };
		}

		internal void AddMatch(AnimatorTransitionBase res, int colhigh)
		{
			matched = true;
			targets.Add((res, colhigh));
		}

		internal void ApplyToAll(AnimatorCondition item)
		{
			UnityEngine.Object[] objectsToUndo = targets.Select(((AnimatorTransitionBase, int) t) => t.Item1).ToArray();
			Undo.RecordObjects(objectsToUndo, "Multi-Edit condition");
			foreach (var target in targets)
			{
				AnimatorTransitionBase item2 = target.Item1;
				int item3 = target.Item2;
				AnimatorCondition[] conditions = item2.conditions;
				conditions[item3] = item;
				item2.conditions = conditions;
			}
		}

		private void ApplyToAll(Func<AnimatorCondition, AnimatorCondition> init)
		{
			UnityEngine.Object[] objectsToUndo = targets.Select(((AnimatorTransitionBase, int) t) => t.Item1).ToArray();
			Undo.RecordObjects(objectsToUndo, "Multi-Edit condition");
			foreach (var target in targets)
			{
				AnimatorTransitionBase item = target.Item1;
				int item2 = target.Item2;
				AnimatorCondition[] conditions = item.conditions;
				conditions[item2] = init(conditions[item2]);
				item.conditions = conditions;
			}
		}

		internal void SetParameter(string value)
		{
			condition = new AnimatorCondition
			{
				parameter = value,
				mode = condition.mode,
				threshold = condition.threshold
			};
			ApplyToAll((AnimatorCondition c) => new AnimatorCondition
			{
				parameter = value,
				mode = c.mode,
				threshold = c.threshold
			});
			mixedValues[0] = false;
		}

		internal void SetMode(AnimatorConditionMode value)
		{
			condition = new AnimatorCondition
			{
				parameter = condition.parameter,
				mode = value,
				threshold = condition.threshold
			};
			ApplyToAll((AnimatorCondition c) => new AnimatorCondition
			{
				parameter = c.parameter,
				mode = value,
				threshold = c.threshold
			});
			mixedValues[1] = false;
		}

		internal void SetThreshold(float ident)
		{
			condition = new AnimatorCondition
			{
				parameter = condition.parameter,
				mode = condition.mode,
				threshold = ident
			};
			ApplyToAll((AnimatorCondition c) => new AnimatorCondition
			{
				parameter = c.parameter,
				mode = c.mode,
				threshold = ident
			});
			mixedValues[2] = false;
		}

		internal void Invert()
		{
			condition = InvertConditionUsingSettings(condition);
			ApplyToAll(InvertConditionUsingSettings);
		}

		internal void RemoveFromAll()
		{
			foreach (var target in targets)
			{
				target.Item1.RemoveCondition(condition);
			}
		}

		internal void MarkMixedValues(bool[] item)
		{
			for (int i = 0; i < 3; i++)
			{
				mixedValues[i] |= !item[i];
			}
		}
	}

	private class BehaviourPropertyMultiEditor
	{
		internal bool matched;

		internal AnimatorTypeCache.ParameterDriverBinding.ParameterEntry entry;

		internal List<(AnimatorTypeCache.ParameterDriverBinding, int)> targets;

		internal BehaviourPropertyMultiEditor(AnimatorTypeCache.ParameterDriverBinding asset, int cust)
		{
			matched = false;
			entry = asset.parameters[cust];
			targets = new List<(AnimatorTypeCache.ParameterDriverBinding, int)> { (asset, cust) };
		}

		internal void AddMatch(AnimatorTypeCache.ParameterDriverBinding config, int size_connection)
		{
			matched = true;
			targets.Add((config, size_connection));
		}

		internal void ApplyToAll(AnimatorTypeCache.ParameterDriverBinding.ParameterEntry ident)
		{
			for (int i = 0; i < targets.Count; i++)
			{
				AnimatorTypeCache.ParameterDriverBinding item = targets[i].Item1;
				CopyParameterDriverEntry(ident, item.parameters[targets[i].Item2]);
				EditorUtility.SetDirty(item.behaviour);
			}
		}

		internal void RemoveFromAll()
		{
			foreach (var target in targets)
			{
				AnimatorTypeCache.ParameterDriverBinding _RegAlgo = target.Item1;
				int item = target.Item2;
				bool num = _RegAlgo.RemoveParameter(item);
				EditorUtility.SetDirty(_RegAlgo.behaviour);
				if (num)
				{
					EditorUtils.ForEach(selectedStates, delegate(AnimatorState s)
					{
						s.RemoveBehaviourAt(s.IndexOfBehaviour(_RegAlgo.behaviour), verifytemp: true);
					});
				}
			}
		}
	}

	private struct TrackingControlEditor
	{
		private readonly SerializedObject serializedObject;

		private SerializedProperty head;

		private SerializedProperty leftHand;

		private SerializedProperty rightHand;

		private SerializedProperty hip;

		private SerializedProperty leftFoot;

		private SerializedProperty rightFoot;

		private SerializedProperty leftFingers;

		private SerializedProperty rightFingers;

		private SerializedProperty eyes;

		private SerializedProperty mouth;

		private readonly List<SerializedProperty> properties;

		private readonly List<GUIContent> labels;

		internal static object PrintIndexer;

		internal TrackingControlEditor(StateMachineBehaviour[] init)
		{
			serializedObject = new SerializedObject(init);
			head = serializedObject.FindProperty("trackingHead");
			leftHand = serializedObject.FindProperty("trackingLeftHand");
			rightHand = serializedObject.FindProperty("trackingRightHand");
			hip = serializedObject.FindProperty("trackingHip");
			leftFoot = serializedObject.FindProperty("trackingLeftFoot");
			rightFoot = serializedObject.FindProperty("trackingRightFoot");
			leftFingers = serializedObject.FindProperty("trackingLeftFingers");
			rightFingers = serializedObject.FindProperty("trackingRightFingers");
			eyes = serializedObject.FindProperty("trackingEyes");
			mouth = serializedObject.FindProperty("trackingMouth");
			properties = new List<SerializedProperty> { head, leftHand, rightHand, hip, leftFoot, rightFoot, leftFingers, rightFingers, eyes, mouth };
			labels = new List<GUIContent>(properties.Select((SerializedProperty t) => new GUIContent(t.displayName.Replace("Tracking ", string.Empty), t.tooltip)));
		}

		private void SetAll(int length_first)
		{
			properties.ForEach(delegate(SerializedProperty p)
			{
				p.enumValueIndex = length_first;
			});
		}

		internal void Draw()
		{
			EditorGUI.BeginDisabledGroup(selectedStates.Count < 1);
			serializedObject.Update();
			using (new GUILayout.VerticalScope("helpbox"))
			{
				Color[] colors = new Color[4]
				{
					new Color(0.7f, 0.7f, 0.7f),
					Color.green,
					Color.yellow,
					Color.cyan
				};
				using (new GUILayout.HorizontalScope())
				{
					GUILayout.Label("Tracking Control");
					using (new GUIColorScope(GUIColorScope.ColoringType.BG, Color.red))
					{
						if (EditorUtils.Button(EditorUtils.styles().remove, EditorUtils.styles().paddedBox, GUILayout.Width(25f), GUILayout.Height(20f)))
						{
							EditorUtils.ForEach(selectedStates, delegate(AnimatorState s)
							{
								s.RemoveBehaviourOfType(AnimatorTypeCache.GetTrackingControlType(), isstate: true);
							});
							allStatesHaveTrackingControl = false;
							return;
						}
					}
				}
				using (new GUILayout.HorizontalScope())
				{
					List<SerializedProperty> helperAlgo = properties;
					int num = (properties.All((SerializedProperty p) => !p.hasMultipleDifferentValues && p.enumValueIndex == helperAlgo[0].enumValueIndex) ? properties[0].enumValueIndex : 3);
					using (new GUIColorScope(GUIColorScope.ColoringType.FG, num, colors))
					{
						using (new GUILayout.HorizontalScope())
						{
							if (EditorUtils.Button("All", GUI.skin.label, GUILayout.ExpandWidth(expand: false)))
							{
								int all = ((Event.current.button != 0) ? ((num != 2) ? 2 : 0) : ((num != 1) ? 1 : 0));
								SetAll(all);
							}
							GUILayout.FlexibleSpace();
							EditorGUI.showMixedValue = num == 3;
							EditorGUI.BeginChangeCheck();
							num = EditorGUILayout.Popup(num, properties[0].enumDisplayNames, GUILayout.Width(260f));
							if (EditorGUI.EndChangeCheck())
							{
								SetAll(num);
							}
							EditorGUI.showMixedValue = false;
						}
					}
				}
				EditorUtils.Separator();
				for (int num2 = 0; num2 < properties.Count; num2++)
				{
					SerializedProperty serializedProperty = properties[num2];
					int visZ = (serializedProperty.hasMultipleDifferentValues ? 3 : serializedProperty.enumValueIndex);
					using (new GUIColorScope(GUIColorScope.ColoringType.FG, visZ, colors))
					{
						using (new GUILayout.HorizontalScope())
						{
							if (EditorUtils.Button(labels[num2], GUI.skin.label, GUILayout.ExpandWidth(expand: false)))
							{
								bool flag = Event.current.button == 0;
								serializedProperty.enumValueIndex = (flag ? ((serializedProperty.enumValueIndex != 1) ? 1 : 0) : ((serializedProperty.enumValueIndex != 2) ? 2 : 0));
							}
							GUILayout.FlexibleSpace();
							EditorGUILayout.PropertyField(serializedProperty, GUIContent.none, GUILayout.Width(260f));
						}
					}
				}
			}
			serializedObject.ApplyModifiedProperties();
			EditorGUI.EndDisabledGroup();
		}

		internal static bool ResolveIndexer()
		{
			return PrintIndexer == null;
		}
	}

	private enum VRCFullOptions
	{
		Set,
		Add,
		Random
	}

	private enum VRCHalfOptions
	{
		Set = 0,
		Random = 2
	}

	[Serializable]
	private class EditorSettings
	{
		internal enum StateCosmeticOptions
		{
			none = 0,
			motionName = 1,
			motionIcon = 2,
			coordinates = 4,
			indicators = 8,
			inactiveIndicators = 16,
			quickNewClip = 32,
			all = -1
		}

		internal class SettingsChangeScope : IDisposable
		{
			private readonly Action onChanged;

			private readonly bool previousDeferred;

			private readonly EditorGUI.ChangeCheckScope changeCheck;

			[SpecialName]
			internal bool IsChanged()
			{
				return changeCheck.changed;
			}

			public SettingsChangeScope(Action ident = null)
			{
				onChanged = ident;
				previousDeferred = GetDeferred();
				SetDeferred(isitem: true);
				changeCheck = new EditorGUI.ChangeCheckScope();
			}

			public void Dispose()
			{
				bool changed = changeCheck.changed;
				changeCheck.Dispose();
				if (changed)
				{
					onChanged?.Invoke();
					SaveSettings();
				}
				SetDeferred(previousDeferred);
			}

			public static implicit operator bool(SettingsChangeScope task)
			{
				return task.changeCheck.changed;
			}
		}

		internal class SettingsDeferScope : IDisposable
		{
			private readonly bool previousDeferred;

			public SettingsDeferScope()
			{
				previousDeferred = GetDeferred();
				SetDeferred(isitem: true);
			}

			public void Dispose()
			{
				SetDeferred(previousDeferred);
			}
		}

		[Serializable]
		internal class BoolSetting : SettingBase
		{
			[SerializeField]
			private bool _value;

			internal readonly Action onChange;

			[SpecialName]
			internal bool GetValue()
			{
				return _value;
			}

			[SpecialName]
			internal void SetValue(bool excludeparam)
			{
				if (_value != excludeparam)
				{
					_value = excludeparam;
					onChange?.Invoke();
					SaveSettings();
				}
			}

			internal BoolSetting(bool appendlast, Action ord = null)
			{
				defaultValue = appendlast;
				_value = appendlast;
				onChange = ord;
			}

			internal void Toggle()
			{
				SetValue(!_value);
			}

			internal void Draw(string info, GUIStyle attr = null, params GUILayoutOption[] options)
			{
				Draw(new GUIContent(info), attr, options);
			}

			internal void Draw(GUIContent setup, GUIStyle visitor = null, params GUILayoutOption[] options)
			{
				if (visitor == null)
				{
					visitor = EditorStyles.toggle;
				}
				SetValue(EditorGUILayout.Toggle(setup, GetValue(), visitor, options));
			}

			internal void DrawButton(string last, string vis = null, bool isthird = false, Color? vis2 = null, Color? x3 = null, params GUILayoutOption[] options)
			{
				DrawButton(string.IsNullOrEmpty(last) ? GUIContent.none : new GUIContent(last), string.IsNullOrEmpty(vis) ? GUIContent.none : new GUIContent(vis), isthird, vis2, x3, options);
			}

			internal void DrawButton(GUIContent init, GUIContent cont = null, bool striptemplate = false, Color? counter2 = null, Color? map3 = null, params GUILayoutOption[] options)
			{
				counter2 = counter2 ?? GUI.backgroundColor;
				map3 = map3 ?? GUI.backgroundColor;
				Color backgroundColor = GUI.backgroundColor;
				GUI.backgroundColor = (GetValue() ? counter2.Value : map3.Value);
				SetValue(GUILayout.Toggle(GetValue(), (GetValue() || cont == null) ? init : cont, striptemplate ? EditorStyles.toolbarButton : GUI.skin.button, options));
				GUI.backgroundColor = backgroundColor;
			}

			public static implicit operator bool(BoolSetting key)
			{
				return key._value;
			}

			internal override void Reset()
			{
				SetValue((bool)defaultValue);
			}
		}

		[Serializable]
		internal class FloatSetting : SettingBase
		{
			[SerializeField]
			private float _value;

			internal readonly Action onChange;

			[SpecialName]
			internal float GetValue()
			{
				return _value;
			}

			[SpecialName]
			internal void SetValue(float reference)
			{
				if (_value != reference)
				{
					_value = reference;
					onChange?.Invoke();
					SaveSettings();
				}
			}

			internal FloatSetting(float ident, Action result = null)
			{
				defaultValue = ident;
				_value = ident;
				onChange = result;
			}

			internal void Draw(string asset, bool rejectcont = true, GUIStyle comp = null, params GUILayoutOption[] options)
			{
				Draw(new GUIContent(asset), rejectcont, comp, options);
			}

			internal void Draw(string config, float selection, bool testserv = true, GUIStyle vis2 = null, params GUILayoutOption[] options)
			{
				EditorGUIUtility.labelWidth = selection;
				Draw(new GUIContent(config), testserv, vis2, options);
				EditorGUIUtility.labelWidth = 0f;
			}

			internal void Draw(GUIContent info, bool havesecond = true, GUIStyle dir = null, params GUILayoutOption[] options)
			{
				using (new GUILayout.HorizontalScope())
				{
					if (dir == null)
					{
						dir = EditorStyles.numberField;
					}
					SetValue(EditorGUILayout.FloatField(info, GetValue(), dir, options));
					if (havesecond && EditorUtils.IconButton(EditorUtils.contents().reset))
					{
						Reset();
					}
				}
			}

			internal void Draw(GUIContent reference, float visitor, bool isserv = true, GUIStyle second2 = null, params GUILayoutOption[] options)
			{
				EditorGUIUtility.labelWidth = visitor;
				Draw(reference, isserv, second2, options);
				EditorGUIUtility.labelWidth = 0f;
			}

			internal void DrawSlider(string info, float pred, float dir, bool counter2stop = true, params GUILayoutOption[] options)
			{
				DrawSlider(new GUIContent(info), pred, dir, counter2stop, options);
			}

			internal void DrawSlider(GUIContent last, float cfg, float temp, bool compareconfig2 = true, params GUILayoutOption[] options)
			{
				using (new GUILayout.HorizontalScope())
				{
					SetValue(EditorGUILayout.Slider(last, GetValue(), cfg, temp, options));
					if (compareconfig2 && EditorUtils.IconButton(EditorUtils.contents().reset))
					{
						Reset();
					}
				}
			}

			internal void DrawNormalizedSlider(string key, bool ignorecounter = true, params GUILayoutOption[] options)
			{
				DrawNormalizedSlider(new GUIContent(key), ignorecounter, options);
			}

			internal void DrawNormalizedSlider(GUIContent ident, bool isord = true, params GUILayoutOption[] options)
			{
				DrawSlider(ident, 0f, 1f, isord, options);
			}

			internal override void Reset()
			{
				SetValue((float)defaultValue);
			}

			public static implicit operator int(FloatSetting key)
			{
				return (int)key._value;
			}

			public static implicit operator float(FloatSetting item)
			{
				return item._value;
			}
		}

		[Serializable]
		internal class EnumSetting : FloatSetting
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

			internal EnumSetting(int previous_task, Action vis = null)
				: base(previous_task, vis)
			{
			}

			internal T GetEnumValue<T>() where T : Enum
			{
				return (T)(object)IntValue;
			}

			internal void DrawIntField(GUIContent value, GUIStyle cont = null, params GUILayoutOption[] options)
			{
				if (cont == null)
				{
					cont = EditorStyles.numberField;
				}
				IntValue = EditorGUILayout.IntField(value, IntValue, cont, options);
			}

			internal void DrawIntField(string spec, GUIStyle reg = null, params GUILayoutOption[] options)
			{
				DrawIntField(new GUIContent(spec), reg, options);
			}

			internal void DrawEnumPopup<T>(GUIContent info, bool ismap = false, GUIStyle tag = null, params GUILayoutOption[] options) where T : Enum
			{
				if (tag == null)
				{
					tag = EditorStyles.popup;
				}
				IntValue = (ismap ? ((int)(object)EditorGUILayout.EnumFlagsField(info, (T)(object)IntValue, tag, options)) : ((int)(object)EditorGUILayout.EnumPopup(info, (T)(object)IntValue, tag, options)));
			}

			internal void DrawEnumPopup<T>(string spec, bool hasreg = false, GUIStyle template = null, params GUILayoutOption[] options) where T : Enum
			{
				DrawEnumPopup<T>(new GUIContent(spec), hasreg, template, options);
			}

			internal static EnumSetting FromEnum<T>(T ident, Action result = null) where T : Enum
			{
				return new EnumSetting((int)(object)ident, result);
			}

			public static implicit operator int(EnumSetting param)
			{
				return param.IntValue;
			}

			public static implicit operator float(EnumSetting var1)
			{
				return var1.IntValue;
			}
		}

		[Serializable]
		internal class VectorSetting : SettingBase
		{
			[SerializeField]
			private float _valueX;

			[SerializeField]
			private float _valueY;

			[SerializeField]
			private float _valueZ;

			internal Action onChange;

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
			internal void SetValue(Vector3 value)
			{
				if (cachedValue != value)
				{
					cachedValue = value;
					_valueX = value.x;
					_valueY = value.y;
					_valueZ = value.z;
					onChange?.Invoke();
					SaveSettings();
				}
			}

			internal void Initialize(Vector3 config, Action ord)
			{
				defaultValue = config;
				onChange = ord;
				_valueX = config.x;
				_valueY = config.y;
				_valueZ = config.z;
			}

			internal VectorSetting(Vector3 value, Action selection = null)
			{
				Initialize(value, selection);
			}

			internal VectorSetting(float init, float token, float pool, Action second2 = null)
			{
				Initialize(new Vector3(init, token, pool), second2);
			}

			internal VectorSetting(float asset, float ivk, Action tag = null)
			{
				Initialize(new Vector3(asset, ivk), tag);
			}

			internal void DrawVector2Field(GUIContent init, params GUILayoutOption[] options)
			{
				using (new GUILayout.HorizontalScope())
				{
					GUILayout.Label(init, GUILayout.MaxWidth(117f));
					SetValue(EditorGUILayout.Vector2Field(GUIContent.none, GetValue(), options));
					if (GUILayout.Button(EditorUtils.contents().reset, EditorUtils.styles().tightLabel, GUILayout.Width(18f), GUILayout.Height(18f)))
					{
						Reset();
					}
				}
			}

			internal void DrawVector2Field(string key, params GUILayoutOption[] options)
			{
				DrawVector2Field(new GUIContent(key), options);
			}

			internal void DrawVector3Field(GUIContent reference, params GUILayoutOption[] options)
			{
				SetValue(EditorGUILayout.Vector3Field(reference, GetValue(), options));
			}

			internal void DrawVector3Field(string res, params GUILayoutOption[] options)
			{
				DrawVector3Field(new GUIContent(res), options);
			}

			internal override void Reset()
			{
				SetValue((Vector3)defaultValue);
			}

			public static implicit operator Vector3(VectorSetting v)
			{
				return v.GetValue();
			}

			public static implicit operator Vector2(VectorSetting asset)
			{
				return asset.GetValue();
			}
		}

		[Serializable]
		internal class StringSetting : SettingBase
		{
			[SerializeField]
			private string _value;

			internal readonly Action onChanged;

			[SpecialName]
			internal string GetValue()
			{
				return _value;
			}

			[SpecialName]
			internal void SetValue(string value)
			{
				if (_value != value)
				{
					_value = value;
					onChanged?.Invoke();
					SaveSettings();
				}
			}

			internal StringSetting(string last = "", Action pred = null)
			{
				defaultValue = last;
				_value = last;
				onChanged = pred;
			}

			internal void Draw(string first, bool outputb = true, bool containstemplate = true, GUIStyle def2 = null, params GUILayoutOption[] options)
			{
				Draw(new GUIContent(first), outputb, containstemplate, def2, options);
			}

			internal void Draw(GUIContent def, bool setcust = true, bool deletehelper = true, GUIStyle counter2 = null, params GUILayoutOption[] options)
			{
				using (new GUILayout.HorizontalScope())
				{
					if (counter2 == null)
					{
						counter2 = EditorStyles.textField;
					}
					SetValue(deletehelper ? EditorGUILayout.DelayedTextField(def, GetValue(), counter2, options) : EditorGUILayout.TextField(def, GetValue(), counter2, options));
					if (setcust && EditorUtils.IconButton(EditorUtils.contents().reset))
					{
						Reset();
					}
				}
			}

			internal override void Reset()
			{
				SetValue((string)defaultValue);
			}

			public override string ToString()
			{
				return GetValue();
			}

			public static implicit operator string(StringSetting res)
			{
				return res._value;
			}
		}

		[Serializable]
		internal class ColorSetting : SettingBase
		{
			internal readonly Action onChange;

			[SerializeField]
			private float r;

			[SerializeField]
			private float g;

			[SerializeField]
			private float b;

			[SerializeField]
			private float a;

			[SpecialName]
			internal Color GetValue()
			{
				return new Color(r, g, b, a);
			}

			[SpecialName]
			internal void SetValue(Color value)
			{
				r = value.r;
				g = value.g;
				b = value.b;
				a = value.a;
				onChange?.Invoke();
				SaveSettings();
			}

			internal ColorSetting(float item, float second, float state, float visitor2 = 1f, Action res3 = null)
			{
				Color color = new Color(item, second, state, visitor2);
				defaultValue = color;
				r = item;
				g = second;
				b = state;
				a = visitor2;
				onChange = res3;
			}

			internal ColorSetting(Color info, Action cont = null)
			{
				defaultValue = info;
				r = info.r;
				g = info.g;
				b = info.b;
				a = info.a;
				onChange = cont;
			}

			internal void Draw(string setup, bool isvis = true, params GUILayoutOption[] options)
			{
				Draw(new GUIContent(setup), isvis, options);
			}

			internal void Draw(GUIContent task, bool outputtoken = true, params GUILayoutOption[] options)
			{
				using (new GUILayout.HorizontalScope())
				{
					SetValue(EditorGUILayout.ColorField(task, GetValue(), options));
					if (outputtoken && EditorUtils.IconButton(EditorUtils.contents().reset))
					{
						Reset();
					}
				}
			}

			internal override void Reset()
			{
				SetValue((Color)defaultValue);
			}

			public static implicit operator Color(ColorSetting spec)
			{
				return spec.GetValue();
			}
		}

		[Serializable]
		internal class ObjectReferenceSetting : SettingBase
		{
			internal readonly Action onChange;

			private readonly Type objectType;

			[SerializeField]
			internal string guid;

			[SerializeField]
			internal long localID;

			private string defaultGuid;

			private long defaultLocalID;

			private bool isCached;

			private UnityEngine.Object cachedObject;

			[SpecialName]
			internal UnityEngine.Object GetValue()
			{
				if (!isCached)
				{
					isCached = true;
					cachedObject = LoadAsset<UnityEngine.Object>(guid, localID);
				}
				return cachedObject;
			}

			[SpecialName]
			internal void SetValue(UnityEngine.Object reference)
			{
				if (cachedObject != reference)
				{
					cachedObject = reference;
					if (!(reference == null))
					{
						AssetDatabase.TryGetGUIDAndLocalFileIdentifier(reference, out guid, out localID);
					}
					else
					{
						guid = string.Empty;
						localID = 0L;
					}
					onChange?.Invoke();
					SaveSettings();
				}
			}

			internal ObjectReferenceSetting(Type asset, string ivk = "", long column_comp = 0L, Action pol2 = null)
			{
				objectType = asset;
				defaultGuid = ivk;
				defaultLocalID = column_comp;
				guid = ivk;
				localID = column_comp;
				onChange = pol2;
			}

			internal void Draw(string item, bool istoken = true, params GUILayoutOption[] options)
			{
				Draw(new GUIContent(item), istoken, options);
			}

			internal void Draw(GUIContent def, bool isb = true, params GUILayoutOption[] options)
			{
				using (new GUILayout.HorizontalScope())
				{
					SetValue(EditorGUILayout.ObjectField(def, GetValue(), objectType, allowSceneObjects: false, options));
					if (isb && EditorUtils.IconButton(EditorUtils.contents().reset))
					{
						Reset();
					}
				}
			}

			private static T LoadAsset<T>(string key, long indexOf_pol) where T : UnityEngine.Object
			{
				if (string.IsNullOrWhiteSpace(key))
				{
					return null;
				}
				if (indexOf_pol == 0L)
				{
					return AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(key));
				}
				UnityEngine.Object[] array = AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GUIDToAssetPath(key));
				int num = 0;
				UnityEngine.Object obj;
				while (true)
				{
					if (num < array.Length)
					{
						obj = array[num];
						AssetDatabase.TryGetGUIDAndLocalFileIdentifier(obj, out string _, out long localId);
						if (localId == indexOf_pol)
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

			public static implicit operator bool(ObjectReferenceSetting last)
			{
				return last.GetValue();
			}
		}

		internal abstract class SettingBase
		{
			internal object defaultValue;

			internal abstract void Reset();
		}

		[AttributeUsage(AttributeTargets.Field)]
		internal class NonSerializedSettingAttribute : Attribute
		{
		}

		[SerializeField]
		internal BoolSetting a_VerifyOnDisplay = new BoolSetting(appendlast: false);

		[SerializeField]
		internal BoolSetting a_VerifyOnProjectLoad = new BoolSetting(appendlast: true);

		[SerializeField]
		internal BoolSetting editingTransitions = new BoolSetting(appendlast: true);

		[SerializeField]
		internal BoolSetting editingStates = new BoolSetting(appendlast: false);

		[SerializeField]
		internal BoolSetting editingController = new BoolSetting(appendlast: false);

		[SerializeField]
		internal BoolSetting matchParameter = new BoolSetting(appendlast: true);

		[SerializeField]
		internal BoolSetting matchMode = new BoolSetting(appendlast: true);

		[SerializeField]
		internal BoolSetting matchValue = new BoolSetting(appendlast: true);

		[SerializeField]
		internal BoolSetting showTransitionSettings = new BoolSetting(appendlast: true);

		[SerializeField]
		internal BoolSetting showTransitionConditions = new BoolSetting(appendlast: true);

		[SerializeField]
		internal BoolSetting showMatchingOptions = new BoolSetting(appendlast: false, RefreshSharedConditionEditors);

		[SerializeField]
		internal BoolSetting showTransitionsCount = new BoolSetting(appendlast: false);

		[SerializeField]
		internal BoolSetting showStateSettings = new BoolSetting(appendlast: false);

		[SerializeField]
		internal BoolSetting showStateCount = new BoolSetting(appendlast: false);

		[SerializeField]
		internal BoolSetting showVRCDrivers = new BoolSetting(appendlast: false);

		[SerializeField]
		internal BoolSetting showVRCTracking = new BoolSetting(appendlast: false);

		[SerializeField]
		internal BoolSetting useLegacyDropdown = new BoolSetting(appendlast: false);

		[SerializeField]
		internal BoolSetting switchDoubleClick = new BoolSetting(appendlast: false);

		[SerializeField]
		internal BoolSetting autoReverseModes = new BoolSetting(appendlast: true);

		[SerializeField]
		internal BoolSetting reverseModifiesValues = new BoolSetting(appendlast: false);

		[SerializeField]
		internal BoolSetting animateInboundEdges = new BoolSetting(appendlast: false);

		[SerializeField]
		internal BoolSetting animateOutboundEdges = new BoolSetting(appendlast: true);

		[SerializeField]
		internal BoolSetting autoFrameLayer = new BoolSetting(appendlast: true);

		[SerializeField]
		internal BoolSetting displayLayerIndex = new BoolSetting(appendlast: true);

		[SerializeField]
		internal BoolSetting displayParameterType = new BoolSetting(appendlast: true);

		[SerializeField]
		internal BoolSetting capitalParameterIndicator = new BoolSetting(appendlast: false);

		[SerializeField]
		internal BoolSetting aw_active = new BoolSetting(appendlast: true);

		[SerializeField]
		internal BoolSetting aw_autoSwitchClip = new BoolSetting(appendlast: true);

		[SerializeField]
		internal BoolSetting aw_enablePropertyEditing = new BoolSetting(appendlast: true);

		[SerializeField]
		internal BoolSetting aw_enableGameObjectDND = new BoolSetting(appendlast: true);

		[SerializeField]
		internal BoolSetting aw_enableOverride = new BoolSetting(appendlast: true);

		[SerializeField]
		internal BoolSetting aw_warnPropertyMerge = new BoolSetting(appendlast: true);

		[SerializeField]
		internal BoolSetting graphBackgroundIsTexture = new BoolSetting(appendlast: false, ApplyGraphBackground);

		[SerializeField]
		internal BoolSetting cosmeticGraphActive = new BoolSetting(appendlast: false, ApplyGraphBackground);

		[SerializeField]
		internal BoolSetting cosmeticNodesActive = new BoolSetting(appendlast: false, RefreshGraph);

		[SerializeField]
		internal BoolSetting cosmeticTransitionsActive = new BoolSetting(appendlast: false, RefreshGraph);

		[SerializeField]
		internal BoolSetting hasPingedController = new BoolSetting(appendlast: false);

		[SerializeField]
		internal BoolSetting requiresStateRename = new BoolSetting(appendlast: true);

		[SerializeField]
		internal BoolSetting advancedQuickToggle = new BoolSetting(appendlast: false);

		[SerializeField]
		internal BoolSetting mergeQuickToggle = new BoolSetting(appendlast: true);

		[SerializeField]
		internal BoolSetting warnParameterConversion = new BoolSetting(appendlast: true);

		[SerializeField]
		internal BoolSetting displayCategoryView = new BoolSetting(appendlast: true, delegate
		{
			GetSettings().sortCategoryViewLayers.SetValue(excludeparam: false);
			layerViewType = LayerViewViewType.DefaultView;
		});

		[SerializeField]
		internal BoolSetting sortCategoryViewLayers = new BoolSetting(appendlast: true);

		[SerializeField]
		internal BoolSetting displayLayerCompactView = new BoolSetting(appendlast: true, delegate
		{
			GetSettings().layerCompactView.SetValue(excludeparam: false);
		});

		[SerializeField]
		internal BoolSetting layerCompactView = new BoolSetting(appendlast: false, UpdateLayerElementHeight);

		[SerializeField]
		internal FloatSetting anyStateNodeColor = new FloatSetting(2f, RefreshGraph);

		[SerializeField]
		internal FloatSetting entryStateNodeColor = new FloatSetting(3f, RefreshGraph);

		[SerializeField]
		internal FloatSetting exitStateNodeColor = new FloatSetting(6f, RefreshGraph);

		[SerializeField]
		internal FloatSetting machineStateNodeColor = new FloatSetting(0f, RefreshGraph);

		[SerializeField]
		internal FloatSetting normalStateNodeColor = new FloatSetting(0f, RefreshGraph);

		[SerializeField]
		internal FloatSetting defaultStateNodeColor = new FloatSetting(5f, RefreshGraph);

		[SerializeField]
		internal FloatSetting defaultLayerWeight = new FloatSetting(1f);

		[SerializeField]
		internal FloatSetting arrowLerpRatio = new FloatSetting(-0.5f);

		[SerializeField]
		internal VectorSetting defaultEntryPosition = new VectorSetting(50f, 120f);

		[SerializeField]
		internal VectorSetting defaultExitPosition = new VectorSetting(800f, 120f);

		[SerializeField]
		internal VectorSetting defaultAnyPosition = new VectorSetting(50f, 20f);

		[SerializeField]
		internal ColorSetting normalTransitionColor = new ColorSetting(1f, 1f, 1f);

		[SerializeField]
		internal ColorSetting entryTransitionColor = new ColorSetting(0.6f, 0.4f, 0f);

		[SerializeField]
		internal ColorSetting selectedTransitionColor = new ColorSetting(0.42f, 0.7f, 1f);

		[SerializeField]
		internal ColorSetting baseTransitionColor = new ColorSetting(0.5f, 0.5f, 0.5f);

		[SerializeField]
		internal ColorSetting gridBackgroundColor = new ColorSetting(0.1647f, 0.1647f, 0.16f, 1f, ApplyGraphBackground);

		[SerializeField]
		internal ColorSetting gridMinorLightColor = new ColorSetting(0f, 0f, 0f, 0.1f);

		[SerializeField]
		internal ColorSetting gridMajorLightColor = new ColorSetting(0f, 0f, 0f, 0.15f);

		[SerializeField]
		internal ColorSetting gridMinorDarkColor = new ColorSetting(0f, 0f, 0f, 0.18f);

		[SerializeField]
		internal ColorSetting gridMajorDarkColor = new ColorSetting(0f, 0f, 0f, 0.28f);

		[SerializeField]
		internal ColorSetting parameterLabelColor = new ColorSetting(0.7f, 0.7f, 0.7f);

		[SerializeField]
		internal ObjectReferenceSetting defaultLayerMask = new ObjectReferenceSetting(typeof(AvatarMask));

		[SerializeField]
		internal ObjectReferenceSetting graphBackgroundTexture = new ObjectReferenceSetting(typeof(Texture2D), "", 0L, ApplyGraphBackground);

		[SerializeField]
		internal StringSetting saveFolder = new StringSetting("Assets/DreadScripts/ControllerEditor/Generated Assets");

		[SerializeField]
		internal StringSetting lastAnimationPath = new StringSetting("Assets");

		[SerializeField]
		internal StringSetting lastAnimationName = new StringSetting("New Animation Clip");

		[SerializeField]
		internal StringSetting categoryBaseName = new StringSetting("Base");

		[SerializeField]
		internal StringSetting categoryDelimiter = new StringSetting("/");

		[SerializeField]
		internal EnumSetting parameterLabelFontStyle = EnumSetting.FromEnum(FontStyle.Normal, RebuildParameterLabelStyle);

		[SerializeField]
		internal EnumSetting stateCosmetics = EnumSetting.FromEnum(StateCosmeticOptions.all);

		[NonSerializedSetting]
		internal AnimatorState defaultState;

		[NonSerializedSetting]
		internal AnimatorStateTransition defaultTransition;

		[NonSerialized]
		internal static GUIStyle parameterLabelStyle;

		private static bool savingDisabled;

		private static bool pendingSave;

		private static bool deferred;

		private static FieldInfo[] nonSerializedSettingFields;

		private static EditorSettings instance;

		internal static Action onSettingsCleared;

		[SerializeField]
		internal StringSetting u_updateLink = new StringSetting();

		[SerializeField]
		internal StringSetting u_updateVersion = new StringSetting();

		[SerializeField]
		internal StringSetting u_updateMessage = new StringSetting();

		[SerializeField]
		internal StringSetting u_updateChangelog = new StringSetting();

		[SerializeField]
		internal StringSetting u_updateDay = new StringSetting();

		[SerializeField]
		internal StringSetting u_announcement = new StringSetting();

		[SerializeField]
		internal StringSetting u_announcementLink = new StringSetting();

		[SerializeField]
		internal StringSetting u_announcementLinkName = new StringSetting();

		[SerializeField]
		internal StringSetting u_announcementHiddenDate = new StringSetting();

		[SerializeField]
		internal BoolSetting u_updateHidden = new BoolSetting(appendlast: false);

		[SerializeField]
		internal BoolSetting u_announcementHidden = new BoolSetting(appendlast: false);

		[SerializeField]
		internal BoolSetting a_HasSucceededLastVerification = new BoolSetting(appendlast: false);

		internal static void RebuildParameterLabelStyle()
		{
			parameterLabelStyle = new GUIStyle(EditorUtils.styles().noteRight)
			{
				fontStyle = GetSettings().parameterLabelFontStyle.GetEnumValue<FontStyle>()
			};
		}

		internal StateCosmeticOptions GetStateCosmetics()
		{
			return stateCosmetics.GetEnumValue<StateCosmeticOptions>();
		}

		[SpecialName]
		internal static bool GetDeferred()
		{
			return deferred;
		}

		[SpecialName]
		internal static void SetDeferred(bool isitem)
		{
			bool num = deferred;
			deferred = isitem;
			if (num && !deferred && pendingSave)
			{
				SaveSettings();
			}
		}

		[SpecialName]
		internal static EditorSettings GetInstance()
		{
			if (instance == null)
			{
				LoadSettings();
			}
			return instance;
		}

		private EditorSettings()
		{
			nonSerializedSettingFields = (from m in typeof(EditorSettings).GetFields(BindingFlags.Instance | BindingFlags.NonPublic)
				where m.IsDefined(typeof(NonSerializedSettingAttribute), inherit: false)
				select m).ToArray();
		}

		internal static void SaveSettings()
		{
			pendingSave = false;
			if (!deferred)
			{
				if (savingDisabled)
				{
					return;
				}
				StringBuilder stringBuilder = new StringBuilder("MAIN[" + JsonUtility.ToJson(GetInstance()) + "]\u200b\u200b\u200b");
				FieldInfo[] array = nonSerializedSettingFields;
				foreach (FieldInfo fieldInfo in array)
				{
					try
					{
						string text = EditorJsonUtility.ToJson(fieldInfo.GetValue(GetInstance()));
						stringBuilder.Append(fieldInfo.Name + "[" + text + "]\u200b\u200b\u200b");
					}
					catch (Exception message)
					{
						UnityEngine.Debug.LogError(message);
					}
				}
				string value = stringBuilder.ToString();
				EditorPrefs.SetString("yOk0XCnENLMO6DIF8cYpSg==SettingsJSON", value);
			}
			else
			{
				pendingSave = true;
			}
		}

		private static void LoadSettings()
		{
			string text = string.Empty;
			if (EditorPrefs.HasKey("yOk0XCnENLMO6DIF8cYpSg==SettingsJSON"))
			{
				text = EditorPrefs.GetString("yOk0XCnENLMO6DIF8cYpSg==SettingsJSON", string.Empty);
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
				instance = JsonUtility.FromJson<EditorSettings>(value);
			}
			if (instance == null)
			{
				instance = new EditorSettings();
			}
			FieldInfo[] array = nonSerializedSettingFields;
			foreach (FieldInfo fieldInfo in array)
			{
				object obj = fieldInfo.GetValue(instance) ?? Activator.CreateInstance(fieldInfo.FieldType);
				if (dictionary.TryGetValue(fieldInfo.Name, out var value2))
				{
					EditorJsonUtility.FromJsonOverwrite(value2, obj);
				}
				fieldInfo.SetValue(instance, obj);
				if (fieldInfo.GetValue(instance) == null)
				{
					fieldInfo.SetValue(instance, Activator.CreateInstance(fieldInfo.FieldType));
				}
			}
		}

		internal static void PromptClearSettings()
		{
			if (EditorUtility.DisplayDialog("Clearing Settings", "Are you sure you want to clear the settings?", "Clear", "Cancel"))
			{
				ClearSettings();
			}
		}

		internal static void ClearSettings()
		{
			instance = new EditorSettings();
			FieldInfo[] array = nonSerializedSettingFields;
			foreach (FieldInfo fieldInfo in array)
			{
				fieldInfo.SetValue(instance, Activator.CreateInstance(fieldInfo.FieldType));
			}
			onSettingsCleared?.Invoke();
			SaveSettings();
		}
	}

	private static class BugReporter
	{
		internal struct ErrorInfo
		{
			internal string name;

			internal ushort id;

			internal ushort version;

			internal string exceptionMessage;
		}

		private static string solution;

		private static bool solutionComplete;

		private static bool responseReceived;

		private static bool solutionRequested;

		private static bool isFindingSolution;

		private static ErrorInfo? pendingError;

		private static ErrorInfo? currentContext;

		private static Action pendingAction;

		private static ushort _ParamAlgo;

		internal static bool skipErrorCapture;

		internal static readonly HashSet<ErrorInfo> handledErrors = new HashSet<ErrorInfo>();

		[SpecialName]
		private static float PublishReg()
		{
			return (float)(int)_ParamAlgo / 1f;
		}

		internal static void RunWithErrorCapture(Action var1, ushort flagssecond = 0, string third = "", ushort max_v2 = 0, bool useinfo3 = false, string first4 = "")
		{
			RunWithErrorCapture(var1, null, flagssecond, third, max_v2, useinfo3, first4);
		}

		internal static void RunWithErrorCapture(Action res, Action b, ushort pool_amount = 0, string v2 = "", ushort selection3_length = 0, bool isspec4 = false, string asset5 = "")
		{
			pendingAction = b;
			if (pool_amount > 0)
			{
				SetContext(pool_amount, v2, selection3_length);
			}
			try
			{
				res();
			}
			catch (Exception info)
			{
				if (!skipErrorCapture)
				{
					CaptureError(info, isspec4, asset5);
					CompilationPipeline.compilationStarted -= RunPendingAction;
					CompilationPipeline.compilationStarted += RunPendingAction;
					throw;
				}
				throw;
			}
		}

		private static void CaptureError(Exception info, bool isselection = false, string state = "")
		{
			if (!currentContext.HasValue || handledErrors.Contains(currentContext.Value))
			{
				return;
			}
			solution = string.Empty;
			solutionComplete = false;
			solutionRequested = false;
			responseReceived = false;
			pendingError = new ErrorInfo
			{
				name = currentContext.Value.name,
				id = currentContext.Value.id,
				version = currentContext.Value.version,
				exceptionMessage = info.Message
			};
			if (isselection)
			{
				switch (EditorUtility.DisplayDialogComplex("Error!", string.IsNullOrWhiteSpace(state) ? "An error has occurred! Do you want to try to find a solution for it?" : state, "Find Solution", "Close", "Ignore"))
				{
				case 0:
					handledErrors.Add(pendingError.Value);
					SetBugReporterOpen(ignoresetup: true);
					break;
				case 1:
					RunPendingAction(null);
					break;
				case 2:
					handledErrors.Add(pendingError.Value);
					RunPendingAction(null);
					break;
				}
			}
		}

		internal static void DrawErrorPrompt(bool isvar1 = true)
		{
			if (!HasPendingError())
			{
				return;
			}
			using (new GUILayout.HorizontalScope())
			{
				GUILayout.Label(EditorUtils.contents().error, EditorUtils.styles().iconButton);
				GUILayout.Label("An error has occurred! Do you want to report it?", EditorStyles.boldLabel);
				if (EditorUtils.Button("Ignore"))
				{
					HandlePendingError(isinstance: false);
				}
				if (EditorUtils.Button("Find Solution"))
				{
					HandlePendingError(isinstance: true);
				}
			}
			if (isvar1)
			{
				EditorUtils.Separator();
			}
		}

		internal static bool HasPendingError()
		{
			if (pendingError.HasValue)
			{
				if (handledErrors.Contains(pendingError.Value))
				{
					pendingError = null;
					return false;
				}
				return true;
			}
			return false;
		}

		internal static void SetContext(ushort num_ident, string ivk = "", ushort dir_count = 0)
		{
			currentContext = new ErrorInfo
			{
				id = num_ident,
				name = ivk,
				version = dir_count
			};
		}

		internal static void Reset()
		{
			solution = string.Empty;
			solutionComplete = false;
			skipErrorCapture = false;
			_ParamAlgo = 0;
			currentContext = null;
		}

		internal static void DrawBugReporter()
		{
			SetBugReporterOpen(isLicensed && pendingError.HasValue);
			if (!solutionRequested)
			{
				solutionRequested = true;
				isFindingSolution = true;
				List<(string, string)> list = BuildRequestFields("findsolution", new(string, string)[4]
				{
					("bug_id", pendingError.Value.id.ToString()),
					("bug_version", pendingError.Value.version.ToString()),
					("bug_name", pendingError.Value.name),
					("bug_exception", Uri.EscapeUriString(pendingError.Value.exceptionMessage))
				});
				AppendRequestHash(list);
				SendServerCommand(BuildJsonObject(list.ToArray())).HandleTask(delegate(JsonObject response)
				{
					bool flag = response.Item("success");
					string text = response.Item("message");
					responseReceived = true;
					if (!string.IsNullOrWhiteSpace(text))
					{
						Log(text, flag ? CustomLogType.Regular : CustomLogType.Warning);
					}
					solution = response.Item("solution");
					solutionComplete = response.Item("complete");
				}, UnityEngine.Debug.LogException, null, null, delegate
				{
					isFindingSolution = false;
					RepaintOpenWindowsDelayed();
				});
			}
			DrawPanelHeader(isFindingSolution ? "Finding a solution..." : "Bug Reporter", "If you have found a bug, please report it here!\nNote that the report is not anonymous. Abuse may result in blacklisting.");
			using (new GUILayout.VerticalScope(EditorStyles.helpBox))
			{
				if (!isFindingSolution)
				{
					if (!responseReceived)
					{
						using (new GUILayout.HorizontalScope(EditorStyles.helpBox))
						{
							GUILayout.Label(EditorUtils.contents().error, EditorUtils.styles().iconButton);
							using (new GUIColorScope(GUIColorScope.ColoringType.FG, EditorUtils.errorColor))
							{
								GUILayout.Label("There was an issue contacting the server for a solution.");
							}
						}
						if (EditorUtils.Button("Cancel"))
						{
							SetBugReporterOpen(ignoresetup: false);
						}
						return;
					}
					if (!string.IsNullOrWhiteSpace(solution))
					{
						if (solutionComplete)
						{
							using (new GUIColorScope(GUIColorScope.ColoringType.FG, EditorUtils.validColor))
							{
								GUILayout.Label("Solution Found!");
							}
						}
						else
						{
							using (new GUIColorScope(GUIColorScope.ColoringType.FG, EditorUtils.warningColor))
							{
								GUILayout.Label("Known issue! Details:");
							}
						}
						EditorGUILayout.Space();
						EditorGUILayout.SelectableLabel(solution, GUI.skin.label, GUILayout.ExpandHeight(expand: false));
						if (EditorUtils.Button("Ok"))
						{
							SetBugReporterOpen(ignoresetup: false);
						}
						return;
					}
					using (new GUIColorScope(GUIColorScope.ColoringType.FG, EditorUtils.warningColor))
					{
						GUILayout.Label("No solution Found! Please write the steps to reproduce this issue below:");
					}
					unusedLicensingText = EditorGUILayout.TextArea(unusedLicensingText, GUILayout.MinHeight(54f));
					if (!string.IsNullOrWhiteSpace(unusedLicensingText) && unusedLicensingText.Length > 2000)
					{
						unusedLicensingText = unusedLicensingText.Substring(0, 2000);
					}
					if (!string.IsNullOrWhiteSpace(solution))
					{
						return;
					}
					using (new GUILayout.HorizontalScope())
					{
						if (EditorUtils.Button("Cancel", GUILayout.ExpandWidth(expand: false)))
						{
							SetBugReporterOpen(ignoresetup: false);
						}
						using (new EditorGUI.DisabledScope(unusedLicensingFlag))
						{
							if (!EditorUtils.Button("Report Issue"))
							{
								return;
							}
							List<(string, string)> list2 = BuildRequestFields("reportbug", new(string, string)[5]
							{
								("bug_id", pendingError.Value.id.ToString()),
								("bug_version", pendingError.Value.version.ToString()),
								("bug_name", pendingError.Value.name),
								("bug_exception", pendingError.Value.exceptionMessage),
								("feedback", Uri.EscapeUriString(unusedLicensingText))
							});
							AppendRequestHash(list2);
							unusedLicensingFlag = true;
							SendServerCommand(BuildJsonObject(list2.ToArray())).HandleTask(delegate(JsonObject response)
							{
								bool flag = response.Item("success");
								string text = response.Item("message");
								if (!string.IsNullOrEmpty(text))
								{
									Log(text, flag ? CustomLogType.Regular : CustomLogType.Warning);
								}
							}, UnityEngine.Debug.LogException, null, null, delegate
							{
								SetBugReporterOpen(ignoresetup: false);
								unusedLicensingFlag = false;
								RepaintOpenWindowsDelayed();
							});
							return;
						}
					}
				}
				if (EditorUtils.Button("Cancel", EditorStyles.toolbarButton))
				{
					SetBugReporterOpen(ignoresetup: false);
				}
			}
		}

		internal static void HandlePendingError(bool isinstance)
		{
			if (HasPendingError() && pendingError.HasValue)
			{
				if (handledErrors.Contains(pendingError.Value))
				{
					pendingError = null;
				}
				SetBugReporterOpen(isinstance);
				handledErrors.Add(pendingError.Value);
			}
		}

		internal static void RunPendingAction(object res)
		{
			if (pendingError.HasValue && pendingAction != null)
			{
				RunWithErrorCapture(pendingAction, pendingError.Value.id, pendingError.Value.name, pendingError.Value.version);
			}
			pendingAction = null;
			CompilationPipeline.compilationStarted -= RunPendingAction;
		}
	}

	private sealed class ProcessRunner
	{
		private readonly ProcessStartInfo startInfo;

		private Process process;

		private readonly Action<string> onOutput;

		private readonly Action onFailure;

		private readonly bool reportFailureAsOutput;

		private string output;

		private bool callbackInvoked;

		internal bool isCompleted;

		private bool succeeded;

		internal ProcessRunner(string var1, Action<string> col, bool isfield = false, bool containscol2 = false, Action token3 = null)
		{
			startInfo = new ProcessStartInfo(isfield ? "cmd.exe" : "powershell.exe")
			{
				CreateNoWindow = true,
				UseShellExecute = false,
				RedirectStandardInput = false,
				RedirectStandardOutput = true,
				Arguments = "/c " + var1
			};
			string folderPath = Environment.GetFolderPath(Environment.SpecialFolder.System);
			startInfo.WorkingDirectory = folderPath;
			if (!isfield)
			{
				string text = Path.Combine(folderPath, "WindowsPowerShell", "v1.0");
				if (Directory.Exists(text))
				{
					startInfo.WorkingDirectory = text;
				}
			}
			onOutput = col;
			onFailure = token3;
			reportFailureAsOutput = containscol2;
		}

		internal void Run()
		{
			output = string.Empty;
			succeeded = false;
			isCompleted = false;
			callbackInvoked = false;
			process = new Process();
			process.StartInfo = startInfo;
			process.Start();
			try
			{
				do
				{
					output = process.StandardOutput.ReadToEnd();
				}
				while (string.IsNullOrEmpty(output) && !process.HasExited);
				succeeded = true;
				InvokeCallback();
			}
			catch (Exception ex)
			{
				succeeded = false;
				output = "Failure! Exception: " + ex.Message + "\n" + ex.StackTrace;
				process?.Close();
				process?.Dispose();
				InvokeCallback();
			}
			process.WaitForExit();
		}

		private void InvokeCallback()
		{
			if (callbackInvoked)
			{
				return;
			}
			callbackInvoked = true;
			try
			{
				string text = output.ToString();
				if (string.IsNullOrWhiteSpace(text))
				{
					text = "Missing";
				}
				if (succeeded || reportFailureAsOutput)
				{
					onOutput(text);
				}
				else
				{
					onFailure?.Invoke();
				}
			}
			finally
			{
				isCompleted = true;
			}
		}
	}

	[DefaultMember("Item")]
	internal readonly struct JsonObject
	{
		private readonly string raw;

		private readonly Dictionary<string, JsonValue> values;

		internal readonly bool isEmpty;

		private static object PushState;

		internal JsonObject(string i)
		{
			raw = i;
			MatchCollection matchCollection = Regex.Matches(i, "\"(.*?)\":(?:(?:\"(.*?)\")|(?:(.*?)[,}]))");
			int count = matchCollection.Count;
			if (count == 0)
			{
				isEmpty = true;
				values = null;
				return;
			}
			isEmpty = false;
			values = new Dictionary<string, JsonValue>();
			for (int j = 0; j < count; j++)
			{
				Match match = matchCollection[j];
				string value = match.Groups[1].Value;
				string value2 = match.Groups[2].Value;
				if (string.IsNullOrWhiteSpace(value2))
				{
					value2 = match.Groups[3].Value;
				}
				if (!string.IsNullOrEmpty(value))
				{
					values[value] = new JsonValue(value2);
				}
			}
		}

		[SpecialName]
		internal JsonValue Item(string ident)
		{
			values.TryGetValue(ident, out var value);
			return value;
		}

		public override string ToString()
		{
			return raw;
		}

		public string ToString(bool explicitinit)
		{
			if (explicitinit)
			{
				StringBuilder stringBuilder = new StringBuilder();
				stringBuilder.AppendLine("{");
				foreach (KeyValuePair<string, JsonValue> value in values)
				{
					stringBuilder.AppendLine($"{value.Key}: {value.Value},");
				}
				stringBuilder.Append("}");
				return stringBuilder.ToString();
			}
			return ToString();
		}

		internal static bool PrepareState()
		{
			return PushState == null;
		}
	}

	internal readonly struct JsonValue
	{
		internal readonly string raw;

		internal readonly string stringValue;

		internal readonly bool boolValue;

		internal readonly float floatValue;

		internal readonly bool hasValue;

		internal static object PrintState;

		internal JsonValue(string last)
		{
			raw = last;
			hasValue = true;
			if (last.Length <= 1)
			{
				stringValue = last;
			}
			else if (!last.StartsWith("\"") || !last.EndsWith("\""))
			{
				stringValue = last;
			}
			else
			{
				stringValue = ((last.Length == 2) ? string.Empty : last.Substring(1, last.Length - 2));
			}
			boolValue = stringValue == "true";
			float.TryParse(stringValue, out floatValue);
		}

		public override string ToString()
		{
			return stringValue;
		}

		public static implicit operator string(JsonValue var1)
		{
			return var1.stringValue;
		}

		public static implicit operator bool(JsonValue key)
		{
			return key.boolValue;
		}

		public static implicit operator float(JsonValue key)
		{
			return key.floatValue;
		}

		internal static bool ResolveState()
		{
			return PrintState == null;
		}
	}

	internal enum CustomLogType
	{
		Regular,
		Warning,
		Error
	}

	private enum ControllerAction
	{
		ReplaceParameter,
		RemoveParameter,
		Copy,
		TagCurrentLayerWith,
		RemoveLayersWithTag,
		RemoveTag
	}

	private enum ActionMode
	{
		CurrentController,
		LayersTaggedWith,
		CurrentLayer,
		CurrentStatemachine
	}

	private enum MoveMode
	{
		CurrentController,
		LayersTaggedWith,
		CurrentLayer
	}

	private enum MoveDestination
	{
		Controller,
		CurrentController
	}

	private enum FloatModes
	{
		Greater = 3,
		Less
	}

	private enum IntModes
	{
		Greater = 3,
		Less = 4,
		Equals = 6,
		NotEqual = 7
	}

	private enum BoolModes
	{
		True = 1,
		False
	}

	internal static class MotionEmbedMenu
	{
		[MenuItem("CONTEXT/AnimatorState/Motion/Embed", true)]
		private static bool ValidateEmbed(MenuCommand item)
		{
			return CanEmbed(item.context as AnimatorState);
		}

		[MenuItem("CONTEXT/AnimatorState/Motion/Embed")]
		private static void EmbedMotion(MenuCommand res)
		{
			EmbedMotion(res.context as AnimatorState);
		}

		private static bool CanEmbed(AnimatorState instance)
		{
			if (instance != null && instance.motion != null)
			{
				return !IsEmbedded(instance.motion);
			}
			return false;
		}

		private static void EmbedMotion(AnimatorState setup)
		{
			if (!CanEmbed(setup))
			{
				return;
			}
			Motion motion = setup.motion;
			if (!IsEmbedded(motion) || EditorUtility.DisplayDialog("Caution", "The motion is already embedded into another controller. Do you want to move it anyway?", "Continue", "Cancel"))
			{
				string assetPath = AssetDatabase.GetAssetPath(setup);
				if (!string.IsNullOrEmpty(assetPath))
				{
					RemoveFromAsset(motion);
					AssetDatabase.AddObjectToAsset(motion, assetPath);
					motion.hideFlags |= HideFlags.HideInHierarchy;
					EditorUtility.SetDirty(motion);
					EditorSceneManager.MarkAllScenesDirty();
				}
			}
		}

		[MenuItem("CONTEXT/AnimatorState/Motion/Extract", true)]
		private static bool ValidateExtract(MenuCommand config)
		{
			return CanExtract(config.context as AnimatorState);
		}

		private static bool CanExtract(AnimatorState i)
		{
			if (i != null && i.motion != null)
			{
				return IsEmbedded(i.motion);
			}
			return false;
		}

		[MenuItem("CONTEXT/AnimatorState/Motion/Extract")]
		private static void ExtractMotion(MenuCommand first)
		{
			ExtractMotion(first.context as AnimatorState);
		}

		private static void ExtractMotion(AnimatorState asset)
		{
			if (CanExtract(asset))
			{
				Motion motion = asset.motion;
				RemoveFromAsset(motion);
				string path = Path.GetDirectoryName(AssetDatabase.GetAssetPath(asset)) + "/" + SanitizeFileName(motion.name) + ".anim";
				AssetDatabase.CreateAsset(motion, path);
				motion.hideFlags &= ~HideFlags.HideInHierarchy;
				EditorUtility.SetDirty(motion);
				EditorSceneManager.MarkAllScenesDirty();
				AssetDatabase.Refresh();
			}
		}

		private static void RemoveFromAsset(Motion var1)
		{
			string assetPath = AssetDatabase.GetAssetPath(var1);
			if (!string.IsNullOrEmpty(assetPath))
			{
				bool num = AssetDatabase.LoadAllAssetsAtPath(assetPath).Length == 1;
				AssetDatabase.RemoveObjectFromAsset(var1);
				if (num)
				{
					AssetDatabase.DeleteAsset(assetPath);
				}
			}
		}

		[MenuItem("CONTEXT/AnimatorState/Motion/Rename", true)]
		private static bool ValidateRename(MenuCommand ident)
		{
			AnimatorState animatorState = ident.context as AnimatorState;
			if (!(animatorState != null))
			{
				return false;
			}
			return animatorState.motion != null;
		}

		[MenuItem("CONTEXT/AnimatorState/Motion/Rename")]
		private static void RenameMotion(MenuCommand res)
		{
			AnimatorState animatorState = res.context as AnimatorState;
			if (!(animatorState == null) && !(animatorState.motion == null))
			{
				RenameMotion(animatorState.motion);
			}
		}

		private static void RenameMotion(Motion setup)
		{
			if (setup == null)
			{
				return;
			}
			MotionRenamerWindow window = EditorWindow.GetWindow<MotionRenamerWindow>(utility: true, "Motion Rename");
			window.motions.Add(setup);
			if (window.motions.Count != 1)
			{
				return;
			}
			window.newName = setup.name;
			EditorWindow[] array = Resources.FindObjectsOfTypeAll<EditorWindow>();
			foreach (EditorWindow editorWindow in array)
			{
				if (editorWindow != null && editorWindow.GetType().Name == "InspectorWindow")
				{
					Vector2 position = editorWindow.position.position + new Vector2(0f, 50f);
					Vector2 size = (window.maxSize = (window.minSize = new Vector2(300f, 50f)));
					window.position = new Rect(position, size);
					break;
				}
			}
		}

		internal static string SanitizeFileName(string init)
		{
			string text = Regex.Escape(new string(Path.GetInvalidFileNameChars()));
			if (!string.IsNullOrEmpty(init))
			{
				return Regex.Replace(init, "[" + text + "]", "-");
			}
			return "Unnamed";
		}

		internal static bool IsEmbedded(UnityEngine.Object spec)
		{
			string assetPath = AssetDatabase.GetAssetPath(spec);
			if (!string.IsNullOrEmpty(assetPath))
			{
				if (AssetDatabase.LoadAllAssetsAtPath(assetPath).Length <= 1)
				{
					return false;
				}
				return AssetDatabase.LoadMainAssetAtPath(assetPath) != spec;
			}
			return false;
		}

		internal static string GenerateUniqueName(string info, string cont)
		{
			cont = SanitizeFileName(cont);
			string directoryName = Path.GetDirectoryName(info);
			string extension = Path.GetExtension(info);
			if (!Directory.Exists(directoryName))
			{
				Directory.CreateDirectory(directoryName);
				AssetDatabase.ImportAsset(directoryName);
			}
			return Path.GetFileNameWithoutExtension(AssetDatabase.GenerateUniqueAssetPath(directoryName + "/" + cont + extension));
		}
	}

	internal static class HarmonyPatchManager
	{
		internal struct PatchSwapEntry
		{
			internal readonly MethodInfo triggerMethod;

			internal readonly MethodInfo triggerPatch;

			internal readonly MethodInfo targetMethod;

			internal readonly MethodInfo prefix;

			internal readonly MethodInfo postfix;

			internal readonly MethodInfo transpiler;

			internal static object ConnectProduct;

			internal PatchSwapEntry(MethodInfo asset, MethodInfo selection, MethodInfo field, MethodInfo ord2 = null, MethodInfo first3 = null, MethodInfo key4 = null)
			{
				triggerMethod = asset;
				triggerPatch = selection;
				targetMethod = field;
				prefix = ord2;
				postfix = first3;
				transpiler = key4;
			}

			internal static bool ViewProduct()
			{
				return ConnectProduct == null;
			}
		}

		internal delegate void RefAction<T>(ref T arg);

		internal delegate void RefAction<T, TT>(ref T arg1, ref TT arg2);

		internal delegate void RefAction<T, TT, T3>(ref T arg1, ref TT arg2, ref T3 arg3);

		internal delegate void RefAction<T, TT, T3, G>(ref T arg1, ref TT arg2, ref T3 arg3, ref G arg4);

		internal delegate void RefAction<T, TT, T3, G, GG>(ref T arg1, ref TT arg2, ref T3 arg3, ref G arg4, ref GG arg5);

		internal delegate void RefAction<T, TT, T3, G, GG, A>(ref T arg1, ref TT arg2, ref T3 arg3, ref G arg4, ref GG arg5, ref A arg6);

		internal delegate AA RefFunc<T, TT, T3, G, GG, A, out AA>(ref T arg1, ref TT arg2, ref T3 arg3, ref G arg4, ref GG arg5, ref A arg6);

		internal delegate A RefFunc<T, TT, T3, G, GG, out A>(ref T arg1, ref TT arg2, ref T3 arg3, ref G arg4, ref GG arg5);

		internal delegate GG RefFunc<T, TT, T3, G, out GG>(ref T arg1, ref TT arg2, ref T3 arg3, ref G arg4);

		internal delegate G RefFunc<T, TT, T3, out G>(ref T arg1, ref TT arg2, ref T3 arg3);

		internal delegate T3 RefFunc<T, TT, out T3>(ref T arg1, ref TT arg2);

		internal delegate TT RefFunc<T, out TT>(ref T arg);

		internal delegate void OutAction<T>(out T arg);

		internal delegate void OutAction<T, TT>(out T arg1, out TT arg2);

		internal delegate void OutAction<T, TT, T3>(out T arg1, out TT arg2, out T3 arg3);

		internal delegate void OutAction<T, TT, T3, G>(out T arg1, out TT arg2, out T3 arg3, out G arg4);

		internal delegate void OutAction<T, TT, T3, G, GG>(out T arg1, out TT arg2, out T3 arg3, out G arg4, out GG arg5);

		internal delegate void OutAction<T, TT, T3, G, GG, A>(out T arg1, out TT arg2, out T3 arg3, out G arg4, out GG arg5, out A arg6);

		internal delegate AA OutFunc<T, TT, T3, G, GG, A, out AA>(out T arg1, out TT arg2, out T3 arg3, out G arg4, out GG arg5, out A arg6);

		internal delegate A OutFunc<T, TT, T3, G, GG, out A>(out T arg1, out TT arg2, out T3 arg3, out G arg4, out GG arg5);

		internal delegate GG OutFunc<T, TT, T3, G, out GG>(out T arg1, out TT arg2, out T3 arg3, out G arg4);

		internal delegate G OutFunc<T, TT, T3, out G>(out T arg1, out TT arg2, out T3 arg3);

		internal delegate T3 OutFunc<T, TT, out T3>(out T arg1, out TT arg2);

		internal delegate TT OutFunc<T, out TT>(out T arg);

		internal delegate void ValValRefRefAction<T, TT, T3, G>(T arg1, TT arg2, ref T3 arg3, ref G arg4);

		internal delegate void RefValAction<T, in TT>(ref T arg1, TT arg2);

		internal delegate void ValRefAction<in T, TT>(T arg1, ref TT arg2);

		internal delegate void ValOutAction<in T, TT>(T arg1, out TT arg2);

		internal delegate void ValValOutAction<in T, in TT, T3>(T arg1, TT arg2, out T3 arg3);

		internal delegate void ValOutValAction<in T, TT, in T3>(T arg1, out TT arg2, T3 arg3);

		[Serializable]
		[CompilerGenerated]
		private sealed class _003C_003Ec
		{
			public static readonly _003C_003Ec candidateMapper = new _003C_003Ec();

			public static Func<ParameterInfo, Type> m_ProductMapper;

			public static Func<ParameterInfo, Type> m_ExpressionMapper;

			public static Action systemMapper;

			public static Func<Task> m_WorkerMapper;

			internal Type FindTests(ParameterInfo p)
			{
				return p.ParameterType;
			}

			internal Type ExcludeTests(ParameterInfo p)
			{
				return p.ParameterType;
			}

			internal async Task InitTests()
			{
				await Task.Delay(4000);
				EditorUtils.DelayCall(delegate
				{
					try
					{
						RetryPatching();
					}
					catch (Exception exception)
					{
						UnityEngine.Debug.LogException(exception);
					}
					finally
					{
						retryPending = false;
					}
				});
			}

			internal void VisitTests()
			{
				try
				{
					RetryPatching();
				}
				catch (Exception exception)
				{
					UnityEngine.Debug.LogException(exception);
				}
				finally
				{
					retryPending = false;
				}
			}
		}

		internal static Dictionary<string, Harmony> harmonyInstances;

		private static Dictionary<string, PatchSwapEntry> deferredPatches = new Dictionary<string, PatchSwapEntry>();

		internal static bool m_BroadcasterAlgo;

		internal static bool patchingFailed;

		internal static bool retryPending;

		internal static bool warningHidden;

		internal static bool hasRetried;

		internal static string patchErrorLog;

		internal static readonly (Action, bool)[] patchAppliers = new(Action, bool)[1] { (InitializeEditorIntegration, false) };

		[SpecialName]
		internal static Harmony defaultHarmony()
		{
			return GetHarmony("com.dreadscripts.controllereditor.tool");
		}

		[CallbackMethod(0)]
		internal static void ApplyPatches()
		{
			for (int i = 0; i < patchAppliers.Length; i++)
			{
				(Action, bool) tuple = patchAppliers[i];
				var (item, _) = tuple;
				if (!tuple.Item2)
				{
					patchAppliers[i] = (item, true);
					patchAppliers[i].Item1();
				}
			}
		}

		[ControllerCallback(0)]
		internal static void RemoveAllPatches()
		{
			if (harmonyInstances != null)
			{
				foreach (KeyValuePair<string, Harmony> harmonyInstance in harmonyInstances)
				{
					harmonyInstance.Value.UnpatchAll(harmonyInstance.Key);
				}
				harmonyInstances.Clear();
			}
			for (int i = 0; i < patchAppliers.Length; i++)
			{
				(Action, bool) tuple = patchAppliers[i];
				var (item, _) = tuple;
				if (tuple.Item2)
				{
					patchAppliers[i] = (item, false);
				}
			}
		}

		internal static void PatchByName(string value, string token, MethodInfo comp = null, MethodInfo instance2 = null, MethodInfo res3 = null, string init4 = "")
		{
			Type type = EditorUtils.FindType(value);
			if (type == null)
			{
				Log("Couldn't find patch target type:\n" + value, CustomLogType.Error);
			}
			else
			{
				PatchByName(type, token, comp, instance2, res3);
			}
		}

		internal static void PatchByName(Type init, string selection, MethodInfo util = null, MethodInfo second2 = null, MethodInfo token3 = null, string task4 = "")
		{
			Patch(AccessTools.GetDeclaredMethods(init).First((MethodInfo m) => m.Name == selection), util, second2, token3);
		}

		internal static void PatchByParameterType(Type first, Type caller, string pool, MethodInfo col2 = null, MethodInfo task3 = null, MethodInfo t4 = null, string def5 = "")
		{
			Patch(AccessTools.GetDeclaredMethods(first).First((MethodInfo m) => m.Name == pool && m.GetParameters().Any((ParameterInfo p) => p.ParameterType == caller)), col2, task3, t4);
		}

		internal static void PatchBySignature(Type spec, Type[] cfg, string temp, MethodInfo first2 = null, MethodInfo def3 = null, MethodInfo cust4 = null, string def5 = "")
		{
			Patch(AccessTools.GetDeclaredMethods(spec).First((MethodInfo m) => m.Name == temp && m.GetParameters().Select(_003C_003Ec.candidateMapper.FindTests).SequenceEqual(cfg)), first2, def3, cust4);
		}

		internal static void Patch(MethodInfo i, MethodInfo col = null, MethodInfo comp = null, MethodInfo ident2 = null, string second3 = "")
		{
			try
			{
				HarmonyMethod prefix = ((col != null) ? new HarmonyMethod(col) : null);
				HarmonyMethod postfix = ((comp != null) ? new HarmonyMethod(comp) : null);
				HarmonyMethod transpiler = ((ident2 != null) ? new HarmonyMethod(ident2) : null);
				GetHarmony(second3).Patch(i, prefix, postfix, transpiler);
			}
			catch (Exception ex)
			{
				patchingFailed = true;
				patchErrorLog = patchErrorLog + ex.Message + "\n";
			}
		}

		internal static void PatchFirstConstructor(Type info, MethodInfo ord = null, MethodInfo comp = null, MethodInfo cust2 = null, string col3 = "")
		{
			PatchConstructor(AccessTools.GetDeclaredConstructors(info).First(), ord, comp, cust2, col3);
		}

		internal static void PatchConstructorBySignature(Type task, Type[] map, MethodInfo third = null, MethodInfo t2 = null, MethodInfo caller3 = null, string connection4 = "")
		{
			PatchConstructor(AccessTools.GetDeclaredConstructors(task).First((ConstructorInfo c) => c.GetParameters().Select(_003C_003Ec.candidateMapper.ExcludeTests).SequenceEqual(map)), third, t2, caller3, connection4);
		}

		internal static void PatchConstructor(ConstructorInfo key, MethodInfo col = null, MethodInfo state = null, MethodInfo counter2 = null, string pol3 = "")
		{
			try
			{
				HarmonyMethod prefix = ((col != null) ? new HarmonyMethod(col) : null);
				HarmonyMethod postfix = ((state != null) ? new HarmonyMethod(state) : null);
				HarmonyMethod transpiler = ((counter2 != null) ? new HarmonyMethod(counter2) : null);
				GetHarmony(pol3).Patch(key, prefix, postfix, transpiler);
			}
			catch (Exception ex)
			{
				patchingFailed = true;
				patchErrorLog = patchErrorLog + ex.Message + "\n";
			}
		}

		internal static void RegisterDeferredPatch(string key, Type ivk, string tag, MethodInfo visitor2, Type key3, string token4, MethodInfo reference5 = null, MethodInfo last6 = null, MethodInfo x7 = null)
		{
			MethodInfo cust = AccessTools.GetDeclaredMethods(ivk).First((MethodInfo m) => m.Name == tag);
			MethodInfo cfg = AccessTools.GetDeclaredMethods(key3).First((MethodInfo m) => m.Name == token4);
			RegisterDeferredPatch(key, cust, visitor2, cfg, reference5, last6, x7);
		}

		internal static void RegisterDeferredPatch(string reference, MethodInfo cust, MethodInfo c, MethodInfo cfg2, MethodInfo res3 = null, MethodInfo ivk4 = null, MethodInfo ident5 = null)
		{
			PatchSwapEntry value = new PatchSwapEntry(cust, c, cfg2, res3, ivk4, ident5);
			deferredPatches[reference] = value;
			try
			{
				defaultHarmony().Patch(cust, null, new HarmonyMethod(c));
			}
			catch (Exception exception)
			{
				UnityEngine.Debug.LogException(exception);
			}
		}

		internal static void ApplyDeferredPatch(string config)
		{
			PatchSwapEntry patchSwapEntry = deferredPatches[config];
			defaultHarmony().Unpatch(patchSwapEntry.triggerMethod, patchSwapEntry.triggerPatch);
			Patch(patchSwapEntry.targetMethod, patchSwapEntry.prefix, patchSwapEntry.postfix, patchSwapEntry.transpiler);
		}

		internal static void DrawPatchWarning()
		{
			if (!patchingFailed || warningHidden)
			{
				return;
			}
			using (new GUILayout.HorizontalScope(GUI.skin.box))
			{
				if (!hasRetried && !retryPending)
				{
					retryPending = true;
					Task.Run(async delegate
					{
						await Task.Delay(4000);
						EditorUtils.DelayCall(delegate
						{
							try
							{
								RetryPatching();
							}
							catch (Exception exception)
							{
								UnityEngine.Debug.LogException(exception);
							}
							finally
							{
								retryPending = false;
							}
						});
					});
				}
				GUILayout.Label(new GUIContent(EditorUtils.contents().invalidPattern)
				{
					tooltip = "This may happen if there were special characters in the project's path.\n\nSimple error log:\n" + patchErrorLog
				}, EditorUtils.styles().iconButton, GUILayout.Width(18f));
				GUILayout.Label("Patching not fully successful. Some functions/patches may be missing.", GUILayout.ExpandWidth(expand: false));
				if (retryPending)
				{
					GUILayout.Label("Retrying...", GUILayout.ExpandWidth(expand: false));
				}
				GUILayout.FlexibleSpace();
				if (hasRetried)
				{
					if (EditorUtils.Button("Hide", EditorStyles.toolbarButton, GUILayout.ExpandWidth(expand: false)))
					{
						warningHidden = true;
					}
					if (EditorUtils.Button("Retry", EditorStyles.toolbarButton, GUILayout.ExpandWidth(expand: false)))
					{
						RetryPatching();
					}
				}
			}
		}

		private static void RetryPatching()
		{
			hasRetried = true;
			RemoveAllPatches();
			patchingFailed = false;
			m_BroadcasterAlgo = false;
			InitializeEditorIntegration();
		}

		private static Harmony GetHarmony(string v)
		{
			if (!string.IsNullOrWhiteSpace(v))
			{
				if (harmonyInstances == null)
				{
					harmonyInstances = new Dictionary<string, Harmony>();
				}
				if (!harmonyInstances.TryGetValue(v, out var value))
				{
					value = new Harmony(v);
					harmonyInstances.Add(v, value);
				}
				return value;
			}
			return defaultHarmony();
		}

		internal static MethodInfo MethodOf(Action spec)
		{
			return spec.Method;
		}

		internal static MethodInfo MethodOf<T>(Action<T> instance)
		{
			return instance.Method;
		}

		internal static MethodInfo MethodOf<T, TT>(Action<T, TT> var1)
		{
			return var1.Method;
		}

		internal static MethodInfo MethodOf<T, TT, T3>(Action<T, TT, T3> res)
		{
			return res.Method;
		}

		internal static MethodInfo MethodOf<T, TT, T3, G>(Action<T, TT, T3, G> reference)
		{
			return reference.Method;
		}

		internal static MethodInfo MethodOf<T, TT, T3, G, GG>(Action<T, TT, T3, G, GG> value)
		{
			return value.Method;
		}

		internal static MethodInfo MethodOf<T, TT, T3, G, GG, A>(Action<T, TT, T3, G, GG, A> task)
		{
			return task.Method;
		}

		internal static MethodInfo MethodOf<T, TT, T3, G, GG, A, AA>(Func<T, TT, T3, G, GG, A, AA> res)
		{
			return res.Method;
		}

		internal static MethodInfo MethodOf<T, TT, T3, G, GG, A>(Func<T, TT, T3, G, GG, A> asset)
		{
			return asset.Method;
		}

		internal static MethodInfo MethodOf<T, TT, T3, G, GG>(Func<T, TT, T3, G, GG> asset)
		{
			return asset.Method;
		}

		internal static MethodInfo MethodOf<T, TT, T3, G>(Func<T, TT, T3, G> reference)
		{
			return reference.Method;
		}

		internal static MethodInfo MethodOf<T, TT, T3>(Func<T, TT, T3> spec)
		{
			return spec.Method;
		}

		internal static MethodInfo MethodOf<T, TT>(Func<T, TT> res)
		{
			return res.Method;
		}

		internal static MethodInfo MethodOf<T>(Func<T> task)
		{
			return task.Method;
		}

		internal static MethodInfo MethodOf<T>(RefAction<T> var1)
		{
			return var1.Method;
		}

		internal static MethodInfo MethodOf<T, TT>(RefAction<T, TT> item)
		{
			return item.Method;
		}

		internal static MethodInfo MethodOf<T, TT, T3>(RefAction<T, TT, T3> v)
		{
			return v.Method;
		}

		internal static MethodInfo MethodOf<T, TT, T3, G>(RefAction<T, TT, T3, G> task)
		{
			return task.Method;
		}

		internal static MethodInfo MethodOf<T, TT, T3, G, GG>(RefAction<T, TT, T3, G, GG> instance)
		{
			return instance.Method;
		}

		internal static MethodInfo MethodOf<T, TT, T3, G, GG, A>(RefAction<T, TT, T3, G, GG, A> var1)
		{
			return var1.Method;
		}

		internal static MethodInfo MethodOf<T, TT, T3, G, GG, A, AA>(RefFunc<T, TT, T3, G, GG, A, AA> first)
		{
			return first.Method;
		}

		internal static MethodInfo MethodOf<T, TT, T3, G, GG, A>(RefFunc<T, TT, T3, G, GG, A> reference)
		{
			return reference.Method;
		}

		internal static MethodInfo MethodOf<T, TT, T3, G, GG>(RefFunc<T, TT, T3, G, GG> init)
		{
			return init.Method;
		}

		internal static MethodInfo MethodOf<T, TT, T3, G>(RefFunc<T, TT, T3, G> init)
		{
			return init.Method;
		}

		internal static MethodInfo MethodOf<T, TT, T3>(RefFunc<T, TT, T3> instance)
		{
			return instance.Method;
		}

		internal static MethodInfo MethodOf<T, TT>(RefFunc<T, TT> key)
		{
			return key.Method;
		}

		internal static MethodInfo MethodOf<T>(OutAction<T> task)
		{
			return task.Method;
		}

		internal static MethodInfo MethodOf<T, TT>(OutAction<T, TT> var1)
		{
			return var1.Method;
		}

		internal static MethodInfo MethodOf<T, TT, T3>(OutAction<T, TT, T3> v)
		{
			return v.Method;
		}

		internal static MethodInfo MethodOf<T, TT, T3, G>(OutAction<T, TT, T3, G> config)
		{
			return config.Method;
		}

		internal static MethodInfo MethodOf<T, TT, T3, G, GG>(OutAction<T, TT, T3, G, GG> var1)
		{
			return var1.Method;
		}

		internal static MethodInfo MethodOf<T, TT, T3, G, GG, A>(OutAction<T, TT, T3, G, GG, A> res)
		{
			return res.Method;
		}

		internal static MethodInfo MethodOf<T, TT, T3, G, GG, A, AA>(OutFunc<T, TT, T3, G, GG, A, AA> last)
		{
			return last.Method;
		}

		internal static MethodInfo MethodOf<T, TT, T3, G, GG, A>(OutFunc<T, TT, T3, G, GG, A> i)
		{
			return i.Method;
		}

		internal static MethodInfo MethodOf<T, TT, T3, G, GG>(OutFunc<T, TT, T3, G, GG> spec)
		{
			return spec.Method;
		}

		internal static MethodInfo MethodOf<T, TT, T3, G>(OutFunc<T, TT, T3, G> item)
		{
			return item.Method;
		}

		internal static MethodInfo MethodOf<T, TT, T3>(OutFunc<T, TT, T3> v)
		{
			return v.Method;
		}

		internal static MethodInfo MethodOf<T, TT>(OutFunc<T, TT> key)
		{
			return key.Method;
		}

		internal static MethodInfo MethodOf<T, TT, T3, G>(ValValRefRefAction<T, TT, T3, G> res)
		{
			return res.Method;
		}

		internal static MethodInfo MethodOf<T, TT>(RefValAction<T, TT> item)
		{
			return item.Method;
		}

		internal static MethodInfo MethodOf<T, TT>(ValRefAction<T, TT> ident)
		{
			return ident.Method;
		}

		internal static MethodInfo MethodOf<T, TT>(ValOutAction<T, TT> asset)
		{
			return asset.Method;
		}

		internal static MethodInfo MethodOf<T, TT, T3>(ValValOutAction<T, TT, T3> def)
		{
			return def.Method;
		}

		internal static MethodInfo MethodOf<T, TT, T3>(ValOutValAction<T, TT, T3> info)
		{
			return info.Method;
		}
	}

	private enum LayerViewViewType
	{
		DefaultView,
		CategoryByName,
		CategoryByTag
	}

	private class LayerPathNode
	{
		internal readonly string name;

		internal readonly int depth;

		internal readonly string fullPath;

		internal readonly List<LayerPathNode> children = new List<LayerPathNode>();

		internal readonly List<LayerIndexEntry> layers = new List<LayerIndexEntry>();

		internal LayerPathNode baseCategoryNode;

		[SpecialName]
		internal string CategoryPath()
		{
			return StripRootPrefix(fullPath);
		}

		internal LayerPathNode(string v, string result, int dirPtr = 0)
		{
			name = v;
			depth = dirPtr;
			fullPath = result;
		}

		internal LayerPathNode AddLayer(string key, UnityEditor.Animations.AnimatorControllerLayer selection, int positionc)
		{
			LayerIndexEntry res = new LayerIndexEntry(selection, positionc);
			AddEntry(res);
			string[] array = SplitCategoryPath(key);
			string text = array[0];
			string text2 = string.Join(GetCategoryDelimiter(), array, 1, array.Length - 1);
			LayerPathNode layerPathNode = FindNode(text);
			if (layerPathNode == null && !text2.IsNullOrWhiteSpace())
			{
				layerPathNode = new LayerPathNode(text, fullPath + GetCategoryDelimiter() + text, depth + 1);
				children.Add(layerPathNode);
			}
			if (text2.IsNullOrEmpty())
			{
				layerPathNode?.AddEntry(res);
				if (layerPathNode != GetOrCreateBaseCategory())
				{
					GetOrCreateBaseCategory().AddEntry(res);
				}
				return layerPathNode;
			}
			return layerPathNode.AddLayer(text2, selection, positionc);
		}

		internal void AddEntry(LayerIndexEntry res)
		{
			if (layers.All((LayerIndexEntry l) => l.layerIndex != res.layerIndex))
			{
				layers.Add(res);
			}
		}

		internal LayerPathNode FindClosest(string info)
		{
			string[] array = SplitCategoryPath(info);
			LayerPathNode layerPathNode = this;
			string[] array2 = array;
			foreach (string def in array2)
			{
				LayerPathNode layerPathNode2 = layerPathNode.FindNode(def);
				if (layerPathNode2 == null)
				{
					break;
				}
				layerPathNode = layerPathNode2;
			}
			return layerPathNode;
		}

		internal LayerPathNode FindNode(string def)
		{
			string[] array = SplitCategoryPath(def);
			string m_CreatorMapper = array[0];
			string text = ((array.Length <= 1) ? "" : string.Join(GetCategoryDelimiter(), array, 1, array.Length - 1));
			LayerPathNode layerPathNode = children.FirstOrDefault((LayerPathNode c) => c.name == m_CreatorMapper);
			if (layerPathNode != null)
			{
				if (!string.IsNullOrEmpty(text))
				{
					return layerPathNode.FindNode(text);
				}
				return layerPathNode;
			}
			return null;
		}

		internal LayerPathNode GetOrCreateBaseCategory()
		{
			if (baseCategoryNode == null)
			{
				baseCategoryNode = FindNode(GetCategoryBaseName());
				if (baseCategoryNode == null)
				{
					children.Add(baseCategoryNode = new LayerPathNode(GetCategoryBaseName(), fullPath + GetCategoryDelimiter() + GetCategoryBaseName(), depth + 1));
				}
				return baseCategoryNode;
			}
			return baseCategoryNode;
		}

		internal void WalkPath(string param, Action<LayerPathNode> selection, bool isres = true)
		{
			if (isres)
			{
				selection(this);
			}
			if (param.IsNullOrEmpty())
			{
				return;
			}
			string[] array = param.Split(new char[1] { '/' });
			LayerPathNode layerPathNode = this;
			string[] array2 = array;
			foreach (string def in array2)
			{
				layerPathNode = layerPathNode.FindNode(def);
				if (layerPathNode != null)
				{
					selection(layerPathNode);
					continue;
				}
				break;
			}
		}

		private static string StripRootPrefix(string item)
		{
			return Regex.Replace(item, "^Root" + Regex.Escape(GetCategoryDelimiter()) + "?", "");
		}
	}

	private struct LayerIndexEntry
	{
		internal readonly UnityEditor.Animations.AnimatorControllerLayer layer;

		internal readonly int layerIndex;

		private static object NewProduct;

		internal LayerIndexEntry(UnityEditor.Animations.AnimatorControllerLayer value, int next_cfg)
		{
			layer = value;
			layerIndex = next_cfg;
		}

		public static implicit operator UnityEditor.Animations.AnimatorControllerLayer(LayerIndexEntry asset)
		{
			return asset.layer;
		}

		internal static bool LoginProduct()
		{
			return NewProduct == null;
		}
	}

	internal class ControllerEditorWindow : EditorWindow
	{
		private enum NodeColor
		{
			Grey,
			Blue,
			Aqua,
			Green,
			Yellow,
			Orange,
			Red
		}

		internal static Animator targetAnimator;

		internal static bool alwaysUseTargetAnimator;

		private static int selectedTab;

		private static readonly string[] tabLabels = new string[2] { "Behaviours & Cosmetics", "Defaults" };

		private static int selectedDefaultsTab;

		private static readonly string[] defaultsTabLabels = new string[3] { "Transition", "State", "Other" };

		private static readonly string[] emptyDropdownOptions = Array.Empty<string>();

		private static SerializedObject stateObject;

		private static SerializedProperty stateName;

		private static SerializedProperty stateSpeed;

		private static SerializedProperty stateCycleOffset;

		private static SerializedProperty stateIkOnFeet;

		private static SerializedProperty stateWriteDefaults;

		private static SerializedProperty stateMirror;

		private static SerializedProperty stateSpeedParameterActive;

		private static SerializedProperty stateMirrorParameterActive;

		private static SerializedProperty stateCycleOffsetParameterActive;

		private static SerializedProperty stateTimeParameterActive;

		private static SerializedProperty stateMotion;

		private static SerializedProperty stateTag;

		private static SerializedProperty stateSpeedParameter;

		private static SerializedProperty stateMirrorParameter;

		private static SerializedProperty stateCycleOffsetParameter;

		private static SerializedProperty stateTimeParameter;

		private static SerializedObject transitionObject;

		private static SerializedProperty transitionSolo;

		private static SerializedProperty transitionMute;

		private static SerializedProperty transitionDuration;

		private static SerializedProperty transitionOffset;

		private static SerializedProperty transitionExitTime;

		private static SerializedProperty transitionHasExitTime;

		private static SerializedProperty transitionHasFixedDuration;

		private static SerializedProperty transitionInterruptionSource;

		private static SerializedProperty transitionOrderedInterruption;

		private static SerializedProperty transitionCanTransitionToSelf;

		private static bool initialized;

		private static Vector2 scrollPosition;

		private static bool animationWindowExpanded;

		private static bool animatorWindowExpanded;

		private static bool layersExpanded;

		private static bool parametersExpanded;

		private static bool typeIndicatorExpanded;

		private static bool nodesExpanded;

		private static bool transitionsExpanded;

		private static bool graphColorsExpanded;

		private static bool nodeColorsExpanded;

		private static bool defaultLayerOptionsExpanded;

		private static bool colorsExpanded;

		private static bool transitionColorsExpanded;

		[SpecialName]
		internal static bool IsProSkin()
		{
			return EditorGUIUtility.isProSkin;
		}

		[MenuItem("DreadTools/Controller Editor/Settings", false, 4950)]
		internal static void ShowWindow()
		{
			EditorWindow.GetWindow<ControllerEditorWindow>(utility: false, "Controller Editor Settings", focus: true);
		}

		private void OnGUI()
		{
			if (DrawLicenseGate(this))
			{
				scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition);
				selectedTab = GUILayout.Toolbar(selectedTab, tabLabels, "toolbarbutton");
				switch (selectedTab)
				{
				case 0:
					DrawBehavioursAndCosmeticsTab();
					break;
				case 1:
					DrawDefaultsTab();
					break;
				}
				EditorUtils.Separator();
				DrawLicenseHolderInfo();
				DrawToolFooter();
				EditorUtils.dreadBanner.DrawFitted(this);
				EditorGUILayout.EndScrollView();
			}
		}

		private static void DrawBehavioursAndCosmeticsTab()
		{
			using (new GUILayout.VerticalScope(GUI.skin.box))
			{
				using (new GUILayout.HorizontalScope())
				{
					animationWindowExpanded = EditorGUILayout.Foldout(animationWindowExpanded, "Animation Window");
					GUILayout.FlexibleSpace();
					using (new GUIColorScope(GUIColorScope.ColoringType.BG, GetSettings().aw_active, Color.green, Color.grey))
					{
						GetSettings().aw_active.SetValue(EditorUtils.ToggleButton(GetSettings().aw_active, GetSettings().aw_active ? "Enabled" : "Disabled"));
					}
				}
				if (animationWindowExpanded)
				{
					using (new EditorGUI.DisabledScope(!GetSettings().aw_active))
					{
						using (new IndentedLayoutScope())
						{
							using (new GUILayout.HorizontalScope())
							{
								EditorGUI.BeginChangeCheck();
								GetSettings().aw_enableOverride.Draw(new GUIContent("Overriding", "Allows you to explicitly set the controller for selecting clips, and explicitly set the root to change what the paths are relative to."), null);
								if (EditorGUI.EndChangeCheck())
								{
									SetOverrideAnimationController(null);
									overrideAnimationRoot = null;
									overrideAnimationRootActive = false;
								}
								GetSettings().aw_enablePropertyEditing.Draw(new GUIContent("Edit Property", "Allows you to drag and drop objects to properties and to edit the properties of the curves with right-click context menu."), null);
							}
							using (new GUILayout.HorizontalScope())
							{
								GetSettings().aw_enableGameObjectDND.Draw(new GUIContent("Drag & Drop", "Allows you to drag and drop GameObjects to the animation window to add them as a new curve."), null);
								GetSettings().aw_autoSwitchClip.Draw(new GUIContent("Auto-Switch Clip", "Automatically switch the clip in the animation window when selecting a state."), null);
							}
							using (new GUILayout.HorizontalScope())
							{
								GetSettings().aw_warnPropertyMerge.Draw(new GUIContent("Property Merge Log", "Warn in the console when merging properties through property modification."), null);
							}
						}
					}
				}
			}
			using (new GUILayout.VerticalScope(GUI.skin.box))
			{
				using (new FoldoutScope(ref animatorWindowExpanded, "Animator Window"))
				{
					if (!animatorWindowExpanded)
					{
						return;
					}
					using (new GUILayout.VerticalScope(GUI.skin.box))
					{
						using (new FoldoutScope(ref layersExpanded, "Layers"))
						{
							if (layersExpanded)
							{
								GetSettings().categoryBaseName.Draw("Uncategorized Name".ToContent("Name of the category for layers without a category."), true, true, null);
								GetSettings().categoryDelimiter.Draw("Category Delimiter".ToContent("The character used to separate categories in the layer view."), true, true, null);
								using (new GUILayout.HorizontalScope())
								{
									GetSettings().displayCategoryView.Draw("Category View".ToContent("Displays options to view layers in categories."), null);
									GetSettings().displayLayerCompactView.Draw("Compact View".ToContent("Displays a button to view layers in a compact manner."), null);
								}
								using (new GUILayout.HorizontalScope())
								{
									GetSettings().displayLayerIndex.Draw(new GUIContent("Layer Index", "Shows a small number on the layer's GUI for the layer's index in the list of layers."), null);
									GetSettings().autoFrameLayer.Draw(new GUIContent("Auto-Frame Layer", "Upon selecting a layer, automatically frame the statemachine. Behaviour is similar to pressing 'A' after clicking the graph."), null);
								}
							}
						}
					}
					using (new GUILayout.VerticalScope(GUI.skin.box))
					{
						using (new FoldoutScope(ref parametersExpanded, "Parameters"))
						{
							if (parametersExpanded)
							{
								using (new GUILayout.HorizontalScope())
								{
									typeIndicatorExpanded = EditorGUILayout.Foldout(typeIndicatorExpanded, "Type Indicator");
									GUILayout.FlexibleSpace();
									using (new GUIColorScope(GUIColorScope.ColoringType.BG, GetSettings().displayParameterType, Color.green, Color.grey))
									{
										GetSettings().displayParameterType.SetValue(EditorUtils.ToggleButton(GetSettings().displayParameterType, GetSettings().displayParameterType ? "Enabled" : "Disabled"));
									}
								}
								using (new EditorGUI.DisabledScope(!GetSettings().displayParameterType))
								{
									if (typeIndicatorExpanded)
									{
										using (new IndentedLayoutScope())
										{
											GetSettings().capitalParameterIndicator.Draw(new GUIContent("Capital Letters", "Changes 'f' to 'F' and 'i' to 'I'"), null);
											GetSettings().parameterLabelFontStyle.DrawEnumPopup<FontStyle>(new GUIContent("Font style", "The font style of the parameter indicators."), ismap: false, null, Array.Empty<GUILayoutOption>());
											GetSettings().parameterLabelColor.Draw(new GUIContent("Font Color", "The color of the parameter indicators. Supports Alpha."), true);
										}
									}
								}
							}
						}
					}
					using (new GUILayout.VerticalScope(GUI.skin.box))
					{
						using (new FoldoutScope(ref transitionsExpanded, "Transitions"))
						{
							if (transitionsExpanded)
							{
								using (new GUILayout.HorizontalScope())
								{
									using (new GUILayout.VerticalScope())
									{
										GetSettings().autoReverseModes.Draw(new GUIContent("Auto Reverse Mode", "Reverse Transitions should also reverse the condition modes"), null);
										GetSettings().animateInboundEdges.Draw("Animate In Transitions".ToContent("Incoming transitions to selected states get animated."), null);
									}
									using (new GUILayout.VerticalScope())
									{
										GetSettings().reverseModifiesValues.Draw(new GUIContent("Reverse Adjusts Values", "Reversing a condition will also modify its values appropriately. Hold CTRL to temporarily flip this setting while reversing"), null);
										GetSettings().animateOutboundEdges.Draw("Animate Out Transitions".ToContent("Outgoing transitions from selected states get animated."), null);
									}
								}
								GetSettings().arrowLerpRatio.DrawSlider("Arrow Location".ToContent("Where the arrow exists on transitions."), -1f, 1f, true);
							}
						}
					}
					using (new GUILayout.VerticalScope(GUI.skin.box))
					{
						using (new FoldoutScope(ref nodesExpanded, "Nodes"))
						{
							if (nodesExpanded)
							{
								using (new GUILayout.HorizontalScope())
								{
									GetSettings().switchDoubleClick.Draw(new GUIContent("Alternate Double Click", "Switch Double click's behaviour on states. Ctrl Double Click will do the other behaviour"), null);
									GetSettings().stateCosmetics.DrawEnumPopup<EditorSettings.StateCosmeticOptions>("State Extras", hasreg: true, null, Array.Empty<GUILayoutOption>());
								}
							}
						}
					}
					using (new GUILayout.VerticalScope(GUI.skin.box))
					{
						using (new FoldoutScope(ref colorsExpanded, "Colors"))
						{
							if (!colorsExpanded)
							{
								return;
							}
							using (new GUILayout.VerticalScope(GUI.skin.box))
							{
								using (new GUILayout.HorizontalScope())
								{
									transitionColorsExpanded = EditorGUILayout.Foldout(transitionColorsExpanded, "Transition Colors");
									GUILayout.FlexibleSpace();
									bool value = GetSettings().cosmeticTransitionsActive.GetValue();
									string map = (value ? "Enabled" : "Disabled");
									using (new GUIColorScope(GUIColorScope.ColoringType.BG, value, Color.green, Color.grey))
									{
										GetSettings().cosmeticTransitionsActive.SetValue(EditorUtils.ToggleButton(value, map));
									}
								}
								using (new EditorGUI.DisabledScope(!GetSettings().cosmeticTransitionsActive))
								{
									if (transitionColorsExpanded)
									{
										using (new IndentedLayoutScope())
										{
											GetSettings().normalTransitionColor.Draw("Normal Transition", true);
											GetSettings().entryTransitionColor.Draw("Entry Transition", true);
											GetSettings().selectedTransitionColor.Draw("Selected Transition", true);
											GetSettings().baseTransitionColor.Draw("Base Transition", true);
										}
									}
								}
							}
							using (new GUILayout.VerticalScope(GUI.skin.box))
							{
								using (new GUILayout.HorizontalScope())
								{
									graphColorsExpanded = EditorGUILayout.Foldout(graphColorsExpanded, "Graph Colors");
									GUILayout.FlexibleSpace();
									bool value2 = GetSettings().cosmeticGraphActive.GetValue();
									string map2 = (value2 ? "Enabled" : "Disabled");
									using (new GUIColorScope(GUIColorScope.ColoringType.BG, value2, Color.green, Color.grey))
									{
										using (new EditorSettings.SettingsChangeScope(ApplyGraphBackground))
										{
											GetSettings().cosmeticGraphActive.SetValue(EditorUtils.ToggleButton(value2, map2));
										}
									}
								}
								using (new EditorGUI.DisabledScope(!GetSettings().cosmeticGraphActive))
								{
									if (graphColorsExpanded)
									{
										using (new IndentedLayoutScope())
										{
											using (new GUILayout.HorizontalScope())
											{
												if ((bool)GetSettings().graphBackgroundIsTexture)
												{
													GetSettings().graphBackgroundTexture.Draw("Background", false, GUILayout.Height(17f), GUILayout.ExpandWidth(expand: true));
												}
												else
												{
													GetSettings().gridBackgroundColor.Draw("Background", false);
												}
												GetSettings().graphBackgroundIsTexture.SetValue(EditorUtils.ToggleButton(GetSettings().graphBackgroundIsTexture, new GUIContent("T", "Use Texture"), GUI.skin.button, GUILayout.Width(18f), GUILayout.Height(18f)));
												if (EditorUtils.IconButton(EditorUtils.contents().reset))
												{
													if (!GetSettings().graphBackgroundIsTexture)
													{
														GetSettings().gridBackgroundColor.Reset();
													}
													else
													{
														GetSettings().graphBackgroundTexture.Reset();
													}
												}
											}
											if (!EditorGUIUtility.isProSkin)
											{
												GetSettings().gridMinorLightColor.Draw("Minor Line", true);
												GetSettings().gridMajorLightColor.Draw("Major Line", true);
											}
											else
											{
												GetSettings().gridMinorDarkColor.Draw("Minor Line", true);
												GetSettings().gridMajorDarkColor.Draw("Major Line", true);
											}
										}
									}
								}
							}
							using (new GUILayout.VerticalScope(GUI.skin.box))
							{
								using (new GUILayout.HorizontalScope())
								{
									nodeColorsExpanded = EditorGUILayout.Foldout(nodeColorsExpanded, "Node Colors");
									GUILayout.FlexibleSpace();
									bool value3 = GetSettings().cosmeticNodesActive.GetValue();
									string map3 = (value3 ? "Enabled" : "Disabled");
									using (new GUIColorScope(GUIColorScope.ColoringType.BG, value3, Color.green, Color.grey))
									{
										GetSettings().cosmeticNodesActive.SetValue(EditorUtils.ToggleButton(value3, map3));
									}
								}
								using (new EditorGUI.DisabledScope(!GetSettings().cosmeticNodesActive))
								{
									if (nodeColorsExpanded)
									{
										using (new IndentedLayoutScope())
										{
											DrawNodeColorField(GetSettings().normalStateNodeColor, "State Node");
											DrawNodeColorField(GetSettings().machineStateNodeColor, "Machine Node");
											DrawNodeColorField(GetSettings().defaultStateNodeColor, "Default Node");
											DrawNodeColorField(GetSettings().anyStateNodeColor, "AnyState Node");
											DrawNodeColorField(GetSettings().entryStateNodeColor, "Entry Node");
											DrawNodeColorField(GetSettings().exitStateNodeColor, "Exit Node");
											return;
										}
									}
								}
							}
						}
					}
				}
			}
		}

		private static void DrawDefaultsTab()
		{
			selectedDefaultsTab = GUILayout.Toolbar(selectedDefaultsTab, defaultsTabLabels, "toolbarbutton");
			EditorUtils.Separator();
			switch (selectedDefaultsTab)
			{
			case 0:
				DrawTransitionDefaults();
				break;
			case 1:
				DrawStateDefaults();
				break;
			case 2:
				DrawOtherDefaults();
				break;
			}
		}

		private static void DrawTransitionDefaults()
		{
			transitionObject.Update();
			using (new GUILayout.HorizontalScope())
			{
				GUILayout.FlexibleSpace();
				if (EditorUtils.Button(EditorUtils.contents().copy, GUI.skin.label, GUILayout.Width(20f), GUILayout.Height(20f)))
				{
					if (copiedTransitionSettings == null)
					{
						copiedTransitionSettings = new AnimatorStateTransition();
					}
					CopyTransitionSettings(GetSettings().defaultTransition, copiedTransitionSettings);
				}
				using (new EditorGUI.DisabledScope(!copiedTransitionSettings))
				{
					if (EditorUtils.Button(EditorUtils.contents().paste, GUI.skin.label, GUILayout.Width(20f), GUILayout.Height(20f)))
					{
						Undo.RecordObject(GetSettings().defaultTransition, "PasteSettings");
						CopyTransitionSettings(copiedTransitionSettings, GetSettings().defaultTransition);
					}
				}
				if (EditorUtils.Button(EditorUtils.contents().restoreDefaults, GUI.skin.label, GUILayout.Width(20f), GUILayout.Height(20f)) && EditorUtility.DisplayDialog("Restoring Default Settings", "Are you sure you want to restore the default settings?", "Restore", "Cancel"))
				{
					GetSettings().defaultTransition = new AnimatorStateTransition();
					RebuildTransitionSerializedObject();
					EditorSettings.SaveSettings();
				}
			}
			using (new GUILayout.HorizontalScope())
			{
				EditorGUILayout.PropertyField(transitionHasExitTime);
				using (new EditorGUI.DisabledScope(!transitionHasExitTime.boolValue))
				{
					EditorGUILayout.PropertyField(transitionExitTime);
				}
			}
			using (new GUILayout.HorizontalScope())
			{
				EditorGUILayout.PropertyField(transitionHasFixedDuration);
				EditorGUILayout.PropertyField(transitionDuration);
			}
			EditorGUILayout.PropertyField(transitionOffset);
			EditorGUILayout.PropertyField(transitionInterruptionSource);
			using (new GUILayout.HorizontalScope())
			{
				EditorGUILayout.PropertyField(transitionOrderedInterruption);
				EditorGUILayout.PropertyField(transitionMute);
			}
			using (new GUILayout.HorizontalScope())
			{
				EditorGUILayout.PropertyField(transitionCanTransitionToSelf);
				EditorGUILayout.PropertyField(transitionSolo);
			}
			bool hasModifiedProperties = transitionObject.hasModifiedProperties;
			transitionObject.ApplyModifiedProperties();
			if (hasModifiedProperties)
			{
				EditorSettings.SaveSettings();
			}
		}

		private static void DrawStateDefaults()
		{
			stateObject.Update();
			using (new GUILayout.HorizontalScope())
			{
				GUILayout.Label(EditorUtils.contents().animatorStates, GUILayout.Width(35f), GUILayout.Height(35f));
				using (new GUILayout.VerticalScope())
				{
					EditorGUILayout.PropertyField(stateName, new GUIContent(string.Empty));
					using (new GUILayout.HorizontalScope())
					{
						EditorGUIUtility.labelWidth = 35f;
						EditorGUILayout.PropertyField(stateTag);
						EditorGUIUtility.labelWidth = 0f;
						if (EditorUtils.Button(EditorUtils.contents().restoreDefaults, GUI.skin.label, GUILayout.Width(20f), GUILayout.Height(20f)) && EditorUtility.DisplayDialog("Restoring Default Settings", "Are you sure you want to restore the default settings?", "Restore", "Cancel"))
						{
							GetSettings().defaultState = new AnimatorState
							{
								name = "New State"
							};
							RebuildStateSerializedObject();
							EditorSettings.SaveSettings();
						}
					}
				}
			}
			EditorGUILayout.Space();
			EditorGUILayout.PropertyField(stateMotion);
			EditorGUILayout.PropertyField(stateSpeed);
			using (new GUILayout.HorizontalScope())
			{
				EditorGUI.indentLevel++;
				using (new EditorGUI.DisabledScope(!stateSpeedParameterActive.boolValue))
				{
					stateSpeedParameter.stringValue = EditorGUILayout.TextField("Multiplier", stateSpeedParameter.stringValue, "textfielddropdowntext");
				}
				EditorGUI.indentLevel--;
				using (new EditorGUI.DisabledScope(disabled: true))
				{
					EditorGUILayout.Popup(-1, emptyDropdownOptions, "textfielddropdown", GUILayout.Width(12f));
				}
				stateSpeedParameterActive.boolValue = EditorGUILayout.ToggleLeft("Parameter", stateSpeedParameterActive.boolValue, GUILayout.Width(90f));
			}
			using (new GUILayout.HorizontalScope())
			{
				if (!stateTimeParameterActive.boolValue)
				{
					GUILayout.Label("Normalized Time");
				}
				else
				{
					stateTimeParameter.stringValue = EditorGUILayout.TextField("Normalized Time", stateTimeParameter.stringValue, "textfielddropdowntext");
					using (new EditorGUI.DisabledScope(disabled: true))
					{
						EditorGUILayout.Popup(-1, emptyDropdownOptions, "textfielddropdown", GUILayout.Width(12f));
					}
				}
				stateTimeParameterActive.boolValue = EditorGUILayout.ToggleLeft("Parameter", stateTimeParameterActive.boolValue, GUILayout.Width(90f));
			}
			using (new GUILayout.HorizontalScope())
			{
				if (stateMirrorParameterActive.boolValue)
				{
					stateMirrorParameter.stringValue = EditorGUILayout.TextField("Mirror", stateMirrorParameter.stringValue, "textfielddropdowntext");
					using (new EditorGUI.DisabledScope(disabled: true))
					{
						EditorGUILayout.Popup(-1, emptyDropdownOptions, "textfielddropdown", GUILayout.Width(12f));
					}
				}
				else
				{
					EditorGUILayout.PropertyField(stateMirror);
				}
				stateMirrorParameterActive.boolValue = EditorGUILayout.ToggleLeft("Parameter", stateMirrorParameterActive.boolValue, GUILayout.Width(90f));
			}
			using (new GUILayout.HorizontalScope())
			{
				if (stateCycleOffsetParameterActive.boolValue)
				{
					stateCycleOffsetParameter.stringValue = EditorGUILayout.TextField("Cycle Offset", stateCycleOffsetParameter.stringValue, "textfielddropdowntext");
					using (new EditorGUI.DisabledScope(disabled: true))
					{
						EditorGUILayout.Popup(-1, emptyDropdownOptions, "textfielddropdown", GUILayout.Width(12f));
					}
				}
				else
				{
					stateCycleOffset.floatValue = EditorGUILayout.Slider("Cycle Offset", stateCycleOffset.floatValue, 0f, 1f);
				}
				stateCycleOffsetParameterActive.boolValue = EditorGUILayout.ToggleLeft("Parameter", stateCycleOffsetParameterActive.boolValue, GUILayout.Width(90f));
			}
			using (new GUILayout.HorizontalScope())
			{
				EditorGUILayout.PropertyField(stateWriteDefaults, new GUIContent("Write Defaults"));
				EditorGUILayout.PropertyField(stateIkOnFeet, new GUIContent("Foot IK"));
			}
			bool hasModifiedProperties = stateObject.hasModifiedProperties;
			stateObject.ApplyModifiedProperties();
			if (hasModifiedProperties)
			{
				EditorSettings.SaveSettings();
			}
		}

		private static void DrawOtherDefaults()
		{
			using (new GUILayout.HorizontalScope(GUI.skin.box))
			{
				targetAnimator = targetAnimator.ObjectField(new GUIContent("Targeted Animator", "The Animator that should be targeted by default when building Masks"), true);
				alwaysUseTargetAnimator = EditorUtils.ToggleButton(alwaysUseTargetAnimator, new GUIContent("Always Use"), GUILayout.Width(85f));
			}
			using (new GUILayout.VerticalScope(GUI.skin.box))
			{
				defaultLayerOptionsExpanded = EditorGUILayout.Foldout(defaultLayerOptionsExpanded, "Default Layer Options");
				if (defaultLayerOptionsExpanded)
				{
					using (new IndentedLayoutScope())
					{
						GetSettings().defaultLayerWeight.SetValue(EditorGUILayout.Slider("Default Layer Weight", GetSettings().defaultLayerWeight, 0f, 1f));
						GetSettings().defaultLayerMask.Draw("Default Layer Mask", false);
						using (new EditorGUILayout.HorizontalScope(GUI.skin.box))
						{
							GetSettings().defaultEntryPosition.DrawVector2Field("Entry Position");
						}
						using (new EditorGUILayout.HorizontalScope(GUI.skin.box))
						{
							GetSettings().defaultAnyPosition.DrawVector2Field("AnyState Position");
						}
						using (new EditorGUILayout.HorizontalScope(GUI.skin.box))
						{
							GetSettings().defaultExitPosition.DrawVector2Field("Exit Position");
						}
						using (new EditorGUI.DisabledScope(!ActiveStateMachine()))
						{
							if (EditorUtils.Button("Sample From Active StateMachine"))
							{
								GetSettings().defaultEntryPosition.SetValue(ActiveStateMachine().entryPosition);
								GetSettings().defaultAnyPosition.SetValue(ActiveStateMachine().anyStatePosition);
								GetSettings().defaultExitPosition.SetValue(ActiveStateMachine().exitPosition);
							}
						}
					}
				}
			}
			string value = EditorUtils.FolderField(GetSettings().saveFolder, "Generated Assets Path");
			if (!string.IsNullOrEmpty(value))
			{
				GetSettings().saveFolder.SetValue(value);
			}
		}

		private void OnEnable()
		{
			if (!initialized)
			{
				RebuildTransitionSerializedObject();
				RebuildStateSerializedObject();
				initialized = true;
			}
		}

		internal static void RebuildTransitionSerializedObject()
		{
			if (GetSettings().defaultTransition == null)
			{
				GetSettings().defaultTransition = new AnimatorStateTransition();
			}
			transitionObject = new SerializedObject(GetSettings().defaultTransition);
			transitionSolo = transitionObject.FindProperty("m_Solo");
			transitionMute = transitionObject.FindProperty("m_Mute");
			transitionDuration = transitionObject.FindProperty("m_TransitionDuration");
			transitionOffset = transitionObject.FindProperty("m_TransitionOffset");
			transitionExitTime = transitionObject.FindProperty("m_ExitTime");
			transitionHasExitTime = transitionObject.FindProperty("m_HasExitTime");
			transitionHasFixedDuration = transitionObject.FindProperty("m_HasFixedDuration");
			transitionInterruptionSource = transitionObject.FindProperty("m_InterruptionSource");
			transitionOrderedInterruption = transitionObject.FindProperty("m_OrderedInterruption");
			transitionCanTransitionToSelf = transitionObject.FindProperty("m_CanTransitionToSelf");
		}

		internal static void RebuildStateSerializedObject()
		{
			if (GetSettings().defaultState == null)
			{
				GetSettings().defaultState = new AnimatorState
				{
					name = "New State"
				};
			}
			stateObject = new SerializedObject(GetSettings().defaultState);
			stateName = stateObject.FindProperty("m_Name");
			if (stateName != null && (bool)GetSettings().requiresStateRename)
			{
				stateName.stringValue = "New State";
				GetSettings().requiresStateRename.SetValue(excludeparam: false);
				stateObject.ApplyModifiedPropertiesWithoutUndo();
			}
			stateSpeed = stateObject.FindProperty("m_Speed");
			stateCycleOffset = stateObject.FindProperty("m_CycleOffset");
			stateIkOnFeet = stateObject.FindProperty("m_IKOnFeet");
			stateWriteDefaults = stateObject.FindProperty("m_WriteDefaultValues");
			stateMirror = stateObject.FindProperty("m_Mirror");
			stateSpeedParameterActive = stateObject.FindProperty("m_SpeedParameterActive");
			stateMirrorParameterActive = stateObject.FindProperty("m_MirrorParameterActive");
			stateCycleOffsetParameterActive = stateObject.FindProperty("m_CycleOffsetParameterActive");
			stateTimeParameterActive = stateObject.FindProperty("m_TimeParameterActive");
			stateMotion = stateObject.FindProperty("m_Motion");
			stateTag = stateObject.FindProperty("m_Tag");
			stateSpeedParameter = stateObject.FindProperty("m_SpeedParameter");
			stateMirrorParameter = stateObject.FindProperty("m_MirrorParameter");
			stateCycleOffsetParameter = stateObject.FindProperty("m_CycleOffsetParameter");
			stateTimeParameter = stateObject.FindProperty("m_TimeParameter");
		}

		[CompilerGenerated]
		private static void DrawNodeColorField(EditorSettings.FloatSetting config, string attr)
		{
			using (new GUILayout.HorizontalScope())
			{
				config.SetValue((float)(NodeColor)(object)EditorGUILayout.EnumPopup(attr, (NodeColor)config.GetValue()));
				if (EditorUtils.Button(EditorUtils.contents().reset, EditorUtils.styles().tightLabel, GUILayout.Width(18f), GUILayout.Height(18f)))
				{
					config.Reset();
				}
			}
		}
	}

	internal class MotionRenamerWindow : EditorWindow
	{
		public List<Motion> motions = new List<Motion>();

		public string newName = "";

		private bool focusPending = true;

		public void OnGUI()
		{
			bool flag = false;
			string text = "Rename Field";
			GUI.SetNextControlName(text);
			newName = EditorGUILayout.TextField(newName);
			if (focusPending)
			{
				focusPending = false;
				GUI.FocusControl(text);
			}
			Event current = Event.current;
			if (current.isKey && (current.keyCode == KeyCode.Return || current.keyCode == KeyCode.KeypadEnter) && GUI.GetNameOfFocusedControl() == text)
			{
				flag = true;
				current.Use();
			}
			using (new GUILayout.HorizontalScope())
			{
				if (GUILayout.Button("Cancel"))
				{
					Close();
				}
				flag |= GUILayout.Button("Ok");
			}
			if (!flag)
			{
				return;
			}
			UnityEngine.Object[] objectsToUndo;
			UnityEngine.Object[] array = (objectsToUndo = motions.Where((Motion m) => m != null).Distinct().ToArray());
			Undo.RecordObjects(objectsToUndo, "Rename motion");
			StringBuilder stringBuilder = new StringBuilder();
			Motion[] array2 = (Motion[])array;
			foreach (Motion motion in array2)
			{
				if (!MotionEmbedMenu.IsEmbedded(motion))
				{
					if (motion.name != newName)
					{
						string text2 = motion.name;
						string assetPath = AssetDatabase.GetAssetPath(motion);
						string text3 = MotionEmbedMenu.GenerateUniqueName(assetPath, newName);
						if (newName != text3)
						{
							stringBuilder.AppendLine(text2 + " -> " + text3);
						}
						AssetDatabase.RenameAsset(assetPath, text3);
					}
				}
				else
				{
					motion.name = newName;
				}
				EditorUtility.SetDirty(motion);
				EditorSceneManager.MarkAllScenesDirty();
			}
			Close();
			if (stringBuilder.Length > 0)
			{
				EditorUtility.DisplayDialog("Motion Rename", $"The following clips are not embedded and have been renamed accordingly:\n{stringBuilder}", "Ok");
			}
		}

		public void OnLostFocus()
		{
			Close();
		}
	}

	internal class ParameterRenameWindow : DreadScripts.ControllerEditor.UtilityWindowBase<ParameterRenameWindow>
	{
		[CompilerGenerated]
		private sealed class _003C_003Ec__DisplayClass11_1
		{
			public string m_ProcMapper;

			internal bool PrepareTests(UnityEngine.AnimatorControllerParameter p2)
			{
				return p2.name != m_ProcMapper;
			}
		}

		private static readonly string[] writeDefaultsOptions = new string[3] { "No Change", "Force On", "Force Off" };

		internal UnityEditor.Animations.AnimatorController sourceController;

		internal UnityEditor.Animations.AnimatorController targetController;

		internal bool uniqueParameters = true;

		private int writeDefaultsMode;

		internal (UnityEngine.AnimatorControllerParameter, string)[] parameterRenames;

		internal override string DreadScripts_002EControllerEditor_002ECustomUtilityWindow_003CDreadScripts_002EControllerEditor_002EControllerEditor_002EParameterRenameWindow_003E_002Etitle => "Parameter Rename";

		internal static ParameterRenameWindow CreateFor(UnityEditor.Animations.AnimatorController def, UnityEditor.Animations.AnimatorController vis, bool acceptutil)
		{
			ParameterRenameWindow parameterRenameWindow = DreadScripts.ControllerEditor.UtilityWindowBase<ParameterRenameWindow>.Create();
			parameterRenameWindow.sourceController = def;
			parameterRenameWindow.targetController = vis;
			parameterRenameWindow.uniqueParameters = acceptutil;
			UnityEngine.AnimatorControllerParameter[] array = def.parameters.Where((UnityEngine.AnimatorControllerParameter p) => !EditorUtils.reservedAvatarParameters.Contains(p.name)).ToArray();
			int num = array.Length;
			parameterRenameWindow.parameterRenames = new(UnityEngine.AnimatorControllerParameter, string)[num];
			for (int num2 = 0; num2 < num; num2++)
			{
				parameterRenameWindow.parameterRenames[num2] = (array[num2], array[num2].name);
			}
			if (acceptutil)
			{
				for (int num3 = 0; num3 < num; num3++)
				{
					parameterRenameWindow.parameterRenames[num3].Item2 = parameterRenameWindow.MakeNameUnique(parameterRenameWindow.parameterRenames[num3].Item2, num3);
				}
			}
			return parameterRenameWindow;
		}

		internal override void DreadScripts_002EControllerEditor_002ECustomUtilityWindow_003CDreadScripts_002EControllerEditor_002EControllerEditor_002EParameterRenameWindow_003E_002EOnCustomGUI()
		{
			if (parameterRenames != null)
			{
				canConfirm = true;
				EditorGUI.BeginChangeCheck();
				using (new GUIColorScope(GUIColorScope.ColoringType.BG, uniqueParameters, Color.green, Color.grey))
				{
					uniqueParameters = EditorUtils.ToggleButton(uniqueParameters, "Unique Parameters", GUI.skin.button);
				}
				if (EditorGUI.EndChangeCheck())
				{
					for (int i = 0; i < parameterRenames.Length; i++)
					{
						parameterRenames[i].Item2 = MakeNameUnique(parameterRenames[i].Item2, i);
					}
				}
				for (int j = 0; j < parameterRenames.Length; j++)
				{
					using (new GUILayout.HorizontalScope(EditorStyles.helpBox))
					{
						GUILayout.Label(new GUIContent(TruncateMiddle(parameterRenames[j].Item1.name, 9, 5), parameterRenames[j].Item1.name), GUILayout.Width(125f));
						EditorGUI.BeginChangeCheck();
						parameterRenames[j].Item2 = EditorGUILayout.TextField(parameterRenames[j].Item2);
						if (EditorGUI.EndChangeCheck() && uniqueParameters)
						{
							parameterRenames[j].Item2 = MakeNameUnique(parameterRenames[j].Item2, j);
						}
						if (string.IsNullOrEmpty(parameterRenames[j].Item2))
						{
							canConfirm = false;
							GUILayout.Label(new GUIContent(EditorUtils.contents().warning.texture(), "Parameter must not be empty"), EditorUtils.styles().centeredIcon, GUILayout.ExpandWidth(expand: false));
						}
					}
				}
				using (new GUILayout.VerticalScope(EditorStyles.helpBox))
				{
					writeDefaultsMode = EditorGUILayout.Popup("Write Defaults", writeDefaultsMode, writeDefaultsOptions);
					return;
				}
			}
			Close();
		}

		internal override void OnCustomConfirm()
		{
			UnityEditor.Animations.AnimatorControllerLayer[] array = ImportTemplateLayers(sourceController, targetController, parameterRenames);
			if (writeDefaultsMode == 0)
			{
				return;
			}
			bool producerMapper = writeDefaultsMode == 1;
			UnityEditor.Animations.AnimatorControllerLayer[] array2 = array;
			for (int i = 0; i < array2.Length; i++)
			{
				array2[i].stateMachine.ForEachState(delegate(AnimatorState s)
				{
					s.writeDefaultValues = producerMapper;
					s.MarkDirty();
				});
			}
		}

		private string MakeNameUnique(string key, int remove_COUNTERAt)
		{
			string text = key;
			string text2;
			do
			{
				text2 = text;
				text = MakeParameterNameUnique(text, delegate(string s)
				{
					for (int i = 0; i < parameterRenames.Length; i++)
					{
						if (i != remove_COUNTERAt && parameterRenames[i].Item2 == s)
						{
							return false;
						}
					}
					return true;
				});
				text = MakeParameterNameUnique(text, delegate(string s)
				{
					_003C_003Ec__DisplayClass11_1 _003C_003Ec__DisplayClass11_ = new _003C_003Ec__DisplayClass11_1();
					_003C_003Ec__DisplayClass11_.m_ProcMapper = s;
					return targetController.parameters.All(_003C_003Ec__DisplayClass11_.PrepareTests);
				});
			}
			while (text2 != text);
			return text;
		}

		internal void ShowAt(Vector2 init)
		{
			ShowAt(init, CalculateWindowSize());
		}

		internal Vector2 CalculateWindowSize()
		{
			return new Vector2(350f, 60f + (float)parameterRenames.Length * (EditorGUIUtility.singleLineHeight + 7f));
		}
	}

	internal class QuickToggleWindow : DreadScripts.ControllerEditor.UtilityWindowBase<QuickToggleWindow>
	{
		[Serializable]
		[CompilerGenerated]
		private sealed class _003C_003Ec
		{
			public static readonly _003C_003Ec observerInitializer = new _003C_003Ec();

			public static Func<AnimatorState, bool> serverInitializer;

			public static Func<GameObject, ComponentQueue> m_ThreadInitializer;

			public static Action<DreadScripts.ControllerEditor.SearchablePickerPopup<string>.PickerEntry> policyInitializer;

			public static Func<string, string, bool> m_SerializerInitializer;

			public static Func<Component, Type> m_PageInitializer;

			public static Action<DreadScripts.ControllerEditor.SearchablePickerPopup<Type>.PickerEntry> _ResolverInitializer;

			public static Func<Type, object[]> predicateInitializer;

			public static Func<GameObject, ComponentQueue> rulesInitializer;

			public static Func<AnimatorState, bool> queueInitializer;

			public static Func<AnimatorState, bool> m_ErrorInitializer;

			public static Func<bool, bool> setterInitializer;

			public static Func<bool, bool> _ConnectionInitializer;

			internal bool SearchTests(AnimatorState s)
			{
				return s.motion as AnimationClip;
			}

			internal ComponentQueue RevertTests(GameObject o)
			{
				return new ComponentQueue(o);
			}

			internal void OrderProperty(DreadScripts.ControllerEditor.SearchablePickerPopup<string>.PickerEntry i)
			{
				GUILayout.Label(i.value);
			}

			internal bool CompareProperty(string p, string s)
			{
				return p.IndexOf(s, StringComparison.OrdinalIgnoreCase) >= 0;
			}

			internal Type SetProperty(Component c)
			{
				return c.GetType();
			}

			internal void PostProperty(DreadScripts.ControllerEditor.SearchablePickerPopup<Type>.PickerEntry item)
			{
				using (new GUILayout.HorizontalScope(EditorStyles.helpBox))
				{
					GUILayout.Label((GUIContent)item.FirstExtra(), GUILayout.Height(EditorGUIUtility.singleLineHeight));
				}
			}

			internal object[] SetupProperty(Type type)
			{
				return new object[1]
				{
					new GUIContent(image: EditorGUIUtility.ObjectContent(null, type).image ?? EditorGUIUtility.ObjectContent(null, typeof(MonoBehaviour)).image, text: type.Name, tooltip: type.AssemblyQualifiedName)
				};
			}

			internal ComponentQueue EnableProperty(GameObject o)
			{
				return new ComponentQueue(o);
			}

			internal bool PublishProperty(AnimatorState s)
			{
				return s.name.IndexOf("off", StringComparison.OrdinalIgnoreCase) >= 0;
			}

			internal bool PopProperty(AnimatorState s)
			{
				return s.name.IndexOf("on", StringComparison.OrdinalIgnoreCase) >= 0;
			}

			internal bool ComputeProperty(bool b)
			{
				return b;
			}

			internal bool MoveProperty(bool b)
			{
				return !b;
			}
		}

		[CompilerGenerated]
		private sealed class _003C_003Ec__DisplayClass18_0
		{
			public QuickToggleWindow m_ContextInitializer;

			internal void ConcatProperty()
			{
				m_ContextInitializer.targetList.DrawTitle("Target GameObjects", "The GameObjects that will be animated by the animation clip");
				GUILayout.FlexibleSpace();
				if (m_ContextInitializer.hasExistingClips && EditorUtils.Button(GetMergeQuickToggle() ? EditorUtils.contents().defaultMergeClip : EditorUtils.contents().defaultReplaceClip, EditorUtils.styles().iconButton, GUILayout.Width(20f), GUILayout.Height(20f)))
				{
					SetMergeQuickToggle(!GetMergeQuickToggle());
				}
				if (EditorUtils.Button(GetAdvancedQuickToggle() ? EditorUtils.contents().advancedMode : EditorUtils.contents().simpleMode, EditorUtils.styles().iconButton, GUILayout.Width(20f), GUILayout.Height(20f)))
				{
					SetAdvancedQuickToggle(!GetAdvancedQuickToggle());
				}
				m_ContextInitializer.targetList.DrawHeaderButtons(rejectv: false, writeattr: false);
			}

			internal void CallProperty(ReorderableList r)
			{
				m_ContextInitializer.targets.Add(new ComponentQueue());
			}

			internal void CancelProperty(Rect rect, int index, bool active, bool focused)
			{
				_003C_003Ec__DisplayClass18_1 _003C_003Ec__DisplayClass18_ = new _003C_003Ec__DisplayClass18_1();
				_003C_003Ec__DisplayClass18_.m_ConsumerInitializer = this;
				_003C_003Ec__DisplayClass18_._HelperInitializer = index;
				_003C_003Ec__DisplayClass18_.m_RecordInitializer = m_ContextInitializer.targets[_003C_003Ec__DisplayClass18_._HelperInitializer];
				Rect rect2 = rect.SliceLeft(GetAdvancedQuickToggle() ? 45 : 80, isfield: false, -1f, iscont3: false, isattr4: false);
				Rect rect3 = new Rect(rect2)
				{
					width = 20f,
					x = rect2.x + rect2.width - 20f
				};
				if (GetAdvancedQuickToggle())
				{
					Rect rect4 = rect.SliceLeft(40f, isfield: false, 45f, iscont3: false, isattr4: false);
					Rect rect5 = rect.SliceLeft(15f, isfield: false, 85f);
					rect4.height = 20f;
					bool flag = _003C_003Ec__DisplayClass18_.m_RecordInitializer.propertyNames.Length != 0;
					using (new EditorGUI.DisabledScope(!flag))
					{
						if (EditorGUI.DropdownButton(rect4, new GUIContent(_003C_003Ec__DisplayClass18_.m_RecordInitializer.PropertyName()), FocusType.Keyboard, EditorStyles.toolbarDropDown))
						{
							DreadScripts.ControllerEditor.SearchablePickerPopup<string> searchablePickerPopup = new DreadScripts.ControllerEditor.SearchablePickerPopup<string>("Property", _003C_003Ec__DisplayClass18_.m_RecordInitializer.propertyNames, _003C_003Ec.observerInitializer.OrderProperty, _003C_003Ec__DisplayClass18_.CountProperty);
							searchablePickerPopup.EnableSearch(_003C_003Ec.observerInitializer.CompareProperty);
							searchablePickerPopup.Show(rect4);
						}
					}
					_003C_003Ec__DisplayClass18_.m_RecordInitializer.value = EditorGUI.FloatField(rect5, _003C_003Ec__DisplayClass18_.m_RecordInitializer.value);
					EditorUtils.OverlayLabel(rect4, "Property", 180f, 15f, stripresult3: false);
					EditorUtils.OverlayLabel(rect5, "Value", 50f, 0f, stripresult3: false);
					if (!flag)
					{
						EditorUtils.OverlayLabel(rect4, "No Valid Properties", 145f);
					}
				}
				else
				{
					Rect position = rect.SliceLeft(20f, isfield: false, 80f);
					string text = (_003C_003Ec__DisplayClass18_.m_RecordInitializer.IsOn() ? "On" : "Off");
					using (new GUIColorScope(GUIColorScope.ColoringType.BG, _003C_003Ec__DisplayClass18_.m_RecordInitializer.IsOn(), Color.green, Color.red))
					{
						if (GUI.Button(position, text))
						{
							_003C_003Ec__DisplayClass18_.m_RecordInitializer.value = (_003C_003Ec__DisplayClass18_.m_RecordInitializer.IsOn() ? 0 : 1);
						}
					}
				}
				using (new EditorGUI.DisabledScope(!_003C_003Ec__DisplayClass18_.m_RecordInitializer.GameObject()))
				{
					if (GUI.Button(rect3, GUIContent.none, GUIStyle.none))
					{
						if (Event.current.button != 0)
						{
							_003C_003Ec__DisplayClass18_.m_RecordInitializer.Next(!GetSettings().advancedQuickToggle);
						}
						else
						{
							DreadScripts.ControllerEditor.SearchablePickerPopup<Type> searchablePickerPopup2 = new DreadScripts.ControllerEditor.SearchablePickerPopup<Type>("Target Type", new Type[1] { typeof(GameObject) }.Concat(_003C_003Ec__DisplayClass18_.m_RecordInitializer.components.Select(_003C_003Ec.observerInitializer.SetProperty)).Distinct().ToList(), _003C_003Ec.observerInitializer.PostProperty, _003C_003Ec__DisplayClass18_.DisableProperty);
							searchablePickerPopup2.SetExtraData(_003C_003Ec.observerInitializer.SetupProperty);
							if (!GetSettings().advancedQuickToggle)
							{
								DreadScripts.ControllerEditor.SearchablePickerPopup<Type>.PickerEntry[] entries = searchablePickerPopup2.entries;
								for (int i = 0; i < entries.Length; i++)
								{
									_003C_003Ec__DisplayClass18_2 _003C_003Ec__DisplayClass18_2 = new _003C_003Ec__DisplayClass18_2
									{
										interpreterInitializer = entries[i]
									};
									if (!ComponentQueue.toggleableTypes.Any(_003C_003Ec__DisplayClass18_2.AddProperty))
									{
										_003C_003Ec__DisplayClass18_2.interpreterInitializer.isVisible = false;
									}
								}
							}
							searchablePickerPopup2.Show(rect3);
						}
						Event.current.Use();
					}
				}
				UnityEngine.Object target = _003C_003Ec__DisplayClass18_.m_RecordInitializer.target;
				EditorGUI.BeginChangeCheck();
				target = EditorGUI.ObjectField(rect2, target, typeof(GameObject), allowSceneObjects: true);
				if (EditorGUI.EndChangeCheck())
				{
					if (!target)
					{
						_003C_003Ec__DisplayClass18_.m_RecordInitializer.GameObject(null);
					}
					else if (target is GameObject def)
					{
						_003C_003Ec__DisplayClass18_.m_RecordInitializer.GameObject(def);
					}
					else if (target is Component component)
					{
						_003C_003Ec__DisplayClass18_.m_RecordInitializer.GameObject(component.gameObject);
					}
				}
				if ((bool)_003C_003Ec__DisplayClass18_.m_RecordInitializer.GameObject())
				{
					EditorGUI.DropdownButton(rect3, GUIContent.none, FocusType.Passive, EditorUtils.styles().dropDownButton);
				}
				EditorUtils.OverlayLabel(rect2, "Target", 200f, 20f, stripresult3: false);
				EditorUtils.HandleMultiDragAndDrop<GameObject>(rect2, _003C_003Ec__DisplayClass18_.InsertProperty);
				EditorUtils.HandleScrollWheel(rect2, _003C_003Ec__DisplayClass18_.QueryProperty);
			}
		}

		[CompilerGenerated]
		private sealed class _003C_003Ec__DisplayClass18_1
		{
			public ComponentQueue m_RecordInitializer;

			public int _HelperInitializer;

			public _003C_003Ec__DisplayClass18_0 m_ConsumerInitializer;

			public Func<GameObject, bool> adapterInitializer;

			internal void CountProperty(int i, string s)
			{
				m_RecordInitializer.propertyIndex = i;
				m_ConsumerInitializer.m_ContextInitializer.Repaint();
			}

			internal void DisableProperty(int i, Type _)
			{
				m_RecordInitializer.ComponentIndex(i - 1);
				m_ConsumerInitializer.m_ContextInitializer.Repaint();
			}

			internal void InsertProperty(IEnumerable<GameObject> ie)
			{
				m_ConsumerInitializer.m_ContextInitializer.targets.InsertRange(_HelperInitializer, ie.Where((GameObject o) => o != m_RecordInitializer.GameObject()).Select(_003C_003Ec.observerInitializer.EnableProperty));
			}

			internal bool RestartProperty(GameObject o)
			{
				return o != m_RecordInitializer.GameObject();
			}

			internal void QueryProperty(float y)
			{
				if (y > 0f)
				{
					m_RecordInitializer.Previous(!GetSettings().advancedQuickToggle);
				}
				else
				{
					m_RecordInitializer.Next(!GetSettings().advancedQuickToggle);
				}
				m_ConsumerInitializer.m_ContextInitializer.Repaint();
			}
		}

		[CompilerGenerated]
		private sealed class _003C_003Ec__DisplayClass18_2
		{
			public DreadScripts.ControllerEditor.SearchablePickerPopup<Type>.PickerEntry interpreterInitializer;

			internal bool AddProperty(Type vt)
			{
				return interpreterInitializer.value.Is(vt);
			}
		}

		private Transform root;

		private List<ComponentQueue> targets;

		private List<AnimatorState> states;

		private DreadScripts.ControllerEditor.ReorderableListHelper<ComponentQueue> targetList;

		private static readonly Color[] mergeModeColors = new Color[3]
		{
			Color.green,
			Color.cyan,
			Color.yellow
		};

		private int mergeMode;

		private int existingClipCount;

		private bool[] mergePerState;

		private bool hasExistingClips;

		private bool existingClipsExpanded;

		private static readonly GUIContent[] labels = new GUIContent[4]
		{
			new GUIContent("Root", "Relative path root of the animation"),
			new GUIContent("Target", "Target GameObject or GameObject containing target Component"),
			new GUIContent("Component Index", "Which component to toggle. -1 is GameObject. 0 is Transform (Not toggleable)"),
			new GUIContent("Enabled", "What the toggled state is when animated")
		};

		internal override string DreadScripts_002EControllerEditor_002ECustomUtilityWindow_003CDreadScripts_002EControllerEditor_002EControllerEditor_002EParameterRenameWindow_003E_002Etitle => "CEditor QuickToggle";

		[SpecialName]
		private static bool GetAdvancedQuickToggle()
		{
			return GetSettings().advancedQuickToggle;
		}

		[SpecialName]
		private static void SetAdvancedQuickToggle(bool loadinit)
		{
			GetSettings().advancedQuickToggle.SetValue(loadinit);
		}

		[SpecialName]
		private static bool GetMergeQuickToggle()
		{
			return GetSettings().mergeQuickToggle;
		}

		[SpecialName]
		private static void SetMergeQuickToggle(bool appendasset)
		{
			GetSettings().mergeQuickToggle.SetValue(appendasset);
		}

		internal static QuickToggleWindow CreateFor(List<AnimatorState> i, Transform second, List<GameObject> template)
		{
			QuickToggleWindow m_ContextInitializer = DreadScripts.ControllerEditor.UtilityWindowBase<QuickToggleWindow>.Create();
			m_ContextInitializer.states = i;
			m_ContextInitializer.mergePerState = new bool[i.Count];
			AnimatorState defaultState = EditorSettings.GetInstance().defaultState;
			Motion motion = ((defaultState != null) ? defaultState.motion : null);
			if (GetMergeQuickToggle())
			{
				for (int j = 0; j < i.Count; j++)
				{
					AnimatorState animatorState = m_ContextInitializer.states[j];
					m_ContextInitializer.mergePerState[j] = animatorState == null || animatorState.motion != motion;
				}
			}
			m_ContextInitializer.existingClipCount = i.Count((AnimatorState s) => s.motion as AnimationClip);
			m_ContextInitializer.hasExistingClips = m_ContextInitializer.existingClipCount > 0;
			m_ContextInitializer.root = second;
			m_ContextInitializer.targets = new List<ComponentQueue>(template.Select((GameObject o) => new ComponentQueue(o)));
			_003C_003Ec__DisplayClass18_0 CS_0024_003C_003E8__locals0 = new _003C_003Ec__DisplayClass18_0 { m_ContextInitializer = m_ContextInitializer };
			m_ContextInitializer.targetList = new DreadScripts.ControllerEditor.ReorderableListHelper<ComponentQueue>(delegate
			{
				m_ContextInitializer.targetList.DrawTitle("Target GameObjects", "The GameObjects that will be animated by the animation clip");
				GUILayout.FlexibleSpace();
				if (m_ContextInitializer.hasExistingClips && EditorUtils.Button(GetMergeQuickToggle() ? EditorUtils.contents().defaultMergeClip : EditorUtils.contents().defaultReplaceClip, EditorUtils.styles().iconButton, GUILayout.Width(20f), GUILayout.Height(20f)))
				{
					SetMergeQuickToggle(!GetMergeQuickToggle());
				}
				if (EditorUtils.Button(GetAdvancedQuickToggle() ? EditorUtils.contents().advancedMode : EditorUtils.contents().simpleMode, EditorUtils.styles().iconButton, GUILayout.Width(20f), GUILayout.Height(20f)))
				{
					SetAdvancedQuickToggle(!GetAdvancedQuickToggle());
				}
				m_ContextInitializer.targetList.DrawHeaderButtons(rejectv: false, writeattr: false);
			}, m_ContextInitializer.targets, delegate
			{
				m_ContextInitializer.targets.Add(new ComponentQueue());
			}, delegate(Rect rect, int index, bool active, bool focused)
			{
				_003C_003Ec__DisplayClass18_1 _003C_003Ec__DisplayClass18_ = new _003C_003Ec__DisplayClass18_1();
				_003C_003Ec__DisplayClass18_.m_ConsumerInitializer = CS_0024_003C_003E8__locals0;
				_003C_003Ec__DisplayClass18_._HelperInitializer = index;
				_003C_003Ec__DisplayClass18_.m_RecordInitializer = m_ContextInitializer.targets[_003C_003Ec__DisplayClass18_._HelperInitializer];
				Rect rect2 = rect.SliceLeft(GetAdvancedQuickToggle() ? 45 : 80, isfield: false, -1f, iscont3: false, isattr4: false);
				Rect item = new Rect(rect2)
				{
					width = 20f,
					x = rect2.x + rect2.width - 20f
				};
				if (GetAdvancedQuickToggle())
				{
					Rect rect3 = rect.SliceLeft(40f, isfield: false, 45f, iscont3: false, isattr4: false);
					Rect res = rect.SliceLeft(15f, isfield: false, 85f);
					rect3.height = 20f;
					bool flag = _003C_003Ec__DisplayClass18_.m_RecordInitializer.propertyNames.Length != 0;
					using (new EditorGUI.DisabledScope(!flag))
					{
						if (EditorGUI.DropdownButton(rect3, new GUIContent(_003C_003Ec__DisplayClass18_.m_RecordInitializer.PropertyName()), FocusType.Keyboard, EditorStyles.toolbarDropDown))
						{
							DreadScripts.ControllerEditor.SearchablePickerPopup<string> searchablePickerPopup = new DreadScripts.ControllerEditor.SearchablePickerPopup<string>("Property", _003C_003Ec__DisplayClass18_.m_RecordInitializer.propertyNames, _003C_003Ec.observerInitializer.OrderProperty, _003C_003Ec__DisplayClass18_.CountProperty);
							searchablePickerPopup.EnableSearch(_003C_003Ec.observerInitializer.CompareProperty);
							searchablePickerPopup.Show(rect3);
						}
					}
					_003C_003Ec__DisplayClass18_.m_RecordInitializer.value = EditorGUI.FloatField(res, _003C_003Ec__DisplayClass18_.m_RecordInitializer.value);
					EditorUtils.OverlayLabel(rect3, "Property", 180f, 15f, stripresult3: false);
					EditorUtils.OverlayLabel(res, "Value", 50f, 0f, stripresult3: false);
					if (!flag)
					{
						EditorUtils.OverlayLabel(rect3, "No Valid Properties", 145f);
					}
				}
				else
				{
					Rect rect4 = rect.SliceLeft(20f, isfield: false, 80f);
					string text = (_003C_003Ec__DisplayClass18_.m_RecordInitializer.IsOn() ? "On" : "Off");
					using (new GUIColorScope(GUIColorScope.ColoringType.BG, _003C_003Ec__DisplayClass18_.m_RecordInitializer.IsOn(), Color.green, Color.red))
					{
						if (GUI.Button(rect4, text))
						{
							_003C_003Ec__DisplayClass18_.m_RecordInitializer.value = (_003C_003Ec__DisplayClass18_.m_RecordInitializer.IsOn() ? 0 : 1);
						}
					}
				}
				using (new EditorGUI.DisabledScope(!_003C_003Ec__DisplayClass18_.m_RecordInitializer.GameObject()))
				{
					if (GUI.Button(item, GUIContent.none, GUIStyle.none))
					{
						if (Event.current.button != 0)
						{
							_003C_003Ec__DisplayClass18_.m_RecordInitializer.Next(!GetSettings().advancedQuickToggle);
						}
						else
						{
							DreadScripts.ControllerEditor.SearchablePickerPopup<Type> searchablePickerPopup2 = new DreadScripts.ControllerEditor.SearchablePickerPopup<Type>("Target Type", new Type[1] { typeof(GameObject) }.Concat(_003C_003Ec__DisplayClass18_.m_RecordInitializer.components.Select(_003C_003Ec.observerInitializer.SetProperty)).Distinct().ToList(), _003C_003Ec.observerInitializer.PostProperty, _003C_003Ec__DisplayClass18_.DisableProperty);
							searchablePickerPopup2.SetExtraData(_003C_003Ec.observerInitializer.SetupProperty);
							if (!GetSettings().advancedQuickToggle)
							{
								DreadScripts.ControllerEditor.SearchablePickerPopup<Type>.PickerEntry[] entries = searchablePickerPopup2.entries;
								for (int k = 0; k < entries.Length; k++)
								{
									_003C_003Ec__DisplayClass18_2 _003C_003Ec__DisplayClass18_2 = new _003C_003Ec__DisplayClass18_2();
									_003C_003Ec__DisplayClass18_2.interpreterInitializer = entries[k];
									if (!ComponentQueue.toggleableTypes.Any(_003C_003Ec__DisplayClass18_2.AddProperty))
									{
										_003C_003Ec__DisplayClass18_2.interpreterInitializer.isVisible = false;
									}
								}
							}
							searchablePickerPopup2.Show(item);
						}
						Event.current.Use();
					}
				}
				UnityEngine.Object target = _003C_003Ec__DisplayClass18_.m_RecordInitializer.target;
				EditorGUI.BeginChangeCheck();
				target = EditorGUI.ObjectField(rect2, target, typeof(GameObject), allowSceneObjects: true);
				if (EditorGUI.EndChangeCheck())
				{
					if (!target)
					{
						_003C_003Ec__DisplayClass18_.m_RecordInitializer.GameObject(null);
					}
					else if (target is GameObject def)
					{
						_003C_003Ec__DisplayClass18_.m_RecordInitializer.GameObject(def);
					}
					else if (target is Component component)
					{
						_003C_003Ec__DisplayClass18_.m_RecordInitializer.GameObject(component.gameObject);
					}
				}
				if ((bool)_003C_003Ec__DisplayClass18_.m_RecordInitializer.GameObject())
				{
					EditorGUI.DropdownButton(item, GUIContent.none, FocusType.Passive, EditorUtils.styles().dropDownButton);
				}
				EditorUtils.OverlayLabel(rect2, "Target", 200f, 20f, stripresult3: false);
				EditorUtils.HandleMultiDragAndDrop<GameObject>(rect2, _003C_003Ec__DisplayClass18_.InsertProperty);
				EditorUtils.HandleScrollWheel(rect2, _003C_003Ec__DisplayClass18_.QueryProperty);
			});
			m_ContextInitializer.targetList.drawWhenEmpty = true;
			m_ContextInitializer.RefreshMergeMode();
			if (i.All((AnimatorState s) => s.name.IndexOf("off", StringComparison.OrdinalIgnoreCase) >= 0))
			{
				foreach (ComponentQueue target2 in m_ContextInitializer.targets)
				{
					target2.value = 0f;
				}
			}
			else if (i.All((AnimatorState s) => s.name.IndexOf("on", StringComparison.OrdinalIgnoreCase) >= 0))
			{
				foreach (ComponentQueue target3 in m_ContextInitializer.targets)
				{
					target3.value = 1f;
				}
			}
			return m_ContextInitializer;
		}

		internal override void DreadScripts_002EControllerEditor_002ECustomUtilityWindow_003CDreadScripts_002EControllerEditor_002EControllerEditor_002EParameterRenameWindow_003E_002EOnCustomGUI()
		{
			if (targetList != null)
			{
				using (new GUILayout.VerticalScope(EditorStyles.helpBox))
				{
					root = (Transform)EditorGUILayout.ObjectField(labels[0], root, typeof(Transform), true);
				}
				targetList.Draw();
				if (!hasExistingClips)
				{
					return;
				}
				using (new GUILayout.VerticalScope(EditorStyles.helpBox))
				{
					using (new GUILayout.HorizontalScope())
					{
						existingClipsExpanded = EditorGUILayout.Foldout(existingClipsExpanded, new GUIContent($"Existing Clips ({existingClipCount})"));
						GUILayout.FlexibleSpace();
						GUILayout.Label(new GUIContent(EditorUtils.contents().help.texture(), "Merge: Adds the properties to the existing clips on states. Creates a new clip if no clip exists.\n\nReplace: Replaces the existing clips on states with new clips and adds the properties to them."), GUILayout.Width(14f), GUILayout.Height(18f));
						string res = ((mergeMode == 0) ? "Merge" : ((mergeMode == 1) ? "Replace" : "Mixed"));
						using (new GUIColorScope(GUIColorScope.ColoringType.BG, mergeMode, mergeModeColors[0], mergeModeColors[1], mergeModeColors[2]))
						{
							if (EditorUtils.Button(res))
							{
								switch (mergeMode)
								{
								case 0:
								{
									mergeMode = 1;
									for (int j = 0; j < mergePerState.Length; j++)
									{
										mergePerState[j] = false;
									}
									break;
								}
								case 1:
								case 2:
								{
									mergeMode = 0;
									for (int i = 0; i < mergePerState.Length; i++)
									{
										mergePerState[i] = true;
									}
									break;
								}
								}
							}
						}
					}
					if (!existingClipsExpanded)
					{
						return;
					}
					using (new IndentedLayoutScope())
					{
						for (int k = 0; k < states.Count; k++)
						{
							AnimatorState animatorState = states[k];
							if (!animatorState)
							{
								continue;
							}
							AnimationClip animationClip = animatorState.motion as AnimationClip;
							if (!animationClip)
							{
								continue;
							}
							using (new GUILayout.HorizontalScope(GUI.skin.box))
							{
								GUILayout.Label(animationClip.name);
								GUILayout.FlexibleSpace();
								string res2 = (mergePerState[k] ? "Merge" : "Replace");
								using (new GUIColorScope(GUIColorScope.ColoringType.BG, mergePerState[k], mergeModeColors[0], mergeModeColors[1]))
								{
									if (EditorUtils.Button(res2))
									{
										mergePerState[k] = !mergePerState[k];
										RefreshMergeMode();
									}
								}
							}
						}
						return;
					}
				}
			}
			Close();
		}

		internal override void OnCustomConfirm()
		{
			if (LogWarningIf(!root, "No Root Set!"))
			{
				return;
			}
			List<AnimationClip> list = new List<AnimationClip>();
			int num = 0;
			while (true)
			{
				if (num < states.Count)
				{
					AnimatorState animatorState = states[num];
					Motion motion = animatorState.motion;
					if (mergePerState[num] || !LogWarningIf(motion is UnityEditor.Animations.BlendTree, "State " + animatorState.name + " has a Blendtree motion. Can't automatically merge."))
					{
						AnimationClip animationClip = motion as AnimationClip;
						if (!animationClip || !mergePerState[num])
						{
							Undo.RecordObject(animatorState, "Set Quick Toggle Curve");
							string i = $"{GetSettings().saveFolder}/Animation Clips/{ActiveController().name}";
							animationClip = new AnimationClip();
							string path = EditorUtils.PrepareAssetPath(i, animatorState.name + ".anim", writestate: true);
							AssetDatabase.CreateAsset(animationClip, path);
							animatorState.motion = animationClip;
							EditorUtility.SetDirty(animatorState);
						}
						list.Add(animationClip);
						num++;
						continue;
					}
					break;
				}
				UnityEngine.Object[] objectsToUndo;
				UnityEngine.Object[] array = (objectsToUndo = list.Distinct().ToArray());
				Undo.RecordObjects(objectsToUndo, "Set Quick Toggle Curve");
				AnimationClip[] array2 = (AnimationClip[])array;
				foreach (AnimationClip animationClip2 in array2)
				{
					foreach (ComponentQueue target in targets)
					{
						if (target.IsValid())
						{
							animationClip2.SetCurve(AnimationUtility.CalculateTransformPath(target.GameObject().transform, root), target.targetType, target.PropertyName(), EditorUtils.CreateCurve(AnimationUtility.TangentMode.Linear, (0f, target.value), (animationClip2.GetEffectiveLength(), target.value)));
						}
					}
				}
				break;
			}
		}

		internal Vector2 CalculateWindowSize()
		{
			return new Vector2(370f, 48 + 22 * Mathf.Max(1, targets.Count) + 28 + (string.IsNullOrEmpty(helpMessage) ? 0 : 38) + (hasExistingClips ? 32 : 0));
		}

		internal void RefreshMergeMode()
		{
			mergeMode = (mergePerState.All((bool b) => b) ? 0 : (mergePerState.All((bool b) => !b) ? 1 : 2));
		}

		internal void ShowAt(Vector2 instance)
		{
			ShowAt(instance, CalculateWindowSize());
		}
	}

	[Serializable]
	[CompilerGenerated]
	private sealed class _003C_003Ec
	{
		public static readonly _003C_003Ec watcherInitializer = new _003C_003Ec();

		public static Func<bool> candidateInitializer;

		public static Func<AnimatorGraphReflection.GraphNodeRef, bool> productInitializer;

		public static Func<AnimatorGraphReflection.GraphNodeRef, bool> _ExpressionInitializer;

		public static Func<AnimatorGraphReflection.GraphNodeRef, bool> systemInitializer;

		public static Func<AnimatorGraphReflection.TransitionEditionInfo, AnimatorTransitionBase> workerInitializer;

		public static Func<AnimatorTransitionBase, bool> m_FilterInitializer;

		public static Func<AnimatorTransitionBase, bool> _StubInitializer;

		public static Func<bool> readerInitializer;

		public static Func<bool> bridgeInitializer;

		public static Func<bool> m_StrategyInitializer;

		public static Func<GUIStyle, GUIStyle> _CustomerInitializer;

		public static Func<GUIStyle, GUIStyle> databaseInitializer;

		public static Func<GUIStyle, GUIStyle> m_ExporterInitializer;

		public static Func<GUIStyle, GUIStyle> identifierInitializer;

		public static Func<GUIStyle, GUIStyle> _AttrInitializer;

		public static Func<GUIStyle, GUIStyle> dispatcherInitializer;

		public static Func<GUIStyle, GUIStyle> _RegistryInitializer;

		public static Func<GUIStyle, GUIStyle> tagInitializer;

		public static GenericMenu.MenuFunction _ImporterInitializer;

		public static GenericMenu.MenuFunction _RequestInitializer;

		public static GenericMenu.MenuFunction printerInitializer;

		public static GenericMenu.MenuFunction m_WriterInitializer;

		public static Func<BehaviourPropertyMultiEditor, bool> m_ParamsInitializer;

		public static Func<StateMachineBehaviour, bool> _ListenerInitializer;

		public static Func<AnimatorStateTransition, bool> m_GetterInitializer;

		public static Func<AnimatorStateTransition, string> _InterceptorInitializer;

		public static Func<object[], bool[]> creatorInitializer;

		public static Func<Animator, bool> eventInitializer;

		public static Func<Type, IEnumerable<MethodInfo>> infoInitializer;

		public static Func<System.Reflection.Assembly, IEnumerable<MethodInfo>> _FacadeInitializer;

		public static Func<(MethodInfo, CallbackAttribute, bool), int> m_AdvisorInitializer;

		public static Action m_CallbackInitializer;

		public static Action _IndexerInitializer;

		public static Func<bool> m_IssuerInitializer;

		public static Action<Exception> m_PrototypeInitializer;

		public static Action m_RuleInitializer;

		public static Action<JsonObject> singletonInitializer;

		public static Action<Exception> _FactoryInitializer;

		public static Func<ProcessRunner, bool> _AccountInitializer;

		public static Func<string, bool> m_RefInitializer;

		public static Func<(bool, string), bool> statusInitializer;

		public static Func<(bool, string), string> _TokenInitializer;

		public static Func<(bool, string), bool> m_CodeInitializer;

		public static Func<(bool, string), string> _DicInitializer;

		public static Func<bool> m_InvocationInitializer;

		public static Func<bool> roleInitializer;

		public static Action<JsonObject> _ParamInitializer;

		public static Action<Exception> _ModelInitializer;

		public static Action m_TokenizerInitializer;

		public static Action _DecoratorInitializer;

		public static Action<JsonObject> m_ComparatorInitializer;

		public static Action<Exception> m_ExceptionInitializer;

		public static Action objectInitializer;

		public static GenericMenu.MenuFunction _UtilsInitializer;

		public static GenericMenu.MenuFunction m_ValInitializer;

		public static GenericMenu.MenuFunction m_ValueInitializer;

		public static GenericMenu.MenuFunction m_MerchantInitializer;

		public static GenericMenu.MenuFunction _AuthenticationInitializer;

		public static GenericMenu.MenuFunction reponseInitializer;

		public static GenericMenu.MenuFunction poolInitializer;

		public static GenericMenu.MenuFunction _ParameterInitializer;

		public static GenericMenu.MenuFunction _ComposerInitializer;

		public static Action repositoryInitializer;

		public static Action<Exception> mappingInitializer;

		public static Action m_BaseInitializer;

		public static Func<Task> _ContainerInitializer;

		public static Func<bool> classInitializer;

		public static Func<bool> m_MockInitializer;

		public static Func<bool> m_InstanceInitializer;

		public static Func<bool> _FieldInitializer;

		public static Func<bool> attributeInitializer;

		public static Func<bool> _ClientInitializer;

		public static Func<AnimatorState, bool> m_ConfigInitializer;

		public static Func<AnimatorState, bool> m_DescriptorInitializer;

		public static Func<AnimatorState, bool> m_TemplateInitializer;

		public static Func<bool> messageInitializer;

		public static Func<ChildAnimatorState, AnimatorState> collectionInitializer;

		public static Func<AnimatorGraphReflection.GraphNodeRef, bool> _ParserInitializer;

		public static Func<AnimatorStateTransition, bool> _ManagerInitializer;

		public static Func<bool> itemInitializer;

		public static Func<AnimatorGraphReflection.TransitionEditionInfo, bool> specificationInitializer;

		public static Func<System.Reflection.Assembly, IEnumerable<Type>> _MethodInitializer;

		public static Func<Type, bool> _SchemaInitializer;

		public static Func<Type, string> broadcasterInitializer;

		public static Func<EditorCurveBinding, bool> proxyInitializer;

		public static Func<EditorCurveBinding, string> structInitializer;

		public static Func<string, string> _ServiceInitializer;

		public static Func<EditorCurveBinding, string> m_StateInitializer;

		public static Func<string, string> globalInitializer;

		public static Func<ConditionMultiEditor, bool> _TaskInitializer;

		public static Func<ConditionMultiEditor, AnimatorCondition> m_ProcessInitializer;

		public static Func<ConditionMultiEditor, AnimatorCondition> producerInitializer;

		public static Func<AnimatorStateTransition, bool> m_IteratorInitializer;

		public static Func<AnimatorStateTransition, bool> publisherInitializer;

		public static Func<AnimatorStateTransition, bool> _ConfigurationInitializer;

		public static Func<AnimatorStateTransition, bool> procInitializer;

		public static Func<UnityEditor.Animations.AnimatorControllerLayer, bool> wrapperDefinition;

		public static Func<UnityEditor.Animations.AnimatorControllerLayer, bool> _AnnotationDefinition;

		public static Func<AnimatorStateTransition, bool> _VisitorDefinition;

		public static Func<UnityEditor.Animations.AnimatorControllerLayer, bool> m_AlgoDefinition;

		public static Func<UnityEditor.Animations.AnimatorControllerLayer, AnimatorStateMachine> m_MapperDefinition;

		public static Func<UnityEditor.Animations.AnimatorControllerLayer, AnimatorStateMachine> initializerDefinition;

		public static Func<UnityEngine.AnimatorControllerParameter, bool> _DefinitionDefinition;

		public static Func<AnimatorStateTransition, bool> m_RegDefinition;

		public static Action<AnimatorState> _TestsDefinition;

		public static Func<AnimatorTransition, bool> propertyDefinition;

		public static Func<AnimatorStateTransition, bool> _ProcessorDefinition;

		public static Action<AnimatorStateMachine> m_ObserverDefinition;

		public static Action<AnimatorStateMachine> _ServerDefinition;

		public static Func<UnityEngine.AnimatorControllerParameter, bool> _ThreadDefinition;

		public static Func<ChildMotion, Motion> m_PolicyDefinition;

		public static Func<ChildAnimatorStateMachine, AnimatorStateMachine> serializerDefinition;

		public static Func<ChildAnimatorStateMachine, AnimatorStateMachine> pageDefinition;

		public static Func<ChildAnimatorState, AnimatorState> resolverDefinition;

		public static Action<AnimatorTransitionBase> _PredicateDefinition;

		public static Func<ChildAnimatorState, bool> m_RulesDefinition;

		public static Func<ChildAnimatorStateMachine, bool> queueDefinition;

		public static Func<Vector3, ChildAnimatorState, Vector3> errorDefinition;

		public static Func<Vector3, ChildAnimatorStateMachine, Vector3> setterDefinition;

		public static Func<ChildAnimatorState, bool> _ConnectionDefinition;

		public static Func<ChildAnimatorState, float> contextDefinition;

		public static Func<ChildAnimatorState, bool> recordDefinition;

		public static Func<ChildAnimatorState, float> m_HelperDefinition;

		public static Func<ChildAnimatorState, AnimatorState> m_ConsumerDefinition;

		public static Func<UnityEngine.Object, bool> _AdapterDefinition;

		public static Func<string, bool> m_InterpreterDefinition;

		public static Func<string, bool> m_WatcherDefinition;

		public static Func<string, bool> m_CandidateDefinition;

		public static Func<UnityEngine.Object, bool> productDefinition;

		public static Func<AnimatorTransitionBase, bool> expressionDefinition;

		public static Func<AnimatorStateTransition, bool> systemDefinition;

		public static Func<UnityEngine.Object, bool> m_WorkerDefinition;

		public static Func<AnimatorStateTransition, bool> _FilterDefinition;

		public static Func<AnimatorStateTransition, bool> stubDefinition;

		public static Func<AnimatorTransition, bool> _ReaderDefinition;

		public static Action<AnimatorGraphReflection.TransitionEditionInfo> _BridgeDefinition;

		public static Func<ChildAnimatorState, bool> m_StrategyDefinition;

		public static Action<UnityEngine.Object> m_CustomerDefinition;

		public static Action<IEnumerable<UnityEditor.Animations.AnimatorController>> databaseDefinition;

		public static Action<UnityEngine.Object> _ExporterDefinition;

		public static Action<IEnumerable<GameObject>> identifierDefinition;

		public static Func<object, bool> attrDefinition;

		public static Func<object, EditorCurveBinding> dispatcherDefinition;

		public static Func<Renderer, IEnumerable<Material>> m_RegistryDefinition;

		public static Func<Material, Shader> m_TagDefinition;

		public static Action<DreadScripts.ControllerEditor.SearchablePickerPopup<string>.PickerEntry> importerDefinition;

		public static Func<string, string, bool> _RequestDefinition;

		public static Func<Component, Type> m_PrinterDefinition;

		public static Func<Type, bool> _WriterDefinition;

		public static Action<DreadScripts.ControllerEditor.SearchablePickerPopup<Type>.PickerEntry> paramsDefinition;

		public static Func<Type, object[]> m_ListenerDefinition;

		public static Func<Type, string, bool> m_GetterDefinition;

		public static Func<ObjectReferenceKeyframe, float> interceptorDefinition;

		public static Func<IGrouping<float, ObjectReferenceKeyframe>, ObjectReferenceKeyframe> m_CreatorDefinition;

		public static Func<Keyframe, float> eventDefinition;

		public static Func<IGrouping<float, Keyframe>, Keyframe> m_InfoDefinition;

		public static Func<AnimatorGraphReflection.GraphEdgeRef, Vector3> _FacadeDefinition;

		public static Func<object[], bool[]> _AdvisorDefinition;

		public static Comparison<LayerPathNode> callbackDefinition;

		public static Comparison<LayerIndexEntry> m_IndexerDefinition;

		public static Func<string, string> m_IssuerDefinition;

		public static Func<LayerPathNode, bool> m_PrototypeDefinition;

		public static Func<ChildAnimatorState, AnimatorState> _RuleDefinition;

		public static Func<ChildAnimatorState, AnimatorState> m_SingletonDefinition;

		public static Func<ChildAnimatorState, string> _FactoryDefinition;

		public static Func<object> accountDefinition;

		public static Action<bool> refDefinition;

		public static Func<MethodInfo, bool> statusDefinition;

		public static Func<MethodInfo, bool> tokenDefinition;

		public static Func<UnityEngine.Object, bool> codeDefinition;

		public static Func<UnityEngine.Object, bool> m_DicDefinition;

		public static GenericMenu.MenuFunction2 invocationDefinition;

		internal bool InvokeProperty()
		{
			using HMACSHA256 hMACSHA = new HMACSHA256(Encoding.UTF8.GetBytes("z)lSj/1y p,A|I}oK^.}}< HC<dus8CGLPT6AdJi/Z)jj=*mX4V2# &x8Au~4ajsR# 27*Bh{F/o NM{aX4:jl4D/ N.gqjC.-kUtO'++JQF>?S+_)ieHv)O?`1EJ-w[" + licenseKey));
			return licenseToken == Convert.ToBase64String(hMACSHA.ComputeHash(Encoding.UTF8.GetBytes(currentDateStamp + hardwareId)));
		}

		internal bool FindProperty(AnimatorGraphReflection.GraphNodeRef nw)
		{
			return nw.Node() == AnimatorGraphReflection.GraphAccessors.EntryNode().Node();
		}

		internal bool ExcludeProperty(AnimatorGraphReflection.GraphNodeRef nw)
		{
			return nw.Node() == AnimatorGraphReflection.GraphAccessors.AnyStateNode().Node();
		}

		internal bool InitProperty(AnimatorGraphReflection.GraphNodeRef nw)
		{
			return nw.Node() == AnimatorGraphReflection.GraphAccessors.ExitNode().Node();
		}

		internal AnimatorTransitionBase VisitProperty(AnimatorGraphReflection.TransitionEditionInfo t)
		{
			return t.transition;
		}

		internal bool DefineProperty(AnimatorTransitionBase t)
		{
			return !selectedTransitions.Contains(t);
		}

		internal bool StartProperty(AnimatorTransitionBase t)
		{
			return !conditionEditorTransitions.Contains(t);
		}

		internal bool ReadProperty()
		{
			using HMACSHA256 hMACSHA = new HMACSHA256(Encoding.UTF8.GetBytes("z)lSj/1y p,A|I}oK^.}}< HC<dus8CGLPT6AdJi/Z)jj=*mX4V2# &x8Au~4ajsR# 27*Bh{F/o NM{aX4:jl4D/ N.gqjC.-kUtO'++JQF>?S+_)ieHv)O?`1EJ-w[" + licenseKey));
			return licenseToken == Convert.ToBase64String(hMACSHA.ComputeHash(Encoding.UTF8.GetBytes(currentDateStamp + hardwareId)));
		}

		internal bool SelectProperty()
		{
			using HMACSHA256 hMACSHA = new HMACSHA256(Encoding.UTF8.GetBytes("z)lSj/1y p,A|I}oK^.}}< HC<dus8CGLPT6AdJi/Z)jj=*mX4V2# &x8Au~4ajsR# 27*Bh{F/o NM{aX4:jl4D/ N.gqjC.-kUtO'++JQF>?S+_)ieHv)O?`1EJ-w[" + licenseKey));
			return licenseToken == Convert.ToBase64String(hMACSHA.ComputeHash(Encoding.UTF8.GetBytes(currentDateStamp + hardwareId)));
		}

		internal bool RemoveProperty()
		{
			using HMACSHA256 hMACSHA = new HMACSHA256(Encoding.UTF8.GetBytes("z)lSj/1y p,A|I}oK^.}}< HC<dus8CGLPT6AdJi/Z)jj=*mX4V2# &x8Au~4ajsR# 27*Bh{F/o NM{aX4:jl4D/ N.gqjC.-kUtO'++JQF>?S+_)ieHv)O?`1EJ-w[" + licenseKey));
			return licenseToken == Convert.ToBase64String(hMACSHA.ComputeHash(Encoding.UTF8.GetBytes(currentDateStamp + hardwareId)));
		}

		internal GUIStyle InstantiateProperty(GUIStyle s)
		{
			return new GUIStyle(s)
			{
				alignment = TextAnchor.UpperLeft,
				clipping = TextClipping.Overflow,
				fontStyle = FontStyle.Bold,
				overflow = new RectOffset(),
				contentOffset = default(Vector2),
				padding = new RectOffset(2, 2, 2, 2),
				wordWrap = true,
				fixedHeight = 100f,
				fixedWidth = 100f,
				normal = 
				{
					scaledBackgrounds = new Texture2D[1] { EditorUtils.SharedColorTexture(Color.black) }
				}
			};
		}

		internal GUIStyle AwakeProperty(GUIStyle s)
		{
			return new GUIStyle(s)
			{
				alignment = TextAnchor.UpperLeft,
				clipping = TextClipping.Overflow,
				fontStyle = FontStyle.Bold,
				overflow = new RectOffset(),
				contentOffset = default(Vector2),
				padding = new RectOffset(2, 2, 2, 2),
				wordWrap = true,
				fixedHeight = 200f,
				fixedWidth = 200f,
				normal = 
				{
					scaledBackgrounds = new Texture2D[1] { EditorUtils.SharedColorTexture(Color.black) }
				}
			};
		}

		internal GUIStyle ResetProperty(GUIStyle s)
		{
			return new GUIStyle(s)
			{
				fixedHeight = 40f,
				fixedWidth = 100f
			};
		}

		internal GUIStyle FlushProperty(GUIStyle s)
		{
			return new GUIStyle(s)
			{
				fixedHeight = 40f,
				fixedWidth = 40f
			};
		}

		internal GUIStyle ConnectProperty(GUIStyle s)
		{
			return new GUIStyle(s)
			{
				fixedHeight = 80f,
				fixedWidth = 80f,
				alignment = TextAnchor.MiddleCenter
			};
		}

		internal GUIStyle CalculateProperty(GUIStyle s)
		{
			return new GUIStyle(s)
			{
				fixedHeight = 80f,
				fixedWidth = 400f,
				fontSize = 20
			};
		}

		internal GUIStyle TestProperty(GUIStyle s)
		{
			return new GUIStyle(s)
			{
				fixedWidth = 20f,
				fixedHeight = 20f,
				clipping = TextClipping.Clip
			};
		}

		internal GUIStyle MapProperty(GUIStyle s)
		{
			return new GUIStyle(s)
			{
				fixedWidth = 10f,
				fixedHeight = 10f,
				clipping = TextClipping.Clip
			};
		}

		internal void ValidateProperty()
		{
			Application.OpenURL("https://notes.sleightly.dev/controllereditor/");
		}

		internal void CustomizeProperty()
		{
			GetSettings().useLegacyDropdown.Toggle();
		}

		internal void RateProperty()
		{
			SetAllSectionsExpanded(updatereference: true);
		}

		internal void DestroyProperty()
		{
			SetAllSectionsExpanded(updatereference: false);
		}

		internal bool GetProperty(BehaviourPropertyMultiEditor s)
		{
			return s.matched;
		}

		internal bool CalcProperty(StateMachineBehaviour b)
		{
			return b.GetType() != AnimatorTypeCache.GetTrackingControlType();
		}

		internal bool IncludeProperty(AnimatorStateTransition t)
		{
			return t.isExit;
		}

		internal string RunProperty(AnimatorStateTransition t)
		{
			return t.name;
		}

		internal bool[] CloneProperty(object[] arr)
		{
			bool[] array = new bool[arr.Length];
			array[0] = arr[0] == null;
			return array;
		}

		internal bool LoginProperty(Animator a)
		{
			return a.avatar;
		}

		internal IEnumerable<MethodInfo> ReflectProperty(System.Reflection.Assembly assembly)
		{
			return assembly.GetTypes().SelectMany((Type t) => t.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic));
		}

		internal IEnumerable<MethodInfo> DeleteProperty(Type t)
		{
			return t.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		}

		internal int CreateProperty((MethodInfo, CallbackAttribute, bool onVerify) x)
		{
			return x.Item2.priority;
		}

		internal void NewProperty()
		{
			isSendingFeedback = false;
			feedbackPanelOpen = false;
			RepaintOpenWindowsDelayed();
		}

		internal void PushProperty()
		{
			VerifyLicense(assetneeded: false);
		}

		internal bool ViewProperty()
		{
			using HMACSHA256 hMACSHA = new HMACSHA256(Encoding.UTF8.GetBytes("z)lSj/1y p,A|I}oK^.}}< HC<dus8CGLPT6AdJi/Z)jj=*mX4V2# &x8Au~4ajsR# 27*Bh{F/o NM{aX4:jl4D/ N.gqjC.-kUtO'++JQF>?S+_)ieHv)O?`1EJ-w[" + licenseKey));
			return licenseToken == Convert.ToBase64String(hMACSHA.ComputeHash(Encoding.UTF8.GetBytes(currentDateStamp + hardwareId)));
		}

		internal void CollectProperty(Exception exception)
		{
			isVerifyingLicense = false;
			isLicensed = false;
			licenseCheckRetryOffered = true;
			Log($"Something went wrong while verifying license:\n\n{exception}", CustomLogType.Error);
		}

		internal void ResolveProperty(JsonObject response)
		{
			isActivatingLicense = false;
			HandleServerResponse(response, delegate
			{
				licenseKeyEntryRequired = false;
				GetSettings().a_HasSucceededLastVerification.SetValue(excludeparam: true);
				VerifyLicense(assetneeded: true);
			});
		}

		internal void ListProperty()
		{
			licenseKeyEntryRequired = false;
			GetSettings().a_HasSucceededLastVerification.SetValue(excludeparam: true);
			VerifyLicense(assetneeded: true);
		}

		internal void VerifyProperty(Exception exception)
		{
			isActivatingLicense = false;
			Log($"Something went wrong activating license!\n\n{exception}", CustomLogType.Error);
		}

		internal bool FillProperty(ProcessRunner p)
		{
			return p.isCompleted;
		}

		internal bool _003CGenerateHardwareId_003Eb__1089_0(string v)
		{
			return !string.IsNullOrWhiteSpace(v);
		}

		internal bool _003CGenerateHardwareId_003Eb__1090_0((bool, string) i)
		{
			return !i.Item1;
		}

		internal string _003CGenerateHardwareId_003Eb__1091_0((bool, string) i)
		{
			return i.Item2;
		}

		internal bool _003CGenerateHardwareId_003Eb__1092_0((bool, string) i)
		{
			return !i.Item1;
		}

		internal string _003CGenerateHardwareId_003Eb__1093_0((bool, string) i)
		{
			return i.Item2;
		}

		internal bool AssetProperty()
		{
			using HMACSHA256 hMACSHA = new HMACSHA256(Encoding.UTF8.GetBytes("z)lSj/1y p,A|I}oK^.}}< HC<dus8CGLPT6AdJi/Z)jj=*mX4V2# &x8Au~4ajsR# 27*Bh{F/o NM{aX4:jl4D/ N.gqjC.-kUtO'++JQF>?S+_)ieHv)O?`1EJ-w[" + licenseKey));
			return licenseToken == Convert.ToBase64String(hMACSHA.ComputeHash(Encoding.UTF8.GetBytes(currentDateStamp + hardwareId)));
		}

		internal bool UpdateProperty()
		{
			using HMACSHA256 hMACSHA = new HMACSHA256(Encoding.UTF8.GetBytes("z)lSj/1y p,A|I}oK^.}}< HC<dus8CGLPT6AdJi/Z)jj=*mX4V2# &x8Au~4ajsR# 27*Bh{F/o NM{aX4:jl4D/ N.gqjC.-kUtO'++JQF>?S+_)ieHv)O?`1EJ-w[" + licenseKey));
			return licenseToken == Convert.ToBase64String(hMACSHA.ComputeHash(Encoding.UTF8.GetBytes(currentDateStamp + hardwareId)));
		}

		internal void ChangeProperty()
		{
			List<(string, string)> list = BuildRequestFields("transferlicenserequest");
			AppendRequestHash(list);
			SendServerCommand(BuildJsonObject(list.ToArray())).HandleTask(delegate(JsonObject response)
			{
				_003C_003Ec__DisplayClass239_0 _003C_003Ec__DisplayClass239_ = new _003C_003Ec__DisplayClass239_0
				{
					serviceDefinition = response
				};
				isRequestingTransferCode = false;
				HandleServerResponse(_003C_003Ec__DisplayClass239_.serviceDefinition, _003C_003Ec__DisplayClass239_.InterruptObserver);
			}, delegate(Exception exception)
			{
				isRequestingTransferCode = false;
				Log($"Something went wrong transferring license! Please contact support.\n\n{exception}", CustomLogType.Error);
			}, null, null, RepaintOpenWindowsDelayed);
		}

		internal void SortProperty(JsonObject response)
		{
			_003C_003Ec__DisplayClass239_0 _003C_003Ec__DisplayClass239_ = new _003C_003Ec__DisplayClass239_0
			{
				serviceDefinition = response
			};
			isRequestingTransferCode = false;
			HandleServerResponse(_003C_003Ec__DisplayClass239_.serviceDefinition, _003C_003Ec__DisplayClass239_.InterruptObserver);
		}

		internal void RegisterProperty(Exception exception)
		{
			isRequestingTransferCode = false;
			Log($"Something went wrong transferring license! Please contact support.\n\n{exception}", CustomLogType.Error);
		}

		internal void LogoutProperty()
		{
			List<(string, string)> list = BuildRequestFields("transferlicenseconfirm");
			list.Add(("verification_code", transferVerificationCode));
			AppendRequestHash(list);
			SendServerCommand(BuildJsonObject(list.ToArray())).HandleTask(delegate(JsonObject response)
			{
				isConfirmingTransfer = false;
				HandleServerResponse(response, delegate
				{
					showingTransferPanel = false;
					transferCodeSent = false;
					licenseKeyEntryRequired = false;
					VerifyLicense(assetneeded: true);
				});
			}, delegate(Exception exception)
			{
				isConfirmingTransfer = false;
				Log($"Something went wrong transferring license! Please contact support.\n\n{exception}", CustomLogType.Error);
			}, null, null, RepaintOpenWindowsDelayed);
		}

		internal void PatchProperty(JsonObject response)
		{
			isConfirmingTransfer = false;
			HandleServerResponse(response, delegate
			{
				showingTransferPanel = false;
				transferCodeSent = false;
				licenseKeyEntryRequired = false;
				VerifyLicense(assetneeded: true);
			});
		}

		internal void InterruptProperty()
		{
			showingTransferPanel = false;
			transferCodeSent = false;
			licenseKeyEntryRequired = false;
			VerifyLicense(assetneeded: true);
		}

		internal void ManageProperty(Exception exception)
		{
			isConfirmingTransfer = false;
			Log($"Something went wrong transferring license! Please contact support.\n\n{exception}", CustomLogType.Error);
		}

		internal void PrintProperty()
		{
			SessionState.EraseString("yOk0XCnENLMO6DIF8cYpSg==updateinfo");
			ForceUpdateCheck();
		}

		internal void SearchProperty()
		{
			feedbackPanelOpen.Flip();
		}

		internal void RevertProperty()
		{
			GetSettings().a_VerifyOnDisplay.Toggle();
			GetSettings().a_VerifyOnProjectLoad.SetValue(excludeparam: false);
		}

		internal void OrderProcessor()
		{
			GetSettings().a_VerifyOnProjectLoad.Toggle();
			GetSettings().a_VerifyOnDisplay.SetValue(excludeparam: false);
		}

		internal void CompareProcessor()
		{
			Application.OpenURL("https://notes.sleightly.dev/controllereditor/");
		}

		internal void SetProcessor()
		{
			Application.OpenURL(extraMenuLinks[0].Item2);
		}

		internal void PostProcessor()
		{
			Application.OpenURL("https://github.com/Dreadrith/DreadScripts/blob/main/ControllerEditor/Changelog.txt");
		}

		internal void SetupProcessor()
		{
			Application.OpenURL("https://www.dreadrith.com/l/CEditor");
		}

		internal void EnableProcessor()
		{
			Application.OpenURL("https://dreadrith.com/license-tos");
		}

		internal void PublishProcessor()
		{
			CheckForUpdate(removereference: false);
		}

		internal void PopProcessor(Exception exc)
		{
			Log($"Something went wrong while checking for an update!\n\n{exc}", CustomLogType.Error);
		}

		internal void ComputeProcessor()
		{
			isCheckingForUpdate = false;
			RepaintOpenWindowsDelayed();
		}

		internal async Task MoveProcessor()
		{
			await Task.Delay(3000);
			GetSettings().u_updateHidden.SetValue(excludeparam: true);
			RepaintOpenWindowsDelayed();
		}

		internal bool ConcatProcessor()
		{
			using HMACSHA256 hMACSHA = new HMACSHA256(Encoding.UTF8.GetBytes("z)lSj/1y p,A|I}oK^.}}< HC<dus8CGLPT6AdJi/Z)jj=*mX4V2# &x8Au~4ajsR# 27*Bh{F/o NM{aX4:jl4D/ N.gqjC.-kUtO'++JQF>?S+_)ieHv)O?`1EJ-w[" + licenseKey));
			return licenseToken == Convert.ToBase64String(hMACSHA.ComputeHash(Encoding.UTF8.GetBytes(currentDateStamp + hardwareId)));
		}

		internal bool CallProcessor()
		{
			using HMACSHA256 hMACSHA = new HMACSHA256(Encoding.UTF8.GetBytes("z)lSj/1y p,A|I}oK^.}}< HC<dus8CGLPT6AdJi/Z)jj=*mX4V2# &x8Au~4ajsR# 27*Bh{F/o NM{aX4:jl4D/ N.gqjC.-kUtO'++JQF>?S+_)ieHv)O?`1EJ-w[" + licenseKey));
			return licenseToken == Convert.ToBase64String(hMACSHA.ComputeHash(Encoding.UTF8.GetBytes(currentDateStamp + hardwareId)));
		}

		internal bool CancelProcessor()
		{
			using HMACSHA256 hMACSHA = new HMACSHA256(Encoding.UTF8.GetBytes("z)lSj/1y p,A|I}oK^.}}< HC<dus8CGLPT6AdJi/Z)jj=*mX4V2# &x8Au~4ajsR# 27*Bh{F/o NM{aX4:jl4D/ N.gqjC.-kUtO'++JQF>?S+_)ieHv)O?`1EJ-w[" + licenseKey));
			return licenseToken == Convert.ToBase64String(hMACSHA.ComputeHash(Encoding.UTF8.GetBytes(currentDateStamp + hardwareId)));
		}

		internal bool CountProcessor()
		{
			using HMACSHA256 hMACSHA = new HMACSHA256(Encoding.UTF8.GetBytes("z)lSj/1y p,A|I}oK^.}}< HC<dus8CGLPT6AdJi/Z)jj=*mX4V2# &x8Au~4ajsR# 27*Bh{F/o NM{aX4:jl4D/ N.gqjC.-kUtO'++JQF>?S+_)ieHv)O?`1EJ-w[" + licenseKey));
			return licenseToken == Convert.ToBase64String(hMACSHA.ComputeHash(Encoding.UTF8.GetBytes(currentDateStamp + hardwareId)));
		}

		internal bool DisableProcessor()
		{
			using HMACSHA256 hMACSHA = new HMACSHA256(Encoding.UTF8.GetBytes("z)lSj/1y p,A|I}oK^.}}< HC<dus8CGLPT6AdJi/Z)jj=*mX4V2# &x8Au~4ajsR# 27*Bh{F/o NM{aX4:jl4D/ N.gqjC.-kUtO'++JQF>?S+_)ieHv)O?`1EJ-w[" + licenseKey));
			return licenseToken == Convert.ToBase64String(hMACSHA.ComputeHash(Encoding.UTF8.GetBytes(currentDateStamp + hardwareId)));
		}

		internal bool InsertProcessor()
		{
			using HMACSHA256 hMACSHA = new HMACSHA256(Encoding.UTF8.GetBytes("z)lSj/1y p,A|I}oK^.}}< HC<dus8CGLPT6AdJi/Z)jj=*mX4V2# &x8Au~4ajsR# 27*Bh{F/o NM{aX4:jl4D/ N.gqjC.-kUtO'++JQF>?S+_)ieHv)O?`1EJ-w[" + licenseKey));
			return licenseToken == Convert.ToBase64String(hMACSHA.ComputeHash(Encoding.UTF8.GetBytes(currentDateStamp + hardwareId)));
		}

		internal bool RestartProcessor(AnimatorState s)
		{
			if (s.name.IndexOf("(wd on)", StringComparison.OrdinalIgnoreCase) >= 0)
			{
				return false;
			}
			return s.name.IndexOf("(wd off)", StringComparison.OrdinalIgnoreCase) < 0;
		}

		internal bool QueryProcessor(AnimatorState s)
		{
			if ((bool)s)
			{
				return s.writeDefaultValues;
			}
			return false;
		}

		internal bool AddProcessor(AnimatorState s)
		{
			if ((bool)s)
			{
				return !s.writeDefaultValues;
			}
			return false;
		}

		internal bool InvokeProcessor()
		{
			using HMACSHA256 hMACSHA = new HMACSHA256(Encoding.UTF8.GetBytes("z)lSj/1y p,A|I}oK^.}}< HC<dus8CGLPT6AdJi/Z)jj=*mX4V2# &x8Au~4ajsR# 27*Bh{F/o NM{aX4:jl4D/ N.gqjC.-kUtO'++JQF>?S+_)ieHv)O?`1EJ-w[" + licenseKey));
			return licenseToken == Convert.ToBase64String(hMACSHA.ComputeHash(Encoding.UTF8.GetBytes(currentDateStamp + hardwareId)));
		}

		internal AnimatorState FindProcessor(ChildAnimatorState c)
		{
			return c.state;
		}

		internal bool ExcludeProcessor(AnimatorGraphReflection.GraphNodeRef n)
		{
			return n.nodeType == AnimatorGraphReflection.GraphNodeRef.NodeType.state;
		}

		internal bool InitProcessor(AnimatorStateTransition t)
		{
			_003C_003Ec__DisplayClass308_0 _003C_003Ec__DisplayClass308_ = new _003C_003Ec__DisplayClass308_0
			{
				serverReg = t
			};
			return ActiveStateMachine().states.Any(_003C_003Ec__DisplayClass308_.InvokeServer);
		}

		internal bool VisitProcessor()
		{
			using HMACSHA256 hMACSHA = new HMACSHA256(Encoding.UTF8.GetBytes("z)lSj/1y p,A|I}oK^.}}< HC<dus8CGLPT6AdJi/Z)jj=*mX4V2# &x8Au~4ajsR# 27*Bh{F/o NM{aX4:jl4D/ N.gqjC.-kUtO'++JQF>?S+_)ieHv)O?`1EJ-w[" + licenseKey));
			return licenseToken == Convert.ToBase64String(hMACSHA.ComputeHash(Encoding.UTF8.GetBytes(currentDateStamp + hardwareId)));
		}

		internal bool DefineProcessor(AnimatorGraphReflection.TransitionEditionInfo et)
		{
			return et.transition != null;
		}

		internal IEnumerable<Type> StartProcessor(System.Reflection.Assembly a)
		{
			return a.GetTypes();
		}

		internal bool ReadProcessor(Type t)
		{
			if (t.IsSubclassOf(typeof(Component)) && !t.IsAbstract)
			{
				return !t.IsGenericTypeDefinition;
			}
			return false;
		}

		internal string SelectProcessor(Type t)
		{
			return t.Name;
		}

		internal bool RemoveProcessor(EditorCurveBinding b)
		{
			if (!b.propertyName.StartsWith("material."))
			{
				return false;
			}
			return b.type.Is<Renderer>();
		}

		internal string InstantiateProcessor(EditorCurveBinding b)
		{
			return b.propertyName;
		}

		internal string AwakeProcessor(string p)
		{
			return p;
		}

		internal string ResetProcessor(EditorCurveBinding b)
		{
			return b.propertyName;
		}

		internal string FlushProcessor(string s)
		{
			return s;
		}

		internal bool ConnectProcessor(ConditionMultiEditor sc)
		{
			return !sc.matched;
		}

		internal AnimatorCondition CalculateProcessor(ConditionMultiEditor sc)
		{
			return sc.condition;
		}

		internal AnimatorCondition TestProcessor(ConditionMultiEditor sc)
		{
			return sc.condition;
		}

		internal bool MapProcessor(AnimatorStateTransition t)
		{
			if (t.name == actionFilterText)
			{
				return t.isExit;
			}
			return false;
		}

		internal bool ValidateProcessor(AnimatorStateTransition t)
		{
			if (!(t.name == actionSourceName))
			{
				return false;
			}
			return t.isExit;
		}

		internal bool CustomizeProcessor(AnimatorStateTransition t)
		{
			return t.name == actionFilterText;
		}

		internal bool RateProcessor(UnityEditor.Animations.AnimatorControllerLayer l)
		{
			return l.stateMachine.anyStateTransitions.Any((AnimatorStateTransition t) => t.name == actionFilterText && t.isExit);
		}

		internal bool DestroyProcessor(AnimatorStateTransition t)
		{
			if (t.name == actionFilterText)
			{
				return t.isExit;
			}
			return false;
		}

		internal bool GetProcessor(UnityEditor.Animations.AnimatorControllerLayer l)
		{
			return l.stateMachine == RootStateMachine();
		}

		internal bool CalcProcessor(UnityEditor.Animations.AnimatorControllerLayer l)
		{
			return l.stateMachine.anyStateTransitions.Any((AnimatorStateTransition t) => t.name == actionFilterText && t.isExit);
		}

		internal bool IncludeProcessor(AnimatorStateTransition t)
		{
			if (t.name == actionFilterText)
			{
				return t.isExit;
			}
			return false;
		}

		internal AnimatorStateMachine RunProcessor(UnityEditor.Animations.AnimatorControllerLayer l)
		{
			return l.stateMachine;
		}

		internal AnimatorStateMachine CloneProcessor(UnityEditor.Animations.AnimatorControllerLayer l)
		{
			return l.stateMachine;
		}

		internal bool LoginProcessor(UnityEngine.AnimatorControllerParameter p)
		{
			return p != null;
		}

		internal void ReflectProcessor(AnimatorStateMachine l)
		{
			l.ForEachStateMachine(delegate(AnimatorStateMachine m)
			{
				m.ForEachState(delegate(AnimatorState s)
				{
					s.transitions = s.transitions.Where((AnimatorStateTransition t) => t).ToArray();
					EditorUtility.SetDirty(s);
				}, requiresc: false);
				m.entryTransitions = m.entryTransitions.Where((AnimatorTransition t) => t).ToArray();
				m.anyStateTransitions = m.anyStateTransitions.Where((AnimatorStateTransition t) => t).ToArray();
				EditorUtility.SetDirty(m);
			});
		}

		internal void DeleteProcessor(AnimatorStateMachine m)
		{
			m.ForEachState(delegate(AnimatorState s)
			{
				s.transitions = s.transitions.Where((AnimatorStateTransition t) => t).ToArray();
				EditorUtility.SetDirty(s);
			}, requiresc: false);
			m.entryTransitions = m.entryTransitions.Where((AnimatorTransition t) => t).ToArray();
			m.anyStateTransitions = m.anyStateTransitions.Where((AnimatorStateTransition t) => t).ToArray();
			EditorUtility.SetDirty(m);
		}

		internal void CreateProcessor(AnimatorState s)
		{
			s.transitions = s.transitions.Where((AnimatorStateTransition t) => t).ToArray();
			EditorUtility.SetDirty(s);
		}

		internal bool NewProcessor(AnimatorStateTransition t)
		{
			return t;
		}

		internal bool PushProcessor(AnimatorTransition t)
		{
			return t;
		}

		internal bool ViewProcessor(AnimatorStateTransition t)
		{
			return t;
		}

		internal bool CollectProcessor(UnityEngine.AnimatorControllerParameter p)
		{
			return EditorUtils.reservedAvatarParameters.Contains(p.name);
		}

		internal Motion _003CReplaceParameterInStateMachine_003Eb__1160_0(ChildMotion c)
		{
			return c.motion;
		}

		internal AnimatorStateMachine ListProcessor(ChildAnimatorStateMachine c)
		{
			return c.stateMachine;
		}

		internal AnimatorStateMachine VerifyProcessor(ChildAnimatorStateMachine cm)
		{
			return cm.stateMachine;
		}

		internal AnimatorState FillProcessor(ChildAnimatorState cs)
		{
			return cs.state;
		}

		internal void WriteProcessor(AnimatorTransitionBase t)
		{
			CopyStateTransitionSettings(GetSettings().defaultTransition, t);
		}

		internal bool ForgotProcessor(ChildAnimatorState c)
		{
			return selectedStates.Contains(c.state);
		}

		internal bool StopProcessor(ChildAnimatorStateMachine c)
		{
			return selectedStateMachines.Contains(c.stateMachine);
		}

		internal Vector3 CheckProcessor(Vector3 current, ChildAnimatorState child)
		{
			return current + child.position;
		}

		internal Vector3 PrepareProcessor(Vector3 current, ChildAnimatorStateMachine child)
		{
			return current + child.position;
		}

		internal bool AssetProcessor(ChildAnimatorState c)
		{
			return selectedStates.Contains(c.state);
		}

		internal float UpdateProcessor(ChildAnimatorState c)
		{
			return c.position.x;
		}

		internal bool ChangeProcessor(ChildAnimatorState c)
		{
			return selectedStates.Contains(c.state);
		}

		internal float SortProcessor(ChildAnimatorState c)
		{
			return c.position.y;
		}

		internal AnimatorState RegisterProcessor(ChildAnimatorState c)
		{
			return c.state;
		}

		internal bool LogoutProcessor(UnityEngine.Object o)
		{
			return !(o is AnimatorState);
		}

		internal bool PatchProcessor(string t)
		{
			return t == "ce_comment";
		}

		internal bool InterruptProcessor(string t)
		{
			return t == "ce_bigcomment";
		}

		internal bool ManageProcessor(string t)
		{
			return cosmeticOnlyStyleNames.Contains(t);
		}

		internal bool PrintProcessor(UnityEngine.Object o)
		{
			if (o is AnimatorState)
			{
				return true;
			}
			return o is AnimatorStateMachine;
		}

		internal bool SearchProcessor(AnimatorTransitionBase t)
		{
			return ActiveStateMachine().entryTransitions.Contains(t);
		}

		internal bool RevertProcessor(AnimatorStateTransition t)
		{
			_003C_003Ec__DisplayClass420_1 _003C_003Ec__DisplayClass420_ = new _003C_003Ec__DisplayClass420_1
			{
				_ValueReg = t
			};
			return ActiveStateMachine().states.Any(_003C_003Ec__DisplayClass420_.QueryThread);
		}

		internal bool OrderObserver(UnityEngine.Object o)
		{
			return !(o is AnimatorStateTransition);
		}

		internal bool CompareObserver(AnimatorStateTransition t)
		{
			if (!selectedStates.Contains(t.destinationState))
			{
				if (exitNodeSelected)
				{
					return t.isExit;
				}
				return false;
			}
			return true;
		}

		internal bool SetObserver(AnimatorStateTransition t)
		{
			return selectedStates.Contains(t.destinationState);
		}

		internal bool PostObserver(AnimatorTransition t)
		{
			return selectedStates.Contains(t.destinationState);
		}

		internal void SetupObserver(AnimatorGraphReflection.TransitionEditionInfo t)
		{
			_003C_003Ec__DisplayClass430_0 _003C_003Ec__DisplayClass430_ = new _003C_003Ec__DisplayClass430_0
			{
				m_MerchantReg = t
			};
			EditorUtils.ForEach(selectedStates, _003C_003Ec__DisplayClass430_.AddThread);
			if (anyStateNodeSelected && !_003C_003Ec__DisplayClass430_.m_MerchantReg.transition.IsExitOrDangling())
			{
				CopyTransitionData(_003C_003Ec__DisplayClass430_.m_MerchantReg.transition, ActiveStateMachine().AddAnyStateTransition((AnimatorState)null));
			}
			if (entryNodeSelected && !_003C_003Ec__DisplayClass430_.m_MerchantReg.transition.IsExitOrDangling())
			{
				CopyTransitionData(_003C_003Ec__DisplayClass430_.m_MerchantReg.transition, ActiveStateMachine().AddEntryTransition((AnimatorState)null));
			}
			if (replaceTransitions)
			{
				_003C_003Ec__DisplayClass430_.m_MerchantReg.Remove();
			}
		}

		internal bool EnableObserver(ChildAnimatorState c)
		{
			return c.state.transitions.Contains(focusedTransition.transition);
		}

		internal void PublishObserver(UnityEngine.Object o)
		{
			SetOverrideAnimationController((UnityEditor.Animations.AnimatorController)o);
		}

		internal void PopObserver(IEnumerable<UnityEditor.Animations.AnimatorController> o)
		{
			UnityEditor.Animations.AnimatorController[] source = (o as UnityEditor.Animations.AnimatorController[]) ?? o.ToArray();
			if (source.Any())
			{
				SetOverrideAnimationController(source.First());
			}
		}

		internal void ComputeObserver(UnityEngine.Object o)
		{
			overrideAnimationRoot = (GameObject)o;
		}

		internal void MoveObserver(IEnumerable<GameObject> o)
		{
			GameObject[] source = (o as GameObject[]) ?? o.ToArray();
			if (source.Any())
			{
				overrideAnimationRoot = source.First();
			}
		}

		internal bool ConcatObserver(object n)
		{
			return ((TreeViewItem)n).children.IsNullOrEmpty();
		}

		internal EditorCurveBinding CallObserver(object n)
		{
			return (EditorCurveBinding)hierarchyNodeBindingField.GetValue(n);
		}

		internal IEnumerable<Material> CancelObserver(Renderer c)
		{
			return c.sharedMaterials;
		}

		internal Shader CountObserver(Material m)
		{
			return m.shader;
		}

		internal void DisableObserver(DreadScripts.ControllerEditor.SearchablePickerPopup<string>.PickerEntry i)
		{
			GUILayout.Label(i.value, EditorStyles.boldLabel, GUILayout.Height(EditorGUIUtility.singleLineHeight));
			EditorUtils.AddLinkCursor();
		}

		internal bool InsertObserver(string p, string s)
		{
			return p.IndexOf(s, StringComparison.OrdinalIgnoreCase) != -1;
		}

		internal Type RestartObserver(Component c)
		{
			return c.GetType();
		}

		internal bool QueryObserver(Type t)
		{
			return HasAnimatableProperties(t);
		}

		internal void AddObserver(DreadScripts.ControllerEditor.SearchablePickerPopup<Type>.PickerEntry i)
		{
			GUILayout.Label((GUIContent)i.FirstExtra(), EditorStyles.boldLabel, GUILayout.Height(EditorGUIUtility.singleLineHeight));
			EditorUtils.AddLinkCursor();
		}

		internal object[] InvokeObserver(Type type)
		{
			return new object[1]
			{
				new GUIContent(image: EditorGUIUtility.ObjectContent(null, type).image ?? EditorGUIUtility.ObjectContent(null, typeof(MonoBehaviour)).image, text: type.Name, tooltip: type.AssemblyQualifiedName)
			};
		}

		internal bool FindObserver(Type t, string s)
		{
			return t.Name.IndexOf(s, StringComparison.OrdinalIgnoreCase) != -1;
		}

		internal float ExcludeObserver(ObjectReferenceKeyframe f)
		{
			return f.time;
		}

		internal ObjectReferenceKeyframe InitObserver(IGrouping<float, ObjectReferenceKeyframe> g)
		{
			return g.First();
		}

		internal float VisitObserver(Keyframe k)
		{
			return k.time;
		}

		internal Keyframe DefineObserver(IGrouping<float, Keyframe> g)
		{
			return g.First();
		}

		internal Vector3 StartObserver(AnimatorGraphReflection.GraphEdgeRef e)
		{
			return GetEdgePoints(e)[1];
		}

		internal bool[] ReadObserver(object[] values)
		{
			return EditorUtils.Args<bool>(((string)values[0]).IsNullOrWhiteSpace());
		}

		internal int SelectObserver(LayerPathNode c1, LayerPathNode c2)
		{
			return string.Compare(c1.name, c2.name, StringComparison.Ordinal);
		}

		internal int RemoveObserver(LayerIndexEntry l1, LayerIndexEntry l2)
		{
			return string.Compare(l1.layer.name, l2.layer.name, StringComparison.Ordinal);
		}

		internal string InstantiateObserver(string n)
		{
			return n;
		}

		internal bool AwakeObserver(LayerPathNode c2)
		{
			return c2.layers.Count > 0;
		}

		internal AnimatorState ResetObserver(ChildAnimatorState s)
		{
			return s.state;
		}

		internal AnimatorState FlushObserver(ChildAnimatorState cs)
		{
			return cs.state;
		}

		internal string ConnectObserver(ChildAnimatorState cs)
		{
			return EditorUtils.StripNumberSuffix(cs.state.name);
		}

		internal object CalculateObserver()
		{
			return layerControllerViewType.GetMethod("get_renameOverlay").Invoke(GetLayerControllerView(), null);
		}

		internal void TestObserver(bool accepted)
		{
			if (accepted)
			{
				RenameStates(ActiveStateMachine(), selectedStates, stateRenameOverlay.Name());
			}
		}

		internal bool MapObserver(MethodInfo m)
		{
			return m.Name == "AddState";
		}

		internal bool ValidateObserver(MethodInfo m2)
		{
			if (m2.Name == "CreateEdges")
			{
				return m2.GetParameters().Length == 3;
			}
			return false;
		}

		internal bool CustomizeObserver(UnityEngine.Object o)
		{
			if (!(o is GameObject { scene: var scene }))
			{
				return false;
			}
			return scene.isLoaded;
		}

		internal bool RateObserver(UnityEngine.Object o)
		{
			return o is Motion;
		}

		internal void DestroyObserver(object data)
		{
			AnimatorStateTransition col = null;
			if (data is AnimatorState destinationState)
			{
				col = RootStateMachine().AddAnyStateTransition(destinationState);
			}
			else if (data is AnimatorStateMachine animatorStateMachine)
			{
				col = (animatorStateMachine.states.IsNullOrEmpty() ? RootStateMachine().anyStateTransitions.Last() : RootStateMachine().AddAnyStateTransition(animatorStateMachine));
			}
			CopyTransitionSettings(GetSettings().defaultTransition, col);
		}
	}

	[CompilerGenerated]
	private sealed class _003C_003Ec__DisplayClass186_0
	{
		public string m_ObjectDefinition;

		internal string RunObserver(string key, ref _003C_003Ec__DisplayClass186_1 _003C_003Ec__DisplayClass186_1_0, ref _003C_003Ec__DisplayClass186_2 _003C_003Ec__DisplayClass186_2_0)
		{
			return DecryptSessionValue(SessionState.GetString(HashSessionReadKey(m_ObjectDefinition + key, ref _003C_003Ec__DisplayClass186_2_0), string.Empty), ref _003C_003Ec__DisplayClass186_1_0);
		}

		internal void CloneObserver()
		{
			List<(string, string)> list = BuildRequestFields("verifylicense");
			AppendRequestHash(list);
			SendServerCommand(BuildJsonObject(list.ToArray())).HandleTask(delegate(JsonObject response)
			{
				_003C_003Ec__DisplayClass186_3 _003C_003Ec__DisplayClass186_ = new _003C_003Ec__DisplayClass186_3
				{
					m_MerchantDefinition = this,
					valueDefinition = response
				};
				isVerifyingLicense = false;
				licenseKeyEntryRequired = true;
				HandleServerResponse(_003C_003Ec__DisplayClass186_.valueDefinition, _003C_003Ec__DisplayClass186_.DeleteObserver, ResetLicenseState, t2stop: false);
			}, _003C_003Ec.watcherInitializer.CollectProperty, null, null, RepaintOpenWindowsDelayed);
		}

		internal void LoginObserver(JsonObject response)
		{
			_003C_003Ec__DisplayClass186_3 _003C_003Ec__DisplayClass186_ = new _003C_003Ec__DisplayClass186_3
			{
				m_MerchantDefinition = this,
				valueDefinition = response
			};
			isVerifyingLicense = false;
			licenseKeyEntryRequired = true;
			HandleServerResponse(_003C_003Ec__DisplayClass186_.valueDefinition, _003C_003Ec__DisplayClass186_.DeleteObserver, ResetLicenseState, t2stop: false);
		}

		internal void ReflectObserver(string key, string value, ref _003C_003Ec__DisplayClass186_4 _003C_003Ec__DisplayClass186_4_0, ref _003C_003Ec__DisplayClass186_5 _003C_003Ec__DisplayClass186_5_0)
		{
			SessionState.SetString(HashSessionWriteKey(m_ObjectDefinition + key, ref _003C_003Ec__DisplayClass186_5_0), EncryptSessionValue(value, ref _003C_003Ec__DisplayClass186_4_0));
		}
	}

	[StructLayout(LayoutKind.Auto)]
	[CompilerGenerated]
	private struct _003C_003Ec__DisplayClass186_1
	{
		public AesManaged utilsDefinition;
	}

	[StructLayout(LayoutKind.Auto)]
	[CompilerGenerated]
	private struct _003C_003Ec__DisplayClass186_2
	{
		public HMACSHA1 _ValDefinition;
	}

	[CompilerGenerated]
	private sealed class _003C_003Ec__DisplayClass186_3
	{
		public JsonObject valueDefinition;

		public _003C_003Ec__DisplayClass186_0 m_MerchantDefinition;

		internal void DeleteObserver()
		{
			try
			{
				string text = valueDefinition.Item("date");
				if (!(RefreshDateStamp() != text))
				{
					licenseUsername = valueDefinition.Item("username");
					licenseVariant = valueDefinition.Item("variant");
					licenseToken = valueDefinition.Item("token");
					RefreshLicensedToDisplayName();
					ComputeDeviceDateFingerprint();
					string param = valueDefinition.Item("message");
					if (!licenseRestoredFromCache)
					{
						Log(param);
					}
					isLicensed = true;
					GetSettings().a_HasSucceededLastVerification.SetValue(excludeparam: true);
					EditorPrefs.SetString("yOk0XCnENLMO6DIF8cYpSg==LK", licenseKey);
					_003C_003Ec__DisplayClass186_4 _003C_003Ec__DisplayClass186_4_ = default(_003C_003Ec__DisplayClass186_4);
					_003C_003Ec__DisplayClass186_4_.authenticationDefinition = new AesManaged();
					try
					{
						_003C_003Ec__DisplayClass186_4_.authenticationDefinition.Key = Convert.FromBase64String("3epqD3d1DrDCuf1yV3SkFhrll8jVCc4dbC0P1PhU/NA=");
						_003C_003Ec__DisplayClass186_4_.authenticationDefinition.IV = Convert.FromBase64String("MTOuc+v23iVKtf8SLX3WxQ==");
						_003C_003Ec__DisplayClass186_5 _003C_003Ec__DisplayClass186_5_ = default(_003C_003Ec__DisplayClass186_5);
						_003C_003Ec__DisplayClass186_5_.m_ReponseDefinition = new HMACSHA1(Encoding.UTF8.GetBytes(m_MerchantDefinition.m_ObjectDefinition));
						try
						{
							m_MerchantDefinition.ReflectObserver("date", currentDateStamp, ref _003C_003Ec__DisplayClass186_4_, ref _003C_003Ec__DisplayClass186_5_);
							m_MerchantDefinition.ReflectObserver("u", licenseUsername, ref _003C_003Ec__DisplayClass186_4_, ref _003C_003Ec__DisplayClass186_5_);
							m_MerchantDefinition.ReflectObserver("v", licenseVariant, ref _003C_003Ec__DisplayClass186_4_, ref _003C_003Ec__DisplayClass186_5_);
							m_MerchantDefinition.ReflectObserver("r", licenseToken, ref _003C_003Ec__DisplayClass186_4_, ref _003C_003Ec__DisplayClass186_5_);
							m_MerchantDefinition.ReflectObserver("m", hardwareId, ref _003C_003Ec__DisplayClass186_4_, ref _003C_003Ec__DisplayClass186_5_);
						}
						finally
						{
							if (_003C_003Ec__DisplayClass186_5_.m_ReponseDefinition != null)
							{
								((IDisposable)_003C_003Ec__DisplayClass186_5_.m_ReponseDefinition).Dispose();
							}
						}
					}
					finally
					{
						if (_003C_003Ec__DisplayClass186_4_.authenticationDefinition != null)
						{
							((IDisposable)_003C_003Ec__DisplayClass186_4_.authenticationDefinition).Dispose();
						}
					}
					SessionState.SetBool(m_MerchantDefinition.m_ObjectDefinition, value: true);
					if (!new Func<bool>(_003C_003Ec.watcherInitializer.ViewProperty)())
					{
						ResetLicenseState();
					}
					FlushLicensedCallbacks(applyident: false);
				}
				else
				{
					Log("Date Mismatch! Please make sure your system's date is correct.\nLocal: " + currentDateStamp + "  |  Remote: " + text, CustomLogType.Error);
					licenseCheckRetryOffered = true;
					ResetLicenseState();
				}
			}
			catch (Exception exception)
			{
				UnityEngine.Debug.LogException(exception);
			}
		}
	}

	[StructLayout(LayoutKind.Auto)]
	[CompilerGenerated]
	private struct _003C_003Ec__DisplayClass186_4
	{
		public AesManaged authenticationDefinition;
	}

	[StructLayout(LayoutKind.Auto)]
	[CompilerGenerated]
	private struct _003C_003Ec__DisplayClass186_5
	{
		public HMACSHA1 m_ReponseDefinition;
	}

	[StructLayout(LayoutKind.Auto)]
	[CompilerGenerated]
	private struct _003C_003Ec__DisplayClass192_1
	{
		public AesManaged clientDefinition;
	}

	[CompilerGenerated]
	private sealed class _003C_003Ec__DisplayClass192_3
	{
		public string[] m_DescriptorDefinition;

		internal bool LogoutObserver(string v)
		{
			return v == m_DescriptorDefinition[0];
		}
	}

	[CompilerGenerated]
	private sealed class _003C_003Ec__DisplayClass239_0
	{
		public JsonObject serviceDefinition;

		internal void InterruptObserver()
		{
			transferTargetEmail = serviceDefinition.Item("transfer_email");
			transferCodeSent = true;
		}
	}

	[CompilerGenerated]
	private sealed class _003C_003Ec__DisplayClass308_0
	{
		public AnimatorStateTransition serverReg;

		internal bool InvokeServer(ChildAnimatorState c)
		{
			return c.state == serverReg.destinationState;
		}
	}

	[CompilerGenerated]
	private sealed class _003C_003Ec__DisplayClass370_1
	{
		public string _ResolverReg;

		internal bool VisitServer(UnityEngine.AnimatorControllerParameter p2)
		{
			return p2.name != _ResolverReg;
		}
	}

	[StructLayout(LayoutKind.Auto)]
	[CompilerGenerated]
	private struct _003C_003Ec__DisplayClass383_1
	{
		public bool m_RequestReg;

		public string m_PrinterReg;
	}

	[StructLayout(LayoutKind.Auto)]
	[CompilerGenerated]
	private struct _003C_003Ec__DisplayClass383_2
	{
		public UnityEditor.Animations.AnimatorControllerLayer _WriterReg;
	}

	[StructLayout(LayoutKind.Auto)]
	[CompilerGenerated]
	private struct _003C_003Ec__DisplayClass383_3
	{
		public AnimatorState _ParamsReg;
	}

	[StructLayout(LayoutKind.Auto)]
	[CompilerGenerated]
	private struct _003C_003Ec__DisplayClass384_0
	{
		public string listenerReg;

		public UnityEngine.AnimatorControllerParameterType m_GetterReg;

		public UnityEngine.AnimatorControllerParameterType m_InterceptorReg;
	}

	[CompilerGenerated]
	private sealed class _003C_003Ec__DisplayClass410_1
	{
		public AnimatorStateTransition _AccountReg;

		internal bool SetupThread(ChildAnimatorState c)
		{
			return _AccountReg.destinationState == c.state;
		}

		internal bool EnableThread(ChildAnimatorStateMachine c)
		{
			return _AccountReg.destinationStateMachine == c.stateMachine;
		}
	}

	[CompilerGenerated]
	private sealed class _003C_003Ec__DisplayClass413_1
	{
		public AnimatorStateTransition _ParamReg;

		public Action<AnimatorCondition> _ModelReg;

		internal void CancelThread(AnimatorCondition c)
		{
			_ParamReg.AddCondition(c.mode, c.threshold, c.parameter);
		}
	}

	[CompilerGenerated]
	private sealed class _003C_003Ec__DisplayClass413_2
	{
		public AnimatorTransitionBase _TokenizerReg;

		public Action<AnimatorCondition> decoratorReg;

		internal void CountThread(AnimatorCondition c)
		{
			_TokenizerReg.AddCondition(c.mode, c.threshold, c.parameter);
		}
	}

	[CompilerGenerated]
	private sealed class _003C_003Ec__DisplayClass413_3
	{
		public AnimatorStateTransition _ComparatorReg;

		public Action<AnimatorCondition> m_ExceptionReg;

		internal void DisableThread(AnimatorCondition c)
		{
			_ComparatorReg.AddCondition(c.mode, c.threshold, c.parameter);
		}
	}

	[CompilerGenerated]
	private sealed class _003C_003Ec__DisplayClass420_1
	{
		public AnimatorStateTransition _ValueReg;

		internal bool QueryThread(ChildAnimatorState s)
		{
			return s.state == _ValueReg.destinationState;
		}
	}

	[CompilerGenerated]
	private sealed class _003C_003Ec__DisplayClass430_0
	{
		public AnimatorGraphReflection.TransitionEditionInfo m_MerchantReg;

		internal void AddThread(AnimatorState s)
		{
			CopyTransitionData(m_MerchantReg.transition, s.AddTransition((AnimatorState)null));
		}
	}

	[CompilerGenerated]
	private sealed class _003C_003Ec__DisplayClass483_1
	{
		public EditorCurveBinding parserReg;

		internal bool MapThread(string p)
		{
			return p == parserReg.propertyName;
		}
	}

	[CompilerGenerated]
	private sealed class _003C_003Ec__DisplayClass670_1
	{
		public UnityEditor.Animations.BlendTree visitorTests;

		internal ChildMotion CollectThread(Motion m)
		{
			return new ChildMotion
			{
				motion = m,
				timeScale = 1f,
				threshold = 0f,
				directBlendParameter = visitorTests.blendParameter
			};
		}
	}

	private static EditorWindow activeWindow;

	private static UnityEditor.Animations.AnimatorController currentController;

	private static AnimatorStateMachine rootStateMachine;

	private static AnimatorStateMachine activeStateMachine;

	private static Vector2 windowScroll;

	private static int thresholdControlCounter;

	private static bool writeDefaultsPanelOpen;

	private static bool subAssetPanelOpen;

	private static bool stateSectionVisible;

	private static bool anyStateNodeSelected;

	private static bool entryNodeSelected;

	private static bool exitNodeSelected;

	private static bool hasStateTransitionSelected;

	private static bool hasPlainTransitionSelected;

	private static bool showSharedConditions = true;

	private static string[] exitTransitionNames;

	private static string[] parameterNames;

	private static string[] boolParameterNames;

	private static string[] floatParameterNames;

	private static StateMachineBehaviour[] copiedBehaviours;

	private static ControllerAssetInventory assetInventory;

	private static AnimatorStateTransition[] mixedValueTransitionPair;

	private static SerializedObject mixedValueTransitionSerialized;

	private static readonly List<AnimatorGraphReflection.GraphNodeRef> emptyNodeSelection = new List<AnimatorGraphReflection.GraphNodeRef>();

	private static readonly ConcurrentBag<AnimatorGraphReflection.GraphEdgeRef> emptyEdgeSelection = new ConcurrentBag<AnimatorGraphReflection.GraphEdgeRef>();

	private static List<AnimatorTransitionBase> conditionEditorTransitions = new List<AnimatorTransitionBase>();

	private static SerializedObject selectedStatesSerialized;

	private static SerializedObject transitionInspectorSerialized;

	private static AnimatorStateMachine[] selectedStateMachines;

	private static AnimatorStateMachine[] multiTransitionStateMachines;

	private static List<AnimatorState> multiTransitionStates = new List<AnimatorState>();

	private static List<AnimatorState> selectedStates = new List<AnimatorState>();

	private static List<AnimatorGraphReflection.GraphNodeRef> selectedNodes;

	private static ConcurrentBag<AnimatorGraphReflection.GraphEdgeRef> selectedEdges;

	private static List<AnimatorGraphReflection.TransitionEditionInfo> selectedTransitionEdits;

	private static AnimatorTransitionBase[] exitNodeIncomingTransitions;

	private static List<AnimatorStateTransition> selectedStateTransitions = new List<AnimatorStateTransition>();

	private static List<AnimatorTransitionBase> selectedTransitions = new List<AnimatorTransitionBase>();

	private static AnimatorGraphReflection.TransitionEditionInfo focusedTransition;

	private static AnimatorStateTransition copiedTransitionSettings;

	private static List<AnimatorGraphReflection.TransitionEditionInfo> pendingTransitionEdits = new List<AnimatorGraphReflection.TransitionEditionInfo>();

	private static List<AnimatorCondition> copiedConditions = new List<AnimatorCondition>();

	private static readonly Dictionary<string, GUIStyle> stateStylesByTag = new Dictionary<string, GUIStyle>();

	private static readonly HashSet<string> cosmeticOnlyStyleNames = new HashSet<string>();

	private static readonly List<string> styleMenuNames = new List<string>();

	private static Dictionary<string, GUIStyle> unityNodeStyleCache;

	private static GUIStyle defaultStateNodeStyle;

	private static TrackingControlEditor trackingControlEditor;

	private static List<BehaviourPropertyMultiEditor> parameterDriverEditors = new List<BehaviourPropertyMultiEditor>();

	private static ReorderableList parameterDriverList;

	private static List<AnimatorTypeCache.ParameterDriverBinding> parameterDriverBindings = new List<AnimatorTypeCache.ParameterDriverBinding>();

	private static bool allStatesHaveTrackingControl;

	private static FieldInfo layerEditorField;

	private static FieldInfo previewAnimatorField;

	private static PropertyInfo liveLinkProperty;

	private static PropertyInfo selectedLayerIndexProperty;

	private static MethodInfo activeGraphGUIGetter;

	private static MethodInfo getEdgePointsMethod;

	private static bool bugReporterOpen;

	private static bool unusedLicensingFlag;

	private static string unusedLicensingText;

	private static bool feedbackPanelOpen;

	private static bool isSendingFeedback;

	private static string feedbackText;

	private static string licenseUsername;

	private static string licensedToDisplayName;

	private static string licenseVariant;

	private static string licenseKey = "";

	private static string transferVerificationCode = "";

	private static string transferTargetEmail = "";

	private static string sessionId;

	private static bool serverWarnedTooManyAttempts;

	private static bool licenseKeyEntryRequired;

	private static bool licenseCheckRetryOffered;

	private static bool licenseCheckedThisSession;

	private static float retryAllowedAtRealtime;

	private static string currentDateStamp;

	private static bool isActivatingLicense;

	private static bool isVerifyingLicense;

	private static string unreadDeviceDateFingerprint;

	private static string hardwareId;

	private static string licenseToken;

	private static bool isLicensed;

	private static bool licenseRestoredFromCache;

	private static bool licensedCallbacksFlushed;

	private static Action pendingLicensedCallbacks;

	private static Action pendingResetCallbacks;

	private static readonly Type[] repaintTargetTypes = new Type[2]
	{
		typeof(ControllerEditor),
		typeof(ControllerEditorWindow)
	};

	private static bool showingTransferPanel;

	private static bool transferCodeSent;

	private static bool isRequestingTransferCode;

	private static bool isConfirmingTransfer;

	private static bool isDownloadingUpdate;

	private static bool isCheckingForUpdate;

	private static bool hasCheckedForUpdate;

	private static bool updateAvailable;

	private static readonly AnimBool updateFoldout = new AnimBool();

	private static readonly AnimBool announcementFoldout = new AnimBool();

	private static readonly VersionNumber currentVersion = "3.3.2";

	private static readonly (string, string)[] extraMenuLinks = new(string, string)[1] { ("Templates", "https://notes.sleightly.dev/templates/") };

	private static List<ConditionMultiEditor> sharedConditionEditors = new List<ConditionMultiEditor>();

	private static List<ConditionMultiEditor> allConditionEditors = new List<ConditionMultiEditor>();

	private static List<ConditionMultiEditor> focusedConditionEditors = new List<ConditionMultiEditor>();

	private static ReorderableList sharedConditionList;

	private static ReorderableList allConditionList;

	private static ReorderableList focusedConditionList;

	private static int subAssetTabIndex = -1;

	private static SerializedProperty stateNameProperty;

	private static SerializedProperty stateTagProperty;

	private static SerializedProperty stateMotionProperty;

	private static SerializedProperty stateSpeedProperty;

	private static SerializedProperty stateSpeedParameterProperty;

	private static SerializedProperty stateTimeParameterProperty;

	private static SerializedProperty stateMirrorProperty;

	private static SerializedProperty stateCycleOffsetProperty;

	private static SerializedProperty stateIkOnFeetProperty;

	private static SerializedProperty stateWriteDefaultsProperty;

	private static SerializedProperty stateSpeedParameterActiveProperty;

	private static SerializedProperty stateTimeParameterActiveProperty;

	private static SerializedProperty stateMirrorParameterActiveProperty;

	private static SerializedProperty stateCycleOffsetParameterActiveProperty;

	private static SerializedProperty stateMirrorParameterProperty;

	private static SerializedProperty stateCycleOffsetParameterProperty;

	private static bool replicateTransitionsMode;

	private static bool redirectTransitionsMode;

	private static bool makeMultipleTransitionsMode;

	private static SerializedProperty transitionHasExitTimeProperty;

	private static SerializedProperty transitionExitTimeProperty;

	private static SerializedProperty transitionHasFixedDurationProperty;

	private static SerializedProperty transitionDurationProperty;

	private static SerializedProperty transitionOffsetProperty;

	private static SerializedProperty transitionInterruptionSourceProperty;

	private static SerializedProperty transitionOrderedInterruptionProperty;

	private static SerializedProperty transitionCanTransitionToSelfProperty;

	private static SerializedProperty transitionSoloProperty;

	private static SerializedProperty transitionMuteProperty;

	private static bool transitionSectionVisible;

	private static Type[] componentTypes;

	private static readonly Dictionary<Type, string[]> animatablePropertiesByType = new Dictionary<Type, string[]>();

	private static readonly Dictionary<Shader, string[]> materialPropertiesByShader = new Dictionary<Shader, string[]>();

	private static UnityEditor.Animations.AnimatorController actionTargetController;

	private static string actionSourceName;

	private static string actionReplacementName;

	private static string actionFilterText;

	private static bool matchWholeWord = true;

	private static bool addRequiredParameters = true;

	private static string copiedParameterSuffix;

	private static ControllerAction selectedAction = ControllerAction.Copy;

	private static ActionMode actionScope = ActionMode.CurrentController;

	private static MoveMode copySourceScope = MoveMode.CurrentLayer;

	private MoveDestination copyDestination;

	private static EditorWindow animationWindow;

	private static GameObject previewRoot;

	private static Animator previewAnimator;

	private static object unusedPreviewObject;

	private static bool forceGameObjectSelectionUpdate;

	private static UnityEditor.Animations.AnimatorController overrideAnimationController;

	private static bool overrideAnimationRootActive;

	private static GameObject overrideAnimationRoot;

	private static Type animationWindowType;

	private static Type animationWindowStateType;

	private static Type animationWindowHierarchyGUIType;

	private static Type animEditorType;

	private static Type animationWindowControlType;

	private static Type animationWindowSelectionItemType;

	private static PropertyInfo animationWindowStateProperty;

	private static PropertyInfo activeAnimationClipProperty;

	private static PropertyInfo activeRootGameObjectProperty;

	private static PropertyInfo activeGameObjectProperty;

	private static PropertyInfo activeScriptableObjectProperty;

	private static FieldInfo hierarchyNodeBindingField;

	private static bool propertyEditingMenuAllowed;

	private static List<object> interactedHierarchyNodes;

	private static Rect unusedGraphRect;

	private static Type graphGUIType;

	private static Type graphEdgeType;

	private static Type graphStylesType;

	private static FieldInfo graphBackgroundStyleField;

	private static Texture2D graphBackgroundTexture;

	private static readonly HashSet<Vector3> animatedEdgeArrowPoints = new HashSet<Vector3>();

	private static bool arrowLerpEnabled;

	private static bool animatingSelectedEdges;

	private static Type animatorControllerToolType;

	private static Type graphType;

	private static Type blendTreeGraphGUIType;

	private static Type stateMachineGraphGUIType;

	private static Type stateMachineGraphType;

	private static Type edgeGUIType;

	private static bool repaintGraphRequested;

	private static bool rebuildGraphRequested;

	private static MethodInfo rebuildGraphMethod;

	private static bool insideGraphGui;

	private static object layerControllerView;

	private static Type layerControllerViewType;

	private static Type layerSettingsWindowType;

	private static FieldInfo layerScrollField;

	private static MethodInfo onRemoveLayerMethod;

	private static MethodInfo layerRenameEndMethod;

	private static MethodInfo showAtPositionMethod;

	private static FieldInfo layerListField;

	private static FieldInfo layerViewHostField;

	private static FieldInfo toolAnimatorControllerField;

	private static MethodInfo keyboardHandlingMethod;

	private static bool templateDropdownArmed = true;

	private static Vector2 categoryLayerScroll;

	private static UnityEditor.Animations.AnimatorController[] layerTemplateControllers;

	private static string[] layerTemplateNames;

	private static LayerViewViewType layerViewType = LayerViewViewType.DefaultView;

	private static LayerPathNode layerCategoryRoot;

	private static LayerPathNode currentLayerCategory;

	private static ReorderableList categoryLayerList;

	private static ReorderableList unityLayerList;

	private static string[] categoryNames;

	private static bool categoryViewDrewLayerList;

	private static bool frameLayerRequested;

	private static ReorderableList.ElementCallbackDelegate drawLayerCallback;

	private static ReorderableList.SelectCallbackDelegate selectLayerCallback;

	private static ReorderableList.SelectCallbackDelegate mouseUpLayerCallback;

	private static RenameOverlayWrapper layerRenameOverlay;

	private static RenameOverlayWrapper stateRenameOverlay;

	private static MethodInfo addBreadCrumbMethod;

	private static ConstructorInfo menuItemConstructor;

	private static GenericMenu contextMenu;

	private static Type stateMachineNodeBaseType;

	private static Type graphNodeType;

	private static Type blendTreeNodeType;

	private static Type edgeGUIPatchType;

	private static FieldInfo stateNodeStateField;

	private static FieldInfo blendTreeNodeMotionField;

	private static FieldInfo blendTreeNodeChildrenField;

	private static PropertyInfo blendTreeNodeParentProperty;

	private static MethodInfo entryNodeMakeTransitionCallback;

	private static MethodInfo anyStateNodeMakeTransitionCallback;

	private static MethodInfo stateNodeMakeTransitionCallback;

	private static MethodInfo stateMachineNodeMakeTransitionCallback;

	private static MethodInfo genericMenuForStateMachineNodeMethod;

	private static readonly MethodInfo applyDefaultStateSettingsMethod = HarmonyPatchManager.MethodOf<AnimatorState>(ApplyDefaultStateSettings);

	private static Node slotDragSourceNode;

	private static bool slotDragActive;

	private static bool transitionDragArmed;

	private static bool transitionDragPending;

	private static bool slotDraggingEnded;

	private static AnimatorStateTransition placeholderTransition;

	private static AnimatorState placeholderTransitionTarget;

	private static Vector2 currentNodeSize;

	private static bool dragAndDropPending;

	private static AnimatorState quickToggleState;

	private static UnityEngine.AnimatorControllerParameter[] parameterViewParameters;

	private static FieldInfo parameterViewScrollField;

	private static Type parameterControllerViewType;

	private static int unusedNodeIndex;

	private static Vector2 categoryMenuMousePosition;

	private static Node pendingTransitionSourceNode;

	private static int pendingTransitionSourceKind;

	private static bool nodeContextClickPending;

	private static bool replaceTransitionsDefault;

	private static bool replaceTransitions;

	private static bool reverseModifiesValues;

	private static int contextLayerIndex;

	private static bool resumeTransitionDragAfterSlotDrag;

	private static AnimatorState blendTreeBreadcrumbState;

	private static UnityEditor.Animations.AnimatorController layerContextController;

	private static UnityEditor.Animations.AnimatorControllerLayer copiedLayer;

	private static MethodInfo findClosestEdgeMethod;

	private static MethodInfo advancedPopupMethod;

	private static MethodInfo playControlsOnGUIMethod;

	private static MethodInfo getBuiltinSkinMethod;

	private static void RepaintWindow()
	{
		if (activeWindow != null)
		{
			activeWindow.Repaint();
		}
	}

	[SpecialName]
	internal static UnityEditor.Animations.AnimatorController ActiveController()
	{
		if (!currentController)
		{
			SyncCurrentController();
		}
		return currentController;
	}

	[SpecialName]
	internal static void SetCurrentController(UnityEditor.Animations.AnimatorController v)
	{
		if (currentController != v)
		{
			currentController = v;
			RebuildLayerCategories();
		}
	}

	[SpecialName]
	private static AnimatorStateMachine RootStateMachine()
	{
		if (!rootStateMachine)
		{
			SyncRootStateMachine();
		}
		return rootStateMachine;
	}

	[SpecialName]
	private static void SetRootStateMachine(AnimatorStateMachine var1)
	{
		if (rootStateMachine != var1)
		{
			rootStateMachine = var1;
			RefreshExitTransitionNames();
		}
	}

	[SpecialName]
	private static AnimatorStateMachine ActiveStateMachine()
	{
		if (!activeStateMachine)
		{
			SyncActiveStateMachine();
		}
		return activeStateMachine;
	}

	[SpecialName]
	private static void SetActiveStateMachine(AnimatorStateMachine instance)
	{
		if (activeStateMachine != instance)
		{
			activeStateMachine = instance;
			RepaintTargetWindows();
		}
	}

	[SpecialName]
	private static bool HasFocusedTransition()
	{
		return focusedTransition.transition != null;
	}

	[MenuItem("DreadTools/Controller Editor/Window %t", false, 200)]
	internal static void ShowWindow()
	{
		EditorWindow.GetWindow<ControllerEditor>(utility: false, " Controller Editor", focus: true).titleContent.image = EditorGUIUtility.IconContent("d_EditCollider").image;
	}

	private void OnGUI()
	{
		if (!DrawLicenseGate(this))
		{
			return;
		}
		Event current = Event.current;
		if ((current.keyCode != KeyCode.Return && current.keyCode != KeyCode.KeypadEnter) || current.type != EventType.KeyDown)
		{
			thresholdControlCounter = 0;
			using (new ScrollViewScope(ref windowScroll))
			{
				using (new GUILayout.HorizontalScope())
				{
					EditorSettings.BoolSetting[] array = new EditorSettings.BoolSetting[3]
					{
						EditorSettings.GetInstance().editingTransitions,
						EditorSettings.GetInstance().editingStates,
						EditorSettings.GetInstance().editingController
					};
					string[] array2 = new string[3] { "Transitions", "States", "Controller" };
					for (int i = 0; i < 3; i++)
					{
						EditorGUI.BeginChangeCheck();
						array[i].SetValue(EditorUtils.ToggleButton(array[i], array2[i], EditorStyles.toolbarButton));
						if (EditorGUI.EndChangeCheck())
						{
							switch (i)
							{
							case 0:
								transitionSectionVisible = EditorSettings.GetInstance().editingTransitions;
								break;
							case 1:
								stateSectionVisible = EditorSettings.GetInstance().editingStates;
								break;
							}
						}
					}
				}
				EditorGUI.BeginDisabledGroup(!ActiveController());
				using (new GUILayout.VerticalScope(EditorUtils.styles().bigTitleBackground))
				{
					using (new GUILayout.HorizontalScope())
					{
						GUILayout.Space(18f);
						if (ActiveStateMachine() != null)
						{
							GUILayout.Label(ActiveStateMachine().name, EditorUtils.styles().centeredMiniLabel, GUILayout.ExpandWidth(expand: true));
						}
						else
						{
							GUILayout.Label("No Active Machine", EditorUtils.styles().centeredMiniLabel, GUILayout.ExpandWidth(expand: true));
						}
						EditorGUI.EndDisabledGroup();
						if (EditorUtils.Button(EditorUtils.contents().inspectorWindow, GUIStyle.none, GUILayout.Width(18f), GUILayout.Height(18f)) && EditorUtility.DisplayDialog("Instructions", "Open Controller Editor's Online Manual?", "Open", "Cancel"))
						{
							Application.OpenURL("https://notes.sleightly.dev/ceditor");
						}
						if (EditorUtils.Button(EditorUtils.contents().settings, GUIStyle.none, GUILayout.Width(18f), GUILayout.Height(18f)))
						{
							ControllerEditorWindow.ShowWindow();
						}
						EditorGUI.BeginDisabledGroup(!ActiveController());
					}
					if ((bool)RootStateMachine() && exitTransitionNames.Length != 0)
					{
						using (new GUILayout.HorizontalScope())
						{
							GUILayout.FlexibleSpace();
							for (int j = 0; j < exitTransitionNames.Length; j++)
							{
								GUILayout.Label(exitTransitionNames[j], "AssetLabel");
							}
							GUILayout.FlexibleSpace();
						}
					}
				}
				EditorGUI.EndDisabledGroup();
				EditorUtils.Separator();
				DrawTransitionSection();
				SeparatorIf(transitionSectionVisible && (stateSectionVisible || EditorSettings.GetInstance().editingController.GetValue()));
				DrawStateSection();
				SeparatorIf(stateSectionVisible && EditorSettings.GetInstance().editingController.GetValue());
				DrawControllerSection();
				DrawToolFooter();
				HarmonyPatchManager.DrawPatchWarning();
				return;
			}
		}
		GUI.FocusControl(null);
		Repaint();
	}

	private static void SyncSelection()
	{
		if (!((Func<bool>)delegate
		{
			using HMACSHA256 hMACSHA = new HMACSHA256(Encoding.UTF8.GetBytes("z)lSj/1y p,A|I}oK^.}}< HC<dus8CGLPT6AdJi/Z)jj=*mX4V2# &x8Au~4ajsR# 27*Bh{F/o NM{aX4:jl4D/ N.gqjC.-kUtO'++JQF>?S+_)ieHv)O?`1EJ-w[" + licenseKey));
			return licenseToken == Convert.ToBase64String(hMACSHA.ComputeHash(Encoding.UTF8.GetBytes(currentDateStamp + hardwareId)));
		})())
		{
			return;
		}
		if ((bool)EditorSettings.GetInstance().aw_active && (bool)EditorSettings.GetInstance().aw_autoSwitchClip && Selection.activeObject is AnimatorState { motion: AnimationClip motion })
		{
			SetActiveAnimationClip(motion);
		}
		stateRenameOverlay.EndRename(isconfig: true);
		selectedNodes = AnimatorGraphReflection.GraphAccessors.SelectedNodes()?.ToList() ?? emptyNodeSelection;
		selectedEdges = AnimatorGraphReflection.GraphAccessors.SelectedEdges() ?? emptyEdgeSelection;
		selectedTransitionEdits = new List<AnimatorGraphReflection.TransitionEditionInfo>();
		foreach (AnimatorGraphReflection.GraphEdgeRef selectedEdge in selectedEdges)
		{
			selectedTransitionEdits.AddRange(selectedEdge.GetTransitions());
		}
		hasStateTransitionSelected = false;
		hasPlainTransitionSelected = false;
		bool flag = !makeMultipleTransitionsMode && selectedNodes.Any((AnimatorGraphReflection.GraphNodeRef nw) => nw.Node() == AnimatorGraphReflection.GraphAccessors.EntryNode().Node());
		bool flag2 = !makeMultipleTransitionsMode && selectedNodes.Any((AnimatorGraphReflection.GraphNodeRef nw) => nw.Node() == AnimatorGraphReflection.GraphAccessors.AnyStateNode().Node());
		entryNodeSelected |= flag;
		anyStateNodeSelected |= flag2;
		exitNodeSelected = selectedNodes.Any((AnimatorGraphReflection.GraphNodeRef nw) => nw.Node() == AnimatorGraphReflection.GraphAccessors.ExitNode().Node());
		bool flag3 = false;
		foreach (UnityEngine.Object item in Selection.objects.WhereNotNull())
		{
			if (HasFocusedTransition())
			{
				flag3 |= item == focusedTransition.transition;
			}
			Type type = item.GetType();
			if (!hasStateTransitionSelected && type == typeof(AnimatorStateTransition))
			{
				hasStateTransitionSelected = true;
			}
			else if (!hasPlainTransitionSelected && type == typeof(AnimatorTransition))
			{
				hasPlainTransitionSelected = true;
			}
			if (hasStateTransitionSelected && hasPlainTransitionSelected && (!HasFocusedTransition() || flag3))
			{
				break;
			}
		}
		if (!makeMultipleTransitionsMode)
		{
			if (!flag2)
			{
				anyStateNodeSelected = false;
			}
			if (!flag)
			{
				entryNodeSelected = false;
			}
		}
		if (!flag3)
		{
			focusedTransition = default(AnimatorGraphReflection.TransitionEditionInfo);
		}
		if (AnimatorGraphReflection.GraphAccessors.ExitNode() != null && AnimatorGraphReflection.GraphAccessors.ExitNode().Node() != null)
		{
			exitNodeIncomingTransitions = AnimatorGraphReflection.GraphAccessors.ExitNode().IncomingTransitions().ToArray();
		}
		AnimatorTransitionBase[] filtered = Selection.GetFiltered<AnimatorTransitionBase>(SelectionMode.Editable);
		selectedTransitions = selectedTransitionEdits.Select((AnimatorGraphReflection.TransitionEditionInfo t) => t.transition).ToList();
		sharedConditionEditors = BuildSharedConditionEditors(selectedTransitions);
		AnimatorState[] filtered2 = Selection.GetFiltered<AnimatorState>(SelectionMode.Editable);
		selectedStates = filtered2.ToList();
		object obj;
		if (selectedStates.Count <= 0)
		{
			obj = null;
		}
		else
		{
			UnityEngine.Object[] objs = filtered2;
			obj = new SerializedObject(objs);
		}
		selectedStatesSerialized = (SerializedObject)obj;
		selectedStateMachines = Selection.GetFiltered<AnimatorStateMachine>(SelectionMode.Editable);
		if (selectedTransitionEdits.Count != 0)
		{
			List<ConditionMultiEditor> list = new List<ConditionMultiEditor>();
			AnimatorTransitionBase[] array = conditionEditorTransitions.Where((AnimatorTransitionBase t) => !selectedTransitions.Contains(t)).ToArray();
			AnimatorTransitionBase[] array2 = array;
			foreach (AnimatorTransitionBase processReg in array2)
			{
				list.AddRange(allConditionEditors.Where((ConditionMultiEditor c) => c.targets[0].Item1 == processReg));
			}
			conditionEditorTransitions = conditionEditorTransitions.Except(array).ToList();
			allConditionEditors = allConditionEditors.Except(list).ToList();
			foreach (AnimatorTransitionBase item2 in selectedTransitions.Where((AnimatorTransitionBase t) => !conditionEditorTransitions.Contains(t)))
			{
				conditionEditorTransitions.Add(item2);
				for (int num2 = 0; num2 < item2.conditions.Length; num2++)
				{
					allConditionEditors.Add(new ConditionMultiEditor(item2, num2));
				}
			}
		}
		else
		{
			allConditionEditors.Clear();
			conditionEditorTransitions.Clear();
		}
		RebuildConditionList();
		selectedStateTransitions = Selection.GetFiltered<AnimatorStateTransition>(SelectionMode.Editable).ToList();
		RebuildTransitionInspector();
		RefreshInspectorProperties();
		if (!redirectTransitionsMode && !replicateTransitionsMode)
		{
			pendingTransitionEdits = selectedTransitionEdits.ToList();
		}
		if (!makeMultipleTransitionsMode)
		{
			multiTransitionStates = selectedStates;
			multiTransitionStateMachines = selectedStateMachines;
		}
		RefreshParameterNames();
		if (AnimatorTypeCache.IsVRCSDKAvailable())
		{
			RefreshParameterDriverBindings();
			RefreshTrackingControlState();
		}
		transitionSectionVisible = (bool)EditorSettings.GetInstance().editingTransitions || filtered.Length != 0;
		stateSectionVisible = (bool)EditorSettings.GetInstance().editingStates || selectedStates.Count > 0;
		RepaintWindow();
	}

	private void OnFocus()
	{
		SyncSelection();
	}

	private void RefreshConditionsAndRepaint()
	{
		RefreshSharedConditionEditors();
		Repaint();
	}

	private void OnDisable()
	{
		makeMultipleTransitionsMode = false;
		redirectTransitionsMode = false;
		replicateTransitionsMode = false;
		Undo.undoRedoPerformed = (Undo.UndoRedoCallback)Delegate.Remove(Undo.undoRedoPerformed, new Undo.UndoRedoCallback(RefreshConditionsAndRepaint));
	}

	private void ResetTransitionModes()
	{
		makeMultipleTransitionsMode = false;
		redirectTransitionsMode = false;
		replicateTransitionsMode = false;
	}

	private void OnEnable()
	{
		activeWindow = this;
		Undo.undoRedoPerformed = (Undo.UndoRedoCallback)Delegate.Remove(Undo.undoRedoPerformed, new Undo.UndoRedoCallback(RefreshConditionsAndRepaint));
		Undo.undoRedoPerformed = (Undo.UndoRedoCallback)Delegate.Combine(Undo.undoRedoPerformed, new Undo.UndoRedoCallback(RefreshConditionsAndRepaint));
		EditorApplication.playmodeStateChanged = (EditorApplication.CallbackFunction)Delegate.Remove(EditorApplication.playmodeStateChanged, new EditorApplication.CallbackFunction(ApplyGraphBackground));
		EditorApplication.playmodeStateChanged = (EditorApplication.CallbackFunction)Delegate.Combine(EditorApplication.playmodeStateChanged, new EditorApplication.CallbackFunction(ApplyGraphBackground));
		if (mixedValueTransitionPair == null)
		{
			mixedValueTransitionPair = new AnimatorStateTransition[2]
			{
				new AnimatorStateTransition
				{
					name = "a",
					canTransitionToSelf = false,
					duration = 0f,
					exitTime = 0f,
					hasExitTime = false,
					hasFixedDuration = false,
					interruptionSource = TransitionInterruptionSource.None,
					mute = false,
					offset = 0f,
					orderedInterruption = false,
					solo = false
				},
				new AnimatorStateTransition
				{
					name = "b",
					canTransitionToSelf = true,
					duration = 1f,
					exitTime = 1f,
					hasExitTime = true,
					hasFixedDuration = true,
					interruptionSource = TransitionInterruptionSource.Destination,
					mute = true,
					offset = 1f,
					orderedInterruption = true,
					solo = true
				}
			};
			UnityEngine.Object[] objs = mixedValueTransitionPair;
			mixedValueTransitionSerialized = new SerializedObject(objs);
		}
		transitionInspectorSerialized = mixedValueTransitionSerialized;
		RefreshInspectorProperties();
		RebuildConditionList();
		CreateParameterDriverList();
	}

	private static void InitializeEditorIntegration()
	{
		if (((Func<bool>)delegate
		{
			using HMACSHA256 hMACSHA = new HMACSHA256(Encoding.UTF8.GetBytes("z)lSj/1y p,A|I}oK^.}}< HC<dus8CGLPT6AdJi/Z)jj=*mX4V2# &x8Au~4ajsR# 27*Bh{F/o NM{aX4:jl4D/ N.gqjC.-kUtO'++JQF>?S+_)ieHv)O?`1EJ-w[" + licenseKey));
			return licenseToken == Convert.ToBase64String(hMACSHA.ComputeHash(Encoding.UTF8.GetBytes(currentDateStamp + hardwareId)));
		})())
		{
			Selection.selectionChanged = (Action)Delegate.Remove(Selection.selectionChanged, new Action(SyncSelection));
			Selection.selectionChanged = (Action)Delegate.Combine(Selection.selectionChanged, new Action(SyncSelection));
			PrimeAllReflection();
			ApplyHarmonyPatches();
			EditorUtils.DelayCallOnHierarchyGui(RebuildNodeStyles);
			SyncSelection();
			UpdateLayerElementHeight();
			rebuildGraphRequested = true;
		}
	}

	private static void PrimeAllReflection()
	{
		try
		{
			PrimeAnimatorToolReflection();
			PrimeGraphNodeReflection();
			PrimeLayerControllerViewReflection();
			if (((Func<bool>)delegate
			{
				using HMACSHA256 hMACSHA = new HMACSHA256(Encoding.UTF8.GetBytes("z)lSj/1y p,A|I}oK^.}}< HC<dus8CGLPT6AdJi/Z)jj=*mX4V2# &x8Au~4ajsR# 27*Bh{F/o NM{aX4:jl4D/ N.gqjC.-kUtO'++JQF>?S+_)ieHv)O?`1EJ-w[" + licenseKey));
				return licenseToken == Convert.ToBase64String(hMACSHA.ComputeHash(Encoding.UTF8.GetBytes(currentDateStamp + hardwareId)));
			})())
			{
				PrimeParameterViewReflection();
				PrimeAnimationWindowReflection();
				PrimeMenuAndLayerEditorReflection();
				PrimeGraphStyleReflection();
			}
		}
		catch (Exception exception)
		{
			UnityEngine.Debug.LogException(exception);
			throw;
		}
	}

	private static void ApplyHarmonyPatches()
	{
		PatchAnimationWindow();
		PatchParameterView();
		PatchLayerView();
		PatchGraphNodes();
		if (((Func<bool>)delegate
		{
			using HMACSHA256 hMACSHA = new HMACSHA256(Encoding.UTF8.GetBytes("z)lSj/1y p,A|I}oK^.}}< HC<dus8CGLPT6AdJi/Z)jj=*mX4V2# &x8Au~4ajsR# 27*Bh{F/o NM{aX4:jl4D/ N.gqjC.-kUtO'++JQF>?S+_)ieHv)O?`1EJ-w[" + licenseKey));
			return licenseToken == Convert.ToBase64String(hMACSHA.ComputeHash(Encoding.UTF8.GetBytes(currentDateStamp + hardwareId)));
		})())
		{
			PatchStatePaste();
			PatchEdgeAndGridGUI();
			PatchStateMachineGraphGUI();
			PatchGenericMenu();
		}
	}

	private static void RebuildNodeStyles()
	{
		if (unityNodeStyleCache == null)
		{
			unityNodeStyleCache = (Dictionary<string, GUIStyle>)EditorUtils.RequireQualifiedType("UnityEditor.Graphs.Styles, UnityEditor.Graphs, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null").GetAnyField("m_NodeStyleCache").GetValue(null);
		}
		unityNodeStyleCache.Clear();
		stateStylesByTag.Clear();
		cosmeticOnlyStyleNames.Clear();
		GUIStyle[] m_ObserverTests = new GUIStyle[4] { "flow node 0", "flow node 0 on", "flow node 5", "flow node 5 on" };
		defaultStateNodeStyle = new GUIStyle(m_ObserverTests[0])
		{
			fixedWidth = 200f,
			fixedHeight = 40f
		};
		Texture2D _ServerTests = new Texture2D(1, 64, TextureFormat.RGBA32, mipChain: false)
		{
			filterMode = FilterMode.Bilinear
		};
		for (int i = 0; i < 64; i++)
		{
			Color color = ((i > 40) ? new Color(0.961f, 0.655f, 0.176f) : new Color(0.973f, 0.757f, 0.267f));
			_ServerTests.SetPixel(0, i, color);
			_ServerTests.Apply();
		}
		AssetThread("ce_Note Sticky", (GUIStyle s) => new GUIStyle(s)
		{
			alignment = TextAnchor.UpperLeft,
			clipping = TextClipping.Overflow,
			fontStyle = FontStyle.Bold,
			overflow = new RectOffset(),
			contentOffset = default(Vector2),
			padding = new RectOffset(2, 2, 20, 2),
			wordWrap = true,
			fixedHeight = 100f,
			fixedWidth = 100f,
			normal = 
			{
				scaledBackgrounds = new Texture2D[1] { _ServerTests },
				textColor = Color.black
			}
		}, isCosmeticOnlyStyle: true);
		AssetThread("ce_Note", (GUIStyle s) => new GUIStyle(s)
		{
			alignment = TextAnchor.UpperLeft,
			clipping = TextClipping.Overflow,
			fontStyle = FontStyle.Bold,
			overflow = new RectOffset(),
			contentOffset = default(Vector2),
			padding = new RectOffset(2, 2, 2, 2),
			wordWrap = true,
			fixedHeight = 100f,
			fixedWidth = 100f,
			normal = 
			{
				scaledBackgrounds = new Texture2D[1] { EditorUtils.SharedColorTexture(Color.black) }
			}
		}, isCosmeticOnlyStyle: true);
		AssetThread("ce_Note Big", (GUIStyle s) => new GUIStyle(s)
		{
			alignment = TextAnchor.UpperLeft,
			clipping = TextClipping.Overflow,
			fontStyle = FontStyle.Bold,
			overflow = new RectOffset(),
			contentOffset = default(Vector2),
			padding = new RectOffset(2, 2, 2, 2),
			wordWrap = true,
			fixedHeight = 200f,
			fixedWidth = 200f,
			normal = 
			{
				scaledBackgrounds = new Texture2D[1] { EditorUtils.SharedColorTexture(Color.black) }
			}
		}, isCosmeticOnlyStyle: true);
		AssetThread("ce_Mini", (GUIStyle s) => new GUIStyle(s)
		{
			fixedHeight = 40f,
			fixedWidth = 100f
		});
		AssetThread("ce_Square", (GUIStyle s) => new GUIStyle(s)
		{
			fixedHeight = 40f,
			fixedWidth = 40f
		}, isCosmeticOnlyStyle: true);
		AssetThread("ce_Square Big", (GUIStyle s) => new GUIStyle(s)
		{
			fixedHeight = 80f,
			fixedWidth = 80f,
			alignment = TextAnchor.MiddleCenter
		});
		AssetThread("ce_Big", (GUIStyle s) => new GUIStyle(s)
		{
			fixedHeight = 80f,
			fixedWidth = 400f,
			fontSize = 20
		});
		AssetThread("ce_Tiny", (GUIStyle s) => new GUIStyle(s)
		{
			fixedWidth = 20f,
			fixedHeight = 20f,
			clipping = TextClipping.Clip
		}, isCosmeticOnlyStyle: true, hiddenFromList: true);
		AssetThread("ce_Dot", (GUIStyle s) => new GUIStyle(s)
		{
			fixedWidth = 10f,
			fixedHeight = 10f,
			clipping = TextClipping.Clip
		}, isCosmeticOnlyStyle: true, hiddenFromList: true);
		styleMenuNames.Sort();
		rebuildGraphRequested = true;
		void AssetThread(string name, Func<GUIStyle, GUIStyle> func, bool isCosmeticOnlyStyle = false, bool hiddenFromList = false)
		{
			for (int j = 0; j < 4; j++)
			{
				bool validatesecond = j > 1;
				bool isrule = j % 2 == 1;
				GUIStyle arg = m_ObserverTests[j];
				GUIStyle gUIStyle = func(arg);
				CacheNodeStyle(name, gUIStyle, isrule, validatesecond);
				if (j == 0)
				{
					stateStylesByTag.Add(name, gUIStyle);
				}
				if (isCosmeticOnlyStyle)
				{
					cosmeticOnlyStyleNames.Add(name);
				}
			}
			if (!hiddenFromList)
			{
				styleMenuNames.Add(name.Substring(3));
			}
		}
	}

	private static void CacheAllNodeStyleVariants(string param, GUIStyle cont)
	{
		CacheNodeStyleColorVariants(param, cont, wantthird: false);
		CacheNodeStyleColorVariants(param, cont, wantthird: true);
	}

	private static void CacheNodeStyleColorVariants(string value, GUIStyle b, bool wantthird)
	{
		CacheNodeStyle(value, b, wantthird, validatesecond2: false);
		CacheNodeStyle(value, b, wantthird, validatesecond2: true);
	}

	private static void CacheNodeStyle(string spec, GUIStyle vis, bool isrule, bool validatesecond2)
	{
		StringBuilder stringBuilder = new StringBuilder();
		for (int i = 0; i < 4; i++)
		{
			bool flag = i > 1;
			bool flag2 = i % 2 == 1;
			if (!(flag ^ validatesecond2) && !(flag2 ^ isrule))
			{
				int num = (flag ? 5 : 0);
				stringBuilder.Clear();
				stringBuilder.Append($"flow {spec} {num}");
				if (flag2)
				{
					stringBuilder.Append(" on");
				}
				unityNodeStyleCache[stringBuilder.ToString()] = vis;
			}
		}
	}

	private static void UpdateLayerElementHeight()
	{
		if (unityLayerList != null)
		{
			unityLayerList.elementHeight = GetLayerElementHeight();
		}
	}

	public void AddItemsToMenu(GenericMenu i)
	{
		i.AddItem(new GUIContent("Instructions"), on: false, delegate
		{
			Application.OpenURL("https://notes.sleightly.dev/controllereditor/");
		});
		i.AddSeparator(string.Empty);
		i.AddItem(new GUIContent("Legacy Dropdown"), EditorSettings.GetInstance().useLegacyDropdown, delegate
		{
			GetSettings().useLegacyDropdown.Toggle();
		});
		i.AddSeparator(string.Empty);
		i.AddItem(new GUIContent("Settings"), on: false, ControllerEditorWindow.ShowWindow);
		i.AddSeparator(string.Empty);
		i.AddItem(new GUIContent("Expand Tabs"), on: false, delegate
		{
			SetAllSectionsExpanded(updatereference: true);
		});
		i.AddItem(new GUIContent("Collapse Tabs"), on: false, delegate
		{
			SetAllSectionsExpanded(updatereference: false);
		});
	}

	private static List<BehaviourPropertyMultiEditor> BuildSharedParameterDriverEditors(AnimatorTypeCache.ParameterDriverBinding init, List<BehaviourPropertyMultiEditor> cust = null)
	{
		List<BehaviourPropertyMultiEditor> list = cust;
		if (list == null)
		{
			list = new List<BehaviourPropertyMultiEditor>();
			for (int i = 0; i < init.parameters.Count; i++)
			{
				list.Add(new BehaviourPropertyMultiEditor(init, i));
			}
		}
		else
		{
			for (int j = 0; j < init.parameters.Count; j++)
			{
				for (int k = 0; k < list.Count; k++)
				{
					if (!list[k].matched && ParameterDriverEntriesMatch(init.parameters[j], list[k].entry))
					{
						list[k].AddMatch(init, j);
						break;
					}
				}
			}
			list = list.Where((BehaviourPropertyMultiEditor s) => s.matched).ToList();
			for (int num = 0; num < list.Count; num++)
			{
				list[num].matched = false;
			}
		}
		return list;
	}

	private static bool ParameterDriverEntriesMatch(AnimatorTypeCache.ParameterDriverBinding.ParameterEntry i, AnimatorTypeCache.ParameterDriverBinding.ParameterEntry pol)
	{
		if ((bool)ActiveController())
		{
			if (i.GetName() != pol.GetName())
			{
				return false;
			}
			if (i.GetChangeType() == pol.GetChangeType())
			{
				int second;
				UnityEngine.AnimatorControllerParameterType type = FindParameter(i.GetName(), out second).type;
				if (i.GetChangeType() != AnimatorTypeCache.ParameterDriverBinding.ParameterEntry.ChangeType.Set && i.GetChangeType() != AnimatorTypeCache.ParameterDriverBinding.ParameterEntry.ChangeType.Add)
				{
					if (type == UnityEngine.AnimatorControllerParameterType.Bool || type == UnityEngine.AnimatorControllerParameterType.Trigger)
					{
						if (i.GetChance() != pol.GetChance())
						{
							return false;
						}
					}
					else if (i.GetValueMin() != pol.GetValueMin() || i.GetValueMax() != pol.GetValueMax())
					{
						return false;
					}
				}
				else
				{
					if (type == UnityEngine.AnimatorControllerParameterType.Trigger)
					{
						return true;
					}
					if (i.GetValue() != pol.GetValue())
					{
						return false;
					}
				}
				return true;
			}
			return false;
		}
		return false;
	}

	private static void RefreshTrackingControlState()
	{
		allStatesHaveTrackingControl = true;
		List<StateMachineBehaviour> list = new List<StateMachineBehaviour>();
		foreach (AnimatorState selectedState in selectedStates)
		{
			bool flag = false;
			StateMachineBehaviour[] behaviours = selectedState.behaviours;
			foreach (StateMachineBehaviour stateMachineBehaviour in behaviours)
			{
				if (stateMachineBehaviour.GetType() == AnimatorTypeCache.GetTrackingControlType())
				{
					flag = true;
					list.Add(stateMachineBehaviour);
				}
			}
			if (!flag)
			{
				allStatesHaveTrackingControl = false;
				break;
			}
		}
		allStatesHaveTrackingControl = allStatesHaveTrackingControl && list.Count > 0;
		if (allStatesHaveTrackingControl)
		{
			trackingControlEditor = new TrackingControlEditor(list.ToArray());
		}
	}

	private static void AddTrackingControlToSelectedStates()
	{
		foreach (AnimatorState selectedState in selectedStates)
		{
			if (selectedState.behaviours.All((StateMachineBehaviour b) => b.GetType() != AnimatorTypeCache.GetTrackingControlType()))
			{
				selectedState.AddStateMachineBehaviour(AnimatorTypeCache.GetTrackingControlType());
			}
		}
		RefreshTrackingControlState();
	}

	private static void RefreshParameterDriverBindings()
	{
		parameterDriverEditors = null;
		parameterDriverBindings.Clear();
		for (int i = 0; i < selectedStates.Count; i++)
		{
			bool flag = false;
			for (int j = 0; j < selectedStates[i].behaviours.Length; j++)
			{
				if (selectedStates[i].behaviours[j].GetType() == AnimatorTypeCache.GetParameterDriverType())
				{
					AnimatorTypeCache.ParameterDriverBinding parameterDriverBinding = new AnimatorTypeCache.ParameterDriverBinding(selectedStates[i].behaviours[j]);
					parameterDriverBindings.Add(parameterDriverBinding);
					parameterDriverEditors = BuildSharedParameterDriverEditors(parameterDriverBinding, parameterDriverEditors);
					flag = true;
				}
			}
			if (!flag)
			{
				if (parameterDriverEditors != null)
				{
					parameterDriverEditors.Clear();
				}
				break;
			}
		}
		if (parameterDriverEditors == null)
		{
			parameterDriverEditors = new List<BehaviourPropertyMultiEditor>();
		}
		CreateParameterDriverList();
	}

	private static void CreateParameterDriverList()
	{
		parameterDriverList = new ReorderableList(parameterDriverEditors, typeof(BehaviourPropertyMultiEditor), draggable: false, displayHeader: true, displayAddButton: true, displayRemoveButton: false)
		{
			drawElementCallback = DrawParameterDriverElement,
			drawHeaderCallback = DrawParameterDriverHeader,
			onAddCallback = OnAddParameterDriver
		};
	}

	private static void DrawParameterDriverElement(Rect ident, int cust_end, bool rejectserv, bool bool_0)
	{
		if (!ActiveController() || cust_end >= parameterDriverEditors.Count || cust_end < 0)
		{
			return;
		}
		AnimatorTypeCache.ParameterDriverBinding.ParameterEntry entry = parameterDriverEditors[cust_end].entry;
		int second;
		UnityEngine.AnimatorControllerParameter animatorControllerParameter = FindParameter(entry.GetName(), out second);
		Rect source = new Rect(ident);
		Rect rect = new Rect(ident.width - 29f, ident.y + 2f, 32f, 18f);
		source.width -= 42f;
		source.y += 2f;
		source.width /= 2f;
		EditorGUI.BeginChangeCheck();
		bool flag = false;
		if (animatorControllerParameter == null)
		{
			EditorGUI.BeginChangeCheck();
			int firstsize = EditorGUI.Popup(source, -1, parameterNames);
			if (EditorGUI.EndChangeCheck())
			{
				entry.SetName(GetParameterName(firstsize));
			}
			GUI.Label(new Rect(source)
			{
				width = source.width - 5f,
				x = source.x + 5f
			}, entry.GetName(), "minilabel");
			source.x += source.width + 3f;
			GUI.Label(source, "Parameter not found in Controller!");
			source = new Rect(ident)
			{
				x = ident.x + ident.width - 67f,
				y = ident.y + 2f,
				width = 40f,
				height = EditorGUIUtility.singleLineHeight
			};
			int num = -1;
			EditorGUI.BeginChangeCheck();
			num = (int)(UnityEngine.AnimatorControllerParameterType)(object)EditorGUI.EnumPopup(source, (UnityEngine.AnimatorControllerParameterType)(-1));
			source.x += 4f;
			GUI.Label(source, "Add");
			if (EditorGUI.EndChangeCheck())
			{
				string item = (string.IsNullOrEmpty(entry.GetName()) ? "New Parameter" : entry.GetName());
				ActiveController().AddParameter(item, (UnityEngine.AnimatorControllerParameterType)num);
				List<string> list = parameterNames.ToList();
				list.Add(item);
				parameterNames = list.ToArray();
				entry.SetName(item);
				flag = true;
			}
		}
		else
		{
			entry.SetName(GetParameterName(EditorGUI.Popup(source, second, parameterNames)));
			source.x += source.width;
			if (animatorControllerParameter.type != UnityEngine.AnimatorControllerParameterType.Trigger && entry.GetChangeType() != AnimatorTypeCache.ParameterDriverBinding.ParameterEntry.ChangeType.Set && (animatorControllerParameter.type == UnityEngine.AnimatorControllerParameterType.Float || animatorControllerParameter.type == UnityEngine.AnimatorControllerParameterType.Int) && entry.GetChangeType() == AnimatorTypeCache.ParameterDriverBinding.ParameterEntry.ChangeType.Random)
			{
				source.width /= 3f;
			}
			else if (animatorControllerParameter.type != UnityEngine.AnimatorControllerParameterType.Trigger || entry.GetChangeType() != AnimatorTypeCache.ParameterDriverBinding.ParameterEntry.ChangeType.Set)
			{
				source.width /= 2f;
			}
			entry.SetChangeType((AnimatorTypeCache.ParameterDriverBinding.ParameterEntry.ChangeType)(object)EditorGUI.EnumPopup(selected: (Enum)((animatorControllerParameter.type == UnityEngine.AnimatorControllerParameterType.Bool || animatorControllerParameter.type == UnityEngine.AnimatorControllerParameterType.Trigger) ? ((object)(VRCHalfOptions)entry.GetChangeType()) : ((object)(VRCFullOptions)entry.GetChangeType())), position: source));
			source.x += source.width;
			source.height -= 5f;
			if (animatorControllerParameter.type != UnityEngine.AnimatorControllerParameterType.Bool && animatorControllerParameter.type != UnityEngine.AnimatorControllerParameterType.Trigger)
			{
				bool flag2 = entry.GetChangeType() == AnimatorTypeCache.ParameterDriverBinding.ParameterEntry.ChangeType.Add;
				if (!(entry.GetChangeType() == AnimatorTypeCache.ParameterDriverBinding.ParameterEntry.ChangeType.Set || flag2))
				{
					EditorGUIUtility.labelWidth = 27f;
					if (animatorControllerParameter.type == UnityEngine.AnimatorControllerParameterType.Int)
					{
						entry.SetValueMin(Mathf.Clamp(EditorGUI.IntField(source, new GUIContent("Min"), (int)entry.GetValueMin()), 0, 255));
						source.x += source.width;
						entry.SetValueMax(Mathf.Clamp(EditorGUI.IntField(source, new GUIContent("Max"), (int)entry.GetValueMax()), entry.GetValueMin(), 255f));
					}
					else
					{
						entry.SetValueMin(Mathf.Clamp(EditorGUI.FloatField(source, new GUIContent("Min"), entry.GetValueMin()), -1f, 1f));
						source.x += source.width;
						entry.SetValueMax(Mathf.Clamp(EditorGUI.FloatField(source, new GUIContent("Max"), entry.GetValueMax()), entry.GetValueMin(), 1f));
					}
					EditorGUIUtility.labelWidth = 0f;
				}
				else
				{
					EditorGUIUtility.labelWidth = 37f;
					if (animatorControllerParameter.type == UnityEngine.AnimatorControllerParameterType.Int)
					{
						entry.SetValue(Mathf.Clamp(EditorGUI.IntField(source, new GUIContent("Value"), (int)entry.GetValue()), flag2 ? (-255) : 0, 255));
					}
					else
					{
						entry.SetValue(Mathf.Clamp(EditorGUI.FloatField(source, new GUIContent("Value"), entry.GetValue()), -1f, 1f));
					}
					EditorGUIUtility.labelWidth = 0f;
				}
			}
			else
			{
				if (entry.GetChangeType() == AnimatorTypeCache.ParameterDriverBinding.ParameterEntry.ChangeType.Add)
				{
					entry.SetChangeType(AnimatorTypeCache.ParameterDriverBinding.ParameterEntry.ChangeType.Set);
				}
				if (entry.GetChangeType() == AnimatorTypeCache.ParameterDriverBinding.ParameterEntry.ChangeType.Set)
				{
					entry.SetValue(Mathf.Clamp((int)entry.GetValue(), 0, 1));
					Enum selected = ((entry.GetValue() == 1f) ? BoolModes.True : BoolModes.False);
					if (animatorControllerParameter.type != UnityEngine.AnimatorControllerParameterType.Trigger)
					{
						entry.SetValue(((BoolModes)(object)EditorGUI.EnumPopup(source, selected) == BoolModes.True) ? 1 : 0);
					}
				}
				else
				{
					EditorGUIUtility.labelWidth = 50f;
					source.width -= 17f;
					entry.SetChance(EditorGUI.Slider(source, "Chance", entry.GetChance() * 100f, 0f, 100f) / 100f);
					source.x += source.width;
					GUI.Label(source, "%", "boldlabel");
					EditorGUIUtility.labelWidth = 0f;
				}
			}
		}
		if (EditorGUI.EndChangeCheck() || flag)
		{
			parameterDriverEditors[cust_end].ApplyToAll(entry);
			parameterDriverEditors[cust_end].entry = entry;
		}
		if (GUI.Button(rect, EditorUtils.contents().removeCondition, EditorUtils.styles().footerButton))
		{
			parameterDriverEditors[cust_end].RemoveFromAll();
			parameterDriverEditors.RemoveAt(cust_end);
			RefreshParameterDriverBindings();
		}
	}

	private static void DrawParameterDriverHeader(Rect spec)
	{
		GUI.Label(spec, "Shared VRCParameter Drivers");
		Rect rect = new Rect(spec);
		rect.x += rect.width - 80f;
		rect.width -= rect.x + 2f;
		int num = 0;
		foreach (AnimatorTypeCache.ParameterDriverBinding parameterDriverBinding in parameterDriverBindings)
		{
			switch (num)
			{
			case 0:
				if (!parameterDriverBinding.GetLocalOnly())
				{
					if (!parameterDriverBinding.GetLocalOnly())
					{
						num = 1;
					}
				}
				else
				{
					num = 3;
				}
				break;
			case 1:
				if (parameterDriverBinding.GetLocalOnly())
				{
					num = 2;
				}
				break;
			case 3:
				if (!parameterDriverBinding.GetLocalOnly())
				{
					num = 2;
				}
				break;
			}
			if (num == 2)
			{
				break;
			}
		}
		using (new GUIColorScope(GUIColorScope.ColoringType.BG, num, Color.grey, Color.red, Color.yellow, Color.green))
		{
			if (!GUI.Button(rect, "Local Only"))
			{
				return;
			}
			switch (num)
			{
			case 3:
			{
				foreach (AnimatorTypeCache.ParameterDriverBinding parameterDriverBinding2 in parameterDriverBindings)
				{
					parameterDriverBinding2.SetLocalOnly(instanceinstall: false);
				}
				break;
			}
			case 1:
			case 2:
			{
				foreach (AnimatorTypeCache.ParameterDriverBinding parameterDriverBinding3 in parameterDriverBindings)
				{
					parameterDriverBinding3.SetLocalOnly(instanceinstall: true);
				}
				break;
			}
			}
		}
	}

	private static void OnAddParameterDriver(ReorderableList spec)
	{
		AnimatorTypeCache.ParameterDriverBinding.ParameterEntry parameterEntry = null;
		string text = "";
		if (parameterDriverEditors.Count > 0)
		{
			parameterEntry = parameterDriverEditors.Last().entry;
		}
		else if ((bool)ActiveController() && ActiveController().parameters.Length != 0)
		{
			text = GetParameterName(0);
		}
		for (int i = 0; i < selectedStates.Count; i++)
		{
			AnimatorTypeCache.ParameterDriverBinding parameterDriverBinding = null;
			for (int j = 0; j < selectedStates[i].behaviours.Length; j++)
			{
				if (selectedStates[i].behaviours[j].GetType() == AnimatorTypeCache.GetParameterDriverType())
				{
					parameterDriverBinding = new AnimatorTypeCache.ParameterDriverBinding(selectedStates[i].behaviours[j]);
					break;
				}
			}
			if (parameterDriverBinding == null)
			{
				StateMachineBehaviour stateMachineBehaviour = (StateMachineBehaviour)ScriptableObject.CreateInstance(AnimatorTypeCache.GetParameterDriverType());
				stateMachineBehaviour.hideFlags = HideFlags.HideInHierarchy;
				AssetDatabase.AddObjectToAsset(stateMachineBehaviour, ActiveController());
				StateMachineBehaviour[] array = selectedStates[i].behaviours;
				ArrayUtility.Add(ref array, stateMachineBehaviour);
				selectedStates[i].behaviours = array;
				parameterDriverBinding = new AnimatorTypeCache.ParameterDriverBinding(stateMachineBehaviour);
			}
			AnimatorTypeCache.ParameterDriverBinding.ParameterEntry parameterEntry2 = parameterDriverBinding.AddParameter();
			if (parameterEntry == null)
			{
				parameterEntry2.SetName(text);
			}
			else
			{
				CopyParameterDriverEntry(parameterEntry, parameterEntry2);
			}
		}
		RefreshParameterDriverBindings();
		RepaintWindow();
	}

	private static void CopyParameterDriverEntry(AnimatorTypeCache.ParameterDriverBinding.ParameterEntry def, AnimatorTypeCache.ParameterDriverBinding.ParameterEntry vis)
	{
		vis.SetDeferApply(validatekey: true);
		vis.SetChance(def.GetChance());
		vis.SetName(def.GetName());
		vis.SetValue(def.GetValue());
		vis.SetChangeType(def.GetChangeType());
		vis.SetValueMin(def.GetValueMin());
		vis.SetValueMax(def.GetValueMax());
		vis.SetDeferApply(validatekey: false);
	}

	[SpecialName]
	private static int GetSelectedLayerIndex()
	{
		return (int)selectedLayerIndexProperty.GetValue(GetLayerControllerView());
	}

	[SpecialName]
	private static void SetSelectedLayerIndex(int length_setup)
	{
		selectedLayerIndexProperty.SetValue(GetLayerControllerView(), length_setup);
	}

	private static bool IsLiveLinkEnabled()
	{
		EditorWindow editorWindow = AnimatorGraphReflection.GraphAccessors.Tool();
		if (editorWindow != null)
		{
			return (bool)liveLinkProperty.GetValue(editorWindow);
		}
		return false;
	}

	private static Animator GetToolPreviewAnimator()
	{
		EditorWindow editorWindow = AnimatorGraphReflection.GraphAccessors.Tool();
		if (editorWindow == null)
		{
			return null;
		}
		return (Animator)previewAnimatorField.GetValue(editorWindow);
	}

	private static object GetActiveGraphGUI()
	{
		object obj = AnimatorGraphReflection.GraphAccessors.Tool();
		if (obj != null)
		{
			return activeGraphGUIGetter.Invoke(obj, null);
		}
		return null;
	}

	private static object GetEdgeGUI()
	{
		return Traverse.Create(GetActiveGraphGUI()).Property("edgeGUI").GetValue();
	}

	private static Vector3[] GetEdgePoints(Edge last)
	{
		return (Vector3[])getEdgePointsMethod.Invoke(GetEdgeGUI(), new object[1] { last });
	}

	private static object GetControllerGraphGUI()
	{
		if ((bool)ActiveController())
		{
			if ((object)AnimatorGraphReflection.GraphAccessors.Tool() != null)
			{
				return AnimatorGraphReflection.GraphAccessors.ActiveGraphGUI();
			}
			return null;
		}
		return null;
	}

	private static void SyncRootStateMachine()
	{
		if ((bool)ActiveController())
		{
			SetRootStateMachine(AnimatorGraphReflection.GraphAccessors.RootStateMachine());
		}
	}

	private static object GetStateMachineGraph()
	{
		object controllerGraphGUI = GetControllerGraphGUI();
		if (controllerGraphGUI == null)
		{
			return null;
		}
		return stateMachineGraphGUIType.GetMethod("get_stateMachineGraph", BindingFlags.Instance | BindingFlags.Public)?.Invoke(controllerGraphGUI, null);
	}

	private static object GetLayerControllerView()
	{
		EditorWindow editorWindow = AnimatorGraphReflection.GraphAccessors.Tool();
		if (!(editorWindow == null))
		{
			object obj = layerEditorField.GetValue(editorWindow);
			if (obj == null)
			{
				layerEditorField.SetValue(editorWindow, obj = Activator.CreateInstance(layerControllerViewType));
			}
			return obj;
		}
		return null;
	}

	private static ReorderableList GetUnityLayerList()
	{
		object obj = GetLayerControllerView();
		if (obj == null)
		{
			return null;
		}
		return (ReorderableList)layerListField.GetValue(obj);
	}

	private static void SyncActiveStateMachine()
	{
		SetActiveStateMachine(AnimatorGraphReflection.GraphAccessors.ActiveStateMachine());
	}

	private static void SyncCurrentController()
	{
		if ((object)AnimatorGraphReflection.GraphAccessors.Tool() != null)
		{
			SetCurrentController(AnimatorGraphReflection.GraphAccessors.AnimatorController());
		}
	}

	private static UnityEngine.AnimatorControllerParameter FindParameterByName(string config)
	{
		int second;
		return FindParameter(config, out second);
	}

	private static UnityEngine.AnimatorControllerParameter FindParameter(string spec, out int second)
	{
		if (!ActiveController())
		{
			second = -1;
			return null;
		}
		UnityEngine.AnimatorControllerParameter[] parameters = ActiveController().parameters;
		if (parameters.TryFindIndex((UnityEngine.AnimatorControllerParameter p) => p.name == spec, out second))
		{
			return parameters[second];
		}
		return null;
	}

	private static void RefreshExitTransitionNames()
	{
		exitTransitionNames = (from t in RootStateMachine().anyStateTransitions
			where t.isExit
			select t.name).ToArray();
	}

	private static void RefreshParameterNames()
	{
		if (!ActiveController())
		{
			return;
		}
		UnityEngine.AnimatorControllerParameter[] parameters = ActiveController().parameters;
		parameterNames = new string[parameters.Length];
		List<string> list = new List<string>();
		List<string> list2 = new List<string>();
		for (int i = 0; i < parameters.Length; i++)
		{
			parameterNames[i] = parameters[i].name;
			if (parameters[i].type == UnityEngine.AnimatorControllerParameterType.Bool)
			{
				list2.Add(parameters[i].name);
			}
			else if (parameters[i].type == UnityEngine.AnimatorControllerParameterType.Float)
			{
				list.Add(parameters[i].name);
			}
		}
		floatParameterNames = list.ToArray();
		boolParameterNames = list2.ToArray();
	}

	private static void RefreshInspectorProperties()
	{
		RefreshStateProperties();
		RefreshTransitionProperties();
	}

	private static string GetParameterName(int firstsize)
	{
		return ActiveController().parameters[firstsize].name;
	}

	private static string MakeParameterNameUnique(string ident, Func<string, bool> caller)
	{
		if (!EditorUtils.reservedAvatarParameters.Contains(ident))
		{
			return EditorUtils.MakeNameUnique(ident, caller);
		}
		return ident;
	}

	private static void ShowAnimatorQuickInput(Action<object[]> key)
	{
		QuickInputWindow quickInputWindow = QuickInputWindow.Create("Animator QuickInput", new QuickInputWindow.FieldType[3]
		{
			QuickInputWindow.FieldType.Object,
			QuickInputWindow.FieldType.ToggleGroup,
			QuickInputWindow.FieldType.ToggleGroup
		}, new GUIContent[3]
		{
			new GUIContent("Target Animator"),
			new GUIContent("Use Once"),
			new GUIContent("Always Use")
		}, key, delegate(object[] arr)
		{
			bool[] array = new bool[arr.Length];
			array[0] = arr[0] == null;
			return array;
		});
		quickInputWindow.SetValue(0, (!ControllerEditorWindow.targetAnimator) ? UnityEngine.Object.FindObjectsOfType<Animator>().FirstOrDefault((Animator a) => a.avatar) : ControllerEditorWindow.targetAnimator);
		quickInputWindow.SetObjectType(0, typeof(Animator));
		quickInputWindow.SetValue(1, true);
		quickInputWindow.rowToggles = new bool[3] { false, true, false };
		quickInputWindow.ShowAt(categoryMenuMousePosition);
	}

	internal static void LogInfo(string config)
	{
		Log(config);
	}

	internal static bool LogWarningIf(bool isi, string selection)
	{
		return Log(selection, CustomLogType.Warning, isi);
	}

	internal static void LogErrorMessage(string task)
	{
		Log(task, CustomLogType.Error);
	}

	private static void SetAllSectionsExpanded(bool updatereference)
	{
		using (new EditorSettings.SettingsChangeScope())
		{
			EditorSettings.BoolSetting editingTransitions = EditorSettings.GetInstance().editingTransitions;
			EditorSettings.BoolSetting editingStates = EditorSettings.GetInstance().editingStates;
			EditorSettings.BoolSetting editingController = EditorSettings.GetInstance().editingController;
			EditorSettings.BoolSetting showTransitionSettings = EditorSettings.GetInstance().showTransitionSettings;
			EditorSettings.BoolSetting showTransitionConditions = EditorSettings.GetInstance().showTransitionConditions;
			EditorSettings.BoolSetting showTransitionsCount = EditorSettings.GetInstance().showTransitionsCount;
			EditorSettings.BoolSetting showStateCount = EditorSettings.GetInstance().showStateCount;
			EditorSettings.BoolSetting showStateSettings = EditorSettings.GetInstance().showStateSettings;
			EditorSettings.BoolSetting showVRCDrivers = EditorSettings.GetInstance().showVRCDrivers;
			bool flag;
			EditorSettings.GetInstance().showVRCTracking.SetValue(flag = updatereference);
			bool flag2;
			showVRCDrivers.SetValue(flag2 = flag);
			bool flag3;
			showStateSettings.SetValue(flag3 = flag2);
			bool flag4;
			showStateCount.SetValue(flag4 = flag3);
			bool flag5;
			showTransitionsCount.SetValue(flag5 = flag4);
			bool flag6;
			showTransitionConditions.SetValue(flag6 = flag5);
			bool flag7;
			showTransitionSettings.SetValue(flag7 = flag6);
			bool flag8;
			editingController.SetValue(flag8 = flag7);
			bool value;
			editingStates.SetValue(value = flag8);
			editingTransitions.SetValue(value);
		}
	}

	internal static void DrawParameterTypeLabel(Rect param, string second)
	{
		if ((bool)EditorSettings.GetInstance().displayParameterType)
		{
			using (new GUIColorScope(GUIColorScope.ColoringType.FG, EditorSettings.GetInstance().parameterLabelColor))
			{
				EditorUtils.OverlayLabel(param, second, overridethird: true, 0f, 1f, isparam4: false, EditorSettings.parameterLabelStyle);
			}
		}
	}

	internal static void SeparatorIf(bool calci)
	{
		if (calci)
		{
			EditorUtils.Separator();
		}
	}

	private static string TruncateWithEllipsis(string i, int indexOfpred)
	{
		if (i.Length > indexOfpred)
		{
			return i.Substring(0, indexOfpred - 3) + "...";
		}
		return i;
	}

	private static string TruncateMiddle(string setup, int endcont, int tag_Z)
	{
		if (setup.Length <= endcont + tag_Z + 3)
		{
			return setup;
		}
		return setup.Substring(0, endcont) + "..." + setup.Substring(setup.Length - tag_Z, tag_Z);
	}

	private static void DrawVerticalSeparator(float asset = 8f)
	{
		GUILayout.Label(string.Empty, new GUIStyle(GUI.skin.verticalSlider)
		{
			margin = new RectOffset(),
			padding = new RectOffset(),
			stretchHeight = true
		}, GUILayout.Width(asset));
	}

	private static void DrawCenteredTitle(string value)
	{
		using (new GUILayout.HorizontalScope(EditorUtils.styles().bigTitleBackground))
		{
			GUILayout.FlexibleSpace();
			GUILayout.Label(value, EditorStyles.boldLabel);
			GUILayout.FlexibleSpace();
		}
	}

	private static void DrawCollapsibleSection(Action def, string token, EditorSettings.BoolSetting res, bool iscont2, int visitor3counter)
	{
		if ((bool)res)
		{
			using (new EditorGUILayout.HorizontalScope())
			{
				using (new EditorGUILayout.VerticalScope(iscont2 ? GUI.skin.box : GUIStyle.none))
				{
					def();
				}
				string text = $"CollapsePart{visitor3counter}";
				EditorUtils.SetGuiStateOnEvent(text, GUILayoutUtility.GetLastRect().height, EventType.Repaint);
				if (EditorUtils.Button(string.Empty, GUILayout.Height(EditorUtils.GetGuiState(text, 0f)), GUILayout.Width(7f)))
				{
					res.Toggle();
				}
				return;
			}
		}
		if (EditorUtils.Button(token, EditorStyles.toolbarButton))
		{
			res.Toggle();
		}
	}

	private static bool ObjectLinkButton(UnityEngine.Object asset, params GUILayoutOption[] options)
	{
		return ObjectLinkButton(asset, string.Empty, options);
	}

	private static bool ObjectLinkButton(UnityEngine.Object v, string map = "", params GUILayoutOption[] options)
	{
		if (string.IsNullOrEmpty(map))
		{
			map = v.name;
		}
		bool flag = Selection.activeObject == v;
		bool num = EditorUtils.Button(map, flag ? EditorUtils.styles().linkLabel : GUI.skin.label, options);
		if (num)
		{
			Selection.activeObject = (flag ? null : v);
		}
		return num;
	}

	private static void RegisterAttributeCallbacks()
	{
		List<(MethodInfo, CallbackAttribute, bool)> list = new List<(MethodInfo, CallbackAttribute, bool)>();
		foreach (MethodInfo item in AppDomain.CurrentDomain.GetAssemblies().SelectMany((System.Reflection.Assembly assembly) => assembly.GetTypes().SelectMany((Type t) => t.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic))))
		{
			CallbackAttribute[] array = item.GetCustomAttributes<CallbackAttribute>().ToArray();
			foreach (CallbackAttribute callbackAttribute in array)
			{
				if (!(callbackAttribute is CallbackMethodAttribute))
				{
					if (callbackAttribute is ControllerCallbackAttribute)
					{
						list.Add((item, callbackAttribute, false));
					}
				}
				else
				{
					list.Add((item, callbackAttribute, true));
				}
			}
		}
		foreach (var item2 in list.OrderBy<(MethodInfo, CallbackAttribute, bool), int>(((MethodInfo, CallbackAttribute, bool onVerify) x) => x.Item2.priority))
		{
			var (m_ComparatorDefinition, exceptionDefinition, _) = item2;
			if (!item2.Item3)
			{
				AddResetCallback(delegate
				{
					m_ComparatorDefinition.Invoke(null, exceptionDefinition.args);
				});
			}
			else
			{
				RunWhenLicensed(delegate
				{
					m_ComparatorDefinition.Invoke(null, exceptionDefinition.args);
				});
			}
		}
	}

	[SpecialName]
	private static void SetBugReporterOpen(bool ignoresetup)
	{
		bool flag = bugReporterOpen;
		bugReporterOpen = ignoresetup;
		if (!bugReporterOpen && flag)
		{
			BugReporter.RunPendingAction(null);
		}
	}

	private static void DrawFeedbackPanel()
	{
		DrawPanelHeader("Send Feedback for Controller Editor", "If you have a suggestion, preference, or something to comment, please send it here!\nNote that the feedback is not anonymous. Abuse may result in blacklisting.");
		feedbackPanelOpen = isLicensed;
		feedbackText = EditorGUILayout.TextArea(feedbackText, GUILayout.MinHeight(54f));
		using (new GUILayout.HorizontalScope())
		{
			if (EditorUtils.Button("Cancel", EditorStyles.toolbarButton, GUILayout.ExpandWidth(expand: false)))
			{
				feedbackPanelOpen = false;
			}
			using (new EditorGUI.DisabledScope(string.IsNullOrEmpty(feedbackText) || isSendingFeedback))
			{
				if (EditorUtils.Button("Send Feedback", EditorStyles.toolbarButton))
				{
					if (feedbackText.Length > 2000)
					{
						feedbackText = feedbackText.Substring(0, 2000);
					}
					List<(string, string)> list = BuildRequestFields("sendfeedback", new(string, string)[1] { ("feedback", Uri.EscapeUriString(feedbackText)) });
					AppendRequestHash(list);
					isSendingFeedback = true;
					SendServerCommand(BuildJsonObject(list.ToArray())).HandleTask(ReportServerResponse, UnityEngine.Debug.LogException, null, null, delegate
					{
						isSendingFeedback = false;
						feedbackPanelOpen = false;
						RepaintOpenWindowsDelayed();
					});
				}
			}
		}
	}

	[SpecialName]
	private static float GetRetryWaitSeconds()
	{
		return retryAllowedAtRealtime - Time.realtimeSinceStartup;
	}

	[SpecialName]
	private static bool IsWaitingToRetry()
	{
		return GetRetryWaitSeconds() > 0f;
	}

	[InitializeOnLoadMethod]
	private static void InitializeLicensing()
	{
		RegisterAttributeCallbacks();
		bool flag = TryLoadLicenseKey();
		if (!EditorSettings.GetInstance().a_HasSucceededLastVerification)
		{
			licenseKeyEntryRequired = true;
			licenseCheckedThisSession = flag;
		}
		if (flag && (bool)EditorSettings.GetInstance().a_VerifyOnProjectLoad)
		{
			EditorUtils.DelayCall(delegate
			{
				VerifyLicense(assetneeded: false);
			});
		}
	}

	private static void VerifyLicenseOnDisplay()
	{
		if (!licenseCheckedThisSession && (bool)EditorSettings.GetInstance().a_VerifyOnDisplay && TryLoadLicenseKey())
		{
			VerifyLicense(assetneeded: false);
		}
	}

	private static void VerifyLicense(bool assetneeded)
	{
		_003C_003Ec__DisplayClass186_0 CS_0024_003C_003E8__locals9 = new _003C_003Ec__DisplayClass186_0();
		if ((!EditorSettings.GetInstance().a_VerifyOnDisplay.GetValue() && !EditorSettings.GetInstance().a_VerifyOnProjectLoad.GetValue() && !assetneeded) || (licenseKeyEntryRequired && !licenseCheckRetryOffered) || isVerifyingLicense)
		{
			return;
		}
		licenseCheckRetryOffered = false;
		isVerifyingLicense = true;
		licenseCheckedThisSession = true;
		CS_0024_003C_003E8__locals9.m_ObjectDefinition = "yOk0XCnENLMO6DIF8cYpSg==" + EditorAnalyticsSessionInfo.id;
		try
		{
			if (SessionState.GetBool(CS_0024_003C_003E8__locals9.m_ObjectDefinition, defaultValue: false))
			{
				_003C_003Ec__DisplayClass186_1 _003C_003Ec__DisplayClass186_1_ = default(_003C_003Ec__DisplayClass186_1);
				_003C_003Ec__DisplayClass186_1_.utilsDefinition = new AesManaged();
				try
				{
					_003C_003Ec__DisplayClass186_1_.utilsDefinition.Key = Convert.FromBase64String("3epqD3d1DrDCuf1yV3SkFhrll8jVCc4dbC0P1PhU/NA=");
					_003C_003Ec__DisplayClass186_1_.utilsDefinition.IV = Convert.FromBase64String("MTOuc+v23iVKtf8SLX3WxQ==");
					_003C_003Ec__DisplayClass186_2 _003C_003Ec__DisplayClass186_2_ = default(_003C_003Ec__DisplayClass186_2);
					_003C_003Ec__DisplayClass186_2_._ValDefinition = new HMACSHA1(Encoding.UTF8.GetBytes(CS_0024_003C_003E8__locals9.m_ObjectDefinition));
					try
					{
						if (RefreshDateStamp() == CS_0024_003C_003E8__locals9.RunObserver("date", ref _003C_003Ec__DisplayClass186_1_, ref _003C_003Ec__DisplayClass186_2_))
						{
							licenseUsername = CS_0024_003C_003E8__locals9.RunObserver("u", ref _003C_003Ec__DisplayClass186_1_, ref _003C_003Ec__DisplayClass186_2_);
							licenseVariant = CS_0024_003C_003E8__locals9.RunObserver("v", ref _003C_003Ec__DisplayClass186_1_, ref _003C_003Ec__DisplayClass186_2_);
							licenseToken = CS_0024_003C_003E8__locals9.RunObserver("r", ref _003C_003Ec__DisplayClass186_1_, ref _003C_003Ec__DisplayClass186_2_);
							hardwareId = CS_0024_003C_003E8__locals9.RunObserver("m", ref _003C_003Ec__DisplayClass186_1_, ref _003C_003Ec__DisplayClass186_2_);
							RefreshLicensedToDisplayName();
							ComputeDeviceDateFingerprint();
							isLicensed = true;
							licenseKeyEntryRequired = true;
							isVerifyingLicense = false;
							licenseRestoredFromCache = true;
						}
					}
					finally
					{
						if (_003C_003Ec__DisplayClass186_2_._ValDefinition != null)
						{
							((IDisposable)_003C_003Ec__DisplayClass186_2_._ValDefinition).Dispose();
						}
					}
				}
				finally
				{
					if (_003C_003Ec__DisplayClass186_1_.utilsDefinition != null)
					{
						((IDisposable)_003C_003Ec__DisplayClass186_1_.utilsDefinition).Dispose();
					}
				}
			}
		}
		catch
		{
			Log("failed to verify from cache.", CustomLogType.Warning);
		}
		if (licenseRestoredFromCache)
		{
			FlushLicensedCallbacks(applyident: true);
			RepaintTargetWindows();
		}
		GenerateHardwareId(delegate
		{
			List<(string, string)> list = BuildRequestFields("verifylicense");
			AppendRequestHash(list);
			SendServerCommand(BuildJsonObject(list.ToArray())).HandleTask(delegate(JsonObject response)
			{
				_003C_003Ec__DisplayClass186_3 _003C_003Ec__DisplayClass186_ = new _003C_003Ec__DisplayClass186_3();
				_003C_003Ec__DisplayClass186_.m_MerchantDefinition = CS_0024_003C_003E8__locals9;
				_003C_003Ec__DisplayClass186_.valueDefinition = response;
				isVerifyingLicense = false;
				licenseKeyEntryRequired = true;
				HandleServerResponse(_003C_003Ec__DisplayClass186_.valueDefinition, _003C_003Ec__DisplayClass186_.DeleteObserver, ResetLicenseState, t2stop: false);
			}, _003C_003Ec.watcherInitializer.CollectProperty, null, null, RepaintOpenWindowsDelayed);
		}, iscont: true);
	}

	private static void ActivateLicense()
	{
		isActivatingLicense = true;
		if (CanSubmitLicenseKey())
		{
			GenerateHardwareId(delegate
			{
				List<(string, string)> list = BuildRequestFields("activatelicense");
				AppendRequestHash(list);
				SendServerCommand(BuildJsonObject(list.ToArray())).HandleTask(delegate(JsonObject response)
				{
					isActivatingLicense = false;
					HandleServerResponse(response, delegate
					{
						licenseKeyEntryRequired = false;
						GetSettings().a_HasSucceededLastVerification.SetValue(excludeparam: true);
						VerifyLicense(assetneeded: true);
					});
				}, delegate(Exception exception)
				{
					isActivatingLicense = false;
					Log($"Something went wrong activating license!\n\n{exception}", CustomLogType.Error);
				}, null, null, RepaintOpenWindowsDelayed);
			}, iscont: true);
		}
		else
		{
			Log("Invalid License Key!", CustomLogType.Error);
		}
	}

	private static void RefreshLicensedToDisplayName()
	{
		licensedToDisplayName = licenseUsername;
		if (string.IsNullOrWhiteSpace(licensedToDisplayName))
		{
			return;
		}
		try
		{
			Match match = Regex.Match(licensedToDisplayName, "(?i)(?:<color=#(?:[0-9a-f]{8}|[0-9a-f]{6})>)?.*?(#\\d{4})(?:<\\/color>)?$");
			if (match.Success)
			{
				licensedToDisplayName = licensedToDisplayName.Remove(match.Groups[1].Index, match.Groups[1].Length);
			}
			if (licensedToDisplayName.Length > 1 && licensedToDisplayName[0] == '@')
			{
				licensedToDisplayName = licensedToDisplayName.Substring(1);
			}
		}
		catch
		{
		}
	}

	private static void ComputeDeviceDateFingerprint()
	{
		string[] array = hardwareId.Split(new char[1] { '-' });
		string[] array2 = RefreshDateStamp().Split(new char[1] { '/' });
		array2[2] = array2[2].Substring(2, 2);
		unreadDeviceDateFingerprint = array2[2] + array[0].Substring(0, 10) + array2[1] + array[2].Substring(0, 10) + array2[0];
	}

	private static void EnsureSessionId()
	{
		if (string.IsNullOrWhiteSpace(sessionId))
		{
			string key = "DreadScriptssid";
			sessionId = EditorPrefs.GetString(key, string.Empty);
			if (string.IsNullOrWhiteSpace(sessionId) || !Regex.IsMatch(sessionId, "[0-9a-f]{32}"))
			{
				sessionId = GUID.Generate().ToString();
				EditorPrefs.SetString(key, sessionId);
			}
		}
	}

	private static bool TryLoadLicenseKey()
	{
		if (string.IsNullOrWhiteSpace(licenseKey))
		{
			licenseKey = EditorPrefs.GetString("yOk0XCnENLMO6DIF8cYpSg==LK", string.Empty);
			if (!IsLicenseKeyWellFormed())
			{
				licenseKey = string.Empty;
			}
			return !(licenseKeyEntryRequired = string.IsNullOrWhiteSpace(licenseKey));
		}
		return true;
	}

	private static void GenerateHardwareId(Action item, bool iscont = false)
	{
		string[][] containerDefinition = new string[4][]
		{
			new string[3] { "Manufacturer", "Product", "SerialNumber" },
			new string[1] { "ProcessorId" },
			new string[1] { "SerialNumber" },
			new string[4] { "Manufacturer", "PartNumber", "SerialNumber", "Capacity" }
		};
		StringBuilder composerDefinition = new StringBuilder();
		StringBuilder classDefinition = new StringBuilder();
		string _ParameterDefinition = EditorPrefs.GetString("DSLICINF", string.Empty);
		bool _PoolDefinition = string.IsNullOrWhiteSpace(_ParameterDefinition);
		if (!_PoolDefinition)
		{
			try
			{
				_ParameterDefinition = DecryptHardwareInfo(_ParameterDefinition);
			}
			catch
			{
				_ParameterDefinition = string.Empty;
				_PoolDefinition = true;
				EditorPrefs.DeleteKey("DSLICINF");
			}
		}
		string[] repositoryDefinition = new string[4];
		string[] mappingDefinition = new string[4];
		string[] baseDefinition = new string[4];
		ProcessRunner[] key = new ProcessRunner[4]
		{
			new ProcessRunner("wmic baseboard get *", delegate(string o)
			{
				repositoryDefinition[0] = o;
			}, isfield: true),
			new ProcessRunner("wmic cpu get *", delegate(string o)
			{
				repositoryDefinition[1] = o;
			}, isfield: true),
			new ProcessRunner("wmic diskdrive get *", delegate(string o)
			{
				repositoryDefinition[2] = o;
			}, isfield: true),
			new ProcessRunner("wmic memorychip get *", delegate(string o)
			{
				repositoryDefinition[3] = o;
			}, isfield: true)
		};
		ProcessRunner[] instanceDefinition = new ProcessRunner[4]
		{
			new ProcessRunner("Get-CimInstance -class Win32_baseboard | Select *", delegate(string o)
			{
				mappingDefinition[0] = o;
			}),
			new ProcessRunner("Get-CimInstance -class Win32_processor | Select *", delegate(string o)
			{
				mappingDefinition[1] = o;
			}),
			new ProcessRunner("Get-CimInstance -class Win32_diskdrive | Select *", delegate(string o)
			{
				mappingDefinition[2] = o;
			}),
			new ProcessRunner("Get-CimInstance -class win32_physicalmemory | Select *", delegate(string o)
			{
				mappingDefinition[3] = o;
			})
		};
		CancellationTokenSource _MockDefinition = new CancellationTokenSource();
		_MockDefinition.CancelAfter(10000);
		RunProcesses(key, delegate
		{
			try
			{
				UpdateObserver(isCMD: true);
				SortObserver();
			}
			catch (Exception exc)
			{
				ChangeObserver(isCMD: true, exc);
			}
		}, _MockDefinition);
		void ChangeObserver(bool isCMD, Exception exc)
		{
			if (!isCMD)
			{
				isConfirmingTransfer = false;
				isRequestingTransferCode = false;
				isVerifyingLicense = false;
				isActivatingLicense = false;
			}
			string text = (isCMD ? "CMD" : "Shell");
			classDefinition.AppendLine("Failed " + text + " Parse");
			classDefinition.AppendLine("Reason: " + exc.Message);
			classDefinition.AppendLine(exc.StackTrace + Environment.NewLine);
			string[] array = (isCMD ? repositoryDefinition : mappingDefinition);
			for (int i = 0; i < 4; i++)
			{
				classDefinition.AppendLine($"Info {i}:");
				try
				{
					classDefinition.AppendLine(array[i]);
				}
				catch
				{
					classDefinition.AppendLine($"Missing Info {i}!");
				}
			}
			if (isCMD)
			{
				_MockDefinition = new CancellationTokenSource();
				_MockDefinition.CancelAfter(10000);
				RunProcesses(instanceDefinition, delegate
				{
					try
					{
						UpdateObserver(isCMD: false);
						SortObserver();
					}
					catch (Exception exc2)
					{
						ChangeObserver(isCMD: false, exc2);
					}
				}, _MockDefinition);
			}
			else
			{
				switch (EditorUtility.DisplayDialogComplex("Error!", "Generating HWID failed and cannot proceed!\nPlease try the 'Troubleshoot' instructions.\nIf troubleshooting didn't work, press 'Report'.", "Troubleshoot", "Close", "Report"))
				{
				case 0:
					Application.OpenURL("https://dreadrith.com/HWIDHelp");
					break;
				case 2:
				{
					string text2 = "HWIDInfo";
					string text3 = "Assets/" + text2;
					if (EditorUtility.DisplayDialog("Reporting", "Pressing the 'Proceed' button below will generate the file '" + text2 + "' in Assets with your Hardware Information for debugging purposes. Please send that file to @Dreadrith#3238", "Ok", "Cancel"))
					{
						File.WriteAllText(text3, EncryptAndScramble(classDefinition.ToString()));
						AssetDatabase.ImportAsset(text3);
						EditorGUIUtility.PingObject(AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(text3));
					}
					break;
				}
				}
				isVerifyingLicense = false;
				isActivatingLicense = false;
				RepaintOpenWindowsDelayed();
			}
		}
		bool CheckObserver(string fullInfo, string property, out string result)
		{
			if (!TryExtractPropertyValues(fullInfo, property, out var consumer))
			{
				result = "Default String";
				return false;
			}
			result = CreateObserver(property, consumer);
			return true;
		}
		string CreateObserver(string property, string[] extractedValues)
		{
			string text = extractedValues.FirstOrDefault((string v) => !string.IsNullOrWhiteSpace(v));
			if (!_PoolDefinition)
			{
				_003C_003Ec__DisplayClass192_3 _003C_003Ec__DisplayClass192_ = new _003C_003Ec__DisplayClass192_3();
				text = (TryExtractPropertyValues(_ParameterDefinition, property, out _003C_003Ec__DisplayClass192_.m_DescriptorDefinition) ? (extractedValues.FirstOrDefault(_003C_003Ec__DisplayClass192_.LogoutObserver) ?? text) : text);
			}
			composerDefinition.AppendLine(property + ": " + text);
			return text;
		}
		bool ForgotObserver(string fullInfo, out string result, string[] properties)
		{
			result = string.Empty;
			if (!TryParseTable(fullInfo, properties[0], out var control))
			{
				return false;
			}
			(bool, string)[] array = new(bool, string)[properties.Length];
			for (int i = 0; i < properties.Length; i++)
			{
				string result2;
				bool item2 = WriteObserver(control, properties[i], out result2);
				array[i] = (item2, result2);
			}
			int num = Mathf.CeilToInt((float)array.Length / 2f);
			if (array.Count(((bool, string) tuple) => !tuple.Item1) >= num)
			{
				return false;
			}
			result = string.Join(string.Empty, array.Select(((bool, string) tuple) => tuple.Item2)).Replace(" ", string.Empty);
			return true;
		}
		bool PrepareObserver(string fullInfo, out string result, string[] properties)
		{
			result = string.Empty;
			(bool, string)[] array = new(bool, string)[properties.Length];
			for (int i = 0; i < properties.Length; i++)
			{
				string result2;
				bool item2 = CheckObserver(fullInfo, properties[i], out result2);
				array[i] = (item2, result2);
			}
			if (!array.All(((bool, string) tuple) => !tuple.Item1))
			{
				result = string.Join(string.Empty, array.Select(((bool, string) tuple) => tuple.Item2)).Replace(" ", string.Empty);
				return true;
			}
			return false;
		}
		void SortObserver()
		{
			EditorPrefs.SetString("DSLICINF", EncryptAndScramble(composerDefinition.ToString()));
			if (iscont)
			{
				for (int i = 0; i < 4; i++)
				{
					baseDefinition[i] += "\r\r";
				}
			}
			string[] array = new string[3]
			{
				baseDefinition[0] + baseDefinition[1],
				baseDefinition[2],
				baseDefinition[3]
			};
			using (SHA1 sHA = SHA1.Create())
			{
				for (int j = 0; j < 3; j++)
				{
					array[j] = BitConverter.ToString(sHA.ComputeHash(Encoding.UTF8.GetBytes(array[j]))).Replace("-", "");
				}
			}
			hardwareId = string.Join("-", array);
			ComputeDeviceDateFingerprint();
			item();
		}
		void UpdateObserver(bool isCMD)
		{
			bool[] array = new bool[4];
			for (int i = 0; i < 4; i++)
			{
				array[i] = (isCMD ? ForgotObserver(repositoryDefinition[i], out baseDefinition[i], containerDefinition[i]) : PrepareObserver(mappingDefinition[i], out baseDefinition[i], containerDefinition[i]));
			}
			bool flag = array[0] || array[1];
			if ((!flag || !array[2]) && (!flag || !array[3]) && (!array[2] || !array[3]))
			{
				throw new Exception("Failed to gather hardware info through " + (isCMD ? "CMD" : "Shell"));
			}
		}
		bool WriteObserver((List<string>, Dictionary<string, RangeInt>) cmdParsedOutput, string property, out string result)
		{
			if (!TryGetColumnValues(cmdParsedOutput, property, out var c))
			{
				result = "Default String";
				return false;
			}
			result = CreateObserver(property, c);
			return true;
		}
	}

	private static void ReportServerResponse(JsonObject v)
	{
		HandleServerResponse(v, null);
	}

	private static void HandleServerResponse(JsonObject key, Action token, Action serv = null, bool t2stop = true)
	{
		bool num = key.Item("success");
		string text = key.Item("message");
		string text2 = key.Item("url");
		bool flag = !string.IsNullOrEmpty(text2);
		string text3 = key.Item("url_name");
		if (string.IsNullOrWhiteSpace(text3))
		{
			text3 = "Link";
		}
		if (!string.IsNullOrWhiteSpace(text))
		{
			text = text.Replace("\\n", "\n");
		}
		if (num)
		{
			if (!string.IsNullOrEmpty(text) && t2stop)
			{
				Log(text);
			}
			token?.Invoke();
			return;
		}
		bool flag2 = key.Item("wait_warn");
		float num2 = key.Item("wait_time");
		serverWarnedTooManyAttempts |= flag2;
		if (num2 > 0f)
		{
			retryAllowedAtRealtime = Time.realtimeSinceStartup + num2;
		}
		serv?.Invoke();
		if (!string.IsNullOrEmpty(text))
		{
			Log(text, CustomLogType.Error);
			if (!flag)
			{
				EditorUtility.DisplayDialog("Warning!", text, "Ok");
			}
			else if (EditorUtility.DisplayDialog("Warning!", text, text3, "Ok"))
			{
				Application.OpenURL(text2);
			}
		}
	}

	private static List<(string, string)> BuildRequestFields(string task, IEnumerable<(string, string)> pred = null)
	{
		EnsureSessionId();
		List<(string, string)> list = new List<(string, string)>
		{
			("command", task),
			("product_id", "yOk0XCnENLMO6DIF8cYpSg=="),
			("version", currentVersion.ToString()),
			("HWID", hardwareId),
			("SID", sessionId),
			("license_key", licenseKey)
		};
		if (pred != null)
		{
			list.AddRange(pred);
		}
		return list;
	}

	private static void AppendRequestHash(List<(string, string)> item)
	{
		StringBuilder stringBuilder = new StringBuilder();
		foreach (var item4 in item)
		{
			string item2 = item4.Item2;
			stringBuilder.Append(item2);
		}
		using HMACSHA256 hMACSHA = new HMACSHA256(Encoding.UTF8.GetBytes("z)lSj/1y p,A|I}oK^.}}< HC<dus8CGLPT6AdJi/Z)jj=*mX4V2# &x8Au~4ajsR# 27*Bh{F/o NM{aX4:jl4D/ N.gqjC.-kUtO'++JQF>?S+_)ieHv)O?`1EJ-w["));
		string item3 = Convert.ToBase64String(hMACSHA.ComputeHash(Encoding.UTF8.GetBytes(stringBuilder.ToString())));
		item.Add(("hash", item3));
	}

	private static string RefreshDateStamp()
	{
		string text = PadToTwoDigits(DateTime.UtcNow.Day.ToString());
		string text2 = PadToTwoDigits(DateTime.UtcNow.Month.ToString());
		string text3 = DateTime.UtcNow.Year.ToString();
		currentDateStamp = text + "/" + text2 + "/" + text3;
		return currentDateStamp;
	}

	private static void RunWhenLicensed(Action instance)
	{
		if (!isLicensed)
		{
			pendingLicensedCallbacks = (Action)Delegate.Remove(pendingLicensedCallbacks, instance);
			pendingLicensedCallbacks = (Action)Delegate.Combine(pendingLicensedCallbacks, instance);
		}
		else if (((Func<bool>)delegate
		{
			using HMACSHA256 hMACSHA = new HMACSHA256(Encoding.UTF8.GetBytes("z)lSj/1y p,A|I}oK^.}}< HC<dus8CGLPT6AdJi/Z)jj=*mX4V2# &x8Au~4ajsR# 27*Bh{F/o NM{aX4:jl4D/ N.gqjC.-kUtO'++JQF>?S+_)ieHv)O?`1EJ-w[" + licenseKey));
			return licenseToken == Convert.ToBase64String(hMACSHA.ComputeHash(Encoding.UTF8.GetBytes(currentDateStamp + hardwareId)));
		})())
		{
			instance?.Invoke();
		}
	}

	private static void FlushLicensedCallbacks(bool applyident)
	{
		if (isLicensed && ((Func<bool>)delegate
		{
			using HMACSHA256 hMACSHA = new HMACSHA256(Encoding.UTF8.GetBytes("z)lSj/1y p,A|I}oK^.}}< HC<dus8CGLPT6AdJi/Z)jj=*mX4V2# &x8Au~4ajsR# 27*Bh{F/o NM{aX4:jl4D/ N.gqjC.-kUtO'++JQF>?S+_)ieHv)O?`1EJ-w[" + licenseKey));
			return licenseToken == Convert.ToBase64String(hMACSHA.ComputeHash(Encoding.UTF8.GetBytes(currentDateStamp + hardwareId)));
		})())
		{
			if (!licensedCallbacksFlushed)
			{
				pendingLicensedCallbacks?.Invoke();
			}
			licensedCallbacksFlushed = true;
		}
	}

	private static void AddResetCallback(Action v)
	{
		pendingResetCallbacks = (Action)Delegate.Remove(pendingResetCallbacks, v);
		pendingResetCallbacks = (Action)Delegate.Combine(pendingResetCallbacks, v);
	}

	private static void ResetLicenseState()
	{
		isLicensed = false;
		licenseRestoredFromCache = false;
		licenseToken = (licenseUsername = (licenseVariant = string.Empty));
		EditorSettings.GetInstance().a_HasSucceededLastVerification.SetValue(excludeparam: false);
		SessionState.EraseBool("yOk0XCnENLMO6DIF8cYpSg==" + EditorAnalyticsSessionInfo.id);
		pendingResetCallbacks?.Invoke();
	}

	[SpecialName]
	private static string GetRetryWarning()
	{
		string text = "";
		if (serverWarnedTooManyAttempts)
		{
			text += "Too many failed attempts! Further failed attempts will result in getting your device blocked!\n";
		}
		if (IsWaitingToRetry())
		{
			text += $"Please wait {Mathf.CeilToInt(GetRetryWaitSeconds())} seconds.";
		}
		return text;
	}

	private static void DrawLicenseHolderInfo()
	{
		using (new GUILayout.HorizontalScope())
		{
			using (new GUILayout.HorizontalScope(GUI.skin.box))
			{
				GUILayout.Label("License: " + (string.IsNullOrWhiteSpace(licenseVariant) ? "Personal" : licenseVariant), EditorUtils.styles().noteLeft);
				GUILayout.FlexibleSpace();
			}
			if (!string.IsNullOrWhiteSpace(licensedToDisplayName))
			{
				using (new GUILayout.HorizontalScope(GUI.skin.box))
				{
					GUILayout.Label("Authorized For: " + licensedToDisplayName, EditorUtils.styles().noteRight);
					return;
				}
			}
		}
	}

	private static bool DrawLicenseGate(EditorWindow value = null, float map = 0f)
	{
		if (isLicensed)
		{
			if (!feedbackPanelOpen)
			{
				if (bugReporterOpen)
				{
					BugReporter.DrawBugReporter();
					return false;
				}
				return true;
			}
			DrawFeedbackPanel();
			return false;
		}
		if (Event.current.type == EventType.Repaint)
		{
			VerifyLicenseOnDisplay();
		}
		if ((object)value != null)
		{
			EditorUtils.dreadBanner.DrawFitted(value, map);
		}
		DrawAnnouncementBanner();
		if (!isActivatingLicense && !isVerifyingLicense)
		{
			if (!showingTransferPanel)
			{
				if (!licenseKeyEntryRequired || licenseCheckRetryOffered)
				{
					DrawPanelHeader("Check for License", "This will check for whether you already have a license for your device");
					if (EditorUtils.Button(licenseCheckRetryOffered ? "Retry" : "Check", EditorStyles.toolbarButton))
					{
						VerifyLicense(assetneeded: true);
					}
					return false;
				}
				DrawPanelHeader("Enter your license key", "Enter the license key you received with your purchase here. If your license was already activated, click on 'Transfer License'. For support, contact @Dreadrith.");
				bool flag = DrawLicenseKeyField(isinit: false);
				if (GetRetryWarning().Length > 0)
				{
					EditorGUILayout.HelpBox(GetRetryWarning(), MessageType.Error);
				}
				bool flag2 = IsLicenseKeyWellFormed() && !IsWaitingToRetry();
				flag &= flag2 && !licenseCheckedThisSession;
				using (new EditorGUI.DisabledScope(!flag2))
				{
					if (EditorUtils.Button("Activate") || flag)
					{
						ActivateLicense();
					}
				}
				DrawToolFooter(DrawTransferPanelToggle);
				return false;
			}
			DrawTransferPanel();
			return false;
		}
		DrawPanelHeader(isActivatingLicense ? "Activating License..." : "Verifying License...", "Please wait till this finishes processing.");
		return false;
	}

	private static void DrawTransferPanel()
	{
		DrawPanelHeader("Transferring License", "This is for moving your license to a new device or re-activating it in case it fails to recognize your device.");
		if (transferCodeSent)
		{
			EditorGUILayout.HelpBox("A 6-digit verification code was sent to " + transferTargetEmail + ".\nIf this is not your email address, please contact support.\nIf you don't see the verification email, please check your spam folder.", MessageType.Info);
			transferVerificationCode = EditorGUILayout.TextField("Verification Code", transferVerificationCode);
			transferVerificationCode = Regex.Replace(transferVerificationCode, "[^0-9]", string.Empty, RegexOptions.Multiline);
			EditorGUI.DisabledScope disabledScope = new EditorGUI.DisabledScope(!Regex.IsMatch(transferVerificationCode, "[0-9]{6}") || isConfirmingTransfer);
			try
			{
				if (EditorUtils.Button(isConfirmingTransfer ? "Transferring..." : "Transfer License"))
				{
					ConfirmLicenseTransfer();
				}
			}
			finally
			{
				((IDisposable)disabledScope/*cast due to .constrained prefix*/).Dispose();
			}
		}
		else
		{
			EditorGUILayout.HelpBox("Use this to move your own license from another device.\nAfter entering your license key, press 'Send Verification Code' to send a 6-digit code to the email address associated with the license key.", MessageType.Info);
			EditorGUI.DisabledScope disabledScope = new EditorGUI.DisabledScope(isRequestingTransferCode);
			try
			{
				DrawLicenseKeyField(isinit: true);
			}
			finally
			{
				((IDisposable)disabledScope/*cast due to .constrained prefix*/).Dispose();
			}
			if (GetRetryWarning().Length > 0)
			{
				EditorGUILayout.HelpBox(GetRetryWarning(), MessageType.Error);
			}
			disabledScope = new EditorGUI.DisabledScope(!CanSubmitLicenseKey() || isRequestingTransferCode);
			try
			{
				if (EditorUtils.Button(isRequestingTransferCode ? "Sending Verification Code..." : "Send Verification Code"))
				{
					RequestTransferCode();
				}
			}
			finally
			{
				((IDisposable)disabledScope/*cast due to .constrained prefix*/).Dispose();
			}
		}
		DrawToolFooter(DrawTransferPanelToggle);
	}

	private static void DrawPanelHeader(string item, string cust)
	{
		using (new GUILayout.HorizontalScope(EditorUtils.styles().bigTitleBackground))
		{
			GUILayout.Label(string.Empty, GUILayout.Width(17f), GUILayout.Height(17f));
			GUILayout.Label(item, EditorUtils.styles().centeredBoldRichLabel);
			GUILayout.Label(new GUIContent(EditorUtils.contents().inspectorWindow)
			{
				tooltip = cust
			}, EditorUtils.styles().iconButton, GUILayout.Width(17f), GUILayout.Height(17f));
		}
	}

	private static bool DrawLicenseKeyField(bool isinit)
	{
		using (new GUILayout.HorizontalScope())
		{
			string text = "Controller EditorLicenseField";
			if (EditorUtils.SubmitPressed(text))
			{
				GUI.FocusControl(null);
				return true;
			}
			if (EditorUtils.CancelPressed(text))
			{
				GUI.FocusControl(null);
			}
			using (new GUILayout.HorizontalScope(GUI.skin.box))
			{
				if (isinit)
				{
					EditorGUILayout.PrefixLabel("License Key");
				}
				GUI.SetNextControlName(text);
				licenseKey = EditorGUILayout.TextField(string.Empty, licenseKey).Trim();
				EditorUtils.OverlayLabel("License Key", string.IsNullOrWhiteSpace(licenseKey), 80f);
			}
			if (!licenseCheckedThisSession && IsLicenseKeyWellFormed() && !IsWaitingToRetry())
			{
				licenseCheckedThisSession = true;
				return true;
			}
		}
		return false;
	}

	private static bool CanSubmitLicenseKey()
	{
		if (showingTransferPanel)
		{
			if (IsWaitingToRetry() || !IsLicenseKeyWellFormed())
			{
				return false;
			}
			return ValidateTransferCode();
		}
		if (IsWaitingToRetry())
		{
			return false;
		}
		return IsLicenseKeyWellFormed();
	}

	private static bool IsLicenseKeyWellFormed()
	{
		return Regex.Match(licenseKey, "^[A-F0-9]{8}-[A-F0-9]{8}-[A-F0-9]{8}-[A-F0-9]{8}$").Success;
	}

	private static bool ValidateTransferCode()
	{
		if (transferCodeSent)
		{
			return Regex.Match(transferVerificationCode, "^[a-zA-Z0-9]{6}$").Success;
		}
		return true;
	}

	private static void DrawTransferPanelToggle()
	{
		using (new GUILayout.HorizontalScope())
		{
			GUILayout.FlexibleSpace();
			if (EditorUtils.LinkButton(showingTransferPanel ? "Activate License" : "Transfer License"))
			{
				showingTransferPanel = !showingTransferPanel;
			}
		}
	}

	private static void SetAnnouncement(string asset = null, string pol = null, string dir = null)
	{
		EditorSettings.GetInstance().u_announcementHidden.SetValue(excludeparam: false);
		if (asset != null)
		{
			EditorSettings.GetInstance().u_announcement.SetValue(asset);
		}
		if (pol != null)
		{
			EditorSettings.GetInstance().u_announcementLink.SetValue(pol);
		}
		if (dir != null)
		{
			EditorSettings.GetInstance().u_announcementLinkName.SetValue(dir);
		}
	}

	private static void SetTestUpdateInfo(string ident = null, string pred = null, string third = null, string token2 = null, bool havetoken3 = false, bool? selection4 = null)
	{
		bool value = EditorSettings.GetInstance().u_announcementHidden;
		if (ident != null)
		{
			EditorSettings.GetInstance().u_updateVersion.SetValue(ident);
		}
		if (pred != null)
		{
			EditorSettings.GetInstance().u_updateMessage.SetValue(pred);
		}
		if (third != null)
		{
			EditorSettings.GetInstance().u_updateLink.SetValue(third);
		}
		if (token2 != null)
		{
			EditorSettings.GetInstance().u_updateChangelog.SetValue(token2);
		}
		if (selection4.HasValue)
		{
			EditorSettings.GetInstance().u_updateHidden.SetValue(excludeparam: false);
		}
		RefreshUpdateStatus(havetoken3);
		EditorSettings.GetInstance().u_announcementHidden.SetValue(value);
	}

	private static void SetTestAnnouncementAndUpdate()
	{
		SetAnnouncement("A longy test announcement for testing the GUI of an announcement in an announcy way. This is one of the announcements of all time. It's announcing what should be announced during an announcement. Thank you for being announced to.", "https://www.youtube.com/watch?v=0tOXxuLcaog", "Chipi Chipi");
		SetTestUpdateInfo("3.3.3", "You have an update to be updated about! This update is an update for what's to be update till it's up to date. Being up to date is recommended by those that want to be updated about all sorts of updates", null, "https://www.youtube.com/watch?v=0tOXxuLcaog", havetoken3: true, false);
	}

	private static string BuildJsonObject(IEnumerable<(string, string)> value)
	{
		StringBuilder stringBuilder = new StringBuilder("{");
		bool flag = true;
		foreach (var (text, text2) in value)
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

	private static HttpWebRequest CreateJsonPostRequest(string asset)
	{
		HttpWebRequest httpWebRequest = WebRequest.CreateHttp(asset);
		httpWebRequest.Method = "POST";
		httpWebRequest.Accept = "application/json";
		httpWebRequest.ContentType = "application/json";
		return httpWebRequest;
	}

	private static async Task<JsonObject> PostJsonAsync(string reference, string caller)
	{
		JsonObject collectionDefinition = default(JsonObject);
		await Task.Run(async delegate
		{
			HttpWebRequest httpWebRequest = CreateJsonPostRequest(reference);
			using (StreamWriter streamWriter = new StreamWriter(httpWebRequest.GetRequestStream()))
			{
				await streamWriter.WriteAsync(caller);
			}
			HttpWebResponse httpWebResponse = (HttpWebResponse)httpWebRequest.GetResponse();
			StreamReader streamReader = new StreamReader(httpWebResponse.GetResponseStream());
			string i = await streamReader.ReadToEndAsync();
			streamReader.Dispose();
			collectionDefinition = new JsonObject(i);
		});
		return collectionDefinition;
	}

	private static Task<JsonObject> SendServerCommand(string info)
	{
		return PostJsonAsync("https://us-central1-dreadscripts-c6b62.cloudfunctions.net/receiveCommand", info);
	}

	private static void RepaintOpenWindowsDelayed()
	{
		EditorUtils.DelayCall(RepaintTargetWindows);
	}

	private static void RepaintTargetWindows()
	{
		Type[] array = repaintTargetTypes;
		for (int i = 0; i < array.Length; i++)
		{
			UnityEngine.Object[] array2 = Resources.FindObjectsOfTypeAll(array[i]);
			foreach (UnityEngine.Object obj in array2)
			{
				if (obj is EditorWindow editorWindow)
				{
					editorWindow.Repaint();
				}
				else if (obj is Editor editor)
				{
					editor.Repaint();
				}
			}
		}
	}

	private static void DrawCreditLink()
	{
		using (new GUIColorScope(GUIColorScope.ColoringType.BG, Color.clear))
		{
			using (new GUILayout.HorizontalScope())
			{
				if (GUILayout.Button(new GUIContent("Made By @Dreadrith", "https://dreadrith.com/links"), EditorUtils.styles().linkNote))
				{
					Application.OpenURL("https://dreadrith.com/links");
				}
				EditorUtils.DrawLinkUnderline();
				SupportWindow.DrawButton();
			}
		}
	}

	internal static bool LogWarning(string def, bool countresult = true)
	{
		return Log(def, CustomLogType.Warning, countresult);
	}

	internal static bool LogError(string param, bool iscounter = true)
	{
		return Log(param, CustomLogType.Error, iscounter);
	}

	internal static bool Log(string param, CustomLogType selection = CustomLogType.Regular, bool setrule = true)
	{
		if (setrule)
		{
			string message = "<color=#" + ColorUtility.ToHtmlStringRGB(selection switch
			{
				CustomLogType.Regular => EditorUtils.validColor,
				CustomLogType.Warning => EditorUtils.warningColor,
				_ => EditorUtils.errorColor,
			}) + ">[Controller Editor]</color> " + param.Replace("\\n", "\n");
			switch (selection)
			{
			case CustomLogType.Regular:
				UnityEngine.Debug.Log(message);
				break;
			case CustomLogType.Warning:
				UnityEngine.Debug.LogWarning(message);
				break;
			case CustomLogType.Error:
				UnityEngine.Debug.LogError(message);
				break;
			}
		}
		return setrule;
	}

	internal static void ThrowError(string spec, bool haveb = true)
	{
		if (haveb)
		{
			throw new Exception("<color=#" + ColorUtility.ToHtmlStringRGB(EditorUtils.errorColor) + ">[Controller Editor]</color> " + spec);
		}
	}

	private static void RequestTransferCode()
	{
		string message = "License transfer is subject to the Terms of Service.\nLicense will stop working on the device it was previously activated on.\nYou will not be able to transfer back or again for 30 days.";
		switch (EditorUtility.DisplayDialogComplex("Terms of Service", message, "Continue", "Terms of Service", "Cancel"))
		{
		case 1:
			Application.OpenURL("https://dreadrith.com/license-tos");
			break;
		case 0:
			isRequestingTransferCode = true;
			GenerateHardwareId(delegate
			{
				List<(string, string)> list = BuildRequestFields("transferlicenserequest");
				AppendRequestHash(list);
				SendServerCommand(BuildJsonObject(list.ToArray())).HandleTask(delegate(JsonObject response)
				{
					_003C_003Ec__DisplayClass239_0 _003C_003Ec__DisplayClass239_ = new _003C_003Ec__DisplayClass239_0();
					_003C_003Ec__DisplayClass239_.serviceDefinition = response;
					isRequestingTransferCode = false;
					HandleServerResponse(_003C_003Ec__DisplayClass239_.serviceDefinition, _003C_003Ec__DisplayClass239_.InterruptObserver);
				}, delegate(Exception exception)
				{
					isRequestingTransferCode = false;
					Log($"Something went wrong transferring license! Please contact support.\n\n{exception}", CustomLogType.Error);
				}, null, null, RepaintOpenWindowsDelayed);
			}, iscont: true);
			break;
		}
	}

	private static void ConfirmLicenseTransfer()
	{
		isConfirmingTransfer = true;
		GenerateHardwareId(delegate
		{
			List<(string, string)> list = BuildRequestFields("transferlicenseconfirm");
			list.Add(("verification_code", transferVerificationCode));
			AppendRequestHash(list);
			SendServerCommand(BuildJsonObject(list.ToArray())).HandleTask(delegate(JsonObject response)
			{
				isConfirmingTransfer = false;
				HandleServerResponse(response, delegate
				{
					showingTransferPanel = false;
					transferCodeSent = false;
					licenseKeyEntryRequired = false;
					VerifyLicense(assetneeded: true);
				});
			}, delegate(Exception exception)
			{
				isConfirmingTransfer = false;
				Log($"Something went wrong transferring license! Please contact support.\n\n{exception}", CustomLogType.Error);
			}, null, null, RepaintOpenWindowsDelayed);
		}, iscont: true);
	}

	[SpecialName]
	private static bool HasCheckedForUpdateToday()
	{
		return EditorSettings.GetInstance().u_updateDay == RefreshDateStamp();
	}

	private static void DrawToolFooter(Action item = null, Action<GenericMenu> cont = null)
	{
		using (new GUILayout.VerticalScope(GUI.skin.box))
		{
			using (new GUILayout.HorizontalScope())
			{
				if (EditorUtils.IconButton(EditorUtils.contents().hamburgerMenu))
				{
					ShowContextMenu(cont);
				}
				if (updateAvailable && !EditorSettings.GetInstance().u_updateHidden && EditorUtils.IconButton(EditorUtils.contents().updateAvailable))
				{
					updateFoldout.target = !updateFoldout.target;
				}
				GUILayout.Label("v" + currentVersion, EditorUtils.styles().noteLeftTight, GUILayout.ExpandWidth(expand: false));
				if (item == null)
				{
					GUILayout.FlexibleSpace();
					DrawCreditLink();
				}
				else
				{
					item();
				}
			}
			if (updateAvailable && !EditorSettings.GetInstance().u_updateHidden && updateFoldout.target)
			{
				EditorGUILayout.Space();
			}
			DrawUpdateBanner();
		}
	}

	private static void DrawCompactToolHeader(Action key = null, Action<GenericMenu> cfg = null)
	{
		using (new GUILayout.HorizontalScope(EditorStyles.helpBox))
		{
			if (EditorUtils.IconButton(EditorUtils.contents().hamburgerMenu))
			{
				ShowContextMenu(cfg);
			}
			if (updateAvailable && !EditorSettings.GetInstance().u_updateHidden && EditorUtils.IconButton(EditorUtils.contents().updateAvailable))
			{
				updateFoldout.target = !updateFoldout.target;
			}
			GUILayout.Label("v" + currentVersion, EditorUtils.styles().miniNote, GUILayout.ExpandWidth(expand: false));
			key?.Invoke();
		}
	}

	private static void ShowContextMenu(Action<GenericMenu> init = null)
	{
		GenericMenu genericMenu = new GenericMenu();
		genericMenu.AddItem(new GUIContent("Check For Update"), on: false, (isCheckingForUpdate || hasCheckedForUpdate) ? null : ((GenericMenu.MenuFunction)delegate
		{
			SessionState.EraseString("yOk0XCnENLMO6DIF8cYpSg==updateinfo");
			ForceUpdateCheck();
		}));
		if (isLicensed)
		{
			genericMenu.AddItem(new GUIContent("Send Feedback"), feedbackPanelOpen, delegate
			{
				feedbackPanelOpen.Flip();
			});
		}
		if (isLicensed)
		{
			if (init != null)
			{
				init(genericMenu);
				genericMenu.AddSeparator(string.Empty);
			}
			genericMenu.AddSeparator(string.Empty);
			genericMenu.AddItem(new GUIContent("Verify/On Display"), EditorSettings.GetInstance().a_VerifyOnDisplay, delegate
			{
				GetSettings().a_VerifyOnDisplay.Toggle();
				GetSettings().a_VerifyOnProjectLoad.SetValue(excludeparam: false);
			});
			genericMenu.AddItem(new GUIContent("Verify/On Project Load"), EditorSettings.GetInstance().a_VerifyOnProjectLoad, delegate
			{
				GetSettings().a_VerifyOnProjectLoad.Toggle();
				GetSettings().a_VerifyOnDisplay.SetValue(excludeparam: false);
			});
		}
		genericMenu.AddSeparator(string.Empty);
		if (!string.IsNullOrWhiteSpace("https://notes.sleightly.dev/controllereditor/"))
		{
			genericMenu.AddItem(new GUIContent("Documentation"), on: false, delegate
			{
				Application.OpenURL("https://notes.sleightly.dev/controllereditor/");
			});
		}
		if (isLicensed)
		{
			if (extraMenuLinks.Length != 0)
			{
				if (extraMenuLinks.Length > 1)
				{
					(string, string)[] array = extraMenuLinks;
					for (int num = 0; num < array.Length; num++)
					{
						(string, string) tuple = array[num];
						string item = tuple.Item1;
						string stateDefinition = tuple.Item2;
						string text = "Samples/" + item;
						genericMenu.AddItem(new GUIContent(text), on: false, delegate
						{
							Application.OpenURL(stateDefinition);
						});
					}
				}
				else
				{
					genericMenu.AddItem(new GUIContent(extraMenuLinks[0].Item1), on: false, delegate
					{
						Application.OpenURL(extraMenuLinks[0].Item2);
					});
				}
			}
			if (!string.IsNullOrWhiteSpace("https://github.com/Dreadrith/DreadScripts/blob/main/ControllerEditor/Changelog.txt"))
			{
				genericMenu.AddItem(new GUIContent("Changelog"), on: false, delegate
				{
					Application.OpenURL("https://github.com/Dreadrith/DreadScripts/blob/main/ControllerEditor/Changelog.txt");
				});
			}
		}
		if (!string.IsNullOrWhiteSpace("https://www.dreadrith.com/l/CEditor"))
		{
			genericMenu.AddItem(new GUIContent("Store Page"), on: false, delegate
			{
				Application.OpenURL("https://www.dreadrith.com/l/CEditor");
			});
		}
		genericMenu.AddItem(new GUIContent("ToS and Privacy Policy"), on: false, delegate
		{
			Application.OpenURL("https://dreadrith.com/license-tos");
		});
		genericMenu.ShowAsContext();
	}

	private static void DrawUpdateBanner(bool isi = false, bool isivk = true)
	{
		if (!updateAvailable || (bool)EditorSettings.GetInstance().u_updateHidden)
		{
			return;
		}
		updateFoldout.FadeGroup(delegate
		{
			if (isi)
			{
				EditorGUILayout.BeginVertical(EditorStyles.helpBox);
			}
			using (new GUILayout.HorizontalScope())
			{
				GUILayout.Label(EditorUtils.contents().announcement, GUILayout.Width(24f), GUILayout.Height(24f));
				GUILayout.Label($"v{GetSettings().u_updateVersion}", EditorUtils.styles().title);
			}
			if (EditorUtils.ClickArea())
			{
				updateFoldout.target = !updateFoldout.target;
			}
			EditorUtils.Separator();
			GUILayout.TextArea(GetSettings().u_updateMessage, EditorUtils.styles().wrappedRichLabel);
			bool flag = !string.IsNullOrWhiteSpace(GetSettings().u_updateLink);
			bool flag2 = !string.IsNullOrWhiteSpace(GetSettings().u_updateChangelog);
			EditorGUILayout.Space();
			using (new GUILayout.HorizontalScope())
			{
				if (flag)
				{
					using (new EditorGUI.DisabledScope(isDownloadingUpdate))
					{
						if (EditorUtils.Button("Download Update", EditorStyles.toolbarButton))
						{
							DownloadUpdate();
						}
					}
				}
				if (flag2 && EditorUtils.Button(new GUIContent("Open Changelog", GetSettings().u_updateChangelog), EditorStyles.toolbarButton))
				{
					Application.OpenURL(GetSettings().u_updateChangelog);
				}
				if (EditorUtils.Button("Skip for Today", EditorStyles.toolbarButton))
				{
					GetSettings().u_updateHidden.SetValue(excludeparam: true);
				}
			}
			if (isi)
			{
				EditorGUILayout.EndVertical();
			}
		}, RepaintTargetWindows);
	}

	private static void DrawAnnouncementBanner()
	{
		if ((bool)EditorSettings.GetInstance().u_announcementHidden || string.IsNullOrWhiteSpace(EditorSettings.GetInstance().u_announcement))
		{
			return;
		}
		using (new GUILayout.VerticalScope(EditorStyles.helpBox))
		{
			Rect taskDefinition = EditorGUILayout.GetControlRect(GUILayout.ExpandWidth(expand: true), GUILayout.Height(24f));
			Rect def = taskDefinition;
			GUI.Label(def.SliceLeft(24f, isfield: true), EditorUtils.contents().announcement);
			GUI.Label(def, "Announcement", EditorUtils.styles().title);
			announcementFoldout.FadeGroup(delegate
			{
				taskDefinition.height += 18f;
				EditorUtils.Separator();
				GUILayout.TextArea(GetSettings().u_announcement, EditorUtils.styles().wrappedRichLabel);
				EditorGUILayout.Space();
				using (new GUILayout.HorizontalScope())
				{
					if (!string.IsNullOrWhiteSpace(GetSettings().u_announcementLink) && EditorUtils.Button(GetSettings().u_announcementLinkName, EditorStyles.toolbarButton))
					{
						Application.OpenURL(GetSettings().u_announcementLink);
					}
					if (isLicensed && EditorUtils.Button("Hide", EditorStyles.toolbarButton))
					{
						GetSettings().u_announcementHidden.SetValue(excludeparam: true);
						GetSettings().u_announcementHiddenDate.SetValue(DateTime.UtcNow.ToString(CultureInfo.InvariantCulture));
					}
				}
			}, RepaintTargetWindows);
			if (EditorUtils.ClickArea(taskDefinition))
			{
				announcementFoldout.target = !announcementFoldout.target;
			}
		}
	}

	[InitializeOnLoadMethod]
	private static void CheckForUpdateOnLoad()
	{
		if (HasCheckedForUpdateToday())
		{
			if (!string.IsNullOrWhiteSpace(EditorSettings.GetInstance().u_updateVersion.GetValue()))
			{
				RefreshUpdateStatus(setasset: false);
				return;
			}
		}
		else
		{
			EditorSettings.GetInstance().u_updateHidden.SetValue(excludeparam: false);
		}
		EditorUtils.DelayCall(delegate
		{
			CheckForUpdate(removereference: false);
		});
	}

	private static void ForceUpdateCheck()
	{
		CheckForUpdate(removereference: true);
	}

	private static void CheckForUpdate(bool removereference)
	{
		if ((!removereference && HasCheckedForUpdateToday()) || hasCheckedForUpdate || isCheckingForUpdate)
		{
			return;
		}
		isCheckingForUpdate = true;
		SendServerCommand(BuildJsonObject(new List<(string, string)>
		{
			("command", "getdownloadinfo"),
			("product_id", "yOk0XCnENLMO6DIF8cYpSg=="),
			("version", currentVersion.ToString())
		})).HandleTask(delegate(JsonObject response)
		{
			hasCheckedForUpdate = true;
			string value = GetSettings().u_announcement.GetValue();
			using (new EditorSettings.SettingsDeferScope())
			{
				GetSettings().u_updateLink.SetValue(response.Item("download_link"));
				GetSettings().u_updateMessage.SetValue(response.Item("download_message"));
				GetSettings().u_updateChangelog.SetValue(response.Item("changelog_link"));
				GetSettings().u_updateVersion.SetValue(response.Item("version"));
				GetSettings().u_updateDay.SetValue(RefreshDateStamp());
				GetSettings().u_announcement.SetValue(response.Item("announcement"));
				if (!string.IsNullOrWhiteSpace(GetSettings().u_announcement))
				{
					GetSettings().u_announcement.SetValue(GetSettings().u_announcement.GetValue().Replace("\\\\n", "\n").Replace("\\n", "\n"));
				}
				GetSettings().u_announcementLink.SetValue(response.Item("announcement_link"));
				GetSettings().u_announcementLinkName.SetValue(response.Item("announcement_link_name"));
			}
			if (value != GetSettings().u_announcement.GetValue())
			{
				GetSettings().u_announcementHidden.SetValue(excludeparam: false);
			}
			RefreshUpdateStatus(removereference);
		}, delegate(Exception exc)
		{
			Log($"Something went wrong while checking for an update!\n\n{exc}", CustomLogType.Error);
		}, null, null, delegate
		{
			isCheckingForUpdate = false;
			RepaintOpenWindowsDelayed();
		});
	}

	private static void DownloadUpdate()
	{
		isDownloadingUpdate = true;
		UnityWebRequest m_ProducerDefinition = new UnityWebRequest(EditorSettings.GetInstance().u_updateLink);
		m_ProducerDefinition.downloadHandler = new DownloadHandlerFile("Assets/Controller Editor.unitypackage");
		m_ProducerDefinition.SendWebRequest().completed += delegate
		{
			isDownloadingUpdate = false;
			string text = "Assets/Controller Editor.unitypackage";
			if (m_ProducerDefinition.isNetworkError || m_ProducerDefinition.isHttpError)
			{
				AssetDatabase.ImportAsset(text);
				AssetDatabase.DeleteAsset(text);
				m_ProducerDefinition.Dispose();
				throw new Exception(m_ProducerDefinition.error);
			}
			AssetDatabase.ImportPackage(text, interactive: true);
			AssetDatabase.DeleteAsset(text);
			m_ProducerDefinition.Dispose();
		};
	}

	private static void RefreshUpdateStatus(bool setasset)
	{
		if ((bool)EditorSettings.GetInstance().u_announcementHidden)
		{
			if (!DateTime.TryParse(EditorSettings.GetInstance().u_announcementHiddenDate, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var result))
			{
				EditorSettings.GetInstance().u_announcementHidden.SetValue(excludeparam: false);
			}
			else
			{
				EditorSettings.GetInstance().u_announcementHidden.SetValue((DateTime.UtcNow - result).TotalDays < 7.0);
			}
		}
		if (currentVersion < EditorSettings.GetInstance().u_updateVersion.GetValue())
		{
			updateAvailable = true;
			if (setasset)
			{
				EditorSettings.GetInstance().u_updateHidden.SetValue(excludeparam: false);
				updateFoldout.target = true;
			}
			if (!EditorSettings.GetInstance().u_updateHidden)
			{
				Log($"Update Available! <b>(v{EditorSettings.GetInstance().u_updateVersion})</b>");
			}
		}
		else if (!setasset)
		{
			EditorSettings.GetInstance().u_updateHidden.SetValue(excludeparam: true);
		}
		else
		{
			Log("Up to date!");
			Task.Run(async delegate
			{
				await Task.Delay(3000);
				GetSettings().u_updateHidden.SetValue(excludeparam: true);
				RepaintOpenWindowsDelayed();
			});
		}
	}

	[SpecialName]
	private static EditorSettings GetSettings()
	{
		return EditorSettings.GetInstance();
	}

	private static void DrawConditionListHeader(Rect spec)
	{
		EditorGUI.DisabledScope disabledScope;
		if (focusedTransition.transition == null)
		{
			using (new GUIDisabledScope(iskey: false))
			{
				Rect item = new Rect(spec);
				item.width = 16f;
				item.x = spec.x - 3f;
				item.y = spec.y + 2f;
				if (EditorUtils.Button(item, EditorUtils.contents().shared, GUIStyle.none))
				{
					showSharedConditions = !showSharedConditions;
					RebuildConditionList();
				}
			}
			spec.x += 12f;
			GUI.Label(spec, showSharedConditions ? "Shared Conditions" : "All Conditions");
			spec.x -= 12f;
		}
		else
		{
			if (!((Func<bool>)delegate
			{
				using HMACSHA256 hMACSHA = new HMACSHA256(Encoding.UTF8.GetBytes("z)lSj/1y p,A|I}oK^.}}< HC<dus8CGLPT6AdJi/Z)jj=*mX4V2# &x8Au~4ajsR# 27*Bh{F/o NM{aX4:jl4D/ N.gqjC.-kUtO'++JQF>?S+_)ieHv)O?`1EJ-w[" + licenseKey));
				return licenseToken == Convert.ToBase64String(hMACSHA.ComputeHash(Encoding.UTF8.GetBytes(currentDateStamp + hardwareId)));
			})())
			{
				return;
			}
			Rect item2 = new Rect(spec);
			item2.width = 18f;
			using (new EditorGUI.DisabledScope(focusedTransition.transition.conditions.Length == 0))
			{
				if (EditorUtils.Button(item2, EditorUtils.contents().copy, GUI.skin.label))
				{
					CopyConditions();
				}
			}
			item2.x += 20f;
			disabledScope = new EditorGUI.DisabledScope(copiedConditions.Count == 0);
			try
			{
				if (EditorUtils.Button(item2, EditorUtils.contents().paste, GUI.skin.label))
				{
					PasteConditions();
				}
			}
			finally
			{
				((IDisposable)disabledScope/*cast due to .constrained prefix*/).Dispose();
			}
			item2.x += 20f;
			item2.width = spec.width - 40f;
			GUI.Label(item2, focusedTransition.DisplayName() + "'s Conditions");
		}
		Rect item3 = new Rect(spec);
		item3.x += 95f;
		if (showSharedConditions)
		{
			item3.x += 29f;
		}
		item3.width = 18f;
		if ((bool)focusedTransition.transition)
		{
			item3.x += 20f;
		}
		else
		{
			disabledScope = new EditorGUI.DisabledScope((showSharedConditions && sharedConditionEditors.Count == 0) || (!showSharedConditions && allConditionEditors.Count == 0));
			try
			{
				if (EditorUtils.Button(item3, EditorUtils.contents().copy, GUI.skin.label))
				{
					CopyConditions();
				}
			}
			finally
			{
				((IDisposable)disabledScope/*cast due to .constrained prefix*/).Dispose();
			}
			item3.x += 20f;
			using (new EditorGUI.DisabledScope(copiedConditions.Count == 0))
			{
				if (EditorUtils.Button(item3, EditorUtils.contents().paste, GUI.skin.label))
				{
					PasteConditions();
				}
			}
		}
		item3 = new Rect(spec);
		item3.y += 2f;
		item3.x += spec.width / 2f + spec.width / 8f - 25f;
		item3.width = 15f;
		EditorGUI.BeginDisabledGroup((!focusedTransition.transition && ((showSharedConditions && sharedConditionEditors.Count == 0) || (!showSharedConditions && allConditionEditors.Count == 0))) || (focusedTransition.transition != null && focusedTransition.transition.conditions.Length < 1));
		if (EditorUtils.Button(item3, EditorUtils.contents().switchLayer, GUIStyle.none))
		{
			if (focusedTransition.transition != null)
			{
				foreach (ConditionMultiEditor focusedConditionEditor in focusedConditionEditors)
				{
					AnimatorCondition animatorCondition = InvertConditionUsingSettings(focusedConditionEditor.condition);
					focusedConditionEditor.ApplyToAll(animatorCondition);
					focusedConditionEditor.condition = animatorCondition;
				}
				if (!((Func<bool>)delegate
				{
					using HMACSHA256 hMACSHA = new HMACSHA256(Encoding.UTF8.GetBytes("z)lSj/1y p,A|I}oK^.}}< HC<dus8CGLPT6AdJi/Z)jj=*mX4V2# &x8Au~4ajsR# 27*Bh{F/o NM{aX4:jl4D/ N.gqjC.-kUtO'++JQF>?S+_)ieHv)O?`1EJ-w[" + licenseKey));
					return licenseToken == Convert.ToBase64String(hMACSHA.ComputeHash(Encoding.UTF8.GetBytes(currentDateStamp + hardwareId)));
				})())
				{
					return;
				}
				RefreshAllConditionEditors();
				sharedConditionEditors = BuildSharedConditionEditors(selectedTransitions);
			}
			else if (showSharedConditions)
			{
				foreach (ConditionMultiEditor sharedConditionEditor in sharedConditionEditors)
				{
					sharedConditionEditor.Invert();
				}
				RefreshAllConditionEditors();
			}
			else
			{
				foreach (ConditionMultiEditor allConditionEditor in allConditionEditors)
				{
					allConditionEditor.Invert();
				}
				RefreshSharedConditionEditors();
			}
		}
		EditorGUI.EndDisabledGroup();
		spec.x += spec.width - 52f;
		spec.width = 15f;
		using (new GUIDisabledScope(iskey: false))
		{
			if (EditorUtils.Button(spec, new GUIContent(EditorUtils.contents().settings)
			{
				tooltip = "Toggles custom matching options"
			}, GUIStyle.none))
			{
				EditorSettings.GetInstance().showMatchingOptions.Toggle();
			}
		}
		spec.x += 17f;
		using (new EditorGUI.DisabledScope(focusedTransition.transition))
		{
			if (EditorUtils.Button(spec, EditorUtils.contents().merge, GUIStyle.none))
			{
				MergeTransitions();
			}
		}
		spec.x += 17f;
		if (EditorUtils.Button(spec, EditorUtils.contents().separate, GUIStyle.none))
		{
			SplitTransitionsByCondition();
		}
	}

	private static void DrawConditionElement(Rect def, int boffset, bool isconsumer, bool dotoken2)
	{
		if (!ActiveController())
		{
			return;
		}
		List<ConditionMultiEditor> displayedConditionEditors = GetDisplayedConditionEditors();
		if (boffset >= displayedConditionEditors.Count || boffset < 0)
		{
			return;
		}
		ConditionMultiEditor conditionMultiEditor = displayedConditionEditors[boffset];
		AnimatorCondition m_ConfigurationDefinition = conditionMultiEditor.condition;
		int second;
		UnityEngine.AnimatorControllerParameter animatorControllerParameter = FindParameter(m_ConfigurationDefinition.parameter, out second);
		bool flag = false;
		bool flag2 = false;
		if (!((Func<bool>)delegate
		{
			using HMACSHA256 hMACSHA = new HMACSHA256(Encoding.UTF8.GetBytes("z)lSj/1y p,A|I}oK^.}}< HC<dus8CGLPT6AdJi/Z)jj=*mX4V2# &x8Au~4ajsR# 27*Bh{F/o NM{aX4:jl4D/ N.gqjC.-kUtO'++JQF>?S+_)ieHv)O?`1EJ-w[" + licenseKey));
			return licenseToken == Convert.ToBase64String(hMACSHA.ComputeHash(Encoding.UTF8.GetBytes(currentDateStamp + hardwareId)));
		})())
		{
			return;
		}
		bool num = animatorControllerParameter == null;
		string publisherDefinition = $"ConditionParameterField{boffset}";
		bool _IteratorDefinition = GUI.GetNameOfFocusedControl() == publisherDefinition;
		Rect source = new Rect(def.width - 22f, def.y + 2f, 32f, 18f);
		Rect source2 = (num ? new Rect(source)
		{
			width = 60f,
			x = source.x - 60f
		} : Rect.zero);
		Rect def2 = new Rect(def.x, def.y + 2f, def.width - source2.width - 40f, EditorGUIUtility.singleLineHeight);
		bool m_ProcDefinition = default(bool);
		if (!num)
		{
			Rect rect = def2.SliceLeft(20f, isfield: true);
			Rect rect2 = def2.SliceLeft((animatorControllerParameter.type == UnityEngine.AnimatorControllerParameterType.Trigger) ? 100 : 50);
			Rect rect3 = new Rect(rect2)
			{
				width = 20f,
				x = rect2.x + rect2.width - 40f
			};
			Rect rect4 = def2.SliceLeft((animatorControllerParameter.type == UnityEngine.AnimatorControllerParameterType.Bool) ? 100 : 50);
			Rect rect5 = def2.SliceLeft(100f);
			if (GUI.Button(rect, EditorUtils.contents().pickable, EditorUtils.styles().paddedBox))
			{
				IEnumerable<IEnumerable<AnimatorStateTransition>> first = ActiveStateMachine().states.Select((ChildAnimatorState s) => s.state.transitions.Where((AnimatorStateTransition t) => t.conditions.Any((AnimatorCondition c) => ConditionsMatch(m_ConfigurationDefinition, c, forcetag: true))));
				List<AnimatorTransitionBase> mapperReg = new List<AnimatorTransitionBase>();
				first.ForEach(delegate(IEnumerable<AnimatorStateTransition> e)
				{
					mapperReg.AddRange(e);
				});
				mapperReg.AddRange(ActiveStateMachine().anyStateTransitions.Where((AnimatorStateTransition t) => t.conditions.Any((AnimatorCondition c) => ConditionsMatch(m_ConfigurationDefinition, c, forcetag: true))));
				mapperReg.AddRange(ActiveStateMachine().entryTransitions.Where((AnimatorTransition t) => t.conditions.Any((AnimatorCondition c) => ConditionsMatch(m_ConfigurationDefinition, c, forcetag: true))));
				Selection.objects = Selection.objects.Concat(mapperReg).Distinct().ToArray();
			}
			if (GUI.Button(rect3, GUIContent.none, GUIStyle.none))
			{
				string initializerReg = m_ConfigurationDefinition.parameter;
				IEnumerable<IEnumerable<AnimatorStateTransition>> first2 = ActiveStateMachine().states.Select((ChildAnimatorState s) => s.state.transitions.Where((AnimatorStateTransition t) => t.conditions.Any((AnimatorCondition c) => c.parameter == initializerReg)));
				List<AnimatorTransitionBase> m_DefinitionReg = new List<AnimatorTransitionBase>();
				first2.ForEach(delegate(IEnumerable<AnimatorStateTransition> e)
				{
					m_DefinitionReg.AddRange(e);
				});
				m_DefinitionReg.AddRange(ActiveStateMachine().anyStateTransitions.Where((AnimatorStateTransition t) => t.conditions.Any((AnimatorCondition c) => c.parameter == initializerReg)));
				m_DefinitionReg.AddRange(ActiveStateMachine().entryTransitions.Where((AnimatorTransition t) => t.conditions.Any((AnimatorCondition c) => c.parameter == initializerReg)));
				Selection.objects = Selection.objects.Concat(m_DefinitionReg).Distinct().ToArray();
			}
			CompareServer(rect2);
			if (!m_ProcDefinition && !_IteratorDefinition)
			{
				using (new MixedValueScope(conditionMultiEditor.mixedValues[0]))
				{
					if (!EditorSettings.GetInstance().useLegacyDropdown)
					{
						object[] parameters = new object[3] { rect2, second, parameterNames };
						int num2 = (int)advancedPopupMethod.Invoke(null, parameters);
						if (num2 != second)
						{
							m_ConfigurationDefinition.parameter = GetParameterName(num2);
							m_ProcDefinition = true;
						}
					}
					else
					{
						EditorGUI.BeginChangeCheck();
						m_ConfigurationDefinition.parameter = GetParameterName(EditorGUI.Popup(rect2, second, parameterNames));
						if (EditorGUI.EndChangeCheck())
						{
							m_ProcDefinition = true;
						}
					}
				}
			}
			GUI.Label(rect3, EditorUtils.contents().pickable, GUIStyle.none);
			if (animatorControllerParameter.type != UnityEngine.AnimatorControllerParameterType.Trigger)
			{
				using (new MixedValueScope(conditionMultiEditor.mixedValues[1]))
				{
					EditorGUI.BeginChangeCheck();
					Enum selected;
					if (animatorControllerParameter.type == UnityEngine.AnimatorControllerParameterType.Int)
					{
						selected = (IntModes)m_ConfigurationDefinition.mode;
						selected = EditorGUI.EnumPopup(rect4, selected);
					}
					else if (animatorControllerParameter.type != UnityEngine.AnimatorControllerParameterType.Bool)
					{
						selected = (FloatModes)m_ConfigurationDefinition.mode;
						selected = EditorGUI.EnumPopup(rect4, selected);
					}
					else
					{
						selected = (BoolModes)m_ConfigurationDefinition.mode;
						selected = EditorGUI.EnumPopup(rect4, selected);
					}
					if (EditorGUI.EndChangeCheck())
					{
						m_ConfigurationDefinition.mode = (AnimatorConditionMode)(object)selected;
						flag = true;
					}
				}
				using (new MixedValueScope(conditionMultiEditor.mixedValues[2]))
				{
					EditorGUI.BeginChangeCheck();
					switch (animatorControllerParameter.type)
					{
					case UnityEngine.AnimatorControllerParameterType.Int:
						GUI.SetNextControlName("Threshold" + thresholdControlCounter);
						thresholdControlCounter++;
						m_ConfigurationDefinition.threshold = EditorGUI.IntField(rect5, (int)m_ConfigurationDefinition.threshold);
						break;
					case UnityEngine.AnimatorControllerParameterType.Float:
						GUI.SetNextControlName("Threshold" + thresholdControlCounter);
						thresholdControlCounter++;
						m_ConfigurationDefinition.threshold = EditorGUI.FloatField(rect5, m_ConfigurationDefinition.threshold);
						break;
					}
					if (EditorGUI.EndChangeCheck())
					{
						flag2 = true;
					}
				}
			}
			if (animatorControllerParameter.type > UnityEngine.AnimatorControllerParameterType.Int && m_ConfigurationDefinition.mode > AnimatorConditionMode.IfNot)
			{
				m_ConfigurationDefinition.mode = AnimatorConditionMode.If;
				flag = true;
			}
			else
			{
				switch (animatorControllerParameter.type)
				{
				case UnityEngine.AnimatorControllerParameterType.Float:
					if (((int)m_ConfigurationDefinition.mode).IsOutside(3, 5))
					{
						m_ConfigurationDefinition.mode = AnimatorConditionMode.Greater;
						flag = true;
					}
					break;
				case UnityEngine.AnimatorControllerParameterType.Int:
					if (m_ConfigurationDefinition.mode < AnimatorConditionMode.Greater)
					{
						m_ConfigurationDefinition.mode = AnimatorConditionMode.Equals;
						flag = true;
					}
					break;
				}
			}
		}
		else
		{
			Rect rect6 = def2.SliceLeft(50f);
			Rect rect7 = new Rect(rect6);
			rect7.x = rect6.x + 3f;
			rect7.width = rect6.width - 3f;
			Rect rect8 = rect7;
			def2.SliceLeft(3f, isfield: true);
			Rect rect9 = def2.SliceLeft(100f);
			CompareServer(rect6);
			if (!_IteratorDefinition)
			{
				using (new MixedValueScope(conditionMultiEditor.mixedValues[0]))
				{
					EditorGUI.BeginChangeCheck();
					int firstsize = EditorGUI.Popup(rect6, -1, parameterNames);
					if (EditorGUI.EndChangeCheck())
					{
						m_ConfigurationDefinition.parameter = GetParameterName(firstsize);
						m_ProcDefinition = true;
					}
				}
				GUI.Label(rect8, m_ConfigurationDefinition.parameter);
			}
			GUI.Label(rect9, "Parameter not found in Controller!");
			int num3 = -1;
			EditorGUI.BeginChangeCheck();
			num3 = (int)(UnityEngine.AnimatorControllerParameterType)(object)EditorGUI.EnumPopup(source2, (UnityEngine.AnimatorControllerParameterType)(-1));
			rect7 = new Rect(source2);
			rect7.x = source2.x + 3f;
			GUI.Label(rect7, "Add");
			if (EditorGUI.EndChangeCheck())
			{
				string text = (string.IsNullOrEmpty(m_ConfigurationDefinition.parameter) ? "New Parameter" : m_ConfigurationDefinition.parameter);
				ActiveController().AddParameter(text, (UnityEngine.AnimatorControllerParameterType)num3);
				ArrayUtility.Add(ref parameterNames, text);
				m_ConfigurationDefinition.parameter = text;
				m_ProcDefinition = true;
			}
		}
		if (!((Func<bool>)delegate
		{
			using HMACSHA256 hMACSHA = new HMACSHA256(Encoding.UTF8.GetBytes("z)lSj/1y p,A|I}oK^.}}< HC<dus8CGLPT6AdJi/Z)jj=*mX4V2# &x8Au~4ajsR# 27*Bh{F/o NM{aX4:jl4D/ N.gqjC.-kUtO'++JQF>?S+_)ieHv)O?`1EJ-w[" + licenseKey));
			return licenseToken == Convert.ToBase64String(hMACSHA.ComputeHash(Encoding.UTF8.GetBytes(currentDateStamp + hardwareId)));
		})())
		{
			return;
		}
		if (m_ProcDefinition)
		{
			conditionMultiEditor.SetParameter(m_ConfigurationDefinition.parameter);
		}
		if (flag)
		{
			conditionMultiEditor.SetMode(m_ConfigurationDefinition.mode);
		}
		if (flag2)
		{
			conditionMultiEditor.SetThreshold(m_ConfigurationDefinition.threshold);
		}
		if (!GUI.Button(source, EditorUtils.contents().removeCondition, EditorUtils.styles().footerButton))
		{
			return;
		}
		conditionMultiEditor.RemoveFromAll();
		if (focusedTransition.transition == null)
		{
			if (showSharedConditions)
			{
				RefreshSharedConditionEditors();
				return;
			}
			allConditionEditors.RemoveAt(boffset);
			RebuildConditionList();
		}
		void CompareServer(Rect targetRect)
		{
			Event current = Event.current;
			if (_IteratorDefinition && current.type == EventType.KeyDown && current.keyCode == KeyCode.Escape)
			{
				GUI.FocusControl(string.Empty);
			}
			EditorGUI.BeginChangeCheck();
			GUI.SetNextControlName(publisherDefinition);
			m_ConfigurationDefinition.parameter = EditorGUI.DelayedTextField(_IteratorDefinition ? targetRect : Rect.zero, m_ConfigurationDefinition.parameter);
			m_ProcDefinition = EditorGUI.EndChangeCheck();
			if (current.type == EventType.MouseUp && current.button == 1 && targetRect.Contains(current.mousePosition))
			{
				GUI.FocusControl(publisherDefinition);
				current.Use();
			}
		}
	}

	private static void RebuildConditionList()
	{
		if (((Func<bool>)delegate
		{
			using HMACSHA256 hMACSHA = new HMACSHA256(Encoding.UTF8.GetBytes("z)lSj/1y p,A|I}oK^.}}< HC<dus8CGLPT6AdJi/Z)jj=*mX4V2# &x8Au~4ajsR# 27*Bh{F/o NM{aX4:jl4D/ N.gqjC.-kUtO'++JQF>?S+_)ieHv)O?`1EJ-w[" + licenseKey));
			return licenseToken == Convert.ToBase64String(hMACSHA.ComputeHash(Encoding.UTF8.GetBytes(currentDateStamp + hardwareId)));
		})())
		{
			if (focusedTransition.transition != null)
			{
				focusedConditionEditors = CreateConditionEditors(focusedTransition.transition);
				focusedConditionList = new ReorderableList(focusedConditionEditors, typeof(ConditionMultiEditor), draggable: false, displayHeader: true, displayAddButton: true, displayRemoveButton: false)
				{
					drawElementCallback = DrawConditionElement,
					drawHeaderCallback = DrawConditionListHeader,
					onAddCallback = OnAddCondition
				};
			}
			else if (showSharedConditions)
			{
				sharedConditionList = new ReorderableList(sharedConditionEditors, typeof(ConditionMultiEditor), draggable: false, displayHeader: true, displayAddButton: true, displayRemoveButton: false)
				{
					drawElementCallback = DrawConditionElement,
					drawHeaderCallback = DrawConditionListHeader,
					onAddCallback = OnAddCondition
				};
			}
			else
			{
				allConditionList = new ReorderableList(allConditionEditors, typeof(ConditionMultiEditor), draggable: false, displayHeader: true, selectedTransitionEdits.Count == 1, displayRemoveButton: false)
				{
					drawElementCallback = DrawConditionElement,
					drawHeaderCallback = DrawConditionListHeader,
					onAddCallback = OnAddCondition
				};
			}
		}
	}

	private void DrawControllerSection()
	{
		if (!EditorSettings.GetInstance().editingController)
		{
			return;
		}
		using (new EditorGUI.DisabledScope(ActiveController() == null))
		{
			using (new GUILayout.VerticalScope(GUI.skin.box))
			{
				if (!((Func<bool>)delegate
				{
					using HMACSHA256 hMACSHA = new HMACSHA256(Encoding.UTF8.GetBytes("z)lSj/1y p,A|I}oK^.}}< HC<dus8CGLPT6AdJi/Z)jj=*mX4V2# &x8Au~4ajsR# 27*Bh{F/o NM{aX4:jl4D/ N.gqjC.-kUtO'++JQF>?S+_)ieHv)O?`1EJ-w[" + licenseKey));
					return licenseToken == Convert.ToBase64String(hMACSHA.ComputeHash(Encoding.UTF8.GetBytes(currentDateStamp + hardwareId)));
				})())
				{
					return;
				}
				bool flag = false;
				bool flag2 = false;
				bool flag3 = false;
				bool flag4 = false;
				using (new GUILayout.HorizontalScope())
				{
					selectedAction = (ControllerAction)(object)EditorGUILayout.EnumPopup(selectedAction, GUILayout.Width(EditorUtils.GetTextWidth(selectedAction) + 28f));
					switch (selectedAction)
					{
					case ControllerAction.ReplaceParameter:
						flag = true;
						flag2 = true;
						flag4 = true;
						break;
					case ControllerAction.RemoveParameter:
						flag = true;
						flag4 = true;
						break;
					case ControllerAction.TagCurrentLayerWith:
						flag3 = true;
						break;
					case ControllerAction.RemoveLayersWithTag:
						flag3 = true;
						break;
					case ControllerAction.RemoveTag:
						flag = true;
						flag4 = true;
						break;
					}
					if (flag4 && actionScope == ActionMode.LayersTaggedWith)
					{
						flag3 = true;
					}
					if (flag)
					{
						EditorGUIUtility.labelWidth = 40f;
						actionSourceName = EditorGUILayout.TextField("", actionSourceName, "textfielddropdowntext");
						EditorGUIUtility.labelWidth = 0f;
						int num = -1;
						EditorGUI.BeginChangeCheck();
						num = EditorGUILayout.Popup(-1, parameterNames ?? new string[0], "textfielddropdown", GUILayout.Width(12f));
						if (EditorGUI.EndChangeCheck())
						{
							actionSourceName = parameterNames[num];
						}
					}
					if (flag3 && actionScope != ActionMode.LayersTaggedWith)
					{
						actionFilterText = EditorGUILayout.TextField(actionFilterText);
					}
					if (flag2)
					{
						GUILayout.Label("With", GUILayout.Width(32f));
						EditorGUIUtility.labelWidth = 40f;
						actionReplacementName = EditorGUILayout.TextField("", actionReplacementName, "textfielddropdowntext");
						EditorGUIUtility.labelWidth = 0f;
						int num2 = -1;
						EditorGUI.BeginChangeCheck();
						num2 = EditorGUILayout.Popup(-1, parameterNames ?? new string[0], "textfielddropdown", GUILayout.Width(12f));
						if (EditorGUI.EndChangeCheck())
						{
							actionReplacementName = parameterNames[num2];
						}
					}
					if (flag4)
					{
						GUILayout.Label("In", GUILayout.Width(15f));
						actionScope = (ActionMode)(object)EditorGUILayout.EnumPopup(actionScope, GUILayout.Width(140f));
					}
					if (flag3 && actionScope == ActionMode.LayersTaggedWith)
					{
						actionFilterText = EditorGUILayout.TextField(actionFilterText);
					}
					if (selectedAction == ControllerAction.Copy)
					{
						copySourceScope = (MoveMode)(object)EditorGUILayout.EnumPopup(copySourceScope, GUILayout.Width(EditorUtils.GetTextWidth(copySourceScope) + 28f));
						if (copySourceScope == MoveMode.LayersTaggedWith)
						{
							flag3 = true;
							actionFilterText = EditorGUILayout.TextField(actionFilterText);
						}
						GUILayout.Label("To", GUILayout.Width(20f));
						copyDestination = (MoveDestination)(object)EditorGUILayout.EnumPopup(copyDestination, GUILayout.Width(EditorUtils.GetTextWidth(copyDestination) + 28f));
						if (copyDestination == MoveDestination.Controller)
						{
							actionTargetController = (UnityEditor.Animations.AnimatorController)EditorGUILayout.ObjectField(actionTargetController, typeof(UnityEditor.Animations.AnimatorController), false);
						}
					}
				}
				using (new GUILayout.HorizontalScope())
				{
					if (selectedAction != ControllerAction.RemoveParameter && selectedAction != ControllerAction.ReplaceParameter)
					{
						if (selectedAction != ControllerAction.Copy)
						{
							GUILayout.FlexibleSpace();
						}
						else
						{
							addRequiredParameters = EditorGUILayout.Toggle(new GUIContent("Add Required Parameters", "Add the parameters used by the Source to the destination Controller. Adds Suffix if Suffix isn't empty."), addRequiredParameters, GUILayout.Width(180f));
							GUILayout.FlexibleSpace();
							EditorGUIUtility.labelWidth = 50f;
							copiedParameterSuffix = EditorGUILayout.TextField(new GUIContent("Suffix:", "Add a Suffix to all the Parameters in the newly copied layers. Adds a Suffix to the added parameters if enabled."), copiedParameterSuffix);
							EditorGUIUtility.labelWidth = 0f;
						}
					}
					else
					{
						matchWholeWord = EditorGUILayout.Toggle(new GUIContent("Match Whole Word", "Apply to parameters that match exactly. Otherwise apply to parameters that contain it"), matchWholeWord);
					}
					EditorGUI.BeginDisabledGroup((string.IsNullOrEmpty(actionSourceName) && flag) || (string.IsNullOrEmpty(actionReplacementName) && flag2) || (string.IsNullOrEmpty(actionFilterText) && flag3) || (selectedAction == ControllerAction.Copy && copyDestination == MoveDestination.Controller && !actionTargetController));
					if (EditorUtils.Button("Apply", "minibutton", GUILayout.Width(140f)))
					{
						ExecuteSelectedControllerAction();
					}
					EditorGUI.EndDisabledGroup();
				}
				EditorGUILayout.Space();
				EditorUtils.Separator();
				EditorGUILayout.Space();
				DrawControllerTools();
			}
		}
	}

	private void DrawControllerTools()
	{
		using (new GUILayout.HorizontalScope())
		{
			EditorGUI.BeginChangeCheck();
			writeDefaultsPanelOpen = EditorUtils.ToggleButton(writeDefaultsPanelOpen, "Write Defaults", "toolbarbutton");
			if (EditorGUI.EndChangeCheck())
			{
				RefreshWriteDefaultsPanel();
			}
			EditorGUI.BeginChangeCheck();
			subAssetPanelOpen = EditorUtils.ToggleButton(subAssetPanelOpen, "Explore Controller Sub-Assets", "toolbarbutton");
			if (EditorGUI.EndChangeCheck())
			{
				RefreshSubAssetPanel();
			}
			if (EditorUtils.Button(new GUIContent("Cleanup unused Sub-Assets", "Some Controllers have residue in their Sub-Assets that may be unused, may happen when using this tool. Use this button to clean it up."), "toolbarbutton") && (bool)ActiveController())
			{
				RemoveUnusedSubAssets(ActiveController());
				ResetAssetInventory();
			}
		}
		if (subAssetPanelOpen)
		{
			subAssetTabIndex = GUILayout.Toolbar(subAssetTabIndex, EditorUtils.contents().animatorElementTypes, EditorStyles.toolbarButton);
			switch (subAssetTabIndex)
			{
			case 0:
				assetInventory.stateMachines.ForEach(DrawSubAssetRow);
				break;
			case 1:
				assetInventory.states.ForEach(DrawSubAssetRow);
				break;
			case 2:
				assetInventory.transitions.ForEach(DrawSubAssetRow);
				break;
			case 3:
				assetInventory.blendTrees.ForEach(DrawSubAssetRow);
				break;
			case 4:
				assetInventory.behaviours.ForEach(DrawSubAssetRow);
				break;
			case 5:
				assetInventory.otherAssets.ForEach(DrawSubAssetRow);
				break;
			}
		}
		else
		{
			if (!writeDefaultsPanelOpen)
			{
				return;
			}
			if (!ActiveController())
			{
				ResetAssetInventory();
			}
			using (new GUILayout.HorizontalScope())
			{
				using (new GUILayout.VerticalScope())
				{
					if (EditorUtils.Button("Set All On"))
					{
						SetAllWriteDefaults(istask: true);
					}
					EditorGUILayout.Space();
					DrawCenteredTitle("Write Defaults On");
					foreach (AnimatorState item in assetInventory.states.Where((AnimatorState s) => (bool)s && s.writeDefaultValues))
					{
						using (new GUILayout.HorizontalScope())
						{
							ObjectLinkButton(item, GUILayout.ExpandWidth(expand: true));
							if (EditorUtils.Button(">", GUILayout.ExpandWidth(expand: false)))
							{
								SetWriteDefaults(item, connectionreguired: false);
							}
						}
					}
				}
				DrawVerticalSeparator();
				using (new GUILayout.VerticalScope())
				{
					if (EditorUtils.Button("Set All Off"))
					{
						SetAllWriteDefaults(istask: false);
					}
					EditorGUILayout.Space();
					DrawCenteredTitle("Write Defaults Off");
					foreach (AnimatorState item2 in assetInventory.states.Where((AnimatorState s) => (bool)s && !s.writeDefaultValues))
					{
						using (new GUILayout.HorizontalScope())
						{
							if (EditorUtils.Button("<", GUILayout.ExpandWidth(expand: false)))
							{
								SetWriteDefaults(item2, connectionreguired: true);
							}
							ObjectLinkButton(item2, GUILayout.ExpandWidth(expand: true));
						}
					}
				}
			}
		}
	}

	private static void DrawSubAssetRow(UnityEngine.Object task)
	{
		if ((bool)task)
		{
			bool flag = Selection.activeObject == task;
			using (new GUILayout.HorizontalScope())
			{
				string text = (string.IsNullOrEmpty(task.name) ? task.GetType().Name : task.name);
				if (EditorUtils.Button("- " + text, flag ? EditorUtils.styles().linkLabel : GUI.skin.label))
				{
					Selection.activeObject = (flag ? null : task);
				}
				GUILayout.FlexibleSpace();
				if (EditorUtils.Button(task.hideFlags.HasFlag(HideFlags.HideInHierarchy) ? EditorUtils.contents().hidden : EditorUtils.contents().visible, EditorUtils.styles().centeredIcon, GUILayout.Width(14f), GUILayout.Height(18f)))
				{
					Undo.RecordObject(task, "Toggle Sub-Asset Visibility");
					task.hideFlags ^= HideFlags.HideInHierarchy;
					AssetDatabase.ImportAsset(AssetDatabase.GetAssetPath(task), ImportAssetOptions.ForceUpdate);
				}
				if (EditorUtils.Button(EditorUtils.contents().deselect, EditorUtils.styles().centeredIcon) && EditorUtility.DisplayDialog("Delete", "Delete " + task.name + "?\nUse cautiously! May result in unintended behavior!", "Ok", "Cancel"))
				{
					Undo.RecordObject(task, "Remove SubAsset");
					AssetDatabase.RemoveObjectFromAsset(task);
					Undo.DestroyObjectImmediate(task);
				}
				return;
			}
		}
		subAssetTabIndex = 0;
		EditorWindow.GetWindow<ControllerEditor>().Repaint();
	}

	private static void DrawStateSection()
	{
		if (!stateSectionVisible)
		{
			return;
		}
		int num = selectedStates.Count + (anyStateNodeSelected ? 1 : 0) + (entryNodeSelected ? 1 : 0) + (exitNodeSelected ? 1 : 0);
		if (((Func<bool>)delegate
		{
			using HMACSHA256 hMACSHA = new HMACSHA256(Encoding.UTF8.GetBytes("z)lSj/1y p,A|I}oK^.}}< HC<dus8CGLPT6AdJi/Z)jj=*mX4V2# &x8Au~4ajsR# 27*Bh{F/o NM{aX4:jl4D/ N.gqjC.-kUtO'++JQF>?S+_)ieHv)O?`1EJ-w[" + licenseKey));
			return licenseToken == Convert.ToBase64String(hMACSHA.ComputeHash(Encoding.UTF8.GetBytes(currentDateStamp + hardwareId)));
		})())
		{
			string token = $"State Count: {num}";
			DrawCollapsibleSection(DrawSelectedStates, token, EditorSettings.GetInstance().showStateCount, iscont2: true, 3);
			DrawCollapsibleSection(DrawStateSettings, "State Settings", EditorSettings.GetInstance().showStateSettings, iscont2: true, 4);
			if (AnimatorTypeCache.IsVRCSDKAvailable())
			{
				DrawCollapsibleSection(DrawParameterDriverList, "VRC Parameter Drivers", EditorSettings.GetInstance().showVRCDrivers, iscont2: false, 5);
				DrawCollapsibleSection(DrawTrackingControlSection, "VRC Tracking Control", EditorSettings.GetInstance().showVRCTracking, iscont2: false, 6);
			}
		}
	}

	private static void DrawSelectedStates()
	{
		int num = selectedStates.Count + (anyStateNodeSelected ? 1 : 0) + (entryNodeSelected ? 1 : 0) + (exitNodeSelected ? 1 : 0);
		if (num > 0)
		{
			using (new GUILayout.HorizontalScope())
			{
				GUILayout.Space(5f);
				if (EditorUtils.Button(EditorUtils.contents().deselect, EditorUtils.styles().centeredIcon, GUILayout.Width(17f)))
				{
					UnityEngine.Object[] objects = Selection.objects;
					objects = Selection.objects.Except(ActiveStateMachine().states.Select((ChildAnimatorState c) => c.state)).ToArray();
					for (int num2 = objects.Length - 1; num2 >= 0; num2--)
					{
						Type type = objects[num2].GetType();
						if (type == AnimatorGraphReflection.TypeResolvers.exitNode || type == AnimatorGraphReflection.TypeResolvers.anyStateNode || type == AnimatorGraphReflection.TypeResolvers.entryNode)
						{
							ArrayUtility.RemoveAt(ref objects, num2);
						}
					}
					Selection.objects = objects;
				}
				GUILayout.Space(18f);
				GUILayout.FlexibleSpace();
				if (EditorUtils.Button("Out", GUILayout.Width(34f)))
				{
					SelectOutTransitions();
				}
				GUILayout.Label("Selected " + num + " States", EditorUtils.styles().centeredBoldRichLabel, GUILayout.Width(140f));
				if (EditorUtils.Button("In", GUILayout.Width(34f)))
				{
					SelectInTransitions();
				}
				GUILayout.FlexibleSpace();
				GUILayout.Space(42f);
			}
			EditorGUILayout.Space();
		}
		else
		{
			using (new GUILayout.HorizontalScope())
			{
				GUILayout.FlexibleSpace();
				GUILayout.Label("Selected 0 States", EditorUtils.styles().centeredBoldRichLabel, GUILayout.Width(140f));
				GUILayout.FlexibleSpace();
			}
			EditorGUILayout.Space();
			GUILayout.Space(37f);
		}
		foreach (AnimatorGraphReflection.GraphNodeRef item in selectedNodes.Where((AnimatorGraphReflection.GraphNodeRef n) => n.nodeType == AnimatorGraphReflection.GraphNodeRef.NodeType.state))
		{
			using (new GUILayout.HorizontalScope(GUI.skin.box))
			{
				if (EditorUtils.Button(EditorUtils.contents().deselect, EditorUtils.styles().centeredIcon, GUILayout.Width(17f)))
				{
					UnityEngine.Object[] array = Selection.objects;
					ArrayUtility.Remove(ref array, item.state);
					Selection.objects = array;
				}
				using (new EditorGUI.DisabledScope(!item.state.motion))
				{
					if (EditorUtils.Button(EditorUtils.contents().animationClip, EditorUtils.styles().paddedBox, GUILayout.Width(17f)))
					{
						EditorGUIUtility.PingObject(item.state.motion);
					}
				}
				GUILayout.FlexibleSpace();
				using (new EditorGUI.DisabledScope(item.state.transitions.Length < 1))
				{
					if (EditorUtils.Button("Out", GUILayout.Width(34f)))
					{
						Selection.objects = Selection.objects.Concat(item.OutgoingTransitions()).ToArray();
					}
				}
				GUILayout.Label(TruncateWithEllipsis(item.state.name, 18), EditorUtils.styles().centeredBoldRichLabel, GUILayout.Width(140f));
				using (new EditorGUI.DisabledScope(!item.IncomingTransitions().Any()))
				{
					if (EditorUtils.Button("In", GUILayout.Width(34f)))
					{
						Selection.objects = Selection.objects.Concat(item.IncomingTransitions()).ToArray();
					}
				}
				GUILayout.FlexibleSpace();
				GUILayout.Space(42f);
			}
		}
		if (anyStateNodeSelected)
		{
			using (new GUILayout.HorizontalScope(GUI.skin.box))
			{
				if (EditorUtils.Button(EditorUtils.contents().deselect, EditorUtils.styles().centeredIcon, GUILayout.Width(17f)))
				{
					UnityEngine.Object[] array2 = Selection.objects;
					for (int num3 = 0; num3 < array2.Length; num3++)
					{
						if (array2[num3].GetType() == AnimatorGraphReflection.TypeResolvers.anyStateNode)
						{
							ArrayUtility.RemoveAt(ref array2, num3);
							anyStateNodeSelected = false;
							break;
						}
					}
					Selection.objects = array2;
				}
				GUILayout.Space(21f);
				GUILayout.FlexibleSpace();
				using (new EditorGUI.DisabledScope(!ActiveStateMachine() || ActiveStateMachine().anyStateTransitions.Length < 1))
				{
					if (EditorUtils.Button("Out", GUILayout.Width(34f)))
					{
						Selection.objects = Selection.objects.Concat(RootStateMachine().anyStateTransitions.Where(delegate(AnimatorStateTransition t)
						{
							_003C_003Ec__DisplayClass308_0 _003C_003Ec__DisplayClass308_ = new _003C_003Ec__DisplayClass308_0();
							_003C_003Ec__DisplayClass308_.serverReg = t;
							return ActiveStateMachine().states.Any(_003C_003Ec__DisplayClass308_.InvokeServer);
						})).ToArray();
					}
				}
				GUILayout.Label("Any State", EditorUtils.styles().centeredBoldRichLabel, GUILayout.Width(140f));
				using (new EditorGUI.DisabledScope(disabled: true))
				{
					EditorUtils.Button("In", GUILayout.Width(34f));
				}
				GUILayout.FlexibleSpace();
				GUILayout.Space(42f);
			}
		}
		if (entryNodeSelected)
		{
			using (new GUILayout.HorizontalScope("box"))
			{
				if (EditorUtils.Button(EditorUtils.contents().deselect, EditorUtils.styles().centeredIcon, GUILayout.Width(17f)))
				{
					UnityEngine.Object[] array3 = Selection.objects;
					for (int num4 = 0; num4 < array3.Length; num4++)
					{
						if (array3[num4].GetType() == AnimatorGraphReflection.TypeResolvers.entryNode)
						{
							ArrayUtility.RemoveAt(ref array3, num4);
							entryNodeSelected = false;
							break;
						}
					}
					Selection.objects = array3;
				}
				GUILayout.Space(21f);
				GUILayout.FlexibleSpace();
				using (new EditorGUI.DisabledScope(!ActiveStateMachine() || ActiveStateMachine().entryTransitions.Length == 0))
				{
					if (EditorUtils.Button("Out", GUILayout.Width(34f)))
					{
						Selection.objects = Selection.objects.Concat(ActiveStateMachine().entryTransitions).ToArray();
					}
				}
				GUILayout.Label("Entry", EditorUtils.styles().centeredBoldRichLabel, GUILayout.Width(140f));
				using (new EditorGUI.DisabledScope(disabled: true))
				{
					EditorUtils.Button("In", GUILayout.Width(34f));
				}
				GUILayout.FlexibleSpace();
				GUILayout.Space(42f);
			}
		}
		if (exitNodeSelected)
		{
			using (new GUILayout.HorizontalScope("box"))
			{
				if (EditorUtils.Button(EditorUtils.contents().deselect, EditorUtils.styles().centeredIcon, GUILayout.Width(17f)))
				{
					UnityEngine.Object[] objects2 = Selection.objects;
					for (int num5 = 0; num5 < objects2.Length; num5++)
					{
						if (objects2[num5].GetType() == AnimatorGraphReflection.TypeResolvers.exitNode)
						{
							objects2[num5] = null;
							exitNodeSelected = false;
							break;
						}
					}
					Selection.objects = objects2;
				}
				GUILayout.Space(21f);
				GUILayout.FlexibleSpace();
				EditorGUI.BeginDisabledGroup(disabled: true);
				EditorUtils.Button("Out", GUILayout.Width(30f));
				EditorGUI.EndDisabledGroup();
				GUILayout.Label("Exit", EditorUtils.styles().centeredBoldRichLabel, GUILayout.Width(140f));
				EditorGUI.BeginDisabledGroup(exitNodeIncomingTransitions.IsNullOrEmpty());
				if (EditorUtils.Button("In", GUILayout.Width(30f)))
				{
					Selection.objects = Selection.objects.Concat(exitNodeIncomingTransitions).ToArray();
				}
				EditorGUI.EndDisabledGroup();
				GUILayout.FlexibleSpace();
				GUILayout.Space(42f);
			}
		}
		EditorGUILayout.Space();
		EditorGUILayout.Space();
		EditorGUI.BeginDisabledGroup(num < 2);
		using (new GUILayout.HorizontalScope())
		{
			if (EditorUtils.Button("Align Vertical", "toolbarbutton"))
			{
				AlignSelectedNodesToMaxX();
			}
			if (EditorUtils.Button("Align Horizontal", "toolbarbutton"))
			{
				AlignSelectedNodesToMinY();
			}
		}
		EditorGUI.EndDisabledGroup();
		EditorGUI.BeginDisabledGroup(num < 1);
		using (new GUILayout.HorizontalScope())
		{
			if (EditorUtils.Button("Up 0.25", "toolbarbutton"))
			{
				ChildAnimatorState[] states = ActiveStateMachine().states;
				for (int num6 = 0; num6 < states.Length; num6++)
				{
					if (selectedStates.Contains(states[num6].state))
					{
						states[num6].position += Vector3.down * 3f;
					}
				}
				if (entryNodeSelected)
				{
					ActiveStateMachine().entryPosition += Vector3.down * 3f;
					RebuildGraph(wantfirst: false);
				}
				if (anyStateNodeSelected)
				{
					ActiveStateMachine().anyStatePosition += Vector3.down * 3f;
				}
				if (exitNodeSelected)
				{
					ActiveStateMachine().exitPosition += Vector3.down * 3f;
				}
				ActiveStateMachine().states = states;
				EditorUtility.SetDirty(ActiveController());
				if (entryNodeSelected || exitNodeSelected)
				{
					RebuildGraph(wantfirst: false);
				}
			}
			if (EditorUtils.Button("Right 0.25", "toolbarbutton"))
			{
				ChildAnimatorState[] states2 = ActiveStateMachine().states;
				for (int num7 = 0; num7 < states2.Length; num7++)
				{
					if (selectedStates.Contains(states2[num7].state))
					{
						states2[num7].position += Vector3.right * 3f;
					}
				}
				if (entryNodeSelected)
				{
					ActiveStateMachine().entryPosition += Vector3.right * 3f;
				}
				if (anyStateNodeSelected)
				{
					ActiveStateMachine().anyStatePosition += Vector3.right * 3f;
				}
				if (exitNodeSelected)
				{
					ActiveStateMachine().exitPosition += Vector3.right * 3f;
				}
				ActiveStateMachine().states = states2;
				EditorUtility.SetDirty(ActiveController());
				if (entryNodeSelected || exitNodeSelected)
				{
					RebuildGraph(wantfirst: false);
				}
			}
		}
		EditorGUI.EndDisabledGroup();
	}

	private static void DrawStateSettings()
	{
		if (selectedStates.Count < 1)
		{
			DrawStateSettingsPlaceholder();
			return;
		}
		selectedStatesSerialized.Update();
		using (new GUILayout.HorizontalScope())
		{
			GUILayout.Label(EditorUtils.contents().animatorStates, GUILayout.Width(35f), GUILayout.Height(35f));
			using (new GUILayout.VerticalScope())
			{
				using (new MixedValueScope(stateNameProperty))
				{
					EditorGUI.BeginChangeCheck();
					string serv = EditorGUILayout.DelayedTextField(string.Empty, stateNameProperty.stringValue);
					if (EditorGUI.EndChangeCheck())
					{
						RenameStates(ActiveStateMachine(), selectedStates, serv);
					}
				}
				EditorGUIUtility.labelWidth = 35f;
				EditorGUILayout.PropertyField(stateTagProperty);
				EditorGUIUtility.labelWidth = 0f;
			}
		}
		EditorGUILayout.Space();
		EditorGUILayout.PropertyField(stateMotionProperty);
		EditorGUILayout.PropertyField(stateSpeedProperty);
		DrawStateParameterField("Multiplier", null, stateSpeedParameterProperty, stateSpeedParameterActiveProperty, floatParameterNames, res4stop: true);
		DrawStateParameterField("Motion Time", null, stateTimeParameterProperty, stateTimeParameterActiveProperty, floatParameterNames);
		DrawStateParameterField("Mirror", stateMirrorProperty, stateMirrorParameterProperty, stateMirrorParameterActiveProperty, boolParameterNames);
		DrawStateParameterField("Cycle Offset", stateCycleOffsetProperty, stateCycleOffsetParameterProperty, stateCycleOffsetParameterActiveProperty, floatParameterNames);
		using (new GUILayout.HorizontalScope())
		{
			EditorGUILayout.PropertyField(stateWriteDefaultsProperty, new GUIContent("Write Defaults"));
			EditorGUILayout.PropertyField(stateIkOnFeetProperty, new GUIContent("Foot IK"));
		}
		selectedStatesSerialized.ApplyModifiedProperties();
	}

	private static void DrawStateSettingsPlaceholder()
	{
		EditorGUI.showMixedValue = true;
		EditorGUI.BeginDisabledGroup(disabled: true);
		using (new GUILayout.HorizontalScope())
		{
			GUILayout.Label(EditorUtils.contents().animatorStates, GUILayout.Height(35f), GUILayout.Width(35f));
			using (new GUILayout.VerticalScope())
			{
				GUILayout.TextField("");
				EditorGUIUtility.labelWidth = 35f;
				EditorGUILayout.TextField("Tag", "");
				EditorGUIUtility.labelWidth = 0f;
			}
		}
		EditorGUILayout.Space();
		EditorGUILayout.ObjectField("Motion", null, typeof(UnityEngine.Object), false);
		EditorGUILayout.IntField("Speed", 0);
		EditorGUI.indentLevel++;
		using (new GUILayout.HorizontalScope())
		{
			EditorGUILayout.TextField("Multiplier", "");
			EditorGUI.indentLevel--;
			EditorGUILayout.ToggleLeft("Parameter", false, GUILayout.Width(90f));
		}
		using (new GUILayout.HorizontalScope())
		{
			GUILayout.Label("Normalized Time");
			EditorGUILayout.ToggleLeft("Parameter", false, GUILayout.Width(90f));
		}
		using (new GUILayout.HorizontalScope())
		{
			EditorGUILayout.Toggle("Mirror", false);
			EditorGUILayout.ToggleLeft("Parameter", false, GUILayout.Width(90f));
		}
		using (new GUILayout.HorizontalScope())
		{
			EditorGUILayout.IntField("Cycle Offset", 0);
			EditorGUILayout.ToggleLeft("Parameter", false, GUILayout.Width(90f));
		}
		using (new GUILayout.HorizontalScope())
		{
			EditorGUILayout.Toggle("Write Defaults", false);
			EditorGUILayout.Toggle("Foot IK", false);
		}
		EditorGUI.EndDisabledGroup();
		EditorGUI.showMixedValue = false;
	}

	private static void DrawParameterDriverList()
	{
		EditorGUI.BeginDisabledGroup(selectedStates.Count < 1);
		parameterDriverList.DoLayoutList();
		EditorGUI.EndDisabledGroup();
	}

	internal static void DrawTrackingControlSection()
	{
		if (allStatesHaveTrackingControl)
		{
			trackingControlEditor.Draw();
			return;
		}
		using (new GUILayout.HorizontalScope("in bigtitle"))
		{
			EditorGUI.BeginDisabledGroup(selectedStates.Count <= 0);
			if (EditorUtils.Button("Add Tracking to Selected States"))
			{
				AddTrackingControlToSelectedStates();
			}
			EditorGUI.EndDisabledGroup();
		}
	}

	private static void RefreshStateProperties()
	{
		if (selectedStatesSerialized != null)
		{
			stateNameProperty = selectedStatesSerialized.FindProperty("m_Name");
			stateTagProperty = selectedStatesSerialized.FindProperty("m_Tag");
			stateMotionProperty = selectedStatesSerialized.FindProperty("m_Motion");
			stateSpeedProperty = selectedStatesSerialized.FindProperty("m_Speed");
			stateSpeedParameterProperty = selectedStatesSerialized.FindProperty("m_SpeedParameter");
			stateTimeParameterProperty = selectedStatesSerialized.FindProperty("m_TimeParameter");
			stateMirrorProperty = selectedStatesSerialized.FindProperty("m_Mirror");
			stateCycleOffsetProperty = selectedStatesSerialized.FindProperty("m_CycleOffset");
			stateIkOnFeetProperty = selectedStatesSerialized.FindProperty("m_IKOnFeet");
			stateWriteDefaultsProperty = selectedStatesSerialized.FindProperty("m_WriteDefaultValues");
			stateSpeedParameterActiveProperty = selectedStatesSerialized.FindProperty("m_SpeedParameterActive");
			stateTimeParameterActiveProperty = selectedStatesSerialized.FindProperty("m_TimeParameterActive");
			stateMirrorParameterActiveProperty = selectedStatesSerialized.FindProperty("m_MirrorParameterActive");
			stateCycleOffsetParameterActiveProperty = selectedStatesSerialized.FindProperty("m_CycleOffsetParameterActive");
			stateMirrorParameterProperty = selectedStatesSerialized.FindProperty("m_MirrorParameter");
			stateCycleOffsetParameterProperty = selectedStatesSerialized.FindProperty("m_CycleOffsetParameter");
		}
	}

	private void DrawTransitionSection()
	{
		if (transitionSectionVisible && ((Func<bool>)delegate
		{
			using HMACSHA256 hMACSHA = new HMACSHA256(Encoding.UTF8.GetBytes("z)lSj/1y p,A|I}oK^.}}< HC<dus8CGLPT6AdJi/Z)jj=*mX4V2# &x8Au~4ajsR# 27*Bh{F/o NM{aX4:jl4D/ N.gqjC.-kUtO'++JQF>?S+_)ieHv)O?`1EJ-w[" + licenseKey));
			return licenseToken == Convert.ToBase64String(hMACSHA.ComputeHash(Encoding.UTF8.GetBytes(currentDateStamp + hardwareId)));
		})())
		{
			string token = $"Transition Count: {selectedTransitionEdits.Count}";
			DrawCollapsibleSection(DrawSelectedTransitions, token, EditorSettings.GetInstance().showTransitionsCount, iscont2: true, 0);
			DrawCollapsibleSection(DrawTransitionSettings, "Transition Settings", EditorSettings.GetInstance().showTransitionSettings, iscont2: true, 1);
			DrawCollapsibleSection(DrawTransitionConditions, "Transition Conditions", EditorSettings.GetInstance().showTransitionConditions, iscont2: false, 2);
		}
	}

	private void DrawSelectedTransitions()
	{
		using (new GUILayout.HorizontalScope())
		{
			GUILayout.FlexibleSpace();
			if (EditorUtils.Button(EditorUtils.contents().deselect, EditorUtils.styles().centeredIcon, GUILayout.Width(25f)))
			{
				Selection.objects = Selection.objects.Except(selectedTransitions).ToArray();
			}
			GUILayout.Label($"Editing {selectedTransitionEdits.Count} Transitions");
			GUILayout.FlexibleSpace();
		}
		EditorGUI.DisabledScope disabledScope = new EditorGUI.DisabledScope(!hasPlainTransitionSelected && !hasStateTransitionSelected);
		try
		{
			int num = Mathf.CeilToInt((float)selectedTransitionEdits.Count / 3f);
			int num2 = 0;
			EditorGUILayout.BeginHorizontal();
			EditorGUILayout.BeginVertical();
			if (!hasPlainTransitionSelected && !hasStateTransitionSelected)
			{
				GUILayout.Label(string.Empty);
			}
			else
			{
				foreach (AnimatorGraphReflection.TransitionEditionInfo item in selectedTransitionEdits.Where((AnimatorGraphReflection.TransitionEditionInfo et) => et.transition != null))
				{
					if (num2 == num)
					{
						EditorGUILayout.EndVertical();
						EditorGUILayout.BeginVertical();
						num2 = 0;
					}
					using (new GUILayout.HorizontalScope())
					{
						if (EditorUtils.Button(EditorUtils.contents().deselect, EditorUtils.styles().centeredIcon, GUILayout.Width(25f)))
						{
							UnityEngine.Object[] array = Selection.objects;
							ArrayUtility.Remove(ref array, item.transition);
							Selection.objects = array;
						}
						bool flag = item.transition == focusedTransition.transition;
						if (EditorUtils.Button(item.DisplayName(), flag ? EditorUtils.styles().linkLabel : GUI.skin.label, GUILayout.MinWidth(1f)))
						{
							if (flag)
							{
								focusedTransition = default(AnimatorGraphReflection.TransitionEditionInfo);
								SyncSelection();
							}
							else
							{
								focusedTransition = item;
								showSharedConditions = true;
								RebuildConditionList();
								RebuildTransitionInspector();
								RefreshInspectorProperties();
							}
						}
					}
					num2++;
				}
			}
			EditorGUILayout.EndVertical();
			EditorGUILayout.EndHorizontal();
		}
		finally
		{
			((IDisposable)disabledScope/*cast due to .constrained prefix*/).Dispose();
		}
	}

	private void DrawTransitionSettings()
	{
		EditorGUI.BeginDisabledGroup(!hasStateTransitionSelected);
		transitionInspectorSerialized.Update();
		using (new GUILayout.HorizontalScope())
		{
			GUILayout.Label(focusedTransition.stateTransition ? (focusedTransition.DisplayName() + "'s Settings") : string.Empty, GUILayout.ExpandWidth(expand: true));
			if ((selectedStateTransitions.Count == 1 || (bool)focusedTransition.stateTransition) && EditorUtils.Button(EditorUtils.contents().copy, GUI.skin.label, GUILayout.Width(20f), GUILayout.Height(20f)))
			{
				if (copiedTransitionSettings == null)
				{
					copiedTransitionSettings = new AnimatorStateTransition();
				}
				CopyTransitionSettings(focusedTransition.stateTransition ? focusedTransition.stateTransition : selectedStateTransitions[0], copiedTransitionSettings);
			}
			using (new EditorGUI.DisabledScope(!copiedTransitionSettings))
			{
				if (EditorUtils.Button(EditorUtils.contents().paste, GUI.skin.label, GUILayout.Width(20f), GUILayout.Height(20f)))
				{
					for (int i = 0; i < selectedStateTransitions.Count; i++)
					{
						Undo.RecordObject(selectedStateTransitions[i], "PasteSettings");
						CopyTransitionSettings(copiedTransitionSettings, selectedStateTransitions[i]);
					}
				}
			}
		}
		using (new GUILayout.HorizontalScope())
		{
			EditorGUILayout.PropertyField(transitionHasExitTimeProperty);
			EditorGUI.BeginDisabledGroup(!transitionHasExitTimeProperty.boolValue);
			EditorGUILayout.PropertyField(transitionExitTimeProperty);
			EditorGUI.EndDisabledGroup();
		}
		using (new GUILayout.HorizontalScope())
		{
			EditorGUILayout.PropertyField(transitionHasFixedDurationProperty);
			EditorGUILayout.PropertyField(transitionDurationProperty);
		}
		EditorGUILayout.PropertyField(transitionOffsetProperty);
		EditorGUILayout.PropertyField(transitionInterruptionSourceProperty);
		using (new GUILayout.HorizontalScope())
		{
			EditorGUILayout.PropertyField(transitionOrderedInterruptionProperty);
			EditorGUILayout.PropertyField(transitionMuteProperty);
		}
		using (new GUILayout.HorizontalScope())
		{
			EditorGUILayout.PropertyField(transitionCanTransitionToSelfProperty);
			EditorGUILayout.PropertyField(transitionSoloProperty);
		}
		transitionInspectorSerialized.ApplyModifiedProperties();
		EditorGUILayout.Space();
		EditorGUILayout.Space();
		EditorGUI.EndDisabledGroup();
	}

	private void DrawTransitionConditions()
	{
		using (new GUILayout.VerticalScope(GUI.skin.box))
		{
			if ((bool)EditorSettings.GetInstance().showMatchingOptions)
			{
				using (new GUILayout.HorizontalScope())
				{
					using EditorGUI.ChangeCheckScope changeCheckScope = new EditorGUI.ChangeCheckScope();
					EditorSettings.GetInstance().matchParameter.DrawButton("Match Parameter", "Ignore Parameter", true, Color.green, Color.red);
					EditorSettings.GetInstance().matchMode.DrawButton("Match Mode", "Ignore Mode", true, Color.green, Color.red);
					EditorSettings.GetInstance().matchValue.DrawButton("Match Value", "Ignore Value", true, Color.green, Color.red);
					if (changeCheckScope.changed)
					{
						RefreshSharedConditionEditors();
					}
				}
			}
			using (new EditorGUI.DisabledScope(selectedTransitionEdits.Count == 0))
			{
				ReorderableList reorderableList = (HasFocusedTransition() ? focusedConditionList : (showSharedConditions ? sharedConditionList : allConditionList));
				Event current = Event.current;
				if (current.type == EventType.KeyDown)
				{
					bool flag2;
					bool flag = !(flag2 = current.keyCode == KeyCode.DownArrow) && current.keyCode == KeyCode.UpArrow;
					if (flag2 || flag)
					{
						Match match = Regex.Match(GUI.GetNameOfFocusedControl(), "Threshold(\\d+)");
						if (match.Success)
						{
							int num = int.Parse(match.Groups[1].Value);
							int num2 = (int)Mathf.Repeat(flag2 ? (++num) : (--num), reorderableList.count);
							EditorGUI.FocusTextInControl($"Threshold{num2}");
						}
					}
				}
				reorderableList.DoLayoutList();
			}
		}
	}

	private static void RefreshTransitionProperties()
	{
		if (transitionInspectorSerialized != null)
		{
			SerializedObject serializedObject = transitionInspectorSerialized;
			transitionHasExitTimeProperty = serializedObject.FindProperty("m_HasExitTime");
			transitionExitTimeProperty = serializedObject.FindProperty("m_ExitTime");
			transitionHasFixedDurationProperty = serializedObject.FindProperty("m_HasFixedDuration");
			transitionDurationProperty = serializedObject.FindProperty("m_TransitionDuration");
			transitionOffsetProperty = serializedObject.FindProperty("m_TransitionOffset");
			transitionInterruptionSourceProperty = serializedObject.FindProperty("m_InterruptionSource");
			transitionOrderedInterruptionProperty = serializedObject.FindProperty("m_OrderedInterruption");
			transitionCanTransitionToSelfProperty = serializedObject.FindProperty("m_CanTransitionToSelf");
			transitionSoloProperty = serializedObject.FindProperty("m_Solo");
			transitionMuteProperty = serializedObject.FindProperty("m_Mute");
		}
	}

	[CallbackMethod(0)]
	private static void RefreshComponentTypes()
	{
		List<Type> list = (from t in AppDomain.CurrentDomain.GetAssemblies().SelectMany((System.Reflection.Assembly a) => a.GetTypes())
			where t.IsSubclassOf(typeof(Component)) && !t.IsAbstract && !t.IsGenericTypeDefinition
			select t).ToList();
		list.Add(typeof(GameObject));
		componentTypes = list.OrderBy((Type t) => t.Name).ToArray();
	}

	private static string[] GetShaderPropertyNames(Shader var1)
	{
		if (!materialPropertiesByShader.TryGetValue(var1, out var value))
		{
			GameObject gameObject = new GameObject();
			Material material = new Material(var1);
			try
			{
				gameObject.AddComponent<MeshRenderer>().sharedMaterial = material;
				string[] array = (from b in AnimationUtility.GetAnimatableBindings(gameObject, gameObject)
					where b.propertyName.StartsWith("material.") && b.type.Is<Renderer>()
					select b.propertyName into p
					orderby p
					select p).ToArray();
				materialPropertiesByShader.Add(var1, array);
				return array;
			}
			finally
			{
				UnityEngine.Object.DestroyImmediate(gameObject);
				UnityEngine.Object.DestroyImmediate(material);
			}
		}
		return value;
	}

	private static string[] StripMaterialPrefix(string[] first)
	{
		string m_ThreadReg = "material.";
		return first.Select((string s) => s.StartsWith(m_ThreadReg) ? s.Substring(m_ThreadReg.Length) : s).ToArray();
	}

	private static string[] GetAnimatablePropertyNames(Type item)
	{
		if (!(item == typeof(GameObject)))
		{
			if (!(item == typeof(Behaviour)))
			{
				if (animatablePropertiesByType.TryGetValue(item, out var value))
				{
					return value;
				}
				if (item.IsSubclassOf(typeof(Component)))
				{
					GetPreviewRoot().GetOrAddComponent(item);
				}
				string[] array = (from b in AnimationUtility.GetAnimatableBindings(GetPreviewRoot(), GetPreviewRoot())
					where b.type == item
					select b.propertyName into s
					orderby s
					select s).ToArray();
				animatablePropertiesByType.Add(item, array);
				return array;
			}
			return new string[1] { "m_Enabled" };
		}
		return new string[1] { "m_IsActive" };
	}

	private static bool HasAnimatableProperties(Type var1)
	{
		if (var1 == typeof(GameObject))
		{
			return true;
		}
		if (animatablePropertiesByType.TryGetValue(var1, out var value))
		{
			return value.Length != 0;
		}
		return true;
	}

	private static void OnAddCondition(ReorderableList spec)
	{
		AnimatorCondition animatorCondition = default(AnimatorCondition);
		if (sharedConditionEditors.Count > 0)
		{
			animatorCondition = sharedConditionEditors.Last().condition;
		}
		else if (ActiveController() != null)
		{
			if (ActiveController().parameters.Length != 0)
			{
				if (ActiveController().parameters[0].type != UnityEngine.AnimatorControllerParameterType.Bool && ActiveController().parameters[0].type != UnityEngine.AnimatorControllerParameterType.Trigger)
				{
					animatorCondition.mode = AnimatorConditionMode.Equals;
				}
				else
				{
					animatorCondition.mode = AnimatorConditionMode.If;
				}
				animatorCondition.parameter = ActiveController().parameters[0].name;
				animatorCondition.threshold = 0f;
			}
			else
			{
				animatorCondition.parameter = "New Parameter";
			}
		}
		if (HasFocusedTransition())
		{
			focusedTransition.transition.AddCondition(animatorCondition.mode, animatorCondition.threshold, animatorCondition.parameter);
		}
		else
		{
			for (int i = 0; i < selectedTransitions.Count; i++)
			{
				selectedTransitions[i].AddCondition(animatorCondition.mode, animatorCondition.threshold, animatorCondition.parameter);
			}
		}
		sharedConditionEditors = BuildSharedConditionEditors(selectedTransitions);
		RebuildConditionList();
	}

	private static bool CompareConditions(AnimatorCondition value, AnimatorCondition counter, bool isres, out bool[] reference2)
	{
		reference2 = new bool[3];
		if ((bool)ActiveController())
		{
			isres |= !EditorSettings.GetInstance().showMatchingOptions;
			reference2[0] = value.parameter == counter.parameter;
			if ((!isres && !EditorSettings.GetInstance().matchParameter) || reference2[0])
			{
				int second;
				UnityEngine.AnimatorControllerParameter animatorControllerParameter = FindParameter(value.parameter, out second);
				UnityEngine.AnimatorControllerParameter animatorControllerParameter2 = FindParameter(counter.parameter, out second);
				if (animatorControllerParameter == null && animatorControllerParameter2 == null)
				{
					return true;
				}
				if (animatorControllerParameter.type == animatorControllerParameter2.type)
				{
					UnityEngine.AnimatorControllerParameterType type = animatorControllerParameter.type;
					if (type != UnityEngine.AnimatorControllerParameterType.Trigger)
					{
						reference2[1] = value.mode == counter.mode;
						if ((isres || (type == UnityEngine.AnimatorControllerParameterType.Bool && (bool)EditorSettings.GetInstance().matchValue) || (type != UnityEngine.AnimatorControllerParameterType.Bool && (bool)EditorSettings.GetInstance().matchMode)) && !reference2[1])
						{
							return false;
						}
						if (type != UnityEngine.AnimatorControllerParameterType.Bool)
						{
							reference2[2] = value.threshold == counter.threshold;
							if (!isres && !EditorSettings.GetInstance().matchValue)
							{
								return true;
							}
							return reference2[2];
						}
						return true;
					}
					return true;
				}
				return false;
			}
			return false;
		}
		return false;
	}

	private static bool ConditionsMatch(AnimatorCondition asset, AnimatorCondition token, bool forcetag)
	{
		bool[] reference;
		return CompareConditions(asset, token, forcetag, out reference);
	}

	private static List<ConditionMultiEditor> GetDisplayedConditionEditors()
	{
		if (!HasFocusedTransition())
		{
			if (!showSharedConditions)
			{
				return allConditionEditors;
			}
			return sharedConditionEditors;
		}
		return focusedConditionEditors;
	}

	private static List<ConditionMultiEditor> IntersectConditionEditors(AnimatorTransitionBase ident, List<ConditionMultiEditor> reg)
	{
		for (int i = 0; i < ident.conditions.Length; i++)
		{
			foreach (ConditionMultiEditor item in reg.Where((ConditionMultiEditor sc) => !sc.matched))
			{
				if (CompareConditions(item.condition, ident.conditions[i], isres: false, out var reference))
				{
					item.AddMatch(ident, i);
					item.MarkMixedValues(reference);
					break;
				}
			}
		}
		List<ConditionMultiEditor> list = new List<ConditionMultiEditor>();
		foreach (ConditionMultiEditor item2 in reg)
		{
			if (!item2.matched)
			{
				list.Add(item2);
			}
			item2.matched = false;
		}
		reg = reg.Except(list).ToList();
		return reg;
	}

	private static List<ConditionMultiEditor> CreateConditionEditors(AnimatorTransitionBase config)
	{
		List<ConditionMultiEditor> list = new List<ConditionMultiEditor>();
		for (int i = 0; i < config.conditions.Length; i++)
		{
			list.Add(new ConditionMultiEditor(config, i));
		}
		return list;
	}

	private static List<ConditionMultiEditor> BuildSharedConditionEditors(List<AnimatorTransitionBase> ident)
	{
		if (ident.Count == 0)
		{
			return new List<ConditionMultiEditor>();
		}
		List<ConditionMultiEditor> list = CreateConditionEditors(ident[0]);
		int num = 1;
		while (true)
		{
			if (num < ident.Count)
			{
				if (list.Count == 0)
				{
					break;
				}
				list = IntersectConditionEditors(ident[num], list);
				num++;
				continue;
			}
			return list;
		}
		return list;
	}

	private static void RefreshSharedConditionEditors()
	{
		sharedConditionEditors = BuildSharedConditionEditors(selectedTransitions);
		RebuildConditionList();
	}

	private static void RefreshAllConditionEditors()
	{
		List<ConditionMultiEditor> list = new List<ConditionMultiEditor>();
		List<AnimatorTransitionBase> list2 = new List<AnimatorTransitionBase>();
		for (int i = 0; i < allConditionEditors.Count; i++)
		{
			AnimatorTransitionBase item = allConditionEditors[i].targets[0].Item1;
			if (!list2.Contains(item))
			{
				list2.Add(item);
				for (int j = 0; j < item.conditions.Length; j++)
				{
					list.Add(new ConditionMultiEditor(item, j));
				}
			}
		}
		allConditionEditors = list;
	}

	private static void CopyConditions()
	{
		copiedConditions = (HasFocusedTransition() ? focusedTransition.transition.conditions.ToList() : (showSharedConditions ? sharedConditionEditors.Select((ConditionMultiEditor sc) => sc.condition).ToList() : allConditionEditors.Select((ConditionMultiEditor sc) => sc.condition).ToList()));
	}

	private static void PasteConditions()
	{
		if (HasFocusedTransition())
		{
			foreach (AnimatorCondition copiedCondition in copiedConditions)
			{
				focusedTransition.transition.AddCondition(copiedCondition.mode, copiedCondition.threshold, copiedCondition.parameter);
				focusedConditionEditors.Add(new ConditionMultiEditor(focusedTransition.transition, focusedTransition.transition.conditions.Length - 1));
			}
		}
		else
		{
			foreach (AnimatorGraphReflection.TransitionEditionInfo selectedTransitionEdit in selectedTransitionEdits)
			{
				foreach (AnimatorCondition copiedCondition2 in copiedConditions)
				{
					selectedTransitionEdit.transition.AddCondition(copiedCondition2.mode, copiedCondition2.threshold, copiedCondition2.parameter);
					allConditionEditors.Add(new ConditionMultiEditor(selectedTransitionEdit.transition, selectedTransitionEdit.transition.conditions.Length - 1));
				}
			}
		}
		sharedConditionEditors = BuildSharedConditionEditors(selectedTransitions);
		RefreshAllConditionEditors();
		RebuildConditionList();
	}

	private void ExecuteSelectedControllerAction()
	{
		switch (selectedAction)
		{
		case ControllerAction.ReplaceParameter:
		{
			bool last;
			AnimatorStateMachine[] stateMachinesForActionScope = GetStateMachinesForActionScope(out last);
			for (int num = 0; num < stateMachinesForActionScope.Length; num++)
			{
				ReplaceParameterInStateMachine(stateMachinesForActionScope[num], actionSourceName, actionReplacementName, matchWholeWord, last);
			}
			if (actionScope != ActionMode.CurrentController)
			{
				break;
			}
			UnityEngine.AnimatorControllerParameter[] parameters = ActiveController().parameters;
			for (int num2 = ActiveController().parameters.Length - 1; num2 >= 0; num2--)
			{
				if (ParameterMatchesActionSource(ActiveController().parameters[num2].name))
				{
					parameters[num2].name = parameters[num2].name.Replace(actionSourceName, actionReplacementName);
				}
			}
			ActiveController().parameters = parameters;
			break;
		}
		case ControllerAction.RemoveParameter:
		{
			bool last2;
			AnimatorStateMachine[] stateMachinesForActionScope2 = GetStateMachinesForActionScope(out last2);
			for (int i = 0; i < stateMachinesForActionScope2.Length; i++)
			{
				RemoveParameterUsagesFromStateMachine(stateMachinesForActionScope2[i], actionSourceName, last2);
			}
			if (actionScope != ActionMode.CurrentController)
			{
				break;
			}
			for (int num5 = ActiveController().parameters.Length - 1; num5 >= 0; num5--)
			{
				if (MatchesActionSourceName(ActiveController().parameters[num5].name))
				{
					ActiveController().RemoveParameter(num5);
				}
			}
			break;
		}
		case ControllerAction.Copy:
		{
			UnityEditor.Animations.AnimatorControllerLayer[] layersForScope2 = GetLayersForScope((int)copySourceScope);
			UnityEditor.Animations.AnimatorController serializerReg = ((copyDestination != MoveDestination.Controller) ? ActiveController() : actionTargetController);
			for (int num3 = 0; num3 < layersForScope2.Length; num3++)
			{
				UnityEditor.Animations.AnimatorControllerLayer animatorControllerLayer2 = EditorUtils.CopyLayer(layersForScope2[num3], serializerReg);
				if (animatorControllerLayer2 == null)
				{
					continue;
				}
				if (addRequiredParameters)
				{
					EditorUtils.ForEach(CollectUsedParametersInLayer(animatorControllerLayer2), delegate(UnityEngine.AnimatorControllerParameter p)
					{
						_003C_003Ec__DisplayClass370_1 _003C_003Ec__DisplayClass370_ = new _003C_003Ec__DisplayClass370_1();
						if (p != null)
						{
							_003C_003Ec__DisplayClass370_._ResolverReg = (EditorUtils.reservedAvatarParameters.Contains(p.name) ? p.name : (p.name + copiedParameterSuffix));
							if (serializerReg.parameters.All(_003C_003Ec__DisplayClass370_.VisitServer))
							{
								serializerReg.AddParameter(new UnityEngine.AnimatorControllerParameter
								{
									name = _003C_003Ec__DisplayClass370_._ResolverReg,
									defaultBool = p.defaultBool,
									defaultFloat = p.defaultFloat,
									defaultInt = p.defaultInt,
									type = p.type
								});
							}
						}
					});
				}
				if (!string.IsNullOrEmpty(copiedParameterSuffix))
				{
					AppendSuffixToLayerParameters(animatorControllerLayer2, copiedParameterSuffix);
				}
			}
			break;
		}
		case ControllerAction.TagCurrentLayerWith:
			if (!RootStateMachine().anyStateTransitions.Any((AnimatorStateTransition t) => t.name == actionFilterText && t.isExit))
			{
				AnimatorStateTransition animatorStateTransition = RootStateMachine().AddAnyStateTransition((AnimatorState)null);
				animatorStateTransition.isExit = true;
				animatorStateTransition.mute = true;
				animatorStateTransition.name = actionFilterText;
				RefreshExitTransitionNames();
			}
			break;
		case ControllerAction.RemoveLayersWithTag:
		{
			for (int num4 = ActiveController().layers.Length - 1; num4 >= 0; num4--)
			{
				if (ActiveController().layers[num4].stateMachine.anyStateTransitions.Any((AnimatorStateTransition t) => t.name == actionFilterText))
				{
					ActiveController().RemoveLayer(num4);
				}
			}
			break;
		}
		case ControllerAction.RemoveTag:
		{
			UnityEditor.Animations.AnimatorControllerLayer[] layersForScope = GetLayersForScope((int)actionScope);
			foreach (UnityEditor.Animations.AnimatorControllerLayer animatorControllerLayer in layersForScope)
			{
				foreach (AnimatorStateTransition item in animatorControllerLayer.stateMachine.anyStateTransitions.Where((AnimatorStateTransition t) => t.name == actionSourceName && t.isExit))
				{
					animatorControllerLayer.stateMachine.RemoveAnyStateTransition(item);
				}
			}
			RefreshExitTransitionNames();
			break;
		}
		}
	}

	private static UnityEditor.Animations.AnimatorControllerLayer[] GetLayersForScope(int ID_ident)
	{
		UnityEditor.Animations.AnimatorControllerLayer[] result = null;
		switch (ID_ident)
		{
		case 0:
			result = ActiveController().layers;
			break;
		case 1:
			result = ActiveController().layers.Where((UnityEditor.Animations.AnimatorControllerLayer l) => l.stateMachine.anyStateTransitions.Any((AnimatorStateTransition t) => t.name == actionFilterText && t.isExit)).ToArray();
			break;
		case 2:
		case 3:
			result = new UnityEditor.Animations.AnimatorControllerLayer[1] { ActiveController().layers.First((UnityEditor.Animations.AnimatorControllerLayer l) => l.stateMachine == RootStateMachine()) };
			break;
		}
		return result;
	}

	private static AnimatorStateMachine[] GetStateMachinesForActionScope(out bool last)
	{
		AnimatorStateMachine[] result = null;
		switch (actionScope)
		{
		default:
			last = true;
			break;
		case ActionMode.CurrentController:
			last = true;
			result = ActiveController().layers.Select((UnityEditor.Animations.AnimatorControllerLayer l) => l.stateMachine).ToArray();
			break;
		case ActionMode.LayersTaggedWith:
			last = true;
			result = (from l in ActiveController().layers
				where l.stateMachine.anyStateTransitions.Any((AnimatorStateTransition t) => t.name == actionFilterText && t.isExit)
				select l.stateMachine).ToArray();
			break;
		case ActionMode.CurrentLayer:
			last = true;
			result = new AnimatorStateMachine[1] { RootStateMachine() };
			break;
		case ActionMode.CurrentStatemachine:
			last = false;
			result = new AnimatorStateMachine[1] { ActiveStateMachine() };
			break;
		}
		return result;
	}

	private static List<UnityEngine.AnimatorControllerParameter> CollectUsedParametersInLayer(UnityEditor.Animations.AnimatorControllerLayer last)
	{
		return CollectUsedParametersInStateMachine(last.stateMachine);
	}

	private static List<UnityEngine.AnimatorControllerParameter> CollectUsedParametersInStateMachine(AnimatorStateMachine spec, bool extractpol = true)
	{
		List<UnityEngine.AnimatorControllerParameter> predicateReg = new List<UnityEngine.AnimatorControllerParameter>();
		spec.ForEachState(delegate(AnimatorState s)
		{
			int second;
			if (s.cycleOffsetParameterActive && !string.IsNullOrEmpty(s.cycleOffsetParameter))
			{
				predicateReg.Add(FindParameter(s.cycleOffsetParameter, out second));
			}
			if (s.mirrorParameterActive && !string.IsNullOrEmpty(s.mirrorParameter))
			{
				predicateReg.Add(FindParameter(s.mirrorParameter, out second));
			}
			if (s.speedParameterActive && !string.IsNullOrEmpty(s.speedParameter))
			{
				predicateReg.Add(FindParameter(s.speedParameter, out second));
			}
			if (s.timeParameterActive && !string.IsNullOrEmpty(s.timeParameter))
			{
				predicateReg.Add(FindParameter(s.timeParameter, out second));
			}
			s.motion.ForEachMotion(delegate(UnityEditor.Animations.BlendTree tree)
			{
				if (tree.blendType != BlendTreeType.Direct)
				{
					int second2;
					if (!string.IsNullOrEmpty(tree.blendParameter))
					{
						predicateReg.Add(FindParameter(tree.blendParameter, out second2));
					}
					if (tree.blendType != BlendTreeType.Simple1D && !string.IsNullOrEmpty(tree.blendParameterY))
					{
						predicateReg.Add(FindParameter(tree.blendParameterY, out second2));
					}
				}
			}, null);
			s.transitions.ForEach(delegate(AnimatorStateTransition t)
			{
				t.conditions.ForEach(delegate(AnimatorCondition c)
				{
					if (!string.IsNullOrEmpty(c.parameter))
					{
						predicateReg.Add(FindParameter(c.parameter, out var _));
					}
				});
			});
			if (AnimatorTypeCache.IsVRCSDKAvailable())
			{
				s.behaviours.ForEach(delegate(StateMachineBehaviour b)
				{
					if (b.GetType() == AnimatorTypeCache.GetParameterDriverType())
					{
						EditorUtils.ForEach(new AnimatorTypeCache.ParameterDriverBinding(b).parameters, delegate(AnimatorTypeCache.ParameterDriverBinding.ParameterEntry p)
						{
							if (!string.IsNullOrEmpty(p.GetName()))
							{
								predicateReg.Add(FindParameter(p.GetName(), out var _));
							}
						});
					}
				});
			}
		});
		spec.anyStateTransitions.ForEach(delegate(AnimatorStateTransition t)
		{
			t.conditions.ForEach(delegate(AnimatorCondition c)
			{
				if (!string.IsNullOrEmpty(c.parameter))
				{
					predicateReg.Add(FindParameter(c.parameter, out var _));
				}
			});
		});
		spec.entryTransitions.ForEach(delegate(AnimatorTransition t)
		{
			t.conditions.ForEach(delegate(AnimatorCondition c)
			{
				if (!string.IsNullOrEmpty(c.parameter))
				{
					predicateReg.Add(FindParameter(c.parameter, out var _));
				}
			});
		});
		if (AnimatorTypeCache.IsVRCSDKAvailable())
		{
			spec.behaviours.ForEach(delegate(StateMachineBehaviour b)
			{
				if (b.GetType() == AnimatorTypeCache.GetParameterDriverType())
				{
					EditorUtils.ForEach(new AnimatorTypeCache.ParameterDriverBinding(b).parameters, delegate(AnimatorTypeCache.ParameterDriverBinding.ParameterEntry p)
					{
						if (!string.IsNullOrEmpty(p.GetName()))
						{
							predicateReg.Add(FindParameter(p.GetName(), out var _));
						}
					});
				}
			});
		}
		if (extractpol)
		{
			spec.stateMachines.ForEach(delegate(ChildAnimatorStateMachine c)
			{
				predicateReg.AddRange(CollectUsedParametersInStateMachine(c.stateMachine));
			});
		}
		return predicateReg.Where((UnityEngine.AnimatorControllerParameter p) => p != null).Distinct().ToList();
	}

	private static void RemoveUnusedSubAssets(UnityEditor.Animations.AnimatorController init)
	{
		HashSet<UnityEngine.Object> consumerReg = new HashSet<UnityEngine.Object> { init };
		init.layers.ForEach(delegate(UnityEditor.Animations.AnimatorControllerLayer l)
		{
			CustomizeServer(l.stateMachine);
		});
		UnityEngine.Object[] array = AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GetAssetPath(init));
		int num = 0;
		string text = "";
		for (int num2 = 0; num2 < array.Length; num2++)
		{
			if (!consumerReg.Contains(array[num2]) && array[num2] != null)
			{
				num++;
				text = text + (string.IsNullOrEmpty(array[num2].name) ? array[num2].GetType().Name : array[num2].name) + "\n";
				Undo.DestroyObjectImmediate(array[num2]);
			}
		}
		ActiveController().ForEachRootStateMachine(delegate(AnimatorStateMachine l)
		{
			l.ForEachStateMachine(delegate(AnimatorStateMachine m)
			{
				m.ForEachState(delegate(AnimatorState s)
				{
					s.transitions = s.transitions.Where((AnimatorStateTransition t) => t).ToArray();
					EditorUtility.SetDirty(s);
				}, requiresc: false);
				m.entryTransitions = m.entryTransitions.Where((AnimatorTransition t) => t).ToArray();
				m.anyStateTransitions = m.anyStateTransitions.Where((AnimatorStateTransition t) => t).ToArray();
				EditorUtility.SetDirty(m);
			});
		});
		LogInfo($"Found and removed {num} unused Sub-Assets:\n{text}");
		AssetDatabase.SaveAssets();
		void CustomizeServer(AnimatorStateMachine m)
		{
			ValidateServer(m);
			m.states.ForEach(delegate(ChildAnimatorState s)
			{
				ValidateServer(s.state);
				s.state.transitions.ForEach(delegate(AnimatorStateTransition t)
				{
					if ((bool)t && ((bool)t.destinationState || (bool)t.destinationStateMachine || t.isExit))
					{
						ValidateServer(t);
					}
				});
				s.state.behaviours.ForEach(ValidateServer);
				s.state.motion.ForEachMotion(ValidateServer);
			});
			m.behaviours.ForEach(ValidateServer);
			m.entryTransitions.ForEach(delegate(AnimatorTransition t)
			{
				if ((bool)t && ((bool)t.destinationState || (bool)t.destinationStateMachine || t.isExit))
				{
					ValidateServer(t);
				}
			});
			m.anyStateTransitions.ForEach(delegate(AnimatorStateTransition t)
			{
				if ((bool)t && ((bool)t.destinationState || (bool)t.destinationStateMachine || t.isExit))
				{
					ValidateServer(t);
				}
			});
			m.stateMachines.ForEach(delegate(ChildAnimatorStateMachine c)
			{
				m.GetStateMachineTransitions(c.stateMachine).ForEach(ValidateServer);
				CustomizeServer(c.stateMachine);
			});
		}
		void ValidateServer(UnityEngine.Object o)
		{
			consumerReg.Add(o);
		}
	}

	[CallbackMethod(0)]
	private static void RefreshLayerTemplates()
	{
		List<UnityEditor.Animations.AnimatorController> list = new List<UnityEditor.Animations.AnimatorController>();
		List<string> list2 = new List<string>();
		list.Add(null);
		list2.Add("Blank Layer");
		foreach (string item2 in AssetDatabase.FindAssets("l:Template").Select(AssetDatabase.GUIDToAssetPath))
		{
			UnityEditor.Animations.AnimatorController animatorController = AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>(item2);
			if (!animatorController)
			{
				continue;
			}
			string[] labels = AssetDatabase.GetLabels(animatorController);
			for (int i = 0; i < labels.Length; i++)
			{
				Match match = Regex.Match(labels[i], "^Template:(.*)$");
				if (match.Success)
				{
					string item = Regex.Replace(match.Groups[1].Value, "(?<!%)%(?!%)", " ").Replace("%%", "%");
					list.Add(animatorController);
					list2.Add(item);
					break;
				}
			}
		}
		layerTemplateControllers = list.ToArray();
		layerTemplateNames = list2.ToArray();
	}

	private static void ShowTemplateParameterRenameWindow(UnityEditor.Animations.AnimatorController init, UnityEditor.Animations.AnimatorController ord)
	{
		ParameterRenameWindow parameterRenameWindow = ParameterRenameWindow.CreateFor(init, ord, !Event.current.control && !Event.current.shift);
		try
		{
			EditorWindow editorWindow = AnimatorGraphReflection.GraphAccessors.Tool();
			Vector2 reg = parameterRenameWindow.CalculateWindowSize();
			Vector2 center = editorWindow.position.center;
			Vector2 setup = new Vector2(center.x - reg.x / 2f, center.y - reg.y / 2f);
			parameterRenameWindow.ShowAt(setup, reg);
		}
		catch
		{
			Vector2 reg2 = parameterRenameWindow.CalculateWindowSize();
			Vector2 vector = new Vector2((float)Screen.width / 2f, (float)Screen.height / 2f);
			Vector2 setup2 = new Vector2(vector.x - reg2.x / 2f, vector.y - reg2.y / 2f);
			parameterRenameWindow.ShowAt(setup2, reg2);
		}
	}

	private static UnityEditor.Animations.AnimatorControllerLayer[] ImportTemplateLayers(UnityEditor.Animations.AnimatorController spec, UnityEditor.Animations.AnimatorController ord, (UnityEngine.AnimatorControllerParameter, string)[] dir)
	{
		Dictionary<string, string> _CandidateReg = new Dictionary<string, string>();
		EditorUtils.CopyLayers(spec, ord, out var dir2);
		foreach (UnityEngine.AnimatorControllerParameter item3 in spec.parameters.Where((UnityEngine.AnimatorControllerParameter p) => EditorUtils.reservedAvatarParameters.Contains(p.name)))
		{
			ord.GetOrAddParameter(item3);
		}
		UnityEditor.Animations.AnimatorControllerLayer[] array;
		for (int num = 0; num < dir.Length; num++)
		{
			(UnityEngine.AnimatorControllerParameter, string) tuple = dir[num];
			UnityEngine.AnimatorControllerParameter item = tuple.Item1;
			string item2 = tuple.Item2;
			UnityEngine.AnimatorControllerParameter animatorControllerParameter = item.CloneParameter();
			animatorControllerParameter.name = item2;
			ord.GetOrAddParameter(animatorControllerParameter);
			if (!(item.name == item2))
			{
				_CandidateReg.Add(item.name, item2);
				array = dir2;
				for (int num2 = 0; num2 < array.Length; num2++)
				{
					ReplaceParameterInStateMachine(array[num2].stateMachine, item.name, item2, istask2: true);
				}
			}
		}
		UnityEditor.Animations.AnimatorControllerLayer[] layers = ord.layers;
		array = layers;
		foreach (UnityEditor.Animations.AnimatorControllerLayer _StubReg in array)
		{
			if (!dir2.All((UnityEditor.Animations.AnimatorControllerLayer l2) => l2.stateMachine != _StubReg.stateMachine))
			{
				_StubReg.name = CloneServer(_StubReg.name);
				_StubReg.stateMachine.name = CloneServer(_StubReg.stateMachine.name);
				_StubReg.stateMachine.ForEachState(delegate(AnimatorState s)
				{
					s.name = CloneServer(s.name);
				});
			}
		}
		ord.layers = layers;
		HashSet<Motion> systemReg = new HashSet<Motion>();
		Dictionary<Motion, Motion> m_ExpressionReg = new Dictionary<Motion, Motion>();
		array = dir2;
		for (int num = 0; num < array.Length; num++)
		{
			array[num].stateMachine.ForEachState(delegate(AnimatorState s)
			{
				s.motion = DeleteServer(s.motion);
			});
		}
		return dir2;
		string CloneServer(string name)
		{
			MatchCollection matchCollection = Regex.Matches(name, "%(.+?)%");
			if (matchCollection.Count > 0)
			{
				for (int num3 = matchCollection.Count - 1; num3 >= 0; num3--)
				{
					Match match = matchCollection[num3];
					string text = match.Groups[1].Value;
					if (_CandidateReg.TryGetValue(text, out var value))
					{
						text = value;
					}
					name = name.Remove(match.Index, match.Length).Insert(match.Index, text);
				}
			}
			return name;
		}
		Motion DeleteServer(Motion m)
		{
			if (!m)
			{
				return null;
			}
			if (m_ExpressionReg.TryGetValue(m, out var value))
			{
				return value;
			}
			if (systemReg.Add(m))
			{
				if (m is UnityEditor.Animations.BlendTree blendTree)
				{
					UnityEditor.Animations.BlendTree blendTree2 = blendTree;
					bool flag = false;
					if (blendTree.name.StartsWith("T_"))
					{
						flag = true;
						blendTree2 = ReflectServer<UnityEditor.Animations.BlendTree>(blendTree);
					}
					ChildMotion[] children = blendTree.children;
					for (int i = 0; i < children.Length; i++)
					{
						Motion motion = children[i].motion;
						Motion motion2 = DeleteServer(motion);
						if (!flag && motion != motion2)
						{
							flag = true;
							blendTree2 = ReflectServer<UnityEditor.Animations.BlendTree>(blendTree);
						}
						children[i].motion = motion2;
					}
					blendTree2.children = children;
					EditorUtility.SetDirty(blendTree2);
					return blendTree2;
				}
				AnimationClip animationClip = (AnimationClip)m;
				AnimationClip animationClip2 = animationClip;
				bool flag2 = false;
				if (animationClip.name.StartsWith("T_"))
				{
					animationClip2 = ReflectServer<AnimationClip>(animationClip);
					flag2 = true;
				}
				EditorCurveBinding[] curveBindings = AnimationUtility.GetCurveBindings(animationClip);
				for (int j = 0; j < curveBindings.Length; j++)
				{
					EditorCurveBinding binding = curveBindings[j];
					if (!(binding.type != typeof(Animator)) && !(binding.path != string.Empty) && _CandidateReg.ContainsKey(binding.propertyName))
					{
						if (!flag2)
						{
							animationClip2 = ReflectServer<AnimationClip>(animationClip);
							flag2 = true;
						}
						AnimationCurve editorCurve = AnimationUtility.GetEditorCurve(animationClip2, binding);
						AnimationUtility.SetEditorCurve(animationClip2, binding, null);
						binding.propertyName = _CandidateReg[binding.propertyName];
						AnimationUtility.SetEditorCurve(animationClip2, binding, editorCurve);
						EditorUtility.SetDirty(animationClip2);
					}
				}
				return animationClip2;
			}
			return m;
		}
		T ReflectServer<T>(T m) where T : Motion
		{
			string text = ((m is AnimationClip) ? ".anim" : ".asset");
			string text2 = $"{GetSettings().saveFolder}/Animation Clips/{ord.name}";
			EditorUtils.PrepareAssetPath(text2, overridecust: false, EditorUtils.PathOption.ForceFolder);
			string text3 = EditorUtils.PrepareAssetPath(text2, m.name + text, writestate: true);
			bool proc;
			T val = EditorUtils.CloneToAsset(m, text3, out proc, isinfo2: false);
			if (!proc)
			{
				AssetDatabase.ImportAsset(text3);
			}
			else
			{
				EditorUtils.AddSubAsset(val, ord);
			}
			m_ExpressionReg.Add(m, val);
			return val;
		}
	}

	private static void ReplaceParameterInStateMachine(AnimatorStateMachine param, string map, string consumer, bool istask2, bool skipconnection3 = true)
	{
		if (AnimatorTypeCache.IsVRCSDKAvailable())
		{
			CollectServer(param.behaviours);
		}
		param.ForEachState(delegate(AnimatorState s)
		{
			if (s.cycleOffsetParameterActive)
			{
				s.cycleOffsetParameter = ViewServer(s.cycleOffsetParameter);
			}
			if (s.mirrorParameterActive)
			{
				s.mirrorParameter = ViewServer(s.mirrorParameter);
			}
			if (s.speedParameterActive)
			{
				s.speedParameter = ViewServer(s.speedParameter);
			}
			if (s.timeParameterActive)
			{
				s.timeParameter = ViewServer(s.timeParameter);
			}
			ResolveServer(s.motion);
			for (int num = s.transitions.Length - 1; num >= 0; num--)
			{
				AnimatorCondition[] conditions = s.transitions[num].conditions;
				for (int num2 = s.transitions[num].conditions.Length - 1; num2 >= 0; num2--)
				{
					conditions[num2].parameter = ViewServer(conditions[num2].parameter);
				}
				s.transitions[num].conditions = conditions;
			}
			EditorUtility.SetDirty(s);
			if (AnimatorTypeCache.IsVRCSDKAvailable())
			{
				CollectServer(s.behaviours);
			}
		}, requiresc: false);
		param.ForEachTransition(delegate(AnimatorStateTransitionSet t)
		{
			for (int num = t.GetConditions().Length - 1; num >= 0; num--)
			{
				AnimatorCondition[] conditions = t.GetConditions();
				conditions[num].parameter = ViewServer(conditions[num].parameter);
				t.SetConditions(conditions);
			}
			EditorUtility.SetDirty((AnimatorTransitionBase)t);
		}, moveserv: false);
		if (!skipconnection3)
		{
			return;
		}
		foreach (AnimatorStateMachine item in param.stateMachines.Select((ChildAnimatorStateMachine c) => c.stateMachine))
		{
			ReplaceParameterInStateMachine(item, map, consumer, istask2);
		}
		void CollectServer(StateMachineBehaviour[] behaviours)
		{
			foreach (StateMachineBehaviour stateMachineBehaviour in behaviours)
			{
				if (stateMachineBehaviour.GetType() == AnimatorTypeCache.GetParameterDriverType())
				{
					AnimatorTypeCache.ParameterDriverBinding parameterDriverBinding = new AnimatorTypeCache.ParameterDriverBinding(stateMachineBehaviour);
					for (int num = parameterDriverBinding.parameters.Count - 1; num >= 0; num--)
					{
						if (PushServer(parameterDriverBinding.parameters[num].GetName()))
						{
							parameterDriverBinding.parameters[num].SetName(ViewServer(parameterDriverBinding.parameters[num].GetName()));
						}
						if (PushServer(parameterDriverBinding.parameters[num].GetSource()))
						{
							parameterDriverBinding.parameters[num].SetSource(ViewServer(parameterDriverBinding.parameters[num].GetSource()));
						}
					}
					EditorUtility.SetDirty(stateMachineBehaviour);
				}
			}
		}
		bool PushServer(string s)
		{
			if (istask2 && s == map)
			{
				return true;
			}
			if (istask2)
			{
				return false;
			}
			return s.Contains(map);
		}
		void ResolveServer(Motion motion)
		{
			if (motion is UnityEditor.Animations.BlendTree blendTree)
			{
				blendTree.blendParameter = ViewServer(blendTree.blendParameter);
				blendTree.blendParameterY = ViewServer(blendTree.blendParameterY);
				EditorUtility.SetDirty(blendTree);
				foreach (Motion item2 in blendTree.children.Select((ChildMotion c) => c.motion))
				{
					ResolveServer(item2);
				}
			}
		}
		string ViewServer(string s)
		{
			if (!string.IsNullOrEmpty(s) && PushServer(s))
			{
				return s.Replace(map, consumer);
			}
			return s;
		}
	}

	private static void ReplaceParameterInParameterDrivers(AnimatorStateMachine init, string token, string serv, bool isord2, bool islast3 = true)
	{
		init.ForEachStateMachine(delegate(AnimatorStateMachine m)
		{
			ForgotServer(m.behaviours);
			ChildAnimatorState[] states = m.states;
			foreach (ChildAnimatorState childAnimatorState in states)
			{
				ForgotServer(childAnimatorState.state.behaviours);
			}
		});
		bool FillServer(string s)
		{
			if (isord2 && s == token)
			{
				return true;
			}
			if (!isord2)
			{
				return s.Contains(token);
			}
			return false;
		}
		void ForgotServer(StateMachineBehaviour[] behaviours)
		{
			if (behaviours != null)
			{
				foreach (StateMachineBehaviour stateMachineBehaviour in behaviours)
				{
					if (stateMachineBehaviour.GetType() == AnimatorTypeCache.GetParameterDriverType())
					{
						AnimatorTypeCache.ParameterDriverBinding parameterDriverBinding = new AnimatorTypeCache.ParameterDriverBinding(stateMachineBehaviour);
						for (int num = parameterDriverBinding.parameters.Count - 1; num >= 0; num--)
						{
							if (FillServer(parameterDriverBinding.parameters[num].GetName()))
							{
								parameterDriverBinding.parameters[num].SetName(WriteServer(parameterDriverBinding.parameters[num].GetName()));
							}
							if (FillServer(parameterDriverBinding.parameters[num].GetSource()))
							{
								parameterDriverBinding.parameters[num].SetSource(WriteServer(parameterDriverBinding.parameters[num].GetSource()));
							}
						}
						EditorUtility.SetDirty(stateMachineBehaviour);
					}
				}
			}
		}
		string WriteServer(string s)
		{
			if (!string.IsNullOrEmpty(s) && FillServer(s))
			{
				return s.Replace(token, serv);
			}
			return s;
		}
	}

	private static void RemoveParameterUsagesFromStateMachine(AnimatorStateMachine res, string connection, bool insertrule = true)
	{
		Action<StateMachineBehaviour[]> _AttrReg = null;
		if (AnimatorTypeCache.IsVRCSDKAvailable())
		{
			_AttrReg = delegate(StateMachineBehaviour[] b)
			{
				foreach (StateMachineBehaviour stateMachineBehaviour in b)
				{
					if (!(stateMachineBehaviour.GetType() != AnimatorTypeCache.GetParameterDriverType()))
					{
						AnimatorTypeCache.ParameterDriverBinding parameterDriverBinding = new AnimatorTypeCache.ParameterDriverBinding(stateMachineBehaviour);
						for (int num2 = parameterDriverBinding.parameters.Count - 1; num2 >= 0; num2--)
						{
							if (CheckServer(parameterDriverBinding.parameters[num2].GetName()))
							{
								parameterDriverBinding.RemoveParameter(num2);
							}
						}
						EditorUtility.SetDirty(stateMachineBehaviour);
					}
				}
			};
		}
		res.ForEachState(delegate(AnimatorState s)
		{
			if (s.cycleOffsetParameterActive && CheckServer(s.cycleOffsetParameter))
			{
				s.cycleOffsetParameterActive = false;
			}
			if (s.mirrorParameterActive && CheckServer(s.mirrorParameter))
			{
				s.mirrorParameterActive = false;
			}
			if (s.speedParameterActive && CheckServer(s.speedParameter))
			{
				s.speedParameterActive = false;
			}
			if (s.timeParameterActive && CheckServer(s.timeParameter))
			{
				s.timeParameterActive = false;
			}
			PrepareServer<AnimatorStateTransition>(s.transitions, s.RemoveTransition);
			if (AnimatorTypeCache.IsVRCSDKAvailable())
			{
				_AttrReg(s.behaviours);
			}
		});
		PrepareServer<AnimatorTransition>(res.entryTransitions, delegate(AnimatorTransition t)
		{
			res.RemoveEntryTransition(t);
		});
		PrepareServer<AnimatorStateTransition>(res.anyStateTransitions, delegate(AnimatorStateTransition t)
		{
			res.RemoveAnyStateTransition(t);
		});
		if (AnimatorTypeCache.IsVRCSDKAvailable())
		{
			_AttrReg(res.behaviours);
		}
		if (insertrule)
		{
			ChildAnimatorStateMachine[] stateMachines = res.stateMachines;
			foreach (ChildAnimatorStateMachine childAnimatorStateMachine in stateMachines)
			{
				RemoveParameterUsagesFromStateMachine(childAnimatorStateMachine.stateMachine, connection);
			}
		}
		bool CheckServer(string s)
		{
			if (matchWholeWord && s == connection)
			{
				return true;
			}
			if (matchWholeWord)
			{
				return false;
			}
			return s.Contains(connection);
		}
		void PrepareServer<T>(T[] transitions, Action<T> removeTransitionAction) where T : AnimatorTransitionBase
		{
			if (transitions != null)
			{
				for (int num2 = transitions.Length - 1; num2 >= 0; num2--)
				{
					T val = transitions[num2];
					for (int num3 = val.conditions.Length - 1; num3 >= 0; num3--)
					{
						AnimatorCondition condition = val.conditions[num3];
						if (CheckServer(condition.parameter))
						{
							val.RemoveCondition(condition);
							if (val.conditions.Length == 0)
							{
								removeTransitionAction(val);
							}
						}
					}
				}
			}
		}
	}

	private static void AppendSuffixToLayerParameters(UnityEditor.Animations.AnimatorControllerLayer item, string attr)
	{
		item.stateMachine.ForEachState(delegate(AnimatorState s)
		{
			s.mirrorParameter = RegisterServer(s.mirrorParameter);
			s.cycleOffsetParameter = RegisterServer(s.cycleOffsetParameter);
			s.speedParameter = RegisterServer(s.speedParameter);
			s.timeParameter = RegisterServer(s.timeParameter);
			StateMachineBehaviour[] behaviours = s.behaviours;
			foreach (StateMachineBehaviour stateMachineBehaviour in behaviours)
			{
				if (stateMachineBehaviour.GetType() == AnimatorTypeCache.GetParameterDriverType())
				{
					foreach (AnimatorTypeCache.ParameterDriverBinding.ParameterEntry parameter in new AnimatorTypeCache.ParameterDriverBinding(stateMachineBehaviour).parameters)
					{
						parameter.SetName(RegisterServer(parameter.GetName()));
						EditorUtility.SetDirty(stateMachineBehaviour);
					}
				}
			}
			for (int j = 0; j < s.transitions.Length; j++)
			{
				AnimatorStateTransition animatorStateTransition2 = s.transitions[j];
				AnimatorCondition[] conditions2 = animatorStateTransition2.conditions;
				for (int k = 0; k < animatorStateTransition2.conditions.Length; k++)
				{
					conditions2[k].parameter = RegisterServer(conditions2[k].parameter);
				}
				animatorStateTransition2.conditions = conditions2;
				EditorUtility.SetDirty(animatorStateTransition2);
			}
		});
		AnimatorStateTransition[] anyStateTransitions = item.stateMachine.anyStateTransitions;
		foreach (AnimatorStateTransition animatorStateTransition in anyStateTransitions)
		{
			AnimatorCondition[] conditions = animatorStateTransition.conditions;
			for (int num2 = 0; num2 < animatorStateTransition.conditions.Length; num2++)
			{
				conditions[num2].parameter = RegisterServer(conditions[num2].parameter);
			}
			animatorStateTransition.conditions = conditions;
			animatorStateTransition.SetDirty();
		}
		PatchServer(item.stateMachine);
		void PatchServer(AnimatorStateMachine m)
		{
			m.name += attr;
			StateMachineBehaviour[] behaviours = m.behaviours;
			foreach (StateMachineBehaviour stateMachineBehaviour in behaviours)
			{
				if (stateMachineBehaviour.GetType() == AnimatorTypeCache.GetParameterDriverType())
				{
					foreach (AnimatorTypeCache.ParameterDriverBinding.ParameterEntry parameter2 in new AnimatorTypeCache.ParameterDriverBinding(stateMachineBehaviour).parameters)
					{
						parameter2.SetName(RegisterServer(parameter2.GetName()));
					}
					EditorUtility.SetDirty(stateMachineBehaviour);
				}
			}
			for (int j = 0; j < m.entryTransitions.Length; j++)
			{
				AnimatorTransition animatorTransition = m.entryTransitions[j];
				AnimatorCondition[] conditions2 = animatorTransition.conditions;
				for (int k = 0; k < animatorTransition.conditions.Length; k++)
				{
					conditions2[k].parameter = RegisterServer(conditions2[k].parameter);
				}
				animatorTransition.conditions = conditions2;
				EditorUtility.SetDirty(animatorTransition);
			}
			ChildAnimatorStateMachine[] stateMachines = m.stateMachines;
			for (int i = 0; i < stateMachines.Length; i++)
			{
				ChildAnimatorStateMachine childAnimatorStateMachine = stateMachines[i];
				if (childAnimatorStateMachine.stateMachine != m)
				{
					PatchServer(childAnimatorStateMachine.stateMachine);
				}
			}
		}
		string RegisterServer(string s)
		{
			if (!string.IsNullOrEmpty(s) && !EditorUtils.reservedAvatarParameters.Contains(s))
			{
				return s + attr;
			}
			return s;
		}
	}

	internal static void ConvertParameterType(UnityEditor.Animations.AnimatorController v, int sizecol, UnityEngine.AnimatorControllerParameterType consumer)
	{
		UnityEngine.AnimatorControllerParameter[] parameters = v.parameters;
		UnityEngine.AnimatorControllerParameter tagReg = parameters[sizecol];
		if (LogWarningIf(tagReg.type == consumer, $"Parameter {tagReg.name} is already of type {consumer}!"))
		{
			return;
		}
		if (tagReg.type == UnityEngine.AnimatorControllerParameterType.Float)
		{
			_003C_003Ec__DisplayClass383_1 visitor = default(_003C_003Ec__DisplayClass383_1);
			visitor.m_RequestReg = false;
			visitor.m_PrinterReg = string.Empty;
			Queue<AnimatorStateMachine> queue = new Queue<AnimatorStateMachine>();
			UnityEditor.Animations.AnimatorControllerLayer[] layers = v.layers;
			_003C_003Ec__DisplayClass383_2 comp = default(_003C_003Ec__DisplayClass383_2);
			_003C_003Ec__DisplayClass383_3 second = default(_003C_003Ec__DisplayClass383_3);
			for (int i = 0; i < layers.Length; i++)
			{
				comp._WriterReg = layers[i];
				if ((bool)comp._WriterReg.stateMachine)
				{
					queue.Enqueue(comp._WriterReg.stateMachine);
					while (!visitor.m_RequestReg && queue.Count != 0)
					{
						AnimatorStateMachine animatorStateMachine = queue.Dequeue();
						foreach (AnimatorStateMachine item in animatorStateMachine.stateMachines.Select((ChildAnimatorStateMachine cm) => cm.stateMachine))
						{
							queue.Enqueue(item);
						}
						foreach (AnimatorState item2 in animatorStateMachine.states.Select((ChildAnimatorState cs) => cs.state))
						{
							second._ParamsReg = item2;
							if (!(second._ParamsReg.motion is UnityEditor.Animations.BlendTree blendTree))
							{
								continue;
							}
							if (blendTree.blendType == BlendTreeType.Direct)
							{
								if (RecordBlendTreeParameterUse(blendTree.children.Any((ChildMotion c) => c.directBlendParameter == tagReg.name), ref visitor, ref comp, ref second))
								{
									break;
								}
							}
							else if (RecordBlendTreeParameterUse(blendTree.blendParameter == tagReg.name, ref visitor, ref comp, ref second) || RecordBlendTreeParameterUse(blendTree.blendType != BlendTreeType.Simple1D && blendTree.blendParameterY == tagReg.name, ref visitor, ref comp, ref second))
							{
								break;
							}
						}
					}
				}
				if (visitor.m_RequestReg)
				{
					break;
				}
			}
			if (visitor.m_RequestReg && !string.IsNullOrEmpty(visitor.m_PrinterReg) && !EditorUtility.DisplayDialog("WARNING!", "WARNING! This float is used in a blendtree! Converting " + tagReg.name + " will make blendtrees using it stop working.\n[" + visitor.m_PrinterReg + "]", "Continue", "Cancel"))
			{
				return;
			}
		}
		if ((bool)EditorSettings.GetInstance().warnParameterConversion)
		{
			switch (EditorUtility.DisplayDialogComplex("WARNING!", "WARNING: MOST CONVERSIONS ARE LOSSY!\nConverted animator parameters may not handle all existing condition cases the same way as their original types! Use at your own risk! Undo is possible.", "Continue", "Always Continue", "Cancel"))
			{
			case 1:
				EditorSettings.GetInstance().warnParameterConversion.SetValue(excludeparam: false);
				break;
			case 2:
				return;
			}
		}
		Undo.RegisterCompleteObjectUndo(v, "Convert Parameter");
		try
		{
			int num = v.layers.Length;
			float num2 = 1f / (float)num;
			AssetDatabase.StartAssetEditing();
			for (int num3 = 0; num3 < num; num3++)
			{
				UnityEditor.Animations.AnimatorControllerLayer animatorControllerLayer = v.layers[num3];
				EditorUtility.DisplayProgressBar("Converting Parameter", $"{animatorControllerLayer.name} ({num3 + 1}/{num})", (float)(num3 + 1) * num2);
				ConvertParameterInStateMachine(v, animatorControllerLayer.stateMachine, tagReg.name, tagReg.type, consumer);
			}
		}
		finally
		{
			AssetDatabase.StopAssetEditing();
			EditorUtility.ClearProgressBar();
		}
		UnityEngine.AnimatorControllerParameterType type = tagReg.type;
		parameters[sizecol].type = consumer;
		v.parameters = parameters;
		LogInfo($"Finished converting {tagReg.name} from {type} to {consumer}!");
	}

	internal static void ConvertParameterInStateMachine(UnityEditor.Animations.AnimatorController config, AnimatorStateMachine ivk, string dir, UnityEngine.AnimatorControllerParameterType last2, UnityEngine.AnimatorControllerParameterType value3)
	{
		_003C_003Ec__DisplayClass384_0 asset = default(_003C_003Ec__DisplayClass384_0);
		asset.listenerReg = dir;
		asset.m_GetterReg = last2;
		asset.m_InterceptorReg = value3;
		if (asset.m_GetterReg == asset.m_InterceptorReg)
		{
			return;
		}
		Undo.RecordObject(ivk, "Convert Parameter");
		ChildAnimatorState[] states = ivk.states;
		AnimatorTransitionBase[] transitions;
		for (int i = 0; i < states.Length; i++)
		{
			ChildAnimatorState childAnimatorState = states[i];
			Undo.RecordObject(childAnimatorState.state, "Convert Parameter");
			transitions = childAnimatorState.state.transitions;
			ConvertTransitionParameters(transitions, out var counter, out var helper, ref asset);
			foreach (AnimatorTransitionBase item in counter)
			{
				childAnimatorState.state.AddTransition((AnimatorStateTransition)item);
				AssetDatabase.AddObjectToAsset(item, config);
				item.hideFlags = HideFlags.HideInHierarchy;
			}
			foreach (AnimatorTransitionBase item2 in helper)
			{
				childAnimatorState.state.RemoveTransition((AnimatorStateTransition)item2);
			}
		}
		transitions = ivk.entryTransitions;
		ConvertTransitionParameters(transitions, out var counter2, out var helper2, ref asset);
		foreach (AnimatorTransitionBase item3 in counter2)
		{
			if (!item3.destinationState)
			{
				if ((bool)item3.destinationStateMachine)
				{
					AnimatorTransition cust = ivk.AddEntryTransition(item3.destinationStateMachine);
					CopyTransitionData(item3, cust);
				}
			}
			else
			{
				AnimatorTransition cust2 = ivk.AddEntryTransition(item3.destinationState);
				CopyTransitionData(item3, cust2);
			}
		}
		foreach (AnimatorTransitionBase item4 in helper2)
		{
			ivk.RemoveEntryTransition((AnimatorTransition)item4);
		}
		transitions = ivk.anyStateTransitions;
		ConvertTransitionParameters(transitions, out var counter3, out var helper3, ref asset);
		foreach (AnimatorTransitionBase item5 in counter3)
		{
			if (!item5.destinationState)
			{
				if ((bool)item5.destinationStateMachine)
				{
					AnimatorStateTransition cust3 = ivk.AddAnyStateTransition(item5.destinationStateMachine);
					CopyTransitionData(item5, cust3);
				}
			}
			else
			{
				AnimatorStateTransition cust4 = ivk.AddAnyStateTransition(item5.destinationState);
				CopyTransitionData(item5, cust4);
			}
		}
		foreach (AnimatorTransitionBase item6 in helper3)
		{
			ivk.RemoveAnyStateTransition((AnimatorStateTransition)item6);
		}
		ChildAnimatorStateMachine[] stateMachines = ivk.stateMachines;
		for (int i = 0; i < stateMachines.Length; i++)
		{
			ChildAnimatorStateMachine childAnimatorStateMachine = stateMachines[i];
			AnimatorTransition[] stateMachineTransitions = ivk.GetStateMachineTransitions(childAnimatorStateMachine.stateMachine);
			transitions = stateMachineTransitions;
			ConvertTransitionParameters(transitions, out var counter4, out var helper4, ref asset);
			ivk.SetStateMachineTransitions(childAnimatorStateMachine.stateMachine, stateMachineTransitions.Union(counter4).Except(helper4).Cast<AnimatorTransition>()
				.ToArray());
			foreach (AnimatorTransitionBase item7 in counter4)
			{
				AssetDatabase.AddObjectToAsset(item7, config);
				item7.hideFlags = HideFlags.HideInHierarchy;
			}
			foreach (AnimatorTransitionBase item8 in helper4)
			{
				AssetDatabase.RemoveObjectFromAsset(item8);
			}
		}
		stateMachines = ivk.stateMachines;
		foreach (ChildAnimatorStateMachine childAnimatorStateMachine2 in stateMachines)
		{
			ConvertParameterInStateMachine(config, childAnimatorStateMachine2.stateMachine, asset.listenerReg, asset.m_GetterReg, asset.m_InterceptorReg);
		}
	}

	internal static void ConvertParameterInTransitions(AnimatorTransitionBase[] v, string vis, UnityEngine.AnimatorControllerParameterType serv, UnityEngine.AnimatorControllerParameterType task2, out List<AnimatorTransitionBase> init3, out List<AnimatorTransitionBase> def4)
	{
		init3 = (def4 = null);
		if (serv == task2)
		{
			return;
		}
		init3 = new List<AnimatorTransitionBase>();
		def4 = new List<AnimatorTransitionBase>();
		for (int i = 0; i < v.Length; i++)
		{
			AnimatorTransitionBase animatorTransitionBase = v[i];
			if (def4.Contains(animatorTransitionBase))
			{
				continue;
			}
			Undo.RecordObject(animatorTransitionBase, "Convert Parameter");
			AnimatorCondition[] array = animatorTransitionBase.conditions;
			int infoReg;
			for (infoReg = array.Length - 1; infoReg >= 0; infoReg--)
			{
				if (array[infoReg].parameter != vis)
				{
					continue;
				}
				bool flag2;
				bool flag = ((flag2 = serv == UnityEngine.AnimatorControllerParameterType.Bool) ? (array[infoReg].mode == AnimatorConditionMode.If) : (array[infoReg].threshold > 0.008f));
				switch (task2)
				{
				case UnityEngine.AnimatorControllerParameterType.Float:
					if (serv == UnityEngine.AnimatorControllerParameterType.Int)
					{
						if (array[infoReg].mode != AnimatorConditionMode.Equals)
						{
							if (array[infoReg].mode == AnimatorConditionMode.NotEqual)
							{
								array[infoReg].mode = AnimatorConditionMode.Less;
								array[infoReg].threshold -= 0.008f;
								AnimatorTransitionBase animatorTransitionBase3 = null;
								if (animatorTransitionBase is AnimatorStateTransition spec)
								{
									AnimatorStateTransition animatorStateTransition = new AnimatorStateTransition();
									CopyTransitionData(spec, animatorStateTransition);
									animatorTransitionBase3 = animatorStateTransition;
								}
								else if (animatorTransitionBase is AnimatorTransition spec2)
								{
									AnimatorTransition animatorTransition = new AnimatorTransition();
									CopyTransitionData(spec2, animatorTransition);
									animatorTransitionBase3 = animatorTransition;
								}
								else
								{
									AnimatorTransitionBase animatorTransitionBase4 = (AnimatorTransitionBase)Activator.CreateInstance(animatorTransitionBase.GetType());
									CopyTransitionData(animatorTransitionBase, animatorTransitionBase4);
									animatorTransitionBase3 = animatorTransitionBase4;
								}
								Undo.RegisterCreatedObjectUndo(animatorTransitionBase3, "Convert Parameter");
								AnimatorCondition[] conditions = animatorTransitionBase3.conditions;
								conditions[infoReg].mode = AnimatorConditionMode.Greater;
								conditions[infoReg].threshold += 0.008f;
								animatorTransitionBase3.conditions = conditions;
								init3.Add(animatorTransitionBase3);
							}
						}
						else
						{
							array[infoReg].mode = AnimatorConditionMode.Greater;
							array[infoReg].threshold -= 0.008f;
							AnimatorCondition item = array[infoReg];
							item.mode = AnimatorConditionMode.Less;
							item.threshold += 0.016f;
							ArrayUtility.Insert(ref array, infoReg, item);
						}
					}
					else if (flag2)
					{
						array[infoReg].threshold = (flag ? 0.992f : 0.008f);
						array[infoReg].mode = (flag ? AnimatorConditionMode.Greater : AnimatorConditionMode.Less);
					}
					break;
				case UnityEngine.AnimatorControllerParameterType.Int:
					if (serv == UnityEngine.AnimatorControllerParameterType.Float)
					{
						float num = 0.9f;
						float num2 = 0.032f;
						AnimatorConditionMode mode = array[infoReg].mode;
						bool flag3 = false;
						for (int num3 = infoReg; num3 >= 0; num3--)
						{
							if (!(array[num3].parameter != vis) && mode != array[num3].mode)
							{
								bool flag4 = mode == AnimatorConditionMode.Less && array[num3].threshold >= array[infoReg].threshold - num;
								bool flag5 = mode == AnimatorConditionMode.Greater && array[num3].threshold <= array[infoReg].threshold + num;
								if (flag4 || flag5)
								{
									int num4 = (flag4 ? Mathf.FloorToInt(array[infoReg].threshold) : Mathf.FloorToInt(array[num3].threshold));
									array[num3].threshold = num4;
									array[num3].mode = AnimatorConditionMode.Equals;
									ArrayUtility.RemoveAt(ref array, infoReg);
									flag3 = true;
									break;
								}
							}
						}
						if (flag3)
						{
							break;
						}
						for (int j = i + 1; j < v.Length; j++)
						{
							AnimatorTransitionBase animatorTransitionBase2 = v[j];
							int advisorReg = animatorTransitionBase2.conditions.FindIndex((AnimatorCondition c) => c.parameter == vis);
							if (advisorReg == -1)
							{
								continue;
							}
							AnimatorCondition animatorCondition = animatorTransitionBase2.conditions[advisorReg];
							if (animatorCondition.mode == mode)
							{
								continue;
							}
							bool num5 = mode == AnimatorConditionMode.Less && animatorCondition.threshold <= array[infoReg].threshold + num2;
							bool flag6 = mode == AnimatorConditionMode.Greater && animatorCondition.threshold >= array[infoReg].threshold - num2;
							if (num5 || flag6)
							{
								IEnumerable<AnimatorCondition> key = array.Where((AnimatorCondition _, int index) => index != infoReg);
								IEnumerable<AnimatorCondition> b = animatorTransitionBase2.conditions.Where((AnimatorCondition _, int index) => index != advisorReg);
								if (EditorUtils.ConditionSetsMatch(key, b))
								{
									array[infoReg].mode = AnimatorConditionMode.NotEqual;
									array[infoReg].threshold = Mathf.RoundToInt((array[infoReg].threshold + animatorCondition.threshold) / 2f);
									def4.Add(animatorTransitionBase2);
									flag3 = true;
									break;
								}
							}
						}
						if (!flag3)
						{
							array[infoReg].threshold = Mathf.RoundToInt(array[infoReg].threshold);
						}
					}
					else if (flag2)
					{
						array[infoReg].threshold = (flag ? 1 : 0);
						array[infoReg].mode = AnimatorConditionMode.Equals;
					}
					break;
				case UnityEngine.AnimatorControllerParameterType.Bool:
					switch (serv)
					{
					case UnityEngine.AnimatorControllerParameterType.Float:
						if (array[infoReg].threshold >= 0f)
						{
							if (array[infoReg].threshold > 1f)
							{
								array[infoReg].mode = AnimatorConditionMode.If;
							}
							else
							{
								array[infoReg].mode = ((array[infoReg].mode == AnimatorConditionMode.Greater) ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot);
							}
						}
						else
						{
							array[infoReg].mode = AnimatorConditionMode.IfNot;
						}
						break;
					case UnityEngine.AnimatorControllerParameterType.Int:
						switch (array[infoReg].mode)
						{
						case AnimatorConditionMode.Equals:
							array[infoReg].mode = ((array[infoReg].threshold >= 1f) ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot);
							break;
						default:
							if (array[infoReg].threshold < 0f)
							{
								array[infoReg].mode = AnimatorConditionMode.IfNot;
							}
							else if (array[infoReg].threshold <= 1f)
							{
								array[infoReg].mode = ((array[infoReg].mode == AnimatorConditionMode.Greater) ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot);
							}
							else
							{
								array[infoReg].mode = AnimatorConditionMode.If;
							}
							break;
						case AnimatorConditionMode.NotEqual:
							array[infoReg].mode = ((array[infoReg].threshold != 1f) ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot);
							break;
						}
						break;
					}
					break;
				}
			}
			animatorTransitionBase.conditions = array;
		}
		if (init3.Any())
		{
			List<AnimatorTransitionBase> init4 = init3;
			List<AnimatorTransitionBase> def5 = def4;
			int num6 = 0;
			do
			{
				ConvertParameterInTransitions(init4.ToArray(), vis, serv, task2, out init4, out def5);
				init3.AddRange(init4);
				def4.AddRange(def5);
				num6++;
			}
			while (init4.Any() && num6 <= 30);
		}
	}

	private static void ToggleMakeMultipleTransitionsMode()
	{
		makeMultipleTransitionsMode = !makeMultipleTransitionsMode;
		if (makeMultipleTransitionsMode)
		{
			pendingTransitionEdits.Clear();
			redirectTransitionsMode = false;
			replicateTransitionsMode = false;
		}
		else
		{
			ApplyMakeMultipleTransitions();
		}
	}

	private static void ApplyMakeMultipleTransitions()
	{
		List<AnimatorTransitionBase> list = new List<AnimatorTransitionBase>();
		if (selectedStates.Count <= 0 && selectedStateMachines.Length == 0 && !exitNodeSelected)
		{
			return;
		}
		AnimatorStateMachine[] array;
		foreach (AnimatorState multiTransitionState in multiTransitionStates)
		{
			foreach (AnimatorState selectedState in selectedStates)
			{
				list.Add(multiTransitionState.AddTransition(selectedState));
			}
			array = selectedStateMachines;
			foreach (AnimatorStateMachine destinationStateMachine in array)
			{
				list.Add(multiTransitionState.AddTransition(destinationStateMachine));
			}
			if (exitNodeSelected)
			{
				list.Add(multiTransitionState.AddExitTransition());
			}
		}
		if (anyStateNodeSelected)
		{
			foreach (AnimatorState selectedState2 in selectedStates)
			{
				list.Add(RootStateMachine().AddAnyStateTransition(selectedState2));
			}
			array = selectedStateMachines;
			foreach (AnimatorStateMachine destinationStateMachine2 in array)
			{
				list.Add(RootStateMachine().AddAnyStateTransition(destinationStateMachine2));
			}
		}
		if (entryNodeSelected)
		{
			foreach (AnimatorState selectedState3 in selectedStates)
			{
				list.Add(ActiveStateMachine().AddEntryTransition(selectedState3));
			}
			array = selectedStateMachines;
			foreach (AnimatorStateMachine destinationStateMachine3 in array)
			{
				list.Add(ActiveStateMachine().AddEntryTransition(destinationStateMachine3));
			}
		}
		array = multiTransitionStateMachines;
		foreach (AnimatorStateMachine sourceStateMachine in array)
		{
			foreach (AnimatorState selectedState4 in selectedStates)
			{
				list.Add(ActiveStateMachine().AddStateMachineTransition(sourceStateMachine, selectedState4));
			}
			AnimatorStateMachine[] array2 = selectedStateMachines;
			foreach (AnimatorStateMachine destinationStateMachine4 in array2)
			{
				list.Add(ActiveStateMachine().AddStateMachineTransition(sourceStateMachine, destinationStateMachine4));
			}
			if (exitNodeSelected)
			{
				list.Add(ActiveStateMachine().AddStateMachineExitTransition(sourceStateMachine));
			}
		}
		list.ForEach(delegate(AnimatorTransitionBase t)
		{
			CopyStateTransitionSettings(GetSettings().defaultTransition, t);
		});
		UnityEngine.Object[] objects = list.ToArray();
		Selection.objects = objects;
		if (anyStateNodeSelected || entryNodeSelected)
		{
			RebuildGraph(wantfirst: false);
		}
	}

	private static void PackIntoStateMachine()
	{
		MethodInfo _PrototypeReg = typeof(AnimatorStateMachine).GetMethod("MoveState", BindingFlags.Instance | BindingFlags.NonPublic);
		MethodInfo method = typeof(AnimatorStateMachine).GetMethod("MoveStateMachine", BindingFlags.Instance | BindingFlags.NonPublic);
		IEnumerable<ChildAnimatorState> first = ActiveStateMachine().states.Where((ChildAnimatorState c) => selectedStates.Contains(c.state));
		IEnumerable<ChildAnimatorStateMachine> first2 = ActiveStateMachine().stateMachines.Where((ChildAnimatorStateMachine c) => selectedStateMachines.Contains(c.stateMachine));
		Dictionary<UnityEngine.Object, Vector3> m_CallbackReg = new Dictionary<UnityEngine.Object, Vector3>();
		Vector3 indexerReg = Vector3.zero;
		int m_IssuerReg = 0;
		first.ForEach(delegate(ChildAnimatorState c)
		{
			m_CallbackReg.Add(c.state, c.position);
			indexerReg += c.position;
			m_IssuerReg++;
		});
		first2.ForEach(delegate(ChildAnimatorStateMachine c)
		{
			m_CallbackReg.Add(c.stateMachine, c.position);
			indexerReg += c.position;
			m_IssuerReg++;
		});
		indexerReg /= (float)m_IssuerReg;
		AnimatorStateMachine m_RuleReg = ActiveStateMachine().AddStateMachine("New StateMachine", indexerReg);
		selectedStates.ForEach(delegate(AnimatorState s)
		{
			_PrototypeReg.Invoke(ActiveStateMachine(), new object[2] { s, m_RuleReg });
		});
		AnimatorStateMachine[] array = selectedStateMachines;
		foreach (AnimatorStateMachine animatorStateMachine in array)
		{
			AnimatorTransition[] stateMachineTransitions = ActiveStateMachine().GetStateMachineTransitions(animatorStateMachine);
			ActiveStateMachine().SetStateMachineTransitions(animatorStateMachine, null);
			method.Invoke(ActiveStateMachine(), new object[2] { animatorStateMachine, m_RuleReg });
			AnimatorTransition[] array2 = ActiveStateMachine().GetStateMachineTransitions(m_RuleReg);
			ArrayUtility.AddRange(ref array2, stateMachineTransitions);
			ActiveStateMachine().SetStateMachineTransitions(m_RuleReg, array2);
		}
		ChildAnimatorState[] states = m_RuleReg.states;
		for (int num2 = 0; num2 < states.Length; num2++)
		{
			if (m_CallbackReg.ContainsKey(states[num2].state))
			{
				states[num2].position = m_CallbackReg[states[num2].state];
			}
		}
		m_RuleReg.states = states;
		ChildAnimatorStateMachine[] stateMachines = m_RuleReg.stateMachines;
		for (int num3 = 0; num3 < stateMachines.Length; num3++)
		{
			if (m_CallbackReg.ContainsKey(stateMachines[num3].stateMachine))
			{
				stateMachines[num3].position = m_CallbackReg[stateMachines[num3].stateMachine];
			}
		}
		m_RuleReg.stateMachines = stateMachines;
	}

	private static void UnpackStateMachine()
	{
		MethodInfo method = typeof(AnimatorStateMachine).GetMethod("MoveState", BindingFlags.Instance | BindingFlags.NonPublic);
		MethodInfo method2 = typeof(AnimatorStateMachine).GetMethod("MoveStateMachine", BindingFlags.Instance | BindingFlags.NonPublic);
		Dictionary<UnityEngine.Object, Vector3> dictionary = new Dictionary<UnityEngine.Object, Vector3>();
		for (int i = 0; i < selectedStateMachines.Length; i++)
		{
			AnimatorStateMachine _SingletonReg = selectedStateMachines[i];
			if (!(ActiveStateMachine() == _SingletonReg))
			{
				Vector3 vector = ActiveStateMachine().stateMachines.First((ChildAnimatorStateMachine c) => c.stateMachine == _SingletonReg).position;
				Vector3 seed = _SingletonReg.states.Aggregate(Vector3.zero, (Vector3 current, ChildAnimatorState child) => current + child.position);
				seed = _SingletonReg.stateMachines.Aggregate(seed, (Vector3 current, ChildAnimatorStateMachine child) => current + child.position);
				seed /= (float)(_SingletonReg.stateMachines.Length + _SingletonReg.states.Length);
				ChildAnimatorState[] states = _SingletonReg.states;
				for (int num = 0; num < states.Length; num++)
				{
					ChildAnimatorState childAnimatorState = states[num];
					dictionary.Add(childAnimatorState.state, childAnimatorState.position - seed + vector);
					method.Invoke(_SingletonReg, new object[2]
					{
						childAnimatorState.state,
						ActiveStateMachine()
					});
				}
				ChildAnimatorStateMachine[] stateMachines = _SingletonReg.stateMachines;
				for (int num = 0; num < stateMachines.Length; num++)
				{
					ChildAnimatorStateMachine childAnimatorStateMachine = stateMachines[num];
					dictionary.Add(childAnimatorStateMachine.stateMachine, childAnimatorStateMachine.position - seed + vector);
					method2.Invoke(_SingletonReg, new object[2]
					{
						childAnimatorStateMachine.stateMachine,
						ActiveStateMachine()
					});
				}
				ActiveStateMachine().RemoveStateMachine(_SingletonReg);
			}
		}
		ChildAnimatorState[] states2 = ActiveStateMachine().states;
		for (int num2 = 0; num2 < states2.Length; num2++)
		{
			if (dictionary.TryGetValue(states2[num2].state, out var value))
			{
				states2[num2].position = value;
			}
		}
		ActiveStateMachine().states = states2;
		ChildAnimatorStateMachine[] stateMachines2 = ActiveStateMachine().stateMachines;
		for (int num3 = 0; num3 < stateMachines2.Length; num3++)
		{
			if (dictionary.TryGetValue(stateMachines2[num3].stateMachine, out var value2))
			{
				stateMachines2[num3].position = value2;
			}
		}
		ActiveStateMachine().stateMachines = stateMachines2;
	}

	private static void AlignSelectedNodesToMaxX()
	{
		ChildAnimatorState[] source = ActiveStateMachine().states.Where((ChildAnimatorState c) => selectedStates.Contains(c.state)).ToArray();
		float x = source.Max((ChildAnimatorState c) => c.position.x);
		ChildAnimatorState[] states = ActiveStateMachine().states;
		for (int num = 0; num < states.Length; num++)
		{
			if (source.Contains(states[num]))
			{
				states[num].position = new Vector3(x, states[num].position.y);
			}
		}
		if (entryNodeSelected)
		{
			ActiveStateMachine().entryPosition = new Vector3(x, ActiveStateMachine().entryPosition.y);
		}
		if (anyStateNodeSelected)
		{
			ActiveStateMachine().anyStatePosition = new Vector3(x, ActiveStateMachine().anyStatePosition.y);
		}
		if (exitNodeSelected)
		{
			ActiveStateMachine().exitPosition = new Vector3(x, ActiveStateMachine().exitPosition.y);
		}
		Undo.RecordObject(ActiveStateMachine(), "Align Horizontal");
		ActiveStateMachine().states = states;
		EditorUtility.SetDirty(ActiveController());
		if (entryNodeSelected || exitNodeSelected)
		{
			RebuildGraph(wantfirst: false);
		}
	}

	private static void AlignSelectedNodesToMinY()
	{
		ChildAnimatorState[] source = ActiveStateMachine().states.Where((ChildAnimatorState c) => selectedStates.Contains(c.state)).ToArray();
		float y = source.Min((ChildAnimatorState c) => c.position.y);
		ChildAnimatorState[] states = ActiveStateMachine().states;
		for (int num = 0; num < states.Length; num++)
		{
			if (source.Contains(states[num]))
			{
				states[num].position = new Vector3(states[num].position.x, y);
			}
		}
		if (entryNodeSelected)
		{
			ActiveStateMachine().entryPosition = new Vector3(ActiveStateMachine().entryPosition.x, y);
		}
		if (anyStateNodeSelected)
		{
			ActiveStateMachine().anyStatePosition = new Vector3(ActiveStateMachine().anyStatePosition.x, y);
		}
		if (exitNodeSelected)
		{
			ActiveStateMachine().exitPosition = new Vector3(ActiveStateMachine().exitPosition.x, y);
		}
		Undo.RecordObject(ActiveStateMachine(), "Align Vertical");
		ActiveStateMachine().states = states;
		EditorUtility.SetDirty(ActiveController());
		if (entryNodeSelected || exitNodeSelected)
		{
			RebuildGraph(wantfirst: false);
		}
	}

	private static void ToggleSelectAllStates()
	{
		if (selectedStates.Count == 0)
		{
			Selection.objects = Selection.objects.Concat(ActiveStateMachine().states.Select((ChildAnimatorState c) => c.state)).ToArray();
		}
		else
		{
			Selection.objects = Selection.objects.Where((UnityEngine.Object o) => !(o is AnimatorState)).ToArray();
		}
	}

	private static void RenameStates(AnimatorStateMachine param, IEnumerable<AnimatorState> vis, string serv)
	{
		foreach (AnimatorState vi in vis)
		{
			if (vi.name != serv)
			{
				Undo.RecordObject(vi, "Rename States");
				vi.name = param.MakeUniqueStateName(serv);
			}
		}
	}

	private static void ApplyDefaultStateSettings(AnimatorState i)
	{
		CopyStateSettings(EditorSettings.GetInstance().defaultState, i);
	}

	private static void CopyStateSettings(AnimatorState last, AnimatorState reg)
	{
		string text = reg.name;
		Motion motion = reg.motion;
		EditorUtility.CopySerialized(last, reg);
		reg.name = text;
		reg.motion = motion;
		EditorUtility.SetDirty(reg);
	}

	private static string[] GetStateTags(AnimatorState setup)
	{
		if (setup.tag.IsNullOrWhiteSpace())
		{
			return Array.Empty<string>();
		}
		return setup.tag.Split(new char[1] { ',' });
	}

	private static bool HasCommentTag(AnimatorState last)
	{
		return GetStateTags(last).Any((string t) => t == "ce_comment");
	}

	private static bool HasBigCommentTag(AnimatorState reference)
	{
		return GetStateTags(reference).Any((string t) => t == "ce_bigcomment");
	}

	private static bool IsCommentState(AnimatorState param)
	{
		if (HasCommentTag(param))
		{
			return true;
		}
		return HasBigCommentTag(param);
	}

	private static bool HasCosmeticOnlyStyleTag(AnimatorState asset)
	{
		return GetStateTags(asset).Any((string t) => cosmeticOnlyStyleNames.Contains(t));
	}

	private static void AddStateTag(AnimatorState config, string second)
	{
		if (!string.IsNullOrWhiteSpace(config.tag))
		{
			if (!GetStateTags(config).Contains(second))
			{
				config.tag = config.tag + "," + second;
			}
		}
		else
		{
			config.tag = second;
		}
		config.SetDirty();
	}

	private static void RemoveStateTag(AnimatorState config, string ord)
	{
		if (!string.IsNullOrWhiteSpace(config.tag))
		{
			string[] stateTags = GetStateTags(config);
			if (stateTags.Contains(ord))
			{
				config.tag = string.Join(",", stateTags.Except(new string[1] { ord }));
			}
			config.SetDirty();
		}
	}

	private static void CopyBehaviours()
	{
		UnityEngine.Object obj = Selection.objects.FirstOrDefault((UnityEngine.Object o) => o is AnimatorState || o is AnimatorStateMachine);
		copiedBehaviours = (obj as AnimatorState)?.behaviours ?? (obj as AnimatorStateMachine)?.behaviours;
	}

	private static void PasteBehaviours()
	{
		AnimatorState[] array = selectedStates.ToArray();
		AnimatorStateMachine[] array2 = selectedStateMachines;
		UnityEngine.Object[] objectsToUndo = array;
		Undo.RecordObjects(objectsToUndo, "Paste Behaviours");
		objectsToUndo = array2;
		Undo.RecordObjects(objectsToUndo, "Paste Behaviours");
		StateMachineBehaviour[] array3 = copiedBehaviours;
		foreach (StateMachineBehaviour stateMachineBehaviour in array3)
		{
			Type type = stateMachineBehaviour.GetType();
			AnimatorState[] array4 = array;
			foreach (AnimatorState animatorState in array4)
			{
				EditorUtility.CopySerialized(stateMachineBehaviour, animatorState.AddStateMachineBehaviour(type));
			}
			AnimatorStateMachine[] array5 = array2;
			foreach (AnimatorStateMachine animatorStateMachine in array5)
			{
				EditorUtility.CopySerialized(stateMachineBehaviour, animatorStateMachine.AddStateMachineBehaviour(type));
			}
		}
	}

	private static bool HasCopiedBehaviours()
	{
		if (copiedBehaviours != null)
		{
			return copiedBehaviours.Length != 0;
		}
		return false;
	}

	private static void RemoveBehaviours()
	{
		AnimatorState[] array = selectedStates.ToArray();
		AnimatorStateMachine[] array2 = selectedStateMachines;
		UnityEngine.Object[] objectsToUndo = array;
		Undo.RecordObjects(objectsToUndo, "Remove Behaviours");
		objectsToUndo = array2;
		Undo.RecordObjects(objectsToUndo, "Remove Behaviours");
		AnimatorState[] array3 = array;
		for (int i = 0; i < array3.Length; i++)
		{
			array3[i].behaviours = Array.Empty<StateMachineBehaviour>();
		}
		AnimatorStateMachine[] array4 = array2;
		for (int i = 0; i < array4.Length; i++)
		{
			array4[i].behaviours = Array.Empty<StateMachineBehaviour>();
		}
	}

	private static List<AnimatorStateTransition> FilterAnyStateTransitions(List<AnimatorStateTransition> value = null)
	{
		if (value == null)
		{
			value = selectedStateTransitions;
		}
		return RootStateMachine().anyStateTransitions.Where(delegate(AnimatorStateTransition t)
		{
			_003C_003Ec__DisplayClass410_1 _003C_003Ec__DisplayClass410_ = new _003C_003Ec__DisplayClass410_1();
			_003C_003Ec__DisplayClass410_._AccountReg = t;
			if (!value.Contains(_003C_003Ec__DisplayClass410_._AccountReg))
			{
				return false;
			}
			return ActiveStateMachine().states.Any(_003C_003Ec__DisplayClass410_.SetupThread) || ActiveStateMachine().stateMachines.Any(_003C_003Ec__DisplayClass410_.EnableThread);
		}).ToList();
	}

	private static List<AnimatorTransitionBase> FilterEntryTransitions(List<AnimatorTransitionBase> info = null)
	{
		if (info == null)
		{
			info = selectedTransitions;
		}
		return info.Where((AnimatorTransitionBase t) => ActiveStateMachine().entryTransitions.Contains(t)).ToList();
	}

	private static (AnimatorState, List<AnimatorStateTransition>)[] GroupTransitionsBySourceState(List<AnimatorStateTransition> var1 = null)
	{
		if (var1 == null)
		{
			var1 = selectedStateTransitions;
		}
		List<AnimatorState> list = new List<AnimatorState>();
		for (int i = 0; i < ActiveStateMachine().states.Length; i++)
		{
			if (ActiveStateMachine().states[i].state.transitions.Any((AnimatorStateTransition t) => var1.Contains(t)))
			{
				list.Add(ActiveStateMachine().states[i].state);
			}
		}
		(AnimatorState, List<AnimatorStateTransition>)[] array = new(AnimatorState, List<AnimatorStateTransition>)[list.Count];
		for (int num = 0; num < list.Count; num++)
		{
			List<AnimatorStateTransition> list2 = new List<AnimatorStateTransition>();
			for (int num2 = 0; num2 < var1.Count; num2++)
			{
				if (list[num].transitions.Contains(var1[num2]))
				{
					list2.Add(var1[num2]);
				}
			}
			var1 = var1.Except(list2).ToList();
			array[num] = (list[num], list2);
		}
		return array;
	}

	private static void MergeTransitions()
	{
		List<AnimatorTransitionBase> tokenReg = new List<AnimatorTransitionBase>();
		(AnimatorState, List<AnimatorStateTransition>)[] array = GroupTransitionsBySourceState(selectedStateTransitions);
		List<AnimatorStateTransition> codeReg = FilterAnyStateTransitions();
		List<AnimatorTransitionBase> m_DicReg = FilterEntryTransitions();
		(AnimatorState, List<List<AnimatorStateTransition>>)[] array2 = new(AnimatorState, List<List<AnimatorStateTransition>>)[array.Length];
		List<List<AnimatorStateTransition>> list = new List<List<AnimatorStateTransition>>();
		List<List<AnimatorTransitionBase>> list2 = new List<List<AnimatorTransitionBase>>();
		for (int i = 0; i < array2.Length; i++)
		{
			AnimatorState item = array[i].Item1;
			List<AnimatorStateTransition> objectReg = array[i].Item2;
			List<List<AnimatorStateTransition>> list3 = new List<List<AnimatorStateTransition>>();
			while (objectReg.Count > 0)
			{
				List<AnimatorStateTransition> list4 = new List<AnimatorStateTransition>();
				list4 = objectReg.Where((AnimatorStateTransition t) => t.destinationState == objectReg[0].destinationState).ToList();
				objectReg = objectReg.Except(list4).ToList();
				list3.Add(list4);
			}
			array2[i] = (item, list3);
		}
		while (codeReg.Count > 0)
		{
			List<AnimatorStateTransition> list5 = new List<AnimatorStateTransition>();
			list5 = codeReg.Where((AnimatorStateTransition t) => t.destinationState == codeReg[0].destinationState).ToList();
			codeReg = codeReg.Except(list5).ToList();
			list.Add(list5);
		}
		while (m_DicReg.Count > 0)
		{
			List<AnimatorTransitionBase> list6 = new List<AnimatorTransitionBase>();
			list6 = m_DicReg.Where((AnimatorTransitionBase t) => t.destinationState == m_DicReg[0].destinationState).ToList();
			m_DicReg = m_DicReg.Except(list6).ToList();
			list2.Add(list6);
		}
		for (int num = 0; num < array2.Length; num++)
		{
			for (int num2 = 0; num2 < array2[num].Item2.Count; num2++)
			{
				PopThread(array2[num].Item2[num2], array2[num].Item1);
			}
		}
		for (int num3 = 0; num3 < list.Count; num3++)
		{
			MoveThread(list[num3]);
		}
		for (int num4 = 0; num4 < list2.Count; num4++)
		{
			ComputeThread(list2[num4]);
		}
		Selection.objects = Selection.objects.Concat(tokenReg).ToArray();
		EditorUtility.SetDirty(ActiveController());
		void ComputeThread(List<AnimatorTransitionBase> t)
		{
			_003C_003Ec__DisplayClass413_2 _003C_003Ec__DisplayClass413_ = new _003C_003Ec__DisplayClass413_2();
			_003C_003Ec__DisplayClass413_._TokenizerReg = ActiveStateMachine().AddEntryTransition(t[0].destinationState);
			EditorUtility.CopySerialized(t[0], _003C_003Ec__DisplayClass413_._TokenizerReg);
			ActiveStateMachine().RemoveEntryTransition((AnimatorTransition)t[0]);
			for (int j = 1; j < t.Count; j++)
			{
				t[j].conditions.ForEach(_003C_003Ec__DisplayClass413_.CountThread);
				ActiveStateMachine().RemoveEntryTransition((AnimatorTransition)t[j]);
			}
			tokenReg.Add(_003C_003Ec__DisplayClass413_._TokenizerReg);
		}
		void MoveThread(List<AnimatorStateTransition> t)
		{
			_003C_003Ec__DisplayClass413_3 _003C_003Ec__DisplayClass413_ = new _003C_003Ec__DisplayClass413_3();
			_003C_003Ec__DisplayClass413_._ComparatorReg = ActiveStateMachine().AddAnyStateTransition(t[0].destinationState);
			EditorUtility.CopySerialized(t[0], _003C_003Ec__DisplayClass413_._ComparatorReg);
			ActiveStateMachine().RemoveAnyStateTransition(t[0]);
			for (int j = 1; j < t.Count; j++)
			{
				t[j].conditions.ForEach(_003C_003Ec__DisplayClass413_.DisableThread);
				ActiveStateMachine().RemoveAnyStateTransition(t[j]);
			}
			tokenReg.Add(_003C_003Ec__DisplayClass413_._ComparatorReg);
		}
		void PopThread(List<AnimatorStateTransition> t, AnimatorState s)
		{
			_003C_003Ec__DisplayClass413_1 _003C_003Ec__DisplayClass413_ = new _003C_003Ec__DisplayClass413_1();
			if (t.Count == 1)
			{
				tokenReg.Add(t[0]);
			}
			else
			{
				_003C_003Ec__DisplayClass413_._ParamReg = CloneTransitionAsset(t[0]);
				s.RemoveTransition(t[0]);
				for (int j = 1; j < t.Count; j++)
				{
					t[j].conditions.ForEach(_003C_003Ec__DisplayClass413_.CancelThread);
					s.RemoveTransition(t[j]);
				}
				s.AddTransition(_003C_003Ec__DisplayClass413_._ParamReg);
				tokenReg.Add(_003C_003Ec__DisplayClass413_._ParamReg);
			}
		}
	}

	private static AnimatorStateTransition CloneTransitionAsset<T>(T value) where T : AnimatorTransitionBase
	{
		AnimatorStateTransition animatorStateTransition = new AnimatorStateTransition();
		EditorUtility.CopySerialized(value, animatorStateTransition);
		Undo.RegisterCreatedObjectUndo(animatorStateTransition, "DuplicatedTransition");
		AssetDatabase.AddObjectToAsset(animatorStateTransition, AssetDatabase.GetAssetPath(value));
		animatorStateTransition.hideFlags = value.hideFlags;
		return animatorStateTransition;
	}

	private static void CopyTransitionData<T>(T spec, T cust) where T : AnimatorTransitionBase
	{
		if (spec.GetType() == cust.GetType())
		{
			EditorUtility.CopySerialized(spec, cust);
			return;
		}
		cust.isExit = spec.isExit;
		cust.mute = spec.mute;
		cust.name = spec.name;
		cust.solo = spec.solo;
		cust.destinationState = spec.destinationState;
		cust.destinationStateMachine = spec.destinationStateMachine;
		cust.conditions = spec.conditions;
	}

	private static AnimatorStateTransition CloneAsAnyStateTransition<T>(T i) where T : AnimatorTransitionBase
	{
		AnimatorStateTransition animatorStateTransition = RootStateMachine().AddAnyStateTransition(i.destinationState);
		EditorUtility.CopySerialized(i, animatorStateTransition);
		animatorStateTransition.hideFlags = i.hideFlags;
		return animatorStateTransition;
	}

	private static AnimatorTransitionBase CloneAsEntryTransition(AnimatorTransitionBase reference)
	{
		AnimatorTransitionBase animatorTransitionBase = ActiveStateMachine().AddEntryTransition(reference.destinationState);
		EditorUtility.CopySerialized(reference, animatorTransitionBase);
		return animatorTransitionBase;
	}

	private static void CopyTransitionSettings(AnimatorStateTransition reference, AnimatorStateTransition col)
	{
		AnimatorCondition[] conditions = col.conditions;
		AnimatorStateMachine destinationStateMachine = col.destinationStateMachine;
		AnimatorState destinationState = col.destinationState;
		bool isExit = col.isExit;
		string text = col.name;
		EditorUtility.CopySerialized(reference, col);
		col.conditions = conditions;
		col.destinationStateMachine = destinationStateMachine;
		col.destinationState = destinationState;
		col.isExit = isExit;
		col.name = text;
		EditorUtility.SetDirty(col);
	}

	private static void CopyStateTransitionSettings(AnimatorTransitionBase key, AnimatorTransitionBase map)
	{
		if (key is AnimatorStateTransition reference && map is AnimatorStateTransition col)
		{
			CopyTransitionSettings(reference, col);
		}
	}

	private static void ToggleSelectAllTransitions()
	{
		if (selectedStateTransitions.Count != 0)
		{
			Selection.objects = Selection.objects.Where((UnityEngine.Object o) => !(o is AnimatorStateTransition)).ToArray();
			return;
		}
		List<AnimatorStateTransition> valReg = new List<AnimatorStateTransition>();
		ActiveStateMachine().ForEachState(delegate(AnimatorState s)
		{
			valReg.AddRange(s.transitions);
		}, requiresc: false);
		valReg.AddRange(RootStateMachine().anyStateTransitions.Where(delegate(AnimatorStateTransition t)
		{
			_003C_003Ec__DisplayClass420_1 _003C_003Ec__DisplayClass420_ = new _003C_003Ec__DisplayClass420_1();
			_003C_003Ec__DisplayClass420_._ValueReg = t;
			return ActiveStateMachine().states.Any(_003C_003Ec__DisplayClass420_.QueryThread);
		}));
		Selection.objects = Selection.objects.Concat(valReg).ToArray();
	}

	private static void SelectOutTransitions()
	{
		List<AnimatorTransitionBase> list = new List<AnimatorTransitionBase>();
		foreach (AnimatorState selectedState in selectedStates)
		{
			list.AddRange(selectedState.transitions);
		}
		if (entryNodeSelected)
		{
			list.AddRange(ActiveStateMachine().entryTransitions);
		}
		if (anyStateNodeSelected)
		{
			list.AddRange(ActiveStateMachine().anyStateTransitions);
		}
		Selection.objects = Selection.objects.Concat(list).ToArray();
	}

	private static void SelectInTransitions()
	{
		List<AnimatorTransitionBase> list = new List<AnimatorTransitionBase>();
		ChildAnimatorState[] states = ActiveStateMachine().states;
		foreach (ChildAnimatorState childAnimatorState in states)
		{
			list.AddRange(childAnimatorState.state.transitions.Where((AnimatorStateTransition t) => selectedStates.Contains(t.destinationState) || (exitNodeSelected && t.isExit)));
		}
		Selection.objects = Selection.objects.Concat(list).ToArray();
	}

	private static void SelectSharedTransitions()
	{
		List<AnimatorTransitionBase> list = new List<AnimatorTransitionBase>();
		foreach (AnimatorState selectedState in selectedStates)
		{
			AnimatorStateTransition[] transitions = selectedState.transitions;
			foreach (AnimatorStateTransition animatorStateTransition in transitions)
			{
				if (selectedStates.Contains(animatorStateTransition.destinationState) || (animatorStateTransition.destinationState == null && exitNodeSelected))
				{
					list.Add(animatorStateTransition);
				}
			}
		}
		if (anyStateNodeSelected)
		{
			list.AddRange(ActiveStateMachine().anyStateTransitions.Where((AnimatorStateTransition t) => selectedStates.Contains(t.destinationState)));
		}
		if (entryNodeSelected)
		{
			list.AddRange(ActiveStateMachine().entryTransitions.Where((AnimatorTransition t) => selectedStates.Contains(t.destinationState)));
		}
		Selection.objects = Selection.objects.Concat(list).ToArray();
	}

	private static void RebuildTransitionInspector()
	{
		SerializedObject serializedObject;
		if (focusedTransition.transition != null)
		{
			serializedObject = new SerializedObject(focusedTransition.transition);
		}
		else if (selectedStateTransitions.Count <= 0)
		{
			serializedObject = mixedValueTransitionSerialized;
		}
		else
		{
			UnityEngine.Object[] objs = selectedStateTransitions.ToArray();
			serializedObject = new SerializedObject(objs);
		}
		transitionInspectorSerialized = serializedObject;
	}

	private static void ToggleReplaceTransitionsDefault()
	{
		replaceTransitionsDefault = !replaceTransitionsDefault;
	}

	private static void ToggleRedirectTransitionsMode()
	{
		redirectTransitionsMode = !redirectTransitionsMode;
		if (!redirectTransitionsMode)
		{
			ApplyRedirectTransitions();
			return;
		}
		replicateTransitionsMode = false;
		makeMultipleTransitionsMode = false;
	}

	private static void ApplyRedirectTransitions()
	{
		if (selectedStates.Count <= 0 && !exitNodeSelected)
		{
			return;
		}
		bool flag = replaceTransitions;
		foreach (AnimatorGraphReflection.TransitionEditionInfo pendingTransitionEdit in pendingTransitionEdits)
		{
			foreach (AnimatorState selectedState in selectedStates)
			{
				switch (pendingTransitionEdit.sourceType)
				{
				case AnimatorGraphReflection.GraphNodeRef.NodeType.state:
				{
					AnimatorStateTransition animatorStateTransition = CloneTransitionAsset(pendingTransitionEdit.stateTransition);
					animatorStateTransition.isExit = false;
					animatorStateTransition.destinationState = selectedState;
					pendingTransitionEdit.sourceState.AddTransition(animatorStateTransition);
					break;
				}
				case AnimatorGraphReflection.GraphNodeRef.NodeType.any:
					flag = true;
					CloneAsAnyStateTransition(pendingTransitionEdit.stateTransition).destinationState = selectedState;
					break;
				case AnimatorGraphReflection.GraphNodeRef.NodeType.entry:
					CloneAsEntryTransition(pendingTransitionEdit.transition).destinationState = selectedState;
					break;
				}
			}
			if (exitNodeSelected && pendingTransitionEdit.sourceType == AnimatorGraphReflection.GraphNodeRef.NodeType.state)
			{
				AnimatorStateTransition animatorStateTransition2 = CloneTransitionAsset(pendingTransitionEdit.stateTransition);
				animatorStateTransition2.isExit = true;
				animatorStateTransition2.destinationState = null;
				pendingTransitionEdit.sourceState.AddTransition(animatorStateTransition2);
			}
		}
		if (replaceTransitions)
		{
			foreach (AnimatorGraphReflection.TransitionEditionInfo pendingTransitionEdit2 in pendingTransitionEdits)
			{
				switch (pendingTransitionEdit2.sourceType)
				{
				case AnimatorGraphReflection.GraphNodeRef.NodeType.state:
					pendingTransitionEdit2.sourceState.RemoveTransition(pendingTransitionEdit2.stateTransition);
					break;
				case AnimatorGraphReflection.GraphNodeRef.NodeType.entry:
					pendingTransitionEdit2.sourceStateMachine.RemoveEntryTransition((AnimatorTransition)pendingTransitionEdit2.transition);
					break;
				case AnimatorGraphReflection.GraphNodeRef.NodeType.any:
					RootStateMachine().RemoveAnyStateTransition(pendingTransitionEdit2.stateTransition);
					break;
				}
			}
		}
		if (flag)
		{
			RefreshGraph();
		}
	}

	private static void ReverseTransitions()
	{
		if (selectedTransitionEdits.Count > 0)
		{
			List<UnityEngine.Object> list = new List<UnityEngine.Object>();
			foreach (AnimatorGraphReflection.TransitionEditionInfo selectedTransitionEdit in selectedTransitionEdits)
			{
				if (selectedTransitionEdit.sourceType != AnimatorGraphReflection.GraphNodeRef.NodeType.state)
				{
					continue;
				}
				AnimatorStateTransition stateTransition = selectedTransitionEdit.stateTransition;
				if (!stateTransition.destinationState)
				{
					return;
				}
				AnimatorStateTransition animatorStateTransition = new AnimatorStateTransition();
				EditorUtility.CopySerialized(stateTransition, animatorStateTransition);
				animatorStateTransition.destinationState = selectedTransitionEdit.sourceState;
				if ((bool)EditorSettings.GetInstance().autoReverseModes)
				{
					AnimatorCondition[] conditions = animatorStateTransition.conditions;
					for (int i = 0; i < conditions.Length; i++)
					{
						conditions[i] = InvertCondition(conditions[i], reverseModifiesValues);
					}
					animatorStateTransition.conditions = conditions;
				}
				Undo.RegisterCreatedObjectUndo(animatorStateTransition, "ReversedTransitions");
				Undo.RecordObject(stateTransition.destinationState, "ReversedTransitions");
				AssetDatabase.AddObjectToAsset(animatorStateTransition, ActiveController());
				animatorStateTransition.hideFlags = stateTransition.hideFlags;
				stateTransition.destinationState.AddTransition(animatorStateTransition);
				list.Add(animatorStateTransition);
				if (replaceTransitions)
				{
					Undo.RecordObject(selectedTransitionEdit.sourceState, "ReversedTransitions");
					selectedTransitionEdit.sourceState.RemoveTransition(selectedTransitionEdit.stateTransition);
					RefreshGraph();
				}
			}
			if (list.Count > 0)
			{
				Selection.objects = list.ToArray();
			}
		}
		EditorUtility.SetDirty(ActiveController());
	}

	private static void ToggleReplicateTransitionsMode()
	{
		replicateTransitionsMode = !replicateTransitionsMode;
		if (!replicateTransitionsMode)
		{
			ApplyReplicateTransitions();
			return;
		}
		redirectTransitionsMode = false;
		makeMultipleTransitionsMode = false;
	}

	private static void ApplyReplicateTransitions()
	{
		pendingTransitionEdits?.ForEach(delegate(AnimatorGraphReflection.TransitionEditionInfo t)
		{
			_003C_003Ec__DisplayClass430_0 _003C_003Ec__DisplayClass430_ = new _003C_003Ec__DisplayClass430_0();
			_003C_003Ec__DisplayClass430_.m_MerchantReg = t;
			EditorUtils.ForEach(selectedStates, _003C_003Ec__DisplayClass430_.AddThread);
			if (anyStateNodeSelected && !_003C_003Ec__DisplayClass430_.m_MerchantReg.transition.IsExitOrDangling())
			{
				CopyTransitionData(_003C_003Ec__DisplayClass430_.m_MerchantReg.transition, ActiveStateMachine().AddAnyStateTransition((AnimatorState)null));
			}
			if (entryNodeSelected && !_003C_003Ec__DisplayClass430_.m_MerchantReg.transition.IsExitOrDangling())
			{
				CopyTransitionData(_003C_003Ec__DisplayClass430_.m_MerchantReg.transition, ActiveStateMachine().AddEntryTransition((AnimatorState)null));
			}
			if (replaceTransitions)
			{
				_003C_003Ec__DisplayClass430_.m_MerchantReg.Remove();
			}
		});
		if (anyStateNodeSelected || replaceTransitions)
		{
			RebuildGraph(wantfirst: false);
		}
	}

	private static void ConvertFromToAnyStateTransitions()
	{
		HashSet<UnityEngine.Object> authenticationReg = new HashSet<UnityEngine.Object>();
		EditorUtils.ForEach(selectedStateTransitions, delegate(AnimatorStateTransition sel)
		{
			if (sel.destinationState != null || sel.destinationStateMachine != null)
			{
				if (!RootStateMachine().anyStateTransitions.Any((AnimatorStateTransition t) => t == sel))
				{
					authenticationReg.Add(CloneAsAnyStateTransition(sel));
					for (int num = 0; num < ActiveStateMachine().states.Length; num++)
					{
						if (ActiveStateMachine().states[num].state.transitions.Any((AnimatorStateTransition t) => t == sel))
						{
							Undo.RecordObject(ActiveStateMachine().states[num].state, "Make AnyTransition");
							ActiveStateMachine().states[num].state.RemoveTransition(sel);
							break;
						}
					}
				}
				else
				{
					ActiveStateMachine().states.ForEach(delegate(ChildAnimatorState c)
					{
						if (c.state != sel.destinationState || (c.state == sel.destinationState && sel.canTransitionToSelf))
						{
							AnimatorStateTransition animatorStateTransition = CloneTransitionAsset(sel);
							authenticationReg.Add(animatorStateTransition);
							c.state.AddTransition(animatorStateTransition);
						}
					});
					_ = RootStateMachine().anyStateTransitions;
					Undo.RecordObject(RootStateMachine(), "Remove AnyTransition");
					RootStateMachine().RemoveAnyStateTransition(sel);
				}
			}
		});
		Selection.objects = authenticationReg.ToArray();
	}

	private static void SplitTransitionsByCondition()
	{
		List<AnimatorTransitionBase> _ComposerReg = new List<AnimatorTransitionBase>();
		if (!HasFocusedTransition())
		{
			(AnimatorState, List<AnimatorStateTransition>)[] array = GroupTransitionsBySourceState(selectedStateTransitions);
			List<AnimatorStateTransition> list = FilterAnyStateTransitions(selectedStateTransitions);
			List<AnimatorTransitionBase> list2 = FilterEntryTransitions(selectedTransitions);
			if (selectedTransitionEdits.Count > 0)
			{
				for (int i = 0; i < array.Length; i++)
				{
					AnimatorState item = array[i].Item1;
					List<AnimatorStateTransition> item2 = array[i].Item2;
					new List<AnimatorStateTransition>();
					for (int j = 0; j < item2.Count; j++)
					{
						if (selectedStateTransitions.Contains(item2[j]))
						{
							StartThread(item2[j], item);
						}
					}
				}
				for (int k = 0; k < list.Count; k++)
				{
					DefineThread(list[k]);
				}
				for (int l = 0; l < list2.Count; l++)
				{
					VisitThread(list2[l]);
				}
			}
		}
		else
		{
			int num = 0;
			if (!ActiveStateMachine().entryTransitions.Contains(focusedTransition.transition))
			{
				if (ActiveStateMachine().anyStateTransitions.Contains(focusedTransition.transition))
				{
					num = 2;
				}
			}
			else
			{
				num = 1;
			}
			AnimatorState s = null;
			if (num == 0)
			{
				s = ActiveStateMachine().states.First((ChildAnimatorState c) => c.state.transitions.Contains(focusedTransition.transition)).state;
			}
			switch (num)
			{
			case 0:
				StartThread((AnimatorStateTransition)focusedTransition.transition, s);
				break;
			case 1:
				VisitThread(focusedTransition.transition);
				break;
			case 2:
				DefineThread((AnimatorStateTransition)focusedTransition.transition);
				break;
			}
		}
		Selection.objects = Selection.objects.Concat(_ComposerReg).ToArray();
		EditorUtility.SetDirty(ActiveController());
		void DefineThread(AnimatorStateTransition t)
		{
			if (t.conditions.Length != 0)
			{
				t.conditions.ForEach(delegate(AnimatorCondition c)
				{
					AnimatorTransitionBase animatorTransitionBase = ActiveStateMachine().AddAnyStateTransition(t.destinationState);
					EditorUtility.CopySerialized(t, animatorTransitionBase);
					animatorTransitionBase.conditions = new AnimatorCondition[1] { c };
					_ComposerReg.Add(animatorTransitionBase);
				});
				ActiveStateMachine().RemoveAnyStateTransition(t);
			}
		}
		void StartThread(AnimatorStateTransition t, AnimatorState animatorState)
		{
			if (t.conditions.Length != 0)
			{
				t.conditions.ForEach(delegate(AnimatorCondition c)
				{
					AnimatorStateTransition animatorStateTransition = CloneTransitionAsset(t);
					animatorStateTransition.conditions = new AnimatorCondition[1] { c };
					animatorState.AddTransition(animatorStateTransition);
					_ComposerReg.Add(animatorStateTransition);
				});
				animatorState.RemoveTransition(t);
			}
		}
		void VisitThread(AnimatorTransitionBase t)
		{
			if (t.conditions.Length != 0)
			{
				t.conditions.ForEach(delegate(AnimatorCondition c)
				{
					AnimatorTransitionBase animatorTransitionBase = ActiveStateMachine().AddEntryTransition(t.destinationState);
					EditorUtility.CopySerializedManagedFieldsOnly(t, animatorTransitionBase);
					animatorTransitionBase.conditions = new AnimatorCondition[1] { c };
					_ComposerReg.Add(animatorTransitionBase);
				});
				ActiveStateMachine().RemoveEntryTransition((AnimatorTransition)t);
			}
		}
	}

	private static AnimatorConditionMode InvertMode(AnimatorConditionMode reference)
	{
		return reference switch
		{
			AnimatorConditionMode.If => AnimatorConditionMode.IfNot,
			AnimatorConditionMode.IfNot => AnimatorConditionMode.If,
			AnimatorConditionMode.Greater => AnimatorConditionMode.Less,
			AnimatorConditionMode.Equals => AnimatorConditionMode.NotEqual,
			AnimatorConditionMode.NotEqual => AnimatorConditionMode.Equals,
			_ => AnimatorConditionMode.Greater,
		};
	}

	private static AnimatorCondition InvertConditionUsingSettings(AnimatorCondition reference)
	{
		return InvertCondition(reference, (bool)EditorSettings.GetInstance().reverseModifiesValues ^ Event.current.control);
	}

	private static AnimatorCondition InvertCondition(AnimatorCondition config, bool excludeord)
	{
		AnimatorCondition result = config;
		result.mode = InvertMode(config.mode);
		if (excludeord)
		{
			bool flag = config.mode == AnimatorConditionMode.Greater;
			bool flag2 = config.mode == AnimatorConditionMode.Less;
			if (flag || flag2)
			{
				int second;
				UnityEngine.AnimatorControllerParameter animatorControllerParameter = FindParameter(config.parameter, out second);
				if (animatorControllerParameter != null)
				{
					if (animatorControllerParameter.type == UnityEngine.AnimatorControllerParameterType.Int)
					{
						if (flag)
						{
							result.threshold += 1f;
						}
						else
						{
							result.threshold -= 1f;
						}
					}
					else if (!flag)
					{
						result.threshold -= 0.008f;
					}
					else
					{
						result.threshold += 0.008f;
					}
				}
			}
		}
		return result;
	}

	[SpecialName]
	private static EditorWindow GetAnimationWindow()
	{
		if (animationWindow == null)
		{
			UnityEngine.Object[] array = Resources.FindObjectsOfTypeAll(animationWindowType);
			if (array.Length == 0)
			{
				return null;
			}
			animationWindow = array[0] as EditorWindow;
		}
		return animationWindow;
	}

	[SpecialName]
	private static object GetAnimationWindowState()
	{
		if (GetAnimationWindow() == null)
		{
			return null;
		}
		return animationWindowStateProperty.GetValue(GetAnimationWindow());
	}

	[SpecialName]
	private static AnimationClip GetActiveAnimationClip()
	{
		if (GetAnimationWindowState() != null)
		{
			return (AnimationClip)activeAnimationClipProperty.GetValue(GetAnimationWindowState());
		}
		return null;
	}

	[SpecialName]
	private static void SetActiveAnimationClip(AnimationClip init)
	{
		if (GetAnimationWindowState() != null)
		{
			activeAnimationClipProperty.SetValue(GetAnimationWindowState(), init);
		}
	}

	[SpecialName]
	private static GameObject GetCurrentAnimationRoot()
	{
		return GetAnimationRootGameObject();
	}

	private static GameObject GetAnimationRootGameObject(bool checklast = true)
	{
		if (!(overrideAnimationRoot != null))
		{
			if (!overrideAnimationController)
			{
				return (GameObject)activeRootGameObjectProperty.GetValue(GetAnimationWindowState());
			}
			return null;
		}
		return overrideAnimationRoot;
	}

	[SpecialName]
	private static GameObject GetPreviewRoot()
	{
		if (previewRoot == null)
		{
			SetPreviewRoot(new GameObject("OverrideGameObject")
			{
				hideFlags = (HideFlags.HideInHierarchy | HideFlags.HideInInspector | HideFlags.DontSaveInEditor | HideFlags.DontSaveInBuild)
			});
			previewAnimator = GetPreviewRoot().AddComponent<Animator>();
		}
		return previewRoot;
	}

	[SpecialName]
	private static void SetPreviewRoot(GameObject ident)
	{
		previewRoot = ident;
	}

	[SpecialName]
	private static Animator GetPreviewAnimator()
	{
		if (previewAnimator == null)
		{
			previewAnimator = GetPreviewRoot().GetComponent<Animator>();
		}
		return previewAnimator;
	}

	[SpecialName]
	private static void SetOverrideAnimationController(UnityEditor.Animations.AnimatorController first)
	{
		if (!(first == overrideAnimationController))
		{
			if (first != null)
			{
				forceGameObjectSelectionUpdate = true;
				GetPreviewAnimator().runtimeAnimatorController = first;
				animationWindowType.GetAnyMethod("EditGameObjectInternal").Invoke(Resources.FindObjectsOfTypeAll(animationWindowType)[0], new object[2]
				{
					GetPreviewRoot(),
					null
				});
				forceGameObjectSelectionUpdate = false;
			}
			else if (GetPreviewRoot() != null)
			{
				UnityEngine.Object.DestroyImmediate(GetPreviewRoot());
			}
			overrideAnimationController = first;
		}
	}

	internal static void PrimeAnimationWindowReflection()
	{
		animationWindowType = EditorUtils.RequireQualifiedType("UnityEditor.AnimationWindow, UnityEditor, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null");
		animationWindowStateType = EditorUtils.RequireQualifiedType("UnityEditorInternal.AnimationWindowState, UnityEditor, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null");
		animationWindowHierarchyGUIType = EditorUtils.RequireQualifiedType("UnityEditorInternal.AnimationWindowHierarchyGUI, UnityEditor, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null");
		animEditorType = EditorUtils.RequireQualifiedType("UnityEditor.AnimEditor, UnityEditor, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null");
		animationWindowSelectionItemType = EditorUtils.RequireQualifiedType("UnityEditorInternal.AnimationWindowSelectionItem, UnityEditor, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null");
		animationWindowControlType = EditorUtils.RequireQualifiedType("UnityEditorInternal.AnimationWindowControl, UnityEditor, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null");
		hierarchyNodeBindingField = EditorUtils.RequireQualifiedType("UnityEditorInternal.AnimationWindowHierarchyNode, UnityEditor, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null").GetField("binding", BindingFlags.Instance | BindingFlags.Public);
		animationWindowStateProperty = animationWindowType.GetAnyProperty("state");
		activeAnimationClipProperty = animationWindowStateType.GetAnyProperty("activeAnimationClip");
		activeRootGameObjectProperty = animationWindowStateType.GetAnyProperty("activeRootGameObject");
		activeGameObjectProperty = animationWindowStateType.GetAnyProperty("activeGameObject");
		activeScriptableObjectProperty = animationWindowStateType.GetAnyProperty("activeScriptableObject");
		playControlsOnGUIMethod = animEditorType.GetAnyMethod("PlayControlsOnGUI");
	}

	internal static void ApplyAnimationWindowFieldsPatch()
	{
		if (Event.current.type != EventType.Layout)
		{
			HarmonyPatchManager.ApplyDeferredPatch("AnimationWindowFieldsPatch");
		}
	}

	internal static void PatchAnimationWindow()
	{
		HarmonyPatchManager.RegisterDeferredPatch("AnimationWindowFieldsPatch", animationWindowType, "OnGUI", HarmonyPatchManager.MethodOf(ApplyAnimationWindowFieldsPatch), animEditorType, "TabSelectionOnGUI", HarmonyPatchManager.MethodOf((Func<bool>)PlayControlsOnGUIPrefix));
		HarmonyPatchManager.PatchByName(animationWindowType, "ShouldUpdateGameObjectSelection", HarmonyPatchManager.MethodOf<bool, bool>(ShouldUpdateGameObjectSelectionPrefix));
		HarmonyPatchManager.PatchByName(animationWindowType, "ShouldUpdateSelection", HarmonyPatchManager.MethodOf((Func<bool>)ShouldUpdateAnimationSelectionPrefix));
		HarmonyPatchManager.PatchByName(animationWindowControlType, "get_canPlay", HarmonyPatchManager.MethodOf((Func<bool>)InterruptIfOverridingControllerPrefix));
		HarmonyPatchManager.PatchByName(animationWindowControlType, "get_canPreview", HarmonyPatchManager.MethodOf((Func<bool>)InterruptIfOverridingControllerPrefix));
		HarmonyPatchManager.PatchByName(animationWindowControlType, "get_canRecord", HarmonyPatchManager.MethodOf((Func<bool>)InterruptIfOverridingControllerPrefix));
		HarmonyPatchManager.PatchByName(animationWindowSelectionItemType, "GetEditorCurveValueType", HarmonyPatchManager.MethodOf(GetEditorCurveValueTypePrefix), HarmonyPatchManager.MethodOf(GetEditorCurveValueTypePost));
		HarmonyPatchManager.PatchByName(animationWindowSelectionItemType, "get_rootGameObject", HarmonyPatchManager.MethodOf<GameObject, bool>(AnimationWindowSelectionItemGetRootGameObjectPrefix));
		HarmonyPatchManager.PatchByName("UnityEditorInternal.AddCurvesPopupHierarchyDataSource, UnityEditor, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null", "FetchData", HarmonyPatchManager.MethodOf(CurvesPopupFetchDataPrefix), HarmonyPatchManager.MethodOf(CurvesPopupFetchDataPost));
		HarmonyPatchManager.PatchByName(animationWindowHierarchyGUIType, "DoNodeGUI", HarmonyPatchManager.MethodOf<Rect, TreeViewItem>(AnimationWindowHierarchyNodeGUIPrefix), HarmonyPatchManager.MethodOf<Rect>(AnimationWindowHierarchyNodeGUIPost));
		HarmonyPatchManager.PatchByName(animationWindowHierarchyGUIType, "GenerateMenu", null, HarmonyPatchManager.MethodOf<GenericMenu, List<object>>(AnimationWindowHierarchyGUIGenerateMenuPost));
		HarmonyPatchManager.PatchByName(animationWindowHierarchyGUIType, "DoAddCurveButton", null, HarmonyPatchManager.MethodOf<Rect>(AnimationWindowDoAddCurveButtonPost));
	}

	private static bool PlayControlsOnGUIPrefix()
	{
		if ((bool)EditorSettings.GetInstance().aw_active && (bool)EditorSettings.GetInstance().aw_enableOverride)
		{
			using (new GUIDisabledScope(iskey: false))
			{
				if (!(overrideAnimationController == null))
				{
					SetOverrideAnimationController((UnityEditor.Animations.AnimatorController)EditorGUILayout.ObjectField(overrideAnimationController, typeof(UnityEditor.Animations.AnimatorController), true));
					if ((bool)overrideAnimationController)
					{
						EditorUtils.OverlayLabel("Controller", iscfg: true, 80f + (float)overrideAnimationController.name.Length * 6.5f, 20f, isivk3: false);
					}
				}
				else
				{
					SetOverrideAnimationController(null);
					GUILayout.Label("[Override Controller]", EditorUtils.styles().noteLeft, GUILayout.MinWidth(1f), GUILayout.ExpandWidth(expand: false));
					Rect lastRect = GUILayoutUtility.GetLastRect();
					if (EditorUtils.ClickArea(lastRect))
					{
						EditorUtils.ShowObjectPicker(overrideAnimationController, typeof(UnityEditor.Animations.AnimatorController), null, null, loaddef3: true, null, null, delegate(UnityEngine.Object o)
						{
							SetOverrideAnimationController((UnityEditor.Animations.AnimatorController)o);
						});
					}
					EditorUtils.HandleMultiDragAndDrop(lastRect, delegate(IEnumerable<UnityEditor.Animations.AnimatorController> o)
					{
						UnityEditor.Animations.AnimatorController[] source = (o as UnityEditor.Animations.AnimatorController[]) ?? o.ToArray();
						if (source.Any())
						{
							SetOverrideAnimationController(source.First());
						}
					});
				}
				if (!(overrideAnimationRoot == null))
				{
					overrideAnimationRoot = (GameObject)EditorGUILayout.ObjectField(overrideAnimationRoot, typeof(GameObject), true);
					if ((bool)overrideAnimationRoot)
					{
						EditorUtils.OverlayLabel("Root", iscfg: true, 50f + (float)overrideAnimationRoot.name.Length * 6.5f, 20f, isivk3: false);
					}
				}
				else
				{
					overrideAnimationRoot = null;
					GUILayout.Label("[Override Root]", EditorUtils.styles().noteLeft, GUILayout.MinWidth(1f), GUILayout.ExpandWidth(expand: false));
					Rect lastRect2 = GUILayoutUtility.GetLastRect();
					if (EditorUtils.ClickArea(lastRect2))
					{
						EditorUtils.ShowObjectPicker(overrideAnimationRoot, typeof(GameObject), null, null, loaddef3: true, null, null, delegate(UnityEngine.Object o)
						{
							overrideAnimationRoot = (GameObject)o;
						});
					}
					EditorUtils.HandleMultiDragAndDrop(lastRect2, delegate(IEnumerable<GameObject> o)
					{
						GameObject[] source = (o as GameObject[]) ?? o.ToArray();
						if (source.Any())
						{
							overrideAnimationRoot = source.First();
						}
					});
				}
			}
			return true;
		}
		return true;
	}

	private static void AnimationWindowHierarchyGUIGenerateMenuPost(ref GenericMenu __result, List<object> interactedNodes)
	{
		contextMenu = __result;
		propertyEditingMenuAllowed = true;
		interactedHierarchyNodes = interactedNodes;
	}

	private static void AnimationWindowHierarchyNodeGUIPrefix(Rect rect, TreeViewItem node)
	{
		if (!EditorSettings.GetInstance().aw_active || !EditorSettings.GetInstance().aw_enablePropertyEditing || node == null)
		{
			return;
		}
		EditorCurveBinding? _AttributeReg = (EditorCurveBinding?)hierarchyNodeBindingField.GetValue(node);
		if (!_AttributeReg.HasValue)
		{
			return;
		}
		GameObject fieldReg = GetCurrentAnimationRoot();
		if (fieldReg == null)
		{
			return;
		}
		EditorUtils.HandleDragAndDrop(rect, delegate(GameObject o)
		{
			AnimationClip activeAnimationClip = GetActiveAnimationClip();
			if (!(fieldReg == null))
			{
				if (o.transform.IsChildOf(fieldReg.transform) || !(o != fieldReg))
				{
					string text = AnimationUtility.CalculateTransformPath(o.transform, fieldReg.transform);
					if (!(text == _AttributeReg.Value.path))
					{
						EditorCurveBinding value = _AttributeReg.Value;
						value.path = text;
						ModifyCurveBinding(activeAnimationClip, _AttributeReg.Value, value);
					}
				}
				else
				{
					Log(o.name + " is not a child of " + fieldReg.name, CustomLogType.Warning);
				}
			}
		});
	}

	private static void AnimationWindowHierarchyNodeGUIPost(Rect rect)
	{
		if (!EditorSettings.GetInstance().aw_active || !EditorSettings.GetInstance().aw_enablePropertyEditing || !propertyEditingMenuAllowed)
		{
			return;
		}
		propertyEditingMenuAllowed = false;
		rect.y += 60f;
		rect.x += Event.current.mousePosition.x;
		EditorCurveBinding[] array;
		try
		{
			AnimationClip clientReg = GetActiveAnimationClip();
			array = (from n in interactedHierarchyNodes
				where ((TreeViewItem)n).children.IsNullOrEmpty()
				select (EditorCurveBinding)hierarchyNodeBindingField.GetValue(n) into b
				where (b.isPPtrCurve && !AnimationUtility.GetObjectReferenceCurve(clientReg, b).IsNullOrEmpty()) || !AnimationUtility.GetEditorCurve(clientReg, b).keys.IsNullOrEmpty()
				select b).ToArray();
		}
		catch (Exception exception)
		{
			UnityEngine.Debug.LogException(exception);
			return;
		}
		if (array.Length != 0)
		{
			AddBindingContextMenuItems(contextMenu, rect, array);
			contextMenu.ShowAsContext();
		}
	}

	private static void AddBindingContextMenuItems(GenericMenu last, Rect token, EditorCurveBinding[] temp)
	{
		EditorCurveBinding configReg = temp[0];
		bool num = temp.Any((EditorCurveBinding b) => b.type != configReg.type);
		last.AddSeparator("");
		if (num)
		{
			last.AddDisabledItem("Set Property Name".ToContent());
		}
		else
		{
			last.AddItem(new GUIContent("Set Property Name"), on: false, delegate
			{
				string[] array = GetAnimatablePropertyNames(configReg.type);
				if (GetCurrentAnimationRoot() != null && configReg.type.Is<Renderer>())
				{
					Transform transform = GetCurrentAnimationRoot().transform.Find(configReg.path);
					if (transform != null)
					{
						IEnumerable<string> second = transform.GetComponents<Renderer>().SelectMany(_003C_003Ec.watcherInitializer.CancelObserver).Select(_003C_003Ec.watcherInitializer.CountObserver)
							.SelectMany(GetShaderPropertyNames)
							.Distinct();
						array = array.Concat(second).ToArray();
					}
				}
				DreadScripts.ControllerEditor.SearchablePickerPopup<string> searchablePickerPopup = new DreadScripts.ControllerEditor.SearchablePickerPopup<string>("Property Name", array, _003C_003Ec.watcherInitializer.DisableObserver, delegate(int i, string s)
				{
					foreach (EditorCurveBinding item in temp.Distinct())
					{
						ModifyCurveBinding(GetActiveAnimationClip(), item, new EditorCurveBinding
						{
							type = item.type,
							path = item.path,
							propertyName = s
						});
					}
				});
				searchablePickerPopup.EnableSearch(_003C_003Ec.watcherInitializer.InsertObserver);
				searchablePickerPopup.Show(token);
			});
		}
		last.AddItem("Set Type".ToContent(), on: false, delegate
		{
			GameObject animationRootGameObject = GetAnimationRootGameObject(checklast: false);
			IEnumerable<Type> enumerable = null;
			if (animationRootGameObject != null)
			{
				GameObject gameObject = (string.IsNullOrEmpty(configReg.path) ? animationRootGameObject : animationRootGameObject.transform.Find(configReg.path)?.gameObject);
				if (gameObject != null)
				{
					enumerable = new Type[1] { typeof(GameObject) }.Concat(gameObject.GetComponents<Component>().Select(_003C_003Ec.watcherInitializer.RestartObserver)).Where(_003C_003Ec.watcherInitializer.QueryObserver).Distinct();
				}
			}
			if (enumerable == null)
			{
				enumerable = componentTypes.Where(HasAnimatableProperties);
			}
			DreadScripts.ControllerEditor.SearchablePickerPopup<Type> searchablePickerPopup = new DreadScripts.ControllerEditor.SearchablePickerPopup<Type>("Type", enumerable, _003C_003Ec.watcherInitializer.AddObserver, delegate(int i, Type t)
			{
				string[] animatablePropertyNames = GetAnimatablePropertyNames(t);
				if (animatablePropertyNames.Length == 0)
				{
					Log(t.Name + " has no animatable properties.");
					return;
				}
				using IEnumerator<EditorCurveBinding> enumerator = temp.Distinct().GetEnumerator();
				while (enumerator.MoveNext())
				{
					_003C_003Ec__DisplayClass483_1 _003C_003Ec__DisplayClass483_ = new _003C_003Ec__DisplayClass483_1();
					_003C_003Ec__DisplayClass483_.parserReg = enumerator.Current;
					ModifyCurveBinding(GetActiveAnimationClip(), _003C_003Ec__DisplayClass483_.parserReg, new EditorCurveBinding
					{
						type = t,
						path = _003C_003Ec__DisplayClass483_.parserReg.path,
						propertyName = (animatablePropertyNames.FirstOrDefault(_003C_003Ec__DisplayClass483_.MapThread) ?? animatablePropertyNames[0])
					});
				}
			});
			searchablePickerPopup.SetExtraData(_003C_003Ec.watcherInitializer.InvokeObserver);
			searchablePickerPopup.EnableSearch(_003C_003Ec.watcherInitializer.FindObserver);
			searchablePickerPopup.Show(new Rect(token));
		});
	}

	private static void AnimationWindowDoAddCurveButtonPost(Rect rect)
	{
		if (!EditorSettings.GetInstance().aw_active || !EditorSettings.GetInstance().aw_enableGameObjectDND)
		{
			return;
		}
		GameObject m_ItemReg = GetCurrentAnimationRoot();
		AnimationClip m_ManagerReg = GetActiveAnimationClip();
		if (m_ItemReg == null || m_ManagerReg == null)
		{
			return;
		}
		Transform _SpecificationReg = m_ItemReg.transform;
		float num = (rect.width - 230f) / 2f;
		Rect spec = new Rect(rect.xMin + num, rect.yMin + 10f, rect.width - num * 2f, rect.height - 20f);
		EditorUtils.AddLinkCursor(spec);
		rect = new Rect(0f, spec.y + spec.height + 4f, rect.width, EditorGUIUtility.singleLineHeight * 2f);
		Rect rect2 = new Rect(rect);
		rect2.height = 14f;
		Rect rect3 = rect2;
		using (new GUIDisabledScope(m_ItemReg == null))
		{
			GUI.Label(rect3, "[Drag & Drop GameObjects]", EditorUtils.styles().noteCenter);
			EditorUtils.HandleMultiDragAndDrop(rect, delegate(IEnumerable<GameObject> enu)
			{
				EditorCurveBinding[] curveBindings = AnimationUtility.GetCurveBindings(m_ManagerReg);
				Undo.RecordObject(m_ManagerReg, "[CE] Add Curve");
				foreach (GameObject item in enu)
				{
					if (!Log(item.name + " is not a child of " + m_ItemReg.name, CustomLogType.Warning, !item.transform.IsChildOf(_SpecificationReg) && item != m_ItemReg))
					{
						string path = AnimationUtility.CalculateTransformPath(item.transform, m_ItemReg.transform);
						EditorCurveBinding tag = new EditorCurveBinding
						{
							type = typeof(GameObject),
							path = path,
							propertyName = "m_IsActive"
						};
						EditorCurveBinding editorCurveBinding = tag;
						if (!Log("Matching binding already exists!", CustomLogType.Warning, curveBindings.TryFindMatchingBinding(editorCurveBinding, out tag)))
						{
							int num2 = (item.activeSelf ? 1 : 0);
							AnimationUtility.SetEditorCurve(GetActiveAnimationClip(), editorCurveBinding, new AnimationCurve(new Keyframe(0f, num2), new Keyframe(1f / m_ManagerReg.frameRate, num2)));
						}
					}
				}
				EditorUtility.SetDirty(m_ManagerReg);
			});
		}
	}

	private static void ModifyCurveBinding(AnimationClip setup, EditorCurveBinding pol, EditorCurveBinding util)
	{
		if (pol == util)
		{
			return;
		}
		Undo.RecordObject(setup, "[CE] Modify Binding");
		if (pol.isPPtrCurve)
		{
			EditorCurveBinding editorCurveBinding = AnimationUtility.GetObjectReferenceCurveBindings(setup).FirstOrDefault((EditorCurveBinding b) => b.path == util.path && b.propertyName == util.propertyName && b.type == util.type);
			ObjectReferenceKeyframe[] array = ((editorCurveBinding != default(EditorCurveBinding)) ? AnimationUtility.GetObjectReferenceCurve(setup, editorCurveBinding) : null);
			Log("Caution! Merging with pre-existing property.", CustomLogType.Warning, array != null && (bool)EditorSettings.GetInstance().aw_warnPropertyMerge);
			ObjectReferenceKeyframe[] array2 = AnimationUtility.GetObjectReferenceCurve(setup, pol);
			AnimationUtility.SetObjectReferenceCurve(setup, pol, null);
			if (array != null)
			{
				array2 = (from f in array2.Concat(array)
					group f by f.time into g
					select g.First()).ToArray();
			}
			AnimationUtility.SetObjectReferenceCurve(setup, util, array2);
			return;
		}
		EditorCurveBinding editorCurveBinding2 = AnimationUtility.GetCurveBindings(setup).FirstOrDefault((EditorCurveBinding b) => b.path == util.path && b.propertyName == util.propertyName && b.type == util.type);
		AnimationCurve animationCurve = ((editorCurveBinding2 != default(EditorCurveBinding)) ? AnimationUtility.GetEditorCurve(setup, editorCurveBinding2) : null);
		Log("Caution! Merging with pre-existing property.", CustomLogType.Warning, animationCurve != null && (bool)EditorSettings.GetInstance().aw_warnPropertyMerge);
		AnimationCurve animationCurve2 = AnimationUtility.GetEditorCurve(setup, pol);
		AnimationUtility.SetEditorCurve(setup, pol, null);
		if (animationCurve != null)
		{
			animationCurve2 = new AnimationCurve((from k in animationCurve2.keys.Concat(animationCurve.keys)
				group k by k.time into g
				select g.First()).ToArray());
		}
		AnimationUtility.SetEditorCurve(setup, util, animationCurve2);
	}

	private static bool InterruptIfOverridingControllerPrefix()
	{
		return overrideAnimationController == null;
	}

	private static bool ShouldUpdateAnimationSelectionPrefix()
	{
		return !overrideAnimationController;
	}

	private static void GetEditorCurveValueTypePost()
	{
		overrideAnimationRootActive = false;
	}

	private static void CurvesPopupFetchDataPost()
	{
		overrideAnimationRootActive = false;
	}

	private static void GetEditorCurveValueTypePrefix()
	{
		overrideAnimationRootActive = overrideAnimationRoot;
	}

	private static void CurvesPopupFetchDataPrefix()
	{
		overrideAnimationRootActive = overrideAnimationRoot;
	}

	private static bool ShouldUpdateGameObjectSelectionPrefix(ref bool __result)
	{
		if (forceGameObjectSelectionUpdate)
		{
			__result = true;
			return false;
		}
		return !overrideAnimationController;
	}

	private static bool AnimationWindowSelectionItemGetRootGameObjectPrefix(ref GameObject __result)
	{
		if (overrideAnimationRootActive)
		{
			__result = overrideAnimationRoot;
			return false;
		}
		return true;
	}

	private static void PrimeGraphStyleReflection()
	{
		graphGUIType = EditorUtils.RequireQualifiedType("UnityEditor.Graphs.GraphGUI, UnityEditor.Graphs, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null");
		graphEdgeType = EditorUtils.RequireQualifiedType("UnityEditor.Graphs.Edge, UnityEditor.Graphs, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null");
		graphStylesType = EditorUtils.RequireQualifiedType("UnityEditor.Graphs.Styles, UnityEditor.Graphs, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null");
	}

	private static void PatchEdgeAndGridGUI()
	{
		HarmonyPatchManager.PatchByName(edgeGUIPatchType, "get_selectedEdgeColor", HarmonyPatchManager.MethodOf<Color, bool>(SelectedTransitionColorPrefix));
		HarmonyPatchManager.PatchByName(edgeGUIPatchType, "get_defaultTransitionColor", HarmonyPatchManager.MethodOf<Color, bool>(EntryTransitionColorPrefix));
		HarmonyPatchManager.PatchByName(edgeGUIPatchType, "get_selectorTransitionColor", HarmonyPatchManager.MethodOf<Color, bool>(BaseTransitionColorPrefix));
		Type type = EditorUtils.RequireQualifiedType("UnityEditor.Graphs.Slot, UnityEditor.Graphs, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null");
		HarmonyPatchManager.PatchConstructor(graphEdgeType.GetConstructor(new Type[2] { type, type }), null, HarmonyPatchManager.MethodOf<Edge>(EdgeConstructorPost));
		HarmonyPatchManager.PatchByName(graphGUIType, "get_gridMajorColor", HarmonyPatchManager.MethodOf<Color, bool>(GraphGUIMajorGridColorPrefix));
		HarmonyPatchManager.PatchByName(graphGUIType, "get_gridMinorColor", HarmonyPatchManager.MethodOf<Color, bool>(GraphGUIMinorGridColorPrefix));
		HarmonyPatchManager.PatchByName(edgeGUIPatchType, "DrawArrows", HarmonyPatchManager.MethodOf<Vector3[]>(DrawArrowsPrefix));
		HarmonyPatchManager.PatchByParameterType(graphType, typeof(bool), "AddNode", null, HarmonyPatchManager.MethodOf<Node>(AddNodePost));
	}

	private static bool SelectedTransitionColorPrefix(ref Color __result)
	{
		if ((bool)EditorSettings.GetInstance().cosmeticTransitionsActive)
		{
			__result = EditorSettings.GetInstance().selectedTransitionColor.GetValue();
			return false;
		}
		return true;
	}

	private static bool EntryTransitionColorPrefix(ref Color __result)
	{
		__result = EditorSettings.GetInstance().entryTransitionColor.GetValue();
		return !EditorSettings.GetInstance().cosmeticTransitionsActive;
	}

	private static bool BaseTransitionColorPrefix(ref Color __result)
	{
		__result = EditorSettings.GetInstance().baseTransitionColor.GetValue();
		return !EditorSettings.GetInstance().cosmeticTransitionsActive;
	}

	private static void EdgeConstructorPost(Edge __instance)
	{
		if ((bool)EditorSettings.GetInstance().cosmeticTransitionsActive)
		{
			__instance.color = EditorSettings.GetInstance().normalTransitionColor.GetValue();
		}
	}

	private static void AddNodePost(Node node)
	{
	}

	private static void DrawArrowsPrefix(ref Vector3[] edgePoints)
	{
		if (!animatingSelectedEdges && !arrowLerpEnabled)
		{
			return;
		}
		Vector3 vector = edgePoints[0];
		Vector3 vector2 = edgePoints[1];
		Vector3 vector3 = vector2 - vector;
		if (!(vector3.magnitude <= 1f))
		{
			Vector2 targetNodeEdgePoint = GetTargetNodeEdgePoint(vector, vector2);
			float magnitude = vector3.magnitude;
			float num = Vector2.Distance(targetNodeEdgePoint, vector2);
			float num2 = EditorSettings.GetInstance().arrowLerpRatio.GetValue();
			if (animatingSelectedEdges && animatedEdgeArrowPoints.Contains(vector2))
			{
				repaintGraphRequested = true;
				float num3 = Mathf.Repeat((float)EditorApplication.timeSinceStartup / 2f, 1f);
				num2 = ((num3 > 1f) ? Mathf.Lerp(1f, -1f, num3 - 1f) : Mathf.Lerp(-1f, 1f, num3));
			}
			edgePoints[1] = vector2 + vector3 * num2 - vector3 * (num / magnitude) * 2f * num2;
		}
	}

	public static Vector2 GetTargetNodeEdgePoint(Vector2 asset, Vector2 map)
	{
		Vector2 vector = new Vector2(asset.x, asset.y);
		Vector2 vector2 = new Vector2(map.x, map.y);
		Vector2 to = vector2 - vector;
		float num = Vector2.SignedAngle(Vector3.up, to);
		Vector2 state;
		Vector2 attr;
		if (!(num <= -78.69f) && num < 78.69f)
		{
			state = vector2 + new Vector2(-100f, -20f);
			attr = vector2 + new Vector2(100f, -20f);
		}
		else
		{
			float num2 = num;
			if (num2 > 78.69f && !(num2 >= 101.31f))
			{
				state = vector2 + new Vector2(100f, 20f);
				attr = vector2 + new Vector2(100f, -20f);
			}
			else
			{
				float num3 = num;
				if (!(num3 <= 101.31f) || num3 < -101.31f)
				{
					state = vector2 + new Vector2(100f, 20f);
					attr = vector2 + new Vector2(-100f, 20f);
				}
				else
				{
					float num4 = num;
					if (num4 < -78.69f && !(num4 <= -101.31f))
					{
						state = vector2 + new Vector2(-100f, -20f);
						attr = vector2 + new Vector2(-100f, 20f);
					}
					else
					{
						state = vector2 + new Vector2(-100f, -20f);
						attr = vector2 + new Vector2(100f, -20f);
					}
				}
			}
		}
		TryIntersectLines(vector, vector2, state, attr, out var ident);
		return ident;
	}

	public static bool TryIntersectLines(Vector2 reference, Vector2 visitor, Vector2 state, Vector2 attr2, out Vector2 ident3)
	{
		ident3 = Vector2.zero;
		Vector2 normalized = (visitor - reference).normalized;
		Vector2 normalized2 = (attr2 - state).normalized;
		if (Mathf.Abs(Vector2.Dot(normalized, Vector2.Perpendicular(normalized2))) < Mathf.Epsilon)
		{
			return false;
		}
		float num = Vector2.Dot(state - reference, Vector2.Perpendicular(normalized2)) / Vector2.Dot(normalized, Vector2.Perpendicular(normalized2));
		ident3 = reference + num * normalized;
		return true;
	}

	private static bool GraphGUIMajorGridColorPrefix(ref Color __result)
	{
		if (!EditorSettings.GetInstance().cosmeticGraphActive)
		{
			return true;
		}
		__result = (ControllerEditorWindow.IsProSkin() ? EditorSettings.GetInstance().gridMajorDarkColor : EditorSettings.GetInstance().gridMajorLightColor);
		return false;
	}

	private static bool GraphGUIMinorGridColorPrefix(ref Color __result)
	{
		if (!EditorSettings.GetInstance().cosmeticGraphActive)
		{
			return true;
		}
		__result = (ControllerEditorWindow.IsProSkin() ? EditorSettings.GetInstance().gridMinorDarkColor : EditorSettings.GetInstance().gridMinorLightColor);
		return false;
	}

	private static void ApplyGraphBackground()
	{
		try
		{
			if (GUI.skin == null)
			{
				return;
			}
		}
		catch
		{
			return;
		}
		if (graphBackgroundStyleField == null)
		{
			graphBackgroundStyleField = EditorUtils.RequireQualifiedType("UnityEditor.Graphs.Styles, UnityEditor.Graphs, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null").GetField("graphBackground", BindingFlags.Static | BindingFlags.Public);
		}
		bool flag = !EditorSettings.GetInstance().cosmeticGraphActive;
		GUIStyle gUIStyle = new GUIStyle();
		Texture2D value;
		if (!flag && (bool)EditorSettings.GetInstance().graphBackgroundIsTexture)
		{
			value = EditorSettings.GetInstance().graphBackgroundTexture.GetValue<Texture2D>();
		}
		else
		{
			if (graphBackgroundTexture == null)
			{
				graphBackgroundTexture = new Texture2D(1, 1);
			}
			graphBackgroundTexture.SetPixel(0, 0, (flag || !EditorSettings.GetInstance().cosmeticGraphActive) ? ((Color)EditorSettings.GetInstance().gridBackgroundColor.defaultValue) : ((Color)EditorSettings.GetInstance().gridBackgroundColor));
			graphBackgroundTexture.Apply();
			value = graphBackgroundTexture;
		}
		gUIStyle.normal.background = value;
		graphBackgroundStyleField.SetValue(null, gUIStyle);
	}

	private static void PrimeAnimatorToolReflection()
	{
		animatorControllerToolType = EditorUtils.RequireQualifiedType("UnityEditor.Graphs.AnimatorControllerTool, UnityEditor.Graphs, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null");
		graphType = EditorUtils.RequireQualifiedType("UnityEditor.Graphs.Graph, UnityEditor.Graphs, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null");
		blendTreeGraphGUIType = EditorUtils.RequireQualifiedType("UnityEditor.Graphs.AnimationBlendTree.GraphGUI, UnityEditor.Graphs, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null");
		stateMachineGraphGUIType = EditorUtils.RequireQualifiedType("UnityEditor.Graphs.AnimationStateMachine.GraphGUI, UnityEditor.Graphs, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null");
		stateMachineGraphType = EditorUtils.RequireQualifiedType("UnityEditor.Graphs.AnimationStateMachine.Graph, UnityEditor.Graphs, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null");
		edgeGUIType = EditorUtils.RequireQualifiedType("UnityEditor.Graphs.AnimationStateMachine.EdgeGUI, UnityEditor.Graphs, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null");
		rebuildGraphMethod = animatorControllerToolType.GetAnyMethod("RebuildGraph");
		addBreadCrumbMethod = animatorControllerToolType.GetAnyMethod("AddBreadCrumb");
		activeGraphGUIGetter = animatorControllerToolType.GetAnyMethod("get_activeGraphGUI");
		getEdgePointsMethod = edgeGUIType.GetAnyMethod("GetEdgePoints", new Type[1] { typeof(Edge) });
	}

	private static void PatchStateMachineGraphGUI()
	{
		HarmonyPatchManager.PatchByName(stateMachineGraphType, "SetStateMachines", HarmonyPatchManager.MethodOf<AnimatorStateMachine, AnimatorStateMachine, AnimatorStateMachine>(SetStateMachinesPost));
		HarmonyPatchManager.PatchByName(animatorControllerToolType, "DoGraphBottomBar", null, new Action<Rect>(GraphGUIBottomBarPost).Method);
		HarmonyPatchManager.PatchByName(stateMachineGraphGUIType, "OnGraphGUI", HarmonyPatchManager.MethodOf((Func<bool>)OnGraphGUIPrefix), HarmonyPatchManager.MethodOf(OnGraphGUIPost));
		HarmonyPatchManager.PatchByName(stateMachineGraphGUIType, "HandleObjectDragging", null, null, HarmonyPatchManager.MethodOf<IEnumerable<CodeInstruction>, IEnumerable<CodeInstruction>>(HandleObjectDraggingTranspiler));
		HarmonyPatchManager.PatchByName(stateMachineGraphGUIType, "HandleContextMenu", HarmonyPatchManager.MethodOf<object, bool, object>(GraphGUIContextMenuPrefix), HarmonyPatchManager.MethodOf<bool>(GraphGUIContextMenuPost));
	}

	private static void SetStateMachinesPost(AnimatorStateMachine stateMachine, AnimatorStateMachine parent, AnimatorStateMachine root)
	{
		SetActiveStateMachine(stateMachine);
		SetRootStateMachine(root);
		SyncCurrentController();
		ApplyGraphBackground();
	}

	private static bool OnGraphGUIPrefix()
	{
		insideGraphGui = true;
		if (dragAndDropPending)
		{
			DragAndDrop.visualMode = DragAndDropVisualMode.Generic;
		}
		dragAndDropPending = false;
		animatedEdgeArrowPoints.Clear();
		bool flag = EditorSettings.GetInstance().animateInboundEdges;
		bool flag2 = EditorSettings.GetInstance().animateOutboundEdges;
		bool flag3 = flag && flag2;
		arrowLerpEnabled = EditorSettings.GetInstance().arrowLerpRatio.GetValue() != 0f;
		animatingSelectedEdges = (flag || flag2) && !selectedNodes.IsNullOrEmpty();
		if (animatingSelectedEdges)
		{
			try
			{
				foreach (AnimatorGraphReflection.GraphNodeRef selectedNode in selectedNodes)
				{
					foreach (Vector3 item in (flag3 ? selectedNode.InputEdges().Concat(selectedNode.OutputEdges()) : (flag ? selectedNode.InputEdges() : selectedNode.OutputEdges())).Select((AnimatorGraphReflection.GraphEdgeRef e) => GetEdgePoints(e)[1]))
					{
						animatedEdgeArrowPoints.Add(item);
					}
				}
			}
			catch (Exception exception)
			{
				Selection.objects = null;
				UnityEngine.Debug.LogException(exception);
			}
		}
		return true;
	}

	private static void OnGraphGUIPost()
	{
		insideGraphGui = false;
	}

	private static void GraphGUIContextMenuPrefix(object __instance, out bool __state, object ___m_EdgeGUI)
	{
		__state = true;
		Event current = Event.current;
		switch (current.type)
		{
		case EventType.MouseDown:
			if ((current.control ^ (bool)EditorSettings.GetInstance().switchDoubleClick) && current.clickCount == 2)
			{
				Vector2 task = current.mousePosition + new Vector2(-100f, -20f);
				AnimatorState animatorState = ActiveStateMachine().AddState(EditorSettings.GetInstance().defaultState.name, task.RoundToNearest(10));
				ApplyDefaultStateSettings(animatorState);
				animatorState.motion = EditorSettings.GetInstance().defaultState.motion;
				current.Use();
			}
			break;
		case EventType.KeyDown:
			switch (current.keyCode)
			{
			case KeyCode.Escape:
				makeMultipleTransitionsMode = false;
				redirectTransitionsMode = false;
				replicateTransitionsMode = false;
				AnimatorGraphReflection.GraphAccessors.Tool()?.Repaint();
				break;
			case KeyCode.A:
				if (current.control)
				{
					if (!current.shift)
					{
						ToggleSelectAllStates();
					}
					else
					{
						ToggleSelectAllTransitions();
					}
					current.Use();
				}
				break;
			case KeyCode.Return:
			case KeyCode.KeypadEnter:
				if (replicateTransitionsMode)
				{
					ToggleReplicateTransitionsMode();
				}
				else if (!redirectTransitionsMode)
				{
					if (makeMultipleTransitionsMode)
					{
						ToggleMakeMultipleTransitionsMode();
					}
				}
				else
				{
					ToggleRedirectTransitionsMode();
				}
				AnimatorGraphReflection.GraphAccessors.Tool()?.Repaint();
				break;
			}
			break;
		case EventType.ContextClick:
			if ((hasPlainTransitionSelected || hasStateTransitionSelected) && findClosestEdgeMethod.Invoke(___m_EdgeGUI, null) != null)
			{
				__state = false;
				replaceTransitions = replaceTransitionsDefault ^ current.shift;
				reverseModifiesValues = (bool)EditorSettings.GetInstance().reverseModifiesValues ^ current.control;
				GenericMenu genericMenu = new GenericMenu();
				genericMenu.AddItem(new GUIContent("Reverse Transitions"), on: false, ReverseTransitions);
				genericMenu.AddItem(new GUIContent("Redirect Transitions"), redirectTransitionsMode, ToggleRedirectTransitionsMode);
				genericMenu.AddItem(new GUIContent("Replicate Transitions"), replicateTransitionsMode, ToggleReplicateTransitionsMode);
				genericMenu.AddItem(new GUIContent("From\\To Any Transition"), on: false, ConvertFromToAnyStateTransitions);
				genericMenu.AddSeparator(string.Empty);
				genericMenu.AddItem(new GUIContent("(Replacing)"), replaceTransitions, ToggleReplaceTransitionsDefault);
				genericMenu.ShowAsContext();
				current.Use();
			}
			break;
		}
	}

	private static void GraphGUIContextMenuPost(bool __state)
	{
		if (__state && Event.current.type == EventType.ContextClick)
		{
			contextMenu.AddSeparator(string.Empty);
			contextMenu.AddItem(new GUIContent(((selectedStateTransitions.Count > 0) ? "Deselect" : "Select") + " All Transitions"), on: false, ToggleSelectAllTransitions);
			contextMenu.AddItem(new GUIContent(((selectedStates.Count <= 0) ? "Select" : "Deselect") + " All States"), on: false, ToggleSelectAllStates);
			contextMenu.ShowAsContext();
		}
	}

	private static void GraphGUIBottomBarPost(Rect nameRect)
	{
		if (replicateTransitionsMode || redirectTransitionsMode || makeMultipleTransitionsMode)
		{
			Rect screenRect = new Rect(nameRect);
			screenRect.y -= screenRect.height + 5f;
			GUILayout.BeginArea(screenRect);
			using (new GUILayout.HorizontalScope(GUI.skin.box))
			{
				GUILayout.Label(replicateTransitionsMode ? "Replicating Transitions" : (redirectTransitionsMode ? "Redirecting Transitions" : "Making Transitions"), EditorUtils.styles().centeredBoldRichLabel);
			}
			GUILayout.EndArea();
		}
		if ((bool)ActiveController())
		{
			if (!EditorSettings.GetInstance().hasPingedController)
			{
				GUI.Label(nameRect, "Click to highlight Controller", EditorUtils.styles().noteLeft);
			}
			if (EditorUtils.ClickArea(nameRect))
			{
				EditorGUIUtility.PingObject(ActiveController());
				EditorSettings.GetInstance().hasPingedController.SetValue(excludeparam: true);
			}
		}
		if (frameLayerRequested)
		{
			frameLayerRequested = false;
			EditorWindow obj = AnimatorGraphReflection.GraphAccessors.Tool();
			animatorControllerToolType.GetMethod("FrameAutofit").Invoke(obj, Array.Empty<object>());
		}
		if (repaintGraphRequested)
		{
			repaintGraphRequested = false;
			AnimatorGraphReflection.GraphAccessors.Tool().Repaint();
		}
		if (rebuildGraphRequested)
		{
			rebuildGraphRequested = false;
			RefreshGraph();
		}
	}

	private static void RefreshGraph()
	{
		RebuildGraph(wantfirst: false);
	}

	private static void RebuildGraph(bool wantfirst)
	{
		EditorWindow editorWindow = AnimatorGraphReflection.GraphAccessors.Tool();
		if (editorWindow != null)
		{
			rebuildGraphMethod.Invoke(editorWindow, new object[1] { wantfirst });
		}
	}

	[SpecialName]
	private static string GetCategoryBaseName()
	{
		return EditorSettings.GetInstance().categoryBaseName;
	}

	[SpecialName]
	private static bool IsDefaultLayerView()
	{
		return layerViewType == LayerViewViewType.DefaultView;
	}

	[SpecialName]
	private static bool IsCategoryByNameView()
	{
		return layerViewType == LayerViewViewType.CategoryByName;
	}

	[SpecialName]
	private static bool IsCategoryByTagView()
	{
		return layerViewType == LayerViewViewType.CategoryByTag;
	}

	[SpecialName]
	private static float GetLayerElementHeight()
	{
		return EditorSettings.GetInstance().layerCompactView ? 20 : 40;
	}

	[SpecialName]
	private static ReorderableList GetActiveLayerList()
	{
		if (IsDefaultLayerView())
		{
			return unityLayerList;
		}
		return categoryLayerList;
	}

	[SpecialName]
	private static List<UnityEditor.Animations.AnimatorControllerLayer> GetUnityLayers()
	{
		return unityLayerList.list.Cast<UnityEditor.Animations.AnimatorControllerLayer>().ToList();
	}

	[SpecialName]
	private static string GetCategoryDelimiter()
	{
		return EditorSettings.GetInstance().categoryDelimiter;
	}

	private static void PrimeLayerControllerViewReflection()
	{
		layerControllerViewType = EditorUtils.RequireQualifiedType("UnityEditor.Graphs.LayerControllerView, UnityEditor.Graphs, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null");
		layerSettingsWindowType = EditorUtils.RequireQualifiedType("UnityEditor.Graphs.LayerSettingsWindow, UnityEditor.Graphs, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null");
		layerScrollField = layerControllerViewType.GetAnyField("m_LayerScroll");
		onRemoveLayerMethod = layerControllerViewType.GetAnyMethod("OnRemoveLayer");
		layerRenameEndMethod = layerControllerViewType.GetAnyMethod("RenameEnd");
		layerListField = layerControllerViewType.GetAnyField("m_LayerList");
		layerViewHostField = layerControllerViewType.GetAnyField("m_Host");
		keyboardHandlingMethod = layerControllerViewType.GetAnyMethod("KeyboardHandling");
		showAtPositionMethod = layerSettingsWindowType.GetAnyMethod("ShowAtPosition");
		toolAnimatorControllerField = animatorControllerToolType.GetAnyField("m_AnimatorController");
	}

	private static void PatchLayerView()
	{
		HarmonyPatchManager.PatchByName(layerControllerViewType, "OnToolbarGUI", HarmonyPatchManager.MethodOf(OnToolbarGUIPrefix), HarmonyPatchManager.MethodOf(OnToolbarGUIPost));
		HarmonyPatchManager.PatchByName(layerControllerViewType, "OnGUI", HarmonyPatchManager.MethodOf<Rect, bool>(LayerViewOnGUIPrefix), HarmonyPatchManager.MethodOf(LayerViewOnGUIPost));
		HarmonyPatchManager.PatchByName(layerControllerViewType, "Init", null, HarmonyPatchManager.MethodOf<object, ReorderableList>(LayerViewInitPost));
		HarmonyPatchManager.PatchByName(layerControllerViewType, "OnDrawLayer", HarmonyPatchManager.MethodOf<Rect, int, bool>(OnDrawLayerPrefix));
		HarmonyPatchManager.PatchByName(layerControllerViewType, "OnRemoveLayer", null, HarmonyPatchManager.MethodOf(RebuildLayerCategories));
		HarmonyPatchManager.PatchByName(layerControllerViewType, "RenameEnd", HarmonyPatchManager.MethodOf<string>(LayerViewRenameEndPrefix), HarmonyPatchManager.MethodOf<string>(LayerViewRenameEndPost));
		HarmonyPatchManager.PatchByName(layerControllerViewType, "OnSelectLayer", HarmonyPatchManager.MethodOf<int>(OnSelectLayerPrefix), HarmonyPatchManager.MethodOf<int>(OnSelectLayerPost));
		HarmonyPatchManager.PatchByName(layerControllerViewType, "ResetUI", null, null, HarmonyPatchManager.MethodOf<IEnumerable<CodeInstruction>, IEnumerable<CodeInstruction>>(LayerResetTranspiler));
		HarmonyPatchManager.PatchByName(animatorControllerToolType, "AddNewLayer", HarmonyPatchManager.MethodOf<object, bool>(AddNewLayerPrefix));
		HarmonyPatchManager.PatchByName(typeof(ReorderableList), "DoLayoutList", HarmonyPatchManager.MethodOf((Func<bool>)ShouldDrawUnityLayerList));
	}

	private static void OnToolbarGUIPrefix()
	{
		string text = layerViewType.ToString().Humanize();
		bool flag = EditorSettings.GetInstance().displayCategoryView;
		bool flag2 = EditorSettings.GetInstance().displayLayerCompactView;
		Rect var = GUILayoutUtility.GetLastRect().MoveRight(-10f).WithWidth(flag ? (text.CalcTextWidth() + 24f) : 0f)
			.WithHeight(20f);
		Rect rect = var.CollapseToRightEdge().WithWidth(flag2 ? 20 : 0);
		Rect item = rect.CollapseToRightEdge().WithWidth(20f);
		if (flag && GUI.Button(var, text.ToContent(), EditorStyles.toolbarDropDown))
		{
			ShowLayerViewTypeMenu();
		}
		if (flag2)
		{
			using (new GUIColorScope(GUIColorScope.ColoringType.FG, !EditorSettings.GetInstance().layerCompactView, Color.gray))
			{
				if (EditorUtils.Button(rect, new GUIContent(EditorUtils.contents().hamburgerMenu)
				{
					tooltip = "Compact View"
				}, EditorUtils.styles().paddedBox))
				{
					EditorSettings.GetInstance().layerCompactView.Toggle();
					RebuildLayerCategories();
				}
			}
		}
		if (!flag)
		{
			return;
		}
		using (new EditorGUI.DisabledScope(layerViewType == LayerViewViewType.DefaultView))
		{
			using (new GUIColorScope(GUIColorScope.ColoringType.FG, !EditorSettings.GetInstance().sortCategoryViewLayers, Color.gray))
			{
				if (EditorUtils.Button(item, EditorUtils.contents().sort, EditorUtils.styles().paddedBox))
				{
					EditorSettings.GetInstance().sortCategoryViewLayers.Toggle();
					RebuildLayerCategories();
				}
			}
		}
	}

	private static void OnToolbarGUIPost()
	{
		Rect rect = GUILayoutUtility.GetRect(20f, 18f);
		rect.x -= 1f;
		rect.y += 1f;
		if (rect.Contains(Event.current.mousePosition))
		{
			if (templateDropdownArmed)
			{
				templateDropdownArmed = false;
				RefreshLayerTemplates();
			}
		}
		else
		{
			templateDropdownArmed = true;
		}
		int num = EditorGUI.Popup(rect, -1, layerTemplateNames);
		switch (num)
		{
		case 0:
			ActiveController().AddLayer("New Layer", EditorSettings.GetInstance().defaultLayerWeight, EditorSettings.GetInstance().defaultLayerMask.GetValue<AvatarMask>());
			break;
		default:
			ShowTemplateParameterRenameWindow(layerTemplateControllers[num], ActiveController());
			break;
		case -1:
			break;
		}
	}

	private static void ShowLayerViewTypeMenu()
	{
		GenericMenu genericMenu = new GenericMenu();
		foreach (LayerViewViewType schemaReg in Enum.GetValues(typeof(LayerViewViewType)))
		{
			genericMenu.AddItem(schemaReg.ToString().Humanize().ToContent(tokenneeded: true), on: false, delegate
			{
				layerViewType = schemaReg;
				RebuildLayerCategories();
			});
		}
		genericMenu.ShowAsContext();
	}

	private static bool LayerViewOnGUIPrefix(Rect rect)
	{
		LayerViewViewType layerViewViewType = layerViewType;
		if (layerViewViewType != LayerViewViewType.DefaultView && (uint)(layerViewViewType - 1) <= 1u)
		{
			DrawLayerCategoryTabs();
			keyboardHandlingMethod.Invoke(GetLayerControllerView(), null);
			categoryLayerScroll = GUILayout.BeginScrollView(categoryLayerScroll);
			categoryLayerList.DoLayoutList();
			EditorGUILayout.HelpBox("Category view may have missing interactions or unhandled issues.", MessageType.None);
			GUILayout.EndScrollView();
			categoryViewDrewLayerList = true;
			return true;
		}
		categoryViewDrewLayerList = false;
		return true;
	}

	private static bool ShouldDrawUnityLayerList()
	{
		return !categoryViewDrewLayerList;
	}

	private static void LayerViewOnGUIPost()
	{
		categoryViewDrewLayerList = false;
	}

	private static void LayerViewInitPost(object __instance, ReorderableList ___m_LayerList)
	{
		layerControllerView = __instance;
		unityLayerList = ___m_LayerList;
		UpdateLayerElementHeight();
	}

	private static bool OnDrawLayerPrefix(ref Rect rect, ref int index)
	{
		if (unityLayerList == null)
		{
			return true;
		}
		UnityEditor.Animations.AnimatorControllerLayer animatorControllerLayer = unityLayerList.list[index] as UnityEditor.Animations.AnimatorControllerLayer;
		HandleLayerListInput(rect, index);
		if ((bool)EditorSettings.GetInstance().displayLayerIndex && IsDefaultLayerView())
		{
			Rect rect2 = rect.MoveRight(-20f).WithWidth(22f);
			if (!EditorSettings.GetInstance().layerCompactView)
			{
				rect2 = rect2.MoveDown(10f).ExpandDown(-10f);
			}
			else
			{
				EditorGUI.DrawRect(rect2 = rect2.WithWidth(18f), new Color(0.2f, 0.2f, 0.2f));
			}
			GUI.Label(rect2, index.ToString(), EditorUtils.styles().noteCenter);
		}
		if (animatorControllerLayer.stateMachine == null)
		{
			float x = 20f + animatorControllerLayer.name.CalcTextWidth();
			GUI.Label(new Rect(x, rect.yMin + 6f, 20f, 14f), new GUIContent(EditorUtils.contents().warning)
			{
				tooltip = "Statemachine is Null! This layer will cause issues!"
			});
		}
		if (!EditorSettings.GetInstance().layerCompactView)
		{
			return true;
		}
		if (layerRenameOverlay.IsRenaming() && layerRenameOverlay.UserData() == index && !layerRenameOverlay.IsWaitingForDelay())
		{
			if (rect.width >= 0f && !(rect.height < 0f))
			{
				rect.x -= 2f;
				layerRenameOverlay.EditFieldRect(rect);
			}
			if (!layerRenameOverlay.OnGUI())
			{
				layerRenameEndMethod.Invoke(GetLayerControllerView(), null);
			}
		}
		else
		{
			float num = ((index == 0) ? 1f : (IsLiveLinkEnabled() ? GetToolPreviewAnimator().GetLayerWeight(index) : animatorControllerLayer.defaultWeight));
			bool flag = num < 1f;
			bool flag2 = num == 0f;
			float num2 = (flag ? Mathf.Lerp(0.5f, 1f, num) : 1f);
			using (new GUIColorScope(GUIColorScope.ColoringType.FG, flag, new Color(num2, num2, num2)))
			{
				GUI.Label(rect, animatorControllerLayer.name, EditorStyles.label);
			}
			Rect res = rect;
			GUIStyle style = new GUIStyle(EditorStyles.miniBoldLabel)
			{
				margin = new RectOffset(),
				padding = new RectOffset(),
				alignment = TextAnchor.MiddleCenter
			};
			Rect rect3 = res.SliceRight(16f, isserv: true);
			if (EditorUtils.Button(rect3.MoveDown(2f), EditorUtils.contents().settingsGear, EditorUtils.styles().paddedBox))
			{
				showAtPositionMethod.Invoke(null, new object[4]
				{
					rect3,
					animatorControllerLayer,
					index,
					ActiveController()
				});
			}
			if (animatorControllerLayer.syncedLayerIndex >= 0)
			{
				bool syncedLayerAffectsTiming = animatorControllerLayer.syncedLayerAffectsTiming;
				GUI.Label(text: syncedLayerAffectsTiming ? "S+T" : "S", position: syncedLayerAffectsTiming ? res.SliceRight(28f, isserv: true) : res.SliceRight(14f, isserv: true), style: style);
			}
			if (animatorControllerLayer.iKPass)
			{
				GUI.Label(res.SliceRight(14f, isserv: true), "IK", style);
			}
			if (animatorControllerLayer.blendingMode == UnityEditor.Animations.AnimatorLayerBlendingMode.Additive)
			{
				GUI.Label(res.SliceRight(14f, isserv: true), "A", style);
			}
			if (!animatorControllerLayer.avatarMask.IsNull())
			{
				GUI.Label(res.SliceRight(14f, isserv: true), "M", style);
			}
			if (flag && !flag2)
			{
				GUI.Label(res.SliceRight(32f, isserv: true, 2f, isvisitor3: true).MoveDown(-1f), num.ToString("F2"), EditorUtils.styles().noteRight);
			}
			if (EditorUtils.DeletePressed())
			{
				DeleteContextLayer();
			}
		}
		return false;
	}

	private static void LayerViewRenameEndPrefix(out string __state)
	{
		if (layerRenameOverlay.Instance() == null && layerRenameOverlay.ResolveInstance() == null)
		{
			__state = "";
			return;
		}
		string text = layerRenameOverlay.OriginalName();
		string text2 = layerRenameOverlay.Name();
		__state = ((text2 != text) ? text2 : "");
	}

	private static void LayerViewRenameEndPost(string __state)
	{
		if (IsDefaultLayerView())
		{
			return;
		}
		if (!__state.IsNullOrEmpty() && IsCategoryByNameView())
		{
			RebuildLayerCategories();
			LayerPathNode layerPathNode = currentLayerCategory;
			currentLayerCategory = layerCategoryRoot.FindClosest(__state);
			if (layerPathNode != currentLayerCategory)
			{
				CreateCategoryLayerList();
				int num = currentLayerCategory.layers.FindIndex((LayerIndexEntry l) => l.layer.name == __state);
				if (num >= 0)
				{
					categoryLayerList.index = num;
				}
			}
		}
		categoryLayerList.GrabKeyboardFocus();
	}

	private static void HandleLayerListInput(Rect first, int cfgY)
	{
		Event m_ProxyReg = Event.current;
		bool flag = unityLayerList.HasKeyboardControl();
		if (!flag)
		{
			flag = categoryLayerList?.HasKeyboardControl() ?? false;
		}
		if (flag)
		{
			switch (m_ProxyReg.type)
			{
			case EventType.KeyDown:
				if (m_ProxyReg.keyCode != KeyCode.F2)
				{
					char character = m_ProxyReg.character;
					if (character == '\0')
					{
						break;
					}
					bool flag2;
					ReorderableList reorderableList = ((flag2 = layerViewType == LayerViewViewType.DefaultView) ? unityLayerList : categoryLayerList);
					int count = reorderableList.count;
					int num = -1;
					for (int i = 0; i < count; i++)
					{
						int num2 = (int)Mathf.Repeat(i + reorderableList.index + 1, count);
						if (char.ToLower(GetLayerAtListIndex(num2).name[0]) == character)
						{
							num = num2;
							break;
						}
					}
					if (num >= 0)
					{
						reorderableList.index = num;
						float y = (float)num * GetLayerElementHeight();
						layerScrollField.SetValue(GetLayerControllerView(), new Vector2(0f, y));
						if (!flag2)
						{
							categoryLayerScroll = new Vector2(0f, y);
						}
						m_ProxyReg.Use();
					}
				}
				else
				{
					m_ProxyReg.Use();
					int index = unityLayerList.index;
					string task = ((UnityEditor.Animations.AnimatorControllerLayer)unityLayerList.list[index]).name;
					layerRenameOverlay.BeginRename(task, index, 0.1f);
				}
				break;
			case EventType.ExecuteCommand:
				contextLayerIndex = unityLayerList.index;
				layerContextController = (UnityEditor.Animations.AnimatorController)toolAnimatorControllerField.GetValue(layerViewHostField.GetValue(GetLayerControllerView()));
				if (!(m_ProxyReg.commandName == "Copy"))
				{
					if (m_ProxyReg.commandName == "Paste")
					{
						m_ProxyReg.Use();
						PasteContextLayer();
					}
					else if (m_ProxyReg.commandName == "Duplicate")
					{
						m_ProxyReg.Use();
						DuplicateContextLayer();
					}
				}
				else
				{
					m_ProxyReg.Use();
					CopyContextLayer();
				}
				break;
			}
		}
		if (m_ProxyReg.type != EventType.MouseUp || m_ProxyReg.button != 1 || !first.Contains(m_ProxyReg.mousePosition))
		{
			return;
		}
		contextLayerIndex = cfgY;
		layerContextController = (UnityEditor.Animations.AnimatorController)toolAnimatorControllerField.GetValue(layerViewHostField.GetValue(GetLayerControllerView()));
		GenericMenu genericMenu = new GenericMenu();
		genericMenu.AddItem(new GUIContent("Delete"), on: false, DeleteContextLayer);
		genericMenu.AddItem(new GUIContent("Duplicate"), on: false, DuplicateContextLayer);
		genericMenu.AddItem(new GUIContent("Copy"), on: false, CopyContextLayer);
		genericMenu.AddItem(new GUIContent("Paste"), on: false, (copiedLayer != null) ? new GenericMenu.MenuFunction(PasteContextLayer) : null);
		genericMenu.AddSeparator("");
		UnityEditor.Animations.AnimatorControllerLayer structReg = GetSelectedLayer();
		string[] source = GetLayerCategoryTags(structReg).ToArray();
		if (categoryNames == null)
		{
			RefreshCategoryNames();
		}
		string[] array = categoryNames;
		foreach (string m_StateReg in array)
		{
			bool _GlobalReg = source.Contains(m_StateReg);
			genericMenu.AddItem(("Category Tag/" + m_StateReg).ToContent(tokenneeded: true), _GlobalReg, delegate
			{
				string text = "_category:" + m_StateReg;
				if (!_GlobalReg)
				{
					structReg.AddTag(text);
				}
				else
				{
					structReg.RemoveTag(text);
				}
				EditorUtility.SetDirty(ActiveController());
				RebuildLayerCategories();
			});
		}
		genericMenu.AddItem("Category Tag/[New Category]".ToContent(tokenneeded: true), on: false, delegate
		{
			QuickInputWindow quickInputWindow = QuickInputWindow.Create("New Category", EditorUtils.Args<QuickInputWindow.FieldType>(QuickInputWindow.FieldType.String), EditorUtils.Args<GUIContent>("Category Name".ToContent(tokenneeded: true)), delegate(object[] results)
			{
				structReg.AddTag("_category:" + (string)results[0]);
				RebuildLayerCategories();
			}, _003C_003Ec.watcherInitializer.ReadObserver);
			quickInputWindow.SetValue(0, EditorUtils.MakeNameUnique("New Category", categoryNames));
			quickInputWindow.ShowAt(m_ProxyReg.mousePosition);
		});
		genericMenu.AddSeparator("");
		if (contextLayerIndex == 0)
		{
			genericMenu.AddItem(new GUIContent("Build Cumulative Mask/From Masks"), on: false, BuildCumulativeMaskFromMasks);
			genericMenu.AddItem(new GUIContent("Build Cumulative Mask/From Layers/From Animator"), on: false, BuildCumulativeMaskFromAnimator);
			genericMenu.AddItem(new GUIContent("Build Cumulative Mask/From Layers/Generic"), on: false, BuildCumulativeMaskGeneric);
		}
		genericMenu.AddItem(new GUIContent("Build Mask/From Animator"), on: false, BuildLayerMaskFromAnimator);
		genericMenu.AddItem(new GUIContent("Build Mask/Generic"), on: false, BuildLayerMaskGeneric);
		genericMenu.ShowAsContext();
		categoryMenuMousePosition = Event.current.mousePosition;
		m_ProxyReg.Use();
	}

	private static void OnSelectLayerPrefix(out int __state)
	{
		__state = GetSelectedLayerIndex();
	}

	private static void OnSelectLayerPost(int __state)
	{
		if (__state != GetSelectedLayerIndex())
		{
			frameLayerRequested = EditorSettings.GetInstance().autoFrameLayer;
		}
	}

	private static bool AddNewLayerPrefix(object __instance)
	{
		UnityEditor.Animations.AnimatorController animatorController = (UnityEditor.Animations.AnimatorController)toolAnimatorControllerField.GetValue(__instance);
		string text = "New Layer";
		if (layerViewType == LayerViewViewType.CategoryByName && currentLayerCategory != layerCategoryRoot && currentLayerCategory.CategoryPath() != GetCategoryBaseName())
		{
			text = currentLayerCategory.CategoryPath() + GetCategoryDelimiter() + text;
		}
		text = animatorController.MakeUniqueLayerName(text);
		UnityEditor.Animations.AnimatorControllerLayer animatorControllerLayer = animatorController.AddLayer(text, EditorSettings.GetInstance().defaultLayerWeight, EditorSettings.GetInstance().defaultLayerMask.GetValue<AvatarMask>());
		animatorControllerToolType.GetAnyProperty("selectedLayerIndex").SetValue(__instance, animatorController.layers.Length - 1);
		object value = animatorControllerToolType.GetAnyField("m_LayerEditor").GetValue(__instance);
		layerScrollField.SetValue(value, new Vector2(0f, animatorController.layers.Length * 40));
		animatorControllerLayer.stateMachine.entryPosition = EditorSettings.GetInstance().defaultEntryPosition;
		animatorControllerLayer.stateMachine.anyStatePosition = EditorSettings.GetInstance().defaultAnyPosition;
		animatorControllerLayer.stateMachine.exitPosition = EditorSettings.GetInstance().defaultExitPosition;
		if (layerViewType == LayerViewViewType.CategoryByTag && currentLayerCategory != layerCategoryRoot && currentLayerCategory.CategoryPath() != GetCategoryBaseName())
		{
			animatorControllerLayer.AddTag("_category:" + currentLayerCategory.CategoryPath());
		}
		RebuildLayerCategories();
		return false;
	}

	private static IEnumerable<CodeInstruction> LayerResetTranspiler(IEnumerable<CodeInstruction> instructions)
	{
		List<CodeInstruction> list = instructions.ToList();
		int num = list.Count - 1;
		while (num > 1)
		{
			if (list[num].operand == null || !(list[num].opcode.Name == "stfld") || !(list[num].operand.ToString() == "UnityEngine.Vector2 m_LayerScroll"))
			{
				num--;
				continue;
			}
			list.RemoveRange(num - 2, 3);
			break;
		}
		return list.AsEnumerable();
	}

	private static void DeleteContextLayer()
	{
		onRemoveLayerMethod.Invoke(GetLayerControllerView(), new object[1] { contextLayerIndex });
	}

	private static void DuplicateContextLayer()
	{
		UnityEditor.Animations.AnimatorControllerLayer item = EditorUtils.CopyLayer(layerContextController.layers[contextLayerIndex], layerContextController);
		if (contextLayerIndex < layerContextController.layers.Length - 2)
		{
			UnityEditor.Animations.AnimatorControllerLayer[] array = layerContextController.layers;
			ArrayUtility.Insert(ref array, contextLayerIndex + 1, item);
			ArrayUtility.RemoveAt(ref array, array.Length - 1);
			layerContextController.layers = array;
		}
	}

	private static void CopyContextLayer()
	{
		copiedLayer = layerContextController.layers[contextLayerIndex];
	}

	private static void PasteContextLayer()
	{
		if (copiedLayer != null)
		{
			UnityEditor.Animations.AnimatorControllerLayer item = EditorUtils.CopyLayer(copiedLayer, layerContextController);
			if (contextLayerIndex < layerContextController.layers.Length - 2)
			{
				UnityEditor.Animations.AnimatorControllerLayer[] array = layerContextController.layers;
				ArrayUtility.Insert(ref array, contextLayerIndex + 1, item);
				ArrayUtility.RemoveAt(ref array, array.Length - 1);
				layerContextController.layers = array;
			}
		}
	}

	private static void BuildLayerMaskGeneric()
	{
		CreateLayerMask();
	}

	private static void BuildLayerMaskFromAnimator()
	{
		if (!ControllerEditorWindow.alwaysUseTargetAnimator || !ControllerEditorWindow.targetAnimator)
		{
			ShowAnimatorQuickInput(OnLayerMaskAnimatorChosen);
		}
		else
		{
			CreateLayerMask(ControllerEditorWindow.targetAnimator.transform);
		}
	}

	private static void OnLayerMaskAnimatorChosen(object[] ident)
	{
		if (!LogWarningIf(ident[0] == null, "No Animator was given!"))
		{
			ControllerEditorWindow.targetAnimator = (Animator)ident[0];
			ControllerEditorWindow.alwaysUseTargetAnimator = (bool)ident[2];
			CreateLayerMask(ControllerEditorWindow.targetAnimator.transform);
		}
	}

	private static void BuildCumulativeMaskGeneric()
	{
		CreateCumulativeMask(null);
	}

	private static void BuildCumulativeMaskFromMasks()
	{
		string text = string.Concat(EditorSettings.GetInstance().saveFolder, "/Generated Masks/", layerContextController.name);
		EditorUtils.EnsureDirectoryExists(text);
		AvatarMask avatarMask = EditorUtils.CreateBaseLayerMask(layerContextController);
		if ((bool)avatarMask)
		{
			AssetDatabase.CreateAsset(avatarMask, AssetDatabase.GenerateUniqueAssetPath(text + "/" + layerContextController.name + ".mask"));
			UnityEditor.Animations.AnimatorControllerLayer[] layers = layerContextController.layers;
			layers[0].avatarMask = avatarMask;
			layerContextController.layers = layers;
			EditorUtility.SetDirty(layerContextController);
		}
	}

	private static void BuildCumulativeMaskFromAnimator()
	{
		if (!ControllerEditorWindow.alwaysUseTargetAnimator || !ControllerEditorWindow.targetAnimator)
		{
			ShowAnimatorQuickInput(OnCumulativeMaskAnimatorChosen);
		}
		else
		{
			CreateCumulativeMask(ControllerEditorWindow.targetAnimator.transform);
		}
	}

	private static void OnCumulativeMaskAnimatorChosen(object[] v)
	{
		if (!LogWarningIf(v[0] == null, "No Animator was given!"))
		{
			ControllerEditorWindow.targetAnimator = (Animator)v[0];
			ControllerEditorWindow.alwaysUseTargetAnimator = (bool)v[2];
			CreateCumulativeMask(ControllerEditorWindow.targetAnimator.transform);
		}
	}

	private static void CreateLayerMask(Transform setup = null)
	{
		UnityEditor.Animations.AnimatorControllerLayer animatorControllerLayer = layerContextController.layers[contextLayerIndex];
		AvatarMask avatarMask = EditorUtils.CreateMaskForLayer(animatorControllerLayer, setup);
		string text = string.Concat(EditorSettings.GetInstance().saveFolder, "/Generated Masks/", layerContextController.name);
		EditorUtils.EnsureDirectoryExists(text);
		AssetDatabase.CreateAsset(avatarMask, AssetDatabase.GenerateUniqueAssetPath(text + "/" + animatorControllerLayer.name + ".mask"));
		UnityEditor.Animations.AnimatorControllerLayer[] layers = layerContextController.layers;
		layers[contextLayerIndex].avatarMask = avatarMask;
		layerContextController.layers = layers;
	}

	private static void CreateCumulativeMask(Transform task)
	{
		string text = string.Concat(EditorSettings.GetInstance().saveFolder, "/Generated Masks/", layerContextController.name);
		EditorUtils.EnsureDirectoryExists(text);
		AvatarMask avatarMask = EditorUtils.CreateCombinedMask(layerContextController, task);
		AssetDatabase.CreateAsset(avatarMask, AssetDatabase.GenerateUniqueAssetPath(text + "/" + layerContextController.name + ".mask"));
		UnityEditor.Animations.AnimatorControllerLayer[] layers = layerContextController.layers;
		layers[0].avatarMask = avatarMask;
		layerContextController.layers = layers;
		EditorUtility.SetDirty(layerContextController);
	}

	private static void RebuildLayerCategories()
	{
		RefreshCategoryNames();
		if (layerViewType == LayerViewViewType.DefaultView)
		{
			return;
		}
		try
		{
			if (ActiveController() == null)
			{
				return;
			}
			UnityEditor.Animations.AnimatorControllerLayer[] layers = ActiveController().layers;
			string text = currentLayerCategory?.CategoryPath();
			layerCategoryRoot = new LayerPathNode("Root", "Root");
			switch (layerViewType)
			{
			case LayerViewViewType.CategoryByTag:
			{
				for (int j = 0; j < layers.Length; j++)
				{
					UnityEditor.Animations.AnimatorControllerLayer animatorControllerLayer2 = layers[j];
					string[] array = GetLayerCategoryTags(animatorControllerLayer2).ToArray();
					if (!array.Any())
					{
						layerCategoryRoot.AddLayer(GetCategoryBaseName(), animatorControllerLayer2, j);
						continue;
					}
					string[] array2 = array;
					foreach (string text2 in array2)
					{
						layerCategoryRoot.AddLayer(text2 + GetCategoryDelimiter() + "DUMMY", animatorControllerLayer2, j);
					}
				}
				break;
			}
			case LayerViewViewType.CategoryByName:
			{
				for (int i = 0; i < layers.Length; i++)
				{
					UnityEditor.Animations.AnimatorControllerLayer animatorControllerLayer = layers[i];
					layerCategoryRoot.AddLayer(animatorControllerLayer.name, animatorControllerLayer, i);
				}
				break;
			}
			}
			Stack<LayerPathNode> stack = new Stack<LayerPathNode>();
			stack.Push(layerCategoryRoot);
			while (stack.Count > 0)
			{
				LayerPathNode layerPathNode = stack.Pop();
				foreach (LayerPathNode child in layerPathNode.children)
				{
					stack.Push(child);
				}
				layerPathNode.children.Sort((LayerPathNode c1, LayerPathNode c2) => string.Compare(c1.name, c2.name, StringComparison.Ordinal));
				if ((bool)EditorSettings.GetInstance().sortCategoryViewLayers)
				{
					layerPathNode.layers.Sort((LayerIndexEntry l1, LayerIndexEntry l2) => string.Compare(l1.layer.name, l2.layer.name, StringComparison.Ordinal));
				}
				LayerPathNode baseCategoryNode = layerPathNode.baseCategoryNode;
				if (baseCategoryNode != null)
				{
					layerPathNode.children.Remove(baseCategoryNode);
					layerPathNode.children.Add(baseCategoryNode);
				}
			}
			currentLayerCategory = (text.IsNullOrEmpty() ? layerCategoryRoot : (layerCategoryRoot.FindNode(text) ?? layerCategoryRoot));
			CreateCategoryLayerList();
		}
		catch (Exception exception)
		{
			UnityEngine.Debug.LogException(exception);
		}
		categoryLayerList.GrabKeyboardFocus();
	}

	private static void RefreshCategoryNames()
	{
		UnityEditor.Animations.AnimatorControllerLayer[] layers = ActiveController().layers;
		HashSet<string> hashSet = new HashSet<string>();
		foreach (string item in layers.SelectMany(GetLayerCategoryTags))
		{
			hashSet.Add(item);
		}
		categoryNames = hashSet.OrderBy((string n) => n).ToArray();
	}

	private static void DrawLayerCategoryTabs()
	{
		bool _ProducerReg = true;
		layerCategoryRoot?.WalkPath(currentLayerCategory.CategoryPath(), delegate(LayerPathNode c)
		{
			LayerPathNode[] array = c.children.Where(_003C_003Ec.watcherInitializer.AwakeObserver).ToArray();
			if (array.Length < 2)
			{
				return;
			}
			using (new GUILayout.HorizontalScope())
			{
				Rect def = EditorGUILayout.GetControlRect(false, 24f, GUIStyle.none, GUILayout.ExpandWidth(expand: true));
				if (!_ProducerReg)
				{
					def.y -= 4f;
				}
				_ProducerReg = false;
				float visitor = def.width / (float)array.Length;
				string[] array2 = SplitCategoryPath(currentLayerCategory.CategoryPath());
				LayerPathNode[] array3 = array;
				foreach (LayerPathNode layerPathNode in array3)
				{
					string[] array4 = SplitCategoryPath(layerPathNode.CategoryPath());
					bool skipcont;
					if (skipcont = array2.Length >= array4.Length)
					{
						int num = Mathf.Min(array2.Length, array4.Length);
						for (int j = 0; j < num; j++)
						{
							if (array2[j] != array4[j])
							{
								skipcont = false;
								break;
							}
						}
					}
					Rect var = def.SliceLeft(visitor, isfield: true);
					using (new GUIColorScope(GUIColorScope.ColoringType.BG, skipcont, EditorUtils.validColor, Color.gray))
					{
						if (EditorUtils.Button(var, layerPathNode.name, EditorStyles.toolbarButton))
						{
							if (currentLayerCategory != layerPathNode)
							{
								currentLayerCategory = layerPathNode;
							}
							else
							{
								int num2 = layerPathNode.CategoryPath().LastIndexOf(GetCategoryDelimiter(), StringComparison.Ordinal);
								currentLayerCategory = ((num2 > 0) ? (layerCategoryRoot.FindNode(layerPathNode.CategoryPath().Substring(0, num2)) ?? layerCategoryRoot) : layerCategoryRoot);
							}
							CreateCategoryLayerList();
							categoryLayerList.index = 0;
							SetSelectedLayerIndex(GetSelectedLayerListIndex(isreference: true));
						}
					}
				}
			}
		});
	}

	private static string[] SplitCategoryPath(string task)
	{
		return task.Split(EditorUtils.Args<string>(GetCategoryDelimiter()), StringSplitOptions.None);
	}

	private static void CreateCategoryLayerList()
	{
		object m_IteratorReg = GetLayerControllerView();
		if (m_IteratorReg == null)
		{
			return;
		}
		string _PublisherReg = ((categoryLayerList == null || !categoryLayerList.HasSelection()) ? "" : ((LayerIndexEntry)categoryLayerList.list[categoryLayerList.index]).layer.name);
		drawLayerCallback = ReflectThread<ReorderableList.ElementCallbackDelegate>("OnDrawLayer");
		selectLayerCallback = ReflectThread<ReorderableList.SelectCallbackDelegate>("OnSelectLayer");
		mouseUpLayerCallback = ReflectThread<ReorderableList.SelectCallbackDelegate>("OnMouseUpLayer");
		categoryLayerList = new ReorderableList(currentLayerCategory.layers, typeof(LayerIndexEntry), draggable: false, displayHeader: false, displayAddButton: false, displayRemoveButton: false)
		{
			drawElementBackgroundCallback = ReflectThread<ReorderableList.ElementCallbackDelegate>("OnDrawLayerBackground"),
			drawElementCallback = DrawCategoryLayerElement,
			onSelectCallback = OnCategoryLayerSelected,
			onMouseUpCallback = OnCategoryLayerMouseUp,
			showDefaultBackground = false,
			headerHeight = 0f,
			footerHeight = 0f,
			elementHeight = GetLayerElementHeight()
		};
		if (!_PublisherReg.IsNullOrEmpty())
		{
			int num = currentLayerCategory.layers.FindIndex((LayerIndexEntry l) => l.layer.name == _PublisherReg);
			if (num >= 0)
			{
				categoryLayerList.index = num;
			}
		}
		T ReflectThread<T>(string methodName) where T : Delegate
		{
			return (T)Delegate.CreateDelegate(typeof(T), m_IteratorReg, layerControllerViewType.GetAnyMethod(methodName));
		}
	}

	private static void DrawCategoryLayerElement(Rect last, int mean_cont, bool createrule, bool bool_0)
	{
		if (mean_cont.IsValidIndex(currentLayerCategory.layers))
		{
			int layerIndex = currentLayerCategory.layers[mean_cont].layerIndex;
			if (layerIndex.IsValidIndex(unityLayerList.list))
			{
				drawLayerCallback(last, layerIndex, bool_0, createrule);
			}
		}
	}

	private static void OnCategoryLayerSelected(ReorderableList res)
	{
		InvokeUnityLayerSelectCallback(selectLayerCallback);
	}

	private static void OnCategoryLayerMouseUp(ReorderableList i)
	{
		InvokeUnityLayerSelectCallback(mouseUpLayerCallback);
	}

	private static void InvokeUnityLayerSelectCallback(ReorderableList.SelectCallbackDelegate instance)
	{
		int selectedLayerListIndex = GetSelectedLayerListIndex(isreference: true);
		unityLayerList.index = selectedLayerListIndex;
		instance(unityLayerList);
	}

	private static UnityEditor.Animations.AnimatorControllerLayer GetSelectedLayer()
	{
		return GetLayerAtListIndex(GetSelectedLayerListIndex());
	}

	private static UnityEditor.Animations.AnimatorControllerLayer GetLayerAtListIndex(int sizelast)
	{
		if (!IsDefaultLayerView())
		{
			return currentLayerCategory.layers[sizelast].layer;
		}
		return (UnityEditor.Animations.AnimatorControllerLayer)unityLayerList.list[sizelast];
	}

	private static int GetSelectedLayerListIndex(bool isreference = false)
	{
		if (layerViewType == LayerViewViewType.DefaultView)
		{
			return unityLayerList.index;
		}
		if (!isreference)
		{
			return categoryLayerList.index;
		}
		if (categoryLayerList.index.IsValidIndex(categoryLayerList.list))
		{
			return currentLayerCategory.layers[categoryLayerList.index].layerIndex;
		}
		return -1;
	}

	private static IEnumerable<string> GetLayerCategoryTags(UnityEditor.Animations.AnimatorControllerLayer var1)
	{
		IEnumerable<string> systemTags = var1.GetSystemTags();
		foreach (string item in systemTags)
		{
			Match match = Regex.Match(item, "^_category:(.+)$");
			if (match.Success)
			{
				yield return match.Groups[1].Value;
			}
		}
	}

	[CallbackMethod(1)]
	private static void EnsureUnityLayerList()
	{
		if (unityLayerList == null)
		{
			object obj = GetLayerControllerView();
			if (obj != null)
			{
				unityLayerList = (ReorderableList)layerListField.GetValue(obj);
			}
		}
	}

	private static void PatchStatePaste()
	{
		HarmonyPatchManager.PatchByName(typeof(Unsupported), "PasteToStateMachineFromPasteboard", HarmonyPatchManager.MethodOf<AnimatorStateMachine, ChildAnimatorState[]>(PasteToStateMachineFromPasteboardPrefix), HarmonyPatchManager.MethodOf<AnimatorStateMachine, ChildAnimatorState[]>(PasteToStateMachineFromPasteboardPost));
	}

	private static void PasteToStateMachineFromPasteboardPrefix(AnimatorStateMachine sm, out ChildAnimatorState[] __state)
	{
		__state = sm.states;
	}

	private static void PasteToStateMachineFromPasteboardPost(AnimatorStateMachine sm, ChildAnimatorState[] __state)
	{
		IEnumerable<AnimatorState> configurationReg = __state.Select((ChildAnimatorState s) => s.state);
		AnimatorState[] array = (from cs in sm.states.Except(__state)
			select cs.state).ToArray();
		HashSet<string> hashSet = new HashSet<string>(from cs in sm.states
			where !configurationReg.Contains(cs.state)
			select EditorUtils.StripNumberSuffix(cs.state.name));
		AnimatorState[] array2 = array;
		foreach (AnimatorState obj in array2)
		{
			string item = (obj.name = EditorUtils.MakeNameUnique(EditorUtils.StripNumberSuffix(obj.name), hashSet));
			hashSet.Add(item);
		}
		UnityEngine.Object[] objects = array;
		Selection.objects = objects;
	}

	private static void PrimeMenuAndLayerEditorReflection()
	{
		menuItemConstructor = EditorUtils.RequireQualifiedType("UnityEditor.GenericMenu+MenuItem, UnityEditor, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null").GetConstructor(new Type[4]
		{
			typeof(GUIContent),
			typeof(bool),
			typeof(bool),
			typeof(GenericMenu.MenuFunction)
		});
		advancedPopupMethod = typeof(EditorGUI).GetAnyMethod("AdvancedPopup", new Type[3]
		{
			typeof(Rect),
			typeof(int),
			typeof(string[])
		});
		getBuiltinSkinMethod = typeof(GUIUtility).GetAnyMethod("GetBuiltinSkin");
		layerEditorField = animatorControllerToolType.GetAnyField("m_LayerEditor");
		previewAnimatorField = animatorControllerToolType.GetAnyField("m_PreviewAnimator");
		liveLinkProperty = animatorControllerToolType.GetAnyProperty("liveLink");
		selectedLayerIndexProperty = layerControllerViewType.GetAnyProperty("selectedLayerIndex");
		layerRenameOverlay = new RenameOverlayWrapper(() => layerControllerViewType.GetMethod("get_renameOverlay").Invoke(GetLayerControllerView(), null));
		stateRenameOverlay = new RenameOverlayWrapper();
		stateRenameOverlay.onEndRename = delegate(bool accepted)
		{
			if (accepted)
			{
				RenameStates(ActiveStateMachine(), selectedStates, stateRenameOverlay.Name());
			}
		};
	}

	private static void PatchGenericMenu()
	{
		HarmonyPatchManager.PatchByName(typeof(GenericMenu), "ShowAsContext", null, HarmonyPatchManager.MethodOf<object>(ShowAsContextPost));
	}

	private static void ShowAsContextPost(object __instance)
	{
		contextMenu = (GenericMenu)__instance;
	}

	private static void PrimeGraphNodeReflection()
	{
		stateMachineNodeBaseType = EditorUtils.RequireQualifiedType("UnityEditor.Graphs.AnimationStateMachine.Node, UnityEditor.Graphs, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null");
		graphNodeType = EditorUtils.RequireQualifiedType("UnityEditor.Graphs.Node, UnityEditor.Graphs, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null");
		blendTreeNodeType = EditorUtils.RequireQualifiedType("UnityEditor.Graphs.AnimationBlendTree.Node, UnityEditor.Graphs, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null");
		edgeGUIPatchType = EditorUtils.RequireQualifiedType("UnityEditor.Graphs.AnimationStateMachine.EdgeGUI, UnityEditor.Graphs, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null");
		entryNodeMakeTransitionCallback = AnimatorGraphReflection.TypeResolvers.entryNode.ResolvedType().GetAnyMethod("MakeTransitionCallback");
		anyStateNodeMakeTransitionCallback = AnimatorGraphReflection.TypeResolvers.anyStateNode.ResolvedType().GetAnyMethod("MakeTransitionCallback");
		stateNodeMakeTransitionCallback = AnimatorGraphReflection.TypeResolvers.stateNode.ResolvedType().GetAnyMethod("MakeTransitionCallback");
		stateMachineNodeMakeTransitionCallback = AnimatorGraphReflection.TypeResolvers.stateMachineNode.ResolvedType().GetAnyMethod("MakeTransitionCallback");
		findClosestEdgeMethod = edgeGUIPatchType.GetAnyMethod("FindClosestEdge");
		genericMenuForStateMachineNodeMethod = stateMachineNodeBaseType.GetAnyMethod("GenericMenuForStateMachineNode");
		stateNodeStateField = AnimatorGraphReflection.TypeResolvers.stateNode.ResolvedType().GetAnyField("state");
		blendTreeNodeMotionField = blendTreeNodeType.GetAnyField("motion");
		blendTreeNodeChildrenField = blendTreeNodeType.GetAnyField("children");
		blendTreeNodeParentProperty = blendTreeNodeType.GetAnyProperty("parent");
	}

	private static void PatchGraphNodes()
	{
		HarmonyPatchManager.PatchByName(stateMachineGraphType, "CreateNodeFromState", null, HarmonyPatchManager.MethodOf<ChildAnimatorState>(CreateNodeFromStatePost));
		HarmonyPatchManager.PatchByName(stateMachineGraphType, "CreateNodeFromStateMachine", null, HarmonyPatchManager.MethodOf<object, ChildAnimatorStateMachine>(CreateNodeFromStateMachinePost));
		HarmonyPatchManager.PatchByName(stateMachineGraphType, "CreateNodes", null, HarmonyPatchManager.MethodOf<object>(CreateNodesPost));
		HarmonyPatchManager.PatchByName(stateMachineGraphGUIType, "AddStateEmptyCallback", HarmonyPatchManager.MethodOf<object, object, bool>(AddEmptyStatePrefix));
		HarmonyPatchManager.PatchByName(AnimatorGraphReflection.TypeResolvers.stateNode, "NodeUI", HarmonyPatchManager.MethodOf<Node>(StateNodeUIPrefix), HarmonyPatchManager.MethodOf(StateNodeUIPost));
		HarmonyPatchManager.PatchByName(AnimatorGraphReflection.TypeResolvers.stateMachineNode, "NodeUI", HarmonyPatchManager.MethodOf<Node>(MachineNodeUIPrefix), HarmonyPatchManager.MethodOf(MachineNodeUIPost));
		HarmonyPatchManager.PatchByName(AnimatorGraphReflection.TypeResolvers.entryNode, "NodeUI", HarmonyPatchManager.MethodOf<Node>(EntryStateNodeUIPrefix), HarmonyPatchManager.MethodOf(EntryStateNodeUIPost));
		HarmonyPatchManager.PatchByName(AnimatorGraphReflection.TypeResolvers.exitNode, "NodeUI", HarmonyPatchManager.MethodOf<Node>(ExitNodeUIPrefix), HarmonyPatchManager.MethodOf(ExitNodeUIPost));
		HarmonyPatchManager.PatchByName(AnimatorGraphReflection.TypeResolvers.anyStateNode, "NodeUI", HarmonyPatchManager.MethodOf<Node>(AnyStateNodeUIPrefix), HarmonyPatchManager.MethodOf(AnyStateNodeUIPost));
		HarmonyPatchManager.PatchByName(edgeGUIPatchType, "EndSlotDragging", HarmonyPatchManager.MethodOf(EndSlotDraggingPrefix), HarmonyPatchManager.MethodOf(EndSlotDraggingPost));
		HarmonyPatchManager.PatchByName(edgeGUIPatchType, "EndDragging", null, HarmonyPatchManager.MethodOf(EndDraggingPost));
		HarmonyPatchManager.PatchByName(AnimatorGraphReflection.TypeResolvers.anyStateNode, "Connect", null, HarmonyPatchManager.MethodOf<object, object>(AnyStateNodeConnectPost));
		HarmonyPatchManager.PatchByName(AnimatorGraphReflection.TypeResolvers.stateNode, "Connect", null, HarmonyPatchManager.MethodOf<Node, Node>(StateNodeConnectPost));
		HarmonyPatchManager.PatchByName(blendTreeGraphGUIType, "HandleNodeInput", HarmonyPatchManager.MethodOf<bool>(TreeNodeInputPrefix), HarmonyPatchManager.MethodOf<object, bool>(TreeNodeInputPost));
		HarmonyPatchManager.PatchByName(blendTreeGraphGUIType, "NodeGUI", HarmonyPatchManager.MethodOf<object>(TreeNodeGUIPrefix), HarmonyPatchManager.MethodOf<Node>(TreeNodeGUIPost));
		HarmonyPatchManager.PatchByName(stateMachineGraphGUIType, "NodeGUI", HarmonyPatchManager.MethodOf<Node, AnimatorState>(GraphGUINodeGUIPrefix), HarmonyPatchManager.MethodOf<AnimatorState>(GraphGUINodeGUIPost));
	}

	private static void CreateNodeFromStatePost(ChildAnimatorState state)
	{
		AnimatorState state2 = state.state;
		AnimatorGraphReflection.GraphNodeRef graphNodeRef = AnimatorGraphReflection.FindNode(state2);
		if ((bool)EditorSettings.GetInstance().cosmeticNodesActive)
		{
			graphNodeRef.Node().color = (Styles.Color)EditorSettings.GetInstance().normalStateNodeColor.GetValue();
		}
		string[] stateTags = GetStateTags(state2);
		foreach (string text in stateTags)
		{
			if (stateStylesByTag.ContainsKey(text))
			{
				graphNodeRef.Node().style = text;
			}
		}
	}

	private static void CreateNodeFromStateMachinePost(object __instance, ChildAnimatorStateMachine subStateMachine)
	{
		if ((bool)EditorSettings.GetInstance().cosmeticNodesActive)
		{
			AnimatorGraphReflection.FindNode(subStateMachine.stateMachine).Node().color = (Styles.Color)EditorSettings.GetInstance().machineStateNodeColor.GetValue();
		}
	}

	private static void CreateNodesPost(object __instance)
	{
		if ((bool)EditorSettings.GetInstance().cosmeticNodesActive)
		{
			AnimatorGraphReflection.GraphAccessors.EntryNode().Color((Styles.Color)EditorSettings.GetInstance().entryStateNodeColor.GetValue());
			AnimatorGraphReflection.GraphAccessors.ExitNode().Color((Styles.Color)EditorSettings.GetInstance().exitStateNodeColor.GetValue());
			AnimatorGraphReflection.GraphAccessors.AnyStateNode().Color((Styles.Color)EditorSettings.GetInstance().anyStateNodeColor.GetValue());
			if ((bool)RootStateMachine().defaultState)
			{
				AnimatorGraphReflection.FindNode(RootStateMachine().defaultState).Node().color = (Styles.Color)EditorSettings.GetInstance().defaultStateNodeColor.GetValue();
			}
		}
	}

	private static bool AddEmptyStatePrefix(object __instance, object data)
	{
		AnimatorState animatorState = ActiveStateMachine().AddState(EditorSettings.GetInstance().defaultState.name, ((Vector2)data).RoundToNearest(10));
		ApplyDefaultStateSettings(animatorState);
		animatorState.motion = EditorSettings.GetInstance().defaultState.motion;
		RebuildGraph(wantfirst: false);
		return false;
	}

	private static IEnumerable<CodeInstruction> HandleObjectDraggingTranspiler(IEnumerable<CodeInstruction> instructions)
	{
		List<CodeInstruction> list = instructions.ToList();
		MethodInfo[] source = (from m in AccessTools.GetDeclaredMethods(typeof(AnimatorStateMachine))
			where m.Name == "AddState"
			select m).ToArray();
		for (int num = 0; num < list.Count; num++)
		{
			CodeInstruction codeInstruction = list[num];
			if (codeInstruction.opcode.ToString() == "callvirt" && !codeInstruction.operand.ToString().StartsWith("Void") && source.Any(codeInstruction.Calls))
			{
				num++;
				CodeInstruction codeInstruction2 = list[num];
				if (codeInstruction2.IsStloc())
				{
					object operand = codeInstruction2.operand;
					CodeInstruction[] collection = new CodeInstruction[2]
					{
						new CodeInstruction(OpCodes.Ldloc, operand),
						new CodeInstruction(OpCodes.Call, applyDefaultStateSettingsMethod)
					};
					list.InsertRange(num + 1, collection);
					num += 2;
				}
			}
		}
		return list;
	}

	private static void HandleNodeInput(Node config, int contend)
	{
		nodeContextClickPending = false;
		bool flag = contend <= 1;
		Event current = Event.current;
		bool flag2 = current.control && current.shift;
		switch (current.type)
		{
		case EventType.ContextClick:
			if (contend == 3)
			{
				current.Use();
			}
			nodeContextClickPending = true;
			break;
		case EventType.MouseDown:
			if (slotDragActive)
			{
				slotDragActive = false;
				if (placeholderTransitionTarget == null)
				{
					placeholderTransitionTarget = new AnimatorState
					{
						name = "Amogus"
					};
				}
				if (placeholderTransition == null)
				{
					placeholderTransition = new AnimatorStateTransition
					{
						destinationState = placeholderTransitionTarget,
						exitTime = 69f,
						duration = 420f,
						offset = 80085f
					};
				}
				object edgeGUI = GetEdgeGUI();
				stateMachineGraphType.GetMethods(BindingFlags.Instance | BindingFlags.NonPublic).FirstOrDefault((MethodInfo m2) => m2.Name == "CreateEdges" && m2.GetParameters().Length == 3).Invoke(GetStateMachineGraph(), new object[3]
				{
					slotDragSourceNode,
					config,
					Activator.CreateInstance(AnimatorGraphReflection.TypeResolvers.transitionEditionContext.ResolvedType(), placeholderTransition, null, null, null, null)
				});
				edgeGUIPatchType.GetAnyMethod("EndDragging").Invoke(edgeGUI, null);
				current.Use();
			}
			else if (flag2 && current.clickCount == 2)
			{
				if (!slotDragActive)
				{
					slotDragSourceNode = config;
					slotDragActive = true;
					edgeGUIPatchType.GetAnyMethod("BeginSlotDragging").Invoke(GetEdgeGUI(), new object[3]
					{
						config.inputSlots.First(),
						true,
						true
					});
					current.Use();
				}
			}
			else if (contend != 3 && !flag2 && current.clickCount == 2 && (!flag || transitionDragPending || (current.control ^ (bool)EditorSettings.GetInstance().switchDoubleClick)))
			{
				(contend switch
				{
					1 => stateMachineNodeMakeTransitionCallback,
					2 => entryNodeMakeTransitionCallback,
					4 => anyStateNodeMakeTransitionCallback,
					_ => stateNodeMakeTransitionCallback,
				}).Invoke(config, null);
				pendingTransitionSourceKind = contend;
				pendingTransitionSourceNode = config;
				resumeTransitionDragAfterSlotDrag = true;
				transitionDragArmed = true;
				current.Use();
			}
			else if (transitionDragArmed && current.clickCount == 1)
			{
				transitionDragArmed = false;
				transitionDragPending = true;
			}
			else if (transitionDragPending && current.clickCount == 1)
			{
				transitionDragPending = false;
			}
			break;
		}
	}

	private static void ShowNodeContextMenu(int next_task)
	{
		if (!nodeContextClickPending)
		{
			return;
		}
		nodeContextClickPending = false;
		bool flag;
		if (flag = next_task == 3)
		{
			contextMenu = new GenericMenu();
		}
		IList menuItems = contextMenu.GetMenuItems();
		if (next_task == 0)
		{
			AnimatorState animatorState = Selection.activeObject as AnimatorState;
			if ((bool)animatorState && animatorState.motion is UnityEditor.Animations.BlendTree)
			{
				blendTreeBreadcrumbState = animatorState;
				object value = menuItemConstructor.Invoke(new object[4]
				{
					new GUIContent("Edit BlendTree"),
					false,
					false,
					new GenericMenu.MenuFunction(AddBlendTreeBreadcrumb)
				});
				menuItems.Insert(3, value);
			}
		}
		bool flag2 = false;
		if ((replicateTransitionsMode && !flag) || redirectTransitionsMode)
		{
			contextMenu.AddSeparator(string.Empty);
			if (redirectTransitionsMode)
			{
				contextMenu.AddItem(new GUIContent("Redirect Transitions"), on: true, ToggleRedirectTransitionsMode);
			}
			if (replicateTransitionsMode && !flag)
			{
				contextMenu.AddItem(new GUIContent("Replicate Transitions"), on: true, ToggleReplicateTransitionsMode);
			}
			flag2 = true;
		}
		if (!flag || makeMultipleTransitionsMode)
		{
			object value2 = menuItemConstructor.Invoke(new object[4]
			{
				new GUIContent("Make Multiple Transitions"),
				false,
				makeMultipleTransitionsMode,
				new GenericMenu.MenuFunction(ToggleMakeMultipleTransitionsMode)
			});
			menuItems.Insert(flag ? 0 : 1, value2);
			flag2 = true;
		}
		if (next_task <= 1)
		{
			contextMenu.AddItem(new GUIContent("Pack into StateMachine"), on: false, PackIntoStateMachine);
			flag2 = true;
		}
		if (flag2)
		{
			contextMenu.AddSeparator(string.Empty);
		}
		if (next_task != 1)
		{
			contextMenu.AddItem(new GUIContent("Select Shared Transitions"), on: false, SelectSharedTransitions);
			if (!flag)
			{
				contextMenu.AddItem(new GUIContent("Select Out Transitions"), on: false, SelectOutTransitions);
			}
			if (next_task != 2 && next_task != 4)
			{
				contextMenu.AddItem(new GUIContent("Select In Transitions"), on: false, SelectInTransitions);
			}
		}
		if (next_task <= 1)
		{
			if (next_task == 1)
			{
				contextMenu.AddItem(new GUIContent("Unpack StateMachine"), on: false, UnpackStateMachine);
			}
			contextMenu.AddSeparator(string.Empty);
			contextMenu.AddItem(new GUIContent("Behaviours/Copy"), on: false, CopyBehaviours);
			contextMenu.AddItem(new GUIContent("Behaviours/Paste"), on: false, HasCopiedBehaviours() ? new GenericMenu.MenuFunction(PasteBehaviours) : null);
			contextMenu.AddItem(new GUIContent("Behaviours/Remove"), on: false, RemoveBehaviours);
			foreach (string styleMenuName in styleMenuNames)
			{
				string m_ProcReg = "ce_" + styleMenuName;
				bool m_WrapperTests = selectedStates.All((AnimatorState state) => state.tag == m_ProcReg);
				contextMenu.AddItem(new GUIContent("Styles/" + styleMenuName), m_WrapperTests, delegate
				{
					UnityEngine.Object[] objectsToUndo = selectedStates.ToArray();
					Undo.RecordObjects(objectsToUndo, "Set State Style");
					foreach (AnimatorState selectedState in selectedStates)
					{
						selectedState.tag = (m_WrapperTests ? "" : m_ProcReg);
						selectedState.SetDirty();
					}
					rebuildGraphRequested = true;
				});
			}
		}
		contextMenu.ShowAsContext();
	}

	private static void TreeNodeGUIPrefix(object n)
	{
	}

	private static void TreeNodeGUIPost(Node n)
	{
		string text = $"TreeNode{n.GetInstanceID()}";
		if (Event.current.type == EventType.Repaint)
		{
			EditorUtils.SetGuiState(text, n.position);
		}
		Rect guiState = EditorUtils.GetGuiState(text, Rect.zero);
		float x = 0f;
		guiState.y = 0f;
		guiState.x = x;
		EditorUtils.HandleMultiDragAndDrop(guiState, delegate(IEnumerable<Motion> motions)
		{
			_003C_003Ec__DisplayClass670_1 _003C_003Ec__DisplayClass670_ = new _003C_003Ec__DisplayClass670_1();
			object value = blendTreeNodeMotionField.GetValue(n);
			_003C_003Ec__DisplayClass670_.visitorTests = value as UnityEditor.Animations.BlendTree;
			if ((object)_003C_003Ec__DisplayClass670_.visitorTests == null)
			{
				object value2 = blendTreeNodeParentProperty.GetValue(n);
				if (value2 != null)
				{
					IList list = (IList)blendTreeNodeChildrenField.GetValue(value2);
					int num = -1;
					for (int i = 0; i < list.Count; i++)
					{
						object obj = list[i];
						if (n == obj)
						{
							num = i;
							break;
						}
					}
					UnityEditor.Animations.BlendTree obj2 = (UnityEditor.Animations.BlendTree)blendTreeNodeMotionField.GetValue(value2);
					Undo.RecordObject(obj2, "DragNDrop Motion");
					ChildMotion[] children = obj2.children;
					children[num].motion = motions.First();
					obj2.children = children;
				}
			}
			else
			{
				Undo.RecordObject(_003C_003Ec__DisplayClass670_.visitorTests, "DragNDrop Motions");
				_003C_003Ec__DisplayClass670_.visitorTests.children = _003C_003Ec__DisplayClass670_.visitorTests.children.Concat(motions.Select(_003C_003Ec__DisplayClass670_.CollectThread)).ToArray();
			}
		});
	}

	private static void TreeNodeInputPrefix(out bool __state)
	{
		Event current = Event.current;
		__state = current.type == EventType.MouseDown && current.button == 1;
	}

	private static void TreeNodeInputPost(object node, bool __state)
	{
		if (!__state)
		{
			return;
		}
		UnityEditor.Animations.BlendTree algoTests = blendTreeNodeMotionField.GetValue(node) as UnityEditor.Animations.BlendTree;
		if ((bool)algoTests)
		{
			contextMenu.AddItem("Add Root Tree".ToContent(), on: false, delegate
			{
				string assetPath = AssetDatabase.GetAssetPath(algoTests);
				if (string.IsNullOrWhiteSpace(assetPath))
				{
					LogErrorMessage("Target tree is not saved to assets!");
				}
				else
				{
					UnityEditor.Animations.AnimatorController animatorController = AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>(assetPath);
					UnityEditor.Animations.BlendTree blendTree = new UnityEditor.Animations.BlendTree
					{
						name = "BlendTree"
					};
					Undo.RegisterCreatedObjectUndo(blendTree, "Add Root Tree");
					Undo.RecordObject(algoTests, "Add Root Tree");
					if (animatorController != null)
					{
						AssetDatabase.AddObjectToAsset(blendTree, animatorController);
						blendTree.hideFlags = HideFlags.HideInHierarchy;
					}
					else
					{
						string directoryName = Path.GetDirectoryName(assetPath);
						string fileName = Path.GetFileName(assetPath);
						string path = AssetDatabase.GenerateUniqueAssetPath(directoryName + "/" + fileName + ".blendtree");
						AssetDatabase.CreateAsset(blendTree, path);
					}
					ChildMotion[] children = algoTests.children;
					ChildMotion[] children2 = new ChildMotion[1]
					{
						new ChildMotion
						{
							motion = blendTree,
							timeScale = 1f
						}
					};
					algoTests.children = children2;
					blendTree.children = children;
					algoTests.MarkDirty();
					blendTree.MarkDirty();
				}
			});
			contextMenu.ShowAsContext();
		}
		nodeContextClickPending = false;
	}

	private static void StateNodeUIPrefix(Node __instance)
	{
		HandleNodeInput(__instance, 0);
	}

	private static void StateNodeUIPost()
	{
		ShowNodeContextMenu(0);
	}

	private static void MachineNodeUIPrefix(Node __instance)
	{
		HandleNodeInput(__instance, 1);
	}

	private static void MachineNodeUIPost()
	{
		ShowNodeContextMenu(1);
	}

	private static void EntryStateNodeUIPrefix(Node __instance)
	{
		HandleNodeInput(__instance, 2);
	}

	private static void EntryStateNodeUIPost()
	{
		ShowNodeContextMenu(2);
	}

	private static void ExitNodeUIPrefix(Node __instance)
	{
		HandleNodeInput(__instance, 3);
	}

	private static void ExitNodeUIPost()
	{
		ShowNodeContextMenu(3);
	}

	private static void AnyStateNodeUIPrefix(Node __instance)
	{
		HandleNodeInput(__instance, 4);
	}

	private static void AnyStateNodeUIPost()
	{
		ShowNodeContextMenu(4);
	}

	private static void AddBlendTreeBreadcrumb()
	{
		addBreadCrumbMethod.Invoke(AnimatorGraphReflection.GraphAccessors.Tool(), new object[2] { blendTreeBreadcrumbState, true });
	}

	private static void EndSlotDraggingPrefix()
	{
		slotDraggingEnded = true;
	}

	private static void EndSlotDraggingPost()
	{
		if (resumeTransitionDragAfterSlotDrag)
		{
			(pendingTransitionSourceKind switch
			{
				1 => stateMachineNodeMakeTransitionCallback,
				2 => entryNodeMakeTransitionCallback,
				4 => anyStateNodeMakeTransitionCallback,
				_ => stateNodeMakeTransitionCallback,
			}).Invoke(pendingTransitionSourceNode, null);
			resumeTransitionDragAfterSlotDrag = true;
			transitionDragArmed = true;
		}
	}

	private static void EndDraggingPost()
	{
		resumeTransitionDragAfterSlotDrag = false;
		if (!slotDraggingEnded)
		{
			transitionDragArmed = false;
			transitionDragPending = false;
		}
		slotDraggingEnded = false;
	}

	private static void GraphGUINodeGUIPrefix(Node n, out AnimatorState __state)
	{
		if (!(n.GetType() != AnimatorGraphReflection.TypeResolvers.stateNode))
		{
			__state = (AnimatorState)stateNodeStateField.GetValue(n);
		}
		else
		{
			__state = null;
		}
		if (__state == null)
		{
			return;
		}
		currentNodeSize = n.position.size;
		if (HasCosmeticOnlyStyleTag(__state))
		{
			return;
		}
		AnimatorState m_MapperTests = __state;
		EditorSettings.StateCosmeticOptions stateCosmetics = EditorSettings.GetInstance().GetStateCosmetics();
		Rect connection = new Rect(1f, 1f, 11f, 11f);
		if (stateCosmetics.HasFlag(EditorSettings.StateCosmeticOptions.coordinates))
		{
			float x = n.position.x;
			float y = n.position.y;
			Rect source = new Rect(1f, currentNodeSize.y - 7f, EstimateNumberLabelWidth(x), 7f);
			Rect rect = new Rect(source);
			rect.x = source.width;
			rect.width = EstimateNumberLabelWidth(y);
			Rect rect2 = rect;
			EditorGUI.BeginChangeCheck();
			GUIStyle style = new GUIStyle(EditorUtils.styles().noteLeft)
			{
				fontSize = 7
			};
			x = EditorGUI.DelayedFloatField(source, x, style);
			y = EditorGUI.DelayedFloatField(rect2, y, style);
			if (EditorGUI.EndChangeCheck())
			{
				Undo.RecordObject(ActiveStateMachine(), "Set ChildState Position");
				ChildAnimatorState[] states = ActiveStateMachine().states;
				if (states.TryFindIndex((ChildAnimatorState childAnimatorState) => childAnimatorState.state == m_MapperTests, out var c))
				{
					states[c].position = new Vector3(x, y);
					ActiveStateMachine().states = states;
				}
			}
		}
		if (stateCosmetics.HasFlag(EditorSettings.StateCosmeticOptions.indicators))
		{
			bool flag = m_MapperTests.behaviours.Length != 0;
			bool writeDefaultValues = m_MapperTests.writeDefaultValues;
			Rect res = new Rect(0f, 0f, currentNodeSize.x, currentNodeSize.y);
			if (stateCosmetics.HasFlag(EditorSettings.StateCosmeticOptions.inactiveIndicators) || writeDefaultValues)
			{
				GUI.Label(res.SliceRight(20f, isserv: true).WithHeight(14f), EditorUtils.styles().writeDefaults, writeDefaultValues ? EditorUtils.styles().centeredMiniLabel : EditorUtils.styles().noteCenter);
			}
			if (stateCosmetics.HasFlag(EditorSettings.StateCosmeticOptions.inactiveIndicators) || flag)
			{
				GUI.Label(res.SliceRight(10f, isserv: true).WithHeight(14f), EditorUtils.styles().behaviours, flag ? EditorUtils.styles().centeredMiniLabel : EditorUtils.styles().noteCenter);
			}
		}
		if (!stateCosmetics.HasFlag(EditorSettings.StateCosmeticOptions.quickNewClip))
		{
			return;
		}
		GUI.Label(connection, "+", GUI.skin.label);
		if (!new EventWrapper(Event.current).IsLeftButton().IsMouseDown().InRect(connection))
		{
			return;
		}
		string text = $"{EditorSettings.GetInstance().lastAnimationPath}/{EditorSettings.GetInstance().lastAnimationName}.anim";
		bool flag2 = AssetDatabase.IsValidFolder(EditorSettings.GetInstance().lastAnimationPath);
		string defaultName = Path.GetFileNameWithoutExtension(flag2 ? AssetDatabase.GenerateUniqueAssetPath(text) : text) + ".anim";
		string text2 = EditorUtility.SaveFilePanel("New Animation Path", flag2 ? ((string)EditorSettings.GetInstance().lastAnimationPath) : "Assets", defaultName, "anim");
		if (string.IsNullOrWhiteSpace(text2))
		{
			return;
		}
		string projectRelativePath = FileUtil.GetProjectRelativePath(text2);
		if (!projectRelativePath.StartsWith("Assets"))
		{
			LogWarningIf(isi: true, "Asset Path must be a folder within Assets!");
			return;
		}
		using (new EditorSettings.SettingsChangeScope())
		{
			EditorSettings.GetInstance().lastAnimationPath.SetValue(Path.GetDirectoryName(projectRelativePath).Replace('\\', '/'));
			EditorSettings.GetInstance().lastAnimationName.SetValue(Path.GetFileNameWithoutExtension(projectRelativePath));
		}
		AnimationClip animationClip = new AnimationClip();
		AssetDatabase.CreateAsset(animationClip, projectRelativePath);
		m_MapperTests.motion = animationClip;
		EditorUtility.SetDirty(m_MapperTests);
	}

	private static void GraphGUINodeGUIPost(AnimatorState __state)
	{
		if (__state == null)
		{
			return;
		}
		bool flag = HasCosmeticOnlyStyleTag(__state);
		if (!flag)
		{
			HandleStateDragAndDrop(__state);
		}
		GUIStyle value;
		GUIStyle gUIStyle = (stateStylesByTag.TryGetValue(__state.tag, out value) ? value : defaultStateNodeStyle);
		if (gUIStyle == null)
		{
			return;
		}
		float num = ((gUIStyle.alignment < TextAnchor.MiddleLeft) ? 5f : (gUIStyle.fixedHeight / 2f - 15f));
		int num2 = ((gUIStyle.fontSize == 0) ? 15 : (gUIStyle.fontSize + 2));
		Event current = Event.current;
		EventType type = current.type;
		if (selectedStates.Contains(__state))
		{
			if (type == EventType.KeyDown)
			{
				switch (current.keyCode)
				{
				case KeyCode.F2:
					stateRenameOverlay.BeginRename(flag ? new Rect(0f, 0f, gUIStyle.fixedWidth, gUIStyle.fixedHeight) : new Rect(gUIStyle.fixedWidth * 0.15f, num, gUIStyle.fixedWidth * 0.7f, num2), __state.name, 0, 0f);
					break;
				case KeyCode.Return:
				case KeyCode.KeypadEnter:
					if (stateRenameOverlay.IsRenaming())
					{
						stateRenameOverlay.Name(stateRenameOverlay.Name().Replace("\\n", "\n"));
					}
					stateRenameOverlay.EndRename(isconfig: true);
					break;
				case KeyCode.Escape:
					stateRenameOverlay.EndRename(isconfig: false);
					break;
				}
			}
			if (stateRenameOverlay.IsRenaming())
			{
				string key = stateRenameOverlay.Name();
				stateRenameOverlay.OnGUI(GUI.skin.textArea);
				if (!(__state == selectedStates[0]))
				{
					stateRenameOverlay.Name(key);
				}
				else
				{
					stateRenameOverlay.OnEvent();
				}
			}
		}
		if (flag)
		{
			return;
		}
		EditorSettings.StateCosmeticOptions stateCosmetics = EditorSettings.GetInstance().GetStateCosmetics();
		bool flag2 = stateCosmetics.HasFlag(EditorSettings.StateCosmeticOptions.motionName);
		bool flag3 = stateCosmetics.HasFlag(EditorSettings.StateCosmeticOptions.motionIcon);
		if (flag2 || flag3)
		{
			Rect rect = new Rect(0f, num + (float)num2, currentNodeSize.x, 18f);
			bool num3 = __state.motion;
			if (num3 && flag3 && flag2)
			{
				rect.x = -9f;
			}
			GUIContent content = (num3 ? new GUIContent(flag2 ? ("(" + __state.motion.name + ")") : string.Empty, flag3 ? ((__state.motion is AnimationClip animationClip) ? (animationClip.isLooping ? EditorUtils.contents().loopingClip.image : EditorUtils.contents().animationClip.image) : EditorUtils.contents().blendTrees.image) : null) : (flag2 ? new GUIContent("(None)") : GUIContent.none));
			GUI.Label(rect, content, EditorUtils.styles().centeredMiniLabel);
		}
	}

	private static void HandleStateDragAndDrop(AnimatorState config)
	{
		Event current = Event.current;
		EventType type = current.type;
		List<GameObject> list = DragAndDrop.objectReferences.Where((UnityEngine.Object o) => o is GameObject { scene: var scene } && scene.isLoaded).Cast<GameObject>().ToList();
		bool flag = list.Any();
		if (type == EventType.DragUpdated && flag)
		{
			dragAndDropPending = true;
		}
		if (type != EventType.DragPerform)
		{
			return;
		}
		Motion motion = DragAndDrop.objectReferences.FirstOrDefault((UnityEngine.Object o) => o is Motion) as Motion;
		if (!((bool)motion || flag))
		{
			return;
		}
		if ((bool)motion)
		{
			if (selectedStates.Count > 1 && selectedStates.Contains(config))
			{
				UnityEngine.Object[] objectsToUndo = selectedStates.ToArray();
				Undo.RecordObjects(objectsToUndo, "Drag & Drop to States");
				foreach (AnimatorState selectedState in selectedStates)
				{
					selectedState.motion = motion;
					selectedState.MarkDirty();
				}
			}
			else
			{
				Undo.RecordObject(config, "Drag & Drop to State");
				config.motion = motion;
				config.MarkDirty();
			}
		}
		else if (flag)
		{
			quickToggleState = config;
			Transform _InitializerTests = list[0].transform.root;
			_InitializerTests = _InitializerTests.GetComponentInChildren<Animator>()?.transform ?? _InitializerTests;
			List<GameObject> template = list.Where((GameObject o) => o == _InitializerTests || o.transform.IsChildOf(_InitializerTests)).ToList();
			QuickToggleWindow quickToggleWindow = QuickToggleWindow.CreateFor(selectedStates.Contains(quickToggleState) ? selectedStates : new List<AnimatorState> { quickToggleState }, _InitializerTests, template);
			Vector2 mousePosition = current.mousePosition;
			quickToggleWindow.ShowAt(GUIUtility.GUIToScreenPoint(mousePosition));
		}
		EditorUtility.SetDirty(config);
		current.Use();
	}

	private static void StateNodeConnectPost(Node __instance, Node toNode)
	{
		AnimatorState definitionTests = (AnimatorState)stateNodeStateField.GetValue(__instance);
		if (!(AnimatorGraphReflection.TypeResolvers.stateMachineNode != toNode.GetType()))
		{
			genericMenuForStateMachineNodeMethod.Invoke(null, new object[3]
			{
				toNode,
				true,
				(GenericMenu.MenuFunction2)delegate(object data)
				{
					AnimatorStateTransition animatorStateTransition2 = null;
					if (!(data is AnimatorState destinationState))
					{
						if (data is AnimatorStateMachine animatorStateMachine)
						{
							animatorStateTransition2 = (animatorStateMachine.states.IsNullOrEmpty() ? definitionTests.transitions.Last() : definitionTests.AddTransition(animatorStateMachine));
						}
					}
					else
					{
						animatorStateTransition2 = definitionTests.AddTransition(destinationState);
					}
					if (animatorStateTransition2 != null)
					{
						CopyTransitionSettings(GetSettings().defaultTransition, animatorStateTransition2);
						animatorStateTransition2.canTransitionToSelf = true;
					}
				}
			});
		}
		else
		{
			AnimatorStateTransition animatorStateTransition = definitionTests.transitions.Last();
			CopyTransitionSettings(EditorSettings.GetInstance().defaultTransition, animatorStateTransition);
			animatorStateTransition.canTransitionToSelf = true;
		}
	}

	private static void AnyStateNodeConnectPost(object __instance, object toNode)
	{
		if (!(AnimatorGraphReflection.TypeResolvers.stateMachineNode != toNode.GetType()))
		{
			genericMenuForStateMachineNodeMethod.Invoke(null, new object[3]
			{
				toNode,
				true,
				(GenericMenu.MenuFunction2)delegate(object data)
				{
					AnimatorStateTransition col = null;
					if (data is AnimatorState destinationState)
					{
						col = RootStateMachine().AddAnyStateTransition(destinationState);
					}
					else if (data is AnimatorStateMachine animatorStateMachine)
					{
						col = (animatorStateMachine.states.IsNullOrEmpty() ? RootStateMachine().anyStateTransitions.Last() : RootStateMachine().AddAnyStateTransition(animatorStateMachine));
					}
					CopyTransitionSettings(GetSettings().defaultTransition, col);
				}
			});
		}
		else
		{
			CopyTransitionSettings(EditorSettings.GetInstance().defaultTransition, RootStateMachine().anyStateTransitions.Last());
		}
	}

	internal static void PrimeParameterViewReflection()
	{
		parameterControllerViewType = Type.GetType("UnityEditor.Graphs.ParameterControllerView, UnityEditor.Graphs, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null");
		parameterViewScrollField = parameterControllerViewType.GetField("m_ScrollPosition", BindingFlags.Instance | BindingFlags.NonPublic);
	}

	private static void PatchParameterView()
	{
		HarmonyPatchManager.PatchByName(parameterControllerViewType, "AddParameterMenu", null, HarmonyPatchManager.MethodOf<object>(AddNewParameterPost));
		HarmonyPatchManager.PatchByName(parameterControllerViewType, "OnDrawParameter", HarmonyPatchManager.MethodOf<Rect, int, int>(DrawParameterPrefix), HarmonyPatchManager.MethodOf<int>(DrawParameterPost));
		HarmonyPatchManager.PatchByName("UnityEditor.Graphs.ParameterControllerView+IntElement, UnityEditor.Graphs, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null", "OnSpecializedGUI", null, HarmonyPatchManager.MethodOf<Rect>(IntElementGUIPost));
		HarmonyPatchManager.PatchByName("UnityEditor.Graphs.ParameterControllerView+FloatElement, UnityEditor.Graphs, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null", "OnSpecializedGUI", null, HarmonyPatchManager.MethodOf<Rect>(FloatElementGUIPost));
		HarmonyPatchManager.PatchByName("UnityEditor.Graphs.ParameterControllerView, UnityEditor.Graphs, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null", "RenameEnd", HarmonyPatchManager.MethodOf(ParameterRenameEndPrefix), HarmonyPatchManager.MethodOf(ParameterRenameEndPost));
	}

	private static void DrawParameterPrefix(Rect rect, int index, out int __state)
	{
		__state = -1;
		Event current = Event.current;
		if (current.type == EventType.MouseUp && current.button == 1 && rect.Contains(current.mousePosition))
		{
			__state = index;
		}
	}

	private static void DrawParameterPost(int __state)
	{
		if (__state < 0)
		{
			return;
		}
		UnityEngine.AnimatorControllerParameter m_RegTests = ActiveController().parameters[__state];
		if (m_RegTests.type == UnityEngine.AnimatorControllerParameterType.Float)
		{
			AnimationClip m_PropertyTests = GetActiveAnimationClip();
			bool flag = GetAnimationWindow() != null && m_PropertyTests != null;
			contextMenu.AddItem(new GUIContent("Animate"), on: false, flag ? ((GenericMenu.MenuFunction)delegate
			{
				EditorCurveBinding binding = EditorCurveBinding.FloatCurve("", typeof(Animator), m_RegTests.name);
				if (!LogWarningIf(AnimationUtility.GetEditorCurve(m_PropertyTests, binding) != null, "Property \"" + m_RegTests.name + "\" already exists in the active animation clip \"" + m_PropertyTests.name + "\"."))
				{
					AnimationUtility.SetEditorCurve(m_PropertyTests, binding, new AnimationCurve());
					GetAnimationWindow().Repaint();
				}
			}) : null);
		}
		contextMenu.AddSeparator(string.Empty);
		contextMenu.AddItem(new GUIContent("Convert/Bool"), on: false, delegate
		{
			ConvertParameterType(ActiveController(), __state, UnityEngine.AnimatorControllerParameterType.Bool);
		});
		contextMenu.AddItem(new GUIContent("Convert/Int"), on: false, delegate
		{
			ConvertParameterType(ActiveController(), __state, UnityEngine.AnimatorControllerParameterType.Int);
		});
		contextMenu.AddItem(new GUIContent("Convert/Float"), on: false, delegate
		{
			ConvertParameterType(ActiveController(), __state, UnityEngine.AnimatorControllerParameterType.Float);
		});
		contextMenu.AddItem(new GUIContent("Convert/Trigger"), on: false, delegate
		{
			ConvertParameterType(ActiveController(), __state, UnityEngine.AnimatorControllerParameterType.Trigger);
		});
		contextMenu.ShowAsContext();
	}

	private static void AddNewParameterPost(object __instance)
	{
		parameterViewScrollField.SetValue(__instance, new Vector2(0f, 2.1474836E+09f));
	}

	private static void ParameterRenameEndPrefix()
	{
		parameterViewParameters = ActiveController().parameters;
	}

	private static void ParameterRenameEndPost()
	{
		if (!AnimatorTypeCache.IsVRCSDKAvailable())
		{
			return;
		}
		UnityEngine.AnimatorControllerParameter[] parameters = ActiveController().parameters;
		try
		{
			for (int i = 0; i < parameters.Length; i++)
			{
				string text = parameterViewParameters[i].name;
				string text2 = parameters[i].name;
				if (!(text == text2))
				{
					UnityEditor.Animations.AnimatorControllerLayer[] layers = ActiveController().layers;
					for (int j = 0; j < layers.Length; j++)
					{
						ReplaceParameterInParameterDrivers(layers[j].stateMachine, text, text2, isord2: true);
					}
					LogInfo("Renamed " + text + " to " + text2 + ".");
				}
			}
		}
		catch (Exception arg)
		{
			LogErrorMessage($"WARNING! Automatic driver renaming failed\n{arg}");
		}
	}

	private static void IntElementGUIPost(Rect rect)
	{
		DrawParameterTypeLabel(rect, EditorSettings.GetInstance().capitalParameterIndicator ? "I" : "i");
	}

	private static void FloatElementGUIPost(Rect rect)
	{
		DrawParameterTypeLabel(rect, EditorSettings.GetInstance().capitalParameterIndicator ? "F" : "f");
	}

	[CompilerGenerated]
	private static string DecryptSessionValue(string task, ref _003C_003Ec__DisplayClass186_1 map)
	{
		if (!string.IsNullOrEmpty(task))
		{
			ICryptoTransform cryptoTransform = map.utilsDefinition.CreateDecryptor(map.utilsDefinition.Key, map.utilsDefinition.IV);
			byte[] array = Convert.FromBase64String(task);
			byte[] bytes = cryptoTransform.TransformFinalBlock(array, 0, array.Length);
			return Encoding.UTF8.GetString(bytes);
		}
		return task;
	}

	[CompilerGenerated]
	private static string HashSessionReadKey(string value, ref _003C_003Ec__DisplayClass186_2 map)
	{
		return Convert.ToBase64String(map._ValDefinition.ComputeHash(Encoding.UTF8.GetBytes(value)));
	}

	[CompilerGenerated]
	private static string HashSessionWriteKey(string init, ref _003C_003Ec__DisplayClass186_5 cont)
	{
		return Convert.ToBase64String(cont.m_ReponseDefinition.ComputeHash(Encoding.UTF8.GetBytes(init)));
	}

	[CompilerGenerated]
	private static string EncryptSessionValue(string reference, ref _003C_003Ec__DisplayClass186_4 second)
	{
		if (string.IsNullOrEmpty(reference))
		{
			return reference;
		}
		ICryptoTransform cryptoTransform = second.authenticationDefinition.CreateEncryptor(second.authenticationDefinition.Key, second.authenticationDefinition.IV);
		byte[] bytes = Encoding.UTF8.GetBytes(reference);
		return Convert.ToBase64String(cryptoTransform.TransformFinalBlock(bytes, 0, bytes.Length));
	}

	[CompilerGenerated]
	internal static void SendActivationRequest()
	{
		List<(string, string)> list = BuildRequestFields("activatelicense");
		AppendRequestHash(list);
		SendServerCommand(BuildJsonObject(list.ToArray())).HandleTask(delegate(JsonObject response)
		{
			isActivatingLicense = false;
			HandleServerResponse(response, delegate
			{
				licenseKeyEntryRequired = false;
				GetSettings().a_HasSucceededLastVerification.SetValue(excludeparam: true);
				VerifyLicense(assetneeded: true);
			});
		}, delegate(Exception exception)
		{
			isActivatingLicense = false;
			Log($"Something went wrong activating license!\n\n{exception}", CustomLogType.Error);
		}, null, null, RepaintOpenWindowsDelayed);
	}

	[CompilerGenerated]
	internal static string EncryptString(string ident)
	{
		_003C_003Ec__DisplayClass192_1 vis = default(_003C_003Ec__DisplayClass192_1);
		vis.clientDefinition = new AesManaged();
		try
		{
			vis.clientDefinition.Key = Convert.FromBase64String("3epqD3d1DrDCuf1yV3SkFhrll8jVCc4dbC0P1PhU/NA=");
			vis.clientDefinition.IV = Convert.FromBase64String("MTOuc+v23iVKtf8SLX3WxQ==");
			return EncryptWithAes(ident, ref vis);
		}
		finally
		{
			if (vis.clientDefinition != null)
			{
				((IDisposable)vis.clientDefinition).Dispose();
			}
		}
	}

	[CompilerGenerated]
	private static string EncryptWithAes(string def, ref _003C_003Ec__DisplayClass192_1 vis)
	{
		ICryptoTransform cryptoTransform = vis.clientDefinition.CreateEncryptor(vis.clientDefinition.Key, vis.clientDefinition.IV);
		byte[] bytes = Encoding.UTF8.GetBytes(def);
		return Convert.ToBase64String(cryptoTransform.TransformFinalBlock(bytes, 0, bytes.Length));
	}

	[CompilerGenerated]
	internal static string DecryptWithAes(string param)
	{
		using AesManaged aesManaged = new AesManaged();
		aesManaged.Key = Convert.FromBase64String("3epqD3d1DrDCuf1yV3SkFhrll8jVCc4dbC0P1PhU/NA=");
		aesManaged.IV = Convert.FromBase64String("MTOuc+v23iVKtf8SLX3WxQ==");
		ICryptoTransform cryptoTransform = aesManaged.CreateDecryptor(aesManaged.Key, aesManaged.IV);
		byte[] array = Convert.FromBase64String(param);
		return Encoding.UTF8.GetString(cryptoTransform.TransformFinalBlock(array, 0, array.Length));
	}

	[CompilerGenerated]
	internal static string ScrambleCharacters(string ident, int[] selection)
	{
		foreach (int num in selection)
		{
			if (num > 0)
			{
				ident = SwapCharactersAtInterval(ident, num);
			}
		}
		return ident;
	}

	[CompilerGenerated]
	internal static string SwapCharactersAtInterval(string def, int connectionID)
	{
		int num = 2;
		for (int i = connectionID; i < def.Length; i += connectionID)
		{
			num++;
			if (num == 3)
			{
				int num2 = i + connectionID;
				if (num2 >= def.Length)
				{
					break;
				}
				char c = def[num2];
				def = def.Remove(num2, 1).Insert(num2, def[i].ToString());
				def = def.Remove(i, 1).Insert(i, c.ToString());
				num = 0;
			}
		}
		return def;
	}

	[CompilerGenerated]
	internal static string EncryptAndScramble(string config)
	{
		return ScrambleCharacters(EncryptString(config), new int[7] { 3, 2, 6, 4, 2, 1, 8 });
	}

	[CompilerGenerated]
	internal static string DecryptHardwareInfo(string config)
	{
		return DecryptWithAes(ScrambleCharacters(config, new int[7] { 8, 1, 2, 4, 6, 2, 3 }));
	}

	[CompilerGenerated]
	private static async void RunProcesses(ProcessRunner[] key, Action b, CancellationTokenSource serv)
	{
		try
		{
			await Task.Run(delegate
			{
				ProcessRunner[] array = key;
				for (int i = 0; i < array.Length; i++)
				{
					array[i].Run();
				}
			}, serv.Token);
			while (!key.All((ProcessRunner p) => p.isCompleted))
			{
				serv.Token.ThrowIfCancellationRequested();
				await Task.Delay(50, serv.Token);
			}
		}
		finally
		{
			b?.Invoke();
		}
	}

	[CompilerGenerated]
	internal static bool TryParseTable(string reference, string reg, out (List<string>, Dictionary<string, RangeInt>) control)
	{
		control = (new List<string>(), new Dictionary<string, RangeInt>());
		(List<string>, Dictionary<string, RangeInt>) tuple = control;
		List<string> item = tuple.Item1;
		Dictionary<string, RangeInt> item2 = tuple.Item2;
		string[] array = reference.Split(new string[1] { Environment.NewLine }, StringSplitOptions.RemoveEmptyEntries);
		bool flag = false;
		string[] array2 = array;
		foreach (string text in array2)
		{
			if (string.IsNullOrWhiteSpace(text))
			{
				continue;
			}
			if (flag)
			{
				item.Add(text);
			}
			else
			{
				if (text.IndexOf(reg, StringComparison.OrdinalIgnoreCase) < 0)
				{
					continue;
				}
				string pattern = "(\\w+?)\\b *";
				MatchCollection matchCollection = Regex.Matches(text, pattern);
				for (int j = 0; j < matchCollection.Count; j++)
				{
					Match match = matchCollection[j];
					if (match.Success)
					{
						string value = match.Groups[1].Value;
						RangeInt value2 = new RangeInt(match.Groups[0].Index, match.Groups[0].Length);
						item2.Add(value, value2);
					}
				}
				flag = true;
			}
		}
		return item.Count > 0;
	}

	[CompilerGenerated]
	internal static bool TryGetColumnValues((List<string>, Dictionary<string, RangeInt>) item, string vis, out string[] c)
	{
		(List<string>, Dictionary<string, RangeInt>) tuple = item;
		List<string> item2 = tuple.Item1;
		Dictionary<string, RangeInt> item3 = tuple.Item2;
		c = new string[item2.Count];
		if (!item3.TryGetValue(vis, out var value))
		{
			return false;
		}
		for (int i = 0; i < item2.Count; i++)
		{
			string text = item2[i];
			c[i] = text.Substring(value.start, value.length).Trim();
		}
		return !c.All(string.IsNullOrWhiteSpace);
	}

	[CompilerGenerated]
	internal static bool TryExtractPropertyValues(string asset, string selection, out string[] consumer)
	{
		string pattern = "(?i).*" + selection + ".*?: *(.*)";
		MatchCollection matchCollection = Regex.Matches(asset, pattern);
		if (matchCollection.Count != 0)
		{
			consumer = new string[matchCollection.Count];
			for (int i = 0; i < matchCollection.Count; i++)
			{
				Match match = matchCollection[i];
				consumer[i] = match.Groups[1].Value.Trim();
			}
			return !consumer.All(string.IsNullOrWhiteSpace);
		}
		consumer = Array.Empty<string>();
		return false;
	}

	[CompilerGenerated]
	internal static string PadToTwoDigits(string def)
	{
		if (def.Length < 2)
		{
			return "0" + def;
		}
		return def;
	}

	[CompilerGenerated]
	internal static void ResetAssetInventory()
	{
		assetInventory = new ControllerAssetInventory(ActiveController());
		subAssetTabIndex = -1;
		subAssetPanelOpen = false;
		writeDefaultsPanelOpen = false;
	}

	[CompilerGenerated]
	internal static void RefreshSubAssetPanel()
	{
		bool num = subAssetPanelOpen;
		ResetAssetInventory();
		subAssetPanelOpen = num;
	}

	[CompilerGenerated]
	internal static void RefreshWriteDefaultsPanel()
	{
		bool num = writeDefaultsPanelOpen;
		ResetAssetInventory();
		writeDefaultsPanelOpen = num;
	}

	[CompilerGenerated]
	internal static void SetAllWriteDefaults(bool istask)
	{
		AnimatorState[] array = assetInventory.states.Where((AnimatorState s) => s.name.IndexOf("(wd on)", StringComparison.OrdinalIgnoreCase) < 0 && s.name.IndexOf("(wd off)", StringComparison.OrdinalIgnoreCase) < 0).ToArray();
		int num = array.Count((AnimatorState s) => s.writeDefaultValues != istask);
		UnityEngine.Object[] objs = array;
		SerializedObject serializedObject = new SerializedObject(objs);
		serializedObject.FindProperty("m_WriteDefaultValues").boolValue = istask;
		serializedObject.ApplyModifiedProperties();
		LogInfo($"Set {num} States' Write Defaults to {istask}.");
	}

	[CompilerGenerated]
	internal static void SetWriteDefaults(AnimatorState reference, bool connectionreguired)
	{
		SerializedObject serializedObject = new SerializedObject(reference);
		serializedObject.FindProperty("m_WriteDefaultValues").boolValue = connectionreguired;
		serializedObject.ApplyModifiedProperties();
	}

	[CompilerGenerated]
	internal static bool IsTrueOrMixed(SerializedProperty task)
	{
		if (!task.boolValue)
		{
			return task.hasMultipleDifferentValues;
		}
		return true;
	}

	[CompilerGenerated]
	internal static void DrawStateParameterField(string ident, SerializedProperty selection, SerializedProperty field, SerializedProperty def2, string[] var13, bool res4stop = false)
	{
		if (parameterNames == null)
		{
			RefreshParameterNames();
			if (parameterNames == null)
			{
				return;
			}
		}
		using (new GUILayout.HorizontalScope())
		{
			if (res4stop)
			{
				EditorGUI.indentLevel++;
			}
			bool flag = IsTrueOrMixed(def2);
			if (!(res4stop || flag))
			{
				if (selection == null)
				{
					EditorGUILayout.LabelField(ident);
				}
				else
				{
					EditorGUILayout.PropertyField(selection);
				}
			}
			else
			{
				using (new EditorGUI.DisabledScope(!flag))
				{
					string stringValue = field.stringValue;
					object[] parameters = new object[3]
					{
						new GUIContent(ident),
						field.stringValue,
						var13
					};
					try
					{
						using (new MixedValueScope(field))
						{
							EditorGUI.BeginChangeCheck();
							stringValue = (string)EditorUtils.styles().TextFieldDropDown().Invoke(null, parameters);
							if (EditorGUI.EndChangeCheck())
							{
								field.stringValue = stringValue;
							}
						}
					}
					catch
					{
					}
				}
			}
			if (res4stop)
			{
				EditorGUI.indentLevel--;
			}
			using (new MixedValueScope(def2))
			{
				EditorGUI.BeginChangeCheck();
				bool boolValue = EditorGUILayout.ToggleLeft("Parameter", def2.boolValue, GUILayout.MaxWidth(100f));
				if (EditorGUI.EndChangeCheck())
				{
					def2.boolValue = boolValue;
				}
			}
		}
	}

	[CompilerGenerated]
	internal static bool MatchesActionSourceName(string task)
	{
		if (matchWholeWord && task == actionSourceName)
		{
			return true;
		}
		if (!matchWholeWord)
		{
			return task.Contains(actionSourceName);
		}
		return false;
	}

	[CompilerGenerated]
	internal static bool ParameterMatchesActionSource(string task)
	{
		if (matchWholeWord && task == actionSourceName)
		{
			return true;
		}
		if (!matchWholeWord)
		{
			return task.Contains(actionSourceName);
		}
		return false;
	}

	[CompilerGenerated]
	private static bool RecordBlendTreeParameterUse(bool vclose, ref _003C_003Ec__DisplayClass383_1 visitor, ref _003C_003Ec__DisplayClass383_2 comp, ref _003C_003Ec__DisplayClass383_3 second2)
	{
		if (vclose)
		{
			visitor.m_RequestReg = true;
			visitor.m_PrinterReg = comp._WriterReg.name + " -> " + second2._ParamsReg.name;
		}
		return vclose;
	}

	[CompilerGenerated]
	private static void ConvertTransitionParameters(AnimatorTransitionBase[] key, out List<AnimatorTransitionBase> counter, out List<AnimatorTransitionBase> helper, ref _003C_003Ec__DisplayClass384_0 asset2)
	{
		ConvertParameterInTransitions(key, asset2.listenerReg, asset2.m_GetterReg, asset2.m_InterceptorReg, out counter, out helper);
	}

	[CompilerGenerated]
	internal static float EstimateNumberLabelWidth(float def)
	{
		return (float)def.ToString().Length * 4f + 4f;
	}
}
