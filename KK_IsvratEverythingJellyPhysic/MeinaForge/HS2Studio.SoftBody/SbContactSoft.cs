using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Threading;

namespace HS2Studio.SoftBody;

internal sealed class SbContactSoft
{
	private sealed class Built
	{
		internal float[] C;

		internal bool[] Free;

		internal float[] ThickMm;

		internal int[] TanRef;

		internal int Dofs;

		internal long Profile;

		internal double MsAsm;

		internal double MsFactor;

		internal double MsSolve;
	}

	private sealed class OSweep
	{
		internal int Tag;

		internal int Nx;

		internal int Ny;

		internal int NTri;

		internal SbV3 A;

		internal SbV3 U;

		internal SbV3 W;

		internal float HR;

		internal float X0;

		internal float Y0;

		internal float Inv;

		internal int[] Start = new int[0];

		internal int[] Cnt = new int[0];

		internal int[] Bin = new int[0];

		internal int[] Tri = new int[0];

		internal int[] Loc = new int[0];

		internal float[] P = new float[0];

		internal int[] Cb = new int[0];

		internal int LocN;

		internal int LocNt = -1;
	}

	internal SbContactParams Cp = SbContactParams.Standard;

	internal static int Layers = 4;

	internal static float SkinMm = 2f;

	internal static float Grade = 1.6f;

	internal static float ThinMm = 5f;

	internal static float SkinMu = 30f;

	internal static float Bulk = 500f;

	internal static float BaseKn = 100f;

	internal static float BaseKt = 100f;

	internal static bool BaseFilm = true;

	internal static float DhatMm = 0.3f;

	internal static float ReachMm = 8f;

	internal static float LocalC = 2f;

	internal static bool CoarseLocal = true;

	internal static float CoarseTangent = 0f;

	internal static float ForceSmooth = 0.3f;

	internal static float DepthReachMm = 20f;

	/// <summary>How much the coarse dent follows its fine points' line need
	/// where that is deeper than the body's own depth under the coarse point
	/// (Contact > Deep follow): 0 = the coarse dent takes a body no deeper
	/// than its nearest face, 1 = as deep as the line need asks.</summary>
	internal static float CoarseLine = 0.5f;

	internal static float SlideTouch = 1f;

	internal static float SlideStep = 3f;

	internal static float SlideReachMm = 6f;

	internal static float SlideCoarseMm = 1f;

	internal static float SlideMinMm = 0.15f;

	private SbV3[] slP = new SbV3[0];

	private SbV3[] slD = new SbV3[0];

	private SbV3[] slC = new SbV3[0];

	private bool[] slA = new bool[0];

	private int[] slList = new int[0];

	private float[] ringRest;

	private float[] ringNow = new float[0];

	private int[] slHot = new int[0];

	private int[] slHot2 = new int[0];

	private int[] slStamp = new int[0];

	private int slNow;

	private bool[] slMv = new bool[0];

	internal float SlideMs;

	internal int SlideActive;

	internal static bool Fine = true;

	internal static float FineCut = 3f;

	internal static float FineEps = 0.5f;

	internal static float FaceZero = 0.1f;

	internal static float FaceFull = 0.9f;

	internal static float BesideOut = 0.2f;

	/// <summary>How far along the skin a beside row may slide a point out of
	/// a body's way (mm; Contact > Side slip).</summary>
	internal static float SlipMm = 8f;

	/// <summary>Contact > Dent width: the fine dent's width (Cp.FineRhoMm)
	/// x this.</summary>
	internal static float WidthScale = 1f;

	/// <summary>How deep the dent may go, as a share of the flesh's
	/// thickness under it: Cp.Deep (Touch > Dent up to), at most 1.</summary>
	private float DeepShare => Math.Min(1f, Cp.Deep);

	internal static int Sweeps = 40;

	internal static int FineSweeps = 30;

	internal static float TolMm = 0.05f;

	internal static float FineOver = 1f;

	internal static bool FineBeside = true;

	internal static int NeedKeepAt = 8;

	internal static float NeedKeep = 1f;

	internal static int Threads = 0;

	internal static int SolveBlock = 16;

	internal static string CacheDir;

	internal static int CacheFiles = 6;
    private static readonly Dictionary<ulong, Built> cache = new Dictionary<ulong, Built>();

	private static readonly object cacheLock = new object();

	private static readonly Dictionary<ulong, ManualResetEvent> inflight = new Dictionary<ulong, ManualResetEvent>();

	private readonly int ns;

	private readonly int[] tri;

	private readonly double[] pos0;

	private readonly SbV3[] nrm0;

	private readonly bool[] border0;

	private readonly ulong key;

	internal volatile bool Ready;

	internal volatile bool Failed;

	internal volatile string Note = "building";

	internal double BuildMs;

	internal bool FromCache;

	private float[] C;

	private bool[] free;

	private float[] thickMm;

	private int[] tanRef;

	internal int Dofs;

	internal long Profile;

	private bool firstCoarse;

	private readonly SbRefine rf;

	private readonly int nf;

	private readonly int nfs;

	internal static bool SolveFirstLevel = true;

	internal static float FineDrop = 0f;

	internal static float LikelyMm = 1f;

	internal static float OutUpMs = 0f;

	internal static float OutDownMs = 15f;

	private readonly SbV3[] fBind;

	private readonly int[] phiI;

	private readonly float[] phiW;

	private readonly float[] hatDen;

	private int[] hatStart;

	private int[] hatList;

	private int[] ringStart;

	private int[] ringList;

	private float[] needT;

	private readonly float[] fFade;

	private readonly bool[] fFree;

	private int[][] nbI;

	private double[][] nbK;

	private int gCells;

	private float gCell;

	private SbV3 gOrg;

	private int gx;

	private int gy;

	private int gz;

	private int[] gStart;

	private int[] gList;

	private float gridRho;

	private float gridCut;

	private bool gridDone;

	internal static float BorderFadeMm = 12f;

	internal static bool HeldFade = true;

	private float[] rFade;

	private int[] fJ = new int[0];

	private float[] fV = new float[0];

	private float[] fc = new float[0];

	private float[] fcPrev = new float[0];

	private float[] needC = new float[0];

	/// <summary>Each skin point's need this step before it is held (needC
	/// holds it and lets it go at the dent's way back): the body's depth
	/// in the skin now. The coupling takes only this (StepIn).</summary>
	private float[] needLiveC = new float[0];

	private float[] rawD = new float[0];

	private int[] actC = new int[0];

	private int[] hintC = new int[0];

	private SbV3[] t1 = new SbV3[0];

	private SbV3[] t2 = new SbV3[0];

	private float[] F = new float[0];

	private float[] gap = new float[0];

	private float[] needF = new float[0];

	private float[] needR = new float[0];

	private float[] needK = new float[0];

	private SbV3[] Fm = new SbV3[0];

	private SbV3[] mNew = new SbV3[0];

	private SbV3[] mF = new SbV3[0];

	private int[] hint = new int[0];

	private SbV3[] fP = new SbV3[0];

	private SbV3[] fN = new SbV3[0];

	private SbV3[] uP = new SbV3[0];

	private SbV3[] uN = new SbV3[0];

	private SbV3[] d0 = new SbV3[0];

	private SbV3[] d1 = new SbV3[0];

	private bool[] isAct = new bool[0];

	private int[] act = new int[0];

	private int[] cand = new int[0];

	private int[] forced = new int[0];

	private int nActF;

	private float[] bGap = new float[0];

	private float[] aGap = new float[0];

	private SbV3[] bDir = new SbV3[0];

	private bool[] bUse = new bool[0];

	private int[] cpStart = new int[0];

	private int[] cpEnd = new int[0];

	private int[] cpRow = new int[0];

	private int[] actIdx = new int[0];

	private double[] cpVal = new double[0];

	private double[] blk = new double[0];

	private double[] wA = new double[0];

	private double[] dF = new double[0];

	private double[] wF = new double[0];

	private double[] lo = new double[0];

	private double[] bR = new double[0];

	private double[] dR = new double[0];

	private double[] sx = new double[0];

	private double[] sy = new double[0];

	private double[] sz = new double[0];

	private bool[] cFlag = new bool[0];

	private SbV3[] dLast = new SbV3[0];

	private bool lastValid;

	private bool needsLeft;

	private bool uNow;

	private SbV3[] o1 = new SbV3[0];

	private SbV3[] o2 = new SbV3[0];

	private bool oAny;

	private float dtNow;

	private SbV3[] fPrevF = new SbV3[0];

	private SbV3[] rbY = new SbV3[0];

	private SbV3[] rbV = new SbV3[0];

	private SbV3[] rbX = new SbV3[0];

	private bool[] movW = new bool[0];

	private bool rebLast;

	private bool rebCoarseLast;

	private SbV3[] coupleD = new SbV3[0];

	private float[] coupleW = new float[0];

	private float[] touch = new float[0];

	internal readonly float[] StageMs = new float[9];

	internal readonly float[] FineStageMs = new float[9];

	/// <summary>Debug cost line, ms of the last solve: the line needs' parts
	/// (refine, surface, objects, smoothing, merge), then the after stage's
	/// (couple weights, rebound, rise, object hold).</summary>
	internal readonly float[] SubMs = new float[9];

	internal int Touching;

	internal int FineTouching;

	internal float MaxDispMm;

	internal float FineMaxMm;

	internal float WorstShortMm;

	internal float StepMs;

	internal float FineMs;

	internal float CoarseMs;

	internal static bool Log;

	internal string LogText = "";

	internal static bool Trace;
    private readonly float[] traceBuf = new float[9216];

	private int traceN;

	private float[] colRows;

	private float[] colBox = new float[0];

	private int colN;

	private int[] colKeys;

	private SbContactPar par;

	private SbSurfaceSet.Query[] qs = new SbSurfaceSet.Query[0];

	private float[] maxW = new float[0];

	private bool[] anyW = new bool[0];

	private SbV3[] tDPre = new SbV3[0];

	private bool tPreOk;

	internal static float VolumeMaxMm = 15f;

	/// <summary>Where the rise around a touch ends, in its widths (Touch's
	/// rise width, SbContactParams.VolumeWidthMm) from the touch: whole up
	/// to the first, none from the second (VolumeTargets).</summary>
	internal static float RiseEndFrom = 1.5f;

	internal static float RiseEndTo = 2.5f;


	private float[] vSd = new float[0];

	private float[] vA = new float[0];

	private float[] vM = new float[0];

	private float[] vCap = new float[0];

	private float[] vZ = new float[0];

	private float[] vZT = new float[0];

	private float[] cAreaNow = new float[0];

	private float[] vP = new float[0];

	private float[] vO = new float[0];

	private float[] vAP = new float[0];

	private float[] vI;

	private float[] vLoc = new float[0];

	private float[] vNk = new float[0];

	private float[] vDist = new float[0];

	private int[] vAJ = new int[0];

	private SbV3[] vCp = new SbV3[0];

	private SbV3[] vCn = new SbV3[0];

	private bool[] vHit = new bool[0];

	private bool vHitFresh;

	/// <summary>A record of this solve is being written (SbVolume's
	/// softrec): keep the push as the stages leave it (RecordState).</summary>
	internal bool Rec;

	private SbV3[] recA = new SbV3[0];

	private SbV3[] recB = new SbV3[0];

	private float[] vRingLen;

	private int[] vQ = new int[0];

	private bool[] vInQ = new bool[0];

	private SbV3[] vX = new SbV3[0];

	private SbV3[] vXN = new SbV3[0];

	private SbV3[] vXp;

	private float[] rDep = new float[0];

	private float[] rNar = new float[0];

	private float[] rNarT = new float[0];

	private float[] rTgt = new float[0];

	private float[] rY = new float[0];

	private float[] rV = new float[0];

	private float[] cArea;

	private SbV3[] rVec = new SbV3[0];

	private int[] cnStart;

	private int[] cnList;

	private float cEdgeMm;

	private float fEdgeMm;

	private bool riseAny;

	private bool[] riseActW = new bool[0];

	private float[] riseMxW = new float[0];

	internal bool PullActive;

	private float[] rLim = new float[0];

	internal SbSurfaceSet Objects;

	internal static float ObjReachMm = 30f;

	internal static float ObjMaxPushMm = 150f;

	internal static float ObjSideCos = 0.3f;

	internal static float ObjBackCos = -0.3f;

	internal static float ObjFaceMinCos = -0.2f;

	internal static float ObjShownReachMm = 30f;

	internal static int ObjHoldPasses = 2;

	internal static bool HoldSpreadSmooth = true;

	internal static bool HoldSweepOnly = true;

	internal static float HoldPickBand = 0.05f;

	private byte[] oPick = new byte[0];

	private int[] oSwTri = new int[0];

	private OSweep[] oSw = new OSweep[0];

	private int oSwN;

	private bool oSwAll;

	private SbSurfaceSet oSwObj;

	private float oSwTiny;

	private bool[] oSwHit = new bool[0];

	private readonly Dictionary<int, int> oTagIx = new Dictionary<int, int>();

	private int[] oTagT = new int[0];

	private float[] oTagD = new float[0];

	private SbV3[] oTagC = new SbV3[0];

	private bool[] oTagUsed = new bool[0];

	private float[] oTagS = new float[0];

	private int[] oTagR = new int[0];

	private int[] oTagFirst = new int[0];

	private int[] oTagLast = new int[0];

	internal static float SweepAimIn = 0.05f;

	private float[] oPx = new float[0];

	private float[] oPy = new float[0];

	private float[] oPz = new float[0];

	private int[] oPStamp = new int[0];

	private int oPNow;

	internal static bool ObjSweepOn = true;

	internal static float ObjSweepCellMm = 8f;

	internal static float ObjRootMinMm = 10f;

	internal static int ObjSweepMaxTags = 8;

	internal SbV3 ObjRoot;

	internal static float ObjRootDepthMm = 60f;

	internal static int ObjSweepRechecks = 3;

	private SbV3 oSwRoot2;

	private SbV3 oSwAxis;

	private bool oSwRootOk;

	internal static float SweepFaceKeep = 0.05f;

	internal static float SweepFaceKeepMm = 1f;

	private float oSwKeepZ;

	private float[] oR = new float[0];

	private float[] oD0 = new float[0];

	private SbV3[] oX = new SbV3[0];

	private SbV3[] oXN = new SbV3[0];

	private SbV3[] oA = new SbV3[0];

	private SbV3[] oM = new SbV3[0];

	private SbV3[] oE = new SbV3[0];

	private SbV3[] oN = new SbV3[0];

	private SbV3[] oSide = new SbV3[0];

	private SbV3[] oKeep = new SbV3[0];

	private SbV3[] oV = new SbV3[0];

	private SbV3[] oT = new SbV3[0];

	private SbV3[] oC = new SbV3[0];

	private bool[] oHas = new bool[0];

	private bool[] oHeld = new bool[0];

	private bool[] oKeepOn = new bool[0];

	private bool[] oDom = new bool[0];

	private bool[] oIn = new bool[0];

	private bool objAny;

	private int[] oSideTag = new int[0];

	private int[] oHintN = new int[0];

	private int[] oHintH = new int[0];

	private int[] oList = new int[0];

	internal float ObjectHoldMaxMm;

	internal float ObjectMs;

	internal float ObjectMergeMs;

	internal float ObjectHoldMs;

	internal static float ObjBoxPadMm = 0.05f;

	private float[] oBx = new float[0];

	private int oBxN = -1;

	private int oBxStep;

	private int oBxAt = -1;

	private SbSurfaceSet oBxObj;

	private readonly Dictionary<int, int> oBxIx = new Dictionary<int, int>();

	private SbV3[] mSrc;

	private SbV3[] mDst;

	private Action<int, int, int> mBody;

	internal static float GripReachMm = 4f;

	internal static float GripFullMm = 2f;

	internal static float GripMaxSpeed = 1.2f;

	private SbV3[] gripG = new SbV3[0];

	private SbV3[] gripS = new SbV3[0];

	private SbV3[] gripLast = new SbV3[0];

	private SbV3[] gripSe = new SbV3[0];

	private bool gripPrevOk;

	private bool gripAny;

	private float[] colPrev = new float[0];

	private int[] colPrevKey = new int[0];

	private int colPrevN;

	private int[] gnStart;

	private int[] gnList;

	private float[] gnW;

	private double[] gnWs;

	private double[] gsx = new double[0];

	private double[] gsy = new double[0];

	private double[] gsz = new double[0];

	private int[] gripHeld = new int[0];

	private bool[] gripAnyW = new bool[0];

	private float gripSpreadBuilt = float.NaN;

	private float gripSpreadPend = float.NaN;

	private float gripSpreadWait;

	private float[] hmBox = new float[0];

	internal static float CoupleCover = 0.25f;

	internal static float CoupleNeedMm = 2f;

	internal static bool Colliders = true;

	internal int RefinedCount => nf;

	private void FirstLevel(SbV3[] P, SbV3[] N)
	{
		if (!firstCoarse || par == null)
		{
			rf.Positions(P, N, ns, nfs);
		}
		else
		{
			SbContactPar.For(par, ns, nfs, 256, delegate(int a0, int b0, int w)
			{
				rf.Positions(P, N, a0, b0);
			});
		}
	}

	private SbContactSoft(int n, int[] tri, double[] pos, SbV3[] nrm, bool[] border, ulong key, SbRefine rf, float[] borderMm, bool solveFirst)
	{
		ns = n;
		this.tri = tri;
		pos0 = pos;
		nrm0 = nrm;
		border0 = border;
		this.key = key;
		this.rf = rf;
		nf = rf?.N ?? n;
		nfs = nf;
		if (rf != null && solveFirst)
		{
			nfs = n;
			while (nfs < nf && rf.ParA[nfs - n] < n && rf.ParB[nfs - n] < n)
			{
				nfs++;
			}
		}
		firstCoarse = true;
		if (rf != null)
		{
			for (int i = n; i < nfs; i++)
			{
				if (rf.ParA[i - n] >= n || rf.ParB[i - n] >= n)
				{
					firstCoarse = false;
					break;
				}
			}
		}
		fBind = new SbV3[nf];
		phiI = new int[3 * nf];
		phiW = new float[3 * nf];
		hatDen = new float[n];
		fFade = new float[nf];
		fFree = new bool[nf];
	}

	internal static SbContactSoft Begin(SbV3[] bindPos, int n, int[] tri, float[] borderW, float bindPerMeter, float sign, SbRefine rf, bool? solveFirst = null)
	{
		double num = 1000.0 / (double)bindPerMeter;
		double[] array = new double[3 * n];
		SbV3[] array2 = new SbV3[n];
		bool[] array3 = new bool[n];
		float[] array4 = new float[n];
		for (int i = 0; i < n; i++)
		{
			array[3 * i] = (double)bindPos[i].x * num;
			array[3 * i + 1] = (double)bindPos[i].y * num;
			array[3 * i + 2] = (double)bindPos[i].z * num;
			array3[i] = borderW != null && i < borderW.Length && borderW[i] <= 1E-06f;
			array4[i] = ((borderW != null && i < borderW.Length) ? ((float)((double)borderW[i] * num)) : 100f);
		}
		for (int j = 0; j + 2 < tri.Length; j += 3)
		{
			int num2 = tri[j];
			int num3 = tri[j + 1];
			int num4 = tri[j + 2];
			SbV3 sbV = new SbV3((float)array[3 * num2], (float)array[3 * num2 + 1], (float)array[3 * num2 + 2]);
			SbV3 sbV2 = SbV3.Cross(new SbV3((float)array[3 * num3], (float)array[3 * num3 + 1], (float)array[3 * num3 + 2]) - sbV, new SbV3((float)array[3 * num4], (float)array[3 * num4 + 1], (float)array[3 * num4 + 2]) - sbV) * sign;
			array2[num2] += sbV2;
			array2[num3] += sbV2;
			array2[num4] += sbV2;
		}
		for (int k = 0; k < n; k++)
		{
			float num5 = (float)Math.Sqrt(array2[k].Sqr);
			array2[k] = ((num5 > 1E-12f) ? (array2[k] * (1f / num5)) : new SbV3(0f, 0f, 1f));
		}
		SbContactSoft sbContactSoft = new SbContactSoft(n, (int[])tri.Clone(), array, array2, array3, Key(array, tri, array3) ^ ((sign < 0f) ? 11400714819323198485uL : 0), rf, array4, solveFirst ?? SolveFirstLevel);
		sbContactSoft.PrepareFine(rf, bindPerMeter, array4);
		Thread thread = new Thread(sbContactSoft.BuildSafe);
		thread.IsBackground = true;
		thread.Name = "IsvratJelly contact soft";
		thread.Start();
		return sbContactSoft;
	}

	internal static void Prefetch(SbV3[] bindPos, int n, int[] tri, float[] borderW, float bindPerMeter, float sign)
	{
		double num = 1000.0 / (double)bindPerMeter;
		double[] array = new double[3 * n];
		bool[] array2 = new bool[n];
		for (int i = 0; i < n; i++)
		{
			array[3 * i] = (double)bindPos[i].x * num;
			array[3 * i + 1] = (double)bindPos[i].y * num;
			array[3 * i + 2] = (double)bindPos[i].z * num;
			array2[i] = borderW != null && i < borderW.Length && borderW[i] <= 1E-06f;
		}
		ulong num2 = Key(array, tri, array2) ^ ((sign < 0f) ? 11400714819323198485uL : 0);
		lock (cacheLock)
		{
			if (cache.ContainsKey(num2) || inflight.ContainsKey(num2))
			{
				return;
			}
		}
		Begin(bindPos, n, tri, borderW, bindPerMeter, sign, null, true);
	}

	private void BuildSafe()
	{
		Stopwatch stopwatch = Stopwatch.StartNew();
		try
		{
			Built value = null;
			string text = "";
			ManualResetEvent value2 = null;
			ManualResetEvent manualResetEvent = null;
			lock (cacheLock)
			{
				cache.TryGetValue(key, out value);
				if (value == null && !inflight.TryGetValue(key, out value2))
				{
					manualResetEvent = new ManualResetEvent(initialState: false);
					inflight[key] = manualResetEvent;
				}
			}
			if (value == null && value2 != null)
			{
				value2.WaitOne();
				lock (cacheLock)
				{
					cache.TryGetValue(key, out value);
				}
			}
			try
			{
				if (value != null)
				{
					text = " (cached)";
				}
				else
				{
					value = ReadDisk();
					if (value != null)
					{
						text = " (from disk)";
					}
					else
					{
						value = Build();
						WriteDisk(value);
						text = string.Format(CultureInfo.InvariantCulture, " (built: elements {0:F0}, factor {1:F0}, responses {2:F0} ms)", value.MsAsm, value.MsFactor, value.MsSolve);
					}
					lock (cacheLock)
					{
						if (cache.Count >= 6)
						{
							cache.Clear();
						}
						cache[key] = value;
					}
				}
			}
			finally
			{
				if (manualResetEvent != null)
				{
					lock (cacheLock)
					{
						inflight.Remove(key);
					}
					manualResetEvent.Set();
				}
			}
			FromCache = text.Length > 0 && !text.StartsWith(" (built");
			C = value.C;
			free = value.Free;
			thickMm = value.ThickMm;
			tanRef = value.TanRef;
			Dofs = value.Dofs;
			Profile = value.Profile;
			for (int i = 0; i < nf; i++)
			{
				fFree[i] = fFree[i] && ParentsFree(i);
			}
			FadeFromHeld();
			GripNeighbours(Cp.GripSpreadMm);
			BuildMs = stopwatch.Elapsed.TotalMilliseconds;
			Ready = true;
			Note = "soft: skin " + ns + ", refined " + nf + ", dofs " + Dofs + ", profile " + ((double)Profile / 1000000.0).ToString("F1") + " M, " + BuildMs.ToString("F0") + " ms" + text;
		}
		catch (Exception ex)
		{
			Failed = true;
			Note = "soft build failed: " + ex.Message;
		}
	}

	private string CachePath()
	{
		if (CacheDir != null)
		{
			return Path.Combine(CacheDir, "soft_" + key.ToString("x16") + ".bin");
		}
		return null;
	}

	private Built ReadDisk()
	{
		string text = CachePath();
		if (text == null)
		{
			return null;
		}
		Built result = null;
		try
		{
			if (!File.Exists(text))
			{
				return null;
			}
			using BinaryReader binaryReader = new BinaryReader(File.OpenRead(text));
			if (binaryReader.ReadInt64() != 3549758254890765645L || binaryReader.ReadInt32() != 1 || binaryReader.ReadUInt64() != key || binaryReader.ReadInt32() != ns)
			{
				return null;
			}
			Built built = new Built();
			built.Dofs = binaryReader.ReadInt32();
			built.Profile = binaryReader.ReadInt64();
			long num = (long)ns * (long)ns * 3;
			byte[] array = binaryReader.ReadBytes((int)(num * 4));
			if (array.Length != num * 4)
			{
				return null;
			}
			built.C = new float[num];
			Buffer.BlockCopy(array, 0, built.C, 0, array.Length);
			built.Free = new bool[ns];
			built.ThickMm = new float[ns];
			built.TanRef = new int[ns];
			for (int i = 0; i < ns; i++)
			{
				built.Free[i] = binaryReader.ReadBoolean();
				built.ThickMm[i] = binaryReader.ReadSingle();
				built.TanRef[i] = binaryReader.ReadInt32();
				if (built.TanRef[i] < -1 || built.TanRef[i] >= ns || float.IsNaN(built.ThickMm[i]) || float.IsInfinity(built.ThickMm[i]))
				{
					return null;
				}
			}
			if (binaryReader.ReadInt64() != 4921947666843585869L)
			{
				return null;
			}
			for (long num2 = 0L; num2 < num; num2++)
			{
				float f = built.C[num2];
				if (float.IsNaN(f) || float.IsInfinity(f))
				{
					return null;
				}
			}
			result = built;
		}
		catch
		{
			return null;
		}
		return result;
	}

	private void WriteDisk(Built b)
	{
		string text = CachePath();
		if (text == null || b == null || b.C == null)
		{
			return;
		}
		string text2 = null;
		try
		{
			Directory.CreateDirectory(CacheDir);
			text2 = text + "." + Environment.TickCount + "." + Thread.CurrentThread.ManagedThreadId + ".tmp";
			using (BinaryWriter binaryWriter = new BinaryWriter(File.Create(text2)))
			{
				binaryWriter.Write(3549758254890765645L);
				binaryWriter.Write(1);
				binaryWriter.Write(key);
				binaryWriter.Write(ns);
				binaryWriter.Write(b.Dofs);
				binaryWriter.Write(b.Profile);
				byte[] array = new byte[b.C.Length * 4];
				Buffer.BlockCopy(b.C, 0, array, 0, array.Length);
				binaryWriter.Write(array);
				for (int i = 0; i < ns; i++)
				{
					binaryWriter.Write(b.Free[i]);
					binaryWriter.Write(b.ThickMm[i]);
					binaryWriter.Write(b.TanRef[i]);
				}
				binaryWriter.Write(4921947666843585869L);
			}
			if (File.Exists(text))
			{
				File.Delete(text);
			}
			File.Move(text2, text);
			text2 = null;
			DirectoryInfo directoryInfo = new DirectoryInfo(CacheDir);
			FileInfo[] files = directoryInfo.GetFiles("soft_*.bin");
			if (files.Length > CacheFiles)
			{
				Array.Sort(files, (FileInfo x, FileInfo y) => y.LastWriteTimeUtc.CompareTo(x.LastWriteTimeUtc));
				for (int j = CacheFiles; j < files.Length; j++)
				{
					try
					{
						files[j].Delete();
					}
					catch
					{
					}
				}
			}
			FileInfo[] files2 = directoryInfo.GetFiles("soft_*.tmp");
			foreach (FileInfo fileInfo in files2)
			{
				try
				{
					if ((DateTime.UtcNow - fileInfo.LastWriteTimeUtc).TotalMinutes > 1.0)
					{
						fileInfo.Delete();
					}
				}
				catch
				{
				}
			}
		}
		catch
		{
		}
		if (text2 == null)
		{
			return;
		}
		try
		{
			File.Delete(text2);
		}
		catch
		{
		}
	}

	private bool ParentsFree(int k)
	{
		for (int i = 0; i < 3; i++)
		{
			if (phiW[3 * k + i] > 0.0001f && !free[phiI[3 * k + i]])
			{
				return false;
			}
		}
		return true;
	}

	private static ulong Key(double[] pos, int[] tri, bool[] bd)
	{
		ulong h = 1469598103934665603uL;
		Action<long> action = delegate(long v)
		{
			h ^= (ulong)v;
			h *= 1099511628211uL;
		};
		action(1L);
		action(pos.Length);
		foreach (double num in pos)
		{
			action((long)Math.Round(num * 100.0));
		}
		foreach (int num2 in tri)
		{
			action(num2);
		}
		foreach (bool flag in bd)
		{
			action(flag ? 1 : 0);
		}
		action(Layers);
		action(BitConverter.DoubleToInt64Bits(SkinMm));
		action(BitConverter.DoubleToInt64Bits(Grade));
		action(BitConverter.DoubleToInt64Bits(ThinMm));
		action(BitConverter.DoubleToInt64Bits(SkinMu));
		action(BitConverter.DoubleToInt64Bits(Bulk));
		action(BitConverter.DoubleToInt64Bits(BaseKn));
		action(BitConverter.DoubleToInt64Bits(BaseKt));
		action(BaseFilm ? 1 : 0);
		return h;
	}

	private void PrepareFine(SbRefine r, float bpm, float[] borderMm)
	{
		float num = 1000f / bpm;
		int num2 = ns;
		for (int i = 0; i < num2; i++)
		{
			fBind[i] = new SbV3((float)pos0[3 * i], (float)pos0[3 * i + 1], (float)pos0[3 * i + 2]);
			phiI[3 * i] = i;
			phiW[3 * i] = 1f;
			phiI[3 * i + 1] = (phiI[3 * i + 2] = i);
		}
		if (r != null)
		{
			for (int j = num2; j < nf; j++)
			{
				fBind[j] = r.Bind[j] * num;
				int num3 = r.ParA[j - num2];
				int num4 = r.ParB[j - num2];
				int[] array = new int[6];
				float[] array2 = new float[6];
				int c = 0;
				for (int k = 0; k < 3; k++)
				{
					Merge(array, array2, ref c, phiI[3 * num3 + k], 0.5f * phiW[3 * num3 + k]);
					Merge(array, array2, ref c, phiI[3 * num4 + k], 0.5f * phiW[3 * num4 + k]);
				}
				for (int l = 0; l < 3; l++)
				{
					int num5 = -1;
					for (int m = 0; m < c; m++)
					{
						if (array2[m] > 0f && (num5 < 0 || array2[m] > array2[num5]))
						{
							num5 = m;
						}
					}
					if (num5 < 0)
					{
						phiI[3 * j + l] = phiI[3 * j];
						phiW[3 * j + l] = 0f;
					}
					else
					{
						phiI[3 * j + l] = array[num5];
						phiW[3 * j + l] = array2[num5];
						array2[num5] = 0f;
					}
				}
				float num6 = phiW[3 * j] + phiW[3 * j + 1] + phiW[3 * j + 2];
				if (num6 > 0f)
				{
					for (int n = 0; n < 3; n++)
					{
						phiW[3 * j + n] /= num6;
					}
				}
			}
		}
		for (int num7 = 0; num7 < nfs; num7++)
		{
			for (int num8 = 0; num8 < 3; num8++)
			{
				hatDen[phiI[3 * num7 + num8]] += phiW[3 * num7 + num8];
			}
		}
		hatStart = new int[num2 + 1];
		for (int num9 = 0; num9 < nfs; num9++)
		{
			for (int num10 = 0; num10 < 3; num10++)
			{
				if (phiW[3 * num9 + num10] > 0f)
				{
					hatStart[phiI[3 * num9 + num10] + 1]++;
				}
			}
		}
		for (int num11 = 0; num11 < num2; num11++)
		{
			hatStart[num11 + 1] += hatStart[num11];
		}
		hatList = new int[hatStart[num2]];
		int[] array3 = (int[])hatStart.Clone();
		for (int num12 = 0; num12 < nfs; num12++)
		{
			for (int num13 = 0; num13 < 3; num13++)
			{
				if (phiW[3 * num12 + num13] > 0f)
				{
					hatList[array3[phiI[3 * num12 + num13]]++] = num12;
				}
			}
		}
		for (int num14 = 0; num14 < nf; num14++)
		{
			float num15 = 0f;
			for (int num16 = 0; num16 < 3; num16++)
			{
				num15 += phiW[3 * num14 + num16] * borderMm[phiI[3 * num14 + num16]];
			}
			float num17 = Math.Min(1f, Math.Max(0f, num15 / BorderFadeMm));
			fFade[num14] = num17 * num17 * (3f - 2f * num17);
			fFree[num14] = fFade[num14] > 0.1f;
		}
		Grid(Cp.FineRhoMm * WidthScale, FineCut);
		List<int>[] array4 = new List<int>[nf];
		for (int num18 = 0; num18 < nf; num18++)
		{
			array4[num18] = new List<int>(8);
		}
		int[] array5 = ((r != null) ? r.Tri : tri);
		for (int num19 = 0; num19 + 2 < array5.Length; num19 += 3)
		{
			for (int num20 = 0; num20 < 3; num20++)
			{
				int num21 = array5[num19 + num20];
				int num22 = array5[num19 + (num20 + 1) % 3];
				if (num21 == num22)
				{
					continue;
				}
				if (num21 >= nfs && num22 < nfs)
				{
					int num23 = num21;
					num21 = num22;
					num22 = num23;
				}
				if (num21 < nfs && num22 >= nfs)
				{
					num22 = ((r.ParA[num22 - num2] == num21) ? r.ParB[num22 - num2] : ((r.ParB[num22 - num2] == num21) ? r.ParA[num22 - num2] : (-1)));
					if (num22 < 0 || num22 >= nfs)
					{
						continue;
					}
				}
				else if (num21 >= nfs || num22 >= nfs)
				{
					continue;
				}
				if (!array4[num21].Contains(num22))
				{
					array4[num21].Add(num22);
				}
				if (!array4[num22].Contains(num21))
				{
					array4[num22].Add(num21);
				}
			}
		}
		ringStart = new int[nf + 1];
		for (int num24 = 0; num24 < nf; num24++)
		{
			ringStart[num24 + 1] = ringStart[num24] + array4[num24].Count;
		}
		ringList = new int[ringStart[nf]];
		for (int num25 = 0; num25 < nf; num25++)
		{
			array4[num25].CopyTo(ringList, ringStart[num25]);
		}
		needT = new float[nf];
	}

