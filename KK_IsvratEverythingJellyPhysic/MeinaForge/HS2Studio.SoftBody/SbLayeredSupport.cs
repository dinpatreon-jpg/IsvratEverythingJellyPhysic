using System;

namespace HS2Studio.SoftBody;

internal sealed class SbLayeredSupport
{
	private readonly SbVolumeCore core;

	internal readonly float[] Relative;

	private readonly float[] gradient0;

	private readonly float[] gradient1;

	private readonly SbV3[] axes = new SbV3[3];

	private readonly SbV3[] extraRebound;

	private readonly double[] a = new double[3];

	private readonly double[] b = new double[3];

	private readonly double[] d = new double[3];

	private readonly double[] lambda0 = new double[3];

	private readonly double[] lambda1 = new double[3];

	internal float Mobility = 65f;

	internal SbV3 DirectionalStiffness = new SbV3(1f, 1f, 1f);

	internal float RelativeLoss;

	internal SbV3 CarrierQ0;

	internal SbV3 CarrierQ1;

	internal SbV3 CarrierV0;

	internal SbV3 CarrierV1;

	internal SbV3 MeanQ;

	internal SbV3 RelativeQ;

	private float modalMass;

	private double carrierElastic;

	private SbV3 gravityLambda;

	private float gravityProjection;

	private readonly float referenceGravityProjection;

	private readonly float referenceModalMassPerDensity;

	private readonly float[] referenceRelative;

	private float inertiaScale = 1f;

	private SbV3 loadGravity;

	internal SbLayeredSupport(SbVolumeCore c, SbVolumeCage cage)
	{
		core = c;
		Relative = new float[c.Rest.Length];
		gradient0 = new float[Relative.Length];
		gradient1 = new float[Relative.Length];
		extraRebound = new SbV3[c.Rest.Length];
		float num = float.MaxValue;
		float num2 = float.MinValue;
		SbV3[] points = cage.Points;
		for (int i = 0; i < points.Length; i++)
		{
			SbV3 sbV = points[i];
			num = Math.Min(num, sbV.y);
			num2 = Math.Max(num2, sbV.y);
		}
		double num3 = 0.0;
		double num4 = 0.0;
		double num5 = 0.0;
		for (int j = 0; j < Relative.Length; j++)
		{
			if (!c.Pinned[j])
			{
				float num6 = (float)(j / cage.SurfaceCount) * 0.5f;
				SbV3 sbV2 = cage.Points[j];
				float num7 = sbV2.x * sbV2.x + sbV2.y * sbV2.y;
				float num8 = (sbV2.y - num) / Math.Max(0.02f, num2 - num);
				Relative[j] = ((cage.RelativeBasis != null) ? cage.RelativeBasis[j] : (0.65f * (1f - num6) + 1.2f * num8 + 0.2f * (float)Math.Exp((double)(0f - num7) / 0.012)));
				double num9 = c.MotionWeight[j] * c.MotionWeight[j] / c.InvMass[j];
				num4 += num9 * (double)Relative[j];
				num3 += num9;
				num5 += (double)(c.MotionWeight[j] / c.InvMass[j]);
			}
		}
		gravityProjection = (float)(num5 / Math.Max(1E-12, num3));
		num4 /= Math.Max(1E-12, num3);
		double num10 = 0.0;
		for (int k = 0; k < Relative.Length; k++)
		{
			if (!c.Pinned[k])
			{
				Relative[k] = c.MotionWeight[k] * (Relative[k] - (float)num4);
				num10 += (double)(Relative[k] * Relative[k] / c.InvMass[k]);
			}
		}
		float num11 = (float)Math.Sqrt(num3 / Math.Max(1E-12, num10));
		for (int l = 0; l < Relative.Length; l++)
		{
			Relative[l] *= num11;
		}
		referenceRelative = (float[])Relative.Clone();
		referenceGravityProjection = gravityProjection;
		referenceModalMassPerDensity = (float)num3 / c.Density;
	}

