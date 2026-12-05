using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace HS2Studio.SoftBody;

internal sealed class SbVolumeCore
{
	internal struct Tet
	{
		internal int A;

		internal int B;

		internal int C;

		internal int D;

		internal SbV3 G1;

		internal SbV3 G2;

		internal SbV3 G3;

		internal float Volume;

		internal float Stiffness;

		internal float GuardVolume;

		internal float TrustRadius;

		internal float ShearScale;

		internal float UpperChest;

		internal float Sign;

		internal double LH;

		internal double LD;

		internal double LS;

		internal float Grow;
	}

	internal sealed class Cell
	{
		internal int[] Nodes;

		internal int[] LocalTets;

		internal int FirstTet;

		internal int TetCount;

		internal float Volume;

		internal double Lambda;
	}

	internal sealed class Snapshot
	{
		internal SbV3[][] Data;

		internal bool Ready;

		internal int Resets;

		internal float MinJ;

		internal float MaxSpeed;

		internal float InputActivity;

		internal float HistoryStep;

		internal bool RebaseInput;
	}

	internal readonly SbV3[] Rest;

	internal readonly SbV3[] X;

	internal readonly SbV3[] Q;

	internal readonly SbV3[] Velocity;

	internal readonly SbV3[] PreviousTarget;

	internal readonly SbV3[] TargetVelocity;

	internal readonly SbV3[] Acceleration;

	internal readonly SbV3[] OldQ;

	internal readonly float[] InvMass;

	internal readonly float[] MotionWeight;

	internal float[] InertiaProfile;

	internal float ProfileModalInertia = 1f;

	internal readonly bool[] Pinned;

	internal readonly Tet[] Tets;

	internal readonly int[] Edges;

	internal float[] EdgeViscosityScale;

	internal readonly Cell[] Cells;

	private readonly SbV3[] cellGradient = new SbV3[8];

	private readonly SbV3[] zoneGradient;

	private readonly int[] boundary;

	internal bool ZonalVolume;

	internal float ZoneVolume;

	internal float[] ZoneWeight;

	private double zoneLambda;

	internal bool Ready;

	internal int Steps;

	internal int Resets;

	internal int Inverted;

	internal float RestMs;

	internal float MinJ = 1f;

	internal float MaxJ = 1f;

	internal float MaxDisplacement;

	internal float TotalVolume;

	internal Action<float> Contacts;

	internal SbV3 AxisX = new SbV3(1f, 0f, 0f);

	internal SbV3 AxisZ = new SbV3(0f, 0f, 1f);

	internal float Sway = 1f;

	internal float Stretch = 1f;

	internal float Squash = 1f;

	internal float Drag = 1.4f;

	internal float RecoilLoss;

	internal float MaxSpeed;

	internal float LocalBulk;

	internal float Hardening;

	internal float LargeMotionDamping;

	internal float MotionScale = 0.125f;

	internal float LastNonlinearDrag;

	internal float SimulationHz = 180f;

	/// <summary>Substeps for one frame (release 1.0 optimisation). The count
	/// used to follow the frame time alone (ceil(dt x Hz)), so a slow frame
	/// asked for MORE substeps and the next frame got slower still - one
	/// character on the C# kernels sank to 10 fps. Now never more than a
	/// 40 fps frame needs; below that each substep is simply longer.</summary>
	internal static int CappedSteps(float dt, float hz)
	{
		int want = (int)Math.Ceiling(dt * hz);
		int cap = Math.Max(1, (int)Math.Ceiling(hz / SbPerfTune.StepsCapFps));
		return Math.Max(1, Math.Min(cap, want));
	}

	internal float MotionTimeScale = 1f;

	internal float SupportHz;

	internal float ModalDamping;

	internal float ModalOmega;

	internal float ModalDecayRate = -1f;

	internal bool SecondOrder;

	private readonly SbV3[] historyQ;

	private readonly SbV3[] historyVelocity;

	private readonly SbV3[] stepVelocity;

	private readonly SbV3[] positionBase;

	private float historyStep;

	internal float InputResponseTime = 0.025f;

	internal float InputActivity;

	internal float InputForceScale = 1f;

	/// <summary>1.0.7: the largest input acceleration of the last step
	/// (m/s^2) - how hard the body moves this part right now.</summary>
	internal float InputPeak;

	/// <summary>1.0.7: extra velocity loss (1/s) while the body has been
	/// still for a while (SbVolumeMotion.Settle) - any swing left over dies
	/// out instead of ringing on.</summary>
	internal float SettleRate;

	internal SbV3 LoadGravity;

	internal float GravitySpan = 0.24f;

	internal float GravityOmegaSquared;

	internal bool WorkAwareDamping;

	internal Action<float> SurfaceElasticity;

	internal Action<float> Viscoelasticity;

	internal Action<float> InternalElasticity;

	internal Action<float> StructuredSupport;

	internal Action<float> InternalDamping;

	internal Action<float> BeginElasticity;

	internal Action EndElasticity;

	internal float FiberHardening;

	internal float FiberToe = 0.02f;

	private SbV3 supportLambda;

	private readonly float[] fiberLength;

	private readonly float[] fiberLambda;

	internal SbV3 GravityDirection = new SbV3(0f, -1f, 0f);

	internal bool AllowSleep;

	internal Action<float> ExternalForces;

	internal SbV3[] ExternalAcceleration;

	internal bool ExternalAwake;

	internal float ExternalHz;

	private float restDensity = 1000f;

	internal bool RebaseInput;

	internal float Density => restDensity;

	internal static float MaterialStiffness(float depth, float support, float surfaceRatio)
	{
		float num = Math.Max(0f, Math.Min(1f, depth));
		float num2 = 1f - num;
		float num3 = 1f + 8f * Math.Max(0f, Math.Min(1f, support)) * num2 * num2 * num2;
		float num4 = 1f / Math.Max(0.3f, Math.Min(3f, surfaceRatio));
		return num3 * (1f + (num4 - 1f) * num * num);
	}