	private static bool GridFin(SbV3 v)
	{
		if (!float.IsNaN(v.x) && !float.IsInfinity(v.x) && !float.IsNaN(v.y) && !float.IsInfinity(v.y) && !float.IsNaN(v.z))
		{
			return !float.IsInfinity(v.z);
		}
		return false;
	}

	private void Grid(float rhoMm, float cutK)
	{
		gridDone = false;
		float num = cutK * rhoMm;
		SbV3 v = fBind[0];
		SbV3 v2 = fBind[0];
		for (int i = 1; i < nfs; i++)
		{
			v = new SbV3(Math.Min(v.x, fBind[i].x), Math.Min(v.y, fBind[i].y), Math.Min(v.z, fBind[i].z));
			v2 = new SbV3(Math.Max(v2.x, fBind[i].x), Math.Max(v2.y, fBind[i].y), Math.Max(v2.z, fBind[i].z));
		}
		if (!GridFin(v) || !GridFin(v2) || !(num > 0f) || !(num < 1E+30f))
		{
			throw new InvalidOperationException("contact: the skin's bind places are not finite");
		}
		while ((Math.Floor((v2.x - v.x) / num) + 2.0) * (Math.Floor((v2.y - v.y) / num) + 2.0) * (Math.Floor((v2.z - v.z) / num) + 2.0) > 2097152.0)
		{
			num *= 2f;
		}
		int num2 = (int)((v2.x - v.x) / num) + 1;
		int num3 = (int)((v2.y - v.y) / num) + 1;
		int num4 = (int)((v2.z - v.z) / num) + 1;
		int num5 = num2 * num3 * num4;
		int[] array = new int[num5 + 1];
		int[] array2 = new int[nfs];
		int[] array3 = new int[num5 + 1];
		int[][] array4 = new int[nf][];
		double[][] array5 = new double[nf][];
		gCell = num;
		gOrg = v;
		gx = num2;
		gy = num3;
		gz = num4;
		gCells = num5;
		gStart = array;
		gList = array2;
		for (int j = 0; j < nfs; j++)
		{
			gStart[Cell(fBind[j]) + 1]++;
		}
		for (int k = 0; k < gCells; k++)
		{
			gStart[k + 1] += gStart[k];
		}
		Array.Copy(gStart, array3, num5 + 1);
		for (int l = 0; l < nfs; l++)
		{
			gList[array3[Cell(fBind[l])]++] = l;
		}
		nbI = array4;
		nbK = array5;
		gridRho = rhoMm;
		gridCut = cutK;
		gridDone = true;
	}

	private void FadeFromHeld()
	{
		rFade = null;
		if (!HeldFade || ringStart == null || ringList == null || ringStart.Length < nfs + 1)
		{
			return;
		}
		float[] array = new float[nf];
		SbMinHeap sbMinHeap = new SbMinHeap(nfs);
		bool flag = false;
		for (int i = 0; i < nf; i++)
		{
			array[i] = float.MaxValue;
		}
		for (int j = 0; j < nfs; j++)
		{
			if (!fFree[j] && fFade[j] > 0.1f)
			{
				array[j] = 0f;
				sbMinHeap.Push(j, 0f);
				flag = true;
			}
		}
		if (!flag)
		{
			return;
		}
		int i2;
		float k;
		while (sbMinHeap.Pop(out i2, out k))
		{
			if (k > array[i2])
			{
				continue;
			}
			for (int l = ringStart[i2]; l < ringStart[i2 + 1]; l++)
			{
				int num = ringList[l];
				if (num >= 0 && num < nfs)
				{
					float num2 = k + (float)Math.Sqrt((fBind[num] - fBind[i2]).Sqr);
					if (num2 < array[num])
					{
						array[num] = num2;
						sbMinHeap.Push(num, num2);
					}
				}
			}
		}
		if (rf != null)
		{
			for (int m = Math.Max(nfs, rf.N0); m < nf; m++)
			{
				int num3 = rf.ParA[m - rf.N0];
				int num4 = rf.ParB[m - rf.N0];
				if (array[num3] < float.MaxValue && array[num4] < float.MaxValue)
				{
					array[m] = 0.5f * (array[num3] + array[num4]);
				}
			}
		}
		float[] array2 = (float[])fFade.Clone();
		for (int n = 0; n < nf; n++)
		{
			if (array[n] < float.MaxValue)
			{
				float num5 = Math.Min(1f, Math.Max(0f, array[n] / BorderFadeMm));
				float num6 = num5 * num5 * (3f - 2f * num5);
				if (num6 < array2[n])
				{
					array2[n] = num6;
				}
			}
		}
		rFade = array2;
	}

	private static void Merge(int[] ids, float[] ws, ref int c, int id, float w)
	{
		if (w <= 0f)
		{
			return;
		}
		for (int i = 0; i < c; i++)
		{
			if (ids[i] == id)
			{
				ws[i] += w;
				return;
			}
		}
		ids[c] = id;
		ws[c] = w;
		c++;
	}

	private int Cell(SbV3 p)
	{
		int num = Math.Min(gx - 1, Math.Max(0, (int)((p.x - gOrg.x) / gCell)));
		int num2 = Math.Min(gy - 1, Math.Max(0, (int)((p.y - gOrg.y) / gCell)));
		return (Math.Min(gz - 1, Math.Max(0, (int)((p.z - gOrg.z) / gCell))) * gy + num2) * gx + num;
	}

	private void Neighbours(int k)
	{
		if (nbI[k] != null)
		{
			return;
		}
		float num2 = gridRho;
		float num3 = gridCut * num2;
		float num4 = num3 * num3;
		float num5 = Math.Min(2.5f * num2, 0.8f * num3);
		SbV3 sbV = fBind[k];
		int num6 = Math.Min(gx - 1, Math.Max(0, (int)((sbV.x - gOrg.x) / gCell)));
		int num7 = Math.Min(gy - 1, Math.Max(0, (int)((sbV.y - gOrg.y) / gCell)));
		int num8 = Math.Min(gz - 1, Math.Max(0, (int)((sbV.z - gOrg.z) / gCell)));
		List<int> list = new List<int>(256);
		List<double> list2 = new List<double>(256);
		for (int i = Math.Max(0, num8 - 1); i <= Math.Min(gz - 1, num8 + 1); i++)
		{
			for (int j = Math.Max(0, num7 - 1); j <= Math.Min(gy - 1, num7 + 1); j++)
			{
				for (int l = Math.Max(0, num6 - 1); l <= Math.Min(gx - 1, num6 + 1); l++)
				{
					int num9 = (i * gy + j) * gx + l;
					for (int m = gStart[num9]; m < gStart[num9 + 1]; m++)
					{
						int num10 = gList[m];
						float sqr = (fBind[num10] - sbV).Sqr;
						if (!(sqr >= num4))
						{
							float num11 = (float)Math.Sqrt(sqr);
							float num12 = (float)Math.Exp((0f - num11) / num2);
							if (num11 > num5)
							{
								float num13 = (num11 - num5) / (num3 - num5);
								num12 *= 1f - num13 * num13 * (3f - 2f * num13);
							}
							num12 *= fFade[num10] * fFade[k];
							if (!(num12 < 0.0001f))
							{
								list.Add(num10);
								list2.Add(num12);
							}
						}
					}
				}
			}
		}
		int[] array4 = list.ToArray();
		double[] array5 = list2.ToArray();
		Array.Sort(array4, array5);
		nbK[k] = array5;
		nbI[k] = array4;
	}

	private Built Build()
	{
		int i = ns;
		int num = Math.Max(2, Layers);
		Built built = new Built();
		Stopwatch stopwatch = Stopwatch.StartNew();
		bool[] array = (bool[])border0.Clone();
		Dictionary<long, int> dictionary = new Dictionary<long, int>();
		for (int j = 0; j + 2 < tri.Length; j += 3)
		{
			for (int k = 0; k < 3; k++)
			{
				int num2 = tri[j + k];
				int num3 = tri[j + (k + 1) % 3];
				if (num2 != num3)
				{
					long num4 = (long)Math.Min(num2, num3) * (long)i + Math.Max(num2, num3);
					dictionary.TryGetValue(num4, out var value);
					dictionary[num4] = value + 1;
				}
			}
		}
		List<int>[] array2 = new List<int>[i];
		for (int l = 0; l < i; l++)
		{
			array2[l] = new List<int>(8);
		}
		foreach (KeyValuePair<long, int> item2 in dictionary)
		{
			int num5 = (int)(item2.Key / i);
			int num6 = (int)(item2.Key % i);
			array2[num5].Add(num6);
			array2[num6].Add(num5);
			if (item2.Value == 1)
			{
				array[num5] = (array[num6] = true);
			}
		}
		for (int m = 0; m < i; m++)
		{
			if (array2[m].Count == 0)
			{
				array[m] = true;
			}
		}
		double[] array3 = (double[])pos0.Clone();
		Harmonic(array3, array2, array);
		float[] array4 = new float[i];
		bool[] array5 = new bool[i];
		double[] array6 = new double[3 * i];
		for (int n = 0; n < i; n++)
		{
			double num7 = array3[3 * n] - pos0[3 * n];
			double num8 = array3[3 * n + 1] - pos0[3 * n + 1];
			double num9 = array3[3 * n + 2] - pos0[3 * n + 2];
			double num10 = Math.Sqrt(num7 * num7 + num8 * num8 + num9 * num9);
			array4[n] = (float)num10;
			array5[n] = !array[n] && num10 >= (double)ThinMm;
			if (num10 > 1E-09)
			{
				array6[3 * n] = num7 / num10;
				array6[3 * n + 1] = num8 / num10;
				array6[3 * n + 2] = num9 / num10;
			}
			else
			{
				array6[3 * n] = 0f - nrm0[n].x;
				array6[3 * n + 1] = 0f - nrm0[n].y;
				array6[3 * n + 2] = 0f - nrm0[n].z;
			}
		}
		built.ThickMm = array4;
		built.Free = array5;
		int num11 = i * (num + 1);
		double[] array7 = new double[3 * num11];
		for (int num12 = 0; num12 < i; num12++)
		{
			double num13 = array4[num12];
			double num14 = Math.Min(SkinMm, 0.25 * num13);
			array7[3 * num12] = pos0[3 * num12];
			array7[3 * num12 + 1] = pos0[3 * num12 + 1];
			array7[3 * num12 + 2] = pos0[3 * num12 + 2];
			for (int num15 = 1; num15 <= num; num15++)
			{
				double num16 = num14 + (num13 - num14) * Math.Pow((double)(num15 - 1) / (double)(num - 1), Grade);
				int num17 = num15 * i + num12;
				array7[3 * num17] = pos0[3 * num12] + array6[3 * num12] * num16;
				array7[3 * num17 + 1] = pos0[3 * num12 + 1] + array6[3 * num12 + 1] * num16;
				array7[3 * num17 + 2] = pos0[3 * num12 + 2] + array6[3 * num12 + 2] * num16;
			}
		}
		bool[] array8 = new bool[num11];
		for (int num18 = 0; num18 < num11; num18++)
		{
			array8[num18] = array5[num18 % i];
		}
		List<int> list = new List<int>();
		List<int> list2 = new List<int>();
		int num19 = 0;
		for (int num20 = 0; num20 + 2 < tri.Length; num20 += 3)
		{
			int num21 = tri[num20];
			int num22 = tri[num20 + 1];
			int num23 = tri[num20 + 2];
			if (num21 == num22 || num22 == num23 || num21 == num23)
			{
				continue;
			}
			int num24 = Math.Min(num21, Math.Min(num22, num23));
			int num25 = Math.Max(num21, Math.Max(num22, num23));
			int num26 = num21 + num22 + num23 - num24 - num25;
			for (int num27 = 0; num27 < num; num27++)
			{
				int num28 = num27 * i;
				int num29 = (num27 + 1) * i;
				list.Add(num28 + num24);
				list.Add(num28 + num26);
				list.Add(num28 + num25);
				list.Add(num29 + num24);
				list.Add(num28 + num26);
				list.Add(num28 + num25);
				list.Add(num29 + num24);
				list.Add(num29 + num26);
				list.Add(num28 + num25);
				list.Add(num29 + num24);
				list.Add(num29 + num26);
				list.Add(num29 + num25);
				for (int num30 = 0; num30 < 3; num30++)
				{
					list2.Add(num27);
				}
				num19++;
			}
		}
		int count = list2.Count;
		int[] array9 = list.ToArray();
		List<int> list3 = Rcm(num11, array8, array9);
		int[] dofOf = new int[num11];
		int num31 = 0;
		for (int num32 = 0; num32 < num11; num32++)
		{
			dofOf[num32] = -1;
		}
		foreach (int item3 in list3)
		{
			dofOf[item3] = 3 * num31++;
		}
		int ndof = 3 * num31;
		built.Dofs = ndof;
		if (ndof == 0)
		{
			throw new InvalidOperationException("no free flesh");
		}
		int[] first = new int[ndof];
		for (int num33 = 0; num33 < ndof; num33++)
		{
			first[num33] = num33;
		}
		int[] array10 = new int[6];
		for (int num34 = 0; num34 < count; num34++)
		{
			TouchProfile(first, dofOf, array9, 4 * num34, 4);
		}
		for (int num35 = 0; num35 < num19; num35++)
		{
			int num36 = 3 * num35;
			int cnt = 0;
			HashSet<int> hashSet = new HashSet<int>();
			for (int num37 = 0; num37 < 3; num37++)
			{
				for (int num38 = 0; num38 < 4; num38++)
				{
					int num39 = array9[4 * (num36 + num37) + num38];
					if (hashSet.Add(num39))
					{
						array10[cnt++] = num39;
					}
				}
			}
			TouchProfileNodes(first, dofOf, array10, cnt);
		}
		long[] rowStart = new long[ndof + 1];
		for (int num40 = 0; num40 < ndof; num40++)
		{
			rowStart[num40 + 1] = rowStart[num40] + (num40 - first[num40] + 1);
		}
		built.Profile = rowStart[ndof];
		if (built.Profile > 25000000)
		{
			throw new InvalidOperationException("profile too large: " + built.Profile);
		}
		double[] A = new double[built.Profile];
		double[] array11 = new double[count];
		List<double> list4 = new List<double>(count);
		for (int num41 = 0; num41 < count; num41++)
		{
			array11[num41] = TetVol(array7, array9, num41);
			list4.Add(Math.Abs(array11[num41]));
		}
		list4.Sort();
		double num42 = 0.0001 * ((list4.Count > 0) ? list4[list4.Count / 2] : 1.0);
		double[] array12 = new double[12];
		double[] array13 = new double[144];
		for (int num43 = 0; num43 < count; num43++)
		{
			if (Math.Abs(array11[num43]) <= num42 || !Gradients(array7, array9, num43, array12))
			{
				continue;
			}
			double num44 = ((list2[num43] == 0) ? SkinMu : 1f);
			double num45 = -2.0 / 3.0 * num44;
			double num46 = Math.Abs(array11[num43]);
			for (int num47 = 0; num47 < 4; num47++)
			{
				for (int num48 = 0; num48 < 4; num48++)
				{
					double num49 = array12[3 * num47] * array12[3 * num48] + array12[3 * num47 + 1] * array12[3 * num48 + 1] + array12[3 * num47 + 2] * array12[3 * num48 + 2];
					for (int num50 = 0; num50 < 3; num50++)
					{
						for (int num51 = 0; num51 < 3; num51++)
						{
							array13[(3 * num47 + num50) * 12 + 3 * num48 + num51] = num46 * (((num50 == num51) ? (num44 * num49) : 0.0) + num44 * array12[3 * num47 + num51] * array12[3 * num48 + num50] + num45 * array12[3 * num47 + num50] * array12[3 * num48 + num51]);
						}
					}
				}
			}
			AddBlock(A, rowStart, first, dofOf, array9, 4 * num43, 4, array13);
		}
		double[] array14 = new double[18];
		double[] array15 = new double[324];
		int[] array16 = new int[6];
		for (int num52 = 0; num52 < num19; num52++)
		{
			int num53 = 0;
			Array.Clear(array14, 0, 18);
			double num54 = 0.0;
			for (int num55 = 0; num55 < 3; num55++)
			{
				int num56 = 3 * num52 + num55;
				num54 += array11[num56];
				VolGrad(array7, array9, num56, array12);
				for (int num57 = 0; num57 < 4; num57++)
				{
					int num58 = array9[4 * num56 + num57];
					int num59 = -1;
					for (int num60 = 0; num60 < num53; num60++)
					{
						if (array16[num60] == num58)
						{
							num59 = num60;
						}
					}
					if (num59 < 0)
					{
						num59 = num53;
						array16[num53++] = num58;
					}
					array14[3 * num59] += array12[3 * num57];
					array14[3 * num59 + 1] += array12[3 * num57 + 1];
					array14[3 * num59 + 2] += array12[3 * num57 + 2];
				}
			}
			double num61 = Math.Abs(num54);
			if (num61 <= 3.0 * num42)
			{
				continue;
			}
			double num62 = (double)Bulk / num61;
			for (int num63 = 0; num63 < 3 * num53; num63++)
			{
				for (int num64 = 0; num64 < 3 * num53; num64++)
				{
					array15[num63 * 18 + num64] = num62 * array14[num63] * array14[num64];
				}
			}
			AddBlockNodes(A, rowStart, first, dofOf, array16, num53, array15, 18);
		}
		double[] array17 = null;
		if (BaseFilm)
		{
			array17 = new double[3 * i];
			for (int num65 = 0; num65 + 2 < tri.Length; num65 += 3)
			{
				int num66 = tri[num65];
				int num67 = tri[num65 + 1];
				int num68 = tri[num65 + 2];
				if (num66 != num67 && num67 != num68 && num66 != num68)
				{
					double num69 = array3[3 * num67] - array3[3 * num66];
					double num70 = array3[3 * num67 + 1] - array3[3 * num66 + 1];
					double num71 = array3[3 * num67 + 2] - array3[3 * num66 + 2];
					double num72 = array3[3 * num68] - array3[3 * num66];
					double num73 = array3[3 * num68 + 1] - array3[3 * num66 + 1];
					double num74 = array3[3 * num68 + 2] - array3[3 * num66 + 2];
					double num75 = num70 * num74 - num71 * num73;
					double num76 = num71 * num72 - num69 * num74;
					double num77 = num69 * num73 - num70 * num72;
					int[] array18 = new int[3] { num66, num67, num68 };
					foreach (int num79 in array18)
					{
						array17[3 * num79] += num75;
						array17[3 * num79 + 1] += num76;
						array17[3 * num79 + 2] += num77;
					}
				}
			}
		}
		for (int num80 = 0; num80 < i; num80++)
		{
			if (!array5[num80])
			{
				continue;
			}
			int num81 = num * i + num80;
			int num82 = dofOf[num81];
			if (num82 < 0)
			{
				continue;
			}
			double num83 = array6[3 * num80];
			double num84 = array6[3 * num80 + 1];
			double num85 = array6[3 * num80 + 2];
			if (array17 != null)
			{
				double num86 = array17[3 * num80];
				double num87 = array17[3 * num80 + 1];
				double num88 = array17[3 * num80 + 2];
				double num89 = Math.Sqrt(num86 * num86 + num87 * num87 + num88 * num88);
				if (num89 > 1E-12)
				{
					num83 = num86 / num89;
					num84 = num87 / num89;
					num85 = num88 / num89;
				}
			}
			double[] array19 = new double[3] { num83, num84, num85 };
			for (int num90 = 0; num90 < 3; num90++)
			{
				for (int num91 = 0; num91 <= num90; num91++)
				{
					A[rowStart[num82 + num90] + (num82 + num91 - first[num82 + num90])] += (double)BaseKn * array19[num90] * array19[num91] + (double)BaseKt * ((double)((num90 == num91) ? 1 : 0) - array19[num90] * array19[num91]);
				}
			}
		}
		built.MsAsm = stopwatch.Elapsed.TotalMilliseconds;
		try
		{
			int[] array20 = new int[ndof];
			for (int num92 = 0; num92 < ndof; num92++)
			{
				array20[num92] = -1;
			}
			for (int num93 = 0; num93 < ndof; num93++)
			{
				if (num93 > array20[first[num93]])
				{
					array20[first[num93]] = num93;
				}
			}
			for (int num94 = 1; num94 < ndof; num94++)
			{
				if (array20[num94 - 1] > array20[num94])
				{
					array20[num94] = array20[num94 - 1];
				}
			}
			int num95 = ((Threads > 0) ? Threads : Math.Max(1, Math.Min(6, Environment.ProcessorCount / 3)));
			Exception ferr = null;
			long fnext = 0L;
			for (int num96 = 0; num96 < ndof; num96 += 48)
			{
				int num97 = Math.Min(ndof, num96 + 48);
				for (int num98 = num96; num98 < num97; num98++)
				{
					FR(A, rowStart, first, num98, Math.Max(first[num98], num96), num98 + 1);
				}
				int num99 = num97;
				int r1 = array20[num97 - 1] + 1;
				if (r1 <= num99)
				{
					continue;
				}
				int jj0 = num96;
				int jj1 = num97;
				if (r1 - num99 < 64 || num95 <= 1)
				{
					for (int num100 = num99; num100 < r1; num100++)
					{
						FR(A, rowStart, first, num100, Math.Max(first[num100], jj0), jj1);
					}
					continue;
				}
				fnext = num99 - 1;
				int left = num95 - 1;
				ManualResetEvent done = new ManualResetEvent(initialState: false);
				WaitCallback callBack = delegate
				{
					try
					{
						while (true)
						{
							long num144 = Interlocked.Increment(ref fnext);
							if (num144 >= r1 || ferr != null)
							{
								break;
							}
							FR(A, rowStart, first, (int)num144, Math.Max(first[num144], jj0), jj1);
						}
					}
					catch (Exception ex3)
					{
						ferr = ex3;
					}
					finally
					{
						if (Interlocked.Decrement(ref left) == 0)
						{
							done.Set();
						}
					}
				};
				int num101 = 0;
				try
				{
					for (int num102 = 0; num102 < num95 - 1; num102++)
					{
						ThreadPool.QueueUserWorkItem(callBack);
						num101++;
					}
					try
					{
						while (true)
						{
							long num103 = Interlocked.Increment(ref fnext);
							if (num103 < r1 && ferr == null)
							{
								FR(A, rowStart, first, (int)num103, Math.Max(first[num103], jj0), jj1);
								continue;
							}
							break;
						}
					}
					catch (Exception ex)
					{
						ferr = ex;
					}
				}
				finally
				{
					int num104 = num95 - 1 - num101;
					if (num104 > 0 && Interlocked.Add(ref left, -num104) == 0)
					{
						done.Set();
					}
					done.WaitOne();
					done.Close();
				}
				if (ferr != null)
				{
					throw ferr;
				}
			}
			built.MsFactor = stopwatch.Elapsed.TotalMilliseconds - built.MsAsm;
			int[] array21 = new int[i];
			double[] fr = new double[9 * i];
			for (int num105 = 0; num105 < i; num105++)
			{
				array21[num105] = ((array2[num105].Count > 0) ? array2[num105][0] : (-1));
				SbV3 n2 = nrm0[num105];
				SbV3 sbV = new SbV3((float)pos0[3 * num105], (float)pos0[3 * num105 + 1], (float)pos0[3 * num105 + 2]);
				Frame(n2, sbV, (array21[num105] >= 0) ? new SbV3((float)pos0[3 * array21[num105]], (float)pos0[3 * array21[num105] + 1], (float)pos0[3 * array21[num105] + 2]) : sbV, out var a, out var a2);
				fr[9 * num105] = 0f - n2.x;
				fr[9 * num105 + 1] = 0f - n2.y;
				fr[9 * num105 + 2] = 0f - n2.z;
				fr[9 * num105 + 3] = a.x;
				fr[9 * num105 + 4] = a.y;
				fr[9 * num105 + 5] = a.z;
				fr[9 * num105 + 6] = a2.x;
				fr[9 * num105 + 7] = a2.y;
				fr[9 * num105 + 8] = a2.z;
			}
			built.TanRef = array21;
			float[] Cm = new float[(long)i * (long)i * 3];
			built.C = Cm;
			int B = Math.Max(1, SolveBlock);
			List<int> src = new List<int>();
			for (int num106 = 0; num106 < i; num106++)
			{
				if (array5[num106] && dofOf[num106] >= 0)
				{
					src.Add(num106);
				}
			}
			src.Sort((int x, int y) => dofOf[x].CompareTo(dofOf[y]));
			int blocks = (src.Count + B - 1) / B;
			int next = -1;
			Exception fail = null;
			int num107 = ((Threads > 0) ? Threads : Math.Max(1, Math.Min(6, Environment.ProcessorCount / 3)));
			int[] arg = src.ToArray();
			ThreadStart threadStart = delegate
			{
				try
				{
					double[] array22 = new double[ndof * B];
					while (true)
					{
						int num109 = Interlocked.Increment(ref next);
						if (num109 >= blocks || fail != null)
						{
							break;
						}
						int num110 = num109 * B;
						int num111 = Math.Min(B, src.Count - num110);
						Array.Clear(array22, 0, array22.Length);
						int num112 = int.MaxValue;
						for (int num113 = 0; num113 < num111; num113++)
						{
							int num114 = src[num110 + num113];
							int num115 = dofOf[num114];
							array22[num115 * B + num113] = fr[9 * num114];
							array22[(num115 + 1) * B + num113] = fr[9 * num114 + 1];
							array22[(num115 + 2) * B + num113] = fr[9 * num114 + 2];
							if (num115 < num112)
							{
								num112 = num115;
							}
						}
						if (B == 16 && num111 == 16)
						{
							Solve16(A, rowStart, first, array22, num112, ndof);
						}
						else
						{
							for (int num116 = num112; num116 < ndof; num116++)
							{
								int num117 = Math.Max(first[num116], num112);
								long num118 = rowStart[num116] - first[num116];
								int num119 = num116 * B;
								for (int num120 = num117; num120 < num116; num120++)
								{
									double num121 = A[num118 + num120];
									if (num121 != 0.0)
									{
										int num122 = num120 * B;
										for (int num123 = 0; num123 < num111; num123++)
										{
											array22[num119 + num123] -= num121 * array22[num122 + num123];
										}
									}
								}
								double num124 = 1.0 / A[num118 + num116];
								for (int num125 = 0; num125 < num111; num125++)
								{
									array22[num119 + num125] *= num124;
								}
							}
							for (int num126 = ndof - 1; num126 >= 0; num126--)
							{
								int num127 = first[num126];
								long num128 = rowStart[num126] - num127;
								int num129 = num126 * B;
								double num130 = 1.0 / A[num128 + num126];
								for (int num131 = 0; num131 < num111; num131++)
								{
									array22[num129 + num131] *= num130;
								}
								for (int num132 = num127; num132 < num126; num132++)
								{
									double num133 = A[num128 + num132];
									if (num133 != 0.0)
									{
										int num134 = num132 * B;
										for (int num135 = 0; num135 < num111; num135++)
										{
											array22[num134 + num135] -= num133 * array22[num129 + num135];
										}
									}
								}
							}
						}
						for (int num136 = 0; num136 < num111; num136++)
						{
							int num137 = src[num110 + num136];
							for (int num138 = 0; num138 < i; num138++)
							{
								int num139 = dofOf[num138];
								if (num139 >= 0)
								{
									double num140 = array22[num139 * B + num136];
									double num141 = array22[(num139 + 1) * B + num136];
									double num142 = array22[(num139 + 2) * B + num136];
									long num143 = ((long)num138 * (long)i + num137) * 3;
									Cm[num143] = (float)(num140 * fr[9 * num138] + num141 * fr[9 * num138 + 1] + num142 * fr[9 * num138 + 2]);
									Cm[num143 + 1] = (float)(num140 * fr[9 * num138 + 3] + num141 * fr[9 * num138 + 4] + num142 * fr[9 * num138 + 5]);
									Cm[num143 + 2] = (float)(num140 * fr[9 * num138 + 6] + num141 * fr[9 * num138 + 7] + num142 * fr[9 * num138 + 8]);
								}
							}
						}
					}
				}
				catch (Exception ex2)
				{
					fail = ex2;
				}
			};
			List<Thread> list5 = new List<Thread>(Math.Max(1, num107));
			try
			{
				for (int num108 = 0; num108 < num107 - 1; num108++)
				{
					Thread thread = new Thread(threadStart)
					{
						IsBackground = true,
						Name = "IsvratJelly contact soft " + (num108 + 1)
					};
					thread.Start();
					list5.Add(thread);
				}
				threadStart();
			}
			finally
			{
				foreach (Thread item4 in list5)
				{
					item4.Join();
				}
			}
			if (fail != null)
			{
				throw fail;
			}
		}
		finally
		{
		}
		built.MsSolve = stopwatch.Elapsed.TotalMilliseconds - built.MsAsm - built.MsFactor;
		return built;
	}

	private static void FR(double[] A, long[] rowStart, int[] first, int i, int j0, int j1)
	{
		FactorRow(A, rowStart, first, i, j0, j1);
	}

	private static void Solve16(double[] A, long[] rowStart, int[] first, double[] Y, int d0, int ndof)
	{
		for (int i = d0; i < ndof; i++)
		{
			int num = Math.Max(first[i], d0);
			long num2 = rowStart[i] - first[i];
			int num3 = i * 16;
			double num4 = Y[num3];
			double num5 = Y[num3 + 1];
			double num6 = Y[num3 + 2];
			double num7 = Y[num3 + 3];
			double num8 = Y[num3 + 4];
			double num9 = Y[num3 + 5];
			double num10 = Y[num3 + 6];
			double num11 = Y[num3 + 7];
			double num12 = Y[num3 + 8];
			double num13 = Y[num3 + 9];
			double num14 = Y[num3 + 10];
			double num15 = Y[num3 + 11];
			double num16 = Y[num3 + 12];
			double num17 = Y[num3 + 13];
			double num18 = Y[num3 + 14];
			double num19 = Y[num3 + 15];
			for (int j = num; j < i; j++)
			{
				double num20 = A[num2 + j];
				if (num20 != 0.0)
				{
					int num21 = j * 16;
					num4 -= num20 * Y[num21];
					num5 -= num20 * Y[num21 + 1];
					num6 -= num20 * Y[num21 + 2];
					num7 -= num20 * Y[num21 + 3];
					num8 -= num20 * Y[num21 + 4];
					num9 -= num20 * Y[num21 + 5];
					num10 -= num20 * Y[num21 + 6];
					num11 -= num20 * Y[num21 + 7];
					num12 -= num20 * Y[num21 + 8];
					num13 -= num20 * Y[num21 + 9];
					num14 -= num20 * Y[num21 + 10];
					num15 -= num20 * Y[num21 + 11];
					num16 -= num20 * Y[num21 + 12];
					num17 -= num20 * Y[num21 + 13];
					num18 -= num20 * Y[num21 + 14];
					num19 -= num20 * Y[num21 + 15];
				}
			}
			double num22 = 1.0 / A[num2 + i];
			Y[num3] = num4 * num22;
			Y[num3 + 1] = num5 * num22;
			Y[num3 + 2] = num6 * num22;
			Y[num3 + 3] = num7 * num22;
			Y[num3 + 4] = num8 * num22;
			Y[num3 + 5] = num9 * num22;
			Y[num3 + 6] = num10 * num22;
			Y[num3 + 7] = num11 * num22;
			Y[num3 + 8] = num12 * num22;
			Y[num3 + 9] = num13 * num22;
			Y[num3 + 10] = num14 * num22;
			Y[num3 + 11] = num15 * num22;
			Y[num3 + 12] = num16 * num22;
			Y[num3 + 13] = num17 * num22;
			Y[num3 + 14] = num18 * num22;
			Y[num3 + 15] = num19 * num22;
		}
		for (int num23 = ndof - 1; num23 >= 0; num23--)
		{
			int num24 = first[num23];
			long num25 = rowStart[num23] - num24;
			int num26 = num23 * 16;
			double num27 = 1.0 / A[num25 + num23];
			double num28 = Y[num26] * num27;
			double num29 = Y[num26 + 1] * num27;
			double num30 = Y[num26 + 2] * num27;
			double num31 = Y[num26 + 3] * num27;
			double num32 = Y[num26 + 4] * num27;
			double num33 = Y[num26 + 5] * num27;
			double num34 = Y[num26 + 6] * num27;
			double num35 = Y[num26 + 7] * num27;
			double num36 = Y[num26 + 8] * num27;
			double num37 = Y[num26 + 9] * num27;
			double num38 = Y[num26 + 10] * num27;
			double num39 = Y[num26 + 11] * num27;
			double num40 = Y[num26 + 12] * num27;
			double num41 = Y[num26 + 13] * num27;
			double num42 = Y[num26 + 14] * num27;
			double num43 = Y[num26 + 15] * num27;
			Y[num26] = num28;
			Y[num26 + 1] = num29;
			Y[num26 + 2] = num30;
			Y[num26 + 3] = num31;
			Y[num26 + 4] = num32;
			Y[num26 + 5] = num33;
			Y[num26 + 6] = num34;
			Y[num26 + 7] = num35;
			Y[num26 + 8] = num36;
			Y[num26 + 9] = num37;
			Y[num26 + 10] = num38;
			Y[num26 + 11] = num39;
			Y[num26 + 12] = num40;
			Y[num26 + 13] = num41;
			Y[num26 + 14] = num42;
			Y[num26 + 15] = num43;
			for (int k = num24; k < num23; k++)
			{
				double num44 = A[num25 + k];
				if (num44 != 0.0)
				{
					int num45 = k * 16;
					Y[num45] -= num44 * num28;
					Y[num45 + 1] -= num44 * num29;
					Y[num45 + 2] -= num44 * num30;
					Y[num45 + 3] -= num44 * num31;
					Y[num45 + 4] -= num44 * num32;
					Y[num45 + 5] -= num44 * num33;
					Y[num45 + 6] -= num44 * num34;
					Y[num45 + 7] -= num44 * num35;
					Y[num45 + 8] -= num44 * num36;
					Y[num45 + 9] -= num44 * num37;
					Y[num45 + 10] -= num44 * num38;
					Y[num45 + 11] -= num44 * num39;
					Y[num45 + 12] -= num44 * num40;
					Y[num45 + 13] -= num44 * num41;
					Y[num45 + 14] -= num44 * num42;
					Y[num45 + 15] -= num44 * num43;
				}
			}
		}
	}

