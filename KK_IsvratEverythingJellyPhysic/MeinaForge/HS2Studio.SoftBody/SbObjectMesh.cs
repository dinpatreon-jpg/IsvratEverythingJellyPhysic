using System;
using System.Collections.Generic;

namespace HS2Studio.SoftBody;

internal sealed class SbObjectMesh
{
	private struct CellKey : IEquatable<CellKey>
	{
		internal long x;

		internal long y;

		internal long z;

		public bool Equals(CellKey o)
		{
			if (x == o.x && y == o.y)
			{
				return z == o.z;
			}
			return false;
		}

		public override int GetHashCode()
		{
			long num = (x * 73856093) ^ (y * 19349663) ^ (z * 83492791);
			return (int)(num ^ (num >> 32));
		}
	}

	private struct TurnKey : IEquatable<TurnKey>
	{
		private int a;

		private int b;

		private int c;

		internal static TurnKey Of(int x, int y, int z)
		{
			if (x > y)
			{
				int num = x;
				x = y;
				y = num;
			}
			if (y > z)
			{
				int num2 = y;
				y = z;
				z = num2;
			}
			if (x > y)
			{
				int num3 = x;
				x = y;
				y = num3;
			}
			TurnKey result = default(TurnKey);
			result.a = x;
			result.b = y;
			result.c = z;
			return result;
		}

		public bool Equals(TurnKey o)
		{
			if (a == o.a && b == o.b)
			{
				return c == o.c;
			}
			return false;
		}

		public override int GetHashCode()
		{
			return (a * 73856093) ^ (b * 19349663) ^ (c * 83492791);
		}
	}

	private struct TriKey
	{
		internal sealed class Comparer : IEqualityComparer<TriKey>
		{
			public bool Equals(TriKey x, TriKey y)
			{
				if (x.a0 == y.a0 && x.a1 == y.a1 && x.a2 == y.a2 && x.b0 == y.b0 && x.b1 == y.b1 && x.b2 == y.b2 && x.c0 == y.c0 && x.c1 == y.c1)
				{
					return x.c2 == y.c2;
				}
				return false;
			}

			public int GetHashCode(TriKey k)
			{
				long num = (((k.a0 * 73856093) ^ (k.a1 * 19349663) ^ (k.a2 * 83492791)) * 31 + ((k.b0 * 73856093) ^ (k.b1 * 19349663) ^ (k.b2 * 83492791))) * 31 + ((k.c0 * 73856093) ^ (k.c1 * 19349663) ^ (k.c2 * 83492791));
				return (int)(num ^ (num >> 32));
			}
		}

		private long a0;

		private long a1;

		private long a2;

		private long b0;

		private long b1;

		private long b2;

		private long c0;

		private long c1;

		private long c2;

		internal static readonly Comparer Cmp = new Comparer();

		internal static TriKey Of(SbV3 a, SbV3 b, SbV3 c, double q)
		{
			long a2 = Q(a.x, q);
			long a3 = Q(a.y, q);
			long a4 = Q(a.z, q);
			long b2 = Q(b.x, q);
			long b3 = Q(b.y, q);
			long b4 = Q(b.z, q);
			long b5 = Q(c.x, q);
			long b6 = Q(c.y, q);
			long b7 = Q(c.z, q);
			if (Less(b2, b3, b4, a2, a3, a4))
			{
				Sw(ref a2, ref b2);
				Sw(ref a3, ref b3);
				Sw(ref a4, ref b4);
			}
			if (Less(b5, b6, b7, b2, b3, b4))
			{
				Sw(ref b2, ref b5);
				Sw(ref b3, ref b6);
				Sw(ref b4, ref b7);
			}
			if (Less(b2, b3, b4, a2, a3, a4))
			{
				Sw(ref a2, ref b2);
				Sw(ref a3, ref b3);
				Sw(ref a4, ref b4);
			}
			TriKey result = default(TriKey);
			result.a0 = a2;
			result.a1 = a3;
			result.a2 = a4;
			result.b0 = b2;
			result.b1 = b3;
			result.b2 = b4;
			result.c0 = b5;
			result.c1 = b6;
			result.c2 = b7;
			return result;
		}

		private static long Q(float x, double q)
		{
			return (long)Math.Round((double)x / q);
		}

