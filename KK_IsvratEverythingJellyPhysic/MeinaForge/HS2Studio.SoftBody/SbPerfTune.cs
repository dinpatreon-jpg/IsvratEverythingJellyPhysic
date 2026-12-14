using System;
using System.Globalization;
using System.Text;

namespace HS2Studio.SoftBody;

/// <summary>
/// Optimisation: the knobs that decide what the mesh engine costs,
/// in one place, changeable live through the self-test ("tune key value") so
/// they can be measured without restarting Studio. The values here are the
/// shipped defaults.
/// </summary>
/// <summary>Where the mesh engines' time goes, summed over every part and
/// character, ms; read by the self-test report (debug only).</summary>
internal static class SbPerfProbe
{
	internal static readonly string[] LatNames = new string[5] { "prep", "contact", "step", "skin", "world" };

	internal static readonly string[] VolNames = new string[5] { "cbegin", "prepare", "resolve", "cpro", "sample" };

	internal static readonly double[] Lat = new double[5];

	internal static readonly double[] Vol = new double[5];

	internal static readonly double TickToMs = 1000.0 / (double)System.Diagnostics.Stopwatch.Frequency;

	internal static void Add(double[] a, int slot, long t0)
	{
		a[slot] += (double)(System.Diagnostics.Stopwatch.GetTimestamp() - t0) * TickToMs;
	}
}

internal static class SbPerfTune
{
	/// <summary>Breast volume rate, Hz; 0 = the material's own (120-180).
	/// Balanced: 120 - two thirds of the material's substeps (the breast is
	/// about half of the mesh engine's cost per character in motion).
	/// Contact pushes still raise it while they act
	/// (SbVolumeCore.ExternalHz). Set by Mode.</summary>
	internal static float VolumeHz = 120f;

	/// <summary>The mesh flesh of a character runs every Nth frame -
	/// StrideFar when it is not in a close-up (its body smaller than the
	/// view's height), StrideNear in a close-up. The skipped frames keep the
	/// last shape (it rides with the bones), the next solve covers all the
	/// time since. Clothes always follow on the frames the flesh is solved
	/// (clothes skipping frames of their own would freeze tights on the legs).
	/// Set by Mode.</summary>
	internal static int StrideFar = 2;

	internal static int StrideNear = 1;

	/// <summary>Performance in the window's settings (the modes are about
	/// 10x apart, so the difference shows).
	/// 0 Quality: every part at its own rate, every frame.
	/// 1 Balanced (default): breasts 120 Hz, legs/arms 100 Hz with 3 passes,
	///   every 2nd frame unless in a close-up - about a third of Quality's
	///   cost.
	/// 2 Fast: breasts and legs/arms 60 Hz, 1 pass, every 2nd frame (every
	///   frame in a close-up) - about a tenth.
	/// The rate is the physics' own clock: a part advances in substeps of
	/// 1 / rate seconds of game time whatever the frame rate
	/// (SbVolume.GridSteps, SbLowerTissue.Step): the motion is the same at
	/// any frame rate, a mode changes its cost and detail.</summary>
	internal static int Mode = 1;

	internal static readonly string[] ModeNames = new string[3] { "Quality", "Balanced", "Fast" };

	internal static void ApplyMode(int mode)
	{
		Mode = Math.Max(0, Math.Min(2, mode));
		switch (Mode)
		{
		case 0:
			VolumeHz = 0f;
			LatticeHz = 0f;
			LatticeIterations = 0;
			StrideFar = 1;
			StrideNear = 1;
			break;
		case 2:
			VolumeHz = 60f;
			LatticeHz = 60f;
			LatticeIterations = 1;
			StrideFar = 2;
			StrideNear = 1;
			break;
		default:
			VolumeHz = 120f;
			LatticeHz = 100f;
			LatticeIterations = 3;
			StrideFar = 2;
			StrideNear = 1;
			break;
		}
	}

	/// <summary>Leg/arm lattice rate, Hz; 0 = the lattice's own (150).</summary>
	internal static float LatticeHz;

	/// <summary>Lattice constraint passes per substep; 0 = the lattice's own (4).</summary>
	internal static int LatticeIterations;

	/// <summary>Helper threads per character job; 0 = automatic.</summary>
	internal static int Helpers;

	internal static float VolumeRate(float own)
	{
		return (VolumeHz > 0f) ? Math.Min(own, VolumeHz) : own;
	}

	internal static float LatticeRate(float own)
	{
		return (LatticeHz > 0f) ? Math.Min(own, LatticeHz) : own;
	}

	internal static int LatticePasses(int own)
	{
		return (LatticeIterations > 0) ? LatticeIterations : own;
	}

