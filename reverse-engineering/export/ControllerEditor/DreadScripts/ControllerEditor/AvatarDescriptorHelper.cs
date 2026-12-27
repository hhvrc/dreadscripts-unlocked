using System;
using System.Linq;
using System.Runtime.CompilerServices;
using UnityEditor;
using UnityEngine;
using VRC.SDK3.Avatars.Components;

namespace DreadScripts.ControllerEditor;

internal static class AvatarDescriptorHelper
{
	internal static VRCAvatarDescriptor[] selectedAvatars = new VRCAvatarDescriptor[1];

	internal static bool[] isHumanoid = new bool[1];

	internal static bool[] hasActionLayerBug = new bool[1];

	internal static VRCAvatarDescriptor[] sceneAvatars;

	internal static Action<int> onAvatarChanged;

	[SpecialName]
	public static VRCAvatarDescriptor Avatar()
	{
		return selectedAvatars[0];
	}

	[SpecialName]
	public static void Avatar(VRCAvatarDescriptor res)
	{
		selectedAvatars[0] = res;
	}

	public static void RefreshAvatars(Func<VRCAvatarDescriptor, bool> reference = null, Action cont = null)
	{
		for (int i = 0; i < selectedAvatars.Length; i++)
		{
			VRCAvatarDescriptor vRCAvatarDescriptor = selectedAvatars[i];
			if (vRCAvatarDescriptor != null && !vRCAvatarDescriptor.gameObject.activeInHierarchy)
			{
				selectedAvatars[i] = null;
			}
		}
		bool flag = false;
		sceneAvatars = UnityEngine.Object.FindObjectsOfType<VRCAvatarDescriptor>();
		if (sceneAvatars.Length == 0)
		{
			return;
		}
		for (int j = 0; j < selectedAvatars.Length; j++)
		{
			if (selectedAvatars[j] != null)
			{
				continue;
			}
			if (reference != null)
			{
				selectedAvatars[j] = sceneAvatars.FirstOrDefault(reference);
				flag |= (bool)selectedAvatars[j];
			}
			if (!selectedAvatars[j])
			{
				selectedAvatars[j] = sceneAvatars.FirstOrDefault((VRCAvatarDescriptor a) => !selectedAvatars.Contains(a));
				flag |= (bool)selectedAvatars[j];
			}
		}
		if (flag)
		{
			cont?.Invoke();
			onAvatarChanged?.Invoke(0);
		}
	}

	public static bool RefreshIssues(int version_res = 0, bool isconnection = true, bool fieldinstall = true)
	{
		if ((bool)selectedAvatars[version_res])
		{
			isHumanoid[version_res] = selectedAvatars[version_res].IsHumanoid();
			hasActionLayerBug[version_res] = selectedAvatars[version_res].baseAnimationLayers.Length > 3 && selectedAvatars[version_res].baseAnimationLayers[3].type == selectedAvatars[version_res].baseAnimationLayers[4].type;
			if (fieldinstall && hasActionLayerBug[version_res])
			{
				return true;
			}
			if (!isconnection)
			{
				return false;
			}
			return !isHumanoid[version_res];
		}
		return false;
	}

	public static bool DrawAvatarSelector(int res = 0, bool addb = true, bool includec = true, string pred2 = "Avatar", string spec3 = "The Targeted VRCAvatar", Action pred4 = null)
	{
		selectedAvatars[res] = DrawAvatarPopup(res, pred2, spec3, pred4);
		if (!selectedAvatars[res])
		{
			return false;
		}
		return DrawWarnings(res, addb, includec);
	}

	public static VRCAvatarDescriptor DrawAvatarPopup(int v = 0, string ord = "Avatar", string res = "The Targeted VRCAvatar", Action res2 = null)
	{
		using (new GUILayout.HorizontalScope())
		{
			GUIContent label = new GUIContent(ord, res);
			if (sceneAvatars != null && sceneAvatars.Length != 0)
			{
				using EditorGUI.ChangeCheckScope changeCheckScope = new EditorGUI.ChangeCheckScope();
				int num = EditorGUILayout.Popup(label, (!selectedAvatars[v]) ? (-1) : Array.IndexOf(sceneAvatars, selectedAvatars[v]), (from x in sceneAvatars
					where x
					select x.name).ToArray());
				if (changeCheckScope.changed)
				{
					selectedAvatars[v] = sceneAvatars[num];
					EditorGUIUtility.PingObject(selectedAvatars[v]);
					res2?.Invoke();
					onAvatarChanged?.Invoke(v);
				}
			}
			else
			{
				EditorGUILayout.LabelField(label, new GUIContent("No Avatar Descriptors Found"));
			}
		}
		return selectedAvatars[v];
	}

	private static bool DrawWarnings(int idx_def = 0, bool testsecond = true, bool allowpool = true)
	{
		if (allowpool && DrawActionLayerWarning(idx_def))
		{
			return true;
		}
		if (testsecond)
		{
			return DrawHumanoidWarning(idx_def);
		}
		return false;
	}

	private static bool DrawActionLayerWarning(int flagsv = 0)
	{
		VRCAvatarDescriptor vRCAvatarDescriptor = selectedAvatars[flagsv];
		if (!vRCAvatarDescriptor)
		{
			return false;
		}
		VRCAvatarDescriptor.CustomAnimLayer[] baseAnimationLayers = vRCAvatarDescriptor.baseAnimationLayers;
		if (baseAnimationLayers.Length <= 3)
		{
			return false;
		}
		if (baseAnimationLayers[3].type == baseAnimationLayers[4].type)
		{
			EditorGUILayout.HelpBox("Your Avatar's Action playable layer is set as FX. This is an uncommon bug.", MessageType.Error);
			if (EditorUtils.Button("Fix"))
			{
				vRCAvatarDescriptor.baseAnimationLayers[3].type = VRCAvatarDescriptor.AnimLayerType.Action;
				EditorUtility.SetDirty(vRCAvatarDescriptor);
			}
			return true;
		}
		return false;
	}

	private static bool DrawHumanoidWarning(int setup = 0)
	{
		if ((bool)selectedAvatars[setup])
		{
			if (isHumanoid[setup])
			{
				return false;
			}
			EditorGUILayout.HelpBox("Your Avatar's descriptor is set as Non-Humanoid! Please make sure that your Avatar's rig is Humanoid.", MessageType.Error);
			return true;
		}
		return false;
	}

	public static bool IsHumanoid(this VRCAvatarDescriptor def)
	{
		return def.baseAnimationLayers.Length > 3;
	}
}
