using System;
using System.Collections.Generic;

namespace HS2Studio.SoftBody;

internal sealed class SbVolumeCage
{
	internal bool ChestSupport = true;

	internal bool LocalContour;

	internal SbV3 EmbeddingScale = new SbV3(1f, 1f, 1f);

	internal float[] ProfileCoordinate;

	internal float[] RelativeBasis;

	internal SbTissueStructure.MaterialPoint[] Materials;

	internal SbV3[] Points;

	internal bool[] Pinned;

	internal int[] Indices;

	internal int[] CellSizes;

	internal float[] FreeDepth;

	/// <summary>Each node's share of a move of the whole breast out of a
	/// body's way (SbVolume.ContactShift): all of it on the surface, half
	/// of it half way in, none on the chest and none on the rim - the
	/// breast is held there.</summary>
	internal float[] MoveShare;

	/// <summary>Where the rim's ring starts among the surface points (it
	/// runs to SurfaceCount).</summary>
	internal int RimStart;

	internal int SurfaceCount;

	internal float RestAdjustment;

	internal float RepairLimit;

	internal static SbVolumeCage Build(SbV3[] samples, int[] rings, float[] theta, int outer, bool acceptRepair = false)
	{
		List<SbV3> list = new List<SbV3> { samples[0] };
		List<SbV3> list2 = new List<SbV3> { default(SbV3) };
		int[] array = new int[4] { 8, 12, 18, 24 };
		float[] array2 = new float[4]
		{
			(float)outer * 3f / 13f,
			(float)outer * 6f / 13f,
			(float)outer * 9f / 13f,
			outer
		};
		int[] array3 = new int[4];
		for (int i = 0; i < 4; i++)
		{
			array3[i] = list.Count;
			for (int j = 0; j < array[i]; j++)
			{
				float num = (float)((double)(j * 2) * Math.PI / (double)array[i]);
				int num2 = (int)array2[i];
				int ring = Math.Min(outer, num2 + 1);
				float num3 = array2[i] - (float)num2;
				list.Add(RingSample(samples, rings, theta, num2, num) * (1f - num3) + RingSample(samples, rings, theta, ring, num) * num3);
				list2.Add(new SbV3((float)Math.Cos(num) * array2[i], (float)Math.Sin(num) * array2[i], 0f));
			}
		}
		List<int> list3 = new List<int>();
		for (int k = 0; k < array[0]; k++)
		{
			list3.Add(0);
			list3.Add(1 + k);
			list3.Add(1 + (k + 1) % array[0]);
		}
		for (int l = 1; l < 4; l++)
		{
			int num4 = array[l - 1];
			int num5 = array[l];
			int num6 = array3[l - 1];
			int num7 = array3[l];
			int num8 = 0;
			int num9 = 0;
			while (num8 < num4 || num9 < num5)
			{
				list3.Add(num6 + num8 % num4);
				list3.Add(num7 + num9 % num5);
				if (num8 < num4 && (num9 >= num5 || (float)(num8 + 1) / (float)num4 <= (float)(num9 + 1) / (float)num5))
				{
					list3.Add(num6 + (num8 + 1) % num4);
					num8++;
				}
				else
				{
					list3.Add(num7 + (num9 + 1) % num5);
					num9++;
				}
			}
		}
		int count = list.Count;
		SbVolumeCage sbVolumeCage = new SbVolumeCage
		{
			SurfaceCount = count,
			Points = new SbV3[count * 3],
			Pinned = new bool[count * 3],
			FreeDepth = new float[count * 3],
			MoveShare = new float[count * 3],
			RimStart = array3[3]
		};
		SbV3 sbV = default(SbV3);
		for (int m = array3[3]; m < count; m++)
		{
			sbV += list[m] / array[3];
		}
		SbV3 sbV2 = list[0] - sbV;
		sbV2 /= (float)Math.Sqrt(sbV2.Sqr);
		SbV3[] array4 = new SbV3[count];
		array4[0] = sbV - sbV2 * 0.03f;
		for (int n = 0; n < 4; n++)
		{
			for (int num10 = 0; num10 < array[n]; num10++)
			{
				float num11 = (float)(num10 * array[3]) / (float)array[n];
				int num12 = (int)num11;
				float num13 = num11 - (float)num12;
				SbV3 sbV3 = list[array3[3] + num12 % array[3]] * (1f - num13) + list[array3[3] + (num12 + 1) % array[3]] * num13;
				float num14 = array2[n] / (float)outer;
				array4[array3[n] + num10] = sbV * (1f - num14) + sbV3 * num14 - sbV2 * 0.03f;
			}
		}
		for (int num15 = 0; num15 < 3; num15++)
		{
			for (int num16 = 0; num16 < count; num16++)
			{
				float num17 = (float)num15 * 0.5f;
				int num18 = num15 * count + num16;
				sbVolumeCage.Points[num18] = array4[num16] * (1f - num17) + list[num16] * num17;
				bool flag = num16 >= array3[3];
				sbVolumeCage.Pinned[num18] = num15 == 0 || (flag && num15 == 1);
				sbVolumeCage.FreeDepth[num18] = (flag ? 0.2f : num17);
				sbVolumeCage.MoveShare[num18] = ((sbVolumeCage.Pinned[num18] || flag) ? 0f : num17);
			}
		}
		List<int> list4 = new List<int>();
		List<int> list5 = new List<int>();
		float num19 = 0f;
		for (int num20 = 0; num20 < 2; num20++)
		{
			for (int num21 = 0; num21 < list3.Count; num21 += 3)
			{
				int[] obj = new int[3]
				{
					list3[num21],
					list3[num21 + 1],
					list3[num21 + 2]
				};
				Array.Sort(obj);
				int num22 = obj[0];
				int num23 = obj[1];
				int num24 = obj[2];
				float z = SbV3.Cross(list2[num23] - list2[num22], list2[num24] - list2[num22]).z;
				int num25 = num22 + (num20 + 1) * count;
				int num26 = num23 + (num20 + 1) * count;
				int num27 = num24 + (num20 + 1) * count;
				num22 += num20 * count;
				num23 += num20 * count;
				num24 += num20 * count;
				int[] array5 = new int[12]
				{
					num22, num23, num24, num27, num22, num23, num27, num26, num22, num25,
					num26, num27
				};
				if (num19 == 0f)
				{
					SbV3[] points = sbVolumeCage.Points;
					num19 = ((SbV3.Dot(points[num23] - points[num22], SbV3.Cross(points[num24] - points[num22], points[num27] - points[num22])) * z >= 0f) ? 1 : (-1));
				}
				if (z * num19 < 0f)
				{
					for (int num28 = 0; num28 < 3; num28++)
					{
						int num29 = array5[num28 * 4 + 1];
						array5[num28 * 4 + 1] = array5[num28 * 4 + 2];
						array5[num28 * 4 + 2] = num29;
					}
				}
				list4.AddRange(array5);
				list5.Add(3);
			}
		}
		sbVolumeCage.Indices = list4.ToArray();
		sbVolumeCage.CellSizes = list5.ToArray();
		for (int num30 = 0; num30 < count; num30++)
		{
		}
		sbVolumeCage.Untangle(acceptRepair);
		return sbVolumeCage;
	}

