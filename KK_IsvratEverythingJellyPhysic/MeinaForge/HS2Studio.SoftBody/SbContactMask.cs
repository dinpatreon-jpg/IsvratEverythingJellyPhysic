namespace HS2Studio.SoftBody;

internal static class SbContactMask
{

	/// <summary>Butt, thighs, calves (mesh tissue lattice).</summary>
	internal const int Lower = 2;

	/// <summary>Upper arms, forearms (mesh tissue lattice).</summary>
	internal const int Arms = 4;

	internal static int Own(SbContactPart part, int side)
	{
		int num = 0;
		// Nothing presses anything while Contact is off (1.0.6: the breast
		// took contact even then).
		if (!SbMain.MeshContact)
		{
			return 0;
		}
		// Own breasts: pressed by the character's own hands and thighs, only
		// with "Own hands press" on. Never by its own arms (1.0.5): their
		// capsules are thicker than the drawn arm, so a swinging breast hit
		// an invisible wall by the armpit.
		if (SbMain.MeshContactSelf && (part == SbContactPart.Hand || part == SbContactPart.Thigh))
		{
			num |= 1;
		}
		// The character's own hands and arms press its own legs and butt. Its
		// own thighs, torso, pelvis and feet touch the legs all the time (a
		// foot sits on its own calf) and are left out; the arms take no own
		// contact at all (the hand is part of the arm it would dent).
		if (SbMain.MeshContactSelf && (part == SbContactPart.Hand || part == SbContactPart.Arm))
		{
			num |= 2;
		}
		return num;
	}

	internal static int Other(SbContactPart part)
	{
		return (SbMain.MeshContact && part != SbContactPart.Floor) ? 7 : 0;
	}

	/// <summary>Breast contact of a character: needs Contact on and the
	/// character's own Breast contact switch.</summary>
	internal static bool BreastOn(SbGroupSettings mune)
	{
		return SbMain.MeshContact && mune != null && mune.Active && mune.ContactOn;
	}

	internal static int Half(SbContactPart part)
	{
		return (part == SbContactPart.Breast) ? 1 : 0;
	}
}
