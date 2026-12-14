using System;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;

namespace HS2Studio.SoftBody;

internal static class SbCloth
{
	private sealed class RebindState
	{
		internal float[] Seen;

		internal float[] Pending;

		internal float WindowStart = -1f;

		internal int Count;

		internal bool Held;
	}

	private static readonly Dictionary<SbChara, HashSet<SkinnedMeshRenderer>> _trackedByOwner = new Dictionary<SbChara, HashSet<SkinnedMeshRenderer>>();

	private static readonly HashSet<SkinnedMeshRenderer> _clothScratchSet = new HashSet<SkinnedMeshRenderer>();

	private static readonly Dictionary<SkinnedMeshRenderer, int> _pendingSignature = new Dictionary<SkinnedMeshRenderer, int>();
    private static readonly Dictionary<SkinnedMeshRenderer, RebindState> _rebind = new Dictionary<SkinnedMeshRenderer, RebindState>();

	internal static void SyncForCharacter(SbChara owner, ChaControl cc, bool waitUntilSettled = false)
	{
		if (owner == null || cc == null)
		{
			return;
		}
		if (!_trackedByOwner.TryGetValue(owner, out var value))
		{
			value = new HashSet<SkinnedMeshRenderer>();
			_trackedByOwner[owner] = value;
		}
		List<SkinnedMeshRenderer> list = null;
		foreach (SkinnedMeshRenderer item in value)
		{
			if (item != null && SbSoft.CheckTopologyChanged(item))
			{
				if (list == null)
				{
					list = new List<SkinnedMeshRenderer>();
				}
				list.Add(item);
			}
		}
		if (list != null)
		{
			foreach (SkinnedMeshRenderer item2 in list)
			{
				value.Remove(item2);
				SbSkin.ReleaseRegionsForSmr(item2);
			}
		}
		HashSet<SkinnedMeshRenderer> hashSet = CollectClothSmrs(cc);
		List<SkinnedMeshRenderer> list2 = null;
		foreach (SkinnedMeshRenderer item3 in value)
		{
			if (item3 == null || !hashSet.Contains(item3))
			{
				if (list2 == null)
				{
					list2 = new List<SkinnedMeshRenderer>();
				}
				list2.Add(item3);
			}
		}
		if (list2 != null)
		{
			foreach (SkinnedMeshRenderer item4 in list2)
			{
				value.Remove(item4);
				owner.ClothSmrs.Remove(item4);
				SbSkin.ReleaseRegionsForSmr(item4);
				if (item4 != null)
				{
					SbMain.Log.LogInfo("[SoftBody][ClothFollow] " + item4.name + " garment put on/off or swap detected. Follow released");
				}
			}
		}
		if (waitUntilSettled)
		{
			RebindChangedShapes(owner, value);
		}
		foreach (SkinnedMeshRenderer item5 in hashSet)
		{
			if (!(item5 == null) && !value.Contains(item5) && item5.enabled && item5.gameObject.activeInHierarchy && (!waitUntilSettled || IsSettled(item5)))
			{
				SbClothBuildResult num = BuildAndLog(owner, item5, null);
				if (num == SbClothBuildResult.NotApplicable)
				{
					SbMain.LogDetail("[SoftBody][ClothFollow] " + item5.name + " skipped (judged as a garment without a Mune/Siri region. Not retried)");
				}
				if (num != SbClothBuildResult.Failed)
				{
					value.Add(item5);
				}
			}
		}
	}

