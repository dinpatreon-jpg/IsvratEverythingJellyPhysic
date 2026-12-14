using System;
using System.Diagnostics;

namespace HS2Studio.SoftBody;

internal sealed class SbVolumeMotion
{
	internal sealed class Snapshot
	{
		internal SbVolumeCore.Snapshot Drive;

		internal SbV3[][] Data;

		internal SbV3[] LayerData;

		internal float[] ProfileData;

		internal float[] MotionProfileData;

		internal double[] DriveMemory;

		internal float Amount;

		internal float AmountVelocity;

		internal float MaxSpeed;

		internal float ReferenceEnvelope;

		internal float AppliedAmount;

		internal float ReboundGain;

		internal float ReboundVelocity;

		internal float QuietTime;

		internal bool Ready;
	}

	internal readonly SbVolumeCore Drive;

	internal readonly SbVolumeCore Pose;

	internal readonly SbMembrane DriveSkin;

	internal readonly SbRheology DriveMemory;

	internal SbTissueStructure DriveStructure;

	internal SbLayeredSupport DriveLayers;

	internal SbReboundProfile ReboundProfile;

	internal SbMotionProfile MotionProfile;

	internal float ReboundAmount = 1f;

	internal float ReboundGain = 1f;

	internal float ReboundVelocity;

	internal readonly SbV3[] Q;

	internal readonly SbV3[] Velocity;

	private readonly SbV3[] previousQ;

	internal float ReferenceEnvelope;

	internal float AppliedAmount = 1f;

	internal float Amount = 1f;

	internal float AmountVelocity;

	internal float MaxSpeed;

	internal bool Ready;

	internal float MaxDisplacement;

	internal float MinJ = 1f;

	internal SbSurfaceGuard Surface;

	internal SbCurvatureGuard Curvature;

	internal SbCurvatureGradient CurvatureGradient;

	internal SbContourGuard Contour;

	internal float GeometricStrainLimit = 1.6f;

	/// <summary>The amount the motion is drawn with (AmountOf): as asked up
	/// to AmountFree, and past it AmountFree times the square root of how
	/// far past - an amount asked at four times AmountFree is drawn at
	/// twice. It grows with every percent of the strength. AmountTop bounds
	/// a value no setting reaches.</summary>
	internal const float AmountFree = 6f;

	internal const float AmountTop = 24f;

	internal static float AmountOf(float asked)
	{
		if (!(asked > 0f))
		{
			return 0f;
		}
		if (asked <= AmountFree)
		{
			return asked;
		}
		return Math.Min(AmountTop, AmountFree * (float)Math.Sqrt(asked / AmountFree));
	}

	/// <summary>An amount above 1 draws more motion than the volume makes.
	/// Every node's displacement times the amount multiplies the relief of
	/// the shape as well - the dents, the folds, the flattening - and under
	/// a large swing the breast stops being round. So every node takes the
	/// amount only up to RoundTop (a soft top, plus RoundFree under a small
	/// swing, where the relief is small), and the rest of the amount moves
	/// the volume as a whole: its mean shift (WholeShift) times each node's
	/// motion weight, from nothing at the chest to all of it at the tip.
	/// The swing is the amount's, the shape is the volume's own.</summary>
	internal static float RoundTop = 1.35f;

	internal static float RoundFree = 2f;

	/// <summary>Share (0..1) of the drawn breast's backward motion
	/// toward the chest that is taken out - the breast swings and sways but
	/// does not go flat. Only the drawn pose; the motion itself is unchanged.</summary>
	internal float KeepShape;

	/// <summary>How long the body has been still (s), from the drive's
	/// input peak.</summary>
	private float quietTime;

	/// <summary>Input below this (m/s^2) counts as still; above WakeAccel the
	/// still spell is over. Between the two it is held.</summary>
	internal const float QuietAccel = 0.1f;

	internal const float WakeAccel = 0.25f;

	/// <summary>After this long still (s) the leftover swing gets extra
	/// damping, growing to SettleMax (1/s) over SettleRamp seconds: the first
	/// bounces after a stop stay as they are, a swing that does not stop on
	/// its own dies out within a few seconds.</summary>
	internal const float SettleDelay = 0.8f;

	internal const float SettleRamp = 1.2f;

