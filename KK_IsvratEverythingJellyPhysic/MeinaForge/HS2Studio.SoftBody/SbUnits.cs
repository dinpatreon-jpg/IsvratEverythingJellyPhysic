using UnityEngine;

namespace HS2Studio.SoftBody;

internal static class SbUnits
{
	internal static float U => Mathf.Max(0.01f, SbMain.UnitsPerMeter);

	internal static float Len(float meters)
	{
		return meters * U;
	}

	internal static float LenToM(float units)
	{
		return units / U;
	}

	internal static Vector3 LenToM(Vector3 units)
	{
		return units / U;
	}

	internal static float LenToMm(float units)
	{
		return units / U * 1000f;
	}
}
