using System.Threading;

namespace MeinaForge.Compatibility;

internal static class LegacyVolatile
{
	internal static int Read(ref int value)
	{
		return Thread.VolatileRead(ref value);
	}
}
