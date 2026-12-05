using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using KK_BellyThighPhysics;
using MeinaForge;
using UnityEngine;

namespace HS2Studio.SoftBody;

/// <summary>
/// The plugin's window (look and widgets in IejKit,
/// pictograms in IejGlyphs). Three views:
///  - Home: the character's power, the strength of everything, then every
///    zone as a tile by body area (pictogram = on/off, name = details,
///    bar = strength).
///  - Zone: on/off, which engine drives it, strength, and the few
///    sliders that matter for that engine - each one written straight into
///    the settings the engine reads every frame, with a live readout.
///  - Settings (gear): extras, apply to everyone, window, repair.
/// Physics runs only for characters switched on here; everything is saved
/// with the scene.
/// </summary>
internal static class IejQuick
{
	private const int ViewList = -2;

	private const int ViewSettings = -3;

	private const float W = 480f;

	private const float HeaderH = 60f;

	private const float TileH = 58f;

	private const float KnobH = 58f;

	private const int ZoneBreast = (int)JiggleGroup.Breast;

	private const int ZoneButt = (int)JiggleGroup.Butt;

	private const int ZonePupil = (int)JiggleGroup.Pupil;

	private const int ZoneClothes = (int)JiggleGroup.Clothes;

	private static readonly IejGlyph[] AreaGlyphs = new IejGlyph[6] { IejGlyph.AreaHead, IejGlyph.AreaFace, IejGlyph.AreaTorso, IejGlyph.AreaArms, IejGlyph.AreaLegs, IejGlyph.AreaOther };

	private static readonly string[] Scales = new string[4] { "80%", "100%", "120%", "140%" };

	private static readonly float[] ScaleValues = new float[4] { 0.8f, 1f, 1.2f, 1.4f };

	private static readonly string[] MaxLabels = new string[4] { "200%", "300%", "400%", "500%" };

	/// <summary>Clothes reach while its slider is held (m; NaN = none). A
	/// change rebuilds every character, so it is written only on release.</summary>
	private static float _reachPending = float.NaN;

	/// <summary>-2 = home, -3 = settings, 0.. = a zone.</summary>
	private static int _view = ViewList;

	private static float _scrollList;

	private static float _scrollZone;

	private static float _scrollSettings;

	private static float _hList;

	private static float _hZone;

	private static float _hSettings;

	private static Texture2D _mark;


	private static float S(float v)
	{
		return MfTheme.S(v);
	}

	/// <summary>Self-test: show a view (-2 home, -3 or -1 settings, 0.. a zone).</summary>
	internal static void ShowView(int view)
	{
		_view = (view == -1) ? ViewSettings : view;
	}

	internal static float Width => S(W);

	internal static float Height => Mathf.Min(S(780f), (float)Screen.height - 40f);

	/// <summary>Where the window can be dragged (the header without its buttons).</summary>
	internal static Rect DragRect(float w)
	{
		return new Rect(0f, 0f, w - S(170f), S(HeaderH));
	}

	internal static void Draw(float w, float h, MfTarget target, Action close)
	{
		SbChara chara = SbUI.CharaOf(target);
		BellyThighPhysicsController jc = JellyUI.CtrlOf(target);
		bool has = chara != null || jc != null;
		if (!has && _view >= 0)
		{
			_view = ViewList;
		}
		string name = has ? (string.IsNullOrEmpty(target.Name) ? "character" : target.Name) : "no character selected";
		if (_view == ViewSettings)
		{
			Header(w, "Settings", "every character", back: true, chara, jc, close);
			DrawSettings(w, h, chara, jc);
		}
		else if (_view >= 0)
		{
			Header(w, SbUI.QuickZoneTitle(_view), name, back: true, chara, jc, close);
			DrawZone(w, h, chara, jc, _view);
		}
		else
		{
			Header(w, MfPlugin.PluginName, name, back: false, chara, jc, close);
			DrawHome(w, h, chara, jc);
		}
	}

	// ------------------------------------------------------------------
	// Shared
	// ------------------------------------------------------------------

	private static bool MasterOn(SbChara chara, BellyThighPhysicsController jc)
	{
		if (chara != null)
		{
			return chara.CharacterEnabled && SbMain.GloballyEnabled;
		}
		return jc != null && jc.SimEnabled;
	}

	private static void SetMaster(SbChara chara, BellyThighPhysicsController jc, bool on)
	{
		if (chara != null)
		{
			chara.CharacterEnabled = on;
			if (on && !SbMain.GloballyEnabled)
			{
				SbMain.GloballyEnabled = true;
			}
		}
		if (jc != null)
		{
			jc.SimEnabled = on;
		}
		if (on && BellyThighPhysicsPlugin.Enabled != null && !BellyThighPhysicsPlugin.Enabled.Value)
		{
			BellyThighPhysicsPlugin.Enabled.Value = true;
		}
	}

	private static void Go(int view)
	{
		_view = view;
		if (view >= 0)
		{
			_scrollZone = 0f;
		}
		GUIUtility.ExitGUI();
	}

	private static IejGlyph ZoneGlyph(int zone)
	{
		switch ((JiggleGroup)zone)
		{
		case JiggleGroup.Belly: return IejGlyph.Belly;
		case JiggleGroup.Thigh: return IejGlyph.Thigh;
		case JiggleGroup.Cheek: return IejGlyph.Cheek;
		case JiggleGroup.Biceps: return IejGlyph.Biceps;
		case JiggleGroup.Pussy: return IejGlyph.Pussy;
		case JiggleGroup.Hair: return IejGlyph.Hair;
		case JiggleGroup.Eyes: return IejGlyph.Eyes;
		case JiggleGroup.Neck: return IejGlyph.Neck;
		case JiggleGroup.Calf: return IejGlyph.Calf;
		case JiggleGroup.Chin: return IejGlyph.Chin;
		case JiggleGroup.Brows: return IejGlyph.Brows;
		case JiggleGroup.Lips: return IejGlyph.Lips;
		case JiggleGroup.Nose: return IejGlyph.Nose;
		case JiggleGroup.Forearm: return IejGlyph.Forearm;
		case JiggleGroup.Ears: return IejGlyph.Ears;
		case JiggleGroup.Pupil: return IejGlyph.Pupil;
		case JiggleGroup.Clothes: return IejGlyph.Clothes;
		case JiggleGroup.Back: return IejGlyph.Back;
		case JiggleGroup.Butt: return IejGlyph.Butt;
		case JiggleGroup.Mouth: return IejGlyph.Mouth;
		case JiggleGroup.Breast: return IejGlyph.Breast;
		case JiggleGroup.Shoulder: return IejGlyph.Shoulder;
		case JiggleGroup.Hips: return IejGlyph.Hips;
		case JiggleGroup.Elbow: return IejGlyph.Elbow;
		case JiggleGroup.Knee: return IejGlyph.Knee;
		case JiggleGroup.Fingers: return IejGlyph.Fingers;
		case JiggleGroup.Pelvis: return IejGlyph.Pelvis;
		default: return IejGlyph.None;
		}
	}

	private static void Header(float w, string title, string sub, bool back, SbChara chara, BellyThighPhysicsController jc, Action close)
	{
		bool has = chara != null || jc != null;
		bool on = has && MasterOn(chara, jc);
		float x;
		if (back)
		{
			if (IejKit.IconButton(new Rect(S(10f), S(14f), S(32f), S(32f)), IejGlyph.ArrowBack, "Back", null, 16f))
			{
				Go(ViewList);
			}
			x = S(50f);
		}
		else
		{
			if (IejKit.Repaint)
			{
				Rect logo = new Rect(S(14f), S(14f), S(32f), S(32f));
				MfTheme.Round(logo, IejKit.A(IejKit.Pink, on ? 0.18f : 0.08f), 9f);
				MfTheme.Ring(logo, IejKit.A(IejKit.Pink, on ? 0.5f : 0.2f), 9f);
				if (_mark == null)
				{
					_mark = MfIcon.Mark(64);
				}
				Color old = GUI.color;
				GUI.color = new Color(1f, 1f, 1f, old.a * (on ? 1f : 0.45f));
				GUI.DrawTexture(new Rect(Mathf.Round(logo.center.x - S(11f)), Mathf.Round(logo.center.y - S(11f)), S(22f), S(22f)), _mark);
				GUI.color = old;
			}
			x = S(56f);
		}
		Rect closeR = new Rect(w - S(10f) - S(32f), S(14f), S(32f), S(32f));
		Rect pill = new Rect(closeR.x - S(8f) - S(74f), S(16f), S(74f), S(28f));
		Rect gear = new Rect(pill.x - S(6f) - S(32f), S(14f), S(32f), S(32f));
		float right = back ? pill.x : gear.x;
		if (!back && IejKit.IconButton(gear, IejGlyph.Gear, "Settings", null, 17f))
		{
			Go(ViewSettings);
		}
		if (IejKit.Repaint)
		{
			float tw = right - S(10f) - x;
			IejKit.Text(new Rect(x, S(11f), tw, S(20f)), title, 14.5f, bold: true, IejKit.Ink);
			if (!back)
			{
				float nw = IejKit.TextW(title, 14.5f, bold: true);
				if (nw + S(40f) < tw)
				{
					IejKit.Pill(new Rect(x + nw + S(8f), S(13f), S(32f), S(17f)), MfPlugin.Version, IejKit.Pink);
				}
			}
			IejKit.Text(new Rect(x, S(31f), tw, S(17f)), sub, 11.5f, bold: false, IejKit.Sub);
		}
		if (has)
		{
			bool hover = IejKit.Hover(pill);
			if (IejKit.Repaint)
			{
				if (on)
				{
					MfTheme.Round(pill, hover ? Color.Lerp(IejKit.Pink, Color.white, 0.12f) : IejKit.Pink, 999f);
				}
				else
				{
					MfTheme.Round(pill, hover ? IejKit.PanelHi : IejKit.Well, 999f);
					MfTheme.Ring(pill, IejKit.LineHi, 999f);
				}
				Color fg = on ? IejKit.Dark : IejKit.Sub;
				IejKit.Glyph(new Rect(pill.x + S(10f), pill.y, S(16f), pill.height), IejGlyph.Power, fg, 14f);
				IejKit.Text(new Rect(pill.x + S(30f), pill.y, pill.width - S(34f), pill.height), on ? "ON" : "OFF", 12f, bold: true, fg);
			}
			IejKit.Tip(pill, on ? "Physics on. Click: off (settings kept)." : "Physics off. Click: on.");
			if (IejKit.Click(pill))
			{
				SetMaster(chara, jc, !on);
				GUIUtility.ExitGUI();
			}
		}
		if (IejKit.IconButton(closeR, IejGlyph.Close, "Close", null, 14f))
		{
			close();
			GUIUtility.ExitGUI();
		}
		IejKit.AccentLine(new Rect(0f, S(HeaderH), w, S(2f)), on);
	}

