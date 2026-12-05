using System;
using System.Collections.Generic;
using KK_BellyThighPhysics;
using MeinaForge;
using UnityEngine;

namespace HS2Studio.SoftBody;

/// <summary>
/// The window's link to both engines (IejQuick calls the Quick* functions):
/// which engine drives a zone (mesh or bones - never both on the same
/// flesh), zone and area switches, the built-in levels (used for a zone's
/// standard, "Back to standard", the load migrations and the self-test), and
/// what a zone's sliders write to.
/// </summary>
internal static partial class SbUI
{

	private static BellyThighPhysicsController _jc;

	/// <summary>The engine a switched-off zone comes back on, per character
	/// and zone (true = Bones). Set by the Mesh | Bones choice and, 1.0.16,
	/// when a zone is switched off - before, only the choice set it, and one
	/// for all characters: a breast loaded on Bones came back on Mesh after
	/// Game and a style (the user: "a style changes only after off and on").</summary>
	private static readonly Dictionary<long, bool> _preferBones = new Dictionary<long, bool>();

	private static long EngineKey(SbChara chara, int zone)
	{
		return (((chara != null) ? ((long)chara.GetInstanceID()) : 0L) << 8) | (uint)(zone & 0xFF);
	}

	/// <summary>1.0.16: breasts and butt have one plugin mode, no Mesh |
	/// Bones choice. The mesh moves the whole part on its root - what the
	/// bone engine did - and its flesh as well. The bone engine alone moved
	/// them as one rigid piece that jumped at the first move and swung on
	/// long after (the user: "on Bones the breast is garbage, on Mesh it is
	/// fine - what is this Bones tab"). Both engines on one part would move it
	/// twice. Bones stay only as the fallback when the mesh engine is not
	/// running at all.</summary>
	internal static bool OneMode(int zone)
	{
		int region = MeshRegionOf(zone);
		return region == 0 || region == 1;
	}

	private static readonly int[] OneModeZones = new int[2]
	{
		(int)JiggleGroup.Breast,
		(int)JiggleGroup.Butt
	};

	/// <summary>1.0.16: a breast or butt that runs on the bone engine (a
	/// scene or card saved so, a copied character, the classic window) goes
	/// over to the one mode - the mesh - with its style; the strength is
	/// shared already. Only a zone whose bones really run (zone and character
	/// on); a zone that is off is not touched. Called every frame from
	/// SbChara.Update - two array reads while there is nothing to do.</summary>
	internal static void HandOneModeToMesh(SbChara chara, BellyThighPhysicsController jc)
	{
		if (jc == null || !jc.SimEnabled || !MeshAvailable(chara) || !chara.CharacterEnabled)
		{
			return;
		}
		for (int i = 0; i < OneModeZones.Length; i++)
		{
			int zone = OneModeZones[i];
			if (!jc.GroupOn[zone])
			{
				continue;
			}
			int region = MeshRegionOf(zone);
			SbGroupSettings g = chara.GetGroupSettings(region);
			if (g == null)
			{
				continue;
			}
			jc.GroupOn[zone] = false;
			int style = SbStyle.Clamp(jc.ZoneStyle[zone]);
			if (SbStyle.Clamp(g.Style) != style)
			{
				SbPresetSettings.Apply(SbPresetSettings.Capture(SbRegions.StylePreset(region, style)), g);
			}
			g.Enabled = true;
			SbMain.Log.LogInfo("[IsvratJelly] " + chara.name + ": " + ZoneTitle(zone) + " ran on the bone engine - now on the plugin's one mode for it (mesh), style " + SbStyle.Names[style]);
		}
	}

	private static readonly string[] UAreaLabels = new string[6] { "Head", "Face", "Torso", "Arms", "Legs", "Other" };

	private static bool JellyReady => _jc != null && BellyThighPhysicsPlugin.Instance != null && BellyThighPhysicsPlugin.Groups != null;

