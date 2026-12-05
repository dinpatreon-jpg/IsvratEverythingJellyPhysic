using System;

namespace HS2Studio.SoftBody;

internal sealed class SbTissueStructure
{
	private struct Fiber
	{
		internal int A;

		internal int B;

		internal int C;

		internal int D;

		internal float B1;

		internal float B2;

		internal float B3;

		internal float RestLength;

		internal float Volume;

		internal float Weight;

		internal double Lambda;
	}

	internal struct MaterialPoint
	{
		internal float Shear;

		internal float Memory;

		internal float Fast;

		internal float Slow;

		internal float Mix;
	}

	private readonly SbVolumeCore core;

	private readonly SbRheology memory;

	private readonly float[] region;

	private readonly float[] edgeRegion;

	private readonly float[] shear;

	private readonly float[] chest;

	private readonly float[] chestEdge;

	private readonly float[] spatialShear;

	private readonly float[] spatialMemory;

	private readonly float[] spatialFast;

	private readonly float[] spatialSlow;

	private readonly float[] spatialMix;

	private float lastVariation = -1f;

	private bool chestEnabled;

	private readonly Fiber[] fibers;

	private float lastContrast = -1f;

	internal float Contrast;

	internal float FiberStrength;

	internal float Modulus;

	internal float MinShear = 1f;

	internal float MaxShear = 1f;

	internal SbTissueStructure(SbVolumeCore c, SbRheology rheology, SbVolumeCage cage)
	{
		core = c;
		memory = rheology;
		region = new float[c.Tets.Length];
		shear = new float[c.Tets.Length];
		chest = new float[c.Tets.Length];
		chestEdge = new float[c.Edges.Length / 2];
		edgeRegion = new float[c.Edges.Length / 2];
		fibers = new Fiber[c.Tets.Length];
		spatialShear = new float[c.Tets.Length];
		spatialMemory = new float[edgeRegion.Length];
		spatialFast = new float[edgeRegion.Length];
		spatialSlow = new float[edgeRegion.Length];
		spatialMix = new float[edgeRegion.Length];
		SbV3[] points = cage.Points;
		float num = float.MaxValue;
		float num2 = float.MinValue;
		float num3 = num;
		float num4 = num2;
		SbV3[] array = points;
		for (int i = 0; i < array.Length; i++)
		{
			SbV3 sbV = array[i];
			num = Math.Min(num, sbV.x);
			num2 = Math.Max(num2, sbV.x);
			num3 = Math.Min(num3, sbV.y);
			num4 = Math.Max(num4, sbV.y);
		}
		float num5 = (num + num2) * 0.5f;
		float num6 = (num3 + num4) * 0.5f;
		float num7 = Math.Max(0.02f, (num2 - num) * 0.5f);
		float num8 = Math.Max(0.02f, (num4 - num3) * 0.5f);
		SbV3 tip = points[2 * cage.SurfaceCount];
		float height = Math.Max(0.025f, num4 - tip.y);
		MaterialPoint[] array2 = new MaterialPoint[points.Length];
		float num9 = Math.Max(0.03f, tip.z - points[0].z);
		for (int j = 0; j < points.Length; j++)
		{
			float wall = SbVolumeMaterial.Clamp((points[j].z - points[j % cage.SurfaceCount].z) / num9, 0f, 1.4f);
			array2[j] = ((cage.Materials != null) ? cage.Materials[j] : MaterialAt((points[j].x - num5) / num7, (points[j].y - num6) / num8, (float)(j / cage.SurfaceCount) * 0.5f, wall));
		}
		for (int k = 0; k < region.Length; k++)
		{
			SbVolumeCore.Tet tet = c.Tets[k];
			SbV3 sbV2 = (points[tet.A] + points[tet.B] + points[tet.C] + points[tet.D]) * 0.25f;
			float depth = (float)(tet.A / cage.SurfaceCount + tet.B / cage.SurfaceCount + tet.C / cage.SurfaceCount + tet.D / cage.SurfaceCount) * 0.125f;
			float num10 = (sbV2.x - num5) / num7;
			float num11 = (sbV2.y - num6) / num8;
			region[k] = Region(num10, num11, depth);
			spatialShear[k] = (array2[tet.A].Shear + array2[tet.B].Shear + array2[tet.C].Shear + array2[tet.D].Shear) * 0.25f;
			chest[k] = (Chest(points[tet.A], tip, height) + Chest(points[tet.B], tip, height) + Chest(points[tet.C], tip, height) + Chest(points[tet.D], tip, height)) * 0.25f;
			SbV3 b = new SbV3(-0.32f * num10, 0.9f - 0.2f * num11, -0.8f);
			b /= (float)Math.Sqrt(b.Sqr);
			fibers[k] = new Fiber
			{
				A = tet.A,
				B = tet.B,
				C = tet.C,
				D = tet.D,
				B1 = SbV3.Dot(tet.G1, b),
				B2 = SbV3.Dot(tet.G2, b),
				B3 = SbV3.Dot(tet.G3, b),
				Volume = tet.Volume,
				Weight = 0.35f + 0.65f * region[k]
			};
		}
		for (int l = 0; l < edgeRegion.Length; l++)
		{
			int num12 = c.Edges[2 * l];
			int num13 = c.Edges[2 * l + 1];
			SbV3 sbV3 = (points[num12] + points[num13]) * 0.5f;
			edgeRegion[l] = Region((sbV3.x - num5) / num7, (sbV3.y - num6) / num8, (float)(num12 / cage.SurfaceCount + num13 / cage.SurfaceCount) * 0.25f);
			chestEdge[l] = (Chest(points[num12], tip, height) + Chest(points[num13], tip, height)) * 0.5f;
			spatialMemory[l] = (array2[num12].Memory + array2[num13].Memory) * 0.5f;
			spatialFast[l] = (array2[num12].Fast + array2[num13].Fast) * 0.5f;
			spatialSlow[l] = (array2[num12].Slow + array2[num13].Slow) * 0.5f;
			spatialMix[l] = (array2[num12].Mix + array2[num13].Mix) * 0.5f;
		}
	}

