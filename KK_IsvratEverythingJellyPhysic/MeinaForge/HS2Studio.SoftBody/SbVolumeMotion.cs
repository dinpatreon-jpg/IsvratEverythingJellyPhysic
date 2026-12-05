using System;
using System.Diagnostics;

namespace HS2Studio.SoftBody;

internal sealed class SbVolumeMotion
{
	internal sealed class Snapshot
	{
		internal SbVolumeCore.Snapshot Drive;

		internal SbVolumeCore.Snapshot Body;

		internal SbV3[][] Data;

		internal SbV3[] LayerData;

		internal float[] ProfileData;

		internal float[] MotionProfileData;

		internal double[] DriveMemory;

		internal double[] BodyMemory;

		internal float Amount;

		internal float AmountVelocity;

		internal float MaxSpeed;

		internal float ReferenceEnvelope;

		internal float AppliedAmount;

		internal float ReboundGain;

		internal float ReboundVelocity;

		internal bool Ready;
	}

	internal readonly SbVolumeCore Drive;

	internal readonly SbVolumeCore Body;

	internal readonly SbVolumeCore Pose;

	internal readonly SbMembrane DriveSkin;

	internal readonly SbMembrane BodySkin;

	internal readonly SbRheology DriveMemory;

	internal readonly SbRheology BodyMemory;

	internal SbTissueStructure DriveStructure;

	internal SbTissueStructure BodyStructure;

	internal SbLayeredSupport DriveLayers;

	internal SbLayeredSupport BodyLayers;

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

	internal float PoseCorrectionRms;

	internal int ContactSteps;

	internal float ContactMs;

	internal float MaxDisplacement;

	internal float MinJ = 1f;

	internal float MaxJ = 1f;

	internal SbSurfaceGuard Surface;

	internal SbCurvatureGuard Curvature;

	internal SbCurvatureGradient CurvatureGradient;

	internal SbContourGuard Contour;

	internal float GeometricStrainLimit = 1.6f;

	/// <summary>1.0.11: share (0..1) of the drawn breast's backward motion
	/// toward the chest that is taken out - the breast swings and sways but
	/// does not go flat. Only the drawn pose; the motion itself is unchanged.</summary>
	internal float KeepShape;

