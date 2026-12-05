using System;

namespace HS2Studio.SoftBody;

internal static class MfRigidFit
{
	private static readonly double[] _n = new double[16];

	private static readonly double[] _v = new double[16];

	internal static bool Rotation(double[] h, out double qw, out double qx, out double qy, out double qz)
	{
		qw = 1.0;
		qx = (qy = (qz = 0.0));
		double num = h[0];
		double num2 = h[1];
		double num3 = h[2];
		double num4 = h[3];
		double num5 = h[4];
		double num6 = h[5];
		double num7 = h[6];
		double num8 = h[7];
		double num9 = h[8];
		double[] n = _n;
		n[0] = num + num5 + num9;
		n[1] = num6 - num8;
		n[2] = num7 - num3;
		n[3] = num2 - num4;
		n[4] = n[1];
		n[5] = num - num5 - num9;
		n[6] = num2 + num4;
		n[7] = num7 + num3;
		n[8] = n[2];
		n[9] = n[6];
		n[10] = 0.0 - num + num5 - num9;
		n[11] = num6 + num8;
		n[12] = n[3];
		n[13] = n[7];
		n[14] = n[11];
		n[15] = 0.0 - num - num5 + num9;
		double num10 = 0.0;
		for (int i = 0; i < 16; i++)
		{
			num10 = Math.Max(num10, Math.Abs(n[i]));
		}
		if (!(num10 > 0.0) || double.IsInfinity(num10))
		{
			return false;
		}
		Jacobi(n, _v);
		int num11 = 0;
		int num12 = -1;
		for (int j = 1; j < 4; j++)
		{
			if (n[5 * j] > n[5 * num11])
			{
				num11 = j;
			}
		}
		for (int k = 0; k < 4; k++)
		{
			if (k != num11 && (num12 < 0 || n[5 * k] > n[5 * num12]))
			{
				num12 = k;
			}
		}
		if (n[5 * num11] - n[5 * num12] <= 1E-09 * num10)
		{
			return false;
		}
		double num13 = _v[num11];
		double num14 = _v[4 + num11];
		double num15 = _v[8 + num11];
		double num16 = _v[12 + num11];
		double num17 = Math.Sqrt(num13 * num13 + num14 * num14 + num15 * num15 + num16 * num16);
		if (!(num17 > 0.0))
		{
			return false;
		}
		if (num13 < 0.0)
		{
			num17 = 0.0 - num17;
		}
		qw = num13 / num17;
		qx = num14 / num17;
		qy = num15 / num17;
		qz = num16 / num17;
		return true;
	}

	private static void Jacobi(double[] a, double[] v)
	{
		for (int i = 0; i < 16; i++)
		{
			v[i] = ((i % 5 == 0) ? 1 : 0);
		}
		for (int j = 0; j < 50; j++)
		{
			double num = 0.0;
			double num2 = 0.0;
			for (int k = 0; k < 4; k++)
			{
				num2 += a[5 * k] * a[5 * k];
				for (int l = k + 1; l < 4; l++)
				{
					num += a[4 * k + l] * a[4 * k + l];
				}
			}
			if (num <= 1E-30 * (num2 + 1E-300))
			{
				break;
			}
			for (int m = 0; m < 3; m++)
			{
				for (int n = m + 1; n < 4; n++)
				{
					double num3 = a[4 * m + n];
					if (num3 != 0.0)
					{
						double num4 = a[5 * m];
						double num5 = (a[5 * n] - num4) / (2.0 * num3);
						double num6 = (double)Math.Sign(num5) / (Math.Abs(num5) + Math.Sqrt(num5 * num5 + 1.0));
						if (num5 == 0.0)
						{
							num6 = 1.0;
						}
						double num7 = 1.0 / Math.Sqrt(num6 * num6 + 1.0);
						double num8 = num6 * num7;
						for (int num9 = 0; num9 < 4; num9++)
						{
							double num10 = a[4 * num9 + m];
							double num11 = a[4 * num9 + n];
							a[4 * num9 + m] = num7 * num10 - num8 * num11;
							a[4 * num9 + n] = num8 * num10 + num7 * num11;
						}
						for (int num12 = 0; num12 < 4; num12++)
						{
							double num13 = a[4 * m + num12];
							double num14 = a[4 * n + num12];
							a[4 * m + num12] = num7 * num13 - num8 * num14;
							a[4 * n + num12] = num8 * num13 + num7 * num14;
						}
						for (int num15 = 0; num15 < 4; num15++)
						{
							double num16 = v[4 * num15 + m];
							double num17 = v[4 * num15 + n];
							v[4 * num15 + m] = num7 * num16 - num8 * num17;
							v[4 * num15 + n] = num8 * num16 + num7 * num17;
						}
					}
				}
			}
		}
	}
}
