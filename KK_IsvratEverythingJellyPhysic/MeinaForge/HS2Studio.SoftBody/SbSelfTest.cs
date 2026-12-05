using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using BepInEx.Configuration;
using KK_BellyThighPhysics;
using MeinaForge;
using UnityEngine;

namespace HS2Studio.SoftBody;

/// <summary>
/// Self-test. Commands come in through the config entry
/// [Diagnostics] SelfTestCmd (any tool that sets plugin config can drive it,
/// e.g. SceneBridge "plugcfg"), and only while "Debug mode (log)" is on. The
/// entry is not shown in the settings window and is emptied after each
/// command; dumpmesh and capture write into
/// UserData\IsvratEverythingJellyPhysic\SelfTest only. Several commands
/// separated by ';':
///   state                  - log every character's switches, level, gains, areas
///   report N               - measure N frames, then log what really moved
///   level L                - preset 0/1/2 on every character (quick panel path)
///   gain A V               - strength of area A (-1 = All) to V on every character
///   area A on|off          - area power (quick panel path)
///   master on|off          - the character's power switch
///   everyone               - "Apply to everyone" from the first character
/// The report lines start with "[IsvratJelly][selftest]".
/// </summary>
internal static class SbSelfTest
{
	private sealed class Acc
	{
		internal readonly float[] ZonePeak = new float[Jiggle.GroupCount];

		internal readonly Dictionary<string, float> RegionPeak = new Dictionary<string, float>();

		/// <summary>Per part, the largest motion along each mesh axis (x side,
		/// y up, z forward), mm.</summary>
		internal readonly Dictionary<string, Vector3> RegionAxis = new Dictionary<string, Vector3>();

		/// <summary>Per part, the largest motion in its top third (x) and
		/// bottom third (y) by height, mm.</summary>
		internal readonly Dictionary<string, Vector2> RegionEnds = new Dictionary<string, Vector2>();

		/// <summary>Per part, the largest motion in each of 16 height bands of
		/// the bind pose, top to bottom, mm: where the motion fades out.</summary>
		internal readonly Dictionary<string, float[]> RegionProfile = new Dictionary<string, float[]>();

		/// <summary>Per part, every skin vertex's bind position and its largest
		/// motion over the report, mm (dumpmesh: a heat map of the motion).</summary>
		internal readonly Dictionary<string, float[]> VertPeak = new Dictionary<string, float[]>();

		internal readonly Dictionary<string, Vector3[]> VertBind = new Dictionary<string, Vector3[]>();

		/// <summary>Per part, faceting: how far a skin vertex's motion differs
		/// from its neighbours' average - x = the frame's RMS, y = the worst
		/// vertex, both the largest over the report, mm. Triangles show up here.</summary>
		internal readonly Dictionary<string, Vector2> RegionRough = new Dictionary<string, Vector2>();

		/// <summary>Per part / per bone zone, the mean displacement each frame
		/// (mm), for the swing rate.</summary>
		internal readonly Dictionary<string, List<Vector3>> Trace = new Dictionary<string, List<Vector3>>();

		internal readonly List<float> Dts = new List<float>();

		internal int ContactNodes;

		internal int ContactBones;

		internal int AsleepMin = int.MaxValue;

		internal int AsleepMax;

		internal int Lattices;

		/// <summary>Eyes and pupil: the largest pupil drive (0..1), drawn
		/// eye offset (share of its ceiling), pupil size change and squash, and
		/// how far the eye texture scale really moved from its base.</summary>
		internal float EyeWob;

		internal float EyeUv;

		internal float PulseUp;

		internal float PulseDown;

		internal float Squash;

		internal float TexScale;

		internal int EyeFrames;

		/// <summary>Cost: the mesh's live timing counters
		/// added up frame by frame (deltas of SbChara.Live*), the bone engine
		/// total, and how many frames.</summary>
		internal float[] PerfPrev;

		internal readonly float[] PerfSum = new float[PerfKeys.Length];

		internal double BonesStart = -1.0;

		internal double BonesEnd;

		internal int GcStart = -1;

		internal int GcEnd;

		internal readonly Dictionary<SbSkinRegion, double> RegStart = new Dictionary<SbSkinRegion, double>();

		internal readonly Dictionary<SbSkinRegion, int> RegStartN = new Dictionary<SbSkinRegion, int>();
	}

	internal static readonly string[] PerfKeys = new string[22] { "LU", "sk", "ch", "mo", "sh", "xf", "nr", "wr", "cl", "jw", "fixed", "steps", "job", "jobs", "apply", "frames", "jq", "jsk", "jsv", "jmp", "abody", "acloth" };

	private static float[] PerfNow(SbChara c)
	{
		return new float[22]
		{
			c.LiveTotalMs, c.LiveSkinMs, c.LiveChainMs, c.LiveMorphMs, c.LiveShellMs, c.LiveXferMs, c.LiveNrmMs, c.LiveWriteMs, c.LiveClothMs, c.LiveJoinMs,
			c.LiveFixedMs, c.LiveFixedSteps, c.LiveJobMs, c.LiveJobs, c.LiveApplyMs, c.LiveFrames,
			c.LiveJobQueueMs, c.LiveJobSkinMs, c.LiveJobSolveMs, c.LiveJobMapMs, c.LiveApplyBodyMs, c.LiveApplyClothMs
		};
	}

	internal static ConfigEntry<string> Cfg;

	private static readonly Queue<string> _queue = new Queue<string>();

	private static int _sampleLeft;

	private static int _sampleTotal;

	private static readonly Dictionary<SbChara, Acc> _acc = new Dictionary<SbChara, Acc>();

	internal const string Help = "Self-test commands (see SbSelfTest.cs): state; report 120; level 1; gain 0 0.5; zone 18 off; master on; everyone. Read the results in the BepInEx log ([IsvratJelly][selftest]).";

	private static bool _clear;