	internal static int MeshRegionOf(int zone)
	{
		return zone switch
		{
			20 => 0,
			18 => 1,
			1 => 2,
			8 => 3,
			3 => 4,
			13 => 5,
			_ => -1,
		};
	}

	private static string ZoneTitle(int zone)
	{
		if (zone == 1)
		{
			return "Thighs";
		}
		if (zone == 8)
		{
			return "Calves";
		}
		if (zone == 3)
		{
			return "Upper arms";
		}
		if (zone == 13)
		{
			return "Forearms";
		}
		switch ((JiggleGroup)zone)
		{
		case JiggleGroup.Shoulder:
			return "Shoulders";
		case JiggleGroup.Elbow:
			return "Elbows";
		case JiggleGroup.Knee:
			return "Knees & ankles";
		case JiggleGroup.Breast:
			return "Breasts";
		case JiggleGroup.Ears:
			return "Ears";
		case JiggleGroup.Cheek:
			return "Cheeks";
		}
		if (BellyThighPhysicsPlugin.Groups == null)
		{
			return ((JiggleGroup)zone).ToString();
		}
		return BellyThighPhysicsPlugin.Groups[zone].Name;
	}

	private static bool MeshAvailable(SbChara chara)
	{
		if (chara != null)
		{
			return MfPlugin.SoftBodyRunning;
		}
		return false;
	}

	private static bool MeshOn(SbChara chara, int zone)
	{
		int num = MeshRegionOf(zone);
		if (num < 0 || !MeshAvailable(chara))
		{
			return false;
		}
		SbGroupSettings groupSettings = chara.GetGroupSettings(num);
		if (groupSettings != null)
		{
			return groupSettings.Enabled;
		}
		return false;
	}

	private static bool BonesOn(int zone)
	{
		if (JellyReady)
		{
			return _jc.GroupOn[zone];
		}
		return false;
	}

	/// <summary>Which engine a mesh-capable zone shows: the one that is on,
	/// otherwise the one last picked (mesh by default).</summary>
	private static bool EngineIsMesh(SbChara chara, int zone)
	{
		if (MeshRegionOf(zone) < 0 || !MeshAvailable(chara))
		{
			return false;
		}
		if (OneMode(zone) || MeshOn(chara, zone))
		{
			return true;
		}
		if (BonesOn(zone))
		{
			return false;
		}
		bool value;
		return !_preferBones.TryGetValue(EngineKey(chara, zone), out value) || !value;
	}

	private static MfTheme.StateIndicator UZoneState(SbChara chara, int zone)
	{
		if (MeshOn(chara, zone))
		{
			if (!chara.CharacterEnabled || !SbMain.GloballyEnabled)
			{
				return MfTheme.StateIndicator.Paused;
			}
			return MfTheme.StateIndicator.On;
		}
		if (BonesOn(zone))
		{
			if (!_jc.SimEnabled || !BellyThighPhysicsPlugin.Enabled.Value || _jc.GroupYield[zone])
			{
				return MfTheme.StateIndicator.Paused;
			}
			return MfTheme.StateIndicator.On;
		}
		return MfTheme.StateIndicator.Off;
	}

	/// <summary>Turns a zone on with the engine it shows, or everything off.
	/// Never leaves both engines on the same flesh.</summary>
	private static void USetZone(SbChara chara, int zone, bool on)
	{
		int num = MeshRegionOf(zone);
		SbGroupSettings sbGroupSettings = ((num >= 0 && MeshAvailable(chara)) ? chara.GetGroupSettings(num) : null);
		if (!on)
		{
			if (num >= 0 && UZoneState(chara, zone) != MfTheme.StateIndicator.Off)
			{
				_preferBones[EngineKey(chara, zone)] = !EngineIsMesh(chara, zone);
			}
			if (sbGroupSettings != null)
			{
				sbGroupSettings.Enabled = false;
			}
			if (JellyReady)
			{
				_jc.GroupOn[zone] = false;
			}
			return;
		}
		if (sbGroupSettings != null && EngineIsMesh(chara, zone))
		{
			sbGroupSettings.Enabled = true;
			if (JellyReady)
			{
				_jc.GroupOn[zone] = false;
			}
		}
		else if (JellyReady)
		{
			_jc.GroupOn[zone] = true;
			if (sbGroupSettings != null)
			{
				sbGroupSettings.Enabled = false;
			}
		}
	}

