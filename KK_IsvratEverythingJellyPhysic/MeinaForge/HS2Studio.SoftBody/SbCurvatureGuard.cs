using System;
using System.Collections.Generic;

namespace HS2Studio.SoftBody;

internal sealed class SbCurvatureGuard
{
	private sealed class Row
	{
		internal int[] Id;

		internal float[] Weight;

		internal float Scale;

		internal float Den;
	}

	private readonly Row[] rows;

	private readonly bool[] pinned;

	private readonly float[] dx;

	internal float MaxRatio;

	internal float Threshold = 0.05f;

	private SbGuardRows flat;

	internal SbCurvatureGuard(SbVolumeCage cage)
	{
		pinned = cage.Pinned;
		List<Row> list = new List<Row>();
		dx = new float[cage.Points.Length];
		SbVolumeCore core = new SbVolumeCore(cage.Points, cage.Indices, cage.Pinned, cage.CellSizes);
		for (int i = 0; i < cage.Points.Length; i++)
		{
			if (pinned[i])
			{
				continue;
			}
			float[] array = cage.Weights(cage.Points[i], core);
			float num = 1f - array[i];
			if (num < 0.05f)
			{
				continue;
			}
			List<int> list2 = new List<int>();
			List<float> list3 = new List<float>();
			double num2 = 0.0;
			double num3 = 0.0;
			double num4 = 0.0;
			for (int j = 0; j < array.Length; j++)
			{
				float num5 = ((j == i) ? 1f : ((0f - array[j]) / num));
				if (!(Math.Abs(num5) < 1E-07f))
				{
					list2.Add(j);
					list3.Add(num5);
					if (!pinned[j])
					{
						num2 += (double)(num5 * num5);
					}
					if (j != i)
					{
						float num6 = Math.Abs(num5);
						num4 += (double)num6;
						num3 += (double)num6 * Math.Sqrt((cage.Points[j] - cage.Points[i]).Sqr);
					}
				}
			}
			list.Add(new Row
			{
				Id = list2.ToArray(),
				Weight = list3.ToArray(),
				Den = (float)num2,
				Scale = (float)(num3 / Math.Max(1E-09, num4))
			});
		}
		rows = list.ToArray();
	}


	internal int Project(SbV3[] positions, SbV3[] rest)
	{
		int corrections = 0;
		MaxRatio = 0f;
		if (flat == null)
		{
			flat = new SbGuardRows(dx.Length, rows.Length);
			Row[] array = rows;
			foreach (Row row in array)
			{
				flat.Add(row.Id, row.Weight, 0, row.Scale, row.Den, 0f);
			}
		}
		if (SbFloatMode.Wide)
		{
			return ProjectWide(positions, rest);
		}
		SbV3[] disp = flat.Disp;
		bool[] array2 = pinned;
		SbGuardEntry[] entries = flat.Entries;
		int[] start = flat.Start;
		float[] scale = flat.Scale;
		float[] den = flat.Den;
		float threshold = Threshold;
		for (int j = 0; j < disp.Length; j++)
		{
			disp[j].x = positions[j].x - rest[j].x;
			disp[j].y = positions[j].y - rest[j].y;
			disp[j].z = positions[j].z - rest[j].z;
		}
		for (int k = 0; k < scale.Length; k++)
		{
			int num = start[k];
			int num2 = start[k + 1];
			float num3 = 0f;
			float num4 = 0f;
			float num5 = 0f;
			for (int l = num; l < num2; l++)
			{
				ref SbGuardEntry reference = ref entries[l];
				ref SbV3 reference2 = ref disp[reference.Id];
				float w = reference.W;
				num3 += reference2.x * w;
				num4 += reference2.y * w;
				num5 += reference2.z * w;
			}
			float num6 = (float)Math.Sqrt(num3 * num3 + num4 * num4 + num5 * num5);
			float num7 = scale[k] * threshold;
			MaxRatio = Math.Max(MaxRatio, num6 / Math.Max(0.0001f, num7));
			float num8 = num6 - num7;
			if (num8 <= 0f)
			{
				continue;
			}
			float num9 = 0.45f * num8 * num8 / (num8 + num7 * 0.5f) / (num6 * den[k]);
			corrections++;
			for (int m = num; m < num2; m++)
			{
				ref SbGuardEntry reference3 = ref entries[m];
				int id = reference3.Id;
				if (!array2[id])
				{
					float num10 = num9 * reference3.W;
					ref SbV3 reference4 = ref positions[id];
					reference4.x -= num3 * num10;
					reference4.y -= num4 * num10;
					reference4.z -= num5 * num10;
					ref SbV3 reference5 = ref disp[id];
					ref SbV3 reference6 = ref rest[id];
					reference5.x = reference4.x - reference6.x;
					reference5.y = reference4.y - reference6.y;
					reference5.z = reference4.z - reference6.z;
				}
			}
		}
		return corrections;
	}

	private int ProjectWide(SbV3[] positions, SbV3[] rest)
	{
		int num = 0;
		double[] dispWide = flat.DispWide;
		double[] weightWide = flat.WeightWide;
		bool[] array = pinned;
		SbGuardEntry[] entries = flat.Entries;
		int[] id = flat.Id3;
		int[] start = flat.Start;
		float[] scale = flat.Scale;
		float[] den = flat.Den;
		float threshold = Threshold;
		for (int i = 0; i < array.Length; i++)
		{
			int num2 = 3 * i;
			dispWide[num2] = positions[i].x - rest[i].x;
			dispWide[num2 + 1] = positions[i].y - rest[i].y;
			dispWide[num2 + 2] = positions[i].z - rest[i].z;
		}
		for (int j = 0; j < scale.Length; j++)
		{
			int num3 = start[j];
			int num4 = start[j + 1];
			double num5 = 0.0;
			double num6 = 0.0;
			double num7 = 0.0;
			for (int k = num3; k < num4; k++)
			{
				int num8 = id[k];
				double num9 = weightWide[k];
				num5 += dispWide[num8] * num9;
				num6 += dispWide[num8 + 1] * num9;
				num7 += dispWide[num8 + 2] * num9;
			}
			float num10 = (float)Math.Sqrt(num5 * num5 + num6 * num6 + num7 * num7);
			float num11 = scale[j] * threshold;
			MaxRatio = Math.Max(MaxRatio, num10 / Math.Max(0.0001f, num11));
			float num12 = num10 - num11;
			if (num12 <= 0f)
			{
				continue;
			}
			float num13 = 0.45f * num12 * num12 / (num12 + num11 * 0.5f) / (num10 * den[j]);
			num++;
			for (int l = num3; l < num4; l++)
			{
				int num14 = id[l];
				int id2 = entries[l].Id;
				if (!array[id2])
				{
					double num15 = (double)num13 * weightWide[l];
					ref SbV3 reference = ref positions[id2];
					reference.x = (float)((double)reference.x - num5 * num15);
					reference.y = (float)((double)reference.y - num6 * num15);
					reference.z = (float)((double)reference.z - num7 * num15);
					ref SbV3 reference2 = ref rest[id2];
					dispWide[num14] = reference.x - reference2.x;
					dispWide[num14 + 1] = reference.y - reference2.y;
					dispWide[num14 + 2] = reference.z - reference2.z;
				}
			}
		}
		return num;
	}

}
