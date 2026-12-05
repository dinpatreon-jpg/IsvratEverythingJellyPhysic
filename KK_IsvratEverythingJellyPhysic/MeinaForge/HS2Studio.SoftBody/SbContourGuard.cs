using System;

namespace HS2Studio.SoftBody;

internal sealed class SbContourGuard
{
	private readonly SbV3[] relative;

	private readonly SbV3[] displacement;

	private readonly float[,] fit;

	private readonly float[] mask;

	private readonly bool[] pinned;

	private readonly float span;

	private readonly SbTipStrain tipStrain = new SbTipStrain();

	private readonly bool localContour;

	private bool valid;

	private float lastWidth = -1f;

	internal bool Enabled = true;

	internal float TipStrength = 55f;

	internal float TipWidth = 45f;

	internal float FoldStrength;

	internal float LastTipActivation;

	internal SbContourGuard(SbVolumeCage cage)
	{
		localContour = cage.LocalContour;
		int num = cage.Points.Length;
		int num2 = num * 2 / 3;
		relative = new SbV3[num];
		displacement = new SbV3[num];
		mask = new float[num];
		fit = new float[4, num];
		pinned = cage.Pinned;
		SbV3 sbV = cage.Points[num2];
		float num3 = float.MaxValue;
		float num4 = float.MinValue;
		float num5 = float.MaxValue;
		float num6 = float.MinValue;
		for (int i = num2; i < num; i++)
		{
			SbV3 sbV2 = cage.Points[i];
			num3 = Math.Min(num3, sbV2.x);
			num4 = Math.Max(num4, sbV2.x);
			num5 = Math.Min(num5, sbV2.y);
			num6 = Math.Max(num6, sbV2.y);
		}
		span = Math.Max(0.001f, (num4 - num3 + (num6 - num5)) * 0.5f);
		for (int j = 0; j < num; j++)
		{
			SbV3 sbV3 = (cage.Points[j] - sbV) / span;
			relative[j] = sbV3;
		}
		ConfigureTip(TipWidth);
	}

	private void ConfigureTip(float width)
	{
		int num = relative.Length;
		valid = false;
		float num2 = Math.Max(0f, Math.Min(100f, width));
		float num3 = 0.35f + 0.003f * num2;
		double num4 = 0.29 + 0.0002 * (double)num2;
		double[,] array = new double[num, 4];
		double[] array2 = new double[num];
		double[,] array3 = new double[4, 8];
		for (int i = 0; i < num; i++)
		{
			SbV3 sbV = relative[i];
			float num5 = Smooth(((float)Math.Sqrt(sbV.Sqr) - 0.08f) / (num3 - 0.08f));
			mask[i] = (pinned[i] ? 0f : (1f - num5 * num5 * num5));
			array[i, 0] = 1.0;
			array[i, 1] = sbV.x;
			array[i, 2] = sbV.y;
			array[i, 3] = sbV.z;
			double num6 = 1.0 - Math.Exp((double)(0f - sbV.Sqr) / 0.0484);
			array2[i] = Math.Exp((double)(0f - sbV.Sqr) / (num4 * num4)) * num6 * num6;
			for (int j = 0; j < 4; j++)
			{
				for (int k = 0; k < 4; k++)
				{
					array3[j, k] += array2[i] * array[i, j] * array[i, k];
				}
			}
		}
		for (int l = 0; l < 4; l++)
		{
			array3[l, 4 + l] = 1.0;
		}
		for (int m = 0; m < 4; m++)
		{
			int num7 = m;
			for (int n = m + 1; n < 4; n++)
			{
				if (Math.Abs(array3[n, m]) > Math.Abs(array3[num7, m]))
				{
					num7 = n;
				}
			}
			if (Math.Abs(array3[num7, m]) < 1E-10)
			{
				return;
			}
			if (num7 != m)
			{
				for (int num8 = 0; num8 < 8; num8++)
				{
					double num9 = array3[m, num8];
					array3[m, num8] = array3[num7, num8];
					array3[num7, num8] = num9;
				}
			}
			double num10 = array3[m, m];
			for (int num11 = 0; num11 < 8; num11++)
			{
				array3[m, num11] /= num10;
			}
			for (int num12 = 0; num12 < 4; num12++)
			{
				if (num12 != m)
				{
					double num13 = array3[num12, m];
					for (int num14 = 0; num14 < 8; num14++)
					{
						array3[num12, num14] -= num13 * array3[m, num14];
					}
				}
			}
		}
		for (int num15 = 0; num15 < 4; num15++)
		{
			for (int num16 = 0; num16 < num; num16++)
			{
				double num17 = 0.0;
				for (int num18 = 0; num18 < 4; num18++)
				{
					num17 += array3[num15, 4 + num18] * array[num16, num18];
				}
				fit[num15, num16] = (float)(num17 * array2[num16]);
			}
		}
		valid = true;
		lastWidth = width;
	}

