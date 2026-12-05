using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace HS2Studio.SoftBody;

internal sealed class SbContactFlesh
{
	internal static bool On = true;

	internal static int Layers = 3;

	internal static int Iters = 2;

	internal static int DilateRings = 3;

	internal static int BasePasses = 12;

	internal static float LayerM = 0.012f;

	internal static float ReachM = 0.02f;

	internal static float CapM = 0.01f;

	internal static float VolRatio = 1000f;

	internal static float ShearComp = 0.5f;

	internal static float SkinMu = 150f;

	internal static float BlendInM = 0.008f;

	internal static float FarM = 0.1f;

	internal static float CapFarM = 0.025f;

	internal static float ArmR = 0.015f;

	internal static float ArmInM = 0.01f;

	internal static float ArmOutM = 0.03f;

	internal static float PairM = 0.006f;

	internal static bool NoArm = true;

	internal static bool LamWarm = true;

	internal static float StepMax = 3f;

	internal static float CapDeepM = 0.025f;

	internal static float DeepFromM = 0.015f;

	internal static float DeepToM = 0.03f;

	internal static int OutSmooth = 4;

	internal static float LayerGrowth = 1f;

	internal static float LayerDepthK = 1f;

	internal static float EdgeTether = 0f;

	private double[] depthK;

	internal static float LamDecay = 0.5f;

	internal static bool CapsulesOnly = false;

	private readonly SbRefine rf;

	private readonly int n;

	private readonly int nf;

	private readonly int L;

	private readonly int nt;

	private readonly int[] tri;

	private readonly int[] nbStart;

	private readonly int[] nbList;

	private readonly int[] tetNode;

	private readonly int[] edgeA;

	private readonly int[] edgeB;

	private readonly int[] edgeStart;

	private readonly int[] edgeOf;

	private readonly double[] ux;

	private readonly double[] uy;

	private readonly double[] uz;

	private readonly double[] x;

	private readonly double[] y;

	private readonly double[] z;

	private readonly double[] x0;

	private readonly double[] y0;

	private readonly double[] z0;

	private readonly double[] inv;

	private readonly double[] lamV;

	private readonly double[] lamE;

	private readonly double[] lamSx;

	private readonly double[] lamSy;

	private readonly double[] lamSz;

	private readonly double[] bA;

	private readonly double[] bB;

	private readonly double[] cHold;

	private readonly double[] cDh;

	private readonly double[] cDa;

	private readonly bool[] act;

	private readonly bool[] bnd;

	private readonly bool[] actTri;

	private readonly bool[] prevAct;

	private readonly bool[] prevTri;

	private readonly bool[] near;

	private readonly bool[] zone;

	private readonly bool[] need;

	private readonly bool[] meshEdge;

	private readonly int[] otStart;

	private readonly int[] otList;

	private readonly double[] nx;

	private readonly double[] ny;

	private readonly double[] nz;

	private readonly SbV3[] cCarry;

	private readonly SbV3[] cNrm;

	private readonly SbV3[] cShown;

	private readonly SbV3[] cShownN;

	private readonly int[] zList;

	private int[] tetList = new int[0];

	private int[] edgeList = new int[0];

	private int[] pairs = new int[0];

	private int[] ptList = new int[0];

	private double[] v0 = new double[0];

	private double[] l0 = new double[0];

	private double[] vSoft = new double[0];

	private double[] dsx;

	private double[] dsy;

	private double[] dsz;

	private double[] restV;

	private double[] restL;

	private int restAge;

	internal static int RestEvery = 1;

	private int tetN;

	private int edgeN;

	private int pairsN;

	private int ptN;

	private int zN;

	internal double LastMs;

	internal double HdMs;

	internal double BaseMs;

	internal double SetupMs;

	internal double IterMs;

	internal double PreMs;

	internal double PairsMs;

	internal static double StatPre;

	internal static double StatHd;

	internal static double StatBase;

	internal static double StatSetup;

	internal static double StatIter;

	internal static double StatAll;

	internal static bool FullCarry = false;

	internal int Frame;

	internal int CarryFrame = -1;

	private float[] box = new float[0];

	private float[] ball = new float[0];

	private float[] hbox = new float[0];

	private bool[] harm = new bool[0];

	internal static bool Cover = true;

	internal static float CoverFrom = 0.2f;

	internal static float CoverTo = 0.6f;

	internal static float CoverDepth = 0.6f;

	internal static bool CoverTop = false;

	internal static float PalmInsetM = 0.004f;

	internal SbV3[] Carry => cCarry;

	internal bool[] Need => need;