	/// <summary>A strength row: pictogram, label, slider, %, reset. True when changed.</summary>
	private static bool StrengthRow(float w, float y, string label, ref float value, string tip)
	{
		Rect icon = new Rect(S(14f), y, S(20f), S(32f));
		Rect lab = new Rect(S(38f), y, S(80f), S(32f));
		Rect reset = new Rect(w - S(12f) - S(28f), y + S(2f), S(28f), S(28f));
		Rect val = new Rect(reset.x - S(46f), y, S(44f), S(32f));
		Rect slider = new Rect(lab.xMax, y + S(4f), val.x - S(4f) - lab.xMax, S(24f));
		float max = Mathf.Max(MfShell.StrengthMaxSetting, value);
		bool changed = false;
		if (IejKit.Repaint)
		{
			IejKit.Glyph(icon, IejGlyph.Strength, IejKit.Pink, 16f);
			IejKit.Text(lab, label, 12.5f, bold: true, IejKit.Ink);
			bool mod = Mathf.Abs(value - 1f) > 0.001f;
			IejKit.Text(val, Mathf.RoundToInt(value * 100f) + "%", 12f, bold: mod, mod ? IejKit.Ink : IejKit.Mute, TextAnchor.MiddleRight);
		}
		IejKit.Tip(lab, tip);
		float v = IejKit.Slider(slider, value, 0f, max, 1f, IejKit.Pink);
		v = Mathf.Round(v * 20f) / 20f;
		if (Mathf.Abs(v - value) > 0.0001f)
		{
			value = v;
			changed = true;
		}
		if (IejKit.IconButton(reset, IejGlyph.Reset, "Back to 100%", null, 14f) && Mathf.Abs(value - 1f) > 0.0001f)
		{
			value = 1f;
			changed = true;
		}
		return changed;
	}

	private static float BeginScroll(Rect view, ref float scroll, float contentH)
	{
		Event e = Event.current;
		float max = Mathf.Max(0f, contentH - view.height);
		if (e.type == EventType.ScrollWheel && view.Contains(e.mousePosition))
		{
			scroll = Mathf.Clamp(scroll + e.delta.y * S(26f), 0f, max);
			e.Use();
		}
		scroll = Mathf.Clamp(scroll, 0f, max);
		GUI.BeginGroup(view);
		MfTheme.SetHoverClip(new Rect(0f, 0f, view.width, view.height));
		return -scroll;
	}

	private static void EndScroll(Rect view, ref float scroll, float contentH)
	{
		MfTheme.ClearHoverClip();
		GUI.EndGroup();
		if (contentH > view.height)
		{
			Rect track = new Rect(view.xMax - S(6f), view.y + S(4f), S(4f), view.height - S(8f));
			scroll = MfTheme.ScrollBar(track, scroll, contentH, view.height);
		}
	}

	private static bool Visible(float y, float hgt, float viewH)
	{
		return y + hgt >= 0f && y <= viewH;
	}

	// ------------------------------------------------------------------
	// Home
	// ------------------------------------------------------------------

	private static void DrawHome(float w, float h, SbChara chara, BellyThighPhysicsController jc)
	{
		float y = S(HeaderH + 2f) + S(12f);
		if (chara == null && jc == null)
		{
			Rect card = new Rect(S(12f), y, w - S(24f), S(150f));
			IejKit.Card(card);
			IejKit.Glyph(new Rect(card.x, card.y + S(18f), card.width, S(56f)), IejGlyph.AreaHead, IejKit.Mute, 46f);
			IejKit.Text(new Rect(card.x, card.y + S(82f), card.width, S(22f)), "Select a character in the Workspace", 13.5f, bold: true, IejKit.Ink, TextAnchor.MiddleCenter);
			IejKit.Text(new Rect(card.x, card.y + S(106f), card.width, S(20f)), "The window shows and changes the selected one.", 11.5f, bold: false, IejKit.Sub, TextAnchor.MiddleCenter);
			return;
		}
		bool on = MasterOn(chara, jc);
		if (!on)
		{
			Rect b = new Rect(S(12f), y, w - S(24f), S(58f));
			if (IejKit.Repaint)
			{
				MfTheme.Round(b, IejKit.A(IejKit.Amber, 0.1f), 9f);
				MfTheme.Ring(b, IejKit.A(IejKit.Amber, 0.4f), 9f);
				IejKit.Glyph(new Rect(b.x + S(10f), b.y, S(26f), b.height), IejGlyph.Power, IejKit.Amber, 20f);
				IejKit.Text(new Rect(b.x + S(44f), b.y + S(9f), b.width - S(170f), S(20f)), "Physics is off for this character", 13f, bold: true, IejKit.Ink);
				IejKit.Text(new Rect(b.x + S(44f), b.y + S(29f), b.width - S(170f), S(18f)), "Only characters you switch on get it.", 11.5f, bold: false, IejKit.Sub);
			}
			if (IejKit.Button(new Rect(b.xMax - S(12f) - S(110f), b.y + S(12f), S(110f), S(34f)), "Turn on", IejGlyph.Power, IejKit.Look.Primary))
			{
				SetMaster(chara, jc, on: true);
				GUIUtility.ExitGUI();
			}
			y += S(70f);
		}
		if (jc != null)
		{
			float value = jc.MasterGain;
			if (StrengthRow(w, y, "Strength", ref value, "How much everything moves. 100% = standard."))
			{
				jc.MasterGain = value;
			}
			y += S(40f);
		}
		Rect view = new Rect(0f, y, w, h - y - S(8f));
		float top = BeginScroll(view, ref _scrollList, _hList);
		try
		{
			float yy = top;
			string[] areas = SbUI.QuickSectionNames;
			float half = Mathf.Floor((w - S(24f) - S(8f)) * 0.5f);
			for (int i = 0; i < BellyThighPhysicsPlugin.ZoneRows.Length; i++)
			{
				int[] zones = BellyThighPhysicsPlugin.ZoneRows[i];
				yy = AreaHeader(w, yy, i, areas[i], zones, chara, jc, view.height);
				for (int k = 0; k < zones.Length; k++)
				{
					Rect tile = new Rect(S(12f) + (k % 2) * (half + S(8f)), yy + (k / 2) * (S(TileH) + S(8f)), half, S(TileH));
					if (Visible(tile.y, tile.height, view.height))
					{
						ZoneTile(tile, zones[k], chara, jc);
					}
				}
				yy += ((zones.Length + 1) / 2) * (S(TileH) + S(8f)) + S(8f);
			}
			_hList = yy - top + S(4f);
		}
		finally
		{
			EndScroll(view, ref _scrollList, _hList);
		}
	}

	private const string GameWhy = "The game has its own jiggle for breasts and butt (DynamicBone). Two engines on the same flesh fight each other, so only one moves a part. On: this plugin moves it (its mesh flesh, on bones only while the mesh engine is not running) and the game's own physics for that part is paused for this character. Off: the plugin leaves the part alone and the game's physics works as without the plugin - keep it off for the game's own look, or when another mod drives these bones.";

	private static readonly GUIContent _gameWhy = new GUIContent(GameWhy);

	/// <summary>Settings: breasts and butt - this
	/// plugin's physics or the game's own (DynamicBone), never both.</summary>
	private static float GameSection(float w, float y, SbChara chara, BellyThighPhysicsController jc)
	{
		IejKit.Caption(new Rect(S(16f), y, w - S(32f), S(16f)), "Breasts and butt - plugin or game", "this character");
		y += S(22f);
		float tw = w - S(32f);
		float th = Mathf.Ceil(MfTheme.Lbl(11.5f, strong: false, IejKit.Sub, TextAnchor.UpperLeft, wrap: true).CalcHeight(_gameWhy, tw));
		IejKit.Text(new Rect(S(16f), y, tw, th), GameWhy, 11.5f, bold: false, IejKit.Sub, TextAnchor.UpperLeft, wrap: true);
		y += th + S(10f);
		if (chara == null && jc == null)
		{
			IejKit.Text(new Rect(S(16f), y, tw, S(20f)), "Select a character in the Workspace.", 12f, bold: false, IejKit.Mute);
			return y + S(36f);
		}
		float half = Mathf.Floor((w - S(24f) - S(8f)) * 0.5f);
		GameTile(new Rect(S(12f), y, half, S(48f)), IejGlyph.Breast, "Breasts", "breasts", ZoneBreast, chara, jc);
		GameTile(new Rect(S(12f) + half + S(8f), y, half, S(48f)), IejGlyph.Butt, "Butt", "butt", ZoneButt, chara, jc);
		return y + S(48f) + S(18f);
	}

