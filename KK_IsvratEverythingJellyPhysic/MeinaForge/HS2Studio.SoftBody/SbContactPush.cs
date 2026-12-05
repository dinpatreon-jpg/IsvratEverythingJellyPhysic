using System;

namespace HS2Studio.SoftBody;

internal sealed class SbContactPush
{
	internal float Stiffness = 150000f;

	internal float Saturation = 0.025f;

	internal float Round = 0.006f;

	internal float Damping = 0.02f;

	internal float BlendM = 0.01f;

	internal static float Gain = 70f;

	internal static float PalmArea = 0.003f;

	internal static float MaxStiffness = 1000000f;

	internal readonly SbContactSet Caps = new SbContactSet();

	internal int Near;

	internal float ForceN;

	internal float DepthMaxM;

	private int[] cand = new int[0];

	private int[] candCaps = new int[0];

	private int[] candN = new int[0];

	private float[] scratch = new float[4];

	private SbV3[] p0 = new SbV3[0];

	private SbV3[] nrm = new SbV3[0];

	private SbV3[] vRest = new SbV3[0];

	private SbV3[] lastRest = new SbV3[0];

	private SbV3[] qStart = new SbV3[0];

	private float[] area = new float[0];

	private float[] fx = new float[0];

	private float[] fy = new float[0];

	private float[] fz = new float[0];

	private float[] kk = new float[0];

	private float[] cc = new float[0];

	private int[] sStart;

	private int[] sIds;

	private float[] sW;

	private float units = 1f;

	private float amount = 1f;

	private bool restValid;

	private int lastCount = -1;

	private float frameDt;

	private int steps;

	private int step;

	internal SbSurfaceSet Surface;

	internal static float SurfaceReachM = 0.07f;

	internal static float SurfaceSaturationM = 0.05f;

	internal static float PressFriction = 0f;

	internal static float PressFrictionTau = 0.05f;

	internal bool[] PlaneHas = new bool[0];

	internal SbV3[] PlaneE = new SbV3[0];

	internal SbV3[] PlaneM = new SbV3[0];

	internal SbV3[] PlaneV = new SbV3[0];

	internal float[] PlaneS = new float[0];

	internal float[] PlaneF = new float[0];

	private SbV3[] plE = new SbV3[0];

	private SbV3[] plM = new SbV3[0];

	private SbV3[] plV = new SbV3[0];

	private float[] plS = new float[0];

	private float[] plF = new float[0];

	internal static float StiffnessFor(double mass, double omega2)
	{
		return (float)Math.Min(MaxStiffness, (double)Gain * mass * omega2 / (double)PalmArea);
	}

	internal static void Modal(SbVolumeCore core, float mu, float depth, SbV3 direction, out double mass, out double omega2)
	{
		mass = 0.0;
		float[] invMass = core.InvMass;
		float[] motionWeight = core.MotionWeight;
		for (int i = 0; i < invMass.Length; i++)
		{
			if (invMass[i] > 0f)
			{
				mass += motionWeight[i] * motionWeight[i] / invMass[i];
			}
		}
		double num = Math.PI * 2.0 * Math.Sqrt(Math.Max(0f, mu) / Math.Max(1f, core.Density)) / (double)(4f * Math.Max(0.03f, depth));
		double num2 = Math.PI * 2.0 * (double)Math.Max(0.05f, core.SupportHz);
		omega2 = (num2 * num2 + num * num) * (double)(direction.x + direction.y + direction.z) / 3.0;
	}

	internal void Reset()
	{
		restValid = false;
	}

