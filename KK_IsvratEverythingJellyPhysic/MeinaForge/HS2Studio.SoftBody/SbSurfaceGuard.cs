using System;
using System.Collections.Generic;

namespace HS2Studio.SoftBody;

internal sealed class SbSurfaceGuard
{
	private sealed class Sample
	{
		internal int[] Ids;

		internal SbV3[] Local;

		internal SbV3[] World;
	}

	private readonly Sample[] samples;

	private readonly SbV3[] gradientJ;

	private readonly SbV3[] gradientS;

	private readonly float stepLimit;

	internal float MinJ = 1f;

	internal float MaxStrain;

	internal int Corrections;

	internal SbSurfaceGuard(SbVolumeCage cage, SbV3[] locations)
	{
		SbVolumeCore sbVolumeCore = new SbVolumeCore(cage.Points, cage.Indices, cage.Pinned, cage.CellSizes);
		stepLimit = (float)Math.Pow(sbVolumeCore.TotalVolume, 1.0 / 3.0) * 0.015f;
		samples = new Sample[locations.Length];
		int num = 0;
		for (int i = 0; i < samples.Length; i++)
		{
			SbV3[] array = new SbV3[cage.Points.Length];
			for (int j = 0; j < 3; j++)
			{
				SbV3 sbV = new SbV3((j == 0) ? 0.0001f : 0f, (j == 1) ? 0.0001f : 0f, (j == 2) ? 0.0001f : 0f);
				float[] array2 = cage.Weights(locations[i] - sbV, sbVolumeCore);
				float[] array3 = cage.Weights(locations[i] + sbV, sbVolumeCore);
				for (int k = 0; k < array.Length; k++)
				{
					float num2 = (array3[k] - array2[k]) / 0.0002f;
					switch (j)
					{
					case 0:
						array[k].x = num2;
						break;
					case 1:
						array[k].y = num2;
						break;
					default:
						array[k].z = num2;
						break;
					}
				}
			}
			List<int> list = new List<int>();
			List<SbV3> list2 = new List<SbV3>();
			for (int l = 0; l < array.Length; l++)
			{
				if (!cage.Pinned[l] && array[l].Sqr > 1E-10f)
				{
					list.Add(l);
					list2.Add(array[l]);
				}
			}
			SbV3[] array4 = list2.ToArray();
			samples[i] = new Sample
			{
				Ids = list.ToArray(),
				Local = array4,
				World = (SbV3[])array4.Clone()
			};
			num = Math.Max(num, list.Count);
		}
		gradientJ = new SbV3[num];
		gradientS = new SbV3[num];
	}

	internal void SetFrame(SbV3 x, SbV3 y, SbV3 z)
	{
		Sample[] array = samples;
		foreach (Sample sample in array)
		{
			for (int j = 0; j < sample.World.Length; j++)
			{
				SbV3 sbV = sample.Local[j];
				sample.World[j].x = x.x * sbV.x + y.x * sbV.y + z.x * sbV.z;
				sample.World[j].y = x.y * sbV.x + y.y * sbV.y + z.y * sbV.z;
				sample.World[j].z = x.z * sbV.x + y.z * sbV.y + z.z * sbV.z;
			}
		}
	}

	internal int Project(SbV3[] x, SbV3[] reference, float strainLimit = 1.2f)
	{
		return ProjectRows(x, reference, strainLimit);
	}