	internal const float SettleMax = 5f;

	private void Settle(float dt)
	{
		float peak = Drive.InputPeak;
		if (peak < QuietAccel)
		{
			quietTime = Math.Min(quietTime + dt, 60f);
		}
		else if (peak > WakeAccel)
		{
			// Moving again: its swing is its own.
			quietTime = 0f;
		}
		float k = (quietTime - SettleDelay) / SettleRamp;
		Drive.SettleRate = (k <= 0f) ? 0f : (SettleMax * Math.Min(1f, k));
	}

	internal SbVolumeMotion(SbV3[] rest, int[] indices, bool[] pins, int[] cells)
	{
		Drive = new SbVolumeCore(rest, indices, pins, cells);
		Pose = new SbVolumeCore(rest, indices, pins, cells);
		DriveSkin = new SbMembrane(Drive);
		DriveMemory = new SbRheology(Drive);
		Drive.ZonalVolume = true;
		Drive.SurfaceElasticity = delegate(float h)
		{
			DriveSkin.Project(h);
		};
		Drive.Viscoelasticity = DriveMemory.Project;
		Drive.EndElasticity = DriveMemory.End;
		Drive.BeginElasticity = delegate(float h)
		{
			DriveSkin.Begin();
			DriveMemory.Begin(h);
			if (DriveStructure != null)
			{
				DriveStructure.Begin();
			}
			if (DriveLayers != null)
			{
				DriveLayers.Begin();
			}
		};
		Q = new SbV3[rest.Length];
		Velocity = new SbV3[rest.Length];
		previousQ = new SbV3[rest.Length];
	}

	internal void ConfigureStructure(SbVolumeCage cage, float contrast, float fibers, float mu, float hardening = 0f)
	{
		EnsureStructure(cage);
		DriveStructure.Configure(contrast, fibers, mu, hardening);
	}

	private void EnsureStructure(SbVolumeCage cage)
	{
		if (DriveStructure == null)
		{
			DriveStructure = new SbTissueStructure(Drive, DriveMemory, cage);
			Drive.InternalElasticity = DriveStructure.Project;
		}
	}

	internal void ConfigureAnatomy(SbVolumeCage cage, float mobility, float vertical, float horizontal, float forward, SbVolumeMaterial material, float variation = 65f, float localResponse = 50f)
	{
		EnsureStructure(cage);
		DriveStructure.ConfigureSpatial(variation, localResponse, material.Mu, material.Hardening);
		DriveStructure.SetChestSupport(cage.ChestSupport);
		if (DriveLayers == null)
		{
			DriveLayers = new SbLayeredSupport(Drive, cage);
			ReboundProfile = new SbReboundProfile(cage);
			MotionProfile = new SbMotionProfile(cage, Drive);
			Curvature = new SbCurvatureGuard(cage);
			CurvatureGradient = new SbCurvatureGradient(cage);
			Drive.StructuredSupport = DriveLayers.Project;
			Drive.InternalDamping = DriveLayers.Dissipate;
		}
		DriveLayers.ConfigureDirections(mobility, vertical, horizontal, forward);
		DriveSkin.DirectionalStiffness = DriveLayers.DirectionalStiffness;
		Drive.FiberToe = 0.2f;
	}

	internal void Reset(float amount)
	{
		Amount = Math.Max(0f, Math.Min(AmountTop, amount));
		AmountVelocity = 0f;
		Ready = true;
		ReferenceEnvelope = 0f;
		AppliedAmount = Amount;
		ReboundGain = Math.Max(0f, Math.Min(2f, ReboundAmount));
		ReboundVelocity = 0f;
		if (DriveLayers != null)
		{
			DriveLayers.Reset();
		}
		if (ReboundProfile != null)
		{
			ReboundProfile.Reset();
		}
		Drive.Reset();
		DriveMemory.Reset();
		quietTime = 0f;
		Drive.SettleRate = 0f;
		MaxSpeed = 0f;
		MinJ = 1f;
		Array.Clear(Q, 0, Q.Length);
		Array.Clear(Velocity, 0, Velocity.Length);
		Array.Clear(previousQ, 0, previousQ.Length);
	}

