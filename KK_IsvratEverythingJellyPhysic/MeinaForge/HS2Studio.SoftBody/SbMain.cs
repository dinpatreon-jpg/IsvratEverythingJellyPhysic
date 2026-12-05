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

	private static ManualLogSource _bootLog;

	private SbConfig Config;

	internal static ManualLogSource Log;

	internal static bool GloballyEnabled = true;

	internal static ConfigEntry<bool> CfgDiagnosticLog;

	internal static ConfigEntry<float> CfgClothFollowDistanceM;

	internal static ConfigEntry<float> CfgClothReachM;

	internal static ConfigEntry<bool> CfgMeshContact;

	internal static ConfigEntry<bool> CfgMeshContactSelf;

	/// <summary>Contact for the tissue lattice (butt, thighs, calves, arms) -
	/// cached here because the lattice runs on worker threads.</summary>
	internal static bool MeshContact = false;

	internal static bool MeshContactSelf = true;

	/// <summary>1.0.16: running total (ms) of the window's OnGUI and Update,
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
		return Mathf.Clamp(Mathf.Max(num, num2), 0.005f, 0.15f);
	}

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

	internal static bool DiagnosticLogEnabled
	{
		get
		{
			if (CfgDiagnosticLog != null)
			{
				return CfgDiagnosticLog.Value;
			}
			return false;
		}
	}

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

	internal static SbMain Boot(GameObject host, ConfigFile config, ManualLogSource log)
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
		CfgDiagnosticLog = Config.Bind("Diagnostics", "DiagnosticLog", defaultValue: false, "Detailed log for troubleshooting, into the BepInEx log (and the LiveLogPath file). When off, the start-up summary and problem notices are still logged.");
		CfgClothFollowDistanceM = Config.Bind("Physics", "ClothFollowDistanceM", 0.03f, "How close a clothing vertex must be to a body vertex to follow it (metres).");
		CfgClothReachM = Config.Bind("Physics", "ClothesReachM", 0.07f, "Clothes reach (metres): garment vertices this close to soft flesh move with it - skirts over the butt, loose tops over the belly. Larger = fewer clip-throughs, a little more CPU.");
		CfgClothReachM.SettingChanged += delegate
		{
			SbRig.RequestRebuildAllCharacters("cfg Physics/ClothesReachM changed");
		};
		CfgMeshContact = Config.Bind("Physics", "MeshContact", false, "Butt, thighs, calves and arms (mesh) are dented by the bodies touching them - other characters and the character's own hands - and take their push, then spring back. The breasts have their own contact (Breasts -> Contact).");
		CfgMeshContactSelf = Config.Bind("Physics", "MeshContactSelf", true, "The character's own hands, forearms and feet dent its own butt and legs too.");
		MeshContact = CfgMeshContact.Value;
		MeshContactSelf = CfgMeshContactSelf.Value;
		SbSelfTest.Bind(Config.Bind("Diagnostics", "SelfTestCmd", "", SbSelfTest.Help));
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
			SbLiveLog.Init(Log, (CfgLiveLogPath != null) ? CfgLiveLogPath.Value : null);
		}
		catch (Exception ex)
		{
			Log.LogInfo("[SoftBody] R32-6 Exception in SbLiveLog.Init: " + ex.Message);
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
				SbSkin.ResetWorkerHangFatal("cfg Physics/WorkerThreads changed (R15-1)");
			};
			CfgMorphEnabled.SettingChanged += delegate
			{
				LogLayerSwitch("MorphEnabled");
			};
			SbWorkers.Ensure(CfgWorkerThreads.Value);
			SbUI.Init();
			SbRig.InitHarmony(Harmony);
			SbRenderSync.Init(Harmony);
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
		Log.LogInfo("[SoftBody] R21 low-7: removed config keys retired in v4 from .cfg: " + num + "/" + ObsoletePhysicsKeys.Length + ((num > 0) ? ("(" + string.Join(", ", list.ToArray()) + ")") : "(none were left)"));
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

	// Unity messages (called by name - restored 1.0.2 after a cleanup pass
	// removed them as "unused").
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
		Log.LogInfo("[SoftBody][Env] " + VersionLabel + " | " + DescribeLayerCfg() + " | Physics: UnitsPerMeter=" + ((CfgUnitsPerMeter != null) ? CfgUnitsPerMeter.Value : 1f) + " ClothFollowDistanceM=" + ((CfgClothFollowDistanceM != null) ? CfgClothFollowDistanceM.Value : 0.03f) + " TangentUpdateInterval=" + ((CfgTangentUpdateInterval == null) ? 1 : CfgTangentUpdateInterval.Value) + " ClothLowImpactInterval=" + ((CfgClothLowImpactInterval != null) ? CfgClothLowImpactInterval.Value : 3) + " ClothUpdateInterval=" + ((CfgClothUpdateInterval == null) ? 1 : CfgClothUpdateInterval.Value) + " FixedDeltaTimeOverride=" + ((CfgFixedDeltaTimeOverride != null) ? CfgFixedDeltaTimeOverride.Value : 0f) + " WorkerThreads=" + ((CfgWorkerThreads != null) ? CfgWorkerThreads.Value : 0) + " ShellSpacingMm=" + ((CfgShellSpacingMm != null) ? CfgShellSpacingMm.Value : 9f) + " ShellMaxParticles=" + ((CfgShellMaxParticles != null) ? CfgShellMaxParticles.Value : 600) + " ShellEnvelopeStart=" + ((CfgShellEnvelopeStart != null) ? CfgShellEnvelopeStart.Value : 0.6f) + " | Diagnostics: DiagnosticLog=" + (CfgDiagnosticLog != null && CfgDiagnosticLog.Value) + " ThreadingVerify=" + (CfgThreadingVerify != null && CfgThreadingVerify.Value) + " ShellDebugBypass=" + (CfgShellDebugBypass != null && CfgShellDebugBypass.Value) + " LiveLog=" + (SbLiveLog.Enabled ? SbLiveLog.Path : "(disabled)") + " | fixedDeltaTime=" + Time.fixedDeltaTime + " logical cores=" + Environment.ProcessorCount);
		Log.LogInfo("[SoftBody] Environment constants: fixedDeltaTime=" + Time.fixedDeltaTime + " Physics.gravity=" + Physics.gravity.ToString() + " unitsPerMeter=" + UnitsPerMeter + "(constant. 1unit~" + (100f / UnitsPerMeter).ToString("F2") + "cm) TangentUpdateInterval=" + ((CfgTangentUpdateInterval == null) ? 1 : CfgTangentUpdateInterval.Value) + " ClothLowImpactInterval(R5-7)=" + ((CfgClothLowImpactInterval != null) ? CfgClothLowImpactInterval.Value : 2) + " WorkerThreads(R13-3)=" + ((CfgWorkerThreads != null) ? CfgWorkerThreads.Value : 0) + "(logical cores=" + Environment.ProcessorCount + " default=cores-2(max 14)=" + DefaultWorkerThreads + ") ThreadingVerify=" + (CfgThreadingVerify != null && CfgThreadingVerify.Value) + " | v4 Shell: spacing=" + ((CfgShellSpacingMm != null) ? CfgShellSpacingMm.Value : 7f) + "mm max particles=" + ((CfgShellMaxParticles != null) ? CfgShellMaxParticles.Value : 2000) + " envelope start=" + ((CfgShellEnvelopeStart != null) ? CfgShellEnvelopeStart.Value : 0.75f) + " ShellDebugBypass(R22-A)=" + (CfgShellDebugBypass != null && CfgShellDebugBypass.Value) + " Physics.reuseCollisionCallbacks=" + MfUnity.CollisionReuse);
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