	/// <summary>1.0.7: how long the body has been still (s), from the drive's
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
		else if (peak > WakeAccel || Drive.ExternalAwake)
		{
			// Moving again, or something pushes it: its swing is its own.
			quietTime = 0f;
		}
		float k = (quietTime - SettleDelay) / SettleRamp;
		Drive.SettleRate = (k <= 0f) ? 0f : (SettleMax * Math.Min(1f, k));
	}

	internal SbVolumeMotion(SbV3[] rest, int[] indices, bool[] pins, int[] cells)
	{
		Drive = new SbVolumeCore(rest, indices, pins, cells);
		Body = new SbVolumeCore(rest, indices, pins, cells);
		Pose = new SbVolumeCore(rest, indices, pins, cells);
		DriveSkin = new SbMembrane(Drive);
		BodySkin = new SbMembrane(Body);
		DriveMemory = new SbRheology(Drive);
		BodyMemory = new SbRheology(Body);
		Drive.ZonalVolume = (Body.ZonalVolume = true);
		Drive.SurfaceElasticity = delegate(float h)
		{
			DriveSkin.Project(h);
		};
		Body.SurfaceElasticity = delegate(float h)
		{
			BodySkin.Project(h);
		};
		Drive.Viscoelasticity = DriveMemory.Project;
		Body.Viscoelasticity = BodyMemory.Project;
		Drive.EndElasticity = DriveMemory.End;
		Body.EndElasticity = BodyMemory.End;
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
		Body.BeginElasticity = delegate(float h)
		{
			BodySkin.Begin();
			BodyMemory.Begin(h);
			if (BodyStructure != null)
			{
				BodyStructure.Begin();
			}
			if (BodyLayers != null)
			{
				BodyLayers.Begin();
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
		BodyStructure.Configure(contrast, fibers, mu, hardening);
	}

	private void EnsureStructure(SbVolumeCage cage)
	{
		if (DriveStructure == null)
		{
			DriveStructure = new SbTissueStructure(Drive, DriveMemory, cage);
			BodyStructure = new SbTissueStructure(Body, BodyMemory, cage);
			Drive.InternalElasticity = DriveStructure.Project;
			Body.InternalElasticity = BodyStructure.Project;
		}
	}

	internal void ConfigureAnatomy(SbVolumeCage cage, float mobility, float vertical, float horizontal, float forward, SbVolumeMaterial material, float variation = 65f, float localResponse = 50f)
	{
		EnsureStructure(cage);
		DriveStructure.ConfigureSpatial(variation, localResponse, material.Mu, material.Hardening);
		BodyStructure.ConfigureSpatial(variation, localResponse, material.Mu, material.Hardening);
		DriveStructure.SetChestSupport(cage.ChestSupport);
		BodyStructure.SetChestSupport(cage.ChestSupport);
		if (DriveLayers == null)
		{
			Array.Copy(Drive.MotionWeight, Body.MotionWeight, Drive.MotionWeight.Length);
			Body.SetDensity(Drive.Density);
			DriveLayers = new SbLayeredSupport(Drive, cage);
			BodyLayers = new SbLayeredSupport(Body, cage);
			ReboundProfile = new SbReboundProfile(cage);
			MotionProfile = new SbMotionProfile(cage, Drive);
			Curvature = new SbCurvatureGuard(cage);
			CurvatureGradient = new SbCurvatureGradient(cage);
			Drive.StructuredSupport = DriveLayers.Project;
			Body.StructuredSupport = BodyLayers.Project;
			Drive.InternalDamping = DriveLayers.Dissipate;
			Body.InternalDamping = BodyLayers.Dissipate;
		}
		DriveLayers.ConfigureDirections(mobility, vertical, horizontal, forward);
		BodyLayers.ConfigureDirections(mobility, vertical, horizontal, forward);
		DriveSkin.DirectionalStiffness = (BodySkin.DirectionalStiffness = DriveLayers.DirectionalStiffness);
		Drive.FiberToe = (Body.FiberToe = 0.2f);
	}

	internal void Reset(float amount)
	{
		Amount = Math.Max(0f, Math.Min(6f, amount));
		AmountVelocity = 0f;
		Ready = true;
		ReferenceEnvelope = 0f;
		AppliedAmount = Amount;
		ReboundGain = Math.Max(0f, Math.Min(2f, ReboundAmount));
		ReboundVelocity = 0f;
		if (DriveLayers != null)
		{
			DriveLayers.Reset();
			BodyLayers.Reset();
		}
		if (ReboundProfile != null)
		{
			ReboundProfile.Reset();
		}
		Drive.Reset();
		DriveMemory.Reset();
		BodyMemory.Reset();
		Body.Ready = false;
		quietTime = 0f;
		Drive.SettleRate = 0f;
		MaxSpeed = 0f;
		MinJ = 1f;
		MaxJ = 1f;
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
		amount = Math.Max(0f, Math.Min(6f, amount));
		float num = Math.Max(0f, Math.Min(0.1f, dt));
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
		Drive.AllowSleep = true;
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
		SbV3[] x = Pose.X;
		SbV3[] rest = Drive.Rest;
		SbV3[] q = Body.Q;
		bool ready = Body.Ready;
		for (int i = 0; i < Q.Length; i++)
		{
			previousQ[i] = Q[i];
			float num10 = 0f;
			float num11 = 0f;
			float num12 = 0f;
			if (ready)
			{
				num10 = q[i].x;
				num11 = q[i].y;
				num12 = q[i].z;
			}
			Q[i].x = x[i].x - rest[i].x + num10;
			Q[i].y = x[i].y - rest[i].y + num11;
			Q[i].z = x[i].z - rest[i].z + num12;
		}
	}

	internal void UpdateEnvelope(float dt)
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
		if (!(num <= 0.0))
		{
			float num7 = 1f / (float)num;
			float num8 = (float)Math.Sqrt(new SbV3(num2 * num7, num3 * num7, num4 * num7).Sqr);
			float num9 = 1f - (float)Math.Exp((0f - Math.Max(0f, dt)) / ((num8 > ReferenceEnvelope) ? 0.12f : 3f));
			ReferenceEnvelope += (num8 - ReferenceEnvelope) * num9;
		}
	}

	internal void BuildPose(float amount, float envelopeDt = 0f)
	{
		float num = amount;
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
		if (amount > 1f && Drive.SupportHz > 0f)
		{
			double num2 = ReferenceEnvelope / Math.Max(0.012f, Drive.MotionScale * ((DriveLayers != null) ? 0.29f : 0.25f));
			double num3 = num2 * num2;
			amount = 1f + (amount - 1f) / (float)Math.Sqrt(1.0 + 8.0 * num3 * num3);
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
			for (int j = 0; j < Q.Length; j++)
			{
				x[j].x = rest[j].x + (x[j].x - rest[j].x) * amount;
				x[j].y = rest[j].y + (x[j].y - rest[j].y) * amount;
				x[j].z = rest[j].z + (x[j].z - rest[j].z) * amount;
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
		double num4 = 0.0;
		SbV3[] x2 = Pose.X;
		SbV3[] q = Pose.Q;
		SbV3[] rest2 = Drive.Rest;
		SbV3[] q2 = Drive.Q;
		for (int k = 0; k < Q.Length; k++)
		{
			float num5 = x2[k].x - rest2[k].x;
			float num6 = x2[k].y - rest2[k].y;
			float num7 = x2[k].z - rest2[k].z;
			q[k].x = num5;
			q[k].y = num6;
			q[k].z = num7;
			float num8 = num5 - q2[k].x * num;
			float num9 = num6 - q2[k].y * num;
			float num10 = num7 - q2[k].z * num;
			num4 += (double)(num8 * num8 + num9 * num9 + num10 * num10);
		}
		PoseCorrectionRms = (float)Math.Sqrt(num4 / (double)Q.Length);
		Pose.Diagnose();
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

	internal void Resolve(float dt, float mu, float bulk, float viscosity, bool hasContacts)
	{
		long timestamp = Stopwatch.GetTimestamp();
		bool flag = false;
		if (Body.Ready)
		{
			for (int i = 0; i < Q.Length; i++)
			{
				if (flag)
				{
					break;
				}
				flag = Body.Q[i].Sqr > 1E-12f || Body.Velocity[i].Sqr > 1E-10f;
			}
		}
		ContactSteps = 0;
		if (hasContacts || flag)
		{
			Array.Copy(Pose.X, Body.Rest, Q.Length);
			Array.Copy(Drive.Tets, Body.Tets, Drive.Tets.Length);
			Body.BakeRest(Drive.Density);
			for (int j = 0; j < Body.Tets.Length; j++)
			{
				Body.Tets[j].GuardVolume = Drive.Tets[j].Volume;
			}
			Array.Copy(Drive.InvMass, Body.InvMass, Drive.InvMass.Length);
			Array.Copy(Drive.MotionWeight, Body.MotionWeight, Drive.MotionWeight.Length);
			Body.LocalBulk = Drive.LocalBulk;
			Body.Hardening = Drive.Hardening;
			Body.Drag = Drive.Drag;
			Body.LargeMotionDamping = Drive.LargeMotionDamping;
			Body.SimulationHz = Drive.SimulationHz;
			Body.MotionTimeScale = Drive.MotionTimeScale;
			Body.SupportHz = Drive.SupportHz;
			Body.ModalDamping = Drive.ModalDamping;
			Body.ModalDecayRate = Drive.ModalDecayRate;
			Body.SecondOrder = Drive.SecondOrder;
			Body.FiberHardening = Drive.FiberHardening;
			Body.FiberToe = Drive.FiberToe;
			Body.AxisX = Drive.AxisX;
			Body.AxisZ = Drive.AxisZ;
			Body.MotionScale = Drive.MotionScale;
			Body.RecoilLoss = 0f;
			Body.AllowSleep = false;
			Body.InputResponseTime = Drive.InputResponseTime;
			Body.WorkAwareDamping = Drive.WorkAwareDamping;
			BodyMemory.Modulus = DriveMemory.Modulus;
			BodyMemory.RelaxationTime = DriveMemory.RelaxationTime;
			BodySkin.Refit();
			BodyMemory.Refit();
			if (BodyStructure != null)
			{
				BodyStructure.Refit();
			}
			if (BodyLayers != null)
			{
				BodyLayers.Refit(mu);
			}
			if (!Body.Ready)
			{
				Body.Reset();
				BodyMemory.Reset();
			}
			Body.Advance(dt, mu, bulk, viscosity, 0f, 2);
			ContactSteps = Body.Steps;
			for (int k = 0; k < Q.Length; k++)
			{
				Q[k] = Pose.X[k] - Drive.Rest[k] + Body.Q[k];
			}
		}
		else
		{
			Body.Ready = false;
			SbV3[] x = Pose.X;
			SbV3[] rest = Drive.Rest;
			for (int l = 0; l < Q.Length; l++)
			{
				Q[l].x = x[l].x - rest[l].x;
				Q[l].y = x[l].y - rest[l].y;
				Q[l].z = x[l].z - rest[l].z;
			}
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
		ContactMs = (float)((double)(Stopwatch.GetTimestamp() - timestamp) * 1000.0 / (double)Stopwatch.Frequency);
	}

	private void Diagnose()
	{
		MaxDisplacement = 0f;
		MinJ = float.MaxValue;
		MaxJ = float.MinValue;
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
			MaxJ = Math.Max(MaxJ, num10);
		}
	}

	internal Snapshot Save()
	{
		Snapshot snapshot = new Snapshot();
		snapshot.Drive = Drive.Save();
		snapshot.Body = Body.Save();
		snapshot.DriveMemory = DriveMemory.Save();
		snapshot.BodyMemory = BodyMemory.Save();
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
		return snapshot;
	}

	internal void Restore(Snapshot s)
	{
		Drive.Restore(s.Drive);
		Body.Restore(s.Body);
		DriveMemory.Restore(s.DriveMemory);
		BodyMemory.Restore(s.BodyMemory);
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
	}

	private void RefreshProfileMass()
	{
		Body.SetDensity(Drive.Density);
		Array.Copy(Drive.InvMass, Body.InvMass, Drive.InvMass.Length);
		Body.InertiaProfile = Drive.InertiaProfile;
		DriveLayers.RefreshMassBasis(MotionProfile.InertiaNeutral);
		BodyLayers.RefreshMassBasis(MotionProfile.InertiaNeutral);
	}
}