		private static bool Less(long x, long y, long z, long u, long v, long w)
		{
			if (x == u)
			{
				if (y == v)
				{
					return z < w;
				}
				return y < v;
			}
			return x < u;
		}

		private static void Sw(ref long a, ref long b)
		{
			long num = a;
			a = b;
			b = num;
		}
	}

	internal SbV3[] V;

	internal SbV3[] N;

	internal SbV3[] Off;

	internal int[] T;

	internal int TriCount;

	internal int VertCount;

	internal int Sheets;

	internal SbV3 Lo;

	internal SbV3 Hi;

	internal long Bytes;

	private float[] box;

	private int[] child;

	private int[] start;

	private int[] count;

	private int[] order;

	private int nodes;
    internal static float SheetCos = -0.98f;

	internal static float MergeMm = 1f;

	internal static float MergeDense = 0.5f;

	internal static float MergeKeepArea = 0.5f;

	internal int Merged;

	internal static SbObjectMesh Build(SbV3[] v, SbV3[] n, int[] tri, bool[] both, float merge = 0f)
	{
		int merged = 0;
		if (merge > 0f && MergeMm > 0f)
		{
			int num = v.Length;
			if (Merge(ref v, ref n, ref tri, ref both, merge))
			{
				merged = num;
			}
		}
		int num2 = v.Length;
		SbObjectMesh sbObjectMesh = new SbObjectMesh();
		sbObjectMesh.Merged = merged;
		List<int> list = new List<int>(tri.Length + ((both != null) ? tri.Length : 0));
		List<bool> list2 = new List<bool>(tri.Length / 3 + 8);
		for (int i = 0; i + 2 < tri.Length; i += 3)
		{
			int num3 = tri[i];
			int num4 = tri[i + 1];
			int num5 = tri[i + 2];
			if (num3 < 0 || num4 < 0 || num5 < 0 || num3 >= num2 || num4 >= num2 || num5 >= num2 || num3 == num4 || num4 == num5 || num3 == num5)
			{
				continue;
			}
			SbV3 sbV = SbV3.Cross(v[num4] - v[num3], v[num5] - v[num3]);
			if (sbV.Sqr > 1E-24f && !float.IsInfinity(sbV.Sqr))
			{
				bool flag = both != null && i / 3 < both.Length && both[i / 3];
				list.Add(num3);
				list.Add(num4);
				list.Add(num5);
				list2.Add(flag);
				if (flag)
				{
					list.Add(num3);
					list.Add(num5);
					list.Add(num4);
					list2.Add(item: true);
				}
			}
		}
		int num6 = list.Count / 3;
		SbV3 sbV2 = new SbV3(float.MaxValue, float.MaxValue, float.MaxValue);
		SbV3 sbV3 = new SbV3(float.MinValue, float.MinValue, float.MinValue);
		for (int j = 0; j < list.Count; j++)
		{
			SbV3 b = v[list[j]];
			sbV2 = Min(sbV2, b);
			sbV3 = Max(sbV3, b);
		}
		if (list.Count == 0)
		{
			sbV3 = default(SbV3);
			sbV2 = sbV3;
		}
		double num7 = Math.Sqrt((sbV3 - sbV2).Sqr) * 1E-06;
		if (!(num7 > 1E-09) || double.IsInfinity(num7))
		{
			num7 = 1E-09;
		}
		Dictionary<TriKey, int> dictionary = new Dictionary<TriKey, int>(num6, TriKey.Cmp);
		for (int k = 0; k < num6; k++)
		{
			if (list2[k])
			{
				continue;
			}
			TriKey key = TriKey.Of(v[list[3 * k]], v[list[3 * k + 1]], v[list[3 * k + 2]], num7);
			if (dictionary.TryGetValue(key, out var value))
			{
				if (value >= 0 && !list2[value])
				{
					SbV3 a = Face(v, list, k);
					SbV3 b2 = Face(v, list, value);
					float num8 = (float)Math.Sqrt(a.Sqr * b2.Sqr);
					if (num8 > 0f && SbV3.Dot(a, b2) / num8 < SheetCos)
					{
						list2[k] = true;
						list2[value] = true;
						dictionary[key] = -1;
					}
				}
			}
			else
			{
				dictionary[key] = k;
			}
		}
		SbV3[] array = new SbV3[num2];
		bool flag2 = n != null && n.Length == num2;
		if (flag2)
		{
			for (int l = 0; l < num2; l++)
			{
				float num9 = (float)Math.Sqrt(n[l].Sqr);
				array[l] = ((num9 > 1E-12f) ? (n[l] / num9) : default(SbV3));
			}
		}
		SbV3[] array2 = new SbV3[num2];
		for (int m = 0; m < num6; m++)
		{
			if (!list2[m])
			{
				SbV3 sbV4 = Face(v, list, m);
				for (int num10 = 0; num10 < 3; num10++)
				{
					array2[list[3 * m + num10]] = array2[list[3 * m + num10]] + sbV4;
				}
			}
		}
		for (int num11 = 0; num11 < num2; num11++)
		{
			if (!flag2 || !(array[num11].Sqr > 0.5f))
			{
				float num12 = (float)Math.Sqrt(array2[num11].Sqr);
				array[num11] = ((num12 > 1E-20f) ? (array2[num11] / num12) : new SbV3(0f, 1f, 0f));
			}
		}
		List<SbV3> list3 = new List<SbV3>(v);
		List<SbV3> list4 = new List<SbV3>(array);
		List<SbV3> list5 = new List<SbV3>(num2 + 16);
		for (int num13 = 0; num13 < num2; num13++)
		{
			list5.Add(default(SbV3));
		}
		Dictionary<int, SbV3> dictionary2 = new Dictionary<int, SbV3>();
		Dictionary<long, int> dictionary3 = new Dictionary<long, int>();
		int num14 = 0;
		for (int num15 = 0; num15 < num6; num15++)
		{
			if (!list2[num15])
			{
				continue;
			}
			num14++;
			SbV3 sbV5 = Face(v, list, num15);
			for (int num16 = 0; num16 < 3; num16++)
			{
				int num17 = list[3 * num15 + num16];
				if (!dictionary2.TryGetValue(num17, out var value2))
				{
					value2 = (dictionary2[num17] = sbV5);
				}
				long key2 = (long)num17 * 2L + ((!(SbV3.Dot(sbV5, value2) >= 0f)) ? 1 : 0);
				if (!dictionary3.TryGetValue(key2, out var value3))
				{
					value3 = (dictionary3[key2] = list3.Count);
					list3.Add(v[num17]);
					list4.Add(default(SbV3));
					list5.Add(default(SbV3));
				}
				list5[value3] += sbV5;
				list[3 * num15 + num16] = value3;
			}
		}
		for (int num19 = num2; num19 < list3.Count; num19++)
		{
			SbV3 sbV7 = list5[num19];
			float num20 = (float)Math.Sqrt(sbV7.Sqr);
			sbV7 = (list5[num19] = ((num20 > 1E-20f) ? (sbV7 / num20) : new SbV3(0f, 1f, 0f)));
			list4[num19] = sbV7;
		}
		sbObjectMesh.V = list3.ToArray();
		sbObjectMesh.N = list4.ToArray();
		sbObjectMesh.Off = list5.ToArray();
		sbObjectMesh.T = list.ToArray();
		sbObjectMesh.TriCount = num6;
		sbObjectMesh.VertCount = sbObjectMesh.V.Length;
		sbObjectMesh.Sheets = num14;
		sbObjectMesh.Lo = sbV2;
		sbObjectMesh.Hi = sbV3;
		sbObjectMesh.BuildTree();
		sbObjectMesh.Bytes = (long)sbObjectMesh.VertCount * 36L + (long)sbObjectMesh.T.Length * 4L + (long)sbObjectMesh.nodes * 40L + (long)num6 * 4L;
		return sbObjectMesh;
	}