	private static void GameTile(Rect r, IejGlyph glyph, string title, string what, int zone, SbChara chara, BellyThighPhysicsController jc)
	{
		bool on = SbUI.QuickZoneState(chara, jc, zone) != MfTheme.StateIndicator.Off;
		Rect sw = new Rect(r.xMax - S(12f) - S(38f), Mathf.Round(r.center.y - S(11f)), S(38f), S(22f));
		IejKit.Card(r, IejKit.Hover(r));
		if (IejKit.Repaint)
		{
			IejKit.Glyph(new Rect(r.x + S(8f), r.y, S(32f), r.height), glyph, on ? IejKit.Pink : IejKit.Mute, 22f, 0.5f);
			IejKit.Text(new Rect(r.x + S(46f), r.y + S(7f), sw.x - r.x - S(50f), S(18f)), title, 12.5f, bold: true, IejKit.Ink);
			IejKit.Text(new Rect(r.x + S(46f), r.y + S(25f), sw.x - r.x - S(50f), S(16f)), on ? "this plugin's physics" : "the game's physics", 10.5f, bold: false, on ? IejKit.Pink : IejKit.Mute);
		}
		string tip = "On: this plugin. Off: the game's own " + what + " physics.";
		bool v = IejKit.Switch(sw, on, enabled: true, tip);
		IejKit.Tip(r, tip);
		if (v != on || IejKit.Click(r))
		{
			SbUI.QuickSetZone(chara, jc, zone, !on);
			GUIUtility.ExitGUI();
		}
	}

	private static float AreaHeader(float w, float y, int area, string name, int[] zones, SbChara chara, BellyThighPhysicsController jc, float viewH)
	{
		float hgt = S(36f);
		if (Visible(y, hgt, viewH))
		{
			int onCount = 0;
			for (int i = 0; i < zones.Length; i++)
			{
				if (SbUI.QuickZoneState(chara, jc, zones[i]) != MfTheme.StateIndicator.Off)
				{
					onCount++;
				}
			}
			if (IejKit.Repaint)
			{
				IejKit.Glyph(new Rect(S(14f), y + S(8f), S(22f), S(24f)), AreaGlyphs[Mathf.Clamp(area, 0, AreaGlyphs.Length - 1)], IejKit.Sub, 18f);
				IejKit.Text(new Rect(S(42f), y + S(8f), S(140f), S(24f)), name, 13.5f, bold: true, IejKit.Ink);
				float nw = IejKit.TextW(name, 13.5f, bold: true);
				IejKit.Text(new Rect(S(42f) + nw + S(10f), y + S(8f), S(120f), S(24f)), onCount + " of " + zones.Length + " on", 11f, bold: false, IejKit.Mute);
			}
			Rect sw = new Rect(w - S(16f) - S(36f), y + S(10f), S(36f), S(20f));
			bool any = onCount > 0;
			bool v = IejKit.Switch(sw, any, enabled: true, any ? ("Switch every " + name.ToLowerInvariant() + " zone off") : ("Switch every " + name.ToLowerInvariant() + " zone on"));
			if (v != any)
			{
				SbUI.QuickSetSection(chara, jc, area, v);
				GUIUtility.ExitGUI();
			}
		}
		return y + hgt + S(4f);
	}

	private static void ZoneTile(Rect r, int zone, SbChara chara, BellyThighPhysicsController jc)
	{
		MfTheme.StateIndicator state = SbUI.QuickZoneState(chara, jc, zone);
		bool off = state == MfTheme.StateIndicator.Off;
		string title = SbUI.QuickZoneTitle(zone);
		Rect badge = new Rect(r.x + S(9f), Mathf.Round(r.center.y - S(19f)), S(38f), S(38f));
		Rect open = new Rect(badge.xMax + S(4f), r.y, r.xMax - badge.xMax - S(4f), S(30f));
		bool hoverOpen = IejKit.Hover(open);
		IejKit.Card(r, hoverOpen);
		string badgeTip = off ? ("Switch " + title + " on") : ((state == MfTheme.StateIndicator.On) ? ("Switch " + title + " off (settings are kept)") : (title + " is on, but this character's physics (or its engine) is off"));
		if (IejKit.Badge(badge, ZoneGlyph(zone), state, 24f, badgeTip))
		{
			SbUI.QuickSetZone(chara, jc, zone, off);
			GUIUtility.ExitGUI();
		}
		float nx = badge.xMax + S(10f);
		if (IejKit.Repaint)
		{
			IejKit.Text(new Rect(nx, r.y + S(8f), r.xMax - nx - S(30f), S(18f)), title, 12.5f, !off, off ? IejKit.Mute : IejKit.Ink);
			if (zone != ZonePupil)
			{
				bool mesh = SbUI.QuickIsMesh(chara, jc, zone);
				IejKit.Glyph(new Rect(r.xMax - S(26f), r.y + S(8f), S(18f), S(18f)), mesh ? IejGlyph.Mesh : IejGlyph.Bone, IejKit.A(mesh ? IejKit.Peach : IejKit.Lilac, off ? 0.45f : 1f), 13f);
			}
			if (hoverOpen)
			{
				IejKit.Glyph(new Rect(r.xMax - S(44f), r.y + S(8f), S(16f), S(18f)), IejGlyph.Chevron, IejKit.Sub, 11f);
			}
		}
		if (zone != ZonePupil)
		{
			bool mesh2 = SbUI.QuickIsMesh(chara, jc, zone);
			IejKit.Tip(new Rect(r.xMax - S(26f), r.y + S(8f), S(18f), S(18f)), mesh2 ? "Mesh: the flesh is simulated" : "Bones: the bones swing");
		}
		if (jc != null)
		{
			float value = jc.ZoneGain[zone];
			Rect val = new Rect(r.xMax - S(46f), r.y + S(30f), S(38f), S(20f));
			Rect slider = new Rect(nx - S(6f), r.y + S(30f), val.x - nx + S(4f), S(20f));
			float max = Mathf.Max(MfShell.StrengthMaxSetting, value);
			float v = IejKit.Slider(slider, value, 0f, max, 1f, off ? IejKit.Mute : IejKit.Pink, thin: true);
			v = Mathf.Round(v * 20f) / 20f;
			if (Mathf.Abs(v - value) > 0.0001f)
			{
				jc.ZoneGain[zone] = v;
			}
			if (IejKit.Repaint)
			{
				bool mod = Mathf.Abs(value - 1f) > 0.001f;
				IejKit.Text(val, Mathf.RoundToInt(value * 100f) + "%", 11f, mod, mod ? IejKit.Ink : IejKit.Mute, TextAnchor.MiddleRight);
			}
			IejKit.Tip(slider, "Strength of " + title + " (double-click: 100%)");
		}
		IejKit.Tip(open, "Settings of " + title);
		if (IejKit.Click(open))
		{
			Go(zone);
		}
	}

	// ------------------------------------------------------------------
	// Zone
	// ------------------------------------------------------------------