	internal SbVolumeCore(SbV3[] rest, int[] indices, bool[] pins, int[] cellSizes = null)
	{
		int num = rest.Length;
		Rest = (SbV3[])rest.Clone();
		X = (SbV3[])rest.Clone();
		Q = new SbV3[num];
		Velocity = new SbV3[num];
		PreviousTarget = (SbV3[])rest.Clone();
		TargetVelocity = new SbV3[num];
		Acceleration = new SbV3[num];
		OldQ = new SbV3[num];
		historyQ = new SbV3[num];
		historyVelocity = new SbV3[num];
		stepVelocity = new SbV3[num];
		positionBase = new SbV3[num];
		Pinned = pins;
		InvMass = new float[num];
		MotionWeight = new float[num];
		Tets = new Tet[indices.Length / 4];
		zoneGradient = new SbV3[num];
		fiberLength = new float[num];
		fiberLambda = new float[num];
		for (int i = 0; i < num; i++)
		{
			MotionWeight[i] = ((!pins[i]) ? 1 : 0);
		}
		List<int> list = new List<int>();
		HashSet<long> hashSet = new HashSet<long>();
		for (int j = 0; j < Tets.Length; j++)
		{
			int num2 = j * 4;
			Tets[j] = new Tet
			{
				A = indices[num2],
				B = indices[num2 + 1],
				C = indices[num2 + 2],
				D = indices[num2 + 3],
				Stiffness = 1f,
				ShearScale = 1f
			};
			for (int k = 0; k < 4; k++)
			{
				for (int l = k + 1; l < 4; l++)
				{
					int num3 = Math.Min(indices[num2 + k], indices[num2 + l]);
					int num4 = Math.Max(indices[num2 + k], indices[num2 + l]);
					if (hashSet.Add(((long)num3 << 32) | (uint)num4))
					{
						list.Add(num3);
						list.Add(num4);
					}
				}
			}
		}
		Edges = list.ToArray();
		BakeRest(1000f);
		if (cellSizes == null)
		{
			if (Tets.Length % 6 != 0)
			{
				throw new InvalidOperationException("Volume cells require explicit grouping");
			}
			cellSizes = new int[Tets.Length / 6];
			for (int m = 0; m < cellSizes.Length; m++)
			{
				cellSizes[m] = 6;
			}
		}
		Cells = new Cell[cellSizes.Length];
		int num5 = 0;
		for (int n = 0; n < Cells.Length; n++)
		{
			List<int> list2 = new List<int>();
			int[] array = new int[cellSizes[n] * 4];
			for (int num6 = 0; num6 < array.Length; num6++)
			{
				int item = indices[num5 * 4 + num6];
				int num7 = list2.IndexOf(item);
				if (num7 < 0)
				{
					num7 = list2.Count;
					list2.Add(item);
				}
				array[num6] = num7;
			}
			if (list2.Count > 8)
			{
				throw new InvalidOperationException("Tissue pressure cell exceeds eight nodes");
			}
			Cells[n] = new Cell
			{
				Nodes = list2.ToArray(),
				LocalTets = array,
				FirstTet = num5,
				TetCount = cellSizes[n]
			};
			num5 += cellSizes[n];
		}
		if (num5 != Tets.Length)
		{
			throw new InvalidOperationException("Incomplete tissue pressure grouping");
		}
		BakeRest(1000f);
		Dictionary<string, int[]> dictionary = new Dictionary<string, int[]>();
		Dictionary<string, int> dictionary2 = new Dictionary<string, int>();
		Tet[] tets = Tets;
		for (int num8 = 0; num8 < tets.Length; num8++)
		{
			Tet tet = tets[num8];
			int[] array2 = new int[4] { tet.A, tet.B, tet.C, tet.D };
			for (int num9 = 0; num9 < 4; num9++)
			{
				int[] array3 = new int[3];
				int num10 = 0;
				for (int num11 = 0; num11 < 4; num11++)
				{
					if (num11 != num9)
					{
						array3[num10++] = array2[num11];
					}
				}
				Array.Sort(array3);
				string key = array3[0] + "," + array3[1] + "," + array3[2];
				if (dictionary2.ContainsKey(key))
				{
					dictionary2[key]++;
					continue;
				}
				dictionary2[key] = 1;
				if (SbV3.Dot(SbV3.Cross(Rest[array3[1]] - Rest[array3[0]], Rest[array3[2]] - Rest[array3[0]]), Rest[array2[num9]] - Rest[array3[0]]) > 0f)
				{
					int num12 = array3[1];
					array3[1] = array3[2];
					array3[2] = num12;
				}
				dictionary[key] = array3;
			}
		}
		List<int> list3 = new List<int>();
		foreach (KeyValuePair<string, int[]> item2 in dictionary)
		{
			if (dictionary2[item2.Key] == 1)
			{
				list3.AddRange(item2.Value);
			}
		}
		boundary = list3.ToArray();
	}

	internal void BakeRest(float density)
	{
		restDensity = density;
		Array.Clear(InvMass, 0, InvMass.Length);
		TotalVolume = 0f;
		for (int i = 0; i < Tets.Length; i++)
		{
			Tet tet = Tets[i];
			SbV3 sbV = Rest[tet.B] - Rest[tet.A];
			SbV3 sbV2 = Rest[tet.C] - Rest[tet.A];
			SbV3 sbV3 = Rest[tet.D] - Rest[tet.A];
			float num = SbV3.Dot(sbV, SbV3.Cross(sbV2, sbV3));
			if (Math.Abs(num) < 1E-15f)
			{
				throw new InvalidOperationException("Degenerate tissue rest tetrahedron");
			}
			tet.G1 = SbV3.Cross(sbV2, sbV3) / num;
			tet.G2 = SbV3.Cross(sbV3, sbV) / num;
			tet.G3 = SbV3.Cross(sbV, sbV2) / num;
			tet.Volume = Math.Abs(num) / 6f;
			tet.Sign = ((num > 0f) ? 1 : (-1));
			float num2 = tet.Volume * density * 0.25f;
			tet.TrustRadius = 0.4f * (float)Math.Pow(tet.Volume, 1.0 / 3.0);
			InvMass[tet.A] += num2;
			InvMass[tet.B] += num2;
			InvMass[tet.C] += num2;
			InvMass[tet.D] += num2;
			TotalVolume += tet.Volume;
			Tets[i] = tet;
		}
		for (int j = 0; j < InvMass.Length; j++)
		{
			InvMass[j] = (Pinned[j] ? 0f : (1f / Math.Max(1E-09f, InvMass[j])));
		}
		if (Cells != null)
		{
			for (int k = 0; k < Cells.Length; k++)
			{
				Cells[k].Volume = 0f;
				for (int l = 0; l < Cells[k].TetCount; l++)
				{
					Cells[k].Volume += Tets[Cells[k].FirstTet + l].Volume;
				}
			}
		}
		ZoneVolume = TotalVolume;
	}

	internal void SetDensity(float density)
	{
		if (density != restDensity)
		{
			float num = restDensity / density;
			for (int i = 0; i < InvMass.Length; i++)
			{
				InvMass[i] *= num;
			}
			restDensity = density;
		}
	}

	internal void Reset()
	{
		for (int i = 0; i < X.Length; i++)
		{
			X[i] = (PreviousTarget[i] = Rest[i]);
			Q[i] = (Velocity[i] = (TargetVelocity[i] = (Acceleration[i] = default(SbV3))));
		}
		InputActivity = 0f;
		historyStep = 0f;
		Ready = true;
		Resets++;
		RebaseInput = false;
	}

	internal Snapshot Save()
	{
		Snapshot snapshot = new Snapshot();
		snapshot.Data = new SbV3[9][]
		{
			(SbV3[])X.Clone(),
			(SbV3[])Q.Clone(),
			(SbV3[])Velocity.Clone(),
			(SbV3[])PreviousTarget.Clone(),
			(SbV3[])TargetVelocity.Clone(),
			(SbV3[])Acceleration.Clone(),
			(SbV3[])OldQ.Clone(),
			(SbV3[])historyQ.Clone(),
			(SbV3[])historyVelocity.Clone()
		};
		snapshot.Ready = Ready;
		snapshot.Resets = Resets;
		snapshot.MinJ = MinJ;
		snapshot.MaxSpeed = MaxSpeed;
		snapshot.InputActivity = InputActivity;
		snapshot.HistoryStep = historyStep;
		snapshot.RebaseInput = RebaseInput;
		return snapshot;
	}

	internal void Restore(Snapshot s)
	{
		SbV3[][] array = new SbV3[9][] { X, Q, Velocity, PreviousTarget, TargetVelocity, Acceleration, OldQ, historyQ, historyVelocity };
		for (int i = 0; i < array.Length; i++)
		{
			Array.Copy(s.Data[i], array[i], array[i].Length);
		}
		Ready = s.Ready;
		Resets = s.Resets;
		MinJ = s.MinJ;
		MaxSpeed = s.MaxSpeed;
		InputActivity = s.InputActivity;
		historyStep = s.HistoryStep;
		RebaseInput = s.RebaseInput;
	}

