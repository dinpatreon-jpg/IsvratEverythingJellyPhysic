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
	/// motion: 0.3.</summary>
	internal static float BreastDrive = 0.3f;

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

	/// <summary>Resting, like the leg lattices (SbLowerTissue.SleepNow).
	/// A breast that has settled, on a body that does not move and with
	/// nothing moving near it, keeps its settled shape (sag and the dent of
	/// a still touch included) and skips the solve - about half of the mesh
	/// engine's cost per character. It wakes in the same frame the body
	/// moves or tilts, a setting changes or a body near it moves.</summary>
	internal bool Asleep;

	/// <summary>The flesh itself rests (RestCheck): settled on a body that
	/// does not move. Its substeps are skipped; a touch is still solved on
	/// the settled shape every frame until the whole breast rests (Asleep).</summary>
	internal bool CageRest;

	/// <summary>Seconds of game time the flesh has been settled, and
	/// seconds nothing around the breast has changed (RestCheck).</summary>
	private float restQuiet;

	private float restCalm;

	private SbV3[] restAt;

	private SbV3 restLoad;

	private float restKey;

	private int restResets;

	/// <summary>Settled: the tissue moves slower than this (m/s)...</summary>
	internal const float RestSpeed = 0.0004f;

	/// <summary>...for this long (s of game time) in a row.</summary>
	internal const float RestHoldS = 0.75f;

	/// <summary>Wake when a node's rest point moved this far (m).</summary>
	internal const float RestMove = 0.0004f;

	/// <summary>Still (BodiesStill): a bone matrix entry, a capsule's point
	/// or a skin point within this share of its size (of 1 at least)...</summary>
	internal const float StillTol = 2E-06f;

	/// <summary>...a body's own flesh within this of where it was (its
	/// mesh's units)...</summary>
	internal const float StillFlesh = 1E-05f;

	/// <summary>...a scene object with every point of it within this (m) of
	/// where it was (ObjectMoved)...</summary>
	internal const float StillObjectM = 2E-05f;

	/// <summary>...and a bone counts whose triangles come within the
	/// contact's reach and this (m) of the breast: a triangle in reach may
	/// hang on the bone next to its own as well.</summary>
	internal const float StillMarginM = 0.08f;

	internal int ResetTranslation;

	internal int ResetRotation;

	internal int ResetEmergency;

	/// <summary>Times the breast was started again because a cell of
	/// it stayed turned inside out (SbChara logs each one).</summary>
	internal int FoldResets;

	private float foldTime;

	/// <summary>Fixed substep (GridSteps): how far the last solve ran
	/// ahead of the frame (s), the time it covered (s), the share of the
	/// way from the solve before it to the last one the frame's own time
	/// lies at, and the game time the body's motion has moved since the
	/// last solve read it.</summary>
	private float gridAhead;

	private float gridSpan;

	private float gridMix = 1f;

	private float gridInput;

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

	internal float ContactImprintMaxMm;

	private SbSkinRegion cRegionA;

	private SbSkinRegion cRegionB;

	private int[] cRegionOf;

	private int[] cWeldStart;

	private int[] cWeldNbr;

	private Vector3[] cResidual = new Vector3[0];

	private int[] cTouched = new int[0];

	private int cTouchedCount;

	private bool cResidualOn;

	private SbV3[] cRest = new SbV3[0];

	private SbV3[] cShown = new SbV3[0];

	private int cResets = -1;

	private readonly SbSurfaceSet cSurface = new SbSurfaceSet();

	private bool cSurfaceOn;

	private float cYield = 50f;

	/// <summary>The whole breast's move out of a touching body's way
	/// (ContactShift): the move shown and its speed (the breast's units,
	/// world axes), how far the bodies hold it out now (ShiftFollow), the
	/// speed they press it at, taken off the breast's own (ShiftTarget),
	/// each shell sample's share of the move (MotionWeight through its
	/// nodes), the breast's depth it is capped by, the larger of the move
	/// asked and the move shown with the breast's spread on top
	/// (SoftSurface keeps the bodies within it), and whether any of it is
	/// left.</summary>
	private SbV3 cShiftQ;

	private SbV3 cShiftV;

	private SbV3 cShiftHold;

	/// <summary>The way the bodies press the breast (unit; none at rest):
	/// the flattening goes along it. It turns toward the press at the
	/// hold's pace and stays while the breast swings back.</summary>
	private SbV3 cShiftSqDir;

	/// <summary>This frame's flattening (breast units; 0 = none) and, per
	/// cage node, its pull-back along the press (cShiftSqD, x the
	/// flattening) and the spread field with the bulge across the press
	/// (cShiftSp).</summary>
	private float cShiftSqA;

	private SbV3[] cShiftSqD;

	private SbV3[] cShiftSp;

	private SbV3 cShiftBodyV;

	/// <summary>cShiftBodyV of the frame before (the bodies' speed the frame
	/// they let go: a body gone gives none).</summary>
	private SbV3 cShiftBodyVWas;

	/// <summary>A body the move held was past where the skin lets it
	/// through, this frame and the frame before (LineNeed's NeedGate below
	/// 1 on a face the move took).</summary>
	private bool cShiftPass;

	private bool cShiftPassWas;

	/// <summary>The move's way back is calm (ShiftCalmZeta): its hold let go
	/// as a body passed through, not as the bodies went back.</summary>
	private bool cShiftCalm;

	private float[] cShiftPhi;

	private float cShiftSpan;

	/// <summary>The room of each of the cage's surface points (the
	/// breast's units): how far it stands from where the breast is held -
	/// its rim and the chest under it (ShiftRooms) - and every node's move
	/// this solve (ShiftMove).</summary>
	private float[] cShiftRoom;

	private SbV3[] cShiftU;

	/// <summary>The breast's skin as the bodies meet it this solve (OwnSkin):
	/// a body lying under the skin is taken by the skin it lies nearest
	/// to.</summary>
	private readonly SbOwnSkin cOwn = new SbOwnSkin();

	/// <summary>The least share of the breast's move (ShiftShares) a shell
	/// sample has to count as skin a body can lie nearest to: skin on the
	/// chest gives way to nothing.</summary>
	internal static float OwnShareMin = 0.25f;

	private float cShiftReach;

	private bool cShiftLive;

	/// <summary>How far the move shown is from the move asked (the breast's
	/// units).</summary>
	private float cShiftGap;

	/// <summary>The move shown, mm.</summary>
	internal float ContactShiftMm;

	/// <summary>What the contact was last solved against (StillKeep), for
	/// the rest (BodiesStill): the breast's own skin before its flesh moves,
	/// each surface frame's rig, bone matrices, flesh and limb measures, the
	/// scene's objects and the capsules.</summary>
	private Vector3[] cStillT = new Vector3[0];

	private int cStillCount = -1;

	private SbContactSurfaceRig[] cStillRig = new SbContactSurfaceRig[0];

	private float[][] cStillM = new float[0][];

	private float[][] cStillD = new float[0][];

	private bool[] cStillHasD = new bool[0];

	private float[] cStillLimb = new float[0];

	private int cStillFrames = -1;

	private int[] cStillObjId = new int[0];

	private float[][] cStillObjM = new float[0][];

	private SbV3[] cStillObjLo = new SbV3[0];

	private SbV3[] cStillObjHi = new SbV3[0];

	private int[] cStillObjSeen = new int[0];

	private int cStillObjects;

	private int cStillStamp;

	private Vector3[] cStillCapP0 = new Vector3[0];

	private Vector3[] cStillCapP1 = new Vector3[0];

	private float[] cStillCapR = new float[0];

	private int[] cStillCapMask = new int[0];

	private int cStillCaps = -1;

	/// <summary>This frame found everything near the breast where the frame
	/// before left it.</summary>
	private bool cStillNow;

	/// <summary>What was not where it was kept (self-test): 1 the breast's
	/// own skin, 2 the bodies listed, 3 a bone near the breast, 4 a body's
	/// flesh near it, 5 a limb's measure, 6 a scene object, 7 a capsule; 0
	/// all still.</summary>
	internal int StillWhy;

	/// <summary>How far past the breast as shown the contact looked for
	/// bodies in its last solve (SoftSurface; world).</summary>
	private float cSurfaceReach;

	/// <summary>The soft contact's last solve (its dent and fine push), and
	/// the largest change of either from the solve before (world).</summary>
	private SbV3[] cSoftDLast = new SbV3[0];

	private SbV3[] cSoftPushLast = new SbV3[0];

	private float cSoftChange;

	/// <summary>The contact's settings when the breast went to rest
	/// (ContactKey).</summary>
	private float restContactKey;

	/// <summary>The largest change of the soft contact's dent in its last
	/// solve, mm (self-test; -1 before the first).</summary>
	internal float ContactChangeMm => (cSoftChange >= float.MaxValue || !(Frame.Units > 0f)) ? (-1f) : (cSoftChange / Frame.Units * 1000f);

	/// <summary>The dent a press keeps before the whole breast starts to
	/// move out of its way, m (Contact > Dents before it moves): a light
	/// touch dents the skin, a deeper one takes the breast along.</summary>
	internal static float ShiftKeepM = 0.01f;

	/// <summary>Contact > Flattens: the share of the whole-breast move the
	/// far side of the breast is spared. The side a body presses on still
	/// moves the whole move, so the dent under the body is the same; the
	/// far side (the chest under a press from the front, the other flank
	/// under one from the side) moves less, so the breast is squeezed
	/// between them instead of carried as one piece, and its volume comes
	/// out across the press near the body (ShiftSquashFields). 0 = the
	/// breast moves whole.</summary>
	internal static float ShiftFlatShare = 0.5f;

	/// <summary>The share of the flattening's bulge that may go along the
	/// breast's axis, toward the nipple, under a press from the side: the
	/// rest goes up and down.</summary>
	private const float ShiftFlatForward = 0.3f;

	/// <summary>How fast the breast gets out of a body's way, a second, at
	/// Contact > Follows a hand x1.</summary>
	internal const float ShiftFollowHz = 40f;

	/// <summary>The least damping of the breast's way back once the body
	/// lets it go: its own (OwnZeta), never a wobble without end.</summary>
	internal static float ShiftZetaMin = 0.08f;

	/// <summary>The most of a pressing body's speed the breast takes, m/s;
	/// a body faster than ShiftSnapSpeed was put there, not moved (a pose
	/// set, a jump on the timeline), and gives none.</summary>
	internal static float ShiftPushSpeed = 3f;

	internal static float ShiftSnapSpeed = 6f;

	/// <summary>The most a pressing body gets ahead of the move, m: the move
	/// follows at ShiftFollowHz, and a press faster than that takes the
	/// breast along at once past this lag, so a fast hand does not sink
	/// into the skin before the breast gets out of its way.</summary>
	internal static float ShiftLagM = 0.006f;

	/// <summary>The most the breast flies on past a pressing body, m: a
	/// slap gives it no more speed than its own first mode carries this far
	/// (ModalOmega x this), ShiftPushSpeed at the most.</summary>
	internal static float ShiftThrowM = 0.005f;

	/// <summary>The least damping of the breast's way back once a body it
	/// held went on past where the skin lets it through (Contact > Passes
	/// through at): the breast comes back under it at once and settles
	/// there, it does not swing through it. 0 = its own way back.</summary>
	internal const float ShiftCalmZeta = 0.7f;

	/// <summary>How much of the volume the move takes the breast gives back
	/// by spreading out across its axis, by up to ShiftSpreadMax of its
	/// width at the tip (1 = all of it, 0 = the move alone, which flattens
	/// the breast into the chest). All of it widens the whole breast evenly
	/// - a ball blown up under the hand; the flesh pushed in shows as the
	/// rise around the dent instead.</summary>
	internal static float ShiftKeepVolume = 0.4f;

	internal static float ShiftSpreadMax = 0.6f;

	/// <summary>The most the breast moves as a whole, as a share of its
	/// depth; past half of it the move bends over toward it. Further in the
	/// body sinks into the skin and passes through (Passes through at).</summary>
	internal static float ShiftSpanMax = 0.5f;

	/// <summary>The most of its room (cShiftRoom) the move and the spread
	/// together take a point of the breast. Skin near the chest or the rim
	/// has little tissue under it to give: taken as far as the tip it
	/// would pass behind the chest and bunch up at the root.</summary>
	internal static float ShiftRoomShare = 0.5f;

	/// <summary>The fit's ridge, as a share of its own scale: a press from
	/// one side says nothing about a move across it, which stays none.</summary>
	internal static float ShiftRidge = 0.06f;

	private SbContactParams cPar = SbContactParams.Standard;

	internal float ContactSurfaceMs;

	internal float ContactSolveMs;

	/// <summary>Soft contact solves in a row that had nothing to do (see
	/// <see cref="SoftAsleep"/>).</summary>
	private int cSoftQuiet;

	/// <summary>Solves that had nothing to do for this many in a row may
	/// sleep while nothing can touch the breast.</summary>
	private const int SoftQuietSolves = 30;

	/// <summary>Soft contact solves of all breasts skipped asleep, and run
	/// (with their time), since the last cost line (debug).</summary>
	internal static int SoftSleptSolves;

	internal static int SoftRunSolves;

	internal static float SoftRunMs;

	/// <summary>The soft solve's stages summed since the last cost line
	/// (debug): its own nine, then coarse, fine and slide, then the parts
	/// of the line needs and the after stage (SubMs, 12-20) and of the fine
	/// level (FineStageMs, 21-29).</summary>
	internal static readonly double[] SoftStageSum = new double[30];

	internal static readonly object SoftStatLock = new object();

	private Quaternion cPoseR = Quaternion.identity;

	private Quaternion cPoseRp = Quaternion.identity;

	private bool cPoseOk;

	private SbContactFineShown cFineBack;

	private int[] cFineRep;

	private float[] cCol = new float[896];

	private int[] cColKey = new int[64];

	private bool[] cColArm = new bool[64];

	private int cColCount;

	private SbV3[] cSolidS = new SbV3[0];

	private SbV3[] cSolidN = new SbV3[0];

	private bool[] cSolidHave = new bool[0];

	/// <summary>The contact area (cm²) at which a press moves the whole
	/// breast as readily as it dents it, at Moves away 50 (SolidCouple: the
	/// coupling is the breast's own stiffness x area / this, x4 for every 50
	/// of Moves away). At the standard 68 a press of 6 cm² moves the breast
	/// as much as it dents it: a palm or an object's end of 20 cm² moves it
	/// three parts to one dent, as a breast moves out from under a press, and
	/// fingertips (2 cm² each) sink in three parts to one move.</summary>
	internal static float SoftForceA0Cm2 = 10f;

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

	private readonly SbObjectBox[] objectBoxes = new SbObjectBox[2]
	{
		new SbObjectBox(default(SbV3), default(SbV3)),
		new SbObjectBox(default(SbV3), default(SbV3))
	};

	private int objectBoxAt;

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
		Vector3 nativeGravity = bulk.Pose.NativeGravity;
		volume.Core.LoadGravity = ((gravity.sqrMagnitude > 1E-12f) ? (volume.poseGravity.Apply(V(nativeGravity), V(axisX), V(axisY), V(axisZ * bulk.AnatZSign)) * (9.80665f / gravity.magnitude)) : default(SbV3));
		volume.Core.GravitySpan = 2f * num5;
		volume.Inertia = SbVolumeMotion.AmountOf(settings.MotionAmount * ((bulk.Owner != null) ? bulk.Owner.MeshGain((!bulk.IsMune) ? 1 : 0) : 1f) * (bulk.IsMune ? SbStyle.BreastDrive(settings.Style) : 1f));
		volume.Core.AxisX = V(axisX);
		volume.Core.AxisZ = V(axisZ);
		// The breast's Squash / Sideways push sliders (the body's
		// front-back and side motion it takes in; 1 = all of it) and Keep
		// shape (no flattening against the chest, on the drawn breast).
		volume.Core.Sway = bulk.IsMune ? Mathf.Clamp(settings.ShapeSway, 0f, 1.5f) : 1f;
		volume.Core.Squash = bulk.IsMune ? Mathf.Clamp(settings.ShapeSquash, 0f, 1.5f) : 1f;
		volume.Motion.KeepShape = bulk.IsMune ? Mathf.Clamp01(settings.KeepShape) : 0f;
		float num6 = Mathf.Clamp01(settings.RootFirmness);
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
				reference.Stiffness = SbVolumeCore.MaterialStiffness(depth, num6);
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
		volume.ContactPose(quaternion, sbTissueState.PreviousRotation, sbTissueState.Ready && !sh.NeedsReset);
		// A restart is for a body that was put somewhere else, not for one
		// that moves: half a metre or 60 degrees between two solves, and at
		// least what 8 m/s and 900 degrees a second (SbRig's teleport speeds)
		// cover in the time this solve takes - below 15 solves a second a run
		// or a fast turn passes the fixed limits on every solve and the
		// breast would stand at rest for as long as it lasts.
		float restartSpan = Mathf.Min(dt, SbClock.Longest);
		float restartLen = Mathf.Max(SbUnits.Len(0.5f), SbUnits.Len(8f) * restartSpan);
		bool flag3 = (origin - sbTissueState.PreviousPoint).sqrMagnitude > restartLen * restartLen;
		bool flag4 = Quaternion.Angle(quaternion, sbTissueState.PreviousRotation) > Mathf.Min(150f, Mathf.Max(60f, 900f * restartSpan));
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
			volume.GridReset();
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
				GridReset();
			}
			if (Asleep)
			{
				LastDisturb = DisturbedBy(caps);
				if (LastDisturb == 0)
				{
					ShowRest();
					SolveMs = (float)((double)(Stopwatch.GetTimestamp() - timestamp) * 1000.0 / (double)Stopwatch.Frequency);
					shell.TmTotalMs = SolveMs;
					return;
				}
				if (LastDisturb <= 4)
				{
					Wake();
				}
				else
				{
					// Something near the breast moved, or a contact setting
					// did: the touch is solved again, the flesh rests on.
					Asleep = false;
					restCalm = 0f;
				}
			}
			else if (CageRest)
			{
				int disturbed = CageDisturbedBy();
				if (disturbed != 0)
				{
					LastDisturb = disturbed;
					Wake();
				}
			}
			long tcb = Stopwatch.GetTimestamp();
			cStillNow = BodiesStill(caps, keep: true);
			ContactBegin(caps);
			SbPerfProbe.Add(SbPerfProbe.Vol, 0, tcb);
			int steps = 0;
			float span = 0f;
			if (!CageRest)
			{
				steps = GridSteps(dt, out span);
			}
			if (steps != 0)
			{
				Motion.Drive.GridSteps = steps;
				Motion.Drive.InputSpan = gridInput;
				gridInput = 0f;
				long tpr = Stopwatch.GetTimestamp();
				Motion.Prepare(span, Mu, BulkModulus, Viscosity, Inertia);
				SbPerfProbe.Add(SbPerfProbe.Vol, 1, tpr);
				long trs = Stopwatch.GetTimestamp();
				Motion.Resolve(span);
				SbPerfProbe.Add(SbPerfProbe.Vol, 2, trs);
				if (float.IsNaN(Motion.MaxDisplacement) || float.IsInfinity(Motion.MaxDisplacement) || Motion.MaxDisplacement > 2f)
				{
					Motion.Reset(Inertia);
					shell.ResetCountInWindow++;
					ResetEmergency++;
				}
				// A cell turned inside out and held there would keep the breast
				// stuck in one shape until the plugin is switched off.
				// A fold that outlasts FoldHoldS with nothing touching the breast
				// starts it again from its shape.
				else if (Motion.MinJ <= 0f && Motion.MaxDisplacement > FoldMinDisplacement && ContactIdle())
				{
					foldTime += span;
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
						foldClear += span;
					}
				}
			}
			else if (!CageRest)
			{
				// No substep is due this frame: the flesh keeps its state, laid
				// on the body where it is now, as a solved frame leaves it (the
				// next solve's contact reads where the flesh stands from it).
				Core.RebaseX();
			}
			Motion.Shown(render, gridMix);
			long tcp = Stopwatch.GetTimestamp();
			ContactShift(dt);
			ContactPro(dt);
			SbPerfProbe.Add(SbPerfProbe.Vol, 3, tcp);
			long tsm = Stopwatch.GetTimestamp();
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
			SbPerfProbe.Add(SbPerfProbe.Vol, 4, tsm);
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
			if (steps != 0)
			{
				shell.LastSubsteps = Core.Steps;
				shell.LastSubstepDtMs = span * 1000f / (float)Math.Max(1, shell.LastSubsteps);
			}
			SbTissueState tissue = shell.Region.Bulk.Tissue;
			tissue.PeakMm = Math.Max(tissue.PeakMm, shell.MaxDevMm);
			tissue.Displacement = SampleQ(0, render);
			tissue.Velocity = SampleQ(0, Motion.Velocity);
			RestCheck(dt);
			SolveMs = (float)((double)(Stopwatch.GetTimestamp() - timestamp) * 1000.0 / (double)Stopwatch.Frequency);
			shell.TmTotalMs = SolveMs;
		}
	}

	private int ResetSum => ResetRequested + ResetTranslation + ResetRotation + ResetEmergency;

	/// <summary>The settings that shape the settled breast, folded into one
	/// number: a slider moved while it rests wakes it. The shape settings
	/// count too (keep shape, squeeze, sideways, large-motion brake,
	/// contour), so a style clicked on a resting breast shows at once.</summary>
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

	/// <summary>A body touched this part in its last solve, or a dent of it
	/// still shows (SbSkin: such a character is solved every frame).</summary>
	internal virtual bool Touched => ContactBusy;

	private bool ContactIdle()
	{
		return !cSoftActive && !cResidualOn && !cShiftLive && ContactImprintMaxMm <= 0.01f;
	}

	/// <summary>After a solve: go to rest, in two steps. The flesh (the
	/// cage) rests once it has settled on a body that does not move
	/// (CageRest); a touch does not keep it up, the soft contact never
	/// pushes it. The whole breast rests (Asleep) once nothing around it
	/// changes either: everything near it stands still (BodiesStill) and
	/// nothing touches it, or the touch has settled too (ContactSettled).
	/// The touch stays shown as it is (ShowRest) until something moves
	/// (DisturbedBy): a hand lying on a breast costs nothing while nothing
	/// moves, a hand moving on a still body costs the touch alone. Never
	/// folded into itself (it would rest folded, out of the fold watchdog's
	/// reach).</summary>
	private void RestCheck(float dt)
	{
		if (shell == null || Motion == null || !Core.Ready)
		{
			restQuiet = 0f;
			restCalm = 0f;
			return;
		}
		bool idle = ContactIdle();
		if (Motion.MaxSpeed >= RestSpeed || Core.InputPeak >= SbVolumeMotion.QuietAccel || Motion.MinJ <= 0f)
		{
			restQuiet = 0f;
			restCalm = 0f;
			return;
		}
		float num = Math.Max(0f, dt);
		restCalm = ((cStillNow && (idle || ContactSettled(num))) ? (restCalm + num) : 0f);
		if (!CageRest)
		{
			restQuiet += num;
			if (restQuiet < RestHoldS)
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
			CageRest = true;
		}
		if (restCalm < RestHoldS)
		{
			return;
		}
		restContactKey = ContactKey();
		Asleep = true;
	}

	/// <summary>A touch that changes nothing any more: the soft contact's
	/// last solve moved no point faster than 0.12 mm a second (its change
	/// over the frame's dt, dt at least 1/240 s), and the breast's move
	/// stands on what is asked of it (within 0.01 mm, slower than 0.1 mm a
	/// second).</summary>
	private bool ContactSettled(float dt)
	{
		if (cSoftChange > 0.00012f * Frame.Units * Math.Max(dt, 1f / 240f))
		{
			return false;
		}
		return !cShiftLive || (cShiftGap < 1E-05f && cShiftV.Sqr < 1E-08f);
	}

	/// <summary>The contact's settings folded into one number: a slider
	/// moved while the breast rests has its touch solved again.</summary>
	private float ContactKey()
	{
		float key = (float)ContactBits * 0.37f + cYield * 0.011f + SbMain.ContactThickM * 31f + SbMain.ContactDeepM * 17f + SbMain.ContactGiveWay * 0.71f + SbMain.ContactStartM * 23f + SbMain.BendAmount * 0.53f + SbMain.BendBounce * 0.29f + SbMain.BendSpringHz * 0.047f + SbContactSoft.WidthScale * 0.61f + SbContactSoft.SlipMm * 0.059f + SbContactSoft.CoarseLine * 0.83f + ShiftSpanMax * 0.67f + ShiftRoomShare * 0.79f + ShiftZetaMin * 0.91f + ShiftLagM * 41f + ShiftThrowM * 13f + ShiftKeepM * 29f + ShiftFlatShare * 0.89f;
		SbContactParams.Field[] fields = SbContactParams.Fields;
		for (int i = 0; i < fields.Length; i++)
		{
			key += fields[i].Get(cPar) * (0.013f * (float)(i + 3));
		}
		return key;
	}

	/// <summary>
	/// Everything a touch could come from stands where the contact last
	/// kept it (StillKeep): the breast's own skin, and of the bodies only
	/// what is near the breast - the bones whose triangles reach it and
	/// that this breast takes (a body's share of its part), those
	/// triangles' own flesh, the scene objects and the capsules whose box
	/// meets the breast's. A neck turning to the camera or a leg moving
	/// far from the breast changes nothing here. Near is asked of where a
	/// thing is and of where it was kept, so one that left counts as much
	/// as one that came. keep takes this frame as the copy: every solved
	/// frame keeps, so there the answer is about the frame before, and a
	/// breast at rest is asked against the frame it went to rest in - a
	/// body creeping away however slowly adds up and wakes it.
	/// </summary>
	private bool BodiesStill(SbCapsuleSnapshot caps, bool keep)
	{
		StillWhy = StillSame(caps);
		if (keep)
		{
			StillKeep(caps);
		}
		return StillWhy == 0;
	}

	private static bool Moved(float a, float b)
	{
		float num = Math.Abs(b);
		return Math.Abs(a - b) > StillTol * ((num > 1f) ? num : 1f);
	}

	private static bool Meets(float lx, float ly, float lz, float hx, float hy, float hz, SbV3 lo, SbV3 hi)
	{
		return lx <= hi.x && hx >= lo.x && ly <= hi.y && hy >= lo.y && lz <= hi.z && hz >= lo.z;
	}

	private static bool CapsuleNear(Vector3 p0, Vector3 p1, float r, SbV3 lo, SbV3 hi)
	{
		return Meets(Math.Min(p0.x, p1.x) - r, Math.Min(p0.y, p1.y) - r, Math.Min(p0.z, p1.z) - r, Math.Max(p0.x, p1.x) + r, Math.Max(p0.y, p1.y) + r, Math.Max(p0.z, p1.z) + r, lo, hi);
	}

	/// <summary>A bone's own triangles (their box under its matrix) come
	/// within the box, as SbSurfaceSet.Fill asks it.</summary>
	private static bool BoneNear(SbSurfaceBody body, int bone, float[] m, SbV3 lo, SbV3 hi)
	{
		SbV3 sbV = body.BoneLo[bone];
		SbV3 sbV2 = body.BoneHi[bone];
		int num = 12 * bone;
		float num2 = (sbV.x + sbV2.x) * 0.5f;
		float num3 = (sbV.y + sbV2.y) * 0.5f;
		float num4 = (sbV.z + sbV2.z) * 0.5f;
		float num5 = (sbV2.x - sbV.x) * 0.5f;
		float num6 = (sbV2.y - sbV.y) * 0.5f;
		float num7 = (sbV2.z - sbV.z) * 0.5f;
		float num8 = m[num] * num2 + m[num + 1] * num3 + m[num + 2] * num4 + m[num + 3];
		float num9 = m[num + 4] * num2 + m[num + 5] * num3 + m[num + 6] * num4 + m[num + 7];
		float num10 = m[num + 8] * num2 + m[num + 9] * num3 + m[num + 10] * num4 + m[num + 11];
		float num11 = Math.Abs(m[num]) * num5 + Math.Abs(m[num + 1]) * num6 + Math.Abs(m[num + 2]) * num7;
		float num12 = Math.Abs(m[num + 4]) * num5 + Math.Abs(m[num + 5]) * num6 + Math.Abs(m[num + 6]) * num7;
		float num13 = Math.Abs(m[num + 8]) * num5 + Math.Abs(m[num + 9]) * num6 + Math.Abs(m[num + 10]) * num7;
		return Meets(num8 - num11, num9 - num12, num10 - num13, num8 + num11, num9 + num12, num10 + num13, lo, hi);
	}

	/// <summary>
	/// An object is off where it was kept: a point of it - its mesh's box
	/// under its matrix, each bone's own box under the bone's - went
	/// further than tol. An object a DynamicBone swings never stands to the
	/// last bit; what it moves under tol nobody can see.
	/// </summary>
	private static bool ObjectMoved(SbObjectFrame.Item item, float[] kept, float tol)
	{
		float[] m = item.M;
		if (item.Mesh != null)
		{
			return m.Length < 12 || RowsMoved(m, kept, 0, item.Mesh.Lo, item.Mesh.Hi, tol);
		}
		SbSurfaceBody body = item.Body;
		if (body == null)
		{
			return true;
		}
		int num = Math.Min(body.BoneUsed.Length, m.Length / 12);
		for (int i = 0; i < num; i++)
		{
			if (body.BoneUsed[i] && RowsMoved(m, kept, 12 * i, body.BoneLo[i], body.BoneHi[i], tol))
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>A box's point goes further than tol between the matrix kept
	/// and m (rows from o).</summary>
	private static bool RowsMoved(float[] m, float[] kept, int o, SbV3 lo, SbV3 hi, float tol)
	{
		float num = (lo.x + hi.x) * 0.5f;
		float num2 = (lo.y + hi.y) * 0.5f;
		float num3 = (lo.z + hi.z) * 0.5f;
		float num4 = (hi.x - lo.x) * 0.5f;
		float num5 = (hi.y - lo.y) * 0.5f;
		float num6 = (hi.z - lo.z) * 0.5f;
		for (int i = 0; i < 3; i++)
		{
			int num7 = o + 4 * i;
			float num8 = m[num7] - kept[num7];
			float num9 = m[num7 + 1] - kept[num7 + 1];
			float num10 = m[num7 + 2] - kept[num7 + 2];
			float num11 = m[num7 + 3] - kept[num7 + 3];
			if (Math.Abs(num8 * num + num9 * num2 + num10 * num3 + num11) + Math.Abs(num8) * num4 + Math.Abs(num9) * num5 + Math.Abs(num10) * num6 > tol)
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>What is not where it was kept (StillWhy's numbers), 0 when
	/// all of it is.</summary>
	private int StillSame(SbCapsuleSnapshot caps)
	{
		if (caps == null || shell == null)
		{
			return 2;
		}
		int count = shell.Count;
		if (count != cStillCount || cStillT.Length < count)
		{
			return 1;
		}
		Vector3 vector = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
		Vector3 vector2 = -vector;
		for (int i = 0; i < count; i++)
		{
			Vector3 vector3 = shell.T[i];
			Vector3 vector4 = cStillT[i];
			if (Moved(vector3.x, vector4.x) || Moved(vector3.y, vector4.y) || Moved(vector3.z, vector4.z))
			{
				return 1;
			}
			vector3 += shell.MorphD[i];
			vector = Vector3.Min(vector, vector3);
			vector2 = Vector3.Max(vector2, vector3);
		}
		float units = Frame.Units;
		float num = Math.Max(cSurfaceReach, 0.04f * units) + StillMarginM * units;
		SbV3 lo = new SbV3(vector.x - num, vector.y - num, vector.z - num);
		SbV3 hi = new SbV3(vector2.x + num, vector2.y + num, vector2.z + num);
		SbSurfaceSnapshot surfaces = caps.Surfaces;
		int count2 = surfaces.Frames.Count;
		if (count2 != cStillFrames)
		{
			return 2;
		}
		for (int j = 0; j < count2; j++)
		{
			SbContactSurfaceRig.Frame frame = surfaces.Frames[j];
			if (frame == null || frame.Rig == null || frame.Rig != cStillRig[j] || frame.HasD != cStillHasD[j])
			{
				return 2;
			}
			int num2 = StillRig(frame, j, surfaces.Own[j], lo, hi);
			if (num2 != 0)
			{
				return num2;
			}
		}
		// The scene's objects: the contact looks for them further out
		// (SoftSurface).
		SbObjectFrame objects = surfaces.Objects;
		int num3 = ((objects != null) ? Math.Min(objects.Count, objects.Items.Length) : 0);
		float num4 = Math.Max(0f, (SbContactSoft.ObjMaxPushMm + SbContactSoft.ObjShownReachMm) * 0.001f * units - cSurfaceReach);
		SbV3 lo2 = new SbV3(lo.x - num4, lo.y - num4, lo.z - num4);
		SbV3 hi2 = new SbV3(hi.x + num4, hi.y + num4, hi.z + num4);
		int num5 = ++cStillStamp;
		int num6 = 0;
		for (int k = 0; k < num3; k++)
		{
			SbObjectFrame.Item item = objects.Items[k];
			if (item == null || (item.Owner != 0 && item.Owner == surfaces.Receiver && !item.OwnOk))
			{
				continue;
			}
			bool flag = Meets(item.Lo.x, item.Lo.y, item.Lo.z, item.Hi.x, item.Hi.y, item.Hi.z, lo2, hi2);
			// The kept list is in the scene's order while the scene is the
			// same: the next kept one first, any other after.
			int num7 = -1;
			if (num6 < cStillObjects && cStillObjId[num6] == item.Id && cStillObjSeen[num6] != num5)
			{
				num7 = num6;
			}
			else
			{
				for (int l = 0; l < cStillObjects; l++)
				{
					if (cStillObjId[l] == item.Id && cStillObjSeen[l] != num5)
					{
						num7 = l;
						break;
					}
				}
			}
			if (num7 < 0)
			{
				if (flag)
				{
					return 6;
				}
				continue;
			}
			num6 = num7 + 1;
			cStillObjSeen[num7] = num5;
			float[] m = item.M;
			float[] array = cStillObjM[num7];
			bool flag2 = m == null || array == null || array.Length != m.Length || ObjectMoved(item, array, StillObjectM * units);
			if (flag2 && (flag || Meets(cStillObjLo[num7].x, cStillObjLo[num7].y, cStillObjLo[num7].z, cStillObjHi[num7].x, cStillObjHi[num7].y, cStillObjHi[num7].z, lo2, hi2)))
			{
				return 6;
			}
		}
		for (int num8 = 0; num8 < cStillObjects; num8++)
		{
			if (cStillObjSeen[num8] != num5 && Meets(cStillObjLo[num8].x, cStillObjLo[num8].y, cStillObjLo[num8].z, cStillObjHi[num8].x, cStillObjHi[num8].y, cStillObjHi[num8].z, lo2, hi2))
			{
				return 6;
			}
		}
		// The capsules: the hands, and the bodies that have no surface.
		int count3 = caps.Count;
		int contactBits = ContactBits;
		if (count3 != cStillCaps)
		{
			for (int num9 = 0; num9 < count3; num9++)
			{
				if ((caps.Mask[num9] & contactBits) != 0 && Meets(caps.Lo[num9].x, caps.Lo[num9].y, caps.Lo[num9].z, caps.Hi[num9].x, caps.Hi[num9].y, caps.Hi[num9].z, lo, hi))
				{
					return 7;
				}
			}
			for (int num10 = 0; num10 < cStillCaps; num10++)
			{
				if ((cStillCapMask[num10] & contactBits) != 0 && CapsuleNear(cStillCapP0[num10], cStillCapP1[num10], cStillCapR[num10], lo, hi))
				{
					return 7;
				}
			}
			return 0;
		}
		for (int num11 = 0; num11 < count3; num11++)
		{
			bool flag3 = (caps.Mask[num11] & contactBits) != 0;
			bool flag4 = (cStillCapMask[num11] & contactBits) != 0;
			if (!flag3 && !flag4)
			{
				continue;
			}
			Vector3 vector5 = caps.P0[num11];
			Vector3 vector6 = cStillCapP0[num11];
			Vector3 vector7 = caps.P1[num11];
			Vector3 vector8 = cStillCapP1[num11];
			if (flag3 == flag4 && !Moved(vector5.x, vector6.x) && !Moved(vector5.y, vector6.y) && !Moved(vector5.z, vector6.z) && !Moved(vector7.x, vector8.x) && !Moved(vector7.y, vector8.y) && !Moved(vector7.z, vector8.z) && !Moved(caps.Radius[num11], cStillCapR[num11]))
			{
				continue;
			}
			if ((flag3 && Meets(caps.Lo[num11].x, caps.Lo[num11].y, caps.Lo[num11].z, caps.Hi[num11].x, caps.Hi[num11].y, caps.Hi[num11].z, lo, hi)) || (flag4 && CapsuleNear(vector6, vector8, cStillCapR[num11], lo, hi)))
			{
				return 7;
			}
		}
		return 0;
	}

	/// <summary>One body against its kept copy (StillSame): the bones near
	/// the breast whose triangles it takes, and those triangles' flesh
	/// where the breast sees it as drawn (SbSurfaceSet.Fill).</summary>
	private int StillRig(SbContactSurfaceRig.Frame frame, int at, bool own, SbV3 lo, SbV3 hi)
	{
		float[] m = frame.M;
		float[] array = cStillM[at];
		if (m == null || array == null || array.Length != m.Length)
		{
			return 2;
		}
		SbSurfaceBody body = frame.Rig.Body;
		if (body == null || body.Count == 0)
		{
			return 0;
		}
		for (int i = 0; i < 5; i++)
		{
			if (Math.Abs(frame.LimbCap[i] - cStillLimb[5 * at + i]) > 0.01f)
			{
				return 5;
			}
		}
		float[] array2 = (own ? SbSurfaceSnapshot.BreastOwn : (frame.BreastSoft ? SbSurfaceSnapshot.BreastOther : SbSurfaceSnapshot.BreastOtherFirm));
		float[] array3 = (frame.HasD ? frame.D : null);
		float[] array4 = cStillD[at];
		if (array3 != null && (array3.Length < 3 * body.Count || array4 == null || array4.Length != array3.Length))
		{
			return 4;
		}
		int num = Math.Min(Math.Min(body.BoneCount, m.Length / 12), Math.Min(body.BoneLo.Length, body.BoneTriStart.Length - 1));
		for (int j = 0; j < num; j++)
		{
			if (body.BoneLo[j].x == float.MaxValue)
			{
				continue;
			}
			int num2 = 12 * j;
			bool flag = false;
			for (int k = 0; k < 12 && !flag; k++)
			{
				flag = Moved(m[num2 + k], array[num2 + k]);
			}
			if (!flag && array3 == null)
			{
				continue;
			}
			if (!BoneNear(body, j, m, lo, hi) && !(flag && BoneNear(body, j, array, lo, hi)))
			{
				continue;
			}
			for (int l = body.BoneTriStart[j]; l < body.BoneTriStart[j + 1]; l++)
			{
				int num3 = 3 * body.BoneTris[l];
				byte b = body.Part[body.Tri[num3]];
				float num4 = ((b < array2.Length) ? array2[b] : 0f);
				if (num4 <= 0f)
				{
					continue;
				}
				if (flag)
				{
					return 3;
				}
				if (num4 < 1f)
				{
					continue;
				}
				for (int n = 0; n < 3; n++)
				{
					int num5 = 3 * body.Tri[num3 + n];
					if (Math.Abs(array3[num5] - array4[num5]) > StillFlesh || Math.Abs(array3[num5 + 1] - array4[num5 + 1]) > StillFlesh || Math.Abs(array3[num5 + 2] - array4[num5 + 2]) > StillFlesh)
					{
						return 4;
					}
				}
			}
		}
		return 0;
	}

	/// <summary>Takes this frame as the copy BodiesStill asks against.</summary>
	private void StillKeep(SbCapsuleSnapshot caps)
	{
		if (caps == null || shell == null)
		{
			cStillCount = -1;
			cStillFrames = -1;
			return;
		}
		int count = shell.Count;
		if (cStillT.Length < count)
		{
			cStillT = new Vector3[count];
		}
		Array.Copy(shell.T, cStillT, count);
		cStillCount = count;
		SbSurfaceSnapshot surfaces = caps.Surfaces;
		int count2 = surfaces.Frames.Count;
		if (cStillRig.Length < count2)
		{
			Array.Resize(ref cStillRig, count2);
			Array.Resize(ref cStillM, count2);
			Array.Resize(ref cStillD, count2);
			Array.Resize(ref cStillHasD, count2);
			Array.Resize(ref cStillLimb, 5 * count2);
		}
		for (int i = 0; i < count2; i++)
		{
			SbContactSurfaceRig.Frame frame = surfaces.Frames[i];
			float[] array = frame?.M;
			if (array == null || frame.Rig == null)
			{
				cStillRig[i] = null;
				continue;
			}
			cStillRig[i] = frame.Rig;
			float[] array2 = cStillM[i];
			if (array2 == null || array2.Length != array.Length)
			{
				array2 = (cStillM[i] = new float[array.Length]);
			}
			Array.Copy(array, array2, array.Length);
			cStillHasD[i] = frame.HasD;
			if (frame.HasD)
			{
				float[] d = frame.D;
				float[] array3 = cStillD[i];
				if (array3 == null || array3.Length != d.Length)
				{
					array3 = (cStillD[i] = new float[d.Length]);
				}
				Array.Copy(d, array3, d.Length);
			}
			for (int j = 0; j < 5; j++)
			{
				cStillLimb[5 * i + j] = frame.LimbCap[j];
			}
		}
		cStillFrames = count2;
		SbObjectFrame objects = surfaces.Objects;
		int num = ((objects != null) ? Math.Min(objects.Count, objects.Items.Length) : 0);
		if (cStillObjId.Length < num)
		{
			Array.Resize(ref cStillObjId, num);
			Array.Resize(ref cStillObjM, num);
			Array.Resize(ref cStillObjLo, num);
			Array.Resize(ref cStillObjHi, num);
			Array.Resize(ref cStillObjSeen, num);
		}
		int num2 = 0;
		for (int k = 0; k < num; k++)
		{
			SbObjectFrame.Item item = objects.Items[k];
			float[] array4 = item?.M;
			if (array4 == null || (item.Owner != 0 && item.Owner == surfaces.Receiver && !item.OwnOk))
			{
				continue;
			}
			cStillObjId[num2] = item.Id;
			float[] array5 = cStillObjM[num2];
			if (array5 == null || array5.Length != array4.Length)
			{
				array5 = (cStillObjM[num2] = new float[array4.Length]);
			}
			Array.Copy(array4, array5, array4.Length);
			cStillObjLo[num2] = item.Lo;
			cStillObjHi[num2] = item.Hi;
			cStillObjSeen[num2] = 0;
			num2++;
		}
		cStillObjects = num2;
		cStillStamp = 0;
		int count3 = caps.Count;
		if (cStillCapR.Length < count3)
		{
			cStillCapP0 = new Vector3[count3];
			cStillCapP1 = new Vector3[count3];
			cStillCapR = new float[count3];
			cStillCapMask = new int[count3];
		}
		Array.Copy(caps.P0, cStillCapP0, count3);
		Array.Copy(caps.P1, cStillCapP1, count3);
		Array.Copy(caps.Radius, cStillCapR, count3);
		Array.Copy(caps.Mask, cStillCapMask, count3);
		cStillCaps = count3;
	}

	/// <summary>The flesh and the touch are solved again from this frame.</summary>
	internal void Wake()
	{
		if ((Asleep || CageRest) && Motion != null)
		{
			// The drive skipped frames: start its input from here, not from
			// where the body was when the flesh went to rest.
			Motion.Drive.RebaseInput = true;
			GridReset();
		}
		Asleep = false;
		CageRest = false;
		restQuiet = 0f;
		restCalm = 0f;
	}

	/// <summary>
	/// The breast's physics advances in substeps of one length, its part's
	/// rate (Performance: SbPerfTune.VolumeRate), whatever the frame took:
	/// the frame time only says how many substeps are due. A solve runs up to
	/// one substep ahead of the frame (gridAhead), and the shape shown lies
	/// between the last two solves at the frame's own time (gridMix,
	/// SbVolumeMotion.Shown), so the flesh moves as smoothly as the frames
	/// do and on time. The same substeps at any frame rate give the same
	/// motion at any frame rate: 141 fps live and a 30 fps recording swing
	/// alike. Every substep the frame's time needs is run, up to the
	/// longest frame followed (SbClock.Longest; a hitch past it is let go).
	/// A touch leaves that grid alone: the soft contact reads the breast
	/// as its motion left it and adds its own move and dent to what is
	/// shown (ContactShift, SoftStep), so a touched breast swings as an
	/// untouched one does. Returns the grid substeps due, 0 when the last
	/// solve already covers the frame.
	/// </summary>
	private int GridSteps(float dt, out float span)
	{
		span = 0f;
		float rate = Math.Max(30f, SbPerfTune.VolumeRate(Core.SimulationHz));
		float h = 1f / rate;
		gridInput += dt;
		float behind = dt - gridAhead;
		if (!(behind > 0f))
		{
			gridAhead = -behind;
			gridMix = ((gridSpan > 0f) ? Mathf.Clamp01(1f - gridAhead / gridSpan) : 1f);
			return 0;
		}
		// Past the longest frame followed (a hitch) the rest is let go.
		behind = Math.Min(behind, SbClock.Longest);
		int n = Math.Max(1, (int)Math.Ceiling(behind / h - 0.0001f));
		span = (float)n * h;
		gridAhead = span - behind;
		gridSpan = span;
		gridMix = Mathf.Clamp01(1f - gridAhead / span);
		return n;
	}

	/// <summary>The substep grid's state (GridSteps), for a solve run twice
	/// over one frame (the thread check, SbSkin).</summary>
	internal Vector4 GridState
	{
		get
		{
			return new Vector4(gridAhead, gridSpan, gridMix, gridInput);
		}
		set
		{
			gridAhead = value.x;
			gridSpan = value.y;
			gridMix = value.z;
			gridInput = value.w;
		}
	}

	/// <summary>Starts the substep grid at the frame (a reset, a wake).</summary>
	private void GridReset()
	{
		gridAhead = 0f;
		gridSpan = 0f;
		gridMix = 1f;
		gridInput = 0f;
	}

	/// <summary>Why the breast last came out of its rest (self-test): 1
	/// reset, 2 settings, 3 gravity load, 4 the rest shape moved - the
	/// flesh is up again; 5 a body, a scene object or a capsule near it
	/// moved (StillWhy says which), 6 a contact setting - its touch is
	/// solved again, the flesh rests on; 0 undisturbed.</summary>
	internal int LastDisturb;

	/// <summary>While the flesh rests: anything that would move it.</summary>
	private int CageDisturbedBy()
	{
		if (shell == null || shell.NeedsReset || restAt == null || ResetSum != restResets)
		{
			return 1;
		}
		if (Math.Abs(RestKey() - restKey) > 1E-04f * (1f + Math.Abs(restKey)))
		{
			return 2;
		}
		SbV3 load = Core.LoadGravity - restLoad;
		if (load.Sqr > 1E-04f * restLoad.Sqr + 1E-08f)
		{
			return 3;
		}
		SbV3[] rest = Core.Rest;
		if (rest.Length != restAt.Length)
		{
			return 1;
		}
		float move = RestMove * RestMove;
		for (int i = 0; i < rest.Length; i++)
		{
			if ((rest[i] - restAt[i]).Sqr > move)
			{
				return 4;
			}
		}
		return 0;
	}

	/// <summary>While the whole breast rests: anything that would move the
	/// flesh, change its touch or bring one.</summary>
	private int DisturbedBy(SbCapsuleSnapshot caps)
	{
		int num = CageDisturbedBy();
		if (num != 0)
		{
			return num;
		}
		if (Math.Abs(ContactKey() - restContactKey) > 1E-05f * (1f + Math.Abs(restContactKey)))
		{
			return 6;
		}
		return (!BodiesStill(caps, keep: false)) ? 5 : 0;
	}

	/// <summary>Resting frame: the settled shape again, nothing moving - with
	/// the touch it settled under, as that left it (the dent's residual and
	/// fine shape are kept as they are).</summary>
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
		shell.MorphActive = num > 1E-12f || cResidualOn;
		shell.MaxDevMm = SbUnits.LenToMm(Mathf.Sqrt(num));
		shell.ContactCountLast = 0;
		shell.ContactShown = cResidualOn;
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

	internal void ContactPose(Quaternion rotation, Quaternion lastRotation, bool lastValid)
	{
		cPoseR = rotation;
		cPoseRp = lastRotation;
		cPoseOk = lastValid;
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
		cYield = ((sbGroupSettings != null) ? Mathf.Clamp(sbGroupSettings.ContactYield, 0f, 100f) : 68f);
		cPar = ((sbGroupSettings != null && sbGroupSettings.ContactPar != null) ? sbGroupSettings.ContactPar : SbContactParams.Standard);
	}

	private void ContactBegin(SbCapsuleSnapshot caps)
	{
		int num2 = ResetRequested + ResetTranslation + ResetRotation + ResetEmergency;
		if (num2 != cResets)
		{
			cResets = num2;
			if (cSoft != null)
			{
				cSoft.Reset();
			}
			cSoftActive = false;
			cShiftQ = default(SbV3);
			cShiftV = default(SbV3);
			cShiftHold = default(SbV3);
			cShiftSqDir = default(SbV3);
			cShiftSqA = 0f;
			cShiftBodyV = default(SbV3);
			cShiftBodyVWas = default(SbV3);
			cShiftPass = false;
			cShiftPassWas = false;
			cShiftCalm = false;
			cShiftReach = 0f;
			cShiftLive = false;
			ContactShiftMm = 0f;
			if (cSoftRegion != null)
			{
				cSoftRegion.FineShown = null;
			}
		}
		if (ContactBits == 0)
		{
			ContactRelease();
		}
		cSurfaceOn = false;
		cObjOn = false;
		bool flag = caps != null && caps.Surfaces.Frames.Count > 0;
		bool flag2 = ContactBits != 0 && caps != null && (caps.Count > 0 || flag) && shell != null && shell.Count > 0 && sampleStarts != null;
		cColCount = 0;
		if (flag2 && flag)
		{
			SolidColliders(caps.Surfaces);
			SoftSurface(caps);
		}
		else if (cObjSurface != null && cObjSurface.TriangleCount > 0)
		{
			cObjSurface.Begin();
		}
	}

	private void ContactPro(float dt)
	{
		for (int i = 0; i < cTouchedCount; i++)
		{
			cResidual[cTouched[i]] = Vector3.zero;
		}
		cTouchedCount = 0;
		cResidualOn = false;
		ContactImprintMaxMm = 0f;
		bool flag = vertexIds != null && ContactBits != 0;
		if (!flag && cSoftDirty)
		{
			SoftClear();
			cSoftActive = false;
			cSoftQuiet = 0;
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
		if (flag)
		{
			SoftStep(dt);
			cSoftDirty = true;
		}
	}

	private void SolidColliders(SbSurfaceSnapshot sur)
	{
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
				cColCount += sbHandColliders.World(frame.M, frame.Mp, null, cCol, cColKey, cColCount, cColArm, frame.LimbCap);
			}
		}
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
		if (sbContactSkin == null || region.SoftPrefetched == sbContactSkin)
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
				binaryWriter.Write(Encoding.ASCII.GetBytes("MFSREC4"));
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
				binaryWriter3.Write(false);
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
				int num15 = cColCount;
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
				W3(binaryWriter3, cShiftQ);
				W3(binaryWriter3, cShiftHold);
				binaryWriter3.Write(cShiftReach);
				binaryWriter3.Write(cShiftGap);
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
				cSoft.RecordState(binaryWriter3);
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

	/// <summary>
	/// The whole breast gives way to a body pressed into it: it moves out
	/// of the body's way as one (SbVolumeCage.MoveShare), each point no
	/// further than the tissue under it and its distance from the rim allow
	/// (ShiftMove) - the front moves whole, the root stays on the chest -
	/// and the dent (SoftStep) takes what is left.
	/// The move is read off the breast as its motion alone left it, before
	/// the move is added: how deep the body stands in the skin there along
	/// the skin's normal (SbSurfaceSet.LineNeed on the shell's samples, the
	/// bodies' surfaces and the scene's objects). Nothing of the move comes
	/// back into the depth that is read, so a body standing still asks for
	/// a move standing still, at any frame rate. Read off the breast as
	/// moved, the move would take the breast out of the body, lose its
	/// reason, drop the breast back in and start again: a breast shaking
	/// against a still hand. A body lying under the skin is taken by the
	/// skin it lies nearest to (OwnSkin): the side it came in through gives
	/// way, the far side and the nipple leave it alone.
	/// The move is added to the shape shown (render), so the dent, the
	/// skin and every reader of the breast's shape get it; the motion
	/// itself (the cage) never feels the touch. Under the move the breast
	/// keeps its volume (ShiftKeepVolume): pressed toward the chest it
	/// spreads out across it, it does not sink into it.
	/// </summary>
	private void ContactShift(float dt)
	{
		bool flag = ContactBits != 0 && shell != null && sampleStarts != null && (cSurfaceOn || cObjOn);
		cShiftBodyVWas = cShiftBodyV;
		cShiftBodyV = default(SbV3);
		cShiftPassWas = cShiftPass;
		cShiftPass = false;
		if (flag)
		{
			ShiftShares();
			OwnSkin();
		}
		else
		{
			cOwn.Clear();
		}
		SbV3 target = (flag ? ShiftTarget() : default(SbV3));
		if (!cShiftLive && !(target.Sqr > 0f))
		{
			cShiftReach = 0f;
			cShiftGap = 0f;
			ContactShiftMm = 0f;
			return;
		}
		ShiftFollow(target, dt);
		SbV3 q = cShiftQ;
		cShiftGap = (float)Math.Sqrt((target - q).Sqr);
		cShiftReach = (float)Math.Sqrt(Math.Max(target.Sqr, q.Sqr));
		ContactShiftMm = (float)Math.Sqrt(q.Sqr) * 1000f;
		if (!(q.Sqr > 0f))
		{
			return;
		}
		SbVolumeCore core = Core;
		ShiftRooms();
		int num = cShiftU.Length;
		if (render.Length != num || core.Rest.Length != num)
		{
			return;
		}
		SbV3 origin = V(Frame.Origin / Frame.Units);
		SbV3 along = V(Frame.AxisZ);
		SbV3 lean = V(Frame.AxisZ + Frame.AxisX * Frame.LeanX + Frame.AxisY * Frame.LeanY);
		ShiftSquashFields(q, origin, along, lean);
		float num2 = ShiftMove(q, 0f, origin, along, lean);
		if (ShiftKeepVolume > 0f)
		{
			double num3 = core.VolumeOf(render, null);
			if (Math.Abs(num3) > 1E-12)
			{
				num2 = ShiftSpread(q, origin, along, lean, num3, num2);
			}
		}
		for (int i = 0; i < num; i++)
		{
			render[i] += cShiftU[i];
		}
		cShiftReach = Math.Max(cShiftReach, num2);
		if (flag)
		{
			// The soft layer meets the breast as moved.
			OwnSkin();
		}
	}

	/// <summary>
	/// Every node's move for the whole-breast move q with the spread s on
	/// top (cShiftU; returns the largest): its share of both (MoveShare),
	/// and no more than ShiftRoomShare of the room its surface point has
	/// (cShiftRoom), which it nears evenly. The front of the breast moves
	/// whole; toward the chest and the rim the skin has less and less
	/// tissue under it and moves less and less, so no skin is taken behind
	/// the chest or bunched up at the root, however far a body pushes.
	/// </summary>
	private float ShiftMove(SbV3 q, float s, SbV3 origin, SbV3 along, SbV3 lean)
	{
		SbVolumeCore core = Core;
		float[] share = cage.MoveShare;
		float[] room = cShiftRoom;
		SbV3[] u = cShiftU;
		int surf = room.Length;
		float num = 0f;
		for (int i = 0; i < surf; i++)
		{
			int top = 2 * surf + i;
			float keep = 0f;
			if (share[top] > 0f && room[i] > 0f)
			{
				SbV3 sbV = ShiftAt(core, top, q, s, origin, along, lean) * share[top];
				// x / (1 + x^4)^(1/4): x while small, never past 1.
				double num2 = Math.Sqrt(sbV.Sqr) / (double)(ShiftRoomShare * room[i]);
				keep = (float)(1.0 / Math.Sqrt(Math.Sqrt(1.0 + num2 * num2 * num2 * num2)));
			}
			for (int j = 0; j < 3; j++)
			{
				int num3 = j * surf + i;
				float num4 = share[num3] * keep;
				SbV3 sbV2 = ((num4 > 0f) ? (ShiftAt(core, num3, q, s, origin, along, lean) * num4) : default(SbV3));
				u[num3] = sbV2;
				num = Math.Max(num, sbV2.Sqr);
			}
		}
		return (float)Math.Sqrt(num);
	}

	/// <summary>A cage node's move before its share: the whole move q, less
	/// the flattening's pull-back (ShiftSquashFields), with the spread s
	/// on top.</summary>
	private SbV3 ShiftAt(SbVolumeCore core, int n, SbV3 q, float s, SbV3 origin, SbV3 along, SbV3 lean)
	{
		if (cShiftSqA > 0f)
		{
			return q - cShiftSqD[n] * cShiftSqA + cShiftSp[n] * s;
		}
		return q + core.SpreadOf(n, origin, along, lean) * s;
	}

	/// <summary>
	/// The flattening of this frame (Contact > Flattens, ShiftFlatShare
	/// sigma): along the press m (cShiftSqDir) each node lies a share xi of
	/// the way from the far end of the breast (0: the furthest node, the
	/// chest or the far flank) to the pressed side (1: the soft centre of
	/// the nearest moving nodes). It moves the whole move less
	/// A (1 - xi²) along m, A = sigma x the move along m, bent over past
	/// a fifth of the breast's length so no cell turns inside out: the
	/// pressed side moves whole (the dent under the body is unchanged), the
	/// far side least. The spread that gives the volume back goes, by
	/// sigma, across the press near the body (2 xi x the node's distance
	/// from the press's axis, little of it toward the nipple:
	/// ShiftFlatForward) instead of out from the breast's axis, and none of
	/// it back along the press. None while the breast swings out past its
	/// rest, so the shape follows the move's own spring.
	/// </summary>
	private void ShiftSquashFields(SbV3 q, SbV3 origin, SbV3 along, SbV3 lean)
	{
		cShiftSqA = 0f;
		float sigma = Math.Min(1f, ShiftFlatShare);
		SbV3 m = cShiftSqDir;
		if (!(sigma > 0f) || !(m.Sqr > 0.25f))
		{
			return;
		}
		float qm = SbV3.Dot(q, m);
		if (!(qm > 0f))
		{
			return;
		}
		SbVolumeCore core = Core;
		SbV3[] rest = core.Rest;
		float[] share = cage.MoveShare;
		int n = rest.Length;
		if (share == null || share.Length != n)
		{
			return;
		}
		if (cShiftSqD == null || cShiftSqD.Length != n)
		{
			cShiftSqD = new SbV3[n];
			cShiftSp = new SbV3[n];
		}
		float aFar = float.MinValue;
		float aMin = float.MaxValue;
		for (int i = 0; i < n; i++)
		{
			float a = SbV3.Dot(rest[i], m);
			if (a > aFar)
			{
				aFar = a;
			}
			if (share[i] > 0f && a < aMin)
			{
				aMin = a;
			}
		}
		float tiny = 0.0001f / Math.Max(1E-06f, Frame.Units);
		float span = aFar - aMin;
		if (!(span > tiny))
		{
			return;
		}
		// The pressed side: the soft centre of the nearest moving nodes.
		float tau = 0.05f * span;
		SbV3 c = default(SbV3);
		double cw = 0.0;
		for (int j = 0; j < n; j++)
		{
			if (share[j] > 0f)
			{
				float w = share[j] * (float)Math.Exp((0f - (SbV3.Dot(rest[j], m) - aMin)) / tau);
				c += rest[j] * w;
				cw += w;
			}
		}
		if (!(cw > 0.0))
		{
			return;
		}
		c *= (float)(1.0 / cw);
		float len = aFar - SbV3.Dot(c, m);
		if (!(len > tiny))
		{
			return;
		}
		float amount = sigma * qm;
		float knee = 0.2f * len;
		// The spread's new shape comes in over the first twentieth of the
		// breast's length of the move, so it takes over from the plain
		// spread without a step as a move starts or swings back past rest.
		float ramp = 0.05f * len;
		float sig = ((qm < ramp) ? (sigma * qm / ramp) : sigma);
		if (amount > knee)
		{
			amount = knee + knee * (float)Math.Tanh((amount - knee) / knee);
		}
		// The breast's axis across the press: the bulge keeps
		// ShiftFlatForward of its part along it.
		SbV3 zc = along - m * SbV3.Dot(along, m);
		float z2 = zc.Sqr;
		SbV3 zh = ((z2 > 1E-08f) ? (zc * (1f / (float)Math.Sqrt(z2))) : default(SbV3));
		bool[] pinned = core.Pinned;
		for (int k = 0; k < n; k++)
		{
			float xi = (aFar - SbV3.Dot(rest[k], m)) / len;
			xi = ((xi < 0f) ? 0f : ((xi > 1f) ? 1f : xi));
			cShiftSqD[k] = m * (1f - xi * xi);
			if (pinned != null && k < pinned.Length && pinned[k])
			{
				cShiftSp[k] = default(SbV3);
				continue;
			}
			SbV3 spread = core.SpreadOf(k, origin, along, lean);
			SbV3 w2 = rest[k] - c;
			w2 -= m * SbV3.Dot(w2, m);
			if (z2 > 1E-08f)
			{
				w2 -= zh * ((1f - ShiftFlatForward) * z2 * SbV3.Dot(w2, zh));
			}
			cShiftSp[k] = (spread - m * (sig * SbV3.Dot(spread, m))) * (1f - sig) + w2 * (2f * xi * sig);
		}
		cShiftSqA = amount;
	}

	/// <summary>
	/// The move alone changes the breast's volume: toward the chest it
	/// flattens the breast into it. The breast is spread out across its
	/// axis (or drawn in, when the move pulls it out) until it holds what
	/// it held before the move (before) - the root of its volume in the
	/// spread, by the secant rule, a few steps. cShiftU is left as the move
	/// with that spread on top; returns its largest (far = the move's
	/// alone).
	/// </summary>
	private float ShiftSpread(SbV3 q, SbV3 origin, SbV3 along, SbV3 lean, double before, float far)
	{
		SbVolumeCore core = Core;
		double num = core.VolumeOf(render, cShiftU) - before;
		if (!(Math.Abs(num) > 1E-06 * Math.Abs(before)))
		{
			return far;
		}
		float num2 = 0f;
		float num3 = ((num < 0.0 == before > 0.0) ? 0.05f : (-0.05f));
		ShiftMove(q, num3, origin, along, lean);
		double num4 = core.VolumeOf(render, cShiftU) - before;
		for (int i = 0; i < 4; i++)
		{
			double num5 = num4 - num;
			if (!(Math.Abs(num5) > 1E-15 * Math.Abs(before)))
			{
				break;
			}
			float num6 = (float)((double)num3 - num4 * (double)(num3 - num2) / num5);
			num6 = Math.Max(-0.5f * ShiftSpreadMax, Math.Min(ShiftSpreadMax, num6));
			if (num6 == num3)
			{
				break;
			}
			num2 = num3;
			num = num4;
			num3 = num6;
			ShiftMove(q, num3, origin, along, lean);
			num4 = core.VolumeOf(render, cShiftU) - before;
		}
		return ShiftMove(q, num3 * Math.Min(1f, ShiftKeepVolume), origin, along, lean);
	}

	/// <summary>
	/// The room of each of the cage's surface points (cShiftRoom), once:
	/// its distance from the fan the rim spans from its middle - the rim
	/// itself and the chest under the breast - in the breast's true shape
	/// (the cage's own frame leans with the breast). None on the rim.
	/// </summary>
	private void ShiftRooms()
	{
		int surf = cage.SurfaceCount;
		if (cShiftRoom != null && cShiftRoom.Length == surf && cShiftU.Length == local.Length)
		{
			return;
		}
		cShiftU = new SbV3[local.Length];
		cShiftRoom = new float[surf];
		SbV3[] array = new SbV3[surf];
		for (int i = 0; i < surf; i++)
		{
			SbV3 sbV = local[2 * surf + i];
			array[i] = new SbV3(sbV.x + Frame.LeanX * sbV.z, sbV.y + Frame.LeanY * sbV.z, sbV.z);
		}
		int rim = cage.RimStart;
		int num = surf - rim;
		SbV3 mid = default(SbV3);
		for (int j = rim; j < surf; j++)
		{
			mid += array[j] * (1f / (float)num);
		}
		for (int k = 0; k < rim; k++)
		{
			float num2 = float.MaxValue;
			for (int l = 0; l < num; l++)
			{
				SbV3 sbV2 = array[k] - SbContactSoft.ClosestOnTri(array[k], mid, array[rim + l], array[rim + (l + 1) % num]);
				num2 = Math.Min(num2, sbV2.Sqr);
			}
			cShiftRoom[k] = (float)Math.Sqrt(num2);
		}
	}

	/// <summary>Each shell sample's share of the breast's move (MoveShare
	/// through its nodes) and the breast's depth, once.</summary>
	private void ShiftShares()
	{
		int count = shell.Count;
		if (cShiftPhi != null && cShiftPhi.Length == count)
		{
			return;
		}
		float[] share = cage.MoveShare;
		cShiftPhi = new float[count];
		for (int i = 0; i < count; i++)
		{
			float num = 0f;
			for (int j = sampleStarts[i]; j < sampleStarts[i + 1]; j++)
			{
				num += sampleWeights[j] * share[sampleIds[j]];
			}
			cShiftPhi[i] = num;
		}
		float num3 = float.MaxValue;
		float num4 = float.MinValue;
		for (int k = 0; k < local.Length; k++)
		{
			num3 = Math.Min(num3, local[k].z);
			num4 = Math.Max(num4, local[k].z);
		}
		cShiftSpan = Math.Max(0f, num4 - num3);
	}

	/// <summary>The breast's skin as the shape shown has it now, for the
	/// bodies under it to be told whose they are (cOwn): the shell's
	/// samples that move with the breast.</summary>
	private void OwnSkin()
	{
		float units = Frame.Units;
		int count = shell.Count;
		cOwn.Begin(count, units);
		for (int i = 0; i < count; i++)
		{
			if (cShiftPhi[i] >= OwnShareMin)
			{
				cOwn.Add(V(shell.T[i] + SampleQ(i, render) * units));
			}
		}
	}

	/// <summary>
	/// The move the touching bodies ask of the breast now (its units, world
	/// axes). Every shell sample a body stands in wants out along its
	/// normal by that depth less the dent the skin keeps (ShiftKeepM); one
	/// move for the whole breast is fitted to them by least squares, each
	/// sample weighing its area x its depth, so a press from one side moves
	/// the breast away from it and a squeeze from both sides moves nothing.
	/// The share of it the breast takes grows with the pressed area: a palm
	/// moves the breast, a fingertip dents it (SoftForceA0Cm2, Touch > Moves
	/// away, Contact > Moves as a whole; Bend 0 leaves the dent alone). Another
	/// character's soft breast is met halfway (its triangles' share).
	/// </summary>
	private SbV3 ShiftTarget()
	{
		float units = Frame.Units;
		int count = shell.Count;
		SbSkinRegion region = shell.Region;
		SbVolumeCore core = Core;
		float num5 = SbMain.BendAmount;
		if (!(num5 > 0f) || !(cShiftSpan > 0f))
		{
			return default(SbV3);
		}
		float faceZero = SbContactSoft.FaceZero;
		float faceFull = SbContactSoft.FaceFull;
		float num6 = (cSurfaceOn ? cSurface.LineDepth(units) : 0f);
		float num7 = (cObjOn ? cObjSurface.LineDepth(units) : 0f);
		float num8 = ShiftKeepM * units;
		float num9 = 0.002f * units;
		SbV3 bodyV = default(SbV3);
		double bodyW = 0.0;
		double num10 = 0.0;
		double num11 = 0.0;
		double num12 = 0.0;
		double num13 = 0.0;
		double num14 = 0.0;
		double num15 = 0.0;
		double num16 = 0.0;
		double num17 = 0.0;
		double num18 = 0.0;
		double num19 = 0.0;
		for (int l = 0; l < count; l++)
		{
			float num20 = cShiftPhi[l];
			if (!(num20 > 0.02f))
			{
				continue;
			}
			SbV3 p = V(shell.T[l] + SampleQ(l, render) * units);
			SbV3 n = V(SampleNormal(region, l));
			float num21 = 0f;
			SbV3 speed = default(SbV3);
			if (cSurfaceOn && cSurface.LineNeed(p, n, num6, units, faceZero, faceFull, out var need, out var _, null, cOwn))
			{
				int needTri = cSurface.NeedTriangle;
				float num22 = ((needTri >= 0 && needTri < cSurface.TShare.Length) ? cSurface.TShare[needTri] : 1f);
				num21 = need * ((num22 > 0f && num22 < 1f) ? num22 : 1f);
				speed = cSurface.VelocityOf(needTri);
				if (cSurface.NeedGate < 0.999f)
				{
					cShiftPass = true;
				}
			}
			if (cObjOn && cObjSurface.LineNeed(p, n, num7, units, faceZero, faceFull, out var need2, out var _, null, cOwn) && need2 > num21)
			{
				num21 = need2;
				speed = cObjSurface.VelocityOf(cObjSurface.NeedTriangle);
				if (cObjSurface.NeedGate < 0.999f)
				{
					cShiftPass = true;
				}
			}
			if (!(num21 > 0f))
			{
				continue;
			}
			float num23 = ((shell.PArea != null && l < shell.PArea.Length) ? shell.PArea[l] : 0f);
			if (!(num23 > 0f))
			{
				continue;
			}
			float num24 = num21 / num9;
			num24 = ((num24 >= 1f) ? 1f : (num24 * num24 * (3f - 2f * num24)));
			num19 += (double)(num23 * num24);
			float num25 = num21 - num8 * (float)Math.Tanh(num21 / num8);
			double num26 = (double)num23 * (double)num21 * (double)num20;
			double num27 = num26 * (double)num20;
			bodyV += speed * (float)num26;
			bodyW += num26;
			num10 += num27 * (double)n.x * (double)n.x;
			num11 += num27 * (double)n.x * (double)n.y;
			num12 += num27 * (double)n.x * (double)n.z;
			num13 += num27 * (double)n.y * (double)n.y;
			num14 += num27 * (double)n.y * (double)n.z;
			num15 += num27 * (double)n.z * (double)n.z;
			num16 -= num26 * (double)num25 * (double)n.x;
			num17 -= num26 * (double)num25 * (double)n.y;
			num18 -= num26 * (double)num25 * (double)n.z;
		}
		double num28 = num10 + num13 + num15;
		if (!(num19 > 0.0) || !(num28 > 0.0))
		{
			return default(SbV3);
		}
		double num29 = (double)(SoftForceA0Cm2 * 0.0001f * units * units) * Math.Pow(4.0, (50f - cYield) / 50f) / (double)num5;
		double num30 = num19 / (num19 + num29);
		double num31 = (double)ShiftRidge * num28 / 3.0;
		num10 += num31;
		num13 += num31;
		num15 += num31;
		double num32 = num13 * num15 - num14 * num14;
		double num33 = num12 * num14 - num11 * num15;
		double num34 = num11 * num14 - num12 * num13;
		double num35 = num10 * num32 + num11 * num33 + num12 * num34;
		if (!(Math.Abs(num35) > 1E-30))
		{
			return default(SbV3);
		}
		if (bodyW > 0.0)
		{
			// The pressing bodies' speed where they press, less the
			// breast's own with its chest.
			SbV3 own = default(SbV3);
			SbV3[] targetVelocity = core.TargetVelocity;
			for (int m = 0; m < targetVelocity.Length; m++)
			{
				own += targetVelocity[m];
			}
			cShiftBodyV = bodyV * (float)(1.0 / (bodyW * (double)units)) - own * (1f / (float)Math.Max(1, targetVelocity.Length));
		}
		double num36 = 1.0 / num35;
		double num37 = (num32 * num16 + num33 * num17 + num34 * num18) * num36;
		double num38 = (num33 * num16 + (num10 * num15 - num12 * num12) * num17 + (num11 * num12 - num10 * num14) * num18) * num36;
		double num39 = (num34 * num16 + (num11 * num12 - num10 * num14) * num17 + (num10 * num13 - num11 * num11) * num18) * num36;
		SbV3 sbV = new SbV3((float)(num37 * num30), (float)(num38 * num30), (float)(num39 * num30)) * (1f / units);
		float num40 = (float)Math.Sqrt(sbV.Sqr);
		float num41 = 0.5f * ShiftSpanMax * cShiftSpan;
		if (num40 > num41 && num41 > 0f)
		{
			sbV *= (num41 + num41 * (float)Math.Tanh((num40 - num41) / num41)) / num40;
		}
		return sbV;
	}

	/// <summary>
	/// The move as a weight on the breast's own spring, on the game's time,
	/// the same at any frame rate: it goes back to none at the breast's own
	/// rate (its first mode) with its own damping (OwnZeta; Contact >
	/// Bounce: straight back at 0, its own at the standard 0.4, a third of
	/// it at 1; never below ShiftZetaMin) - the pace and the wobble its own
	/// motion has, whatever Contact > Spring back says (that one paces the
	/// skin's dent). Each step is that spring's exact course over the
	/// frame's time (Spring). The bodies hold it out: the hold follows what
	/// they ask, Follows a hand x ShiftFollowHz a second and never more than
	/// ShiftLagM behind, and lets go at once. A move short of the hold is
	/// put on it and keeps no speed into the body - it takes the body's own
	/// speed along the hold, as much as carries it ShiftThrowM on (a slap
	/// sends the breast on, past the hand, and it comes back onto it); a
	/// move further out is free. A hold let go as a body passed through
	/// (ShiftPassed) comes back calm (ShiftCalmZeta).
	/// </summary>
	private void ShiftFollow(SbV3 target, float dt)
	{
		if (cPoseOk)
		{
			Quaternion quaternion = cPoseR * Quaternion.Inverse(cPoseRp);
			cShiftQ = V(quaternion * U(cShiftQ));
			cShiftV = V(quaternion * U(cShiftV));
			cShiftHold = V(quaternion * U(cShiftHold));
			cShiftSqDir = V(quaternion * U(cShiftSqDir));
		}
		// No further in one step than the dent and the swing go (SbClock.Longest).
		float num = Math.Min(Math.Max(0f, dt), SbClock.Longest);
		float num2 = ((Core.ModalOmega > 1f) ? Core.ModalOmega : ((float)Math.PI * 6f));
		float zeta = SbMain.BounceZeta(OwnZeta(num2));
		if (cShiftCalm && zeta < ShiftCalmZeta)
		{
			zeta = Math.Min(1f, ShiftCalmZeta);
		}
		Spring(ref cShiftQ.x, ref cShiftV.x, num2, zeta, num);
		Spring(ref cShiftQ.y, ref cShiftV.y, num2, zeta, num);
		Spring(ref cShiftQ.z, ref cShiftV.z, num2, zeta, num);
		float held = (float)Math.Sqrt(cShiftHold.Sqr);
		SbV3 heldDir = ((held > 1E-07f) ? (cShiftHold * (1f / held)) : default(SbV3));
		float num3 = (float)Math.Sqrt(target.Sqr);
		if (num3 > 1E-07f)
		{
			SbV3 sbV = target * (1f / num3);
			float num4 = Math.Max(0f, SbV3.Dot(cShiftHold, sbV));
			if (num4 < num3)
			{
				num4 += (num3 - num4) * (1f - (float)Math.Exp((0f - num) * ShiftFollowHz * SbMain.ContactGiveWay));
				num4 = Math.Max(num4, num3 - ShiftLagM);
			}
			else
			{
				num4 = num3;
			}
			cShiftHold = sbV * num4;
			ShiftPassed(held, Math.Max(0f, SbV3.Dot(cShiftHold, heldDir)), num);
			// The flattening's way turns toward the press at the hold's pace,
			// by the angle between them: the angle left falls by the same
			// share in the same time at any frame rate, and a press from the
			// other side turns it round too (a straight blend of the two ways
			// stands still for an opposite press above 58 fps and flips in
			// one frame below).
			if (!(cShiftSqDir.Sqr > 0.25f))
			{
				cShiftSqDir = sbV;
			}
			else
			{
				float cosTurn = SbV3.Dot(cShiftSqDir, sbV) / (float)Math.Sqrt(cShiftSqDir.Sqr);
				cosTurn = ((cosTurn > 1f) ? 1f : ((cosTurn < -1f) ? (-1f) : cosTurn));
				float turn = (float)Math.Acos(cosTurn) * (1f - (float)Math.Exp((0f - num) * ShiftFollowHz * SbMain.ContactGiveWay));
				cShiftSqDir = TurnToward(cShiftSqDir * (1f / (float)Math.Sqrt(cShiftSqDir.Sqr)), sbV, turn);
			}
			float num5 = SbV3.Dot(cShiftQ, sbV);
			if (num5 < num4)
			{
				cShiftQ += sbV * (num4 - num5);
				float num6 = SbV3.Dot(cShiftBodyV, sbV);
				num6 = ((num6 > 0f && cShiftBodyV.Sqr < ShiftSnapSpeed * ShiftSnapSpeed) ? Math.Min(num6, Math.Min(ShiftPushSpeed, num2 * ShiftThrowM)) : 0f);
				float num7 = SbV3.Dot(cShiftV, sbV);
				if (num7 < num6)
				{
					cShiftV += sbV * (num6 - num7);
				}
			}
			cShiftLive = true;
			return;
		}
		ShiftPassed(held, 0f, num);
		cShiftHold = default(SbV3);
		// At rest again: under 0.01 mm and 0.1 mm a second.
		if (cShiftQ.Sqr < 1E-10f && cShiftV.Sqr < 1E-08f)
		{
			cShiftQ = default(SbV3);
			cShiftV = default(SbV3);
			cShiftSqDir = default(SbV3);
			cShiftLive = false;
			cShiftCalm = false;
		}
	}

	/// <summary>Whether the hold, held before and kept now along its old
	/// way, let go as a body passed through: a body the move held was past
	/// where the skin lets it through (cShiftPass) and the hold dropped by
	/// more than the bodies' own speed (1.5 x it, with 5 cm a second to
	/// spare) took it back. A new press short of passing takes the calm
	/// off.</summary>
	private void ShiftPassed(float held, float kept, float dt)
	{
		if (!(kept < held))
		{
			if (kept > held && !cShiftPass)
			{
				cShiftCalm = false;
			}
			return;
		}
		if (!(dt > 0f) || (!cShiftPass && !cShiftPassWas))
		{
			return;
		}
		float num = Math.Max((float)Math.Sqrt(cShiftBodyV.Sqr), (float)Math.Sqrt(cShiftBodyVWas.Sqr));
		if (held - kept > (1.5f * num + 0.05f) * dt)
		{
			cShiftCalm = true;
		}
	}

	/// <summary>The damping ratio the breast's own motion dies out with at
	/// the rate w (its first mode): its decay a second and its drag over
	/// twice that rate, no less than ShiftZetaMin.</summary>
	private float OwnZeta(float w)
	{
		SbVolumeCore core = Core;
		float num = ((core.ModalDecayRate >= 0f) ? core.ModalDecayRate : (2f * w * core.ModalDamping)) + Math.Max(0f, core.Drag);
		return Math.Max(ShiftZetaMin, Math.Min(1f, num / (2f * w)));
	}

	/// <summary>A damped spring's exact course toward 0 over dt: x'' + 2
	/// zeta w x' + w² x = 0 from (x, v), whatever dt is (zeta 1 and above:
	/// straight back, critically damped).</summary>
	private static void Spring(ref float x, ref float v, float w, float zeta, float dt)
	{
		if (!(dt > 0f) || !(w > 0f))
		{
			return;
		}
		if (zeta < 0.999f)
		{
			float num = w * (float)Math.Sqrt(1f - zeta * zeta);
			float num2 = (float)Math.Exp((0f - zeta) * w * dt);
			float num3 = (float)Math.Cos(num * dt);
			float num4 = (float)Math.Sin(num * dt);
			float num5 = num2 * (x * num3 + (v + zeta * w * x) / num * num4);
			float num6 = num2 * (v * num3 - (zeta * w * v + w * w * x) / num * num4);
			x = num5;
			v = num6;
			return;
		}
		float num7 = (float)Math.Exp((0f - w) * dt);
		float num8 = v + w * x;
		float num9 = num7 * (x + num8 * dt);
		float num10 = num7 * (v - w * num8 * dt);
		x = num9;
		v = num10;
	}

	private void SoftSurface(SbCapsuleSnapshot caps)
	{
		float units = Frame.Units;
		int count = shell.Count;
		if (cRest.Length < count)
		{
			cRest = new SbV3[count];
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
		float armPass = SbMain.BreastPass(cPar.ArmPass);
		// The move out of a body's way is read off the breast as it stands
		// without that move (ContactShift): the bodies kept reach that far
		// past the breast as shown.
		float num = Mathf.Max(0.04f, SbSurfaceSet.EntryM * armPass) + cShiftReach;
		float num2 = Mathf.Max(num, SbSurfaceSet.ArmFrontM(armPass) + cShiftReach);
		float num3 = num * units;
		cHandBox[0] = V(vector - new Vector3(num3, num3, num3));
		cHandBox[1] = V(vector2 + new Vector3(num3, num3, num3));
		float num4 = num2 * units;
		cSurfaceReach = num4;
		vector -= new Vector3(num4, num4, num4);
		vector2 += new Vector3(num4, num4, num4);
		long timestamp = Stopwatch.GetTimestamp();
		cSurface.Cp = cPar;
		cSurface.Breast = true;
		cSurface.Begin();
		SbSurfaceSnapshot surfaces = caps.Surfaces;
		cSurface.Receiver(cShown, count, 0.03f * units, num2 * units, num * units);
		for (int j = 0; j < surfaces.Frames.Count; j++)
		{
			SbContactSurfaceRig.Fill(surfaces.Frames[j], cSurface, vector, vector2, surfaces.Own[j] ? SbSurfaceSnapshot.BreastOwn : SbSurfaceSnapshot.BreastOther, null, cHandBox);
		}
		if (cPar.Objects >= 0.5f)
		{
			// Filled in turn: the main thread reads the box published while
			// the other one is filled (SbObjectScene.BreastBounds).
			objectBoxAt ^= 1;
			SbObjectBox box = objectBoxes[objectBoxAt];
			box.Lo = V(vector);
			box.Hi = V(vector2);
			ObjectBox = box;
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
				cObjSurface.Breast = true;
				cObjSurface.Begin();
				cObjSurface.Receiver(cShown, count, 0.03f * units, num4 + num6, num * units);
				num5 = SbObjectFill.Fill(surfaces.Objects, cObjSurface, V(p), V(p2), surfaces.Receiver, null, armPass, units, cObj);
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

	/// <summary>Contact is off for this breast (Contact or its Breast
	/// contact switch) - the fine contact lets go at once, so no dent stays
	/// coupled into the motion.</summary>
	private void ContactRelease()
	{
		if (!cSoftActive && !cSoftDirty && cColCount == 0)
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
			cSoftQuiet = 0;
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
			cSoftChange = float.MaxValue;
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
		if (SoftAsleep())
		{
			cSoftActive = false;
			cSoftChange = 0f;
			SoftClear();
			cResidualOn = cTouchedCount > 0;
			ContactImprintMaxMm = cSoft.MaxDispMm;
			ContactSolveMs = (float)((double)(Stopwatch.GetTimestamp() - timestamp) * 1000.0 / (double)Stopwatch.Frequency);
			lock (SoftStatLock)
			{
				SoftSleptSolves++;
			}
			return;
		}
		cSoft.Cp = cPar;
		cSoft.Objects = (cObjOn ? cObjSurface : null);
		cSoft.Own = cOwn;
		SbAllocProbe.Span partAt = SbAllocProbe.Open();
		cSoft.Rec = SoftRecordDir != null || cRec != null;
		bool flag2 = cSoft.Step(cSolidS, cSolidN, cSolidHave, cSurfaceOn ? cSurface : null, units, dt, cSoftD, cSoftPush, cSoftOn, cCol, cColCount, cColKey);
		SbAllocProbe.Close(SbAllocProbe.Soft, partAt);
		SoftChange();
		if (partAt.Mem >= 0)
		{
			lock (SoftStatLock)
			{
				for (int st = 0; st < 9; st++)
				{
					SoftStageSum[st] += cSoft.StageMs[st];
				}
				SoftStageSum[9] += cSoft.CoarseMs;
				SoftStageSum[10] += cSoft.FineMs;
				SoftStageSum[11] += cSoft.SlideMs;
				for (int st = 0; st < 9; st++)
				{
					SoftStageSum[12 + st] += cSoft.SubMs[st];
					SoftStageSum[21 + st] += cSoft.FineStageMs[st];
				}
			}
		}
		if (cRec != null)
		{
			SoftRecordFrame(sbContactSkin, num12, units, dt, after: true, flag2);
		}
		cSoftQuiet = (flag2 ? 0 : Math.Min(cSoftQuiet + 1, SoftQuietSolves));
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
		lock (SoftStatLock)
		{
			SoftRunSolves++;
			SoftRunMs += ContactSolveMs;
		}
	}

	/// <summary>The largest change of the soft contact's dent or fine push
	/// from its solve before, into cSoftChange (ContactSettled); this solve
	/// is kept for the next.</summary>
	private void SoftChange()
	{
		float num = 0f;
		if (cSoftDLast.Length != cSoftD.Length)
		{
			cSoftDLast = new SbV3[cSoftD.Length];
			num = float.MaxValue;
		}
		if (cSoftPushLast.Length != cSoftPush.Length)
		{
			cSoftPushLast = new SbV3[cSoftPush.Length];
			num = float.MaxValue;
		}
		for (int i = 0; i < cSoftD.Length; i++)
		{
			SbV3 sbV = cSoftD[i];
			num = Math.Max(num, (sbV - cSoftDLast[i]).Sqr);
			cSoftDLast[i] = sbV;
		}
		for (int j = 0; j < cSoftPush.Length; j++)
		{
			SbV3 sbV2 = ((j < cSoftOn.Length && cSoftOn[j]) ? cSoftPush[j] : default(SbV3));
			num = Math.Max(num, (sbV2 - cSoftPushLast[j]).Sqr);
			cSoftPushLast[j] = sbV2;
		}
		cSoftChange = ((num >= float.MaxValue) ? float.MaxValue : ((float)Math.Sqrt(num)));
	}

	/// <summary>
	/// The soft contact may skip this solve: the last SoftQuietSolves
	/// solves had nothing to do (no dent, push, grip, rise or rebound left -
	/// <see cref="SbContactSoft.Step"/> returned false), and nothing can
	/// touch the breast now - no body surface or scene object came near it
	/// (SoftSurface keeps only triangles near the breast) and no hand
	/// collider reaches its hand box. Such a solve would only find nothing
	/// again; its state is at rest and waits as it is. The first solve with
	/// something near runs as always. Not while recording.
	/// </summary>
	private bool SoftAsleep()
	{
		if (cSoftQuiet < SoftQuietSolves || cSurfaceOn || cObjOn || SoftRecordDir != null || cRec != null)
		{
			return false;
		}
		return !SoftCollidersNear();
	}

	/// <summary>Whether a hand collider of this frame comes near the breast:
	/// the box around its four points, grown by its radius and 2 cm, meets
	/// the breast's hand box (the breast's bounds grown by the reach a hand
	/// is looked for in).</summary>
	private bool SoftCollidersNear()
	{
		if (cColCount <= 0)
		{
			return false;
		}
		SbV3 lo = cHandBox[0];
		SbV3 hi = cHandBox[1];
		if (!(lo.x <= hi.x) || !(lo.y <= hi.y) || !(lo.z <= hi.z))
		{
			return true;
		}
		float margin = 0.02f * Frame.Units;
		for (int i = 0; i < cColCount; i++)
		{
			int b = 14 * i;
			if (b + 13 >= cCol.Length)
			{
				return true;
			}
			float r = cCol[b + 13] + margin;
			float x0 = float.MaxValue, y0 = float.MaxValue, z0 = float.MaxValue;
			float x1 = float.MinValue, y1 = float.MinValue, z1 = float.MinValue;
			for (int j = 0; j < 4; j++)
			{
				float x = cCol[b + 1 + 3 * j];
				float y = cCol[b + 2 + 3 * j];
				float z = cCol[b + 3 + 3 * j];
				if (x < x0) x0 = x;
				if (x > x1) x1 = x;
				if (y < y0) y0 = y;
				if (y > y1) y1 = y;
				if (z < z0) z0 = z;
				if (z > z1) z1 = z;
			}
			if (!(x1 + r < lo.x || x0 - r > hi.x || y1 + r < lo.y || y0 - r > hi.y || z1 + r < lo.z || z0 - r > hi.z))
			{
				return true;
			}
		}
		return false;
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

	private static Vector3 Inv3(ref Matrix4x4 m, SbV3 d)
	{
		return new Vector3(m.m00 * d.x + m.m01 * d.y + m.m02 * d.z, m.m10 * d.x + m.m11 * d.y + m.m12 * d.z, m.m20 * d.x + m.m21 * d.y + m.m22 * d.z);
	}

	private void BuildContactRows(int rows)
	{
		cRegionOf = new int[rows];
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
		SbContactSkin sbContactSkin = null;
		for (int n = 0; n < 2; n++)
		{
			SbSkinRegion sbSkinRegion2 = ((n == 0) ? cRegionA : cRegionB);
			if (sbSkinRegion2 != null && sbSkinRegion2.VertIdx != null && sbSkinRegion2.ContactWeldOf != null)
			{
				sbContactSkin = SbContactSkin.Join(sbContactSkin, sbSkinRegion2.ContactSkin);
			}
		}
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
}
