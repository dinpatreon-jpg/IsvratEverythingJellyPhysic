using System.Collections.Generic;
using MeinaForge;
using UnityEngine;

namespace HS2Studio.SoftBody;

/// <summary>
/// The window's own look: palette, pictograms and controls. Built on
/// MfTheme's low-level drawing (rounded rects, labels, hover, tooltips) but
/// with its own colours and widgets, so the window does not share the look
/// of the classic settings pages.
///
/// Palette: ink-violet base, jelly pink for "on" and the main actions,
/// peach = mesh engine, lilac = bone engine, amber = paused.
/// </summary>
internal static class IejKit
{
	internal static readonly Color Bg = Rgb(17, 14, 22, 0.97f);

	internal static readonly Color Panel = Rgb(27, 23, 35);

	internal static readonly Color PanelHi = Rgb(37, 32, 48);

	internal static readonly Color Well = Rgb(11, 9, 15);

	internal static readonly Color Line = new Color(1f, 1f, 1f, 0.07f);

	internal static readonly Color LineHi = new Color(1f, 1f, 1f, 0.14f);

	internal static readonly Color Ink = Rgb(244, 240, 250);

	internal static readonly Color Sub = Rgb(182, 172, 198);

	internal static readonly Color Mute = Rgb(126, 116, 144);

	internal static readonly Color Pink = Rgb(255, 99, 146);

	internal static readonly Color Coral = Rgb(255, 150, 110);

	internal static readonly Color Lilac = Rgb(163, 140, 255);

	internal static readonly Color Peach = Rgb(255, 176, 110);

	internal static readonly Color Amber = Rgb(255, 196, 92);

	internal static readonly Color Dark = Rgb(34, 10, 22);

	private static readonly Dictionary<long, Texture2D> _glyphs = new Dictionary<long, Texture2D>();

	private static Color Rgb(int r, int g, int b, float a = 1f)
	{
		return new Color(r / 255f, g / 255f, b / 255f, a);
	}

	internal static Color A(Color c, float a)
	{
		return new Color(c.r, c.g, c.b, c.a * a);
	}

	internal static float S(float v)
	{
		return MfTheme.S(v);
	}

	internal static bool Repaint => Event.current.type == EventType.Repaint;

	internal static bool Hover(Rect r)
	{
		return MfTheme.IsHover(r) && GUIUtility.hotControl == 0;
	}

	internal static bool Click(Rect r)
	{
		return GUI.Button(r, GUIContent.none, GUIStyle.none);
	}

	internal static void Text(Rect r, string text, float size, bool bold, Color c, TextAnchor anchor = TextAnchor.MiddleLeft, bool wrap = false)
	{
		if (Repaint)
		{
			MfTheme.Txt(r, text, MfTheme.Lbl(size, bold, c, anchor, wrap, !wrap));
		}
	}

	internal static float TextW(string text, float size, bool bold)
	{
		return MfTheme.TextWidth(MfTheme.Lbl(size, bold, Ink, TextAnchor.MiddleLeft), text);
	}

	internal static void Tip(Rect r, string text)
	{
		if (Repaint && text != null && MfTheme.IsHover(r))
		{
			MfTheme.Tip(r, text);
		}
	}

	/// <summary>A small tip beside the mouse while it rests on r.</summary>
	internal static void TipAtCursor(Rect r, string text)
	{
		if (Repaint && text != null && MfTheme.IsHover(r))
		{
			MfTheme.TipAtCursor(r, text);
		}
	}

	// ------------------------------------------------------------------
	// Pictograms
	// ------------------------------------------------------------------

	private static Texture2D GlyphTex(IejGlyph g, int layer, int px)
	{
		long key = ((long)g << 20) | ((long)layer << 16) | (uint)px;
		if (_glyphs.TryGetValue(key, out var tex) && tex != null)
		{
			return tex;
		}
		tex = new Texture2D(px, px, TextureFormat.ARGB32, false)
		{
			filterMode = FilterMode.Bilinear,
			wrapMode = TextureWrapMode.Clamp,
			hideFlags = HideFlags.HideAndDontSave
		};
		Color32[] pixels = new Color32[px * px];
		for (int i = 0; i < px; i++)
		{
			for (int j = 0; j < px; j++)
			{
				float u = (j + 0.5f) / px;
				float v = (i + 0.5f) / px;
				float d = IejGlyphs.Sdf(g, layer, u, v);
				byte a = (byte)(255f * Mathf.Clamp01(0.5f - d * px));
				pixels[i * px + j] = new Color32(255, 255, 255, a);
			}
		}
		tex.SetPixels32(pixels);
		tex.Apply(updateMipmaps: false, makeNoLongerReadable: true);
		_glyphs[key] = tex;
		return tex;
	}