	private static SbClothBuildResult BuildAndLog(SbChara owner, SkinnedMeshRenderer smr, string reason)
	{
		Stopwatch stopwatch = Stopwatch.StartNew();
		double num = 0.0;
		SbSkin.ClothBuildCaptureMs = 0.0;
		SbSkin.ClothBuildPhases = null;
		SbSkin.ClothRegisterPhases = null;
		SbClothBuildResult sbClothBuildResult;
		try
		{
			sbClothBuildResult = owner.BuildClothFor(smr);
		}
		finally
		{
			num = stopwatch.Elapsed.TotalMilliseconds;
			SbSkin.FinalizeClothRegistration(smr);
		}
		if (sbClothBuildResult == SbClothBuildResult.Applied)
		{
			SbSkin.SetClothSlot(smr, SbGame.ClothSlot(owner.ChaControl, smr));
		}
		double totalMilliseconds = stopwatch.Elapsed.TotalMilliseconds;
		if (totalMilliseconds >= 20.0 || reason != null)
		{
			SbMain.LogDetail("[SoftBody][ClothFollow] " + smr.name + ((reason != null) ? (" " + reason) : "") + " build time " + totalMilliseconds.ToString("F0") + "ms (capture=" + SbSkin.ClothBuildCaptureMs.ToString("F0") + " build=" + num.ToString("F0") + " register=" + (totalMilliseconds - num).ToString("F0") + ((SbSkin.ClothBuildPhases != null) ? (" | field: " + SbSkin.ClothBuildPhases) : "") + ((SbSkin.ClothRegisterPhases != null) ? (" | register: " + SbSkin.ClothRegisterPhases) : "") + ")");
		}
		return sbClothBuildResult;
	}

	private static bool IsSettled(SkinnedMeshRenderer smr)
	{
		int num = ((smr.sharedMesh != null) ? smr.sharedMesh.GetInstanceID() : 0);
		Transform[] bones = smr.bones;
		if (bones != null)
		{
			for (int i = 0; i < bones.Length; i++)
			{
				num = num * 31 + ((bones[i] != null) ? bones[i].GetInstanceID() : 0);
			}
		}
		if (_pendingSignature.TryGetValue(smr, out var value) && value == num)
		{
			_pendingSignature.Remove(smr);
			return true;
		}
		if (_pendingSignature.Count > 64)
		{
			_pendingSignature.Clear();
		}
		_pendingSignature[smr] = num;
		return false;
	}

	private static HashSet<SkinnedMeshRenderer> CollectClothSmrs(ChaControl cc)
	{
		_clothScratchSet.Clear();
		SbGame.CollectClothes(cc, _clothScratchSet);
		return _clothScratchSet;
	}

    internal static void ReleaseForCharacter(SbChara owner)
	{
		if (owner == null || !_trackedByOwner.TryGetValue(owner, out var value))
		{
			return;
		}
		foreach (SkinnedMeshRenderer item in value)
		{
			SbSkin.ReleaseRegionsForSmr(item);
			SbSoft.ReleaseAllForSmr(item);
		}
		_trackedByOwner.Remove(owner);
		owner.ClothSmrs.Clear();
	}