	internal static MaterialPoint MaterialAt(float x, float y, float depth, float wall)
	{
		float num = (float)Math.Exp(-3.2 * (double)wall);
		float num2 = Smooth((y + 0.25f) / 1.15f);
		float num3 = 1f - Smooth((y + 0.8f) / 1.15f);
		float num4 = (float)Math.Exp(-1.8 * (double)x * (double)x - 2.2 * (double)(y - 0.15f) * (double)(y - 0.15f) - (double)(5f * (depth - 0.46f) * (depth - 0.46f)));
		float num5 = Smooth((depth - 0.35f) / 0.65f);
		float num6 = num3 * (1f - num);
		MaterialPoint result = default(MaterialPoint);
		result.Shear = 0.85f * num + 0.7f * num4 + 0.2f * num2 - 0.45f * num6 - 0.16f * num5;
		result.Memory = 0.35f * num + 0.75f * num4 + 0.25f * num2 + 0.3f * num6;
		result.Fast = 0.45f * num5 + 0.55f * num6 - 0.5f * num;
		result.Slow = 0.8f * num4 + 0.65f * num6 - 0.35f * num;
		result.Mix = 0.25f + 0.4f * num4 + 0.2f * num6 - 0.12f * num;
		return result;
	}

	internal void ConfigureSpatial(float variation, float localResponse, float mu, float hardening)
	{
		variation = SbVolumeMaterial.Clamp(variation, 0f, 100f);
		Contrast = variation;
		lastContrast = -1f;
		float num = SbVolumeMaterial.Clamp(localResponse, 0f, 316.22778f) * 0.01f;
		Modulus = 0f;
		FiberStrength = 0f;
		memory.Distributed = true;
		memory.Modulus = (0.45f * mu + 0.12f * hardening) * 4f * num * num;
		if (lastVariation == variation)
		{
			return;
		}
		lastVariation = variation;
		float num2 = variation * 0.01f;
		double num3 = 0.0;
		double num4 = 0.0;
		for (int i = 0; i < shear.Length; i++)
		{
			shear[i] = (float)Math.Exp(2.1 * (double)num2 * (double)spatialShear[i]);
			SbVolumeCore.Tet tet = core.Tets[i];
			if (core.InvMass[tet.A] + core.InvMass[tet.B] + core.InvMass[tet.C] + core.InvMass[tet.D] != 0f)
			{
				num3 += (double)(tet.Volume * shear[i]);
				num4 += (double)tet.Volume;
			}
		}
		float num5 = ((num4 > 0.0) ? ((float)(num3 / num4)) : 1f);
		MinShear = float.MaxValue;
		MaxShear = 0f;
		for (int j = 0; j < shear.Length; j++)
		{
			core.Tets[j].ShearScale = shear[j] / num5;
			MinShear = Math.Min(MinShear, shear[j] / num5);
			MaxShear = Math.Max(MaxShear, shear[j] / num5);
		}
		for (int k = 0; k < edgeRegion.Length; k++)
		{
			memory.MaterialScale[k] = (float)Math.Exp(1.8 * (double)num2 * (double)spatialMemory[k]);
			memory.FastTime[k] = 0.02f * (float)Math.Exp(1.3 * (double)num2 * (double)spatialFast[k]);
			memory.SlowTime[k] = 0.115f * (float)Math.Exp(1.4 * (double)num2 * (double)spatialSlow[k]);
			memory.SlowFraction[k] = 0.45f + num2 * (spatialMix[k] - 0.45f);
		}
		memory.NormalizeMaterial();
	}

