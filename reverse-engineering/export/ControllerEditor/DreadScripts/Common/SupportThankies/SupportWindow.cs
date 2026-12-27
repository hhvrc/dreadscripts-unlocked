using System;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using UnityEngine.Networking;

namespace DreadScripts.Common.SupportThankies;

internal class SupportWindow : EditorWindow
{
	private static bool m_Advisor;

	private static bool _Callback;

	private static bool m_Indexer;

	private static string issuer;

	private static GUIContent m_Prototype;

	private static SupporterEntry[] rule;

	private static string m_Singleton;

	private static Rect _Factory = Rect.zero;

	private static Rect _Account = Rect.zero;

	private static Vector2 _Ref;

	private static object m_Status = EditorLayoutUtils.CreateSplitterState(1f);

	private static object code = EditorLayoutUtils.CreateSplitterState(1f);

	private static int m_Dic = 1;

	private static int rowCount = 1;

	[SpecialName]
	private static bool IsDone()
	{
		if (!_Callback)
		{
			return m_Indexer;
		}
		return true;
	}

	private static void InitHeaderContent()
	{
		m_Prototype = new GUIContent(SupporterStrings.HeaderTexts.RandomElement(), SupporterStrings.HeaderTooltips.RandomElement());
	}

	public static void DrawButton()
	{
		Rect controlRect = EditorGUILayout.GetControlRect(false, 16f, GUIStyle.none, GUILayout.Width(16f));
		controlRect.x -= 2f;
		SupportWindowAssets.GetTextures().Icon.Draw(controlRect);
		if (EditorGuiUtils.IsClicked(controlRect))
		{
			Open();
		}
	}

	public static void Open()
	{
		EditorWindow.GetWindow<SupportWindow>(SupporterStrings.WindowTitles.RandomElement()).titleContent.image = SupportWindowAssets.GetTextures().Icon.GetTexture();
	}

	public void OnGUI()
	{
		if (!IsDone() && !m_Advisor)
		{
			FetchSupporters();
		}
		if (m_Advisor)
		{
			GUILayout.Label("Loading supporters...", SupportWindowAssets.GetStyles().Header);
		}
		if (m_Indexer)
		{
			GUILayout.Label("Failed to load supporters.", SupportWindowAssets.GetStyles().Header);
			if (!string.IsNullOrWhiteSpace(issuer))
			{
				EditorGUILayout.HelpBox(issuer, MessageType.Error);
			}
			if (EditorGuiUtils.Button("Retry", EditorStyles.toolbarButton))
			{
				ResetState();
			}
		}
		if (_Callback)
		{
			using (new GUILayout.HorizontalScope("in bigtitle"))
			{
				GUILayout.Label(m_Prototype, SupportWindowAssets.GetStyles().Header);
			}
			DrawSupporters();
		}
		DrawKofiButton();
	}

	public void DrawSupporters()
	{
		Event current = Event.current;
		Rect controlRect = EditorGUILayout.GetControlRect(GUILayout.Height(60f), GUILayout.ExpandWidth(expand: true), GUILayout.ExpandHeight(expand: true));
		switch (current.type)
		{
		case EventType.Repaint:
			_Account = controlRect;
			break;
		case EventType.Layout:
			_Factory = _Account;
			break;
		}
		int num = rule.Length;
		float f = _Factory.width / _Factory.height;
		float v = 25f;
		int num2 = Mathf.Clamp(Mathf.Min(Mathf.RoundToInt(f), Mathf.CeilToInt(29f * (float)num / _Factory.height)), 1, num);
		int num3 = Mathf.CeilToInt((float)num / (float)num2);
		if (m_Dic != num2)
		{
			m_Dic = num2;
			m_Status = EditorLayoutUtils.CreateSplitterState(Enumerable.Repeat(1f, num2).ToArray());
		}
		if (rowCount != num3)
		{
			rowCount = num3;
			code = EditorLayoutUtils.CreateSplitterState(Enumerable.Repeat(1f, num3).ToArray());
		}
		GUILayout.BeginArea(_Factory);
		_Ref = EditorGUILayout.BeginScrollView(_Ref);
		int num4 = 0;
		using (new GUILayout.HorizontalScope())
		{
			GUILayout.Space(4f);
			EditorLayoutUtils.BeginSplit(m_Status, null, false);
			for (int i = 0; i < num2; i++)
			{
				using (new GUILayout.HorizontalScope())
				{
					using (new GUILayout.VerticalScope())
					{
						EditorLayoutUtils.BeginSplit(code, null, true);
						for (int j = 0; j < num3; j++)
						{
							if (num4 >= rule.Length)
							{
								GUILayout.Label(GUIContent.none);
							}
							else
							{
								rule[num4++].DrawCard(v);
							}
						}
						EditorLayoutUtils.EndSplit();
					}
					if (i < num2 - 1)
					{
						GUILayout.Space(4f);
					}
				}
			}
			EditorLayoutUtils.EndSplit();
		}
		GUILayout.EndScrollView();
		GUILayout.EndArea();
	}

	public static void DrawKofiButton()
	{
		Rect rect = GUILayoutUtility.GetRect(100f, 200f, 16f, 32f);
		Rect setup = EditorGuiUtils.FitAspectRatio(rect, 6.25f);
		GUI.DrawTexture(rect, EditorGuiUtils.GetColorTexture(Color.white), ScaleMode.StretchToFill, alphaBlend: false, 0f, new Color(0.075f, 0.765f, 1f), 0f, 8f);
		SupportWindowAssets.GetTextures().KofiBanner.Draw(setup);
		if (EditorGuiUtils.IsClicked(rect))
		{
			OpenKofi();
		}
	}

	public static void OpenKofi()
	{
		Application.OpenURL("https://ko-fi.com/dreadrith");
	}

	public async Task FetchSupporters()
	{
		if (IsDone() || m_Advisor)
		{
			return;
		}
		m_Advisor = true;
		WebRequestJob awb = new WebRequestJob("https://storage.googleapis.com/dreadscripts-c6b62.appspot.com/Dreadscripts/Supporters.txt", "GET");
		try
		{
			UnityWebRequest request = awb.Request;
			request.useHttpContinue = false;
			request.downloadHandler = new DownloadHandlerBuffer();
			request.timeout = 10;
			await awb.Process();
			m_Advisor = false;
			if (!awb.IsError())
			{
				try
				{
					m_Singleton = request.downloadHandler.text;
					ParseRawData();
					_Callback = true;
				}
				catch (Exception ex)
				{
					m_Indexer = true;
					issuer = ex.ToString();
					throw;
				}
				return;
			}
			m_Indexer = true;
			issuer = request.error;
		}
		finally
		{
			((IDisposable)awb/*cast due to .constrained prefix*/).Dispose();
		}
	}

	public void ParseRawData()
	{
		string[] array = m_Singleton.Split(new string[3] { "\r\n", "\r", "\n" }, StringSplitOptions.RemoveEmptyEntries);
		rule = new SupporterEntry[array.Length];
		for (int i = 0; i < array.Length; i++)
		{
			rule[i] = new SupporterEntry(array[i]);
		}
		Repaint();
	}

	public void OnEnable()
	{
		InitHeaderContent();
	}

	public static void ResetState()
	{
		m_Indexer = false;
		_Callback = false;
		m_Advisor = false;
		issuer = null;
	}
}