	private static void Harmonic(double[] x, List<int>[] adj, bool[] fixd)
	{
		int num = adj.Length;
		double[] array = new double[num];
		double[] array2 = new double[num];
		double[] array3 = new double[num];
		double[] array4 = new double[num];
		double[] array5 = new double[num];
		for (int i = 0; i < 3; i++)
		{
			for (int j = 0; j < num; j++)
			{
				array5[j] = x[3 * j + i];
				array4[j] = 0.0;
				if (fixd[j])
				{
					continue;
				}
				foreach (int item in adj[j])
				{
					if (fixd[item])
					{
						array4[j] += x[3 * item + i];
					}
				}
			}
			double num2 = 0.0;
			for (int k = 0; k < num; k++)
			{
				if (fixd[k])
				{
					array[k] = 0.0;
					continue;
				}
				double num3 = (double)adj[k].Count * array5[k];
				foreach (int item2 in adj[k])
				{
					if (!fixd[item2])
					{
						num3 -= array5[item2];
					}
				}
				array[k] = array4[k] - num3;
				num2 += array[k] * array[k];
			}
			Array.Copy(array, array2, num);
			for (int l = 0; l < 4000; l++)
			{
				if (!(num2 > 1E-14))
				{
					break;
				}
				double num4 = 0.0;
				for (int m = 0; m < num; m++)
				{
					if (fixd[m])
					{
						array3[m] = 0.0;
						continue;
					}
					double num5 = (double)adj[m].Count * array2[m];
					foreach (int item3 in adj[m])
					{
						if (!fixd[item3])
						{
							num5 -= array2[item3];
						}
					}
					array3[m] = num5;
					num4 += array2[m] * num5;
				}
				if (num4 <= 0.0)
				{
					break;
				}
				double num6 = num2 / num4;
				double num7 = 0.0;
				for (int n = 0; n < num; n++)
				{
					if (!fixd[n])
					{
						array5[n] += num6 * array2[n];
						array[n] -= num6 * array3[n];
						num7 += array[n] * array[n];
					}
				}
				double num8 = num7 / num2;
				num2 = num7;
				for (int num9 = 0; num9 < num; num9++)
				{
					array2[num9] = (fixd[num9] ? 0.0 : (array[num9] + num8 * array2[num9]));
				}
			}
			for (int num10 = 0; num10 < num; num10++)
			{
				x[3 * num10 + i] = array5[num10];
			}
		}
	}

	private static List<int> Rcm(int nn, bool[] nodeFree, int[] T)
	{
		List<int>[] adj = new List<int>[nn];
		for (int i = 0; i < nn; i++)
		{
			if (nodeFree[i])
			{
				adj[i] = new List<int>(16);
			}
		}
		for (int j = 0; j + 3 < T.Length; j += 4)
		{
			for (int k = 0; k < 4; k++)
			{
				for (int l = k + 1; l < 4; l++)
				{
					int num = T[j + k];
					int num2 = T[j + l];
					if (nodeFree[num] && nodeFree[num2] && !adj[num].Contains(num2))
					{
						adj[num].Add(num2);
						adj[num2].Add(num);
					}
				}
			}
		}
		bool[] array = new bool[nn];
		List<int> list = new List<int>(nn);
		Queue<int> queue = new Queue<int>();
		while (true)
		{
			int num3 = -1;
			int num4 = int.MaxValue;
			for (int m = 0; m < nn; m++)
			{
				if (nodeFree[m] && !array[m] && adj[m].Count < num4)
				{
					num4 = adj[m].Count;
					num3 = m;
				}
			}
			if (num3 < 0)
			{
				break;
			}
			int num5 = num3;
			Dictionary<int, int> dictionary = new Dictionary<int, int>();
			Queue<int> queue2 = new Queue<int>();
			queue2.Enqueue(num3);
			dictionary[num3] = 0;
			while (queue2.Count > 0)
			{
				int num6 = queue2.Dequeue();
				num5 = num6;
				foreach (int item in adj[num6])
				{
					if (!dictionary.ContainsKey(item))
					{
						dictionary[item] = dictionary[num6] + 1;
						queue2.Enqueue(item);
					}
				}
			}
			array[num5] = true;
			queue.Enqueue(num5);
			while (queue.Count > 0)
			{
				int num7 = queue.Dequeue();
				list.Add(num7);
				List<int> list2 = new List<int>();
				foreach (int item2 in adj[num7])
				{
					if (!array[item2])
					{
						array[item2] = true;
						list2.Add(item2);
					}
				}
				list2.Sort((int x, int y) => adj[x].Count.CompareTo(adj[y].Count));
				foreach (int item3 in list2)
				{
					queue.Enqueue(item3);
				}
			}
		}
		list.Reverse();
		return list;
	}

	private static void FactorRow(double[] A, long[] rowStart, int[] first, int i, int j0, int j1)
	{
		int num = first[i];
		long num2 = rowStart[i] - num;
		int k = j0;
		for (int num3 = Math.Min(j1, i); k + 3 < num3; k += 4)
		{
			int num4 = k;
			int num5 = k + 1;
			int num6 = k + 2;
			int num7 = k + 3;
			int num8 = first[num4];
			int num9 = first[num5];
			int num10 = first[num6];
			int num11 = first[num7];
			long num12 = rowStart[num4] - num8;
			long num13 = rowStart[num5] - num9;
			long num14 = rowStart[num6] - num10;
			long num15 = rowStart[num7] - num11;
			int num16 = Math.Max(num, num8);
			int num17 = Math.Max(num, num9);
			int num18 = Math.Max(num, num10);
			int num19 = Math.Max(num, num11);
			int num20 = Math.Max(Math.Max(num16, num17), Math.Max(num18, num19));
			if (num20 > num4)
			{
				num20 = num4;
			}
			double num21 = A[num2 + num4];
			double num22 = A[num2 + num5];
			double num23 = A[num2 + num6];
			double num24 = A[num2 + num7];
			for (int l = num16; l < num20; l++)
			{
				num21 -= A[num2 + l] * A[num12 + l];
			}
			for (int m = num17; m < num20; m++)
			{
				num22 -= A[num2 + m] * A[num13 + m];
			}
			for (int n = num18; n < num20; n++)
			{
				num23 -= A[num2 + n] * A[num14 + n];
			}
			for (int num25 = num19; num25 < num20; num25++)
			{
				num24 -= A[num2 + num25] * A[num15 + num25];
			}
			for (int num26 = num20; num26 < num4; num26++)
			{
				double num27 = A[num2 + num26];
				num21 -= num27 * A[num12 + num26];
				num22 -= num27 * A[num13 + num26];
				num23 -= num27 * A[num14 + num26];
				num24 -= num27 * A[num15 + num26];
			}
			double num28 = (A[num2 + num4] = num21 / A[num12 + num4]);
			if (num17 <= num4)
			{
				num22 -= num28 * A[num13 + num4];
			}
			double num29 = (A[num2 + num5] = num22 / A[num13 + num5]);
			if (num18 <= num4)
			{
				num23 -= num28 * A[num14 + num4];
			}
			if (num18 <= num5)
			{
				num23 -= num29 * A[num14 + num5];
			}
			double num30 = (A[num2 + num6] = num23 / A[num14 + num6]);
			if (num19 <= num4)
			{
				num24 -= num28 * A[num15 + num4];
			}
			if (num19 <= num5)
			{
				num24 -= num29 * A[num15 + num5];
			}
			if (num19 <= num6)
			{
				num24 -= num30 * A[num15 + num6];
			}
			A[num2 + num7] = num24 / A[num15 + num7];
		}
		for (int num31 = k; num31 < j1; num31++)
		{
			int num32 = first[num31];
			long num33 = rowStart[num31] - num32;
			int num34 = Math.Max(num, num32);
			double num35 = A[num2 + num31];
			for (int num36 = num34; num36 < num31; num36++)
			{
				num35 -= A[num2 + num36] * A[num33 + num36];
			}
			if (num31 < i)
			{
				A[num2 + num31] = num35 / A[num33 + num31];
				continue;
			}
			if (!(num35 > 1E-12))
			{
				throw new InvalidOperationException("not positive definite at dof " + i);
			}
			A[num2 + i] = Math.Sqrt(num35);
		}
	}

	private static void TouchProfile(int[] first, int[] dofOf, int[] T, int o, int cnt)
	{
		int num = int.MaxValue;
		for (int i = 0; i < cnt; i++)
		{
			int num2 = dofOf[T[o + i]];
			if (num2 >= 0 && num2 < num)
			{
				num = num2;
			}
		}
		if (num == int.MaxValue)
		{
			return;
		}
		for (int j = 0; j < cnt; j++)
		{
			int num3 = dofOf[T[o + j]];
			if (num3 < 0)
			{
				continue;
			}
			for (int k = 0; k < 3; k++)
			{
				if (num < first[num3 + k])
				{
					first[num3 + k] = num;
				}
			}
		}
	}

	private static void TouchProfileNodes(int[] first, int[] dofOf, int[] nodes, int cnt)
	{
		int num = int.MaxValue;
		for (int i = 0; i < cnt; i++)
		{
			int num2 = dofOf[nodes[i]];
			if (num2 >= 0 && num2 < num)
			{
				num = num2;
			}
		}
		if (num == int.MaxValue)
		{
			return;
		}
		for (int j = 0; j < cnt; j++)
		{
			int num3 = dofOf[nodes[j]];
			if (num3 < 0)
			{
				continue;
			}
			for (int k = 0; k < 3; k++)
			{
				if (num < first[num3 + k])
				{
					first[num3 + k] = num;
				}
			}
		}
	}

	private static void AddBlock(double[] A, long[] rowStart, int[] first, int[] dofOf, int[] T, int o, int cnt, double[] K)
	{
		int num = 3 * cnt;
		for (int i = 0; i < cnt; i++)
		{
			int num2 = dofOf[T[o + i]];
			if (num2 < 0)
			{
				continue;
			}
			for (int j = 0; j < cnt; j++)
			{
				int num3 = dofOf[T[o + j]];
				if (num3 < 0)
				{
					continue;
				}
				for (int k = 0; k < 3; k++)
				{
					for (int l = 0; l < 3; l++)
					{
						int num4 = num2 + k;
						int num5 = num3 + l;
						if (num5 <= num4)
						{
							A[rowStart[num4] + (num5 - first[num4])] += K[(3 * i + k) * num + 3 * j + l];
						}
					}
				}
			}
		}
	}

	private static void AddBlockNodes(double[] A, long[] rowStart, int[] first, int[] dofOf, int[] nodes, int cnt, double[] K, int stride)
	{
		for (int i = 0; i < cnt; i++)
		{
			int num = dofOf[nodes[i]];
			if (num < 0)
			{
				continue;
			}
			for (int j = 0; j < cnt; j++)
			{
				int num2 = dofOf[nodes[j]];
				if (num2 < 0)
				{
					continue;
				}
				for (int k = 0; k < 3; k++)
				{
					for (int l = 0; l < 3; l++)
					{
						int num3 = num + k;
						int num4 = num2 + l;
						if (num4 <= num3)
						{
							A[rowStart[num3] + (num4 - first[num3])] += K[(3 * i + k) * stride + 3 * j + l];
						}
					}
				}
			}
		}
	}

	private static double TetVol(double[] X, int[] T, int t)
	{
		int num = T[4 * t];
		int num2 = T[4 * t + 1];
		int num3 = T[4 * t + 2];
		int num4 = T[4 * t + 3];
		double num5 = X[3 * num2] - X[3 * num];
		double num6 = X[3 * num2 + 1] - X[3 * num + 1];
		double num7 = X[3 * num2 + 2] - X[3 * num + 2];
		double num8 = X[3 * num3] - X[3 * num];
		double num9 = X[3 * num3 + 1] - X[3 * num + 1];
		double num10 = X[3 * num3 + 2] - X[3 * num + 2];
		double num11 = X[3 * num4] - X[3 * num];
		double num12 = X[3 * num4 + 1] - X[3 * num + 1];
		double num13 = X[3 * num4 + 2] - X[3 * num + 2];
		return (num5 * (num9 * num13 - num10 * num12) - num6 * (num8 * num13 - num10 * num11) + num7 * (num8 * num12 - num9 * num11)) / 6.0;
	}

	private static bool Gradients(double[] X, int[] T, int t, double[] g)
	{
		int num = T[4 * t];
		double num2 = X[3 * num];
		double num3 = X[3 * num + 1];
		double num4 = X[3 * num + 2];
		double[] array = new double[9];
		for (int i = 0; i < 3; i++)
		{
			int num5 = T[4 * t + 1 + i];
			array[3 * i] = X[3 * num5] - num2;
			array[3 * i + 1] = X[3 * num5 + 1] - num3;
			array[3 * i + 2] = X[3 * num5 + 2] - num4;
		}
		double num6 = array[0];
		double num7 = array[1];
		double num8 = array[2];
		double num9 = array[3];
		double num10 = array[4];
		double num11 = array[5];
		double num12 = array[6];
		double num13 = array[7];
		double num14 = array[8];
		double num15 = num6 * (num10 * num14 - num13 * num11) - num9 * (num7 * num14 - num13 * num8) + num12 * (num7 * num11 - num10 * num8);
		if (Math.Abs(num15) < 1E-18)
		{
			return false;
		}
		double num16 = 1.0 / num15;
		g[3] = (num10 * num14 - num13 * num11) * num16;
		g[4] = (num12 * num11 - num9 * num14) * num16;
		g[5] = (num9 * num13 - num12 * num10) * num16;
		g[6] = (num13 * num8 - num7 * num14) * num16;
		g[7] = (num6 * num14 - num12 * num8) * num16;
		g[8] = (num12 * num7 - num6 * num13) * num16;
		g[9] = (num7 * num11 - num10 * num8) * num16;
		g[10] = (num9 * num8 - num6 * num11) * num16;
		g[11] = (num6 * num10 - num9 * num7) * num16;
		g[0] = 0.0 - (g[3] + g[6] + g[9]);
		g[1] = 0.0 - (g[4] + g[7] + g[10]);
		g[2] = 0.0 - (g[5] + g[8] + g[11]);
		return true;
	}

	private static void VolGrad(double[] X, int[] T, int t, double[] g)
	{
		int num = T[4 * t];
		int num2 = T[4 * t + 1];
		int num3 = T[4 * t + 2];
		int num4 = T[4 * t + 3];
		double num5 = X[3 * num2] - X[3 * num];
		double num6 = X[3 * num2 + 1] - X[3 * num + 1];
		double num7 = X[3 * num2 + 2] - X[3 * num + 2];
		double num8 = X[3 * num3] - X[3 * num];
		double num9 = X[3 * num3 + 1] - X[3 * num + 1];
		double num10 = X[3 * num3 + 2] - X[3 * num + 2];
		double num11 = X[3 * num4] - X[3 * num];
		double num12 = X[3 * num4 + 1] - X[3 * num + 1];
		double num13 = X[3 * num4 + 2] - X[3 * num + 2];
		g[3] = (num9 * num13 - num10 * num12) / 6.0;
		g[4] = (num10 * num11 - num8 * num13) / 6.0;
		g[5] = (num8 * num12 - num9 * num11) / 6.0;
		g[6] = (num12 * num7 - num13 * num6) / 6.0;
		g[7] = (num13 * num5 - num11 * num7) / 6.0;
		g[8] = (num11 * num6 - num12 * num5) / 6.0;
		g[9] = (num6 * num10 - num7 * num9) / 6.0;
		g[10] = (num7 * num8 - num5 * num10) / 6.0;
		g[11] = (num5 * num9 - num6 * num8) / 6.0;
		g[0] = 0.0 - (g[3] + g[6] + g[9]);
		g[1] = 0.0 - (g[4] + g[7] + g[10]);
		g[2] = 0.0 - (g[5] + g[8] + g[11]);
	}

	private static void Frame(SbV3 n, SbV3 p, SbV3 q, out SbV3 a1, out SbV3 a2)
	{
		SbV3 sbV = q - p;
		sbV -= n * SbV3.Dot(sbV, n);
		float num = (float)Math.Sqrt(sbV.Sqr);
		if (num < 1E-09f)
		{
			sbV = ((Math.Abs(n.x) < 0.9f) ? new SbV3(1f, 0f, 0f) : new SbV3(0f, 1f, 0f));
			sbV -= n * SbV3.Dot(sbV, n);
			num = (float)Math.Sqrt(sbV.Sqr);
		}
		a1 = sbV * (1f / num);
		a2 = SbV3.Cross(n, a1);
	}

	internal bool Step(SbV3[] S, SbV3[] SN, bool[] have, SbSurfaceSet sur, float units, float dt, SbV3[] D, SbV3[] push, bool[] on, float[] col = null, int ncol = 0, int[] colKey = null)
	{
		colRows = col;
		colN = ((col != null) ? Math.Min(ncol, col.Length / 14) : 0);
		colKeys = colKey;
		oBxStep++;
		float fineRhoMm = Cp.FineRhoMm * WidthScale;
		float fineCut = FineCut;
		if (gStart != null && (!gridDone || fineRhoMm != gridRho || fineCut != gridCut))
		{
			Grid(fineRhoMm, fineCut);
		}
		Touching = 0;
		FineTouching = 0;
		MaxDispMm = 0f;
		FineMaxMm = 0f;
		WorstShortMm = 0f;
		for (int i = 0; i < ns; i++)
		{
			D[i] = default(SbV3);
		}
		for (int j = 0; j < nf && j < push.Length; j++)
		{
			push[j] = default(SbV3);
			on[j] = false;
		}
		if (!Ready)
		{
			return false;
		}
		vHitFresh = false;
		par = SbContactPar.Take();
		try
		{
			return StepIn(S, SN, have, sur, units, dt, D, push, on);
		}
		finally
		{
			SbContactPar.Give(par);
			par = null;
		}
	}

    private void RefNormals(SbV3[] P, SbV3[] given, SbV3[] outN)
	{
		rf.SurfaceNormals(P, given, outN);
	}

	private void RefPositions(SbV3[] P, SbV3[] N, int from, int to)
	{
		rf.Positions(P, N, from, to);
	}

	private bool StepIn(SbV3[] S0, SbV3[] SN, bool[] have, SbSurfaceSet sur, float units, float dt, SbV3[] D, SbV3[] push, bool[] on)
	{
		long timestamp = Stopwatch.GetTimestamp();
		float num = 1000f / units;
		float toW = units / 1000f;
		float num2 = (dtNow = Math.Max(0f, Math.Min(SbClock.Longest, dt)));
		float num3 = ((Cp.ReleaseMs > 0f) ? ((float)Math.Exp((0f - num2) * 1000f / (Cp.ReleaseMs * SbMain.SpringBackTime))) : 0f);
		Size();
		float gripSpreadMm = Cp.GripSpreadMm;
		if (gripSpreadMm != gripSpreadBuilt && Cp.Grip > 0f)
		{
			if (gripSpreadMm != gripSpreadPend)
			{
				gripSpreadPend = gripSpreadMm;
				gripSpreadWait = 0f;
			}
			else
			{
				gripSpreadWait += num2;
			}
			if (gripSpreadWait >= 0.25f)
			{
				GripNeighbours(gripSpreadMm);
			}
		}
		SbV3[] S = GripStep(S0, SN, have, toW, num2);
		int num4 = Math.Max(SbContactPar.Helpers + 1, (par == null) ? 1 : par.Takers);
		if (qs.Length < num4)
		{
			qs = new SbSurfaceSet.Query[num4];
			for (int i = 0; i < num4; i++)
			{
				qs[i] = new SbSurfaceSet.Query();
			}
			maxW = new float[num4];
			anyW = new bool[num4];
			movW = new bool[num4];
		}
		StageMs[7] = (StageMs[8] = 0f);
		if (sur != null && sur.TriangleCount > 0)
		{
			sur.PrepareQueries(par);
			StageMs[7] = sur.PrepGridMs;
			StageMs[8] = sur.PrepHitMs;
		}
		StageMs[4] = Ms(timestamp);
		long timestamp2 = Stopwatch.GetTimestamp();
		SbContactPar.For(par, 0, ns, 64, delegate(int a0, int b0, int w)
		{
			for (int num83 = a0; num83 < b0; num83++)
			{
				if (have[num83])
				{
					int num84 = tanRef[num83];
					Frame(SN[num83], S[num83], (num84 >= 0 && have[num84]) ? S[num84] : S[num83], out var a, out var a2);
					t1[num83] = a;
					t2[num83] = a2;
				}
			}
		});
		StageMs[6] = Ms(timestamp2);
		timestamp2 = Stopwatch.GetTimestamp();
		LineNeeds(S, SN, have, sur, units, num, toW, num2);
		StageMs[0] = Ms(timestamp2);
		timestamp2 = Stopwatch.GetTimestamp();
		DepthNeed(S, SN, have, sur, num, toW, num2);
		StageMs[1] = Ms(timestamp2);
		timestamp2 = Stopwatch.GetTimestamp();
		int num5 = 0;
		for (int j = 0; j < ns; j++)
		{
			if (!free[j] || !have[j])
			{
				fc[j] = 0f;
			}
			else if (needC[j] > 0f || fc[j] > 0f)
			{
				actC[num5++] = j;
			}
		}
		if (blk.Length < num5 * num5)
		{
			blk = new double[Math.Max(num5 * num5, 2 * blk.Length)];
		}
		int nAc = num5;
		double[] bk = blk;
		double[] array = wA;
		SbContactPar.For(par, 0, num5, 8, delegate(int a0, int b0, int w)
		{
			for (int num79 = a0; num79 < b0; num79++)
			{
				long num80 = (long)actC[num79] * (long)ns;
				int num81 = num79 * nAc;
				for (int num82 = 0; num82 < nAc; num82++)
				{
					bk[num81 + num82] = C[(num80 + actC[num82]) * 3];
				}
			}
		});
		for (int k = 0; k < num5; k++)
		{
			int num6 = k * num5;
			double num7 = 0.0;
			for (int l = 0; l < num5; l++)
			{
				float num8 = fc[actC[l]];
				if (num8 != 0f)
				{
					num7 += bk[num6 + l] * (double)num8;
				}
			}
			array[k] = num7;
		}
		double num9 = 0.0;
		if (ForceSmooth > 0f && num5 > 0)
		{
			if (cnStart == null)
			{
				RiseRings();
			}
			double num10 = 0.0;
			for (int m = 0; m < num5; m++)
			{
				num10 += bk[m * num5 + m];
			}
			num9 = (double)ForceSmooth * num10 / (double)num5;
		}
		for (int n = 0; n < Sweeps; n++)
		{
			if (num5 <= 0)
			{
				break;
			}
			double num11 = 0.0;
			for (int num12 = 0; num12 < num5; num12++)
			{
				int num13 = actC[num12];
				int num14 = num12 * num5;
				double num15 = bk[num14 + num12];
				if (num15 <= 0.0)
				{
					continue;
				}
				double num16 = (double)LocalC * num15;
				double num17 = fc[num13];
				double num18 = 0.0;
				double num19 = 0.0;
				if (num9 > 0.0)
				{
					int num20 = cnStart[num13];
					int num21 = cnStart[num13 + 1];
					double num22 = 0.0;
					for (int num23 = num20; num23 < num21; num23++)
					{
						num22 += (double)fc[cnList[num23]];
					}
					num18 = num9 * ((double)(num21 - num20) * num17 - num22);
					num19 = num9 * (double)(num21 - num20);
				}
				double num24 = num3 * fcPrev[num13];
				double num25 = num17 + ((double)needC[num13] - array[num12] - num16 * num17 - num18) / (num15 + num16 + num19);
				if (num25 < num24)
				{
					num25 = num24;
				}
				float num26 = (float)num25;
				double num27 = (double)num26 - num17;
				if (num27 != 0.0)
				{
					fc[num13] = num26;
					int num28;
					for (num28 = 0; num28 + 3 < num5; num28 += 4)
					{
						array[num28] += bk[num14 + num28] * num27;
						array[num28 + 1] += bk[num14 + num28 + 1] * num27;
						array[num28 + 2] += bk[num14 + num28 + 2] * num27;
						array[num28 + 3] += bk[num14 + num28 + 3] * num27;
					}
					for (; num28 < num5; num28++)
					{
						array[num28] += bk[num14 + num28] * num27;
					}
				}
			}
			for (int num29 = 0; num29 < num5; num29++)
			{
				int num30 = actC[num29];
				double num31 = 0.0;
				if (num9 > 0.0)
				{
					int num32 = cnStart[num30];
					int num33 = cnStart[num30 + 1];
					double num34 = 0.0;
					for (int num35 = num32; num35 < num33; num35++)
					{
						num34 += (double)fc[cnList[num35]];
					}
					num31 = num9 * ((double)(num33 - num32) * (double)fc[num30] - num34);
				}
				double num36 = (double)needC[num30] - array[num29] - (double)LocalC * bk[num29 * num5 + num29] * (double)fc[num30] - num31;
				if (num36 > num11)
				{
					num11 = num36;
				}
			}
			WorstShortMm = (float)num11;
			if (num11 < (double)TolMm)
			{
				break;
			}
		}
		for (int num37 = 0; num37 < num5; num37++)
		{
			int num38 = actC[num37];
			if (fc[num38] < 1E-06f)
			{
				fc[num38] = 0f;
			}
		}
		Array.Copy(fc, fcPrev, ns);
		StageMs[2] = Ms(timestamp2);
		timestamp2 = Stopwatch.GetTimestamp();
		for (int num39 = 0; num39 < maxW.Length; num39++)
		{
			maxW[num39] = 0f;
			anyW[num39] = false;
		}
		int nActC = 0;
		for (int num40 = 0; num40 < num5; num40++)
		{
			int num41 = actC[num40];
			float num42 = fc[num41];
			if (!(num42 <= 0f))
			{
				fJ[nActC] = num41;
				fV[nActC++] = num42;
			}
		}
		SbContactPar.For(par, 0, ns, 32, delegate(int a0, int b0, int w)
		{
			for (int num68 = a0; num68 < b0; num68++)
			{
				if (free[num68] && have[num68])
				{
					float num69 = 0f;
					float num70 = 0f;
					float num71 = 0f;
					long num72 = (long)num68 * (long)ns;
					for (int num74 = 0; num74 < nActC; num74++)
					{
						int num75 = fJ[num74];
						float num76 = fV[num74];
						long num77 = (num72 + num75) * 3;
						num69 += C[num77] * num76;
						num70 += C[num77 + 1] * num76;
						num71 += C[num77 + 2] * num76;
					}
					if (CoarseLocal && fc[num68] > 0f)
					{
						num69 += LocalC * C[(num72 + num68) * 3] * fc[num68];
					}
					if (num69 != 0f || num70 != 0f || num71 != 0f)
					{
						SbV3 sbV2 = SN[num68] * (0f - num69) + (t1[num68] * num70 + t2[num68] * num71) * CoarseTangent;
						float num78 = (float)Math.Sqrt(sbV2.Sqr);
						if (num78 > maxW[w])
						{
							maxW[w] = num78;
						}
						D[num68] = sbV2 * toW;
						anyW[w] = true;
					}
				}
			}
		});
		float num45 = 0f;
		bool flag2 = false;
		for (int num46 = 0; num46 < maxW.Length; num46++)
		{
			if (maxW[num46] > num45)
			{
				num45 = maxW[num46];
			}
			flag2 |= anyW[num46];
		}
		StageMs[3] = Ms(timestamp2);
		CoarseMs = Ms(timestamp);
		long timestamp3 = Stopwatch.GetTimestamp();
		for (int num47 = 0; num47 < ns; num47++)
		{
			fP[num47] = S[num47] + D[num47];
		}
		if (rf != null)
		{
			RefNormals(fP, SN, fN);
			FirstLevel(fP, fN);
		}
		else
		{
			for (int num48 = 0; num48 < ns; num48++)
			{
				fN[num48] = SN[num48];
			}
		}
		FineStageMs[7] = Ms(timestamp3);
		for (int fineSt = 0; fineSt < 7; fineSt++)
		{
			FineStageMs[fineSt] = 0f;
		}
		FineStageMs[8] = 0f;
		if (Fine)
		{
			if (FineLevel(have, sur, num, toW, num3, push, on))
			{
				flag2 = true;
			}
		}
		else
		{
			Array.Clear(F, 0, F.Length);
			Array.Clear(touch, 0, touch.Length);
			lastValid = false;
			Array.Clear(o1, 0, o1.Length);
			Array.Clear(o2, 0, o2.Length);
			Array.Clear(fPrevF, 0, fPrevF.Length);
			oAny = false;
		}
		bool flag3 = Cp.SkinSlide > 0f && flag2 && Fine;
		if (flag3)
		{
			long timestamp4 = Stopwatch.GetTimestamp();
			SlideSkin(push, on, toW, sur);
			SlideMs = Ms(timestamp4);
			flag3 = SlideActive > 0;
		}
		else
		{
			SlideMs = 0f;
			SlideActive = 0;
		}
		FineMs = Ms(timestamp3);
		long timestamp5 = Stopwatch.GetTimestamp();
		// The breast as a whole takes only the dent a body makes now. The
		// coupling moves the frame by its target from where the frame is,
		// every step. The held dent lets go at the dent's way back (Spring
		// back: 180 ms at 1 Hz); as the target, once the frame has taken the
		// breast out of the body, it would push it on, step after step, 2 to
		// 6 times as far as the body went in (more at a higher frame rate),
		// then let it fall back into the body: a breast shaking without end
		// against a body standing still. A point the body no longer reaches
		// now (its need held only) pushes nothing; a fine imprint, by the
		// fine level's share now.
		double heldFine = 0.0;
		double liveFine = 0.0;
		for (int q = 0; q < nfs && q < needF.Length && q < needR.Length; q++)
		{
			heldFine += needF[q];
			liveFine += needR[q];
		}
		float liveShareFine = (heldFine > 0.0) ? ((float)Math.Min(1.0, liveFine / heldFine)) : 1f;
		if (gripAny)
		{
			for (int num49 = 0; num49 < ns; num49++)
			{
				D[num49] += gripS[num49];
			}
			flag2 = true;
		}
		int num50 = 0;
		for (int num51 = 0; num51 < ns; num51++)
		{
			float num52 = 0f;
			for (int num53 = hatStart[num51]; num53 < hatStart[num51 + 1]; num53++)
			{
				int num54 = hatList[num53];
				if (touch[num54] <= 0f)
				{
					continue;
				}
				for (int num55 = 0; num55 < 3; num55++)
				{
					if (phiI[3 * num54 + num55] == num51)
					{
						num52 += phiW[3 * num54 + num55] * touch[num54];
					}
				}
			}
			num52 = ((hatDen[num51] > 0f) ? (num52 / hatDen[num51] / CoupleCover) : 0f);
			num52 = ((num52 >= 1f) ? 1f : (num52 * num52 * (3f - 2f * num52)));
			if (CoupleNeedMm > 0f && needC[num51] > 0f)
			{
				float num56 = needC[num51] / CoupleNeedMm;
				num56 = ((num56 >= 1f) ? 1f : (num56 * num56 * (3f - 2f * num56)));
				if (num56 > num52)
				{
					num52 = num56;
				}
			}
			float liveShare = ((needC[num51] > 0f) ? Math.Min(1f, needLiveC[num51] / needC[num51]) : liveShareFine);
			// A hand's grip is its own pull (GripStep), whole.
			SbV3 gripHere = (gripAny && num51 < gripS.Length) ? gripS[num51] : default(SbV3);
			if (!(gripHere.Sqr > 0f))
			{
				num52 *= liveShare;
			}
			coupleW[num51] = num52;
			if (num52 > 0f)
			{
				num50++;
			}
			coupleD[num51] = ((num52 > 0f) ? ((D[num51] - gripHere + ((num51 < push.Length) ? push[num51] : default(SbV3)) - ((flag3 && num51 < slA.Length && slA[num51]) ? slC[num51] : default(SbV3))) * liveShare + gripHere) : default(SbV3));
		}
		SubMs[5] = Ms(timestamp5);
		long subAt = Stopwatch.GetTimestamp();
		tPreOk = true;
		if (tDPre.Length != ns)
		{
			tDPre = new SbV3[ns];
		}
		Array.Copy(D, tDPre, ns);
		if (Cp.ReboundHz > 0f != rebCoarseLast)
		{
			Array.Clear(rbY, 0, rbY.Length);
			Array.Clear(rbV, 0, rbV.Length);
			Array.Clear(rbX, 0, rbX.Length);
			rebCoarseLast = Cp.ReboundHz > 0f;
		}
		if (Cp.ReboundHz > 0f && num2 <= 0f)
		{
			for (int num57 = 0; num57 < ns; num57++)
			{
				D[num57] = rbY[num57];
				if (rbY[num57].Sqr > 0f)
				{
					flag2 = true;
				}
			}
		}
		if (Cp.ReboundHz > 0f && num2 > 0f)
		{
			// Contact > Spring back and Bounce: the dent's rebound rate and
			// damping (their standards keep the breast's own).
			float w2 = (float)Math.PI * 2f * Cp.ReboundHz / SbMain.SpringBackTime;
			float zeta = SbMain.BounceZeta(Cp.ReboundZeta);
			SpringK rk = SpringPrep(w2, zeta, num2);
			bool flag4 = false;
			for (int num58 = 0; num58 < ns; num58++)
			{
				SbV3 sbV = D[num58];
				SbV3 y = rbY[num58];
				SbV3 v = rbV[num58];
				if ((sbV.Sqr > 0f || y.Sqr > 0f || v.Sqr > 0f) && Rebound(ref y, ref v, sbV, rbX[num58], ref rk, num2))
				{
					flag4 = true;
				}
				rbY[num58] = y;
				rbV[num58] = v;
				rbX[num58] = sbV;
				D[num58] = y;
				if (y.Sqr > 0f)
				{
					flag2 = true;
				}
			}
			if (flag4)
			{
				flag2 = true;
			}
		}
		PullActive = flag2;
		SubMs[6] = Ms(subAt);
		subAt = Stopwatch.GetTimestamp();
		if (Rec)
		{
			RecordPush(ref recA, push, on);
		}
		if (RiseStep(push, on, sur, num, toW, num2, D, SN))
		{
			flag2 = true;
		}
		if (Rec)
		{
			RecordPush(ref recB, push, on);
		}
		SubMs[7] = Ms(subAt);
		subAt = Stopwatch.GetTimestamp();
		if (ObjectHold(S0, SN, D, have, push, on, num, toW, pullOk: true))
		{
			flag2 = true;
		}
		SubMs[8] = Ms(subAt);
		Touching = num50;
		MaxDispMm = num45;
		StageMs[5] = Ms(timestamp5);
		StepMs = Ms(timestamp);
		for (int num59 = 0; num59 < 7; num59++)
		{
		}
		for (int num60 = 0; num60 < 8; num60++)
		{
		}
		if (Trace)
		{
			float num61 = 0f;
			float num62 = 0f;
			float num63 = 0f;
			for (int num64 = 0; num64 < ns; num64++)
			{
				if (needC[num64] > num61)
				{
					num61 = needC[num64];
				}
				float num65 = ((gripG.Length > num64) ? gripG[num64].Sqr : 0f);
				if (num65 > num63)
				{
					num63 = num65;
				}
			}
			for (int num66 = 0; num66 < nfs && num66 < needF.Length; num66++)
			{
				if (needF[num66] > num62)
				{
					num62 = needF[num66];
				}
			}
			int num67 = 9 * (traceN % 1024);
			traceBuf[num67] = num2 * 1000f;
			traceBuf[num67 + 1] = Touching;
			traceBuf[num67 + 2] = num61;
			traceBuf[num67 + 3] = MaxDispMm;
			traceBuf[num67 + 4] = FineTouching;
			traceBuf[num67 + 5] = num62;
			traceBuf[num67 + 6] = FineMaxMm;
			traceBuf[num67 + 7] = (float)Math.Sqrt(num63) * num;
			traceBuf[num67 + 8] = WorstShortMm;
			traceN++;
		}
		return flag2;
	}

