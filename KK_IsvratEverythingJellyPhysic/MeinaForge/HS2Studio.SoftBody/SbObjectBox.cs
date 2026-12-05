namespace HS2Studio.SoftBody;

internal sealed class SbObjectBox
{
	internal readonly SbV3 Lo;

	internal readonly SbV3 Hi;

	internal SbObjectBox(SbV3 lo, SbV3 hi)
	{
		Lo = lo;
		Hi = hi;
	}
}