	internal static void Project(ref Tet t, SbV3[] x, float[] invMass, float mu, float lambda, float h, float hardening = 0f)
	{
		if (t.ShearScale > 0f)
		{
			mu *= t.ShearScale;
			hardening *= t.ShearScale;
		}
		if (t.UpperChest > 0f)
		{
			mu *= 1f + 5f * t.UpperChest;
			hardening += 6000f * t.UpperChest;
		}
		float num = invMass[t.A];
		float num2 = invMass[t.B];
		float num3 = invMass[t.C];
		float num4 = invMass[t.D];
		if (num + num2 + num3 + num4 == 0f)
		{
			return;
		}
		SbV3 sbV = x[t.A];
		SbV3 sbV2 = x[t.B];
		SbV3 sbV3 = x[t.C];
		SbV3 sbV4 = x[t.D];
		SbV3 sbV5 = t.G1;
		SbV3 sbV6 = t.G2;
		SbV3 sbV7 = t.G3;
		if (t.Grow > 0f)
		{
			float grow = t.Grow;
			sbV5 = new SbV3(sbV5.x * grow, sbV5.y * grow, sbV5.z * grow);
			sbV6 = new SbV3(sbV6.x * grow, sbV6.y * grow, sbV6.z * grow);
			sbV7 = new SbV3(sbV7.x * grow, sbV7.y * grow, sbV7.z * grow);
		}
		float num5 = sbV2.x - sbV.x;
		float num6 = sbV2.y - sbV.y;
		float num7 = sbV2.z - sbV.z;
		float num8 = sbV3.x - sbV.x;
		float num9 = sbV3.y - sbV.y;
		float num10 = sbV3.z - sbV.z;
		float num11 = sbV4.x - sbV.x;
		float num12 = sbV4.y - sbV.y;
		float num13 = sbV4.z - sbV.z;
		float num14 = num5 * sbV5.x + num8 * sbV6.x + num11 * sbV7.x;
		float num15 = num6 * sbV5.x + num9 * sbV6.x + num12 * sbV7.x;
		float num16 = num7 * sbV5.x + num10 * sbV6.x + num13 * sbV7.x;
		float num17 = num5 * sbV5.y + num8 * sbV6.y + num11 * sbV7.y;
		float num18 = num6 * sbV5.y + num9 * sbV6.y + num12 * sbV7.y;
		float num19 = num7 * sbV5.y + num10 * sbV6.y + num13 * sbV7.y;
		float num20 = num5 * sbV5.z + num8 * sbV6.z + num11 * sbV7.z;
		float num21 = num6 * sbV5.z + num9 * sbV6.z + num12 * sbV7.z;
		float num22 = num7 * sbV5.z + num10 * sbV6.z + num13 * sbV7.z;
		float num23 = num18 * num22 - num19 * num21;
		float num24 = num19 * num20 - num17 * num22;
		float num25 = num17 * num21 - num18 * num20;
		float num26 = num21 * num16 - num22 * num15;
		float num27 = num22 * num14 - num20 * num16;
		float num28 = num20 * num15 - num21 * num14;
		float num29 = num15 * num19 - num16 * num18;
		float num30 = num16 * num17 - num14 * num19;
		float num31 = num14 * num18 - num15 * num17;
		double num32 = num14 * num23 + num15 * num24 + num16 * num25;
		double num33 = Math.Min(0.0, num32 - 0.65);
		double num34 = 1.0 + 60.0 * num33 * num33;
		double num35 = num32 - 1.0 - (double)mu / (double)lambda + 20.0 * num33 * num33 * num33;
		double num36 = Math.Sqrt(Math.Max(1E-16, num14 * num14 + num15 * num15 + num16 * num16 + num17 * num17 + num18 * num18 + num19 * num19 + num20 * num20 + num21 * num21 + num22 * num22));
		float num37 = (float)(1.0 / num36);
		float num38 = (float)((double)(num23 * sbV5.x + num26 * sbV5.y + num29 * sbV5.z) * num34);
		float num39 = (num14 * sbV5.x + num17 * sbV5.y + num20 * sbV5.z) * num37;
		float num40 = (float)((double)(num24 * sbV5.x + num27 * sbV5.y + num30 * sbV5.z) * num34);
		float num41 = (num15 * sbV5.x + num18 * sbV5.y + num21 * sbV5.z) * num37;
		float num42 = (float)((double)(num25 * sbV5.x + num28 * sbV5.y + num31 * sbV5.z) * num34);
		float num43 = (num16 * sbV5.x + num19 * sbV5.y + num22 * sbV5.z) * num37;
		float num44 = (float)((double)(num23 * sbV6.x + num26 * sbV6.y + num29 * sbV6.z) * num34);
		float num45 = (num14 * sbV6.x + num17 * sbV6.y + num20 * sbV6.z) * num37;
		float num46 = (float)((double)(num24 * sbV6.x + num27 * sbV6.y + num30 * sbV6.z) * num34);
		float num47 = (num15 * sbV6.x + num18 * sbV6.y + num21 * sbV6.z) * num37;
		float num48 = (float)((double)(num25 * sbV6.x + num28 * sbV6.y + num31 * sbV6.z) * num34);
		float num49 = (num16 * sbV6.x + num19 * sbV6.y + num22 * sbV6.z) * num37;
		float num50 = (float)((double)(num23 * sbV7.x + num26 * sbV7.y + num29 * sbV7.z) * num34);
		float num51 = (num14 * sbV7.x + num17 * sbV7.y + num20 * sbV7.z) * num37;
		float num52 = (float)((double)(num24 * sbV7.x + num27 * sbV7.y + num30 * sbV7.z) * num34);
		float num53 = (num15 * sbV7.x + num18 * sbV7.y + num21 * sbV7.z) * num37;
		float num54 = (float)((double)(num25 * sbV7.x + num28 * sbV7.y + num31 * sbV7.z) * num34);
		float num55 = (num16 * sbV7.x + num19 * sbV7.y + num22 * sbV7.z) * num37;
		float num56 = 0f - (num38 + num44 + num50);
		float num57 = 0f - (num40 + num46 + num52);
		float num58 = 0f - (num42 + num48 + num54);
		float num59 = 0f - (num39 + num45 + num51);
		float num60 = 0f - (num41 + num47 + num53);
		float num61 = 0f - (num43 + num49 + num55);
		double num62 = 1.0 / ((double)lambda * (double)t.Stiffness * (double)t.Volume * (double)h * (double)h);
		double num63 = 1.0 / ((double)mu * (double)t.Stiffness * (double)t.Volume * (double)h * (double)h);
		double num64 = (double)num * (double)(num56 * num56 + num57 * num57 + num58 * num58) + (double)num2 * (double)(num38 * num38 + num40 * num40 + num42 * num42) + (double)num3 * (double)(num44 * num44 + num46 * num46 + num48 * num48) + (double)num4 * (double)(num50 * num50 + num52 * num52 + num54 * num54) + num62;
		double num65 = (double)num * (double)(num59 * num59 + num60 * num60 + num61 * num61) + (double)num2 * (double)(num39 * num39 + num41 * num41 + num43 * num43) + (double)num3 * (double)(num45 * num45 + num47 * num47 + num49 * num49) + (double)num4 * (double)(num51 * num51 + num53 * num53 + num55 * num55) + num63;
		double num66 = (double)num * (double)(num56 * num59 + num57 * num60 + num58 * num61) + (double)num2 * (double)(num38 * num39 + num40 * num41 + num42 * num43) + (double)num3 * (double)(num44 * num45 + num46 * num47 + num48 * num49) + (double)num4 * (double)(num50 * num51 + num52 * num53 + num54 * num55);
		double num67 = 0.0 - num35 - num62 * t.LH;
		double num68 = 0.0 - num36 - num63 * t.LD;
		double num69 = num64 * num65 - num66 * num66;
		if (!(num69 > 1E-20))
		{
			return;
		}
		double num70 = (num67 * num65 - num68 * num66) / num69;
		double num71 = (num68 * num64 - num67 * num66) / num69;
		double num72;
		double num73;
		if (num32 >= 0.2)
		{
			num72 = -2.0 * Math.Log(num32);
			num73 = -2.0 / num32;
		}
		else
		{
			double num74 = num32 - 0.2;
			num72 = -2.0 * Math.Log(0.2) - 10.0 * num74 + 25.0 * num74 * num74;
			num73 = -10.0 + 50.0 * num74;
		}
		double num75 = Math.Max(0.0, num36 * num36 - 3.0 + num72);
		double num76 = 2.0 * num36;
		double num77 = num73 / num34;
		double num78 = num77 * (num64 - num62) + num76 * num66;
		double num79 = num77 * num66 + num76 * (num65 - num63);
		double num80 = 2.0 / (((hardening > 0f) ? ((double)hardening) : (4.0 * (double)mu)) * (double)t.Stiffness * (double)t.Volume * (double)h * (double)h);
		double num81 = num77 * num77 * (num64 - num62) + num76 * num76 * (num65 - num63) + 2.0 * num77 * num76 * num66 + num80;
		double num82 = (num78 * num65 - num79 * num66) / num69;
		double num83 = (num79 * num64 - num78 * num66) / num69;
		double num84 = num81 - num78 * num82 - num79 * num83;
		double num85 = ((num84 > 1E-20) ? ((0.0 - num75 - num80 * t.LS - num78 * num70 - num79 * num71) / num84) : 0.0);
		num70 -= num82 * num85;
		num71 -= num83 * num85;
		double num86 = num70 + num77 * num85;
		double num87 = num71 + num76 * num85;
		double num88 = (double)num * ((double)num56 * num86 + (double)num59 * num87);
		double num89 = (double)num * ((double)num57 * num86 + (double)num60 * num87);
		double num90 = (double)num * ((double)num58 * num86 + (double)num61 * num87);
		double num91 = (double)num2 * ((double)num38 * num86 + (double)num39 * num87);
		double num92 = (double)num2 * ((double)num40 * num86 + (double)num41 * num87);
		double num93 = (double)num2 * ((double)num42 * num86 + (double)num43 * num87);
		double num94 = (double)num3 * ((double)num44 * num86 + (double)num45 * num87);
		double num95 = (double)num3 * ((double)num46 * num86 + (double)num47 * num87);
		double num96 = (double)num3 * ((double)num48 * num86 + (double)num49 * num87);
		double num97 = (double)num4 * ((double)num50 * num86 + (double)num51 * num87);
		double num98 = (double)num4 * ((double)num52 * num86 + (double)num53 * num87);
		double num99 = (double)num4 * ((double)num54 * num86 + (double)num55 * num87);
		double num100 = Math.Max(Math.Max(num88 * num88 + num89 * num89 + num90 * num90, num91 * num91 + num92 * num92 + num93 * num93), Math.Max(num94 * num94 + num95 * num95 + num96 * num96, num97 * num97 + num98 * num98 + num99 * num99));
		if (t.TrustRadius <= 0f)
		{
			t.TrustRadius = 0.4f * (float)Math.Pow(t.Volume, 1.0 / 3.0);
		}
		double num101 = t.TrustRadius;
		double num102 = 1.0 / Math.Sqrt(1.0 + num100 / (num101 * num101));
		if (!double.IsNaN(num102) && !double.IsInfinity(num100))
		{
			t.LH += num70 * num102;
			t.LD += num71 * num102;
			t.LS += num85 * num102;
			num70 = num86 * num102;
			num71 = num87 * num102;
			if (num > 0f)
			{
				x[t.A].x += (float)((double)num * ((double)num56 * num70 + (double)num59 * num71));
				x[t.A].y += (float)((double)num * ((double)num57 * num70 + (double)num60 * num71));
				x[t.A].z += (float)((double)num * ((double)num58 * num70 + (double)num61 * num71));
			}
			if (num2 > 0f)
			{
				x[t.B].x += (float)((double)num2 * ((double)num38 * num70 + (double)num39 * num71));
				x[t.B].y += (float)((double)num2 * ((double)num40 * num70 + (double)num41 * num71));
				x[t.B].z += (float)((double)num2 * ((double)num42 * num70 + (double)num43 * num71));
			}
			if (num3 > 0f)
			{
				x[t.C].x += (float)((double)num3 * ((double)num44 * num70 + (double)num45 * num71));
				x[t.C].y += (float)((double)num3 * ((double)num46 * num70 + (double)num47 * num71));
				x[t.C].z += (float)((double)num3 * ((double)num48 * num70 + (double)num49 * num71));
			}
			if (num4 > 0f)
			{
				x[t.D].x += (float)((double)num4 * ((double)num50 * num70 + (double)num51 * num71));
				x[t.D].y += (float)((double)num4 * ((double)num52 * num70 + (double)num53 * num71));
				x[t.D].z += (float)((double)num4 * ((double)num54 * num70 + (double)num55 * num71));
			}
		}
	}

