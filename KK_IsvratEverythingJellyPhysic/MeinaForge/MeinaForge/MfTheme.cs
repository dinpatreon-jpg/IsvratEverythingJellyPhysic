using System;
using System.Collections.Generic;
using UnityEngine;

namespace MeinaForge;

/// <summary>
/// The drawing layer under the window: UI scale, labels,
/// anti-aliased rounded rectangles / rings / shadows / circles (9-slice
/// textures made once per radius), hover with a clip rect for scroll views,
/// a scroll bar and the tooltip. Colours, widgets and pictograms of the
/// window are in HS2Studio.SoftBody.IejKit / IejGlyphs.
/// </summary>
internal static class MfTheme
{
	/// <summary>A zone's switch state: on, off, or on but paused (the
	/// character's physics or its engine is off).</summary>
	internal enum StateIndicator
	{
		Off,
		On,
		Paused
	}

	/// <summary>Corner radius cap of cards and buttons; a 999 radius on a
	/// square makes a circle.</summary>
	private const float CornerMax = 10f;

	private static readonly Color TipFill = new Color(58f / 255f, 53f / 255f, 66f / 255f);

	private static readonly Color TipEdge = new Color(1f, 1f, 1f, 0.12f);

	private static readonly Color ScrollInk = new Color(230f / 255f, 237f / 255f, 242f / 255f);

	private static readonly Dictionary<long, GUIStyle> _labels = new Dictionary<long, GUIStyle>();

	private static readonly Dictionary<GUIStyle, Dictionary<string, float>> _widths = new Dictionary<GUIStyle, Dictionary<string, float>>();

	private static readonly Dictionary<int, GUIStyle> _shapes = new Dictionary<int, GUIStyle>();

	private static readonly Dictionary<int, GUIStyle> _rings = new Dictionary<int, GUIStyle>();

	private static readonly Dictionary<int, GUIStyle> _shadows = new Dictionary<int, GUIStyle>();

	private static readonly GUIContent _tmp = new GUIContent();

	private static GUIStyle _tipText;

	private static float _builtFor = -1f;

	private static bool _clipOn;

	private static Rect _hoverClip;

	private static int _scrollHot;

	private static float _scrollGrabY;

	private static float _scrollGrabValue;

	private static Vector2 _winOrigin;

	private static string _tipCandidate;

	private static string _tipShown;

	private static Rect _tipCandAnchor;

	/// <summary>The candidate sits at the mouse (TipAtCursor), not under
	/// its rect.</summary>
	private static bool _tipCandCursor;

	private static float _tipSince;

	internal static float U { get; private set; } = 1f;

	private static bool Painting => Event.current.type == EventType.Repaint;

	internal static Color WithA(Color c, float a)
	{
		return new Color(c.r, c.g, c.b, a);
	}

	internal static float S(float v)
	{
		return Mathf.Round(v * U);
	}

	/// <summary>Start of a frame at this UI scale (label styles are rebuilt
	/// when the scale changes).</summary>
	internal static void Begin(float scale)
	{
		scale = Mathf.Clamp(scale, 0.6f, 2.5f);
		U = scale;
		if (_tipText != null && Mathf.Abs(scale - _builtFor) < 0.0001f)
		{
			return;
		}
		_builtFor = scale;
		_labels.Clear();
		_widths.Clear();
		_tipText = Lbl(12f, strong: false, ScrollInk, TextAnchor.UpperLeft, wrap: true);
	}

	// ------------------------------------------------------------------
	// Text
	// ------------------------------------------------------------------

	internal static GUIStyle Lbl(float size, bool strong, Color color, TextAnchor anchor, bool wrap = false, bool clip = false)
	{
		int px = Mathf.Max(8, Mathf.RoundToInt(size * U));
		long key = (uint)ColorKey(color) | ((long)px << 32) | ((long)(strong ? 1 : 0) << 42) | ((long)anchor << 44) | ((long)(wrap ? 1 : 0) << 50) | ((long)(clip ? 1 : 0) << 51);
		if (_labels.TryGetValue(key, out var style))
		{
			return style;
		}
		style = new GUIStyle
		{
			fontSize = px,
			fontStyle = strong ? FontStyle.Bold : FontStyle.Normal,
			alignment = anchor,
			wordWrap = wrap,
			richText = false,
			clipping = (wrap || clip) ? TextClipping.Clip : TextClipping.Overflow
		};
		style.normal.textColor = color;
		style.hover.textColor = color;
		style.active.textColor = color;
		style.focused.textColor = color;
		_labels[key] = style;
		return style;
	}

	private static GUIContent Content(string text)
	{
		_tmp.text = text;
		_tmp.image = null;
		_tmp.tooltip = null;
		return _tmp;
	}

