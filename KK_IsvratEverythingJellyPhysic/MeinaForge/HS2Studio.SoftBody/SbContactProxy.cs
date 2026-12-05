using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace HS2Studio.SoftBody;

internal sealed class SbContactProxy
{
	private sealed class EdgeHeap
	{
		private float[] k;

		private int[] a;

		private int[] b;

		internal int Count;

		internal EdgeHeap(int cap)
		{
			k = new float[cap];
			a = new int[cap];
			b = new int[cap];
		}

		internal void Push(float key, int x, int y)
		{
			if (Count == k.Length)
			{
				Array.Resize(ref k, Count * 2);
				Array.Resize(ref a, Count * 2);
				Array.Resize(ref b, Count * 2);
			}
			int num = Count++;
			while (num > 0)
			{
				int num2 = num - 1 >> 1;
				if (k[num2] <= key)
				{
					break;
				}
				k[num] = k[num2];
				a[num] = a[num2];
				b[num] = b[num2];
				num = num2;
			}
			k[num] = key;
			a[num] = x;
			b[num] = y;
		}

		internal void Pop(out float key, out int x, out int y)
		{
			key = k[0];
			x = a[0];
			y = b[0];
			int num = --Count;
			if (num == 0)
			{
				return;
			}
			float num2 = k[num];
			int num3 = a[num];
			int num4 = b[num];
			int num5 = 0;
			while (true)
			{
				int num6 = 2 * num5 + 1;
				if (num6 >= num)
				{
					break;
				}
				if (num6 + 1 < num && k[num6 + 1] < k[num6])
				{
					num6++;
				}
				if (k[num6] >= num2)
				{
					break;
				}
				k[num5] = k[num6];
				a[num5] = a[num6];
				b[num5] = b[num6];
				num5 = num6;
			}
			k[num5] = num2;
			a[num5] = num3;
			b[num5] = num4;
		}
	}

	internal static bool On = true;

	internal static int Above = 1800;

	internal static int Target = 900;

	internal int Full;

	internal int N;

	internal SbContactSkin Skin;

	internal int[] Rep;

	internal int[] CoarseOf;

	internal int[] Home;

	internal int[] EmbI;

	internal float[] EmbW;

	internal bool[] Held;

	internal double BuildMs;

	internal float MaxOffMm;

	internal float MeanOffMm;

	internal string Note;

	internal SbV3[] ShownD = new SbV3[0];

	private SbRefine fineRf;

	private float fineEdge = -1f;

	private int fineLevels = -1;

	internal int[] FineI;

	internal float[] FineW;

	internal float FineMaxOffMm;

	internal int FineLevelsBuilt;

	private SbV3[] fullPos;

	internal static bool Dense(SbContactSkin s)
	{
		if (On && s != null)
		{
			return s.Count > Above;
		}
		return false;
	}

	internal void Gather(SbV3[] fS, SbV3[] fN, bool[] fHave, SbV3[] S, SbV3[] Nr, bool[] have)
	{
		for (int i = 0; i < N; i++)
		{
			int num = Rep[i];
			S[i] = fS[num];
			Nr[i] = fN[num];
			have[i] = fHave[num];
		}
	}

	internal SbV3 Shown(int w, SbV3[] D, SbV3[] push, bool[] on, bool fine)
	{
		int num = 3 * w;
		SbV3 result = D[EmbI[num]] * EmbW[num] + D[EmbI[num + 1]] * EmbW[num + 1] + D[EmbI[num + 2]] * EmbW[num + 2];
		int[] array = (fine ? FineI : EmbI);
		float[] array2 = (fine ? FineW : EmbW);
		if (array == null || push == null || on == null)
		{
			return result;
		}
		for (int i = 0; i < 3; i++)
		{
			int num2 = array[num + i];
			if (num2 >= 0 && num2 < on.Length && num2 < push.Length && on[num2])
			{
				result += push[num2] * array2[num + i];
			}
		}
		return result;
	}

	internal void Show(bool[] fHave, SbV3[] D, SbV3[] push, bool[] on, bool fine)
	{
		if (ShownD.Length != Full)
		{
			ShownD = new SbV3[Full];
		}
		for (int i = 0; i < Full; i++)
		{
			ShownD[i] = (((fHave != null && i < fHave.Length && !fHave[i]) || (Held != null && Held[i])) ? default(SbV3) : Shown(i, D, push, on, fine));
		}
	}

