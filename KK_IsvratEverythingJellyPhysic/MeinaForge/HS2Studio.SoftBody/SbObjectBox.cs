namespace HS2Studio.SoftBody;

/// <summary>A breast's reach for the scene objects (SbVolume.ObjectBox):
/// two of them are filled in turn, the one published is read.</summary>
internal sealed class SbObjectBox
{
	internal SbV3 Lo;

	internal SbV3 Hi;

	internal SbObjectBox(SbV3 lo, SbV3 hi)
	{
		Lo = lo;
		Hi = hi;
	}
}