	private static void USetEngine(SbChara chara, int zone, bool mesh)
	{
		if (OneMode(zone))
		{
			mesh = true;
		}
		bool flag = UZoneState(chara, zone) != MfTheme.StateIndicator.Off;
		_preferBones[EngineKey(chara, zone)] = !mesh;
		int num = MeshRegionOf(zone);
		SbGroupSettings sbGroupSettings = ((num >= 0 && MeshAvailable(chara)) ? chara.GetGroupSettings(num) : null);
		if (!flag)
		{
			return;
		}
		if (mesh && sbGroupSettings != null)
		{
			if (JellyReady)
			{
				_jc.GroupOn[zone] = false;
			}
			sbGroupSettings.Enabled = true;
		}
		else if (!mesh && JellyReady)
		{
			if (sbGroupSettings != null)
			{
				sbGroupSettings.Enabled = false;
			}
			_jc.GroupOn[zone] = true;
		}
	}

	private static readonly Dictionary<string, object>[] _meshLevelCache = new Dictionary<string, object>[18];

	/// <summary>A mesh zone at a level (see SbRegions.Level).</summary>
	private static SbGroupSettings MeshProfile(int region, int level)
	{
		return SbRegions.Level(region, level);
	}

	private static Dictionary<string, object> MeshLevelCapture(int region, int level)
	{
		int num = region * 3 + level;
		if (_meshLevelCache[num] == null)
		{
			_meshLevelCache[num] = SbPresetSettings.Capture(MeshProfile(region, level));
		}
		return _meshLevelCache[num];
	}

	private static float LevelTolerance(string key)
	{
		return 0.002f;
	}

	private static int MeshLevelOf(SbGroupSettings g, int region)
	{
		if (g == null)
		{
			return -1;
		}
		Dictionary<string, object> b = SbPresetSettings.Capture(g);
		for (int i = 0; i < 3; i++)
		{
			if (SbPresetSettings.DifferenceCount(MeshLevelCapture(region, i), b, LevelTolerance) == 0)
			{
				return i;
			}
		}
		return -1;
	}

	private static void MeshApplyLevel(SbGroupSettings g, int region, int level)
	{
		if (g != null)
		{
			SbPresetSettings.Apply(MeshLevelCapture(region, level), g);
		}
	}

	/// <summary>Every built-in level a bone zone matches, as bits (1 = Little,
	/// 2 = Some, 4 = Many). The neck and the eyes match Some and Many at once.</summary>
	private static int BoneLevelMask(BellyThighPhysicsController c, int zone)
	{
		if (c == null)
		{
			return 0;
		}
		if (zone == 15)
		{
			int mask = 0;
			for (int i = 0; i < 3; i++)
			{
				JellyTissue.PupilProfile(i, out var pulse, out var squash);
				if (Mathf.Abs(c.GroupAmp[15] - pulse) < 0.002f && Mathf.Abs(c.GroupAxisX[15] - squash) < 0.002f)
				{
					mask |= 1 << i;
				}
			}
			return mask;
		}
		c.EnsureTissue();
		return JellyTissue.LevelMask(zone, c.Tissue[zone]);
	}

