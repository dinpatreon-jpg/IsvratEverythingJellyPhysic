using System;
using UnityEngine;

namespace HS2Studio.SoftBody;

internal sealed class SbGroupSettings
{
	internal bool Enabled;

	internal float JointPhysicsSoftness = 70f;

	internal float QuicknessOffset;

	internal float MassOffset;

	internal float RootFirmness = 0.5f;

	internal float TipLag = 0.4f;

	internal float Bounce = 0.5f;

	internal float Stretch = 1f;

	internal float Squash = 1f;

	internal float Sway = 1f;

	/// <summary>The part's physics style (SbStyle; 1 = Standard).</summary>
	internal int Style = SbStyle.Standard;

	/// <summary>Mesh breast: how much of the backward squash toward the
	/// chest is taken out of the drawn breast (0 = none, 1 = most) - it keeps
	/// its shape instead of going flat.</summary>
	internal float KeepShape;

	/// <summary>Mesh breast: how hard the body's front-back motion
	/// squeezes it into the chest (1 = fully), and how much of the sideways
	/// push it takes (1 = fully).</summary>
	internal float ShapeSquash = 1f;

	internal float ShapeSway = 1f;

	/// <summary>Lattice: share of the inward motion kept (the skin
	/// pressed into the body); below 0 = the style's own.</summary>
	internal float Inward = -1f;

	/// <summary>Lattice: how far the skin may move, x the part's own
	/// ceiling.</summary>
	internal float Reach = 1f;

	internal float MotionAmount = 1f;

	internal float RecoilLoss = 0.5f;

	internal float LargeMotionDamping = 0.7f;

	internal float TissueViscosity = 35f;

	internal float ResponseSharpness = 50f;

	internal float PoseGravityUpright = 0.65f;

	internal float PoseGravityInverted = 0.65f;

	internal float PoseGravityForward = 0.65f;

	internal float PoseGravityBack = 0.65f;

	internal float PoseGravitySide = 0.65f;

	internal float ShapeLiftDeg;

	internal float ShapeOutDeg;

	internal float ShapeDepthPct;

	internal float SurfaceSoftnessRatio = 1f;

	internal float InternalContrast = 60f;

	internal float FiberSupport = 35f;

	internal float InternalMobility = 65f;

	internal float DirectionalSupport = 55f;

	internal float ReboundAmount = 1f;

	internal float InertiaTransfer = 1f;

	internal bool ReboundProfileEnabled = true;

	internal float ReboundRoot = 1f;

	internal float ReboundQuarter = 1f;

	internal float ReboundMiddle = 1f;

	internal float ReboundOuter = 0.85f;

	internal float ReboundTip = 0.65f;

	internal bool MotionProfileEnabled = true;

	internal float MotionRoot = 1f;

	internal float MotionQuarter = 1f;

	internal float MotionMiddle = 1f;

	internal float MotionOuter = 1f;

	internal float MotionTip = 1f;

	internal float FollowingRoot = 1f;

	internal float FollowingQuarter = 1f;

	internal float FollowingMiddle = 1f;

	internal float FollowingOuter = 1f;

	internal float FollowingTip = 1f;

	internal float VerticalCompliance = 35f;

	internal float HorizontalCompliance = 69.96765f;

	internal float ForwardCompliance = 35f;

	internal float MaterialVariation = 65f;

	internal float LocalViscoelasticity = 15.811388f;

	internal bool ContourEnabled = true;

	internal float TipRounding = 55f;

	internal float TipRoundingWidth = 45f;

	internal float CreaseRelaxation = 30f;

	internal bool LastEnabled;

	internal bool CharacterOff;

	internal bool ContactOn;

	/// <summary>Hinge zones (fingers, knees, elbows): how firmly the joint is
	/// kept from bending against its anatomy, 0 (ignored) to 100 (never).</summary>
	internal float HingeStop = 100f;

	internal bool ContactObjects = true;

	internal float ContactYield = StandardContactYield;

	/// <summary>Breast > Touch > Moves away at its standard.</summary>
	internal const float StandardContactYield = 68f;

	internal readonly SbContactParams ContactPar = new SbContactParams();

	internal float TissueFollow = 50f;

	internal float TissueSpeed;

	internal float TissueAmount = 1f;

	internal float TissueImpact = 1f;

	internal float TissueBrace = 50f;

	internal float TissueSmooth = 50f;

	internal float TissueVertical = 50f;

	internal float TissueLateral = 50f;

	internal float TissueForward = 50f;

	internal float TissueSoftness = 50f;

	internal float TissueMobility = 50f;

	internal float TissueDepth = 50f;

	internal float TissueAniso = 50f;

	internal float LowerTone = 1f;

	internal float LowerDeepFollow = 0.5f;

	internal float LowerMapA0 = 1f;

	internal float LowerMapA1 = 1f;

	internal float LowerMapA2 = 1f;

	internal float LowerMapB0 = 1f;

	internal float LowerMapB1 = 1f;

	internal float LowerMapB2 = 1f;

	internal float LowerMapB3 = 1f;

