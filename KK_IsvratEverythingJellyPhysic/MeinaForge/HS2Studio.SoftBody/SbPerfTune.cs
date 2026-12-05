using System;
using System.Globalization;
using System.Text;

namespace HS2Studio.SoftBody;

/// <summary>
/// Release 1.0 optimisation: the knobs that decide what the mesh engine costs,
/// in one place, changeable live through the self-test ("tune key value") so
/// they can be measured without restarting Studio. The values here are the
/// shipped defaults.
/// </summary>
internal static class SbPerfTune
{
	/// <summary>Breast volume rate, Hz; 0 = the material's own (120-180).
	/// Balanced (1.0.8): 120 - two substeps a frame instead of three (the
	/// breast was about half of the mesh engine's cost per character in
	/// motion). Contact pushes still raise it while they act
	/// (SbVolumeCore.ExternalHz). Set by Mode.</summary>
	internal static float VolumeHz = 120f;

	/// <summary>1.0.12: the mesh flesh of a character runs every Nth frame -
	/// StrideFar when it is not in a close-up (its body smaller than the
	/// view's height), StrideNear in a close-up. The skipped frames keep the
	/// last shape (it rides with the bones), the next solve covers all the
	/// time since. Clothes always follow on the frames the flesh is solved
	/// (1.0.10's "clothes every other frame" froze tights on the legs).
	/// Set by Mode.</summary>
	internal static int StrideFar = 2;

	internal static int StrideNear = 1;

	/// <summary>Performance in the window's settings (1.0.12: ~10x apart -
	/// the user saw no difference between the 1.0.10 modes).
	/// 0 Quality: every part at its own rate (3 substeps), every frame.
	/// 1 Balanced (default): breasts 120 Hz, legs/arms 100 Hz with 3 passes
	///   (2 substeps), every 2nd frame unless in a close-up - about a third
	///   of Quality's cost.
	/// 2 Fast: breasts and legs/arms 60 Hz (1 substep), 2 passes, every 3rd
	///   frame (every 2nd in a close-up) - about a tenth.</summary>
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
			LatticeIterations = 2;
			StrideFar = 3;
			StrideNear = 2;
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

	/// <summary>Substeps per frame never exceed what a frame at this rate needs.</summary>
	internal static float StepsCapFps = 60f;

	/// <summary>Upload tangents with the body mesh.</summary>
	internal static bool Tangents = true;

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
		case "capfps":
			StepsCapFps = Math.Max(10f, v);
			break;
		case "tangents":
			Tangents = v > 0.5f;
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
		}
		return State();
	}

	internal static string State()
	{
		StringBuilder sb = new StringBuilder("tune:");
		sb.Append(" volhz=").Append(VolumeHz.ToString("F0", CultureInfo.InvariantCulture));
		sb.Append(" lathz=").Append(LatticeHz.ToString("F0", CultureInfo.InvariantCulture));
		sb.Append(" latiter=").Append(LatticeIterations);
		sb.Append(" capfps=").Append(StepsCapFps.ToString("F0", CultureInfo.InvariantCulture));
		sb.Append(" tangents=").Append(Tangents ? 1 : 0);
		sb.Append(" helpers=").Append(Helpers);
		sb.Append(" thighfade=").Append(SbLowerTissue.ThighFadeStart.ToString("F2", CultureInfo.InvariantCulture)).Append("..").Append(SbLowerTissue.ThighFadeEnd.ToString("F2", CultureInfo.InvariantCulture));

		return sb.ToString();
	}
}