	private static SbV3 Face(SbV3[] v, List<int> t, int k)
	{
		SbV3 sbV = v[t[3 * k]];
		return SbV3.Cross(v[t[3 * k + 1]] - sbV, v[t[3 * k + 2]] - sbV);
	}

	private static bool Merge(ref SbV3[] v, ref SbV3[] n, ref int[] tri, ref bool[] both, float cell)
	{
		int num = v.Length;
		if (num == 0 || tri.Length < 3 || !(cell > 0f))
		{
			return false;
		}
		bool[] array = new bool[num];
		int num2 = 0;
		for (int i = 0; i + 2 < tri.Length; i += 3)
		{
			for (int j = 0; j < 3; j++)
			{
				int num3 = tri[i + j];
				if (num3 >= 0 && num3 < num && !array[num3])
				{
					array[num3] = true;
					num2++;
				}
			}
		}
		if (num2 < 64)
		{
			return false;
		}
		double num4 = 1.0 / (double)cell;
		double inv = 1000000.0 * num4;
		HashSet<CellKey> hashSet = new HashSet<CellKey>();
		Dictionary<CellKey, int> dictionary = new Dictionary<CellKey, int>();
		int[] array2 = new int[num];
		for (int k = 0; k < num; k++)
		{
			if (!array[k])
			{
				array2[k] = -1;
				continue;
			}
			SbV3 p = v[k];
			if (float.IsNaN(p.Sqr) || float.IsInfinity(p.Sqr))
			{
				array2[k] = -1;
				continue;
			}
			hashSet.Add(Key(p, inv));
			CellKey key = Key(p, num4);
			if (!dictionary.TryGetValue(key, out var value))
			{
				value = (dictionary[key] = dictionary.Count);
			}
			array2[k] = value;
		}
		if ((float)dictionary.Count > MergeDense * (float)hashSet.Count)
		{
			return false;
		}
		int num6 = tri.Length / 3;
		bool[] array3 = new bool[num6];
		SbV3 sbV = new SbV3(float.MaxValue, float.MaxValue, float.MaxValue);
		SbV3 sbV2 = new SbV3(float.MinValue, float.MinValue, float.MinValue);
		for (int l = 0; l < num; l++)
		{
			if (array2[l] >= 0)
			{
				sbV = Min(sbV, v[l]);
				sbV2 = Max(sbV2, v[l]);
			}
		}
		double num7 = Math.Sqrt((sbV2 - sbV).Sqr) * 1E-06;
		if (!(num7 > 1E-09) || double.IsInfinity(num7))
		{
			num7 = 1E-09;
		}
		Dictionary<TriKey, int> dictionary2 = new Dictionary<TriKey, int>(num6, TriKey.Cmp);
		for (int m = 0; m < num6; m++)
		{
			int num8 = tri[3 * m];
			int num9 = tri[3 * m + 1];
			int num10 = tri[3 * m + 2];
			if (num8 < 0 || num9 < 0 || num10 < 0 || num8 >= num || num9 >= num || num10 >= num || array2[num8] < 0 || array2[num9] < 0 || array2[num10] < 0)
			{
				continue;
			}
			SbV3 a = SbV3.Cross(v[num9] - v[num8], v[num10] - v[num8]);
			if (!(a.Sqr > 1E-24f))
			{
				continue;
			}
			TriKey key2 = TriKey.Of(v[num8], v[num9], v[num10], num7);
			if (!dictionary2.TryGetValue(key2, out var value2))
			{
				dictionary2[key2] = m;
				continue;
			}
			SbV3 b = SbV3.Cross(v[tri[3 * value2 + 1]] - v[tri[3 * value2]], v[tri[3 * value2 + 2]] - v[tri[3 * value2]]);
			float num11 = (float)Math.Sqrt(a.Sqr * b.Sqr);
			if (num11 > 0f && SbV3.Dot(a, b) / num11 < SheetCos)
			{
				array3[m] = true;
				array3[value2] = true;
			}
		}
		int num12 = dictionary.Count;
		double[] array4 = new double[num12];
		double[] array5 = new double[num12];
		double[] array6 = new double[num12];
		int[] array7 = new int[num12];
		for (int num13 = 0; num13 < num; num13++)
		{
			int num14 = array2[num13];
			if (num14 >= 0)
			{
				array4[num14] += v[num13].x;
				array5[num14] += v[num13].y;
				array6[num14] += v[num13].z;
				array7[num14]++;
			}
		}
		SbV3[] array8 = new SbV3[num12];
		for (int num15 = 0; num15 < num12; num15++)
		{
			array8[num15] = new SbV3((float)(array4[num15] / (double)array7[num15]), (float)(array5[num15] / (double)array7[num15]), (float)(array6[num15] / (double)array7[num15]));
		}
		List<int> list = new List<int>(tri.Length / 2);
		List<bool> list2 = new List<bool>(tri.Length / 6);
		Dictionary<TurnKey, int> dictionary3 = new Dictionary<TurnKey, int>();
		double num16 = 0.0;
		double num17 = 0.0;
		for (int num18 = 0; num18 + 2 < tri.Length; num18 += 3)
		{
			int num19 = tri[num18];
			int num20 = tri[num18 + 1];
			int num21 = tri[num18 + 2];
			if (num19 < 0 || num20 < 0 || num21 < 0 || num19 >= num || num20 >= num || num21 >= num)
			{
				continue;
			}
			int num22 = array2[num19];
			int num23 = array2[num20];
			int num24 = array2[num21];
			if (num22 < 0 || num23 < 0 || num24 < 0)
			{
				continue;
			}
			num16 += Math.Sqrt(SbV3.Cross(v[num20] - v[num19], v[num21] - v[num19]).Sqr);
			if (num22 == num23 || num23 == num24 || num22 == num24)
			{
				continue;
			}
			bool flag = (both != null && num18 / 3 < both.Length && both[num18 / 3]) || array3[num18 / 3];
			num17 += Math.Sqrt(SbV3.Cross(array8[num23] - array8[num22], array8[num24] - array8[num22]).Sqr);
			TurnKey key3 = TurnKey.Of(num22, num23, num24);
			if (dictionary3.TryGetValue(key3, out var value3))
			{
				if (flag)
				{
					list2[value3] = true;
				}
			}
			else
			{
				dictionary3[key3] = list2.Count;
				list.Add(num22);
				list.Add(num23);
				list.Add(num24);
				list2.Add(flag);
			}
		}
		if (list.Count == 0 || num17 < (double)MergeKeepArea * num16)
		{
			return false;
		}
		v = array8;
		n = null;
		tri = list.ToArray();
		both = list2.ToArray();
		return true;
	}

