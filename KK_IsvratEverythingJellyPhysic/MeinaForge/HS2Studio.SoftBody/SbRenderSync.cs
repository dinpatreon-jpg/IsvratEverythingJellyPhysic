using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace HS2Studio.SoftBody;

internal static class SbRenderSync
{
	private static readonly Dictionary<SkinnedMeshRenderer, SkinnedMeshRenderer> shadows = new Dictionary<SkinnedMeshRenderer, SkinnedMeshRenderer>();

	internal static void Init(Harmony harmony)
	{
		Type type = AccessTools.TypeByName("ClothingHelper.BodyShadowProxy");
		if (type != null && AccessTools.Field(type, "_bodySmr") != null && AccessTools.Field(type, "_proxySmr") != null)
		{
			MethodInfo methodInfo = AccessTools.Method(type, "Init");
			MethodInfo methodInfo2 = AccessTools.Method(type, "LateUpdate");
			MethodInfo methodInfo3 = AccessTools.Method(type, "OnDestroy");
			if (methodInfo != null && methodInfo2 != null && methodInfo3 != null)
			{
				HarmonyMethod postfix = new HarmonyMethod(typeof(SbRenderSync), "AfterUpdate");
				harmony.Patch(methodInfo, null, postfix);
				harmony.Patch(methodInfo2, null, postfix);
				harmony.Patch(methodInfo3, new HarmonyMethod(typeof(SbRenderSync), "BeforeDestroy"));
				SbMain.Log.LogInfo("[SoftBody] ClothingHelper shadow geometry synchronization enabled");
			}
		}
	}

	private static void AfterUpdate(SkinnedMeshRenderer ____bodySmr, SkinnedMeshRenderer ____proxySmr)
	{
		// 1.0.14: only for a body this plugin deforms (it has its original
		// captured); every other character's proxy is left alone.
		if (!(____bodySmr == null) && !(____proxySmr == null) && SbSoft.GetOriginal(____bodySmr) != null)
		{
			SkinnedMeshRenderer value;
			bool forceSkinBinding = !shadows.TryGetValue(____bodySmr, out value) || value != ____proxySmr;
			shadows[____bodySmr] = ____proxySmr;
			SyncForBody(____bodySmr, forceSkinBinding);
		}
	}

	private static void BeforeDestroy(SkinnedMeshRenderer ____bodySmr, SkinnedMeshRenderer ____proxySmr)
	{
		if ((object)____bodySmr != null && shadows.TryGetValue(____bodySmr, out var value) && value == ____proxySmr)
		{
			shadows.Remove(____bodySmr);
		}
	}

	internal static void SyncForBody(SkinnedMeshRenderer body, bool forceSkinBinding = false)
	{
		if (!(body == null) && shadows.TryGetValue(body, out var value))
		{
			if (value == null)
			{
				shadows.Remove(body);
			}
			else if (forceSkinBinding || value.sharedMesh != body.sharedMesh)
			{
				value.sharedMesh = body.sharedMesh;
				value.bones = body.bones;
				value.rootBone = body.rootBone;
				value.quality = body.quality;
				value.skinnedMotionVectors = body.skinnedMotionVectors;
				value.localBounds = body.localBounds;
			}
		}
	}
}
