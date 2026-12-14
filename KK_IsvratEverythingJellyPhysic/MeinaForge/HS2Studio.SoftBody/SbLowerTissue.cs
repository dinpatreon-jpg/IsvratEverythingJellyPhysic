using System;
using UnityEngine;
using System.Collections.Generic;

namespace HS2Studio.SoftBody;

internal sealed class SbLowerTissue
{
	private sealed class NearGrid
	{
		private readonly int Cells;

		private readonly SbV3[] pts;

		private readonly SbV3 lo;

		private readonly float h;

		private readonly int nx;

		private readonly int ny;

		private readonly int nz;

		private readonly int[] start;

		private readonly int[] items;

		private readonly float[] kd = new float[8];

		private readonly bool plain;

		internal NearGrid(SbV3[] points, int cells)
		{
			Cells = cells;
			pts = points;
			if (pts.Length == 0)
			{
				return;
			}
			SbV3[] array = pts;
			for (int i = 0; i < array.Length; i++)
			{
				SbV3 sbV = array[i];
				if (!Finite(sbV.x) || !Finite(sbV.y) || !Finite(sbV.z))
				{
					plain = true;
					return;
				}
			}
			SbV3 sbV2 = (lo = pts[0]);
			array = pts;
			for (int i = 0; i < array.Length; i++)
			{
				SbV3 sbV3 = array[i];
				lo = new SbV3(Math.Min(lo.x, sbV3.x), Math.Min(lo.y, sbV3.y), Math.Min(lo.z, sbV3.z));
				sbV2 = new SbV3(Math.Max(sbV2.x, sbV3.x), Math.Max(sbV2.y, sbV3.y), Math.Max(sbV2.z, sbV3.z));
			}
			float num = Math.Max(sbV2.x - lo.x, Math.Max(sbV2.y - lo.y, sbV2.z - lo.z));
			if (!Finite(num))
			{
				plain = true;
				return;
			}
			h = ((num > 0f) ? (num / (float)Cells) : 1f);
			if (!(h >= 1E-30f) || !Finite(h))
			{
				plain = true;
				return;
			}
			nx = Dim(sbV2.x - lo.x);
			ny = Dim(sbV2.y - lo.y);
			nz = Dim(sbV2.z - lo.z);
			start = new int[nx * ny * nz + 1];
			items = new int[pts.Length];
			int[] array2 = new int[pts.Length];
			for (int j = 0; j < pts.Length; j++)
			{
				array2[j] = Cell(pts[j]);
				start[array2[j] + 1]++;
			}
			for (int k = 0; k < nx * ny * nz; k++)
			{
				start[k + 1] += start[k];
			}
			int[] array3 = (int[])start.Clone();
			for (int l = 0; l < pts.Length; l++)
			{
				items[array3[array2[l]]++] = l;
			}
		}

		private static bool Finite(float v)
		{
			if (!float.IsNaN(v))
			{
				return !float.IsInfinity(v);
			}
			return false;
		}

		private int Dim(float e)
		{
			return Math.Max(1, Math.Min(Cells + 2, (int)(e / h) + 1));
		}

		private static int Clip(double c, int n)
		{
			if (!(c < 0.0))
			{
				if (!(c >= (double)n))
				{
					return (int)c;
				}
				return n - 1;
			}
			return 0;
		}

		private int Cell(SbV3 q)
		{
			return (Clip(Math.Floor((double)(q.z - lo.z) / (double)h), nz) * ny + Clip(Math.Floor((double)(q.y - lo.y) / (double)h), ny)) * nx + Clip(Math.Floor((double)(q.x - lo.x) / (double)h), nx);
		}

		internal void Near(SbV3 p, int k, List<int> result)
		{
			result.Clear();
			if (plain || pts.Length <= k || k > kd.Length || float.IsNaN(p.x + p.y + p.z))
			{
				All(result);
				return;
			}
			double num = Math.Floor((double)(p.x - lo.x) / (double)h);
			double num2 = Math.Floor((double)(p.y - lo.y) / (double)h);
			double num3 = Math.Floor((double)(p.z - lo.z) / (double)h);
			if (Math.Abs(num) > 1000000.0 || Math.Abs(num2) > 1000000.0 || Math.Abs(num3) > 1000000.0)
			{
				All(result);
				return;
			}
			int num4 = (int)num;
			int num5 = (int)num2;
			int num6 = (int)num3;
			int num7 = Math.Max(Math.Max(Math.Abs(num4), Math.Abs(num4 - nx)), Math.Max(Math.Max(Math.Abs(num5), Math.Abs(num5 - ny)), Math.Max(Math.Abs(num6), Math.Abs(num6 - nz)))) + 1;
			for (int i = 0; i < k; i++)
			{
				kd[i] = float.MaxValue;
			}
			for (int j = Math.Max(Math.Max(Gap(num4, nx), Gap(num5, ny)), Gap(num6, nz)); j <= num7; j++)
			{
				Ring(num4, num5, num6, j, p, k);
				double num8 = (double)j * (double)h;
				if (kd[k - 1] < float.MaxValue && (double)kd[k - 1] <= num8 * num8)
				{
					break;
				}
			}
			float num9 = kd[k - 1] * 1.0001f + 1E-30f;
			double num10 = Math.Ceiling((Math.Sqrt(kd[k - 1]) * 1.001 + 1E-06) / (double)h) + 1.0;
			if (!(num10 <= (double)num7) || float.IsInfinity(num9))
			{
				All(result);
				return;
			}
			int num11 = (int)num10;
			for (int l = Math.Max(0, num6 - num11); l <= Math.Min(nz - 1, num6 + num11); l++)
			{
				for (int m = Math.Max(0, num5 - num11); m <= Math.Min(ny - 1, num5 + num11); m++)
				{
					for (int n = Math.Max(0, num4 - num11); n <= Math.Min(nx - 1, num4 + num11); n++)
					{
						int num12 = (l * ny + m) * nx + n;
						for (int num13 = start[num12]; num13 < start[num12 + 1]; num13++)
						{
							int num14 = items[num13];
							if (!((pts[num14] - p).Sqr > num9))
							{
								result.Add(num14);
							}
						}
					}
				}
			}
			result.Sort();
		}

		private void All(List<int> result)
		{
			for (int i = 0; i < pts.Length; i++)
			{
				result.Add(i);
			}
		}

		private static int Gap(int c, int n)
		{
			if (c >= 0)
			{
				if (c < n)
				{
					return 0;
				}
				return c - n + 1;
			}
			return -c;
		}

		private void Ring(int cx, int cy, int cz, int R, SbV3 p, int k)
		{
			int num = cx - R;
			int num2 = cx + R;
			int num3 = cy - R;
			int num4 = cy + R;
			int num5 = cz - R;
			int num6 = cz + R;
			int xa = Math.Max(0, num);
			int xb = Math.Min(nx - 1, num2);
			int num7 = Math.Max(0, num3);
			int num8 = Math.Min(ny - 1, num4);
			bool flag = (num >= 0 && num < nx) || (num2 >= 0 && num2 < nx);
			for (int i = Math.Max(0, num5); i <= Math.Min(nz - 1, num6); i++)
			{
				if (i == num5 || i == num6)
				{
					for (int j = num7; j <= num8; j++)
					{
						Row(i, j, xa, xb, p, k);
					}
					continue;
				}
				if (num3 >= 0 && num3 < ny)
				{
					Row(i, num3, xa, xb, p, k);
				}
				if (num4 != num3 && num4 >= 0 && num4 < ny)
				{
					Row(i, num4, xa, xb, p, k);
				}
				if (!flag)
				{
					continue;
				}
				for (int l = Math.Max(num7, num3 + 1); l <= Math.Min(num8, num4 - 1); l++)
				{
					if (num >= 0 && num < nx)
					{
						Offer((i * ny + l) * nx + num, p, k);
					}
					if (num2 != num && num2 >= 0 && num2 < nx)
					{
						Offer((i * ny + l) * nx + num2, p, k);
					}
				}
			}
		}

		private void Row(int z, int y, int xa, int xb, SbV3 p, int k)
		{
			for (int i = xa; i <= xb; i++)
			{
				Offer((z * ny + y) * nx + i, p, k);
			}
		}

		private void Offer(int c, SbV3 p, int k)
		{
			for (int i = start[c]; i < start[c + 1]; i++)
			{
				float sqr = (pts[items[i]] - p).Sqr;
				if (!(sqr >= kd[k - 1]))
				{
					int num = k - 1;
					while (num > 0 && kd[num - 1] > sqr)
					{
						kd[num] = kd[num - 1];
						num--;
					}
					kd[num] = sqr;
				}
			}
		}
	}

	internal readonly int J;

	internal readonly int A;

	internal readonly int N;

	internal readonly int L;

	internal readonly int ML;

	internal readonly int JA;

	/// <summary>The same tissue lattice around another limb
	/// segment instead of hip -> knee. 0 = the original hip/butt/thigh model,
	/// 1 = calf (knee -> ankle), 2 = upper arm, 3 = forearm. Any segment has no
	/// butt part: no fold, butt weights 0, every node uses the segment's own
	/// settings as "thigh" settings.</summary>
	internal readonly int Segment;

	internal bool Calf => Segment != 0;

	/// <summary>The arm parts (2 upper arm, 3 forearm): they lie along X in
	/// the bind pose, the side comes from the bones (L/R) and there is no body
	/// midline to keep the tissue off. Sleeves follow them (SbSkin), the
	/// arms' contact mask.</summary>
	internal bool ArmMode => Segment == 2 || Segment == 3;

	/// <summary>One whole ring of flesh (the arms, the belly): both sides in
	/// one lattice, no cut and no hold at the body's midline.</summary>
	internal bool FullRing => Segment >= 2;

	/// <summary>The drive's velocity and acceleration smoothing, s, at any
	/// frame rate (see PrepareFrame)...</summary>
	internal const float DriveTauV = 1f / 60f;

	internal const float DriveTauA = 1.5f / 60f;

	/// <summary>...and, live below 60 fps, at least this many frames of the
	/// rate in use.</summary>
	internal static float DriveFramesV = 1f;

	internal static float DriveFramesA = 1.5f;

	/// <summary>Node speed (lattice units per second) under which a lattice
	/// counts as quiet for its sleep rule (SleepNow); the self-test reads it.</summary>
	internal static float SleepSpeed = 0.002f;

	internal readonly float[] SectionS;

	internal readonly SbV3[] Rest;

	internal readonly SbV3[] Radial;

	internal readonly SbV3[] CoreRest;

	internal readonly bool[] Virtual;

	internal readonly bool[] Pinned;

	internal readonly float[] SCoord;

	/// <summary>AxialProfile per node, from Configure.</summary>
	private float[] axial;

	/// <summary>The share of its push along the bone a node keeps against
	/// its push across it, from Configure: 1 but above the knee, where the
	/// push along the bone fades sooner (AxialProfile against
	/// AcrossProfile).</summary>
	private float[] alongShare;

	/// <summary>Volume compliance factor per hex (JointVolumeSoft towards
	/// a joint), from Configure.</summary>
	private float[] hexSoft;

	/// <summary>Each node's axis-spring softness for the substep in hand
	/// (the room knee, the preload, the ceiling), read once where the node
	/// starts the substep - see Step.</summary>
	private float[] axisSoft;

	/// <summary>How far the simulation stands ahead of the frame (s): the
	/// substeps have one fixed length (Step), the last one runs past the
	/// frame's time, and the frames until then only move the skin between
	/// the last two substep states.</summary>
	private float stepAhead;

	/// <summary>The length of the last substep run (Step, showMix).</summary>
	private float shownSub;

	/// <summary>The substep length of the last solve, seconds.</summary>
	internal float LastSub;

	/// <summary>How much of a substep's hardening read - the edges' lock
	/// (strain^8, edgeLock) and the axis spring's softness (the room knee,
	/// the ceiling, axisSoft) - comes from where the node stands now; the
	/// rest is what the last substeps read. Read afresh every substep, the
	/// hardening is read at the predicted position, where the load's
	/// velocity over one substep has carried the node 2-4 mm past its rest
	/// (a hanging arm sits a quarter turn from its bind pose, 1.4 g against
	/// the springs): an edge strained a tenth more is nearly twice as
	/// stiff and pulls the node back twice as hard, the next prediction
	/// lands short and the edge is soft again - three passes, cut off,
	/// leave the node 1.5 mm to one side on odd substeps and to the other
	/// on even ones, a two-substep cycle that never decays: 5 units/s at a
	/// 10 ms substep, 13 at 17 ms (the substep squared, like the load's
	/// travel), nothing on the thighs and the belly, which rest near their
	/// bind pose with no load. Read over several substeps the hardening is
	/// one value through the cycle and the cycle has nothing to feed on:
	/// the arms rest at 0.001 units/s and sleep. At 0.15 the read spans six
	/// or seven substeps; a violent motion still gets most of the change
	/// within a few frames. The running amplitudes
	/// are those of the fresh read (tune latlock 1 to compare).</summary>
	internal static float LockBlend = 0.15f;

	/// <summary>Self-test probe: one node (WaveNode) written to Wave at every
	/// phase of every substep - its displacement against the node under it,
	/// the axis spring's softness and its speed - for WaveLeft substeps.</summary>
	internal int WaveNode = -1;

	internal System.Text.StringBuilder Wave;

	internal int WaveLeft;

	private void WaveRow(string phase, int k)
	{
		int n = WaveNode;
		float rx = U[n].x;
		float ry = U[n].y;
		float rz = U[n].z;
		if (n >= JA)
		{
			rx -= U[n - JA].x;
			ry -= U[n - JA].y;
			rz -= U[n - JA].z;
		}
		Wave.Append(k).Append(',').Append(Steps).Append(',').Append(phase).Append(',')
			.Append(Fmt(rx)).Append(',').Append(Fmt(ry)).Append(',').Append(Fmt(rz)).Append(',')
			.Append(Fmt((float)Math.Sqrt(rx * rx + ry * ry + rz * rz))).Append(',')
			.Append(Fmt(axisSoft[n])).Append(',').Append(Fmt((float)Math.Sqrt(Velocity[n].Sqr))).Append(',')
			.Append(Fmt(lambdaAxis[n * 3])).Append(',').Append(Fmt(lambdaAxis[n * 3 + 1])).Append(',').Append(Fmt(lambdaAxis[n * 3 + 2])).Append('\n');
	}

	/// <summary>Self-test record (skinrec), once: the lattice's size, every
	/// node's room, drive gain, mass switch and ceiling, and the skin's map
	/// onto the nodes.</summary>
	internal void RecHeader(System.IO.BinaryWriter w)
	{
		w.Write(N);
		w.Write(J);
		w.Write(A);
		w.Write(L);
		w.Write(JA);
		w.Write(ML);
		for (int i = 0; i < N; i++)
		{
			w.Write(uLim[i]);
			w.Write(gainArr[i]);
			w.Write(invMass[i]);
			w.Write(cap[i]);
		}
		int nv = SkinVertex.Length;
		w.Write(nv);
		for (int i = 0; i < nv; i++)
		{
			w.Write(SkinVertex[i]);
			w.Write(SkinScale[i]);
			w.Write((SkinLimit != null && i < SkinLimit.Length) ? SkinLimit[i] : 0f);
		}
		for (int i = 0; i <= nv; i++)
		{
			w.Write(SkinStart[i]);
		}
		int nw = SkinStart[nv];
		w.Write(nw);
		for (int i = 0; i < nw; i++)
		{
			w.Write(SkinNode[i]);
			w.Write(SkinWeight[i]);
		}
	}

	/// <summary>Self-test record (skinrec), every frame: the step the
	/// lattice ran and each node's state before and after its last substep,
	/// its drive (now and its slow part) and its speed.</summary>
	internal void RecState(System.IO.BinaryWriter w)
	{
		w.Write(LastDt);
		w.Write(Steps);
		w.Write(LastSub);
		w.Write(showMix);
		w.Write(stepAhead);
		w.Write(skinLimitScale);
		for (int i = 0; i < N; i++)
		{
			RecV(w, U[i]);
			RecV(w, old[i]);
			RecV(w, accel[i]);
			RecV(w, accLP2[i]);
			RecV(w, Velocity[i]);
		}
	}

	private static void RecV(System.IO.BinaryWriter w, SbV3 v)
	{
		w.Write(v.x);
		w.Write(v.y);
		w.Write(v.z);
	}

	/// <summary>Where between the last two substep states the skin is drawn
	/// (SkinField): the simulation runs in whole substeps and up to one ahead
	/// of the frame (stepAhead), so the skin is read at the frame's own time,
	/// between the state before the last substep (old) and after it (U).
	/// 1 when the simulation stands exactly at the frame's time.</summary>
	private float showMix = 1f;

	internal readonly float[] Theta;

	internal readonly float[] MidDistance;

	internal readonly float[] Thickness;

	internal readonly float[] ButtWeight;

	internal readonly float[] ButtOwner;

	internal readonly float[] OwnerBack;

	internal readonly float[] NodeMass;

	internal readonly int[] NodeBones;

	internal readonly float[] NodeBoneWeights;

	internal SbV3 Hip;

	internal SbV3 Knee;

	internal SbV3 AxisX;

	internal SbV3 AxisY;

	internal SbV3 AxisZ;

	internal float Length;

	internal readonly int[] SkinVertex;

	internal readonly int[] SkinStart;

	internal readonly int[] SkinNode;

	internal readonly float[] SkinWeight;

	internal readonly float[] SkinScale;

	/// <summary>Per skin vertex: its distance from the limb's axis at rest
	/// (the inward limit, SkinInShare).</summary>
	internal readonly float[] SkinRadius;

	/// <summary>Per skin vertex of the belly: its distance over the surface
	/// to the still skin at the region's edge (the ribs above, the pelvis
	/// below); null on the limbs (AlongSlope).</summary>
	private readonly float[] skinEdgeDistance;

	/// <summary>The most the belly's skin slides along the spine, as a share
	/// of its distance to the still skin at the region's edge. The pelvis
	/// under the belly does not move; skin that slides down towards it by
	/// more than the distance it has folds over the still skin, and by most
	/// of it stands as a ledge on the hips, close to a right angle in
	/// profile. The skin's ceiling (SkinLimit) grows with the part's
	/// strength and holds the swing's size, not this: the room along the
	/// surface is the distance itself, whatever the strength. A soft limit
	/// (the slide over (1 + (slide / room)^4)^(1/4)): a slide of half the
	/// room passes whole, the room itself is never reached. The motion
	/// across the spine - forward, back, sideways - is not touched
	/// (self-test: tune alongslope).</summary>
	internal static float AlongSlope = 0.35f;

	internal readonly SbV3[] U;

	internal readonly SbV3[] Velocity;

	private readonly SbV3[] old;

	private readonly SbV3[] accel;


	private readonly SbV3[] load;

	private readonly SbV3[] relax;

	private readonly float[] lambdaAxis;


	private readonly float[] invMass;

	private readonly float[] kN;

	private readonly float[] uLim;

	private readonly float[] gainArr;

	/// <summary>Per node and direction (x sideways, y up, z forward, bind
	/// space): the share of the body's motion that pushes it.</summary>
	private readonly float[] pushDir;

	/// <summary>Per node: how much of it is a limb's own flesh, held along
	/// its bone (AlongPush) - a calf's and an arm's node whole, a thigh's
	/// by the thigh's share of it, the belly's not at all.</summary>
	private readonly float[] limbFlesh;

	private readonly float[] impactArr;

	private readonly float[] gravityArr;

	private readonly float[] damp;

	private readonly float[] kMember;

	private readonly float[] cap;

	private readonly float[] largeRef;

	private readonly float[] largeGain;

	private readonly float[] relaxShare;

	private readonly float[] axis;

	private readonly float[] axisCompliance;

	private float[] eigKey;

	private float[] eigAxis;

	private double[] eigD;

	private readonly float[] dampFactor;

	private readonly float[] largeStep;

	private readonly float[] largeInvRef2;
	/// <summary>The large-motion damping's reach for a swing (LargeSwingRoom
	/// rooms), as 1 / reach^2.</summary>
	private readonly float[] largeSwingInv2;

	/// <summary>Each node's displacement (over the node beneath, as
	/// Softness reads it) averaged over KneeMeanTau: its slow part, which
	/// the knee and the large-motion damping take in full (KneeSwing,
	/// LargeSwingRoom).</summary>
	private readonly SbV3[] kneeMean;

	/// <summary>Time since the lattice started (Reset), up to KneeMeanTau:
	/// until then the mean follows the node at once, so the first sag under
	/// gravity is held by the whole knee.</summary>
	private float kneeFresh;

	/// <summary>The root of KneeSwing (Step sets it, Softness reads
	/// it).</summary>
	private float kneeRoot = 1f;

	private readonly float[] frictionFactor;

	private readonly float[] edgeAlpha;

	private readonly float[] dashC;

	private readonly float[] largeC;

	/// <summary>The past-the-room damping (WallZeta): each node's chain
	/// coefficient at one unit of WallShare (WallZeta of its spring's
	/// critical damping), the same as a rate, the rate's share of a substep,
	/// and the node's unit count this substep (wallNow, set where the
	/// spring's softness is read, from the swing of that substep).</summary>
	private readonly float[] wallC;

	private readonly float[] wallGain;

	private readonly float[] wallStep;

	private readonly float[] wallNow;

	private readonly float[] preload;

	private float factorStep = -1f;

	private int materialVersion;

	private int factorVersion = -1;

	private float toneWeightMuscle = 1f;

	private float toneWeightFat = 0.35f;

	private readonly int[] edgeA;

	private readonly int[] edgeB;

	private readonly float[] edgeK;

	private readonly float[] edgeFriction;

	private readonly float[] edgeRelaxShare;

	private readonly float[] edgeInvRest2;

	private readonly SbV3[] edgeLambda;

	private readonly SbV3[] edgeRelax;

	private readonly int[] hex;

	private readonly float[] hexRest;

	private readonly float[] hexLambda;

	internal float Activity;

	internal float Tone = 1f;

	internal float MaxDisplacement;

	/// <summary>Debug mode: the largest node displacement (units) and the
	/// largest share of a node's room (uLim) taken since the Timeline line
	/// last read them (SbChara.SoftPartsState clears them). The room counts
	/// a node's displacement over the node beneath it, as Softness reads
	/// it.</summary>
	internal float PeakDisplacement;

	internal float PeakRoomShare;

	/// <summary>Debug mode: the largest factor bracing puts on a node's
	/// damping now (1 = not braced).</summary>
	internal float BraceDampingNow()
	{
		float k = 0f;
		for (int i = 0; i < N; i++)
		{
			k = Math.Max(k, braceK[i]);
		}
		return 1f + k * Bracing;
	}

	internal float MaxSpeed;

	internal int Steps;

	internal float SimulationHz = 150f;

	internal int Iterations = 4;

	internal float baseFat = 1.8f;

	internal float baseMuscle = 5.5f;

	internal float baseMember = 3.2f;

	internal float zetaFat = 0.17f;

	internal float zetaMuscle = 0.26f;

	internal float bulkCompliance = 0.0002f;

	internal static float SurfaceThickness = 0.3f;

	internal static float SurfaceMass = 0.25f;

	internal float[] SkinLimit;

	internal static float SkinSlope = 0.4f;

	/// <summary>Distance from the still edge (m) over which the allowed
	/// motion's slope builds up from zero.</summary>
	internal static float SkinRamp = 0.04f;

	/// <summary>Largest skin motion as a share of the limb's radius there.</summary>
	internal static float SkinRadiusShare = 0.3f;

	/// <summary>
	/// The most a skin vertex may move, from its distance along the
	/// surface to the still skin at the region's edge and its distance from
	/// the limb's axis. The slope starts at zero at the edge (d^2 / (d +
	/// ramp)) and the motion never exceeds a share of the radius, so the
	/// limb bends smoothly and cannot fold (a straight cone from the edge,
	/// SkinSlope x distance, would break into a corner at the knee and
	/// ankle under strong shaking).
	/// The rise and the radius share meet in a soft minimum
	/// (rise x cap / sqrt(rise^2 + cap^2)), not a hard one: under strong
	/// motion the skin lies on this ceiling, and a hard minimum showed as a
	/// sharp corner where the rise met the flat top - on the front of the
	/// thigh a hand's width above the knee. The soft one rounds that bend
	/// off over the whole slope. Its cap is the radius share x SkinRoundCap,
	/// so nothing gets weaker where it shows: the shoulder of the curve is
	/// 10-20 % lower (that is the rounding), the middle of the limb reaches
	/// 10-20 % further than the hard minimum let it - the motion is a round
	/// swell over the whole limb, not a flat top with corners.
	/// </summary>
	private static float SkinLimitAt(float edgeDistance, float radius)
	{
		bool hasRise = edgeDistance < float.MaxValue;
		bool hasCap = radius > 1E-05f;
		float rise = hasRise ? (SkinSlope * edgeDistance * edgeDistance / (edgeDistance + SkinRamp)) : float.MaxValue;
		if (!hasCap)
		{
			return rise;
		}
		if (!hasRise)
		{
			return SkinRadiusShare * radius;
		}
		float cap = SkinRadiusShare * SkinRoundCap * radius;
		return rise * cap / (float)Math.Sqrt(rise * rise + cap * cap);
	}

	/// <summary>The radius share's factor in SkinLimitAt's soft minimum.</summary>
	internal static float SkinRoundCap = 1.25f;

	internal static float SkinKnee = 0.7f;

	/// <summary>How deep the swing may take the skin in along its own normal,
	/// as a share of the vertex's distance from the limb's axis at rest
	/// (SbLowerTissueVolume.InwardHeld). The flesh over a bone thins on the
	/// side the motion comes from and swells on the side it goes to; it does
	/// not sink through the bone. Past the knee of that depth (SkinKnee) the
	/// vertex's whole swing is shortened, its direction kept, until its
	/// inward part stands at the depth: the side going in stays a round dome
	/// under its rest shape, its flanks run straight into the side that
	/// swells, and the section stays convex - an egg, longer with every
	/// percent of strength. Taking off the inward part alone, along each
	/// vertex's own normal, leaves the flanks their whole motion along the
	/// surface: the skin of the side going in spreads over them into a flat
	/// cap wider than the limb, with a corner at its rim and a notch behind
	/// it.</summary>
	internal static float SkinInShare = 0.45f;

	/// <summary>The power the inward limit follows the skin ceiling's scale
	/// by: a strength that carries the ceiling eight times as far lets the
	/// skin in a quarter deeper.</summary>
	internal static float SkinInFollow = 0.1f;

	private float skinInScale = 1f;

	private float skinInScaleButt = 1f;

	/// <summary>How deep the swing may take skin vertex k in along its
	/// normal, in the lattice's units (SkinInShare); butt = the vertex's
	/// butt share.</summary>
	internal float SkinInDepth(int k, float butt)
	{
		return SkinInShare * SkinRadius[k] * (skinInScale + (skinInScaleButt - skinInScale) * butt);
	}

	internal static int SurfaceSmoothing = 100;

	internal static float MobilitySlope = 1.5f;

	internal static float SkinSpline = 1f;

	internal static readonly float[] ThighAlongKnots = new float[3] { 0.15f, 0.48f, 0.8f };

	internal static readonly float[] ButtHorizKnots = new float[3] { 230f, 295f, 360f };

	internal static readonly float[] ButtVertFromFold = new float[3] { -0.44f, -0.28f, -0.12f };

	private float zoneMid = 0.48f;

	/// <summary>Along the thigh (s 0 = hip, 1 = knee) the tissue moves
	/// fully down to ThighFadeStart and fades to still at ThighFadeEnd
	/// (ThighFade), so the swing is widest in the thigh's fleshy middle and
	/// calms towards the knee, where the thigh is tendon and bone under thin
	/// skin, with no visible edge. The push across the bone fades the same
	/// way (AcrossProfile): the flesh above the knee is pushed as far into
	/// its smaller room as the middle is into its own. Moving in full
	/// further down, the knee end would swing widest of all, behind the
	/// body's motion, like the weight of a pendulum hung from the hip;
	/// fading from the thigh's middle, its lower third would hardly
	/// move.</summary>
	internal static float ThighFadeStart = 0.7f;

	internal static float ThighFadeEnd = 1f;

	/// <summary>The push of the body's motion along the bone dies out from
	/// this share of the lattice's length (0 at its butt end, 1 at the knee)
	/// to nothing at the knee (AxialProfile). Flesh pushed down the bone
	/// into the still ring at the knee would squeeze the last rings, and
	/// their volume would throw them out and in at every turn of a hard
	/// downward motion. Across the bone the push fades with the room
	/// (AcrossProfile).</summary>
	internal static float DriveFadeStart = 0.72f;

	/// <summary>Towards a joint the tissue's volume gives way: the hexes
	/// there are this many times more compliant in volume (from
	/// VolumeSoftFrom of the length to the joint ring). Flesh pushed along
	/// the bone into the still ring at the knee needs somewhere to put its
	/// volume, or the rings above the knee pop out and in on every turn of a
	/// hard drop (the kneecap "shaking as if the textures were stuck"): it
	/// compresses there, as thin flesh over a joint does.</summary>
	internal static float JointVolumeSoft = 20f;

	internal static float VolumeSoftFrom = 0.7f;

	internal static float ZoneHoldMob = 0f;

	internal static float ZoneFullMob = 0.18f;

	internal static float MapSize = 2f;

	internal static float MapSizeButt = 3f;

	internal static float MapFreq = 0.5f;

	internal static float MapMuscleShare = 0.5f;

	internal static float MapRoom = 1f;

	internal static float MapCouple = 2f;

	internal static float CoupleFloor = 0.25f;

	internal static float FollowRange = 1.5f;

	internal static float SpeedRange = 0.5f;

	internal static float SoftNormalRange = 2f;

	internal static float CoupleRange = 2f;

	internal static float FrictionRate = 0f;

	internal static float ContrastMin = 0f;

	internal static float ContrastMax = 7.5f;

	internal static float ContrastPivotQ = -0.25f;

	internal static float DirectionRange = 2f;

	/// <summary>How hard the body's motion pushes the thigh's flesh, by
	/// direction in the leg's own frame (forward = where the face looks in
	/// the T-pose, sideways = out and in): forward/back less, sideways more.
	/// The push, not the stiffness: a spring much stiffer one way than the
	/// others makes neighbouring nodes part ways, which shows as edges.
	/// With the thigh's x1.56 share (SbStyle.ThighGain) on top, sideways at
	/// 1.5 swings it about twice as far sideways as forward (the thighs stand
	/// out as if pried apart, bend and break under a hard shake), and both
	/// at 0.45 the thigh hardly shows. Sideways half as much again as front
	/// to back: the inner side of the thigh is held towards the crotch (the
	/// skin's hold at the body's middle), so the same skin motion on the
	/// lattice (measured: 3.0 mm sideways to 2.6 forward at 1.0 / 0.8) reads
	/// 20-30 % weaker sideways. Along its bone the thigh takes AlongPush
	/// of the push, as every limb's flesh does.</summary>
	internal static float ThighPushForward = 0.8f;

	internal static float ThighPushLateral = 1.2f;

	/// <summary>The share of the body's push a limb's flesh takes along its
	/// bone (AxisY). Flesh between two joints is held at both ends by the
	/// run of its muscles: it swings across the bone and hardly slides along
	/// it. With the whole push along the bone a thigh's flesh goes up and
	/// down the leg as far as it swings sideways (67 mm against 61 at the
	/// strongest setting, 25 against 22 at 100 %): the leg's widest part
	/// travels along the leg and the thigh reads as a bone that changes
	/// its shape; an arm's flesh goes along the arm four to five times as
	/// far as across it (66 mm against 13-17), a slide nobody sees, and
	/// the arm reads as still. The butt's share of a node keeps the whole
	/// push (flesh on flesh, it bounces up and down); the belly is no limb.</summary>
	internal static float AlongPush = 0.25f;

	internal static float RelaxMax = 0.5f;

	internal static float RelaxTime = 0.45f;

	internal static float LargeDampGain = 1f;

	internal static float TangentRatio = 1.7f;

	internal static float PreloadPerGravity = 1.6f;

	internal static float PreloadMax = 2f;

	internal static float PreloadHangExp = 1f;

	internal static float PreloadFloor = -0.5f;

	internal static float KneeSharp = 0f;

	internal static float LimitFollowsAmount = 1f;

	internal static float AmountScaleMin = 0.3f;

	internal static float TautBase = 0.35f;

	internal static float TautSlope = 0.433f;

	internal static float ToneRelease = 0.4f;

	internal static float ToneRef = 12f;

	internal static float EdgeStrainRef = 0.25f;

	internal static float CouplePeriodComp = 1.6f;

	internal static float CouplePeriodCompSoft = 1.2f;

	internal static float LargeRefScale = 2.5f;
	/// <summary>The room knee on a swing. The knee (Softness) hardens a
	/// node's axis spring with its displacement: it holds the flesh's sag
	/// and keeps a blow inside the node's room. Taken in full on a swing it
	/// would be a wall at each end - on a strong motion the flesh would turn
	/// 1.3 to 4.5 times as sharply as a sine of the same size (a knock), the
	/// most along gravity, where the preload hardens it on the way down. So
	/// the knee reads a node's slow part (kneeMean, its displacement's mean
	/// over KneeMeanTau) in full and the swing around it at the root of
	/// KneeSwing: at rest and in a held pose the knee, the sag and the shape
	/// are the whole knee's, a swing gets KneeSwing of the hardening. A node
	/// a body touches (touchNode) keeps the whole knee, so a touch and a
	/// press are the whole knee's too.</summary>
	internal static float KneeSwing = 0.35f;

	internal static float KneeMeanTau = 0.4f;

	/// <summary>Large-motion damping grows with a node's slow part over
	/// largeRef (LargeRefScale) and with the swing around it over
	/// LargeSwingRoom rooms (uLim): a swing is slowed before it reaches the
	/// knee's hard part. With the swing's softer knee (KneeSwing) a model of
	/// the fat layer (1.8 Hz, room 15 mm) turns at its ends 0.9-1.4 times as
	/// sharply as a sine (2.2 on a slow sway hanging down) against 1.3-4.5
	/// with the whole knee, and a dead stop from 0.8 m/s throws it 30-36 mm
	/// against 28-39.</summary>
	internal static float LargeSwingRoom = 1.4f;

	/// <summary>Past its room a node's spring stiffens (the knee in
	/// Softness) and the same dashpot holds a smaller share of it: 5 rooms
	/// out the swing is 3 times as fast and a third as damped, so a node a
	/// hard stop throws there comes back within a frame or two and rings -
	/// the skin twitches where flesh settles. The swing's own stiffening
	/// (1 + KneeSwing x (swing / room)^2, the swing counted from the node's
	/// slow part, kneeMean) past WallFree (a swing of 2 rooms) adds damping
	/// that grows with its root: WallZeta of the spring's critical damping
	/// for each unit of that root over 1 (WallShare, at most WallMax), so
	/// the hard part of the knee takes the swing's energy as it turns it.
	/// The slow part adds none (a sag or a held pose past the room keeps
	/// its pace), nor does a node a body touches (TouchOf: a press and its
	/// release keep theirs). A model (wallsim2.py) of the fat layer (1.8
	/// Hz, room 15 mm): sine swings of 19-41 mm within 0.7 mm of those
	/// without it, a dead stop from 0.8 m/s 27.8 mm either way, from 1.4
	/// m/s 39.8 mm against 40.1, the same hanging in gravity unchanged; a
	/// loose surface link (Depth 95, room 1.6 mm) thrown at 1-2 m/s comes
	/// back at 5.1-7.3 mm a frame against 8.4-14.1 and passes its rest by
	/// 4.6-5.7 mm against 6.8-10.6.</summary>
	internal static float WallZeta = 1.5f;

