using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using System.Text;
using System.Threading;
using MeinaForge.Compatibility;

namespace HS2Studio.SoftBody;

internal static class SbWorkers
{
	private sealed class WorkerState
	{
		internal int Generation;

		internal Thread[] Threads;

		internal LegacySignal[] Wake;

		internal LegacySignal Done;

		internal volatile bool ShuttingDown;

		internal Action<int> Body;

		internal int ChunkCount;

		internal int NextChunk;

		internal int Outstanding;

		internal int ErrorFlag;

		internal Exception Error;
	}

	private sealed class WorkerArg
	{
		internal WorkerState State;

		internal int Index;
	}

	private static volatile WorkerState _cur;

	private static int _generationCounter;

	private static int _loopExceptionCount;

	private static Exception _lastLoopException;

	private static long _diagRunTicks;

	private static long _diagChunkTicks;

	private static int _diagRuns;

	private static readonly Dictionary<MethodInfo, int> _diagKind = new Dictionary<MethodInfo, int>();

	private static readonly string[] _diagKindName = new string[32];

	private static readonly long[] _diagKindChunk = new long[32];

	private static readonly long[] _diagKindRun = new long[32];

	private static readonly int[] _diagKindRuns = new int[32];

	private static int _diagCurKind;

	private static int _longWaitCount;

	private static bool _hangDetected;

	private static bool _hangWarnedThisEpisode;

	private static volatile bool _singleThreadDegraded;

	private static Thread[] _abandoned;
    private static readonly object _runLock = new object();

	internal static int WorkerCount
	{
		get
		{
			WorkerState cur = _cur;
			if (cur == null || cur.Threads == null)
			{
				return 0;
			}
			return cur.Threads.Length;
		}
	}

	internal static int ParallelWidth => WorkerCount + 1;

	internal static bool Available
	{
		get
		{
			if (!_hangDetected && !_singleThreadDegraded)
			{
				return WorkerCount > 0;
			}
			return false;
		}
	}

	internal static bool HangDetected => _hangDetected;

	internal static bool SingleThreadDegraded => _singleThreadDegraded;

	internal static int LongWaitCount => _longWaitCount;

	internal static string TakeDiag(int frames)
	{
		double num = Math.Max(1, frames);
		double num2 = 1000.0 / (double)Stopwatch.Frequency;
		StringBuilder stringBuilder = new StringBuilder(" parallel batches=" + ((double)_diagRuns / num).ToString("F1") + "/frame elapsed=" + ((double)_diagRunTicks * num2 / num).ToString("F2") + "ms busy (all threads total)=" + ((double)Interlocked.Read(ref _diagChunkTicks) * num2 / num).ToString("F2") + "ms [");
		for (int i = 0; i < _diagKind.Count && i < 32; i++)
		{
			stringBuilder.Append(_diagKindName[i]).Append(' ').Append(((double)_diagKindRuns[i] / num).ToString("F1"))
				.Append(" runs ")
				.Append(((double)_diagKindRun[i] * num2 / num).ToString("F2"))
				.Append('/')
				.Append(((double)Interlocked.Read(ref _diagKindChunk[i]) * num2 / num).ToString("F2"))
				.Append("ms; ");
			_diagKindRuns[i] = 0;
			_diagKindRun[i] = 0L;
			Interlocked.Exchange(ref _diagKindChunk[i], 0L);
		}
		_diagRuns = 0;
		_diagRunTicks = 0L;
		Interlocked.Exchange(ref _diagChunkTicks, 0L);
		return stringBuilder.Append(']').ToString();
	}