	internal int Nearest(int w)
	{
		if (w < 0 || w >= Full)
		{
			return -1;
		}
		int num = 3 * w;
		int num2 = ((EmbW[num + 1] > EmbW[num]) ? 1 : 0);
		if (EmbW[num + 2] > EmbW[num + num2])
		{
			num2 = 2;
		}
		return EmbI[num + num2];
	}

	internal SbRefine RefineFor(float edgeM, int levels)
	{
		if (fineEdge == edgeM && fineLevels == levels)
		{
			return fineRf;
		}
		float bindPerMeter = Skin.BindPerMeter;
		SbRefine sbRefine = null;
		fineEdge = edgeM;
		fineLevels = levels;
		fineRf = null;
		FineI = null;
		FineW = null;
		FineLevelsBuilt = 0;
		int num = 0;
		try
		{
			int num2 = levels;
			while (num2 >= 1 && sbRefine == null)
			{
				sbRefine = SbRefine.Build(Skin.Pos, N, Skin.Tri, edgeM * bindPerMeter, num2);
				if (sbRefine != null && num2 > 1 && sbRefine.N > Full * 13 / 10)
				{
					sbRefine = null;
				}
				if (sbRefine != null)
				{
					num = num2;
				}
				num2--;
			}
			if (sbRefine != null)
			{
				EmbedFine(sbRefine);
			}
		}
		catch (Exception)
		{
			sbRefine = null;
			FineI = null;
			FineW = null;
			num = 0;
		}
		fineRf = sbRefine;
		FineLevelsBuilt = ((sbRefine != null) ? num : 0);
		return sbRefine;
	}

	private void EmbedFine(SbRefine rf)
	{
		int n = rf.N;
		int[] array = new int[n];
		for (int i = 0; i < n; i++)
		{
			array[i] = ((i < rf.N0) ? i : array[rf.ParA[i - rf.N0]]);
		}
		int num = rf.Tri.Length / 3;
		List<int>[] array2 = new List<int>[N];
		for (int j = 0; j < N; j++)
		{
			array2[j] = new List<int>(8);
		}
		for (int k = 0; k < num; k++)
		{
			int num2 = array[rf.Tri[3 * k]];
			int num3 = array[rf.Tri[3 * k + 1]];
			int num4 = array[rf.Tri[3 * k + 2]];
			array2[num2].Add(k);
			if (num3 != num2)
			{
				array2[num3].Add(k);
			}
			if (num4 != num2 && num4 != num3)
			{
				array2[num4].Add(k);
			}
		}
		FineI = new int[3 * Full];
		FineW = new float[3 * Full];
		SbV3[] array3 = fullPos;
		double num5 = 0.0;
		HashSet<int> hashSet = new HashSet<int>();
		List<int> list = new List<int>(64);
		for (int l = 0; l < Full; l++)
		{
			int num6 = Home[l];
			hashSet.Clear();
			list.Clear();
			Collect(num6, array2, hashSet, list);
			for (int m = Skin.Start[num6]; m < Skin.Start[num6 + 1]; m++)
			{
				Collect(Skin.Nbr[m], array2, hashSet, list);
			}
			Place(array3[l], rf.Bind, rf.Tri, list, FineI, FineW, 3 * l, out var best);
			if (FineI[3 * l] < 0)
			{
				FineI[3 * l] = num6;
				FineI[3 * l + 1] = num6;
				FineI[3 * l + 2] = num6;
				FineW[3 * l] = 1f;
				FineW[3 * l + 1] = 0f;
				FineW[3 * l + 2] = 0f;
			}
			else if (best > num5)
			{
				num5 = best;
			}
		}
		FineMaxOffMm = (float)(Math.Sqrt(num5) * 1000.0 / (double)Skin.BindPerMeter);
	}

	private static void Collect(int c, List<int>[] by, HashSet<int> seen, List<int> cand)
	{
		List<int> list = by[c];
		for (int i = 0; i < list.Count; i++)
		{
			if (seen.Add(list[i]))
			{
				cand.Add(list[i]);
			}
		}
	}

