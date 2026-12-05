using System;
using System.Collections.Generic;

namespace HS2Studio.SoftBody;

internal sealed class SbRefine
{
	internal int N0;

	internal int N;

	internal int[] ParA;

	internal int[] ParB;

	internal int[] Tri;

	internal SbV3[] Bind;

	internal int[] Tri0;

	internal static SbRefine Build(SbV3[] pos, int n, int[] tri, float maxEdge, int levels)
	{
		List<SbV3> list = new List<SbV3>(n);
		for (int i = 0; i < n; i++)
		{
			list.Add(pos[i]);
		}
		List<int> list2 = new List<int>();
		List<int> list3 = new List<int>();
		int[] array = (int[])tri.Clone();
		float num = maxEdge * maxEdge;
		for (int j = 0; j < levels; j++)
		{
			SbV3[] array2 = Normals(list, array);
			Dictionary<long, int> dictionary = new Dictionary<long, int>();
			bool flag = false;
			for (int k = 0; k + 2 < array.Length; k += 3)
			{
				for (int l = 0; l < 3; l++)
				{
					int num2 = array[k + l];
					int num3 = array[k + (l + 1) % 3];
					long key = Key(num2, num3);
					if (!dictionary.ContainsKey(key) && !((list[num2] - list[num3]).Sqr <= num))
					{
						int num4 = Math.Min(num2, num3);
						int num5 = Math.Max(num2, num3);
						dictionary[key] = list.Count;
						list.Add(Mid(list[num4], list[num5], array2[num4], array2[num5]));
						list2.Add(num4);
						list3.Add(num5);
						flag = true;
					}
				}
			}
			if (!flag)
			{
				break;
			}
			List<int> list4 = new List<int>(array.Length * 2);
			for (int m = 0; m + 2 < array.Length; m += 3)
			{
				int a = array[m];
				int b = array[m + 1];
				int c = array[m + 2];
				int value;
				bool flag2 = dictionary.TryGetValue(Key(a, b), out value);
				int value2;
				bool flag3 = dictionary.TryGetValue(Key(b, c), out value2);
				int value3;
				bool flag4 = dictionary.TryGetValue(Key(c, a), out value3);
				switch ((flag2 ? 1 : 0) + (flag3 ? 1 : 0) + (flag4 ? 1 : 0))
				{
				case 0:
					list4.Add(a);
					list4.Add(b);
					list4.Add(c);
					continue;
				case 3:
					Add(list4, a, value, value3);
					Add(list4, value, b, value2);
					Add(list4, value3, value2, c);
					Add(list4, value, value2, value3);
					continue;
				case 1:
					if (flag3)
					{
						Rot(ref a, ref b, ref c);
						value = value2;
					}
					else if (flag4)
					{
						Rot(ref a, ref b, ref c);
						Rot(ref a, ref b, ref c);
						value = value3;
					}
					Add(list4, a, value, c);
					Add(list4, value, b, c);
					continue;
				}
				if (!flag2)
				{
					Rot(ref a, ref b, ref c);
					int num6 = value2;
					value2 = value3;
					value = num6;
				}
				else if (!flag3)
				{
					Rot(ref a, ref b, ref c);
					Rot(ref a, ref b, ref c);
					int num7 = value;
					value = value3;
					value2 = num7;
				}
				Add(list4, value, b, value2);
				if ((list[a] - list[value2]).Sqr <= (list[value] - list[c]).Sqr)
				{
					Add(list4, a, value, value2);
					Add(list4, a, value2, c);
				}
				else
				{
					Add(list4, a, value, c);
					Add(list4, value, value2, c);
				}
			}
			array = list4.ToArray();
		}
		if (list.Count == n)
		{
			return null;
		}
		return new SbRefine
		{
			N0 = n,
			N = list.Count,
			ParA = list2.ToArray(),
			ParB = list3.ToArray(),
			Tri = array,
			Bind = list.ToArray(),
			Tri0 = (int[])tri.Clone()
		};
	}

	internal void Positions(SbV3[] P, SbV3[] Nrm)
	{
		for (int i = N0; i < N; i++)
		{
			int num = ParA[i - N0];
			int num2 = ParB[i - N0];
			SbV3 sbV = Nrm[num];
			SbV3 sbV2 = Nrm[num2];
			P[i] = Mid(P[num], P[num2], sbV, sbV2);
			SbV3 sbV3 = sbV + sbV2;
			float num3 = (float)Math.Sqrt(sbV3.Sqr);
			Nrm[i] = ((num3 > 1E-12f) ? (sbV3 * (1f / num3)) : sbV);
		}
	}