	private static float Smooth(float x)
	{
		x = SbVolumeMaterial.Clamp(x, 0f, 1f);
		return x * x * x * (10f + x * (-15f + 6f * x));
	}

	private static float Chest(SbV3 p, SbV3 tip, float height)
	{
		float num = Smooth(((p.y - tip.y) / height - 0.5f) / 0.43f);
		float num2 = Smooth(((tip.z - p.z) / Math.Max(0.04f, tip.z) - 0.25f) / 0.45f);
		return num * num2;
	}

	internal void SetChestSupport(bool enabled)
	{
		if (chestEnabled != enabled)
		{
			chestEnabled = enabled;
			for (int i = 0; i < chest.Length; i++)
			{
				core.Tets[i].UpperChest = (enabled ? chest[i] : 0f);
			}
			if (core.EdgeViscosityScale == null)
			{
				core.EdgeViscosityScale = new float[chestEdge.Length];
			}
			for (int j = 0; j < chestEdge.Length; j++)
			{
				core.EdgeViscosityScale[j] = (enabled ? (1f + 8f * chestEdge[j]) : 1f);
			}
		}
	}

	private static float Region(float x, float y, float depth)
	{
		return (float)(Math.Exp(-1.8 * (double)(x * x + (y - 0.12f) * (y - 0.12f))) * (0.35 + 0.65 * Math.Sin(Math.PI * (double)depth)));
	}

	internal void Configure(float contrast, float fiberStrength, float mu, float hardening)
	{
		memory.Distributed = false;
		lastVariation = -1f;
		Contrast = SbVolumeMaterial.Clamp(contrast, 0f, 100f);
		FiberStrength = SbVolumeMaterial.Clamp(fiberStrength, 0f, 100f);
		float num = FiberStrength * 0.01f;
		Modulus = 6f * (mu + 0.15f * hardening) * num * num;
		if (Contrast == lastContrast)
		{
			return;
		}
		lastContrast = Contrast;
		float num2 = Contrast * 0.01f;
		double num3 = 0.0;
		double num4 = 0.0;
		for (int i = 0; i < region.Length; i++)
		{
			shear[i] = (float)Math.Exp(1.8 * (double)num2 * (double)(region[i] - 0.5f));
			SbVolumeCore.Tet tet = core.Tets[i];
			if (core.InvMass[tet.A] + core.InvMass[tet.B] + core.InvMass[tet.C] + core.InvMass[tet.D] != 0f)
			{
				num3 += (double)(tet.Volume * shear[i]);
				num4 += (double)tet.Volume;
			}
		}
		float num5 = ((num4 > 0.0) ? ((float)(num3 / num4)) : 1f);
		MinShear = float.MaxValue;
		MaxShear = 0f;
		for (int j = 0; j < shear.Length; j++)
		{
			shear[j] /= num5;
			core.Tets[j].ShearScale = shear[j];
			MinShear = Math.Min(MinShear, shear[j]);
			MaxShear = Math.Max(MaxShear, shear[j]);
		}
		memory.SetMaterialProfile(edgeRegion, num2);
	}

