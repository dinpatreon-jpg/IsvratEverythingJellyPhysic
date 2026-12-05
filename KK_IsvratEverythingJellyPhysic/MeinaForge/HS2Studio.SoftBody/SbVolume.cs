using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using BepInEx;
using UnityEngine;

namespace HS2Studio.SoftBody;

internal class SbVolume
{
	protected SbVolumeCage cage;

	protected SbVolumeCore bindingCore;

	internal SbVolumeCore Core;

	internal SbVolumeMotion Motion;

	internal SbTissueField Frame;

	internal float Mu;

	internal float Viscosity;

	internal float Inertia;

	/// <summary>The mesh breast's drive, for every scene at once; contact
	/// (hands pressing) is not scaled. The motion amount is a linear gain on
	/// the volume's displacement (SbVolumeMotion.BuildPose: x = rest + (x -
	/// rest) * amount, only softened above 1), so this is the share of the
	/// motion. The user asked for 20 % of the old motion (1.0 -> 0.2); 1.0.4
	/// tripled it by mistake (the breast that stood still was on bones) and it
	/// flew around - 1.0.5: 0.25.</summary>
	internal static float BreastDrive = 0.25f;

	internal float MinX;

	internal float MaxX;

	internal float MinY;

	internal float MaxY;

	internal float Depth;

	internal float RestCageAdjustment;

	private bool acceptRepair;

	protected SbV3[] local;

	protected SbV3[] render;

	private int[] sampleIds;

	private int[] sampleStarts;

	private float[] sampleWeights;

	private int[] vertexIds;

	private int[] vertexStarts;

	private int[] vertexNodes;

	private int[] vertexRow;

	private float[] vertexWeights;

	private float[] vertexBlend;

	protected SbShell shell;

	internal bool SurfaceCoverage;

	private float density = 1000f;

	private float lastRootSupport = -1f;

	private float following = 50f;

	private float forceTransfer = 1f;

	private SbPoseGravity poseGravity;

	internal float SolveMs;

	internal int ResetRequested;

	/// <summary>1.0.7: resting, like the leg lattices (SbLowerTissue.SleepNow).
	/// A breast that has settled, on a body that does not move and with
	/// nothing near it, keeps its settled shape (sag included) and skips the
	/// solve - about half of the mesh engine's cost per character. It wakes
	/// in the same frame the body moves or tilts, a setting changes or a
	/// contact shape comes near.</summary>
	internal bool Asleep;

	private int restQuiet;

	private SbV3[] restAt;

	private SbV3 restLoad;

	private float restKey;

	private int restResets;

	private Vector3 restLo;

	private Vector3 restHi;

	/// <summary>Settled: the tissue moves slower than this (m/s)...</summary>
	internal const float RestSpeed = 0.0004f;

	/// <summary>...for this many frames in a row.</summary>
	internal const int RestFrames = 45;

	/// <summary>Wake when a node's rest point moved this far (m)...</summary>
	internal const float RestMove = 0.0004f;

	/// <summary>...or a contact shape comes this close (m).</summary>
	internal const float RestReach = 0.03f;

	internal int ResetTranslation;

	internal int ResetRotation;

	internal int ResetEmergency;

	/// <summary>1.0.16: times the breast was started again because a cell of
	/// it stayed turned inside out (SbChara logs each one).</summary>
	internal int FoldResets;

	private float foldTime;

	/// <summary>Time (s) without a fold since the last fold restart. One
	/// restart, then none until the breast has been fold-free for
	/// FoldClearS: a pose that folds it by itself (lying on the chest) is not
	/// restarted every half second.</summary>
	private float foldClear = float.MaxValue;

	/// <summary>How long (s) a fold may last before the breast is started
	/// again, and the least displacement (m) that counts as one - a breast
	/// at rest is not "stuck".</summary>
	private const float FoldHoldS = 0.5f;

	private const float FoldClearS = 1f;

	private const float FoldMinDisplacement = 0.01f;

	private int ownerChanges;

	internal float BulkModulus = 67500f;

	private Quaternion solvedRotation = Quaternion.identity;

	private bool turnDisplay;

	private Vector3 turnX;

	private Vector3 turnY;

	private Vector3 turnZ;

	internal int ContactBits;

	internal int ContactNear;

	internal float ContactImprintMaxMm;

	internal float ContactMs;

	internal float ContactBeginMs;

	internal float ContactAreaMm2;

	internal float ContactHz;

	internal static bool ContactPressOn = true;

	internal static bool ContactImprintOn = true;

	internal static float ContactSkinMm = 1.5f;

	private readonly SbContactPush cPush = new SbContactPush();

	private readonly SbContactImprint cImprint = new SbContactImprint();

	private SbSkinRegion cRegionA;

	private SbSkinRegion cRegionB;

	private int[] cRegionOf;

	private int[] cIndexOf;

	private int[] cWeldOf;

	private int[] cWeldStart;

	private int[] cWeldNbr;

	private int cWeldCount;

	private Vector3[] cResidual = new Vector3[0];

	private int[] cTouched = new int[0];

	private int cTouchedCount;

	private bool cResidualOn;

	private SbV3[] cRest = new SbV3[0];

	private SbV3[] cNrm = new SbV3[0];

	private SbV3[] cShown = new SbV3[0];

	private float[] cArea = new float[0];

	private int cResets = -1;

	private readonly SbSurfaceSet cSurface = new SbSurfaceSet();

	private bool cSurfaceOn;

	private float cYield = 50f;

	private SbContactSkin cSkin;

	private SbContactParams cPar = SbContactParams.Standard;

	private SbV3[] cPlE = new SbV3[0];

	private SbV3[] cPlM = new SbV3[0];

	private SbV3[] cPlV = new SbV3[0];

	private float[] cPlS = new float[0];

	private float[] cPlF = new float[0];

	private int[] cPlStamp = new int[0];

	private int cPlNow = 1;

	private int[] cSampleWeld;

	private SbSkinRegion cSampleRegion;

	private int cSampleCount = -1;

	internal float ContactSurfaceMs;

	internal float ContactSolveMs;

	internal static bool ContactDiag;

	internal static bool ContactExactOrigin = true;

	internal static float ContactBlendFloor = 0.02f;

	internal static float ContactCapM = 0.045f;

	internal static bool ContactRawDepth = true;

	internal static float ContactLambdaSurfaceM = 0.009f;

	private SbV3[] cPrevP = new SbV3[0];

	private int[] cPrevAt = new int[0];

	private int cFrame;

	internal float ContactRawMm;

	internal float ContactPushMm;

	internal static float ContactLeadFrames = 1f;

	internal static float SoftLeadFrames = 0f;

	private Vector3 cPoseO;

	private Vector3 cPoseOp;

	private Quaternion cPoseR = Quaternion.identity;

	private Quaternion cPoseRp = Quaternion.identity;

	private bool cPoseOk;

	private readonly float[] cLead = new float[13];

	internal Vector3[] cDiagO = new Vector3[0];

	internal Vector3[] cDiagF = new Vector3[0];

	internal Vector3[] cDiagN = new Vector3[0];

	internal float[] cDiagD = new float[0];

	internal static bool ContactSolidOn = true;

	internal static bool ContactHandsGone;

	internal static int ContactHandsGoneFrame;

	private SbContactSolid cSolid;

	private SbSkinRegion cSolidRegion;

	private SbContactSkin cSolidSkin;

	private bool cSolidActive;

	internal static bool FineLog = false;

	private int cFineLogN;

	private SbContactFlesh cFlesh;

	private SbContactFine cFine;

	private bool cFineTried;

	private SbContactFineShown cFineBack;

	private SbV3[] cFineDw;

	private SbV3[] cFineCarry;

	private SbV3[] cFineP;

	private SbV3[] cFineN;

	private bool[] cFineNeed;

	private int[] cFineRep;

	internal float ContactFineMs;

	private float[] cCol = new float[896];

	private int[] cColKey = new int[64];

	private bool[] cColArm = new bool[64];

	private int cColCount;

	private SbV3[] cSolidS = new SbV3[0];

	private SbV3[] cSolidN = new SbV3[0];

	private SbV3[] cSolidD = new SbV3[0];

	private bool[] cSolidHave = new bool[0];

	internal static float CoupleHz = 4f;

	internal static bool CoupleContactOnly = true;

	internal static float CoupleZeta = 1f;

	internal static float CoupleHoldZeta = 1f;

	internal static float SoftCoupleHz = 6f;

	internal static float SoftCoupleZeta = 0.6f;

	internal static float SoftHoldZeta = 0.5f;

	internal static float SoftCoupleGain = 0.5f;

	internal static float SoftForceA0Cm2 = 40f;

	internal float ContactForceGain;

	internal float ContactForceGainRaw;

	internal float ExitOverMaxMm;

	internal float ExitOverMeanMm;

	internal static float SoftCapHoldS = 1f;

	internal static float SoftAcrossMaxOmegaDt = 1.5f;

	internal static float SoftLocalMaxBoost = 8f;

	internal static float SoftFocusMinMm = 12f;

	internal float FocusBoost;

	internal float FocusBoostWant;

	private float[] cLocal = new float[0];

	private float[] cLocalW0 = new float[0];

	private int[] cLocalList = new int[0];

	private float cLocalBoost = 1f;

	internal static float SoftStableOmegaH = 0.9f;

	internal static float PullStepStrain = 0.06f;

	internal static float PullStepMaxHz = 360f;

	internal float PullStepHz;

	internal float PullStepNow;

	internal float PullScale = 1f;

	private float cPullScale = 1f;

	internal static bool SoftColliderPull = true;

	internal static float SoftExitAreaCm2 = 20f;

	internal static bool ExitLive = true;

	private SbV3[] cExE = new SbV3[0];

	private float[] cExO = new float[0];

	private float[] cExA = new float[0];

	private float[] cDeltaW = new float[0];

	private int cExN;

	private float cExitA;

	private float cExitS = 1f;

	private SbV3 cExT0;

	private bool cExitOn;

	private float[] cColA = new float[0];

	private SbV3[] cSampleE = new SbV3[0];

	private int[] cSampleS = new int[1];

	private int[] cSampleK = new int[0];

	private float[] cSampleW = new float[0];

	private int cHits;

	private int[] cHitC = new int[0];

	private float[] cHitT = new float[0];

	private SbV3[] cHitE = new SbV3[0];

	private float cExitA0;

	private float[] cColBox = new float[0];

	private float[] cColAll = new float[6];

	private float[] cSlabFlat = new float[0];

	private bool[] cSlabOk = new bool[0];

	private SbV3[] cSampleP = new SbV3[0];

	private SbV3[] cColOut = new SbV3[0];

	private float exitGain = 1f;

	private float cFrameDt = 1f / 60f;

	private float cCapDt = 1f / 60f;

	private readonly Dictionary<int, SbV3> cColOutPrev = new Dictionary<int, SbV3>();

	internal static float SoftExitTurnDeg = 15f;

	internal static float SoftExitFadeMm = 4f;

	private float cCoupleZeta = 1f;

	private float cHoldZeta = 1f;

	internal static float CoupleSupportK = 0f;

	internal static float CoupleSupportM = 0.003f;

	internal static bool CoupleAffine = true;

	internal static double CoupleOverK = 1.0;

	internal static int CoupleOverIters = 3;

	private readonly double[] cAffM = new double[16];

	private readonly double[] cAffR = new double[12];

	internal static double CoupleKneeM = 0.0;

	internal static double CoupleBudgetM = 0.01;

	internal static double CoupleChestM = 0.0;

	internal static double CoupleChestSlide = 0.7;

	private double[] chestF;

	internal static bool CoupleIsochoric = true;

	internal static double CoupleDetTarget = 1.0;

	private readonly double[] cIsoF = new double[9];

	private readonly double[] cIsoS = new double[9];

	private readonly double[] cIsoA = new double[9];

	private readonly double[] cIsoV = new double[9];

	private readonly double[] cIsoT = new double[9];

	private readonly double[] cIsoL = new double[3];

	private readonly double[] cIsoW = new double[3];

	private SbV3[] cCoupleT = new SbV3[0];

	private SbV3[] cCoupleX0 = new SbV3[0];

	private float cCoupleOmega;

	private SbV3[] cCoupleAcc = new SbV3[0];

	private float[] cCoupleW = new float[0];

	private int[] cCoupleWeld;

	private float[] cCoupleBary;

	private SbSkinRegion cCoupleRegion;

	private Action<float> cCoupleFn;

	private Action<float> cPushFn;

	internal float ContactCoupleMm;

	internal static bool CoupleLog = false;

	private int cCoupleLogN;

	private double cAffTx;

	private double cAffTy;

	private double cAffTz;

	private int cLogPressed;

	private double cLogPx;

	private double cLogPy;

	private double cLogPz;

	private double cLogArea;

	internal static float MaterialMu = 25f;

	internal static float MaterialPower = 0.3f;

	private int[] cCubeTet;

	private float[] cCubeTmp;

	internal static float FarClearMm = 15f;

	internal static float FarMaxGrow = 1f;

	internal static float FarMaxShare = 0.35f;

	internal float FarRequestMm3;

	internal float FarGivenMm3;

	internal float FarSaturation;

	private float[] fR = new float[0];

	private float[] fPr = new float[0];

	private float[] fPw = new float[0];

	private float[] fT = new float[0];

	private float[] fG = new float[0];

	private float[] fNear = new float[0];

	private bool fOn;

	private int[] fCs;

	private int[] fCi;

	private float[] fCw;

	private float fCsig = -1f;

	internal static float FullMaxShare = 0.2f;

	internal static float FullKnee = 0.15f;

	internal float FullRequestMm3;

	internal float FullGivenMm3;

	private float[] fE = new float[0];

	private float[] fG2 = new float[0];

	private double[] fGB = new double[0];

	private bool[] cOwnRow;

	private SbContactSoft cSoft;

	private SbSkinRegion cSoftRegion;

	private SbContactSkin cSoftSkin;

	private SbRefine cSoftRf;

	private bool cSoftActive;

	private bool cSoftDirty;

	private bool cSoftAll;

	private float cSoftRfEdge;

	private int cSoftRfLevels;

	private bool cSoftReadyLogged;

	private SbV3[] cSoftD = new SbV3[0];

	private SbV3[] cSoftPush = new SbV3[0];

	private bool[] cSoftOn = new bool[0];

	private SbV3[] cFullS = new SbV3[0];

	private SbV3[] cFullN = new SbV3[0];

	private bool[] cFullHave = new bool[0];

	private SbContactProxy cSoftProxy;

	private SbContactProxy cCoupleProxy;

	internal static string SoftRecordDir;

	internal static bool DentShadingOff;

	private BinaryWriter cRec;

	private BinaryWriter cRecH;

	private BinaryWriter cRecD;

	private string cRecDir;

	private float cSoftSign = 1f;

	private SbV3[] cRecN = new SbV3[0];

	private SbV3[] cRecV = new SbV3[0];

	private readonly SbV3[] cHandBox = new SbV3[2];

	private SbObjectScratch cObj;

	internal float ContactObjectMs;

	private SbSurfaceSet cObjSurface;

	private bool cObjOn;

	internal volatile SbObjectBox ObjectBox;
    private int[] cDentNode;

	private float[] cDentW;

	internal static bool ShapeOn = true;

	internal static float ShapeEnd = 0.06f;

	internal static float ShapeKnee = 0.5f;

	internal static float ShapeFreeRoom = 0.35f;

	internal static float ShapeRidge = 0.1f;

	internal static float ShapeCov0 = 0.35f;

	internal static float ShapeCov1 = 0.7f;

	internal static float ShapeGiveMm = 30f;

	internal static float ShapeEaseS = 0.2f;

	internal static float ShapeObj0 = 0.15f;

	internal static float ShapeObj1 = 0.5f;

	internal static float ShapeCovEaseS = 0.15f;

	internal static float ShapeDeep0Mm = 40f;

	internal static float ShapeDeep1Mm = 56f;

	internal static float ShapeOverUpS = 0.3f;

	internal static float ShapeOverHoldS = 1.5f;

	internal static float ShapeOverDownS = 3f;

	internal static float ShapeArm0 = 0.32f;

	internal static float ShapeArm1 = 0.48f;

	internal float ShapeNowMin = 1f;

	internal float ShapeNowMax = 1f;

	internal float ShapeSat;

	internal float ShapeDeepMm;

	internal float ShapeArmShare;

	internal float ShapeOver;

	internal float ShapeObjShare;

	internal float ShapeRelease;

	internal float ShapeStateStrain;

	private float[] shSigned = new float[0];

	private float[] shFull = new float[0];

	private float[] shCov = new float[0];

	private float[] shFree = new float[0];

	private float[] shCovS = new float[0];

	private float[] shPrsPrev = new float[0];

	private int shFullFor = -1;

	private SbShell shFullShell;

	private float shFullMin;

	private float shShown = 1f;

	private float shIdle;

	private float shHold = 1f;

	private float shDt = 1f / 60f;

	private bool shCovOk;

	private bool shState;

	private bool shLive;

	private bool shRan;

	private bool shCovSeed = true;

	private bool shPrsSkip;

	private double shAx;

	private double shAy;

	private double shAz;

	private readonly double[] shF = new double[9];

	private readonly double[] shN = new double[9];

	private readonly double[] shS = new double[9];

	private readonly double[] shV = new double[9];

	private readonly double[] shT = new double[9];

	private readonly double[] shL = new double[3];

	private readonly double[] shW = new double[3];

	private readonly double[] shA = new double[9];

	private readonly double[] shR = new double[9];

	private readonly double[] shM = new double[9];

	private readonly double[] shB = new double[9];

	private readonly double[] shD = new double[9];

	private readonly double[] shDs = new double[9];

	private readonly double[] shPS = new double[9];

	private readonly double[] shPA = new double[9];

	private readonly double[] shPV = new double[9];

	private readonly double[] shPL = new double[3];

	internal static bool CoreContactOn = false;

	internal static float CoreLocalM = 0.012f;

	internal static float CoreContactK = 0.6f;

	internal static float CoreDepthM = 0.1f;

	internal static float CoreFriction = 0.8f;

	private int[] ccList = new int[0];

	private int[] ccNeedC = new int[0];

	private float[] ccNeedA = new float[0];

	private float[] ccNeedB = new float[0];

	private float[] ccP0 = new float[0];

	private float[] ccStartP = new float[0];

	private int ccCount;

	private float[] ccCol = new float[0];

	private float[] ccColA = new float[0];

	private float[] ccColMove = new float[0];

	private float[] ccPrevCol = new float[0];

	private int[] ccPrevKey = new int[0];

	private int ccWarm;

	private int ccPrevCount;

	private int ccStepAt;

	private SbV3[] ccT = new SbV3[0];

	private SbV3[] ccN = new SbV3[0];

	private float[] ccBox = new float[0];

	private Action<float> ccFn;

	private Action<float> ccStepFn;

	private float ccA = 1f;

	private float ccU = 1f;

	private float ccDelta;

	internal float ContactCoreMm;

	private bool[] ccPushed = new bool[0];

	private float[] ccVh = new float[0];

	private float ccDt = 1f / 60f;

	internal virtual bool SolvesAhead => GetType() == typeof(SbVolume);

	internal virtual bool Trivial => false;

	protected virtual void RefreshSurfaceBinding(SbBulk bulk)
	{
	}

	internal virtual void CaptureMain(SbBulk bulk)
	{
	}

	internal void FollowRotation(SbBulk bulk)
	{
		turnDisplay = false;
		if (bulk != null && bulk.Pose.Valid)
		{
			Quaternion rotation = bulk.Pose.Rotation;
			Quaternion quaternion = Quaternion.LookRotation(rotation * bulk.MorphAxisZLocal, rotation * bulk.MorphAxisYLocal);
			if (!(Quaternion.Angle(quaternion, solvedRotation) < 0.01f))
			{
				Quaternion quaternion2 = quaternion * Quaternion.Inverse(solvedRotation);
				turnX = quaternion2 * Vector3.right;
				turnY = quaternion2 * Vector3.up;
				turnZ = quaternion2 * Vector3.forward;
				turnDisplay = true;
			}
		}
	}

	protected static SbV3 V(Vector3 p)
	{
		return new SbV3(p.x, p.y, p.z);
	}

	protected static Vector3 U(SbV3 p)
	{
		return new Vector3(p.x, p.y, p.z);
	}

	private static SbV3 TransformGradient(SbV3 p, SbV3 x, SbV3 y, SbV3 z)
	{
		return new SbV3(x.x * p.x + y.x * p.y + z.x * p.z, x.y * p.x + y.y * p.y + z.y * p.z, x.z * p.x + y.z * p.y + z.z * p.z);
	}

	private static void CreateRegionVolume(SbBulk bulk, ref SbVolume volume)
	{
		if (bulk.RegionId == 1)
		{
			volume = new SbLowerHoldVolume();
		}
		else if (bulk.RegionId == 2)
		{
			volume = new SbLowerTissueVolume();
		}
	}

	protected virtual SbTissueField MakeFrame(SbBulk bulk, SbShell sh, Vector3[] skin)
	{
		Quaternion rotation = bulk.Pose.Rotation;
		Vector3 origin = bulk.Pose.Origin;
		Vector3 vector = rotation * bulk.MorphAxisXLocal;
		Vector3 vector2 = rotation * bulk.MorphAxisYLocal;
		Vector3 vector3 = rotation * bulk.MorphAxisZLocal;
		Vector3 lhs = SbUnits.LenToM(Sample(sh, skin, 0) - origin);
		float num = Mathf.Clamp(Vector3.Dot(lhs, vector3), 0.04f, 0.3f);
		float leanX = Mathf.Clamp(Vector3.Dot(lhs, vector) / num, -1.2f, 1.2f);
		float leanY = Mathf.Clamp(Vector3.Dot(lhs, vector2) / num, -1.2f, 1.2f);
		SbTissueField result = default(SbTissueField);
		result.Origin = origin;
		result.AxisX = vector;
		result.AxisY = vector2;
		result.AxisZ = vector3;
		result.Units = SbUnits.U;
		result.LeanX = leanX;
		result.LeanY = leanY;
		result.Flow = new SbTissueFlow
		{
			Depth = num,
			Rounded = true
		};
		return result;
	}

	internal static void Prepare(SbBulk bulk, SbShell sh, Vector3[] skin, float dt)
	{
		sh.VolumeActive = true;
		SbTissueState sbTissueState = bulk.Tissue;
		if (sbTissueState == null)
		{
			sbTissueState = (bulk.Tissue = new SbTissueState());
		}
		SbVolume volume = sh.Volume;
		bool flag = volume == null;
		if (flag)
		{
			CreateRegionVolume(bulk, ref volume);
			if (volume == null)
			{
				volume = new SbVolume();
			}
			volume.shell = sh;
		}
		if (volume.PrepareOwn(bulk, sh, skin, dt, flag))
		{
			return;
		}
		SbTissueField frame = volume.MakeFrame(bulk, sh, skin);
		Vector3 origin = frame.Origin;
		Vector3 axisX = frame.AxisX;
		Vector3 axisY = frame.AxisY;
		Vector3 axisZ = frame.AxisZ;
		Quaternion quaternion = Quaternion.LookRotation(axisZ, axisY);
		float num = (float)frame.Flow.Depth;
		float leanX = frame.LeanX;
		float leanY = frame.LeanY;
		if (flag)
		{
			volume.Frame = frame;
			volume.Depth = num;
			int cageRefusals = sbTissueState.CageRefusals;
			if (cageRefusals > 30 && cageRefusals % 30 != 0)
			{
				sbTissueState.CageRefusals++;
				ShowPlainSkin(sh);
				return;
			}
			volume.acceptRepair = cageRefusals >= 30;
			try
			{
				volume.Build(sh, skin);
			}
			catch (InvalidOperationException ex)
			{
				sbTissueState.CageRefusals++;
				if (cageRefusals == 0 || cageRefusals == 30)
				{
					sbTissueState.CageNote = ((sbTissueState.CageNote != null) ? (sbTissueState.CageNote + " | ") : "") + bulk.GroupKey + ((cageRefusals == 0) ? " volume rest cage refused: " : " volume rest cage still refused with its repair accepted: ") + ex.Message + (ex.Data.Contains("detail") ? (" (" + ex.Data["detail"]?.ToString() + ")") : "") + ((cageRefusals == 0) ? "; built again from the next frames" : ("; tried again every " + 30 + " frames"));
				}
				ShowPlainSkin(sh);
				return;
			}
			if (sbTissueState.CageRefusals > 0)
			{
				sbTissueState.CageNote = ((sbTissueState.CageNote != null) ? (sbTissueState.CageNote + " | ") : "") + bulk.GroupKey + " volume rest cage built after " + sbTissueState.CageRefusals + " refused frame(s)" + ((volume.RestCageAdjustment > volume.cage.RepairLimit) ? (" with its repair accepted (" + (volume.RestCageAdjustment * 1000f).ToString("F1") + " mm, limit " + (volume.cage.RepairLimit * 1000f).ToString("F1") + " mm)") : "");
				sbTissueState.CageRefusals = 0;
			}
		}
		float num2 = num / volume.Depth;
		float num3 = 1f / Mathf.Sqrt(num2);
		volume.Frame = frame;
		for (int i = 0; i < volume.local.Length; i++)
		{
			SbV3 sbV = volume.local[i];
			sbV.x *= num3;
			sbV.y *= num3;
			sbV.z *= num2;
			Vector3 p = origin / SbUnits.U + axisX * (sbV.x + leanX * sbV.z) + axisY * (sbV.y + leanY * sbV.z) + axisZ * sbV.z;
			volume.Core.Rest[i] = V(p);
		}
		if (!flag && bulk.Pose.OwnerChanges != volume.ownerChanges && volume.Motion != null)
		{
			volume.Motion.Drive.RebaseInput = true;
			volume.Motion.Body.RebaseInput = true;
		}
		volume.ownerChanges = bulk.Pose.OwnerChanges;
		SbGroupSettings settings = bulk.Settings;
		float num4 = (flag ? 1f : (1f - Mathf.Exp((0f - Mathf.Max(0f, dt)) / 0.08f)));
		volume.following += (Mathf.Clamp(settings.ResponseSharpness, 0f, 100f) - volume.following) * num4;
		volume.forceTransfer += (Mathf.Clamp(settings.InertiaTransfer, 0.25f, 4f) - volume.forceTransfer) * num4;
		volume.poseGravity.Configure(settings.PoseGravityUpright, settings.PoseGravityInverted, settings.PoseGravityForward, settings.PoseGravityBack, settings.PoseGravitySide, num4);
		SbVolumeMaterial material = SbVolumeMaterial.Anatomy(settings.JointPhysicsSoftness * 1.7f, settings.QuicknessOffset, settings.Bounce, volume.Core.TotalVolume * 1000f, settings.MassOffset, volume.following);
		volume.Core.InputForceScale = volume.forceTransfer;
		volume.density = material.Density;
		volume.Core.SetDensity(volume.density);
		volume.Mu = material.Mu;
		volume.BulkModulus = material.Bulk;
		volume.Core.LocalBulk = material.LocalBulk;
		volume.Core.Hardening = material.Hardening;
		volume.Viscosity = material.Viscosity;
		volume.Core.Drag = material.Drag;
		volume.Core.SimulationHz = material.Hz;
		volume.Core.MotionTimeScale = material.Speed;
		volume.Core.InputResponseTime = material.InputResponseTime;
		volume.Core.WorkAwareDamping = true;
		volume.Core.SupportHz = material.SupportHz * Mathf.Lerp(0.8f, 1.2f, settings.RootFirmness);
		volume.Core.ModalDamping = material.ModalDamping;
		volume.Core.ModalDecayRate = material.ModalDecayRate;
		volume.Core.SecondOrder = true;
		volume.Core.FiberHardening = material.FiberHardening * Mathf.Lerp(0.65f, 1.35f, settings.RootFirmness);
		float num5 = num;
		if (bulk.Pose.ShapeTipEdit.sqrMagnitude > 0f)
		{
			num5 = Mathf.Clamp(Vector3.Dot(SbUnits.LenToM(Sample(sh, skin, 0) - origin - bulk.Pose.ShapeTipEdit), axisZ), 0.04f, 0.3f);
		}
		volume.Core.LargeMotionDamping = Mathf.Clamp(settings.LargeMotionDamping, 0f, 3f);
		volume.Core.MotionScale = num5;
		Vector3 gravity = bulk.Pose.Gravity;
		volume.Core.GravityDirection = V((gravity.sqrMagnitude > 1E-12f) ? gravity.normalized : Vector3.zero);
		Vector3 nativeGravity = bulk.Pose.NativeGravity;
		volume.Core.LoadGravity = ((gravity.sqrMagnitude > 1E-12f) ? (volume.poseGravity.Apply(V(nativeGravity), V(axisX), V(axisY), V(axisZ * bulk.AnatZSign)) * (9.80665f / gravity.magnitude)) : default(SbV3));
		volume.Core.GravitySpan = 2f * num5;
		volume.Core.RecoilLoss = 0f;
		volume.Inertia = Mathf.Clamp(settings.MotionAmount * ((bulk.Owner != null) ? bulk.Owner.MeshGain((!bulk.IsMune) ? 1 : 0) : 1f) * (bulk.IsMune ? SbStyle.BreastDrive(settings.Style) : 1f), 0f, 6f);
		volume.Core.AxisX = V(axisX);
		volume.Core.AxisZ = V(axisZ);
		// 1.0.11: the breast's Squash / Sideways push sliders (the body's
		// front-back and side motion it takes in; 1 = all of it) and Keep
		// shape (no flattening against the chest, on the drawn breast).
		volume.Core.Sway = bulk.IsMune ? Mathf.Clamp(settings.ShapeSway, 0f, 1.5f) : 1f;
		volume.Core.Squash = bulk.IsMune ? Mathf.Clamp(settings.ShapeSquash, 0f, 1.5f) : 1f;
		volume.Core.Stretch = 1f;
		volume.Motion.KeepShape = bulk.IsMune ? Mathf.Clamp01(settings.KeepShape) : 0f;
		float num6 = Mathf.Clamp01(settings.RootFirmness);
		float surfaceRatio = 1f;
		SbV3 x = V((axisX - axisZ * leanX) / num3);
		SbV3 y = V((axisY - axisZ * leanY) / num3);
		SbV3 z = V(axisZ / num2);
		volume.Motion.Surface.SetFrame(x, y, z);
		bool flag2 = num6 != volume.lastRootSupport;
		for (int j = 0; j < volume.Core.Tets.Length; j++)
		{
			ref SbVolumeCore.Tet reference = ref volume.Core.Tets[j];
			ref SbVolumeCore.Tet reference2 = ref volume.bindingCore.Tets[j];
			reference.G1 = TransformGradient(reference2.G1, x, y, z);
			reference.G2 = TransformGradient(reference2.G2, x, y, z);
			reference.G3 = TransformGradient(reference2.G3, x, y, z);
			if (flag2)
			{
				float depth = (volume.cage.FreeDepth[reference.A] + volume.cage.FreeDepth[reference.B] + volume.cage.FreeDepth[reference.C] + volume.cage.FreeDepth[reference.D]) * 0.25f;
				reference.Stiffness = SbVolumeCore.MaterialStiffness(depth, num6, surfaceRatio);
			}
		}
		volume.lastRootSupport = num6;
		volume.Motion.ConfigureAnatomy(volume.cage, settings.InternalMobility, SbVolumeScale.DirectionUnits(settings.VerticalCompliance), SbVolumeScale.DirectionUnits(settings.HorizontalCompliance), SbVolumeScale.DirectionUnits(settings.ForwardCompliance), material, settings.MaterialVariation, settings.LocalViscoelasticity * 3.1622777f);
		volume.Motion.Contour.Enabled = settings.ContourEnabled;
		volume.Motion.Contour.TipStrength = settings.TipRounding;
		volume.Motion.Contour.TipWidth = settings.TipRoundingWidth;
		volume.Motion.ReboundAmount = settings.ReboundAmount;
		volume.Motion.ReboundProfile.Configure(settings.ReboundProfileEnabled, settings.ReboundRoot, settings.ReboundQuarter, settings.ReboundMiddle, settings.ReboundOuter, settings.ReboundTip);
		volume.Motion.MotionProfile.Configure(settings.MotionProfileEnabled, settings.MotionRoot, settings.MotionQuarter, settings.MotionMiddle, settings.MotionOuter, settings.MotionTip, settings.FollowingRoot, settings.FollowingQuarter, settings.FollowingMiddle, settings.FollowingOuter, settings.FollowingTip);
		volume.ContactPose(origin, quaternion, sbTissueState.PreviousPoint, sbTissueState.PreviousRotation, sbTissueState.Ready && !sh.NeedsReset);
		bool flag3 = (origin - sbTissueState.PreviousPoint).sqrMagnitude > SbUnits.Len(0.5f) * SbUnits.Len(0.5f);
		bool flag4 = Quaternion.Angle(quaternion, sbTissueState.PreviousRotation) > 60f;
		if (!sbTissueState.Ready || sh.NeedsReset || flag3 || flag4)
		{
			if (sh.NeedsReset || !sbTissueState.Ready)
			{
				volume.ResetRequested++;
			}
			else if (flag3)
			{
				volume.ResetTranslation++;
			}
			else if (flag4)
			{
				volume.ResetRotation++;
			}
			volume.Motion.Reset(volume.Inertia);
		}
		sbTissueState.Ready = true;
		sbTissueState.PreviousPoint = origin;
		sbTissueState.PreviousRotation = quaternion;
		volume.solvedRotation = quaternion;
		volume.turnDisplay = false;
		sbTissueState.Frequency = Mathf.Sqrt(volume.Mu / volume.density) / (4f * num);
		volume.Frame.Flow.RadiusX = (double)(volume.MaxX - volume.MinX) * 1.2;
		volume.Frame.Flow.RadiusY = (double)(volume.MaxY - volume.MinY) * 1.2;
		volume.Frame.Volume = volume;
		sbTissueState.Field = volume.Frame;
		volume.ContactBits = ContactBitsFor(bulk);
		volume.ContactRegions(bulk);
		if (flag)
		{
			volume.BindSamples(sh, skin);
			volume.BindVertices(bulk);
			sh.Volume = volume;
		}
		volume.RefreshSurfaceBinding(bulk);
		Array.Clear(sh.MorphD, 0, sh.Count);
		sh.MorphActive = false;
	}