	internal void Prepare(float dt, float mu, float bulk, float viscosity, float amount)
	{
		if (!Ready)
		{
			Reset(amount);
		}
		amount = Math.Max(0f, Math.Min(AmountTop, amount));
		// The caller bounds the span (SbVolume.GridSteps).
		float num = Math.Max(0f, Math.Min(SbClock.LongestSpan, dt));
		float num2 = 32f;
		float num3 = Amount - amount;
		float num4 = (float)Math.Exp((0f - num2) * num);
		float num5 = (AmountVelocity + num2 * num3) * num;
		Amount = amount + (num3 + num5) * num4;
		AmountVelocity = (AmountVelocity - num2 * num5) * num4;
		if (Math.Abs(Amount - amount) < 1E-05f && Math.Abs(AmountVelocity) < 0.0001f)
		{
			Amount = amount;
			AmountVelocity = 0f;
		}
		float num6 = Math.Max(0f, Math.Min(2f, ReboundAmount));
		float num7 = ReboundGain - num6;
		float num8 = (ReboundVelocity + num2 * num7) * num;
		ReboundGain = num6 + (num7 + num8) * num4;
		ReboundVelocity = (ReboundVelocity - num2 * num8) * num4;
		if (Math.Abs(ReboundGain - num6) < 1E-05f && Math.Abs(ReboundVelocity) < 0.0001f)
		{
			ReboundGain = num6;
			ReboundVelocity = 0f;
		}
		if (MotionProfile != null && MotionProfile.Advance(dt))
		{
			RefreshProfileMass();
		}
		DriveSkin.Refit();
		DriveMemory.Refit();
		if (DriveStructure != null)
		{
			DriveStructure.Refit();
		}
		if (DriveLayers != null)
		{
			DriveLayers.Refit(mu);
		}
		Settle(num);
		Drive.Advance(dt, mu, bulk, viscosity, 1f, 2);
		if (DriveLayers != null)
		{
			DriveLayers.AdvanceCarrier(dt);
		}
		if (ReboundProfile != null)
		{
			ReboundProfile.Advance(dt);
		}
		BuildPose(Amount, dt);
		Array.Copy(Q, previousQ, Q.Length);
	}

	/// <summary>The pose's motion as a whole: the shift that, times each
	/// node's motion weight, is nearest the nodes' displacements by mass.
	/// False when no node is free.</summary>
	private bool WholeShift(out SbV3 shift)
	{
		double num = 0.0;
		float num2 = 0f;
		float num3 = 0f;
		float num4 = 0f;
		SbV3[] x = Pose.X;
		SbV3[] rest = Drive.Rest;
		float[] invMass = Drive.InvMass;
		float[] motionWeight = Drive.MotionWeight;
		for (int i = 0; i < Q.Length; i++)
		{
			if (invMass[i] > 0f)
			{
				float num5 = motionWeight[i];
				float num6 = num5 / invMass[i];
				num += (double)(num6 * num5);
				num2 += (x[i].x - rest[i].x) * num6;
				num3 += (x[i].y - rest[i].y) * num6;
				num4 += (x[i].z - rest[i].z) * num6;
			}
		}
		if (num <= 0.0)
		{
			shift = default(SbV3);
			return false;
		}
		float num7 = 1f / (float)num;
		shift = new SbV3(num2 * num7, num3 * num7, num4 * num7);
		return true;
	}

	internal void UpdateEnvelope(float dt)
	{
		if (WholeShift(out var shift))
		{
			float num8 = (float)Math.Sqrt(shift.Sqr);
			float num9 = 1f - (float)Math.Exp((0f - Math.Max(0f, dt)) / ((num8 > ReferenceEnvelope) ? 0.12f : 3f));
			ReferenceEnvelope += (num8 - ReferenceEnvelope) * num9;
		}
	}

