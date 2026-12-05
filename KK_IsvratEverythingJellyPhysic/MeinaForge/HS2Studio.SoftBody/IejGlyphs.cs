using System;
using System.Collections.Generic;

namespace HS2Studio.SoftBody;

/// <summary>
/// Every picture of the window (1.0.2): one pictogram per body zone and per
/// body area, the engine marks, the slider marks and the buttons.
///
/// Notation of the zone pictograms: the zone's own part is solid, the body
/// around it (context) is a thin line drawn fainter - the thigh is a solid
/// thigh over a line of the lower leg, the elbow a solid joint on a line arm.
///
/// Pure math (no Unity types): a glyph is a signed distance field on the unit
/// square (u right, v up, negative = ink), layer 0 = the solid part, layer 1
/// = the context line. IejKit turns it into a texture; tools/glyph_sheet
/// renders the same code to a PNG for checking.
/// </summary>
internal enum IejGlyph
{
	None,
	// zones
	Breast, Butt, Belly, Pelvis, Back, Pussy, Neck,
	Thigh, Calf, Hips, Knee,
	Biceps, Forearm, Shoulder, Elbow, Fingers,
	Brows, Eyes, Pupil, Nose, Cheek, Mouth, Lips, Chin, Ears,
	Hair, Clothes,
	// body areas
	AreaHead, AreaFace, AreaTorso, AreaArms, AreaLegs, AreaOther,
	// window
	Close, ArrowBack, Chevron, Gear, Reset, Power, Check, Strength,
	Level1, Level2, Level3, Mesh, Bone,
	// slider marks
	Speed, Wobble, UpDown, Side, FrontBack, Soft, OnePiece, Gravity, Landing, Pulse, Squash,
	// settings
	Contact, OwnHands, Skirt, Bracelet, Ik, Window, Gauge, Wrench, People, Pause,
	Count
}

internal static class IejGlyphs
{
	internal const float Line = 0.07f;

	/// <summary>True when the glyph has a context layer (layer 1).</summary>
	internal static bool HasContext(IejGlyph g)
	{
		switch (g)
		{
		case IejGlyph.Breast: case IejGlyph.Butt: case IejGlyph.Belly: case IejGlyph.Pelvis:
		case IejGlyph.Back: case IejGlyph.Pussy: case IejGlyph.Neck:
		case IejGlyph.Thigh: case IejGlyph.Calf: case IejGlyph.Hips: case IejGlyph.Knee:
		case IejGlyph.Biceps: case IejGlyph.Forearm: case IejGlyph.Shoulder: case IejGlyph.Elbow:
		case IejGlyph.Brows: case IejGlyph.Cheek: case IejGlyph.Chin: case IejGlyph.Ears:
			return true;
		default:
			return false;
		}
	}

	// ------------------------------------------------------------------
	// Shapes
	// ------------------------------------------------------------------

	private static float Len(float x, float y)
	{
		return (float)Math.Sqrt(x * x + y * y);
	}

	private static float Disc(float u, float v, float cx, float cy, float r)
	{
		return Len(u - cx, v - cy) - r;
	}

	private static float Seg(float u, float v, float ax, float ay, float bx, float by)
	{
		float dx = bx - ax, dy = by - ay;
		float l = dx * dx + dy * dy;
		float t = l < 1e-12f ? 0f : Math.Max(0f, Math.Min(1f, ((u - ax) * dx + (v - ay) * dy) / l));
		return Len(ax + dx * t - u, ay + dy * t - v);
	}

	private static float Cap(float u, float v, float ax, float ay, float bx, float by, float r)
	{
		return Seg(u, v, ax, ay, bx, by) - r;
	}

	/// <summary>A capsule that is ra thick at a and rb thick at b.</summary>
	private static float Cone(float u, float v, float ax, float ay, float ra, float bx, float by, float rb)
	{
		float dx = bx - ax, dy = by - ay;
		float h = Len(dx, dy);
		if (h < 1e-6f)
		{
			return Disc(u, v, ax, ay, Math.Max(ra, rb));
		}
		float ey = dx / h, ex = dy / h;
		float px = (u - ax) * ex - (v - ay) * ey;
		float py = (u - ax) * ey + (v - ay) * ex;
		px = Math.Abs(px);
		float b = (ra - rb) / h;
		if (b * b >= 1f)
		{
			return Math.Min(Disc(u, v, ax, ay, ra), Disc(u, v, bx, by, rb));
		}
		float a = (float)Math.Sqrt(1f - b * b);
		float k = -b * px + a * py;
		if (k < 0f)
		{
			return Len(px, py) - ra;
		}
		if (k > a * h)
		{
			return Len(px, py - h) - rb;
		}
		return a * px + b * py - ra;
	}

