namespace HS2Studio.SoftBody;

/// <summary>
/// The physics style of breasts, butt and thighs (one per part and
/// character, chosen on the part's page). Every style is the standard plus
/// its own tissue character (SbRegions.Soft / Realistic on the mesh,
/// JellyTissue.StyleProfile on bones) and one amplitude ratio (Amplitude),
/// the same in both engines. The breast's styles differ in how the breast
/// moves, not only in strength.
///  - Soft: soft, heavy - slow, wide swings that ring out long; the breast
///    changes its shape as it moves.
///  - Standard: heavy,
///    cohesive flesh on a firm root that moves as one piece and keeps its
///    shape. Butt and thighs: the default.
///  - Realistic: the strongest - heavy flesh that
///    answers a move at once and swings furthest, big swings unbraked; it
///    squeezes and stretches as it goes, a wave runs through it, it turns
///    hard at the ends and settles in one or two swings.
///  - Game (window only): the part switched off, the game's own physics back.
/// </summary>
internal static class SbStyle
{
	internal const int Soft = 0;

	internal const int Standard = 1;

	internal const int Realistic = 2;

	internal const int Game = 3;

	internal static readonly string[] Names = new string[4] { "Soft", "Standard", "Realistic", "Game" };

	/// <summary>The breast styles' revision, saved with every breast. A
	/// breast saved under an older revision takes its style's current
	/// settings on load - Standard and Realistic always, Soft only below
	/// revision 3 -
	/// on the mesh (SbChara.ReadReloadGroup) and on bones (the controller).</summary>
	internal const int BreastRevision = 4;

	internal static int Clamp(int s)
	{
		return (s < Soft || s > Realistic) ? Standard : s;
	}

	/// <summary>Drawn motion of a style against the standard (1 = the same).
	/// Breast and the lower parts (butt, thighs) separately.</summary>
	internal static float Amplitude(int s, bool breast)
	{
		switch (Clamp(s))
		{
		case Soft:
			return 1.4f;
		case Realistic:
			return breast ? 1.6f : 0.75f;
		default:
			// Breast: 1.2x the bare standard's motion.
			return breast ? 1.2f : 1f;
		}
	}

	/// <summary>Mesh breast drive: the standard's (SbVolume.BreastDrive) times
	/// the style's amplitude. The volume's motion is linear in it.</summary>
	internal static float BreastDrive(int s)
	{
		return SbVolume.BreastDrive * Amplitude(s, breast: true);
	}

	/// <summary>The thigh's share of the lattice motion (x1.56),
	/// the same in every style (the styles start from the
	/// standard). Its skin ceiling grows by ThighCeilGain only.</summary>
	internal const float ThighGain = 1.56f;

	/// <summary>The thigh's skin ceiling (SbLowerTissue.SkinLimitAt) x1.2.
	/// Grown with the whole ThighGain, a hard shake carried the middle of
	/// the thigh almost half its radius off and made the slope down to the
	/// still knee 1.56x as steep: the thigh bent hard, went thin where it
	/// moved furthest and broke at the knee. The extra strength shows in
	/// ordinary motion; the hardest shake stops at this ceiling.</summary>
	internal const float ThighCeilGain = 1.2f;

	/// <summary>Share of the butt's inward motion kept.</summary>
	internal static float ButtInward(int s)
	{
		switch (Clamp(s))
		{
		case Soft:
			return 1f;
		case Realistic:
			return 0.45f;
		default:
			return 0.6f;
		}
	}
}