	private static void DrawZone(float w, float h, SbChara chara, BellyThighPhysicsController jc, int zone)
	{
		float y = S(HeaderH + 2f) + S(12f);
		string title = SbUI.QuickZoneTitle(zone);
		MfTheme.StateIndicator state = SbUI.QuickZoneState(chara, jc, zone);
		bool off = state == MfTheme.StateIndicator.Off;
		bool mesh = SbUI.QuickIsMesh(chara, jc, zone);
		Rect hero = new Rect(S(12f), y, w - S(24f), S(66f));
		IejKit.Card(hero);
		if (IejKit.Badge(new Rect(hero.x + S(10f), hero.y + S(10f), S(46f), S(46f)), ZoneGlyph(zone), state, 30f, off ? ("Switch " + title + " on") : ("Switch " + title + " off")))
		{
			SbUI.QuickSetZone(chara, jc, zone, off);
			GUIUtility.ExitGUI();
		}
		Rect sw = new Rect(hero.xMax - S(14f) - S(42f), Mathf.Round(hero.center.y - S(12f)), S(42f), S(24f));
		if (IejKit.Repaint)
		{
			IejKit.Text(new Rect(hero.x + S(68f), hero.y + S(12f), sw.x - hero.x - S(72f), S(22f)), title, 15f, bold: true, IejKit.Ink);
			string line;
			Color c;
			if (off)
			{
				line = "Off - does not move";
				c = IejKit.Mute;
			}
			else if (state == MfTheme.StateIndicator.Paused)
			{
				line = "Paused - this character's physics is off";
				c = IejKit.Amber;
			}
			else if (zone == ZonePupil)
			{
				line = "On - the pupils pulse with the eyes";
				c = IejKit.Pink;
			}
			else
			{
				line = (!mesh) ? "On - bones: the deform bones swing" : ((zone == ZoneBreast || zone == ZoneButt) ? "On - the whole part swings and its flesh moves" : "On - its flesh moves, held at the joints");
				c = mesh ? IejKit.Peach : IejKit.Lilac;
			}
			IejKit.Text(new Rect(hero.x + S(68f), hero.y + S(36f), sw.x - hero.x - S(72f), S(18f)), line, 11.5f, bold: false, c);
		}
		bool v = IejKit.Switch(sw, !off, enabled: true, off ? "Switch on" : "Switch off (settings are kept)");
		if (v == off)
		{
			SbUI.QuickSetZone(chara, jc, zone, v);
			GUIUtility.ExitGUI();
		}
		y += S(78f);
		if (jc != null)
		{
			float gain = jc.ZoneGain[zone];
			if (StrengthRow(w, y, "Strength", ref gain, "How much " + title + " moves. 100% = as set."))
			{
				jc.ZoneGain[zone] = gain;
			}
			y += S(40f);
		}
		bool styled = SbUI.QuickHasStyle(zone);
		int style = styled ? SbUI.QuickZoneStyle(chara, jc, zone) : SbStyle.Standard;
		if (styled)
		{
			IejKit.Caption(new Rect(S(16f), y, w - S(32f), S(16f)), "Physics mode", ((zone == ZoneBreast) ? BreastStyleNotes : StyleNotes)[Mathf.Clamp(style, 0, 3)]);
			y += S(22f);
			Rect sseg = new Rect(S(12f), y, w - S(24f), S(38f));
			int sp = IejKit.Segments(sseg, SbStyle.Names, StyleGlyphs, style, 11.5f);
			IejKit.Tip(sseg, (zone == ZoneBreast) ? BreastStyleHelp : StyleHelp);
			if (sp != style && sp >= 0)
			{
				SwitchStyleKeepSliders(chara, jc, zone, style, sp);
				GUIUtility.ExitGUI();
			}
			if (IejKit.Repaint)
			{
				IejKit.Text(new Rect(S(16f), y + S(41f), w - S(32f), S(15f)), "Each mode is its own physics, not a slider preset - your sliders stay.", 10.5f, bold: false, IejKit.Mute);
			}
			y += S(64f);
		}
		int standard = SbUI.QuickZoneStandard(chara, jc, zone);
		bool atStandard = styled ? SbUI.QuickZoneAtStyle(chara, jc, zone) : (SbUI.QuickZoneLevel(chara, jc, zone) == standard);
		int kind = SbUI.QuickKnobKind(chara, jc, zone);
		List<Knob> knobs = Knobs(chara, jc, zone, kind, styled ? (10 + SbStyle.Clamp(style)) : standard);
		IejKit.Caption(new Rect(S(16f), y, w - S(32f), S(16f)), "How it moves", Summary(jc, zone, kind));
		y += S(24f);
		Rect view = new Rect(0f, y, w, h - y - S(8f));
		float top = BeginScroll(view, ref _scrollZone, _hZone);
		try
		{
			float yy = top;
			if (knobs.Count == 0 && IejKit.Repaint)
			{
				IejKit.Text(new Rect(S(16f), yy, w - S(32f), S(36f)), "Nothing to set for this zone here.", 12f, bold: false, IejKit.Sub);
				yy += S(40f);
			}
			for (int i = 0; i < knobs.Count; i++)
			{
				if (Visible(yy, S(KnobH), view.height))
				{
					KnobRow(w, yy, knobs[i]);
				}
				yy += S(KnobH);
			}
			yy += S(6f);
			Rect reset = new Rect(S(12f), yy, w - S(24f), S(36f));
			// A styled part goes back to its style's own values.
			string home = (styled && style != SbStyle.Game) ? SbStyle.Names[SbStyle.Clamp(style)] : "Standard";
			string resetOn = styled ? ("Sliders to " + home + " defaults") : ("Back to " + home);
			string resetOff = styled ? ("Sliders at " + home + " defaults") : (home + " - nothing changed");
			if (Visible(yy, reset.height, view.height) && IejKit.Button(reset, atStandard ? resetOff : resetOn, IejGlyph.Reset, IejKit.Look.Ghost, !atStandard, "Every slider to " + home + "'s own values. Strength stays."))
			{
				if (styled)
				{
					SbUI.QuickApplyStyle(chara, jc, zone, (style == SbStyle.Game) ? SbStyle.Standard : style);
				}
				else
				{
					SbUI.QuickSetZoneLevel(chara, jc, zone, standard);
				}
				GUIUtility.ExitGUI();
			}
			yy += S(48f);
			if (zone == ZoneClothes)
			{
				yy = ClothFitSection(w, yy, view.height);
			}
			_hZone = yy - top;
		}
		finally
		{
			EndScroll(view, ref _scrollZone, _hZone);
		}
	}

	// ------------------------------------------------------------------
	// Clothes page: how garments keep clear of the moving flesh (every
	// character, mesh flesh - SbSkin's cloth floor via SbMain.ApplyClothFit)
	// ------------------------------------------------------------------

	private static readonly List<Knob> _fitKnobs = new List<Knob>();

	private static ConfigEntry<float>[] _fitEntries;

	private static float ClothFitSection(float w, float y, float viewH)
	{
		if (SbMain.CfgClothOffsetMm == null)
		{
			return y;
		}
		if (_fitKnobs.Count == 0)
		{
			BuildFitKnobs();
		}
		if (Visible(y, S(24f), viewH))
		{
			IejKit.Caption(new Rect(S(16f), y + S(4f), w - S(32f), S(16f)), "Through the body", "every character, mesh");
		}
		y += S(28f);
		for (int i = 0; i < _fitKnobs.Count; i++)
		{
			if (Visible(y, S(KnobH), viewH))
			{
				KnobRow(w, y, _fitKnobs[i]);
			}
			y += S(KnobH);
		}
		y += S(6f);
		bool standard = EntriesStandard(_fitEntries);
		Rect reset = new Rect(S(12f), y, w - S(24f), S(36f));
		if (Visible(y, reset.height, viewH) && IejKit.Button(reset, standard ? "Standard fit - nothing changed" : "Back to the standard fit", IejGlyph.Reset, IejKit.Look.Ghost, !standard, "All six back to standard."))
		{
			for (int i = 0; i < _fitEntries.Length; i++)
			{
				_fitEntries[i].Value = (float)_fitEntries[i].DefaultValue;
			}
			GUIUtility.ExitGUI();
		}
		return y + S(48f);
	}

	private static void BuildFitKnobs()
	{
		_fitEntries = new ConfigEntry<float>[6] { SbMain.CfgClothOffsetMm, SbMain.CfgClothGapKept, SbMain.CfgClothRoomMm, SbMain.CfgClothRoomShare, SbMain.CfgClothHeldCm, SbMain.CfgClothInsideCm };
		_fitKnobs.Add(FitKnob(IejGlyph.Clothes, "Offset", "skin-tight", "further off", SbMain.CfgClothOffsetMm, 0f, 6f, 0.1f, v => v.ToString("0.0") + " mm", "Extra gap garments keep above the flesh while it moves under them: the first fix when skin shows through tights, shorts or a jacket under strong shaking. It fades in with the motion, so a still body keeps the game's exact fit."));
		_fitKnobs.Add(FitKnob(IejGlyph.Squash, "Gap kept", "may close", "keeps all", SbMain.CfgClothGapKept, 0.5f, 1f, 0.01f, v => Mathf.RoundToInt(v * 100f) + "%", "How much of its own gap above the skin a garment keeps while the flesh moves. 100% = the gap it has in the pose stays as it is; lower lets the flesh come closer before the garment gives way."));
		_fitKnobs.Add(FitKnob(IejGlyph.Gauge, "Room on a swing", "none", "wide", SbMain.CfgClothRoomMm, 0f, 10f, 0.1f, v => v.ToString("0.0") + " mm", "The most extra room a garment gets while the skin under it swings outward (the skin held under tights and shorts keeps the same room). Higher = no patches of skin through the fabric at the top of a swing."));
		_fitKnobs.Add(FitKnob(IejGlyph.Side, "Room per swing", "small", "large", SbMain.CfgClothRoomShare, 0f, 0.5f, 0.01f, v => Mathf.RoundToInt(v * 100f) + "%", "Share of the skin's outward swing added as that room, up to Room on a swing."));
		_fitKnobs.Add(FitKnob(IejGlyph.UpDown, "Held up to", "close only", "loose too", SbMain.CfgClothHeldCm, 1f, 7f, 0.1f, v => v.ToString("0.0") + " cm", "Garment points up to this far above the skin are kept off it; farther ones (a skirt's hem, a loose coat) hang free. Raise it when a loose top or a skirt lets the flesh through. Works within Clothes reach (settings)."));
		_fitKnobs.Add(FitKnob(IejGlyph.FrontBack, "Inside up to", "none", "deep", SbMain.CfgClothInsideCm, 0f, 3f, 0.1f, v => v.ToString("0.0") + " cm", "Garment points that sit inside the skin already in the game's own pose (tights, a tight waistband) are kept from sinking deeper - up to this depth. Raise it when tight clothes sink into moving flesh."));
	}

	private static bool EntriesStandard(ConfigEntry<float>[] entries)
	{
		for (int i = 0; i < entries.Length; i++)
		{
			if (Mathf.Abs(entries[i].Value - (float)entries[i].DefaultValue) > 1e-4f)
			{
				return false;
			}
		}
		return true;
	}

