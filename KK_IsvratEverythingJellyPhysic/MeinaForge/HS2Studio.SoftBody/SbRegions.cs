using System;
using System.Collections.Generic;
using UnityEngine;

namespace HS2Studio.SoftBody;

internal static class SbRegions
{
	private static readonly Dictionary<string, object> NaturalButt;

	private static readonly Dictionary<string, object> NaturalThigh;

	internal static readonly bool[] Volumes;

	internal static readonly Func<SbGroupSettings>[] Defaults;

	private static Dictionary<string, object> NaturalValues(params object[] pairs)
	{
		Dictionary<string, object> dictionary = new Dictionary<string, object>(StringComparer.Ordinal);
		for (int i = 0; i < pairs.Length; i += 2)
		{
			dictionary.Add("p." + (string)pairs[i], pairs[i + 1]);
		}
		return dictionary;
	}

	internal static SbGroupSettings LowerDefaults(bool thigh)
	{
		SbGroupSettings sbGroupSettings = SbGroupSettings.CreateDefaults(breast: true);
		sbGroupSettings.Enabled = false;
		ApplyLowerDefaults(sbGroupSettings, thigh);
		return sbGroupSettings;
	}

	internal static void ApplyLowerDefaults(SbGroupSettings g, bool thigh)
	{
		SbPresetSettings.Apply(thigh ? NaturalThigh : NaturalButt, g);
	}

	internal static SbLowerParams LowerParams(SbGroupSettings g)
	{
		if (g == null)
		{
			return default(SbLowerParams);
		}
		SbLowerParams result = default(SbLowerParams);
		result.Enabled = g.Active;
		result.Follow = Mathf.Clamp(g.TissueFollow, 0f, 100f);
		result.Speed = Mathf.Clamp(g.TissueSpeed, -1f, 1f);
		result.Amount = Mathf.Clamp(g.TissueAmount, 0f, 5f);
		result.Impact = Mathf.Clamp(g.TissueImpact, 0f, 3f);
		result.Bounce = Mathf.Clamp01(g.Bounce);
		result.Brace = Mathf.Clamp(g.TissueBrace, 0f, 100f);
		result.Smooth = Mathf.Clamp(g.TissueSmooth, 0f, 100f);
		result.Gravity = 0.5f;
		result.Tone = 1f;
		result.Vertical = Mathf.Clamp(g.TissueVertical, 0f, 100f);
		result.Lateral = Mathf.Clamp(g.TissueLateral, 0f, 100f);
		result.Forward = Mathf.Clamp(g.TissueForward, 0f, 100f);
		result.Softness = Mathf.Clamp(g.TissueSoftness, 0f, 100f);
		result.Style = SbStyle.Clamp(g.Style);
		result.Inward = (g.Inward >= 0f) ? Mathf.Clamp01(g.Inward) : SbStyle.ButtInward(g.Style);
		result.Reach = Mathf.Clamp(g.Reach, 0.3f, 3f);
		result.Mobility = Mathf.Clamp(g.TissueMobility, 0f, 100f);
		result.Depth = Mathf.Clamp(g.TissueDepth, 0f, 100f);
		result.Visco = 50f;
		result.Aniso = Mathf.Clamp(g.TissueAniso, 0f, 100f);
		result.A0 = g.LowerMapA0;
		result.A1 = g.LowerMapA1;
		result.A2 = g.LowerMapA2;
		result.B0 = g.LowerMapB0;
		result.B1 = g.LowerMapB1;
		result.B2 = g.LowerMapB2;
		result.B3 = g.LowerMapB3;
		result.MidPos = Mathf.Clamp(g.LowerMapMiddle, 30.000002f, 66f) / 100f;
		return result;
	}

