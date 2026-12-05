using System;
using System.Diagnostics;

namespace HS2Studio.SoftBody;

internal sealed class SbContactFine
{
	internal static bool On = true;

	internal static float EdgeM = 0.007f;

	internal static float CandM = 0.02f;

	internal static int Levels = 2;

	internal static bool SurfaceN = true;

	internal readonly SbRefine Refine;

	internal readonly SbContactSolid Solid;

	internal readonly SbV3[] BaseS;

	internal readonly SbV3[] BaseN;

	internal readonly SbV3[] Disp;

	internal readonly bool[] Have;

	private readonly double[] hold;

	private readonly double[] full;

	private readonly bool[] cand;

	private readonly bool[] need;

	private readonly SbV3[] nrm;

	private readonly SbV3[] corr;

	private readonly bool[] active;

	internal double LastMs;

	internal static float IdleS = 0.25f;

	internal static float RunM = 0.006f;

	private float idleS;

	internal bool Skipped;

	internal readonly double[] StageMs = new double[10];

	internal readonly double[] StageSum = new double[10];

	internal long StageCalls;

	internal static int Every = 1;

	internal static bool FullBase = false;

	private int frame;

	private bool haveCorr;

	private bool baseOnce;

	internal bool[] Active => active;

	private SbContactFine(SbRefine rf, SbContactSolid fs)
	{
		Refine = rf;
		Solid = fs;
		int n = rf.N;
		BaseS = new SbV3[n];
		BaseN = new SbV3[n];
		Disp = new SbV3[n];
		Have = new bool[n];
		hold = new double[n];
		full = new double[n];
		cand = new bool[n];
		nrm = new SbV3[n];
		active = new bool[n];
		need = new bool[n];
		corr = new SbV3[n];
	}

	internal static SbContactFine Build(SbContactSolid coarse, SbV3[] pos, int n, int[] tri, float[] border, float[] give, float bpm, out string note)
	{
		note = null;
		if (coarse == null)
		{
			note = "no coarse solid";
			return null;
		}
		SbRefine sbRefine = SbRefine.Build(pos, n, tri, EdgeM * bpm, Levels);
		if (sbRefine == null)
		{
			note = "nothing to refine";
			return null;
		}
		string note2;
		SbContactSolid sbContactSolid = SbContactSolid.Build(sbRefine.Bind, sbRefine.N, sbRefine.Tri, sbRefine.Spread(border), sbRefine.Spread(give), bpm, out note2);
		if (sbContactSolid == null)
		{
			note = "fine solid: " + note2;
			return null;
		}
		sbContactSolid.NoLift = sbRefine.Spread(coarse.NoLift);
		if (coarse.NipTip >= 0)
		{
			sbContactSolid.SetNipple(coarse.NipTip, sbRefine.Bind);
		}
		sbContactSolid.WrapMOver = SbContactSolid.FineFingerM;
		sbContactSolid.KindBend = true;
		coarse.KeepForFine = true;
		return new SbContactFine(sbRefine, sbContactSolid);
	}