	internal void Advance(float dt, float mu, float lambda, float viscosity, float inertia, int iterations)
	{
		if (!Ready)
		{
			Reset();
		}
		else
		{
			if (!(dt > 0f))
			{
				return;
			}
			if (MinJ < 0.25f)
			{
				iterations = Math.Max(iterations, 4);
			}
			float num = Math.Min(0.1f, dt);
			float num2 = 1f - (float)Math.Exp((0f - dt) / Math.Max(0.001f, InputResponseTime));
			float num3 = 1f / dt;
			SbV3 axisX = AxisX;
			SbV3 axisZ = AxisZ;
			float inputPeak = 0f;
			if (RebaseInput)
			{
				RebaseInput = false;
				for (int i = 0; i < X.Length; i++)
				{
					Acceleration[i] = default(SbV3);
					PreviousTarget[i] = Rest[i];
				}
			}
			else
			{
				for (int j = 0; j < X.Length; j++)
				{
					ref SbV3 reference = ref TargetVelocity[j];
					float num4 = (Rest[j].x - PreviousTarget[j].x) * num3;
					float num5 = (Rest[j].y - PreviousTarget[j].y) * num3;
					float num6 = (Rest[j].z - PreviousTarget[j].z) * num3;
					float num7 = reference.x + (num4 - reference.x) * num2;
					float num8 = reference.y + (num5 - reference.y) * num2;
					float num9 = reference.z + (num6 - reference.z) * num2;
					float num10 = (num7 - reference.x) * num3;
					float num11 = (num8 - reference.y) * num3;
					float num12 = (num9 - reference.z) * num3;
					float num13 = num10 * axisX.x + num11 * axisX.y + num12 * axisX.z;
					float num14 = num10 * axisZ.x + num11 * axisZ.y + num12 * axisZ.z;
					float num15 = num13 * (Sway - 1f);
					float num16 = num14 * (((num14 < 0f) ? Stretch : Squash) - 1f);
					Acceleration[j].x = (num10 + axisX.x * num15 + axisZ.x * num16) * InputForceScale;
					Acceleration[j].y = (num11 + axisX.y * num15 + axisZ.y * num16) * InputForceScale;
					Acceleration[j].z = (num12 + axisX.z * num15 + axisZ.z * num16) * InputForceScale;
					inputPeak = Math.Max(inputPeak, Acceleration[j].Sqr);
					reference.x = num7;
					reference.y = num8;
					reference.z = num9;
					PreviousTarget[j] = Rest[j];
				}
			}
			InputPeak = (float)Math.Sqrt(inputPeak);
			bool flag = !AllowSleep;
			if (ExternalAwake && ExternalForces != null)
			{
				flag = true;
			}
			int num17 = 0;
			while (!flag && num17 < X.Length)
			{
				SbV3 sbV = Q[num17];
				SbV3 sbV2 = Velocity[num17];
				SbV3 sbV3 = Acceleration[num17];
				flag = sbV.x * sbV.x + sbV.y * sbV.y + sbV.z * sbV.z > 1E-12f || sbV2.x * sbV2.x + sbV2.y * sbV2.y + sbV2.z * sbV2.z > 1E-10f || sbV3.x * sbV3.x + sbV3.y * sbV3.y + sbV3.z * sbV3.z > 1E-06f;
				num17++;
			}
			if (!flag)
			{
				for (int k = 0; k < X.Length; k++)
				{
					Q[k] = (Velocity[k] = default(SbV3));
					X[k] = Rest[k];
				}
				Steps = 0;
				historyStep = 0f;
				Diagnose();
				return;
			}
			long timestamp = Stopwatch.GetTimestamp();
			long num18 = 0L;
			long num19 = 0L;
			if (FiberHardening > 0f)
			{
				for (int l = 0; l < X.Length; l++)
				{
					fiberLength[l] = (float)Math.Sqrt((Rest[l] - Rest[0]).Sqr);
				}
			}
			float num20 = SbPerfTune.VolumeRate(SimulationHz);
			if (ExternalHz > num20 && ExternalAwake && ExternalForces != null)
			{
				num20 = ExternalHz;
			}
			Steps = CappedSteps(num, num20);
			float num21 = num / (float)Steps;
			float num22 = (float)Math.Exp((0f - num21) * (Drag + Math.Max(0f, SettleRate)));
			for (int num23 = 0; num23 < Steps; num23++)
			{
				float num24 = ((historyStep > 0f) ? (num21 / historyStep) : 0f);
				int num25;
				float num26;
				if (SecondOrder && num24 >= 0.8f)
				{
					num25 = ((num24 <= 1.25f) ? 1 : 0);
					if (num25 != 0)
					{
						num26 = num24 * num24 / (1f + 2f * num24);
						goto IL_05d1;
					}
				}
				else
				{
					num25 = 0;
				}
				num26 = 0f;
				goto IL_05d1;
				IL_05d1:
				float num27 = num26;
				float num28 = ((num25 != 0) ? (num21 * (1f + num24) / (1f + 2f * num24)) : num21);
				float num29 = 1f / (1f + Math.Max(0f, ModalDecayRate) * num28);
				float num30 = num28 * (float)Math.Sqrt(num29);
				float num31 = 1f + num27;
				float num32 = inertia * num28;
				float num33 = num22 * num29;
				SbV3 gravityDirection = GravityDirection;
				bool flag2 = ExternalAwake && ExternalForces != null && ExternalAcceleration != null && ExternalAcceleration.Length == X.Length;
				if (flag2)
				{
					ExternalForces(num28);
				}
				for (int m = 0; m < X.Length; m++)
				{
					OldQ[m] = Q[m];
					stepVelocity[m] = Velocity[m];
					ref SbV3 reference2 = ref positionBase[m];
					ref SbV3 reference3 = ref Velocity[m];
					reference2.x = Q[m].x * num31 - historyQ[m].x * num27;
					reference2.y = Q[m].y * num31 - historyQ[m].y * num27;
					reference2.z = Q[m].z * num31 - historyQ[m].z * num27;
					if (Pinned[m])
					{
						X[m] = Rest[m];
						reference3 = default(SbV3);
						continue;
					}
					reference3.x = (reference3.x * num31 - historyVelocity[m].x * num27 - Acceleration[m].x * num32) * num33;
					reference3.y = (reference3.y * num31 - historyVelocity[m].y * num27 - Acceleration[m].y * num32) * num33;
					reference3.z = (reference3.z * num31 - historyVelocity[m].z * num27 - Acceleration[m].z * num32) * num33;
					float num34 = 0f - (reference3.x * gravityDirection.x + reference3.y * gravityDirection.y + reference3.z * gravityDirection.z);
					if (num34 > 0f && RecoilLoss > 0f)
					{
						float num35 = 1f - (float)Math.Exp((0f - num21) * 7f * RecoilLoss * num34 / (num34 + 0.08f));
						reference3 += gravityDirection * (num34 * num35);
					}
					if (flag2)
					{
						SbV3 sbV4 = ExternalAcceleration[m];
						reference3.x += sbV4.x * num28;
						reference3.y += sbV4.y * num28;
						reference3.z += sbV4.z * num28;
					}
					X[m].x = Rest[m].x + reference2.x + reference3.x * num28;
					X[m].y = Rest[m].y + reference2.y + reference3.y * num28;
					X[m].z = Rest[m].z + reference2.z + reference3.z * num28;
				}
				for (int n = 0; n < Tets.Length; n++)
				{
					Tets[n].LH = (Tets[n].LD = (Tets[n].LS = 0.0));
				}
				Cell[] cells = Cells;
				for (int num36 = 0; num36 < cells.Length; num36++)
				{
					cells[num36].Lambda = 0.0;
				}
				zoneLambda = 0.0;
				if (BeginElasticity != null)
				{
					BeginElasticity(num21);
				}
				supportLambda = default(SbV3);
				if (FiberHardening > 0f)
				{
					Array.Clear(fiberLambda, 0, fiberLambda.Length);
				}
				for (int num37 = 0; num37 < iterations; num37++)
				{
					float lambda2 = ((LocalBulk > 0f) ? LocalBulk : (mu * 8f));
					long timestamp2 = Stopwatch.GetTimestamp();
					if (((num23 + num37) & 1) == 0)
					{
						for (int num38 = 0; num38 < Tets.Length; num38++)
						{
							Project(ref Tets[num38], X, InvMass, mu, lambda2, num30, Hardening);
						}
					}
					else
					{
						for (int num39 = Tets.Length - 1; num39 >= 0; num39--)
						{
							Project(ref Tets[num39], X, InvMass, mu, lambda2, num30, Hardening);
						}
					}
					long timestamp3 = Stopwatch.GetTimestamp();
					num18 += timestamp3 - timestamp2;
					if (StructuredSupport != null)
					{
						StructuredSupport(num30);
					}
					else if (SupportHz > 0f)
					{
						ProjectSupport(num30);
					}
					if (FiberHardening > 0f)
					{
						ProjectFibers(num30);
					}
					if (InternalElasticity != null)
					{
						InternalElasticity(num30);
					}
					if (SurfaceElasticity != null)
					{
						SurfaceElasticity(num30);
					}
					if (Viscoelasticity != null)
					{
						Viscoelasticity(num30);
					}
					if (ZonalVolume)
					{
						ProjectZoneVolume(lambda, num30);
					}
					else
					{
						for (int num40 = 0; num40 < Cells.Length; num40++)
						{
							ProjectCellVolume(num40, lambda, num30);
						}
					}
					if (Contacts != null)
					{
						Contacts(num21);
					}
					num19 += Stopwatch.GetTimestamp() - timestamp3;
				}
				ProtectOrientation(32);
				if (EndElasticity != null)
				{
					EndElasticity();
				}
				float num41 = 1f / num28;
				for (int num42 = 0; num42 < X.Length; num42++)
				{
					float num43 = X[num42].x - Rest[num42].x;
					float num44 = X[num42].y - Rest[num42].y;
					float num45 = X[num42].z - Rest[num42].z;
					Q[num42].x = num43;
					Q[num42].y = num44;
					Q[num42].z = num45;
					Velocity[num42].x = (num43 - positionBase[num42].x) * num41;
					Velocity[num42].y = (num44 - positionBase[num42].y) * num41;
					Velocity[num42].z = (num45 - positionBase[num42].z) * num41;
					historyQ[num42] = OldQ[num42];
					historyVelocity[num42] = stepVelocity[num42];
				}
				historyStep = num21;
				if (InternalDamping != null)
				{
					InternalDamping(num28);
				}
				DampInternal(num28, viscosity);
				float num46 = (float)Math.Sqrt(mu / restDensity) / (4f * Math.Max(0.03f, MotionScale));
				double num47 = 39.47841760435743 * (double)(num46 * num46 + SupportHz * SupportHz);
				if (ProfileModalInertia != 1f)
				{
					num47 /= (double)ProfileModalInertia;
				}
				ModalOmega = (float)Math.Sqrt(num47 + (double)GravityOmegaSquared);
				DampLargeMotion(num21, inertia, num28, baseIntegrated: true);
			}
			Diagnose();
			double num48 = 1000.0 / (double)Stopwatch.Frequency;
			RestMs = (float)((double)(Stopwatch.GetTimestamp() - timestamp - num18 - num19) * num48);
		}
	}

