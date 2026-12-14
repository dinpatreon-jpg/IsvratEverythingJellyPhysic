using System;
using System.Diagnostics;
using System.Text;
using System.Threading;
using UnityEngine;

namespace HS2Studio.SoftBody;

/// <summary>
/// Debug mode only: how much managed memory the plugin's own main-thread
/// work allocates per frame (the per-character mesh tick and the bone
/// engine), for the cost line. The heap counter is the process's, so the
/// worker threads' allocations during these windows count too; anything
/// the game and other plugins allocate outside them does not.
/// </summary>
internal static class SbAllocProbe
{
	internal static double SoftKb;

	// The parts of a frame, for the parts line: the heap growth and the time
	// of each, summed over the log window (worker threads add theirs too).
	internal const int Join = 0;
	internal const int Apply = 1;
	internal const int Capture = 2;
	internal const int Dispatch = 3;
	internal const int Skin = 4;
	internal const int Solve = 5;
	internal const int Map = 6;
	internal const int CapNormals = 7;
	internal const int CapRefine = 8;
	internal const int CapRigs = 9;
	internal const int CapSurfaces = 10;
	internal const int CapObjects = 11;
	internal const int Soft = 12;
	private const int Parts = 13;

	private static readonly string[] partNames = new string[Parts] { "wait for the job", "body write", "contact capture", "job start", "worker skin", "worker solve", "worker map", "capture normals", "capture refine", "capture bone capsules", "capture body surfaces", "capture scene objects", "breast soft contact" };

	private static readonly long[] partBytes = new long[Parts];

	private static readonly long[] partTicks = new long[Parts];

	private static readonly int[] partCalls = new int[Parts];

	/// <summary>Each part's longest single call in the window (ticks): a
	/// part that costs little on average and now and then a whole frame
	/// shows here.</summary>
	private static readonly long[] partPeak = new long[Parts];

	internal struct Span
	{
		internal long Mem;

		internal long At;
	}

	internal static Span Open()
	{
		Span s;
		if (!SbMain.DiagnosticLogEnabled)
		{
			s.Mem = -1L;
			s.At = 0L;
			return s;
		}
		s.Mem = GC.GetTotalMemory(forceFullCollection: false);
		s.At = Stopwatch.GetTimestamp();
		return s;
	}

	internal static void Close(int part, Span s)
	{
		if (s.Mem < 0)
		{
			return;
		}
		long ticks = Stopwatch.GetTimestamp() - s.At;
		long now = GC.GetTotalMemory(forceFullCollection: false);
		if (now > s.Mem)
		{
			Interlocked.Add(ref partBytes[part], now - s.Mem);
		}
		Interlocked.Add(ref partTicks[part], ticks);
		Interlocked.Increment(ref partCalls[part]);
		long peak = Interlocked.Read(ref partPeak[part]);
		while (ticks > peak)
		{
			long was = Interlocked.CompareExchange(ref partPeak[part], ticks, peak);
			if (was == peak)
			{
				break;
			}
			peak = was;
		}
	}

	/// <summary>The parts line: per frame, each part's heap growth (KB) and
	/// time (ms), then the counters start again.</summary>
	internal static void AppendParts(StringBuilder sb, int frames)
	{
		double f = Math.Max(1, frames);
		double toMs = 1000.0 / (double)Stopwatch.Frequency;
		for (int i = 0; i < Parts; i++)
		{
			long b = Interlocked.Exchange(ref partBytes[i], 0L);
			long t = Interlocked.Exchange(ref partTicks[i], 0L);
			int n = Interlocked.Exchange(ref partCalls[i], 0);
			double peak = (double)Interlocked.Exchange(ref partPeak[i], 0L) * toMs;
			if (i > 0)
			{
				sb.Append(" | ");
			}
			sb.Append(partNames[i]).Append(' ').Append(((double)b / 1024.0 / f).ToString("F1")).Append(" KB ")
				.Append(((double)t * toMs / f).ToString("F2")).Append(" ms x").Append(((double)n / f).ToString("F1"));
			if (peak >= PeakShownMs)
			{
				sb.Append(" (longest ").Append(peak.ToString("F1")).Append(" ms)");
			}
		}
	}

	/// <summary>The parts' counters start again, nothing read.</summary>
	internal static void ResetParts()
	{
		for (int i = 0; i < Parts; i++)
		{
			Interlocked.Exchange(ref partBytes[i], 0L);
			Interlocked.Exchange(ref partTicks[i], 0L);
			Interlocked.Exchange(ref partCalls[i], 0);
			Interlocked.Exchange(ref partPeak[i], 0L);
		}
	}

	/// <summary>A part's longest call is shown from this long (ms).</summary>
	private const double PeakShownMs = 2.0;

	internal static double BonesKb;

	// Debug mode, in a character's "heap 20-30 s after the build" window
	// (SbChara.HeapWindow): one frame in half a second every character's
	// worker job is waited for before the tick and right after the tick
	// starts the next one, so nothing else of the plugin runs while the heap
	// is read and the game's main thread waits - the plugin's own
	// allocations alone.
	private static int aloneFrame = -1;

	private static float aloneNext;

	/// <summary>True when this frame is the heap sample's.</summary>
	internal static bool SampleAlone()
	{
		int frame = Time.frameCount;
		if (aloneFrame == frame)
		{
			return true;
		}
		float t = Time.realtimeSinceStartup;
		if (t < aloneNext)
		{
			return false;
		}
		aloneNext = t + 0.5f;
		aloneFrame = frame;
		return true;
	}

	internal static long Begin()
	{
		return SbMain.DiagnosticLogEnabled ? GC.GetTotalMemory(forceFullCollection: false) : (-1);
	}

	internal static void EndSoft(long at)
	{
		if (at >= 0)
		{
			long now = GC.GetTotalMemory(forceFullCollection: false);
			if (now > at)
			{
				SoftKb += (double)(now - at) / 1024.0;
			}
		}
	}

	internal static void EndBones(long at)
	{
		if (at >= 0)
		{
			long now = GC.GetTotalMemory(forceFullCollection: false);
			if (now > at)
			{
				BonesKb += (double)(now - at) / 1024.0;
			}
		}
	}
}