	internal static void ResetHang()
	{
		if (!_hangDetected && !_singleThreadDegraded)
		{
			return;
		}
		if (_hangDetected)
		{
			int notJoined;
			bool flag = ShutdownAndJoinAll(300, out notJoined);
			_hangDetected = false;
			Interlocked.Exchange(ref _longWaitCount, 0);
			_hangWarnedThisEpisode = false;
			_singleThreadDegraded = !flag;
			try
			{
				if (flag)
				{
					SbMain.Log.LogInfo("[SoftBody] R16-1 hang recovery: all old workers joined successfully(budget=" + 300 + "ms). **Recovering in parallel**");
					return;
				}
				SbMain.Log.LogInfo("[SoftBody] R16-1 hang recovery: old workers that failed to Join: " + notJoined + "(budget=" + 300 + "ms). Surviving old workers share SbSkin's static job state (_jobApplier/_jobChunkCount/_jobRelax* etc.) with the new generation, so **parallel is not resumed**. Recovering by downgrading to the single-thread path (Available=false / old threads are left as IsBackground). On the next 'global OFF->ON'/'cfg WorkerThreads change'/'character rebuild', parallel resumes if all old threads have exited");
				return;
			}
			catch
			{
				return;
			}
		}
		if (AbandonedAllDead())
		{
			_singleThreadDegraded = false;
			_abandoned = null;
			try
			{
				SbMain.Log.LogInfo("[SoftBody] R16-1 all abandoned old workers have exited, so parallel resumes");
				return;
			}
			catch
			{
				return;
			}
		}
		try
		{
			SbMain.Log.LogInfo("[SoftBody] R16-1 abandoned old workers are still alive, so the single-thread downgrade continues");
		}
		catch
		{
		}
	}

	private static void RememberAbandoned(Thread[] threads)
	{
		List<Thread> list = new List<Thread>();
		if (_abandoned != null)
		{
			for (int i = 0; i < _abandoned.Length; i++)
			{
				if (_abandoned[i] != null && _abandoned[i].IsAlive)
				{
					list.Add(_abandoned[i]);
				}
			}
		}
		if (threads != null)
		{
			for (int j = 0; j < threads.Length; j++)
			{
				if (threads[j] != null && threads[j].IsAlive)
				{
					list.Add(threads[j]);
				}
			}
		}
		_abandoned = ((list.Count > 0) ? list.ToArray() : null);
	}

	private static bool AbandonedAllDead()
	{
		if (_abandoned == null)
		{
			return true;
		}
		for (int i = 0; i < _abandoned.Length; i++)
		{
			if (_abandoned[i] != null && _abandoned[i].IsAlive)
			{
				return false;
			}
		}
		return true;
	}

	internal static Exception TakeLoopException(out int count)
	{
		count = Interlocked.Exchange(ref _loopExceptionCount, 0);
		Exception lastLoopException = _lastLoopException;
		_lastLoopException = null;
		return lastLoopException;
	}

	internal static void ResetLongWaitCount()
	{
		Interlocked.Exchange(ref _longWaitCount, 0);
	}

	internal static void Ensure(int workers)
	{
		if (workers < 0)
		{
			workers = 0;
		}
		if (_hangDetected || _singleThreadDegraded)
		{
			return;
		}
		WorkerState cur = _cur;
		if (cur != null && cur.Threads != null && cur.Threads.Length == workers)
		{
			return;
		}
		lock (_runLock)
		{
			EnsureLocked(workers);
		}
	}

	private static void EnsureLocked(int workers)
	{
		WorkerState cur = _cur;
		if (cur != null && cur.Threads != null && cur.Threads.Length == workers)
		{
			return;
		}
		Shutdown();
		if (workers != 0)
		{
			WorkerState workerState = new WorkerState
			{
				Generation = Interlocked.Increment(ref _generationCounter),
				Done = new LegacySignal(initial: false, 0),
				Wake = new LegacySignal[workers],
				Threads = new Thread[workers]
			};
			for (int i = 0; i < workers; i++)
			{
				workerState.Wake[i] = new LegacySignal(initial: false, 0);
			}
			_cur = workerState;
			for (int j = 0; j < workers; j++)
			{
				Thread thread = new Thread(WorkerLoop, 524288);
				thread.IsBackground = true;
				thread.Priority = SbShellAsync.WorkerPriority;
				thread.Name = "SbSoftBodyWorker" + workerState.Generation + "_" + j;
				workerState.Threads[j] = thread;
				thread.Start(new WorkerArg
				{
					State = workerState,
					Index = j
				});
			}
		}
	}

