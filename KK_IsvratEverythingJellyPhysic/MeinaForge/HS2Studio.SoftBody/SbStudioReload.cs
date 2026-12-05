using System;
using System.Reflection;
using HarmonyLib;
using Studio;

namespace HS2Studio.SoftBody;

internal static class SbStudioReload
{
	internal static void Init(Harmony harmony)
	{
		MethodInfo methodInfo = AccessTools.Method(typeof(OCIChar), "ChangeChara", new Type[1] { typeof(string) });
		if (methodInfo != null)
		{
			harmony.Patch(methodInfo, new HarmonyMethod(typeof(SbStudioReload), "BeforeChange"), null, null, new HarmonyMethod(typeof(SbStudioReload), "AfterChange"), null);
		}
	}

	private static void BeforeChange(OCIChar __instance, out SbChara __state)
	{
		__state = ((__instance.charInfo != null) ? __instance.charInfo.GetComponent<SbChara>() : null);
		if (__state != null)
		{
			__state.PreserveAppearanceSettings = true;
		}
	}

	private static Exception AfterChange(Exception __exception, SbChara __state)
	{
		if (__exception != null && __state != null)
		{
			__state.PreserveAppearanceSettings = false;
		}
		return __exception;
	}
}