	internal bool Step(SbContactSolid coarse, SbV3[] S, SbV3[] SN, bool[] have, float[] col, int colCount, float dt, float units)
	{
		long timestamp = Stopwatch.GetTimestamp();
		SbRefine refine = Refine;
		int n = refine.N0;
		int n2 = refine.N;
		double[] shownW = coarse.ShownW;
		double[] gapO = coarse.GapO;
		double[] lastFullH = coarse.LastFullH;
		SbV3[] lastN = coarse.LastN;
		byte[] kind = coarse.Kind;
		double num = CandM * units;
		bool flag = SbContactSolid.FineFingersOnly && kind != null;
		bool flag2 = false;
		double num2 = RunM * units;
		if (gapO != null)
		{
			for (int i = 0; i < n; i++)
			{
				if (flag2)
				{
					break;
				}
				flag2 = gapO[i] > 0.0 - num2 && (!flag || kind[i] == 1);
			}
		}
		idleS = (flag2 ? 0f : (idleS + Math.Max(0f, dt)));
		if (!flag2 && idleS > IdleS)
		{
			if (!Skipped)
			{
				Array.Clear(active, 0, n2);
			}
			Skipped = true;
			LastMs = (double)(Stopwatch.GetTimestamp() - timestamp) * 1000.0 / (double)Stopwatch.Frequency;
			return false;
		}
		for (int j = 0; j < n; j++)
		{
			Have[j] = have[j];
			hold[j] = ((shownW != null) ? shownW[j] : 0.0);
			full[j] = ((lastFullH != null) ? lastFullH[j] : 0.0);
			cand[j] = gapO != null && gapO[j] > 0.0 - num && (!flag || kind[j] == 1);
			nrm[j] = ((lastN != null) ? lastN[j] : SN[j]);
		}
		for (int k = n; k < n2; k++)
		{
			int num3 = refine.ParA[k - n];
			int num4 = refine.ParB[k - n];
			Have[k] = Have[num3] && Have[num4];
			hold[k] = 0.5 * (hold[num3] + hold[num4]);
			full[k] = 0.5 * (full[num3] + full[num4]);
			cand[k] = cand[num3] || cand[num4];
			SbV3 sbV = nrm[num3] + nrm[num4];
			float num5 = (float)Math.Sqrt(sbV.Sqr);
			nrm[k] = ((num5 > 1E-12f) ? (sbV * (1f / num5)) : nrm[num3]);
		}
		long timestamp2 = Stopwatch.GetTimestamp();
		Array.Copy(S, BaseS, n);
		if (SurfaceN)
		{
			refine.SurfaceNormals(S, SN, BaseN);
		}
		else
		{
			Array.Copy(SN, BaseN, n);
		}
		if (FullBase || !baseOnce)
		{
			refine.Positions(BaseS, BaseN);
			baseOnce = true;
		}
		else
		{
			for (int l = n; l < n2; l++)
			{
				need[l] = cand[l];
			}
			for (int num6 = n2 - 1; num6 >= n; num6--)
			{
				if (need[num6])
				{
					int num7 = refine.ParA[num6 - n];
					int num8 = refine.ParB[num6 - n];
					if (num7 >= n)
					{
						need[num7] = true;
					}
					if (num8 >= n)
					{
						need[num8] = true;
					}
				}
			}
			refine.Positions(BaseS, BaseN, need);
		}
		long timestamp3 = Stopwatch.GetTimestamp();
		frame++;
		if (Every > 1 && haveCorr && frame % Every != 0)
		{
			for (int m = 0; m < n2; m++)
			{
				SbV3 sbV2 = (Have[m] ? (nrm[m] * (float)(0.0 - hold[m])) : default(SbV3));
				Disp[m] = (active[m] ? (sbV2 + corr[m]) : sbV2);
			}
			Skipped = true;
			LastMs = (double)(Stopwatch.GetTimestamp() - timestamp) * 1000.0 / (double)Stopwatch.Frequency;
			return true;
		}
		Solid.HoldW = hold;
		Solid.FullHi = full;
		Solid.Cand = cand;
		Solid.GivenN = nrm;
		long timestamp4 = Stopwatch.GetTimestamp();
		bool result = Solid.StepFine(BaseS, BaseN, Have, col, colCount, dt, units, Disp);
		long timestamp5 = Stopwatch.GetTimestamp();
		bool[] fineActive = Solid.FineActive;
		if (fineActive != null)
		{
			Array.Copy(fineActive, active, n2);
		}
		Skipped = false;
		if (Every > 1)
		{
			for (int num9 = 0; num9 < n2; num9++)
			{
				corr[num9] = (active[num9] ? (Disp[num9] - (Have[num9] ? (nrm[num9] * (float)(0.0 - hold[num9])) : default(SbV3))) : default(SbV3));
			}
			haveCorr = true;
		}
		long timestamp6 = Stopwatch.GetTimestamp();
		double num10 = 1000.0 / (double)Stopwatch.Frequency;
		LastMs = (double)(timestamp6 - timestamp) * num10;
		double[] fineLast = Solid.FineLast;
		StageMs[0] = (double)(timestamp2 - timestamp) * num10;
		StageMs[1] = (double)(timestamp3 - timestamp2) * num10;
		StageMs[2] = fineLast[0];
		StageMs[3] = fineLast[1];
		StageMs[4] = fineLast[2];
		StageMs[5] = fineLast[3];
		StageMs[6] = fineLast[4];
		StageMs[7] = (double)(timestamp5 - timestamp4) * num10 - fineLast[0] - fineLast[1] - fineLast[2] - fineLast[3] - fineLast[4];
		StageMs[8] = (double)(timestamp6 - timestamp5 + timestamp4 - timestamp3) * num10;
		StageMs[9] = LastMs;
		for (int num11 = 0; num11 < StageMs.Length; num11++)
		{
			StageSum[num11] += StageMs[num11];
		}
		StageCalls++;
		return result;
	}

	internal void Reset()
	{
		Solid.Reset();
		Array.Clear(Disp, 0, Disp.Length);
		Array.Clear(active, 0, active.Length);
		idleS = 0f;
		haveCorr = false;
	}
}
