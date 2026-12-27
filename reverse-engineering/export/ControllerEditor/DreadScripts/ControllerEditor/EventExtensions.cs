using UnityEngine;

namespace DreadScripts.ControllerEditor;

internal static class EventExtensions
{
	internal static EventWrapper InRect(this EventWrapper item, Rect connection = default(Rect))
	{
		if (item.isValid)
		{
			if (connection == default(Rect))
			{
				connection = GUILayoutUtility.GetLastRect();
			}
			item.isValid = connection.Contains(item.currentEvent.mousePosition);
			return item;
		}
		return item;
	}

	internal static EventWrapper IsContextClick(this EventWrapper key)
	{
		if (key.isValid)
		{
			key.isValid = key.currentEvent.type == EventType.ContextClick;
			return key;
		}
		return key;
	}

	internal static EventWrapper IsMouseDown(this EventWrapper config)
	{
		if (config.isValid)
		{
			config.isValid = config.currentEvent.type == EventType.MouseDown;
			return config;
		}
		return config;
	}

	internal static EventWrapper IsMouseUp(this EventWrapper item)
	{
		if (item.isValid)
		{
			item.isValid = item.currentEvent.type == EventType.MouseUp;
			return item;
		}
		return item;
	}

	internal static EventWrapper IsLeftButton(this EventWrapper first)
	{
		if (first.isValid)
		{
			first.isValid = first.currentEvent.button == 0;
			return first;
		}
		return first;
	}

	internal static EventWrapper IsRightButton(this EventWrapper res)
	{
		if (res.isValid)
		{
			res.isValid = res.currentEvent.button == 1;
			return res;
		}
		return res;
	}

	internal static EventWrapper IsDoubleClick(this EventWrapper def)
	{
		if (!def.isValid)
		{
			return def;
		}
		def.isValid = def.currentEvent.clickCount == 2;
		return def;
	}
}
