using System;

namespace HS2Studio.SoftBody;

internal static class SbContactShape
{
	internal static float SideFrom = -0.5f;

	internal static float SideTo = 0.3f;

	internal static float Capsule(SbContactSet c, int k, float px, float py, float pz, out float nx, out float ny, out float nz, out float s)
	{
		float ex;
		float ey;
		float ez;
		return Capsule(c, k, px, py, pz, out nx, out ny, out nz, out s, out ex, out ey, out ez);
	}

	internal static float Capsule(SbContactSet c, int k, float px, float py, float pz, out float nx, out float ny, out float nz, out float s, out float ex, out float ey, out float ez)
	{
		SbV3 sbV = c.A[k];
		SbV3 sbV2 = c.B[k];
		float num = sbV2.x - sbV.x;
		float num2 = sbV2.y - sbV.y;
		float num3 = sbV2.z - sbV.z;
		float num4 = px - sbV.x;
		float num5 = py - sbV.y;
		float num6 = pz - sbV.z;
		float num7 = num * num + num2 * num2 + num3 * num3;
		s = ((num7 > 1E-12f) ? ((num * num4 + num2 * num5 + num3 * num6) / num7) : 0f);
		if (s < 0f)
		{
			s = 0f;
		}
		else if (s > 1f)
		{
			s = 1f;
		}
		ex = num4 - num * s;
		ey = num5 - num2 * s;
		ez = num6 - num3 * s;
		float num8 = (float)Math.Sqrt(ex * ex + ey * ey + ez * ez);
		if (num8 > 1E-09f)
		{
			float num9 = 1f / num8;
			nx = ex * num9;
			ny = ey * num9;
			nz = ez * num9;
		}
		else
		{
			nx = (ny = (nz = 0f));
		}
		return num8 - c.R[k];
	}

	internal static float Union(SbContactSet c, int[] list, int at, int count, float blend, float px, float py, float pz, out float nx, out float ny, out float nz, out float vx, out float vy, out float vz, out float share, out SbV3 offset, out float radius)
	{
		float num = float.MaxValue;
		nx = (ny = (nz = (vx = (vy = (vz = 0f)))));
		share = 1f;
		float num2 = 0f;
		float num3 = 0f;
		float num4 = 0f;
		radius = 0f;
		for (int i = 0; i < count; i++)
		{
			int num5 = list[at + i];
			float nx2;
			float ny2;
			float nz2;
			float s;
			float ex;
			float ey;
			float ez;
			float num6 = Capsule(c, num5, px, py, pz, out nx2, out ny2, out nz2, out s, out ex, out ey, out ez);
			SbV3 sbV = c.VA[num5];
			SbV3 sbV2 = c.VB[num5];
			float num7 = sbV.x + (sbV2.x - sbV.x) * s;
			float num8 = sbV.y + (sbV2.y - sbV.y) * s;
			float num9 = sbV.z + (sbV2.z - sbV.z) * s;
			float num10 = c.Share[num5];
			float num11 = c.R[num5];
			if (i == 0)
			{
				num = num6;
				nx = nx2;
				ny = ny2;
				nz = nz2;
				vx = num7;
				vy = num8;
				vz = num9;
				share = num10;
				num2 = ex;
				num3 = ey;
				num4 = ez;
				radius = num11;
				continue;
			}
			float num12 = 0.5f + 0.5f * (num6 - num) / blend;
			if (num12 <= 0f)
			{
				num12 = 0f;
			}
			else if (num12 >= 1f)
			{
				num12 = 1f;
			}
			float num13 = 1f - num12;
			num = num12 * num + num13 * num6 - blend * num12 * num13;
			nx = num12 * nx + num13 * nx2;
			ny = num12 * ny + num13 * ny2;
			nz = num12 * nz + num13 * nz2;
			vx = num12 * vx + num13 * num7;
			vy = num12 * vy + num13 * num8;
			vz = num12 * vz + num13 * num9;
			share = num12 * share + num13 * num10;
			num2 = num12 * num2 + num13 * ex;
			num3 = num12 * num3 + num13 * ey;
			num4 = num12 * num4 + num13 * ez;
			radius = num12 * radius + num13 * num11;
		}
		float num14 = (float)Math.Sqrt(nx * nx + ny * ny + nz * nz);
		if (num14 > 1E-06f)
		{
			nx /= num14;
			ny /= num14;
			nz /= num14;
		}
		offset = new SbV3(num2, num3, num4);
		return num;
	}

	internal static float Side(SbV3 offset, float radius, SbV3 skin)
	{
		if (!(radius > 0f))
		{
			return 0f;
		}
		float num = ((0f - (offset.x * skin.x + offset.y * skin.y + offset.z * skin.z)) / radius - SideFrom) / (SideTo - SideFrom);
		if (num <= 0f)
		{
			return 0f;
		}
		if (num >= 1f)
		{
			return 1f;
		}
		return num * num * (3f - 2f * num);
	}

	internal static SbV3 PushDirection(float nx, float ny, float nz, SbV3 offset, float radius, SbV3 skin)
	{
		float num = ((radius > 0f) ? ((float)Math.Sqrt(offset.Sqr) / radius) : 1f);
		if (num > 1f)
		{
			num = 1f;
		}
		num *= num;
		float num2 = nx * num - skin.x * (1f - num);
		float num3 = ny * num - skin.y * (1f - num);
		float num4 = nz * num - skin.z * (1f - num);
		float num5 = (float)Math.Sqrt(num2 * num2 + num3 * num3 + num4 * num4);
		if (!(num5 > 1E-06f))
		{
			return new SbV3(0f - skin.x, 0f - skin.y, 0f - skin.z);
		}
		return new SbV3(num2 / num5, num3 / num5, num4 / num5);
	}

	internal static float Profile(float depth, float round, float cap)
	{
		if (depth <= 0f)
		{
			return 0f;
		}
		float num = ((depth < round) ? (depth * depth / (2f * round)) : (depth - round * 0.5f));
		float num2 = num / cap;
		float num3 = num2 * num2;
		return num / (float)Math.Sqrt(Math.Sqrt(1f + num3 * num3));
	}

	internal static float ProfileSlope(float depth, float round, float cap)
	{
		if (depth <= 0f)
		{
			return 0f;
		}
		float num = ((depth < round) ? (depth * depth / (2f * round)) : (depth - round * 0.5f)) / cap;
		float num2 = num * num;
		double num3 = 1f + num2 * num2;
		return ((depth < round) ? (depth / round) : 1f) / (float)(num3 * Math.Sqrt(Math.Sqrt(num3)));
	}
}