	private static void ShowPlainSkin(SbShell sh)
	{
		sh.VolumeActive = false;
		sh.NeedsReset = true;
		Array.Clear(sh.MorphD, 0, sh.Count);
		sh.MorphActive = false;
	}

	protected static Vector3 Sample(SbShell sh, Vector3[] skin, int i)
	{
		return skin[sh.B0[i]] * sh.W0[i] + skin[sh.B1[i]] * sh.W1[i] + skin[sh.B2[i]] * sh.W2[i];
	}

	protected virtual void Build(SbShell sh, Vector3[] skin)
	{
		SbV3[] array = new SbV3[sh.Count];
		MinX = (MinY = float.MaxValue);
		MaxX = (MaxY = float.MinValue);
		for (int i = 0; i < sh.Count; i++)
		{
			Vector3 lhs = (Sample(sh, skin, i) - Frame.Origin) / Frame.Units;
			float num = Vector3.Dot(lhs, Frame.AxisZ);
			array[i] = new SbV3(Vector3.Dot(lhs, Frame.AxisX) - Frame.LeanX * num, Vector3.Dot(lhs, Frame.AxisY) - Frame.LeanY * num, num);
			MinX = Math.Min(MinX, array[i].x);
			MaxX = Math.Max(MaxX, array[i].x);
			MinY = Math.Min(MinY, array[i].y);
			MaxY = Math.Max(MaxY, array[i].y);
		}
		cage = SbVolumeCage.Build(array, sh.PRing, sh.PTheta, sh.RingCount, acceptRepair);
		ConfigureCage(cage);
		InitializeCage(array);
	}

	protected virtual void ConfigureCage(SbVolumeCage value)
	{
	}

	protected void InitializeCage(SbV3[] points)
	{
		local = cage.Points;
		render = new SbV3[local.Length];
		RestCageAdjustment = cage.RestAdjustment;
		Motion = new SbVolumeMotion(local, cage.Indices, cage.Pinned, cage.CellSizes);
		Core = Motion.Drive;
		Motion.ConfigureStructure(cage, 0f, 0f, 1f);
		SbV3[] array = new SbV3[(points.Length + 3) / 4];
		for (int i = 0; i < array.Length; i++)
		{
			array[i] = points[i * 4];
		}
		Motion.Surface = new SbSurfaceGuard(cage, array);
		Motion.Contour = new SbContourGuard(cage);
		for (int j = 0; j < local.Length; j++)
		{
			Core.MotionWeight[j] = (Core.Pinned[j] ? 0f : cage.FreeDepth[j]);
		}
		bindingCore = new SbVolumeCore(local, cage.Indices, cage.Pinned, cage.CellSizes);
	}

	private void BindSamples(SbShell sh, Vector3[] skin)
	{
		List<int> list = new List<int>();
		List<float> list2 = new List<float>();
		sampleStarts = new int[sh.Count + 1];
		for (int i = 0; i < sh.Count; i++)
		{
			sampleStarts[i] = list.Count;
			float[] array = Weights(Sample(sh, skin, i));
			for (int j = 0; j < array.Length; j++)
			{
				if (Math.Abs(array[j]) > 1E-08f && !Core.Pinned[j])
				{
					list.Add(j);
					list2.Add(array[j]);
				}
			}
		}
		sampleStarts[sh.Count] = list.Count;
		sampleIds = list.ToArray();
		sampleWeights = list2.ToArray();
	}

	protected virtual bool PrepareOwn(SbBulk bulk, SbShell sh, Vector3[] skin, float dt, bool created)
	{
		return false;
	}

	protected virtual bool SolveOwn(SbCapsuleSnapshot caps, float dt)
	{
		return false;
	}

	internal void Solve(SbCapsuleSnapshot caps, float dt)
	{
		if (!SolveOwn(caps, dt))
		{
			long timestamp = Stopwatch.GetTimestamp();
			if (!Core.Ready)
			{
				Motion.Reset(Inertia);
				Wake();
			}
			if (Asleep && !Disturbed(caps))
			{
				ShowRest();
				SolveMs = (float)((double)(Stopwatch.GetTimestamp() - timestamp) * 1000.0 / (double)Stopwatch.Frequency);
				shell.TmTotalMs = SolveMs;
				return;
			}
			if (Asleep)
			{
				Wake();
			}
			ContactBegin(caps, dt);
			Motion.Prepare(dt, Mu, BulkModulus, Viscosity, Inertia);
			Motion.Resolve(dt, Mu, BulkModulus, Viscosity, hasContacts: false);
			if (float.IsNaN(Motion.MaxDisplacement) || float.IsInfinity(Motion.MaxDisplacement) || Motion.MaxDisplacement > 2f)
			{
				Motion.Reset(Inertia);
				shell.ResetCountInWindow++;
				ResetEmergency++;
			}
			// 1.0.16: a cell turned inside out and held there - the breast
			// stuck in one shape until the plugin was switched off (the user).
			// A fold that outlasts FoldHoldS with nothing touching the breast
			// starts it again from its shape.
			else if (Motion.MinJ <= 0f && Motion.MaxDisplacement > FoldMinDisplacement && ContactIdle())
			{
				foldTime += dt;
				if (foldTime >= FoldHoldS && foldClear >= FoldClearS)
				{
					Motion.Reset(Inertia);
					shell.ResetCountInWindow++;
					ResetEmergency++;
					FoldResets++;
					foldClear = 0f;
				}
			}
			else
			{
				foldTime = 0f;
				if (Motion.MinJ > 0f && foldClear < FoldClearS)
				{
					foldClear += dt;
				}
			}
			Array.Copy(Motion.Q, render, render.Length);
			ContactPro(caps, dt);
			float num = 0f;
			for (int i = 0; i < shell.Count; i++)
			{
				Vector3 vector = SampleQ(i, render) * Frame.Units;
				shell.MorphD[i] = vector;
				shell.Disp[i] = Vector3.zero;
				shell.X[i] = shell.T[i] + vector;
				shell.TPrev[i] = shell.T[i];
				shell.Vel[i] = SampleQ(i, Motion.Velocity) * Frame.Units;
				num = Math.Max(num, vector.sqrMagnitude);
			}
			shell.MorphActive = num > 1E-12f;
			shell.MaxDevMm = SbUnits.LenToMm(Mathf.Sqrt(num));
			shell.ContactCountLast = 0;
			if (cResidualOn)
			{
				shell.MorphActive = true;
			}
			shell.ContactShown = cResidualOn;
			shell.Initialized = true;
			shell.NeedsReset = false;
			shell.LastSubsteps = Math.Max(Core.Steps, Motion.ContactSteps);
			shell.LastSubstepDtMs = dt * 1000f / (float)Math.Max(1, shell.LastSubsteps);
			SbTissueState tissue = shell.Region.Bulk.Tissue;
			tissue.PeakMm = Math.Max(tissue.PeakMm, shell.MaxDevMm);
			tissue.Displacement = SampleQ(0, render);
			tissue.Velocity = SampleQ(0, Motion.Velocity);
			RestCheck();
			SolveMs = (float)((double)(Stopwatch.GetTimestamp() - timestamp) * 1000.0 / (double)Stopwatch.Frequency);
			shell.TmTotalMs = SolveMs;
		}
	}

	private int ResetSum => ResetRequested + ResetTranslation + ResetRotation + ResetEmergency;

	/// <summary>The settings that shape the settled breast, folded into one
	/// number: a slider moved while it rests wakes it. 1.0.16: the shape
	/// settings too (keep shape, squeeze, sideways, large-motion brake,
	/// contour) - a style clicked on a resting breast left those as they were
	/// until the body moved.</summary>
	private float RestKey()
	{
		float key = Inertia * 1.7f + Mu * 0.0013f + BulkModulus * 0.00071f + Viscosity * 0.37f + density * 0.00029f + Core.SupportHz * 0.11f + Core.MotionScale * 3.1f + Motion.ReboundAmount * 0.53f;
		key += Motion.KeepShape * 0.41f + Core.Squash * 0.67f + Core.Sway * 0.79f + Core.LargeMotionDamping * 0.61f;
		if (Motion.Contour != null && Motion.Contour.Enabled)
		{
			key += 0.83f + Motion.Contour.TipStrength * 0.0047f;
		}
		if (Motion.DriveLayers != null)
		{
			SbV3 d = Motion.DriveLayers.DirectionalStiffness;
			key += d.x * 0.19f + d.y * 0.23f + d.z * 0.29f + Motion.DriveLayers.Mobility * 0.0031f;
		}
		return key;
	}

	/// <summary>Anything of the fine contact going on (touching, pulling,
	/// a dent shown).</summary>
	internal bool ContactBusy => ContactBits != 0 && !ContactIdle();

	private bool ContactIdle()
	{
		return !cSoftActive && !cSolidActive && !cResidualOn && Motion.ContactSteps == 0 && ContactPushMm <= 0.01f && ContactImprintMaxMm <= 0.01f;
	}

	/// <summary>After a solve: start resting once the breast has settled on a
	/// still body with nothing touching it. 1.0.16: never folded into itself
	/// (it would rest folded, out of the fold watchdog's reach).</summary>
	private void RestCheck()
	{
		if (shell == null || Motion == null || !Core.Ready || !ContactIdle() || Motion.MaxSpeed >= RestSpeed || Core.InputPeak >= SbVolumeMotion.QuietAccel || Motion.MinJ <= 0f)
		{
			restQuiet = 0;
			return;
		}
		if (++restQuiet < RestFrames)
		{
			return;
		}
		SbV3[] rest = Core.Rest;
		if (restAt == null || restAt.Length != rest.Length)
		{
			restAt = new SbV3[rest.Length];
		}
		Array.Copy(rest, restAt, rest.Length);
		restLoad = Core.LoadGravity;
		restKey = RestKey();
		restResets = ResetSum;
		Vector3 lo = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
		Vector3 hi = -lo;
		for (int i = 0; i < shell.Count; i++)
		{
			lo = Vector3.Min(lo, shell.X[i]);
			hi = Vector3.Max(hi, shell.X[i]);
		}
		restLo = lo;
		restHi = hi;
		Asleep = true;
	}

	internal void Wake()
	{
		if (Asleep && Motion != null)
		{
			// The drive skipped frames: start its input from here, not from
			// where the body was when it fell asleep.
			Motion.Drive.RebaseInput = true;
			Motion.Body.RebaseInput = true;
		}
		Asleep = false;
		restQuiet = 0;
	}

	/// <summary>While resting: anything that would move the breast.</summary>
	private bool Disturbed(SbCapsuleSnapshot caps)
	{
		if (shell == null || shell.NeedsReset || restAt == null || ResetSum != restResets)
		{
			return true;
		}
		if (Math.Abs(RestKey() - restKey) > 1E-04f * (1f + Math.Abs(restKey)))
		{
			return true;
		}
		SbV3 load = Core.LoadGravity - restLoad;
		if (load.Sqr > 1E-04f * restLoad.Sqr + 1E-08f)
		{
			return true;
		}
		SbV3[] rest = Core.Rest;
		float move = RestMove * RestMove;
		for (int i = 0; i < rest.Length; i++)
		{
			if ((rest[i] - restAt[i]).Sqr > move)
			{
				return true;
			}
		}
		if (ContactBits != 0 && caps != null)
		{
			if (caps.Surfaces.Objects != null)
			{
				return true;
			}
			float reach = RestReach * SbUnits.U;
			Vector3 lo = restLo - new Vector3(reach, reach, reach);
			Vector3 hi = restHi + new Vector3(reach, reach, reach);
			for (int k = 0; k < caps.Count; k++)
			{
				if ((caps.Mask[k] & ContactBits) != 0 && caps.Lo[k].x <= hi.x && caps.Hi[k].x >= lo.x && caps.Lo[k].y <= hi.y && caps.Hi[k].y >= lo.y && caps.Lo[k].z <= hi.z && caps.Hi[k].z >= lo.z)
				{
					return true;
				}
			}
		}
		return false;
	}

	/// <summary>Resting frame: the settled shape again, nothing moving.</summary>
	private void ShowRest()
	{
		float num = 0f;
		for (int i = 0; i < shell.Count; i++)
		{
			Vector3 vector = SampleQ(i, render) * Frame.Units;
			shell.MorphD[i] = vector;
			shell.Disp[i] = Vector3.zero;
			shell.X[i] = shell.T[i] + vector;
			shell.TPrev[i] = shell.T[i];
			shell.Vel[i] = Vector3.zero;
			num = Math.Max(num, vector.sqrMagnitude);
		}
		shell.MorphActive = num > 1E-12f;
		shell.MaxDevMm = SbUnits.LenToMm(Mathf.Sqrt(num));
		shell.ContactCountLast = 0;
		shell.ContactShown = false;
		shell.Initialized = true;
		shell.NeedsReset = false;
		shell.LastSubsteps = 0;
		SbTissueState tissue = shell.Region.Bulk.Tissue;
		tissue.Displacement = SampleQ(0, render);
		tissue.Velocity = Vector3.zero;
	}

	protected virtual void BindVertices(SbBulk bulk)
	{
		SortedDictionary<int, Vector3> sortedDictionary = new SortedDictionary<int, Vector3>();
		SbRegionUnit sbRegionUnit = (bulk.IsMune ? bulk.Owner.MuneUnit : bulk.Owner.SiriUnit);
		SbSkinRegion[] array = new SbSkinRegion[2] { sbRegionUnit.LeftRegion, sbRegionUnit.RightRegion };
		foreach (SbSkinRegion sbSkinRegion in array)
		{
			if (sbSkinRegion != null && sbSkinRegion.PureSkinPosCache != null)
			{
				for (int j = 0; j < sbSkinRegion.VertIdx.Length; j++)
				{
					sortedDictionary[sbSkinRegion.VertIdx[j]] = sbSkinRegion.PureSkinPosCache[j];
				}
			}
		}
		BindVertexPoints(sortedDictionary, null);
	}

	protected void BindVertexPoints(SortedDictionary<int, Vector3> points, Func<int, float> mask, Func<int, float> coverage = null)
	{
		vertexIds = new int[points.Count];
		vertexStarts = new int[points.Count + 1];
		int num = 0;
		int num2 = 0;
		foreach (KeyValuePair<int, Vector3> point in points)
		{
			vertexIds[num2++] = point.Key;
			num = Math.Max(num, point.Key);
		}
		vertexRow = new int[num + 1];
		for (int i = 0; i < vertexRow.Length; i++)
		{
			vertexRow[i] = -1;
		}
		for (int j = 0; j < vertexIds.Length; j++)
		{
			vertexRow[vertexIds[j]] = j;
		}
		vertexBlend = new float[num + 1];
		List<int> list = new List<int>();
		List<float> list2 = new List<float>();
		num2 = 0;
		foreach (KeyValuePair<int, Vector3> point2 in points)
		{
			vertexStarts[num2++] = list.Count;
			float[] array = VertexWeights(point2.Value);
			float num3 = mask?.Invoke(point2.Key) ?? 1f;
			for (int k = 0; k < array.Length; k++)
			{
				if (Math.Abs(array[k]) > 1E-08f && !Core.Pinned[k])
				{
					list.Add(k);
					list2.Add(array[k] * num3);
				}
			}
			vertexBlend[point2.Key] = coverage?.Invoke(point2.Key) ?? ((mask != null) ? 1f : Frame.BlendWeightAt(point2.Value));
		}
		vertexStarts[num2] = list.Count;
		vertexNodes = list.ToArray();
		vertexWeights = list2.ToArray();
	}

	internal virtual Vector3 DisplacementAtVertex(int id)
	{
		if (vertexRow == null || id < 0 || id >= vertexRow.Length)
		{
			return Vector3.zero;
		}
		int num = vertexRow[id];
		if (num < 0)
		{
			return Vector3.zero;
		}
		float num2 = 0f;
		float num3 = 0f;
		float num4 = 0f;
		for (int i = vertexStarts[num]; i < vertexStarts[num + 1]; i++)
		{
			SbV3 sbV = render[vertexNodes[i]];
			float num5 = vertexWeights[i];
			num2 += sbV.x * num5;
			num3 += sbV.y * num5;
			num4 += sbV.z * num5;
		}
		float units = Frame.Units;
		if (cResidualOn)
		{
			Vector3 vector = cResidual[num];
			num2 += vector.x / units;
			num3 += vector.y / units;
			num4 += vector.z / units;
		}
		if (turnDisplay)
		{
			return turnX * (num2 * units) + turnY * (num3 * units) + turnZ * (num4 * units);
		}
		return new Vector3(num2 * units, num3 * units, num4 * units);
	}

	internal virtual float BlendAtVertex(int id)
	{
		if (id < 0 || id >= vertexBlend.Length)
		{
			return 0f;
		}
		return vertexBlend[id];
	}

	protected Vector3 SampleQ(int sample, SbV3[] values)
	{
		float num = 0f;
		float num2 = 0f;
		float num3 = 0f;
		for (int i = sampleStarts[sample]; i < sampleStarts[sample + 1]; i++)
		{
			SbV3 sbV = values[sampleIds[i]];
			float num4 = sampleWeights[i];
			num += sbV.x * num4;
			num2 += sbV.y * num4;
			num3 += sbV.z * num4;
		}
		return new Vector3(num, num2, num3);
	}

	protected virtual float[] VertexWeights(Vector3 world)
	{
		return Weights(world);
	}

	protected float[] Weights(Vector3 world)
	{
		Vector3 lhs = (world - Frame.Origin) / Frame.Units;
		float num = Vector3.Dot(lhs, Frame.AxisZ);
		float num2 = (float)Frame.Flow.Depth / Depth;
		float num3 = 1f / Mathf.Sqrt(num2);
		SbV3 p = new SbV3((Vector3.Dot(lhs, Frame.AxisX) - Frame.LeanX * num) / num3, (Vector3.Dot(lhs, Frame.AxisY) - Frame.LeanY * num) / num3, num / num2);
		return cage.Weights(p, bindingCore);
	}

	internal Vector3 DisplacementAt(Vector3 world)
	{
		float[] array = Weights(world);
		SbV3 p = default(SbV3);
		for (int i = 0; i < array.Length; i++)
		{
			p += render[i] * array[i];
		}
		return U(p) * Frame.Units;
	}

	internal static bool ObjectPressing(SbSkinRegion rg)
	{
		if (rg == null)
		{
			return false;
		}
		SbContactSoft sbContactSoft = ((rg.SkinNormalShell ?? rg.Shell)?.Volume)?.cSoft;
		if (sbContactSoft != null)
		{
			return sbContactSoft.ObjectPoints > 0;
		}
		return false;
	}

	internal void ContactPose(Vector3 origin, Quaternion rotation, Vector3 lastOrigin, Quaternion lastRotation, bool lastValid)
	{
		cPoseO = origin;
		cPoseR = rotation;
		cPoseOp = lastOrigin;
		cPoseRp = lastRotation;
		cPoseOk = lastValid;
	}

	private void LocalWeights(SbVolumeCore core)
	{
		int num = cLocal.Length;
		float softFocus = cPar.SoftFocus;
		cLocalBoost = 1f;
		if (!(softFocus > 0f))
		{
			for (int i = 0; i < num; i++)
			{
				cLocal[i] = 1f;
			}
			return;
		}
		SbV3[] rest = core.Rest;
		float num2 = SoftFocusMinMm * 0.001f / (softFocus * softFocus);
		float num3 = 9f * num2 * num2;
		float num4 = 1f / (2f * num2 * num2);
		double num5 = Math.Exp(-4.5);
		if (cLocalList.Length < num)
		{
			cLocalList = new int[num];
		}
		int num6 = 0;
		for (int j = 0; j < num; j++)
		{
			if (cLocalW0[j] > 0f)
			{
				cLocalList[num6++] = j;
			}
		}
		float num7 = 0f;
		for (int k = 0; k < num; k++)
		{
			double num8 = 0.0;
			SbV3 sbV = rest[k];
			for (int l = 0; l < num6; l++)
			{
				int num9 = cLocalList[l];
				float sqr = (rest[num9] - sbV).Sqr;
				if (sqr < num3)
				{
					num8 += (Math.Exp((0f - sqr) * num4) - num5) * (double)cLocalW0[num9];
				}
			}
			cLocal[k] = (float)num8;
			if (cLocal[k] > num7)
			{
				num7 = cLocal[k];
			}
		}
		float num10 = ((num7 > 0f) ? (1f / num7) : 0f);
		double num11 = 0.0;
		double num12 = 0.0;
		for (int m = 0; m < num; m++)
		{
			float num13 = cLocal[m] * num10;
			num13 = ((num13 <= 0.02f) ? 0f : ((num13 - 0.02f) / 0.98f));
			cLocal[m] = num13;
			float num14 = ((core.Pinned[m] || !(core.InvMass[m] > 0f)) ? 0f : (core.MotionWeight[m] / core.InvMass[m]));
			num11 += (double)(num14 * num13);
			num12 += (double)num14;
		}
		cLocalBoost = ((num11 > 1E-12) ? ((float)(num12 / num11)) : 1f);
	}

	private void PullSteps(SbVolumeCore core)
	{
		if (!(PullStepStrain > 0f) || !CoupleContactOnly)
		{
			return;
		}
		int[] edges = core.Edges;
		SbV3[] rest = core.Rest;
		SbV3[] array = cCoupleT;
		float[] array2 = cCoupleW;
		bool[] pinned = core.Pinned;
		float[] invMass = core.InvMass;
		int num = Math.Min(Math.Min(array.Length, array2.Length), Math.Min(rest.Length, pinned.Length));
		float num2 = Math.Max(30f, core.SimulationHz);
		float num3 = cCoupleOmega * cCoupleOmega * cPullScale / (num2 * num2);
		double num4 = 0.0;
		for (int i = 0; i + 1 < edges.Length; i += 2)
		{
			int num5 = edges[i];
			int num6 = edges[i + 1];
			if (num5 >= num || num6 >= num)
			{
				continue;
			}
			float num7 = ((array2[num5] > 0f && !pinned[num5] && invMass[num5] > 0f) ? (num3 * ((num5 < cLocal.Length) ? Math.Max(0f, cLocal[num5]) : 1f)) : 0f);
			float num8 = ((array2[num6] > 0f && !pinned[num6] && invMass[num6] > 0f) ? (num3 * ((num6 < cLocal.Length) ? Math.Max(0f, cLocal[num6]) : 1f)) : 0f);
			if (num7 <= 0f && num8 <= 0f)
			{
				continue;
			}
			float num9 = array[num5].x * num7 - array[num6].x * num8;
			float num10 = array[num5].y * num7 - array[num6].y * num8;
			float num11 = array[num5].z * num7 - array[num6].z * num8;
			float num12 = rest[num6].x - rest[num5].x;
			float num13 = rest[num6].y - rest[num5].y;
			float num14 = rest[num6].z - rest[num5].z;
			float num15 = num12 * num12 + num13 * num13 + num14 * num14;
			if (!(num15 < 1E-12f))
			{
				double num16 = (num9 * num9 + num10 * num10 + num11 * num11) / num15;
				if (num16 > num4)
				{
					num4 = num16;
				}
			}
		}
		float num17 = (PullStepNow = (float)Math.Sqrt(num4));
		if (num17 > PullStepStrain)
		{
			PullStepHz = (core.ExternalHz = Math.Min(num2 * (float)Math.Sqrt(num17 / PullStepStrain), Math.Max(num2, PullStepMaxHz)));
		}
	}

	private void PullCaps(SbVolumeCore core, float omega)
	{
		float num = cLocalBoost;
		float num2 = 1f;
		if (cPar.SoftFocus > 0f)
		{
			float num3 = Math.Max(1f, SoftLocalMaxBoost);
			float num4 = ((num > num3) ? ((num3 - 1f) / (num - 1f)) : 1f);
			for (int i = 0; i < cLocal.Length; i++)
			{
				cLocal[i] = 1f + num4 * (num * cLocal[i] - 1f);
			}
			num2 = 1f + num4 * (num - 1f);
		}
		FocusBoostWant = ((cPar.SoftFocus > 0f) ? num : 1f);
		FocusBoost = num2;
		float num5 = 1f / Math.Max(30f, core.SimulationHz);
		float num6 = omega * omega * num5 * num5 * num2 * (1f + (cExitOn ? cExitA : 0f));
		float num7 = SoftStableOmegaH * SoftStableOmegaH;
		cPullScale = (PullScale = ((num6 > num7) ? (num7 / num6) : 1f));
	}

	private void DeltaWeights(SbVolumeCore core)
	{
		int num = core.X.Length;
		if (cDeltaW.Length != num)
		{
			cDeltaW = new float[num];
		}
		double num2 = 0.0;
		for (int i = 0; i < num; i++)
		{
			float num3 = ((core.Pinned[i] || !(core.InvMass[i] > 0f)) ? 0f : core.MotionWeight[i]);
			float num4 = ((num3 > 0f) ? (1f / core.InvMass[i]) : 0f);
			cDeltaW[i] = num4 * num3;
			num2 += (double)(num4 * num3 * num3);
		}
		float num5 = ((num2 > 0.0) ? ((float)(1.0 / num2)) : 0f);
		for (int j = 0; j < num; j++)
		{
			cDeltaW[j] *= num5;
		}
	}