	// ------------------------------------------------------------------
	// Settings: Clothes reach (a slider in the Extras card) and Contact
	// ------------------------------------------------------------------

	/// <summary>Clothes reach, 2-25 cm in steps of 0.5 cm. Shown from the
	/// held value while the slider is dragged; written when it is let go
	/// (a double-click writes at once).</summary>
	private static void ClothReachSlider(Rect card, float ry, Rect lab)
	{
		ConfigEntry<float> e = SbMain.CfgClothReachM;
		float cm = (float.IsNaN(_reachPending) ? e.Value : _reachPending) * 100f;
		float def = (float)e.DefaultValue * 100f;
		bool mod = Mathf.Abs(cm - def) > 0.01f;
		Rect val = new Rect(card.xMax - S(12f) - S(54f), ry, S(54f), S(40f));
		if (IejKit.Repaint)
		{
			IejKit.Text(val, cm.ToString("0.#") + " cm", 12f, bold: mod, mod ? IejKit.Pink : IejKit.Sub, TextAnchor.MiddleRight);
		}
		float nv = IejKit.Slider(new Rect(lab.xMax, ry + S(9f), val.x - lab.xMax - S(4f), S(22f)), cm, 2f, SbMain.ClothReachMaxM * 100f, def, IejKit.Pink);
		if (Mathf.Abs(nv - cm) > 1e-4f)
		{
			_reachPending = Mathf.Clamp(Mathf.Round(nv * 2f) * 0.5f, 2f, SbMain.ClothReachMaxM * 100f) * 0.01f;
		}
		if (!float.IsNaN(_reachPending) && GUIUtility.hotControl == 0)
		{
			float m = _reachPending;
			_reachPending = float.NaN;
			if (Mathf.Abs(m - e.Value) > 1e-4f)
			{
				e.Value = m;
			}
		}
	}

	private static readonly List<Knob> _contactKnobs = new List<Knob>();

	private static ConfigEntry<float>[] _contactEntries;

	/// <summary>How bodies press the flesh, for every character: the touching
	/// capsules' thickness, the depth at which a body passes through, how fast
	/// the flesh gives way (SbMain.ApplyContactTune).</summary>
	private static float ContactSection(float w, float y, float viewH, bool contact)
	{
		if (SbMain.CfgContactThickMm == null)
		{
			return y;
		}
		if (_contactKnobs.Count == 0)
		{
			BuildContactKnobs();
		}
		if (Visible(y, S(16f), viewH))
		{
			IejKit.Caption(new Rect(S(16f), y, w - S(32f), S(16f)), "Contact - how bodies press", contact ? "every character" : "Contact is off");
		}
		y += S(22f);
		for (int i = 0; i < _contactKnobs.Count; i++)
		{
			if (Visible(y, S(KnobH), viewH))
			{
				KnobRow(w, y, _contactKnobs[i]);
			}
			y += S(KnobH);
		}
		y += S(6f);
		bool standard = EntriesStandard(_contactEntries);
		Rect reset = new Rect(S(12f), y, w - S(24f), S(36f));
		if (Visible(y, reset.height, viewH) && IejKit.Button(reset, standard ? "Standard contact - nothing changed" : "Back to the standard contact", IejGlyph.Reset, IejKit.Look.Ghost, !standard, "All three back to standard."))
		{
			for (int i = 0; i < _contactEntries.Length; i++)
			{
				_contactEntries[i].Value = (float)_contactEntries[i].DefaultValue;
			}
			GUIUtility.ExitGUI();
		}
		return y + S(52f);
	}

	private static void BuildContactKnobs()
	{
		_contactEntries = new ConfigEntry<float>[3] { SbMain.CfgContactThickMm, SbMain.CfgContactDeepCm, SbMain.CfgContactGiveWay };
		_contactKnobs.Add(FitKnob(IejGlyph.Contact, "Thickness", "as the game", "thicker", SbMain.CfgContactThickMm, 0f, 30f, 0.5f, v => v.ToString("0.#") + " mm", "Extra thickness of every touching body. The game's colliders are often thinner than the body you see, so it sinks into the flesh before it touches it; thicker = the flesh gives way earlier. Mesh legs, butt and arms and the bone zones; the breasts' fine contact feels the real body surface. Works while Contact is on."));
		_contactKnobs.Add(FitKnob(IejGlyph.FrontBack, "Passes through at", "sooner", "deeper", SbMain.CfgContactDeepCm, 2f, 25f, 0.5f, v => v.ToString("0.#") + " cm", "A body sunk deeper than this into the flesh passes through it instead of pushing it, as in the game (the push fades out around this depth). Higher = deep presses still dent; lower = bodies that overlap a lot leave the flesh alone."));
		_contactKnobs.Add(FitKnob(IejGlyph.Speed, "Give way", "slowly", "at once", SbMain.CfgContactGiveWay, 0.25f, 4f, 0.05f, v => "x" + v.ToString("0.00"), "How fast the flesh gets out of a touching body's way. Higher = less clipping on quick touches; very high can make the flesh twitch."));
	}

	private static Knob FitKnob(IejGlyph glyph, string label, string low, string high, ConfigEntry<float> e, float min, float max, float step, Func<float, string> show, string help)
	{
		return new Knob
		{
			Glyph = glyph,
			Label = label,
			Low = low,
			High = high,
			Min = min,
			Max = max,
			Ref = (float)e.DefaultValue,
			Get = () => e.Value,
			// Rounded to the slider's step: the config is written on every
			// change, and a drag would otherwise write it every frame.
			Set = delegate(float v)
			{
				float r = Mathf.Clamp(Mathf.Round(v / step) * step, min, max);
				if (Mathf.Abs(r - e.Value) > step * 0.5f)
				{
					e.Value = r;
				}
			},
			Show = () => show(e.Value),
			Help = help
		};
	}

	private static string Summary(BellyThighPhysicsController jc, int zone, int kind)
	{
		if (kind == 0 && SbUI.QuickZoneReadout(jc, zone, out var hz, out var settle))
		{
			return hz.ToString("0.0") + " swings/s, calm in " + settle.ToString("0.0") + " s";
		}
		if (kind == 1 || kind == 2)
		{
			return "mesh flesh";
		}
		return null;
	}

	private static void KnobRow(float w, float y, Knob k)
	{
		float v = k.Get();
		bool mod = k.Ref >= k.Min && Mathf.Abs(v - k.Ref) > (k.Max - k.Min) * 0.004f;
		Rect icon = new Rect(S(14f), y + S(3f), S(20f), S(20f));
		Rect lab = new Rect(S(40f), y + S(3f), w - S(180f), S(20f));
		Rect val = new Rect(w - S(16f) - S(130f), y + S(3f), S(130f), S(20f));
		if (IejKit.Repaint)
		{
			IejKit.Glyph(icon, k.Glyph, mod ? IejKit.Pink : IejKit.Sub, 15f);
			IejKit.Text(lab, k.Label, 12.5f, bold: true, IejKit.Ink);
			IejKit.Text(val, k.Show(), 12f, bold: mod, mod ? IejKit.Pink : IejKit.Sub, TextAnchor.MiddleRight);
			IejKit.Text(new Rect(S(16f), y + S(42f), (w - S(32f)) * 0.5f, S(13f)), k.Low, 10f, bold: false, IejKit.Mute);
			IejKit.Text(new Rect(w * 0.5f, y + S(42f), (w - S(32f)) * 0.5f, S(13f)), k.High, 10f, bold: false, IejKit.Mute, TextAnchor.MiddleRight);
		}
		IejKit.Tip(lab, k.Help + ((k.Ref >= k.Min) ? "\nDouble-click the slider: back to the standard value." : ""));
		float nv = IejKit.Slider(new Rect(S(8f), y + S(22f), w - S(16f), S(22f)), v, k.Min, k.Max, (k.Ref >= k.Min) ? k.Ref : (k.Min - 1f), IejKit.Pink);
		if (Mathf.Abs(nv - v) > 1e-5f)
		{
			k.Set(nv);
		}
	}

	// ------------------------------------------------------------------
	// The sliders of a zone (only what matters, each one checked to
	// reach the engine every frame - see the engines' Prepare / Configure)
	// ------------------------------------------------------------------

	private sealed class Knob
	{
		internal string Label;

		internal string Low;

		internal string High;

		internal string Help;

		internal IejGlyph Glyph;

		internal float Min;

		internal float Max;

		/// <summary>Value at the zone's level (the tick and double-click target);
		/// below Min = none.</summary>
		internal float Ref;

		internal Func<float> Get;

		internal Action<float> Set;

		internal Func<string> Show;
	}

	private static readonly List<Knob> _knobs = new List<Knob>();

	private static object _knobsFor;

	private static int _knobsZone = -1;

	private static int _knobsKind = -9;

	private static int _knobsLevel = -1;

	private static List<Knob> Knobs(SbChara chara, BellyThighPhysicsController jc, int zone, int kind, int level)
	{
		SbGroupSettings g = SbUI.QuickKnobSettings(chara, jc, zone, kind);
		object owner = (object)g ?? jc;
		if (owner == _knobsFor && zone == _knobsZone && kind == _knobsKind && level == _knobsLevel)
		{
			return _knobs;
		}
		_knobsFor = owner;
		_knobsZone = zone;
		_knobsKind = kind;
		_knobsLevel = level;
		_knobs.Clear();
		SbGroupSettings r = (level >= 10) ? SbUI.QuickKnobStyleReference(zone, kind, level - 10) : SbUI.QuickKnobReference(zone, kind, level);
		switch (kind)
		{
		case 0:
			BoneKnobs(jc, zone, g, r);
			break;
		case 1:
			LatticeKnobs(g, r, SbUI.MeshRegionOf(zone));
			break;
		case 2:
			VolumeKnobs(g, r);
			break;
		case 3:
			PupilKnobs(jc, level);
			break;
		}
		return _knobs;
	}

