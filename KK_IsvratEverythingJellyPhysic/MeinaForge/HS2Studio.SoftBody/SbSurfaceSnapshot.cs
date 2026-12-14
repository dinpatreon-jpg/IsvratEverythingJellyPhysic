using System.Collections.Generic;

namespace HS2Studio.SoftBody;

internal sealed class SbSurfaceSnapshot
{
	internal readonly List<SbContactSurfaceRig.Frame> Frames = new List<SbContactSurfaceRig.Frame>();

	internal readonly List<bool> Own = new List<bool>();

	internal SbObjectFrame Objects;

	internal int Receiver;

	private static readonly float[] BreastOwnShares = Shares(own: true);

	/// <summary>Own body on own breasts - part of the breasts' Soft contact.</summary>
	internal static float[] BreastOwn => BreastOwnShares;

	internal static readonly float[] BreastOther = Shares(own: false);

	/// <summary>The other character with its breasts firm (their contact
	/// off): they give nothing, so this body goes all the way out of them.</summary>
	internal static readonly float[] BreastOtherFirm = Firm(Shares(own: false));

	private static float[] Firm(float[] s)
	{
		float[] a = (float[])s.Clone();
		a[(int)SbContactPart.Breast] = 1f;
		return a;
	}

	/// <summary>Own body on own butt, thighs and belly: the hands and the
	/// arms, the parts whose bone capsules press them (SbContactMask.Own).</summary>
	internal static readonly float[] LowerOwn = LowerShares();

	/// <summary>Another body on the butt, thighs and belly: all of it, as on
	/// the breasts.</summary>
	internal static float[] LowerOther => BreastOther;

	internal void Begin()
	{
		Frames.Clear();
		Own.Clear();
		Objects = null;
		Receiver = 0;
	}

	internal void Add(SbContactSurfaceRig.Frame f, bool own)
	{
		Frames.Add(f);
		Own.Add(own);
	}

	private static float[] LowerShares()
	{
		float[] array = new float[16];
		for (int i = 0; i < array.Length; i++)
		{
			SbContactPart sbContactPart = (SbContactPart)i;
			array[i] = ((sbContactPart == SbContactPart.Hand || sbContactPart == SbContactPart.Arm) ? 1f : 0f);
		}
		return array;
	}

	private static float[] Shares(bool own)
	{
		float[] array = new float[16];
		for (int i = 0; i < array.Length; i++)
		{
			SbContactPart sbContactPart = (SbContactPart)i;
			array[i] = (own ? ((float)((sbContactPart == SbContactPart.Hand || sbContactPart == SbContactPart.Thigh) ? 1 : 0)) : ((sbContactPart == SbContactPart.Breast) ? 0.5f : ((float)((sbContactPart != SbContactPart.Floor) ? 1 : 0))));
		}
		return array;
	}
}