	internal void Refit()
	{
		if (!(Modulus <= 0f))
		{
			for (int i = 0; i < fibers.Length; i++)
			{
				Fiber fiber = fibers[i];
				fiber.RestLength = (float)Math.Sqrt(((core.Rest[fiber.B] - core.Rest[fiber.A]) * fiber.B1 + (core.Rest[fiber.C] - core.Rest[fiber.A]) * fiber.B2 + (core.Rest[fiber.D] - core.Rest[fiber.A]) * fiber.B3).Sqr);
				fibers[i] = fiber;
			}
		}
	}

	internal void Begin()
	{
		if (!(Modulus <= 0f))
		{
			for (int i = 0; i < fibers.Length; i++)
			{
				fibers[i].Lambda = 0.0;
			}
		}
	}

	internal static double TensileCoordinate(double strain, out double derivative)
	{
		if (strain <= 0.0)
		{
			derivative = 0.0;
			return 0.0;
		}
		derivative = strain * (strain + 0.12) / ((strain + 0.06) * (strain + 0.06));
		return strain * strain / (strain + 0.06);
	}

	internal void Project(float h)
	{
		if (Modulus <= 0f)
		{
			return;
		}
		for (int i = 0; i < fibers.Length; i++)
		{
			Fiber fiber = fibers[i];
			float num = core.InvMass[fiber.A];
			float num2 = core.InvMass[fiber.B];
			float num3 = core.InvMass[fiber.C];
			float num4 = core.InvMass[fiber.D];
			if (num + num2 + num3 + num4 == 0f || fiber.RestLength < 1E-06f)
			{
				continue;
			}
			float num5 = 0f - fiber.B1 - fiber.B2 - fiber.B3;
			SbV3 sbV = (core.X[fiber.B] - core.X[fiber.A]) * fiber.B1 + (core.X[fiber.C] - core.X[fiber.A]) * fiber.B2 + (core.X[fiber.D] - core.X[fiber.A]) * fiber.B3;
			double num6 = Math.Sqrt(sbV.Sqr);
			if (!(num6 < 1E-09))
			{
				double derivative;
				double num7 = TensileCoordinate(num6 / (double)fiber.RestLength - 1.0, out derivative);
				if (derivative == 0.0)
				{
					fibers[i].Lambda = 0.0;
					continue;
				}
				double num8 = derivative / (double)fiber.RestLength;
				double num9 = 1.0 / ((double)Modulus * (double)fiber.Weight * (double)fiber.Volume * (double)h * (double)h);
				double num10 = num8 * num8 * (double)(num * num5 * num5 + num2 * fiber.B1 * fiber.B1 + num3 * fiber.B2 * fiber.B2 + num4 * fiber.B3 * fiber.B3) + num9;
				double num11 = (0.0 - num7 - num9 * fiber.Lambda) / num10;
				fibers[i].Lambda += num11;
				SbV3 sbV2 = sbV * (float)(num11 * num8 / num6);
				core.X[fiber.A] = core.X[fiber.A] + sbV2 * (num * num5);
				core.X[fiber.B] = core.X[fiber.B] + sbV2 * (num2 * fiber.B1);
				core.X[fiber.C] = core.X[fiber.C] + sbV2 * (num3 * fiber.B2);
				core.X[fiber.D] = core.X[fiber.D] + sbV2 * (num4 * fiber.B3);
			}
		}
	}
}
