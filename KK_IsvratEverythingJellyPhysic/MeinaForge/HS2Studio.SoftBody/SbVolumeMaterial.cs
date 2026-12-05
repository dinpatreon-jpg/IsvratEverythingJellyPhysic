using System;

namespace HS2Studio.SoftBody;

internal struct SbVolumeMaterial
{
	internal float Mu;

	internal float Hardening;

	internal float Bulk;

	internal float LocalBulk;

	internal float Drag;

	internal float Viscosity;

	internal float Speed;

	internal float Hz;

	internal float Density;

	internal float SupportHz;

	internal float ModalDamping;

	internal float FiberHardening;

	internal float InputResponseTime;

	internal float MemoryModulus;

	internal float RelaxationTime;

	internal float ModalDecayRate;

	internal static float Clamp(float v, float lo, float hi)
	{
		return Math.Max(lo, Math.Min(hi, v));
	}

	internal static SbVolumeMaterial Anatomy(float softness, float quickness, float bounce, float baseMass, float massOffset, float responseSharpness = 50f)
	{
		SbVolumeMaterial result = From(softness, quickness, bounce, baseMass, massOffset, 30f, responseSharpness);
		result.FiberHardening = 100000f;
		double num = Clamp(softness / 100f, 0f, 1.7f);
		double num2 = 4000.0 * Math.Exp(-5.2 * Math.Pow(num, 2.43));
		double x = 1680.0 * Math.Sqrt(num2 / 450.0);
		double x2 = 1026.7024;
		result.Hardening = (float)(Math.Pow(Math.Pow(x, 8.0) + Math.Pow(x2, 8.0), 0.125) * Math.Exp(-0.32656 * Math.Log(1.0 + Math.Exp((num - 1.15) / 0.08))));
		result.InputResponseTime = 0.025f;
		result.SupportHz *= (float)Math.Pow(8.0, (Clamp(responseSharpness, 0f, 100f) - 50f) / 100f);
		return result;
	}

	internal static SbVolumeMaterial From(float softness, float quickness, float bounce, float baseMass, float massOffset, float tissueViscosity = 35f, float responseSharpness = 50f)
	{
		float num = Clamp(softness / 100f, 0f, 1.7f);
		float num2 = Clamp(bounce, 0f, 1f);
		float num3 = (float)Math.Pow(2.0, 2f * Clamp(quickness, -1f, 1f));
		float num4 = num3 * num3;
		float num5 = 4000f * (float)Math.Exp(-5.2 * Math.Pow(num, 2.43));
		float num6 = Clamp(baseMass + Clamp(massOffset, -2f, 4f), baseMass * 0.125f, baseMass * 8f);
		float num7 = Clamp(tissueViscosity / 100f, 0f, 1f);
		SbVolumeMaterial result = default(SbVolumeMaterial);
		result.Mu = num5 * num4;
		result.Hardening = Math.Max(1400f, 2400f * (float)Math.Sqrt(num5 / 450f));
		result.Bulk = 67500f;
		result.LocalBulk = 3600f;
		result.Drag = 0.05f;
		result.Viscosity = 240f * (float)Math.Pow(Clamp(tissueViscosity / 100f, 0f, 1f), 2.0);
		result.SupportHz = 1.1f * (float)Math.Pow(num3, 0.75);
		result.ModalDamping = 0.1f + 0.85f * (float)Math.Pow(1f - num2, 1.5);
		result.ModalDecayRate = 2f * (float)Math.Log(2.0) / (0.075f * (float)Math.Pow(32.0, num2));
		result.FiberHardening = 600000f;
		result.InputResponseTime = 0.004f * (float)Math.Pow(39.0625, 1f - Clamp(responseSharpness / 100f, 0f, 1f));
		result.MemoryModulus = (80f + 2f * (float)Math.Sqrt(num5 * num4 * 1400f)) * num7 * num7;
		result.RelaxationTime = 0.025f + 0.16f * num7;
		result.Speed = num3;
		result.Hz = 120f * Math.Max(1f, num3 * 0.5f);
		result.Density = 1000f * num6 / Math.Max(0.001f, baseMass);
		return result;
	}
}