	static SbRegions()
	{
		NaturalButt = NaturalValues("Bounce", 0.44464284f, "Contour Enabled", false, "Crease Relaxation", 100f, "Directional Support", 21.428572f, "Fiber Support", 35f, "Following Middle", 1.3892857f, "Following Outer", 1.5607142f, "Following Quarter", 1.0892857f, "Following Root", 0.8964286f, "Following Tip", 1.6785715f, "Forward Compliance", 32.876713f, "Horizontal Compliance", 83.0137f, "Inertia Transfer", 1f, "Internal Contrast", 60f, "Internal Mobility", 91.23288f, "Joint Mass Offset", 2.8657534f, "Large Motion Damping", 2.0876713f, "Local Viscoelasticity", 39.863014f, "Lower Deep Follow", 0.38f, "Lower Map A0", 0.83364195f, "Lower Map A1", 1.241858f, "Lower Map A2", 0.94934237f, "Lower Map B0", 1.1687772f, "Lower Map B1", 1.4768261f, "Lower Map B2", 0.8122524f, "Lower Map B3", 1f, "Lower Map Middle", 48f, "Lower Model", 1f, "Lower Tone", 1.6821918f, "Material Variation", 46.43836f, "Motion Amount", 2.431507f, "Motion Middle", 1.2857143f, "Motion Outer", 1.5142857f, "Motion Profile Enabled", true, "Motion Quarter", 1.2f, "Motion Root", 0.7f, "Motion Tip", 1.1428572f, "Pose Gravity Back", 0.56023806f, "Pose Gravity Forward", 1.0109589f, "Pose Gravity Inverted", 0f, "Pose Gravity Side", 1.0027397f, "Pose Gravity Upright", 2f, "Quickness Offset", 0.64931506f, "Rebound Amount", 0.6f, "Rebound Middle", 69f / 70f, "Rebound Outer", 1.1785715f, "Rebound Profile Enabled", true, "Rebound Quarter", 0.8464286f, "Rebound Root", 24f / 35f, "Rebound Tip", 1.2321428f, "Recoil Loss", 0.5f, "Response Sharpness", 56.027393f, "Root Firmness", 0.68630135f, "Softness (Joint Physics)", 74.520546f, "Squash", 0.34761906f, "Stretch", 1.347619f, "Surface Softness Ratio", 3f, "Sway", 53f / 105f, "Tip Lag", 0.4f, "Tip Rounding", 100f, "Tip Rounding Width", 45f, "Tissue Amount", 0.90146744f, "Tissue Anisotropy", 50f, "Tissue Bracing", 33.57143f, "Tissue Depth", 69.601685f, "Tissue Follow", 54.71698f, "Tissue Forward", 70.440254f, "Tissue Impact", 81f / 140f, "Tissue Lateral", 80.17857f, "Tissue Mobility", 60.714287f, "Tissue Smoothness", 34.80084f, "Tissue Softness", 45.283016f, "Tissue Speed", -0.29979038f, "Tissue Vertical", 75.052414f, "Tissue Viscosity", 71.42857f, "Vertical Compliance", 39.178085f);
		NaturalThigh = NaturalValues("Bounce", 0.6017857f, "Contour Enabled", true, "Crease Relaxation", 30f, "Directional Support", 21.428572f, "Fiber Support", 35f, "Following Middle", 1.2928572f, "Following Outer", 1.3678571f, "Following Quarter", 1.1321429f, "Following Root", 1f, "Following Tip", 1.3464285f, "Forward Compliance", 45.068497f, "Horizontal Compliance", 79.04109f, "Inertia Transfer", 1.8167807f, "Internal Contrast", 60f, "Internal Mobility", 100f, "Joint Mass Offset", 1.9945207f, "Large Motion Damping", 0.8260274f, "Local Viscoelasticity", 30f, "Lower Deep Follow", 0.21917808f, "Lower Map A0", 1.04f, "Lower Map A1", 1.2662824f, "Lower Map A2", 0.779347f, "Lower Map B0", 1.094006f, "Lower Map B1", 0.91875607f, "Lower Map B2", 1.2660294f, "Lower Map B3", 1.1775765f, "Lower Map Middle", 48f, "Lower Model", 1f, "Lower Tone", 1.1972603f, "Material Variation", 63.28767f, "Motion Amount", 2.5f, "Motion Middle", 32f / 35f, "Motion Outer", 0.5714286f, "Motion Profile Enabled", true, "Motion Quarter", 1.1f, "Motion Root", 1.3285714f, "Motion Tip", 12f / 35f, "Pose Gravity Back", 0.56023806f, "Pose Gravity Forward", 1.0109589f, "Pose Gravity Inverted", 0f, "Pose Gravity Side", 1.0027397f, "Pose Gravity Upright", 2.8027399f, "Quickness Offset", 0.8356164f, "Rebound Amount", 0.9506849f, "Rebound Middle", 117f / 140f, "Rebound Outer", 123f / 140f, "Rebound Profile Enabled", true, "Rebound Quarter", 93f / 140f, "Rebound Root", 0.375f, "Rebound Tip", 27f / 35f, "Recoil Loss", 0.5f, "Response Sharpness", 35.479454f, "Root Firmness", 0.7547945f, "Softness (Joint Physics)", 85.61643f, "Squash", 0.34761906f, "Stretch", 1.347619f, "Surface Softness Ratio", 3f, "Sway", 53f / 105f, "Tip Lag", 0.4f, "Tip Rounding", 55f, "Tip Rounding Width", 45f, "Tissue Amount", 0.7680632f, "Tissue Anisotropy", 50f, "Tissue Bracing", 29.464287f, "Tissue Depth", 95f, "Tissue Follow", 54.642857f, "Tissue Forward", 65.35714f, "Tissue Impact", 1.9017856f, "Tissue Lateral", 80.178566f, "Tissue Mobility", 50.151512f, "Tissue Smoothness", 25.357145f, "Tissue Softness", 70.53572f, "Tissue Speed", 0.1535714f, "Tissue Vertical", 70.35715f, "Tissue Viscosity", 71.42857f, "Vertical Compliance", 27.397259f);
		string[] names = new string[2] { "胸", "尻" };
		bool[] volumes = new bool[2] { true, false };
		Func<SbGroupSettings>[] defaults = new Func<SbGroupSettings>[2]
		{
			() => SbGroupSettings.CreateDefaults(breast: true),
			() => new SbGroupSettings()
		};
		Extend(ref names, ref volumes, ref defaults);
		Volumes = volumes;
		Defaults = defaults;
	}

