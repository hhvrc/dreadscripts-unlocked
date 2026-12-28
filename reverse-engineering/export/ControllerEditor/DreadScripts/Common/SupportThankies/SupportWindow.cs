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
	private static bool isLoading;

	private static bool isLoaded;

	private static bool hasFailed;

	private static string errorMessage;

	private static GUIContent headerContent;

	private static SupporterEntry[] supporters;

	private static string rawData;

	private static Rect layoutRect = Rect.zero;

	private static Rect repaintRect = Rect.zero;

	private static Vector2 scrollPosition;

	private static object columnSplitterState = EditorLayoutUtils.CreateSplitterState(1f);

	private static object rowSplitterState = EditorLayoutUtils.CreateSplitterState(1f);

	private static int columnCount = 1;

	private static int rowCount = 1;

	[SpecialName]
	private static bool IsDone()
	{
		if (!isLoaded)
		{
			return hasFailed;
		}
		return true;
	}

	private static void InitHeaderContent()
	{
		headerContent = new GUIContent(SupporterStrings.HeaderTexts.RandomElement(), SupporterStrings.HeaderTooltips.RandomElement());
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
		if (!IsDone() && !isLoading)
		{
			FetchSupporters();
		}
		if (isLoading)
		{
			GUILayout.Label("Loading supporters...", SupportWindowAssets.GetStyles().Header);
		}
		if (hasFailed)
		{
			GUILayout.Label("Failed to load supporters.", SupportWindowAssets.GetStyles().Header);
			if (!string.IsNullOrWhiteSpace(errorMessage))
			{
				EditorGUILayout.HelpBox(errorMessage, MessageType.Error);
			}
			if (EditorGuiUtils.Button("Retry", EditorStyles.toolbarButton))
			{
				ResetState();
			}
		}
		if (isLoaded)
		{
			using (new GUILayout.HorizontalScope("in bigtitle"))
			{
				GUILayout.Label(headerContent, SupportWindowAssets.GetStyles().Header);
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
			repaintRect = controlRect;
			break;
		case EventType.Layout:
			layoutRect = repaintRect;
			break;
		}
		int num = supporters.Length;
		float f = layoutRect.width / layoutRect.height;
		float v = 25f;
		int num2 = Mathf.Clamp(Mathf.Min(Mathf.RoundToInt(f), Mathf.CeilToInt(29f * (float)num / layoutRect.height)), 1, num);
		int num3 = Mathf.CeilToInt((float)num / (float)num2);
		if (columnCount != num2)
		{
			columnCount = num2;
			columnSplitterState = EditorLayoutUtils.CreateSplitterState(Enumerable.Repeat(1f, num2).ToArray());
		}
		if (rowCount != num3)
		{
			rowCount = num3;
			rowSplitterState = EditorLayoutUtils.CreateSplitterState(Enumerable.Repeat(1f, num3).ToArray());
		}
		GUILayout.BeginArea(layoutRect);
		scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition);
		int num4 = 0;
		using (new GUILayout.HorizontalScope())
		{
			GUILayout.Space(4f);
			EditorLayoutUtils.BeginSplit(columnSplitterState, null, false);
			for (int i = 0; i < num2; i++)
			{
				using (new GUILayout.HorizontalScope())
				{
					using (new GUILayout.VerticalScope())
					{
						EditorLayoutUtils.BeginSplit(rowSplitterState, null, true);
						for (int j = 0; j < num3; j++)
						{
							if (num4 >= supporters.Length)
							{
								GUILayout.Label(GUIContent.none);
							}
							else
							{
								supporters[num4++].DrawCard(v);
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
		if (IsDone() || isLoading)
		{
			return;
		}
		isLoading = true;
		WebRequestJob awb = new WebRequestJob("https://storage.googleapis.com/dreadscripts-c6b62.appspot.com/Dreadscripts/Supporters.txt", "GET");
		try
		{
			UnityWebRequest request = awb.Request;
			request.useHttpContinue = false;
			request.downloadHandler = new DownloadHandlerBuffer();
			request.timeout = 10;
			await awb.Process();
			isLoading = false;
			if (!awb.IsError())
			{
				try
				{
					rawData = request.downloadHandler.text;
					ParseRawData();
					isLoaded = true;
				}
				catch (Exception ex)
				{
					hasFailed = true;
					errorMessage = ex.ToString();
					throw;
				}
				return;
			}
			hasFailed = true;
			errorMessage = request.error;
		}
		finally
		{
			((IDisposable)awb/*cast due to .constrained prefix*/).Dispose();
		}
	}

	public void ParseRawData()
	{
		string[] array = rawData.Split(new string[3] { "\r\n", "\r", "\n" }, StringSplitOptions.RemoveEmptyEntries);
		supporters = new SupporterEntry[array.Length];
		for (int i = 0; i < array.Length; i++)
		{
			supporters[i] = new SupporterEntry(array[i]);
		}
		Repaint();
	}

	public void OnEnable()
	{
		InitHeaderContent();
	}

	public static void ResetState()
	{
		hasFailed = false;
		isLoaded = false;
		isLoading = false;
		errorMessage = null;
	}
}