	private static float Box(float u, float v, float cx, float cy, float hw, float hh, float r)
	{
		float qx = Math.Abs(u - cx) - hw + r;
		float qy = Math.Abs(v - cy) - hh + r;
		return Len(Math.Max(qx, 0f), Math.Max(qy, 0f)) + Math.Min(Math.Max(qx, qy), 0f) - r;
	}

	/// <summary>Ellipse (close enough for pictograms).</summary>
	private static float Oval(float u, float v, float cx, float cy, float rx, float ry)
	{
		float x = (u - cx) / rx, y = (v - cy) / ry;
		return (Len(x, y) - 1f) * Math.Min(rx, ry);
	}

	private static float Path(float u, float v, float[] p)
	{
		float d = 1f;
		for (int i = 0; i + 3 < p.Length; i += 2)
		{
			d = Math.Min(d, Seg(u, v, p[i], p[i + 1], p[i + 2], p[i + 3]));
		}
		return d;
	}

	/// <summary>Filled closed polygon.</summary>
	private static float Fill(float u, float v, float[] p)
	{
		float d = 1f;
		bool inside = false;
		int n = p.Length / 2;
		for (int i = 0; i < n; i++)
		{
			int j = (i + 1) % n;
			float ax = p[2 * i], ay = p[2 * i + 1], bx = p[2 * j], by = p[2 * j + 1];
			d = Math.Min(d, Seg(u, v, ax, ay, bx, by));
			if ((ay > v) != (by > v) && u < ax + (v - ay) * (bx - ax) / (by - ay))
			{
				inside = !inside;
			}
		}
		return inside ? -d : d;
	}

	private static float Stroke(float d, float w)
	{
		return d - w * 0.5f;
	}

	private static float Outline(float d, float w)
	{
		return Math.Abs(d) - w * 0.5f;
	}

	private static float Cut(float a, float b)
	{
		return Math.Max(a, -b);
	}

	private static float Min(params float[] d)
	{
		float m = d[0];
		for (int i = 1; i < d.Length; i++)
		{
			m = Math.Min(m, d[i]);
		}
		return m;
	}

	/// <summary>Catmull-Rom through the points (n steps per span).</summary>
	private static float[] Smooth(int n, bool closed, params float[] q)
	{
		int m = q.Length / 2;
		List<float> o = new List<float>();
		int spans = closed ? m : m - 1;
		for (int i = 0; i < spans; i++)
		{
			int i0 = closed ? (i - 1 + m) % m : Math.Max(i - 1, 0);
			int i1 = i;
			int i2 = closed ? (i + 1) % m : i + 1;
			int i3 = closed ? (i + 2) % m : Math.Min(i + 2, m - 1);
			for (int s = 0; s < n; s++)
			{
				float t = (float)s / n, t2 = t * t, t3 = t2 * t;
				for (int k = 0; k < 2; k++)
				{
					float p0 = q[i0 * 2 + k], p1 = q[i1 * 2 + k], p2 = q[i2 * 2 + k], p3 = q[i3 * 2 + k];
					o.Add(0.5f * (2f * p1 + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3));
				}
			}
		}
		if (!closed)
		{
			o.Add(q[(m - 1) * 2]);
			o.Add(q[(m - 1) * 2 + 1]);
		}
		return o.ToArray();
	}

	private static float[] Trace(int n, Func<float, float[]> f)
	{
		float[] o = new float[(n + 1) * 2];
		for (int i = 0; i <= n; i++)
		{
			float[] p = f((float)i / n);
			o[2 * i] = p[0];
			o[2 * i + 1] = p[1];
		}
		return o;
	}

	private static float[] Arc(float cx, float cy, float r, float a0, float a1, int n)
	{
		return Trace(n, t =>
		{
			double a = (a0 + (a1 - a0) * t) * Math.PI / 180.0;
			return new float[2] { cx + r * (float)Math.Cos(a), cy + r * (float)Math.Sin(a) };
		});
	}

	private static float[] Wave(float amp, float periods, float decay)
	{
		return Trace(48, t => new float[2] { 0.1f + 0.8f * t, 0.5f + amp * (float)Math.Exp(-decay * t) * (float)Math.Sin(Math.PI * 2.0 * periods * t) });
	}

