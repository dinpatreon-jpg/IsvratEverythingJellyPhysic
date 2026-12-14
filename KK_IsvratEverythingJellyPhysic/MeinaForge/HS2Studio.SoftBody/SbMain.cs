using System;
using System.Collections.Generic;
using System.IO;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using MeinaForge.Compatibility;
using UnityEngine;

namespace HS2Studio.SoftBody;

public class SbMain : MonoBehaviour
{

	private static ConfigFile _bootConfig;

	private static MeinaForge.MfLog _bootLog;

	private SbConfig Config;

	internal static MeinaForge.MfLog Log;

	internal static bool GloballyEnabled = true;



	internal static ConfigEntry<float> CfgClothReachM;

	/// <summary>The Clothes page's "Through the body" sliders: how garments
	/// keep clear of the moving flesh (SbSkin's cloth floor).</summary>
	internal static ConfigEntry<float> CfgClothOffsetMm;

	internal static ConfigEntry<float> CfgClothGapKept;

	internal static ConfigEntry<float> CfgClothRoomMm;

	internal static ConfigEntry<float> CfgClothRoomShare;

	internal static ConfigEntry<float> CfgClothHeldCm;

	internal static ConfigEntry<float> CfgClothInsideCm;

	/// <summary>Those sliders into the cloth floor, clamped to their ranges.</summary>
	internal static void ApplyClothFit()
	{
		SbSkin.ClothOffsetM = ((CfgClothOffsetMm != null) ? Mathf.Clamp(CfgClothOffsetMm.Value, 0f, 6f) : 0f) * 0.001f;
		SbSkin.ClothFloorKeep = (CfgClothGapKept != null) ? Mathf.Clamp(CfgClothGapKept.Value, 0.5f, 1f) : 0.9f;
		SbSkin.ClothFloorClearM = ((CfgClothRoomMm != null) ? Mathf.Clamp(CfgClothRoomMm.Value, 0f, 10f) : 2f) * 0.001f;
		SbSkin.ClothFloorClearShare = (CfgClothRoomShare != null) ? Mathf.Clamp(CfgClothRoomShare.Value, 0f, 0.5f) : 0.05f;
		SbSkin.ClothFloorBandM = ((CfgClothHeldCm != null) ? Mathf.Clamp(CfgClothHeldCm.Value, 1f, 7f) : 3f) * 0.01f;
		SbSkin.ClothFloorInsideM = ((CfgClothInsideCm != null) ? Mathf.Clamp(CfgClothInsideCm.Value, 0f, 3f) : 1f) * 0.01f;
	}

	internal static ConfigEntry<bool> CfgMeshContact;

	/// <summary>Contact - bodies press each other's flesh. The master switch;
	/// a zone's finest contact (its mesh, own hands included) is that zone's
	/// Soft contact switch. Cached here because the lattice runs on worker
	/// threads.</summary>
	internal static bool MeshContact = false;

	/// <summary>The settings page's "Contact" sliders (every character; mesh
	/// and bones): how the touching bodies - the game's collider capsules -
	/// press the flesh.</summary>
	internal static ConfigEntry<float> CfgContactThickMm;

	internal static ConfigEntry<float> CfgContactDeepCm;

	internal static ConfigEntry<float> CfgContactGiveWay;

	/// <summary>Starts at: where the flesh starts to give way, from the
	/// touching body's surface (signed). The bend: how much the flesh of
	/// the butt, thighs and belly gives way as a whole around a touch, how
	/// far around, how much it comes up around the touch, how it follows.</summary>
	internal static ConfigEntry<float> CfgContactStartMm;

	internal static ConfigEntry<float> CfgBend;

	internal static ConfigEntry<float> CfgBendReachCm;

	internal static ConfigEntry<float> CfgBendBulge;

	internal static ConfigEntry<float> CfgBendBounce;

	internal static ConfigEntry<float> CfgBendSpringHz;

	/// <summary>Contact > Bone guard (SbLowerTissueVolume.BoneGuard).</summary>
	internal static ConfigEntry<float> CfgBoneGuard;

	/// <summary>Same frame: a character whose mesh flesh a body touches is
	/// shown in the frame it is touched in (SbSkin.FinishSameFrameJobs at
	/// the frame's end), not one frame later.</summary>
	internal static ConfigEntry<bool> CfgContactSameFrame;

	/// <summary>The Contact page's breast group (every character, Soft
	/// contact): the dent's width and depth, how far the skin slides along a
	/// body past the dent's limit, how much the dent's wide part follows a
	/// deep press (SbContactSoft), and the whole breast's move: how far, how
	/// much its root gives, how fast it follows and how it swings back
	/// (SbVolume). ApplyContactTune writes them into those classes.</summary>
	internal static ConfigEntry<float> CfgDentWidth;

	internal static ConfigEntry<float> CfgSideSlipMm;

	internal static ConfigEntry<float> CfgDeepFollow;

	internal static ConfigEntry<float> CfgMoveMax;

	internal static ConfigEntry<float> CfgRootGive;

	internal static ConfigEntry<float> CfgSwingCalm;

	internal static ConfigEntry<float> CfgKeepsUpMm;

	internal static ConfigEntry<float> CfgThrownMm;

	internal static ConfigEntry<float> CfgDentsFirstMm;

	internal static ConfigEntry<float> CfgFlattens;

	/// <summary>The Contact page's group for the butt, thighs and belly under
	/// a hard press (SbLowerTissue: SurfaceReachM, BendFollowRate,
	/// BendHoldS, BackStiffenM, GuardIn, GuardSide, LowerDeepScale, and
	/// the swing back, LowerSwingHz and LowerSwingZeta).</summary>
	internal static ConfigEntry<float> CfgLowerReachCm;

	internal static ConfigEntry<float> CfgLowerBendRate;

	internal static ConfigEntry<float> CfgLowerHoldS;

	internal static ConfigEntry<float> CfgLowerBackCm;

	internal static ConfigEntry<float> CfgLowerGuardIn;

	internal static ConfigEntry<float> CfgLowerGuardSide;

	internal static ConfigEntry<float> CfgLowerPass;

	internal static ConfigEntry<float> CfgLowerSwingHz;

	internal static ConfigEntry<float> CfgLowerSwingZeta;

	/// <summary>The Contact page's group for the bone zones under a hard
	/// press (BoneLetGoS, BoneHoldStep, BoneCarry; read by the bone
	/// engine's SkinContact).</summary>
	internal static ConfigEntry<float> CfgBoneLetGoS;

	internal static ConfigEntry<float> CfgBoneKeepsUp;

	internal static ConfigEntry<float> CfgBoneCarry;

	/// <summary>Extra thickness (m) added to every touching capsule: the
	/// game's colliders are often thinner than the drawn body, which then
	/// sinks into the flesh before its capsule touches it.</summary>
	internal static float ContactThickM;

	/// <summary>A body buried deeper than this (m) passes through, faded
	/// from 0.7x to 1.3x of it (lattice push and bones); the lattice skin
	/// imprint is full up to 5/7 of it and gone at 9/7; the breasts' pass
	/// depths by its share of 7 cm (BreastPass).</summary>
	internal static float ContactDeepM = 0.07f;