	internal static float WallFree = 2.4f;

	internal static float WallMax = 50f;

	internal static float CoupleMuscle = 1f;

	internal static float CoupleFat = 1f;

	internal static float GroinHold = 0.78f;

	internal static float GroinCentre = 100f;

	internal static float GroinWidth = 50f;

	internal static float GroinFade = 0.2f;

	internal static float IliotibialHold = 90f;

	internal static float IliotibialCentre = 30f;

	internal static float IliotibialWidth = 35f;

	internal static float IliotibialStart = -0.15f;

	internal static float IliotibialEnd = 0.2f;

	internal static float AnisoMuscleAlong = 4f;

	internal static float AnisoMuscleAcross = 0.5f;

	internal static float AnisoFatAlong = 0.45f;

	internal static float AnisoFatRoot0 = 0.2f;

	internal static float AnisoFatRoot1 = 0.45f;

	internal static float ButtCentre = 275f;

	internal static float ButtHalfWidth = 80f;

	internal static float ButtFloor = 0.22f;

	internal static float ButtTop = -0.44f;

	internal static float ButtFull = -0.05f;

	internal static float ButtVertExp = 1.5f;

	internal static float ThighCentre = 215f;

	internal static float ThighFloor = 0.12f;

	internal static float ThighExp = 1.2f;

	private float[] baseMobility;

	internal static float MidNear = 0.05f;

	internal static float MidFar = 0.4f;

	internal static float VirtualFollow = 0.6f;

	internal static float VirtualLateral = 4f;

	internal static float FoldHold = 0.4f;

	internal static float FoldW = 0.05f;

	internal static float FoldCentre = 265f;

	internal static float FoldWidth = 75f;

	internal static float FoldDefault = 0.17f;

	internal static float FoldSlope = 0.35f;

	internal float FoldS = FoldDefault;

	/// <summary>The s of the lowest point of the crotch (the lowest lower-body
	/// vertex on the midline). LimbEnvelope starts below it.</summary>
	internal float CrotchS = FoldDefault;

	/// <summary>The least mobility of a muscle's belly - the middle of the
	/// thigh's front, the calf's - against the fat over it (MuscleMobility;
	/// elsewhere the muscle layer moves MuscleOfFat of the fat's mobility).
	/// A belly that moved with the fat would carry the whole section across
	/// the bone - at 0.6 about 0.7-0.85 of a vertex's swing in the thigh's
	/// middle is the section's shift, at 0.3 about 0.55 - and the thigh
	/// would read as bent.</summary>
	internal static float MuscleBelly = 0.3f;

	/// <summary>The muscle layer's mobility as a share of the fat's over
	/// it (MuscleMobility). Muscle lies on the bone: the fat over it
	/// swings and bulges on the soft side, the muscle under it moves three
	/// quarters as much. Moving with the fat in full, it would carry the
	/// whole section across the bone and the limb would read as
	/// bent.</summary>
	internal static float MuscleOfFat = 0.75f;

	internal static float BellyOuter = 0.45f;

	internal static float BellyMedialis = 0.6f;

	internal static float AmountFirmExp = 0.5f;

	internal static float AmountFirmMob = 0.15f;

	internal static float AmountFreeMob = 0.6f;

	internal static float DampFollowsMean = 1f;

	internal static float CoupleFollowsSpeed = 1f;

	private readonly float[] layerRef = new float[2];

	internal static float CapFollowsAmount = 1f;

	internal static float StrainFollowsAmount = 0.3f;

	internal static float StrainFreeAmount = 2f;

	/// <summary>How the skin's ceiling follows a part's amount above
	/// AmountFull x AmountStandard (exponent): the lattice's swing grows
	/// with the amount, and a ceiling that stood still would flatten the
	/// top of every swing - the skin would stand on its ceiling instead of
	/// rounding off.</summary>
	internal static float SkinFollowsAmount = 1f;

	private float strainScale = 1f;

	private float skinLimitScale = 1f;

	private float skinLimitScaleButt = 1f;

	private static float SkinFollow(float amount)
	{
		return (float)Math.Pow(Math.Max(1f, amount / (AmountFull * AmountStandard)), SkinFollowsAmount);
	}

	/// <summary>A part's strength (StrengthOf: its own amount x the
	/// window's strength x the part's base, 0..StrengthMax) as the
	/// lattice's amount. Up to 5 - a part's own slider at its standard,
	/// at 100 % of a base of 1 - the amount grows as a power that ends at
	/// AmountTop x AmountStandard; past 5 the amount goes on by the power
	/// AmountOverPow of how far past. The lattice's swing grows far slower
	/// than its amount: its rooms stiffen and its walls hold it
	/// (ReachFree), so the shape stays round at the top of the range.</summary>
	internal static float AmountFull = 2f;

	internal static float AmountTop = 5f;

	/// <summary>The most a part's strength is: its own amount at most 5 x
	/// the window's 200 % x a base of 3.</summary>
	internal const float StrengthMax = 30f;

	/// <summary>The power the amount goes on by past a strength of 5
	/// (AmountOf).</summary>
	internal static float AmountOverPow = 0.75f;

	private static float AmountOf(float strength)
	{
		float s = Clamp(strength, 0f, 5f);
		if (s > 1f)
		{
			s = (float)Math.Pow(s, Math.Log(AmountTop / AmountFull) / Math.Log(5.0));
		}
		float amount = s * AmountFull * AmountStandard;
		if (strength > 5f)
		{
			amount *= (float)Math.Pow(Math.Min(strength, StrengthMax) / 5f, AmountOverPow);
		}
		return amount;
	}

	/// <summary>The parts' strength at 100 % of the window's (BaseBoost),
	/// times a part's own amount: the thigh and the butt carry soft fat
	/// and show at 100 % what a base of 1 shows at 300 %, the belly at
	/// 150 %; the upper arm's back hangs soft (2); the calf and the
	/// forearm are firm muscle (1). The window's strength then runs from 0
	/// to 200 % on top of it. A lattice's swing grows far slower than its
	/// strength (its knee and its large-motion damping take more of a
	/// larger swing) and levels off from a strength of about 6: a thigh on
	/// a riding loop swings about 41 mm at 100 % and 47 mm at 200 %, and
	/// past that a part's own sliders add little - a swing that grew on
	/// would stand off its bone and read as a bent one.</summary>
	internal static float BoostButt = 3f;

	internal static float BoostThigh = 3f;

	internal static float BoostCalf = 1f;

	internal static float BoostUpperArm = 2f;

	internal static float BoostForearm = 1f;

	internal static float BoostBelly = 1.5f;

	/// <summary>The base of a quick-panel region (SbChara.MeshGain: 1 butt,
	/// 2 thigh, 3 calf, 4 upper arm, 5 forearm, 6 belly).</summary>
	internal static float BaseBoost(int region)
	{
		switch (region)
		{
		case 1:
			return BoostButt;
		case 2:
			return BoostThigh;
		case 3:
			return BoostCalf;
		case 4:
			return BoostUpperArm;
		case 5:
			return BoostForearm;
		case 6:
			return BoostBelly;
		default:
			return 1f;
		}
	}

	/// <summary>A part's strength for the lattice: its own amount (its
	/// sliders, at most 5) x the window's strength (gain, 0..2) x the
	/// region's base (BaseBoost), 0..StrengthMax.</summary>
	internal static float StrengthOf(float amount, float gain, int region)
	{
		return Clamp(Math.Min(amount, 5f) * gain * BaseBoost(region), 0f, StrengthMax);
	}

	internal static float CapFat = 1.1f;

	internal static float CapMuscle = 0.75f;

	internal static float CeilStiff = 1f;

	/// <summary>No layer's ceiling above this share of the limb's length,
	/// whatever the amount: the ceiling grows with the amount, and on a thin
	/// limb at a high strength it would pass the length itself.</summary>
	internal static float CapOfLength = 0.28f;

	/// <summary>A node's whole displacement runs free up to this share of
	/// the limb's length and meets a soft wall from there: it is bent over
	/// towards ReachTop at every substep (Step). The ceiling (cap) is a
	/// hardening of a layer's spring, read where a trial pass leaves the
	/// node and blended over substeps (LockBlend): it slows a node thrown
	/// hard past it and does not stop it. A node that travelled the limb's
	/// own length would trip the step's guard, which puts the lattice back
	/// to rest - a jump of the skin.</summary>
	internal static float ReachFree = 0.6f;

	/// <summary>No node's whole displacement reaches this share of the
	/// limb's length (see ReachFree).</summary>
	internal static float ReachTop = 0.9f;

	internal static float OwnerAbove = 0.08f;

	internal static float OwnerBelow = 0.25f;

	internal static float OwnerBelowThigh = 0.02f;

	internal static float ResponseMax = 4f;

	/// <summary>The lattice's push (gainArr, gainLP) x this; a self-test
	/// knob (tune latgain) for measuring, 1 in use.</summary>
	internal static float GainScale = 1f;

	/// <summary>The lattice's gravity load (gravityArr) x this; a self-test
	/// knob (tune latgrav) for measuring, 1 in use.</summary>
	internal static float GravScale = 1f;

	internal static float CapMobility = 0.1f;

	internal static float PadRef = 0.35f;

	internal static float PadExp = 1f;

	internal static float PadMin = 0.7f;

	internal static float AmountStandard = 3f;

	internal static float Taut = 1f;

	internal static float LinkSoftness = 0f;

	internal static float LinkFirm = 8f;

	internal static float LinkLoose = 1f;

	internal static float LinkZetaFirm = 0.5f;

	internal static float LinkZetaLoose = 0.08f;

	internal static float SurfaceLimit = 0.12f;

	internal static float CapShareExp = 0.5f;

	private readonly SbV3[] hexP = new SbV3[8];

	private SbV3[] worldPrev;

	private SbV3[] velFiltered;

	/// <summary>Per node: the drawn pose's own speed this frame, unfiltered -
	/// a frame difference, as the touching bodies' surface speeds are, so a
	/// hand resting on a moving body moves with it here too (GripTake).</summary>
	private SbV3[] velPose;

	private SbV3[] accFiltered;

	private SbV3[] worldNow;

	private SbV3[] gravityDir;

	private float[] linear;

	private bool history;

	/// <summary>The last frame dropped the motion history (PrepareFrame): the
	/// next one takes the body's speed as it finds it.</summary>
	private bool driveSeed;

	internal float LastIntensity;

	internal static float Support = 1f;

	internal static float ImpactGain = 1f;

	/// <summary>The landing kick is spread over this long: at 0.03 s it would
	/// be a two-substep slam of the flesh into its room.</summary>
	internal static float ImpactTime = 0.1f;

	internal static float SupportAverage = 1f;

	internal static float LightLevel = 0.35f;

	internal static float LandLevel = 0.6f;

	/// <summary>A fall counts as a fall after this long below LightLevel. At
	/// 0.03 s (one or two frames) every brisk start of a downward move, and
	/// the frame after a timeline loop's jump, would read as a fall, and the
	/// "landing" kick would fire at the start of an ordinary drop - on top of
	/// the flesh's own inertia at its stop, the flesh would go into the knee
	/// twice.</summary>
	internal static float LightTime = 0.1f;

	internal static float StepMin = 0.2f;

	private SbV3 comPrev;

	private SbV3 comVel;

	private SbV3 comAcc;

	private SbV3 impactNow;

	private bool comHistory;

	private float supportMean = -1f;

	private float forceMean = -1f;

	private float impactAge = -1f;

	private float impactSize;

	private float lightTime;

	private float sinceLanding = 1f;

	/// <summary>After a jump of the body (a timeline loop, a pose set) the
	/// support term is held at nothing for this long and its means stay at
	/// g. The frame after a jump reads as a fall of several g (the velocity
	/// history starts from nothing); means initialised from that frame,
	/// averaged over SupportAverage, would for seconds push the flesh down a
	/// little less than g, and the thigh would hang displaced and creep back
	/// over 5-6 s with a ripple on it (the long tremble at the top of the
	/// thigh after a looped drop).</summary>
	internal static float SupportHold = 0.1f;

	private float supportHold;

	/// <summary>Bracing: under a strong, lasting motion of the body (Effort
	/// past BraceStart, full at BraceFull) a node's damping grows by
	/// braceK x Bracing, braceK = BraceMax x (Tissue Bracing / 100) ^
	/// BraceExp and at most BraceKMax (3x the damping): the butt's standard
	/// (34) braces to 2.1x, every other lattice's (29: thighs, calves, arms,
	/// belly) to 1.9x. Braced to 7-9x the flesh is overdamped: a body moving
	/// hard (a timeline's or an animation's thrusts, 10 m/s2 and more) would
	/// swing the butt or the belly about half as far as unbraced, the harder
	/// the less (a model of the fat layer: 16-26 mm against 37-41).</summary>
	internal static float BraceMax = 5.66f;

	internal static float BraceKMax = 2f;

	internal static float BraceExp = 1.5f;

	internal static float BraceStart = 5f;

	internal static float BraceFull = 11f;

	internal static float BraceAttack = 0.2f;

	internal static float BraceRelease = 0.5f;

	internal float Effort;

	internal float Bracing;

	private readonly float[] braceK;

	private float[] edgeStrainScale;

	private float[] edgeButt;

	private bool frictionOn;

	private readonly float[] dirM;

	private readonly float[] edgeDir;

	private readonly float[] edgeLock;

	private bool dirCoupleOn;

	private float[] dirMPrev;

	private SbV3[] hexG;

	private float[] hexDen;

	private float[] edgeCompliance;

	private float[] supportComplianceN;

	private readonly float[] chainC;

	private readonly float[] chainD;

	private readonly SbV3[] chainR;

	internal static float FoldGuard = 0.85f;

	internal static int FoldPasses = 16;

	private int[] foldA;

	private int[] foldB;

	private int[] weldA;

	private int[] weldB;

	private float[] foldLim2;

	internal static float ButtLockExp = 4f;

	internal static float ButtKnee = 1.4f;

	internal static float SmoothRatio50 = 0.5f;

	internal static float SmoothRatioExp = 1f;

	internal static float SmoothZeta = 0.7071f;

	internal static float SmoothCompC = 0.23f;

	internal static float SmoothCompExp = 1.26f;

	internal static float SmoothCompMax = 2.5f;

	internal static float SkinWall = 0.6f;

	private readonly float[] lpW;

	private readonly float[] lpRate;

	/// <summary>The outer layer's drive-filter coefficients this frame, per
	/// column (PrepareFrame): exp, cos and sin of its filter step.</summary>
	private float[] lpExpCol, lpCosCol, lpSinCol;

	private readonly float[] lpComp;

	private readonly float[] gainLP;

	private readonly SbV3[] accLP1;

	private readonly SbV3[] accLP2;

	private float[] fatFreq;

	private float[] driveArr;

	private float[] fBase;

	private float[] fatResponse;

	private int Id(int layer, int j, int a)
	{
		return (layer * J + j) * A + (a % A + A) % A;
	}

	/// <summary>
	/// How much of the lattice's motion the skin shows along the limb (s: 0 at
	/// the upper bone, 1 at the lower one; carry: how much of the fold carry
	/// the vertex takes, 1 behind the limb, 0 in front of it and on the
	/// cleft's floor). The game's limbs are rings of vertices a few
	/// centimetres apart, so a motion that starts or stops within a ring or
	/// two is drawn as a corner in the outline.
	///
	/// The joints hold the flesh. On calves and arms the motion builds
	/// up over a quarter of the length from each joint (knee, ankle, elbow,
	/// wrist, shoulder) and is full only in the middle; on the thigh it is
	/// lifted a little on the lower thigh and fades out over the last third
	/// before the knee. Strong shaking bends the limb in a soft curve instead
	/// of breaking it at a joint. At the top of the thigh the butt's share and
	/// the thigh's overlap behind and at the sides (FoldCarry): the cheek and
	/// the thigh move on into each other and the gluteal fold moves with them
	/// at about two thirds. In front the groin's crease is held: the butt's
	/// share ends above the fold and the thigh's builds up over a third below
	/// it. Held behind as in front, the fold would be a still band between
	/// the moving cheek and the moving thigh - a seam between two parts. The
	/// cleft's floor and the perineum stay held like the crotch: their small
	/// triangles between the held midline and a carried wall would fold.
	/// </summary>
	private float LimbEnvelope(float s, float carry)
	{
		if (ArmMode || Segment != 0)
		{
			return Smooth(0f, JointHold, s) * (1f - Smooth(1f - JointHold, 1f, s));
		}
		// The fold is found from behind and can sit above the crotch; the ramp
		// starts at whichever of the two is lower on the leg.
		float start = Math.Max(FoldS, CrotchS);
		float lower = (s > 0.4f && s < 0.76f) ? (0.5f - 0.5f * (float)Math.Cos((s - 0.4f) / 0.36f * Math.PI * 2.0)) : 0f;
		float knee = 1f - Smooth(0.66f, 1.02f, s);
		float lift = (1f + ThighLowerLift * lower) * knee;
		float butt = Smooth(FoldS - 0.02f, FoldS - 0.24f, s);
		float held = butt + (1f - butt) * Smooth(start - 0.05f, start + 0.3f, s) * lift;
		if (!(carry > 0f))
		{
			return held;
		}
		float buttOver = Smooth(FoldS + FoldCarryS, FoldS - FoldCarryS, s);
		float carried = buttOver + (1f - buttOver) * Smooth(start - FoldCarryS, start + 0.3f, s) * lift;
		return held + (carried - held) * Math.Min(1f, carry);
	}

	/// <summary>Share of the overlap of the butt's and the thigh's motion
	/// over the gluteal fold behind and at the sides (LimbEnvelope): 1 moves
	/// the fold on with the cheek and the thigh, 0 holds it still as the
	/// groin is held in front (self-test: tune foldcarry).</summary>
	internal static float FoldCarry = 1f;

	/// <summary>How far, in s, the butt's share reaches below the gluteal
	/// fold and the thigh's above it where the fold is carried
	/// (LimbEnvelope).</summary>
	internal static float FoldCarryS = 0.2f;

	/// <summary>Share of the butt's inward motion kept, by the butt's style
	/// or its "Pressed in" slider.</summary>
	internal float ButtInward = 0.6f;

	/// <summary>x the skin ceiling, butt and thigh ("Reach").</summary>
	internal float ButtReach = 1f;

	internal float ThighReach = 1f;

	/// <summary>The butt's ceiling, as a share of its radius. The
	/// limb ceiling (SkinLimitAt) grows from the still skin, and the crotch
	/// midline counts as still: from it alone the cheeks right beside the
	/// cleft would get ~1 cm, sit on it at every swing and flip between two
	/// places, while the outer hip moved more than the cheeks.</summary>
	internal const float ButtCeilShare = 0.45f;

	/// <summary>Extra share of the lattice motion on the lower thigh.</summary>
	internal static float ThighLowerLift = 0.15f;

	/// <summary>Share of a calf / arm (from each end) over which the motion
	/// builds up from the joint.</summary>
	internal static float JointHold = 0.25f;

	private static float Smooth(float edge0, float edge1, float x)
	{
		float val = (x - edge0) / (edge1 - edge0);
		val = Math.Max(0f, Math.Min(1f, val));
		return val * val * (3f - 2f * val);
	}

	private static bool LowerBone(string name)
	{
		if (name.IndexOf("Kosi", StringComparison.Ordinal) < 0 && name.IndexOf("Siri", StringComparison.Ordinal) < 0 && name.IndexOf("LegUp", StringComparison.Ordinal) < 0 && name.IndexOf("LegKnee", StringComparison.Ordinal) < 0 && name.IndexOf("LegLow01", StringComparison.Ordinal) < 0 && name.IndexOf("Ana", StringComparison.Ordinal) < 0)
		{
			return name.IndexOf("Spine01", StringComparison.Ordinal) >= 0;
		}
		return true;
	}

	private static int Dominant(SbLowerMeshInput m, int v)
	{
		int result = m.BoneIndex[v * 4];
		float num = m.BoneWeight[v * 4];
		for (int i = 1; i < 4; i++)
		{
			if (m.BoneWeight[v * 4 + i] > num)
			{
				num = m.BoneWeight[v * 4 + i];
				result = m.BoneIndex[v * 4 + i];
			}
		}
		return result;
	}

	internal SbLowerTissue(SbLowerMeshInput m, bool left, string hipBone, string kneeBone, int sections = 13, int sectors = 14, int fatLevels = 2, int segment = 0, float kneeExtend = 1f)
	{
		SbLowerTissue sbLowerTissue = this;
		Segment = segment;
		bool calf = segment != 0;
		J = sections;
		A = sectors;
		JA = J * A;
		ML = 1;
		L = ML + Math.Max(1, Math.Min(2, fatLevels));
		N = L * JA;
		int num = Array.IndexOf(m.BoneNames, hipBone);
		int num2 = Array.IndexOf(m.BoneNames, kneeBone);
		if (num < 0 || num2 < 0)
		{
			throw new InvalidOperationException("Leg bones not found");
		}
		Hip = m.BoneOrigin[num];
		Knee = Hip + (m.BoneOrigin[num2] - Hip) * kneeExtend;
		SbV3 sbV = Hip - Knee;
		Length = (float)Math.Sqrt(sbV.Sqr);
		AxisY = sbV / Length;
		SbV3 sbV2 = new SbV3(0f, 0f, 1f);
		sbV2 -= AxisY * SbV3.Dot(sbV2, AxisY);
		AxisZ = sbV2 / (float)Math.Sqrt(sbV2.Sqr);
		AxisX = SbV3.Cross(AxisY, AxisZ);
		AxisX /= (float)Math.Sqrt(AxisX.Sqr);
		if (SbV3.Dot(Hip, AxisX) < 0f)
		{
			AxisX *= -1f;
		}
		float num3 = ((SbV3.Dot(new SbV3(1f, 0f, 0f), AxisX) >= 0f) ? 1 : (-1));
		int num4 = m.Vertices.Length;
		bool[] mine = new bool[num4];
		bool[] lowerBone = new bool[m.BoneNames.Length];
		for (int i = 0; i < lowerBone.Length; i++)
		{
			lowerBone[i] = ((m.LowerBones != null) ? m.LowerBones[i] : (m.BoneNames[i] != null && LowerBone(m.BoneNames[i])));
		}
		for (int j = 0; j < num4; j++)
		{
			float num5 = m.Vertices[j].x * num3;
			mine[j] = lowerBone[Dominant(m, j)] && (FullRing || (left ? (num5 >= 0f) : (num5 > 0f)));
		}
		Func<SbV3, float> func = (SbV3 p) => SbV3.Dot(sbLowerTissue.Hip - p, sbLowerTissue.AxisY) / sbLowerTissue.Length;
		SectionS = new float[J];
		if (calf)
		{
			// Knee -> ankle. Starts a little below the knee so the thigh lattice
			// (which ends just past the knee) and this one never share a vertex.
			FoldS = -10f;
			float s0 = (FullRing ? 0.03f : 0.06f);
			float s1 = (FullRing ? 0.97f : 1f);
			for (int k = 0; k < J; k++)
			{
				SectionS[k] = s0 + (s1 - s0) * (float)k / (float)(J - 1);
			}
		}
		else
		{
			FoldS = DetectFold(m, mine, func, num3);
			int num6 = Math.Max(1, Math.Min(J - 2, (int)Math.Round((FoldS + 0.46f) / 1.48f * (float)(J - 1))));
			for (int k = 0; k < J; k++)
			{
				SectionS[k] = ((k <= num6) ? (-0.46f + (FoldS + 0.46f) * (float)k / (float)num6) : (FoldS + (1.02f - FoldS) * (float)(k - num6) / (float)(J - 1 - num6)));
			}
		}
		float[] array = new float[num4];
		for (int l = 0; l < num4; l++)
		{
			if (mine[l])
			{
				array[l] = func(m.Vertices[l]);
			}
		}
		SbV3[] array2 = new SbV3[J];
		SbV3[] array3 = new SbV3[J];
		bool[] array4 = new bool[J];
		for (int n = 0; n < J; n++)
		{
			SbV3 sbV3 = default(SbV3);
			int num7 = 0;
			for (int num8 = 0; num8 < num4; num8++)
			{
				if (mine[num8] && !(Math.Abs(array[num8] - SectionS[n]) > 0.06f))
				{
					SbV3 sbV4 = m.Vertices[num8] - Hip;
					sbV3 += sbV4 - AxisY * SbV3.Dot(sbV4, AxisY);
					num7++;
				}
			}
			if (num7 > 8)
			{
				array3[n] = sbV3 / num7;
				array4[n] = true;
			}
		}
		for (int num9 = 0; num9 < J; num9++)
		{
			SbV3 sbV5 = default(SbV3);
			float num10 = 0f;
			for (int num11 = 0; num11 < J; num11++)
			{
				if (array4[num11])
				{
					float num12 = (SectionS[num11] - SectionS[num9]) / 0.12f;
					float num13 = (float)Math.Exp((0f - num12) * num12);
					sbV5 += array3[num11] * num13;
					num10 += num13;
				}
			}
			SbV3 sbV6 = ((num10 > 0f) ? (sbV5 / num10) : default(SbV3));
			array2[num9] = Hip - AxisY * (SectionS[num9] * Length) + sbV6;
		}
		float[] array5 = new float[J * A];
		bool[] array6 = new bool[J * A];
		SbV3[] array7 = new SbV3[num4];
		float[] array8 = new float[num4];
		for (int num14 = 0; num14 < J; num14++)
		{
			int num15 = 0;
			for (int num16 = 0; num16 < num4; num16++)
			{
				if (mine[num16] && !(Math.Abs(array[num16] - SectionS[num14]) > 0.07f))
				{
					SbV3 sbV7 = m.Vertices[num16] - array2[num14];
					sbV7 -= AxisY * SbV3.Dot(sbV7, AxisY);
					float num17 = (float)Math.Sqrt(sbV7.Sqr);
					if (!(num17 < 1E-05f))
					{
						array7[num15] = sbV7;
						array8[num15] = num17;
						num15++;
					}
				}
			}
			for (int num18 = 0; num18 < A; num18++)
			{
				double num19 = (double)(num18 * 2) * Math.PI / (double)A;
				SbV3 b = AxisX * (float)Math.Cos(num19) + AxisZ * (float)Math.Sin(num19);
				List<float> list = new List<float>();
				for (int num20 = 0; num20 < num15; num20++)
				{
					SbV3 a = array7[num20];
					float num21 = array8[num20];
					if (!(SbV3.Dot(a, b) / num21 < 0.94f))
					{
						list.Add(num21);
					}
				}
				float num22 = float.PositiveInfinity;
				float num23 = b.x * num3;
				if (num23 < -0.0001f && !FullRing)
				{
					num22 = array2[num14].x * num3 / (0f - num23);
				}
				float num24 = float.NaN;
				if (list.Count > 2)
				{
					list.Sort();
					num24 = list[(int)((float)list.Count * 0.85f)];
				}
				if ((float.IsNaN(num24) || num24 > num22 * 1.02f) && !float.IsInfinity(num22))
				{
					num24 = num22;
					array6[num14 * A + num18] = true;
				}
				array5[num14 * A + num18] = num24;
			}
		}
		for (int num25 = 0; num25 < J; num25++)
		{
			for (int num26 = 0; num26 < A; num26++)
			{
				for (int num27 = 0; num27 < A; num27++)
				{
					int num28 = num25 * A + num27;
					if (float.IsNaN(array5[num28]))
					{
						float num29 = array5[num25 * A + (num27 + A - 1) % A];
						float num30 = array5[num25 * A + (num27 + 1) % A];
						if (!float.IsNaN(num29) && !float.IsNaN(num30))
						{
							array5[num28] = (num29 + num30) * 0.5f;
						}
						else if (!float.IsNaN(num29))
						{
							array5[num28] = num29;
						}
						else if (!float.IsNaN(num30))
						{
							array5[num28] = num30;
						}
					}
				}
			}
		}
		for (int num31 = 0; num31 < array5.Length; num31++)
		{
			if (float.IsNaN(array5[num31]))
			{
				array5[num31] = 0.5f;
			}
		}
		float[] array9 = new float[array5.Length];
		for (int num32 = 0; num32 < J; num32++)
		{
			for (int num33 = 0; num33 < A; num33++)
			{
				float num34 = array5[num32 * A + num33] * 4f;
				float num35 = 4f;
				num34 += array5[num32 * A + (num33 + 1) % A] + array5[num32 * A + (num33 + A - 1) % A];
				num35 += 2f;
				if (num32 > 0)
				{
					num34 += array5[(num32 - 1) * A + num33];
					num35 += 1f;
				}
				if (num32 < J - 1)
				{
					num34 += array5[(num32 + 1) * A + num33];
					num35 += 1f;
				}
				array9[num32 * A + num33] = (array6[num32 * A + num33] ? array5[num32 * A + num33] : (num34 / num35));
			}
		}
		array5 = array9;
		Rest = new SbV3[N];
		Radial = new SbV3[N];
		CoreRest = new SbV3[J * A];
		Virtual = new bool[N];
		Pinned = new bool[N];
		SCoord = new float[N];
		axial = new float[N];
		alongShare = new float[N];
		Theta = new float[N];
		MidDistance = new float[N];
		Thickness = new float[N];
		ButtWeight = new float[N];
		ButtOwner = new float[N];
		OwnerBack = new float[N];
		NodeMass = new float[N];
		float[] array10 = new float[L + 1];
		float[] array11 = new float[L];
		float[] array12 = new float[L];
		for (int num36 = 0; num36 < J; num36++)
		{
			for (int num37 = 0; num37 < A; num37++)
			{
				double num38 = (double)(num37 * 2) * Math.PI / (double)A;
				SbV3 sbV8 = AxisX * (float)Math.Cos(num38) + AxisZ * (float)Math.Sin(num38);
				float num39 = array5[num36 * A + num37];
				CoreRest[num36 * A + num37] = array2[num36] + sbV8 * (num39 * 0.22f);
				float num40 = Smooth(FoldS - 0.02f, FoldS - 0.24f, SectionS[num36]);
				DepthStructure(num40, (float)(num38 * 180.0 / Math.PI), array10, array11, array12);
				for (int num41 = 0; num41 < L; num41++)
				{
					int num42 = Id(num41, num36, num37);
					Rest[num42] = array2[num36] + sbV8 * (num39 * array10[num41 + 1]);
					Radial[num42] = sbV8;
					Virtual[num42] = array6[num36 * A + num37];
					SCoord[num42] = SectionS[num36];
					Theta[num42] = (float)(num38 * 180.0 / Math.PI);
					Thickness[num42] = num39 * ((num41 < ML) ? 0.33f : 0.45f);
					NodeMass[num42] = array11[num41];
					ButtWeight[num42] = num40;
					OwnerBack[num42] = 0.5f - 0.5f * (float)Math.Sin(num38);
				}
			}
		}
		SetOwnership(withThigh: false);
		List<SbV3> list2 = new List<SbV3>();
		for (int num43 = 0; num43 < num4; num43++)
		{
			// The body's midline holds the crotch and the cleft still; a whole
			// ring (the belly's navel line) has no still midline.
			if (!FullRing && lowerBone[Dominant(m, num43)] && Math.Abs(m.Vertices[num43].x) < 0.03f)
			{
				list2.Add(m.Vertices[num43]);
			}
		}
		if (!calf && list2.Count > 0)
		{
			float lowest = float.MinValue;
			foreach (SbV3 mv in list2)
			{
				lowest = Math.Max(lowest, func(mv));
			}
			CrotchS = Math.Max(-0.25f, Math.Min(0.45f, lowest));
		}
		for (int num44 = 0; num44 < N; num44++)
		{
			float num45 = float.MaxValue;
			foreach (SbV3 item6 in list2)
			{
				float sqr = (Rest[num44] - item6).Sqr;
				if (sqr < num45)
				{
					num45 = sqr;
				}
			}
			MidDistance[num44] = ((list2.Count > 0) ? ((float)Math.Sqrt(num45)) : 10f);
		}
		NodeBones = new int[N * 4];
		NodeBoneWeights = new float[N * 4];
		List<int> list3 = new List<int>();
		for (int num46 = 0; num46 < num4; num46++)
		{
			if (mine[num46] || (lowerBone[Dominant(m, num46)] && Math.Abs(m.Vertices[num46].x) < 0.12f))
			{
				list3.Add(num46);
			}
		}
		SbV3[] array13 = new SbV3[list3.Count];
		for (int num47 = 0; num47 < array13.Length; num47++)
		{
			array13[num47] = m.Vertices[list3[num47]];
		}
		NearGrid nearGrid = new NearGrid(array13, 64);
		List<int> list4 = new List<int>();
		int[] array14 = new int[8];
		float[] array15 = new float[8];
		Dictionary<int, float> dictionary = new Dictionary<int, float>();
		for (int num48 = 0; num48 < N; num48++)
		{
			int num49 = num48 % JA;
			int num50 = num48 / JA;
			if (num50 != ML - 1 && num50 != L - 1)
			{
				continue;
			}
			for (int num51 = 0; num51 < 8; num51++)
			{
				array14[num51] = -1;
				array15[num51] = float.MaxValue;
			}
			SbV3 sbV9 = ((num50 < ML) ? ((Rest[num48] + Rest[(L - 1) * JA + num49]) * 0.5f) : Rest[num48]);
			nearGrid.Near(sbV9, 8, list4);
			foreach (int item7 in list4)
			{
				int num52 = list3[item7];
				float sqr2 = (m.Vertices[num52] - sbV9).Sqr;
				if (!(sqr2 >= array15[7]))
				{
					int num53 = 7;
					while (num53 > 0 && array15[num53 - 1] > sqr2)
					{
						array15[num53] = array15[num53 - 1];
						array14[num53] = array14[num53 - 1];
						num53--;
					}
					array15[num53] = sqr2;
					array14[num53] = num52;
				}
			}
			dictionary.Clear();
			for (int num54 = 0; num54 < 8; num54++)
			{
				if (array14[num54] < 0)
				{
					continue;
				}
				float num55 = 1f / ((float)Math.Sqrt(array15[num54]) + 0.02f);
				for (int num56 = 0; num56 < 4; num56++)
				{
					float num57 = m.BoneWeight[array14[num54] * 4 + num56];
					if (!(num57 <= 0f))
					{
						int key = m.BoneIndex[array14[num54] * 4 + num56];
						dictionary.TryGetValue(key, out var value);
						dictionary[key] = value + num57 * num55;
					}
				}
			}
			List<KeyValuePair<int, float>> list5 = new List<KeyValuePair<int, float>>(dictionary);
			list5.Sort((KeyValuePair<int, float> x, KeyValuePair<int, float> y) => y.Value.CompareTo(x.Value));
			float num58 = 0f;
			for (int num59 = 0; num59 < 4 && num59 < list5.Count; num59++)
			{
				num58 += list5[num59].Value;
			}
			for (int num60 = 0; num60 < 4; num60++)
			{
				NodeBones[num48 * 4 + num60] = ((num60 < list5.Count) ? list5[num60].Key : 0);
				NodeBoneWeights[num48 * 4 + num60] = ((num60 < list5.Count && num58 > 0f) ? (list5[num60].Value / num58) : 0f);
			}
		}
		for (int num61 = 0; num61 < N; num61++)
		{
			int num62 = num61 % JA;
			int num63 = num61 / JA;
			if (num63 != ML - 1 && num63 != L - 1)
			{
				int num64 = ((num63 < ML) ? (ML - 1) : (L - 1)) * JA + num62;
				for (int num65 = 0; num65 < 4; num65++)
				{
					NodeBones[num61 * 4 + num65] = NodeBones[num64 * 4 + num65];
					NodeBoneWeights[num61 * 4 + num65] = NodeBoneWeights[num64 * 4 + num65];
				}
			}
		}
		List<int> list6 = new List<int>();
		List<int> list7 = new List<int>();
		List<float> list8 = new List<float>();
		for (int num66 = 0; num66 < L; num66++)
		{
			for (int num67 = 0; num67 < J; num67++)
			{
				for (int num68 = 0; num68 < A; num68++)
				{
					int item = Id(num66, num67, num68);
					list6.Add(item);
					list7.Add(Id(num66, num67, num68 + 1));
					list8.Add(1f);
					if (num67 + 1 < J)
					{
						list6.Add(item);
						list7.Add(Id(num66, num67 + 1, num68));
						list8.Add(1f);
						list6.Add(item);
						list7.Add(Id(num66, num67 + 1, num68 + 1));
						list8.Add(0.5f);
						list6.Add(Id(num66, num67, num68 + 1));
						list7.Add(Id(num66, num67 + 1, num68));
						list8.Add(0.5f);
					}
				}
			}
		}
		edgeA = list6.ToArray();
		edgeB = list7.ToArray();
		edgeK = list8.ToArray();
		edgeLambda = new SbV3[edgeA.Length];
		edgeFriction = new float[edgeA.Length];
		edgeDir = new float[edgeA.Length * 3];
		edgeLock = new float[edgeA.Length];
		edgeRelax = new SbV3[edgeA.Length];
		edgeRelaxShare = new float[edgeA.Length];
		edgeInvRest2 = new float[edgeA.Length];
		frictionFactor = new float[edgeA.Length];
		edgeAlpha = new float[edgeA.Length];
		for (int num69 = 0; num69 < edgeA.Length; num69++)
		{
			edgeInvRest2[num69] = 1f / Math.Max(1E-08f, (Rest[edgeA[num69]] - Rest[edgeB[num69]]).Sqr * EdgeStrainRef * EdgeStrainRef);
		}
		List<int> list9 = new List<int>();
		for (int num70 = 0; num70 < L; num70++)
		{
			for (int num71 = 0; num71 + 1 < J; num71++)
			{
				for (int num72 = 0; num72 < A; num72++)
				{
					int num73 = num72 + 1;
					int layer = num70 - 1;
					int item2 = ((num70 == 0) ? (-1 - (num71 * A + num72)) : Id(layer, num71, num72));
					int item3 = ((num70 == 0) ? (-1 - (num71 * A + num73 % A)) : Id(layer, num71, num73));
					int item4 = ((num70 == 0) ? (-1 - ((num71 + 1) * A + num73 % A)) : Id(layer, num71 + 1, num73));
					int item5 = ((num70 == 0) ? (-1 - ((num71 + 1) * A + num72)) : Id(layer, num71 + 1, num72));
					list9.Add(item2);
					list9.Add(item3);
					list9.Add(item4);
					list9.Add(item5);
					list9.Add(Id(num70, num71, num72));
					list9.Add(Id(num70, num71, num73));
					list9.Add(Id(num70, num71 + 1, num73));
					list9.Add(Id(num70, num71 + 1, num72));
				}
			}
		}
		hex = list9.ToArray();
		hexRest = new float[hex.Length / 8];
		hexLambda = new float[hexRest.Length];
		for (int num74 = 0; num74 < hexRest.Length; num74++)
		{
			hexRest[num74] = Math.Abs(HexVolume(num74, null));
		}
		List<int> list10 = new List<int>();
		List<int> list11 = new List<int>();
		List<int> list12 = new List<int>();
		List<float> list13 = new List<float>();
		List<float> list14 = new List<float>();
		List<float> radiusOf = new List<float>();
		List<float> buttBuild = new List<float>();
		for (int num75 = 0; num75 < num4; num75++)
		{
			if (!mine[num75])
			{
				continue;
			}
			float num76 = array[num75];
			if (num76 <= SectionS[0] || num76 >= SectionS[J - 1])
			{
				continue;
			}
			int num77;
			for (num77 = 0; num77 + 1 < J - 1 && SectionS[num77 + 1] <= num76; num77++)
			{
			}
			float num78 = (num76 - SectionS[num77]) / (SectionS[num77 + 1] - SectionS[num77]);
			SbV3 sbV10 = array2[num77] * (1f - num78) + array2[num77 + 1] * num78;
			SbV3 a2 = m.Vertices[num75] - sbV10;
			a2 -= AxisY * SbV3.Dot(a2, AxisY);
			double num79 = Math.Atan2(SbV3.Dot(a2, AxisZ), SbV3.Dot(a2, AxisX));
			if (num79 < 0.0)
			{
				num79 += Math.PI * 2.0;
			}
			float num80 = (float)(num79 / (Math.PI * 2.0) * (double)A);
			int num81 = (int)Math.Floor(num80);
			float num82 = num80 - (float)num81;
			float[] array16 = SkinCurve(num78);
			float[] array17 = SkinCurve(num82);
			list11.Add(list12.Count);
			list10.Add(num75);
			float num83 = (float)Math.Sqrt(a2.Sqr);
			radiusOf.Add(num83);
			float num84 = 0f;
			for (int num85 = 0; num85 < 2; num85++)
			{
				for (int num86 = 0; num86 < 2; num86++)
				{
					num84 += array5[(num77 + num85) * A + (num81 + num86) % A] * ((num85 == 0) ? (1f - num78) : num78) * ((num86 == 0) ? (1f - num82) : num82);
				}
			}
			float x2 = ((num84 > 0.0001f) ? Math.Max(0f, 1f - num83 / num84) : 0f);
			float num87 = (FullRing ? 0f : (1f - Smooth(0.15f, 0.55f, Math.Abs(m.Vertices[num75].x))));
			float holdMid = FullRing ? 1f : Smooth(0.02f, 0.14f, Math.Abs(m.Vertices[num75].x));
			// The fold is carried behind the limb (none in front, at the groin)
			// and away from the cleft's floor (1 to 5 cm off the midline).
			float carryAt = FoldCarry * Smooth(0f, 0.7f, 0.5f - 0.5f * (float)Math.Sin(num79)) * (FullRing ? 1f : Smooth(0.01f, 0.05f, Math.Abs(m.Vertices[num75].x)));
			float baseScale = (1f - Smooth(0.06f, 0.32f, x2) * num87) * LimbEnvelope(num76, carryAt);
			int nodeStart = list12.Count;
			for (int num88 = 0; num88 < 4; num88++)
			{
				int j2 = Math.Max(0, Math.Min(J - 1, num77 - 1 + num88));
				for (int num89 = 0; num89 < 4; num89++)
				{
					float num90 = array16[num88] * array17[num89];
					if (!(Math.Abs(num90) < 1E-07f))
					{
						list12.Add(Id(L - 1, j2, num81 - 1 + num89));
						list13.Add(num90);
					}
				}
			}
			// The butt is held only right at the cleft (3 cm), not over
			// the 14 cm that keeps the crotch still in front - the cheeks would
			// move at about half while the outer hip moves fully.
			float bShare = 0f;
			if (!ArmMode && Segment == 0)
			{
				float ws = 0f;
				float bs = 0f;
				for (int nk = nodeStart; nk < list12.Count; nk++)
				{
					// ButtWeight is by height only (everything above the fold,
					// front included); the cleft rule is for the cheeks - the
					// back. ButtWeight alone would free the front crotch and the
					// inner thigh tops: skin through shorts and tights.
					int nd = list12[nk];
					bs += ButtWeight[nd] * Smooth(0.55f, 0.9f, OwnerBack[nd]) * list13[nk];
					ws += list13[nk];
				}
				bShare = (ws > 1E-06f) ? Math.Max(0f, Math.Min(1f, bs / ws)) : 0f;
			}
			float holdButt = Smooth(0.004f, 0.03f, Math.Abs(m.Vertices[num75].x));
			list14.Add(baseScale * (holdMid + (holdButt - holdMid) * bShare));
			buttBuild.Add(bShare);
		}
		list11.Add(list12.Count);
		List<float> list15 = new List<float>();
		if (m.Triangles != null)
		{
			SmoothAlongSurface(m, list10, list14, (int v) => lowerBone[Dominant(m, v)] && !mine[v], list15, !FullRing || ArmMode);
		}
		SkinLimit = new float[list10.Count];
		for (int num91 = 0; num91 < SkinLimit.Length; num91++)
		{
			float lim = SkinLimitAt((list15.Count == list10.Count) ? list15[num91] : float.MaxValue, radiusOf[num91]);
			float bs2 = (num91 < buttBuild.Count) ? buttBuild[num91] : 0f;
			if (bs2 > 0f)
			{
				lim += (Math.Max(lim, ButtCeilShare * radiusOf[num91]) - lim) * bs2;
			}
			SkinLimit[num91] = lim;
		}
		if (Segment == SbGame.BellySegment && list15.Count == list10.Count)
		{
			skinEdgeDistance = list15.ToArray();
		}
		SkinVertex = list10.ToArray();
		SkinStart = list11.ToArray();
		SkinNode = list12.ToArray();
		SkinWeight = list13.ToArray();
		SkinScale = list14.ToArray();
		SkinRadius = radiusOf.ToArray();
		if (m.Triangles != null)
		{
			BuildFoldGuard(m, list10, (int v) => lowerBone[Dominant(m, v)] && !mine[v]);
		}
		U = new SbV3[N];
		Velocity = new SbV3[N];
		old = new SbV3[N];
		accel = new SbV3[N];
		load = new SbV3[N];
		relax = new SbV3[N];
		lambdaAxis = new float[N * 3];
		invMass = new float[N];
		kN = new float[N];
		uLim = new float[N];
		gainArr = new float[N];
		pushDir = new float[N * 3];
		limbFlesh = new float[N];
		impactArr = new float[N];
		gravityArr = new float[N];
		damp = new float[N];
		kMember = new float[N];
		cap = new float[N];
		largeRef = new float[N];
		largeGain = new float[N];
		relaxShare = new float[N];
		axis = new float[N * 9];
		axisCompliance = new float[N * 3];
		dirM = new float[N * 3];
		dampFactor = new float[N];
		largeStep = new float[N];
		largeInvRef2 = new float[N];
		largeSwingInv2 = new float[N];
		kneeMean = new SbV3[N];
		preload = new float[N];
		dashC = new float[N];
		largeC = new float[N];
		wallC = new float[N];
		wallGain = new float[N];
		wallStep = new float[N];
		wallNow = new float[N];
		braceK = new float[N];
		chainC = new float[L];
		chainD = new float[L];
		chainR = new SbV3[L];
		lpW = new float[N];
		lpRate = new float[N];
		lpComp = new float[N];
		gainLP = new float[N];
		accLP1 = new SbV3[N];
		accLP2 = new SbV3[N];
		Configure(Defaults(thigh: false), Defaults(thigh: true));
	}