	/// <summary>Filled triangle arrow head at (x, y) pointing along (dx, dy).</summary>
	private static float Head(float u, float v, float x, float y, float dx, float dy, float size)
	{
		float l = Len(dx, dy);
		dx /= l;
		dy /= l;
		float bx = x - dx * size, by = y - dy * size;
		float nx = -dy * size * 0.75f, ny = dx * size * 0.75f;
		return Fill(u, v, new float[6] { x, y, bx + nx, by + ny, bx - nx, by - ny }) - 0.012f;
	}

	private static float DoubleArrow(float u, float v, float ax, float ay, float bx, float by)
	{
		float dx = bx - ax, dy = by - ay;
		float l = Len(dx, dy);
		float ex = dx / l * 0.15f, ey = dy / l * 0.15f;
		return Min(Cap(u, v, ax + ex, ay + ey, bx - ex, by - ey, 0.045f), Head(u, v, ax, ay, -dx, -dy, 0.2f), Head(u, v, bx, by, dx, dy, 0.2f));
	}

	// ------------------------------------------------------------------
	// Body parts (shared by several glyphs)
	// ------------------------------------------------------------------

	private static readonly float[] TorsoL = Smooth(8, false, 0.2f, 0.97f, 0.24f, 0.74f, 0.31f, 0.52f, 0.25f, 0.26f, 0.3f, 0.03f);

	private static readonly float[] TorsoR = Mirror(TorsoL);

	private static readonly float[] TorsoFill = Join(TorsoL, Reverse(TorsoR));

	private static float[] Mirror(float[] p)
	{
		float[] o = new float[p.Length];
		for (int i = 0; i < p.Length; i += 2)
		{
			o[i] = 1f - p[i];
			o[i + 1] = p[i + 1];
		}
		return o;
	}

	private static float[] Reverse(float[] p)
	{
		float[] o = new float[p.Length];
		int n = p.Length / 2;
		for (int i = 0; i < n; i++)
		{
			o[2 * i] = p[2 * (n - 1 - i)];
			o[2 * i + 1] = p[2 * (n - 1 - i) + 1];
		}
		return o;
	}

	private static float[] Join(float[] a, float[] b)
	{
		float[] o = new float[a.Length + b.Length];
		Array.Copy(a, o, a.Length);
		Array.Copy(b, 0, o, a.Length, b.Length);
		return o;
	}

	private static float Torso(float u, float v)
	{
		return Math.Min(Path(u, v, TorsoL), Path(u, v, TorsoR));
	}

	/// <summary>Hip to knee: a tapered thigh, cut flat at the hip line.</summary>
	private static float ThighPart(float u, float v, float x)
	{
		return Math.Max(Cone(u, v, x, 0.8f, 0.15f, x, 0.5f, 0.085f), v - 0.92f);
	}

	/// <summary>Knee to foot: shin with the calf's bulge at the back, ankle, foot.</summary>
	private static float CalfPart(float u, float v, float x, float foot)
	{
		float side = foot >= 0f ? -1f : 1f;
		return Min(Cone(u, v, x, 0.47f, 0.08f, x, 0.15f, 0.045f), Oval(u, v, x + side * 0.02f, 0.35f, 0.075f, 0.1f), Cap(u, v, x, 0.09f, x + foot, 0.07f, 0.042f));
	}

	private static float UpperArm(float u, float v)
	{
		return Cone(u, v, 0.28f, 0.8f, 0.125f, 0.38f, 0.42f, 0.085f);
	}

	private static float LowerArm(float u, float v)
	{
		return Math.Min(Cone(u, v, 0.38f, 0.42f, 0.08f, 0.74f, 0.35f, 0.055f), Disc(u, v, 0.84f, 0.38f, 0.075f));
	}

	private static float Hand(float u, float v)
	{
		return Min(Box(u, v, 0.52f, 0.32f, 0.17f, 0.16f, 0.07f), Cap(u, v, 0.39f, 0.48f, 0.39f, 0.74f, 0.05f), Cap(u, v, 0.49f, 0.5f, 0.49f, 0.86f, 0.05f), Cap(u, v, 0.59f, 0.5f, 0.59f, 0.82f, 0.05f), Cap(u, v, 0.68f, 0.46f, 0.68f, 0.68f, 0.045f), Cap(u, v, 0.37f, 0.3f, 0.2f, 0.5f, 0.05f));
	}