	internal SbContactFlesh(SbRefine refine)
	{
		rf = refine;
		nf = rf.N;
		this.n = rf.N;
		this.tri = rf.Tri;
		L = Math.Max(1, Layers);
		nt = this.tri.Length / 3;
		act = new bool[this.n];
		bnd = new bool[this.n];
		actTri = new bool[nt];
		prevAct = new bool[this.n];
		prevTri = new bool[nt];
		near = new bool[this.n];
		zone = new bool[this.n];
		need = new bool[this.n];
		zList = new int[this.n];
		int num = (L + 1) * this.n;
		ux = new double[num];
		uy = new double[num];
		uz = new double[num];
		x = new double[num];
		y = new double[num];
		z = new double[num];
		x0 = new double[num];
		y0 = new double[num];
		z0 = new double[num];
		inv = new double[num];
		dsx = new double[this.n];
		dsy = new double[this.n];
		dsz = new double[this.n];
		restV = new double[3 * L * nt];
		lamV = new double[3 * L * nt];
		lamSx = new double[this.n];
		lamSy = new double[this.n];
		lamSz = new double[this.n];
		bA = new double[this.n];
		bB = new double[this.n];
		cHold = new double[nf];
		cDh = new double[this.n];
		cDa = new double[this.n];
		cCarry = new SbV3[nf];
		cNrm = new SbV3[nf];
		cShown = new SbV3[nf];
		cShownN = new SbV3[nf];
		int n = rf.N0;
		int[] tri = rf.Tri0;
		otStart = new int[n + 1];
		nx = new double[n];
		ny = new double[n];
		nz = new double[n];
		for (int i = 0; i + 2 < tri.Length; i += 3)
		{
			for (int j = 0; j < 3; j++)
			{
				otStart[tri[i + j] + 1]++;
			}
		}
		for (int k = 0; k < n; k++)
		{
			otStart[k + 1] += otStart[k];
		}
		otList = new int[otStart[n]];
		int[] array = new int[n];
		Array.Copy(otStart, array, n);
		for (int l = 0; l + 2 < tri.Length; l += 3)
		{
			for (int m = 0; m < 3; m++)
			{
				otList[array[tri[l + m]]++] = l;
			}
		}
		List<int>[] array2 = new List<int>[this.n];
		for (int num2 = 0; num2 < this.n; num2++)
		{
			array2[num2] = new List<int>(6);
		}
		for (int num3 = 0; num3 + 2 < this.tri.Length; num3 += 3)
		{
			for (int num4 = 0; num4 < 3; num4++)
			{
				int num5 = this.tri[num3 + num4];
				int num6 = this.tri[num3 + (num4 + 1) % 3];
				if (!array2[num5].Contains(num6))
				{
					array2[num5].Add(num6);
				}
				if (!array2[num6].Contains(num5))
				{
					array2[num6].Add(num5);
				}
			}
		}
		meshEdge = new bool[this.n];
		Dictionary<long, int> dictionary = new Dictionary<long, int>();
		for (int num7 = 0; num7 + 2 < this.tri.Length; num7 += 3)
		{
			for (int num8 = 0; num8 < 3; num8++)
			{
				int num9 = this.tri[num7 + num8];
				int num10 = this.tri[num7 + (num8 + 1) % 3];
				long key = ((num9 < num10) ? (((long)num9 << 32) | (uint)num10) : (((long)num10 << 32) | (uint)num9));
				dictionary.TryGetValue(key, out var value);
				dictionary[key] = value + 1;
			}
		}
		foreach (KeyValuePair<long, int> item in dictionary)
		{
			if (item.Value == 1)
			{
				meshEdge[(int)(item.Key >> 32)] = true;
				meshEdge[(int)(item.Key & 0xFFFFFFFFu)] = true;
			}
		}
		nbStart = new int[this.n + 1];
		List<int> list = new List<int>();
		for (int num11 = 0; num11 < this.n; num11++)
		{
			nbStart[num11] = list.Count;
			list.AddRange(array2[num11]);
		}
		nbStart[this.n] = list.Count;
		nbList = list.ToArray();
		tetNode = new int[12 * L * nt];
		int num12 = 0;
		for (int num13 = 0; num13 < nt; num13++)
		{
			int num14 = this.tri[3 * num13];
			int num15 = this.tri[3 * num13 + 1];
			int num16 = this.tri[3 * num13 + 2];
			if (num14 > num15)
			{
				int num17 = num14;
				num14 = num15;
				num15 = num17;
			}
			if (num15 > num16)
			{
				int num18 = num15;
				num15 = num16;
				num16 = num18;
			}
			if (num14 > num15)
			{
				int num19 = num14;
				num14 = num15;
				num15 = num19;
			}
			for (int num20 = 0; num20 < L; num20++)
			{
				int num21 = num20 * this.n;
				int num22 = (num20 + 1) * this.n;
				tetNode[num12++] = num14 + num21;
				tetNode[num12++] = num15 + num21;
				tetNode[num12++] = num16 + num21;
				tetNode[num12++] = num14 + num22;
				tetNode[num12++] = num15 + num21;
				tetNode[num12++] = num16 + num21;
				tetNode[num12++] = num14 + num22;
				tetNode[num12++] = num15 + num22;
				tetNode[num12++] = num16 + num21;
				tetNode[num12++] = num14 + num22;
				tetNode[num12++] = num15 + num22;
				tetNode[num12++] = num16 + num22;
			}
		}
		HashSet<long> hashSet = new HashSet<long>();
		List<int> list2 = new List<int>();
		List<int> list3 = new List<int>();
		for (int num23 = 0; num23 < tetNode.Length / 4; num23++)
		{
			for (int num24 = 0; num24 < 4; num24++)
			{
				for (int num25 = num24 + 1; num25 < 4; num25++)
				{
					int num26 = tetNode[4 * num23 + num24];
					int num27 = tetNode[4 * num23 + num25];
					if (num26 > num27)
					{
						int num28 = num26;
						num26 = num27;
						num27 = num28;
					}
					if (hashSet.Add(((long)num26 << 32) | (uint)num27))
					{
						list2.Add(num26);
						list3.Add(num27);
					}
				}
			}
		}
		edgeA = list2.ToArray();
		edgeB = list3.ToArray();
		lamE = new double[edgeA.Length];
		restL = new double[edgeA.Length];
		edgeStart = new int[num + 1];
		for (int num29 = 0; num29 < edgeA.Length; num29++)
		{
			edgeStart[edgeA[num29] + 1]++;
		}
		for (int num30 = 0; num30 < num; num30++)
		{
			edgeStart[num30 + 1] += edgeStart[num30];
		}
		edgeOf = new int[edgeA.Length];
		int[] array3 = new int[num];
		Array.Copy(edgeStart, array3, num);
		for (int num31 = 0; num31 < edgeA.Length; num31++)
		{
			edgeOf[array3[edgeA[num31]]++] = num31;
		}
	}

	internal void Reset()
	{
		Array.Clear(ux, 0, ux.Length);
		Array.Clear(uy, 0, uy.Length);
		Array.Clear(uz, 0, uz.Length);
		Array.Clear(lamV, 0, lamV.Length);
		Array.Clear(lamE, 0, lamE.Length);
		Array.Clear(lamSx, 0, n);
		Array.Clear(lamSy, 0, n);
		Array.Clear(lamSz, 0, n);
		Array.Clear(prevAct, 0, n);
		Array.Clear(prevTri, 0, nt);
	}