	/// <summary>How fast the flesh gets out of a body's way, x: the bone
	/// zones' push and the bend's follow 40 a second at x1
	/// (SbLowerTissue.BendFollowRate), the lattice's push 18 a second and
	/// its step 1 cm every 60th of a second, the whole breast's move
	/// (SbVolume.ShiftFollowHz).</summary>
	internal static float ContactGiveWay = 1f;

	/// <summary>Where the flesh starts to give way, m from the touching
	/// body's surface, signed: added to every capsule with ContactThickM and
	/// to the lattice's skin thickness off a surface. Below zero the body
	/// sinks in that far first.</summary>
	internal static float ContactStartM;

	/// <summary>The bend (SbLowerTissue.BendMark / BendStep): its amount,
	/// its reach (m), its bulge around the touch (0..1) and its bounce.</summary>
	internal static float BendAmount = 1f;

	internal static float BendReachM = 0.08f;

	internal static float BendBulge = 0.3f;

	internal static float BendBounce = 0.4f;

	/// <summary>The rate (Hz) of the spring the bend goes back through when
	/// a body leaves (SbLowerTissue.BendStep); the breast's dent by its share
	/// of 6 Hz (SpringBackTime).</summary>
	internal static float BendSpringHz = 6f;

	/// <summary>Contact > Bone guard, 0..1: how much of the flesh over the
	/// bone a touch may not take (SbLowerTissueVolume.BoneGuard). 0 =
	/// none.</summary>
	internal static float BoneGuard = 1f;

	/// <summary>Bone zones: how long (s) the hold of a body that stops
	/// pressing eases off (0 = at once).</summary>
	internal static float BoneLetGoS = 0f;

	/// <summary>Bone zones: the most of the zone's room the hold rises by
	/// every 60th of a second.</summary>
	internal static float BoneHoldStep = 0.35f;

	/// <summary>Bone zones: the share of the pressing bodies' speed the
	/// held flesh takes.</summary>
	internal static float BoneCarry = 1f;

	/// <summary>Bone zones: above this speed (m/s, x the character's
	/// scale) a collider's motion is a pose jump and carries nothing.</summary>
	internal const float BoneFastestMps = 3f;

	internal static bool ContactSameFrame;

	/// <summary>Contact > Spring back on the breast: its dent's release
	/// times x this, its rebound's rate x 1/this (6 Hz = its own).</summary>
	internal static float SpringBackTime => 6f / BendSpringHz;

	/// <summary>The standard swing back of the butt, thighs and belly
	/// (Contact > Swings back at, Calm after a touch): a lively jelly
	/// return, about twice past the rest, as the whole breast's.</summary>
	internal const float LowerSwingStdHz = 2.5f;

	internal const float LowerSwingStdZeta = 0.25f;

	/// <summary>The skin's imprint's way back on the butt, thighs and belly
	/// (SbLowerTissueVolume.ImprintToBind): their swing back's pace
	/// (BendBackHz) x Contact > Spring back (x1 at its standard 6), the pace
	/// of a dent's last centimetre; a deeper one runs faster
	/// (SbLowerTissue.BackPace). At the standards the dent pops back with
	/// the flesh around it; a lower Spring back leaves it dented longer, as
	/// on the breasts. Its damping is Bounce's (LatticeBackZeta).</summary>
	internal static float ImprintBackHz => BendBackHz * BendSpringHz / 6f;

	/// <summary>That spring's damping from Contact > Bounce: 0.75 at 0
	/// (straight back), 0.45 at the standard 0.4 (once past its rest and
	/// back), 0.1 at 1 (a long wobble).</summary>
	internal static float LatticeBackZeta => Math.Max(0.1f, 0.75f - 0.75f * Math.Min(1f, Math.Max(0f, BendBounce)));

	/// <summary>Contact > Swings back at (Hz) and Calm after a touch
	/// (damping) of the butt, thighs and belly; 0 stands for the standard
	/// (LowerSwingStdHz, LowerSwingStdZeta).</summary>
	internal static float LowerSwingHz = 0f;

	internal static float LowerSwingZeta = 0f;

	/// <summary>The bend's way back (SbLowerTissue.BendStep): the flesh as a
	/// whole swings back on a spring of its own, as the whole breast does
	/// (Swings back at, Calm after a touch; standard 2.5 Hz and 0.25).</summary>
	internal static float BendBackHz => (LowerSwingHz > 0f) ? LowerSwingHz : LowerSwingStdHz;

	internal static float BendBackZeta => (LowerSwingZeta > 0f) ? LowerSwingZeta : LowerSwingStdZeta;

	/// <summary>Contact > Bounce on the breast: the damping of its dent's
	/// rebound - straight back (1) at 0, its own at the standard 0.4, a
	/// third of its own at 1.</summary>
	internal static float BounceZeta(float own)
	{
		float b = BendBounce;
		if (b <= 0.4f)
		{
			return own + (1f - own) * (1f - b / 0.4f);
		}
		return own * (1f - (2f / 3f) * Math.Min(1f, (b - 0.4f) / 0.6f));
	}

	/// <summary>Contact > Passes through at on the breast: its own depths a
	/// hand or an arm passes through at (SbContactParams.HandPass /
	/// ArmPass) x this setting's share of the standard 7 cm, within
	/// 0.5..4 (a hand passes through from 1.4 cm up to 11 cm deep).</summary>
	internal static float BreastPass(float own)
	{
		return Math.Max(0.5f, Math.Min(4f, own * ContactDeepM / 0.07f));
	}

	/// <summary>Touch > Moves away on a lattice zone (butt, thighs, belly):
	/// x its bend's amount - x1 at the standard 68, none at 0, x2 at 100.</summary>
	internal static float MovesAway(float yield)
	{
		float y = Math.Max(0f, Math.Min(100f, yield));
		float std = SbGroupSettings.StandardContactYield;
		return (y <= std) ? (y / std) : (1f + (y - std) / (100f - std));
	}

	/// <summary>A setting whose 0 stands for its standard gets the standard
	/// itself (the same motion), so its slider starts at its real low end.</summary>
	internal static void StandardIfZero(ConfigEntry<float> e)
	{
		if (e != null && !(e.Value > 0f))
		{
			e.Value = (float)e.DefaultValue;
		}
	}