	private static void Add(IejGlyph glyph, string label, string low, string high, float min, float max, float reference, Func<float> get, Action<float> set, Func<string> show, string help)
	{
		_knobs.Add(new Knob
		{
			Glyph = glyph,
			Label = label,
			Low = low,
			High = high,
			Min = min,
			Max = max,
			Ref = reference,
			Get = get,
			Set = v => set(Mathf.Clamp(v, min, max)),
			Show = show,
			Help = help
		});
	}

	/// <summary>A direction slider's readout: 50 = normal.</summary>
	private static string Dir(float c)
	{
		int p = Mathf.RoundToInt((c - 50f) * 2f);
		if (p == 0)
		{
			return "normal";
		}
		return ((p > 0) ? "freer +" : "firmer ") + p + "%";
	}

	private const string DirHelp = " Higher = it gives way more in that direction (wider, slower there); lower = held firmer. 50 = normal.";

	private static float PoseOf(SbGroupSettings s)
	{
		return (s.PoseGravityInverted + s.PoseGravityForward + s.PoseGravityBack + s.PoseGravitySide) * 0.25f;
	}

	private static void SetPose(SbGroupSettings s, float v)
	{
		s.PoseGravityInverted = v;
		s.PoseGravityForward = v;
		s.PoseGravityBack = v;
		s.PoseGravitySide = v;
	}

	private const string PoseHelp = "How far the flesh settles towards gravity when the body leans, lies down or hangs upside down. Standing upright keeps the game's exact pose. 0 = no effect.";

	private static void BoneKnobs(BellyThighPhysicsController jc, int zone, SbGroupSettings g, SbGroupSettings r)
	{
		if (g == null)
		{
			return;
		}
		bool joint = JellyTissue.IsJoint(zone);
		bool face = JellyTissue.IsFace(zone);
		bool strands = zone == (int)JiggleGroup.Hair || zone == (int)JiggleGroup.Clothes;
		Add(IejGlyph.Speed, "Speed", "slower", "faster", -1f, 1f, r.QuicknessOffset, () => g.QuicknessOffset, v => g.QuicknessOffset = v, delegate
		{
			JellyTissue.Readout(zone, g, out var hz, out var _, out var _);
			return hz.ToString("0.0") + " swings/s";
		}, "How fast it swings back and forth. The readout is the swings per second this gives.");
		Add(IejGlyph.Wobble, "Wobble", "calms fast", "wobbles long", 0f, 1f, r.Bounce, () => g.Bounce, v => g.Bounce = v, delegate
		{
			JellyTissue.Readout(zone, g, out var _, out var _, out var settle);
			return "calm in " + settle.ToString("0.0") + " s";
		}, "How long it keeps wobbling after a move. The readout is the time it takes to calm down.");
		Add(IejGlyph.UpDown, "Up and down", "firmer", "freer", 0f, 100f, r.VerticalCompliance, () => g.VerticalCompliance, v => g.VerticalCompliance = v, () => Dir(g.VerticalCompliance), "Motion up and down." + DirHelp);
		if (!JellyTissue.IsHinge(zone))
		{
			Add(IejGlyph.Side, "Side to side", "firmer", "freer", 0f, 100f, r.HorizontalCompliance, () => g.HorizontalCompliance, v => g.HorizontalCompliance = v, () => Dir(g.HorizontalCompliance), "Motion to the left and right." + DirHelp);
		}
		Add(IejGlyph.FrontBack, "Front and back", "firmer", "freer", 0f, 100f, r.ForwardCompliance, () => g.ForwardCompliance, v => g.ForwardCompliance = v, () => Dir(g.ForwardCompliance), "Motion forward and back." + DirHelp);
		if (!joint && !JellyTissue.IsRigidLimb(zone) && SbUI.QuickBoneCount(jc, zone) >= 2)
		{
			Add(IejGlyph.OnePiece, "One piece", "parts move apart", "moves as one", 0f, 100f, 100f - r.InternalMobility, () => 100f - g.InternalMobility, v => g.InternalMobility = 100f - v, () => Mathf.RoundToInt(100f - g.InternalMobility) + "%", "How much the bones of this zone move together. High = one body, in step (a long breast bends as one piece); low = each part swings on its own and lags the next.");
		}
		if (!joint)
		{
			Add(IejGlyph.Gravity, "Settles with gravity", "none", "a lot", 0f, 3f, PoseOf(r), () => PoseOf(g), v => SetPose(g, v), () => PoseOf(g).ToString("0.00"), PoseHelp);
		}
		if (!joint && !face && !strands)
		{
			Add(IejGlyph.Landing, "Landing kick", "none", "strong", 0f, 3f, r.TissueImpact, () => g.TissueImpact, v => g.TissueImpact = v, () => g.TissueImpact.ToString("0.00"), "Animations carry no landing shock: this finds landings (a fall that stops suddenly) and gives the flesh a downward kick. 0 = off.");
		}
	}

	private static readonly IejGlyph[] StyleGlyphs = new IejGlyph[4] { IejGlyph.Level1, IejGlyph.Level2, IejGlyph.Level3, IejGlyph.Power };

	private static readonly string[] StyleNotes = new string[4] { "soft, swings wide", "the standard", "firm, settles fast", "the game's own physics" };

	/// <summary>The breast's own notes -
	/// Standard is the heavy swing that keeps its shape, Realistic the strong
	/// one, not the butt's and thighs' quick settle.</summary>
	private static readonly string[] BreastStyleNotes = new string[4] { "soft, slow, rings out long", "heavy, keeps its shape", "strongest: punchy, squeezes, settles fast", "the game's own physics" };

	private const string BreastStyleHelp = "Each mode is its own physics. Your sliders stay.\nSoft: slow, wide, changes shape.\nStandard: heavy, keeps its shape.\nRealistic: strongest, squeezes, settles fast.\nGame: the game's own physics.";

	private const string StyleHelp = "Each mode is its own physics. Your sliders stay.\nSoft: wobbly, swings wide.\nStandard: the default.\nRealistic: firm, settles fast.\nGame: the game's own physics.";

	/// <summary>A new physics mode for the zone that leaves every slider as
	/// the user set it, in both engines: the mode changes the physics under
	/// the sliders (mass, root, rebound, amplitude, how the flesh turns at
	/// the ends), not their values. The button under the sliders takes the
	/// mode's own values; a double-click takes one slider's. Back from Game
	/// the zone comes on with the sliders it had.</summary>
	private static void SwitchStyleKeepSliders(SbChara chara, BellyThighPhysicsController jc, int zone, int from, int to)
	{
		if (to == SbStyle.Game)
		{
			SbUI.QuickApplyStyle(chara, jc, zone, to);
			return;
		}
		if (from == SbStyle.Game)
		{
			SbUI.QuickSetZone(chara, jc, zone, on: true);
			from = SbUI.QuickZoneStyle(chara, jc, zone);
			if (from == SbStyle.Game)
			{
				SbUI.QuickApplyStyle(chara, jc, zone, to);
				return;
			}
		}
		List<Knob> kept = new List<Knob>();
		List<float> was = new List<float>();
		int shown = SbUI.QuickKnobKind(chara, jc, zone);
		KeepKnobs(chara, jc, zone, shown, 10 + SbStyle.Clamp(from), kept, was);
		if (shown != 0 && jc != null)
		{
			KeepKnobs(chara, jc, zone, 0, 10 + SbStyle.Clamp(from), kept, was);
		}
		SbUI.QuickApplyStyle(chara, jc, zone, to);
		for (int i = 0; i < kept.Count; i++)
		{
			if (Mathf.Abs(kept[i].Get() - was[i]) > 1e-5f)
			{
				kept[i].Set(was[i]);
			}
		}
		_knobsFor = null;
	}

	private static void KeepKnobs(SbChara chara, BellyThighPhysicsController jc, int zone, int kind, int level, List<Knob> kept, List<float> was)
	{
		if ((kind != 0 && kind != 1 && kind != 2) || (kind == 0 && jc == null) || (kind != 0 && chara == null))
		{
			return;
		}
		// Knobs keeps one list: a cleared key makes it build this kind's.
		_knobsFor = null;
		List<Knob> list = Knobs(chara, jc, zone, kind, level);
		for (int i = 0; i < list.Count; i++)
		{
			kept.Add(list[i]);
			was.Add(list[i].Get());
		}
	}

	private static float InwardOf(SbGroupSettings s)
	{
		return (s.Inward >= 0f) ? s.Inward : SbStyle.ButtInward(s.Style);
	}