	private static void Extend(ref string[] names, ref bool[] volumes, ref Func<SbGroupSettings>[] defaults)
	{
		names = new string[6] { "胸", "尻", "太もも", "Calves", "Upper arms", "Forearms" };
		volumes = new bool[6] { true, true, true, true, true, true };
		defaults = new Func<SbGroupSettings>[6]
		{
			() => SbGroupSettings.CreateDefaults(breast: true),
			() => LowerDefaults(thigh: false),
			() => LowerDefaults(thigh: true),
			() => LowerDefaults(thigh: true),
			() => LowerDefaults(thigh: true),
			() => LowerDefaults(thigh: true)
		};
	}

	internal static SbGroupSettings Create(int region)
	{
		return Defaults[region]();
	}

	/// <summary>1.0.15: the tissue map of thighs, calves and arms nearly
	/// even - a little softer in the middle of the length, the same all
	/// round. The old map (1.27 in the middle times 1.27 on one side of the
	/// ring) put 1.6x the motion into one spot: on an up-down move the thigh
	/// swelled into a small ball in its middle, on one side.</summary>
	private static void EvenLimbMap(SbGroupSettings g)
	{
		g.LowerMapA0 = 1f;
		g.LowerMapA1 = 1.1f;
		g.LowerMapA2 = 1f;
		g.LowerMapB0 = 1f;
		g.LowerMapB1 = 1f;
		g.LowerMapB2 = 1f;
		g.LowerMapB3 = 1f;
		g.LowerMapMiddle = 50f;
	}

	/// <summary>A limb part saved with the old map as it came (the window
	/// has no map sliders, so it was never tuned) gets the even one.</summary>
	internal static bool UpgradeLimbMap(SbGroupSettings g)
	{
		if (g == null || !Near(g.LowerMapA0, 1.04f) || !Near(g.LowerMapA1, 1.2662824f) || !Near(g.LowerMapB0, 1.094006f) || !Near(g.LowerMapB1, 0.91875607f) || !Near(g.LowerMapB2, 1.2660294f) || !Near(g.LowerMapB3, 1.1775765f))
		{
			return false;
		}
		EvenLimbMap(g);
		return true;
	}

