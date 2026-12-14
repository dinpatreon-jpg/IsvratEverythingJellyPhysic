using System;

namespace HS2Studio.SoftBody;

/// <summary>
/// The skin of one soft part as the touching bodies meet it, to tell whose
/// a body lying under the skin is: the skin's it lies nearest to. A skin
/// point further from it than that leaves it alone. An arm under a breast
/// is the underside's - not the nipple's, whose line happens to run down to
/// it through the whole breast; a hand on one side is not the far side's.
/// Filled once a solve (Begin, Add) and only read after, from any thread.
/// </summary>
internal sealed class SbOwnSkin
{
	/// <summary>A skin point takes a body in full while no other skin lies
	/// nearer to it by more than FullShare of the flesh over it (FullMm at
	/// least), and not at all once one lies nearer by NoneShare of it
	/// (NoneMm at least): a line within 37 degrees of the body's shortest
	/// way out takes it, one past 60 does not. A body under less than
	/// NoneMm of flesh is always taken.</summary>
	internal static float FullShare = 0.2f;

	internal static float NoneShare = 0.5f;

	internal static float FullMm = 6f;

	internal static float NoneMm = 15f;

	private float[] px = new float[0];

	private float[] py = new float[0];

	private float[] pz = new float[0];

	private int count;

	private float fullSlack;

	private float noneSlack;

	/// <summary>Starts a new set of at most capacity points; units = world
	/// units a metre.</summary>
	internal void Begin(int capacity, float units)
	{
		if (px.Length < capacity)
		{
			px = new float[capacity];
			py = new float[capacity];
			pz = new float[capacity];
		}
		count = 0;
		fullSlack = FullMm * 0.001f * units;
		noneSlack = NoneMm * 0.001f * units;
	}

	internal void Add(SbV3 p)
	{
		if (count < px.Length)
		{
			px[count] = p.x;
			py[count] = p.y;
			pz[count] = p.z;
			count++;
		}
	}

	internal void Clear()
	{
		count = 0;
	}

	/// <summary>How much of a body a skin point takes (0..1): (x, y, z) =
	/// the body's near face on the point's line, cover = how far under the
	/// point that is (world units).</summary>
	internal float Share(float x, float y, float z, float cover)
	{
		int num = count;
		if (num == 0)
		{
			return 1f;
		}
		float num2 = cover - Math.Max(NoneShare * cover, noneSlack);
		if (!(num2 > 0f))
		{
			return 1f;
		}
		float num3 = cover - Math.Max(FullShare * cover, fullSlack);
		float num4 = num2 * num2;
		float num5 = float.MaxValue;
		float[] array = px;
		float[] array2 = py;
		float[] array3 = pz;
		for (int i = 0; i < num; i++)
		{
			float num6 = array[i] - x;
			float num7 = array2[i] - y;
			float num8 = array3[i] - z;
			float num9 = num6 * num6 + num7 * num7 + num8 * num8;
			if (num9 < num5)
			{
				num5 = num9;
				if (num5 <= num4)
				{
					return 0f;
				}
			}
		}
		if (num5 >= num3 * num3)
		{
			return 1f;
		}
		float num10 = ((float)Math.Sqrt(num5) - num2) / (num3 - num2);
		return num10 * num10 * (3f - 2f * num10);
	}
}