	private static int BoneLevelOf(BellyThighPhysicsController c, int zone)
	{
		int mask = BoneLevelMask(c, zone);
		if (mask == 0)
		{
			return -1;
		}
		if ((mask & (mask - 1)) != 0)
		{
			// Several levels fit (1.0.1): the one most of the other zones are
			// at, so a Many character's neck reads Many, not Some.
			int best = -1;
			int bestCount = -1;
			for (int l = 0; l < 3; l++)
			{
				if ((mask & (1 << l)) == 0)
				{
					continue;
				}
				int count = 0;
				for (int z = 0; z < 27; z++)
				{
					if (z != zone && (BoneLevelMask(c, z) & (1 << l)) != 0)
					{
						count++;
					}
				}
				if (count > bestCount)
				{
					best = l;
					bestCount = count;
				}
			}
			return best;
		}
		for (int i = 0; i < 3; i++)
		{
			if ((mask & (1 << i)) != 0)
			{
				return i;
			}
		}
		return -1;
	}

	private static void BoneApplyLevel(BellyThighPhysicsController c, int zone, int level)
	{
		if (c == null)
		{
			return;
		}
		if (zone == 15)
		{
			JellyTissue.PupilProfile(level, out var pulse, out var squash);
			c.GroupAmp[15] = pulse;
			c.GroupAxisX[15] = squash;
		}
		else
		{
			c.EnsureTissue();
			JellyTissue.Copy(JellyTissue.Profile(zone, level), c.Tissue[zone]);
		}
	}

	private static int AllLevelOf(SbChara chara, BellyThighPhysicsController c)
	{
		// 1.0.1: the levels every zone fits, intersected. A zone that fits two
		// (the neck and the eyes: Some = Many) no longer decides on its own -
		// with the first match alone a Many character read as custom.
		int common = 7;
		bool any = false;
		if (c != null)
		{
			for (int i = 0; i < 27; i++)
			{
				common &= BoneLevelMask(c, i);
				any = true;
				if (common == 0)
				{
					return -1;
				}
			}
		}
		if (MeshAvailable(chara))
		{
			for (int j = 0; j < 6; j++)
			{
				int num3 = MeshLevelOf(chara.GetGroupSettings(j), j);
				common &= (num3 < 0) ? 0 : (1 << num3);
				any = true;
				if (common == 0)
				{
					return -1;
				}
			}
		}
		if (!any)
		{
			return -1;
		}
		if ((common & 2) != 0)
		{
			return 1;
		}
		for (int l = 0; l < 3; l++)
		{
			if ((common & (1 << l)) != 0)
			{
				return l;
			}
		}
		return -1;
	}

	private static void ApplyAllLevels(SbChara chara, BellyThighPhysicsController c, int level)
	{
		if (c != null)
		{
			for (int i = 0; i < 27; i++)
			{
				BoneApplyLevel(c, i, level);
			}
		}
		if (MeshAvailable(chara))
		{
			for (int j = 0; j < 6; j++)
			{
				MeshApplyLevel(chara.GetGroupSettings(j), j, level);
			}
		}
	}

	// ------------------------------------------------------------------
	// Panel helpers (IejQuick)
	// ------------------------------------------------------------------

	internal static int QuickLevel(SbChara chara, BellyThighPhysicsController jc)
	{
		_jc = jc;
		return AllLevelOf(chara, jc);
	}

	/// <summary>Self-test: the level of every bone zone and mesh part
	/// (digit = level, '-' = custom), to see what keeps the whole character
	/// from reading as one preset.</summary>
	internal static string QuickLevelDetail(SbChara chara, BellyThighPhysicsController jc)
	{
		_jc = jc;
		System.Text.StringBuilder sb = new System.Text.StringBuilder("bones ");
		for (int i = 0; i < 27; i++)
		{
			int l = BoneLevelOf(jc, i);
			sb.Append(l < 0 ? '-' : (char)('0' + l));
		}
		sb.Append(" mesh ");
		for (int j = 0; j < 6; j++)
		{
			int l2 = (chara != null) ? MeshLevelOf(chara.GetGroupSettings(j), j) : -1;
			sb.Append(l2 < 0 ? '-' : (char)('0' + l2));
		}
		return sb.ToString();
	}

	internal static void QuickApplyLevel(SbChara chara, BellyThighPhysicsController jc, int level)
	{
		_jc = jc;
		ApplyAllLevels(chara, jc, level);
	}

