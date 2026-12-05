using System;

namespace HS2Studio.SoftBody;

internal static class SbVolumeScale
{

	internal static float DirectionUnits(float shown)
	{
		float num = Math.Max(0f, Math.Min(100f, shown));
		float num2 = Math.Max(0f, (num - 50f) / 50f);
		float num3 = num2 * num2;
		float num4 = num3 * num3;
		float num5 = num4 * num4;
		return num + 50f * num5;
	}
}
