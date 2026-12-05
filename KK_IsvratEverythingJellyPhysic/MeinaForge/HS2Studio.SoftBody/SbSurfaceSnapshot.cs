using System.Collections.Generic;

namespace HS2Studio.SoftBody;

internal sealed class SbSurfaceSnapshot
{
	internal readonly List<SbContactSurfaceRig.Frame> Frames = new List<SbContactSurfaceRig.Frame>();

	internal readonly List<bool> Own = new List<bool>();

	internal SbObjectFrame Objects;

	internal int Receiver;

	private static readonly float[] BreastOwnShares = Shares(own: true);

	private static readonly float[] NoShares = new float[16];

	/// <summary>Own body on own breasts: only with "Own hands press" (1.0.6).</summary>
	internal static float[] BreastOwn => SbMain.MeshContactSelf ? BreastOwnShares : NoShares;

	internal static readonly float[] BreastOther = Shares(own: false);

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