	internal static void ApplyContactTune()
	{
		ContactThickM = ((CfgContactThickMm != null) ? Mathf.Clamp(CfgContactThickMm.Value, 0f, 30f) : 0f) * 0.001f;
		ContactDeepM = ((CfgContactDeepCm != null) ? Mathf.Clamp(CfgContactDeepCm.Value, 2f, 25f) : 7f) * 0.01f;
		ContactGiveWay = (CfgContactGiveWay != null) ? Mathf.Clamp(CfgContactGiveWay.Value, 0.25f, 4f) : 1f;
		ContactStartM = ((CfgContactStartMm != null) ? Mathf.Clamp(CfgContactStartMm.Value, -15f, 30f) : 0f) * 0.001f;
		BendAmount = (CfgBend != null) ? Mathf.Clamp(CfgBend.Value, 0f, 2f) : 1f;
		BendReachM = ((CfgBendReachCm != null) ? Mathf.Clamp(CfgBendReachCm.Value, 3f, 20f) : 8f) * 0.01f;
		BendBulge = (CfgBendBulge != null) ? Mathf.Clamp01(CfgBendBulge.Value) : 0.3f;
		BendBounce = (CfgBendBounce != null) ? Mathf.Clamp01(CfgBendBounce.Value) : 0.4f;
		BendSpringHz = (CfgBendSpringHz != null) ? Mathf.Clamp(CfgBendSpringHz.Value, 1f, 15f) : 6f;
		BoneGuard = (CfgBoneGuard != null) ? Mathf.Clamp01(CfgBoneGuard.Value) : 1f;
		ContactSameFrame = CfgContactSameFrame != null && CfgContactSameFrame.Value;
		SbContactSoft.WidthScale = (CfgDentWidth != null) ? Mathf.Clamp(CfgDentWidth.Value, 0.5f, 2.5f) : 1f;
		SbContactSoft.SlipMm = (CfgSideSlipMm != null) ? Mathf.Clamp(CfgSideSlipMm.Value, 0f, 20f) : 8f;
		SbContactSoft.CoarseLine = (CfgDeepFollow != null) ? Mathf.Clamp01(CfgDeepFollow.Value) : 0.5f;
		SbVolume.ShiftSpanMax = (CfgMoveMax != null) ? Mathf.Clamp(CfgMoveMax.Value, 0.2f, 0.9f) : 0.5f;
		SbVolume.ShiftRoomShare = (CfgRootGive != null) ? Mathf.Clamp(CfgRootGive.Value, 0.2f, 0.8f) : 0.5f;
		SbVolume.ShiftZetaMin = (CfgSwingCalm != null) ? Mathf.Clamp(CfgSwingCalm.Value, 0.05f, 1f) : 0.08f;
		SbVolume.ShiftLagM = ((CfgKeepsUpMm != null) ? Mathf.Clamp(CfgKeepsUpMm.Value, 2f, 30f) : 6f) * 0.001f;
		SbVolume.ShiftThrowM = ((CfgThrownMm != null) ? Mathf.Clamp(CfgThrownMm.Value, 0f, 60f) : 5f) * 0.001f;
		SbVolume.ShiftKeepM = ((CfgDentsFirstMm != null) ? Mathf.Clamp(CfgDentsFirstMm.Value, 2f, 20f) : 10f) * 0.001f;
		SbVolume.ShiftFlatShare = (CfgFlattens != null) ? Mathf.Clamp01(CfgFlattens.Value) : 0.5f;
		SbLowerTissue.SurfaceReachM = ((CfgLowerReachCm != null) ? Mathf.Clamp(CfgLowerReachCm.Value, 1.5f, 4.5f) : 3f) * 0.01f;
		SbLowerTissue.BendFollowRate = (CfgLowerBendRate != null) ? Mathf.Clamp(CfgLowerBendRate.Value, 10f, 80f) : 40f;
		SbLowerTissue.BendHoldS = (CfgLowerHoldS != null) ? Mathf.Clamp(CfgLowerHoldS.Value, 0.03f, 0.3f) : 0.1f;
		SbLowerTissue.BackStiffenM = ((CfgLowerBackCm != null) ? Mathf.Clamp(CfgLowerBackCm.Value, 0.5f, 10f) : 2f) * 0.01f;
		SbLowerTissue.GuardIn = (CfgLowerGuardIn != null) ? Mathf.Clamp(CfgLowerGuardIn.Value, 0.2f, 0.7f) : 0.45f;
		SbLowerTissue.GuardSide = (CfgLowerGuardSide != null) ? Mathf.Clamp(CfgLowerGuardSide.Value, 0.3f, 1.2f) : 0.6f;
		SbLowerTissue.LowerDeepScale = (CfgLowerPass != null) ? Mathf.Clamp(CfgLowerPass.Value, 0.5f, 2f) : 1f;
		LowerSwingHz = (CfgLowerSwingHz == null || !(CfgLowerSwingHz.Value > 0f)) ? 0f : Mathf.Clamp(CfgLowerSwingHz.Value, 0.5f, 8f);
		LowerSwingZeta = (CfgLowerSwingZeta == null || !(CfgLowerSwingZeta.Value > 0f)) ? 0f : Mathf.Clamp(CfgLowerSwingZeta.Value, 0.05f, 1f);
		BoneLetGoS = (CfgBoneLetGoS != null) ? Mathf.Clamp(CfgBoneLetGoS.Value, 0f, 0.3f) : 0f;
		BoneHoldStep = (CfgBoneKeepsUp != null) ? Mathf.Clamp(CfgBoneKeepsUp.Value, 0.1f, 1.5f) : 0.35f;
		BoneCarry = (CfgBoneCarry != null) ? Mathf.Clamp01(CfgBoneCarry.Value) : 1f;
	}

	/// <summary>Running total (ms) of the window's OnGUI and Update,
	/// for the frame-cost line of the log.</summary>
	internal static float PerfGuiMs;

	internal static ConfigEntry<bool> CfgSkirtFollow;

	internal static ConfigEntry<bool> CfgAccessoryFollow;

	/// <summary>Skirts and other hanging garments follow the butt and thighs
	/// (by proximity).</summary>
	internal static bool SkirtFollow = true;

	/// <summary>Accessories on the arms and legs ride the flesh.</summary>
	internal static bool AccessoryFollow = true;

	/// <summary>How far from the body a garment vertex still follows the soft
	/// flesh: Extras > Clothes reach.</summary>
	internal static float ClothFollowMeters()
	{
		return Mathf.Clamp((CfgClothReachM != null) ? CfgClothReachM.Value : 0.07f, 0.005f, ClothReachMaxM);
	}

	/// <summary>The most Clothes reach (m) - the settings slider's top.</summary>
	internal const float ClothReachMaxM = 0.25f;


	internal static ConfigEntry<int> CfgClothLowImpactInterval;

	internal static ConfigEntry<int> CfgClothUpdateInterval;

	internal static ConfigEntry<float> CfgShellSpacingMm;

	internal static ConfigEntry<int> CfgShellMaxParticles;

	internal static ConfigEntry<bool> CfgShellDebugBypass;

	internal static ConfigEntry<bool> CfgMorphEnabled;

	internal static ConfigEntry<string> CfgLiveLogPath;

	internal static ConfigEntry<int> CfgWorkerThreads;

	internal static ConfigEntry<bool> CfgPipelineMapping;

	internal static ConfigEntry<bool> CfgFrameRateFirst;

	internal static ConfigEntry<string> CfgPerformance;

	/// <summary>The window's Performance switch (saved in the config).</summary>
	internal static int PerformanceMode
	{
		get
		{
			return SbPerfTune.Mode;
		}
		set
		{
			SbPerfTune.ApplyMode(value);
			if (CfgPerformance != null)
			{
				CfgPerformance.Value = SbPerfTune.ModeNames[SbPerfTune.Mode];
			}
		}
	}

