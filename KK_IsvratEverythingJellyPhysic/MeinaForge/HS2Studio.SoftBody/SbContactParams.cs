using System;
using System.Collections.Generic;

namespace HS2Studio.SoftBody;

internal sealed class SbContactParams
{
	internal sealed class Field
	{
		internal readonly string Key;

		internal readonly float Min;

		internal readonly float Max;

		internal readonly bool Whole;

		internal readonly bool Dev;

		internal readonly Func<SbContactParams, float> Get;

		private readonly Action<SbContactParams, float> set;

		internal float Standard => Get(SbContactParams.Standard);

		internal Field(string key, float min, float max, Func<SbContactParams, float> get, Action<SbContactParams, float> set, bool whole = false)
		{
			Key = key;
			Min = min;
			Max = max;
			Get = get;
			this.set = set;
			Whole = whole;
			Dev = DevKeys.Contains(key);
		}

		internal void Set(SbContactParams p, float v)
		{
			if (!float.IsNaN(v))
			{
				v = ((v < Min) ? Min : ((v > Max) ? Max : v));
				if (Whole)
				{
					v = (float)Math.Round(v);
				}
				set(p, v);
			}
		}
	}

	internal static readonly SbContactParams Standard = new SbContactParams();

	internal float SoftExitGain = 0.8f;

	internal float SoftFocus = 0.3f;

	internal float CoupleSquash = 0.6f;

	internal float NeedDownMs = 30f;

	internal float FineDownMs = 20f;

	internal float ReleaseMs = 20f;

	internal float DirBlend = 0.2f;

	internal float ReboundHz = 10f;

	internal float ReboundZeta = 0.15f;

	internal float FineRhoMm = 7f;

	internal int NeedSmooth = 10;

	internal float Deep = 0.62f;

	internal float VolumeWidthMm = 22f;

	internal float VolumeSolid = 0.25f;

	internal float VolumeSlope = 0.6f;

	internal float VolumeSmoothMm = 12f;

	internal float VolumeLocalMl = 200f;

	internal float SqueezeOut = 1f;

	internal float FarFullness;

	internal float RiseFinger = 2f;

	internal float RiseFingerMm = 9f;

	internal float RiseHz = 15f;

	internal float RiseZeta = 2f;

	internal float SkinSlide = 1f;

	internal int SlideRings = 3;

	internal float SlideTol = 0.1f;

	internal int SlideIters = 8;

	internal int FineDetail;

	internal float Grip = 1f;

	internal float GripMaxMm = 40f;

	internal float GripReleaseMs = 120f;

	internal float GripSpreadMm = 50f;

	internal float HandPass = 1.6f;

	internal float ArmPass = 1.6f;

	internal float Objects = 1f;

	internal static readonly HashSet<string> DevKeys = new HashSet<string>(StringComparer.Ordinal)
	{
		"SoftForceMaxGain", "SoftExitFreeMm", "ReleaseMs", "DirBlend", "ReboundHz", "ReboundZeta", "VolumeSlope", "RiseHz", "RiseZeta", "SkinSlide",
		"SlideRings", "SlideTol", "SlideIters", "ShapeHold"
	};