	/// <summary>A pictogram centred in r, size points wide; the context
	/// layer (if any) at ctx of the colour's alpha.</summary>
	internal static void Glyph(Rect r, IejGlyph g, Color c, float size, float ctx = 0.42f)
	{
		if (!Repaint || g == IejGlyph.None || c.a <= 0f)
		{
			return;
		}
		int px = Mathf.Max(8, Mathf.RoundToInt(S(size)));
		Rect rect = new Rect(Mathf.Round(r.center.x - px * 0.5f), Mathf.Round(r.center.y - px * 0.5f), px, px);
		if (!MfTheme.InView(rect))
		{
			return;
		}
		Color old = GUI.color;
		if (IejGlyphs.HasContext(g) && ctx > 0f)
		{
			GUI.color = new Color(c.r, c.g, c.b, c.a * ctx * old.a);
			GUI.DrawTexture(rect, GlyphTex(g, 1, px));
		}
		GUI.color = new Color(c.r, c.g, c.b, c.a * old.a);
		GUI.DrawTexture(rect, GlyphTex(g, 0, px));
		GUI.color = old;
	}

	// ------------------------------------------------------------------
	// Surfaces
	// ------------------------------------------------------------------

	internal static void Frame(Rect r)
	{
		if (!Repaint)
		{
			return;
		}
		MfTheme.Round(r, Bg, 12f);
		MfTheme.Ring(r, LineHi, 12f);
	}

	/// <summary>The accent line under the header: pink to coral, grey when off.</summary>
	internal static void AccentLine(Rect r, bool on)
	{
		if (!Repaint)
		{
			return;
		}
		if (!on)
		{
			MfTheme.Fill(r, LineHi);
			return;
		}
		const int n = 24;
		for (int i = 0; i < n; i++)
		{
			float x0 = Mathf.Round(r.x + r.width * i / n);
			float x1 = Mathf.Round(r.x + r.width * (i + 1) / n);
			MfTheme.Fill(new Rect(x0, r.y, x1 - x0, r.height), Color.Lerp(Pink, Coral, (i + 0.5f) / n));
		}
	}

	internal static void Card(Rect r, bool hover = false)
	{
		if (!Repaint)
		{
			return;
		}
		MfTheme.Round(r, hover ? PanelHi : Panel, 9f);
		MfTheme.Ring(r, Line, 9f);
	}

	/// <summary>Small caps section title with a thin rule after it.</summary>
	internal static void Caption(Rect r, string text, string right = null)
	{
		if (!Repaint)
		{
			return;
		}
		string t = text.ToUpperInvariant();
		Text(r, t, 10.5f, bold: true, Mute);
		float w = TextW(t, 10.5f, bold: true);
		float rw = right != null ? TextW(right, 10.5f, bold: false) + S(10f) : 0f;
		if (right != null)
		{
			Text(r, right, 10.5f, bold: false, Mute, TextAnchor.MiddleRight);
		}
		float x = r.x + w + S(10f);
		float x1 = r.xMax - rw;
		if (x1 > x)
		{
			MfTheme.Fill(new Rect(x, Mathf.Round(r.center.y), x1 - x, 1f), Line);
		}
	}

	// ------------------------------------------------------------------
	// Controls
	// ------------------------------------------------------------------

	internal enum Look
	{
		Primary,
		Ghost,
		Plain
	}

	internal static bool Button(Rect r, string label, IejGlyph glyph = IejGlyph.None, Look look = Look.Ghost, bool enabled = true, string tip = null)
	{
		bool hover = enabled && Hover(r);
		if (Repaint)
		{
			Color fg;
			switch (look)
			{
			case Look.Primary:
				MfTheme.Round(r, enabled ? (hover ? Color.Lerp(Pink, Color.white, 0.12f) : Pink) : A(Mute, 0.4f), 8f);
				fg = enabled ? Dark : Mute;
				break;
			case Look.Plain:
				if (hover)
				{
					MfTheme.Round(r, A(Color.white, 0.06f), 8f);
				}
				fg = enabled ? (hover ? Ink : Sub) : A(Mute, 0.6f);
				break;
			default:
				MfTheme.Round(r, hover ? PanelHi : Panel, 8f);
				MfTheme.Ring(r, hover ? LineHi : Line, 8f);
				fg = enabled ? Ink : A(Mute, 0.6f);
				break;
			}
			float gs = glyph != IejGlyph.None ? 15f : 0f;
			float tw = string.IsNullOrEmpty(label) ? 0f : TextW(label, 12f, bold: true);
			float total = (gs > 0f ? S(gs) + (tw > 0f ? S(7f) : 0f) : 0f) + tw;
			float x = Mathf.Round(r.center.x - total * 0.5f);
			if (gs > 0f)
			{
				Glyph(new Rect(x, r.y, S(gs), r.height), glyph, fg, gs, 0.5f);
				x += S(gs) + S(7f);
			}
			if (tw > 0f)
			{
				Text(new Rect(x, r.y, tw + S(4f), r.height), label, 12f, bold: true, fg);
			}
		}
		Tip(r, tip);
		return Click(r) && enabled;
	}

