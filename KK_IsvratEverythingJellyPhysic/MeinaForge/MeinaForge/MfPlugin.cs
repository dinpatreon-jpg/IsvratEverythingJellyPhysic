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
/// MeinaJelly: MeinaForge 1.3.3 (window, SoftBody mesh physics for breast /
/// butt / thighs, contact, MFNative) and EverythingJelly 3.53 (27 bone zones)
/// in one plugin. In Studio everything lives in the MeinaForge window - the
/// SoftBody tab and the Jelly tab. Outside Studio (main game) only the Jelly
/// engine runs, with its classic Ctrl+J window, exactly like EverythingJelly.
///
/// The data ids are deliberately the old ones, so cards and scenes saved with
/// either plugin load here with their settings:
///   SoftBody  "hs2.hs2studio.softbody"       (SbMain.DataId)
///   Jelly     "maksim.kk.bellythighphysics"  (BellyThighPhysicsPlugin.GUID)
/// </summary>
[BepInPlugin(Guid, PluginName, Version)]
[BepInDependency("marco.kkapi", BepInDependency.DependencyFlags.HardDependency)]
[BepInDependency("com.bepis.bepinex.extendedsave", BepInDependency.DependencyFlags.HardDependency)]
public sealed class MfPlugin : BaseUnityPlugin
{
	public const string Guid = "maksim.kk.isvrateverythingjellyphysic";

	public const string PluginName = "IsvratEverythingJellyPhysic";

	public const string Version = "1.0";

	/// <summary>The name everywhere in the GUI (release 1.0). PluginName stays
	/// bare: it is also a config section name.</summary>
	public const string DisplayName = PluginName + " " + Version;

	/// <summary>EverythingJelly's own config file - kept, so the zone defaults
	/// tuned there carry straight over.</summary>
	private const string JellyCfg = "maksim.kk.bellythighphysics.cfg";

	internal static MfPlugin Instance;

	internal static ManualLogSource Log;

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
		Log = Logger;
		try
		{
			InStudio = string.Equals(Paths.ProcessName, "CharaStudio", StringComparison.OrdinalIgnoreCase);
			FindConflicts();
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
					RenameSection(Path.Combine(Paths.ConfigPath, JellyCfg), "[MeinaJelly]", "[" + PluginName + "]");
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

	/// <summary>Renames a config section in place (values kept) - for the
	/// sections that carried the plugin's previous name.</summary>
	private static void RenameSection(string path, string from, string to)
	{
		try
		{
			if (File.Exists(path))
			{
				string text = File.ReadAllText(path);
				if (text.Contains(from) && !text.Contains(to))
				{
					File.WriteAllText(path, text.Replace(from, to));
				}
			}
		}
		catch (Exception ex)
		{
			Log.LogInfo("[IsvratJelly] Could not rename config section " + from + ": " + ex.Message);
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

	private void OnGUI()
	{
		if (ForgeRunning)
		{
			ForgeHost.OnGUI();
		}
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
	private const string LegacySoftBodyCfg = "hs2.hs2studio.softbody.cfg";

	private const string ForgeCfg = "meinaforge.cfg";

	/// <summary>This plugin's config under its previous name.</summary>
	private const string OldOwnCfg = "maksim.kk.meinajelly.cfg";

	[MethodImpl(MethodImplOptions.NoInlining)]
	internal static void Boot(MfPlugin plugin)
	{
		MigrateLegacyConfig(plugin);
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
		if (d.Contains("cr") && HS2Studio.SoftBody.SbMain.CfgClothReachM != null)
		{
			try
			{
				float num = Convert.ToSingle(d["cr"]);
				if (Math.Abs(HS2Studio.SoftBody.SbMain.CfgClothReachM.Value - num) > 0.0001f)
				{
					HS2Studio.SoftBody.SbMain.CfgClothReachM.Value = num;
				}
			}
			catch
			{
			}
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
		// The plugin's window (1.13): the list and its Details. The old big
		// window is gone from the UI.
		MfShell.ToggleQuick();
	}

	/// <summary>
	/// Carries settings over from the stand-alone MeinaForge (meinaforge.cfg is
	/// the same layout - copied as is) or, failing that, from the old SoftBody
	/// plugin. Runs only while this plugin has no config of its own yet.
	/// </summary>
	private static void MigrateLegacyConfig(MfPlugin plugin)
	{
		ConfigFile config = plugin.Config;
		string configFilePath = config.ConfigFilePath;
		if (File.Exists(configFilePath) && new FileInfo(configFilePath).Length > 64)
		{
			return;
		}
		string forge = Path.Combine(Paths.ConfigPath, ForgeCfg);
		string legacy = Path.Combine(Paths.ConfigPath, LegacySoftBodyCfg);
		string oldOwn = Path.Combine(Paths.ConfigPath, OldOwnCfg);
		try
		{
			if (File.Exists(oldOwn))
			{
				File.WriteAllText(configFilePath, File.ReadAllText(oldOwn).Replace("[MeinaJelly]", "[" + MfPlugin.PluginName + "]"));
				config.Reload();
				MfPlugin.Log.LogInfo("[IsvratJelly] Carried over the settings of the previous version (" + OldOwnCfg + "). Old file left in place");
			}
			else if (File.Exists(forge))
			{
				File.Copy(forge, configFilePath, overwrite: true);
				config.Reload();
				MfPlugin.Log.LogInfo("[IsvratJelly] Carried over the stand-alone mesh physics settings (" + ForgeCfg + "). Old file left in place");
			}
			else if (File.Exists(legacy))
			{
				File.WriteAllText(configFilePath, MfConfigMigration.Transform(File.ReadAllText(legacy), 46f));
				config.Reload();
				MfPlugin.Log.LogInfo("[IsvratJelly] Carried over old SoftBody settings (" + LegacySoftBodyCfg + "). Old file left in place");
			}
		}
		catch (Exception ex)
		{
			MfPlugin.Log.LogInfo("[IsvratJelly] Could not carry over old settings (starting with defaults): " + ex.Message);
		}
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