	private static void RebindChangedShapes(SbChara owner, HashSet<SkinnedMeshRenderer> tracked)
	{
		List<SkinnedMeshRenderer> list = null;
		foreach (SkinnedMeshRenderer item in tracked)
		{
			if (item == null || !item.enabled || !item.gameObject.activeInHierarchy)
			{
				continue;
			}
			SbOriginalMeshData original = SbSoft.GetOriginal(item);
			if (original == null || SbSoft.IsForeignMeshInstance(item, original))
			{
				continue;
			}
			if (SbSoft.TakeSettledEdit(item))
			{
				// Another plugin reshaped the garment where it follows the
				// flesh (SbSoft.UseSource): bound again on the new shape.
				SbSkin.JoinPipelinedJobs();
				SbClothBuildResult edited = SbClothBuildResult.Failed;
				if (SbSkin.ClearClothRegionsForRebind(owner, item))
				{
					try
					{
						edited = BuildAndLog(owner, item, "rebind after another plugin reshaped it");
					}
					catch (Exception ex2)
					{
						SbMain.Log.LogInfo("[SoftBody][ClothFollow] " + item.name + " exception while rebinding. Restoring the original mesh and rebuilding: " + ex2);
						edited = SbClothBuildResult.Failed;
					}
					if (edited == SbClothBuildResult.Applied)
					{
						continue;
					}
					SbSkin.ReleaseRegionsForSmr(item);
					owner.ClothSmrs.Remove(item);
				}
				if (edited == SbClothBuildResult.Failed)
				{
					if (list == null)
					{
						list = new List<SkinnedMeshRenderer>();
					}
					list.Add(item);
				}
				continue;
			}
			if (original.BlendWeights == null)
			{
				continue;
			}
			Mesh mesh = ((original.SharedOriginalRef != null) ? original.SharedOriginalRef : item.sharedMesh);
			if (mesh == null || mesh.blendShapeCount != original.BlendWeights.Length || !ChangedAndSettled(item, original.BlendWeights, out var st))
			{
				continue;
			}
			float unscaledTime = Time.unscaledTime;
			if (st.WindowStart < 0f || unscaledTime - st.WindowStart > 10f)
			{
				st.WindowStart = unscaledTime;
				st.Count = 0;
				st.Held = false;
			}
			if (st.Count >= 3)
			{
				if (!st.Held)
				{
					SbMain.Log.LogInfo("[SoftBody][ClothFollow] " + item.name + " blend shape weights changed too often (window=" + 10f.ToString("F0") + "s, count>" + 3 + "). Keeping the current binding meanwhile (rebind once it settles)");
				}
				st.Held = true;
				continue;
			}
			int nonZeroBlendShapes;
			float[] weights;
			Vector3[] array = SbSoft.BlendedVertices(item, mesh, original.BaseVertices, out nonZeroBlendShapes, out weights);
			st.Pending = null;
			if (SameVertices(array, original.Vertices))
			{
				original.BlendWeights = weights;
				continue;
			}
			st.Count++;
			SbSkin.JoinPipelinedJobs();
			original.Vertices = ((nonZeroBlendShapes > 0) ? array : original.BaseVertices);
			original.BlendWeights = weights;
			if (!SbSkin.ClearClothRegionsForRebind(owner, item))
			{
				if (list == null)
				{
					list = new List<SkinnedMeshRenderer>();
				}
				list.Add(item);
				continue;
			}
			SbClothBuildResult sbClothBuildResult;
			try
			{
				sbClothBuildResult = BuildAndLog(owner, item, "rebind after blend shape weight change");
			}
			catch (Exception ex)
			{
				SbMain.Log.LogInfo("[SoftBody][ClothFollow] " + item.name + " exception while rebinding. Restoring the original mesh and rebuilding: " + ex);
				sbClothBuildResult = SbClothBuildResult.Failed;
			}
			if (sbClothBuildResult == SbClothBuildResult.Applied)
			{
				continue;
			}
			SbSkin.ReleaseRegionsForSmr(item);
			owner.ClothSmrs.Remove(item);
			if (sbClothBuildResult == SbClothBuildResult.Failed)
			{
				if (list == null)
				{
					list = new List<SkinnedMeshRenderer>();
				}
				list.Add(item);
			}
		}
		if (list != null)
		{
			foreach (SkinnedMeshRenderer item2 in list)
			{
				tracked.Remove(item2);
			}
		}
		if (_rebind.Count <= 64)
		{
			return;
		}
		List<SkinnedMeshRenderer> list2 = new List<SkinnedMeshRenderer>();
		foreach (KeyValuePair<SkinnedMeshRenderer, RebindState> item3 in _rebind)
		{
			if (item3.Key == null)
			{
				list2.Add(item3.Key);
			}
		}
		foreach (SkinnedMeshRenderer item4 in list2)
		{
			_rebind.Remove(item4);
		}
	}

	private static bool ChangedAndSettled(SkinnedMeshRenderer smr, float[] captured, out RebindState st)
	{
		if (!_rebind.TryGetValue(smr, out st))
		{
			st = new RebindState();
			_rebind[smr] = st;
		}
		int num = captured.Length;
		if (st.Seen == null || st.Seen.Length != num)
		{
			st.Seen = new float[num];
		}
		bool flag = false;
		for (int i = 0; i < num; i++)
		{
			st.Seen[i] = smr.GetBlendShapeWeight(i);
			flag |= st.Seen[i] != captured[i];
		}
		if (!flag)
		{
			st.Pending = null;
			return false;
		}
		if (st.Pending != null && SameWeights(st.Pending, st.Seen))
		{
			return true;
		}
		st.Pending = (float[])st.Seen.Clone();
		return false;
	}

	private static bool SameWeights(float[] a, float[] b)
	{
		for (int i = 0; i < a.Length; i++)
		{
			if (a[i] != b[i])
			{
				return false;
			}
		}
		return true;
	}

	private static bool SameVertices(Vector3[] a, Vector3[] b)
	{
		if (a.Length != b.Length)
		{
			return false;
		}
		for (int i = 0; i < a.Length; i++)
		{
			if (a[i].x != b[i].x || a[i].y != b[i].y || a[i].z != b[i].z)
			{
				return false;
			}
		}
		return true;
	}
}