	internal void BuildPose(float amount, float envelopeDt = 0f)
	{
		Array.Copy(Drive.Rest, Pose.Rest, Drive.Rest.Length);
		Array.Copy(Drive.Tets, Pose.Tets, Drive.Tets.Length);
		Array.Copy(Drive.InvMass, Pose.InvMass, Drive.InvMass.Length);
		Pose.BeginZone();
		for (int i = 0; i < Q.Length; i++)
		{
			Pose.X[i] = Drive.X[i];
		}
		bool flag = DriveLayers != null && DriveLayers.AddRebound(Pose.X, ReboundGain, CurvatureGradient, ReboundProfile);
		if (envelopeDt > 0f)
		{
			UpdateEnvelope(envelopeDt);
		}
		bool flag2 = MotionProfile != null && MotionProfile.ApplyAmount(Pose.X, Drive.Rest, CurvatureGradient);
		float each = amount;
		if (amount > 1f)
		{
			double num2 = ReferenceEnvelope / Math.Max(0.012f, Drive.MotionScale * ((DriveLayers != null) ? 0.29f : 0.25f));
			double num3 = num2 * num2;
			double large = 1.0 + 8.0 * num3 * num3;
			if (Drive.SupportHz > 0f)
			{
				amount = 1f + (amount - 1f) / (float)Math.Sqrt(large);
			}
			float top = RoundTop + RoundFree / (float)large - 1f;
			each = (top > 1E-06f) ? (1f + top * (float)Math.Tanh((amount - 1f) / top)) : 1f;
		}
		AppliedAmount = amount;
		Pose.ZoneVolume = Drive.MeasureVolume();
		if (amount != 0f && (amount != 1f || flag || flag2) && Surface != null && Surface.Project(Pose.X, Drive.Rest, float.PositiveInfinity) > 0)
		{
			ProjectPose(float.PositiveInfinity);
		}
		if (amount != 1f)
		{
			SbV3[] x = Pose.X;
			SbV3[] rest = Drive.Rest;
			if (amount > each && WholeShift(out var whole))
			{
				whole *= amount - each;
				float[] motionWeight = Drive.MotionWeight;
				for (int j = 0; j < Q.Length; j++)
				{
					float w = motionWeight[j];
					x[j].x = rest[j].x + (x[j].x - rest[j].x) * each + whole.x * w;
					x[j].y = rest[j].y + (x[j].y - rest[j].y) * each + whole.y * w;
					x[j].z = rest[j].z + (x[j].z - rest[j].z) * each + whole.z * w;
				}
			}
			else
			{
				for (int j = 0; j < Q.Length; j++)
				{
					x[j].x = rest[j].x + (x[j].x - rest[j].x) * amount;
					x[j].y = rest[j].y + (x[j].y - rest[j].y) * amount;
					x[j].z = rest[j].z + (x[j].z - rest[j].z) * amount;
				}
			}
			Pose.ZoneVolume = Drive.TotalVolume + Math.Min(1f, amount) * (Pose.ZoneVolume - Drive.TotalVolume);
		}
		if (amount != 0f)
		{
			ProjectPose(GeometricStrainLimit, amount != 1f || flag || flag2);
		}
		if (amount != 0f && Contour != null && Contour.Project(Pose.X, Drive.Rest, CurvatureGradient) > 0)
		{
			Pose.ProtectOrientation(16);
		}
		if (MotionProfile != null && (flag2 || !MotionProfile.InertiaNeutral))
		{
			Pose.Diagnose();
			MotionProfile.ProtectFold(Pose);
		}
		if (KeepShape > 0f)
		{
			SbV3 az = Drive.AxisZ;
			float keep = Math.Min(1f, KeepShape) * 0.85f;
			SbV3[] px = Pose.X;
			SbV3[] pr = Drive.Rest;
			for (int kk = 0; kk < Q.Length; kk++)
			{
				float along = (px[kk].x - pr[kk].x) * az.x + (px[kk].y - pr[kk].y) * az.y + (px[kk].z - pr[kk].z) * az.z;
				if (along < 0f)
				{
					float cut = along * keep;
					px[kk].x -= az.x * cut;
					px[kk].y -= az.y * cut;
					px[kk].z -= az.z * cut;
				}
			}
		}
	}

