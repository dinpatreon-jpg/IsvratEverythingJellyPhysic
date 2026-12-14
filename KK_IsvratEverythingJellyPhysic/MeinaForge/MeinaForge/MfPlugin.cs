using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HS2Studio.SoftBody;
using KK_BellyThighPhysics;
using UnityEngine;

namespace MeinaForge;

/// <summary>
/// IsvratEverythingJellyPhysic: MeinaForge (window, SoftBody mesh physics,
/// contact) and EverythingJelly (27 bone zones) in one plugin. In Studio
/// everything lives in the plugin's window. Outside Studio (main game) only the Jelly
/// engine runs, with its classic Ctrl+J window, exactly like EverythingJelly.
///
/// Data ids:
///   SoftBody  "hs2.hs2studio.softbody" (SbMain.DataId) - the SoftBody plugin's,
///             so cards and scenes saved with it load here with their settings
///   Jelly     BellyThighPhysicsPlugin.GUID, also reading
///             BellyThighPhysicsPlugin.LegacyDataId where GUID's data is absent
/// </summary>
[BepInPlugin(Guid, PluginName, Version)]
[BepInDependency("marco.kkapi", BepInDependency.DependencyFlags.HardDependency)]
[BepInDependency("com.bepis.bepinex.extendedsave", BepInDependency.DependencyFlags.HardDependency)]
[BepInIncompatibility(LegacyGuid)]
public sealed class MfPlugin : BaseUnityPlugin
{
	public const string Guid = "isvrat.kk.isvrateverythingjellyphysic";

	/// <summary>The GUID a copy of this plugin may still carry: two copies
	/// under different GUIDs would both load and drive the same skeleton.</summary>
	private const string LegacyGuid = "maksim.kk.isvrateverythingjellyphysic";

	public const string PluginName = "IsvratEverythingJellyPhysic";

	public const string Version = "2.0.0";

	/// <summary>The name everywhere in the GUI. PluginName stays
	/// bare: it is also a config section name.</summary>
	public const string DisplayName = PluginName + " " + Version;

	/// <summary>The bone zones' own config file.</summary>
	private const string JellyCfg = "isvrat.kk.bellythighphysics.cfg";

	internal static MfPlugin Instance;

	internal static MfLog Log;

	internal static bool InStudio;

	/// <summary>True once the MeinaForge window (and SoftBody / contact) runs.
	/// Everything that touches Studio-only code checks this first.</summary>
	internal static bool ForgeRunning;

	/// <summary>True once SoftBody itself was booted (not blocked by an old
	/// SoftBody DLL).</summary>
	internal static bool SoftBodyRunning;

	/// <summary>Set when the stand-alone MeinaForge is installed as well.</summary>
	internal static string ForgeConflict;

	/// <summary>Set when the stand-alone EverythingJelly is installed as well.</summary>
	internal static string JellyConflict;

	private void Awake()
	{
		Instance = this;
		Log = new MfLog(Logger);
		try
		{
			InStudio = string.Equals(Paths.ProcessName, "CharaStudio", StringComparison.OrdinalIgnoreCase);
			FindConflicts();
			_notice = ConflictNotice();
			MfLog.Bind(Config);
			if (ForgeConflict != null)
			{
				Log.LogMessage("[IsvratJelly] A stand-alone mesh physics plugin is installed too (" + ForgeConflict + ") - remove it. Until then only the bone zones run, in the classic window");
			}
			if (JellyConflict != null)
			{
				Log.LogMessage("[IsvratJelly] Another copy of the bone-zone engine is installed too (" + JellyConflict + ") - remove it. Until then the bone zones stay off (two engines on one skeleton break it)");
			}
			if (InStudio && ForgeConflict == null)
			{
				try
				{
					ForgeHost.Boot(this);
					ForgeRunning = true;
				}
				catch (Exception ex)
				{
					Log.LogError("[IsvratJelly] Exception starting the Studio window / SoftBody: " + ex);
				}
			}
			if (JellyConflict == null)
			{
				try
				{
					ConfigFile config = new ConfigFile(Path.Combine(Paths.ConfigPath, JellyCfg), saveOnInit: true);
					BellyThighPhysicsPlugin.Boot(gameObject, config, Log, !ForgeRunning);
					RetireKeys(config, RetiredJellyKeys);
				}
				catch (Exception ex2)
				{
					Log.LogError("[IsvratJelly] Exception starting Jelly: " + ex2);
				}
			}
			RetireKeys(Config, RetiredKeys);
			Log.LogInfo("[IsvratJelly] Setup complete (" + PluginName + " v" + Version + ", " + (ForgeRunning ? "Studio window" : "classic window") + ")");
		}
		catch (Exception ex3)
		{
			Log.LogError("[IsvratJelly] Exception during setup: " + ex3);
		}
	}