	private static void LatticeKnobs(SbGroupSettings g, SbGroupSettings r, int region)
	{
		if (g == null)
		{
			return;
		}
		LatticeKnobsBase(g, r);
		if (region == 1)
		{
			Add(IejGlyph.Squash, "Pressed in", "barely", "fully", 0f, 1f, InwardOf(r), () => InwardOf(g), v => g.Inward = v, () => Mathf.RoundToInt(InwardOf(g) * 100f) + "%", "How much of the butt's inward motion is kept - the skin pressed into the body by its own swing and by a touch. Outward motion stays as it is.");
		}
		Add(IejGlyph.Gauge, "Reach", "short", "far", 0.3f, 3f, r.Reach, () => g.Reach, v => g.Reach = v, () => "x" + g.Reach.ToString("0.00"), "How far the skin may move before it is braked softly. Lower = calm, never far off; higher = bigger swings.");
		Add(IejGlyph.Soft, "Smooth skin", "fine ripples", "smooth", 0f, 100f, r.TissueSmooth, () => g.TissueSmooth, v => g.TissueSmooth = v, () => Mathf.RoundToInt(g.TissueSmooth).ToString(), "How evenly neighbouring skin moves: higher = no creases or edges, lower = finer ripples run over it.");
	}

	private static void LatticeKnobsBase(SbGroupSettings g, SbGroupSettings r)
	{
		Add(IejGlyph.Speed, "Speed", "slower", "faster", -1f, 1f, r.TissueSpeed, () => g.TissueSpeed, v => g.TissueSpeed = v, () => "x" + Mathf.Pow(2f, g.TissueSpeed * SbLowerTissue.SpeedRange).ToString("0.00"), "How fast the flesh swings. The readout is the swing rate against the middle of the slider.");
		Add(IejGlyph.Wobble, "Wobble", "calms fast", "wobbles long", 0f, 1f, r.Bounce, () => g.Bounce, v => g.Bounce = v, () => Mathf.RoundToInt(g.Bounce * 100f) + "%", "How long the flesh keeps wobbling after a move.");
		Add(IejGlyph.Soft, "Softness", "firm", "soft", 0f, 100f, r.TissueSoftness, () => g.TissueSoftness, v => g.TissueSoftness = v, () => Mathf.RoundToInt(g.TissueSoftness).ToString(), "Soft flesh changes its shape while it swings (waves run through it); firm flesh keeps its shape and moves as one piece.");
		Add(IejGlyph.UpDown, "Up and down", "firmer", "freer", 0f, 100f, r.TissueVertical, () => g.TissueVertical, v => g.TissueVertical = v, () => Dir(g.TissueVertical), "Motion along the limb, up and down." + DirHelp);
		Add(IejGlyph.Side, "Side to side", "firmer", "freer", 0f, 100f, r.TissueLateral, () => g.TissueLateral, v => g.TissueLateral = v, () => Dir(g.TissueLateral), "Motion to the sides." + DirHelp);
		Add(IejGlyph.FrontBack, "Front and back", "firmer", "freer", 0f, 100f, r.TissueForward, () => g.TissueForward, v => g.TissueForward = v, () => Dir(g.TissueForward), "Motion forward and back." + DirHelp);
		Add(IejGlyph.Landing, "Landing kick", "none", "strong", 0f, 3f, r.TissueImpact, () => g.TissueImpact, v => g.TissueImpact = v, () => g.TissueImpact.ToString("0.00"), "A downward kick of the flesh when a fall stops suddenly (landings, stomps). 0 = off.");
	}

	private static void VolumeKnobs(SbGroupSettings g, SbGroupSettings r)
	{
		if (g == null)
		{
			return;
		}
		Add(IejGlyph.Speed, "Speed", "slower", "faster", -1f, 1f, r.QuicknessOffset, () => g.QuicknessOffset, v => g.QuicknessOffset = v, () => "x" + Mathf.Pow(2f, 2f * g.QuicknessOffset).ToString("0.00"), "How fast the breast swings. The readout is the swing rate against the middle of the slider.");
		Add(IejGlyph.Wobble, "Wobble", "calms fast", "wobbles long", 0f, 1f, r.Bounce, () => g.Bounce, v => g.Bounce = v, () => Mathf.RoundToInt(g.Bounce * 100f) + "%", "How long the breast keeps wobbling after a move.");
		Add(IejGlyph.Soft, "Softness", "firm", "soft", 0f, 100f, r.JointPhysicsSoftness, () => g.JointPhysicsSoftness, v => g.JointPhysicsSoftness = v, () => Mathf.RoundToInt(g.JointPhysicsSoftness).ToString(), "Soft: the breast changes its shape while it swings, wider and slower. Firm: it keeps its round shape and swings quicker and tighter.");
		Add(IejGlyph.UpDown, "Up and down", "firmer", "freer", 0f, 100f, r.VerticalCompliance, () => g.VerticalCompliance, v => g.VerticalCompliance = v, () => Dir(g.VerticalCompliance), "Motion up and down." + DirHelp);
		Add(IejGlyph.Side, "Side to side", "firmer", "freer", 0f, 100f, r.HorizontalCompliance, () => g.HorizontalCompliance, v => g.HorizontalCompliance = v, () => Dir(g.HorizontalCompliance), "Motion to the left and right." + DirHelp);
		Add(IejGlyph.FrontBack, "Front and back", "firmer", "freer", 0f, 100f, r.ForwardCompliance, () => g.ForwardCompliance, v => g.ForwardCompliance = v, () => Dir(g.ForwardCompliance), "Motion forward and back." + DirHelp);
		Add(IejGlyph.OnePiece, "One piece", "parts move apart", "moves as one", 0f, 100f, 100f - r.InternalMobility, () => 100f - g.InternalMobility, v => g.InternalMobility = 100f - v, () => Mathf.RoundToInt(100f - g.InternalMobility) + "%", "How much the inside of the breast moves together with its surface. High = one body; low = the inside lags and slides against the rest.");
		Add(IejGlyph.Gravity, "Settles with gravity", "none", "a lot", 0f, 3f, PoseOf(r), () => PoseOf(g), v => SetPose(g, v), () => PoseOf(g).ToString("0.00"), PoseHelp);
		Add(IejGlyph.Squash, "Keep shape", "may go flat", "keeps round", 0f, 1f, r.KeepShape, () => g.KeepShape, v => g.KeepShape = v, () => Mathf.RoundToInt(g.KeepShape * 100f) + "%", "How much of the breast's backward squash toward the chest is taken out of what you see: it still swings and sways, but does not go flat. 0 = off.");
		Add(IejGlyph.FrontBack, "Squeeze into chest", "barely", "fully", 0f, 1.5f, r.ShapeSquash, () => g.ShapeSquash, v => g.ShapeSquash = v, () => "x" + g.ShapeSquash.ToString("0.00"), "How hard the body's forward and back moves press the breast into the chest (1 = all of it). Lower = it is pushed flat less.");
		Add(IejGlyph.Side, "Sideways push", "barely", "fully", 0f, 1.5f, r.ShapeSway, () => g.ShapeSway, v => g.ShapeSway = v, () => "x" + g.ShapeSway.ToString("0.00"), "How much of the body's side-to-side motion the breast takes in (1 = all of it).");
	}

	private static void PupilKnobs(BellyThighPhysicsController jc, int level)
	{
		if (jc == null)
		{
			return;
		}
		JellyTissue.PupilProfile(level, out var pulse, out var squash);
		Add(IejGlyph.Pulse, "Pulse", "none", "strong", 0f, 3f, pulse, () => jc.GroupAmp[ZonePupil], v => jc.GroupAmp[ZonePupil] = v, () => "x" + jc.GroupAmp[ZonePupil].ToString("0.00"), "How much the pupils grow and shrink as the eyes move.");
		Add(IejGlyph.Squash, "Squash", "none", "strong", 0f, 2f, squash, () => jc.GroupAxisX[ZonePupil], v => jc.GroupAxisX[ZonePupil] = v, () => "x" + jc.GroupAxisX[ZonePupil].ToString("0.00"), "How much up and down eye motion squashes the pupils (and stretches them back).");
	}

	// ------------------------------------------------------------------
	// Settings (gear)
	// ------------------------------------------------------------------

