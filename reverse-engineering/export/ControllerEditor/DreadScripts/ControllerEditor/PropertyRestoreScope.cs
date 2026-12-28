using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace DreadScripts.ControllerEditor;

internal sealed class PropertyRestoreScope : IDisposable
{
	internal readonly ObjectReflector reflector;

	internal readonly Dictionary<string, object> savedValues;

	internal readonly bool logMissingMembers;

	internal bool restoreOnDispose = true;

	public PropertyRestoreScope(object config, params string[] valuesToRestore)
		: this(config, iscfg: true, valuesToRestore)
	{
	}

	public PropertyRestoreScope(object info, bool iscfg, params string[] valuesToRestore)
	{
		PropertyRestoreScope _IteratorThread = this;
		logMissingMembers = iscfg;
		reflector = new ObjectReflector(info);
		savedValues = valuesToRestore.ToDictionary((string s) => s, delegate(string s)
		{
			object attr;
			if (iscfg)
			{
				attr = _IteratorThread.reflector.GetMemberValue(s);
			}
			else
			{
				_IteratorThread.reflector.TryGetMemberValue(s, out attr);
			}
			if (attr == null)
			{
				return (object)null;
			}
			Type type = attr.GetType();
			if (type.IsGenericType)
			{
				Type genericTypeDefinition = type.GetGenericTypeDefinition();
				if (!(genericTypeDefinition == typeof(List<>)) && !(genericTypeDefinition == typeof(Array)))
				{
					return attr;
				}
				Type type2 = type.GetGenericArguments().Single();
				IEnumerable<object> enumerable = ((IEnumerable)attr).Cast<object>();
				return genericTypeDefinition.MakeGenericType(type2).GetConstructor(new Type[1] { typeof(IEnumerable<>).MakeGenericType(type2) }).Invoke(new object[1] { enumerable });
			}
			return attr;
		});
	}

	public void Dispose()
	{
		if (!restoreOnDispose)
		{
			return;
		}
		if (!logMissingMembers)
		{
			foreach (KeyValuePair<string, object> savedValue in savedValues)
			{
				reflector.TrySetMemberValue(savedValue.Key, savedValue.Value);
			}
			return;
		}
		foreach (KeyValuePair<string, object> savedValue2 in savedValues)
		{
			reflector.SetMemberValue(savedValue2.Key, savedValue2.Value);
		}
	}
}