	internal void DampInternal(float h, float viscosity)
	{
		if (viscosity <= 0f)
		{
			return;
		}
		double num = 0.0;
		float num2 = 0f;
		float num3 = 0f;
		float num4 = 0f;
		if (SupportHz > 0f)
		{
			for (int i = 0; i < Velocity.Length; i++)
			{
				if (InvMass[i] > 0f)
				{
					float num5 = MotionWeight[i];
					float num6 = num5 / InvMass[i];
					num += (double)(num6 * num5);
					num2 += Velocity[i].x * num6;
					num3 += Velocity[i].y * num6;
					num4 += Velocity[i].z * num6;
				}
			}
		}
		SbV3 sbV = new SbV3(num2, num3, num4);
		if (num > 0.0)
		{
			float num7 = 1f / (float)num;
			sbV = new SbV3(num2 * num7, num3 * num7, num4 * num7);
			for (int j = 0; j < Velocity.Length; j++)
			{
				float num8 = MotionWeight[j];
				Velocity[j].x = Velocity[j].x - sbV.x * num8;
				Velocity[j].y = Velocity[j].y - sbV.y * num8;
				Velocity[j].z = Velocity[j].z - sbV.z * num8;
			}
		}
		float num9 = 1f - (float)Math.Exp((0f - viscosity) * h / 8f);
		for (int k = 0; k < Edges.Length; k += 2)
		{
			int num10 = Edges[k];
			int num11 = Edges[k + 1];
			float num12 = InvMass[num10];
			float num13 = InvMass[num11];
			float num14 = num12 + num13;
			if (num14 != 0f)
			{
				float num15 = X[num11].x - X[num10].x;
				float num16 = X[num11].y - X[num10].y;
				float num17 = X[num11].z - X[num10].z;
				float num18 = num15 * num15 + num16 * num16 + num17 * num17;
				if (!(num18 < 1E-16f))
				{
					float sqr = (Rest[num11] - Rest[num10]).Sqr;
					float num19 = (num18 - sqr) / Math.Max(1E-12f, num18 + sqr);
					float num20 = num19 * num19;
					float num21 = ((ModalDecayRate >= 0f) ? (0.03f + 0.97f * num20 / (num20 + 0.04f)) : 1f);
					float num22 = ((EdgeViscosityScale != null) ? EdgeViscosityScale[k / 2] : 1f);
					float num23 = num9 * num22 / (1f + num9 * (num22 - 1f));
					float num24 = ((Velocity[num11].x - Velocity[num10].x) * num15 + (Velocity[num11].y - Velocity[num10].y) * num16 + (Velocity[num11].z - Velocity[num10].z) * num17) * (num23 * num21) / (num18 * num14);
					Velocity[num10].x += num15 * num24 * num12;
					Velocity[num10].y += num16 * num24 * num12;
					Velocity[num10].z += num17 * num24 * num12;
					Velocity[num11].x -= num15 * num24 * num13;
					Velocity[num11].y -= num16 * num24 * num13;
					Velocity[num11].z -= num17 * num24 * num13;
				}
			}
		}
		if (!(num > 0.0))
		{
			return;
		}
		float num25 = 0f;
		float num26 = 0f;
		float num27 = 0f;
		for (int l = 0; l < Velocity.Length; l++)
		{
			if (InvMass[l] > 0f)
			{
				float num28 = MotionWeight[l] / InvMass[l];
				num25 += Velocity[l].x * num28;
				num26 += Velocity[l].y * num28;
				num27 += Velocity[l].z * num28;
			}
		}
		float num29 = 1f / (float)num;
		float num30 = sbV.x - num25 * num29;
		float num31 = sbV.y - num26 * num29;
		float num32 = sbV.z - num27 * num29;
		for (int m = 0; m < Velocity.Length; m++)
		{
			float num33 = MotionWeight[m];
			Velocity[m].x = Velocity[m].x + num30 * num33;
			Velocity[m].y = Velocity[m].y + num31 * num33;
			Velocity[m].z = Velocity[m].z + num32 * num33;
		}
	}