	internal static MfTheme.StateIndicator QuickZoneState(SbChara chara, BellyThighPhysicsController jc, int zone)
	{
		_jc = jc;
		return UZoneState(chara, zone);
	}

	/// <summary>Level (0 Little, 1 Some, 2 Many) of one zone in the engine that
	/// drives it; -1 = tuned by hand.</summary>
	internal static int QuickZoneLevel(SbChara chara, BellyThighPhysicsController jc, int zone)
	{
		_jc = jc;
		int region = MeshRegionOf(zone);
		if (region >= 0 && chara != null && EngineIsMesh(chara, zone))
		{
			return MeshLevelOf(chara.GetGroupSettings(region), region);
		}
		return (jc != null) ? BoneLevelOf(jc, zone) : (-1);
	}

	/// <summary>One zone to a level, in the engine that drives it.</summary>
	internal static void QuickSetZoneLevel(SbChara chara, BellyThighPhysicsController jc, int zone, int level)
	{
		_jc = jc;
		int region = MeshRegionOf(zone);
		if (region >= 0 && chara != null && EngineIsMesh(chara, zone))
		{
			MeshApplyLevel(chara.GetGroupSettings(region), region, level);
		}
		else if (jc != null)
		{
			BoneApplyLevel(jc, zone, level);
		}
	}

	/// <summary>How a bone zone moves: its swing rate (Hz) and the time it
	/// takes to calm down (s). False for zones without a spring (the pupil).</summary>
	internal static bool QuickZoneReadout(BellyThighPhysicsController jc, int zone, out float hz, out float settle)
	{
		hz = 0f;
		settle = 0f;
		if (jc == null || zone < 0 || zone >= Jiggle.GroupCount || zone == (int)JiggleGroup.Pupil)
		{
			return false;
		}
		jc.EnsureTissue();
		JellyTissue.Readout(zone, jc.Tissue[zone], out hz, out var _, out settle);
		return hz > 0f;
	}

	internal static void QuickSetZone(SbChara chara, BellyThighPhysicsController jc, int zone, bool on)
	{
		_jc = jc;
		USetZone(chara, zone, on);
	}

	internal static void QuickSetSection(SbChara chara, BellyThighPhysicsController jc, int section, bool on)
	{
		_jc = jc;
		int[] array = BellyThighPhysicsPlugin.ZoneRows[section];
		for (int i = 0; i < array.Length; i++)
		{
			USetZone(chara, array[i], on);
		}
	}

	internal static string QuickZoneTitle(int zone)
	{
		return ZoneTitle(zone);
	}

	internal static string[] QuickSectionNames => UAreaLabels;

	/// <summary>Has a Mesh | Bones choice on this character (1.0.16: not
	/// breasts and butt - OneMode).</summary>
	internal static bool QuickMeshCapable(SbChara chara, BellyThighPhysicsController jc, int zone)
	{
		_jc = jc;
		if (MeshRegionOf(zone) >= 0 && !OneMode(zone) && MeshAvailable(chara))
		{
			return JellyReady;
		}
		return false;
	}

	internal static bool QuickIsMesh(SbChara chara, BellyThighPhysicsController jc, int zone)
	{
		_jc = jc;
		return EngineIsMesh(chara, zone);
	}

	internal static void QuickSetEngine(SbChara chara, BellyThighPhysicsController jc, int zone, bool mesh)
	{
		_jc = jc;
		USetEngine(chara, zone, mesh);
	}