	internal void Run(SbContactFine f, SbContactSolid coarse, SbV3[] S, SbV3[] SN, bool[] have, SbV3[] D, float[] col, int colCount, float units)
	{
		long timestamp = Stopwatch.GetTimestamp();
		int n = rf.N0;
		double[] shownW = coarse.ShownW;
		SbV3[] lastN = coarse.LastN;
		for (int i = 0; i < n; i++)
		{
			f.Have[i] = have[i];
			cHold[i] = ((shownW != null && i < shownW.Length) ? shownW[i] : 0.0);
			cNrm[i] = ((lastN != null && i < lastN.Length) ? lastN[i] : SN[i]);
		}
		for (int j = n; j < nf; j++)
		{
			int num = rf.ParA[j - n];
			int num2 = rf.ParB[j - n];
			f.Have[j] = f.Have[num] && f.Have[num2];
		}
		long timestamp2 = Stopwatch.GetTimestamp();
		HandDist(S, SN, f.Have, col, colCount, units);
		HdMs = Ms(timestamp2);
		for (int k = 0; k < nf; k++)
		{
			need[k] = (FullCarry ? f.Have[k] : zone[k]);
		}
		for (int num3 = nf - 1; num3 >= n; num3--)
		{
			if (need[num3])
			{
				need[rf.ParA[num3 - n]] = true;
				need[rf.ParB[num3 - n]] = true;
			}
		}
		for (int l = n; l < nf; l++)
		{
			if (need[l])
			{
				int num4 = rf.ParA[l - n];
				int num5 = rf.ParB[l - n];
				SbV3 sbV = cNrm[num4];
				SbV3 sbV2 = cNrm[num5];
				double num6 = sbV.x + sbV2.x;
				double num7 = sbV.y + sbV2.y;
				double num8 = sbV.z + sbV2.z;
				double num9 = Math.Sqrt(num6 * num6 + num7 * num7 + num8 * num8);
				cNrm[l] = ((num9 > 1E-12) ? new SbV3((float)(num6 / num9), (float)(num7 / num9), (float)(num8 / num9)) : sbV);
			}
		}
		Array.Copy(S, f.BaseS, n);
		Array.Copy(SN, f.BaseN, n);
		NeedSurface(f.BaseS, SN, f.BaseN, SbContactFine.SurfaceN);
		for (int m = 0; m < n; m++)
		{
			SbV3 sbV3 = S[m];
			SbV3 sbV4 = ((have[m] && D != null && m < D.Length) ? D[m] : (cNrm[m] * (float)(0.0 - cHold[m])));
			cShown[m] = new SbV3(sbV3.x + sbV4.x, sbV3.y + sbV4.y, sbV3.z + sbV4.z);
		}
		Array.Copy(SN, cShownN, n);
		NeedSurface(cShown, SN, cShownN, surf: true);
		for (int num10 = 0; num10 < nf; num10++)
		{
			if (!need[num10] || !f.Have[num10])
			{
				cCarry[num10] = default(SbV3);
				cHold[num10] = 0.0;
				continue;
			}
			SbV3 sbV5 = cShown[num10];
			SbV3 sbV6 = f.BaseS[num10];
			SbV3 sbV7 = cNrm[num10];
			float num11 = sbV5.x - sbV6.x;
			float num12 = sbV5.y - sbV6.y;
			float num13 = sbV5.z - sbV6.z;
			cCarry[num10] = new SbV3(num11, num12, num13);
			cHold[num10] = 0f - (num11 * sbV7.x + num12 * sbV7.y + num13 * sbV7.z);
		}
		PreMs = Ms(timestamp) - HdMs;
		Frame++;
		CarryFrame = Frame;
		Step(f.BaseS, f.BaseN, f.Have, col, colCount, units, f.Disp, f.Active);
		LastMs = Ms(timestamp);
		StatPre += 0.05 * (PreMs - StatPre);
		StatHd += 0.05 * (HdMs - StatHd);
		StatBase += 0.05 * (BaseMs - StatBase);
		StatSetup += 0.05 * (SetupMs - StatSetup);
		StatIter += 0.05 * (IterMs - StatIter);
		StatAll += 0.05 * (LastMs - StatAll);
	}

	private void NeedSurface(SbV3[] P, SbV3[] G, SbV3[] PN, bool surf)
	{
		int n = rf.N0;
		int[] tri = rf.Tri0;
		if (surf)
		{
			double num = 0.0;
			for (int i = 0; i < n; i++)
			{
				if (need[i])
				{
					double num2 = 0.0;
					double num3 = 0.0;
					double num4 = 0.0;
					for (int j = otStart[i]; j < otStart[i + 1]; j++)
					{
						int num5 = otList[j];
						SbV3 sbV = P[tri[num5]];
						SbV3 sbV2 = P[tri[num5 + 1]];
						SbV3 sbV3 = P[tri[num5 + 2]];
						double num6 = sbV2.x - sbV.x;
						double num7 = sbV2.y - sbV.y;
						double num8 = sbV2.z - sbV.z;
						double num9 = sbV3.x - sbV.x;
						double num10 = sbV3.y - sbV.y;
						double num11 = sbV3.z - sbV.z;
						num2 += num7 * num11 - num8 * num10;
						num3 += num8 * num9 - num6 * num11;
						num4 += num6 * num10 - num7 * num9;
					}
					nx[i] = num2;
					ny[i] = num3;
					nz[i] = num4;
					num += num2 * (double)G[i].x + num3 * (double)G[i].y + num4 * (double)G[i].z;
				}
			}
			double num12 = ((!(num < 0.0)) ? 1 : (-1));
			for (int k = 0; k < n; k++)
			{
				if (need[k])
				{
					double num13 = Math.Sqrt(nx[k] * nx[k] + ny[k] * ny[k] + nz[k] * nz[k]);
					PN[k] = ((num13 > 1E-20) ? new SbV3((float)(nx[k] * num12 / num13), (float)(ny[k] * num12 / num13), (float)(nz[k] * num12 / num13)) : G[k]);
				}
			}
		}
		for (int l = n; l < nf; l++)
		{
			if (need[l])
			{
				int num14 = rf.ParA[l - n];
				int num15 = rf.ParB[l - n];
				SbV3 sbV4 = P[num14];
				SbV3 sbV5 = P[num15];
				SbV3 sbV6 = PN[num14];
				SbV3 sbV7 = PN[num15];
				double num16 = sbV5.x - sbV4.x;
				double num17 = sbV5.y - sbV4.y;
				double num18 = sbV5.z - sbV4.z;
				double num19 = num16 * (double)sbV6.x + num17 * (double)sbV6.y + num18 * (double)sbV6.z;
				double num20 = num16 * (double)sbV7.x + num17 * (double)sbV7.y + num18 * (double)sbV7.z;
				P[l] = new SbV3((float)((double)(sbV4.x + sbV5.x) * 0.5 + ((double)sbV7.x * num20 - (double)sbV6.x * num19) * 0.125), (float)((double)(sbV4.y + sbV5.y) * 0.5 + ((double)sbV7.y * num20 - (double)sbV6.y * num19) * 0.125), (float)((double)(sbV4.z + sbV5.z) * 0.5 + ((double)sbV7.z * num20 - (double)sbV6.z * num19) * 0.125));
				double num21 = sbV6.x + sbV7.x;
				double num22 = sbV6.y + sbV7.y;
				double num23 = sbV6.z + sbV7.z;
				double num24 = Math.Sqrt(num21 * num21 + num22 * num22 + num23 * num23);
				PN[l] = ((num24 > 1E-12) ? new SbV3((float)(num21 / num24), (float)(num22 / num24), (float)(num23 / num24)) : sbV6);
			}
		}
	}

