using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using MeinaForge.Compatibility;

namespace HS2Studio.SoftBody;

internal static class SbShellAsync
{
	private sealed class Helper
	{
		private readonly LegacySignal go = new LegacySignal(initial: false, 0);

		private readonly LegacySignal done = new LegacySignal(initial: true, 0);

		private readonly Thread thread;

		internal readonly int Generation;

		private SbShellAsyncJob job;

		private Exception error;

		internal bool Alive => thread.IsAlive;

		internal Helper(int generation, string name)
		{
			Generation = generation;
			thread = new Thread(Run, 524288);
			thread.IsBackground = true;
			thread.Priority = WorkerPriority;
			thread.Name = name;
			thread.Start();
		}

		internal void Start(SbShellAsyncJob j, SbSkinRegion r)
		{
			job = j;
			error = null;
			done.Reset();
			go.Set();
		}

		internal Exception Finish()
		{
			if (done.Wait(10000))
			{
				return error;
			}
			_hang = true;
			Interlocked.Increment(ref _stuckHelpers);
			try
			{
				done.Wait();
			}
			finally
			{
				Interlocked.Decrement(ref _stuckHelpers);
			}
			return new TimeoutException("SoftBody parallel breast computation did not finish within " + 10 + "s");
		}

		internal void Wake()
		{
			go.Set();
		}

		private void Run()
		{
			while (true)
			{
				go.Wait();
				go.Reset();
				if (Generation != _generation)
				{
					break;
				}
				try
				{
					PullRegions(job);
				}
				catch (Exception ex)
				{
					error = ex;
				}
				job = null;
				done.Set();
			}
			done.Set();
		}
	}

	private sealed class Lane
	{
		internal readonly LegacySignal Wake = new LegacySignal(initial: false, 0);

		internal readonly Helper[] Helpers = new Helper[MaxHelpers];

		private readonly Helper[] used = new Helper[MaxHelpers];

		private readonly Thread thread;

		private readonly int generation;

		private readonly int index;

		internal bool Idle;

		internal bool Alive => thread.IsAlive;

		internal Lane(int gen, int idx)
		{
			generation = gen;
			index = idx;
			thread = new Thread(Loop, 524288);
			thread.IsBackground = true;
			thread.Priority = WorkerPriority;
			thread.Name = "SbShellAsync" + gen + "_" + idx;
			thread.Start();
		}

		private void Loop()
		{
			try
			{
				while (generation == _generation)
				{
					SbShellAsyncJob job = null;
					lock (_lock)
					{
						if (generation != _generation)
						{
							break;
						}
						if (_queue.Count > 0)
						{
							job = _queue[0];
							_queue.RemoveAt(0);
							Interlocked.Increment(ref _inFlight);
							goto IL_0075;
						}
						Idle = true;
					}
					Wake.Wait();
					Wake.Reset();
					continue;
					IL_0075:
					RunJob(job);
				}
			}
			catch (Exception lastLoopException)
			{
				_lastLoopException = lastLoopException;
				Interlocked.Increment(ref _loopExceptionCount);
				lock (_lock)
				{
					_lanes.Remove(this);
				}
			}
		}

		private void StartHelpers(SbShellAsyncJob job, ref int started)
		{
			// Every cage region goes into one queue that this lane and its
			// helpers take from (one fixed region per helper, the rest on the lane,
			// would leave the lane 6-7 lattices alone with the C# kernels). As
			// many helpers as there are regions
			// beyond the lane's own, up to HelperLimit.
			int limit = (SbPerfTune.Helpers > 0) ? Math.Min(MaxHelpers, SbPerfTune.Helpers) : HelperLimit;
			// One thread budget for all characters. Up to four lanes, each
			// with up to seven helpers, would make 32 threads on 16 cores with
			// several characters - slowing each other and pushing the game's
			// own threads aside. Each running lane gets its share
			// of the cores (minus the game's main and render threads).
			int lanes = Math.Max(1, Thread.VolatileRead(ref _inFlight));
			int share = Math.Max(1, ThreadBudget / lanes) - 1;
			int want = Math.Min(Math.Min(limit, share), job.ParCount - 1);
			for (int i = 0; i < want; i++)
			{
				Helper helper = Helpers[i];
				if (helper == null || !helper.Alive || helper.Generation != generation)
				{
					helper = (Helpers[i] = new Helper(generation, "SbShellAsyncHelper" + generation + "_" + index + "_" + i));
				}
				helper.Start(job, null);
				used[i] = helper;
				started++;
			}
		}

		private void RunJob(SbShellAsyncJob job)
		{
			try
			{
				RunJobIn(job);
			}
			finally
			{
				Interlocked.Decrement(ref _inFlight);
			}
		}

