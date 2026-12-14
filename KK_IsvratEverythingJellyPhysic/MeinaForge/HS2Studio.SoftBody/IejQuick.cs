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
/// Physics runs only for characters switched on here. A character's
/// settings are saved with the scene; the settings for everyone (clothes
/// fit, performance) are kept in the config.
/// </summary>
internal static class IejQuick
{
	private const int ViewList = -2;

	private const int ViewSettings = -3;

	/// <summary>The Contact page (Other section): the switch, the soft
	/// contact of each zone and the contact sliders, every character.</summary>
	private const int ViewContact = -4;

	private const float W = 480f;

	private const float HeaderH = 60f;

	private const float TileH = 58f;

	private const float KnobH = 58f;

	private const int ZoneBreast = (int)JiggleGroup.Breast;

	private const int ZoneButt = (int)JiggleGroup.Butt;

	private const int ZonePupil = (int)JiggleGroup.Pupil;

	private const int ZoneClothes = (int)JiggleGroup.Clothes;

	private static readonly IejGlyph[] AreaGlyphs = new IejGlyph[5] { IejGlyph.AreaHead, IejGlyph.AreaTorso, IejGlyph.AreaArms, IejGlyph.AreaLegs, IejGlyph.AreaOther };

	private static readonly string[] Scales = new string[4] { "80%", "100%", "120%", "140%" };

	private static readonly float[] ScaleValues = new float[4] { 0.8f, 1f, 1.2f, 1.4f };

	/// <summary>Clothes reach while its slider is held (m; NaN = none). A
	/// change rebuilds every character, so it is written only on release.</summary>
	private static float _reachPending = float.NaN;

	/// <summary>-2 = home, -3 = settings, -4 = contact, 0.. = a zone.</summary>
	private static int _view = ViewList;

	private static float _scrollContact;