	private void DepthStructure(float buttW, float theta, float[] radii, float[] mass, float[] band)
	{
		radii[0] = 0.22f;
		radii[1] = 0.55f;
		mass[0] = 2f;
		band[0] = 1f;
		if (L == 2)
		{
			radii[2] = 1f;
			mass[1] = 1f;
			band[1] = 1f;
			return;
		}
		radii[2] = 1f - 0.45f * SurfaceThickness;
		radii[3] = 1f;
		mass[1] = 1f - SurfaceMass;
		mass[2] = SurfaceMass;
		band[1] = 1f - SurfaceThickness;
		band[2] = SurfaceThickness;
	}

	/// <summary>Smooths the skin scale over the region's surface and measures
	/// each vertex's distance along the surface to the region's edge (the
	/// skin ceiling grows from it). A cut piece of skin (stillEdge: a leg,
	/// whose edge is the still skin of the waist and the crotch midline)
	/// has its scale held at zero along that edge and at the midline, so
	/// the motion fades to nothing there. A whole ring - the belly, an arm -
	/// is held only at its two ends, and the envelope of its length
	/// (JointHold) already holds them: zeroing its edge as well and
	/// diffusing from there over a ring a hand and a half long would leave
	/// the middle at a quarter and the navel pinned.</summary>
	private static void SmoothAlongSurface(SbLowerMeshInput m, List<int> rows, List<float> scale, Func<int, bool> otherSide, List<float> heldDistance, bool stillEdge)
	{
		int count = rows.Count;
		Dictionary<long, int> dictionary = new Dictionary<long, int>(count);
		int[] array = new int[count];
		int[] array2 = new int[m.Vertices.Length];
		for (int i = 0; i < array2.Length; i++)
		{
			array2[i] = -1;
		}
		for (int j = 0; j < count; j++)
		{
			SbV3 sbV = m.Vertices[rows[j]];
			long key = ((long)(Math.Round((double)sbV.x * 10000.0) + 1048576.0) << 42) | ((long)(Math.Round((double)sbV.y * 10000.0) + 1048576.0) << 21) | (long)(Math.Round((double)sbV.z * 10000.0) + 1048576.0);
			if (!dictionary.TryGetValue(key, out var value))
			{
				value = (dictionary[key] = dictionary.Count);
			}
			array[j] = value;
			array2[rows[j]] = j;
		}
		int count3 = dictionary.Count;
		List<int>[] array3 = new List<int>[count3];
		float[] array4 = new float[count3];
		int[] array5 = new int[count3];
		bool[] array6 = new bool[count3];
		for (int k = 0; k < count3; k++)
		{
			array3[k] = new List<int>(6);
		}
		for (int l = 0; l < count; l++)
		{
			int num = array[l];
			array4[num] += scale[l];
			array5[num]++;
			if (stillEdge && Math.Abs(m.Vertices[rows[l]].x) < 0.02f)
			{
				array6[num] = true;
			}
		}
		for (int n = 0; n < count3; n++)
		{
			array4[n] /= Math.Max(1, array5[n]);
		}
		int[] triangles = m.Triangles;
		for (int num2 = 0; num2 + 2 < triangles.Length; num2 += 3)
		{
			for (int num3 = 0; num3 < 3; num3++)
			{
				int num4 = triangles[num2 + num3];
				int num5 = triangles[num2 + (num3 + 1) % 3];
				int num6 = (((uint)num4 < (uint)array2.Length) ? array2[num4] : (-1));
				int num7 = (((uint)num5 < (uint)array2.Length) ? array2[num5] : (-1));
				bool flag = num6 >= 0;
				bool flag2 = num7 >= 0;
				if (flag && !flag2 && !otherSide(num5))
				{
					array6[array[num6]] = true;
					if (stillEdge)
					{
						array4[array[num6]] = 0f;
					}
				}
				if (flag2 && !flag && !otherSide(num4))
				{
					array6[array[num7]] = true;
					if (stillEdge)
					{
						array4[array[num7]] = 0f;
					}
				}
				if (!flag || !flag2)
				{
					continue;
				}
				int num8 = array[num6];
				int num9 = array[num7];
				if (num8 != num9)
				{
					if (!array3[num8].Contains(num9))
					{
						array3[num8].Add(num9);
					}
					if (!array3[num9].Contains(num8))
					{
						array3[num9].Add(num8);
					}
				}
			}
		}
		int[] array7 = new int[count3 + 1];
		for (int num10 = 0; num10 < count3; num10++)
		{
			array7[num10 + 1] = array7[num10] + array3[num10].Count;
		}
		int[] array8 = new int[array7[count3]];
		for (int num11 = 0; num11 < count3; num11++)
		{
			array3[num11].CopyTo(array8, array7[num11]);
		}
		float[] array9 = new float[count3];
		for (int num12 = 0; num12 < SurfaceSmoothing; num12++)
		{
			for (int num13 = 0; num13 < count3; num13++)
			{
				if (array6[num13] || array7[num13 + 1] == array7[num13])
				{
					array9[num13] = array4[num13];
					continue;
				}
				float num14 = 0f;
				for (int num15 = array7[num13]; num15 < array7[num13 + 1]; num15++)
				{
					num14 += array4[array8[num15]];
				}
				array9[num13] = 0.5f * array4[num13] + 0.5f * num14 / (float)(array7[num13 + 1] - array7[num13]);
			}
			float[] array10 = array4;
			array4 = array9;
			array9 = array10;
		}
		for (int num16 = 0; num16 < count; num16++)
		{
			scale[num16] = array4[array[num16]];
		}
		SbV3[] array11 = new SbV3[count3];
		for (int num17 = 0; num17 < count; num17++)
		{
			array11[array[num17]] = m.Vertices[rows[num17]];
		}
		float[] array12 = new float[array8.Length];
		for (int num18 = 0; num18 < count3; num18++)
		{
			for (int num19 = array7[num18]; num19 < array7[num18 + 1]; num19++)
			{
				int num20 = array8[num19];
				array12[num19] = (float)Math.Sqrt((array11[num18] - array11[num20]).Sqr);
			}
		}
		float[] array13 = new float[count3];
		for (int num21 = 0; num21 < count3; num21++)
		{
			array13[num21] = (array6[num21] ? 0f : float.MaxValue);
		}
		for (int num22 = 0; num22 < 2000; num22++)
		{
			bool flag3 = false;
			for (int num23 = 0; num23 < count3; num23++)
			{
				float num24 = array13[num23];
				for (int num25 = array7[num23]; num25 < array7[num23 + 1]; num25++)
				{
					int num26 = array8[num25];
					if (array13[num26] != float.MaxValue)
					{
						float num27 = array13[num26] + array12[num25];
						if (num27 < num24)
						{
							num24 = num27;
						}
					}
				}
				if (num24 < array13[num23])
				{
					array13[num23] = num24;
					flag3 = true;
				}
			}
			if (!flag3)
			{
				break;
			}
		}
		heldDistance.Clear();
		for (int num28 = 0; num28 < count; num28++)
		{
			heldDistance.Add((array13[array[num28]] == float.MaxValue) ? 10f : array13[array[num28]]);
		}
	}

	internal static float SkinClampScale(float mag2, float lim)
	{
		float num = SkinKnee * lim;
		if (mag2 <= num * num)
		{
			return 1f;
		}
		float num2 = (float)Math.Sqrt(mag2);
		float num3 = lim - num;
		return (num + num3 * (float)Math.Tanh((num2 - num) / num3)) / num2;
	}

	private void LimitMobilityGradient(float[] mob)
	{
		int num = (L - 1) * JA;
		for (int i = 0; i < 32; i++)
		{
			bool flag = false;
			for (int j = 0; j < edgeA.Length; j++)
			{
				int num2 = edgeA[j];
				int num3 = edgeB[j];
				if (num2 >= num && num3 >= num && !Virtual[num2] && !Virtual[num3])
				{
					float num4 = (float)Math.Sqrt((Rest[num2] - Rest[num3]).Sqr) * MobilitySlope;
					int num5 = num2 - num;
					int num6 = num3 - num;
					if (mob[num5] > mob[num6] + num4)
					{
						mob[num5] = mob[num6] + num4;
						flag = true;
					}
					else if (mob[num6] > mob[num5] + num4)
					{
						mob[num6] = mob[num5] + num4;
						flag = true;
					}
				}
			}
			if (!flag)
			{
				break;
			}
		}
	}

	private static float[] SkinCurve(float t)
	{
		float[] array = CatmullRom(t);
		if (SkinSpline <= 0f)
		{
			return array;
		}
		float num = t * t;
		float num2 = num * t;
		float num3 = 1f - t;
		float[] array2 = new float[4]
		{
			num3 * num3 * num3 / 6f,
			(3f * num2 - 6f * num + 4f) / 6f,
			(-3f * num2 + 3f * num + 3f * t + 1f) / 6f,
			num2 / 6f
		};
		for (int i = 0; i < 4; i++)
		{
			array[i] += (array2[i] - array[i]) * SkinSpline;
		}
		return array;
	}

	private static float[] CatmullRom(float t)
	{
		float num = t * t;
		float num2 = num * t;
		return new float[4]
		{
			0.5f * (0f - num2 + 2f * num - t),
			0.5f * (3f * num2 - 5f * num + 2f),
			0.5f * (-3f * num2 + 4f * num + t),
			0.5f * (num2 - num)
		};
	}

	internal static SbLowerParams Defaults(bool thigh)
	{
		SbLowerParams result = default(SbLowerParams);
		result.Enabled = true;
		result.Follow = 50f;
		result.Speed = 0f;
		result.Amount = 1f;
		result.Impact = 1f;
		result.Bounce = 0.45f;
		result.Brace = 50f;
		result.Smooth = (thigh ? 0f : 50f);
		result.Gravity = 0.5f;
		result.Tone = 1f;
		result.Vertical = 50f;
		result.Lateral = 50f;
		result.Forward = 50f;
		result.Softness = 50f;
		result.Mobility = 50f;
		result.Depth = 50f;
		result.Visco = 50f;
		result.Aniso = 50f;
		result.A0 = 1f;
		result.A1 = 1f;
		result.A2 = 1f;
		result.B0 = 1f;
		result.B1 = 1f;
		result.B2 = 1f;
		result.B3 = 1f;
		result.MidPos = 0.48f;
		return result;
	}

	private static float MidKnot(SbLowerParams thigh)
	{
		if (!(thigh.MidPos > 0f))
		{
			return 0.48f;
		}
		return Clamp(thigh.MidPos, 0.3f, 0.66f);
	}

	private static float Knots(float x, float p0, float v0, float p1, float v1, float p2, float v2)
	{
		if (x <= p0)
		{
			return v0;
		}
		if (x >= p2)
		{
			return v2;
		}
		float num;
		float num2;
		float num3;
		if (x < p1)
		{
			num = v0;
			num2 = v1;
			num3 = (x - p0) / (p1 - p0);
		}
		else
		{
			num = v1;
			num2 = v2;
			num3 = (x - p1) / (p2 - p1);
		}
		num3 = num3 * num3 * (3f - 2f * num3);
		return num + (num2 - num) * num3;
	}

	private static float Clamp(float v, float lo, float hi)
	{
		if (!(v < lo))
		{
			if (!(v > hi))
			{
				return v;
			}
			return hi;
		}
		return lo;
	}

	internal float ZoneFactor(int i, SbLowerParams butt, SbLowerParams thigh)
	{
		float x = SCoord[i];
		float num = Theta[i];
		float num2 = ButtOwner[i];
		float[] thighAlongKnots = ThighAlongKnots;
		float num3 = Knots(x, thighAlongKnots[0], Clamp(thigh.A0, 0.5f, 2f), MidKnot(thigh), Clamp(thigh.A1, 0.5f, 2f), thighAlongKnots[2], Clamp(thigh.A2, 0.5f, 2f));
		float num4 = (num % 360f + 360f) % 360f / 90f;
		int num5 = (int)Math.Floor(num4) % 4;
		float num6 = num4 - (float)Math.Floor(num4);
		num6 = num6 * num6 * (3f - 2f * num6);
		float num7 = Ring(thigh, num5);
		float num8 = Ring(thigh, (num5 + 1) % 4);
		float num9 = num7 + (num8 - num7) * num6;
		float[] buttVertFromFold = ButtVertFromFold;
		float num10 = Knots(x, FoldS + buttVertFromFold[0], Clamp(butt.A0, 0.5f, 2f), FoldS + buttVertFromFold[1], Clamp(butt.A1, 0.5f, 2f), FoldS + buttVertFromFold[2], Clamp(butt.A2, 0.5f, 2f));
		float x2 = ((num < 100f) ? (num + 360f) : num);
		float[] buttHorizKnots = ButtHorizKnots;
		float num11 = Knots(x2, buttHorizKnots[0], Clamp(butt.B0, 0.5f, 2f), buttHorizKnots[1], Clamp(butt.B1, 0.5f, 2f), buttHorizKnots[2], Clamp(butt.B2, 0.5f, 2f));
		return Clamp(num3 * num9 * (1f - num2) + num10 * num11 * num2, 0.35f, 3f);
	}

	private static float Ring(SbLowerParams p, int k)
	{
		return Clamp(k switch
		{
			2 => p.B3, 
			1 => p.B0, 
			0 => p.B1, 
			_ => p.B2, 
		}, 0.5f, 2f);
	}

	private float MapSizeAt(float z, float buttShare)
	{
		return (float)Math.Pow(z, MapSize + (MapSizeButt - MapSize) * buttShare);
	}

	private static float Bump(float angle, float centre, float width)
	{
		float num = Math.Abs(((angle - centre) % 360f + 540f) % 360f - 180f) / width;
		if (!(num >= 1f))
		{
			return 0.5f + 0.5f * (float)Math.Cos(Math.PI * (double)num);
		}
		return 0f;
	}

	private float IliotibialHoldAt(int i)
	{
		return IliotibialHold * Bump(Theta[i], IliotibialCentre, IliotibialWidth) * Smooth(IliotibialEnd, IliotibialStart, SCoord[i]);
	}

	private float AnatomicalMobilityOf(int i)
	{
		if (baseMobility == null)
		{
			baseMobility = new float[N];
			for (int j = 0; j < N; j++)
			{
				baseMobility[j] = float.NaN;
			}
		}
		float num = baseMobility[i];
		if (float.IsNaN(num))
		{
			num = (baseMobility[i] = AnatomicalMobility(i, default(SbLowerParams), default(SbLowerParams)));
		}
		return num;
	}

	private float AnatomicalMobility(int i, SbLowerParams butt, SbLowerParams thigh)
	{
		float num = SCoord[i];
		float num2 = Theta[i];
		float num3 = ButtWeight[i];
		double num4 = (double)num2 * Math.PI / 180.0;
		float num5 = ThighFloor + (1f - ThighFloor) * (float)Math.Pow(0.5 + 0.5 * Math.Cos(num4 - (double)ThighCentre * Math.PI / 180.0), ThighExp);
		float num6 = ThighFade(num);
		float num7 = 1f - GroinHold * Bump(num2, GroinCentre, GroinWidth) * Smooth(GroinFade, 0.02f, num);
		float num8 = num5 * num6 * num7;
		float num9 = (ButtFloor + (1f - ButtFloor) * Bump(num2, ButtCentre, ButtHalfWidth)) * (1f - Bump(num2, 110f, 70f)) * (float)Math.Pow(Smooth(ButtTop, ButtFull, num), ButtVertExp);
		float num10 = num8 * (1f - num3) + num9 * num3;
		num10 *= Smooth(MidNear, MidFar, MidDistance[i]);
		if (FoldHold > 0f)
		{
			float num11 = (num - FoldS) / FoldW;
			num10 *= 1f - FoldHold * Bump(num2, FoldCentre, FoldWidth) * (float)Math.Exp((0f - num11) * num11);
		}
		num10 *= Math.Max(0.75f, Math.Min(1.2f, (float)Math.Sqrt(Thickness[i] / 0.3f)));
		return Math.Max(0f, Math.Min(1.2f, num10));
	}

	private float DetectFold(SbLowerMeshInput m, bool[] mine, Func<SbV3, float> sOf, float lateralSign)
	{
		float[] array = new float[70];
		bool[] array2 = new bool[70];
		float num = Hip.x * lateralSign;
		SbV3 b = AxisZ * -1f;
		if (m.Normals == null || !(num > 0.0001f))
		{
			return FoldDefault;
		}
		for (int i = 0; i < m.Vertices.Length; i++)
		{
			if (!mine[i] || SbV3.Dot(m.Normals[i], b) < 0.5f)
			{
				continue;
			}
			float num2 = m.Vertices[i].x * lateralSign;
			if (num2 < 0.3f * num || num2 > 0.9f * num)
			{
				continue;
			}
			int num3 = (int)Math.Floor((sOf(m.Vertices[i]) - -0.25f) / 0.01f);
			if (num3 >= 0 && num3 < 70)
			{
				float num4 = SbV3.Dot(m.Vertices[i] - Hip, b);
				if (!array2[num3] || num4 > array[num3])
				{
					array[num3] = num4;
					array2[num3] = true;
				}
			}
		}
		for (int j = 0; j < 70; j++)
		{
			if (!array2[j])
			{
				int num5 = j - 1;
				int k = j + 1;
				while (num5 >= 0 && !array2[num5])
				{
					num5--;
				}
				for (; k < 70 && !array2[k]; k++)
				{
				}
				if (num5 < 0 && k >= 70)
				{
					return FoldDefault;
				}
				array[j] = ((num5 < 0) ? array[k] : ((k >= 70) ? array[num5] : (array[num5] + (array[k] - array[num5]) * (float)(j - num5) / (float)(k - num5))));
			}
		}
		float[] array3 = new float[70];
		for (int l = 0; l < 70; l++)
		{
			array3[l] = (array[Math.Max(0, l - 1)] + array[l] + array[Math.Min(69, l + 1)]) / 3f;
		}
		int num6 = 0;
		for (int n = 0; n < 70; n++)
		{
			float num7 = -0.25f + ((float)n + 0.5f) * 0.01f;
			if (num7 > -0.2f && num7 < 0.15f && array3[n] > array3[num6])
			{
				num6 = n;
			}
		}
		int num8 = -1;
		float num9 = 0f;
		for (int num10 = num6; num10 + 1 < 70; num10++)
		{
			float num11 = array3[num10] - array3[num10 + 1];
			if (num11 > num9)
			{
				num9 = num11;
				num8 = num10;
			}
		}
		if (num8 < 0 || num9 <= 0f)
		{
			return FoldDefault;
		}
		for (int num12 = num8; num12 + 1 < 70; num12++)
		{
			if (array3[num12] - array3[num12 + 1] < FoldSlope * num9)
			{
				return Clamp(-0.25f + (float)(num12 + 1) * 0.01f, 0.08f, 0.32f);
			}
		}
		return FoldDefault;
	}

	private float MuscleMobility(int i, float fatMob)
	{
		float x = SCoord[i];
		float angle = Theta[i];
		float num = ButtWeight[i];
		float num2 = Smooth(0.6f, 0.88f, x) * (1f - BellyMedialis * Bump(angle, 130f, 40f));
		float num3 = Smooth(0.02f, 0.18f, x) * (1f - num2) * (1f - BellyOuter * Bump(angle, 0f, 55f));
		float num4 = Bump(angle, 275f, 85f) * Smooth(-0.42f, -0.2f, x);
		float num5 = (num3 * (1f - num) + num4 * num) * Smooth(MidNear, MidFar, MidDistance[i]);
		return Math.Max(MuscleOfFat * fatMob, MuscleBelly * num5);
	}

	private void SetOwnership(bool withThigh)
	{
		float num = (withThigh ? OwnerBelowThigh : OwnerBelow);
		for (int i = 0; i < N; i++)
		{
			ButtOwner[i] = ButtWeight[i] + (Smooth(FoldS + num, FoldS - OwnerAbove, SCoord[i]) - ButtWeight[i]) * OwnerBack[i];
		}
	}

	/// <summary>Self-test (latnoise): the lattice's fastest nodes - where
	/// its motion sits while the body is still (layer, section, sector;
	/// v virtual, p pinned; speed, displacement, drive, lattice units).</summary>
	internal string NoiseReport(int top)
	{
		if (Velocity == null || U == null || accel == null)
		{
			return "no state";
		}
		List<int> idx = new List<int>(N);
		for (int i = 0; i < N; i++)
		{
			idx.Add(i);
		}
		idx.Sort((int a, int b) => Velocity[b].Sqr.CompareTo(Velocity[a].Sqr));
		float thr = SleepSpeed * SbSkin.LowerBindScale;
		int moving = 0;
		for (int i = 0; i < N; i++)
		{
			if (!Pinned[i] && Velocity[i].Sqr > thr * thr)
			{
				moving++;
			}
		}
		System.Text.StringBuilder sb = new System.Text.StringBuilder();
		sb.Append("moving ").Append(moving).Append('/').Append(N).Append(" steps ").Append(Steps).Append(" asleep ").Append(Asleep ? 1 : 0).Append(" intensity ").Append(LastIntensity.ToString("F3", System.Globalization.CultureInfo.InvariantCulture)).Append(':');
		for (int k = 0; k < top && k < idx.Count; k++)
		{
			int i = idx[k];
			sb.Append(' ').Append(i).Append("[l").Append(i / JA).Append(" s").Append(i % JA / A).Append(" a").Append(i % A).Append(']')
				.Append(Virtual[i] ? "v" : "").Append(Pinned[i] ? "p" : "")
				.Append(" v=").Append(Math.Sqrt(Velocity[i].Sqr).ToString("F4", System.Globalization.CultureInfo.InvariantCulture))
				.Append(" u=").Append(Math.Sqrt(U[i].Sqr).ToString("F4", System.Globalization.CultureInfo.InvariantCulture))
				.Append(" a=").Append(Math.Sqrt(accel[i].Sqr).ToString("F2", System.Globalization.CultureInfo.InvariantCulture));
		}
		return sb.ToString();
	}

	/// <summary>Every node's state as CSV (the self-test's latdump): where it
	/// sits in the lattice, its room and ceiling, its displacement and speed,
	/// the drive, the gravity load and the creep on it. Lattice units.</summary>
	internal string NodeDump()
	{
		System.Text.StringBuilder sb = new System.Text.StringBuilder("node,layer,section,sector,pinned,uLim,cap,ux,uy,uz,u,rel,soft,speed,accel,accLP2,load,gravGain,gain,relax,relaxShare\n");
		for (int i = 0; i < N; i++)
		{
			SbV3 ui = U[i];
			sb.Append(i).Append(',').Append(i / JA).Append(',').Append((i % JA) / A).Append(',').Append(i % A).Append(',')
				.Append(Pinned[i] ? 1 : 0).Append(',')
				.Append(Fmt(uLim[i])).Append(',').Append(Fmt(cap[i])).Append(',')
				.Append(Fmt(ui.x)).Append(',').Append(Fmt(ui.y)).Append(',').Append(Fmt(ui.z)).Append(',').Append(Fmt((float)Math.Sqrt(ui.Sqr))).Append(',')
				.Append(Fmt((i >= JA) ? (float)Math.Sqrt((ui - U[i - JA]).Sqr) : (float)Math.Sqrt(ui.Sqr))).Append(',')
				.Append(Fmt((axisSoft != null && i < axisSoft.Length) ? axisSoft[i] : 0f)).Append(',')
				.Append(Fmt((float)Math.Sqrt(Velocity[i].Sqr))).Append(',')
				.Append(Fmt((accel != null) ? (float)Math.Sqrt(accel[i].Sqr) : 0f)).Append(',')
				.Append(Fmt((accLP2 != null) ? (float)Math.Sqrt(accLP2[i].Sqr) : 0f)).Append(',')
				.Append(Fmt((load != null) ? (float)Math.Sqrt(load[i].Sqr) : 0f)).Append(',')
				.Append(Fmt(gravityArr[i])).Append(',').Append(Fmt(gainArr[i])).Append(',')
				.Append(Fmt((float)Math.Sqrt(relax[i].Sqr))).Append(',').Append(Fmt(relaxShare[i])).Append('\n');
		}
		return sb.ToString();
	}