	internal void ProtectOrientation(int passes = 8)
	{
		int num = passes;
		SbV3[] x = X;
		float[] invMass = InvMass;
		bool[] pinned = Pinned;
		Tet[] tets = Tets;
		int num2 = tets.Length;
		for (int i = 0; i < num; i++)
		{
			int num3 = 0;
			for (int j = 0; j < num2; j++)
			{
				ref Tet reference = ref tets[((i & 1) == 0) ? j : (num2 - 1 - j)];
				if (invMass[reference.A] + invMass[reference.B] + invMass[reference.C] + invMass[reference.D] == 0f)
				{
					continue;
				}
				ref SbV3 reference2 = ref x[reference.A];
				ref SbV3 reference3 = ref x[reference.B];
				ref SbV3 reference4 = ref x[reference.C];
				ref SbV3 reference5 = ref x[reference.D];
				float num4 = reference3.x - reference2.x;
				float num5 = reference3.y - reference2.y;
				float num6 = reference3.z - reference2.z;
				float num7 = reference4.x - reference2.x;
				float num8 = reference4.y - reference2.y;
				float num9 = reference4.z - reference2.z;
				float num10 = reference5.x - reference2.x;
				float num11 = reference5.y - reference2.y;
				float num12 = reference5.z - reference2.z;
				float num13 = reference.Sign / (6f * Math.Max(reference.Volume, reference.GuardVolume));
				float num14 = (num4 * (num8 * num12 - num9 * num11) + num5 * (num9 * num10 - num7 * num12) + num6 * (num7 * num11 - num8 * num10)) * num13;
				if (!(num14 >= 0.28f))
				{
					SbV3 sbV = new SbV3(num4, num5, num6);
					SbV3 sbV2 = new SbV3(num7, num8, num9);
					SbV3 sbV3 = new SbV3(num10, num11, num12);
					SbV3 sbV4 = SbV3.Cross(sbV2, sbV3) * num13;
					SbV3 sbV5 = SbV3.Cross(sbV3, sbV) * num13;
					SbV3 sbV6 = SbV3.Cross(sbV, sbV2) * num13;
					SbV3 sbV7 = (sbV4 + sbV5 + sbV6) * -1f;
					float num15 = ((!pinned[reference.A]) ? 1 : 0);
					float num16 = ((!pinned[reference.B]) ? 1 : 0);
					float num17 = ((!pinned[reference.C]) ? 1 : 0);
					float num18 = ((!pinned[reference.D]) ? 1 : 0);
					float num19 = num15 * sbV7.Sqr + num16 * sbV4.Sqr + num17 * sbV5.Sqr + num18 * sbV6.Sqr;
					if (!(num19 < 1E-16f))
					{
						float num20 = (0.3f - num14) / num19;
						x[reference.A] = x[reference.A] + sbV7 * (num15 * num20);
						x[reference.B] = x[reference.B] + sbV4 * (num16 * num20);
						x[reference.C] = x[reference.C] + sbV5 * (num17 * num20);
						x[reference.D] = x[reference.D] + sbV6 * (num18 * num20);
						num3++;
					}
				}
			}
			if (num3 != 0)
			{
				if (i + 1 == num && num < 512 && HasUnsafeOrientation())
				{
					num = Math.Min(512, num + 32);
				}
				continue;
			}
			break;
		}
	}

	private bool HasUnsafeOrientation()
	{
		for (int i = 0; i < Tets.Length; i++)
		{
			ref Tet reference = ref Tets[i];
			SbV3 a = X[reference.B] - X[reference.A];
			SbV3 a2 = X[reference.C] - X[reference.A];
			SbV3 b = X[reference.D] - X[reference.A];
			if (reference.Sign * SbV3.Dot(a, SbV3.Cross(a2, b)) < 0.6f * Math.Max(reference.Volume, reference.GuardVolume))
			{
				return true;
			}
		}
		return false;
	}