	internal void Begin(SbVolumeCore core, int count, SbV3[] rest, SbV3[] normals, float[] areas, int[] starts, int[] ids, float[] weights, float u, float shownAmount, float dt, float margin)
	{
		units = u;
		amount = Math.Max(1f, shownAmount);
		sStart = starts;
		sIds = ids;
		sW = weights;
		Near = 0;
		ForceN = (DepthMaxM = 0f);
		frameDt = Math.Min(0.1f, Math.Max(0f, dt));
		steps = SbVolumeCore.CappedSteps(frameDt, SbPerfTune.VolumeRate(core.SimulationHz));
		step = 0;
		SbV3[] q = core.Q;
		float num = u * amount;
		if (p0.Length < count)
		{
			p0 = new SbV3[count];
			nrm = new SbV3[count];
			vRest = new SbV3[count];
			lastRest = new SbV3[count];
			area = new float[count];
			cand = new int[count];
			candN = new int[count];
			candCaps = new int[count * 4];
		}
		float num2 = ((dt > 1E-06f) ? (1f / dt) : 0f);
		bool flag = restValid && lastCount == count;
		for (int i = 0; i < count; i++)
		{
			SbV3 sbV = rest[i];
			vRest[i] = (flag ? ((sbV - lastRest[i]) * num2) : default(SbV3));
			lastRest[i] = sbV;
		}
		restValid = true;
		lastCount = count;
		if (Surface != null && Surface.TriangleCount > 0)
		{
			if (plE.Length < count)
			{
				plE = new SbV3[count];
				plM = new SbV3[count];
				plV = new SbV3[count];
				plS = new float[count];
				plF = new float[count];
			}
			for (int j = 0; j < count && j < PlaneHas.Length; j++)
			{
				if (PlaneHas[j] && !(PlaneF[j] <= 0f))
				{
					float num3 = 0f;
					float num4 = 0f;
					float num5 = 0f;
					int k = starts[j];
					for (int num6 = starts[j + 1]; k < num6; k++)
					{
						SbV3 sbV2 = q[ids[k]];
						float num7 = weights[k];
						num3 += sbV2.x * num7;
						num4 += sbV2.y * num7;
						num5 += sbV2.z * num7;
					}
					SbV3 sbV3 = rest[j];
					SbV3 sbV4 = new SbV3(sbV3.x + num3 * num, sbV3.y + num4 * num, sbV3.z + num5 * num);
					SbV3 sbV5 = PlaneE[j];
					SbV3 sbV6 = PlaneM[j];
					if (!((sbV5.x - sbV4.x) * sbV6.x + (sbV5.y - sbV4.y) * sbV6.y + (sbV5.z - sbV4.z) * sbV6.z < 0f - margin))
					{
						cand[Near] = j;
						plE[Near] = sbV5;
						plM[Near] = sbV6;
						plV[Near] = PlaneV[j];
						plS[Near] = PlaneS[j];
						plF[Near] = PlaneF[j];
						Near++;
						p0[j] = sbV4;
						nrm[j] = normals[j];
						area[j] = areas[j];
					}
				}
			}
		}
		else if (Caps.Count > 0)
		{
			for (int l = 0; l < count; l++)
			{
				float num8 = 0f;
				float num9 = 0f;
				float num10 = 0f;
				int m = starts[l];
				for (int num11 = starts[l + 1]; m < num11; m++)
				{
					SbV3 sbV7 = q[ids[m]];
					float num12 = weights[m];
					num8 += sbV7.x * num12;
					num9 += sbV7.y * num12;
					num10 += sbV7.z * num12;
				}
				SbV3 sbV8 = rest[l];
				SbV3 sbV9 = new SbV3(sbV8.x + num8 * num, sbV8.y + num9 * num, sbV8.z + num10 * num);
				int num13 = Caps.Select(sbV9, 0f, margin, candCaps, Near * 4, 4, scratch);
				if (num13 != 0)
				{
					cand[Near] = l;
					candN[Near] = num13;
					Near++;
					p0[l] = sbV9;
					nrm[l] = normals[l];
					area[l] = areas[l];
				}
			}
		}
		int num14 = core.Q.Length;
		if (core.ExternalAcceleration == null || core.ExternalAcceleration.Length != num14)
		{
			core.ExternalAcceleration = new SbV3[num14];
		}
		if (qStart.Length != num14)
		{
			qStart = new SbV3[num14];
			fx = new float[num14];
			fy = new float[num14];
			fz = new float[num14];
			kk = new float[num14];
			cc = new float[num14];
		}
		if (Near > 0)
		{
			Array.Copy(core.Q, qStart, num14);
		}
		core.ExternalAwake = Near > 0;
	}