	private static string Fmt(float v)
	{
		return v.ToString("G6", System.Globalization.CultureInfo.InvariantCulture);
	}

	/// <summary>Where this lattice's skin may move and how far it does, by
	/// lattice section from the top: the vertices' median ceiling (SkinLimit
	/// x its scale x Reach, mm), median build scale, 90th percentile of the
	/// swing envelope and of the raw outer-layer field right now (mm).</summary>
	internal string CeilingReport()
	{
		if (U == null || SkinVertex == null || SkinLimit == null || SkinStart == null)
		{
			return "no state";
		}
		System.Globalization.CultureInfo ci = System.Globalization.CultureInfo.InvariantCulture;
		int S = JA / A;
		float mm = 1000f / SbSkin.LowerBindScale;
		List<float>[] lim = new List<float>[S];
		List<float>[] sc = new List<float>[S];
		List<float>[] env = new List<float>[S];
		List<float>[] raw = new List<float>[S];
		for (int s = 0; s < S; s++)
		{
			lim[s] = new List<float>();
			sc[s] = new List<float>();
			env[s] = new List<float>();
			raw[s] = new List<float>();
		}
		for (int i = 0; i < SkinVertex.Length; i++)
		{
			float ws = 0f;
			float sec = 0f;
			SbV3 u = default(SbV3);
			for (int j = SkinStart[i]; j < SkinStart[i + 1]; j++)
			{
				int node = SkinNode[j];
				float w = SkinWeight[j];
				ws += w;
				sec += w * (float)(node % JA / A);
				u += U[node] * w;
			}
			int band = Math.Max(0, Math.Min(S - 1, (int)Math.Round(sec / Math.Max(1E-06f, ws))));
			lim[band].Add(SkinLimit[i] * skinLimitScale * ThighReach * mm);
			sc[band].Add(SkinScale[i]);
			env[band].Add((skinMs != null && i < skinMs.Length) ? ((float)Math.Sqrt(2f * skinMs[i]) * mm) : 0f);
			raw[band].Add((float)Math.Sqrt(u.Sqr) * SkinScale[i] * mm);
		}
		System.Text.StringBuilder sb = new System.Text.StringBuilder();
		sb.Append("limitScale ").Append(skinLimitScale.ToString("F2", ci)).Append(" reach ").Append(ThighReach.ToString("F2", ci)).Append(" knee ").Append(SkinKnee.ToString("F2", ci)).Append(" in ").Append((SkinInShare * skinInScale).ToString("F2", ci)).Append(" | section: n ceiling/scale/envelope/raw");
		for (int s = 0; s < S; s++)
		{
			if (lim[s].Count == 0)
			{
				continue;
			}
			sb.Append(" | s").Append(s).Append(": ").Append(lim[s].Count).Append(' ').Append(Pct(lim[s], 0.5f).ToString("F1", ci)).Append('/').Append(Pct(sc[s], 0.5f).ToString("F2", ci)).Append('/').Append(Pct(env[s], 0.9f).ToString("F1", ci)).Append('/').Append(Pct(raw[s], 0.9f).ToString("F1", ci));
		}
		return sb.ToString();
	}

	private static float Pct(List<float> v, float p)
	{
		v.Sort();
		return v[Math.Max(0, Math.Min(v.Count - 1, (int)(p * (float)(v.Count - 1))))];
	}

	/// <summary>Resting: the tissue has settled, nothing
	/// moves the body and nothing touches it - Step is skipped (it is the
	/// costly part: 3 substeps x 4 constraint passes over ~550 nodes). The
	/// skin keeps its settled shape (sag included). It wakes in the same frame
	/// the body accelerates, tilts or is touched.</summary>
	internal bool Asleep;

	private float quietTime;

	/// <summary>Quiet this long (s of game time) and the lattice sleeps
	/// (SleepNow).</summary>
	internal const float SleepHoldS = 0.75f;

	private SbV3[] sleepLoad;

	internal void Wake()
	{
		Asleep = false;
		quietTime = 0f;
	}

	/// <summary>True: skip this frame's Step. The lattice falls asleep once
	/// it has been quiet for SleepHoldS of game time.</summary>
	internal bool SleepNow(bool touched, float dt)
	{
		if (touched || !history || load == null || Velocity == null)
		{
			Wake();
			return false;
		}
		if (Asleep)
		{
			if (LastIntensity > 0.12f)
			{
				Wake();
				return false;
			}
			for (int i = 0; i < N; i++)
			{
				SbV3 sbV = load[i] - sleepLoad[i];
				if (sbV.Sqr > 0.0004f * load[i].Sqr + 1E-08f)
				{
					Wake();
					return false;
				}
			}
			return true;
		}
		float num = 0f;
		for (int j = 0; j < N; j++)
		{
			if (!Pinned[j])
			{
				num = Math.Max(num, Velocity[j].Sqr);
			}
		}
		float num2 = SleepSpeed * SbSkin.LowerBindScale;
		if (num < num2 * num2 && LastIntensity < 0.06f)
		{
			quietTime += Math.Max(0f, dt);
			if (quietTime >= SleepHoldS)
			{
				Asleep = true;
				if (sleepLoad == null || sleepLoad.Length != N)
				{
					sleepLoad = new SbV3[N];
				}
				Array.Copy(load, sleepLoad, N);
				return true;
			}
		}
		else
		{
			quietTime = 0f;
		}
		return false;
	}

	private float[] skinButt;

	/// <summary>Per skin vertex: how much of it the butt owns (0..1).</summary>
	internal float[] SkinButtShare()
	{
		float[] a = skinButt;
		if (a != null)
		{
			return a;
		}
		a = new float[SkinVertex.Length];
		for (int i = 0; i < a.Length; i++)
		{
			float s = 0f;
			float w = 0f;
			for (int j = SkinStart[i]; j < SkinStart[i + 1]; j++)
			{
				s += ButtOwner[SkinNode[j]] * SkinWeight[j];
				w += SkinWeight[j];
			}
			a[i] = (w > 1E-06f) ? Math.Max(0f, Math.Min(1f, s / w)) : 0f;
		}
		skinButt = a;
		return a;
	}

	internal void Configure(SbLowerParams butt, SbLowerParams thigh)
	{
		Wake();
		bool enabled = butt.Enabled;
		bool enabled2 = thigh.Enabled;
		SetOwnership(enabled && enabled2);
		skinButt = null;
		shownScale = 0f;
		ButtInward = butt.Inward;
		ButtReach = (butt.Reach > 0f) ? butt.Reach : 1f;
		ThighReach = (thigh.Reach > 0f) ? thigh.Reach : 1f;
		// The direction sliders below 50: a share of the drawn motion along
		// that axis, down to none at 0 (as for the bone zones).
		buttShare = new SbV3(DirShare(butt.Lateral), DirShare(butt.Vertical), DirShare(butt.Forward));
		thighShare = new SbV3(DirShare(thigh.Lateral), DirShare(thigh.Vertical), DirShare(thigh.Forward));
		if (!enabled)
		{
			butt = Defaults(thigh: false);
			butt.Enabled = false;
		}
		if (!enabled2)
		{
			thigh = Defaults(thigh: true);
			thigh.Enabled = false;
			thigh.Aniso = 0f;
		}
		zoneMid = MidKnot(thigh);
		butt.Mobility = 50f;
		butt.Aniso = 0f;
		float num = AmountOf(butt.Amount);
		thigh.Amount = AmountOf(thigh.Amount);
		if (driveArr == null)
		{
			driveArr = new float[N];
		}
		int num2 = (L - 1) * JA;
		float[] array = new float[JA];
		float[] array2 = new float[JA];
		if (fatFreq == null)
		{
			fatFreq = new float[JA];
		}
		for (int i = 0; i < JA; i++)
		{
			float num3 = AnatomicalMobilityOf(num2 + i);
			array2[i] = 1f + (ZoneFactor(num2 + i, butt, thigh) - 1f) * Smooth(ZoneHoldMob, ZoneFullMob, num3);
			array[i] = Math.Min(1.25f, num3);
		}
		LimitMobilityGradient(array);
		if (VirtualFollow > 0f)
		{
			for (int j = 0; j < JA; j++)
			{
				if (!Virtual[num2 + j])
				{
					continue;
				}
				int num4 = j / A;
				int num5 = j % A;
				float num6 = 0f;
				for (int k = 1; k < A / 2; k++)
				{
					if (num6 != 0f)
					{
						break;
					}
					int num7 = num4 * A + (num5 + k) % A;
					int num8 = num4 * A + (num5 - k + A) % A;
					if (!Virtual[num2 + num7])
					{
						num6 = Math.Max(num6, array[num7]);
					}
					if (!Virtual[num2 + num8])
					{
						num6 = Math.Max(num6, array[num8]);
					}
				}
				array[j] = VirtualFollow * num6;
			}
		}
		float[] array3 = new float[JA];
		for (int l = 0; l < JA; l++)
		{
			array3[l] = MuscleMobility(num2 + l, array[l]);
		}
		float[] array4 = new float[2 * JA];
		for (int m = 0; m < 2; m++)
		{
			for (int n = 0; n < JA; n++)
			{
				bool flag = m == 0;
				int num9 = (flag ? n : (num2 + n));
				int num10 = m * JA + n;
				float val = (flag ? array3[n] : array[n]);
				float num11 = 1f - Math.Min(1f, val);
				float num12 = (flag ? 1f : Math.Max(PadMin, Math.Min(1.25f, (float)Math.Pow(PadRef / Math.Max(0.05f, Thickness[num9]), PadExp))));
				array4[num10] = (flag ? (baseMuscle * (1f + 0.8f * num11)) : (baseFat * num12 * (1f + 1.2f * num11)));
				if (!flag)
				{
					fatFreq[n] = array4[num10];
				}
			}
		}
		for (int num13 = 0; num13 < 2; num13++)
		{
			double num14 = 0.0;
			double num15 = 0.0;
			for (int num16 = 0; num16 < JA; num16++)
			{
				float num17 = Math.Min(1f, array[num16]);
				if (!(num17 < 0.03f))
				{
					num14 += (double)num17 * Math.Log(array4[num13 * JA + num16]);
					num15 += (double)num17;
				}
			}
			float num18 = ((num15 > 0.0) ? ((float)Math.Exp(num14 / num15)) : ((num13 == 0) ? baseMuscle : baseFat));
			layerRef[num13] = num18;
			float num19 = ContrastMin + (ContrastMax - ContrastMin) * 0.5f;
			float[] array5 = new float[JA];
			double num20 = 0.0;
			int num21 = 0;
			for (int num22 = 0; num22 < JA; num22++)
			{
				int num23 = num13 * JA + num22;
				array5[num22] = num18 * (float)Math.Pow(array4[num23] / num18, num19);
				if (Math.Min(1f, array[num22]) >= 0.03f)
				{
					num20 += Math.Pow(array5[num22], ContrastPivotQ);
					num21++;
				}
			}
			float num24 = ((num21 > 0) ? ((float)Math.Pow(num20 / (double)num21, 1f / ContrastPivotQ)) : num18);
			for (int num25 = 0; num25 < JA; num25++)
			{
				int num26 = num13 * JA + num25;
				float num27 = ButtOwner[num2 + num25];
				float num28 = (ContrastMin + (ContrastMax - ContrastMin) * Clamp((butt.Mobility * num27 + thigh.Mobility * (1f - num27)) / 100f, 0f, 1f)) / num19;
				array4[num26] = ((num28 == 1f) ? array5[num25] : (num24 * (float)Math.Pow(array5[num25] / num24, num28)));
			}
		}
		if (fBase == null)
		{
			fBase = new float[2 * JA];
			fatResponse = new float[JA];
		}
		Array.Copy(array4, fBase, 2 * JA);
		for (int num29 = 0; num29 < JA; num29++)
		{
			array4[num29] *= (float)Math.Pow(array2[num29], (0f - MapFreq) * MapMuscleShare);
			array4[JA + num29] *= (float)Math.Pow(array2[num29], 0f - MapFreq);
			float num30 = 1.8f / fatFreq[num29];
			fatResponse[num29] = num30 * num30 * MapSizeAt(array2[num29], ButtOwner[num2 + num29]);
		}
		double[] array6 = new double[9];
		double[] array7 = new double[9];
		double[] array8 = new double[3];
		float[] array9 = new float[3];
		float[] array10 = new float[3];
		float[] array11 = new float[3];
		float[] array12 = new float[3];
		float[] array13 = new float[L];
		float[] array14 = new float[L];
		float[] array15 = new float[L];
		if (eigKey == null)
		{
			eigKey = new float[N * 7];
			eigAxis = new float[N * 9];
			eigD = new double[N * 3];
			for (int num31 = 0; num31 < eigKey.Length; num31++)
			{
				eigKey[num31] = float.NaN;
			}
		}
		float num32 = (float)Math.Pow(Math.PI * 2.0 * (double)baseMember, 2.0);
		for (int num33 = 0; num33 < JA; num33++)
		{
			float num34 = ButtOwner[num2 + num33];
			float num35 = butt.Follow * num34 + thigh.Follow * (1f - num34);
			float num36 = butt.Softness * num34 + thigh.Softness * (1f - num34);
			float num37 = butt.Speed * num34 + thigh.Speed * (1f - num34);
			float v = butt.Depth * num34 + thigh.Depth * (1f - num34);
			float num38 = butt.Lateral * num34 + thigh.Lateral * (1f - num34);
			float num39 = butt.Vertical * num34 + thigh.Vertical * (1f - num34);
			float num40 = butt.Forward * num34 + thigh.Forward * (1f - num34);
			float num41 = butt.Bounce * num34 + thigh.Bounce * (1f - num34);
			float v2 = butt.Brace * num34 + thigh.Brace * (1f - num34);
			float v3 = butt.Smooth * num34 + thigh.Smooth * (1f - num34);
			float num42 = butt.Gravity * num34 + thigh.Gravity * (1f - num34);
			float v4 = butt.Visco * num34 + thigh.Visco * (1f - num34);
			float num43 = butt.Impact * num34 + thigh.Impact * (1f - num34);
			float num44 = Clamp(butt.Aniso * num34 + thigh.Aniso * (1f - num34), 0f, 100f) / 50f;
			float num45 = (float)Math.Pow(AnisoMuscleAlong, num44);
			float num46 = (float)Math.Pow(AnisoMuscleAcross, num44);
			float num47 = (float)Math.Pow(AnisoFatAlong, num44 * Smooth(AnisoFatRoot0, AnisoFatRoot1, SCoord[num2 + num33]));
			float num48 = array2[num33];
			float num49 = (float)Math.Pow(2.0, (num35 / 100f - 0.5f) * 2f * FollowRange);
			float num50 = (50f - num36) / 50f;
			float num51 = num50;
			float num52 = (float)Math.Pow(2.0, (0f - num51) * ((num51 > 0f) ? CouplePeriodComp : CouplePeriodCompSoft));
			float num53 = (float)Math.Pow(2.0, num37 * SpeedRange) * num52;
			float num54 = array4[num33];
			float num55 = array4[JA + num33];
			float num56 = (float)(Math.PI * 2.0 * (double)num54 * (double)num49 * (double)num52);
			float num57 = (float)(Math.PI * 2.0 * (double)num55 * (double)num53);
			ChainStiffness(num33, num56, num57, Clamp(v, 0f, 100f) / 100f, array13, array14, array15);
			float num58 = (float)Math.Pow(2.0, (50f - num38) / 50f * DirectionRange);
			float num59 = (float)Math.Pow(2.0, (50f - num39) / 50f * DirectionRange);
			float num60 = (float)Math.Pow(2.0, (50f - num40) / 50f * DirectionRange);
			float num61 = (float)Math.Pow(2.0, (0.45f - num41) * 2.2f);
			float num62 = Math.Min(BraceKMax, BraceMax * (float)Math.Pow(Clamp(v2, 0f, 100f) / 100f, BraceExp));
			float num63 = (float)Math.Pow(num48, MapRoom);
			float num64 = (float)Math.Pow(num48, 0f - MapCouple);
			float num65 = (float)Math.Pow(2.0, num51 * CoupleRange * CoupleMuscle);
			float num66 = (float)Math.Pow(2.0, num51 * CoupleRange * CoupleFat);
			float num67 = (float)Math.Pow(2.0, 2f * num37 * SpeedRange * CoupleFollowsSpeed);
			float num68 = ((DampFollowsMean > 0f) ? ((float)Math.Pow(layerRef[0] / fBase[num33], DampFollowsMean)) : 1f);
			float num69 = ((DampFollowsMean > 0f) ? ((float)Math.Pow(layerRef[1] / fBase[JA + num33], DampFollowsMean)) : 1f);
			float num70 = float.NaN;
			float num71 = 0f;
			float num72 = 0f;
			float num73 = 0f;
			float num74 = 0f;
			float num75 = 0f;
			float num76 = (enabled ? num34 : 0f);
			float num77 = MapSizeAt(num48, num34);
			double num78 = Math.PI * 2.0 * (double)fBase[num33];
			double num79 = Math.PI * 2.0 * (double)fBase[JA + num33];
			double num80 = 0.0;
			for (int num81 = 0; num81 < Math.Min(L, 2); num81++)
			{
				num80 += (double)(array13[num81] / array14[num81]);
			}
			float num82 = (float)((double)num77 * (1.0 / (num79 * num79) + 1.5 / (num78 * num78)) / num80);
			float num83 = num77;
			for (int num84 = 0; num84 < L; num84++)
			{
				int num85 = num84 * JA + num33;
				bool flag2 = num84 < ML;
				float num86 = (flag2 ? array3[num33] : array[num33]);
				float num87 = (flag2 ? num56 : num57);
				float num88 = SmoothRatio(Clamp(v3, 0f, 100f));
				lpW[num85] = ((num88 > 0f) ? 1 : 0);
				lpRate[num85] = num87 * num88;
				lpComp[num85] = SmoothComp(num88);
				bool flag3 = (Virtual[num85] && VirtualFollow <= 0f) || Math.Max(num86, array3[num33]) < 0.03f || SCoord[num85] <= SectionS[0] + 0.0001f || SCoord[num85] >= SectionS[J - 1] - 0.0001f;
				Pinned[num85] = flag3;
				float num89 = NodeMass[num85];
				float num90 = array14[num84];
				invMass[num85] = (flag3 ? 0f : (1f / num89));
				float num91 = (float)Math.Pow(2.0, num50 * SoftNormalRange * ((num84 == 2) ? LinkSoftness : 1f));
				float num92 = num90 * TangentRatio;
				float num93 = num90 * num91;
				float num94 = num58 * (Virtual[num85] ? VirtualLateral : 1f);
				float num95 = num59;
				float num96 = num60;
				dirM[num85 * 3] = num94 / (Virtual[num85] ? VirtualLateral : 1f);
				dirM[num85 * 3 + 1] = num95;
				dirM[num85 * 3 + 2] = num96;
				SbV3 sbV = Radial[num85];
				array9[0] = sbV.x;
				array9[1] = sbV.y;
				array9[2] = sbV.z;
				array10[0] = (float)Math.Sqrt(num94);
				array10[1] = (float)Math.Sqrt(num95);
				array10[2] = (float)Math.Sqrt(num96);
				float num97 = IliotibialHoldAt(num85);
				SbV3 sbV2 = AxisY - sbV * SbV3.Dot(AxisY, sbV);
				float num98 = (float)Math.Sqrt(sbV2.Sqr);
				array11[0] = sbV2.x / num98;
				array11[1] = sbV2.y / num98;
				array11[2] = sbV2.z / num98;
				float num99 = (flag2 ? num45 : ((num84 == ML) ? num47 : 1f));
				float num100 = (flag2 ? num46 : 1f);
				bool flag4 = num99 != 1f || num100 != 1f;
				if (flag4)
				{
					array12[0] = array9[1] * array11[2] - array9[2] * array11[1];
					array12[1] = array9[2] * array11[0] - array9[0] * array11[2];
					array12[2] = array9[0] * array11[1] - array9[1] * array11[0];
				}
				for (int num101 = 0; num101 < 3; num101++)
				{
					for (int num102 = 0; num102 < 3; num102++)
					{
						array6[num101 * 3 + num102] = ((flag4 ? (num92 * (num99 * array11[num101] * array11[num102] + num100 * array12[num101] * array12[num102]) + num93 * array9[num101] * array9[num102]) : (((num101 == num102) ? num92 : 0f) + (num93 - num92) * array9[num101] * array9[num102])) + num92 * num97 * array11[num101] * array11[num102]) * array10[num101] * array10[num102];
					}
				}
				kN[num85] = 0f;
				for (int num103 = 0; num103 < 3; num103++)
				{
					for (int num104 = 0; num104 < 3; num104++)
					{
						kN[num85] += (float)array6[num103 * 3 + num104] * array9[num103] * array9[num104];
					}
				}
				int num105 = num85 * 7;
				if (eigKey[num105] != num91 || eigKey[num105 + 1] != array10[0] || eigKey[num105 + 2] != array10[1] || eigKey[num105 + 3] != array10[2] || eigKey[num105 + 4] != num97 || eigKey[num105 + 5] != num99 || eigKey[num105 + 6] != num100)
				{
					for (int num106 = 0; num106 < 3; num106++)
					{
						for (int num107 = 0; num107 < 3; num107++)
						{
							array6[num106 * 3 + num107] = ((flag4 ? (TangentRatio * (num99 * array11[num106] * array11[num107] + num100 * array12[num106] * array12[num107]) + num91 * array9[num106] * array9[num107]) : (((num106 == num107) ? TangentRatio : 0f) + (num91 - TangentRatio) * array9[num106] * array9[num107])) + TangentRatio * num97 * array11[num106] * array11[num107]) * array10[num106] * array10[num107];
						}
					}
					SymmetricEigen(array6, array7, array8);
					for (int num108 = 0; num108 < 3; num108++)
					{
						for (int num109 = 0; num109 < 3; num109++)
						{
							eigAxis[num85 * 9 + num108 * 3 + num109] = (float)array7[num109 * 3 + num108];
						}
						eigD[num85 * 3 + num108] = array8[num108];
					}
					eigKey[num105] = num91;
					eigKey[num105 + 1] = array10[0];
					eigKey[num105 + 2] = array10[1];
					eigKey[num105 + 3] = array10[2];
					eigKey[num105 + 4] = num97;
					eigKey[num105 + 5] = num99;
					eigKey[num105 + 6] = num100;
				}
				for (int num110 = 0; num110 < 3; num110++)
				{
					for (int num111 = 0; num111 < 3; num111++)
					{
						axis[num85 * 9 + num110 * 3 + num111] = eigAxis[num85 * 9 + num110 * 3 + num111];
					}
					axisCompliance[num85 * 3 + num110] = 1f / (float)Math.Max((double)num90 * eigD[num85 * 3 + num110], 1E-09);
				}
				float num112 = (flag2 ? zetaMuscle : zetaFat) * num61;
				float num113 = (flag2 ? num68 : num69);
				dashC[num85] = 2f * num112 / num87 * num90 * num113;
				if (num84 == 2)
				{
					float num114 = Clamp(v, 0f, 100f) / 100f;
					dashC[num85] = 2f * (float)(Math.Pow(LinkZetaFirm, 1f - num114) * Math.Pow(LinkZetaLoose, num114)) * (float)Math.Sqrt(num90 * num89);
				}
				damp[num85] = dashC[num85] / num89;
				float num115 = Thickness[num85] * (flag2 ? 0.16f : 0.24f) * (0.45f + 0.55f * Math.Min(1f, num86)) * num63;
				if (num86 != num70)
				{
					num70 = num86;
					num71 = AmountFirmExp + (1f - AmountFirmExp) * Smooth(AmountFirmMob, AmountFreeMob, num86);
					float val2 = thigh.Amount + (num - thigh.Amount) * num76;
					float num116 = (float)Math.Pow(Math.Max(AmountScaleMin, val2), num71);
					num72 = (float)Math.Pow(num116, LimitFollowsAmount);
					num73 = (float)Math.Pow(Math.Max(0f, thigh.Amount), num71);
					num75 = (float)Math.Pow(Math.Max(0f, num), num71);
					num74 = (float)Math.Pow(num116, CapFollowsAmount);
				}
				float taut = Taut;
				float num117 = array15[num84];
				axial[num85] = AxialProfile(num85);
				float across = AcrossProfile(num85, axial[num85]);
				alongShare[num85] = ((across > 1E-06f) ? Math.Min(1f, axial[num85] / across) : 1f);
				float roomScale = RoomScale(num85);
				uLim[num85] = num115 * num72 / (TautBase + TautSlope * taut) * num117 * roomScale;
				largeRef[num85] = num115 * num72 * LargeRefScale * num117 * roomScale;
				largeInvRef2[num85] = 1f / (largeRef[num85] * largeRef[num85] + 1E-12f);
				float swingRef = LargeSwingRoom * uLim[num85];
				largeSwingInv2[num85] = 1f / (swingRef * swingRef + 1E-12f);
				largeGain[num85] = taut * LargeDampGain * 2f * num87;
				largeC[num85] = largeGain[num85] * num90 / (num87 * num87);
				wallC[num85] = WallZeta * 2f * (float)Math.Sqrt(Math.Max(0f, num90 * num89));
				wallGain[num85] = ((num89 > 0f) ? (wallC[num85] / num89) : 0f);
				braceK[num85] = num62;
				preload[num85] = Math.Min(PreloadMax, PreloadPerGravity * num42 * (float)Math.Pow(Math.Min(1f, num86), PreloadHangExp));
				relaxShare[num85] = RelaxMax * Clamp(v4, 0f, 100f) / 100f;
				cap[num85] = Math.Min(CapOfLength * Length, Thickness[num85] * (flag2 ? CapMuscle : CapFat) * Smooth(0.03f, CapMobility, num86) * num74 * (float)Math.Pow(num117, CapShareExp) * roomScale);
				float num118 = num73;
				float num119 = num75;
				float num120 = num83;
				if (num120 > 1E-06f)
				{
					float num121 = num120 / ResponseMax;
					float num122 = num120 / (float)Math.Pow(1f + num121 * num121 * num121 * num121, 0.25);
					num118 *= num122 / num120;
					num119 *= num122 / num120;
				}
				float num123 = ButtOwner[num85];
				float num124 = (enabled2 ? (1f - num123) : 0f);
				float num125 = (enabled ? num123 : 0f);
				driveArr[num85] = num124 + num125;
				float fade = axial[num85];
				gainArr[num85] = (num118 * num82 * num124 + num119 * num82 * num125) * across;
				// The thigh's own share of the node (none on the butt, the calf
				// and the arms) takes the thigh's push by direction.
				float thighShare = (!ArmMode && Segment == 0) ? Clamp(1f - num123, 0f, 1f) : 0f;
				pushDir[num85 * 3] = 1f + (ThighPushLateral - 1f) * thighShare;
				pushDir[num85 * 3 + 1] = 1f;
				pushDir[num85 * 3 + 2] = 1f + (ThighPushForward - 1f) * thighShare;
				limbFlesh[num85] = (Segment == SbGame.BellySegment) ? 0f : ((!ArmMode && Segment == 0) ? thighShare : 1f);
				impactArr[num85] = num43 * fade;
				gravityArr[num85] = num42 * num82 * (num124 + num125) * fade;
				float num126 = (flag2 ? num65 : num66) * (flag2 ? 1f : num67);
				float num127 = num126 * num64;
				if (num64 < 1f && num127 < CoupleFloor)
				{
					num127 = Math.Min(num126, CoupleFloor);
				}
				kMember[num85] = num89 * num32 * num127;
			}
			if (L == 3)
			{
				int num128 = 2 * JA + num33;
				int num129 = JA + num33;
				float num130 = NodeMass[num128] / NodeMass[num129];
				gainArr[num129] += gainArr[num128] * num130;
				gainArr[num128] = 0f;
				gravityArr[num129] += gravityArr[num128] * num130;
				gravityArr[num128] = 0f;
			}
		}
		bool flag5 = dirMPrev != null && SameValues(dirM, dirMPrev);
		if (!flag5)
		{
			dirMPrev = (float[])dirM.Clone();
			dirCoupleOn = false;
		}
		frictionOn = FrictionRate > 0f;
		for (int num131 = 0; num131 < edgeA.Length; num131++)
		{
			int num132 = edgeA[num131];
			int num133 = edgeB[num131];
			edgeFriction[num131] = FrictionRate;
			edgeRelaxShare[num131] = 0.5f * (relaxShare[num132] + relaxShare[num133]);
			for (int num134 = 0; num134 < 3; num134++)
			{
				if (flag5)
				{
					break;
				}
				if ((edgeDir[num131 * 3 + num134] = (float)Math.Sqrt(dirM[num132 * 3 + num134] * dirM[num133 * 3 + num134])) != 1f)
				{
					dirCoupleOn = true;
				}
			}
		}
		toneWeightMuscle = mixTone(butt, thigh);
		toneWeightFat = 0.5f * toneWeightMuscle;
		float num135 = (thigh.Enabled ? thigh.Amount : 0f);
		strainScale = (float)Math.Pow(Math.Max(1f, num135 / StrainFreeAmount), 2f * StrainFollowsAmount);
		if (edgeStrainScale == null)
		{
			edgeStrainScale = new float[edgeA.Length];
			edgeButt = new float[edgeA.Length];
		}
		for (int num136 = 0; num136 < edgeA.Length; num136++)
		{
			edgeButt[num136] = (enabled ? (0.5f * (ButtOwner[edgeA[num136]] + ButtOwner[edgeB[num136]])) : 0f);
			edgeStrainScale[num136] = strainScale * (1f + (ButtKnee * ButtKnee - 1f) * edgeButt[num136]);
		}
		for (int num137 = 0; num137 < N; num137++)
		{
			float num138 = gainArr[num137];
			float num139 = lpW[num137] * (num138 - Math.Min(num138, 1f));
			gainArr[num137] = num138 - num139;
			gainLP[num137] = num139 * lpComp[num137];
		}
		skinLimitScale = SkinFollow(num135);
		skinLimitScaleButt = SkinFollow(enabled ? num : 0f);
		skinInScale = (float)Math.Pow(Math.Max(1f, skinLimitScale), SkinInFollow);
		skinInScaleButt = (float)Math.Pow(Math.Max(1f, skinLimitScaleButt), SkinInFollow);
		if (hexSoft == null || hexSoft.Length != hexRest.Length)
		{
			hexSoft = new float[hexRest.Length];
		}
		for (int hs = 0; hs < hexSoft.Length; hs++)
		{
			hexSoft[hs] = VolumeSoftAt(hs);
		}
		materialVersion++;
		PrepareCompliance();
	}

	/// <summary>The calf and the arms: the flesh stands at both joints and
	/// moves fully from this share of the segment's length in.</summary>
	internal static float JointFade = 0.3f;


	/// <summary>The thigh's room (uLim), its large-motion reference and its
	/// ceiling (cap), x this, by the node's thigh share. Measured on a
	/// 0.67 m/s drop with a dead stop: with the room x1 at the standard
	/// (amount already at its clamp of 5) the thigh's skin peaks at 2.9 mm,
	/// the lattice at 4.2 - the thigh hardly shows at 100 % and the strength
	/// slider can add nothing. The push itself is several times what the room takes,
	/// so only the room grows the motion.</summary>
	internal static float ThighRoom = 2f;

	/// <summary>The butt's room x this, by the node's butt share.</summary>
	internal static float ButtRoom = 1.3f;

	/// <summary>The calves' and the arms' room x this.</summary>
	internal static float LimbRoom = 1.3f;

	private float RoomScale(int i)
	{
		if (ArmMode || Segment != 0)
		{
			return LimbRoom;
		}
		float b = Clamp(ButtOwner[i], 0f, 1f);
		return 1f + (ThighRoom - 1f) * (1f - b) + (ButtRoom - 1f) * b;
	}

	/// <summary>Where along the limb a node or a hex sits, 0 at the first
	/// ring, 1 at the last.</summary>
	private float Along(float sCoord)
	{
		float s0 = SectionS[0];
		float s1 = SectionS[J - 1];
		return (sCoord - s0) / Math.Max(0.0001f, s1 - s0);
	}

	/// <summary>
	/// The push of the body's motion along the limb, 0..1: on the thigh full
	/// down to DriveFadeStart and smoothstep to nothing at the knee; on the
	/// calf and the arms nothing at either joint and full from JointFade
	/// in. A push flat along the limb, while the room falls towards the
	/// joint, would push the flesh above the knee as hard as the middle into
	/// a fraction of the room.
	/// </summary>
	private float AxialProfile(int i)
	{
		float t = Along(SCoord[i]);
		if (!ArmMode && Segment == 0)
		{
			return 1f - Smooth(DriveFadeStart, 1f, t);
		}
		return Smooth(0f, JointFade, t) * (1f - Smooth(1f - JointFade, 1f, t));
	}

	/// <summary>The push of the body's motion across the limb, 0..1: on the
	/// thigh it fades towards the knee as the flesh's room does
	/// (ThighFade); on the calf, the arms and the belly it is the push along
	/// the limb (AxialProfile, passed in).</summary>
	private float AcrossProfile(int i, float along)
	{
		if (!ArmMode && Segment == 0)
		{
			return ThighFade(SCoord[i]);
		}
		return along;
	}

	/// <summary>The thigh's mobility along it, 1 down to ThighFadeStart,
	/// smoothstep to 0 at ThighFadeEnd (s 0 = hip, 1 = knee).</summary>
	private static float ThighFade(float s)
	{
		return 1f - Smooth(ThighFadeStart, Math.Max(ThighFadeStart + 0.05f, ThighFadeEnd), s);
	}

	/// <summary>Volume compliance factor of a hex: 1 in the limb's middle,
	/// JointVolumeSoft at the joint ring (the thigh at the knee; the calf
	/// and the arms at both ends).</summary>
	private float VolumeSoftAt(int h)
	{
		int section = (h / A) % (J - 1);
		float t = Along(0.5f * (SectionS[section] + SectionS[section + 1]));
		float g = Smooth(VolumeSoftFrom, 1f, t);
		if (ArmMode || Segment != 0)
		{
			g = Math.Max(g, Smooth(VolumeSoftFrom, 1f, 1f - t));
		}
		return 1f + (JointVolumeSoft - 1f) * g;
	}

