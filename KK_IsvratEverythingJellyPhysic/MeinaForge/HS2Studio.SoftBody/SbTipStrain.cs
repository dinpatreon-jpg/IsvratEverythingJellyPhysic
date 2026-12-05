using System;

namespace HS2Studio.SoftBody;

internal sealed class SbTipStrain
{
	private readonly double[,] a = new double[3, 3];

	private readonly double[,] v = new double[3, 3];

	private readonly SbV3[] r = new SbV3[3];

	private readonly SbV3[] d = new SbV3[3];

	private readonly SbV3[] f = new SbV3[3];

	private readonly SbV3[] change = new SbV3[3];

	private readonly double[] logs = new double[3];

	private readonly double[] scale = new double[3];

	internal float LastAnisotropy = 1f;

	internal int Project(SbV3[] positions, SbV3[] rest, SbV3[] relative, float[,] fit, float[] mask, float strength)
	{
		LastAnisotropy = 1f;
		for (int i = 0; i < 3; i++)
		{
			r[i] = default(SbV3);
			d[i] = default(SbV3);
		}
		SbV3 sbV = rest[rest.Length * 2 / 3];
		for (int j = 0; j < rest.Length; j++)
		{
			SbV3 sbV2 = rest[j] - sbV;
			SbV3 sbV3 = positions[j] - rest[j];
			for (int k = 0; k < 3; k++)
			{
				float num = fit[k + 1, j];
				r[k] += sbV2 * num;
				d[k] += sbV3 * num;
			}
		}
		SbV3 b = SbV3.Cross(r[1], r[2]);
		SbV3 sbV4 = SbV3.Cross(r[2], r[0]);
		SbV3 sbV5 = SbV3.Cross(r[0], r[1]);
		float num2 = SbV3.Dot(r[0], b);
		if (Math.Abs(num2) < 1E-12f)
		{
			return 0;
		}
		b /= num2;
		sbV4 /= num2;
		sbV5 /= num2;
		SbV3 sbV6 = r[0] + d[0];
		SbV3 sbV7 = r[1] + d[1];
		SbV3 sbV8 = r[2] + d[2];
		f[0] = sbV6 * b.x + sbV7 * sbV4.x + sbV8 * sbV5.x;
		f[1] = sbV6 * b.y + sbV7 * sbV4.y + sbV8 * sbV5.y;
		f[2] = sbV6 * b.z + sbV7 * sbV4.z + sbV8 * sbV5.z;
		if (SbV3.Dot(f[0], SbV3.Cross(f[1], f[2])) <= 1E-06f)
		{
			return 0;
		}
		for (int l = 0; l < 3; l++)
		{
			for (int m = 0; m < 3; m++)
			{
				a[l, m] = SbV3.Dot(f[l], f[m]);
				v[l, m] = ((l == m) ? 1 : 0);
			}
		}
		for (int n = 0; n < 8; n++)
		{
			for (int num3 = 0; num3 < 2; num3++)
			{
				for (int num4 = num3 + 1; num4 < 3; num4++)
				{
					double num5 = a[num3, num4];
					if (Math.Abs(num5) < 1E-12)
					{
						continue;
					}
					double num6 = (a[num4, num4] - a[num3, num3]) / (2.0 * num5);
					double num7 = (double)((num6 >= 0.0) ? 1 : (-1)) / (Math.Abs(num6) + Math.Sqrt(1.0 + num6 * num6));
					double num8 = 1.0 / Math.Sqrt(1.0 + num7 * num7);
					double num9 = num7 * num8;
					a[num3, num3] -= num7 * num5;
					a[num4, num4] += num7 * num5;
					a[num3, num4] = (a[num4, num3] = 0.0);
					for (int num10 = 0; num10 < 3; num10++)
					{
						if (num10 != num3 && num10 != num4)
						{
							double num11 = a[num10, num3];
							double num12 = a[num10, num4];
							a[num10, num3] = (a[num3, num10] = num8 * num11 - num9 * num12);
							a[num10, num4] = (a[num4, num10] = num9 * num11 + num8 * num12);
						}
						double num13 = v[num10, num3];
						double num14 = v[num10, num4];
						v[num10, num3] = num8 * num13 - num9 * num14;
						v[num10, num4] = num9 * num13 + num8 * num14;
					}
				}
			}
		}
		double num15 = 0.0;
		double num16 = double.MaxValue;
		double num17 = double.MinValue;
		for (int num18 = 0; num18 < 3; num18++)
		{
			if (a[num18, num18] < 1E-10)
			{
				return 0;
			}
			logs[num18] = 0.5 * Math.Log(a[num18, num18]);
			num15 += logs[num18] / 3.0;
			num16 = Math.Min(num16, logs[num18]);
			num17 = Math.Max(num17, logs[num18]);
		}
		double num19 = num17 - num16;
		LastAnisotropy = (float)Math.Exp(num19);
		double num20 = num19 - Math.Log(1.35);
		if (num20 <= 0.0 || strength <= 0f)
		{
			return 0;
		}
		double num21 = (double)(strength * strength) * num20 * num20 / ((num20 + 0.12) * num19);
		for (int num22 = 0; num22 < 3; num22++)
		{
			scale[num22] = Math.Exp((num15 - logs[num22]) * num21) - 1.0;
		}
		for (int num23 = 0; num23 < 3; num23++)
		{
			SbV3 b2 = r[num23];
			SbV3 sbV9 = default(SbV3);
			for (int num24 = 0; num24 < 3; num24++)
			{
				SbV3 sbV10 = new SbV3((float)v[0, num24], (float)v[1, num24], (float)v[2, num24]);
				SbV3 sbV11 = f[0] * sbV10.x + f[1] * sbV10.y + f[2] * sbV10.z;
				sbV9 += sbV11 * (float)(scale[num24] * (double)SbV3.Dot(sbV10, b2));
			}
			change[num23] = sbV9;
		}
		for (int num25 = 0; num25 < positions.Length; num25++)
		{
			if (mask[num25] > 0f)
			{
				SbV3 sbV12 = relative[num25];
				positions[num25] += (change[0] * sbV12.x + change[1] * sbV12.y + change[2] * (sbV12.z + 0.16f)) * mask[num25];
			}
		}
		return 1;
	}
}