	private static CellKey Key(SbV3 p, double inv)
	{
		CellKey result = default(CellKey);
		result.x = (long)Math.Floor((double)p.x * inv);
		result.y = (long)Math.Floor((double)p.y * inv);
		result.z = (long)Math.Floor((double)p.z * inv);
		return result;
	}

	internal static bool[] SecondOfPairs(SbV3[] v, int[] tri, int[] bi, float[] bw)
	{
		int num = tri.Length / 3;
		bool[] array = new bool[num];
		List<int> t = new List<int>(tri);
		SbV3 sbV = new SbV3(float.MaxValue, float.MaxValue, float.MaxValue);
		SbV3 sbV2 = new SbV3(float.MinValue, float.MinValue, float.MinValue);
		for (int i = 0; i < tri.Length; i++)
		{
			SbV3 b = v[tri[i]];
			sbV = Min(sbV, b);
			sbV2 = Max(sbV2, b);
		}
		double num2 = Math.Sqrt((sbV2 - sbV).Sqr) * 1E-06;
		if (!(num2 > 1E-09) || double.IsInfinity(num2))
		{
			num2 = 1E-09;
		}
		Dictionary<TriKey, List<int>> dictionary = new Dictionary<TriKey, List<int>>(num, TriKey.Cmp);
		for (int j = 0; j < num; j++)
		{
			TriKey key = TriKey.Of(v[tri[3 * j]], v[tri[3 * j + 1]], v[tri[3 * j + 2]], num2);
			if (!dictionary.TryGetValue(key, out var value))
			{
				value = (dictionary[key] = new List<int>(2));
				value.Add(j);
				continue;
			}
			SbV3 a = Face(v, t, j);
			int num3 = -1;
			for (int k = 0; k < value.Count; k++)
			{
				if (num3 >= 0)
				{
					break;
				}
				int num4 = value[k];
				SbV3 b2 = Face(v, t, num4);
				float num5 = (float)Math.Sqrt(a.Sqr * b2.Sqr);
				if (num5 > 0f && SbV3.Dot(a, b2) / num5 < SheetCos && SameSkin(v, tri, bi, bw, j, num4))
				{
					num3 = k;
				}
			}
			if (num3 >= 0)
			{
				array[j] = true;
				value.RemoveAt(num3);
			}
			else
			{
				value.Add(j);
			}
		}
		return array;
	}

