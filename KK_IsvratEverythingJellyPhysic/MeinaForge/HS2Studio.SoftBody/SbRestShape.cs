using System;

namespace HS2Studio.SoftBody;

internal static class SbRestShape
{

    internal static float Angle(float degrees)
	{
		if (!Finite(degrees))
		{
			return 0f;
		}
		return Math.Max(-30f, Math.Min(30f, degrees));
	}

	internal static float Depth(float percent)
	{
		if (!Finite(percent))
		{
			return 0f;
		}
		return Math.Max(-50f, Math.Min(50f, percent));
	}

	private static bool Finite(float v)
	{
		if (!float.IsNaN(v))
		{
			return !float.IsInfinity(v);
		}
		return false;
	}

	internal static bool Neutral(float lift, float outward, float depth)
	{
		if (Angle(lift) == 0f && Angle(outward) == 0f)
		{
			return Depth(depth) == 0f;
		}
		return false;
	}

	internal static SbV3 Edit(SbV3 r, SbV3 x, SbV3 y, SbV3 z, float lift, float outward, float depth, float side)
	{
		float num = Depth(depth) * 0.01f;
		float num2 = Angle(outward) * side * ((float)Math.PI / 180f);
		float num3 = (0f - Angle(lift)) * ((float)Math.PI / 180f);
		SbV3 sbV = r;
		if (num != 0f)
		{
			sbV += z * (SbV3.Dot(sbV, z) * num);
		}
		if (num2 != 0f)
		{
			sbV = Rotate(sbV, y, num2);
		}
		if (num3 != 0f)
		{
			sbV = Rotate(sbV, x, num3);
		}
		return sbV - r;
	}

	private static SbV3 Rotate(SbV3 v, SbV3 k, float angle)
	{
		float num = (float)Math.Cos(angle);
		float num2 = (float)Math.Sin(angle);
		return v * num + SbV3.Cross(k, v) * num2 + k * (SbV3.Dot(k, v) * (1f - num));
	}
}