	internal static SbContactProxy Build(SbContactSkin full, int target = -1)
	{
		Stopwatch stopwatch = Stopwatch.StartNew();
		int count = full.Count;
		SbV3[] pos = full.Pos;
		int[] tri = full.Tri;
		if (target <= 0)
		{
			target = Target;
		}
		bool[] array = new bool[count];
		for (int i = 0; i < count; i++)
		{
			array[i] = full.Border != null && i < full.Border.Length && full.Border[i] <= 1E-06f;
		}
		int num = tri.Length / 3;
		int[] array2 = (int[])tri.Clone();
		bool[] array3 = new bool[num];
		List<int>[] array4 = new List<int>[count];
		for (int j = 0; j < count; j++)
		{
			array4[j] = new List<int>(8);
		}
		double num2 = 0.0;
		for (int k = 0; k < num; k++)
		{
			int num3 = array2[3 * k];
			int num4 = array2[3 * k + 1];
			int num5 = array2[3 * k + 2];
			if (num3 != num4 && num4 != num5 && num3 != num5 && num3 >= 0 && num4 >= 0 && num5 >= 0 && num3 < count && num4 < count && num5 < count)
			{
				array3[k] = true;
				array4[num3].Add(k);
				array4[num4].Add(k);
				array4[num5].Add(k);
				num2 += Math.Sqrt(SbV3.Cross(pos[num4] - pos[num3], pos[num5] - pos[num3]).Sqr) * 0.5;
			}
		}
		Dictionary<long, int> dictionary = new Dictionary<long, int>();
		for (int l = 0; l < num; l++)
		{
			if (array3[l])
			{
				for (int m = 0; m < 3; m++)
				{
					long key = EKey(array2[3 * l + m], array2[3 * l + (m + 1) % 3]);
					dictionary.TryGetValue(key, out var value);
					dictionary[key] = value + 1;
				}
			}
		}
		bool[] array5 = (bool[])array.Clone();
		foreach (KeyValuePair<long, int> item in dictionary)
		{
			if (item.Value == 1)
			{
				array5[(int)(item.Key >> 32)] = true;
				array5[(int)(item.Key & 0xFFFFFFFFu)] = true;
			}
		}
		double num6 = Math.Sqrt(2.0 * num2 / (Math.Sqrt(3.0) * (double)Math.Max(1, target)));
		float lmax = (float)(1.75 * num6 * 1.75 * num6);
		EdgeHeap edgeHeap = new EdgeHeap(dictionary.Count + 16);
		foreach (KeyValuePair<long, int> item2 in dictionary)
		{
			int num7 = (int)(item2.Key >> 32);
			int num8 = (int)(item2.Key & 0xFFFFFFFFu);
			edgeHeap.Push((pos[num7] - pos[num8]).Sqr, num7, num8);
		}
		bool[] array6 = new bool[count];
		int[] array7 = new int[count];
		for (int n = 0; n < count; n++)
		{
			array7[n] = -1;
		}
		int num9 = count;
		HashSet<int> nu = new HashSet<int>();
		HashSet<int> nv = new HashSet<int>();
		List<int> opp = new List<int>(2);
		while (num9 > target && edgeHeap.Count > 0)
		{
			edgeHeap.Pop(out var _, out var x, out var y);
			if (array6[x] || array6[y])
			{
				continue;
			}
			int num10 = x;
			int num11 = y;
			if (array5[x] && !array5[y])
			{
				num10 = y;
				num11 = x;
			}
			else if (array5[x] == array5[y] && Alive(array4[x], array3) > Alive(array4[y], array3))
			{
				num10 = y;
				num11 = x;
			}
			if (!Collapse(num10, num11, pos, array2, array3, array4, array5, array6, array7, lmax, nu, nv, opp) && !Collapse(num11, num10, pos, array2, array3, array4, array5, array6, array7, lmax, nu, nv, opp))
			{
				continue;
			}
			num9--;
			int num12 = (array6[num10] ? num11 : num10);
			foreach (int item3 in array4[num12])
			{
				if (!array3[item3])
				{
					continue;
				}
				for (int num13 = 0; num13 < 3; num13++)
				{
					int num14 = array2[3 * item3 + num13];
					if (num14 != num12)
					{
						edgeHeap.Push((pos[num12] - pos[num14]).Sqr, Math.Min(num12, num14), Math.Max(num12, num14));
					}
				}
			}
		}
		SbContactProxy sbContactProxy = new SbContactProxy
		{
			Full = count,
			fullPos = pos,
			CoarseOf = new int[count],
			Home = new int[count],
			Held = array
		};
		List<int> list = new List<int>(num9);
		for (int num15 = 0; num15 < count; num15++)
		{
			sbContactProxy.CoarseOf[num15] = (array6[num15] ? (-1) : list.Count);
			if (!array6[num15])
			{
				list.Add(num15);
			}
		}
		sbContactProxy.Rep = list.ToArray();
		int num16 = (sbContactProxy.N = list.Count);
		for (int num17 = 0; num17 < count; num17++)
		{
			int num18 = num17;
			while (array6[num18])
			{
				num18 = array7[num18];
			}
			sbContactProxy.Home[num17] = sbContactProxy.CoarseOf[num18];
		}
		List<int> list2 = new List<int>();
		SbV3[] array8 = new SbV3[num16];
		float[] array9 = new float[num16];
		SbV3[] array10 = new SbV3[num16];
		bool[] array11 = new bool[num16];
		for (int num19 = 0; num19 < num16; num19++)
		{
			array8[num19] = pos[list[num19]];
			array11[num19] = array[list[num19]];
		}
		for (int num20 = 0; num20 < num; num20++)
		{
			if (array3[num20])
			{
				int num21 = sbContactProxy.CoarseOf[array2[3 * num20]];
				int num22 = sbContactProxy.CoarseOf[array2[3 * num20 + 1]];
				int num23 = sbContactProxy.CoarseOf[array2[3 * num20 + 2]];
				if (num21 >= 0 && num22 >= 0 && num23 >= 0 && num21 != num22 && num22 != num23 && num21 != num23)
				{
					list2.Add(num21);
					list2.Add(num22);
					list2.Add(num23);
					SbV3 sbV = SbV3.Cross(array8[num22] - array8[num21], array8[num23] - array8[num21]);
					float num24 = (float)Math.Sqrt(sbV.Sqr) / 6f;
					array9[num21] += num24;
					array9[num22] += num24;
					array9[num23] += num24;
					array10[num21] += sbV;
					array10[num22] += sbV;
					array10[num23] += sbV;
				}
			}
		}
		for (int num25 = 0; num25 < num16; num25++)
		{
			float num26 = (float)Math.Sqrt(array10[num25].Sqr);
			array10[num25] = ((num26 > 1E-20f) ? (array10[num25] * (1f / num26)) : new SbV3(0f, 1f, 0f));
		}
		List<int>[] array12 = new List<int>[num16];
		for (int num27 = 0; num27 < num16; num27++)
		{
			array12[num27] = new List<int>(8);
		}
		for (int num28 = 0; num28 + 2 < list2.Count; num28 += 3)
		{
			for (int num29 = 0; num29 < 3; num29++)
			{
				int num30 = list2[num28 + num29];
				int num31 = list2[num28 + (num29 + 1) % 3];
				if (!array12[num30].Contains(num31))
				{
					array12[num30].Add(num31);
					array12[num31].Add(num30);
				}
			}
		}
		int[] array13 = new int[num16 + 1];
		List<int> list3 = new List<int>();
		for (int num32 = 0; num32 < num16; num32++)
		{
			array13[num32] = list3.Count;
			list3.AddRange(array12[num32]);
		}
		array13[num16] = list3.Count;
		SbContactSkin sbContactSkin = SbContactSkin.Build(num16, array13, list3.ToArray(), array8, array9, array11, full.BindPerMeter, array10, new SbV3(0f, 1f, 0f));
		sbContactSkin.Pos = array8;
		sbContactSkin.Tri = list2.ToArray();
		sbContactProxy.Skin = sbContactSkin;
		List<int>[] array14 = new List<int>[num16];
		for (int num33 = 0; num33 < num16; num33++)
		{
			array14[num33] = new List<int>(8);
		}
		for (int num34 = 0; num34 + 2 < list2.Count; num34 += 3)
		{
			array14[list2[num34]].Add(num34 / 3);
			array14[list2[num34 + 1]].Add(num34 / 3);
			array14[list2[num34 + 2]].Add(num34 / 3);
		}
		sbContactProxy.EmbI = new int[3 * count];
		sbContactProxy.EmbW = new float[3 * count];
		HashSet<int> hashSet = new HashSet<int>();
		List<int> list4 = new List<int>(64);
		double num35 = 0.0;
		double num36 = 0.0;
		int num37 = 0;
		for (int num38 = 0; num38 < count; num38++)
		{
			int num39 = 3 * num38;
			int num40 = sbContactProxy.Home[num38];
			if (sbContactProxy.CoarseOf[num38] >= 0 || num40 < 0)
			{
				int num41 = ((sbContactProxy.CoarseOf[num38] >= 0) ? sbContactProxy.CoarseOf[num38] : 0);
				sbContactProxy.EmbI[num39] = (sbContactProxy.EmbI[num39 + 1] = (sbContactProxy.EmbI[num39 + 2] = num41));
				sbContactProxy.EmbW[num39] = 1f;
				continue;
			}
			hashSet.Clear();
			list4.Clear();
			Collect(num40, array14, hashSet, list4);
			for (int num42 = array13[num40]; num42 < array13[num40 + 1]; num42++)
			{
				Collect(list3[num42], array14, hashSet, list4);
			}
			Place(pos[num38], array8, sbContactSkin.Tri, list4, sbContactProxy.EmbI, sbContactProxy.EmbW, num39, out var best);
			if (sbContactProxy.EmbI[num39] < 0)
			{
				sbContactProxy.EmbI[num39] = (sbContactProxy.EmbI[num39 + 1] = (sbContactProxy.EmbI[num39 + 2] = num40));
				sbContactProxy.EmbW[num39] = 1f;
				sbContactProxy.EmbW[num39 + 1] = (sbContactProxy.EmbW[num39 + 2] = 0f);
				continue;
			}
			if (best > num35)
			{
				num35 = best;
			}
			num36 += Math.Sqrt(best);
			num37++;
		}
		double num43 = 1000.0 / (double)full.BindPerMeter;
		sbContactProxy.MaxOffMm = (float)(Math.Sqrt(num35) * num43);
		sbContactProxy.MeanOffMm = (float)((num37 > 0) ? (num36 / (double)num37 * num43) : 0.0);
		sbContactProxy.BuildMs = stopwatch.Elapsed.TotalMilliseconds;
		sbContactProxy.Note = "dense skin " + count + " points: the soft model on a stand-in of " + num16 + " (" + sbContactProxy.BuildMs.ToString("F0") + " ms, the skin off its triangles " + sbContactProxy.MeanOffMm.ToString("F2") + " mm mean, " + sbContactProxy.MaxOffMm.ToString("F2") + " max)";
		return sbContactProxy;
	}

