using System;
using System.Collections.Generic;

namespace HS2Studio.SoftBody;

internal sealed class SbCurvatureGradient
{
	private sealed class Row
	{
		internal int[] Id;

		internal float[] Weight;

		internal int Center;

		internal float Scale;

		internal float Den;

		internal float WeightSum;
	}

	private readonly Row[] rows;

	private readonly bool[] pinned;

	private readonly float[] dx;

	internal float MaxRatio;

	private SbGuardRows flat;

	internal SbCurvatureGradient(SbVolumeCage cage)
	{
		pinned = cage.Pinned;
		int num = cage.Points.Length;
		List<Row> list = new List<Row>();
		dx = new float[num];
		for (int i = 0; i < num; i++)
		{
			if (pinned[i])
			{
				continue;
			}
			double[] array = new double[num];
			for (int j = 0; j < num; j++)
			{
				array[j] = Math.Sqrt((cage.Points[j] - cage.Points[i]).Sqr);
			}
			double[] obj = (double[])array.Clone();
			Array.Sort(obj);
			double num2 = obj[Math.Min(48, num - 1)] * 1.25;
			if (num2 < 1E-08)
			{
				continue;
			}
			double[,] array2 = new double[num, 10];
			double[] array3 = new double[num];
			double[,] array4 = new double[10, 11];
			for (int k = 0; k < num; k++)
			{
				SbV3 sbV = cage.Points[k] - cage.Points[i];
				double num3 = (double)sbV.x / num2;
				double num4 = (double)sbV.y / num2;
				double num5 = (double)sbV.z / num2;
				array2[k, 0] = 1.0;
				array2[k, 1] = num3;
				array2[k, 2] = num4;
				array2[k, 3] = num5;
				array2[k, 4] = num3 * num3;
				array2[k, 5] = num4 * num4;
				array2[k, 6] = num5 * num5;
				array2[k, 7] = num3 * num4;
				array2[k, 8] = num3 * num5;
				array2[k, 9] = num4 * num5;
				double num6 = array[k] / num2;
				double num7 = Math.Max(0.0, 1.0 - num6);
				array3[k] = ((k == i) ? 0.0 : (num7 * num7 * num7 * num7 * (1.0 + 4.0 * num6)));
				for (int l = 0; l < 10; l++)
				{
					for (int m = 0; m < 10; m++)
					{
						array4[l, m] += array3[k] * array2[k, l] * array2[k, m];
					}
				}
			}
			array4[0, 10] = 1.0;
			if (!Solve(array4))
			{
				continue;
			}
			double[] array5 = new double[num];
			double[] array6 = new double[10];
			double num8 = 0.0;
			double num9 = 0.0;
			double num10 = 0.0;
			for (int n = 0; n < num; n++)
			{
				double num11 = 0.0;
				for (int num12 = 0; num12 < 10; num12++)
				{
					num11 += array2[n, num12] * array4[num12, 10];
				}
				num11 *= array3[n];
				for (int num13 = 0; num13 < 10; num13++)
				{
					array6[num13] += num11 * array2[n, num13];
				}
				array5[n] = ((n == i) ? 1.0 : (0.0 - num11));
				num8 += Math.Abs(num11);
				num9 += Math.Abs(num11) * array[n];
				if (!pinned[n])
				{
					num10 += array5[n] * array5[n];
				}
			}
			double num14 = Math.Abs(array6[0] - 1.0);
			for (int num15 = 1; num15 < 10; num15++)
			{
				num14 = Math.Max(num14, Math.Abs(array6[num15]));
			}
			if (num14 > 1E-05 || num8 > 12.0 || num8 < 1E-09 || num10 < 1E-09)
			{
				continue;
			}
			List<int> list2 = new List<int>();
			List<float> list3 = new List<float>();
			for (int num16 = 0; num16 < num; num16++)
			{
				if (array5[num16] != 0.0)
				{
					list2.Add(num16);
					list3.Add((float)array5[num16]);
				}
			}
			list.Add(new Row
			{
				Id = list2.ToArray(),
				Weight = list3.ToArray(),
				Center = i,
				Scale = (float)(num9 / num8),
				Den = (float)num10,
				WeightSum = (float)num8
			});
		}
		rows = list.ToArray();
	}

