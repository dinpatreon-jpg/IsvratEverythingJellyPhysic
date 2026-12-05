using System;
using System.Collections.Generic;

namespace HS2Studio.SoftBody;

internal sealed class SbMembrane
{
	private sealed class Face
	{
		internal int A;

		internal int B;

		internal int C;

		internal int Count = 1;
	}

	private sealed class Edge
	{
		internal int A;

		internal int B;

		internal int C;

		internal int D = -1;
	}

	private readonly int[] eA;

	private readonly int[] eB;

	private readonly int[] eC;

	private readonly int[] eD;

	private readonly float[] eLength;

	private readonly float[] eArea;

	private readonly float[] eScale;

	private readonly double[] eLambda;

	private readonly int[] hA;

	private readonly int[] hB;

	private readonly int[] hC;

	private readonly int[] hD;

	private readonly float[] hRest;

	private readonly float[] hArea;

	private readonly float[] hLength;

	private readonly double[] hLambda;

	private readonly SbVolumeCore core;

	internal float StretchStiffness = 300f;

	internal float BendStiffness = 120f;

	internal SbV3 DirectionalStiffness = new SbV3(1f, 1f, 1f);

	internal float MaxCurvatureChange;

	internal float MaxStretch;

	internal SbMembrane(SbVolumeCore c)
	{
		core = c;
		Dictionary<string, Face> dictionary = new Dictionary<string, Face>();
		SbVolumeCore.Tet[] tets = c.Tets;
		for (int i = 0; i < tets.Length; i++)
		{
			SbVolumeCore.Tet tet = tets[i];
			int[] array = new int[4] { tet.A, tet.B, tet.C, tet.D };
			for (int j = 0; j < 4; j++)
			{
				int[] array2 = new int[3];
				int num = 0;
				for (int k = 0; k < 4; k++)
				{
					if (k != j)
					{
						array2[num++] = array[k];
					}
				}
				Array.Sort(array2);
				string key = array2[0] + "," + array2[1] + "," + array2[2];
				if (dictionary.TryGetValue(key, out var value))
				{
					value.Count++;
					continue;
				}
				dictionary[key] = new Face
				{
					A = array2[0],
					B = array2[1],
					C = array2[2]
				};
			}
		}
		Dictionary<long, Edge> dictionary2 = new Dictionary<long, Edge>();
		foreach (Face value3 in dictionary.Values)
		{
			if (value3.Count != 1 || (c.Pinned[value3.A] && c.Pinned[value3.B] && c.Pinned[value3.C]))
			{
				continue;
			}
			int[] array3 = new int[3] { value3.A, value3.B, value3.C };
			for (int l = 0; l < 3; l++)
			{
				int num2 = Math.Min(array3[l], array3[(l + 1) % 3]);
				int num3 = Math.Max(array3[l], array3[(l + 1) % 3]);
				int num4 = array3[(l + 2) % 3];
				long key2 = ((long)num2 << 32) | (uint)num3;
				if (dictionary2.TryGetValue(key2, out var value2))
				{
					value2.D = num4;
					continue;
				}
				dictionary2[key2] = new Edge
				{
					A = num2,
					B = num3,
					C = num4
				};
			}
		}
		Edge[] array4 = new Edge[dictionary2.Count];
		dictionary2.Values.CopyTo(array4, 0);
		List<Edge> list = new List<Edge>();
		Edge[] array5 = array4;
		foreach (Edge edge in array5)
		{
			if (edge.D >= 0)
			{
				list.Add(edge);
			}
		}
		int num5 = array4.Length;
		int count = list.Count;
		eA = new int[num5];
		eB = new int[num5];
		eC = new int[num5];
		eD = new int[num5];
		eLength = new float[num5];
		eArea = new float[num5];
		eScale = new float[num5];
		eLambda = new double[num5];
		for (int m = 0; m < num5; m++)
		{
			eA[m] = array4[m].A;
			eB[m] = array4[m].B;
			eC[m] = array4[m].C;
			eD[m] = array4[m].D;
			eScale[m] = 1f;
		}
		hA = new int[count];
		hB = new int[count];
		hC = new int[count];
		hD = new int[count];
		hRest = new float[count];
		hArea = new float[count];
		hLength = new float[count];
		hLambda = new double[count];
		for (int n = 0; n < count; n++)
		{
			hA[n] = list[n].A;
			hB[n] = list[n].B;
			hC[n] = list[n].C;
			hD[n] = list[n].D;
		}
		Refit();
	}