	internal void SurfaceNormals(SbV3[] P, SbV3[] given, SbV3[] outN)
	{
		for (int i = 0; i < N0; i++)
		{
			outN[i] = default(SbV3);
		}
		int[] tri = Tri0;
		for (int j = 0; j + 2 < tri.Length; j += 3)
		{
			SbV3 sbV = P[tri[j]];
			SbV3 sbV2 = P[tri[j + 1]] - sbV;
			SbV3 sbV3 = P[tri[j + 2]] - sbV;
			SbV3 sbV4 = new SbV3(sbV2.y * sbV3.z - sbV2.z * sbV3.y, sbV2.z * sbV3.x - sbV2.x * sbV3.z, sbV2.x * sbV3.y - sbV2.y * sbV3.x);
			outN[tri[j]] = outN[tri[j]] + sbV4;
			outN[tri[j + 1]] = outN[tri[j + 1]] + sbV4;
			outN[tri[j + 2]] = outN[tri[j + 2]] + sbV4;
		}
		double num = 0.0;
		for (int k = 0; k < N0; k++)
		{
			num += (double)(outN[k].x * given[k].x + outN[k].y * given[k].y + outN[k].z * given[k].z);
		}
		float num2 = ((!(num < 0.0)) ? 1 : (-1));
		for (int l = 0; l < N0; l++)
		{
			float num3 = (float)Math.Sqrt(outN[l].Sqr);
			outN[l] = ((num3 > 1E-20f) ? (outN[l] * (num2 / num3)) : given[l]);
		}
	}

	internal void Positions(SbV3[] P, SbV3[] Nrm, int from, int to)
	{
		for (int i = Math.Max(N0, from); i < to && i < N; i++)
		{
			int num = ParA[i - N0];
			int num2 = ParB[i - N0];
			SbV3 sbV = Nrm[num];
			SbV3 sbV2 = Nrm[num2];
			P[i] = Mid(P[num], P[num2], sbV, sbV2);
			SbV3 sbV3 = sbV + sbV2;
			float num3 = (float)Math.Sqrt(sbV3.Sqr);
			Nrm[i] = ((num3 > 1E-12f) ? (sbV3 * (1f / num3)) : sbV);
		}
	}

	internal void Positions(SbV3[] P, SbV3[] Nrm, bool[] need)
	{
		for (int i = N0; i < N; i++)
		{
			if (need[i])
			{
				int num = ParA[i - N0];
				int num2 = ParB[i - N0];
				SbV3 sbV = Nrm[num];
				SbV3 sbV2 = Nrm[num2];
				P[i] = Mid(P[num], P[num2], sbV, sbV2);
				SbV3 sbV3 = sbV + sbV2;
				float num3 = (float)Math.Sqrt(sbV3.Sqr);
				Nrm[i] = ((num3 > 1E-12f) ? (sbV3 * (1f / num3)) : sbV);
			}
		}
	}

	internal float[] Spread(float[] v)
	{
		if (v == null)
		{
			return null;
		}
		float[] array = new float[N];
		Array.Copy(v, array, Math.Min(N0, v.Length));
		for (int i = N0; i < N; i++)
		{
			array[i] = 0.5f * (array[ParA[i - N0]] + array[ParB[i - N0]]);
		}
		return array;
	}

	internal bool[] Spread(bool[] v)
	{
		if (v == null)
		{
			return null;
		}
		bool[] array = new bool[N];
		Array.Copy(v, array, Math.Min(N0, v.Length));
		for (int i = N0; i < N; i++)
		{
			array[i] = array[ParA[i - N0]] && array[ParB[i - N0]];
		}
		return array;
	}

	internal static SbV3 Mid(SbV3 a, SbV3 b, SbV3 na, SbV3 nb)
	{
		SbV3 sbV = b - a;
		float num = sbV.x * na.x + sbV.y * na.y + sbV.z * na.z;
		float num2 = sbV.x * nb.x + sbV.y * nb.y + sbV.z * nb.z;
		return (a + b) * 0.5f + (nb * num2 - na * num) * 0.125f;
	}

	private static SbV3[] Normals(List<SbV3> P, int[] T)
	{
		int count = P.Count;
		SbV3[] array = new SbV3[count];
		for (int i = 0; i + 2 < T.Length; i += 3)
		{
			SbV3 sbV = P[T[i]];
			SbV3 sbV2 = P[T[i + 1]] - sbV;
			SbV3 sbV3 = P[T[i + 2]] - sbV;
			SbV3 sbV4 = new SbV3(sbV2.y * sbV3.z - sbV2.z * sbV3.y, sbV2.z * sbV3.x - sbV2.x * sbV3.z, sbV2.x * sbV3.y - sbV2.y * sbV3.x);
			array[T[i]] = array[T[i]] + sbV4;
			array[T[i + 1]] = array[T[i + 1]] + sbV4;
			array[T[i + 2]] = array[T[i + 2]] + sbV4;
		}
		for (int j = 0; j < count; j++)
		{
			float num = (float)Math.Sqrt(array[j].Sqr);
			if (num > 1E-20f)
			{
				array[j] *= 1f / num;
			}
		}
		return array;
	}

	private static long Key(int a, int b)
	{
		if (a >= b)
		{
			return ((long)b << 32) | (uint)a;
		}
		return ((long)a << 32) | (uint)b;
	}

	private static void Add(List<int> T, int a, int b, int c)
	{
		T.Add(a);
		T.Add(b);
		T.Add(c);
	}

	private static void Rot(ref int a, ref int b, ref int c)
	{
		int num = a;
		a = b;
		b = c;
		c = num;
	}
}
