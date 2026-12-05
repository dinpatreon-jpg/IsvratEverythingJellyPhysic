using System;
using System.Threading;

namespace MeinaForge.Compatibility;

internal sealed class LegacySignal
{
	private readonly ManualResetEvent handle;

	internal bool IsSet => handle.WaitOne(0, exitContext: false);

	internal LegacySignal(bool initial, int spinCount)
	{
		handle = new ManualResetEvent(initial);
	}

	internal void Set()
	{
		handle.Set();
	}

	internal void Reset()
	{
		handle.Reset();
	}

	internal void Wait()
	{
		handle.WaitOne();
	}

	internal bool Wait(int milliseconds)
	{
		if (milliseconds < -1)
		{
			throw new ArgumentOutOfRangeException("milliseconds");
		}
		return handle.WaitOne(milliseconds, exitContext: false);
	}
}
