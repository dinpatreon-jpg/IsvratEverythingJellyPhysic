using System;

namespace HS2Studio.SoftBody;

internal struct SbPoseGravity
{
	private float upright;

	private float inverted;

	private float forward;

	private float back;

	private float side;

	internal void Configure(float u, float i, float f, float b, float s, float blend)
	{
		upright += (Limit(u) - upright) * blend;
		inverted += (Limit(i) - inverted) * blend;
		forward += (Limit(f) - forward) * blend;
		back += (Limit(b) - back) * blend;
		side += (Limit(s) - side) * blend;
	}

	private static float Limit(float value)
	{
		if (!float.IsNaN(value) && !float.IsInfinity(value))
		{
			return Math.Max(0f, Math.Min(6f, value));
		}
		return 0.65f;
	}

	internal SbV3 Apply(SbV3 gravity, SbV3 x, SbV3 y, SbV3 z)
	{
		float num = SbV3.Dot(gravity, x);
		float num2 = SbV3.Dot(gravity, y);
		float num3 = SbV3.Dot(gravity, z);
		return x * (num * side) + y * (num2 * ((num2 >= 0f) ? inverted : upright)) + z * (num3 * ((num3 >= 0f) ? forward : back));
	}
}