		private void RunJobIn(SbShellAsyncJob job)
		{
			long timestamp = Stopwatch.GetTimestamp();
			job.QueueMs = (float)((double)(timestamp - job.DispatchTicks) * TickToMs);
			long num = timestamp;
			long num2 = timestamp;
			int started = 0;
			SbAllocProbe.Span partAt = SbAllocProbe.Open();
			try
			{
				if (job.BeforeSolve != null)
				{
					job.BeforeSolve(job);
				}
				SbAllocProbe.Close(SbAllocProbe.Skin, partAt);
				partAt = SbAllocProbe.Open();
				num = Stopwatch.GetTimestamp();
				if (job.ParIdx == null || job.ParIdx.Length < job.Count)
				{
					job.ParIdx = new int[job.Regions.Length];
					job.IsPar = new bool[job.Regions.Length];
				}
				bool canHelp = job.Count >= 2 && !SbShellSolver.BypassActive;
				int par = 0;
				for (int i = 0; i < job.Count; i++)
				{
					bool p = canHelp && IsCageVolume(job.Regions[i]);
					job.IsPar[i] = p;
					if (p)
					{
						job.ParIdx[par++] = i;
					}
				}
				job.ParCount = par;
				job.NextPar = 0;
				StartHelpers(job, ref started);
				for (int i = 0; i < job.Count; i++)
				{
					if (!job.IsPar[i])
					{
						SolveRegion(job, job.Regions[i]);
					}
				}
				PullRegions(job);
			}
			catch (Exception error)
			{
				job.Error = error;
			}
			finally
			{
				for (int k = 0; k < started; k++)
				{
					Exception ex = used[k].Finish();
					if (ex != null && job.Error == null)
					{
						job.Error = ex;
					}
					used[k] = null;
				}
			}
			num2 = Stopwatch.GetTimestamp();
			SbAllocProbe.Close(SbAllocProbe.Solve, partAt);
			partAt = SbAllocProbe.Open();
			if (job.Error == null && _hang)
			{
				job.Error = new OperationCanceledException("SoftBody: a hang was declared - the frame's mapping is not run");
			}
			if (job.AfterSolve != null && job.Error == null)
			{
				try
				{
					job.AfterSolve(job);
				}
				catch (Exception error2)
				{
					job.Error = error2;
				}
			}
			long timestamp2 = Stopwatch.GetTimestamp();
			SbAllocProbe.Close(SbAllocProbe.Map, partAt);
			job.BeforeMs = (float)((double)(num - timestamp) * TickToMs);
			job.SolvePhaseMs = (float)((double)(num2 - num) * TickToMs);
			job.AfterMs = (float)((double)(timestamp2 - num2) * TickToMs);
			job.SolveMs = (float)((double)(timestamp2 - timestamp) * TickToMs);
			try
			{
				job.Done.Set();
			}
			catch
			{
			}
		}
	}

	private static readonly object _lock = new object();

	private static readonly List<SbShellAsyncJob> _queue = new List<SbShellAsyncJob>(8);

	private static readonly List<Lane> _lanes = new List<Lane>(4);

	private static int _generation;

	private static volatile bool _hang;

	private static int _loopExceptionCount;

	private static Exception _lastLoopException;

	private static int _inFlight;

	private static int _stuckHelpers;

	private static readonly double TickToMs = 1000.0 / (double)Stopwatch.Frequency;

	private static readonly int MaxLanes = Math.Max(1, Math.Min(4, Environment.ProcessorCount / 4));

	// Up to 7 helpers - half the logical cores, minus the
	// lane itself and the main thread's share.
	private const int MaxHelpers = 7;

	private static readonly int HelperLimit = Math.Max(1, Math.Min(MaxHelpers, Environment.ProcessorCount / 2 - 1));

	/// <summary>Worker threads of all lanes together: the logical cores minus
	/// the game's main and render threads.</summary>
	private static readonly int ThreadBudget = Math.Max(2, Environment.ProcessorCount - 2);

	/// <summary>Every thread of this plugin runs below the game's
	/// own: when the cores are busy, the game's main and render threads go
	/// first (a frame waits for them, while the flesh is pipelined and may
	/// finish a little later).</summary>
	internal const ThreadPriority WorkerPriority = ThreadPriority.BelowNormal;

	/// <summary>Take the job's parallel regions one by one until none is
	/// left (lane and helpers alike).</summary>
	private static void PullRegions(SbShellAsyncJob job)
	{
		while (true)
		{
			int k = Interlocked.Increment(ref job.NextPar) - 1;
			if (k >= job.ParCount)
			{
				break;
			}
			SolveRegion(job, job.Regions[job.ParIdx[k]]);
		}
	}