	private void Size()
	{
		if (fc.Length != ns)
		{
			fJ = new int[ns];
			fV = new float[ns];
			fc = new float[ns];
			fcPrev = new float[ns];
			rawD = new float[ns];
			needC = new float[ns];
			needLiveC = new float[ns];
			rbY = new SbV3[ns];
			rbV = new SbV3[ns];
			rbX = new SbV3[ns];
			wA = new double[ns];
			actC = new int[ns];
			hintC = new int[ns];
			t1 = new SbV3[ns];
			t2 = new SbV3[ns];
			coupleD = new SbV3[ns];
			coupleW = new float[ns];
			for (int i = 0; i < ns; i++)
			{
				hintC[i] = -1;
			}
		}
		if (F.Length != 2 * nf)
		{
			int num = 2 * nf;
			F = new float[num];
			dF = new double[num];
			gap = new float[num];
			wF = new double[num];
			lo = new double[num];
			bR = new double[num];
			dR = new double[num];
			Fm = new SbV3[num];
			mNew = new SbV3[num];
			isAct = new bool[num];
			act = new int[num];
			actIdx = new int[num];
			forced = new int[num];
			cpStart = new int[num + 1];
			cpEnd = new int[num];
			cpRow = new int[4096];
			cpVal = new double[4096];
			sx = new double[nf];
			sy = new double[nf];
			sz = new double[nf];
			cFlag = new bool[nf];
			needF = new float[nf];
			needR = new float[nf];
			needK = new float[nf];
			mF = new SbV3[nf];
			hint = new int[nf];
			touch = new float[nf];
			bGap = new float[nf];
			aGap = new float[nf];
			bDir = new SbV3[nf];
			bUse = new bool[nf];
			fP = new SbV3[nf];
			fN = new SbV3[nf];
			uP = new SbV3[nf];
			uN = new SbV3[nf];
			d0 = new SbV3[nf];
			d1 = new SbV3[nf];
			dLast = new SbV3[nf];
			lastValid = false;
			o1 = new SbV3[nf];
			o2 = new SbV3[nf];
			oAny = false;
			fPrevF = new SbV3[nf];
			cand = new int[nf];
			for (int j = 0; j < nf; j++)
			{
				hint[j] = -1;
			}
		}
	}

	private bool RiseStep(SbV3[] push, bool[] on, SbSurfaceSet sur, float mm, float toW, float dt, SbV3[] D, SbV3[] SN)
	{
		if (!uNow && !riseAny)
		{
			return false;
		}
		return RiseCore(push, on, sur, mm, toW, dt, D, SN);
	}

	private bool RiseCore(SbV3[] push, bool[] on, SbSurfaceSet sur, float mm, float toW, float dt, SbV3[] D, SbV3[] SN)
	{
		float riseFinger = Cp.RiseFinger;
		float riseFingerMm = Cp.RiseFingerMm;
		float riseHz = Cp.RiseHz;
		float zeta = Cp.RiseZeta;
		// Touch > Bulge: the share of the pushed-in volume that comes up
		// around the dent.
		float back = Math.Max(0f, Cp.SqueezeOut);
		float volumeWidthMm = Cp.VolumeWidthMm;
		float volumeSmoothMm = Cp.VolumeSmoothMm;
		float volumeMaxMm = VolumeMaxMm;
		float num = volumeMaxMm;
		bool flag = riseFinger > 0f && uNow;
		bool flag2 = uNow;
		if (rY.Length != nf)
		{
			rDep = new float[nf];
			rNar = new float[nf];
			rNarT = new float[nf];
			rTgt = new float[nf];
			rY = new float[nf];
			rV = new float[nf];
			rVec = new SbV3[nf];
			rLim = new float[nf];
		}
		if (vSd.Length != nf)
		{
			vSd = new float[nf];
			vA = new float[nf];
			vM = new float[nf];
			vCap = new float[nf];
			vZ = new float[nf];
			vZT = new float[nf];
			cAreaNow = new float[ns];
		}
		if (cnStart == null)
		{
			RiseRings();
		}
		int num2 = Math.Min(nfs, push.Length);
		float capLim = ((num > 0f) ? num : float.MaxValue);
		for (int i = 0; i < nf; i++)
		{
			rTgt[i] = 0f;
			rLim[i] = capLim;
		}
		vXp = fP;
		if (flag2 && tPreOk && tDPre.Length == ns)
		{
			bool flag3 = false;
			for (int j = 0; j < ns; j++)
			{
				if (flag3)
				{
					break;
				}
				flag3 = D[j].x != tDPre[j].x || D[j].y != tDPre[j].y || D[j].z != tDPre[j].z;
			}
			if (flag3)
			{
				if (vX.Length != nf)
				{
					vX = new SbV3[nf];
					vXN = new SbV3[nf];
				}
				for (int l = 0; l < ns; l++)
				{
					vX[l] = fP[l] + (D[l] - tDPre[l]);
				}
				if (rf != null)
				{
					RefNormals(vX, SN, vXN);
					if (num2 > ns)
					{
						// The first level off the coarse points alone, point by
						// point on the team, as FirstLevel; the finer ones in
						// order after it.
						int nFirst = Math.Min(nfs, num2);
						if (firstCoarse && par != null && nFirst > ns)
						{
							SbV3[] refP = vX;
							SbV3[] refN = vXN;
							SbContactPar.For(par, ns, nFirst, 256, delegate(int a0, int b0, int w)
							{
								rf.Positions(refP, refN, a0, b0);
							});
							if (num2 > nFirst)
							{
								RefPositions(vX, vXN, nFirst, num2);
							}
						}
						else
						{
							RefPositions(vX, vXN, ns, num2);
						}
					}
				}
				vXp = vX;
			}
		}
		SbV3[] array = vXp;
		if (flag2)
		{
			bool moved = false;
			for (int m = 0; m < num2; m++)
			{
				if (!fFree[m])
				{
					rDep[m] = 0f;
					continue;
				}
				SbV3 a = array[m] - uP[m];
				if (on[m])
				{
					a += push[m];
				}
				float num3 = (0f - SbV3.Dot(a, uN[m])) * mm;
				rDep[m] = ((num3 > 0f) ? num3 : 0f);
				vSd[m] = num3;
				moved |= num3 != 0f || on[m];
			}
			if (!moved && !riseAny)
			{
				// A body is near, but no skin point is off its place and
				// nothing is on its way back: no volume was pushed out, so
				// there is none to come up anywhere.
				return false;
			}
			if (flag)
			{
				Array.Copy(rDep, rNar, num2);
				Blur(rNar, rNarT, num2, ringStart, ringList, Passes(riseFingerMm, fEdgeMm), par);
			}
			VolumeTargets(on, push, sur, mm, toW, num2, back, volumeWidthMm, volumeSmoothMm, volumeMaxMm, flag ? riseFinger : 0f);
		}
		float w0 = (float)Math.PI * 2f * riseHz;
		bool flag4 = false;
		float num4 = 0f;
		int num5 = Math.Max(SbContactPar.Helpers + 1, (par == null) ? 1 : par.Takers);
		if (riseActW.Length < num5)
		{
			riseActW = new bool[num5];
			riseMxW = new float[num5];
		}
		bool[] actW = riseActW;
		float[] mxW = riseMxW;
		for (int n = 0; n < actW.Length; n++)
		{
			actW[n] = false;
			mxW[n] = 0f;
		}
		SpringK spring = SpringPrep(w0, zeta, dt);
		SbContactPar.For(par, 0, num2, 128, delegate(int k0, int k1, int wk)
		{
			for (int num18 = k0; num18 < k1; num18++)
			{
				float num19 = rY[num18];
				float num20 = rV[num18];
				float num21 = rTgt[num18];
				if (w0 <= 0f)
				{
					num19 = num21;
					num20 = 0f;
				}
				else if (dt > 0f && (num19 != 0f || num20 != 0f || num21 != 0f))
				{
					SpringApply(ref num19, ref num20, num21, ref spring);
					if (Math.Abs(num19 - num21) < 0.001f && Math.Abs(num20) * dt < 0.001f)
					{
						num19 = num21;
						num20 = 0f;
					}
				}
				float num27 = rLim[num18];
				if (num19 > num27)
				{
					num19 = num27;
					if (num20 > 0f)
					{
						num20 = 0f;
					}
				}
				else if (num19 < 0f - capLim)
				{
					num19 = 0f - capLim;
					if (num20 < 0f)
					{
						num20 = 0f;
					}
				}
				rY[num18] = num19;
				rV[num18] = num20;
				if (num19 > 0.001f || num19 < -0.001f)
				{
					SbV3 sbV2 = uN[num18] * (num19 * toW);
					rVec[num18] = sbV2;
					push[num18] = (on[num18] ? (push[num18] + sbV2) : sbV2);
					on[num18] = true;
					actW[wk] = true;
					if (num19 > mxW[wk])
					{
						mxW[wk] = num19;
					}
				}
				else
				{
					rVec[num18] = default(SbV3);
					if (num20 != 0f)
					{
						actW[wk] = true;
					}
				}
			}
		});
		for (int num8 = 0; num8 < actW.Length; num8++)
		{
			flag4 |= actW[num8];
			if (mxW[num8] > num4)
			{
				num4 = mxW[num8];
			}
		}
		if (rf != null)
		{
			for (int num13 = Math.Max(num2, rf.N0); num13 < nf && num13 < push.Length; num13++)
			{
				int num14 = rf.ParA[num13 - rf.N0];
				int num15 = rf.ParB[num13 - rf.N0];
				SbV3 sbV = (rVec[num14] + rVec[num15]) * 0.5f;
				float num16 = 0.5f * (rLim[num14] + rLim[num15]);
				rLim[num13] = num16;
				float sqr = sbV.Sqr;
				float num17 = num16 * toW;
				if (sqr > num17 * num17 && sqr > 0f)
				{
					sbV *= num17 / (float)Math.Sqrt(sqr);
				}
				rVec[num13] = sbV;
				if (sbV.Sqr > 0f)
				{
					push[num13] = (on[num13] ? (push[num13] + sbV) : sbV);
					on[num13] = true;
				}
			}
		}
		riseAny = flag4;
		return flag4;
	}

	private void VolumeTargets(bool[] on, SbV3[] push, SbSurfaceSet sur, float mm, float toW, int m, float back, float wMm, float sMm, float vMax, float finger)
	{
		float[] array = rFade ?? fFade;
		Array.Clear(cAreaNow, 0, ns);
		for (int i = 0; i + 2 < tri.Length; i += 3)
		{
			int num = tri[i];
			int num2 = tri[i + 1];
			int num3 = tri[i + 2];
			if (num < ns && num2 < ns && num3 < ns)
			{
				SbV3[] array2 = vXp;
				float num4 = (float)Math.Sqrt(SbV3.Cross(array2[num2] - array2[num], array2[num3] - array2[num]).Sqr) * mm * mm / 6f;
				cAreaNow[num] += num4;
				cAreaNow[num2] += num4;
				cAreaNow[num3] += num4;
			}
		}
		if (vDist.Length < m)
		{
			vDist = new float[nf];
		}
		{
			RingLengths();
			float num5 = 0f;
			for (int k = 0; k < m; k++)
			{
				if (fFree[k] && rDep[k] > num5)
				{
					num5 = rDep[k];
				}
			}
			float num6 = Math.Max(1f, 0.5f * num5);
			float num7 = 4f * Math.Max(1f, wMm);
			if (vQ.Length < m + 1)
			{
				vQ = new int[m + 1];
				vInQ = new bool[m];
			}
			int num8 = 0;
			int num9 = 0;
			int num10 = m + 1;
			float[] array3 = vRingLen;
			for (int l = 0; l < m; l++)
			{
				bool flag = fFree[l] && ((l < touch.Length && touch[l] >= 0.5f) || rDep[l] >= num6);
				vDist[l] = (flag ? 0f : float.MaxValue);
				vInQ[l] = flag;
				if (flag)
				{
					vQ[num9++] = l;
				}
			}
			if (num9 == 0 && num5 > 0f)
			{
				for (int n = 0; n < m; n++)
				{
					if (fFree[n] && rDep[n] >= 0.5f * num5)
					{
						vDist[n] = 0f;
						vInQ[n] = true;
						vQ[num9++] = n;
					}
				}
			}
			while (num9 > 0)
			{
				int num11 = vQ[num8];
				num8 = (num8 + 1) % num10;
				num9--;
				vInQ[num11] = false;
				float num12 = vDist[num11];
				for (int num13 = ringStart[num11]; num13 < ringStart[num11 + 1]; num13++)
				{
					int num14 = ringList[num13];
					if (num14 >= m || !fFree[num14])
					{
						continue;
					}
					float num15 = num12 + array3[num13];
					if (num15 < vDist[num14] && !(num15 > num7))
					{
						vDist[num14] = num15;
						if (!vInQ[num14])
						{
							vQ[(num8 + num9++) % num10] = num14;
							vInQ[num14] = true;
						}
					}
				}
			}
		}
		float num16 = Cp.VolumeSolid;
		if (num16 > 1f)
		{
			num16 = 1f;
		}
		bool flag2 = num16 > 0f && C != null;
		float num17 = 0f;
		if (flag2)
		{
			if (vP.Length != ns)
			{
				vP = new float[ns];
				vO = new float[ns];
				vAP = new float[ns];
				vAJ = new int[ns];
			}
			if (vI == null || vI.Length != ns)
			{
				float[] array4 = new float[ns];
				for (int num18 = 0; num18 < ns; num18++)
				{
					if (!free[num18])
					{
						continue;
					}
					double num19 = 0.0;
					for (int num20 = 0; num20 < ns; num20++)
					{
						float num21 = C[((long)num20 * (long)ns + num18) * 3];
						if (num21 > 0f)
						{
							num19 += (double)(num21 * cArea[num20]);
						}
					}
					array4[num18] = (float)num19;
				}
				vI = array4;
			}
			for (int num22 = 0; num22 < ns; num22++)
			{
				vP[num22] = 0f;
			}
			for (int num23 = 0; num23 < m; num23++)
			{
				if (!fFree[num23] || !on[num23])
				{
					continue;
				}
				float num24 = (0f - SbV3.Dot(push[num23], uN[num23])) * mm;
				if (num24 <= 0f)
				{
					continue;
				}
				for (int num25 = 0; num25 < 3; num25++)
				{
					int num26 = phiI[3 * num23 + num25];
					float num27 = phiW[3 * num23 + num25];
					if (num27 > 0f && hatDen[num26] > 0f)
					{
						vP[num26] += num27 * num24 / hatDen[num26];
					}
				}
			}
			for (int num28 = 0; num28 < ns; num28++)
			{
				float num29 = ((CoarseLocal && fc[num28] > 0f) ? (LocalC * C[((long)num28 * (long)ns + num28) * 3] * fc[num28]) : 0f);
				vP[num28] = (vP[num28] + num29) * cAreaNow[num28];
			}
			SolidOut(vP, vO);
			for (int num31 = 0; num31 < ns; num31++)
			{
				if (vO[num31] > num17)
				{
					num17 = vO[num31];
				}
			}
			if (!(num17 > 0f))
			{
				flag2 = false;
			}
		}
		double num32 = 0.0;
		double num33 = 0.0;
		double num35 = 0.0;
		double num36 = 0.0;
		double num37 = 0.0;
		if (vLoc.Length < m)
		{
			vLoc = new float[nf];
		}
		if (vNk.Length < m)
		{
			vNk = new float[nf];
		}
		for (int num38 = 0; num38 < m; num38++)
		{
			float num39 = 0f;
			float num40 = 0f;
			if (fFree[num38])
			{
				for (int num41 = 0; num41 < 3; num41++)
				{
					int num42 = phiI[3 * num38 + num41];
					float num43 = phiW[3 * num38 + num41];
					if (!(num43 <= 0f) && !(hatDen[num42] <= 0f))
					{
						num39 += num43 * cAreaNow[num42] / hatDen[num42];
						if (flag2)
						{
							num40 += num43 * vO[num42];
						}
					}
				}
			}
			vA[num38] = num39;
			vZ[num38] = 0f;
			if (num39 <= 0f)
			{
				vM[num38] = 0f;
				vCap[num38] = 0f;
				vLoc[num38] = 0f;
				continue;
			}
			num32 += (double)(num39 * vSd[num38]);
			float num44 = vDist[num38];
			float num45 = ((num44 < float.MaxValue) ? ((float)Math.Exp((0f - num44) / Math.Max(1f, wMm))) : 0f);
			// The flesh comes up around the touch, not all over the breast:
			// the rise ends between RiseEndFrom and RiseEndTo widths from it.
			// Its tail alone would lift the far side of the breast under a
			// press on the near one.
			if (num45 > 0f)
			{
				float ends = (num44 / Math.Max(1f, wMm) - RiseEndFrom) / (RiseEndTo - RiseEndFrom);
				num45 *= ((ends <= 0f) ? 1f : ((ends >= 1f) ? 0f : (1f - ends * ends * (3f - 2f * ends))));
			}
			vLoc[num38] = num45;
			vM[num38] = (flag2 ? (num40 / num17) : 0f);
			num35 += (double)(num39 * num45);
			float num46 = ((finger > 0f) ? (rNar[num38] - rDep[num38]) : 0f);
			if (num46 < 0f)
			{
				num46 = 0f;
			}
			vNk[num38] = num46 * array[num38] * num45;
			num37 += (double)(num39 * vNk[num38]);
			vCap[num38] = vMax * array[num38];
		}
		if (flag2)
		{
			Blur(vM, vZT, m, ringStart, ringList, Passes(1.3f * cEdgeMm, fEdgeMm), par);
			for (int num47 = 0; num47 < m; num47++)
			{
				vM[num47] *= vLoc[num47];
				if (vA[num47] > 0f)
				{
					num36 += (double)(vA[num47] * vM[num47]);
				}
			}
		}
		double num48 = (double)(flag2 ? (1f - num16) : 1f) / Math.Max(1E-09, num35);
		double num49 = ((flag2 && num36 > 0.0) ? ((double)num16 / num36) : 0.0);
		float num50 = 0f;
		if (num49 == 0.0 && flag2)
		{
			num48 = 1.0 / Math.Max(1E-09, num35);
		}
		double num51 = ((finger > 0f && num37 > 0.0) ? ((double)finger / ((double)finger + 2.0)) : 0.0);
		double num52 = ((num51 > 0.0) ? (num51 / num37) : 0.0);
		num48 *= 1.0 - num51;
		num49 *= 1.0 - num51;
		for (int num53 = 0; num53 < m; num53++)
		{
			float num54 = ((vA[num53] <= 0f) ? 0f : ((float)(num48 * (double)vLoc[num53] + num49 * (double)vM[num53] + num52 * (double)vNk[num53])));
			vM[num53] = num54;
			if (vA[num53] > 0f && num54 > num50)
			{
				num50 = num54;
			}
		}
		num33 = 0.0;
		for (int num55 = 0; num55 < m; num55++)
		{
			if (vA[num55] <= 0f)
			{
				vM[num55] = 0f;
				continue;
			}
			float num56 = array[num55];
			float num57 = ((num50 > 0f) ? (vM[num55] / num50) : 0f);
			vM[num55] = num56 * num56 * num57;
			num33 += (double)(vA[num55] * vM[num55]);
		}
		double num58 = Math.Max(1f, Cp.VolumeLocalMl) * 1000f;
		double want = ((num32 > 0.0) ? (num58 * (1.0 - Math.Exp((double)(0f - back) * num32 / num58))) : 0.0);
		if (vHitFresh && vHit.Length >= m)
		{
			float reachMm = ReachMm;
			SbContactPar.For(par, 0, m, 256, delegate(int a0, int b0, int w)
			{
				for (int num86 = a0; num86 < b0; num86++)
				{
					if (!(vCap[num86] <= 0f))
					{
						SbV3 sbV2 = (on[num86] ? (vXp[num86] + push[num86]) : vXp[num86]);
						if (!vHit[num86])
						{
							float num87 = (float)Math.Sqrt((sbV2 - (fP[num86] + d0[num86] * toW)).Sqr) * mm;
							float num88 = reachMm - num87;
							if (num88 < 0f)
							{
								num88 = 0f;
							}
							if (num88 < vCap[num86])
							{
								vCap[num86] = num88;
							}
						}
						else
						{
							// The body's face nearest to the point stands
							// across b2 from it. Only a face the rise runs
							// toward limits it: by the gap left across b2,
							// to none once the point stands on the face.
							// Coming up along a face or away from it takes
							// the point off it, on the face or not.
							SbV3 b2 = vCn[num86];
							float num90 = SbV3.Dot(uN[num86], b2);
							if (num90 < 0f)
							{
								float num89 = SbV3.Dot(sbV2 - vCp[num86], b2) * mm;
								float num91 = ((num89 > 0f) ? (num89 / Math.Max(0.15f, 0f - num90)) : 0f);
								if (num91 < vCap[num86])
								{
									vCap[num86] = num91;
								}
							}
						}
					}
				}
			});
		}
		else if (sur != null && sur.TriangleCount > 0)
		{
			SbContactPar.For(par, 0, m, 64, delegate(int a0, int b0, int w)
			{
				SbSurfaceSet.Query qr = qs[w];
				for (int num79 = a0; num79 < b0; num79++)
				{
					if (!(vCap[num79] <= 0.05f))
					{
						SbV3 sbV = (on[num79] ? (vXp[num79] + push[num79]) : vXp[num79]);
						float r = (vMax + 1f) * toW;
						if (sur.NearCells(sbV, r) && sur.Closest(sbV, r, -1, out var num80, out var point, out var _, out var _, qr))
						{
							float num82 = num80 * mm;
							if (num82 <= 0f)
							{
								vCap[num79] = 0f;
							}
							else
							{
								SbV3 b = sbV - point;
								float num83 = (float)Math.Sqrt(b.Sqr);
								if (num83 <= 0f)
								{
									vCap[num79] = 0f;
								}
								else
								{
									float num84 = SbV3.Dot(uN[num79], b) / num83;
									if (num84 < 0f)
									{
										float num85 = num82 / Math.Max(0.15f, 0f - num84);
										if (num85 < vCap[num79])
										{
											vCap[num79] = num85;
										}
									}
								}
							}
						}
					}
				}
			});
		}
		float volumeSlope = Cp.VolumeSlope;
		if (volumeSlope > 0f)
		{
			RingLengths();
			if (vQ.Length < m + 1)
			{
				vQ = new int[m + 1];
				vInQ = new bool[m];
			}
			int num59 = 0;
			int num60 = 0;
			int num61 = m + 1;
			float[] array6 = vRingLen;
			for (int num62 = 0; num62 < m; num62++)
			{
				vQ[num60++] = num62;
				vInQ[num62] = true;
			}
			while (num60 > 0)
			{
				int num63 = vQ[num59];
				num59 = (num59 + 1) % num61;
				num60--;
				vInQ[num63] = false;
				float num64 = vCap[num63];
				for (int num65 = ringStart[num63]; num65 < ringStart[num63 + 1]; num65++)
				{
					int num66 = ringList[num65];
					if (num66 >= m)
					{
						continue;
					}
					float num67 = num64 + volumeSlope * array6[num65];
					if (num67 < vCap[num66])
					{
						vCap[num66] = num67;
						if (!vInQ[num66])
						{
							vQ[(num59 + num60++) % num61] = num66;
							vInQ[num66] = true;
						}
					}
				}
			}
		}
		if (!(want > 0.0) || !(num33 > 0.0))
		{
			for (int num68 = 0; num68 < m; num68++)
			{
				rTgt[num68] = 0f;
				rLim[num68] = vCap[num68];
			}
			return;
		}
		double num69 = CapScale(vM, ref want, m);
		for (int num70 = 0; num70 < m; num70++)
		{
			float num71 = vM[num70];
			if (num71 <= 0f)
			{
				vZ[num70] = 0f;
				continue;
			}
			double num72 = num69 * (double)num71;
			vZ[num70] = ((num72 < (double)vCap[num70]) ? ((float)num72) : vCap[num70]);
		}
		if (sMm > 0f)
		{
			Blur(vZ, vZT, m, ringStart, ringList, Passes(sMm, fEdgeMm), par);
		}
		double num73 = 0.0;
		for (int num74 = 0; num74 < m; num74++)
		{
			if (vZ[num74] > vCap[num74])
			{
				vZ[num74] = vCap[num74];
			}
			if (vZ[num74] < 0f)
			{
				vZ[num74] = 0f;
			}
			num73 += (double)(vA[num74] * vZ[num74]);
		}
		if (num73 > 0.0 && Math.Abs(want - num73) > 0.001 * want)
		{
			double num75 = CapScale(vZ, ref want, m);
			num73 = 0.0;
			for (int num76 = 0; num76 < m; num76++)
			{
				double num77 = num75 * (double)vZ[num76];
				vZ[num76] = ((num77 < (double)vCap[num76]) ? ((float)num77) : vCap[num76]);
				num73 += (double)(vA[num76] * vZ[num76]);
			}
		}
		for (int num78 = 0; num78 < m; num78++)
		{
			rTgt[num78] = vZ[num78];
			rLim[num78] = vCap[num78];
		}
	}

    private double CapScale(float[] z, ref double want, int m)
	{
		double num = 0.0;
		double num2 = 0.0;
		double num3 = 0.0;
		for (int i = 0; i < m; i++)
		{
			float num4 = z[i];
			if (!(num4 <= 0f))
			{
				num += (double)(vA[i] * vCap[i]);
				num3 += (double)(vA[i] * num4);
				double num5 = (double)vCap[i] / (double)num4;
				if (num5 > num2)
				{
					num2 = num5;
				}
			}
		}
		if (want > num)
		{
			want = num;
		}
		if (!(want > 0.0) || !(num3 > 0.0))
		{
			return 0.0;
		}
		double num6 = want / num3;
		if (num6 > num2)
		{
			num6 = num2;
		}
		for (int j = 0; j < 40; j++)
		{
			if (!(num2 > num6 * 1.0000001))
			{
				break;
			}
			double num7 = Math.Sqrt(num6 * num2);
			double num8 = 0.0;
			for (int k = 0; k < m; k++)
			{
				float num9 = z[k];
				if (!(num9 <= 0f))
				{
					double num10 = num7 * (double)num9;
					num8 += (double)vA[k] * ((num10 < (double)vCap[k]) ? num10 : ((double)vCap[k]));
				}
			}
			if (num8 < want)
			{
				num6 = num7;
			}
			else
			{
				num2 = num7;
			}
		}
		return num2;
	}

	private void RingLengths()
	{
		if (vRingLen != null && vRingLen.Length == ringList.Length)
		{
			return;
		}
		float[] array = new float[ringList.Length];
		for (int i = 0; i < Math.Min(nfs, ringStart.Length - 1); i++)
		{
			for (int j = ringStart[i]; j < ringStart[i + 1]; j++)
			{
				int num = ringList[j];
				array[j] = ((num < fBind.Length) ? ((float)Math.Sqrt((fBind[i] - fBind[num]).Sqr)) : 0f);
			}
		}
		vRingLen = array;
	}

	private void SolidOut(float[] src, float[] outv)
	{
		int num = 0;
		for (int j = 0; j < ns; j++)
		{
			if (src[j] > 0.001f && free[j] && vI[j] > 1E-06f)
			{
				vAJ[num] = j;
				vAP[num] = src[j] / vI[j];
				num++;
			}
		}
		int na = num;
		int[] aj = vAJ;
		float[] ap = vAP;
		float[] vo = outv;
		float[] Cm = C;
		bool[] fr = free;
		int nn = ns;
		SbContactPar.For(par, 0, ns, 32, delegate(int i0, int i1, int w)
		{
			for (int k = i0; k < i1; k++)
			{
				if (!fr[k])
				{
					vo[k] = 0f;
				}
				else
				{
					double num2 = 0.0;
					long num3 = (long)k * (long)nn;
					for (int l = 0; l < na; l++)
					{
						num2 += (double)(Cm[(num3 + aj[l]) * 3] * ap[l]);
					}
					vo[k] = ((num2 < 0.0) ? ((float)(0.0 - num2)) : 0f);
				}
			}
		});
	}

