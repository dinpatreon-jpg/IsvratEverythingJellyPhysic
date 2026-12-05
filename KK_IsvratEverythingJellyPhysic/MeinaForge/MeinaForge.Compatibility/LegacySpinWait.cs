using System;
using System.Threading;

namespace MeinaForge.Compatibility;

internal struct LegacySpinWait
{
	private int count;

	internal bool NextSpinWillYield
	{
		get
		{
			if (count < 10)
			{
				return Environment.ProcessorCount == 1;
			}
			return true;
		}
	}

	internal void SpinOnce()
	{
		Thread.SpinWait(4 << Math.Min(count++, 9));
	}
}