	private static void DrawSettings(float w, float h, SbChara chara, BellyThighPhysicsController jc)
	{
		float y0 = S(HeaderH + 2f) + S(6f);
		Rect view = new Rect(0f, y0, w, h - y0 - S(8f));
		float top = BeginScroll(view, ref _scrollSettings, _hSettings);
		try
		{
			float y = top + S(6f);
			y = GameSection(w, y, chara, jc);
			IejKit.Caption(new Rect(S(16f), y, w - S(32f), S(16f)), "Extras - each on its own");
			y += S(22f);
			bool contact = SbMain.MeshContact && BellyThighPhysicsPlugin.BoneContact != null && BellyThighPhysicsPlugin.BoneContact.Value;
			bool breastContact = contact && chara != null && chara.Mune != null && chara.Mune.ContactOn;
			bool ik = BellyThighPhysicsPlugin.SwingIkJoints != null && BellyThighPhysicsPlugin.SwingIkJoints.Value;
			Rect card = new Rect(S(12f), y, w - S(24f), S(44f) * 7f + S(8f));
			IejKit.Card(card);
			float ry = card.y + S(4f);
			if (SwitchRow(card, ref ry, IejGlyph.Contact, "Contact", "Bodies dent each other's flesh. Every character.", contact, enabled: true, out var nv))
			{
				if (SbMain.CfgMeshContact != null)
				{
					SbMain.CfgMeshContact.Value = nv;
				}
				if (BellyThighPhysicsPlugin.BoneContact != null)
				{
					BellyThighPhysicsPlugin.BoneContact.Value = nv;
				}
			}
			if (SwitchRow(card, ref ry, IejGlyph.OwnHands, "Own hands press", "Own hands dent own body. Needs Contact.", SbMain.MeshContactSelf, contact, out nv) && SbMain.CfgMeshContactSelf != null)
			{
				SbMain.CfgMeshContactSelf.Value = nv;
			}
			if (SwitchRow(card, ref ry, IejGlyph.Breast, "Breast contact", "Fingers sink into the breasts. Needs Contact.", breastContact, contact && chara != null && chara.Mune != null, out nv))
			{
				chara.Mune.ContactOn = nv;
			}
			if (SwitchRow(card, ref ry, IejGlyph.Skirt, "Skirts follow", "Skirts move with butt and thighs.", SbMain.SkirtFollow, enabled: true, out nv) && SbMain.CfgSkirtFollow != null)
			{
				SbMain.CfgSkirtFollow.Value = nv;
			}
			if (SwitchRow(card, ref ry, IejGlyph.Bracelet, "Accessories follow", "Bracelets, garters, anklets ride the flesh.", SbMain.AccessoryFollow, enabled: true, out nv) && SbMain.CfgAccessoryFollow != null)
			{
				SbMain.CfgAccessoryFollow.Value = nv;
			}
			if (SwitchRow(card, ref ry, IejGlyph.Ik, "Swing under IK", "Joints swing under Studio IK. Off: exact IK pose.", ik, BellyThighPhysicsPlugin.SwingIkJoints != null, out nv))
			{
				BellyThighPhysicsPlugin.SwingIkJoints.Value = nv;
			}
			Rect reachLab = new Rect(card.x + S(42f), ry, S(120f), S(40f));
			if (IejKit.Repaint)
			{
				IejKit.Glyph(new Rect(card.x + S(12f), ry, S(20f), S(40f)), IejGlyph.Clothes, IejKit.Sub, 15f);
				IejKit.Text(reachLab, "Clothes reach", 12.5f, bold: true, SbMain.CfgClothReachM != null ? IejKit.Ink : IejKit.Mute);
			}
			IejKit.Tip(reachLab, "How far from the flesh clothes still follow it. Only clothes. Applied on release.");
			if (SbMain.CfgClothReachM != null)
			{
				ClothReachSlider(card, ry, reachLab);
			}
			y = card.yMax + S(16f);
			y = ContactSection(w, y, view.height, contact);
			y = PerformanceSection(w, y, chara);
			IejKit.Caption(new Rect(S(16f), y, w - S(32f), S(16f)), "Scene");
			y += S(22f);
			if (IejKit.Button(new Rect(S(12f), y, w - S(24f), S(38f)), "Apply this character to everyone", IejGlyph.People, IejKit.Look.Ghost, jc != null, "Copy this character's settings to all."))
			{
				SbUI.QuickApplyToEveryone(chara, jc);
				GUIUtility.ExitGUI();
			}
			y += S(54f);
			IejKit.Caption(new Rect(S(16f), y, w - S(32f), S(16f)), "Window");
			y += S(22f);
			float ui = MfShell.UiScaleSetting;
			int si = 1;
			for (int i = 0; i < ScaleValues.Length; i++)
			{
				if (Mathf.Abs(ScaleValues[i] - ui) < Mathf.Abs(ScaleValues[si] - ui))
				{
					si = i;
				}
			}
			int sp = LabeledSegments(w, y, IejGlyph.Window, "Size", Scales, si, "Size of this window.");
			if (sp != si && sp >= 0)
			{
				MfShell.UiScaleSetting = ScaleValues[sp];
				GUIUtility.ExitGUI();
			}
			y += S(46f);
			int mi = Mathf.Clamp(Mathf.RoundToInt(MfShell.StrengthMaxSetting) - 2, 0, 3);
			int mp = LabeledSegments(w, y, IejGlyph.Gauge, "Strength up to", MaxLabels, mi, "How far the strength sliders go.");
			if (mp != mi && mp >= 0)
			{
				MfShell.StrengthMaxSetting = mp + 2;
					GUIUtility.ExitGUI();
				}
				y += S(58f);
				IejKit.Caption(new Rect(S(16f), y, w - S(32f), S(16f)), "Log");
				y += S(22f);
				Rect logCard = new Rect(S(12f), y, w - S(24f), S(48f));
				IejKit.Card(logCard);
				float ly = logCard.y + S(4f);
				if (SwitchRow(logCard, ref ly, IejGlyph.Wrench, "Debug mode (log)", "Detailed log for finding a problem. Off: no log.", MfLog.On, MfLog.Entry != null, out var logOn))
				{
					MfLog.Entry.Value = logOn;
				}
				y = logCard.yMax + S(16f);
			if (jc != null)
			{
				IejKit.Caption(new Rect(S(16f), y, w - S(32f), S(16f)), "Repair");
				y += S(22f);
				float third = Mathf.Floor((w - S(24f) - S(16f)) / 3f);
				if (IejKit.Button(new Rect(S(12f), y, third, S(36f)), "Find bones", IejGlyph.Wrench, IejKit.Look.Ghost, enabled: true, "After an uncensor or body swap."))
				{
					jc.SetupBones();
				}
				if (IejKit.Button(new Rect(S(12f) + third + S(8f), y, third, S(36f)), "Fix pose", IejGlyph.Reset, IejKit.Look.Ghost, enabled: true, "Rebuild the bones of a deformed character."))
				{
					jc.HardRepair();
				}
				if (IejKit.Button(new Rect(S(12f) + (third + S(8f)) * 2f, y, third, S(36f)), "Pause 10 s", IejGlyph.Pause, IejKit.Look.Ghost, enabled: true, "Bone physics off for 10 s, for posing."))
				{
					JiggleDriver.SuspendFor(10f);
				}
				y += S(48f);
			}
			_hSettings = y - top + S(8f);
		}
		finally
		{
			EndScroll(view, ref _scrollSettings, _hSettings);
		}
	}

	/// <summary>One switch row inside a card; true when it changed (value in nv).</summary>
	private static bool SwitchRow(Rect card, ref float y, IejGlyph glyph, string label, string tip, bool value, bool enabled, out bool nv)
	{
		Rect row = new Rect(card.x + S(4f), y, card.width - S(8f), S(40f));
		Rect sw = new Rect(row.xMax - S(10f) - S(38f), Mathf.Round(row.center.y - S(11f)), S(38f), S(22f));
		bool hover = enabled && IejKit.Hover(row);
		if (IejKit.Repaint)
		{
			if (hover)
			{
				MfTheme.Round(row, IejKit.A(Color.white, 0.04f), 7f);
			}
			IejKit.Glyph(new Rect(card.x + S(12f), y, S(20f), S(40f)), glyph, enabled ? (value ? IejKit.Pink : IejKit.Sub) : IejKit.A(IejKit.Mute, 0.6f), 15f, 0.5f);
			IejKit.Text(new Rect(card.x + S(42f), y, sw.x - card.x - S(46f), S(40f)), label, 12.5f, bold: true, enabled ? IejKit.Ink : IejKit.Mute);
		}
		y += S(44f);
		nv = IejKit.Switch(sw, value, enabled);
		IejKit.Tip(row, tip);
		bool rowClick = IejKit.Click(row);
		if (nv == value && enabled && rowClick)
		{
			nv = !value;
		}
		return nv != value;
	}

	private static float _fps;

	/// <summary>Performance mode and what this character costs now.</summary>
	private static float PerformanceSection(float w, float y, SbChara chara)
	{
		IejKit.Caption(new Rect(S(16f), y, w - S(32f), S(16f)), "Performance");
		y += S(22f);
		int cur = SbMain.PerformanceMode;
		int pick = LabeledSegments(w, y, IejGlyph.Gauge, "Speed", SbPerfTune.ModeNames, cur, "Quality: full look.\nBalanced: about 1/3 of the cost.\nFast: about 1/10, for crowded scenes.");
		if (pick != cur && pick >= 0)
		{
			SbMain.PerformanceMode = pick;
			GUIUtility.ExitGUI();
		}
		y += S(42f);
		if (IejKit.Repaint)
		{
			float dt = Time.unscaledDeltaTime;
			if (dt > 1E-05f)
			{
				float f = 1f / dt;
				_fps = (_fps <= 0f) ? f : (_fps + (f - _fps) * 0.05f);
			}
			string line = "Now " + _fps.ToString("F0") + " fps";
			if (chara != null && chara.AsyncJob != null)
			{
				line += " · this character: flesh " + chara.LastLateUpdateMs.ToString("F1") + " ms main + " + chara.AsyncJob.SolveMs.ToString("F1") + " ms threads";
			}
			line += " · bones (everyone) " + JiggleDriver.SimMs.ToString("F1") + " ms";
			IejKit.Text(new Rect(S(16f), y, w - S(32f), S(18f)), line, 11f, bold: false, IejKit.Sub);
		}
		return y + S(30f);
	}

	private static int LabeledSegments(float w, float y, IejGlyph glyph, string label, string[] labels, int index, string tip)
	{
		Rect lab = new Rect(S(42f), y, S(110f), S(36f));
		if (IejKit.Repaint)
		{
			IejKit.Glyph(new Rect(S(14f), y, S(20f), S(36f)), glyph, IejKit.Sub, 15f);
			IejKit.Text(lab, label, 12.5f, bold: true, IejKit.Ink);
		}
		IejKit.Tip(lab, tip);
		return IejKit.Segments(new Rect(lab.xMax, y, w - S(12f) - lab.xMax, S(36f)), labels, null, index, 11.5f);
	}
}
