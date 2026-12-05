using System;

namespace HS2Studio.SoftBody;

internal static class SbGravityLoad
{

	internal static void Evaluate(SbV3 q, SbV3 gravity, float span, out SbV3 gradient, out SbV3 diagonal, out SbV3 off)
	{
		double num = Math.Sqrt(gravity.Sqr);
		if (num < 1E-08)
		{
			gradient = (diagonal = (off = default(SbV3)));
			return;
		}
		double num2 = Math.Max(0.02, span);
		double num3 = (double)q.x + (double)gravity.x * num2 / num;
		double num4 = (double)q.y + (double)gravity.y * num2 / num;
		double num5 = (double)q.z + (double)gravity.z * num2 / num;
		double num6 = Math.Sqrt(num3 * num3 + num4 * num4 + num5 * num5);
		double num7 = num / (num2 * num2);
		double num8 = num7 * num6;
		double num9 = ((num6 > 1E-12) ? (num7 / num6) : 0.0);
		gradient = new SbV3((float)(num8 * num3 - (double)gravity.x), (float)(num8 * num4 - (double)gravity.y), (float)(num8 * num5 - (double)gravity.z));
		diagonal = new SbV3((float)(num8 + num9 * num3 * num3), (float)(num8 + num9 * num4 * num4), (float)(num8 + num9 * num5 * num5));
		off = new SbV3((float)(num9 * num3 * num4), (float)(num9 * num3 * num5), (float)(num9 * num4 * num5));
	}

	internal static SbV3 Solve(SbV3 diagonal, SbV3 off, SbV3 rhs)
	{
		double num = Math.Sqrt(diagonal.x);
		double num2 = (double)off.x / num;
		double num3 = (double)off.y / num;
		double num4 = Math.Sqrt(Math.Max(1E-12, (double)diagonal.y - num2 * num2));
		double num5 = ((double)off.z - num2 * num3) / num4;
		double num6 = Math.Sqrt(Math.Max(1E-12, (double)diagonal.z - num3 * num3 - num5 * num5));
		double num7 = (double)rhs.x / num;
		double num8 = ((double)rhs.y - num2 * num7) / num4;
		double num9 = ((double)rhs.z - num3 * num7 - num5 * num8) / num6;
		num9 /= num6;
		num8 = (num8 - num5 * num9) / num4;
		num7 = (num7 - num2 * num8 - num3 * num9) / num;
		return new SbV3((float)num7, (float)num8, (float)num9);
	}

	internal static SbV3 Project(SbV3 q, ref SbV3 lambda, float h, SbV3 gravity, float span)
	{
		SbV3 sbV = default(SbV3);
		float num = h * h;
		for (int i = 0; i < 2; i++)
		{
			Evaluate(q + sbV, gravity, span, out var gradient, out var diagonal, out var off);
			SbV3 sbV2 = Solve(new SbV3(1f, 1f, 1f) + diagonal * num, off * num, (lambda + gradient * num) * -1f);
			sbV += sbV2;
			lambda += sbV2;
		}
		return sbV;
	}
}