	private void ChainStiffness(int k, float wMus, float wFat, float depth, float[] carried, float[] kBand, float[] share)
	{
		float num = 0f;
		for (int num2 = L - 1; num2 >= 0; num2--)
		{
			num = (carried[num2] = num + NodeMass[num2 * JA + k]);
		}
		kBand[0] = carried[0] / (1.5f / (wMus * wMus));
		share[0] = 1f;
		kBand[1] = carried[1] * wFat * wFat;
		share[1] = 1f;
		if (L >= 3)
		{
			float num3 = wFat * (float)(Math.Pow(LinkFirm, 1f - depth) * Math.Pow(LinkLoose, depth));
			kBand[2] = NodeMass[2 * JA + k] * num3 * num3;
			share[2] = SurfaceLimit;
		}
	}

	private static void SymmetricEigen(double[] a, double[] v, double[] d)
	{
		for (int i = 0; i < 9; i++)
		{
			v[i] = ((i % 4 == 0) ? 1 : 0);
		}
		for (int j = 0; j < 32; j++)
		{
			double num = a[1] * a[1] + a[2] * a[2] + a[5] * a[5];
			double num2 = a[0] * a[0] + a[4] * a[4] + a[8] * a[8];
			if (num <= 1E-24 * num2)
			{
				break;
			}
			for (int k = 0; k < 2; k++)
			{
				for (int l = k + 1; l < 3; l++)
				{
					double num3 = a[k * 3 + l];
					if (num3 != 0.0)
					{
						double num4 = (a[l * 4] - a[k * 4]) / (2.0 * num3);
						double num5 = ((num4 == 0.0) ? 1.0 : ((double)Math.Sign(num4) / (Math.Abs(num4) + Math.Sqrt(num4 * num4 + 1.0))));
						double num6 = 1.0 / Math.Sqrt(num5 * num5 + 1.0);
						double num7 = num5 * num6;
						for (int m = 0; m < 3; m++)
						{
							double num8 = a[m * 3 + k];
							double num9 = a[m * 3 + l];
							a[m * 3 + k] = num6 * num8 - num7 * num9;
							a[m * 3 + l] = num7 * num8 + num6 * num9;
						}
						for (int n = 0; n < 3; n++)
						{
							double num10 = a[k * 3 + n];
							double num11 = a[l * 3 + n];
							a[k * 3 + n] = num6 * num10 - num7 * num11;
							a[l * 3 + n] = num7 * num10 + num6 * num11;
						}
						for (int num12 = 0; num12 < 3; num12++)
						{
							double num13 = v[num12 * 3 + k];
							double num14 = v[num12 * 3 + l];
							v[num12 * 3 + k] = num6 * num13 - num7 * num14;
							v[num12 * 3 + l] = num7 * num13 + num6 * num14;
						}
					}
				}
			}
		}
		for (int num15 = 0; num15 < 3; num15++)
		{
			d[num15] = a[num15 * 4];
		}
	}

	private float mixTone(SbLowerParams butt, SbLowerParams thigh)
	{
		float num = (butt.Enabled ? butt.Tone : 0f) + (thigh.Enabled ? thigh.Tone : 0f);
		int num2 = (butt.Enabled ? 1 : 0) + (thigh.Enabled ? 1 : 0);
		if (num2 <= 0)
		{
			return 1f;
		}
		return num / (float)num2;
	}

	private float HexVolume(int h, SbV3[] grad)
	{
		int num = h * 8;
		SbV3[] array = hexP;
		for (int i = 0; i < 8; i++)
		{
			int num2 = hex[num + i];
			array[i] = ((num2 < 0) ? CoreRest[-1 - num2] : (Rest[num2] + ((U != null) ? U[num2] : default(SbV3))));
		}
		if (grad != null)
		{
			for (int j = 0; j < 8; j++)
			{
				grad[j] = default(SbV3);
			}
		}
		return 0f + Tet(array, 0, 1, 2, 6, grad) + Tet(array, 0, 2, 3, 6, grad) + Tet(array, 0, 3, 7, 6, grad) + Tet(array, 0, 7, 4, 6, grad) + Tet(array, 0, 4, 5, 6, grad) + Tet(array, 0, 5, 1, 6, grad);
	}

	private static float Tet(SbV3[] p, int a, int b, int c, int d, SbV3[] g)
	{
		SbV3 sbV = p[b] - p[a];
		SbV3 sbV2 = p[c] - p[a];
		SbV3 sbV3 = p[d] - p[a];
		float result = SbV3.Dot(sbV, SbV3.Cross(sbV2, sbV3)) / 6f;
		if (g != null)
		{
			SbV3 sbV4 = SbV3.Cross(sbV2, sbV3) / 6f;
			SbV3 sbV5 = SbV3.Cross(sbV3, sbV) / 6f;
			SbV3 sbV6 = SbV3.Cross(sbV, sbV2) / 6f;
			g[b] += sbV4;
			g[c] += sbV5;
			g[d] += sbV6;
			g[a] = g[a] - sbV4 - sbV5 - sbV6;
		}
		return result;
	}

	/// <summary>Per node: world displacement per unit of U (the blended skin
	/// matrix's linear part) - the inverse of <c>linear</c>.</summary>
	private float[] fwd;

	/// <summary>Outer-layer nodes pushed by a contact last frame.</summary>
	internal int ContactNodes;

	/// <summary>The deepest skin vertex in a body last contact frame (world,
	/// faded as the push) - the Debug log's contact line.</summary>
	internal float LastDeepest;

	private SbV3[] cPush;

	private SbV3[] cNrm;

	private SbV3[] cVel;

	private float[] cW;

	/// <summary>Per contacted node: its skin's full depth in the body along
	/// the push, weighted as cW (world, lattice units) - the whole dent
	/// asked for, not this frame's step - the bend's demand.</summary>
	private SbV3[] cDeep;

	/// <summary>Per contacted node: how much of its touch is a hand's - its
	/// skin's contact fade (Contact > Passes through at) where a hand presses
	/// it, weighted as cW - and that hand's speed, weighted the same (GripTake:
	/// a hand drags the skin along, as on the breasts; a thigh, a body or a
	/// chair under it does not).</summary>
	private float[] cHand;

	private SbV3[] cHandVel;

	/// <summary>The frame time this contact frame runs with (ContactBegin).</summary>
	private float cDt;

	/// <summary>
	/// The bend (Contact > Moves as a whole): the flesh as a whole gives way around a
	/// touch, as a breast bends away from an arm. Each driven node's mark
	/// (BendMark) is the contacted nodes' full dent - the mean over those
	/// within Bend reach, scaled by how near the nearest of them is and by
	/// how much of the reach the touch covers (a palm bends the whole reach,
	/// a fingertip a part of it) - less Bulge times the same over twice the
	/// reach beyond the touch, so the flesh pressed in comes up around it.
	/// Pressed in, the bend follows the mark at Follows a hand's rate; otherwise it
	/// goes back through a spring (Spring back, Bounce: BendStep). It is laid
	/// on the skin past the lattice's
	/// room and the skin's ceiling, as the imprint is. The lattice's own push
	/// and its springs never see it; the contact is measured on the bent
	/// skin (DentOf), so the bend keeps in front of the body as a breast's
	/// surface does. Bind space per node, like U.
	/// </summary>
	private SbV3[] bendU;

	private SbV3[] bendV;

	/// <summary>The way each node was last pressed (unit, bind space): past
	/// its rest on the other side, its swing out is capped (BendOverM).</summary>
	private SbV3[] bendDir;

	/// <summary>How far the flesh may swing out past its rest, the other way
	/// from the press, once a body lets it go (world, m): the bend
	/// (BendStep) and the skin's imprint (ImprintOverM,
	/// SbLowerTissueVolume.ImprintToBind). A spring let go from a deep press
	/// swings out a fifth to a half of it; flesh held by its skin does not
	/// bulge out that far, and a thigh let go from 8 cm would throw its skin
	/// 3 cm out.</summary>
	internal const float BendOverM = 0.012f;

	internal const float ImprintOverM = 0.006f;

	private SbV3[] bendMark;

	/// <summary>The last mark a touch left on each driven node, and how
	/// long (s) it still holds (BendStep).</summary>
	private SbV3[] bendHeld;

	private float[] bendHoldT;

	/// <summary>How long a touch's bend mark holds once the touch is gone
	/// (s): longer than the frames the skin, carried out of the body by its
	/// own bend, feels nothing.</summary>
	internal static float BendHoldS = 0.1f;

	/// <summary>How much faster the flesh's way back runs d out of its rest
	/// (world length, SbUnits): √(1 + (d / BackStiffenM)²) times its
	/// spring's own pace - flesh stiffens as it is pressed, so a deep dent
	/// snaps most of the way back and its last centimetre settles at
	/// Contact > Spring back's own pace with Bounce's wobble, not the whole
	/// dent at one pace. The bend (BendStep) and the skin's imprint
	/// (SbLowerTissueVolume.ImprintToBind).</summary>
	internal static float BackPace(float d)
	{
		float x = d / (BackStiffenM * SbUnits.U);
		return (float)Math.Sqrt(1f + x * x);
	}

	/// <summary>The furthest out a spring of base rate w (rad/s) can swing
	/// from d at speed sp, its stiffening (BackPace) and damping included:
	/// the energy it has, ½ sp², lifts it at most sp / w past d.</summary>
	internal static float BackReach(float d, float sp, float w)
	{
		return d + ((w > 1E-06f) ? (sp / w) : 0f);
	}

	/// <summary>The substeps of a frame t of the way-back spring (w, its
	/// furthest reach in world units): w x BackPace x the step at most 0.4,
	/// stable and the same at any frame rate; at most MaxBackSteps.</summary>
	internal static int BackSteps(float w, float reach, float t)
	{
		float n = w * BackPace(reach) * t / 0.4f;
		if (!(n < (float)MaxBackSteps))
		{
			return MaxBackSteps;
		}
		return Math.Max(1, (int)Math.Ceiling(n));
	}

	internal const int MaxBackSteps = 256;

	internal static float BackStiffenM = 0.02f;

	private bool[] bendDriven;

	private int[] bendList;

	private int bendCount;

	private bool bendAny;

	/// <summary>The nodes a contact asked to move this frame (ContactEnd), the
	/// blur's sources: the mark loops them, not every driven node.</summary>
	private int[] bendTouch;

	private int bendTouchCount;

	/// <summary>Per contacted node, this frame: its dent (DentOf), the blur's
	/// source.</summary>
	private SbV3[] bendDent;

	/// <summary>Per driven node: the blur's weight over every driven node
	/// within Bend reach (bendDisc) and within twice it (bendDisc2) - the
	/// weight a touch covering the whole reach would have, the coverage's
	/// yardstick. Built once for a reach, in the lattice's pose then.</summary>
	private float[] bendDisc;

	private float[] bendDisc2;

	private float bendDiscReach = -1f;

	/// <summary>Per skin vertex: the bend laid on the skin this frame
	/// (ComputeSkin), lattice units; stale while SkinBendOn is false. The
	/// volume reads what of the skin is the bend's from it (BoneGuard).</summary>
	internal SbV3[] SkinBend;

	internal bool SkinBendOn;

	/// <summary>Per node: how much a touch drives it - 1 while a contact
	/// asks it to move, half one edge on (the flesh it carries in with it),
	/// fading over TouchHoldTau once let go.</summary>
	private float[] touchNode;

	/// <summary>Per skin vertex: its nodes' touch (ComputeSkin); stale while
	/// SkinTouchOn is false. The butt's Pressed in keeps to the rest.</summary>
	internal float[] SkinTouch;

	internal bool SkinTouchOn;

	internal const float TouchHoldTau = 0.25f;

	/// <summary>Per skin vertex: the share of a contact it takes (the
	/// volume's SoftGate: butt and thighs by their own switches), or null
	/// for all of it.</summary>
	internal float[] ContactGate;

	/// <summary>How fast a pressed bend follows its mark, a second, at
	/// Contact > Follows a hand x1, and the most of the way it goes in one frame.
	/// Below 1: two bends pressed against each other (two characters' butts
	/// or thighs, each drawn dented to the other) meet at their surfaces
	/// instead of taking the whole overlap in turn, frame by frame.</summary>
	internal static float BendFollowRate = 40f;

	internal const float BendFollowMax = 0.8f;

	/// <summary>The fastest a pressed bend follows its mark, a second: the
	/// rate that goes BendFollowMax of the way in one frame at 60 frames a
	/// second (60 x ln 5). A faster setting met that share of a frame at
	/// 60 and would pass it above 60, where a frame is shorter: the bend
	/// would follow a hand faster at a high frame rate than at 60.</summary>
	internal const float BendRateMax = 96.57f;

	/// <summary>Bone guard's shares (x Contact > Bone guard): what a touch
	/// may not press in of the flesh over the bone (1 - GuardIn x guard is
	/// what it may), and how far it may drag the flesh aside or the bend
	/// carry it (GuardSide / guard of that depth). BendCap and
	/// SbLowerTissueVolume.BoneGuard.</summary>
	internal static float GuardIn = 0.45f;

	internal static float GuardSide = 0.6f;

	/// <summary>Contact > Passes through at on the butt, thighs and belly:
	/// x the Contact page's own (SbMain.ContactDeepM) - the push's and the
	/// imprint's fade and the bend's dent cap (LowerDeepM).</summary>
	internal static float LowerDeepScale = 1f;

	internal static float LowerDeepM => SbMain.ContactDeepM * LowerDeepScale;

	/// <summary>The least share of its own depth a skin vertex under a steep
	/// face of a body goes in by along its normal: 1 / this x the depth at
	/// most (SbLowerTissueVolume.ImprintSurface).</summary>
	internal const float ImprintSteepMin = 0.5f;

	/// <summary>How much further than its own depth a skin vertex under a
	/// steep face goes in at most (world, m): the rim of a dent clears the
	/// face's slope, a deep press is not doubled - neighbours under the
	/// palm's flat and under a finger's side would land 4 cm apart.</summary>
	internal const float ImprintSteepMoreM = 0.006f;

	/// <summary>How much deeper than its neighbour across an edge a skin
	/// vertex's imprint may be, x the edge's length
	/// (SbLowerTissueVolume.ImprintEdges): the dent's walls no steeper than
	/// this, so a vertex the body missed under a deep press is carried down
	/// with the rest instead of standing up out of the dent as a shard.</summary>
	internal const float ImprintSlope = 1.5f;

	/// <summary>The skin's edges inside this zone, row to row (FoldGuard's;
	/// B -1 = the other end is outside the zone), and the rows welded on
	/// a seam.</summary>
	internal int[] FoldA => foldA;

	internal int[] FoldB => foldB;

	internal int[] WeldA => weldA;

	internal int[] WeldB => weldB;

	/// <summary>A bend or a grip still shows: the lattice must not sleep
	/// (asleep it would freeze on the skin).</summary>
	internal bool BendActive => bendAny || gripAny;

	/// <summary>Touch, per zone - each character's Butt, Thighs and Belly
	/// page (SbGroupSettings.ContactYield and ContactPar), set by the volume
	/// before each solve (SbLowerTissueVolume.TouchFromSettings). A node takes
	/// the butt's by its ButtOwner share, the rest the thighs' (Zone).
	/// TouchBend: Moves away, x the bend's amount (SbMain.MovesAway);
	/// TouchBulge: Bulge, x the bend's bulge; Grip, GripReleaseMs: the skin a
	/// moving hand drags along (GripTake, GripMark, GripStep).</summary>
	internal float TouchBendButt = 1f;

	internal float TouchBendThigh = 1f;

	internal float TouchBulgeButt = 1f;

	internal float TouchBulgeThigh = 1f;

	internal float GripButt = 1f;

	internal float GripThigh = 1f;

	internal float GripReleaseButtMs = 120f;

	internal float GripReleaseThighMs = 120f;

	/// <summary>The most skin a hand drags along (m), as the breast's
	/// (SbContactParams.GripMaxMm 40).</summary>
	internal const float GripMaxM = 0.04f;

	/// <summary>How far around a held node the skin goes along with it (m),
	/// as the breast's grip spreads (SbContactParams.GripSpreadMm 50).</summary>
	internal const float GripReachM = 0.05f;

	/// <summary>A body faster than this (m/s) over the skin is a jump, not a
	/// drag (SbContactSoft.GripMaxSpeed).</summary>
	internal const float GripMaxSpeedM = 1.2f;

	/// <summary>Grip, per node: the hold gathered (world), the frame's mark
	/// and the grip shown (bind, as bendU).</summary>
	private SbV3[] gripAcc;

	private SbV3[] gripMark;

	private SbV3[] gripU;

	private int[] gripTouch;

	/// <summary>Per driven node: a held node is within GripReachM of it this
	/// frame (GripMark), so it follows its mark rather than letting go.</summary>
	private bool[] gripIn;

	private bool gripMarked;

	private bool gripAny;

	/// <summary>Contact > Bulge x a part's Touch > Bulge as the share of the
	/// pressed-in flesh that comes up round a touch: one to one up to about
	/// 1, then on softly towards 2 (x / (1 + (x/2)^4)^(1/4)) - every value of
	/// both sliders adds (the standard 0.3 x 1 gives 0.3).</summary>
	private static float BulgeShare(float x)
	{
		if (!(x > 0f))
		{
			return 0f;
		}
		float h = x * 0.5f;
		float h2 = h * h;
		return x / (float)Math.Sqrt(Math.Sqrt(1.0 + h2 * h2));
	}

	/// <summary>
	/// Contact. Tested on the SKIN, not on the lattice nodes: the outer
	/// layer of nodes sits under the skin, so a node-based test would fire
	/// only once a body was already deep inside.
	/// Every skin vertex inside a capsule of a touching body (the character's
	/// own hands, forearms and feet, every part of the other characters) asks to
	/// be pushed out; each lattice node driving it moves by the weighted mean of
	/// what its skin asks, over a few frames, and takes the pressing body's
	/// speed along the push. The next Step carries the dent through the tissue;
	/// when the touch ends it springs back with this part's settings. Buried
	/// deeper than <paramref name="deepM"/> passes through, as in the game.
	/// Plain arrays only: this runs on the solver's worker threads.
	/// </summary>
	internal void ApplyContact(SbCapsuleSnapshot caps, int bits, float dt, float units, float deepM, Vector3[] skinPos, Vector3[] skinDisp)
	{
		ContactNone();
		int num = SkinVertex.Length;
		if (caps == null || caps.Count == 0 || !ContactBegin(dt, units, skinPos, skinDisp))
		{
			return;
		}
		float num2 = float.MaxValue;
		float num3 = float.MaxValue;
		float num4 = float.MaxValue;
		float num5 = float.MinValue;
		float num6 = float.MinValue;
		float num7 = float.MinValue;
		for (int i = 0; i < num; i++)
		{
			Vector3 vector = skinPos[i] + skinDisp[i];
			num2 = Math.Min(num2, vector.x);
			num3 = Math.Min(num3, vector.y);
			num4 = Math.Min(num4, vector.z);
			num5 = Math.Max(num5, vector.x);
			num6 = Math.Max(num6, vector.y);
			num7 = Math.Max(num7, vector.z);
		}
		float num8 = 0.02f * units;
		num2 -= num8;
		num3 -= num8;
		num4 -= num8;
		num5 += num8;
		num6 += num8;
		num7 += num8;
		float num11 = deepM * units;
		// Contact > Starts at is in every capsule's radius (SbChara.AddSources).
		float startM = SbMain.ContactStartM * units;
		for (int j = 0; j < caps.Count; j++)
		{
			if ((caps.Mask[j] & bits) == 0)
			{
				continue;
			}
			Vector3 vector2 = caps.Lo[j];
			Vector3 vector3 = caps.Hi[j];
			if (vector3.x < num2 || vector2.x > num5 || vector3.y < num3 || vector2.y > num6 || vector3.z < num4 || vector2.z > num7)
			{
				continue;
			}
			Vector3 vector4 = caps.P0[j];
			Vector3 vector5 = caps.P1[j];
			float num12 = caps.Radius[j];
			Vector3 vector6 = vector5 - vector4;
			float num13 = vector6.x * vector6.x + vector6.y * vector6.y + vector6.z * vector6.z;
			for (int k = 0; k < num; k++)
			{
				Vector3 vector7 = skinPos[k] + skinDisp[k];
				float num14 = 0f;
				if (num13 > 1E-12f)
				{
					num14 = ((vector7.x - vector4.x) * vector6.x + (vector7.y - vector4.y) * vector6.y + (vector7.z - vector4.z) * vector6.z) / num13;
					num14 = ((num14 < 0f) ? 0f : ((num14 > 1f) ? 1f : num14));
				}
				float num15 = vector7.x - (vector4.x + vector6.x * num14);
				float num16 = vector7.y - (vector4.y + vector6.y * num14);
				float num17 = vector7.z - (vector4.z + vector6.z * num14);
				float num18 = num15 * num15 + num16 * num16 + num17 * num17;
				if (!(num18 < num12 * num12) || !(num18 > 1E-12f))
				{
					continue;
				}
				float num19 = (float)Math.Sqrt(num18);
				float num20 = num12 - num19;
				float numFade = ContactFade(num20 - startM, num11);
				if (numFade <= 0f)
				{
					continue;
				}
				SbV3 sbV = new SbV3(num15 / num19, num16 / num19, num17 / num19);
				Vector3 vector8 = caps.V0[j] + (caps.V1[j] - caps.V0[j]) * num14;
				ContactAt(k, sbV, num20, new SbV3(vector8.x, vector8.y, vector8.z), numFade, caps.IsHand[j] ? 1f : 0f);
			}
		}
		ContactEnd();
	}

	/// <summary>How far inside a touching body's own surface the skin is
	/// still found by the nearest-surface search, metres, where no body held
	/// it the frame before (a held vertex is followed as deep as the push
	/// reaches: ApplyContactSurface). Deeper lies hidden inside that body.
	/// A hand is thinner than twice this, so every point of skin a palm
	/// covers is found (past the hand's middle through its back, then
	/// measured from the palm: SbSurfaceSet.ClosestFacing), and the search
	/// around each vertex stays short.</summary>
	internal static float SurfaceReachM = 0.03f;

	/// <summary>How much deeper than a body held a skin vertex the last frame
	/// it is looked for this one: reach (SurfaceReachM, units) every 60th of
	/// a second of dt, at most twice reach: six times it (10 fps) would reach
	/// as far as the far side of another character's thigh.</summary>
	internal static float HeldMore(float reach, float dt)
	{
		return reach * Math.Min(2f, Math.Max(1f, Math.Min(Math.Max(dt, 0f), SbClock.Longest) * 60f));
	}

	private float cRate;

	private float cStep;

	private float cVelCap;

	private bool cAny;

	/// <summary>The contact planes of this frame: for each pressed node, its
	/// index, the push's direction in the node's own frame and how far along
	/// it the node must stand (where the push left it). Step holds the nodes
	/// there through its passes. Left to the passes alone, every pushed node
	/// was pulled back toward its rest within the frame and pushed out again
	/// the next: a tremble of up to a centimetre at the frame rate under a
	/// resting hand, and no dent deeper than one push.</summary>
	private int[] cIdx;

	private SbV3[] cPlaneN;

	private float[] cPlaneD;

	private int cCount;

	/// <summary>The touches at rest of this frame (RestAt), per node: the
	/// weight of its skin standing clear of a body within reach, that body's
	/// surface normal and the room between them (both weighted sums), whether
	/// any was met, and how many nodes got a plane from one (ContactEnd).</summary>
	private float[] rW;

	private SbV3[] rN;

	private float[] rGap;

	/// <summary>The least room of a node's skin at rest on a body this frame
	/// (RestAt), over the vertices that carry RestMinWeight of their weight on
	/// it or more (RestRoom).</summary>
	private float[] rMin;

	private const float RestMinWeight = 0.05f;

	private bool rAny;

	private int cRestNodes;

	/// <summary>A body pushes this zone's flesh or stands on it at rest:
	/// its contact planes hold (Step).</summary>
	internal bool Held => ContactNodes > 0 || cRestNodes > 0;

	/// <summary>The touches at rest folded into two numbers: the weight of
	/// the skin standing on bodies and its mean room (world) - this frame's
	/// (ContactEnd) and the ones RestMoved last kept.</summary>
	private float cRestWeight;

	private float cRestRoom;

	private float restWeightAt;

	private float restRoomAt;

	/// <summary>No contact this frame: no node is pushed or held.</summary>
	internal void ContactNone()
	{
		ContactNodes = 0;
		cRestNodes = 0;
		cRestWeight = 0f;
		cRestRoom = 0f;
	}

	/// <summary>The bodies this zone's flesh stands on at rest moved: more
	/// or less of the skin rests on them (by a hundredth) or its mean room
	/// changed (by 0.05 mm) - since the last frame while the zone is awake,
	/// since it fell asleep while it sleeps, so a body drawing back however
	/// slowly wakes it. Bodies standing still by the flesh keep nothing
	/// awake. Called once a frame.</summary>
	internal bool RestMoved(float units)
	{
		bool moved = Math.Abs(cRestWeight - restWeightAt) > 0.01f * Math.Max(cRestWeight, restWeightAt) + 1E-06f || Math.Abs(cRestRoom - restRoomAt) > 5E-05f * units;
		if (moved || !Asleep)
		{
			restWeightAt = cRestWeight;
			restRoomAt = cRestRoom;
		}
		return moved;
	}

	/// <summary>The arrays and rates of a contact frame. Contact > Follows a hand:
	/// the catch-up rate (18/s) and the step per frame (1 cm) both scale
	/// with it.</summary>
	private bool ContactBegin(float dt, float units, Vector3[] skinPos, Vector3[] skinDisp)
	{
		int num = SkinVertex.Length;
		if (fwd == null || velFiltered == null || !(dt > 0f) || skinPos == null || skinDisp == null || skinPos.Length < num || skinDisp.Length < num)
		{
			return false;
		}
		if (cPush == null || cPush.Length != N)
		{
			cPush = new SbV3[N];
			cNrm = new SbV3[N];
			cVel = new SbV3[N];
			cW = new float[N];
			cDeep = new SbV3[N];
			cHand = new float[N];
			cHandVel = new SbV3[N];
			cIdx = new int[N];
			cPlaneN = new SbV3[N];
			cPlaneD = new float[N];
			rW = new float[N];
			rN = new SbV3[N];
			rGap = new float[N];
			rMin = new float[N];
		}
		if (touchNode == null || touchNode.Length != N)
		{
			touchNode = new float[N];
		}
		cCount = 0;
		cDt = dt;
		float giveWay = SbMain.ContactGiveWay;
		cRate = 1f - (float)Math.Exp((0f - dt) * 18f * giveWay);
		// At most 1 cm every 60th of a second (x Follows a hand), at any frame rate.
		cStep = 0.01f * units * giveWay * Math.Min(SbClock.Longest, Math.Max(0f, dt)) * 60f;
		cVelCap = 2f * units;
		cAny = false;
		rAny = false;
		cRestNodes = 0;
		cRestWeight = 0f;
		cRestRoom = 0f;
		LastDeepest = 0f;
		return true;
	}

	/// <summary>Buried deep passes through - faded, not switched, so a body
	/// sinking in does not flick between pushed and free: full up to 0.7 of
	/// Contact > Passes through at, gone at 1.3. depth is the body's own,
	/// under its drawn surface: Contact > Starts at moves where the flesh
	/// starts to give way, not how deep a body passes through.</summary>
	private static float ContactFade(float depth, float deep)
	{
		return (depth <= deep * 0.7f) ? 1f : ((depth >= deep * 1.3f) ? 0f : (1f - (depth - deep * 0.7f) / (deep * 0.6f)));
	}

	/// <summary>Skin vertex k is buried depth deep in a body whose surface
	/// there faces n and moves at bodyVel (hand: 1 where that body is a hand):
	/// what it asks of its nodes.</summary>
	private void ContactAt(int k, SbV3 n, float depth, SbV3 bodyVel, float fade, float hand)
	{
		float[] gate = ContactGate;
		if (gate != null && k < gate.Length)
		{
			fade *= gate[k];
			if (fade <= 0f)
			{
				return;
			}
		}
		float num = Math.Min(depth * cRate, cStep) * fade;
		if (depth * fade > LastDeepest)
		{
			LastDeepest = depth * fade;
		}
		float num2 = SkinScale[k];
		num2 = ((num2 < 0.3f) ? 0.3f : ((num2 > 3f) ? 3f : num2));
		SbV3 sbV = n * (num / num2);
		float num3 = (float)Math.Sqrt(bodyVel.Sqr);
		if (num3 > cVelCap)
		{
			bodyVel = bodyVel * (cVelCap / num3);
		}
		bodyVel = bodyVel * fade;
		int l = SkinStart[k];
		for (int num4 = SkinStart[k + 1]; l < num4; l++)
		{
			int num5 = SkinNode[l];
			if (Pinned[num5])
			{
				continue;
			}
			float num6 = SkinWeight[l];
			if (!(num6 <= 0f))
			{
				if (!cAny)
				{
					cAny = true;
					Array.Clear(cPush, 0, N);
					Array.Clear(cNrm, 0, N);
					Array.Clear(cVel, 0, N);
					Array.Clear(cW, 0, N);
					Array.Clear(cDeep, 0, N);
					Array.Clear(cHand, 0, N);
					Array.Clear(cHandVel, 0, N);
				}
				cPush[num5] = cPush[num5] + sbV * num6;
				cNrm[num5] = cNrm[num5] + n * num6;
				cVel[num5] = cVel[num5] + bodyVel * num6;
				cW[num5] += num6;
				cDeep[num5] = cDeep[num5] + n * (depth * fade * num6);
				if (hand > 0f)
				{
					cHand[num5] += hand * fade * num6;
					cHandVel[num5] = cHandVel[num5] + bodyVel * (hand * num6);
				}
			}
		}
	}

	/// <summary>Skin vertex k stands clear of a body by room (world), the
	/// body's surface there facing n: a touch at rest. Its nodes get no
	/// push; they may come back toward the body by that room and no further
	/// (ContactEnd's plane), and the bend keeps what it holds of the dent
	/// (DentOf). Without it the flesh a push or the bend carried clear of
	/// the body would feel nothing the next frame, spring back into the
	/// body and be pushed out again: flesh trembling under a hand at
	/// rest.</summary>
	private void RestAt(int k, SbV3 n, float room)
	{
		float[] gate = ContactGate;
		if (gate != null && k < gate.Length && gate[k] <= 0f)
		{
			return;
		}
		int l = SkinStart[k];
		for (int num = SkinStart[k + 1]; l < num; l++)
		{
			int num2 = SkinNode[l];
			float num3 = SkinWeight[l];
			if (Pinned[num2] || num3 <= 0f)
			{
				continue;
			}
			if (!rAny)
			{
				rAny = true;
				Array.Clear(rW, 0, N);
				Array.Clear(rN, 0, N);
				Array.Clear(rGap, 0, N);
				for (int q = 0; q < N; q++)
				{
					rMin[q] = float.MaxValue;
				}
			}
			rW[num2] += num3;
			rN[num2] = rN[num2] + n * num3;
			rGap[num2] += room * num3;
			if (num3 >= RestMinWeight && room < rMin[num2])
			{
				rMin[num2] = room;
			}
		}
	}

	/// <summary>The room node m has to come back toward a body it rests on
	/// (RestAt; rW[m] above 0): the least room of the skin it carries, not
	/// the mean. Under a fingertip or a hand's edge the nearest vertex stands
	/// at the body while the mean is millimetres: by the mean the node comes
	/// back until that vertex is inside the body, is pushed out and comes
	/// back again, and the flesh around a still finger pulses.</summary>
	private float RestRoom(int m)
	{
		float mean = rGap[m] / rW[m];
		float least = rMin[m];
		return (least < mean) ? least : mean;
	}

	/// <summary>Contact against the touching bodies' own surfaces - the
	/// triangles of the hands, the arms, another character (SbSurfaceSet) -
	/// in place of their bone capsules: a palm presses as a palm, fingers as
	/// fingers. A skin vertex within SurfaceReachM of a surface and inside
	/// it asks to be pushed out along the surface's normal; the push and the
	/// catch-up are those of ApplyContact. Only a surface facing the skin
	/// (skinNormal, the vertex's own, outward) counts: the far side of a
	/// finger or a thigh is nearer to a vertex past its middle, and a push
	/// toward it would send the skin out of the body's back, flipping sides
	/// frame by frame. hint keeps each vertex's last triangle; held keeps
	/// how deep a body held each vertex inside it (0: none; null: none
	/// kept). A held vertex is looked for that deep and SurfaceReachM more
	/// every 60th of a second, at most twice it (HeldMore: a press going
	/// 1.8 m/s deeper is kept down to 30 fps), up to as deep as the push
	/// reaches (1.3x Passes through at): the lattice and the bend give way
	/// less than a pressing hand goes in, and skin left more than
	/// SurfaceReachM behind it would be lost - pushed by nothing, the flesh
	/// springs back and the hand sinks through. Any other vertex, the facing
	/// side included, within SurfaceReachM only: a body that never pressed
	/// it from outside - another character standing in this one - has its
	/// far side, the other side of a thigh or of an arm, facing the skin a
	/// hand's breadth away, and measured from there the skin was pulled
	/// through its own leg.
	/// Plain arrays only: this runs on the solver's worker threads.</summary>
	internal void ApplyContactSurface(SbSurfaceSet surface, int[] hint, SbV3[] skinNormal, float dt, float units, float deepM, Vector3[] skinPos, Vector3[] skinDisp, float[] held = null)
	{
		ContactNone();
		int num = SkinVertex.Length;
		if (surface == null || surface.TriangleCount == 0 || hint == null || hint.Length < num || skinNormal == null || skinNormal.Length < num)
		{
			// Nothing to touch this frame: nothing held either - a depth kept
			// from an earlier touch would reach for a body long gone.
			if (held != null && dt > 0f)
			{
				Array.Clear(held, 0, held.Length);
			}
			return;
		}
		if (!ContactBegin(dt, units, skinPos, skinDisp))
		{
			return;
		}
		// The skin's thickness off the surface (Contact > Starts at moves the
		// surface itself: SbSurfaceSet.Skin).
		float num2 = 0.0015f * units;
		float num3 = SurfaceReachM * units;
		float num4 = deepM * units;
		float far = 1.3f * num4 + Math.Max(0f, SbMain.ContactStartM * units);
		float heldMore = HeldMore(num3, dt);
		if (held != null && held.Length < num)
		{
			held = null;
		}
		SbV3 lo = surface.Lo - new SbV3(num3, num3, num3);
		SbV3 hi = surface.Hi + new SbV3(num3, num3, num3);
		for (int k = 0; k < num; k++)
		{
			float heldDepth = (held != null) ? held[k] : 0f;
			bool hold = heldDepth > 0f;
			if (hold)
			{
				held[k] = 0f;
			}
			Vector3 vector = skinPos[k] + skinDisp[k];
			if (!hold && (vector.x < lo.x || vector.x > hi.x || vector.y < lo.y || vector.y > hi.y || vector.z < lo.z || vector.z > hi.z))
			{
				continue;
			}
			SbV3 sbV = new SbV3(vector.x, vector.y, vector.z);
			float reach = hold ? Math.Min(far, heldDepth + heldMore) : num3;
			if (!surface.Closest(sbV, reach, hint[k], out var gap, out var _, out var normal, out var tri))
			{
				continue;
			}
			hint[k] = tri;
			float num5 = num2 - gap;
			if (num5 <= 0f)
			{
				// Clear of the body, within reach of it and facing it: a touch
				// at rest.
				if (skinNormal[k].Sqr > 0f && FacesSkin(normal, skinNormal[k]))
				{
					RestAt(k, normal, 0f - num5);
				}
				continue;
			}
			// Buried past the middle of a hand or a finger, the nearest surface
			// is its back, running with the skin: the skin is measured from the
			// side it faces, the palm it went in through, and pushed back out
			// of that - not let go, which leaves the flesh springing back
			// through the hand.
			if (!FacesSkin(normal, skinNormal[k]) && (!surface.ClosestFacing(sbV, reach, skinNormal[k], out gap, out var _, out normal, out tri) || (num5 = num2 - gap) <= 0f))
			{
				continue;
			}
			float num6 = ContactFade(num5 - surface.StartAt(tri), num4);
			if (!(num6 <= 0f))
			{
				if (held != null)
				{
					held[k] = num5;
				}
				ContactAt(k, normal, num5, surface.VelocityOf(tri), num6, surface.THand[tri] ? 1f : 0f);
			}
		}
		ContactEnd();
	}

