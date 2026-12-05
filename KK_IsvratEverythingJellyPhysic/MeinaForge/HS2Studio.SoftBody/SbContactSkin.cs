using System;

namespace HS2Studio.SoftBody;

internal sealed class SbContactSkin
{
	internal int Count;

	internal float BindPerMeter = 10f;

	internal int[] Start = new int[1];

	internal int[] Nbr = new int[0];

	internal float[] Area = new float[0];

	internal float[] EdgeLen = new float[0];

	internal float[] EdgeW = new float[0];

	internal float[] Border = new float[0];

	internal SbV3[] Pos;

	internal int[] Tri;

	internal float[] Give;

	internal float[] Tension;

	internal static float AreolaSize = 0.2f;

	internal static float AreolaGive = 0.6f;

	internal static float AreolaTension = 2f;

	internal static float BaseGive = 0.5f;

	internal static float BaseReach = 0.35f;

	internal static float LowerGive = 0.4f;

	internal static float UpperFirm = 0.12f;

	internal static SbContactSkin Build(int count, int[] start, int[] nbr, SbV3[] pos, float[] area, bool[] border, float bindPerMeter, SbV3[] nrm = null, SbV3 up = default(SbV3))
	{
		SbContactSkin sbContactSkin = new SbContactSkin
		{
			Count = count,
			BindPerMeter = bindPerMeter,
			Start = start,
			Nbr = nbr,
			Area = area
		};
		sbContactSkin.EdgeLen = new float[nbr.Length];
		sbContactSkin.EdgeW = new float[nbr.Length];
		for (int i = 0; i < count; i++)
		{
			for (int j = start[i]; j < start[i + 1]; j++)
			{
				int num = nbr[j];
				float num2 = (float)Math.Sqrt((pos[i] - pos[num]).Sqr);
				sbContactSkin.EdgeLen[j] = num2;
				sbContactSkin.EdgeW[j] = ((num2 > 1E-09f) ? ((area[i] + area[num]) * 0.5f / (num2 * num2)) : 0f);
			}
		}
		float[] array = new float[count];
		for (int k = 0; k < count; k++)
		{
			array[k] = ((border != null && border[k]) ? 0f : float.MaxValue);
		}
		SbMinHeap sbMinHeap = new SbMinHeap(count);
		for (int l = 0; l < count; l++)
		{
			if (array[l] == 0f)
			{
				sbMinHeap.Push(l, 0f);
			}
		}
		int i2;
		float k2;
		while (sbMinHeap.Pop(out i2, out k2))
		{
			if (k2 > array[i2])
			{
				continue;
			}
			for (int m = start[i2]; m < start[i2 + 1]; m++)
			{
				int num3 = nbr[m];
				float num4 = k2 + sbContactSkin.EdgeLen[m];
				if (num4 < array[num3])
				{
					array[num3] = num4;
					sbMinHeap.Push(num3, num4);
				}
			}
		}
		sbContactSkin.Border = array;
		if (nrm != null && nrm.Length >= count)
		{
			Material(sbContactSkin, pos, nrm, border, (up.Sqr > 0f) ? up : new SbV3(0f, 1f, 0f));
		}
		return sbContactSkin;
	}

	private static float Smooth(float a, float b, float x)
	{
		float num = (x - a) / (b - a);
		if (!(num <= 0f))
		{
			if (!(num >= 1f))
			{
				return num * num * (3f - 2f * num);
			}
			return 1f;
		}
		return 0f;
	}

	private static void Material(SbContactSkin s, SbV3[] pos, SbV3[] nrm, bool[] border, SbV3 up)
	{
		int count = s.Count;
		s.Give = new float[count];
		s.Tension = new float[count];
		for (int i = 0; i < count; i++)
		{
			s.Give[i] = 1f;
			s.Tension[i] = 1f;
		}
		int[] array = new int[count];
		for (int j = 0; j < count; j++)
		{
			array[j] = -1;
		}
		int[] array2 = new int[count];
		int num = 0;
		for (int k = 0; k < count; k++)
		{
			if (array[k] >= 0)
			{
				continue;
			}
			int num2 = 0;
			int num3 = 0;
			array2[num3++] = k;
			array[k] = num;
			while (num2 < num3)
			{
				int num4 = array2[num2++];
				for (int l = s.Start[num4]; l < s.Start[num4 + 1]; l++)
				{
					int num5 = s.Nbr[l];
					if (array[num5] < 0)
					{
						array[num5] = num;
						array2[num3++] = num5;
					}
				}
			}
			if (num3 > 8)
			{
				MaterialPart(s, pos, nrm, border, up, array, num, array2, num3);
			}
			num++;
		}
	}