	private void Step(SbV3[] S, SbV3[] N, bool[] have, float[] col, int colCount, float units, SbV3[] disp, bool[] active)
	{
		long timestamp = Stopwatch.GetTimestamp();
		double num = LayerM * units;
		if (depthK == null || depthK.Length != L + 1)
		{
			depthK = new double[L + 1];
		}
		double num2 = 0.0;
		double num3 = 1.0;
		for (int i = 0; i < L; i++)
		{
			num2 += num3;
			num3 *= (double)LayerGrowth;
		}
		double num4 = (double)L * num * (double)LayerDepthK;
		num3 = 1.0;
		depthK[0] = 0.0;
		for (int j = 0; j < L; j++)
		{
			depthK[j + 1] = depthK[j] + num4 * num3 / num2;
			num3 *= (double)LayerGrowth;
		}
		Array.Clear(act, 0, this.n);
		Array.Clear(bnd, 0, this.n);
		int num5 = 0;
		for (int k = 0; k < nt; k++)
		{
			int num6 = tri[3 * k];
			int num7 = tri[3 * k + 1];
			int num8 = tri[3 * k + 2];
			bool flag = near[num6] && near[num7] && near[num8] && have[num6] && have[num7] && have[num8];
			actTri[k] = flag;
			if (flag)
			{
				bool[] array = act;
				bool flag2;
				act[num7] = (flag2 = (act[num8] = true));
				array[num6] = flag2;
				num5++;
			}
		}
		ptN = 0;
		if (ptList.Length < this.n)
		{
			ptList = new int[this.n];
		}
		for (int l = 0; l < this.n; l++)
		{
			disp[l] = cCarry[l];
			active[l] = act[l];
			if (!act[l])
			{
				for (int m = 0; m <= L; m++)
				{
					int num9 = m * this.n + l;
					ux[num9] = (uy[num9] = (uz[num9] = 0.0));
				}
				continue;
			}
			ptList[ptN++] = l;
			bnd[l] = meshEdge[l];
			int num10 = nbStart[l];
			while (!bnd[l] && num10 < nbStart[l + 1])
			{
				if (!act[nbList[num10]])
				{
					bnd[l] = true;
					break;
				}
				num10++;
			}
		}
		if (zN == 0)
		{
			Array.Clear(prevAct, 0, this.n);
			Array.Clear(prevTri, 0, nt);
			BaseMs = (SetupMs = (IterMs = 0.0));
			LastMs = Ms(timestamp);
			return;
		}
		double num11 = CapM * units;
		double num12 = Math.Min(CapM, CapDeepM) * units;
		double num13 = DeepFromM * units;
		double num14 = Math.Max(DeepFromM + 0.001f, DeepToM) * units;
		bool flag3 = false;
		for (int n = 0; n < zN; n++)
		{
			int num15 = zList[n];
			double num16 = num11;
			if (CapDeepM < CapM)
			{
				double num17 = Math.Max(0.0, Math.Min(1.0, (cHold[num15] - num13) / (num14 - num13)));
				num16 = num11 + (num12 - num11) * num17 * num17 * (3.0 - 2.0 * num17);
			}
			bA[num15] = Math.Max(0.0, cHold[num15] - num16);
			if (bA[num15] > 0.0)
			{
				flag3 = true;
			}
		}
		int num18 = 0;
		while (flag3 && num18 < DilateRings)
		{
			for (int num19 = 0; num19 < zN; num19++)
			{
				int num20 = zList[num19];
				double num21 = bA[num20];
				for (int num22 = nbStart[num20]; num22 < nbStart[num20 + 1]; num22++)
				{
					int num23 = nbList[num22];
					if (zone[num23] && bA[num23] > num21)
					{
						num21 = bA[num23];
					}
				}
				bB[num20] = num21;
			}
			for (int num24 = 0; num24 < zN; num24++)
			{
				int num25 = zList[num24];
				bA[num25] = bB[num25];
			}
			num18++;
		}
		int num26 = 0;
		while (flag3 && num26 < BasePasses)
		{
			for (int num27 = 0; num27 < zN; num27++)
			{
				int num28 = zList[num27];
				double num29 = 0.0;
				int num30 = 0;
				for (int num31 = nbStart[num28]; num31 < nbStart[num28 + 1]; num31++)
				{
					int num32 = nbList[num31];
					if (zone[num32])
					{
						num29 += bA[num32];
						num30++;
					}
				}
				bB[num28] = ((num30 > 0) ? (0.5 * bA[num28] + 0.5 * num29 / (double)num30) : bA[num28]);
			}
			for (int num33 = 0; num33 < zN; num33++)
			{
				int num34 = zList[num33];
				bA[num34] = bB[num34];
			}
			num26++;
		}
		double num35 = BlendInM * units;
		double num36 = Math.Max((CapFarM > 0f) ? Math.Min(CapFarM, FarM) : FarM, ReachM) * units;
		double num37 = ArmInM * units;
		double num38 = ArmOutM * units;
		for (int num39 = 0; num39 < zN; num39++)
		{
			int num40 = zList[num39];
			double num41 = cHold[num40];
			double num42 = Math.Min(bA[num40], Math.Max(num41, 0.0));
			double num43 = Math.Max(0.0, Math.Min(1.0, (cDh[num40] - num35) / Math.Max(1E-09, num36 - num35)));
			double num44 = Math.Max(0.0, Math.Min(1.0, (cDa[num40] - num37) / Math.Max(1E-09, num38 - num37)));
			double num45 = (1.0 - num43 * num43 * (3.0 - 2.0 * num43)) * (num44 * num44 * (3.0 - 2.0 * num44));
			bA[num40] = num41 + (num42 - num41) * num45;
			if (!act[num40])
			{
				disp[num40] = cCarry[num40] + cNrm[num40] * (float)(num41 - bA[num40]);
				active[num40] = true;
			}
		}
		BaseMs = Ms(timestamp);
		if (ptN == 0)
		{
			Array.Clear(prevAct, 0, this.n);
			Array.Clear(prevTri, 0, nt);
			SetupMs = (IterMs = 0.0);
			LastMs = Ms(timestamp);
			return;
		}
		long timestamp2 = Stopwatch.GetTimestamp();
		for (int num46 = 0; num46 < ptN; num46++)
		{
			int num47 = ptList[num46];
			SbV3 sbV = N[num47];
			SbV3 sbV2 = cNrm[num47];
			double num48 = cHold[num47] - bA[num47];
			double num49 = (double)(S[num47].x + cCarry[num47].x) + (double)sbV2.x * num48;
			double num50 = (double)(S[num47].y + cCarry[num47].y) + (double)sbV2.y * num48;
			double num51 = (double)(S[num47].z + cCarry[num47].z) + (double)sbV2.z * num48;
			for (int num52 = 0; num52 <= L; num52++)
			{
				int num53 = num52 * this.n + num47;
				double num54 = depthK[num52];
				double num55 = num49 - (double)sbV.x * num54;
				double num56 = num50 - (double)sbV.y * num54;
				double num57 = num51 - (double)sbV.z * num54;
				x0[num53] = num55;
				y0[num53] = num56;
				z0[num53] = num57;
				bool flag4 = num52 == L || (bnd[num47] && (EdgeTether <= 0f || meshEdge[num47]));
				inv[num53] = ((!flag4) ? 1 : 0);
				if (flag4)
				{
					x[num53] = num55;
					y[num53] = num56;
					z[num53] = num57;
				}
				else
				{
					x[num53] = num55 + ux[num53];
					y[num53] = num56 + uy[num53];
					z[num53] = num57 + uz[num53];
				}
			}
			if (!LamWarm || !prevAct[num47])
			{
				lamSx[num47] = (lamSy[num47] = (lamSz[num47] = 0.0));
				continue;
			}
			lamSx[num47] *= LamDecay;
			lamSy[num47] *= LamDecay;
			lamSz[num47] *= LamDecay;
		}
		tetN = 0;
		if (tetList.Length < 3 * L * num5)
		{
			tetList = new int[3 * L * num5];
			v0 = new double[3 * L * num5];
			vSoft = new double[3 * L * num5];
		}
		_ = DeepFromM;
		Math.Max(DeepFromM + 0.001f, DeepToM);
		for (int num58 = 0; num58 < nt; num58++)
		{
			bool flag5 = prevTri[num58];
			prevTri[num58] = actTri[num58];
			if (!actTri[num58])
			{
				continue;
			}
			double num59 = 1.0;
			for (int num60 = 0; num60 < 3 * L; num60++)
			{
				int num61 = 3 * L * num58 + num60;
				int num62 = 4 * num61;
				if (!LamWarm || !flag5)
				{
					lamV[num61] = 0.0;
				}
				else
				{
					lamV[num61] *= LamDecay;
				}
				if (inv[tetNode[num62]] + inv[tetNode[num62 + 1]] + inv[tetNode[num62 + 2]] + inv[tetNode[num62 + 3]] != 0.0)
				{
					if (!flag5 || restAge >= RestEvery - 1 || RestEvery <= 1)
					{
						restV[num61] = Vol(x0, y0, z0, num62);
					}
					tetList[tetN] = num61;
					v0[tetN] = restV[num61];
					vSoft[tetN] = num59;
					tetN++;
				}
			}
		}
		edgeN = 0;
		if (edgeList.Length < edgeA.Length)
		{
			edgeList = new int[edgeA.Length];
			l0 = new double[edgeA.Length];
		}
		for (int num63 = 0; num63 < ptN; num63++)
		{
			for (int num64 = 0; num64 <= L; num64++)
			{
				int num65 = num64 * this.n + ptList[num63];
				for (int num66 = edgeStart[num65]; num66 < edgeStart[num65 + 1]; num66++)
				{
					int num67 = edgeOf[num66];
					int num68 = edgeA[num67];
					int num69 = edgeB[num67];
					if (!act[num69 % this.n])
					{
						continue;
					}
					if (!LamWarm || !prevAct[num68 % this.n] || !prevAct[num69 % this.n])
					{
						lamE[num67] = 0.0;
					}
					else
					{
						lamE[num67] *= LamDecay;
					}
					if (inv[num68] + inv[num69] != 0.0)
					{
						if (!prevAct[num68 % this.n] || !prevAct[num69 % this.n] || restAge >= RestEvery - 1 || RestEvery <= 1)
						{
							double num70 = x0[num69] - x0[num68];
							double num71 = y0[num69] - y0[num68];
							double num72 = z0[num69] - z0[num68];
							restL[num67] = Math.Sqrt(num70 * num70 + num71 * num71 + num72 * num72);
						}
						edgeList[edgeN] = num67;
						l0[edgeN] = restL[num67];
						edgeN++;
					}
				}
			}
		}
		Array.Copy(act, prevAct, this.n);
		restAge = ((restAge < RestEvery - 1) ? (restAge + 1) : 0);
		long timestamp3 = Stopwatch.GetTimestamp();
		BuildPairs(colCount, col, units, L);
		PairsMs = Ms(timestamp3);
		double num73 = (double)ShearComp * num;
		double num74 = (double)ShearComp * num / Math.Max(1E-06, VolRatio);
		double num75 = (double)ShearComp / Math.Max(1E-06, SkinMu);
		double val = 1E-06 * (double)units;
		SetupMs = Ms(timestamp2);
		long timestamp4 = Stopwatch.GetTimestamp();
		for (int num76 = 0; num76 < Iters; num76++)
		{
			PushOut(col, units, N);
			for (int num77 = 0; num77 < tetN; num77++)
			{
				int num78 = tetList[num77];
				int num79 = 4 * num78;
				int num80 = tetNode[num79];
				int num81 = tetNode[num79 + 1];
				int num82 = tetNode[num79 + 2];
				int num83 = tetNode[num79 + 3];
				double num84 = inv[num80];
				double num85 = inv[num81];
				double num86 = inv[num82];
				double num87 = inv[num83];
				if (num84 + num85 + num86 + num87 == 0.0)
				{
					continue;
				}
				double num88 = x[num81] - x[num80];
				double num89 = y[num81] - y[num80];
				double num90 = z[num81] - z[num80];
				double num91 = x[num82] - x[num80];
				double num92 = y[num82] - y[num80];
				double num93 = z[num82] - z[num80];
				double num94 = x[num83] - x[num80];
				double num95 = y[num83] - y[num80];
				double num96 = z[num83] - z[num80];
				double num97 = (num92 * num96 - num93 * num95) * (1.0 / 6.0);
				double num98 = (num93 * num94 - num91 * num96) * (1.0 / 6.0);
				double num99 = (num91 * num95 - num92 * num94) * (1.0 / 6.0);
				double num100 = (num95 * num90 - num96 * num89) * (1.0 / 6.0);
				double num101 = (num96 * num88 - num94 * num90) * (1.0 / 6.0);
				double num102 = (num94 * num89 - num95 * num88) * (1.0 / 6.0);
				double num103 = (num89 * num93 - num90 * num92) * (1.0 / 6.0);
				double num104 = (num90 * num91 - num88 * num93) * (1.0 / 6.0);
				double num105 = (num88 * num92 - num89 * num91) * (1.0 / 6.0);
				double num106 = 0.0 - num97 - num100 - num103;
				double num107 = 0.0 - num98 - num101 - num104;
				double num108 = 0.0 - num99 - num102 - num105;
				double num109 = v0[num77];
				double num110 = num88 * num97 + num89 * num98 + num90 * num99 - num109;
				double num111 = num74 * Math.Abs(num109) * vSoft[num77];
				double num112 = num84 * (num106 * num106 + num107 * num107 + num108 * num108) + num85 * (num97 * num97 + num98 * num98 + num99 * num99) + num86 * (num100 * num100 + num101 * num101 + num102 * num102) + num87 * (num103 * num103 + num104 * num104 + num105 * num105) + num111;
				if (!(num112 < 1E-30))
				{
					double num113 = (0.0 - num110 - num111 * lamV[num78]) / num112;
					double num114 = Math.Max(Math.Max(num106 * num106 + num107 * num107 + num108 * num108, num97 * num97 + num98 * num98 + num99 * num99), Math.Max(num100 * num100 + num101 * num101 + num102 * num102, num103 * num103 + num104 * num104 + num105 * num105));
					double num115 = (double)StepMax * num;
					if (num113 * num113 * num114 > num115 * num115)
					{
						num113 = ((num113 > 0.0) ? num115 : (0.0 - num115)) / Math.Sqrt(num114);
					}
					lamV[num78] += num113;
					double num116 = num113 * num84;
					double num117 = num113 * num85;
					double num118 = num113 * num86;
					double num119 = num113 * num87;
					x[num80] += num106 * num116;
					y[num80] += num107 * num116;
					z[num80] += num108 * num116;
					x[num81] += num97 * num117;
					y[num81] += num98 * num117;
					z[num81] += num99 * num117;
					x[num82] += num100 * num118;
					y[num82] += num101 * num118;
					z[num82] += num102 * num118;
					x[num83] += num103 * num119;
					y[num83] += num104 * num119;
					z[num83] += num105 * num119;
				}
			}
			for (int num120 = 0; num120 < edgeN; num120++)
			{
				int num121 = edgeList[num120];
				int num122 = edgeA[num121];
				int num123 = edgeB[num121];
				double num124 = inv[num122];
				double num125 = inv[num123];
				if (num124 + num125 != 0.0)
				{
					double num126 = x[num123] - x[num122];
					double num127 = y[num123] - y[num122];
					double num128 = z[num123] - z[num122];
					double num129 = Math.Sqrt(num126 * num126 + num127 * num127 + num128 * num128);
					if (!(num129 < 1E-12))
					{
						double num130 = num73 / Math.Max(l0[num120], val);
						double num131 = (0.0 - (num129 - l0[num120]) - num130 * lamE[num121]) / (num124 + num125 + num130);
						lamE[num121] += num131;
						double num132 = num131 / num129;
						x[num122] -= num126 * num132 * num124;
						y[num122] -= num127 * num132 * num124;
						z[num122] -= num128 * num132 * num124;
						x[num123] += num126 * num132 * num125;
						y[num123] += num127 * num132 * num125;
						z[num123] += num128 * num132 * num125;
					}
				}
			}
			if (EdgeTether > 0f)
			{
				for (int num133 = 0; num133 < ptN; num133++)
				{
					int num134 = ptList[num133];
					if (bnd[num134] && !meshEdge[num134])
					{
						for (int num135 = 0; num135 < L; num135++)
						{
							int num136 = num135 * this.n + num134;
							x[num136] += (x0[num136] - x[num136]) * (double)EdgeTether;
							y[num136] += (y0[num136] - y[num136]) * (double)EdgeTether;
							z[num136] += (z0[num136] - z[num136]) * (double)EdgeTether;
						}
					}
				}
			}
			if (!(SkinMu > 0f))
			{
				continue;
			}
			for (int num137 = 0; num137 < ptN; num137++)
			{
				int num138 = ptList[num137];
				double num139 = inv[num138];
				if (num139 == 0.0)
				{
					continue;
				}
				double num140 = 0.0;
				double num141 = 0.0;
				double num142 = 0.0;
				double num143 = 0.0;
				int num144 = 0;
				for (int num145 = nbStart[num138]; num145 < nbStart[num138 + 1]; num145++)
				{
					int num146 = nbList[num145];
					if (act[num146])
					{
						num140 += x[num146] - x0[num146];
						num141 += y[num146] - y0[num146];
						num142 += z[num146] - z0[num146];
						num143 += inv[num146];
						num144++;
					}
				}
				if (num144 == 0)
				{
					continue;
				}
				double num147 = 1.0 / (double)num144;
				double num148 = num139 + num143 * num147 * num147 + num75;
				double num149 = x[num138] - x0[num138] - num140 * num147;
				double num150 = y[num138] - y0[num138] - num141 * num147;
				double num151 = z[num138] - z0[num138] - num142 * num147;
				double num152 = (0.0 - num149 - num75 * lamSx[num138]) / num148;
				double num153 = (0.0 - num150 - num75 * lamSy[num138]) / num148;
				double num154 = (0.0 - num151 - num75 * lamSz[num138]) / num148;
				lamSx[num138] += num152;
				lamSy[num138] += num153;
				lamSz[num138] += num154;
				x[num138] += num152 * num139;
				y[num138] += num153 * num139;
				z[num138] += num154 * num139;
				for (int num155 = nbStart[num138]; num155 < nbStart[num138 + 1]; num155++)
				{
					int num156 = nbList[num155];
					if (act[num156] && inv[num156] != 0.0)
					{
						x[num156] -= num152 * num147;
						y[num156] -= num153 * num147;
						z[num156] -= num154 * num147;
					}
				}
			}
		}
		PushOut(col, units, N);
		IterMs = Ms(timestamp4);
		for (int num157 = 0; num157 < ptN; num157++)
		{
			int num158 = ptList[num157];
			for (int num159 = 0; num159 <= L; num159++)
			{
				int num160 = num159 * this.n + num158;
				if (inv[num160] == 0.0)
				{
					ux[num160] = (uy[num160] = (uz[num160] = 0.0));
					continue;
				}
				ux[num160] = x[num160] - x0[num160];
				uy[num160] = y[num160] - y0[num160];
				uz[num160] = z[num160] - z0[num160];
			}
		}
		if (OutSmooth > 0)
		{
			for (int num161 = 0; num161 < 2 * OutSmooth; num161++)
			{
				double num162 = (((num161 & 1) == 0) ? 0.5 : (-0.53));
				for (int num163 = 0; num163 < ptN; num163++)
				{
					int num164 = ptList[num163];
					dsx[num164] = x[num164] - x0[num164];
					dsy[num164] = y[num164] - y0[num164];
					dsz[num164] = z[num164] - z0[num164];
				}
				for (int num165 = 0; num165 < ptN; num165++)
				{
					int num166 = ptList[num165];
					if (inv[num166] == 0.0)
					{
						continue;
					}
					double num167 = 0.0;
					double num168 = 0.0;
					double num169 = 0.0;
					int num170 = 0;
					for (int num171 = nbStart[num166]; num171 < nbStart[num166 + 1]; num171++)
					{
						int num172 = nbList[num171];
						if (act[num172])
						{
							num167 += dsx[num172];
							num168 += dsy[num172];
							num169 += dsz[num172];
							num170++;
						}
					}
					if (num170 != 0)
					{
						double num173 = 1.0 / (double)num170;
						x[num166] += num162 * (num167 * num173 - dsx[num166]);
						y[num166] += num162 * (num168 * num173 - dsy[num166]);
						z[num166] += num162 * (num169 * num173 - dsz[num166]);
					}
				}
			}
			BuildPairs(colCount, col, units, 1);
			PushOut(col, units, N, cover: false);
		}
		for (int num174 = 0; num174 < ptN; num174++)
		{
			int num175 = ptList[num174];
			disp[num175] = new SbV3((float)(x[num175] - (double)S[num175].x), (float)(y[num175] - (double)S[num175].y), (float)(z[num175] - (double)S[num175].z));
		}
		LastMs = Ms(timestamp);
	}