	private static bool SameSkin(SbV3[] v, int[] tri, int[] bi, float[] bw, int t, int o)
	{
		if (bi == null || bw == null)
		{
			return true;
		}
		for (int i = 0; i < 3; i++)
		{
			int num = tri[3 * t + i];
			bool flag = false;
			for (int j = 0; j < 3; j++)
			{
				if (flag)
				{
					break;
				}
				int num2 = tri[3 * o + j];
				if ((v[num] - v[num2]).Sqr <= 1E-12f * Math.Max(1f, v[num].Sqr) && SameWeights(bi, bw, num, num2))
				{
					flag = true;
				}
			}
			if (!flag)
			{
				return false;
			}
		}
		return true;
	}

	private static bool SameWeights(int[] bi, float[] bw, int a, int b)
	{
		for (int i = 0; i < 2; i++)
		{
			int num = ((i == 0) ? a : b);
			int v = ((i == 0) ? b : a);
			for (int j = 0; j < 4; j++)
			{
				if (!(bw[4 * num + j] <= 0f))
				{
					int bone = bi[4 * num + j];
					if (Total(bi, bw, num, bone) != Total(bi, bw, v, bone))
					{
						return false;
					}
				}
			}
		}
		return true;
	}

	private static float Total(int[] bi, float[] bw, int v, int bone)
	{
		float num = 0f;
		for (int i = 0; i < 4; i++)
		{
			if (bi[4 * v + i] == bone && bw[4 * v + i] > 0f)
			{
				num += bw[4 * v + i];
			}
		}
		return num;
	}