	private void ProjectPose(float strainLimit, bool amplified = true)
	{
		double mass;
		SbV3 sbV = MeanPose(out mass);
		for (int i = 0; i < 8; i++)
		{
			int num = ((Curvature != null && !float.IsPositiveInfinity(strainLimit)) ? Curvature.Project(Pose.X, Drive.Rest) : 0);
			if (CurvatureGradient != null && !float.IsPositiveInfinity(strainLimit))
			{
				num += CurvatureGradient.Project(Pose.X, Drive.Rest);
			}
			int num2 = ((Surface != null) ? Surface.Project(Pose.X, Drive.Rest, strainLimit) : 0);
			if (i == 0 && num2 == 0 && num == 0 && !amplified)
			{
				return;
			}
			Pose.ProtectOrientation();
			Pose.ProjectZoneVolume(float.PositiveInfinity, 1f, geometric: true);
			if (mass > 0.0)
			{
				double mass2;
				SbV3 sbV2 = sbV - MeanPose(out mass2);
				SbV3[] x = Pose.X;
				bool[] pinned = Drive.Pinned;
				float[] motionWeight = Drive.MotionWeight;
				for (int j = 0; j < Q.Length; j++)
				{
					if (!pinned[j])
					{
						float num3 = motionWeight[j];
						x[j].x = x[j].x + sbV2.x * num3;
						x[j].y = x[j].y + sbV2.y * num3;
						x[j].z = x[j].z + sbV2.z * num3;
					}
				}
			}
			if (i >= 1 && (Surface == null || (Surface.MinJ > 0.48f && Surface.MaxStrain < strainLimit + 0.4f)))
			{
				break;
			}
		}
		Pose.ProtectOrientation(32);
	}

	private SbV3 MeanPose(out double mass)
	{
		mass = 0.0;
		float num = 0f;
		float num2 = 0f;
		float num3 = 0f;
		SbV3[] x = Pose.X;
		SbV3[] rest = Drive.Rest;
		float[] invMass = Drive.InvMass;
		float[] motionWeight = Drive.MotionWeight;
		for (int i = 0; i < Q.Length; i++)
		{
			if (invMass[i] > 0f)
			{
				float num4 = motionWeight[i];
				float num5 = num4 / invMass[i];
				mass += num5 * num4;
				num += (x[i].x - rest[i].x) * num5;
				num2 += (x[i].y - rest[i].y) * num5;
				num3 += (x[i].z - rest[i].z) * num5;
			}
		}
		if (!(mass > 0.0))
		{
			return default(SbV3);
		}
		float num6 = 1f / (float)mass;
		return new SbV3(num * num6, num2 * num6, num3 * num6);
	}

	/// <summary>The shape to show: the share mix of the way from the
	/// solve before the last one to the last one (SbVolume.GridSteps; 1 =
	/// the last solve itself).</summary>
	internal void Shown(SbV3[] into, float mix)
	{
		int n = Math.Min(into.Length, Q.Length);
		if (!(mix < 1f))
		{
			Array.Copy(Q, into, n);
			return;
		}
		for (int i = 0; i < n; i++)
		{
			SbV3 a = previousQ[i];
			SbV3 b = Q[i];
			into[i].x = a.x + (b.x - a.x) * mix;
			into[i].y = a.y + (b.y - a.y) * mix;
			into[i].z = a.z + (b.z - a.z) * mix;
		}
	}

	internal void Resolve(float dt)
	{
		SbV3[] x = Pose.X;
		SbV3[] rest = Drive.Rest;
		for (int l = 0; l < Q.Length; l++)
		{
			Q[l].x = x[l].x - rest[l].x;
			Q[l].y = x[l].y - rest[l].y;
			Q[l].z = x[l].z - rest[l].z;
		}
		MaxSpeed = 0f;
		float num = ((dt > 0f) ? (1f / dt) : 0f);
		for (int m = 0; m < Q.Length; m++)
		{
			float num2 = 0f;
			float num3 = 0f;
			float num4 = 0f;
			if (dt > 0f)
			{
				num2 = (Q[m].x - previousQ[m].x) * num;
				num3 = (Q[m].y - previousQ[m].y) * num;
				num4 = (Q[m].z - previousQ[m].z) * num;
			}
			Velocity[m].x = num2;
			Velocity[m].y = num3;
			Velocity[m].z = num4;
			MaxSpeed = Math.Max(MaxSpeed, (float)Math.Sqrt(num2 * num2 + num3 * num3 + num4 * num4));
		}
		Diagnose();
	}