	internal void RefreshMassBasis(bool neutral)
	{
		double num = 0.0;
		double num2 = 0.0;
		double num3 = 0.0;
		double num4 = 0.0;
		for (int i = 0; i < Relative.Length; i++)
		{
			if (core.InvMass[i] > 0f)
			{
				double num5 = 1.0 / (double)core.InvMass[i];
				double num6 = core.MotionWeight[i];
				num += num6 * num6 * num5;
				num2 += num6 * (double)referenceRelative[i] * num5;
				num4 += num6 * (double)Relative[i] * num5;
				num3 += num6 * num5;
			}
		}
		num = Math.Max(1E-12, num);
		num2 /= num;
		double num7 = 0.0;
		double num8 = 0.0;
		for (int j = 0; j < Relative.Length; j++)
		{
			if (core.InvMass[j] > 0f)
			{
				double num9 = (neutral ? ((double)referenceRelative[j]) : ((double)referenceRelative[j] - (double)core.MotionWeight[j] * num2));
				num7 += num9 * num9 / (double)core.InvMass[j];
				num8 += num9 * (double)Relative[j] / (double)core.InvMass[j];
			}
		}
		float num10 = (neutral ? 1f : ((float)Math.Sqrt(num / Math.Max(1E-12, num7))));
		float num11 = (float)(num4 / num);
		float num12 = (float)(num8 * (double)num10 / num);
		CarrierQ0 += CarrierQ1 * num11;
		CarrierV0 += CarrierV1 * num11;
		CarrierQ1 *= num12;
		CarrierV1 *= num12;
		for (int k = 0; k < Relative.Length; k++)
		{
			Relative[k] = (neutral ? referenceRelative[k] : ((referenceRelative[k] - core.MotionWeight[k] * (float)num2) * num10));
		}
		gravityProjection = (neutral ? referenceGravityProjection : ((float)(num3 / num)));
		inertiaScale = (neutral ? 1f : ((float)(num / (double)(referenceModalMassPerDensity * core.Density))));
		core.ProfileModalInertia = inertiaScale;
	}

	internal void ConfigureDirections(float mobility, float vertical, float horizontal, float forward)
	{
		Mobility = SbVolumeMaterial.Clamp(mobility, 0f, 100f);
		DirectionalStiffness = new SbV3(DirectionFactor(horizontal), DirectionFactor(vertical), DirectionFactor(forward));
	}

	internal static float DirectionFactor(float softness)
	{
		return (float)Math.Exp((double)(50f - SbVolumeMaterial.Clamp(softness, 0f, 150f)) * 0.04);
	}

	internal void Refit(float mu = 0f)
	{
		double num = 0.0;
		for (int i = 0; i < Relative.Length; i++)
		{
			if (core.InvMass[i] > 0f)
			{
				num += (double)(core.MotionWeight[i] * core.MotionWeight[i] / core.InvMass[i]);
			}
		}
		modalMass = (float)Math.Max(1E-09, num);
		loadGravity = core.LoadGravity * gravityProjection;
		core.GravityOmegaSquared = (float)(4.0 * Math.Sqrt(loadGravity.Sqr) / (double)(3f * Math.Max(0.02f, core.GravitySpan)));
		for (int j = 0; j < Relative.Length; j++)
		{
			if (core.InvMass[j] > 0f)
			{
				gradient0[j] = core.MotionWeight[j] / (core.InvMass[j] * modalMass);
				gradient1[j] = Relative[j] / (core.InvMass[j] * modalMass);
			}
		}
		axes[0] = core.AxisX;
		axes[2] = core.AxisZ;
		axes[1] = SbV3.Cross(axes[2], axes[0]);
		float num2 = Mobility * 0.01f;
		double num3 = 1.3 + 25.0 * Math.Pow(1f - num2, 3.0);
		double num4 = 1.6;
		double num5 = 1.0 + num4 * num4 / num3;
		double num6 = Math.PI * 2.0 * (double)Math.Max(0.05f, core.SupportHz);
		double num7 = num6 * num6;
		if (inertiaScale != 1f)
		{
			num6 /= Math.Sqrt(inertiaScale);
			num7 = num6 * num6;
		}
		for (int k = 0; k < 3; k++)
		{
			double num8 = k switch
			{
				1 => DirectionalStiffness.y, 
				0 => DirectionalStiffness.x, 
				_ => DirectionalStiffness.z, 
			};
			a[k] = num7 * num8 * num5;
			b[k] = num7 * num8 * num4;
			d[k] = num7 * num8 * num3;
		}
		RelativeLoss = (float)(num6 * Math.Sqrt(num3) * (0.3 + 0.7 * (double)(1f - num2)));
		double num9 = Math.PI * 2.0 * Math.Sqrt(Math.Max(0f, mu) / Math.Max(1f, core.Density)) / (double)(4f * Math.Max(0.03f, core.MotionScale));
		carrierElastic = num9 * num9;
		if (inertiaScale != 1f)
		{
			carrierElastic /= inertiaScale;
		}
	}

