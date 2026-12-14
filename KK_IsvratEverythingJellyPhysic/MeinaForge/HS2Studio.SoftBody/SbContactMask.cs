namespace HS2Studio.SoftBody;

internal static class SbContactMask
{

	/// <summary>Butt, thighs, belly (mesh tissue lattice).</summary>
	internal const int Lower = 2;

	/// <summary>The bits of its own zones a part of the character may press.
	/// Only a zone with Soft contact takes any of it: the breast through
	/// BreastOn, a lattice through its own switch.</summary>
	internal static int Own(SbContactPart part, int side)
	{
		int num = 0;
		// Nothing presses anything while Contact is off, the breast included.
		if (!SbMain.MeshContact)
		{
			return 0;
		}
		// Own breasts: pressed by the character's own hands and thighs. Never
		// by its own arms: their capsules are thicker than the drawn arm, so a
		// swinging breast would hit an invisible wall by the armpit.
		if (part == SbContactPart.Hand || part == SbContactPart.Thigh)
		{
			num |= 1;
		}
		// The character's own hands and arms press its own butt, thighs and
		// belly. Its own thighs, torso, pelvis and feet touch the legs all the
		// time (a foot sits on its own calf) and are left out.
		if (part == SbContactPart.Hand || part == SbContactPart.Arm)
		{
			num |= 2;
		}
		return num;
	}

	internal static int Other(SbContactPart part)
	{
		return (SbMain.MeshContact && part != SbContactPart.Floor) ? 3 : 0;
	}

	/// <summary>Breast contact of a character: needs Contact on and the
	/// breasts' own Soft contact switch.</summary>
	internal static bool BreastOn(SbGroupSettings mune)
	{
		return SbMain.MeshContact && mune != null && mune.Active && mune.ContactOn;
	}

	internal static int Half(SbContactPart part)
	{
		return (part == SbContactPart.Breast) ? 1 : 0;
	}
}