	private static float Smooth(float x)
	{
		x = Math.Max(0f, Math.Min(1f, x));
		return x * x * x * (10f + x * (-15f + 6f * x));
	}

	internal int Project(SbV3[] positions, SbV3[] rest, SbCurvatureGradient gradient)
	{
		int num = 0;
		LastTipActivation = 0f;
		if (!Enabled)
		{
			return 0;
		}
		if (FoldStrength > 0f && gradient != null)
		{
			float num2 = Math.Min(100f, FoldStrength) * 0.01f;
			num += gradient.Project(positions, rest, num2, 0.004f * (1f - num2) + 0.00012f * num2, 4f, 1.35f, 0.02f, 0.12f);
		}
		if (localContour)
		{
			if (gradient != null && TipStrength > 0f)
			{
				float num3 = Math.Min(100f, TipStrength) * 0.01f;
				num += gradient.Project(positions, rest, num3, 0.003f * (1f - num3) + 0.00015f * num3, 2f, 1.2f, 0.02f, 0.12f);
			}
			return num;
		}
		if (TipStrength <= 0f)
		{
			return num;
		}
		if (lastWidth != TipWidth)
		{
			ConfigureTip(TipWidth);
		}
		if (!valid)
		{
			return num;
		}
		float num4 = Math.Min(100f, TipStrength) * 0.01f;
		SbV3 sbV = default(SbV3);
		SbV3 sbV2 = default(SbV3);
		SbV3 sbV3 = default(SbV3);
		SbV3 sbV4 = default(SbV3);
		for (int i = 0; i < positions.Length; i++)
		{
			SbV3 sbV5 = positions[i] - rest[i];
			displacement[i] = sbV5;
			sbV += sbV5 * fit[0, i];
			sbV2 += sbV5 * fit[1, i];
			sbV3 += sbV5 * fit[2, i];
			sbV4 += sbV5 * fit[3, i];
		}
		double num5 = 0.0;
		double num6 = 0.0;
		for (int j = 0; j < positions.Length; j++)
		{
			if (mask[j] > 0f)
			{
				SbV3 sbV6 = relative[j];
				SbV3 sbV7 = sbV + sbV2 * sbV6.x + sbV3 * sbV6.y + sbV4 * sbV6.z - displacement[j];
				num5 += (double)(mask[j] * sbV7.Sqr);
				num6 += (double)mask[j];
			}
		}
		float num7 = (float)Math.Sqrt(num5 / Math.Max(1E-20, num6)) / span;
		LastTipActivation = Smooth((num7 - 0.0008f) / 0.006f);
		float num8 = LastTipActivation * num4 * (2f - num4);
		for (int k = 0; k < positions.Length; k++)
		{
			if (num8 > 0f && mask[k] > 0f)
			{
				SbV3 sbV8 = relative[k];
				SbV3 sbV9 = sbV + sbV2 * sbV8.x + sbV3 * sbV8.y + sbV4 * sbV8.z - displacement[k];
				positions[k] += sbV9 * (num8 * mask[k]);
			}
		}
		if (num8 > 0f)
		{
			num++;
		}
		return num + tipStrain.Project(positions, rest, relative, fit, mask, num4);
	}
}