	internal static float Angle(SbV3 a, SbV3 b, SbV3 c, SbV3 d, out SbV3 ga, out SbV3 gb, out SbV3 gc, out SbV3 gd)
	{
		float num = b.x - a.x;
		float num2 = b.y - a.y;
		float num3 = b.z - a.z;
		float num4 = c.x - a.x;
		float num5 = c.y - a.y;
		float num6 = c.z - a.z;
		float num7 = d.x - a.x;
		float num8 = d.y - a.y;
		float num9 = d.z - a.z;
		float num10 = num2 * num6 - num3 * num5;
		float num11 = num3 * num4 - num * num6;
		float num12 = num * num5 - num2 * num4;
		float num13 = num8 * num3 - num9 * num2;
		float num14 = num9 * num - num7 * num3;
		float num15 = num7 * num2 - num8 * num;
		float num16 = (float)Math.Sqrt(num * num + num2 * num2 + num3 * num3);
		float num17 = num10 * num10 + num11 * num11 + num12 * num12;
		float num18 = num13 * num13 + num14 * num14 + num15 * num15;
		ga = (gb = (gc = (gd = default(SbV3))));
		if (num16 < 1E-08f || num17 < 1E-18f || num18 < 1E-18f)
		{
			return 0f;
		}
		float num19 = (0f - num16) / num17;
		float num20 = (0f - num16) / num18;
		gc = new SbV3(num10 * num19, num11 * num19, num12 * num19);
		gd = new SbV3(num13 * num20, num14 * num20, num15 * num20);
		float num21 = (0f - ((num4 - num) * num + (num5 - num2) * num2 + (num6 - num3) * num3)) / (num17 * num16);
		float num22 = (0f - ((num7 - num) * num + (num8 - num2) * num2 + (num9 - num3) * num3)) / (num18 * num16);
		ga = new SbV3(num10 * num21 + num13 * num22, num11 * num21 + num14 * num22, num12 * num21 + num15 * num22);
		gb = new SbV3(0f - (ga.x + gc.x + gd.x), 0f - (ga.y + gc.y + gd.y), 0f - (ga.z + gc.z + gd.z));
		return (float)Math.Atan2(((num11 * num15 - num12 * num14) * num + (num12 * num13 - num10 * num15) * num2 + (num10 * num14 - num11 * num13) * num3) / num16, num10 * num13 + num11 * num14 + num12 * num15);
	}

	internal void Refit()
	{
		SbV3[] rest = core.Rest;
		SbV3 b = SbV3.Cross(core.AxisZ, core.AxisX);
		for (int i = 0; i < eA.Length; i++)
		{
			int num = eA[i];
			int num2 = eB[i];
			eLength[i] = (float)Math.Sqrt((rest[num2] - rest[num]).Sqr);
			eLambda[i] = 0.0;
			SbV3 a = (rest[num2] - rest[num]) / Math.Max(1E-08f, eLength[i]);
			float num3 = SbV3.Dot(a, core.AxisX);
			float num4 = SbV3.Dot(a, core.AxisZ);
			float num5 = SbV3.Dot(a, b);
			eScale[i] = (float)Math.Sqrt(num3 * num3 * DirectionalStiffness.x + num5 * num5 * DirectionalStiffness.y + num4 * num4 * DirectionalStiffness.z);
			eArea[i] = (float)Math.Sqrt(SbV3.Cross(rest[num2] - rest[num], rest[eC[i]] - rest[num]).Sqr) * 0.5f;
			if (eD[i] >= 0)
			{
				eArea[i] += (float)Math.Sqrt(SbV3.Cross(rest[num2] - rest[num], rest[eD[i]] - rest[num]).Sqr) * 0.5f;
			}
		}
		for (int j = 0; j < hA.Length; j++)
		{
			SbV3 sbV = rest[hA[j]];
			SbV3 sbV2 = rest[hB[j]];
			SbV3 sbV3 = rest[hC[j]];
			SbV3 sbV4 = rest[hD[j]];
			hRest[j] = Angle(sbV, sbV2, sbV3, sbV4, out var _, out var _, out var _, out var _);
			hLambda[j] = 0.0;
			hLength[j] = (float)Math.Sqrt((sbV2 - sbV).Sqr);
			hArea[j] = 0.5f * ((float)Math.Sqrt(SbV3.Cross(sbV2 - sbV, sbV3 - sbV).Sqr) + (float)Math.Sqrt(SbV3.Cross(sbV2 - sbV, sbV4 - sbV).Sqr));
		}
	}

	internal void Begin()
	{
		for (int i = 0; i < eLambda.Length; i++)
		{
			eLambda[i] = 0.0;
		}
		for (int j = 0; j < hLambda.Length; j++)
		{
			hLambda[j] = 0.0;
		}
	}