	/// <summary>Everyone in the scene gets this character's zone settings
	/// (1.0.16: every slider and the physics style of every zone, in both
	/// engines - before, only a level, and only when every zone of this
	/// character sat at one level; a styled breast never does, so nothing of
	/// the settings went over), strengths, zone switches, power switch and
	/// breast contact. The breast shape (lift, outward, depth) stays each
	/// character's own.</summary>
	internal static void QuickApplyToEveryone(SbChara chara, BellyThighPhysicsController jc)
	{
		if (jc == null)
		{
			return;
		}
		jc.EnsureTissue();
		MfTheme.StateIndicator[] array = new MfTheme.StateIndicator[Jiggle.GroupCount];
		for (int i = 0; i < array.Length; i++)
		{
			array[i] = QuickZoneState(chara, jc, i);
		}
		List<BellyThighPhysicsController> activeControllers = JiggleDriver.ActiveControllers;
		for (int j = 0; j < activeControllers.Count; j++)
		{
			BellyThighPhysicsController bellyThighPhysicsController = activeControllers[j];
			if (bellyThighPhysicsController == null || bellyThighPhysicsController == jc)
			{
				continue;
			}
			SbChara component = bellyThighPhysicsController.GetComponent<SbChara>();
			CopyZoneSettings(chara, jc, component, bellyThighPhysicsController);
			bellyThighPhysicsController.MasterGain = jc.MasterGain;
			Array.Copy(jc.ZoneGain, bellyThighPhysicsController.ZoneGain, jc.ZoneGain.Length);
			bellyThighPhysicsController.SimEnabled = jc.SimEnabled;
			if (component != null && chara != null)
			{
				component.CharacterEnabled = chara.CharacterEnabled;
				if (component.Mune != null && chara.Mune != null)
				{
					component.Mune.ContactOn = chara.Mune.ContactOn;
				}
			}
			for (int k = 0; k < array.Length; k++)
			{
				QuickSetZone(component, bellyThighPhysicsController, k, array[k] != MfTheme.StateIndicator.Off);
			}
		}
		_jc = jc;
	}

	/// <summary>Every zone's settings and style from one character to
	/// another, both engines (each target keeps its zone switches; the caller
	/// sets those).</summary>
	private static void CopyZoneSettings(SbChara fromChara, BellyThighPhysicsController from, SbChara toChara, BellyThighPhysicsController to)
	{
		to.EnsureTissue();
		for (int i = 0; i < from.Tissue.Length && i < to.Tissue.Length; i++)
		{
			if (from.Tissue[i] != null && to.Tissue[i] != null)
			{
				bool enabled = to.Tissue[i].Enabled;
				JellyTissue.Copy(from.Tissue[i], to.Tissue[i]);
				to.Tissue[i].Enabled = enabled;
			}
		}
		Array.Copy(from.ZoneStyle, to.ZoneStyle, Math.Min(from.ZoneStyle.Length, to.ZoneStyle.Length));
		int pupil = (int)JiggleGroup.Pupil;
		to.GroupAmp[pupil] = from.GroupAmp[pupil];
		to.GroupAxisX[pupil] = from.GroupAxisX[pupil];
		if (fromChara == null || toChara == null)
		{
			return;
		}
		for (int region = 0; region < 6; region++)
		{
			SbGroupSettings src = fromChara.GetGroupSettings(region);
			SbGroupSettings dst = toChara.GetGroupSettings(region);
			if (src != null && dst != null)
			{
				SbPresetSettings.Apply(SbPresetSettings.Capture(src), dst);
			}
		}
	}

	// ------------------------------------------------------------------
	// Window 1.0.2 (IejQuick): what a zone's sliders write to
	// ------------------------------------------------------------------

	/// <summary>Which settings drive the zone right now: 0 = bone zone
	/// (JellyTissue), 1 = mesh tissue lattice (butt, thighs, calves, arms),
	/// 2 = mesh breast volume, 3 = pupil (per-character arrays), -1 = none.</summary>
	internal static int QuickKnobKind(SbChara chara, BellyThighPhysicsController jc, int zone)
	{
		_jc = jc;
		if (zone == (int)JiggleGroup.Pupil)
		{
			return (jc != null) ? 3 : (-1);
		}
		int region = MeshRegionOf(zone);
		if (region >= 0 && chara != null && EngineIsMesh(chara, zone))
		{
			return (region == 0) ? 2 : 1;
		}
		return (jc != null) ? 0 : (-1);
	}

