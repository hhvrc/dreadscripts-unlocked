using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.AnimatedValues;
using UnityEditor.Animations;
using UnityEditor.Callbacks;
using UnityEditor.Compilation;
using UnityEditorInternal;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Networking;
using VRC.Dynamics;
using VRC.SDK3.Avatars.Components;
using VRC.SDK3.Dynamics.Contact.Components;
using VRC.SDK3.Dynamics.PhysBone.Components;

namespace DreadScripts.ADOverhaul;

internal sealed class ADOverhaul
{
	private sealed class ADOverhaulWindow : EditorWindow
	{
		private enum EasyDynamicsFunctions
		{
			EasyGrab,
			EasyTouch,
			EasyPat
		}

		private static int m_Annotation;

		private static readonly string[] _Value = new string[2] { "Easy Dynamics", "Cosmetic" };

		private static readonly ADOEditorUtility.BannerDownloader banner = new ADOEditorUtility.BannerDownloader("https://raw.githubusercontent.com/Dreadrith/DreadScripts/main/Other/DreadBanner.png", requiresvisitor: true, "DreadBanner.png");

		private static EasyDynamicsFunctions selectedFunction = EasyDynamicsFunctions.EasyGrab;

		private static bool candidate;

		private static bool _Expression;

		private static bool _Stub;

		private static bool m_Mock;

		private static bool editorFoldout;

		private static bool handlesFoldout;

		private static bool overlayFoldout;

		[MenuItem("DreadTools/ADOverhaul", false, 6)]
		internal static void ShowWindow()
		{
			EditorWindow.GetWindow<ADOverhaulWindow>(utility: false, "Avatar Dynamics Overhaul", focus: true);
		}

		private void OnGUI()
		{
			if (DrawLicenseGate(this))
			{
				DrawSettingsGUI();
				ADOEditorUtility.Separator();
				DrawLicenseHolderInfo();
				DrawToolHeader();
				DrawAnnouncementBanner();
				banner.Draw(this);
			}
		}

		private void DrawEasyDynamicsGUI()
		{
			using (new GUILayout.HorizontalScope(GUI.skin.box))
			{
				DrawTargetAvatarSelector();
			}
			using (new GUILayout.HorizontalScope(GUI.skin.box))
			{
				selectedFunction = (EasyDynamicsFunctions)(object)EditorGUILayout.EnumPopup(ADOEditorUtility.contents().functionLabel, selectedFunction);
			}
			EditorGUILayout.HelpBox("Under Development", MessageType.Info);
		}

		private void DrawSettingsGUI()
		{
			using (new GUILayout.VerticalScope(GUI.skin.box))
			{
				editorFoldout = EditorGUILayout.Foldout(editorFoldout, "Editor", toggleOnLabelClick: true);
				if (editorFoldout)
				{
					EditorGUI.indentLevel++;
					GetSettings().editorAnimatedFoldouts.DrawContent(ADOEditorUtility.contents().animatedFoldoutsLabel, null);
					EditorGUI.indentLevel--;
				}
			}
			using (new GUILayout.VerticalScope(GUI.skin.box))
			{
				handlesFoldout = EditorGUILayout.Foldout(handlesFoldout, "Handles", toggleOnLabelClick: true);
				if (handlesFoldout)
				{
					EditorGUI.indentLevel++;
					using (new GUILayout.HorizontalScope())
					{
						GetSettings().onSceneNameLabels.DrawContent(ADOEditorUtility.contents().showNameLabelsLabel, null);
						if ((bool)GetSettings().onSceneNameLabels)
						{
							GetSettings().labelColor.DrawContent(GUIContent.none, true);
						}
					}
					GetSettings().generalColor.DrawContent(ADOEditorUtility.contents().generalColorLabel, true);
					GetSettings().activeColor.DrawContent(ADOEditorUtility.contents().activeColorLabel, true);
					GetSettings().inactiveColor.DrawContent(ADOEditorUtility.contents().inactiveColorLabel, true);
					GetSettings().mixedColor.DrawContent(ADOEditorUtility.contents().mixedColorLabel, true);
					GetSettings().selectionColor.DrawContent(ADOEditorUtility.contents().selectionColorLabel, true);
					GetSettings().handleSizeMultiplier.DrawFieldContent(ADOEditorUtility.contents().handleSizeLabel, true, null);
					EditorGUI.indentLevel--;
				}
			}
			using (new GUILayout.VerticalScope(GUI.skin.box))
			{
				overlayFoldout = EditorGUILayout.Foldout(overlayFoldout, "Overlay", toggleOnLabelClick: true);
				if (!overlayFoldout)
				{
					return;
				}
				EditorGUI.indentLevel++;
				using (new GUILayout.HorizontalScope())
				{
					GetSettings().onSceneToolSelection.DrawContent(new GUIContent("Tool Overlay", "Displays the tool selection overlay on the scene view."), null);
					using (new EditorGUI.DisabledScope(!GetSettings().onSceneToolSelection))
					{
						GetSettings().toolSelectionOverlayAlignment.DrawEnumPopup<ADOEditorUtility.PositionFlag>("Position", requiresb: false, null, Array.Empty<GUILayoutOption>());
					}
				}
				using (new GUILayout.HorizontalScope())
				{
					GetSettings().onSceneEditingOverlay.DrawContent(ADOEditorUtility.contents().editingOverlayLabel, null);
					using (new EditorGUI.DisabledScope(!GetSettings().onSceneEditingOverlay))
					{
						GetSettings().toolOverlayAlignment.DrawEnumPopup<ADOEditorUtility.PositionFlag>("Position", requiresb: false, null, Array.Empty<GUILayoutOption>());
					}
				}
				GetSettings().onSceneTooltip.DrawContent(ADOEditorUtility.contents().tooltipsLabel, null);
				EditorGUI.indentLevel--;
			}
		}

