using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;

namespace HS2Studio.SoftBody;

internal sealed class SbContactSolid
{
	internal static int RotIters = 1;

	internal static int CubeVolumePasses = 3;

	internal static int CubeVolumeAfter = 0;

	internal static float RestMeanK = 0f;

	internal static bool CoupleNoDrift = false;

	private SbV3 latMean;

	internal static float CellM = 0.012f;

	internal static float ShapeK = 0.35f;

	internal static float VolumeK = 1f;

	internal static float BaseK = 0.1f;

	internal static float Damping = 0.5f;

	internal static float SoftM = 0.003f;

	internal static float ContactK = 0.5f;

	internal static float FadeM = 0.09f;

	internal static float ReachM = 0.005f;

	internal static float SkinM = 0.0015f;

	internal static float SideM = 0.004f;

	internal static int Iterations = 4;

	internal static int FollowK = 8;

	internal static float DepthM = 0.06f;

	internal static float ThickK = 0.9f;

	internal static float PushBudgetM = 0.015f;

	internal static float PushKneeM = 0.03f;

	internal static bool ThickPlane = true;

	private float[] thick;

	internal static float WarmM = 0.12f;

	internal static int WarmFrames = 30;

	internal static float MemoryM = 0.02f;

	internal static float MaxM = 0.1f;

	internal static float LatticeHandoff = 0f;

	private float[] rlPrev;

	private bool rlHave;

	internal static float SmoothK = 0.15f;

	internal static float RestK = 0.01f;

	internal static float CoarseK = 0f;

	private int[] clStart;

	private int[] clNodes;

	private float[] clQuat;

	private float[] clAcc;

	private int[] clCnt;

	private int[] nbrStart;

	private int[] nbr;

	private float[] dtmp;

	internal static float OutputK = 0.5f;

	private float[] shown;

	internal float Stiffness = 1f;

	internal float Return;

	internal float[] CubeMaterial;

	internal bool Fitted;

	internal static bool FineBorder = false;

	internal static bool FineLimitOwn = false;

	internal static float FineBorderMin = 0.2f;

	internal static float FineM = 0.015f;

	internal static float FineSpread = 0.8f;

	internal static float FadeTouchM = 0.01f;

	internal static int FinePasses = 4;

	internal static int FinalIters = 2;

	internal static bool FinalAlongNormal = true;

	internal static bool AlongNormal = true;

	internal static float ToutM = 0.03f;

	internal static bool LineRule = false;

	private float[] need;

	private float[] colBox = new float[0];

	private int[] needList;

	private int nNeed;

	private int[] rdStart;

	private int[] rdNode;

	private float[] rdW;

	private int[] skinStart;

	private int[] skinNbr;

	private float[] ud;

	private float[] bs;

	private float[] corr;

	private float[] corrTmp;

	private float[] fadeT;

	private bool[] fineFixed;

	private int nSamp;

	private int[] sampV;

	private float[] sampW;

	private float[] SS;

	private float[] SSN;

	private bool[] sHave;

	private bool[] nearC = new bool[0];

	internal static bool SampleEdges = true;

	internal static bool LatticeAllSamples = true;

	private int[] latPair = new int[0];

	private int nLatPair;

	private bool[] pairCold = new bool[0];

	internal static float HotM = 0.002f;

	internal static int HotRefresh = 3;

	private float[] lastP;

	private float[] lastCol = new float[0];

	private int[] lastKey = new int[0];

	private int[] lastOf = new int[0];

	private int lastCount;

	private bool[] pairL = new bool[256];

	private float[] pairLN = new float[768];

	private int[] act = new int[0];

	private int nAct;

	private float[] lastM = new float[12];

	private int warm;

	private float[] warmCol = new float[0];

	internal static bool ChestWall = true;

	private SbV3 chestC;

	private SbV3 chestN;

	internal static string DumpDir;

	internal static int DumpFrames = 90;

	internal string DumpName;

	private BinaryWriter dump;

	private int dumped;

	private SbV3[] dumpPos;

	private int[] dumpTri;

	private float[] dumpBorder;

	private float dumpBpm;

	internal static bool Diag;

	internal byte[] Why;

	private int curIt;

	internal bool[] Pressed;

	internal float[] Unresolved;

	private static readonly Stopwatch diagSw = new Stopwatch();

	private int nCube;

	private int nNode;

	private int nSkin;

	private float h;

	private float units1 = 1f;

	private float bpm = 1f;

	private int[] colOrder;

	private int[] colStart;

	private Action<int, int, int> shapeBody;

	private Action<int, int, int> volBody;

	private float parG;

	private int[] cube8;

	private float[] X0;

	private bool[] baseNode;

	private float[] kstiff;

	private float[] quat;

	private float[] detR;

	private float[] cubeQ;

	private int[] skinCube;

	private float[] skinW;

	private float[] B;

	private float[] fade;

	private int[] follow;

	private float[] followW;

	private double[] normalInv = new double[16];

	private float[] x;

	private float[] R;

	private float[] dl;

	private float[] vl;

	private float[] res;

	private float[] qFit = new float[4] { 1f, 0f, 0f, 0f };

	private int[] prevKey;

	private float[] prevN;

	private int[] bestC;

	private float[] bestGap;

	private float[] bestN;

	private int[] pairS = new int[256];

	private int[] pairC = new int[256];

	private int nPair;

	private bool moving;

	private float outK = 0.5f;

	internal static float ReturnK = 1f;

	private float[] sp;

	internal float MaxDispMm;

	internal float BuildMs;

	private static readonly int[] CX = new int[8] { 0, 1, 0, 1, 0, 1, 0, 1 };

	private static readonly int[] CY = new int[8] { 0, 0, 1, 1, 0, 0, 1, 1 };

	private static readonly int[] CZ = new int[8] { 0, 0, 0, 0, 1, 1, 1, 1 };

	internal static bool OwnNormals = false;

	internal static bool VolumeOwnNormals = true;

	internal static int OwnNormalPasses = 2;

	private float outSign = 1f;

	private SbV3[] ownN;

	private SbV3[] ownT;

	private float stepDt = 1f / 60f;

	internal static double StatLat;

	internal static double StatWrap;

	internal static bool ParCubes = true;

	internal static bool PalmAlongSlab;

	internal static float RiseK = 0f;

	internal static float RiseM = 0.008f;

	internal static float RiseMaxM = 0.01f;

	internal static int RisePasses = 2;

	internal static float VolumeReturn = 1f;

	internal static float VolumeFixFade = 0.15f;

	internal static int VolumeIters = 40;

	internal static bool VolumeDome = true;

	internal static float VolumeSmoothS = 0.024f;

	internal static float VolumeNearM = 0.05f;

	internal static float VolumeMaxM = 0.02f;

	internal static float VolumeDomeM = 0.06f;

	internal static int VolumePasses = 1;

	internal static int VolumeBlur = 16;

	internal static int VolumeNormalPasses = 10;

	internal bool[] NoLift;

	internal static bool VolumeBlurMask = true;

	private float[] vrInc;

	private float[] vrTmp;

	private float[] vrShape;

	private int[] vrNear;

	private int curColCount;

	internal static bool VolumeGeoMask = false;

	internal static bool VolumeMaskSlabLine = false;

	internal static int VolumeMaskEvery = 1;

	private int vrMaskAge;

	private float[] vrDist;

	private int[] vrHeap;

	private int[] vrPos;

	private int vrHeapN;

	internal static float VolumeMaskOpenS = 0.047f;

	internal static float VolumeGapK = 0.9f;

	internal static float VolumeGapSoft = 0f;

	private float[] vrGap;

	internal static bool LiftOutOfLast = true;

	internal static bool VolumeMembrane = true;

	internal static bool VolumeMembraneHard = false;

	internal static float VolumeMembraneK = 1f;

	internal static float VolumeTightK = 0f;

	internal static float VolumeTightM = 0.004f;

	internal static int VolumeMembraneIters = 20;

	private float[] vmH;

	private float[] vmR;

	private float[] vmP;

	private float[] vmZ;

	private float[] vmQ;

	private float[] vmK;

	private float vmSrcMean = 1f;

	internal static bool VolumeMembraneGeo = false;

	private float[] vmEW;

	private float[] vmDeg;

	internal static float VolumeNearSource = 0f;

	internal static float VolumeSourceInM = 0.008f;

	internal static float VolumeSourceM = 0.03f;

	internal static float VolumeSeamM = 0.08f;

	internal static float VolumeFixTaper = 0.6f;

	private float[] vrSeamW;

	private bool vrDome;

	private bool liftNow;

	private double vrTarget;

	private float[] vrMask;

	private float[] vrLift;

	internal float[] LiftOut;

	private float[] vrH;

	private float[] vrR;

	private float[] vrP;

	private float[] vrZ;

	private float[] vrQ;

	private bool[] vrFix;

	internal static float ReliefK = 0f;

	internal static float ReliefNearM = 0.012f;

	internal static float ReliefClearM = 0.001f;

	internal static float ReliefSmoothS = 0.08f;

	internal static int ReliefSteps = 6;

	private float[] relOut;

	private float[] relS;

	private float[] relT;

	internal static int TangentRelaxPasses = 0;

	internal static float TangentRelaxK = 0.5f;

	private float[] trD;

	private float[] trP;

	internal static float GapFill = 0f;

	private float[] gfP;

	private float[] gfD;

	internal static int PostBendPasses = 5;

	internal static int PostWallPasses = 0;

	internal static float PostBendK = 1f;

	internal static float PostWallK = 0.5f;

	private float[] pbBefore;

	internal static float PlateM = 0.012f;

	internal static float PlateHoldK = 30f;

	internal static float PlateHoldInM = 0.001f;

	internal static float PlateHoldOutM = 0.005f;

	internal static float PlateTol = 0.001f;

	internal static int PlateIters = 6;

	internal static bool PlateProject = false;

	internal static bool PlateHoldSeam = true;

	internal static bool PlateHoldNormal = false;

	internal static bool PlateHoldPressed = true;

	internal static int PlateHoldRings = 1;

	private double[] plHN;

	private double[] plH;

	private double[] plH2;

	internal static double PlateMs;

	internal static float PlateVolume = 1f;

	internal static float PlateVolumeS = 0.05f;

	internal static float PlateVolumeNear = 0f;

	internal static int PlateNearPasses = 16;

	internal static int PlateVolumeIters = 2;

	private double plNeed;

	private double[] plG;

	private double[] plG2;

	internal static float PlateFingerM = 0f;

	internal static float PlateFingerR = 0.008f;

	internal static float PlateFingerInM = 0.004f;

	internal static float PlateFingerOutM = 0.015f;

	private double[] plS2;

	private double[] plW;

	private double[] plM;

	private double[] plC;

	private double[] plE;

	private double[] plEV;

	private double[] plB;

	private double[] plR;

	private double[] plZ;

	private double[] plP;

	private double[] plQ;

	private double[] plT;

	private double[] plDg;

	private double[] plY;

	private double[] plYB;

	private bool[] plFix;

	private double plAreaM2 = 1.0;

	internal static bool Wrap = false;

	internal static float WrapM = 0.015f;

	internal static float WrapK = 1f;

	internal static float WrapClearM = 0.001f;

	internal static float WrapKneeM = 0.03f;

	internal static float WrapBudgetM = 0.015f;

	internal static float WrapVolume = 0f;

	internal static float WrapReturnS = 0.04f;

	internal static float WrapVolumeS = 0.05f;

	internal static float WrapMaxM = 0.06f;

	internal static float WrapTol = 0.001f;

	internal static int WrapNormalPasses = 16;

	internal static int WrapIters = 12;

	internal static int WrapOuter = 4;

	internal static int WrapSpreadPasses = 12;

	internal static int WrapVolumeIters = 6;

	internal SbSurfaceSet Surface;

	internal static double WrapMs;

	internal static bool WrapBound = true;

	private bool[] wrSticky;

	internal static float WrapPressure = 0.3f;

	internal static bool WrapPressureEven = true;

	internal static float WrapPressureShare = 1f;

	internal static float WrapPressureCapM = 0f;

	internal static float WrapPressureMaxM = 0.015f;

	private double wrLam;

	internal static float WrapVolumeClearM = 0f;

	private bool[] wrNear;

	internal float DentFraction;

	internal static float WrapVolumeField = 0f;

	internal static float WrapPassM = 0.015f;

	internal static float WrapStickM = 0.008f;

	internal static float WrapStickS = 0f;

	private float[] wrStickAge;

	internal static float WrapPullS = 0f;

	private float[] wrPull;

	private float[] wrPullW;

	internal static float WrapThickK = 0f;

	internal static float WrapEntryM = 0.03f;

	internal static float WrapDeepK = 0f;

	internal static int WrapDeepPasses = 4;

	private float[] wrBox;

	private double[] wrS2;

	internal static float WrapSlope = 0f;

	internal static int WrapSlopePasses = 3;

	internal static float WrapPenalty = 150f;

	private bool[] wrPen;

	private bool wrPenOn;

	internal static bool WrapNippleFree = true;

	internal static bool WrapNippleDir = true;

	private SbV3[] wrNipN;

	private bool[] wrNipOn;

	private double[] wrW;

	private double[] wrO;

	private double[] wrB;

	private double[] wrR;

	private double[] wrZ;

	private double[] wrP;

	private double[] wrQ;

	private double[] wrT;

	private double[] wrDg;

	private double[] wrY;

	private double[] wrM;

	private double[] wrShown;

	private double[] wrG;

	private double[] wrG2;

	private bool[] wrAct;

	private bool[] wrUnk;

	private double wrNeed;

	private double wrAreaM2 = 1.0;

	private bool wrHave;

	internal static bool ParWrap = true;

	internal static int ParWrapChunk = 128;

	private double[] cgX;

	private double[] cgY;

	private double[] cgBv;

	private double[] cgWv;

	private double[] cgPart;

	private double cgA4;

	private double cgAl;

	private double cgBe;

	private int cgSz;

	private Action<int, int, int> cgT;

	private Action<int, int, int> cgYb;

	private Action<int, int, int> cgInit;

	private Action<int, int, int> cgUpd;

	private Action<int, int, int> cgPu;

	internal float WrapMOver;

	internal double[] HoldW;

	internal double[] FullHi;

	internal double[] LastFullH;

	internal bool[] Cand;

	internal SbV3[] GivenN;

	internal SbV3[] LastN;

	internal int FineRings = 3;

	internal bool KindBend;

	internal bool KeepForFine;

	internal readonly double[] FineLast = new double[5];

	internal static readonly double[] FineSt = new double[8];

	internal static float FineFingerM = 0.006f;

	internal static float FinePalmM = 0.01f;

	internal static float FineOpenM = 0f;

	internal static int FineBendRings = 4;

	private int[] fnBkHead;

	private int[] fnBkNode;

	private int[] fnBkNext;

	private static readonly double[] Pow8 = new double[13]
	{
		1.0, 0.8, 0.64, 0.512, 0.4096, 0.32768, 0.262144, 0.2097152, 0.16777216, 0.134217728,
		0.1073741824, 0.08589934592, 0.068719476736
	};

	internal static bool FineHoldNipple = true;

	private bool[] fnNip;

	internal static bool FinePenInit = true;

	internal static bool FineResid = true;

	private bool fnResid;

	private bool fnOn;

	private int[] fnU;

	private int[] fnR1;

	private int[] fnDist;

	private int[] fnQ;

	private int[] kbD;

	private int[] kbQ;

	private int fnUn;

	private int fnR1n;

	private bool[] fnMark;

	private bool[] fnMark2;

	private double[] kbF;

	private double[] kbP;

	private double[] fnBd;

	private double[] fnSw;

	private double[] fnS2M;

	private double[] fnKm;

	internal static float FineDeepK = 0.4f;

	internal static float FineDeepFromM = 0.01f;

	private double[] kbDep;

	internal static bool FineFingersOnly = true;

	internal static int FinePalmRings = 2;

	internal int FineIters = 6;

	internal int FineOuter = 4;

	internal static float FineMaxM = 0f;

	internal static int FineBinGrid = 4;

	private int[] fbBin;

	private int[] fbCol;

	private int[] fbCnt;

	private float[] fbBox;

	private int fbStride;

	private int fbBins;

	internal static bool BendPressed = false;

	internal static float BendPressedK = 1f;

	internal static int BendPasses = 3;

	internal static float BendK = 0.5f;

	internal static float BendMu = -0.53f;

	private float[] bendU;

	private float[] bendT;

	private double vrSum;

	internal static float NippleRigid = 1f;

	internal static float NippleM = 0.016f;

	internal static float NippleCoreM = 0.003f;

	internal static float NippleSoftM = 0.002f;

	internal static bool NippleFit = false;

	internal static bool NippleProject = false;

	internal static bool NippleOutOfState = true;

	internal static bool NippleByArea = false;

	private int nipTip = -1;

	private int[] nipIdx;

	private float[] nipW;

	internal float[] NipOut;

	internal static float CoupleDeepM = 0f;

	internal static float CoupleDeepMax = 3f;

	internal static float CoupleKeepM = 0f;

	internal static float GripK = 0f;

	internal static float GripM = 0.01f;

	internal static float GripInM = 0.004f;

	internal static float GripMemS = 0.25f;

	internal static float GripMaxR = 0.012f;

	internal static bool GripRay = false;

	private float[] gripV;

	private float[] gripAge;

	private bool[] gripHas;

	internal static bool WrapHybrid = true;

	private bool hyIn;

	private SbV3[] hyLat;

	private bool[] hyPressed;

	internal static int WrapLatticeEvery = 1;

	private int hyCount;

	private float hyDt;

	private bool hyM1;

	internal static float WrapUnderK = 0f;

	internal static float WrapUnderM = 0.015f;

	internal static float WrapPressureRampM = 0.03f;

	internal static int WrapRampPasses = 10;

	private double[] wrDist;

	private double wrGa;

	internal static bool WrapUnderRamp = true;

	internal static float RimK = 0f;

	internal static float RimNearM = 0.003f;

	internal static float RimFarM = 0.01f;

	internal static float RimMaxM = 0.008f;

	private double[] rmA;

	private double[] rmB;

	private double[] rmT;

	private double rmEdge;

	internal static float WrapGlueK = 0f;

	internal static bool WrapNippleRide = false;

	internal static float WrapAdhK = 0f;

	internal static float WrapAdhM = 0.02f;

	internal static int WrapAdhPasses = 4;

	private double[] wrAdh;

	private bool wrAdhOn;

	private bool[] wrNip;

	private float[] wrEng;

	private float[] wrEng2;

	internal static bool CoupleWrapDepth = false;

	internal static float CoupleArmKeepM = 0f;

	internal static float CoupleWrapGain = 1f;

	internal static float CoupleWrapS = 0f;

	internal static int CoupleWrapPasses = 0;

	private double[] wrRawO;

	private double[] wrSmO;

	private double[] wrSpA;

	private double[] wrSpB;

	internal static bool CoupleBox = false;

	internal static float BoxFingerKeepM = 0.015f;

	internal static float BoxHandKeepM = 0.02f;

	internal static float BoxArmKeepM = 0.015f;

	internal static float BoxRidge = 0.05f;

	internal static float BoxOverM = 0.001f;

	internal static int BoxIters = 6;

	internal static float BoxKi = 0f;

	internal static float BoxKp = 1f;

	internal static float BoxLeakS = 0.5f;

	internal static float BoxIMaxM = 0.08f;

	private readonly double[] bxI = new double[12];

	private readonly double[] bxPs = new double[12];

	private readonly double[] bxQ = new double[12];

	internal static float BoxSmoothS = 0f;

	private bool[] bxUse;

	private SbV3[] bxMove;

	private double[] bxLo;

	private double[] bxHi;

	private double[] bxW;

	private readonly double[] bxH = new double[144];

	private readonly double[] bxG = new double[12];

	private readonly double[] bxP = new double[12];

	private readonly double[] bxR = new double[12];

	internal static float CoupleFingerKeepM = 0.02f;

	internal static float CoupleHandKeepM = 0.015f;

	internal static float CoupleFingerR = 0.009f;

	internal static float CoupleArmR = 0.015f;

	internal static bool CoupleClampHand = false;

	internal static bool CoupleClampAll = false;

	internal static float WrapFingerM = 0.01f;

	internal static float WrapShallowM = 0f;

	internal static bool WrapSeamFade = true;

	private bool wrSeamDone;

	internal static int WrapFingerPasses = 3;

	private byte[] wrKind;

	internal static float CoupleGap = 0f;

	internal static float CoupleGapM = 0.02f;

	internal static float CoupleGapS = 0.3f;

	internal static int CoupleGapMode = 1;

	private double[] wrGapO;

	private SbV3[] wrN;

	internal static float CoupleHoverK = 0f;

	internal static int CoupleHoverRings = 8;

	private bool[] hyHover;

	private bool[] hyHover2;

	internal static bool LiftOutOfCouple = false;

	internal static bool NippleRing = false;

	internal static float NippleRingInM = 0.006f;

	internal static float NippleRingOutM = 0.012f;

	internal static float NippleRingCoreM = 0.004f;

	internal static float NippleMinHeight = 0.25f;

	private int[] nipRing;

	private float[] nipCoreW;

	private readonly double[] nfH = new double[9];

	private readonly double[] nfX = new double[9];

	private readonly double[] nfI = new double[9];

	internal static int LatticeReadSmooth = 4;

	internal static float LatticeReadK = 0.5f;

	private float[] lrA;

	private float[] lrB;

	internal static float LatticeLocalM = 0.003f;

	internal static float LatticeLocalFarM = 0f;

	internal static float LatticeDeepM = 0.025f;

	internal static float LatticeFarMaxR = 0f;

	internal static float LatticeCoreM = 0.003f;

	internal static float LatticeFarMinR = 0f;

	private float[] skinArea;

	private float[] edgeLen;

	private float[] riseD;

	private float[] riseR;

	private float[] riseT;

	private int[] riseHeap;

	internal static float SolidFriction = 0.8f;

	internal static int GripIters = 6;

	private float[] cColRows = new float[0];

	private readonly float[] clA = new float[9];

	private readonly float[] clR = new float[9];

	internal static bool BulkOut = true;

	internal static float CoupleBulkKeepM = 0f;

	internal static bool SplineRead = true;

	private float[][] cAw = new float[0][];

	private float[][] cRotw = new float[0][];

	internal int Cubes => nCube;

	internal double[] ShownW => wrShown;

	internal double[] GapO => wrGapO;

	internal byte[] Kind => wrKind;

	internal bool[] FineActive => fnMark;

	internal int NipTip => nipTip;

	private float Budget(float want)
	{
		float num = PushKneeM * units1;
		float num2 = PushBudgetM * units1;
		if (!(want <= num))
		{
			return num + num2 * (float)Math.Tanh((want - num) / num2);
		}
		return want;
	}

	private static void Restart(Stopwatch sw)
	{
		sw.Reset();
		sw.Start();
	}

	private void Lap(int k)
	{
		if (Diag)
		{
			Restart(diagSw);
		}
	}

	internal static SbContactSolid Build(SbV3[] pos, int n, int[] tri, float[] border, float[] give, float bpm, out string note)
	{
		note = null;
		long timestamp = Stopwatch.GetTimestamp();
		if (n < 16 || tri == null || tri.Length < 30)
		{
			note = "skin too small";
			return null;
		}
		SbContactSolid sbContactSolid = new SbContactSolid();
		float num = (sbContactSolid.h = CellM * bpm);
		sbContactSolid.nSkin = n;
		sbContactSolid.bpm = bpm;
		Dictionary<long, int> dictionary = new Dictionary<long, int>();
		for (int i = 0; i + 2 < tri.Length; i += 3)
		{
			for (int j = 0; j < 3; j++)
			{
				int num2 = tri[i + j];
				int num3 = tri[i + (j + 1) % 3];
				long key = ((num2 < num3) ? ((long)num2 * (long)n + num3) : ((long)num3 * (long)n + num2));
				dictionary.TryGetValue(key, out var value);
				dictionary[key] = value + 1;
			}
		}
		Dictionary<int, int> dictionary2 = new Dictionary<int, int>();
		for (int k = 0; k + 2 < tri.Length; k += 3)
		{
			for (int l = 0; l < 3; l++)
			{
				int num4 = tri[k + l];
				int num5 = tri[k + (l + 1) % 3];
				long key2 = ((num4 < num5) ? ((long)num4 * (long)n + num5) : ((long)num5 * (long)n + num4));
				if (dictionary[key2] == 1 && !dictionary2.ContainsKey(num4))
				{
					dictionary2[num4] = num5;
				}
			}
		}
		List<SbV3> list = new List<SbV3>();
		for (int m = 0; m < n; m++)
		{
			list.Add(pos[m]);
		}
		List<int> list2 = new List<int>(tri);
		HashSet<int> hashSet = new HashSet<int>();
		List<int> list3 = new List<int>();
		foreach (KeyValuePair<int, int> item4 in dictionary2)
		{
			if (hashSet.Contains(item4.Key))
			{
				continue;
			}
			List<int> list4 = new List<int>();
			int num6 = item4.Key;
			while (!hashSet.Contains(num6) && dictionary2.ContainsKey(num6))
			{
				hashSet.Add(num6);
				list4.Add(num6);
				num6 = dictionary2[num6];
			}
			if (list4.Count < 3)
			{
				continue;
			}
			SbV3 item = default(SbV3);
			foreach (int item5 in list4)
			{
				item += pos[item5];
			}
			item *= 1f / (float)list4.Count;
			int count = list.Count;
			list.Add(item);
			for (int num7 = 0; num7 < list4.Count; num7++)
			{
				int item2 = list4[num7];
				int item3 = list4[(num7 + 1) % list4.Count];
				list2.Add(item3);
				list2.Add(item2);
				list2.Add(count);
			}
			list3.AddRange(list4);
		}
		if (list3.Count < 3)
		{
			note = "no border loop";
			return null;
		}
		SbV3 sbV = default(SbV3);
		foreach (int item6 in list3)
		{
			sbV += pos[item6];
		}
		sbV *= 1f / (float)list3.Count;
		double[] array = new double[9];
		foreach (int item7 in list3)
		{
			SbV3 sbV2 = pos[item7] - sbV;
			float[] array2 = new float[3] { sbV2.x, sbV2.y, sbV2.z };
			for (int num8 = 0; num8 < 3; num8++)
			{
				for (int num9 = 0; num9 < 3; num9++)
				{
					array[num8 * 3 + num9] += array2[num8] * array2[num9];
				}
			}
		}
		SbV3 b = SmallestEigen(array);
		double num10 = 0.0;
		for (int num11 = 0; num11 < n; num11++)
		{
			num10 += (double)SbV3.Dot(pos[num11] - sbV, b);
		}
		if (num10 < 0.0)
		{
			b *= -1f;
		}
		SbV3[] array3 = new SbV3[n];
		for (int num12 = 0; num12 + 2 < tri.Length; num12 += 3)
		{
			int num13 = tri[num12];
			int num14 = tri[num12 + 1];
			int num15 = tri[num12 + 2];
			if (num13 < n && num14 < n && num15 < n)
			{
				SbV3 sbV3 = Cross(pos[num14] - pos[num13], pos[num15] - pos[num13]);
				array3[num13] += sbV3;
				array3[num14] += sbV3;
				array3[num15] += sbV3;
			}
		}
		SbV3 sbV4 = default(SbV3);
		for (int num16 = 0; num16 < n; num16++)
		{
			sbV4 += pos[num16];
		}
		sbV4 *= 1f / (float)n;
		double num17 = 0.0;
		for (int num18 = 0; num18 < n; num18++)
		{
			num17 += (double)SbV3.Dot(array3[num18], pos[num18] - sbV4);
		}
		float num19 = ((num17 < 0.0) ? 1 : (-1));
		float num20 = 0.001f * bpm;
		sbContactSolid.outSign = 0f - num19;
		sbContactSolid.thick = new float[n];
		for (int num21 = 0; num21 < n; num21++)
		{
			float num22 = (float)Math.Sqrt(array3[num21].Sqr);
			if (num22 < 1E-12f)
			{
				sbContactSolid.thick[num21] = DepthM;
				continue;
			}
			SbV3 sbV5 = array3[num21] * (num19 / num22);
			float num23 = float.MaxValue;
			for (int num24 = 0; num24 + 2 < list2.Count; num24 += 3)
			{
				float num25 = RayTri(pos[num21], sbV5, list[list2[num24]], list[list2[num24 + 1]], list[list2[num24 + 2]]);
				if (num25 > num20 && num25 < num23)
				{
					num23 = num25;
				}
			}
			float num26 = SbV3.Dot(sbV5, b);
			float val = SbV3.Dot(pos[num21] - sbV, b);
			if (ThickPlane && num26 < -1E-06f)
			{
				num23 = Math.Min(num23, Math.Max(0f, val) / (0f - num26));
			}
			sbContactSolid.thick[num21] = ((num23 < float.MaxValue) ? (num23 / bpm) : DepthM);
		}
		SbV3 sbV6 = new SbV3(float.MaxValue, float.MaxValue, float.MaxValue);
		SbV3 sbV7 = new SbV3(float.MinValue, float.MinValue, float.MinValue);
		foreach (SbV3 item8 in list)
		{
			sbV6 = new SbV3(Math.Min(sbV6.x, item8.x), Math.Min(sbV6.y, item8.y), Math.Min(sbV6.z, item8.z));
			sbV7 = new SbV3(Math.Max(sbV7.x, item8.x), Math.Max(sbV7.y, item8.y), Math.Max(sbV7.z, item8.z));
		}
		sbV6 -= new SbV3(2f * num, 2f * num, 2f * num);
		sbV7 += new SbV3(2f * num, 2f * num, 2f * num);
		int num27 = (int)Math.Ceiling((sbV7.x - sbV6.x) / num);
		int num28 = (int)Math.Ceiling((sbV7.y - sbV6.y) / num);
		int num29 = (int)Math.Ceiling((sbV7.z - sbV6.z) / num);
		if ((long)num27 * (long)num28 * num29 > 400000)
		{
			note = "lattice too large";
			return null;
		}
		bool[] array4 = new bool[num27 * num28 * num29];
		List<float>[] array5 = new List<float>[num27 * num28];
		float num30 = 0.500173f;
		float num31 = 0.500311f;
		List<SbV3> list5 = list;
		List<int> list6 = list2;
		for (int num32 = 0; num32 + 2 < list6.Count; num32 += 3)
		{
			SbV3 sbV8 = list5[list6[num32]];
			SbV3 sbV9 = list5[list6[num32 + 1]];
			SbV3 sbV10 = list5[list6[num32 + 2]];
			int num33 = Math.Max(0, (int)Math.Floor((Math.Min(sbV8.x, Math.Min(sbV9.x, sbV10.x)) - sbV6.x) / num - num30));
			int num34 = Math.Min(num27 - 1, (int)Math.Ceiling((Math.Max(sbV8.x, Math.Max(sbV9.x, sbV10.x)) - sbV6.x) / num - num30));
			int num35 = Math.Max(0, (int)Math.Floor((Math.Min(sbV8.y, Math.Min(sbV9.y, sbV10.y)) - sbV6.y) / num - num31));
			int num36 = Math.Min(num28 - 1, (int)Math.Ceiling((Math.Max(sbV8.y, Math.Max(sbV9.y, sbV10.y)) - sbV6.y) / num - num31));
			float num37 = (sbV9.y - sbV10.y) * (sbV8.x - sbV10.x) + (sbV10.x - sbV9.x) * (sbV8.y - sbV10.y);
			if (Math.Abs(num37) < 1E-20f)
			{
				continue;
			}
			for (int num38 = num33; num38 <= num34; num38++)
			{
				for (int num39 = num35; num39 <= num36; num39++)
				{
					float num40 = sbV6.x + ((float)num38 + num30) * num;
					float num41 = sbV6.y + ((float)num39 + num31) * num;
					float num42 = ((sbV9.y - sbV10.y) * (num40 - sbV10.x) + (sbV10.x - sbV9.x) * (num41 - sbV10.y)) / num37;
					float num43 = ((sbV10.y - sbV8.y) * (num40 - sbV10.x) + (sbV8.x - sbV10.x) * (num41 - sbV10.y)) / num37;
					float num44 = 1f - num42 - num43;
					if (!(num42 < 0f) && !(num43 < 0f) && !(num44 < 0f))
					{
						List<float> list7 = array5[num38 * num28 + num39];
						if (list7 == null)
						{
							list7 = (array5[num38 * num28 + num39] = new List<float>(4));
						}
						list7.Add(num42 * sbV8.z + num43 * sbV9.z + num44 * sbV10.z);
					}
				}
			}
		}
		for (int num45 = 0; num45 < num27; num45++)
		{
			for (int num46 = 0; num46 < num28; num46++)
			{
				List<float> list8 = array5[num45 * num28 + num46];
				if (list8 == null || list8.Count < 2)
				{
					continue;
				}
				list8.Sort();
				for (int num47 = 0; num47 < num29; num47++)
				{
					float num48 = sbV6.z + ((float)num47 + 0.5f) * num;
					int num49 = 0;
					for (int num50 = 0; num50 < list8.Count; num50++)
					{
						if (list8[num50] < num48)
						{
							num49++;
						}
					}
					if ((num49 & 1) == 1)
					{
						array4[(num45 * num28 + num46) * num29 + num47] = true;
					}
				}
			}
		}
		List<int> list9 = new List<int>();
		List<float> list10 = new List<float>();
		for (int num51 = 0; num51 < n; num51++)
		{
			list9.Add(num51);
			list9.Add(num51);
			list9.Add(num51);
			list10.Add(1f);
			list10.Add(0f);
			list10.Add(0f);
		}
		HashSet<long> hashSet2 = new HashSet<long>();
		for (int num52 = 0; num52 + 2 < tri.Length; num52 += 3)
		{
			if (!SampleEdges)
			{
				break;
			}
			for (int num53 = 0; num53 < 3; num53++)
			{
				int num54 = tri[num52 + num53];
				int num55 = tri[num52 + (num53 + 1) % 3];
				if (num54 != num55 && num54 < n && num55 < n && hashSet2.Add((num54 < num55) ? ((long)num54 * (long)n + num55) : ((long)num55 * (long)n + num54)))
				{
					list9.Add(num54);
					list9.Add(num55);
					list9.Add(num55);
					list10.Add(0.5f);
					list10.Add(0.5f);
					list10.Add(0f);
				}
			}
		}
		for (int num56 = 0; num56 + 2 < tri.Length; num56 += 3)
		{
			int num57 = tri[num56];
			int num58 = tri[num56 + 1];
			int num59 = tri[num56 + 2];
			if (num57 != num58 && num58 != num59 && num57 != num59 && num57 < n && num58 < n && num59 < n)
			{
				list9.Add(num57);
				list9.Add(num58);
				list9.Add(num59);
				list10.Add(1f / 3f);
				list10.Add(1f / 3f);
				list10.Add(1f / 3f);
			}
		}
		int num60 = (sbContactSolid.nSamp = list9.Count / 3);
		sbContactSolid.sampV = list9.ToArray();
		sbContactSolid.sampW = list10.ToArray();
		SbV3[] array6 = new SbV3[num60];
		for (int num61 = 0; num61 < num60; num61++)
		{
			array6[num61] = pos[list9[3 * num61]] * list10[3 * num61] + pos[list9[3 * num61 + 1]] * list10[3 * num61 + 1] + pos[list9[3 * num61 + 2]] * list10[3 * num61 + 2];
		}
		int[] array7 = new int[num60];
		for (int num62 = 0; num62 < num60; num62++)
		{
			int num63 = Clamp((int)Math.Floor((array6[num62].x - sbV6.x) / num), 0, num27 - 1);
			int num64 = Clamp((int)Math.Floor((array6[num62].y - sbV6.y) / num), 0, num28 - 1);
			int num65 = Clamp((int)Math.Floor((array6[num62].z - sbV6.z) / num), 0, num29 - 1);
			array7[num62] = (num63 * num28 + num64) * num29 + num65;
			array4[array7[num62]] = true;
		}
		int[] array8 = new int[array4.Length];
		List<int> list11 = new List<int>();
		for (int num66 = 0; num66 < array4.Length; num66++)
		{
			array8[num66] = -1;
			if (array4[num66])
			{
				array8[num66] = list11.Count;
				list11.Add(num66);
			}
		}
		sbContactSolid.nCube = list11.Count;
		int[] array9 = new int[9];
		for (int num67 = 0; num67 < sbContactSolid.nCube; num67++)
		{
			int num68 = list11[num67];
			array9[1 + ((((num68 / (num28 * num29)) & 1) << 2) | (((num68 / num29 % num28) & 1) << 1) | ((num68 % num29) & 1))]++;
		}
		for (int num69 = 0; num69 < 8; num69++)
		{
			array9[num69 + 1] += array9[num69];
		}
		sbContactSolid.colStart = (int[])array9.Clone();
		sbContactSolid.colOrder = new int[sbContactSolid.nCube];
		for (int num70 = 0; num70 < sbContactSolid.nCube; num70++)
		{
			int num71 = list11[num70];
			sbContactSolid.colOrder[array9[(((num71 / (num28 * num29)) & 1) << 2) | (((num71 / num29 % num28) & 1) << 1) | ((num71 % num29) & 1)]++] = num70;
		}
		int num72 = num27 + 1;
		int num73 = num28 + 1;
		int num74 = num29 + 1;
		int[] array10 = new int[num72 * num73 * num74];
		for (int num75 = 0; num75 < array10.Length; num75++)
		{
			array10[num75] = -1;
		}
		List<float> list12 = new List<float>();
		sbContactSolid.cube8 = new int[8 * sbContactSolid.nCube];
		for (int num76 = 0; num76 < sbContactSolid.nCube; num76++)
		{
			int num77 = list11[num76];
			int num78 = num77 / (num28 * num29);
			int num79 = num77 / num29 % num28;
			int num80 = num77 % num29;
			for (int num81 = 0; num81 < 8; num81++)
			{
				int num82 = num78 + CX[num81];
				int num83 = num79 + CY[num81];
				int num84 = num80 + CZ[num81];
				int num85 = (num82 * num73 + num83) * num74 + num84;
				if (array10[num85] < 0)
				{
					array10[num85] = list12.Count / 3;
					list12.Add(sbV6.x + (float)num82 * num);
					list12.Add(sbV6.y + (float)num83 * num);
					list12.Add(sbV6.z + (float)num84 * num);
				}
				sbContactSolid.cube8[8 * num76 + num81] = array10[num85];
			}
		}
		sbContactSolid.X0 = list12.ToArray();
		sbContactSolid.nNode = sbContactSolid.X0.Length / 3;
		int num86 = sbContactSolid.nNode;
		sbContactSolid.nbrStart = new int[num86 + 1];
		List<int> list13 = new List<int>();
		int[] array11 = new int[num86];
		for (int num87 = 0; num87 < array10.Length; num87++)
		{
			if (array10[num87] >= 0)
			{
				array11[array10[num87]] = num87;
			}
		}
		for (int num88 = 0; num88 < num86; num88++)
		{
			sbContactSolid.nbrStart[num88] = list13.Count;
			int num89 = array11[num88];
			int num90 = num89 / (num73 * num74);
			int num91 = num89 / num74 % num73;
			int num92 = num89 % num74;
			if (num90 > 0 && array10[num89 - num73 * num74] >= 0)
			{
				list13.Add(array10[num89 - num73 * num74]);
			}
			if (num90 < num72 - 1 && array10[num89 + num73 * num74] >= 0)
			{
				list13.Add(array10[num89 + num73 * num74]);
			}
			if (num91 > 0 && array10[num89 - num74] >= 0)
			{
				list13.Add(array10[num89 - num74]);
			}
			if (num91 < num73 - 1 && array10[num89 + num74] >= 0)
			{
				list13.Add(array10[num89 + num74]);
			}
			if (num92 > 0 && array10[num89 - 1] >= 0)
			{
				list13.Add(array10[num89 - 1]);
			}
			if (num92 < num74 - 1 && array10[num89 + 1] >= 0)
			{
				list13.Add(array10[num89 + 1]);
			}
		}
		sbContactSolid.nbrStart[num86] = list13.Count;
		sbContactSolid.nbr = list13.ToArray();
		sbContactSolid.dtmp = new float[3 * num86];
		List<int> list14 = new List<int>();
		List<int> list15 = new List<int>();
		for (int num93 = 0; num93 < num72 - 1; num93 += 2)
		{
			for (int num94 = 0; num94 < num73 - 1; num94 += 2)
			{
				for (int num95 = 0; num95 < num74 - 1; num95 += 2)
				{
					int count2 = list15.Count;
					for (int num96 = 0; num96 < 4; num96++)
					{
						for (int num97 = 0; num97 < 4; num97++)
						{
							for (int num98 = 0; num98 < 4; num98++)
							{
								int num99 = num93 + num96;
								int num100 = num94 + num97;
								int num101 = num95 + num98;
								if (num99 < num72 && num100 < num73 && num101 < num74)
								{
									int num102 = array10[(num99 * num73 + num100) * num74 + num101];
									if (num102 >= 0)
									{
										list15.Add(num102);
									}
								}
							}
						}
					}
					if (list15.Count - count2 < 12)
					{
						list15.RemoveRange(count2, list15.Count - count2);
					}
					else
					{
						list14.Add(count2);
					}
				}
			}
		}
		list14.Add(list15.Count);
		sbContactSolid.clStart = list14.ToArray();
		sbContactSolid.clNodes = list15.ToArray();
		int num103 = sbContactSolid.clStart.Length - 1;
		sbContactSolid.clQuat = new float[4 * num103];
		for (int num104 = 0; num104 < num103; num104++)
		{
			sbContactSolid.clQuat[4 * num104] = 1f;
		}
		sbContactSolid.clAcc = new float[3 * num86];
		sbContactSolid.clCnt = new int[num86];
		sbContactSolid.baseNode = new bool[num86];
		float[] array12 = new float[num86];
		for (int num105 = 0; num105 < num86; num105++)
		{
			SbV3 sbV11 = new SbV3(sbContactSolid.X0[3 * num105], sbContactSolid.X0[3 * num105 + 1], sbContactSolid.X0[3 * num105 + 2]);
			array12[num105] = SbV3.Dot(sbV11 - sbV, b);
			sbContactSolid.baseNode[num105] = array12[num105] < 0.5f * num;
		}
		sbContactSolid.skinCube = new int[num60];
		sbContactSolid.skinW = new float[8 * num60];
		sbContactSolid.B = new float[3 * n];
		for (int num106 = 0; num106 < n; num106++)
		{
			sbContactSolid.B[3 * num106] = pos[num106].x;
			sbContactSolid.B[3 * num106 + 1] = pos[num106].y;
			sbContactSolid.B[3 * num106 + 2] = pos[num106].z;
		}
		for (int num107 = 0; num107 < num60; num107++)
		{
			int num108 = array7[num107];
			sbContactSolid.skinCube[num107] = array8[num108];
			int num109 = num108 / (num28 * num29);
			int num110 = num108 / num29 % num28;
			int num111 = num108 % num29;
			float num112 = Clamp01((array6[num107].x - sbV6.x) / num - (float)num109);
			float num113 = Clamp01((array6[num107].y - sbV6.y) / num - (float)num110);
			float num114 = Clamp01((array6[num107].z - sbV6.z) / num - (float)num111);
			for (int num115 = 0; num115 < 8; num115++)
			{
				sbContactSolid.skinW[8 * num107 + num115] = ((CX[num115] == 1) ? num112 : (1f - num112)) * ((CY[num115] == 1) ? num113 : (1f - num113)) * ((CZ[num115] == 1) ? num114 : (1f - num114));
			}
		}
		int[] array13 = new int[n + 1];
		List<int> list16 = new List<int>(64 * n);
		List<float> list17 = new List<float>(64 * n);
		float[] array14 = new float[12];
		for (int num116 = 0; num116 < n; num116++)
		{
			array13[num116] = list16.Count;
			if (sbContactSolid.skinCube[num116] < 0)
			{
				continue;
			}
			float num117 = (pos[num116].x - sbV6.x) / num;
			float num118 = (pos[num116].y - sbV6.y) / num;
			float num119 = (pos[num116].z - sbV6.z) / num;
			int num120 = (int)Math.Floor(num117);
			int num121 = (int)Math.Floor(num118);
			int num122 = (int)Math.Floor(num119);
			SplineW(num117 - (float)num120, array14, 0);
			SplineW(num118 - (float)num121, array14, 4);
			SplineW(num119 - (float)num122, array14, 8);
			int count3 = list16.Count;
			float num123 = 0f;
			for (int num124 = 0; num124 < 4; num124++)
			{
				for (int num125 = 0; num125 < 4; num125++)
				{
					for (int num126 = 0; num126 < 4; num126++)
					{
						int num127 = num120 - 1 + num124;
						int num128 = num121 - 1 + num125;
						int num129 = num122 - 1 + num126;
						if (num127 < 0 || num128 < 0 || num129 < 0 || num127 >= num72 || num128 >= num73 || num129 >= num74)
						{
							continue;
						}
						int num130 = array10[(num127 * num73 + num128) * num74 + num129];
						if (num130 >= 0)
						{
							float num131 = array14[num124] * array14[4 + num125] * array14[8 + num126];
							if (!(num131 <= 1E-07f))
							{
								list16.Add(num130);
								list17.Add(num131);
								num123 += num131;
							}
						}
					}
				}
			}
			if (num123 < 0.5f)
			{
				list16.RemoveRange(count3, list16.Count - count3);
				list17.RemoveRange(count3, list17.Count - count3);
				continue;
			}
			for (int num132 = count3; num132 < list17.Count; num132++)
			{
				list17[num132] /= num123;
			}
		}
		array13[n] = list16.Count;
		sbContactSolid.rdStart = array13;
		sbContactSolid.rdNode = list16.ToArray();
		sbContactSolid.rdW = list17.ToArray();
		int num133 = Math.Min(FollowK, n);
		sbContactSolid.follow = new int[num133 * num86];
		sbContactSolid.followW = new float[num133 * num86];
		float[] array15 = new float[num133];
		int[] array16 = new int[num133];
		for (int num134 = 0; num134 < num86; num134++)
		{
			for (int num135 = 0; num135 < num133; num135++)
			{
				array15[num135] = float.MaxValue;
				array16[num135] = 0;
			}
			float num136 = sbContactSolid.X0[3 * num134];
			float num137 = sbContactSolid.X0[3 * num134 + 1];
			float num138 = sbContactSolid.X0[3 * num134 + 2];
			for (int num139 = 0; num139 < n; num139++)
			{
				float num140 = pos[num139].x - num136;
				float num141 = pos[num139].y - num137;
				float num142 = pos[num139].z - num138;
				float num143 = num140 * num140 + num141 * num141 + num142 * num142;
				if (!(num143 >= array15[num133 - 1]))
				{
					int num144 = num133 - 1;
					while (num144 > 0 && array15[num144 - 1] > num143)
					{
						array15[num144] = array15[num144 - 1];
						array16[num144] = array16[num144 - 1];
						num144--;
					}
					array15[num144] = num143;
					array16[num144] = num139;
				}
			}
			float num145 = 0f;
			float num146 = (float)Math.Sqrt(array15[0]);
			for (int num147 = 0; num147 < num133; num147++)
			{
				float num148 = (float)Math.Exp((0f - array15[num147]) / (6.25f * num * num)) + 1E-09f;
				sbContactSolid.followW[num133 * num134 + num147] = num148;
				sbContactSolid.follow[num133 * num134 + num147] = array16[num147];
				num145 += num148;
			}
			float num149 = (sbContactSolid.baseNode[num134] ? 0f : Clamp01(Math.Max(0f, array12[num134]) / Math.Max(Math.Max(0f, array12[num134]) + num146, 1E-09f)));
			for (int num150 = 0; num150 < num133; num150++)
			{
				sbContactSolid.followW[num133 * num134 + num150] *= num149 / num145;
			}
		}
		sbContactSolid.fade = new float[n];
		sbContactSolid.fadeT = new float[n];
		float num151 = FadeM * bpm;
		float num152 = Math.Max(1E-06f, FadeTouchM * bpm);
		for (int num153 = 0; num153 < n; num153++)
		{
			float num154 = ((border != null && num153 < border.Length) ? border[num153] : float.MaxValue);
			float num155 = Clamp01(num154 / num151);
			sbContactSolid.fade[num153] = num155 * num155 * (3f - 2f * num155);
			num155 = Clamp01(num154 / num152);
			sbContactSolid.fadeT[num153] = num155 * num155 * (3f - 2f * num155);
		}
		sbContactSolid.kstiff = new float[sbContactSolid.nCube];
		for (int num156 = 0; num156 < sbContactSolid.nCube; num156++)
		{
			sbContactSolid.kstiff[num156] = 1f;
		}
		if (give != null && give.Length >= n)
		{
			float[] array17 = new float[sbContactSolid.nCube];
			int[] array18 = new int[sbContactSolid.nCube];
			for (int num157 = 0; num157 < n; num157++)
			{
				int num158 = sbContactSolid.skinCube[num157];
				if (num158 >= 0)
				{
					array17[num158] += give[num157];
					array18[num158]++;
				}
			}
			for (int num159 = 0; num159 < sbContactSolid.nCube; num159++)
			{
				if (array18[num159] > 0)
				{
					sbContactSolid.kstiff[num159] = Math.Min(2f, Math.Max(0.5f, (float)array18[num159] / Math.Max(0.001f, array17[num159])));
				}
			}
		}
		sbContactSolid.quat = new float[4 * sbContactSolid.nCube];
		for (int num160 = 0; num160 < sbContactSolid.nCube; num160++)
		{
			sbContactSolid.quat[4 * num160] = 1f;
		}
		sbContactSolid.detR = new float[sbContactSolid.nCube];
		sbContactSolid.cubeQ = new float[24 * sbContactSolid.nCube];
		double[] array19 = new double[16];
		for (int num161 = 0; num161 < n; num161++)
		{
			double[] array20 = new double[4]
			{
				pos[num161].x,
				pos[num161].y,
				pos[num161].z,
				1.0
			};
			for (int num162 = 0; num162 < 4; num162++)
			{
				for (int num163 = 0; num163 < 4; num163++)
				{
					array19[num162 * 4 + num163] += array20[num162] * array20[num163];
				}
			}
		}
		if (!Invert4(array19, sbContactSolid.normalInv))
		{
			note = "flat skin";
			return null;
		}
		sbContactSolid.x = new float[3 * num86];
		sbContactSolid.R = new float[3 * num86];
		sbContactSolid.dl = new float[3 * num86];
		sbContactSolid.vl = new float[3 * num86];
		sbContactSolid.res = new float[3 * n];
		sbContactSolid.sp = new float[3 * num60];
		sbContactSolid.prevKey = new int[num60];
		for (int num164 = 0; num164 < num60; num164++)
		{
			sbContactSolid.prevKey[num164] = -1;
		}
		sbContactSolid.prevN = new float[3 * num60];
		sbContactSolid.SS = new float[3 * num60];
		sbContactSolid.SSN = new float[3 * num60];
		sbContactSolid.sHave = new bool[num60];
		sbContactSolid.lastP = new float[3 * num60];
		sbContactSolid.need = new float[num60];
		sbContactSolid.needList = new int[num60];
		List<int>[] array21 = new List<int>[n];
		for (int num165 = 0; num165 < n; num165++)
		{
			array21[num165] = new List<int>(6);
		}
		for (int num166 = 0; num166 + 2 < tri.Length; num166 += 3)
		{
			for (int num167 = 0; num167 < 3; num167++)
			{
				int num168 = tri[num166 + num167];
				int num169 = tri[num166 + (num167 + 1) % 3];
				if (num168 != num169 && num168 < n && num169 < n)
				{
					if (!array21[num168].Contains(num169))
					{
						array21[num168].Add(num169);
					}
					if (!array21[num169].Contains(num168))
					{
						array21[num169].Add(num168);
					}
				}
			}
		}
		sbContactSolid.skinStart = new int[n + 1];
		List<int> list18 = new List<int>();
		for (int num170 = 0; num170 < n; num170++)
		{
			sbContactSolid.skinStart[num170] = list18.Count;
			list18.AddRange(array21[num170]);
		}
		sbContactSolid.skinStart[n] = list18.Count;
		sbContactSolid.skinNbr = list18.ToArray();
		sbContactSolid.ud = new float[3 * n];
		sbContactSolid.bs = new float[3 * n];
		sbContactSolid.corr = new float[3 * n];
		sbContactSolid.corrTmp = new float[3 * n];
		sbContactSolid.fineFixed = new bool[n];
		sbContactSolid.edgeLen = new float[sbContactSolid.skinNbr.Length];
		for (int num171 = 0; num171 < n; num171++)
		{
			for (int num172 = sbContactSolid.skinStart[num171]; num172 < sbContactSolid.skinStart[num171 + 1]; num172++)
			{
				sbContactSolid.edgeLen[num172] = (float)Math.Sqrt((pos[sbContactSolid.skinNbr[num172]] - pos[num171]).Sqr) / bpm;
			}
		}
		sbContactSolid.skinArea = new float[n];
		for (int num173 = 0; num173 + 2 < tri.Length; num173 += 3)
		{
			int num174 = tri[num173];
			int num175 = tri[num173 + 1];
			int num176 = tri[num173 + 2];
			if (num174 < n && num175 < n && num176 < n)
			{
				float num177 = (float)Math.Sqrt(Cross(pos[num175] - pos[num174], pos[num176] - pos[num174]).Sqr) / 6f;
				sbContactSolid.skinArea[num174] += num177;
				sbContactSolid.skinArea[num175] += num177;
				sbContactSolid.skinArea[num176] += num177;
			}
		}
		float[] array22 = new float[sbContactSolid.skinNbr.Length];
		for (int num178 = 0; num178 + 2 < tri.Length; num178 += 3)
		{
			for (int num179 = 0; num179 < 3; num179++)
			{
				int num180 = tri[num178 + num179];
				int num181 = tri[num178 + (num179 + 1) % 3];
				int num182 = tri[num178 + (num179 + 2) % 3];
				if (num180 >= n || num181 >= n || num182 >= n || num180 == num181)
				{
					continue;
				}
				SbV3 a = pos[num180] - pos[num182];
				SbV3 b2 = pos[num181] - pos[num182];
				float num183 = (float)Math.Sqrt(Cross(a, b2).Sqr);
				if (num183 < 1E-20f)
				{
					continue;
				}
				float num184 = 0.5f * Math.Max(-5f, Math.Min(5f, (a.x * b2.x + a.y * b2.y + a.z * b2.z) / num183));
				for (int num185 = sbContactSolid.skinStart[num180]; num185 < sbContactSolid.skinStart[num180 + 1]; num185++)
				{
					if (sbContactSolid.skinNbr[num185] == num181)
					{
						array22[num185] += num184;
						break;
					}
				}
				for (int num186 = sbContactSolid.skinStart[num181]; num186 < sbContactSolid.skinStart[num181 + 1]; num186++)
				{
					if (sbContactSolid.skinNbr[num186] == num180)
					{
						array22[num186] += num184;
						break;
					}
				}
			}
		}
		sbContactSolid.plW = new double[array22.Length];
		for (int num187 = 0; num187 < array22.Length; num187++)
		{
			sbContactSolid.plW[num187] = array22[num187];
		}
		sbContactSolid.bestC = new int[num60];
		sbContactSolid.bestGap = new float[num60];
		sbContactSolid.bestN = new float[3 * num60];
		sbContactSolid.BuildMs = (float)((double)(Stopwatch.GetTimestamp() - timestamp) * 1000.0 / (double)Stopwatch.Frequency);
		sbContactSolid.dumpPos = pos;
		sbContactSolid.dumpTri = tri;
		sbContactSolid.dumpBorder = border;
		sbContactSolid.dumpBpm = bpm;
		sbContactSolid.chestC = sbV;
		sbContactSolid.chestN = b;
		return sbContactSolid;
	}

	internal void Reset()
	{
		Array.Clear(dl, 0, dl.Length);
		Array.Clear(vl, 0, vl.Length);
		for (int i = 0; i < nSamp; i++)
		{
			prevKey[i] = -1;
		}
		warm = 0;
		lastCount = 0;
		if (shown != null)
		{
			Array.Clear(shown, 0, shown.Length);
		}
		if (fineFixed != null)
		{
			Array.Clear(fineFixed, 0, fineFixed.Length);
		}
		vrTarget = 0.0;
		if (vrNear != null)
		{
			for (int j = 0; j < vrNear.Length; j++)
			{
				vrNear[j] = -1;
			}
		}
		if (vmH != null)
		{
			Array.Clear(vmH, 0, vmH.Length);
		}
		if (vrMask != null)
		{
			Array.Clear(vrMask, 0, vrMask.Length);
		}
		if (NipOut != null)
		{
			Array.Clear(NipOut, 0, NipOut.Length);
		}
		if (LiftOut != null)
		{
			Array.Clear(LiftOut, 0, LiftOut.Length);
		}
		liftNow = false;
		if (gripAge != null)
		{
			for (int k = 0; k < gripAge.Length; k++)
			{
				gripAge[k] = 1E+09f;
			}
			Array.Clear(gripHas, 0, gripHas.Length);
		}
		wrHave = false;
		wrNeed = 0.0;
		wrLam = 0.0;
		if (wrShown != null)
		{
			Array.Clear(wrShown, 0, wrShown.Length);
			Array.Clear(wrAct, 0, wrAct.Length);
		}
		rlHave = false;
		plNeed = 0.0;
		if (plE != null)
		{
			Array.Clear(plE, 0, plE.Length);
			Array.Clear(plEV, 0, plEV.Length);
		}
		if (plY != null)
		{
			Array.Clear(plY, 0, plY.Length);
		}
		Array.Clear(bxI, 0, 12);
		Array.Clear(bxPs, 0, 12);
		hyCount = 2147483646;
		hyDt = 0f;
		if (wrSmO != null)
		{
			Array.Clear(wrSmO, 0, wrSmO.Length);
		}
		if (wrStickAge != null)
		{
			for (int l = 0; l < wrStickAge.Length; l++)
			{
				wrStickAge[l] = 1E+09f;
			}
		}
	}

	private SbV3[] SkinNormals(SbV3[] S, bool[] have, SbV3[] given, int passes)
	{
		int num = nSkin;
		int[] array = dumpTri;
		if (array == null)
		{
			return given;
		}
		if (ownN == null || ownN.Length != num)
		{
			ownN = new SbV3[num];
			ownT = new SbV3[num];
		}
		for (int i = 0; i < num; i++)
		{
			ownN[i] = default(SbV3);
		}
		for (int j = 0; j + 2 < array.Length; j += 3)
		{
			int num2 = array[j];
			int num3 = array[j + 1];
			int num4 = array[j + 2];
			if (num2 < num && num3 < num && num4 < num && have[num2] && have[num3] && have[num4])
			{
				SbV3 sbV = Cross(S[num3] - S[num2], S[num4] - S[num2]);
				ownN[num2] += sbV;
				ownN[num3] += sbV;
				ownN[num4] += sbV;
			}
		}
		for (int k = 0; k < passes; k++)
		{
			for (int l = 0; l < num; l++)
			{
				SbV3 sbV2 = ownN[l];
				for (int m = skinStart[l]; m < skinStart[l + 1]; m++)
				{
					sbV2 += ownN[skinNbr[m]];
				}
				ownT[l] = sbV2;
			}
			SbV3[] array2 = ownN;
			ownN = ownT;
			ownT = array2;
		}
		for (int n = 0; n < num; n++)
		{
			float num5 = (float)Math.Sqrt(ownN[n].Sqr);
			ownN[n] = ((num5 > 1E-12f && have[n]) ? (ownN[n] * (outSign / num5)) : ((n < given.Length) ? given[n] : new SbV3(0f, 1f, 0f)));
		}
		return ownN;
	}

	private static double TimeMs(long t0)
	{
		return (double)(Stopwatch.GetTimestamp() - t0) * 1000.0 / (double)Stopwatch.Frequency;
	}

	private float TimeK(float tau)
	{
		if (!(tau > 0f))
		{
			return 1f;
		}
		return 1f - (float)Math.Exp((0f - stepDt) / tau);
	}

	internal bool Step(SbV3[] S, SbV3[] SN, bool[] have, float[] col, int[] key, int colCount, float dt, float units, SbV3[] disp)
	{
		int num = nSkin;
		int num2 = nNode;
		int num3 = follow.Length / Math.Max(1, num2);
		units1 = units;
		curColCount = colCount;
		if (dt > 1E-05f)
		{
			stepDt = dt;
		}
		if (Wrap && WrapHybrid && (CoupleWrapDepth || CoupleBox) && !hyIn)
		{
			return StepWrap(S, SN, have, col, colCount, units, disp);
		}
		if (Wrap && WrapHybrid && !hyIn)
		{
			hyDt += dt;
			bool flag = hyM1;
			if (hyLat == null || hyLat.Length != num || hyCount >= 2147483646 || ++hyCount >= Math.Max(1, WrapLatticeEvery))
			{
				long timestamp = Stopwatch.GetTimestamp();
				hyIn = true;
				try
				{
					flag = Step(S, SN, have, col, key, colCount, hyDt, units, disp);
				}
				finally
				{
					hyIn = false;
				}
				if (hyLat == null || hyLat.Length != num)
				{
					hyLat = new SbV3[num];
					hyPressed = new bool[num];
				}
				for (int i = 0; i < num; i++)
				{
					hyLat[i] = CoupleOfLattice(disp, i);
				}
				Array.Copy(Pressed, hyPressed, num);
				hyCount = 0;
				hyDt = 0f;
				hyM1 = flag;
				StatLat += 0.05 * (TimeMs(timestamp) - StatLat);
			}
			stepDt = ((dt > 1E-05f) ? dt : stepDt);
			long timestamp2 = Stopwatch.GetTimestamp();
			bool flag2 = StepWrap(S, SN, have, col, colCount, units, disp);
			StatWrap += 0.05 * (TimeMs(timestamp2) - StatWrap);
			if (CoupleHoverK > 0f)
			{
				HoverRings(num);
			}
			return flag || flag2;
		}
		if (Wrap && !hyIn)
		{
			return StepWrap(S, SN, have, col, colCount, units, disp);
		}
		if (OwnNormals)
		{
			SN = SkinNormals(S, have, SN, OwnNormalPasses);
		}
		if (Pressed == null || Pressed.Length != num)
		{
			Pressed = new bool[num];
		}
		else
		{
			Array.Clear(Pressed, 0, num);
		}
		if (Unresolved == null || Unresolved.Length != 3 * num)
		{
			Unresolved = new float[3 * num];
		}
		else
		{
			Array.Clear(Unresolved, 0, 3 * num);
		}
		if (DumpDir != null && DumpName != null)
		{
			Dump(S, SN, col, colCount, dt, units);
		}
		if (warm < WarmFrames && colCount > 0)
		{
			float num4 = 0f;
			float num5 = 0f;
			float num6 = 0f;
			int num7 = 0;
			for (int j = 0; j < num; j++)
			{
				if (have[j])
				{
					num4 += S[j].x;
					num5 += S[j].y;
					num6 += S[j].z;
					num7++;
				}
			}
			if (num7 > 0)
			{
				num4 /= (float)num7;
				num5 /= (float)num7;
				num6 /= (float)num7;
				float num8 = WarmM * units * (1f - (float)warm / (float)WarmFrames);
				if (warmCol.Length < 14 * colCount)
				{
					warmCol = new float[14 * colCount];
				}
				Array.Copy(col, warmCol, 14 * colCount);
				for (int k = 0; k < colCount; k++)
				{
					int num9 = 14 * k;
					int num10 = ((col[num9] == 0f) ? 2 : 4);
					float num11 = 0f;
					float num12 = 0f;
					float num13 = 0f;
					for (int l = 0; l < num10; l++)
					{
						num11 += col[num9 + 1 + 3 * l];
						num12 += col[num9 + 2 + 3 * l];
						num13 += col[num9 + 3 + 3 * l];
					}
					num11 = num11 / (float)num10 - num4;
					num12 = num12 / (float)num10 - num5;
					num13 = num13 / (float)num10 - num6;
					float num14 = (float)Math.Sqrt(num11 * num11 + num12 * num12 + num13 * num13);
					if (!(num14 < 1E-09f))
					{
						float num15 = num8 / num14;
						for (int m = 0; m < 4; m++)
						{
							warmCol[num9 + 1 + 3 * m] += num11 * num15;
							warmCol[num9 + 2 + 3 * m] += num12 * num15;
							warmCol[num9 + 3 + 3 * m] += num13 * num15;
						}
					}
				}
				col = warmCol;
			}
			warm++;
		}
		for (int n = 0; n < nSamp; n++)
		{
			int num16 = 3 * n;
			if (n < num)
			{
				SS[num16] = S[n].x;
				SS[num16 + 1] = S[n].y;
				SS[num16 + 2] = S[n].z;
				SSN[num16] = SN[n].x;
				SSN[num16 + 1] = SN[n].y;
				SSN[num16 + 2] = SN[n].z;
				sHave[n] = have[n];
				continue;
			}
			int num17 = sampV[num16];
			int num18 = sampV[num16 + 1];
			int num19 = sampV[num16 + 2];
			float num20 = sampW[num16];
			float num21 = sampW[num16 + 1];
			float num22 = sampW[num16 + 2];
			sHave[n] = have[num17] && have[num18] && have[num19];
			if (sHave[n])
			{
				SS[num16] = num20 * S[num17].x + num21 * S[num18].x + num22 * S[num19].x;
				SS[num16 + 1] = num20 * S[num17].y + num21 * S[num18].y + num22 * S[num19].y;
				SS[num16 + 2] = num20 * S[num17].z + num21 * S[num18].z + num22 * S[num19].z;
				float num23 = num20 * SN[num17].x + num21 * SN[num18].x + num22 * SN[num19].x;
				float num24 = num20 * SN[num17].y + num21 * SN[num18].y + num22 * SN[num19].y;
				float num25 = num20 * SN[num17].z + num21 * SN[num18].z + num22 * SN[num19].z;
				float num26 = (float)Math.Sqrt(num23 * num23 + num24 * num24 + num25 * num25);
				if (num26 > 1E-12f)
				{
					num23 /= num26;
					num24 /= num26;
					num25 /= num26;
				}
				SSN[num16] = num23;
				SSN[num16 + 1] = num24;
				SSN[num16 + 2] = num25;
			}
		}
		if (Diag)
		{
			Restart(diagSw);
		}
		cColRows = col;
		if (lastOf.Length < colCount)
		{
			lastOf = new int[colCount];
		}
		for (int num27 = 0; num27 < colCount; num27++)
		{
			lastOf[num27] = -1;
			for (int num28 = 0; num28 < lastCount; num28++)
			{
				if (lastKey[num28] == key[num27])
				{
					lastOf[num27] = num28;
					break;
				}
			}
		}
		double[] array = new double[12];
		for (int num29 = 0; num29 < num; num29++)
		{
			if (have[num29])
			{
				double num30 = B[3 * num29];
				double num31 = B[3 * num29 + 1];
				double num32 = B[3 * num29 + 2];
				array[0] += (double)S[num29].x * num30;
				array[1] += (double)S[num29].x * num31;
				array[2] += (double)S[num29].x * num32;
				array[3] += S[num29].x;
				array[4] += (double)S[num29].y * num30;
				array[5] += (double)S[num29].y * num31;
				array[6] += (double)S[num29].y * num32;
				array[7] += S[num29].y;
				array[8] += (double)S[num29].z * num30;
				array[9] += (double)S[num29].z * num31;
				array[10] += (double)S[num29].z * num32;
				array[11] += S[num29].z;
			}
		}
		float[] array2 = lastM;
		for (int num33 = 0; num33 < 3; num33++)
		{
			for (int num34 = 0; num34 < 4; num34++)
			{
				double num35 = 0.0;
				for (int num36 = 0; num36 < 4; num36++)
				{
					num35 += array[num33 * 4 + num36] * normalInv[num36 * 4 + num34];
				}
				array2[num33 * 4 + num34] = (float)num35;
			}
		}
		outK = ((Return > 0f && dt > 1E-05f) ? (1f - (float)Math.Exp((0f - dt) / (Return * ReturnK))) : OutputK);
		Fitted = true;
		float[] array3 = new float[9];
		for (int num37 = 0; num37 < 3; num37++)
		{
			for (int num38 = 0; num38 < 3; num38++)
			{
				array3[num37 * 3 + num38] = array2[num37 * 4 + num38];
			}
		}
		float[] array4 = new float[9];
		ExtractRotation(array3, qFit, 0, 6, array4);
		for (int num39 = 0; num39 < num; num39++)
		{
			float num40 = B[3 * num39];
			float num41 = B[3 * num39 + 1];
			float num42 = B[3 * num39 + 2];
			float num43 = array2[0] * num40 + array2[1] * num41 + array2[2] * num42 + array2[3];
			float num44 = array2[4] * num40 + array2[5] * num41 + array2[6] * num42 + array2[7];
			float num45 = array2[8] * num40 + array2[9] * num41 + array2[10] * num42 + array2[11];
			if (have[num39])
			{
				res[3 * num39] = S[num39].x - num43;
				res[3 * num39 + 1] = S[num39].y - num44;
				res[3 * num39 + 2] = S[num39].z - num45;
			}
			else
			{
				res[3 * num39] = (res[3 * num39 + 1] = (res[3 * num39 + 2] = 0f));
			}
		}
		float num46 = ((dt > 1E-05f) ? dt : 0f);
		for (int num47 = 0; num47 < num2; num47++)
		{
			float num48 = X0[3 * num47];
			float num49 = X0[3 * num47 + 1];
			float num50 = X0[3 * num47 + 2];
			float num51 = array2[0] * num48 + array2[1] * num49 + array2[2] * num50 + array2[3];
			float num52 = array2[4] * num48 + array2[5] * num49 + array2[6] * num50 + array2[7];
			float num53 = array2[8] * num48 + array2[9] * num49 + array2[10] * num50 + array2[11];
			for (int num54 = 0; num54 < num3; num54++)
			{
				int num55 = follow[num3 * num47 + num54];
				float num56 = followW[num3 * num47 + num54];
				num51 += res[3 * num55] * num56;
				num52 += res[3 * num55 + 1] * num56;
				num53 += res[3 * num55 + 2] * num56;
			}
			R[3 * num47] = num51;
			R[3 * num47 + 1] = num52;
			R[3 * num47 + 2] = num53;
			if (LatticeHandoff > 0f && rlPrev != null)
			{
				float num57 = num51 - array2[3];
				float num58 = num52 - array2[7];
				float num59 = num53 - array2[11];
				float num60 = array4[0] * num57 + array4[3] * num58 + array4[6] * num59;
				float num61 = array4[1] * num57 + array4[4] * num58 + array4[7] * num59;
				float num62 = array4[2] * num57 + array4[5] * num58 + array4[8] * num59;
				if (rlHave)
				{
					float num63 = num60 - rlPrev[3 * num47];
					float num64 = num61 - rlPrev[3 * num47 + 1];
					float num65 = num62 - rlPrev[3 * num47 + 2];
					float num66 = dl[3 * num47] * dl[3 * num47] + dl[3 * num47 + 1] * dl[3 * num47 + 1] + dl[3 * num47 + 2] * dl[3 * num47 + 2];
					if (num66 > 1E-14f)
					{
						float num67 = (float)Math.Sqrt(num66);
						float num68 = (num63 * dl[3 * num47] + num64 * dl[3 * num47 + 1] + num65 * dl[3 * num47 + 2]) / num67;
						if (num68 > 0f)
						{
							float num69 = Math.Min(num68 * LatticeHandoff, num67) / num67;
							dl[3 * num47] -= dl[3 * num47] * num69;
							dl[3 * num47 + 1] -= dl[3 * num47 + 1] * num69;
							dl[3 * num47 + 2] -= dl[3 * num47 + 2] * num69;
						}
					}
				}
				rlPrev[3 * num47] = num60;
				rlPrev[3 * num47 + 1] = num61;
				rlPrev[3 * num47 + 2] = num62;
			}
			float num70 = dl[3 * num47] + vl[3 * num47] * num46;
			float num71 = dl[3 * num47 + 1] + vl[3 * num47 + 1] * num46;
			float num72 = dl[3 * num47 + 2] + vl[3 * num47 + 2] * num46;
			x[3 * num47] = num51 + array4[0] * num70 + array4[1] * num71 + array4[2] * num72;
			x[3 * num47 + 1] = num52 + array4[3] * num70 + array4[4] * num71 + array4[5] * num72;
			x[3 * num47 + 2] = num53 + array4[6] * num70 + array4[7] * num71 + array4[8] * num72;
		}
		if (LatticeHandoff > 0f)
		{
			if (rlPrev == null || rlPrev.Length != 3 * num2)
			{
				rlPrev = new float[3 * num2];
				rlHave = false;
			}
			else
			{
				rlHave = true;
			}
		}
		float num73 = array2[0] * chestC.x + array2[1] * chestC.y + array2[2] * chestC.z + array2[3];
		float num74 = array2[4] * chestC.x + array2[5] * chestC.y + array2[6] * chestC.z + array2[7];
		float num75 = array2[8] * chestC.x + array2[9] * chestC.y + array2[10] * chestC.z + array2[11];
		float num76 = array3[4] * array3[8] - array3[5] * array3[7];
		float num77 = array3[5] * array3[6] - array3[3] * array3[8];
		float num78 = array3[3] * array3[7] - array3[4] * array3[6];
		float num79 = array3[2] * array3[7] - array3[1] * array3[8];
		float num80 = array3[0] * array3[8] - array3[2] * array3[6];
		float num81 = array3[1] * array3[6] - array3[0] * array3[7];
		float num82 = array3[1] * array3[5] - array3[2] * array3[4];
		float num83 = array3[2] * array3[3] - array3[0] * array3[5];
		float num84 = array3[0] * array3[4] - array3[1] * array3[3];
		float num85 = num76 * chestN.x + num77 * chestN.y + num78 * chestN.z;
		float num86 = num79 * chestN.x + num80 * chestN.y + num81 * chestN.z;
		float num87 = num82 * chestN.x + num83 * chestN.y + num84 * chestN.z;
		if (array3[0] * num76 + array3[1] * num77 + array3[2] * num78 < 0f)
		{
			num85 = 0f - num85;
			num86 = 0f - num86;
			num87 = 0f - num87;
		}
		float num88 = (float)Math.Sqrt(num85 * num85 + num86 * num86 + num87 * num87);
		if (num88 > 1E-12f)
		{
			num85 /= num88;
			num86 /= num88;
			num87 /= num88;
		}
		float g = 1f / (4f * h);
		for (int num89 = 0; num89 < nCube; num89++)
		{
			detR[num89] = DetF(R, num89, g);
			int num90 = 8 * num89;
			float num91 = 0f;
			float num92 = 0f;
			float num93 = 0f;
			for (int num94 = 0; num94 < 8; num94++)
			{
				int num95 = cube8[num90 + num94];
				num91 += R[3 * num95];
				num92 += R[3 * num95 + 1];
				num93 += R[3 * num95 + 2];
			}
			num91 *= 0.125f;
			num92 *= 0.125f;
			num93 *= 0.125f;
			for (int num96 = 0; num96 < 8; num96++)
			{
				int num97 = cube8[num90 + num96];
				int num98 = 24 * num89 + 3 * num96;
				cubeQ[num98] = R[3 * num97] - num91;
				cubeQ[num98 + 1] = R[3 * num97 + 1] - num92;
				cubeQ[num98 + 2] = R[3 * num97 + 2] - num93;
			}
		}
		Lap(0);
		float num99 = SoftM * units;
		float num100 = num99 + ReachM * units;
		float num101 = SkinM * units;
		float num102 = SideM * units;
		float num103 = (AlongNormal ? 0f : (MemoryM * units));
		nPair = 0;
		nNeed = 0;
		float num104 = num100 + num103 + 0.012f * units;
		if (LineRule)
		{
			NeedLines(col, colCount, num101, units);
		}
		else
		{
			if (nearC.Length < colCount * num)
			{
				nearC = new bool[colCount * num];
			}
			else
			{
				Array.Clear(nearC, 0, colCount * num);
			}
			if (colBox.Length < 6 * colCount)
			{
				colBox = new float[6 * colCount];
			}
			for (int num105 = 0; num105 < colCount; num105++)
			{
				int num106 = 14 * num105;
				int num107 = ((col[num106] == 0f) ? 2 : 4);
				float num108 = col[num106 + 13] + Math.Max(num104, num100 + num103);
				float num109 = float.MaxValue;
				float num110 = float.MaxValue;
				float num111 = float.MaxValue;
				float num112 = float.MinValue;
				float num113 = float.MinValue;
				float num114 = float.MinValue;
				for (int num115 = 0; num115 < num107; num115++)
				{
					float num116 = col[num106 + 1 + 3 * num115];
					float num117 = col[num106 + 2 + 3 * num115];
					float num118 = col[num106 + 3 + 3 * num115];
					if (num116 < num109)
					{
						num109 = num116;
					}
					if (num116 > num112)
					{
						num112 = num116;
					}
					if (num117 < num110)
					{
						num110 = num117;
					}
					if (num117 > num113)
					{
						num113 = num117;
					}
					if (num118 < num111)
					{
						num111 = num118;
					}
					if (num118 > num114)
					{
						num114 = num118;
					}
				}
				colBox[6 * num105] = num109 - num108;
				colBox[6 * num105 + 1] = num110 - num108;
				colBox[6 * num105 + 2] = num111 - num108;
				colBox[6 * num105 + 3] = num112 + num108;
				colBox[6 * num105 + 4] = num113 + num108;
				colBox[6 * num105 + 5] = num114 + num108;
			}
			float num119 = float.MaxValue;
			float num120 = float.MaxValue;
			float num121 = float.MaxValue;
			float num122 = float.MinValue;
			float num123 = float.MinValue;
			float num124 = float.MinValue;
			for (int num125 = 0; num125 < num; num125++)
			{
				if (sHave[num125])
				{
					float num126 = SS[3 * num125];
					float num127 = SS[3 * num125 + 1];
					float num128 = SS[3 * num125 + 2];
					if (num126 < num119)
					{
						num119 = num126;
					}
					if (num126 > num122)
					{
						num122 = num126;
					}
					if (num127 < num120)
					{
						num120 = num127;
					}
					if (num127 > num123)
					{
						num123 = num127;
					}
					if (num128 < num121)
					{
						num121 = num128;
					}
					if (num128 > num124)
					{
						num124 = num128;
					}
				}
			}
			float num129 = DepthM * units + MaxM * units * 0.1f;
			nAct = 0;
			if (act.Length < colCount)
			{
				act = new int[colCount];
			}
			for (int num130 = 0; num130 < colCount; num130++)
			{
				int num131 = 6 * num130;
				if (!(colBox[num131 + 3] < num119 - num129) && !(colBox[num131] > num122 + num129) && !(colBox[num131 + 4] < num120 - num129) && !(colBox[num131 + 1] > num123 + num129) && !(colBox[num131 + 5] < num121 - num129) && !(colBox[num131 + 2] > num124 + num129))
				{
					act[nAct++] = num130;
				}
			}
			for (int num132 = 0; num132 < nSamp; num132++)
			{
				if (!sHave[num132] || skinCube[num132] < 0)
				{
					continue;
				}
				int num133 = 3 * num132;
				int num134 = sampV[num133];
				int num135 = sampV[num133 + 1];
				int num136 = sampV[num133 + 2];
				bool flag3 = num132 < num;
				if (!flag3)
				{
					for (int num137 = 0; num137 < nAct; num137++)
					{
						if (flag3)
						{
							break;
						}
						int num138 = act[num137];
						flag3 = nearC[num138 * num + num134] || nearC[num138 * num + num135] || nearC[num138 * num + num136];
					}
				}
				if (!flag3)
				{
					continue;
				}
				SkinPlace(num132, sp);
				float num139 = sp[num133];
				float num140 = sp[num133 + 1];
				float num141 = sp[num133 + 2];
				for (int num142 = 0; num142 < nAct; num142++)
				{
					int num143 = act[num142];
					if (num132 >= num && !nearC[num143 * num + num134] && !nearC[num143 * num + num135] && !nearC[num143 * num + num136])
					{
						continue;
					}
					int num144 = 6 * num143;
					if (!(num139 < colBox[num144]) && !(num139 > colBox[num144 + 3]) && !(num140 < colBox[num144 + 1]) && !(num140 > colBox[num144 + 4]) && !(num141 < colBox[num144 + 2]) && !(num141 > colBox[num144 + 5]))
					{
						Closest(col, num143, num139, num140, num141, out var qx, out var qy, out var qz);
						float num145 = num139 - qx;
						float num146 = num140 - qy;
						float num147 = num141 - qz;
						float num148 = (float)Math.Sqrt(num145 * num145 + num146 * num146 + num147 * num147) - col[14 * num143 + 13];
						if (num132 < num && num148 < num104)
						{
							nearC[num143 * num + num132] = true;
						}
						if (num148 < num100 || (prevKey[num132] == key[num143] && num148 < num100 + num103))
						{
							AddPair(num132, num143);
						}
					}
				}
			}
			if (!AlongNormal)
			{
				for (int num149 = 0; num149 < nPair; num149++)
				{
					pairL[num149] = LastSide(pairS[num149], pairC[num149], num149);
				}
			}
		}
		Lap(5);
		if (nPair == 0 && !moving)
		{
			bool result = false;
			for (int num150 = 0; num150 < nSamp; num150++)
			{
				prevKey[num150] = -1;
			}
			for (int num151 = 0; num151 < num; num151++)
			{
				disp[num151] = Show(num151, 0f, 0f, 0f, SN);
				if (disp[num151].Sqr > 1E-12f)
				{
					result = true;
				}
			}
			KeepLast(S, disp, col, key, colCount);
			MaxDispMm = 0f;
			return result;
		}
		if (Diag)
		{
			if (Why == null || Why.Length != num)
			{
				Why = new byte[num];
			}
			else
			{
				Array.Clear(Why, 0, num);
			}
		}
		float clear = num101;
		if (latPair.Length < nPair)
		{
			latPair = new int[nPair];
			pairCold = new bool[nPair];
		}
		nLatPair = 0;
		for (int num152 = 0; num152 < nPair; num152++)
		{
			if (LatticeAllSamples || pairS[num152] < num)
			{
				latPair[nLatPair++] = num152;
			}
		}
		SbContactPar sbContactPar = (ParCubes ? SbContactPar.Take() : null);
		parG = g;
		try
		{
			for (int num153 = 0; num153 < Iterations; num153++)
			{
				curIt = num153;
				CubePass(sbContactPar, shape: true);
				for (int num154 = 1; num154 < CubeVolumePasses; num154++)
				{
					CubePass(sbContactPar, shape: false);
				}
				Lap(1);
				if (CoarseK > 0f)
				{
					Clusters();
				}
				Lap(1);
				if (SmoothK > 0f || RestK > 0f)
				{
					for (int num155 = 0; num155 < 3 * num2; num155++)
					{
						dtmp[num155] = x[num155] - R[num155];
					}
					for (int num156 = 0; num156 < num2; num156++)
					{
						int num157 = nbrStart[num156];
						int num158 = nbrStart[num156 + 1];
						float num159 = 0f;
						float num160 = 0f;
						float num161 = 0f;
						for (int num162 = num157; num162 < num158; num162++)
						{
							int num163 = 3 * nbr[num162];
							num159 += dtmp[num163];
							num160 += dtmp[num163 + 1];
							num161 += dtmp[num163 + 2];
						}
						float num164 = ((num158 > num157) ? (1f / (float)(num158 - num157)) : 0f);
						float num165 = ((num158 > num157) ? SmoothK : 0f);
						x[3 * num156] += num165 * (num159 * num164 - dtmp[3 * num156]) - RestK * dtmp[3 * num156];
						x[3 * num156 + 1] += num165 * (num160 * num164 - dtmp[3 * num156 + 1]) - RestK * dtmp[3 * num156 + 1];
						x[3 * num156 + 2] += num165 * (num161 * num164 - dtmp[3 * num156 + 2]) - RestK * dtmp[3 * num156 + 2];
					}
				}
				if (RestMeanK > 0f || CoupleNoDrift)
				{
					double num166 = 0.0;
					double num167 = 0.0;
					double num168 = 0.0;
					int num169 = 0;
					for (int num170 = 0; num170 < num2; num170++)
					{
						if (!baseNode[num170])
						{
							num166 += (double)(x[3 * num170] - R[3 * num170]);
							num167 += (double)(x[3 * num170 + 1] - R[3 * num170 + 1]);
							num168 += (double)(x[3 * num170 + 2] - R[3 * num170 + 2]);
							num169++;
						}
					}
					if (num169 > 0)
					{
						latMean = new SbV3((float)(num166 / (double)num169), (float)(num167 / (double)num169), (float)(num168 / (double)num169));
					}
					if (num169 > 0 && RestMeanK > 0f)
					{
						float num171 = (float)((double)RestMeanK * num166 / (double)num169);
						float num172 = (float)((double)RestMeanK * num167 / (double)num169);
						float num173 = (float)((double)RestMeanK * num168 / (double)num169);
						for (int num174 = 0; num174 < num2; num174++)
						{
							if (!baseNode[num174])
							{
								x[3 * num174] -= num171;
								x[3 * num174 + 1] -= num172;
								x[3 * num174 + 2] -= num173;
							}
						}
					}
				}
				Lap(2);
				if (LineRule)
				{
					for (int num175 = 0; num175 < nNeed; num175++)
					{
						TouchLine(needList[num175], num99);
					}
				}
				else
				{
					bool flag4 = num153 == 0 || num153 == HotRefresh;
					for (int num176 = 0; num176 < nLatPair; num176++)
					{
						int num177 = latPair[num176];
						if (flag4 || !pairCold[num177])
						{
							pairCold[num177] = Touch(num177, col, key, num99, num101);
						}
					}
				}
				for (int num178 = 0; num178 < CubeVolumeAfter; num178++)
				{
					CubePass(sbContactPar, shape: false);
				}
				Lap(3);
				for (int num179 = 0; num179 < num2; num179++)
				{
					if (baseNode[num179] && BaseK > 0f)
					{
						x[3 * num179] += BaseK * (R[3 * num179] - x[3 * num179]);
						x[3 * num179 + 1] += BaseK * (R[3 * num179 + 1] - x[3 * num179 + 1]);
						x[3 * num179 + 2] += BaseK * (R[3 * num179 + 2] - x[3 * num179 + 2]);
					}
					if (!ChestWall)
					{
						continue;
					}
					float num180 = x[3 * num179] - R[3 * num179];
					float num181 = x[3 * num179 + 1] - R[3 * num179 + 1];
					float num182 = x[3 * num179 + 2] - R[3 * num179 + 2];
					if (baseNode[num179])
					{
						float num183 = num180 * num85 + num181 * num86 + num182 * num87;
						x[3 * num179] -= num183 * num85;
						x[3 * num179 + 1] -= num183 * num86;
						x[3 * num179 + 2] -= num183 * num87;
						continue;
					}
					float num184 = (x[3 * num179] - num73) * num85 + (x[3 * num179 + 1] - num74) * num86 + (x[3 * num179 + 2] - num75) * num87;
					if (num184 < 0f)
					{
						float val = (R[3 * num179] - num73) * num85 + (R[3 * num179 + 1] - num74) * num86 + (R[3 * num179 + 2] - num75) * num87;
						float num185 = Math.Min(0f, val);
						if (num184 < num185)
						{
							float num186 = num185 - num184;
							x[3 * num179] += num186 * num85;
							x[3 * num179 + 1] += num186 * num86;
							x[3 * num179 + 2] += num186 * num87;
						}
					}
				}
			}
		}
		finally
		{
			SbContactPar.Give(sbContactPar);
		}
		int num187 = nPair;
		if (LineRule || AlongNormal)
		{
			nPair = 0;
		}
		for (int num188 = 0; num188 < nPair; num188++)
		{
			int num189 = pairS[num188];
			bestC[num189] = -1;
			bestGap[num189] = float.MaxValue;
		}
		for (int num190 = 0; num190 < nPair; num190++)
		{
			int num191 = pairS[num190];
			int num192 = pairC[num190];
			SkinPlace(num191, sp);
			if (SideOf(num190, col, key, sp[3 * num191], sp[3 * num191 + 1], sp[3 * num191 + 2], out var nx, out var ny, out var nz, out var dist))
			{
				float num193 = dist - col[14 * num192 + 13] - num101;
				if (num193 < num99 + num102 && num193 < bestGap[num191])
				{
					bestGap[num191] = num193;
					bestC[num191] = num192;
					bestN[3 * num191] = nx;
					bestN[3 * num191 + 1] = ny;
					bestN[3 * num191 + 2] = nz;
				}
			}
		}
		for (int num194 = 0; num194 < nSamp; num194++)
		{
			prevKey[num194] = -1;
		}
		for (int num195 = 0; num195 < nPair; num195++)
		{
			int num196 = pairS[num195];
			int num197 = bestC[num196];
			if (num197 >= 0 && prevKey[num196] < 0)
			{
				prevKey[num196] = key[num197];
				prevN[3 * num196] = bestN[3 * num196];
				prevN[3 * num196 + 1] = bestN[3 * num196 + 1];
				prevN[3 * num196 + 2] = bestN[3 * num196 + 2];
				if (bestGap[num196] < num99 && num196 < num)
				{
				}
			}
		}
		nPair = num187;
		float num198 = ((num46 > 0f) ? (Damping / num46) : 0f);
		float num199 = 0f;
		for (int num200 = 0; num200 < num2; num200++)
		{
			float num201 = x[3 * num200] - R[3 * num200];
			float num202 = x[3 * num200 + 1] - R[3 * num200 + 1];
			float num203 = x[3 * num200 + 2] - R[3 * num200 + 2];
			float num204 = array4[0] * num201 + array4[3] * num202 + array4[6] * num203;
			float num205 = array4[1] * num201 + array4[4] * num202 + array4[7] * num203;
			float num206 = array4[2] * num201 + array4[5] * num202 + array4[8] * num203;
			vl[3 * num200] = (num204 - dl[3 * num200]) * num198;
			vl[3 * num200 + 1] = (num205 - dl[3 * num200 + 1]) * num198;
			vl[3 * num200 + 2] = (num206 - dl[3 * num200 + 2]) * num198;
			dl[3 * num200] = num204;
			dl[3 * num200 + 1] = num205;
			dl[3 * num200 + 2] = num206;
		}
		bool result2 = false;
		float num207 = 1E-05f * units;
		moving = false;
		for (int num208 = 0; num208 < 3 * num2; num208++)
		{
			if (moving)
			{
				break;
			}
			if (Math.Abs(dl[num208]) > num207 || Math.Abs(vl[num208]) > num207 * 10f)
			{
				moving = true;
			}
		}
		float[] array5 = x;
		bool flag5 = LatticeReadSmooth > 0;
		if (flag5)
		{
			if (lrA == null || lrA.Length != 3 * num2)
			{
				lrA = new float[3 * num2];
				lrB = new float[3 * num2];
			}
			for (int num209 = 0; num209 < 3 * num2; num209++)
			{
				lrA[num209] = x[num209] - R[num209];
			}
			for (int num210 = 0; num210 < LatticeReadSmooth; num210++)
			{
				for (int num211 = 0; num211 < num2; num211++)
				{
					int num212 = nbrStart[num211];
					int num213 = nbrStart[num211 + 1];
					int num214 = 3 * num211;
					if (num213 == num212)
					{
						lrB[num214] = lrA[num214];
						lrB[num214 + 1] = lrA[num214 + 1];
						lrB[num214 + 2] = lrA[num214 + 2];
						continue;
					}
					float num215 = 0f;
					float num216 = 0f;
					float num217 = 0f;
					for (int num218 = num212; num218 < num213; num218++)
					{
						int num219 = 3 * nbr[num218];
						num215 += lrA[num219];
						num216 += lrA[num219 + 1];
						num217 += lrA[num219 + 2];
					}
					float num220 = 1f / (float)(num213 - num212);
					float latticeReadK = LatticeReadK;
					lrB[num214] = lrA[num214] + latticeReadK * (num215 * num220 - lrA[num214]);
					lrB[num214 + 1] = lrA[num214 + 1] + latticeReadK * (num216 * num220 - lrA[num214 + 1]);
					lrB[num214 + 2] = lrA[num214 + 2] + latticeReadK * (num217 * num220 - lrA[num214 + 2]);
				}
				float[] array6 = lrA;
				lrA = lrB;
				lrB = array6;
			}
			array5 = lrA;
		}
		for (int num221 = 0; num221 < num; num221++)
		{
			int num222 = skinCube[num221];
			float num223 = 0f;
			float num224 = 0f;
			float num225 = 0f;
			if (num222 >= 0 && SplineRead && rdStart != null && rdStart[num221 + 1] > rdStart[num221])
			{
				for (int num226 = rdStart[num221]; num226 < rdStart[num221 + 1]; num226++)
				{
					int num227 = rdNode[num226];
					float num228 = rdW[num226];
					if (flag5)
					{
						num223 += array5[3 * num227] * num228;
						num224 += array5[3 * num227 + 1] * num228;
						num225 += array5[3 * num227 + 2] * num228;
					}
					else
					{
						num223 += (x[3 * num227] - R[3 * num227]) * num228;
						num224 += (x[3 * num227 + 1] - R[3 * num227 + 1]) * num228;
						num225 += (x[3 * num227 + 2] - R[3 * num227 + 2]) * num228;
					}
				}
			}
			else if (num222 >= 0)
			{
				if (flag5)
				{
					for (int num229 = 0; num229 < 8; num229++)
					{
						int num230 = cube8[8 * num222 + num229];
						float num231 = skinW[8 * num221 + num229];
						num223 += array5[3 * num230] * num231;
						num224 += array5[3 * num230 + 1] * num231;
						num225 += array5[3 * num230 + 2] * num231;
					}
				}
				else
				{
					for (int num232 = 0; num232 < 8; num232++)
					{
						int num233 = cube8[8 * num222 + num232];
						float num234 = skinW[8 * num221 + num232];
						num223 += (x[3 * num233] - R[3 * num233]) * num234;
						num224 += (x[3 * num233 + 1] - R[3 * num233 + 1]) * num234;
						num225 += (x[3 * num233 + 2] - R[3 * num233 + 2]) * num234;
					}
				}
			}
			ud[3 * num221] = num223;
			ud[3 * num221 + 1] = num224;
			ud[3 * num221 + 2] = num225;
		}
		float num235 = MaxM * units;
		for (int num236 = 0; num236 < num; num236++)
		{
			if (skinCube[num236] < 0)
			{
				bs[3 * num236] = (bs[3 * num236 + 1] = (bs[3 * num236 + 2] = 0f));
				continue;
			}
			float num237 = ud[3 * num236];
			float num238 = ud[3 * num236 + 1];
			float num239 = ud[3 * num236 + 2];
			float num240 = fade[num236];
			float num241 = (num237 * num237 + num238 * num238 + num239 * num239) * num240 * num240;
			if (num241 > num235 * num235)
			{
				num240 *= num235 / (float)Math.Sqrt(num241);
			}
			Filter(num236, num237 * num240, num238 * num240, num239 * num240, SN, bs);
		}
		Lap(6);
		if (BulkOut && !hyIn)
		{
			if (shown == null || shown.Length != 3 * num)
			{
				shown = new float[3 * num];
			}
			for (int num242 = 0; num242 < num; num242++)
			{
				int num243 = 3 * num242;
				float num244 = bs[num243];
				float num245 = bs[num243 + 1];
				float num246 = bs[num243 + 2];
				shown[num243] = num244;
				shown[num243 + 1] = num245;
				shown[num243 + 2] = num246;
				disp[num242] = new SbV3(num244, num245, num246);
				float num247 = num244 * num244 + num245 * num245 + num246 * num246;
				if (num247 > num199)
				{
					num199 = num247;
				}
				if (num247 > 1E-12f)
				{
					result2 = true;
				}
			}
			KeepLast(S, disp, col, key, colCount);
			MaxDispMm = (float)Math.Sqrt(num199) / units * 1000f;
			return result2;
		}
		liftNow = false;
		FinalLayer(S, SN, col, key, clear);
		if (GapFill > 0f)
		{
			FillGaps(SN);
		}
		if (BendPasses > 0)
		{
			SkinBend(S, SN, col, key, clear);
		}
		if (ReliefK > 0f)
		{
			Relief(S, SN, col);
		}
		bool flag6 = !hyIn;
		if (VolumeReturn > 0f && flag6)
		{
			KeepVolume(S, SN, col, key, clear);
		}
		if (NipOut != null)
		{
			Array.Clear(NipOut, 0, NipOut.Length);
		}
		if (ReliefK > 0f && relOut != null)
		{
			if (NipOut == null || NipOut.Length != 3 * num)
			{
				NipOut = new float[3 * num];
			}
			for (int num249 = 0; num249 < 3 * num; num249++)
			{
				NipOut[num249] += relOut[num249];
			}
		}
		if (NippleRigid > 0f && nipW != null && flag6)
		{
			if (NippleRing && nipRing != null && nipRing.Length >= 3)
			{
				NippleOnRing(S, SN);
			}
			else if (NippleFit)
			{
				NippleRigidFit(S);
			}
			else
			{
				NippleUnit(SN);
			}
			if (NippleProject && nPair > 0 && FinalIters > 0)
			{
				float num250 = FineM * units;
				FinalProject(S, SN, col, key, clear, num250, num250 * num250);
			}
		}
		if (TangentRelaxPasses > 0 && flag6)
		{
			if (NipOut == null || NipOut.Length != 3 * num)
			{
				NipOut = new float[3 * num];
			}
			TangentRelax(S, SN);
		}
		if (PostBendPasses > 0 && flag6)
		{
			PostBend(S, SN, col, key, clear);
		}
		if (PlateM > 0f && flag6)
		{
			Plate(S, SN, col, key, clear);
		}
		if (flag6)
		{
			Grips(S, SN, col);
		}
		Lap(4);
		if (shown == null || shown.Length != 3 * num)
		{
			shown = new float[3 * num];
		}
		for (int num251 = 0; num251 < num; num251++)
		{
			int num252 = 3 * num251;
			if (skinCube[num251] < 0)
			{
				disp[num251] = default(SbV3);
				shown[num252] = (shown[num252 + 1] = (shown[num252 + 2] = 0f));
				continue;
			}
			float num253 = bs[num252] + corr[num252];
			float num254 = bs[num252 + 1] + corr[num252 + 1];
			float num255 = bs[num252 + 2] + corr[num252 + 2];
			float num256 = num253 * num253 + num254 * num254 + num255 * num255;
			if (num256 > num235 * num235)
			{
				float num257 = num235 / (float)Math.Sqrt(num256);
				num253 *= num257;
				num254 *= num257;
				num255 *= num257;
			}
			if (Math.Abs(num253) + Math.Abs(num254) + Math.Abs(num255) < 1E-07f)
			{
				num253 = (num254 = (num255 = 0f));
			}
			shown[num252] = num253;
			shown[num252 + 1] = num254;
			shown[num252 + 2] = num255;
			disp[num251] = new SbV3(num253, num254, num255);
			if (liftNow && LiftOut != null)
			{
				shown[num252] -= LiftOut[num252];
				shown[num252 + 1] -= LiftOut[num252 + 1];
				shown[num252 + 2] -= LiftOut[num252 + 2];
			}
			if (NipOut != null && NippleOutOfState)
			{
				shown[num252] -= NipOut[num252];
				shown[num252 + 1] -= NipOut[num252 + 1];
				shown[num252 + 2] -= NipOut[num252 + 2];
			}
			float sqr = disp[num251].Sqr;
			if (sqr > num199)
			{
				num199 = sqr;
			}
			if (sqr > 1E-12f)
			{
				result2 = true;
			}
		}
		if (NipOut != null && NippleOutOfState)
		{
			for (int num258 = 0; num258 < num; num258++)
			{
				disp[num258] = new SbV3(disp[num258].x - NipOut[3 * num258], disp[num258].y - NipOut[3 * num258 + 1], disp[num258].z - NipOut[3 * num258 + 2]);
			}
		}
		bool flag7 = LiftOutOfLast && liftNow && LiftOut != null;
		if (flag7)
		{
			for (int num259 = 0; num259 < num; num259++)
			{
				disp[num259] = new SbV3(disp[num259].x - LiftOut[3 * num259], disp[num259].y - LiftOut[3 * num259 + 1], disp[num259].z - LiftOut[3 * num259 + 2]);
			}
		}
		KeepLast(S, disp, col, key, colCount);
		if (flag7)
		{
			for (int num260 = 0; num260 < num; num260++)
			{
				disp[num260] = new SbV3(disp[num260].x + LiftOut[3 * num260], disp[num260].y + LiftOut[3 * num260 + 1], disp[num260].z + LiftOut[3 * num260 + 2]);
			}
		}
		if (NipOut != null && NippleOutOfState)
		{
			for (int num261 = 0; num261 < num; num261++)
			{
				disp[num261] = new SbV3(disp[num261].x + NipOut[3 * num261], disp[num261].y + NipOut[3 * num261 + 1], disp[num261].z + NipOut[3 * num261 + 2]);
			}
		}
		MaxDispMm = (float)Math.Sqrt(num199) / units * 1000f;
		return result2;
	}

	private void Dump(SbV3[] S, SbV3[] SN, float[] col, int colCount, float dt, float units)
	{
		try
		{
			if (dump == null && dumped == 0)
			{
				Directory.CreateDirectory(DumpDir);
				dump = new BinaryWriter(File.Create(Path.Combine(DumpDir, DumpName + ".bin")));
				dump.Write("MFSOLID1".ToCharArray());
				dump.Write(nSkin);
				dump.Write(dumpTri.Length);
				for (int i = 0; i < nSkin; i++)
				{
					dump.Write(dumpPos[i].x);
					dump.Write(dumpPos[i].y);
					dump.Write(dumpPos[i].z);
				}
				int[] array = dumpTri;
				foreach (int value in array)
				{
					dump.Write(value);
				}
				for (int k = 0; k < nSkin; k++)
				{
					dump.Write((dumpBorder != null && k < dumpBorder.Length) ? dumpBorder[k] : 1E+09f);
				}
				dump.Write(dumpBpm);
				dump.Write(units);
				dump.Write(dt);
				dump.Write(DumpFrames);
			}
			if (dump != null)
			{
				for (int l = 0; l < nSkin; l++)
				{
					dump.Write(S[l].x);
					dump.Write(S[l].y);
					dump.Write(S[l].z);
				}
				for (int m = 0; m < nSkin; m++)
				{
					dump.Write(SN[m].x);
					dump.Write(SN[m].y);
					dump.Write(SN[m].z);
				}
				dump.Write(colCount);
				for (int n = 0; n < 14 * colCount; n++)
				{
					dump.Write(col[n]);
				}
				if (++dumped >= DumpFrames)
				{
					dump.Close();
					dump = null;
				}
			}
		}
		catch
		{
			if (dump != null)
			{
				dump.Close();
			}
			dump = null;
			dumped = int.MaxValue;
		}
	}

	private void Filter(int i, float ux, float uy, float uz, SbV3[] SN, float[] to)
	{
		if (shown == null || shown.Length != 3 * nSkin)
		{
			shown = new float[3 * nSkin];
		}
		int num = 3 * i;
		float num2 = ux - shown[num];
		float num3 = uy - shown[num + 1];
		float num4 = uz - shown[num + 2];
		float num5 = 0f - (num2 * SN[i].x + num3 * SN[i].y + num4 * SN[i].z);
		if (num5 < 0f)
		{
			num5 = 0f;
		}
		float num6 = (0f - SN[i].x) * num5;
		float num7 = (0f - SN[i].y) * num5;
		float num8 = (0f - SN[i].z) * num5;
		to[num] = shown[num] + num6 + outK * (num2 - num6);
		to[num + 1] = shown[num + 1] + num7 + outK * (num3 - num7);
		to[num + 2] = shown[num + 2] + num8 + outK * (num4 - num8);
	}

	private void KeepLast(SbV3[] S, SbV3[] disp, float[] col, int[] key, int colCount)
	{
		for (int i = 0; i < nSamp; i++)
		{
			int num = 3 * i;
			if (!sHave[i])
			{
				lastP[num] = float.NaN;
				continue;
			}
			float num2 = 0f;
			float num3 = 0f;
			float num4 = 0f;
			for (int j = 0; j < 3; j++)
			{
				float num5 = sampW[num + j];
				if (num5 != 0f)
				{
					int num6 = sampV[num + j];
					num2 += num5 * (S[num6].x + disp[num6].x);
					num3 += num5 * (S[num6].y + disp[num6].y);
					num4 += num5 * (S[num6].z + disp[num6].z);
				}
			}
			lastP[num] = num2;
			lastP[num + 1] = num3;
			lastP[num + 2] = num4;
		}
		if (lastCol.Length < 14 * colCount)
		{
			lastCol = new float[14 * colCount];
		}
		if (lastKey.Length < colCount)
		{
			lastKey = new int[colCount];
		}
		Array.Copy(col, lastCol, 14 * colCount);
		Array.Copy(key, lastKey, colCount);
		lastCount = colCount;
	}

	private bool LastSide(int k, int c, int p)
	{
		int num = ((c < lastOf.Length) ? lastOf[c] : (-1));
		if (num < 0 || float.IsNaN(lastP[3 * k]))
		{
			return false;
		}
		float num2 = lastP[3 * k];
		float num3 = lastP[3 * k + 1];
		float num4 = lastP[3 * k + 2];
		Closest(lastCol, num, num2, num3, num4, out var qx, out var qy, out var qz);
		float num5 = num2 - qx;
		float num6 = num3 - qy;
		float num7 = num4 - qz;
		float num8 = (float)Math.Sqrt(num5 * num5 + num6 * num6 + num7 * num7);
		if (!(num8 > lastCol[14 * num + 13]) || num8 < 1E-09f)
		{
			return false;
		}
		if (pairLN.Length < 3 * pairS.Length)
		{
			Array.Resize(ref pairLN, 3 * pairS.Length);
		}
		pairLN[3 * p] = num5 / num8;
		pairLN[3 * p + 1] = num6 / num8;
		pairLN[3 * p + 2] = num7 / num8;
		return true;
	}

	private bool SideOf(int p, float[] col, int[] key, float px, float py, float pz, out float nx, out float ny, out float nz, out float dist)
	{
		int num = pairS[p];
		int num2 = pairC[p];
		Closest(col, num2, px, py, pz, out var qx, out var qy, out var qz);
		float num3 = px - qx;
		float num4 = py - qy;
		float num5 = pz - qz;
		float num6 = (float)Math.Sqrt(num3 * num3 + num4 * num4 + num5 * num5);
		float num7 = 0f;
		float num8 = 0f;
		float num9 = 0f;
		bool flag = true;
		if (prevKey[num] == key[num2])
		{
			num7 = prevN[3 * num];
			num8 = prevN[3 * num + 1];
			num9 = prevN[3 * num + 2];
		}
		else if (pairL[p])
		{
			num7 = pairLN[3 * p];
			num8 = pairLN[3 * p + 1];
			num9 = pairLN[3 * p + 2];
		}
		else
		{
			flag = false;
		}
		if (flag)
		{
			float num10 = num3 * num7 + num4 * num8 + num5 * num9;
			if (num10 < 0.5f * num6)
			{
				nx = num7;
				ny = num8;
				nz = num9;
				dist = num10;
				return true;
			}
		}
		if (num6 > 1E-09f)
		{
			nx = num3 / num6;
			ny = num4 / num6;
			nz = num5 / num6;
		}
		else
		{
			nx = 0f - SSN[3 * num];
			ny = 0f - SSN[3 * num + 1];
			nz = 0f - SSN[3 * num + 2];
		}
		dist = num6;
		if (!flag)
		{
			return nx * SSN[3 * num] + ny * SSN[3 * num + 1] + nz * SSN[3 * num + 2] <= 0.3f;
		}
		return true;
	}

	private SbV3 Show(int i, float ux, float uy, float uz, SbV3[] SN)
	{
		if (shown == null || shown.Length != 3 * nSkin)
		{
			shown = new float[3 * nSkin];
		}
		int num = 3 * i;
		float num2 = ux - shown[num];
		float num3 = uy - shown[num + 1];
		float num4 = uz - shown[num + 2];
		float num5 = 0f - (num2 * SN[i].x + num3 * SN[i].y + num4 * SN[i].z);
		if (num5 < 0f)
		{
			num5 = 0f;
		}
		float num6 = (0f - SN[i].x) * num5;
		float num7 = (0f - SN[i].y) * num5;
		float num8 = (0f - SN[i].z) * num5;
		shown[num] += num6 + outK * (num2 - num6);
		shown[num + 1] += num7 + outK * (num3 - num7);
		shown[num + 2] += num8 + outK * (num4 - num8);
		if (Math.Abs(shown[num]) + Math.Abs(shown[num + 1]) + Math.Abs(shown[num + 2]) < 1E-07f)
		{
			shown[num] = (shown[num + 1] = (shown[num + 2] = 0f));
		}
		return new SbV3(shown[num], shown[num + 1], shown[num + 2]);
	}

	internal void CubeCentres(float[] o)
	{
		float[] array = lastM;
		for (int i = 0; i < nCube; i++)
		{
			float num = 0f;
			float num2 = 0f;
			float num3 = 0f;
			for (int j = 0; j < 8; j++)
			{
				int num4 = cube8[8 * i + j];
				num += X0[3 * num4];
				num2 += X0[3 * num4 + 1];
				num3 += X0[3 * num4 + 2];
			}
			num *= 0.125f;
			num2 *= 0.125f;
			num3 *= 0.125f;
			o[3 * i] = array[0] * num + array[1] * num2 + array[2] * num3 + array[3];
			o[3 * i + 1] = array[4] * num + array[5] * num2 + array[6] * num3 + array[7];
			o[3 * i + 2] = array[8] * num + array[9] * num2 + array[10] * num3 + array[11];
		}
	}

	private void NeedLines(float[] col, int colCount, float clear, float units)
	{
		if (colBox.Length < 6 * colCount)
		{
			colBox = new float[6 * colCount];
		}
		for (int i = 0; i < colCount; i++)
		{
			int num = 14 * i;
			int num2 = ((col[num] == 0f) ? 2 : 4);
			float num3 = col[num + 13] + clear;
			float num4 = float.MaxValue;
			float num5 = float.MaxValue;
			float num6 = float.MaxValue;
			float num7 = float.MinValue;
			float num8 = float.MinValue;
			float num9 = float.MinValue;
			for (int j = 0; j < num2; j++)
			{
				float num10 = col[num + 1 + 3 * j];
				float num11 = col[num + 2 + 3 * j];
				float num12 = col[num + 3 + 3 * j];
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
				if (num12 < num6)
				{
					num6 = num12;
				}
				if (num12 > num9)
				{
					num9 = num12;
				}
			}
			colBox[6 * i] = num4 - num3;
			colBox[6 * i + 1] = num5 - num3;
			colBox[6 * i + 2] = num6 - num3;
			colBox[6 * i + 3] = num7 + num3;
			colBox[6 * i + 4] = num8 + num3;
			colBox[6 * i + 5] = num9 + num3;
		}
		float num13 = ToutM * units;
		for (int k = 0; k < nSamp; k++)
		{
			need[k] = 0f;
			if (!sHave[k] || skinCube[k] < 0)
			{
				continue;
			}
			int num14 = 3 * k;
			float num15 = SS[num14];
			float num16 = SS[num14 + 1];
			float num17 = SS[num14 + 2];
			float num18 = 0f - SSN[num14];
			float num19 = 0f - SSN[num14 + 1];
			float num20 = 0f - SSN[num14 + 2];
			float num21 = DepthAt(k, units);
			float val = num15 - num18 * num13;
			float val2 = num16 - num19 * num13;
			float val3 = num17 - num20 * num13;
			float val4 = num15 + num18 * num21;
			float val5 = num16 + num19 * num21;
			float val6 = num17 + num20 * num21;
			float num22 = Math.Min(val, val4);
			float num23 = Math.Min(val2, val5);
			float num24 = Math.Min(val3, val6);
			float num25 = Math.Max(val, val4);
			float num26 = Math.Max(val2, val5);
			float num27 = Math.Max(val3, val6);
			float num28 = 0f;
			for (int l = 0; l < colCount; l++)
			{
				int num29 = 6 * l;
				if (num25 < colBox[num29] || num22 > colBox[num29 + 3] || num26 < colBox[num29 + 1] || num23 > colBox[num29 + 4] || num27 < colBox[num29 + 2] || num24 > colBox[num29 + 5])
				{
					continue;
				}
				float num30 = LineExit(col, l, num15, num16, num17, num18, num19, num20, 0f - num13, num21, col[14 * l + 13] + clear);
				if (num30 > 0f)
				{
					AddPair(k, l);
					if (num30 > num28)
					{
						num28 = num30;
					}
				}
			}
			if (num28 > 0f)
			{
				need[k] = Math.Min(num28, num21);
				needList[nNeed++] = k;
			}
		}
	}

	internal static float LineExit(float[] col, int c, float ox, float oy, float oz, float dx, float dy, float dz, float ta, float tb, float r)
	{
		float num = r * r;
		float num2 = ta;
		float num3 = tb;
		float num4 = 0.618034f;
		float num5 = num3 - num4 * (num3 - num2);
		float num6 = num2 + num4 * (num3 - num2);
		float num7 = Dist2(col, c, ox, oy, oz, dx, dy, dz, num5);
		float num8 = Dist2(col, c, ox, oy, oz, dx, dy, dz, num6);
		for (int i = 0; i < 18; i++)
		{
			if (num7 < num8)
			{
				num3 = num6;
				num6 = num5;
				num8 = num7;
				num5 = num3 - num4 * (num3 - num2);
				num7 = Dist2(col, c, ox, oy, oz, dx, dy, dz, num5);
			}
			else
			{
				num2 = num5;
				num5 = num6;
				num7 = num8;
				num6 = num2 + num4 * (num3 - num2);
				num8 = Dist2(col, c, ox, oy, oz, dx, dy, dz, num6);
			}
		}
		float num9 = ((num7 < num8) ? num5 : num6);
		if (Math.Min(num7, num8) >= num)
		{
			return float.NegativeInfinity;
		}
		if (Dist2(col, c, ox, oy, oz, dx, dy, dz, tb) < num)
		{
			return tb;
		}
		float num10 = num9;
		float num11 = tb;
		for (int j = 0; j < 16; j++)
		{
			float num12 = 0.5f * (num10 + num11);
			if (Dist2(col, c, ox, oy, oz, dx, dy, dz, num12) < num)
			{
				num10 = num12;
			}
			else
			{
				num11 = num12;
			}
		}
		return num11;
	}

	internal static float SlabExit(float[] col, int c, float ox, float oy, float oz, float dx, float dy, float dz, float ta, float tb, float r)
	{
		int num = 14 * c;
		float num2 = col[num + 4] - col[num + 1];
		float num3 = col[num + 5] - col[num + 2];
		float num4 = col[num + 6] - col[num + 3];
		float num5 = col[num + 10] - col[num + 1];
		float num6 = col[num + 11] - col[num + 2];
		float num7 = col[num + 12] - col[num + 3];
		float num8 = num3 * num7 - num4 * num6;
		float num9 = num4 * num5 - num2 * num7;
		float num10 = num2 * num6 - num3 * num5;
		float num11 = (float)Math.Sqrt(num8 * num8 + num9 * num9 + num10 * num10);
		if (num11 > 1E-12f)
		{
			num8 /= num11;
			num9 /= num11;
			num10 /= num11;
			float num12 = dx * num8 + dy * num9 + dz * num10;
			if (num12 > 0.001f || num12 < -0.001f)
			{
				float num13 = (ox - col[num + 1]) * num8 + (oy - col[num + 2]) * num9 + (oz - col[num + 3]) * num10;
				float val = (r - num13) / num12;
				float val2 = (0f - r - num13) / num12;
				float num14 = Math.Max(val, val2);
				if (num14 > ta)
				{
					float num15 = Math.Min(num14, tb);
					float num16 = r * r * 1.0004f;
					if (Dist2(col, c, ox, oy, oz, dx, dy, dz, num15) <= num16)
					{
						return num15;
					}
				}
			}
		}
		return LineExit(col, c, ox, oy, oz, dx, dy, dz, ta, tb, r);
	}

	internal static bool CapsuleSpan(float[] col, int c, float ox, float oy, float oz, float dx, float dy, float dz, float r, out float tin, out float tout)
	{
		int num = 14 * c;
		float num2 = col[num + 1];
		float num3 = col[num + 2];
		float num4 = col[num + 3];
		float num5 = col[num + 4] - num2;
		float num6 = col[num + 5] - num3;
		float num7 = col[num + 6] - num4;
		float num8 = ox - num2;
		float num9 = oy - num3;
		float num10 = oz - num4;
		float num11 = num5 * num5 + num6 * num6 + num7 * num7;
		float num12 = num8 * num5 + num9 * num6 + num10 * num7;
		float num13 = dx * num5 + dy * num6 + dz * num7;
		float num14 = num8 * dx + num9 * dy + num10 * dz;
		float num15 = num8 * num8 + num9 * num9 + num10 * num10;
		float num16 = r * r;
		tin = float.MaxValue;
		tout = float.MinValue;
		if (num11 > 1E-20f)
		{
			float num17 = 1f - num13 * num13 / num11;
			float num18 = 2f * (num14 - num12 * num13 / num11);
			float num19 = num15 - num12 * num12 / num11 - num16;
			if (num17 > 1E-09f)
			{
				float num20 = num18 * num18 - 4f * num17 * num19;
				if (num20 >= 0f)
				{
					float num21 = (float)Math.Sqrt(num20);
					float num22 = (0f - num18 - num21) / (2f * num17);
					float num23 = (0f - num18 + num21) / (2f * num17);
					float num24 = num22;
					float num25 = num23;
					if (Math.Abs(num13) > 1E-12f)
					{
						float num26 = (0f - num12) / num13;
						float num27 = (num11 - num12) / num13;
						if (num26 > num27)
						{
							float num28 = num26;
							num26 = num27;
							num27 = num28;
						}
						num24 = Math.Max(num24, num26);
						num25 = Math.Min(num25, num27);
					}
					else if (num12 < 0f || num12 > num11)
					{
						num25 = num24 - 1f;
					}
					if (num25 >= num24)
					{
						tin = Math.Min(tin, num24);
						tout = Math.Max(tout, num25);
					}
				}
			}
		}
		for (int i = 0; i < 2; i++)
		{
			float num29 = ((i == 0) ? num8 : (num8 - num5));
			float num30 = ((i == 0) ? num9 : (num9 - num6));
			float num31 = ((i == 0) ? num10 : (num10 - num7));
			float num32 = num29 * dx + num30 * dy + num31 * dz;
			float num33 = num29 * num29 + num30 * num30 + num31 * num31 - num16;
			float num34 = num32 * num32 - num33;
			if (!(num34 < 0f))
			{
				float num35 = (float)Math.Sqrt(num34);
				tin = Math.Min(tin, 0f - num32 - num35);
				tout = Math.Max(tout, 0f - num32 + num35);
			}
		}
		return tout >= tin;
	}

	private static float Dist2(float[] col, int c, float ox, float oy, float oz, float dx, float dy, float dz, float t)
	{
		float num = ox + dx * t;
		float num2 = oy + dy * t;
		float num3 = oz + dz * t;
		Closest(col, c, num, num2, num3, out var qx, out var qy, out var qz);
		return (num - qx) * (num - qx) + (num2 - qy) * (num2 - qy) + (num3 - qz) * (num3 - qz);
	}

	private void TouchLine(int i, float soft)
	{
		SkinPlace(i, sp);
		float num = SSN[3 * i];
		float num2 = SSN[3 * i + 1];
		float num3 = SSN[3 * i + 2];
		float num4 = (SS[3 * i] - sp[3 * i]) * num + (SS[3 * i + 1] - sp[3 * i + 1]) * num2 + (SS[3 * i + 2] - sp[3 * i + 2]) * num3;
		float num5 = need[i] + soft - num4;
		if (num5 <= 0f)
		{
			return;
		}
		float num6 = ((!(soft > 0f)) ? num5 : ((num5 < 2f * soft) ? (num5 * num5 / (4f * soft)) : (num5 - soft))) * ContactK;
		Note(i, 1);
		Press(i);
		int num7 = skinCube[i];
		float num8 = 0f;
		for (int j = 0; j < 8; j++)
		{
			float num9 = skinW[8 * i + j];
			num8 += num9 * num9;
		}
		if (!(num8 < 1E-12f))
		{
			float num10 = (0f - num6) / num8;
			for (int k = 0; k < 8; k++)
			{
				int num11 = cube8[8 * num7 + k];
				float num12 = skinW[8 * i + k] * num10;
				x[3 * num11] += num * num12;
				x[3 * num11 + 1] += num2 * num12;
				x[3 * num11 + 2] += num3 * num12;
			}
		}
	}

	private void FinalLines(SbV3[] S, SbV3[] SN)
	{
		int num = nSkin;
		if (FineM <= 0f || nNeed == 0 || FinalIters <= 0)
		{
			return;
		}
		for (int i = 0; i < num; i++)
		{
			fineFixed[i] = false;
		}
		float num2 = FineM * units1;
		float num3 = num2 * num2;
		for (int j = 0; j < FinalIters; j++)
		{
			bool flag = false;
			for (int k = 0; k < nNeed; k++)
			{
				int num4 = needList[k];
				int num5 = 3 * num4;
				float num6 = SSN[num5];
				float num7 = SSN[num5 + 1];
				float num8 = SSN[num5 + 2];
				float num9 = 0f;
				float num10 = 0f;
				for (int l = 0; l < 3; l++)
				{
					float num11 = sampW[num5 + l];
					if (num11 != 0f)
					{
						int num12 = sampV[num5 + l];
						int num13 = 3 * num12;
						num9 -= num11 * ((bs[num13] + corr[num13]) * num6 + (bs[num13 + 1] + corr[num13 + 1]) * num7 + (bs[num13 + 2] + corr[num13 + 2]) * num8);
						num10 += num11 * num11 * fadeT[num12];
					}
				}
				float num14 = need[num4] - num9;
				if (num14 <= 0f || num10 < 1E-09f)
				{
					continue;
				}
				float num15 = num14 / num10;
				for (int m = 0; m < 3; m++)
				{
					float num16 = sampW[num5 + m];
					if (num16 == 0f)
					{
						continue;
					}
					int num17 = sampV[num5 + m];
					int num18 = 3 * num17;
					float num19 = num16 * fadeT[num17] * num15;
					if (num19 <= 0f)
					{
						continue;
					}
					float num20 = (bs[num18] + corr[num18]) * SN[num17].x + (bs[num18 + 1] + corr[num18 + 1]) * SN[num17].y + (bs[num18 + 2] + corr[num18 + 2]) * SN[num17].z;
					float num21 = 0f - (num6 * SN[num17].x + num7 * SN[num17].y + num8 * SN[num17].z);
					byte b = 5;
					if (num21 < -0.05f)
					{
						float num22 = (DepthAt(num17, units1) + num20) / (0f - num21);
						if (num22 < num19)
						{
							num19 = Math.Max(0f, num22);
							b = 6;
						}
					}
					float num23 = corr[num18] - num6 * num19;
					float num24 = corr[num18 + 1] - num7 * num19;
					float num25 = corr[num18 + 2] - num8 * num19;
					float num26 = num23 * num23 + num24 * num24 + num25 * num25;
					if (num26 > num3)
					{
						float num27 = num2 / (float)Math.Sqrt(num26);
						num23 *= num27;
						num24 *= num27;
						num25 *= num27;
						b = 7;
					}
					corr[num18] = num23;
					corr[num18 + 1] = num24;
					corr[num18 + 2] = num25;
					fineFixed[num17] = true;
					flag = true;
					if (num19 > 0f)
					{
						Pressed[num17] = true;
					}
					if (Why != null && b > Why[num17])
					{
						Why[num17] = b;
					}
				}
			}
			if (flag)
			{
				Spread();
				continue;
			}
			break;
		}
	}

	private void Spread()
	{
		int num = nSkin;
		for (int i = 0; i < FinePasses; i++)
		{
			for (int j = 0; j < num; j++)
			{
				int num2 = skinStart[j];
				int num3 = skinStart[j + 1];
				int num4 = 3 * j;
				if (fineFixed[j] || num3 == num2)
				{
					corrTmp[num4] = corr[num4];
					corrTmp[num4 + 1] = corr[num4 + 1];
					corrTmp[num4 + 2] = corr[num4 + 2];
					continue;
				}
				float num5 = 0f;
				float num6 = 0f;
				float num7 = 0f;
				for (int k = num2; k < num3; k++)
				{
					int num8 = 3 * skinNbr[k];
					num5 += corr[num8];
					num6 += corr[num8 + 1];
					num7 += corr[num8 + 2];
				}
				float num9 = FineSpread * fadeT[j] / (float)(num3 - num2);
				corrTmp[num4] = num5 * num9;
				corrTmp[num4 + 1] = num6 * num9;
				corrTmp[num4 + 2] = num7 * num9;
			}
			float[] array = corr;
			corr = corrTmp;
			corrTmp = array;
		}
	}

	internal float ThickAt(int w)
	{
		if (thick == null || w < 0 || w >= thick.Length)
		{
			return DepthM;
		}
		return thick[w];
	}

	internal static float Through(float[] col, int c, float px, float py, float pz, float dx, float dy, float dz, float r, float lim)
	{
		Closest(col, c, px, py, pz, out var qx, out var qy, out var qz);
		if ((px - qx) * (px - qx) + (py - qy) * (py - qy) + (pz - qz) * (pz - qz) >= r * r)
		{
			return 0f;
		}
		if (col[14 * c] == 0f)
		{
			return Math.Min(lim, CapsuleExit(col, 14 * c, px, py, pz, dx, dy, dz, r));
		}
		return Math.Min(lim, SlabExit(col, 14 * c, px, py, pz, dx, dy, dz, r));
	}

	private static float SlabExit(float[] col, int o, float px, float py, float pz, float dx, float dy, float dz, float r)
	{
		return Math.Max(Math.Max(Math.Max(Math.Max(Math.Max(Math.Max(PrismExit(col, o + 1, o + 4, o + 7, px, py, pz, dx, dy, dz, r), PrismExit(col, o + 1, o + 7, o + 10, px, py, pz, dx, dy, dz, r)), SegExit(col, o + 1, o + 4, px, py, pz, dx, dy, dz, r)), SegExit(col, o + 4, o + 7, px, py, pz, dx, dy, dz, r)), SegExit(col, o + 7, o + 10, px, py, pz, dx, dy, dz, r)), SegExit(col, o + 10, o + 1, px, py, pz, dx, dy, dz, r)), SegExit(col, o + 1, o + 7, px, py, pz, dx, dy, dz, r));
	}

	private static float PrismExit(float[] col, int ia, int ib, int ic, float px, float py, float pz, float dx, float dy, float dz, float r)
	{
		float num = col[ia];
		float num2 = col[ia + 1];
		float num3 = col[ia + 2];
		float num4 = col[ib] - num;
		float num5 = col[ib + 1] - num2;
		float num6 = col[ib + 2] - num3;
		float num7 = col[ic] - num;
		float num8 = col[ic + 1] - num2;
		float num9 = col[ic + 2] - num3;
		float num10 = num5 * num9 - num6 * num8;
		float num11 = num6 * num7 - num4 * num9;
		float num12 = num4 * num8 - num5 * num7;
		float num13 = (float)Math.Sqrt(num10 * num10 + num11 * num11 + num12 * num12);
		if (num13 < 1E-18f)
		{
			return 0f;
		}
		num10 /= num13;
		num11 /= num13;
		num12 /= num13;
		float num14 = float.NegativeInfinity;
		float num15 = float.PositiveInfinity;
		float num16 = (px - num) * num10 + (py - num2) * num11 + (pz - num3) * num12;
		float num17 = dx * num10 + dy * num11 + dz * num12;
		if (Math.Abs(num17) > 1E-12f)
		{
			float val = (r - num16) / num17;
			float val2 = (0f - r - num16) / num17;
			num14 = Math.Max(num14, Math.Min(val, val2));
			num15 = Math.Min(num15, Math.Max(val, val2));
		}
		else if (Math.Abs(num16) > r)
		{
			return 0f;
		}
		for (int i = 0; i < 3; i++)
		{
			float num18 = i switch
			{
				1 => num4, 
				0 => 0f, 
				_ => num7, 
			};
			float num19 = i switch
			{
				1 => num5, 
				0 => 0f, 
				_ => num8, 
			};
			float num20 = i switch
			{
				1 => num6, 
				0 => 0f, 
				_ => num9, 
			};
			float num21 = i switch
			{
				1 => num7, 
				0 => num4, 
				_ => 0f, 
			};
			float num22 = i switch
			{
				1 => num8, 
				0 => num5, 
				_ => 0f, 
			};
			float num23 = i switch
			{
				1 => num9, 
				0 => num6, 
				_ => 0f, 
			};
			float num24 = num21 - num18;
			float num25 = num22 - num19;
			float num26 = num23 - num20;
			float num27 = num11 * num26 - num12 * num25;
			float num28 = num12 * num24 - num10 * num26;
			float num29 = num10 * num25 - num11 * num24;
			float num30 = (px - num - num18) * num27 + (py - num2 - num19) * num28 + (pz - num3 - num20) * num29;
			float num31 = dx * num27 + dy * num28 + dz * num29;
			if (Math.Abs(num31) > 1E-12f)
			{
				float val3 = (0f - num30) / num31;
				if (num31 > 0f)
				{
					num14 = Math.Max(num14, val3);
				}
				else
				{
					num15 = Math.Min(num15, val3);
				}
			}
			else if (num30 < 0f)
			{
				return 0f;
			}
		}
		if (!(num15 > num14) || !(num15 > 0f))
		{
			return 0f;
		}
		return num15;
	}

	private void PushDir(float[] col, int c, int k, out float nx, out float ny, out float nz)
	{
		nx = 0f - SSN[3 * k];
		ny = 0f - SSN[3 * k + 1];
		nz = 0f - SSN[3 * k + 2];
		int num = 14 * c;
		if (!PalmAlongSlab || col[num] != 1f)
		{
			return;
		}
		float num2 = col[num + 4] - col[num + 1];
		float num3 = col[num + 5] - col[num + 2];
		float num4 = col[num + 6] - col[num + 3];
		float num5 = col[num + 10] - col[num + 1];
		float num6 = col[num + 11] - col[num + 2];
		float num7 = col[num + 12] - col[num + 3];
		float num8 = num3 * num7 - num4 * num6;
		float num9 = num4 * num5 - num2 * num7;
		float num10 = num2 * num6 - num3 * num5;
		float num11 = (float)Math.Sqrt(num8 * num8 + num9 * num9 + num10 * num10);
		if (!(num11 < 1E-12f))
		{
			num8 /= num11;
			num9 /= num11;
			num10 /= num11;
			float num12 = num8 * nx + num9 * ny + num10 * nz;
			if (num12 < 0f)
			{
				num8 = 0f - num8;
				num9 = 0f - num9;
				num10 = 0f - num10;
				num12 = 0f - num12;
			}
			if (!(num12 < 0.35f))
			{
				nx = num8;
				ny = num9;
				nz = num10;
			}
		}
	}

	private static float CapsuleExit(float[] col, int o, float px, float py, float pz, float dx, float dy, float dz, float r)
	{
		return SegExit(col, o + 1, o + 4, px, py, pz, dx, dy, dz, r);
	}

	private static float SegExit(float[] col, int ia, int ib, float px, float py, float pz, float dx, float dy, float dz, float r)
	{
		float num = col[ia];
		float num2 = col[ia + 1];
		float num3 = col[ia + 2];
		float num4 = col[ib] - num;
		float num5 = col[ib + 1] - num2;
		float num6 = col[ib + 2] - num3;
		float num7 = num4 * num4 + num5 * num5 + num6 * num6;
		float num8 = r * r;
		float num9 = 0f;
		float num10 = px - num;
		float num11 = py - num2;
		float num12 = pz - num3;
		if (num7 > 1E-18f)
		{
			float num13 = num10 * num4 + num11 * num5 + num12 * num6;
			float num14 = dx * num4 + dy * num5 + dz * num6;
			float num15 = 1f / num7;
			float num16 = dx - num4 * num14 * num15;
			float num17 = dy - num5 * num14 * num15;
			float num18 = dz - num6 * num14 * num15;
			float num19 = num10 - num4 * num13 * num15;
			float num20 = num11 - num5 * num13 * num15;
			float num21 = num12 - num6 * num13 * num15;
			float num22 = num16 * num16 + num17 * num17 + num18 * num18;
			float num23 = 2f * (num19 * num16 + num20 * num17 + num21 * num18);
			float num24 = num19 * num19 + num20 * num20 + num21 * num21 - num8;
			float num25 = float.NegativeInfinity;
			float num26 = float.PositiveInfinity;
			if (num22 > 1E-12f)
			{
				float num27 = num23 * num23 - 4f * num22 * num24;
				if (num27 >= 0f)
				{
					float num28 = (float)Math.Sqrt(num27);
					num25 = (0f - num23 - num28) / (2f * num22);
					num26 = (0f - num23 + num28) / (2f * num22);
				}
				else
				{
					num26 = num25;
				}
			}
			else if (num24 > 0f)
			{
				num26 = num25;
			}
			if (Math.Abs(num14) > 1E-12f)
			{
				float num29 = (0f - num13) / num14;
				float num30 = (num7 - num13) / num14;
				if (num29 > num30)
				{
					float num31 = num29;
					num29 = num30;
					num30 = num31;
				}
				num25 = Math.Max(num25, num29);
				num26 = Math.Min(num26, num30);
			}
			else if (num13 < 0f || num13 > num7)
			{
				num26 = num25;
			}
			if (num26 > num25 && num26 > num9)
			{
				num9 = num26;
			}
		}
		for (int i = 0; i < 2; i++)
		{
			float num32 = ((i == 0) ? num10 : (num10 - num4));
			float num33 = ((i == 0) ? num11 : (num11 - num5));
			float num34 = ((i == 0) ? num12 : (num12 - num6));
			float num35 = num32 * dx + num33 * dy + num34 * dz;
			float num36 = num32 * num32 + num33 * num33 + num34 * num34 - num8;
			float num37 = num35 * num35 - num36;
			if (num37 >= 0f)
			{
				float num38 = 0f - num35 + (float)Math.Sqrt(num37);
				if (num38 > num9)
				{
					num9 = num38;
				}
			}
		}
		return num9;
	}

	private void FinalLayer(SbV3[] S, SbV3[] SN, float[] col, int[] key, float clear)
	{
		int num = nSkin;
		Array.Clear(corr, 0, 3 * num);
		for (int i = 0; i < num; i++)
		{
			fineFixed[i] = false;
		}
		if (LineRule)
		{
			FinalLines(S, SN);
		}
		else
		{
			if (FineM <= 0f || nPair == 0 || FinalIters <= 0)
			{
				return;
			}
			float num2 = FineM * units1;
			float lim = num2 * num2;
			for (int j = 0; j < FinalIters; j++)
			{
				if (!FinalProject(S, SN, col, key, clear, num2, lim))
				{
					break;
				}
				for (int k = 0; k < FinePasses; k++)
				{
					for (int l = 0; l < num; l++)
					{
						int num3 = skinStart[l];
						int num4 = skinStart[l + 1];
						int num5 = 3 * l;
						if (fineFixed[l] || num4 == num3)
						{
							corrTmp[num5] = corr[num5];
							corrTmp[num5 + 1] = corr[num5 + 1];
							corrTmp[num5 + 2] = corr[num5 + 2];
							continue;
						}
						float num6 = 0f;
						float num7 = 0f;
						float num8 = 0f;
						for (int m = num3; m < num4; m++)
						{
							int num9 = 3 * skinNbr[m];
							num6 += corr[num9];
							num7 += corr[num9 + 1];
							num8 += corr[num9 + 2];
						}
						float num10 = FineSpread * fadeT[l] / (float)(num4 - num3);
						corrTmp[num5] = num6 * num10;
						corrTmp[num5 + 1] = num7 * num10;
						corrTmp[num5 + 2] = num8 * num10;
					}
					float[] array = corr;
					corr = corrTmp;
					corrTmp = array;
				}
			}
			if (RiseK > 0f && Rise(SN))
			{
				FinalProject(S, SN, col, key, clear, num2, lim);
			}
		}
	}

	private void MembraneShape()
	{
		int num = nSkin;
		if (vmH == null || vmH.Length != num)
		{
			vmH = new float[num];
			vmR = new float[num];
			vmP = new float[num];
			vmZ = new float[num];
			vmQ = new float[num];
			vmK = new float[num];
		}
		if (vmEW == null || vmEW.Length != skinNbr.Length)
		{
			vmEW = new float[skinNbr.Length];
			vmDeg = new float[num];
			float num2 = bpm * bpm;
			for (int i = 0; i < num; i++)
			{
				for (int j = skinStart[i]; j < skinStart[i + 1]; j++)
				{
					int num3 = skinNbr[j];
					float num4 = edgeLen[j];
					vmEW[j] = ((VolumeMembraneGeo && num4 > 1E-06f) ? Math.Min(4f, 0.5f * (skinArea[i] + skinArea[num3]) / num2 / (num4 * num4)) : 1f);
					vmDeg[i] += vmEW[j];
				}
			}
		}
		vmSrcMean = 1f;
		if (VolumeNearSource > 0f && vrGap != null)
		{
			double num5 = 0.0;
			double num6 = 0.0;
			for (int k = 0; k < num; k++)
			{
				if (!vrFix[k])
				{
					float num7 = Clamp01((vrGap[k] / units1 - VolumeSourceInM) / Math.Max(1E-05f, VolumeSourceM - VolumeSourceInM));
					num5 += (double)(skinArea[k] * (1f - num7 * num7 * (3f - 2f * num7)));
					num6 += (double)skinArea[k];
				}
			}
			vmSrcMean = ((num6 > 0.0) ? ((float)(num5 / num6)) : 1f);
		}
		for (int l = 0; l < num; l++)
		{
			vmK[l] = (VolumeMembraneHard ? (VolumeMembraneK * Math.Min(10000f, 1f / Math.Max(0.0001f, vrMask[l]) - 1f)) : (VolumeMembraneK * (1f - vrMask[l])));
			if (VolumeTightK > 0f && vrGap != null)
			{
				float num8 = Clamp01(vrGap[l] / (VolumeTightM * units1));
				vmK[l] += VolumeTightK * (1f - num8 * num8 * (3f - 2f * num8));
			}
			if (vrFix[l])
			{
				vmH[l] = (vmR[l] = (vmZ[l] = (vmP[l] = 0f)));
				continue;
			}
			int num9 = skinStart[l];
			int num10 = skinStart[l + 1];
			float num11 = vmDeg[l] + vmK[l];
			float num12 = num11 * vmH[l];
			for (int m = num9; m < num10; m++)
			{
				num12 -= vmEW[m] * vmH[skinNbr[m]];
			}
			float num13 = 1f;
			if (VolumeNearSource > 0f && vrGap != null)
			{
				float num14 = Clamp01((vrGap[l] / units1 - VolumeSourceInM) / Math.Max(1E-05f, VolumeSourceM - VolumeSourceInM));
				num13 = 1f - VolumeNearSource + VolumeNearSource * (1f - num14 * num14 * (3f - 2f * num14)) / Math.Max(0.001f, vmSrcMean);
			}
			vmR[l] = skinArea[l] * num13 - num12;
			vmZ[l] = vmR[l] / num11;
			vmP[l] = vmZ[l];
		}
		double num15 = 0.0;
		for (int n = 0; n < num; n++)
		{
			num15 += (double)(vmR[n] * vmZ[n]);
		}
		for (int num16 = 0; num16 < VolumeMembraneIters; num16++)
		{
			if (!(num15 > 0.0))
			{
				break;
			}
			double num17 = 0.0;
			for (int num18 = 0; num18 < num; num18++)
			{
				if (vrFix[num18])
				{
					vmQ[num18] = 0f;
					continue;
				}
				int num19 = skinStart[num18];
				int num20 = skinStart[num18 + 1];
				float num21 = (vmDeg[num18] + vmK[num18]) * vmP[num18];
				for (int num22 = num19; num22 < num20; num22++)
				{
					num21 -= vmEW[num22] * vmP[skinNbr[num22]];
				}
				vmQ[num18] = num21;
				num17 += (double)(vmP[num18] * num21);
			}
			if (num17 <= 0.0)
			{
				break;
			}
			float num23 = (float)(num15 / num17);
			double num24 = 0.0;
			for (int num25 = 0; num25 < num; num25++)
			{
				if (!vrFix[num25])
				{
					vmH[num25] += num23 * vmP[num25];
					vmR[num25] -= num23 * vmQ[num25];
					vmZ[num25] = vmR[num25] / (vmDeg[num25] + vmK[num25]);
					num24 += (double)(vmR[num25] * vmZ[num25]);
				}
			}
			float num26 = (float)(num24 / num15);
			num15 = num24;
			for (int num27 = 0; num27 < num; num27++)
			{
				if (!vrFix[num27])
				{
					vmP[num27] = vmZ[num27] + num26 * vmP[num27];
				}
			}
		}
		for (int num28 = 0; num28 < num; num28++)
		{
			vrShape[num28] = ((vrFix[num28] || vmH[num28] <= 0f) ? 0f : vmH[num28]);
		}
	}

	private void SeamWeights()
	{
		int num = nSkin;
		vrSeamW = null;
		if (VolumeSeamM <= 0f || NoLift == null)
		{
			return;
		}
		bool flag = false;
		for (int i = 0; i < num && i < NoLift.Length; i++)
		{
			flag |= NoLift[i];
		}
		if (!flag)
		{
			return;
		}
		if (vrDist == null || vrDist.Length != num)
		{
			vrDist = new float[num];
			vrHeap = new int[num];
			vrPos = new int[num];
		}
		vrHeapN = 0;
		for (int j = 0; j < num; j++)
		{
			vrPos[j] = -1;
			vrDist[j] = float.MaxValue;
			if (j < NoLift.Length && NoLift[j])
			{
				vrDist[j] = 0f;
				HeapPush(j);
			}
		}
		while (vrHeapN > 0)
		{
			int num2 = HeapPop();
			float num3 = vrDist[num2];
			if (num3 > VolumeSeamM)
			{
				break;
			}
			for (int k = skinStart[num2]; k < skinStart[num2 + 1]; k++)
			{
				int num4 = skinNbr[k];
				float num5 = num3 + edgeLen[k];
				if (!(num5 >= vrDist[num4]))
				{
					vrDist[num4] = num5;
					if (vrPos[num4] < 0)
					{
						HeapPush(num4);
					}
					else
					{
						HeapUp(vrPos[num4]);
					}
				}
			}
		}
		vrSeamW = new float[num];
		for (int l = 0; l < num; l++)
		{
			float num6 = Clamp01(vrDist[l] / VolumeSeamM);
			vrSeamW[l] = num6 * num6 * (3f - 2f * num6);
		}
	}

	private void GeoDistance(float reachM)
	{
		int num = nSkin;
		if (vrDist == null || vrDist.Length != num)
		{
			vrDist = new float[num];
			vrHeap = new int[num];
			vrPos = new int[num];
		}
		vrHeapN = 0;
		for (int i = 0; i < num; i++)
		{
			vrPos[i] = -1;
			vrDist[i] = float.MaxValue;
			if (Pressed[i] || fineFixed[i])
			{
				vrDist[i] = 0f;
				HeapPush(i);
			}
		}
		while (vrHeapN > 0)
		{
			int num2 = HeapPop();
			float num3 = vrDist[num2];
			if (num3 > reachM)
			{
				break;
			}
			for (int j = skinStart[num2]; j < skinStart[num2 + 1]; j++)
			{
				int num4 = skinNbr[j];
				float num5 = num3 + edgeLen[j];
				if (!(num5 >= vrDist[num4]))
				{
					vrDist[num4] = num5;
					if (vrPos[num4] < 0)
					{
						HeapPush(num4);
					}
					else
					{
						HeapUp(vrPos[num4]);
					}
				}
			}
		}
	}

	private void HeapPush(int i)
	{
		vrHeap[vrHeapN] = i;
		vrPos[i] = vrHeapN;
		HeapUp(vrHeapN++);
	}

	private int HeapPop()
	{
		int num = vrHeap[0];
		vrPos[num] = -2;
		vrHeapN--;
		if (vrHeapN > 0)
		{
			vrHeap[0] = vrHeap[vrHeapN];
			vrPos[vrHeap[0]] = 0;
			HeapDown(0);
		}
		return num;
	}

	private void HeapUp(int k)
	{
		while (k > 0)
		{
			int num = k - 1 >> 1;
			if (!(vrDist[vrHeap[num]] <= vrDist[vrHeap[k]]))
			{
				int num2 = vrHeap[num];
				vrHeap[num] = vrHeap[k];
				vrHeap[k] = num2;
				vrPos[vrHeap[num]] = num;
				vrPos[vrHeap[k]] = k;
				k = num;
				continue;
			}
			break;
		}
	}

	private void HeapDown(int k)
	{
		while (true)
		{
			int num = 2 * k + 1;
			int num2 = num + 1;
			int num3 = k;
			if (num < vrHeapN && vrDist[vrHeap[num]] < vrDist[vrHeap[num3]])
			{
				num3 = num;
			}
			if (num2 < vrHeapN && vrDist[vrHeap[num2]] < vrDist[vrHeap[num3]])
			{
				num3 = num2;
			}
			if (num3 != k)
			{
				int num4 = vrHeap[num3];
				vrHeap[num3] = vrHeap[k];
				vrHeap[k] = num4;
				vrPos[vrHeap[num3]] = num3;
				vrPos[vrHeap[k]] = k;
				k = num3;
				continue;
			}
			break;
		}
	}

	private void KeepVolume(SbV3[] S, SbV3[] SN, float[] col, int[] key, float clear)
	{
		if (VolumeDome)
		{
			KeepVolumeDome(S, SN, col, key, clear);
			return;
		}
		int num = nSkin;
		if (vrH == null || vrH.Length != num)
		{
			vrH = new float[num];
			vrR = new float[num];
			vrP = new float[num];
			vrZ = new float[num];
			vrQ = new float[num];
			vrFix = new bool[num];
		}
		double num2 = 0.0;
		for (int i = 0; i < num; i++)
		{
			int num3 = 3 * i;
			if (skinCube[i] < 0)
			{
				vrFix[i] = true;
				vrH[i] = 0f;
				continue;
			}
			num2 += (double)(((bs[num3] + corr[num3]) * SN[i].x + (bs[num3 + 1] + corr[num3 + 1]) * SN[i].y + (bs[num3 + 2] + corr[num3 + 2]) * SN[i].z) * skinArea[i]);
			vrFix[i] = Pressed[i] || fineFixed[i] || fade[i] < VolumeFixFade || skinStart[i + 1] == skinStart[i];
			if (vrFix[i])
			{
				vrH[i] = 0f;
			}
		}
		if (num2 >= 0.0)
		{
			return;
		}
		for (int j = 0; j < num; j++)
		{
			if (vrFix[j])
			{
				vrR[j] = (vrZ[j] = (vrP[j] = 0f));
				continue;
			}
			int num4 = skinStart[j];
			int num5 = skinStart[j + 1];
			float num6 = (float)(num5 - num4) * vrH[j];
			for (int k = num4; k < num5; k++)
			{
				num6 -= vrH[skinNbr[k]];
			}
			vrR[j] = skinArea[j] - num6;
			vrZ[j] = vrR[j] / (float)(num5 - num4);
			vrP[j] = vrZ[j];
		}
		double num7 = 0.0;
		for (int l = 0; l < num; l++)
		{
			num7 += (double)(vrR[l] * vrZ[l]);
		}
		for (int m = 0; m < VolumeIters; m++)
		{
			if (!(num7 > 0.0))
			{
				break;
			}
			double num8 = 0.0;
			for (int n = 0; n < num; n++)
			{
				if (vrFix[n])
				{
					vrQ[n] = 0f;
					continue;
				}
				int num9 = skinStart[n];
				int num10 = skinStart[n + 1];
				float num11 = (float)(num10 - num9) * vrP[n];
				for (int num12 = num9; num12 < num10; num12++)
				{
					num11 -= vrP[skinNbr[num12]];
				}
				vrQ[n] = num11;
				num8 += (double)(vrP[n] * num11);
			}
			if (num8 <= 0.0)
			{
				break;
			}
			float num13 = (float)(num7 / num8);
			double num14 = 0.0;
			for (int num15 = 0; num15 < num; num15++)
			{
				if (!vrFix[num15])
				{
					vrH[num15] += num13 * vrP[num15];
					vrR[num15] -= num13 * vrQ[num15];
					int num16 = skinStart[num15 + 1] - skinStart[num15];
					vrZ[num15] = vrR[num15] / (float)num16;
					num14 += (double)(vrR[num15] * vrZ[num15]);
				}
			}
			float num17 = (float)(num14 / num7);
			num7 = num14;
			for (int num18 = 0; num18 < num; num18++)
			{
				if (!vrFix[num18])
				{
					vrP[num18] = vrZ[num18] + num17 * vrP[num18];
				}
			}
		}
		double num19 = 0.0;
		for (int num20 = 0; num20 < num; num20++)
		{
			if (!vrFix[num20] && vrH[num20] > 0f)
			{
				num19 += (double)(vrH[num20] * fade[num20] * skinArea[num20]);
			}
		}
		if (num19 <= 0.0)
		{
			return;
		}
		float num21 = (float)((0.0 - num2) * (double)VolumeReturn / num19);
		for (int num22 = 0; num22 < num; num22++)
		{
			if (!vrFix[num22] && !(vrH[num22] <= 0f))
			{
				float num23 = num21 * vrH[num22] * fade[num22];
				int num24 = 3 * num22;
				corr[num24] += num23 * SN[num22].x;
				corr[num24 + 1] += num23 * SN[num22].y;
				corr[num24 + 2] += num23 * SN[num22].z;
			}
		}
		if (nPair > 0 && FinalIters > 0)
		{
			float num25 = FineM * units1;
			FinalProject(S, SN, col, key, clear, num25, num25 * num25);
		}
	}

	private void Relief(SbV3[] S, SbV3[] SN, float[] col)
	{
		int num = nSkin;
		if (relOut == null || relOut.Length != 3 * num)
		{
			relOut = new float[3 * num];
			relS = new float[num];
		}
		Array.Clear(relOut, 0, 3 * num);
		if (relT == null || relT.Length != num)
		{
			relT = new float[num];
		}
		float[] array = relT;
		relT = relS;
		relS = array;
		Array.Clear(relS, 0, num);
		if (nPair == 0 || nAct == 0)
		{
			return;
		}
		GeoDistance(ReliefNearM);
		float num2 = ReliefClearM * units1;
		for (int i = 0; i < num; i++)
		{
			if (skinCube[i] < 0 || Pressed[i] || fineFixed[i] || vrDist[i] >= ReliefNearM)
			{
				continue;
			}
			int num3 = 3 * i;
			float num4 = SN[i].x;
			float y = SN[i].y;
			float z = SN[i].z;
			float num5 = 0f - ((bs[num3] + corr[num3]) * num4 + (bs[num3 + 1] + corr[num3 + 1]) * y + (bs[num3 + 2] + corr[num3 + 2]) * z);
			if (num5 <= 0f)
			{
				continue;
			}
			float num6 = Clamp01(vrDist[i] / ReliefNearM);
			float num7 = ReliefK * fade[i] * (1f - num6 * num6 * (3f - 2f * num6)) * num5;
			if (num7 <= 1E-05f * units1)
			{
				continue;
			}
			float num8 = S[i].x + bs[num3] + corr[num3];
			float num9 = S[i].y + bs[num3 + 1] + corr[num3 + 1];
			float num10 = S[i].z + bs[num3 + 2] + corr[num3 + 2];
			if (ClearAt(col, num8, num9, num10) < num2)
			{
				continue;
			}
			float num11 = 0f;
			float num12 = -1f;
			float num13 = num7 / (float)Math.Max(1, ReliefSteps);
			for (int j = 1; j <= ReliefSteps; j++)
			{
				float num14 = num13 * (float)j;
				if (ClearAt(col, num8 + num4 * num14, num9 + y * num14, num10 + z * num14) < num2)
				{
					num12 = num14;
					break;
				}
				num11 = num14;
			}
			if (num12 > 0f)
			{
				for (int k = 0; k < 3; k++)
				{
					float num15 = 0.5f * (num11 + num12);
					if (ClearAt(col, num8 + num4 * num15, num9 + y * num15, num10 + z * num15) >= num2)
					{
						num11 = num15;
					}
					else
					{
						num12 = num15;
					}
				}
			}
			if (ReliefSmoothS > 0f)
			{
				float val = relT[i] + TimeK(ReliefSmoothS) * (num11 - relT[i]);
				num11 = Math.Min(num11, val);
			}
			relS[i] = num11;
			relOut[num3] = num4 * num11;
			relOut[num3 + 1] = y * num11;
			relOut[num3 + 2] = z * num11;
			corr[num3] += relOut[num3];
			corr[num3 + 1] += relOut[num3 + 1];
			corr[num3 + 2] += relOut[num3 + 2];
		}
	}

	private float ClearAt(float[] col, float px, float py, float pz)
	{
		float num = float.MaxValue;
		for (int i = 0; i < nAct; i++)
		{
			int num2 = act[i];
			if (num2 >= curColCount)
			{
				continue;
			}
			int num3 = 6 * num2;
			float num4 = Math.Max(0f, Math.Max(colBox[num3] - px, px - colBox[num3 + 3]));
			float num5 = Math.Max(0f, Math.Max(colBox[num3 + 1] - py, py - colBox[num3 + 4]));
			float num6 = Math.Max(0f, Math.Max(colBox[num3 + 2] - pz, pz - colBox[num3 + 5]));
			if (!(num4 * num4 + num5 * num5 + num6 * num6 >= num * num))
			{
				Closest(col, num2, px, py, pz, out var qx, out var qy, out var qz);
				float num7 = (float)Math.Sqrt((px - qx) * (px - qx) + (py - qy) * (py - qy) + (pz - qz) * (pz - qz)) - col[14 * num2 + 13];
				if (num7 < num)
				{
					num = num7;
				}
			}
		}
		return num;
	}

	private void TangentRelax(SbV3[] S, SbV3[] SN)
	{
		int num = nSkin;
		if (trD == null || trD.Length != 3 * num)
		{
			trD = new float[3 * num];
			trP = new float[3 * num];
		}
		for (int i = 0; i < TangentRelaxPasses; i++)
		{
			for (int j = 0; j < num; j++)
			{
				int num2 = 3 * j;
				trP[num2] = S[j].x + bs[num2] + corr[num2];
				trP[num2 + 1] = S[j].y + bs[num2 + 1] + corr[num2 + 1];
				trP[num2 + 2] = S[j].z + bs[num2 + 2] + corr[num2 + 2];
			}
			for (int k = 0; k < num; k++)
			{
				int num3 = 3 * k;
				int num4 = skinStart[k];
				int num5 = skinStart[k + 1];
				trD[num3] = (trD[num3 + 1] = (trD[num3 + 2] = 0f));
				if (skinCube[k] < 0 || num5 == num4 || fade[k] <= 0f)
				{
					continue;
				}
				float num6 = 0f;
				float num7 = 0f;
				float num8 = 0f;
				for (int l = num4; l < num5; l++)
				{
					int num9 = skinNbr[l];
					int num10 = 3 * num9;
					float num11 = trP[num10] - trP[num3];
					float num12 = trP[num10 + 1] - trP[num3 + 1];
					float num13 = trP[num10 + 2] - trP[num3 + 2];
					float num14 = (float)Math.Sqrt(num11 * num11 + num12 * num12 + num13 * num13);
					float num15 = S[num9].x - S[k].x;
					float num16 = S[num9].y - S[k].y;
					float num17 = S[num9].z - S[k].z;
					float num18 = (float)Math.Sqrt(num15 * num15 + num16 * num16 + num17 * num17);
					if (!(num14 >= num18) && !(num14 < 1E-09f))
					{
						float num19 = 0.5f * (num14 - num18) / num14;
						num6 += num11 * num19;
						num7 += num12 * num19;
						num8 += num13 * num19;
					}
				}
				float num20 = SN[k].x;
				float y = SN[k].y;
				float z = SN[k].z;
				float num21 = num6 * num20 + num7 * y + num8 * z;
				float num22 = TangentRelaxK * fade[k] / (float)(num5 - num4);
				trD[num3] = (num6 - num21 * num20) * num22;
				trD[num3 + 1] = (num7 - num21 * y) * num22;
				trD[num3 + 2] = (num8 - num21 * z) * num22;
			}
			for (int m = 0; m < 3 * num; m++)
			{
				corr[m] += trD[m];
				NipOut[m] += trD[m];
			}
		}
	}

	private void FillGaps(SbV3[] SN)
	{
		int num = nSkin;
		if (gfP == null || gfP.Length != num)
		{
			gfP = new float[num];
			gfD = new float[num];
		}
		for (int i = 0; i < num; i++)
		{
			int num2 = 3 * i;
			gfP[i] = ((skinCube[i] < 0) ? 0f : (0f - ((bs[num2] + corr[num2]) * SN[i].x + (bs[num2 + 1] + corr[num2 + 1]) * SN[i].y + (bs[num2 + 2] + corr[num2 + 2]) * SN[i].z)));
		}
		for (int j = 0; j < num; j++)
		{
			float num3 = gfP[j];
			for (int k = skinStart[j]; k < skinStart[j + 1]; k++)
			{
				num3 = Math.Max(num3, gfP[skinNbr[k]]);
			}
			gfD[j] = num3;
		}
		for (int l = 0; l < num; l++)
		{
			if (skinCube[l] >= 0 && !Pressed[l] && !fineFixed[l] && skinStart[l + 1] != skinStart[l])
			{
				float num4 = gfD[l];
				for (int m = skinStart[l]; m < skinStart[l + 1]; m++)
				{
					num4 = Math.Min(num4, gfD[skinNbr[m]]);
				}
				float num5 = GapFill * fade[l] * (num4 - gfP[l]);
				if (!(num5 <= 0f))
				{
					int num6 = 3 * l;
					corr[num6] -= num5 * SN[l].x;
					corr[num6 + 1] -= num5 * SN[l].y;
					corr[num6 + 2] -= num5 * SN[l].z;
				}
			}
		}
	}

	private void PostBend(SbV3[] S, SbV3[] SN, float[] col, int[] key, float clear)
	{
		int num = nSkin;
		if (bendU == null || bendU.Length != 3 * num)
		{
			bendU = new float[3 * num];
			bendT = new float[3 * num];
		}
		if (pbBefore == null || pbBefore.Length != 3 * num)
		{
			pbBefore = new float[3 * num];
		}
		for (int i = 0; i < 3 * num; i++)
		{
			pbBefore[i] = bs[i] + corr[i];
			bendU[i] = pbBefore[i];
		}
		for (int j = 0; j < 2 * PostBendPasses; j++)
		{
			float num2 = (((j & 1) == 0) ? BendK : BendMu);
			for (int k = 0; k < num; k++)
			{
				int num3 = 3 * k;
				int num4 = skinStart[k];
				int num5 = skinStart[k + 1];
				if (skinCube[k] < 0 || num5 == num4)
				{
					bendT[num3] = bendU[num3];
					bendT[num3 + 1] = bendU[num3 + 1];
					bendT[num3 + 2] = bendU[num3 + 2];
					continue;
				}
				float num6 = 0f;
				float num7 = 0f;
				float num8 = 0f;
				for (int l = num4; l < num5; l++)
				{
					int num9 = 3 * skinNbr[l];
					num6 += bendU[num9];
					num7 += bendU[num9 + 1];
					num8 += bendU[num9 + 2];
				}
				float num10 = 1f / (float)(num5 - num4);
				float num11 = num2 * fade[k] * ((Pressed[k] || fineFixed[k]) ? PostBendK : 1f);
				bendT[num3] = bendU[num3] + num11 * (num6 * num10 - bendU[num3]);
				bendT[num3 + 1] = bendU[num3 + 1] + num11 * (num7 * num10 - bendU[num3 + 1]);
				bendT[num3 + 2] = bendU[num3 + 2] + num11 * (num8 * num10 - bendU[num3 + 2]);
			}
			float[] array = bendU;
			bendU = bendT;
			bendT = array;
		}
		for (int m = 0; m < 3 * num; m++)
		{
			corr[m] = bendU[m] - bs[m];
		}
		if (nPair > 0 && FinalIters > 0)
		{
			float num12 = FineM * units1;
			FinalProject(S, SN, col, key, clear, num12, num12 * num12);
		}
		for (int n = 0; n < PostWallPasses; n++)
		{
			for (int num13 = 0; num13 < num; num13++)
			{
				int num14 = 3 * num13;
				int num15 = skinStart[num13];
				int num16 = skinStart[num13 + 1];
				bendT[num14] = (bendT[num14 + 1] = (bendT[num14 + 2] = 0f));
				if (skinCube[num13] >= 0 && num16 != num15 && !Pressed[num13] && !fineFixed[num13])
				{
					float num17 = 0f;
					float num18 = 0f;
					float num19 = 0f;
					for (int num20 = num15; num20 < num16; num20++)
					{
						int num21 = 3 * skinNbr[num20];
						num17 += bs[num21] + corr[num21];
						num18 += bs[num21 + 1] + corr[num21 + 1];
						num19 += bs[num21 + 2] + corr[num21 + 2];
					}
					float num22 = 1f / (float)(num16 - num15);
					float num23 = num17 * num22 - bs[num14] - corr[num14];
					float num24 = num18 * num22 - bs[num14 + 1] - corr[num14 + 1];
					float num25 = num19 * num22 - bs[num14 + 2] - corr[num14 + 2];
					float num26 = num23 * SN[num13].x + num24 * SN[num13].y + num25 * SN[num13].z;
					if (!(num26 >= 0f))
					{
						float num27 = PostWallK * fade[num13];
						bendT[num14] = num27 * num26 * SN[num13].x;
						bendT[num14 + 1] = num27 * num26 * SN[num13].y;
						bendT[num14 + 2] = num27 * num26 * SN[num13].z;
					}
				}
			}
			for (int num28 = 0; num28 < 3 * num; num28++)
			{
				corr[num28] += bendT[num28];
			}
		}
		if (NipOut == null || NipOut.Length != 3 * num)
		{
			NipOut = new float[3 * num];
		}
		for (int num29 = 0; num29 < 3 * num; num29++)
		{
			NipOut[num29] += bs[num29] + corr[num29] - pbBefore[num29];
		}
	}

	private int PlateCg(double[] x, double[] b, double a4, double bb, out double res, int iters)
	{
		int num = nSkin;
		PlateApply(x, plQ, a4);
		double num2 = 0.0;
		double num3 = 0.0;
		for (int i = 0; i < num; i++)
		{
			int num4 = 3 * i;
			if (plFix[i])
			{
				for (int j = 0; j < 3; j++)
				{
					plR[num4 + j] = (plZ[num4 + j] = (plP[num4 + j] = 0.0));
				}
				continue;
			}
			double num5 = 1.0 / plDg[i];
			for (int k = 0; k < 3; k++)
			{
				double num6 = b[num4 + k] - plQ[num4 + k];
				plR[num4 + k] = num6;
				plZ[num4 + k] = num6 * num5;
				plP[num4 + k] = plZ[num4 + k];
				num2 += num6 * plZ[num4 + k];
				num3 += num6 * num6;
			}
		}
		int l = 0;
		double num7 = (double)PlateTol * (double)PlateTol * Math.Max(bb, 1E-30);
		for (; l < iters; l++)
		{
			if (!(num3 > num7))
			{
				break;
			}
			PlateApply(plP, plQ, a4);
			double num8 = 0.0;
			for (int m = 0; m < 3 * num; m++)
			{
				num8 += plP[m] * plQ[m];
			}
			if (num8 <= 1E-300)
			{
				break;
			}
			double num9 = num2 / num8;
			double num10 = 0.0;
			num3 = 0.0;
			for (int n = 0; n < num; n++)
			{
				int num11 = 3 * n;
				if (!plFix[n])
				{
					double num12 = 1.0 / plDg[n];
					for (int num13 = 0; num13 < 3; num13++)
					{
						x[num11 + num13] += num9 * plP[num11 + num13];
						double num14 = plR[num11 + num13] - num9 * plQ[num11 + num13];
						plR[num11 + num13] = num14;
						plZ[num11 + num13] = num14 * num12;
						num10 += num14 * plZ[num11 + num13];
						num3 += num14 * num14;
					}
				}
			}
			double num15 = num10 / Math.Max(num2, 1E-300);
			num2 = num10;
			for (int num16 = 0; num16 < 3 * num; num16++)
			{
				plP[num16] = plZ[num16] + num15 * plP[num16];
			}
		}
		res = Math.Sqrt(num3 / Math.Max(bb, 1E-30));
		return l;
	}

	private void PlateApply(double[] x, double[] y, double a4)
	{
		int num = nSkin;
		for (int i = 0; i < num; i++)
		{
			int num2 = 3 * i;
			double num3 = 0.0;
			double num4 = 0.0;
			double num5 = 0.0;
			for (int j = skinStart[i]; j < skinStart[i + 1]; j++)
			{
				int num6 = 3 * skinNbr[j];
				double num7 = plW[j];
				num3 += num7 * (x[num2] - x[num6]);
				num4 += num7 * (x[num2 + 1] - x[num6 + 1]);
				num5 += num7 * (x[num2 + 2] - x[num6 + 2]);
			}
			double num8 = plS2[i] / plM[i];
			plT[num2] = num3 * num8;
			plT[num2 + 1] = num4 * num8;
			plT[num2 + 2] = num5 * num8;
		}
		for (int k = 0; k < num; k++)
		{
			int num9 = 3 * k;
			if (plFix[k])
			{
				y[num9] = (y[num9 + 1] = (y[num9 + 2] = 0.0));
				continue;
			}
			double num10 = 0.0;
			double num11 = 0.0;
			double num12 = 0.0;
			for (int l = skinStart[k]; l < skinStart[k + 1]; l++)
			{
				int num13 = 3 * skinNbr[l];
				double num14 = plW[l];
				num10 += num14 * (plT[num9] - plT[num13]);
				num11 += num14 * (plT[num9 + 1] - plT[num13 + 1]);
				num12 += num14 * (plT[num9 + 2] - plT[num13 + 2]);
			}
			if (plHN != null)
			{
				double num15 = plHN[num9];
				double num16 = plHN[num9 + 1];
				double num17 = plHN[num9 + 2];
				double num18 = plC[k] * (num15 * x[num9] + num16 * x[num9 + 1] + num17 * x[num9 + 2]);
				double num19 = plM[k];
				y[num9] = num19 * x[num9] + num18 * num15 + a4 * num10;
				y[num9 + 1] = num19 * x[num9 + 1] + num18 * num16 + a4 * num11;
				y[num9 + 2] = num19 * x[num9 + 2] + num18 * num17 + a4 * num12;
			}
			else
			{
				double num20 = plM[k] + plC[k];
				y[num9] = num20 * x[num9] + a4 * num10;
				y[num9 + 1] = num20 * x[num9 + 1] + a4 * num11;
				y[num9 + 2] = num20 * x[num9 + 2] + a4 * num12;
			}
		}
	}

	private void Plate(SbV3[] S, SbV3[] SN, float[] col, int[] key, float clear)
	{
		int num = nSkin;
		if (plW == null)
		{
			return;
		}
		long timestamp = Stopwatch.GetTimestamp();
		if (plM == null || plM.Length != num)
		{
			plM = new double[num];
			plC = new double[num];
			plFix = new bool[num];
			plDg = new double[num];
			plS2 = new double[num];
			plE = new double[3 * num];
			plEV = new double[3 * num];
			plB = new double[3 * num];
			plR = new double[3 * num];
			plZ = new double[3 * num];
			plP = new double[3 * num];
			plQ = new double[3 * num];
			plT = new double[3 * num];
			double num2 = 0.0;
			for (int i = 0; i < num; i++)
			{
				num2 += (double)skinArea[i];
			}
			num2 = Math.Max(1E-30, num2 / (double)Math.Max(1, num));
			for (int j = 0; j < num; j++)
			{
				plM[j] = Math.Max(0.05, (double)skinArea[j] / num2);
			}
			plAreaM2 = num2 / ((double)bpm * (double)bpm);
		}
		if (pbBefore == null || pbBefore.Length != 3 * num)
		{
			pbBefore = new float[3 * num];
		}
		for (int k = 0; k < 3 * num; k++)
		{
			pbBefore[k] = bs[k] + corr[k];
		}
		double num3 = Math.Pow(PlateM, 4.0) / (plAreaM2 * plAreaM2);
		for (int l = 0; l < num; l++)
		{
			plS2[l] = 1.0;
		}
		if (PlateFingerM > 0f && PlateFingerM < PlateM)
		{
			float num4 = PlateFingerInM * units1;
			float num5 = Math.Max(num4 + 1E-06f * units1, PlateFingerOutM * units1);
			float num6 = PlateFingerR * units1;
			double num7 = PlateFingerM / PlateM * (PlateFingerM / PlateM);
			for (int m = 0; m < nPair; m++)
			{
				int num8 = pairS[m];
				int num9 = pairC[m];
				if (!sHave[num8] || col[14 * num9] != 0f || col[14 * num9 + 13] > num6)
				{
					continue;
				}
				int num10 = 3 * num8;
				float num11 = 0f;
				float num12 = 0f;
				float num13 = 0f;
				for (int n = 0; n < 3; n++)
				{
					float num14 = sampW[num10 + n];
					if (num14 != 0f)
					{
						int num15 = sampV[num10 + n];
						int num16 = 3 * num15;
						num11 += num14 * (S[num15].x + bs[num16] + corr[num16]);
						num12 += num14 * (S[num15].y + bs[num16 + 1] + corr[num16 + 1]);
						num13 += num14 * (S[num15].z + bs[num16 + 2] + corr[num16 + 2]);
					}
				}
				Closest(col, num9, num11, num12, num13, out var qx, out var qy, out var qz);
				float num17 = (float)Math.Sqrt((num11 - qx) * (num11 - qx) + (num12 - qy) * (num12 - qy) + (num13 - qz) * (num13 - qz)) - col[14 * num9 + 13];
				float num18 = Clamp01((num5 - num17) / (num5 - num4));
				if (num18 <= 0f)
				{
					continue;
				}
				num18 = num18 * num18 * (3f - 2f * num18);
				double num19 = 1.0 - (1.0 - num7) * (double)num18;
				num19 *= num19;
				for (int num20 = 0; num20 < 3; num20++)
				{
					if (sampW[num10 + num20] != 0f)
					{
						int num21 = sampV[num10 + num20];
						if (num19 < plS2[num21])
						{
							plS2[num21] = num19;
						}
					}
				}
			}
		}
		for (int num22 = 0; num22 < num; num22++)
		{
			plC[num22] = 0.0;
			plFix[num22] = skinCube[num22] < 0 || !sHave[num22] || fade[num22] < 0.01f || (PlateHoldSeam && NoLift != null && num22 < NoLift.Length && NoLift[num22]);
		}
		if (PlateHoldK > 0f && PlateHoldPressed)
		{
			if (plH == null || plH.Length != num)
			{
				plH = new double[num];
				plH2 = new double[num];
			}
			for (int num23 = 0; num23 < num; num23++)
			{
				plH[num23] = ((Pressed[num23] || fineFixed[num23]) ? 1 : 0);
			}
			for (int num24 = 0; num24 < PlateHoldRings; num24++)
			{
				for (int num25 = 0; num25 < num; num25++)
				{
					double num26 = plH[num25];
					for (int num27 = skinStart[num25]; num27 < skinStart[num25 + 1]; num27++)
					{
						double num28 = 0.5 * plH[skinNbr[num27]];
						if (num28 > num26)
						{
							num26 = num28;
						}
					}
					plH2[num25] = num26;
				}
				double[] array = plH;
				plH = plH2;
				plH2 = array;
			}
			for (int num29 = 0; num29 < num; num29++)
			{
				plC[num29] = (double)PlateHoldK * plH[num29] * plM[num29];
			}
		}
		else if (PlateHoldK > 0f)
		{
			float num30 = PlateHoldInM * units1;
			float num31 = Math.Max(num30 + 1E-06f * units1, PlateHoldOutM * units1);
			for (int num32 = 0; num32 < nPair; num32++)
			{
				int num33 = pairS[num32];
				int num34 = pairC[num32];
				if (!sHave[num33])
				{
					continue;
				}
				int num35 = 3 * num33;
				float num36 = 0f;
				float num37 = 0f;
				float num38 = 0f;
				for (int num39 = 0; num39 < 3; num39++)
				{
					float num40 = sampW[num35 + num39];
					if (num40 != 0f)
					{
						int num41 = sampV[num35 + num39];
						int num42 = 3 * num41;
						num36 += num40 * (S[num41].x + bs[num42] + corr[num42]);
						num37 += num40 * (S[num41].y + bs[num42 + 1] + corr[num42 + 1]);
						num38 += num40 * (S[num41].z + bs[num42 + 2] + corr[num42 + 2]);
					}
				}
				Closest(col, num34, num36, num37, num38, out var qx2, out var qy2, out var qz2);
				float num43 = (float)Math.Sqrt((num36 - qx2) * (num36 - qx2) + (num37 - qy2) * (num37 - qy2) + (num38 - qz2) * (num38 - qz2)) - col[14 * num34 + 13];
				float num44 = Clamp01((num31 - num43) / (num31 - num30));
				if (num44 <= 0f)
				{
					continue;
				}
				num44 = num44 * num44 * (3f - 2f * num44);
				for (int num45 = 0; num45 < 3; num45++)
				{
					if (sampW[num35 + num45] != 0f)
					{
						int num46 = sampV[num35 + num45];
						double num47 = PlateHoldK * num44;
						if (num47 > plC[num46])
						{
							plC[num46] = num47;
						}
					}
				}
			}
			for (int num48 = 0; num48 < num; num48++)
			{
				plC[num48] *= plM[num48];
			}
		}
		if (PlateHoldNormal)
		{
			if (plHN == null || plHN.Length != 3 * num)
			{
				plHN = new double[3 * num];
			}
			for (int num49 = 0; num49 < num; num49++)
			{
				plHN[3 * num49] = SN[num49].x;
				plHN[3 * num49 + 1] = SN[num49].y;
				plHN[3 * num49 + 2] = SN[num49].z;
			}
		}
		else
		{
			plHN = null;
		}
		for (int num50 = 0; num50 < num; num50++)
		{
			int num51 = 3 * num50;
			double num52 = 0.0;
			double num53 = 0.0;
			double num54 = 0.0;
			for (int num55 = skinStart[num50]; num55 < skinStart[num50 + 1]; num55++)
			{
				int num56 = 3 * skinNbr[num55];
				double num57 = plW[num55];
				num52 += num57 * (double)(pbBefore[num51] - pbBefore[num56]);
				num53 += num57 * (double)(pbBefore[num51 + 1] - pbBefore[num56 + 1]);
				num54 += num57 * (double)(pbBefore[num51 + 2] - pbBefore[num56 + 2]);
			}
			double num58 = plS2[num50] / plM[num50];
			plT[num51] = num52 * num58;
			plT[num51 + 1] = num53 * num58;
			plT[num51 + 2] = num54 * num58;
		}
		double num59 = 0.0;
		for (int num60 = 0; num60 < num; num60++)
		{
			int num61 = 3 * num60;
			if (plFix[num60])
			{
				plB[num61] = (plB[num61 + 1] = (plB[num61 + 2] = 0.0));
				plE[num61] = (plE[num61 + 1] = (plE[num61 + 2] = 0.0));
				continue;
			}
			double num62 = 0.0;
			double num63 = 0.0;
			double num64 = 0.0;
			double num65 = 0.0;
			double num66 = 0.0;
			for (int num67 = skinStart[num60]; num67 < skinStart[num60 + 1]; num67++)
			{
				int num68 = 3 * skinNbr[num67];
				double num69 = plW[num67];
				num65 += num69;
				num66 += num69 * num69 * plS2[skinNbr[num67]] / plM[skinNbr[num67]];
				num62 += num69 * (plT[num61] - plT[num68]);
				num63 += num69 * (plT[num61 + 1] - plT[num68 + 1]);
				num64 += num69 * (plT[num61 + 2] - plT[num68 + 2]);
			}
			plB[num61] = (0.0 - num3) * num62;
			plB[num61 + 1] = (0.0 - num3) * num63;
			plB[num61 + 2] = (0.0 - num3) * num64;
			num59 += plB[num61] * plB[num61] + plB[num61 + 1] * plB[num61 + 1] + plB[num61 + 2] * plB[num61 + 2];
			plDg[num60] = Math.Max(1E-09, plM[num60] + plC[num60] + num3 * (num65 * num65 * plS2[num60] / plM[num60] + num66));
		}
		double num70;
		int num71 = PlateCg(plE, plB, num3, num59, out num70, PlateIters);
		if (PlateVolume > 0f)
		{
			double num72 = 0.0;
			double num73 = 0.0;
			for (int num74 = 0; num74 < num; num74++)
			{
				if (!plFix[num74])
				{
					int num75 = 3 * num74;
					double num76 = SN[num74].x;
					double num77 = SN[num74].y;
					double num78 = SN[num74].z;
					double num79 = (double)pbBefore[num75] * num76 + (double)pbBefore[num75 + 1] * num77 + (double)pbBefore[num75 + 2] * num78;
					num72 += plM[num74] * num79;
					num73 += plM[num74] * (num79 + plE[num75] * num76 + plE[num75 + 1] * num77 + plE[num75 + 2] * num78);
				}
			}
			double num80 = ((num72 < 0.0) ? ((double)(1f - PlateVolume) * num72) : num72);
			double num81 = Math.Max(0.0, num80 - num73);
			plNeed += (double)TimeK(PlateVolumeS) * (num81 - plNeed);
			num81 = plNeed;
			if (num81 > 0.0)
			{
				if (plY == null || plY.Length != 3 * num)
				{
					plY = new double[3 * num];
					plYB = new double[3 * num];
				}
				double num82 = 0.0;
				if (PlateVolumeNear > 0f)
				{
					if (plG == null || plG.Length != num)
					{
						plG = new double[num];
						plG2 = new double[num];
					}
					double num83 = 0.0;
					double num84 = 0.0;
					for (int num85 = 0; num85 < num; num85++)
					{
						int num86 = 3 * num85;
						double num87 = 0f - (pbBefore[num86] * SN[num85].x + pbBefore[num86 + 1] * SN[num85].y + pbBefore[num86 + 2] * SN[num85].z);
						plG[num85] = ((num87 > 0.0) ? (num87 * plM[num85]) : 0.0);
					}
					for (int num88 = 0; num88 < PlateNearPasses; num88++)
					{
						for (int num89 = 0; num89 < num; num89++)
						{
							int num90 = skinStart[num89];
							int num91 = skinStart[num89 + 1];
							if (num91 == num90)
							{
								plG2[num89] = plG[num89];
								continue;
							}
							double num92 = 0.0;
							for (int num93 = num90; num93 < num91; num93++)
							{
								num92 += plG[skinNbr[num93]];
							}
							plG2[num89] = 0.5 * plG[num89] + 0.5 * num92 / (double)(num91 - num90);
						}
						double[] array2 = plG;
						plG = plG2;
						plG2 = array2;
					}
					for (int num94 = 0; num94 < num; num94++)
					{
						if (!plFix[num94])
						{
							num83 += plG[num94] * (double)fade[num94];
							num84 += plM[num94] * (double)fade[num94];
						}
					}
					double num95 = ((num83 > 1E-30) ? ((double)PlateVolumeNear * num84 / num83) : 0.0);
					double num96 = ((num83 > 1E-30) ? (1f - PlateVolumeNear) : 1f);
					for (int num97 = 0; num97 < num; num97++)
					{
						plG2[num97] = (num96 * plM[num97] + num95 * plG[num97]) * (double)fade[num97];
					}
				}
				for (int num98 = 0; num98 < num; num98++)
				{
					int num99 = 3 * num98;
					if (plFix[num98])
					{
						plYB[num99] = (plYB[num99 + 1] = (plYB[num99 + 2] = 0.0));
						plY[num99] = (plY[num99 + 1] = (plY[num99 + 2] = 0.0));
						continue;
					}
					double num100 = ((PlateVolumeNear > 0f) ? plG2[num98] : (plM[num98] * (double)fade[num98]));
					plYB[num99] = num100 * (double)SN[num98].x;
					plYB[num99 + 1] = num100 * (double)SN[num98].y;
					plYB[num99 + 2] = num100 * (double)SN[num98].z;
					num82 += plYB[num99] * plYB[num99] + plYB[num99 + 1] * plYB[num99 + 1] + plYB[num99 + 2] * plYB[num99 + 2];
				}
				num71 += PlateCg(plY, plYB, num3, num82, out var _, PlateVolumeIters);
				double num102 = 0.0;
				for (int num103 = 0; num103 < num; num103++)
				{
					if (!plFix[num103])
					{
						int num104 = 3 * num103;
						num102 += plM[num103] * (plY[num104] * (double)SN[num103].x + plY[num104 + 1] * (double)SN[num103].y + plY[num104 + 2] * (double)SN[num103].z);
					}
				}
				if (num102 > 1E-30)
				{
					double num105 = num81 / num102;
					for (int num106 = 0; num106 < 3 * num; num106++)
					{
						plEV[num106] = num105 * plY[num106];
					}
				}
			}
			else
			{
				Array.Clear(plEV, 0, plEV.Length);
			}
		}
		for (int num107 = 0; num107 < num; num107++)
		{
			if (!plFix[num107])
			{
				int num108 = 3 * num107;
				corr[num108] += (float)(plE[num108] + plEV[num108]);
				corr[num108 + 1] += (float)(plE[num108 + 1] + plEV[num108 + 1]);
				corr[num108 + 2] += (float)(plE[num108 + 2] + plEV[num108 + 2]);
			}
		}
		if (PlateProject && nPair > 0 && FinalIters > 0)
		{
			float num109 = FineM * units1;
			FinalProject(S, SN, col, key, clear, num109, num109 * num109);
		}
		if (NipOut == null || NipOut.Length != 3 * num)
		{
			NipOut = new float[3 * num];
		}
		for (int num110 = 0; num110 < 3 * num; num110++)
		{
			NipOut[num110] += bs[num110] + corr[num110] - pbBefore[num110];
		}
		PlateMs += (double)(Stopwatch.GetTimestamp() - timestamp) * 1000.0 / (double)Stopwatch.Frequency;
	}

	private void WrapApply(double[] x, double[] y, double a4)
	{
		int num = nSkin;
		if (fnOn)
		{
			int[] array = skinStart;
			int[] array2 = skinNbr;
			double[] array3 = plW;
			double[] array4 = wrT;
			int[] array5 = fnR1;
			int[] array6 = fnU;
			double[] array7 = fnSw;
			double[] array8 = fnS2M;
			double[] array9 = fnKm;
			for (int i = 0; i < fnR1n; i++)
			{
				int num2 = array5[i];
				double num3 = 0.0;
				int num4 = array[num2 + 1];
				for (int j = array[num2]; j < num4; j++)
				{
					num3 += array3[j] * x[array2[j]];
				}
				array4[num2] = (array7[num2] * x[num2] - num3) * array8[num2];
			}
			for (int k = 0; k < fnUn; k++)
			{
				int num5 = array6[k];
				double num6 = 0.0;
				int num7 = array[num5 + 1];
				for (int l = array[num5]; l < num7; l++)
				{
					num6 += array3[l] * array4[array2[l]];
				}
				y[num5] = array9[num5] * x[num5] + a4 * (array7[num5] * array4[num5] - num6);
			}
			return;
		}
		for (int m = 0; m < num; m++)
		{
			double num8 = 0.0;
			for (int n = skinStart[m]; n < skinStart[m + 1]; n++)
			{
				num8 += plW[n] * (x[m] - x[skinNbr[n]]);
			}
			wrT[m] = num8 * wrS2[m] / wrM[m];
		}
		for (int num9 = 0; num9 < num; num9++)
		{
			double num10 = 0.0;
			for (int num11 = skinStart[num9]; num11 < skinStart[num9 + 1]; num11++)
			{
				num10 += plW[num11] * (wrT[num9] - wrT[skinNbr[num11]]);
			}
			y[num9] = ((double)(WrapK + ((wrPenOn && wrPen[num9]) ? WrapPenalty : 0f)) + ((wrPenOn && wrAdhOn) ? wrAdh[num9] : 0.0)) * wrM[num9] * x[num9] + a4 * num10;
		}
	}

	private int WrapCg(double[] w, double[] b, double a4, int iters)
	{
		if (fnOn)
		{
			return WrapCgFine(w, b, a4, iters);
		}
		if (ParWrap)
		{
			return WrapCgPar(w, b, a4, iters);
		}
		int num = nSkin;
		WrapApply(w, wrQ, a4);
		double num2 = 0.0;
		double num3 = 0.0;
		double num4 = 0.0;
		for (int i = 0; i < num; i++)
		{
			if (!wrUnk[i])
			{
				wrR[i] = (wrZ[i] = (wrP[i] = 0.0));
				continue;
			}
			double num5 = b[i] - wrQ[i];
			wrR[i] = num5;
			wrZ[i] = num5 / wrDg[i];
			wrP[i] = wrZ[i];
			num2 += num5 * wrZ[i];
			num3 += num5 * num5;
			num4 += b[i] * b[i];
		}
		int j = 0;
		double num6 = (double)WrapTol * (double)WrapTol * Math.Max(num4, num3) + 1E-300;
		for (; j < iters; j++)
		{
			if (!(num3 > num6))
			{
				break;
			}
			WrapApply(wrP, wrQ, a4);
			double num7 = 0.0;
			for (int k = 0; k < num; k++)
			{
				if (wrUnk[k])
				{
					num7 += wrP[k] * wrQ[k];
				}
			}
			if (num7 <= 1E-300)
			{
				break;
			}
			double num8 = num2 / num7;
			double num9 = 0.0;
			num3 = 0.0;
			for (int l = 0; l < num; l++)
			{
				if (wrUnk[l])
				{
					w[l] += num8 * wrP[l];
					double num10 = wrR[l] - num8 * wrQ[l];
					wrR[l] = num10;
					wrZ[l] = num10 / wrDg[l];
					num9 += num10 * wrZ[l];
					num3 += num10 * num10;
				}
			}
			double num11 = num9 / Math.Max(num2, 1E-300);
			num2 = num9;
			for (int m = 0; m < num; m++)
			{
				if (wrUnk[m])
				{
					wrP[m] = wrZ[m] + num11 * wrP[m];
				}
			}
		}
		return j;
	}

	private void CgSetup()
	{
		cgT = delegate(int a, int b, int w)
		{
			double[] array5 = cgX;
			for (int n = a; n < b; n++)
			{
				double num15 = 0.0;
				for (int num16 = skinStart[n]; num16 < skinStart[n + 1]; num16++)
				{
					num15 += plW[num16] * (array5[n] - array5[skinNbr[num16]]);
				}
				wrT[n] = num15 * wrS2[n] / wrM[n];
			}
		};
		cgYb = delegate(int a, int b, int w)
		{
			double[] array3 = cgX;
			double[] array4 = cgY;
			double num12 = 0.0;
			double num13 = cgA4;
			for (int l = a; l < b; l++)
			{
				double num14 = 0.0;
				for (int m = skinStart[l]; m < skinStart[l + 1]; m++)
				{
					num14 += plW[m] * (wrT[l] - wrT[skinNbr[m]]);
				}
				array4[l] = ((double)(WrapK + ((wrPenOn && wrPen[l]) ? WrapPenalty : 0f)) + ((wrPenOn && wrAdhOn) ? wrAdh[l] : 0.0)) * wrM[l] * array3[l] + num13 * num14;
				if (wrUnk[l])
				{
					num12 += array3[l] * array4[l];
				}
			}
			cgPart[4 * (a / cgSz)] = num12;
		};
		cgInit = delegate(int a, int b, int w)
		{
			double num7 = 0.0;
			double num8 = 0.0;
			double num9 = 0.0;
			double[] array2 = cgBv;
			for (int k = a; k < b; k++)
			{
				if (!wrUnk[k])
				{
					wrR[k] = (wrZ[k] = (wrP[k] = 0.0));
				}
				else
				{
					double num10 = array2[k] - wrQ[k];
					wrR[k] = num10;
					wrZ[k] = num10 / wrDg[k];
					wrP[k] = wrZ[k];
					num7 += num10 * wrZ[k];
					num8 += num10 * num10;
					num9 += array2[k] * array2[k];
				}
			}
			int num11 = 4 * (a / cgSz);
			cgPart[num11] = num7;
			cgPart[num11 + 1] = num8;
			cgPart[num11 + 2] = num9;
		};
		cgUpd = delegate(int a, int b, int w)
		{
			double num2 = 0.0;
			double num3 = 0.0;
			double num4 = cgAl;
			double[] array = cgWv;
			for (int j = a; j < b; j++)
			{
				if (wrUnk[j])
				{
					array[j] += num4 * wrP[j];
					double num5 = wrR[j] - num4 * wrQ[j];
					wrR[j] = num5;
					wrZ[j] = num5 / wrDg[j];
					num2 += num5 * wrZ[j];
					num3 += num5 * num5;
				}
			}
			int num6 = 4 * (a / cgSz);
			cgPart[num6] = num2;
			cgPart[num6 + 1] = num3;
		};
		cgPu = delegate(int a, int b, int w)
		{
			double num = cgBe;
			for (int i = a; i < b; i++)
			{
				if (wrUnk[i])
				{
					wrP[i] = wrZ[i] + num * wrP[i];
				}
			}
		};
	}

	private double CgSum(int k, int nc)
	{
		double num = 0.0;
		for (int i = 0; i < nc; i++)
		{
			num += cgPart[4 * i + k];
		}
		return num;
	}

	private int WrapCgPar(double[] w, double[] b, double a4, int iters)
	{
		int num = nSkin;
		if (cgT == null)
		{
			CgSetup();
		}
		int num2 = Math.Max(16, ParWrapChunk);
		int num3 = (num + num2 - 1) / num2;
		cgSz = num2;
		if (cgPart == null || cgPart.Length < 4 * num3)
		{
			cgPart = new double[4 * num3];
		}
		SbContactPar p = SbContactPar.Take();
		try
		{
			cgA4 = a4;
			cgBv = b;
			cgWv = w;
			cgX = w;
			cgY = wrQ;
			SbContactPar.For(p, 0, num, num2, cgT);
			SbContactPar.For(p, 0, num, num2, cgYb);
			SbContactPar.For(p, 0, num, num2, cgInit);
			double num4 = CgSum(0, num3);
			double num5 = CgSum(1, num3);
			double val = CgSum(2, num3);
			int i = 0;
			double num6 = (double)WrapTol * (double)WrapTol * Math.Max(val, num5) + 1E-300;
			for (; i < iters; i++)
			{
				if (!(num5 > num6))
				{
					break;
				}
				cgX = wrP;
				cgY = wrQ;
				SbContactPar.For(p, 0, num, num2, cgT);
				SbContactPar.For(p, 0, num, num2, cgYb);
				double num7 = CgSum(0, num3);
				if (num7 <= 1E-300)
				{
					break;
				}
				cgAl = num4 / num7;
				SbContactPar.For(p, 0, num, num2, cgUpd);
				double num8 = CgSum(0, num3);
				num5 = CgSum(1, num3);
				cgBe = num8 / Math.Max(num4, 1E-300);
				num4 = num8;
				SbContactPar.For(p, 0, num, num2, cgPu);
			}
			return i;
		}
		finally
		{
			SbContactPar.Give(p);
			cgX = (cgY = (cgBv = (cgWv = null)));
		}
	}

	private int BkPush(int b, int node, int ne)
	{
		if (ne >= fnBkNode.Length)
		{
			Array.Resize(ref fnBkNode, 2 * fnBkNode.Length);
			Array.Resize(ref fnBkNext, fnBkNode.Length);
		}
		fnBkNode[ne] = node;
		fnBkNext[ne] = fnBkHead[b];
		fnBkHead[b] = ne;
		return ne + 1;
	}

	internal bool StepFine(SbV3[] S, SbV3[] SN, bool[] have, float[] col, int colCount, float dt, float units, SbV3[] disp)
	{
		units1 = units;
		curColCount = colCount;
		if (dt > 1E-05f)
		{
			stepDt = dt;
		}
		return StepWrap(S, SN, have, col, colCount, units, disp);
	}

	private void FineBins(SbV3[] S, SbV3[] N, bool[] have, int colCount, float up, float down)
	{
		int num = nSkin;
		int num2 = Math.Max(1, FineBinGrid);
		if (fbBin == null || fbBin.Length != num)
		{
			float num3 = float.MaxValue;
			float num4 = float.MaxValue;
			float num5 = float.MaxValue;
			float num6 = float.MinValue;
			float num7 = float.MinValue;
			float num8 = float.MinValue;
			for (int i = 0; i < num; i++)
			{
				SbV3 sbV = S[i];
				if (sbV.x < num3)
				{
					num3 = sbV.x;
				}
				if (sbV.x > num6)
				{
					num6 = sbV.x;
				}
				if (sbV.y < num4)
				{
					num4 = sbV.y;
				}
				if (sbV.y > num7)
				{
					num7 = sbV.y;
				}
				if (sbV.z < num5)
				{
					num5 = sbV.z;
				}
				if (sbV.z > num8)
				{
					num8 = sbV.z;
				}
			}
			fbBin = new int[num];
			fbBins = num2 * num2 * num2;
			fbCnt = new int[fbBins];
			fbBox = new float[6 * fbBins];
			float num9 = (float)num2 / Math.Max(1E-09f, num6 - num3);
			float num10 = (float)num2 / Math.Max(1E-09f, num7 - num4);
			float num11 = (float)num2 / Math.Max(1E-09f, num8 - num5);
			for (int j = 0; j < num; j++)
			{
				SbV3 sbV2 = S[j];
				int num12 = Math.Min(num2 - 1, (int)((sbV2.x - num3) * num9));
				int num13 = Math.Min(num2 - 1, (int)((sbV2.y - num4) * num10));
				int num14 = Math.Min(num2 - 1, (int)((sbV2.z - num5) * num11));
				fbBin[j] = (num12 * num2 + num13) * num2 + num14;
			}
		}
		if (fbCol == null || fbStride < colCount)
		{
			fbStride = colCount + 8;
			fbCol = new int[fbBins * fbStride];
		}
		for (int k = 0; k < fbBins; k++)
		{
			int num15 = 6 * k;
			fbBox[num15] = (fbBox[num15 + 1] = (fbBox[num15 + 2] = float.MaxValue));
			fbBox[num15 + 3] = (fbBox[num15 + 4] = (fbBox[num15 + 5] = float.MinValue));
			fbCnt[k] = 0;
		}
		for (int l = 0; l < num; l++)
		{
			if (have[l] && !(fade[l] <= 0.01f) && Cand[l])
			{
				SbV3 sbV3 = S[l];
				SbV3 sbV4 = N[l];
				int num16 = 6 * fbBin[l];
				float val = sbV3.x + sbV4.x * up;
				float val2 = sbV3.y + sbV4.y * up;
				float val3 = sbV3.z + sbV4.z * up;
				float val4 = sbV3.x - sbV4.x * down;
				float val5 = sbV3.y - sbV4.y * down;
				float val6 = sbV3.z - sbV4.z * down;
				float num17 = Math.Min(val, val4);
				float num18 = Math.Max(val, val4);
				float num19 = Math.Min(val2, val5);
				float num20 = Math.Max(val2, val5);
				float num21 = Math.Min(val3, val6);
				float num22 = Math.Max(val3, val6);
				if (num17 < fbBox[num16])
				{
					fbBox[num16] = num17;
				}
				if (num19 < fbBox[num16 + 1])
				{
					fbBox[num16 + 1] = num19;
				}
				if (num21 < fbBox[num16 + 2])
				{
					fbBox[num16 + 2] = num21;
				}
				if (num18 > fbBox[num16 + 3])
				{
					fbBox[num16 + 3] = num18;
				}
				if (num20 > fbBox[num16 + 4])
				{
					fbBox[num16 + 4] = num20;
				}
				if (num22 > fbBox[num16 + 5])
				{
					fbBox[num16 + 5] = num22;
				}
			}
		}
		for (int m = 0; m < fbBins; m++)
		{
			int num23 = 6 * m;
			if (fbBox[num23] > fbBox[num23 + 3])
			{
				continue;
			}
			int num24 = 0;
			int num25 = m * fbStride;
			for (int n = 0; n < colCount; n++)
			{
				int num26 = 6 * n;
				if (!(fbBox[num23 + 3] < wrBox[num26]) && !(fbBox[num23] > wrBox[num26 + 3]) && !(fbBox[num23 + 4] < wrBox[num26 + 1]) && !(fbBox[num23 + 1] > wrBox[num26 + 4]) && !(fbBox[num23 + 5] < wrBox[num26 + 2]) && !(fbBox[num23 + 2] > wrBox[num26 + 5]))
				{
					fbCol[num25 + num24++] = n;
				}
			}
			fbCnt[m] = num24;
		}
	}

	private int WrapCgFine(double[] w, double[] b, double a4, int iters)
	{
		double num = 0.0;
		double num2 = 0.0;
		double num3 = 0.0;
		if (fnResid)
		{
			for (int i = 0; i < fnUn; i++)
			{
				int num4 = fnU[i];
				double num5 = wrR[num4];
				wrZ[num4] = num5 / wrDg[num4];
				wrP[num4] = wrZ[num4];
				num += num5 * wrZ[num4];
				num2 += num5 * num5;
				num3 += b[num4] * b[num4];
			}
		}
		else
		{
			WrapApply(w, wrQ, a4);
			for (int j = 0; j < fnUn; j++)
			{
				int num6 = fnU[j];
				double num7 = b[num6] - wrQ[num6];
				wrR[num6] = num7;
				wrZ[num6] = num7 / wrDg[num6];
				wrP[num6] = wrZ[num6];
				num += num7 * wrZ[num6];
				num2 += num7 * num7;
				num3 += b[num6] * b[num6];
			}
		}
		int k = 0;
		double num8 = (double)WrapTol * (double)WrapTol * Math.Max(num3, num2) + 1E-300;
		for (; k < iters; k++)
		{
			if (!(num2 > num8))
			{
				break;
			}
			WrapApply(wrP, wrQ, a4);
			double num9 = 0.0;
			for (int l = 0; l < fnUn; l++)
			{
				int num10 = fnU[l];
				num9 += wrP[num10] * wrQ[num10];
			}
			if (num9 <= 1E-300)
			{
				break;
			}
			double num11 = num / num9;
			double num12 = 0.0;
			num2 = 0.0;
			for (int m = 0; m < fnUn; m++)
			{
				int num13 = fnU[m];
				w[num13] += num11 * wrP[num13];
				double num14 = wrR[num13] - num11 * wrQ[num13];
				wrR[num13] = num14;
				wrZ[num13] = num14 / wrDg[num13];
				num12 += num14 * wrZ[num13];
				num2 += num14 * num14;
			}
			double num15 = num12 / Math.Max(num, 1E-300);
			num = num12;
			for (int n = 0; n < fnUn; n++)
			{
				int num16 = fnU[n];
				wrP[num16] = wrZ[num16] + num15 * wrP[num16];
			}
		}
		return k;
	}

	private bool StepWrap(SbV3[] S, SbV3[] SN, bool[] have, float[] col, int colCount, float units, SbV3[] disp)
	{
		int num = nSkin;
		long timestamp = Stopwatch.GetTimestamp();
		if (wrW == null || wrW.Length != num)
		{
			wrW = new double[num];
			wrO = new double[num];
			wrB = new double[num];
			wrR = new double[num];
			wrZ = new double[num];
			wrP = new double[num];
			wrQ = new double[num];
			wrT = new double[num];
			wrDg = new double[num];
			wrY = new double[num];
			wrM = new double[num];
			wrShown = new double[num];
			wrG = new double[num];
			wrG2 = new double[num];
			wrAct = new bool[num];
			wrUnk = new bool[num];
			double num2 = 0.0;
			for (int i = 0; i < num; i++)
			{
				num2 += (double)skinArea[i];
			}
			num2 = Math.Max(1E-30, num2 / (double)Math.Max(1, num));
			for (int j = 0; j < num; j++)
			{
				wrM[j] = Math.Max(0.05, (double)skinArea[j] / num2);
			}
			wrAreaM2 = num2 / ((double)bpm * (double)bpm);
			wrHave = false;
			wrNeed = 0.0;
		}
		if (Pressed == null || Pressed.Length != num)
		{
			Pressed = new bool[num];
		}
		else
		{
			Array.Clear(Pressed, 0, num);
		}
		NipOut = null;
		LiftOut = null;
		liftNow = false;
		SbV3[] array = GivenN ?? SkinNormals(S, have, SN, WrapNormalPasses);
		if (KeepForFine)
		{
			if (LastN == null || LastN.Length != num)
			{
				LastN = new SbV3[num];
			}
			Array.Copy(array, LastN, num);
		}
		float num3 = WrapClearM * units;
		float num4 = ((HoldW != null && FineMaxM > 0f) ? FineMaxM : WrapMaxM) * units;
		float num5 = WrapKneeM * units;
		float num6 = Math.Max(1E-06f, WrapBudgetM * units);
		float num7 = WrapStickM * units;
		float val = ((WrapHybrid && CoupleGap > 0f) ? Math.Max(num7, CoupleGapM * units) : num7);
		float num8 = ((WrapUnderK > 0f) ? Math.Max(num7, WrapUnderM * units) : num7);
		if (WrapAdhK > 0f)
		{
			val = Math.Max(val, WrapAdhM * units);
		}
		val = Math.Max(val, num8);
		bool flag = (WrapHybrid && (CoupleFingerKeepM > 0f || CoupleHandKeepM > 0f || CoupleWrapDepth || CoupleBox || CoupleClampAll)) || WrapFingerM > 0f || KindBend;
		if (flag && HoldW == null)
		{
			val = Math.Max(val, CoupleGapM * units);
		}
		if (flag && (wrKind == null || wrKind.Length != num))
		{
			wrKind = new byte[num];
		}
		if (wrRawO == null || wrRawO.Length != num)
		{
			wrRawO = new double[num];
		}
		if (wrGapO == null || wrGapO.Length != num)
		{
			wrGapO = new double[num];
		}
		if (wrSticky == null || wrSticky.Length != num)
		{
			wrSticky = new bool[num];
		}
		if (wrStickAge == null || wrStickAge.Length != num)
		{
			wrStickAge = new float[num];
			for (int k = 0; k < num; k++)
			{
				wrStickAge[k] = 1E+09f;
			}
		}
		float num9 = ((warm < WarmFrames) ? ((float)warm / (float)WarmFrames) : 1f);
		if (warm < WarmFrames && (colCount > 0 || Surface != null))
		{
			warm++;
		}
		if (Surface == null)
		{
			if (wrBox == null || wrBox.Length < 6 * colCount)
			{
				wrBox = new float[6 * colCount + 24];
			}
			for (int l = 0; l < colCount; l++)
			{
				int num10 = 14 * l;
				int num11 = ((col[num10] == 0f) ? 2 : 4);
				float num12 = col[num10 + 13] + num3;
				float num13 = float.MaxValue;
				float num14 = float.MaxValue;
				float num15 = float.MaxValue;
				float num16 = float.MinValue;
				float num17 = float.MinValue;
				float num18 = float.MinValue;
				for (int m = 0; m < num11; m++)
				{
					float num19 = col[num10 + 1 + 3 * m];
					float num20 = col[num10 + 2 + 3 * m];
					float num21 = col[num10 + 3 + 3 * m];
					if (num19 < num13)
					{
						num13 = num19;
					}
					if (num19 > num16)
					{
						num16 = num19;
					}
					if (num20 < num14)
					{
						num14 = num20;
					}
					if (num20 > num17)
					{
						num17 = num20;
					}
					if (num21 < num15)
					{
						num15 = num21;
					}
					if (num21 > num18)
					{
						num18 = num21;
					}
				}
				wrBox[6 * l] = num13 - num12;
				wrBox[6 * l + 1] = num14 - num12;
				wrBox[6 * l + 2] = num15 - num12;
				wrBox[6 * l + 3] = num16 + num12;
				wrBox[6 * l + 4] = num17 + num12;
				wrBox[6 * l + 5] = num18 + num12;
			}
		}
		long num22 = ((HoldW != null) ? Stopwatch.GetTimestamp() : 0);
		int num23 = 0;
		double num24 = Math.Pow((WrapMOver > 0f) ? WrapMOver : WrapM, 4.0) / (wrAreaM2 * wrAreaM2);
		bool flag2 = Cand != null && Surface == null && colCount > 0;
		if (flag2)
		{
			FineBins(S, array, have, colCount, val + num3, num4);
		}
		long num25 = ((HoldW != null) ? Stopwatch.GetTimestamp() : 0);
		int num26 = 0;
		for (int n = 0; n < num; n++)
		{
			double num27 = ((WrapStickM > 0f) ? double.NegativeInfinity : 0.0);
			byte b = 0;
			if (have[n] && fade[n] > 0.01f && (Cand == null || Cand[n]))
			{
				num26++;
				SbV3 p = S[n];
				if (Surface != null)
				{
					if (Surface.Ray(p, array[n], num4, units, num3 + val, out var depth, out var num28, out var _, out var _, out var _, out var share) && depth + num3 > 0f - val)
					{
						num27 = ((depth + num3 > 0f) ? ((depth + num3) * num28 * share) : (depth + num3));
					}
				}
				else
				{
					float val2 = p.x - array[n].x * num4;
					float val3 = p.y - array[n].y * num4;
					float val4 = p.z - array[n].z * num4;
					float val5 = p.x + array[n].x * (val + num3);
					float val6 = p.y + array[n].y * (val + num3);
					float val7 = p.z + array[n].z * (val + num3);
					float num29 = Math.Min(val5, val2);
					float num30 = Math.Max(val5, val2);
					float num31 = Math.Min(val6, val3);
					float num32 = Math.Max(val6, val3);
					float num33 = Math.Min(val7, val4);
					float num34 = Math.Max(val7, val4);
					int num35 = (flag2 ? (fbBin[n] * fbStride) : 0);
					int num36 = (flag2 ? fbCnt[fbBin[n]] : colCount);
					for (int num37 = 0; num37 < num36; num37++)
					{
						int num38 = (flag2 ? fbCol[num35 + num37] : num37);
						int num39 = 6 * num38;
						if (num30 < wrBox[num39] || num29 > wrBox[num39 + 3] || num32 < wrBox[num39 + 1] || num31 > wrBox[num39 + 4] || num34 < wrBox[num39 + 2] || num33 > wrBox[num39 + 5])
						{
							continue;
						}
						float num40 = col[14 * num38 + 13] + num3;
						float tin = 0f;
						float tout;
						if (col[14 * num38] == 0f)
						{
							if (!CapsuleSpan(col, num38, p.x, p.y, p.z, 0f - array[n].x, 0f - array[n].y, 0f - array[n].z, num40, out tin, out tout) || tout < 0f - val - num3)
							{
								continue;
							}
						}
						else
						{
							tout = (flag2 ? SlabExit(col, num38, p.x, p.y, p.z, 0f - array[n].x, 0f - array[n].y, 0f - array[n].z, 0f - val - num3, num4, num40) : LineExit(col, num38, p.x, p.y, p.z, 0f - array[n].x, 0f - array[n].y, 0f - array[n].z, 0f - val - num3, num4, num40));
						}
						if (tout <= 0f - val || tout > num4 || float.IsInfinity(tout))
						{
							continue;
						}
						float num41 = 1f;
						float num42;
						if (col[14 * num38] == 0f)
						{
							num42 = tin;
						}
						else
						{
							Closest(col, num38, p.x, p.y, p.z, out var qx, out var qy, out var qz);
							num42 = (float)Math.Sqrt((p.x - qx) * (p.x - qx) + (p.y - qy) * (p.y - qy) + (p.z - qz) * (p.z - qz)) - num40;
						}
						if (num42 > WrapEntryM * units)
						{
							float num43 = Clamp01((num42 - WrapEntryM * units) / (WrapPassM * units));
							num41 = 1f - num43 * num43 * (3f - 2f * num43);
							if (num41 <= 0f)
							{
								continue;
							}
						}
						float num44 = ((tout > 0f) ? (tout * num41) : tout);
						if ((double)num44 > num27)
						{
							num27 = num44;
							b = (byte)((col[14 * num38] == 0f && col[14 * num38 + 13] <= CoupleFingerR * units) ? 1u : ((col[14 * num38] == 0f && col[14 * num38 + 13] > CoupleArmR * units) ? 3u : 2u));
						}
					}
				}
				wrRawO[n] = ((num27 > 0.0) ? (num27 * (double)num9) : 0.0);
				if (num27 > 0.0)
				{
					num27 *= (double)num9;
					float num45 = num5;
					if (WrapThickK > 0f && thick != null && n < thick.Length)
					{
						num45 = Math.Min(num45, WrapThickK * thick[n] * units);
					}
					if (num27 > (double)num45)
					{
						num27 = (double)num45 + (double)num6 * Math.Tanh((num27 - (double)num45) / (double)num6);
					}
					num27 *= (double)fade[n];
				}
			}
			wrGapO[n] = ((have[n] && fade[n] > 0.01f) ? num27 : double.NegativeInfinity);
			if (flag)
			{
				wrKind[n] = b;
			}
			if (!have[n] || !(fade[n] > 0.01f))
			{
				wrRawO[n] = 0.0;
			}
			if (num27 < 0.0 && num27 <= (double)(0f - num8))
			{
				num27 = ((WrapStickM > 0f) ? double.NegativeInfinity : 0.0);
			}
			if (wrNear == null || wrNear.Length != num)
			{
				wrNear = new bool[num];
			}
			wrNear[n] = WrapVolumeClearM > 0f && num27 > (double)((0f - WrapVolumeClearM) * units) && !double.IsNegativeInfinity(num27) && (num27 > 0.0 || WrapStickM >= WrapVolumeClearM);
			if (double.IsNegativeInfinity(num27) && !WrapBound)
			{
				num27 = 0.0;
			}
			bool flag3 = num27 < 0.0 && !double.IsNegativeInfinity(num27) && wrStickAge != null && wrStickAge[n] < WrapStickS;
			if (num27 < 0.0 && !flag3 && !WrapBound)
			{
				num27 = 0.0;
			}
			if (wrSticky == null || wrSticky.Length != num)
			{
				wrSticky = new bool[num];
			}
			wrSticky[n] = flag3;
			wrO[n] = num27;
			if (num27 > 0.0)
			{
				num23++;
			}
		}
		if (HoldW != null)
		{
			FineSt[6] += (double)(Stopwatch.GetTimestamp() - num25) * 1000.0 / (double)Stopwatch.Frequency;
			FineSt[7] += num26;
		}
		if (WrapSlope > 0f && WrapSlopePasses > 0)
		{
			if (wrG == null || wrG.Length != num)
			{
				wrG = new double[num];
				wrG2 = new double[num];
			}
			float num46 = WrapSlope * units;
			for (int num47 = 0; num47 < WrapSlopePasses; num47++)
			{
				for (int num48 = 0; num48 < num; num48++)
				{
					double num49 = wrO[num48];
					if (have[num48] && fade[num48] > 0.01f)
					{
						for (int num50 = skinStart[num48]; num50 < skinStart[num48 + 1]; num50++)
						{
							double num51 = wrO[skinNbr[num50]] - (double)(num46 * edgeLen[num50]);
							if (num51 > num49)
							{
								num49 = num51;
							}
						}
					}
					wrG[num48] = num49;
				}
				for (int num52 = 0; num52 < num; num52++)
				{
					wrO[num52] = wrG[num52];
				}
			}
			num23 = 0;
			for (int num53 = 0; num53 < num; num53++)
			{
				if (wrO[num53] > 0.0)
				{
					num23++;
				}
			}
		}
		if (WrapNippleFree && nipIdx != null)
		{
			if (wrNip == null || wrNip.Length != num)
			{
				wrNip = new bool[num];
			}
			for (int num54 = 0; num54 < nipIdx.Length; num54++)
			{
				if (nipW[num54] > 0.3f)
				{
					int num55 = nipIdx[num54];
					wrNip[num55] = true;
					if (wrO[num55] > 0.0)
					{
						num23--;
					}
					if (WrapBound)
					{
						wrO[num55] = double.NegativeInfinity;
						wrSticky[num55] = false;
					}
					else if (wrO[num55] > 0.0)
					{
						wrO[num55] = 0.0;
					}
				}
			}
		}
		if (wrS2 == null || wrS2.Length != num)
		{
			wrS2 = new double[num];
		}
		for (int num56 = 0; num56 < num; num56++)
		{
			wrS2[num56] = 1.0;
		}
		if (WrapFingerM > 0f && wrKind != null && !KindBend)
		{
			double num57 = -0.003 * (double)units;
			double num58 = WrapShallowM * units;
			for (int num59 = 0; num59 < num; num59++)
			{
				wrG[num59] = (((wrKind[num59] == 1 && wrGapO[num59] > num57) || (num58 > 0.0 && wrGapO[num59] > num57 && wrRawO[num59] < num58)) ? 1 : 0);
			}
			for (int num60 = 0; num60 < WrapFingerPasses; num60++)
			{
				for (int num61 = 0; num61 < num; num61++)
				{
					double num62 = wrG[num61];
					for (int num63 = skinStart[num61]; num63 < skinStart[num61 + 1]; num63++)
					{
						num62 = Math.Max(num62, 0.75 * wrG[skinNbr[num63]]);
					}
					wrG2[num61] = num62;
				}
				double[] array2 = wrG;
				wrG = wrG2;
				wrG2 = array2;
			}
			double num64 = WrapFingerM / WrapM;
			double num65 = num64 * num64 * num64 * num64;
			for (int num66 = 0; num66 < num; num66++)
			{
				wrS2[num66] = 1.0 + wrG[num66] * (num65 - 1.0);
			}
		}
		if (WrapDeepK > 0f)
		{
			for (int num67 = 0; num67 < num; num67++)
			{
				wrG[num67] = Math.Max(0.0, wrO[num67]);
			}
			for (int num68 = 0; num68 < WrapDeepPasses; num68++)
			{
				for (int num69 = 0; num69 < num; num69++)
				{
					int num70 = skinStart[num69];
					int num71 = skinStart[num69 + 1];
					double num72 = wrG[num69];
					for (int num73 = num70; num73 < num71; num73++)
					{
						num72 = Math.Max(num72, 0.85 * wrG[skinNbr[num73]]);
					}
					wrG2[num69] = num72;
				}
				double[] array3 = wrG;
				wrG = wrG2;
				wrG2 = array3;
			}
			double num74 = WrapM * units;
			for (int num75 = 0; num75 < num; num75++)
			{
				double num76 = Math.Max(num74, (double)WrapDeepK * wrG[num75]) / num74;
				wrS2[num75] = num76 * num76 * num76 * num76;
			}
		}
		long num77 = ((HoldW != null) ? Stopwatch.GetTimestamp() : 0);
		fnOn = HoldW != null;
		if (fnOn)
		{
			if (FineHoldNipple && fnNip == null && nipIdx != null)
			{
				fnNip = new bool[num];
				for (int num78 = 0; num78 < nipIdx.Length; num78++)
				{
					if (nipW[num78] > 0.3f)
					{
						fnNip[nipIdx[num78]] = true;
					}
				}
			}
			if (fnMark == null || fnMark.Length != num)
			{
				fnMark = new bool[num];
				fnMark2 = new bool[num];
				fnU = new int[num];
				fnR1 = new int[num];
				fnDist = new int[num];
				fnQ = new int[num];
			}
			int num79 = (KindBend ? (FineBendRings + 1) : 0);
			int num80 = ((FinePalmRings < 0) ? FineRings : Math.Min(FineRings, FinePalmRings));
			int num81 = FineRings + num79;
			int num82 = 0;
			if (fnBkHead == null || fnBkHead.Length < num81 + 1)
			{
				fnBkHead = new int[num81 + 1];
			}
			if (fnBkNode == null || fnBkNode.Length < 2 * num)
			{
				fnBkNode = new int[2 * num];
				fnBkNext = new int[2 * num];
			}
			for (int num83 = 0; num83 <= num81; num83++)
			{
				fnBkHead[num83] = -1;
			}
			int ne = 0;
			for (int num84 = 0; num84 < num; num84++)
			{
				fnDist[num84] = -1;
				fnMark[num84] = false;
				fnMark2[num84] = false;
			}
			for (int num85 = 0; num85 < num; num85++)
			{
				if (wrO[num85] > 0.0 && (!FineFingersOnly || wrKind == null || wrKind[num85] == 1))
				{
					int num86 = ((wrKind != null && wrKind[num85] != 1) ? num80 : FineRings) + num79;
					fnDist[num85] = num86;
					ne = BkPush(num86, num85, ne);
				}
			}
			for (int num87 = num81; num87 >= 1; num87--)
			{
				for (int num88 = fnBkHead[num87]; num88 >= 0; num88 = fnBkNext[num88])
				{
					int num89 = fnBkNode[num88];
					if (fnDist[num89] == num87)
					{
						for (int num90 = skinStart[num89]; num90 < skinStart[num89 + 1]; num90++)
						{
							int num91 = skinNbr[num90];
							if (fnDist[num91] < num87 - 1)
							{
								fnDist[num91] = num87 - 1;
								ne = BkPush(num87 - 1, num91, ne);
							}
						}
					}
				}
			}
			for (int num92 = 0; num92 < num; num92++)
			{
				if (fnDist[num92] >= 0)
				{
					fnQ[num82++] = num92;
				}
			}
			fnUn = 0;
			for (int num93 = 0; num93 < num82; num93++)
			{
				int num94 = fnQ[num93];
				if (fnDist[num94] >= num79 && (!FineHoldNipple || fnNip == null || !fnNip[num94]))
				{
					fnMark[num94] = true;
					if (have[num94] && fade[num94] > 0.01f)
					{
						fnU[fnUn++] = num94;
					}
				}
			}
			fnR1n = 0;
			for (int num95 = 0; num95 < fnUn; num95++)
			{
				int num96 = fnU[num95];
				if (!fnMark2[num96])
				{
					fnMark2[num96] = true;
					fnR1[fnR1n++] = num96;
				}
				for (int num97 = skinStart[num96]; num97 < skinStart[num96 + 1]; num97++)
				{
					int num98 = skinNbr[num97];
					if (!fnMark2[num98])
					{
						fnMark2[num98] = true;
						fnR1[fnR1n++] = num98;
					}
				}
			}
			for (int num99 = 0; num99 < num; num99++)
			{
				wrP[num99] = 0.0;
				wrR[num99] = 0.0;
				wrZ[num99] = 0.0;
			}
			if (fnSw == null || fnSw.Length != num)
			{
				fnSw = new double[num];
				fnS2M = new double[num];
				fnKm = new double[num];
				for (int num100 = 0; num100 < num; num100++)
				{
					double num101 = 0.0;
					for (int num102 = skinStart[num100]; num102 < skinStart[num100 + 1]; num102++)
					{
						num101 += plW[num102];
					}
					fnSw[num100] = num101;
				}
			}
			if (KindBend && wrKind != null)
			{
				if (kbF == null || kbF.Length != num)
				{
					kbF = new double[num];
					kbP = new double[num];
				}
				double num103 = 0.002 * (double)units;
				if (kbD == null || kbD.Length != num)
				{
					kbD = new int[num];
					kbQ = new int[num];
					kbDep = new double[num];
				}
				for (int num104 = 0; num104 < num82; num104++)
				{
					kbDep[fnQ[num104]] = 0.0;
				}
				for (int num105 = 1; num105 <= 2; num105++)
				{
					double[] array4 = ((num105 == 1) ? kbF : kbP);
					int num106 = 0;
					for (int num107 = 0; num107 < num82; num107++)
					{
						int num108 = fnQ[num107];
						array4[num108] = 0.0;
						kbD[num108] = -1;
						if (!double.IsInfinity(wrGapO[num108]) && wrGapO[num108] > 0.0 - num103 && ((num105 == 1) ? (wrKind[num108] == 1) : (wrKind[num108] >= 2)))
						{
							kbD[num108] = 0;
							kbQ[num106++] = num108;
							if (num105 == 1)
							{
								kbDep[num108] = Math.Max(0.0, wrRawO[num108]);
							}
						}
					}
					for (int num109 = 0; num109 < num106; num109++)
					{
						int num110 = kbQ[num109];
						int num111 = kbD[num110];
						array4[num110] = ((num111 < Pow8.Length) ? Pow8[num111] : Math.Pow(0.8, num111));
						if (num111 >= FineBendRings)
						{
							continue;
						}
						for (int num112 = skinStart[num110]; num112 < skinStart[num110 + 1]; num112++)
						{
							int num113 = skinNbr[num112];
							if (fnDist[num113] >= 0 && kbD[num113] < 0)
							{
								kbD[num113] = num111 + 1;
								kbQ[num106++] = num113;
								if (num105 == 1)
								{
									kbDep[num113] = kbDep[num110];
								}
							}
						}
					}
				}
				double num114 = ((WrapMOver > 0f) ? WrapMOver : WrapM);
				double num115 = ((FineOpenM > 0f) ? FineOpenM : WrapM);
				double num116 = 0.05;
				for (int num117 = 0; num117 < num82; num117++)
				{
					int num118 = fnQ[num117];
					double num119 = ((FineDeepK > 0f) ? Math.Min(FinePalmM, (double)FineFingerM + (double)FineDeepK * Math.Max(0.0, kbDep[num118] / (double)units - (double)FineDeepFromM)) : ((double)FineFingerM));
					double num120 = (kbF[num118] * num119 + kbP[num118] * (double)FinePalmM + num116 * num115) / (kbF[num118] + kbP[num118] + num116) / num114;
					wrS2[num118] = num120 * num120 * num120 * num120;
				}
				double num121 = num115 / num114;
				double num122 = num121 * num121 * num121 * num121;
				for (int num123 = 0; num123 < num; num123++)
				{
					if (fnDist[num123] < 0)
					{
						wrS2[num123] = num122;
					}
				}
			}
			for (int num124 = 0; num124 < fnR1n; num124++)
			{
				int num125 = fnR1[num124];
				fnS2M[num125] = wrS2[num125] / wrM[num125];
			}
		}
		for (int num126 = 0; num126 < num; num126++)
		{
			if (!have[num126] || fade[num126] <= 0.01f)
			{
				wrW[num126] = 0.0;
				wrUnk[num126] = false;
				wrAct[num126] = false;
				continue;
			}
			if (fnOn && !fnMark[num126])
			{
				wrW[num126] = HoldW[num126];
				wrUnk[num126] = false;
				wrAct[num126] = false;
				continue;
			}
			if (!wrHave)
			{
				wrW[num126] = 0.0;
			}
			wrAct[num126] = (wrO[num126] > 0.0 && (wrAct[num126] || wrW[num126] <= wrO[num126])) || wrSticky[num126];
			if (wrAct[num126])
			{
				wrW[num126] = wrO[num126];
			}
			wrUnk[num126] = !wrAct[num126];
			double num127 = 0.0;
			double num128 = 0.0;
			for (int num129 = skinStart[num126]; num129 < skinStart[num126 + 1]; num129++)
			{
				num127 += plW[num129];
				num128 += plW[num129] * plW[num129] * wrS2[skinNbr[num129]] / wrM[skinNbr[num129]];
			}
			wrDg[num126] = Math.Max(1E-09, (double)WrapK * wrM[num126] + num24 * (num127 * num127 * wrS2[num126] / wrM[num126] + num128));
			wrB[num126] = 0.0;
		}
		long num130 = ((HoldW != null) ? Stopwatch.GetTimestamp() : 0);
		int num131 = 0;
		if (num23 > 0 || wrHave)
		{
			if (WrapPenalty > 0f)
			{
				if (wrPen == null || wrPen.Length != num)
				{
					wrPen = new bool[num];
				}
				wrPenOn = true;
				for (int num132 = 0; num132 < num; num132++)
				{
					wrAct[num132] = false;
					if (!have[num132] || fade[num132] <= 0.01f)
					{
						wrUnk[num132] = false;
						wrW[num132] = 0.0;
					}
					else if (fnOn && !fnMark[num132])
					{
						wrUnk[num132] = false;
						wrW[num132] = HoldW[num132];
					}
					else
					{
						wrUnk[num132] = true;
					}
				}
				bool flag4 = WrapPressure > 0f && wrHave && !fnOn;
				if (flag4)
				{
					for (int num133 = 0; num133 < num; num133++)
					{
						wrG[num133] = Math.Max(0.0, wrO[num133]) * wrM[num133];
					}
					for (int num134 = 0; num134 < WrapSpreadPasses; num134++)
					{
						for (int num135 = 0; num135 < num; num135++)
						{
							int num136 = skinStart[num135];
							int num137 = skinStart[num135 + 1];
							if (num137 == num136)
							{
								wrG2[num135] = wrG[num135];
								continue;
							}
							double num138 = 0.0;
							for (int num139 = num136; num139 < num137; num139++)
							{
								num138 += wrG[skinNbr[num139]];
							}
							wrG2[num135] = 0.5 * wrG[num135] + 0.5 * num138 / (double)(num137 - num136);
						}
						double[] array5 = wrG;
						wrG = wrG2;
						wrG2 = array5;
					}
					if (WrapPressureEven)
					{
						for (int num140 = 0; num140 < num; num140++)
						{
							wrG[num140] = wrM[num140];
						}
					}
					if (WrapUnderK > 0f)
					{
						double num141 = WrapUnderM * units;
						for (int num142 = 0; num142 < num; num142++)
						{
							if (wrO[num142] < 0.0 && wrO[num142] > 0.0 - num141)
							{
								wrG[num142] *= 1f + WrapUnderK;
							}
						}
					}
					if (WrapPressureRampM > 0f)
					{
						if (wrDist == null || wrDist.Length != num)
						{
							wrDist = new double[num];
						}
						for (int num143 = 0; num143 < num; num143++)
						{
							wrDist[num143] = ((wrO[num143] > 0.0) ? 0.0 : 1000000000.0);
						}
						for (int num144 = 0; num144 < WrapRampPasses; num144++)
						{
							for (int num145 = 0; num145 < num; num145++)
							{
								for (int num146 = skinStart[num145]; num146 < skinStart[num145 + 1]; num146++)
								{
									double num147 = wrDist[skinNbr[num146]] + (double)edgeLen[num146];
									if (num147 < wrDist[num145])
									{
										wrDist[num145] = num147;
									}
								}
							}
						}
						double num148 = ((WrapUnderRamp && WrapUnderK > 0f) ? (WrapUnderM * units) : 0f);
						for (int num149 = 0; num149 < num; num149++)
						{
							if (!(wrO[num149] < 0.0) || !(wrO[num149] > 0.0 - num148))
							{
								double num150 = Math.Min(1.0, wrDist[num149] / (double)WrapPressureRampM);
								wrG[num149] *= num150 * num150 * (3.0 - 2.0 * num150);
							}
						}
					}
					if (WrapSeamFade)
					{
						if (!wrSeamDone)
						{
							SeamWeights();
							wrSeamDone = true;
						}
						if (vrSeamW != null)
						{
							for (int num151 = 0; num151 < num; num151++)
							{
								wrG[num151] *= vrSeamW[num151];
							}
						}
					}
					double num152 = 0.0;
					for (int num153 = 0; num153 < num; num153++)
					{
						wrG[num153] = (wrUnk[num153] ? (wrG[num153] * (double)fade[num153]) : 0.0);
						num152 += wrG[num153];
					}
					wrGa = num152;
					if (num152 > 1E-30)
					{
						for (int num154 = 0; num154 < num; num154++)
						{
							wrG[num154] /= num152;
						}
					}
					else
					{
						flag4 = false;
					}
				}
				wrAdhOn = (WrapAdhK > 0f || WrapGlueK > 0f) && WrapAdh(num, have);
				if (KeepForFine)
				{
					if (LastFullH == null || LastFullH.Length != num)
					{
						LastFullH = new double[num];
					}
					for (int num155 = 0; num155 < num; num155++)
					{
						LastFullH[num155] = ((flag4 && wrUnk[num155]) ? (wrLam * wrG[num155] / ((double)WrapK * wrM[num155])) : 0.0);
					}
				}
				for (int num156 = 0; num156 < (fnOn ? FineOuter : WrapOuter); num156++)
				{
					if (fnOn)
					{
						if (num156 == 0)
						{
							if (fnBd == null || fnBd.Length != num)
							{
								fnBd = new double[num];
							}
							Array.Clear(wrPen, 0, num);
							for (int num157 = 0; num157 < fnUn; num157++)
							{
								int num158 = fnU[num157];
								double num159 = 0.0;
								double num160 = 0.0;
								for (int num161 = skinStart[num158]; num161 < skinStart[num158 + 1]; num161++)
								{
									num159 += plW[num161];
									num160 += plW[num161] * plW[num161] * wrS2[skinNbr[num161]] / wrM[skinNbr[num161]];
								}
								fnBd[num158] = num24 * (num159 * num159 * wrS2[num158] / wrM[num158] + num160);
							}
						}
						fnResid = FineResid && num156 > 0;
						for (int num162 = 0; num162 < fnUn; num162++)
						{
							int num163 = fnU[num162];
							bool flag5 = wrUnk[num163] && (wrW[num163] < wrO[num163] || (FinePenInit && num156 == 0 && wrO[num163] > 0.0 && wrW[num163] == wrO[num163]) || wrSticky[num163]);
							wrPen[num163] = flag5;
							double num164 = wrB[num163];
							double num165 = fnKm[num163];
							wrB[num163] = (flag5 ? ((double)WrapPenalty * wrM[num163] * wrO[num163]) : 0.0) - ((FullHi != null && !flag5) ? ((double)WrapK * wrM[num163] * FullHi[num163]) : 0.0) + ((wrAdhOn && wrAdh[num163] > 0.0) ? (wrAdh[num163] * wrM[num163] * wrGapO[num163]) : 0.0);
							fnKm[num163] = ((double)(WrapK + (flag5 ? WrapPenalty : 0f)) + (wrAdhOn ? wrAdh[num163] : 0.0)) * wrM[num163];
							wrDg[num163] = Math.Max(1E-09, fnKm[num163] + fnBd[num163]);
							if (fnResid)
							{
								wrR[num163] += wrB[num163] - num164 - (fnKm[num163] - num165) * wrW[num163];
							}
						}
					}
					else
					{
						for (int num166 = 0; num166 < num; num166++)
						{
							wrPen[num166] = wrUnk[num166] && (wrW[num166] < wrO[num166] || wrSticky[num166]);
							wrB[num166] = (wrPen[num166] ? ((double)WrapPenalty * wrM[num166] * wrO[num166]) : 0.0) - (flag4 ? (wrLam * wrG[num166]) : 0.0) - ((fnOn && FullHi != null && !wrPen[num166]) ? ((double)WrapK * wrM[num166] * FullHi[num166]) : 0.0) + ((wrAdhOn && wrAdh[num166] > 0.0) ? (wrAdh[num166] * wrM[num166] * wrGapO[num166]) : 0.0);
						}
						for (int num167 = 0; num167 < num; num167++)
						{
							if (wrUnk[num167])
							{
								double num168 = 0.0;
								double num169 = 0.0;
								for (int num170 = skinStart[num167]; num170 < skinStart[num167 + 1]; num170++)
								{
									num168 += plW[num170];
									num169 += plW[num170] * plW[num170] * wrS2[skinNbr[num170]] / wrM[skinNbr[num170]];
								}
								wrDg[num167] = Math.Max(1E-09, ((double)(WrapK + (wrPen[num167] ? WrapPenalty : 0f)) + (wrAdhOn ? wrAdh[num167] : 0.0)) * wrM[num167] + num24 * (num168 * num168 * wrS2[num167] / wrM[num167] + num169));
							}
						}
					}
					num131 += WrapCg(wrW, wrB, num24, fnOn ? FineIters : WrapIters);
				}
				for (int num171 = 0; num171 < num; num171++)
				{
					wrAct[num171] = wrPen[num171];
					wrB[num171] = 0.0;
				}
				wrPenOn = false;
				wrAdhOn = false;
				if (WrapPressure > 0f && !fnOn)
				{
					double num172 = 0.0;
					double num173 = 0.0;
					double num174 = ((WrapPressureCapM > 0f) ? ((double)(WrapPressureCapM * units)) : double.MaxValue);
					for (int num175 = 0; num175 < num; num175++)
					{
						num172 += wrM[num175] * wrW[num175];
						if (wrW[num175] > 0.0)
						{
							num173 += wrM[num175] * Math.Max(0.0, wrW[num175] - num174);
						}
					}
					double num176 = 0.0;
					for (int num177 = 0; num177 < num; num177++)
					{
						if (wrW[num177] > 0.0)
						{
							num176 += wrM[num177] * wrW[num177];
						}
					}
					double num178 = num173 + (double)(1f - WrapPressureShare) * (num176 - num173);
					wrLam = Math.Max(0.0, wrLam + (double)(WrapPressure * WrapK) * (num172 - num178));
					if (WrapPressureMaxM > 0f)
					{
						double num179 = 0.0;
						for (int num180 = 0; num180 < num; num180++)
						{
							if (wrUnk[num180])
							{
								num179 += wrM[num180] * (double)fade[num180];
							}
						}
						if (WrapPressureRampM > 0f && wrGa > 0.0)
						{
							num179 = Math.Min(num179, wrGa);
						}
						wrLam = Math.Min(wrLam, (double)WrapK * num179 * (double)WrapPressureMaxM * (double)units);
					}
				}
			}
			else
			{
				for (int num181 = 0; num181 < WrapOuter; num181++)
				{
					for (int num182 = 0; num182 < num; num182++)
					{
						wrUnk[num182] = !wrAct[num182] && have[num182] && fade[num182] > 0.01f;
					}
					num131 += WrapCg(wrW, wrB, num24, WrapIters);
					WrapApply(wrW, wrQ, num24);
					bool flag6 = false;
					for (int num183 = 0; num183 < num; num183++)
					{
						if (have[num183] && !(fade[num183] <= 0.01f))
						{
							if (wrAct[num183] && wrQ[num183] < 0.0)
							{
								wrAct[num183] = false;
								flag6 = true;
							}
							else if (!wrAct[num183] && wrO[num183] > 0.0 && wrW[num183] < wrO[num183])
							{
								wrAct[num183] = true;
								wrW[num183] = wrO[num183];
								flag6 = true;
							}
						}
					}
					if (!flag6)
					{
						break;
					}
				}
			}
			if (WrapVolume > 0f)
			{
				double num184 = 0.0;
				for (int num185 = 0; num185 < num; num185++)
				{
					wrG[num185] = Math.Max(0.0, wrW[num185]) * wrM[num185];
					num184 += wrG[num185];
				}
				for (int num186 = 0; num186 < WrapSpreadPasses; num186++)
				{
					for (int num187 = 0; num187 < num; num187++)
					{
						int num188 = skinStart[num187];
						int num189 = skinStart[num187 + 1];
						if (num189 == num188)
						{
							wrG2[num187] = wrG[num187];
							continue;
						}
						double num190 = 0.0;
						for (int num191 = num188; num191 < num189; num191++)
						{
							num190 += wrG[skinNbr[num191]];
						}
						wrG2[num187] = 0.5 * wrG[num187] + 0.5 * num190 / (double)(num189 - num188);
					}
					double[] array6 = wrG;
					wrG = wrG2;
					wrG2 = array6;
				}
				double num192 = 0.0;
				for (int num193 = 0; num193 < num; num193++)
				{
					wrUnk[num193] = !wrAct[num193] && have[num193] && fade[num193] > 0.01f && (wrNear == null || !wrNear[num193]);
					wrG[num193] = (wrUnk[num193] ? (wrG[num193] * (double)fade[num193]) : 0.0);
					num192 += wrG[num193];
				}
				if (!wrHave)
				{
					Array.Clear(wrY, 0, num);
				}
				for (int num194 = 0; num194 < num; num194++)
				{
					if (!wrUnk[num194])
					{
						wrY[num194] = 0.0;
					}
				}
				if (num192 > 1E-30)
				{
					for (int num195 = 0; num195 < num; num195++)
					{
						wrG[num195] /= num192;
					}
					num131 += WrapCg(wrY, wrG, num24, WrapVolumeIters);
					double num196 = 0.0;
					double num197 = 0.0;
					for (int num198 = 0; num198 < num; num198++)
					{
						num196 += wrM[num198] * wrY[num198];
						num197 += wrM[num198] * wrW[num198];
					}
					double num199 = Math.Max(0.0, (double)WrapVolume * num197);
					wrNeed += (double)TimeK(WrapVolumeS) * (num199 - wrNeed);
					if (num196 > 1E-30)
					{
						double num200 = wrNeed / num196;
						for (int num201 = 0; num201 < num; num201++)
						{
							if (wrUnk[num201])
							{
								wrB[num201] = (0.0 - num200) * wrY[num201];
							}
							else
							{
								wrB[num201] = 0.0;
							}
						}
					}
				}
			}
			wrHave = true;
		}
		else
		{
			Array.Clear(wrW, 0, num);
			Array.Clear(wrB, 0, num);
			wrNeed = 0.0;
		}
		if (WrapNippleRide && nipIdx != null && nipRing != null && nipRing.Length != 0 && nipCoreW != null)
		{
			double num202 = 0.0;
			int num203 = 0;
			int[] array7 = nipRing;
			foreach (int num205 in array7)
			{
				if (have[num205] && fade[num205] > 0.01f)
				{
					num202 += wrW[num205] + wrB[num205];
					num203++;
				}
			}
			if (num203 > 0)
			{
				double num206 = num202 / (double)num203;
				for (int num207 = 0; num207 < nipIdx.Length; num207++)
				{
					int num208 = nipIdx[num207];
					double num209 = nipCoreW[num207];
					double num210 = wrW[num208] + wrB[num208];
					double num211 = num210 + num209 * (num206 - num210);
					wrW[num208] = num211 - wrB[num208];
				}
			}
		}
		long num212 = ((HoldW != null) ? Stopwatch.GetTimestamp() : 0);
		float num213 = ((WrapReturnS > 0f) ? ((float)Math.Exp((0f - stepDt) / WrapReturnS)) : 0f);
		float num214 = 0f;
		bool flag7 = false;
		if (WrapNippleDir && nipIdx != null && nipTip >= 0 && nipTip < num)
		{
			if (wrNipN == null || wrNipN.Length != num)
			{
				wrNipN = new SbV3[num];
				wrNipOn = new bool[num];
			}
			Array.Clear(wrNipOn, 0, num);
			SbV3 sbV = array[nipTip];
			for (int num215 = 0; num215 < nipIdx.Length; num215++)
			{
				int num216 = nipIdx[num215];
				if (num216 >= 0 && num216 < num)
				{
					float num217 = Math.Max(0f, Math.Min(1f, nipW[num215]));
					SbV3 sbV2 = array[num216];
					float num218 = sbV2.x + (sbV.x - sbV2.x) * num217;
					float num219 = sbV2.y + (sbV.y - sbV2.y) * num217;
					float num220 = sbV2.z + (sbV.z - sbV2.z) * num217;
					float num221 = (float)Math.Sqrt(num218 * num218 + num219 * num219 + num220 * num220);
					if (num221 > 1E-12f)
					{
						wrNipN[num216] = new SbV3(num218 / num221, num219 / num221, num220 / num221);
						wrNipOn[num216] = true;
					}
				}
			}
		}
		for (int num222 = 0; num222 < num; num222++)
		{
			double num223 = wrW[num222] + wrB[num222];
			if (wrShown[num222] > num223 && wrShown[num222] > 0.0)
			{
				num223 += (wrShown[num222] - num223) * (double)num213;
			}
			if (!have[num222] || fade[num222] <= 0.01f)
			{
				num223 = 0.0;
			}
			wrShown[num222] = num223;
			Pressed[num222] = wrAct[num222] && wrO[num222] > 0.0;
			disp[num222] = ((wrNipOn != null && WrapNippleDir && wrNipOn[num222]) ? wrNipN[num222] : array[num222]) * (float)(0.0 - num223);
			float sqr = disp[num222].Sqr;
			if (sqr > num214)
			{
				num214 = sqr;
			}
			if (sqr > 1E-12f * units * units)
			{
				flag7 = true;
			}
		}
		if (fnOn && RimK > 0f)
		{
			RimOut(array, have, disp, units, num3);
		}
		for (int num224 = 0; num224 < num; num224++)
		{
			wrStickAge[num224] = ((wrO[num224] > 0.0) ? 0f : (wrStickAge[num224] + stepDt));
		}
		if (WrapVolumeField > 0f && nCube > 0)
		{
			double num225 = 0.0;
			for (int num226 = 0; num226 < num; num226++)
			{
				if (wrShown[num226] > 0.0)
				{
					num225 += wrM[num226] * wrShown[num226];
				}
			}
			double num227 = (double)nCube * Math.Pow(CellM, 3.0);
			DentFraction = (float)((double)WrapVolumeField * num225 * wrAreaM2 / (double)units / num227);
		}
		else
		{
			DentFraction = 0f;
		}
		if (WrapPullS > 0f)
		{
			if (wrPull == null || wrPull.Length != 3 * num)
			{
				wrPull = new float[3 * num];
				wrPullW = new float[num];
			}
			float num228 = TimeK(WrapPullS);
			for (int num229 = 0; num229 < num; num229++)
			{
				int num230 = 3 * num229;
				float num231 = (Pressed[num229] ? 1 : 0);
				wrPullW[num229] += num228 * (num231 - wrPullW[num229]);
				wrPull[num230] += num228 * (disp[num229].x - wrPull[num230]);
				wrPull[num230 + 1] += num228 * (disp[num229].y - wrPull[num230 + 1]);
				wrPull[num230 + 2] += num228 * (disp[num229].z - wrPull[num230 + 2]);
			}
		}
		else
		{
			wrPull = null;
		}
		if (CoupleGap > 0f || flag)
		{
			if (wrN == null || wrN.Length != num)
			{
				wrN = new SbV3[num];
			}
			Array.Copy(array, wrN, num);
		}
		if (CoupleBox && !fnOn)
		{
			BoxFit(S, array, have, num, units);
		}
		if ((CoupleWrapDepth || CoupleBox) && !fnOn)
		{
			if (wrSmO == null || wrSmO.Length != num)
			{
				wrSmO = new double[num];
			}
			double num232 = ((CoupleWrapS > 0f) ? TimeK(CoupleWrapS) : 1f);
			double[] array8 = wrRawO;
			if (CoupleWrapPasses > 0)
			{
				if (wrSpA == null || wrSpA.Length != num)
				{
					wrSpA = new double[num];
					wrSpB = new double[num];
				}
				Array.Copy(wrRawO, wrSpA, num);
				for (int num233 = 0; num233 < CoupleWrapPasses; num233++)
				{
					for (int num234 = 0; num234 < num; num234++)
					{
						int num235 = skinStart[num234];
						int num236 = skinStart[num234 + 1];
						if (num236 == num235)
						{
							wrSpB[num234] = wrSpA[num234];
							continue;
						}
						double num237 = 0.0;
						for (int num238 = num235; num238 < num236; num238++)
						{
							num237 += wrSpA[skinNbr[num238]];
						}
						wrSpB[num234] = 0.5 * wrSpA[num234] + 0.5 * num237 / (double)(num236 - num235);
					}
					double[] array9 = wrSpA;
					wrSpA = wrSpB;
					wrSpB = array9;
				}
				array8 = wrSpA;
			}
			for (int num239 = 0; num239 < num; num239++)
			{
				wrSmO[num239] += num232 * (array8[num239] - wrSmO[num239]);
			}
		}
		if (HoldW != null)
		{
			long timestamp2 = Stopwatch.GetTimestamp();
			double num240 = 1000.0 / (double)Stopwatch.Frequency;
			FineSt[0] += (double)(num22 - timestamp) * num240;
			FineSt[1] += (double)(num77 - num22) * num240;
			FineSt[2] += (double)(num130 - num77) * num240;
			FineSt[3] += (double)(num212 - num130) * num240;
			FineSt[4] += (double)(timestamp2 - num212) * num240;
			FineSt[5] += 1.0;
			FineLast[0] = (double)(num22 - timestamp) * num240;
			FineLast[1] = (double)(num77 - num22) * num240;
			FineLast[2] = (double)(num130 - num77) * num240;
			FineLast[3] = (double)(num212 - num130) * num240;
			FineLast[4] = (double)(timestamp2 - num212) * num240;
		}
		MaxDispMm = (float)Math.Sqrt(num214) / units * 1000f;
		WrapMs += (double)(Stopwatch.GetTimestamp() - timestamp) * 1000.0 / (double)Stopwatch.Frequency;
		if (!flag7)
		{
			return num23 > 0;
		}
		return true;
	}

	private void SkinBend(SbV3[] S, SbV3[] SN, float[] col, int[] key, float clear)
	{
		int num = nSkin;
		if (bendU == null || bendU.Length != 3 * num)
		{
			bendU = new float[3 * num];
			bendT = new float[3 * num];
		}
		for (int i = 0; i < 3 * num; i++)
		{
			bendU[i] = bs[i] + corr[i];
		}
		for (int j = 0; j < 2 * BendPasses; j++)
		{
			float num2 = (((j & 1) == 0) ? BendK : BendMu);
			for (int k = 0; k < num; k++)
			{
				int num3 = 3 * k;
				int num4 = skinStart[k];
				int num5 = skinStart[k + 1];
				if (skinCube[k] < 0 || (!BendPressed && (Pressed[k] || fineFixed[k])) || num5 == num4)
				{
					bendT[num3] = bendU[num3];
					bendT[num3 + 1] = bendU[num3 + 1];
					bendT[num3 + 2] = bendU[num3 + 2];
					continue;
				}
				float num6 = 0f;
				float num7 = 0f;
				float num8 = 0f;
				for (int l = num4; l < num5; l++)
				{
					int num9 = 3 * skinNbr[l];
					num6 += bendU[num9];
					num7 += bendU[num9 + 1];
					num8 += bendU[num9 + 2];
				}
				float num10 = 1f / (float)(num5 - num4);
				float num11 = num2 * fade[k] * ((BendPressed && (Pressed[k] || fineFixed[k])) ? BendPressedK : 1f);
				bendT[num3] = bendU[num3] + num11 * (num6 * num10 - bendU[num3]);
				bendT[num3 + 1] = bendU[num3 + 1] + num11 * (num7 * num10 - bendU[num3 + 1]);
				bendT[num3 + 2] = bendU[num3 + 2] + num11 * (num8 * num10 - bendU[num3 + 2]);
			}
			float[] array = bendU;
			bendU = bendT;
			bendT = array;
		}
		for (int m = 0; m < 3 * num; m++)
		{
			corr[m] = bendU[m] - bs[m];
		}
		if ((VolumeReturn <= 0f || BendPressed) && nPair > 0 && FinalIters > 0)
		{
			float num12 = FineM * units1;
			FinalProject(S, SN, col, key, clear, num12, num12 * num12);
		}
	}

	private void Membrane(int iters, double tol)
	{
		int num = nSkin;
		for (int i = 0; i < num; i++)
		{
			if (vrFix[i])
			{
				vrH[i] = (vrR[i] = (vrZ[i] = (vrP[i] = 0f)));
				continue;
			}
			int num2 = skinStart[i];
			int num3 = skinStart[i + 1];
			float num4 = (float)(num3 - num2) * vrH[i];
			for (int j = num2; j < num3; j++)
			{
				num4 -= vrH[skinNbr[j]];
			}
			vrR[i] = skinArea[i] - num4;
			vrZ[i] = vrR[i] / (float)(num3 - num2);
			vrP[i] = vrZ[i];
		}
		double num5 = 0.0;
		double num6 = 0.0;
		for (int k = 0; k < num; k++)
		{
			num5 += (double)(vrR[k] * vrZ[k]);
			num6 += (double)(skinArea[k] * skinArea[k]);
		}
		for (int l = 0; l < iters; l++)
		{
			if (!(num5 > tol * tol * num6))
			{
				break;
			}
			double num7 = 0.0;
			for (int m = 0; m < num; m++)
			{
				if (vrFix[m])
				{
					vrQ[m] = 0f;
					continue;
				}
				int num8 = skinStart[m];
				int num9 = skinStart[m + 1];
				float num10 = (float)(num9 - num8) * vrP[m];
				for (int n = num8; n < num9; n++)
				{
					num10 -= vrP[skinNbr[n]];
				}
				vrQ[m] = num10;
				num7 += (double)(vrP[m] * num10);
			}
			if (num7 <= 0.0)
			{
				break;
			}
			float num11 = (float)(num5 / num7);
			double num12 = 0.0;
			for (int num13 = 0; num13 < num; num13++)
			{
				if (!vrFix[num13])
				{
					vrH[num13] += num11 * vrP[num13];
					vrR[num13] -= num11 * vrQ[num13];
					vrZ[num13] = vrR[num13] / (float)(skinStart[num13 + 1] - skinStart[num13]);
					num12 += (double)(vrR[num13] * vrZ[num13]);
				}
			}
			float num14 = (float)(num12 / num5);
			num5 = num12;
			for (int num15 = 0; num15 < num; num15++)
			{
				if (!vrFix[num15])
				{
					vrP[num15] = vrZ[num15] + num14 * vrP[num15];
				}
			}
		}
	}

	private double PushVolume(SbV3[] SN)
	{
		double num = 0.0;
		for (int i = 0; i < nSkin; i++)
		{
			if (skinCube[i] >= 0)
			{
				int num2 = 3 * i;
				num += (double)(((bs[num2] + corr[num2]) * SN[i].x + (bs[num2 + 1] + corr[num2 + 1]) * SN[i].y + (bs[num2 + 2] + corr[num2 + 2]) * SN[i].z) * skinArea[i]);
			}
		}
		return num;
	}

	private void KeepVolumeDome(SbV3[] S, SbV3[] SN, float[] col, int[] key, float clear)
	{
		Stopwatch stopwatch = (Diag ? Stopwatch.StartNew() : null);
		int num = nSkin;
		SbV3[] array = (VolumeOwnNormals ? SkinNormals(S, sHave, SN, VolumeNormalPasses) : SN);
		if (!vrDome || vrH == null || vrH.Length != num)
		{
			vrH = new float[num];
			vrR = new float[num];
			vrP = new float[num];
			vrZ = new float[num];
			vrQ = new float[num];
			vrFix = new bool[num];
			for (int i = 0; i < num; i++)
			{
				vrFix[i] = skinCube[i] < 0 || fade[i] < VolumeFixFade || skinStart[i + 1] == skinStart[i] || (NoLift != null && i < NoLift.Length && NoLift[i]);
			}
			if (VolumeDomeM > 0f && dumpBorder != null)
			{
				float num2 = VolumeDomeM * bpm;
				for (int j = 0; j < num; j++)
				{
					if (vrFix[j])
					{
						vrH[j] = 0f;
						continue;
					}
					float num3 = Clamp01(dumpBorder[j] / num2);
					vrH[j] = num3 * num3 * (3f - 2f * num3);
				}
			}
			else
			{
				Membrane(4 * num, 1E-06);
			}
			vrSum = 0.0;
			for (int k = 0; k < num; k++)
			{
				if (!vrFix[k] && vrH[k] > 0f)
				{
					vrSum += vrH[k] * fade[k] * skinArea[k];
				}
			}
			vrDome = true;
			vrTarget = 0.0;
			SeamWeights();
		}
		if (stopwatch != null)
		{
			Restart(stopwatch);
		}
		double num4 = PushVolume(array);
		vrTarget += (double)TimeK(VolumeSmoothS) * (Math.Max(0.0, (0.0 - num4) * (double)VolumeReturn) - vrTarget);
		if (vrTarget <= 0.0 || vrSum <= 0.0)
		{
			return;
		}
		if (vrMask == null || vrMask.Length != num)
		{
			vrMask = new float[num];
			vrGap = new float[num];
			vrNear = new int[num];
			for (int l = 0; l < num; l++)
			{
				vrNear[l] = -1;
			}
		}
		float num5 = VolumeNearM * units1;
		float num6 = TimeK(VolumeMaskOpenS);
		double num7 = 0.0;
		if (VolumeGeoMask)
		{
			GeoDistance(VolumeNearM);
			for (int m = 0; m < num; m++)
			{
				if (vrFix[m] || vrH[m] <= 0f)
				{
					vrMask[m] = 0f;
					continue;
				}
				float num8 = Clamp01(vrDist[m] / VolumeNearM);
				vrMask[m] = num8 * num8 * (3f - 2f * num8);
				num7 += (double)(vrH[m] * fade[m] * vrMask[m] * skinArea[m]);
			}
		}
		else if (++vrMaskAge < VolumeMaskEvery && vrMaskAge > 0)
		{
			for (int n = 0; n < num; n++)
			{
				if (vrMask[n] > 0f)
				{
					num7 += (double)(vrH[n] * fade[n] * vrMask[n] * skinArea[n]);
				}
			}
		}
		else
		{
			for (int num9 = 0; num9 < num; num9++)
			{
				vrMaskAge = 0;
				if (vrFix[num9] || vrH[num9] <= 0f)
				{
					vrMask[num9] = 0f;
					vrGap[num9] = 0f;
					continue;
				}
				int num10 = 3 * num9;
				float num11 = S[num9].x + bs[num10] + corr[num10];
				float num12 = S[num9].y + bs[num10 + 1] + corr[num10 + 1];
				float num13 = S[num9].z + bs[num10 + 2] + corr[num10 + 2];
				float num14 = num5;
				int num15 = vrNear[num9];
				int num16 = -1;
				for (int num17 = -1; num17 < nAct; num17++)
				{
					if (!(num14 > 0f))
					{
						break;
					}
					int num18 = ((num17 < 0) ? num15 : act[num17]);
					if (num18 < 0 || num18 >= curColCount || (num17 >= 0 && num18 == num15))
					{
						continue;
					}
					int num19 = 6 * num18;
					float num20 = Math.Max(0f, Math.Max(colBox[num19] - num11, num11 - colBox[num19 + 3]));
					float num21 = Math.Max(0f, Math.Max(colBox[num19 + 1] - num12, num12 - colBox[num19 + 4]));
					float num22 = Math.Max(0f, Math.Max(colBox[num19 + 2] - num13, num13 - colBox[num19 + 5]));
					if (!(num20 * num20 + num21 * num21 + num22 * num22 >= num14 * num14))
					{
						float num38;
						if (col[14 * num18] != 0f && VolumeMaskSlabLine)
						{
							int num23 = 14 * num18;
							float num24 = 0.5f * (col[num23 + 1] + col[num23 + 10]);
							float num25 = 0.5f * (col[num23 + 2] + col[num23 + 11]);
							float num26 = 0.5f * (col[num23 + 3] + col[num23 + 12]);
							float num27 = 0.5f * (col[num23 + 4] + col[num23 + 7]) - num24;
							float num28 = 0.5f * (col[num23 + 5] + col[num23 + 8]) - num25;
							float num29 = 0.5f * (col[num23 + 6] + col[num23 + 9]) - num26;
							float num30 = 0.5f * (col[num23 + 1] + col[num23 + 4]) - 0.5f * (col[num23 + 10] + col[num23 + 7]);
							float num31 = 0.5f * (col[num23 + 2] + col[num23 + 5]) - 0.5f * (col[num23 + 11] + col[num23 + 8]);
							float num32 = 0.5f * (col[num23 + 3] + col[num23 + 6]) - 0.5f * (col[num23 + 12] + col[num23 + 9]);
							float num33 = num27 * num27 + num28 * num28 + num29 * num29;
							float num34 = ((num33 < 1E-18f) ? 0f : (((num11 - num24) * num27 + (num12 - num25) * num28 + (num13 - num26) * num29) / num33));
							num34 = ((num34 < 0f) ? 0f : ((num34 > 1f) ? 1f : num34));
							float num35 = num24 + num27 * num34 - num11;
							float num36 = num25 + num28 * num34 - num12;
							float num37 = num26 + num29 * num34 - num13;
							num38 = (float)Math.Sqrt(num35 * num35 + num36 * num36 + num37 * num37) - col[num23 + 13] - 0.25f * (float)Math.Sqrt(num30 * num30 + num31 * num31 + num32 * num32);
						}
						else
						{
							Closest(col, num18, num11, num12, num13, out var qx, out var qy, out var qz);
							num38 = (float)Math.Sqrt((num11 - qx) * (num11 - qx) + (num12 - qy) * (num12 - qy) + (num13 - qz) * (num13 - qz)) - col[14 * num18 + 13];
						}
						if (num38 < num14)
						{
							num14 = num38;
							num16 = num18;
						}
					}
				}
				vrNear[num9] = ((num16 >= 0) ? num16 : num15);
				float num39 = Clamp01(num14 / num5);
				float num40 = num39 * num39 * (3f - 2f * num39);
				vrMask[num9] = ((num40 <= vrMask[num9] || VolumeMaskOpenS <= 0f) ? num40 : (vrMask[num9] + num6 * (num40 - vrMask[num9])));
				vrGap[num9] = num14;
				num7 += (double)(vrH[num9] * fade[num9] * vrMask[num9] * skinArea[num9]);
			}
		}
		if (stopwatch != null)
		{
			Restart(stopwatch);
		}
		if (num7 <= 1E-12 * vrSum)
		{
			return;
		}
		double num41 = vrTarget;
		float num42 = FineM * units1;
		float num43 = VolumeMaxM * units1;
		if (vrLift == null || vrLift.Length != num)
		{
			vrLift = new float[num];
		}
		Array.Clear(vrLift, 0, num);
		liftNow = true;
		if (LiftOut == null || LiftOut.Length != 3 * num)
		{
			LiftOut = new float[3 * num];
		}
		Array.Clear(LiftOut, 0, 3 * num);
		if (vrInc == null || vrInc.Length != num)
		{
			vrInc = new float[num];
			vrTmp = new float[num];
			vrShape = new float[num];
		}
		if (VolumeMembrane)
		{
			MembraneShape();
		}
		else
		{
			for (int num44 = 0; num44 < num; num44++)
			{
				vrShape[num44] = ((vrMask[num44] > 0f) ? (vrH[num44] * fade[num44] * vrMask[num44]) : 0f);
			}
			for (int num45 = 0; num45 < VolumeBlur; num45++)
			{
				for (int num46 = 0; num46 < num; num46++)
				{
					int num47 = skinStart[num46];
					int num48 = skinStart[num46 + 1];
					if (vrFix[num46] || num48 == num47 || vrMask[num46] <= 0f)
					{
						vrTmp[num46] = 0f;
						continue;
					}
					float num49 = 0f;
					for (int num50 = num47; num50 < num48; num50++)
					{
						num49 += vrShape[skinNbr[num50]];
					}
					vrTmp[num46] = (0.5f * vrShape[num46] + 0.5f * num49 / (float)(num48 - num47)) * (VolumeBlurMask ? Math.Min(1f, vrMask[num46] * 2f) : 1f);
				}
				float[] array2 = vrShape;
				vrShape = vrTmp;
				vrTmp = array2;
			}
		}
		if (vrSeamW != null)
		{
			for (int num51 = 0; num51 < num; num51++)
			{
				vrShape[num51] *= vrSeamW[num51];
			}
		}
		if (VolumeFixTaper > 0f)
		{
			for (int num52 = 0; num52 < num; num52++)
			{
				if (!(vrShape[num52] <= 0f))
				{
					float num53 = Clamp01((fade[num52] - VolumeFixFade) / VolumeFixTaper);
					vrShape[num52] *= num53 * num53 * (3f - 2f * num53);
				}
			}
		}
		double num54 = 0.0;
		for (int num55 = 0; num55 < num; num55++)
		{
			if (vrShape[num55] > 0f)
			{
				num54 += (double)(vrShape[num55] * skinArea[num55]);
			}
		}
		if (num54 <= 1E-12 * vrSum)
		{
			return;
		}
		for (int num56 = 0; num56 < VolumePasses; num56++)
		{
			if (!(num41 > 0.0))
			{
				break;
			}
			float num57 = (float)(num41 / num54);
			for (int num58 = 0; num58 < num; num58++)
			{
				vrInc[num58] = num57 * vrShape[num58];
			}
			for (int num59 = 0; num59 < num; num59++)
			{
				if (!(vrInc[num59] <= 0f))
				{
					float num60 = vrLift[num59] + vrInc[num59];
					float num61 = ((num43 > 0f) ? (num43 * (float)Math.Tanh(num60 / num43)) : num60);
					if (VolumeGapK > 0f && !VolumeGeoMask)
					{
						float num62 = Math.Max(0f, VolumeGapK * vrGap[num59]);
						num61 = ((!(VolumeGapSoft > 0f) || !(num61 > 0f)) ? Math.Min(num61, num62) : ((num62 <= 0f) ? 0f : (num61 * num62 / (float)Math.Pow(Math.Pow(num61, VolumeGapSoft) + Math.Pow(num62, VolumeGapSoft), 1.0 / (double)VolumeGapSoft))));
					}
					float num63 = num61 - ((num43 > 0f) ? (num43 * (float)Math.Tanh(vrLift[num59] / num43)) : vrLift[num59]);
					vrLift[num59] = num60;
					int num64 = 3 * num59;
					corr[num64] += num63 * array[num59].x;
					corr[num64 + 1] += num63 * array[num59].y;
					corr[num64 + 2] += num63 * array[num59].z;
					LiftOut[num64] += num63 * array[num59].x;
					LiftOut[num64 + 1] += num63 * array[num59].y;
					LiftOut[num64 + 2] += num63 * array[num59].z;
				}
			}
			if (stopwatch != null)
			{
				Restart(stopwatch);
			}
			double num65 = PushVolume(array);
			if (nPair > 0 && FinalIters > 0)
			{
				FinalProject(S, SN, col, key, clear, num42, num42 * num42);
			}
			num41 = num65 - PushVolume(array);
			if (stopwatch != null)
			{
				Restart(stopwatch);
			}
		}
	}

	internal SbV3 CoupleOf(SbV3[] disp, int w)
	{
		SbV3 result = disp[w];
		if (NipOut != null && 3 * w + 2 < NipOut.Length)
		{
			result = new SbV3(result.x - NipOut[3 * w], result.y - NipOut[3 * w + 1], result.z - NipOut[3 * w + 2]);
		}
		if (LiftOutOfCouple && liftNow && LiftOut != null && 3 * w + 2 < LiftOut.Length)
		{
			result = new SbV3(result.x - LiftOut[3 * w], result.y - LiftOut[3 * w + 1], result.z - LiftOut[3 * w + 2]);
		}
		if (CoupleNoDrift)
		{
			result = new SbV3(result.x - latMean.x, result.y - latMean.y, result.z - latMean.z);
		}
		if (CoupleKeepM > 0f)
		{
			float num = CoupleKeepM * units1;
			float num2 = (float)Math.Sqrt(result.Sqr);
			if (num2 > 1E-09f)
			{
				result *= Math.Max(0f, num2 - num * (float)Math.Tanh(num2 / num)) / num2;
			}
		}
		if (CoupleDeepM > 0f)
		{
			float num3 = (float)Math.Sqrt(result.Sqr) / (CoupleDeepM * units1);
			result *= Math.Min(CoupleDeepMax, 1f + num3 * num3);
		}
		return result;
	}

	private static float RayEnter(float[] col, int o, float px, float py, float pz, float dx, float dy, float dz, float r, float lim)
	{
		float num = col[o + 1];
		float num2 = col[o + 2];
		float num3 = col[o + 3];
		float num4 = col[o + 4] - num;
		float num5 = col[o + 5] - num2;
		float num6 = col[o + 6] - num3;
		float num7 = num4 * num4 + num5 * num5 + num6 * num6;
		float num8 = r * r;
		float num9 = float.MaxValue;
		float num10 = px - num;
		float num11 = py - num2;
		float num12 = pz - num3;
		if (num7 > 1E-18f)
		{
			float num13 = num10 * num4 + num11 * num5 + num12 * num6;
			float num14 = dx * num4 + dy * num5 + dz * num6;
			float num15 = 1f / num7;
			float num16 = dx - num4 * num14 * num15;
			float num17 = dy - num5 * num14 * num15;
			float num18 = dz - num6 * num14 * num15;
			float num19 = num10 - num4 * num13 * num15;
			float num20 = num11 - num5 * num13 * num15;
			float num21 = num12 - num6 * num13 * num15;
			float num22 = num16 * num16 + num17 * num17 + num18 * num18;
			float num23 = 2f * (num19 * num16 + num20 * num17 + num21 * num18);
			float num24 = num19 * num19 + num20 * num20 + num21 * num21 - num8;
			if (num22 > 1E-12f)
			{
				float num25 = num23 * num23 - 4f * num22 * num24;
				if (num25 >= 0f)
				{
					float num26 = (0f - num23 - (float)Math.Sqrt(num25)) / (2f * num22);
					if (num26 >= 0f)
					{
						float num27 = (num13 + num26 * num14) * num15;
						if (num27 >= 0f && num27 <= 1f)
						{
							num9 = num26;
						}
					}
				}
			}
		}
		for (int i = 0; i < 2; i++)
		{
			float num28 = ((i == 0) ? num10 : (num10 - num4));
			float num29 = ((i == 0) ? num11 : (num11 - num5));
			float num30 = ((i == 0) ? num12 : (num12 - num6));
			float num31 = num28 * dx + num29 * dy + num30 * dz;
			float num32 = num28 * num28 + num29 * num29 + num30 * num30 - num8;
			float num33 = num31 * num31 - num32;
			if (num33 >= 0f)
			{
				float num34 = 0f - num31 - (float)Math.Sqrt(num33);
				if (num34 >= 0f && num34 < num9)
				{
					num9 = num34;
				}
			}
		}
		if (!(num9 <= lim))
		{
			return -1f;
		}
		return num9;
	}

	private SbV3 CoupleOfLattice(SbV3[] disp, int w)
	{
		return CoupleOf(disp, w);
	}

	private void RimBlur(double[] x, int passes)
	{
		int num = nSkin;
		for (int i = 0; i < passes; i++)
		{
			for (int j = 0; j < num; j++)
			{
				int num2 = skinStart[j];
				int num3 = skinStart[j + 1];
				if (num3 == num2)
				{
					rmT[j] = x[j];
					continue;
				}
				double num4 = 0.0;
				for (int k = num2; k < num3; k++)
				{
					num4 += x[skinNbr[k]];
				}
				rmT[j] = 0.5 * x[j] + 0.5 * num4 / (double)(num3 - num2);
			}
			Array.Copy(rmT, x, num);
		}
	}

	private void RimOut(SbV3[] N, bool[] have, SbV3[] disp, float units, float clear)
	{
		int num = nSkin;
		if (rmA == null || rmA.Length != num)
		{
			rmA = new double[num];
			rmB = new double[num];
			rmT = new double[num];
		}
		if (rmEdge <= 0.0)
		{
			double num2 = 0.0;
			for (int i = 0; i < edgeLen.Length; i++)
			{
				num2 += (double)edgeLen[i];
			}
			rmEdge = ((edgeLen.Length != 0) ? (num2 / (double)edgeLen.Length) : 0.004);
		}
		bool flag = false;
		for (int j = 0; j < num; j++)
		{
			double num3 = (have[j] ? Math.Max(0.0, wrShown[j]) : 0.0);
			rmA[j] = num3;
			if (num3 > 0.0)
			{
				flag = true;
			}
		}
		if (!flag)
		{
			return;
		}
		Array.Copy(rmA, rmB, num);
		int num4 = Math.Max(1, (int)Math.Round((double)(4f * RimNearM * RimNearM) / (rmEdge * rmEdge)));
		int passes = Math.Max(num4 + 1, (int)Math.Round((double)(4f * RimFarM * RimFarM) / (rmEdge * rmEdge)));
		RimBlur(rmA, num4);
		RimBlur(rmB, passes);
		double num5 = RimMaxM * units;
		double num6 = RimK;
		for (int k = 0; k < num; k++)
		{
			if (!have[k] || Cand == null || !Cand[k])
			{
				continue;
			}
			double num7 = num6 * (rmB[k] - rmA[k]);
			if (!(num7 <= 0.0))
			{
				double num8 = wrGapO[k];
				double val = (double.IsNegativeInfinity(num8) ? num5 : (wrShown[k] - num8 - (double)clear));
				num7 = Math.Min(num7, Math.Min(num5, val));
				if (!(num7 <= 0.0))
				{
					disp[k] += N[k] * (float)num7;
				}
			}
		}
	}

	private bool WrapAdh(int n, bool[] have)
	{
		if (wrAdh == null || wrAdh.Length != n)
		{
			wrAdh = new double[n];
			wrEng = new float[n];
			wrEng2 = new float[n];
		}
		for (int i = 0; i < n; i++)
		{
			wrEng[i] = ((wrO[i] > 0.0) ? 1 : 0);
		}
		for (int j = 0; j < WrapAdhPasses; j++)
		{
			for (int k = 0; k < n; k++)
			{
				float num = wrEng[k];
				for (int l = skinStart[k]; l < skinStart[k + 1]; l++)
				{
					if (wrEng[skinNbr[l]] > num)
					{
						num = wrEng[skinNbr[l]];
					}
				}
				wrEng2[k] = num;
			}
			float[] array = wrEng;
			wrEng = wrEng2;
			wrEng2 = array;
		}
		double num2 = WrapAdhM * units1;
		bool result = false;
		for (int m = 0; m < n; m++)
		{
			if (wrEng[m] > 0f)
			{
			}
			if (wrGapO[m] < 0.0 && wrGapO[m] > 0.0 - num2)
			{
			}
		}
		for (int num3 = 0; num3 < n; num3++)
		{
			double num4 = 0.0 - wrGapO[num3];
			wrAdh[num3] = 0.0;
			if (!wrUnk[num3] || wrEng[num3] <= 0f || double.IsNaN(num4) || double.IsInfinity(num4) || num4 >= num2 || (wrNip != null && wrNip[num3]))
			{
				continue;
			}
			if (num4 <= 0.0)
			{
				if (!(WrapGlueK <= 0f))
				{
					wrAdh[num3] = WrapGlueK * WrapK * fade[num3];
					result = true;
				}
			}
			else if (!(WrapAdhK <= 0f))
			{
				double num5 = 1.0 - num4 / num2;
				wrAdh[num3] = (double)(WrapAdhK * WrapK) * num5 * num5 * (double)fade[num3];
				result = true;
			}
		}
		return result;
	}

	private void BoxFit(SbV3[] S, SbV3[] N, bool[] have, int n, float units)
	{
		if (bxUse == null || bxUse.Length != n)
		{
			bxUse = new bool[n];
			bxMove = new SbV3[n];
			bxLo = new double[n];
			bxHi = new double[n];
			bxW = new double[n];
		}
		Array.Clear(bxUse, 0, n);
		double num = 0.0;
		double num2 = 0.0;
		double num3 = 0.0;
		double num4 = 0.0;
		int num5 = 0;
		for (int i = 0; i < n; i++)
		{
			bxMove[i] = default(SbV3);
			if (!have[i] || fade[i] <= 0.01f || (wrNip != null && wrNip[i]))
			{
				continue;
			}
			double num6 = ((wrSmO != null && CoupleWrapS > 0f) ? wrSmO[i] : wrRawO[i]);
			double num7 = wrGapO[i];
			if (num6 > 1E-06 * (double)units)
			{
				float num8 = wrKind[i] switch
				{
					2 => BoxHandKeepM, 
					1 => BoxFingerKeepM, 
					_ => BoxArmKeepM, 
				};
				bxHi[i] = num6 + (double)(BoxOverM * units);
				bxLo[i] = num6 - (double)(num8 * units);
			}
			else
			{
				if (!(num7 < 0.0) || !(num7 > (double)((0f - CoupleGapM) * units)) || !(wrStickAge[i] < CoupleGapS))
				{
					continue;
				}
				bxHi[i] = num7;
				bxLo[i] = double.NegativeInfinity;
			}
			bxUse[i] = true;
			bxW[i] = wrM[i] * (double)fade[i];
			num4 += bxW[i];
			num += bxW[i] * (double)S[i].x;
			num2 += bxW[i] * (double)S[i].y;
			num3 += bxW[i] * (double)S[i].z;
			num5++;
		}
		float num9 = ((BoxLeakS > 0f) ? ((float)Math.Exp((0f - stepDt) / BoxLeakS)) : 0f);
		for (int j = 0; j < 12; j++)
		{
			bxI[j] *= num9;
		}
		if (num5 == 0 || num4 <= 0.0)
		{
			Array.Clear(bxI, 0, 12);
			Array.Clear(bxPs, 0, 12);
			return;
		}
		num /= num4;
		num2 /= num4;
		num3 /= num4;
		double num10 = 0.0;
		for (int k = 0; k < n; k++)
		{
			if (bxUse[k])
			{
				double num11 = (double)S[k].x - num;
				double num12 = (double)S[k].y - num2;
				double num13 = (double)S[k].z - num3;
				num10 += bxW[k] * (num11 * num11 + num12 * num12 + num13 * num13);
			}
		}
		num10 /= num4;
		double[] array = bxP;
		Array.Clear(array, 0, 12);
		double[] array2 = bxR;
		for (int l = 0; l < BoxIters; l++)
		{
			Array.Clear(bxH, 0, 144);
			Array.Clear(bxG, 0, 12);
			bool flag = false;
			for (int m = 0; m < n; m++)
			{
				if (!bxUse[m])
				{
					continue;
				}
				double num14 = N[m].x;
				double num15 = N[m].y;
				double num16 = N[m].z;
				double num17 = (double)S[m].x - num;
				double num18 = (double)S[m].y - num2;
				double num19 = (double)S[m].z - num3;
				array2[0] = 0.0 - num14;
				array2[1] = 0.0 - num15;
				array2[2] = 0.0 - num16;
				array2[3] = (0.0 - num14) * num17;
				array2[4] = (0.0 - num14) * num18;
				array2[5] = (0.0 - num14) * num19;
				array2[6] = (0.0 - num15) * num17;
				array2[7] = (0.0 - num15) * num18;
				array2[8] = (0.0 - num15) * num19;
				array2[9] = (0.0 - num16) * num17;
				array2[10] = (0.0 - num16) * num18;
				array2[11] = (0.0 - num16) * num19;
				double num20 = 0.0;
				for (int num21 = 0; num21 < 12; num21++)
				{
					num20 += array2[num21] * array[num21];
				}
				double num22;
				if (num20 < bxLo[m])
				{
					num22 = bxLo[m];
				}
				else
				{
					if (!(num20 > bxHi[m]))
					{
						continue;
					}
					num22 = bxHi[m];
				}
				flag = true;
				double num23 = bxW[m];
				for (int num24 = 0; num24 < 12; num24++)
				{
					double num25 = num23 * array2[num24];
					bxG[num24] += num25 * num22;
					for (int num26 = num24; num26 < 12; num26++)
					{
						bxH[12 * num24 + num26] += num25 * array2[num26];
					}
				}
			}
			if (!flag)
			{
				break;
			}
			for (int num27 = 0; num27 < 12; num27++)
			{
				for (int num28 = 0; num28 < num27; num28++)
				{
					bxH[12 * num27 + num28] = bxH[12 * num28 + num27];
				}
			}
			double num29 = 1E-06 * num4;
			double num30 = (double)BoxRidge * num4 * num10 / 3.0;
			for (int num31 = 0; num31 < 3; num31++)
			{
				bxH[13 * num31] += num29;
			}
			for (int num32 = 3; num32 < 12; num32++)
			{
				bxH[13 * num32] += num30;
			}
			if (!Solve12(bxH, bxG, array))
			{
				Array.Clear(array, 0, 12);
				break;
			}
		}
		double num33 = ((BoxSmoothS > 0f) ? (1.0 - Math.Exp((0f - stepDt) / BoxSmoothS)) : 1.0);
		double[] array3 = bxQ;
		array3[3] = array[3];
		array3[4] = array[4];
		array3[5] = array[5];
		array3[6] = array[6];
		array3[7] = array[7];
		array3[8] = array[8];
		array3[9] = array[9];
		array3[10] = array[10];
		array3[11] = array[11];
		array3[0] = array[0] - array[3] * num - array[4] * num2 - array[5] * num3;
		array3[1] = array[1] - array[6] * num - array[7] * num2 - array[8] * num3;
		array3[2] = array[2] - array[9] * num - array[10] * num2 - array[11] * num3;
		for (int num34 = 0; num34 < 12; num34++)
		{
			bxPs[num34] += num33 * (array3[num34] - bxPs[num34]);
		}
		if (BoxKi > 0f)
		{
			double num35 = BoxKi * stepDt;
			for (int num36 = 3; num36 < 12; num36++)
			{
				bxI[num36] += num35 * array[num36];
			}
			bxI[0] += num35 * (array[0] - array[3] * num - array[4] * num2 - array[5] * num3);
			bxI[1] += num35 * (array[1] - array[6] * num - array[7] * num2 - array[8] * num3);
			bxI[2] += num35 * (array[2] - array[9] * num - array[10] * num2 - array[11] * num3);
			double num37 = Math.Sqrt(bxI[0] * bxI[0] + bxI[1] * bxI[1] + bxI[2] * bxI[2]);
			double num38 = BoxIMaxM * units;
			if (num37 > num38)
			{
				for (int num39 = 0; num39 < 3; num39++)
				{
					bxI[num39] *= num38 / num37;
				}
			}
		}
		for (int num40 = 0; num40 < n; num40++)
		{
			if (bxUse[num40])
			{
				_ = ref S[num40];
				_ = ref S[num40];
				_ = ref S[num40];
				double num41 = S[num40].x;
				double num42 = S[num40].y;
				double num43 = S[num40].z;
				double[] array4 = bxPs;
				bxMove[num40] = new SbV3((float)((double)BoxKp * (array4[0] + array4[3] * num41 + array4[4] * num42 + array4[5] * num43) + bxI[0] + bxI[3] * num41 + bxI[4] * num42 + bxI[5] * num43), (float)((double)BoxKp * (array4[1] + array4[6] * num41 + array4[7] * num42 + array4[8] * num43) + bxI[1] + bxI[6] * num41 + bxI[7] * num42 + bxI[8] * num43), (float)((double)BoxKp * (array4[2] + array4[9] * num41 + array4[10] * num42 + array4[11] * num43) + bxI[2] + bxI[9] * num41 + bxI[10] * num42 + bxI[11] * num43));
			}
		}
	}

	private static bool Solve12(double[] H, double[] g, double[] x)
	{
		double[] array = (double[])g.Clone();
		for (int i = 0; i < 12; i++)
		{
			int num = i;
			for (int j = i + 1; j < 12; j++)
			{
				if (Math.Abs(H[12 * j + i]) > Math.Abs(H[12 * num + i]))
				{
					num = j;
				}
			}
			if (Math.Abs(H[12 * num + i]) < 1E-300)
			{
				return false;
			}
			if (num != i)
			{
				for (int k = 0; k < 12; k++)
				{
					double num2 = H[12 * i + k];
					H[12 * i + k] = H[12 * num + k];
					H[12 * num + k] = num2;
				}
				double num3 = array[i];
				array[i] = array[num];
				array[num] = num3;
			}
			for (int l = i + 1; l < 12; l++)
			{
				double num4 = H[12 * l + i] / H[12 * i + i];
				if (num4 != 0.0)
				{
					for (int m = i; m < 12; m++)
					{
						H[12 * l + m] -= num4 * H[12 * i + m];
					}
					array[l] -= num4 * array[i];
				}
			}
		}
		for (int num5 = 11; num5 >= 0; num5--)
		{
			double num6 = array[num5];
			for (int n = num5 + 1; n < 12; n++)
			{
				num6 -= H[12 * num5 + n] * x[n];
			}
			x[num5] = num6 / H[12 * num5 + num5];
		}
		return true;
	}

	private void HoverRings(int n)
	{
		if (wrGapO == null || wrGapO.Length != n || wrN == null)
		{
			hyHover = null;
			return;
		}
		if (hyHover == null || hyHover.Length != n)
		{
			hyHover = new bool[n];
			hyHover2 = new bool[n];
		}
		for (int i = 0; i < n; i++)
		{
			hyHover[i] = hyPressed != null && i < hyPressed.Length && hyPressed[i];
		}
		for (int j = 0; j < CoupleHoverRings; j++)
		{
			for (int k = 0; k < n; k++)
			{
				bool flag = hyHover[k];
				int num = skinStart[k];
				while (!flag && num < skinStart[k + 1])
				{
					flag = hyHover[skinNbr[num]];
					num++;
				}
				hyHover2[k] = flag;
			}
			bool[] array = hyHover;
			hyHover = hyHover2;
			hyHover2 = array;
		}
	}

	internal SbV3 CoupleWant(SbV3[] disp, int w, out bool use)
	{
		if (Wrap && WrapHybrid && CoupleBox)
		{
			use = bxUse != null && w < bxUse.Length && bxUse[w];
			if (!use)
			{
				return default(SbV3);
			}
			return bxMove[w];
		}
		if (Wrap && WrapHybrid && CoupleWrapDepth)
		{
			use = false;
			if (wrRawO == null || wrN == null || wrKind == null || w >= wrRawO.Length)
			{
				return default(SbV3);
			}
			double num = ((wrSmO != null && w < wrSmO.Length) ? wrSmO[w] : wrRawO[w]);
			if (!(num > 1E-06 * (double)units1))
			{
				return default(SbV3);
			}
			float num2 = wrKind[w] switch
			{
				2 => CoupleHandKeepM, 
				1 => CoupleFingerKeepM, 
				_ => CoupleArmKeepM, 
			};
			double num3 = num;
			if (num2 > 0f)
			{
				double num4 = num2 * units1;
				num3 = Math.Max(0.0, num - num4 * Math.Tanh(num / num4));
			}
			use = true;
			return wrN[w] * (float)((0.0 - num3) * (double)CoupleWrapGain);
		}
		if (Wrap && WrapHybrid && !CoupleBox && !CoupleWrapDepth && (hyLat == null || w >= hyLat.Length))
		{
			use = false;
			return default(SbV3);
		}
		SbV3 result;
		if (Wrap && WrapHybrid && hyLat != null && w < hyLat.Length)
		{
			if (CoupleHoverK > 0f && hyHover != null && w < hyHover.Length && hyHover[w] && !hyPressed[w])
			{
				double num5 = wrGapO[w];
				if (num5 < 0.0 && num5 > (double)((0f - CoupleGapM) * units1))
				{
					use = true;
					return wrN[w] * (float)((0.0 - num5) * (double)CoupleHoverK);
				}
			}
			if (CoupleGap > 0f && wrGapO != null && wrN != null && w < wrGapO.Length && wrStickAge != null && wrStickAge[w] < CoupleGapS)
			{
				double num6 = wrGapO[w];
				if (num6 > (double)((0f - CoupleGapM) * units1) && (CoupleGapMode == 2 || (!hyPressed[w] && num6 < 0.0)))
				{
					use = true;
					return wrN[w] * (float)((0.0 - num6) * (double)CoupleGap);
				}
			}
			if ((CoupleFingerKeepM > 0f || CoupleHandKeepM > 0f || CoupleClampAll) && wrKind != null && wrN != null && wrGapO != null && w < wrKind.Length)
			{
				result = hyLat[w];
				use = hyPressed[w];
				int num7 = wrKind[w];
				double num8 = wrGapO[w];
				float num9 = num7 switch
				{
					3 => CoupleArmKeepM, 
					2 => CoupleHandKeepM, 
					1 => CoupleFingerKeepM, 
					_ => 0f, 
				};
				if ((num9 > 0f) & use)
				{
					float num10 = num9 * units1;
					float num11 = (float)Math.Sqrt(result.Sqr);
					if (num11 > 1E-09f)
					{
						result *= Math.Max(0f, num11 - num10 * (float)Math.Tanh(num11 / num10)) / num11;
					}
				}
				else
				{
					bool num12;
					if (!CoupleClampAll)
					{
						if (!CoupleClampHand)
						{
							goto IL_04d8;
						}
						num12 = num7 >= 2;
					}
					else
					{
						num12 = num7 >= 1;
					}
					if (num12 && !double.IsInfinity(num8) && (use || (num8 < 0.0 && num8 > (double)((0f - CoupleGapM) * units1) && wrStickAge != null && wrStickAge[w] < CoupleGapS)))
					{
						SbV3 sbV = wrN[w];
						float num13 = 0f - (result.x * sbV.x + result.y * sbV.y + result.z * sbV.z);
						if (!use)
						{
							result = default(SbV3);
							num13 = 0f;
						}
						if ((double)num13 > num8 || !use)
						{
							result += sbV * (float)((double)num13 - num8);
						}
						use = true;
					}
				}
				goto IL_04d8;
			}
			use = hyPressed[w];
			return hyLat[w];
		}
		if (Wrap && wrPull != null && w < wrPullW.Length)
		{
			use = wrPullW[w] > 0.5f;
			return new SbV3(wrPull[3 * w], wrPull[3 * w + 1], wrPull[3 * w + 2]);
		}
		if (Pressed != null && w < Pressed.Length && Pressed[w])
		{
			use = true;
			SbV3 result2 = CoupleOf(disp, w);
			if (CoupleBulkKeepM > 0f)
			{
				float num14 = CoupleBulkKeepM * units1;
				float num15 = (float)Math.Sqrt(result2.Sqr);
				if (num15 > 1E-09f)
				{
					result2 *= Math.Max(0f, num15 - num14 * (float)Math.Tanh(num15 / num14)) / num15;
				}
			}
			return result2;
		}
		if (gripHas != null && w < gripHas.Length && gripHas[w])
		{
			use = true;
			return new SbV3(gripV[3 * w], gripV[3 * w + 1], gripV[3 * w + 2]);
		}
		use = false;
		return CoupleOf(disp, w);
		IL_04d8:
		return result;
	}

	private void Grips(SbV3[] S, SbV3[] SN, float[] col)
	{
		int num = nSkin;
		if (gripV == null || gripV.Length != 3 * num)
		{
			gripV = new float[3 * num];
			gripHas = new bool[num];
			gripAge = new float[num];
			for (int i = 0; i < num; i++)
			{
				gripAge[i] = 1E+09f;
			}
		}
		for (int j = 0; j < num; j++)
		{
			gripAge[j] = (Pressed[j] ? 0f : (gripAge[j] + stepDt));
		}
		Array.Clear(gripHas, 0, num);
		if (GripK <= 0f || nPair == 0 || nAct == 0)
		{
			return;
		}
		float num2 = GripM * units1;
		float num3 = GripInM * units1;
		float num4 = GripMaxR * units1;
		for (int k = 0; k < num; k++)
		{
			if (skinCube[k] < 0 || Pressed[k] || gripAge[k] > GripMemS)
			{
				continue;
			}
			int num5 = 3 * k;
			float num6 = S[k].x + bs[num5] + corr[num5];
			float num7 = S[k].y + bs[num5 + 1] + corr[num5 + 1];
			float num8 = S[k].z + bs[num5 + 2] + corr[num5 + 2];
			float num9 = float.MaxValue;
			float num10 = 0f;
			float num11 = 0f;
			float num12 = 0f;
			for (int l = 0; l < nAct; l++)
			{
				int num13 = act[l];
				if (num13 >= curColCount)
				{
					continue;
				}
				int num14 = 6 * num13;
				if (col[14 * num13] == 0f && col[14 * num13 + 13] > num4)
				{
					continue;
				}
				float num15 = Math.Max(0f, Math.Max(colBox[num14] - num6, num6 - colBox[num14 + 3]));
				float num16 = Math.Max(0f, Math.Max(colBox[num14 + 1] - num7, num7 - colBox[num14 + 4]));
				float num17 = Math.Max(0f, Math.Max(colBox[num14 + 2] - num8, num8 - colBox[num14 + 5]));
				if (!(num15 * num15 + num16 * num16 + num17 * num17 >= num9 * num9))
				{
					Closest(col, num13, num6, num7, num8, out var qx, out var qy, out var qz);
					float num18 = qx - num6;
					float num19 = qy - num7;
					float num20 = qz - num8;
					float num21 = (float)Math.Sqrt(num18 * num18 + num19 * num19 + num20 * num20);
					float num22 = num21 - col[14 * num13 + 13];
					if (num22 < num9 && num21 > 1E-09f)
					{
						num9 = num22;
						float num23 = num22 / num21;
						num10 = num18 * num23;
						num11 = num19 * num23;
						num12 = num20 * num23;
					}
				}
			}
			if (GripRay)
			{
				float num24 = SN[k].x;
				float y = SN[k].y;
				float z = SN[k].z;
				num9 = float.MaxValue;
				for (int m = 0; m < nAct; m++)
				{
					int num25 = act[m];
					if (num25 < curColCount && col[14 * num25] == 0f && !(col[14 * num25 + 13] > num4))
					{
						float num26 = RayEnter(col, 14 * num25, num6, num7, num8, num24, y, z, col[14 * num25 + 13], num2);
						if (num26 >= 0f && num26 < num9)
						{
							num9 = num26;
						}
					}
				}
				if (num9 > num2)
				{
					continue;
				}
				num10 = num24 * num9;
				num11 = y * num9;
				num12 = z * num9;
			}
			if (!(num9 <= 0f) && !(num9 > num2) && !(num10 * SN[k].x + num11 * SN[k].y + num12 * SN[k].z < 0.5f * num9))
			{
				float num27 = Clamp01((num9 - num3) / Math.Max(1E-09f, num2 - num3));
				float num28 = GripK * fade[k] * (1f - num27 * num27 * (3f - 2f * num27));
				gripV[num5] = num10 * num28;
				gripV[num5 + 1] = num11 * num28;
				gripV[num5 + 2] = num12 * num28;
				gripHas[k] = num28 > 0f;
			}
		}
	}

	internal static int FindTip(SbV3[] pos, int n, int[] tri, float[] border, float bpmTip = 0f)
	{
		if (pos == null || tri == null || n <= 0)
		{
			return -1;
		}
		double num = 0.0;
		double num2 = 0.0;
		double num3 = 0.0;
		double num4 = 0.0;
		double num5 = 0.0;
		double num6 = 0.0;
		double num7 = 0.0;
		double num8 = 0.0;
		double num9 = 0.0;
		double num10 = 0.0;
		int num11 = 0;
		for (int i = 0; i + 2 < tri.Length; i += 3)
		{
			int num12 = tri[i];
			int num13 = tri[i + 1];
			int num14 = tri[i + 2];
			if (num12 >= 0 && num13 >= 0 && num14 >= 0 && num12 < n && num13 < n && num14 < n)
			{
				SbV3 a = pos[num13] - pos[num12];
				SbV3 b = pos[num14] - pos[num12];
				SbV3 sbV = SbV3.Cross(a, b);
				double num15 = Math.Sqrt(sbV.Sqr);
				num += (double)sbV.x;
				num2 += (double)sbV.y;
				num3 += (double)sbV.z;
				num4 += num15 * (double)(pos[num12].x + pos[num13].x + pos[num14].x) / 3.0;
				num5 += num15 * (double)(pos[num12].y + pos[num13].y + pos[num14].y) / 3.0;
				num6 += num15 * (double)(pos[num12].z + pos[num13].z + pos[num14].z) / 3.0;
				num7 += num15;
			}
		}
		if (!(num7 > 0.0))
		{
			return -1;
		}
		num4 /= num7;
		num5 /= num7;
		num6 /= num7;
		for (int j = 0; j < n; j++)
		{
			if (border != null && j < border.Length && border[j] <= 0f)
			{
				num8 += (double)pos[j].x;
				num9 += (double)pos[j].y;
				num10 += (double)pos[j].z;
				num11++;
			}
		}
		double num16 = Math.Sqrt(num * num + num2 * num2 + num3 * num3);
		if (!(num16 > 0.0))
		{
			return -1;
		}
		num /= num16;
		num2 /= num16;
		num3 /= num16;
		if (num11 > 0 && (num4 - num8 / (double)num11) * num + (num5 - num9 / (double)num11) * num2 + (num6 - num10 / (double)num11) * num3 < 0.0)
		{
			num = 0.0 - num;
			num2 = 0.0 - num2;
			num3 = 0.0 - num3;
		}
		int num17 = -1;
		double num18 = double.MinValue;
		for (int k = 0; k < n; k++)
		{
			if (border == null || k >= border.Length || !(border[k] <= 0f))
			{
				double num19 = ((double)pos[k].x - num4) * num + ((double)pos[k].y - num5) * num2 + ((double)pos[k].z - num6) * num3;
				if (num19 > num18)
				{
					num18 = num19;
					num17 = k;
				}
			}
		}
		if (num17 < 0 || bpmTip <= 0f)
		{
			return num17;
		}
		double num20 = 0.008 * (double)bpmTip;
		double num21 = 0.016 * (double)bpmTip;
		double num22 = 0.01 * (double)bpmTip;
		double num23 = 0.0;
		double num24 = 0.0;
		double num25 = 0.0;
		double num26 = 0.0;
		double num27 = 0.0;
		double num28 = 0.0;
		int num29 = 0;
		SbV3 sbV2 = pos[num17];
		for (int l = 0; l < n; l++)
		{
			double num30 = Math.Sqrt((pos[l] - sbV2).Sqr);
			if (num30 >= num20 && num30 <= num21)
			{
				num23 += (double)pos[l].x;
				num24 += (double)pos[l].y;
				num25 += (double)pos[l].z;
				num29++;
			}
		}
		for (int m = 0; m + 2 < tri.Length; m += 3)
		{
			int num31 = tri[m];
			int num32 = tri[m + 1];
			int num33 = tri[m + 2];
			if (num31 >= 0 && num32 >= 0 && num33 >= 0 && num31 < n && num32 < n && num33 < n)
			{
				double num34 = Math.Sqrt((pos[num31] - sbV2).Sqr);
				if (!(num34 < num20) && !(num34 > num21))
				{
					SbV3 sbV3 = SbV3.Cross(pos[num32] - pos[num31], pos[num33] - pos[num31]);
					num26 += (double)sbV3.x;
					num27 += (double)sbV3.y;
					num28 += (double)sbV3.z;
				}
			}
		}
		double num35 = Math.Sqrt(num26 * num26 + num27 * num27 + num28 * num28);
		if (num29 < 3 || !(num35 > 0.0))
		{
			return num17;
		}
		num26 /= num35;
		num27 /= num35;
		num28 /= num35;
		if (num26 * num + num27 * num2 + num28 * num3 < 0.0)
		{
			num26 = 0.0 - num26;
			num27 = 0.0 - num27;
			num28 = 0.0 - num28;
		}
		num23 /= (double)num29;
		num24 /= (double)num29;
		num25 /= (double)num29;
		int result = num17;
		num18 = double.MinValue;
		for (int num36 = 0; num36 < n; num36++)
		{
			if (!(Math.Sqrt((pos[num36] - sbV2).Sqr) > num22))
			{
				double num37 = ((double)pos[num36].x - num23) * num26 + ((double)pos[num36].y - num24) * num27 + ((double)pos[num36].z - num25) * num28;
				if (num37 > num18)
				{
					num18 = num37;
					result = num36;
				}
			}
		}
		return result;
	}

	internal void SetNipple(int tip, SbV3[] pos)
	{
		nipTip = -1;
		nipIdx = null;
		nipW = null;
		if (tip < 0 || tip >= nSkin || pos == null)
		{
			return;
		}
		List<int> list = new List<int>();
		List<float> list2 = new List<float>();
		float num = NippleM * bpm;
		float num2 = NippleCoreM * bpm;
		for (int i = 0; i < nSkin && i < pos.Length; i++)
		{
			if (skinCube[i] >= 0)
			{
				float num3 = (float)Math.Sqrt((pos[i] - pos[tip]).Sqr);
				if (!(num3 >= num))
				{
					float num4 = Clamp01((num3 - num2) / Math.Max(1E-09f, num - num2));
					list.Add(i);
					list2.Add(1f - num4 * num4 * (3f - 2f * num4));
				}
			}
		}
		if (list.Count == 0)
		{
			return;
		}
		nipTip = tip;
		nipIdx = list.ToArray();
		nipW = list2.ToArray();
		List<int> list3 = new List<int>();
		new List<float>();
		float num5 = NippleRingInM * bpm;
		float num6 = NippleRingOutM * bpm;
		float num7 = NippleRingCoreM * bpm;
		for (int j = 0; j < nSkin && j < pos.Length; j++)
		{
			if (skinCube[j] >= 0)
			{
				float num8 = (float)Math.Sqrt((pos[j] - pos[tip]).Sqr);
				if (num8 >= num5 && num8 <= num6)
				{
					list3.Add(j);
				}
			}
		}
		nipRing = list3.ToArray();
		nipCoreW = new float[nipIdx.Length];
		for (int k = 0; k < nipIdx.Length; k++)
		{
			float num9 = Clamp01(((float)Math.Sqrt((pos[nipIdx[k]] - pos[tip]).Sqr) - num7) / Math.Max(1E-09f, num5 - num7));
			nipCoreW[k] = 1f - num9 * num9 * (3f - 2f * num9);
		}
	}

	private void NippleOnRing(SbV3[] S, SbV3[] SN)
	{
		double num = 0.0;
		double num2 = 0.0;
		double num3 = 0.0;
		double num4 = 0.0;
		double num5 = 0.0;
		double num6 = 0.0;
		int num7 = nipRing.Length;
		for (int i = 0; i < num7; i++)
		{
			int num8 = nipRing[i];
			int num9 = 3 * num8;
			num += (double)S[num8].x;
			num2 += (double)S[num8].y;
			num3 += (double)S[num8].z;
			num4 += (double)(S[num8].x + bs[num9] + corr[num9]);
			num5 += (double)(S[num8].y + bs[num9 + 1] + corr[num9 + 1]);
			num6 += (double)(S[num8].z + bs[num9 + 2] + corr[num9 + 2]);
		}
		num /= (double)num7;
		num2 /= (double)num7;
		num3 /= (double)num7;
		num4 /= (double)num7;
		num5 /= (double)num7;
		num6 /= (double)num7;
		double[] array = nfH;
		Array.Clear(array, 0, 9);
		double num10 = 0.0;
		double num11 = 0.0;
		double num12 = 0.0;
		double num13 = 0.0;
		double num14 = 0.0;
		double num15 = 0.0;
		double num16 = 0.0;
		for (int j = 0; j < num7; j++)
		{
			int num17 = nipRing[j];
			int num18 = 3 * num17;
			double num19 = (double)S[num17].x - num;
			double num20 = (double)S[num17].y - num2;
			double num21 = (double)S[num17].z - num3;
			double num22 = (double)(S[num17].x + bs[num18] + corr[num18]) - num4;
			double num23 = (double)(S[num17].y + bs[num18 + 1] + corr[num18 + 1]) - num5;
			double num24 = (double)(S[num17].z + bs[num18 + 2] + corr[num18 + 2]) - num6;
			array[0] += num22 * num19;
			array[1] += num22 * num20;
			array[2] += num22 * num21;
			array[3] += num23 * num19;
			array[4] += num23 * num20;
			array[5] += num23 * num21;
			array[6] += num24 * num19;
			array[7] += num24 * num20;
			array[8] += num24 * num21;
			num10 += num22 * num22;
			num11 += num22 * num23;
			num12 += num22 * num24;
			num13 += num23 * num23;
			num14 += num23 * num24;
			num15 += num24 * num24;
			num16 += num19 * num19 + num20 * num20 + num21 * num21;
		}
		SbV3 sbV = SN[nipTip];
		double num25 = sbV.x;
		double num26 = sbV.y;
		double num27 = sbV.z;
		double num28 = 0.001 * (num10 + num13 + num15) + 1E-12;
		for (int k = 0; k < 4; k++)
		{
			double num29 = num10 + num28;
			double num30 = num13 + num28;
			double num31 = num15 + num28;
			double num32 = num29 * (num30 * num31 - num14 * num14) - num11 * (num11 * num31 - num14 * num12) + num12 * (num11 * num14 - num30 * num12);
			if (!(Math.Abs(num32) > 1E-30))
			{
				break;
			}
			double num33 = (num25 * (num30 * num31 - num14 * num14) - num11 * (num26 * num31 - num14 * num27) + num12 * (num26 * num14 - num30 * num27)) / num32;
			double num34 = (num29 * (num26 * num31 - num14 * num27) - num25 * (num11 * num31 - num14 * num12) + num12 * (num11 * num27 - num26 * num12)) / num32;
			double num35 = (num29 * (num30 * num27 - num26 * num14) - num11 * (num11 * num27 - num26 * num12) + num25 * (num11 * num14 - num30 * num12)) / num32;
			double num36 = Math.Sqrt(num33 * num33 + num34 * num34 + num35 * num35);
			if (!(num36 > 0.0))
			{
				break;
			}
			num25 = num33 / num36;
			num26 = num34 / num36;
			num27 = num35 / num36;
		}
		if (num25 * (double)sbV.x + num26 * (double)sbV.y + num27 * (double)sbV.z < 0.0)
		{
			num25 = 0.0 - num25;
			num26 = 0.0 - num26;
			num27 = 0.0 - num27;
		}
		double num37 = num16;
		array[0] += num37 * num25 * (double)sbV.x;
		array[1] += num37 * num25 * (double)sbV.y;
		array[2] += num37 * num25 * (double)sbV.z;
		array[3] += num37 * num26 * (double)sbV.x;
		array[4] += num37 * num26 * (double)sbV.y;
		array[5] += num37 * num26 * (double)sbV.z;
		array[6] += num37 * num27 * (double)sbV.x;
		array[7] += num37 * num27 * (double)sbV.y;
		array[8] += num37 * num27 * (double)sbV.z;
		double num38 = 0.0;
		for (int l = 0; l < 9; l++)
		{
			num38 += array[l] * array[l];
		}
		double[] array2 = nfX;
		double num39 = Math.Sqrt(num38 / 3.0);
		if (!(num39 > 0.0))
		{
			return;
		}
		for (int m = 0; m < 9; m++)
		{
			array2[m] = array[m] / num39;
		}
		for (int n = 0; n < 12; n++)
		{
			double num40 = array2[0] * (array2[4] * array2[8] - array2[5] * array2[7]) - array2[1] * (array2[3] * array2[8] - array2[5] * array2[6]) + array2[2] * (array2[3] * array2[7] - array2[4] * array2[6]);
			if (!(num40 > 1E-12))
			{
				return;
			}
			double[] array3 = nfI;
			array3[0] = (array2[4] * array2[8] - array2[5] * array2[7]) / num40;
			array3[1] = (0.0 - (array2[3] * array2[8] - array2[5] * array2[6])) / num40;
			array3[2] = (array2[3] * array2[7] - array2[4] * array2[6]) / num40;
			array3[3] = (0.0 - (array2[1] * array2[8] - array2[2] * array2[7])) / num40;
			array3[4] = (array2[0] * array2[8] - array2[2] * array2[6]) / num40;
			array3[5] = (0.0 - (array2[0] * array2[7] - array2[1] * array2[6])) / num40;
			array3[6] = (array2[1] * array2[5] - array2[2] * array2[4]) / num40;
			array3[7] = (0.0 - (array2[0] * array2[5] - array2[2] * array2[3])) / num40;
			array3[8] = (array2[0] * array2[4] - array2[1] * array2[3]) / num40;
			for (int num41 = 0; num41 < 9; num41++)
			{
				array2[num41] = 0.5 * (array2[num41] + array3[num41]);
			}
		}
		double num42 = array2[0] * (double)sbV.x + array2[1] * (double)sbV.y + array2[2] * (double)sbV.z;
		double num43 = array2[3] * (double)sbV.x + array2[4] * (double)sbV.y + array2[5] * (double)sbV.z;
		double num44 = array2[6] * (double)sbV.x + array2[7] * (double)sbV.y + array2[8] * (double)sbV.z;
		double num45 = 1.0;
		for (int num46 = 0; num46 < nipIdx.Length; num46++)
		{
			if (nipCoreW[num46] < 0.5f)
			{
				continue;
			}
			int num47 = nipIdx[num46];
			int num48 = 3 * num47;
			double num49 = (double)S[num47].x - num;
			double num50 = (double)S[num47].y - num2;
			double num51 = (double)S[num47].z - num3;
			double num52 = num4 + array2[0] * num49 + array2[1] * num50 + array2[2] * num51;
			double num53 = num5 + array2[3] * num49 + array2[4] * num50 + array2[5] * num51;
			double num54 = num6 + array2[6] * num49 + array2[7] * num50 + array2[8] * num51;
			double num55 = (num52 - num4) * num42 + (num53 - num5) * num43 + (num54 - num6) * num44;
			if (!(num55 < 0.0005 * (double)units1))
			{
				double num56 = S[num47].x + bs[num48] + corr[num48];
				double num57 = S[num47].y + bs[num48 + 1] + corr[num48 + 1];
				double num58 = S[num47].z + bs[num48 + 2] + corr[num48 + 2];
				double num59 = (num52 - num56) * num42 + (num53 - num57) * num43 + (num54 - num58) * num44;
				if (num59 > 0.0)
				{
					num45 = Math.Min(num45, (num55 - num59) / num55);
				}
			}
		}
		num45 = Math.Max(NippleMinHeight, num45);
		if (NipOut == null || NipOut.Length != 3 * nSkin)
		{
			NipOut = new float[3 * nSkin];
		}
		for (int num60 = 0; num60 < nipIdx.Length; num60++)
		{
			int num61 = nipIdx[num60];
			int num62 = 3 * num61;
			if (skinCube[num61] < 0)
			{
				continue;
			}
			float num63 = NippleRigid * nipCoreW[num60];
			if (!(num63 <= 0f))
			{
				double num64 = (double)S[num61].x - num;
				double num65 = (double)S[num61].y - num2;
				double num66 = (double)S[num61].z - num3;
				double num67 = num4 + array2[0] * num64 + array2[1] * num65 + array2[2] * num66;
				double num68 = num5 + array2[3] * num64 + array2[4] * num65 + array2[5] * num66;
				double num69 = num6 + array2[6] * num64 + array2[7] * num65 + array2[8] * num66;
				double num70 = (num67 - num4) * num42 + (num68 - num5) * num43 + (num69 - num6) * num44;
				if (num70 > 0.0)
				{
					double num71 = (1.0 - num45) * num70;
					num67 -= num71 * num42;
					num68 -= num71 * num43;
					num69 -= num71 * num44;
				}
				float num72 = num63 * ((float)(num67 - (double)S[num61].x) - bs[num62] - corr[num62]);
				float num73 = num63 * ((float)(num68 - (double)S[num61].y) - bs[num62 + 1] - corr[num62 + 1]);
				float num74 = num63 * ((float)(num69 - (double)S[num61].z) - bs[num62 + 2] - corr[num62 + 2]);
				corr[num62] += num72;
				corr[num62 + 1] += num73;
				corr[num62 + 2] += num74;
				NipOut[num62] += num72;
				NipOut[num62 + 1] += num73;
				NipOut[num62 + 2] += num74;
			}
		}
	}

	private void NippleRigidFit(SbV3[] S)
	{
		double num = 0.0;
		double num2 = 0.0;
		double num3 = 0.0;
		double num4 = 0.0;
		double num5 = 0.0;
		double num6 = 0.0;
		double num7 = 0.0;
		for (int i = 0; i < nipIdx.Length; i++)
		{
			int num8 = nipIdx[i];
			int num9 = 3 * num8;
			double num10 = nipW[i];
			num += num10;
			num2 += num10 * (double)S[num8].x;
			num3 += num10 * (double)S[num8].y;
			num4 += num10 * (double)S[num8].z;
			num5 += num10 * (double)(S[num8].x + bs[num9] + corr[num9]);
			num6 += num10 * (double)(S[num8].y + bs[num9 + 1] + corr[num9 + 1]);
			num7 += num10 * (double)(S[num8].z + bs[num9 + 2] + corr[num9 + 2]);
		}
		if (num <= 0.0)
		{
			return;
		}
		num2 /= num;
		num3 /= num;
		num4 /= num;
		num5 /= num;
		num6 /= num;
		num7 /= num;
		double[] array = nfH;
		Array.Clear(array, 0, 9);
		for (int j = 0; j < nipIdx.Length; j++)
		{
			int num11 = nipIdx[j];
			int num12 = 3 * num11;
			double num13 = nipW[j];
			double num14 = (double)S[num11].x - num2;
			double num15 = (double)S[num11].y - num3;
			double num16 = (double)S[num11].z - num4;
			double num17 = (double)(S[num11].x + bs[num12] + corr[num12]) - num5;
			double num18 = (double)(S[num11].y + bs[num12 + 1] + corr[num12 + 1]) - num6;
			double num19 = (double)(S[num11].z + bs[num12 + 2] + corr[num12 + 2]) - num7;
			array[0] += num13 * num17 * num14;
			array[1] += num13 * num17 * num15;
			array[2] += num13 * num17 * num16;
			array[3] += num13 * num18 * num14;
			array[4] += num13 * num18 * num15;
			array[5] += num13 * num18 * num16;
			array[6] += num13 * num19 * num14;
			array[7] += num13 * num19 * num15;
			array[8] += num13 * num19 * num16;
		}
		double[] array2 = nfX;
		double num20 = 0.0;
		for (int k = 0; k < 9; k++)
		{
			num20 += array[k] * array[k];
		}
		num20 = Math.Sqrt(num20 / 3.0);
		if (!(num20 > 0.0))
		{
			return;
		}
		for (int l = 0; l < 9; l++)
		{
			array2[l] = array[l] / num20;
		}
		for (int m = 0; m < 12; m++)
		{
			double num21 = array2[0] * (array2[4] * array2[8] - array2[5] * array2[7]) - array2[1] * (array2[3] * array2[8] - array2[5] * array2[6]) + array2[2] * (array2[3] * array2[7] - array2[4] * array2[6]);
			if (!(num21 > 1E-12))
			{
				return;
			}
			double[] array3 = nfI;
			array3[0] = (array2[4] * array2[8] - array2[5] * array2[7]) / num21;
			array3[1] = (0.0 - (array2[3] * array2[8] - array2[5] * array2[6])) / num21;
			array3[2] = (array2[3] * array2[7] - array2[4] * array2[6]) / num21;
			array3[3] = (0.0 - (array2[1] * array2[8] - array2[2] * array2[7])) / num21;
			array3[4] = (array2[0] * array2[8] - array2[2] * array2[6]) / num21;
			array3[5] = (0.0 - (array2[0] * array2[7] - array2[1] * array2[6])) / num21;
			array3[6] = (array2[1] * array2[5] - array2[2] * array2[4]) / num21;
			array3[7] = (0.0 - (array2[0] * array2[5] - array2[2] * array2[3])) / num21;
			array3[8] = (array2[0] * array2[4] - array2[1] * array2[3]) / num21;
			for (int n = 0; n < 9; n++)
			{
				array2[n] = 0.5 * (array2[n] + array3[n]);
			}
		}
		for (int num22 = 0; num22 < nipIdx.Length; num22++)
		{
			int num23 = nipIdx[num22];
			int num24 = 3 * num23;
			if (skinCube[num23] >= 0)
			{
				float num25 = NippleRigid * nipW[num22];
				double num26 = (double)S[num23].x - num2;
				double num27 = (double)S[num23].y - num3;
				double num28 = (double)S[num23].z - num4;
				double num29 = num5 + array2[0] * num26 + array2[1] * num27 + array2[2] * num28 - (double)S[num23].x;
				double num30 = num6 + array2[3] * num26 + array2[4] * num27 + array2[5] * num28 - (double)S[num23].y;
				double num31 = num7 + array2[6] * num26 + array2[7] * num27 + array2[8] * num28 - (double)S[num23].z;
				corr[num24] += num25 * ((float)num29 - bs[num24] - corr[num24]);
				corr[num24 + 1] += num25 * ((float)num30 - bs[num24 + 1] - corr[num24 + 1]);
				corr[num24 + 2] += num25 * ((float)num31 - bs[num24 + 2] - corr[num24 + 2]);
			}
		}
	}

	private void NippleUnit(SbV3[] SN)
	{
		SbV3 sbV = SN[nipTip];
		float num = NippleSoftM * units1;
		float num2 = float.MinValue;
		for (int i = 0; i < nipIdx.Length; i++)
		{
			int num3 = 3 * nipIdx[i];
			float num4 = 0f - ((bs[num3] + corr[num3]) * sbV.x + (bs[num3 + 1] + corr[num3 + 1]) * sbV.y + (bs[num3 + 2] + corr[num3 + 2]) * sbV.z);
			if (nipW[i] > 0.5f && num4 > num2)
			{
				num2 = num4;
			}
		}
		if (num2 == float.MinValue)
		{
			return;
		}
		double num5 = 0.0;
		double num6 = 0.0;
		double num7 = 0.0;
		double num8 = 0.0;
		for (int j = 0; j < nipIdx.Length; j++)
		{
			int num9 = 3 * nipIdx[j];
			float num10 = bs[num9] + corr[num9];
			float num11 = bs[num9 + 1] + corr[num9 + 1];
			float num12 = bs[num9 + 2] + corr[num9 + 2];
			float num13 = 0f - (num10 * sbV.x + num11 * sbV.y + num12 * sbV.z);
			double num14 = (double)(nipW[j] * (NippleByArea ? skinArea[nipIdx[j]] : 1f)) * Math.Exp(Math.Min(0f, num13 - num2) / num);
			num5 += num14;
			num6 += num14 * (double)num10;
			num7 += num14 * (double)num11;
			num8 += num14 * (double)num12;
		}
		if (num5 <= 0.0)
		{
			return;
		}
		float num15 = (float)(num6 / num5);
		float num16 = (float)(num7 / num5);
		float num17 = (float)(num8 / num5);
		if (NipOut == null || NipOut.Length != 3 * nSkin)
		{
			NipOut = new float[3 * nSkin];
		}
		for (int k = 0; k < nipIdx.Length; k++)
		{
			int num18 = nipIdx[k];
			int num19 = 3 * num18;
			if (skinCube[num18] >= 0)
			{
				float num20 = NippleRigid * nipW[k];
				float num21 = num20 * (num15 - bs[num19] - corr[num19]);
				float num22 = num20 * (num16 - bs[num19 + 1] - corr[num19 + 1]);
				float num23 = num20 * (num17 - bs[num19 + 2] - corr[num19 + 2]);
				corr[num19] += num21;
				corr[num19 + 1] += num22;
				corr[num19 + 2] += num23;
				NipOut[num19] += num21;
				NipOut[num19 + 1] += num22;
				NipOut[num19 + 2] += num23;
			}
		}
	}

	private bool Rise(SbV3[] SN)
	{
		int num = nSkin;
		_ = units1 / bpm;
		_ = units1 / bpm;
		float riseM = RiseM;
		float num2 = 4f * riseM;
		float num3 = 0f;
		float num4 = 0f;
		if (riseD == null)
		{
			riseD = new float[num];
			riseHeap = new int[8 * num];
		}
		int num5 = 0;
		for (int i = 0; i < num; i++)
		{
			riseD[i] = float.MaxValue;
			if (Pressed[i])
			{
				riseD[i] = 0f;
				riseHeap[num5++] = i;
				float num6 = (bs[3 * i] + corr[3 * i]) * SN[i].x + (bs[3 * i + 1] + corr[3 * i + 1]) * SN[i].y + (bs[3 * i + 2] + corr[3 * i + 2]) * SN[i].z;
				if (num6 < 0f)
				{
					num3 -= num6 * skinArea[i];
				}
			}
		}
		if (num5 == 0 || num3 <= 0f)
		{
			return false;
		}
		bool[] array = fineFixed;
		for (int j = 0; j < num; j++)
		{
			array[j] = false;
		}
		while (num5 > 0)
		{
			int num7 = 0;
			for (int k = 1; k < num5; k++)
			{
				if (riseD[riseHeap[k]] < riseD[riseHeap[num7]])
				{
					num7 = k;
				}
			}
			int num8 = riseHeap[num7];
			riseHeap[num7] = riseHeap[--num5];
			if (array[num8])
			{
				continue;
			}
			array[num8] = true;
			if (riseD[num8] > num2)
			{
				continue;
			}
			for (int l = skinStart[num8]; l < skinStart[num8 + 1]; l++)
			{
				int num9 = skinNbr[l];
				float num10 = riseD[num8] + edgeLen[l];
				if (num10 < riseD[num9])
				{
					riseD[num9] = num10;
					if (num5 < riseHeap.Length)
					{
						riseHeap[num5++] = num9;
					}
				}
			}
		}
		float num11 = 0f;
		for (int m = 0; m < num; m++)
		{
			float num12 = riseD[m];
			if (!Pressed[m] && !(num12 > num2))
			{
				float num13 = (bs[3 * m] + corr[3 * m]) * SN[m].x + (bs[3 * m + 1] + corr[3 * m + 1]) * SN[m].y + (bs[3 * m + 2] + corr[3 * m + 2]) * SN[m].z;
				if (num13 > 0f)
				{
					num4 += num13 * skinArea[m];
				}
				float num14 = num12 / riseM;
				num11 += num14 * (float)Math.Exp(1f - num14) * fadeT[m] * skinArea[m];
			}
		}
		float num15 = RiseK * num3 - num4;
		if (num15 <= 0f || num11 <= 0f)
		{
			return false;
		}
		float val = RiseMaxM * units1;
		float num16 = num15 / num11;
		if (riseR == null)
		{
			riseR = new float[num];
			riseT = new float[num];
		}
		for (int n = 0; n < num; n++)
		{
			float num17 = riseD[n];
			riseR[n] = 0f;
			if (!Pressed[n] && !(num17 > num2))
			{
				float num18 = num17 / riseM;
				riseR[n] = num16 * num18 * (float)Math.Exp(1f - num18) * fadeT[n];
			}
		}
		for (int num19 = 0; num19 < RisePasses; num19++)
		{
			double num20 = 0.0;
			double num21 = 0.0;
			for (int num22 = 0; num22 < num; num22++)
			{
				num20 += (double)(riseR[num22] * skinArea[num22]);
				riseT[num22] = riseR[num22];
				if (Pressed[num22])
				{
					continue;
				}
				int num23 = skinStart[num22];
				int num24 = skinStart[num22 + 1];
				if (num24 != num23)
				{
					float num25 = 0f;
					for (int num26 = num23; num26 < num24; num26++)
					{
						num25 += riseR[skinNbr[num26]];
					}
					riseT[num22] = 0.5f * riseR[num22] + 0.5f * num25 / (float)(num24 - num23);
				}
			}
			for (int num27 = 0; num27 < num; num27++)
			{
				num21 += (double)(riseT[num27] * skinArea[num27]);
			}
			float num28 = ((num21 > 0.0) ? ((float)(num20 / num21)) : 1f);
			for (int num29 = 0; num29 < num; num29++)
			{
				riseR[num29] = riseT[num29] * num28;
			}
		}
		for (int num30 = 0; num30 < num; num30++)
		{
			float num31 = Math.Min(val, riseR[num30]);
			if (!(num31 <= 0f))
			{
				corr[3 * num30] += SN[num30].x * num31;
				corr[3 * num30 + 1] += SN[num30].y * num31;
				corr[3 * num30 + 2] += SN[num30].z * num31;
			}
		}
		return true;
	}

	private bool FinalProject(SbV3[] S, SbV3[] SN, float[] col, int[] key, float clear, float lim, float lim2)
	{
		bool result = false;
		for (int i = 0; i < nPair; i++)
		{
			int num = pairS[i];
			int num2 = pairC[i];
			if (!sHave[num])
			{
				continue;
			}
			int num3 = 3 * num;
			float num4 = 0f;
			float num5 = 0f;
			float num6 = 0f;
			float num7 = 0f;
			for (int j = 0; j < 3; j++)
			{
				float num8 = sampW[num3 + j];
				if (num8 != 0f)
				{
					int num9 = sampV[num3 + j];
					int num10 = 3 * num9;
					num4 += num8 * (S[num9].x + bs[num10] + corr[num10]);
					num5 += num8 * (S[num9].y + bs[num10 + 1] + corr[num10 + 1]);
					num6 += num8 * (S[num9].z + bs[num10 + 2] + corr[num10 + 2]);
					num7 += num8 * num8 * fadeT[num9];
				}
			}
			float nx;
			float ny;
			float nz;
			float num11;
			float dist;
			if (FinalAlongNormal)
			{
				PushDir(col, num2, num, out nx, out ny, out nz);
				num11 = Through(col, num2, num4, num5, num6, nx, ny, nz, col[14 * num2 + 13] + clear, lim);
				if (num11 <= 0f || (!AlongNormal && !SideOf(i, col, key, num4, num5, num6, out var _, out var _, out var _, out dist)) || num7 < 1E-09f)
				{
					continue;
				}
			}
			else
			{
				if (!SideOf(i, col, key, num4, num5, num6, out nx, out ny, out nz, out dist))
				{
					continue;
				}
				num11 = col[14 * num2 + 13] + clear - dist;
				if (num11 <= 0f || num7 < 1E-09f)
				{
					continue;
				}
			}
			float num12 = num11 / num7;
			for (int k = 0; k < 3; k++)
			{
				float num13 = sampW[num3 + k];
				if (num13 == 0f)
				{
					continue;
				}
				int num14 = sampV[num3 + k];
				int num15 = 3 * num14;
				float num16 = num13 * fadeT[num14] * num12;
				if (num16 <= 0f)
				{
					continue;
				}
				float num17 = bs[num15] + corr[num15];
				float num18 = bs[num15 + 1] + corr[num15 + 1];
				float num19 = bs[num15 + 2] + corr[num15 + 2];
				float num20 = nx * SN[num14].x + ny * SN[num14].y + nz * SN[num14].z;
				float num21 = num17 * SN[num14].x + num18 * SN[num14].y + num19 * SN[num14].z;
				byte b = 5;
				float num22 = num16;
				if (num20 < -0.05f)
				{
					float num23 = (DepthAt(num14, units1) + num21) / (0f - num20);
					if (num23 < num16)
					{
						num16 = Math.Max(0f, num23);
						b = 6;
					}
				}
				else if (num20 > 0.05f)
				{
					float num24 = (0f - num21) / num20;
					if (num24 < num16)
					{
						num16 = Math.Max(0f, num24);
						b = 6;
					}
				}
				if (PushBudgetM > 0f && num20 < -0.05f)
				{
					float num25 = 0f - num21;
					float want = num25 + num16 * (0f - num20);
					float num26 = Budget(want);
					float num27 = Math.Max(0f, (num26 - num25) / (0f - num20));
					if (num27 < num16)
					{
						num16 = num27;
						b = 6;
					}
				}
				if (b == 6 && Unresolved != null)
				{
					float num28 = num22 - num16;
					float num29 = Unresolved[num15] * Unresolved[num15] + Unresolved[num15 + 1] * Unresolved[num15 + 1] + Unresolved[num15 + 2] * Unresolved[num15 + 2];
					if (num28 * num28 > num29)
					{
						Unresolved[num15] = nx * num28;
						Unresolved[num15 + 1] = ny * num28;
						Unresolved[num15 + 2] = nz * num28;
					}
				}
				float num30 = corr[num15] + nx * num16;
				float num31 = corr[num15 + 1] + ny * num16;
				float num32 = corr[num15 + 2] + nz * num16;
				float num33 = num30 * num30 + num31 * num31 + num32 * num32;
				float num34 = (FineBorder ? (lim * Math.Max(FineBorderMin, fade[num14])) : lim);
				float num35 = 0f;
				float num36 = 0f;
				float num37 = 0f;
				if (FineLimitOwn && liftNow && LiftOut != null)
				{
					num35 = LiftOut[num15];
					num36 = LiftOut[num15 + 1];
					num37 = LiftOut[num15 + 2];
					num30 -= num35;
					num31 -= num36;
					num32 -= num37;
					num33 = num30 * num30 + num31 * num31 + num32 * num32;
				}
				if (num33 > num34 * num34)
				{
					float num38 = num34 / (float)Math.Sqrt(num33);
					num30 *= num38;
					num31 *= num38;
					num32 *= num38;
					b = 7;
				}
				num30 += num35;
				num31 += num36;
				num32 += num37;
				corr[num15] = num30;
				corr[num15 + 1] = num31;
				corr[num15 + 2] = num32;
				fineFixed[num14] = true;
				result = true;
				if (num16 > 0f)
				{
					Pressed[num14] = true;
				}
				if (Why != null && b > Why[num14])
				{
					Why[num14] = b;
				}
			}
		}
		return result;
	}

	private void AddPair(int i, int c)
	{
		if (nPair == pairS.Length)
		{
			Array.Resize(ref pairS, 2 * nPair);
			Array.Resize(ref pairC, 2 * nPair);
			Array.Resize(ref pairL, 2 * nPair);
			Array.Resize(ref pairLN, 6 * nPair);
		}
		pairS[nPair] = i;
		pairC[nPair] = c;
		nPair++;
	}

	private void SkinPlace(int i, float[] o)
	{
		int num = skinCube[i];
		float num2 = SS[3 * i];
		float num3 = SS[3 * i + 1];
		float num4 = SS[3 * i + 2];
		for (int j = 0; j < 8; j++)
		{
			int num5 = cube8[8 * num + j];
			float num6 = skinW[8 * i + j];
			num2 += (x[3 * num5] - R[3 * num5]) * num6;
			num3 += (x[3 * num5 + 1] - R[3 * num5 + 1]) * num6;
			num4 += (x[3 * num5 + 2] - R[3 * num5 + 2]) * num6;
		}
		o[3 * i] = num2;
		o[3 * i + 1] = num3;
		o[3 * i + 2] = num4;
	}

	private bool Touch(int p, float[] col, int[] key, float soft, float clear)
	{
		int num = pairS[p];
		int num2 = pairC[p];
		SkinPlace(num, sp);
		float num3 = sp[3 * num];
		float num4 = sp[3 * num + 1];
		float num5 = sp[3 * num + 2];
		float num6 = col[14 * num2 + 13] + clear;
		float nx;
		float ny;
		float nz;
		float num15;
		if (AlongNormal)
		{
			PushDir(col, num2, num, out nx, out ny, out nz);
			float num7 = LatticeLocalM * units1;
			if (LatticeLocalFarM > LatticeLocalM && (LatticeFarMaxR <= 0f || (col[14 * num2] == 0f && col[14 * num2 + 13] <= LatticeFarMaxR * units1)) && col[14 * num2 + 13] >= LatticeFarMinR * units1)
			{
				Closest(col, num2, SS[3 * num], SS[3 * num + 1], SS[3 * num + 2], out var qx, out var qy, out var qz);
				float num8 = Clamp01((num6 + soft - (float)Math.Sqrt((SS[3 * num] - qx) * (SS[3 * num] - qx) + (SS[3 * num + 1] - qy) * (SS[3 * num + 1] - qy) + (SS[3 * num + 2] - qz) * (SS[3 * num + 2] - qz))) / (LatticeDeepM * units1));
				num7 = (LatticeLocalFarM + (LatticeLocalM - LatticeLocalFarM) * num8 * num8 * (3f - 2f * num8)) * units1;
			}
			float num9 = Math.Max(Math.Max(0.0005f, (LatticeLocalFarM > LatticeLocalM) ? LatticeCoreM : 0f) * units1, num6 + soft - num7);
			Closest(col, num2, num3, num4, num5, out var qx2, out var qy2, out var qz2);
			float num10 = num3 - qx2;
			float num11 = num4 - qy2;
			float num12 = num5 - qz2;
			float num13 = num10 * num10 + num11 * num11 + num12 * num12;
			float num14 = Math.Max(0.0005f * units1, num6 + soft - LatticeLocalM * units1) + HotM * units1;
			if (num13 >= num14 * num14)
			{
				return true;
			}
			if (num13 >= num9 * num9)
			{
				return false;
			}
			num15 = Through(col, num2, num3, num4, num5, nx, ny, nz, num9, DepthAt(num, units1) + num9);
			if (num15 <= 0f)
			{
				return false;
			}
		}
		else
		{
			if (!SideOf(p, col, key, num3, num4, num5, out nx, out ny, out nz, out var dist))
			{
				Note(num, 2);
				return false;
			}
			if (dist >= num6 + soft)
			{
				return false;
			}
			num15 = num6 + soft - dist;
		}
		float num16 = ((!(soft > 0f)) ? num15 : ((num15 < 2f * soft) ? (num15 * num15 / (4f * soft)) : (num15 - soft))) * ContactK;
		float num17 = SSN[3 * num];
		float num18 = SSN[3 * num + 1];
		float num19 = SSN[3 * num + 2];
		float num20 = nx * num17 + ny * num18 + nz * num19;
		float num21 = (SS[3 * num] - num3) * num17 + (SS[3 * num + 1] - num4) * num18 + (SS[3 * num + 2] - num5) * num19;
		byte why = 1;
		if (num20 < -0.05f)
		{
			float num22 = (DepthAt(num, units1) - num21) / (0f - num20);
			if (num22 <= 0f)
			{
				Note(num, 3);
				return false;
			}
			if (num16 > num22)
			{
				num16 = num22;
				why = 3;
			}
		}
		else if (num20 > 0.05f)
		{
			if (num21 <= 0f)
			{
				Note(num, 4);
				return false;
			}
			float num23 = num21 / num20;
			if (num16 > num23)
			{
				num16 = num23;
				why = 4;
			}
		}
		if (PushBudgetM > 0f && num20 < -0.05f)
		{
			float want = num21 + num15 * (0f - num20);
			float num24 = (Budget(want) - num21) / (0f - num20);
			if (num24 <= 0f)
			{
				Note(num, 8);
				return false;
			}
			if (num16 > num24)
			{
				num16 = num24;
				why = 8;
			}
		}
		Note(num, why);
		Press(num);
		int num25 = skinCube[num];
		float num26 = 0f;
		for (int i = 0; i < 8; i++)
		{
			float num27 = skinW[8 * num + i];
			num26 += num27 * num27;
		}
		if (num26 < 1E-12f)
		{
			return false;
		}
		float num28 = num16 / num26;
		float fx = 0f;
		float fy = 0f;
		float fz = 0f;
		if (SolidFriction > 0f && AlongNormal && curIt >= Iterations - GripIters)
		{
			Grip(num, num2, num3, num4, num5, 0f - nx, 0f - ny, 0f - nz, SolidFriction * num16 * (float)Iterations / (float)Math.Max(1, Math.Min(GripIters, Iterations)), out fx, out fy, out fz);
		}
		float num29 = 1f / num26;
		for (int j = 0; j < 8; j++)
		{
			int num30 = cube8[8 * num25 + j];
			float num31 = skinW[8 * num + j];
			x[3 * num30] += (nx * num28 + fx * num29) * num31;
			x[3 * num30 + 1] += (ny * num28 + fy * num29) * num31;
			x[3 * num30 + 2] += (nz * num28 + fz * num29) * num31;
		}
		return false;
	}

	private void Grip(int i, int c, float px, float py, float pz, float snx, float sny, float snz, float lim, out float fx, out float fy, out float fz)
	{
		fx = (fy = (fz = 0f));
		int num = ((c < lastOf.Length) ? lastOf[c] : (-1));
		if (num >= 0 && !float.IsNaN(lastP[3 * i]) && !(lim <= 0f))
		{
			ColliderMove(i, c, num, px, py, pz, out var mx, out var my, out var mz);
			float num2 = px - lastP[3 * i] - mx;
			float num3 = py - lastP[3 * i + 1] - my;
			float num4 = pz - lastP[3 * i + 2] - mz;
			float num5 = num2 * snx + num3 * sny + num4 * snz;
			num2 -= num5 * snx;
			num3 -= num5 * sny;
			num4 -= num5 * snz;
			float num6 = (float)Math.Sqrt(num2 * num2 + num3 * num3 + num4 * num4);
			if (!(num6 < 1E-09f))
			{
				float num7 = ((num6 > lim) ? (lim / num6) : 1f);
				fx = (0f - num2) * num7;
				fy = (0f - num3) * num7;
				fz = (0f - num4) * num7;
			}
		}
	}

	private void ColliderMove(int i, int c, int lc, float px, float py, float pz, out float mx, out float my, out float mz)
	{
		int num = 14 * c;
		int num2 = 14 * lc;
		if (cColRows[num] == 0f && lastCol[num2] == 0f)
		{
			float num3 = cColRows[num + 1];
			float num4 = cColRows[num + 2];
			float num5 = cColRows[num + 3];
			float num6 = cColRows[num + 4] - num3;
			float num7 = cColRows[num + 5] - num4;
			float num8 = cColRows[num + 6] - num5;
			float num9 = num6 * num6 + num7 * num7 + num8 * num8;
			float num10 = ((num9 < 1E-18f) ? 0f : (((px - num3) * num6 + (py - num4) * num7 + (pz - num5) * num8) / num9));
			num10 = ((num10 < 0f) ? 0f : ((num10 > 1f) ? 1f : num10));
			float num11 = lastCol[num2 + 1] + (lastCol[num2 + 4] - lastCol[num2 + 1]) * num10;
			float num12 = lastCol[num2 + 2] + (lastCol[num2 + 5] - lastCol[num2 + 2]) * num10;
			float num13 = lastCol[num2 + 3] + (lastCol[num2 + 6] - lastCol[num2 + 3]) * num10;
			mx = num3 + num6 * num10 - num11;
			my = num4 + num7 * num10 - num12;
			mz = num5 + num8 * num10 - num13;
		}
		else
		{
			mx = (my = (mz = 0f));
			int num14 = ((cColRows[num] == 0f) ? 2 : 4);
			for (int j = 0; j < num14; j++)
			{
				mx += cColRows[num + 1 + 3 * j] - lastCol[num2 + 1 + 3 * j];
				my += cColRows[num + 2 + 3 * j] - lastCol[num2 + 2 + 3 * j];
				mz += cColRows[num + 3 + 3 * j] - lastCol[num2 + 3 + 3 * j];
			}
			mx /= num14;
			my /= num14;
			mz /= num14;
		}
	}

	private void Press(int i)
	{
		for (int j = 0; j < 3; j++)
		{
			if (sampW[3 * i + j] > 0f)
			{
				Pressed[sampV[3 * i + j]] = true;
			}
		}
	}

	private void Note(int i, byte why)
	{
		if (Why == null || curIt != Iterations - 1)
		{
			return;
		}
		for (int j = 0; j < 3; j++)
		{
			int num = sampV[3 * i + j];
			if (sampW[3 * i + j] > 0f && why > Why[num])
			{
				Why[num] = why;
			}
		}
	}

	private void Clusters()
	{
		int num = clStart.Length - 1;
		Array.Clear(clAcc, 0, clAcc.Length);
		Array.Clear(clCnt, 0, clCnt.Length);
		for (int i = 0; i < num; i++)
		{
			int num2 = clStart[i];
			int num3 = clStart[i + 1];
			float num4 = 1f / (float)(num3 - num2);
			float num5 = 0f;
			float num6 = 0f;
			float num7 = 0f;
			float num8 = 0f;
			float num9 = 0f;
			float num10 = 0f;
			for (int j = num2; j < num3; j++)
			{
				int num11 = 3 * clNodes[j];
				num5 += x[num11];
				num6 += x[num11 + 1];
				num7 += x[num11 + 2];
				num8 += R[num11];
				num9 += R[num11 + 1];
				num10 += R[num11 + 2];
			}
			num5 *= num4;
			num6 *= num4;
			num7 *= num4;
			num8 *= num4;
			num9 *= num4;
			num10 *= num4;
			float[] array = clA;
			Array.Clear(array, 0, 9);
			for (int k = num2; k < num3; k++)
			{
				int num12 = 3 * clNodes[k];
				float num13 = x[num12] - num5;
				float num14 = x[num12 + 1] - num6;
				float num15 = x[num12 + 2] - num7;
				float num16 = R[num12] - num8;
				float num17 = R[num12 + 1] - num9;
				float num18 = R[num12 + 2] - num10;
				array[0] += num13 * num16;
				array[1] += num13 * num17;
				array[2] += num13 * num18;
				array[3] += num14 * num16;
				array[4] += num14 * num17;
				array[5] += num14 * num18;
				array[6] += num15 * num16;
				array[7] += num15 * num17;
				array[8] += num15 * num18;
			}
			float[] array2 = clR;
			ExtractRotation(array, clQuat, 4 * i, 2, array2);
			for (int l = num2; l < num3; l++)
			{
				int num19 = clNodes[l];
				int num20 = 3 * num19;
				float num21 = R[num20] - num8;
				float num22 = R[num20 + 1] - num9;
				float num23 = R[num20 + 2] - num10;
				clAcc[num20] += num5 + array2[0] * num21 + array2[1] * num22 + array2[2] * num23;
				clAcc[num20 + 1] += num6 + array2[3] * num21 + array2[4] * num22 + array2[5] * num23;
				clAcc[num20 + 2] += num7 + array2[6] * num21 + array2[7] * num22 + array2[8] * num23;
				clCnt[num19]++;
			}
		}
		for (int m = 0; m < clCnt.Length; m++)
		{
			int num24 = clCnt[m];
			if (num24 != 0)
			{
				float num25 = CoarseK / (float)num24;
				x[3 * m] += num25 * (clAcc[3 * m] - (float)num24 * x[3 * m]);
				x[3 * m + 1] += num25 * (clAcc[3 * m + 1] - (float)num24 * x[3 * m + 1]);
				x[3 * m + 2] += num25 * (clAcc[3 * m + 2] - (float)num24 * x[3 * m + 2]);
			}
		}
	}

	private void CubePass(SbContactPar par, bool shape)
	{
		if (!ParCubes)
		{
			if (shape)
			{
				for (int i = 0; i < nCube; i++)
				{
					CubeShape(i, parG, 0);
				}
			}
			else
			{
				for (int j = 0; j < nCube; j++)
				{
					CubeVolume(j, parG);
				}
			}
			return;
		}
		if (shapeBody == null)
		{
			shapeBody = delegate(int a, int b, int w)
			{
				for (int m = a; m < b; m++)
				{
					CubeShape(colOrder[m], parG, w);
				}
			};
			volBody = delegate(int a, int b, int w)
			{
				for (int l = a; l < b; l++)
				{
					CubeVolume(colOrder[l], parG);
				}
			};
		}
		for (int k = 0; k < 8; k++)
		{
			SbContactPar.For(par, colStart[k], colStart[k + 1], shape ? shapeBody : volBody);
		}
	}

	private static void SplineW(float t, float[] w, int o)
	{
		float num = t * t;
		float num2 = num * t;
		float num3 = 1f - t;
		w[o] = num3 * num3 * num3 / 6f;
		w[o + 1] = (3f * num2 - 6f * num + 4f) / 6f;
		w[o + 2] = (-3f * num2 + 3f * num + 3f * t + 1f) / 6f;
		w[o + 3] = num2 / 6f;
	}

	private void CubeShape(int e, float g, int w)
	{
		if (w >= cAw.Length)
		{
			lock (this)
			{
				if (w >= cAw.Length)
				{
					float[][] array = new float[w + 1][];
					float[][] array2 = new float[w + 1][];
					for (int i = 0; i <= w; i++)
					{
						array[i] = ((i < cAw.Length) ? cAw[i] : new float[9]);
						array2[i] = ((i < cRotw.Length) ? cRotw[i] : new float[9]);
					}
					cRotw = array2;
					cAw = array;
				}
			}
		}
		float[] array3 = cAw[w];
		float[] array4 = cRotw[w];
		int num = 8 * e;
		int num2 = 24 * e;
		float num3 = 0f;
		float num4 = 0f;
		float num5 = 0f;
		for (int j = 0; j < 8; j++)
		{
			int num6 = cube8[num + j];
			num3 += x[3 * num6];
			num4 += x[3 * num6 + 1];
			num5 += x[3 * num6 + 2];
		}
		num3 *= 0.125f;
		num4 *= 0.125f;
		num5 *= 0.125f;
		float[] array5 = array3;
		Array.Clear(array5, 0, 9);
		for (int k = 0; k < 8; k++)
		{
			int num7 = cube8[num + k];
			int num8 = num2 + 3 * k;
			float num9 = x[3 * num7] - num3;
			float num10 = x[3 * num7 + 1] - num4;
			float num11 = x[3 * num7 + 2] - num5;
			float num12 = cubeQ[num8];
			float num13 = cubeQ[num8 + 1];
			float num14 = cubeQ[num8 + 2];
			array5[0] += num9 * num12;
			array5[1] += num9 * num13;
			array5[2] += num9 * num14;
			array5[3] += num10 * num12;
			array5[4] += num10 * num13;
			array5[5] += num10 * num14;
			array5[6] += num11 * num12;
			array5[7] += num11 * num13;
			array5[8] += num11 * num14;
		}
		float[] array6 = array4;
		ExtractRotation(array5, quat, 4 * e, RotIters, array6);
		float num15 = ShapeK * kstiff[e] * Stiffness * ((CubeMaterial != null) ? CubeMaterial[e] : 1f);
		if (num15 > 0.9f)
		{
			num15 = 0.9f;
		}
		for (int l = 0; l < 8; l++)
		{
			int num16 = cube8[num + l];
			int num17 = num2 + 3 * l;
			float num18 = cubeQ[num17];
			float num19 = cubeQ[num17 + 1];
			float num20 = cubeQ[num17 + 2];
			float num21 = num3 + array6[0] * num18 + array6[1] * num19 + array6[2] * num20;
			float num22 = num4 + array6[3] * num18 + array6[4] * num19 + array6[5] * num20;
			float num23 = num5 + array6[6] * num18 + array6[7] * num19 + array6[8] * num20;
			x[3 * num16] += num15 * (num21 - x[3 * num16]);
			x[3 * num16 + 1] += num15 * (num22 - x[3 * num16 + 1]);
			x[3 * num16 + 2] += num15 * (num23 - x[3 * num16 + 2]);
		}
		CubeVolume(e, g);
	}

	private void CubeVolume(int e, float g)
	{
		int num = 8 * e;
		float num2 = 0f;
		float num3 = 0f;
		float num4 = 0f;
		float num5 = 0f;
		float num6 = 0f;
		float num7 = 0f;
		float num8 = 0f;
		float num9 = 0f;
		float num10 = 0f;
		for (int i = 0; i < 8; i++)
		{
			int num11 = cube8[num + i];
			float num12 = (float)(2 * CX[i] - 1) * g;
			float num13 = (float)(2 * CY[i] - 1) * g;
			float num14 = (float)(2 * CZ[i] - 1) * g;
			float num15 = x[3 * num11];
			float num16 = x[3 * num11 + 1];
			float num17 = x[3 * num11 + 2];
			num2 += num15 * num12;
			num3 += num15 * num13;
			num4 += num15 * num14;
			num5 += num16 * num12;
			num6 += num16 * num13;
			num7 += num16 * num14;
			num8 += num17 * num12;
			num9 += num17 * num13;
			num10 += num17 * num14;
		}
		float num18 = num6 * num10 - num7 * num9;
		float num19 = num7 * num8 - num5 * num10;
		float num20 = num5 * num9 - num6 * num8;
		float num21 = num4 * num9 - num3 * num10;
		float num22 = num2 * num10 - num4 * num8;
		float num23 = num3 * num8 - num2 * num9;
		float num24 = num3 * num7 - num4 * num6;
		float num25 = num4 * num5 - num2 * num7;
		float num26 = num2 * num6 - num3 * num5;
		float num27 = num2 * num18 + num3 * num19 + num4 * num20 - detR[e];
		float num28 = 0f;
		for (int j = 0; j < 8; j++)
		{
			float num29 = (float)(2 * CX[j] - 1) * g;
			float num30 = (float)(2 * CY[j] - 1) * g;
			float num31 = (float)(2 * CZ[j] - 1) * g;
			float num32 = num18 * num29 + num19 * num30 + num20 * num31;
			float num33 = num21 * num29 + num22 * num30 + num23 * num31;
			float num34 = num24 * num29 + num25 * num30 + num26 * num31;
			num28 += num32 * num32 + num33 * num33 + num34 * num34;
		}
		if (num28 > 1E-30f)
		{
			float num35 = (0f - num27) / num28 * VolumeK;
			for (int k = 0; k < 8; k++)
			{
				int num36 = cube8[num + k];
				float num37 = (float)(2 * CX[k] - 1) * g;
				float num38 = (float)(2 * CY[k] - 1) * g;
				float num39 = (float)(2 * CZ[k] - 1) * g;
				x[3 * num36] += (num18 * num37 + num19 * num38 + num20 * num39) * num35;
				x[3 * num36 + 1] += (num21 * num37 + num22 * num38 + num23 * num39) * num35;
				x[3 * num36 + 2] += (num24 * num37 + num25 * num38 + num26 * num39) * num35;
			}
		}
	}

	private float DetF(float[] P, int e, float g)
	{
		int num = 8 * e;
		float num2 = 0f;
		float num3 = 0f;
		float num4 = 0f;
		float num5 = 0f;
		float num6 = 0f;
		float num7 = 0f;
		float num8 = 0f;
		float num9 = 0f;
		float num10 = 0f;
		for (int i = 0; i < 8; i++)
		{
			int num11 = cube8[num + i];
			float num12 = (float)(2 * CX[i] - 1) * g;
			float num13 = (float)(2 * CY[i] - 1) * g;
			float num14 = (float)(2 * CZ[i] - 1) * g;
			float num15 = P[3 * num11];
			float num16 = P[3 * num11 + 1];
			float num17 = P[3 * num11 + 2];
			num2 += num15 * num12;
			num3 += num15 * num13;
			num4 += num15 * num14;
			num5 += num16 * num12;
			num6 += num16 * num13;
			num7 += num16 * num14;
			num8 += num17 * num12;
			num9 += num17 * num13;
			num10 += num17 * num14;
		}
		return num2 * (num6 * num10 - num7 * num9) - num3 * (num5 * num10 - num7 * num8) + num4 * (num5 * num9 - num6 * num8);
	}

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

	internal static void ExtractRotation(float[] A, float[] q, int o, int iters, float[] R)
	{
		for (int i = 0; i < iters; i++)
		{
			QuatMatrix(q, o, R);
			float num = R[3] * A[6] - R[6] * A[3] + (R[4] * A[7] - R[7] * A[4]) + (R[5] * A[8] - R[8] * A[5]);
			float num2 = R[6] * A[0] - R[0] * A[6] + (R[7] * A[1] - R[1] * A[7]) + (R[8] * A[2] - R[2] * A[8]);
			float num3 = R[0] * A[3] - R[3] * A[0] + (R[1] * A[4] - R[4] * A[1]) + (R[2] * A[5] - R[5] * A[2]);
			float num4 = Math.Abs(R[0] * A[0] + R[3] * A[3] + R[6] * A[6] + R[1] * A[1] + R[4] * A[4] + R[7] * A[7] + R[2] * A[2] + R[5] * A[5] + R[8] * A[8]) + 1E-09f;
			num /= num4;
			num2 /= num4;
			num3 /= num4;
			float num5 = (float)Math.Sqrt(num * num + num2 * num2 + num3 * num3);
			if (num5 < 1E-09f)
			{
				break;
			}
			float num6 = 0.5f * num5;
			float num8;
			float num9;
			if (num6 < 0.25f)
			{
				float num7 = num6 * num6;
				num8 = 0.5f * (1f - num7 * (1f / 6f) * (1f - num7 * 0.05f));
				num9 = 1f - num7 * 0.5f * (1f - num7 * (1f / 12f));
			}
			else
			{
				num8 = (float)Math.Sin(num6) / num5;
				num9 = (float)Math.Cos(num6);
			}
			float num10 = num * num8;
			float num11 = num2 * num8;
			float num12 = num3 * num8;
			float num13 = q[o];
			float num14 = q[o + 1];
			float num15 = q[o + 2];
			float num16 = q[o + 3];
			float num17 = num9 * num13 - num10 * num14 - num11 * num15 - num12 * num16;
			float num18 = num9 * num14 + num10 * num13 + num11 * num16 - num12 * num15;
			float num19 = num9 * num15 - num10 * num16 + num11 * num13 + num12 * num14;
			float num20 = num9 * num16 + num10 * num15 - num11 * num14 + num12 * num13;
			float num21 = (float)Math.Sqrt(num17 * num17 + num18 * num18 + num19 * num19 + num20 * num20);
			if (!(num21 > 0f))
			{
				q[o] = 1f;
				q[o + 1] = (q[o + 2] = (q[o + 3] = 0f));
				break;
			}
			q[o] = num17 / num21;
			q[o + 1] = num18 / num21;
			q[o + 2] = num19 / num21;
			q[o + 3] = num20 / num21;
		}
		QuatMatrix(q, o, R);
	}

	private static void QuatMatrix(float[] q, int o, float[] R)
	{
		float num = q[o];
		float num2 = q[o + 1];
		float num3 = q[o + 2];
		float num4 = q[o + 3];
		R[0] = 1f - 2f * (num3 * num3 + num4 * num4);
		R[1] = 2f * (num2 * num3 - num * num4);
		R[2] = 2f * (num2 * num4 + num * num3);
		R[3] = 2f * (num2 * num3 + num * num4);
		R[4] = 1f - 2f * (num2 * num2 + num4 * num4);
		R[5] = 2f * (num3 * num4 - num * num2);
		R[6] = 2f * (num2 * num4 - num * num3);
		R[7] = 2f * (num3 * num4 + num * num2);
		R[8] = 1f - 2f * (num2 * num2 + num3 * num3);
	}

	private static SbV3 SmallestEigen(double[] C)
	{
		double[] array = (double[])C.Clone();
		double[] array2 = new double[9] { 1.0, 0.0, 0.0, 0.0, 1.0, 0.0, 0.0, 0.0, 1.0 };
		for (int i = 0; i < 30; i++)
		{
			if (array[1] * array[1] + array[2] * array[2] + array[5] * array[5] < 1E-24)
			{
				break;
			}
			for (int j = 0; j < 2; j++)
			{
				for (int k = j + 1; k < 3; k++)
				{
					double num = array[j * 3 + k];
					if (!(Math.Abs(num) < 1E-30))
					{
						double num2 = array[j * 3 + j];
						double num3 = (array[k * 3 + k] - num2) / (2.0 * num);
						double num4 = (double)Math.Sign(num3) / (Math.Abs(num3) + Math.Sqrt(num3 * num3 + 1.0));
						if (num3 == 0.0)
						{
							num4 = 1.0;
						}
						double num5 = 1.0 / Math.Sqrt(num4 * num4 + 1.0);
						double num6 = num4 * num5;
						for (int l = 0; l < 3; l++)
						{
							double num7 = array[l * 3 + j];
							double num8 = array[l * 3 + k];
							array[l * 3 + j] = num5 * num7 - num6 * num8;
							array[l * 3 + k] = num6 * num7 + num5 * num8;
						}
						for (int m = 0; m < 3; m++)
						{
							double num9 = array[j * 3 + m];
							double num10 = array[k * 3 + m];
							array[j * 3 + m] = num5 * num9 - num6 * num10;
							array[k * 3 + m] = num6 * num9 + num5 * num10;
						}
						for (int n = 0; n < 3; n++)
						{
							double num11 = array2[n * 3 + j];
							double num12 = array2[n * 3 + k];
							array2[n * 3 + j] = num5 * num11 - num6 * num12;
							array2[n * 3 + k] = num6 * num11 + num5 * num12;
						}
					}
				}
			}
		}
		int num13 = 0;
		for (int num14 = 1; num14 < 3; num14++)
		{
			if (array[num14 * 3 + num14] < array[num13 * 3 + num13])
			{
				num13 = num14;
			}
		}
		SbV3 sbV = new SbV3((float)array2[num13], (float)array2[3 + num13], (float)array2[6 + num13]);
		float num15 = (float)Math.Sqrt(sbV.Sqr);
		if (!(num15 > 0f))
		{
			return new SbV3(0f, 0f, 1f);
		}
		return sbV * (1f / num15);
	}

	private static bool Invert4(double[] m, double[] inv)
	{
		double[] array = new double[32];
		for (int i = 0; i < 4; i++)
		{
			for (int j = 0; j < 4; j++)
			{
				array[i * 8 + j] = m[i * 4 + j];
			}
			array[i * 8 + 4 + i] = 1.0;
		}
		for (int k = 0; k < 4; k++)
		{
			int num = k;
			for (int l = k + 1; l < 4; l++)
			{
				if (Math.Abs(array[l * 8 + k]) > Math.Abs(array[num * 8 + k]))
				{
					num = l;
				}
			}
			if (Math.Abs(array[num * 8 + k]) < 1E-20)
			{
				return false;
			}
			if (num != k)
			{
				for (int n = 0; n < 8; n++)
				{
					double num2 = array[k * 8 + n];
					array[k * 8 + n] = array[num * 8 + n];
					array[num * 8 + n] = num2;
				}
			}
			double num3 = array[k * 8 + k];
			for (int num4 = 0; num4 < 8; num4++)
			{
				array[k * 8 + num4] /= num3;
			}
			for (int num5 = 0; num5 < 4; num5++)
			{
				if (num5 == k)
				{
					continue;
				}
				double num6 = array[num5 * 8 + k];
				if (num6 != 0.0)
				{
					for (int num7 = 0; num7 < 8; num7++)
					{
						array[num5 * 8 + num7] -= num6 * array[k * 8 + num7];
					}
				}
			}
		}
		for (int num8 = 0; num8 < 4; num8++)
		{
			for (int num9 = 0; num9 < 4; num9++)
			{
				inv[num8 * 4 + num9] = array[num8 * 8 + 4 + num9];
			}
		}
		return true;
	}

	private static int Clamp(int v, int a, int b)
	{
		if (v >= a)
		{
			if (v <= b)
			{
				return v;
			}
			return b;
		}
		return a;
	}

	private static SbV3 Cross(SbV3 a, SbV3 b)
	{
		return new SbV3(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x);
	}

	private static float RayTri(SbV3 o, SbV3 d, SbV3 a, SbV3 b, SbV3 c)
	{
		SbV3 sbV = b - a;
		SbV3 sbV2 = c - a;
		SbV3 b2 = Cross(d, sbV2);
		float num = SbV3.Dot(sbV, b2);
		if (Math.Abs(num) < 1E-20f)
		{
			return -1f;
		}
		float num2 = 1f / num;
		SbV3 a2 = o - a;
		float num3 = SbV3.Dot(a2, b2) * num2;
		if (num3 < 0f || num3 > 1f)
		{
			return -1f;
		}
		SbV3 b3 = Cross(a2, sbV);
		float num4 = SbV3.Dot(d, b3) * num2;
		if (num4 < 0f || num3 + num4 > 1f)
		{
			return -1f;
		}
		return SbV3.Dot(sbV2, b3) * num2;
	}

	private float DepthAt(int k, float units)
	{
		float num = 0f;
		for (int i = 0; i < 3; i++)
		{
			float num2 = sampW[3 * k + i];
			if (num2 > 0f)
			{
				num += num2 * thick[sampV[3 * k + i]];
			}
		}
		return Math.Min(DepthM, ThickK * num) * units;
	}

	private static float Clamp01(float v)
	{
		if (!(v < 0f))
		{
			if (!(v > 1f))
			{
				return v;
			}
			return 1f;
		}
		return 0f;
	}
}