	private static double Ms(long t0)
	{
		return (double)(Stopwatch.GetTimestamp() - t0) * 1000.0 / (double)Stopwatch.Frequency;
	}

	private double Vol(double[] X, double[] Y, double[] Z, int o)
	{
		int num = tetNode[o];
		int num2 = tetNode[o + 1];
		int num3 = tetNode[o + 2];
		int num4 = tetNode[o + 3];
		double num5 = X[num2] - X[num];
		double num6 = Y[num2] - Y[num];
		double num7 = Z[num2] - Z[num];
		double num8 = X[num3] - X[num];
		double num9 = Y[num3] - Y[num];
		double num10 = Z[num3] - Z[num];
		double num11 = X[num4] - X[num];
		double num12 = Y[num4] - Y[num];
		double num13 = Z[num4] - Z[num];
		return (num5 * (num9 * num13 - num10 * num12) + num6 * (num10 * num11 - num8 * num13) + num7 * (num8 * num12 - num9 * num11)) / 6.0;
	}

	private void Balls(int colCount, float[] col)
	{
		if (ball.Length < 4 * colCount)
		{
			ball = new float[4 * colCount];
		}
		for (int i = 0; i < colCount; i++)
		{
			int num = 14 * i;
			int num2 = ((col[num] == 0f) ? 2 : 4);
			float num3 = 0f;
			float num4 = 0f;
			float num5 = 0f;
			for (int j = 0; j < num2; j++)
			{
				num3 += col[num + 1 + 3 * j];
				num4 += col[num + 2 + 3 * j];
				num5 += col[num + 3 + 3 * j];
			}
			num3 /= (float)num2;
			num4 /= (float)num2;
			num5 /= (float)num2;
			float num6 = 0f;
			for (int k = 0; k < num2; k++)
			{
				float num7 = col[num + 1 + 3 * k] - num3;
				float num8 = col[num + 2 + 3 * k] - num4;
				float num9 = col[num + 3 + 3 * k] - num5;
				float num10 = num7 * num7 + num8 * num8 + num9 * num9;
				if (num10 > num6)
				{
					num6 = num10;
				}
			}
			ball[4 * i] = num3;
			ball[4 * i + 1] = num4;
			ball[4 * i + 2] = num5;
			ball[4 * i + 3] = (float)Math.Sqrt(num6) + col[num + 13];
		}
	}