	private static bool Near(float a, float b)
	{
		return Math.Abs(a - b) < 0.002f;
	}

	/// <summary>A part in a physics style (SbStyle): 1.0.15 the standard,
	/// plus the style's own tissue character and amplitude.</summary>
	internal static SbGroupSettings StylePreset(int region, int style)
	{
		style = SbStyle.Clamp(style);
		SbGroupSettings g = Level(region, StandardLevel);
		g.Style = style;
		if (style == SbStyle.Soft)
		{
			Soft(g, region);
		}
		else if (style == SbStyle.Realistic)
		{
			Realistic(g, region);
		}
		else if (region == 0)
		{
			StandardBreast(g);
		}
		// The breast volume takes its amplitude from its drive
		// (SbStyle.BreastDrive); the lattice's motion grows about as its
		// amount^0.65, so the amount gets the matching power.
		if (region != 0 && style != SbStyle.Standard)
		{
			g.TissueAmount = Mathf.Clamp(g.TissueAmount * Mathf.Pow(SbStyle.Amplitude(style, breast: false), 1f / 0.65f), 0f, 5f);
		}
		return g;
	}

	/// <summary>Soft. The breast (1.0.16, revision 3): soft, heavy flesh on
	/// a loose root - its motion runs about 0.66x as fast, it follows the body
	/// late, a swing rings out about 1.5x as long, and it changes its shape as
	/// it moves (no shape keeping, more squeeze and sway). Revision 2 had it
	/// about 250x softer than the standard with big swings barely braked: the
	/// breast moved up to 12 cm and could fold into itself and stay there.
	/// Butt and thighs are soft and loose, waves run through them.</summary>
	private static void Soft(SbGroupSettings g, int region)
	{
		if (region == 0)
		{
			g.JointPhysicsSoftness = Mathf.Clamp(g.JointPhysicsSoftness + 10f, 0f, 100f);
			g.QuicknessOffset = Mathf.Clamp(g.QuicknessOffset - 0.3f, -1f, 1f);
			g.Bounce = Mathf.Clamp01(g.Bounce + 0.12f);
			g.LargeMotionDamping = 1.1f;
			g.MassOffset = Mathf.Clamp(g.MassOffset + 0.8f, -2f, 4f);
			g.RootFirmness = 0.5f;
			g.InternalMobility = 100f;
			g.ReboundAmount = Mathf.Clamp(g.ReboundAmount * 1.25f, 0f, 2f);
			g.ResponseSharpness = 50f;
			g.KeepShape = 0f;
			g.ShapeSquash = 1.15f;
			g.ShapeSway = 1.15f;
			return;
		}
		g.TissueSoftness = Mathf.Clamp(g.TissueSoftness + 15f, 0f, 100f);
		g.TissueMobility = Mathf.Clamp(g.TissueMobility + 10f, 0f, 100f);
		g.Bounce = Mathf.Clamp01(g.Bounce - 0.08f);
		g.TissueSmooth = Mathf.Clamp(g.TissueSmooth + 5f, 0f, 100f);
		if (region == 1)
		{
			g.TissueImpact = Mathf.Clamp(g.TissueImpact * 1.1f, 0f, 3f);
			g.Inward = SbStyle.ButtInward(SbStyle.Soft);
		}
	}