	internal static void Shutdown()
	{
		ShutdownAndJoinAll(500, out var _);
	}

	private static bool ShutdownAndJoinAll(int totalBudgetMs, out int notJoined)
	{
		notJoined = 0;
		WorkerState cur = _cur;
		_cur = null;
		if (cur == null)
		{
			return true;
		}
		cur.ShuttingDown = true;
		if (cur.Wake != null)
		{
			for (int i = 0; i < cur.Wake.Length; i++)
			{
				try
				{
					cur.Wake[i].Set();
				}
				catch
				{
				}
			}
		}
		bool flag = true;
		if (cur.Threads != null)
		{
			Stopwatch stopwatch = Stopwatch.StartNew();
			for (int j = 0; j < cur.Threads.Length; j++)
			{
				Thread thread = cur.Threads[j];
				if (thread != null)
				{
					int num = totalBudgetMs - (int)stopwatch.ElapsedMilliseconds;
					if (num < 0)
					{
						num = 0;
					}
					bool flag2;
					try
					{
						flag2 = thread.Join(num);
					}
					catch
					{
						flag2 = true;
					}
					if (!flag2)
					{
						flag = false;
						notJoined++;
					}
				}
			}
			if (!flag)
			{
				RememberAbandoned(cur.Threads);
			}
		}
		return flag;
	}

	internal static void ChunkRange(int total, int chunkCount, int c, out int start, out int end)
	{
		if (chunkCount <= 0)
		{
			start = 0;
			end = total;
			return;
		}
		start = (int)((long)total * (long)c / chunkCount);
		end = (int)((long)total * (long)(c + 1) / chunkCount);
		if (end > total)
		{
			end = total;
		}
		if (start > end)
		{
			start = end;
		}
	}

	internal static bool Run(Action<int> body, int chunkCount, out Exception error, out bool hang)
	{
		lock (_runLock)
		{
			return RunLocked(body, chunkCount, out error, out hang);
		}
	}