	private static int Alive(List<int> fs, bool[] fAlive)
	{
		int num = 0;
		for (int i = 0; i < fs.Count; i++)
		{
			if (fAlive[fs[i]])
			{
				num++;
			}
		}
		return num;
	}

	private static long EKey(int a, int b)
	{
		int num = Math.Min(a, b);
		int num2 = Math.Max(a, b);
		return ((long)num << 32) | (uint)num2;
	}

	private static bool Collapse(int u, int v, SbV3[] P, int[] F, bool[] fAlive, List<int>[] vf, bool[] held, bool[] dead, int[] into, float lmax2, HashSet<int> nu, HashSet<int> nv, List<int> opp)
	{
		opp.Clear();
		int num = 0;
		foreach (int item in vf[u])
		{
			if (fAlive[item])
			{
				int num2 = F[3 * item];
				int num3 = F[3 * item + 1];
				int num4 = F[3 * item + 2];
				if (num2 == v || num3 == v || num4 == v)
				{
					num++;
					opp.Add((num2 != u && num2 != v) ? num2 : ((num3 != u && num3 != v) ? num3 : num4));
				}
			}
		}
		if (num == 0 || num > 2)
		{
			return false;
		}
		if (held[u])
		{
			if (!held[v] || num != 1)
			{
				return false;
			}
		}
		else if (num != 2)
		{
			return false;
		}
		nu.Clear();
		nv.Clear();
		foreach (int item2 in vf[u])
		{
			if (!fAlive[item2])
			{
				continue;
			}
			for (int i = 0; i < 3; i++)
			{
				int num5 = F[3 * item2 + i];
				if (num5 != u)
				{
					nu.Add(num5);
				}
			}
		}
		foreach (int item3 in vf[v])
		{
			if (!fAlive[item3])
			{
				continue;
			}
			for (int j = 0; j < 3; j++)
			{
				int num6 = F[3 * item3 + j];
				if (num6 != v)
				{
					nv.Add(num6);
				}
			}
		}
		int num7 = 0;
		foreach (int item4 in nu)
		{
			if (item4 != v && nv.Contains(item4))
			{
				num7++;
				if (!opp.Contains(item4))
				{
					return false;
				}
			}
		}
		if (num7 != opp.Count)
		{
			return false;
		}
		SbV3 sbV = P[v];
		foreach (int item5 in vf[u])
		{
			if (!fAlive[item5])
			{
				continue;
			}
			int num8 = F[3 * item5];
			int num9 = F[3 * item5 + 1];
			int num10 = F[3 * item5 + 2];
			if (num8 == v || num9 == v || num10 == v)
			{
				continue;
			}
			int num11 = ((num8 == u) ? num9 : num8);
			int num12 = ((num8 == u) ? num10 : ((num9 == u) ? num10 : num9));
			foreach (int item6 in vf[v])
			{
				if (fAlive[item6])
				{
					int num13 = F[3 * item6];
					int num14 = F[3 * item6 + 1];
					int num15 = F[3 * item6 + 2];
					if ((num13 == num11 || num14 == num11 || num15 == num11) && (num13 == num12 || num14 == num12 || num15 == num12))
					{
						return false;
					}
				}
			}
			SbV3 sbV2 = P[num8];
			SbV3 sbV3 = P[num9];
			SbV3 sbV4 = P[num10];
			SbV3 a = SbV3.Cross(sbV3 - sbV2, sbV4 - sbV2);
			if (num8 == u)
			{
				sbV2 = sbV;
			}
			else if (num9 == u)
			{
				sbV3 = sbV;
			}
			else
			{
				sbV4 = sbV;
			}
			SbV3 b = SbV3.Cross(sbV3 - sbV2, sbV4 - sbV2);
			float num16 = (float)Math.Sqrt(a.Sqr);
			float num17 = (float)Math.Sqrt(b.Sqr);
			if (!(num17 > 0f) || SbV3.Dot(a, b) <= 0.25f * num16 * num17)
			{
				return false;
			}
			float sqr = (sbV3 - sbV2).Sqr;
			float sqr2 = (sbV4 - sbV3).Sqr;
			float sqr3 = (sbV2 - sbV4).Sqr;
			float num18 = 3.4641f * num17 / Math.Max(1E-30f, sqr + sqr2 + sqr3);
			if (num18 < 0.15f)
			{
				SbV3 sbV5 = P[num8];
				SbV3 sbV6 = P[num9];
				SbV3 sbV7 = P[num10];
				float num19 = 3.4641f * num16 / Math.Max(1E-30f, (sbV6 - sbV5).Sqr + (sbV7 - sbV6).Sqr + (sbV5 - sbV7).Sqr);
				if (num18 < num19)
				{
					return false;
				}
			}
			if (sqr > lmax2 || sqr2 > lmax2 || sqr3 > lmax2)
			{
				int num20 = ((num8 == u) ? num9 : num8);
				int num21 = ((num8 == u) ? num10 : ((num9 == u) ? num10 : num9));
				if ((sbV - P[num20]).Sqr > lmax2 || (sbV - P[num21]).Sqr > lmax2)
				{
					return false;
				}
			}
		}
		foreach (int item7 in vf[u])
		{
			if (!fAlive[item7])
			{
				continue;
			}
			int num22 = F[3 * item7];
			int num23 = F[3 * item7 + 1];
			int num24 = F[3 * item7 + 2];
			if (num22 == v || num23 == v || num24 == v)
			{
				fAlive[item7] = false;
				continue;
			}
			for (int k = 0; k < 3; k++)
			{
				if (F[3 * item7 + k] == u)
				{
					F[3 * item7 + k] = v;
				}
			}
			vf[v].Add(item7);
		}
		vf[u].Clear();
		dead[u] = true;
		into[u] = v;
		vf[v].RemoveAll((int f) => !fAlive[f]);
		return true;
	}

