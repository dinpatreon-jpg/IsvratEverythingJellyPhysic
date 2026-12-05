using System;
using System.Threading;

namespace HS2Studio.SoftBody;

internal sealed class SbContactPar
{
	internal static int Helpers = 2;

	internal static int Chunk = 8;

	internal static int SpinLimit = 200;

	private static readonly SbContactPar[] teams = new SbContactPar[4];

	private static readonly int[] busy = new int[4];

	private readonly int n;

	private readonly int slot;

	private readonly Thread[] th;

	private readonly AutoResetEvent[] wake;

	private readonly int[] asleep;

	private long ticket;

	private int gen;

	private int nChunks;

	private int a0;

	private int b0;

	private int size;

	private int done;

	private volatile bool stop;

	private Action<int, int, int> body;

	private Exception error;

	internal int Takers => n + 1;

	internal static SbContactPar Take()
	{
		int helpers = Helpers;
		if (helpers <= 0)
		{
			return null;
		}
		for (int i = 0; i < teams.Length; i++)
		{
			if (Interlocked.CompareExchange(ref busy[i], 1, 0) != 0)
			{
				continue;
			}
			try
			{
				if (teams[i] == null || teams[i].n != helpers)
				{
					if (teams[i] != null)
					{
						teams[i].Stop();
					}
					teams[i] = null;
					teams[i] = new SbContactPar(helpers, i);
				}
				return teams[i];
			}
			catch (Exception)
			{
				Interlocked.Exchange(ref busy[i], 0);
				return null;
			}
		}
		return null;
	}

	internal static void Give(SbContactPar p)
	{
		if (p != null)
		{
			Interlocked.Exchange(ref busy[p.slot], 0);
		}
	}

	private SbContactPar(int helpers, int slot)
	{
		n = helpers;
		this.slot = slot;
		th = new Thread[n];
		wake = new AutoResetEvent[n];
		asleep = new int[n];
		try
		{
			for (int i = 0; i < n; i++)
			{
				wake[i] = new AutoResetEvent(initialState: false);
				th[i] = new Thread(Loop, 262144)
				{
					IsBackground = true,
					Priority = SbShellAsync.WorkerPriority,
					Name = "IsvratJelly contact " + slot + "." + (i + 1)
				};
				th[i].Start(i);
			}
		}
		catch
		{
			stop = true;
			for (int j = 0; j < n; j++)
			{
				if (wake[j] != null)
				{
					wake[j].Set();
				}
			}
			throw;
		}
	}

	private void Stop()
	{
		stop = true;
		for (int i = 0; i < n; i++)
		{
			wake[i].Set();
		}
	}

	internal static void For(SbContactPar p, int a, int b, Action<int, int, int> body)
	{
		For(p, a, b, Chunk, body);
	}

	internal static void For(SbContactPar p, int a, int b, int size, Action<int, int, int> body)
	{
		if (b <= a)
		{
			return;
		}
		if (size < 1)
		{
			size = 1;
		}
		if (p == null || b - a <= size)
		{
			for (int i = a; i < b; i += size)
			{
				body(i, Math.Min(b, i + size), 0);
			}
		}
		else
		{
			p.Run(a, b, size, body);
		}
	}

	private void Run(int a, int b, int sz, Action<int, int, int> f)
	{
		Interlocked.Exchange(ref ticket, ((long)gen << 32) | 0x7FFFFFFF);
		body = f;
		a0 = a;
		b0 = b;
		size = sz;
		nChunks = (b - a + size - 1) / size;
		done = 0;
		error = null;
		gen++;
		Interlocked.Exchange(ref ticket, (long)gen << 32);
		for (int i = 0; i < n; i++)
		{
			if (Interlocked.Exchange(ref asleep[i], 0) == 1)
			{
				wake[i].Set();
			}
		}
		Work(gen, 0);
		int num = 0;
		while (Thread.VolatileRead(ref done) < nChunks)
		{
			if (++num < 64)
			{
				Thread.SpinWait(8);
			}
			else
			{
				Thread.Sleep(0);
			}
		}
		body = null;
		Exception ex = error;
		if (ex != null)
		{
			error = null;
			throw new InvalidOperationException("contact helper", ex);
		}
	}

	private void Work(int g, int w)
	{
		while (true)
		{
			long num = Interlocked.Read(ref ticket);
			if ((int)(num >> 32) != g)
			{
				break;
			}
			int num2 = (int)(num & 0xFFFFFFFFu);
			if (num2 >= nChunks)
			{
				break;
			}
			if (Interlocked.CompareExchange(ref ticket, num + 1, num) != num)
			{
				continue;
			}
			int num3 = a0 + num2 * size;
			int arg = Math.Min(b0, num3 + size);
			try
			{
				body(num3, arg, w);
			}
			catch (Exception ex)
			{
				error = ex;
			}
			finally
			{
				Interlocked.Increment(ref done);
			}
		}
	}

	private void Loop(object o)
	{
		int num = (int)o;
		int num2 = 0;
		while (!stop)
		{
			int num3 = 0;
			int num4;
			while ((num4 = (int)(Interlocked.Read(ref ticket) >> 32)) == num2)
			{
				if (stop)
				{
					return;
				}
				if (++num3 < SpinLimit)
				{
					Thread.SpinWait(16);
					continue;
				}
				Interlocked.Exchange(ref asleep[num], 1);
				if ((int)(Interlocked.Read(ref ticket) >> 32) == num2 && !stop)
				{
					wake[num].WaitOne();
				}
				Interlocked.Exchange(ref asleep[num], 0);
				num3 = 0;
			}
			num2 = num4;
			Work(num4, num + 1);
		}
	}
}