	private static float _hContact;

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
			Header(w, "Settings", "all characters", back: true, chara, jc, close);
			DrawSettings(w, h, chara, jc);
		}
		else if (_view == ViewContact)
		{
			Header(w, "Contact", "all characters", back: true, chara, jc, close);
			DrawContact(w, h, chara, jc);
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

	/// <summary>Until when "Apply this character to everyone" waits for its
	/// second click (0: not asked).</summary>
	private static float _everyoneArmUntil;

	private static int _everyoneArmFor;

	/// <summary>Back to default: armed until, and for which character.</summary>
	private static float _defaultArmUntil;

	private static int _defaultArmFor;

	private const string DefaultTip = "This character back to what a newly added one gets: every zone's sliders, mode, strength and switch, and its soft contact. Its physics stays on. Other characters and the scene-wide settings (the Contact sliders, Clothes, Performance, Window) stay as they are. Click twice.";

	private static int _everyoneTextN = -1;

	private static string _everyoneConfirm;

	private static string _everyoneTip;

	private static void EveryoneText(int n)
	{
		if (n == _everyoneTextN)
		{
			return;
		}
		_everyoneTextN = n;
		string who = (n == 1) ? "1 other character" : (n + " other characters");
		_everyoneConfirm = "Click again: copy to " + who;
		_everyoneTip = (n <= 0) ? "No other character has the plugin on." : ("Copies this character's settings, strengths, zone switches and Soft contact switches to the " + who + " the plugin is on for. Characters it is off for are left as they are. Click twice.");
	}

	private static string EveryoneConfirm(int n)
	{
		EveryoneText(n);
		return _everyoneConfirm;
	}

	private static string EveryoneTip(int n)
	{
		EveryoneText(n);
		return _everyoneTip;
	}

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
		float max = BellyThighPhysicsController.GainTop;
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
				// A worker that hung stops the mesh for everyone (SbSkin's
				// emergency stop): the character itself is still on.
				bool stopped = chara != null && chara.CharacterEnabled && !SbMain.GloballyEnabled;
				IejKit.Text(new Rect(b.x + S(44f), b.y + S(9f), b.width - S(170f), S(20f)), stopped ? "Mesh physics stopped after an error" : "Physics is off for this character", 13f, bold: true, IejKit.Ink);
				IejKit.Text(new Rect(b.x + S(44f), b.y + S(29f), b.width - S(170f), S(18f)), stopped ? "Turn on starts it again (the log has the cause)." : "Only characters you switch on get it.", 11.5f, bold: false, IejKit.Sub);
			}
			if (IejKit.Button(new Rect(b.xMax - S(12f) - S(110f), b.y + S(12f), S(110f), S(34f)), "Turn on", IejGlyph.Power, IejKit.Look.Primary))
			{
				SetMaster(chara, jc, on: true);
				GUIUtility.ExitGUI();
			}
			y += S(70f);
		}
		else if (chara != null && chara.StudioSoftBodyHolds)
		{
			// Studio Soft Body has her: everything here stands paused, the
			// settings kept, until it lets her go (SbStudioSoftBody).
			Rect b = new Rect(S(12f), y, w - S(24f), S(58f));
			if (IejKit.Repaint)
			{
				MfTheme.Round(b, IejKit.A(IejKit.Amber, 0.1f), 9f);
				MfTheme.Ring(b, IejKit.A(IejKit.Amber, 0.4f), 9f);
				IejKit.Glyph(new Rect(b.x + S(10f), b.y, S(26f), b.height), IejGlyph.Pause, IejKit.Amber, 20f);
				IejKit.Text(new Rect(b.x + S(44f), b.y + S(9f), b.width - S(56f), S(20f)), "Paused - Studio Soft Body has this character", 13f, bold: true, IejKit.Ink);
				IejKit.Text(new Rect(b.x + S(44f), b.y + S(29f), b.width - S(56f), S(18f)), "Starts again by itself once Studio Soft Body lets her go.", 11.5f, bold: false, IejKit.Sub);
			}
			IejKit.Tip(b, "Studio Soft Body is switched on for this character. Both plugins on one body mesh would undo each other's work, so the physics here waits, the settings kept. Disable her in Studio Soft Body (F9) to have it back.");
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
		y = BackToDefaultRow(w, y, chara, jc, on);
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
				// Contact sits in the last section (Other) as one more tile.
				int tiles = zones.Length + ((i == BellyThighPhysicsPlugin.ZoneRows.Length - 1) ? 1 : 0);
				for (int k = 0; k < tiles; k++)
				{
					Rect tile = new Rect(S(12f) + (k % 2) * (half + S(8f)), yy + (k / 2) * (S(TileH) + S(8f)), half, S(TileH));
					if (Visible(tile.y, tile.height, view.height))
					{
						if (k < zones.Length)
						{
							ZoneTile(tile, zones[k], chara, jc);
						}
						else
						{
							ContactTile(tile);
						}
					}
				}
				yy += ((tiles + 1) / 2) * (S(TileH) + S(8f)) + S(8f);
			}
			_hList = yy - top + S(4f);
		}
		finally
		{
			EndScroll(view, ref _scrollList, _hList);
		}
	}

	/// <summary>Home: Back to default for the selected character, two
	/// clicks on the same character within four seconds.</summary>
	private static float BackToDefaultRow(float w, float y, SbChara chara, BellyThighPhysicsController jc, bool on)
	{
		int who = (jc != null) ? jc.GetInstanceID() : chara.GetInstanceID();
		bool armed = on && who == _defaultArmFor && Time.unscaledTime < _defaultArmUntil;
		Rect r = new Rect(S(12f), y, w - S(24f), S(30f));
		if (IejKit.Button(r, armed ? "Click again: this character back to default" : "Back to default", IejGlyph.Reset, armed ? IejKit.Look.Primary : IejKit.Look.Ghost, on, on ? DefaultTip : "Turn the physics on for this character first."))
		{
			if (armed)
			{
				_defaultArmUntil = 0f;
				SbUI.QuickBackToDefault(chara, jc);
				GUIUtility.ExitGUI();
			}
			else
			{
				_defaultArmUntil = Time.unscaledTime + 4f;
				_defaultArmFor = who;
			}
		}
		return y + S(38f);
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
		// At strength 0 the part is the game's again, on either engine.
		bool zero = on && jc != null && jc.GainOf(zone) <= 0.0001f;
		Rect sw = new Rect(r.xMax - S(12f) - S(38f), Mathf.Round(r.center.y - S(11f)), S(38f), S(22f));
		IejKit.Card(r, IejKit.Hover(r));
		if (IejKit.Repaint)
		{
			IejKit.Glyph(new Rect(r.x + S(8f), r.y, S(32f), r.height), glyph, (on && !zero) ? IejKit.Pink : IejKit.Mute, 22f, 0.5f);
			IejKit.Text(new Rect(r.x + S(46f), r.y + S(7f), sw.x - r.x - S(50f), S(18f)), title, 12.5f, bold: true, IejKit.Ink);
			IejKit.Text(new Rect(r.x + S(46f), r.y + S(25f), sw.x - r.x - S(50f), S(16f)), zero ? "strength 0 %: the game's physics" : (on ? "this plugin's physics" : "the game's physics"), 10.5f, bold: false, (on && !zero) ? IejKit.Pink : IejKit.Mute);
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
		string badgeTip = off ? ("Switch " + title + " on") : ((state == MfTheme.StateIndicator.On) ? ("Switch " + title + " off (settings are kept)") : ((chara != null && chara.StudioSoftBodyHolds) ? (title + " is on, but Studio Soft Body has this character: paused until it lets her go") : (title + " is on, but this character's physics (or its engine) is off")));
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
		if (jc != null)
		{
			int gz = GainZone(chara, jc, zone);
			float value = jc.ZoneGain[gz];
			Rect val = new Rect(r.xMax - S(46f), r.y + S(30f), S(38f), S(20f));
			Rect slider = new Rect(nx - S(6f), r.y + S(30f), val.x - nx + S(4f), S(20f));
			float max = BellyThighPhysicsController.GainTop;
			float v = IejKit.Slider(slider, value, 0f, max, 1f, off ? IejKit.Mute : IejKit.Pink, thin: true);
			v = Mathf.Round(v * 20f) / 20f;
			if (Mathf.Abs(v - value) > 0.0001f)
			{
				SetZoneGain(jc, zone, gz, v);
			}
			// Strength x this bar ends at 200 % (GainOf): past that the bar adds nothing.
			bool capped = jc.GainOf(gz) < jc.MasterGain * value - 0.001f;
			if (IejKit.Repaint)
			{
				bool mod = Mathf.Abs(value - 1f) > 0.001f;
				IejKit.Text(val, Mathf.RoundToInt(value * 100f) + "%", 11f, mod && !capped, (mod && !capped) ? IejKit.Ink : IejKit.Mute, TextAnchor.MiddleRight);
			}
			IejKit.Tip(slider, capped ? ("Strength of " + title + ": Strength x this bar stops at 200 %, the rest of the bar adds nothing now (double-click: 100%)") : ("Strength of " + title + " (double-click: 100%)"));
		}
		IejKit.Tip(open, "Settings of " + title);
		// The engine mark lies on the title row: its tip comes after the
		// row's, so it is the one shown over the mark.
		if (zone != ZonePupil)
		{
			bool mesh2 = SbUI.QuickIsMesh(chara, jc, zone);
			IejKit.Tip(new Rect(r.xMax - S(26f), r.y + S(8f), S(18f), S(18f)), mesh2 ? "Mesh: the flesh is simulated" : "Bones: the bones swing");
		}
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
				line = (zone == ZonePupil) ? "Off - the pupils keep their size (they still move with the Eyes zone)" : "Off - does not move";
				c = IejKit.Mute;
			}
			else if (state == MfTheme.StateIndicator.Paused)
			{
				line = (chara != null && chara.StudioSoftBodyHolds) ? "Paused - Studio Soft Body has this character" : "Paused - this character's physics is off";
				c = IejKit.Amber;
			}
			else if (zone == ZonePupil)
			{
				line = "On - the pupils flatten and widen as the eyes move";
				c = IejKit.Pink;
			}
			else
			{
				line = (!mesh) ? "On - bones: the deform bones swing" : ((zone == ZoneBreast || zone == ZoneButt) ? "On - the whole part swings and its flesh moves" : ((zone == (int)JiggleGroup.Pelvis) ? "On - one flesh ring with the belly: this page sets the belly's" : ((zone == (int)JiggleGroup.Belly) ? "On - its flesh moves, held at the ribs and the pelvis" : "On - its flesh moves, held at the joints")));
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
		if ((zone == ZoneBreast || zone == ZoneButt) && !off && SbBreastPhysicsController.HasOwn(chara, zone == ZoneBreast))
		{
			// BreastPhysicsController has its own values in this part's
			// DynamicBone; they work while the part is off here.
			Rect note = new Rect(S(16f), y - S(4f), w - S(32f), S(16f));
			if (IejKit.Repaint)
			{
				IejKit.Text(note, "BreastPhysicsController's settings wait while this is on", 10.5f, bold: false, IejKit.Amber);
			}
			IejKit.Tip(note, "BreastPhysicsController is enabled for this character. It tunes the game's own " + ((zone == ZoneBreast) ? "breast" : "butt") + " physics, which stands still while this plugin moves the part, so its settings do nothing now and the rest shape here keeps the game's values. Switch " + title + " off here to have the game's physics with BreastPhysicsController's settings back.");
			y += S(18f);
		}
		if (jc != null)
		{
			int gz = GainZone(chara, jc, zone);
			float gain = jc.ZoneGain[gz];
			if (StrengthRow(w, y, "Strength", ref gain, (gz != zone) ? ("How much the belly ring moves (the Belly's strength: on the mesh the pelvis is one flesh ring with the belly). 100% = as set.") : ("How much " + title + " moves. 100% = as set.")))
			{
				SetZoneGain(jc, zone, gz, gain);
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
		bool atStandard = AtStandard(chara, jc, zone, styled, standard);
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
			_zoneDimWhy = ZoneDimWhy(chara, jc, zone);
			_knobDimWhy = _zoneDimWhy;
			for (int i = 0; i < knobs.Count; i++)
			{
				if (Visible(yy, S(KnobH), view.height))
				{
					KnobRow(w, yy, knobs[i]);
				}
				yy += S(KnobH);
			}
			_knobDimWhy = null;
			yy += S(6f);
			Rect reset = new Rect(S(12f), yy, w - S(24f), S(36f));
			// A styled part goes back to its style's own values.
			string home = (styled && style != SbStyle.Game) ? SbStyle.Names[SbStyle.Clamp(style)] : "Standard";
			string resetOn = styled ? ("Sliders to " + home + " defaults") : ("Back to " + home);
			string resetOff = styled ? ("Sliders at " + home + " defaults") : (home + " - nothing changed");
			if (Visible(yy, reset.height, view.height) && IejKit.Button(reset, atStandard ? resetOff : resetOn, IejGlyph.Reset, IejKit.Look.Ghost, !atStandard, "Every slider above to " + home + "'s own values (Touch has its own button). Strength stays."))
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
			if (zone == ZoneBreast && kind == 2)
			{
				yy = TouchSection(w, yy, view.height, SbUI.QuickKnobSettings(chara, jc, zone, kind), lattice: false);
			}
			else if (kind == 1 && LatticeTouchZone(zone))
			{
				yy = TouchSection(w, yy, view.height, SbUI.QuickKnobSettings(chara, jc, zone, kind), lattice: true, shared: (zone == (int)JiggleGroup.Pelvis) ? "the belly's" : null);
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
		_knobDimWhy = null;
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

	// ------------------------------------------------------------------
	// Breast page: how the mesh breast takes a touch (this character;
	// SbVolume and SbContactSoft read these from its settings every frame)
	// ------------------------------------------------------------------

	private static readonly List<Knob> _touchKnobs = new List<Knob>();

	private static SbGroupSettings _touchFor;

	private static bool _touchLattice;

	/// <summary>A mesh lattice zone with Soft contact, and so a Touch: the
	/// butt, the thighs, the belly (and its pelvis page).</summary>
	private static bool LatticeTouchZone(int zone)
	{
		return zone == ZoneButt || zone == (int)JiggleGroup.Thigh || zone == (int)JiggleGroup.Belly || zone == (int)JiggleGroup.Pelvis;
	}

	private static float TouchSection(float w, float y, float viewH, SbGroupSettings g, bool lattice, string shared = null)
	{
		if (g == null)
		{
			return y;
		}
		if (_touchFor != g || _touchLattice != lattice)
		{
			_touchFor = g;
			_touchLattice = lattice;
			BuildTouchKnobs(g, lattice);
		}
		if (Visible(y, S(24f), viewH))
		{
			string whose = (shared != null) ? ("this character, " + shared) : "this character";
			IejKit.Caption(new Rect(S(16f), y + S(4f), w - S(32f), S(16f)), "Touch", (SbMain.MeshContact && g.ContactOn) ? whose : (whose + " - Soft contact is off"));
		}
		y += S(28f);
		bool standard = true;
		_knobDimWhy = _zoneDimWhy ?? ((!SbMain.MeshContact) ? "Contact is off" : ((!g.ContactOn) ? "Soft contact is off" : null));
		for (int i = 0; i < _touchKnobs.Count; i++)
		{
			if (Visible(y, S(KnobH), viewH))
			{
				KnobRow(w, y, _touchKnobs[i]);
			}
			y += S(KnobH);
			if (Mathf.Abs(_touchKnobs[i].Get() - _touchKnobs[i].Ref) > 1e-4f)
			{
				standard = false;
			}
		}
		_knobDimWhy = null;
		y += S(6f);
		Rect reset = new Rect(S(12f), y, w - S(24f), S(36f));
		if (Visible(y, reset.height, viewH) && IejKit.Button(reset, standard ? "Standard touch - nothing changed" : "Back to the standard touch", IejGlyph.Reset, IejKit.Look.Ghost, !standard, "Every Touch slider back to standard."))
		{
			for (int i = 0; i < _touchKnobs.Count; i++)
			{
				_touchKnobs[i].Set(_touchKnobs[i].Ref);
			}
			_atStandardAt = -1f;
			GUIUtility.ExitGUI();
		}
		return y + S(48f);
	}

	private static void BuildTouchKnobs(SbGroupSettings g, bool lattice)
	{
		_touchKnobs.Clear();
		if (lattice)
		{
			BuildLatticeTouchKnobs(g);
			return;
		}
		_touchKnobs.Add(new Knob
		{
			Glyph = IejGlyph.Side,
			Label = "Moves away",
			Low = "dents",
			High = "moves away",
			Min = 0f,
			Max = 100f,
			Ref = SbGroupSettings.StandardContactYield,
			Get = () => g.ContactYield,
			Set = v => g.ContactYield = Mathf.Clamp(v, 0f, 100f),
			Show = () => Mathf.RoundToInt(g.ContactYield).ToString(),
			Help = "How much a press pushes the whole breast aside rather than denting it. At the standard 68 a palm, an arm or an object mostly moves the breast out from under it and a fingertip mostly dents it. Higher = the breast moves away more; lower = it stays and takes a deeper dent. Contact > Follows a hand and Moves as a whole act on top. This character. Needs Contact and the breasts' Soft contact."
		});
		AddTouch(g, "Deep", IejGlyph.FrontBack, "Dent up to", "shallow", "deep", 0.3f, 1f, v => Mathf.RoundToInt(v * 100f) + " %", "How deep the skin can dent, as a share of the breast's thickness under the touch. A deeper press rounds off there.");
		AddTouch(g, "SqueezeOut", IejGlyph.UpDown, "Bulge", "none", "x3", 0f, 3f, v => "x" + v.ToString("0.00"), "How much of the flesh a touch pushes in comes back as fullness around it - it has to go somewhere. x1 = all of it.");
		AddTouch(g, "Grip", IejGlyph.Contact, "Grip", "slides", "holds", 0f, 2f, v => "x" + v.ToString("0.00"), "How much a hand pressed in drags the skin along as it moves. 0 = the hand slides over the skin; x1 = the skin under a firm hand goes with it; above x1 the edge of the touch holds as well.");
		AddTouch(g, "GripReleaseMs", IejGlyph.Pulse, "Grip lets go", "at once", "slowly", 0f, 500f, v => Mathf.RoundToInt(v) + " ms", "How long the dragged skin takes to slip back once the hand lets go or moves off. Lower = it stays right behind the hand; higher = it trails.");
		AddTouch(g, "RiseFinger", IejGlyph.Squash, "Between fingers", "none", "strong", 0f, 3f, v => "x" + v.ToString("0.00"), "How much the flesh wells up between and around the fingers of a hand pressed in.");
	}

	/// <summary>The Touch of a lattice zone (butt, thighs, belly; this
	/// character): its share of the bend, its bulge and its grip
	/// (SbLowerTissueVolume.TouchFromSettings).</summary>
	private static void BuildLatticeTouchKnobs(SbGroupSettings g)
	{
		_touchKnobs.Add(new Knob
		{
			Glyph = IejGlyph.Side,
			Label = "Moves away",
			Low = "dents",
			High = "moves away",
			Min = 0f,
			Max = 100f,
			Ref = SbGroupSettings.StandardContactYield,
			Get = () => g.ContactYield,
			Set = v => g.ContactYield = Mathf.Clamp(v, 0f, 100f),
			Show = () => Mathf.RoundToInt(g.ContactYield).ToString(),
			Help = "How much a press moves this flesh aside as a whole rather than only denting it, as a breast moves away. 68 = standard, 100 = twice as much, 0 = the dent only. Contact > Moves as a whole acts on top. This character. Needs Contact and this part's Soft contact."
		});
		AddTouch(g, "SqueezeOut", IejGlyph.UpDown, "Bulge", "none", "x3", 0f, 3f, v => "x" + v.ToString("0.00"), "How much of the flesh a touch pushes in comes up around it - it has to go somewhere. x1 = standard; Contact > Bulge acts on top.", "this part's");
		AddTouch(g, "Grip", IejGlyph.Contact, "Grip", "slides", "holds", 0f, 2f, v => "x" + v.ToString("0.00"), "How much a hand pressed in drags the skin along as it moves, as on the breasts: the skin under the hand goes with it, up to 4 cm, the skin around it less. 0 = the hand slides over the skin; x1 = the skin under a firm hand goes with it; above x1 the edge of the touch holds as well.", "this part's");
		AddTouch(g, "GripReleaseMs", IejGlyph.Pulse, "Grip lets go", "at once", "slowly", 0f, 500f, v => Mathf.RoundToInt(v) + " ms", "How long the dragged skin takes to slip back once the hand lets go or moves off. Lower = it stays right behind the hand; higher = it trails.", "this part's");
	}

	/// <summary>A Touch slider on one of a zone's contact values
	/// (SbContactParams; saved with the character when not at standard).</summary>
	private static void AddTouch(SbGroupSettings g, string key, IejGlyph glyph, string label, string low, string high, float min, float max, Func<float, string> show, string help, string whose = "the breasts'")
	{
		SbContactParams.Field f = SbContactParams.Find(key);
		if (f == null)
		{
			return;
		}
		_touchKnobs.Add(new Knob
		{
			Glyph = glyph,
			Label = label,
			Low = low,
			High = high,
			Min = min,
			Max = max,
			Ref = f.Standard,
			Get = () => f.Get(g.ContactPar),
			Set = v => f.Set(g.ContactPar, Mathf.Clamp(v, min, max)),
			Show = () => show(f.Get(g.ContactPar)),
			Help = help + " This character. Needs Contact and " + whose + " Soft contact."
		});
	}

	private static void BuildFitKnobs()
	{
		_fitEntries = new ConfigEntry<float>[6] { SbMain.CfgClothOffsetMm, SbMain.CfgClothGapKept, SbMain.CfgClothRoomMm, SbMain.CfgClothRoomShare, SbMain.CfgClothHeldCm, SbMain.CfgClothInsideCm };
		_fitKnobs.Add(FitKnob(IejGlyph.Clothes, "Offset", "skin-tight", "further off", SbMain.CfgClothOffsetMm, 0f, 6f, 0.1f, v => v.ToString("0.0") + " mm", "Extra gap garments keep above the flesh while it moves under them: the first fix when skin shows through tights, shorts or a jacket under strong shaking. It fades in with the motion, so a still body keeps the game's exact fit."));
		_fitKnobs.Add(FitKnob(IejGlyph.Squash, "Gap kept", "may close", "keeps all", SbMain.CfgClothGapKept, 0.5f, 1f, 0.01f, v => Mathf.RoundToInt(v * 100f) + "%", "How much of its own gap above the skin a garment keeps while the flesh moves. 100% = the gap it has in the pose stays as it is; lower lets the flesh come closer before the garment gives way."));
		_fitKnobs.Add(FitKnob(IejGlyph.Gauge, "Room on a swing", "none", "wide", SbMain.CfgClothRoomMm, 0f, 10f, 0.1f, v => v.ToString("0.0") + " mm", "The most extra room a garment gets while the skin under it swings out ahead of it (the skin held under tights and shorts keeps the same room). A garment that sits on its skin moves with it and takes none. Higher = no patches of skin through a looser garment at the top of a swing."));
		_fitKnobs.Add(FitKnob(IejGlyph.Side, "Room per swing", "small", "large", SbMain.CfgClothRoomShare, 0f, 0.5f, 0.01f, v => Mathf.RoundToInt(v * 100f) + "%", "Share of what the skin swings out ahead of the garment added as that room, up to Room on a swing."));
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
	// Settings: Clothes reach (a slider in the Extras card); the Contact
	// page's sliders (ContactSection)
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

	/// <summary>The Contact page's first group: every part.</summary>
	private static readonly List<Knob> _contactKnobs = new List<Knob>();

	/// <summary>The Contact page's breast group.</summary>
	private static readonly List<Knob> _breastKnobs = new List<Knob>();

	/// <summary>The Contact page's butt, thighs and belly group.</summary>
	private static readonly List<Knob> _lowerKnobs = new List<Knob>();

	/// <summary>The Contact page's group for every soft part: how the
	/// flesh moves along and how a dent comes back.</summary>
	private static readonly List<Knob> _backKnobs = new List<Knob>();

	/// <summary>Fine tuning (folded): every part.</summary>
	private static readonly List<Knob> _fineAllKnobs = new List<Knob>();

	/// <summary>Fine tuning: the breasts.</summary>
	private static readonly List<Knob> _fineBreastKnobs = new List<Knob>();

	/// <summary>Fine tuning: the butt, thighs and belly.</summary>
	private static readonly List<Knob> _fineLowerKnobs = new List<Knob>();

	/// <summary>Fine tuning: the bone zones.</summary>
	private static readonly List<Knob> _fineBoneKnobs = new List<Knob>();

	/// <summary>Fine tuning is open (this session only).</summary>
	private static bool _contactFine;

	/// <summary>The fold's caption and what it was made for (open x 1 +
	/// changed sliders x 2): it is made again only when that changes.</summary>
	private static string _fineCaption;

	private static int _fineCaptionKey = -1;

	private static ConfigEntry<float>[] _contactEntries;

	private const string ContactWhy = "One value for the whole scene: every character uses these sliders. A slider for the breasts or the butt, thighs and belly acts only on a part whose Soft contact is on above; Bone guard and its two limits guard the butt, thighs and belly with Soft contact. Rest the mouse on a slider for what it does.";

	private static readonly GUIContent _contactWhy = new GUIContent(ContactWhy);

	/// <summary>How bodies press the flesh, for every character: the
	/// sliders most scenes need, and the rest folded under Fine tuning
	/// (SbMain.ApplyContactTune).</summary>
	private static float ContactSection(float w, float y, float viewH, bool contact)
	{
		if (SbMain.CfgContactThickMm == null || SbMain.CfgBend == null || SbMain.CfgDentWidth == null || SbMain.CfgFlattens == null || SbMain.CfgLowerSwingZeta == null || SbMain.CfgBoneCarry == null)
		{
			return y;
		}
		if (_contactKnobs.Count == 0)
		{
			BuildContactKnobs();
		}
		IejKit.Caption(new Rect(S(16f), y, w - S(32f), S(16f)), "How bodies press", contact ? "all characters" : "Contact is off");
		y += S(22f);
		float tw = w - S(32f);
		float th = Mathf.Ceil(MfTheme.Lbl(11.5f, strong: false, IejKit.Sub, TextAnchor.UpperLeft, wrap: true).CalcHeight(_contactWhy, tw));
		if (Visible(y, th, viewH))
		{
			IejKit.Text(new Rect(S(16f), y, tw, th), ContactWhy, 11.5f, bold: false, IejKit.Sub, TextAnchor.UpperLeft, wrap: true);
		}
		y += th + S(12f);
		string off = contact ? null : "Contact is off";
		y = KnobGroup(w, y, viewH, "All parts", off, _contactKnobs);
		y = KnobGroup(w, y, viewH, "Breasts", off, _breastKnobs);
		y = KnobGroup(w, y, viewH, "Butt, thighs, belly", off, _lowerKnobs);
		y = KnobGroup(w, y, viewH, "Breasts, butt, thighs, belly", off, _backKnobs);
		int changed = Changed(_fineAllKnobs) + Changed(_fineBreastKnobs) + Changed(_fineLowerKnobs) + Changed(_fineBoneKnobs);
		int key = changed * 2 + (_contactFine ? 1 : 0);
		if (key != _fineCaptionKey)
		{
			_fineCaptionKey = key;
			int count = _fineAllKnobs.Count + _fineBreastKnobs.Count + _fineLowerKnobs.Count + _fineBoneKnobs.Count;
			_fineCaption = (_contactFine ? "Fine tuning - hide" : ("Fine tuning - " + count + " more sliders")) + ((changed > 0) ? (", " + changed + " changed") : "");
		}
		Rect fold = new Rect(S(12f), y, w - S(24f), S(32f));
		if (Visible(y, fold.height, viewH) && IejKit.Button(fold, _fineCaption, IejGlyph.Chevron, IejKit.Look.Ghost, enabled: true, "Rarer sliders: where a touch starts, how the whole breast moves under a hard or fast press, the bend of the butt, thighs and belly, the bone zones. The standard values suit most scenes."))
		{
			_contactFine = !_contactFine;
			GUIUtility.ExitGUI();
		}
		y += S(42f);
		if (_contactFine)
		{
			y = KnobGroup(w, y, viewH, "Fine tuning - all parts", off, _fineAllKnobs);
			y = KnobGroup(w, y, viewH, "Fine tuning - breasts", off, _fineBreastKnobs);
			y = KnobGroup(w, y, viewH, "Fine tuning - butt, thighs, belly", off, _fineLowerKnobs);
			y = KnobGroup(w, y, viewH, "Fine tuning - bone zones", off, _fineBoneKnobs);
		}
		bool standard = EntriesStandard(_contactEntries);
		Rect reset = new Rect(S(12f), y, w - S(24f), S(36f));
		if (Visible(y, reset.height, viewH) && IejKit.Button(reset, standard ? "Standard contact - nothing changed" : "Back to the standard contact", IejGlyph.Reset, IejKit.Look.Ghost, !standard, "Every slider of this page, Fine tuning too, back to standard."))
		{
			for (int i = 0; i < _contactEntries.Length; i++)
			{
				_contactEntries[i].Value = (float)_contactEntries[i].DefaultValue;
			}
			GUIUtility.ExitGUI();
		}
		return y + S(52f);
	}

	/// <summary>How many of the knobs are off their standard.</summary>
	private static int Changed(List<Knob> knobs)
	{
		int n = 0;
		for (int i = 0; i < knobs.Count; i++)
		{
			if (Mathf.Abs(knobs[i].Get() - knobs[i].Ref) > 1e-4f)
			{
				n++;
			}
		}
		return n;
	}

	/// <summary>A caption and its knobs; the y below them.</summary>
	private static float KnobGroup(float w, float y, float viewH, string title, string note, List<Knob> knobs)
	{
		if (Visible(y, S(16f), viewH))
		{
			IejKit.Caption(new Rect(S(16f), y, w - S(32f), S(16f)), title, note);
		}
		y += S(22f);
		// The note is why the group acts on nothing now (null: it acts).
		_knobDimWhy = note;
		for (int i = 0; i < knobs.Count; i++)
		{
			if (Visible(y, S(KnobH), viewH))
			{
				KnobRow(w, y, knobs[i]);
			}
			y += S(KnobH);
		}
		_knobDimWhy = null;
		return y + S(6f);
	}

	private static void BuildContactKnobs()
	{
		_contactEntries = new ConfigEntry<float>[32] { SbMain.CfgContactDeepCm, SbMain.CfgContactGiveWay, SbMain.CfgContactThickMm, SbMain.CfgBend, SbMain.CfgDentsFirstMm, SbMain.CfgFlattens, SbMain.CfgDentWidth, SbMain.CfgSwingCalm, SbMain.CfgBoneGuard, SbMain.CfgLowerSwingHz, SbMain.CfgLowerSwingZeta, SbMain.CfgBendSpringHz, SbMain.CfgBendBounce, SbMain.CfgContactStartMm, SbMain.CfgSideSlipMm, SbMain.CfgDeepFollow, SbMain.CfgMoveMax, SbMain.CfgRootGive, SbMain.CfgKeepsUpMm, SbMain.CfgThrownMm, SbMain.CfgBendReachCm, SbMain.CfgBendBulge, SbMain.CfgLowerReachCm, SbMain.CfgLowerBendRate, SbMain.CfgLowerHoldS, SbMain.CfgLowerBackCm, SbMain.CfgLowerGuardIn, SbMain.CfgLowerGuardSide, SbMain.CfgLowerPass, SbMain.CfgBoneLetGoS, SbMain.CfgBoneKeepsUp, SbMain.CfgBoneCarry };
		// All parts.
		_contactKnobs.Add(FitKnob(IejGlyph.FrontBack, "Passes through at", "sooner", "deeper", SbMain.CfgContactDeepCm, 2f, 25f, 0.5f, v => v.ToString("0.#") + " cm", "How deep a body may sink into the flesh before it passes through instead of pushing. Higher = the flesh keeps pushing a deep hand out; lower = bodies that overlap a lot leave it alone. Breasts change up to about 17 cm. All parts."));
		_contactKnobs.Add(FitKnob(IejGlyph.Speed, "Follows a hand", "slowly", "at once", SbMain.CfgContactGiveWay, 0.25f, 4f, 0.05f, v => "x" + v.ToString("0.00"), "How fast the flesh gets out of a touching body's way and keeps up with it. Higher = less clipping with quick hands; very high can twitch. All parts."));
		// The breasts.
		_breastKnobs.Add(FitKnob(IejGlyph.Soft, "Dents before it moves", "moves soon", "dents deep", SbMain.CfgDentsFirstMm, 2f, 20f, 0.5f, v => v.ToString("0.#") + " mm", "How deep a press dents the breast before the whole breast moves away. Higher = squishier, moves less; lower = slides away sooner and stays round. Breasts."));
		_breastKnobs.Add(FitKnob(IejGlyph.Squash, "Flattens", "moves whole", "squeezed", SbMain.CfgFlattens, 0f, 1f, 0.05f, v => (v * 100f).ToString("0") + " %", "How much a press squeezes the breast instead of carrying it whole: the pressed side gives way, the far side stays. 0 = it moves as one piece. Breasts."));
		_breastKnobs.Add(FitKnob(IejGlyph.Squash, "Dent width", "narrow", "wide", SbMain.CfgDentWidth, 0.5f, 2.5f, 0.05f, v => "x" + v.ToString("0.00"), "How wide the dent under a touch is. Wider = one smooth hollow, fewer creases; narrower = a small sharp fingertip dent. Breasts."));
		_breastKnobs.Add(FitKnob(IejGlyph.Wobble, "Calm after a touch", "long", "calm", SbMain.CfgSwingCalm, 0.05f, 1f, 0.01f, v => v.ToString("0.00"), "How calm the whole breast is once a body lets it go. Low = its own wobble, several swings; 1 = straight back (a Bounce above 0.4 lets it swing a little past). Bounce 0 sends it straight back whatever this says. Breasts."));
		// The butt, thighs and belly.
		_lowerKnobs.Add(FitKnob(IejGlyph.Bone, "Bone guard", "off", "full", SbMain.CfgBoneGuard, 0f, 1f, 0.05f, v => (v * 100f).ToString("0") + " %", "Keeps the shape over the bone under a hard press: the flesh is not pushed in or dragged aside past a share of its depth, so a leg never looks broken. 0 = no guard. Butt, thighs and belly with Soft contact (only what a touch adds; the swing is never held)."));
		_lowerKnobs.Add(FitKnob(IejGlyph.Pulse, "Swings back at", "slow", "lively", SbMain.CfgLowerSwingHz, 0.5f, 8f, 0.1f, v => ((v > 0f) ? v : SbMain.LowerSwingStdHz).ToString("0.0") + " Hz", "How fast the butt, thighs and belly swing back as a whole once a body lets go; their dent comes back at this pace x Spring back. Higher = a quicker, livelier return."));
		_lowerKnobs.Add(FitKnob(IejGlyph.Wobble, "Calm after a touch", "jelly", "straight", SbMain.CfgLowerSwingZeta, 0.05f, 1f, 0.01f, v => ((v > 0f) ? v : SbMain.LowerSwingStdZeta).ToString("0.00"), "How the butt, thighs and belly settle once a body lets go. Low = jelly, several swings past the rest; 0.45 = once past it; 1 = straight back."));
		// Every soft part.
		_backKnobs.Add(FitKnob(IejGlyph.OnePiece, "Moves as a whole", "dent only", "x2", SbMain.CfgBend, 0f, 2f, 0.05f, v => "x" + v.ToString("0.00"), "How much the flesh around a touch moves along, not only the dent under it - a breast pushed aside by an arm. 0 = the dent only. Breasts, butt, thighs, belly."));
		_backKnobs.Add(FitKnob(IejGlyph.Pulse, "Spring back", "slowly", "at once", SbMain.CfgBendSpringHz, 1f, 15f, 0.5f, v => "x" + (v / 6f).ToString("0.00"), "How fast a dent comes back once the body leaves. Lower = it stays dented longer; higher = it springs back sooner. Breasts, butt, thighs, belly."));
		_backKnobs.Add(FitKnob(IejGlyph.Wobble, "Bounce", "stiff", "wobbly", SbMain.CfgBendBounce, 0f, 1f, 0.05f, v => v.ToString("0.00"), "How a dent comes back: 0 = straight back, 0.4 = standard, 1 = a long jelly wobble. On the breasts it also sets how much the whole breast swings. Breasts, butt, thighs, belly."));
		// Fine tuning: all parts.
		_fineAllKnobs.Add(FitKnob(IejGlyph.Side, "Starts at", "inside the body", "before it", SbMain.CfgContactStartMm, -15f, 30f, 0.5f, v => ((v > 0f) ? "+" : "") + v.ToString("0.#") + " mm", "Where the flesh starts to give way, from the body's surface. Above 0 = before the body arrives (catches a fast hand); below 0 = only once it has sunk in. All parts."));
		// Fine tuning: the breasts.
		_fineBreastKnobs.Add(FitKnob(IejGlyph.Side, "Side slip", "none", "far", SbMain.CfgSideSlipMm, 0f, 20f, 0.5f, v => v.ToString("0.#") + " mm", "How far the skin may slide sideways along a pressing body. 0 = a side press passes into the skin; higher = it wraps further round, with more creases. Breasts."));
		_fineBreastKnobs.Add(FitKnob(IejGlyph.UpDown, "Deep follow", "off", "full", SbMain.CfgDeepFollow, 0f, 1f, 0.05f, v => (v * 100f).ToString("0") + " %", "How much the wide part of the dent follows a body pressed in deeper than it is thick, such as an arm. Higher = a hard press wraps smoother. Breasts."));
		_fineBreastKnobs.Add(FitKnob(IejGlyph.Strength, "Moves up to", "little", "far", SbMain.CfgMoveMax, 0.2f, 0.9f, 0.05f, v => (v * 100f).ToString("0") + " %", "How far the whole breast may move out of a press, as a share of its depth; past it the body sinks into the skin. Breasts."));
		_fineBreastKnobs.Add(FitKnob(IejGlyph.Bone, "Root gives", "firm", "soft", SbMain.CfgRootGive, 0.2f, 0.8f, 0.05f, v => (v * 100f).ToString("0") + " %", "How much the flesh at the chest and the breast's edge moves with the breast. Higher = the root follows a press; too high bunches the skin there. Breasts."));
		_fineBreastKnobs.Add(FitKnob(IejGlyph.Speed, "Keeps up within", "tight", "loose", SbMain.CfgKeepsUpMm, 2f, 30f, 0.5f, v => v.ToString("0.#") + " mm", "How far a fast press may run ahead of the whole breast before it takes the breast along at once. Lower = a fast hand sinks in less. Breasts."));
		_fineBreastKnobs.Add(FitKnob(IejGlyph.Strength, "Thrown up to", "stops", "far", SbMain.CfgThrownMm, 0f, 60f, 1f, v => v.ToString("0") + " mm", "How far a slap or a fast push may throw the whole breast past the hand before it comes back. 0 = it stops with the hand. Breasts."));
		// Fine tuning: the butt, thighs and belly.
		_fineLowerKnobs.Add(FitKnob(IejGlyph.Strength, "Bend reach", "narrow", "wide", SbMain.CfgBendReachCm, 3f, 20f, 0.5f, v => v.ToString("0.#") + " cm", "How far around a touch the flesh moves with it. Butt, thighs, belly."));
		_fineLowerKnobs.Add(FitKnob(IejGlyph.UpDown, "Bulge", "none", "full", SbMain.CfgBendBulge, 0f, 1f, 0.05f, v => (v * 100f).ToString("0") + " %", "How much of the pressed-in flesh comes up around the touch (x each character's Touch > Bulge). Butt, thighs, belly."));
		_fineLowerKnobs.Add(FitKnob(IejGlyph.Contact, "Finds a fast hand", "near", "deep", SbMain.CfgLowerReachCm, 1.5f, 4.5f, 0.1f, v => v.ToString("0.0") + " cm", "How deep inside a body the flesh still finds it after a fast move. Higher = a fast hand is caught; too high can catch the far side of a limb. Butt, thighs, belly."));
		_fineLowerKnobs.Add(FitKnob(IejGlyph.Speed, "Bend follows at", "softly", "sharply", SbMain.CfgLowerBendRate, 10f, 80f, 1f, v => v.ToString("0") + " /s", "How fast the flesh as a whole follows a pressing body (x Follows a hand). Higher = less of a fast press sinks in; lower = it trails the hand. Butt, thighs, belly."));
		_fineLowerKnobs.Add(FitKnob(IejGlyph.Gauge, "Holds after a touch", "briefly", "long", SbMain.CfgLowerHoldS, 0.03f, 0.3f, 0.01f, v => v.ToString("0.00") + " s", "How long the flesh keeps its bend when a touch is lost for a moment. Longer = steadier under a flickering hand; shorter = lets go sooner after a swipe. Butt, thighs, belly."));
		_fineLowerKnobs.Add(FitKnob(IejGlyph.Pulse, "Deep dent comes back", "snaps", "evenly", SbMain.CfgLowerBackCm, 0.5f, 10f, 0.1f, v => v.ToString("0.0") + " cm", "Past this depth a dent comes back faster than its own pace. Lower = a deep dent snaps back; higher = it comes back evenly. Butt, thighs, belly."));
		_fineLowerKnobs.Add(FitKnob(IejGlyph.Bone, "Pressed in up to", "deep", "shallow", SbMain.CfgLowerGuardIn, 0.2f, 0.7f, 0.01f, v => ((1f - v) * 100f).ToString("0") + " %", "How far toward the bone a touch may press, as a share of the flesh over it (at full Bone guard). Butt, thighs and belly with Soft contact."));
		_fineLowerKnobs.Add(FitKnob(IejGlyph.Side, "Dragged aside up to", "little", "far", SbMain.CfgLowerGuardSide, 0.3f, 1.2f, 0.01f, v => (v * 100f).ToString("0") + " %", "How far a touch may drag the flesh sideways, as a share of its depth over the bone (at full Bone guard). Lower = less sliding and tearing under a side press. Butt, thighs and belly with Soft contact."));
		_fineLowerKnobs.Add(FitKnob(IejGlyph.FrontBack, "Pass-through scale", "sooner", "deeper", SbMain.CfgLowerPass, 0.5f, 2f, 0.05f, v => "x" + v.ToString("0.00"), "Passes through at for the butt, thighs and belly, x the all-parts value. Higher = they hold a hard press outside longer."));
		// Fine tuning: the bone zones.
		_fineBoneKnobs.Add(FitKnob(IejGlyph.Contact, "Thickness", "as the game", "thicker", SbMain.CfgContactThickMm, 0f, 30f, 0.5f, v => v.ToString("0.#") + " mm", "Makes touching bodies a little thicker, so the flesh gives way before a body sinks in - the game's colliders are thinner than the body you see. Bone zones (the soft parts feel the real surfaces)."));
		_fineBoneKnobs.Add(FitKnob(IejGlyph.Pulse, "Lets go over", "at once", "slowly", SbMain.CfgBoneLetGoS, 0f, 0.3f, 0.01f, v => (v <= 0f) ? "at once" : (v.ToString("0.00") + " s"), "How long a bone zone takes to let go of a body that stops pressing. 0 = at once; higher = the flesh eases back instead of jumping. Bone zones."));
		_fineBoneKnobs.Add(FitKnob(IejGlyph.Speed, "Gives way per step", "softly", "at once", SbMain.CfgBoneKeepsUp, 0.1f, 1.5f, 0.05f, v => "x" + v.ToString("0.00"), "The most of its room a bone zone's flesh gives way by in a 60th of a second. Higher = keeps up with a fast press; lower = a softer start. Bone zones."));
		_fineBoneKnobs.Add(FitKnob(IejGlyph.Wobble, "Carries speed", "none", "all", SbMain.CfgBoneCarry, 0f, 1f, 0.05f, v => (v * 100f).ToString("0") + " %", "How much of a pressing body's speed a bone zone's flesh takes. Lower = a slap flings it less far; 0 = it keeps the bone's own speed. Bone zones."));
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
				else if (v == (float)e.DefaultValue && e.Value != v)
				{
					// Back to the standard (a double-click) is the standard
					// exactly, from a value off the slider's steps too.
					e.Value = v;
				}
			},
			Show = () => show(e.Value),
			Help = help
		};
	}

	/// <summary>The zone page's standard mark. Comparing captures the zone's
	/// whole settings, so it is worked out four times a second, at once for
	/// another zone or style, and at once after a slider or a click of this
	/// window - not on every GUI event.</summary>
	private static bool AtStandard(SbChara chara, BellyThighPhysicsController jc, int zone, bool styled, int standard)
	{
		int key = (((chara != null) ? chara.GetInstanceID() : 0) * 397) ^ (zone * 31 + (styled ? 1 : 0) + standard * 7);
		float now = Time.unscaledTime;
		Event e = Event.current;
		if (e != null && e.type == EventType.MouseUp)
		{
			_atStandardAt = -1f;
		}
		if (key != _atStandardKey || _atStandardAt < 0f || now - _atStandardAt > 0.25f || now < _atStandardAt)
		{
			_atStandardKey = key;
			_atStandardAt = now;
			_atStandard = styled ? SbUI.QuickZoneAtStyle(chara, jc, zone) : (SbUI.QuickZoneLevel(chara, jc, zone) == standard);
		}
		return _atStandard;
	}

	private static float _atStandardAt = -1f;

	private static int _atStandardKey;

	private static bool _atStandard;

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

	/// <summary>Why the sliders being drawn act on nothing right now (their
	/// zone off or paused, Soft contact or Contact off), or null: such a row
	/// is drawn faded and its tip says why. Set by each list's caller.</summary>
	private static string _knobDimWhy;

	/// <summary>The zone page's own reason (ZoneDimWhy), for its Touch rows too.</summary>
	private static string _zoneDimWhy;

	private static string ZoneDimWhy(SbChara chara, BellyThighPhysicsController jc, int zone)
	{
		MfTheme.StateIndicator st = SbUI.QuickZoneState(chara, jc, zone);
		if (st == MfTheme.StateIndicator.Off)
		{
			return "this zone is off";
		}
		if (st == MfTheme.StateIndicator.Paused)
		{
			return (chara != null && chara.StudioSoftBodyHolds) ? "Studio Soft Body has this character" : "this character's physics is off";
		}
		if (jc != null && jc.GainOf(GainZone(chara, jc, zone)) <= 0.0001f)
		{
			return "its strength is 0%";
		}
		// The pupils' size follows the eyes' own motion (ApplyEyeUv runs
		// only while the Eyes zone moves).
		if (zone == ZonePupil && jc != null)
		{
			int eyes = (int)JiggleGroup.Eyes;
			if (SbUI.QuickZoneState(chara, jc, eyes) != MfTheme.StateIndicator.On)
			{
				return "the Eyes zone is off";
			}
			if (jc.GainOf(eyes) <= 0.0001f)
			{
				return "the Eyes zone's strength is 0%";
			}
		}
		return null;
	}

	/// <summary>The zone whose strength a zone's bar sets: on the mesh the
	/// pelvis is one flesh ring with the belly and moves by the belly's
	/// strength (GainOfRegion reads the belly region by the Belly zone).</summary>
	private static int GainZone(SbChara chara, BellyThighPhysicsController jc, int zone)
	{
		return (zone == (int)JiggleGroup.Pelvis && SbUI.QuickIsMesh(chara, jc, zone)) ? (int)JiggleGroup.Belly : zone;
	}

	/// <summary>A zone bar's new strength; the pelvis on the mesh keeps its
	/// own bar equal to the belly's it sets.</summary>
	private static void SetZoneGain(BellyThighPhysicsController jc, int zone, int gz, float v)
	{
		jc.ZoneGain[gz] = v;
		if (gz != zone)
		{
			jc.ZoneGain[zone] = v;
		}
	}

	/// <summary>A row's tip, made again only when what it says changes.</summary>
	private static string KnobTip(Knob k)
	{
		string why = _knobDimWhy;
		bool refOn = k.Ref >= k.Min;
		if (k.TipText == null || k.TipRef != refOn || !string.Equals(k.TipFor, why, StringComparison.Ordinal))
		{
			k.TipFor = why;
			k.TipRef = refOn;
			k.TipText = k.Help + (refOn ? "\nDouble-click: back to standard." : "") + ((why != null) ? ("\nNo effect now: " + why + ".") : "");
		}
		return k.TipText;
	}

	private static void KnobRow(float w, float y, Knob k)
	{
		float v = k.Get();
		bool dim = _knobDimWhy != null;
		bool mod = k.Ref >= k.Min && Mathf.Abs(v - k.Ref) > (k.Max - k.Min) * 0.004f;
		Rect icon = new Rect(S(14f), y + S(3f), S(20f), S(20f));
		Rect lab = new Rect(S(40f), y + S(3f), w - S(180f), S(20f));
		Rect val = new Rect(w - S(16f) - S(130f), y + S(3f), S(130f), S(20f));
		if (IejKit.Repaint)
		{
			IejKit.Glyph(icon, k.Glyph, dim ? IejKit.Mute : (mod ? IejKit.Pink : IejKit.Sub), 15f);
			IejKit.Text(lab, k.Label, 12.5f, bold: true, dim ? IejKit.Sub : IejKit.Ink);
			IejKit.Text(val, k.Show(), 12f, bold: mod, dim ? IejKit.Mute : (mod ? IejKit.Pink : IejKit.Sub), TextAnchor.MiddleRight);
			IejKit.Text(new Rect(S(16f), y + S(42f), (w - S(32f)) * 0.5f, S(13f)), k.Low, 10f, bold: false, IejKit.Mute);
			IejKit.Text(new Rect(w * 0.5f, y + S(42f), (w - S(32f)) * 0.5f, S(13f)), k.High, 10f, bold: false, IejKit.Mute, TextAnchor.MiddleRight);
		}
		// The tip sits beside the mouse anywhere on the row: the name, the
		// slider and its two ends.
		IejKit.TipAtCursor(new Rect(S(8f), y, w - S(16f), S(KnobH)), KnobTip(k));
		float nv = IejKit.Slider(new Rect(S(8f), y + S(22f), w - S(16f), S(22f)), v, k.Min, k.Max, (k.Ref >= k.Min) ? k.Ref : (k.Min - 1f), dim ? IejKit.Mute : IejKit.Pink);
		if (Mathf.Abs(nv - v) > 1e-5f)
		{
			k.Set(nv);
			_atStandardAt = -1f;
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

		/// <summary>KnobTip's text and what it was made for.</summary>
		internal string TipText;

		internal string TipFor;

		internal bool TipRef;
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
	/// <summary>A direction slider's readout where it draws a share of the
	/// motion that way (positional bones, lattices): below 50 that way is
	/// also firmer.</summary>
	private static string Dir(float c)
	{
		int p = Mathf.RoundToInt((c - 50f) * 2f);
		if (p == 0)
		{
			return "all of it";
		}
		if (p < 0)
		{
			return "about " + Mathf.RoundToInt(JellyTissue.DirectionShare(c) * 100f) + "%, firmer";
		}
		return "all, freer +" + p + "%";
	}

	/// <summary>A direction slider's readout where it only firms or frees
	/// that way (fingers; the breast): how many times firmer or freer than
	/// at 50.</summary>
	private static string DirStiff(float firmer)
	{
		if (Mathf.Abs(firmer - 1f) < 0.005f)
		{
			return "neutral";
		}
		return (firmer > 1f) ? ("x" + firmer.ToString("0.0") + " firmer") : ("x" + (1f / firmer).ToString("0.0") + " freer");
	}

	/// <summary>Fingers swing on their joints: the slider sets the joint's
	/// spring that way (JellyTissue.Compliance, 4 times each way).</summary>
	private static string DirFinger(float c)
	{
		return DirStiff(Mathf.Pow(4f, (50f - Mathf.Clamp(c, 0f, 100f)) / 50f));
	}

	/// <summary>The breast volume: the slider sets its support's stiffness
	/// that way (SbLayeredSupport.DirectionFactor).</summary>
	private static string DirBreast(float c)
	{
		return DirStiff(SbLayeredSupport.DirectionFactor(SbVolumeScale.DirectionUnits(c)));
	}

	private const string DirHelp = " Below 50 = only a share of the motion in that direction is drawn, and the flesh is firmer that way; none at all at 0. 50 = all of it. Above 50 = all of it, and the flesh gives way more that way (wider, slower there).";

	private const string DirHelpLimb = DirHelp + " The limb's own swing is only firmer (below 50) or freer (above 50) that way.";

	private const string DirHelpFinger = " Below 50 = firmer that way (4 times at 0); above 50 = freer (4 times at 100). The swing is never cut.";

	private const string DirHelpBreast = " Below 50 = firmer that way (about 7 times at 0); above 50 = freer, very loose near 100. The breast always moves every way.";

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
		bool finger = zone == (int)JiggleGroup.Fingers;
		Func<float, string> dir = finger ? new Func<float, string>(DirFinger) : new Func<float, string>(Dir);
		string dirHelp = finger ? DirHelpFinger : ((zone == (int)JiggleGroup.Shoulder || zone == (int)JiggleGroup.Hips) ? DirHelpLimb : DirHelp);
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
		Add(IejGlyph.UpDown, "Up and down", "firmer", "freer", 0f, 100f, r.VerticalCompliance, () => g.VerticalCompliance, v => g.VerticalCompliance = v, () => dir(g.VerticalCompliance), "Motion up and down." + dirHelp);
		if (!JellyTissue.IsHinge(zone))
		{
			Add(IejGlyph.Side, "Side to side", "firmer", "freer", 0f, 100f, r.HorizontalCompliance, () => g.HorizontalCompliance, v => g.HorizontalCompliance = v, () => dir(g.HorizontalCompliance), "Motion to the left and right." + dirHelp);
		}
		Add(IejGlyph.FrontBack, "Front and back", "firmer", "freer", 0f, 100f, r.ForwardCompliance, () => g.ForwardCompliance, v => g.ForwardCompliance = v, () => dir(g.ForwardCompliance), "Motion forward and back." + dirHelp);
		if (zone == (int)JiggleGroup.Fingers)
		{
			Add(IejGlyph.Strength, "Anatomy stop", "ignored", "never bends back", 0f, 100f, r.HingeStop, () => g.HingeStop, v => g.HingeStop = v, () => Mathf.RoundToInt(g.HingeStop) + " %", "How firmly the fingers are kept from bending backwards, the way real ones cannot. 0: ignored. 100: never - the swing stops at the straight line.");
		}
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
			Add(IejGlyph.Squash, "Pressed in", "barely", "fully", 0f, 1f, InwardOf(r), () => InwardOf(g), v => g.Inward = v, () => Mathf.RoundToInt(InwardOf(g) * 100f) + "%", "How much of the butt's inward motion from its own swing is kept. A touch (Soft contact) dents it fully, as on the thighs; outward motion stays as it is.");
		}
		Add(IejGlyph.Gauge, "Reach", "short", "far", 0.3f, 3f, r.Reach, () => g.Reach, v => g.Reach = v, () => "x" + g.Reach.ToString("0.00"), "How far the skin may move before it is braked softly. Lower = calm, never far off; higher = bigger swings.");
		Add(IejGlyph.Soft, "Smooth skin", "fine ripples", "smooth", 0f, 100f, r.TissueSmooth, () => g.TissueSmooth, v => g.TissueSmooth = v, () => Mathf.RoundToInt(g.TissueSmooth).ToString(), "How much sudden moves are smoothed where the motion is strong: higher = calmer, a smaller quick response; lower = sharper, finer ripples run over it.");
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
		Add(IejGlyph.UpDown, "Up and down", "firmer", "freer", 0f, 100f, r.VerticalCompliance, () => g.VerticalCompliance, v => g.VerticalCompliance = v, () => DirBreast(g.VerticalCompliance), "Motion up and down." + DirHelpBreast);
		Add(IejGlyph.Side, "Side to side", "firmer", "freer", 0f, 100f, r.HorizontalCompliance, () => g.HorizontalCompliance, v => g.HorizontalCompliance = v, () => DirBreast(g.HorizontalCompliance), "Motion to the left and right." + DirHelpBreast);
		Add(IejGlyph.FrontBack, "Front and back", "firmer", "freer", 0f, 100f, r.ForwardCompliance, () => g.ForwardCompliance, v => g.ForwardCompliance = v, () => DirBreast(g.ForwardCompliance), "Motion forward and back." + DirHelpBreast);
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
		JellyTissue.PupilProfile(level, out var squeeze, out var bulge);
		Add(IejGlyph.Pulse, "Squeeze", "none", "strong", 0f, 3f, squeeze, () => jc.GroupAmp[ZonePupil], v => jc.GroupAmp[ZonePupil] = v, () => "x" + jc.GroupAmp[ZonePupil].ToString("0.00"), "How much the pupils are pressed flat along the eyes' way (Squeeze by sets what presses them). The pupils' movement is the Eyes zone.");
		Add(IejGlyph.Squash, "Bulge", "none", "strong", 0f, 2f, bulge, () => jc.GroupAxisX[ZonePupil], v => jc.GroupAxisX[ZonePupil] = v, () => "x" + jc.GroupAxisX[ZonePupil].ToString("0.00"), "How much the pupils widen across the eyes' way while they are pressed along it.");
		Add(IejGlyph.Wobble, "Jelly", "stiff", "wobbly", 0f, 1f, JellyTissue.PupilJellyStandard, () => jc.GroupStiff[ZonePupil], v => jc.GroupStiff[ZonePupil] = v, () => jc.GroupStiff[ZonePupil].ToString("0.00"), "How the pupils' size change follows its mark: 0 - it eases into its shape without passing it; 1 - pressed past the mark and back past round, like jelly.");
		Add(IejGlyph.Speed, "Squeeze by", "lag", "speed", 0f, 1f, JellyTissue.PupilSqueezeByStandard, () => (Mathf.RoundToInt(jc.GroupAxisY[ZonePupil]) == 1) ? 1f : 0f, v => jc.GroupAxisY[ZonePupil] = (v >= 0.5f) ? 1f : 0f, () => (Mathf.RoundToInt(jc.GroupAxisY[ZonePupil]) == 1) ? "speed" : "lag", "What presses the pupils. Lag (the standard): along the way they stand off their middle, round again as they pass it - as a Live2D rig squishes the pupil toward the gaze, so they pulse with every bounce of the eyes. Speed: along the way the eyes go, round again as they slow down before a turn.");
	}

	// ------------------------------------------------------------------
	// Settings (gear)
	// ------------------------------------------------------------------

	/// <summary>Contact is one switch over two entries (the mesh's Soft
	/// contact and the bone zones' contact, each in its own engine's
	/// config): on while either is on, and the switch sets both.</summary>
	private static bool ContactOn => SbMain.MeshContact || (BellyThighPhysicsPlugin.BoneContact != null && BellyThighPhysicsPlugin.BoneContact.Value);

	private static void SetContact(bool on)
	{
		if (SbMain.CfgMeshContact != null)
		{
			SbMain.CfgMeshContact.Value = on;
		}
		if (BellyThighPhysicsPlugin.BoneContact != null)
		{
			BellyThighPhysicsPlugin.BoneContact.Value = on;
		}
	}

	/// <summary>The Contact tile of the Other section: its switch and the way
	/// to its page.</summary>
	private static void ContactTile(Rect r)
	{
		bool on = ContactOn;
		Rect badge = new Rect(r.x + S(9f), Mathf.Round(r.center.y - S(19f)), S(38f), S(38f));
		Rect open = new Rect(badge.xMax + S(4f), r.y, r.xMax - badge.xMax - S(4f), r.height);
		bool hoverOpen = IejKit.Hover(open);
		IejKit.Card(r, hoverOpen);
		if (IejKit.Badge(badge, IejGlyph.Contact, on ? MfTheme.StateIndicator.On : MfTheme.StateIndicator.Off, 24f, on ? "Switch Contact off" : "Switch Contact on"))
		{
			SetContact(!on);
			GUIUtility.ExitGUI();
		}
		float nx = badge.xMax + S(10f);
		if (IejKit.Repaint)
		{
			IejKit.Text(new Rect(nx, r.y + S(8f), r.xMax - nx - S(30f), S(18f)), "Contact", 12.5f, on, on ? IejKit.Ink : IejKit.Mute);
			IejKit.Text(new Rect(nx, r.y + S(30f), r.xMax - nx - S(30f), S(16f)), on ? "bodies press each other" : "off", 10.5f, bold: false, on ? IejKit.Pink : IejKit.Mute);
			if (hoverOpen)
			{
				IejKit.Glyph(new Rect(r.xMax - S(44f), r.y + S(8f), S(16f), S(18f)), IejGlyph.Chevron, IejKit.Sub, 11f);
			}
		}
		IejKit.Tip(open, "Settings of Contact");
		if (IejKit.Click(open))
		{
			Go(ViewContact);
		}
	}

	/// <summary>The Contact page: the switch, the soft contact of each zone
	/// and how bodies press. Every character.</summary>
	private static void DrawContact(float w, float h, SbChara chara, BellyThighPhysicsController jc)
	{
		float y0 = S(HeaderH + 2f) + S(6f);
		Rect view = new Rect(0f, y0, w, h - y0 - S(8f));
		float top = BeginScroll(view, ref _scrollContact, _hContact);
		try
		{
			float y = top + S(6f);
			IejKit.Caption(new Rect(S(16f), y, w - S(32f), S(16f)), "Contact - what takes a touch", "Soft contact: this character");
			y += S(22f);
			bool contact = ContactOn;
			Rect card = new Rect(S(12f), y, w - S(24f), S(44f) * 6f + S(8f));
			IejKit.Card(card);
			float ry = card.y + S(4f);
			if (SwitchRow(card, ref ry, IejGlyph.Contact, "Contact", "Bodies push each other's flesh: through the bone zones, and through each part whose Soft contact is on below. Every character. Cheap on its own.", contact, enabled: true, out var nv))
			{
				SetContact(nv);
			}
			SoftRow(card, ref ry, IejGlyph.Breast, "Soft contact: breasts", (chara != null) ? chara.Mune : null, contact, ZoneDimWhy(chara, jc, ZoneBreast));
			SoftRow(card, ref ry, IejGlyph.Butt, "Soft contact: butt", (chara != null) ? chara.Siri : null, contact, ZoneDimWhy(chara, jc, ZoneButt));
			SoftRow(card, ref ry, IejGlyph.Thigh, "Soft contact: thighs", (chara != null) ? chara.Thigh : null, contact, ZoneDimWhy(chara, jc, (int)JiggleGroup.Thigh));
			SoftRow(card, ref ry, IejGlyph.Belly, "Soft contact: belly", (chara != null) ? chara.Belly : null, contact, ZoneDimWhy(chara, jc, (int)JiggleGroup.Belly));
			if (SwitchRow(card, ref ry, IejGlyph.Gauge, "Same frame", "Shows a touched character's flesh in the same frame as the touching body, not one frame later: the frame waits for it. Costs frame rate while bodies touch. Acts on: the breasts, butt, thighs and belly with Soft contact. Every character, kept in the config.", contact && SbMain.ContactSameFrame, contact && SbMain.CfgContactSameFrame != null, out nv))
			{
				SbMain.CfgContactSameFrame.Value = nv;
			}
			y = card.yMax + S(16f);
			y = ContactSection(w, y, view.height, contact);
			_hContact = y - top + S(8f);
		}
		finally
		{
			EndScroll(view, ref _scrollContact, _hContact);
		}
	}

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
			bool ik = BellyThighPhysicsPlugin.SwingIkJoints != null && BellyThighPhysicsPlugin.SwingIkJoints.Value;
			Rect card = new Rect(S(12f), y, w - S(24f), S(44f) * 4f + S(8f));
			IejKit.Card(card);
			float ry = card.y + S(4f);
			if (SwitchRow(card, ref ry, IejGlyph.Skirt, "Skirts follow", "Skirts move with butt and thighs.", SbMain.SkirtFollow, enabled: true, out var nv) && SbMain.CfgSkirtFollow != null)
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
			IejKit.Tip(reachLab, "How far from the flesh clothes still follow it. More reach, more work every frame, up to about 3 times 7 cm from 13 cm on. Only clothes. Applied on release.");
			if (SbMain.CfgClothReachM != null)
			{
				ClothReachSlider(card, ry, reachLab);
			}
			y = card.yMax + S(16f);
			y = PerformanceSection(w, y, chara);
			IejKit.Caption(new Rect(S(16f), y, w - S(32f), S(16f)), "Scene");
			y += S(22f);
			int others = (jc != null) ? SbUI.QuickEveryoneCount(jc) : 0;
			bool armed = others > 0 && jc != null && jc.GetInstanceID() == _everyoneArmFor && Time.unscaledTime < _everyoneArmUntil;
			if (IejKit.Button(new Rect(S(12f), y, w - S(24f), S(38f)), armed ? EveryoneConfirm(others) : "Apply this character to everyone", IejGlyph.People, armed ? IejKit.Look.Primary : IejKit.Look.Ghost, others > 0, EveryoneTip(others)))
			{
				if (armed)
				{
					_everyoneArmUntil = 0f;
					SbUI.QuickApplyToEveryone(chara, jc);
					GUIUtility.ExitGUI();
				}
				else
				{
					_everyoneArmUntil = Time.unscaledTime + 4f;
					_everyoneArmFor = (jc != null) ? jc.GetInstanceID() : 0;
				}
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

	/// <summary>A zone's finest contact - its mesh dented by other bodies and
	/// by the character's own hands - on this character only. It costs frame
	/// time, so every zone has its own switch; the plain Contact (the bone
	/// zones give way) stays cheap. Needs Contact. why: what keeps the part
	/// from taking it now (ZoneDimWhy), null when nothing does.</summary>
	private static void SoftRow(Rect card, ref float ry, IejGlyph glyph, string label, SbGroupSettings g, bool contact, string why)
	{
		bool on = contact && g != null && g.ContactOn;
		const string tip = "This part's flesh takes a touch on the mesh itself: the real surface of a hand or a body dents it, moves it aside and drags its skin. Its own settings are under Touch on its page. Costs frame time. This character. Needs Contact.";
		if (SwitchRow(card, ref ry, glyph, label, (why != null && on) ? ("No effect now: " + why + ". " + tip) : tip, on, contact && g != null, out var nv) && g != null)
		{
			g.ContactOn = nv;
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