	/// <summary>Settings this plugin no longer has, by "section|key", in
	/// this plugin's .cfg (RetiredKeys) and in the bone engine's
	/// (RetiredJellyKeys).</summary>
	private static readonly string[] RetiredKeys = new string[]
	{
		"SoftBody - General|Enabled",
		"SoftBody - Contact|BreastDentDepth", "SoftBody - Contact|BreastMovesAlong", "SoftBody - Contact|BreastSettlesAfterPassing",
		"SoftBody - Contact|LowerSteepSides", "SoftBody - Contact|BoneHoldsUpTo", "SoftBody - Contact|BoneFastestBodyMps", "SoftBody - Contact|NativeKernels",
		"SoftBody - Diagnostics|DiagnosticLog",
		"SoftBody - Meta|TuningVersion",
		"SoftBody - Physics|ClothFollowDistanceM", "SoftBody - Physics|MeshContactSelf", "SoftBody - Physics|UnitsPerMeter",
		"SoftBody - Physics|FixedDeltaTimeOverride", "SoftBody - Physics|ShellEnvelopeStart", "SoftBody - Physics|TangentUpdateInterval",
		"UI|StrengthMax", "UI|WindowX", "UI|WindowY", "UI|WindowWidth", "UI|WindowHeight", "UI|InlineHelp", "UI|LastMode", "UI|PinShortcut", "UI|Language",
		PluginName + "|Mesh SoftBody on by default"
	};

	private static readonly string[] RetiredJellyKeys = new string[]
	{
		"Advanced|Anchor self-heal", "Advanced|Limits baseline", "Advanced|Limits reset", "Advanced|Re-apply before render",
		"General|Master default restored", "General|Diagnostic logging", "General|Affect males",
		PluginName + "|SoftBody takes over breast, butt and thighs"
	};

	/// <summary>
	/// Takes settings this plugin no longer has out of a .cfg file. BepInEx
	/// keeps a key no plugin binds in the file for good; each given key that
	/// is in the file and not bound by a live setting is bound, removed, and
	/// the file saved once.
	/// </summary>
	private static void RetireKeys(ConfigFile file, string[] keys)
	{
		if (file == null || keys == null)
		{
			return;
		}
		try
		{
			if (!File.Exists(file.ConfigFilePath))
			{
				return;
			}
			HashSet<string> present = new HashSet<string>();
			string section = null;
			foreach (string raw in File.ReadAllLines(file.ConfigFilePath))
			{
				string t = raw.Trim();
				if (t.StartsWith("[") && t.EndsWith("]"))
				{
					section = t.Substring(1, t.Length - 2);
				}
				else if (section != null && t.Length > 0 && t[0] != '#')
				{
					int eq = t.IndexOf('=');
					if (eq > 0)
					{
						present.Add(section + "|" + t.Substring(0, eq).Trim());
					}
				}
			}
			List<string> gone = new List<string>();
			bool saveOnSet = file.SaveOnConfigSet;
			file.SaveOnConfigSet = false;
			try
			{
				foreach (string k in keys)
				{
					int bar = k.IndexOf('|');
					if (bar <= 0 || !present.Contains(k))
					{
						continue;
					}
					ConfigDefinition def = new ConfigDefinition(k.Substring(0, bar), k.Substring(bar + 1));
					if (file.ContainsKey(def))
					{
						continue;
					}
					file.Bind(def, "", new ConfigDescription("Not used."));
					if (file.Remove(def))
					{
						gone.Add(k.Replace("|", ": "));
					}
				}
			}
			finally
			{
				file.SaveOnConfigSet = saveOnSet;
			}
			if (gone.Count > 0)
			{
				file.Save();
				Log.LogInfo("[IsvratJelly] Settings this version no longer has, taken out of " + Path.GetFileName(file.ConfigFilePath) + ": " + string.Join(", ", gone.ToArray()));
			}
		}
		catch (Exception ex)
		{
			Log.LogInfo("[IsvratJelly] Old settings left in " + Path.GetFileName(file.ConfigFilePath) + ": " + ex.Message);
		}
	}