	/// <summary>Width of a text in a style (cached per style).</summary>
	internal static float TextWidth(GUIStyle st, string text)
	{
		if (!_widths.TryGetValue(st, out var widths))
		{
			widths = new Dictionary<string, float>();
			_widths[st] = widths;
		}
		if (widths.TryGetValue(text, out var w))
		{
			return w;
		}
		if (widths.Count > 1024)
		{
			widths.Clear();
		}
		return widths[text] = st.CalcSize(Content(text)).x;
	}

	internal static void Txt(Rect r, string text, GUIStyle style)
	{
		if (InView(r))
		{
			GUI.Label(r, text, style);
		}
	}

	// ------------------------------------------------------------------
	// Shapes
	// ------------------------------------------------------------------

	private static float BoxSdf(float px, float py, float w, float h, float r)
	{
		float a = Mathf.Abs(px - w * 0.5f) - (w * 0.5f - r);
		float b = Mathf.Abs(py - h * 0.5f) - (h * 0.5f - r);
		float qa = Mathf.Max(a, 0f);
		float qb = Mathf.Max(b, 0f);
		return Mathf.Sqrt(qa * qa + qb * qb) + Mathf.Min(Mathf.Max(a, b), 0f) - r;
	}

	private static GUIStyle Sliced(int size, int border, Func<int, int, byte> alpha, bool white)
	{
		Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
		{
			hideFlags = HideFlags.HideAndDontSave,
			wrapMode = TextureWrapMode.Clamp,
			filterMode = FilterMode.Bilinear
		};
		Color32[] px = new Color32[size * size];
		byte c = (byte)(white ? 255 : 0);
		for (int i = 0; i < size; i++)
		{
			for (int j = 0; j < size; j++)
			{
				px[i * size + j] = new Color32(c, c, c, alpha(j, i));
			}
		}
		tex.SetPixels32(px);
		tex.Apply(updateMipmaps: false, makeNoLongerReadable: true);
		GUIStyle style = new GUIStyle
		{
			border = new RectOffset(border, border, border, border)
		};
		style.normal.background = tex;
		return style;
	}

	private static GUIStyle Shape(int r)
	{
		if (!_shapes.TryGetValue(r, out var style))
		{
			int n = r * 2 + 2;
			style = Sliced(n, r, (x, y) => (byte)(255f * Mathf.Clamp01(0.5f - BoxSdf(x + 0.5f, y + 0.5f, n, n, r))), white: true);
			_shapes[r] = style;
		}
		return style;
	}

	private static GUIStyle RingShape(int r, int t)
	{
		int key = r * 64 + t;
		if (!_rings.TryGetValue(key, out var style))
		{
			int n = r * 2 + 2;
			style = Sliced(n, r, delegate(int x, int y)
			{
				float d = BoxSdf(x + 0.5f, y + 0.5f, n, n, r);
				return (byte)(255f * Mathf.Clamp01(0.5f - d) * Mathf.Clamp01(0.5f + d + t));
			}, white: true);
			_rings[key] = style;
		}
		return style;
	}

	private static GUIStyle ShadowShape(int r, int blur)
	{
		int key = r * 256 + blur;
		if (!_shadows.TryGetValue(key, out var style))
		{
			int n = (r + blur) * 2 + 2;
			int inner = r * 2 + 2;
			style = Sliced(n, r + blur, delegate(int x, int y)
			{
				float d = BoxSdf(x + 0.5f - blur, y + 0.5f - blur, inner, inner, r);
				float k = Mathf.Clamp01(1f - Mathf.Max(0f, d) / blur);
				k = k * k * (3f - 2f * k);
				return (byte)(255f * k * k);
			}, white: false);
			_shadows[key] = style;
		}
		return style;
	}

	private static int ClampR(float radius, Rect r)
	{
		bool circle = radius >= 999f && Mathf.Abs(r.width - r.height) < 1.5f;
		int a = Mathf.RoundToInt((circle ? radius : Mathf.Min(radius, CornerMax)) * U);
		int b = Mathf.FloorToInt(Mathf.Min(r.width, r.height) * 0.5f);
		return Mathf.Max(1, Mathf.Min(a, b));
	}

	private static void DrawTinted(GUIStyle s, Rect r, Color c)
	{
		Color old = GUI.color;
		GUI.color = new Color(c.r, c.g, c.b, c.a * old.a);
		s.Draw(r, isHover: false, isActive: false, on: false, hasKeyboardFocus: false);
		GUI.color = old;
	}

	/// <summary>False for a rect outside the current scroll view's clip.</summary>
	internal static bool InView(Rect r)
	{
		return !_clipOn || r.Overlaps(_hoverClip);
	}

