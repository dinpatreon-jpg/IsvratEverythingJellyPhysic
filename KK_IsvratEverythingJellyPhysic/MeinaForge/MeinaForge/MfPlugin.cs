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
/// IsvratEverythingJellyPhysic: MeinaForge (window, SoftBody mesh physics for
/// breast / butt / thighs, contact, MFNative) and EverythingJelly (27 bone zones)
/// in one plugin. In Studio everything lives in the MeinaForge window - the
/// SoftBody tab and the Jelly tab. Outside Studio (main game) only the Jelly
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
	/// under different GUIDs would both load and drive the same skeleton.
	/// Its config file is moved to this plugin's (CarryOverConfig).</summary>
	private const string LegacyGuid = "maksim.kk.isvrateverythingjellyphysic";

	public const string PluginName = "IsvratEverythingJellyPhysic";

	public const string Version = "1.0";

	/// <summary>The name everywhere in the GUI. PluginName stays
	/// bare: it is also a config section name.</summary>
	public const string DisplayName = PluginName + " " + Version;

	/// <summary>The bone zones' own config file.</summary>
	private const string JellyCfg = "isvrat.kk.bellythighphysics.cfg";

	/// <summary>The bone zones' config under the legacy data id (also
	/// EverythingJelly's): moved to JellyCfg while that does not exist, so the
	/// zone defaults tuned there carry straight over.</summary>
	private const string LegacyJellyCfg = BellyThighPhysicsPlugin.LegacyDataId + ".cfg";

	internal static MfPlugin Instance;

	internal static MfLog Log;

	internal static bool InStudio;

	/// <summary>True once the MeinaForge window (and SoftBody / contact) runs.
	/// Everything that touches Studio-only code checks this first.</summary>
	internal static bool ForgeRunning;

	/// <summary>True once SoftBody itself was booted (not blocked by an old
	/// SoftBody DLL).</summary>
	internal static bool SoftBodyRunning;

	private static BepInEx.Configuration.ConfigEntry<bool> _meshOnByDefault;

	/// <summary>Characters without SoftBody data start with the mesh on for
	/// breasts / butt / thighs (see SbChara.MeshOnByDefault).</summary>
	internal static bool MeshOnByDefault
	{
		get
		{
			if (_meshOnByDefault != null)
			{
				return _meshOnByDefault.Value;
			}
			return true;
		}
		set
		{
			if (_meshOnByDefault != null)
			{
				_meshOnByDefault.Value = value;
			}
		}
	}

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
			// Settings carried over before anything is bound here: binding
			// creates this plugin's config file, and the carry-over never
			// writes over one that exists.
			string carried = (ForgeConflict == null) ? CarryOverConfig(Config) : null;
			MfLog.Bind(Config);
			if (carried != null)
			{
				Log.LogInfo(carried);
			}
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
					MoveConfigFile(LegacyJellyCfg, JellyCfg);
					ConfigFile config = new ConfigFile(Path.Combine(Paths.ConfigPath, JellyCfg), saveOnInit: true);
					BellyThighPhysicsPlugin.Boot(gameObject, config, Log, !ForgeRunning);
				}
				catch (Exception ex2)
				{
					Log.LogError("[IsvratJelly] Exception starting Jelly: " + ex2);
				}
			}
			Log.LogInfo("[IsvratJelly] Setup complete (" + PluginName + " v" + Version + ", " + (ForgeRunning ? "Studio window" : "classic window") + ")");
		}
		catch (Exception ex3)
		{
			Log.LogError("[IsvratJelly] Exception during setup: " + ex3);
		}
	}

	private const string LegacySoftBodyCfg = "hs2.hs2studio.softbody.cfg";

	private const string ForgeCfg = "meinaforge.cfg";

	/// <summary>
	/// Carries settings over while this plugin has no config file at all (an
	/// existing file is never written over, whatever is in it): the file under
	/// LegacyGuid is moved to this plugin's name; failing that, the settings of
	/// the stand-alone MeinaForge (meinaforge.cfg is the same layout) or the
	/// SoftBody plugin are copied - those files are only read. Returns the line
	/// for the log (null: nothing carried).
	/// </summary>
	private static string CarryOverConfig(ConfigFile config)
	{
		string configFilePath = config.ConfigFilePath;
		try
		{
			if (File.Exists(configFilePath))
			{
				return null;
			}
			string own = Path.Combine(Paths.ConfigPath, LegacyGuid + ".cfg");
			if (File.Exists(own))
			{
				File.Move(own, configFilePath);
				config.Reload();
				return "[IsvratJelly] Settings file renamed to " + Path.GetFileName(configFilePath);
			}
			string forge = Path.Combine(Paths.ConfigPath, ForgeCfg);
			string legacy = Path.Combine(Paths.ConfigPath, LegacySoftBodyCfg);
			string text;
			string from;
			if (File.Exists(forge))
			{
				text = File.ReadAllText(forge);
				from = ForgeCfg;
			}
			else if (File.Exists(legacy))
			{
				text = MfConfigMigration.Transform(File.ReadAllText(legacy), 46f);
				from = LegacySoftBodyCfg;
			}
			else
			{
				return null;
			}
			using (FileStream stream = new FileStream(configFilePath, FileMode.CreateNew, FileAccess.Write))
			{
				using (StreamWriter writer = new StreamWriter(stream))
				{
					writer.Write(text);
				}
			}
			config.Reload();
			return "[IsvratJelly] Carried over the settings of " + from + " (that file is left as it is)";
		}
		catch (Exception ex)
		{
			return "[IsvratJelly] Could not carry over old settings (starting with defaults): " + ex.GetType().Name;
		}
	}

	/// <summary>Renames a config file to the name this plugin uses, while no
	/// file of that name exists. Nothing else is touched.</summary>
	private static void MoveConfigFile(string from, string to)
	{
		try
		{
			string src = Path.Combine(Paths.ConfigPath, from);
			string dst = Path.Combine(Paths.ConfigPath, to);
			if (!File.Exists(dst) && File.Exists(src))
			{
				File.Move(src, dst);
				Log.LogInfo("[IsvratJelly] Settings file renamed to " + to);
			}
		}
		catch (Exception ex)
		{
			Log.LogWarning("[IsvratJelly] Could not rename a settings file (" + ex.GetType().Name + ") - the bone zones start with defaults");
		}
	}

	internal static void BindMeshDefault(ConfigFile config)
	{
		_meshOnByDefault = config.Bind(PluginName, "Mesh SoftBody on by default", true, "Characters that carry no SoftBody data start with the mesh physics ON for breasts, butt, thighs, calves and arms. Saved data always wins.");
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
					// The same plugin under its old name: both copies would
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
		MfPlugin.BindMeshDefault(plugin.Config);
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
		dictionary["ms"] = HS2Studio.SoftBody.SbMain.MeshContactSelf;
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
			HS2Studio.SoftBody.SbMain.CfgMeshContactSelf,
			HS2Studio.SoftBody.SbMain.CfgSkirtFollow,
			HS2Studio.SoftBody.SbMain.CfgAccessoryFollow,
			HS2Studio.SoftBody.SbMain.CfgClothReachM,
			HS2Studio.SoftBody.SbMain.CfgContactThickMm,
			HS2Studio.SoftBody.SbMain.CfgContactDeepCm,
			HS2Studio.SoftBody.SbMain.CfgContactGiveWay,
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
		SetBool(d, "ms", HS2Studio.SoftBody.SbMain.CfgMeshContactSelf);
		SetBool(d, "sk", HS2Studio.SoftBody.SbMain.CfgSkirtFollow);
		SetBool(d, "ac", HS2Studio.SoftBody.SbMain.CfgAccessoryFollow);
		SetBool(d, "bc", KK_BellyThighPhysics.BellyThighPhysicsPlugin.BoneContact);
		SetBool(d, "ik", KK_BellyThighPhysics.BellyThighPhysicsPlugin.SwingIkJoints);
		SetFloat(d, "cr", HS2Studio.SoftBody.SbMain.CfgClothReachM);
		SetFloat(d, "ct", HS2Studio.SoftBody.SbMain.CfgContactThickMm);
		SetFloat(d, "cd", HS2Studio.SoftBody.SbMain.CfgContactDeepCm);
		SetFloat(d, "cg", HS2Studio.SoftBody.SbMain.CfgContactGiveWay);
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

	/// <summary>Opens / closes the window on the Jelly tab (Ctrl+J).</summary>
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