	internal static bool Busy
	{
		get
		{
			if (Thread.VolatileRead(ref _inFlight) <= 0)
			{
				return Thread.VolatileRead(ref _stuckHelpers) > 0;
			}
			return true;
		}
	}

	internal static bool HangDetected => _hang;

	internal static int LaneCount
	{
		get
		{
			lock (_lock)
			{
				return _lanes.Count;
			}
		}
	}

	internal static bool WaitIdle(int ms)
	{
		Stopwatch stopwatch = Stopwatch.StartNew();
		while (Busy)
		{
			if (stopwatch.ElapsedMilliseconds >= ms)
			{
				return false;
			}
			Thread.Sleep(5);
		}
		return true;
	}

	internal static void Dispatch(SbShellAsyncJob job)
	{
		if (job == null || job.Count <= 0)
		{
			if (job != null)
			{
				job.Pending = false;
			}
			return;
		}
		if (_hang)
		{
			job.Pending = false;
			return;
		}
		job.Error = null;
		job.Done.Reset();
		job.Pending = true;
		job.DispatchTicks = Stopwatch.GetTimestamp();
		lock (_lock)
		{
			_queue.Add(job);
			Lane lane = null;
			for (int i = 0; i < _lanes.Count; i++)
			{
				Lane lane2 = _lanes[i];
				if (lane2.Idle && lane2.Alive)
				{
					lane = lane2;
					break;
				}
			}
			if (lane != null)
			{
				lane.Idle = false;
				lane.Wake.Set();
			}
			else if (_lanes.Count < MaxLanes)
			{
				_lanes.Add(new Lane(_generation, _lanes.Count));
			}
		}
	}

	internal static bool Join(SbShellAsyncJob job, out bool hang)
	{
		hang = false;
		if (job == null || !job.Pending)
		{
			return true;
		}
		if (_hang)
		{
			hang = true;
			return false;
		}
		if (!job.Done.Wait(10000))
		{
			_hang = true;
			hang = true;
			job.Error = new TimeoutException("SoftBody waiting for the async shell job timed out after " + 10 + "s");
			return false;
		}
		job.Pending = false;
		if (_hang)
		{
			hang = true;
			return false;
		}
		return job.Error == null;
	}

	internal static bool ResetHang()
	{
		if (!_hang)
		{
			return true;
		}
		if (!Retire(onlyIdle: true))
		{
			return false;
		}
		_hang = false;
		return true;
	}

	internal static Exception TakeLoopException(out int count)
	{
		count = Interlocked.Exchange(ref _loopExceptionCount, 0);
		Exception lastLoopException = _lastLoopException;
		_lastLoopException = null;
		return lastLoopException;
	}

	internal static void Shutdown()
	{
		Retire(onlyIdle: false);
	}

	private static bool Retire(bool onlyIdle)
	{
		Lane[] array;
		lock (_lock)
		{
			if (onlyIdle && Busy)
			{
				return false;
			}
			Interlocked.Increment(ref _generation);
			for (int i = 0; i < _queue.Count; i++)
			{
				try
				{
					_queue[i].Done.Set();
				}
				catch
				{
				}
			}
			_queue.Clear();
			array = _lanes.ToArray();
			_lanes.Clear();
		}
		for (int j = 0; j < array.Length; j++)
		{
			array[j].Wake.Set();
			Helper[] helpers = array[j].Helpers;
			for (int k = 0; k < helpers.Length; k++)
			{
				if (helpers[k] != null)
				{
					helpers[k].Wake();
				}
			}
		}
		return true;
	}

	private static void SolveRegion(SbShellAsyncJob job, SbSkinRegion r)
	{
		if (r != null && r.Shell != null)
		{
			long t0 = Stopwatch.GetTimestamp();
			SbRegionPrepare prepareRegion = job.PrepareRegion;
			if (prepareRegion == null || prepareRegion(job, r))
			{
				SbShellSolver.SolveAfterTargets(r.Shell, job.Caps, job.Dt);
			}
			r.PerfSolveMs += (double)(Stopwatch.GetTimestamp() - t0) * TickToMs;
			r.PerfSolves++;
		}
	}

	private static bool IsCageVolume(SbSkinRegion r)
	{
		SbShell sbShell = r?.Shell;
		if (sbShell != null && sbShell.VolumeActive && sbShell.Volume != null && sbShell.Volume.SolvesAhead)
		{
			return !sbShell.Volume.Trivial;
		}
		return false;
	}
}