	private void RiseRings()
	{
		List<int>[] array = new List<int>[ns];
		for (int j = 0; j < ns; j++)
		{
			array[j] = new List<int>(8);
		}
		float[] array2 = new float[ns];
		double num = 0.0;
		int num2 = 0;
		Func<int, SbV3> func = (int i) => new SbV3((float)pos0[3 * i], (float)pos0[3 * i + 1], (float)pos0[3 * i + 2]);
		for (int k = 0; k + 2 < tri.Length; k += 3)
		{
			int num3 = tri[k];
			int num4 = tri[k + 1];
			int num5 = tri[k + 2];
			if (num3 >= ns || num4 >= ns || num5 >= ns)
			{
				continue;
			}
			float num6 = (float)Math.Sqrt(SbV3.Cross(func(num4) - func(num3), func(num5) - func(num3)).Sqr) / 6f;
			array2[num3] += num6;
			array2[num4] += num6;
			array2[num5] += num6;
			for (int l = 0; l < 3; l++)
			{
				int num7 = tri[k + l];
				int num8 = tri[k + (l + 1) % 3];
				if (num7 != num8 && !array[num7].Contains(num8))
				{
					array[num7].Add(num8);
					array[num8].Add(num7);
					num += Math.Sqrt((func(num7) - func(num8)).Sqr);
					num2++;
				}
			}
		}
		int[] array3 = new int[ns + 1];
		for (int m = 0; m < ns; m++)
		{
			array3[m + 1] = array3[m] + array[m].Count;
		}
		int[] array4 = new int[array3[ns]];
		for (int n = 0; n < ns; n++)
		{
			array[n].CopyTo(array4, array3[n]);
		}
		double num9 = 0.0;
		int num10 = 0;
		for (int num11 = 0; num11 < nfs; num11++)
		{
			for (int num12 = ringStart[num11]; num12 < ringStart[num11 + 1]; num12++)
			{
				int num13 = ringList[num12];
				if (num13 > num11 && num13 < nfs)
				{
					num9 += Math.Sqrt((fBind[num11] - fBind[num13]).Sqr);
					num10++;
				}
			}
		}
		cEdgeMm = ((num2 > 0) ? ((float)(num / (double)num2)) : 10f);
		fEdgeMm = ((num10 > 0) ? ((float)(num9 / (double)num10)) : cEdgeMm);
		cArea = array2;
		cnList = array4;
		cnStart = array3;
	}

	private static int Passes(float sigmaMm, float edgeMm)
	{
		if (!(edgeMm > 0f) || !(sigmaMm > 0f))
		{
			return 1;
		}
		int num = (int)Math.Round(4f * sigmaMm * sigmaMm / (edgeMm * edgeMm));
		if (num >= 1)
		{
			if (num <= 64)
			{
				return num;
			}
			return 64;
		}
		return 1;
	}

	/// <summary>passes of the ring average over x (tmp: scratch of the same
	/// length, left with no meaning): each pass reads the last one's values
	/// from one buffer and writes the other; the result ends in x.</summary>
	private static void Blur(float[] x, float[] tmp, int n, int[] st, int[] li, int passes, SbContactPar par = null)
	{
		float[] src = x;
		float[] dst = tmp;
		Action<int, int, int> body2 = delegate(int k0, int k1, int w)
		{
			for (int m = k0; m < k1; m++)
			{
				float num = 0f;
				int num2 = 0;
				for (int num3 = st[m]; num3 < st[m + 1]; num3++)
				{
					int num4 = li[num3];
					if (num4 < n)
					{
						num += src[num4];
						num2++;
					}
				}
				dst[m] = ((num2 > 0) ? (0.5f * src[m] + 0.5f * num / (float)num2) : src[m]);
			}
		};
		for (int l = 0; l < passes; l++)
		{
			SbContactPar.For(par, 0, n, 128, body2);
			float[] swap = src;
			src = dst;
			dst = swap;
		}
		if (src != x)
		{
			Array.Copy(src, x, n);
		}
	}

	private static float Follow(float cur, float target, float up, float down)
	{
		return cur + (target - cur) * ((target > cur) ? up : down);
	}

	private static float Rate(float ms, float dt)
	{
		if (!(ms > 0f))
		{
			return 1f;
		}
		return 1f - (float)Math.Exp((0f - dt) * 1000f / ms);
	}

	private static SbV3 AimIn(SbSurfaceSet obj, SbV3 from, SbV3 cpt, int tri, float d, out float len)
	{
		len = d;
		int[] t = obj.T;
		if (!(SweepAimIn > 0f) || tri < 0 || 3 * tri + 2 >= t.Length)
		{
			return (from - cpt) * (-1f / d);
		}
		SbV3[] v = obj.V;
		SbV3 sbV = (v[t[3 * tri]] + v[t[3 * tri + 1]] + v[t[3 * tri + 2]]) * (1f / 3f) - cpt;
		float num = (float)Math.Sqrt(sbV.Sqr);
		if (!(num > 1E-20f))
		{
			return (from - cpt) * (-1f / d);
		}
		SbV3 sbV2 = cpt + sbV * (Math.Min(SweepAimIn * num, SweepAimIn * d) / num) - from;
		float num2 = (float)Math.Sqrt(sbV2.Sqr);
		if (!(num2 > 1E-20f))
		{
			return (from - cpt) * (-1f / d);
		}
		len = num2;
		return sbV2 * (1f / num2);
	}

	private static float SphereReach(float d2)
	{
		return (float)Math.Sqrt(d2) * 1.0001f + 1E-12f;
	}

	internal static SbV3 ClosestOnTri(SbV3 p, SbV3 a, SbV3 b, SbV3 c)
	{
		SbV3 sbV = b - a;
		SbV3 sbV2 = c - a;
		SbV3 b2 = p - a;
		float num = SbV3.Dot(sbV, b2);
		float num2 = SbV3.Dot(sbV2, b2);
		if (num <= 0f && num2 <= 0f)
		{
			return a;
		}
		SbV3 b3 = p - b;
		float num3 = SbV3.Dot(sbV, b3);
		float num4 = SbV3.Dot(sbV2, b3);
		if (num3 >= 0f && num4 <= num3)
		{
			return b;
		}
		float num5 = num * num4 - num3 * num2;
		if (num5 <= 0f && num >= 0f && num3 <= 0f)
		{
			return a + sbV * (num / (num - num3));
		}
		SbV3 b4 = p - c;
		float num6 = SbV3.Dot(sbV, b4);
		float num7 = SbV3.Dot(sbV2, b4);
		if (num7 >= 0f && num6 <= num7)
		{
			return c;
		}
		float num8 = num6 * num2 - num * num7;
		if (num8 <= 0f && num2 >= 0f && num7 <= 0f)
		{
			return a + sbV2 * (num2 / (num2 - num7));
		}
		float num9 = num3 * num7 - num6 * num4;
		if (num9 <= 0f && num4 - num3 >= 0f && num6 - num7 >= 0f)
		{
			return b + (c - b) * ((num4 - num3) / (num4 - num3 + (num6 - num7)));
		}
		float num10 = 1f / (num9 + num8 + num5);
		return a + sbV * (num8 * num10) + sbV2 * (num5 * num10);
	}

	private void SweepBuild(SbSurfaceSet obj, bool[] have, float toW, float far)
	{
		oSwN = 0;
		oSwAll = false;
		oSwObj = obj;
		oSwTiny = 0.01f * toW;
		oSwKeepZ = SweepFaceKeepMm * toW;
		oSwRootOk = false;
		if (obj.TriangleCount == 0 || free == null)
		{
			return;
		}
		double num = 0.0;
		double num2 = 0.0;
		double num3 = 0.0;
		double num4 = 0.0;
		double num5 = 0.0;
		double num6 = 0.0;
		int num7 = 0;
		int num8 = 0;
		for (int i = 0; i < ns && i < free.Length && i < have.Length; i++)
		{
			if (have[i])
			{
				SbV3 sbV = uP[i];
				if (free[i])
				{
					num4 += (double)sbV.x;
					num5 += (double)sbV.y;
					num6 += (double)sbV.z;
					num8++;
				}
				else
				{
					num += (double)sbV.x;
					num2 += (double)sbV.y;
					num3 += (double)sbV.z;
					num7++;
				}
			}
		}
		if (num7 < 3)
		{
			return;
		}
		SbV3 sbV2 = (ObjRoot = new SbV3((float)(num / (double)num7), (float)(num2 / (double)num7), (float)(num3 / (double)num7)));
		if (num8 >= 3)
		{
			SbV3 sbV3 = sbV2 - new SbV3((float)(num4 / (double)num8), (float)(num5 / (double)num8), (float)(num6 / (double)num8));
			float num9 = (float)Math.Sqrt(sbV3.Sqr);
			if (num9 > 1E-06f * toW)
			{
				oSwAxis = sbV3 * (1f / num9);
				oSwRoot2 = sbV2 + oSwAxis * (ObjRootDepthMm * toW);
				oSwRootOk = true;
			}
		}
		if (!ObjSweepOn)
		{
			return;
		}
		int triangleCount = obj.TriangleCount;
		int num10 = 0;
		SbV3[] v = obj.V;
		int[] t = obj.T;
		oTagIx.Clear();
		float[] triSpheres = obj.TriSpheres;
		int num11 = 0;
		int num12 = -1;
		for (int j = 0; j < triangleCount; j++)
		{
			int num13 = obj.TagOf(j);
			int value;
			if (num12 >= 0 && num13 == num11)
			{
				value = num12;
			}
			else if (!oTagIx.TryGetValue(num13, out value))
			{
				value = -1;
			}
			if (value >= 0)
			{
				oTagLast[value] = j;
			}
			if (value >= 0 && triSpheres != null)
			{
				int num14 = 4 * j;
				float num15 = sbV2.x - triSpheres[num14];
				float num16 = sbV2.y - triSpheres[num14 + 1];
				float num17 = sbV2.z - triSpheres[num14 + 2];
				float num18 = oTagS[value] + triSpheres[num14 + 3];
				if (num15 * num15 + num16 * num16 + num17 * num17 > num18 * num18)
				{
					num11 = num13;
					num12 = value;
					continue;
				}
			}
			SbV3 sbV4 = ClosestOnTri(sbV2, v[t[3 * j]], v[t[3 * j + 1]], v[t[3 * j + 2]]);
			float sqr = (sbV4 - sbV2).Sqr;
			if (value < 0)
			{
				value = num10++;
				oTagIx[num13] = value;
				if (value >= oTagT.Length)
				{
					int newSize = Math.Max(8, 2 * oTagT.Length);
					Array.Resize(ref oTagT, newSize);
					Array.Resize(ref oTagD, newSize);
					Array.Resize(ref oTagC, newSize);
					Array.Resize(ref oTagUsed, newSize);
					Array.Resize(ref oTagS, newSize);
					Array.Resize(ref oTagR, newSize);
				}
				if (value >= oTagFirst.Length)
				{
					Array.Resize(ref oTagFirst, oTagT.Length);
					Array.Resize(ref oTagLast, oTagT.Length);
				}
				oTagT[value] = num13;
				oTagD[value] = sqr;
				oTagC[value] = sbV4;
				oTagUsed[value] = false;
				oTagS[value] = SphereReach(sqr);
				oTagR[value] = j;
				oTagFirst[value] = j;
				oTagLast[value] = j;
			}
			else if (sqr < oTagD[value])
			{
				oTagD[value] = sqr;
				oTagC[value] = sbV4;
				oTagS[value] = SphereReach(sqr);
				oTagR[value] = j;
			}
			num11 = num13;
			num12 = value;
		}
		float num19 = ObjSweepCellMm * toW;
		float num20 = ObjShownReachMm * toW + 2f * num19;
		float num21 = ObjRootMinMm * toW;
		for (int k = 0; k < ObjSweepMaxTags && k < num10; k++)
		{
			int num22 = -1;
			for (int l = 0; l < num10; l++)
			{
				if (!oTagUsed[l] && (num22 < 0 || oTagD[l] < oTagD[num22]))
				{
					num22 = l;
				}
			}
			if (num22 < 0)
			{
				break;
			}
			oTagUsed[num22] = true;
			int num23 = oTagT[num22];
			SbV3 sbV5 = sbV2;
			SbV3 sbV6 = oTagC[num22];
			float num24 = (float)Math.Sqrt(oTagD[num22]);
			int num25 = oTagR[num22];
			if (num24 < num21 || (obj.FirstExit(sbV2, AimIn(obj, sbV2, sbV6, num25, num24, out var len), len + far, qs[0], num23, out var t2, out var point, out var normal, out var entered, out var tag) && !entered))
			{
				if (!oSwRootOk)
				{
					continue;
				}
				sbV5 = oSwRoot2;
				float num26 = float.MaxValue;
				float num27 = float.MaxValue;
				num25 = -1;
				int m = oTagFirst[num22];
				for (int num28 = oTagLast[num22]; m <= num28; m++)
				{
					if (obj.TagOf(m) != num23)
					{
						continue;
					}
					if (triSpheres != null && num26 < float.MaxValue)
					{
						int num29 = 4 * m;
						float num30 = sbV5.x - triSpheres[num29];
						float num31 = sbV5.y - triSpheres[num29 + 1];
						float num32 = sbV5.z - triSpheres[num29 + 2];
						float num33 = num27 + triSpheres[num29 + 3];
						if (num30 * num30 + num31 * num31 + num32 * num32 > num33 * num33)
						{
							continue;
						}
					}
					SbV3 sbV7 = ClosestOnTri(sbV5, v[t[3 * m]], v[t[3 * m + 1]], v[t[3 * m + 2]]);
					float sqr2 = (sbV7 - sbV5).Sqr;
					if (sqr2 < num26)
					{
						num26 = sqr2;
						sbV6 = sbV7;
						num27 = SphereReach(sqr2);
						num25 = m;
					}
				}
				num24 = (float)Math.Sqrt(num26);
				if (num24 < num21 || (obj.FirstExit(sbV5, AimIn(obj, sbV5, sbV6, num25, num24, out len), len + far, qs[0], num23, out t2, out point, out normal, out entered, out tag) && !entered))
				{
					continue;
				}
			}
			SbV3 sbV8 = (sbV5 - sbV6) * (1f / num24);
			if (oSwN >= oSw.Length)
			{
				Array.Resize(ref oSw, oSwN + 4);
			}
			OSweep oSweep = oSw[oSwN] ?? (oSw[oSwN] = new OSweep());
			SbV3 b = ((Math.Abs(sbV8.x) < 0.9f) ? new SbV3(1f, 0f, 0f) : new SbV3(0f, 1f, 0f));
			SbV3 sbV9 = SbV3.Cross(sbV8, b);
			sbV9 *= 1f / (float)Math.Sqrt(sbV9.Sqr);
			SbV3 sbV10 = SbV3.Cross(sbV8, sbV9);
			oSweep.Tag = num23;
			oSweep.A = sbV8;
			oSweep.U = sbV9;
			oSweep.W = sbV10;
			oSweep.HR = SbV3.Dot(sbV5, sbV8);
			float num34 = float.MaxValue;
			float num35 = float.MinValue;
			float num36 = float.MaxValue;
			float num37 = float.MinValue;
			for (int n = 0; n < ns && n < have.Length; n++)
			{
				if (have[n])
				{
					SbV3 a = uP[n];
					float num38 = SbV3.Dot(a, sbV9);
					float num39 = SbV3.Dot(a, sbV10);
					if (num38 < num34)
					{
						num34 = num38;
					}
					if (num38 > num35)
					{
						num35 = num38;
					}
					if (num39 < num36)
					{
						num36 = num39;
					}
					if (num39 > num37)
					{
						num37 = num39;
					}
				}
			}
			if (num34 > num35)
			{
				continue;
			}
			num34 -= num20;
			num36 -= num20;
			num35 += num20;
			num37 += num20;
			float num40 = Math.Max(num19, Math.Max((num35 - num34) / 160f, (num37 - num36) / 160f));
			int num41 = Math.Max(1, (int)Math.Ceiling((num35 - num34) / num40));
			int num42 = Math.Max(1, (int)Math.Ceiling((num37 - num36) / num40));
			oSweep.X0 = num34;
			oSweep.Y0 = num36;
			oSweep.Inv = 1f / num40;
			oSweep.Nx = num41;
			oSweep.Ny = num42;
			int num43 = num41 * num42;
			if (oSweep.Cnt.Length < num43)
			{
				oSweep.Cnt = new int[num43];
				oSweep.Start = new int[num43 + 1];
			}
			else
			{
				Array.Clear(oSweep.Cnt, 0, num43);
			}
			int num44 = 0;
			int num45 = 0;
			if (oSweep.Loc.Length < triangleCount)
			{
				oSweep.Loc = new int[triangleCount];
				for (int num46 = 0; num46 < triangleCount; num46++)
				{
					oSweep.Loc[num46] = -1;
				}
			}
			else if (oSweep.LocNt == triangleCount)
			{
				int[] array = oSweep.Tri;
				for (int num47 = 0; num47 < oSweep.LocN; num47++)
				{
					oSweep.Loc[array[num47]] = -1;
				}
			}
			else
			{
				for (int num48 = 0; num48 < triangleCount; num48++)
				{
					oSweep.Loc[num48] = -1;
				}
			}
			int vertexCount = obj.VertexCount;
			if (oPStamp.Length < vertexCount)
			{
				int num49 = vertexCount + vertexCount / 4 + 64;
				oPx = new float[num49];
				oPy = new float[num49];
				oPz = new float[num49];
				oPStamp = new int[num49];
				oPNow = 0;
			}
			if (++oPNow == int.MaxValue)
			{
				Array.Clear(oPStamp, 0, oPStamp.Length);
				oPNow = 1;
			}
			int num50 = oTagFirst[num22];
			for (int num51 = oTagLast[num22]; num50 <= num51; num50++)
			{
				if (obj.TagOf(num50) != num23)
				{
					continue;
				}
				int num52 = t[3 * num50];
				int num53 = t[3 * num50 + 1];
				int num54 = t[3 * num50 + 2];
				if (oPStamp[num52] != oPNow)
				{
					SbV3 a2 = v[num52];
					oPz[num52] = SbV3.Dot(a2, sbV8);
					oPx[num52] = SbV3.Dot(a2, sbV9) - num34;
					oPy[num52] = SbV3.Dot(a2, sbV10) - num36;
					oPStamp[num52] = oPNow;
				}
				if (oPStamp[num53] != oPNow)
				{
					SbV3 a3 = v[num53];
					oPz[num53] = SbV3.Dot(a3, sbV8);
					oPx[num53] = SbV3.Dot(a3, sbV9) - num34;
					oPy[num53] = SbV3.Dot(a3, sbV10) - num36;
					oPStamp[num53] = oPNow;
				}
				if (oPStamp[num54] != oPNow)
				{
					SbV3 a4 = v[num54];
					oPz[num54] = SbV3.Dot(a4, sbV8);
					oPx[num54] = SbV3.Dot(a4, sbV9) - num34;
					oPy[num54] = SbV3.Dot(a4, sbV10) - num36;
					oPStamp[num54] = oPNow;
				}
				float num55 = oPz[num52];
				float num56 = oPz[num53];
				float num57 = oPz[num54];
				if (num55 >= oSweep.HR && num56 >= oSweep.HR && num57 >= oSweep.HR)
				{
					continue;
				}
				float num58 = oPx[num52];
				float num59 = oPy[num52];
				float num60 = oPx[num53];
				float num61 = oPy[num53];
				float num62 = oPx[num54];
				float num63 = oPy[num54];
				if (!(Math.Abs((num61 - num63) * (num58 - num62) + (num62 - num60) * (num59 - num63)) > 1E-12f))
				{
					continue;
				}
				int num64 = (int)Math.Floor(Math.Min(num58, Math.Min(num60, num62)) * oSweep.Inv);
				int num65 = (int)Math.Floor(Math.Max(num58, Math.Max(num60, num62)) * oSweep.Inv);
				int num66 = (int)Math.Floor(Math.Min(num59, Math.Min(num61, num63)) * oSweep.Inv);
				int num67 = (int)Math.Floor(Math.Max(num59, Math.Max(num61, num63)) * oSweep.Inv);
				if (num65 < 0 || num67 < 0 || num64 >= num41 || num66 >= num42)
				{
					continue;
				}
				if (num64 < 0)
				{
					num64 = 0;
				}
				if (num66 < 0)
				{
					num66 = 0;
				}
				if (num65 >= num41)
				{
					num65 = num41 - 1;
				}
				if (num67 >= num42)
				{
					num67 = num42 - 1;
				}
				if (9 * (num44 + 1) > oSweep.P.Length)
				{
					Array.Resize(ref oSweep.P, Math.Max(576, 2 * oSweep.P.Length));
					Array.Resize(ref oSweep.Tri, oSweep.P.Length / 9);
				}
				if (oSweep.Cb.Length < 4 * (num44 + 1))
				{
					Array.Resize(ref oSweep.Cb, Math.Max(256, 2 * oSweep.Cb.Length));
				}
				oSweep.Cb[4 * num44] = num64;
				oSweep.Cb[4 * num44 + 1] = num65;
				oSweep.Cb[4 * num44 + 2] = num66;
				oSweep.Cb[4 * num44 + 3] = num67;
				int num68 = 9 * num44;
				float[] p = oSweep.P;
				p[num68] = num58;
				p[num68 + 1] = num59;
				p[num68 + 2] = num55;
				p[num68 + 3] = num60;
				p[num68 + 4] = num61;
				p[num68 + 5] = num56;
				p[num68 + 6] = num62;
				p[num68 + 7] = num63;
				p[num68 + 8] = num57;
				oSweep.Tri[num44] = num50;
				oSweep.Loc[num50] = num44;
				num44++;
				num45 += (num65 - num64 + 1) * (num67 - num66 + 1);
				for (int num69 = num66; num69 <= num67; num69++)
				{
					for (int num70 = num64; num70 <= num65; num70++)
					{
						oSweep.Cnt[num69 * num41 + num70]++;
					}
				}
			}
			oSweep.LocN = num44;
			oSweep.LocNt = triangleCount;
			if (num44 == 0)
			{
				continue;
			}
			oSweep.NTri = num44;
			oSweep.Start[0] = 0;
			for (int num71 = 0; num71 < num43; num71++)
			{
				oSweep.Start[num71 + 1] = oSweep.Start[num71] + oSweep.Cnt[num71];
			}
			if (oSweep.Bin.Length < num45)
			{
				oSweep.Bin = new int[num45 + num45 / 2 + 64];
			}
			Array.Clear(oSweep.Cnt, 0, num43);
			int[] cb = oSweep.Cb;
			for (int num72 = 0; num72 < num44; num72++)
			{
				int num73 = cb[4 * num72];
				int num74 = cb[4 * num72 + 1];
				int num75 = cb[4 * num72 + 2];
				int num76 = cb[4 * num72 + 3];
				for (int num77 = num75; num77 <= num76; num77++)
				{
					for (int num78 = num73; num78 <= num74; num78++)
					{
						int num79 = num77 * num41 + num78;
						oSweep.Bin[oSweep.Start[num79] + oSweep.Cnt[num79]++] = num72;
					}
				}
			}
			oSwN++;
		}
		oSwAll = oSwN > 0 && oSwN == num10;
	}

	private bool SweepHits(SbV3 x)
	{
		if (oSwN == 0)
		{
			return false;
		}
		float tOut;
		SbV3 eOut;
		SbV3 nOut;
		SbV3 dOut;
		int tagOut;
		return SweepAt(x, out tOut, out eOut, out nOut, out dOut, out tagOut);
	}

	private bool SweepAt(SbV3 p, out float tOut, out SbV3 eOut, out SbV3 nOut, out SbV3 dOut, out int tagOut)
	{
		int triOut;
		return SweepAt(p, -1, out tOut, out eOut, out nOut, out dOut, out tagOut, out triOut);
	}

	private bool SweepAt(SbV3 p, int pref, out float tOut, out SbV3 eOut, out SbV3 nOut, out SbV3 dOut, out int tagOut, out int triOut)
	{
		tOut = 0f;
		eOut = (nOut = (dOut = default(SbV3)));
		tagOut = 0;
		triOut = -1;
		bool flag = false;
		float num = ((pref >= 0) ? SweepFaceKeep : 0f);
		for (int i = 0; i < oSwN; i++)
		{
			OSweep oSweep = oSw[i];
			float num2 = SbV3.Dot(p, oSweep.A);
			if (num2 >= oSweep.HR)
			{
				continue;
			}
			float num3 = SbV3.Dot(p, oSweep.U) - oSweep.X0;
			float num4 = SbV3.Dot(p, oSweep.W) - oSweep.Y0;
			if (num3 < 0f || num4 < 0f)
			{
				continue;
			}
			int num5 = (int)(num3 * oSweep.Inv);
			int num6 = (int)(num4 * oSweep.Inv);
			if (num5 >= oSweep.Nx || num6 >= oSweep.Ny)
			{
				continue;
			}
			int num7 = num6 * oSweep.Nx + num5;
			float num8 = num2;
			int num9 = -1;
			float near = float.MaxValue;
			float[] p2 = oSweep.P;
			int j = oSweep.Start[num7];
			for (int num10 = oSweep.Start[num7] + oSweep.Cnt[num7]; j < num10; j++)
			{
				int num11 = oSweep.Bin[j];
				int num12 = 9 * num11;
				float num13 = p2[num12];
				float num14 = p2[num12 + 1];
				float num15 = p2[num12 + 3];
				float num16 = p2[num12 + 4];
				float num17 = p2[num12 + 6];
				float num18 = p2[num12 + 7];
				float num19 = 1f / ((num16 - num18) * (num13 - num17) + (num17 - num15) * (num14 - num18));
				float num20 = ((num16 - num18) * (num3 - num17) + (num17 - num15) * (num4 - num18)) * num19;
				if (num20 < -1E-05f)
				{
					continue;
				}
				float num21 = ((num18 - num14) * (num3 - num17) + (num13 - num17) * (num4 - num18)) * num19;
				if (num21 < -1E-05f)
				{
					continue;
				}
				float num22 = 1f - num20 - num21;
				if (!(num22 < -1E-05f))
				{
					float num23 = num20 * p2[num12 + 2] + num21 * p2[num12 + 5] + num22 * p2[num12 + 8];
					if (num23 > num8 && num23 < oSweep.HR)
					{
						num8 = num23;
						num9 = num11;
					}
					if (num23 > num2 && num23 < near && num23 < oSweep.HR)
					{
						near = num23;
					}
				}
			}
			int num24 = -1;
			float num25 = 0f;
			if (num > 0f && pref < oSweep.Loc.Length)
			{
				int num26 = oSweep.Loc[pref];
				if (num26 >= 0 && num26 < oSweep.NTri)
				{
					int num27 = 9 * num26;
					float num28 = p2[num27];
					float num29 = p2[num27 + 1];
					float num30 = p2[num27 + 3];
					float num31 = p2[num27 + 4];
					float num32 = p2[num27 + 6];
					float num33 = p2[num27 + 7];
					float num34 = 1f / ((num31 - num33) * (num28 - num32) + (num32 - num30) * (num29 - num33));
					float num35 = ((num31 - num33) * (num3 - num32) + (num32 - num30) * (num4 - num33)) * num34;
					float num36 = ((num33 - num29) * (num3 - num32) + (num28 - num32) * (num4 - num33)) * num34;
					float num37 = 1f - num35 - num36;
					if (num35 >= 0f - num && num36 >= 0f - num && num37 >= 0f - num)
					{
						num24 = num26;
						num25 = num35 * p2[num27 + 2] + num36 * p2[num27 + 5] + num37 * p2[num27 + 8];
					}
				}
			}
			if (num9 < 0 && num24 >= 0 && num25 > num2 && num25 < oSweep.HR)
			{
				num8 = num25;
				num9 = num24;
			}
			if (num9 < 0)
			{
				continue;
			}
			if (num24 >= 0 && num25 > num2 && num25 < near)
			{
				near = num25;
			}
			// Whose the object is (SbOwnSkin): the skin it lies nearest to.
			// The line to the root runs from the point through the object
			// only by the root's choice of line; an object lying under other
			// skin - a bracelet on an arm across the top of the breast, near
			// the chest - is that skin's, not the nipple's in front, and the
			// point is not dragged through it. Partly the point's, it goes
			// that share of the way.
			float num38 = num8 - num2;
			if (num38 < oSwTiny || (flag && num38 <= tOut))
			{
				continue;
			}
			float cover = ((near < num8) ? near : num8) - num2;
			float own = ((Own != null) ? Own.Share(p.x + oSweep.A.x * cover, p.y + oSweep.A.y * cover, p.z + oSweep.A.z * cover, cover) : 1f);
			if (!(own > 0f))
			{
				continue;
			}
			num38 *= own;
			if (!(num38 < oSwTiny) && (!flag || !(num38 <= tOut)))
			{
				int num39 = oSweep.Tri[num9];
				if (num24 >= 0 && num24 != num9 && num25 < oSweep.HR && Math.Abs(num25 - num8) <= oSwKeepZ)
				{
					num39 = oSweep.Tri[num24];
				}
				SbV3[] v = oSwObj.V;
				int[] t = oSwObj.T;
				SbV3 sbV = v[t[3 * num39]];
				SbV3 sbV2 = SbV3.Cross(v[t[3 * num39 + 1]] - sbV, v[t[3 * num39 + 2]] - sbV);
				float num40 = (float)Math.Sqrt(sbV2.Sqr);
				sbV2 = ((num40 > 1E-20f) ? (sbV2 * (1f / num40)) : oSweep.A);
				if (SbV3.Dot(sbV2, oSweep.A) < 0f)
				{
					sbV2 *= -1f;
				}
				flag = true;
				tOut = num38;
				eOut = p + oSweep.A * num38;
				nOut = sbV2;
				dOut = oSweep.A;
				tagOut = oSweep.Tag;
				triOut = num39;
			}
		}
		return flag;
	}

	private bool ObjectsWanted()
	{
		if (Objects == null || Objects.TriangleCount <= 0)
		{
			return objAny;
		}
		return true;
	}

	private bool OReady()
	{
		if (oR.Length == nf)
		{
			return nf > 0;
		}
		return false;
	}

	private void OSize()
	{
		if (oR.Length != nf)
		{
			oR = new float[nf];
			oD0 = new float[nf];
			oSwHit = new bool[nf];
			oA = new SbV3[nf];
			oM = new SbV3[nf];
			oE = new SbV3[nf];
			oN = new SbV3[nf];
			oSide = new SbV3[nf];
			oKeep = new SbV3[nf];
			oV = new SbV3[nf];
			oT = new SbV3[nf];
			oC = new SbV3[nf];
			oHas = new bool[nf];
			oHeld = new bool[nf];
			oKeepOn = new bool[nf];
			oDom = new bool[nf];
			oIn = new bool[nf];
			objAny = false;
			oPick = new byte[nf];
			oSwTri = new int[nf];
			for (int i = 0; i < nf; i++)
			{
				oSwTri[i] = -1;
			}
			oSideTag = new int[nf];
			oHintN = new int[nf];
			oHintH = new int[nf];
			oList = new int[nf];
			for (int j = 0; j < nf; j++)
			{
				oHintN[j] = -1;
				oHintH[j] = -1;
			}
		}
	}

	private void ObjectRelease()
	{
		if (!OReady())
		{
			objAny = false;
			return;
		}
		oSwN = 0;
		Array.Clear(oPick, 0, oPick.Length);
		for (int i = 0; i < oSwTri.Length; i++)
		{
			oSwTri[i] = -1;
		}
		Array.Clear(oR, 0, nf);
		Array.Clear(oSide, 0, nf);
		Array.Clear(oA, 0, nf);
		Array.Clear(oSideTag, 0, nf);
		Array.Clear(oHas, 0, nf);
		Array.Clear(oHeld, 0, nf);
		Array.Clear(oDom, 0, nf);
		for (int j = 0; j < nf; j++)
		{
			oHintN[j] = -1;
			oHintH[j] = -1;
		}
		bool flag = false;
		for (int k = 0; k < nfs; k++)
		{
			if (flag)
			{
				break;
			}
			flag = oKeepOn[k];
		}
		objAny = flag;
	}

	private void ObjectReset()
	{
		if (OReady())
		{
			ObjectRelease();
			Array.Clear(oKeepOn, 0, nf);
		}
		objAny = false;
	}

	private bool OwnFace(SbV3 nrmFace, SbV3 skinOut)
	{
		return 0f - SbV3.Dot(nrmFace, skinOut) >= ObjFaceMinCos;
	}

	private void ObjectNeeds(bool[] have, float units, float mm, float toW)
	{
		ObjectMs = 0f;
		SbSurfaceSet objects = Objects;
		if (objects == null || objects.TriangleCount == 0)
		{
			if (objAny)
			{
				ObjectRelease();
			}
		}
		else
		{
			NeedsIn(objects, have, mm, toW);
		}
	}