	/// <summary>A surface facing the skin vertex, or across it (the side of a
	/// finger): not the far side of the body, whose normal runs with the
	/// skin's own. An unknown skin normal (zero) accepts all.</summary>
	internal static bool FacesSkin(SbV3 surfaceNormal, SbV3 skinNormal)
	{
		return skinNormal.Sqr <= 0f || SbV3.Dot(surfaceNormal, skinNormal) < 0.2f;
	}

	/// <summary>Every node its skin asked to move: the weighted mean of the
	/// asks, and the pressing body's speed along the push.</summary>
	private void ContactEnd()
	{
		if (!cAny && !rAny)
		{
			return;
		}
		// One kind of touch only: the other's sums are another frame's.
		if (!cAny)
		{
			Array.Clear(cPush, 0, N);
			Array.Clear(cNrm, 0, N);
			Array.Clear(cVel, 0, N);
			Array.Clear(cW, 0, N);
			Array.Clear(cDeep, 0, N);
			Array.Clear(cHand, 0, N);
			Array.Clear(cHandVel, 0, N);
		}
		if (!rAny)
		{
			Array.Clear(rW, 0, N);
		}
		int num26 = 0;
		int rest = 0;
		// The share of the pressing body's speed taken on: half every 60th of
		// a second, compounded over the frames in between at any frame rate.
		float matchShare = 1f - (float)Math.Pow(0.5, Math.Max(0f, cDt) * 60f);
		for (int m = 0; m < N; m++)
		{
			float num27 = cW[m];
			if (num27 <= 0f)
			{
				// A touch at rest: the node may come back toward the body by the
				// room left between them, no further (RestAt).
				float rw = rW[m];
				SbV3 rn = rN[m];
				float rl = (float)Math.Sqrt(rn.Sqr);
				if (rw > 0f && rl > 1E-06f)
				{
					SbV3 ln = Mul(m * 9, rn / rl);
					float ll = (float)Math.Sqrt(ln.Sqr);
					if (ll > 1E-06f)
					{
						ln = ln / ll;
						cIdx[cCount] = m;
						cPlaneN[cCount] = ln;
						float held = SbV3.Dot(U[m], ln) - ll * RestRoom(m);
						cPlaneD[cCount] = held;
						cCount++;
						rest++;
						// Held: the plane stands between the node and its rest,
						// so the dent is the body's as under a push (touchNode),
						// whole from 2 mm of it. Left unmarked, a still hand's
						// dent loses its touch over TouchHoldTau: the butt's
						// inward cut (ButtInwardLess) and the knee come back
						// under the hand until the skin is pushed again.
						float heldT = held / (ll * 0.002f * SbUnits.U);
						if (heldT > touchNode[m])
						{
							touchNode[m] = Math.Min(1f, heldT);
						}
					}
				}
			}
			else
			{
				int num28 = m * 9;
				touchNode[m] = 1f;
				SbV3 v = cPush[m] / num27;
				// The push stops at the node's room (uLim, the knee): held past it
				// by the push, the node's axis spring and its edges turn stiff, the
				// passes fight the plane below and the lattice around rings for as
				// long as the body stays. A node its neighbours' edges carried past
				// the room is left where they put it, the push only stops adding:
				// pulled back to the room here, an inner node (a few millimetres of
				// room under a dented outer layer) would be carried out again by
				// the passes every substep, a sawtooth under a resting hand. The skin's
				// imprint carries the rest of the dent (ImprintSurface, Imprint).
				float num35 = Math.Max(uLim[m], (float)Math.Sqrt(U[m].Sqr));
				U[m] = U[m] + Mul(num28, v);
				float num36 = (float)Math.Sqrt(U[m].Sqr);
				if (num35 > 1E-07f && num36 > num35)
				{
					U[m] = U[m] * (num35 / num36);
				}
				SbV3 sbV4 = cNrm[m];
				float num29 = (float)Math.Sqrt(sbV4.Sqr);
				if (num29 > 1E-06f)
				{
					sbV4 = sbV4 / num29;
					SbV3 sbV7 = Mul(num28, sbV4);
					float num34 = (float)Math.Sqrt(sbV7.Sqr);
					if (num34 > 1E-06f)
					{
						sbV7 = sbV7 / num34;
						cIdx[cCount] = m;
						cPlaneN[cCount] = sbV7;
						cPlaneD[cCount] = SbV3.Dot(U[m], sbV7);
						cCount++;
					}
					SbV3 sbV5 = cVel[m] / num27;
					SbV3 sbV6 = Velocity[m];
					// The node's own speed by the pose's frame difference
					// (velPose), as the body's is taken and as the grip reads it
					// (GripTake): the smoothed one is a frame behind, and a hand
					// that moves with the hips in a thrust would read as coming
					// at the flesh on every stroke.
					float num30 = velPose[m].x + fwd[num28] * sbV6.x + fwd[num28 + 1] * sbV6.y + fwd[num28 + 2] * sbV6.z;
					float num31 = velPose[m].y + fwd[num28 + 3] * sbV6.x + fwd[num28 + 4] * sbV6.y + fwd[num28 + 5] * sbV6.z;
					float num32 = velPose[m].z + fwd[num28 + 6] * sbV6.x + fwd[num28 + 7] * sbV6.y + fwd[num28 + 8] * sbV6.z;
					float num33 = (num30 - sbV5.x) * sbV4.x + (num31 - sbV5.y) * sbV4.y + (num32 - sbV5.z) * sbV4.z;
					if (num33 < 0f)
					{
						// Part of the pressing body's speed (matchShare): the
						// collider speeds are frame differences of animated bones
						// and noisy - taken in full they make the flesh twitch on
						// contact.
						Velocity[m] = Velocity[m] + Mul(num28, sbV4 * (0f - num33) * matchShare);
					}
				}
				num26++;
			}
		}
		for (int e = 0; e < edgeA.Length; e++)
		{
			int a = edgeA[e];
			int b = edgeB[e];
			if (cW[a] > 0f && touchNode[b] < 0.5f)
			{
				touchNode[b] = 0.5f;
			}
			else if (cW[b] > 0f && touchNode[a] < 0.5f)
			{
				touchNode[a] = 0.5f;
			}
		}
		ContactNodes = num26;
		cRestNodes = rest;
		double restW = 0.0;
		double restRoom = 0.0;
		if (rAny)
		{
			for (int r = 0; r < N; r++)
			{
				restW += (double)rW[r];
				restRoom += (double)rGap[r];
			}
		}
		cRestWeight = (float)restW;
		cRestRoom = (restW > 0.0) ? ((float)(restRoom / restW)) : 0f;
		GripTake();
		BendMark();
		GripMark();
	}

	/// <summary>The bend's mark from this frame's contact (ContactEnd), per
	/// driven node: the contacted nodes' full dent within Contact > Moves as a whole
	/// reach (the mean, weights (1 - r²/R²)²), times the nearest one's weight
	/// and the touch's coverage of the reach, less Bulge times the same over
	/// twice the reach beyond the touch; Bend scales it, a contacted node's
	/// own never past its own dent (its skin would go through the body).
	/// A contacted node's dent is where the body is: its bend now (in the
	/// world) and what of the body is still inside the skin, measured on the
	/// bent skin - so the flesh keeps in front of a body pressing deeper, as
	/// a breast does, up to Contact > Passes through at (bendDent).
	/// Plain arrays only: worker threads.</summary>
	private void BendMark()
	{
		float amount = SbMain.BendAmount;
		if (amount <= 0f || worldNow == null || linear == null || cW == null || cDeep == null)
		{
			return;
		}
		EnsureBendLists();
		float units = SbUnits.U;
		float r1 = Math.Max(0.01f, SbMain.BendReachM) * units;
		float r2 = r1 * 2f;
		float r1sq = r1 * r1;
		float r2sq = r2 * r2;
		float inv1 = 1f / r1sq;
		float inv2 = 1f / r2sq;
		if (bendDiscReach != r1 || bendDisc == null || bendDisc.Length != N)
		{
			BendDiscs(r1, r2);
		}
		if (bendDent == null || bendDent.Length != N)
		{
			bendDent = new SbV3[N];
		}
		float deepCap = LowerDeepM * units;
		bendTouchCount = 0;
		for (int a = 0; a < bendCount; a++)
		{
			int p = bendList[a];
			if (cW[p] > 0f)
			{
				if (cDeep[p].Sqr > 0f)
				{
					bendDent[p] = DentOf(p, deepCap);
					bendTouch[bendTouchCount++] = p;
				}
			}
			else if (rW[p] > 0f)
			{
				// At rest on a body: a touch as long as the bend holds more
				// than the room between them (DentOf).
				SbV3 d = DentOf(p, deepCap);
				if (d.Sqr > 0f)
				{
					bendDent[p] = d;
					bendTouch[bendTouchCount++] = p;
				}
			}
		}
		if (bendTouchCount == 0)
		{
			return;
		}
		float bulge = SbMain.BendBulge;
		// A touch of this radius (and up) bends the whole reach.
		float full = 0.03f * units;
		for (int a = 0; a < bendCount; a++)
		{
			int q = bendList[a];
			if (Pinned[q] || invMass[q] == 0f)
			{
				bendMark[q] = default(SbV3);
				continue;
			}
			SbV3 pq = worldNow[q];
			SbV3 s1 = default(SbV3);
			SbV3 s2 = default(SbV3);
			float w1 = 0f;
			float w2 = 0f;
			float near1 = 0f;
			float near2 = 0f;
			for (int b = 0; b < bendTouchCount; b++)
			{
				int p = bendTouch[b];
				float e2 = (worldNow[p] - pq).Sqr;
				if (e2 >= r2sq)
				{
					continue;
				}
				float x2 = 1f - e2 * inv2;
				float k2 = x2 * x2;
				SbV3 dem = bendDent[p];
				w2 += k2;
				s2 += dem * k2;
				if (k2 > near2)
				{
					near2 = k2;
				}
				if (e2 < r1sq)
				{
					float x1 = 1f - e2 * inv1;
					float k1 = x1 * x1;
					w1 += k1;
					s1 += dem * k1;
					if (k1 > near1)
					{
						near1 = k1;
					}
				}
			}
			if (w2 <= 1E-06f)
			{
				continue;
			}
			SbV3 markW = default(SbV3);
			if (w1 > 1E-06f)
			{
				float disc = bendDisc[q];
				float cover = (disc > 1E-06f) ? Math.Min(1f, r1 * (float)Math.Sqrt(w1 / disc) / full) : 1f;
				markW = s1 * (near1 * cover / w1);
			}
			// Touch > Bulge and Moves away of this node's zone, on top.
			float bulgeQ = BulgeShare(bulge * Zone(q, TouchBulgeButt, TouchBulgeThigh));
			if (bulgeQ > 0f && near2 > near1)
			{
				float disc2 = bendDisc2[q];
				float cover2 = (disc2 > 1E-06f) ? Math.Min(1f, r2 * (float)Math.Sqrt(w2 / disc2) / full) : 1f;
				markW = markW - s2 * (bulgeQ * 0.5f * (near2 - near1) * cover2 / w2);
			}
			markW = markW * (amount * Zone(q, TouchBendButt, TouchBendThigh) * BendSide(q, (w1 > 1E-06f) ? s1 : s2));
			if (cW[q] > 0f || rW[q] > 0f)
			{
				float own = DentOf(q, deepCap).Sqr;
				float got = markW.Sqr;
				if ((cW[q] > 0f || own > 0f) && got > own && got > 1E-18f)
				{
					markW = markW * (float)Math.Sqrt(own / got);
				}
			}
			// A node by the bone takes no more of a neighbour's dent than its
			// own flesh allows (BendCap).
			float capQ = BendCap(q);
			float m2 = markW.Sqr;
			if (m2 > capQ * capQ && m2 > 1E-18f)
			{
				markW = markW * (capQ / (float)Math.Sqrt(m2));
			}
			bendMark[q] = Mul(q * 9, markW);
		}
		bendAny = true;
	}

	/// <summary>The bend's driven nodes (every node a skin vertex hangs on)
	/// and its state, built once (BendMark, GripMark).</summary>
	private void EnsureBendLists()
	{
		if (bendU != null && bendU.Length == N)
		{
			return;
		}
		bendU = new SbV3[N];
		bendV = new SbV3[N];
		bendDir = new SbV3[N];
		bendMark = new SbV3[N];
		bendHeld = new SbV3[N];
		bendHoldT = new float[N];
		bendDriven = new bool[N];
		for (int l = 0; l < SkinNode.Length; l++)
		{
			bendDriven[SkinNode[l]] = true;
		}
		bendList = new int[N];
		bendTouch = new int[N];
		bendCount = 0;
		for (int i = 0; i < N; i++)
		{
			if (bendDriven[i])
			{
				bendList[bendCount++] = i;
			}
		}
		bendDiscReach = -1f;
	}

	/// <summary>A per-zone value at node q: the butt's by its ButtOwner
	/// share, the rest the thighs' (a lattice of one zone has both alike).</summary>
	private float Zone(int q, float butt, float thigh)
	{
		float b = ButtOwner[q];
		b = (b < 0f) ? 0f : ((b > 1f) ? 1f : b);
		return thigh + (butt - thigh) * b;
	}

	/// <summary>How much of node q's grip stays over dt without a hold:
	/// Touch > Grip lets go of its zone.</summary>
	private float GripKeep(int q, float dt)
	{
		float ms = Zone(q, GripReleaseButtMs, GripReleaseThighMs);
		return (ms > 0f) ? (float)Math.Exp((0f - dt) * 1000f / ms) : 0f;
	}

	/// <summary>Grip, its hold (ContactEnd, before the bend's mark): each
	/// node a hand presses gathers the hand's motion along the skin
	/// against the node's own (the drawn pose, unfiltered as the body's is,
	/// and the lattice), by its share
	/// of a hold - Touch > Grip times the hand's share of its touch and the
	/// contact's fade, at most 1 - as the breast's grip does (SbContactSoft.GripStep): held in full it keeps what
	/// it has, held less it lets go at Grip lets go's rate, and so does a node
	/// no longer touched. Along the skin only, at most GripMaxM; a body faster
	/// than GripMaxSpeedM over the skin is a jump, not a drag. World.
	/// Plain arrays only: worker threads.</summary>
	private void GripTake()
	{
		if (fwd == null || velPose == null || cHand == null || !(cDt > 0f))
		{
			return;
		}
		if (GripButt <= 0f && GripThigh <= 0f && !gripAny)
		{
			return;
		}
		if (gripAcc == null || gripAcc.Length != N)
		{
			gripAcc = new SbV3[N];
			gripMark = new SbV3[N];
			gripU = new SbV3[N];
			gripTouch = new int[N];
			gripIn = new bool[N];
			gripMarked = false;
		}
		float dt = cDt;
		float units = SbUnits.U;
		float max = GripMaxM * units;
		float jump = GripMaxSpeedM * units * dt;
		float jump2 = jump * jump;
		for (int m = 0; m < N; m++)
		{
			SbV3 a = gripAcc[m];
			float w = cW[m];
			float keep = GripKeep(m, dt);
			float g = Zone(m, GripButt, GripThigh);
			SbV3 n = cNrm[m];
			float nl = (float)Math.Sqrt(n.Sqr);
			float f = cHand[m];
			if (w > 0f && g > 0f && f > 1E-06f && nl > 1E-06f && !Pinned[m])
			{
				n = n / nl;
				float hold = Math.Min(1f, g * Math.Min(1f, f / w));
				int o = m * 9;
				SbV3 vel = Velocity[m];
				SbV3 own = new SbV3(velPose[m].x + fwd[o] * vel.x + fwd[o + 1] * vel.y + fwd[o + 2] * vel.z, velPose[m].y + fwd[o + 3] * vel.x + fwd[o + 4] * vel.y + fwd[o + 5] * vel.z, velPose[m].z + fwd[o + 6] * vel.x + fwd[o + 7] * vel.y + fwd[o + 8] * vel.z);
				SbV3 d = (cHandVel[m] / f - own) * dt;
				d = d - n * SbV3.Dot(d, n);
				if (d.Sqr <= jump2)
				{
					a = a + d * hold;
				}
				a = a * (keep + (1f - keep) * hold);
				a = a - n * SbV3.Dot(a, n);
			}
			else
			{
				a = a * keep;
			}
			float l = (float)Math.Sqrt(a.Sqr);
			if (l > max)
			{
				a = a * (max / l);
			}
			else if (l < 1E-06f * units)
			{
				a = default(SbV3);
			}
			gripAcc[m] = a;
		}
	}

	/// <summary>Grip, its mark (ContactEnd, after the bend's): every driven
	/// node within GripReachM of a held one takes the held nodes' grip there
	/// - their mean, weights (1 - r²/R²)², times the nearest one's weight - so
	/// the skin around a hand goes along with it and fades out over the
	/// reach, as the breast's grip spreads (GripSpreadMm). Into the node's
	/// bind frame (Mul). Plain arrays only: worker threads.</summary>
	private void GripMark()
	{
		if (gripAcc == null || worldNow == null || linear == null || cW == null)
		{
			return;
		}
		EnsureBendLists();
		int count = 0;
		for (int a = 0; a < bendCount; a++)
		{
			int p = bendList[a];
			if (cW[p] > 0f && gripAcc[p].Sqr > 0f)
			{
				gripTouch[count++] = p;
			}
		}
		if (count == 0 && !gripAny)
		{
			return;
		}
		float r = GripReachM * SbUnits.U;
		float rsq = r * r;
		float inv = 1f / rsq;
		for (int a = 0; a < bendCount; a++)
		{
			int q = bendList[a];
			gripIn[q] = false;
			if (Pinned[q] || invMass[q] == 0f || count == 0)
			{
				gripMark[q] = default(SbV3);
				continue;
			}
			SbV3 pq = worldNow[q];
			SbV3 sum = default(SbV3);
			float w = 0f;
			float near = 0f;
			for (int b = 0; b < count; b++)
			{
				int p = gripTouch[b];
				float e2 = (worldNow[p] - pq).Sqr;
				if (e2 >= rsq)
				{
					continue;
				}
				float x = 1f - e2 * inv;
				float k = x * x;
				w += k;
				sum += gripAcc[p] * k;
				if (k > near)
				{
					near = k;
				}
			}
			gripIn[q] = w > 1E-06f;
			gripMark[q] = gripIn[q] ? Mul(q * 9, sum * (near / w)) : default(SbV3);
		}
		gripMarked = true;
		gripAny = true;
	}

	/// <summary>Grip, a frame on (ComputeSkin, with the bend): a driven node
	/// a held one marked this frame follows its mark at Contact > Follows a hand's
	/// rate, as a pressed-in bend does; any other lets go at its zone's Grip
	/// lets go, and on a frame without a touch so does the hold gathered
	/// (GripTake lets it go on a touch's frames). True while a grip still
	/// shows.</summary>
	private bool GripStep(float dt)
	{
		if (gripU == null || !gripAny)
		{
			return false;
		}
		float t = Math.Min(Math.Max(dt, 0f), SbClock.Longest);
		float follow = Math.Min(BendFollowMax, 1f - (float)Math.Exp((0f - t) * Math.Min(BendFollowRate * SbMain.ContactGiveWay, BendRateMax)));
		float big = 0f;
		for (int a = 0; a < bendCount; a++)
		{
			int q = bendList[a];
			SbV3 u = gripU[q];
			if (gripMarked && gripIn[q])
			{
				u = u + (gripMark[q] - u) * follow;
			}
			else
			{
				float keep = GripKeep(q, t);
				u = u * keep;
				if (!gripMarked)
				{
					gripAcc[q] = gripAcc[q] * keep;
				}
			}
			gripU[q] = u;
			big = Math.Max(big, u.Sqr);
		}
		gripMarked = false;
		float tiny = 0.0002f * SbUnits.U;
		if (big < tiny * tiny)
		{
			Array.Clear(gripU, 0, N);
			Array.Clear(gripAcc, 0, N);
			gripAny = false;
			return false;
		}
		return true;
	}

	/// <summary>Contacted node p's dent, world: its bend now and the body
	/// still inside its skin (the bent skin's own measure) - or, where the
	/// skin stands clear of the body at rest, less the room between them -
	/// at most cap and at most what Bone guard leaves it (BendCap). The sum
	/// is the body's depth in the flesh as it would stand unbent, whichever
	/// side of the body's surface the bent skin is on: it does not change as
	/// the bend carries the skin out of the body.</summary>
	private SbV3 DentOf(int p, float cap)
	{
		cap = Math.Min(cap, BendCap(p));
		SbV3 d;
		if (cW[p] > 0f)
		{
			d = cDeep[p] / cW[p] + BendWorld(p);
		}
		else
		{
			// At rest on the body (RestAt): the bend now, less the room left
			// between the skin and the body; none once the body is further off
			// than the bend reaches.
			SbV3 n = rN[p];
			float l = (float)Math.Sqrt(n.Sqr);
			if (!(rW[p] > 0f) || l < 1E-06f)
			{
				return default(SbV3);
			}
			n = n / l;
			d = BendWorld(p) - n * RestRoom(p);
			if (!(SbV3.Dot(d, n) > 0f))
			{
				return default(SbV3);
			}
		}
		float m2 = d.Sqr;
		if (m2 > cap * cap && m2 > 1E-20f)
		{
			d = d * (cap / (float)Math.Sqrt(m2));
		}
		return d;
	}

	/// <summary>Node q's bend now, in the world: its spring's state through
	/// the inverse of the node's world-to-lattice map (Mul).</summary>
	private SbV3 BendWorld(int q)
	{
		if (bendU == null)
		{
			return default(SbV3);
		}
		return ToWorld(q, bendU[q]);
	}

	/// <summary>Each driven node's way to the bone under it at rest
	/// (lattice: to the nearest point of Hip-Knee, the thigh bone or the
	/// spine under the belly), built once (BendCap).</summary>
	private SbV3[] bendBone;

	/// <summary>How far node q's bend may carry the flesh, world: the share
	/// of its depth over the bone Contact > Bone guard leaves a touch - the
	/// drawn skin's own limits (SbLowerTissueVolume.BoneGuard), (1 - 0.45g)
	/// in and 0.6/g across or out, the smaller - with no limit at guard 0.
	/// With the guard on the drawn skin alone the bend would be free: while a
	/// body stays deeper than the flesh may go (another character standing
	/// in this one, a thick object) the bend would grow up to Passes through
	/// at, and the next contact, measured on the bent skin past the bone,
	/// would lose the body and find it again frame after frame: flesh
	/// shaking without end, a leg looking broken, skin torn between
	/// nodes.</summary>
	private float BendCap(int q)
	{
		float g = SbMain.BoneGuard;
		if (!(g > 0f) || linear == null)
		{
			return float.MaxValue;
		}
		BendBones();
		float share = Math.Min(1f - GuardIn * g, GuardSide / g);
		return share * (float)Math.Sqrt(ToWorld(q, bendBone[q]).Sqr);
	}

	private void BendBones()
	{
		if (bendBone != null && bendBone.Length == N)
		{
			return;
		}
		bendBone = new SbV3[N];
		SbV3 ab = Knee - Hip;
		float l2 = ab.Sqr;
		for (int i = 0; i < N; i++)
		{
			float u = (l2 > 1E-12f) ? (SbV3.Dot(Rest[i] - Hip, ab) / l2) : 0f;
			u = (u < 0f) ? 0f : ((u > 1f) ? 1f : u);
			bendBone[i] = Hip + ab * u - Rest[i];
		}
	}

	/// <summary>How much of a dent along dent (world) node q's bend takes,
	/// 0..1: all of it where the dent runs toward the bone under the node
	/// (the flesh between the touch and the bone), none where it runs away
	/// from it (the flesh on the bone's other side), fading between a tenth
	/// against and four tenths along. The bend's reach is a distance through
	/// the limb: without this a press on one side of a thigh would carry the
	/// flesh of its other side along, out of the leg.</summary>
	private float BendSide(int q, SbV3 dent)
	{
		if (linear == null)
		{
			return 1f;
		}
		BendBones();
		SbV3 b = ToWorld(q, bendBone[q]);
		float l = (float)Math.Sqrt(b.Sqr * dent.Sqr);
		if (l < 1E-12f)
		{
			return 1f;
		}
		float x = (SbV3.Dot(b, dent) / l + 0.1f) * 2f;
		return (x <= 0f) ? 0f : ((x >= 1f) ? 1f : (x * x * (3f - 2f * x)));
	}

	/// <summary>A lattice vector u at node q in the world: through the
	/// inverse of the node's world-to-lattice map (Mul).</summary>
	private SbV3 ToWorld(int q, SbV3 u)
	{
		if (linear == null || u.Sqr <= 0f)
		{
			return default(SbV3);
		}
		int o = q * 9;
		float a = linear[o];
		float b = linear[o + 1];
		float c = linear[o + 2];
		float d = linear[o + 3];
		float e = linear[o + 4];
		float f = linear[o + 5];
		float g = linear[o + 6];
		float h = linear[o + 7];
		float i = linear[o + 8];
		float c00 = e * i - f * h;
		float c01 = c * h - b * i;
		float c02 = b * f - c * e;
		float c10 = f * g - d * i;
		float c11 = a * i - c * g;
		float c12 = c * d - a * f;
		float c20 = d * h - e * g;
		float c21 = b * g - a * h;
		float c22 = a * e - b * d;
		float det = a * c00 + b * c10 + c * c20;
		if (Math.Abs(det) < 1E-20f)
		{
			return default(SbV3);
		}
		float inv = 1f / det;
		return new SbV3((c00 * u.x + c01 * u.y + c02 * u.z) * inv, (c10 * u.x + c11 * u.y + c12 * u.z) * inv, (c20 * u.x + c21 * u.y + c22 * u.z) * inv);
	}

	/// <summary>The blur's weight over every driven node within Bend reach
	/// and within twice it, per driven node, in the lattice's pose now: what
	/// a touch covering the whole reach would weigh (BendMark's coverage).</summary>
	private void BendDiscs(float r1, float r2)
	{
		if (bendDisc == null || bendDisc.Length != N)
		{
			bendDisc = new float[N];
			bendDisc2 = new float[N];
		}
		float r1sq = r1 * r1;
		float r2sq = r2 * r2;
		float inv1 = 1f / r1sq;
		float inv2 = 1f / r2sq;
		for (int a = 0; a < bendCount; a++)
		{
			int q = bendList[a];
			SbV3 pq = worldNow[q];
			float d1 = 0f;
			float d2 = 0f;
			for (int b = 0; b < bendCount; b++)
			{
				float e2 = (worldNow[bendList[b]] - pq).Sqr;
				if (e2 >= r2sq)
				{
					continue;
				}
				float x2 = 1f - e2 * inv2;
				d2 += x2 * x2;
				if (e2 < r1sq)
				{
					float x1 = 1f - e2 * inv1;
					d1 += x1 * x1;
				}
			}
			bendDisc[q] = d1;
			bendDisc2[q] = d2;
		}
		bendDiscReach = r1;
	}

	/// <summary>Each skin vertex's touch (SkinTouch: its nodes' weighted
	/// touch), then the nodes' touch fades by TouchHoldTau - a node a contact
	/// still drives is set back to 1 by the next ContactEnd.</summary>
	private void TouchShare(float dt)
	{
		SkinTouchOn = false;
		if (touchNode == null || touchNode.Length != N)
		{
			return;
		}
		bool any = false;
		for (int m = 0; m < N; m++)
		{
			if (touchNode[m] > 0f)
			{
				any = true;
				break;
			}
		}
		if (!any)
		{
			return;
		}
		int num = SkinVertex.Length;
		if (SkinTouch == null || SkinTouch.Length != num)
		{
			SkinTouch = new float[num];
		}
		for (int i = 0; i < num; i++)
		{
			float t = 0f;
			float w = 0f;
			for (int j = SkinStart[i]; j < SkinStart[i + 1]; j++)
			{
				t += touchNode[SkinNode[j]] * SkinWeight[j];
				w += SkinWeight[j];
			}
			SkinTouch[i] = (w > 1E-06f) ? Math.Min(1f, t / w) : 0f;
		}
		SkinTouchOn = true;
		float keep = (dt > 0f) ? (float)Math.Exp((0f - dt) / TouchHoldTau) : 1f;
		for (int m = 0; m < N; m++)
		{
			float t = touchNode[m] * keep;
			touchNode[m] = (t < 0.001f) ? 0f : t;
		}
	}

	/// <summary>The bend, a frame on (ComputeSkin): each driven node toward
	/// its mark - zero without a touch. Pressed in (the mark further along
	/// itself than the bend: a body pushing the flesh in, or the flesh around
	/// it coming up) the bend follows the mark at Contact > Follows a hand's rate
	/// (BendFollowRate, at most BendFollowMax of the way in one frame): the body
	/// holds the flesh, so the bend keeps up with a moving hand instead of
	/// trailing it by a spring's lag. Otherwise it swings back toward its
	/// rest on its own spring, as the whole breast does: SbMain.BendBackHz
	/// and SbMain.BendBackZeta (Contact > Swings back at, Wobble after a
	/// touch; standard 2.5 Hz and 0.25),
	/// stiffer the further it is out (BackPace), with as many substeps as
	/// keep it stable, past its rest no further out than BendOverM; a touch
	/// still there holds it no further back than its mark, along the mark,
	/// and the bend leaves with the touch as fast as the touch goes. A touch's mark holds BendHoldS once the touch is gone.
	/// The marks are a frame's and are cleared here. True while a bend still
	/// shows.</summary>
	private bool BendStep(float dt)
	{
		if (bendU == null || !bendAny)
		{
			return false;
		}
		float amount = SbMain.BendAmount;
		float t = Math.Min(Math.Max(dt, 0f), SbClock.Longest);
		float follow = Math.Min(BendFollowMax, 1f - (float)Math.Exp((0f - t) * Math.Min(BendFollowRate * SbMain.ContactGiveWay, BendRateMax)));
		float w = 2f * (float)Math.PI * SbMain.BendBackHz;
		float zeta = SbMain.BendBackZeta;
		float big = 0f;
		for (int a = 0; a < bendCount; a++)
		{
			int q = bendList[a];
			SbV3 mark = (amount > 0f) ? bendMark[q] : default(SbV3);
			// The mark holds a moment once the touch is gone: without it the
			// bend would carry the skin out of the body, the skin would feel
			// nothing for a frame, the bend would spring back into the body and
			// find it again - a flicker under a resting hand.
			if (mark.Sqr > 0f)
			{
				bendHeld[q] = mark;
				bendHoldT[q] = BendHoldS;
			}
			else if (amount > 0f && bendHoldT[q] > 0f)
			{
				mark = bendHeld[q];
				bendHoldT[q] -= t;
			}
			SbV3 u = bendU[q];
			SbV3 v = bendV[q];
			if (mark.Sqr > 0f && SbV3.Dot(mark - u, mark) > 0f)
			{
				u = u + (mark - u) * follow;
				v = default(SbV3);
				bendDir[q] = mark / (float)Math.Sqrt(mark.Sqr);
			}
			else if (t > 0f)
			{
				float ml = (float)Math.Sqrt(mark.Sqr);
				SbV3 mn = (ml > 1E-12f) ? (mark / ml) : default(SbV3);
				float along0 = SbV3.Dot(u, mn);
				// The bend's lattice length to the world's, this node (its map
				// is the frame's): the stiffening is the flesh's, in metres.
				float ul = (float)Math.Sqrt(u.Sqr);
				float toWorld = (ul > 1E-12f) ? ((float)Math.Sqrt(BendWorld(q).Sqr) / ul) : 0f;
				// As many substeps as keep the spring stable as far out as the
				// swing can reach (BackReach): a bend crossing its rest fast
				// swings out to where BackPace stiffens it within the frame.
				int steps = BackSteps(w, BackReach(ul, (float)Math.Sqrt(v.Sqr), w) * toWorld, t);
				float h = t / (float)steps;
				bool onMark = false;
				SbV3 dir = bendDir[q];
				float over = (toWorld > 1E-12f) ? (BendOverM * SbUnits.U / toWorld) : 0f;
				for (int s = 0; s < steps; s++)
				{
					float we = w * BackPace((float)Math.Sqrt(u.Sqr) * toWorld);
					v = v + (u * (0f - we * we) - v * (2f * zeta * we)) * h;
					u = u + v * h;
					onMark = false;
					if (ml > 1E-12f)
					{
						float al = SbV3.Dot(u, mn);
						if (al < ml)
						{
							u = u + mn * (ml - al);
							float va = SbV3.Dot(v, mn);
							if (va < 0f)
							{
								v = v - mn * va;
							}
							onMark = true;
						}
					}
					else if (over > 0f)
					{
						// Past the rest, the other way from the press: no further
						// out than BendOverM, and no speed further out.
						float back = -SbV3.Dot(u, dir);
						if (back > over)
						{
							u = u + dir * (back - over);
							float vb = -SbV3.Dot(v, dir);
							if (vb > 0f)
							{
								v = v + dir * vb;
							}
						}
					}
				}
				// On the mark at the frame's end: the bend leaves with the
				// touch at its speed along the mark (as the imprint does).
				if (onMark)
				{
					float markV = Math.Min(0f, (ml - along0) / t);
					v = v + mn * (markV - SbV3.Dot(v, mn));
				}
			}
			if (!(u.Sqr < 1E+30f) || !(v.Sqr < 1E+30f))
			{
				u = default(SbV3);
				v = default(SbV3);
			}
			bendU[q] = u;
			bendV[q] = v;
			big = Math.Max(big, Math.Max(u.Sqr, v.Sqr * 0.01f));
		}
		Array.Clear(bendMark, 0, N);
		float tiny = 0.0002f * SbUnits.U;
		if (big < tiny * tiny)
		{
			Array.Clear(bendU, 0, N);
			Array.Clear(bendV, 0, N);
			Array.Clear(bendHoldT, 0, N);
			bendAny = false;
			return false;
		}
		return true;
	}