	internal static void Bind(ConfigEntry<string> entry)
	{
		Cfg = entry;
		Cfg.SettingChanged += delegate
		{
			string value = Cfg.Value;
			if (string.IsNullOrEmpty(value))
			{
				return;
			}
			// The entry is emptied again (Tick): a command is run once,
			// never kept in the config.
			_clear = true;
			// Only while "Debug mode (log)" is on: with the log off a
			// command does nothing.
			if (!MfLog.On)
			{
				return;
			}
			string[] array = value.Split(';');
			foreach (string text in array)
			{
				if (text.Trim().Length > 0)
				{
					_queue.Enqueue(text.Trim());
				}
			}
		};
	}

	/// <summary>Where dumpmesh and capture write: this folder only; of
	/// the command's path the file name alone is taken.</summary>
	private static string OutFile(string name, string ext)
	{
		string dir = System.IO.Path.Combine(BepInEx.Paths.GameRootPath, "UserData\\IsvratEverythingJellyPhysic\\SelfTest");
		System.IO.Directory.CreateDirectory(dir);
		string file = System.IO.Path.GetFileName(name ?? "");
		if (string.IsNullOrEmpty(file))
		{
			file = "selftest";
		}
		if (!file.EndsWith(ext, StringComparison.OrdinalIgnoreCase))
		{
			file += ext;
		}
		return System.IO.Path.Combine(dir, file);
	}

	private static void Log(string text)
	{
		SbMain.Log.LogInfo("[IsvratJelly][selftest] " + text);
	}

	internal static void Tick()
	{
		try
		{
			if (_clear)
			{
				_clear = false;
				Cfg.Value = "";
			}
			if (!MfLog.On)
			{
				_queue.Clear();
				_sampleLeft = 0;
				return;
			}
			if (_sampleLeft > 0)
			{
				Sample();
				if (--_sampleLeft == 0)
				{
					Report();
				}
				return;
			}
			while (_queue.Count > 0 && _sampleLeft == 0)
			{
				Run(_queue.Dequeue());
			}
		}
		catch (Exception ex)
		{
			Log("error: " + ex);
			_sampleLeft = 0;
		}
	}

	private static List<KeyValuePair<SbChara, BellyThighPhysicsController>> Chars()
	{
		List<KeyValuePair<SbChara, BellyThighPhysicsController>> list = new List<KeyValuePair<SbChara, BellyThighPhysicsController>>();
		for (int i = 0; i < SbChara.LiveCharas.Count; i++)
		{
			SbChara sbChara = SbChara.LiveCharas[i];
			if (!(sbChara == null))
			{
				list.Add(new KeyValuePair<SbChara, BellyThighPhysicsController>(sbChara, sbChara.GetComponent<BellyThighPhysicsController>()));
			}
		}
		return list;
	}