	private static SbV3 RingSample(SbV3[] samples, int[] rings, float[] theta, int ring, float angle)
	{
		if (ring == 0)
		{
			return samples[0];
		}
		int num = -1;
		int num2 = -1;
		float num3 = 100f;
		float num4 = 100f;
		for (int i = 0; i < samples.Length; i++)
		{
			if (rings[i] == ring)
			{
				float num5;
				for (num5 = theta[i] - angle; num5 < 0f; num5 += (float)Math.PI * 2f)
				{
				}
				while ((double)num5 > Math.PI * 2.0)
				{
					num5 -= (float)Math.PI * 2f;
				}
				if (num5 < num4)
				{
					num2 = i;
					num4 = num5;
				}
				float num6 = (float)Math.PI * 2f - num5;
				if (num6 < num3)
				{
					num = i;
					num3 = num6;
				}
			}
		}
		if (num < 0 || num2 < 0)
		{
			throw new InvalidOperationException("Missing volume surface ring");
		}
		float num7 = num3 / (num3 + num4);
		return samples[num] * (1f - num7) + samples[num2] * num7;
	}

	private void Untangle(bool acceptRepair)
	{
		SbV3[] array = (SbV3[])Points.Clone();
		double num = 0.0;
		for (int i = 0; i < Indices.Length; i += 4)
		{
			SbV3 sbV = Points[Indices[i]];
			SbV3 sbV2 = Points[Indices[i + 1]];
			SbV3 sbV3 = Points[Indices[i + 2]];
			SbV3 sbV4 = Points[Indices[i + 3]];
			num += (double)Math.Abs(SbV3.Dot(sbV2 - sbV, SbV3.Cross(sbV3 - sbV, sbV4 - sbV)));
		}
		float num2 = (float)(num / (double)(Indices.Length / 4) * 0.0275);
		int num3 = -1;
		for (int j = 0; j < 120; j++)
		{
			int num4 = 0;
			for (int k = 0; k < Indices.Length; k += 4)
			{
				int num5 = Indices[k];
				int num6 = Indices[k + 1];
				int num7 = Indices[k + 2];
				int num8 = Indices[k + 3];
				SbV3 sbV5 = Points[num6] - Points[num5];
				SbV3 sbV6 = Points[num7] - Points[num5];
				SbV3 sbV7 = Points[num8] - Points[num5];
				SbV3 sbV8 = SbV3.Cross(sbV6, sbV7);
				SbV3 sbV9 = SbV3.Cross(sbV7, sbV5);
				SbV3 sbV10 = SbV3.Cross(sbV5, sbV6);
				SbV3 sbV11 = (sbV8 + sbV9 + sbV10) * -1f;
				float num9 = SbV3.Dot(sbV5, sbV8);
				if (!(num9 >= num2))
				{
					num4++;
					float num10 = sbV11.Sqr + sbV8.Sqr + sbV9.Sqr + sbV10.Sqr;
					if (num10 < 1E-20f)
					{
						throw new InvalidOperationException("Collapsed volume cage");
					}
					float num11 = (num2 - num9) / num10 * 0.85f;
					Points[num5] += sbV11 * num11;
					Points[num6] += sbV8 * num11;
					Points[num7] += sbV9 * num11;
					Points[num8] += sbV10 * num11;
				}
			}
			if (num3 < 0)
			{
				num3 = num4;
			}
			if (num4 == 0)
			{
				break;
			}
		}
		int worst = 0;
		for (int l = 0; l < Points.Length; l++)
		{
			float num12 = (float)Math.Sqrt((Points[l] - array[l]).Sqr);
			if (num12 > RestAdjustment)
			{
				RestAdjustment = num12;
				worst = l;
			}
		}
		double num13 = Math.Pow(num / 6.0, 1.0 / 3.0) * 0.08;
		RepairLimit = (float)num13;
		for (int m = 0; m < Indices.Length; m += 4)
		{
			SbV3 sbV12 = Points[Indices[m]];
			SbV3 sbV13 = Points[Indices[m + 1]];
			SbV3 sbV14 = Points[Indices[m + 2]];
			SbV3 sbV15 = Points[Indices[m + 3]];
			if (SbV3.Dot(sbV13 - sbV12, SbV3.Cross(sbV14 - sbV12, sbV15 - sbV12)) <= num2 * 0.01f)
			{
				throw Refused("Volume rest cage could not be untangled", num13, worst, array, num3);
			}
		}
		if ((double)RestAdjustment > num13 && !acceptRepair)
		{
			throw Refused("Volume rest cage needs excessive repair", num13, worst, array, num3);
		}
	}