	private void ColliderBoxes()
	{
		if (cColBox.Length < 6 * cColCount)
		{
			cColBox = new float[6 * cColCount];
		}
		if (cHitC.Length < cColCount)
		{
			cHitC = new int[cColCount];
			cHitT = new float[cColCount];
			cHitE = new SbV3[cColCount];
		}
		for (int i = 0; i < 3; i++)
		{
			cColAll[i] = float.MaxValue;
			cColAll[3 + i] = float.MinValue;
		}
		for (int j = 0; j < cColCount; j++)
		{
			int num = 14 * j;
			float num2 = cCol[num + 13];
			bool flag = cCol[num] != 0f && j < cSlabOk.Length && cSlabOk[j];
			float num3 = float.MaxValue;
			float num4 = float.MaxValue;
			float num5 = float.MaxValue;
			float num6 = float.MinValue;
			float num7 = float.MinValue;
			float num8 = float.MinValue;
			for (int k = 0; k < 4; k++)
			{
				float num9 = cCol[num + 1 + 3 * k];
				float num10 = cCol[num + 2 + 3 * k];
				float num11 = cCol[num + 3 + 3 * k];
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
				if (flag)
				{
					int num12 = 12 * j + 3 * k;
					num9 = cSlabFlat[num12];
					num10 = cSlabFlat[num12 + 1];
					num11 = cSlabFlat[num12 + 2];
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
			}
			int num13 = 6 * j;
			cColBox[num13] = num3 - num2;
			cColBox[num13 + 1] = num4 - num2;
			cColBox[num13 + 2] = num5 - num2;
			cColBox[num13 + 3] = num6 + num2;
			cColBox[num13 + 4] = num7 + num2;
			cColBox[num13 + 5] = num8 + num2;
			for (int l = 0; l < 3; l++)
			{
				if (cColBox[num13 + l] < cColAll[l])
				{
					cColAll[l] = cColBox[num13 + l];
				}
				if (cColBox[num13 + 3 + l] > cColAll[3 + l])
				{
					cColAll[3 + l] = cColBox[num13 + 3 + l];
				}
			}
		}
	}

	private void FlattenSlabs()
	{
		if (cSlabFlat.Length < 12 * cColCount)
		{
			cSlabFlat = new float[12 * cColCount];
			cSlabOk = new bool[cColCount];
		}
		for (int i = 0; i < cColCount; i++)
		{
			int num = 14 * i;
			cSlabOk[i] = false;
			if (cCol[num] == 0f)
			{
				continue;
			}
			float num2 = 0f;
			float num3 = 0f;
			float num4 = 0f;
			for (int j = 0; j < 4; j++)
			{
				num2 += cCol[num + 1 + 3 * j];
				num3 += cCol[num + 2 + 3 * j];
				num4 += cCol[num + 3 + 3 * j];
			}
			num2 *= 0.25f;
			num3 *= 0.25f;
			num4 *= 0.25f;
			float num5 = cCol[num + 7] - cCol[num + 1];
			float num6 = cCol[num + 8] - cCol[num + 2];
			float num7 = cCol[num + 9] - cCol[num + 3];
			float num8 = cCol[num + 10] - cCol[num + 4];
			float num9 = cCol[num + 11] - cCol[num + 5];
			float num10 = cCol[num + 12] - cCol[num + 6];
			float num11 = num6 * num10 - num7 * num9;
			float num12 = num7 * num8 - num5 * num10;
			float num13 = num5 * num9 - num6 * num8;
			float num14 = (float)Math.Sqrt(num11 * num11 + num12 * num12 + num13 * num13);
			if (num14 < 1E-12f)
			{
				continue;
			}
			num11 /= num14;
			num12 /= num14;
			num13 /= num14;
			for (int k = 0; k < 4; k++)
			{
				float num15 = cCol[num + 1 + 3 * k];
				float num16 = cCol[num + 2 + 3 * k];
				float num17 = cCol[num + 3 + 3 * k];
				float num18 = (num15 - num2) * num11 + (num16 - num3) * num12 + (num17 - num4) * num13;
				cSlabFlat[12 * i + 3 * k] = num15 - num18 * num11;
				cSlabFlat[12 * i + 3 * k + 1] = num16 - num18 * num12;
				cSlabFlat[12 * i + 3 * k + 2] = num17 - num18 * num13;
			}
			bool flag = false;
			bool flag2 = false;
			for (int l = 0; l < 4; l++)
			{
				int num19 = 12 * i + 3 * l;
				int num20 = 12 * i + 3 * ((l + 1) % 4);
				int num21 = 12 * i + 3 * ((l + 2) % 4);
				float num22 = cSlabFlat[num20] - cSlabFlat[num19];
				float num23 = cSlabFlat[num20 + 1] - cSlabFlat[num19 + 1];
				float num24 = cSlabFlat[num20 + 2] - cSlabFlat[num19 + 2];
				float num25 = cSlabFlat[num21] - cSlabFlat[num20];
				float num26 = cSlabFlat[num21 + 1] - cSlabFlat[num20 + 1];
				float num27 = cSlabFlat[num21 + 2] - cSlabFlat[num20 + 2];
				float num28 = (num23 * num27 - num24 * num26) * num11 + (num24 * num25 - num22 * num27) * num12 + (num22 * num26 - num23 * num25) * num13;
				if (num28 > 0f)
				{
					flag = true;
				}
				else if (num28 < 0f)
				{
					flag2 = true;
				}
			}
			cSlabOk[i] = !(flag && flag2);
		}
	}

	private void FlatClosest(int c, float x, float y, float z, out float qx, out float qy, out float qz)
	{
		int num = 12 * c;
		SbContactSolid.ClosestTri(x, y, z, cSlabFlat, num, num + 3, num + 6, out var qx2, out var qy2, out var qz2);
		SbContactSolid.ClosestTri(x, y, z, cSlabFlat, num, num + 6, num + 9, out var qx3, out var qy3, out var qz3);
		float num2 = (x - qx2) * (x - qx2) + (y - qy2) * (y - qy2) + (z - qz2) * (z - qz2);
		float num3 = (x - qx3) * (x - qx3) + (y - qy3) * (y - qy3) + (z - qz3) * (z - qz3);
		if (num2 <= num3)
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

	private bool InFlat(int c, float x, float y, float z, float r)
	{
		FlatClosest(c, x, y, z, out var qx, out var qy, out var qz);
		return (x - qx) * (x - qx) + (y - qy) * (y - qy) + (z - qz) * (z - qz) <= r * r;
	}

	private static SbV3 TurnToward(SbV3 a, SbV3 b, float maxAngle)
	{
		float num = a.x * b.x + a.y * b.y + a.z * b.z;
		num = ((num > 1f) ? 1f : ((num < -1f) ? (-1f) : num));
		if ((float)Math.Acos(num) <= maxAngle)
		{
			return b;
		}
		SbV3 a2 = SbV3.Cross(a, b);
		float num2 = (float)Math.Sqrt(a2.Sqr);
		if (num2 < 1E-05f)
		{
			a2 = SbV3.Cross(a, (Math.Abs(a.x) < 0.9f) ? new SbV3(1f, 0f, 0f) : new SbV3(0f, 1f, 0f));
			num2 = (float)Math.Sqrt(a2.Sqr);
		}
		a2 *= 1f / num2;
		SbV3 sbV = SbV3.Cross(a2, a);
		float num3 = (float)Math.Cos(maxAngle);
		float num4 = (float)Math.Sin(maxAngle);
		SbV3 sbV2 = a * num3 + sbV * num4;
		float num5 = (float)Math.Sqrt(sbV2.Sqr);
		if (!(num5 > 1E-09f))
		{
			return a;
		}
		return sbV2 * (1f / num5);
	}

	private bool ColliderExit(SbV3 p, out SbV3 e, out int which, bool any)
	{
		e = default(SbV3);
		which = -1;
		float num = 0f;
		float num2 = SoftExitFadeMm * 0.001f * Frame.Units;
		cHits = 0;
		if (p.x < cColAll[0] || p.y < cColAll[1] || p.z < cColAll[2] || p.x > cColAll[3] || p.y > cColAll[4] || p.z > cColAll[5])
		{
			return false;
		}
		for (int i = 0; i < cColCount; i++)
		{
			if (!any && (i >= cColArm.Length || !cColArm[i]))
			{
				continue;
			}
			int num3 = 6 * i;
			if (p.x < cColBox[num3] || p.y < cColBox[num3 + 1] || p.z < cColBox[num3 + 2] || p.x > cColBox[num3 + 3] || p.y > cColBox[num3 + 4] || p.z > cColBox[num3 + 5])
			{
				continue;
			}
			int num4 = 14 * i;
			float num5 = cCol[num4 + 13];
			bool flag = cCol[num4] != 0f && i < cSlabOk.Length && cSlabOk[i];
			float qx;
			float qy;
			float qz;
			if (flag)
			{
				FlatClosest(i, p.x, p.y, p.z, out qx, out qy, out qz);
			}
			else
			{
				SbContactSolid.Closest(cCol, i, p.x, p.y, p.z, out qx, out qy, out qz);
			}
			float num6 = p.x - qx;
			float num7 = p.y - qy;
			float num8 = p.z - qz;
			float num9 = (float)Math.Sqrt(num6 * num6 + num7 * num7 + num8 * num8);
			float num10 = num5 - num9;
			if (num10 <= 0f)
			{
				continue;
			}
			SbV3 sbV = ((i < cColOut.Length) ? cColOut[i] : default(SbV3));
			float num11;
			if (sbV.Sqr < 0.5f)
			{
				if (num9 < 1E-06f * num5)
				{
					continue;
				}
				num11 = num10;
				sbV = new SbV3(num6 / num9, num7 / num9, num8 / num9);
			}
			else if (cCol[num4] == 0f)
			{
				float num12 = cCol[num4 + 4] - cCol[num4 + 1];
				float num13 = cCol[num4 + 5] - cCol[num4 + 2];
				float num14 = cCol[num4 + 6] - cCol[num4 + 3];
				float num15 = (float)Math.Sqrt(num12 * num12 + num13 * num13 + num14 * num14);
				if (num15 > 1E-09f)
				{
					num12 /= num15;
					num13 /= num15;
					num14 /= num15;
				}
				float num16 = p.x - cCol[num4 + 1];
				float num17 = p.y - cCol[num4 + 2];
				float num18 = p.z - cCol[num4 + 3];
				float num19 = num16 * num12 + num17 * num13 + num18 * num14;
				float num20 = num16 - num19 * num12;
				num17 -= num19 * num13;
				num18 -= num19 * num14;
				float num21 = sbV.x * num12 + sbV.y * num13 + sbV.z * num14;
				float num22 = sbV.x - num21 * num12;
				float num23 = sbV.y - num21 * num13;
				float num24 = sbV.z - num21 * num14;
				float num25 = num22 * num22 + num23 * num23 + num24 * num24;
				float num26 = num20 * num22 + num17 * num23 + num18 * num24;
				float num27 = num20 * num20 + num17 * num17 + num18 * num18;
				float num28 = num26 * num26 - num25 * (num27 - num5 * num5);
				num11 = ((num25 > 1E-12f && num28 >= 0f) ? ((0f - num26 + (float)Math.Sqrt(num28)) / num25) : float.MaxValue);
				float num29 = num19 + num21 * num11;
				if (num11 == float.MaxValue || num29 < 0f || num29 > num15)
				{
					int num30 = ((num29 < 0f || (num11 == float.MaxValue && num21 < 0f)) ? 1 : 4);
					float num31 = p.x - cCol[num4 + num30];
					float num32 = p.y - cCol[num4 + num30 + 1];
					float num33 = p.z - cCol[num4 + num30 + 2];
					float num34 = num31 * sbV.x + num32 * sbV.y + num33 * sbV.z;
					float num35 = num34 * num34 - (num31 * num31 + num32 * num32 + num33 * num33 - num5 * num5);
					num11 = ((num35 >= 0f) ? (0f - num34 + (float)Math.Sqrt(num35)) : num10);
				}
				if (num11 < 0f)
				{
					num11 = 0f;
				}
				if (num11 > 2f * num5 + num10)
				{
					num11 = 2f * num5 + num10;
				}
			}
			else
			{
				if (!flag)
				{
					num11 = num10;
				}
				else
				{
					float num36 = 0f;
					float num37 = 2f * num5 + num10;
					if (InFlat(i, p.x + sbV.x * num37, p.y + sbV.y * num37, p.z + sbV.z * num37, num5))
					{
						num11 = num37;
					}
					else
					{
						for (int j = 0; j < 14; j++)
						{
							float num38 = 0.5f * (num36 + num37);
							if (InFlat(i, p.x + sbV.x * num38, p.y + sbV.y * num38, p.z + sbV.z * num38, num5))
							{
								num36 = num38;
							}
							else
							{
								num37 = num38;
							}
						}
						num11 = 0.5f * (num36 + num37);
					}
				}
				if (num11 < 0f)
				{
					num11 = 0f;
				}
				if (num11 > 2f * num5 + num10)
				{
					num11 = 2f * num5 + num10;
				}
			}
			float num39 = ((num2 > 0f) ? (num10 / num2) : 1f);
			num39 = ((num39 >= 1f) ? 1f : (num39 * num39 * (3f - 2f * num39)));
			num11 *= num39;
			if (!(num11 <= 0f))
			{
				if (any && cHits < cHitC.Length)
				{
					cHitC[cHits] = i;
					cHitT[cHits] = num11;
					cHitE[cHits] = sbV * num11;
					cHits++;
				}
				if (!(num11 <= num))
				{
					num = num11;
					e = sbV * num11;
					which = i;
				}
			}
		}
		if (any && cHits > 1)
		{
			float num40 = 0f;
			for (int k = 0; k < cHits; k++)
			{
				num40 += cHitT[k] * cHitT[k];
			}
			e = default(SbV3);
			for (int l = 0; l < cHits; l++)
			{
				float num41 = cHitT[l] * cHitT[l] / num40;
				cHitT[l] = num41;
				e += cHitE[l] * num41;
			}
		}
		else if (cHits == 1)
		{
			cHitT[0] = 1f;
		}
		return num > 0f;
	}

	internal static double SquashRidge(float s)
	{
		if (!(s > 0f))
		{
			return 1000000.0;
		}
		return 0.9 * (1.0 - (double)s) / (double)s + 0.05;
	}

	private void CoupleAffineTargets(SbVolumeCore core)
	{
		int num = core.X.Length;
		double num2 = 0.0;
		double num3 = 0.0;
		double num4 = 0.0;
		double num5 = 0.0;
		float[] array = cCoupleW;
		SbV3[] array2 = cCoupleAcc;
		SbV3[] rest = core.Rest;
		for (int i = 0; i < num; i++)
		{
			if (array[i] > 0f)
			{
				num2 += (double)array[i];
				num3 += (double)(rest[i].x * array[i]);
				num4 += (double)(rest[i].y * array[i]);
				num5 += (double)(rest[i].z * array[i]);
			}
		}
		if (num2 <= 0.0)
		{
			return;
		}
		num3 /= num2;
		num4 /= num2;
		num5 /= num2;
		double[] array3 = cAffM;
		double[] array4 = cAffR;
		Array.Clear(array3, 0, 16);
		Array.Clear(array4, 0, 12);
		double num6 = 0.0;
		for (int j = 0; j < num; j++)
		{
			if (array[j] <= 0f)
			{
				continue;
			}
			SbV3 sbV = array2[j] * (1f / array[j]);
			double num7 = array[j];
			double num8 = 1.0;
			double num9 = (double)rest[j].x - num3;
			double num10 = (double)rest[j].y - num4;
			double num11 = (double)rest[j].z - num5;
			num6 += num7 * (num9 * num9 + num10 * num10 + num11 * num11);
			double[] array5 = new double[4] { num8, num9, num10, num11 };
			for (int k = 0; k < 4; k++)
			{
				for (int l = 0; l < 4; l++)
				{
					array3[k * 4 + l] += num7 * array5[k] * array5[l];
				}
				array4[k] += num7 * array5[k] * (double)sbV.x;
				array4[4 + k] += num7 * array5[k] * (double)sbV.y;
				array4[8 + k] += num7 * array5[k] * (double)sbV.z;
			}
		}
		double num12 = SquashRidge(cPar.CoupleSquash) * num6 / 3.0;
		for (int m = 1; m < 4; m++)
		{
			array3[m * 4 + m] += num12;
		}
		double[] array6 = new double[12];
		for (int n = 0; n < 3; n++)
		{
			double[] array7 = Solve4(array3, array4[4 * n], array4[4 * n + 1], array4[4 * n + 2], array4[4 * n + 3]);
			for (int num13 = 0; num13 < 4; num13++)
			{
				array6[4 * n + num13] = array7[num13];
			}
		}
		for (int num14 = 0; num14 < CoupleOverIters; num14++)
		{
			if (!(CoupleOverK > 1.0))
			{
				break;
			}
			Array.Clear(array3, 0, 16);
			Array.Clear(array4, 0, 12);
			num6 = 0.0;
			bool flag = false;
			for (int num15 = 0; num15 < num; num15++)
			{
				if (array[num15] <= 0f)
				{
					continue;
				}
				SbV3 sbV2 = array2[num15] * (1f / array[num15]);
				double num16 = array[num15];
				double num17 = (double)rest[num15].x - num3;
				double num18 = (double)rest[num15].y - num4;
				double num19 = (double)rest[num15].z - num5;
				double num20 = Math.Sqrt(sbV2.x * sbV2.x + sbV2.y * sbV2.y + sbV2.z * sbV2.z);
				if (num20 > 1E-12)
				{
					double num21 = array6[0] + array6[1] * num17 + array6[2] * num18 + array6[3] * num19;
					double num22 = array6[4] + array6[5] * num17 + array6[6] * num18 + array6[7] * num19;
					double num23 = array6[8] + array6[9] * num17 + array6[10] * num18 + array6[11] * num19;
					if ((num21 * (double)sbV2.x + num22 * (double)sbV2.y + num23 * (double)sbV2.z) / num20 > num20)
					{
						num16 *= CoupleOverK;
						flag = true;
					}
				}
				num6 += (double)array[num15] * (num17 * num17 + num18 * num18 + num19 * num19);
				double[] array8 = new double[4] { 1.0, num17, num18, num19 };
				for (int num24 = 0; num24 < 4; num24++)
				{
					for (int num25 = 0; num25 < 4; num25++)
					{
						array3[num24 * 4 + num25] += num16 * array8[num24] * array8[num25];
					}
					array4[num24] += num16 * array8[num24] * (double)sbV2.x;
					array4[4 + num24] += num16 * array8[num24] * (double)sbV2.y;
					array4[8 + num24] += num16 * array8[num24] * (double)sbV2.z;
				}
			}
			if (!flag)
			{
				break;
			}
			num12 = SquashRidge(cPar.CoupleSquash) * num6 / 3.0;
			for (int num26 = 1; num26 < 4; num26++)
			{
				array3[num26 * 4 + num26] += num12;
			}
			for (int num27 = 0; num27 < 3; num27++)
			{
				double[] array9 = Solve4(array3, array4[4 * num27], array4[4 * num27 + 1], array4[4 * num27 + 2], array4[4 * num27 + 3]);
				for (int num28 = 0; num28 < 4; num28++)
				{
					array6[4 * num27 + num28] = array9[num28];
				}
			}
		}
		if (CoupleIsochoric)
		{
			Isochoric(array6);
		}
		ShapeAsk(array6, num3, num4, num5);
		if (CoupleChestM > 0.0)
		{
			ChestCap(core, array6, num3, num4, num5);
		}
		cAffTx = array6[0];
		cAffTy = array6[4];
		cAffTz = array6[8];
		for (int num29 = 0; num29 < num; num29++)
		{
			float num30 = (core.Pinned[num29] ? 0f : core.MotionWeight[num29]);
			if (num30 <= 0f)
			{
				array[num29] = 0f;
				continue;
			}
			double num31 = (double)rest[num29].x - num3;
			double num32 = (double)rest[num29].y - num4;
			double num33 = (double)rest[num29].z - num5;
			array2[num29] = CoupleCap(new SbV3((float)(array6[0] + array6[1] * num31 + array6[2] * num32 + array6[3] * num33), (float)(array6[4] + array6[5] * num31 + array6[6] * num32 + array6[7] * num33), (float)(array6[8] + array6[9] * num31 + array6[10] * num32 + array6[11] * num33))) * num30;
			array[num29] = 1f;
		}
	}

	private static SbV3 CoupleCap(SbV3 t)
	{
		if (CoupleKneeM <= 0.0)
		{
			return t;
		}
		double num = Math.Sqrt(t.Sqr);
		if (num <= CoupleKneeM)
		{
			return t;
		}
		double num2 = (CoupleKneeM + CoupleBudgetM * Math.Tanh((num - CoupleKneeM) / CoupleBudgetM)) / num;
		return t * (float)num2;
	}

	private void ChestCap(SbVolumeCore core, double[] sol, double cx, double cy, double cz)
	{
		if (chestF == null)
		{
			chestF = ChestFrame(core) ?? new double[0];
		}
		if (chestF.Length < 6)
		{
			return;
		}
		double num = chestF[0];
		double num2 = chestF[1];
		double num3 = chestF[2];
		double num4 = sol[0];
		double num5 = sol[4];
		double num6 = sol[8];
		double num7 = num4 * num + num5 * num2 + num6 * num3;
		if (!(num7 >= 0.0 - CoupleChestM))
		{
			double num8 = 0.0 - CoupleChestM - num7;
			num4 += num * num8;
			num5 += num2 * num8;
			num6 += num3 * num8;
			double num9 = chestF[3] - cx;
			double num10 = chestF[4] - cy;
			double num11 = chestF[5] - cz;
			double num12 = num9 * num + num10 * num2 + num11 * num3;
			num9 -= num12 * num;
			num10 -= num12 * num2;
			num11 -= num12 * num3;
			double num13 = Math.Sqrt(num9 * num9 + num10 * num10 + num11 * num11);
			if (num13 > 0.0001)
			{
				double num14 = CoupleChestSlide * num8 / num13;
				num4 += num9 * num14;
				num5 += num10 * num14;
				num6 += num11 * num14;
			}
			sol[0] = num4;
			sol[4] = num5;
			sol[8] = num6;
		}
	}

	private static double[] ChestFrame(SbVolumeCore core)
	{
		SbV3[] rest = core.Rest;
		int num = rest.Length;
		int num2 = 0;
		int num3 = 0;
		double num4 = 0.0;
		double num5 = 0.0;
		double num6 = 0.0;
		double num7 = 0.0;
		double num8 = 0.0;
		double num9 = 0.0;
		for (int i = 0; i < num; i++)
		{
			if (core.Pinned[i])
			{
				num4 += (double)rest[i].x;
				num5 += (double)rest[i].y;
				num6 += (double)rest[i].z;
				num2++;
			}
			else
			{
				num7 += (double)rest[i].x;
				num8 += (double)rest[i].y;
				num9 += (double)rest[i].z;
				num3++;
			}
		}
		if (num2 < 3 || num3 == 0)
		{
			return null;
		}
		num4 /= (double)num2;
		num5 /= (double)num2;
		num6 /= (double)num2;
		num7 /= (double)num3;
		num8 /= (double)num3;
		num9 /= (double)num3;
		double[] array = new double[9];
		for (int j = 0; j < num; j++)
		{
			if (core.Pinned[j])
			{
				double num10 = (double)rest[j].x - num4;
				double num11 = (double)rest[j].y - num5;
				double num12 = (double)rest[j].z - num6;
				array[0] += num10 * num10;
				array[1] += num10 * num11;
				array[2] += num10 * num12;
				array[4] += num11 * num11;
				array[5] += num11 * num12;
				array[8] += num12 * num12;
			}
		}
		array[3] = array[1];
		array[6] = array[2];
		array[7] = array[5];
		double[] array2 = new double[9];
		double[] array3 = new double[3];
		Jacobi3(array, new double[9], array2, array3);
		int num13 = 0;
		for (int k = 1; k < 3; k++)
		{
			if (array3[k] < array3[num13])
			{
				num13 = k;
			}
		}
		double num14 = array2[num13];
		double num15 = array2[3 + num13];
		double num16 = array2[6 + num13];
		double num17 = Math.Sqrt(num14 * num14 + num15 * num15 + num16 * num16);
		if (!(num17 > 0.0))
		{
			return null;
		}
		num14 /= num17;
		num15 /= num17;
		num16 /= num17;
		if ((num7 - num4) * num14 + (num8 - num5) * num15 + (num9 - num6) * num16 < 0.0)
		{
			num14 = 0.0 - num14;
			num15 = 0.0 - num15;
			num16 = 0.0 - num16;
		}
		return new double[6] { num14, num15, num16, num7, num8, num9 };
	}

	private void Isochoric(double[] sol)
	{
		double[] array = cIsoF;
		double[] array2 = cIsoS;
		double[] array3 = cIsoA;
		double[] array4 = cIsoV;
		double[] array5 = cIsoL;
		double[] a = cIsoT;
		double[] array6 = cIsoW;
		for (int i = 0; i < 3; i++)
		{
			for (int j = 0; j < 3; j++)
			{
				array[3 * i + j] = (double)((i == j) ? 1 : 0) + sol[4 * i + 1 + j];
			}
		}
		double num = array[0] * (array[4] * array[8] - array[5] * array[7]) - array[1] * (array[3] * array[8] - array[5] * array[6]) + array[2] * (array[3] * array[7] - array[4] * array[6]);
		double num2 = CoupleDetTarget + (double)((cSolid != null && !SbContactSoft.On) ? cSolid.DentFraction : 0f);
		if (SbContactSoft.On && cSoft != null && Core != null && Core.TotalVolume > 0f)
		{
			if (!SbContactSoft.FarField)
			{
				num2 += (double)cSoft.FarVolumeMm3 * 1E-09 / (double)Core.TotalVolume;
			}
			if (cPar.SqueezeOut > 0f)
			{
				num2 += (double)(cPar.SqueezeOut * cSoft.PushedMm3) * 1E-09 / (double)Core.TotalVolume;
			}
		}
		if (!(num > 1E-06) || num >= num2)
		{
			return;
		}
		for (int k = 0; k < 3; k++)
		{
			for (int l = 0; l < 3; l++)
			{
				double num3 = 0.0;
				for (int m = 0; m < 3; m++)
				{
					num3 += array[3 * m + k] * array[3 * m + l];
				}
				array2[3 * k + l] = num3;
			}
		}
		Jacobi3(array2, a, array4, array5);
		double num4 = double.MaxValue;
		double num5 = 0.0;
		for (int n = 0; n < 3; n++)
		{
			array5[n] = Math.Sqrt(Math.Max(array5[n], 1E-12));
			num4 = Math.Min(num4, array5[n]);
			num5 += array5[n] / 3.0;
		}
		double num6 = 0.02 * num5;
		double num7 = 0.0;
		for (int num8 = 0; num8 < 3; num8++)
		{
			num7 += array5[num8] - num4 + num6;
		}
		double num9 = Math.Log(num2 / num);
		for (int num10 = 0; num10 < 3; num10++)
		{
			double num11 = (array5[num10] - num4 + num6) / num7;
			array6[num10] = array5[num10] * Math.Min(3.0, Math.Exp(num11 * num9));
		}
		for (int num12 = 0; num12 < 3; num12++)
		{
			for (int num13 = 0; num13 < 3; num13++)
			{
				double num14 = 0.0;
				for (int num15 = 0; num15 < 3; num15++)
				{
					num14 += array4[3 * num12 + num15] * array4[3 * num13 + num15] / array5[num15];
				}
				array3[3 * num12 + num13] = num14;
			}
		}
		for (int num16 = 0; num16 < 3; num16++)
		{
			for (int num17 = 0; num17 < 3; num17++)
			{
				double num18 = 0.0;
				for (int num19 = 0; num19 < 3; num19++)
				{
					num18 += array[3 * num16 + num19] * array3[3 * num19 + num17];
				}
				array2[3 * num16 + num17] = num18;
			}
		}
		for (int num20 = 0; num20 < 3; num20++)
		{
			for (int num21 = 0; num21 < 3; num21++)
			{
				double num22 = 0.0;
				for (int num23 = 0; num23 < 3; num23++)
				{
					num22 += array4[3 * num20 + num23] * array6[num23] * array4[3 * num21 + num23];
				}
				array3[3 * num20 + num21] = num22;
			}
		}
		for (int num24 = 0; num24 < 3; num24++)
		{
			for (int num25 = 0; num25 < 3; num25++)
			{
				double num26 = 0.0;
				for (int num27 = 0; num27 < 3; num27++)
				{
					num26 += array2[3 * num24 + num27] * array3[3 * num27 + num25];
				}
				sol[4 * num24 + 1 + num25] = num26 - (double)((num24 == num25) ? 1 : 0);
			}
		}
	}

	private static void Jacobi3(double[] S, double[] a, double[] V, double[] lam)
	{
		for (int i = 0; i < 9; i++)
		{
			a[i] = S[i];
			V[i] = ((i % 4 == 0) ? 1 : 0);
		}
		for (int j = 0; j < 12; j++)
		{
			for (int k = 0; k < 2; k++)
			{
				for (int l = k + 1; l < 3; l++)
				{
					double num = a[3 * k + l];
					if (!(Math.Abs(num) < 1E-15))
					{
						double num2 = 0.5 * Math.Atan2(2.0 * num, a[3 * l + l] - a[3 * k + k]);
						double num3 = Math.Cos(num2);
						double num4 = Math.Sin(num2);
						for (int m = 0; m < 3; m++)
						{
							double num5 = a[3 * m + k];
							double num6 = a[3 * m + l];
							a[3 * m + k] = num3 * num5 - num4 * num6;
							a[3 * m + l] = num4 * num5 + num3 * num6;
						}
						for (int n = 0; n < 3; n++)
						{
							double num7 = a[3 * k + n];
							double num8 = a[3 * l + n];
							a[3 * k + n] = num3 * num7 - num4 * num8;
							a[3 * l + n] = num4 * num7 + num3 * num8;
						}
						for (int num9 = 0; num9 < 3; num9++)
						{
							double num10 = V[3 * num9 + k];
							double num11 = V[3 * num9 + l];
							V[3 * num9 + k] = num3 * num10 - num4 * num11;
							V[3 * num9 + l] = num4 * num10 + num3 * num11;
						}
					}
				}
			}
		}
		for (int num12 = 0; num12 < 3; num12++)
		{
			lam[num12] = a[4 * num12];
		}
	}

	private static double[] Solve4(double[] M, double b0, double b1, double b2, double b3)
	{
		double[] array = new double[20];
		double[] array2 = new double[4] { b0, b1, b2, b3 };
		for (int i = 0; i < 4; i++)
		{
			for (int j = 0; j < 4; j++)
			{
				array[i * 5 + j] = M[i * 4 + j];
			}
			array[i * 5 + 4] = array2[i];
		}
		for (int k = 0; k < 4; k++)
		{
			int num = k;
			for (int l = k + 1; l < 4; l++)
			{
				if (Math.Abs(array[l * 5 + k]) > Math.Abs(array[num * 5 + k]))
				{
					num = l;
				}
			}
			if (Math.Abs(array[num * 5 + k]) < 1E-30)
			{
				return new double[4];
			}
			if (num != k)
			{
				for (int m = 0; m < 5; m++)
				{
					double num2 = array[k * 5 + m];
					array[k * 5 + m] = array[num * 5 + m];
					array[num * 5 + m] = num2;
				}
			}
			for (int n = 0; n < 4; n++)
			{
				if (n != k)
				{
					double num3 = array[n * 5 + k] / array[k * 5 + k];
					for (int num4 = k; num4 < 5; num4++)
					{
						array[n * 5 + num4] -= num3 * array[k * 5 + num4];
					}
				}
			}
		}
		return new double[4]
		{
			array[4] / array[0],
			array[9] / array[6],
			array[14] / array[12],
			array[19] / array[18]
		};
	}

	private static int ContactBitsFor(SbBulk bulk)
	{
		SbGroupSettings sbGroupSettings = bulk?.Settings;
		if (sbGroupSettings == null || !SbMain.MeshContact || !sbGroupSettings.ContactOn || !bulk.IsMune)
		{
			return 0;
		}
		return 1;
	}

	private void ContactRegions(SbBulk bulk)
	{
		SbRegionUnit sbRegionUnit = ((bulk != null && bulk.Owner != null) ? bulk.Owner.MuneUnit : null);
		if (sbRegionUnit != null && (sbRegionUnit.LeftRegion != cRegionA || sbRegionUnit.RightRegion != cRegionB))
		{
			cRegionA = sbRegionUnit.LeftRegion;
			cRegionB = sbRegionUnit.RightRegion;
			cRegionOf = null;
		}
		SbGroupSettings sbGroupSettings = bulk?.Settings;
		float num = ((sbGroupSettings != null) ? (Mathf.Clamp(sbGroupSettings.JointPhysicsSoftness, 0f, 100f) * 0.01f) : 0.5f);
		cImprint.CapM = ContactCapM * (0.6f + 0.8f * num);
		cYield = ((sbGroupSettings != null) ? Mathf.Clamp(sbGroupSettings.ContactYield, 0f, 100f) : 68f);
		cPar = ((sbGroupSettings != null && sbGroupSettings.ContactPar != null) ? sbGroupSettings.ContactPar : SbContactParams.Standard);
	}

	private void ContactBegin(SbCapsuleSnapshot caps, float dt)
	{
		if (dt > 0f)
		{
			cFrameDt = dt;
			float num = ((SoftCapHoldS > 0f) ? (1f - (float)Math.Exp((0f - dt) / SoftCapHoldS)) : 1f);
			cCapDt = ((dt >= cCapDt) ? dt : (cCapDt + (dt - cCapDt) * num));
		}
		ShapeFrame();
		if (ContactHandsGoneFrame > 0)
		{
			ContactHandsGone = Time.frameCount >= ContactHandsGoneFrame;
		}
		long timestamp = Stopwatch.GetTimestamp();
		int num2 = ResetRequested + ResetTranslation + ResetRotation + ResetEmergency;
		if (num2 != cResets)
		{
			cResets = num2;
			cPush.Reset();
			cImprint.ResetMotion();
			if (cSolid != null)
			{
				cSolid.Reset();
			}
			if (cFine != null)
			{
				cFine.Reset();
			}
			if (cFlesh != null)
			{
				cFlesh.Reset();
			}
			if (cSolidRegion != null)
			{
				cSolidRegion.FineShown = null;
			}
			if (cSoft != null)
			{
				cSoft.Reset();
			}
			cSoftActive = false;
			cColOutPrev.Clear();
			if (cSoftRegion != null)
			{
				cSoftRegion.FineShown = null;
			}
			CoreContactReset();
		}
		if (ContactBits == 0)
		{
			ContactRelease();
		}
		SbContactPush push = cPush;
		push.Caps.Clear();
		push.Surface = null;
		ContactNear = 0;
		cSurfaceOn = false;
		cObjOn = false;
		bool flag = caps != null && caps.Surfaces.Frames.Count > 0;
		bool flag2 = ContactBits != 0 && caps != null && (caps.Count > 0 || flag) && shell != null && shell.Count > 0 && sampleStarts != null;
		cColCount = 0;
		Core.ExternalHz = 0f;
		PullStepHz = (PullStepNow = 0f);
		if (ContactSolidOn)
		{
			if (flag2 && flag && !ContactHandsGone)
			{
				SolidColliders(caps.Surfaces);
			}
			Core.ExternalAwake = false;
			if (CoreContactOn)
			{
				CoreContactBegin(dt);
			}
			else
			{
				Core.Contacts = null;
				SolidCouple();
			}
			FarGrowth();
			if (SbContactSoft.On && flag2 && flag && !ContactHandsGone)
			{
				SoftSurface(caps);
			}
			else if (cObjSurface != null && cObjSurface.TriangleCount > 0)
			{
				cObjSurface.Begin();
			}
			ContactBeginMs = (float)((double)(Stopwatch.GetTimestamp() - timestamp) * 1000.0 / (double)Stopwatch.Frequency);
			return;
		}
		if (fOn)
		{
			FarReset();
		}
		if (flag2)
		{
			float units = Frame.Units;
			int count = shell.Count;
			SbSkinRegion region = shell.Region;
			if (cRest.Length < count)
			{
				cRest = new SbV3[count];
				cNrm = new SbV3[count];
				cArea = new float[count];
				cShown = new SbV3[count];
			}
			Vector3 vector = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
			Vector3 vector2 = -vector;
			for (int i = 0; i < count; i++)
			{
				Vector3 vector3 = shell.T[i];
				Vector3 vector4 = vector3 + SampleQ(i, render) * units;
				cRest[i] = V(vector3);
				cShown[i] = V(vector4);
				if (!flag)
				{
					cNrm[i] = V(SampleNormal(region, i));
				}
				cArea[i] = ((shell.PArea != null && i < shell.PArea.Length) ? (shell.PArea[i] / (units * units)) : 0.0001f);
				vector = Vector3.Min(vector, vector4);
				vector2 = Vector3.Max(vector2, vector4);
			}
			float num3 = 0.04f * units;
			float num4 = SbUnits.Len(ContactSkinMm * 0.001f);
			float num5 = 0f;
			vector -= new Vector3(num3, num3, num3);
			vector2 += new Vector3(num3, num3, num3);
			if (flag)
			{
				long timestamp2 = Stopwatch.GetTimestamp();
				cSurface.Cp = cPar;
				cSurface.Begin();
				SbSurfaceSnapshot surfaces = caps.Surfaces;
				cSurface.Receiver(cShown, count, 0.03f * units, 0.04f * units);
				float[] lead = null;
				if (cPoseOk && ContactLeadFrames > 0f)
				{
					Quaternion quaternion = cPoseR * Quaternion.Inverse(cPoseRp);
					Matrix4x4 matrix4x = Matrix4x4.TRS(cPoseO - quaternion * cPoseOp, quaternion, Vector3.one);
					cLead[0] = matrix4x.m00;
					cLead[1] = matrix4x.m01;
					cLead[2] = matrix4x.m02;
					cLead[3] = matrix4x.m03;
					cLead[4] = matrix4x.m10;
					cLead[5] = matrix4x.m11;
					cLead[6] = matrix4x.m12;
					cLead[7] = matrix4x.m13;
					cLead[8] = matrix4x.m20;
					cLead[9] = matrix4x.m21;
					cLead[10] = matrix4x.m22;
					cLead[11] = matrix4x.m23;
					cLead[12] = ContactLeadFrames;
					lead = cLead;
				}
				for (int j = 0; j < surfaces.Frames.Count; j++)
				{
					SbContactSurfaceRig.Fill(surfaces.Frames[j], cSurface, vector, vector2, surfaces.Own[j] ? SbSurfaceSnapshot.BreastOwn : SbSurfaceSnapshot.BreastOther, lead);
				}
				cSurface.Build(0.012f * units, units);
				num5 = Mathf.Max(num5, 2f * units);
				cSurfaceOn = cSurface.TriangleCount > 0;
				if (cSurfaceOn)
				{
					push.Surface = cSurface;
				}
				ContactSurfaceMs = (float)((double)(Stopwatch.GetTimestamp() - timestamp2) * 1000.0 / (double)Stopwatch.Frequency);
			}
			else
			{
				for (int k = 0; k < caps.Count; k++)
				{
					if ((caps.Mask[k] & ContactBits) != 0)
					{
						Vector3 vector5 = caps.Lo[k];
						Vector3 vector6 = caps.Hi[k];
						if (!(vector6.x < vector.x) && !(vector5.x > vector2.x) && !(vector6.y < vector.y) && !(vector5.y > vector2.y) && !(vector6.z < vector.z) && !(vector5.z > vector2.z))
						{
							push.Caps.Add(V(caps.P0[k]), V(caps.P1[k]), caps.Radius[k] + num4, V(caps.V0[k]), V(caps.V1[k]), ((caps.Half[k] & ContactBits) != 0) ? 0.5f : 1f);
							num5 = Mathf.Max(num5, Mathf.Max(caps.V0[k].magnitude, caps.V1[k].magnitude));
						}
					}
				}
			}
			if (++cPlNow == int.MaxValue)
			{
				Array.Clear(cPlStamp, 0, cPlStamp.Length);
				cPlNow = 2;
			}
			if (push.Surface != null)
			{
				ContactPlanes(count, dt, units);
			}
			if ((push.Caps.Count > 0 || push.Surface != null) && ContactPressOn)
			{
				SbVolumeCore core = Core;
				if (cPushFn == null)
				{
					cPushFn = delegate(float h)
					{
						push.Apply(core, h);
					};
				}
				core.ExternalForces = cPushFn;
				SbContactPush.Modal(Core, Mu, Core.MotionScale, (Motion.DriveLayers != null) ? Motion.DriveLayers.DirectionalStiffness : new SbV3(1f, 1f, 1f), out var mass, out var omega);
				push.Stiffness = SbContactPush.StiffnessFor(mass, omega);
				float margin = 0.015f * units + (num5 + Motion.MaxSpeed * Mathf.Max(1f, Motion.AppliedAmount) * units) * Mathf.Min(dt, 0.05f);
				push.Begin(Core, count, cRest, cNrm, cArea, sampleStarts, sampleIds, sampleWeights, units, Motion.AppliedAmount, dt, margin);
				ContactNear = push.Near;
				double num6 = 0.0;
				for (int l = 0; l < count; l++)
				{
					num6 += (double)cArea[l];
				}
				ContactAreaMm2 = (float)(num6 / (double)Math.Max(1, count) * 1000000.0);
				ContactHz = (float)(Math.Sqrt(omega) / (Math.PI * 2.0));
			}
		}
		if (ContactNear == 0)
		{
			Core.ExternalAwake = false;
		}
		ContactBeginMs = (float)((double)(Stopwatch.GetTimestamp() - timestamp) * 1000.0 / (double)Stopwatch.Frequency);
	}

	private void ContactPro(SbCapsuleSnapshot caps, float dt)
	{
		long timestamp = Stopwatch.GetTimestamp();
		for (int i = 0; i < cTouchedCount; i++)
		{
			cResidual[cTouched[i]] = Vector3.zero;
		}
		cTouchedCount = 0;
		cResidualOn = false;
		ContactImprintMaxMm = 0f;
		ContactPushMm = 0f;
		if (cSurfaceOn && cPush.PlaneHas != null && shell != null)
		{
			for (int j = 0; j < shell.Count && j < cPush.PlaneHas.Length; j++)
			{
				if (cPush.PlaneHas[j])
				{
					Vector3 vector = SampleQ(j, render) * Frame.Units;
					SbV3 sbV = cPush.PlaneM[j];
					float num = (vector.x * sbV.x + vector.y * sbV.y + vector.z * sbV.z) / Frame.Units * 1000f;
					if (num > ContactPushMm)
					{
						ContactPushMm = num;
					}
				}
			}
		}
		if (ContactSolidOn)
		{
			ContactPushMm = (CoreContactOn ? ContactCoreMm : ContactCoupleMm);
		}
		bool flag = ContactSolidOn && SbContactSoft.On && ContactImprintOn && vertexIds != null && ContactBits != 0;
		if (!flag && cSoftDirty)
		{
			SoftClear();
			cSoftActive = false;
			if (cSoft != null)
			{
				cSoft.Reset();
			}
			cSoftDirty = false;
		}
		if (!flag && cRec != null)
		{
			try
			{
				cRec.Close();
			}
			catch
			{
			}
			cRec = null;
		}
		if (ContactSolidOn)
		{
			if (SbContactSoft.On)
			{
				if (flag)
				{
					SoftStep(dt);
					cSoftDirty = true;
				}
			}
			else if ((cColCount > 0 || cSolidActive) && ContactImprintOn && vertexIds != null && ContactBits != 0)
			{
				ContactSolidStep(dt);
			}
			else if (cSolidRegion != null && cSolidRegion.FineShown != null)
			{
				cSolidRegion.FineShown = null;
			}
			if (CoreContactOn)
			{
				CoreContactEnd();
			}
		}
		else if ((cPush.Caps.Count > 0 || cSurfaceOn || cImprint.Moving > 0) && ContactImprintOn && vertexIds != null)
		{
			ContactImprint(dt);
		}
		ContactMs = ContactBeginMs + (float)((double)(Stopwatch.GetTimestamp() - timestamp) * 1000.0 / (double)Stopwatch.Frequency);
	}

	private void ContactImprint(float dt)
	{
		int num = vertexIds.Length;
		float units = Frame.Units;
		if (cResidual.Length < num)
		{
			cResidual = new Vector3[num];
			cTouched = new int[num];
		}
		if (cRegionOf == null || cRegionOf.Length != num)
		{
			BuildContactRows(num);
		}
		if (cWeldCount == 0 || cSkin == null || cSkin.Count != cWeldCount)
		{
			return;
		}
		SbContactImprint sbContactImprint = cImprint;
		sbContactImprint.Begin(units, cWeldCount);
		cFrame++;
		ContactRawMm = 0f;
		sbContactImprint.LambdaM = (cSurfaceOn ? ContactLambdaSurfaceM : 0.012f);
		if (cPlStamp.Length < cWeldCount)
		{
			cPlE = new SbV3[cWeldCount];
			cPlM = new SbV3[cWeldCount];
			cPlV = new SbV3[cWeldCount];
			cPlS = new float[cWeldCount];
			cPlF = new float[cWeldCount];
			cPlStamp = new int[cWeldCount];
		}
		SbContactSet caps = cPush.Caps;
		for (int i = 0; i < caps.Count; i++)
		{
			sbContactImprint.Caps.Add(caps.A[i], caps.B[i], caps.R[i], caps.Share[i]);
		}
		if (ContactDiag)
		{
			if (cDiagO.Length != num)
			{
				cDiagO = new Vector3[num];
				cDiagF = new Vector3[num];
				cDiagN = new Vector3[num];
				cDiagD = new float[num];
			}
			Array.Clear(cDiagO, 0, num);
			Array.Clear(cDiagF, 0, num);
			Array.Clear(cDiagN, 0, num);
			Array.Clear(cDiagD, 0, num);
		}
		float extra = Motion.MaxDisplacement * units + 0.005f * units;
		float num2 = SbContactPush.SurfaceReachM * units;
		for (int j = 0; j < num; j++)
		{
			if (caps.Count <= 0 && !cSurfaceOn)
			{
				break;
			}
			if (j % 16 == 0 && !RowBlockNear(j, Math.Min(num, j + 16), extra, cSurfaceOn ? num2 : (-1f)))
			{
				j += 15;
				continue;
			}
			int num3 = cRegionOf[j];
			if (num3 < 0)
			{
				continue;
			}
			int num4 = vertexIds[j];
			if (num4 >= vertexBlend.Length || vertexBlend[num4] <= ContactBlendFloor)
			{
				continue;
			}
			SbSkinRegion sbSkinRegion = ((num3 == 0) ? cRegionA : cRegionB);
			Vector3[] pureSkinPosCache = sbSkinRegion.PureSkinPosCache;
			int num5 = cIndexOf[j];
			if (pureSkinPosCache == null || num5 >= pureSkinPosCache.Length)
			{
				continue;
			}
			if (cDentNode == null)
			{
				BuildDentNodes();
			}
			float num6 = 0f;
			float num7 = 0f;
			float num8 = 0f;
			if (ContactExactOrigin)
			{
				int k = vertexStarts[j];
				for (int num9 = vertexStarts[j + 1]; k < num9; k++)
				{
					SbV3 sbV = render[vertexNodes[k]];
					float num10 = vertexWeights[k];
					num6 += sbV.x * num10;
					num7 += sbV.y * num10;
					num8 += sbV.z * num10;
				}
			}
			else
			{
				int l = j * 8;
				for (int num11 = l + 8; l < num11; l++)
				{
					SbV3 sbV2 = render[cDentNode[l]];
					float num12 = cDentW[l];
					num6 += sbV2.x * num12;
					num7 += sbV2.y * num12;
					num8 += sbV2.z * num12;
				}
			}
			Vector3 vector = pureSkinPosCache[num5] + new Vector3(num6, num7, num8) * units;
			if (SbContactImprint.DragOn)
			{
				SbV3 sbV3 = sbContactImprint.ShownDrag(cWeldOf[j]);
				vector += new Vector3(sbV3.x, sbV3.y, sbV3.z);
			}
			float num13 = ((!cSurfaceOn) ? sbContactImprint.DepthAt(V(vector), V(sbSkinRegion.ContactNormal(num5))) : ((sbContactImprint.Shown(cWeldOf[j]) > 0f || cSurface.Near(V(vector), 0f)) ? SurfaceDepth(cWeldOf[j], V(vector), V(sbSkinRegion.ContactNormal(num5)), num2, units) : 0f));
			if (num13 > 0f)
			{
				int num14 = cWeldOf[j];
				sbContactImprint.Set(num14, num13);
				if (SbContactImprint.DragOn && cSurfaceOn && num14 < cPrevAt.Length && cPrevAt[num14] == cFrame - 1 && dt > 1E-05f && cPlStamp[num14] == cPlNow)
				{
					SbV3 sbV4 = V(sbSkinRegion.ContactNormal(num5));
					SbV3 sbV5 = (V(vector) - cPrevP[num14]) * (1f / dt);
					SbV3 sbV6 = cPlV[num14] - sbV5;
					sbContactImprint.SetDrag(num14, sbV6 - sbV4 * SbV3.Dot(sbV6, sbV4));
				}
			}
			int num15 = cWeldOf[j];
			if (num15 >= cPrevAt.Length)
			{
				Array.Resize(ref cPrevP, cWeldCount);
				Array.Resize(ref cPrevAt, cWeldCount);
			}
			if (num15 < cPrevAt.Length)
			{
				cPrevP[num15] = V(vector);
				cPrevAt[num15] = cFrame;
			}
			if (ContactDiag)
			{
				float num16 = 0f;
				float num17 = 0f;
				float num18 = 0f;
				int m = vertexStarts[j];
				for (int num19 = vertexStarts[j + 1]; m < num19; m++)
				{
					SbV3 sbV7 = render[vertexNodes[m]];
					float num20 = vertexWeights[m];
					num16 += sbV7.x * num20;
					num17 += sbV7.y * num20;
					num18 += sbV7.z * num20;
				}
				cDiagO[j] = vector;
				cDiagF[j] = pureSkinPosCache[num5] + new Vector3(num16, num17, num18) * units;
				cDiagN[j] = sbSkinRegion.ContactNormal(num5);
				cDiagD[j] = num13;
			}
		}
		sbContactImprint.EndBlock();
		long timestamp2 = Stopwatch.GetTimestamp();
		ContactSolveMs = 0f;
		if (sbContactImprint.Touched > 0 || sbContactImprint.Moving > 0)
		{
			sbContactImprint.Solve(cSkin, dt);
			ContactSolveMs = (float)((double)(Stopwatch.GetTimestamp() - timestamp2) * 1000.0 / (double)Stopwatch.Frequency);
			float num21 = 1E-05f * units;
			for (int n = 0; n < num; n++)
			{
				int num22 = cRegionOf[n];
				if (num22 < 0)
				{
					continue;
				}
				float num23 = sbContactImprint.Shown(cWeldOf[n]);
				SbV3 p = sbContactImprint.ShownDrag(cWeldOf[n]);
				if (!(num23 < num21) || !(num23 > 0f - num21) || !(p.Sqr < num21 * num21))
				{
					SbSkinRegion sbSkinRegion2 = ((num22 == 0) ? cRegionA : cRegionB);
					int i2 = cIndexOf[n];
					cResidual[n] = ((num23 > 0f) ? U(sbContactImprint.Direction(V(sbSkinRegion2.ContactNormal(i2)), V(sbSkinRegion2.ContactNormalWide(i2)), num23) * num23) : (sbSkinRegion2.ContactNormal(i2) * (0f - num23))) + U(p);
					cTouched[cTouchedCount++] = n;
					if (num23 > 0f)
					{
						ContactImprintMaxMm = Mathf.Max(ContactImprintMaxMm, num23 / units * 1000f);
					}
				}
			}
		}
		sbContactImprint.End();
		cResidualOn = cTouchedCount > 0;
	}

	private void SolidColliders(SbSurfaceSnapshot sur)
	{
		float[] lead = null;
		float num = (SbContactSoft.On ? SoftLeadFrames : ContactLeadFrames);
		if (cPoseOk && num > 0f)
		{
			Quaternion quaternion = cPoseR * Quaternion.Inverse(cPoseRp);
			Matrix4x4 matrix4x = Matrix4x4.TRS(cPoseO - quaternion * cPoseOp, quaternion, Vector3.one);
			cLead[0] = matrix4x.m00;
			cLead[1] = matrix4x.m01;
			cLead[2] = matrix4x.m02;
			cLead[3] = matrix4x.m03;
			cLead[4] = matrix4x.m10;
			cLead[5] = matrix4x.m11;
			cLead[6] = matrix4x.m12;
			cLead[7] = matrix4x.m13;
			cLead[8] = matrix4x.m20;
			cLead[9] = matrix4x.m21;
			cLead[10] = matrix4x.m22;
			cLead[11] = matrix4x.m23;
			cLead[12] = num;
			lead = cLead;
		}
		for (int i = 0; i < sur.Frames.Count; i++)
		{
			SbContactSurfaceRig.Frame frame = sur.Frames[i];
			SbHandColliders sbHandColliders = ((frame != null && frame.Rig != null) ? frame.Rig.Hands : null);
			if (sbHandColliders != null && frame.M != null && frame.M.Length != 0)
			{
				if (cColKey.Length < cColCount + sbHandColliders.Count)
				{
					Array.Resize(ref cColKey, 2 * (cColCount + sbHandColliders.Count));
					Array.Resize(ref cCol, 14 * cColKey.Length);
					Array.Resize(ref cColArm, cColKey.Length);
				}
				cColCount += sbHandColliders.World(frame.M, frame.Mp, lead, cCol, cColKey, cColCount, cColArm, frame.LimbCap);
			}
		}
	}

	private void FarGrowth()
	{
		SbVolumeCore core = Core;
		FarRequestMm3 = (FarGivenMm3 = (FarSaturation = 0f));
		FullRequestMm3 = (FullGivenMm3 = 0f);
		int num;
		float num2;
		if (SbContactSoft.FarField && SbContactSoft.On && cSoft != null && cSoftActive)
		{
			num = ((!ContactHandsGone) ? 1 : 0);
			if (num != 0)
			{
				num2 = cSoft.FarVolumeMm3;
				goto IL_007c;
			}
		}
		else
		{
			num = 0;
		}
		num2 = 0f;
		goto IL_007c;
		IL_007c:
		float num3 = num2;
		float num4 = ((num != 0) ? cPar.FarFullness : 0f);
		float num5 = ((num != 0) ? cSoft.PushedMm3 : 0f);
		bool flag = num4 > 0f && num5 > 0f;
		if (core == null || !(num3 > 0f || flag) || shell == null || sampleStarts == null || cCoupleWeld == null || core.TotalVolume <= 0f)
		{
			if (fOn)
			{
				FarReset();
			}
			return;
		}
		int num6 = core.X.Length;
		int count = shell.Count;
		if (cCoupleWeld.Length < 3 * count)
		{
			if (fOn)
			{
				FarReset();
			}
			return;
		}
		if (fR.Length != num6)
		{
			fR = new float[num6];
			fPr = new float[num6];
			fPw = new float[num6];
			fT = new float[num6];
			fNear = new float[num6];
			fE = new float[num6];
			fCsig = -1f;
		}
		float num7 = Math.Max(1f, FarClearMm);
		if (num7 != fCsig)
		{
			FarKernel(core, num7, out fCs, out fCi, out fCw);
			fCsig = num7;
		}
		Array.Clear(fR, 0, num6);
		Array.Clear(fPr, 0, num6);
		Array.Clear(fPw, 0, num6);
		bool flag2 = false;
		for (int i = 0; i < count; i++)
		{
			float num8 = 0f;
			float num9 = 0f;
			for (int j = 0; j < 3; j++)
			{
				int num10 = cCoupleWeld[3 * i + j];
				if (num10 >= 0)
				{
					float num11 = cCoupleBary[3 * i + j];
					num8 += num11 * cSoft.FarResponse(num10);
					cSoft.CoupleWant(num10, out var weight);
					num9 += num11 * weight;
				}
			}
			float num12 = ((shell.PArea != null && i < shell.PArea.Length) ? shell.PArea[i] : 1f);
			int k = sampleStarts[i];
			for (int num13 = sampleStarts[i + 1]; k < num13; k++)
			{
				int num14 = sampleIds[k];
				float num15 = Math.Abs(sampleWeights[k]) * num12;
				if (num8 > 0f)
				{
					fR[num14] += num8 * num15;
					flag2 = true;
				}
				fPr[num14] += Math.Min(1f, num9) * num15;
				fPw[num14] += num15;
			}
		}
		bool flag3 = flag2 && num3 > 0f;
		double num16 = (double)core.TotalVolume * 1000000000.0;
		double num17 = (double)num5 / Math.Max(1.0, num16);
		double num18 = (flag ? ((double)(num4 * FullMaxShare) * num16 * num17 * num17 / (num17 * num17 + (double)(FullKnee * FullKnee))) : 0.0);
		bool flag4 = num18 > 0.0 && num6 % 3 == 0;
		if (!flag3 && !flag4)
		{
			if (fOn)
			{
				FarReset();
			}
			return;
		}
		int num19 = num6 / 3;
		for (int l = 0; l < num6; l++)
		{
			double num20 = 0.0;
			double num21 = 0.0;
			for (int m = fCs[l]; m < fCs[l + 1]; m++)
			{
				int num22 = fCi[m];
				float num23 = fCw[m] * fPw[num22];
				num20 += (double)num23;
				num21 += (double)(fCw[m] * fPr[num22]);
			}
			float num24 = ((num20 > 0.0) ? ((float)Math.Min(1.0, num21 / num20)) : 0f);
			fNear[l] = num24;
			float num25 = (core.Pinned[l] ? 0f : core.MotionWeight[l]);
			fT[l] = ((flag3 && num25 > 0f) ? (fR[l] * num25 * (1f - num24)) : 0f);
			fE[l] = ((flag4 && !core.Pinned[l] && l / num19 == 1) ? (1f - num24) : 0f);
		}
		SbVolumeCore.Tet[] tets = core.Tets;
		if (fG.Length != tets.Length)
		{
			fG = new float[tets.Length];
			fG2 = new float[tets.Length];
			fGB = new double[tets.Length];
		}
		double num26 = 0.0;
		double num27 = 0.0;
		double num28 = 0.0;
		for (int n = 0; n < tets.Length; n++)
		{
			float num29 = 0.25f * (fT[tets[n].A] + fT[tets[n].B] + fT[tets[n].C] + fT[tets[n].D]);
			fG[n] = num29;
			if (num29 > 0f)
			{
				num26 += (double)(num29 * tets[n].Volume);
				num27 += (double)tets[n].Volume;
			}
			float num30 = 0.25f * (fE[tets[n].A] + fE[tets[n].B] + fE[tets[n].C] + fE[tets[n].D]);
			fG2[n] = num30;
			if (num30 > 0f)
			{
				num28 += (double)(num30 * tets[n].Volume);
			}
		}
		if (!(num26 > 0.0))
		{
			flag3 = false;
		}
		if (!(num28 > 0.0))
		{
			flag4 = false;
		}
		if (!flag3 && !flag4)
		{
			if (fOn)
			{
				FarReset();
			}
			return;
		}
		double num31 = (double)(Math.Max(0f, FarMaxShare) * core.TotalVolume) * 1000000000.0;
		if ((double)num3 > num31)
		{
			num3 = (float)num31;
		}
		float val = ((Motion != null) ? Motion.Amount : 1f);
		double num32 = Math.Max(0f, FarMaxGrow);
		double num33 = 0.0;
		double num34 = 0.0;
		double num35 = 0.0;
		double num36 = 0.0;
		for (int num37 = 0; num37 < tets.Length; num37++)
		{
			fGB[num37] = 0.0;
		}
		if (flag3)
		{
			num33 = (double)num3 * 1E-09 / Math.Max(0.25, Math.Min(1f, val));
			double num38 = num32 * num27;
			double num39 = 0.0;
			double num40 = num33 / num26;
			if (num33 >= num38)
			{
				num40 = double.PositiveInfinity;
			}
			else
			{
				for (int num41 = 0; num41 < 40; num41++)
				{
					if (!(FarFill(tets, num40, num32) < num33))
					{
						break;
					}
					num40 *= 2.0;
				}
				for (int num42 = 0; num42 < 30; num42++)
				{
					double num43 = 0.5 * (num39 + num40);
					if (FarFill(tets, num43, num32) < num33)
					{
						num39 = num43;
					}
					else
					{
						num40 = num43;
					}
				}
			}
			for (int num44 = 0; num44 < tets.Length; num44++)
			{
				double num45 = ((!(fG[num44] > 0f)) ? 0.0 : (double.IsInfinity(num40) ? num32 : Math.Min(num32, num40 * (double)fG[num44])));
				fGB[num44] = num45;
				if (num45 > 1E-06)
				{
					num35 += num45 * (double)tets[num44].Volume;
				}
			}
		}
		if (flag4)
		{
			num34 = Math.Min(num18, Math.Max(0.0, num31 - (double)(flag3 ? num3 : 0f))) * 1E-09 / Math.Max(0.25, Math.Min(1f, val));
			double num46 = 0.0;
			for (int num47 = 0; num47 < tets.Length; num47++)
			{
				if (fG2[num47] > 0f)
				{
					num46 += Math.Max(0.0, num32 - fGB[num47]) * (double)tets[num47].Volume;
				}
			}
			double num48 = 0.0;
			double num49 = num34 / num28;
			if (num34 >= num46)
			{
				num49 = double.PositiveInfinity;
			}
			else
			{
				for (int num50 = 0; num50 < 40; num50++)
				{
					if (!(FullFill(tets, num49, num32) < num34))
					{
						break;
					}
					num49 *= 2.0;
				}
				for (int num51 = 0; num51 < 30; num51++)
				{
					double num52 = 0.5 * (num48 + num49);
					if (FullFill(tets, num52, num32) < num34)
					{
						num48 = num52;
					}
					else
					{
						num49 = num52;
					}
				}
			}
			for (int num53 = 0; num53 < tets.Length; num53++)
			{
				if (fG2[num53] > 0f)
				{
					double num54 = Math.Max(0.0, num32 - fGB[num53]);
					double num55 = (double.IsInfinity(num49) ? num54 : Math.Min(num54, num49 * (double)fG2[num53]));
					fGB[num53] += num55;
					if (num55 > 1E-06)
					{
						num36 += num55 * (double)tets[num53].Volume;
					}
				}
			}
		}
		for (int num56 = 0; num56 < tets.Length; num56++)
		{
			double num57 = fGB[num56];
			if (num57 > 1E-06)
			{
				tets[num56].Grow = (float)Math.Exp((0.0 - Math.Log(1.0 + num57)) / 3.0);
			}
			else
			{
				tets[num56].Grow = 0f;
			}
		}
		core.ZoneVolume = core.TotalVolume + (float)(num35 + num36);
		if (core.ZoneWeight == null || core.ZoneWeight.Length != num6)
		{
			core.ZoneWeight = new float[num6];
		}
		for (int num58 = 0; num58 < num6; num58++)
		{
			core.ZoneWeight[num58] = 1f - fNear[num58];
		}
		fOn = true;
		if (core.ExternalForces != null)
		{
			core.ExternalAwake = true;
		}
		FarRequestMm3 = (float)(num33 * 1000000000.0);
		FarGivenMm3 = (float)(num35 * 1000000000.0);
		FarSaturation = ((FarRequestMm3 > 0f) ? (1f - FarGivenMm3 / FarRequestMm3) : 0f);
		FullRequestMm3 = (float)(num34 * 1000000000.0);
		FullGivenMm3 = (float)(num36 * 1000000000.0);
	}

	private double FarFill(SbVolumeCore.Tet[] T, double gam, double gmax)
	{
		double num = 0.0;
		for (int i = 0; i < T.Length; i++)
		{
			float num2 = fG[i];
			if (num2 > 0f)
			{
				num += Math.Min(gmax, gam * (double)num2) * (double)T[i].Volume;
			}
		}
		return num;
	}

	private double FullFill(SbVolumeCore.Tet[] T, double gam, double gmax)
	{
		double num = 0.0;
		for (int i = 0; i < T.Length; i++)
		{
			float num2 = fG2[i];
			if (num2 > 0f)
			{
				num += Math.Min(Math.Max(0.0, gmax - fGB[i]), gam * (double)num2) * (double)T[i].Volume;
			}
		}
		return num;
	}

	private void FarReset()
	{
		SbVolumeCore core = Core;
		fOn = false;
		if (core != null)
		{
			SbVolumeCore.Tet[] tets = core.Tets;
			for (int i = 0; i < tets.Length; i++)
			{
				tets[i].Grow = 0f;
			}
			core.ZoneVolume = core.TotalVolume;
			core.ZoneWeight = null;
		}
	}

	private static void FarKernel(SbVolumeCore core, float sigmaMm, out int[] st, out int[] li, out float[] wt)
	{
		SbV3[] rest = core.Rest;
		int num = rest.Length;
		float num2 = sigmaMm * 0.001f;
		float num3 = 9f * num2 * num2;
		float num4 = 1f / (2f * num2 * num2);
		List<int> list = new List<int>();
		List<float> list2 = new List<float>();
		st = new int[num + 1];
		for (int i = 0; i < num; i++)
		{
			for (int j = 0; j < num; j++)
			{
				float sqr = (rest[j] - rest[i]).Sqr;
				if (sqr < num3)
				{
					list.Add(j);
					list2.Add((float)Math.Exp((0f - sqr) * num4));
				}
			}
			st[i + 1] = list.Count;
		}
		li = list.ToArray();
		wt = list2.ToArray();
	}

	private void SolidCouple()
	{
		ContactCoupleMm = 0f;
		cExitOn = false;
		FocusBoost = (FocusBoostWant = 1f);
		ExitOverMaxMm = (ExitOverMeanMm = 0f);
		SbVolumeCore core = Core;
		if (core == null || core.Q == null)
		{
			return;
		}
		int num = core.Q.Length;
		ShapeClear(num);
		bool flag = SbContactSoft.On && cSoft != null && cSoft.Ready;
		if ((cColCount == 0 || !cSoftActive) && cColOutPrev.Count > 0)
		{
			cColOutPrev.Clear();
		}
		if (CoupleHz <= 0f)
		{
			return;
		}
		bool num2;
		if (!flag)
		{
			if (cSolid == null || !cSolidActive)
			{
				return;
			}
			num2 = cSolidD.Length == 0;
		}
		else
		{
			num2 = !cSoftActive;
		}
		if (num2 || shell == null || sampleStarts == null)
		{
			return;
		}
		SbSkinRegion region = shell.Region;
		SbShell sbShell = region?.Shell;
		if (sbShell == null || region.ContactWeldOf == null)
		{
			return;
		}
		int count = shell.Count;
		SbContactProxy sbContactProxy = (flag ? cSoftProxy : null);
		if (cCoupleWeld == null || cCoupleRegion != region || cCoupleWeld.Length != 3 * count || cCoupleProxy != sbContactProxy)
		{
			cCoupleRegion = region;
			cCoupleProxy = sbContactProxy;
			cCoupleWeld = new int[3 * count];
			cCoupleBary = new float[3 * count];
			for (int i = 0; i < count; i++)
			{
				int[] array = new int[3]
				{
					(i < sbShell.B0.Length) ? sbShell.B0[i] : (-1),
					(i < sbShell.B1.Length) ? sbShell.B1[i] : (-1),
					(i < sbShell.B2.Length) ? sbShell.B2[i] : (-1)
				};
				float[] array2 = new float[3]
				{
					sbShell.W0[i],
					sbShell.W1[i],
					sbShell.W2[i]
				};
				for (int j = 0; j < 3; j++)
				{
					cCoupleWeld[3 * i + j] = ((array[j] >= 0 && array[j] < region.ContactWeldOf.Length) ? region.ContactWeldOf[array[j]] : (-1));
					cCoupleBary[3 * i + j] = array2[j];
					if (sbContactProxy != null)
					{
						cCoupleWeld[3 * i + j] = sbContactProxy.Nearest(cCoupleWeld[3 * i + j]);
					}
				}
			}
		}
		if (cCoupleAcc.Length != num)
		{
			cCoupleAcc = new SbV3[num];
			cCoupleW = new float[num];
		}
		for (int k = 0; k < num; k++)
		{
			cCoupleAcc[k] = default(SbV3);
			cCoupleW[k] = 0f;
		}
		float units = Frame.Units;
		float num3 = 1f / units;
		int num4 = (flag ? cSoft.Count : cSolidD.Length);
		bool flag2 = false;
		bool flag3 = flag && SoftColliderPull && cColCount > 0;
		cExitA0 = SoftExitAreaCm2;
		ExitOverMaxMm = (ExitOverMeanMm = 0f);
		if (flag3)
		{
			if (cSampleP.Length < count)
			{
				cSampleP = new SbV3[count];
			}
			double num5 = 0.0;
			double num6 = 0.0;
			double num7 = 0.0;
			for (int l = 0; l < count; l++)
			{
				SbV3 sbV = V(shell.T[l] + SampleQ(l, render) * units);
				cSampleP[l] = sbV;
				num5 += (double)sbV.x;
				num6 += (double)sbV.y;
				num7 += (double)sbV.z;
			}
			SbV3 sbV2 = new SbV3((float)(num5 / (double)count), (float)(num6 / (double)count), (float)(num7 / (double)count));
			if (cColOut.Length < cColCount)
			{
				cColOut = new SbV3[cColCount];
			}
			for (int m = 0; m < cColCount; m++)
			{
				SbContactSolid.Closest(cCol, m, sbV2.x, sbV2.y, sbV2.z, out var qx, out var qy, out var qz);
				SbV3 sbV3 = new SbV3(sbV2.x - qx, sbV2.y - qy, sbV2.z - qz);
				float num8 = (float)Math.Sqrt(sbV3.Sqr);
				SbV3 sbV4 = ((num8 > 1E-09f) ? (sbV3 * (1f / num8)) : default(SbV3));
				int key = cColKey[m];
				float maxAngle = SoftExitTurnDeg * (float)Math.PI / 180f * (ExitLive ? (60f * Math.Max(0.001f, cFrameDt)) : 1f);
				if (cColOutPrev.TryGetValue(key, out var value) && value.Sqr > 0.5f)
				{
					sbV4 = ((sbV4.Sqr < 0.5f) ? value : TurnToward(value, sbV4, maxAngle));
				}
				cColOut[m] = sbV4;
				cColOutPrev[key] = sbV4;
			}
			FlattenSlabs();
			ColliderBoxes();
			if (ExitLive)
			{
				exitGain = cPar.SoftExitGain;
			}
			else
			{
				float num9 = (float)Math.PI * 2f * SoftCoupleHz * Math.Max(0.001f, cCapDt);
				exitGain = Math.Min(cPar.SoftExitGain, 1.6f / (num9 * num9));
			}
			if (cExitA0 > 0f)
			{
				if (cSampleE.Length < count)
				{
					cSampleE = new SbV3[count];
					cSampleS = new int[count + 1];
				}
				if (cColA.Length < cColCount)
				{
					cColA = new float[cColCount];
				}
				for (int n = 0; n < cColCount; n++)
				{
					cColA[n] = 0f;
				}
				float num10 = cPar.SoftExitFreeMm * 0.001f * units;
				int num11 = 0;
				cSampleS[0] = 0;
				float num12 = 0f;
				double num13 = 0.0;
				int num14 = 0;
				for (int num15 = 0; num15 < count; num15++)
				{
					cSampleS[num15 + 1] = num11;
					if (!ColliderExit(cSampleP[num15], out var e, out var _, any: true))
					{
						continue;
					}
					cSampleE[num15] = e;
					if (cSampleK.Length < num11 + cHits)
					{
						int newSize = Math.Max(2 * cSampleK.Length, num11 + cHits + 64);
						Array.Resize(ref cSampleK, newSize);
						Array.Resize(ref cSampleW, newSize);
					}
					for (int num16 = 0; num16 < cHits; num16++)
					{
						cSampleK[num11] = cHitC[num16];
						cSampleW[num11] = cHitT[num16];
						num11++;
					}
					cSampleS[num15 + 1] = num11;
					float num17 = (float)Math.Sqrt(e.Sqr) - num10;
					if (!(num17 <= 0f))
					{
						if (num17 > num12)
						{
							num12 = num17;
						}
						num13 += (double)num17;
						num14++;
						float num18 = num17 / (0.002f * units);
						num18 = ((num18 >= 1f) ? 1f : (num18 * num18 * (3f - 2f * num18)));
						float num19 = ((shell.PArea != null && num15 < shell.PArea.Length) ? shell.PArea[num15] : 0f) * num3 * num3 * num18;
						for (int num20 = 0; num20 < cHits; num20++)
						{
							cColA[cHitC[num20]] += num19 * cHitT[num20];
						}
					}
				}
				float num21 = cExitA0 * 0.0001f;
				for (int num22 = 0; num22 < cColCount; num22++)
				{
					cColA[num22] /= cColA[num22] + num21;
				}
				ShapeArm();
				ExitOverMaxMm = num12 * num3 * 1000f;
				ExitOverMeanMm = ((num14 > 0) ? ((float)(num13 / (double)num14) * num3 * 1000f) : 0f);
			}
		}
		cLogPressed = 0;
		cLogPx = (cLogPy = (cLogPz = (cLogArea = 0.0)));
		cAffTx = (cAffTy = (cAffTz = 0.0));
		cExN = 0;
		cExitA = 0f;
		cExitOn = false;
		double num23 = 0.0;
		for (int num24 = 0; num24 < count; num24++)
		{
			float num25 = 0f;
			float num26 = 0f;
			float num27 = 0f;
			float num28 = 0f;
			float num29 = 0f;
			float num30 = 0f;
			float num31 = 0f;
			bool flag4 = false;
			float num32 = 0f;
			float a = 0f;
			float b = 0f;
			float c = 0f;
			float num33 = 0f;
			for (int num34 = 0; num34 < 3; num34++)
			{
				int num35 = cCoupleWeld[3 * num24 + num34];
				if (num35 >= 0 && num35 < num4)
				{
					float num36 = cCoupleBary[3 * num24 + num34];
					SbV3 sbV5;
					if (flag)
					{
						sbV5 = cSoft.CoupleWant(num35, out var weight);
						num28 += num36 * weight;
						flag4 = flag4 || weight > 0f;
						SbV3 sbV6 = cSoft.CoupleGrip(num35);
						num29 += sbV6.x * num36;
						num30 += sbV6.y * num36;
						num31 += sbV6.z * num36;
					}
					else
					{
						sbV5 = cSolid.CoupleWant(cSolidD, num35, out var use);
						flag4 = flag4 || use;
					}
					num25 += sbV5.x * num36;
					num26 += sbV5.y * num36;
					num27 += sbV5.z * num36;
				}
			}
			if (flag && SoftCoupleGain != 1f && !(SoftForceA0Cm2 > 0f))
			{
				num25 = (num25 - num29) * SoftCoupleGain + num29;
				num26 = (num26 - num30) * SoftCoupleGain + num30;
				num27 = (num27 - num31) * SoftCoupleGain + num31;
			}
			bool flag5 = false;
			if (CoupleSupportK > 0f && !flag4 && !flag)
			{
				double[] gapO = cSolid.GapO;
				double num37 = double.NegativeInfinity;
				for (int num38 = 0; num38 < 3; num38++)
				{
					int num39 = cCoupleWeld[3 * num24 + num38];
					if (num39 >= 0 && gapO != null && num39 < gapO.Length && gapO[num39] > num37)
					{
						num37 = gapO[num39];
					}
				}
				flag5 = num37 > (double)((0f - CoupleSupportM) * units);
			}
			if (flag3)
			{
				float num40 = 1f;
				bool flag6;
				int which2;
				SbV3 e2;
				if (cExitA0 > 0f)
				{
					int num41 = cSampleS[num24];
					int num42 = cSampleS[num24 + 1];
					flag6 = num42 > num41;
					which2 = (flag6 ? cSampleK[num41] : (-1));
					e2 = (flag6 ? cSampleE[num24] : default(SbV3));
					if (flag6)
					{
						num40 = 0f;
						for (int num43 = num41; num43 < num42; num43++)
						{
							num40 += cColA[cSampleK[num43]] * cSampleW[num43];
						}
					}
				}
				else
				{
					flag6 = ColliderExit(cSampleP[num24], out e2, out which2, any: false);
				}
				if (flag6)
				{
					float num44 = (float)Math.Sqrt(e2.Sqr);
					float num45 = cPar.SoftExitFreeMm * 0.001f * units;
					float num46 = num44 - num45;
					if (num46 > 0f)
					{
						float num47 = exitGain * num40 * num46 / num44;
						num25 += e2.x * num47;
						num26 += e2.y * num47;
						num27 += e2.z * num47;
						num32 = exitGain * num40;
						a = e2.x / num44;
						b = e2.y / num44;
						c = e2.z / num44;
						num33 = num46 * num3;
						float num48 = num46 / (0.002f * units);
						num48 = ((num48 >= 1f) ? 1f : (num48 * num48 * (3f - 2f * num48)));
						if (num48 > num28)
						{
							num28 = num48;
						}
						flag4 = true;
					}
				}
			}
			if ((!flag5 && num25 * num25 + num26 * num26 + num27 * num27 < 1E-12f * units * units) || (CoupleContactOnly && !flag4 && !flag5))
			{
				continue;
			}
			float num49 = ((shell.PArea != null && num24 < shell.PArea.Length) ? shell.PArea[num24] : 1f);
			if (flag)
			{
				num49 *= Math.Min(1f, num28);
			}
			if (flag5)
			{
				num25 = (num26 = (num27 = 0f));
				num49 *= CoupleSupportK;
			}
			num25 *= num3 * num49;
			num26 *= num3 * num49;
			num27 *= num3 * num49;
			cLogPressed++;
			cLogPx += num25;
			cLogPy += num26;
			cLogPz += num27;
			cLogArea += num49;
			double num50 = 0.0;
			double num51 = 0.0;
			int num52 = sampleStarts[num24];
			for (int num53 = sampleStarts[num24 + 1]; num52 < num53; num52++)
			{
				int num54 = sampleIds[num52];
				float num55 = sampleWeights[num52];
				SbV3 sbV7 = cCoupleAcc[num54];
				cCoupleAcc[num54] = new SbV3(sbV7.x + num25 * num55, sbV7.y + num26 * num55, sbV7.z + num27 * num55);
				cCoupleW[num54] += Math.Abs(num55) * num49;
				num50 += (double)Math.Abs(num55);
				num51 += (double)num55;
				shSigned[num54] += num55 * num49;
			}
			num23 += (double)num49 * num50;
			if (num32 > 0f && ExitLive && flag3)
			{
				if (cExE.Length <= cExN)
				{
					int newSize2 = Math.Max(64, 2 * cExE.Length);
					Array.Resize(ref cExE, newSize2);
					Array.Resize(ref cExO, newSize2);
					Array.Resize(ref cExA, newSize2);
				}
				cExE[cExN] = new SbV3(a, b, c);
				cExO[cExN] = num33;
				cExA[cExN] = (float)((double)num49 * num51 * (double)num32);
				cExN++;
			}
			flag2 = true;
		}
		if (!flag2)
		{
			return;
		}
		if (cExN > 0 && num23 > 0.0)
		{
			float num56 = (float)(1.0 / num23);
			for (int num57 = 0; num57 < cExN; num57++)
			{
				cExA[num57] *= num56;
				if (cExA[num57] > 0f)
				{
					cExitA += cExA[num57];
				}
			}
			cExitOn = true;
		}
		if (cLocal.Length != num)
		{
			cLocal = new float[num];
			cLocalW0 = new float[num];
		}
		Array.Copy(cCoupleW, cLocalW0, num);
		ShapeRaw(num, cFrameDt);
		if (CoupleAffine)
		{
			CoupleAffineTargets(core);
		}
		if (flag)
		{
			LocalWeights(core);
		}
		else
		{
			for (int num58 = 0; num58 < num; num58++)
			{
				cLocal[num58] = 1f;
			}
			cLocalBoost = 1f;
		}
		float amount = Motion.Amount;
		float num59 = (flag ? SoftCoupleHz : CoupleHz);
		cCoupleZeta = (flag ? SoftCoupleZeta : CoupleZeta);
		cHoldZeta = (flag ? SoftHoldZeta : CoupleHoldZeta);
		ContactForceGain = (ContactForceGainRaw = 0f);
		if (flag && SoftForceA0Cm2 > 0f)
		{
			float num60 = SoftForceA0Cm2 * (float)Math.Pow(4.0, (50f - cYield) / 50f);
			float num61 = ((core.ModalOmega > 1f) ? core.ModalOmega : ((float)Math.PI * 6f));
			float num62 = (ContactForceGainRaw = (float)(cLogArea * (double)num3 * (double)num3) / (num60 * 0.0001f));
			if (num62 > cPar.SoftForceMaxGain)
			{
				num62 = cPar.SoftForceMaxGain;
			}
			ContactForceGain = num62;
			num59 = num61 * (float)Math.Sqrt(num62) / ((float)Math.PI * 2f);
			cCoupleZeta = 0.5f;
			cHoldZeta = 0f;
		}
		if (flag)
		{
			PullCaps(core, (float)Math.PI * 2f * num59);
		}
		else
		{
			FocusBoost = (FocusBoostWant = 1f);
			cExitOn = false;
			cPullScale = (PullScale = 1f);
		}
		float num63 = 39.478416f * num59 * num59 / Math.Max(1f, amount);
		float num64 = 0f;
		if (cCoupleT.Length != num)
		{
			cCoupleT = new SbV3[num];
			cCoupleX0 = new SbV3[num];
		}
		float num65 = 1f / Math.Max(0.25f, amount);
		if (cExitOn)
		{
			float num66 = Math.Max(0.001f, amount);
			float num67 = num66 * num65;
			double num68 = 0.0;
			double num69 = 0.0;
			double num70 = 0.0;
			for (int num71 = 0; num71 < cExN; num71++)
			{
				cExO[num71] /= num66;
				double num72 = cExA[num71] * cExO[num71];
				num68 += (double)cExE[num71].x * num72;
				num69 += (double)cExE[num71].y * num72;
				num70 += (double)cExE[num71].z * num72;
			}
			cExT0 = new SbV3((float)num68, (float)num69, (float)num70) * num67;
			cExitS = num67;
			DeltaWeights(core);
		}
		for (int num73 = 0; num73 < num; num73++)
		{
			float num74 = cCoupleW[num73];
			cCoupleX0[num73] = core.X[num73];
			if (!(num74 > 0f))
			{
				cCoupleAcc[num73] = default(SbV3);
				cCoupleT[num73] = default(SbV3);
				continue;
			}
			SbV3 sbV8 = cCoupleAcc[num73] * (1f / num74);
			num64 = Math.Max(num64, sbV8.Sqr);
			cCoupleAcc[num73] = sbV8 * num63;
			cCoupleT[num73] = sbV8 * num65;
		}
		ShapeGiveBack(core, num65, num63);
		ContactCoupleMm = (float)Math.Sqrt(num64) * 1000f;
		if (CoupleLog && ++cCoupleLogN % 60 == 0)
		{
			double num75 = 0.0;
			double num76 = 0.0;
			double num77 = 0.0;
			int num78 = 0;
			SbV3[] x = core.X;
			SbV3[] rest = core.Rest;
			for (int num79 = 0; num79 < num && num79 < rest.Length; num79++)
			{
				if (!core.Pinned[num79])
				{
					num75 += (double)(x[num79].x - rest[num79].x);
					num76 += (double)(x[num79].y - rest[num79].y);
					num77 += (double)(x[num79].z - rest[num79].z);
					num78++;
				}
			}
			if (num78 > 0)
			{
				num75 /= (double)num78;
				num76 /= (double)num78;
				num77 /= (double)num78;
			}
			double num80 = ((cLogArea > 0.0) ? (1.0 / cLogArea) : 0.0);
			SbMain.Log.LogInfo(string.Format(CultureInfo.InvariantCulture, "[SoftBody] contact pull {0}: pressed {1}, push ({2:F1} {3:F1} {4:F1}) mm, affine ({5:F1} {6:F1} {7:F1}) mm, field ({8:F1} {9:F1} {10:F1}) mm, max target {11:F1} mm, amount {12:F2}", (region == cRegionA) ? "L" : "R", cLogPressed, cLogPx * num80 * 1000.0, cLogPy * num80 * 1000.0, cLogPz * num80 * 1000.0, cAffTx * 1000.0, cAffTy * 1000.0, cAffTz * 1000.0, num75 * 1000.0, num76 * 1000.0, num77 * 1000.0, ContactCoupleMm, amount));
		}
		if (core.ExternalAcceleration == null || core.ExternalAcceleration.Length != num)
		{
			core.ExternalAcceleration = new SbV3[num];
		}
		cCoupleOmega = (float)Math.PI * 2f * num59;
		PullSteps(core);
		if (cCoupleFn == null)
		{
			cCoupleFn = delegate
			{
				SbV3[] externalAcceleration = core.ExternalAcceleration;
				int num81 = Math.Min(externalAcceleration.Length, cCoupleAcc.Length);
				if (!CoupleContactOnly)
				{
					for (int num82 = 0; num82 < num81; num82++)
					{
						externalAcceleration[num82] = cCoupleAcc[num82] * ((num82 < cLocal.Length) ? cLocal[num82] : 1f);
					}
				}
				else
				{
					float num83 = cPullScale;
					float num84 = ((num83 == 1f) ? 1f : ((float)Math.Sqrt(num83)));
					float num85 = cCoupleOmega * cCoupleOmega * num83;
					float num86 = 2f * cCoupleZeta * cCoupleOmega * num84;
					SbV3[] x2 = core.X;
					SbV3[] velocity = core.Velocity;
					float num87 = ((SoftAcrossMaxOmegaDt > 0f) ? (SoftAcrossMaxOmegaDt / Math.Max(0.001f, cCapDt)) : 0f);
					float num88 = num87 * num87;
					float num89 = 0f;
					float num90 = 0f;
					float num91 = 0f;
					if (cExitOn)
					{
						double num92 = 0.0;
						double num93 = 0.0;
						double num94 = 0.0;
						SbV3[] array3 = cCoupleX0;
						float[] array4 = cDeltaW;
						int num95 = Math.Min(num81, Math.Min(array4.Length, array3.Length));
						for (int num96 = 0; num96 < num95; num96++)
						{
							float num97 = array4[num96];
							if (num97 != 0f)
							{
								num92 += (double)(num97 * (x2[num96].x - array3[num96].x));
								num93 += (double)(num97 * (x2[num96].y - array3[num96].y));
								num94 += (double)(num97 * (x2[num96].z - array3[num96].z));
							}
						}
						double num98 = 0.0;
						double num99 = 0.0;
						double num100 = 0.0;
						for (int num101 = 0; num101 < cExN; num101++)
						{
							SbV3 sbV9 = cExE[num101];
							double num102 = (double)cExO[num101] - ((double)sbV9.x * num92 + (double)sbV9.y * num93 + (double)sbV9.z * num94);
							if (!(num102 <= 0.0))
							{
								double num103 = (double)cExA[num101] * num102;
								num98 += (double)sbV9.x * num103;
								num99 += (double)sbV9.y * num103;
								num100 += (double)sbV9.z * num103;
							}
						}
						float num104 = cExitS;
						num89 = (float)(num98 * (double)num104) - cExT0.x;
						num90 = (float)(num99 * (double)num104) - cExT0.y;
						num91 = (float)(num100 * (double)num104) - cExT0.z;
					}
					for (int num105 = 0; num105 < num81; num105++)
					{
						float num106 = ((num105 < cLocal.Length) ? cLocal[num105] : 1f);
						if (cCoupleW[num105] <= 0f || num106 <= 0f)
						{
							externalAcceleration[num105] = default(SbV3);
						}
						else
						{
							SbV3 sbV10 = cCoupleT[num105];
							SbV3 sbV11 = cCoupleX0[num105];
							float num107 = (float)Math.Sqrt(sbV10.x * sbV10.x + sbV10.y * sbV10.y + sbV10.z * sbV10.z);
							float num108 = ((num107 > 1E-12f) ? ((velocity[num105].x * sbV10.x + velocity[num105].y * sbV10.y + velocity[num105].z * sbV10.z) / num107) : 0f);
							float num109 = ((num107 > 1E-12f) ? (num86 * num108 / num107) : 0f);
							float num110 = 0f;
							float num111 = 0f;
							float num112 = 0f;
							if (cHoldZeta > 0f && num107 > 1E-12f)
							{
								float num113 = 2f * cHoldZeta * cCoupleOmega * num84;
								float num114 = 1f / num107;
								num110 = num113 * (velocity[num105].x - num108 * sbV10.x * num114);
								num111 = num113 * (velocity[num105].y - num108 * sbV10.y * num114);
								num112 = num113 * (velocity[num105].z - num108 * sbV10.z * num114);
							}
							float num115 = ((num106 == 1f) ? 1f : ((float)Math.Sqrt(num106)));
							float num116 = core.MotionWeight[num105];
							float num117 = sbV10.x - (x2[num105].x - sbV11.x) + num116 * num89;
							float num118 = sbV10.y - (x2[num105].y - sbV11.y) + num116 * num90;
							float num119 = sbV10.z - (x2[num105].z - sbV11.z) + num116 * num91;
							float num120 = num85 * num106;
							if (num88 > 0f && num120 > num88)
							{
								float num121 = num117;
								float num122 = num118;
								float num123 = num119;
								float num124 = 0f;
								float num125 = 0f;
								float num126 = 0f;
								float num127 = 0f;
								if (num107 > 1E-12f)
								{
									float num128 = 1f / num107;
									num125 = sbV10.x * num128;
									num126 = sbV10.y * num128;
									num127 = sbV10.z * num128;
									num124 = num117 * num125 + num118 * num126 + num119 * num127;
									num121 = num117 - num124 * num125;
									num122 = num118 - num124 * num126;
									num123 = num119 - num124 * num127;
								}
								externalAcceleration[num105] = new SbV3(num120 * num124 * num125 + num88 * num121 - (num109 * sbV10.x + num110) * num115, num120 * num124 * num126 + num88 * num122 - (num109 * sbV10.y + num111) * num115, num120 * num124 * num127 + num88 * num123 - (num109 * sbV10.z + num112) * num115);
							}
							else
							{
								externalAcceleration[num105] = new SbV3(num85 * num106 * num117 - (num109 * sbV10.x + num110) * num115, num85 * num106 * num118 - (num109 * sbV10.y + num111) * num115, num85 * num106 * num119 - (num109 * sbV10.z + num112) * num115);
							}
						}
					}
				}
			};
		}
		core.ExternalForces = cCoupleFn;
		core.ExternalAwake = true;
	}

	internal Vector3 ContactResidualAtVertex(int id, out bool own)
	{
		own = false;
		if (vertexRow == null || id < 0 || id >= vertexRow.Length)
		{
			return Vector3.zero;
		}
		int num = vertexRow[id];
		if (num < 0)
		{
			return Vector3.zero;
		}
		own = cOwnRow != null && num < cOwnRow.Length && cOwnRow[num];
		if (!cResidualOn || num >= cResidual.Length)
		{
			return Vector3.zero;
		}
		Vector3 result = cResidual[num];
		if (!turnDisplay)
		{
			return result;
		}
		return turnX * result.x + turnY * result.y + turnZ * result.z;
	}

	private static void SoftCacheDir()
	{
		if (SbContactSoft.CacheDir == null)
		{
			try
			{
				SbContactSoft.CacheDir = Path.Combine(Path.Combine(Paths.CachePath, "IsvratEverythingJellyPhysic"), "contact");
			}
			catch
			{
			}
		}
	}

	internal static void SoftPrefetch(SbSkinRegion region)
	{
		SbContactSkin sbContactSkin = region?.ContactSkin;
		if (sbContactSkin == null || region.SoftPrefetched == sbContactSkin || !SbContactSoft.On || !ContactSolidOn || !ContactImprintOn)
		{
			return;
		}
		region.SoftPrefetched = sbContactSkin;
		if (sbContactSkin.Pos == null || sbContactSkin.Tri == null || region.ContactWeldOf == null || region.ContactBindNormal == null)
		{
			return;
		}
		SbContactProxy sbContactProxy = region.ProxyFor(sbContactSkin);
		SbContactSkin sbContactSkin2 = ((sbContactProxy != null) ? sbContactProxy.Skin : sbContactSkin);
		int count = sbContactSkin2.Count;
		if (count <= 0 || sbContactSkin2.Pos.Length < count)
		{
			return;
		}
		SbV3[] array = new SbV3[count];
		SbV3[] array2 = new SbV3[count];
		bool[] array3 = new bool[count];
		int[] contactWeldOf = region.ContactWeldOf;
		Vector3[] contactBindNormal = region.ContactBindNormal;
		for (int i = 0; i < contactWeldOf.Length && i < contactBindNormal.Length; i++)
		{
			int num = contactWeldOf[i];
			if (sbContactProxy != null)
			{
				num = ((num >= 0 && num < sbContactProxy.Full) ? sbContactProxy.CoarseOf[num] : (-1));
			}
			if (num >= 0 && num < count && !array3[num])
			{
				array[num] = sbContactSkin2.Pos[num];
				array2[num] = V(contactBindNormal[i]);
				array3[num] = true;
			}
		}
		SoftCacheDir();
		try
		{
			SbContactSoft.Prefetch(sbContactSkin2.Pos, count, sbContactSkin2.Tri, sbContactSkin2.Border, sbContactSkin2.BindPerMeter, WindingSign(array, array2, array3, sbContactSkin2.Tri));
		}
		catch (Exception ex)
		{
			SbMain.Log.LogInfo("[SoftBody] contact prefetch failed: " + ex.Message);
		}
	}

	private static float WindingSign(SbV3[] S, SbV3[] N, bool[] have, int[] tri)
	{
		double num = 0.0;
		for (int i = 0; i + 2 < tri.Length; i += 3)
		{
			int num2 = tri[i];
			int num3 = tri[i + 1];
			int num4 = tri[i + 2];
			if (num2 < have.Length && num3 < have.Length && num4 < have.Length && have[num2] && have[num3] && have[num4])
			{
				SbV3 a = SbV3.Cross(S[num3] - S[num2], S[num4] - S[num2]);
				num += (double)SbV3.Dot(a, N[num2] + N[num3] + N[num4]);
			}
		}
		return (!(num < 0.0)) ? 1 : (-1);
	}

	private static void W3(BinaryWriter w, SbV3 v)
	{
		w.Write(v.x);
		w.Write(v.y);
		w.Write(v.z);
	}

	private void SoftRecordFrame(SbContactSkin skin, int n, float u, float dt, bool after, bool on)
	{
		string softRecordDir = SoftRecordDir;
		if (cRec != null && (softRecordDir == null || softRecordDir != cRecDir))
		{
			try
			{
				cRec.Close();
			}
			catch
			{
			}
			cRec = null;
			try
			{
				if (cRecH != null)
				{
					cRecH.Close();
				}
			}
			catch
			{
			}
			cRecH = null;
			try
			{
				if (cRecD != null)
				{
					cRecD.Close();
				}
			}
			catch
			{
			}
			cRecD = null;
		}
		if (softRecordDir == null)
		{
			return;
		}
		try
		{
			if (cRec == null)
			{
				Directory.CreateDirectory(softRecordDir);
				cRecDir = softRecordDir;
				cRec = new BinaryWriter(File.Create(Path.Combine(softRecordDir, "soft_" + ((shell.Region == cRegionA) ? "L" : "R") + ".rec")));
				cRecH = new BinaryWriter(File.Create(Path.Combine(softRecordDir, "soft_" + ((shell.Region == cRegionA) ? "L" : "R") + ".hand")));
				cRecH.Write(Encoding.ASCII.GetBytes("MFSHND1"));
				BinaryWriter binaryWriter = cRec;
				binaryWriter.Write(Encoding.ASCII.GetBytes("MFSREC1"));
				binaryWriter.Write(n);
				for (int i = 0; i < n; i++)
				{
					W3(binaryWriter, skin.Pos[i]);
				}
				binaryWriter.Write(skin.Tri.Length);
				int[] tri = skin.Tri;
				foreach (int value in tri)
				{
					binaryWriter.Write(value);
				}
				for (int k = 0; k < n; k++)
				{
					binaryWriter.Write((skin.Border != null && k < skin.Border.Length) ? skin.Border[k] : 1E+09f);
				}
				binaryWriter.Write(skin.BindPerMeter);
				binaryWriter.Write(cSoftSign);
				binaryWriter.Write(cSoftRf != null);
				binaryWriter.Write((cSoftRf != null) ? cSoftRfEdge : SbContactRefineMesh.EdgeM);
				binaryWriter.Write((cSoftRf != null) ? cSoftRfLevels : SbContactRefineMesh.Levels);
				SbContactSkin sbContactSkin = ((cSoftProxy != null) ? cSoftRegion.ContactSkin : null);
				if (sbContactSkin != null && sbContactSkin.Pos != null && sbContactSkin.Tri != null && sbContactSkin.Count == cSoftProxy.Full)
				{
					cRecD = new BinaryWriter(File.Create(Path.Combine(softRecordDir, "dense_" + ((shell.Region == cRegionA) ? "L" : "R") + ".rec")));
					BinaryWriter binaryWriter2 = cRecD;
					int count = sbContactSkin.Count;
					binaryWriter2.Write(Encoding.ASCII.GetBytes("MFDREC1"));
					binaryWriter2.Write(count);
					for (int l = 0; l < count; l++)
					{
						W3(binaryWriter2, sbContactSkin.Pos[l]);
					}
					binaryWriter2.Write(sbContactSkin.Tri.Length);
					tri = sbContactSkin.Tri;
					foreach (int value2 in tri)
					{
						binaryWriter2.Write(value2);
					}
					for (int m = 0; m < count; m++)
					{
						binaryWriter2.Write((sbContactSkin.Border != null && m < sbContactSkin.Border.Length) ? sbContactSkin.Border[m] : 1E+09f);
					}
					binaryWriter2.Write(sbContactSkin.BindPerMeter);
				}
				if (after)
				{
					return;
				}
			}
			BinaryWriter binaryWriter3 = cRec;
			if (!after)
			{
				binaryWriter3.Write((byte)1);
				binaryWriter3.Write(dt);
				binaryWriter3.Write(u);
				binaryWriter3.Write(ContactHandsGone);
				BinaryWriter binaryWriter4 = cRecD;
				int num = cFullS.Length;
				if (binaryWriter4 != null && cSoftProxy != null && num == cSoftProxy.Full)
				{
					binaryWriter4.Write((byte)1);
					for (int num2 = 0; num2 < num; num2++)
					{
						W3(binaryWriter4, cFullS[num2]);
					}
					for (int num3 = 0; num3 < num; num3++)
					{
						W3(binaryWriter4, cFullN[num3]);
					}
					for (int num4 = 0; num4 < num; num4++)
					{
						binaryWriter4.Write(cFullHave[num4]);
					}
				}
				for (int num5 = 0; num5 < n; num5++)
				{
					W3(binaryWriter3, cSolidS[num5]);
				}
				for (int num6 = 0; num6 < n; num6++)
				{
					W3(binaryWriter3, cSolidN[num6]);
				}
				for (int num7 = 0; num7 < n; num7++)
				{
					binaryWriter3.Write(cSolidHave[num7]);
				}
				int num8 = (cSurfaceOn ? cSurface.VertexCount : 0);
				int num9 = (cSurfaceOn ? cSurface.TriangleCount : 0);
				if (cRecN.Length < num8)
				{
					cRecN = new SbV3[num8];
					cRecV = new SbV3[num8];
				}
				if (num8 > 0)
				{
					cSurface.ExportHits(cRecN, cRecV);
				}
				binaryWriter3.Write(num8);
				for (int num10 = 0; num10 < num8; num10++)
				{
					W3(binaryWriter3, cSurface.V[num10]);
					W3(binaryWriter3, cRecN[num10]);
					W3(binaryWriter3, cRecV[num10]);
				}
				binaryWriter3.Write(num9);
				for (int num11 = 0; num11 < 3 * num9; num11++)
				{
					binaryWriter3.Write(cSurface.T[num11]);
				}
				for (int num12 = 0; num12 < num9; num12++)
				{
					binaryWriter3.Write(cSurface.TShare[num12]);
					binaryWriter3.Write(cSurface.TPass[num12]);
				}
				BinaryWriter binaryWriter5 = cRecH;
				if (binaryWriter5 != null)
				{
					binaryWriter5.Write(num8);
					for (int num13 = 0; num13 < num8; num13++)
					{
						binaryWriter5.Write(cSurface.VHand[num13]);
					}
					binaryWriter5.Write(num9);
					for (int num14 = 0; num14 < num9; num14++)
					{
						binaryWriter5.Write(cSurface.HandFlags(num14));
						binaryWriter5.Write(cSurface.TPassH[num14]);
					}
				}
				int num15 = ((!ContactHandsGone) ? cColCount : 0);
				binaryWriter3.Write(num15);
				for (int num16 = 0; num16 < 14 * num15; num16++)
				{
					binaryWriter3.Write(cCol[num16]);
				}
				for (int num17 = 0; num17 < num15; num17++)
				{
					binaryWriter3.Write(cColKey[num17]);
				}
			}
			else
			{
				binaryWriter3.Write((byte)2);
				binaryWriter3.Write(on);
				for (int num18 = 0; num18 < n; num18++)
				{
					W3(binaryWriter3, cSoftD[num18]);
				}
				binaryWriter3.Write(cSoftPush.Length);
				for (int num19 = 0; num19 < cSoftPush.Length; num19++)
				{
					W3(binaryWriter3, cSoftPush[num19]);
				}
				for (int num20 = 0; num20 < cSoftOn.Length; num20++)
				{
					binaryWriter3.Write(cSoftOn[num20]);
				}
			}
		}
		catch (Exception ex)
		{
			SbMain.Log.LogWarning("[SoftBody] contact record: " + ex.Message);
			try
			{
				if (cRec != null)
				{
					cRec.Close();
				}
			}
			catch
			{
			}
			cRec = null;
			try
			{
				if (cRecH != null)
				{
					cRecH.Close();
				}
			}
			catch
			{
			}
			cRecH = null;
			try
			{
				if (cRecD != null)
				{
					cRecD.Close();
				}
			}
			catch
			{
			}
			cRecD = null;
			SoftRecordDir = null;
		}
	}

	private void SoftSurface(SbCapsuleSnapshot caps)
	{
		float units = Frame.Units;
		int count = shell.Count;
		if (cRest.Length < count)
		{
			cRest = new SbV3[count];
			cNrm = new SbV3[count];
			cArea = new float[count];
			cShown = new SbV3[count];
		}
		Vector3 vector = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
		Vector3 vector2 = -vector;
		for (int i = 0; i < count; i++)
		{
			Vector3 vector3 = shell.T[i] + SampleQ(i, render) * units;
			cShown[i] = V(vector3);
			vector = Vector3.Min(vector, vector3);
			vector2 = Vector3.Max(vector2, vector3);
		}
		float num = Mathf.Max(0.04f, SbSurfaceSet.EntryM * cPar.ArmPass);
		float num2 = Mathf.Max(num, SbSurfaceSet.ArmFrontM(cPar.ArmPass));
		float num3 = num * units;
		cHandBox[0] = V(vector - new Vector3(num3, num3, num3));
		cHandBox[1] = V(vector2 + new Vector3(num3, num3, num3));
		float num4 = num2 * units;
		vector -= new Vector3(num4, num4, num4);
		vector2 += new Vector3(num4, num4, num4);
		long timestamp = Stopwatch.GetTimestamp();
		cSurface.Cp = cPar;
		cSurface.Begin();
		SbSurfaceSnapshot surfaces = caps.Surfaces;
		cSurface.Receiver(cShown, count, 0.03f * units, num2 * units, num * units);
		float[] lead = null;
		if (cPoseOk && SoftLeadFrames > 0f)
		{
			Quaternion quaternion = cPoseR * Quaternion.Inverse(cPoseRp);
			Matrix4x4 matrix4x = Matrix4x4.TRS(cPoseO - quaternion * cPoseOp, quaternion, Vector3.one);
			cLead[0] = matrix4x.m00;
			cLead[1] = matrix4x.m01;
			cLead[2] = matrix4x.m02;
			cLead[3] = matrix4x.m03;
			cLead[4] = matrix4x.m10;
			cLead[5] = matrix4x.m11;
			cLead[6] = matrix4x.m12;
			cLead[7] = matrix4x.m13;
			cLead[8] = matrix4x.m20;
			cLead[9] = matrix4x.m21;
			cLead[10] = matrix4x.m22;
			cLead[11] = matrix4x.m23;
			cLead[12] = SoftLeadFrames;
			lead = cLead;
		}
		for (int j = 0; j < surfaces.Frames.Count; j++)
		{
			SbContactSurfaceRig.Fill(surfaces.Frames[j], cSurface, vector, vector2, surfaces.Own[j] ? SbSurfaceSnapshot.BreastOwn : SbSurfaceSnapshot.BreastOther, lead, cHandBox);
		}
		if (cPar.Objects >= 0.5f)
		{
			ObjectBox = new SbObjectBox(V(vector), V(vector2));
		}
		int num5 = 0;
		ContactObjectMs = 0f;
		SbContactPar sbContactPar = SbContactPar.Take();
		try
		{
			if (surfaces.Objects != null && surfaces.Objects.Count > 0)
			{
				long timestamp2 = Stopwatch.GetTimestamp();
				if (cObj == null)
				{
					cObj = new SbObjectScratch();
				}
				if (cObjSurface == null)
				{
					cObjSurface = new SbSurfaceSet();
				}
				float num6 = Mathf.Max(0f, (SbContactSoft.ObjMaxPushMm + SbContactSoft.ObjShownReachMm) * 0.001f * units - num4);
				Vector3 vector4 = new Vector3(num6, num6, num6);
				Vector3 p = vector - vector4;
				Vector3 p2 = vector2 + vector4;
				cObjSurface.Cp = cPar;
				cObjSurface.Begin();
				cObjSurface.Receiver(cShown, count, 0.03f * units, num4 + num6, num * units);
				num5 = SbObjectFill.Fill(surfaces.Objects, cObjSurface, V(p), V(p2), surfaces.Receiver, lead, cPar.ArmPass, units, cObj);
				if (num5 > 0)
				{
					cObjSurface.Build(0.006f * units, units, 64, near: false, sbContactPar, V(p), V(p2));
					cObjOn = cObjSurface.TriangleCount > 0;
				}
				ContactObjectMs = (float)((double)(Stopwatch.GetTimestamp() - timestamp2) * 1000.0 / (double)Stopwatch.Frequency);
			}
			else if (cObjSurface != null && cObjSurface.TriangleCount > 0)
			{
				cObjSurface.Begin();
			}
			cSurface.Build(0.006f * units, units, 64, near: false, sbContactPar);
		}
		finally
		{
			SbContactPar.Give(sbContactPar);
		}
		cSurfaceOn = cSurface.TriangleCount > 0;
		ContactSurfaceMs = (float)((double)(Stopwatch.GetTimestamp() - timestamp) * 1000.0 / (double)Stopwatch.Frequency);
	}

	/// <summary>1.0.6: contact is off for this breast (Contact or its Breast
	/// contact switch) - the fine contact lets go at once. Before, it kept
	/// stepping and kept the last dent coupled into the motion, so a breast
	/// stayed squeezed with every contact switch off.</summary>
	private void ContactRelease()
	{
		if (!cSoftActive && !cSolidActive && !cSoftDirty && cColCount == 0)
		{
			return;
		}
		SoftClear();
		cSoftActive = false;
		cSoftDirty = false;
		if (cSoft != null)
		{
			cSoft.Reset();
		}
		cSolidActive = false;
		if (cSolid != null)
		{
			cSolid.Reset();
		}
		if (cSolidRegion != null)
		{
			cSolidRegion.FineShown = null;
		}
		cColOutPrev.Clear();
		cColCount = 0;
	}

	private void SoftClear()
	{
		if (cSoftRegion != null && cSoftRegion.FineShown != null)
		{
			cSoftRegion.FineShown = null;
		}
	}

	private void SoftStep(float dt)
	{
		int num = vertexIds.Length;
		float units = Frame.Units;
		if (cResidual.Length < num)
		{
			cResidual = new Vector3[num];
			cTouched = new int[num];
		}
		if (cRegionOf == null || cRegionOf.Length != num)
		{
			BuildContactRows(num);
		}
		SbSkinRegion sbSkinRegion = ((shell != null) ? shell.Region : null);
		if (sbSkinRegion == null)
		{
			return;
		}
		SbContactSkin contactSkin = sbSkinRegion.ContactSkin;
		if (contactSkin == null || contactSkin.Pos == null || contactSkin.Tri == null || sbSkinRegion.ContactWeldOf == null)
		{
			return;
		}
		long timestamp = Stopwatch.GetTimestamp();
		SbContactProxy sbContactProxy = sbSkinRegion.ProxyFor(contactSkin);
		sbSkinRegion.DentShading = sbContactProxy != null && !DentShadingOff;
		int count = contactSkin.Count;
		SbV3[] array;
		SbV3[] array2;
		bool[] array3;
		if (sbContactProxy == null)
		{
			if (cSolidS.Length != count)
			{
				cSolidS = new SbV3[count];
				cSolidN = new SbV3[count];
				cSolidD = new SbV3[count];
				cSolidHave = new bool[count];
			}
			array = cSolidS;
			array2 = cSolidN;
			array3 = cSolidHave;
		}
		else
		{
			if (cFullS.Length != count)
			{
				cFullS = new SbV3[count];
				cFullN = new SbV3[count];
				cFullHave = new bool[count];
			}
			if (cSolidS.Length != sbContactProxy.N)
			{
				cSolidS = new SbV3[sbContactProxy.N];
				cSolidN = new SbV3[sbContactProxy.N];
				cSolidD = new SbV3[sbContactProxy.N];
				cSolidHave = new bool[sbContactProxy.N];
			}
			array = cFullS;
			array2 = cFullN;
			array3 = cFullHave;
		}
		Array.Clear(array3, 0, count);
		Vector3[] pureSkinPosCache = sbSkinRegion.PureSkinPosCache;
		int[] vertIdx = sbSkinRegion.VertIdx;
		if (pureSkinPosCache == null || vertIdx == null)
		{
			return;
		}
		if (cOwnRow == null || cOwnRow.Length != num)
		{
			cOwnRow = new bool[num];
			foreach (int num2 in vertIdx)
			{
				int num3 = ((num2 >= 0 && num2 < vertexRow.Length) ? vertexRow[num2] : (-1));
				if (num3 >= 0)
				{
					cOwnRow[num3] = true;
				}
			}
		}
		int[] array4 = ((sbContactProxy != null && SoftRecordDir == null && cRecD == null) ? sbContactProxy.CoarseOf : null);
		for (int j = 0; j < vertIdx.Length; j++)
		{
			int num4 = vertIdx[j];
			int num5 = ((num4 >= 0 && num4 < vertexRow.Length) ? vertexRow[num4] : (-1));
			if (num5 < 0 || j >= pureSkinPosCache.Length || j >= sbSkinRegion.ContactWeldOf.Length)
			{
				continue;
			}
			int num6 = sbSkinRegion.ContactWeldOf[j];
			if (num6 < 0 || num6 >= count || array3[num6])
			{
				continue;
			}
			if (array4 != null && num6 < array4.Length && array4[num6] < 0)
			{
				array3[num6] = true;
				continue;
			}
			float num7 = 0f;
			float num8 = 0f;
			float num9 = 0f;
			int k = vertexStarts[num5];
			for (int num10 = vertexStarts[num5 + 1]; k < num10; k++)
			{
				SbV3 sbV = render[vertexNodes[k]];
				float num11 = vertexWeights[k];
				num7 += sbV.x * num11;
				num8 += sbV.y * num11;
				num9 += sbV.z * num11;
			}
			array[num6] = V(pureSkinPosCache[j] + new Vector3(num7, num8, num9) * units);
			array2[num6] = V(sbSkinRegion.ContactNormal(j));
			array3[num6] = true;
		}
		SbContactSkin sbContactSkin = contactSkin;
		int num12 = count;
		if (sbContactProxy != null)
		{
			sbContactProxy.Gather(array, array2, array3, cSolidS, cSolidN, cSolidHave);
			sbContactSkin = sbContactProxy.Skin;
			num12 = sbContactProxy.N;
		}
		float edgeM = 0f;
		int levels = 0;
		SbRefine sbRefine = null;
		if (sbContactProxy != null)
		{
			if (SbContactRefineMesh.Enabled)
			{
				edgeM = SbContactRefineMesh.EdgeMOf(cPar.FineDetail);
				levels = SbContactRefineMesh.LevelsOf(cPar.FineDetail);
				sbRefine = sbContactProxy.RefineFor(edgeM, levels);
				if (sbRefine != null)
				{
					levels = sbContactProxy.FineLevelsBuilt;
				}
			}
		}
		else if (SbContactRefineMesh.Enabled)
		{
			sbRefine = SbContactRefineMesh.RefineOf(sbSkinRegion, out edgeM, out levels);
		}
		bool flag = SbContactRefineMesh.SolveAllOf(cPar.FineDetail);
		if (cSoft == null || cSoftRegion != sbSkinRegion || cSoftSkin != contactSkin || cSoftRf != sbRefine || cSoftAll != flag || cSoftProxy != sbContactProxy)
		{
			SoftClear();
			cSoftRegion = sbSkinRegion;
			cSoftSkin = contactSkin;
			cFineRep = null;
			cFineBack = null;
			cSoftActive = false;
			cSoftRf = sbRefine;
			cSoftAll = flag;
			cSoftRfEdge = edgeM;
			cSoftRfLevels = levels;
			cSoftProxy = sbContactProxy;
			if (cRec != null)
			{
				try
				{
					cRec.Close();
				}
				catch
				{
				}
				cRec = null;
			}
			if (cRecD != null)
			{
				try
				{
					cRecD.Close();
				}
				catch
				{
				}
				cRecD = null;
			}
			SoftCacheDir();
			cSoftSign = WindingSign(cSolidS, cSolidN, cSolidHave, sbContactSkin.Tri);
			cSoftReadyLogged = false;
			if (sbContactProxy != null)
			{
				SbMain.LogDetail("[SoftBody] contact " + ((sbSkinRegion == cRegionA) ? "L" : "R") + ": " + sbContactProxy.Note + ((sbRefine != null) ? (", its refinement " + sbRefine.N0 + " -> " + sbRefine.N + " (the skin off it " + sbContactProxy.FineMaxOffMm.ToString("F2") + " mm max)") : ""));
			}
			cSoft = SbContactSoft.Begin(sbContactSkin.Pos, num12, sbContactSkin.Tri, sbContactSkin.Border, sbContactSkin.BindPerMeter, cSoftSign, cSoftRf, !flag);
		}
		if (!cSoft.Ready)
		{
			if (cSoft.Failed && !cSoftReadyLogged)
			{
				cSoftReadyLogged = true;
				SbMain.Log.LogInfo("[SoftBody] contact " + ((sbSkinRegion == cRegionA) ? "L" : "R") + ": " + cSoft.Note + " (skin " + num12 + " points)");
			}
			return;
		}
		if (!cSoftReadyLogged)
		{
			cSoftReadyLogged = true;
			SbMain.LogDetail("[SoftBody] contact " + ((sbSkinRegion == cRegionA) ? "L" : "R") + ": " + cSoft.Note);
		}
		if (cSoftD.Length != num12)
		{
			cSoftD = new SbV3[num12];
		}
		int refinedCount = cSoft.RefinedCount;
		if (cSoftPush.Length != refinedCount)
		{
			cSoftPush = new SbV3[refinedCount];
			cSoftOn = new bool[refinedCount];
		}
		if (SoftRecordDir != null || cRec != null)
		{
			SoftRecordFrame(sbContactSkin, num12, units, dt, after: false, on: false);
		}
		cSoft.Cp = cPar;
		cSoft.Objects = (cObjOn ? cObjSurface : null);
		bool flag2 = cSoft.Step(cSolidS, cSolidN, cSolidHave, cSurfaceOn ? cSurface : null, units, dt, cSoftD, cSoftPush, cSoftOn, ContactHandsGone ? null : cCol, cColCount, cColKey);
		if (cRec != null)
		{
			SoftRecordFrame(sbContactSkin, num12, units, dt, after: true, flag2);
		}
		cSoftActive = flag2 && cSoft.PullActive;
		if (flag2)
		{
			float num13 = 1E-05f * units;
			sbContactProxy?.Show(array3, cSoftD, cSoftPush, cSoftOn, cSoftRf != null);
			for (int l = 0; l < vertIdx.Length; l++)
			{
				int num14 = vertIdx[l];
				int num15 = ((num14 >= 0 && num14 < vertexRow.Length) ? vertexRow[num14] : (-1));
				if (num15 < 0 || l >= sbSkinRegion.ContactWeldOf.Length)
				{
					continue;
				}
				int num16 = sbSkinRegion.ContactWeldOf[l];
				if (num16 < 0 || num16 >= count)
				{
					continue;
				}
				SbV3 p;
				if (sbContactProxy != null)
				{
					p = sbContactProxy.ShownD[num16];
				}
				else
				{
					p = cSoftD[num16];
					if ((cSoftRf == null || !SbContactRefineMesh.Enabled) && num16 < cSoftOn.Length && cSoftOn[num16])
					{
						p += cSoftPush[num16];
					}
				}
				if (!(p.Sqr < num13 * num13))
				{
					cResidual[num15] = U(p);
					cTouched[cTouchedCount++] = num15;
				}
			}
		}
		bool flag3 = false;
		if (sbContactProxy == null && flag2 && cSoftRf != null && SbContactRefineMesh.Enabled)
		{
			for (int m = 0; m < cSoftOn.Length; m++)
			{
				if (flag3)
				{
					break;
				}
				flag3 = cSoftOn[m];
			}
			if (flag3)
			{
				PublishSoftFine(sbSkinRegion);
			}
		}
		if (!flag3)
		{
			SoftClear();
		}
		cResidualOn = cTouchedCount > 0;
		ContactImprintMaxMm = cSoft.MaxDispMm;
		ContactSolveMs = (float)((double)(Stopwatch.GetTimestamp() - timestamp) * 1000.0 / (double)Stopwatch.Frequency);
	}

	private void PublishSoftFine(SbSkinRegion region)
	{
		SbRefine sbRefine = cSoftRf;
		int n = sbRefine.N0;
		int n2 = sbRefine.N;
		int[] vertIdx = region.VertIdx;
		Matrix4x4[] askinInvCache = region.AskinInvCache;
		int[] contactWeldOf = region.ContactWeldOf;
		if (askinInvCache == null || vertIdx == null || contactWeldOf == null || askinInvCache.Length < vertIdx.Length)
		{
			return;
		}
		if (cFineRep == null || cFineRep.Length != n2)
		{
			cFineRep = new int[n2];
			for (int i = 0; i < n2; i++)
			{
				cFineRep[i] = -1;
			}
			for (int j = 0; j < vertIdx.Length && j < contactWeldOf.Length; j++)
			{
				int num = contactWeldOf[j];
				if (num >= 0 && num < n && cFineRep[num] < 0)
				{
					cFineRep[num] = j;
				}
			}
			for (int k = n; k < n2; k++)
			{
				int num2 = sbRefine.ParA[k - n];
				int num3 = sbRefine.ParB[k - n];
				cFineRep[k] = ((cFineRep[num2] >= 0) ? cFineRep[num2] : cFineRep[num3]);
			}
		}
		SbContactFineShown sbContactFineShown = cFineBack;
		if (sbContactFineShown == null || sbContactFineShown.OrigBind.Length != vertIdx.Length || sbContactFineShown.NewBind.Length != n2 - n)
		{
			sbContactFineShown = new SbContactFineShown(vertIdx.Length, n, n2);
		}
		float num4 = 1E-06f * Frame.Units;
		float num5 = num4 * num4;
		bool any = false;
		for (int l = 0; l < vertIdx.Length; l++)
		{
			int num6 = ((l < contactWeldOf.Length) ? contactWeldOf[l] : (-1));
			SbV3 d = ((num6 >= 0 && num6 < n) ? cSoftPush[num6] : default(SbV3));
			if (d.Sqr <= num5)
			{
				sbContactFineShown.OrigOn[l] = false;
				sbContactFineShown.OrigBind[l] = Vector3.zero;
			}
			else
			{
				sbContactFineShown.OrigOn[l] = true;
				sbContactFineShown.OrigBind[l] = Inv3(ref askinInvCache[l], d);
				any = true;
			}
		}
		for (int m = n; m < n2; m++)
		{
			SbV3 d2 = cSoftPush[m];
			int num7 = cFineRep[m];
			if (d2.Sqr <= num5 || num7 < 0)
			{
				sbContactFineShown.NewBind[m - n] = Vector3.zero;
				continue;
			}
			sbContactFineShown.NewBind[m - n] = Inv3(ref askinInvCache[num7], d2);
			any = true;
		}
		sbContactFineShown.Any = any;
		sbContactFineShown.N0 = n;
		sbContactFineShown.N = n2;
		SbContactFineShown fineShown = region.FineShown;
		region.FineShown = sbContactFineShown;
		cFineBack = fineShown;
	}

	private void ContactSolidStep(float dt)
	{
		int num = vertexIds.Length;
		float units = Frame.Units;
		if (cResidual.Length < num)
		{
			cResidual = new Vector3[num];
			cTouched = new int[num];
		}
		if (cRegionOf == null || cRegionOf.Length != num)
		{
			BuildContactRows(num);
		}
		SbSkinRegion sbSkinRegion = ((shell != null) ? shell.Region : null);
		int num2 = ((sbSkinRegion == null || sbSkinRegion != cRegionA) ? ((sbSkinRegion != null && sbSkinRegion == cRegionB) ? 1 : (-1)) : 0);
		if (num2 < 0)
		{
			return;
		}
		SbContactSkin contactSkin = sbSkinRegion.ContactSkin;
		if (contactSkin == null || contactSkin.Pos == null || contactSkin.Tri == null || sbSkinRegion.ContactWeldOf == null)
		{
			return;
		}
		if (cSolidRegion != sbSkinRegion || cSolidSkin != contactSkin)
		{
			cSolidRegion = sbSkinRegion;
			cSolidSkin = contactSkin;
			cSolid = SbContactSolid.Build(contactSkin.Pos, contactSkin.Count, contactSkin.Tri, contactSkin.Border, contactSkin.Give, contactSkin.BindPerMeter, out var note);
			if (cSolid != null)
			{
				cSolid.DumpName = "solid_in_" + num2;
			}
			SbSkinRegion sbSkinRegion2 = ((num2 == 0) ? cRegionB : cRegionA);
			if (cSolid != null && sbSkinRegion2 != null && sbSkinRegion2.VertIdx != null && sbSkinRegion.VertIdx != null)
			{
				HashSet<int> hashSet = new HashSet<int>(sbSkinRegion2.VertIdx);
				bool[] array = new bool[contactSkin.Count];
				for (int i = 0; i < sbSkinRegion.VertIdx.Length && i < sbSkinRegion.ContactWeldOf.Length; i++)
				{
					int num3 = sbSkinRegion.ContactWeldOf[i];
					if (num3 >= 0 && num3 < array.Length && hashSet.Contains(sbSkinRegion.VertIdx[i]))
					{
						array[num3] = true;
					}
				}
				cSolid.NoLift = array;
			}
			if (cSolid != null)
			{
				cSolid.SetNipple(SbContactSolid.FindTip(contactSkin.Pos, contactSkin.Count, contactSkin.Tri, contactSkin.Border, contactSkin.BindPerMeter), contactSkin.Pos);
			}
			cCubeTet = null;
			cFine = null;
			cFlesh = null;
			cFineTried = false;
			cFineRep = null;
			sbSkinRegion.FineShown = null;
			CoreContactReset();
			int count = contactSkin.Count;
			cSolidS = new SbV3[count];
			cSolidN = new SbV3[count];
			cSolidD = new SbV3[count];
			cSolidHave = new bool[count];
		}
		if (cSolid == null)
		{
			return;
		}
		long timestamp = Stopwatch.GetTimestamp();
		SolidMaterial();
		int count2 = contactSkin.Count;
		Array.Clear(cSolidHave, 0, count2);
		Vector3[] pureSkinPosCache = sbSkinRegion.PureSkinPosCache;
		int[] vertIdx = sbSkinRegion.VertIdx;
		if (cOwnRow == null || cOwnRow.Length != num)
		{
			cOwnRow = new bool[num];
			foreach (int num4 in vertIdx)
			{
				int num5 = ((num4 >= 0 && num4 < vertexRow.Length) ? vertexRow[num4] : (-1));
				if (num5 >= 0)
				{
					cOwnRow[num5] = true;
				}
			}
		}
		for (int k = 0; k < vertIdx.Length; k++)
		{
			int num6 = vertIdx[k];
			int num7 = ((num6 >= 0 && num6 < vertexRow.Length) ? vertexRow[num6] : (-1));
			if (num7 < 0 || pureSkinPosCache == null || k >= pureSkinPosCache.Length || k >= sbSkinRegion.ContactWeldOf.Length)
			{
				continue;
			}
			int num8 = sbSkinRegion.ContactWeldOf[k];
			if (num8 >= 0 && num8 < count2 && !cSolidHave[num8])
			{
				float num9 = 0f;
				float num10 = 0f;
				float num11 = 0f;
				int l = vertexStarts[num7];
				for (int num12 = vertexStarts[num7 + 1]; l < num12; l++)
				{
					SbV3 sbV = render[vertexNodes[l]];
					float num13 = vertexWeights[l];
					num9 += sbV.x * num13;
					num10 += sbV.y * num13;
					num11 += sbV.z * num13;
				}
				cSolidS[num8] = V(pureSkinPosCache[k] + new Vector3(num9, num10, num11) * units);
				cSolidN[num8] = V(sbSkinRegion.ContactNormal(k));
				cSolidHave[num8] = true;
			}
		}
		cSolidActive = cSolid.Step(cSolidS, cSolidN, cSolidHave, cCol, cColKey, cColCount, dt, units, cSolidD);
		if (SbContactFine.On && cFine == null && !cFineTried)
		{
			cFineTried = true;
			cFine = SbContactFine.Build(cSolid, contactSkin.Pos, contactSkin.Count, contactSkin.Tri, contactSkin.Border, contactSkin.Give, contactSkin.BindPerMeter, out var note2);
		}
		if (cFine != null && SbContactFine.On && cSolidActive)
		{
			if (SbContactFlesh.On)
			{
				if (cFlesh == null)
				{
					cFlesh = new SbContactFlesh(cFine.Refine);
				}
				cFlesh.Run(cFine, cSolid, cSolidS, cSolidN, cSolidHave, cSolidD, cCol, cColCount, units);
				ContactFineMs = (float)cFlesh.LastMs;
			}
			else
			{
				cFine.Step(cSolid, cSolidS, cSolidN, cSolidHave, cCol, cColCount, dt, units);
				ContactFineMs = (float)cFine.LastMs;
			}
			PublishFine(sbSkinRegion);
		}
		else if (sbSkinRegion.FineShown != null)
		{
			sbSkinRegion.FineShown = null;
		}
		if (cSolidActive)
		{
			float num14 = 1E-05f * units;
			for (int m = 0; m < vertIdx.Length; m++)
			{
				int num15 = vertIdx[m];
				int num16 = ((num15 >= 0 && num15 < vertexRow.Length) ? vertexRow[num15] : (-1));
				if (num16 < 0 || m >= sbSkinRegion.ContactWeldOf.Length)
				{
					continue;
				}
				int num17 = sbSkinRegion.ContactWeldOf[m];
				if (num17 >= 0 && num17 < count2)
				{
					SbV3 p = cSolidD[num17];
					if (!(p.Sqr < num14 * num14))
					{
						cResidual[num16] = U(p);
						cTouched[cTouchedCount++] = num16;
					}
				}
			}
		}
		cResidualOn = cTouchedCount > 0;
		ContactImprintMaxMm = cSolid.MaxDispMm;
		ContactSolveMs = (float)((double)(Stopwatch.GetTimestamp() - timestamp) * 1000.0 / (double)Stopwatch.Frequency);
	}

	private void PublishFine(SbSkinRegion region)
	{
		SbContactFine sbContactFine = cFine;
		SbRefine refine = sbContactFine.Refine;
		int n = refine.N0;
		int n2 = refine.N;
		int[] vertIdx = region.VertIdx;
		Matrix4x4[] askinInvCache = region.AskinInvCache;
		int[] contactWeldOf = region.ContactWeldOf;
		if (askinInvCache == null || vertIdx == null || contactWeldOf == null || askinInvCache.Length < vertIdx.Length)
		{
			return;
		}
		if (cFineRep == null || cFineRep.Length != n2)
		{
			cFineDw = new SbV3[n2];
			cFineCarry = new SbV3[n2];
			cFineRep = new int[n2];
			for (int i = 0; i < n2; i++)
			{
				cFineRep[i] = -1;
			}
			for (int j = 0; j < vertIdx.Length && j < contactWeldOf.Length; j++)
			{
				int num = contactWeldOf[j];
				if (num >= 0 && num < n && cFineRep[num] < 0)
				{
					cFineRep[num] = j;
				}
			}
			for (int k = n; k < n2; k++)
			{
				int num2 = refine.ParA[k - n];
				int num3 = refine.ParB[k - n];
				cFineRep[k] = ((cFineRep[num2] >= 0) ? cFineRep[num2] : cFineRep[num3]);
			}
		}
		SbContactFineShown sbContactFineShown = cFineBack;
		if (sbContactFineShown == null || sbContactFineShown.OrigBind.Length != vertIdx.Length || sbContactFineShown.NewBind.Length != n2 - n)
		{
			sbContactFineShown = new SbContactFineShown(vertIdx.Length, n, n2);
		}
		bool[] active = sbContactFine.Active;
		SbV3[] disp = sbContactFine.Disp;
		float num4 = 1E-06f * Frame.Units;
		float num5 = num4 * num4;
		bool any = false;
		for (int l = 0; l < n; l++)
		{
			cFineCarry[l] = ((l < cSolidHave.Length && cSolidHave[l]) ? cSolidD[l] : default(SbV3));
			cFineDw[l] = ((active != null && active[l]) ? (disp[l] - cFineCarry[l]) : default(SbV3));
		}
		bool flag = SbContactRefineMesh.SurfaceMid;
		SbContactFlesh sbContactFlesh = ((SbContactFlesh.On && cFlesh != null && cFlesh.CarryFrame == cFlesh.Frame) ? cFlesh : null);
		if (sbContactFlesh != null)
		{
			SbV3[] carry = sbContactFlesh.Carry;
			bool[] need = sbContactFlesh.Need;
			for (int m = n; m < n2; m++)
			{
				int num6 = refine.ParA[m - n];
				int num7 = refine.ParB[m - n];
				cFineCarry[m] = (need[m] ? carry[m] : ((cFineCarry[num6] + cFineCarry[num7]) * 0.5f));
				cFineDw[m] = ((active != null && active[m]) ? (disp[m] - cFineCarry[m]) : default(SbV3));
			}
			flag = false;
		}
		else if (flag)
		{
			if (cFineP == null || cFineP.Length != n2)
			{
				cFineP = new SbV3[n2];
				cFineN = new SbV3[n2];
				cFineNeed = new bool[n2];
			}
			for (int num8 = 0; num8 < n; num8++)
			{
				cFineP[num8] = cSolidS[num8] + cFineCarry[num8];
			}
			refine.SurfaceNormals(cFineP, cSolidN, cFineN);
			for (int num9 = n; num9 < n2; num9++)
			{
				cFineNeed[num9] = active != null && active[num9];
			}
			for (int num10 = n2 - 1; num10 >= n; num10--)
			{
				if (cFineNeed[num10])
				{
					int num11 = refine.ParA[num10 - n];
					int num12 = refine.ParB[num10 - n];
					if (num11 >= n)
					{
						cFineNeed[num11] = true;
					}
					if (num12 >= n)
					{
						cFineNeed[num12] = true;
					}
				}
			}
			refine.Positions(cFineP, cFineN, cFineNeed);
		}
		if (sbContactFlesh == null)
		{
			for (int num13 = n; num13 < n2; num13++)
			{
				int num14 = refine.ParA[num13 - n];
				int num15 = refine.ParB[num13 - n];
				cFineCarry[num13] = ((flag && cFineNeed[num13]) ? (cFineP[num13] - sbContactFine.BaseS[num13]) : ((cFineCarry[num14] + cFineCarry[num15]) * 0.5f));
				cFineDw[num13] = ((active != null && active[num13]) ? (disp[num13] - cFineCarry[num13]) : default(SbV3));
			}
		}
		for (int num16 = 0; num16 < vertIdx.Length; num16++)
		{
			int num17 = ((num16 < contactWeldOf.Length) ? contactWeldOf[num16] : (-1));
			SbV3 d = ((num17 >= 0 && num17 < n) ? cFineDw[num17] : default(SbV3));
			if (d.Sqr <= num5)
			{
				sbContactFineShown.OrigOn[num16] = false;
				sbContactFineShown.OrigBind[num16] = Vector3.zero;
			}
			else
			{
				sbContactFineShown.OrigOn[num16] = true;
				sbContactFineShown.OrigBind[num16] = Inv3(ref askinInvCache[num16], d);
				any = true;
			}
		}
		for (int num18 = n; num18 < n2; num18++)
		{
			SbV3 d2 = cFineDw[num18];
			int num19 = cFineRep[num18];
			if (d2.Sqr <= num5 || num19 < 0)
			{
				sbContactFineShown.NewBind[num18 - n] = Vector3.zero;
				continue;
			}
			sbContactFineShown.NewBind[num18 - n] = Inv3(ref askinInvCache[num19], d2);
			any = true;
		}
		sbContactFineShown.Any = any;
		sbContactFineShown.N0 = n;
		sbContactFineShown.N = n2;
		if (FineLog && ++cFineLogN % 60 == 0)
		{
			int num20 = 0;
			int num21 = 0;
			double num22 = 0.0;
			List<double> list = new List<double>();
			for (int num23 = 0; num23 < n2; num23++)
			{
				if (active != null && active[num23])
				{
					num21++;
				}
				double num24 = Math.Sqrt(cFineDw[num23].Sqr);
				if (num24 > (double)num4)
				{
					num20++;
					list.Add(num24);
					if (num24 > num22)
					{
						num22 = num24;
					}
				}
			}
			list.Sort();
			double num25 = ((list.Count > 0) ? list[list.Count / 2] : 0.0);
			float num26 = 1000f / Frame.Units;
			SbMain.Log.LogInfo("[SoftBody] contact fine " + ((region == cRegionA) ? "L" : "R") + ": active " + num21 + " / " + n2 + ", pushed " + num20 + ", max " + (num22 * (double)num26).ToString("F1") + " mm, median " + (num25 * (double)num26).ToString("F1") + " mm, " + ContactFineMs.ToString("F1") + " ms | stages (mean of solved calls) " + StagesText(sbContactFine));
		}
		SbContactFineShown fineShown = region.FineShown;
		region.FineShown = sbContactFineShown;
		cFineBack = fineShown;
	}

	private static string StagesText(SbContactFine f)
	{
		if (f.StageCalls == 0L)
		{
			return "-";
		}
		StringBuilder stringBuilder = new StringBuilder();
		for (int i = 0; i < f.StageSum.Length; i++)
		{
			stringBuilder.Append(i).Append('=').Append((f.StageSum[i] / (double)f.StageCalls).ToString("F2"))
				.Append(' ');
		}
		return stringBuilder.ToString();
	}

	private static Vector3 Inv3(ref Matrix4x4 m, SbV3 d)
	{
		return new Vector3(m.m00 * d.x + m.m01 * d.y + m.m02 * d.z, m.m10 * d.x + m.m11 * d.y + m.m12 * d.z, m.m20 * d.x + m.m21 * d.y + m.m22 * d.z);
	}

	private void SolidMaterial()
	{
		SbContactSolid sbContactSolid = cSolid;
		SbVolumeCore core = Core;
		sbContactSolid.Stiffness = Mathf.Clamp(Mathf.Pow(Mathf.Max(0.001f, Mu) / MaterialMu, MaterialPower), 0.35f, 3f);
		sbContactSolid.Return = 0.012f + 0.1f * Mathf.Sqrt(Mathf.Clamp01(Viscosity / 240f));
		if (core == null || core.Tets == null || core.Rest == null)
		{
			return;
		}
		int cubes = sbContactSolid.Cubes;
		if (cubes == 0 || !sbContactSolid.Fitted)
		{
			return;
		}
		if (cCubeTet == null || cCubeTet.Length != cubes)
		{
			if (cCubeTmp == null || cCubeTmp.Length != 3 * cubes)
			{
				cCubeTmp = new float[3 * cubes];
			}
			sbContactSolid.CubeCentres(cCubeTmp);
			float units = Frame.Units;
			SbVolumeCore.Tet[] tets = core.Tets;
			SbV3[] rest = core.Rest;
			cCubeTet = new int[cubes];
			for (int i = 0; i < cubes; i++)
			{
				float num = cCubeTmp[3 * i] / units;
				float num2 = cCubeTmp[3 * i + 1] / units;
				float num3 = cCubeTmp[3 * i + 2] / units;
				float num4 = float.MaxValue;
				int num5 = 0;
				for (int j = 0; j < tets.Length; j++)
				{
					SbVolumeCore.Tet tet = tets[j];
					float num6 = (rest[tet.A].x + rest[tet.B].x + rest[tet.C].x + rest[tet.D].x) * 0.25f - num;
					float num7 = (rest[tet.A].y + rest[tet.B].y + rest[tet.C].y + rest[tet.D].y) * 0.25f - num2;
					float num8 = (rest[tet.A].z + rest[tet.B].z + rest[tet.C].z + rest[tet.D].z) * 0.25f - num3;
					float num9 = num6 * num6 + num7 * num7 + num8 * num8;
					if (num9 < num4)
					{
						num4 = num9;
						num5 = j;
					}
				}
				cCubeTet[i] = num5;
			}
		}
		if (sbContactSolid.CubeMaterial == null || sbContactSolid.CubeMaterial.Length != cubes)
		{
			sbContactSolid.CubeMaterial = new float[cubes];
		}
		double num10 = 0.0;
		for (int k = 0; k < cubes; k++)
		{
			SbVolumeCore.Tet tet2 = core.Tets[cCubeTet[k]];
			float num11 = Mathf.Max(0.05f, tet2.Stiffness * tet2.ShearScale);
			sbContactSolid.CubeMaterial[k] = num11;
			num10 += (double)num11;
		}
		float num12 = (float)(num10 / (double)cubes);
		for (int l = 0; l < cubes; l++)
		{
			sbContactSolid.CubeMaterial[l] = Mathf.Clamp(sbContactSolid.CubeMaterial[l] / num12, 0.35f, 3f);
		}
	}

	private float SurfaceDepth(int w, SbV3 p, SbV3 n, float reach, float u)
	{
		if (!cSurface.Ray(p, n, reach, u, 0.01f * u, out var depth, out var fade, out var entry, out var normal, out var velocity, out var share) || fade <= 0f)
		{
			return 0f;
		}
		float num = SbUnits.Len(ContactSkinMm * 0.001f);
		depth += num;
		if (w < cPlStamp.Length)
		{
			cPlE[w] = entry - normal * num;
			cPlM[w] = normal;
			cPlV[w] = velocity;
			cPlS[w] = share;
			cPlF[w] = fade;
			cPlStamp[w] = cPlNow;
		}
		if (depth <= 0f)
		{
			return 0f;
		}
		float num2 = depth / u * share * fade;
		if (num2 * 1000f > ContactRawMm)
		{
			ContactRawMm = num2 * 1000f;
		}
		if (!ContactRawDepth)
		{
			return SbContactShape.Profile(depth / u * share, cImprint.RoundM, cImprint.CapM) * u * fade;
		}
		float num3 = depth / u * share;
		float roundM = cImprint.RoundM;
		return Math.Min((num3 < roundM) ? (num3 * num3 / (2f * roundM)) : (num3 - roundM * 0.5f), cImprint.CapM) * u * fade;
	}

	private void ContactPlanes(int n, float dt, float u)
	{
		SbContactPush sbContactPush = cPush;
		SbSkinRegion region = shell.Region;
		if (sbContactPush.PlaneHas.Length < n)
		{
			sbContactPush.PlaneHas = new bool[n];
			sbContactPush.PlaneE = new SbV3[n];
			sbContactPush.PlaneM = new SbV3[n];
			sbContactPush.PlaneV = new SbV3[n];
			sbContactPush.PlaneS = new float[n];
			sbContactPush.PlaneF = new float[n];
		}
		for (int i = 0; i < n; i++)
		{
			sbContactPush.PlaneHas[i] = false;
		}
		if (cWeldOf == null || region == null || region.Shell == null || region.ContactWeldOf == null)
		{
			return;
		}
		if (cSampleWeld == null || cSampleRegion != region || cSampleCount != n)
		{
			cSampleRegion = region;
			cSampleCount = n;
			cSampleWeld = new int[3 * n];
			SbShell sbShell = region.Shell;
			int num = ((region == cRegionB && cRegionA != null && cRegionA.ContactWeldStart != null) ? (cRegionA.ContactWeldStart.Length - 1) : 0);
			for (int j = 0; j < n; j++)
			{
				int num2 = ((j < sbShell.B0.Length) ? sbShell.B0[j] : (-1));
				int num3 = ((j < sbShell.B1.Length) ? sbShell.B1[j] : (-1));
				int num4 = ((j < sbShell.B2.Length) ? sbShell.B2[j] : (-1));
				cSampleWeld[3 * j] = ((num2 >= 0 && num2 < region.ContactWeldOf.Length) ? (num + region.ContactWeldOf[num2]) : (-1));
				cSampleWeld[3 * j + 1] = ((num3 >= 0 && num3 < region.ContactWeldOf.Length) ? (num + region.ContactWeldOf[num3]) : (-1));
				cSampleWeld[3 * j + 2] = ((num4 >= 0 && num4 < region.ContactWeldOf.Length) ? (num + region.ContactWeldOf[num4]) : (-1));
			}
		}
		int num5 = cPlNow - 1;
		float num6 = Mathf.Min(Mathf.Max(0f, dt), 0.1f);
		for (int k = 0; k < cPlStamp.Length; k++)
		{
			if (cPlStamp[k] == num5)
			{
			}
		}
		for (int l = 0; l < n; l++)
		{
			float num7 = float.MinValue;
			int num8 = -1;
			SbV3 sbV = cRest[l];
			for (int m = 0; m < 3; m++)
			{
				int num9 = cSampleWeld[3 * l + m];
				if (num9 >= 0 && num9 < cPlStamp.Length && cPlStamp[num9] == num5)
				{
					SbV3 sbV2 = cPlE[num9] + cPlV[num9] * num6;
					SbV3 sbV3 = cPlM[num9];
					float num10 = (sbV2.x - sbV.x) * sbV3.x + (sbV2.y - sbV.y) * sbV3.y + (sbV2.z - sbV.z) * sbV3.z;
					if (num10 > num7)
					{
						num7 = num10;
						num8 = num9;
					}
				}
			}
			if (num8 >= 0)
			{
				sbContactPush.PlaneHas[l] = true;
				sbContactPush.PlaneE[l] = cPlE[num8] + cPlV[num8] * num6;
				sbContactPush.PlaneM[l] = cPlM[num8];
				sbContactPush.PlaneV[l] = cPlV[num8];
				sbContactPush.PlaneS[l] = cPlS[num8];
				sbContactPush.PlaneF[l] = cPlF[num8];
			}
		}
	}

	private void BuildContactRows(int rows)
	{
		cRegionOf = new int[rows];
		cIndexOf = new int[rows];
		cWeldOf = new int[rows];
		Dictionary<int, int> dictionary = new Dictionary<int, int>();
		for (int i = 0; i < rows; i++)
		{
			dictionary[vertexIds[i]] = i;
			cRegionOf[i] = -1;
		}
		int num = 0;
		List<int> list = new List<int>();
		List<int> list2 = new List<int>();
		for (int j = 0; j < 2; j++)
		{
			SbSkinRegion sbSkinRegion = ((j == 0) ? cRegionA : cRegionB);
			if (sbSkinRegion == null || sbSkinRegion.VertIdx == null || sbSkinRegion.ContactWeldOf == null)
			{
				continue;
			}
			for (int k = 0; k < sbSkinRegion.VertIdx.Length; k++)
			{
				if (dictionary.TryGetValue(sbSkinRegion.VertIdx[k], out var value))
				{
					cRegionOf[value] = j;
					cIndexOf[value] = k;
					cWeldOf[value] = num + sbSkinRegion.ContactWeldOf[k];
				}
			}
			int[] contactWeldStart = sbSkinRegion.ContactWeldStart;
			int[] contactWeldNbr = sbSkinRegion.ContactWeldNbr;
			int num2 = contactWeldStart.Length - 1;
			for (int l = 0; l < num2; l++)
			{
				list.Add(list2.Count);
				for (int m = contactWeldStart[l]; m < contactWeldStart[l + 1]; m++)
				{
					list2.Add(num + contactWeldNbr[m]);
				}
			}
			num += num2;
		}
		list.Add(list2.Count);
		cWeldStart = list.ToArray();
		cWeldNbr = list2.ToArray();
		cWeldCount = num;
		SbContactSkin sbContactSkin = null;
		for (int n = 0; n < 2; n++)
		{
			SbSkinRegion sbSkinRegion2 = ((n == 0) ? cRegionA : cRegionB);
			if (sbSkinRegion2 != null && sbSkinRegion2.VertIdx != null && sbSkinRegion2.ContactWeldOf != null)
			{
				sbContactSkin = SbContactSkin.Join(sbContactSkin, sbSkinRegion2.ContactSkin);
			}
		}
		cSkin = ((sbContactSkin != null && sbContactSkin.Count == cWeldCount) ? sbContactSkin : null);
	}

	private static Vector3 SampleNormal(SbSkinRegion region, int i)
	{
		SbShell sbShell = region?.Shell;
		if (sbShell == null)
		{
			return Vector3.up;
		}
		int num = sbShell.B0[i];
		int num2 = sbShell.B1[i];
		int num3 = sbShell.B2[i];
		if (num < 0 || num2 < 0 || num3 < 0 || region.VertIdx == null || num >= region.VertIdx.Length || num2 >= region.VertIdx.Length || num3 >= region.VertIdx.Length)
		{
			return sbShell.NT[i];
		}
		Vector3 vector = region.ContactNormal(num) * sbShell.W0[i] + region.ContactNormal(num2) * sbShell.W1[i] + region.ContactNormal(num3) * sbShell.W2[i];
		float magnitude = vector.magnitude;
		if (!(magnitude > 1E-12f))
		{
			return sbShell.NT[i];
		}
		return vector / magnitude;
	}

	private void BuildDentNodes()
	{
		int num = vertexIds.Length;
		int[] array = new int[num * 8];
		float[] array2 = new float[num * 8];
		int[] array3 = new int[8];
		for (int i = 0; i < num; i++)
		{
			int num2 = vertexStarts[i];
			int num3 = vertexStarts[i + 1];
			int num4 = 0;
			float num5 = 0f;
			for (int j = num2; j < num3; j++)
			{
				num5 += vertexWeights[j];
				float num6 = Math.Abs(vertexWeights[j]);
				int num7;
				if (num4 < 8)
				{
					num7 = num4++;
				}
				else
				{
					if (!(num6 > Math.Abs(vertexWeights[array3[7]])))
					{
						continue;
					}
					num7 = 7;
				}
				while (num7 > 0 && Math.Abs(vertexWeights[array3[num7 - 1]]) < num6)
				{
					array3[num7] = array3[num7 - 1];
					num7--;
				}
				array3[num7] = j;
			}
			float num8 = 0f;
			for (int k = 0; k < num4; k++)
			{
				num8 += vertexWeights[array3[k]];
			}
			float num9 = ((Math.Abs(num8) > 1E-06f) ? (num5 / num8) : 1f);
			for (int l = 0; l < 8; l++)
			{
				int num10 = i * 8 + l;
				if (l < num4)
				{
					array[num10] = vertexNodes[array3[l]];
					array2[num10] = vertexWeights[array3[l]] * num9;
				}
			}
		}
		cDentNode = array;
		cDentW = array2;
	}

	private bool RowBlockNear(int r0, int r1, float extra, float surfaceReach)
	{
		Vector3 zero = Vector3.zero;
		int num = 0;
		for (int i = r0; i < r1; i++)
		{
			int num2 = cRegionOf[i];
			if (num2 >= 0)
			{
				Vector3[] pureSkinPosCache = ((num2 == 0) ? cRegionA : cRegionB).PureSkinPosCache;
				int num3 = cIndexOf[i];
				if (pureSkinPosCache != null && num3 < pureSkinPosCache.Length)
				{
					zero += pureSkinPosCache[num3];
					num++;
				}
			}
		}
		if (num == 0)
		{
			return false;
		}
		zero /= (float)num;
		float num4 = 0f;
		for (int j = r0; j < r1; j++)
		{
			int num5 = cRegionOf[j];
			if (num5 >= 0)
			{
				Vector3[] pureSkinPosCache2 = ((num5 == 0) ? cRegionA : cRegionB).PureSkinPosCache;
				int num6 = cIndexOf[j];
				if (pureSkinPosCache2 != null && num6 < pureSkinPosCache2.Length)
				{
					num4 = Mathf.Max(num4, (pureSkinPosCache2[num6] - zero).sqrMagnitude);
				}
			}
		}
		if (surfaceReach >= 0f)
		{
			return cSurface.Near(V(zero), Mathf.Sqrt(num4) + extra);
		}
		return cImprint.BeginBlock(V(zero), Mathf.Sqrt(num4) + extra);
	}

	private void ShapeFrame()
	{
		if (!shRan)
		{
			shLive = false;
			ShapeOver = 0f;
			shIdle = 0f;
		}
		shRan = false;
	}

	private void ShapeClear(int nodes)
	{
		shRan = true;
		if (!shLive)
		{
			ShapeOver = 0f;
			shIdle = 0f;
			Array.Clear(shDs, 0, 9);
			shCovSeed = true;
		}
		shLive = false;
		shCovOk = false;
		shState = false;
		Array.Clear(shD, 0, 9);
		ShapeNowMin = (ShapeNowMax = 1f);
		ShapeSat = 0f;
		ShapeDeepMm = 0f;
		ShapeArmShare = 0f;
		ShapeObjShare = 0f;
		ShapeRelease = 0f;
		if (shSigned.Length != nodes)
		{
			shSigned = new float[nodes];
			shCov = new float[nodes];
			shFree = new float[nodes];
		}
		else
		{
			Array.Clear(shSigned, 0, nodes);
		}
	}

	private void ShapeArm()
	{
		float num = 0f;
		for (int i = 0; i < cColCount && i < cColA.Length && i < cColArm.Length; i++)
		{
			if (cColArm[i] && cColA[i] > num)
			{
				num = cColA[i];
			}
		}
		ShapeArmShare = num;
	}

	private void ShapeRaw(int nodes, float dt)
	{
		if (!ShapeOn || shell == null || sampleStarts == null || Core == null)
		{
			return;
		}
		shHold = ((cPar != null) ? cPar.ShapeHold : 1f);
		if (!(shHold > 0f))
		{
			return;
		}
		shDt = Math.Max(0.0001f, dt);
		if (shFull.Length != nodes || shFullFor != shell.Count || shFullShell != shell)
		{
			shFull = new float[nodes];
			shFullFor = shell.Count;
			shFullShell = shell;
			for (int i = 0; i < shell.Count; i++)
			{
				float num = ((shell.PArea != null && i < shell.PArea.Length) ? shell.PArea[i] : 1f);
				int j = sampleStarts[i];
				for (int num2 = sampleStarts[i + 1]; j < num2; j++)
				{
					shFull[sampleIds[j]] += sampleWeights[j] * num;
				}
			}
			float num3 = 0f;
			for (int k = 0; k < nodes; k++)
			{
				if (shFull[k] > num3)
				{
					num3 = shFull[k];
				}
			}
			shFullMin = 0.15f * num3;
		}
		float num4 = 0f;
		for (int l = 0; l < nodes; l++)
		{
			float num5 = ((shFull[l] > shFullMin) ? (shSigned[l] / shFull[l]) : 0f);
			num5 = ((num5 < 0f) ? 0f : ((num5 > 1f) ? 1f : num5));
			shCov[l] = num5;
			if (num5 > num4)
			{
				num4 = num5;
			}
		}
		if (shCovS.Length != nodes)
		{
			shCovS = new float[nodes];
			shPrsPrev = new float[nodes];
			shCovSeed = true;
		}
		if (shCovSeed)
		{
			Array.Copy(shCov, shCovS, nodes);
			shCovSeed = false;
			shPrsSkip = true;
		}
		else
		{
			float num6 = ((ShapeCovEaseS > 0f) ? (1f - (float)Math.Exp((0f - Math.Max(0.0001f, dt)) / ShapeCovEaseS)) : 1f);
			for (int m = 0; m < nodes; m++)
			{
				shCovS[m] += num6 * (shCov[m] - shCovS[m]);
			}
		}
		shCovOk = true;
		shLive = true;
		ShapeDeepMm = ((cSoft != null) ? cSoft.FineMaxMm : 0f);
		int num7 = ((cSoft != null) ? cSoft.ObjectPoints : 0);
		int val = ((cSoft != null) ? cSoft.FineTouching : 0);
		ShapeObjShare = ((num7 > 0) ? ((float)num7 / (float)(num7 + Math.Max(0, val))) : 0f);
		float num8 = Smooth01((ShapeDeepMm - ShapeDeep0Mm) / Math.Max(0.001f, ShapeDeep1Mm - ShapeDeep0Mm)) * Smooth01((ShapeArmShare - ShapeArm0) / Math.Max(0.001f, ShapeArm1 - ShapeArm0));
		dt = Math.Max(0.0001f, dt);
		if (num8 > 0f)
		{
			shIdle = 0f;
			if (num8 > ShapeOver)
			{
				ShapeOver = ((ShapeOverUpS > 0f) ? (ShapeOver + (num8 - ShapeOver) * (1f - (float)Math.Exp((0f - dt) / ShapeOverUpS))) : num8);
			}
		}
		else if (ShapeOver > 0f)
		{
			shIdle += dt;
			if (shIdle > ShapeOverHoldS)
			{
				ShapeOver = ((ShapeOverDownS > 0f) ? (ShapeOver * (float)Math.Exp((0f - dt) / ShapeOverDownS)) : 0f);
				if (ShapeOver < 0.0001f)
				{
					ShapeOver = 0f;
				}
			}
		}
		ShapeState(Core);
	}

	private static float Smooth01(float x)
	{
		if (!(x <= 0f))
		{
			if (!(x >= 1f))
			{
				return x * x * (3f - 2f * x);
			}
			return 1f;
		}
		return 0f;
	}

	private float Pressed(int q)
	{
		if (!shCovOk || q >= shCovS.Length)
		{
			return 0f;
		}
		return Smooth01((shCovS[q] - ShapeCov0) / Math.Max(0.001f, ShapeCov1 - ShapeCov0));
	}

	private void ShapeState(SbVolumeCore core)
	{
		shState = false;
		float num = ((Motion != null) ? Motion.AppliedAmount : 1f);
		if (!(num > 0.001f))
		{
			num = 0.001f;
		}
		shShown = num;
		SbV3[] x = core.X;
		SbV3[] rest = core.Rest;
		int num2 = Math.Min(x.Length, shFree.Length);
		double num3 = 0.0;
		double num4 = 0.0;
		double num5 = 0.0;
		double num6 = 0.0;
		double num7 = 0.0;
		double num8 = 0.0;
		double num9 = 0.0;
		double num10 = 0.0;
		double num11 = 0.0;
		double num12 = 0.0;
		double num13 = 0.0;
		int num14 = 0;
		for (int i = 0; i < num2; i++)
		{
			float num15 = (core.Pinned[i] ? 0f : core.MotionWeight[i]);
			float num16 = Pressed(i);
			float num17 = ((num15 > 0f) ? (num15 * (1f - num16)) : 0f);
			shFree[i] = num17;
			if (i < shPrsPrev.Length)
			{
				if (!shPrsSkip && Math.Abs(num16 - shPrsPrev[i]) > 0.25f)
				{
					num14++;
				}
				shPrsPrev[i] = num16;
			}
			if (num15 > 0f)
			{
				num10 += (double)num15;
				num11 += (double)(num15 * rest[i].x);
				num12 += (double)(num15 * rest[i].y);
				num13 += (double)(num15 * rest[i].z);
			}
			if (num17 > 0f)
			{
				num3 += (double)num17;
				num4 += (double)(num17 * rest[i].x);
				num5 += (double)(num17 * rest[i].y);
				num6 += (double)(num17 * rest[i].z);
				num7 += (double)(num17 * (x[i].x - rest[i].x));
				num8 += (double)(num17 * (x[i].y - rest[i].y));
				num9 += (double)(num17 * (x[i].z - rest[i].z));
			}
		}
		shPrsSkip = false;
		if (!(num3 > 0.0) || !(num10 > 0.0))
		{
			return;
		}
		num4 /= num3;
		num5 /= num3;
		num6 /= num3;
		num7 /= num3;
		num8 /= num3;
		num9 /= num3;
		num11 /= num10;
		num12 /= num10;
		num13 /= num10;
		double[] array = shM;
		double[] array2 = shB;
		Array.Clear(array, 0, 9);
		Array.Clear(array2, 0, 9);
		double num18 = Math.Max(0f, ShapeRidge);
		for (int j = 0; j < num2; j++)
		{
			float num19 = (core.Pinned[j] ? 0f : core.MotionWeight[j]);
			if (num19 > 0f)
			{
				double num20 = (double)rest[j].x - num11;
				double num21 = (double)rest[j].y - num12;
				double num22 = (double)rest[j].z - num13;
				double num23 = num18 * (double)num19;
				array[0] += num23 * num20 * num20;
				array[1] += num23 * num20 * num21;
				array[2] += num23 * num20 * num22;
				array[4] += num23 * num21 * num21;
				array[5] += num23 * num21 * num22;
				array[8] += num23 * num22 * num22;
				float num24 = shFree[j];
				if (num24 > 0f)
				{
					double num25 = (double)rest[j].x - num4;
					double num26 = (double)rest[j].y - num5;
					double num27 = (double)rest[j].z - num6;
					double num28 = (double)(x[j].x - rest[j].x) - num7;
					double num29 = (double)(x[j].y - rest[j].y) - num8;
					double num30 = (double)(x[j].z - rest[j].z) - num9;
					array[0] += (double)num24 * num25 * num25;
					array[1] += (double)num24 * num25 * num26;
					array[2] += (double)num24 * num25 * num27;
					array[4] += (double)num24 * num26 * num26;
					array[5] += (double)num24 * num26 * num27;
					array[8] += (double)num24 * num27 * num27;
					array2[0] += (double)num24 * num28 * num25;
					array2[1] += (double)num24 * num28 * num26;
					array2[2] += (double)num24 * num28 * num27;
					array2[3] += (double)num24 * num29 * num25;
					array2[4] += (double)num24 * num29 * num26;
					array2[5] += (double)num24 * num29 * num27;
					array2[6] += (double)num24 * num30 * num25;
					array2[7] += (double)num24 * num30 * num26;
					array2[8] += (double)num24 * num30 * num27;
				}
			}
		}
		array[3] = array[1];
		array[6] = array[2];
		array[7] = array[5];
		double num31 = array[0] * (array[4] * array[8] - array[5] * array[7]) - array[1] * (array[3] * array[8] - array[5] * array[6]) + array[2] * (array[3] * array[7] - array[4] * array[6]);
		if (!(Math.Abs(num31) > 1E-30))
		{
			return;
		}
		double[] array3 = shT;
		double num32 = 1.0 / num31;
		array3[0] = (array[4] * array[8] - array[5] * array[7]) * num32;
		array3[1] = (array[2] * array[7] - array[1] * array[8]) * num32;
		array3[2] = (array[1] * array[5] - array[2] * array[4]) * num32;
		array3[3] = (array[5] * array[6] - array[3] * array[8]) * num32;
		array3[4] = (array[0] * array[8] - array[2] * array[6]) * num32;
		array3[5] = (array[2] * array[3] - array[0] * array[5]) * num32;
		array3[6] = (array[3] * array[7] - array[4] * array[6]) * num32;
		array3[7] = (array[1] * array[6] - array[0] * array[7]) * num32;
		array3[8] = (array[0] * array[4] - array[1] * array[3]) * num32;
		for (int k = 0; k < 3; k++)
		{
			for (int l = 0; l < 3; l++)
			{
				double num33 = 0.0;
				for (int m = 0; m < 3; m++)
				{
					num33 += array2[3 * k + m] * array3[3 * m + l];
				}
				shF[3 * k + l] = (double)((k == l) ? 1 : 0) + (double)num * num33;
			}
		}
		ShapeStateStrain = (float)StrainOf(shF);
		shState = true;
	}

	private double StrainOf(double[] Fm)
	{
		double num = Fm[0] * (Fm[4] * Fm[8] - Fm[5] * Fm[7]) - Fm[1] * (Fm[3] * Fm[8] - Fm[5] * Fm[6]) + Fm[2] * (Fm[3] * Fm[7] - Fm[4] * Fm[6]);
		if (!(num > 0.05))
		{
			return 0.0;
		}
		double[] array = shPS;
		for (int i = 0; i < 3; i++)
		{
			for (int j = 0; j < 3; j++)
			{
				double num2 = 0.0;
				for (int k = 0; k < 3; k++)
				{
					num2 += Fm[3 * k + i] * Fm[3 * k + j];
				}
				array[3 * i + j] = num2;
			}
		}
		Jacobi3(array, shPA, shPV, shPL);
		double num3 = Math.Log(num) / 3.0;
		double num4 = 0.0;
		for (int l = 0; l < 3; l++)
		{
			double num5 = 0.5 * Math.Log(Math.Max(shPL[l], 1E-12)) - num3;
			num4 += num5 * num5;
		}
		return Math.Sqrt(num4 * 2.0 / 3.0);
	}

	private static double ShapeBend(double e, double knee, double room)
	{
		if (e <= knee)
		{
			return e;
		}
		if (!(room > 0.0))
		{
			return knee;
		}
		return knee + room * Math.Tanh((e - knee) / room);
	}

	private void ShapeAsk(double[] sol, double cx, double cy, double cz)
	{
		if (!shState || !(shHold > 0f))
		{
			return;
		}
		double num = (double)Math.Max(0f, ShapeEnd) / Math.Max(0.001, shHold);
		double num2 = Math.Min(0.99, Math.Max(0f, ShapeKnee)) * num;
		double num3 = num - num2;
		double num4 = Math.Max(num3, ShapeFreeRoom);
		num3 += (double)Math.Min(1f, Math.Max(0f, ShapeOver)) * (num4 - num3);
		float num5 = (ShapeRelease = Smooth01((ShapeObjShare - ShapeObj0) / Math.Max(0.001f, ShapeObj1 - ShapeObj0)));
		double num6 = shShown / Math.Max(0.25f, (Motion != null) ? Motion.Amount : 1f);
		double[] array = shN;
		for (int i = 0; i < 3; i++)
		{
			for (int j = 0; j < 3; j++)
			{
				array[3 * i + j] = shF[3 * i + j] + num6 * sol[4 * i + 1 + j];
			}
		}
		double num7 = array[0] * (array[4] * array[8] - array[5] * array[7]) - array[1] * (array[3] * array[8] - array[5] * array[6]) + array[2] * (array[3] * array[7] - array[4] * array[6]);
		if (!(num7 > 0.05))
		{
			return;
		}
		for (int k = 0; k < 3; k++)
		{
			for (int l = 0; l < 3; l++)
			{
				double num8 = 0.0;
				for (int m = 0; m < 3; m++)
				{
					num8 += array[3 * m + k] * array[3 * m + l];
				}
				shS[3 * k + l] = num8;
			}
		}
		Jacobi3(shS, shA, shV, shL);
		double num9 = Math.Pow(num7, 1.0 / 3.0);
		double num10 = Math.Log(num9);
		double num11 = 0.0;
		double num12 = 9.0;
		double num13 = 0.0;
		for (int n = 0; n < 3; n++)
		{
			double num14 = Math.Sqrt(Math.Max(shL[n], 1E-12));
			double num15 = Math.Log(num14) - num10;
			double num16 = num14 / num9;
			shL[n] = num14;
			shW[n] = num15;
			num11 += num15 * num15;
			if (num16 < num12)
			{
				num12 = num16;
			}
			if (num16 > num13)
			{
				num13 = num16;
			}
		}
		double num17 = Math.Sqrt(num11 * 2.0 / 3.0);
		ShapeNowMin = (float)num12;
		ShapeNowMax = (float)num13;
		ShapeSat = ((num17 > num2) ? Smooth01((float)((num17 - num2) / Math.Max(1E-09, num3))) : 0f);
		if (!(num17 > num2))
		{
			return;
		}
		double num18 = ShapeBend(num17, num2, num3) / num17;
		for (int num19 = 0; num19 < 3; num19++)
		{
			shW[num19] = num9 * Math.Exp(num18 * shW[num19]);
		}
		double[] array2 = shV;
		double[] array3 = shA;
		double[] array4 = shR;
		for (int num20 = 0; num20 < 3; num20++)
		{
			for (int num21 = 0; num21 < 3; num21++)
			{
				double num22 = 0.0;
				for (int num23 = 0; num23 < 3; num23++)
				{
					num22 += array2[3 * num20 + num23] * array2[3 * num21 + num23] / shL[num23];
				}
				array3[3 * num20 + num21] = num22;
			}
		}
		for (int num24 = 0; num24 < 3; num24++)
		{
			for (int num25 = 0; num25 < 3; num25++)
			{
				double num26 = 0.0;
				for (int num27 = 0; num27 < 3; num27++)
				{
					num26 += array[3 * num24 + num27] * array3[3 * num27 + num25];
				}
				array4[3 * num24 + num25] = num26;
			}
		}
		for (int num28 = 0; num28 < 3; num28++)
		{
			for (int num29 = 0; num29 < 3; num29++)
			{
				double num30 = 0.0;
				for (int num31 = 0; num31 < 3; num31++)
				{
					num30 += array2[3 * num28 + num31] * shW[num31] * array2[3 * num29 + num31];
				}
				array3[3 * num28 + num29] = num30;
			}
		}
		for (int num32 = 0; num32 < 3; num32++)
		{
			for (int num33 = 0; num33 < 3; num33++)
			{
				double num34 = 0.0;
				for (int num35 = 0; num35 < 3; num35++)
				{
					num34 += array4[3 * num32 + num35] * array3[3 * num35 + num33];
				}
				shD[3 * num32 + num33] = (double)(1f - num5) * (num34 - array[3 * num32 + num33]) / num6;
			}
		}
		shAx = cx;
		shAy = cy;
		shAz = cz;
	}

	private void ShapeGiveBack(SbVolumeCore core, float toMotion, float k2)
	{
		double num = ((ShapeEaseS > 0f) ? (1.0 - Math.Exp((0f - shDt) / ShapeEaseS)) : 1.0);
		double num2 = 0.0;
		double[] array = shDs;
		for (int i = 0; i < 9; i++)
		{
			array[i] += num * (shD[i] - array[i]);
			num2 = Math.Max(num2, Math.Abs(array[i]));
		}
		if (!(num2 > 1E-07))
		{
			Array.Clear(array, 0, 9);
			return;
		}
		SbV3[] rest = core.Rest;
		int num3 = Math.Min(rest.Length, cCoupleT.Length);
		double num4 = (double)ShapeGiveMm * 0.001;
		for (int j = 0; j < num3; j++)
		{
			if (!(cCoupleW[j] > 0f))
			{
				continue;
			}
			double num5 = (1f - Pressed(j)) * (core.Pinned[j] ? 0f : core.MotionWeight[j]);
			if (num5 > 0.0)
			{
				double num6 = (double)rest[j].x - shAx;
				double num7 = (double)rest[j].y - shAy;
				double num8 = (double)rest[j].z - shAz;
				double num9 = array[0] * num6 + array[1] * num7 + array[2] * num8;
				double num10 = array[3] * num6 + array[4] * num7 + array[5] * num8;
				double num11 = array[6] * num6 + array[7] * num7 + array[8] * num8;
				double num12 = Math.Sqrt(num9 * num9 + num10 * num10 + num11 * num11);
				if (num12 > num4)
				{
					num5 *= num4 / num12;
				}
				SbV3 sbV = new SbV3((float)(num9 * num5), (float)(num10 * num5), (float)(num11 * num5));
				cCoupleT[j] += sbV * toMotion;
				cCoupleAcc[j] += sbV * k2;
			}
		}
	}

	private void CoreContactReset()
	{
		ccWarm = 0;
	}

	private void CoreContactBegin(float dt)
	{
		ccDt = Mathf.Max(0.0001f, dt);
		SbVolumeCore core = Core;
		ccCount = 0;
		ContactCoreMm = 0f;
		core.Contacts = null;
		int num = ((shell != null) ? shell.Count : 0);
		float units = Frame.Units;
		float appliedAmount = Motion.AppliedAmount;
		if (num == 0 || sampleStarts == null || cColCount == 0 || appliedAmount < 0.05f)
		{
			return;
		}
		SbSkinRegion region = shell.Region;
		SbShell sbShell = region?.Shell;
		if (ccT.Length != num)
		{
			ccT = new SbV3[num];
			ccN = new SbV3[num];
			ccList = new int[num];
			ccNeedA = new float[num];
			ccNeedB = new float[num];
			ccNeedC = new int[num];
			ccP0 = new float[3 * num];
			ccStartP = new float[3 * num];
			ccPushed = new bool[num];
			ccVh = new float[num];
		}
		float num2 = 0f;
		float num3 = 0f;
		float num4 = 0f;
		for (int i = 0; i < num; i++)
		{
			ccT[i] = V(shell.T[i]);
			ccN[i] = V(SampleNormal(region, i));
			Vector3 vector = shell.T[i] + SampleQ(i, core.Q) * (units * appliedAmount);
			ccP0[3 * i] = vector.x;
			ccP0[3 * i + 1] = vector.y;
			ccP0[3 * i + 2] = vector.z;
			num2 += vector.x;
			num3 += vector.y;
			num4 += vector.z;
		}
		num2 /= (float)num;
		num3 /= (float)num;
		num4 /= (float)num;
		int num5 = cColCount;
		if (ccCol.Length < 14 * num5)
		{
			ccCol = new float[14 * num5];
			ccColA = new float[14 * num5];
			ccColMove = new float[3 * num5];
		}
		Array.Copy(cCol, ccCol, 14 * num5);
		if (ccWarm < SbContactSolid.WarmFrames)
		{
			float num6 = SbContactSolid.WarmM * units * (1f - (float)ccWarm / (float)SbContactSolid.WarmFrames);
			for (int j = 0; j < num5; j++)
			{
				int num7 = 14 * j;
				int num8 = ((ccCol[num7] == 0f) ? 2 : 4);
				float num9 = 0f;
				float num10 = 0f;
				float num11 = 0f;
				for (int k = 0; k < num8; k++)
				{
					num9 += ccCol[num7 + 1 + 3 * k];
					num10 += ccCol[num7 + 2 + 3 * k];
					num11 += ccCol[num7 + 3 + 3 * k];
				}
				num9 = num9 / (float)num8 - num2;
				num10 = num10 / (float)num8 - num3;
				num11 = num11 / (float)num8 - num4;
				float num12 = Mathf.Sqrt(num9 * num9 + num10 * num10 + num11 * num11);
				if (!(num12 < 1E-09f))
				{
					float num13 = num6 / num12;
					for (int l = 0; l < 4; l++)
					{
						ccCol[num7 + 1 + 3 * l] += num9 * num13;
						ccCol[num7 + 2 + 3 * l] += num10 * num13;
						ccCol[num7 + 3 + 3 * l] += num11 * num13;
					}
				}
			}
			ccWarm++;
		}
		for (int m = 0; m < num5; m++)
		{
			int num14 = -1;
			for (int n = 0; n < ccPrevCount; n++)
			{
				if (ccPrevKey[n] == cColKey[m])
				{
					num14 = n;
					break;
				}
			}
			Array.Copy((num14 >= 0) ? ccPrevCol : ccCol, 14 * ((num14 >= 0) ? num14 : m), ccColA, 14 * m, 14);
			int num15 = 14 * m;
			int num16 = ((ccCol[num15] == 0f) ? 2 : 4);
			float num17 = 0f;
			float num18 = 0f;
			float num19 = 0f;
			for (int num20 = 0; num20 < num16; num20++)
			{
				num17 += ccCol[num15 + 1 + 3 * num20] - ccColA[num15 + 1 + 3 * num20];
				num18 += ccCol[num15 + 2 + 3 * num20] - ccColA[num15 + 2 + 3 * num20];
				num19 += ccCol[num15 + 3 + 3 * num20] - ccColA[num15 + 3 + 3 * num20];
			}
			ccColMove[3 * m] = num17 / (float)num16;
			ccColMove[3 * m + 1] = num18 / (float)num16;
			ccColMove[3 * m + 2] = num19 / (float)num16;
		}
		if (ccPrevCol.Length < 14 * num5)
		{
			ccPrevCol = new float[14 * num5];
		}
		if (ccPrevKey.Length < num5)
		{
			ccPrevKey = new int[num5];
		}
		Array.Copy(ccCol, ccPrevCol, 14 * num5);
		Array.Copy(cColKey, ccPrevKey, num5);
		ccPrevCount = num5;
		float num21 = SbContactSolid.ToutM * units;
		float num22 = SbUnits.Len(ContactSkinMm * 0.001f);
		float num23 = CoreLocalM * units;
		if (ccBox.Length < 6 * num5)
		{
			ccBox = new float[6 * num5];
		}
		for (int num24 = 0; num24 < num5; num24++)
		{
			int num25 = 14 * num24;
			int num26 = ((ccCol[num25] == 0f) ? 2 : 4);
			float num27 = ccCol[num25 + 13] + num22;
			float num28 = float.MaxValue;
			float num29 = float.MaxValue;
			float num30 = float.MaxValue;
			float num31 = float.MinValue;
			float num32 = float.MinValue;
			float num33 = float.MinValue;
			for (int num34 = 0; num34 < num26; num34++)
			{
				for (int num35 = 0; num35 < 2; num35++)
				{
					float[] obj = ((num35 == 0) ? ccCol : ccColA);
					float num36 = obj[num25 + 1 + 3 * num34];
					float num37 = obj[num25 + 2 + 3 * num34];
					float num38 = obj[num25 + 3 + 3 * num34];
					if (num36 < num28)
					{
						num28 = num36;
					}
					if (num36 > num31)
					{
						num31 = num36;
					}
					if (num37 < num29)
					{
						num29 = num37;
					}
					if (num37 > num32)
					{
						num32 = num37;
					}
					if (num38 < num30)
					{
						num30 = num38;
					}
					if (num38 > num33)
					{
						num33 = num38;
					}
				}
			}
			ccBox[6 * num24] = num28 - num27;
			ccBox[6 * num24 + 1] = num29 - num27;
			ccBox[6 * num24 + 2] = num30 - num27;
			ccBox[6 * num24 + 3] = num31 + num27;
			ccBox[6 * num24 + 4] = num32 + num27;
			ccBox[6 * num24 + 5] = num33 + num27;
		}
		for (int num39 = 0; num39 < num; num39++)
		{
			float num40 = CoreDepthM;
			if (cSolid != null && sbShell != null && region.ContactWeldOf != null)
			{
				float num41 = 0f;
				float num42 = 0f;
				for (int num43 = 0; num43 < 3; num43++)
				{
					int num44 = num43 switch
					{
						1 => (num39 < sbShell.B1.Length) ? sbShell.B1[num39] : (-1), 
						0 => (num39 < sbShell.B0.Length) ? sbShell.B0[num39] : (-1), 
						_ => (num39 < sbShell.B2.Length) ? sbShell.B2[num39] : (-1), 
					};
					float num45 = num43 switch
					{
						1 => sbShell.W1[num39], 
						0 => sbShell.W0[num39], 
						_ => sbShell.W2[num39], 
					};
					int num46 = ((num44 >= 0 && num44 < region.ContactWeldOf.Length) ? region.ContactWeldOf[num44] : (-1));
					if (num46 >= 0)
					{
						num41 += num45 * cSolid.ThickAt(num46);
						num42 += num45;
					}
				}
				if (num42 > 0f)
				{
					num40 = Mathf.Min(CoreDepthM, SbContactSolid.ThickK * num41 / num42);
				}
			}
			float num47 = num40 * units;
			float num48 = ccP0[3 * num39];
			float num49 = ccP0[3 * num39 + 1];
			float num50 = ccP0[3 * num39 + 2];
			SbV3 sbV = ccN[num39];
			float a = num48 + sbV.x * num21;
			float a2 = num49 + sbV.y * num21;
			float a3 = num50 + sbV.z * num21;
			float b = num48 - sbV.x * num47;
			float b2 = num49 - sbV.y * num47;
			float b3 = num50 - sbV.z * num47;
			float num51 = Mathf.Min(a, b);
			float num52 = Mathf.Min(a2, b2);
			float num53 = Mathf.Min(a3, b3);
			float num54 = Mathf.Max(a, b);
			float num55 = Mathf.Max(a2, b2);
			float num56 = Mathf.Max(a3, b3);
			float num57 = 0f;
			float num58 = 0f;
			int num59 = -1;
			for (int num60 = 0; num60 < num5; num60++)
			{
				int num61 = 6 * num60;
				if (!(num54 < ccBox[num61]) && !(num51 > ccBox[num61 + 3]) && !(num55 < ccBox[num61 + 1]) && !(num52 > ccBox[num61 + 4]) && !(num56 < ccBox[num61 + 2]) && !(num53 > ccBox[num61 + 5]))
				{
					float r = ccCol[14 * num60 + 13] + num22;
					float num62 = SbContactSolid.LineExit(ccCol, num60, num48, num49, num50, 0f - sbV.x, 0f - sbV.y, 0f - sbV.z, 0f - num21, num47, r);
					float num63 = SbContactSolid.LineExit(ccColA, num60, num48, num49, num50, 0f - sbV.x, 0f - sbV.y, 0f - sbV.z, 0f - num21, num47, r);
					if (num62 > num58)
					{
						num58 = num62;
						num59 = num60;
					}
					if (num63 > num57)
					{
						num57 = num63;
					}
				}
			}
			if (num58 <= num23 && num57 <= num23)
			{
				ccPushed[num39] = false;
				continue;
			}
			ccList[ccCount] = num39;
			ccNeedA[ccCount] = num57;
			ccNeedB[ccCount] = num58;
			ccNeedC[ccCount] = ((num59 >= 0) ? num59 : 0);
			ccVh[ccCount] = (num58 - num57) / ccDt;
			ccCount++;
		}
		if (ccCount != 0)
		{
			ccA = appliedAmount;
			ccU = units;
			ccDelta = num23;
			ccStepAt = 0;
			if (ccFn == null)
			{
				ccFn = CoreContacts;
			}
			if (ccStepFn == null)
			{
				ccStepFn = CoreStep;
			}
			core.Contacts = ccFn;
			core.ExternalForces = ccStepFn;
			core.ExternalAwake = true;
			if (core.ExternalAcceleration == null || core.ExternalAcceleration.Length != core.X.Length)
			{
				core.ExternalAcceleration = new SbV3[core.X.Length];
			}
			else
			{
				Array.Clear(core.ExternalAcceleration, 0, core.ExternalAcceleration.Length);
			}
		}
	}

	private void CoreStep(float h)
	{
		ccStepAt++;
		SbV3[] x = Core.X;
		SbV3[] rest = Core.Rest;
		float num = ccA * ccU;
		SbV3[] velocity = Core.Velocity;
		float[] invMass = Core.InvMass;
		for (int i = 0; i < ccCount; i++)
		{
			int num2 = ccList[i];
			if (!ccPushed[num2])
			{
				continue;
			}
			ccPushed[num2] = false;
			int num3 = sampleStarts[num2];
			int num4 = sampleStarts[num2 + 1];
			float num5 = 0f;
			float num6 = 0f;
			float num7 = 0f;
			float num8 = 0f;
			for (int j = num3; j < num4; j++)
			{
				int num9 = sampleIds[j];
				float num10 = sampleWeights[j];
				num5 += velocity[num9].x * num10;
				num6 += velocity[num9].y * num10;
				num7 += velocity[num9].z * num10;
				num8 += num10 * num10 * invMass[num9];
			}
			if (!(num8 > 1E-12f))
			{
				continue;
			}
			SbV3 sbV = ccN[num2];
			float num11 = (0f - (num5 * sbV.x + num6 * sbV.y + num7 * sbV.z)) * num - Mathf.Max(0f, ccVh[i]);
			if (!(num11 <= 0f))
			{
				float num12 = num11 / num / num8;
				for (int k = num3; k < num4; k++)
				{
					int num13 = sampleIds[k];
					float num14 = sampleWeights[k] * invMass[num13] * num12;
					velocity[num13].x += sbV.x * num14;
					velocity[num13].y += sbV.y * num14;
					velocity[num13].z += sbV.z * num14;
				}
			}
		}
		if (CoreFriction <= 0f)
		{
			return;
		}
		for (int l = 0; l < ccCount; l++)
		{
			int num15 = ccList[l];
			float num16 = 0f;
			float num17 = 0f;
			float num18 = 0f;
			int m = sampleStarts[num15];
			for (int num19 = sampleStarts[num15 + 1]; m < num19; m++)
			{
				int num20 = sampleIds[m];
				float num21 = sampleWeights[m];
				num16 += (x[num20].x - rest[num20].x) * num21;
				num17 += (x[num20].y - rest[num20].y) * num21;
				num18 += (x[num20].z - rest[num20].z) * num21;
			}
			SbV3 sbV2 = ccT[num15];
			ccStartP[3 * l] = sbV2.x + num16 * num;
			ccStartP[3 * l + 1] = sbV2.y + num17 * num;
			ccStartP[3 * l + 2] = sbV2.z + num18 * num;
		}
	}

	private void CoreContacts(float h)
	{
		SbVolumeCore core = Core;
		SbV3[] x = core.X;
		SbV3[] rest = core.Rest;
		float[] invMass = core.InvMass;
		float num = ccA;
		float num2 = ccU;
		float num3 = num * num2;
		float num4 = 1f / num3;
		float num5 = 0f;
		float num6 = Mathf.Min(1f, (float)ccStepAt / (float)Math.Max(1, core.Steps));
		int num7 = 0;
		for (int i = 0; i < ccCount; i++)
		{
			int num8 = ccList[i];
			int num9 = sampleStarts[num8];
			int num10 = sampleStarts[num8 + 1];
			float num11 = 0f;
			float num12 = 0f;
			float num13 = 0f;
			float num14 = 0f;
			for (int j = num9; j < num10; j++)
			{
				int num15 = sampleIds[j];
				float num16 = sampleWeights[j];
				num11 += (x[num15].x - rest[num15].x) * num16;
				num12 += (x[num15].y - rest[num15].y) * num16;
				num13 += (x[num15].z - rest[num15].z) * num16;
				num14 += num16 * num16 * invMass[num15];
			}
			if (!(num14 > 1E-12f))
			{
				continue;
			}
			SbV3 sbV = ccT[num8];
			SbV3 sbV2 = ccN[num8];
			float num17 = sbV.x + num11 * num3;
			float num18 = sbV.y + num12 * num3;
			float num19 = sbV.z + num13 * num3;
			float num20 = (ccP0[3 * num8] - num17) * sbV2.x + (ccP0[3 * num8 + 1] - num18) * sbV2.y + (ccP0[3 * num8 + 2] - num19) * sbV2.z;
			float num21 = (ccNeedA[i] + (ccNeedB[i] - ccNeedA[i]) * num6 - ccDelta - num20) * CoreContactK;
			if (num21 <= 0f)
			{
				continue;
			}
			if (num21 > num5)
			{
				num5 = num21;
			}
			num7++;
			ccPushed[num8] = true;
			float num22 = (0f - sbV2.x) * num21;
			float num23 = (0f - sbV2.y) * num21;
			float num24 = (0f - sbV2.z) * num21;
			if (CoreFriction > 0f && ccStepAt > 0)
			{
				int num25 = ccNeedC[i];
				float num26 = 1f / (float)Math.Max(1, core.Steps);
				float num27 = num17 - ccStartP[3 * i] - ccColMove[3 * num25] * num26;
				float num28 = num18 - ccStartP[3 * i + 1] - ccColMove[3 * num25 + 1] * num26;
				float num29 = num19 - ccStartP[3 * i + 2] - ccColMove[3 * num25 + 2] * num26;
				float num30 = num27 * sbV2.x + num28 * sbV2.y + num29 * sbV2.z;
				num27 -= num30 * sbV2.x;
				num28 -= num30 * sbV2.y;
				num29 -= num30 * sbV2.z;
				float num31 = Mathf.Sqrt(num27 * num27 + num28 * num28 + num29 * num29);
				float num32 = CoreFriction * num21;
				if (num31 > 1E-09f)
				{
					float num33 = ((num31 > num32) ? (num32 / num31) : 1f);
					num22 -= num27 * num33;
					num23 -= num28 * num33;
					num24 -= num29 * num33;
				}
			}
			float num34 = num4 / num14;
			for (int k = num9; k < num10; k++)
			{
				int num35 = sampleIds[k];
				float num36 = sampleWeights[k] * invMass[num35] * num34;
				x[num35].x += num22 * num36;
				x[num35].y += num23 * num36;
				x[num35].z += num24 * num36;
			}
		}
		if (num5 > ContactCoreMm * 0.001f * num2)
		{
			ContactCoreMm = num5 / num2 * 1000f;
		}
	}

	private void CoreContactEnd()
	{
		Core.Contacts = null;
	}
}
