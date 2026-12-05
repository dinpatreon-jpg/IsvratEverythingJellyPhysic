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



	internal static ConfigEntry<float> CfgClothFollowDistanceM;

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

	internal static ConfigEntry<bool> CfgMeshContactSelf;

	/// <summary>Contact for the tissue lattice (butt, thighs, calves, arms) -
	/// cached here because the lattice runs on worker threads.</summary>
	internal static bool MeshContact = false;

	internal static bool MeshContactSelf = true;

	/// <summary>The settings page's "Contact" sliders (every character; mesh
	/// and bones): how the touching bodies - the game's collider capsules -
	/// press the flesh.</summary>
	internal static ConfigEntry<float> CfgContactThickMm;

	internal static ConfigEntry<float> CfgContactDeepCm;

	internal static ConfigEntry<float> CfgContactGiveWay;

	/// <summary>Extra thickness (m) added to every touching capsule: the
	/// game's colliders are often thinner than the drawn body, which then
	/// sinks into the flesh before its capsule touches it.</summary>
	internal static float ContactThickM;

	/// <summary>A body buried deeper than this (m) passes through, faded
	/// from 0.7x to 1.3x of it (lattice push and bones); the lattice skin
	/// imprint is full up to 5/7 of it and gone at 9/7.</summary>
	internal static float ContactDeepM = 0.07f;

	/// <summary>How fast the flesh gets out of a body's way (1 = the
	/// standard 18 per second; the lattice's step per frame grows with it).</summary>
	internal static float ContactGiveWay = 1f;

	internal static void ApplyContactTune()
	{
		ContactThickM = ((CfgContactThickMm != null) ? Mathf.Clamp(CfgContactThickMm.Value, 0f, 30f) : 0f) * 0.001f;
		ContactDeepM = ((CfgContactDeepCm != null) ? Mathf.Clamp(CfgContactDeepCm.Value, 2f, 25f) : 7f) * 0.01f;
		ContactGiveWay = (CfgContactGiveWay != null) ? Mathf.Clamp(CfgContactGiveWay.Value, 0.25f, 4f) : 1f;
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
	/// flesh: the larger of the SoftBody setting and the jelly "Clothes reach".
	/// MeinaForge's 3 cm left a skirt hanging a few centimetres off the butt
	/// standing still while the butt moved into it.</summary>
	internal static float ClothFollowMeters()
	{
		float num = ((CfgClothFollowDistanceM != null) ? CfgClothFollowDistanceM.Value : 0.03f);
		float num2 = ((CfgClothReachM != null) ? CfgClothReachM.Value : 0.07f);
		return Mathf.Clamp(Mathf.Max(num, num2), 0.005f, ClothReachMaxM);
	}

	/// <summary>The most Clothes reach (m) - the settings slider's top.</summary>
	internal const float ClothReachMaxM = 0.25f;

	internal static ConfigEntry<float> CfgUnitsPerMeter;

	internal static ConfigEntry<int> CfgTangentUpdateInterval;

	internal static ConfigEntry<int> CfgClothLowImpactInterval;

	internal static ConfigEntry<int> CfgClothUpdateInterval;

	internal static ConfigEntry<float> CfgFixedDeltaTimeOverride;

	internal static ConfigEntry<float> CfgShellSpacingMm;

	internal static ConfigEntry<int> CfgShellMaxParticles;

	internal static ConfigEntry<float> CfgShellEnvelopeStart;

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

	internal static ConfigEntry<int> CfgTuningVersion;

	internal static float UnitsPerMeter = 1f;

	internal readonly Harmony Harmony = new Harmony("isvratjelly.softbody");

	private static readonly string[] ObsoletePhysicsKeys = new string[17]
	{
		"SoftPointSpacingMm", "InfluenceBlendK", "RbfSigmaMul", "LinkStrainLimit", "SurfaceRelaxIters", "SurfaceRelaxTriggerMm", "SurfaceRelaxLambda", "ContactStrainLimit", "LinkRestFollowsSkin", "MaxSoftPointsBreast",
		"MaxSoftPointsGlute", "TieLinkSpringToSoftSpring", "SoftCollideWithOwnBodyCapsules", "SoftMaxDepenetrationVelocityMps", "TargetExtrapolationMaxSteps", "ShellBendCompliance", "ShellChainOmega"
	};

	private static float _originalFixedDeltaTime = -1f;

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
		bool flag = Config.Contains("General", "Enabled");
		Config.Bind("General", "Enabled", defaultValue: true, "Not used.");
		if (Config.Remove(new ConfigDefinition("General", "Enabled")) && flag)
		{
			try
			{
				Config.Save();
			}
			catch
			{
			}
			Log.LogInfo("[SoftBody] Removed the retired setting General/Enabled from .cfg (ON/OFF is saved per character)");
		}

		CfgClothFollowDistanceM = Config.Bind("Physics", "ClothFollowDistanceM", 0.03f, "How close a clothing vertex must be to a body vertex to follow it (metres).");
		CfgClothReachM = Config.Bind("Physics", "ClothesReachM", 0.07f, new ConfigDescription("Clothes reach (metres): garment vertices this close to soft flesh move with it - skirts over the butt, loose tops over the belly. Larger = fewer clip-throughs, more work when a character is built. Only clothes: contact has its own settings (Contact).", new AcceptableValueRange<float>(0.02f, ClothReachMaxM)));
		CfgClothReachM.SettingChanged += delegate
		{
			SbRig.RequestRebuildAllCharacters("cfg Physics/ClothesReachM changed");
		};
		CfgClothOffsetMm = Config.Bind("Clothes", "OffsetMm", 0f, new ConfigDescription("Extra gap (mm) garments keep above the flesh while it moves under them. Fades in with the motion: a still body keeps the game's exact fit.", new AcceptableValueRange<float>(0f, 6f)));
		CfgClothGapKept = Config.Bind("Clothes", "GapKept", 0.9f, new ConfigDescription("Share of its own gap above the skin a garment keeps while the flesh moves (1 = all of it).", new AcceptableValueRange<float>(0.5f, 1f)));
		CfgClothRoomMm = Config.Bind("Clothes", "RoomMm", 2f, new ConfigDescription("Most extra room (mm) a garment gets while the skin under it swings outward; the skin held under tights and shorts keeps the same room.", new AcceptableValueRange<float>(0f, 10f)));
		CfgClothRoomShare = Config.Bind("Clothes", "RoomShare", 0.05f, new ConfigDescription("Share of the skin's outward swing added as that room (up to RoomMm).", new AcceptableValueRange<float>(0f, 0.5f)));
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
		CfgMeshContact = Config.Bind("Physics", "MeshContact", false, "Butt, thighs, calves and arms (mesh) are dented by the bodies touching them - other characters and the character's own hands - and take their push, then spring back. The breasts have their own contact (Breasts -> Contact).");
		CfgMeshContactSelf = Config.Bind("Physics", "MeshContactSelf", true, "The character's own hands, forearms and feet dent its own butt and legs too.");
		MeshContact = CfgMeshContact.Value;
		MeshContactSelf = CfgMeshContactSelf.Value;
		CfgContactThickMm = Config.Bind("Contact", "ThicknessMm", 0f, new ConfigDescription("Extra thickness (mm) of every touching body (the game's colliders): the flesh gives way before the drawn body reaches it. Mesh legs, butt and arms, and the bone zones.", new AcceptableValueRange<float>(0f, 30f)));
		CfgContactDeepCm = Config.Bind("Contact", "PassesThroughAtCm", 7f, new ConfigDescription("A body buried deeper than this (cm) passes through the flesh instead of pushing it, as in the game. Higher = deep presses still dent.", new AcceptableValueRange<float>(2f, 25f)));
		CfgContactGiveWay = Config.Bind("Contact", "GiveWay", 1f, new ConfigDescription("How fast the flesh gets out of a touching body's way (1 = standard). Higher = less clipping on quick touches.", new AcceptableValueRange<float>(0.25f, 4f)));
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
		SbSelfTest.Bind(Config.Bind("Diagnostics", "SelfTestCmd", "", new ConfigDescription(SbSelfTest.Help, null, new MeinaForge.ConfigurationManagerAttributes { Browsable = false })));
		CfgSkirtFollow = Config.Bind("Physics", "SkirtsFollow", true, "Skirts and other hanging garments follow the butt and thighs (by proximity). Off: only garments skinned to those parts follow, as in the original mesh physics.");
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
		CfgMeshContactSelf.SettingChanged += delegate
		{
			MeshContactSelf = CfgMeshContactSelf.Value;
		};
		CfgUnitsPerMeter = Config.Bind("Physics", "UnitsPerMeter", 1f, "Game length units per metre (HS2 = 10, Koikatsu = 1). Normally leave it as it is.");
		CfgTangentUpdateInterval = Config.Bind("Physics", "TangentUpdateInterval", 3, "Recompute and upload the mesh tangents once every N frames (1 = every frame).");
		CfgClothLowImpactInterval = Config.Bind("Physics", "ClothLowImpactInterval", 3, "Clothes with almost no vertices following the body (barely visible effect) are written once every N frames (1 = every frame).");
		CfgClothUpdateInterval = Config.Bind("Physics", "ClothUpdateInterval", 1, new ConfigDescription("Run clothes following (follow, normals, upload) once every N frames. 1 = every frame (default). 2-3 is lighter on slow PCs (clothes lag one frame). Hidden clothes are always skipped.", new AcceptableValueRange<int>(1, 8)));
		CfgFixedDeltaTimeOverride = Config.Bind("Physics", "FixedDeltaTimeOverride", 0f, "0 = leave it. Above 0, Time.fixedDeltaTime is set to this value (restored when the plugin stops or is switched off).");
		CfgShellSpacingMm = Config.Bind("Physics", "ShellSpacingMm", 9f, new ConfigDescription("Spacing of the simulation points (mm). Smaller is finer but much heavier. Widened automatically past ShellMaxParticles. Changing it rebuilds every character.", new AcceptableValueRange<float>(3f, 30f)));
		CfgShellMaxParticles = Config.Bind("Physics", "ShellMaxParticles", 600, new ConfigDescription("Most simulation points per body part; above it ShellSpacingMm is widened. The cost is about proportional to it. Changing it rebuilds every character.", new AcceptableValueRange<int>(64, 8000)));
		CfgShellEnvelopeStart = Config.Bind("Physics", "ShellEnvelopeStart", 0.6f, new ConfigDescription("Where the motion starts to fade towards the edge of a part (share of its radius); it is 0 at the edge.", new AcceptableValueRange<float>(0.1f, 1f)));
		CfgMorphEnabled = Config.Bind("Layers", "MorphEnabled", defaultValue: true, "Use the volume and tissue deformation. false = no jiggle deformation (the body keeps its original skin).");
		CfgWorkerThreads = Config.Bind("Physics", "WorkerThreads", DefaultWorkerThreads, new ConfigDescription("Threads for the heavy work (body and clothes deformation, normals, clothes following). 0 = no parallel work. Default: logical cores - 2 (at most 14).", new AcceptableValueRange<int>(0, 16)));
		CfgPipelineMapping = Config.Bind("Physics", "PipelineMapping", defaultValue: true, "true = apply the results to body and clothes in parallel with rendering, for the next frame (less main-thread work; characters run in parallel). false = inside the frame.");
		CfgPerformance = Config.Bind("Physics", "Performance", "Balanced", new ConfigDescription("Quality = every part at its own rate, every frame. Balanced = about a third of the cost: fewer substeps, every 2nd frame unless in a close-up. Fast = about a tenth: one substep, every 3rd frame (2nd in a close-up). Also in the window: gear -> Performance.", new AcceptableValueList<string>(SbPerfTune.ModeNames)));
		SbPerfTune.ApplyMode(Array.IndexOf(SbPerfTune.ModeNames, CfgPerformance.Value));
		CfgFrameRateFirst = Config.Bind("Physics", "FrameRateFirst", defaultValue: false, "true = when the simulation is not done by the end of the frame, show the previous result instead of waiting (only that character lags, at most 0.1 s). false (default) = wait. Favours fps in heavy scenes, with far fewer jiggle updates. Needs PipelineMapping=true.");
		CfgThreadingVerify = Config.Bind("Diagnostics", "ThreadingVerify", defaultValue: false, "Troubleshooting: compare the parallel results with a single-threaded run and log the difference. Computes twice per frame, so it is slow. Normally false.");
		CfgShellDebugBypass = Config.Bind("Diagnostics", "ShellDebugBypass", defaultValue: false, "Troubleshooting: stop the simulation and log whether the undeformed result matches the original body. Normally false.");
		CfgLiveLogPath = Config.Bind("Diagnostics", "LiveLogPath", Path.Combine(Paths.BepInExRootPath, "SoftBody_live.log"), "With the diagnostic log on, also write this plugin's log to this file (the previous one moves to .prev.log). Empty = no file.");
		CfgTuningVersion = Config.Bind("Meta", "TuningVersion", 0, "Internal value (do not change).");
		if (CfgTuningVersion.Value < 34)
		{
			int value = CfgTuningVersion.Value;
			CfgTuningVersion.Value = 34;
			if (value < 34 && CfgWorkerThreads.Value == Mathf.Clamp(Environment.ProcessorCount - 1, 0, 6))
			{
				CfgWorkerThreads.Value = DefaultWorkerThreads;
			}
			Log.LogInfo("[SoftBody] Migrated tuning settings version " + value + " → " + 34 + " (existing tuned values kept. Only new keys use defaults)");
		}
		RemoveObsoleteConfigKeys();
		UnitsPerMeter = ((CfgUnitsPerMeter.Value > 0.01f) ? CfgUnitsPerMeter.Value : 1f);
		try
		{
			SbLiveLog.Init(Log.Source, (CfgLiveLogPath != null) ? CfgLiveLogPath.Value : null);
		}
		catch (Exception ex)
		{
			Log.LogInfo("[SoftBody] Exception in SbLiveLog.Init: " + ex.Message);
		}
		ApplyFixedDeltaTimeOverride();
		LogEnvironment();
		try
		{
			CfgShellSpacingMm.SettingChanged += delegate
			{
				SbRig.RequestRebuildAllCharacters("cfg Physics/ShellSpacingMm changed (v4 s1-2)");
			};
			CfgShellMaxParticles.SettingChanged += delegate
			{
				SbRig.RequestRebuildAllCharacters("cfg Physics/ShellMaxParticles changed (v4 s1-2)");
			};
			CfgShellEnvelopeStart.SettingChanged += delegate
			{
				SbRig.RequestRebuildAllCharacters("cfg Physics/ShellEnvelopeStart changed (v4 s1-3)");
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
			SbStudioReload.Init(Harmony);
			SbFrameEnd.Ensure();
			Log.LogInfo("[SoftBody] Initialized (" + VersionLabel + "). Enabled=" + GloballyEnabled + " Layer(soft/contact)=(reserved at the first character build)");
		}
		catch (Exception ex2)
		{
			Log.LogInfo("[SoftBody] Exception during initialization: " + ex2);
		}
	}

    private void RemoveObsoleteConfigKeys()
	{
		int num = 0;
		List<string> list = new List<string>(ObsoletePhysicsKeys.Length);
		for (int i = 0; i < ObsoletePhysicsKeys.Length; i++)
		{
			try
			{
				if (Config.Remove(new ConfigDefinition("Physics", ObsoletePhysicsKeys[i])))
				{
					num++;
					list.Add(ObsoletePhysicsKeys[i]);
				}
			}
			catch
			{
			}
		}
		if (num > 0)
		{
			try
			{
				Config.Save();
			}
			catch
			{
			}
		}
		Log.LogInfo("[SoftBody] removed retired config keys from .cfg: " + num + "/" + ObsoletePhysicsKeys.Length + ((num > 0) ? ("(" + string.Join(", ", list.ToArray()) + ")") : "(none were left)"));
	}

    /*keep*/
    internal void Update()
	{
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
	}

	internal static void ApplyFixedDeltaTimeOverride()
	{
		if (CfgFixedDeltaTimeOverride == null)
		{
			return;
		}
		float value = CfgFixedDeltaTimeOverride.Value;
		if (!(value <= 0f))
		{
			if (_originalFixedDeltaTime < 0f)
			{
				_originalFixedDeltaTime = Time.fixedDeltaTime;
			}
			if (!Mathf.Approximately(Time.fixedDeltaTime, value))
			{
				Time.fixedDeltaTime = value;
				Log.LogInfo("[SoftBody] Overrode Time.fixedDeltaTime " + _originalFixedDeltaTime + " → " + value + " (for diagnostics)");
			}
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
			RestoreFixedDeltaTime();
		}
		catch
		{
		}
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

	internal static void RestoreFixedDeltaTime()
	{
		if (!(_originalFixedDeltaTime < 0f))
		{
			Time.fixedDeltaTime = _originalFixedDeltaTime;
			Log.LogInfo("[SoftBody] Restored Time.fixedDeltaTime to the original value (" + _originalFixedDeltaTime + ")");
			_originalFixedDeltaTime = -1f;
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
		Log.LogInfo("[SoftBody][Env] " + VersionLabel + " | " + DescribeLayerCfg() + " | Physics: UnitsPerMeter=" + ((CfgUnitsPerMeter != null) ? CfgUnitsPerMeter.Value : 1f) + " ClothFollowDistanceM=" + ((CfgClothFollowDistanceM != null) ? CfgClothFollowDistanceM.Value : 0.03f) + " TangentUpdateInterval=" + ((CfgTangentUpdateInterval == null) ? 1 : CfgTangentUpdateInterval.Value) + " ClothLowImpactInterval=" + ((CfgClothLowImpactInterval != null) ? CfgClothLowImpactInterval.Value : 3) + " ClothUpdateInterval=" + ((CfgClothUpdateInterval == null) ? 1 : CfgClothUpdateInterval.Value) + " FixedDeltaTimeOverride=" + ((CfgFixedDeltaTimeOverride != null) ? CfgFixedDeltaTimeOverride.Value : 0f) + " WorkerThreads=" + ((CfgWorkerThreads != null) ? CfgWorkerThreads.Value : 0) + " ShellSpacingMm=" + ((CfgShellSpacingMm != null) ? CfgShellSpacingMm.Value : 9f) + " ShellMaxParticles=" + ((CfgShellMaxParticles != null) ? CfgShellMaxParticles.Value : 600) + " ShellEnvelopeStart=" + ((CfgShellEnvelopeStart != null) ? CfgShellEnvelopeStart.Value : 0.6f) + " | Diagnostics: DebugMode=" + DiagnosticLogEnabled + " ThreadingVerify=" + (CfgThreadingVerify != null && CfgThreadingVerify.Value) + " ShellDebugBypass=" + (CfgShellDebugBypass != null && CfgShellDebugBypass.Value) + " LiveLog=" + (SbLiveLog.Enabled ? SbLiveLog.Path : "(disabled)") + " | fixedDeltaTime=" + Time.fixedDeltaTime + " logical cores=" + Environment.ProcessorCount);
		Log.LogInfo("[SoftBody] Environment constants: fixedDeltaTime=" + Time.fixedDeltaTime + " Physics.gravity=" + Physics.gravity.ToString() + " unitsPerMeter=" + UnitsPerMeter + "(constant. 1unit~" + (100f / UnitsPerMeter).ToString("F2") + "cm) TangentUpdateInterval=" + ((CfgTangentUpdateInterval == null) ? 1 : CfgTangentUpdateInterval.Value) + " ClothLowImpactInterval=" + ((CfgClothLowImpactInterval != null) ? CfgClothLowImpactInterval.Value : 2) + " WorkerThreads=" + ((CfgWorkerThreads != null) ? CfgWorkerThreads.Value : 0) + "(logical cores=" + Environment.ProcessorCount + " default=cores-2(max 14)=" + DefaultWorkerThreads + ") ThreadingVerify=" + (CfgThreadingVerify != null && CfgThreadingVerify.Value) + " | v4 Shell: spacing=" + ((CfgShellSpacingMm != null) ? CfgShellSpacingMm.Value : 7f) + "mm max particles=" + ((CfgShellMaxParticles != null) ? CfgShellMaxParticles.Value : 2000) + " envelope start=" + ((CfgShellEnvelopeStart != null) ? CfgShellEnvelopeStart.Value : 0.75f) + " ShellDebugBypass=" + (CfgShellDebugBypass != null && CfgShellDebugBypass.Value) + " Physics.reuseCollisionCallbacks=" + MfUnity.CollisionReuse);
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