	internal static ConfigEntry<bool> CfgThreadingVerify;

	/// <summary>Game length units per metre: 1 in Koikatsu and Koikatsu
	/// Sunshine.</summary>
	internal const float UnitsPerMeter = 1f;

	internal readonly Harmony Harmony = new Harmony("isvratjelly.softbody");

	private static readonly Dictionary<string, float> _lastExceptionLogTime = new Dictionary<string, float>();

	internal static string VersionLabel => MeinaForge.MfPlugin.DisplayName;

	/// <summary>"Debug mode (log)" (MeinaForge.MfLog): the detailed traces
	/// and the live log file.</summary>
	internal static bool DiagnosticLogEnabled => MeinaForge.MfLog.On;

	internal static bool MorphLayerOn
	{
		get
		{
			if (CfgMorphEnabled != null)
			{
				return CfgMorphEnabled.Value;
			}
			return true;
		}
	}

	internal static bool PipelineMappingOn
	{
		get
		{
			if (CfgPipelineMapping != null)
			{
				return CfgPipelineMapping.Value;
			}
			return false;
		}
	}

	internal static bool FrameRateFirstOn
	{
		get
		{
			if (CfgFrameRateFirst != null)
			{
				return CfgFrameRateFirst.Value;
			}
			return false;
		}
	}

	internal static int DefaultWorkerThreads
	{
		get
		{
			int num = 1;
			try
			{
				num = Environment.ProcessorCount;
			}
			catch
			{
				num = 1;
			}
			if (num > 1)
			{
				return Mathf.Clamp(num - 2, 1, 14);
			}
			return 0;
		}
	}

	internal static SbMain Boot(GameObject host, ConfigFile config, MeinaForge.MfLog log)
	{
		_bootConfig = config;
		_bootLog = log;
		return host.AddComponent<SbMain>();
	}

	internal static void LogDetail(string line)
	{
		if (DiagnosticLogEnabled)
		{
			Log.LogInfo(line);
		}
	}

	/// <summary>Set once Awake initialized everything: Start then hooks
	/// ClothingHelper's shadow proxy.</summary>
	private bool _renderSyncDue;

	/// <summary>After every plugin's Awake, so ClothingHelper is found
	/// whichever loads first.</summary>
	private void Start()
	{
		if (!_renderSyncDue)
		{
			return;
		}
		_renderSyncDue = false;
		try
		{
			SbRenderSync.Init(Harmony);
		}
		catch (Exception ex)
		{
			Log.LogInfo("[SoftBody] ClothingHelper shadow sync unavailable: " + ex.Message);
		}
	}