	private static bool Solve(double[,] a)
	{
		double num = 0.0;
		for (int i = 0; i < 10; i++)
		{
			num = Math.Max(num, Math.Abs(a[i, i]));
		}
		for (int j = 0; j < 10; j++)
		{
			int num2 = j;
			for (int k = j + 1; k < 10; k++)
			{
				if (Math.Abs(a[k, j]) > Math.Abs(a[num2, j]))
				{
					num2 = k;
				}
			}
			if (Math.Abs(a[num2, j]) < num * 1E-11)
			{
				return false;
			}
			if (num2 != j)
			{
				for (int l = j; l <= 10; l++)
				{
					double num3 = a[j, l];
					a[j, l] = a[num2, l];
					a[num2, l] = num3;
				}
			}
			double num4 = a[j, j];
			for (int m = j; m <= 10; m++)
			{
				a[j, m] /= num4;
			}
			for (int n = 0; n < 10; n++)
			{
				if (n != j)
				{
					double num5 = a[n, j];
					for (int num6 = j; num6 <= 10; num6++)
					{
						a[n, num6] -= num5 * a[j, num6];
					}
				}
			}
		}
		return true;
	}

	internal void RelaxRebound(SbV3[] q)
	{
		for (int i = 0; i < 2; i++)
		{
			Row[] array = rows;
			foreach (Row row in array)
			{
				float num = 0f;
				float num2 = 0f;
				float num3 = 0f;
				for (int k = 0; k < row.Id.Length; k++)
				{
					int num4 = row.Id[k];
					float num5 = row.Weight[k];
					num += q[num4].x * num5;
					num2 += q[num4].y * num5;
					num3 += q[num4].z * num5;
				}
				float num6 = 0.9f / row.Den;
				for (int l = 0; l < row.Id.Length; l++)
				{
					int num7 = row.Id[l];
					if (!pinned[num7])
					{
						float num8 = num6 * row.Weight[l];
						q[num7].x -= num * num8;
						q[num7].y -= num2 * num8;
						q[num7].z -= num3 * num8;
					}
				}
			}
		}
	}


	internal int Project(SbV3[] positions, SbV3[] rest, float strength = 1f, float threshold = 0.015f, float passes = 2f, float relaxation = 0.7f, float strainStart = 0.06f, float strainRange = 0.16f)
	{
		int corrections = 0;
		MaxRatio = 0f;
		if (strength <= 0f)
		{
			return 0;
		}
		passes = Math.Max(0f, Math.Min(8f, passes));
		if (flat == null)
		{
			flat = new SbGuardRows(dx.Length, rows.Length);
			Row[] array = rows;
			foreach (Row row in array)
			{
				flat.Add(row.Id, row.Weight, row.Center, row.Scale, row.Den, row.WeightSum);
			}
		}
		if (SbFloatMode.Wide)
		{
			return ProjectWide(positions, rest, strength, threshold, passes, relaxation, strainStart, strainRange);
		}
		SbV3[] disp = flat.Disp;
		bool[] array2 = pinned;
		SbGuardEntry[] entries = flat.Entries;
		int[] start = flat.Start;
		int[] center = flat.Center;
		float[] scale = flat.Scale;
		float[] den = flat.Den;
		float[] sum = flat.Sum;
		for (int j = 0; j < disp.Length; j++)
		{
			disp[j].x = positions[j].x - rest[j].x;
			disp[j].y = positions[j].y - rest[j].y;
			disp[j].z = positions[j].z - rest[j].z;
		}
		for (int k = 0; (float)k < passes; k++)
		{
			int num = corrections;
			for (int l = 0; l < scale.Length; l++)
			{
				int num2 = start[l];
				int num3 = start[l + 1];
				float num4 = 0f;
				float num5 = 0f;
				float num6 = 0f;
				for (int m = num2; m < num3; m++)
				{
					ref SbGuardEntry reference = ref entries[m];
					ref SbV3 reference2 = ref disp[reference.Id];
					float w = reference.W;
					num4 += reference2.x * w;
					num5 += reference2.y * w;
					num6 += reference2.z * w;
				}
				float num7 = (float)Math.Sqrt(num4 * num4 + num5 * num5 + num6 * num6);
				float num8 = scale[l] * threshold;
				MaxRatio = Math.Max(MaxRatio, num7 / Math.Max(1E-06f, num8));
				float num9 = num7 - num8;
				if (num9 <= 0f)
				{
					continue;
				}
				ref SbV3 reference3 = ref disp[center[l]];
				float x = reference3.x;
				float y = reference3.y;
				float z = reference3.z;
				float num10 = 0f;
				for (int n = num2; n < num3; n++)
				{
					ref SbGuardEntry reference4 = ref entries[n];
					ref SbV3 reference5 = ref disp[reference4.Id];
					float num11 = reference5.x - x;
					float num12 = reference5.y - y;
					float num13 = reference5.z - z;
					num10 += Math.Abs(reference4.W) * (num11 * num11 + num12 * num12 + num13 * num13);
				}
				float num14 = (float)Math.Sqrt(num10 / sum[l]) / scale[l];
				float num15 = Math.Max(0f, Math.Min(1f, (num14 - strainStart) / strainRange));
				num15 = num15 * num15 * (3f - 2f * num15);
				if (num15 == 0f)
				{
					continue;
				}
				float num16 = num15 * relaxation * strength * num9 * num9 / ((num9 + num8 * 0.5f) * num7 * den[l]);
				corrections++;
				if ((float)(k + 1) > passes)
				{
					num16 *= passes - (float)k;
				}
				for (int num17 = num2; num17 < num3; num17++)
				{
					ref SbGuardEntry reference6 = ref entries[num17];
					int id = reference6.Id;
					if (!array2[id])
					{
						float num18 = num16 * reference6.W;
						ref SbV3 reference7 = ref positions[id];
						reference7.x -= num4 * num18;
						reference7.y -= num5 * num18;
						reference7.z -= num6 * num18;
						ref SbV3 reference8 = ref disp[id];
						ref SbV3 reference9 = ref rest[id];
						reference8.x = reference7.x - reference9.x;
						reference8.y = reference7.y - reference9.y;
						reference8.z = reference7.z - reference9.z;
					}
				}
			}
			if (corrections == num)
			{
				break;
			}
		}
		return corrections;
	}