	private void ProjectFibers(float h)
	{
		for (int i = 0; i < X.Length; i++)
		{
			if (Pinned[i] || !(fiberLength[i] > 0.005f))
			{
				continue;
			}
			SbV3 sbV = X[i] - Rest[0];
			float num = (float)Math.Sqrt(sbV.Sqr);
			float num2 = fiberLength[i];
			float num3 = Math.Max(0f, num / num2 - 1f - FiberToe);
			if (num3 != 0f || fiberLambda[i] != 0f)
			{
				float num4 = 2f * num3 / num2;
				float num5 = 1f / (InvMass[i] * restDensity);
				if (InertiaProfile != null)
				{
					num5 /= InertiaProfile[i];
				}
				double num6 = 2.0 / ((double)FiberHardening * (double)num5 * (double)h * (double)h);
				double num7 = ((double)((0f - num3) * num3) - num6 * (double)fiberLambda[i]) / ((double)(InvMass[i] * num4 * num4) + num6);
				fiberLambda[i] += (float)num7;
				if (num > 1E-08f)
				{
					X[i] += sbV * (float)((double)(InvMass[i] * num4) * num7 / (double)num);
				}
			}
		}
	}

	private void ProjectSupport(float h)
	{
		double num = 0.0;
		SbV3 sbV = default(SbV3);
		for (int i = 0; i < X.Length; i++)
		{
			if (InvMass[i] > 0f)
			{
				float num2 = MotionWeight[i];
				float num3 = num2 / InvMass[i];
				num += (double)(num3 * num2);
				sbV += (X[i] - Rest[i]) * num3;
			}
		}
		if (num <= 0.0)
		{
			return;
		}
		sbV /= (float)num;
		float num4 = (float)Math.PI * 2f * SupportHz;
		float num5 = 1f / (num4 * num4 * h * h);
		SbV3 sbV2 = (sbV + supportLambda * num5) * (-1f / (1f + num5));
		supportLambda += sbV2;
		for (int j = 0; j < X.Length; j++)
		{
			if (!Pinned[j])
			{
				X[j] += sbV2 * MotionWeight[j];
			}
		}
	}

	internal void DampLargeMotion(float h, float inertia = 0f, float lossStep = -1f, bool baseIntegrated = false)
	{
		LastNonlinearDrag = 0f;
		if (LargeMotionDamping <= 0f && SupportHz <= 0f)
		{
			return;
		}
		double num = 0.0;
		float num2 = 0f;
		float num3 = 0f;
		float num4 = 0f;
		float num5 = 0f;
		float num6 = 0f;
		float num7 = 0f;
		float num8 = 0f;
		float num9 = 0f;
		float num10 = 0f;
		for (int i = 0; i < Q.Length; i++)
		{
			if (InvMass[i] > 0f)
			{
				float num11 = MotionWeight[i];
				float num12 = num11 / InvMass[i];
				num += (double)(num12 * num11);
				num2 += Q[i].x * num12;
				num3 += Q[i].y * num12;
				num4 += Q[i].z * num12;
				num5 += Velocity[i].x * num12;
				num6 += Velocity[i].y * num12;
				num7 += Velocity[i].z * num12;
				float num13 = num12 * (0f - inertia);
				num8 += Acceleration[i].x * num13;
				num9 += Acceleration[i].y * num13;
				num10 += Acceleration[i].z * num13;
			}
		}
		if (!(num <= 0.0))
		{
			float num14 = 1f / (float)num;
			SbV3 sbV = new SbV3(num2 * num14, num3 * num14, num4 * num14);
			SbV3 a = new SbV3(num5 * num14, num6 * num14, num7 * num14);
			SbV3 b = new SbV3(num8 * num14, num9 * num14, num10 * num14);
			double num15 = Math.Max(0.1, MotionTimeScale);
			double num16 = ((SupportHz > 0f) ? ((double)(1f / Math.Max(1f, ModalOmega))) : (0.045 / num15));
			double num17 = Math.Max(0.01, (double)MotionScale * 0.22);
			double num18 = ((double)sbV.Sqr + num16 * num16 * (double)a.Sqr) / (num17 * num17);
			double num19 = num18 * num18;
			double num20 = Math.Max(0f, SbV3.Dot(a, b));
			double num21 = num20 / (num20 + 0.2 * (double)Math.Max(1f, ModalOmega) * ((double)a.Sqr + 0.0004) + 1E-12);
			InputActivity += (float)((num21 - (double)InputActivity) * (1.0 - Math.Exp((double)(0f - h) / ((num21 > (double)InputActivity) ? 0.035 : 0.12))));
			double num22 = (WorkAwareDamping ? (0.16 + 0.84 * (double)InputActivity) : 1.0);
			LastNonlinearDrag = ((SupportHz > 0f) ? ((float)((double)((ModalDecayRate >= 0f) ? 0f : (2f * ModalOmega * ModalDamping)) + (double)(ModalOmega * LargeMotionDamping * LargeMotionDamping) * num22 * num18 / (1.0 + num18))) : ((float)((double)(140f * LargeMotionDamping) * num15 * num19 / (1.0 + num19))));
			float num23 = ((lossStep > 0f) ? lossStep : h);
			float num24 = 1f - (float)Math.Exp((0f - num23) * LastNonlinearDrag);
			float num25 = ((ModalDecayRate >= 0f && !baseIntegrated) ? ((float)Math.Exp((0f - num23) * ModalDecayRate)) : 1f);
			for (int j = 0; j < Velocity.Length; j++)
			{
				float num26 = MotionWeight[j] * num24;
				ref SbV3 reference = ref Velocity[j];
				reference.x = (reference.x - a.x * num26) * num25;
				reference.y = (reference.y - a.y * num26) * num25;
				reference.z = (reference.z - a.z * num26) * num25;
			}
		}
	}

	internal float MeasureVolume()
	{
		double num = 0.0;
		SbV3 sbV = X[0];
		for (int i = 0; i < boundary.Length; i += 3)
		{
			SbV3 sbV2 = X[boundary[i]];
			SbV3 sbV3 = X[boundary[i + 1]];
			SbV3 sbV4 = X[boundary[i + 2]];
			float num2 = sbV2.x - sbV.x;
			float num3 = sbV2.y - sbV.y;
			float num4 = sbV2.z - sbV.z;
			float num5 = sbV3.x - sbV.x;
			float num6 = sbV3.y - sbV.y;
			float num7 = sbV3.z - sbV.z;
			float num8 = sbV4.x - sbV.x;
			float num9 = sbV4.y - sbV.y;
			float num10 = sbV4.z - sbV.z;
			num += (double)((num2 * (num6 * num10 - num7 * num9) + num3 * (num7 * num8 - num5 * num10) + num4 * (num5 * num9 - num6 * num8)) / 6f);
		}
		return (float)num;
	}

	internal void BeginZone()
	{
		zoneLambda = 0.0;
	}