	/// <summary>"tune key value" from the self-test; returns the state line.</summary>
	internal static string Set(string key, string value)
	{
		float v = 0f;
		if (value != null)
		{
			float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out v);
		}
		switch (key)
		{
		case "volhz":
			VolumeHz = v;
			break;
		case "lathz":
			LatticeHz = v;
			break;
		case "latiter":
			LatticeIterations = (int)v;
			break;
		case "helpers":
			Helpers = (int)v;
			break;
		case "thighfade0":
			SbLowerTissue.ThighFadeStart = v;
			SbRig.RequestRebuildAllCharacters("tune thighfade0");
			break;
		case "thighfade1":
			SbLowerTissue.ThighFadeEnd = v;
			SbRig.RequestRebuildAllCharacters("tune thighfade1");
			break;
		case "drivefade":
			SbLowerTissue.DriveFadeStart = v;
			SbRig.RequestRebuildAllCharacters("tune drivefade");
			break;
		case "latgain":
			SbLowerTissue.GainScale = v;
			break;
		case "latover":
			SbLowerTissue.AmountOverPow = Math.Min(1.5f, Math.Max(0f, v));
			SbRig.RequestRebuildAllCharacters("tune latover");
			break;
		case "boostthigh":
			SbLowerTissue.BoostThigh = Math.Min(5f, Math.Max(0f, v));
			break;
		case "boostbutt":
			SbLowerTissue.BoostButt = Math.Min(5f, Math.Max(0f, v));
			break;
		case "boostcalf":
			SbLowerTissue.BoostCalf = Math.Min(5f, Math.Max(0f, v));
			break;
		case "boostuparm":
			SbLowerTissue.BoostUpperArm = Math.Min(5f, Math.Max(0f, v));
			break;
		case "boostfore":
			SbLowerTissue.BoostForearm = Math.Min(5f, Math.Max(0f, v));
			break;
		case "boostbelly":
			SbLowerTissue.BoostBelly = Math.Min(5f, Math.Max(0f, v));
			break;
		case "musbelly":
			SbLowerTissue.MuscleBelly = Math.Min(1f, Math.Max(0f, v));
			SbRig.RequestRebuildAllCharacters("tune musbelly");
			break;
		case "muscmob":
			SbLowerTissue.MuscleOfFat = Math.Min(1f, Math.Max(0f, v));
			SbRig.RequestRebuildAllCharacters("tune muscmob");
			break;
		case "skinin":
			SbLowerTissue.SkinInShare = Math.Min(2f, Math.Max(0f, v));
			break;
		case "roundtop":
			SbVolumeMotion.RoundTop = Math.Min(6f, Math.Max(1f, v));
			break;
		case "roundpasses":
			SbLowerTissue.RoundPasses = (int)Math.Min(32f, Math.Max(0f, v));
			break;
		case "roundtouch":
			SbLowerTissue.RoundKeepsTouch = v != 0f;
			break;
		case "roundfrom":
			SbLowerTissue.RoundFrom = Math.Min(2f, Math.Max(0.01f, v));
			SbLowerTissue.RoundFull = 3f * SbLowerTissue.RoundFrom;
			break;
		case "bonepast":
			KK_BellyThighPhysics.JellyTissue.PastLimitPow = Math.Min(1f, Math.Max(0f, v));
			break;
		case "jointpast":
			KK_BellyThighPhysics.JellyTissue.JointPastPow = Math.Min(1f, Math.Max(0f, v));
			break;
		case "alongpush":
			SbLowerTissue.AlongPush = Math.Min(1f, Math.Max(0f, v));
			break;
		case "latgrav":
			SbLowerTissue.GravScale = v;
			break;
		case "latcap":
			SbLowerTissue.CapOfLength = Math.Max(0.05f, v);
			SbRig.RequestRebuildAllCharacters("tune latcap");
			break;
		case "latreach":
			SbLowerTissue.ReachFree = Math.Min(1.5f, Math.Max(0.1f, v));
			break;
		case "lattop":
			SbLowerTissue.ReachTop = Math.Min(1.5f, Math.Max(0.1f, v));
			break;
		case "foldguard":
			SbLowerTissue.FoldGuard = Math.Max(0f, v);
			SbRig.RequestRebuildAllCharacters("tune foldguard");
			break;
		case "foldcarry":
			SbLowerTissue.FoldCarry = Math.Max(0f, Math.Min(1f, v));
			SbRig.RequestRebuildAllCharacters("tune foldcarry");
			break;
		case "alongslope":
			SbLowerTissue.AlongSlope = Math.Max(0f, v);
			break;
		case "skinunder":
			SbSkin.SkinUnderOn = v != 0f;
			break;
		case "skinrings":
			SbSkin.SkinUnderRings = Math.Max(0, Math.Min(6, (int)Math.Round(v)));
			break;
		case "latlock":
			SbLowerTissue.LockBlend = Math.Min(1f, Math.Max(0.02f, v));
			break;
		}
		return State();
	}

	internal static string State()
	{
		StringBuilder sb = new StringBuilder("tune:");
		sb.Append(" volhz=").Append(VolumeHz.ToString("F0", CultureInfo.InvariantCulture));
		sb.Append(" lathz=").Append(LatticeHz.ToString("F0", CultureInfo.InvariantCulture));
		sb.Append(" latiter=").Append(LatticeIterations);
		sb.Append(" latgain=").Append(SbLowerTissue.GainScale.ToString("F2", CultureInfo.InvariantCulture));
		sb.Append(" latgrav=").Append(SbLowerTissue.GravScale.ToString("F2", CultureInfo.InvariantCulture));
		sb.Append(" latover=").Append(SbLowerTissue.AmountOverPow.ToString("F2", CultureInfo.InvariantCulture));
		sb.Append(" boost=").Append(SbLowerTissue.BoostThigh.ToString("F2", CultureInfo.InvariantCulture)).Append('/').Append(SbLowerTissue.BoostButt.ToString("F2", CultureInfo.InvariantCulture)).Append('/').Append(SbLowerTissue.BoostCalf.ToString("F2", CultureInfo.InvariantCulture)).Append('/').Append(SbLowerTissue.BoostUpperArm.ToString("F2", CultureInfo.InvariantCulture)).Append('/').Append(SbLowerTissue.BoostForearm.ToString("F2", CultureInfo.InvariantCulture)).Append('/').Append(SbLowerTissue.BoostBelly.ToString("F2", CultureInfo.InvariantCulture));
		sb.Append(" muscmob=").Append(SbLowerTissue.MuscleOfFat.ToString("F2", CultureInfo.InvariantCulture));
		sb.Append(" musbelly=").Append(SbLowerTissue.MuscleBelly.ToString("F2", CultureInfo.InvariantCulture));
		sb.Append(" bonepast=").Append(KK_BellyThighPhysics.JellyTissue.PastLimitPow.ToString("F2", CultureInfo.InvariantCulture));
		sb.Append(" jointpast=").Append(KK_BellyThighPhysics.JellyTissue.JointPastPow.ToString("F2", CultureInfo.InvariantCulture));
		sb.Append(" alongpush=").Append(SbLowerTissue.AlongPush.ToString("F2", CultureInfo.InvariantCulture));
		sb.Append(" skinin=").Append(SbLowerTissue.SkinInShare.ToString("F2", CultureInfo.InvariantCulture));
		sb.Append(" roundtop=").Append(SbVolumeMotion.RoundTop.ToString("F2", CultureInfo.InvariantCulture));
		sb.Append(" roundpasses=").Append(SbLowerTissue.RoundPasses).Append(" roundfrom=").Append(SbLowerTissue.RoundFrom.ToString("F2", CultureInfo.InvariantCulture)).Append(" roundtouch=").Append(SbLowerTissue.RoundKeepsTouch ? 1 : 0);
		sb.Append(" latlock=").Append(SbLowerTissue.LockBlend.ToString("F2", CultureInfo.InvariantCulture));
		sb.Append(" latcap=").Append(SbLowerTissue.CapOfLength.ToString("F2", CultureInfo.InvariantCulture));
		sb.Append(" latreach=").Append(SbLowerTissue.ReachFree.ToString("F2", CultureInfo.InvariantCulture)).Append(" lattop=").Append(SbLowerTissue.ReachTop.ToString("F2", CultureInfo.InvariantCulture));
		sb.Append(" foldguard=").Append(SbLowerTissue.FoldGuard.ToString("F2", CultureInfo.InvariantCulture)).Append(" foldcarry=").Append(SbLowerTissue.FoldCarry.ToString("F2", CultureInfo.InvariantCulture));
		sb.Append(" alongslope=").Append(SbLowerTissue.AlongSlope.ToString("F2", CultureInfo.InvariantCulture));
		sb.Append(" skinunder=").Append(SbSkin.SkinUnderOn ? 1 : 0).Append(" skinrings=").Append(SbSkin.SkinUnderRings);
		sb.Append(" helpers=").Append(Helpers);
		sb.Append(" thighfade=").Append(SbLowerTissue.ThighFadeStart.ToString("F2", CultureInfo.InvariantCulture)).Append("..").Append(SbLowerTissue.ThighFadeEnd.ToString("F2", CultureInfo.InvariantCulture));
		sb.Append(" drivefade=").Append(SbLowerTissue.DriveFadeStart.ToString("F2", CultureInfo.InvariantCulture));

		return sb.ToString();
	}
}