	private int ProjectWide(SbV3[] positions, SbV3[] rest, float strength, float threshold, float passes, float relaxation, float strainStart, float strainRange)
	{
		int num = 0;
		double[] dispWide = flat.DispWide;
		double[] weightWide = flat.WeightWide;
		bool[] array = pinned;
		SbGuardEntry[] entries = flat.Entries;
		int[] id = flat.Id3;
		int[] start = flat.Start;
		int[] center = flat.Center;
		float[] scale = flat.Scale;
		float[] den = flat.Den;
		float[] sum = flat.Sum;
		for (int i = 0; i < array.Length; i++)
		{
			int num2 = 3 * i;
			dispWide[num2] = positions[i].x - rest[i].x;
			dispWide[num2 + 1] = positions[i].y - rest[i].y;
			dispWide[num2 + 2] = positions[i].z - rest[i].z;
		}
		for (int j = 0; (float)j < passes; j++)
		{
			int num3 = num;
			for (int k = 0; k < scale.Length; k++)
			{
				int num4 = start[k];
				int num5 = start[k + 1];
				double num6 = 0.0;
				double num7 = 0.0;
				double num8 = 0.0;
				for (int l = num4; l < num5; l++)
				{
					int num9 = id[l];
					double num10 = weightWide[l];
					num6 += dispWide[num9] * num10;
					num7 += dispWide[num9 + 1] * num10;
					num8 += dispWide[num9 + 2] * num10;
				}
				float num11 = (float)Math.Sqrt(num6 * num6 + num7 * num7 + num8 * num8);
				float num12 = scale[k] * threshold;
				MaxRatio = Math.Max(MaxRatio, num11 / Math.Max(1E-06f, num12));
				float num13 = num11 - num12;
				if (num13 <= 0f)
				{
					continue;
				}
				int num14 = 3 * center[k];
				double num15 = dispWide[num14];
				double num16 = dispWide[num14 + 1];
				double num17 = dispWide[num14 + 2];
				double num18 = 0.0;
				for (int m = num4; m < num5; m++)
				{
					int num19 = id[m];
					double num20 = dispWide[num19] - num15;
					double num21 = dispWide[num19 + 1] - num16;
					double num22 = dispWide[num19 + 2] - num17;
					num18 += Math.Abs(weightWide[m]) * (num20 * num20 + num21 * num21 + num22 * num22);
				}
				float num23 = (float)Math.Sqrt(num18 / (double)sum[k]) / scale[k];
				float num24 = Math.Max(0f, Math.Min(1f, (num23 - strainStart) / strainRange));
				num24 = num24 * num24 * (3f - 2f * num24);
				if (num24 == 0f)
				{
					continue;
				}
				float num25 = num24 * relaxation * strength * num13 * num13 / ((num13 + num12 * 0.5f) * num11 * den[k]);
				num++;
				if ((float)(j + 1) > passes)
				{
					num25 *= passes - (float)j;
				}
				for (int n = num4; n < num5; n++)
				{
					int num26 = id[n];
					int id2 = entries[n].Id;
					if (!array[id2])
					{
						double num27 = (double)num25 * weightWide[n];
						ref SbV3 reference = ref positions[id2];
						reference.x = (float)((double)reference.x - num6 * num27);
						reference.y = (float)((double)reference.y - num7 * num27);
						reference.z = (float)((double)reference.z - num8 * num27);
						ref SbV3 reference2 = ref rest[id2];
						dispWide[num26] = reference.x - reference2.x;
						dispWide[num26 + 1] = reference.y - reference2.y;
						dispWide[num26 + 2] = reference.z - reference2.z;
					}
				}
			}
			if (num == num3)
			{
				break;
			}
		}
		return num;
	}

}