	/// <summary>The frame time the drive last stepped with (the self-test reads it).</summary>
	internal float LastDt;

	/// <summary>The largest node acceleration of the last drive, lattice units.</summary>
	internal float MaxAccel()
	{
		float num = 0f;
		if (accel != null)
		{
			for (int i = 0; i < accel.Length; i++)
			{
				num = Math.Max(num, accel[i].Sqr);
			}
		}
		return (float)Math.Sqrt(num);
	}

	internal void PrepareFrame(float[] skin, SbV3 gravityWorld, float unitsPerMeter, float dt)
	{
		LastDt = dt;
		if (fwd == null || fwd.Length != N * 9)
		{
			fwd = new float[N * 9];
		}
		if (worldPrev == null)
		{
			worldPrev = new SbV3[N];
			velFiltered = new SbV3[N];
			velPose = new SbV3[N];
			accFiltered = new SbV3[N];
			linear = new float[N * 9];
			gravityDir = new SbV3[N];
		}
		bool flag = !history || !(dt > 0f) || dt > 0.25f;
		// A jump of the body: a node faster than 15 m/s over the frame (a
		// speed, so a fast arm is no jump at any frame rate).
		float num = 15f * unitsPerMeter * Math.Max(dt, 1E-06f);
		float num2 = 0f;
		if (worldNow == null)
		{
			worldNow = new SbV3[N];
		}
		SbV3[] array = worldNow;
		for (int i = 0; i < N; i++)
		{
			float num3 = 0f;
			float num4 = 0f;
			float num5 = 0f;
			float num6 = 0f;
			float num7 = 0f;
			float num8 = 0f;
			float num9 = 0f;
			float num10 = 0f;
			float num11 = 0f;
			float num12 = 0f;
			float num13 = 0f;
			float num14 = 0f;
			for (int j = 0; j < 4; j++)
			{
				float num15 = NodeBoneWeights[i * 4 + j];
				if (!(num15 <= 0f))
				{
					int num16 = NodeBones[i * 4 + j] * 12;
					num3 += skin[num16] * num15;
					num4 += skin[num16 + 1] * num15;
					num5 += skin[num16 + 2] * num15;
					num6 += skin[num16 + 3] * num15;
					num7 += skin[num16 + 4] * num15;
					num8 += skin[num16 + 5] * num15;
					num9 += skin[num16 + 6] * num15;
					num10 += skin[num16 + 7] * num15;
					num11 += skin[num16 + 8] * num15;
					num12 += skin[num16 + 9] * num15;
					num13 += skin[num16 + 10] * num15;
					num14 += skin[num16 + 11] * num15;
				}
			}
			SbV3 sbV = Rest[i];
			array[i] = new SbV3(num3 * sbV.x + num4 * sbV.y + num5 * sbV.z + num6, num7 * sbV.x + num8 * sbV.y + num9 * sbV.z + num10, num11 * sbV.x + num12 * sbV.y + num13 * sbV.z + num14);
			int numF = i * 9;
			fwd[numF] = num3;
			fwd[numF + 1] = num4;
			fwd[numF + 2] = num5;
			fwd[numF + 3] = num7;
			fwd[numF + 4] = num8;
			fwd[numF + 5] = num9;
			fwd[numF + 6] = num11;
			fwd[numF + 7] = num12;
			fwd[numF + 8] = num13;
			float num17 = num8 * num13 - num9 * num12;
			float num18 = num5 * num12 - num4 * num13;
			float num19 = num4 * num9 - num5 * num8;
			float num20 = num3 * num17 + num7 * num18 + num11 * num19;
			if (Math.Abs(num20) < 1E-12f)
			{
				num20 = 1E-12f;
			}
			float num21 = 1f / num20;
			int num22 = i * 9;
			linear[num22] = num17 * num21;
			linear[num22 + 1] = num18 * num21;
			linear[num22 + 2] = num19 * num21;
			linear[num22 + 3] = (num9 * num11 - num7 * num13) * num21;
			linear[num22 + 4] = (num3 * num13 - num5 * num11) * num21;
			linear[num22 + 5] = (num5 * num7 - num3 * num9) * num21;
			linear[num22 + 6] = (num7 * num12 - num8 * num11) * num21;
			linear[num22 + 7] = (num4 * num11 - num3 * num12) * num21;
			linear[num22 + 8] = (num3 * num8 - num4 * num7) * num21;
			if (history)
			{
				num2 = Math.Max(num2, (float)Math.Sqrt((array[i] - worldPrev[i]).Sqr));
			}
		}
		if (num2 > num)
		{
			flag = true;
		}
		float num23 = 9.80665f * unitsPerMeter;
		float num24 = (float)Math.Sqrt(gravityWorld.Sqr);
		SbV3 sbV2 = ((num24 > 1E-06f) ? (gravityWorld * (num23 / num24)) : default(SbV3));
		double num25 = 0.0;
		int num26 = 0;
		// The drive is the body's acceleration read off the skin matrices by
		// finite differences, so it carries everything that is not smooth in
		// them: an animation's keyframe kinks, a frame that ran long. It is
		// smoothed over DriveTauV / DriveTauA, a 60 fps frame and a frame and
		// a half, whatever the frame rate, so the flesh moves alike at 60 and
		// 141 fps and in a recording at any rate (a recorder's frames are
		// even, SbClock). Live below 60 fps the smoothing is at least
		// DriveFramesV / DriveFramesA frames of the rate in use: uneven slow
		// frames show the body's acceleration no finer than that, and raw at
		// 25 fps the lattice shakes by a centimetre from one frame to the
		// next.
		bool evenFrames = SbClock.Capturing;
		float tauV = (evenFrames ? DriveTauV : Math.Max(DriveTauV, DriveFramesV * dt));
		float tauA = (evenFrames ? DriveTauA : Math.Max(DriveTauA, DriveFramesA * dt));
		// The first frame after the history was dropped (a jump, a pause, a
		// reset) takes the body's speed as it is: the body did not start from
		// rest there, and a speed built up from zero would kick the flesh by
		// the body's whole speed at every loop seam and every resume.
		bool seed = driveSeed && !flag;
		driveSeed = flag;
		float num27 = (flag ? 1f : (1f - (float)Math.Exp((0f - dt) / tauV)));
		float num28 = (flag ? 1f : (1f - (float)Math.Exp((0f - dt) / tauA)));
		SbV3 sbV3 = GroundSupport(array, sbV2, num23, dt, flag, num27, num28);
		// The middle layer has the outer layer's bones and weights (the
		// constructor copies them) and its filter rate, so its transform and
		// all that is read off it alone - the load, the gravity direction -
		// and its filter coefficients are the outer node's, the one JA
		// further out: copied instead of computed again. The outer layer goes
		// first for it (layers 0, 2, 1); every node's own state is its own,
		// and the outer layer's sums still run over it in ascending order.
		bool midCopies = L == 3 && ML == 1;
		if (midCopies && (lpExpCol == null || lpExpCol.Length != JA))
		{
			lpExpCol = new float[JA];
			lpCosCol = new float[JA];
			lpSinCol = new float[JA];
		}
		float rootZeta = (float)Math.Sqrt(1f - SmoothZeta * SmoothZeta);
		for (int pass = 0; pass < N; pass++)
		{
			int k = pass;
			if (midCopies && pass >= JA)
			{
				k = ((pass < 2 * JA) ? (pass + JA) : (pass - JA));
			}
			bool mid = midCopies && k < 2 * JA && k >= JA;
			SbV3 v = default(SbV3);
			if (!flag)
			{
				SbV3 sbV4 = (array[k] - worldPrev[k]) / dt;
				velPose[k] = sbV4;
				if (seed)
				{
					velFiltered[k] = sbV4;
				}
				else
				{
					SbV3 sbV5 = velFiltered[k] + (sbV4 - velFiltered[k]) * num27;
					SbV3 sbV6 = (sbV5 - velFiltered[k]) / dt;
					accFiltered[k] += (sbV6 - accFiltered[k]) * num28;
					velFiltered[k] = sbV5;
				}
				v = accFiltered[k] + sbV3 + impactNow * impactArr[k];
			}
			else
			{
				velFiltered[k] = default(SbV3);
				velPose[k] = default(SbV3);
				accFiltered[k] = default(SbV3);
			}
			worldPrev[k] = array[k];
			int num29 = k * 9;
			accel[k] = Mul(num29, v);
			if (lpW[k] > 0f)
			{
				if (flag)
				{
					accLP2[k] = accel[k];
					accLP1[k] = default(SbV3);
				}
				else
				{
					float num30 = lpRate[k];
					float num31 = SmoothZeta * num30;
					float num32 = num30 * rootZeta;
					float num33, num34, num35;
					if (mid)
					{
						int col = k - JA;
						num33 = lpExpCol[col];
						num34 = lpCosCol[col];
						num35 = lpSinCol[col];
					}
					else
					{
						num33 = (float)Math.Exp((0f - num31) * dt);
						num34 = (float)Math.Cos(num32 * dt);
						num35 = (float)Math.Sin(num32 * dt);
						if (midCopies && k >= 2 * JA)
						{
							int col = k - 2 * JA;
							lpExpCol[col] = num33;
							lpCosCol[col] = num34;
							lpSinCol[col] = num35;
						}
					}
					SbV3 sbV7 = accLP2[k] - accel[k];
					SbV3 sbV8 = (accLP1[k] + sbV7 * num31) * (1f / num32);
					accLP2[k] = accel[k] + (sbV7 * num34 + sbV8 * num35) * num33;
					accLP1[k] = ((sbV7 * (0f - num31) + sbV8 * num32) * num34 + (sbV8 * (0f - num31) - sbV7 * num32) * num35) * num33;
				}
			}
			if (mid)
			{
				load[k] = load[k + JA];
				gravityDir[k] = gravityDir[k + JA];
				continue;
			}
			SbV3 sbV9 = Mul(num29, sbV2);
			float val = (float)Math.Pow(Math.Abs(1.0 / (double)(linear[num29] * (linear[num29 + 4] * linear[num29 + 8] - linear[num29 + 5] * linear[num29 + 7]) - linear[num29 + 1] * (linear[num29 + 3] * linear[num29 + 8] - linear[num29 + 5] * linear[num29 + 6]) + linear[num29 + 2] * (linear[num29 + 3] * linear[num29 + 7] - linear[num29 + 4] * linear[num29 + 6]))), 1.0 / 3.0);
			load[k] = sbV9 - new SbV3(0f, (0f - num23) / Math.Max(1E-06f, val), 0f);
			float num36 = (float)Math.Sqrt(sbV9.Sqr);
			gravityDir[k] = ((num36 > 1E-09f) ? (sbV9 / num36) : default(SbV3));
			if (k >= (L - 1) * JA && invMass[k] > 0f)
			{
				num25 += (double)v.Sqr;
				num26++;
			}
		}
		history = true;
		if (flag)
		{
			// A jump of the body (a timeline loop, a pose set, a hitch over
			// 0.25 s): the flesh keeps its displacement - it is in the bone's
			// own frame and still right - and only the motion history is
			// dropped (above). A reset of the lattice would snap every part
			// to its rest shape and re-sag it over ten frames at every loop.
			Wake();
		}
		LastIntensity = ((num26 > 0) ? ((float)Math.Sqrt(num25 / (double)num26) / unitsPerMeter) : 0f);
		UpdateActivity(LastIntensity, flag ? 0f : dt);
	}

	private SbV3 GroundSupport(SbV3[] world, SbV3 gWorld, float gMag, float dt, bool reset, float bv, float ba)
	{
		if (Support <= 0f)
		{
			return default(SbV3);
		}
		SbV3 sbV = default(SbV3);
		int num = 0;
		for (int i = 0; i < N; i++)
		{
			if (SCoord[i] <= SectionS[1] + 0.0001f)
			{
				sbV += world[i];
				num++;
			}
		}
		sbV /= (float)Math.Max(1, num);
		if (reset || !comHistory)
		{
			comPrev = sbV;
			comVel = (comAcc = (impactNow = default(SbV3)));
			comHistory = true;
			supportMean = (forceMean = gMag);
			lightTime = 0f;
			impactAge = -1f;
			supportHold = SupportHold;
			return default(SbV3);
		}
		SbV3 sbV2 = comVel + ((sbV - comPrev) / dt - comVel) * bv;
		comPrev = sbV;
		comAcc += ((sbV2 - comVel) / dt - comAcc) * ba;
		comVel = sbV2;
		if (supportHold > 0f)
		{
			supportHold -= dt;
			supportMean = (forceMean = gMag);
			impactNow = default(SbV3);
			return default(SbV3);
		}
		float num2 = (float)Math.Sqrt(gWorld.Sqr);
		if (num2 < 1E-06f)
		{
			return default(SbV3);
		}
		SbV3 sbV3 = gWorld * (-1f / num2);
		float num3 = gMag + SbV3.Dot(comAcc, sbV3);
		float num4 = Math.Max(0f, num3);
		if (num3 < LightLevel * gMag)
		{
			lightTime += dt;
		}
		else if (num3 > LandLevel * gMag)
		{
			if (lightTime >= LightTime && sinceLanding >= StepMin && ImpactGain > 0f)
			{
				// No more than the fall itself could have given (g x its time).
				impactSize = ImpactGain * Math.Min(Math.Max(0f, 0f - SbV3.Dot(comVel, sbV3)), gMag * lightTime);
				impactAge = 0f;
				sinceLanding = 0f;
			}
			lightTime = 0f;
		}
		sinceLanding += dt;
		impactNow = HalfSine(ref impactAge, impactSize, dt, sbV3);
		float num5 = 1f - (float)Math.Exp((0f - dt) / SupportAverage);
		if (supportMean < 0f)
		{
			supportMean = num4;
			forceMean = num3;
		}
		else
		{
			supportMean += (num4 - supportMean) * num5;
			forceMean += (num3 - forceMean) * num5;
		}
		float num6 = num4 * ((supportMean > 1E-06f) ? (Math.Max(0f, forceMean) / supportMean) : 1f);
		return sbV3 * ((num6 - num3) * Support);
	}

	private static SbV3 HalfSine(ref float age, float size, float dt, SbV3 up)
	{
		if (age < 0f)
		{
			return default(SbV3);
		}
		float num = Math.Min(age, ImpactTime);
		float num2 = Math.Min(age + dt, ImpactTime);
		SbV3 result = up * (size * 0.5f * (float)(Math.Cos(Math.PI * (double)num / (double)ImpactTime) - Math.Cos(Math.PI * (double)num2 / (double)ImpactTime)) / dt);
		age += dt;
		if (age >= ImpactTime)
		{
			age = -1f;
		}
		return result;
	}

	private SbV3 Mul(int q, SbV3 v)
	{
		return new SbV3(linear[q] * v.x + linear[q + 1] * v.y + linear[q + 2] * v.z, linear[q + 3] * v.x + linear[q + 4] * v.y + linear[q + 5] * v.z, linear[q + 6] * v.x + linear[q + 7] * v.y + linear[q + 8] * v.z);
	}

	internal void Reset()
	{
		Wake();
		for (int i = 0; i < N; i++)
		{
			U[i] = (Velocity[i] = (relax[i] = default(SbV3)));
			kneeMean[i] = default(SbV3);
		}
		if (old != null)
		{
			Array.Clear(old, 0, old.Length);
		}
		stepAhead = 0f;
		showMix = 1f;
		kneeFresh = 0f;
		Array.Clear(edgeRelax, 0, edgeRelax.Length);
		if (skinMs != null)
		{
			Array.Clear(skinMs, 0, skinMs.Length);
		}
		if (bendU != null)
		{
			Array.Clear(bendU, 0, N);
			Array.Clear(bendV, 0, N);
			Array.Clear(bendMark, 0, N);
			Array.Clear(bendHoldT, 0, N);
			bendAny = false;
		}
		if (gripU != null)
		{
			Array.Clear(gripU, 0, N);
			Array.Clear(gripAcc, 0, N);
			Array.Clear(gripMark, 0, N);
			gripMarked = false;
			gripAny = false;
		}
		SkinBendOn = false;
		if (touchNode != null)
		{
			Array.Clear(touchNode, 0, touchNode.Length);
		}
		SkinTouchOn = false;
		// The next frame starts the motion history anew (velocities and the
		// drive from this frame's skin, not from one before the reset), and
		// the softness and edge locks from the rest shape.
		history = false;
		comHistory = false;
		if (axisSoft != null)
		{
			Array.Clear(axisSoft, 0, axisSoft.Length);
		}
		Array.Clear(edgeLock, 0, edgeLock.Length);
	}

	private SbV3 buttShare = new SbV3(1f, 1f, 1f);

	private SbV3 thighShare = new SbV3(1f, 1f, 1f);

	private static float DirShare(float slider)
	{
		return Smooth(0f, 50f, slider);
	}

	/// <summary>Mean square of each skin vertex's motion before the skin
	/// ceiling - its swing envelope (see ComputeSkin).</summary>
	private float[] skinMs;

	/// <summary>The outer layer's displacement as the skin reads it, after
	/// ShapePasses of smoothing over the lattice (SkinField).</summary>
	private SbV3[] skinU;

	private SbV3[] skinU2;

	/// <summary>Each smoothing pass moves a node this far towards the mean
	/// of its four neighbours on the lattice (the rings above and below, the
	/// nodes either side).</summary>
	internal static float ShapeSmooth = 0.5f;

	internal static int ShapePasses = 2;

	/// <summary>RoundField: how many more times the field is smoothed where
	/// it is bent, and the bend it starts at and acts in full from - how
	/// far an outer node stands off the middle of its two neighbours (round
	/// the ring, and along the limb), as a share of its rest spacing (the
	/// mean of its two sides), measured as the skin shows it
	/// (ShownScale).</summary>
	internal static int RoundPasses = 24;

	internal static float RoundFrom = 0.06f;

	internal static float RoundFull = 0.18f;

	/// <summary>RoundField leaves a node a touch drives its dent.</summary>
	internal static bool RoundKeepsTouch = true;

	/// <summary>RoundField's last frame, for the self-test (latround): the
	/// bends over RoundFrom at its first pass (a node counts once round its
	/// ring and once along the limb), the most bent (as a share of the rest
	/// spacing, as the skin shows it) and the passes run.</summary>
	private int roundPairs;

	private float roundWidest;

	private int roundRan;

	/// <summary>Self-test latround: what RoundField measures by and what it
	/// did last frame.</summary>
	internal string RoundReport()
	{
		System.Globalization.CultureInfo ci = System.Globalization.CultureInfo.InvariantCulture;
		int first = (L - 1) * JA;
		int touched = 0;
		if (touchNode != null && touchNode.Length == N)
		{
			for (int k = first; k < N; k++)
			{
				if (touchNode[k] > 0f)
				{
					touched++;
				}
			}
		}
		float shown = ShownScale();
		return "skin shows " + shown.ToString("F2", ci) + " of a node's move | outer nodes " + JA + ", a touch drives " + touched + " | last frame: bends over " + RoundFrom.ToString("F2", ci) + " at the first pass " + roundPairs + ", most " + (roundWidest * shown).ToString("F2", ci) + ", passes " + roundRan + " of " + RoundPasses;
	}


	/// <summary>Per outer node: one over its rest distance to the next node
	/// of its ring, and to its node in the ring above (0: none).</summary>
	private float[] roundInvA;

	private float[] roundInvJ;

	private float shownScale;

	/// <summary>How much of a node's displacement the skin shows at most:
	/// the largest skin scale with the part's gain (ComputeSkin), measured
	/// once per build (0 = not yet). RoundField measures the strain by
	/// it.</summary>
	private float ShownScale()
	{
		if (shownScale > 0f)
		{
			return shownScale;
		}
		float[] part = (!ArmMode && Segment == 0) ? SkinButtShare() : null;
		float top = 0f;
		int n = Math.Min(SkinScale.Length, SkinVertex.Length);
		for (int i = 0; i < n; i++)
		{
			float sc = SkinScale[i];
			if (part != null && i < part.Length)
			{
				float b = part[i];
				sc *= SbStyle.ThighGain + (1f - SbStyle.ThighGain) * b;
			}
			if (sc > top)
			{
				top = sc;
			}
		}
		shownScale = Math.Max(1E-06f, top);
		return shownScale;
	}

	/// <summary>
	/// Keeps the drawn shape round where a swing ripples the lattice's
	/// outer layer. A strong swing can throw one node against its
	/// neighbours by most of their spacing; the body's mesh is as coarse as
	/// the lattice, and drawn one to one the skin round such a node stands
	/// up as a ridge with flat sides, or sinks as a notch. Past ShapePasses,
	/// each outer node that stands off the middle of its two neighbours -
	/// round the ring, and along the limb between the rings below and above
	/// - by more than RoundFrom of their rest spacing is drawn towards that
	/// middle, in full from RoundFull, for RoundPasses passes at most. The
	/// bend between neighbours is what it measures, not their difference:
	/// a section that shifts, the soft side that bulges while the firm side
	/// stays, a swell that rises along the limb - all of them part
	/// neighbouring nodes, but bend them hardly at all, and they stay as
	/// the lattice made them. Measured by the difference, the bulge itself
	/// would be smoothed out into a shift of the whole section - less
	/// motion, and a limb that reads as bent. Nothing taken is given back. A field
	/// under RoundFrom everywhere is returned as it is. A node a touch
	/// drives (touchNode) keeps its dent.
	/// </summary>
	private SbV3[] RoundField(SbV3[] dst, SbV3[] tmp, int first)
	{
		roundPairs = 0;
		roundWidest = 0f;
		roundRan = 0;
		if (RoundPasses <= 0 || !(RoundFull > RoundFrom))
		{
			return dst;
		}
		float shown = ShownScale();
		if (!(shown > 0f))
		{
			return dst;
		}
		if (roundInvA == null)
		{
			float[] ia = new float[JA];
			float[] ij = new float[JA];
			for (int j = 0; j < J; j++)
			{
				for (int a = 0; a < A; a++)
				{
					int k = j * A + a;
					SbV3 p = Rest[first + k];
					float la = RestSpan(Rest[first + j * A + (a + A - 1) % A], p) + RestSpan(Rest[first + j * A + (a + 1) % A], p);
					ia[k] = (la > 1E-09f) ? (2f / la) : 0f;
					if (j > 0 && j + 1 < J)
					{
						float lj = RestSpan(Rest[first + k - A], p) + RestSpan(Rest[first + k + A], p);
						ij[k] = (lj > 1E-09f) ? (2f / lj) : 0f;
					}
				}
			}
			roundInvJ = ij;
			roundInvA = ia;
		}
		float from = RoundFrom / shown;
		float span = (RoundFull - RoundFrom) / shown;
		float step = ShapeSmooth * 0.5f;
		float[] touch = (RoundKeepsTouch && touchNode != null && touchNode.Length == N) ? touchNode : null;
		int pairs = 0;
		int ran = 0;
		float widest = 0f;
		for (int pass = 0; pass < RoundPasses; pass++)
		{
			Array.Copy(dst, first, tmp, first, JA);
			int moved = 0;
			float most = 0f;
			for (int j = 0; j < J; j++)
			{
				for (int a = 0; a < A; a++)
				{
					int k = j * A + a;
					int i = first + k;
					float e = RoundBend(dst, tmp, i, first + j * A + (a + A - 1) % A, first + j * A + (a + 1) % A, roundInvA[k], from, span, step, touch);
					if (e > 0f)
					{
						moved++;
						most = Math.Max(most, e);
					}
					if (j > 0 && j + 1 < J)
					{
						e = RoundBend(dst, tmp, i, i - A, i + A, roundInvJ[k], from, span, step, touch);
						if (e > 0f)
						{
							moved++;
							most = Math.Max(most, e);
						}
					}
				}
			}
			if (pass == 0)
			{
				pairs = moved;
				widest = most;
			}
			if (moved == 0)
			{
				break;
			}
			ran++;
			for (int k = first; k < N; k++)
			{
				if (invMass[k] == 0f)
				{
					tmp[k] = default(SbV3);
				}
			}
			SbV3[] t = dst;
			dst = tmp;
			tmp = t;
		}
		roundPairs = pairs;
		roundWidest = widest;
		roundRan = ran;
		return dst;
	}


	/// <summary>The distance of two rest positions (RoundField's
	/// spacing).</summary>
	private static float RestSpan(SbV3 a, SbV3 b)
	{
		float dx = a.x - b.x;
		float dy = a.y - b.y;
		float dz = a.z - b.z;
		return (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);
	}

	/// <summary>One node of RoundField against its two neighbours on a line
	/// (round the ring, or along the limb): how far it stands off their
	/// middle (src), as a share of its rest spacing, and the share of that
	/// it is drawn back by (into dst). Returns that share of the spacing;
	/// 0: under the bend it starts at, or a touch holds one of the
	/// three.</summary>
	private static float RoundBend(SbV3[] src, SbV3[] dst, int i, int prev, int next, float inv, float from, float span, float step, float[] touch)
	{
		float dx = (src[prev].x + src[next].x) * 0.5f - src[i].x;
		float dy = (src[prev].y + src[next].y) * 0.5f - src[i].y;
		float dz = (src[prev].z + src[next].z) * 0.5f - src[i].z;
		float e = (float)Math.Sqrt(dx * dx + dy * dy + dz * dz) * inv;
		if (e <= from)
		{
			return 0f;
		}
		float t = (e - from) / span;
		float h = (t >= 1f) ? 1f : (t * t * (3f - 2f * t));
		if (touch != null)
		{
			h *= 1f - Math.Min(1f, Math.Max(touch[i], Math.Max(touch[prev], touch[next])));
		}
		if (h <= 0f)
		{
			return 0f;
		}
		h *= step;
		dst[i].x += dx * h;
		dst[i].y += dy * h;
		dst[i].z += dz * h;
		return e;
	}

	/// <summary>
	/// The displacement field the skin is drawn from: the outer layer, read
	/// at the frame's time between the last two substep states (showMix, see
	/// Step) and smoothed ShapePasses times over the lattice. The solve
	/// itself is not touched. Under a hard motion neighbouring nodes disagree for a few
	/// substeps - one ring stopped by its room, the next still moving, the
	/// volume pushing a third - and the skin, read straight off the nodes,
	/// showed every such step as a corner and every pop as a flicker; the
	/// thigh went angular. The still rings stay still (they are the mean's
	/// anchor), so the fade into a joint is a round shoulder. Where a strong
	/// swing still strains the layer the field is smoothed on (RoundField).
	/// </summary>
	private SbV3[] SkinField()
	{
		int first = (L - 1) * JA;
		if (skinU == null || skinU.Length != N)
		{
			skinU = new SbV3[N];
			skinU2 = new SbV3[N];
		}
		SbV3[] src = U;
		SbV3[] dst = skinU;
		float mix = showMix;
		if (mix >= 1f || old == null)
		{
			Array.Copy(src, first, dst, first, JA);
		}
		else
		{
			for (int k = first; k < N; k++)
			{
				dst[k] = old[k] + (src[k] - old[k]) * mix;
			}
		}
		if (ShapePasses <= 0 || ShapeSmooth <= 0f)
		{
			return dst;
		}
		SbV3[] tmp = skinU2;
		float w = ShapeSmooth;
		for (int pass = 0; pass < ShapePasses; pass++)
		{
			for (int j = 0; j < J; j++)
			{
				for (int a = 0; a < A; a++)
				{
					int i = first + j * A + a;
					if (invMass[i] == 0f)
					{
						tmp[i] = default(SbV3);
						continue;
					}
					SbV3 sum = dst[first + j * A + (a + 1) % A] + dst[first + j * A + (a + A - 1) % A];
					int n = 2;
					if (j > 0)
					{
						sum += dst[i - A];
						n++;
					}
					if (j + 1 < J)
					{
						sum += dst[i + A];
						n++;
					}
					tmp[i] = dst[i] * (1f - w) + sum * (w / (float)n);
				}
			}
			SbV3[] t = dst;
			dst = tmp;
			tmp = t;
		}
		return RoundField(dst, tmp, first);
	}

	private const float SkinReachTau = 0.5f;

	private const float SkinReachSpike = 3f;

	internal void UpdateActivity(float intensity, float dt)
	{
		float num = ((intensity > Activity) ? 0.03f : ToneRelease);
		Activity += (intensity - Activity) * (1f - (float)Math.Exp((0f - dt) / num));
		float num2 = Activity / ToneRef;
		Tone = 1f + toneWeightMuscle * num2 * num2 / (1f + num2 * num2);
		float num3 = ((intensity > Effort) ? BraceAttack : BraceRelease);
		Effort += (intensity - Effort) * (1f - (float)Math.Exp((0f - dt) / num3));
		Bracing = Smooth(BraceStart, BraceFull, Effort);
	}

	private static bool SameValues(float[] a, float[] b)
	{
		for (int i = 0; i < a.Length; i++)
		{
			if (a[i] != b[i])
			{
				return false;
			}
		}
		return true;
	}

	private void PrepareLinearVolume()
	{
		hexG = new SbV3[hex.Length];
		SbV3[] array = new SbV3[8];
		for (int i = 0; i < hexRest.Length; i++)
		{
			int num = i * 8;
			SbV3[] array2 = hexP;
			for (int j = 0; j < 8; j++)
			{
				int num2 = hex[num + j];
				array2[j] = ((num2 < 0) ? CoreRest[-1 - num2] : Rest[num2]);
				array[j] = default(SbV3);
			}
			Tet(array2, 0, 1, 2, 6, array);
			Tet(array2, 0, 2, 3, 6, array);
			Tet(array2, 0, 3, 7, 6, array);
			Tet(array2, 0, 7, 4, 6, array);
			Tet(array2, 0, 4, 5, 6, array);
			Tet(array2, 0, 5, 1, 6, array);
			for (int k = 0; k < 8; k++)
			{
				hexG[num + k] = array[k];
			}
		}
	}

	private void PrepareCompliance()
	{
		if (hexG == null)
		{
			PrepareLinearVolume();
		}
		if (hexDen == null)
		{
			hexDen = new float[hexRest.Length];
			edgeCompliance = new float[edgeA.Length];
			supportComplianceN = new float[N];
		}
		for (int i = 0; i < hexRest.Length; i++)
		{
			float num = 0f;
			int num2 = i * 8;
			for (int j = 0; j < 8; j++)
			{
				int num3 = hex[num2 + j];
				if (num3 >= 0)
				{
					num += invMass[num3] * hexG[num2 + j].Sqr;
				}
			}
			hexDen[i] = num;
		}
		for (int k = 0; k < edgeA.Length; k++)
		{
			float num4 = 0.5f * (kMember[edgeA[k]] + kMember[edgeB[k]]) * edgeK[k];
			edgeCompliance[k] = ((num4 > 0f) ? (1f / num4) : float.MaxValue);
		}
		for (int l = 0; l < N; l++)
		{
			supportComplianceN[l] = 1f / kN[l];
		}
	}

	/// <summary>No substep longer than this, whatever the lattice rate: a
	/// substep of 50-60 ms would jolt the flesh (a quarter of a 5 Hz swing
	/// in one implicit step).</summary>
	internal static float MaxSubstep = 0.025f;

	/// <summary>The axis spring's softness (1 / its hardening) for node n at
	/// the relative displacement (sx, sy, sz): the room knee and the preload
	/// along gravity (uLim, preload, PreloadFloor, KneeSharp) - in full on
	/// the node's slow part, softer on the swing around it (KneeSwing) - the
	/// ceiling (|u| / cap)^8 (CeilStiff) on the whole displacement, and the
	/// tone of its layer.</summary>
	private float Softness(int n, float sx, float sy, float sz, float toneN)
	{
		float s2 = sx * sx + sy * sy + sz * sz;
		float sLim = uLim[n];
		float sCap = ((cap[n] > 0f) ? (s2 / (cap[n] * cap[n])) : 0f);
		float sCap4 = sCap * sCap * sCap * sCap;
		float r = kneeRoot + (1f - kneeRoot) * TouchOf(n);
		SbV3 km = kneeMean[n];
		float kx = km.x + (sx - km.x) * r;
		float ky = km.y + (sy - km.y) * r;
		float kz = km.z + (sz - km.z) * r;
		float k2 = kx * kx + ky * ky + kz * kz;
		float sG = kx * gravityDir[n].x + ky * gravityDir[n].y + kz * gravityDir[n].z;
		float sPre = Math.Max(PreloadFloor, (k2 + 2f * preload[n] * sLim * sG) / (sLim * sLim));
		float sKnee = ((sPre < 0f) ? (1f + sPre) : (1f + (1f - KneeSharp) * sPre + KneeSharp * sPre * sPre));
		return 1f / (sKnee * (1f + CeilStiff * sCap4) * toneN);
	}

	/// <summary>How much a body touches node n now (touchNode: 1 touched,
	/// 0.5 beside a touched node, fading over TouchHoldTau; 0
	/// untouched).</summary>
	private float TouchOf(int n)
	{
		float[] t = touchNode;
		return (t != null && n < t.Length) ? Math.Min(1f, t[n]) : 0f;
	}

	/// <summary>The past-the-room damping's units for a swing that
	/// stiffens its spring hard times: the root of hard over WallFree, less
	/// 1 - 0 up to WallFree, at most WallMax.</summary>
	private static float WallShare(float hard)
	{
		if (!(hard > WallFree))
		{
			return 0f;
		}
		return Math.Min(WallMax, (float)Math.Sqrt(hard / WallFree) - 1f);
	}

	/// <summary>The large-motion damping's measure for node n at the
	/// relative displacement (x, y, z), r in r / (1 + r): the slow part
	/// (kneeMean) over largeRef and the swing around it over LargeSwingRoom
	/// rooms; a node a body touches by its whole displacement over
	/// largeRef.</summary>
	private float LargeShare(int n, float x, float y, float z)
	{
		float whole = (x * x + y * y + z * z) * largeInvRef2[n];
		SbV3 km = kneeMean[n];
		float dx = x - km.x;
		float dy = y - km.y;
		float dz = z - km.z;
		float split = (km.x * km.x + km.y * km.y + km.z * km.z) * largeInvRef2[n] + (dx * dx + dy * dy + dz * dz) * largeSwingInv2[n];
		return split + (whole - split) * TouchOf(n);
	}