	private void ObjectBoxes(SbSurfaceSet obj, float toW)
	{
		oBxN = -1;
		oBxAt = oBxStep;
		oBxObj = obj;
		float[] triSpheres = obj.TriSpheres;
		if (triSpheres == null)
		{
			return;
		}
		int triangleCount = obj.TriangleCount;
		int num = 0;
		int num2 = 0;
		int num3 = -1;
		oBxIx.Clear();
		if (obj.TriTag.Length < triangleCount)
		{
			return;
		}
		for (int i = 0; i < triangleCount; i++)
		{
			int num4 = obj.TagOf(i);
			int value;
			if (num3 >= 0 && num4 == num2)
			{
				value = num3;
			}
			else if (!oBxIx.TryGetValue(num4, out value))
			{
				value = num++;
				oBxIx[num4] = value;
				if (6 * num > oBx.Length)
				{
					Array.Resize(ref oBx, Math.Max(48, 2 * oBx.Length));
				}
				int num5 = 6 * value;
				oBx[num5] = (oBx[num5 + 1] = (oBx[num5 + 2] = float.MaxValue));
				oBx[num5 + 3] = (oBx[num5 + 4] = (oBx[num5 + 5] = float.MinValue));
			}
			num2 = num4;
			num3 = value;
			int num6 = 4 * i;
			int num7 = 6 * value;
			float num8 = triSpheres[num6 + 3];
			float num9 = triSpheres[num6];
			float num10 = triSpheres[num6 + 1];
			float num11 = triSpheres[num6 + 2];
			if (!(num8 >= 0f) || float.IsInfinity(num8))
			{
				return;
			}
			if (num9 - num8 < oBx[num7])
			{
				oBx[num7] = num9 - num8;
			}
			if (num10 - num8 < oBx[num7 + 1])
			{
				oBx[num7 + 1] = num10 - num8;
			}
			if (num11 - num8 < oBx[num7 + 2])
			{
				oBx[num7 + 2] = num11 - num8;
			}
			if (num9 + num8 > oBx[num7 + 3])
			{
				oBx[num7 + 3] = num9 + num8;
			}
			if (num10 + num8 > oBx[num7 + 4])
			{
				oBx[num7 + 4] = num10 + num8;
			}
			if (num11 + num8 > oBx[num7 + 5])
			{
				oBx[num7 + 5] = num11 + num8;
			}
		}
		float num12 = ObjBoxPadMm * toW;
		for (int j = 0; j < num; j++)
		{
			int num13 = 6 * j;
			float num14 = 0f;
			for (int k = 0; k < 6; k++)
			{
				num14 = Math.Max(num14, Math.Abs(oBx[num13 + k]));
			}
			float num15 = num12 + 1E-06f * num14;
			oBx[num13] -= num15;
			oBx[num13 + 1] -= num15;
			oBx[num13 + 2] -= num15;
			oBx[num13 + 3] += num15;
			oBx[num13 + 4] += num15;
			oBx[num13 + 5] += num15;
		}
		oBxN = num;
	}

	private bool BoxesNear(SbV3 p, float r)
	{
		if (oBxN < 0)
		{
			return true;
		}
		float[] array = oBx;
		float num = r * r;
		for (int i = 0; i < oBxN; i++)
		{
			int num2 = 6 * i;
			float num3 = Math.Max(0f, Math.Max(array[num2] - p.x, p.x - array[num2 + 3]));
			float num4 = Math.Max(0f, Math.Max(array[num2 + 1] - p.y, p.y - array[num2 + 4]));
			float num5 = Math.Max(0f, Math.Max(array[num2 + 2] - p.z, p.z - array[num2 + 5]));
			if (!(num3 * num3 + num4 * num4 + num5 * num5 > num))
			{
				return true;
			}
		}
		return false;
	}

	private bool InBoxes(SbV3 p)
	{
		if (oBxN < 0)
		{
			return true;
		}
		float[] array = oBx;
		for (int i = 0; i < oBxN; i++)
		{
			int num = 6 * i;
			if (!(p.x < array[num]) && !(p.y < array[num + 1]) && !(p.z < array[num + 2]) && !(p.x > array[num + 3]) && !(p.y > array[num + 4]) && !(p.z > array[num + 5]))
			{
				return true;
			}
		}
		return false;
	}

	private void NeedsIn(SbSurfaceSet obj, bool[] have, float mm, float toW)
	{
		long timestamp = Stopwatch.GetTimestamp();
		OSize();
		obj.PrepareQueries(par);
		ObjectBoxes(obj, toW);
		float reach = ObjReachMm * toW;
		float far = ObjMaxPushMm * toW;
		SbV3 lo = obj.Lo;
		SbV3 hi = obj.Hi;
		SweepBuild(obj, have, toW, far);
		SbContactPar.For(par, 0, nfs, 64, delegate(int a0, int b0, int w)
		{
			SbSurfaceSet.Query query = qs[w];
			bool entered = default(bool);
			for (int k = a0; k < b0; k++)
			{
				SbV3 sbV = oA[k];
				int pref = oSwTri[k];
				oSwTri[k] = -1;
				oHas[k] = false;
				oR[k] = 0f;
				oHeld[k] = false;
				oD0[k] = far;
				oSwHit[k] = false;
				SbV3 sbV2 = oSide[k];
				int num4 = oSideTag[k];
				bool flag2 = sbV2.Sqr > 0.25f;
				if (!fFree[k] || !HaveParents(k, have))
				{
					oSide[k] = default(SbV3);
					oSideTag[k] = 0;
				}
				else
				{
					SbV3 sbV3 = uP[k];
					SbV3 sbV4 = uN[k];
					SbV3 sbV5 = sbV4 * -1f;
					if (oSwN > 0 && SweepAt(sbV3, pref, out var tOut, out var eOut, out var nOut, out var dOut, out var _, out var triOut))
					{
						oD0[k] = 0f;
						oSwTri[k] = triOut;
						if (tOut <= far)
						{
							oHas[k] = true;
							oHeld[k] = true;
							oSwHit[k] = true;
							oR[k] = tOut * mm * fFade[k];
							oM[k] = dOut;
							oE[k] = eOut;
							oN[k] = nOut;
						}
						oSide[k] = default(SbV3);
						oSideTag[k] = 0;
						oA[k] = default(SbV3);
					}
					else
					{
						float num5 = BoxDist(sbV3, lo, hi);
						oD0[k] = num5;
						if (num5 > (flag2 ? far : reach))
						{
							oSide[k] = default(SbV3);
							oSideTag[k] = 0;
						}
						else
						{
							float num6 = 0f;
							SbV3 point = default(SbV3);
							SbV3 normal = default(SbV3);
							SbV3 sbV6 = default(SbV3);
							bool flag3 = false;
							int num7 = ((oHintN[k] < obj.TriangleCount) ? oHintN[k] : (-1));
							bool flag4;
							float num8;
							SbV3 point2;
							SbV3 normal2;
							int num9;
							if (num7 >= 0 || BoxesNear(sbV3, reach))
							{
								flag4 = obj.Closest(sbV3, reach, num7, out num8, out point2, out normal2, out num9, query) && num9 >= 0;
							}
							else
							{
								num8 = 0f;
								normal2 = default(SbV3);
								point2 = normal2;
								num9 = -1;
								flag4 = false;
							}
							oHintN[k] = (flag4 ? num9 : (-1));
							int num10 = (flag4 ? obj.TagOf(num9) : 0);
							bool flag5 = flag4 && OwnFace(normal2, sbV4);
							oD0[k] = ((!flag4) ? Math.Max(reach, num5) : ((num8 > 0f) ? num8 : 0f));
							bool flag6 = false;
							bool flag7 = false;
							float t;
							int tag;
							if (flag4 && num8 >= 0f)
							{
								if (flag2 && num10 == num4 && SbV3.Dot(normal2, sbV2) < ObjBackCos && obj.FirstExit(sbV3, sbV2, far, query, num4, out t, out point, out normal, out entered, out tag) && entered && Math.Abs(SbV3.Dot(point - sbV, sbV2)) <= reach)
								{
									flag6 = true;
								}
								else
								{
									if (flag5)
									{
										sbV2 = normal2;
										num4 = num10;
										flag2 = true;
										sbV = point2;
									}
									flag7 = true;
								}
							}
							else if (flag4 && flag2 && flag5 && num10 == num4 && SbV3.Dot(normal2, sbV2) > ObjSideCos)
							{
								point = point2;
								normal = normal2;
								sbV6 = normal2;
								num6 = 0f - num8;
								flag3 = true;
								sbV2 = normal2;
							}
							else if (flag2 && (!flag4 || num10 == num4))
							{
								flag6 = obj.FirstExit(sbV3, sbV2, far, query, num4, out t, out point, out normal, out entered, out tag) && (!entered || Math.Abs(SbV3.Dot(point - sbV, sbV2)) <= reach);
								if (!flag6 && !flag4)
								{
									flag2 = false;
								}
							}
							float tIn;
							SbV3 eIn;
							SbV3 nIn;
							int tg;
							if (flag6)
							{
								float num11 = SbV3.Dot(point - sbV3, sbV2);
								sbV6 = sbV2;
								num6 = num11;
								flag3 = num6 > 0f;
								if (!flag3)
								{
									flag2 = false;
								}
							}
							else if (!flag3 && (flag7 ? (num5 <= 0f) : (flag4 ? (num8 < 0f) : (num5 <= 0f))) && InBoxes(sbV3) && Contained(obj, query, sbV3, sbV4, far, num10, !flag7, out tIn, out eIn, out nIn, out tg))
							{
								if (flag4 && flag5 && num10 == tg && 0f - num8 <= tIn)
								{
									point = point2;
									normal = normal2;
									sbV6 = normal2;
									num6 = 0f - num8;
								}
								else
								{
									point = eIn;
									normal = nIn;
									sbV6 = sbV5;
									num6 = tIn;
								}
								flag3 = num6 > 0f;
								if (flag3)
								{
									sbV2 = normal;
									num4 = tg;
									flag2 = true;
								}
							}
							if (flag3 && num6 > far)
							{
								flag3 = false;
								flag2 = false;
							}
							if (flag3 && oSwRootOk && SbV3.Dot(point - oSwRoot2, oSwAxis) > 0f)
							{
								flag3 = false;
								flag2 = false;
							}
							if (flag3)
							{
								oHas[k] = true;
								oHeld[k] = true;
								oR[k] = num6 * mm * fFade[k];
								oM[k] = sbV6;
								oE[k] = point;
								oN[k] = normal;
								oD0[k] = 0f;
								sbV = point;
							}
							oSide[k] = (flag2 ? sbV2 : default(SbV3));
							oSideTag[k] = (flag2 ? num4 : 0);
							oA[k] = (flag2 ? sbV : default(SbV3));
						}
					}
				}
			}
		});
		int num = 0;
		float num2 = 0f;
		bool flag = false;
		for (int i = 0; i < nfs; i++)
		{
			if (oHas[i])
			{
				num++;
				if (oR[i] > num2)
				{
					num2 = oR[i];
				}
				flag = true;
			}
			else if (oSide[i].Sqr > 0.25f || oKeepOn[i])
			{
				flag = true;
			}
		}
		objAny = flag;
		ObjectMs = Ms(timestamp);
		int num3 = 0;
		if (oSwN > 0)
		{
			for (int j = 0; j < nfs; j++)
			{
				if (oSwHit[j])
				{
					num3++;
				}
			}
		}
	}

	private void MergePass(int a0, int b0, int w)
	{
		SbV3[] array = mSrc;
		SbV3[] array2 = mDst;
		for (int i = a0; i < b0; i++)
		{
			int num = oList[i];
			if (oHas[num])
			{
				array2[num] = array[num];
				continue;
			}
			float num2 = 0f;
			float num3 = 0f;
			float num4 = 0f;
			int num5 = 0;
			for (int j = ringStart[num]; j < ringStart[num + 1]; j++)
			{
				int num6 = ringList[j];
				if (num6 < nfs)
				{
					SbV3 sbV = array[num6];
					num2 += sbV.x;
					num3 += sbV.y;
					num4 += sbV.z;
					num5++;
				}
			}
			SbV3 sbV2 = array[num];
			SbV3 sbV3 = ((num5 > 0) ? new SbV3(0.5f * sbV2.x + 0.5f * num2 / (float)num5, 0.5f * sbV2.y + 0.5f * num3 / (float)num5, 0.5f * sbV2.z + 0.5f * num4 / (float)num5) : sbV2);
			array2[num] = ((sbV3.Sqr < 0.0025f) ? default(SbV3) : sbV3);
		}
	}

	private void ObjectMerge()
	{
		ObjectMergeMs = 0f;
		if (!objAny || !OReady())
		{
			return;
		}
		long timestamp = Stopwatch.GetTimestamp();
		if (mBody == null)
		{
			mBody = MergePass;
		}
		int num = 0;
		for (int i = 0; i < nfs; i++)
		{
			oDom[i] = false;
			oIn[i] = oHas[i];
			oT[i] = default(SbV3);
			if (oHas[i])
			{
				oV[i] = oM[i] * oR[i];
				oList[num++] = i;
			}
			else
			{
				oV[i] = default(SbV3);
			}
		}
		SbV3[] array = oV;
		SbV3[] array2 = oT;
		int num2 = 0;
		for (int j = 0; j < Cp.NeedSmooth; j++)
		{
			if (ringStart == null)
			{
				break;
			}
			if (num <= 0)
			{
				break;
			}
			int num3 = num;
			for (int k = num2; k < num3; k++)
			{
				int num4 = oList[k];
				for (int l = ringStart[num4]; l < ringStart[num4 + 1]; l++)
				{
					int num5 = ringList[l];
					if (num5 < nfs && !oIn[num5] && fFree[num5])
					{
						oIn[num5] = true;
						oList[num++] = num5;
					}
				}
			}
			num2 = num3;
			mSrc = array;
			mDst = array2;
			SbContactPar.For(par, 0, num, 128, mBody);
			SbV3[] array3 = array;
			array = array2;
			array2 = array3;
		}
		mSrc = (mDst = null);
		if (array != oV)
		{
			for (int m = 0; m < num; m++)
			{
				int num6 = oList[m];
				oV[num6] = array[num6];
			}
		}
		for (int n = 0; n < num; n++)
		{
			int num7 = oList[n];
			SbV3 sbV = oV[num7];
			float num8 = (float)Math.Sqrt(sbV.Sqr);
			if (!(num8 < 0.05f) && !(num8 <= needR[num7]))
			{
				needR[num7] = num8;
				mF[num7] = sbV * (1f / num8);
				oKeep[num7] = mF[num7];
				oKeepOn[num7] = true;
				oDom[num7] = true;
			}
		}
		ObjectMergeMs = Ms(timestamp);
	}

	private void ObjectKeepDirs()
	{
		if (!objAny || !OReady())
		{
			return;
		}
		bool flag = false;
		for (int i = 0; i < nfs; i++)
		{
			if (!oKeepOn[i] || oDom[i])
			{
				flag |= oKeepOn[i];
			}
			else if (needF[i] > 0f && needR[i] < needF[i])
			{
				mF[i] = oKeep[i];
				flag = true;
			}
			else
			{
				oKeepOn[i] = false;
			}
		}
		if (flag || (Objects != null && Objects.TriangleCount != 0))
		{
			return;
		}
		for (int j = 0; j < nfs; j++)
		{
			if (flag)
			{
				break;
			}
			flag = oHas[j] || oSide[j].Sqr > 0.25f;
		}
		objAny = flag;
	}

	private void ObjectCoarse()
	{
		if (!objAny || !OReady())
		{
			return;
		}
		float depthReachMm = DepthReachMm;
		for (int i = 0; i < ns && i < nfs; i++)
		{
			if (!oHas[i] || !free[i])
			{
				continue;
			}
			float num = (0f - oR[i]) * SbV3.Dot(oM[i], uN[i]);
			if (num > 0f)
			{
				if (num > depthReachMm)
				{
					num = depthReachMm;
				}
				if (num > rawD[i])
				{
					rawD[i] = num;
				}
			}
		}
	}

	private bool ObjectHold(SbV3[] S0, SbV3[] SN, SbV3[] D, bool[] have, SbV3[] push, bool[] on, float mm, float toW, bool pullOk)
	{
		ObjectHoldMaxMm = 0f;
		ObjectHoldMs = 0f;
		SbSurfaceSet objects = Objects;
		if (objects == null || objects.TriangleCount == 0 || !OReady())
		{
			return false;
		}
		return HoldIn(objects, S0, SN, D, have, push, on, mm, toW, pullOk);
	}

	private bool HoldIn(SbSurfaceSet obj, SbV3[] S0, SbV3[] SN, SbV3[] D, bool[] have, SbV3[] push, bool[] on, float mm, float toW, bool pullOk)
	{
		long timestamp = Stopwatch.GetTimestamp();
		int num = Math.Min(nfs, Math.Min(push.Length, on.Length));
		float sr = ObjShownReachMm * toW;
		float far = ObjMaxPushMm * toW;
		SbV3 lo = obj.Lo;
		SbV3 hi = obj.Hi;
		if (oBxAt != oBxStep || oBxObj != obj)
		{
			ObjectBoxes(obj, toW);
		}
		if (oX.Length != nf)
		{
			oX = new SbV3[nf];
			oXN = new SbV3[nf];
		}
		SbV3[] sh = oX;
		for (int i = 0; i < ns; i++)
		{
			sh[i] = S0[i] + D[i];
		}
		if (rf != null)
		{
			RefNormals(sh, SN, oXN);
			FirstLevel(sh, oXN);
		}
		SbContactPar.For(par, 0, num, 64, delegate(int a0, int b0, int w)
		{
			SbSurfaceSet.Query q2 = qs[w];
			for (int num26 = a0; num26 < b0; num26++)
			{
				oC[num26] = default(SbV3);
				byte b = oPick[num26];
				oPick[num26] = 0;
				if (fFree[num26] && HaveParents(num26, have))
				{
					SbV3 sbV13 = sh[num26] + (on[num26] ? push[num26] : default(SbV3));
					if (oHas[num26] || !((sbV13 - uP[num26]).Sqr < oD0[num26] * oD0[num26]) || SweepHits(sbV13))
					{
						SbV3 sbV14 = default(SbV3);
						if (oHas[num26])
						{
							float num27 = SbV3.Dot(sbV13 - oE[num26], oN[num26]);
							if (num27 < 0f)
							{
								sbV14 = oN[num26] * (0f - num27);
							}
							if (oSwRootOk && sbV14.Sqr > 0f && SbV3.Dot(sbV13 + sbV14 - oSwRoot2, oSwAxis) > 0f)
							{
								sbV14 = default(SbV3);
							}
						}
						SbV3 sbV15 = HoldOut(obj, q2, num26, sbV13, sr, far, lo, hi);
						float sqr5 = sbV14.Sqr;
						float sqr6 = sbV15.Sqr;
						int num28 = ((!(sqr6 > sqr5)) ? 1 : 2);
						if (sqr5 > 0f && sqr6 > 0f && HoldPickBand > 0f)
						{
							float num29 = (1f + HoldPickBand) * (1f + HoldPickBand);
							if (b == 1 && num28 == 2 && sqr6 < sqr5 * num29)
							{
								num28 = 1;
							}
							else if (b == 2 && num28 == 1 && sqr5 < sqr6 * num29)
							{
								num28 = 2;
							}
						}
						if (sqr5 > 0f || sqr6 > 0f)
						{
							oPick[num26] = (byte)num28;
						}
						oC[num26] = ((num28 == 2) ? sbV15 : sbV14);
					}
				}
			}
		});
		int num2 = 0;
		for (int j = 0; j < num; j++)
		{
			if (oC[j].Sqr > 0f)
			{
				num2++;
			}
		}
		if (num2 == 0)
		{
			ObjectHoldMs = Ms(timestamp);
			return false;
		}
		SbV3[] array = oV;
		SbV3[] array2 = oT;
		Array.Copy(oC, array, num);
		for (int k = 0; k < ObjHoldPasses; k++)
		{
			if (ringStart == null)
			{
				break;
			}
			for (int l = 0; l < num; l++)
			{
				bool flag = oC[l].Sqr > 0f;
				if (flag && (!HoldSpreadSmooth || !oSwAll || l >= oSwHit.Length || !oSwHit[l]))
				{
					array2[l] = oC[l];
					continue;
				}
				if (!fFree[l])
				{
					array2[l] = (flag ? oC[l] : default(SbV3));
					continue;
				}
				float num3 = 0f;
				float num4 = 0f;
				float num5 = 0f;
				int num6 = 0;
				for (int m = ringStart[l]; m < ringStart[l + 1]; m++)
				{
					int num7 = ringList[m];
					if (num7 < num)
					{
						SbV3 sbV = array[num7];
						num3 += sbV.x;
						num4 += sbV.y;
						num5 += sbV.z;
						num6++;
					}
				}
				SbV3 sbV2 = array[l];
				SbV3 sbV3 = ((num6 > 0) ? new SbV3(0.5f * sbV2.x + 0.5f * num3 / (float)num6, 0.5f * sbV2.y + 0.5f * num4 / (float)num6, 0.5f * sbV2.z + 0.5f * num5 / (float)num6) : sbV2);
				if (flag)
				{
					float sqr = oC[l].Sqr;
					float sqr2 = sbV3.Sqr;
					if (!(sqr2 > sqr))
					{
						array2[l] = oC[l];
						continue;
					}
					float num8 = (float)Math.Sqrt(sqr / sqr2);
					float num9 = num8 * num8 * (3f - 2f * num8);
					float num10 = (float)Math.Sqrt(sqr);
					SbV3 sbV4 = oC[l] * (1f / num10);
					SbV3 sbV5 = oC[l] * num9 + sbV3 * (1f - num9);
					float num11 = SbV3.Dot(sbV5, sbV4);
					if (num11 < num10)
					{
						sbV5 += sbV4 * (num10 - num11);
					}
					array2[l] = sbV5;
				}
				else
				{
					array2[l] = sbV3;
				}
			}
			SbV3[] array3 = array;
			array = array2;
			array2 = array3;
		}
		float num12 = 1E-05f * toW;
		float tiny2 = num12 * num12;
		SbV3[] fin = array;
		SbContactPar.For(par, 0, num, 64, delegate(int a0, int b0, int w)
		{
			SbSurfaceSet.Query q = qs[w];
			for (int num24 = a0; num24 < b0; num24++)
			{
				if (!(fin[num24].Sqr <= tiny2) && fFree[num24] && HaveParents(num24, have))
				{
					SbV3 sbV11 = sh[num24] + (on[num24] ? push[num24] : default(SbV3)) + fin[num24];
					SbV3 sbV12;
					if (oC[num24].Sqr > 0f)
					{
						sbV12 = default(SbV3);
						for (int num25 = 0; num25 < ObjSweepRechecks; num25++)
						{
							if (oSwN <= 0)
							{
								break;
							}
							if (!SweepAt(sbV11 + sbV12, out var tOut, out var _, out var _, out var dOut, out var _))
							{
								break;
							}
							if (tOut > far)
							{
								break;
							}
							sbV12 += dOut * tOut;
						}
					}
					else
					{
						sbV12 = HoldOut(obj, q, num24, sbV11, sr, far, lo, hi);
					}
					if (sbV12.Sqr > 0f)
					{
						fin[num24] += sbV12;
					}
				}
			}
		});
		for (int n = 0; n < num; n++)
		{
			SbV3 sbV6 = fin[n];
			oC[n] = ((sbV6.Sqr > tiny2) ? sbV6 : default(SbV3));
		}
		for (int num13 = num; num13 < nf; num13++)
		{
			oC[num13] = default(SbV3);
		}
		if (rf != null)
		{
			for (int num14 = nfs; num14 < nf; num14++)
			{
				int num15 = rf.ParA[num14 - ns];
				int num16 = rf.ParB[num14 - ns];
				oC[num14] = new SbV3(0.5f * (oC[num15].x + oC[num16].x), 0.5f * (oC[num15].y + oC[num16].y), 0.5f * (oC[num15].z + oC[num16].z));
			}
		}
		bool flag2 = false;
		for (int num17 = 0; num17 < ns && num17 < coupleW.Length && num17 < num; num17++)
		{
			SbV3 sbV7 = oC[num17];
			float sqr3 = sbV7.Sqr;
			if (sqr3 <= tiny2)
			{
				continue;
			}
			float num18 = (float)Math.Sqrt(sqr3);
			float num19 = num18 * mm / Math.Max(0.1f, CoupleNeedMm);
			float num20 = ((num19 >= 1f) ? 1f : (num19 * num19 * (3f - 2f * num19)));
			SbV3 sbV8 = D[num17] + (on[num17] ? push[num17] : default(SbV3)) + sbV7;
			if (coupleW[num17] > 0f)
			{
				SbV3 sbV9 = sbV7 * (1f / num18);
				float num21 = SbV3.Dot(sbV8 - coupleD[num17], sbV9);
				if (num21 > 0f)
				{
					coupleD[num17] += sbV9 * num21;
				}
			}
			else
			{
				coupleD[num17] = sbV8;
			}
			if (num20 > coupleW[num17])
			{
				coupleW[num17] = num20;
			}
			flag2 = true;
		}
		if (flag2 && pullOk)
		{
			PullActive = true;
		}
		float num22 = 0f;
		for (int num23 = 0; num23 < nf && num23 < push.Length && num23 < on.Length; num23++)
		{
			SbV3 sbV10 = oC[num23];
			float sqr4 = sbV10.Sqr;
			if (!(sqr4 <= tiny2))
			{
				push[num23] = (on[num23] ? push[num23] : default(SbV3)) + sbV10;
				on[num23] = true;
				if (num23 < num && sqr4 > num22)
				{
					num22 = sqr4;
				}
			}
		}
		ObjectHoldMaxMm = (float)Math.Sqrt(num22) * mm;
		ObjectHoldMs = Ms(timestamp);
		return true;
	}

	private SbV3 HoldOut(SbSurfaceSet obj, SbSurfaceSet.Query q, int k, SbV3 x, float sr, float far, SbV3 lo, SbV3 hi)
	{
		if (oSwN > 0 && SweepAt(x, out var tOut, out var _, out var _, out var dOut, out var _))
		{
			if (!(tOut <= far))
			{
				return default(SbV3);
			}
			return dOut * tOut;
		}
		if (HoldSweepOnly && oSwAll && oSwN > 0 && k < oSwHit.Length && oSwHit[k])
		{
			return default(SbV3);
		}
		SbV3 sbV = HoldSides(obj, q, k, x, sr, far, lo, hi);
		// The surface's share (SbSurfaceSnapshot.Shares): another character's
		// soft breast gives way too, so this one goes only halfway out of its
		// undented shape - both do, and they meet at their surfaces. Out in
		// full, each would give way to the other's whole shape and a gap of
		// both dents would stand between them.
		int ht = oHintH[k];
		if (sbV.Sqr > 0f && ht >= 0 && ht < obj.TriangleCount && ht < obj.TShare.Length)
		{
			float shr = obj.TShare[ht];
			if (shr > 0f && shr < 1f)
			{
				sbV = sbV * shr;
			}
		}
		if (!oSwRootOk || !(sbV.Sqr > 0f) || !(SbV3.Dot(x + sbV - oSwRoot2, oSwAxis) > 0f))
		{
			return sbV;
		}
		return default(SbV3);
	}

	private SbV3 HoldSides(SbSurfaceSet obj, SbSurfaceSet.Query q, int k, SbV3 x, float sr, float far, SbV3 lo, SbV3 hi)
	{
		float num = BoxDist(x, lo, hi);
		if (num > sr)
		{
			return default(SbV3);
		}
		SbV3 sbV = oSide[k];
		int num2 = oSideTag[k];
		bool flag = sbV.Sqr > 0.25f;
		SbV3 sbV2 = uN[k];
		int num3 = ((oHintH[k] < obj.TriangleCount) ? oHintH[k] : (-1));
		bool flag2;
		float num4;
		SbV3 normal;
		int num5;
		if (num3 >= 0 || BoxesNear(x, sr))
		{
			flag2 = obj.Closest(x, sr, num3, out num4, out var _, out normal, out num5, q) && num5 >= 0;
		}
		else
		{
			num4 = 0f;
			normal = default(SbV3);
			num5 = -1;
			flag2 = false;
		}
		oHintH[k] = (flag2 ? num5 : (-1));
		int num6 = (flag2 ? obj.TagOf(num5) : 0);
		bool flag3 = flag2 && OwnFace(normal, sbV2);
		bool flag4 = flag2 && num4 >= 0f;
		float t;
		SbV3 point2 = default(SbV3);
		SbV3 normal2;
		bool entered = default(bool);
		int tag;
		if (flag4)
		{
			if (flag && num6 == num2 && SbV3.Dot(normal, sbV) < ObjBackCos && obj.FirstExit(x, sbV, far, q, num2, out t, out point2, out normal2, out entered, out tag) && entered && Math.Abs(SbV3.Dot(point2 - oA[k], sbV)) <= sr)
			{
				return sbV * SbV3.Dot(point2 - x, sbV);
			}
			if (num > 0f)
			{
				return default(SbV3);
			}
		}
		else
		{
			if (!flag2 && num > 0f)
			{
				return default(SbV3);
			}
			if (flag && (!flag2 || num6 == num2))
			{
				if (flag2 && flag3 && SbV3.Dot(normal, sbV) > ObjSideCos)
				{
					return normal * (0f - num4);
				}
				if (obj.FirstExit(x, sbV, far, q, num2, out t, out point2, out normal2, out entered, out tag) && (!entered || Math.Abs(SbV3.Dot(point2 - oA[k], sbV)) <= sr))
				{
					return sbV * SbV3.Dot(point2 - x, sbV);
				}
			}
		}
		if (!InBoxes(x) || !Contained(obj, q, x, sbV2, far, num6, !flag4, out var tIn, out var _, out var _, out var tg))
		{
			return default(SbV3);
		}
		if (flag2 && flag3 && num6 == tg && 0f - num4 <= tIn)
		{
			return normal * (0f - num4);
		}
		return sbV2 * (0f - tIn);
	}

	private bool Contained(SbSurfaceSet obj, SbSurfaceSet.Query q, SbV3 p, SbV3 n, float far, int tag, bool testTag, out float tIn, out SbV3 eIn, out SbV3 nIn, out int tg)
	{
		SbV3 d = n * -1f;
		tg = 0;
		if (testTag && tag != 0 && obj.FirstExit(p, d, far, q, tag, out tIn, out eIn, out nIn, out var entered, out var tag2) && !entered && obj.FirstExit(p, n, far, q, tag, out var t, out var point, out var normal, out var entered2, out tag2) && !entered2)
		{
			tg = tag;
			return true;
		}
		if (!obj.FirstExit(p, d, far, q, 0, out tIn, out eIn, out nIn, out entered, out var tag3))
		{
			return false;
		}
		if (!entered && tag3 != 0 && tag3 != tag && obj.FirstExit(p, n, far, q, tag3, out t, out point, out normal, out entered2, out tag2) && !entered2)
		{
			tg = tag3;
			return true;
		}
		if (!obj.FirstExit(p, n, far, q, 0, out t, out point, out normal, out entered2, out var tag4) || entered2 || tag4 == 0 || tag4 == tag)
		{
			return false;
		}
		if (obj.FirstExit(p, d, far, q, tag4, out tIn, out eIn, out nIn, out entered, out tag2) && !entered)
		{
			tg = tag4;
			return true;
		}
		return false;
	}

	private static float BoxDist(SbV3 p, SbV3 lo, SbV3 hi)
	{
		float num = Math.Max(0f, Math.Max(lo.x - p.x, p.x - hi.x));
		float num2 = Math.Max(0f, Math.Max(lo.y - p.y, p.y - hi.y));
		float num3 = Math.Max(0f, Math.Max(lo.z - p.z, p.z - hi.z));
		return (float)Math.Sqrt(num * num + num2 * num2 + num3 * num3);
	}

	/// <summary>The part's own skin as this solve meets it, when it keeps
	/// one: a body lying under the skin is taken by the skin it lies
	/// nearest to (SbSurfaceSet.LineNeed).</summary>
	internal SbOwnSkin Own;

