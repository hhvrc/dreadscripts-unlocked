using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace DreadScripts.ControllerEditor;

[DefaultMember("Item")]
internal class ObjectReflector
{
	[Serializable]
	[CompilerGenerated]
	private sealed class _003C_003Ec
	{
		public static readonly _003C_003Ec _QueueThread = new _003C_003Ec();

		public static Func<FieldInfo, string> m_ErrorThread;

		public static Func<PropertyInfo, string> m_SetterThread;

		public static Func<object, bool> connectionThread;

		public static Func<object, Type> _ContextThread;

		public static Func<ParameterInfo, Type> m_RecordThread;

		internal string FillContext(FieldInfo f)
		{
			return f.Name;
		}

		internal string WriteContext(PropertyInfo p)
		{
			return p.Name;
		}

		internal bool ForgotContext(object a)
		{
			return a != null;
		}

		internal Type StopContext(object a)
		{
			return a.GetType();
		}

		internal Type CheckContext(ParameterInfo p)
		{
			return p.ParameterType;
		}
	}

	internal static readonly Dictionary<Type, TypeReflectionData> reflectionDataCache = new Dictionary<Type, TypeReflectionData>();

	internal readonly object target;

	internal readonly Type targetType;

	internal readonly TypeReflectionData reflectionData;

	internal ObjectReflector(object key)
	{
		target = key;
		targetType = key.GetType();
		if (reflectionDataCache.TryGetValue(targetType, out reflectionData))
		{
			return;
		}
		MemberInfo[] members = targetType.GetMembers(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		Dictionary<string, FieldInfo> fields = members.OfType<FieldInfo>().ToDictionary((FieldInfo f) => f.Name);
		Dictionary<string, PropertyInfo> properties = members.OfType<PropertyInfo>().ToDictionary((PropertyInfo p) => p.Name);
		Dictionary<string, List<MethodInfo>> dictionary = new Dictionary<string, List<MethodInfo>>();
		foreach (MethodInfo item in members.OfType<MethodInfo>())
		{
			if (!dictionary.TryGetValue(item.Name, out var value))
			{
				value = new List<MethodInfo>();
				dictionary.Add(item.Name, value);
			}
			value.Add(item);
		}
		reflectionData = new TypeReflectionData
		{
			members = members,
			fields = fields,
			properties = properties,
			methods = dictionary
		};
		reflectionDataCache.Add(targetType, reflectionData);
	}

	[SpecialName]
	public object GetMemberValue(string init)
	{
		if (!TryGetMemberValue(init, out var attr))
		{
			Debug.LogError("Member " + init + " not found in " + targetType.Name);
			return null;
		}
		return attr;
	}

	[SpecialName]
	public void SetMemberValue(string ident, object cfg)
	{
		if (!TrySetMemberValue(ident, cfg))
		{
			Debug.LogError("Member " + ident + " not found in " + targetType.Name);
		}
	}

	public bool TryGetMemberValue(string v, out object attr)
	{
		if (reflectionData.fields.TryGetValue(v, out var value))
		{
			attr = value.GetValue(target);
			return true;
		}
		if (reflectionData.properties.TryGetValue(v, out var value2))
		{
			attr = value2.GetValue(target);
			return true;
		}
		if (reflectionData.methods.ContainsKey(v))
		{
			attr = InvokeMethod(v);
			return true;
		}
		attr = null;
		return false;
	}

	public bool TrySetMemberValue(string first, object cust)
	{
		if (!reflectionData.fields.TryGetValue(first, out var value))
		{
			if (!reflectionData.properties.TryGetValue(first, out var value2))
			{
				return false;
			}
			value2.SetValue(target, cust);
			return true;
		}
		value.SetValue(target, cust);
		return true;
	}

	internal object InvokeMethod(string ident, params object[] args)
	{
		return InvokeMethodInternal(ident, null, args);
	}

	internal T InvokeMethod<T>(string def, params object[] args)
	{
		return (T)InvokeMethodInternal(def, typeof(T), args);
	}

	private object InvokeMethodInternal(string last, Type pol, params object[] args)
	{
		if (reflectionData.methods.TryGetValue(last, out var value))
		{
			if (value.Count == 1)
			{
				return value[0].Invoke(target, args);
			}
			if (TryFilterByParameterCount(value, args.Length, out var c))
			{
				return c[0].Invoke(target, args);
			}
			if (TryFilterByParameterTypes(c, (from a in args
				where a != null
				select a.GetType()).ToArray(), out var control))
			{
				return control[0].Invoke(target, args);
			}
			if (pol != null && TryFilterByReturnType(control, pol, out var c2))
			{
				return c2[0].Invoke(target, args);
			}
			Debug.LogError("Multiple methods named " + last + " found in " + targetType.Name);
		}
		else
		{
			Debug.LogError("Method " + last + " not found in " + targetType.Name);
		}
		return null;
	}

	private static bool TryFilterByParameterCount(IEnumerable<MethodInfo> info, int cust_counter, out MethodInfo[] c)
	{
		c = null;
		if (info == null)
		{
			return false;
		}
		c = info.Where((MethodInfo m) => m.GetParameters().Length == cust_counter).ToArray();
		return c.Length == 1;
	}

	private static bool TryFilterByParameterTypes(IEnumerable<MethodInfo> res, Type[] pol, out MethodInfo[] control)
	{
		control = null;
		if (res != null)
		{
			control = res.Where((MethodInfo m) => !pol.Except(m.GetParameters().Select(_003C_003Ec._QueueThread.CheckContext)).Any()).ToArray();
			return control.Length == 1;
		}
		return false;
	}

	private static bool TryFilterByReturnType(IEnumerable<MethodInfo> asset, Type cont, out MethodInfo[] c)
	{
		c = null;
		if (asset != null)
		{
			c = asset.Where((MethodInfo m) => m.ReturnType == cont).ToArray();
			return c.Length == 1;
		}
		return false;
	}
}