	private static bool RunLocked(Action<int> body, int chunkCount, out Exception error, out bool hang)
	{
		error = null;
		hang = false;
		WorkerState cur = _cur;
		if (_hangDetected)
		{
			hang = true;
			return false;
		}
		if (_singleThreadDegraded)
		{
			return false;
		}
		if (cur == null || cur.Threads == null || cur.Threads.Length == 0)
		{
			return false;
		}
		if (body == null || chunkCount <= 0)
		{
			return false;
		}
		long timestamp = Stopwatch.GetTimestamp();
		_diagRuns++;
		if (!_diagKind.TryGetValue(body.Method, out var value))
		{
			value = Math.Min(31, _diagKind.Count);
			_diagKind[body.Method] = value;
			_diagKindName[value] = body.Method.Name;
		}
		_diagCurKind = value;
		_diagKindRuns[value]++;
		cur.Body = body;
		cur.ChunkCount = chunkCount;
		cur.NextChunk = -1;
		cur.ErrorFlag = 0;
		cur.Error = null;
		cur.Done.Reset();
		int num = (cur.Outstanding = Math.Min(cur.Threads.Length, Math.Max(0, chunkCount - 1)));
		for (int i = 0; i < num; i++)
		{
			cur.Wake[i].Set();
		}
		try
		{
			RunChunks(cur);
		}
		catch (Exception e)
		{
			Capture(cur, e);
		}
		LegacySpinWait legacySpinWait = default(LegacySpinWait);
		while (!legacySpinWait.NextSpinWillYield && LegacyVolatile.Read(ref cur.Outstanding) > 0)
		{
			legacySpinWait.SpinOnce();
		}
		Stopwatch stopwatch = null;
		while (LegacyVolatile.Read(ref cur.Outstanding) > 0)
		{
			if (!cur.Done.Wait(2000))
			{
				Interlocked.Increment(ref _longWaitCount);
				if (stopwatch == null)
				{
					stopwatch = Stopwatch.StartNew();
					if (!_hangWarnedThisEpisode)
					{
						_hangWarnedThisEpisode = true;
						try
						{
							SbMain.Log.LogInfo("[SoftBody] R15-6 waiting for worker completion exceeded " + 2 + "s (unfinished workers=" + LegacyVolatile.Read(ref cur.Outstanding) + ", generation=" + cur.Generation + " / workers=" + ((cur.Threads != null) ? cur.Threads.Length : 0) + "). If still not finished after another " + 8 + "s, it is judged a hang and the whole plugin is emergency-stopped");
						}
						catch
						{
						}
					}
				}
				else if (stopwatch.ElapsedMilliseconds + 2000 >= 10000)
				{
					_hangDetected = true;
					hang = true;
					error = new TimeoutException("SoftBody worker completion wait timed out after " + 10 + "s (unfinished workers=" + LegacyVolatile.Read(ref cur.Outstanding) + " / generation=" + cur.Generation + "). The main thread must not write the same arrays the running workers use, so instead of degrading to single-thread, the whole plugin is emergency-stopped. R15-1: recover via any of 'turn the whole plugin OFF->ON'/'change cfg Physics/WorkerThreads'/'rebuild the character' (with WorkerThreads=0 it runs on the single-thread path from then on)");
					return false;
				}
			}
			else if (LegacyVolatile.Read(ref cur.Outstanding) > 0)
			{
				cur.Done.Reset();
			}
		}
		_hangWarnedThisEpisode = false;
		error = cur.Error;
		_diagRunTicks += Stopwatch.GetTimestamp() - timestamp;
		_diagKindRun[_diagCurKind] += Stopwatch.GetTimestamp() - timestamp;
		cur.Body = null;
		return cur.Error == null;
	}

	private static void WorkerLoop(object argObj)
	{
		WorkerState workerState = null;
		try
		{
			WorkerArg workerArg = (WorkerArg)argObj;
			workerState = workerArg.State;
			LegacySignal legacySignal = workerState.Wake[workerArg.Index];
			while (true)
			{
				legacySignal.Wait();
				legacySignal.Reset();
				if (workerState.ShuttingDown || workerState != _cur)
				{
					break;
				}
				try
				{
					RunChunks(workerState);
				}
				catch (Exception e)
				{
					Capture(workerState, e);
				}
				finally
				{
					if (Interlocked.Decrement(ref workerState.Outstanding) == 0)
					{
						try
						{
							workerState.Done.Set();
						}
						catch
						{
						}
					}
				}
			}
		}
		catch (Exception lastLoopException)
		{
			_lastLoopException = lastLoopException;
			Interlocked.Increment(ref _loopExceptionCount);
		}
	}

	private static void RunChunks(WorkerState st)
	{
		Action<int> body = st.Body;
		int chunkCount = st.ChunkCount;
		if (body != null)
		{
			int obj;
			while ((obj = Interlocked.Increment(ref st.NextChunk)) < chunkCount && LegacyVolatile.Read(ref st.ErrorFlag) == 0)
			{
				long timestamp = Stopwatch.GetTimestamp();
				body(obj);
				long value = Stopwatch.GetTimestamp() - timestamp;
				Interlocked.Add(ref _diagChunkTicks, value);
				Interlocked.Add(ref _diagKindChunk[_diagCurKind], value);
			}
		}
	}

	private static void Capture(WorkerState st, Exception e)
	{
		if (Interlocked.CompareExchange(ref st.ErrorFlag, 1, 0) == 0)
		{
			st.Error = e;
		}
	}
}