	/// <summary>Standard breast (revision 4 - the user: "use Realistic as
	/// Standard"): revision 3's Realistic. The heavy, slow swing of Soft, a
	/// little less of it, in cohesive flesh on a firmer root that moves as one
	/// piece, follows the body a little closer, brakes big swings and keeps
	/// its shape (half the flattening against the chest taken out). 1.2x the
	/// old standard's motion (SbStyle.Amplitude).</summary>
	private static void StandardBreast(SbGroupSettings g)
	{
		g.JointPhysicsSoftness = Mathf.Clamp(g.JointPhysicsSoftness + 4f, 0f, 100f);
		g.QuicknessOffset = Mathf.Clamp(g.QuicknessOffset - 0.2f, -1f, 1f);
		g.Bounce = Mathf.Clamp01(g.Bounce + 0.06f);
		g.LargeMotionDamping = 1.4f;
		g.MassOffset = Mathf.Clamp(g.MassOffset + 0.6f, -2f, 4f);
		g.RootFirmness = 0.7f;
		g.InternalMobility = 55f;
		g.ForwardCompliance = Mathf.Clamp(g.ForwardCompliance - 5f, 0f, 100f);
		g.ReboundAmount = Mathf.Clamp(g.ReboundAmount * 1.1f, 0f, 2f);
		g.ResponseSharpness = 60f;
		g.ContourEnabled = true;
		g.TipRounding = Mathf.Max(g.TipRounding, 70f);
		g.KeepShape = 0.5f;
		g.ShapeSquash = 0.85f;
		g.ShapeSway = 1f;
	}

	/// <summary>Realistic. The breast (revision 4 - the user: "make it
	/// strong, powerful, really realistic, clearly apart from the other
	/// two"): the strongest of the three, about 1.6x the old standard's
	/// motion (Standard 1.2x, Soft 1.4x). Heavy flesh (the most mass) on a
	/// firm root that answers a move at once (sharper response, about 1.3x
	/// the standard's support rate) and swings furthest - big swings are not
	/// braked. It does not keep its shape: it squeezes on the way up and
	/// stretches on the way down (more squeeze and sway than Soft), a wave
	/// runs through its inside, it turns hard at the ends (stronger rebound,
	/// the firm root's fibres harden) - and then it settles in one or two
	/// swings, where Soft rings out long. The butt moves in its cheeks and is
	/// pressed in only a little.</summary>
	private static void Realistic(SbGroupSettings g, int region)
	{
		if (region == 0)
		{
			g.JointPhysicsSoftness = Mathf.Clamp(g.JointPhysicsSoftness + 6f, 0f, 100f);
			g.QuicknessOffset = Mathf.Clamp(g.QuicknessOffset - 0.1f, -1f, 1f);
			g.Bounce = Mathf.Clamp01(g.Bounce - 0.12f);
			g.LargeMotionDamping = 0.5f;
			g.MassOffset = Mathf.Clamp(g.MassOffset + 1.4f, -2f, 4f);
			g.RootFirmness = 0.8f;
			g.InternalMobility = 90f;
			g.ReboundAmount = Mathf.Clamp(g.ReboundAmount * 1.35f, 0f, 2f);
			g.ResponseSharpness = 65f;
			g.ContourEnabled = true;
			g.TipRounding = Mathf.Max(g.TipRounding, 80f);
			g.KeepShape = 0f;
			g.ShapeSquash = 1.4f;
			g.ShapeSway = 1.3f;
			return;
		}
		g.TissueSoftness = Mathf.Clamp(g.TissueSoftness - 12f, 0f, 100f);
		g.TissueSmooth = Mathf.Clamp(g.TissueSmooth + 12f, 0f, 100f);
		g.Bounce = Mathf.Clamp01(g.Bounce - 0.08f);
		if (region == 1)
		{
			g.TissueImpact = Mathf.Clamp(g.TissueImpact * 0.9f, 0f, 3f);
			g.Inward = SbStyle.ButtInward(SbStyle.Realistic);
		}
	}