	internal void ProjectZoneVolume(float bulk, float h, bool geometric = false)
	{
		Array.Clear(zoneGradient, 0, zoneGradient.Length);
		double num = 0.0;
		SbV3 sbV = X[0];
		for (int i = 0; i < boundary.Length; i += 3)
		{
			int num2 = boundary[i];
			int num3 = boundary[i + 1];
			int num4 = boundary[i + 2];
			float num5 = X[num2].x - sbV.x;
			float num6 = X[num2].y - sbV.y;
			float num7 = X[num2].z - sbV.z;
			float num8 = X[num3].x - sbV.x;
			float num9 = X[num3].y - sbV.y;
			float num10 = X[num3].z - sbV.z;
			float num11 = X[num4].x - sbV.x;
			float num12 = X[num4].y - sbV.y;
			float num13 = X[num4].z - sbV.z;
			float num14 = (num9 * num13 - num10 * num12) / 6f;
			float num15 = (num10 * num11 - num8 * num13) / 6f;
			float num16 = (num8 * num12 - num9 * num11) / 6f;
			float num17 = (num12 * num7 - num13 * num6) / 6f;
			float num18 = (num13 * num5 - num11 * num7) / 6f;
			float num19 = (num11 * num6 - num12 * num5) / 6f;
			float num20 = (num6 * num10 - num7 * num9) / 6f;
			float num21 = (num7 * num8 - num5 * num10) / 6f;
			float num22 = (num5 * num9 - num6 * num8) / 6f;
			num += (double)(num5 * num14 + num6 * num15 + num7 * num16);
			zoneGradient[num2].x += num14;
			zoneGradient[num2].y += num15;
			zoneGradient[num2].z += num16;
			zoneGradient[num3].x += num17;
			zoneGradient[num3].y += num18;
			zoneGradient[num3].z += num19;
			zoneGradient[num4].x += num20;
			zoneGradient[num4].y += num21;
			zoneGradient[num4].z += num22;
		}
		double num23 = ZoneVolume / (bulk * h * h);
		double num24 = num23;
		float[] zoneWeight = ZoneWeight;
		if (zoneWeight != null && zoneWeight.Length == X.Length)
		{
			for (int j = 0; j < X.Length; j++)
			{
				num24 += (double)((geometric ? ((float)((!Pinned[j]) ? 1 : 0)) : InvMass[j]) * zoneWeight[j] * zoneGradient[j].Sqr);
			}
			if (!(num24 < 1E-20))
			{
				double num25 = (0.0 - (num - (double)ZoneVolume) - num23 * zoneLambda) / num24;
				zoneLambda += num25;
				for (int k = 0; k < X.Length; k++)
				{
					X[k] += zoneGradient[k] * (float)((double)((geometric ? ((float)((!Pinned[k]) ? 1 : 0)) : InvMass[k]) * zoneWeight[k]) * num25);
				}
			}
			return;
		}
		for (int l = 0; l < X.Length; l++)
		{
			num24 += (double)((geometric ? ((float)((!Pinned[l]) ? 1 : 0)) : InvMass[l]) * zoneGradient[l].Sqr);
		}
		if (!(num24 < 1E-20))
		{
			double num26 = (0.0 - (num - (double)ZoneVolume) - num23 * zoneLambda) / num24;
			zoneLambda += num26;
			for (int m = 0; m < X.Length; m++)
			{
				X[m] += zoneGradient[m] * (float)((double)(geometric ? ((float)((!Pinned[m]) ? 1 : 0)) : InvMass[m]) * num26);
			}
		}
	}

	internal void ProjectCellVolume(int index, float bulk, float h)
	{
		Cell cell = Cells[index];
		Array.Clear(cellGradient, 0, 8);
		double num = 0.0;
		for (int i = 0; i < cell.TetCount; i++)
		{
			ref Tet reference = ref Tets[cell.FirstTet + i];
			float num2 = X[reference.B].x - X[reference.A].x;
			float num3 = X[reference.B].y - X[reference.A].y;
			float num4 = X[reference.B].z - X[reference.A].z;
			float num5 = X[reference.C].x - X[reference.A].x;
			float num6 = X[reference.C].y - X[reference.A].y;
			float num7 = X[reference.C].z - X[reference.A].z;
			float num8 = X[reference.D].x - X[reference.A].x;
			float num9 = X[reference.D].y - X[reference.A].y;
			float num10 = X[reference.D].z - X[reference.A].z;
			float num11 = reference.Sign / 6f;
			float num12 = (num6 * num10 - num7 * num9) * num11;
			float num13 = (num7 * num8 - num5 * num10) * num11;
			float num14 = (num5 * num9 - num6 * num8) * num11;
			float num15 = (num9 * num4 - num10 * num3) * num11;
			float num16 = (num10 * num2 - num8 * num4) * num11;
			float num17 = (num8 * num3 - num9 * num2) * num11;
			float num18 = (num3 * num7 - num4 * num6) * num11;
			float num19 = (num4 * num5 - num2 * num7) * num11;
			float num20 = (num2 * num6 - num3 * num5) * num11;
			num += (double)(num2 * num12 + num3 * num13 + num4 * num14);
			int num21 = i * 4;
			int num22 = cell.LocalTets[num21];
			int num23 = cell.LocalTets[num21 + 1];
			int num24 = cell.LocalTets[num21 + 2];
			int num25 = cell.LocalTets[num21 + 3];
			cellGradient[num22].x -= num12 + num15 + num18;
			cellGradient[num23].x += num12;
			cellGradient[num24].x += num15;
			cellGradient[num25].x += num18;
			cellGradient[num22].y -= num13 + num16 + num19;
			cellGradient[num23].y += num13;
			cellGradient[num24].y += num16;
			cellGradient[num25].y += num19;
			cellGradient[num22].z -= num14 + num17 + num20;
			cellGradient[num23].z += num14;
			cellGradient[num24].z += num17;
			cellGradient[num25].z += num20;
		}
		double num26 = (double)cell.Volume / ((double)bulk * (double)h * (double)h);
		double num27 = num26;
		for (int j = 0; j < cell.Nodes.Length; j++)
		{
			num27 += (double)(InvMass[cell.Nodes[j]] * cellGradient[j].Sqr);
		}
		if (!(num27 < 1E-24))
		{
			double num28 = (0.0 - (num - (double)cell.Volume) - num26 * cell.Lambda) / num27;
			cell.Lambda += num28;
			for (int k = 0; k < cell.Nodes.Length; k++)
			{
				int num29 = cell.Nodes[k];
				float num30 = (float)((double)InvMass[num29] * num28);
				X[num29].x += cellGradient[k].x * num30;
				X[num29].y += cellGradient[k].y * num30;
				X[num29].z += cellGradient[k].z * num30;
			}
		}
	}

	internal void Diagnose()
	{
		MinJ = float.MaxValue;
		MaxJ = float.MinValue;
		Inverted = 0;
		MaxDisplacement = 0f;
		MaxSpeed = 0f;
		for (int i = 0; i < Q.Length; i++)
		{
			SbV3 sbV = Q[i];
			SbV3 sbV2 = Velocity[i];
			MaxDisplacement = Math.Max(MaxDisplacement, (float)Math.Sqrt(sbV.x * sbV.x + sbV.y * sbV.y + sbV.z * sbV.z));
			MaxSpeed = Math.Max(MaxSpeed, (float)Math.Sqrt(sbV2.x * sbV2.x + sbV2.y * sbV2.y + sbV2.z * sbV2.z));
		}
		for (int j = 0; j < Tets.Length; j++)
		{
			ref Tet reference = ref Tets[j];
			SbV3 sbV3 = X[reference.A];
			SbV3 sbV4 = X[reference.B];
			SbV3 sbV5 = X[reference.C];
			SbV3 sbV6 = X[reference.D];
			float num = sbV4.x - sbV3.x;
			float num2 = sbV4.y - sbV3.y;
			float num3 = sbV4.z - sbV3.z;
			float num4 = sbV5.x - sbV3.x;
			float num5 = sbV5.y - sbV3.y;
			float num6 = sbV5.z - sbV3.z;
			float num7 = sbV6.x - sbV3.x;
			float num8 = sbV6.y - sbV3.y;
			float num9 = sbV6.z - sbV3.z;
			float num10 = (num * (num5 * num9 - num6 * num8) + num2 * (num6 * num7 - num4 * num9) + num3 * (num4 * num8 - num5 * num7)) * reference.Sign / (6f * reference.Volume);
			MinJ = Math.Min(MinJ, num10);
			MaxJ = Math.Max(MaxJ, num10);
			if (num10 <= 0f)
			{
				Inverted++;
			}
		}
	}
}