	private static SbV3 Min(SbV3 a, SbV3 b)
	{
		return new SbV3(Math.Min(a.x, b.x), Math.Min(a.y, b.y), Math.Min(a.z, b.z));
	}

	private static SbV3 Max(SbV3 a, SbV3 b)
	{
		return new SbV3(Math.Max(a.x, b.x), Math.Max(a.y, b.y), Math.Max(a.z, b.z));
	}

	private void BuildTree()
	{
		int triCount = TriCount;
		order = new int[triCount];
		for (int i = 0; i < triCount; i++)
		{
			order[i] = i;
		}
		float[] array = new float[6 * triCount];
		float[] array2 = new float[3 * triCount];
		for (int j = 0; j < triCount; j++)
		{
			SbV3 sbV = V[T[3 * j]];
			SbV3 sbV2 = V[T[3 * j + 1]];
			SbV3 sbV3 = V[T[3 * j + 2]];
			int num = 6 * j;
			array[num] = Math.Min(sbV.x, Math.Min(sbV2.x, sbV3.x));
			array[num + 1] = Math.Min(sbV.y, Math.Min(sbV2.y, sbV3.y));
			array[num + 2] = Math.Min(sbV.z, Math.Min(sbV2.z, sbV3.z));
			array[num + 3] = Math.Max(sbV.x, Math.Max(sbV2.x, sbV3.x));
			array[num + 4] = Math.Max(sbV.y, Math.Max(sbV2.y, sbV3.y));
			array[num + 5] = Math.Max(sbV.z, Math.Max(sbV2.z, sbV3.z));
			array2[3 * j] = (array[num] + array[num + 3]) * 0.5f;
			array2[3 * j + 1] = (array[num + 1] + array[num + 4]) * 0.5f;
			array2[3 * j + 2] = (array[num + 2] + array[num + 5]) * 0.5f;
		}
		int num2 = Math.Max(1, 2 * (triCount / 8 + 1));
		box = new float[6 * num2];
		child = new int[num2];
		start = new int[num2];
		count = new int[num2];
		nodes = 1;
		Stack<int> stack = new Stack<int>();
		stack.Push(0);
		start[0] = 0;
		count[0] = triCount;
		while (stack.Count > 0)
		{
			int num3 = stack.Pop();
			int num4 = start[num3];
			int num5 = count[num3];
			float num6 = float.MaxValue;
			float num7 = float.MaxValue;
			float num8 = float.MaxValue;
			float num9 = float.MinValue;
			float num10 = float.MinValue;
			float num11 = float.MinValue;
			float num12 = float.MaxValue;
			float num13 = float.MaxValue;
			float num14 = float.MaxValue;
			float num15 = float.MinValue;
			float num16 = float.MinValue;
			float num17 = float.MinValue;
			for (int k = num4; k < num4 + num5; k++)
			{
				int num18 = order[k];
				int num19 = 6 * num18;
				if (array[num19] < num6)
				{
					num6 = array[num19];
				}
				if (array[num19 + 1] < num7)
				{
					num7 = array[num19 + 1];
				}
				if (array[num19 + 2] < num8)
				{
					num8 = array[num19 + 2];
				}
				if (array[num19 + 3] > num9)
				{
					num9 = array[num19 + 3];
				}
				if (array[num19 + 4] > num10)
				{
					num10 = array[num19 + 4];
				}
				if (array[num19 + 5] > num11)
				{
					num11 = array[num19 + 5];
				}
				float num20 = array2[3 * num18];
				float num21 = array2[3 * num18 + 1];
				float num22 = array2[3 * num18 + 2];
				if (num20 < num12)
				{
					num12 = num20;
				}
				if (num20 > num15)
				{
					num15 = num20;
				}
				if (num21 < num13)
				{
					num13 = num21;
				}
				if (num21 > num16)
				{
					num16 = num21;
				}
				if (num22 < num14)
				{
					num14 = num22;
				}
				if (num22 > num17)
				{
					num17 = num22;
				}
			}
			int num23 = 6 * num3;
			box[num23] = num6;
			box[num23 + 1] = num7;
			box[num23 + 2] = num8;
			box[num23 + 3] = num9;
			box[num23 + 4] = num10;
			box[num23 + 5] = num11;
			float num24 = num15 - num12;
			float num25 = num16 - num13;
			float num26 = num17 - num14;
			if (num5 <= 8 || !(Math.Max(num24, Math.Max(num25, num26)) > 0f))
			{
				child[num3] = -1;
				continue;
			}
			int axis = ((!(num24 >= num25) || !(num24 >= num26)) ? ((num25 >= num26) ? 1 : 2) : 0);
			int num27 = num4 + num5 / 2;
			Select(array2, axis, num4, num4 + num5 - 1, num27);
			if (nodes + 2 > child.Length)
			{
				int num28 = child.Length * 2;
				Array.Resize(ref box, 6 * num28);
				Array.Resize(ref child, num28);
				Array.Resize(ref start, num28);
				Array.Resize(ref count, num28);
			}
			int num29 = nodes;
			int num30 = nodes + 1;
			nodes += 2;
			child[num3] = num29;
			start[num29] = num4;
			count[num29] = num27 - num4;
			start[num30] = num27;
			count[num30] = num4 + num5 - num27;
			stack.Push(num29);
			stack.Push(num30);
		}
	}