	private void BuildPairs(int colCount, float[] col, float units, int layers)
	{
		pairsN = 0;
		if (box.Length < 6 * colCount)
		{
			box = new float[6 * colCount];
		}
		Balls(colCount, col);
		float num = PairM * units;
		for (int i = 0; i < colCount; i++)
		{
			int num2 = 14 * i;
			int num3 = ((col[num2] == 0f) ? 2 : 4);
			float num4 = col[num2 + 13] + num;
			if (CapsulesOnly && col[num2] != 0f)
			{
				box[6 * i] = (box[6 * i + 1] = (box[6 * i + 2] = float.MaxValue));
				box[6 * i + 3] = (box[6 * i + 4] = (box[6 * i + 5] = float.MinValue));
				continue;
			}
			float num5 = float.MaxValue;
			float num6 = float.MaxValue;
			float num7 = float.MaxValue;
			float num8 = float.MinValue;
			float num9 = float.MinValue;
			float num10 = float.MinValue;
			for (int j = 0; j < num3; j++)
			{
				float num11 = col[num2 + 1 + 3 * j];
				float num12 = col[num2 + 2 + 3 * j];
				float num13 = col[num2 + 3 + 3 * j];
				if (num11 < num5)
				{
					num5 = num11;
				}
				if (num11 > num8)
				{
					num8 = num11;
				}
				if (num12 < num6)
				{
					num6 = num12;
				}
				if (num12 > num9)
				{
					num9 = num12;
				}
				if (num13 < num7)
				{
					num7 = num13;
				}
				if (num13 > num10)
				{
					num10 = num13;
				}
			}
			box[6 * i] = num5 - num4;
			box[6 * i + 1] = num6 - num4;
			box[6 * i + 2] = num7 - num4;
			box[6 * i + 3] = num8 + num4;
			box[6 * i + 4] = num9 + num4;
			box[6 * i + 5] = num10 + num4;
		}
		for (int k = 0; k < ptN; k++)
		{
			for (int l = 0; l < layers; l++)
			{
				int num14 = l * n + ptList[k];
				if (inv[num14] == 0.0)
				{
					continue;
				}
				float num15 = (float)x[num14];
				float num16 = (float)y[num14];
				float num17 = (float)z[num14];
				for (int m = 0; m < colCount; m++)
				{
					int num18 = 6 * m;
					if (num15 < box[num18] || num15 > box[num18 + 3] || num16 < box[num18 + 1] || num16 > box[num18 + 4] || num17 < box[num18 + 2] || num17 > box[num18 + 5])
					{
						continue;
					}
					float num19 = num15 - ball[4 * m];
					float num20 = num16 - ball[4 * m + 1];
					float num21 = num17 - ball[4 * m + 2];
					float num22 = ball[4 * m + 3] + num;
					if (num19 * num19 + num20 * num20 + num21 * num21 > num22 * num22)
					{
						continue;
					}
					SbContactSolid.Closest(col, m, num15, num16, num17, out var qx, out var qy, out var qz);
					float num23 = num15 - qx;
					float num24 = num16 - qy;
					float num25 = num17 - qz;
					float num26 = col[14 * m + 13] + num;
					if (!(num23 * num23 + num24 * num24 + num25 * num25 > num26 * num26))
					{
						if (pairsN + 2 > pairs.Length)
						{
							Array.Resize(ref pairs, Math.Max(256, 2 * pairs.Length));
						}
						pairs[pairsN++] = num14;
						pairs[pairsN++] = m;
					}
				}
			}
		}
	}

