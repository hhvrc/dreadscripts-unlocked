using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.Animations;

namespace DreadScripts.ControllerEditor;

[Serializable]
internal struct AxisControlSettings
{
	[SerializeField]
	public Axis axis;

	[SerializeField]
	public OptionState state;

	[SerializeField]
	public OrientationState orientation;

	public static AxisControlSettings allowed = new AxisControlSettings(Axis.X | Axis.Y | Axis.Z, OptionState.Allowed, OrientationState.Both);

	public static AxisControlSettings forced = new AxisControlSettings(OptionState.Forced);

	public static AxisControlSettings off = new AxisControlSettings(OptionState.Off);

	internal static object CompareDecorator;

	public AxisControlSettings(OptionState init)
		: this(Axis.X | Axis.Y | Axis.Z, init)
	{
	}

	public AxisControlSettings(OrientationState item)
		: this(Axis.X | Axis.Y | Axis.Z, OptionState.Allowed, item)
	{
	}

	public AxisControlSettings(OptionState last, OrientationState counter)
		: this(Axis.X | Axis.Y | Axis.Z, last, counter)
	{
	}

	public AxisControlSettings(Axis task = Axis.X | Axis.Y | Axis.Z, OptionState cust = OptionState.Allowed, OrientationState util = OrientationState.Both)
	{
		axis = task;
		state = cust;
		orientation = util;
	}

	public bool IsEnabled(bool islast)
	{
		if (axis <= Axis.None || state <= OptionState.Off)
		{
			return false;
		}
		if (state == OptionState.Forced)
		{
			return true;
		}
		return state == OptionState.Allowed && islast;
	}

	public PivotRotation ResolvePivotRotation(PivotRotation instance)
	{
		return orientation switch
		{
			OrientationState.Global => PivotRotation.Global,
			OrientationState.Local => PivotRotation.Local,
			_ => instance,
		};
	}

	internal static bool PublishDecorator()
	{
		return CompareDecorator == null;
	}
}
