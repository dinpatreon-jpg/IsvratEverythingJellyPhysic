using System.Runtime.CompilerServices;

namespace HS2Studio.SoftBody;

internal static class SbFloatMode
{
	private static float fa = 1.0000001f;

	private static float fb = 1.0000001f;

	private static float fc = 1.0000002f;

	internal static bool Wide = Detect();

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static bool Detect()
	{
		return fa * fb - fc != 0f;
	}
}
