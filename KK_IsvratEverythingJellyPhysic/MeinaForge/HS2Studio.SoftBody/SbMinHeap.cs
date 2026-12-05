using System;

namespace HS2Studio.SoftBody;

internal sealed class SbMinHeap
{
	private int[] id;

	private float[] key;

	private int n;

	internal SbMinHeap(int capacity)
	{
		id = new int[Math.Max(16, capacity)];
		key = new float[id.Length];
	}

	internal void Clear()
	{
		n = 0;
	}

	internal void Push(int i, float k)
	{
		if (n == id.Length)
		{
			Array.Resize(ref id, n * 2);
			Array.Resize(ref key, n * 2);
		}
		int num = n++;
		while (num > 0)
		{
			int num2 = num - 1 >> 1;
			if (key[num2] <= k)
			{
				break;
			}
			id[num] = id[num2];
			key[num] = key[num2];
			num = num2;
		}
		id[num] = i;
		key[num] = k;
	}

	internal bool Pop(out int i, out float k)
	{
		if (n == 0)
		{
			i = -1;
			k = 0f;
			return false;
		}
		i = id[0];
		k = key[0];
		n--;
		if (n == 0)
		{
			return true;
		}
		int num = id[n];
		float num2 = key[n];
		int num3 = 0;
		while (true)
		{
			int num4 = 2 * num3 + 1;
			if (num4 >= n)
			{
				break;
			}
			int num5 = num4 + 1;
			if (num5 < n && key[num5] < key[num4])
			{
				num4 = num5;
			}
			if (key[num4] >= num2)
			{
				break;
			}
			id[num3] = id[num4];
			key[num3] = key[num4];
			num3 = num4;
		}
		id[num3] = num;
		key[num3] = num2;
		return true;
	}
}