	internal void Step(float dt)
	{
		if (!(dt > 0f))
		{
			return;
		}
		if (hexDen == null)
		{
			PrepareCompliance();
		}
		if (axisSoft == null || axisSoft.Length != N)
		{
			axisSoft = new float[N];
		}
		// Past the longest frame followed (a hitch) the rest is let go.
		dt = Math.Min(dt, SbClock.Longest);
		// The substep has one fixed length, whatever the frame took: the frame
		// time only says how many substeps are due, and every one is run. The
		// last one runs up to a substep past the frame's time (stepAhead) and
		// the skin is read between the last two substep states at the frame's
		// own time (showMix), so the flesh moves as smoothly as the frames do
		// and on time; the same substeps at any frame rate give the same
		// motion, live as in a recording. The length is the lattice rate's
		// (never above MaxSubstep) and stays the same through any motion:
		// the resting shape depends a little on the substep (the passes are
		// cut off, not converged), so a length that changed from frame to
		// frame showed as a tremble of the thin parts.
		float rate = Math.Max(1f, SbPerfTune.LatticeRate(SimulationHz));
		float num = Math.Min(1f / rate, MaxSubstep);
		LastSub = num;
		float behind = dt - stepAhead;
		if (!(behind > 0f))
		{
			stepAhead = -behind;
			Steps = 0;
			showMix = ((shownSub > 0f) ? Math.Max(0f, Math.Min(1f, 1f - stepAhead / shownSub)) : 1f);
			return;
		}
		Steps = Math.Max(1, (int)Math.Ceiling(behind / num - 0.0001f));
		stepAhead = (float)Steps * num - behind;
		shownSub = num;
		showMix = Math.Max(0f, Math.Min(1f, 1f - stepAhead / num));
		int passes = SbPerfTune.LatticePasses(Iterations);
		float num2 = 1f / (num * num);
		float lockBlend = LockBlend;
		float tone = Tone;
		float num3 = 1f + (Tone - 1f) * (toneWeightFat / Math.Max(0.001f, toneWeightMuscle));
		int num4 = ML * JA;
		SbV3[] u = U;
		SbV3[] velocity = Velocity;
		float[] array = invMass;
		float num5 = 1f - (float)Math.Exp((0f - (float)Steps * num) / Math.Max(0.001f, RelaxTime));
		kneeRoot = (float)Math.Sqrt(Math.Max(0f, Math.Min(1f, KneeSwing)));
		float kneeStepAlpha = 1f - (float)Math.Exp((0f - num) / Math.Max(0.001f, KneeMeanTau));
		if (num != factorStep || factorVersion != materialVersion)
		{
			factorStep = num;
			factorVersion = materialVersion;
			for (int i = 0; i < N; i++)
			{
				dampFactor[i] = (float)Math.Exp((0f - damp[i]) * num);
				largeStep[i] = largeGain[i] * num;
				wallStep[i] = wallGain[i] * num;
			}
			for (int j = 0; j < edgeA.Length; j++)
			{
				frictionFactor[j] = 1f - (float)Math.Exp((0f - edgeFriction[j]) * num);
			}
		}
		float[] array2 = axis;
		float[] array3 = axisCompliance;
		float[] array4 = lambdaAxis;
		SbV3[] array5 = relax;
		SbV3[] array6 = edgeRelax;
		bool wave = Wave != null && WaveNode >= 0 && WaveNode < N && WaveLeft > 0;
		float reachFree = ReachFree * Length;
		float reachFree2 = reachFree * reachFree;
		float reachSpan = Math.Max(1E-06f, (ReachTop - ReachFree) * Length);
		float alongCut = 1f - Math.Min(1f, Math.Max(0f, AlongPush));
		SbV3 boneWay = AxisY;
		for (int k = 0; k < Steps; k++)
		{
			if (wave)
			{
				WaveRow("s", k);
				if (--WaveLeft <= 0)
				{
					wave = false;
				}
			}
			for (int l = 0; l < N; l++)
			{
				old[l] = u[l];
				if (array[l] == 0f)
				{
					u[l] = (velocity[l] = (array5[l] = default(SbV3)));
					continue;
				}
				float num6 = (0f - gainArr[l]) * GainScale * num;
				float num7 = (0f - gainLP[l]) * GainScale * num;
				float num8 = gravityArr[l] * GravScale * num;
				SbV3 sbV = accLP2[l];
				int pd = l * 3;
				float pushX = (accel[l].x * num6 + sbV.x * num7) * pushDir[pd];
				float pushY = (accel[l].y * num6 + sbV.y * num7) * pushDir[pd + 1];
				float pushZ = (accel[l].z * num6 + sbV.z * num7) * pushDir[pd + 2];
				// A limb's flesh takes AlongPush of the push along its bone;
				// above the knee the push along it fades sooner than across
				// it (alongShare).
				float held = 1f - (1f - alongCut * limbFlesh[l]) * alongShare[l];
				if (held > 0f)
				{
					float along = (pushX * boneWay.x + pushY * boneWay.y + pushZ * boneWay.z) * held;
					pushX -= boneWay.x * along;
					pushY -= boneWay.y * along;
					pushZ -= boneWay.z * along;
				}
				velocity[l].x += pushX + load[l].x * num8;
				velocity[l].y += pushY + load[l].y * num8;
				velocity[l].z += pushZ + load[l].z * num8;
				u[l].x += velocity[l].x * num;
				u[l].y += velocity[l].y * num;
				u[l].z += velocity[l].z * num;
				array4[l * 3] = (array4[l * 3 + 1] = (array4[l * 3 + 2] = 0f));
			}
			if (wave)
			{
				WaveRow("p", k);
			}
			Array.Clear(edgeLambda, 0, edgeLambda.Length);
			Array.Clear(hexLambda, 0, hexLambda.Length);
			for (int m = 0; m < edgeA.Length; m++)
			{
				int num9 = edgeA[m];
				int num10 = edgeB[m];
				float num11 = u[num9].x - u[num10].x;
				float num12 = u[num9].y - u[num10].y;
				float num13 = u[num9].z - u[num10].z;
				float num14 = (num11 * num11 + num12 * num12 + num13 * num13) * edgeInvRest2[m] / edgeStrainScale[m];
				float num15 = num14 * num14 * (num14 * num14);
				float num16 = edgeButt[m];
				if (num16 > 0f)
				{
					num15 += ((float)Math.Pow(num14, ButtLockExp * 0.5f) - num15) * num16;
				}
				if (SkinWall > 0f)
				{
					float num17 = num14 * edgeStrainScale[m] * EdgeStrainRef * EdgeStrainRef / (SkinWall * SkinWall);
					num17 *= num17;
					num15 += num17 * num17;
				}
				if (lockBlend < 1f)
				{
					num15 = edgeLock[m] + (num15 - edgeLock[m]) * lockBlend;
				}
				edgeAlpha[m] = edgeCompliance[m] * num2 / (1f + num15);
				edgeLock[m] = num15;
			}
			// The axis spring's softness - the room knee, the preload and the
			// ceiling (|u|/cap)^8 - is read once per substep, where the node
			// starts it, blended over the last substeps like the edges' lock
			// above (LockBlend). Read again inside every pass it changes under
			// the pass's accumulated multiplier, which assumes one softness, and
			// the passes never agree. Each node's slow part (kneeMean) is
			// brought up to date here, once a substep: the knee and the
			// large-motion damping read the swing around it (KneeSwing).
			float kneeAlpha = (kneeFresh < KneeMeanTau) ? 1f : kneeStepAlpha;
			if (kneeFresh < KneeMeanTau)
			{
				kneeFresh += num;
			}
			for (int sn = 0; sn < N; sn++)
			{
				if (array[sn] == 0f)
				{
					axisSoft[sn] = 0f;
					wallNow[sn] = 0f;
					continue;
				}
				float sx = u[sn].x;
				float sy = u[sn].y;
				float sz = u[sn].z;
				if (sn >= JA)
				{
					int sp = sn - JA;
					sx -= u[sp].x;
					sy -= u[sp].y;
					sz -= u[sp].z;
				}
				SbV3 km = kneeMean[sn];
				km.x += (sx - km.x) * kneeAlpha;
				km.y += (sy - km.y) * kneeAlpha;
				km.z += (sz - km.z) * kneeAlpha;
				kneeMean[sn] = km;
				float softNow = Softness(sn, sx, sy, sz, (sn < num4) ? tone : num3);
				axisSoft[sn] = ((lockBlend < 1f && axisSoft[sn] > 0f) ? (axisSoft[sn] + (softNow - axisSoft[sn]) * lockBlend) : softNow);
				// The damping past the room reads the swing as it stands this
				// substep (not blended like the softness the passes share: it
				// acts where the node turns, and a damping late by the blend's
				// substeps lets the first bounce go), counted from the slow
				// part: a sag or a held pose past the room adds none.
				float wx = sx - km.x;
				float wy = sy - km.y;
				float wz = sz - km.z;
				wallNow[sn] = WallShare(1f + kneeRoot * kneeRoot * (wx * wx + wy * wy + wz * wz) / (uLim[sn] * uLim[sn])) * (1f - TouchOf(sn));
			}
			for (int n = 0; n < passes; n++)
			{
				for (int num18 = 0; num18 < N; num18++)
				{
					float num19 = array[num18];
					if (num19 != 0f)
					{
						bool flag2 = num18 < JA;
						int num20 = (flag2 ? num18 : (num18 - JA));
						float num21 = (flag2 ? 0f : array[num20]);
						float num22 = u[num18].x;
						float num23 = u[num18].y;
						float num24 = u[num18].z;
						if (!flag2)
						{
							num22 -= u[num20].x;
							num23 -= u[num20].y;
							num24 -= u[num20].z;
						}
						float num33 = axisSoft[num18];
						float num34 = relaxShare[num18];
						float rx = num22;
						float ry = num23;
						float rz = num24;
						num22 -= array5[num18].x * num34;
						num23 -= array5[num18].y * num34;
						num24 -= array5[num18].z * num34;
						float num38 = num19 + num21;
						// The spring hardens with the displacement (the room knee, the
						// preload, the ceiling). Solved with the softness of where the node
						// stood, a node swinging out is held with the softer spring of its
						// smaller start and a node swinging back with the stiffer spring of
						// its larger one, and every cycle gains energy. The pass is run once
						// to see where it leaves the node, and the softness there is the one
						// used: the spring of the end, which loses a little energy a cycle.
						float px = 0f;
						float py = 0f;
						float pz = 0f;
						for (int num39 = 0; num39 < 3; num39++)
						{
							int num40 = num18 * 9 + num39 * 3;
							int num41 = num18 * 3 + num39;
							float num42 = array2[num40];
							float num43 = array2[num40 + 1];
							float num44 = array2[num40 + 2];
							float num45 = num22 * num42 + num23 * num43 + num24 * num44;
							float num46 = array3[num41] * num33 * num2;
							float num47 = (0f - num45 - num46 * array4[num41]) / (num38 + num46);
							px += num42 * num47;
							py += num43 * num47;
							pz += num44 * num47;
						}
						float softEnd = Softness(num18, rx + px * num38, ry + py * num38, rz + pz * num38, (num18 < num4) ? tone : num3);
						num33 = ((lockBlend < 1f) ? (num33 + (softEnd - num33) * lockBlend) : softEnd);
						float num35 = 0f;
						float num36 = 0f;
						float num37 = 0f;
						for (int num39 = 0; num39 < 3; num39++)
						{
							int num40 = num18 * 9 + num39 * 3;
							int num41 = num18 * 3 + num39;
							float num42 = array2[num40];
							float num43 = array2[num40 + 1];
							float num44 = array2[num40 + 2];
							float num45 = num22 * num42 + num23 * num43 + num24 * num44;
							float num46 = array3[num41] * num33 * num2;
							float num47 = (0f - num45 - num46 * array4[num41]) / (num38 + num46);
							array4[num41] += num47;
							num35 += num42 * num47;
							num36 += num43 * num47;
							num37 += num44 * num47;
						}
						u[num18].x += num35 * num19;
						u[num18].y += num36 * num19;
						u[num18].z += num37 * num19;
						if (!flag2 && num21 > 0f)
						{
							u[num20].x -= num35 * num21;
							u[num20].y -= num36 * num21;
							u[num20].z -= num37 * num21;
						}
					}
				}
				if (wave)
				{
					WaveRow("a" + n, k);
				}
				for (int num48 = 0; num48 < edgeA.Length; num48++)
				{
					int num49 = edgeA[num48];
					int num50 = edgeB[num48];
					float num51 = array[num49];
					float num52 = array[num50];
					float num53 = num51 + num52;
					if (num53 != 0f)
					{
						float num54 = edgeAlpha[num48];
						float num62 = edgeLock[num48];
						SbV3 sbV2 = edgeLambda[num48];
						float num56 = edgeRelaxShare[num48];
						float num57 = u[num49].x - u[num50].x - array6[num48].x * num56;
						float num58 = u[num49].y - u[num50].y - array6[num48].y * num56;
						float num59 = u[num49].z - u[num50].z - array6[num48].z * num56;
						float num61 = edgeCompliance[num48] * num2;
						int num60 = num48 * 3;
						float num66;
						float num67;
						float num68;
						if (dirCoupleOn)
						{
							float num63 = num61 / (edgeDir[num60] + num62);
							float num64 = num61 / (edgeDir[num60 + 1] + num62);
							float num65 = num61 / (edgeDir[num60 + 2] + num62);
							num66 = (0f - num57 - sbV2.x * num63) / (num53 + num63);
							num67 = (0f - num58 - sbV2.y * num64) / (num53 + num64);
							num68 = (0f - num59 - sbV2.z * num65) / (num53 + num65);
						}
						else
						{
							float num55 = 1f / (num53 + num54);
							num66 = (0f - num57 - sbV2.x * num54) * num55;
							num67 = (0f - num58 - sbV2.y * num54) * num55;
							num68 = (0f - num59 - sbV2.z * num54) * num55;
						}
						edgeLambda[num48] = new SbV3(sbV2.x + num66, sbV2.y + num67, sbV2.z + num68);
						u[num49].x += num66 * num51;
						u[num49].y += num67 * num51;
						u[num49].z += num68 * num51;
						u[num50].x -= num66 * num52;
						u[num50].y -= num67 * num52;
						u[num50].z -= num68 * num52;
					}
				}
				if (wave)
				{
					WaveRow("e" + n, k);
				}
				for (int num69 = 0; num69 < hexRest.Length; num69++)
				{
					float num70 = hexDen[num69];
					if (num70 < 1E-14f)
					{
						continue;
					}
					int num71 = num69 * 8;
					float num72 = 0f;
					for (int num73 = 0; num73 < 8; num73++)
					{
						int num74 = hex[num71 + num73];
						if (num74 >= 0)
						{
							SbV3 sbV3 = hexG[num71 + num73];
							num72 += sbV3.x * u[num74].x + sbV3.y * u[num74].y + sbV3.z * u[num74].z;
						}
					}
					float num75 = bulkCompliance * hexRest[num69] * num2 * supportComplianceN[hex[num71 + 4]] * hexSoft[num69];
					float num76 = (0f - num72 - num75 * hexLambda[num69]) / (num70 + num75);
					hexLambda[num69] += num76;
					for (int num77 = 0; num77 < 8; num77++)
					{
						int num78 = hex[num71 + num77];
						if (num78 >= 0)
						{
							float num79 = array[num78] * num76;
							if (num79 != 0f)
							{
								SbV3 sbV4 = hexG[num71 + num77];
								u[num78].x += sbV4.x * num79;
								u[num78].y += sbV4.y * num79;
								u[num78].z += sbV4.z * num79;
							}
						}
					}
				}
				// The pressed nodes stay out to their contact planes, the nodes
				// at rest on a body no nearer to it than they stand (ContactEnd).
				if (Held)
				{
					for (int cq = 0; cq < cCount; cq++)
					{
						int cm = cIdx[cq];
						SbV3 cn = cPlaneN[cq];
						float cs = u[cm].x * cn.x + u[cm].y * cn.y + u[cm].z * cn.z - cPlaneD[cq];
						if (cs < 0f)
						{
							u[cm].x -= cn.x * cs;
							u[cm].y -= cn.y * cs;
							u[cm].z -= cn.z * cs;
						}
					}
				}
				if (wave)
				{
					WaveRow("h" + n, k);
				}
			}
			// No node travels the limb's own length: past ReachFree of it the
			// whole displacement is bent over towards ReachTop - one to one
			// where the bend starts, never reaching the top - whatever throws
			// the node. Once a substep, on the position: a node that stays
			// past ReachFree is drawn back a little more at every substep (a
			// soft wall), and the speed read below carries both that and the
			// part of the run the bend took.
			for (int rb = 0; rb < N; rb++)
			{
				float rb2 = u[rb].Sqr;
				if (rb2 > reachFree2 && array[rb] != 0f)
				{
					float rbLen = (float)Math.Sqrt(rb2);
					float rbK = (reachFree + reachSpan * (1f - (float)Math.Exp((reachFree - rbLen) / reachSpan))) / rbLen;
					u[rb].x *= rbK;
					u[rb].y *= rbK;
					u[rb].z *= rbK;
				}
			}
			float num95 = 1f / num;
			for (int num96 = 0; num96 < N; num96++)
			{
				if (array[num96] == 0f)
				{
					velocity[num96] = default(SbV3);
				}
				else
				{
					velocity[num96] = new SbV3((u[num96].x - old[num96].x) * num95, (u[num96].y - old[num96].y) * num95, (u[num96].z - old[num96].z) * num95);
				}
			}
			if (ML > 1)
			{
				for (int num97 = 0; num97 < JA; num97++)
				{
					DampChain(num97, 0, ML, num);
				}
			}
			else
			{
				for (int num98 = 0; num98 < JA; num98++)
				{
					if (array[num98] != 0f)
					{
						float num99 = ((Bracing > 0f) ? ((float)Math.Exp((0f - damp[num98]) * num * (1f + braceK[num98] * Bracing))) : dampFactor[num98]);
						if (largeStep[num98] > 0f)
						{
							float num100 = LargeShare(num98, u[num98].x, u[num98].y, u[num98].z);
							num99 /= 1f + largeStep[num98] * num100 / (1f + num100);
						}
						num99 /= 1f + wallStep[num98] * wallNow[num98];
						velocity[num98].x *= num99;
						velocity[num98].y *= num99;
						velocity[num98].z *= num99;
					}
				}
			}
			if (L - ML > 1)
			{
				for (int num101 = 0; num101 < JA; num101++)
				{
					DampChain(num101, ML, L - ML, num);
				}
			}
			else
			{
				for (int num102 = num4; num102 < N; num102++)
				{
					if (array[num102] != 0f)
					{
						int num103 = num102 - JA;
						float num104 = u[num102].x - u[num103].x;
						float num105 = u[num102].y - u[num103].y;
						float num106 = u[num102].z - u[num103].z;
						SbV3 sbV5 = velocity[num103];
						float num107 = ((Bracing > 0f) ? ((float)Math.Exp((0f - damp[num102]) * num * (1f + braceK[num102] * Bracing))) : dampFactor[num102]);
						if (largeStep[num102] > 0f)
						{
							float num108 = LargeShare(num102, num104, num105, num106);
							num107 /= 1f + largeStep[num102] * num108 / (1f + num108);
						}
						num107 /= 1f + wallStep[num102] * wallNow[num102];
						velocity[num102] = new SbV3(sbV5.x + (velocity[num102].x - sbV5.x) * num107, sbV5.y + (velocity[num102].y - sbV5.y) * num107, sbV5.z + (velocity[num102].z - sbV5.z) * num107);
					}
				}
			}
			if (!frictionOn)
			{
				continue;
			}
			for (int num109 = 0; num109 < edgeA.Length; num109++)
			{
				int num110 = edgeA[num109];
				int num111 = edgeB[num109];
				float num112 = array[num110];
				float num113 = array[num111];
				float num114 = num112 + num113;
				if (num114 != 0f)
				{
					float num115 = frictionFactor[num109] / num114;
					float num116 = (velocity[num110].x - velocity[num111].x) * num115;
					float num117 = (velocity[num110].y - velocity[num111].y) * num115;
					float num118 = (velocity[num110].z - velocity[num111].z) * num115;
					velocity[num110].x -= num116 * num112;
					velocity[num110].y -= num117 * num112;
					velocity[num110].z -= num118 * num112;
					velocity[num111].x += num116 * num113;
					velocity[num111].y += num117 * num113;
					velocity[num111].z += num118 * num113;
				}
			}
		}
		for (int num119 = 0; num119 < N; num119++)
		{
			if (array[num119] != 0f && relaxShare[num119] != 0f)
			{
				float num120 = u[num119].x;
				float num121 = u[num119].y;
				float num122 = u[num119].z;
				if (num119 >= JA)
				{
					int num123 = num119 - JA;
					num120 -= u[num123].x;
					num121 -= u[num123].y;
					num122 -= u[num123].z;
				}
				array5[num119].x += (num120 - array5[num119].x) * num5;
				array5[num119].y += (num121 - array5[num119].y) * num5;
				array5[num119].z += (num122 - array5[num119].z) * num5;
			}
		}
		for (int num124 = 0; num124 < edgeA.Length; num124++)
		{
			if (edgeRelaxShare[num124] != 0f)
			{
				int num125 = edgeA[num124];
				int num126 = edgeB[num124];
				array6[num124].x += (u[num125].x - u[num126].x - array6[num124].x) * num5;
				array6[num124].y += (u[num125].y - u[num126].y - array6[num124].y) * num5;
				array6[num124].z += (u[num125].z - u[num126].z - array6[num124].z) * num5;
			}
		}
		float num127 = 0f;
		float num128 = 0f;
		float roomShare = 0f;
		for (int num129 = 0; num129 < N; num129++)
		{
			float uSq = u[num129].Sqr;
			num127 = Math.Max(num127, uSq);
			num128 = Math.Max(num128, velocity[num129].Sqr);
			float room = uLim[num129];
			if (room > 1E-07f && invMass[num129] > 0f)
			{
				SbV3 rel = u[num129];
				if (num129 >= JA)
				{
					rel -= u[num129 - JA];
				}
				roomShare = Math.Max(roomShare, rel.Sqr / (room * room));
			}
		}
		MaxDisplacement = (float)Math.Sqrt(num127);
		MaxSpeed = (float)Math.Sqrt(num128);
		PeakDisplacement = Math.Max(PeakDisplacement, MaxDisplacement);
		PeakRoomShare = Math.Max(PeakRoomShare, (float)Math.Sqrt(roomShare));
		if (float.IsNaN(MaxDisplacement) || float.IsInfinity(MaxDisplacement) || MaxDisplacement > Length)
		{
			Reset();
		}
	}

	private void DampChain(int k, int first, int n, float h)
	{
		SbV3[] u = U;
		SbV3[] velocity = Velocity;
		float[] array = invMass;
		SbV3 sbV = ((first == 0) ? default(SbV3) : velocity[(first - 1) * JA + k]);
		for (int i = 0; i < n; i++)
		{
			int num = (first + i) * JA + k;
			float num2 = dashC[num] * braceK[num] * Bracing;
			float num3 = dashC[num] + num2;
			if (largeStep[num] > 0f)
			{
				float num4 = u[num].x;
				float num5 = u[num].y;
				float num6 = u[num].z;
				if (num >= JA)
				{
					int num7 = num - JA;
					num4 -= u[num7].x;
					num5 -= u[num7].y;
					num6 -= u[num7].z;
				}
				float num8 = LargeShare(num, num4, num5, num6);
				num3 += largeC[num] * num8 / (1f + num8);
			}
			num3 += wallC[num] * wallNow[num];
			chainC[i] = num3 * h;
		}
		float num9 = 0f;
		float num10 = 0f;
		float num11 = 0f;
		float num12 = 0f;
		for (int j = 0; j < n; j++)
		{
			int num13 = (first + j) * JA + k;
			if (array[num13] == 0f)
			{
				num9 = (chainD[j] = 0f);
				chainR[j] = default(SbV3);
				num10 = (num11 = (num12 = 0f));
				continue;
			}
			float num14 = chainC[j];
			float num15 = ((j + 1 < n) ? chainC[j + 1] : 0f);
			float num16 = NodeMass[num13];
			float num17 = ((j == 0) ? 0f : num14);
			float num18 = 1f / (num16 + num14 + num15 - num17 * num9);
			SbV3 sbV2 = velocity[num13];
			float num19 = num16 * sbV2.x + num17 * num10;
			float num20 = num16 * sbV2.y + num17 * num11;
			float num21 = num16 * sbV2.z + num17 * num12;
			if (j == 0)
			{
				num19 += num14 * sbV.x;
				num20 += num14 * sbV.y;
				num21 += num14 * sbV.z;
			}
			num9 = num15 * num18;
			num10 = num19 * num18;
			num11 = num20 * num18;
			num12 = num21 * num18;
			chainD[j] = num9;
			chainR[j] = new SbV3(num10, num11, num12);
		}
		float num22 = 0f;
		float num23 = 0f;
		float num24 = 0f;
		for (int num25 = n - 1; num25 >= 0; num25--)
		{
			int num26 = (first + num25) * JA + k;
			if (array[num26] == 0f)
			{
				velocity[num26] = default(SbV3);
				num22 = (num23 = (num24 = 0f));
			}
			else
			{
				SbV3 sbV3 = chainR[num25];
				float num27 = chainD[num25];
				num22 = sbV3.x + num27 * num22;
				num23 = sbV3.y + num27 * num23;
				num24 = sbV3.z + num27 * num24;
				velocity[num26] = new SbV3(num22, num23, num24);
			}
		}
	}

	/// <summary>
	/// The skin ceiling (SkinLimit, zero at the still edge of the region).
	/// Where the flesh is thin - a hand's width above the knee, at the ankle,
	/// the elbow - a soft limb's swing is many times that ceiling; cut with a
	/// soft knee at the instant, the skin would sit on it and flip from one
	/// side to the other within a frame or two at every turn of an up and
	/// down motion ("the thighs crash into the boundary and shake"). Each
	/// vertex's whole swing is scaled down to
	/// SkinKnee of its ceiling by its own envelope (the mean square of its
	/// motion over SkinReachTau, one solve entering at most at SkinReachSpike
	/// times the envelope), so the motion keeps its shape and fades to
	/// nothing towards the edge instead of hitting it; the knee itself only
	/// rounds off the first beat of a stronger motion.
	/// </summary>
	internal void ComputeSkin(float[] x, float[] y, float[] z, float dt)
	{
		SbV3[] u = SkinField();
		int num = SkinVertex.Length;
		float[] part = (!ArmMode && Segment == 0) ? SkinButtShare() : null;
		if (skinMs == null || skinMs.Length != num)
		{
			skinMs = new float[num];
		}
		float alpha = (dt > 0f) ? (1f - (float)Math.Exp((0f - dt) / SkinReachTau)) : 0f;
		float[] edge = (AlongSlope > 0f) ? skinEdgeDistance : null;
		SbV3 way = AxisY;
		for (int i = 0; i < num; i++)
		{
			float num2 = 0f;
			float num3 = 0f;
			float num4 = 0f;
			int j = SkinStart[i];
			for (int num5 = SkinStart[i + 1]; j < num5; j++)
			{
				SbV3 sbV = u[SkinNode[j]];
				float num6 = SkinWeight[j];
				num2 += sbV.x * num6;
				num3 += sbV.y * num6;
				num4 += sbV.z * num6;
			}
			float num7 = SkinScale[i];
			float limit = SkinLimit[i];
			float far = ThighReach * skinLimitScale;
			SbV3 share = thighShare;
			if (part != null)
			{
				float b = part[i];
				float gain = SbStyle.ThighGain + (1f - SbStyle.ThighGain) * b;
				float ceil = SbStyle.ThighCeilGain + (1f - SbStyle.ThighCeilGain) * b;
				num7 *= gain;
				limit *= ceil * (far + (ButtReach * skinLimitScaleButt - far) * b);
				share = thighShare + (buttShare - thighShare) * b;
			}
			else
			{
				limit *= far;
			}
			num2 *= num7 * share.x;
			num3 *= num7 * share.y;
			num4 *= num7 * share.z;
			float mag2 = num2 * num2 + num3 * num3 + num4 * num4;
			float room = SkinKnee * limit;
			float ms = skinMs[i];
			float env = (float)Math.Sqrt(2f * ms);
			float reach = (env > room && env > 1E-12f) ? (room / env) : 1f;
			float spike = Math.Max(SkinReachSpike * env, room);
			ms += (Math.Min(mag2, spike * spike) - ms) * alpha;
			skinMs[i] = (float.IsNaN(ms) || float.IsInfinity(ms)) ? 0f : ms;
			num2 *= reach;
			num3 *= reach;
			num4 *= reach;
			float num8 = SkinClampScale(mag2 * reach * reach, limit);
			num2 *= num8;
			num3 *= num8;
			num4 *= num8;
			if (edge != null && edge[i] < 1E+06f)
			{
				// The slide along the spine, held softly within its room (AlongSlope).
				float slide = num2 * way.x + num3 * way.y + num4 * way.z;
				float alongRoom = AlongSlope * edge[i];
				float cut = 0f - slide;
				if (alongRoom > 1E-07f)
				{
					float q = slide / alongRoom;
					q *= q;
					cut = slide / (float)Math.Sqrt(Math.Sqrt(1.0 + (double)q * (double)q)) - slide;
				}
				num2 += way.x * cut;
				num3 += way.y * cut;
				num4 += way.z * cut;
			}
			x[i] = num2;
			y[i] = num3;
			z[i] = num4;
		}
		// The bend, laid on past the ceiling as the imprint is (Contact > Moves as a whole),
		// and kept apart (SkinBend) for the skin the next contact is measured on.
		SkinBendOn = false;
		bool bendOn = BendStep(dt);
		bool gripOn = GripStep(dt);
		if (bendOn || gripOn)
		{
			if (SkinBend == null || SkinBend.Length != num)
			{
				SkinBend = new SbV3[num];
			}
			SkinBendOn = true;
			for (int i = 0; i < num; i++)
			{
				float bx = 0f;
				float by = 0f;
				float bz = 0f;
				int j = SkinStart[i];
				for (int e = SkinStart[i + 1]; j < e; j++)
				{
					int nd = SkinNode[j];
					SbV3 b = bendOn ? bendU[nd] : default(SbV3);
					if (gripOn)
					{
						b = b + gripU[nd];
					}
					float wj = SkinWeight[j];
					bx += b.x * wj;
					by += b.y * wj;
					bz += b.z * wj;
				}
				x[i] += bx;
				y[i] += by;
				z[i] += bz;
				SkinBend[i] = new SbV3(bx, by, bz);
			}
		}
		TouchShare(dt);
		if (FoldGuard <= 0f || foldA == null)
		{
			return;
		}
		for (int k = 0; k < FoldPasses; k++)
		{
			bool flag = false;
			for (int l = 0; l < foldA.Length; l++)
			{
				int num9 = foldA[l];
				int num10 = foldB[l];
				float num11 = x[num9];
				float num12 = y[num9];
				float num13 = z[num9];
				if (num10 >= 0)
				{
					num11 -= x[num10];
					num12 -= y[num10];
					num13 -= z[num10];
				}
				float num14 = num11 * num11 + num12 * num12 + num13 * num13;
				float num15 = foldLim2[l];
				if (!(num14 <= num15))
				{
					flag = true;
					float num16 = (float)Math.Sqrt(num14);
					float num17 = (num16 - (float)Math.Sqrt(num15)) / num16;
					if (num10 >= 0)
					{
						num17 *= 0.5f;
						x[num10] += num11 * num17;
						y[num10] += num12 * num17;
						z[num10] += num13 * num17;
					}
					x[num9] -= num11 * num17;
					y[num9] -= num12 * num17;
					z[num9] -= num13 * num17;
				}
			}
			if (flag)
			{
				for (int m = 0; m < weldA.Length; m++)
				{
					int num18 = weldA[m];
					int num19 = weldB[m];
					float num20 = 0.5f * (x[num18] + x[num19]);
					float num21 = 0.5f * (y[num18] + y[num19]);
					float num22 = 0.5f * (z[num18] + z[num19]);
					x[num18] = (x[num19] = num20);
					y[num18] = (y[num19] = num21);
					z[num18] = (z[num19] = num22);
				}
				continue;
			}
			break;
		}
	}



	private void BuildFoldGuard(SbLowerMeshInput m, List<int> rows, Func<int, bool> otherSide)
	{
		int[] array = new int[m.Vertices.Length];
		for (int i = 0; i < array.Length; i++)
		{
			array[i] = -1;
		}
		for (int j = 0; j < rows.Count; j++)
		{
			array[rows[j]] = j;
		}
		HashSet<long> hashSet = new HashSet<long>();
		List<int> list = new List<int>();
		List<int> list2 = new List<int>();
		List<float> list3 = new List<float>();
		int[] triangles = m.Triangles;
		for (int k = 0; k + 2 < triangles.Length; k += 3)
		{
			for (int l = 0; l < 3; l++)
			{
				int num = triangles[k + l];
				int num2 = triangles[k + (l + 1) % 3];
				int num3 = (((uint)num < (uint)array.Length) ? array[num] : (-1));
				int num4 = (((uint)num2 < (uint)array.Length) ? array[num2] : (-1));
				bool flag = num3 >= 0;
				bool flag2 = num4 >= 0;
				if (!flag && !flag2)
				{
					continue;
				}
				if (!flag)
				{
					int num5 = num;
					num = num2;
					num2 = num5;
					num3 = num4;
					flag = true;
					flag2 = false;
				}
				long item = ((num < num2) ? (((long)num << 32) | (uint)num2) : (((long)num2 << 32) | (uint)num));
				if (hashSet.Add(item))
				{
					float num6 = (float)Math.Sqrt((m.Vertices[num] - m.Vertices[num2]).Sqr);
					if (!(num6 < 1E-05f))
					{
						float num7 = FoldGuard * Math.Max(0.03f, num6);
						list.Add(num3);
						list2.Add(flag2 ? num4 : (-1));
						list3.Add(num7 * num7);
					}
				}
			}
		}
		foldA = list.ToArray();
		foldB = list2.ToArray();
		foldLim2 = list3.ToArray();
		List<int> list4 = new List<int>();
		List<int> list5 = new List<int>();
		Dictionary<long, int> dictionary = new Dictionary<long, int>();
		for (int n = 0; n < rows.Count; n++)
		{
			SbV3 sbV = m.Vertices[rows[n]];
			long key = ((long)(Math.Round((double)sbV.x * 10000.0) + 1048576.0) << 42) | ((long)(Math.Round((double)sbV.y * 10000.0) + 1048576.0) << 21) | (long)(Math.Round((double)sbV.z * 10000.0) + 1048576.0);
			if (dictionary.TryGetValue(key, out var value))
			{
				list4.Add(value);
				list5.Add(n);
			}
			else
			{
				dictionary[key] = n;
			}
		}
		weldA = list4.ToArray();
		weldB = list5.ToArray();
	}

	private static float SmoothRatio(float s)
	{
		if (!(s <= 0f))
		{
			return SmoothRatio50 * (float)Math.Pow(50f / s, SmoothRatioExp);
		}
		return 0f;
	}

	private static float SmoothComp(float r)
	{
		if (!(r <= 0f))
		{
			return Math.Min(SmoothCompMax, 1f + SmoothCompC * (float)Math.Pow(r, 0f - SmoothCompExp));
		}
		return 1f;
	}

}