	private void Awake()
	{
		Log = _bootLog;
		Config = new SbConfig(_bootConfig);
		CfgClothReachM = Config.Bind("Physics", "ClothesReachM", 0.07f, new ConfigDescription("Clothes reach (metres): garment vertices this close to soft flesh move with it - skirts over the butt, loose tops over the belly. Larger = fewer clip-throughs and more work every frame: each garment point follows the flesh within this distance, so the cost grows with its square up to 13 cm (about 3 times 7 cm) and no further - past it the body is read on a coarser grid. Only clothes: contact has its own settings (Contact).", new AcceptableValueRange<float>(0.02f, ClothReachMaxM)));
		CfgClothReachM.SettingChanged += delegate
		{
			SbRig.RequestRebuildAllCharacters("cfg Physics/ClothesReachM changed");
		};
		CfgClothOffsetMm = Config.Bind("Clothes", "OffsetMm", 0f, new ConfigDescription("Extra gap (mm) garments keep above the flesh while it moves under them. Fades in with the motion: a still body keeps the game's exact fit.", new AcceptableValueRange<float>(0f, 6f)));
		CfgClothGapKept = Config.Bind("Clothes", "GapKept", 0.9f, new ConfigDescription("Share of its own gap above the skin a garment keeps while the flesh moves (1 = all of it).", new AcceptableValueRange<float>(0.5f, 1f)));
		CfgClothRoomMm = Config.Bind("Clothes", "RoomMm", 2f, new ConfigDescription("Most extra room (mm) a garment gets while the skin under it swings out ahead of it; the skin held under tights and shorts keeps the same room. A garment that sits on its skin moves with it and takes none.", new AcceptableValueRange<float>(0f, 10f)));
		CfgClothRoomShare = Config.Bind("Clothes", "RoomShare", 0.05f, new ConfigDescription("Share of what the skin swings out ahead of the garment added as that room (up to RoomMm).", new AcceptableValueRange<float>(0f, 0.5f)));
		CfgClothHeldCm = Config.Bind("Clothes", "HeldUpToCm", 3f, new ConfigDescription("Garment points up to this far (cm) above the skin are kept off it; farther ones (a skirt's hem, a loose coat) hang free. Only within Clothes reach.", new AcceptableValueRange<float>(1f, 7f)));
		CfgClothInsideCm = Config.Bind("Clothes", "InsideUpToCm", 1f, new ConfigDescription("Garment points sitting up to this deep (cm) inside the skin in the game's own pose (tights, a tight waistband) are kept from sinking deeper.", new AcceptableValueRange<float>(0f, 3f)));
		ApplyClothFit();
		CfgClothOffsetMm.SettingChanged += delegate
		{
			ApplyClothFit();
		};
		CfgClothGapKept.SettingChanged += delegate
		{
			ApplyClothFit();
		};
		CfgClothRoomMm.SettingChanged += delegate
		{
			ApplyClothFit();
		};
		CfgClothRoomShare.SettingChanged += delegate
		{
			ApplyClothFit();
		};
		CfgClothHeldCm.SettingChanged += delegate
		{
			ApplyClothFit();
		};
		CfgClothInsideCm.SettingChanged += delegate
		{
			ApplyClothFit();
		};
		CfgMeshContact = Config.Bind("Physics", "MeshContact", false, "Contact for the mesh parts: lets each zone's Soft contact (breasts, butt, thighs, belly: the mesh dented by bodies and by the character's own hands) work; the switch per part and character is in the plugin window. The bone zones' contact is [Contact] Bone zones: contact in isvrat.kk.bellythighphysics.cfg. The window's Contact switch sets both.");
		MeshContact = CfgMeshContact.Value;
		CfgContactThickMm = Config.Bind("Contact", "ThicknessMm", 0f, new ConfigDescription("Extra thickness (mm) of every touching body for the bone zones, so their flesh gives way before a body sinks into it - the game's colliders are often thinner than the body you see. The soft parts with Soft contact feel the bodies' real surfaces instead.", new AcceptableValueRange<float>(0f, 30f)));
		CfgContactDeepCm = Config.Bind("Contact", "PassesThroughAtCm", 7f, new ConfigDescription("How deep (cm) a body may sink in before it passes through the flesh instead of pushing it, as in the game. Higher = the flesh keeps pushing against a deep press. Acts on: every part (the breasts: at 7 a hand passes through from 4.5 cm deep).", new AcceptableValueRange<float>(2f, 25f)));
		CfgContactGiveWay = Config.Bind("Contact", "GiveWay", 1f, new ConfigDescription("How fast the flesh gets out of a touching body's way and keeps up with it (1 = standard). Higher = less clipping on quick touches; very high can make the flesh twitch. Acts on: every part.", new AcceptableValueRange<float>(0.25f, 4f)));
		ApplyContactTune();
		CfgContactThickMm.SettingChanged += delegate
		{
			ApplyContactTune();
		};
		CfgContactDeepCm.SettingChanged += delegate
		{
			ApplyContactTune();
		};
		CfgContactGiveWay.SettingChanged += delegate
		{
			ApplyContactTune();
		};
		CfgContactStartMm = Config.Bind("Contact", "StartsAtMm", 0f, new ConfigDescription("Where the flesh starts to give way, mm from the touching body's surface: 0 at the surface, above 0 (up to 30) before the body arrives, below 0 only once the body has sunk in that far (a hand or an arm sinks in no deeper than it is thick). Acts on: every part.", new AcceptableValueRange<float>(-15f, 30f)));
		CfgBend = Config.Bind("Contact", "Bend", 1f, new ConfigDescription("How much the flesh moves aside as a whole around a touch (1 = standard, 0 = the dent only). Acts on: the breasts, butt, thighs and belly with Soft contact; each character's Touch > Moves away changes it per part.", new AcceptableValueRange<float>(0f, 2f)));
		CfgBendReachCm = Config.Bind("Contact", "BendReachCm", 8f, new ConfigDescription("How far (cm) around a touch the flesh moves with it. Acts on: the butt, thighs and belly.", new AcceptableValueRange<float>(3f, 20f)));
		CfgBendBulge = Config.Bind("Contact", "BendBulge", 0.3f, new ConfigDescription("How much the flesh pressed in comes up around the touch (0..1). Acts on: the butt, thighs and belly; each character's Touch > Bulge changes it per part.", new AcceptableValueRange<float>(0f, 1f)));
		CfgBendBounce = Config.Bind("Contact", "BendBounce", 0.4f, new ConfigDescription("How a dent comes back when the body leaves: 0 straight back, 0.4 the standard, 1 a long wobble, like jelly. On the breasts it also sets how much the whole breast swings back (0 = straight back). The butt's, thighs' and belly's swing as a whole has its own, LowerSwingBack. Acts on: the dents of the breasts, butt, thighs and belly with Soft contact.", new AcceptableValueRange<float>(0f, 1f)));
		CfgBendSpringHz = Config.Bind("Contact", "SpringBackHz", 6f, new ConfigDescription("How fast a dent comes back when the body leaves, x the standard 6 (the window shows it as x1.00). Lower = it stays dented longer after a hand pulls away; higher = it springs back sooner. The butt, thighs and belly: their dent comes back at LowerSwingsBackHz x this / 6. Acts on: the breasts, butt, thighs and belly with Soft contact.", new AcceptableValueRange<float>(1f, 15f)));
		CfgBoneGuard = Config.Bind("Contact", "BoneGuard", 1f, new ConfigDescription("Keeps the body's shape under a touch (0..1): the flesh is not pressed in past Pressed in up to (55 %) of its depth over the bone (the thigh bone, the spine under the belly), nor carried out past 60 % of it or dragged sideways past Dragged aside up to (60 %), so a leg never looks broken or slides off its bone and a belly never goes through to the back. The flesh as a whole bends no further either. Lower lets a touch go deeper and further; 0 = no guard. Acts on: the butt, thighs and belly with Soft contact (only what a touch adds; the swing is never held).", new AcceptableValueRange<float>(0f, 1f)));
		CfgContactSameFrame = Config.Bind("Contact", "SameFrame", false, "Shows a touched character's flesh in the same frame as the touching body, not one frame later: the frame waits for it. Costs frame rate while touched. Acts on: the breasts, butt, thighs and belly with Soft contact.");
		ApplyContactTune();
		CfgContactStartMm.SettingChanged += delegate
		{
			ApplyContactTune();
		};
		CfgBend.SettingChanged += delegate
		{
			ApplyContactTune();
		};
		CfgBendReachCm.SettingChanged += delegate
		{
			ApplyContactTune();
		};
		CfgBendBulge.SettingChanged += delegate
		{
			ApplyContactTune();
		};
		CfgBendBounce.SettingChanged += delegate
		{
			ApplyContactTune();
		};
		CfgBendSpringHz.SettingChanged += delegate
		{
			ApplyContactTune();
		};
		CfgBoneGuard.SettingChanged += delegate
		{
			ApplyContactTune();
		};
		CfgContactSameFrame.SettingChanged += delegate
		{
			ApplyContactTune();
		};
		CfgDentWidth = Config.Bind("Contact", "BreastDentWidth", 1f, new ConfigDescription("How wide the dent under a touch is (x, 1 = standard). Wider = a hard press makes one smooth hollow instead of a narrow pit with steep walls (fewer creases and tears); narrower = a fingertip leaves a small sharp dent. Acts on: the breasts with Soft contact.", new AcceptableValueRange<float>(0.5f, 2.5f)));
		CfgSideSlipMm = Config.Bind("Contact", "BreastSideSlipMm", 8f, new ConfigDescription("How far (mm) the skin may slide sideways along a pressing body to get out of its way, at any depth (a light touch rarely slides this far). Lower = the skin keeps its place and a body deeper than the dent passes into it cleanly; 0 = a body pressing from the side passes into the skin; higher = the skin wraps further around the body, with more creases. Acts on: the breasts with Soft contact.", new AcceptableValueRange<float>(0f, 20f)));
		CfgDeepFollow = Config.Bind("Contact", "BreastDeepFollow", 0.5f, new ConfigDescription("How much the wide part of the dent follows a body pressed in deeper than it is thick, an arm or a thick object (0..1). 0 = only the narrow dent goes deeper; higher = the area around sinks with it, so a hard press from the front or from below wraps smoother; a press near the chest stretches the skin there more. Acts on: the breasts with Soft contact.", new AcceptableValueRange<float>(0f, 1f)));
		CfgMoveMax = Config.Bind("Contact", "BreastMovesUpTo", 0.5f, new ConfigDescription("How far the whole breast may move out of a press, as a share of its depth (0.2..0.9); a body pressed further sinks into the skin. Acts on: the breasts with Soft contact.", new AcceptableValueRange<float>(0.2f, 0.9f)));
		CfgRootGive = Config.Bind("Contact", "BreastRootGives", 0.5f, new ConfigDescription("How much of its room the flesh near the chest and at the breast's edge may move with the breast (0.2..0.8). Higher = the root follows a press from above or the side, less of the body sinks in; too high bunches the skin at the root. Acts on: the breasts with Soft contact.", new AcceptableValueRange<float>(0.2f, 0.8f)));
		CfgSwingCalm = Config.Bind("Contact", "BreastSwingBack", 0.08f, new ConfigDescription("How calm the whole breast is once a body lets it go: the least damping of its swing back (0.05..1). Low = its own wobble, several swings; 0.3 = about three; 0.6 = one; 1 = straight back. Bounce scales it: at Bounce 0 the breast goes straight back. Acts on: the breasts with Soft contact.", new AcceptableValueRange<float>(0.05f, 1f)));
		ApplyContactTune();
		CfgDentWidth.SettingChanged += delegate
		{
			ApplyContactTune();
		};
		CfgSideSlipMm.SettingChanged += delegate
		{
			ApplyContactTune();
		};
		CfgDeepFollow.SettingChanged += delegate
		{
			ApplyContactTune();
		};
		CfgMoveMax.SettingChanged += delegate
		{
			ApplyContactTune();
		};
		CfgRootGive.SettingChanged += delegate
		{
			ApplyContactTune();
		};
		CfgSwingCalm.SettingChanged += delegate
		{
			ApplyContactTune();
		};
		CfgKeepsUpMm = Config.Bind("Contact", "BreastKeepsUpMm", 6f, new ConfigDescription("How far (mm) a fast press may get ahead of the whole breast before it takes the breast along at once. Lower = a fast hand sinks into the skin less; higher = the breast follows a quick press softer, at Follows a hand's pace. Acts on: the breasts with Soft contact.", new AcceptableValueRange<float>(2f, 30f)));
		CfgThrownMm = Config.Bind("Contact", "BreastThrownUpToMm", 5f, new ConfigDescription("How far (mm) a slap or a fast push may throw the whole breast on past the hand before it comes back onto it. 0 = it stops with the hand; higher = a fast hit sends it further. Acts on: the breasts with Soft contact.", new AcceptableValueRange<float>(0f, 60f)));
		CfgDentsFirstMm = Config.Bind("Contact", "BreastDentsBeforeMovingMm", 10f, new ConfigDescription("How deep (mm) a press dents the breast before the whole breast starts to move out of its way. Higher = the flesh squishes more under a hand and the breast moves less; lower = it slides away sooner. Acts on: the breasts with Soft contact.", new AcceptableValueRange<float>(2f, 20f)));
		CfgFlattens = Config.Bind("Contact", "BreastFlattens", 0.5f, new ConfigDescription("How much the breast is squeezed instead of carried when a press moves it: the side the hand presses moves, the far side (the chest, the other flank) moves less, and the flesh bulges out around the hand. 0 = the whole breast moves as one piece. Acts on: the breasts with Soft contact.", new AcceptableValueRange<float>(0f, 1f)));
		CfgLowerReachCm = Config.Bind("Contact", "LowerFindsFastCm", 3f, new ConfigDescription("How deep (cm) inside a body the flesh still finds it when the body came that far in one frame, and how much deeper a held body may go from one frame to the next. Higher = a fast hand is caught instead of falling in; too high can catch the far side of a limb standing in the flesh. Acts on: the butt, thighs and belly with Soft contact.", new AcceptableValueRange<float>(1.5f, 4.5f)));
		CfgLowerBendRate = Config.Bind("Contact", "LowerBendKeepsUp", 40f, new ConfigDescription("How fast the flesh as a whole follows a pressing body, a second (x Follows a hand). Higher = less of a fast press sinks in; lower = softer, it trails the hand. Acts on: the butt, thighs and belly with Soft contact.", new AcceptableValueRange<float>(10f, 80f)));
		CfgLowerHoldS = Config.Bind("Contact", "LowerHoldsAfterS", 0.1f, new ConfigDescription("How long (s) the flesh keeps its bend once a touch is lost for a moment. Longer = a hand found only every other frame holds the flesh still; shorter = the flesh lets go sooner after a fast swipe. Acts on: the butt, thighs and belly with Soft contact.", new AcceptableValueRange<float>(0.03f, 0.3f)));
		CfgLowerBackCm = Config.Bind("Contact", "LowerSnapBackCm", 2f, new ConfigDescription("How a deep dent comes back (cm): the depth past which it comes back faster than its own pace (LowerSwingsBackHz x SpringBackHz / 6). Lower = a deep dent snaps back; higher = it comes back evenly, calmer when a hand slips in or out. Acts on: the butt, thighs and belly with Soft contact.", new AcceptableValueRange<float>(0.5f, 10f)));
		CfgLowerGuardIn = Config.Bind("Contact", "LowerPressedInUpTo", 0.45f, new ConfigDescription("The share of the flesh over the bone a touch may not press in, x Bone guard (0.45 = pressed in up to 55 %). Higher = a hard press stands in the skin sooner and a leg never looks broken; lower = deeper dents toward the bone. Acts on: the butt, thighs and belly with Soft contact (only what a touch adds; the swing is never held).", new AcceptableValueRange<float>(0.2f, 0.7f)));
		CfgLowerGuardSide = Config.Bind("Contact", "LowerDraggedAsideUpTo", 0.6f, new ConfigDescription("How far a touch may drag the flesh aside, as a share of its depth over the bone (/ Bone guard). Lower = less sliding and tearing under a sideways press; higher = the flesh slides further round a hand. Acts on: the butt, thighs and belly with Soft contact (only what a touch adds; the swing is never held).", new AcceptableValueRange<float>(0.3f, 1.2f)));
		CfgLowerPass = Config.Bind("Contact", "LowerPassesThrough", 1f, new ConfigDescription("Passes through at on the butt, thighs and belly (x the Contact page's own). Higher = the flesh keeps a hard press outside longer, up to Bone guard; lower = a deep hand sinks in cleanly sooner. Acts on: the butt, thighs and belly with Soft contact.", new AcceptableValueRange<float>(0.5f, 2f)));
		CfgLowerSwingHz = Config.Bind("Contact", "LowerSwingsBackHz", LowerSwingStdHz, new ConfigDescription("How fast (Hz) the butt, thighs and belly swing back as a whole once a body lets them go, as the whole breast does on its own spring: 0.5 to 8, standard 2.5 (0 also stands for it). Higher = a quicker, livelier return. Their dent comes back at this pace x SpringBackHz / 6. Acts on: the butt, thighs and belly with Soft contact.", new AcceptableValueRange<float>(0f, 8f)));
		CfgLowerSwingZeta = Config.Bind("Contact", "LowerSwingBack", LowerSwingStdZeta, new ConfigDescription("The damping of that swing back: low = a jelly wobble, several swings past the rest; 0.45 = once past it and back; 1 = straight back. 0.05 to 1, standard 0.25, about twice past it (0 also stands for it). Acts on: the butt, thighs and belly with Soft contact.", new AcceptableValueRange<float>(0f, 1f)));
		CfgBoneLetGoS = Config.Bind("Contact", "BoneLetsGoOverS", 0f, new ConfigDescription("How long (s) a bone zone takes to let go of a body that stops pressing or sinks past its middle. 0 = at once; higher = the flesh eases back instead of jumping. Acts on: the bone zones.", new AcceptableValueRange<float>(0f, 0.3f)));
		CfgBoneKeepsUp = Config.Bind("Contact", "BoneKeepsUp", 0.35f, new ConfigDescription("The most of a bone zone's room the flesh gives way by every 60th of a second. Higher = it keeps up with a fast or hard press; lower = a softer start. Acts on: the bone zones.", new AcceptableValueRange<float>(0.1f, 1.5f)));
		CfgBoneCarry = Config.Bind("Contact", "BoneCarriesSpeed", 1f, new ConfigDescription("How much of a pressing body's speed a bone zone's flesh takes (0..1). Lower = a slap or a fast push flings the flesh less far past the hand; 0 = it keeps the bone's own speed. Acts on: the bone zones.", new AcceptableValueRange<float>(0f, 1f)));
		ApplyContactTune();
		CfgKeepsUpMm.SettingChanged += delegate
		{
			ApplyContactTune();
		};
		CfgThrownMm.SettingChanged += delegate
		{
			ApplyContactTune();
		};
		CfgDentsFirstMm.SettingChanged += delegate
		{
			ApplyContactTune();
		};
		CfgFlattens.SettingChanged += delegate
		{
			ApplyContactTune();
		};
		CfgLowerReachCm.SettingChanged += delegate
		{
			ApplyContactTune();
		};
		CfgLowerBendRate.SettingChanged += delegate
		{
			ApplyContactTune();
		};
		CfgLowerHoldS.SettingChanged += delegate
		{
			ApplyContactTune();
		};
		CfgLowerBackCm.SettingChanged += delegate
		{
			ApplyContactTune();
		};
		CfgLowerGuardIn.SettingChanged += delegate
		{
			ApplyContactTune();
		};
		CfgLowerGuardSide.SettingChanged += delegate
		{
			ApplyContactTune();
		};
		// 0 stands for the standard: the window's sliders show the value
		// itself, from 0.5 Hz and 0.05 up.
		StandardIfZero(CfgLowerSwingHz);
		StandardIfZero(CfgLowerSwingZeta);
		CfgLowerPass.SettingChanged += delegate
		{
			ApplyContactTune();
		};
		CfgLowerSwingHz.SettingChanged += delegate
		{
			StandardIfZero(CfgLowerSwingHz);
			ApplyContactTune();
		};
		CfgLowerSwingZeta.SettingChanged += delegate
		{
			StandardIfZero(CfgLowerSwingZeta);
			ApplyContactTune();
		};
		CfgBoneLetGoS.SettingChanged += delegate
		{
			ApplyContactTune();
		};
		CfgBoneKeepsUp.SettingChanged += delegate
		{
			ApplyContactTune();
		};
		CfgBoneCarry.SettingChanged += delegate
		{
			ApplyContactTune();
		};
		SbSelfTest.Bind(Config.Bind("Diagnostics", "SelfTestCmd", "", new ConfigDescription(SbSelfTest.Help, null, new MeinaForge.ConfigurationManagerAttributes { Browsable = false })));
		CfgSkirtFollow = Config.Bind("Physics", "SkirtsFollow", true, "Skirts and other hanging garments follow the butt and thighs (by proximity). Off: only garments skinned to those parts follow.");
		CfgAccessoryFollow = Config.Bind("Physics", "AccessoriesFollow", true, "Accessories on the arms and legs (bracelets, armbands, garters, anklets) ride the flesh around them.");
		SkirtFollow = CfgSkirtFollow.Value;
		AccessoryFollow = CfgAccessoryFollow.Value;
		KK_BellyThighPhysics.BellyThighPhysicsPlugin.AccessoryCarry = AccessoryFollow;
		CfgSkirtFollow.SettingChanged += delegate
		{
			SkirtFollow = CfgSkirtFollow.Value;
			SbRig.RequestRebuildAllCharacters("cfg Physics/SkirtsFollow changed");
		};
		CfgAccessoryFollow.SettingChanged += delegate
		{
			AccessoryFollow = CfgAccessoryFollow.Value;
			KK_BellyThighPhysics.BellyThighPhysicsPlugin.AccessoryCarry = AccessoryFollow;
		};
		CfgMeshContact.SettingChanged += delegate
		{
			MeshContact = CfgMeshContact.Value;
		};
		CfgClothLowImpactInterval = Config.Bind("Physics", "ClothLowImpactInterval", 3, "Clothes with almost no vertices following the body (barely visible effect) are written once every N frames (1 = every frame).");
		CfgClothUpdateInterval = Config.Bind("Physics", "ClothUpdateInterval", 1, new ConfigDescription("Run clothes following (follow, normals, upload) once every N frames. 1 = every frame (default). 2-3 is lighter on slow PCs (clothes lag one frame). Hidden clothes are always skipped.", new AcceptableValueRange<int>(1, 8)));
		CfgShellSpacingMm = Config.Bind("Physics", "ShellSpacingMm", 9f, new ConfigDescription("Spacing of the simulation points (mm). Smaller is finer but much heavier. Widened automatically past ShellMaxParticles. Changing it rebuilds every character.", new AcceptableValueRange<float>(3f, 30f)));
		CfgShellMaxParticles = Config.Bind("Physics", "ShellMaxParticles", 600, new ConfigDescription("Most simulation points per body part; above it ShellSpacingMm is widened. The cost is about proportional to it. Changing it rebuilds every character.", new AcceptableValueRange<int>(64, 8000)));
		CfgMorphEnabled = Config.Bind("Layers", "MorphEnabled", defaultValue: true, "Use the volume and tissue deformation. false = the mesh parts (breasts, butt, thighs, calves, arms, belly) show the game's own skin; the bone zones still move.");
		CfgWorkerThreads = Config.Bind("Physics", "WorkerThreads", DefaultWorkerThreads, new ConfigDescription("Threads for the heavy work (body and clothes deformation, normals, clothes following). 0 = no parallel work. Default: logical cores - 2 (at most 14).", new AcceptableValueRange<int>(0, 16)));
		CfgPipelineMapping = Config.Bind("Physics", "PipelineMapping", defaultValue: true, "true = apply the results to body and clothes in parallel with rendering, for the next frame (less main-thread work; characters run in parallel). false = inside the frame.");
		CfgPerformance = Config.Bind("Physics", "Performance", "Balanced", new ConfigDescription("Quality = every part at its own rate, every frame. Balanced = about a third of the cost: fewer substeps, every 2nd frame unless in a close-up or touched. Fast = about a tenth: 60 Hz with one constraint pass, every 2nd frame (every frame in a close-up or while touched). Also in the window: gear -> Performance.", new AcceptableValueList<string>(SbPerfTune.ModeNames)));
		SbPerfTune.ApplyMode(Array.IndexOf(SbPerfTune.ModeNames, CfgPerformance.Value));
		// A change in the config (F1) applies at once; the window's own
		// switch has applied its mode already.
		CfgPerformance.SettingChanged += delegate
		{
			int m = Array.IndexOf(SbPerfTune.ModeNames, CfgPerformance.Value);
			if (m >= 0 && m != SbPerfTune.Mode)
			{
				SbPerfTune.ApplyMode(m);
			}
		};
		CfgFrameRateFirst = Config.Bind("Physics", "FrameRateFirst", defaultValue: false, "true = when the simulation is not done by the end of the frame, show the previous result instead of waiting (only that character lags, at most 0.1 s). false (default) = wait. Favours fps in heavy scenes, with far fewer jiggle updates. Needs PipelineMapping=true.");
		CfgThreadingVerify = Config.Bind("Diagnostics", "ThreadingVerify", defaultValue: false, "Troubleshooting: compare the parallel results with a single-threaded run and log the difference. Computes twice per frame, so it is slow. Normally false.");
		CfgShellDebugBypass = Config.Bind("Diagnostics", "ShellDebugBypass", defaultValue: false, "Troubleshooting: stop the simulation and log whether the undeformed result matches the original body. Normally false.");
		CfgLiveLogPath = Config.Bind("Diagnostics", "LiveLogPath", Path.Combine(Paths.BepInExRootPath, "SoftBody_live.log"), "With the diagnostic log on, also write this plugin's log to this file (the previous one moves to .prev.log). Empty = no file. Read at start: restart the game after changing it.");
		try
		{
			SbLiveLog.Init(Log.Source, (CfgLiveLogPath != null) ? CfgLiveLogPath.Value : null);
		}
		catch (Exception ex)
		{
			Log.LogInfo("[SoftBody] Exception in SbLiveLog.Init: " + ex.Message);
		}
		LogEnvironment();
		try
		{
			CfgShellSpacingMm.SettingChanged += delegate
			{
				SbRig.RequestRebuildAllCharacters("cfg Physics/ShellSpacingMm changed");
			};
			CfgShellMaxParticles.SettingChanged += delegate
			{
				SbRig.RequestRebuildAllCharacters("cfg Physics/ShellMaxParticles changed");
			};
			CfgWorkerThreads.SettingChanged += delegate
			{
				SbSkin.ResetWorkerHangFatal("cfg Physics/WorkerThreads changed");
			};
			CfgMorphEnabled.SettingChanged += delegate
			{
				LogLayerSwitch("MorphEnabled");
			};
			SbWorkers.Ensure(CfgWorkerThreads.Value);
			SbUI.Init();
			SbRig.InitHarmony(Harmony);
			_renderSyncDue = true;
			SbFrameEnd.Ensure();
			Log.LogInfo("[SoftBody] Initialized (" + VersionLabel + "). Enabled=" + GloballyEnabled + " Layer(soft/contact)=(reserved at the first character build)");
		}
		catch (Exception ex2)
		{
			Log.LogInfo("[SoftBody] Exception during initialization: " + ex2);
		}
	}