	/// <summary>The live settings object of kind QuickKnobKind (null for the
	/// pupil and for none). The engines read it every frame.</summary>
	internal static SbGroupSettings QuickKnobSettings(SbChara chara, BellyThighPhysicsController jc, int zone, int kind)
	{
		switch (kind)
		{
		case 0:
			jc.EnsureTissue();
			return jc.Tissue[zone];
		case 1:
		case 2:
			return chara.GetGroupSettings(MeshRegionOf(zone));
		default:
			return null;
		}
	}

	/// <summary>The zone's settings at a level, in the engine of kind: the
	/// default marks of the sliders.</summary>
	internal static SbGroupSettings QuickKnobReference(int zone, int kind, int level)
	{
		level = Mathf.Clamp(level, 0, 2);
		switch (kind)
		{
		case 0:
			return JellyTissue.Profile(zone, level);
		case 1:
		case 2:
			return MeshProfile(MeshRegionOf(zone), level);
		default:
			return null;
		}
	}

	/// <summary>Deform bones of a zone on this character.</summary>
	internal static int QuickBoneCount(BellyThighPhysicsController jc, int zone)
	{
		if (jc == null || jc.Bones == null)
		{
			return 0;
		}
		int n = 0;
		for (int i = 0; i < jc.Bones.Count; i++)
		{
			if ((int)jc.Bones[i].Group == zone)
			{
				n++;
			}
		}
		return n;
	}

	/// <summary>1.0.7: a mesh part saved at Little or Some (not tuned by hand)
	/// moves to the standard, Many.</summary>
	internal static bool UpgradeMeshToStandard(SbGroupSettings g, int region)
	{
		if (g == null || region < 0)
		{
			return false;
		}
		int level = MeshLevelOf(g, region);
		if (level < 0 || level == SbRegions.StandardLevel)
		{
			return false;
		}
		bool enabled = g.Enabled;
		MeshApplyLevel(g, region, SbRegions.StandardLevel);
		g.Enabled = enabled;
		return true;
	}

	// ------------------------------------------------------------------
	// Physics styles (1.0.11): breast, butt, thighs
	// ------------------------------------------------------------------

	internal static bool QuickHasStyle(int zone)
	{
		return JellyTissue.HasStyle(zone);
	}

	/// <summary>The zone's style in the engine that drives it; SbStyle.Game
	/// when the zone is off (the game's own physics, for breasts and butt).</summary>
	internal static int QuickZoneStyle(SbChara chara, BellyThighPhysicsController jc, int zone)
	{
		_jc = jc;
		if (UZoneState(chara, zone) == MfTheme.StateIndicator.Off)
		{
			return SbStyle.Game;
		}
		int region = MeshRegionOf(zone);
		if (region >= 0 && chara != null && EngineIsMesh(chara, zone))
		{
			SbGroupSettings g = chara.GetGroupSettings(region);
			return (g != null) ? SbStyle.Clamp(g.Style) : SbStyle.Standard;
		}
		return (jc != null) ? SbStyle.Clamp(jc.ZoneStyle[zone]) : SbStyle.Standard;
	}

	/// <summary>Puts the zone in a style, in both engines (each keeps its own
	/// settings): Game switches the zone off, which gives breasts and butt
	/// back to the game's physics.</summary>
	internal static void QuickApplyStyle(SbChara chara, BellyThighPhysicsController jc, int zone, int style)
	{
		_jc = jc;
		SbMain.Log.LogInfo("[IsvratJelly] " + ((chara != null) ? chara.name : "?") + ": " + ZoneTitle(zone) + " style -> " + SbStyle.Names[Mathf.Clamp(style, 0, 3)]);
		if (style == SbStyle.Game)
		{
			QuickSetZone(chara, jc, zone, on: false);
			return;
		}
		style = SbStyle.Clamp(style);
		if (UZoneState(chara, zone) == MfTheme.StateIndicator.Off)
		{
			QuickSetZone(chara, jc, zone, on: true);
		}
		int region = MeshRegionOf(zone);
		if (region >= 0 && chara != null)
		{
			SbGroupSettings g = chara.GetGroupSettings(region);
			if (g != null)
			{
				SbPresetSettings.Apply(SbPresetSettings.Capture(SbRegions.StylePreset(region, style)), g);
			}
		}
		if (jc != null)
		{
			jc.EnsureTissue();
			JellyTissue.Copy(JellyTissue.StyleProfile(zone, style), jc.Tissue[zone]);
			jc.ZoneStyle[zone] = style;
		}
	}