	private void LineNeeds(SbV3[] S, SbV3[] SN, bool[] have, SbSurfaceSet sur, float units, float mm, float toW, float dt)
	{
		long subAt = Stopwatch.GetTimestamp();
		for (int i = 0; i < nfs; i++)
		{
			needR[i] = 0f;
		}
		bool flag = sur != null && sur.TriangleCount > 0;
		uNow = flag || needsLeft || riseAny || ObjectsWanted();
		if (uNow)
		{
			for (int j = 0; j < ns; j++)
			{
				uP[j] = S[j];
			}
			if (rf != null)
			{
				RefNormals(uP, SN, uN);
				FirstLevel(uP, uN);
			}
			else
			{
				for (int k = 0; k < ns; k++)
				{
					uN[k] = SN[k];
				}
			}
			for (int l = 0; l < nfs; l++)
			{
				mF[l] = uN[l] * -1f;
			}
		}
		SubMs[0] = Ms(subAt);
		subAt = Stopwatch.GetTimestamp();
		if (flag)
		{
			SbV3 lo = sur.Lo;
			SbV3 hi = sur.Hi;
			float upW = SbSurfaceSet.UpM * units;
			SbContactPar.For(par, 0, nfs, 64, delegate(int a0, int b0, int w)
			{
				SbSurfaceSet.Query query = qs[w];
				for (int num8 = a0; num8 < b0; num8++)
				{
					if (fFree[num8] && HaveParents(num8, have))
					{
						SbV3 p = uP[num8];
						SbV3 n2 = uN[num8];
						float dmax = DeepShare * ThickAt(num8) * toW;
						float num9 = sur.LineDepth(units);
						float val = p.x - n2.x * num9;
						float val2 = p.y - n2.y * num9;
						float val3 = p.z - n2.z * num9;
						float val4 = p.x + n2.x * upW;
						float val5 = p.y + n2.y * upW;
						float val6 = p.z + n2.z * upW;
						if (!(Math.Max(val, val4) < lo.x) && !(Math.Min(val, val4) > hi.x) && !(Math.Max(val2, val5) < lo.y) && !(Math.Min(val2, val5) > hi.y) && !(Math.Max(val3, val6) < lo.z) && !(Math.Min(val3, val6) > hi.z) && sur.LineNeed(p, n2, dmax, units, FaceZero, FaceFull, out var need, out var _, query, Own))
						{
							needR[num8] = need * mm * fFade[num8];
						}
					}
				}
			});
		}
		SubMs[1] = Ms(subAt);
		subAt = Stopwatch.GetTimestamp();
		if (uNow)
		{
			ObjectNeeds(have, units, mm, toW);
		}
		SubMs[2] = Ms(subAt);
		subAt = Stopwatch.GetTimestamp();
		bool flag2 = false;
		for (int m = 0; m < nfs; m++)
		{
			if (needR[m] != 0f)
			{
				flag2 = true;
				break;
			}
		}
		if (flag2 && NeedKeep > 0f && Cp.NeedSmooth > 0 && NeedKeepAt <= 0)
		{
			Array.Copy(needR, needK, nfs);
		}
		float[] src = needR;
		float[] dst = needT;
		float keepK = 0f;
		float[] nk = needK;
		bool keep = false;
		Action<int, int, int> body = delegate(int a0, int b0, int w)
		{
			float[] array2 = src;
			float[] array3 = dst;
			bool flag4 = keep;
			for (int num3 = a0; num3 < b0; num3++)
			{
				float num4 = 0f;
				int num5 = 0;
				for (int num6 = ringStart[num3]; num6 < ringStart[num3 + 1]; num6++)
				{
					num4 += array2[ringList[num6]];
					num5++;
				}
				array3[num3] = ((num5 > 0 && array2[num3] + num4 > 0f) ? (0.5f * array2[num3] + 0.5f * num4 / (float)num5) : array2[num3]);
				if (flag4)
				{
					float num7 = keepK * nk[num3];
					if (num7 > array3[num3])
					{
						array3[num3] = num7;
					}
				}
				array3[num3] = ((array3[num3] < 0.05f) ? 0f : array3[num3]);
			}
		};
		for (int n = 0; n < Cp.NeedSmooth && flag2; n++)
		{
			keepK = NeedKeep;
			keep = keepK > 0f && n >= NeedKeepAt;
			SbContactPar.For(par, 0, nfs, 128, body);
			float[] array = src;
			src = dst;
			dst = array;
			if (NeedKeep > 0f && n + 1 == NeedKeepAt)
			{
				Array.Copy(src, nk, nfs);
			}
		}
		if (src != needR)
		{
			Array.Copy(src, needR, nfs);
		}
		SubMs[3] = Ms(subAt);
		subAt = Stopwatch.GetTimestamp();
		ObjectMerge();
		float up = 1f;
		float down = Rate(Cp.FineDownMs * SbMain.SpringBackTime, dt);
		bool flag3 = false;
		for (int num = 0; num < nfs; num++)
		{
			float num2 = Follow(needF[num], needR[num], up, down);
			needF[num] = ((num2 < 0.05f) ? 0f : num2);
			flag3 |= needF[num] > 0f;
		}
		ObjectKeepDirs();
		needsLeft = flag3;
		SubMs[4] = Ms(subAt);
	}

	private void DepthNeed(SbV3[] S, SbV3[] SN, bool[] have, SbSurfaceSet sur, float mm, float toW, float dt)
	{
		bool on = sur != null && sur.TriangleCount > 0;
		float reach = DepthReachMm * toW;
		float up = 1f;
		float down = Rate(Cp.NeedDownMs * SbMain.SpringBackTime, dt);
		int nc = (Colliders ? colN : 0);
		float[] cr = colRows;
		if (nc > 0)
		{
			if (colBox.Length < 6 * nc)
			{
				colBox = new float[6 * nc];
			}
			for (int i = 0; i < nc; i++)
			{
				int num = 14 * i;
				float num2 = cr[num + 13];
				float num3 = float.MaxValue;
				float num4 = float.MaxValue;
				float num5 = float.MaxValue;
				float num6 = float.MinValue;
				float num7 = float.MinValue;
				float num8 = float.MinValue;
				for (int j = 0; j < 4; j++)
				{
					float num9 = cr[num + 1 + 3 * j];
					float num10 = cr[num + 2 + 3 * j];
					float num11 = cr[num + 3 + 3 * j];
					if (num9 < num3)
					{
						num3 = num9;
					}
					if (num9 > num6)
					{
						num6 = num9;
					}
					if (num10 < num4)
					{
						num4 = num10;
					}
					if (num10 > num7)
					{
						num7 = num10;
					}
					if (num11 < num5)
					{
						num5 = num11;
					}
					if (num11 > num8)
					{
						num8 = num11;
					}
				}
				colBox[6 * i] = num3 - num2;
				colBox[6 * i + 1] = num4 - num2;
				colBox[6 * i + 2] = num5 - num2;
				colBox[6 * i + 3] = num6 + num2;
				colBox[6 * i + 4] = num7 + num2;
				colBox[6 * i + 5] = num8 + num2;
			}
		}
		SbContactPar.For(par, 0, ns, 32, delegate(int a0, int b0, int w)
		{
			SbSurfaceSet.Query query = qs[w];
			for (int num19 = a0; num19 < b0; num19++)
			{
				float num20 = 0f;
				bool flag2 = needC[num19] > 0f;
				for (int num21 = hatStart[num19]; num21 < hatStart[num19 + 1]; num21++)
				{
					if (flag2)
					{
						break;
					}
					flag2 = needR[hatList[num21]] > 0f;
				}
				if (on && flag2 && free[num19] && have[num19] && sur.NearCells(S[num19], reach))
				{
					if (sur.Closest(S[num19], reach, hintC[num19], out var num22, out var _, out var nearN, out var num23, query))
					{
						hintC[num19] = num23;
						// Past the middle of a hand or a finger the nearest
						// face is its back; the dent goes in along the skin,
						// out of the body through the face it went in by.
						if (num22 < 0f && !SbLowerTissue.FacesSkin(nearN, SN[num19]) && sur.ClosestFacing(S[num19], reach, SN[num19], out var gapIn, out var _, out var _, out var _, query) && gapIn < num22)
						{
							num22 = gapIn;
						}
						if (num22 < 0f)
						{
							num20 = (0f - num22) * mm;
						}
					}
					else
					{
						hintC[num19] = -1;
					}
				}
				if (nc > 0 && free[num19] && have[num19])
				{
					SbV3 sbV = S[num19];
					for (int num24 = 0; num24 < nc; num24++)
					{
						int num25 = 6 * num24;
						if (!(sbV.x < colBox[num25]) && !(sbV.y < colBox[num25 + 1]) && !(sbV.z < colBox[num25 + 2]) && !(sbV.x > colBox[num25 + 3]) && !(sbV.y > colBox[num25 + 4]) && !(sbV.z > colBox[num25 + 5]))
						{
							SbContactSolid.Closest(cr, num24, sbV.x, sbV.y, sbV.z, out var qx, out var qy, out var qz);
							float num26 = sbV.x - qx;
							float num27 = sbV.y - qy;
							float num28 = sbV.z - qz;
							float num29 = cr[14 * num24 + 13] - (float)Math.Sqrt(num26 * num26 + num27 * num27 + num28 * num28);
							if (num29 * mm > num20)
							{
								num20 = num29 * mm;
							}
						}
					}
				}
				// No deeper than the line rows take the skin under a
				// body (DeepShare of the flesh): past it the body stands
				// in the skin, a hand's capsule or an arm's as its mesh.
				rawD[num19] = (num20 > 0f) ? SbSurfaceSet.Sat(num20, DeepShare * thickMm[num19]) : num20;
			}
		});
		ObjectCoarse();
		for (int k = 0; k < ns; k++)
		{
			float num12 = rawD[k];
			bool flag = needC[k] > 0f;
			for (int l = hatStart[k]; l < hatStart[k + 1]; l++)
			{
				if (flag)
				{
					break;
				}
				flag = needR[hatList[l]] > 0f;
			}
			if (CoarseLine > 0f && flag && hatDen[k] > 0f)
			{
				float num13 = 0f;
				for (int m = hatStart[k]; m < hatStart[k + 1]; m++)
				{
					int num14 = hatList[m];
					float num15 = 0f;
					for (int num16 = 0; num16 < 3; num16++)
					{
						if (phiI[3 * num14 + num16] == k)
						{
							num15 += phiW[3 * num14 + num16];
						}
					}
					num13 += num15 * needR[num14];
				}
				float num17 = CoarseLine * num13 / hatDen[k];
				if (num17 > num12)
				{
					num12 = num17;
				}
			}
			needLiveC[k] = num12;
			float num18 = Follow(needC[k], num12, up, down);
			needC[k] = ((num18 < 0.001f) ? 0f : num18);
		}
	}

	/// <summary>
	/// A beside row's gap, held to what its point may still give. The row
	/// takes the point no deeper along its line than the line's own limit
	/// (DeepShare of the flesh under it, as the line's need) and slides it
	/// along the skin no further than SlipMm. A body that stands deeper
	/// than that is left standing in the skin: the row asks for no more,
	/// and for less than nothing where the point is already past a limit,
	/// so the point comes back to it at the row's own pace.
	/// k = the fine point, x = where it stands, dir = the row's direction,
	/// gap = the row's gap along dir (mm).
	/// </summary>
	private float BesideRoom(int k, SbV3 x, SbV3 dir, float gap, float mm)
	{
		float num = DhatMm - gap;
		if (!(num > 0f))
		{
			return gap;
		}
		SbV3 sbV = mF[k];
		float num2 = SbV3.Dot(dir, sbV);
		float num3 = float.MaxValue;
		if (num2 > 0.001f)
		{
			float num4 = SbV3.Dot(x - uP[k], sbV) * mm;
			num3 = (DeepShare * ThickAt(k) * fFade[k] - num4) / num2;
		}
		SbV3 sbV2 = dir - sbV * num2;
		float num5 = (float)Math.Sqrt(sbV2.Sqr);
		if (num5 > 0.001f)
		{
			// The slide so far (the fine dent across the line) and how much
			// further along the row's own sideways direction keeps it
			// within SlipMm.
			SbV3 sbV3 = d0[k];
			sbV3 -= sbV * SbV3.Dot(sbV3, sbV);
			float num6 = SbV3.Dot(sbV3, sbV2) / num5;
			float num7 = num6 * num6 - sbV3.Sqr + SlipMm * SlipMm;
			float num8 = ((num7 >= 0f) ? ((float)Math.Sqrt(num7) - num6) : ((num6 < 0f) ? (0f - num6) : (SlipMm - (float)Math.Sqrt(sbV3.Sqr)))) / num5;
			if (num8 < num3)
			{
				num3 = num8;
			}
		}
		if (!(num > num3))
		{
			return gap;
		}
		return DhatMm - num3;
	}

	private static bool OutOfBreast(ref SbV3 d, SbV3 n)
	{
		if (BesideOut >= 1f)
		{
			return true;
		}
		float num = SbV3.Dot(d, n);
		if (num <= BesideOut)
		{
			return true;
		}
		SbV3 sbV = d - n * num;
		float num2 = (float)Math.Sqrt(sbV.Sqr);
		if (num2 < 0.22f)
		{
			return false;
		}
		float num3 = Math.Max(-1f, BesideOut);
		d = sbV * ((float)Math.Sqrt(1f - num3 * num3) / num2) + n * num3;
		return true;
	}

	private void SlideSkin(SbV3[] push, bool[] on, float toW, SbSurfaceSet sur)
	{
		int num = Math.Min(nfs, push.Length);
		if (num <= 0 || ringStart == null)
		{
			return;
		}
		if (slP.Length < nf)
		{
			slP = new SbV3[nf];
			slD = new SbV3[nf];
			slC = new SbV3[nf];
			slA = new bool[nf];
			slList = new int[nf];
		}
		float num2 = 0.3f * toW;
		float num3 = num2 * num2;
		int num4 = 0;
		for (int i = 0; i < num; i++)
		{
			slA[i] = false;
		}
		bool flag = uNow && uP.Length >= num;
		float num5 = SlideCoarseMm * toW;
		float num6 = num5 * num5;
		for (int j = 0; j < num; j++)
		{
			if (fFree[j] && (push[j].Sqr > num3 || (flag && (fP[j] - uP[j]).Sqr > num6)) && !slA[j])
			{
				slA[j] = true;
				slList[num4++] = j;
			}
		}
		for (int k = 0; k < Cp.SlideRings; k++)
		{
			int num7 = num4;
			for (int l = 0; l < num7; l++)
			{
				int num8 = slList[l];
				for (int m = ringStart[num8]; m < ringStart[num8 + 1]; m++)
				{
					int num9 = ringList[m];
					if (num9 < num && !slA[num9] && fFree[num9])
					{
						slA[num9] = true;
						slList[num4++] = num9;
					}
				}
			}
		}
		SlideActive = num4;
		if (num4 == 0)
		{
			return;
		}
		if (ringRest == null)
		{
			ringRest = new float[ringList.Length];
			for (int n = 0; n < nf; n++)
			{
				for (int num10 = ringStart[n]; num10 < ringStart[n + 1]; num10++)
				{
					ringRest[num10] = (float)Math.Sqrt((fBind[n] - fBind[ringList[num10]]).Sqr);
				}
			}
		}
		for (int num11 = 0; num11 < num4; num11++)
		{
			int num12 = slList[num11];
			slP[num12] = fP[num12] + push[num12];
			slC[num12] = default(SbV3);
		}
		bool flag2 = sur != null && sur.TriangleCount > 0 && SlideReachMm > 0f;
		float sreach = SlideReachMm * toW;
		float proj2 = 0.2f * toW * 0.2f * toW;
		float tol = 1f + Cp.SlideTol;
		float str = ((Cp.SkinSlide > 1f) ? 1f : Cp.SkinSlide);
		float tiny = SlideMinMm * toW;
		if (ringNow.Length < ringList.Length)
		{
			ringNow = new float[ringList.Length];
		}
		float[] rn = ringNow;
		bool useU = uNow && uP.Length >= num;
		float[] rr = ringRest;
		int mm2 = num;
		SbContactPar.For(par, 0, num4, 128, delegate(int a0, int b0, int wk)
		{
			for (int num52 = a0; num52 < b0; num52++)
			{
				int num53 = slList[num52];
				for (int num54 = ringStart[num53]; num54 < ringStart[num53 + 1]; num54++)
				{
					int num55 = ringList[num54];
					rn[num54] = ((useU && num55 < mm2) ? ((float)Math.Sqrt((uP[num55] - uP[num53]).Sqr)) : (rr[num54] * toW));
				}
			}
		});
		if (slHot.Length < nf)
		{
			slHot = new int[nf];
			slHot2 = new int[nf];
			slStamp = new int[nf];
			slMv = new bool[nf];
		}
		int num13 = num4;
		Array.Copy(slList, slHot, num4);
		for (int num14 = 0; num14 < Cp.SlideIters; num14++)
		{
			if (num13 <= 0)
			{
				break;
			}
			int[] hot = slHot;
			int num15 = num13;
			SbContactPar.For(par, 0, num15, 64, delegate(int a0, int b0, int wk)
			{
				for (int num34 = a0; num34 < b0; num34++)
				{
					int num35 = hot[num34];
					SbV3 sbV6 = slP[num35];
					float num36 = 0f;
					float num37 = 0f;
					float num38 = 0f;
					float num39 = float.MaxValue;
					for (int num40 = ringStart[num35]; num40 < ringStart[num35 + 1]; num40++)
					{
						int num41 = ringList[num40];
						if (num41 < mm2)
						{
							SbV3 obj2 = (slA[num41] ? slP[num41] : (fP[num41] + push[num41]));
							float num42 = rn[num40] * tol;
							if (rn[num40] < num39)
							{
								num39 = rn[num40];
							}
							float num43 = obj2.x - sbV6.x;
							float num44 = obj2.y - sbV6.y;
							float num45 = obj2.z - sbV6.z;
							float num46 = num43 * num43 + num44 * num44 + num45 * num45;
							if (!(num46 <= num42 * num42) && !(num46 < 1E-24f))
							{
								float num47 = (float)Math.Sqrt(num46);
								float num48 = 0.5f * (num47 - num42) / num47;
								num36 += num43 * num48;
								num37 += num44 * num48;
								num38 += num45 * num48;
							}
						}
					}
					SbV3 sbV7 = fN[num35];
					float num49 = num36 * sbV7.x + num37 * sbV7.y + num38 * sbV7.z;
					num36 -= num49 * sbV7.x;
					num37 -= num49 * sbV7.y;
					num38 -= num49 * sbV7.z;
					float num50 = str * fFade[num35] * ((num35 < touch.Length) ? (1f - (1f - SlideTouch) * Math.Min(1f, touch[num35])) : 1f) / (float)Math.Max(1, ringStart[num35 + 1] - ringStart[num35]) * SlideStep;
					SbV3 sbV8 = new SbV3(num36 * num50, num37 * num50, num38 * num50);
					float num51 = 0.5f * num39;
					if (num39 < float.MaxValue && sbV8.Sqr > num51 * num51)
					{
						sbV8 *= num51 / (float)Math.Sqrt(sbV8.Sqr);
					}
					slD[num35] = sbV8;
					slMv[num35] = sbV8.Sqr > tiny * tiny;
				}
			});
			if (++slNow == int.MaxValue)
			{
				Array.Clear(slStamp, 0, slStamp.Length);
				slNow = 1;
			}
			int num16 = 0;
			for (int num17 = 0; num17 < num15; num17++)
			{
				int num18 = hot[num17];
				if ((!slMv[num18]))
				{
					continue;
				}
				slP[num18] += slD[num18];
				slC[num18] += slD[num18];
				if (slStamp[num18] != slNow)
				{
					slStamp[num18] = slNow;
					slHot2[num16++] = num18;
				}
				for (int num19 = ringStart[num18]; num19 < ringStart[num18 + 1]; num19++)
				{
					int num20 = ringList[num19];
					if (num20 < mm2 && slA[num20] && slStamp[num20] != slNow)
					{
						slStamp[num20] = slNow;
						slHot2[num16++] = num20;
					}
				}
			}
			int[] array = slHot;
			slHot = slHot2;
			slHot2 = array;
			num13 = num16;
		}
		if (flag2)
		{
			SbContactPar.For(par, 0, num4, 64, delegate(int a0, int b0, int wk)
			{
				SbSurfaceSet.Query qr = qs[wk];
				for (int num26 = a0; num26 < b0; num26++)
				{
					int num27 = slList[num26];
					if (!(slC[num27].Sqr <= proj2))
					{
						SbV3 sbV3 = slP[num27];
						float r = sreach + (float)Math.Sqrt(slC[num27].Sqr);
						float num28 = 0f;
						float num29 = 0f;
						float num30 = 0f;
						SbV3 normal = default(SbV3);
						SbV3 point;
						int num31;
						bool flag3 = sur.NearCells(sbV3, r) && sur.Closest(sbV3, r, -1, out num28, out point, out normal, out num31, qr);
						if (!flag3 || !(num28 >= 0f))
						{
							SbV3 sbV4 = fP[num27] + push[num27];
							SbV3 point2;
							SbV3 normal2;
							int num32;
							bool flag4 = sur.NearCells(sbV4, r) && sur.Closest(sbV4, r, -1, out num30, out point2, out normal2, out num32, qr);
							if (flag4)
							{
								num29 = num30;
							}
							if (!flag3)
							{
								if (flag4 && num29 < 0f)
								{
									slP[num27] = sbV4;
									slC[num27] = default(SbV3);
								}
							}
							else if (flag4)
							{
								float num33 = ((num29 < 0f) ? num29 : 0f);
								if (num28 < num33)
								{
									SbV3 sbV5 = normal * (num33 - num28);
									slP[num27] = sbV3 + sbV5;
									slC[num27] += sbV5;
								}
							}
						}
					}
				}
			});
		}
		for (int num21 = 0; num21 < num4; num21++)
		{
			int num22 = slList[num21];
			if (!(slC[num22].Sqr <= 0f))
			{
				push[num22] += slC[num22];
				on[num22] = true;
			}
		}
		if (rf == null)
		{
			return;
		}
		for (int num23 = Math.Max(num, rf.N0); num23 < nf && num23 < push.Length; num23++)
		{
			int num24 = rf.ParA[num23 - rf.N0];
			int num25 = rf.ParB[num23 - rf.N0];
			SbV3 obj = ((num24 >= num) ? slC[num24] : (slA[num24] ? slC[num24] : default(SbV3)));
			SbV3 sbV = ((num25 >= num) ? slC[num25] : (slA[num25] ? slC[num25] : default(SbV3)));
			SbV3 sbV2 = (obj + sbV) * 0.5f;
			slC[num23] = sbV2;
			if (sbV2.Sqr > 0f)
			{
				push[num23] += sbV2;
				on[num23] = true;
			}
		}
	}

	private SbV3[] GripStep(SbV3[] S0, SbV3[] SN, bool[] have, float toW, float dt)
	{
		if (gripG.Length != ns)
		{
			gripG = new SbV3[ns];
			gripS = new SbV3[ns];
			gripLast = new SbV3[ns];
			gripSe = new SbV3[ns];
			gripPrevOk = false;
			gripAny = false;
		}
		if (Cp.Grip <= 0f && !gripAny)
		{
			SaveColliders();
			for (int k = 0; k < ns; k++)
			{
				gripLast[k] = S0[k];
			}
			gripPrevOk = true;
			return S0;
		}
		bool canMove = gripPrevOk && dt > 0f && colN > 0 && colPrevN > 0;
		float dec = ((Cp.GripReleaseMs > 0f) ? ((float)Math.Exp((0f - dt) * 1000f / Cp.GripReleaseMs)) : 0f);
		float max = Cp.GripMaxMm * toW;
		float reach = GripReachMm * toW;
		float full = GripFullMm;
		float num = GripMaxSpeed * dt * 1000f * toW;
		float jump2 = num * num;
		if (canMove)
		{
			HandBoxes(reach);
		}
		int num2 = Math.Max(SbContactPar.Helpers + 1, (par == null) ? 1 : par.Takers);
		if (gripAnyW.Length < num2)
		{
			gripAnyW = new bool[num2];
		}
		bool[] anyG = gripAnyW;
		for (int l = 0; l < anyG.Length; l++)
		{
			anyG[l] = false;
		}
		float gripK = Cp.Grip;
		SbContactPar.For(par, 0, ns, 64, delegate(int j0, int j1, int wk)
		{
			for (int num20 = j0; num20 < j1; num20++)
			{
				SbV3 sbV5 = gripG[num20];
				SbV3 sbV6 = SN[num20];
				float num21 = ((needC.Length > num20) ? needC[num20] : 0f);
				float num22 = ((full > 0f) ? (num21 / full) : 1f);
				num22 = ((num22 >= 1f) ? 1f : (num22 * num22 * (3f - 2f * num22)));
				float num23 = gripK * ((coupleW.Length > num20) ? coupleW[num20] : 0f) * num22;
				if (num23 > 1f)
				{
					num23 = 1f;
				}
				if (canMove && num23 > 0f && have[num20] && free[num20] && HandMove(S0[num20] + gripS[num20], reach, out var dh))
				{
					SbV3 sbV7 = dh - (S0[num20] - gripLast[num20]);
					if (sbV7.Sqr <= jump2)
					{
						sbV7 -= sbV6 * SbV3.Dot(sbV7, sbV6);
						sbV5 += sbV7 * num23;
					}
				}
				sbV5 *= dec + (1f - dec) * num23;
				sbV5 -= sbV6 * SbV3.Dot(sbV5, sbV6);
				float num24 = (float)Math.Sqrt(sbV5.Sqr);
				if (num24 > max)
				{
					sbV5 *= max / num24;
				}
				if (num24 < 1E-06f * toW)
				{
					sbV5 = default(SbV3);
				}
				else
				{
					anyG[wk] = true;
				}
				gripG[num20] = sbV5;
				gripLast[num20] = S0[num20];
			}
		});
		bool flag = false;
		for (int m = 0; m < anyG.Length; m++)
		{
			flag |= anyG[m];
		}
		gripPrevOk = true;
		SaveColliders();
		if (!flag)
		{
			if (gripAny)
			{
				for (int n = 0; n < ns; n++)
				{
					gripS[n] = default(SbV3);
				}
			}
			gripAny = false;
			return S0;
		}
		if (gnStart == null)
		{
			GripNeighbours(Cp.GripSpreadMm);
		}
		if (gsx.Length != ns)
		{
			gsx = new double[ns];
			gsy = new double[ns];
			gsz = new double[ns];
		}
		if (gripHeld.Length != ns)
		{
			gripHeld = new int[ns];
		}
		int num3 = 0;
		for (int num4 = 0; num4 < ns; num4++)
		{
			SbV3 sbV = gripG[num4];
			if (sbV.x != 0f || sbV.y != 0f || sbV.z != 0f)
			{
				gripHeld[num3++] = num4;
			}
		}
		int[] held = gripHeld;
		int nh = num3;
		int num5 = Math.Max(1, SbContactPar.Helpers + 1);
		int size = Math.Max(64, (ns + num5 - 1) / num5);
		SbContactPar.For(par, 0, ns, size, delegate(int i0, int i1, int wk)
		{
			for (int num6 = i0; num6 < i1; num6++)
			{
				gsx[num6] = 0.0;
				gsy[num6] = 0.0;
				gsz[num6] = 0.0;
			}
			for (int num7 = 0; num7 < nh; num7++)
			{
				int num8 = held[num7];
				SbV3 sbV2 = gripG[num8];
				int num9 = gnStart[num8];
				int num10 = gnStart[num8 + 1];
				int num11 = num10;
				while (num9 < num11)
				{
					int num12 = num9 + num11 >> 1;
					if (gnList[num12] < i0)
					{
						num9 = num12 + 1;
					}
					else
					{
						num11 = num12;
					}
				}
				for (; num9 < num10; num9++)
				{
					int num13 = gnList[num9];
					if (num13 >= i1)
					{
						break;
					}
					float num14 = gnW[num9];
					gsx[num13] += sbV2.x * num14;
					gsy[num13] += sbV2.y * num14;
					gsz[num13] += sbV2.z * num14;
				}
			}
			for (int num15 = i0; num15 < i1; num15++)
			{
				double num16 = gsx[num15];
				double num17 = gsy[num15];
				double num18 = gsz[num15];
				double num19 = gnWs[num15];
				SbV3 sbV3 = ((num19 > 0.0) ? new SbV3((float)(num16 / num19), (float)(num17 / num19), (float)(num18 / num19)) : default(SbV3));
				if (!free[num15])
				{
					sbV3 = default(SbV3);
				}
				if (sbV3.Sqr > 0f)
				{
					SbV3 sbV4 = SN[num15];
					sbV3 -= sbV4 * SbV3.Dot(sbV3, sbV4);
				}
				gripS[num15] = sbV3;
				gripSe[num15] = S0[num15] + sbV3;
			}
		});
		gripAny = true;
		return gripSe;
	}

	private void GripNeighbours(float spread)
	{
		gripSpreadBuilt = spread;
		float num = Math.Max(1f, spread);
		float num2 = 9f * num * num;
		int[] array = new int[ns + 1];
		List<int> list = new List<int>();
		List<float> list2 = new List<float>();
		for (int i = 0; i < ns; i++)
		{
			array[i] = list.Count;
			double num3 = pos0[3 * i];
			double num4 = pos0[3 * i + 1];
			double num5 = pos0[3 * i + 2];
			for (int j = 0; j < ns; j++)
			{
				double num6 = pos0[3 * j] - num3;
				double num7 = pos0[3 * j + 1] - num4;
				double num8 = pos0[3 * j + 2] - num5;
				double num9 = num6 * num6 + num7 * num7 + num8 * num8;
				if (num9 < (double)num2)
				{
					list.Add(j);
					list2.Add((float)Math.Exp((0.0 - num9) / (double)(2f * num * num)));
				}
			}
		}
		array[ns] = list.Count;
		double[] array2 = new double[ns];
		for (int k = 0; k < ns; k++)
		{
			double num10 = 0.0;
			for (int l = array[k]; l < array[k + 1]; l++)
			{
				float num11 = list2[l];
				num10 += (double)num11;
			}
			array2[k] = num10;
		}
		gnWs = array2;
		gnStart = array;
		gnList = list.ToArray();
		gnW = list2.ToArray();
	}

	private void HandBoxes(float reach)
	{
		float[] array = colRows;
		if (hmBox.Length < 6 * colN)
		{
			hmBox = new float[6 * colN];
		}
		for (int i = 0; i < colN; i++)
		{
			int num = 14 * i;
			float num2 = (array[num + 13] + reach) * 1.05f;
			float num3 = float.MaxValue;
			float num4 = float.MaxValue;
			float num5 = float.MaxValue;
			float num6 = float.MinValue;
			float num7 = float.MinValue;
			float num8 = float.MinValue;
			for (int j = 0; j < 4; j++)
			{
				float num9 = array[num + 1 + 3 * j];
				float num10 = array[num + 2 + 3 * j];
				float num11 = array[num + 3 + 3 * j];
				if (num9 < num3)
				{
					num3 = num9;
				}
				if (num9 > num6)
				{
					num6 = num9;
				}
				if (num10 < num4)
				{
					num4 = num10;
				}
				if (num10 > num7)
				{
					num7 = num10;
				}
				if (num11 < num5)
				{
					num5 = num11;
				}
				if (num11 > num8)
				{
					num8 = num11;
				}
			}
			hmBox[6 * i] = num3 - num2;
			hmBox[6 * i + 1] = num4 - num2;
			hmBox[6 * i + 2] = num5 - num2;
			hmBox[6 * i + 3] = num6 + num2;
			hmBox[6 * i + 4] = num7 + num2;
			hmBox[6 * i + 5] = num8 + num2;
		}
	}

	private bool HandMove(SbV3 p, float reach, out SbV3 dh)
	{
		dh = default(SbV3);
		float[] array = colRows;
		int num = -1;
		float num2 = reach;
		float[] array2 = hmBox;
		for (int i = 0; i < colN; i++)
		{
			int num3 = 6 * i;
			if (!(p.x < array2[num3]) && !(p.y < array2[num3 + 1]) && !(p.z < array2[num3 + 2]) && !(p.x > array2[num3 + 3]) && !(p.y > array2[num3 + 4]) && !(p.z > array2[num3 + 5]))
			{
				SbContactSolid.Closest(array, i, p.x, p.y, p.z, out var qx, out var qy, out var qz);
				float num4 = (float)Math.Sqrt((p.x - qx) * (p.x - qx) + (p.y - qy) * (p.y - qy) + (p.z - qz) * (p.z - qz)) - array[14 * i + 13];
				if (num4 < num2)
				{
					num2 = num4;
					num = i;
				}
			}
		}
		if (num < 0)
		{
			return false;
		}
		int num5 = ((colKeys != null && num < colKeys.Length) ? colKeys[num] : num);
		int num6 = -1;
		for (int j = 0; j < colPrevN; j++)
		{
			if (colPrevKey[j] == num5)
			{
				num6 = j;
				break;
			}
		}
		if (num6 < 0)
		{
			return false;
		}
		SbContactSolid.Closest(colPrev, num6, p.x, p.y, p.z, out var qx2, out var qy2, out var qz2);
		SbV3 sbV = new SbV3(qx2, qy2, qz2);
		SbV3 sbV2 = p - sbV;
		float num7 = (float)Math.Sqrt(sbV2.Sqr);
		float num8 = colPrev[14 * num6 + 13];
		if (num7 > 0.0001f * num8)
		{
			sbV += sbV2 * (num8 / num7);
		}
		if (!Carry(colPrev, num6, array, num, sbV, out var q))
		{
			return false;
		}
		dh = q - sbV;
		return true;
	}

	private static SbV3 Row(float[] r, int c, int k)
	{
		int num = 14 * c + 1 + 3 * k;
		return new SbV3(r[num], r[num + 1], r[num + 2]);
	}

