using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;

namespace HS2Studio.SoftBody;

internal sealed class SbContactSolid
{

	internal static void Closest(float[] col, int c, float px, float py, float pz, out float qx, out float qy, out float qz)
	{
		int num = 14 * c;
		if (col[num] == 0f)
		{
			float num2 = col[num + 1];
			float num3 = col[num + 2];
			float num4 = col[num + 3];
			float num5 = col[num + 4] - num2;
			float num6 = col[num + 5] - num3;
			float num7 = col[num + 6] - num4;
			float num8 = num5 * num5 + num6 * num6 + num7 * num7;
			float num9 = ((num8 < 1E-18f) ? 0f : (((px - num2) * num5 + (py - num3) * num6 + (pz - num4) * num7) / num8));
			num9 = ((num9 < 0f) ? 0f : ((num9 > 1f) ? 1f : num9));
			qx = num2 + num9 * num5;
			qy = num3 + num9 * num6;
			qz = num4 + num9 * num7;
		}
		else
		{
			ClosestTri(px, py, pz, col, num + 1, num + 4, num + 7, out var qx2, out var qy2, out var qz2);
			ClosestTri(px, py, pz, col, num + 1, num + 7, num + 10, out var qx3, out var qy3, out var qz3);
			float num10 = (px - qx2) * (px - qx2) + (py - qy2) * (py - qy2) + (pz - qz2) * (pz - qz2);
			float num11 = (px - qx3) * (px - qx3) + (py - qy3) * (py - qy3) + (pz - qz3) * (pz - qz3);
			if (num10 <= num11)
			{
				qx = qx2;
				qy = qy2;
				qz = qz2;
			}
			else
			{
				qx = qx3;
				qy = qy3;
				qz = qz3;
			}
		}
	}

	internal static void ClosestTri(float px, float py, float pz, float[] c, int ia, int ib, int ic, out float qx, out float qy, out float qz)
	{
		float num = c[ia];
		float num2 = c[ia + 1];
		float num3 = c[ia + 2];
		float num4 = c[ib];
		float num5 = c[ib + 1];
		float num6 = c[ib + 2];
		float num7 = c[ic];
		float num8 = c[ic + 1];
		float num9 = c[ic + 2];
		float num10 = num4 - num;
		float num11 = num5 - num2;
		float num12 = num6 - num3;
		float num13 = num7 - num;
		float num14 = num8 - num2;
		float num15 = num9 - num3;
		float num16 = px - num;
		float num17 = py - num2;
		float num18 = pz - num3;
		float num19 = num10 * num16 + num11 * num17 + num12 * num18;
		float num20 = num13 * num16 + num14 * num17 + num15 * num18;
		if (num19 <= 0f && num20 <= 0f)
		{
			qx = num;
			qy = num2;
			qz = num3;
			return;
		}
		float num21 = px - num4;
		float num22 = py - num5;
		float num23 = pz - num6;
		float num24 = num10 * num21 + num11 * num22 + num12 * num23;
		float num25 = num13 * num21 + num14 * num22 + num15 * num23;
		if (num24 >= 0f && num25 <= num24)
		{
			qx = num4;
			qy = num5;
			qz = num6;
			return;
		}
		float num26 = num19 * num25 - num24 * num20;
		if (num26 <= 0f && num19 >= 0f && num24 <= 0f)
		{
			float num27 = num19 / (num19 - num24);
			qx = num + num10 * num27;
			qy = num2 + num11 * num27;
			qz = num3 + num12 * num27;
			return;
		}
		float num28 = px - num7;
		float num29 = py - num8;
		float num30 = pz - num9;
		float num31 = num10 * num28 + num11 * num29 + num12 * num30;
		float num32 = num13 * num28 + num14 * num29 + num15 * num30;
		if (num32 >= 0f && num31 <= num32)
		{
			qx = num7;
			qy = num8;
			qz = num9;
			return;
		}
		float num33 = num31 * num20 - num19 * num32;
		if (num33 <= 0f && num20 >= 0f && num32 <= 0f)
		{
			float num34 = num20 / (num20 - num32);
			qx = num + num13 * num34;
			qy = num2 + num14 * num34;
			qz = num3 + num15 * num34;
			return;
		}
		float num35 = num24 * num32 - num31 * num25;
		if (num35 <= 0f && num25 - num24 >= 0f && num31 - num32 >= 0f)
		{
			float num36 = (num25 - num24) / (num25 - num24 + (num31 - num32));
			qx = num4 + (num7 - num4) * num36;
			qy = num5 + (num8 - num5) * num36;
			qz = num6 + (num9 - num6) * num36;
		}
		else
		{
			float num37 = 1f / (num35 + num33 + num26);
			float num38 = num33 * num37;
			float num39 = num26 * num37;
			qx = num + num10 * num38 + num13 * num39;
			qy = num2 + num11 * num38 + num14 * num39;
			qz = num3 + num12 * num38 + num15 * num39;
		}
	}
}
