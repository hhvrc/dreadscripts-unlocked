using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace DreadScripts.HierarchyPlus;

[Serializable]
internal class RegexComparison
{
	internal enum ComparisonType
	{
		Contains,
		StartsWith,
		EndsWith,
		EqualsTo,
		Regex
	}

	internal readonly GUIContent fontIcon = new GUIContent(EditorGUIUtility.IconContent("Font Icon"))
	{
		tooltip = "Case Sensitive"
	};

	internal readonly GUIContent regexIcon = new GUIContent(EditorGUIUtility.IconContent("d_PreTexR@2x"))
	{
		tooltip = "Regex Mode"
	};

	[SerializeField]
	internal ComparisonType _comparisonType;

	[SerializeField]
	internal bool caseSensitive;

	[SerializeField]
	internal string comparisonPattern;

	[SpecialName]
	internal ComparisonType GetComparisonType()
	{
		return _comparisonType;
	}

	[SpecialName]
	internal void SetComparisonType(ComparisonType init)
	{
		if (_comparisonType != init)
		{
			if (init == ComparisonType.Regex)
			{
				comparisonPattern = GetFinalPattern();
			}
			_comparisonType = init;
		}
	}

	internal bool IsMatch(string info)
	{
		if (string.IsNullOrEmpty(comparisonPattern))
		{
			return false;
		}
		return Regex.IsMatch(info, GetFinalPattern());
	}

	internal bool[] IsMatch(IEnumerable<string> def)
	{
		string[] array = (def as string[]) ?? def.ToArray();
		bool[] array2 = new bool[array.Length];
		if (string.IsNullOrEmpty(comparisonPattern))
		{
			return array2;
		}
		string finalPattern = GetFinalPattern();
		for (int i = 0; i < array.Length; i++)
		{
			array2[i] = Regex.IsMatch(array[i], finalPattern);
		}
		return array2;
	}

	internal string GetFinalPattern()
	{
		if (GetComparisonType() == ComparisonType.Regex)
		{
			return comparisonPattern;
		}
		StringBuilder stringBuilder = new StringBuilder();
		if ((GetComparisonType() & ComparisonType.StartsWith) > ComparisonType.Contains)
		{
			stringBuilder.Append('^');
		}
		if (!caseSensitive)
		{
			stringBuilder.Append("(?i)");
		}
		stringBuilder.Append(Regex.Escape(comparisonPattern));
		if ((GetComparisonType() & ComparisonType.EndsWith) > ComparisonType.Contains)
		{
			stringBuilder.Append('$');
		}
		return stringBuilder.ToString();
	}

	[SpecialName]
	internal bool GetIsValid()
	{
		if (string.IsNullOrEmpty(comparisonPattern))
		{
			return false;
		}
		return IsValidRegex(GetFinalPattern());
	}

	internal static bool IsValidRegex(string asset)
	{
		if (string.IsNullOrEmpty(asset))
		{
			return false;
		}
		try
		{
			Regex.Match(string.Empty, asset);
		}
		catch
		{
			return false;
		}
		return true;
	}

	internal void ExitRegexComparison()
	{
		bool flag = comparisonPattern.StartsWith("^");
		bool flag2 = comparisonPattern.EndsWith("$");
		if (flag && flag2)
		{
			_comparisonType = ComparisonType.EqualsTo;
		}
		else if (!flag)
		{
			if (!flag2)
			{
				_comparisonType = ComparisonType.Contains;
			}
			else
			{
				_comparisonType = ComparisonType.EndsWith;
			}
		}
		else
		{
			_comparisonType = ComparisonType.StartsWith;
		}
		if (flag)
		{
			comparisonPattern = comparisonPattern.Substring(1);
		}
		if (flag2)
		{
			comparisonPattern = comparisonPattern.Substring(0, comparisonPattern.Length - 1);
		}
		string text = comparisonPattern;
		comparisonPattern = comparisonPattern.Replace("(?i)", "");
		if (text == comparisonPattern)
		{
			caseSensitive = true;
		}
	}
}