	private static float Skirt(float u, float v)
	{
		float body = Min(Box(u, v, 0.5f, 0.82f, 0.18f, 0.06f, 0.03f), Fill(u, v, SkirtPts));
		return Cut(Cut(body, Cap(u, v, 0.45f, 0.7f, 0.37f, 0.12f, 0.018f)), Cap(u, v, 0.55f, 0.7f, 0.63f, 0.12f, 0.018f));
	}

	private static readonly float[] SkirtPts = Join(new float[4] { 0.33f, 0.76f, 0.67f, 0.76f }, Smooth(4, false, 0.88f, 0.14f, 0.76f, 0.18f, 0.63f, 0.13f, 0.5f, 0.18f, 0.37f, 0.13f, 0.24f, 0.18f, 0.12f, 0.14f));

	private static float FaceOval(float u, float v)
	{
		return Oval(u, v, 0.5f, 0.5f, 0.33f, 0.42f);
	}

	private static readonly float[] Collar = Smooth(6, false, 0.08f, 0.9f, 0.3f, 0.79f, 0.5f, 0.76f, 0.7f, 0.79f, 0.92f, 0.9f);

	private static readonly float[] Strand1 = Trace(30, t => new float[2] { 0.28f + 0.06f * (float)Math.Sin(t * 6.0), 0.9f - 0.78f * t });

	private static readonly float[] Strand2 = Trace(30, t => new float[2] { 0.5f + 0.06f * (float)Math.Sin(t * 6.0 + 1.2), 0.94f - 0.86f * t });

	private static readonly float[] Strand3 = Trace(30, t => new float[2] { 0.72f + 0.06f * (float)Math.Sin(t * 6.0 + 2.4), 0.9f - 0.78f * t });

	private static readonly float[] EarOuter = Smooth(6, false, 0.42f, 0.82f, 0.62f, 0.88f, 0.77f, 0.72f, 0.74f, 0.5f, 0.62f, 0.34f, 0.58f, 0.18f, 0.45f, 0.12f);

	private static readonly float[] EarInner = Smooth(6, false, 0.5f, 0.68f, 0.62f, 0.7f, 0.63f, 0.54f, 0.54f, 0.46f);

	private static readonly float[] HeadSide = Smooth(6, false, 0.34f, 0.96f, 0.27f, 0.62f, 0.3f, 0.3f, 0.36f, 0.04f);

	private static readonly float[] NosePts = Smooth(6, false, 0.47f, 0.88f, 0.45f, 0.55f, 0.33f, 0.36f, 0.41f, 0.27f, 0.5f, 0.32f, 0.59f, 0.27f, 0.67f, 0.36f);

	private static readonly float[] BrowL = Smooth(6, false, 0.14f, 0.5f, 0.27f, 0.6f, 0.42f, 0.58f);

	private static readonly float[] BrowR = Mirror(BrowL);

	private static readonly float[] Bolt = new float[12] { 0.58f, 0.94f, 0.22f, 0.44f, 0.46f, 0.44f, 0.4f, 0.06f, 0.78f, 0.58f, 0.53f, 0.58f };

	private static readonly float[] PussyL = Smooth(6, false, 0.12f, 0.74f, 0.3f, 0.44f, 0.44f, 0.16f);

	private static readonly float[] PussyR = Mirror(PussyL);

	private static readonly float[] Level1Pts = Wave(0.07f, 1.5f, 0f);

	private static readonly float[] Level2Pts = Wave(0.15f, 1.5f, 0f);

	private static readonly float[] Level3Pts = Wave(0.26f, 1.5f, 0f);

	private static readonly float[] WobblePts = Wave(0.3f, 3f, 2.6f);

	private static readonly float[] SpeedArc = Arc(0.5f, 0.4f, 0.33f, 0f, 180f, 30);

	private static readonly float[] ResetArc = Arc(0.5f, 0.5f, 0.28f, 60f, 330f, 36);

	private static readonly float[] PowerArc = Arc(0.5f, 0.46f, 0.3f, 125f, 415f, 40);

	private static readonly float[] ChevronPts = new float[6] { 0.38f, 0.22f, 0.66f, 0.5f, 0.38f, 0.78f };

	private static readonly float[] BackPts = new float[6] { 0.62f, 0.22f, 0.34f, 0.5f, 0.62f, 0.78f };

	private static readonly float[] CheckPts = new float[6] { 0.22f, 0.5f, 0.42f, 0.3f, 0.78f, 0.7f };

	// ------------------------------------------------------------------
	// Glyphs
	// ------------------------------------------------------------------