	/// <summary>
	/// A mesh part at one of the built-in levels. 1.14 moved every level up one
	/// step at the user's request ("more jiggle"):
	///   0 Little = SoftBody's own standard (the old Some), +20 %,
	///   1 Some   = the old Many,
	///   2 Many   = a new step above it - the standard since 1.0.7
	///              (StandardLevel; the window has no presets any more).
	/// Forward/back is the direction bodies move in most (steps, thrusts) and
	/// the one the lattice over-throws: from the side a strong thigh swung and
	/// faceted. So the strong levels add motion but keep forward/back much
	/// stiffer than sideways and up/down, and never soften the coupling between
	/// neighbouring nodes - soft coupling lets them part ways, which shows as
	/// triangles at the slightest move.
	/// </summary>
	internal static SbGroupSettings Level(int region, int level)
	{
		SbGroupSettings g = Create(region);
		// 1.0.3: Some +20 %, Many +50 % on the mesh too. The mesh's motion does
		// not grow in step with its amount: the lattice's about as amount^0.65
		// (2x amount gave 1.4-1.7x on a run), the breast volume about as
		// amount^1.25 (x0.75 gave -30 %) - so the amounts get the powers that
		// give those shares of motion.
		float latticeAmount = LevelAmountFactor(1, level);
		float volumeAmount = LevelAmountFactor(0, level);
		// 1.15.3: the levels moved down one step - Little is the former Some,
		// Some the former Many, Many the same settings with 30 % more motion.
		// 1.15.5: x2.5 - the mesh's motion grows slower than its amount (x1.3
		// gave +12..17 %), and Many should be about 1.5x Some.
		// 1.0.7: not for the breast - its Many was ~3x Some, far past what the
		// user accepted (0.81 drive "flew around"); now that Many is the
		// standard, the breast's Many is its Some +25 % (LevelAmountFactor).
		float more = (level >= 2 && region != 0) ? 2.5f : 1f;
		level = (level <= 0) ? 1 : 2;
		bool some = level == 1;
		bool most = level >= 2;
		// Every level, Little included, moves 20 % more than the step it
		// came from (user request after the shift: "everything +20 %").
		const float boost = 1.2f;
		if (region == 0)
		{
			// Breasts: the user found them too strong after the +20 % - 30 % less,
			// then another 20 % less. The motion grows slower than the amount
			// (-30 % amount gave -22 % on a run), so x0.75 for the -20 %.
			// 1.14.7: still "jiggles far too much" - another 30 % less, and Some /
			// Many add half the bounce, rebound and softness they used to, so it
			// settles sooner instead of bouncing on.
			// 1.15.3: another 30 % less.
			g.MotionAmount = Mathf.Clamp(g.MotionAmount * boost * 0.7f * 0.75f * 0.7f * 0.7f * more * (most ? 1.6f : (some ? 1.3f : 1f)) * volumeAmount, 0f, 6f);
			if (level > 0)
			{
				g.Bounce = Mathf.Clamp01(g.Bounce + (most ? 0.09f : 0.06f));
				g.JointPhysicsSoftness = Mathf.Clamp(g.JointPhysicsSoftness + (most ? 8f : 5f), 0f, 100f);
				g.ReboundAmount = Mathf.Clamp(g.ReboundAmount * (most ? 1.17f : 1.1f), 0f, 2f);
			}
			// 1.15: heavier - slower, more mass, fewer bounces ("weightier, with
			// momentum, less jelly").
			g.QuicknessOffset = Mathf.Clamp(g.QuicknessOffset - 0.3f, -1f, 1f);
			g.MassOffset = Mathf.Clamp(g.MassOffset + 0.5f, -2f, 6f);
			g.Bounce = Mathf.Clamp01(g.Bounce - 0.1f);
			return g;
		}
		g.TissueAmount = Mathf.Clamp(g.TissueAmount * boost * more * (most ? 1.5f : (some ? 1.22f : 1f)) * latticeAmount, 0f, 5f);
		if (level > 0)
		{
			g.TissueForward = Mathf.Clamp(g.TissueForward - (most ? 30f : 26f), 0f, 100f);
			g.TissueMobility = Mathf.Clamp(g.TissueMobility - (most ? 12f : 10f), 0f, 100f);
			g.Bounce = Mathf.Clamp01(g.Bounce + (most ? 0.12f : 0.08f));
			g.TissueImpact = Mathf.Clamp(g.TissueImpact * (most ? 1.3f : 1.15f), 0f, 3f);
			g.TissueSmooth = Mathf.Clamp(g.TissueSmooth + (most ? 22f : 18f), 0f, 100f);
		}
		if (region == 2)
		{
			// Thighs: forward/back a little weaker than before even after the
			// +20 % (stiffness x1.32: DirectionRange 2, 25 points = x2), and
			// sideways softer (x0.8) - the user wanted more side-to-side.
			g.TissueForward = Mathf.Clamp(g.TissueForward - 10f, 0f, 100f);
			g.TissueLateral = Mathf.Clamp(g.TissueLateral + 8f, 0f, 100f);
		}
		if (region >= 2)
		{
			EvenLimbMap(g);
		}
		if (region == 2 || region == 3)
		{
			// 1.15, thighs and calves: they showed triangles all the time and
			// snapped back faster than any other part (free swing 4.4 Hz against
			// 2.2-2.7 for the torso). The coupling between neighbouring lattice
			// nodes was far softer than the butt's (70 against 45) - that is
			// what lets nodes part ways into triangles - so it is firmer now;
			// the layers are slower and heavier; a bit less motion. Measured on
			// a run: worst faceting 1.33 -> ~0.7 mm, RMS 0.12 -> 0.09 mm.
			g.TissueSoftness = Mathf.Clamp(g.TissueSoftness - 25f, 0f, 100f);
			g.TissueSpeed = Mathf.Clamp(g.TissueSpeed - 0.6f, -1f, 1f);
			g.TissueFollow = Mathf.Clamp(g.TissueFollow - 20f, 0f, 100f);
			g.TissueMobility = Mathf.Clamp(g.TissueMobility - 10f, 0f, 100f);
			g.TissueSmooth = Mathf.Clamp(g.TissueSmooth + 10f, 0f, 100f);
			g.TissueAmount = Mathf.Clamp(g.TissueAmount * 0.85f, 0f, 5f);
		}
		if ((region == 2 || region == 3) && more > 1f)
		{
			// 1.15.6, Many: the bigger swing brought the triangles back (worst
			// 0.67 -> 1.23 mm). Firmer coupling between the lattice nodes (-25
			// halved them before), a little more smoothing, and some amount back
			// for what the firmer coupling takes.
			g.TissueSoftness = Mathf.Clamp(g.TissueSoftness - 15f, 0f, 100f);
			g.TissueSmooth = Mathf.Clamp(g.TissueSmooth + 5f, 0f, 100f);
			g.TissueAmount = Mathf.Clamp(g.TissueAmount * 1.2f, 0f, 5f);
		}
		if (region == 1)
		{
			// 1.15, butt: lighter on its feet than the legs.
			g.TissueSpeed = Mathf.Clamp(g.TissueSpeed + 0.25f, -1f, 1f);
		}
		return g;
	}