	/// <summary>True when the zone's sliders are as its style sets them.</summary>
	internal static bool QuickZoneAtStyle(SbChara chara, BellyThighPhysicsController jc, int zone)
	{
		int style = QuickZoneStyle(chara, jc, zone);
		if (style == SbStyle.Game)
		{
			return true;
		}
		int region = MeshRegionOf(zone);
		if (region >= 0 && chara != null && EngineIsMesh(chara, zone))
		{
			SbGroupSettings g = chara.GetGroupSettings(region);
			return g != null && SbPresetSettings.DifferenceCount(SbPresetSettings.Capture(SbRegions.StylePreset(region, style)), SbPresetSettings.Capture(g), LevelTolerance) == 0;
		}
		if (jc == null)
		{
			return true;
		}
		jc.EnsureTissue();
		return JellyTissue.SameSettings(JellyTissue.StyleProfile(zone, style), jc.Tissue[zone]);
	}

	/// <summary>The sliders' reference marks for a styled zone.</summary>
	internal static SbGroupSettings QuickKnobStyleReference(int zone, int kind, int style)
	{
		style = SbStyle.Clamp(style);
		if (kind == 0)
		{
			return JellyTissue.StyleProfile(zone, style);
		}
		int region = MeshRegionOf(zone);
		return (region >= 0) ? SbRegions.StylePreset(region, style) : null;
	}

	/// <summary>The standard level of a zone in the engine that drives it.</summary>
	internal static int QuickZoneStandard(SbChara chara, BellyThighPhysicsController jc, int zone)
	{
		int region = MeshRegionOf(zone);
		if (region >= 0 && chara != null && EngineIsMesh(chara, zone))
		{
			return SbRegions.StandardLevel;
		}
		return JellyTissue.StandardLevel(zone);
	}

	/// <summary>A mesh part saved at Some or Many before 1.0.3 (the level's
	/// settings without SbRegions.LevelAmountFactor in its amount) gets the
	/// new level, so saved scenes show the stronger levels at once. A part
	/// tuned by hand stays as it was.</summary>
	internal static bool UpgradeMeshLevel103(SbGroupSettings g, int region)
	{
		if (g == null || region < 0)
		{
			return false;
		}
		Dictionary<string, object> cur = SbPresetSettings.Capture(g);
		for (int level = 1; level <= 2; level++)
		{
			float k = SbRegions.LevelAmountFactor(region, level);
			// The breast also had 1.0.3's own amounts (strength^0.8).
			float[] before = (region == 0) ? new float[2] { k, k / (float)Math.Pow(SbRegions.LevelStrengthOf(level), 0.8) } : new float[1] { k };
			for (int b = 0; b < before.Length; b++)
			{
				SbGroupSettings old = MeshProfile(region, level);
				if (region == 0)
				{
					old.MotionAmount = Mathf.Clamp(old.MotionAmount / before[b], 0f, 6f);
				}
				else
				{
					old.TissueAmount = Mathf.Clamp(old.TissueAmount / before[b], 0f, 5f);
				}
				if (SbPresetSettings.DifferenceCount(SbPresetSettings.Capture(old), cur, LevelTolerance) == 0)
				{
					bool enabled = g.Enabled;
					MeshApplyLevel(g, region, level);
					g.Enabled = enabled;
					return true;
				}
			}
		}
		return false;
	}
}