	/// <summary>Signed distance of glyph g at (u, v); layer 0 = solid part,
	/// layer 1 = context line. Positive = empty.</summary>
	internal static float Sdf(IejGlyph g, int layer, float u, float v)
	{
		if (layer == 1)
		{
			return Context(g, u, v);
		}
		switch (g)
		{
		case IejGlyph.Breast:
			return Cut(Cut(Math.Min(Disc(u, v, 0.31f, 0.44f, 0.19f), Disc(u, v, 0.69f, 0.44f, 0.19f)), Disc(u, v, 0.34f, 0.39f, 0.045f)), Disc(u, v, 0.66f, 0.39f, 0.045f));
		case IejGlyph.Butt:
			return Cut(Min(Disc(u, v, 0.35f, 0.42f, 0.21f), Disc(u, v, 0.65f, 0.42f, 0.21f), Box(u, v, 0.5f, 0.6f, 0.31f, 0.16f, 0.1f)), Cap(u, v, 0.5f, 0.56f, 0.5f, 0.2f, 0.028f));
		case IejGlyph.Belly:
			return Cut(Oval(u, v, 0.5f, 0.44f, 0.15f, 0.16f), Cap(u, v, 0.5f, 0.48f, 0.5f, 0.42f, 0.028f));
		case IejGlyph.Pelvis:
			return Box(u, v, 0.5f, 0.24f, 0.24f, 0.09f, 0.07f);
		case IejGlyph.Back:
			return Min(Box(u, v, 0.5f, 0.84f, 0.07f, 0.05f, 0.03f), Box(u, v, 0.5f, 0.68f, 0.07f, 0.05f, 0.03f), Box(u, v, 0.5f, 0.52f, 0.07f, 0.05f, 0.03f), Box(u, v, 0.5f, 0.36f, 0.07f, 0.05f, 0.03f), Box(u, v, 0.5f, 0.2f, 0.07f, 0.05f, 0.03f));
		case IejGlyph.Pussy:
			return Oval(u, v, 0.5f, 0.26f, 0.055f, 0.11f);
		case IejGlyph.Neck:
			return Box(u, v, 0.5f, 0.44f, 0.1f, 0.18f, 0.04f);
		case IejGlyph.Thigh:
			return ThighPart(u, v, 0.5f);
		case IejGlyph.Calf:
			return CalfPart(u, v, 0.5f, 0.2f);
		case IejGlyph.Hips:
			return Disc(u, v, 0.5f, 0.84f, 0.12f);
		case IejGlyph.Knee:
			return Disc(u, v, 0.5f, 0.48f, 0.1f);
		case IejGlyph.Biceps:
			return UpperArm(u, v);
		case IejGlyph.Forearm:
			return LowerArm(u, v);
		case IejGlyph.Shoulder:
			return Disc(u, v, 0.28f, 0.8f, 0.13f);
		case IejGlyph.Elbow:
			return Disc(u, v, 0.38f, 0.42f, 0.1f);
		case IejGlyph.Fingers:
			return Hand(u, v);
		case IejGlyph.Brows:
			return Stroke(Math.Min(Path(u, v, BrowL), Path(u, v, BrowR)), 0.11f);
		case IejGlyph.Eyes:
		{
			float lens = Math.Max(Disc(u, v, 0.5f, 0.32f, 0.36f), Disc(u, v, 0.5f, 0.68f, 0.36f));
			return Math.Min(Cut(lens, Disc(u, v, 0.5f, 0.5f, 0.15f)), Disc(u, v, 0.5f, 0.5f, 0.09f));
		}
		case IejGlyph.Pupil:
			return Math.Min(Outline(Disc(u, v, 0.5f, 0.5f, 0.33f), 0.08f), Disc(u, v, 0.5f, 0.5f, 0.17f));
		case IejGlyph.Nose:
			return Stroke(Path(u, v, NosePts), 0.1f);
		case IejGlyph.Cheek:
			return Math.Min(Disc(u, v, 0.31f, 0.38f, 0.1f), Disc(u, v, 0.69f, 0.38f, 0.1f));
		case IejGlyph.Mouth:
			return Cut(Math.Max(Disc(u, v, 0.5f, 0.66f, 0.36f), v - 0.6f), Oval(u, v, 0.5f, 0.6f, 0.2f, 0.05f));
		case IejGlyph.Lips:
		{
			float upper = Math.Max(Math.Min(Oval(u, v, 0.37f, 0.54f, 0.17f, 0.11f), Oval(u, v, 0.63f, 0.54f, 0.17f, 0.11f)), 0.5f - v);
			float lower = Math.Max(Oval(u, v, 0.5f, 0.47f, 0.31f, 0.15f), v - 0.465f);
			return Math.Min(Math.Max(upper, Oval(u, v, 0.5f, 0.47f, 0.33f, 0.2f)), lower);
		}
		case IejGlyph.Chin:
			return Math.Max(FaceOval(u, v), v - 0.26f);
		case IejGlyph.Ears:
			return Math.Min(Stroke(Path(u, v, EarOuter), 0.11f), Stroke(Path(u, v, EarInner), 0.08f));
		case IejGlyph.Hair:
			return Stroke(Min(Path(u, v, Strand1), Path(u, v, Strand2), Path(u, v, Strand3)), 0.1f);
		case IejGlyph.Clothes:
		case IejGlyph.Skirt:
		case IejGlyph.AreaOther:
			return Skirt(u, v);
		case IejGlyph.AreaHead:
			return Min(Disc(u, v, 0.5f, 0.64f, 0.22f), Math.Max(Box(u, v, 0.5f, 0.12f, 0.38f, 0.2f, 0.18f), v - 0.3f));
		case IejGlyph.AreaFace:
			return Cut(Cut(Cut(Disc(u, v, 0.5f, 0.5f, 0.4f), Disc(u, v, 0.36f, 0.58f, 0.055f)), Disc(u, v, 0.64f, 0.58f, 0.055f)), Stroke(Path(u, v, Arc(0.5f, 0.46f, 0.18f, 200f, 340f, 12)), 0.07f));
		case IejGlyph.AreaTorso:
			return Fill(u, v, TorsoFill);
		case IejGlyph.AreaArms:
			return Math.Min(UpperArm(u, v), LowerArm(u, v));
		case IejGlyph.AreaLegs:
			return Min(ThighPart(u, v, 0.34f), CalfPart(u, v, 0.34f, -0.16f), ThighPart(u, v, 0.66f), CalfPart(u, v, 0.66f, 0.16f));
		case IejGlyph.Close:
			return Math.Min(Cap(u, v, 0.27f, 0.27f, 0.73f, 0.73f, 0.055f), Cap(u, v, 0.73f, 0.27f, 0.27f, 0.73f, 0.055f));
		case IejGlyph.ArrowBack:
			return Stroke(Path(u, v, BackPts), 0.12f);
		case IejGlyph.Chevron:
			return Stroke(Path(u, v, ChevronPts), 0.12f);
		case IejGlyph.Gear:
		{
			float d = Disc(u, v, 0.5f, 0.5f, 0.27f);
			for (int i = 0; i < 8; i++)
			{
				double a = i * Math.PI / 4.0;
				float c = (float)Math.Cos(a), s = (float)Math.Sin(a);
				float x = u - 0.5f, y = v - 0.5f;
				d = Math.Min(d, Box(x * c + y * s, -x * s + y * c, 0.32f, 0f, 0.09f, 0.075f, 0.03f));
			}
			return Cut(d, Disc(u, v, 0.5f, 0.5f, 0.12f));
		}
		case IejGlyph.Reset:
			return Math.Min(Stroke(Path(u, v, ResetArc), 0.1f), Head(u, v, 0.66f, 0.73f, -0.9f, 0.45f, 0.2f));
		case IejGlyph.Power:
			return Math.Min(Stroke(Path(u, v, PowerArc), 0.1f), Cap(u, v, 0.5f, 0.5f, 0.5f, 0.88f, 0.055f));
		case IejGlyph.Check:
			return Stroke(Path(u, v, CheckPts), 0.13f);
		case IejGlyph.Strength:
			return Fill(u, v, Bolt) - 0.01f;
		case IejGlyph.Level1:
			return Stroke(Path(u, v, Level1Pts), 0.1f);
		case IejGlyph.Level2:
			return Stroke(Path(u, v, Level2Pts), 0.1f);
		case IejGlyph.Level3:
			return Stroke(Path(u, v, Level3Pts), 0.1f);
		case IejGlyph.Mesh:
		{
			float d = 1f;
			float[] c3 = new float[3] { 0.2f, 0.5f, 0.8f };
			for (int i = 0; i < 3; i++)
			{
				d = Math.Min(d, Seg(u, v, 0.2f, c3[i], 0.8f, c3[i]));
				d = Math.Min(d, Seg(u, v, c3[i], 0.2f, c3[i], 0.8f));
			}
			d = Math.Min(d, Math.Min(Seg(u, v, 0.2f, 0.5f, 0.5f, 0.8f), Seg(u, v, 0.2f, 0.2f, 0.8f, 0.8f)));
			d = Math.Min(d, Seg(u, v, 0.5f, 0.2f, 0.8f, 0.5f));
			float n = 1f;
			for (int i = 0; i < 3; i++)
			{
				for (int j = 0; j < 3; j++)
				{
					n = Math.Min(n, Disc(u, v, c3[i], c3[j], 0.075f));
				}
			}
			return Math.Min(Stroke(d, 0.06f), n);
		}
		case IejGlyph.Bone:
		{
			const float k = 0.7071f;
			float ax = 0.3f, ay = 0.3f, bx = 0.7f, by = 0.7f;
			float nx = -k * 0.07f, ny = k * 0.07f;
			float ex = k * 0.05f, ey = k * 0.05f;
			return Min(Cap(u, v, ax, ay, bx, by, 0.065f), Disc(u, v, ax - ex + nx, ay - ey + ny, 0.085f), Disc(u, v, ax - ex - nx, ay - ey - ny, 0.085f), Disc(u, v, bx + ex + nx, by + ey + ny, 0.085f), Disc(u, v, bx + ex - nx, by + ey - ny, 0.085f));
		}
		case IejGlyph.Speed:
			return Min(Stroke(Path(u, v, SpeedArc), 0.09f), Cap(u, v, 0.5f, 0.4f, 0.71f, 0.62f, 0.05f), Disc(u, v, 0.5f, 0.4f, 0.08f));
		case IejGlyph.Wobble:
			return Stroke(Path(u, v, WobblePts), 0.09f);
		case IejGlyph.UpDown:
			return DoubleArrow(u, v, 0.5f, 0.1f, 0.5f, 0.9f);
		case IejGlyph.Side:
			return DoubleArrow(u, v, 0.1f, 0.5f, 0.9f, 0.5f);
		case IejGlyph.FrontBack:
			return DoubleArrow(u, v, 0.16f, 0.16f, 0.84f, 0.84f);
		case IejGlyph.Soft:
		{
			float drop = Math.Min(Disc(u, v, 0.5f, 0.38f, 0.24f), Fill(u, v, new float[6] { 0.5f, 0.92f, 0.29f, 0.48f, 0.71f, 0.48f }));
			return drop;
		}
		case IejGlyph.OnePiece:
			return Min(Cap(u, v, 0.18f, 0.5f, 0.82f, 0.5f, 0.05f), Disc(u, v, 0.18f, 0.5f, 0.11f), Disc(u, v, 0.5f, 0.5f, 0.11f), Disc(u, v, 0.82f, 0.5f, 0.11f));
		case IejGlyph.Gravity:
			return Min(Cap(u, v, 0.5f, 0.9f, 0.5f, 0.42f, 0.05f), Head(u, v, 0.5f, 0.24f, 0f, -1f, 0.24f), Cap(u, v, 0.16f, 0.1f, 0.84f, 0.1f, 0.045f));
		case IejGlyph.Landing:
			return Min(Disc(u, v, 0.5f, 0.6f, 0.17f), Cap(u, v, 0.14f, 0.16f, 0.86f, 0.16f, 0.045f), Cap(u, v, 0.2f, 0.32f, 0.12f, 0.4f, 0.035f), Cap(u, v, 0.8f, 0.32f, 0.88f, 0.4f, 0.035f));
		case IejGlyph.Pulse:
			return Math.Min(Disc(u, v, 0.5f, 0.5f, 0.13f), Outline(Disc(u, v, 0.5f, 0.5f, 0.32f), 0.08f));
		case IejGlyph.Squash:
			return Min(Oval(u, v, 0.5f, 0.5f, 0.34f, 0.15f), Head(u, v, 0.5f, 0.68f, 0f, -1f, 0.16f), Head(u, v, 0.5f, 0.32f, 0f, 1f, 0.16f));
		case IejGlyph.Contact:
			return Hand(u, v);
		case IejGlyph.OwnHands:
			return Math.Min(Hand(u, v), Cap(u, v, 0.12f, 0.08f, 0.88f, 0.08f, 0.04f));
		case IejGlyph.Bracelet:
			return Math.Min(Stroke(Math.Abs(Oval(u, v, 0.5f, 0.46f, 0.32f, 0.16f)), 0.09f), Disc(u, v, 0.5f, 0.3f, 0.09f));
		case IejGlyph.Ik:
			return Min(Outline(Disc(u, v, 0.5f, 0.5f, 0.27f), 0.08f), Disc(u, v, 0.5f, 0.5f, 0.08f), Cap(u, v, 0.5f, 0.06f, 0.5f, 0.2f, 0.04f), Cap(u, v, 0.5f, 0.8f, 0.5f, 0.94f, 0.04f), Cap(u, v, 0.06f, 0.5f, 0.2f, 0.5f, 0.04f), Cap(u, v, 0.8f, 0.5f, 0.94f, 0.5f, 0.04f));
		case IejGlyph.Window:
			return Math.Min(Outline(Box(u, v, 0.5f, 0.5f, 0.38f, 0.32f, 0.08f), 0.08f), Box(u, v, 0.5f, 0.74f, 0.38f, 0.08f, 0.06f));
		case IejGlyph.Gauge:
			return Min(Box(u, v, 0.24f, 0.26f, 0.07f, 0.12f, 0.03f), Box(u, v, 0.5f, 0.38f, 0.07f, 0.24f, 0.03f), Box(u, v, 0.76f, 0.5f, 0.07f, 0.36f, 0.03f));
		case IejGlyph.Wrench:
		{
			float jaw = Cut(Disc(u, v, 0.68f, 0.68f, 0.2f), Math.Min(Disc(u, v, 0.68f, 0.68f, 0.09f), Box(u, v, 0.8f, 0.8f, 0.09f, 0.09f, 0f)));
			return Math.Min(jaw, Cap(u, v, 0.2f, 0.2f, 0.58f, 0.58f, 0.075f));
		}
		case IejGlyph.People:
			return Min(Disc(u, v, 0.34f, 0.66f, 0.13f), Math.Max(Box(u, v, 0.34f, 0.24f, 0.22f, 0.18f, 0.12f), v - 0.42f), Disc(u, v, 0.7f, 0.62f, 0.11f), Math.Max(Box(u, v, 0.72f, 0.22f, 0.18f, 0.16f, 0.1f), v - 0.38f));
		case IejGlyph.Pause:
			return Math.Min(Cap(u, v, 0.36f, 0.24f, 0.36f, 0.76f, 0.075f), Cap(u, v, 0.64f, 0.24f, 0.64f, 0.76f, 0.075f));
		default:
			return 1f;
		}
	}