    /*keep*/
    internal void Update()
	{
		SbClock.Frame();
		SbSelfTest.Tick();
		try
		{
			SbUI.OnUpdate();
		}
		catch (Exception ex)
		{
			Log.LogInfo("[SoftBody] Exception in Update: " + ex.Message);
		}
		try
		{
			SbLiveLog.Tick(Time.realtimeSinceStartup);
		}
		catch
		{
		}
		try
		{
			SbStudioSoftBody.Sweep();
		}
		catch (Exception ex2)
		{
			Log.LogInfo("[SoftBody] Exception in the Studio Soft Body sweep: " + ex2.Message);
		}
	}

	// Unity messages (called by name - not unused, even though nothing
	// in the code calls them).
	private void FixedUpdate()
	{
		try
		{
			SbRig.FixedTick();
		}
		catch (Exception e)
		{
			LogThrottledException("SbRig.FixedTick", e);
		}
	}

	private void OnDestroy()
	{
		try
		{
			SbWorkers.Shutdown();
		}
		catch
		{
		}
		try
		{
			SbShellAsync.Shutdown();
		}
		catch
		{
		}
		try
		{
			SbLiveLog.Close();
		}
		catch
		{
		}
	}

    internal static string DescribeLayerCfg()
	{
		return "cfg Morph=" + (MorphLayerOn ? 1 : 0);
	}