	private void HandDist(SbV3[] S, SbV3[] N, bool[] have, float[] col, int colCount, float units)
	{
		double num = ReachM * units;
		double num2 = Math.Max(ReachM, FarM) * units;
		double num3 = ArmOutM * units;
		float num4 = ArmR * units;
		float num5 = (float)num2;
		if (hbox.Length < 6 * colCount)
		{
			hbox = new float[6 * colCount];
			harm = new bool[colCount];
		}
		Balls(colCount, col);
		for (int i = 0; i < colCount; i++)
		{
			int num6 = 14 * i;
			int num7 = ((col[num6] == 0f) ? 2 : 4);
			float num8 = col[num6 + 13] + num5;
			bool num9 = CapsulesOnly && col[num6] != 0f;
			harm[i] = NoArm && col[num6] == 0f && col[num6 + 13] > num4;
			float num10 = float.MaxValue;
			float num11 = float.MaxValue;
			float num12 = float.MaxValue;
			float num13 = float.MinValue;
			float num14 = float.MinValue;
			float num15 = float.MinValue;
			if (!num9)
			{
				for (int j = 0; j < num7; j++)
				{
					float num16 = col[num6 + 1 + 3 * j];
					float num17 = col[num6 + 2 + 3 * j];
					float num18 = col[num6 + 3 + 3 * j];
					if (num16 < num10)
					{
						num10 = num16;
					}
					if (num16 > num13)
					{
						num13 = num16;
					}
					if (num17 < num11)
					{
						num11 = num17;
					}
					if (num17 > num14)
					{
						num14 = num17;
					}
					if (num18 < num12)
					{
						num12 = num18;
					}
					if (num18 > num15)
					{
						num15 = num18;
					}
				}
			}
			hbox[6 * i] = num10 - num8;
			hbox[6 * i + 1] = num11 - num8;
			hbox[6 * i + 2] = num12 - num8;
			hbox[6 * i + 3] = num13 + num8;
			hbox[6 * i + 4] = num14 + num8;
			hbox[6 * i + 5] = num15 + num8;
		}
		zN = 0;
		int n = rf.N0;
		for (int k = 0; k < this.n; k++)
		{
			double num19 = num2;
			double num20 = num3;
			if (k >= n)
			{
				int num21 = rf.ParA[k - n];
				int num22 = rf.ParB[k - n];
				num19 = 0.5 * (cDh[num21] + cDh[num22]);
				num20 = 0.5 * (cDa[num21] + cDa[num22]);
			}
			else if (have[k])
			{
				float num23 = S[k].x;
				float num24 = S[k].y;
				float num25 = S[k].z;
				for (int l = 0; l < colCount; l++)
				{
					int num26 = 6 * l;
					if (num23 < hbox[num26] || num23 > hbox[num26 + 3] || num24 < hbox[num26 + 1] || num24 > hbox[num26 + 4] || num25 < hbox[num26 + 2] || num25 > hbox[num26 + 5])
					{
						continue;
					}
					float num27 = num23 - ball[4 * l];
					float num28 = num24 - ball[4 * l + 1];
					float num29 = num25 - ball[4 * l + 2];
					float num30 = ball[4 * l + 3] + (harm[l] ? ((float)num3) : num5);
					if (num27 * num27 + num28 * num28 + num29 * num29 > num30 * num30)
					{
						continue;
					}
					SbContactSolid.Closest(col, l, num23, num24, num25, out var qx, out var qy, out var qz);
					double num31 = num23 - qx;
					double num32 = num24 - qy;
					double num33 = num25 - qz;
					double num34 = Math.Sqrt(num31 * num31 + num32 * num32 + num33 * num33) - (double)col[14 * l + 13];
					if (harm[l])
					{
						if (num34 < num20)
						{
							num20 = num34;
						}
					}
					else if (num34 < num19)
					{
						num19 = num34;
					}
				}
			}
			cDh[k] = num19;
			cDa[k] = num20;
			zone[k] = have[k] && num19 < num2;
			if (zone[k])
			{
				zList[zN++] = k;
			}
			near[k] = have[k] && num19 < num;
		}
	}