	private static void MaterialPart(SbContactSkin s, SbV3[] pos, SbV3[] nrm, bool[] border, SbV3 up, int[] part, int me, int[] members, int count)
	{
		int count2 = s.Count;
		double num = 0.0;
		double num2 = 0.0;
		double num3 = 0.0;
		double num4 = 0.0;
		double num5 = 0.0;
		double num6 = 0.0;
		double num7 = 0.0;
		for (int i = 0; i < count; i++)
		{
			int num8 = members[i];
			float num9 = s.Area[num8];
			if (num9 > 0f)
			{
				num += (double)(nrm[num8].x * num9);
				num2 += (double)(nrm[num8].y * num9);
				num3 += (double)(nrm[num8].z * num9);
				num4 += (double)(pos[num8].x * num9);
				num5 += (double)(pos[num8].y * num9);
				num6 += (double)(pos[num8].z * num9);
				num7 += (double)num9;
			}
		}
		if (!(num7 > 0.0))
		{
			return;
		}
		double num10 = Math.Sqrt(num * num + num2 * num2 + num3 * num3);
		if (!(num10 > 0.0))
		{
			return;
		}
		SbV3 b = new SbV3((float)(num / num10), (float)(num2 / num10), (float)(num3 / num10));
		SbV3 sbV = new SbV3((float)(num4 / num7), (float)(num5 / num7), (float)(num6 / num7));
		int num11 = -1;
		float num12 = float.MinValue;
		for (int j = 0; j < count; j++)
		{
			int num13 = members[j];
			if (s.Area[num13] > 0f && (border == null || !border[num13]))
			{
				float num14 = SbV3.Dot(pos[num13] - sbV, b);
				if (num14 > num12)
				{
					num12 = num14;
					num11 = num13;
				}
			}
		}
		if (num11 < 0)
		{
			return;
		}
		float num15 = (float)Math.Sqrt(num7 / Math.PI);
		float bindPerMeter = s.BindPerMeter;
		float num16 = Math.Min(Math.Max(AreolaSize * num15, 0.015f * bindPerMeter), 0.032f * bindPerMeter);
		float[] array = new float[count2];
		for (int k = 0; k < count2; k++)
		{
			array[k] = float.MaxValue;
		}
		array[num11] = 0f;
		SbMinHeap sbMinHeap = new SbMinHeap(count2);
		sbMinHeap.Push(num11, 0f);
		int i2;
		float k2;
		while (sbMinHeap.Pop(out i2, out k2))
		{
			if (k2 > array[i2])
			{
				continue;
			}
			for (int l = s.Start[i2]; l < s.Start[i2 + 1]; l++)
			{
				int num17 = s.Nbr[l];
				float num18 = k2 + s.EdgeLen[l];
				if (num18 < array[num17])
				{
					array[num17] = num18;
					sbMinHeap.Push(num17, num18);
				}
			}
		}
		float num19 = SbV3.Dot(pos[num11], up);
		for (int m = 0; m < count; m++)
		{
			int num20 = members[m];
			float num21 = 1f - Smooth(0.5f * num16, 1.2f * num16, array[num20]);
			float num22 = 1f - Smooth(0.7f * num16, 1.15f * num16, array[num20]);
			float num23 = SbV3.Dot(pos[num20], up) - num19;
			float num24 = (BaseGive + (1f - BaseGive) * Smooth(0f, BaseReach * num15, s.Border[num20])) * (1f - (1f - AreolaGive) * num21) * (1f + LowerGive * Smooth(0f, 0.6f * num15, 0f - num23)) * (1f - UpperFirm * Smooth(0f, 0.8f * num15, num23));
			s.Give[num20] = num24;
			s.Tension[num20] = 1f + AreolaTension * num22;
		}
	}

	internal static SbContactSkin Join(SbContactSkin a, SbContactSkin b)
	{
		if (a == null)
		{
			return b;
		}
		if (b == null)
		{
			return a;
		}
		int num = a.Count + b.Count;
		SbContactSkin sbContactSkin = new SbContactSkin
		{
			Count = num,
			BindPerMeter = a.BindPerMeter
		};
		sbContactSkin.Start = new int[num + 1];
		sbContactSkin.Nbr = new int[a.Nbr.Length + b.Nbr.Length];
		sbContactSkin.EdgeLen = new float[sbContactSkin.Nbr.Length];
		sbContactSkin.EdgeW = new float[sbContactSkin.Nbr.Length];
		sbContactSkin.Area = new float[num];
		sbContactSkin.Border = new float[num];
		if (a.Give != null && b.Give != null)
		{
			sbContactSkin.Give = new float[num];
			sbContactSkin.Tension = new float[num];
			Array.Copy(a.Give, sbContactSkin.Give, a.Count);
			Array.Copy(b.Give, 0, sbContactSkin.Give, a.Count, b.Count);
			Array.Copy(a.Tension, sbContactSkin.Tension, a.Count);
			Array.Copy(b.Tension, 0, sbContactSkin.Tension, a.Count, b.Count);
		}
		Array.Copy(a.Area, sbContactSkin.Area, a.Count);
		Array.Copy(b.Area, 0, sbContactSkin.Area, a.Count, b.Count);
		Array.Copy(a.Border, sbContactSkin.Border, a.Count);
		Array.Copy(b.Border, 0, sbContactSkin.Border, a.Count, b.Count);
		Array.Copy(a.Nbr, sbContactSkin.Nbr, a.Nbr.Length);
		Array.Copy(a.EdgeLen, sbContactSkin.EdgeLen, a.Nbr.Length);
		Array.Copy(a.EdgeW, sbContactSkin.EdgeW, a.Nbr.Length);
		for (int i = 0; i < b.Nbr.Length; i++)
		{
			sbContactSkin.Nbr[a.Nbr.Length + i] = b.Nbr[i] + a.Count;
			sbContactSkin.EdgeLen[a.Nbr.Length + i] = b.EdgeLen[i];
			sbContactSkin.EdgeW[a.Nbr.Length + i] = b.EdgeW[i];
		}
		for (int j = 0; j <= a.Count; j++)
		{
			sbContactSkin.Start[j] = a.Start[j];
		}
		for (int k = 1; k <= b.Count; k++)
		{
			sbContactSkin.Start[a.Count + k] = a.Nbr.Length + b.Start[k];
		}
		return sbContactSkin;
	}
}
