using System;

namespace HS2Studio.SoftBody;

internal sealed class SbContactSet
{
	internal int Count;

	internal SbV3[] A = new SbV3[0];

	internal SbV3[] B = new SbV3[0];

	internal SbV3[] VA = new SbV3[0];

	internal SbV3[] VB = new SbV3[0];

	internal SbV3[] Lo = new SbV3[0];

	internal SbV3[] Hi = new SbV3[0];

	internal float[] R = new float[0];

	internal float[] Share = new float[0];

	internal void Clear()
	{
		Count = 0;
	}

	internal void Add(SbV3 a, SbV3 b, float r, float share = 1f)
	{
		Add(a, b, r, default(SbV3), default(SbV3), share);
	}

	internal void Add(SbV3 a, SbV3 b, float r, SbV3 va, SbV3 vb, float share = 1f)
	{
		if (A.Length <= Count)
		{
			int newSize = Count * 2 + 8;
			Array.Resize(ref A, newSize);
			Array.Resize(ref B, newSize);
			Array.Resize(ref VA, newSize);
			Array.Resize(ref VB, newSize);
			Array.Resize(ref Lo, newSize);
			Array.Resize(ref Hi, newSize);
			Array.Resize(ref R, newSize);
			Array.Resize(ref Share, newSize);
		}
		int num = Count++;
		A[num] = a;
		B[num] = b;
		VA[num] = va;
		VB[num] = vb;
		R[num] = r;
		Share[num] = share;
		Lo[num] = new SbV3(Math.Min(a.x, b.x) - r, Math.Min(a.y, b.y) - r, Math.Min(a.z, b.z) - r);
		Hi[num] = new SbV3(Math.Max(a.x, b.x) + r, Math.Max(a.y, b.y) + r, Math.Max(a.z, b.z) + r);
	}

	internal int Select(SbV3 c, float rad, float reach, int[] list, int at, int max, float[] scratch)
	{
		int num = 0;
		float num2 = rad + reach;
		for (int i = 0; i < Count; i++)
		{
			SbV3 sbV = Lo[i];
			SbV3 sbV2 = Hi[i];
			if (c.x < sbV.x - num2 || c.x > sbV2.x + num2 || c.y < sbV.y - num2 || c.y > sbV2.y + num2 || c.z < sbV.z - num2 || c.z > sbV2.z + num2)
			{
				continue;
			}
			float nx;
			float ny;
			float nz;
			float s;
			float num3 = SbContactShape.Capsule(this, i, c.x, c.y, c.z, out nx, out ny, out nz, out s) - rad;
			if (num3 > reach)
			{
				continue;
			}
			int num4;
			if (num < max)
			{
				num4 = num++;
			}
			else
			{
				if (!(num3 < scratch[max - 1]))
				{
					continue;
				}
				num4 = max - 1;
			}
			while (num4 > 0 && scratch[num4 - 1] > num3)
			{
				scratch[num4] = scratch[num4 - 1];
				list[at + num4] = list[at + num4 - 1];
				num4--;
			}
			scratch[num4] = num3;
			list[at + num4] = i;
		}
		return num;
	}
}