	/// <summary>1.0.3: the factor on a mesh level's amount for Some (+20 %
	/// motion) and Many (+50 %): the lattice moves about as amount^0.65; the
	/// breast volume's amount is a linear gain on its motion (1.0.4 - 1.0.3
	/// used ^0.8 there, which gave only +16 % / +38 %).</summary>
	internal static float LevelAmountFactor(int region, int level)
	{
		float strength = LevelStrengthOf(level);
		return (region == 0) ? strength : (float)Math.Pow(strength, 1.0 / 0.65);
	}

	internal static float LevelStrengthOf(int level)
	{
		return (level >= 2) ? 1.5f : ((level == 1) ? 1.2f : 1f);
	}

	/// <summary>1.0.7: the standard of every mesh part is Many (the presets
	/// are gone).</summary>
	internal const int StandardLevel = 2;

	/// <summary>What a character without saved settings starts with: the
	/// standard.</summary>
	internal static SbGroupSettings CreateStandard(int region)
	{
		// Breast revision 4: the breast's standard is its Standard style
		// (revision 3's Realistic), not the bare level.
		return (region == 0) ? StylePreset(0, SbStyle.Standard) : Level(region, StandardLevel);
	}

	internal static bool Volume(int region)
	{
		if (region >= 0 && region < Volumes.Length)
		{
			return Volumes[region];
		}
		return false;
	}
}