	private static void FindConflicts()
	{
		string own = null;
		try
		{
			own = Path.GetFullPath(typeof(MfPlugin).Assembly.Location);
		}
		catch
		{
		}
		try
		{
			string[] files = Directory.GetFiles(Paths.PluginPath, "*.dll", SearchOption.AllDirectories);
			foreach (string text in files)
			{
				string fileName = Path.GetFileName(text);
				if (own != null && string.Equals(Path.GetFullPath(text), own, StringComparison.OrdinalIgnoreCase))
				{
					continue;
				}
				if (string.Equals(fileName, "KK_MeinaForge.dll", StringComparison.OrdinalIgnoreCase) || string.Equals(fileName, "MeinaForge.dll", StringComparison.OrdinalIgnoreCase))
				{
					ForgeConflict = fileName;
				}
				else if (string.Equals(fileName, "KK_EverythingJelly.dll", StringComparison.OrdinalIgnoreCase))
				{
					JellyConflict = fileName;
				}
				else if (string.Equals(fileName, "KK_MeinaJelly.dll", StringComparison.OrdinalIgnoreCase))
				{
					// This plugin under another file name: both copies would
					// drive the same bones and meshes.
					ForgeConflict = fileName;
					JellyConflict = fileName;
				}
			}
		}
		catch
		{
		}
	}

	private void OnDestroy()
	{
		if (ForgeRunning)
		{
			ForgeHost.Shutdown();
		}
		if (Instance == this)
		{
			Instance = null;
		}
	}

	private void Update()
	{
		if (ForgeRunning)
		{
			ForgeHost.Update();
		}
	}

	/// <summary>A conflict, told on screen (the log is written only in
	/// Debug mode, so it alone would hide it); null once OK is pressed.</summary>
	private string _notice;

	private Rect _noticeRect;

	private const int NoticeWindowId = 0x4A454C59;

	private static string ConflictNotice()
	{
		if (ForgeConflict != null && ForgeConflict == JellyConflict)
		{
			return "Another copy of this plugin is installed too (" + ForgeConflict + "). Remove it from BepInEx\\plugins. Until then this plugin stays off: two copies would drive the same bones and meshes.";
		}
		string text = null;
		if (ForgeConflict != null)
		{
			text = "A stand-alone mesh physics plugin is installed too (" + ForgeConflict + "). Remove it from BepInEx\\plugins. Until then the mesh physics stays off; only the bone zones run, in the classic window.";
		}
		if (JellyConflict != null)
		{
			text = ((text != null) ? (text + "\n\n") : "") + "Another copy of the bone-zone engine is installed too (" + JellyConflict + "). Remove it from BepInEx\\plugins. Until then the bone zones stay off: two engines on one skeleton break it.";
		}
		return text;
	}

	private void OnGUI()
	{
		if (_notice != null)
		{
			if (_noticeRect.width <= 0f)
			{
				float w = Mathf.Min(560f, Screen.width - 40f);
				_noticeRect = new Rect((Screen.width - w) / 2f, Screen.height * 0.25f, w, 10f);
			}
			_noticeRect = GUILayout.Window(NoticeWindowId, _noticeRect, DrawNotice, DisplayName);
		}
		if (ForgeRunning)
		{
			ForgeHost.OnGUI();
		}
	}

	private void DrawNotice(int id)
	{
		GUILayout.Label(_notice ?? "");
		GUILayout.BeginHorizontal();
		GUILayout.FlexibleSpace();
		if (GUILayout.Button("OK", GUILayout.Width(90f)))
		{
			_notice = null;
		}
		GUILayout.EndHorizontal();
		GUI.DragWindow();
	}
}