	private int ProjectRows(SbV3[] x, SbV3[] reference, float strainLimit)
	{
		Corrections = 0;
		MinJ = 1f;
		MaxStrain = 0f;
		SbV3[] array = gradientJ;
		SbV3[] array2 = gradientS;
		for (int i = 0; i < samples.Length; i++)
		{
			Sample obj = samples[i];
			int[] ids = obj.Ids;
			SbV3[] world = obj.World;
			int num = ids.Length;
			float num2 = 1f;
			float num3 = 0f;
			float num4 = 0f;
			float num5 = 0f;
			float num6 = 1f;
			float num7 = 0f;
			float num8 = 0f;
			float num9 = 0f;
			float num10 = 1f;
			for (int j = 0; j < num; j++)
			{
				int num11 = ids[j];
				ref SbV3 reference2 = ref world[j];
				ref SbV3 reference3 = ref x[num11];
				ref SbV3 reference4 = ref reference[num11];
				float num12 = reference3.x - reference4.x;
				float num13 = reference3.y - reference4.y;
				float num14 = reference3.z - reference4.z;
				num2 += num12 * reference2.x;
				num3 += num13 * reference2.x;
				num4 += num14 * reference2.x;
				num5 += num12 * reference2.y;
				num6 += num13 * reference2.y;
				num7 += num14 * reference2.y;
				num8 += num12 * reference2.z;
				num9 += num13 * reference2.z;
				num10 += num14 * reference2.z;
			}
			float num15 = num6 * num10 - num7 * num9;
			float num16 = num7 * num8 - num5 * num10;
			float num17 = num5 * num9 - num6 * num8;
			float num18 = num9 * num4 - num10 * num3;
			float num19 = num10 * num2 - num8 * num4;
			float num20 = num8 * num3 - num9 * num2;
			float num21 = num3 * num7 - num4 * num6;
			float num22 = num4 * num5 - num2 * num7;
			float num23 = num2 * num6 - num3 * num5;
			float num24 = num2 * num15 + num3 * num16 + num4 * num17;
			MinJ = Math.Min(MinJ, num24);
			float num25 = num2 * num2 + num3 * num3 + num4 * num4 + num5 * num5 + num6 * num6 + num7 * num7 + num8 * num8 + num9 * num9 + num10 * num10 - 3f - 2f * (float)Math.Log(Math.Max(0.2f, num24));
			MaxStrain = Math.Max(MaxStrain, num25);
			float num26 = Math.Max(0f, 0.55f - num24);
			float num27 = ((num24 > 0.2f) ? Math.Max(0f, num25 - strainLimit) : 0f);
			if (num26 == 0f && num27 == 0f)
			{
				continue;
			}
			float num28 = (0f - num26) * num26 / (num26 + 0.1f);
			float num29 = num27 * num27 / (num27 + 0.35f);
			double num30 = 0.0;
			double num31 = 0.0;
			double num32 = 0.0;
			float num33 = 2f / Math.Max(0.2f, num24);
			for (int k = 0; k < num; k++)
			{
				SbV3 sbV = world[k];
				SbV3 sbV2 = new SbV3(num15 * sbV.x + num18 * sbV.y + num21 * sbV.z, num16 * sbV.x + num19 * sbV.y + num22 * sbV.z, num17 * sbV.x + num20 * sbV.y + num23 * sbV.z);
				if (num27 == 0f)
				{
					array[k] = sbV2;
					array2[k] = default(SbV3);
					num30 += (double)sbV2.Sqr;
					continue;
				}
				SbV3 sbV3 = new SbV3(2f * (num2 * sbV.x + num5 * sbV.y + num8 * sbV.z) - sbV2.x * num33, 2f * (num3 * sbV.x + num6 * sbV.y + num9 * sbV.z) - sbV2.y * num33, 2f * (num4 * sbV.x + num7 * sbV.y + num10 * sbV.z) - sbV2.z * num33);
				array[k] = sbV2;
				array2[k] = sbV3;
				num30 += (double)sbV2.Sqr;
				num31 += (double)sbV3.Sqr;
				num32 += (double)SbV3.Dot(sbV2, sbV3);
			}
			double num34 = 0.0;
			double num35 = 0.0;
			if (num26 > 0f && num27 > 0f)
			{
				double num36 = num30 * 1.02;
				double num37 = num31 * 1.02;
				double num38 = num36 * num37 - num32 * num32;
				if (num38 > 1E-20)
				{
					num34 = ((double)(0f - num28) * num37 + (double)num29 * num32) / num38;
					num35 = ((double)(0f - num29) * num36 + (double)num28 * num32) / num38;
				}
			}
			else if (num26 > 0f && num30 > 1E-16)
			{
				num34 = (double)(0f - num28) / num30;
			}
			else if (num27 > 0f && num31 > 1E-16)
			{
				num35 = (double)(0f - num29) / num31;
			}
			float num39 = 0f;
			float num40 = (float)num34;
			float num41 = (float)num35;
			for (int l = 0; l < num; l++)
			{
				ref SbV3 reference5 = ref array[l];
				ref SbV3 reference6 = ref array2[l];
				reference5.x = reference5.x * num40 + reference6.x * num41;
				reference5.y = reference5.y * num40 + reference6.y * num41;
				reference5.z = reference5.z * num40 + reference6.z * num41;
				num39 = Math.Max(num39, (reference5 * 0.4f).Sqr);
			}
			float num42 = 0.4f / (float)Math.Sqrt(1f + num39 / (stepLimit * stepLimit));
			for (int m = 0; m < num; m++)
			{
				SbV3 sbV4 = array[m] * num42;
				ref SbV3 reference7 = ref x[ids[m]];
				reference7.x += sbV4.x;
				reference7.y += sbV4.y;
				reference7.z += sbV4.z;
			}
			Corrections++;
		}
		return Corrections;
	}
}