	internal static bool IconButton(Rect r, IejGlyph glyph, string tip, Color? tint = null, float size = 15f)
	{
		bool hover = Hover(r);
		if (Repaint)
		{
			if (hover)
			{
				MfTheme.Round(r, A(Color.white, 0.08f), 8f);
			}
			Glyph(r, glyph, hover ? Ink : (tint ?? Sub), size, 0.5f);
		}
		Tip(r, tip);
		return Click(r);
	}

	/// <summary>Pill switch; returns the new value.</summary>
	internal static bool Switch(Rect track, bool on, bool enabled = true, string tip = null)
	{
		bool hover = enabled && Hover(track);
		if (Repaint)
		{
			float k = track.height - S(6f);
			if (on)
			{
				MfTheme.Round(track, enabled ? (hover ? Color.Lerp(Pink, Color.white, 0.12f) : Pink) : A(Pink, 0.35f), 999f);
				MfTheme.Circle(new Vector2(track.xMax - S(3f) - k * 0.5f, track.center.y), k, Color.white);
			}
			else
			{
				MfTheme.Round(track, Well, 999f);
				MfTheme.Ring(track, hover ? A(Color.white, 0.25f) : LineHi, 999f);
				MfTheme.Circle(new Vector2(track.x + S(3f) + k * 0.5f, track.center.y), k, enabled ? Mute : A(Mute, 0.5f));
			}
		}
		Tip(track, tip);
		if (enabled && Click(track))
		{
			return !on;
		}
		return on;
	}

	/// <summary>Segmented choice with optional pictograms; returns the index
	/// picked (index stays when nothing is clicked; -1 = none selected).</summary>
	internal static int Segments(Rect r, string[] labels, IejGlyph[] glyphs, int index, float textSize = 12f)
	{
		int n = labels.Length;
		int result = index;
		float pad = S(3f);
		if (Repaint)
		{
			MfTheme.Round(r, Well, 9f);
			MfTheme.Ring(r, Line, 9f);
		}
		float w = (r.width - pad * 2f) / n;
		for (int i = 0; i < n; i++)
		{
			Rect seg = new Rect(Mathf.Round(r.x + pad + i * w), r.y + pad, Mathf.Round(w), r.height - pad * 2f);
			bool sel = i == index;
			bool hover = !sel && Hover(seg);
			if (Repaint)
			{
				if (sel)
				{
					MfTheme.Round(seg, Pink, 7f);
				}
				else if (hover)
				{
					MfTheme.Round(seg, A(Color.white, 0.06f), 7f);
				}
				Color fg = sel ? Dark : (hover ? Ink : Sub);
				bool g = glyphs != null && i < glyphs.Length && glyphs[i] != IejGlyph.None;
				float gs = g ? 16f : 0f;
				float tw = TextW(labels[i], textSize, sel);
				float total = (g ? S(gs) + S(6f) : 0f) + tw;
				float x = Mathf.Round(seg.center.x - total * 0.5f);
				if (g)
				{
					Glyph(new Rect(x, seg.y, S(gs), seg.height), glyphs[i], fg, gs, 0.5f);
					x += S(gs) + S(6f);
				}
				Text(new Rect(x, seg.y, tw + S(4f), seg.height), labels[i], textSize, sel, fg);
			}
			// Picked on press. GUI.Button needs press and release on the
			// same control and loses some clicks.
			Event ev = Event.current;
			if (GUI.enabled && ev.type == EventType.MouseDown && ev.button == 0 && seg.Contains(ev.mousePosition))
			{
				result = i;
				ev.Use();
			}
		}
		return result;
	}

	private static float _dragValue;

	private static float _dragX;

	private static bool _dragFine;

