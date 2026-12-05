using System;
using System.Diagnostics;
using UnityEngine;

namespace HS2Studio.SoftBody;

internal static class SbShellSolver
{
	private static bool _bypass;

	private static readonly double TickToMs = 1000.0 / (double)Stopwatch.Frequency;

	internal static bool BypassActive => _bypass;

	private static long Ts()
	{
		return Stopwatch.GetTimestamp();
	}

	private static float MsSince(long t0)
	{
		return (float)((double)(Stopwatch.GetTimestamp() - t0) * TickToMs);
	}

	internal static void PrepareFrame()
	{
		_bypass = SbMain.CfgShellDebugBypass != null && SbMain.CfgShellDebugBypass.Value;
	}

	private static void ComputeTargets(SbShell sh, Vector3[] skinPos, Vector3[] skinNrm)
	{
		int count = sh.Count;
		Vector3[] t = sh.T;
		Vector3[] nT = sh.NT;
		int[] b = sh.B0;
		int[] b2 = sh.B1;
		int[] b3 = sh.B2;
		float[] w = sh.W0;
		float[] w2 = sh.W1;
		float[] w3 = sh.W2;
		Vector3[] array = (sh.MorphActive ? sh.MorphD : null);
		int num = skinPos.Length;
		for (int i = 0; i < count; i++)
		{
			int num2 = b[i];
			int num3 = b2[i];
			int num4 = b3[i];
			if (num2 < 0 || num3 < 0 || num4 < 0 || num2 >= num || num3 >= num || num4 >= num)
			{
				t[i] = sh.X[i];
				nT[i] = Vector3.up;
				continue;
			}
			float num5 = w[i];
			float num6 = w2[i];
			float num7 = w3[i];
			Vector3 vector = skinPos[num2];
			Vector3 vector2 = skinPos[num3];
			Vector3 vector3 = skinPos[num4];
			float num8 = vector.x * num5 + vector2.x * num6 + vector3.x * num7;
			float num9 = vector.y * num5 + vector2.y * num6 + vector3.y * num7;
			float num10 = vector.z * num5 + vector2.z * num6 + vector3.z * num7;
			if (array != null)
			{
				Vector3 vector4 = array[i];
				num8 += vector4.x;
				num9 += vector4.y;
				num10 += vector4.z;
			}
			t[i] = new Vector3(num8, num9, num10);
			Vector3 vector5 = skinNrm[num2];
			Vector3 vector6 = skinNrm[num3];
			Vector3 vector7 = skinNrm[num4];
			float num11 = vector5.x * num5 + vector6.x * num6 + vector7.x * num7;
			float num12 = vector5.y * num5 + vector6.y * num6 + vector7.y * num7;
			float num13 = vector5.z * num5 + vector6.z * num6 + vector7.z * num7;
			float num14 = num11 * num11 + num12 * num12 + num13 * num13;
			if (num14 > 1E-12f)
			{
				float num15 = 1f / (float)Math.Sqrt(num14);
				nT[i] = new Vector3(num11 * num15, num12 * num15, num13 * num15);
			}
			else
			{
				nT[i] = Vector3.up;
			}
		}
	}

	private static void ResetToTargets(SbShell sh)
	{
		int count = sh.Count;
		for (int i = 0; i < count; i++)
		{
			sh.X[i] = sh.T[i];
			sh.Vel[i] = Vector3.zero;
			sh.TPrev[i] = sh.T[i];
			sh.Disp[i] = Vector3.zero;
		}
		sh.Initialized = true;
		sh.NeedsReset = false;
	}

	internal static void Solve(SbShell sh, SbCapsuleSnapshot caps, float dtFrame)
	{
		if (sh != null && sh.Count > 0 && !sh.SolvedThisFrame && ComputeTargetsOnly(sh))
		{
			SolveAfterTargets(sh, caps, dtFrame);
		}
	}

	internal static bool ComputeTargetsOnly(SbShell sh)
	{
		if (sh == null || sh.Count <= 0)
		{
			return false;
		}
		SbSkinRegion region = sh.Region;
		Vector3[] array = region?.PureSkinPosCache;
		Vector3[] array2 = region?.PureSkinNormalCache;
		if (array == null || array2 == null)
		{
			return false;
		}
		long t = Ts();
		sh.ClearStageTimes();
		ComputeTargets(sh, array, array2);
		sh.TmTargetMs = MsSince(t);
		sh.TargetsReady = true;
		return true;
	}

	internal static void SolveAfterTargets(SbShell sh, SbCapsuleSnapshot caps, float dtFrame)
	{
		if (sh == null || sh.Count <= 0 || !sh.TargetsReady || sh.SolvedThisFrame)
		{
			return;
		}
		sh.SolvedThisFrame = true;
		sh.TargetsReady = false;
		long t = Ts();
		if (sh.VolumeActive && sh.Volume != null && !_bypass)
		{
			sh.Volume.Solve(caps, dtFrame);
			return;
		}
		if (sh.VolumeActive && sh.Volume != null && _bypass && sh.Volume.Core != null)
		{
			sh.Volume.Core.Ready = false;
		}
		ResetToTargets(sh);
		sh.LastSubsteps = 0;
		sh.MaxDevMm = 0f;
		sh.ContactCountLast = 0;
		sh.TmTotalMs = MsSince(t);
	}
}