	internal static readonly Field[] Fields = new Field[23]
	{
		new Field("SoftExitGain", 0f, 3f, (SbContactParams p) => p.SoftExitGain, delegate(SbContactParams p, float v)
		{
			p.SoftExitGain = v;
		}),
		new Field("SoftFocus", 0f, 1f, (SbContactParams p) => p.SoftFocus, delegate(SbContactParams p, float v)
		{
			p.SoftFocus = v;
		}),
		new Field("CoupleSquash", 0f, 1f, (SbContactParams p) => p.CoupleSquash, delegate(SbContactParams p, float v)
		{
			p.CoupleSquash = v;
		}),
		new Field("NeedDownMs", 0f, 200f, (SbContactParams p) => p.NeedDownMs, delegate(SbContactParams p, float v)
		{
			p.NeedDownMs = v;
		}),
		new Field("FineDownMs", 0f, 200f, (SbContactParams p) => p.FineDownMs, delegate(SbContactParams p, float v)
		{
			p.FineDownMs = v;
		}),
		new Field("FineRhoMm", 3f, 20f, (SbContactParams p) => p.FineRhoMm, delegate(SbContactParams p, float v)
		{
			p.FineRhoMm = v;
		}),
		new Field("NeedSmooth", 0f, 24f, (SbContactParams p) => p.NeedSmooth, delegate(SbContactParams p, float v)
		{
			p.NeedSmooth = (int)v;
		}, whole: true),
		new Field("Deep", 0.3f, 1f, (SbContactParams p) => p.Deep, delegate(SbContactParams p, float v)
		{
			p.Deep = v;
		}),
		new Field("VolumeWidthMm", 10f, 150f, (SbContactParams p) => p.VolumeWidthMm, delegate(SbContactParams p, float v)
		{
			p.VolumeWidthMm = v;
		}),
		new Field("VolumeSolid", 0f, 1f, (SbContactParams p) => p.VolumeSolid, delegate(SbContactParams p, float v)
		{
			p.VolumeSolid = v;
		}),
		new Field("VolumeSmoothMm", 0f, 12f, (SbContactParams p) => p.VolumeSmoothMm, delegate(SbContactParams p, float v)
		{
			p.VolumeSmoothMm = v;
		}),
		new Field("VolumeLocalMl", 30f, 300f, (SbContactParams p) => p.VolumeLocalMl, delegate(SbContactParams p, float v)
		{
			p.VolumeLocalMl = v;
		}),
		new Field("SqueezeOut", 0f, 5f, (SbContactParams p) => p.SqueezeOut, delegate(SbContactParams p, float v)
		{
			p.SqueezeOut = v;
		}),
		new Field("FarFullness", 0f, 1f, (SbContactParams p) => p.FarFullness, delegate(SbContactParams p, float v)
		{
			p.FarFullness = v;
		}),
		new Field("RiseFinger", 0f, 3f, (SbContactParams p) => p.RiseFinger, delegate(SbContactParams p, float v)
		{
			p.RiseFinger = v;
		}),
		new Field("RiseFingerMm", 2f, 15f, (SbContactParams p) => p.RiseFingerMm, delegate(SbContactParams p, float v)
		{
			p.RiseFingerMm = v;
		}),
		new Field("FineDetail", 0f, 2f, (SbContactParams p) => p.FineDetail, delegate(SbContactParams p, float v)
		{
			p.FineDetail = (int)v;
		}, whole: true),
		new Field("Grip", 0f, 2f, (SbContactParams p) => p.Grip, delegate(SbContactParams p, float v)
		{
			p.Grip = v;
		}),
		new Field("GripMaxMm", 0f, 80f, (SbContactParams p) => p.GripMaxMm, delegate(SbContactParams p, float v)
		{
			p.GripMaxMm = v;
		}),
		new Field("GripReleaseMs", 0f, 500f, (SbContactParams p) => p.GripReleaseMs, delegate(SbContactParams p, float v)
		{
			p.GripReleaseMs = v;
		}),
		new Field("GripSpreadMm", 1f, 60f, (SbContactParams p) => p.GripSpreadMm, delegate(SbContactParams p, float v)
		{
			p.GripSpreadMm = v;
		}),
		new Field("HandPass", 1f, 4f, (SbContactParams p) => p.HandPass, delegate(SbContactParams p, float v)
		{
			p.HandPass = v;
		}),
		new Field("ArmPass", 1f, 4f, (SbContactParams p) => p.ArmPass, delegate(SbContactParams p, float v)
		{
			p.ArmPass = v;
		})
	};

	/// <summary>The field saved under this key, or null.</summary>
	internal static Field Find(string key)
	{
		foreach (Field field in Fields)
		{
			if (field.Key == key)
			{
				return field;
			}
		}
		return null;
	}

	internal void CopyFrom(SbContactParams o)
	{
		Field[] fields = Fields;
		foreach (Field field in fields)
		{
			field.Set(this, field.Get(o));
		}
	}

	internal void ResetToStandard()
	{
		CopyFrom(Standard);
	}
}