	internal void Reset()
	{
		CarrierQ0 = (CarrierQ1 = (CarrierV0 = (CarrierV1 = (MeanQ = (RelativeQ = default(SbV3))))));
		Begin();
	}

	internal void Begin()
	{
		Array.Clear(lambda0, 0, 3);
		Array.Clear(lambda1, 0, 3);
		gravityLambda = default(SbV3);
	}

	internal void Coordinates(SbV3[] values, out SbV3 q0, out SbV3 q1, bool positions = false)
	{
		q0 = (q1 = default(SbV3));
		for (int i = 0; i < Relative.Length; i++)
		{
			SbV3 sbV = values[i];
			if (positions)
			{
				sbV.x -= core.Rest[i].x;
				sbV.y -= core.Rest[i].y;
				sbV.z -= core.Rest[i].z;
			}
			float num = gradient0[i];
			float num2 = gradient1[i];
			q0.x += sbV.x * num;
			q0.y += sbV.y * num;
			q0.z += sbV.z * num;
			q1.x += sbV.x * num2;
			q1.y += sbV.y * num2;
			q1.z += sbV.z * num2;
		}
	}

	internal void Project(float h)
	{
		Coordinates(core.X, out var q, out var q2, positions: true);
		SbV3 sbV = default(SbV3);
		SbV3 sbV2 = default(SbV3);
		for (int i = 0; i < 3; i++)
		{
			double num = (a[i] * d[i] - b[i] * b[i]) * (double)h * (double)h;
			double num2 = d[i] / num;
			double num3 = (0.0 - b[i]) / num;
			double num4 = a[i] / num;
			double num5 = (double)(0f - SbV3.Dot(q, axes[i])) - num2 * lambda0[i] - num3 * lambda1[i];
			double num6 = (double)(0f - SbV3.Dot(q2, axes[i])) - num3 * lambda0[i] - num4 * lambda1[i];
			double num7 = (1.0 + num2) * (1.0 + num4) - num3 * num3;
			double num8 = ((1.0 + num4) * num5 - num3 * num6) / num7;
			double num9 = ((1.0 + num2) * num6 - num3 * num5) / num7;
			lambda0[i] += num8;
			lambda1[i] += num9;
			sbV += axes[i] * (float)num8;
			sbV2 += axes[i] * (float)num9;
		}
		if (loadGravity.Sqr > 1E-10f)
		{
			sbV += SbGravityLoad.Project(q + sbV, ref gravityLambda, h, loadGravity, core.GravitySpan);
		}
		for (int j = 0; j < Relative.Length; j++)
		{
			if (!core.Pinned[j])
			{
				float num10 = core.MotionWeight[j];
				float num11 = Relative[j];
				core.X[j].x = core.X[j].x + sbV.x * num10 + sbV2.x * num11;
				core.X[j].y = core.X[j].y + sbV.y * num10 + sbV2.y * num11;
				core.X[j].z = core.X[j].z + sbV.z * num10 + sbV2.z * num11;
			}
		}
	}