	private static void LogLayerSwitch(string key)
	{
		Log.LogInfo("[SoftBody][Settings] cfg Layers/" + key + " changed | " + DescribeLayerCfg());
	}

	private void LogEnvironment()
	{
		Log.LogInfo("[SoftBody][Env] " + VersionLabel + " | " + DescribeLayerCfg() + " | Physics: ClothesReachM=" + ClothFollowMeters() + " ClothLowImpactInterval=" + ((CfgClothLowImpactInterval != null) ? CfgClothLowImpactInterval.Value : 3) + " ClothUpdateInterval=" + ((CfgClothUpdateInterval == null) ? 1 : CfgClothUpdateInterval.Value) + " WorkerThreads=" + ((CfgWorkerThreads != null) ? CfgWorkerThreads.Value : 0) + " ShellSpacingMm=" + ((CfgShellSpacingMm != null) ? CfgShellSpacingMm.Value : 9f) + " ShellMaxParticles=" + ((CfgShellMaxParticles != null) ? CfgShellMaxParticles.Value : 600) + " | Diagnostics: DebugMode=" + DiagnosticLogEnabled + " ThreadingVerify=" + (CfgThreadingVerify != null && CfgThreadingVerify.Value) + " ShellDebugBypass=" + (CfgShellDebugBypass != null && CfgShellDebugBypass.Value) + " LiveLog=" + (SbLiveLog.Enabled ? SbLiveLog.Path : "(disabled)") + " | fixedDeltaTime=" + Time.fixedDeltaTime + " logical cores=" + Environment.ProcessorCount);
		Log.LogInfo("[SoftBody] Environment constants: fixedDeltaTime=" + Time.fixedDeltaTime + " Physics.gravity=" + Physics.gravity.ToString() + " unitsPerMeter=" + UnitsPerMeter + "(constant. 1unit~" + (100f / UnitsPerMeter).ToString("F2") + "cm) ClothLowImpactInterval=" + ((CfgClothLowImpactInterval != null) ? CfgClothLowImpactInterval.Value : 3) + " WorkerThreads=" + ((CfgWorkerThreads != null) ? CfgWorkerThreads.Value : 0) + "(logical cores=" + Environment.ProcessorCount + " default=cores-2(max 14)=" + DefaultWorkerThreads + ") ThreadingVerify=" + (CfgThreadingVerify != null && CfgThreadingVerify.Value) + " | Shell: spacing=" + ((CfgShellSpacingMm != null) ? CfgShellSpacingMm.Value : 7f) + "mm max particles=" + ((CfgShellMaxParticles != null) ? CfgShellMaxParticles.Value : 2000) + " envelope start=" + SbShellBuilder.CfgEnvelopeStart + " ShellDebugBypass=" + (CfgShellDebugBypass != null && CfgShellDebugBypass.Value) + " Physics.reuseCollisionCallbacks=" + MfUnity.CollisionReuse);
	}

	internal static void LogThrottledException(string tag, Exception e)
	{
		try
		{
			string key = tag + "|" + ((e != null) ? e.Message : "?");
			float unscaledTime = Time.unscaledTime;
			if (!_lastExceptionLogTime.TryGetValue(key, out var value) || !(unscaledTime - value < 10f))
			{
				_lastExceptionLogTime[key] = unscaledTime;
				Log.LogInfo("[SoftBody] " + tag + ": exception: " + ((e != null) ? e.ToString() : "(null)"));
			}
		}
		catch
		{
		}
	}
}