	internal static void Fill(Rect r, Color c)
	{
		if (Painting && c.a > 0f && InView(r))
		{
			Color old = GUI.color;
			GUI.color = new Color(c.r, c.g, c.b, c.a * old.a);
			GUI.DrawTexture(r, Texture2D.whiteTexture);
			GUI.color = old;
		}
	}

	internal static void Round(Rect r, Color c, float radius)
	{
		if (Painting && c.a > 0f && r.width > 0f && r.height > 0f && InView(r))
		{
			DrawTinted(Shape(ClampR(radius, r)), r, c);
		}
	}

	internal static void Ring(Rect r, Color c, float radius, float thickness = 1f)
	{
		if (Painting && c.a > 0f && r.width > 0f && r.height > 0f && InView(r))
		{
			int t = Mathf.Max(1, Mathf.RoundToInt(thickness * U));
			DrawTinted(RingShape(Mathf.Max(ClampR(radius, r), t), t), r, c);
		}
	}

	internal static void Shadow(Rect r, float radius, float blur, float alpha)
	{
		if (!Painting || alpha <= 0f)
		{
			return;
		}
		int b = Mathf.Max(2, Mathf.RoundToInt(blur * U));
		Rect sr = new Rect(r.x - b, r.y - b + S(2f), r.width + b * 2, r.height + b * 2);
		if (InView(sr))
		{
			DrawTinted(ShadowShape(ClampR(radius, r), b), sr, new Color(1f, 1f, 1f, alpha));
		}
	}

	internal static void Circle(Vector2 center, float diameter, Color c)
	{
		float d = Mathf.Round(diameter);
		Round(new Rect(Mathf.Round(center.x - d * 0.5f), Mathf.Round(center.y - d * 0.5f), d, d), c, 999f);
	}

	// ------------------------------------------------------------------
	// Hover, scrolling
	// ------------------------------------------------------------------

	/// <summary>Inside a scroll view: hover and drawing only within clip.</summary>
	internal static void SetHoverClip(Rect clip)
	{
		_hoverClip = clip;
		_clipOn = true;
	}

	internal static void ClearHoverClip()
	{
		_clipOn = false;
	}

	internal static bool IsHover(Rect r)
	{
		if (!GUI.enabled)
		{
			return false;
		}
		Vector2 m = Event.current.mousePosition;
		return r.Contains(m) && (!_clipOn || _hoverClip.Contains(m));
	}

	/// <summary>The control of the window that took the mouse last (a
	/// slider: IejKit.Slider).</summary>
	internal static int WindowHot;

	/// <summary>A drag that was going on when the window closed is let go.</summary>
	internal static void ClearHotControlIfWindowHidden(bool windowVisible)
	{
		if (windowVisible)
		{
			return;
		}
		if ((_scrollHot != 0 && GUIUtility.hotControl == _scrollHot) || (WindowHot != 0 && GUIUtility.hotControl == WindowHot))
		{
			GUIUtility.hotControl = 0;
		}
		_scrollHot = 0;
		WindowHot = 0;
	}

	internal static float ScrollBar(Rect track, float scroll, float contentH, float viewH)
	{
		int id = GUIUtility.GetControlID(5973762, FocusType.Passive, track);
		float max = Mathf.Max(0f, contentH - viewH);
		if (max <= 0.5f)
		{
			return 0f;
		}
		float thumbH = Mathf.Max(S(32f), track.height * viewH / contentH);
		Rect thumb = new Rect(track.x, track.y + (track.height - thumbH) * Mathf.Clamp01(scroll / max), track.width, thumbH);
		Event e = Event.current;
		bool hot = GUIUtility.hotControl == id;
		Rect hit = new Rect(track.x - S(4f), track.y, track.width + S(8f), track.height);
		bool hover = IsHover(hit);
		if (Painting)
		{
			float w = (hot || hover) ? track.width : Mathf.Round(track.width * 0.6f);
			Round(new Rect(track.xMax - w, thumb.y, w, thumb.height), WithA(ScrollInk, hot ? 0.38f : (hover ? 0.26f : 0.13f)), 999f);
		}
		if (e.type == EventType.MouseDown && e.button == 0 && hover)
		{
			if (!thumb.Contains(e.mousePosition))
			{
				scroll = Mathf.Clamp(scroll + ((e.mousePosition.y < thumb.y) ? (-viewH) : viewH) * 0.9f, 0f, max);
			}
			GUIUtility.hotControl = id;
			_scrollHot = id;
			_scrollGrabY = e.mousePosition.y;
			_scrollGrabValue = scroll;
			e.Use();
		}
		else if (hot && e.type == EventType.MouseDrag)
		{
			float perPx = max / Mathf.Max(1f, track.height - thumbH);
			scroll = Mathf.Clamp(_scrollGrabValue + (e.mousePosition.y - _scrollGrabY) * perPx, 0f, max);
			e.Use();
		}
		if (hot && (e.rawType == EventType.MouseUp || e.type == EventType.Ignore))
		{
			GUIUtility.hotControl = 0;
			_scrollHot = 0;
			if (e.type == EventType.MouseUp)
			{
				e.Use();
			}
		}
		return scroll;
	}