	private static void Run(string cmd)
	{
		string[] array = cmd.Split(new char[1] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
		string text = array[0].ToLowerInvariant();
		Log("> " + cmd);
		List<KeyValuePair<SbChara, BellyThighPhysicsController>> list = Chars();
		switch (text)
		{
		case "state":
			foreach (KeyValuePair<SbChara, BellyThighPhysicsController> item in list)
			{
				Log(State(item.Key, item.Value));
			}
			Log("flags: meshContact=" + SbMain.MeshContact + " self=" + SbMain.MeshContactSelf + " boneContact=" + (BellyThighPhysicsPlugin.BoneContact != null && BellyThighPhysicsPlugin.BoneContact.Value) + " skirts=" + SbMain.SkirtFollow + " accessories=" + SbMain.AccessoryFollow + " ikSwing=" + (BellyThighPhysicsPlugin.SwingIkJoints != null && BellyThighPhysicsPlugin.SwingIkJoints.Value) + " globalMesh=" + SbMain.GloballyEnabled + " globalBones=" + BellyThighPhysicsPlugin.Enabled.Value + " boneMs=" + JiggleDriver.SimMs.ToString("F2", CultureInfo.InvariantCulture));
			break;
		case "report":
			_sampleTotal = (_sampleLeft = ((array.Length > 1) ? Mathf.Clamp(int.Parse(array[1], CultureInfo.InvariantCulture), 1, 3000) : 120));
			_acc.Clear();
			break;
		case "level":
		{
			int level = int.Parse(array[1], CultureInfo.InvariantCulture);
			foreach (KeyValuePair<SbChara, BellyThighPhysicsController> item2 in list)
			{
				SbUI.QuickApplyLevel(item2.Key, item2.Value, level);
			}
			break;
		}
		case "gain":
		{
			int num = int.Parse(array[1], CultureInfo.InvariantCulture);
			float num2 = float.Parse(array[2], CultureInfo.InvariantCulture);
			foreach (KeyValuePair<SbChara, BellyThighPhysicsController> item3 in list)
			{
				if (!(item3.Value == null))
				{
					if (num < 0)
					{
						item3.Value.MasterGain = num2;
					}
					else
					{
						item3.Value.ZoneGain[num] = num2;
					}
				}
			}
			break;
		}
		case "zone":
		{
			int zone = int.Parse(array[1], CultureInfo.InvariantCulture);
			bool on = array[2] == "on";
			foreach (KeyValuePair<SbChara, BellyThighPhysicsController> item4 in list)
			{
				SbUI.QuickSetZone(item4.Key, item4.Value, zone, on);
			}
			break;
		}
		case "master":
		{
			bool flag = array[1] == "on";
			foreach (KeyValuePair<SbChara, BellyThighPhysicsController> item5 in list)
			{
				item5.Key.CharacterEnabled = flag;
				if (item5.Value != null)
				{
					item5.Value.SimEnabled = flag;
				}
			}
			break;
		}
		case "tune":
			Log((array.Length > 2) ? SbPerfTune.Set(array[1], array[2]) : SbPerfTune.State());
			break;
		case "engine":
		{
			// engine mesh|bones on|off: the whole engine, for every character.
			bool on2 = array.Length > 2 && array[2] == "on";
			if (array[1] == "mesh")
			{
				SbMain.GloballyEnabled = on2;
			}
			else if (BellyThighPhysicsPlugin.Enabled != null)
			{
				BellyThighPhysicsPlugin.Enabled.Value = on2;
			}
			Log("engine " + array[1] + " " + (on2 ? "on" : "off"));
			break;
		}
		case "everyone":
			if (list.Count > 0)
			{
				SbUI.QuickApplyToEveryone(list[0].Key, list[0].Value);
			}
			break;
		case "probe":
			// probe DEG [bone]: fixed joint swing for a still-image check (0 = off).
			JiggleDriver.ProbeDeg = float.Parse(array[1], CultureInfo.InvariantCulture);
			if (array.Length > 2)
			{
				JiggleDriver.ProbeBone = array[2];
			}
			Log("probe " + JiggleDriver.ProbeDeg.ToString("F1", CultureInfo.InvariantCulture) + " deg on " + JiggleDriver.ProbeBone);
			break;
		case "window":
			// window list|settings|engine|close: open the window on that page.
			if (array[1] == "close")
			{
				if (MfShell.QuickOpen)
				{
					MfShell.ToggleQuick();
				}
			}
			else
			{
				if (!MfShell.QuickOpen)
				{
					MfShell.ToggleQuick();
				}
				IejQuick.ShowView((array[1] == "settings") ? (-3) : ((array[1] == "engine") ? (-1) : (-2)));
			}
			Log("window " + array[1]);
			break;
		case "meshset":
		case "meshget":
		{
			// meshset R Key Name V / meshget R [filter]: a mesh part's preset
			// value by its saved key ("Tissue Softness", "Tissue Speed", ...).
			int region = int.Parse(array[1], CultureInfo.InvariantCulture);
			foreach (KeyValuePair<SbChara, BellyThighPhysicsController> it in list)
			{
				SbGroupSettings g = it.Key.GetGroupSettings(region);
				if (g == null)
				{
					continue;
				}
				Dictionary<string, object> d = SbPresetSettings.Capture(g);
				if (text == "meshset")
				{
					string key = "p." + string.Join(" ", array, 2, array.Length - 3);
					float v = float.Parse(array[array.Length - 1], CultureInfo.InvariantCulture);
					if (!d.ContainsKey(key))
					{
						Log("no key " + key);
						break;
					}
					d[key] = (d[key] is bool) ? (object)(v > 0.5f) : (object)v;
					SbPresetSettings.Apply(d, g);
					Log(it.Key.name + " mesh " + region + " " + key + " = " + v.ToString(CultureInfo.InvariantCulture));
				}
				else
				{
					string filter = (array.Length > 2) ? string.Join(" ", array, 2, array.Length - 2) : "";
					StringBuilder sb = new StringBuilder(it.Key.name + " mesh " + region + ":");
					foreach (KeyValuePair<string, object> kv in d)
					{
						if (filter.Length == 0 || kv.Key.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0)
						{
							sb.Append(" [").Append(kv.Key.Substring(2)).Append('=').Append(Convert.ToString(kv.Value, CultureInfo.InvariantCulture)).Append(']');
						}
					}
					Log(sb.ToString());
				}
			}
			break;
		}
		case "boneset":
		case "boneget":
		{
			// boneset Z key V / boneget Z [key]: a bone zone's tissue value.
			int zone = int.Parse(array[1], CultureInfo.InvariantCulture);
			foreach (KeyValuePair<SbChara, BellyThighPhysicsController> it in list)
			{
				BellyThighPhysicsController c = it.Value;
				if (c == null)
				{
					continue;
				}
				c.EnsureTissue();
				if (text == "boneset")
				{
					float v = float.Parse(array[3], CultureInfo.InvariantCulture);
					bool ok = JellyTissue.SetField(c.Tissue[zone], array[2], v);
					Log(it.Key.name + " zone " + (JiggleGroup)zone + " " + array[2] + (ok ? (" = " + v.ToString(CultureInfo.InvariantCulture)) : " unknown key"));
				}
				else
				{
					string[] keys = (array.Length > 2) ? new string[1] { array[2] } : new string[8] { "amount", "soft", "speed", "mass", "bounce", "rebound", "fwd", "drag" };
					StringBuilder sb = new StringBuilder(it.Key.name + " zone " + (JiggleGroup)zone + ":");
					foreach (string k in keys)
					{
						if (JellyTissue.GetField(c.Tissue[zone], k, out var fv))
						{
							sb.Append(' ').Append(k).Append('=').Append(fv.ToString("F3", CultureInfo.InvariantCulture));
						}
					}
					Log(sb.ToString());
				}
			}
			break;
		}
		case "dumpmesh":
		{
			// dumpmesh PART PATH: the last report's bind position and largest
			// motion (mm) of every skin vertex of PART (e.g. Lower_L), as CSV.
			foreach (KeyValuePair<SbChara, Acc> it in _acc)
			{
				if (it.Key == null || !it.Value.VertPeak.TryGetValue(array[1], out var vp) || !it.Value.VertBind.TryGetValue(array[1], out var vb))
				{
					continue;
				}
				StringBuilder sb = new StringBuilder("x,y,z,mm\n");
				for (int i = 0; i < vp.Length; i++)
				{
					sb.Append(vb[i].x.ToString("F4", CultureInfo.InvariantCulture)).Append(',')
						.Append(vb[i].y.ToString("F4", CultureInfo.InvariantCulture)).Append(',')
						.Append(vb[i].z.ToString("F4", CultureInfo.InvariantCulture)).Append(',')
						.Append(vp[i].ToString("F2", CultureInfo.InvariantCulture)).Append('\n');
				}
				string outFile = OutFile(array[2], ".csv");
				System.IO.File.WriteAllText(outFile, sb.ToString());
				Log("dumpmesh " + array[1] + ": " + vp.Length + " vertices -> " + outFile);
			}
			break;
		}
		case "dumptrace":
		{
			// dumptrace KEY: the last report's per-frame trace of KEY
			// (z<zone>, bust, bustRaw, a mesh part), 20 frames a line.
			string key = array[1];
			foreach (KeyValuePair<SbChara, Acc> it in _acc)
			{
				if (it.Key == null || !it.Value.Trace.TryGetValue(key, out var tr))
				{
					continue;
				}
				StringBuilder sb = new StringBuilder();
				for (int i = 0; i < tr.Count; i++)
				{
					if (i % 20 == 0)
					{
						if (sb.Length > 0)
						{
							Log(sb.ToString());
						}
						sb.Length = 0;
						sb.Append("trace ").Append(key).Append(' ').Append(i).Append(':');
					}
					float dtv = (i < it.Value.Dts.Count) ? it.Value.Dts[i] : 0f;
					sb.Append(' ').Append((dtv * 1000f).ToString("F0", CultureInfo.InvariantCulture)).Append('|')
						.Append(tr[i].x.ToString("F2", CultureInfo.InvariantCulture)).Append(',')
						.Append(tr[i].y.ToString("F2", CultureInfo.InvariantCulture)).Append(',')
						.Append(tr[i].z.ToString("F2", CultureInfo.InvariantCulture));
				}
				if (sb.Length > 0)
				{
					Log(sb.ToString());
				}
				Log("trace " + key + " end " + tr.Count);
			}
			break;
		}
		case "showswing":
			JiggleDriver.ShowSwings = array[1] == "on";
			Log("showswing " + (JiggleDriver.ShowSwings ? "on" : "off"));
			break;
		case "capture":
		{
			// capture NAME: the frame as it is shown on screen, as a PNG
			// in the self-test folder.
			string shot = OutFile((array.Length > 1) ? array[1] : null, ".png");
#if KKS
			ScreenCapture.CaptureScreenshot(shot);
#else
			Application.CaptureScreenshot(shot);
#endif
			Log("capture requested -> " + shot);
			break;
		}
		default:
			Log("unknown command");
			break;
		}
	}

	private static string State(SbChara c, BellyThighPhysicsController jc)
	{
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.Append(c.name).Append(" master=").Append(c.CharacterEnabled ? "on" : "off").Append("/")
			.Append((jc != null && jc.SimEnabled) ? "on" : "off");
		stringBuilder.Append(" level=").Append(SbUI.QuickLevel(c, jc)).Append(" (").Append(SbUI.QuickLevelDetail(c, jc)).Append(')');
		if (jc != null)
		{
			stringBuilder.Append(" gains=").Append(jc.MasterGain.ToString("F2", CultureInfo.InvariantCulture)).Append("|");
			for (int i = 0; i < jc.ZoneGain.Length; i++)
			{
				stringBuilder.Append((i > 0) ? "," : "").Append(jc.ZoneGain[i].ToString("F2", CultureInfo.InvariantCulture));
			}
			stringBuilder.Append(" zones=");
			for (int j = 0; j < Jiggle.GroupCount; j++)
			{
				MfTheme.StateIndicator stateIndicator = SbUI.QuickZoneState(c, jc, j);
				stringBuilder.Append((stateIndicator == MfTheme.StateIndicator.On) ? "1" : ((stateIndicator == MfTheme.StateIndicator.Paused) ? "p" : "0"));
			}
		}
		stringBuilder.Append(" mesh=");
		string[] array = new string[6] { "mune", "siri", "thigh", "calf", "uparm", "forearm" };
		for (int k = 0; k < 6; k++)
		{
			SbGroupSettings groupSettings = c.GetGroupSettings(k);
			stringBuilder.Append((k > 0) ? "," : "").Append(array[k]).Append((groupSettings != null && groupSettings.Enabled) ? "+" : "-");
		}
		stringBuilder.Append(" breastContact=").Append(c.Mune != null && c.Mune.ContactOn);
		stringBuilder.Append(" lattices=").Append(c.LowerRegions.Count);
		return stringBuilder.ToString();
	}

	private static readonly Dictionary<SbSkinRegion, int[][]> _adj = new Dictionary<SbSkinRegion, int[][]>();

	/// <summary>Neighbours of each region vertex (local indices) from the
	/// mesh triangles; cached per region.</summary>
	private static int[][] Adjacency(SbSkinRegion region, SbOriginalMeshData orig)
	{
		if (_adj.TryGetValue(region, out var value))
		{
			return value;
		}
		int[] vertIdx = region.VertIdx;
		Dictionary<int, int> local = new Dictionary<int, int>();
		for (int i = 0; i < vertIdx.Length; i++)
		{
			local[vertIdx[i]] = i;
		}
		List<int>[] lists = new List<int>[vertIdx.Length];
		for (int j = 0; j < lists.Length; j++)
		{
			lists[j] = new List<int>(6);
		}
		int[] tris = orig.Triangles;
		if (tris != null)
		{
			for (int k = 0; k + 2 < tris.Length; k += 3)
			{
				for (int e = 0; e < 3; e++)
				{
					if (local.TryGetValue(tris[k + e], out var a) && local.TryGetValue(tris[k + (e + 1) % 3], out var b))
					{
						if (!lists[a].Contains(b))
						{
							lists[a].Add(b);
						}
						if (!lists[b].Contains(a))
						{
							lists[b].Add(a);
						}
					}
				}
			}
		}
		value = new int[lists.Length][];
		for (int l = 0; l < lists.Length; l++)
		{
			value[l] = lists[l].ToArray();
		}
		_adj[region] = value;
		return value;
	}

	private static void AddTrace(Acc acc, string key, Vector3 v)
	{
		if (!acc.Trace.TryGetValue(key, out var list))
		{
			list = (acc.Trace[key] = new List<Vector3>());
		}
		list.Add(v);
	}

	/// <summary>Effective swing rate, Hz: sqrt(rms acceleration / rms
	/// displacement) / 2 pi. A part that snaps back reads high, a heavy one
	/// that carries its momentum reads low.</summary>
	private static float SwingHz(List<Vector3> x, List<float> dts)
	{
		int n = Mathf.Min(x.Count, dts.Count);
		if (n < 8)
		{
			return 0f;
		}
		Vector3 mean = Vector3.zero;
		for (int i = 0; i < n; i++)
		{
			mean += x[i];
		}
		mean /= (float)n;
		double sx = 0.0;
		for (int j = 0; j < n; j++)
		{
			sx += (x[j] - mean).sqrMagnitude;
		}
		double sa = 0.0;
		int m = 0;
		for (int k = 1; k + 1 < n; k++)
		{
			float d0 = Mathf.Max(dts[k], 1E-4f);
			float d1 = Mathf.Max(dts[k + 1], 1E-4f);
			Vector3 v0 = (x[k] - x[k - 1]) / d0;
			Vector3 v1 = (x[k + 1] - x[k]) / d1;
			sa += ((v1 - v0) / ((d0 + d1) * 0.5f)).sqrMagnitude;
			m++;
		}
		double rx = Math.Sqrt(sx / (double)n);
		double ra = Math.Sqrt(sa / (double)Math.Max(1, m));
		if (rx < 1E-6)
		{
			return 0f;
		}
		return (float)(Math.Sqrt(ra / rx) / (Math.PI * 2.0));
	}

	/// <summary>How long the part keeps moving: time until it stays within
	/// 20 % of its largest excursion from where it ends up, s.</summary>
	private static float SettleSeconds(List<Vector3> x, List<float> dts)
	{
		int n = Mathf.Min(x.Count, dts.Count);
		if (n < 10)
		{
			return 0f;
		}
		int tail = Mathf.Max(3, n / 5);
		Vector3 end = Vector3.zero;
		for (int i = n - tail; i < n; i++)
		{
			end += x[i];
		}
		end /= (float)tail;
		float peak = 0f;
		for (int j = 0; j < n; j++)
		{
			peak = Mathf.Max(peak, (x[j] - end).magnitude);
		}
		if (peak < 1E-4f)
		{
			return 0f;
		}
		int last = 0;
		for (int k = 0; k < n; k++)
		{
			if ((x[k] - end).magnitude > peak * 0.2f)
			{
				last = k;
			}
		}
		float t = 0f;
		for (int l = 1; l <= last; l++)
		{
			t += dts[l];
		}
		return t;
	}

	private static void Sample()
	{
		foreach (KeyValuePair<SbChara, BellyThighPhysicsController> item in Chars())
		{
			SbChara key = item.Key;
			BellyThighPhysicsController value = item.Value;
			if (!_acc.TryGetValue(key, out var value2))
			{
				value2 = (_acc[key] = new Acc());
			}
			value2.Dts.Add(Time.deltaTime);
			float[] now = PerfNow(key);
			if (value2.PerfPrev != null)
			{
				for (int pi = 0; pi < now.Length; pi++)
				{
					float d = now[pi] - value2.PerfPrev[pi];
					value2.PerfSum[pi] += (d >= 0f) ? d : now[pi];
				}
			}
			value2.PerfPrev = now;
			if (value2.BonesStart < 0.0)
			{
				value2.BonesStart = JiggleDriver.SimMsTotal;
			}
			value2.BonesEnd = JiggleDriver.SimMsTotal;
			if (value2.GcStart < 0)
			{
				value2.GcStart = GC.CollectionCount(0);
			}
			value2.GcEnd = GC.CollectionCount(0);
			if (value2.RegStart.Count == 0 && key.BodySmr != null)
			{
				SbSkinApplier ap = SbSkin.GetApplier(key.BodySmr);
				if (ap != null)
				{
					foreach (SbSkinRegion rg in ap.Regions)
					{
						if (rg != null && !rg.IsCloth)
						{
							value2.RegStart[rg] = rg.PerfSolveMs;
							value2.RegStartN[rg] = rg.PerfSolves;
						}
					}
				}
			}
			if (value != null)
			{
				for (int i = 0; i < Jiggle.GroupCount; i++)
				{
					value2.ZonePeak[i] = Mathf.Max(value2.ZonePeak[i], value.GroupMotion[i]);
				}
				Vector3[] zsum = new Vector3[Jiggle.GroupCount];
				int[] zcnt = new int[Jiggle.GroupCount];
				foreach (BellyThighPhysicsController.JiggleBone jb in value.Bones)
				{
					if (jb != null && !jb.Rotational && jb.HasApplied)
					{
						zsum[(int)jb.Group] += jb.AppliedWorld;
						zcnt[(int)jb.Group]++;
					}
				}
				for (int z = 0; z < Jiggle.GroupCount; z++)
				{
					if (zcnt[z] > 0)
					{
						AddTrace(value2, "z" + z, zsum[z] / (float)zcnt[z] * 1000f);
					}
				}
				// One breast spring, frame by frame (dumptrace bust / bustRaw):
				// drawn offset in character axes, mm; the free state's distance
				// from its target, mm, and the bone's gain.
				foreach (BellyThighPhysicsController.JiggleBone jb2 in value.Bones)
				{
					string tk = (jb2 == null || jb2.Bone == null) ? null
						: jb2.Bone.name == "cf_s_bust03_L" ? "bust" : jb2.Bone.name == "cf_s_siri_L" ? "butt" : jb2.Bone.name == "cf_s_thigh01_L" ? "thigh" : null;
					if (tk != null && value.ChaControl != null)
					{
						Transform root = value.ChaControl.transform;
						AddTrace(value2, tk, root.InverseTransformDirection(jb2.HasApplied ? jb2.AppliedWorld : Vector3.zero) * 1000f);
						Transform par = jb2.Bone.parent;
						Vector3 tgt = (par != null) ? par.TransformPoint(jb2.BaseLocal) : jb2.BaseLocal;
						AddTrace(value2, tk + "Raw", new Vector3((jb2.Particle - tgt).magnitude * 1000f, jb2.LastAmp, 0f));
					}
				}
				value2.EyeWob = Mathf.Max(value2.EyeWob, value.EyeWobNow);
				value2.EyeUv = Mathf.Max(value2.EyeUv, value.EyeUvNow);
				value2.PulseUp = Mathf.Max(value2.PulseUp, value.PupilPulseNow);
				value2.PulseDown = Mathf.Max(value2.PulseDown, -value.PupilPulseNow);
				value2.Squash = Mathf.Max(value2.Squash, Mathf.Abs(value.PupilSquashNow));
				if (value.EyeHas != null && value.EyeLastSetScale != null && value.EyeBaseScale != null)
				{
					for (int e = 0; e < value.EyeHas.Length; e++)
					{
						if (value.EyeHas[e] && value.EyeBaseScale[e].x > 1E-6f && value.EyeBaseScale[e].y > 1E-6f)
						{
							value2.EyeFrames++;
							value2.TexScale = Mathf.Max(value2.TexScale, Mathf.Max(Mathf.Abs(value.EyeLastSetScale[e].x / value.EyeBaseScale[e].x - 1f), Mathf.Abs(value.EyeLastSetScale[e].y / value.EyeBaseScale[e].y - 1f)));
						}
					}
				}
				if (Time.unscaledTime - value.ContactLastAt < 0.05f)
				{
					value2.ContactBones = Math.Max(value2.ContactBones, value.ContactLastCount);
				}
			}
			int num = 0;
			int num2 = 0;
			for (int j = 0; j < key.LowerRegions.Count; j++)
			{
				SbSkinRegion sbSkinRegion = key.LowerRegions[j];
				if (sbSkinRegion != null && sbSkinRegion.LowerTissue != null)
				{
					num2++;
					if (sbSkinRegion.LowerTissue.Asleep)
					{
						num++;
					}
					value2.ContactNodes = Math.Max(value2.ContactNodes, sbSkinRegion.LowerTissue.ContactNodes);
				}
			}
			value2.Lattices = num2;
			value2.AsleepMin = Math.Min(value2.AsleepMin, num);
			value2.AsleepMax = Math.Max(value2.AsleepMax, num);
			if (key.BodySmr == null)
			{
				continue;
			}
			SbSkinApplier applier = SbSkin.GetApplier(key.BodySmr);
			SbOriginalMeshData original = SbSoft.GetOriginal(key.BodySmr);
			if (applier == null || original == null || applier.WorkVerts == null || original.BaseVertices == null)
			{
				continue;
			}
			Vector3[] workVerts = applier.WorkVerts;
			Vector3[] baseVertices = original.BaseVertices;
			for (int k = 0; k < applier.Regions.Count; k++)
			{
				SbSkinRegion sbSkinRegion2 = applier.Regions[k];
				if (sbSkinRegion2 == null || sbSkinRegion2.IsCloth || sbSkinRegion2.VertIdx == null || sbSkinRegion2.Bulk == null)
				{
					continue;
				}
				float num3 = 0f;
				Vector3 axis = Vector3.zero;
				int[] vertIdx = sbSkinRegion2.VertIdx;
				float yMin = float.MaxValue;
				float yMax = float.MinValue;
				foreach (int num4 in vertIdx)
				{
					if (num4 >= 0 && num4 < baseVertices.Length)
					{
						yMin = Mathf.Min(yMin, baseVertices[num4].y);
						yMax = Mathf.Max(yMax, baseVertices[num4].y);
					}
				}
				float third = (yMax - yMin) / 3f;
				float[] prof = new float[16];
				Vector2 ends = Vector2.zero;
				foreach (int num4 in vertIdx)
				{
					if (num4 >= 0 && num4 < workVerts.Length && num4 < baseVertices.Length)
					{
						Vector3 d = workVerts[num4] - baseVertices[num4];
						num3 = Mathf.Max(num3, d.sqrMagnitude);
						axis.x = Mathf.Max(axis.x, Mathf.Abs(d.x));
						axis.y = Mathf.Max(axis.y, Mathf.Abs(d.y));
						axis.z = Mathf.Max(axis.z, Mathf.Abs(d.z));
						float by = baseVertices[num4].y;
						int band = Mathf.Clamp((int)((yMax - by) / Mathf.Max(1E-6f, yMax - yMin) * 16f), 0, 15);
						prof[band] = Mathf.Max(prof[band], d.magnitude);
						if (by >= yMax - third)
						{
							ends.x = Mathf.Max(ends.x, d.magnitude);
						}
						else if (by <= yMin + third)
						{
							ends.y = Mathf.Max(ends.y, d.magnitude);
						}
					}
				}
				float num5 = Mathf.Sqrt(num3) / SbSkin.LowerBindScale * 1000f;
				string groupKey = sbSkinRegion2.Bulk.GroupKey ?? "?";
				if (!value2.VertPeak.TryGetValue(groupKey, out var vp) || vp.Length != vertIdx.Length)
				{
					vp = (value2.VertPeak[groupKey] = new float[vertIdx.Length]);
					Vector3[] vb = new Vector3[vertIdx.Length];
					for (int q = 0; q < vertIdx.Length; q++)
					{
						int gq = vertIdx[q];
						vb[q] = (gq >= 0 && gq < baseVertices.Length) ? baseVertices[gq] : Vector3.zero;
					}
					value2.VertBind[groupKey] = vb;
				}
				for (int q = 0; q < vertIdx.Length; q++)
				{
					int gq = vertIdx[q];
					if (gq >= 0 && gq < workVerts.Length && gq < baseVertices.Length)
					{
						vp[q] = Mathf.Max(vp[q], (workVerts[gq] - baseVertices[gq]).magnitude * 1000f / SbSkin.LowerBindScale);
					}
				}
				value2.RegionProfile.TryGetValue(groupKey, out var profPeak);
				if (profPeak == null)
				{
					profPeak = (value2.RegionProfile[groupKey] = new float[16]);
				}
				for (int b = 0; b < 16; b++)
				{
					profPeak[b] = Mathf.Max(profPeak[b], prof[b] * 1000f / SbSkin.LowerBindScale);
				}
				int[][] adj = Adjacency(sbSkinRegion2, original);
				double lapSq = 0.0;
				float lapMax = 0f;
				int lapN = 0;
				Vector3 centroid = Vector3.zero;
				int cN = 0;
				for (int q = 0; q < vertIdx.Length; q++)
				{
					int gq = vertIdx[q];
					if (gq < 0 || gq >= workVerts.Length || gq >= baseVertices.Length)
					{
						continue;
					}
					Vector3 dq = workVerts[gq] - baseVertices[gq];
					centroid += dq;
					cN++;
					int[] nb = adj[q];
					if (nb.Length < 2)
					{
						continue;
					}
					Vector3 avg = Vector3.zero;
					int an = 0;
					foreach (int r in nb)
					{
						int gr = vertIdx[r];
						if (gr >= 0 && gr < workVerts.Length && gr < baseVertices.Length)
						{
							avg += workVerts[gr] - baseVertices[gr];
							an++;
						}
					}
					if (an >= 2)
					{
						float lap = (dq - avg / (float)an).magnitude;
						lapSq += (double)(lap * lap);
						lapMax = Mathf.Max(lapMax, lap);
						lapN++;
					}
				}
				float mmScale = 1000f / SbSkin.LowerBindScale;
				if (lapN > 0)
				{
					Vector2 rough = new Vector2((float)Math.Sqrt(lapSq / (double)lapN) * mmScale, lapMax * mmScale);
					value2.RegionRough.TryGetValue(groupKey, out var roughPeak);
					value2.RegionRough[groupKey] = Vector2.Max(roughPeak, rough);
				}
				if (cN > 0)
				{
					AddTrace(value2, groupKey, centroid / (float)cN * mmScale);
				}
				value2.RegionPeak.TryGetValue(groupKey, out var value3);
				value2.RegionPeak[groupKey] = Mathf.Max(value3, num5);
				axis *= 1000f / SbSkin.LowerBindScale;
				value2.RegionAxis.TryGetValue(groupKey, out var axisPeak);
				value2.RegionAxis[groupKey] = Vector3.Max(axisPeak, axis);
				ends *= 1000f / SbSkin.LowerBindScale;
				value2.RegionEnds.TryGetValue(groupKey, out var endsPeak);
				value2.RegionEnds[groupKey] = Vector2.Max(endsPeak, ends);
			}
		}
	}

	private static void Report()
	{
		Log("report over " + _sampleTotal + " frames");
		foreach (KeyValuePair<SbChara, Acc> item in _acc)
		{
			if (item.Key == null)
			{
				continue;
			}
			Acc value = item.Value;
			StringBuilder stringBuilder = new StringBuilder();
			stringBuilder.Append(item.Key.name).Append(" mesh mm:");
			foreach (KeyValuePair<string, float> item2 in value.RegionPeak)
			{
				stringBuilder.Append(' ').Append(item2.Key).Append('=')
					.Append(item2.Value.ToString("F1", CultureInfo.InvariantCulture));
			}
			Log(stringBuilder.ToString());
			StringBuilder axes = new StringBuilder();
			axes.Append(item.Key.name).Append(" mesh mm side/up/fwd:");
			foreach (KeyValuePair<string, Vector3> item3 in value.RegionAxis)
			{
				axes.Append(' ').Append(item3.Key).Append('=')
					.Append(item3.Value.x.ToString("F1", CultureInfo.InvariantCulture)).Append('/')
					.Append(item3.Value.y.ToString("F1", CultureInfo.InvariantCulture)).Append('/')
					.Append(item3.Value.z.ToString("F1", CultureInfo.InvariantCulture));
			}
			Log(axes.ToString());
			StringBuilder ends2 = new StringBuilder();
			ends2.Append(item.Key.name).Append(" mesh mm top/bottom third:");
			foreach (KeyValuePair<string, Vector2> item4 in value.RegionEnds)
			{
				ends2.Append(' ').Append(item4.Key).Append('=')
					.Append(item4.Value.x.ToString("F1", CultureInfo.InvariantCulture)).Append('/')
					.Append(item4.Value.y.ToString("F1", CultureInfo.InvariantCulture));
			}
			Log(ends2.ToString());
			foreach (KeyValuePair<string, float[]> pr in value.RegionProfile)
			{
				StringBuilder pl = new StringBuilder(item.Key.name + " mesh profile " + pr.Key + " mm top->bottom:");
				foreach (float f in pr.Value)
				{
					pl.Append(' ').Append(f.ToString("F1", CultureInfo.InvariantCulture));
				}
				Log(pl.ToString());
			}
			StringBuilder rough2 = new StringBuilder();
			rough2.Append(item.Key.name).Append(" mesh faceting mm rms/worst:");
			foreach (KeyValuePair<string, Vector2> item5 in value.RegionRough)
			{
				rough2.Append(' ').Append(item5.Key).Append('=')
					.Append(item5.Value.x.ToString("F2", CultureInfo.InvariantCulture)).Append('/')
					.Append(item5.Value.y.ToString("F2", CultureInfo.InvariantCulture));
			}
			Log(rough2.ToString());
			StringBuilder hz = new StringBuilder();
			hz.Append(item.Key.name).Append(" swing Hz:");
			foreach (KeyValuePair<string, List<Vector3>> item6 in value.Trace)
			{
				string label = item6.Key;
				if (label.StartsWith("z", StringComparison.Ordinal) && int.TryParse(label.Substring(1), out var zi))
				{
					label = ((JiggleGroup)zi).ToString();
				}
				hz.Append(' ').Append(label).Append('=')
					.Append(SwingHz(item6.Value, value.Dts).ToString("F1", CultureInfo.InvariantCulture));
			}
			Log(hz.ToString());
			StringBuilder settle = new StringBuilder();
			settle.Append(item.Key.name).Append(" settle s:");
			foreach (KeyValuePair<string, List<Vector3>> item7 in value.Trace)
			{
				string label2 = item7.Key;
				if (label2.StartsWith("z", StringComparison.Ordinal) && int.TryParse(label2.Substring(1), out var zi2))
				{
					label2 = ((JiggleGroup)zi2).ToString();
				}
				settle.Append(' ').Append(label2).Append('=')
					.Append(SettleSeconds(item7.Value, value.Dts).ToString("F2", CultureInfo.InvariantCulture));
			}
			Log(settle.ToString());
			StringBuilder stringBuilder2 = new StringBuilder();
			stringBuilder2.Append(item.Key.name).Append(" bones (mm / deg):");
			for (int i = 0; i < Jiggle.GroupCount; i++)
			{
				float num = value.ZonePeak[i];
				bool flag = (JiggleGroup)i == JiggleGroup.Shoulder || (JiggleGroup)i == JiggleGroup.Hips || (JiggleGroup)i == JiggleGroup.Elbow || (JiggleGroup)i == JiggleGroup.Knee || (JiggleGroup)i == JiggleGroup.Fingers;
				stringBuilder2.Append(' ').Append(((JiggleGroup)i).ToString()).Append('=')
					.Append((flag ? num : (num * 1000f)).ToString("F1", CultureInfo.InvariantCulture));
			}
			Log(stringBuilder2.ToString());
			Log(item.Key.name + " pupil: drive=" + value.EyeWob.ToString("F3", CultureInfo.InvariantCulture)
				+ " eyeOffset=" + value.EyeUv.ToString("F3", CultureInfo.InvariantCulture)
				+ " pulse=+" + (value.PulseUp * 100f).ToString("F1", CultureInfo.InvariantCulture) + "%/-" + (value.PulseDown * 100f).ToString("F1", CultureInfo.InvariantCulture) + "%"
				+ " squash=" + (value.Squash * 100f).ToString("F1", CultureInfo.InvariantCulture) + "%"
				+ " texScale=" + (value.TexScale * 100f).ToString("F1", CultureInfo.InvariantCulture) + "%"
				+ " eyeFrames=" + value.EyeFrames);
			{
				float total = 0f;
				foreach (float dt in value.Dts) total += dt;
				int fr = Mathf.Max(1, value.Dts.Count - 1);
				float[] ps = value.PerfSum;
				StringBuilder perf = new StringBuilder();
				perf.Append(item.Key.name).Append(" perf: fps=").Append((value.Dts.Count / Mathf.Max(total, 1E-4f)).ToString("F1", CultureInfo.InvariantCulture))
					.Append(" frame=").Append((1000f * total / Mathf.Max(1, value.Dts.Count)).ToString("F1", CultureInfo.InvariantCulture)).Append("ms");
				perf.Append(" | mesh LU=").Append((ps[0] / fr).ToString("F2", CultureInfo.InvariantCulture)).Append(" (");
				for (int pi = 1; pi <= 9; pi++)
				{
					perf.Append(PerfKeys[pi]).Append(' ').Append((ps[pi] / fr).ToString("F2", CultureInfo.InvariantCulture)).Append(pi < 9 ? " " : ")");
				}
				perf.Append(" fixed=").Append((ps[10] / fr).ToString("F2", CultureInfo.InvariantCulture)).Append("ms/frame in ").Append((ps[11] / fr).ToString("F2", CultureInfo.InvariantCulture)).Append(" steps");
				perf.Append(" job=").Append((ps[12] / fr).ToString("F2", CultureInfo.InvariantCulture)).Append(" apply=").Append((ps[14] / fr).ToString("F2", CultureInfo.InvariantCulture));
				perf.Append(" [q ").Append((ps[16] / fr).ToString("F2", CultureInfo.InvariantCulture))
					.Append(" skin ").Append((ps[17] / fr).ToString("F2", CultureInfo.InvariantCulture))
					.Append(" solve ").Append((ps[18] / fr).ToString("F2", CultureInfo.InvariantCulture))
					.Append(" map ").Append((ps[19] / fr).ToString("F2", CultureInfo.InvariantCulture)).Append(']');
				perf.Append(" upload body ").Append((ps[20] / fr).ToString("F2", CultureInfo.InvariantCulture))
					.Append(" cloth ").Append((ps[21] / fr).ToString("F2", CultureInfo.InvariantCulture));
				perf.Append(" | bones=").Append(((value.BonesEnd - value.BonesStart) / fr).ToString("F2", CultureInfo.InvariantCulture)).Append("ms/frame");
				perf.Append(" | gc/s=").Append(((value.GcEnd - value.GcStart) / Mathf.Max(total, 1E-4f)).ToString("F2", CultureInfo.InvariantCulture));
				Log(perf.ToString());
				StringBuilder regs = new StringBuilder(item.Key.name + " regions ms/frame:");
				foreach (KeyValuePair<SbSkinRegion, double> rs in value.RegStart)
				{
					if (rs.Key == null) continue;
					double d = rs.Key.PerfSolveMs - rs.Value;
					if (d < 0.0005 * fr) continue;
					regs.Append(' ').Append(rs.Key.Bulk != null ? (rs.Key.Bulk.GroupKey ?? "?") : "?").Append('=').Append((d / fr).ToString("F2", CultureInfo.InvariantCulture));
				}
				Log(regs.ToString());
			}
			Log(item.Key.name + " contact: mesh points " + value.ContactNodes + ", bones " + value.ContactBones + " | resting lattices " + ((value.AsleepMin == int.MaxValue) ? 0 : value.AsleepMin) + ".." + value.AsleepMax + " of " + value.Lattices + " | since load: body uploads skipped (unchanged) " + item.Key.LiveUploadSkips + ", frames at half rate (small on screen) " + item.Key.LiveFarSkips);
		}
	}
}