	private void Diagnose()
	{
		MaxDisplacement = 0f;
		MinJ = float.MaxValue;
		for (int i = 0; i < Q.Length; i++)
		{
			float x = Q[i].x;
			float y = Q[i].y;
			float z = Q[i].z;
			MaxDisplacement = Math.Max(MaxDisplacement, (float)Math.Sqrt(x * x + y * y + z * z));
		}
		SbVolumeCore.Tet[] tets = Drive.Tets;
		SbV3[] rest = Drive.Rest;
		for (int j = 0; j < tets.Length; j++)
		{
			ref SbVolumeCore.Tet reference = ref tets[j];
			int a = reference.A;
			int b = reference.B;
			int c = reference.C;
			int d = reference.D;
			float num = rest[b].x + Q[b].x - rest[a].x - Q[a].x;
			float num2 = rest[b].y + Q[b].y - rest[a].y - Q[a].y;
			float num3 = rest[b].z + Q[b].z - rest[a].z - Q[a].z;
			float num4 = rest[c].x + Q[c].x - rest[a].x - Q[a].x;
			float num5 = rest[c].y + Q[c].y - rest[a].y - Q[a].y;
			float num6 = rest[c].z + Q[c].z - rest[a].z - Q[a].z;
			float num7 = rest[d].x + Q[d].x - rest[a].x - Q[a].x;
			float num8 = rest[d].y + Q[d].y - rest[a].y - Q[a].y;
			float num9 = rest[d].z + Q[d].z - rest[a].z - Q[a].z;
			float num10 = reference.Sign * (num * (num5 * num9 - num6 * num8) + num2 * (num6 * num7 - num4 * num9) + num3 * (num4 * num8 - num5 * num7)) / (6f * reference.Volume);
			MinJ = Math.Min(MinJ, num10);
		}
	}

	internal Snapshot Save()
	{
		Snapshot snapshot = new Snapshot();
		snapshot.Drive = Drive.Save();
		snapshot.DriveMemory = DriveMemory.Save();
		snapshot.LayerData = ((DriveLayers != null) ? DriveLayers.Save() : null);
		snapshot.ProfileData = ((ReboundProfile != null) ? ReboundProfile.Save() : null);
		snapshot.ReboundGain = ReboundGain;
		snapshot.ReboundVelocity = ReboundVelocity;
		snapshot.MotionProfileData = ((MotionProfile != null) ? MotionProfile.Save() : null);
		snapshot.Data = new SbV3[3][]
		{
			(SbV3[])Q.Clone(),
			(SbV3[])Velocity.Clone(),
			(SbV3[])previousQ.Clone()
		};
		snapshot.Amount = Amount;
		snapshot.AmountVelocity = AmountVelocity;
		snapshot.MaxSpeed = MaxSpeed;
		snapshot.Ready = Ready;
		snapshot.ReferenceEnvelope = ReferenceEnvelope;
		snapshot.AppliedAmount = AppliedAmount;
		snapshot.QuietTime = quietTime;
		return snapshot;
	}

	internal void Restore(Snapshot s)
	{
		Drive.Restore(s.Drive);
		DriveMemory.Restore(s.DriveMemory);
		if (MotionProfile != null && s.MotionProfileData != null)
		{
			MotionProfile.Restore(s.MotionProfileData);
			RefreshProfileMass();
		}
		if (DriveLayers != null && s.LayerData != null)
		{
			DriveLayers.Restore(s.LayerData);
		}
		if (ReboundProfile != null && s.ProfileData != null)
		{
			ReboundProfile.Restore(s.ProfileData);
		}
		ReboundGain = s.ReboundGain;
		ReboundVelocity = s.ReboundVelocity;
		SbV3[][] array = new SbV3[3][] { Q, Velocity, previousQ };
		for (int i = 0; i < array.Length; i++)
		{
			Array.Copy(s.Data[i], array[i], array[i].Length);
		}
		Amount = s.Amount;
		AmountVelocity = s.AmountVelocity;
		MaxSpeed = s.MaxSpeed;
		Ready = s.Ready;
		ReferenceEnvelope = s.ReferenceEnvelope;
		AppliedAmount = s.AppliedAmount;
		quietTime = s.QuietTime;
	}

	private void RefreshProfileMass()
	{
		DriveLayers.RefreshMassBasis(MotionProfile.InertiaNeutral);
	}
}