	internal void Dissipate(float h)
	{
		Coordinates(core.Velocity, out var _, out var q2);
		SbV3 sbV = q2 * (1f - (float)Math.Exp((0f - h) * RelativeLoss));
		for (int i = 0; i < Relative.Length; i++)
		{
			float num = Relative[i];
			core.Velocity[i].x -= sbV.x * num;
			core.Velocity[i].y -= sbV.y * num;
			core.Velocity[i].z -= sbV.z * num;
		}
	}

	internal void AdvanceCarrier(float dt)
	{
		Coordinates(core.Acceleration, out var q, out var q2);
		AdvanceLoadedCarrier(dt, q, q2);
		Coordinates(core.Q, out MeanQ, out RelativeQ);
	}

	private SbV3 ToLocal(SbV3 p)
	{
		return new SbV3(SbV3.Dot(p, axes[0]), SbV3.Dot(p, axes[1]), SbV3.Dot(p, axes[2]));
	}

	private SbV3 ToWorld(SbV3 p)
	{
		return axes[0] * p.x + axes[1] * p.y + axes[2] * p.z;
	}

	private static float Part(SbV3 p, int i)
	{
		return i switch
		{
			1 => p.y, 
			0 => p.x, 
			_ => p.z, 
		};
	}

	private static void Put(ref SbV3 p, int i, float x)
	{
		switch (i)
		{
		case 0:
			p.x = x;
			break;
		case 1:
			p.y = x;
			break;
		default:
			p.z = x;
			break;
		}
	}

	private void AdvanceLoadedCarrier(float dt, SbV3 force0, SbV3 force1)
	{
		// The caller bounds the span (SbVolume.GridSteps).
		float num = Math.Min(SbClock.LongestSpan, Math.Max(0f, dt));
		if (num <= 0f)
		{
			return;
		}
		int num2 = Math.Max(1, (int)Math.Ceiling(num * 120f));
		float num3 = num / (float)num2;
		float num4 = num3 * num3;
		SbV3 gravity = ToLocal(loadGravity);
		float gravitySpan = core.GravitySpan;
		SbV3 sbV = ToLocal(CarrierQ0);
		SbV3 sbV2 = ToLocal(CarrierQ1);
		SbV3 p = ToLocal(CarrierV0);
		SbV3 p2 = ToLocal(CarrierV1);
		SbV3 p3 = ToLocal(force0) * -1f;
		SbV3 p4 = ToLocal(force1) * -1f;
		SbV3 p5 = default(SbV3);
		SbV3 p6 = default(SbV3);
		SbV3 p7 = default(SbV3);
		SbV3 p8 = default(SbV3);
		SbV3 p9 = default(SbV3);
		SbV3 p10 = default(SbV3);
		double num5 = 2.0 * Math.Sqrt(2.0 * Math.Sqrt(gravity.Sqr) / (double)Math.Max(0.02f, gravitySpan));
		for (int i = 0; i < 3; i++)
		{
			double num6 = 0.5 * Math.Atan2(2.0 * b[i], a[i] - d[i]);
			double num7 = Math.Cos(num6);
			double num8 = Math.Sin(num6);
			double num9 = Math.Sqrt(num7 * num7 * a[i] + 2.0 * num7 * num8 * b[i] + num8 * num8 * d[i] + carrierElastic);
			double num10 = Math.Sqrt(num8 * num8 * a[i] - 2.0 * num7 * num8 * b[i] + num7 * num7 * d[i] + carrierElastic);
			double num11 = 2.0 * (num7 * num7 * num9 + num8 * num8 * num10) + num5;
			double num12 = 2.0 * num7 * num8 * (num9 - num10);
			double num13 = 2.0 * (num8 * num8 * num9 + num7 * num7 * num10);
			double num14 = 1.0 + (double)num3 * num11 + (double)num4 * (a[i] + carrierElastic);
			double num15 = (double)num3 * num12 + (double)num4 * b[i];
			double num16 = 1.0 + (double)num3 * num13 + (double)num4 * (d[i] + carrierElastic);
			Put(ref p5, i, (float)num11);
			Put(ref p6, i, (float)num12);
			Put(ref p7, i, (float)num13);
			Put(ref p8, i, (float)num15);
			Put(ref p9, i, (float)num16);
			Put(ref p10, i, (float)(num14 - num15 * num15 / num16));
		}
		for (int j = 0; j < num2; j++)
		{
			SbV3 p11 = default(SbV3);
			SbV3 p12 = default(SbV3);
			for (int k = 0; k < 3; k++)
			{
				float num17 = Part(sbV, k);
				float num18 = Part(sbV2, k);
				float num19 = num17 + num3 * Part(p, k) + num3 * (Part(p5, k) * num17 + Part(p6, k) * num18) + num4 * Part(p3, k);
				float num20 = num18 + num3 * Part(p2, k) + num3 * (Part(p6, k) * num17 + Part(p7, k) * num18) + num4 * Part(p4, k);
				Put(ref p11, k, num19 - Part(p8, k) / Part(p9, k) * num20);
				Put(ref p12, k, num20);
			}
			SbV3 sbV3 = sbV;
			for (int l = 0; l < ((!(gravity.Sqr > 1E-10f)) ? 1 : 3); l++)
			{
				SbGravityLoad.Evaluate(sbV3, gravity, gravitySpan, out var gradient, out var diagonal, out var off);
				SbV3 sbV4 = new SbV3(p10.x * sbV3.x, p10.y * sbV3.y, p10.z * sbV3.z) + gradient * num4 - p11;
				sbV3 += SbGravityLoad.Solve(p10 + diagonal * num4, off * num4, sbV4 * -1f);
			}
			SbV3 sbV5 = new SbV3((p12.x - p8.x * sbV3.x) / p9.x, (p12.y - p8.y * sbV3.y) / p9.y, (p12.z - p8.z * sbV3.z) / p9.z);
			p = (sbV3 - sbV) / num3;
			p2 = (sbV5 - sbV2) / num3;
			sbV = sbV3;
			sbV2 = sbV5;
		}
		CarrierQ0 = ToWorld(sbV);
		CarrierQ1 = ToWorld(sbV2);
		CarrierV0 = ToWorld(p);
		CarrierV1 = ToWorld(p2);
	}