	private void PushOut(float[] col, float units, SbV3[] N, bool cover = true)
	{
		for (int i = 0; i < pairsN; i += 2)
		{
			int num = pairs[i];
			int num2 = pairs[i + 1];
			SbContactSolid.Closest(col, num2, (float)x[num], (float)y[num], (float)z[num], out var qx, out var qy, out var qz);
			double num3 = col[14 * num2 + 13] - ((col[14 * num2] == 1f) ? (PalmInsetM * units) : 0f);
			double num4 = x[num] - (double)qx;
			double num5 = y[num] - (double)qy;
			double num6 = z[num] - (double)qz;
			double num7 = num4 * num4 + num5 * num5 + num6 * num6;
			if (num7 >= num3 * num3)
			{
				continue;
			}
			double num8 = Math.Sqrt(num7);
			double num9;
			double num10;
			double num11;
			if (num8 < 1E-06 * (double)units)
			{
				SbV3 sbV = N[num % n];
				num9 = sbV.x;
				num10 = sbV.y;
				num11 = sbV.z;
			}
			else
			{
				num9 = num4 / num8;
				num10 = num5 / num8;
				num11 = num6 / num8;
				if (cover && Cover && (!CoverTop || num < n))
				{
					SbV3 sbV2 = N[num % n];
					double num12 = num9 * (double)sbV2.x + num10 * (double)sbV2.y + num11 * (double)sbV2.z;
					double num13 = Math.Max(0.0, Math.Min(1.0, (num12 - (double)CoverFrom) / Math.Max(1E-06, CoverTo - CoverFrom)));
					if (CoverDepth > 0f)
					{
						double num14 = Math.Max(0.0, Math.Min(1.0, (num3 - num8) / ((double)CoverDepth * num3)));
						num13 *= num14 * num14 * (3.0 - 2.0 * num14);
					}
					if (num13 > 0.0)
					{
						num13 = num13 * num13 * (3.0 - 2.0 * num13);
						double num15 = num12 * num8;
						double num16 = num15 + Math.Sqrt(Math.Max(0.0, num15 * num15 + num3 * num3 - num7));
						double num17 = num4 - (double)sbV2.x * num16;
						double num18 = num5 - (double)sbV2.y * num16;
						double num19 = num6 - (double)sbV2.z * num16;
						double num20 = 1.0 / Math.Max(1E-09, Math.Sqrt(num17 * num17 + num18 * num18 + num19 * num19));
						num9 = (1.0 - num13) * num9 + num13 * num17 * num20;
						num10 = (1.0 - num13) * num10 + num13 * num18 * num20;
						num11 = (1.0 - num13) * num11 + num13 * num19 * num20;
						double num21 = Math.Sqrt(num9 * num9 + num10 * num10 + num11 * num11);
						if (num21 < 1E-09)
						{
							num9 = num4 / num8;
							num10 = num5 / num8;
							num11 = num6 / num8;
						}
						else
						{
							num9 /= num21;
							num10 /= num21;
							num11 /= num21;
						}
					}
				}
			}
			x[num] = (double)qx + num9 * num3;
			y[num] = (double)qy + num10 * num3;
			z[num] = (double)qz + num11 * num3;
			SbContactSolid.Closest(col, num2, (float)x[num], (float)y[num], (float)z[num], out qx, out qy, out qz);
			num4 = x[num] - (double)qx;
			num5 = y[num] - (double)qy;
			num6 = z[num] - (double)qz;
			num7 = num4 * num4 + num5 * num5 + num6 * num6;
			if (num7 < num3 * num3 * 0.999 && num7 > 1E-18)
			{
				double num22 = num3 / Math.Sqrt(num7);
				x[num] = (double)qx + num4 * num22;
				y[num] = (double)qy + num5 * num22;
				z[num] = (double)qz + num6 * num22;
			}
		}
	}
}