	private InvalidOperationException Refused(string message, double limit, int worst, SbV3[] original, int inverted)
	{
		int surfaceCount = SurfaceCount;
		int num = worst / surfaceCount;
		int num2 = worst % surfaceCount;
		int i = 0;
		int num3 = 0;
		int[] array = new int[4] { 8, 12, 18, 24 };
		if (num2 > 0)
		{
			int num4;
			for (num4 = num2 - 1; i < 4 && num4 >= array[i]; i++)
			{
				num4 -= array[i];
			}
			num3 = num4;
			i++;
		}
		string text = num switch
		{
			1 => "middle", 
			0 => "back", 
			_ => "front", 
		} + ((i == 0) ? " center" : (" ring " + i + " at " + num3 * 360 / array[i - 1] + " deg"));
		SbV3 sbV = original[worst];
		InvalidOperationException ex = new InvalidOperationException(message);
		ex.Data["detail"] = "repair " + (RestAdjustment * 1000f).ToString("F1") + " mm, limit " + (limit * 1000.0).ToString("F1") + " mm, worst point " + text + " (" + (sbV.x * 1000f).ToString("F0") + ", " + (sbV.y * 1000f).ToString("F0") + ", " + (sbV.z * 1000f).ToString("F0") + ") mm, inverted cells " + inverted + "/" + Indices.Length / 4;
		return ex;
	}