	internal void Project(float dt, bool geometric = false)
	{
		SbV3[] x = core.X;
		float[] invMass = core.InvMass;
		MaxStretch = 1f;
		MaxCurvatureChange = 0f;
		for (int i = 0; i < eA.Length; i++)
		{
			int num = eA[i];
			int num2 = eB[i];
			SbV3 sbV = x[num2] - x[num];
			float num3 = (float)Math.Sqrt(sbV.Sqr);
			if (!(num3 < 1E-08f) && !(eLength[i] < 1E-08f))
			{
				float num4 = num3 / eLength[i];
				MaxStretch = Math.Max(MaxStretch, num4);
				float num5 = Math.Max(0f, num4 - 1.06f);
				float num6 = 2f * num5 / eLength[i];
				if (num5 != 0f || eLambda[i] != 0.0)
				{
					float num7 = (geometric ? ((float)((!core.Pinned[num]) ? 1 : 0)) : invMass[num]);
					float num8 = (geometric ? ((float)((!core.Pinned[num2]) ? 1 : 0)) : invMass[num2]);
					double num9 = (geometric ? 20f : (2f / (Math.Max(1E-08f, eArea[i]) * StretchStiffness * eScale[i] * dt * dt)));
					double num10 = ((double)((0f - num5) * num5) - num9 * eLambda[i]) / ((double)((num7 + num8) * num6 * num6) + num9);
					eLambda[i] += num10;
					float num11 = (float)((double)num6 * num10 / (double)num3);
					float num12 = sbV.x * num11;
					float num13 = sbV.y * num11;
					float num14 = sbV.z * num11;
					x[num].x -= num12 * num7;
					x[num].y -= num13 * num7;
					x[num].z -= num14 * num7;
					x[num2].x += num12 * num8;
					x[num2].y += num13 * num8;
					x[num2].z += num14 * num8;
				}
			}
		}
		for (int j = 0; j < hA.Length; j++)
		{
			int num15 = hA[j];
			int num16 = hB[j];
			int num17 = hC[j];
			int num18 = hD[j];
			SbV3 ga;
			SbV3 gb;
			SbV3 gc;
			SbV3 gd;
			float num19 = Angle(x[num15], x[num16], x[num17], x[num18], out ga, out gb, out gc, out gd) - hRest[j];
			if ((double)num19 > Math.PI)
			{
				num19 -= (float)Math.PI * 2f;
			}
			if ((double)num19 < -Math.PI)
			{
				num19 += (float)Math.PI * 2f;
			}
			MaxCurvatureChange = Math.Max(MaxCurvatureChange, Math.Abs(num19));
			float num20 = Math.Max(0f, Math.Abs(num19) - 0.18f);
			float num21 = num20 * (num20 + 0.3f) / ((num20 + 0.15f) * (num20 + 0.15f));
			if (num20 != 0f || hLambda[j] != 0.0)
			{
				float num22 = (float)Math.Sign(num19) * num20 * num20 / (num20 + 0.15f);
				ga *= num21;
				gb *= num21;
				gc *= num21;
				gd *= num21;
				float num23 = (geometric ? ((float)((!core.Pinned[num15]) ? 1 : 0)) : invMass[num15]);
				float num24 = (geometric ? ((float)((!core.Pinned[num16]) ? 1 : 0)) : invMass[num16]);
				float num25 = (geometric ? ((float)((!core.Pinned[num17]) ? 1 : 0)) : invMass[num17]);
				float num26 = (geometric ? ((float)((!core.Pinned[num18]) ? 1 : 0)) : invMass[num18]);
				double num27 = (geometric ? (0.02 / (double)(hLength[j] * hLength[j])) : ((double)(1f / (BendStiffness * hArea[j] * dt * dt))));
				double num28 = (double)(num23 * ga.Sqr + num24 * gb.Sqr + num25 * gc.Sqr + num26 * gd.Sqr) + num27;
				double num29 = ((double)(0f - num22) - num27 * hLambda[j]) / num28;
				hLambda[j] += num29;
				float num30 = (float)((double)num23 * num29);
				float num31 = (float)((double)num24 * num29);
				float num32 = (float)((double)num25 * num29);
				float num33 = (float)((double)num26 * num29);
				x[num15].x += ga.x * num30;
				x[num15].y += ga.y * num30;
				x[num15].z += ga.z * num30;
				x[num16].x += gb.x * num31;
				x[num16].y += gb.y * num31;
				x[num16].z += gb.z * num31;
				x[num17].x += gc.x * num32;
				x[num17].y += gc.y * num32;
				x[num17].z += gc.z * num32;
				x[num18].x += gd.x * num33;
				x[num18].y += gd.y * num33;
				x[num18].z += gd.z * num33;
			}
		}
	}


}