	private static float Context(IejGlyph g, float u, float v)
	{
		switch (g)
		{
		case IejGlyph.Breast:
			return Stroke(Path(u, v, Collar), Line);
		case IejGlyph.Butt:
			return Stroke(Math.Min(Seg(u, v, 0.3f, 0.18f, 0.32f, 0.02f), Seg(u, v, 0.7f, 0.18f, 0.68f, 0.02f)), Line);
		case IejGlyph.Belly:
		case IejGlyph.Pelvis:
		case IejGlyph.Back:
			return Stroke(Torso(u, v), Line);
		case IejGlyph.Pussy:
			return Stroke(Min(Path(u, v, PussyL), Path(u, v, PussyR), Seg(u, v, 0.12f, 0.74f, 0.88f, 0.74f)), Line);
		case IejGlyph.Neck:
			return Stroke(Min(Math.Abs(Disc(u, v, 0.5f, 0.8f, 0.16f)), Seg(u, v, 0.06f, 0.1f, 0.4f, 0.26f), Seg(u, v, 0.94f, 0.1f, 0.6f, 0.26f)), Line);
		case IejGlyph.Thigh:
			return Outline(CalfPart(u, v, 0.5f, 0.2f), Line);
		case IejGlyph.Calf:
			return Outline(ThighPart(u, v, 0.5f), Line);
		case IejGlyph.Hips:
		case IejGlyph.Knee:
			return Outline(Math.Min(ThighPart(u, v, 0.5f), CalfPart(u, v, 0.5f, 0.2f)), Line);
		case IejGlyph.Biceps:
			return Outline(LowerArm(u, v), Line);
		case IejGlyph.Forearm:
			return Outline(UpperArm(u, v), Line);
		case IejGlyph.Shoulder:
		case IejGlyph.Elbow:
			return Outline(Math.Min(UpperArm(u, v), LowerArm(u, v)), Line);
		case IejGlyph.Brows:
			return Math.Min(Disc(u, v, 0.3f, 0.32f, 0.06f), Disc(u, v, 0.7f, 0.32f, 0.06f));
		case IejGlyph.Cheek:
		case IejGlyph.Chin:
			return Outline(FaceOval(u, v), Line);
		case IejGlyph.Ears:
			return Stroke(Path(u, v, HeadSide), Line);
		default:
			return 1f;
		}
	}
}