	private static bool Carry(float[] ra, int a, float[] rb, int b, SbV3 m, out SbV3 q)
	{
		q = m;
		if (ra[14 * a] != rb[14 * b])
		{
			return false;
		}
		if (ra[14 * a] == 0f)
		{
			SbV3 sbV = Row(ra, a, 0);
			SbV3 sbV2 = Row(ra, a, 1) - sbV;
			SbV3 sbV3 = Row(rb, b, 0);
			SbV3 sbV4 = Row(rb, b, 1) - sbV3;
			float sqr = sbV2.Sqr;
			float sqr2 = sbV4.Sqr;
			if (sqr < 1E-18f || sqr2 < 1E-18f)
			{
				q = m + (sbV3 - sbV);
				return true;
			}
			float num = SbV3.Dot(m - sbV, sbV2) / sqr;
			num = ((num < 0f) ? 0f : ((num > 1f) ? 1f : num));
			SbV3 sbV5 = m - (sbV + sbV2 * num);
			SbV3 a2 = sbV2 * (1f / (float)Math.Sqrt(sqr));
			SbV3 b2 = sbV4 * (1f / (float)Math.Sqrt(sqr2));
			SbV3 sbV6 = SbV3.Cross(a2, b2);
			float num2 = (float)Math.Sqrt(sbV6.Sqr);
			float num3 = SbV3.Dot(a2, b2);
			if (num3 < 0.5f)
			{
				return false;
			}
			if (num2 > 1E-06f)
			{
				SbV3 sbV7 = sbV6 * (1f / num2);
				sbV5 = sbV5 * num3 + SbV3.Cross(sbV7, sbV5) * num2 + sbV7 * (SbV3.Dot(sbV7, sbV5) * (1f - num3));
			}
			q = sbV3 + sbV4 * num + sbV5;
			return true;
		}
		SbV3 sbV8 = Row(ra, a, 0);
		SbV3 sbV9 = Row(ra, a, 1);
		SbV3 sbV10 = Row(ra, a, 2);
		SbV3 sbV11 = Row(ra, a, 3);
		SbContactSolid.ClosestTri(m.x, m.y, m.z, ra, 14 * a + 1, 14 * a + 4, 14 * a + 7, out var qx, out var qy, out var qz);
		SbContactSolid.ClosestTri(m.x, m.y, m.z, ra, 14 * a + 1, 14 * a + 7, 14 * a + 10, out var qx2, out var qy2, out var qz2);
		bool flag = (m - new SbV3(qx, qy, qz)).Sqr <= (m - new SbV3(qx2, qy2, qz2)).Sqr;
		SbV3 sbV12 = sbV8;
		SbV3 sbV13 = (flag ? sbV9 : sbV10);
		SbV3 sbV14 = (flag ? sbV10 : sbV11);
		SbV3 sbV15 = Row(rb, b, 0);
		SbV3 sbV16 = Row(rb, b, flag ? 1 : 2);
		SbV3 sbV17 = Row(rb, b, flag ? 2 : 3);
		SbV3 sbV18 = SbV3.Cross(sbV13 - sbV12, sbV14 - sbV12);
		SbV3 sbV19 = SbV3.Cross(sbV16 - sbV15, sbV17 - sbV15);
		float num4 = (float)Math.Sqrt(sbV18.Sqr);
		float num5 = (float)Math.Sqrt(sbV19.Sqr);
		if (num4 < 1E-12f || num5 < 1E-12f)
		{
			return false;
		}
		sbV18 *= 1f / num4;
		sbV19 *= 1f / num5;
		SbV3 sbV20 = m - sbV12;
		float num6 = SbV3.Dot(sbV20, sbV18);
		SbV3 a3 = sbV20 - sbV18 * num6;
		SbV3 sbV21 = sbV13 - sbV12;
		SbV3 b3 = sbV14 - sbV12;
		float sqr3 = sbV21.Sqr;
		float num7 = SbV3.Dot(sbV21, b3);
		float sqr4 = b3.Sqr;
		float num8 = SbV3.Dot(a3, sbV21);
		float num9 = SbV3.Dot(a3, b3);
		float num10 = sqr3 * sqr4 - num7 * num7;
		if (!(num10 > 1E-06f * sqr3 * sqr4))
		{
			return false;
		}
		float num11 = (num8 * sqr4 - num9 * num7) / num10;
		float num12 = (num9 * sqr3 - num8 * num7) / num10;
		q = sbV15 + (sbV16 - sbV15) * num11 + (sbV17 - sbV15) * num12 + sbV19 * num6;
		return true;
	}

	private void SaveColliders()
	{
		int num = colN;
		if (colPrev.Length < 14 * num)
		{
			colPrev = new float[14 * num + 56];
			colPrevKey = new int[num + 4];
		}
		if (num > 0)
		{
			Array.Copy(colRows, colPrev, 14 * num);
		}
		for (int i = 0; i < num; i++)
		{
			colPrevKey[i] = ((colKeys != null && i < colKeys.Length) ? colKeys[i] : i);
		}
		colPrevN = num;
	}

	private bool FineLevel(bool[] have, SbSurfaceSet sur, float mm, float toW, float decay, SbV3[] push, bool[] on)
	{
		int num = 2 * nf;
		int num2 = 0;
		for (int i = 0; i < num; i++)
		{
			if (F[i] > 0f)
			{
				forced[num2++] = i;
			}
		}
		for (int j = 0; j < nf; j++)
		{
			touch[j] = 0f;
		}
		long timestamp = Stopwatch.GetTimestamp();
		bool flag = false;
		for (int k = 0; k < num2; k++)
		{
			int num3 = forced[k];
			int num4 = ((num3 < nf) ? num3 : (num3 - nf));
			if (!fFree[num4] || !HaveParents(num4, have))
			{
				F[num3] = 0f;
				flag = true;
			}
		}
		if (lastValid && !flag)
		{
			Array.Copy(dLast, d0, nfs);
		}
		else
		{
			Spread(forced, num2, d0);
		}
		lastValid = false;
		FineStageMs[0] = Ms(timestamp);
		timestamp = Stopwatch.GetTimestamp();
		bool surOn = sur != null && sur.TriangleCount > 0;
		float reach = ReachMm * toW;
		SbContactPar.For(par, 0, nfs, 64, delegate(int a0, int b0, int w)
		{
			for (int num64 = a0; num64 < b0; num64++)
			{
				cFlag[num64] = fFree[num64] && HaveParents(num64, have) && (F[num64] > 0f || F[nf + num64] > 0f || needF[num64] > 0f || (surOn && sur.NearCells(fP[num64] + d0[num64] * toW, reach)));
			}
		});
		int num5 = 0;
		if (vHit.Length != nf)
		{
			vHit = new bool[nf];
			vCp = new SbV3[nf];
			vCn = new SbV3[nf];
		}
		for (int m = 0; m < nfs; m++)
		{
			isAct[m] = (isAct[nf + m] = false);
			vHit[m] = false;
			if (cFlag[m])
			{
				cand[num5++] = m;
			}
			else
			{
				F[m] = (F[nf + m] = 0f);
			}
		}
		vHitFresh = surOn && FineBeside;
		int b = num5;
		// Cp.DirBlend is the turn a 60th of a second takes; a frame takes
		// its share of the game's time, the same at any frame rate.
		float dirBlend = (Cp.DirBlend >= 1f) ? 1f : (1f - (float)Math.Pow(1f - Cp.DirBlend, Math.Max(0f, dtNow) * 60f));
		SbContactPar.For(par, 0, b, 32, delegate(int a0, int b0, int w)
		{
			SbSurfaceSet.Query qr = qs[w];
			for (int num54 = a0; num54 < b0; num54++)
			{
				int num55 = cand[num54];
				int num56 = nf + num55;
				SbV3 sbV2 = fP[num55] + d0[num55] * toW;
				float num57 = float.MaxValue;
				SbV3 sbV3 = Fm[num56];
				bool flag4 = false;
				if (surOn && FineBeside)
				{
					float num58;
					SbV3 point;
					SbV3 normal;
					int num59;
					bool flag5 = sur.Closest(sbV2, reach, hint[num55], out num58, out point, out normal, out num59, qr);
					hint[num55] = (flag5 ? num59 : (-1));
					if (flag5)
					{
						SbV3 sbV4 = sbV2 - point;
						float num60 = (float)Math.Sqrt(sbV4.Sqr);
						vHit[num55] = true;
						vCp[num55] = point;
						vCn[num55] = ((num60 > 1E-07f) ? (sbV4 * (1f / num60)) : normal);
					}
					if (flag5 && F[num56] > 0f && SbV3.Dot(normal, Fm[num56]) > 0f)
					{
						SbV3 sbV5 = Fm[num56] + (normal - Fm[num56]) * dirBlend;
						float num61 = (float)Math.Sqrt(sbV5.Sqr);
						sbV5 = ((num61 > 1E-06f) ? (sbV5 * (1f / num61)) : normal);
						if (OutOfBreast(ref sbV5, fN[num55]))
						{
							num57 = SbV3.Dot(sbV2 - point, sbV5) * mm;
							sbV3 = sbV5;
							flag4 = true;
						}
					}
					else if (flag5 && F[num56] <= 0f)
					{
						SbV3 d = normal;
						if (OutOfBreast(ref d, fN[num55]))
						{
							num57 = SbV3.Dot(sbV2 - point, d) * mm;
							sbV3 = d;
							flag4 = true;
						}
					}
				}
				if (flag4)
				{
					num57 = BesideRoom(num55, sbV2, sbV3, num57, mm);
				}
				bGap[num55] = (flag4 ? num57 : float.MaxValue);
				bDir[num55] = sbV3;
				bUse[num55] = F[num56] > 0f || (flag4 && num57 < DhatMm + ReachMm);
				if (needF[num55] > 0f)
				{
					aGap[num55] = SbV3.Dot(sbV2 - uP[num55], mF[num55]) * mm - needF[num55];
				}
				if (bUse[num55] || needF[num55] > 0f || F[num55] > 0f)
				{
					Neighbours(num55);
				}
			}
		});
		nActF = 0;
		for (int num7 = 0; num7 < num5; num7++)
		{
			int num8 = cand[num7];
			if (needF[num8] > 0f)
			{
				AddRow(num8, aGap[num8], mF[num8]);
			}
			else if (F[num8] > 0f)
			{
				AddRow(num8, float.MaxValue, Fm[num8]);
			}
			if (bUse[num8])
			{
				AddRow(nf + num8, bGap[num8], bDir[num8]);
			}
		}
		FineStageMs[1] = Ms(timestamp);
		timestamp = Stopwatch.GetTimestamp();
		if (nActF == 0)
		{
			for (int num9 = 0; num9 < num2; num9++)
			{
				F[forced[num9]] = 0f;
			}
			for (int num10 = 0; num10 < nfs; num10++)
			{
				dLast[num10] = default(SbV3);
			}
			lastValid = true;
			if (!oAny)
			{
				return false;
			}
			for (int num11 = 0; num11 < nf; num11++)
			{
				d1[num11] = default(SbV3);
			}
			return Publish(push, on, toW);
		}
		for (int num12 = 0; num12 < nActF; num12++)
		{
			int num13 = act[num12];
			if (F[num13] > 0f && SbV3.Dot(Fm[num13], mNew[num13]) <= 0f)
			{
				F[num13] = 0f;
			}
			Fm[num13] = mNew[num13];
		}
		for (int num14 = 0; num14 < num2; num14++)
		{
			int num15 = forced[num14];
			if (!isAct[num15])
			{
				F[num15] = 0f;
			}
		}
		num2 = 0;
		for (int num16 = 0; num16 < nActF; num16++)
		{
			int num17 = act[num16];
			if (F[num17] > 0f)
			{
				forced[num2++] = num17;
			}
		}
		Spread(forced, num2, d1);
		for (int num18 = 0; num18 < nActF; num18++)
		{
			int num19 = act[num18];
			if (gap[num19] != float.MaxValue)
			{
				int num20 = ((num19 < nf) ? num19 : (num19 - nf));
				SbV3 sbV = d1[num20] - d0[num20];
				gap[num19] += Fm[num19].x * sbV.x + Fm[num19].y * sbV.y + Fm[num19].z * sbV.z;
			}
		}
		FineStageMs[2] = Ms(timestamp);
		timestamp = Stopwatch.GetTimestamp();
		int num21 = 0;
		for (int num22 = 0; num22 < nActF; num22++)
		{
			int num23 = act[num22];
			int num24 = ((num23 < nf) ? num23 : (num23 - nf));
			actIdx[num23] = num22;
			if (nbI[num24] == null)
			{
				Neighbours(num24);
			}
			cpStart[num22] = num21;
			num21 = checked(num21 + 2 * nbI[num24].Length);
		}
		if (cpRow.Length < num21 || cpVal.Length < num21)
		{
			int num25 = num21 + Math.Min(num21 / 4, int.MaxValue - num21);
			int[] array = new int[num25];
			double[] array2 = new double[num25];
			cpRow = array;
			cpVal = array2;
		}
		int[] array3 = cpStart;
		int[] ce = cpEnd;
		int[] array4 = cpRow;
		double[] array5 = cpVal;
		double[] wf = wF;
		double[] df = dF;
		double[] lw = lo;
		double[] br = bR;
		double[] dr = dR;
		float dk = decay;
		long timestamp2 = Stopwatch.GetTimestamp();
		SbContactPar.For(par, 0, nActF, 16, delegate(int a0, int b0, int w)
		{
			for (int num50 = a0; num50 < b0; num50++)
			{
				int num51 = act[num50];
				int num52 = ((num51 < nf) ? num51 : (num51 - nf));
				if (F[num51] > 0f || gap[num51] < DhatMm + LikelyMm)
				{
					CouplingRow(num50);
				}
				else
				{
					ce[num50] = -1;
				}
				double num53 = (double)fFade[num52] * (double)fFade[num52];
				dr[num50] = ((num53 < 0.0001) ? 0.0 : ((double)FineOver / (num53 + (double)FineEps)));
				br[num50] = ((gap[num51] == float.MaxValue) ? (-1000000.0) : ((double)(DhatMm - gap[num51])));
				df[num50] = 0.0;
				wf[num50] = 0.0;
				lw[num50] = (0f - (1f - dk)) * F[num51];
			}
		});
		FineStageMs[8] = Ms(timestamp2);
		double num27 = FineEps;
		double num28 = 0.0;
		int num29 = 0;
		for (int num31 = 0; num31 < FineSweeps; num31++)
		{
			num28 = 0.0;
			num29 = num31 + 1;
			for (int num32 = 0; num32 < nActF; num32++)
			{
				double num33 = dr[num32];
				if (num33 == 0.0)
				{
					continue;
				}
				double num34 = df[num32];
				double num35 = num34 + num33 * (br[num32] - wf[num32] - num27 * num34);
				if (num35 < lw[num32])
				{
					num35 = lw[num32];
				}
				double num36 = num35 - num34;
				if (!(num36 > -0.0001) || !(num36 < 0.0001))
				{
					df[num32] = num35;
					if (ce[num32] < 0)
					{
						CouplingRow(num32);
					}
					int num37 = array3[num32];
					int num38;
					for (num38 = ce[num32]; num37 + 3 < num38; num37 += 4)
					{
						wf[array4[num37]] += array5[num37] * num36;
						wf[array4[num37 + 1]] += array5[num37 + 1] * num36;
						wf[array4[num37 + 2]] += array5[num37 + 2] * num36;
						wf[array4[num37 + 3]] += array5[num37 + 3] * num36;
					}
					for (; num37 < num38; num37++)
					{
						wf[array4[num37]] += array5[num37] * num36;
					}
				}
			}
			for (int num39 = 0; num39 < nActF; num39++)
			{
				if (!(br[num39] <= -100000.0))
				{
					double num40 = br[num39] - wf[num39] - num27 * df[num39];
					if (num40 > num28)
					{
						num28 = num40;
					}
				}
			}
			if (num28 < (double)TolMm)
			{
				break;
			}
		}
		WorstShortMm = Math.Max(WorstShortMm, (float)num28);
		FineStageMs[3] = Ms(timestamp);
		FineStageMs[5] = num29;
		FineStageMs[6] = nActF;
		timestamp = Stopwatch.GetTimestamp();
		num2 = 0;
		int num41 = 0;
		for (int num42 = 0; num42 < nActF; num42++)
		{
			int num43 = act[num42];
			F[num43] += (float)df[num42];
			if (F[num43] < 0.0001f)
			{
				F[num43] = 0f;
			}
			else
			{
				forced[num2++] = num43;
			}
			if (gap[num43] != float.MaxValue)
			{
				float num44 = (float)((double)gap[num43] + wf[num42] + num27 * df[num42]);
				if (num44 < DhatMm + 0.5f)
				{
					num41++;
				}
				float num45 = (DhatMm + 2f - num44) / 1.5f;
				num45 = ((num45 >= 1f) ? 1f : ((num45 <= 0f) ? 0f : (num45 * num45 * (3f - 2f * num45))));
				int num46 = ((num43 < nf) ? num43 : (num43 - nf));
				if (num45 > touch[num46])
				{
					touch[num46] = num45;
				}
			}
		}
		Spread(forced, num2, d1);
		Array.Copy(d1, dLast, nfs);
		lastValid = true;
		for (int num47 = nfs; num47 < nf; num47++)
		{
			int num48 = rf.ParA[num47 - ns];
			int num49 = rf.ParB[num47 - ns];
			d1[num47] = new SbV3(0.5f * (d1[num48].x + d1[num49].x), 0.5f * (d1[num48].y + d1[num49].y), 0.5f * (d1[num48].z + d1[num49].z));
		}
		bool result = Publish(push, on, toW);
		FineTouching = num41;
		FineStageMs[4] = Ms(timestamp);
		if (Log)
		{
			LogText = string.Format(CultureInfo.InvariantCulture, "candidates {0}, rows {1}, forces {2}, sweeps {3}, worst {4:F2} mm", num5, nActF, num2, num29, num28);
		}
		return result;
	}

	/// <summary>
	/// What the solver holds after a solve, for the record
	/// (SbVolume.SoftRecordFrame): its counts, each coarse point's need
	/// held and read, and each fine point's two forces, its need held and
	/// read, whether the fine level looked at it, its two rows' gaps and
	/// whether they stood, the body's triangle it lies nearest to, its line
	/// (point and normal), its dent before the way back and its rows'
	/// directions; then, per fine point, the flesh's rise beside the touch
	/// (where it is, where it goes, its limit) and the push before that
	/// rise and after it (RecordPush).
	/// </summary>
	internal void RecordState(BinaryWriter w)
	{
		w.Write(ns);
		w.Write(nf);
		w.Write(nfs);
		for (int i = 0; i < ns; i++)
		{
			w.Write((i < needC.Length) ? needC[i] : 0f);
			w.Write((i < needLiveC.Length) ? needLiveC[i] : 0f);
		}
		for (int j = 0; j < nf; j++)
		{
			int num = nf + j;
			w.Write((j < F.Length) ? F[j] : 0f);
			w.Write((num < F.Length) ? F[num] : 0f);
			w.Write((j < needF.Length) ? needF[j] : 0f);
			w.Write((j < needR.Length) ? needR[j] : 0f);
			w.Write(j < cFlag.Length && cFlag[j]);
			w.Write((j < aGap.Length) ? aGap[j] : 0f);
			w.Write((j < bGap.Length) ? bGap[j] : 0f);
			w.Write(j < isAct.Length && isAct[j]);
			w.Write(num < isAct.Length && isAct[num]);
			w.Write((j < hint.Length) ? hint[j] : (-1));
			Record3(w, uP, j);
			Record3(w, uN, j);
			Record3(w, d1, j);
			Record3(w, Fm, j);
			Record3(w, Fm, num);
		}
		for (int k = 0; k < nf; k++)
		{
			w.Write((k < rY.Length) ? rY[k] : 0f);
			w.Write((k < rTgt.Length) ? rTgt[k] : 0f);
			w.Write((k < rLim.Length) ? rLim[k] : 0f);
			Record3(w, recA, k);
			Record3(w, recB, k);
		}
	}

	/// <summary>The push as a stage of the solve left it, kept for the
	/// record (Rec).</summary>
	private void RecordPush(ref SbV3[] to, SbV3[] push, bool[] on)
	{
		if (to.Length != nf)
		{
			to = new SbV3[nf];
		}
		for (int i = 0; i < nf; i++)
		{
			to[i] = ((i < push.Length && on[i]) ? push[i] : default(SbV3));
		}
	}

	private static void Record3(BinaryWriter w, SbV3[] a, int i)
	{
		SbV3 sbV = ((i < a.Length) ? a[i] : default(SbV3));
		w.Write(sbV.x);
		w.Write(sbV.y);
		w.Write(sbV.z);
	}

	private void CouplingRow(int a)
	{
		int num = act[a];
		int num2 = ((num < nf) ? num : (num - nf));
		int[] array = nbI[num2];
		double[] array2 = nbK[num2];
		SbV3 sbV = Fm[num];
		int num3 = cpStart[a];
		int[] array3 = cpRow;
		double[] array4 = cpVal;
		double num4 = sbV.x;
		double num5 = sbV.y;
		double num6 = sbV.z;
		double num7 = FineDrop;
		for (int i = 0; i < array.Length; i++)
		{
			int num8 = array[i];
			if (!(array2[i] < num7) || num8 == num2)
			{
				if (isAct[num8])
				{
					SbV3 sbV2 = Fm[num8];
					array3[num3] = actIdx[num8];
					array4[num3++] = array2[i] * (num4 * (double)sbV2.x + num5 * (double)sbV2.y + num6 * (double)sbV2.z);
				}
				int num9 = nf + num8;
				if (isAct[num9])
				{
					SbV3 sbV3 = Fm[num9];
					array3[num3] = actIdx[num9];
					array4[num3++] = array2[i] * (num4 * (double)sbV3.x + num5 * (double)sbV3.y + num6 * (double)sbV3.z);
				}
			}
		}
		cpEnd[a] = num3;
	}

	private bool Publish(SbV3[] push, bool[] on, float toW)
	{
		bool reb = Cp.ReboundHz > 0f;
		bool filt = !reb && (OutUpMs > 0f || OutDownMs > 0f);
		if (reb != rebLast)
		{
			Array.Clear(o1, 0, o1.Length);
			Array.Clear(o2, 0, o2.Length);
			Array.Clear(fPrevF, 0, fPrevF.Length);
			rebLast = reb;
		}
		float au = ((OutUpMs > 0f) ? (1f - (float)Math.Exp((0f - dtNow) * 1000f / OutUpMs)) : 1f);
		float ad = ((OutDownMs > 0f) ? (1f - (float)Math.Exp((0f - dtNow) * 1000f / OutDownMs)) : 1f);
		float rw = (float)Math.PI * 2f * Cp.ReboundHz / SbMain.SpringBackTime;
		float rz = Math.Max(Cp.ReboundZeta, 1f);
		float rdt = dtNow;
		SpringK rk2 = SpringPrep(rw, rz, rdt);
		for (int i = 0; i < maxW.Length; i++)
		{
			maxW[i] = 0f;
			anyW[i] = false;
			movW[i] = false;
		}
		SbContactPar.For(par, 0, Math.Min(nf, push.Length), 256, delegate(int a0, int b0, int w)
		{
			for (int l = a0; l < b0; l++)
			{
				SbV3 sbV = d1[l];
				if (reb)
				{
					SbV3 sbV2 = sbV;
					SbV3 y = o1[l];
					SbV3 v = o2[l];
					if (rdt > 0f && (sbV2.Sqr > 0f || y.Sqr > 0f || v.Sqr > 0f))
					{
						if (Rebound(ref y, ref v, sbV2, fPrevF[l], ref rk2, rdt))
						{
							movW[w] = true;
						}
					}
					else if (!(rdt > 0f) && y.Sqr > 0f)
					{
						movW[w] = true;
					}
					o1[l] = y;
					o2[l] = v;
					if (rdt > 0f)
					{
						fPrevF[l] = sbV2;
					}
					sbV = y;
				}
				else if (filt)
				{
					SbV3 sbV3 = o1[l];
					SbV3 sbV4 = o2[l];
					float num3 = ((sbV.Sqr > sbV4.Sqr) ? au : ad);
					sbV3 += (sbV - sbV3) * num3;
					sbV4 += (sbV3 - sbV4) * num3;
					o1[l] = sbV3;
					o2[l] = sbV4;
					sbV = sbV4;
				}
				float sqr = sbV.Sqr;
				if (!(sqr <= 1E-08f))
				{
					push[l] = sbV * toW;
					on[l] = true;
					anyW[w] = true;
					if (sqr > maxW[w])
					{
						maxW[w] = sqr;
					}
				}
			}
		});
		bool flag = false;
		bool flag2 = false;
		float num2 = 0f;
		for (int k = 0; k < maxW.Length; k++)
		{
			if (maxW[k] > num2)
			{
				num2 = maxW[k];
			}
			flag |= anyW[k];
			flag2 |= movW[k];
		}
		FineMaxMm = (float)Math.Sqrt(num2);
		oAny = (filt && flag) || (reb && (flag || flag2));
		return flag;
	}

	/// <summary>The terms of a damped spring's exact step that depend only
	/// on w, zeta and dt (SpringPrep), computed once for a loop of points.</summary>
	private struct SpringK
	{
		internal bool On;

		internal int Kind;

		internal float W;

		internal float ZW;

		internal double WD;

		internal double WW;

		internal double E;

		internal double C;

		internal double SN;

		internal double R1;

		internal double R2;

		internal double R12;

		internal double E1;

		internal double E2;

		internal float Dt;
	}

	private static SpringK SpringPrep(float w, float zeta, float dt)
	{
		SpringK result = default(SpringK);
		if (!(dt > 0f) || !(w > 0f))
		{
			return result;
		}
		result.On = true;
		result.W = w;
		result.Dt = dt;
		if (zeta < 0.999f)
		{
			result.Kind = 0;
			result.WD = w * Math.Sqrt(1.0 - zeta * zeta);
			result.E = Math.Exp(-zeta * w * dt);
			result.C = Math.Cos(result.WD * dt);
			result.SN = Math.Sin(result.WD * dt);
			result.ZW = zeta * w;
			result.WW = (double)w * w;
		}
		else if (zeta <= 1.001f)
		{
			result.Kind = 1;
			result.E = Math.Exp(-w * dt);
		}
		else
		{
			result.Kind = 2;
			double sq = Math.Sqrt((double)zeta * zeta - 1.0);
			result.R1 = -w * (zeta - sq);
			result.R2 = -w * (zeta + sq);
			result.R12 = result.R1 - result.R2;
			result.E1 = Math.Exp(result.R1 * dt);
			result.E2 = Math.Exp(result.R2 * dt);
		}
		return result;
	}

	/// <summary>A damped spring's exact course toward tgt over dt from (x,
	/// v): x'' + 2 zeta w x' + w^2 (x - tgt) = 0, the same at any frame
	/// rate and with no ringing of its own (k from SpringPrep).</summary>
	private static void SpringApply(ref float x, ref float v, float tgt, ref SpringK k)
	{
		if (!k.On)
		{
			return;
		}
		double y = x - tgt;
		double u = v;
		if (k.Kind == 0)
		{
			double y1 = k.E * (y * k.C + (u + k.ZW * y) / k.WD * k.SN);
			double u1 = k.E * (u * k.C - (k.ZW * u + k.WW * y) / k.WD * k.SN);
			y = y1;
			u = u1;
		}
		else if (k.Kind == 1)
		{
			double kk = u + k.W * y;
			double y1 = k.E * (y + kk * k.Dt);
			double u1 = k.E * (u - k.W * kk * k.Dt);
			y = y1;
			u = u1;
		}
		else
		{
			double a = (u - k.R2 * y) / k.R12;
			double b = y - a;
			y = a * k.E1 + b * k.E2;
			u = a * k.R1 * k.E1 + b * k.R2 * k.E2;
		}
		x = (float)(y + tgt);
		v = (float)u;
	}

	/// <summary>A dent's way back toward x (the dent asked now) on the
	/// spring k (SpringPrep: Spring back's rate, Bounce's damping), exact
	/// per axis - the same course at any frame rate. A dent asked deeper
	/// than it stands takes it at once, and so does one asked while the
	/// skin stands on the other side of its rest (swung out past it after a
	/// release, over 120 degrees from the ask): a body is there, and on the
	/// spring the skin would stand in it for the frames the spring takes to
	/// come round. A slide that only turns along the skin keeps the
	/// spring.</summary>
	private static bool Rebound(ref SbV3 y, ref SbV3 v, SbV3 x, SbV3 xPrev, ref SpringK k, float dt)
	{
		float side = SbV3.Dot(y, x);
		if ((x.Sqr >= y.Sqr && x.Sqr > xPrev.Sqr * 1.0001f + 1E-12f) || x.Sqr >= y.Sqr * 1.0001f + 1E-12f || (x.Sqr > 1E-12f && side < 0f && side * side > 0.25f * y.Sqr * x.Sqr))
		{
			y = x;
			v = default(SbV3);
			return false;
		}
		float yx = y.x;
		float yy = y.y;
		float yz = y.z;
		float vx = v.x;
		float vy = v.y;
		float vz = v.z;
		SpringApply(ref yx, ref vx, x.x, ref k);
		SpringApply(ref yy, ref vy, x.y, ref k);
		SpringApply(ref yz, ref vz, x.z, ref k);
		y = new SbV3(yx, yy, yz);
		v = new SbV3(vx, vy, vz);
		if ((y - x).Sqr < 1E-10f * (1f + x.Sqr) && v.Sqr * dt * dt < 1E-10f * (1f + x.Sqr))
		{
			y = x;
			v = default(SbV3);
			return false;
		}
		return true;
	}

	private void AddRow(int r, float g, SbV3 m)
	{
		int num = ((r < nf) ? r : (r - nf));
		if (g < DhatMm)
		{
			g = DhatMm - (DhatMm - g) * fFade[num];
		}
		gap[r] = g;
		mNew[r] = m;
		isAct[r] = true;
		act[nActF++] = r;
	}

	private bool HaveParents(int k, bool[] have)
	{
		for (int i = 0; i < 3; i++)
		{
			if (phiW[3 * k + i] > 0.0001f && !have[phiI[3 * k + i]])
			{
				return false;
			}
		}
		return true;
	}

	private float ThickAt(int k)
	{
		float num = 0f;
		for (int i = 0; i < 3; i++)
		{
			num += phiW[3 * k + i] * thickMm[phiI[3 * k + i]];
		}
		return num;
	}

	private void Spread(int[] list, int n, SbV3[] outv)
	{
		double[] x = sx;
		double[] y = sy;
		double[] z = sz;
		double e = FineEps;
		for (int j = 0; j < n; j++)
		{
			int num = list[j];
			int num2 = ((num < nf) ? num : (num - nf));
			if (!(F[num] <= 0f))
			{
				if (nbI[num2] == null)
				{
					Neighbours(num2);
				}
			}
		}
		int num3 = Math.Max(1, SbContactPar.Helpers + 1);
		int size = Math.Max(128, (nfs + num3 - 1) / num3);
		SbContactPar.For(par, 0, nfs, size, delegate(int i0, int i1, int w)
		{
			for (int l = i0; l < i1; l++)
			{
				x[l] = 0.0;
				y[l] = 0.0;
				z[l] = 0.0;
			}
			for (int m = 0; m < n; m++)
			{
				int num4 = list[m];
				int num5 = ((num4 < nf) ? num4 : (num4 - nf));
				double num6 = F[num4];
				if (!(num6 <= 0.0))
				{
					int[] array = nbI[num5];
					double[] array2 = nbK[num5];
					SbV3 sbV = Fm[num4];
					double num7 = (double)sbV.x * num6;
					double num8 = (double)sbV.y * num6;
					double num9 = (double)sbV.z * num6;
					int num10 = 0;
					int num11 = array.Length;
					while (num10 < num11)
					{
						int num12 = num10 + num11 >> 1;
						if (array[num12] < i0)
						{
							num10 = num12 + 1;
						}
						else
						{
							num11 = num12;
						}
					}
					for (; num10 < array.Length; num10++)
					{
						int num13 = array[num10];
						if (num13 >= i1)
						{
							break;
						}
						double num14 = array2[num10];
						x[num13] += num7 * num14;
						y[num13] += num8 * num14;
						z[num13] += num9 * num14;
					}
					if (num5 >= i0 && num5 < i1)
					{
						x[num5] += num7 * e;
						y[num5] += num8 * e;
						z[num5] += num9 * e;
					}
				}
			}
			for (int num15 = i0; num15 < i1; num15++)
			{
				outv[num15] = new SbV3((float)x[num15], (float)y[num15], (float)z[num15]);
			}
		});
		for (int k = nfs; k < nf; k++)
		{
			outv[k] = default(SbV3);
		}
	}

	private static float Ms(long t0)
	{
		return (float)((double)(Stopwatch.GetTimestamp() - t0) * 1000.0 / (double)Stopwatch.Frequency);
	}

	internal void Reset()
	{
		for (int i = 0; i < fc.Length; i++)
		{
			fc[i] = 0f;
			fcPrev[i] = 0f;
			needC[i] = 0f;
			needLiveC[i] = 0f;
			hintC[i] = -1;
		}
		for (int j = 0; j < F.Length; j++)
		{
			F[j] = 0f;
		}
		lastValid = false;
		for (int k = 0; k < coupleW.Length; k++)
		{
			coupleW[k] = 0f;
			coupleD[k] = default(SbV3);
		}
		for (int l = 0; l < gripG.Length; l++)
		{
			gripG[l] = default(SbV3);
			gripS[l] = default(SbV3);
		}
		gripAny = false;
		gripPrevOk = false;
		colPrevN = 0;
		for (int m = 0; m < touch.Length; m++)
		{
			touch[m] = 0f;
		}
		for (int n = 0; n < o1.Length; n++)
		{
			o1[n] = default(SbV3);
			o2[n] = default(SbV3);
			fPrevF[n] = default(SbV3);
		}
		oAny = false;
		for (int num = 0; num < rbY.Length; num++)
		{
			rbY[num] = default(SbV3);
			rbV[num] = default(SbV3);
			rbX[num] = default(SbV3);
		}
		for (int num2 = 0; num2 < needF.Length; num2++)
		{
			needF[num2] = 0f;
			hint[num2] = -1;
		}
		needsLeft = false;
		for (int num3 = 0; num3 < rY.Length; num3++)
		{
			rY[num3] = 0f;
			rV[num3] = 0f;
			rVec[num3] = default(SbV3);
		}
		riseAny = false;
		ObjectReset();
	}
}
