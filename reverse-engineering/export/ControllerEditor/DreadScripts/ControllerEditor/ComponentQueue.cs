using System;
using System.Linq;
using System.Runtime.CompilerServices;
using UnityEditor;
using UnityEngine;

namespace DreadScripts.ControllerEditor;

internal class ComponentQueue
{
	private GameObject gameObject;

	public Component[] components;

	public int componentIndex = -1;

	public UnityEngine.Object target;

	public Type targetType;

	public string[] propertyNames;

	public int propertyIndex;

	public float value = 1f;

	internal static readonly Type[] toggleableTypes = new Type[3]
	{
		typeof(GameObject),
		typeof(Behaviour),
		typeof(Renderer)
	};

	[SpecialName]
	public bool IsValid()
	{
		if (!gameObject || componentIndex >= components.Length)
		{
			return false;
		}
		return propertyIndex < propertyNames.Length;
	}

	[SpecialName]
	public bool IsOn()
	{
		return value > 0f;
	}

	[SpecialName]
	internal GameObject GameObject()
	{
		return gameObject;
	}

	[SpecialName]
	internal void GameObject(GameObject def)
	{
		if (gameObject != def)
		{
			gameObject = def;
			Refresh();
		}
	}

	[SpecialName]
	public int ComponentIndex()
	{
		return componentIndex;
	}

	[SpecialName]
	public void ComponentIndex(int param)
	{
		if (componentIndex != param)
		{
			componentIndex = param;
			WrapComponentIndex();
			UpdateTarget();
		}
	}

	[SpecialName]
	public string PropertyName()
	{
		if (propertyNames.Any() && propertyIndex < propertyNames.Length)
		{
			return propertyNames[propertyIndex];
		}
		return string.Empty;
	}

	public ComponentQueue()
	{
		propertyNames = Array.Empty<string>();
		components = Array.Empty<Component>();
	}

	public ComponentQueue(GameObject def)
	{
		GameObject(def);
		value = (def.activeSelf ? 1 : 0);
		RefreshComponents();
		UpdateTarget();
	}

	public void Next(bool hasparam)
	{
		do
		{
			int param = ComponentIndex() + 1;
			ComponentIndex(param);
		}
		while (hasparam && !IsToggleable());
	}

	public void Previous(bool isreference)
	{
		do
		{
			int param = ComponentIndex() - 1;
			ComponentIndex(param);
		}
		while (isreference && !IsToggleable());
	}

	private void Refresh()
	{
		RefreshComponents();
		if (!gameObject)
		{
			UpdateTarget();
			return;
		}
		int num = 0;
		while (true)
		{
			if (num < components.Length)
			{
				if (components[num].GetType() == targetType)
				{
					break;
				}
				num++;
				continue;
			}
			componentIndex = -1;
			UpdateTarget();
			return;
		}
		ComponentIndex(num);
		UpdateTarget();
	}

	private void RefreshComponents()
	{
		components = ((!GameObject()) ? Array.Empty<Component>() : GameObject().GetComponents<Component>());
	}

	private void WrapComponentIndex()
	{
		if (components == null || componentIndex >= components.Length)
		{
			RefreshComponents();
		}
		if (componentIndex < components.Length)
		{
			if (componentIndex < -1)
			{
				componentIndex = components.Length - 1;
			}
		}
		else
		{
			componentIndex = -1;
		}
	}

	private void UpdateTarget()
	{
		target = ((!GameObject()) ? null : ((ComponentIndex() == -1) ? ((UnityEngine.Object)GameObject()) : ((UnityEngine.Object)components[ComponentIndex()])));
		Type type = targetType;
		targetType = ((!target) ? null : target.GetType());
		if (!target || type == targetType)
		{
			return;
		}
		string m_SystemProperty;
		if (propertyNames != null && propertyIndex < propertyNames.Length && ComponentIndex() != -1)
		{
			m_SystemProperty = propertyNames[propertyIndex];
			ComputePage();
			if (propertyNames.Length != 0 && !ConcatPage())
			{
				m_SystemProperty = ((m_SystemProperty == "m_IsActive") ? "m_Enabled" : ((m_SystemProperty == "m_Enabled") ? "m_IsActive" : string.Empty));
				if (!ConcatPage())
				{
					propertyIndex = 0;
				}
			}
		}
		else
		{
			ComputePage();
		}
		void ComputePage()
		{
			if (ComponentIndex() == -1)
			{
				propertyNames = new string[1] { "m_IsActive" };
			}
			else
			{
				propertyNames = (from b in AnimationUtility.GetAnimatableBindings(GameObject(), GameObject())
					where b.type == targetType
					select b.propertyName into s
					orderby s
					select s).ToArray();
			}
			if (propertyIndex >= propertyNames.Length)
			{
				propertyIndex = Mathf.Max(0, propertyNames.Length - 1);
			}
		}
		bool ConcatPage()
		{
			int num = propertyNames.FindIndex((string s) => s == m_SystemProperty);
			if (num >= 0)
			{
				propertyIndex = num;
				return true;
			}
			return false;
		}
	}

	[SpecialName]
	private bool IsToggleable()
	{
		return toggleableTypes.Any((Type i) => targetType.Is(i));
	}

	[CompilerGenerated]
	private bool IsToggleable(Type i)
	{
		return targetType.Is(i);
	}
}
