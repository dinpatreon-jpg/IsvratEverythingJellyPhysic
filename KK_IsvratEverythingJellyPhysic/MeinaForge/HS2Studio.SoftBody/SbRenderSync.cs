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
		Type type = FindProxyType();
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

	/// <summary>ClothingHelper's proxy type, by name, in the assemblies of
	/// the loaded BepInEx plugins. Not a scan of every type of every
	/// assembly: that makes HarmonyX log warnings about unrelated ones.</summary>
	private static Type FindProxyType()
	{
		foreach (BepInEx.PluginInfo info in BepInEx.Bootstrap.Chainloader.PluginInfos.Values)
		{
			if (info == null || info.Instance == null)
			{
				continue;
			}
			Type type = info.Instance.GetType().Assembly.GetType("ClothingHelper.BodyShadowProxy", throwOnError: false);
			if (type != null)
			{
				return type;
			}
		}
		return null;
	}

	private static void AfterUpdate(SkinnedMeshRenderer ____bodySmr, SkinnedMeshRenderer ____proxySmr)
	{
		// Only for a body this plugin deforms (it has its original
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
		// Studio Soft Body's copy on the body: its mesh, not handed on.
		if (!(body == null) && shadows.TryGetValue(body, out var value) && !SbStudioSoftBody.IsTheirs(body.sharedMesh))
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