	// ------------------------------------------------------------------
	// Tooltip
	// ------------------------------------------------------------------

	/// <summary>Start of the window's draw: the tooltip candidate resets.</summary>
	internal static void BeginWindow()
	{
		_winOrigin = GUIUtility.GUIToScreenPoint(Vector2.zero);
		if (Painting)
		{
			_tipCandidate = null;
		}
	}

	/// <summary>Offers a tooltip for r (shown when the mouse rests on it).</summary>
	internal static void Tip(Rect r, string text)
	{
		if (!string.IsNullOrEmpty(text) && Painting && IsHover(r))
		{
			_tipCandidate = text;
			_tipCandCursor = false;
			Vector2 p = GUIUtility.GUIToScreenPoint(r.position) - _winOrigin;
			_tipCandAnchor = new Rect(p.x, p.y, r.width, r.height);
		}
	}

	/// <summary>Offers a small tooltip for r, drawn beside the mouse while
	/// it rests anywhere on r (a slider's whole row).</summary>
	internal static void TipAtCursor(Rect r, string text)
	{
		if (!string.IsNullOrEmpty(text) && Painting && IsHover(r))
		{
			_tipCandidate = text;
			_tipCandCursor = true;
			Vector2 p = GUIUtility.GUIToScreenPoint(Event.current.mousePosition) - _winOrigin;
			_tipCandAnchor = new Rect(p.x, p.y, 0f, 0f);
		}
	}

	private static string _tipSized;

	private static float _tipSizedMax;

	private static float _tipSizedPad;

	private static float _tipW;

	private static float _tipH;

	/// <summary>Draws the tooltip of this frame, after 0.35 s of rest, inside bounds.</summary>
	internal static void DrawTooltip(Rect bounds)
	{
		if (!Painting)
		{
			return;
		}
		if (!string.Equals(_tipCandidate, _tipShown, StringComparison.Ordinal))
		{
			_tipShown = _tipCandidate;
			_tipSince = Time.unscaledTime;
		}
		if (GUIUtility.hotControl != 0 || Input.GetMouseButton(0))
		{
			// A drag or a press: the rest is counted again from its end, so
			// a slider let go of does not throw its tip up at once.
			_tipSince = Time.unscaledTime;
			return;
		}
		if (_tipShown == null || Time.unscaledTime - _tipSince < 0.35f)
		{
			return;
		}
		Rect anchor = _tipCandAnchor;
		bool cursor = _tipCandCursor;
		float pad = S(cursor ? 9f : 11f);
		float wMax = Mathf.Min(S(cursor ? 270f : 330f), bounds.width - S(16f));
		if (!ReferenceEquals(_tipSized, _tipShown) || _tipSizedMax != wMax || _tipSizedPad != pad)
		{
			// Measured once per text and width, not every frame it shows.
			GUIContent content = Content(_tipShown);
			_tipSized = _tipShown;
			_tipSizedMax = wMax;
			_tipSizedPad = pad;
			_tipW = Mathf.Min(wMax, _tipText.CalcSize(content).x + pad * 2f + S(2f));
			_tipH = _tipText.CalcHeight(content, _tipW - pad * 2f) + pad * 2f - S(2f);
		}
		float w = _tipW;
		float h = _tipH;
		float x = Mathf.Clamp(cursor ? (anchor.x + S(14f)) : anchor.x, bounds.x + S(8f), bounds.xMax - w - S(8f));
		float y = anchor.yMax + S(cursor ? 20f : 6f);
		if (y + h > bounds.yMax - S(8f))
		{
			y = anchor.y - h - S(cursor ? 10f : 6f);
		}
		Rect r = new Rect(Mathf.Round(x), Mathf.Round(Mathf.Max(bounds.y + S(4f), y)), Mathf.Round(w), Mathf.Round(h));
		Shadow(r, 10f, 14f, 0.45f);
		Round(r, TipFill, 10f);
		Ring(r, TipEdge, 10f);
		GUI.Label(new Rect(r.x + pad, r.y + pad - S(1f), r.width - pad * 2f, r.height - pad * 2f + S(2f)), _tipShown, _tipText);
	}

	private static int ColorKey(Color c)
	{
		return ((int)(Mathf.Clamp01(c.r) * 255f) << 24) ^ ((int)(Mathf.Clamp01(c.g) * 255f) << 16) ^ ((int)(Mathf.Clamp01(c.b) * 255f) << 8) ^ (int)(Mathf.Clamp01(c.a) * 255f);
	}
}