	private void Select(float[] cen, int axis, int lo, int hi, int k)
	{
		while (hi > lo)
		{
			float num = cen[3 * order[lo + hi >> 1] + axis];
			int i = lo;
			int num2 = hi;
			while (i <= num2)
			{
				for (; cen[3 * order[i] + axis] < num; i++)
				{
				}
				while (cen[3 * order[num2] + axis] > num)
				{
					num2--;
				}
				if (i <= num2)
				{
					int num3 = order[i];
					order[i] = order[num2];
					order[num2] = num3;
					i++;
					num2--;
				}
			}
			if (k <= num2)
			{
				hi = num2;
				continue;
			}
			if (k >= i)
			{
				lo = i;
				continue;
			}
			break;
		}
	}

	internal int Query(SbV3 lo, SbV3 hi, ref int[] tris, int[] stack)
	{
		int num = 0;
		if (TriCount == 0)
		{
			return 0;
		}
		int num2 = 0;
		stack[num2++] = 0;
		while (num2 > 0)
		{
			int num3 = stack[--num2];
			int num4 = 6 * num3;
			if (box[num4] > hi.x || box[num4 + 3] < lo.x || box[num4 + 1] > hi.y || box[num4 + 4] < lo.y || box[num4 + 2] > hi.z || box[num4 + 5] < lo.z)
			{
				continue;
			}
			int num5 = child[num3];
			if (num5 >= 0)
			{
				if (num2 + 2 <= stack.Length)
				{
					stack[num2++] = num5;
					stack[num2++] = num5 + 1;
				}
				continue;
			}
			int num6 = start[num3];
			int num7 = num6 + count[num3];
			if (tris.Length < num + (num7 - num6))
			{
				Array.Resize(ref tris, Math.Max(2 * tris.Length, num + (num7 - num6) + 64));
			}
			for (int i = num6; i < num7; i++)
			{
				tris[num++] = order[i];
			}
		}
		return num;
	}
}