	/// <summary>Slider: drag, click to jump, Shift for fine, double-click
	/// back to def (the tick on the track).</summary>
	internal static float Slider(Rect r, float value, float min, float max, float def, Color accent, bool thin = false, bool enabled = true)
	{
		int id = GUIUtility.GetControlID(0x1E1A2B, FocusType.Passive, r);
		Event e = Event.current;
		float pad = S(thin ? 6f : 9f);
		float th = S(thin ? 4f : 6f);
		Rect track = new Rect(r.x + pad, Mathf.Round(r.center.y - th * 0.5f), Mathf.Max(1f, r.width - pad * 2f), th);
		float t = Mathf.InverseLerp(min, max, value);
		float kx = Mathf.Round(track.x + track.width * t);
		bool hot = GUIUtility.hotControl == id;
		bool hover = enabled && MfTheme.IsHover(r) && (GUIUtility.hotControl == 0 || hot);
		if (Repaint)
		{
			MfTheme.Round(track, Well, 999f);
			if (t > 0f)
			{
				MfTheme.Round(new Rect(track.x, track.y, Mathf.Max(th, kx - track.x), th), enabled ? accent : A(Mute, 0.6f), 999f);
			}
			if (def >= min && def <= max && !thin)
			{
				float dx = Mathf.Round(track.x + track.width * Mathf.InverseLerp(min, max, def));
				MfTheme.Fill(new Rect(dx - S(1f), track.y - S(3f), S(2f), th + S(6f)), A(Sub, 0.55f));
			}
			Vector2 c = new Vector2(kx, track.center.y);
			float kd = S(thin ? 11f : 16f);
			if (hover || hot)
			{
				MfTheme.Circle(c, kd + S(10f), A(accent, hot ? 0.25f : 0.16f));
			}
			MfTheme.Circle(new Vector2(c.x, c.y + S(1f)), kd + S(1f), new Color(0f, 0f, 0f, 0.3f));
			MfTheme.Circle(c, kd, enabled ? Color.white : Mute);
			MfTheme.Circle(c, Mathf.Round(kd * 0.45f), enabled ? accent : Panel);
		}
		if (enabled && e.type == EventType.MouseDown && e.button == 0 && MfTheme.IsHover(r))
		{
			if (e.clickCount >= 2)
			{
				value = Mathf.Clamp(def, min, max);
				GUIUtility.hotControl = 0;
			}
			else
			{
				GUIUtility.hotControl = id;
				MfTheme.WindowHot = id;
				if (Mathf.Abs(e.mousePosition.x - kx) > S(9f))
				{
					value = Mathf.Lerp(min, max, Mathf.Clamp01((e.mousePosition.x - track.x) / track.width));
				}
				_dragValue = value;
				_dragX = e.mousePosition.x;
				_dragFine = e.shift;
			}
			e.Use();
		}
		else if (enabled && hot && e.type == EventType.MouseDrag)
		{
			if (e.shift != _dragFine)
			{
				_dragValue = value;
				_dragX = e.mousePosition.x;
				_dragFine = e.shift;
			}
			float dv = (e.mousePosition.x - _dragX) / Mathf.Max(1f, track.width) * (max - min) * (_dragFine ? 0.1f : 1f);
			value = Mathf.Clamp(_dragValue + dv, min, max);
			e.Use();
		}
		if (hot && (e.rawType == EventType.MouseUp || e.type == EventType.Ignore))
		{
			GUIUtility.hotControl = 0;
			if (e.type == EventType.MouseUp)
			{
				e.Use();
			}
		}
		return value;
	}

	/// <summary>The square badge with a zone's pictogram: pink = on, amber =
	/// paused, grey = off. True when clicked.</summary>
	internal static bool Badge(Rect r, IejGlyph glyph, MfTheme.StateIndicator state, float glyphSize, string tip)
	{
		bool hover = Hover(r);
		if (Repaint)
		{
			Color c = state == MfTheme.StateIndicator.On ? Pink : (state == MfTheme.StateIndicator.Paused ? Amber : Mute);
			if (state == MfTheme.StateIndicator.Off)
			{
				MfTheme.Round(r, hover ? PanelHi : Well, 9f);
				MfTheme.Ring(r, hover ? LineHi : Line, 9f);
			}
			else
			{
				MfTheme.Round(r, A(c, hover ? 0.28f : 0.17f), 9f);
				MfTheme.Ring(r, A(c, 0.45f), 9f);
			}
			Glyph(r, glyph, state == MfTheme.StateIndicator.Off ? A(Mute, hover ? 1f : 0.75f) : c, glyphSize, 0.5f);
		}
		Tip(r, tip);
		return Click(r);
	}

	internal static void Pill(Rect r, string text, Color c)
	{
		if (!Repaint)
		{
			return;
		}
		MfTheme.Round(r, A(c, 0.16f), 999f);
		Text(r, text, 10.5f, bold: true, c, TextAnchor.MiddleCenter);
	}
}