	internal float LowerMapMiddle = 48f;

	internal bool Active
	{
		get
		{
			if (Enabled)
			{
				return !CharacterOff;
			}
			return false;
		}
	}

	internal static SbGroupSettings CreateDefaults(bool breast)
	{
		if (!breast)
		{
			return new SbGroupSettings();
		}
		return new SbGroupSettings
		{
			Bounce = 61f / 140f,
			ContourEnabled = true,
			CreaseRelaxation = 19.761906f,
			DirectionalSupport = 21.428572f,
			FiberSupport = 35f,
			FollowingMiddle = 1.3735294f,
			FollowingOuter = 1.4617647f,
			FollowingQuarter = 1.1705883f,
			FollowingRoot = 1f,
			FollowingTip = 1.6558824f,
			ForwardCompliance = 51.904762f,
			HorizontalCompliance = 58.356133f,
			InertiaTransfer = 1f,
			InternalContrast = 60f,
			InternalMobility = 100f,
			MassOffset = 2.1285713f,
			LargeMotionDamping = 1.7f,
			LocalViscoelasticity = 0f,
			MaterialVariation = 65f,
			MotionAmount = 1.9285715f,
			MotionMiddle = 1f,
			MotionOuter = 76f / 85f,
			MotionProfileEnabled = true,
			MotionQuarter = 1f,
			MotionRoot = 1f,
			MotionTip = 58f / 85f,
			PoseGravityBack = 0.29894736f,
			PoseGravityForward = 0.60421056f,
			PoseGravityInverted = 0f,
			PoseGravitySide = 0.44578946f,
			PoseGravityUpright = 0.7473685f,
			QuicknessOffset = 0.061904788f,
			ReboundAmount = 11f / 15f,
			ReboundMiddle = 1f,
			ReboundOuter = 0.85f,
			ReboundProfileEnabled = true,
			ReboundQuarter = 1.1551725f,
			ReboundRoot = 1f,
			ReboundTip = 0.62068963f,
			RecoilLoss = 0.5f,
			ResponseSharpness = 72.14286f,
			RootFirmness = 53f / 70f,
			JointPhysicsSoftness = 58.82353f,
			Squash = 0.34761906f,
			Stretch = 1.347619f,
			SurfaceSoftnessRatio = 3f,
			Sway = 53f / 105f,
			TipLag = 0.4f,
			TipRounding = 72.85714f,
			TipRoundingWidth = 45f,
			TissueViscosity = 71.42857f,
			VerticalCompliance = 90.58262f
		};
	}

	internal void SetTissue(SbLowerParams p)
	{
		TissueFollow = p.Follow;
		TissueSpeed = p.Speed;
		TissueAmount = p.Amount;
		TissueImpact = p.Impact;
		TissueBrace = p.Brace;
		TissueSmooth = p.Smooth;
		TissueVertical = p.Vertical;
		TissueLateral = p.Lateral;
		TissueForward = p.Forward;
		TissueSoftness = p.Softness;
		TissueMobility = p.Mobility;
		TissueDepth = p.Depth;
		TissueAniso = p.Aniso;
	}

	internal void TissueFromLowerModel1(bool thigh)
	{
		SetTissue(SbLowerTissue.Defaults(thigh));
		TissueFollow = Mathf.Clamp01(LowerDeepFollow) * 100f;
		TissueAmount = Mathf.Clamp(MotionAmount / SbLowerTissue.AmountStandard, 0f, 5f);
		TissueSoftness = Mathf.Clamp(JointPhysicsSoftness, 0f, 100f);
		double a = Math.Pow(2.0, (double)((50f - TissueSoftness) / 50f) * 0.85) * Math.Pow(2.0, 0.5 * (double)Mathf.Clamp(QuicknessOffset, -1f, 1f)) / Math.Sqrt(Math.Max(0.3, 1.0 + (double)Mathf.Clamp(MassOffset, -2f, 4f) * 0.18));
		TissueSpeed = Mathf.Clamp((float)(Math.Log(a, 2.0) / (double)SbLowerTissue.SpeedRange), -1f, 1f);
	}

	internal float GetLowerMap(int i)
	{
		return i switch
		{
			0 => LowerMapA0, 
			1 => LowerMapA1, 
			2 => LowerMapA2, 
			3 => LowerMapB0, 
			4 => LowerMapB1, 
			5 => LowerMapB2, 
			_ => LowerMapB3, 
		};
	}

	internal void SetLowerMap(int i, float v)
	{
		if (!float.IsNaN(v) && !float.IsInfinity(v))
		{
			v = Mathf.Clamp(v, 0.5f, 2f);
			switch (i)
			{
			case 0:
				LowerMapA0 = v;
				break;
			case 1:
				LowerMapA1 = v;
				break;
			case 2:
				LowerMapA2 = v;
				break;
			case 3:
				LowerMapB0 = v;
				break;
			case 4:
				LowerMapB1 = v;
				break;
			case 5:
				LowerMapB2 = v;
				break;
			default:
				LowerMapB3 = v;
				break;
			}
		}
	}
}