/// <summary>
/// Every call into the MeinaForge window / SoftBody code, kept out of
/// <see cref="MfPlugin"/>'s own methods. That code is written against Studio;
/// Mono compiles a method together with every type it touches, so the main
/// game must never compile a method that mentions it. The methods here are
/// only ever reached when <see cref="MfPlugin.ForgeRunning"/> (Studio).
/// </summary>
internal static class ForgeHost
{
	[MethodImpl(MethodImplOptions.NoInlining)]
	internal static void Boot(MfPlugin plugin)
	{
		MfInputBlocker.Init();
		MfShell.Init(plugin);
		string text = FindLegacySoftBodyDll();
		if (text != null)
		{
			MfPlugin.Log.LogInfo("[IsvratJelly] Old SoftBody version detected; SoftBody mode not started: " + text);
		}
		else
		{
			SbMain.Boot(plugin.gameObject, plugin.Config, MfPlugin.Log);
			MfPlugin.SoftBodyRunning = true;
		}
	}

	/// <summary>A text field has the keyboard: shortcuts wait.</summary>
	[MethodImpl(MethodImplOptions.NoInlining)]
	internal static bool TypingInField()
	{
		return MfShell.TypingInField();
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	internal static void Shutdown()
	{
		MfInputBlocker.Shutdown();
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	internal static void Update()
	{
		long at = System.Diagnostics.Stopwatch.GetTimestamp();
		try
		{
			MfShell.OnUpdate();
		}
		catch (Exception ex)
		{
			MfPlugin.Log.LogInfo("[IsvratJelly] Exception in Update: " + ex.Message);
		}
		SbMain.PerfGuiMs += GuiMs(at);
	}

	private static float GuiMs(long at)
	{
		return (float)((double)(System.Diagnostics.Stopwatch.GetTimestamp() - at) * 1000.0 / (double)System.Diagnostics.Stopwatch.Frequency);
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	internal static void OnGUI()
	{
		long at = System.Diagnostics.Stopwatch.GetTimestamp();
		try
		{
			MfShell.OnGUI();
		}
		catch (ExitGUIException)
		{
			throw;
		}
		catch (Exception ex)
		{
			MfPlugin.Log.LogInfo("[IsvratJelly] Exception in OnGUI: " + ex.Message);
		}
		finally
		{
			SbMain.PerfGuiMs += GuiMs(at);
		}
	}

	/// <summary>The panel's extras as scene data.</summary>
	[MethodImpl(MethodImplOptions.NoInlining)]
	internal static Dictionary<string, object> ExportExtras()
	{
		Dictionary<string, object> dictionary = new Dictionary<string, object>();
		dictionary["mc"] = HS2Studio.SoftBody.SbMain.MeshContact;
		dictionary["sk"] = HS2Studio.SoftBody.SbMain.SkirtFollow;
		dictionary["ac"] = HS2Studio.SoftBody.SbMain.AccessoryFollow;
		if (HS2Studio.SoftBody.SbMain.CfgClothReachM != null)
		{
			dictionary["cr"] = HS2Studio.SoftBody.SbMain.CfgClothReachM.Value;
		}
		if (HS2Studio.SoftBody.SbMain.CfgContactThickMm != null)
		{
			dictionary["ct"] = HS2Studio.SoftBody.SbMain.CfgContactThickMm.Value;
			dictionary["cd"] = HS2Studio.SoftBody.SbMain.CfgContactDeepCm.Value;
			dictionary["cg"] = HS2Studio.SoftBody.SbMain.CfgContactGiveWay.Value;
		}
		if (HS2Studio.SoftBody.SbMain.CfgBend != null)
		{
			dictionary["cs"] = HS2Studio.SoftBody.SbMain.CfgContactStartMm.Value;
			dictionary["cb"] = HS2Studio.SoftBody.SbMain.CfgBend.Value;
			dictionary["cbr"] = HS2Studio.SoftBody.SbMain.CfgBendReachCm.Value;
			dictionary["cbb"] = HS2Studio.SoftBody.SbMain.CfgBendBulge.Value;
			dictionary["cbw"] = HS2Studio.SoftBody.SbMain.CfgBendBounce.Value;
			dictionary["cbs"] = HS2Studio.SoftBody.SbMain.CfgBendSpringHz.Value;
			dictionary["cbg"] = HS2Studio.SoftBody.SbMain.CfgBoneGuard.Value;
		}
		if (HS2Studio.SoftBody.SbMain.CfgDentWidth != null)
		{
			dictionary["cdw"] = HS2Studio.SoftBody.SbMain.CfgDentWidth.Value;
			dictionary["css"] = HS2Studio.SoftBody.SbMain.CfgSideSlipMm.Value;
			dictionary["cdf"] = HS2Studio.SoftBody.SbMain.CfgDeepFollow.Value;
			dictionary["cmm"] = HS2Studio.SoftBody.SbMain.CfgMoveMax.Value;
			dictionary["crg"] = HS2Studio.SoftBody.SbMain.CfgRootGive.Value;
			dictionary["csw"] = HS2Studio.SoftBody.SbMain.CfgSwingCalm.Value;
		}
		if (HS2Studio.SoftBody.SbMain.CfgThrownMm != null)
		{
			dictionary["cku"] = HS2Studio.SoftBody.SbMain.CfgKeepsUpMm.Value;
			dictionary["cth"] = HS2Studio.SoftBody.SbMain.CfgThrownMm.Value;
			if (HS2Studio.SoftBody.SbMain.CfgFlattens != null)
			{
				dictionary["cdk"] = HS2Studio.SoftBody.SbMain.CfgDentsFirstMm.Value;
				dictionary["cfl"] = HS2Studio.SoftBody.SbMain.CfgFlattens.Value;
			}
		}
		if (HS2Studio.SoftBody.SbMain.CfgLowerPass != null)
		{
			dictionary["lfr"] = HS2Studio.SoftBody.SbMain.CfgLowerReachCm.Value;
			dictionary["lbk"] = HS2Studio.SoftBody.SbMain.CfgLowerBendRate.Value;
			dictionary["lbh"] = HS2Studio.SoftBody.SbMain.CfgLowerHoldS.Value;
			dictionary["lsb"] = HS2Studio.SoftBody.SbMain.CfgLowerBackCm.Value;
			dictionary["lgi"] = HS2Studio.SoftBody.SbMain.CfgLowerGuardIn.Value;
			dictionary["lga"] = HS2Studio.SoftBody.SbMain.CfgLowerGuardSide.Value;
			dictionary["lpt"] = HS2Studio.SoftBody.SbMain.CfgLowerPass.Value;
			if (HS2Studio.SoftBody.SbMain.CfgLowerSwingZeta != null)
			{
				dictionary["lsh"] = HS2Studio.SoftBody.SbMain.CfgLowerSwingHz.Value;
				dictionary["lsz"] = HS2Studio.SoftBody.SbMain.CfgLowerSwingZeta.Value;
			}
		}
		if (HS2Studio.SoftBody.SbMain.CfgBoneCarry != null)
		{
			dictionary["blg"] = HS2Studio.SoftBody.SbMain.CfgBoneLetGoS.Value;
			dictionary["bku"] = HS2Studio.SoftBody.SbMain.CfgBoneKeepsUp.Value;
			dictionary["bcs"] = HS2Studio.SoftBody.SbMain.CfgBoneCarry.Value;
		}
		if (KK_BellyThighPhysics.BellyThighPhysicsPlugin.BoneContact != null)
		{
			dictionary["bc"] = KK_BellyThighPhysics.BellyThighPhysicsPlugin.BoneContact.Value;
		}
		if (KK_BellyThighPhysics.BellyThighPhysicsPlugin.SwingIkJoints != null)
		{
			dictionary["ik"] = KK_BellyThighPhysics.BellyThighPhysicsPlugin.SwingIkJoints.Value;
		}
		return dictionary;
	}

	/// <summary>The config entries behind the panel's extras (what a scene
	/// sets with ImportExtras).</summary>
	[MethodImpl(MethodImplOptions.NoInlining)]
	internal static List<ConfigEntryBase> ExtraEntries()
	{
		return new List<ConfigEntryBase>
		{
			HS2Studio.SoftBody.SbMain.CfgMeshContact,
			HS2Studio.SoftBody.SbMain.CfgSkirtFollow,
			HS2Studio.SoftBody.SbMain.CfgAccessoryFollow,
			HS2Studio.SoftBody.SbMain.CfgClothReachM,
			HS2Studio.SoftBody.SbMain.CfgContactThickMm,
			HS2Studio.SoftBody.SbMain.CfgContactDeepCm,
			HS2Studio.SoftBody.SbMain.CfgContactGiveWay,
			HS2Studio.SoftBody.SbMain.CfgContactStartMm,
			HS2Studio.SoftBody.SbMain.CfgBend,
			HS2Studio.SoftBody.SbMain.CfgBendReachCm,
			HS2Studio.SoftBody.SbMain.CfgBendBulge,
			HS2Studio.SoftBody.SbMain.CfgBendBounce,
			HS2Studio.SoftBody.SbMain.CfgBendSpringHz,
			HS2Studio.SoftBody.SbMain.CfgBoneGuard,
			HS2Studio.SoftBody.SbMain.CfgDentWidth,
			HS2Studio.SoftBody.SbMain.CfgSideSlipMm,
			HS2Studio.SoftBody.SbMain.CfgDeepFollow,
			HS2Studio.SoftBody.SbMain.CfgMoveMax,
			HS2Studio.SoftBody.SbMain.CfgRootGive,
			HS2Studio.SoftBody.SbMain.CfgSwingCalm,
			HS2Studio.SoftBody.SbMain.CfgKeepsUpMm,
			HS2Studio.SoftBody.SbMain.CfgThrownMm,
			HS2Studio.SoftBody.SbMain.CfgDentsFirstMm,
			HS2Studio.SoftBody.SbMain.CfgFlattens,
			HS2Studio.SoftBody.SbMain.CfgLowerReachCm,
			HS2Studio.SoftBody.SbMain.CfgLowerBendRate,
			HS2Studio.SoftBody.SbMain.CfgLowerHoldS,
			HS2Studio.SoftBody.SbMain.CfgLowerBackCm,
			HS2Studio.SoftBody.SbMain.CfgLowerGuardIn,
			HS2Studio.SoftBody.SbMain.CfgLowerGuardSide,
			HS2Studio.SoftBody.SbMain.CfgLowerPass,
			HS2Studio.SoftBody.SbMain.CfgLowerSwingHz,
			HS2Studio.SoftBody.SbMain.CfgLowerSwingZeta,
			HS2Studio.SoftBody.SbMain.CfgBoneLetGoS,
			HS2Studio.SoftBody.SbMain.CfgBoneKeepsUp,
			HS2Studio.SoftBody.SbMain.CfgBoneCarry,
			KK_BellyThighPhysics.BellyThighPhysicsPlugin.BoneContact,
			KK_BellyThighPhysics.BellyThighPhysicsPlugin.SwingIkJoints,
		};
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	internal static void ImportExtras(System.Collections.IDictionary d)
	{
		if (d == null)
		{
			return;
		}
		SetBool(d, "mc", HS2Studio.SoftBody.SbMain.CfgMeshContact);
		SetBool(d, "sk", HS2Studio.SoftBody.SbMain.CfgSkirtFollow);
		SetBool(d, "ac", HS2Studio.SoftBody.SbMain.CfgAccessoryFollow);
		SetBool(d, "bc", KK_BellyThighPhysics.BellyThighPhysicsPlugin.BoneContact);
		SetBool(d, "ik", KK_BellyThighPhysics.BellyThighPhysicsPlugin.SwingIkJoints);
		SetFloat(d, "cr", HS2Studio.SoftBody.SbMain.CfgClothReachM);
		SetFloat(d, "ct", HS2Studio.SoftBody.SbMain.CfgContactThickMm);
		SetFloat(d, "cd", HS2Studio.SoftBody.SbMain.CfgContactDeepCm);
		SetFloat(d, "cg", HS2Studio.SoftBody.SbMain.CfgContactGiveWay);
		SetFloat(d, "cs", HS2Studio.SoftBody.SbMain.CfgContactStartMm);
		SetFloat(d, "cb", HS2Studio.SoftBody.SbMain.CfgBend);
		SetFloat(d, "cbr", HS2Studio.SoftBody.SbMain.CfgBendReachCm);
		SetFloat(d, "cbb", HS2Studio.SoftBody.SbMain.CfgBendBulge);
		SetFloat(d, "cbw", HS2Studio.SoftBody.SbMain.CfgBendBounce);
		SetFloat(d, "cbs", HS2Studio.SoftBody.SbMain.CfgBendSpringHz);
		SetFloat(d, "cbg", HS2Studio.SoftBody.SbMain.CfgBoneGuard);
		SetFloat(d, "cdw", HS2Studio.SoftBody.SbMain.CfgDentWidth);
		SetFloat(d, "css", HS2Studio.SoftBody.SbMain.CfgSideSlipMm);
		SetFloat(d, "cdf", HS2Studio.SoftBody.SbMain.CfgDeepFollow);
		SetFloat(d, "cmm", HS2Studio.SoftBody.SbMain.CfgMoveMax);
		SetFloat(d, "crg", HS2Studio.SoftBody.SbMain.CfgRootGive);
		SetFloat(d, "csw", HS2Studio.SoftBody.SbMain.CfgSwingCalm);
		SetFloat(d, "cku", HS2Studio.SoftBody.SbMain.CfgKeepsUpMm);
		SetFloat(d, "cth", HS2Studio.SoftBody.SbMain.CfgThrownMm);
		SetFloat(d, "cdk", HS2Studio.SoftBody.SbMain.CfgDentsFirstMm);
		SetFloat(d, "cfl", HS2Studio.SoftBody.SbMain.CfgFlattens);
		SetFloat(d, "lfr", HS2Studio.SoftBody.SbMain.CfgLowerReachCm);
		SetFloat(d, "lbk", HS2Studio.SoftBody.SbMain.CfgLowerBendRate);
		SetFloat(d, "lbh", HS2Studio.SoftBody.SbMain.CfgLowerHoldS);
		SetFloat(d, "lsb", HS2Studio.SoftBody.SbMain.CfgLowerBackCm);
		SetFloat(d, "lgi", HS2Studio.SoftBody.SbMain.CfgLowerGuardIn);
		SetFloat(d, "lga", HS2Studio.SoftBody.SbMain.CfgLowerGuardSide);
		SetFloat(d, "lpt", HS2Studio.SoftBody.SbMain.CfgLowerPass);
		SetFloat(d, "lsh", HS2Studio.SoftBody.SbMain.CfgLowerSwingHz);
		SetFloat(d, "lsz", HS2Studio.SoftBody.SbMain.CfgLowerSwingZeta);
		SetFloat(d, "blg", HS2Studio.SoftBody.SbMain.CfgBoneLetGoS);
		SetFloat(d, "bku", HS2Studio.SoftBody.SbMain.CfgBoneKeepsUp);
		SetFloat(d, "bcs", HS2Studio.SoftBody.SbMain.CfgBoneCarry);
	}

	private static void SetFloat(System.Collections.IDictionary d, string key, BepInEx.Configuration.ConfigEntry<float> entry)
	{
		if (entry == null || !d.Contains(key))
		{
			return;
		}
		try
		{
			float num = Convert.ToSingle(d[key]);
			if (Math.Abs(entry.Value - num) > 0.0001f)
			{
				entry.Value = num;
			}
		}
		catch
		{
		}
	}

	private static void SetBool(System.Collections.IDictionary d, string key, BepInEx.Configuration.ConfigEntry<bool> entry)
	{
		if (entry == null || !d.Contains(key))
		{
			return;
		}
		try
		{
			bool flag = Convert.ToBoolean(d[key]);
			if (entry.Value != flag)
			{
				entry.Value = flag;
			}
		}
		catch
		{
		}
	}

	/// <summary>Opens / closes the plugin's window (Ctrl+J).</summary>
	[MethodImpl(MethodImplOptions.NoInlining)]
	internal static void ToggleJellyTab()
	{
		// Opens or closes the plugin's window.
		MfShell.ToggleQuick();
	}

	private static string FindLegacySoftBodyDll()
	{
		try
		{
			string[] files = Directory.GetFiles(Paths.PluginPath, "*.dll", SearchOption.AllDirectories);
			foreach (string text in files)
			{
				if (Path.GetFileName(text).StartsWith("HS2Studio_SoftBody", StringComparison.OrdinalIgnoreCase) || string.Equals(Path.GetFileName(text), "HS2SoftBody.dll", StringComparison.OrdinalIgnoreCase) || Path.GetFileName(text).StartsWith("StudioME9_SoftBody", StringComparison.OrdinalIgnoreCase))
				{
					return text;
				}
			}
		}
		catch
		{
		}
		return null;
	}
}