	private static void Place(SbV3 p, SbV3[] pos, int[] tri, List<int> cand, int[] I, float[] W, int o, out double best)
	{
		best = double.MaxValue;
		I[o] = -1;
		for (int i = 0; i < cand.Count; i++)
		{
			int num = cand[i];
			int num2 = tri[3 * num];
			int num3 = tri[3 * num + 1];
			int num4 = tri[3 * num + 2];
			double u;
			double v;
			double w;
			double num5 = Closest(p, pos[num2], pos[num3], pos[num4], out u, out v, out w);
			if (num5 < best)
			{
				best = num5;
				I[o] = num2;
				I[o + 1] = num3;
				I[o + 2] = num4;
				W[o] = (float)u;
				W[o + 1] = (float)v;
				W[o + 2] = (float)w;
			}
		}
	}

	private static double Closest(SbV3 p, SbV3 a, SbV3 b, SbV3 c, out double u, out double v, out double w)
	{
		double num = b.x - a.x;
		double num2 = b.y - a.y;
		double num3 = b.z - a.z;
		double num4 = c.x - a.x;
		double num5 = c.y - a.y;
		double num6 = c.z - a.z;
		double num7 = p.x - a.x;
		double num8 = p.y - a.y;
		double num9 = p.z - a.z;
		double num10 = num * num7 + num2 * num8 + num3 * num9;
		double num11 = num4 * num7 + num5 * num8 + num6 * num9;
		if (num10 <= 0.0 && num11 <= 0.0)
		{
			u = 1.0;
			v = 0.0;
			w = 0.0;
			return D2(p, a);
		}
		double num12 = p.x - b.x;
		double num13 = p.y - b.y;
		double num14 = p.z - b.z;
		double num15 = num * num12 + num2 * num13 + num3 * num14;
		double num16 = num4 * num12 + num5 * num13 + num6 * num14;
		if (num15 >= 0.0 && num16 <= num15)
		{
			u = 0.0;
			v = 1.0;
			w = 0.0;
			return D2(p, b);
		}
		double num17 = num10 * num16 - num15 * num11;
		if (num17 <= 0.0 && num10 >= 0.0 && num15 <= 0.0)
		{
			double num18 = num10 / (num10 - num15);
			u = 1.0 - num18;
			v = num18;
			w = 0.0;
			return D2(p, a, b, u, v, 0.0, c);
		}
		double num19 = p.x - c.x;
		double num20 = p.y - c.y;
		double num21 = p.z - c.z;
		double num22 = num * num19 + num2 * num20 + num3 * num21;
		double num23 = num4 * num19 + num5 * num20 + num6 * num21;
		if (num23 >= 0.0 && num22 <= num23)
		{
			u = 0.0;
			v = 0.0;
			w = 1.0;
			return D2(p, c);
		}
		double num24 = num22 * num11 - num10 * num23;
		if (num24 <= 0.0 && num11 >= 0.0 && num23 <= 0.0)
		{
			double num25 = num11 / (num11 - num23);
			u = 1.0 - num25;
			v = 0.0;
			w = num25;
			return D2(p, a, b, u, 0.0, w, c);
		}
		double num26 = num15 * num23 - num22 * num16;
		if (num26 <= 0.0 && num16 - num15 >= 0.0 && num22 - num23 >= 0.0)
		{
			double num27 = (num16 - num15) / (num16 - num15 + (num22 - num23));
			u = 0.0;
			v = 1.0 - num27;
			w = num27;
			return D2(p, a, b, 0.0, v, w, c);
		}
		double num28 = 1.0 / (num26 + num24 + num17);
		v = num24 * num28;
		w = num17 * num28;
		u = 1.0 - v - w;
		return D2(p, a, b, u, v, w, c);
	}

	private static double D2(SbV3 p, SbV3 q)
	{
		double num = p.x - q.x;
		double num2 = p.y - q.y;
		double num3 = p.z - q.z;
		return num * num + num2 * num2 + num3 * num3;
	}

	private static double D2(SbV3 p, SbV3 a, SbV3 b, double u, double v, double w, SbV3 c)
	{
		double num = (double)p.x - ((double)a.x * u + (double)b.x * v + (double)c.x * w);
		double num2 = (double)p.y - ((double)a.y * u + (double)b.y * v + (double)c.y * w);
		double num3 = (double)p.z - ((double)a.z * u + (double)b.z * v + (double)c.z * w);
		return num * num + num2 * num2 + num3 * num3;
	}
}