		private void OnEnable()
		{
			RefreshSceneAvatars(ref selectedAvatar, ref sceneAvatars, RefreshAvatarTables);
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

		private static bool requestSent;

		private static bool isSearching;

		private static ErrorInfo? pendingError;

		private static ErrorInfo? errorContext;

		private static Action retryAction;

		private static ushort _Policy;

		internal static bool suppressReporting;

		internal static readonly HashSet<ErrorInfo> handledErrors = new HashSet<ErrorInfo>();

		[SpecialName]
		private static float DestroyDic()
		{
			return (float)(int)_Policy / 1f;
		}

		internal static void Run(Action key, ushort cfg_end = 0, string helper = "", ushort indextask2 = 0, bool movepol3 = false, string ident4 = "")
		{
			Run(key, null, cfg_end, helper, indextask2, movepol3, ident4);
		}

		internal static void Run(Action reference, Action attr, ushort length_pool = 0, string spec2 = "", ushort min_asset3 = 0, bool containscust4 = false, string instance5 = "")
		{
			retryAction = attr;
			if (length_pool > 0)
			{
				SetContext(length_pool, spec2, min_asset3);
			}
			try
			{
				reference();
			}
			catch (Exception res)
			{
				if (suppressReporting)
				{
					throw;
				}
				CaptureException(res, containscust4, instance5);
				CompilationPipeline.compilationStarted -= OnCompilationStarted;
				CompilationPipeline.compilationStarted += OnCompilationStarted;
				throw;
			}
		}

		private static void CaptureException(Exception res, bool removecfg = false, string c = "")
		{
			if (!errorContext.HasValue || handledErrors.Contains(errorContext.Value))
			{
				return;
			}
			solution = string.Empty;
			solutionComplete = false;
			requestSent = false;
			responseReceived = false;
			pendingError = new ErrorInfo
			{
				name = errorContext.Value.name,
				id = errorContext.Value.id,
				version = errorContext.Value.version,
				exceptionMessage = res.Message
			};
			if (removecfg)
			{
				switch (EditorUtility.DisplayDialogComplex("Error!", string.IsNullOrWhiteSpace(c) ? "An error has occurred! Do you want to try to find a solution for it?" : c, "Find Solution", "Close", "Ignore"))
				{
				case 0:
					handledErrors.Add(pendingError.Value);
					SetBugReporterOpen(isres: true);
					break;
				case 1:
					OnCompilationStarted(null);
					break;
				case 2:
					handledErrors.Add(pendingError.Value);
					OnCompilationStarted(null);
					break;
				}
			}
		}

		internal static void DrawReportPrompt()
		{
			if (!HasPendingReport())
			{
				return;
			}
			using (new GUILayout.HorizontalScope())
			{
				GUILayout.Label(ADOEditorUtility.contents().error, ADOEditorUtility.styles().iconButton);
				GUILayout.Label("An error has occurred! Do you want to report it?", EditorStyles.boldLabel);
				if (ADOEditorUtility.ClickableButton("Ignore"))
				{
					Respond(calcitem: false);
				}
				if (ADOEditorUtility.ClickableButton("Find Solution"))
				{
					Respond(calcitem: true);
				}
			}
			ADOEditorUtility.Separator();
		}

		internal static bool HasPendingReport()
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

		internal static void SetContext(ushort init_X, string cust = "", ushort no__res = 0)
		{
			errorContext = new ErrorInfo
			{
				id = init_X,
				name = cust,
				version = no__res
			};
		}

		internal static void Reset()
		{
			solution = string.Empty;
			solutionComplete = false;
			suppressReporting = false;
			_Policy = 0;
			errorContext = null;
		}

		internal static void DrawWindow()
		{
			SetBugReporterOpen(isLicensed && pendingError.HasValue);
			if (!requestSent)
			{
				requestSent = true;
				isSearching = true;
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
					isSearching = false;
					RepaintOpenWindowsDelayed();
				});
			}
			DrawPanelHeader(isSearching ? "Finding a solution..." : "Bug Reporter", "If you have found a bug, please report it here!\nNote that the report is not anonymous. Abuse may result in blacklisting.");
			using (new GUILayout.VerticalScope(EditorStyles.helpBox))
			{
				if (!isSearching)
				{
					if (responseReceived)
					{
						if (string.IsNullOrWhiteSpace(solution))
						{
							using (new GUIColorScope(GUIColorScope.ColoringType.FG, ADOEditorUtility.warningColor))
							{
								GUILayout.Label("No solution Found! Please write the steps to reproduce this issue below:");
							}
							bugReportText = EditorGUILayout.TextArea(bugReportText, GUILayout.MinHeight(54f));
							if (!string.IsNullOrWhiteSpace(bugReportText) && bugReportText.Length > 2000)
							{
								bugReportText = bugReportText.Substring(0, 2000);
							}
							if (!string.IsNullOrWhiteSpace(solution))
							{
								return;
							}
							using (new GUILayout.HorizontalScope())
							{
								if (ADOEditorUtility.ClickableButton("Cancel", GUILayout.ExpandWidth(expand: false)))
								{
									SetBugReporterOpen(isres: false);
								}
								using (new EditorGUI.DisabledScope(isSendingBugReport))
								{
									if (!ADOEditorUtility.ClickableButton("Report Issue"))
									{
										return;
									}
									List<(string, string)> list2 = BuildRequestFields("reportbug", new(string, string)[5]
									{
										("bug_id", pendingError.Value.id.ToString()),
										("bug_version", pendingError.Value.version.ToString()),
										("bug_name", pendingError.Value.name),
										("bug_exception", pendingError.Value.exceptionMessage),
										("feedback", Uri.EscapeUriString(bugReportText))
									});
									AppendRequestHash(list2);
									isSendingBugReport = true;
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
										SetBugReporterOpen(isres: false);
										isSendingBugReport = false;
										RepaintOpenWindowsDelayed();
									});
									return;
								}
							}
						}
						if (solutionComplete)
						{
							using (new GUIColorScope(GUIColorScope.ColoringType.FG, ADOEditorUtility.validColor))
							{
								GUILayout.Label("Solution Found!");
							}
						}
						else
						{
							using (new GUIColorScope(GUIColorScope.ColoringType.FG, ADOEditorUtility.warningColor))
							{
								GUILayout.Label("Known issue! Details:");
							}
						}
						EditorGUILayout.Space();
						EditorGUILayout.SelectableLabel(solution, GUI.skin.label, GUILayout.ExpandHeight(expand: false));
						if (ADOEditorUtility.ClickableButton("Ok"))
						{
							SetBugReporterOpen(isres: false);
						}
						return;
					}
					using (new GUILayout.HorizontalScope(EditorStyles.helpBox))
					{
						GUILayout.Label(ADOEditorUtility.contents().error, ADOEditorUtility.styles().iconButton);
						using (new GUIColorScope(GUIColorScope.ColoringType.FG, ADOEditorUtility.errorColor))
						{
							GUILayout.Label("There was an issue contacting the server for a solution.");
						}
					}
					if (ADOEditorUtility.ClickableButton("Cancel"))
					{
						SetBugReporterOpen(isres: false);
					}
				}
				else if (ADOEditorUtility.ClickableButton("Cancel", EditorStyles.toolbarButton))
				{
					SetBugReporterOpen(isres: false);
				}
			}
		}

		internal static void Respond(bool calcitem)
		{
			if (HasPendingReport() && pendingError.HasValue)
			{
				if (handledErrors.Contains(pendingError.Value))
				{
					pendingError = null;
				}
				SetBugReporterOpen(calcitem);
				handledErrors.Add(pendingError.Value);
			}
		}

		internal static void OnCompilationStarted(object ident)
		{
			if (pendingError.HasValue && retryAction != null)
			{
				Run(retryAction, pendingError.Value.id, pendingError.Value.name, pendingError.Value.version);
			}
			retryAction = null;
			CompilationPipeline.compilationStarted -= OnCompilationStarted;
		}
	}

	private sealed class ProcessRunner
	{
		private readonly ProcessStartInfo startInfo;

		private Process process;

		private readonly Action<string> onOutput;

		private readonly Action onFailure;

		private readonly bool ignoreFailure;

		private string output;

		private bool callbackInvoked;

		internal bool isFinished;

		private bool succeeded;

		internal ProcessRunner(string info, Action<string> second, bool iscontrol = false, bool iscust2 = false, Action v3 = null)
		{
			startInfo = new ProcessStartInfo(iscontrol ? "cmd.exe" : "powershell.exe")
			{
				CreateNoWindow = true,
				UseShellExecute = false,
				RedirectStandardInput = false,
				RedirectStandardOutput = true,
				Arguments = "/c " + info
			};
			string folderPath = Environment.GetFolderPath(Environment.SpecialFolder.System);
			startInfo.WorkingDirectory = folderPath;
			if (!iscontrol)
			{
				string text = Path.Combine(folderPath, "WindowsPowerShell", "v1.0");
				if (Directory.Exists(text))
				{
					startInfo.WorkingDirectory = text;
				}
			}
			onOutput = second;
			onFailure = v3;
			ignoreFailure = iscust2;
		}

		internal void Run()
		{
			output = string.Empty;
			succeeded = false;
			isFinished = false;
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
				Complete();
			}
			catch (Exception ex)
			{
				succeeded = false;
				output = "Failure! Exception: " + ex.Message + "\n" + ex.StackTrace;
				process?.Close();
				process?.Dispose();
				Complete();
			}
			process.WaitForExit();
		}

		private void Complete()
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
				if (succeeded || ignoreFailure)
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
				isFinished = true;
			}
		}
	}

	[DefaultMember("Item")]
	internal readonly struct JsonObject
	{
		private readonly string raw;

		private readonly Dictionary<string, JsonValue> values;

		internal readonly bool isEmpty;

		private static object PostGlobal;

		internal JsonObject(string def)
		{
			raw = def;
			MatchCollection matchCollection = Regex.Matches(def, "\"(.*?)\":(?:(?:\"(.*?)\")|(?:(.*?)[,}]))");
			int count = matchCollection.Count;
			if (count == 0)
			{
				isEmpty = true;
				values = null;
				return;
			}
			isEmpty = false;
			values = new Dictionary<string, JsonValue>();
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
					values[value] = new JsonValue(value2);
				}
			}
		}

		[SpecialName]
		internal JsonValue Item(string reference)
		{
			values.TryGetValue(reference, out var value);
			return value;
		}

		public override string ToString()
		{
			return raw;
		}

		public string ToString(bool overridedef)
		{
			if (!overridedef)
			{
				return ToString();
			}
			StringBuilder stringBuilder = new StringBuilder();
			stringBuilder.AppendLine("{");
			foreach (KeyValuePair<string, JsonValue> value in values)
			{
				stringBuilder.AppendLine($"{value.Key}: {value.Value},");
			}
			stringBuilder.Append("}");
			return stringBuilder.ToString();
		}

		internal static bool CallGlobal()
		{
			return PostGlobal == null;
		}
	}

	internal readonly struct JsonValue
	{
		internal readonly string raw;

		internal readonly string stringValue;

		internal readonly bool boolValue;

		internal readonly float floatValue;

		internal readonly bool hasValue;

		internal static object InterruptGlobal;

		internal JsonValue(string def)
		{
			raw = def;
			hasValue = true;
			if (def.Length <= 1)
			{
				stringValue = def;
			}
			else if (def.StartsWith("\"") && def.EndsWith("\""))
			{
				stringValue = ((def.Length == 2) ? string.Empty : def.Substring(1, def.Length - 2));
			}
			else
			{
				stringValue = def;
			}
			boolValue = stringValue == "true";
			float.TryParse(stringValue, out floatValue);
		}

		public override string ToString()
		{
			return stringValue;
		}

		public static implicit operator string(JsonValue first)
		{
			return first.stringValue;
		}

		public static implicit operator bool(JsonValue param)
		{
			return param.boolValue;
		}

		public static implicit operator float(JsonValue first)
		{
			return first.floatValue;
		}

		internal static bool UpdateGlobal()
		{
			return InterruptGlobal == null;
		}
	}

	internal enum CustomLogType
	{
		Regular,
		Warning,
		Error
	}

	[Serializable]
	private class ADOSettings
	{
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

			public SettingsChangeScope(Action def = null)
			{
				onChanged = def;
				previousDeferred = IsDeferred();
				SetDeferred(checkinfo: true);
				changeCheck = new EditorGUI.ChangeCheckScope();
			}

			public void Dispose()
			{
				bool changed = changeCheck.changed;
				changeCheck.Dispose();
				if (changed)
				{
					onChanged?.Invoke();
					Save();
				}
				SetDeferred(previousDeferred);
			}

			public static implicit operator bool(SettingsChangeScope init)
			{
				return init.changeCheck.changed;
			}
		}

		internal class SettingsDeferScope : IDisposable
		{
			private readonly bool previousDeferred;

			public SettingsDeferScope()
			{
				previousDeferred = IsDeferred();
				SetDeferred(checkinfo: true);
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
			internal void SetValue(bool useres)
			{
				if (_value != useres)
				{
					_value = useres;
					onChange?.Invoke();
					Save();
				}
			}

			internal BoolSetting(bool compareinit, Action cust = null)
			{
				defaultValue = compareinit;
				_value = compareinit;
				onChange = cust;
			}

			internal void Toggle()
			{
				SetValue(!_value);
			}

			internal void Draw(string spec, GUIStyle token = null, params GUILayoutOption[] options)
			{
				DrawContent(new GUIContent(spec), token, options);
			}

			internal void DrawContent(GUIContent config, GUIStyle ord = null, params GUILayoutOption[] options)
			{
				if (ord == null)
				{
					SetValue(EditorGUILayout.Toggle(config, GetValue(), options));
				}
				else
				{
					SetValue(EditorGUILayout.Toggle(config, GetValue(), ord, options));
				}
			}

			internal void DrawButton(string asset, string second = null, bool filterneeded = false, Color? res2 = null, Color? value3 = null, params GUILayoutOption[] options)
			{
				DrawButtonContent(string.IsNullOrEmpty(asset) ? GUIContent.none : new GUIContent(asset), string.IsNullOrEmpty(second) ? GUIContent.none : new GUIContent(second), filterneeded, res2, value3, options);
			}

			internal void DrawButtonContent(GUIContent asset, GUIContent col = null, bool forcerole = false, Color? token2 = null, Color? info3 = null, params GUILayoutOption[] options)
			{
				token2 = token2 ?? GUI.backgroundColor;
				info3 = info3 ?? GUI.backgroundColor;
				Color backgroundColor = GUI.backgroundColor;
				GUI.backgroundColor = (GetValue() ? token2.Value : info3.Value);
				SetValue(GUILayout.Toggle(GetValue(), (GetValue() || col == null) ? asset : col, forcerole ? EditorStyles.toolbarButton : GUI.skin.button, options));
				GUI.backgroundColor = backgroundColor;
			}

			public static implicit operator bool(BoolSetting res)
			{
				return res._value;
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

			internal readonly Action onChanged;

			[SpecialName]
			internal float GetValue()
			{
				return _value;
			}

			[SpecialName]
			internal void SetValue(float var1)
			{
				if (_value != var1)
				{
					_value = var1;
					onChanged?.Invoke();
					Save();
				}
			}

			internal FloatSetting(float last, Action selection = null)
			{
				defaultValue = last;
				_value = last;
				onChanged = selection;
			}

			internal void DrawField(string res, bool setresult = true, GUIStyle template = null, params GUILayoutOption[] options)
			{
				DrawFieldContent(new GUIContent(res), setresult, template, options);
			}

			internal void DrawFieldWithLabelWidth(string i, float b, bool isserv = true, GUIStyle spec2 = null, params GUILayoutOption[] options)
			{
				EditorGUIUtility.labelWidth = b;
				DrawFieldContent(new GUIContent(i), isserv, spec2, options);
				EditorGUIUtility.labelWidth = 0f;
			}

			internal void DrawFieldContent(GUIContent asset, bool readresult = true, GUIStyle proc = null, params GUILayoutOption[] options)
			{
				using (new GUILayout.HorizontalScope())
				{
					SetValue((proc != null) ? EditorGUILayout.FloatField(asset, GetValue(), proc, options) : EditorGUILayout.FloatField(asset, GetValue(), options));
					if (readresult && GUILayout.Button(ADOEditorUtility.contents().reset, ADOEditorUtility.styles().tightLabel, GUILayout.Width(18f), GUILayout.Height(18f)))
					{
						Reset();
					}
				}
			}

			internal void DrawFieldWithLabelWidthContent(GUIContent instance, float connection, bool isdic = true, GUIStyle info2 = null, params GUILayoutOption[] options)
			{
				EditorGUIUtility.labelWidth = connection;
				DrawFieldContent(instance, isdic, info2, options);
				EditorGUIUtility.labelWidth = 0f;
			}

			internal void DrawSlider(string first, float cont, float temp, bool iscounter2 = true, params GUILayoutOption[] options)
			{
				DrawSliderContent(new GUIContent(first), cont, temp, iscounter2, options);
			}

			internal void DrawSliderContent(GUIContent reference, float second, float consumer, bool isord2 = true, params GUILayoutOption[] options)
			{
				using (new GUILayout.HorizontalScope())
				{
					SetValue(EditorGUILayout.Slider(reference, GetValue(), second, consumer, options));
					if (isord2 && GUILayout.Button(ADOEditorUtility.contents().reset, ADOEditorUtility.styles().tightLabel, GUILayout.Width(18f), GUILayout.Height(18f)))
					{
						Reset();
					}
				}
			}

			internal void DrawNormalizedSlider(string instance, bool containsselection = true, params GUILayoutOption[] options)
			{
				DrawNormalizedSliderContent(new GUIContent(instance), containsselection, options);
			}

			internal void DrawNormalizedSliderContent(GUIContent param, bool requirescaller = true, params GUILayoutOption[] options)
			{
				DrawSliderContent(param, 0f, 1f, requirescaller, options);
			}

			internal override void Reset()
			{
				SetValue((float)defaultValue);
			}

			public static implicit operator int(FloatSetting param)
			{
				return (int)param._value;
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

			internal EnumSetting(int ident_size, Action attr = null)
				: base(ident_size, attr)
			{
			}

			internal T GetEnumValue<T>() where T : Enum
			{
				return (T)(object)IntValue;
			}

			internal void DrawIntFieldContent(GUIContent value, GUIStyle caller = null, params GUILayoutOption[] options)
			{
				IntValue = ((caller != null) ? EditorGUILayout.IntField(value, IntValue, caller, options) : EditorGUILayout.IntField(value, IntValue, options));
			}

			internal void DrawIntField(string param, GUIStyle caller = null, params GUILayoutOption[] options)
			{
				DrawIntFieldContent(new GUIContent(param), caller, options);
			}

			internal void DrawEnumPopupContent<T>(GUIContent v, bool ispol = false, GUIStyle util = null, params GUILayoutOption[] options) where T : Enum
			{
				if (ispol)
				{
					IntValue = ((util == null) ? ((int)(object)EditorGUILayout.EnumFlagsField(v, (T)(object)IntValue, options)) : ((int)(object)EditorGUILayout.EnumFlagsField(v, (T)(object)IntValue, util, options)));
				}
				else
				{
					IntValue = ((util == null) ? ((int)(object)EditorGUILayout.EnumPopup(v, (T)(object)IntValue, options)) : ((int)(object)EditorGUILayout.EnumPopup(v, (T)(object)IntValue, util, options)));
				}
			}

			internal void DrawEnumPopup<T>(string key, bool requiresb = false, GUIStyle res = null, params GUILayoutOption[] options) where T : Enum
			{
				DrawEnumPopupContent<T>(new GUIContent(key), requiresb, res, options);
			}

			internal static EnumSetting FromEnum<T>(T v, Action pred = null) where T : Enum
			{
				return new EnumSetting((int)(object)v, pred);
			}

			public static implicit operator int(EnumSetting ident)
			{
				return ident.IntValue;
			}

			public static implicit operator float(EnumSetting last)
			{
				return last.IntValue;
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

			internal Action onChanged;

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
					onChanged?.Invoke();
					Save();
				}
			}

			internal void Initialize(Vector3 reference, Action result)
			{
				defaultValue = reference;
				onChanged = result;
				_valueX = reference.x;
				_valueY = reference.y;
				_valueZ = reference.z;
			}

			internal VectorSetting(Vector3 def, Action pred = null)
			{
				Initialize(def, pred);
			}

			internal VectorSetting(float last, float visitor, float third, Action config2 = null)
			{
				Initialize(new Vector3(last, visitor, third), config2);
			}

			internal VectorSetting(float info, float result, Action temp = null)
			{
				Initialize(new Vector3(info, result), temp);
			}

			internal void DrawVector2FieldContent(GUIContent value, params GUILayoutOption[] options)
			{
				using (new GUILayout.HorizontalScope())
				{
					GUILayout.Label(value, GUILayout.MaxWidth(117f));
					SetValue(EditorGUILayout.Vector2Field(GUIContent.none, GetValue(), options));
					if (GUILayout.Button(ADOEditorUtility.contents().reset, ADOEditorUtility.styles().tightLabel, GUILayout.Width(18f), GUILayout.Height(18f)))
					{
						Reset();
					}
				}
			}

			internal void DrawVector2Field(string v, params GUILayoutOption[] options)
			{
				DrawVector2FieldContent(new GUIContent(v), options);
			}

			internal void DrawVector3FieldContent(GUIContent reference, params GUILayoutOption[] options)
			{
				SetValue(EditorGUILayout.Vector3Field(reference, GetValue(), options));
			}

			internal void DrawVector3Field(string config, params GUILayoutOption[] options)
			{
				DrawVector3FieldContent(new GUIContent(config), options);
			}

			internal override void Reset()
			{
				SetValue((Vector3)defaultValue);
			}

			public static implicit operator Vector3(VectorSetting item)
			{
				return item.GetValue();
			}

			public static implicit operator Vector2(VectorSetting first)
			{
				return first.GetValue();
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
			internal void SetValue(string init)
			{
				if (_value != init)
				{
					_value = init;
					onChanged?.Invoke();
					Save();
				}
			}

			internal StringSetting(string first = "", Action selection = null)
			{
				defaultValue = first;
				_value = first;
				onChanged = selection;
			}

			internal override void Reset()
			{
				SetValue((string)defaultValue);
			}

			public override string ToString()
			{
				return GetValue();
			}

			public static implicit operator string(StringSetting v)
			{
				return v._value;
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
			internal void SetValue(Color config)
			{
				r = config.r;
				g = config.g;
				b = config.b;
				a = config.a;
				onChange?.Invoke();
				Save();
			}

			internal ColorSetting(float info, float map, float proc, float connection2 = 1f, Action visitor3 = null)
			{
				Color color = new Color(info, map, proc, connection2);
				defaultValue = color;
				r = info;
				g = map;
				b = proc;
				a = connection2;
				onChange = visitor3;
			}

			internal ColorSetting(Color first, Action ord = null)
			{
				defaultValue = first;
				r = first.r;
				g = first.g;
				b = first.b;
				a = first.a;
				onChange = ord;
			}

			internal void Draw(string reference, bool canselection = true, params GUILayoutOption[] options)
			{
				DrawContent(new GUIContent(reference), canselection, options);
			}

			internal void DrawContent(GUIContent asset, bool rejectmap = true, params GUILayoutOption[] options)
			{
				using (new GUILayout.HorizontalScope())
				{
					SetValue(EditorGUILayout.ColorField(asset, GetValue(), options));
					if (rejectmap && GUILayout.Button(ADOEditorUtility.contents().reset, ADOEditorUtility.styles().tightLabel, GUILayout.Width(18f), GUILayout.Height(18f)))
					{
						Reset();
					}
				}
			}

			internal override void Reset()
			{
				SetValue((Color)defaultValue);
			}

			public static implicit operator Color(ColorSetting def)
			{
				return def.GetValue();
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
			internal void SetValue(UnityEngine.Object ident)
			{
				if (cachedObject != ident)
				{
					cachedObject = ident;
					if (ident == null)
					{
						guid = string.Empty;
						localID = 0L;
					}
					else
					{
						AssetDatabase.TryGetGUIDAndLocalFileIdentifier(ident, out guid, out localID);
					}
					onChange?.Invoke();
					Save();
				}
			}

			internal ObjectReferenceSetting(Type first, string ord = "", long offset_dic = 0L, Action first2 = null)
			{
				objectType = first;
				defaultGuid = ord;
				defaultLocalID = offset_dic;
				guid = ord;
				localID = offset_dic;
				onChange = first2;
			}

			internal void Draw(string param, bool ismap = true, params GUILayoutOption[] options)
			{
				DrawContent(new GUIContent(param), ismap, options);
			}

			internal void DrawContent(GUIContent config, bool isreg = true, params GUILayoutOption[] options)
			{
				using (new GUILayout.HorizontalScope())
				{
					SetValue(EditorGUILayout.ObjectField(config, GetValue(), objectType, allowSceneObjects: false, options));
					if (isreg && GUILayout.Button(ADOEditorUtility.contents().reset, ADOEditorUtility.styles().tightLabel, GUILayout.Width(18f), GUILayout.Height(18f)))
					{
						Reset();
					}
				}
			}

			private static T LoadAsset<T>(string instance, long visitor_start) where T : UnityEngine.Object
			{
				if (string.IsNullOrWhiteSpace(instance))
				{
					return null;
				}
				if (visitor_start == 0L)
				{
					return AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(instance));
				}
				UnityEngine.Object[] array = AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GUIDToAssetPath(instance));
				int num = 0;
				UnityEngine.Object obj;
				while (true)
				{
					if (num < array.Length)
					{
						obj = array[num];
						AssetDatabase.TryGetGUIDAndLocalFileIdentifier(obj, out string _, out long localId);
						if (localId == visitor_start)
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

			public static implicit operator bool(ObjectReferenceSetting init)
			{
				return init.GetValue();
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

		private static bool savingDisabled;

		private static bool savePending;

		private static bool deferred;

		private static FieldInfo[] nonSerializedFields;

		private static ADOSettings instance;

		internal static Action onCleared;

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
		internal BoolSetting u_updateHidden = new BoolSetting(compareinit: false);

		[SerializeField]
		internal BoolSetting u_announcementHidden = new BoolSetting(compareinit: false);

		[SerializeField]
		internal BoolSetting a_HasSucceededLastVerification = new BoolSetting(compareinit: false);

		[SerializeField]
		internal BoolSetting a_VerifyOnDisplay = new BoolSetting(compareinit: true);

		[SerializeField]
		internal BoolSetting a_VerifyOnProjectLoad = new BoolSetting(compareinit: false);

		[SerializeField]
		internal BoolSetting gizmosActive = new BoolSetting(compareinit: true, PhysBoneEditor.ApplyGlobalGizmoSettings);

		[SerializeField]
		internal BoolSetting globalGizmo = new BoolSetting(compareinit: true, PhysBoneEditor.ApplyGlobalGizmoSettings);

		[SerializeField]
		internal BoolSetting editorAnimatedFoldouts = new BoolSetting(compareinit: true);

		[SerializeField]
		internal BoolSetting onSceneNameLabels = new BoolSetting(compareinit: true);

		[SerializeField]
		internal BoolSetting onSceneToolSelection = new BoolSetting(compareinit: true);

		[SerializeField]
		internal BoolSetting onSceneToolSelectionAlwaysVisible = new BoolSetting(compareinit: true);

		[SerializeField]
		internal BoolSetting onSceneEditingOverlay = new BoolSetting(compareinit: true);

		[SerializeField]
		internal BoolSetting onSceneOverlayInterceptsClick = new BoolSetting(compareinit: true);

		[SerializeField]
		internal BoolSetting onSceneTooltip = new BoolSetting(compareinit: true);

		[SerializeField]
		internal BoolSetting ignoreSceneClicks = new BoolSetting(compareinit: true);

		[SerializeField]
		internal BoolSetting hideToolsDuringTesting = new BoolSetting(compareinit: true);

		[SerializeField]
		internal BoolSetting hasReadColliderTestingWarning = new BoolSetting(compareinit: false);

		[SerializeField]
		internal EnumSetting toolSelectionOverlayAlignment = EnumSetting.FromEnum(ADOEditorUtility.PositionFlag.BottomLeft);

		[SerializeField]
		internal EnumSetting toolOverlayAlignment = EnumSetting.FromEnum(ADOEditorUtility.PositionFlag.BottomRight);

		[SerializeField]
		internal FloatSetting gizmoBoneOpacity = new FloatSetting(0.5f, PhysBoneEditor.ApplyGlobalGizmoSettings);

		[SerializeField]
		internal FloatSetting gizmoLimitOpacity = new FloatSetting(0.5f, PhysBoneEditor.ApplyGlobalGizmoSettings);

		[SerializeField]
		internal FloatSetting handleSizeMultiplier = new FloatSetting(1f);

		[SerializeField]
		internal ColorSetting labelColor = new ColorSetting(1f, 1f, 1f);

		[SerializeField]
		internal ColorSetting generalColor = new ColorSetting(1f, 1f, 1f);

		[SerializeField]
		internal ColorSetting activeColor = new ColorSetting(0.56f, 0.94f, 0.47f);

		[SerializeField]
		internal ColorSetting inactiveColor = new ColorSetting(1f, 0f, 0.3765f);

		[SerializeField]
		internal ColorSetting mixedColor = new ColorSetting(1f, 0.65f, 0f);

		[SerializeField]
		internal ColorSetting selectionColor = new ColorSetting(1f, 0.65f, 0f);

		[SpecialName]
		internal static bool IsDeferred()
		{
			return deferred;
		}

		[SpecialName]
		internal static void SetDeferred(bool checkinfo)
		{
			bool num = deferred;
			deferred = checkinfo;
			if (num && !deferred && savePending)
			{
				Save();
			}
		}

		[SpecialName]
		internal static ADOSettings Instance()
		{
			if (instance == null)
			{
				Load();
			}
			return instance;
		}

		private ADOSettings()
		{
			nonSerializedFields = (from m in typeof(ADOSettings).GetFields(BindingFlags.Instance | BindingFlags.NonPublic)
				where m.IsDefined(typeof(NonSerializedSettingAttribute), inherit: false)
				select m).ToArray();
		}

		internal static void Save()
		{
			savePending = false;
			if (deferred)
			{
				savePending = true;
			}
			else
			{
				if (savingDisabled)
				{
					return;
				}
				StringBuilder stringBuilder = new StringBuilder("MAIN[" + JsonUtility.ToJson(Instance()) + "]\u200b\u200b\u200b");
				FieldInfo[] array = nonSerializedFields;
				foreach (FieldInfo fieldInfo in array)
				{
					try
					{
						string text = EditorJsonUtility.ToJson(fieldInfo.GetValue(Instance()));
						stringBuilder.Append(fieldInfo.Name + "[" + text + "]\u200b\u200b\u200b");
					}
					catch (Exception message)
					{
						UnityEngine.Debug.LogError(message);
					}
				}
				string value = stringBuilder.ToString();
				EditorPrefs.SetString("No1lKII9IzcBAbihub6nCg==SettingsJSON", value);
			}
		}

		private static void Load()
		{
			string text = string.Empty;
			if (EditorPrefs.HasKey("No1lKII9IzcBAbihub6nCg==SettingsJSON"))
			{
				text = EditorPrefs.GetString("No1lKII9IzcBAbihub6nCg==SettingsJSON", string.Empty);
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
				instance = JsonUtility.FromJson<ADOSettings>(value);
			}
			if (instance == null)
			{
				instance = new ADOSettings();
			}
			FieldInfo[] array = nonSerializedFields;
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

		internal static void PromptClear()
		{
			if (EditorUtility.DisplayDialog("Clearing Settings", "Are you sure you want to clear the settings?", "Clear", "Cancel"))
			{
				Clear();
			}
		}

		internal static void Clear()
		{
			instance = new ADOSettings();
			FieldInfo[] array = nonSerializedFields;
			foreach (FieldInfo fieldInfo in array)
			{
				fieldInfo.SetValue(instance, Activator.CreateInstance(fieldInfo.FieldType));
			}
			onCleared?.Invoke();
			Save();
		}

		[SpecialName]
		internal Color[] StateColors()
		{
			return new Color[3] { inactiveColor, activeColor, mixedColor };
		}
	}

	private sealed class ContactReceiverEditor : Editor
	{
		private static readonly AnimBool[] sectionFoldouts = new AnimBool[3]
		{
			new AnimBool(value: true),
			new AnimBool(),
			new AnimBool()
		};

		private static bool editorOverrideEnabled = true;

		private ReorderableList collisionTagsList;

		private SerializedProperty shapeType;

		private SerializedProperty rootTransform;

		private SerializedProperty radius;

		private SerializedProperty height;

		private SerializedProperty position;

		private SerializedProperty rotation;

		private SerializedProperty collisionTags;

		private SerializedProperty allowSelf;

		private SerializedProperty allowOthers;

		private SerializedProperty localOnly;

		private SerializedProperty receiverType;

		private SerializedProperty parameter;

		private SerializedProperty minVelocity;

		private static Type targetComponentType;

		private static Type originalEditorType;

		public override void OnInspectorGUI()
		{
			if (!DrawLicenseGate())
			{
				if (!isLicensed)
				{
					DrawUnlicensedNotice(ToggleEditor);
				}
			}
			else
			{
				if (!((Func<bool>)delegate
				{
					using HMACSHA256 hMACSHA = new HMACSHA256(Encoding.UTF8.GetBytes("of,ejcX?$0 &n*Uc{lG6_vk5)i!F:;/B]asd(H8[N 2lGc~H+rNjZafKv!W< -LypW.GY]U$w&>'htNSyCuYlEYmnmqX_cpVbS)nBoB=T)*A=ay`phI qK_$*1;O KG?" + licenseKey));
					return licenseToken == Convert.ToBase64String(hMACSHA.ComputeHash(Encoding.UTF8.GetBytes(currentDateStamp + hardwareId)));
				})())
				{
					return;
				}
				base.serializedObject.Update();
				CacheProperties();
				DrawFoldoutBox("Shape", sectionFoldouts[0], null, delegate
				{
					DrawShapeProperties(TargetObject(), new SerializedProperty[6] { shapeType, rootTransform, radius, height, position, rotation }, UpdateShapeCapabilities, testtask2: false);
				});
				DrawFoldoutBox("Receiver", sectionFoldouts[1], null, delegate
				{
					DrawTargetAvatarSelector();
					EditorGUILayout.PropertyField(receiverType);
					DrawAvatarParameterField(parameter);
					if (receiverType.hasMultipleDifferentValues || receiverType.enumValueIndex == 1)
					{
						EditorGUILayout.PropertyField(minVelocity);
					}
					ContactReceiver contactReceiver = TargetObject() as ContactReceiver;
					if (contactReceiver != null && Application.isPlaying && !base.serializedObject.isEditingMultipleObjects && !string.IsNullOrEmpty(contactReceiver.parameter))
					{
						EditorGUI.indentLevel++;
						using (new EditorGUI.DisabledScope(disabled: true))
						{
							EditorGUILayout.FloatField(contactReceiver.parameter, contactReceiver.paramValue);
						}
						EditorGUI.indentLevel--;
					}
				});
				DrawFoldoutBox("Filtering", sectionFoldouts[2], null, delegate
				{
					DrawTargetAvatarSelector();
					using (new GUILayout.HorizontalScope())
					{
						DrawPropertyToggleButton(allowSelf, allowSelf.GetContent(), null);
						DrawPropertyToggleButton(allowOthers, allowOthers.GetContent(), null);
						DrawPropertyToggleButton(localOnly, localOnly.GetContent(), null);
					}
					collisionTagsList.DoLayoutList();
				});
				base.serializedObject.ApplyModifiedProperties();
				DrawLicenseHolderInfo();
				DrawToolHeader();
			}
		}

		private void OnSceneGUI()
		{
			DrawShapeHandles(TargetObject(), base.targets, 2, Color.cyan);
		}

		private void DrawCollisionTag(Rect instance, int remove_POLAt, bool nofield, bool isitem2)
		{
			DrawCollisionTagElement(collisionTags, instance, remove_POLAt);
		}

		private void UpdateShapeCapabilities()
		{
			base.serializedObject.ApplyModifiedProperties();
			bool flag = false;
			bool flag2 = false;
			bool flag3 = false;
			UnityEngine.Object[] array = base.targets;
			for (int i = 0; i < array.Length; i++)
			{
				VRCContactReceiver vRCContactReceiver = (VRCContactReceiver)array[i];
				if (flag3 && flag2 && flag)
				{
					break;
				}
				switch ((int)vRCContactReceiver.shapeType)
				{
				default:
					flag = true;
					break;
				case 1:
					flag = true;
					flag2 = true;
					flag3 = true;
					break;
				case 0:
					flag3 = true;
					break;
				}
			}
			SetShapeCapabilities(flag3, flag2, flag);
		}

		private void CacheProperties()
		{
			rootTransform = base.serializedObject.FindProperty("rootTransform");
			shapeType = base.serializedObject.FindProperty("shapeType");
			radius = base.serializedObject.FindProperty("radius");
			height = base.serializedObject.FindProperty("height");
			position = base.serializedObject.FindProperty("position");
			rotation = base.serializedObject.FindProperty("rotation");
			collisionTags = base.serializedObject.FindProperty("collisionTags");
			allowSelf = base.serializedObject.FindProperty("allowSelf");
			allowOthers = base.serializedObject.FindProperty("allowOthers");
			localOnly = base.serializedObject.FindProperty("localOnly");
			receiverType = base.serializedObject.FindProperty("receiverType");
			parameter = base.serializedObject.FindProperty("parameter");
			minVelocity = base.serializedObject.FindProperty("minVelocity");
			collisionTagsList = new ReorderableList(base.serializedObject, collisionTags, draggable: true, displayHeader: true, displayAddButton: true, displayRemoveButton: false)
			{
				drawElementCallback = DrawCollisionTag,
				drawHeaderCallback = DrawCollisionTagsHeader
			};
		}

		private void OnEnable()
		{
			ResetFoldouts(sectionFoldouts, Repaint);
			InitializeShapeInspector(UpdateShapeCapabilities);
		}

		private void OnDisable()
		{
			SetShapeEditOverlayActive(compareres: false);
		}

		[MenuItem("CONTEXT/VRCContactReceiver/ADOverhaul/To Sender", false, 897)]
		private static void ConvertToSender(MenuCommand param)
		{
			if (RequireLicense())
			{
				VRCContactReceiver obj = (VRCContactReceiver)param.context;
				obj.CopyToContactSender(obj.gameObject);
				Undo.DestroyObjectImmediate(obj);
			}
		}

		[MenuItem("CONTEXT/VRCContactReceiver/ADOverhaul/To Collider", false, 898)]
		private static void ConvertToCollider(MenuCommand init)
		{
			if (RequireLicense())
			{
				VRCContactReceiver obj = (VRCContactReceiver)init.context;
				obj.CopyToPhysBoneCollider(obj.gameObject);
				Undo.DestroyObjectImmediate(obj);
			}
		}

		[MenuItem("CONTEXT/VRCContactReceiver/ADOverhaul/Toggle Editor", false, 899)]
		private static void ToggleEditor()
		{
			SetEditorOverride(editorOverrideEnabled);
		}

		internal static void SetEditorOverride(bool islast = false)
		{
			if (targetComponentType == null)
			{
				targetComponentType = ADOEditorUtility.FindType("VRCContactReceiver");
			}
			if (originalEditorType == null)
			{
				originalEditorType = ADOEditorUtility.FindType("VRCContactReceiverEditor");
			}
			editorOverrideEnabled = !islast;
			ADOEditorUtility.OverrideCustomEditor(targetComponentType, editorOverrideEnabled ? typeof(ContactReceiverEditor) : originalEditorType);
		}

		[CompilerGenerated]
		private void DrawShapeSection()
		{
			DrawShapeProperties(TargetObject(), new SerializedProperty[6] { shapeType, rootTransform, radius, height, position, rotation }, UpdateShapeCapabilities, testtask2: false);
		}

		[CompilerGenerated]
		private void DrawReceiverSection()
		{
			DrawTargetAvatarSelector();
			EditorGUILayout.PropertyField(receiverType);
			DrawAvatarParameterField(parameter);
			if (receiverType.hasMultipleDifferentValues || receiverType.enumValueIndex == 1)
			{
				EditorGUILayout.PropertyField(minVelocity);
			}
			ContactReceiver contactReceiver = TargetObject() as ContactReceiver;
			if (contactReceiver != null && Application.isPlaying && !base.serializedObject.isEditingMultipleObjects && !string.IsNullOrEmpty(contactReceiver.parameter))
			{
				EditorGUI.indentLevel++;
				using (new EditorGUI.DisabledScope(disabled: true))
				{
					EditorGUILayout.FloatField(contactReceiver.parameter, contactReceiver.paramValue);
				}
				EditorGUI.indentLevel--;
			}
		}

		[CompilerGenerated]
		private void DrawFilteringSection()
		{
			DrawTargetAvatarSelector();
			using (new GUILayout.HorizontalScope())
			{
				DrawPropertyToggleButton(allowSelf, allowSelf.GetContent(), null);
				DrawPropertyToggleButton(allowOthers, allowOthers.GetContent(), null);
				DrawPropertyToggleButton(localOnly, localOnly.GetContent(), null);
			}
			collisionTagsList.DoLayoutList();
		}

		UnityEngine.Object TargetObject()
		{
			return base.target;
		}
	}

	private sealed class ContactSenderEditor : Editor
	{
		private static readonly AnimBool[] sectionFoldouts = new AnimBool[2]
		{
			new AnimBool(value: true),
			new AnimBool()
		};

		private static bool editorOverrideEnabled = true;

		private ReorderableList collisionTagsList;

		private SerializedProperty shapeType;

		private SerializedProperty rootTransform;

		private SerializedProperty radius;

		private SerializedProperty height;

		private SerializedProperty position;

		private SerializedProperty rotation;

		private SerializedProperty collisionTags;

		private static Type targetComponentType;

		private static Type originalEditorType;

		public override void OnInspectorGUI()
		{
			if (!DrawLicenseGate())
			{
				if (!isLicensed)
				{
					DrawUnlicensedNotice(ToggleEditor);
				}
			}
			else
			{
				if (!((Func<bool>)delegate
				{
					using HMACSHA256 hMACSHA = new HMACSHA256(Encoding.UTF8.GetBytes("of,ejcX?$0 &n*Uc{lG6_vk5)i!F:;/B]asd(H8[N 2lGc~H+rNjZafKv!W< -LypW.GY]U$w&>'htNSyCuYlEYmnmqX_cpVbS)nBoB=T)*A=ay`phI qK_$*1;O KG?" + licenseKey));
					return licenseToken == Convert.ToBase64String(hMACSHA.ComputeHash(Encoding.UTF8.GetBytes(currentDateStamp + hardwareId)));
				})())
				{
					return;
				}
				base.serializedObject.Update();
				CacheProperties();
				DrawFoldoutBox("Shape", sectionFoldouts[0], null, delegate
				{
					DrawShapeProperties(TargetObject(), new SerializedProperty[6] { shapeType, rootTransform, radius, height, position, rotation }, UpdateShapeCapabilities, testtask2: false);
				});
				DrawFoldoutBox("Filtering", sectionFoldouts[1], null, delegate
				{
					DrawTargetAvatarSelector();
					using (new GUILayout.VerticalScope())
					{
						collisionTagsList.DoLayoutList();
					}
				});
				base.serializedObject.ApplyModifiedProperties();
				DrawLicenseHolderInfo();
				DrawToolHeader();
			}
		}

		private void OnSceneGUI()
		{
			DrawShapeHandles(TargetObject(), base.targets, 1, Color.yellow);
		}

		private void DrawCollisionTag(Rect var1, int indexOf_col, bool containsfilter, bool outputasset2)
		{
			DrawCollisionTagElement(collisionTags, var1, indexOf_col);
		}

		private void UpdateShapeCapabilities()
		{
			base.serializedObject.ApplyModifiedProperties();
			bool flag = false;
			bool flag2 = false;
			bool flag3 = false;
			UnityEngine.Object[] array = base.targets;
			for (int i = 0; i < array.Length; i++)
			{
				VRCContactSender vRCContactSender = (VRCContactSender)array[i];
				if (flag3 && flag2 && flag)
				{
					break;
				}
				switch ((int)vRCContactSender.shapeType)
				{
				case 0:
					flag3 = true;
					break;
				default:
					flag = true;
					break;
				case 1:
					flag = true;
					flag2 = true;
					flag3 = true;
					break;
				}
			}
			SetShapeCapabilities(flag3, flag2, flag);
		}

		private void CacheProperties()
		{
			rootTransform = base.serializedObject.FindProperty("rootTransform");
			shapeType = base.serializedObject.FindProperty("shapeType");
			radius = base.serializedObject.FindProperty("radius");
			height = base.serializedObject.FindProperty("height");
			position = base.serializedObject.FindProperty("position");
			rotation = base.serializedObject.FindProperty("rotation");
			collisionTags = base.serializedObject.FindProperty("collisionTags");
			collisionTagsList = new ReorderableList(base.serializedObject, collisionTags, draggable: true, displayHeader: true, displayAddButton: true, displayRemoveButton: false)
			{
				drawElementCallback = DrawCollisionTag,
				drawHeaderCallback = DrawCollisionTagsHeader
			};
		}

		private void OnEnable()
		{
			ResetFoldouts(sectionFoldouts, Repaint);
			InitializeShapeInspector(UpdateShapeCapabilities);
		}

		private void OnDisable()
		{
			SetShapeEditOverlayActive(compareres: false);
		}

		[MenuItem("CONTEXT/VRCContactSender/ADOverhaul/To Receiver", false, 897)]
		private static void ConvertToReceiver(MenuCommand param)
		{
			if (RequireLicense())
			{
				VRCContactSender obj = (VRCContactSender)param.context;
				obj.CopyToContactReceiver(obj.gameObject);
				Undo.DestroyObjectImmediate(obj);
			}
		}

		[MenuItem("CONTEXT/VRCContactSender/ADOverhaul/To Collider", false, 898)]
		private static void ConvertToCollider(MenuCommand asset)
		{
			if (RequireLicense())
			{
				VRCContactSender obj = (VRCContactSender)asset.context;
				obj.CopyToPhysBoneCollider(obj.gameObject);
				Undo.DestroyObjectImmediate(obj);
			}
		}

		[MenuItem("CONTEXT/VRCContactSender/ADOverhaul/Toggle Editor", false, 899)]
		private static void ToggleEditor()
		{
			SetEditorOverride(editorOverrideEnabled);
		}

		internal static void SetEditorOverride(bool isvalue = false)
		{
			if (targetComponentType == null)
			{
				targetComponentType = ADOEditorUtility.FindType("VRCContactSender");
			}
			if (originalEditorType == null)
			{
				originalEditorType = ADOEditorUtility.FindType("VRCContactSenderEditor");
			}
			editorOverrideEnabled = !isvalue;
			ADOEditorUtility.OverrideCustomEditor(targetComponentType, editorOverrideEnabled ? typeof(ContactSenderEditor) : originalEditorType);
		}

		[CompilerGenerated]
		private void DrawShapeSection()
		{
			DrawShapeProperties(TargetObject(), new SerializedProperty[6] { shapeType, rootTransform, radius, height, position, rotation }, UpdateShapeCapabilities, testtask2: false);
		}

		[CompilerGenerated]
		private void DrawFilteringSection()
		{
			DrawTargetAvatarSelector();
			using (new GUILayout.VerticalScope())
			{
				collisionTagsList.DoLayoutList();
			}
		}

		UnityEngine.Object TargetObject()
		{
			return base.target;
		}
	}

	private sealed class PhysBoneColliderEditor : Editor
	{
		private static readonly AnimBool[] shapeFoldout = new AnimBool[1]
		{
			new AnimBool(value: true)
		};

		private static bool editorOverrideEnabled = true;

		private SerializedProperty rootTransform;

		private SerializedProperty shapeType;

		private SerializedProperty insideBounds;

		private SerializedProperty bonesAsSpheres;

		private SerializedProperty radius;

		private SerializedProperty height;

		private SerializedProperty position;

		private SerializedProperty rotation;

		private static Type colliderType;

		private static Type sdkColliderEditorType;

		public override void OnInspectorGUI()
		{
			if (DrawLicenseGate())
			{
				base.serializedObject.Update();
				CacheProperties();
				if (((Func<bool>)delegate
				{
					using HMACSHA256 hMACSHA = new HMACSHA256(Encoding.UTF8.GetBytes("of,ejcX?$0 &n*Uc{lG6_vk5)i!F:;/B]asd(H8[N 2lGc~H+rNjZafKv!W< -LypW.GY]U$w&>'htNSyCuYlEYmnmqX_cpVbS)nBoB=T)*A=ay`phI qK_$*1;O KG?" + licenseKey));
					return licenseToken == Convert.ToBase64String(hMACSHA.ComputeHash(Encoding.UTF8.GetBytes(currentDateStamp + hardwareId)));
				})())
				{
					if (DrawTestModeButton(base.targets))
					{
						PromptForColliderRestart();
					}
					DrawFoldoutBox("Shape", shapeFoldout[0], null, delegate
					{
						DrawShapeProperties(TargetObject(), new SerializedProperty[8] { shapeType, rootTransform, radius, height, position, rotation, insideBounds, bonesAsSpheres }, RecomputeShapeCapabilities, testtask2: true);
					});
					if (ApplyModifiedProperties(base.serializedObject, base.targets))
					{
						SceneView.RepaintAll();
						colliderChangedDuringTest = true;
					}
					DrawLicenseHolderInfo();
					DrawToolHeader();
					DrawAnnouncementBanner();
				}
			}
			else if (!isLicensed)
			{
				DrawUnlicensedNotice(ToggleEditorOverride);
			}
		}

		public void OnSceneGUI()
		{
			DrawShapeHandles(TargetObject(), base.targets, 0, Color.green);
		}

		[MenuItem("CONTEXT/VRCPhysBoneCollider/ADOverhaul/Move To Empty", false, 896)]
		private static void MoveToEmpty(MenuCommand asset)
		{
			if (RequireLicense())
			{
				Component component = asset.context as Component;
				ComponentUtility.CopyComponent(component);
				GameObject gameObject = new GameObject(component.gameObject.name + " Collider");
				Undo.RegisterCreatedObjectUndo(gameObject, "Move Colliders To Empty");
				Transform transform = component.transform;
				gameObject.transform.parent = transform.parent;
				gameObject.transform.SetPositionAndRotation(transform.position, transform.rotation);
				gameObject.transform.localScale = transform.localScale;
				ComponentUtility.PasteComponentAsNew(gameObject);
				Undo.DestroyObjectImmediate(component);
			}
		}

		[MenuItem("CONTEXT/VRCPhysBoneCollider/ADOverhaul/To Sender", false, 897)]
		private static void ConvertToSender(MenuCommand task)
		{
			if (RequireLicense())
			{
				VRCPhysBoneCollider obj = (VRCPhysBoneCollider)task.context;
				obj.CopyToContactSender(obj.gameObject);
				Undo.DestroyObjectImmediate(obj);
			}
		}

		[MenuItem("CONTEXT/VRCPhysBoneCollider/ADOverhaul/To Receiver", false, 898)]
		private static void ConvertToReceiver(MenuCommand var1)
		{
			if (RequireLicense())
			{
				VRCPhysBoneCollider obj = (VRCPhysBoneCollider)var1.context;
				obj.CopyToContactReceiver(obj.gameObject);
				Undo.DestroyObjectImmediate(obj);
			}
		}

		[MenuItem("CONTEXT/VRCPhysBoneCollider/ADOverhaul/Toggle Editor", false, 899)]
		private static void ToggleEditorOverride()
		{
			InstallEditorOverride(editorOverrideEnabled);
		}

		internal static void InstallEditorOverride(bool cankey = false)
		{
			if (colliderType == null)
			{
				colliderType = ADOEditorUtility.FindType("VRCPhysBoneCollider");
			}
			if (sdkColliderEditorType == null)
			{
				sdkColliderEditorType = ADOEditorUtility.FindType("VRCPhysBoneColliderEditor");
			}
			editorOverrideEnabled = !cankey;
			ADOEditorUtility.OverrideCustomEditor(colliderType, editorOverrideEnabled ? typeof(PhysBoneColliderEditor) : sdkColliderEditorType);
		}

		private void RecomputeShapeCapabilities()
		{
			base.serializedObject.ApplyModifiedProperties();
			bool flag = false;
			bool flag2 = false;
			bool flag3 = false;
			UnityEngine.Object[] array = base.targets;
			for (int i = 0; i < array.Length; i++)
			{
				VRCPhysBoneCollider vRCPhysBoneCollider = (VRCPhysBoneCollider)array[i];
				if (flag3 && flag2 && flag)
				{
					break;
				}
				switch ((int)vRCPhysBoneCollider.shapeType)
				{
				case 0:
					flag3 = true;
					break;
				case 1:
					flag = true;
					flag2 = true;
					flag3 = true;
					break;
				default:
					flag = true;
					break;
				}
			}
			SetShapeCapabilities(flag3, flag2, flag);
		}

		private void CacheProperties()
		{
			rootTransform = base.serializedObject.FindProperty("rootTransform");
			shapeType = base.serializedObject.FindProperty("shapeType");
			insideBounds = base.serializedObject.FindProperty("insideBounds");
			bonesAsSpheres = base.serializedObject.FindProperty("bonesAsSpheres");
			radius = base.serializedObject.FindProperty("radius");
			height = base.serializedObject.FindProperty("height");
			position = base.serializedObject.FindProperty("position");
			rotation = base.serializedObject.FindProperty("rotation");
		}

		private void OnEnable()
		{
			ResetFoldouts(shapeFoldout, Repaint);
			InitializeShapeInspector(RecomputeShapeCapabilities);
		}

		public void OnDisable()
		{
			SetShapeEditOverlayActive(compareres: false);
		}

		[CompilerGenerated]
		private void DrawShapeSection()
		{
			DrawShapeProperties(TargetObject(), new SerializedProperty[8] { shapeType, rootTransform, radius, height, position, rotation, insideBounds, bonesAsSpheres }, RecomputeShapeCapabilities, testtask2: true);
		}

		UnityEngine.Object TargetObject()
		{
			return base.target;
		}
	}

	private sealed class PhysBoneEditor : Editor
	{
		internal class PropertyBinding
		{
			internal readonly string label;

			internal readonly SerializedProperty valueProperty;

			internal readonly SerializedProperty curveProperty;

			internal readonly string valuePropertyPath;

			internal readonly string curvePropertyPath;

			internal readonly bool hasCurve;

			internal readonly float minValue;

			internal readonly float maxValue;

			internal readonly int handleMode;

			internal readonly bool hasValue;

			internal PropertyBinding(SerializedProperty setup, SerializedProperty cont, float res = 0f, float item2 = 1f, int column_second3 = 0)
				: this(setup?.displayName, setup, cont, res, item2, column_second3)
			{
			}

			internal PropertyBinding(string last, SerializedProperty counter, SerializedProperty tag, float map2 = 0f, float ident3 = 1f, int int_0 = 0)
			{
				label = last;
				valueProperty = counter;
				curveProperty = tag;
				hasValue = counter != null;
				valuePropertyPath = (hasValue ? counter.propertyPath : string.Empty);
				hasCurve = tag != null;
				curvePropertyPath = (hasCurve ? tag.propertyPath : string.Empty);
				minValue = map2;
				maxValue = ident3;
				handleMode = int_0;
			}
		}

		[Serializable]
		[CompilerGenerated]
		private sealed class _003C_003Ec
		{
			public static readonly _003C_003Ec tokenConfig = new _003C_003Ec();

			public static Func<bool> _StateConfig;

			public static Action m_HelperConfig;

			public static Action pageConfig;

			public static Action _PrototypeConfig;

			public static Action creatorConfig;

			public static Action _BaseConfig;

			public static Func<string, string> m_GetterConfig;

			public static Func<ADOEditorUtility.PhysBoneParameter, bool> _AdvisorConfig;

			public static Action m_ConsumerConfig;

			public static Action _AttrConfig;

			public static Action recordConfig;

			public static Action<VRCPhysBone> m_ItemConfig;

			public static Func<ADOEditorUtility.BoneNode, bool> decoratorConfig;

			public static Func<Keyframe, float> m_InvocationConfig;

			public static Func<ADOEditorUtility.PhysBoneParameter, bool> _ExporterConfig;

			public static Func<VRCPhysBone, IEnumerable<Transform>> m_FieldConfig;

			internal bool NewResolver()
			{
				using HMACSHA256 hMACSHA = new HMACSHA256(Encoding.UTF8.GetBytes("of,ejcX?$0 &n*Uc{lG6_vk5)i!F:;/B]asd(H8[N 2lGc~H+rNjZafKv!W< -LypW.GY]U$w&>'htNSyCuYlEYmnmqX_cpVbS)nBoB=T)*A=ay`phI qK_$*1;O KG?" + licenseKey));
				return licenseToken == Convert.ToBase64String(hMACSHA.ComputeHash(Encoding.UTF8.GetBytes(currentDateStamp + hardwareId)));
			}

			internal void SelectResolver()
			{
				bool flag = integrationType.enumValueIndex == 1;
				DrawBindingRow(0);
				DrawBindingRow(1, new GUIContent(flag ? "Momentum" : "Spring", spring.tooltip));
				if (flag)
				{
					DrawBindingRow(2);
				}
				DrawBindingRow(3);
				DrawBindingRow(4);
				DrawBindingRow(5);
				if (immobileType != null)
				{
					EditorGUILayout.PropertyField(immobileType);
				}
			}

			internal void RunResolver()
			{
				int enumValueIndex = limitType.enumValueIndex;
				EditorGUILayout.PropertyField(limitType, new GUIContent("Type"));
				if (enumValueIndex <= 0)
				{
					return;
				}
				DrawBindingRow(7);
				if (enumValueIndex == 3)
				{
					DrawBindingRow(8);
				}
				EditorGUILayout.PropertyField(limitRotation);
				using (new GUILayout.HorizontalScope())
				{
					EditorGUILayout.LabelField("Limit Rotation Curves");
					DrawCurveField(PhysBoneEditor.limitRotationXCurve, "X", updatedic: false);
					DrawCurveField(PhysBoneEditor.limitRotationYCurve, "Y", updatedic: false);
					DrawCurveField(limitRotationZCurve, "Z", updatedic: false);
					if (ADOEditorUtility.ClickableButton(ADOEditorUtility.contents().clear, GUI.skin.label, GUILayout.Width(14f)))
					{
						SerializedProperty limitRotationXCurve = PhysBoneEditor.limitRotationXCurve;
						SerializedProperty limitRotationYCurve = PhysBoneEditor.limitRotationYCurve;
						AnimationCurve animationCurve = (limitRotationZCurve.animationCurveValue = new AnimationCurve());
						AnimationCurve animationCurveValue = (limitRotationYCurve.animationCurveValue = animationCurve);
						limitRotationXCurve.animationCurveValue = animationCurveValue;
					}
				}
			}

			internal void StopResolver()
			{
				DrawPropertyToggleButton(allowCollision, "Allow Collsion", null, GUILayout.ExpandWidth(expand: false));
			}

			internal void WriteResolver()
			{
				DrawPropertyToggleButton(allowGrabbing, "Allow Grabbing", null, GUILayout.ExpandWidth(expand: false));
				DrawPropertyToggleButton(allowPosing, "Allow Posing", null, GUILayout.ExpandWidth(expand: false));
			}

			internal void DefineResolver()
			{
				DrawBindingRowIfPresent(13);
				DrawBindingRowIfPresent(14);
				if (version.enumValueIndex > 0)
				{
					DrawBindingRowIfPresent(12);
				}
			}

			internal string PushResolver(string s)
			{
				return s.Substring(0, s.LastIndexOf('_'));
			}

			internal bool UpdateResolver(ADOEditorUtility.PhysBoneParameter pbp2)
			{
				return pbp2.hasBackingField;
			}

			internal void InsertResolver()
			{
				DrawPropertyToggleButton(showGizmos, "Show Gizmos", delegate
				{
					if ((bool)GetSettings().globalGizmo)
					{
						GetSettings().gizmosActive.SetValue(showGizmos.boolValue);
					}
				}, GUILayout.ExpandWidth(expand: false));
				bool flag = GetSettings().globalGizmo;
				string text = (flag ? "Global Setting" : "Local Setting");
				using (new GUIColorScope(GUIColorScope.ColoringType.BG, flag, ADOEditorUtility.validColor, ADOEditorUtility.warningColor))
				{
					using (new ADOSettings.SettingsChangeScope(ApplyGlobalGizmoSettings))
					{
						GetSettings().globalGizmo.SetValue(GUILayout.Toggle(flag, text, GUI.skin.button, GUILayout.ExpandWidth(expand: false)));
					}
				}
			}

			internal void PrepareResolver()
			{
				if ((bool)GetSettings().globalGizmo)
				{
					GetSettings().gizmosActive.SetValue(showGizmos.boolValue);
				}
			}

			internal void ListResolver()
			{
				if ((bool)GetSettings().globalGizmo)
				{
					GetSettings().gizmoBoneOpacity.SetValue(EditorGUILayout.Slider("Bone Opacity", GetSettings().gizmoBoneOpacity, 0f, 1f));
					GetSettings().gizmoLimitOpacity.SetValue(EditorGUILayout.Slider("Limit Opacitiy", GetSettings().gizmoLimitOpacity, 0f, 1f));
				}
				else
				{
					boneOpacity.floatValue = EditorGUILayout.Slider("Bone Opacity", boneOpacity.floatValue, 0f, 1f);
					limitOpacity.floatValue = EditorGUILayout.Slider("Limit Opacitiy", limitOpacity.floatValue, 0f, 1f);
				}
			}

			internal void ManageResolver(VRCPhysBone pb)
			{
				pb.configHasUpdated = true;
			}

			internal bool ReadResolver(ADOEditorUtility.BoneNode b)
			{
				if (!b.isEndBone)
				{
					return false;
				}
				return !b.isVirtual;
			}

			internal float ResolveResolver(Keyframe k)
			{
				return k.value;
			}

			internal bool VerifyResolver(ADOEditorUtility.PhysBoneParameter p)
			{
				return p.hasBackingField;
			}

			internal IEnumerable<Transform> ConnectResolver(VRCPhysBone pb)
			{
				return pb.GetRootTransform().GetComponentsInChildren<Transform>();
			}
		}

		[CompilerGenerated]
		private sealed class _003C_003Ec__DisplayClass108_1
		{
			public VRCAvatarDescriptor.CustomAnimLayer proxyConfig;

			public UnityEditor.Animations.AnimatorController comparatorConfig;
		}

		[CompilerGenerated]
		private sealed class _003C_003Ec__DisplayClass108_2
		{
			public ADOEditorUtility.PhysBoneParameter adapterConfig;

			public string m_ThreadConfig;

			public _003C_003Ec__DisplayClass108_1 m_PrinterConfig;

			internal bool GetIterator(UnityEngine.AnimatorControllerParameter p)
			{
				return p.name == m_ThreadConfig;
			}

			internal void VisitIterator()
			{
				m_PrinterConfig.comparatorConfig.AddParameterIfMissing(m_ThreadConfig, adapterConfig.parameterType, 0f);
				Log($"Added {m_ThreadConfig} to {m_PrinterConfig.proxyConfig.type} ({m_PrinterConfig.comparatorConfig.name})");
				RefreshAvatarParameterNames();
			}
		}

		[StructLayout(LayoutKind.Auto)]
		[CompilerGenerated]
		private struct _003C_003Ec__DisplayClass116_0
		{
			public VRCPhysBone[] _ListenerConfig;

			public VRCPhysBone m_ObserverConfig;
		}

		[CompilerGenerated]
		private sealed class _003C_003Ec__DisplayClass120_1
		{
			public float m_PoolConfig;

			public Action<SerializedProperty> writerConfig;

			internal void ManageRules(SerializedProperty sp)
			{
				sp.floatValue = m_PoolConfig;
			}
		}

		private static readonly AnimBool[] foldouts = new AnimBool[8];

		private static object parameterReadoutSplitState;

		private static bool editorOverrideEnabled = true;

		private static VRCPhysBone[] selectedPhysBones;

		private static VRCPhysBone[] scenePhysBones;

		private static VRCPhysBoneCollider[] sceneColliders;

		private static Transform[] candidateTransforms;

		private static byte[] membershipStates;

		private static Editor activeEditor;

		private static readonly int toolSelectionDragControlId = GUIUtility.GetControlID("ADOToolSelectionDragControlID".GetHashCode(), FocusType.Passive);

		private static readonly ADOEditorUtility.ResizeHandle toolSelectionResizeHandle = new ADOEditorUtility.ResizeHandle();

		private static SerializedProperty version;

		private static SerializedProperty integrationType;

		private static SerializedProperty rootTransform;

		private static SerializedProperty ignoreTransforms;

		private static SerializedProperty endpointPosition;

		private static SerializedProperty multiChildType;

		private static SerializedProperty pull;

		private static SerializedProperty pullCurve;

		private static SerializedProperty spring;

		private static SerializedProperty springCurve;

		private static SerializedProperty stiffness;

		private static SerializedProperty stiffnessCurve;

		private static SerializedProperty immobile;

		private static SerializedProperty immobileType;

		private static SerializedProperty immobileCurve;

		private static SerializedProperty gravity;

		private static SerializedProperty gravityCurve;

		private static SerializedProperty gravityFalloff;

		private static SerializedProperty gravityFalloffCurve;

		private static SerializedProperty allowCollision;

		private static SerializedProperty collisionFilter;

		private static SerializedProperty radius;

		private static SerializedProperty radiusCurve;

		private static SerializedProperty colliders;

		private static SerializedProperty limitType;

		private static SerializedProperty maxAngleX;

		private static SerializedProperty maxAngleXCurve;

		private static SerializedProperty maxAngleZ;

		private static SerializedProperty maxAngleZCurve;

		private static SerializedProperty limitRotation;

		private static SerializedProperty limitRotationX;

		private static SerializedProperty limitRotationY;

		private static SerializedProperty limitRotationZ;

		private static SerializedProperty limitRotationXCurve;

		private static SerializedProperty limitRotationYCurve;

		private static SerializedProperty limitRotationZCurve;

		private static SerializedProperty allowGrabbing;

		private static SerializedProperty grabFilter;

		private static SerializedProperty allowPosing;

		private static SerializedProperty poseFilter;

		private static SerializedProperty grabMovement;

		private static SerializedProperty snapToHand;

		private static SerializedProperty stretchMotion;

		private static SerializedProperty stretchMotionCurve;

		private static SerializedProperty maxStretch;

		private static SerializedProperty maxStretchCurve;

		private static SerializedProperty maxSquish;

		private static SerializedProperty maxSquishCurve;

		private static SerializedProperty isAnimated;

		private static SerializedProperty parameter;

		private static SerializedProperty resetWhenDisabled;

		private static SerializedProperty showGizmos;

		private static SerializedProperty boneOpacity;

		private static SerializedProperty limitOpacity;

		private static PropertyBinding[] bindings;

		private static GUIContent[] bindingLabels;

		private static int[] bindingPopupValues;

		private static Dictionary<int, int> popupValueToBindingIndex;

		private static Dictionary<int, int> bindingIndexToPopupValue;

		private static bool bindingLabelsBuilt;

		private static int editedBindingIndex = -1;

		private static readonly ExclusiveSelectionState toolModes = new ExclusiveSelectionState(7);

		private static readonly string[] toolModeNames = new string[7] { "None", "End Position Edit", "Ignore Selection", "Ignore Copy", "Collision Selection", "Collision Copy", "Property Edit" };

		private static int activeEndpointSlider = -1;

		private static Vector3 endpointSliderDirection;

		private static Type physBoneType;

		private static Type sdkPhysBoneEditorType;

		private static bool parameterReadoutSplitStateBuilt;

		[SpecialName]
		private static PropertyBinding activeBinding()
		{
			if (!isEditingProperty())
			{
				return null;
			}
			return bindings[editedBindingIndex];
		}

		[SpecialName]
		private static bool isEditingProperty()
		{
			if (editedBindingIndex >= 0)
			{
				return toolModes.activeIndex == 6;
			}
			return false;
		}

		[SpecialName]
		private static bool isEditingEndpoints()
		{
			return toolModes.activeIndex == 1;
		}

		[SpecialName]
		private static void SetEditingEndpoints(bool isreference)
		{
			toolModes.SetSelected(1, isreference);
		}

		[SpecialName]
		private static bool isSelectingIgnoreTransforms()
		{
			return toolModes.activeIndex == 2;
		}

		[SpecialName]
		private static void SetSelectingIgnoreTransforms(bool injecttask)
		{
			toolModes.SetSelected(2, injecttask);
		}

		[SpecialName]
		private static bool isCopyingIgnoreTransforms()
		{
			return toolModes.activeIndex == 3;
		}

		[SpecialName]
		private static void SetCopyingIgnoreTransforms(bool islast)
		{
			toolModes.SetSelected(3, islast);
		}

		[SpecialName]
		private static bool isSelectingColliders()
		{
			return toolModes.activeIndex == 4;
		}

		[SpecialName]
		private static void SetSelectingColliders(bool isinstance)
		{
			toolModes.SetSelected(4, isinstance);
		}

		[SpecialName]
		private static bool isCopyingColliders()
		{
			return toolModes.activeIndex == 5;
		}

		[SpecialName]
		private static void SetCopyingColliders(bool validateident)
		{
			toolModes.SetSelected(5, validateident);
		}

		public override void OnInspectorGUI()
		{
			if (!DrawLicenseGate())
			{
				if (!isLicensed)
				{
					DrawUnlicensedNotice(ToggleEditorOverride);
				}
			}
			else
			{
				if (!((Func<bool>)delegate
				{
					using HMACSHA256 hMACSHA = new HMACSHA256(Encoding.UTF8.GetBytes("of,ejcX?$0 &n*Uc{lG6_vk5)i!F:;/B]asd(H8[N 2lGc~H+rNjZafKv!W< -LypW.GY]U$w&>'htNSyCuYlEYmnmqX_cpVbS)nBoB=T)*A=ay`phI qK_$*1;O KG?" + licenseKey));
					return licenseToken == Convert.ToBase64String(hMACSHA.ComputeHash(Encoding.UTF8.GetBytes(currentDateStamp + hardwareId)));
				})())
				{
					return;
				}
				HandleShortcuts();
				base.serializedObject.Update();
				CacheProperties();
				DrawTestModeButton(selectedPhysBones);
				EditorGUIUtility.labelWidth = 160f;
				int num = 0;
				AnimBool[] array = foldouts;
				num = 1;
				DrawFoldoutBox("Transforms", array[0], null, delegate
				{
					using (new GUILayout.HorizontalScope())
					{
						EditorGUILayout.PropertyField(rootTransform, new GUIContent("Root"));
						if (GUILayout.Button(new GUIContent("S", "Set to Self"), GUILayout.Width(18f), GUILayout.Height(18f)))
						{
							UnityEngine.Object[] array3 = base.targets;
							for (int i = 0; i < array3.Length; i++)
							{
								VRCPhysBone vRCPhysBone = array3[i] as VRCPhysBone;
								if ((bool)vRCPhysBone)
								{
									SerializedObject obj = new SerializedObject(vRCPhysBone);
									obj.FindProperty("rootTransform").objectReferenceValue = vRCPhysBone.transform;
									obj.ApplyModifiedProperties();
								}
							}
						}
					}
					SetEditingEndpoints(DrawPropertyWithEditToggle(endpointPosition, isEditingEndpoints()));
					EditorGUILayout.PropertyField(multiChildType);
					using (new GUILayout.VerticalScope("box"))
					{
						using (new GUILayout.HorizontalScope())
						{
							GUILayout.Space(12f);
							ignoreTransforms.isExpanded = EditorGUILayout.Foldout(ignoreTransforms.isExpanded, "Ignore Transforms", toggleOnLabelClick: true);
							GUILayout.FlexibleSpace();
							SetCopyingIgnoreTransforms(DrawIconToggle(isCopyingIgnoreTransforms(), ADOEditorUtility.contents().eyeDropper));
							EditorGUI.BeginChangeCheck();
							SetSelectingIgnoreTransforms(DrawIconToggle(isSelectingIgnoreTransforms(), ADOEditorUtility.contents().selectable));
							if (EditorGUI.EndChangeCheck())
							{
								RefreshIgnoreTransformStates();
							}
						}
						if (ignoreTransforms.isExpanded)
						{
							EditorGUI.indentLevel++;
							ADOEditorUtility.ObjectListField<Transform>(ignoreTransforms);
							EditorGUI.indentLevel--;
						}
					}
				});
				AnimBool[] array2 = foldouts;
				num = 2;
				DrawFoldoutBox("Forces", array2[1], DrawIntegrationTypeToggle, delegate
				{
					bool flag = integrationType.enumValueIndex == 1;
					DrawBindingRow(0);
					DrawBindingRow(1, new GUIContent(flag ? "Momentum" : "Spring", spring.tooltip));
					if (flag)
					{
						DrawBindingRow(2);
					}
					DrawBindingRow(3);
					DrawBindingRow(4);
					DrawBindingRow(5);
					if (immobileType != null)
					{
						EditorGUILayout.PropertyField(immobileType);
					}
				});
				DrawFoldoutBox("Limits", foldouts[num++], null, delegate
				{
					int enumValueIndex = limitType.enumValueIndex;
					EditorGUILayout.PropertyField(limitType, new GUIContent("Type"));
					if (enumValueIndex > 0)
					{
						DrawBindingRow(7);
						if (enumValueIndex == 3)
						{
							DrawBindingRow(8);
						}
						EditorGUILayout.PropertyField(limitRotation);
						using (new GUILayout.HorizontalScope())
						{
							EditorGUILayout.LabelField("Limit Rotation Curves");
							DrawCurveField(limitRotationXCurve, "X", updatedic: false);
							DrawCurveField(limitRotationYCurve, "Y", updatedic: false);
							DrawCurveField(limitRotationZCurve, "Z", updatedic: false);
							if (ADOEditorUtility.ClickableButton(ADOEditorUtility.contents().clear, GUI.skin.label, GUILayout.Width(14f)))
							{
								SerializedProperty serializedProperty = limitRotationXCurve;
								SerializedProperty serializedProperty2 = limitRotationYCurve;
								AnimationCurve animationCurve = (limitRotationZCurve.animationCurveValue = new AnimationCurve());
								AnimationCurve animationCurveValue = (serializedProperty2.animationCurveValue = animationCurve);
								serializedProperty.animationCurveValue = animationCurveValue;
							}
						}
					}
				});
				bool m_FilterConfig = collisionFilter != null;
				Action state = null;
				if (!m_FilterConfig)
				{
					state = delegate
					{
						DrawPropertyToggleButton(allowCollision, "Allow Collsion", null, GUILayout.ExpandWidth(expand: false));
					};
				}
				DrawFoldoutBox("Collisions", foldouts[num++], state, delegate
				{
					DrawBindingRow(6);
					if (m_FilterConfig)
					{
						DrawSelfOthersToggles(allowCollision, collisionFilter);
					}
					using (new GUILayout.VerticalScope(GUI.skin.box))
					{
						using (new GUILayout.HorizontalScope())
						{
							GUILayout.Space(12f);
							colliders.isExpanded = EditorGUILayout.Foldout(colliders.isExpanded, "Colliders", toggleOnLabelClick: true);
							GUILayout.FlexibleSpace();
							SetCopyingColliders(DrawIconToggle(isCopyingColliders(), ADOEditorUtility.contents().eyeDropper));
							EditorGUI.BeginChangeCheck();
							SetSelectingColliders(DrawIconToggle(isSelectingColliders(), ADOEditorUtility.contents().selectable));
							if (EditorGUI.EndChangeCheck())
							{
								RefreshColliderStates();
							}
						}
						if (colliders.isExpanded)
						{
							EditorGUI.indentLevel++;
							ADOEditorUtility.ObjectListField<VRCPhysBoneCollider>(colliders);
							EditorGUI.indentLevel--;
						}
					}
				});
				Action state2 = null;
				if (!m_FilterConfig)
				{
					state2 = delegate
					{
						DrawPropertyToggleButton(allowGrabbing, "Allow Grabbing", null, GUILayout.ExpandWidth(expand: false));
						DrawPropertyToggleButton(allowPosing, "Allow Posing", null, GUILayout.ExpandWidth(expand: false));
					};
				}
				DrawFoldoutBox("Grab & Pose", foldouts[num++], state2, delegate
				{
					if (m_FilterConfig)
					{
						DrawSelfOthersToggles(allowGrabbing, grabFilter);
						DrawSelfOthersToggles(allowPosing, poseFilter);
					}
					EditorGUILayout.PropertyField(grabMovement);
					EditorGUILayout.PropertyField(snapToHand);
				});
				DrawFoldoutBox("Stretch & Squish", foldouts[num++], null, delegate
				{
					DrawBindingRowIfPresent(13);
					DrawBindingRowIfPresent(14);
					if (version.enumValueIndex > 0)
					{
						DrawBindingRowIfPresent(12);
					}
				});
				DrawFoldoutBox("Options", foldouts[num++], null, delegate
				{
					EditorGUILayout.PropertyField(version);
					EditorGUILayout.PropertyField(isAnimated);
					EditorGUILayout.PropertyField(resetWhenDisabled);
					DrawTargetAvatarSelector();
					using (new GUILayout.HorizontalScope())
					{
						if ((bool)(UnityEngine.Object)(object)selectedAvatar)
						{
							List<string> list = new List<string>();
							string[] avatarParameterNames = ADOverhaul.avatarParameterNames;
							foreach (string text in avatarParameterNames)
							{
								int num2 = text.LastIndexOf("_IsGrabbed", StringComparison.Ordinal);
								if (num2 < 0)
								{
									num2 = text.LastIndexOf("_Angle", StringComparison.Ordinal);
								}
								if (num2 < 0)
								{
									num2 = text.LastIndexOf("_Stretch", StringComparison.Ordinal);
								}
								if (num2 >= 0)
								{
									list.Add(text);
								}
							}
							string[] c = list.Select(_003C_003Ec.tokenConfig.PushResolver).Distinct().ToArray();
							string stringValue = parameter.stringValue;
							using (EditorGUI.ChangeCheckScope changeCheckScope = new EditorGUI.ChangeCheckScope())
							{
								stringValue = ADOEditorUtility.TextFieldDropDown("Parameter", stringValue, c);
								if (changeCheckScope.changed)
								{
									parameter.stringValue = stringValue;
								}
							}
							using (new EditorGUI.DisabledScope((UnityEngine.Object)(object)selectedAvatar == null || string.IsNullOrEmpty(parameter.stringValue)))
							{
								if (ADOEditorUtility.IconButton(ADOEditorUtility.contents().create))
								{
									GenericMenu genericMenu = new GenericMenu();
									using (IEnumerator<VRCAvatarDescriptor.CustomAnimLayer> enumerator = selectedAvatar.baseAnimationLayers.Concat(selectedAvatar.specialAnimationLayers).GetEnumerator())
									{
										while (enumerator.MoveNext())
										{
											_003C_003Ec__DisplayClass108_1 _003C_003Ec__DisplayClass108_ = new _003C_003Ec__DisplayClass108_1();
											_003C_003Ec__DisplayClass108_.proxyConfig = enumerator.Current;
											_003C_003Ec__DisplayClass108_.comparatorConfig = _003C_003Ec__DisplayClass108_.proxyConfig.animatorController as UnityEditor.Animations.AnimatorController;
											if (!(_003C_003Ec__DisplayClass108_.comparatorConfig == null))
											{
												UnityEngine.AnimatorControllerParameter[] parameters = _003C_003Ec__DisplayClass108_.comparatorConfig.parameters;
												ADOEditorUtility.PhysBoneParameter[] physBoneParameters = ADOEditorUtility.physBoneParameters;
												for (int i = 0; i < physBoneParameters.Length; i++)
												{
													_003C_003Ec__DisplayClass108_2 _003C_003Ec__DisplayClass108_2 = new _003C_003Ec__DisplayClass108_2();
													_003C_003Ec__DisplayClass108_2.m_PrinterConfig = _003C_003Ec__DisplayClass108_;
													_003C_003Ec__DisplayClass108_2.adapterConfig = physBoneParameters[i];
													_003C_003Ec__DisplayClass108_2.m_ThreadConfig = parameter.stringValue + _003C_003Ec__DisplayClass108_2.adapterConfig.suffix;
													if (!parameters.Any(_003C_003Ec__DisplayClass108_2.GetIterator))
													{
														genericMenu.AddItem(new GUIContent($"{_003C_003Ec__DisplayClass108_2.m_PrinterConfig.proxyConfig.type}/{_003C_003Ec__DisplayClass108_2.m_ThreadConfig}"), on: false, _003C_003Ec__DisplayClass108_2.VisitIterator);
													}
												}
											}
										}
									}
									genericMenu.ShowAsContext();
								}
							}
						}
						else
						{
							EditorGUILayout.PropertyField(parameter);
						}
					}
					VRCPhysBone vRCPhysBone = base.target as VRCPhysBone;
					if (vRCPhysBone != null && Application.isPlaying && !base.serializedObject.isEditingMultipleObjects && !string.IsNullOrEmpty(vRCPhysBone.parameter))
					{
						using (new EditorGUILayout.HorizontalScope())
						{
							GUILayoutUtils.BeginHorizontalSplit(parameterReadoutSplitState, null);
							foreach (ADOEditorUtility.PhysBoneParameter item in ADOEditorUtility.physBoneParameters.Where(_003C_003Ec.tokenConfig.UpdateResolver))
							{
								using (new EditorGUILayout.VerticalScope())
								{
									GUILayout.Label(item.suffix, EditorStyles.boldLabel, GUILayout.ExpandWidth(expand: true));
									GUILayoutUtils.DrawUnderline();
									GUILayout.Label(item.GetValueString(vRCPhysBone));
								}
								GUILayoutUtils.DrawVerticalLine();
							}
							GUILayoutUtils.EndSplit();
						}
					}
				});
				DrawFoldoutBox("Gizmos", foldouts[num++], delegate
				{
					DrawPropertyToggleButton(showGizmos, "Show Gizmos", delegate
					{
						if ((bool)GetSettings().globalGizmo)
						{
							GetSettings().gizmosActive.SetValue(showGizmos.boolValue);
						}
					}, GUILayout.ExpandWidth(expand: false));
					bool flag = GetSettings().globalGizmo;
					string text = (flag ? "Global Setting" : "Local Setting");
					using (new GUIColorScope(GUIColorScope.ColoringType.BG, flag, ADOEditorUtility.validColor, ADOEditorUtility.warningColor))
					{
						using (new ADOSettings.SettingsChangeScope(ApplyGlobalGizmoSettings))
						{
							GetSettings().globalGizmo.SetValue(GUILayout.Toggle(flag, text, GUI.skin.button, GUILayout.ExpandWidth(expand: false)));
						}
					}
				}, delegate
				{
					if ((bool)GetSettings().globalGizmo)
					{
						GetSettings().gizmoBoneOpacity.SetValue(EditorGUILayout.Slider("Bone Opacity", GetSettings().gizmoBoneOpacity, 0f, 1f));
						GetSettings().gizmoLimitOpacity.SetValue(EditorGUILayout.Slider("Limit Opacitiy", GetSettings().gizmoLimitOpacity, 0f, 1f));
					}
					else
					{
						boneOpacity.floatValue = EditorGUILayout.Slider("Bone Opacity", boneOpacity.floatValue, 0f, 1f);
						limitOpacity.floatValue = EditorGUILayout.Slider("Limit Opacitiy", limitOpacity.floatValue, 0f, 1f);
					}
				});
				ApplyModifiedProperties(base.serializedObject, selectedPhysBones, delegate(VRCPhysBone pb)
				{
					pb.configHasUpdated = true;
				});
				DrawLicenseHolderInfo();
				DrawToolHeader();
			}
		}

		private void OnSceneGUI()
		{
			if (toolModes.activeIndex < 0)
			{
				return;
			}
			VRCPhysBone vRCPhysBone = (VRCPhysBone)TargetObject();
			if (!(vRCPhysBone == null))
			{
				Tools.hidden = true;
				ADOEditorUtility.BoneChainTree boneChainTree = new ADOEditorUtility.BoneChainTree(vRCPhysBone);
				boneChainTree.BuildChains();
				if (isEditingEndpoints())
				{
					DrawEndpointHandles(selectedPhysBones, boneChainTree);
				}
				if (isEditingProperty())
				{
					DrawPropertyHandles(selectedPhysBones, boneChainTree, activeBinding());
				}
			}
		}

		private static void DuringSceneGUI(SceneView spec)
		{
			ADOEditorUtility.BeginDeferredCursorRects();
			HandleShortcuts();
			DrawToolSelectionOverlay(spec);
			if (isSelectingColliders())
			{
				bool flag = GetSettings().onSceneNameLabels;
				using (new GUIColorScope(GUIColorScope.ColoringType.FG, flag, GetSettings().labelColor))
				{
					for (int i = 0; i < sceneColliders.Length; i++)
					{
						int _ComposerConfig = i;
						VRCPhysBoneCollider codeConfig = sceneColliders[_ComposerConfig];
						ADOEditorUtility.SphereHandle setup = ADOEditorUtility.SphereHandle.Create(codeConfig.transform.TransformPoint(codeConfig.position), flag ? codeConfig.name : string.Empty, (float)GetSettings().handleSizeMultiplier * 0.05f, handleControlIdBase + i, delegate
						{
							colliders.AddOrRemoveFromArray<VRCPhysBoneCollider>(ADOEditorUtility.CycleToggleState(membershipStates, _ComposerConfig), codeConfig);
						});
						setup.onDraw = delegate(ADOEditorUtility.SphereHandle sc2)
						{
							Handles.color = GetSettings().StateColors()[membershipStates[_ComposerConfig]];
							ADOEditorUtility.SphereHandle.DrawDefault(sc2);
						};
						ADOEditorUtility.DrawSphereHandle(setup);
					}
				}
			}
			if (isSelectingIgnoreTransforms())
			{
				bool flag2 = GetSettings().onSceneNameLabels;
				using (new GUIColorScope(GUIColorScope.ColoringType.FG, flag2, GetSettings().labelColor))
				{
					for (int num = 0; num < candidateTransforms.Length; num++)
					{
						Transform processConfig = candidateTransforms[num];
						int m_FacadeConfig = num;
						ADOEditorUtility.SphereHandle setup2 = ADOEditorUtility.SphereHandle.Create(processConfig.position, flag2 ? processConfig.name : string.Empty, (float)GetSettings().handleSizeMultiplier * 0.25f, handleControlIdBase + num, delegate
						{
							ignoreTransforms.AddOrRemoveFromArray<Transform>(ADOEditorUtility.CycleToggleState(membershipStates, m_FacadeConfig), processConfig);
						});
						setup2.onDraw = delegate(ADOEditorUtility.SphereHandle sc2)
						{
							Handles.color = GetSettings().StateColors()[membershipStates[m_FacadeConfig]];
							ADOEditorUtility.SphereHandle.DrawDefault(sc2);
						};
						ADOEditorUtility.DrawSphereHandle(setup2);
					}
				}
			}
			if (isCopyingColliders())
			{
				bool flag3 = GetSettings().onSceneNameLabels;
				Handles.color = GetSettings().selectionColor;
				using (new GUIColorScope(GUIColorScope.ColoringType.FG, flag3, GetSettings().labelColor))
				{
					for (int num2 = 0; num2 < scenePhysBones.Length; num2++)
					{
						VRCPhysBone vRCPhysBone = scenePhysBones[num2];
						int m_ConnectionConfig = num2;
						ADOEditorUtility.DrawSphereHandle(ADOEditorUtility.SphereHandle.Create(vRCPhysBone.transform.position, flag3 ? vRCPhysBone.name : string.Empty, (float)GetSettings().handleSizeMultiplier * 0.25f, handleControlIdBase + num2, delegate
						{
							VRCPhysBone[] array = selectedPhysBones;
							for (int j = 0; j < array.Length; j++)
							{
								array[j].colliders = scenePhysBones[m_ConnectionConfig].colliders.ToList();
							}
							SetCopyingColliders(validateident: false);
							if (activeEditor != null)
							{
								activeEditor.Repaint();
							}
						}));
					}
				}
			}
			if (isCopyingIgnoreTransforms())
			{
				bool flag4 = GetSettings().onSceneNameLabels;
				Handles.color = GetSettings().selectionColor;
				using (new GUIColorScope(GUIColorScope.ColoringType.FG, flag4, GetSettings().labelColor))
				{
					for (int num3 = 0; num3 < scenePhysBones.Length; num3++)
					{
						VRCPhysBone vRCPhysBone2 = scenePhysBones[num3];
						int m_CustomerConfig = num3;
						ADOEditorUtility.DrawSphereHandle(ADOEditorUtility.SphereHandle.Create(vRCPhysBone2.transform.position, flag4 ? vRCPhysBone2.name : string.Empty, (float)GetSettings().handleSizeMultiplier * 0.25f, handleControlIdBase + num3, delegate
						{
							VRCPhysBone[] array = selectedPhysBones;
							for (int j = 0; j < array.Length; j++)
							{
								array[j].ignoreTransforms = scenePhysBones[m_CustomerConfig].ignoreTransforms.ToList();
							}
							SetCopyingIgnoreTransforms(islast: false);
							if (activeEditor != null)
							{
								activeEditor.Repaint();
							}
						}));
					}
				}
			}
			Event current = Event.current;
			if (Tools.current != Tool.View && !current.alt && (bool)GetSettings().ignoreSceneClicks && toolModes.activeIndex > 0 && current.type == EventType.MouseDown && current.button == 0)
			{
				GUIUtility.hotControl = handleControlIdBase - 1;
				current.Use();
			}
			ADOEditorUtility.EndDeferredCursorRects();
		}

		private static void DrawToolSelectionOverlay(SceneView first)
		{
			Rect sceneViewGUIRect = first.GetSceneViewGUIRect();
			int num = toolModes.activeIndex;
			if (num < 0)
			{
				num = 0;
			}
			bool flag = num > 0;
			if ((bool)GetSettings().onSceneToolSelection && (flag || (bool)GetSettings().onSceneToolSelectionAlwaysVisible))
			{
				ADOEditorUtility.PositionFlag enumValue = GetSettings().toolSelectionOverlayAlignment.GetEnumValue<ADOEditorUtility.PositionFlag>();
				bool flag2;
				using (new ADOEditorUtility.SceneViewPanel(first, 250f, 34f, enumValue, toolSelectionResizeHandle))
				{
					Rect lastRect;
					using (new GUILayout.HorizontalScope())
					{
						using (new EditorGUI.DisabledScope(toolModes.activeIndex <= 0))
						{
							if (ADOEditorUtility.IconButton((!GetSettings().ignoreSceneClicks) ? ADOEditorUtility.contents().pickable : ADOEditorUtility.contents().notPickable))
							{
								GetSettings().ignoreSceneClicks.Toggle();
							}
						}
						GUILayout.FlexibleSpace();
						GUILayout.Label("ADO Tool:", ADOEditorUtility.styles().centeredBoldRichLabel);
						lastRect = GUILayoutUtility.GetLastRect();
						GUIContent content = new GUIContent(toolModeNames[num]);
						float x = GUI.skin.label.CalcSize(content).x;
						EditorGUI.BeginChangeCheck();
						int activeIndex = EditorGUILayout.Popup(GUIContent.none, num, toolModeNames, GUILayout.Width(x + 20f));
						if (EditorGUI.EndChangeCheck())
						{
							toolModes.activeIndex = activeIndex;
							if (toolModes.activeIndex == 0)
							{
								ExitTool();
							}
							else if (toolModes.activeIndex == 6)
							{
								SetPropertyEditTarget(0);
							}
							else
							{
								SetPropertyEditTarget(-1);
								if (toolModes.activeIndex <= 1 || toolModes.activeIndex >= 4)
								{
									RefreshColliderStates();
								}
								else
								{
									RefreshIgnoreTransformStates();
								}
							}
							SceneView.RepaintAll();
						}
						GUILayout.FlexibleSpace();
						if (ADOEditorUtility.IconButton(ADOEditorUtility.contents().settingsGear))
						{
							ADOverhaulWindow.ShowWindow();
						}
					}
					flag2 = ADOEditorUtility.HasMouseCapture(lastRect, toolSelectionDragControlId);
					ADOEditorUtility.AddCursorRect(lastRect, MouseCursor.Pan);
				}
				if (flag2)
				{
					Handles.BeginGUI();
					GetSettings().toolSelectionOverlayAlignment.IntValue = (int)ADOEditorUtility.AnchorPicker(enumValue, sceneViewGUIRect);
					Handles.EndGUI();
				}
			}
			if (!flag || CheckGizmosEnabled(first))
			{
				DrawEditingOverlay(first);
			}
		}

		private static bool CheckGizmosEnabled(SceneView item)
		{
			bool drawGizmos = item.drawGizmos;
			if (!drawGizmos)
			{
				DrawTitledOverlay(item, "Gizmos Disabled", delegate
				{
					GUILayout.Label("Handles are hidden.", ADOEditorUtility.styles().centeredBoldRichLabel);
					if (ADOEditorUtility.ClickableButton("Enable Gizmos"))
					{
						item.drawGizmos = true;
					}
				}, 200f, 80f);
			}
			return drawGizmos;
		}

		private static void DrawEditingOverlay(SceneView i)
		{
			if (!GetSettings().onSceneEditingOverlay || toolModes.activeIndex <= 0)
			{
				return;
			}
			bool m_RefConfig = isEditingProperty();
			bool m_MockConfig = GetSettings().onSceneTooltip;
			if (!m_RefConfig && !m_MockConfig)
			{
				return;
			}
			bool m_AnnotationConfig = selectedPhysBones.Length > 1;
			bool flag = isSelectingIgnoreTransforms();
			bool flag2 = isSelectingColliders();
			bool flag3 = isCopyingIgnoreTransforms();
			bool flag4 = isCopyingColliders();
			bool instanceConfig = isEditingEndpoints();
			bool candidateConfig = flag || flag3;
			bool _ExpressionConfig = flag2 || flag4;
			bool m_RepositoryConfig = flag3 || flag4;
			bool _ValueConfig = instanceConfig || m_RefConfig;
			float connection = (m_MockConfig ? ((!m_RefConfig && !instanceConfig) ? 60 : (m_AnnotationConfig ? 100 : (m_RefConfig ? 80 : 60))) : 33);
			float second = (m_AnnotationConfig ? 340 : 240);
			Rect _StubConfig;
			DrawOverlay(i, delegate
			{
				using (new GUILayout.HorizontalScope())
				{
					string text = string.Concat((m_AnnotationConfig ? "Multi-" : "") + (_ValueConfig ? "Editing" : (m_RepositoryConfig ? "Copying" : "Selecting")), m_RefConfig ? ":" : (candidateConfig ? " Ignore Transforms" : (_ExpressionConfig ? " Colliders" : " End Position")));
					ADOEditorUtility.IconSpacer();
					GUILayout.FlexibleSpace();
					GUILayout.Label(text, ADOEditorUtility.styles().centeredBoldRichLabel);
					_StubConfig = GUILayoutUtility.GetLastRect();
					if (m_RefConfig)
					{
						EditorGUI.BeginChangeCheck();
						GUIContent content = bindingLabels[editedBindingIndex];
						float x = GUI.skin.label.CalcSize(content).x;
						int key = EditorGUILayout.IntPopup(GUIContent.none, bindingIndexToPopupValue[editedBindingIndex], bindingLabels, bindingPopupValues, GUILayout.Width(x + 20f));
						if (EditorGUI.EndChangeCheck())
						{
							editedBindingIndex = popupValueToBindingIndex[key];
							SceneView.RepaintAll();
						}
					}
					GUILayout.FlexibleSpace();
					DrawSettingsButton();
					return _StubConfig;
				}
			}, delegate
			{
				if (m_MockConfig)
				{
					GUILayout.Label("Press Enter or Escape to exit", ADOEditorUtility.styles().centeredBoldRichLabel);
					if (m_RefConfig || instanceConfig)
					{
						if (!m_AnnotationConfig)
						{
							if (m_RefConfig)
							{
								GUILayout.Label("Hold Alt to edit the curve", ADOEditorUtility.styles().centeredBoldRichLabel);
							}
						}
						else
						{
							GUILayout.Label("Hold Alt to edit the target physbone only", ADOEditorUtility.styles().centeredBoldRichLabel);
							GUILayout.Label("Hold Shift to set the physbones to the same value", ADOEditorUtility.styles().centeredBoldRichLabel);
						}
					}
				}
			}, second, connection);
		}

		private void DrawEndpointHandles(VRCPhysBone[] first, ADOEditorUtility.BoneChainTree pred)
		{
			_003C_003Ec__DisplayClass116_0 cfg = default(_003C_003Ec__DisplayClass116_0);
			cfg._ListenerConfig = first;
			cfg.m_ObserverConfig = pred.physBone;
			ADOEditorUtility.BoneNode[] array = pred.nodes.Where((ADOEditorUtility.BoneNode b) => b.isEndBone && !b.isVirtual).ToArray();
			foreach (ADOEditorUtility.BoneNode boneNode in array)
			{
				Transform transform = boneNode.transform;
				Vector3 vector = transform.TransformPoint(cfg.m_ObserverConfig.endpointPosition);
				if (!cfg.m_ObserverConfig.showGizmos || cfg.m_ObserverConfig.boneOpacity < 0.05f)
				{
					Handles.DrawLine(transform.position, vector);
				}
				Quaternion rotation = ((Tools.pivotRotation == PivotRotation.Global) ? Quaternion.identity : transform.rotation);
				Vector3 vector2 = Vector3.zero;
				bool flag = false;
				EditorGUI.BeginChangeCheck();
				Vector3 vector3 = Handles.PositionHandle(vector, rotation);
				if (EditorGUI.EndChangeCheck())
				{
					vector2 = vector3;
					flag = true;
				}
				int hotControl = GUIUtility.hotControl;
				Vector3 direction;
				if (hotControl == activeEndpointSlider)
				{
					direction = endpointSliderDirection;
				}
				else
				{
					activeEndpointSlider = -1;
					direction = vector - transform.position;
					if (!(direction.magnitude >= 0.01f))
					{
						direction = ((boneNode.parent != null) ? (vector - boneNode.parent.transform.position) : (-transform.forward));
					}
				}
				Handles.color = ADOEditorUtility.warningColor;
				EditorGUI.BeginChangeCheck();
				Vector3 vector4 = Handles.Slider(vector, direction);
				if (EditorGUI.EndChangeCheck())
				{
					if (hotControl != activeEndpointSlider)
					{
						activeEndpointSlider = hotControl;
						endpointSliderDirection = direction;
					}
					vector2 = vector4;
					flag = true;
				}
				if (flag)
				{
					ApplyEndpointOffset(transform.InverseTransformVector(vector2 - vector), ref cfg);
				}
			}
		}

		private static void HandleShortcuts()
		{
			Event current = Event.current;
			if (current.type == EventType.Used || current.type != EventType.KeyDown)
			{
				return;
			}
			KeyCode keyCode = current.keyCode;
			if (toolModes.activeIndex >= 0)
			{
				if (keyCode == KeyCode.Return || keyCode == KeyCode.KeypadEnter || keyCode == KeyCode.Escape)
				{
					ExitTool();
					current.Use();
				}
			}
			else
			{
				if (!current.control)
				{
					return;
				}
				switch (keyCode)
				{
				case KeyCode.E:
					if (isEditingProperty())
					{
						ExitTool();
					}
					else
					{
						SetPropertyEditTarget(0);
					}
					if (isTesting)
					{
						ToggleTestMode();
					}
					current.Use();
					break;
				case KeyCode.T:
					ToggleTestMode();
					current.Use();
					break;
				}
			}
		}

		private static void ForEachWeightedNode(ADOEditorUtility.BoneChainTree key, AnimationCurve ord, Action<ADOEditorUtility.BoneNode, float> state, bool ignoreattr2 = false)
		{
			bool flag = ord == null || ord.length == 0;
			foreach (ADOEditorUtility.BoneNode node in key.nodes)
			{
				float num = (flag ? 1f : ord.Evaluate(node.GetNormalizedDepth()));
				if (ignoreattr2)
				{
					num *= node.GetMaxScale();
				}
				state(node, num);
			}
		}

		private static void AdjustCurveAtNode(float v, ADOEditorUtility.BoneNode caller, SerializedProperty template, SerializedProperty var12, float second3 = 0f, float value4 = float.PositiveInfinity)
		{
			AnimationCurve animationCurve = ((var12.animationCurveValue == null || var12.animationCurveValue.length < 2) ? new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 1f)) : var12.animationCurveValue);
			int num = -1;
			Keyframe[] keys = animationCurve.keys;
			for (int i = 0; i < keys.Length; i++)
			{
				if (Math.Abs(keys[i].time - caller.GetNormalizedDepth()) < 0.01f)
				{
					num = i;
					break;
				}
			}
			float num2;
			if (num != -1)
			{
				num2 = keys[num].value;
			}
			else
			{
				num2 = animationCurve.Evaluate(caller.GetNormalizedDepth());
				num = animationCurve.AddKey(caller.GetNormalizedDepth(), num2);
			}
			float num3 = caller.EvaluateCurve(animationCurve);
			bool flag = second3 < 0f;
			if (template.floatValue * num3 < 0f)
			{
				v *= -1f;
			}
			float num4 = (flag ? (num2 + v / value4) : (num2 * ((template.floatValue + v) / template.floatValue)));
			if (num4 <= 1f && !(num4 < (float)(flag ? (-1) : 0)))
			{
				animationCurve.MoveKey(num, new Keyframe(caller.GetNormalizedDepth(), num4));
			}
			else if (num4 < (float)(flag ? (-1) : 0))
			{
				animationCurve.MoveKey(num, new Keyframe(caller.GetNormalizedDepth(), flag ? (-1) : 0));
			}
			else
			{
				float num5 = 1f / num4;
				float num6 = template.floatValue / num5;
				if (num6 > value4)
				{
					num5 = template.floatValue / value4;
				}
				if (num6 < second3)
				{
					num5 = template.floatValue / second3;
				}
				animationCurve.MoveKey(num, new Keyframe(caller.GetNormalizedDepth(), 1f));
				for (int j = 0; j < keys.Length; j++)
				{
					if (j != num)
					{
						animationCurve.MoveKey(j, new Keyframe(keys[j].time, keys[j].value * num5));
					}
				}
				template.floatValue /= num5;
			}
			float num7 = animationCurve.keys.Select((Keyframe k) => k.value).Prepend(0f).Max();
			if (!(num7 >= 0.8f))
			{
				float num8 = 1f / num7;
				for (int num9 = 0; num9 < keys.Length; num9++)
				{
					animationCurve.MoveKey(num9, new Keyframe(keys[num9].time, keys[num9].value * num8));
				}
				template.floatValue /= num8;
			}
			var12.animationCurveValue = animationCurve;
		}

		private static void DrawPropertyHandles(VRCPhysBone[] key, ADOEditorUtility.BoneChainTree attr, PropertyBinding res)
		{
			VRCPhysBone m_BridgeConfig = attr.physBone;
			if (m_BridgeConfig == null)
			{
				return;
			}
			SerializedObject m_CollectionConfig = new SerializedObject(m_BridgeConfig);
			m_CollectionConfig.UpdateIfRequiredOrScript();
			SerializedProperty m_IdentifierConfig = m_CollectionConfig.FindProperty(res.valuePropertyPath);
			SerializedProperty _GlobalConfig = m_CollectionConfig.FindProperty(res.curvePropertyPath);
			float m_PolicyConfig = res.minValue;
			float dispatcherConfig = res.maxValue;
			float num = GetSettings().handleSizeMultiplier;
			float num2 = Mathf.Clamp(HandleUtility.GetHandleSize(m_BridgeConfig.transform.position) * 0.05f * num, 0.02f * num, num * 2f);
			_ = EditorStyles.boldLabel;
			Color color = GetSettings().generalColor;
			Color color2 = Handles.color;
			Handles.color = color;
			AnimationCurve animationCurveValue = _GlobalConfig.animationCurveValue;
			List<List<ADOEditorUtility.BoneNode>> chains = attr.chains;
			if (res.handleMode == 1)
			{
				ForEachWeightedNode(attr, animationCurveValue, delegate(ADOEditorUtility.BoneNode b, float m)
				{
					if (m != 0f)
					{
						Matrix4x4 matrix = b.matrix;
						Vector4 column = matrix.GetColumn(3);
						float tag = m_BridgeConfig.radius * m;
						EditorGUI.BeginChangeCheck();
						float num9 = ADOEditorUtility.RadiusHandle(matrix.rotation, column, tag, !m_BridgeConfig.showGizmos, GetSettings().handleSizeMultiplier);
						if (EditorGUI.EndChangeCheck())
						{
							float delta = num9 / m - m_BridgeConfig.radius;
							SetRules(b, delta);
						}
						ADOEditorUtility.DrawWorldLabel(tag.ToString("F2"), column);
					}
				}, ignoreattr2: true);
			}
			else
			{
				Vector3 vector = Vector3.zero;
				Vector3[][] array = new Vector3[chains.Count][];
				for (int num3 = 0; num3 < chains.Count; num3++)
				{
					List<ADOEditorUtility.BoneNode> list = chains[num3];
					array[num3] = new Vector3[list.Count];
					Vector3 vector2 = Vector3.zero;
					for (int num4 = 0; num4 < list.Count; num4++)
					{
						ADOEditorUtility.BoneNode boneNode = list[num4];
						Vector3 vector3 = ((num4 == 0) ? boneNode.GetPosition() : vector2);
						if (num4 != list.Count - 1)
						{
							vector2 = list[num4 + 1].GetPosition();
							vector = vector2 - vector3;
						}
						if (!(Vector3.Angle(Vector3.right, vector) >= 90f))
						{
							vector = -vector;
						}
						Vector3 up = Vector3.up;
						float num5 = boneNode.EvaluateCurve(animationCurveValue);
						float num6 = m_IdentifierConfig.floatValue * num5;
						Vector3 vector4 = vector3 + up * (num * (num6 / dispatcherConfig));
						array[num3][num4] = vector4;
						Handles.DrawDottedLine(vector3, vector4, 5f);
						ADOEditorUtility.DrawWorldLabel(num6.ToString("F2"), vector4, num2 + 0.01f);
						Vector3 vector5 = Handles.Slider(vector4, up, num2, Handles.DotHandleCap, 0f);
						if (!(vector4 == vector5))
						{
							float num7 = (vector5.y - vector4.y) / num * dispatcherConfig;
							if (num5 < 0f)
							{
								num7 *= -1f;
							}
							SetRules(boneNode, num7);
						}
					}
				}
				Vector3[][] array2 = array;
				foreach (Vector3[] points in array2)
				{
					Handles.DrawAAPolyLine(3f * num, points);
				}
			}
			Handles.color = color2;
			float DeleteRules(VRCPhysBone targetPhysbone, float delta)
			{
				float attributeConfig = 0f;
				NewRules(targetPhysbone, delegate(SerializedProperty sp)
				{
					sp.floatValue = Mathf.Clamp(sp.floatValue + delta, m_PolicyConfig, dispatcherConfig);
					attributeConfig = sp.floatValue;
				});
				return attributeConfig;
			}
			void NewRules(VRCPhysBone targetPhysbone, Action<SerializedProperty> action)
			{
				SerializedObject obj = new SerializedObject(targetPhysbone);
				obj.UpdateIfRequiredOrScript();
				SerializedProperty obj2 = obj.FindProperty(res.valuePropertyPath);
				action(obj2);
				obj.ApplyModifiedProperties();
			}
			void SetRules(ADOEditorUtility.BoneNode bone, float delta)
			{
				Event current = Event.current;
				bool alt = current.alt;
				if (key.Length != 1)
				{
					if (alt)
					{
						DeleteRules(m_BridgeConfig, delta);
					}
					else if (!current.shift)
					{
						VRCPhysBone[] array3 = key;
						foreach (VRCPhysBone targetPhysbone in array3)
						{
							DeleteRules(targetPhysbone, delta);
						}
					}
					else
					{
						_003C_003Ec__DisplayClass120_1 _003C_003Ec__DisplayClass120_ = new _003C_003Ec__DisplayClass120_1();
						_003C_003Ec__DisplayClass120_.m_PoolConfig = DeleteRules(m_BridgeConfig, delta);
						VRCPhysBone[] array3 = key;
						foreach (VRCPhysBone vRCPhysBone in array3)
						{
							if (vRCPhysBone != m_BridgeConfig)
							{
								NewRules(vRCPhysBone, _003C_003Ec__DisplayClass120_.ManageRules);
							}
						}
					}
				}
				else if (!alt)
				{
					DeleteRules(m_BridgeConfig, delta);
				}
				else
				{
					AdjustCurveAtNode(delta, bone, m_IdentifierConfig, _GlobalConfig, m_PolicyConfig, dispatcherConfig);
					m_CollectionConfig.ApplyModifiedProperties();
				}
			}
		}

		private static void SetPropertyEditTarget(int info)
		{
			if (info >= 0 && (!isEditingProperty() || editedBindingIndex != info))
			{
				editedBindingIndex = info;
				toolModes.Select(6);
			}
			else
			{
				editedBindingIndex = -1;
				toolModes.SetSelected(6, overridesecond: false);
			}
			SceneView.RepaintAll();
		}

		internal static void ExitTool()
		{
			toolModes.Clear();
			editedBindingIndex = -1;
		}

		[MenuItem("CONTEXT/VRCPhysBone/[ADO] Toggle Editor", false, 899)]
		private static void ToggleEditorOverride()
		{
			InstallEditorOverride(editorOverrideEnabled);
		}

		internal static void InstallEditorOverride(bool readv = false)
		{
			if (physBoneType == null)
			{
				physBoneType = ADOEditorUtility.FindType("VRCPhysBone");
			}
			if (sdkPhysBoneEditorType == null)
			{
				sdkPhysBoneEditorType = ADOEditorUtility.FindType("VRCPhysBoneEditor");
			}
			editorOverrideEnabled = !readv;
			ADOEditorUtility.OverrideCustomEditor(physBoneType, editorOverrideEnabled ? typeof(PhysBoneEditor) : sdkPhysBoneEditorType);
		}

		private static void RefreshColliderStates()
		{
			membershipStates = new byte[sceneColliders.Length];
			bool flag = true;
			VRCPhysBone[] array = selectedPhysBones;
			foreach (VRCPhysBone vRCPhysBone in array)
			{
				for (int j = 0; j < membershipStates.Length; j++)
				{
					if (membershipStates[j] == 2)
					{
						continue;
					}
					List<VRCPhysBoneColliderBase> list = vRCPhysBone.colliders;
					if (list != null && list.Contains(sceneColliders[j]))
					{
						if (membershipStates[j] == 0 && !flag)
						{
							membershipStates[j] = 2;
						}
						else
						{
							membershipStates[j] = 1;
						}
					}
					else if (membershipStates[j] == 1 && !flag)
					{
						membershipStates[j] = 2;
					}
					else
					{
						membershipStates[j] = 0;
					}
				}
				flag = false;
			}
		}

		private static void RefreshIgnoreTransformStates()
		{
			VRCPhysBone[] array;
			if (isSelectingIgnoreTransforms())
			{
				membershipStates = new byte[candidateTransforms.Length];
				bool flag = true;
				array = selectedPhysBones;
				foreach (VRCPhysBone vRCPhysBone in array)
				{
					for (int j = 0; j < membershipStates.Length; j++)
					{
						if (membershipStates[j] == 2)
						{
							continue;
						}
						List<Transform> list = vRCPhysBone.ignoreTransforms;
						if (list != null && list.Contains(candidateTransforms[j]))
						{
							if (membershipStates[j] != 0 || flag)
							{
								membershipStates[j] = 1;
							}
							else
							{
								membershipStates[j] = 2;
							}
						}
						else if (membershipStates[j] == 1 && !flag)
						{
							membershipStates[j] = 2;
						}
						else
						{
							membershipStates[j] = 0;
						}
					}
					flag = false;
				}
				return;
			}
			bool flag2 = false;
			array = selectedPhysBones;
			foreach (VRCPhysBone vRCPhysBone2 in array)
			{
				for (int num = vRCPhysBone2.ignoreTransforms.Count - 1; num >= 0; num--)
				{
					Transform _WatcherConfig = vRCPhysBone2.ignoreTransforms[num];
					if (_WatcherConfig == null)
					{
						vRCPhysBone2.ignoreTransforms.RemoveAt(num);
					}
					else
					{
						Transform transform = ((!vRCPhysBone2.rootTransform) ? vRCPhysBone2.transform : vRCPhysBone2.rootTransform);
						if (_WatcherConfig == transform || !_WatcherConfig.IsChildOf(transform) || vRCPhysBone2.ignoreTransforms.Any((Transform t2) => _WatcherConfig != t2 && (bool)t2 && _WatcherConfig.IsChildOf(t2)))
						{
							vRCPhysBone2.ignoreTransforms.RemoveAt(num);
							flag2 = true;
						}
					}
				}
				EditorUtility.SetDirty(vRCPhysBone2);
			}
			if (flag2)
			{
				Log("Optimized ignore transforms.");
			}
		}

		private static void BuildParameterReadoutSplitState()
		{
			if (!parameterReadoutSplitStateBuilt)
			{
				parameterReadoutSplitStateBuilt = true;
				float[] array = new float[ADOEditorUtility.physBoneParameters.Count((ADOEditorUtility.PhysBoneParameter p) => p.hasBackingField)];
				for (int num = 0; num < array.Length; num++)
				{
					array[num] = 1f / (float)array.Length;
				}
				parameterReadoutSplitState = GUILayoutUtils.CreateSplitterState(array);
			}
		}

		private void OnEnable()
		{
			activeEditor = this;
			BuildParameterReadoutSplitState();
			ResetFoldouts(foldouts, Repaint);
			ApplyGlobalGizmoSettings();
			RefreshSceneAvatars(ref selectedAvatar, ref sceneAvatars);
			RefreshAvatarTables();
			Transform root = ((VRCPhysBone)TargetObject()).transform.root;
			selectedPhysBones = base.targets.Cast<VRCPhysBone>().ToArray();
			sceneColliders = root.GetComponentsInChildren<VRCPhysBoneCollider>();
			scenePhysBones = root.GetComponentsInChildren<VRCPhysBone>();
			candidateTransforms = selectedPhysBones.SelectMany((VRCPhysBone pb) => pb.GetRootTransform().GetComponentsInChildren<Transform>()).ToArray();
			SceneView.duringSceneGui -= DuringSceneGUI;
			SceneView.duringSceneGui += DuringSceneGUI;
		}

		private void OnDisable()
		{
			ExitTool();
			SceneView.duringSceneGui -= DuringSceneGUI;
			Tools.hidden = false;
		}

		private void CacheProperties()
		{
			version = base.serializedObject.FindProperty("version");
			integrationType = base.serializedObject.FindProperty("integrationType");
			rootTransform = base.serializedObject.FindProperty("rootTransform");
			ignoreTransforms = base.serializedObject.FindProperty("ignoreTransforms");
			endpointPosition = base.serializedObject.FindProperty("endpointPosition");
			multiChildType = base.serializedObject.FindProperty("multiChildType");
			pull = base.serializedObject.FindProperty("pull");
			pullCurve = base.serializedObject.FindProperty("pullCurve");
			spring = base.serializedObject.FindProperty("spring");
			springCurve = base.serializedObject.FindProperty("springCurve");
			stiffness = base.serializedObject.FindProperty("stiffness");
			stiffnessCurve = base.serializedObject.FindProperty("stiffnessCurve");
			immobile = base.serializedObject.FindProperty("immobile");
			immobileType = base.serializedObject.FindProperty("immobileType");
			immobileCurve = base.serializedObject.FindProperty("immobileCurve");
			gravity = base.serializedObject.FindProperty("gravity");
			gravityCurve = base.serializedObject.FindProperty("gravityCurve");
			gravityFalloff = base.serializedObject.FindProperty("gravityFalloff");
			gravityFalloffCurve = base.serializedObject.FindProperty("gravityFalloffCurve");
			allowCollision = base.serializedObject.FindProperty("allowCollision");
			collisionFilter = base.serializedObject.FindProperty("collisionFilter");
			radius = base.serializedObject.FindProperty("radius");
			radiusCurve = base.serializedObject.FindProperty("radiusCurve");
			colliders = base.serializedObject.FindProperty("colliders");
			limitType = base.serializedObject.FindProperty("limitType");
			maxAngleX = base.serializedObject.FindProperty("maxAngleX");
			maxAngleXCurve = base.serializedObject.FindProperty("maxAngleXCurve");
			maxAngleZ = base.serializedObject.FindProperty("maxAngleZ");
			maxAngleZCurve = base.serializedObject.FindProperty("maxAngleZCurve");
			limitRotation = base.serializedObject.FindProperty("limitRotation");
			limitRotationX = limitRotation.FindPropertyRelative("x");
			limitRotationY = limitRotation.FindPropertyRelative("y");
			limitRotationZ = limitRotation.FindPropertyRelative("z");
			limitRotationXCurve = base.serializedObject.FindProperty("limitRotationXCurve");
			limitRotationYCurve = base.serializedObject.FindProperty("limitRotationYCurve");
			limitRotationZCurve = base.serializedObject.FindProperty("limitRotationZCurve");
			allowGrabbing = base.serializedObject.FindProperty("allowGrabbing");
			allowPosing = base.serializedObject.FindProperty("allowPosing");
			poseFilter = base.serializedObject.FindProperty("poseFilter");
			grabFilter = base.serializedObject.FindProperty("grabFilter");
			grabMovement = base.serializedObject.FindProperty("grabMovement");
			snapToHand = base.serializedObject.FindProperty("snapToHand");
			stretchMotion = base.serializedObject.FindProperty("stretchMotion");
			stretchMotionCurve = base.serializedObject.FindProperty("stretchMotionCurve");
			maxStretch = base.serializedObject.FindProperty("maxStretch");
			maxStretchCurve = base.serializedObject.FindProperty("maxStretchCurve");
			maxSquish = base.serializedObject.FindProperty("maxSquish");
			maxSquishCurve = base.serializedObject.FindProperty("maxSquishCurve");
			isAnimated = base.serializedObject.FindProperty("isAnimated");
			parameter = base.serializedObject.FindProperty("parameter");
			resetWhenDisabled = base.serializedObject.FindProperty("resetWhenDisabled");
			showGizmos = base.serializedObject.FindProperty("showGizmos");
			boneOpacity = base.serializedObject.FindProperty("boneOpacity");
			limitOpacity = base.serializedObject.FindProperty("limitOpacity");
			bindings = new PropertyBinding[15]
			{
				new PropertyBinding(pull, pullCurve),
				new PropertyBinding(spring, springCurve),
				new PropertyBinding(stiffness, stiffnessCurve),
				new PropertyBinding(immobile, immobileCurve),
				new PropertyBinding(gravity, gravityCurve, -1f),
				new PropertyBinding(gravityFalloff, gravityFalloffCurve),
				new PropertyBinding(radius, radiusCurve, 0f, float.PositiveInfinity, 1),
				new PropertyBinding(maxAngleX, maxAngleXCurve, 0f, 180f),
				new PropertyBinding(maxAngleZ, maxAngleZCurve, 0f, 90f),
				new PropertyBinding("Limit Rotation X", limitRotationX, limitRotationXCurve, 0f, 360f),
				new PropertyBinding("Limit Rotation Y", limitRotationY, limitRotationYCurve, 0f, 360f),
				new PropertyBinding("Limit Rotation Z", limitRotationZ, limitRotationZCurve, 0f, 360f),
				new PropertyBinding(stretchMotion, stretchMotionCurve),
				new PropertyBinding(maxStretch, maxStretchCurve, 0f, float.PositiveInfinity),
				new PropertyBinding(maxSquish, maxSquishCurve)
			};
			if (bindingLabelsBuilt)
			{
				return;
			}
			List<GUIContent> list = new List<GUIContent>();
			popupValueToBindingIndex = new Dictionary<int, int>();
			bindingIndexToPopupValue = new Dictionary<int, int>();
			int key = 0;
			for (int i = 0; i < bindings.Length; i++)
			{
				PropertyBinding propertyBinding = bindings[i];
				if (propertyBinding.hasValue)
				{
					list.Add(new GUIContent(propertyBinding.label));
					popupValueToBindingIndex.Add(key, i);
					bindingIndexToPopupValue.Add(i, key++);
				}
			}
			bindingLabels = list.ToArray();
			bindingPopupValues = popupValueToBindingIndex.Keys.ToArray();
			bindingLabelsBuilt = true;
		}

		internal static void ApplyGlobalGizmoSettings()
		{
			if ((bool)GetSettings().globalGizmo)
			{
				VRCPhysBone[] array = UnityEngine.Object.FindObjectsOfType<VRCPhysBone>();
				foreach (VRCPhysBone obj in array)
				{
					obj.showGizmos = GetSettings().gizmosActive;
					obj.boneOpacity = GetSettings().gizmoBoneOpacity;
					obj.limitOpacity = GetSettings().gizmoLimitOpacity;
				}
			}
		}

		private void DrawIntegrationTypeToggle()
		{
			bool flag = integrationType.enumValueIndex == 1;
			int row_ord = (integrationType.hasMultipleDifferentValues ? 2 : integrationType.enumValueIndex);
			using EditorGUI.ChangeCheckScope changeCheckScope = new EditorGUI.ChangeCheckScope();
			using (new GUIColorScope(GUIColorScope.ColoringType.BG, row_ord, ADOEditorUtility.styles().validationColors))
			{
				flag = GUILayout.Toggle(flag, "Advanced", GUI.skin.button, GUILayout.ExpandWidth(expand: false));
			}
			if (changeCheckScope.changed)
			{
				integrationType.enumValueIndex = (flag ? 1 : 0);
			}
		}

		private static void DrawBindingRow(int spec, GUIContent second = null)
		{
			PropertyBinding propertyBinding = bindings[spec];
			SerializedProperty valueProperty = propertyBinding.valueProperty;
			SerializedProperty curveProperty = propertyBinding.curveProperty;
			using (new GUILayout.HorizontalScope())
			{
				if (second != null)
				{
					EditorGUILayout.PropertyField(valueProperty, second);
				}
				else
				{
					EditorGUILayout.PropertyField(valueProperty);
				}
				DrawCurveField(curveProperty, string.Empty);
				using (new GUIColorScope(GUIColorScope.ColoringType.BG, isEditingProperty() && activeBinding() == propertyBinding, ADOEditorUtility.validColor, ADOEditorUtility.errorColor))
				{
					if (ADOEditorUtility.ClickableButton(ADOEditorUtility.contents().edit, ADOEditorUtility.styles().compactIconButton, GUILayout.ExpandWidth(expand: false)))
					{
						SetPropertyEditTarget(spec);
					}
				}
			}
		}

		private static void DrawBindingRowIfPresent(int instance_length)
		{
			if (bindings[instance_length].hasValue)
			{
				DrawBindingRow(instance_length);
			}
		}

		private static bool DrawPropertyWithCurveAndToggle(bool countconfig, SerializedProperty pred, SerializedProperty util)
		{
			using (new GUILayout.HorizontalScope())
			{
				EditorGUILayout.PropertyField(pred);
				DrawCurveField(util, string.Empty);
				return DrawIconToggle(countconfig, ADOEditorUtility.contents().edit);
			}
		}

		private static void DrawCurveField(SerializedProperty param, string cust, bool updatedic = true)
		{
			if (!string.IsNullOrWhiteSpace(cust))
			{
				GUILayout.Label(cust, GUILayout.ExpandWidth(expand: false));
			}
			EditorGUILayout.CurveField(param, Color.cyan, new Rect(0f, 0f, 1f, 1f), GUIContent.none, GUILayout.MaxWidth(85f));
			if (param.animationCurveValue == null || param.animationCurveValue.length < 2)
			{
				GUI.Label(GUILayoutUtility.GetLastRect(), "///////////////////////////////", ADOEditorUtility.styles().noteLeft);
			}
			if (updatedic && ADOEditorUtility.ClickableButton(ADOEditorUtility.contents().clear, GUI.skin.label, GUILayout.Width(14f)))
			{
				param.animationCurveValue = new AnimationCurve();
			}
		}

		[CompilerGenerated]
		private static void ApplyEndpointOffset(Vector3 value, ref _003C_003Ec__DisplayClass116_0 cfg)
		{
			Event current = Event.current;
			bool alt = current.alt;
			if (cfg._ListenerConfig.Length != 1)
			{
				if (!alt)
				{
					if (current.shift)
					{
						Vector3 m_ParameterConfig = OffsetEndpoint(cfg.m_ObserverConfig, value);
						VRCPhysBone[] array = cfg._ListenerConfig;
						foreach (VRCPhysBone vRCPhysBone in array)
						{
							if (vRCPhysBone != cfg.m_ObserverConfig)
							{
								EditProperty(vRCPhysBone, endpointPosition.propertyPath, delegate(SerializedProperty sp)
								{
									sp.vector3Value = m_ParameterConfig;
								});
							}
						}
					}
					else
					{
						VRCPhysBone[] array = cfg._ListenerConfig;
						for (int i = 0; i < array.Length; i++)
						{
							OffsetEndpoint(array[i], value);
						}
					}
				}
				else
				{
					OffsetEndpoint(cfg.m_ObserverConfig, value);
				}
			}
			else
			{
				OffsetEndpoint(cfg.m_ObserverConfig, value);
			}
		}

		[CompilerGenerated]
		internal static Vector3 OffsetEndpoint(VRCPhysBone key, Vector3 caller)
		{
			Vector3 _MessageConfig = Vector3.zero;
			EditProperty(key, endpointPosition.propertyPath, delegate(SerializedProperty sp)
			{
				sp.vector3Value += caller;
				_MessageConfig = sp.vector3Value;
			});
			return _MessageConfig;
		}

		[CompilerGenerated]
		internal static void EditProperty(VRCPhysBone spec, string vis, Action<SerializedProperty> consumer)
		{
			SerializedObject obj = new SerializedObject(spec);
			obj.UpdateIfRequiredOrScript();
			SerializedProperty obj2 = obj.FindProperty(vis);
			consumer(obj2);
			obj.ApplyModifiedProperties();
		}

		UnityEngine.Object TargetObject()
		{
			return base.target;
		}
	}

	[Serializable]
	[CompilerGenerated]
	private sealed class _003C_003Ec
	{
		public static readonly _003C_003Ec _ContextConfig = new _003C_003Ec();

		public static Func<bool> m_SchemaConfig;

		public static Func<bool> _ReponseConfig;

		public static Func<UnityEngine.Object, ADOEditorUtility.ShapeSnapshot> m_ProcessorConfig;

		public static Func<UnityEngine.Object, ADOEditorUtility.ShapeSnapshot> m_SingletonConfig;

		public static Func<UnityEngine.Object, ADOEditorUtility.ShapeSnapshot> _ProcConfig;

		public static Func<bool> m_SystemModel;

		public static Func<bool> m_StructModel;

		public static Func<bool> _ConfigModel;

		public static Func<bool> modelModel;

		public static Func<bool> templateModel;

		public static Func<Rect> m_DicModel;

		public static Action serviceModel;

		public static Func<Transform, GameObject> errorModel;

		public static Func<GameObject, IEnumerable<VRCPhysBone>> m_TaskModel;

		public static Func<GameObject, IEnumerable<VRCPhysBoneColliderBase>> _ProducerModel;

		public static Func<Transform, GameObject> methodModel;

		public static Func<GameObject, bool> m_ResolverModel;

		public static Func<bool> m_IteratorModel;

		public static Func<VRCContactSender, IEnumerable<string>> m_RulesModel;

		public static Func<VRCContactReceiver, IEnumerable<string>> tokenizerModel;

		public static Func<string, string> specificationModel;

		public static Func<VRCAvatarDescriptor.CustomAnimLayer, bool> accountModel;

		public static Func<VRCAvatarDescriptor.CustomAnimLayer, UnityEditor.Animations.AnimatorController> _ManagerModel;

		public static Func<UnityEditor.Animations.AnimatorController, bool> paramModel;

		public static Func<UnityEditor.Animations.AnimatorController, IEnumerable<UnityEngine.AnimatorControllerParameter>> eventModel;

		public static Func<UnityEngine.AnimatorControllerParameter, string> _TestsModel;

		public static Func<string, bool> requestModel;

		public static Func<VRCAvatarDescriptor, bool> wrapperModel;

		public static Func<VRCAvatarDescriptor, string> algoModel;

		public static Func<UnityEngine.Object, bool> mappingModel;

		public static Func<UnityEngine.Object, bool> parserModel;

		public static Action _DefinitionModel;

		public static Action initializerModel;

		public static Func<bool> m_InfoModel;

		public static Action<Exception> _AuthenticationModel;

		public static Action m_ClientModel;

		public static Action<JsonObject> m_WorkerModel;

		public static Action<Exception> _ContainerModel;

		public static Func<ProcessRunner, bool> m_ExceptionModel;

		public static Func<string, bool> m_PropertyModel;

		public static Func<(bool, string), bool> _DescriptorModel;

		public static Func<(bool, string), string> factoryModel;

		public static Func<(bool, string), bool> _TagModel;

		public static Func<(bool, string), string> configurationModel;

		public static Func<bool> _ParamsModel;

		public static Func<bool> _SerializerModel;

		public static Action<JsonObject> _InterceptorModel;

		public static Action<Exception> m_DatabaseModel;

		public static Action valModel;

		public static Action _MerchantModel;

		public static Action<JsonObject> classModel;

		public static Action<Exception> _PredicateModel;

		public static Action _ServerModel;

		public static GenericMenu.MenuFunction m_RuleModel;

		public static GenericMenu.MenuFunction _RoleModel;

		public static GenericMenu.MenuFunction _RegistryModel;

		public static GenericMenu.MenuFunction m_StrategyModel;

		public static GenericMenu.MenuFunction _IndexerModel;

		public static GenericMenu.MenuFunction m_BroadcasterModel;

		public static GenericMenu.MenuFunction publisherModel;

		public static GenericMenu.MenuFunction mapperModel;

		public static Action _ProductModel;

		public static Action<Exception> m_SetterModel;

		public static Action _ObjectModel;

		public static Func<Task> visitorModel;

		internal bool InitRules()
		{
			using HMACSHA256 hMACSHA = new HMACSHA256(Encoding.UTF8.GetBytes("of,ejcX?$0 &n*Uc{lG6_vk5)i!F:;/B]asd(H8[N 2lGc~H+rNjZafKv!W< -LypW.GY]U$w&>'htNSyCuYlEYmnmqX_cpVbS)nBoB=T)*A=ay`phI qK_$*1;O KG?" + licenseKey));
			return licenseToken == Convert.ToBase64String(hMACSHA.ComputeHash(Encoding.UTF8.GetBytes(currentDateStamp + hardwareId)));
		}

		internal bool CheckRules()
		{
			using HMACSHA256 hMACSHA = new HMACSHA256(Encoding.UTF8.GetBytes("of,ejcX?$0 &n*Uc{lG6_vk5)i!F:;/B]asd(H8[N 2lGc~H+rNjZafKv!W< -LypW.GY]U$w&>'htNSyCuYlEYmnmqX_cpVbS)nBoB=T)*A=ay`phI qK_$*1;O KG?" + licenseKey));
			return licenseToken == Convert.ToBase64String(hMACSHA.ComputeHash(Encoding.UTF8.GetBytes(currentDateStamp + hardwareId)));
		}

		internal ADOEditorUtility.ShapeSnapshot CancelRules(UnityEngine.Object t2)
		{
			return new ADOEditorUtility.ShapeSnapshot((VRCPhysBoneCollider)t2);
		}

		internal ADOEditorUtility.ShapeSnapshot DisableRules(UnityEngine.Object t2)
		{
			return new ADOEditorUtility.ShapeSnapshot((VRCContactSender)t2);
		}

		internal ADOEditorUtility.ShapeSnapshot IncludeRules(UnityEngine.Object t2)
		{
			return new ADOEditorUtility.ShapeSnapshot((VRCContactReceiver)t2);
		}

		internal bool RateRules()
		{
			using HMACSHA256 hMACSHA = new HMACSHA256(Encoding.UTF8.GetBytes("of,ejcX?$0 &n*Uc{lG6_vk5)i!F:;/B]asd(H8[N 2lGc~H+rNjZafKv!W< -LypW.GY]U$w&>'htNSyCuYlEYmnmqX_cpVbS)nBoB=T)*A=ay`phI qK_$*1;O KG?" + licenseKey));
			return licenseToken == Convert.ToBase64String(hMACSHA.ComputeHash(Encoding.UTF8.GetBytes(currentDateStamp + hardwareId)));
		}

		internal bool ForgotRules()
		{
			using HMACSHA256 hMACSHA = new HMACSHA256(Encoding.UTF8.GetBytes("of,ejcX?$0 &n*Uc{lG6_vk5)i!F:;/B]asd(H8[N 2lGc~H+rNjZafKv!W< -LypW.GY]U$w&>'htNSyCuYlEYmnmqX_cpVbS)nBoB=T)*A=ay`phI qK_$*1;O KG?" + licenseKey));
			return licenseToken == Convert.ToBase64String(hMACSHA.ComputeHash(Encoding.UTF8.GetBytes(currentDateStamp + hardwareId)));
		}

		internal bool AssetRules()
		{
			using HMACSHA256 hMACSHA = new HMACSHA256(Encoding.UTF8.GetBytes("of,ejcX?$0 &n*Uc{lG6_vk5)i!F:;/B]asd(H8[N 2lGc~H+rNjZafKv!W< -LypW.GY]U$w&>'htNSyCuYlEYmnmqX_cpVbS)nBoB=T)*A=ay`phI qK_$*1;O KG?" + licenseKey));
			return licenseToken == Convert.ToBase64String(hMACSHA.ComputeHash(Encoding.UTF8.GetBytes(currentDateStamp + hardwareId)));
		}

		internal bool TestRules()
		{
			using HMACSHA256 hMACSHA = new HMACSHA256(Encoding.UTF8.GetBytes("of,ejcX?$0 &n*Uc{lG6_vk5)i!F:;/B]asd(H8[N 2lGc~H+rNjZafKv!W< -LypW.GY]U$w&>'htNSyCuYlEYmnmqX_cpVbS)nBoB=T)*A=ay`phI qK_$*1;O KG?" + licenseKey));
			return licenseToken == Convert.ToBase64String(hMACSHA.ComputeHash(Encoding.UTF8.GetBytes(currentDateStamp + hardwareId)));
		}

		internal bool ResetRules()
		{
			using HMACSHA256 hMACSHA = new HMACSHA256(Encoding.UTF8.GetBytes("of,ejcX?$0 &n*Uc{lG6_vk5)i!F:;/B]asd(H8[N 2lGc~H+rNjZafKv!W< -LypW.GY]U$w&>'htNSyCuYlEYmnmqX_cpVbS)nBoB=T)*A=ay`phI qK_$*1;O KG?" + licenseKey));
			return licenseToken == Convert.ToBase64String(hMACSHA.ComputeHash(Encoding.UTF8.GetBytes(currentDateStamp + hardwareId)));
		}

		internal Rect GetRules()
		{
			using (new GUILayout.HorizontalScope())
			{
				bool flag = GetSettings().hideToolsDuringTesting;
				string tooltip = (flag ? "Native tools are hidden during test." : "Native tools are visible during test.");
				using (new GUIColorScope(GUIColorScope.ColoringType.FG, flag, ADOEditorUtility.validColor, ADOEditorUtility.errorColor))
				{
					if (ADOEditorUtility.IconButton(new GUIContent(ADOEditorUtility.contents().customTool)
					{
						tooltip = tooltip
					}))
					{
						GetSettings().hideToolsDuringTesting.Toggle();
						Tools.hidden = false;
					}
				}
				GUILayout.FlexibleSpace();
				GUILayout.Label("Testing", ADOEditorUtility.styles().centeredBoldRichLabel);
				Rect lastRect = GUILayoutUtility.GetLastRect();
				GUILayout.FlexibleSpace();
				DrawSettingsButton();
				return lastRect;
			}
		}

		internal void VisitRules()
		{
			using (new GUIColorScope(GUIColorScope.ColoringType.BG, ADOEditorUtility.errorColor))
			{
				if (ADOEditorUtility.ClickableButton("Stop Testing") || ADOEditorUtility.CancelPressed() || ADOEditorUtility.SubmitPressed())
				{
					ToggleTestMode();
				}
			}
			using (new GUIColorScope(GUIColorScope.ColoringType.BG, ADOEditorUtility.secondaryActionColor))
			{
				if (ADOEditorUtility.ClickableButton("Restart"))
				{
					RestartTestMode();
				}
			}
			using (new GUIColorScope(GUIColorScope.ColoringType.BG, hasUnappliedTestChanges, ADOEditorUtility.validColor))
			{
				using (new EditorGUI.DisabledScope(!hasUnappliedTestChanges))
				{
					if (!ADOEditorUtility.ClickableButton("Apply All Changes"))
					{
						return;
					}
					foreach (UnityEngine.Object item in cloneHasUnappliedChanges.Keys.ToList())
					{
						if (cloneHasUnappliedChanges[item])
						{
							UnityEngine.Object obj = cloneToOriginal[item];
							if (obj != null)
							{
								Undo.RecordObject(obj, "ADO - Apply Changes");
								EditorUtility.CopySerialized(item, obj);
								cloneHasUnappliedChanges[item] = false;
							}
						}
					}
					hasUnappliedTestChanges = false;
					PromptForColliderRestart();
				}
			}
		}

		internal GameObject AwakeRules(Transform t)
		{
			return t.root.gameObject;
		}

		internal IEnumerable<VRCPhysBone> InvokeRules(GameObject o)
		{
			return o.GetComponentsInChildren<VRCPhysBone>(includeInactive: true);
		}

		internal IEnumerable<VRCPhysBoneColliderBase> CustomizeRules(GameObject o)
		{
			return o.GetComponentsInChildren<VRCPhysBoneColliderBase>(includeInactive: true);
		}

		internal GameObject MoveRules(Transform t)
		{
			return t.gameObject;
		}

		internal bool FillRules(GameObject o)
		{
			return o;
		}

		internal bool ChangeRules()
		{
			using HMACSHA256 hMACSHA = new HMACSHA256(Encoding.UTF8.GetBytes("of,ejcX?$0 &n*Uc{lG6_vk5)i!F:;/B]asd(H8[N 2lGc~H+rNjZafKv!W< -LypW.GY]U$w&>'htNSyCuYlEYmnmqX_cpVbS)nBoB=T)*A=ay`phI qK_$*1;O KG?" + licenseKey));
			return licenseToken == Convert.ToBase64String(hMACSHA.ComputeHash(Encoding.UTF8.GetBytes(currentDateStamp + hardwareId)));
		}

		internal IEnumerable<string> CalculateRules(VRCContactSender cs)
		{
			return cs.collisionTags;
		}

		internal IEnumerable<string> PopRules(VRCContactReceiver cr)
		{
			return cr.collisionTags;
		}

		internal string CallRules(string s)
		{
			return "Default/" + s;
		}

		internal bool PostRules(VRCAvatarDescriptor.CustomAnimLayer rc)
		{
			if (rc.isDefault)
			{
				return false;
			}
			return rc.animatorController;
		}

		internal UnityEditor.Animations.AnimatorController LoginRules(VRCAvatarDescriptor.CustomAnimLayer rc)
		{
			return AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>(AssetDatabase.GetAssetPath(rc.animatorController));
		}

		internal bool RemoveRules(UnityEditor.Animations.AnimatorController c)
		{
			return c;
		}

		internal IEnumerable<UnityEngine.AnimatorControllerParameter> DestroyRules(UnityEditor.Animations.AnimatorController c)
		{
			return c.parameters;
		}

		internal string CreateRules(UnityEngine.AnimatorControllerParameter p)
		{
			return p.name;
		}

		internal bool CloneRules(string p)
		{
			return !ADOEditorUtility.reservedAvatarParameters.Contains(p);
		}

		internal bool FlushRules(VRCAvatarDescriptor a)
		{
			return (UnityEngine.Object)(object)a;
		}

		internal string RegisterRules(VRCAvatarDescriptor x)
		{
			return ((UnityEngine.Object)(object)x).name;
		}

		internal bool PatchRules(UnityEngine.Object b)
		{
			if (b != null && cloneHasUnappliedChanges.ContainsKey(b))
			{
				return cloneToOriginal[b] != null;
			}
			return false;
		}

		internal bool CalcRules(UnityEngine.Object b)
		{
			return cloneHasUnappliedChanges[b];
		}

		internal void MapRules()
		{
			isSendingFeedback = false;
			feedbackPanelOpen = false;
			RepaintOpenWindowsDelayed();
		}

		internal void SortRules()
		{
			VerifyLicense(isres: false);
		}

		internal bool SetupRules()
		{
			using HMACSHA256 hMACSHA = new HMACSHA256(Encoding.UTF8.GetBytes("of,ejcX?$0 &n*Uc{lG6_vk5)i!F:;/B]asd(H8[N 2lGc~H+rNjZafKv!W< -LypW.GY]U$w&>'htNSyCuYlEYmnmqX_cpVbS)nBoB=T)*A=ay`phI qK_$*1;O KG?" + licenseKey));
			return licenseToken == Convert.ToBase64String(hMACSHA.ComputeHash(Encoding.UTF8.GetBytes(currentDateStamp + hardwareId)));
		}

		internal void PrintRules(Exception exception)
		{
			isVerifyingLicense = false;
			isLicensed = false;
			licenseCheckRetryOffered = true;
			Log($"Something went wrong while verifying license:\n\n{exception}", CustomLogType.Error);
		}

		internal void FindRules(JsonObject response)
		{
			isActivatingLicense = false;
			HandleServerResponse(response, delegate
			{
				licenseKeyEntryRequired = false;
				GetSettings().a_HasSucceededLastVerification.SetValue(useres: true);
				VerifyLicense(isres: true);
			});
		}

		internal void CollectRules()
		{
			licenseKeyEntryRequired = false;
			GetSettings().a_HasSucceededLastVerification.SetValue(useres: true);
			VerifyLicense(isres: true);
		}

		internal void ValidateRules(Exception exception)
		{
			isActivatingLicense = false;
			Log($"Something went wrong activating license!\n\n{exception}", CustomLogType.Error);
		}

		internal bool RestartRules(ProcessRunner p)
		{
			return p.isFinished;
		}

		internal bool _003CGenerateHardwareId_003Eb__527_0(string v)
		{
			return !string.IsNullOrWhiteSpace(v);
		}

		internal bool _003CGenerateHardwareId_003Eb__528_0((bool, string) i)
		{
			return !i.Item1;
		}

		internal string _003CGenerateHardwareId_003Eb__529_0((bool, string) i)
		{
			return i.Item2;
		}

		internal bool _003CGenerateHardwareId_003Eb__530_0((bool, string) i)
		{
			return !i.Item1;
		}

		internal string _003CGenerateHardwareId_003Eb__531_0((bool, string) i)
		{
			return i.Item2;
		}

		internal bool ConcatRules()
		{
			using HMACSHA256 hMACSHA = new HMACSHA256(Encoding.UTF8.GetBytes("of,ejcX?$0 &n*Uc{lG6_vk5)i!F:;/B]asd(H8[N 2lGc~H+rNjZafKv!W< -LypW.GY]U$w&>'htNSyCuYlEYmnmqX_cpVbS)nBoB=T)*A=ay`phI qK_$*1;O KG?" + licenseKey));
			return licenseToken == Convert.ToBase64String(hMACSHA.ComputeHash(Encoding.UTF8.GetBytes(currentDateStamp + hardwareId)));
		}

		internal bool LogoutRules()
		{
			using HMACSHA256 hMACSHA = new HMACSHA256(Encoding.UTF8.GetBytes("of,ejcX?$0 &n*Uc{lG6_vk5)i!F:;/B]asd(H8[N 2lGc~H+rNjZafKv!W< -LypW.GY]U$w&>'htNSyCuYlEYmnmqX_cpVbS)nBoB=T)*A=ay`phI qK_$*1;O KG?" + licenseKey));
			return licenseToken == Convert.ToBase64String(hMACSHA.ComputeHash(Encoding.UTF8.GetBytes(currentDateStamp + hardwareId)));
		}

		internal void ExcludeRules()
		{
			List<(string, string)> list = BuildRequestFields("transferlicenserequest");
			AppendRequestHash(list);
			SendServerCommand(BuildJsonObject(list.ToArray())).HandleTask(delegate(JsonObject response)
			{
				_003C_003Ec__DisplayClass179_0 _003C_003Ec__DisplayClass179_ = new _003C_003Ec__DisplayClass179_0
				{
					candidateModel = response
				};
				isRequestingTransferCode = false;
				HandleServerResponse(_003C_003Ec__DisplayClass179_.candidateModel, _003C_003Ec__DisplayClass179_.RegisterSpecification);
			}, delegate(Exception exception)
			{
				isRequestingTransferCode = false;
				Log($"Something went wrong transferring license! Please contact support.\n\n{exception}", CustomLogType.Error);
			}, null, null, RepaintOpenWindowsDelayed);
		}

		internal void AddRules(JsonObject response)
		{
			_003C_003Ec__DisplayClass179_0 _003C_003Ec__DisplayClass179_ = new _003C_003Ec__DisplayClass179_0
			{
				candidateModel = response
			};
			isRequestingTransferCode = false;
			HandleServerResponse(_003C_003Ec__DisplayClass179_.candidateModel, _003C_003Ec__DisplayClass179_.RegisterSpecification);
		}

		internal void PublishRules(Exception exception)
		{
			isRequestingTransferCode = false;
			Log($"Something went wrong transferring license! Please contact support.\n\n{exception}", CustomLogType.Error);
		}

		internal void InstantiateRules()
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
					VerifyLicense(isres: true);
				});
			}, delegate(Exception exception)
			{
				isConfirmingTransfer = false;
				Log($"Something went wrong transferring license! Please contact support.\n\n{exception}", CustomLogType.Error);
			}, null, null, RepaintOpenWindowsDelayed);
		}

		internal void RevertRules(JsonObject response)
		{
			isConfirmingTransfer = false;
			HandleServerResponse(response, delegate
			{
				showingTransferPanel = false;
				transferCodeSent = false;
				licenseKeyEntryRequired = false;
				VerifyLicense(isres: true);
			});
		}

		internal void ReflectTokenizer()
		{
			showingTransferPanel = false;
			transferCodeSent = false;
			licenseKeyEntryRequired = false;
			VerifyLicense(isres: true);
		}

		internal void CountTokenizer(Exception exception)
		{
			isConfirmingTransfer = false;
			Log($"Something went wrong transferring license! Please contact support.\n\n{exception}", CustomLogType.Error);
		}

		internal void SetTokenizer()
		{
			SessionState.EraseString("No1lKII9IzcBAbihub6nCg==updateinfo");
			ForceUpdateCheck();
		}

		internal void DeleteTokenizer()
		{
			feedbackPanelOpen.Toggle();
		}

		internal void NewTokenizer()
		{
			GetSettings().a_VerifyOnDisplay.Toggle();
			GetSettings().a_VerifyOnProjectLoad.SetValue(useres: false);
		}

		internal void SelectTokenizer()
		{
			GetSettings().a_VerifyOnProjectLoad.Toggle();
			GetSettings().a_VerifyOnDisplay.SetValue(useres: false);
		}

		internal void RunTokenizer()
		{
			Application.OpenURL("");
		}

		internal void StopTokenizer()
		{
			Application.OpenURL(extraMenuLinks[0].Item2);
		}

		internal void WriteTokenizer()
		{
			Application.OpenURL("");
		}

		internal void DefineTokenizer()
		{
			Application.OpenURL("https://dreadrith.com/license-tos");
		}

		internal void PushTokenizer()
		{
			CheckForUpdate(isident: false);
		}

		internal void UpdateTokenizer(Exception exc)
		{
			Log($"Something went wrong while checking for an update!\n\n{exc}", CustomLogType.Error);
		}

		internal void InsertTokenizer()
		{
			isCheckingForUpdate = false;
			RepaintOpenWindowsDelayed();
		}

		internal async Task PrepareTokenizer()
		{
			await Task.Delay(3000);
			GetSettings().u_updateHidden.SetValue(useres: true);
			RepaintOpenWindowsDelayed();
		}
	}

	[CompilerGenerated]
	private sealed class _003C_003Ec__DisplayClass132_0
	{
		public string helperModel;

		internal void PostTokenizer()
		{
			bool licenseRestoredFromCache = ADOverhaul.licenseRestoredFromCache;
			isLicensed = false;
			ADOverhaul.licenseRestoredFromCache = false;
			licenseToken = (licenseUsername = (licenseVariant = string.Empty));
			GetSettings().a_HasSucceededLastVerification.SetValue(useres: false);
			SessionState.EraseBool(helperModel);
			ViewSystem(licenseRestoredFromCache);
		}

		internal string LoginTokenizer(string key, ref _003C_003Ec__DisplayClass132_1 _003C_003Ec__DisplayClass132_1_0, ref _003C_003Ec__DisplayClass132_2 _003C_003Ec__DisplayClass132_2_0)
		{
			return DecryptSessionValue(SessionState.GetString(HashSessionReadKey(helperModel + key, ref _003C_003Ec__DisplayClass132_2_0), string.Empty), ref _003C_003Ec__DisplayClass132_1_0);
		}

		internal void RemoveTokenizer()
		{
			List<(string, string)> list = BuildRequestFields("verifylicense");
			AppendRequestHash(list);
			SendServerCommand(BuildJsonObject(list.ToArray())).HandleTask(delegate(JsonObject response)
			{
				_003C_003Ec__DisplayClass132_3 _003C_003Ec__DisplayClass132_ = new _003C_003Ec__DisplayClass132_3
				{
					baseModel = this,
					_CreatorModel = response
				};
				isVerifyingLicense = false;
				licenseKeyEntryRequired = true;
				HandleServerResponse(_003C_003Ec__DisplayClass132_._CreatorModel, _003C_003Ec__DisplayClass132_.CalcTokenizer, delegate
				{
					bool licenseRestoredFromCache = ADOverhaul.licenseRestoredFromCache;
					isLicensed = false;
					ADOverhaul.licenseRestoredFromCache = false;
					licenseToken = (licenseUsername = (licenseVariant = string.Empty));
					GetSettings().a_HasSucceededLastVerification.SetValue(useres: false);
					SessionState.EraseBool(helperModel);
					ViewSystem(licenseRestoredFromCache);
				}, isres2: false);
			}, _003C_003Ec._ContextConfig.PrintRules, null, null, RepaintOpenWindowsDelayed);
		}

		internal void DestroyTokenizer(JsonObject response)
		{
			_003C_003Ec__DisplayClass132_3 _003C_003Ec__DisplayClass132_ = new _003C_003Ec__DisplayClass132_3
			{
				baseModel = this,
				_CreatorModel = response
			};
			isVerifyingLicense = false;
			licenseKeyEntryRequired = true;
			HandleServerResponse(_003C_003Ec__DisplayClass132_._CreatorModel, _003C_003Ec__DisplayClass132_.CalcTokenizer, delegate
			{
				bool licenseRestoredFromCache = ADOverhaul.licenseRestoredFromCache;
				isLicensed = false;
				ADOverhaul.licenseRestoredFromCache = false;
				licenseToken = (licenseUsername = (licenseVariant = string.Empty));
				GetSettings().a_HasSucceededLastVerification.SetValue(useres: false);
				SessionState.EraseBool(helperModel);
				ViewSystem(licenseRestoredFromCache);
			}, isres2: false);
		}

		internal void CreateTokenizer(string key, string value, ref _003C_003Ec__DisplayClass132_4 _003C_003Ec__DisplayClass132_4_0, ref _003C_003Ec__DisplayClass132_5 _003C_003Ec__DisplayClass132_5_0)
		{
			SessionState.SetString(HashSessionWriteKey(helperModel + key, ref _003C_003Ec__DisplayClass132_5_0), EncryptSessionValue(value, ref _003C_003Ec__DisplayClass132_4_0));
		}
	}

	[StructLayout(LayoutKind.Auto)]
	[CompilerGenerated]
	private struct _003C_003Ec__DisplayClass132_1
	{
		public AesManaged _PageModel;
	}

	[StructLayout(LayoutKind.Auto)]
	[CompilerGenerated]
	private struct _003C_003Ec__DisplayClass132_2
	{
		public HMACSHA1 prototypeModel;
	}

	[CompilerGenerated]
	private sealed class _003C_003Ec__DisplayClass132_3
	{
		public JsonObject _CreatorModel;

		public _003C_003Ec__DisplayClass132_0 baseModel;

		internal void CalcTokenizer()
		{
			try
			{
				string text = _CreatorModel.Item("date");
				if (!(RefreshDateStamp() != text))
				{
					licenseUsername = _CreatorModel.Item("username");
					licenseVariant = _CreatorModel.Item("variant");
					licenseToken = _CreatorModel.Item("token");
					RefreshLicensedToDisplayName();
					ComputeDeviceDateFingerprint();
					string info = _CreatorModel.Item("message");
					if (!licenseRestoredFromCache)
					{
						Log(info);
					}
					isLicensed = true;
					GetSettings().a_HasSucceededLastVerification.SetValue(useres: true);
					EditorPrefs.SetString("No1lKII9IzcBAbihub6nCg==LK", licenseKey);
					_003C_003Ec__DisplayClass132_4 _003C_003Ec__DisplayClass132_4_ = default(_003C_003Ec__DisplayClass132_4);
					_003C_003Ec__DisplayClass132_4_.getterModel = new AesManaged();
					try
					{
						_003C_003Ec__DisplayClass132_4_.getterModel.Key = Convert.FromBase64String("LWw2tFi+lgG6KK4+nMum8RuWZMIOhu1urChsHMbizPM=");
						_003C_003Ec__DisplayClass132_4_.getterModel.IV = Convert.FromBase64String("MEZqk6gCgPTwifeH3YrTlQ==");
						_003C_003Ec__DisplayClass132_5 _003C_003Ec__DisplayClass132_5_ = default(_003C_003Ec__DisplayClass132_5);
						_003C_003Ec__DisplayClass132_5_._AdvisorModel = new HMACSHA1(Encoding.UTF8.GetBytes(baseModel.helperModel));
						try
						{
							baseModel.CreateTokenizer("date", currentDateStamp, ref _003C_003Ec__DisplayClass132_4_, ref _003C_003Ec__DisplayClass132_5_);
							baseModel.CreateTokenizer("u", licenseUsername, ref _003C_003Ec__DisplayClass132_4_, ref _003C_003Ec__DisplayClass132_5_);
							baseModel.CreateTokenizer("v", licenseVariant, ref _003C_003Ec__DisplayClass132_4_, ref _003C_003Ec__DisplayClass132_5_);
							baseModel.CreateTokenizer("r", licenseToken, ref _003C_003Ec__DisplayClass132_4_, ref _003C_003Ec__DisplayClass132_5_);
							baseModel.CreateTokenizer("m", hardwareId, ref _003C_003Ec__DisplayClass132_4_, ref _003C_003Ec__DisplayClass132_5_);
						}
						finally
						{
							if (_003C_003Ec__DisplayClass132_5_._AdvisorModel != null)
							{
								((IDisposable)_003C_003Ec__DisplayClass132_5_._AdvisorModel).Dispose();
							}
						}
					}
					finally
					{
						if (_003C_003Ec__DisplayClass132_4_.getterModel != null)
						{
							((IDisposable)_003C_003Ec__DisplayClass132_4_.getterModel).Dispose();
						}
					}
					SessionState.SetBool(baseModel.helperModel, value: true);
					if (!new Func<bool>(_003C_003Ec._ContextConfig.SetupRules)())
					{
						baseModel.PostTokenizer();
					}
					FlushLicensedCallbacks(acceptident: false);
				}
				else
				{
					Log("Date Mismatch! Please make sure your system's date is correct.\nLocal: " + currentDateStamp + "  |  Remote: " + text, CustomLogType.Error);
					licenseCheckRetryOffered = true;
					baseModel.PostTokenizer();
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
	private struct _003C_003Ec__DisplayClass132_4
	{
		public AesManaged getterModel;
	}

	[StructLayout(LayoutKind.Auto)]
	[CompilerGenerated]
	private struct _003C_003Ec__DisplayClass132_5
	{
		public HMACSHA1 _AdvisorModel;
	}

	[StructLayout(LayoutKind.Auto)]
	[CompilerGenerated]
	private struct _003C_003Ec__DisplayClass138_1
	{
		public AesManaged _AdapterModel;
	}

	[CompilerGenerated]
	private sealed class _003C_003Ec__DisplayClass138_3
	{
		public string[] printerModel;

		internal bool MoveSpecification(string v)
		{
			return v == printerModel[0];
		}
	}

	[CompilerGenerated]
	private sealed class _003C_003Ec__DisplayClass179_0
	{
		public JsonObject candidateModel;

		internal void RegisterSpecification()
		{
			transferTargetEmail = candidateModel.Item("transfer_email");
			transferCodeSent = true;
		}
	}

	[StructLayout(LayoutKind.Auto)]
	[CompilerGenerated]
	private struct _003C_003Ec__DisplayClass46_0
	{
		public bool _ParameterModel;

		public UnityEngine.Object m_ImporterModel;

		public UnityEngine.Object[] m_RegModel;

		public ADOEditorUtility.ShapeSnapshot[] messageModel;

		public int _BridgeModel;

		public int _UtilsModel;

		public Vector3 m_IdentifierModel;

		public float _GlobalModel;
	}

	[StructLayout(LayoutKind.Auto)]
	[CompilerGenerated]
	private struct _003C_003Ec__DisplayClass46_1
	{
		public float _PolicyModel;
	}

	[StructLayout(LayoutKind.Auto)]
	[CompilerGenerated]
	private struct _003C_003Ec__DisplayClass46_2
	{
		public float _DispatcherModel;
	}

	[StructLayout(LayoutKind.Auto)]
	[CompilerGenerated]
	private struct _003C_003Ec__DisplayClass46_3
	{
		public Vector3 m_CollectionModel;

		public Vector3 _ReaderModel;

		public Vector3 m_PoolModel;

		public Vector3 m_WriterModel;
	}

	[StructLayout(LayoutKind.Auto)]
	[CompilerGenerated]
	private struct _003C_003Ec__DisplayClass54_0
	{
		public List<Transform> interpreterModel;
	}

	[StructLayout(LayoutKind.Auto)]
	[CompilerGenerated]
	private struct _003C_003Ec__DisplayClass86_0
	{
		public SerializedProperty _SingletonModel;
	}

	[StructLayout(LayoutKind.Auto)]
	[CompilerGenerated]
	private struct _003C_003Ec__DisplayClass86_1
	{
		public UnityEditor.Animations.AnimatorController m_ProcModel;
	}

	private static bool physBoneReflectionResolved;

	private static MethodInfo physBoneManagerLateUpdate;

	private static MethodInfo physBoneManagerOnDestroy;

	private static MethodInfo physBoneStart;

	private static MethodInfo physBoneOnEnable;

	private static MethodInfo physBoneOnDisable;

	private static MethodInfo physBoneColliderStart;

	private static MethodInfo physBoneColliderOnEnable;

	private static MethodInfo physBoneColliderOnDisable;

	private static bool isTesting;

	private static PhysBoneManager testPhysBoneManager;

	private static GameObject testRoot;

	private static GameObject[] testSourceRoots;

	private static GameObject[] selectedObjectsBeforeTest;

	private static GameObject activeObjectBeforeTest;

	private static VRCPhysBone[] testPhysBones;

	private static bool[] testPhysBoneEnabled;

	private static bool[] testPhysBoneStarted;

	private static VRCPhysBoneCollider[] testColliders;

	private static bool[] testColliderEnabled;

	private static bool[] testColliderStarted;

	private static readonly int handleControlIdBase = "ADOControlID".GetHashCode();

	private static VRCAvatarDescriptor selectedAvatar;

	private static VRCAvatarDescriptor[] sceneAvatars;

	private static string[] avatarParameterNames;

	private static string[] avatarCollisionTags;

	private static string[] avatarPlayableLayerNames;

	private static int[] avatarPlayableLayerTypes;

	private static bool m_Worker;

	private static bool editingRadius;

	private static bool editingHeight;

	private static bool editingPosition;

	private static bool editingRotation;

	private static bool shapeHasRadius;

	private static bool shapeHasHeight;

	private static bool shapeHasRotation;

	private static readonly ADOEditorUtility.ResizeHandle sceneViewPanelResizeHandle = new ADOEditorUtility.ResizeHandle();

	private static readonly int tooltipDragControlId = GUIUtility.GetControlID("ADOTooltipDragControlID".GetHashCode(), FocusType.Passive);

	private static Dictionary<UnityEngine.Object, UnityEngine.Object> originalToClone = new Dictionary<UnityEngine.Object, UnityEngine.Object>();

	private static Dictionary<UnityEngine.Object, UnityEngine.Object> cloneToOriginal = new Dictionary<UnityEngine.Object, UnityEngine.Object>();

	private static Dictionary<UnityEngine.Object, bool> cloneHasUnappliedChanges = new Dictionary<UnityEngine.Object, bool>();

	private static bool hasUnappliedTestChanges;

	private static bool colliderChangedDuringTest;

	private static bool hasShownColliderRestartPrompt;

	private static bool bugReporterOpen;

	private static bool isSendingBugReport;

	private static string bugReportText;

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

	private static readonly SemVer version = "0.11.1";

	private static readonly (string, string)[] extraMenuLinks = new(string, string)[0];

	private static void DrawShapeProperties(UnityEngine.Object instance, SerializedProperty[] result, Action serv, bool testtask2)
	{
		SerializedProperty serializedProperty = result[0];
		SerializedProperty property = result[1];
		SerializedProperty serializedProperty2 = result[5];
		SerializedProperty serializedProperty3 = (testtask2 ? result[6] : null);
		SerializedProperty asset = (testtask2 ? result[7] : null);
		int intValue = serializedProperty.intValue;
		if (!((Func<bool>)delegate
		{
			using HMACSHA256 hMACSHA = new HMACSHA256(Encoding.UTF8.GetBytes("of,ejcX?$0 &n*Uc{lG6_vk5)i!F:;/B]asd(H8[N 2lGc~H+rNjZafKv!W< -LypW.GY]U$w&>'htNSyCuYlEYmnmqX_cpVbS)nBoB=T)*A=ay`phI qK_$*1;O KG?" + licenseKey));
			return licenseToken == Convert.ToBase64String(hMACSHA.ComputeHash(Encoding.UTF8.GetBytes(currentDateStamp + hardwareId)));
		})())
		{
			return;
		}
		using (new GUILayout.HorizontalScope())
		{
			EditorGUI.BeginChangeCheck();
			EditorGUILayout.PropertyField(serializedProperty, new GUIContent("Type"));
			if (EditorGUI.EndChangeCheck())
			{
				switch (intValue)
				{
				case 2:
					editingHeight = false;
					editingRadius = false;
					break;
				case 0:
					editingRotation = false;
					editingHeight = false;
					break;
				}
				serv();
			}
			if (testtask2 && serializedProperty3 != null)
			{
				using (new GUIColorScope(GUIColorScope.ColoringType.BG, serializedProperty3.boolValue, ADOEditorUtility.highlightColor, ADOEditorUtility.validColor))
				{
					serializedProperty3.boolValue = ADOEditorUtility.ToggleButton(serializedProperty3.boolValue, serializedProperty3.boolValue ? "Inside Bounds" : "Outside Bounds", GUI.skin.button, GUILayout.ExpandWidth(expand: false));
				}
			}
		}
		if (!((Func<bool>)delegate
		{
			using HMACSHA256 hMACSHA = new HMACSHA256(Encoding.UTF8.GetBytes("of,ejcX?$0 &n*Uc{lG6_vk5)i!F:;/B]asd(H8[N 2lGc~H+rNjZafKv!W< -LypW.GY]U$w&>'htNSyCuYlEYmnmqX_cpVbS)nBoB=T)*A=ay`phI qK_$*1;O KG?" + licenseKey));
			return licenseToken == Convert.ToBase64String(hMACSHA.ComputeHash(Encoding.UTF8.GetBytes(currentDateStamp + hardwareId)));
		})())
		{
			return;
		}
		using (new GUILayout.HorizontalScope())
		{
			EditorGUILayout.PropertyField(property, new GUIContent("Root"));
			if (GUILayout.Button(new GUIContent("S", "Set to Self"), GUILayout.Width(18f), GUILayout.Height(18f)))
			{
				Undo.RecordObject(instance, "Set Root to Self");
				Component component = instance as Component;
				if ((bool)component)
				{
					SerializedObject serializedObject = new SerializedObject(component);
					serializedObject.FindProperty("rootTransform").objectReferenceValue = component.transform;
					serializedObject.ApplyModifiedProperties();
				}
			}
		}
		EditorGUILayout.Space();
		DrawEditableShapeProperty(result, 0);
		DrawEditableShapeProperty(result, 1);
		DrawEditableShapeProperty(result, 2);
		if (serializedProperty.enumValueIndex != 0)
		{
			using (new GUILayout.HorizontalScope())
			{
				using (EditorGUI.ChangeCheckScope changeCheckScope = new EditorGUI.ChangeCheckScope())
				{
					Vector3 eulerAngles = serializedProperty2.quaternionValue.eulerAngles;
					eulerAngles = EditorGUILayout.Vector3Field(new GUIContent("Rotation", "Rotation offset from the root transform"), eulerAngles);
					if (changeCheckScope.changed)
					{
						serializedProperty2.quaternionValue = Quaternion.Euler(eulerAngles);
					}
				}
				using (new GUIColorScope(GUIColorScope.ColoringType.BG, editingRotation, Color.green, Color.red))
				{
					editingRotation = GUILayout.Toggle(editingRotation, ADOEditorUtility.contents().edit, ADOEditorUtility.styles().compactIconButton, GUILayout.Width(18f), GUILayout.Height(18f));
				}
			}
		}
		if (testtask2)
		{
			DrawOptionalProperty(asset);
		}
	}

	private static void DrawShapeHandles(UnityEngine.Object first, UnityEngine.Object[] token, int length_util, Color instance2)
	{
		_003C_003Ec__DisplayClass46_0 visitor = default(_003C_003Ec__DisplayClass46_0);
		visitor.m_ImporterModel = first;
		visitor.m_RegModel = token;
		if (Event.current.type == EventType.KeyDown && (Event.current.keyCode == KeyCode.Return || Event.current.keyCode == KeyCode.KeypadEnter || Event.current.keyCode == KeyCode.Escape))
		{
			editingRotation = false;
			editingPosition = false;
			editingHeight = false;
			editingRadius = false;
		}
		if (!visitor.m_ImporterModel)
		{
			return;
		}
		Handles.color = instance2;
		visitor._BridgeModel = 0;
		for (int i = 0; i < visitor.m_RegModel.Length; i++)
		{
			if (visitor.m_RegModel[i] == visitor.m_ImporterModel)
			{
				visitor._BridgeModel = i;
				break;
			}
		}
		switch (length_util)
		{
		case 0:
			visitor.messageModel = visitor.m_RegModel.Select((UnityEngine.Object t2) => new ADOEditorUtility.ShapeSnapshot((VRCPhysBoneCollider)t2)).ToArray();
			break;
		default:
			visitor.messageModel = visitor.m_RegModel.Select((UnityEngine.Object t2) => new ADOEditorUtility.ShapeSnapshot((VRCContactReceiver)t2)).ToArray();
			break;
		case 1:
			visitor.messageModel = visitor.m_RegModel.Select((UnityEngine.Object t2) => new ADOEditorUtility.ShapeSnapshot((VRCContactSender)t2)).ToArray();
			break;
		}
		Transform rootTransform = visitor.messageModel[visitor._BridgeModel].rootTransform;
		visitor._GlobalModel = GetMaxLossyScale(rootTransform);
		int shapeType = visitor.messageModel[visitor._BridgeModel].shapeType;
		if (!((Func<bool>)delegate
		{
			using HMACSHA256 hMACSHA = new HMACSHA256(Encoding.UTF8.GetBytes("of,ejcX?$0 &n*Uc{lG6_vk5)i!F:;/B]asd(H8[N 2lGc~H+rNjZafKv!W< -LypW.GY]U$w&>'htNSyCuYlEYmnmqX_cpVbS)nBoB=T)*A=ay`phI qK_$*1;O KG?" + licenseKey));
			return licenseToken == Convert.ToBase64String(hMACSHA.ComputeHash(Encoding.UTF8.GetBytes(currentDateStamp + hardwareId)));
		})())
		{
			return;
		}
		Quaternion quaternion = rootTransform.rotation * visitor.messageModel[visitor._BridgeModel].rotation;
		visitor.m_IdentifierModel = rootTransform.TransformPoint(visitor.messageModel[visitor._BridgeModel].position);
		Vector3 vector = quaternion * Vector3.up;
		float num = visitor.messageModel[visitor._BridgeModel].height * 0.5f - visitor.messageModel[visitor._BridgeModel].radius;
		float num2 = visitor.messageModel[visitor._BridgeModel].radius * visitor._GlobalModel;
		Vector3 vector2 = num2 * vector;
		Vector3 vector3 = visitor.m_IdentifierModel + Mathf.Max(num * visitor._GlobalModel, 0f) * (rootTransform.rotation * visitor.messageModel[visitor._BridgeModel].rotation * Vector3.up);
		Vector3 vector4 = visitor.m_IdentifierModel - Mathf.Max(num * visitor._GlobalModel, 0f) * (rootTransform.rotation * visitor.messageModel[visitor._BridgeModel].rotation * Vector3.up);
		visitor._UtilsModel = (Event.current.shift ? 2 : (Event.current.alt ? 1 : 0));
		visitor._ParameterModel = visitor._UtilsModel == 1;
		if (editingPosition)
		{
			using EditorGUI.ChangeCheckScope changeCheckScope = new EditorGUI.ChangeCheckScope();
			bool flag = Tools.pivotRotation == PivotRotation.Local;
			Vector3 vector5 = Handles.PositionHandle(visitor.m_IdentifierModel, flag ? quaternion : Quaternion.identity);
			if (changeCheckScope.changed)
			{
				if (!visitor._ParameterModel)
				{
					Undo.RecordObjects(visitor.m_RegModel, "Adjust Position");
				}
				else
				{
					Undo.RecordObject(visitor.m_ImporterModel, "Adjust Position");
				}
				Vector3 vector6 = vector5 - visitor.m_IdentifierModel;
				if (flag || visitor._UtilsModel != 0)
				{
					vector6 = rootTransform.InverseTransformVector(vector6);
				}
				switch (visitor._UtilsModel)
				{
				case 0:
				{
					for (int num4 = 0; num4 < visitor.messageModel.Length; num4++)
					{
						if (!flag)
						{
							visitor.messageModel[num4].position += visitor.messageModel[num4].rootTransform.InverseTransformVector(vector6);
						}
						else if (!(visitor.messageModel[num4].source == visitor.messageModel[visitor._BridgeModel].source))
						{
							visitor.messageModel[num4].position += visitor.messageModel[num4].rotation * Quaternion.Inverse(visitor.messageModel[visitor._BridgeModel].rotation) * vector6;
						}
						else
						{
							visitor.messageModel[visitor._BridgeModel].position += vector6;
						}
					}
					break;
				}
				case 1:
					visitor.messageModel[visitor._BridgeModel].position += vector6;
					break;
				case 2:
				{
					visitor.messageModel[visitor._BridgeModel].position += vector6;
					for (int num3 = 0; num3 < visitor.messageModel.Length; num3++)
					{
						visitor.messageModel[num3].position = visitor.messageModel[visitor._BridgeModel].position;
					}
					break;
				}
				}
			}
		}
		if (!((Func<bool>)delegate
		{
			using HMACSHA256 hMACSHA = new HMACSHA256(Encoding.UTF8.GetBytes("of,ejcX?$0 &n*Uc{lG6_vk5)i!F:;/B]asd(H8[N 2lGc~H+rNjZafKv!W< -LypW.GY]U$w&>'htNSyCuYlEYmnmqX_cpVbS)nBoB=T)*A=ay`phI qK_$*1;O KG?" + licenseKey));
			return licenseToken == Convert.ToBase64String(hMACSHA.ComputeHash(Encoding.UTF8.GetBytes(currentDateStamp + hardwareId)));
		})())
		{
			return;
		}
		if (editingRotation && shapeType != 0)
		{
			using EditorGUI.ChangeCheckScope changeCheckScope2 = new EditorGUI.ChangeCheckScope();
			Quaternion quaternion2 = Handles.RotationHandle(quaternion, visitor.m_IdentifierModel);
			if (changeCheckScope2.changed)
			{
				if (!visitor._ParameterModel)
				{
					Undo.RecordObjects(visitor.m_RegModel, "Adjust Rotation");
				}
				else
				{
					Undo.RecordObject(visitor.m_ImporterModel, "Adjust Rotation");
				}
				Quaternion rotation = Quaternion.Euler((Quaternion.Inverse(rootTransform.rotation) * quaternion2).eulerAngles);
				switch (visitor._UtilsModel)
				{
				case 1:
					visitor.messageModel[visitor._BridgeModel].rotation = rotation;
					break;
				case 0:
				case 2:
				{
					for (int num5 = 0; num5 < visitor.messageModel.Length; num5++)
					{
						visitor.messageModel[num5].rotation = rotation;
					}
					break;
				}
				}
			}
		}
		if (editingRadius && shapeType != 2)
		{
			bool flag2 = shapeType == 1;
			_003C_003Ec__DisplayClass46_1 consumer = default(_003C_003Ec__DisplayClass46_1);
			using (EditorGUI.ChangeCheckScope changeCheckScope3 = new EditorGUI.ChangeCheckScope())
			{
				Vector3 position = (flag2 ? vector3 : visitor.m_IdentifierModel);
				Quaternion rotation2 = (flag2 ? quaternion : Quaternion.identity);
				consumer._PolicyModel = Handles.RadiusHandle(rotation2, position, num2, handlesOnly: true) / visitor._GlobalModel;
				ApplyRadiusChange(changeCheckScope3.changed, ref visitor, ref consumer);
			}
			if (flag2)
			{
				using EditorGUI.ChangeCheckScope changeCheckScope4 = new EditorGUI.ChangeCheckScope();
				consumer._PolicyModel = Handles.RadiusHandle(quaternion, vector4, num2, handlesOnly: true) / visitor._GlobalModel;
				ApplyRadiusChange(changeCheckScope4.changed, ref visitor, ref consumer);
			}
		}
		if (editingHeight && shapeType == 1)
		{
			if (!((Func<bool>)delegate
			{
				using HMACSHA256 hMACSHA = new HMACSHA256(Encoding.UTF8.GetBytes("of,ejcX?$0 &n*Uc{lG6_vk5)i!F:;/B]asd(H8[N 2lGc~H+rNjZafKv!W< -LypW.GY]U$w&>'htNSyCuYlEYmnmqX_cpVbS)nBoB=T)*A=ay`phI qK_$*1;O KG?" + licenseKey));
				return licenseToken == Convert.ToBase64String(hMACSHA.ComputeHash(Encoding.UTF8.GetBytes(currentDateStamp + hardwareId)));
			})())
			{
				return;
			}
			_003C_003Ec__DisplayClass46_3 col = default(_003C_003Ec__DisplayClass46_3);
			col.m_PoolModel = Vector3.zero;
			col.m_WriterModel = Vector3.zero;
			col.m_CollectionModel = vector3 + vector2;
			col._ReaderModel = vector4 - vector2;
			using (EditorGUI.ChangeCheckScope changeCheckScope5 = new EditorGUI.ChangeCheckScope())
			{
				col.m_PoolModel = Handles.Slider(col.m_CollectionModel, vector);
				ApplyHeightChange(changeCheckScope5.changed, writeivk: true, ref visitor, ref col);
			}
			using (EditorGUI.ChangeCheckScope changeCheckScope6 = new EditorGUI.ChangeCheckScope())
			{
				col.m_WriterModel = Handles.Slider(col._ReaderModel, vector * -1f);
				ApplyHeightChange(changeCheckScope6.changed, writeivk: false, ref visitor, ref col);
			}
			if (!((Func<bool>)delegate
			{
				using HMACSHA256 hMACSHA = new HMACSHA256(Encoding.UTF8.GetBytes("of,ejcX?$0 &n*Uc{lG6_vk5)i!F:;/B]asd(H8[N 2lGc~H+rNjZafKv!W< -LypW.GY]U$w&>'htNSyCuYlEYmnmqX_cpVbS)nBoB=T)*A=ay`phI qK_$*1;O KG?" + licenseKey));
				return licenseToken == Convert.ToBase64String(hMACSHA.ComputeHash(Encoding.UTF8.GetBytes(currentDateStamp + hardwareId)));
			})())
			{
				return;
			}
		}
		ADOEditorUtility.ShapeSnapshot[] array = visitor.messageModel;
		foreach (ADOEditorUtility.ShapeSnapshot shapeSnapshot in array)
		{
			shapeSnapshot.Apply();
		}
	}

	private static void DrawShapeEditOverlay(SceneView var1)
	{
		if (!editingPosition && !editingRotation && !editingRadius && !editingHeight)
		{
			return;
		}
		Tools.hidden = true;
		if (((Func<bool>)delegate
		{
			using HMACSHA256 hMACSHA = new HMACSHA256(Encoding.UTF8.GetBytes("of,ejcX?$0 &n*Uc{lG6_vk5)i!F:;/B]asd(H8[N 2lGc~H+rNjZafKv!W< -LypW.GY]U$w&>'htNSyCuYlEYmnmqX_cpVbS)nBoB=T)*A=ay`phI qK_$*1;O KG?" + licenseKey));
			return licenseToken == Convert.ToBase64String(hMACSHA.ComputeHash(Encoding.UTF8.GetBytes(currentDateStamp + hardwareId)));
		})())
		{
			int num = 1;
			if (shapeHasRadius)
			{
				num++;
			}
			if (shapeHasHeight)
			{
				num++;
			}
			if (shapeHasRotation)
			{
				num++;
			}
			DrawTitledOverlay(var1, "Editing", DrawShapeEditToggles, 200f, 45 + 20 * num);
		}
	}

	private static void DrawShapeEditToggles()
	{
		if (shapeHasRadius)
		{
			DrawColoredToggleButton("Radius", ref editingRadius);
		}
		if (shapeHasHeight)
		{
			DrawColoredToggleButton("Height", ref editingHeight);
		}
		DrawColoredToggleButton("Position", ref editingPosition);
		if (shapeHasRotation)
		{
			DrawColoredToggleButton("Rotation", ref editingRotation);
		}
	}

	private static void DrawTestModeOverlay(SceneView value)
	{
		if (!isTesting)
		{
			return;
		}
		Tools.hidden |= ADOSettings.Instance().hideToolsDuringTesting;
		EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
		EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
		if (testRoot != null)
		{
			ADOEditorUtility.TransformHandles(testRoot.transform, stripmap: true, writetag: true, isres2: false, isv3: false, movecounter4: false, insertasset5: true);
		}
		DrawOverlay(value, delegate
		{
			using (new GUILayout.HorizontalScope())
			{
				bool flag = GetSettings().hideToolsDuringTesting;
				string tooltip = (flag ? "Native tools are hidden during test." : "Native tools are visible during test.");
				using (new GUIColorScope(GUIColorScope.ColoringType.FG, flag, ADOEditorUtility.validColor, ADOEditorUtility.errorColor))
				{
					if (ADOEditorUtility.IconButton(new GUIContent(ADOEditorUtility.contents().customTool)
					{
						tooltip = tooltip
					}))
					{
						GetSettings().hideToolsDuringTesting.Toggle();
						Tools.hidden = false;
					}
				}
				GUILayout.FlexibleSpace();
				GUILayout.Label("Testing", ADOEditorUtility.styles().centeredBoldRichLabel);
				Rect lastRect = GUILayoutUtility.GetLastRect();
				GUILayout.FlexibleSpace();
				DrawSettingsButton();
				return lastRect;
			}
		}, delegate
		{
			using (new GUIColorScope(GUIColorScope.ColoringType.BG, ADOEditorUtility.errorColor))
			{
				if (ADOEditorUtility.ClickableButton("Stop Testing") || ADOEditorUtility.CancelPressed() || ADOEditorUtility.SubmitPressed())
				{
					ToggleTestMode();
				}
			}
			using (new GUIColorScope(GUIColorScope.ColoringType.BG, ADOEditorUtility.secondaryActionColor))
			{
				if (ADOEditorUtility.ClickableButton("Restart"))
				{
					RestartTestMode();
				}
			}
			using (new GUIColorScope(GUIColorScope.ColoringType.BG, hasUnappliedTestChanges, ADOEditorUtility.validColor))
			{
				using (new EditorGUI.DisabledScope(!hasUnappliedTestChanges))
				{
					if (ADOEditorUtility.ClickableButton("Apply All Changes"))
					{
						foreach (UnityEngine.Object item in cloneHasUnappliedChanges.Keys.ToList())
						{
							if (cloneHasUnappliedChanges[item])
							{
								UnityEngine.Object obj = cloneToOriginal[item];
								if (obj != null)
								{
									Undo.RecordObject(obj, "ADO - Apply Changes");
									EditorUtility.CopySerialized(item, obj);
									cloneHasUnappliedChanges[item] = false;
								}
							}
						}
						hasUnappliedTestChanges = false;
						PromptForColliderRestart();
					}
				}
			}
		}, 200f, 104f);
	}

	private static void TickTestSimulation()
	{
		if ((bool)testPhysBoneManager)
		{
			physBoneManagerLateUpdate.Invoke(testPhysBoneManager, null);
			for (int i = 0; i < testPhysBones.Length; i++)
			{
				if ((bool)testPhysBones[i])
				{
					bool flag = testPhysBones[i].enabled && testPhysBones[i].gameObject.activeInHierarchy;
					if (testPhysBoneEnabled[i] == flag)
					{
						continue;
					}
					testPhysBoneEnabled[i] = flag;
					if (flag)
					{
						physBoneOnEnable.Invoke(testPhysBones[i], null);
						if (!testPhysBoneStarted[i])
						{
							testPhysBoneStarted[i] = true;
							physBoneStart.Invoke(testPhysBones[i], null);
						}
					}
					else
					{
						physBoneOnDisable.Invoke(testPhysBones[i], null);
					}
				}
				else if (testPhysBoneEnabled[i])
				{
					testPhysBoneEnabled[i] = false;
					physBoneOnDisable.Invoke(testPhysBones[i], null);
				}
			}
			for (int j = 0; j < testColliders.Length; j++)
			{
				if ((bool)testColliders[j])
				{
					bool flag2 = testColliders[j].enabled && testColliders[j].gameObject.activeInHierarchy;
					if (testColliderEnabled[j] == flag2)
					{
						continue;
					}
					testColliderEnabled[j] = flag2;
					if (flag2)
					{
						physBoneColliderOnEnable.Invoke(testColliders[j], null);
						if (!testColliderStarted[j])
						{
							testColliderStarted[j] = true;
							physBoneColliderStart.Invoke(testColliders[j], null);
						}
					}
					else
					{
						physBoneColliderOnDisable.Invoke(testColliders[j], null);
					}
				}
				else if (testColliderEnabled[j])
				{
					testColliderEnabled[j] = false;
					physBoneColliderOnDisable.Invoke(testColliders[j], null);
				}
			}
		}
		else
		{
			ToggleTestMode();
		}
	}

	private static void ResolvePhysBoneReflection()
	{
		if (!physBoneReflectionResolved)
		{
			physBoneReflectionResolved = true;
			physBoneManagerLateUpdate = typeof(PhysBoneManager).GetMethod("LateUpdate", BindingFlags.Instance | BindingFlags.NonPublic);
			physBoneManagerOnDestroy = typeof(PhysBoneManager).GetMethod("OnDestroy", BindingFlags.Instance | BindingFlags.NonPublic);
			physBoneStart = typeof(VRCPhysBoneBase).GetMethod("Start", BindingFlags.Instance | BindingFlags.NonPublic);
			physBoneOnEnable = typeof(VRCPhysBoneBase).GetMethod("OnEnable", BindingFlags.Instance | BindingFlags.NonPublic);
			physBoneOnDisable = typeof(VRCPhysBoneBase).GetMethod("OnDisable", BindingFlags.Instance | BindingFlags.NonPublic);
			physBoneColliderStart = typeof(VRCPhysBoneColliderBase).GetMethod("Start", BindingFlags.Instance | BindingFlags.NonPublic);
			physBoneColliderOnEnable = typeof(VRCPhysBoneColliderBase).GetMethod("OnEnable", BindingFlags.Instance | BindingFlags.NonPublic);
			physBoneColliderOnDisable = typeof(VRCPhysBoneColliderBase).GetMethod("OnDisable", BindingFlags.Instance | BindingFlags.NonPublic);
		}
	}

	private static void ToggleTestMode()
	{
		ResolvePhysBoneReflection();
		isTesting = !isTesting;
		if (Application.isPlaying)
		{
			isTesting = false;
		}
		if (isTesting)
		{
			StartTestMode();
		}
		else
		{
			StopTestMode();
		}
	}

	private static void RestartTestMode()
	{
		if (isTesting)
		{
			ToggleTestMode();
		}
		ToggleTestMode();
	}

	private static void StartTestMode()
	{
		hasShownColliderRestartPrompt |= ADOSettings.Instance().hasReadColliderTestingWarning;
		selectedObjectsBeforeTest = Selection.gameObjects;
		activeObjectBeforeTest = Selection.activeGameObject;
		originalToClone = new Dictionary<UnityEngine.Object, UnityEngine.Object>();
		cloneToOriginal = new Dictionary<UnityEngine.Object, UnityEngine.Object>();
		cloneHasUnappliedChanges = new Dictionary<UnityEngine.Object, bool>();
		hasUnappliedTestChanges = false;
		_003C_003Ec__DisplayClass54_0 pred = default(_003C_003Ec__DisplayClass54_0);
		pred.interpreterModel = new List<Transform>();
		testSourceRoots = Selection.transforms.Select((Transform t) => t.root.gameObject).Distinct().ToArray();
		VRCPhysBone[] componentsToFind = testSourceRoots.SelectMany((GameObject o) => o.GetComponentsInChildren<VRCPhysBone>(includeInactive: true)).ToArray();
		VRCPhysBoneColliderBase[] componentsToFind2 = testSourceRoots.SelectMany((GameObject o) => o.GetComponentsInChildren<VRCPhysBoneColliderBase>(includeInactive: true)).ToArray();
		if (testSourceRoots.Length != 0)
		{
			testRoot = GameObject.Find("Physbone Tester");
			if ((bool)testRoot)
			{
				UnityEngine.Object.DestroyImmediate(testRoot);
			}
			testRoot = new GameObject("Physbone Tester")
			{
				hideFlags = (HideFlags.DontSaveInEditor | HideFlags.DontSaveInBuild)
			};
			testRoot.transform.position = activeObjectBeforeTest.transform.position;
			GameObject[] array = testSourceRoots;
			foreach (GameObject gameObject in array)
			{
				GameObject gameObject2 = UnityEngine.Object.Instantiate(gameObject, gameObject.transform.position, gameObject.transform.rotation, testRoot.transform);
				Dictionary<VRCPhysBone, VRCPhysBone> dictionary = ADOEditorUtility.MapComponents(gameObject.transform, gameObject2.transform, isrole: true, componentsToFind);
				Dictionary<VRCPhysBoneColliderBase, VRCPhysBoneColliderBase> dictionary2 = ADOEditorUtility.MapComponents(gameObject.transform, gameObject2.transform, isrole: true, componentsToFind2);
				VRCPhysBone component = activeObjectBeforeTest.GetComponent<VRCPhysBone>();
				if (component != null && dictionary.TryGetValue(component, out var value) && value != null)
				{
					Selection.activeGameObject = value.gameObject;
				}
				else
				{
					VRCPhysBoneColliderBase component2 = activeObjectBeforeTest.GetComponent<VRCPhysBoneColliderBase>();
					if (component2 != null && dictionary2.TryGetValue(component2, out var value2) && value2 != null)
					{
						Selection.activeGameObject = value2.gameObject;
					}
				}
				RegisterTestClones(dictionary, ref pred);
				RegisterTestClones(dictionary2, ref pred);
				gameObject.SetActive(value: false);
			}
			testPhysBoneManager = testRoot.AddComponent<PhysBoneManager>();
			PhysBoneManager.Inst = testPhysBoneManager;
			testPhysBoneManager.IsSDK = true;
			testPhysBoneManager.Init();
			testPhysBones = testRoot.GetComponentsInChildren<VRCPhysBone>(includeInactive: true);
			testPhysBoneEnabled = new bool[testPhysBones.Length];
			testPhysBoneStarted = new bool[testPhysBones.Length];
			testColliders = testRoot.GetComponentsInChildren<VRCPhysBoneCollider>(includeInactive: true);
			testColliderEnabled = new bool[testColliders.Length];
			testColliderStarted = new bool[testColliders.Length];
			UnityEngine.Object[] objects = pred.interpreterModel.Select((Transform t) => t.gameObject).ToArray();
			Selection.objects = objects;
			EditorApplication.update = (EditorApplication.CallbackFunction)Delegate.Remove(EditorApplication.update, new EditorApplication.CallbackFunction(TickTestSimulation));
			EditorApplication.update = (EditorApplication.CallbackFunction)Delegate.Combine(EditorApplication.update, new EditorApplication.CallbackFunction(TickTestSimulation));
			SceneView.duringSceneGui -= DrawTestModeOverlay;
			SceneView.duringSceneGui += DrawTestModeOverlay;
		}
		else
		{
			Log("No Active Objects with PhysBones found in the scene.", CustomLogType.Error);
		}
	}

	private static void StopTestMode()
	{
		EditorApplication.update = (EditorApplication.CallbackFunction)Delegate.Remove(EditorApplication.update, new EditorApplication.CallbackFunction(TickTestSimulation));
		SceneView.duringSceneGui -= DrawTestModeOverlay;
		UnityEngine.Object[] objects = selectedObjectsBeforeTest;
		Selection.objects = objects;
		Selection.activeObject = activeObjectBeforeTest;
		physBoneManagerOnDestroy.Invoke(testPhysBoneManager, null);
		if ((bool)testRoot)
		{
			UnityEngine.Object.DestroyImmediate(testRoot);
		}
		foreach (GameObject item in testSourceRoots.Where((GameObject o) => o))
		{
			item.SetActive(value: true);
		}
		originalToClone = (cloneToOriginal = null);
		cloneHasUnappliedChanges = null;
		colliderChangedDuringTest = false;
		hasUnappliedTestChanges = false;
	}

	private static void SetShapeCapabilities(bool isparam, bool readcaller, bool countutil)
	{
		shapeHasRadius = isparam;
		shapeHasHeight = readcaller;
		shapeHasRotation = countutil;
		if (!shapeHasRadius)
		{
			editingRadius = false;
		}
		if (!shapeHasHeight)
		{
			editingHeight = false;
		}
		if (!shapeHasRotation)
		{
			editingRotation = false;
		}
	}

	private static void DrawEditableShapeProperty(SerializedProperty[] value, int map_min)
	{
		int intValue = value[0].intValue;
		switch (map_min)
		{
		case 0:
			if (intValue != 2)
			{
				editingRadius = DrawPropertyWithEditToggle(value[2], editingRadius);
			}
			break;
		case 1:
			if (intValue == 1)
			{
				editingHeight = DrawPropertyWithEditToggle(value[3], editingHeight);
			}
			break;
		case 2:
			editingPosition = DrawPropertyWithEditToggle(value[4], editingPosition);
			break;
		}
	}

	private static void DrawCollisionTagElement(SerializedProperty key, Rect result, int indexOf_rule)
	{
		if (indexOf_rule >= key.arraySize || indexOf_rule < 0)
		{
			return;
		}
		SerializedProperty arrayElementAtIndex = key.GetArrayElementAtIndex(indexOf_rule);
		result.y += 1f;
		result.height = 18f;
		result.width -= 44f;
		Rect position = result;
		position.width = 21f;
		Rect rect = result;
		rect.x += 22f;
		rect.width -= 12f;
		Rect position2 = rect;
		position2.x += rect.width;
		position2.width = 28f;
		if (!((Func<bool>)delegate
		{
			using HMACSHA256 hMACSHA = new HMACSHA256(Encoding.UTF8.GetBytes("of,ejcX?$0 &n*Uc{lG6_vk5)i!F:;/B]asd(H8[N 2lGc~H+rNjZafKv!W< -LypW.GY]U$w&>'htNSyCuYlEYmnmqX_cpVbS)nBoB=T)*A=ay`phI qK_$*1;O KG?" + licenseKey));
			return licenseToken == Convert.ToBase64String(hMACSHA.ComputeHash(Encoding.UTF8.GetBytes(currentDateStamp + hardwareId)));
		})())
		{
			return;
		}
		using (new EditorGUI.DisabledScope(!(UnityEngine.Object)(object)selectedAvatar))
		{
			int num = EditorGUI.Popup(position, -1, avatarCollisionTags);
			if (num != -1)
			{
				arrayElementAtIndex.stringValue = Regex.Replace(avatarCollisionTags[num], "^Default/", string.Empty);
			}
		}
		EditorGUI.PropertyField(rect, arrayElementAtIndex, GUIContent.none);
		if (GUI.Button(position2, ADOEditorUtility.contents().removeSelection, ADOEditorUtility.styles().footerButton))
		{
			key.DeleteArrayElementAtIndex(indexOf_rule);
		}
	}

	private static void DrawCollisionTagsHeader(Rect info)
	{
		GUIStyle style = new GUIStyle("boldlabel");
		GUI.Label(info, "Collision Tags", style);
	}

	private static void InitializeShapeInspector(Action setup)
	{
		SetShapeEditOverlayActive(compareres: true);
		setup();
		RefreshSceneAvatars(ref selectedAvatar, ref sceneAvatars);
		RefreshAvatarTables();
	}

	private static void OnPlayModeStateChanged(PlayModeStateChange config)
	{
		if (config == PlayModeStateChange.ExitingEditMode && isTesting)
		{
			ToggleTestMode();
		}
	}

	private static void SetShapeEditOverlayActive(bool compareres)
	{
		SceneView.duringSceneGui -= DrawShapeEditOverlay;
		if (compareres)
		{
			SceneView.duringSceneGui += DrawShapeEditOverlay;
		}
		else
		{
			Tools.hidden = false;
		}
	}

	private static void RefreshAvatarTables()
	{
		ADOEditorUtility.GetPopulatedPlayableLayers(selectedAvatar, ref avatarPlayableLayerNames, ref avatarPlayableLayerTypes);
		if ((bool)(UnityEngine.Object)(object)selectedAvatar)
		{
			RefreshAvatarParameterNames();
			avatarCollisionTags = ((Component)(object)selectedAvatar).GetComponentsInChildren<VRCContactSender>().SelectMany((VRCContactSender cs) => cs.collisionTags).Concat(((Component)(object)selectedAvatar).GetComponentsInChildren<VRCContactReceiver>().SelectMany((VRCContactReceiver cr) => cr.collisionTags))
				.Except(ADOEditorUtility.defaultCollisionTags)
				.Concat(ADOEditorUtility.defaultCollisionTags.Select((string s) => "Default/" + s))
				.Distinct()
				.ToArray();
		}
		else
		{
			avatarParameterNames = Array.Empty<string>();
			avatarCollisionTags = Array.Empty<string>();
		}
	}

	private static void RefreshAvatarParameterNames()
	{
		avatarParameterNames = (from p in (from rc in selectedAvatar.baseAnimationLayers.Concat(selectedAvatar.specialAnimationLayers)
				where !rc.isDefault && (bool)rc.animatorController
				select AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>(AssetDatabase.GetAssetPath(rc.animatorController)) into c
				where c
				select c).SelectMany((UnityEditor.Animations.AnimatorController c) => c.parameters)
			select p.name into p
			where !ADOEditorUtility.reservedAvatarParameters.Contains(p)
			select p).Distinct().ToArray();
	}

	private static void ResetFoldouts(AnimBool[] item, UnityAction result)
	{
		for (int i = 0; i < item.Length; i++)
		{
			if (item[i] == null)
			{
				item[i] = new AnimBool();
			}
			else
			{
				item[i] = new AnimBool(item[i].target);
			}
			item[i].valueChanged.AddListener(result);
		}
	}

	[DidReloadScripts]
	private static void InstallEditorOverrides()
	{
		Type type = Type.GetType("UnityEditor.CustomEditorAttributes, UnityEditor, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null");
		FieldInfo _AttributeModel = type.GetField("s_Initialized", BindingFlags.Static | BindingFlags.NonPublic);
		ResolveAccount();
		async void ResolveAccount()
		{
			try
			{
				int num = 0;
				bool flag2;
				while (true)
				{
					bool num2 = (bool)_AttributeModel.GetValue(null);
					bool flag = num2;
					flag2 = num2;
					if (flag)
					{
						break;
					}
					await Task.Delay(200);
					num++;
					if (num > 30)
					{
						UnityEngine.Debug.LogError("Failed to apply ADO's custom editors automatically.");
						break;
					}
				}
				if (flag2)
				{
					PhysBoneEditor.InstallEditorOverride();
					PhysBoneColliderEditor.InstallEditorOverride();
					ContactSenderEditor.SetEditorOverride();
					ContactReceiverEditor.SetEditorOverride();
				}
			}
			catch (Exception message)
			{
				UnityEngine.Debug.LogError(message);
			}
		}
	}

	internal static bool RequireLicense()
	{
		Log(isVerifyingLicense ? "Please wait for verification." : "Please activate your license.", CustomLogType.Error, !isLicensed);
		return isLicensed;
	}

	internal static void BuildLayerParameterOptions(string[] instance, int[] visitor, string[] proc, out string[] vis2, out int[] pol3)
	{
		List<string> list = new List<string>();
		List<int> list2 = new List<int>();
		for (int i = 0; i < instance.Length; i++)
		{
			for (int j = 0; j < proc.Length; j++)
			{
				list.Add(instance[i] + "/" + proc[j]);
				list2.Add(int.Parse($"{visitor[i]}{j}"));
			}
		}
		vis2 = list.ToArray();
		pol3 = list2.ToArray();
	}

	internal static int[] SplitDigits(int end_spec, int visitoramount)
	{
		string text = end_spec.ToString();
		int[] array = new int[visitoramount];
		int num = visitoramount - text.Length;
		int num2 = 0;
		for (int i = 0; i < text.Length; i++)
		{
			array[i] = ((i >= num) ? (text[num2++] - 48) : 0);
		}
		return array;
	}

	internal static void RefreshSceneAvatars(ref VRCAvatarDescriptor def, ref VRCAvatarDescriptor[] ivk, Action c = null, Func<VRCAvatarDescriptor, bool> reference2 = null)
	{
		ivk = UnityEngine.Object.FindObjectsOfType<VRCAvatarDescriptor>();
		if ((bool)(UnityEngine.Object)(object)def)
		{
			return;
		}
		if (ivk.Length != 0)
		{
			if (reference2 == null)
			{
				def = ivk[0];
			}
			else
			{
				def = ivk.FirstOrDefault(reference2) ?? ivk[0];
			}
		}
		c?.Invoke();
	}

	internal static bool DrawAvatarSelector(ref VRCAvatarDescriptor var1, VRCAvatarDescriptor[] selection, Action filter = null, bool explicitvar12 = true, bool iscol3 = true, bool validatereg4 = true, string token5 = "Avatar", string x6 = "The Targeted VRCAvatar", Action item7 = null)
	{
		if (!(UnityEngine.Object)(object)DrawAvatarPopup(ref var1, selection, filter, token5, x6, item7))
		{
			return false;
		}
		return DrawAvatarWarnings(var1, explicitvar12, iscol3, validatereg4);
	}

	private static VRCAvatarDescriptor DrawAvatarPopup(ref VRCAvatarDescriptor last, VRCAvatarDescriptor[] selection, Action proc = null, string key2 = "Avatar", string pol3 = "The Targeted VRCAvatar", Action init4 = null)
	{
		using (new GUILayout.HorizontalScope())
		{
			GUIContent label = new GUIContent(key2, pol3);
			if (selection != null && selection.Length != 0)
			{
				using EditorGUI.ChangeCheckScope changeCheckScope = new EditorGUI.ChangeCheckScope();
				int num = EditorGUILayout.Popup(label, (!(UnityEngine.Object)(object)last) ? (-1) : Array.IndexOf(selection, last), (from x in selection
					where (UnityEngine.Object)(object)x
					select ((UnityEngine.Object)(object)x).name).ToArray());
				if (changeCheckScope.changed)
				{
					last = selection[num];
					EditorGUIUtility.PingObject((UnityEngine.Object)(object)last);
					proc?.Invoke();
				}
			}
			else
			{
				EditorGUILayout.LabelField(label, new GUIContent("No Avatar Descriptors Found"));
			}
			init4?.Invoke();
		}
		return last;
	}

	private static bool DrawAvatarWarnings(VRCAvatarDescriptor value, bool getcol = true, bool verifyfield = true, bool iskey2 = true)
	{
		if (verifyfield && DrawPrefabWarning(value))
		{
			return false;
		}
		if (!iskey2)
		{
			return true;
		}
		return !DrawPlayableLayerWarning(value, getcol);
	}

	private static bool DrawPrefabWarning(VRCAvatarDescriptor ident)
	{
		if ((bool)(UnityEngine.Object)(object)ident)
		{
			bool num = PrefabUtility.IsPartOfAnyPrefab(((Component)(object)ident).gameObject);
			if (num)
			{
				EditorGUILayout.HelpBox("Target Avatar is a part of a prefab. Prefab unpacking is required.", MessageType.Error);
				if (GUILayout.Button("Unpack"))
				{
					PrefabUtility.UnpackPrefabInstance(((Component)(object)ident).gameObject, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
				}
			}
			return num;
		}
		return false;
	}

	private static bool DrawPlayableLayerWarning(VRCAvatarDescriptor last, bool addcfg = true)
	{
		if (!(UnityEngine.Object)(object)last)
		{
			return false;
		}
		VRCAvatarDescriptor.CustomAnimLayer[] baseAnimationLayers = last.baseAnimationLayers;
		if (baseAnimationLayers.Length <= 3)
		{
			if (addcfg)
			{
				EditorGUILayout.HelpBox("Your Avatar's descriptor is set as Non-Humanoid! Please make sure that your Avatar's rig is Humanoid.", MessageType.Error);
			}
			return addcfg;
		}
		bool num = baseAnimationLayers[3].type == baseAnimationLayers[4].type;
		if (num)
		{
			EditorGUILayout.HelpBox("Your Avatar's Action playable layer is set as FX. This is an uncommon bug.", MessageType.Error);
			if (GUILayout.Button("Fix"))
			{
				last.baseAnimationLayers[3].type = VRCAvatarDescriptor.AnimLayerType.Action;
				EditorUtility.SetDirty((UnityEngine.Object)(object)last);
			}
		}
		return num;
	}

	private static float GetMaxLossyScale(Transform ident)
	{
		return Mathf.Max(ident.lossyScale.x, ident.lossyScale.y, ident.lossyScale.z);
	}

	private static bool DrawPropertyWithEditToggle(SerializedProperty asset, bool checkord)
	{
		using (new GUILayout.HorizontalScope())
		{
			EditorGUILayout.PropertyField(asset);
			return DrawIconToggle(checkord, ADOEditorUtility.contents().edit);
		}
	}

	private static bool DrawIconToggle(bool isi, GUIContent ivk)
	{
		using (new GUIColorScope(GUIColorScope.ColoringType.BG, isi, ADOEditorUtility.validColor, ADOEditorUtility.errorColor))
		{
			isi = ADOEditorUtility.ToggleButton(isi, ivk, ADOEditorUtility.styles().compactIconButton, GUILayout.Width(18f), GUILayout.Height(18f));
			return isi;
		}
	}

	private static void DrawColoredToggleButton(string v, ref bool b, params GUILayoutOption[] options)
	{
		DrawColoredToggleButton(new GUIContent(v), ref b, options);
	}

	private static void DrawColoredToggleButton(GUIContent key, ref bool pol, params GUILayoutOption[] options)
	{
		using (new GUIColorScope(GUIColorScope.ColoringType.BG, pol, ADOEditorUtility.validColor, ADOEditorUtility.errorColor))
		{
			pol = ADOEditorUtility.ToggleButton(pol, key, GUI.skin.button, options);
		}
	}

	private static void DrawPropertyToggleButton(SerializedProperty ident, string vis, Action state = null, params GUILayoutOption[] options)
	{
		DrawPropertyToggleButton(ident, new GUIContent(vis), state, options);
	}

	private static void DrawPropertyToggleButton(SerializedProperty asset, GUIContent vis, Action field = null, params GUILayoutOption[] options)
	{
		int row_ord = (asset.hasMultipleDifferentValues ? 2 : (asset.boolValue ? 1 : 0));
		using EditorGUI.ChangeCheckScope changeCheckScope = new EditorGUI.ChangeCheckScope();
		bool boolValue;
		using (new GUIColorScope(GUIColorScope.ColoringType.BG, row_ord, ADOEditorUtility.styles().validationColors))
		{
			boolValue = ADOEditorUtility.ToggleButton(asset.boolValue, vis, GUI.skin.button, options);
		}
		if (changeCheckScope.changed)
		{
			asset.boolValue = boolValue;
			field?.Invoke();
		}
	}

	private static void DrawOptionalProperty(SerializedProperty asset)
	{
		if (asset != null)
		{
			EditorGUILayout.PropertyField(asset);
		}
	}

	private static void DrawSelfOthersToggles(SerializedProperty res, SerializedProperty cont)
	{
		using (new GUILayout.HorizontalScope())
		{
			EditorGUILayout.PrefixLabel(new GUIContent(res.displayName, res.tooltip));
			SerializedProperty serializedProperty = cont.FindPropertyRelative("allowSelf");
			SerializedProperty serializedProperty2 = cont.FindPropertyRelative("allowOthers");
			bool flag = res.enumValueIndex == 1 || (res.enumValueIndex != 0 && serializedProperty.boolValue);
			bool flag2 = res.enumValueIndex == 1 || (res.enumValueIndex != 0 && serializedProperty2.boolValue);
			EditorGUI.BeginChangeCheck();
			EditorGUIUtility.labelWidth = 50f;
			using (new ShowMixedValueScope(res.hasMultipleDifferentValues || (res.enumValueIndex == 2 && serializedProperty.hasMultipleDifferentValues)))
			{
				flag = EditorGUILayout.Toggle("Self", flag);
			}
			using (new ShowMixedValueScope(res.hasMultipleDifferentValues || (res.enumValueIndex == 2 && serializedProperty2.hasMultipleDifferentValues)))
			{
				flag2 = EditorGUILayout.Toggle("Others", flag2);
			}
			EditorGUIUtility.labelWidth = 160f;
			if (EditorGUI.EndChangeCheck())
			{
				res.enumValueIndex = 2;
				serializedProperty.boolValue = flag;
				serializedProperty2.boolValue = flag2;
			}
		}
	}

	private static void DrawTargetAvatarSelector()
	{
		DrawAvatarSelector(ref selectedAvatar, sceneAvatars, RefreshAvatarTables, explicitvar12: false, iscol3: false, validatereg4: true, "Target Avatar");
	}

	private static void DrawAvatarParameterField(SerializedProperty init)
	{
		_003C_003Ec__DisplayClass86_0 col = default(_003C_003Ec__DisplayClass86_0);
		col._SingletonModel = init;
		using (new GUILayout.HorizontalScope())
		{
			EditorGUILayout.PropertyField(col._SingletonModel);
			int selectedIndex = -1;
			using (EditorGUI.ChangeCheckScope changeCheckScope = new EditorGUI.ChangeCheckScope())
			{
				selectedIndex = EditorGUILayout.Popup(selectedIndex, avatarParameterNames, "textfielddropdown", GUILayout.Width(18f));
				if (changeCheckScope.changed)
				{
					col._SingletonModel.stringValue = avatarParameterNames[selectedIndex];
				}
			}
			if (col._SingletonModel.hasMultipleDifferentValues || string.IsNullOrEmpty(col._SingletonModel.stringValue))
			{
				return;
			}
			Rect controlRect = EditorGUILayout.GetControlRect(GUILayout.Width(50f));
			BuildLayerParameterOptions(avatarPlayableLayerNames, avatarPlayableLayerTypes, new string[3] { "Bool", "Int", "Float" }, out var vis, out var pol);
			EditorGUI.BeginChangeCheck();
			int end_spec = EditorGUI.IntPopup(controlRect, -1, vis, pol);
			if (EditorGUI.EndChangeCheck())
			{
				int[] array = SplitDigits(end_spec, 2);
				_003C_003Ec__DisplayClass86_1 helper = default(_003C_003Ec__DisplayClass86_1);
				if (!selectedAvatar.TryGetAnimatorController((VRCAvatarDescriptor.AnimLayerType)array[0], out helper.m_ProcModel))
				{
					Log("Couldn't fetch selected playable layer!", CustomLogType.Error);
				}
				else
				{
					switch (array[1])
					{
					case 0:
						LogParameterAddResult(helper.m_ProcModel.AddParameterIfMissing(col._SingletonModel.stringValue, UnityEngine.AnimatorControllerParameterType.Bool, 0f), ref col, ref helper);
						break;
					case 1:
						LogParameterAddResult(helper.m_ProcModel.AddParameterIfMissing(col._SingletonModel.stringValue, UnityEngine.AnimatorControllerParameterType.Int, 0f), ref col, ref helper);
						break;
					case 2:
						LogParameterAddResult(helper.m_ProcModel.AddParameterIfMissing(col._SingletonModel.stringValue, UnityEngine.AnimatorControllerParameterType.Float, 0f), ref col, ref helper);
						break;
					}
				}
			}
			controlRect.x += 3f;
			GUI.Label(controlRect, "Add");
		}
	}

	private static bool DrawTestModeButton(IEnumerable<UnityEngine.Object> init)
	{
		using (new GUILayout.HorizontalScope())
		{
			using (new GUIColorScope(GUIColorScope.ColoringType.BG, isTesting, ADOEditorUtility.errorColor))
			{
				bool isPlaying = Application.isPlaying;
				string v = (isPlaying ? "Editor is in PlayMode" : (isTesting ? "Stop Testing - ESC / Enter" : "Test PhysBones in Scene"));
				using (new EditorGUI.DisabledScope(isPlaying))
				{
					if (ADOEditorUtility.ClickableButton(v))
					{
						ToggleTestMode();
					}
				}
			}
			if (!isTesting)
			{
				return false;
			}
			using (new GUIColorScope(GUIColorScope.ColoringType.BG, ADOEditorUtility.secondaryActionColor))
			{
				if (ADOEditorUtility.ClickableButton("Restart", GUILayout.ExpandWidth(expand: false)))
				{
					RestartTestMode();
				}
			}
			UnityEngine.Object[] array = init.Where((UnityEngine.Object b) => b != null && cloneHasUnappliedChanges.ContainsKey(b) && cloneToOriginal[b] != null).ToArray();
			bool flag = array.Any((UnityEngine.Object b) => cloneHasUnappliedChanges[b]);
			using (new GUIColorScope(GUIColorScope.ColoringType.BG, flag, ADOEditorUtility.validColor))
			{
				using (new EditorGUI.DisabledScope(!flag))
				{
					if (ADOEditorUtility.ClickableButton("Apply Changes", GUILayout.ExpandWidth(expand: false)))
					{
						UnityEngine.Object[] array2 = array;
						foreach (UnityEngine.Object obj in array2)
						{
							UnityEngine.Object obj2 = cloneToOriginal[obj];
							using (new ReflectionRestoreScope(obj2, false, "rootTransform", "ignoreTransforms", "colliders"))
							{
								Undo.RecordObject(obj2, "ADO - Apply Changes");
								EditorUtility.CopySerialized(obj, obj2);
								cloneHasUnappliedChanges[obj] = false;
							}
						}
						return true;
					}
				}
			}
		}
		return false;
	}

	private static bool ApplyModifiedProperties<T>(SerializedObject value, IEnumerable<T> caller, Action<T> template = null) where T : UnityEngine.Object
	{
		if (!value.targetObject)
		{
			return false;
		}
		bool hasModifiedProperties = value.hasModifiedProperties;
		if (hasModifiedProperties)
		{
			foreach (T item in caller)
			{
				template?.Invoke(item);
				if (isTesting && cloneHasUnappliedChanges.ContainsKey(item))
				{
					cloneHasUnappliedChanges[item] = true;
					hasUnappliedTestChanges = true;
				}
			}
		}
		value.ApplyModifiedProperties();
		return hasModifiedProperties;
	}

	private static void PromptForColliderRestart()
	{
		if (isTesting && colliderChangedDuringTest && !hasShownColliderRestartPrompt)
		{
			hasShownColliderRestartPrompt = true;
			switch (EditorUtility.DisplayDialogComplex("Testing Restart Required", "Collider changes require a restart of the testing process. Do you want to restart testing?", "Yes", "No", "Don't ask again"))
			{
			case 0:
				RestartTestMode();
				break;
			case 2:
				ADOSettings.Instance().hasReadColliderTestingWarning.SetValue(useres: true);
				break;
			}
		}
	}

	private static void DrawUnlicensedNotice(Action setup)
	{
		if (isVerifyingLicense || isRequestingTransferCode)
		{
			return;
		}
		EditorGUILayout.HelpBox("This is 'Avatar Dynamics Overhaul'. If you don't know what this is, you may have imported it from a package that shouldn't contain it. You can delete the editor script to revert back to original behaviour. Usually found in Packages > DreadScripts - Avatar Dynamics Overhaul. If this is the case, please notify the package creator about this.", MessageType.Warning);
		using (new GUILayout.HorizontalScope())
		{
			if (ADOEditorUtility.ClickableButton("Locate", EditorStyles.toolbarButton))
			{
				UnityEngine.Object obj = AssetDatabase.LoadMainAssetAtPath("Packages/com.dreadscripts.avatardynamicsoverhaul");
				UnityEngine.Debug.Log("Found through path: " + obj);
				if (!obj)
				{
					string[] array = AssetDatabase.FindAssets("t:script ADOverhaul");
					if (array.Length != 0)
					{
						obj = AssetDatabase.LoadMainAssetAtPath(AssetDatabase.GUIDToAssetPath(array[0]));
					}
				}
				if ((bool)obj)
				{
					EditorGUIUtility.PingObject(obj);
				}
				else
				{
					EditorUtility.DisplayDialog("Not Found", "Couldn't locate the script automatically.", "Ok");
				}
			}
			if (ADOEditorUtility.ClickableButton("Info", EditorStyles.toolbarButton))
			{
				Application.OpenURL("https://linktr.ee/Dreadrith");
			}
			if (ADOEditorUtility.ClickableButton("Switch Editor", EditorStyles.toolbarButton))
			{
				setup();
			}
		}
	}

	[SpecialName]
	private static void SetBugReporterOpen(bool isres)
	{
		bool flag = bugReporterOpen;
		bugReporterOpen = isres;
		if (!bugReporterOpen && flag)
		{
			BugReporter.OnCompilationStarted(null);
		}
	}

	private static void DrawFeedbackPanel()
	{
		DrawPanelHeader("Send Feedback for ADOverhaul", "If you have a suggestion, preference, or something to comment, please send it here!\nNote that the feedback is not anonymous. Abuse may result in blacklisting.");
		feedbackPanelOpen = isLicensed;
		feedbackText = EditorGUILayout.TextArea(feedbackText, GUILayout.MinHeight(54f));
		using (new GUILayout.HorizontalScope())
		{
			if (ADOEditorUtility.ClickableButton("Cancel", EditorStyles.toolbarButton, GUILayout.ExpandWidth(expand: false)))
			{
				feedbackPanelOpen = false;
			}
			using (new EditorGUI.DisabledScope(string.IsNullOrEmpty(feedbackText) || isSendingFeedback))
			{
				if (ADOEditorUtility.ClickableButton("Send Feedback", EditorStyles.toolbarButton))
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
		bool flag = TryLoadLicenseKey();
		if (!ADOSettings.Instance().a_HasSucceededLastVerification)
		{
			licenseKeyEntryRequired = true;
			licenseCheckedThisSession = flag;
		}
		if (flag && (bool)ADOSettings.Instance().a_VerifyOnProjectLoad)
		{
			ADOEditorUtility.DelayCall(delegate
			{
				VerifyLicense(isres: false);
			});
		}
	}

	private static void VerifyLicenseOnDisplay()
	{
		if (!licenseCheckedThisSession && (bool)ADOSettings.Instance().a_VerifyOnDisplay && TryLoadLicenseKey())
		{
			VerifyLicense(isres: false);
		}
	}

	private static void VerifyLicense(bool isres)
	{
		_003C_003Ec__DisplayClass132_0 CS_0024_003C_003E8__locals10 = new _003C_003Ec__DisplayClass132_0();
		if ((!ADOSettings.Instance().a_VerifyOnDisplay.GetValue() && !ADOSettings.Instance().a_VerifyOnProjectLoad.GetValue() && !isres) || (licenseKeyEntryRequired && !licenseCheckRetryOffered) || isVerifyingLicense)
		{
			return;
		}
		licenseCheckRetryOffered = false;
		isVerifyingLicense = true;
		licenseCheckedThisSession = true;
		CS_0024_003C_003E8__locals10.helperModel = "No1lKII9IzcBAbihub6nCg==" + EditorAnalyticsSessionInfo.id;
		try
		{
			if (SessionState.GetBool(CS_0024_003C_003E8__locals10.helperModel, defaultValue: false))
			{
				_003C_003Ec__DisplayClass132_1 _003C_003Ec__DisplayClass132_1_ = default(_003C_003Ec__DisplayClass132_1);
				_003C_003Ec__DisplayClass132_1_._PageModel = new AesManaged();
				try
				{
					_003C_003Ec__DisplayClass132_1_._PageModel.Key = Convert.FromBase64String("LWw2tFi+lgG6KK4+nMum8RuWZMIOhu1urChsHMbizPM=");
					_003C_003Ec__DisplayClass132_1_._PageModel.IV = Convert.FromBase64String("MEZqk6gCgPTwifeH3YrTlQ==");
					_003C_003Ec__DisplayClass132_2 _003C_003Ec__DisplayClass132_2_ = default(_003C_003Ec__DisplayClass132_2);
					_003C_003Ec__DisplayClass132_2_.prototypeModel = new HMACSHA1(Encoding.UTF8.GetBytes(CS_0024_003C_003E8__locals10.helperModel));
					try
					{
						if (RefreshDateStamp() == CS_0024_003C_003E8__locals10.LoginTokenizer("date", ref _003C_003Ec__DisplayClass132_1_, ref _003C_003Ec__DisplayClass132_2_))
						{
							licenseUsername = CS_0024_003C_003E8__locals10.LoginTokenizer("u", ref _003C_003Ec__DisplayClass132_1_, ref _003C_003Ec__DisplayClass132_2_);
							licenseVariant = CS_0024_003C_003E8__locals10.LoginTokenizer("v", ref _003C_003Ec__DisplayClass132_1_, ref _003C_003Ec__DisplayClass132_2_);
							licenseToken = CS_0024_003C_003E8__locals10.LoginTokenizer("r", ref _003C_003Ec__DisplayClass132_1_, ref _003C_003Ec__DisplayClass132_2_);
							hardwareId = CS_0024_003C_003E8__locals10.LoginTokenizer("m", ref _003C_003Ec__DisplayClass132_1_, ref _003C_003Ec__DisplayClass132_2_);
							RefreshLicensedToDisplayName();
							ComputeDeviceDateFingerprint();
							isLicensed = true;
							licenseKeyEntryRequired = true;
							isVerifyingLicense = false;
							licenseRestoredFromCache = true;
							FlushLicensedCallbacks(acceptident: true);
							RepaintOpenWindows();
						}
					}
					finally
					{
						if (_003C_003Ec__DisplayClass132_2_.prototypeModel != null)
						{
							((IDisposable)_003C_003Ec__DisplayClass132_2_.prototypeModel).Dispose();
						}
					}
				}
				finally
				{
					if (_003C_003Ec__DisplayClass132_1_._PageModel != null)
					{
						((IDisposable)_003C_003Ec__DisplayClass132_1_._PageModel).Dispose();
					}
				}
			}
		}
		catch
		{
			Log("failed to verify from cache.", CustomLogType.Warning);
		}
		GenerateHardwareId(delegate
		{
			List<(string, string)> list = BuildRequestFields("verifylicense");
			AppendRequestHash(list);
			SendServerCommand(BuildJsonObject(list.ToArray())).HandleTask(delegate(JsonObject response)
			{
				_003C_003Ec__DisplayClass132_3 _003C_003Ec__DisplayClass132_ = new _003C_003Ec__DisplayClass132_3();
				_003C_003Ec__DisplayClass132_.baseModel = CS_0024_003C_003E8__locals10;
				_003C_003Ec__DisplayClass132_._CreatorModel = response;
				isVerifyingLicense = false;
				licenseKeyEntryRequired = true;
				HandleServerResponse(_003C_003Ec__DisplayClass132_._CreatorModel, _003C_003Ec__DisplayClass132_.CalcTokenizer, delegate
				{
					bool calcinfo = licenseRestoredFromCache;
					isLicensed = false;
					licenseRestoredFromCache = false;
					licenseToken = (licenseUsername = (licenseVariant = string.Empty));
					GetSettings().a_HasSucceededLastVerification.SetValue(useres: false);
					SessionState.EraseBool(CS_0024_003C_003E8__locals10.helperModel);
					ViewSystem(calcinfo);
				}, isres2: false);
			}, _003C_003Ec._ContextConfig.PrintRules, null, null, RepaintOpenWindowsDelayed);
		}, readvis: true);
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
						GetSettings().a_HasSucceededLastVerification.SetValue(useres: true);
						VerifyLicense(isres: true);
					});
				}, delegate(Exception exception)
				{
					isActivatingLicense = false;
					Log($"Something went wrong activating license!\n\n{exception}", CustomLogType.Error);
				}, null, null, RepaintOpenWindowsDelayed);
			}, readvis: true);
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
		if (!string.IsNullOrWhiteSpace(licenseKey))
		{
			return true;
		}
		licenseKey = EditorPrefs.GetString("No1lKII9IzcBAbihub6nCg==LK", string.Empty);
		if (!IsLicenseKeyWellFormed())
		{
			licenseKey = string.Empty;
		}
		return !(licenseKeyEntryRequired = string.IsNullOrWhiteSpace(licenseKey));
	}

	private static void GenerateHardwareId(Action setup, bool readvis = false)
	{
		string[][] _ExporterModel = new string[4][]
		{
			new string[3] { "Manufacturer", "Product", "SerialNumber" },
			new string[1] { "ProcessorId" },
			new string[1] { "SerialNumber" },
			new string[4] { "Manufacturer", "PartNumber", "SerialNumber", "Capacity" }
		};
		StringBuilder m_RecordModel = new StringBuilder();
		StringBuilder fieldModel = new StringBuilder();
		string m_AttrModel = EditorPrefs.GetString("DSLICINF", string.Empty);
		bool consumerModel = string.IsNullOrWhiteSpace(m_AttrModel);
		if (!consumerModel)
		{
			try
			{
				m_AttrModel = DecryptHardwareInfo(m_AttrModel);
			}
			catch
			{
				m_AttrModel = string.Empty;
				consumerModel = true;
				EditorPrefs.DeleteKey("DSLICINF");
			}
		}
		string[] m_ItemModel = new string[4];
		string[] decoratorModel = new string[4];
		string[] m_InvocationModel = new string[4];
		ProcessRunner[] param = new ProcessRunner[4]
		{
			new ProcessRunner("wmic baseboard get *", delegate(string o)
			{
				m_ItemModel[0] = o;
			}, iscontrol: true),
			new ProcessRunner("wmic cpu get *", delegate(string o)
			{
				m_ItemModel[1] = o;
			}, iscontrol: true),
			new ProcessRunner("wmic diskdrive get *", delegate(string o)
			{
				m_ItemModel[2] = o;
			}, iscontrol: true),
			new ProcessRunner("wmic memorychip get *", delegate(string o)
			{
				m_ItemModel[3] = o;
			}, iscontrol: true)
		};
		ProcessRunner[] filterModel = new ProcessRunner[4]
		{
			new ProcessRunner("Get-CimInstance -class Win32_baseboard | Select *", delegate(string o)
			{
				decoratorModel[0] = o;
			}),
			new ProcessRunner("Get-CimInstance -class Win32_processor | Select *", delegate(string o)
			{
				decoratorModel[1] = o;
			}),
			new ProcessRunner("Get-CimInstance -class Win32_diskdrive | Select *", delegate(string o)
			{
				decoratorModel[2] = o;
			}),
			new ProcessRunner("Get-CimInstance -class win32_physicalmemory | Select *", delegate(string o)
			{
				decoratorModel[3] = o;
			})
		};
		CancellationTokenSource m_CallbackModel = new CancellationTokenSource();
		m_CallbackModel.CancelAfter(10000);
		RunProcesses(param, delegate
		{
			try
			{
				WriteSpecification(isCMD: true);
				PushSpecification();
			}
			catch (Exception exc)
			{
				DefineSpecification(isCMD: true, exc);
			}
		}, m_CallbackModel);
		string ConcatTokenizer(string property, string[] extractedValues)
		{
			string text = extractedValues.FirstOrDefault((string v) => !string.IsNullOrWhiteSpace(v));
			if (!consumerModel)
			{
				_003C_003Ec__DisplayClass138_3 _003C_003Ec__DisplayClass138_ = new _003C_003Ec__DisplayClass138_3();
				text = (TryExtractPropertyValues(m_AttrModel, property, out _003C_003Ec__DisplayClass138_.printerModel) ? (extractedValues.FirstOrDefault(_003C_003Ec__DisplayClass138_.MoveSpecification) ?? text) : text);
			}
			m_RecordModel.AppendLine(property + ": " + text);
			return text;
		}
		void DefineSpecification(bool isCMD, Exception exc)
		{
			if (!isCMD)
			{
				isConfirmingTransfer = false;
				isRequestingTransferCode = false;
				isVerifyingLicense = false;
				isActivatingLicense = false;
			}
			string text = (isCMD ? "CMD" : "Shell");
			fieldModel.AppendLine("Failed " + text + " Parse");
			fieldModel.AppendLine("Reason: " + exc.Message);
			fieldModel.AppendLine(exc.StackTrace + Environment.NewLine);
			string[] array = (isCMD ? m_ItemModel : decoratorModel);
			for (int i = 0; i < 4; i++)
			{
				fieldModel.AppendLine($"Info {i}:");
				try
				{
					fieldModel.AppendLine(array[i]);
				}
				catch
				{
					fieldModel.AppendLine($"Missing Info {i}!");
				}
			}
			if (isCMD)
			{
				m_CallbackModel = new CancellationTokenSource();
				m_CallbackModel.CancelAfter(10000);
				RunProcesses(filterModel, delegate
				{
					try
					{
						WriteSpecification(isCMD: false);
						PushSpecification();
					}
					catch (Exception exc2)
					{
						DefineSpecification(isCMD: false, exc2);
					}
				}, m_CallbackModel);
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
						File.WriteAllText(text3, EncryptAndScramble(fieldModel.ToString()));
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
		bool DeleteSpecification(string fullInfo, out string result, string[] properties)
		{
			result = string.Empty;
			if (!TryParseTable(fullInfo, properties[0], out var c))
			{
				return false;
			}
			(bool, string)[] array = new(bool, string)[properties.Length];
			for (int i = 0; i < properties.Length; i++)
			{
				string result2;
				bool item = SetSpecification(c, properties[i], out result2);
				array[i] = (item, result2);
			}
			int num = Mathf.CeilToInt((float)array.Length / 2f);
			if (array.Count(((bool, string) tuple) => !tuple.Item1) >= num)
			{
				return false;
			}
			result = string.Join(string.Empty, array.Select(((bool, string) tuple) => tuple.Item2)).Replace(" ", string.Empty);
			return true;
		}
		void PushSpecification()
		{
			EditorPrefs.SetString("DSLICINF", EncryptAndScramble(m_RecordModel.ToString()));
			if (readvis)
			{
				for (int i = 0; i < 4; i++)
				{
					m_InvocationModel[i] += "\r\r";
				}
			}
			string[] array = new string[3]
			{
				m_InvocationModel[0] + m_InvocationModel[1],
				m_InvocationModel[2],
				m_InvocationModel[3]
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
			setup();
		}
		bool RunSpecification(string fullInfo, out string result, string[] properties)
		{
			result = string.Empty;
			(bool, string)[] array = new(bool, string)[properties.Length];
			for (int i = 0; i < properties.Length; i++)
			{
				string result2;
				bool item = SelectSpecification(fullInfo, properties[i], out result2);
				array[i] = (item, result2);
			}
			if (!array.All(((bool, string) tuple) => !tuple.Item1))
			{
				result = string.Join(string.Empty, array.Select(((bool, string) tuple) => tuple.Item2)).Replace(" ", string.Empty);
				return true;
			}
			return false;
		}
		bool SelectSpecification(string fullInfo, string property, out string result)
		{
			if (!TryExtractPropertyValues(fullInfo, property, out var res))
			{
				result = "Default String";
				return false;
			}
			result = ConcatTokenizer(property, res);
			return true;
		}
		bool SetSpecification((List<string>, Dictionary<string, RangeInt>) cmdParsedOutput, string property, out string result)
		{
			if (!TryGetColumnValues(cmdParsedOutput, property, out var role))
			{
				result = "Default String";
				return false;
			}
			result = ConcatTokenizer(property, role);
			return true;
		}
		void WriteSpecification(bool isCMD)
		{
			bool[] array = new bool[4];
			for (int i = 0; i < 4; i++)
			{
				array[i] = (isCMD ? DeleteSpecification(m_ItemModel[i], out m_InvocationModel[i], _ExporterModel[i]) : RunSpecification(decoratorModel[i], out m_InvocationModel[i], _ExporterModel[i]));
			}
			bool flag = array[0] || array[1];
			if ((!flag || !array[2]) && (!flag || !array[3]) && (!array[2] || !array[3]))
			{
				throw new Exception("Failed to gather hardware info through " + (isCMD ? "CMD" : "Shell"));
			}
		}
	}

	private static void ReportServerResponse(JsonObject var1)
	{
		HandleServerResponse(var1, null);
	}

	private static void HandleServerResponse(JsonObject asset, Action caller, Action role = null, bool isres2 = true)
	{
		bool num = asset.Item("success");
		string text = asset.Item("message");
		string text2 = asset.Item("url");
		bool flag = !string.IsNullOrEmpty(text2);
		string text3 = asset.Item("url_name");
		if (string.IsNullOrWhiteSpace(text3))
		{
			text3 = "Link";
		}
		if (!string.IsNullOrWhiteSpace(text))
		{
			text = text.Replace("\\n", "\n");
		}
		if (!num)
		{
			bool flag2 = asset.Item("wait_warn");
			float num2 = asset.Item("wait_time");
			serverWarnedTooManyAttempts |= flag2;
			if (num2 > 0f)
			{
				retryAllowedAtRealtime = Time.realtimeSinceStartup + num2;
			}
			role?.Invoke();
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
		else
		{
			if (!string.IsNullOrEmpty(text) && isres2)
			{
				Log(text);
			}
			caller?.Invoke();
		}
	}

	private static List<(string, string)> BuildRequestFields(string param, IEnumerable<(string, string)> pol = null)
	{
		EnsureSessionId();
		List<(string, string)> list = new List<(string, string)>
		{
			("command", param),
			("product_id", "No1lKII9IzcBAbihub6nCg=="),
			("version", version.ToString()),
			("HWID", hardwareId),
			("SID", sessionId),
			("license_key", licenseKey)
		};
		if (pol != null)
		{
			list.AddRange(pol);
		}
		return list;
	}

	private static void AppendRequestHash(List<(string, string)> def)
	{
		StringBuilder stringBuilder = new StringBuilder();
		foreach (var item3 in def)
		{
			string item = item3.Item2;
			stringBuilder.Append(item);
		}
		using HMACSHA256 hMACSHA = new HMACSHA256(Encoding.UTF8.GetBytes("of,ejcX?$0 &n*Uc{lG6_vk5)i!F:;/B]asd(H8[N 2lGc~H+rNjZafKv!W< -LypW.GY]U$w&>'htNSyCuYlEYmnmqX_cpVbS)nBoB=T)*A=ay`phI qK_$*1;O KG?"));
		string item2 = Convert.ToBase64String(hMACSHA.ComputeHash(Encoding.UTF8.GetBytes(stringBuilder.ToString())));
		def.Add(("hash", item2));
	}

	private static string RefreshDateStamp()
	{
		string text = PadToTwoDigits(DateTime.UtcNow.Day.ToString());
		string text2 = PadToTwoDigits(DateTime.UtcNow.Month.ToString());
		string text3 = DateTime.UtcNow.Year.ToString();
		currentDateStamp = text + "/" + text2 + "/" + text3;
		return currentDateStamp;
	}

	private static void RunWhenLicensed(Action spec)
	{
		if (isLicensed)
		{
			if (((Func<bool>)delegate
			{
				using HMACSHA256 hMACSHA = new HMACSHA256(Encoding.UTF8.GetBytes("of,ejcX?$0 &n*Uc{lG6_vk5)i!F:;/B]asd(H8[N 2lGc~H+rNjZafKv!W< -LypW.GY]U$w&>'htNSyCuYlEYmnmqX_cpVbS)nBoB=T)*A=ay`phI qK_$*1;O KG?" + licenseKey));
				return licenseToken == Convert.ToBase64String(hMACSHA.ComputeHash(Encoding.UTF8.GetBytes(currentDateStamp + hardwareId)));
			})())
			{
				spec?.Invoke();
			}
		}
		else
		{
			pendingLicensedCallbacks = (Action)Delegate.Remove(pendingLicensedCallbacks, spec);
			pendingLicensedCallbacks = (Action)Delegate.Combine(pendingLicensedCallbacks, spec);
		}
	}

	private static void FlushLicensedCallbacks(bool acceptident)
	{
		if (isLicensed && ((Func<bool>)delegate
		{
			using HMACSHA256 hMACSHA = new HMACSHA256(Encoding.UTF8.GetBytes("of,ejcX?$0 &n*Uc{lG6_vk5)i!F:;/B]asd(H8[N 2lGc~H+rNjZafKv!W< -LypW.GY]U$w&>'htNSyCuYlEYmnmqX_cpVbS)nBoB=T)*A=ay`phI qK_$*1;O KG?" + licenseKey));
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

	private static void ViewSystem(bool calcinfo)
	{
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
				GUILayout.Label("License: " + (string.IsNullOrWhiteSpace(licenseVariant) ? "Personal" : licenseVariant), ADOEditorUtility.styles().noteLeft);
				GUILayout.FlexibleSpace();
			}
			if (!string.IsNullOrWhiteSpace(licensedToDisplayName))
			{
				using (new GUILayout.HorizontalScope(GUI.skin.box))
				{
					GUILayout.Label("Authorized For: " + licensedToDisplayName, ADOEditorUtility.styles().noteRight);
					return;
				}
			}
		}
	}

	private static bool DrawLicenseGate(EditorWindow instance = null, float map = 0f)
	{
		if (isLicensed)
		{
			if (!feedbackPanelOpen)
			{
				if (!bugReporterOpen)
				{
					return true;
				}
				BugReporter.DrawWindow();
				return false;
			}
			DrawFeedbackPanel();
			return false;
		}
		if (Event.current.type == EventType.Repaint)
		{
			VerifyLicenseOnDisplay();
		}
		if ((object)instance != null)
		{
			ADOEditorUtility.dreadBanner.Draw(instance, map);
		}
		DrawAnnouncementBanner();
		if (isActivatingLicense || isVerifyingLicense)
		{
			DrawPanelHeader(isActivatingLicense ? "Activating License..." : "Verifying License...", "Please wait till this finishes processing.");
			return false;
		}
		if (!showingTransferPanel)
		{
			if (!licenseKeyEntryRequired || licenseCheckRetryOffered)
			{
				DrawPanelHeader("Check for License", "This will check for whether you already have a license for your device");
				if (ADOEditorUtility.ClickableButton(licenseCheckRetryOffered ? "Retry" : "Check", EditorStyles.toolbarButton))
				{
					VerifyLicense(isres: true);
				}
				return false;
			}
			DrawPanelHeader("Enter your license key", "Enter the license key you received with your purchase here. If your license was already activated, click on 'Transfer License'. For support, contact @Dreadrith.");
			bool flag = DrawLicenseKeyField(movefirst: false);
			if (GetRetryWarning().Length > 0)
			{
				EditorGUILayout.HelpBox(GetRetryWarning(), MessageType.Error);
			}
			bool flag2 = IsLicenseKeyWellFormed() && !IsWaitingToRetry();
			flag &= flag2 && !licenseCheckedThisSession;
			using (new EditorGUI.DisabledScope(!flag2))
			{
				if (ADOEditorUtility.ClickableButton("Activate") || flag)
				{
					ActivateLicense();
				}
			}
			DrawToolHeader(DrawTransferPanelToggle);
			return false;
		}
		DrawTransferPanel();
		return false;
	}

	private static void DrawTransferPanel()
	{
		DrawPanelHeader("Transferring License", "This is for moving your license to a new device or re-activating it in case it fails to recognize your device.");
		if (!transferCodeSent)
		{
			EditorGUILayout.HelpBox("Use this to move your own license from another device.\nAfter entering your license key, press 'Send Verification Code' to send a 6-digit code to the email address associated with the license key.", MessageType.Info);
			EditorGUI.DisabledScope disabledScope = new EditorGUI.DisabledScope(isRequestingTransferCode);
			try
			{
				DrawLicenseKeyField(movefirst: true);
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
				if (ADOEditorUtility.ClickableButton(isRequestingTransferCode ? "Sending Verification Code..." : "Send Verification Code"))
				{
					RequestTransferCode();
				}
			}
			finally
			{
				((IDisposable)disabledScope/*cast due to .constrained prefix*/).Dispose();
			}
		}
		else
		{
			EditorGUILayout.HelpBox("A 6-digit verification code was sent to " + transferTargetEmail + ".\nIf this is not your email address, please contact support.\nIf you don't see the verification email, please check your spam folder.", MessageType.Info);
			transferVerificationCode = EditorGUILayout.TextField("Verification Code", transferVerificationCode);
			transferVerificationCode = Regex.Replace(transferVerificationCode, "[^0-9]", string.Empty, RegexOptions.Multiline);
			EditorGUI.DisabledScope disabledScope = new EditorGUI.DisabledScope(!Regex.IsMatch(transferVerificationCode, "[0-9]{6}") || isConfirmingTransfer);
			try
			{
				if (ADOEditorUtility.ClickableButton(isConfirmingTransfer ? "Transferring..." : "Transfer License"))
				{
					ConfirmLicenseTransfer();
				}
			}
			finally
			{
				((IDisposable)disabledScope/*cast due to .constrained prefix*/).Dispose();
			}
		}
		DrawToolHeader(DrawTransferPanelToggle);
	}

	private static void DrawPanelHeader(string setup, string token)
	{
		using (new GUILayout.HorizontalScope(ADOEditorUtility.styles().bigTitleBackground))
		{
			GUILayout.Label(string.Empty, GUILayout.Width(17f), GUILayout.Height(17f));
			GUILayout.Label(setup, ADOEditorUtility.styles().centeredBoldRichLabel);
			GUILayout.Label(new GUIContent(ADOEditorUtility.contents().inspectorWindow)
			{
				tooltip = token
			}, ADOEditorUtility.styles().iconButton, GUILayout.Width(17f), GUILayout.Height(17f));
		}
	}

	private static bool DrawLicenseKeyField(bool movefirst)
	{
		using (new GUILayout.HorizontalScope())
		{
			string text = "ADOverhaulLicenseField";
			if (ADOEditorUtility.SubmitPressed(text))
			{
				GUI.FocusControl(null);
				return true;
			}
			if (ADOEditorUtility.CancelPressed(text))
			{
				GUI.FocusControl(null);
			}
			using (new GUILayout.HorizontalScope(GUI.skin.box))
			{
				if (movefirst)
				{
					EditorGUILayout.PrefixLabel("License Key");
				}
				GUI.SetNextControlName(text);
				licenseKey = EditorGUILayout.TextField(string.Empty, licenseKey).Trim();
				ADOEditorUtility.DrawOverlayLabelOnLastRect("License Key", string.IsNullOrWhiteSpace(licenseKey), 80f);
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
		if (!IsWaitingToRetry())
		{
			return IsLicenseKeyWellFormed();
		}
		return false;
	}

	private static bool IsLicenseKeyWellFormed()
	{
		return Regex.Match(licenseKey, "^[A-F0-9]{8}-[A-F0-9]{8}-[A-F0-9]{8}-[A-F0-9]{8}$").Success;
	}

	private static bool ValidateTransferCode()
	{
		if (!transferCodeSent)
		{
			return true;
		}
		return Regex.Match(transferVerificationCode, "^[a-zA-Z0-9]{6}$").Success;
	}

	private static void DrawTransferPanelToggle()
	{
		using (new GUILayout.HorizontalScope())
		{
			GUILayout.FlexibleSpace();
			if (ADOEditorUtility.LinkButton(showingTransferPanel ? "Activate License" : "Transfer License"))
			{
				showingTransferPanel = !showingTransferPanel;
			}
		}
	}

	private static string BuildJsonObject(IEnumerable<(string, string)> res)
	{
		StringBuilder stringBuilder = new StringBuilder("{");
		bool flag = true;
		foreach (var (text, text2) in res)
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

	private static HttpWebRequest CreateJsonPostRequest(string info)
	{
		HttpWebRequest httpWebRequest = WebRequest.CreateHttp(info);
		httpWebRequest.Method = "POST";
		httpWebRequest.Accept = "application/json";
		httpWebRequest.ContentType = "application/json";
		return httpWebRequest;
	}

	private static async Task<JsonObject> PostJsonAsync(string i, string col)
	{
		JsonObject facadeModel = default(JsonObject);
		await Task.Run(async delegate
		{
			HttpWebRequest httpWebRequest = CreateJsonPostRequest(i);
			using (StreamWriter streamWriter = new StreamWriter(httpWebRequest.GetRequestStream()))
			{
				await streamWriter.WriteAsync(col);
			}
			HttpWebResponse httpWebResponse = (HttpWebResponse)httpWebRequest.GetResponse();
			StreamReader streamReader = new StreamReader(httpWebResponse.GetResponseStream());
			string def = await streamReader.ReadToEndAsync();
			streamReader.Dispose();
			facadeModel = new JsonObject(def);
		});
		return facadeModel;
	}

	private static Task<JsonObject> SendServerCommand(string param)
	{
		return PostJsonAsync("https://us-central1-dreadscripts-c6b62.cloudfunctions.net/receiveCommand", param);
	}

	private static void RepaintOpenWindowsDelayed()
	{
		ADOEditorUtility.DelayCall(RepaintOpenWindows);
	}

	private static void RepaintOpenWindows()
	{
		ADOverhaulWindow[] array = Resources.FindObjectsOfTypeAll<ADOverhaulWindow>();
		for (int i = 0; i < array.Length; i++)
		{
			array[i].Repaint();
		}
	}

	private static void DrawCreditLink()
	{
		using (new GUIColorScope(GUIColorScope.ColoringType.BG, Color.clear))
		{
			if (GUILayout.Button(new GUIContent("Made By @Dreadrith ♡", "https://dreadrith.com/links"), ADOEditorUtility.styles().linkNote))
			{
				Application.OpenURL("https://dreadrith.com/links");
			}
			ADOEditorUtility.MarkAsLink();
		}
	}

	internal static bool LogWarning(string var1, bool isvisitor = true)
	{
		return Log(var1, CustomLogType.Warning, isvisitor);
	}

	internal static bool LogError(string setup, bool skipsecond = true)
	{
		return Log(setup, CustomLogType.Error, skipsecond);
	}

	internal static bool Log(string info, CustomLogType pred = CustomLogType.Regular, bool isdic = true)
	{
		if (isdic)
		{
			string message = "<color=#" + ColorUtility.ToHtmlStringRGB(pred switch
			{
				CustomLogType.Regular => ADOEditorUtility.validColor,
				CustomLogType.Warning => ADOEditorUtility.warningColor,
				_ => ADOEditorUtility.errorColor,
			}) + ">[ADOverhaul]</color> " + info.Replace("\\n", "\n");
			switch (pred)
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
		return isdic;
	}

	internal static void ThrowError(string param, bool ignorecol = true)
	{
		if (ignorecol)
		{
			throw new Exception("<color=#" + ColorUtility.ToHtmlStringRGB(ADOEditorUtility.errorColor) + ">[ADOverhaul]</color> " + param);
		}
	}

	private static void RequestTransferCode()
	{
		string message = "License transfer is subject to the Terms of Service.\nLicense will stop working on the device it was previously activated on.\nYou will not be able to transfer back or again for 30 days.";
		switch (EditorUtility.DisplayDialogComplex("Terms of Service", message, "Continue", "Terms of Service", "Cancel"))
		{
		case 0:
			isRequestingTransferCode = true;
			GenerateHardwareId(delegate
			{
				List<(string, string)> list = BuildRequestFields("transferlicenserequest");
				AppendRequestHash(list);
				SendServerCommand(BuildJsonObject(list.ToArray())).HandleTask(delegate(JsonObject response)
				{
					_003C_003Ec__DisplayClass179_0 _003C_003Ec__DisplayClass179_ = new _003C_003Ec__DisplayClass179_0();
					_003C_003Ec__DisplayClass179_.candidateModel = response;
					isRequestingTransferCode = false;
					HandleServerResponse(_003C_003Ec__DisplayClass179_.candidateModel, _003C_003Ec__DisplayClass179_.RegisterSpecification);
				}, delegate(Exception exception)
				{
					isRequestingTransferCode = false;
					Log($"Something went wrong transferring license! Please contact support.\n\n{exception}", CustomLogType.Error);
				}, null, null, RepaintOpenWindowsDelayed);
			}, readvis: true);
			break;
		case 1:
			Application.OpenURL("https://dreadrith.com/license-tos");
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
					VerifyLicense(isres: true);
				});
			}, delegate(Exception exception)
			{
				isConfirmingTransfer = false;
				Log($"Something went wrong transferring license! Please contact support.\n\n{exception}", CustomLogType.Error);
			}, null, null, RepaintOpenWindowsDelayed);
		}, readvis: true);
	}

	[SpecialName]
	private static bool HasCheckedForUpdateToday()
	{
		return ADOSettings.Instance().u_updateDay == RefreshDateStamp();
	}

	private static void DrawToolHeader(Action setup = null, Action<GenericMenu> map = null)
	{
		using (new GUILayout.VerticalScope(GUI.skin.box))
		{
			using (new GUILayout.HorizontalScope())
			{
				if (ADOEditorUtility.IconButton(ADOEditorUtility.contents().hamburgerMenu))
				{
					ShowContextMenu(map);
				}
				if (!ADOSettings.Instance().u_updateHidden && updateAvailable && ADOEditorUtility.IconButton(ADOEditorUtility.contents().updateAvailable))
				{
					updateFoldout.target = !updateFoldout.target;
				}
				GUILayout.Label("v" + version, ADOEditorUtility.styles().noteLeftTight, GUILayout.ExpandWidth(expand: false));
				if (setup != null)
				{
					setup();
				}
				else
				{
					GUILayout.FlexibleSpace();
					DrawCreditLink();
				}
			}
			if (updateAvailable)
			{
				DrawUpdateBanner();
			}
		}
	}

	private static void ShowContextMenu(Action<GenericMenu> spec = null)
	{
		GenericMenu genericMenu = new GenericMenu();
		genericMenu.AddItem(new GUIContent("Check For Update"), on: false, (isCheckingForUpdate || hasCheckedForUpdate) ? null : ((GenericMenu.MenuFunction)delegate
		{
			SessionState.EraseString("No1lKII9IzcBAbihub6nCg==updateinfo");
			ForceUpdateCheck();
		}));
		if (isLicensed)
		{
			genericMenu.AddItem(new GUIContent("Send Feedback"), feedbackPanelOpen, delegate
			{
				feedbackPanelOpen.Toggle();
			});
		}
		if (isLicensed)
		{
			if (spec != null)
			{
				spec(genericMenu);
				genericMenu.AddSeparator(string.Empty);
			}
			genericMenu.AddSeparator(string.Empty);
			genericMenu.AddItem(new GUIContent("Verify/On Display"), ADOSettings.Instance().a_VerifyOnDisplay, delegate
			{
				GetSettings().a_VerifyOnDisplay.Toggle();
				GetSettings().a_VerifyOnProjectLoad.SetValue(useres: false);
			});
			genericMenu.AddItem(new GUIContent("Verify/On Project Load"), ADOSettings.Instance().a_VerifyOnProjectLoad, delegate
			{
				GetSettings().a_VerifyOnProjectLoad.Toggle();
				GetSettings().a_VerifyOnDisplay.SetValue(useres: false);
			});
		}
		genericMenu.AddSeparator(string.Empty);
		if (!string.IsNullOrWhiteSpace(""))
		{
			genericMenu.AddItem(new GUIContent("Documentation"), on: false, delegate
			{
				Application.OpenURL("");
			});
		}
		if (isLicensed)
		{
			if (extraMenuLinks.Length != 0)
			{
				if (extraMenuLinks.Length <= 1)
				{
					genericMenu.AddItem(new GUIContent(extraMenuLinks[0].Item1), on: false, delegate
					{
						Application.OpenURL(extraMenuLinks[0].Item2);
					});
				}
				else
				{
					(string, string)[] array = extraMenuLinks;
					for (int num = 0; num < array.Length; num++)
					{
						(string, string) tuple = array[num];
						string item = tuple.Item1;
						string m_ExpressionModel = tuple.Item2;
						string text = "Samples/" + item;
						genericMenu.AddItem(new GUIContent(text), on: false, delegate
						{
							Application.OpenURL(m_ExpressionModel);
						});
					}
				}
			}
			if (!string.IsNullOrWhiteSpace(""))
			{
				genericMenu.AddItem(new GUIContent("Changelog"), on: false, delegate
				{
					Application.OpenURL("");
				});
			}
		}
		genericMenu.AddItem(new GUIContent("ToS and Privacy Policy"), on: false, delegate
		{
			Application.OpenURL("https://dreadrith.com/license-tos");
		});
		genericMenu.ShowAsContext();
	}

	private static void DrawUpdateBanner(bool checkfirst = true)
	{
		if ((bool)ADOSettings.Instance().u_updateHidden)
		{
			return;
		}
		updateFoldout.FadeGroup(delegate
		{
			if (checkfirst)
			{
				ADOEditorUtility.Separator();
			}
			EditorGUILayout.HelpBox($"Version {GetSettings().u_updateVersion}\n--------------\n{GetSettings().u_updateMessage}", MessageType.Info);
			bool flag = !string.IsNullOrWhiteSpace(GetSettings().u_updateLink);
			bool flag2 = !string.IsNullOrWhiteSpace(GetSettings().u_updateChangelog);
			using (new GUILayout.HorizontalScope())
			{
				if (flag)
				{
					using (new EditorGUI.DisabledScope(isDownloadingUpdate))
					{
						if (ADOEditorUtility.ClickableButton("Download Update", EditorStyles.toolbarButton))
						{
							DownloadUpdate();
						}
					}
				}
				if (flag2 && ADOEditorUtility.ClickableButton(new GUIContent("Open Changelog", GetSettings().u_updateChangelog), EditorStyles.toolbarButton))
				{
					Application.OpenURL(GetSettings().u_updateChangelog);
				}
				if (ADOEditorUtility.ClickableButton("Skip for Today", EditorStyles.toolbarButton))
				{
					GetSettings().u_updateHidden.SetValue(useres: true);
				}
			}
		}, RepaintOpenWindows);
	}

	private static void DrawAnnouncementBanner()
	{
		if ((bool)ADOSettings.Instance().u_announcementHidden || string.IsNullOrWhiteSpace(ADOSettings.Instance().u_announcement))
		{
			return;
		}
		using (new GUILayout.VerticalScope(EditorStyles.helpBox))
		{
			Rect m_MockModel = EditorGUILayout.GetControlRect(GUILayout.ExpandWidth(expand: true), GUILayout.Height(24f));
			Rect value = m_MockModel;
			GUI.Label(value.SliceLeft(24f, allowpool: true), ADOEditorUtility.contents().announcement);
			GUI.Label(value, "Announcement", ADOEditorUtility.styles().title);
			announcementFoldout.FadeGroup(delegate
			{
				m_MockModel.height += 18f;
				ADOEditorUtility.Separator();
				EditorGUILayout.HelpBox(GetSettings().u_announcement, MessageType.Info);
				using (new GUILayout.HorizontalScope())
				{
					if (!string.IsNullOrWhiteSpace(GetSettings().u_announcementLink) && ADOEditorUtility.ClickableButton(GetSettings().u_announcementLinkName, EditorStyles.toolbarButton))
					{
						Application.OpenURL(GetSettings().u_announcementLink);
					}
					if (isLicensed && ADOEditorUtility.ClickableButton("Hide", EditorStyles.toolbarButton))
					{
						GetSettings().u_announcementHidden.SetValue(useres: true);
						GetSettings().u_announcementHiddenDate.SetValue(DateTime.UtcNow.ToString(CultureInfo.InvariantCulture));
					}
				}
			}, RepaintOpenWindows);
			if (ADOEditorUtility.ClickArea(m_MockModel))
			{
				announcementFoldout.target = !announcementFoldout.target;
			}
		}
	}

	[InitializeOnLoadMethod]
	private static void CheckForUpdateOnLoad()
	{
		if (!HasCheckedForUpdateToday() || string.IsNullOrWhiteSpace(ADOSettings.Instance().u_updateVersion.GetValue()))
		{
			ADOEditorUtility.DelayCall(delegate
			{
				CheckForUpdate(isident: false);
			});
		}
		else
		{
			ApplyCachedUpdateInfo(iskey: false);
		}
	}

	private static void ForceUpdateCheck()
	{
		CheckForUpdate(isident: true);
	}

	private static void CheckForUpdate(bool isident)
	{
		if ((!isident && HasCheckedForUpdateToday()) || hasCheckedForUpdate || isCheckingForUpdate)
		{
			return;
		}
		isCheckingForUpdate = true;
		SendServerCommand(BuildJsonObject(new List<(string, string)>
		{
			("command", "getdownloadinfo"),
			("product_id", "No1lKII9IzcBAbihub6nCg=="),
			("version", version.ToString())
		})).HandleTask(delegate(JsonObject response)
		{
			hasCheckedForUpdate = true;
			string value = GetSettings().u_announcement.GetValue();
			using (new ADOSettings.SettingsDeferScope())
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
				GetSettings().u_announcementHidden.SetValue(useres: false);
			}
			ApplyCachedUpdateInfo(isident);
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
		UnityWebRequest listenerModel = new UnityWebRequest(ADOSettings.Instance().u_updateLink);
		listenerModel.downloadHandler = new DownloadHandlerFile("Assets/ADOverhaul.unitypackage");
		listenerModel.SendWebRequest().completed += delegate
		{
			isDownloadingUpdate = false;
			string text = "Assets/ADOverhaul.unitypackage";
			if (listenerModel.isNetworkError || listenerModel.isHttpError)
			{
				AssetDatabase.ImportAsset(text);
				AssetDatabase.DeleteAsset(text);
				listenerModel.Dispose();
				throw new Exception(listenerModel.error);
			}
			AssetDatabase.ImportPackage(text, interactive: true);
			AssetDatabase.DeleteAsset(text);
			listenerModel.Dispose();
		};
	}

	private static void ApplyCachedUpdateInfo(bool iskey)
	{
		if ((bool)ADOSettings.Instance().u_announcementHidden)
		{
			if (!DateTime.TryParse(ADOSettings.Instance().u_announcementHiddenDate, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var result))
			{
				ADOSettings.Instance().u_announcementHidden.SetValue(useres: false);
			}
			else
			{
				ADOSettings.Instance().u_announcementHidden.SetValue((DateTime.UtcNow - result).TotalDays < 7.0);
			}
		}
		if (version < ADOSettings.Instance().u_updateVersion.GetValue())
		{
			updateAvailable = true;
			if (iskey)
			{
				ADOSettings.Instance().u_updateHidden.SetValue(useres: false);
				updateFoldout.target = true;
			}
			if (!ADOSettings.Instance().u_updateHidden)
			{
				Log($"Update Available! <b>(v{ADOSettings.Instance().u_updateVersion})</b>");
			}
		}
		else if (iskey)
		{
			Log("Up to date!");
			Task.Run(async delegate
			{
				await Task.Delay(3000);
				GetSettings().u_updateHidden.SetValue(useres: true);
				RepaintOpenWindowsDelayed();
			});
		}
		else
		{
			ADOSettings.Instance().u_updateHidden.SetValue(useres: true);
		}
	}

	[SpecialName]
	private static ADOSettings GetSettings()
	{
		return ADOSettings.Instance();
	}

	internal static void DrawFoldoutBox(string def, AnimBool cust, Action state, Action token2)
	{
		using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
		{
			using (new GUILayout.HorizontalScope())
			{
				GUILayout.Label(def, ADOEditorUtility.styles().sectionTitle);
				state?.Invoke();
			}
			if (ADOEditorUtility.ClickArea())
			{
				cust.target = !cust.target;
				if (!ADOSettings.Instance().editorAnimatedFoldouts)
				{
					cust.value = cust.target;
				}
			}
			cust.FadeGroup(token2);
		}
	}

	internal static void DrawTitledOverlay(SceneView instance, string connection, Action helper, float item2, float var13)
	{
		DrawOverlay(instance, delegate
		{
			using (new GUILayout.HorizontalScope())
			{
				ADOEditorUtility.IconSpacer();
				GUILayout.FlexibleSpace();
				GUILayout.Label(connection, ADOEditorUtility.styles().centeredBoldRichLabel);
				Rect lastRect = GUILayoutUtility.GetLastRect();
				GUILayout.FlexibleSpace();
				DrawSettingsButton();
				return lastRect;
			}
		}, helper, item2, var13);
	}

	internal static void DrawOverlay(SceneView def, Func<Rect> token, Action state, float second2, float connection3)
	{
		Rect sceneViewGUIRect = def.GetSceneViewGUIRect();
		ADOEditorUtility.PositionFlag enumValue = ADOSettings.Instance().toolOverlayAlignment.GetEnumValue<ADOEditorUtility.PositionFlag>();
		bool flag;
		using (new ADOEditorUtility.SceneViewPanel(def, second2, connection3, enumValue, sceneViewPanelResizeHandle))
		{
			Rect rect = token();
			ADOEditorUtility.AddCursorRect(rect, MouseCursor.Pan);
			flag = ADOEditorUtility.HasMouseCapture(rect, tooltipDragControlId);
			if (state != null)
			{
				ADOEditorUtility.Separator(2, 0);
				state();
			}
		}
		if (flag)
		{
			Handles.BeginGUI();
			ADOSettings.Instance().toolOverlayAlignment.IntValue = (int)ADOEditorUtility.AnchorPicker(enumValue, sceneViewGUIRect);
			Handles.EndGUI();
		}
	}

	internal static void DrawSettingsButton()
	{
		if (ADOEditorUtility.IconButton(ADOEditorUtility.contents().settingsGear))
		{
			ADOverhaulWindow.ShowWindow();
		}
	}

	[CompilerGenerated]
	private static void ApplyRadiusChange(bool deleteinstance, ref _003C_003Ec__DisplayClass46_0 visitor, ref _003C_003Ec__DisplayClass46_1 consumer)
	{
		if (!deleteinstance)
		{
			return;
		}
		if (!visitor._ParameterModel)
		{
			Undo.RecordObjects(visitor.m_RegModel, "Adjust Radius");
		}
		else
		{
			Undo.RecordObject(visitor.m_ImporterModel, "Adjust Radius");
		}
		_003C_003Ec__DisplayClass46_2 first = default(_003C_003Ec__DisplayClass46_2);
		first._DispatcherModel = consumer._PolicyModel - visitor.messageModel[visitor._BridgeModel].radius;
		switch (visitor._UtilsModel)
		{
		case 0:
		{
			for (int j = 0; j < visitor.messageModel.Length; j++)
			{
				OffsetRadiusAndHeight(visitor.messageModel[j], out visitor.messageModel[j].radius, out visitor.messageModel[j].height, ref first);
			}
			break;
		}
		case 1:
			OffsetRadiusAndHeight(visitor.messageModel[visitor._BridgeModel], out visitor.messageModel[visitor._BridgeModel].radius, out visitor.messageModel[visitor._BridgeModel].height, ref first);
			break;
		case 2:
		{
			OffsetRadiusAndHeight(visitor.messageModel[visitor._BridgeModel], out visitor.messageModel[visitor._BridgeModel].radius, out visitor.messageModel[visitor._BridgeModel].height, ref first);
			for (int i = 0; i < visitor.messageModel.Length; i++)
			{
				if (i != visitor._BridgeModel)
				{
					visitor.messageModel[i].radius = visitor.messageModel[visitor._BridgeModel].radius;
					if (visitor.messageModel[i].shapeType == 0)
					{
						visitor.messageModel[i].height = visitor.messageModel[i].radius * 2f;
					}
					else
					{
						visitor.messageModel[i].height += first._DispatcherModel * 2f;
					}
				}
			}
			break;
		}
		}
	}

	[CompilerGenerated]
	private static void OffsetRadiusAndHeight(ADOEditorUtility.ShapeSnapshot var1, out float vis, out float res, ref _003C_003Ec__DisplayClass46_2 first2)
	{
		vis = var1.radius + first2._DispatcherModel;
		if (var1.shapeType == 0)
		{
			res = vis * 2f;
		}
		else
		{
			res = var1.height + first2._DispatcherModel * 2f;
		}
	}

	[CompilerGenerated]
	private static void ApplyHeightChange(bool isres, bool writeivk, ref _003C_003Ec__DisplayClass46_0 pool, ref _003C_003Ec__DisplayClass46_3 col2)
	{
		if (!isres)
		{
			return;
		}
		if (!pool._ParameterModel)
		{
			Undo.RecordObjects(pool.m_RegModel, "Adjust Height");
		}
		else
		{
			Undo.RecordObject(pool.m_ImporterModel, "Adjust Height");
		}
		Vector3 vector = (writeivk ? col2.m_CollectionModel : col2._ReaderModel);
		Vector3 vector2 = (writeivk ? col2.m_PoolModel : col2.m_WriterModel);
		bool flag = (pool.m_IdentifierModel - vector2).magnitude < (pool.m_IdentifierModel - vector).magnitude;
		float num = (vector2 - vector).magnitude * (float)(flag ? (-1) : 1) * 2f / pool._GlobalModel;
		switch (pool._UtilsModel)
		{
		case 0:
		{
			for (int j = 0; j < pool.messageModel.Length; j++)
			{
				pool.messageModel[j].height += num;
			}
			break;
		}
		case 1:
			pool.messageModel[pool._BridgeModel].height += num;
			break;
		case 2:
		{
			pool.messageModel[pool._BridgeModel].height += num;
			for (int i = 0; i < pool.messageModel.Length; i++)
			{
				pool.messageModel[i].height = pool.messageModel[pool._BridgeModel].height;
			}
			break;
		}
		}
	}

	[CompilerGenerated]
	private static void RegisterTestClones<T>(Dictionary<T, T> info, ref _003C_003Ec__DisplayClass54_0 pred) where T : Component
	{
		foreach (KeyValuePair<T, T> item in info)
		{
			originalToClone.Add(item.Key, item.Value);
			cloneToOriginal.Add(item.Value, item.Key);
			cloneHasUnappliedChanges.Add(item.Value, value: false);
			if (selectedObjectsBeforeTest.Contains(item.Key.gameObject))
			{
				pred.interpreterModel.Add(item.Value.transform);
			}
		}
	}

	[CompilerGenerated]
	private static void LogParameterAddResult(bool islast, ref _003C_003Ec__DisplayClass86_0 col, ref _003C_003Ec__DisplayClass86_1 helper)
	{
		Log(islast ? (col._SingletonModel.stringValue + " added to " + helper.m_ProcModel.name) : (col._SingletonModel.stringValue + " already exists in " + helper.m_ProcModel.name));
	}

	[CompilerGenerated]
	private static string DecryptSessionValue(string def, ref _003C_003Ec__DisplayClass132_1 cont)
	{
		if (!string.IsNullOrEmpty(def))
		{
			ICryptoTransform cryptoTransform = cont._PageModel.CreateDecryptor(cont._PageModel.Key, cont._PageModel.IV);
			byte[] array = Convert.FromBase64String(def);
			byte[] bytes = cryptoTransform.TransformFinalBlock(array, 0, array.Length);
			return Encoding.UTF8.GetString(bytes);
		}
		return def;
	}

	[CompilerGenerated]
	private static string HashSessionReadKey(string ident, ref _003C_003Ec__DisplayClass132_2 visitor)
	{
		return Convert.ToBase64String(visitor.prototypeModel.ComputeHash(Encoding.UTF8.GetBytes(ident)));
	}

	[CompilerGenerated]
	private static string HashSessionWriteKey(string reference, ref _003C_003Ec__DisplayClass132_5 caller)
	{
		return Convert.ToBase64String(caller._AdvisorModel.ComputeHash(Encoding.UTF8.GetBytes(reference)));
	}

	[CompilerGenerated]
	private static string EncryptSessionValue(string asset, ref _003C_003Ec__DisplayClass132_4 vis)
	{
		if (string.IsNullOrEmpty(asset))
		{
			return asset;
		}
		ICryptoTransform cryptoTransform = vis.getterModel.CreateEncryptor(vis.getterModel.Key, vis.getterModel.IV);
		byte[] bytes = Encoding.UTF8.GetBytes(asset);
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
				GetSettings().a_HasSucceededLastVerification.SetValue(useres: true);
				VerifyLicense(isres: true);
			});
		}, delegate(Exception exception)
		{
			isActivatingLicense = false;
			Log($"Something went wrong activating license!\n\n{exception}", CustomLogType.Error);
		}, null, null, RepaintOpenWindowsDelayed);
	}

	[CompilerGenerated]
	internal static string EncryptString(string config)
	{
		_003C_003Ec__DisplayClass138_1 visitor = default(_003C_003Ec__DisplayClass138_1);
		visitor._AdapterModel = new AesManaged();
		try
		{
			visitor._AdapterModel.Key = Convert.FromBase64String("3epqD3d1DrDCuf1yV3SkFhrll8jVCc4dbC0P1PhU/NA=");
			visitor._AdapterModel.IV = Convert.FromBase64String("MTOuc+v23iVKtf8SLX3WxQ==");
			return EncryptWithAes(config, ref visitor);
		}
		finally
		{
			if (visitor._AdapterModel != null)
			{
				((IDisposable)visitor._AdapterModel).Dispose();
			}
		}
	}

	[CompilerGenerated]
	private static string EncryptWithAes(string v, ref _003C_003Ec__DisplayClass138_1 visitor)
	{
		ICryptoTransform cryptoTransform = visitor._AdapterModel.CreateEncryptor(visitor._AdapterModel.Key, visitor._AdapterModel.IV);
		byte[] bytes = Encoding.UTF8.GetBytes(v);
		return Convert.ToBase64String(cryptoTransform.TransformFinalBlock(bytes, 0, bytes.Length));
	}

	[CompilerGenerated]
	internal static string DecryptWithAes(string spec)
	{
		using AesManaged aesManaged = new AesManaged();
		aesManaged.Key = Convert.FromBase64String("3epqD3d1DrDCuf1yV3SkFhrll8jVCc4dbC0P1PhU/NA=");
		aesManaged.IV = Convert.FromBase64String("MTOuc+v23iVKtf8SLX3WxQ==");
		ICryptoTransform cryptoTransform = aesManaged.CreateDecryptor(aesManaged.Key, aesManaged.IV);
		byte[] array = Convert.FromBase64String(spec);
		return Encoding.UTF8.GetString(cryptoTransform.TransformFinalBlock(array, 0, array.Length));
	}

	[CompilerGenerated]
	internal static string ScrambleCharacters(string asset, int[] ord)
	{
		foreach (int num in ord)
		{
			if (num > 0)
			{
				asset = SwapCharactersAtInterval(asset, num);
			}
		}
		return asset;
	}

	[CompilerGenerated]
	internal static string SwapCharactersAtInterval(string first, int column_b)
	{
		int num = 2;
		for (int i = column_b; i < first.Length; i += column_b)
		{
			num++;
			if (num == 3)
			{
				int num2 = i + column_b;
				if (num2 >= first.Length)
				{
					break;
				}
				char c = first[num2];
				first = first.Remove(num2, 1).Insert(num2, first[i].ToString());
				first = first.Remove(i, 1).Insert(i, c.ToString());
				num = 0;
			}
		}
		return first;
	}

	[CompilerGenerated]
	internal static string EncryptAndScramble(string init)
	{
		return ScrambleCharacters(EncryptString(init), new int[7] { 3, 2, 6, 4, 2, 1, 8 });
	}

	[CompilerGenerated]
	internal static string DecryptHardwareInfo(string item)
	{
		return DecryptWithAes(ScrambleCharacters(item, new int[7] { 8, 1, 2, 4, 6, 2, 3 }));
	}

	[CompilerGenerated]
	private static async void RunProcesses(ProcessRunner[] param, Action cust, CancellationTokenSource control)
	{
		try
		{
			await Task.Run(delegate
			{
				ProcessRunner[] array = param;
				for (int i = 0; i < array.Length; i++)
				{
					array[i].Run();
				}
			}, control.Token);
			while (!param.All((ProcessRunner p) => p.isFinished))
			{
				control.Token.ThrowIfCancellationRequested();
				await Task.Delay(50, control.Token);
			}
		}
		finally
		{
			cust?.Invoke();
		}
	}

	[CompilerGenerated]
	internal static bool TryParseTable(string first, string cont, out (List<string>, Dictionary<string, RangeInt>) c)
	{
		c = (new List<string>(), new Dictionary<string, RangeInt>());
		(List<string>, Dictionary<string, RangeInt>) tuple = c;
		List<string> item = tuple.Item1;
		Dictionary<string, RangeInt> item2 = tuple.Item2;
		string[] array = first.Split(new string[1] { Environment.NewLine }, StringSplitOptions.RemoveEmptyEntries);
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
				if (text.IndexOf(cont, StringComparison.OrdinalIgnoreCase) < 0)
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
	internal static bool TryGetColumnValues((List<string>, Dictionary<string, RangeInt>) res, string b, out string[] role)
	{
		(List<string>, Dictionary<string, RangeInt>) tuple = res;
		List<string> item = tuple.Item1;
		Dictionary<string, RangeInt> item2 = tuple.Item2;
		role = new string[item.Count];
		if (!item2.TryGetValue(b, out var value))
		{
			return false;
		}
		for (int i = 0; i < item.Count; i++)
		{
			string text = item[i];
			role[i] = text.Substring(value.start, value.length).Trim();
		}
		return !role.All(string.IsNullOrWhiteSpace);
	}

	[CompilerGenerated]
	internal static bool TryExtractPropertyValues(string init, string reg, out string[] res)
	{
		string pattern = "(?i).*" + reg + ".*?: *(.*)";
		MatchCollection matchCollection = Regex.Matches(init, pattern);
		if (matchCollection.Count == 0)
		{
			res = Array.Empty<string>();
			return false;
		}
		res = new string[matchCollection.Count];
		for (int i = 0; i < matchCollection.Count; i++)
		{
			Match match = matchCollection[i];
			res[i] = match.Groups[1].Value.Trim();
		}
		return !res.All(string.IsNullOrWhiteSpace);
	}

	[CompilerGenerated]
	internal static string PadToTwoDigits(string param)
	{
		if (param.Length >= 2)
		{
			return param;
		}
		return "0" + param;
	}
}