	internal void Apply(SbVolumeCore core, float h)
	{
		float num = ((steps > 0) ? (frameDt * (1f - (float)step / (float)steps)) : 0f);
		step++;
		int num2 = core.Q.Length;
		SbV3[] externalAcceleration = core.ExternalAcceleration;
		Array.Clear(fx, 0, num2);
		Array.Clear(fy, 0, num2);
		Array.Clear(fz, 0, num2);
		Array.Clear(kk, 0, num2);
		Array.Clear(cc, 0, num2);
		SbV3[] q = core.Q;
		SbV3[] velocity = core.Velocity;
		SbV3[] array = qStart;
		float num3 = units;
		float num4 = amount;
		float stiffness = Stiffness;
		float num5 = ((Surface != null) ? SurfaceSaturationM : Saturation);
		float round = Round;
		float damping = Damping;
		float blend = BlendM * num3;
		float num6 = num3 * num4;
		float num7 = 1f / num3;
		float num8 = 2f * stiffness * num5;
		int num9 = 0;
		float num10 = 0f;
		float num11 = 0f;
		for (int i = 0; i < Near; i++)
		{
			int num12 = cand[i];
			float num13 = 0f;
			float num14 = 0f;
			float num15 = 0f;
			float num16 = 0f;
			float num17 = 0f;
			float num18 = 0f;
			int j = sStart[num12];
			for (int num19 = sStart[num12 + 1]; j < num19; j++)
			{
				int num20 = sIds[j];
				float num21 = sW[j];
				SbV3 sbV = q[num20];
				SbV3 sbV2 = array[num20];
				SbV3 sbV3 = velocity[num20];
				num13 += (sbV.x - sbV2.x) * num21;
				num14 += (sbV.y - sbV2.y) * num21;
				num15 += (sbV.z - sbV2.z) * num21;
				num16 += sbV3.x * num21;
				num17 += sbV3.y * num21;
				num18 += sbV3.z * num21;
			}
			SbV3 sbV4 = p0[num12];
			SbV3 sbV5 = vRest[num12];
			float num22 = sbV4.x + num13 * num6;
			float num23 = sbV4.y + num14 * num6;
			float num24 = sbV4.z + num15 * num6;
			float num25;
			float num26;
			float nx;
			float ny;
			float nz;
			float vx;
			float vy;
			float vz;
			if (Surface != null)
			{
				SbV3 sbV6 = plE[i];
				SbV3 sbV7 = plM[i];
				SbV3 sbV8 = plV[i];
				num22 += (sbV8.x - sbV5.x) * num;
				num23 += (sbV8.y - sbV5.y) * num;
				num24 += (sbV8.z - sbV5.z) * num;
				num25 = ((sbV6.x - num22) * sbV7.x + (sbV6.y - num23) * sbV7.y + (sbV6.z - num24) * sbV7.z) * num7 * plS[i];
				if (num25 <= 0f)
				{
					continue;
				}
				num26 = plF[i];
				nx = sbV7.x;
				ny = sbV7.y;
				nz = sbV7.z;
				vx = sbV8.x;
				vy = sbV8.y;
				vz = sbV8.z;
			}
			else
			{
				float share;
				SbV3 offset;
				float radius;
				if (num > 0f)
				{
					SbContactShape.Union(Caps, candCaps, i * 4, candN[i], blend, num22, num23, num24, out nx, out ny, out nz, out vx, out vy, out vz, out share, out offset, out radius);
					num22 += (vx - sbV5.x) * num;
					num23 += (vy - sbV5.y) * num;
					num24 += (vz - sbV5.z) * num;
				}
				num25 = (0f - SbContactShape.Union(Caps, candCaps, i * 4, candN[i], blend, num22, num23, num24, out nx, out ny, out nz, out vx, out vy, out vz, out share, out offset, out radius)) * num7 * share;
				if (num25 <= 0f)
				{
					continue;
				}
				num26 = SbContactShape.Side(offset, radius, nrm[num12]);
				if (num26 <= 0f)
				{
					continue;
				}
				SbV3 sbV9 = SbContactShape.PushDirection(nx, ny, nz, offset, radius, nrm[num12]);
				nx = sbV9.x;
				ny = sbV9.y;
				nz = sbV9.z;
			}
			float num27 = 0f - ((num16 * num4 + (sbV5.x - vx) * num7) * nx + (num17 * num4 + (sbV5.y - vy) * num7) * ny + (num18 * num4 + (sbV5.z - vz) * num7) * nz);
			float num28 = ((num25 < round) ? (num25 / round) : 1f);
			float num29 = stiffness * SbContactShape.Profile(num25, round, num5) + stiffness * damping * num27 * num28;
			if (num29 <= 0f)
			{
				continue;
			}
			if (num29 > num8)
			{
				num29 = num8;
			}
			float num30 = area[num12] * num26;
			float num31 = num29 * num30;
			float num32 = stiffness * SbContactShape.ProfileSlope(num25, round, num5) * num30;
			float num33 = stiffness * damping * num28 * num30;
			float num34 = num31 * nx;
			float num35 = num31 * ny;
			float num36 = num31 * nz;
			if (Surface != null && PressFriction > 0f)
			{
				float num37 = vx * num7 - (num16 * num4 + sbV5.x * num7);
				float num38 = vy * num7 - (num17 * num4 + sbV5.y * num7);
				float num39 = vz * num7 - (num18 * num4 + sbV5.z * num7);
				float num40 = num37 * nx + num38 * ny + num39 * nz;
				num37 -= num40 * nx;
				num38 -= num40 * ny;
				num39 -= num40 * nz;
				float num41 = (float)Math.Sqrt(num37 * num37 + num38 * num38 + num39 * num39);
				if (num41 > 1E-05f)
				{
					float num42 = stiffness * PressFrictionTau * num30;
					float num43 = PressFriction * num31;
					float num44 = Math.Min(num43, num42 * num41);
					float num45 = num44 / num41;
					num34 += num37 * num45;
					num35 += num38 * num45;
					num36 += num39 * num45;
					if (num44 < num43)
					{
						num33 += num42;
					}
				}
			}
			int k = sStart[num12];
			for (int num46 = sStart[num12 + 1]; k < num46; k++)
			{
				int num47 = sIds[k];
				float num48 = sW[k];
				float num49 = num48 * num48;
				fx[num47] += num34 * num48;
				fy[num47] += num35 * num48;
				fz[num47] += num36 * num48;
				kk[num47] += num32 * num49;
				cc[num47] += num33 * num49;
			}
			num9++;
			num10 += num31;
			if (num25 > num11)
			{
				num11 = num25;
			}
		}
		float[] invMass = core.InvMass;
		for (int l = 0; l < num2; l++)
		{
			float num50 = invMass[l];
			if (num50 <= 0f || (kk[l] == 0f && fx[l] == 0f && fy[l] == 0f && fz[l] == 0f))
			{
				externalAcceleration[l] = default(SbV3);
				continue;
			}
			float num51 = num50 / (num4 * (1f + h * num50 * (h * kk[l] + cc[l])));
			externalAcceleration[l] = new SbV3(fx[l] * num51, fy[l] * num51, fz[l] * num51);
		}
		ForceN = num10;
		DepthMaxM = num11;
	}
}