	internal bool AddRebound(SbV3[] positions, float gain, SbCurvatureGradient continuity = null, SbReboundProfile profile = null)
	{
		bool flag = false;
		bool flag2 = false;
		for (int i = 0; i < positions.Length; i++)
		{
			if (!core.Pinned[i])
			{
				float num = gain * ((profile != null) ? profile.Gain[i] : 1f);
				flag = flag || num != 1f;
				flag2 = flag2 || num > 1f;
			}
		}
		if (!flag)
		{
			return false;
		}
		for (int j = 0; j < positions.Length; j++)
		{
			SbV3 sbV = CarrierQ0 * core.MotionWeight[j] + CarrierQ1 * Relative[j];
			extraRebound[j] = positions[j] - core.Rest[j] - sbV;
			float num2 = gain * ((profile != null) ? profile.Gain[j] : 1f);
			if (num2 < 1f)
			{
				positions[j] += extraRebound[j] * (num2 - 1f);
			}
		}
		if (flag2)
		{
			continuity?.RelaxRebound(extraRebound);
			for (int k = 0; k < positions.Length; k++)
			{
				float num3 = gain * ((profile != null) ? profile.Gain[k] : 1f);
				if (num3 > 1f)
				{
					positions[k] += extraRebound[k] * (num3 - 1f);
				}
			}
		}
		return true;
	}

	internal SbV3[] Save()
	{
		return new SbV3[6] { CarrierQ0, CarrierQ1, CarrierV0, CarrierV1, MeanQ, RelativeQ };
	}

	internal void Restore(SbV3[] x)
	{
		CarrierQ0 = x[0];
		CarrierQ1 = x[1];
		CarrierV0 = x[2];
		CarrierV1 = x[3];
		MeanQ = x[4];
		RelativeQ = x[5];
	}
}