	internal float[] Weights(SbV3 p, SbVolumeCore core)
	{
		int num = Points.Length;
		float[] array = new float[num];
		for (int i = 0; i < num; i++)
		{
			SbV3 sbV = p - Points[i];
			sbV.x *= EmbeddingScale.x;
			sbV.y *= EmbeddingScale.y;
			sbV.z *= EmbeddingScale.z;
			array[i] = sbV.Sqr;
		}
		Array.Sort(array);
		double num2 = Math.Sqrt(Math.Max(1E-12f, array[Math.Min(32, num - 1)])) * 1.25;
		double[] array2 = new double[num];
		double num3 = 0.0;
		double num4 = 0.0;
		double num5 = 0.0;
		double num6 = 0.0;
		double num7 = 0.0;
		double num8 = 0.0;
		double num9 = 0.0;
		double num10 = 0.0;
		double num11 = 0.0;
		double num12 = 0.0;
		for (int j = 0; j < num; j++)
		{
			SbV3 sbV2 = Points[j] - p;
			double num13 = (double)(sbV2.x * EmbeddingScale.x) / num2;
			double num14 = (double)(sbV2.y * EmbeddingScale.y) / num2;
			double num15 = (double)(sbV2.z * EmbeddingScale.z) / num2;
			double num16 = Math.Sqrt(num13 * num13 + num14 * num14 + num15 * num15);
			double num17 = Math.Max(0.0, 1.0 - num16);
			double num18 = (array2[j] = num17 * num17 * num17 * num17 * (1.0 + 4.0 * num16));
			num3 += num18;
			num4 += num18 * num13;
			num5 += num18 * num14;
			num6 += num18 * num15;
			num7 += num18 * num13 * num13;
			num8 += num18 * num13 * num14;
			num9 += num18 * num13 * num15;
			num10 += num18 * num14 * num14;
			num11 += num18 * num14 * num15;
			num12 += num18 * num15 * num15;
		}
		num4 /= num3;
		num5 /= num3;
		num6 /= num3;
		num7 = num7 / num3 - num4 * num4;
		num8 = num8 / num3 - num4 * num5;
		num9 = num9 / num3 - num4 * num6;
		num10 = num10 / num3 - num5 * num5;
		num11 = num11 / num3 - num5 * num6;
		num12 = num12 / num3 - num6 * num6;
		double num19 = num10 * num12 - num11 * num11;
		double num20 = num9 * num11 - num8 * num12;
		double num21 = num8 * num11 - num9 * num10;
		double num22 = num7 * num12 - num9 * num9;
		double num23 = num8 * num9 - num7 * num11;
		double num24 = num7 * num10 - num8 * num8;
		double num25 = num7 * num19 + num8 * num20 + num9 * num21;
		if (!(num25 > 1E-16))
		{
			throw new InvalidOperationException("Degenerate tissue surface embedding");
		}
		double num26 = (num19 * num4 + num20 * num5 + num21 * num6) / num25;
		double num27 = (num20 * num4 + num22 * num5 + num23 * num6) / num25;
		double num28 = (num21 * num4 + num23 * num5 + num24 * num6) / num25;
		float[] array3 = new float[num];
		for (int k = 0; k < num; k++)
		{
			SbV3 sbV3 = Points[k] - p;
			array3[k] = (float)(array2[k] / num3 * (1.0 - ((double)(sbV3.x * EmbeddingScale.x) / num2 - num4) * num26 - ((double)(sbV3.y * EmbeddingScale.y) / num2 - num5) * num27 - ((double)(sbV3.z * EmbeddingScale.z) / num2 - num6) * num28));
		}
		return array3;
	}
}
