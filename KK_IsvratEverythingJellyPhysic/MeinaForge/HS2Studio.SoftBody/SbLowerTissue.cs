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

	/// <summary>Arms lie along X in the bind pose: the side comes from the
	/// bones (L/R) and there is no body midline to keep the tissue off.</summary>
	internal bool ArmMode => Segment >= 2;

	internal readonly float[] SectionS;

	internal readonly SbV3[] Rest;

	internal readonly SbV3[] Radial;

	internal readonly SbV3[] CoreRest;

	internal readonly bool[] Virtual;

	internal readonly bool[] Pinned;

	internal readonly float[] SCoord;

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

	internal readonly SbV3[] U;

	internal readonly SbV3[] Velocity;

	private readonly SbV3[] old;

	private readonly SbV3[] accel;

	private readonly SbV3[] load;

	private readonly SbV3[] relax;

	private readonly float[] lambdaAxis;

	private readonly float[] riseStop;

	private readonly float[] invMass;

	private readonly float[] kN;

	private readonly float[] uLim;

	private readonly float[] gainArr;

	/// <summary>Per node and direction (x sideways, y up, z forward, bind
	/// space): the share of the body's motion that pushes it.</summary>
	private readonly float[] pushDir;

	/// <summary>Per node: the thigh's own share of it (none on the butt,
	/// the calf and the arms) - where the rest calming acts.</summary>
	private readonly float[] thighOwn;

	/// <summary>Seconds the body has been still (rest calming).</summary>
	private float stillTime;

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

	private readonly float[] frictionFactor;

	private readonly float[] edgeAlpha;

	private readonly float[] dashC;

	private readonly float[] largeC;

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

	internal static int SurfaceSmoothing = 100;

	internal static float MobilitySlope = 1.5f;

	internal static float SkinSpline = 1f;

	internal static readonly float[] ThighAlongKnots = new float[3] { 0.15f, 0.48f, 0.8f };

	internal static readonly float[] ButtHorizKnots = new float[3] { 230f, 295f, 360f };

	internal static readonly float[] ButtVertFromFold = new float[3] { -0.44f, -0.28f, -0.12f };

	private float zoneMid = 0.48f;

	/// <summary>Along the thigh (s 0 = hip, 1 = knee) the tissue moves
	/// fully down to ThighFadeStart and fades to still at ThighFadeEnd, so
	/// the lower third moves too and the moving part ends without a visible
	/// edge.</summary>
	internal static float ThighFadeStart = 0.72f;

	internal static float ThighFadeEnd = 1f;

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
	/// Sideways 1.25: with the thigh's x1.56 share (SbStyle.ThighGain) on
	/// top, 1.5 swung it about twice as far sideways as forward strength
	/// alone would - it bent and broke under a hard shake, and its small
	/// after-swings stayed visible for long.</summary>
	internal static float ThighPushForward = 0.45f;

	internal static float ThighPushLateral = 1.25f;

	/// <summary>Calming the thigh once the body is still: after
	/// RestDelay seconds without body motion the thigh's flesh gets extra
	/// damping, growing over RestRamp seconds up to RestBrake per second.
	/// The first swings after a stop stay as they are; the long faint
	/// tail of small swings is taken out, so the thigh comes to a full
	/// stop instead of trembling on (its ring is the longest of the lower
	/// body: Many's Bounce 0.72).</summary>
	internal static float RestDelay = 0.6f;

	internal static float RestRamp = 0.6f;

	internal static float RestBrake = 6f;

	/// <summary>Body motion (m/s2, LastIntensity) below which the body
	/// counts as still for the rest calming - the level SleepNow wakes at.</summary>
	internal static float RestQuiet = 0.12f;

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

	internal static float MuscleBelly = 0.6f;

	internal static float BellyOuter = 0.45f;

	internal static float BellyMedialis = 0.6f;

	internal static float AmountFirmExp = 0.5f;

	internal static float AmountFirmMob = 0.15f;

	internal static float AmountFreeMob = 0.6f;

	internal static float DampFollowsMean = 1f;

	internal static float CoupleFollowsSpeed = 1f;

	internal static float RiseStopLoose = 0.25f;

	private readonly float[] layerRef = new float[2];

	internal static float CapFollowsAmount = 1f;

	internal static float StrainFollowsAmount = 0.3f;

	internal static float StrainFreeAmount = 2f;

	internal static float SkinFollowsAmount = 0f;

	private float strainScale = 1f;

	private float skinLimitScale = 1f;

	internal static float CapFat = 1.1f;

	internal static float CapMuscle = 0.75f;

	internal static float CapKnee = 0.8f;

	internal static float CapEmergency = 1.5f;

	internal static float CeilStiff = 1f;

	internal static float OwnerAbove = 0.08f;

	internal static float OwnerBelow = 0.25f;

	internal static float OwnerBelowThigh = 0.02f;

	internal static float ResponseMax = 4f;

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

	private SbV3[] accFiltered;

	private SbV3[] worldNow;

	private SbV3[] gravityDir;

	private float[] linear;

	private bool history;

	internal float LastIntensity;

	internal static float Support = 1f;

	internal static float ImpactGain = 1f;

	internal static float ImpactTime = 0.03f;

	internal static float SupportAverage = 1f;

	internal static float LightLevel = 0.35f;

	internal static float LandLevel = 0.6f;

	internal static float LightTime = 0.03f;

	internal static float StepMin = 0.2f;

	internal static float RiseStop = 16f;

	internal static float RiseFree = 0f;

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

	internal static float BraceMax = 40f;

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
	/// the upper bone, 1 at the lower one). The game's limbs are rings of
	/// vertices a few centimetres apart, so a motion that starts or stops
	/// within a ring or two is drawn as a corner in the outline.
	///
	/// The joints hold the flesh. On calves and arms the motion builds
	/// up over a quarter of the length from each joint (knee, ankle, elbow,
	/// wrist, shoulder) and is full only in the middle; on the thigh it builds
	/// up over about a third below the gluteal fold, is lifted a little on the
	/// lower thigh and fades out over the last third before the knee. Strong
	/// shaking bends the limb in a soft curve instead of breaking it at a
	/// joint. The butt part above the fold keeps its own motion.
	/// </summary>
	private float LimbEnvelope(float s)
	{
		if (ArmMode || Segment != 0)
		{
			return Smooth(0f, JointHold, s) * (1f - Smooth(1f - JointHold, 1f, s));
		}
		float butt = Smooth(FoldS - 0.02f, FoldS - 0.24f, s);
		// The fold is found from behind and can sit above the crotch; the ramp
		// starts at whichever of the two is lower on the leg.
		float start = Math.Max(FoldS, CrotchS);
		float top = Smooth(start - 0.05f, start + 0.3f, s);
		float lower = (s > 0.4f && s < 0.76f) ? (0.5f - 0.5f * (float)Math.Cos((s - 0.4f) / 0.36f * Math.PI * 2.0)) : 0f;
		float knee = 1f - Smooth(0.66f, 1.02f, s);
		float thigh = top * (1f + ThighLowerLift * lower) * knee;
		return butt + (1f - butt) * thigh;
	}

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
			mine[j] = lowerBone[Dominant(m, j)] && (ArmMode || (left ? (num5 >= 0f) : (num5 > 0f)));
		}
		Func<SbV3, float> func = (SbV3 p) => SbV3.Dot(sbLowerTissue.Hip - p, sbLowerTissue.AxisY) / sbLowerTissue.Length;
		SectionS = new float[J];
		if (calf)
		{
			// Knee -> ankle. Starts a little below the knee so the thigh lattice
			// (which ends just past the knee) and this one never share a vertex.
			FoldS = -10f;
			float s0 = (ArmMode ? 0.03f : 0.06f);
			float s1 = (ArmMode ? 0.97f : 1f);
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
				if (num23 < -0.0001f && !ArmMode)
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
			if (lowerBone[Dominant(m, num43)] && Math.Abs(m.Vertices[num43].x) < 0.03f)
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
			float num87 = (ArmMode ? 0f : (1f - Smooth(0.15f, 0.55f, Math.Abs(m.Vertices[num75].x))));
			float holdMid = ArmMode ? 1f : Smooth(0.02f, 0.14f, Math.Abs(m.Vertices[num75].x));
			float baseScale = (1f - Smooth(0.06f, 0.32f, x2) * num87) * LimbEnvelope(num76);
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
			SmoothAlongSurface(m, list10, list14, (int v) => lowerBone[Dominant(m, v)] && !mine[v], list15);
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
		SkinVertex = list10.ToArray();
		SkinStart = list11.ToArray();
		SkinNode = list12.ToArray();
		SkinWeight = list13.ToArray();
		SkinScale = list14.ToArray();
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
		thighOwn = new float[N];
		impactArr = new float[N];
		riseStop = new float[N];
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
		preload = new float[N];
		dashC = new float[N];
		largeC = new float[N];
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

	private static void SmoothAlongSurface(SbLowerMeshInput m, List<int> rows, List<float> scale, Func<int, bool> otherSide, List<float> heldDistance)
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
			if (Math.Abs(m.Vertices[rows[l]].x) < 0.02f)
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
					array4[array[num6]] = 0f;
				}
				if (flag2 && !flag && !otherSide(num4))
				{
					array6[array[num7]] = true;
					array4[array[num7]] = 0f;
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
		float num6 = 1f - Smooth(ThighFadeStart, Math.Max(ThighFadeStart + 0.05f, ThighFadeEnd), num);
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
		return Math.Max(0.75f * fatMob, MuscleBelly * num5);
	}

	private void SetOwnership(bool withThigh)
	{
		float num = (withThigh ? OwnerBelowThigh : OwnerBelow);
		for (int i = 0; i < N; i++)
		{
			ButtOwner[i] = ButtWeight[i] + (Smooth(FoldS + num, FoldS - OwnerAbove, SCoord[i]) - ButtWeight[i]) * OwnerBack[i];
		}
	}

	/// <summary>Resting: the tissue has settled, nothing
	/// moves the body and nothing touches it - Step is skipped (it is the
	/// costly part: 3 substeps x 4 constraint passes over ~550 nodes). The
	/// skin keeps its settled shape (sag included). It wakes in the same frame
	/// the body accelerates, tilts or is touched.</summary>
	internal bool Asleep;

	private int quietFrames;

	private SbV3[] sleepLoad;

	internal void Wake()
	{
		Asleep = false;
		quietFrames = 0;
	}

	/// <summary>True: skip this frame's Step.</summary>
	internal bool SleepNow(bool touched)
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
		float num2 = 0.0003f * SbSkin.LowerBindScale;
		if (num < num2 * num2 && LastIntensity < 0.06f)
		{
			if (++quietFrames >= 45)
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
			quietFrames = 0;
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
		ButtInward = butt.Inward;
		ButtReach = (butt.Reach > 0f) ? butt.Reach : 1f;
		ThighReach = (thigh.Reach > 0f) ? thigh.Reach : 1f;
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
		float num = Clamp(butt.Amount, 0f, 5f) * AmountStandard;
		thigh.Amount = Clamp(thigh.Amount, 0f, 5f) * AmountStandard;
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
			float num62 = BraceMax * (float)Math.Pow(Clamp(v2, 0f, 100f) / 100f, BraceExp);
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
				uLim[num85] = num115 * num72 / (TautBase + TautSlope * taut) * num117;
				largeRef[num85] = num115 * num72 * LargeRefScale * num117;
				largeInvRef2[num85] = 1f / (largeRef[num85] * largeRef[num85] + 1E-12f);
				largeGain[num85] = taut * LargeDampGain * 2f * num87;
				largeC[num85] = largeGain[num85] * num90 / (num87 * num87);
				braceK[num85] = num62;
				riseStop[num85] = RiseStop * (RiseStopLoose + (1f - RiseStopLoose) * taut);
				preload[num85] = Math.Min(PreloadMax, PreloadPerGravity * num42 * (float)Math.Pow(Math.Min(1f, num86), PreloadHangExp));
				relaxShare[num85] = RelaxMax * Clamp(v4, 0f, 100f) / 100f;
				cap[num85] = Thickness[num85] * (flag2 ? CapMuscle : CapFat) * Smooth(0.03f, CapMobility, num86) * num74 * (float)Math.Pow(num117, CapShareExp);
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
				gainArr[num85] = num118 * num82 * num124 + num119 * num82 * num125;
				// The thigh's own share of the node (none on the butt, the calf
				// and the arms) takes the thigh's push by direction.
				float thighShare = (!ArmMode && Segment == 0) ? Clamp(1f - num123, 0f, 1f) : 0f;
				pushDir[num85 * 3] = 1f + (ThighPushLateral - 1f) * thighShare;
				pushDir[num85 * 3 + 1] = 1f;
				pushDir[num85 * 3 + 2] = 1f + (ThighPushForward - 1f) * thighShare;
				thighOwn[num85] = thighShare;
				impactArr[num85] = num43;
				gravityArr[num85] = num42 * num82 * (num124 + num125);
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
		skinLimitScale = (float)Math.Pow(Math.Max(1f, num135), SkinFollowsAmount);
		materialVersion++;
		PrepareCompliance();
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

	private SbV3[] cPush;

	private SbV3[] cNrm;

	private SbV3[] cVel;

	private float[] cW;

	/// <summary>
	/// Contact. Tested on the SKIN, not on the lattice nodes: on calves and
	/// arms the outer layer sits 1-2 cm under the skin, so a node-based test
	/// would fire only once a body was already deep inside.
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
		ContactNodes = 0;
		int num = SkinVertex.Length;
		if (caps == null || caps.Count == 0 || fwd == null || velFiltered == null || !(dt > 0f) || skinPos == null || skinDisp == null || skinPos.Length < num || skinDisp.Length < num)
		{
			return;
		}
		if (cPush == null || cPush.Length != N)
		{
			cPush = new SbV3[N];
			cNrm = new SbV3[N];
			cVel = new SbV3[N];
			cW = new float[N];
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
		// Contact > Give way: the catch-up rate (18/s) and the step per
		// frame (1 cm) both scale with it.
		float giveWay = SbMain.ContactGiveWay;
		float num9 = 1f - (float)Math.Exp((0f - dt) * 18f * giveWay);
		float num10 = 0.01f * units * giveWay;
		float numCap = 2f * units;
		float num11 = deepM * units;
		bool flag = false;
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
				// Buried deep passes through - faded, not switched, so a body
				// sinking in does not flick between pushed and free.
				float numFade = ((num20 <= num11 * 0.7f) ? 1f : ((num20 >= num11 * 1.3f) ? 0f : (1f - (num20 - num11 * 0.7f) / (num11 * 0.6f))));
				if (numFade <= 0f)
				{
					continue;
				}
				SbV3 sbV = new SbV3(num15 / num19, num16 / num19, num17 / num19);
				float num21 = Math.Min(num20 * num9, num10) * numFade;
				float num22 = SkinScale[k];
				num22 = ((num22 < 0.3f) ? 0.3f : ((num22 > 3f) ? 3f : num22));
				SbV3 sbV2 = sbV * (num21 / num22);
				Vector3 vector8 = caps.V0[j] + (caps.V1[j] - caps.V0[j]) * num14;
				float numV = vector8.magnitude;
				if (numV > numCap)
				{
					vector8 *= numCap / numV;
				}
				vector8 *= numFade;
				SbV3 sbV3 = new SbV3(vector8.x, vector8.y, vector8.z);
				int l = SkinStart[k];
				for (int num23 = SkinStart[k + 1]; l < num23; l++)
				{
					int num24 = SkinNode[l];
					if (Pinned[num24])
					{
						continue;
					}
					float num25 = SkinWeight[l];
					if (!(num25 <= 0f))
					{
						if (!flag)
						{
							flag = true;
							Array.Clear(cPush, 0, N);
							Array.Clear(cNrm, 0, N);
							Array.Clear(cVel, 0, N);
							Array.Clear(cW, 0, N);
						}
						cPush[num24] = cPush[num24] + sbV2 * num25;
						cNrm[num24] = cNrm[num24] + sbV * num25;
						cVel[num24] = cVel[num24] + sbV3 * num25;
						cW[num24] += num25;
					}
				}
			}
		}
		if (!flag)
		{
			return;
		}
		int num26 = 0;
		for (int m = 0; m < N; m++)
		{
			float num27 = cW[m];
			if (!(num27 <= 0f))
			{
				int num28 = m * 9;
				SbV3 v = cPush[m] / num27;
				U[m] = U[m] + Mul(num28, v);
				SbV3 sbV4 = cNrm[m];
				float num29 = (float)Math.Sqrt(sbV4.Sqr);
				if (num29 > 1E-06f)
				{
					sbV4 = sbV4 / num29;
					SbV3 sbV5 = cVel[m] / num27;
					SbV3 sbV6 = Velocity[m];
					float num30 = velFiltered[m].x + fwd[num28] * sbV6.x + fwd[num28 + 1] * sbV6.y + fwd[num28 + 2] * sbV6.z;
					float num31 = velFiltered[m].y + fwd[num28 + 3] * sbV6.x + fwd[num28 + 4] * sbV6.y + fwd[num28 + 5] * sbV6.z;
					float num32 = velFiltered[m].z + fwd[num28 + 6] * sbV6.x + fwd[num28 + 7] * sbV6.y + fwd[num28 + 8] * sbV6.z;
					float num33 = (num30 - sbV5.x) * sbV4.x + (num31 - sbV5.y) * sbV4.y + (num32 - sbV5.z) * sbV4.z;
					if (num33 < 0f)
					{
						// Half of the pressing body's speed: the collider speeds
						// are frame differences of animated bones and noisy -
						// taken in full they made the flesh twitch on contact.
						Velocity[m] = Velocity[m] + Mul(num28, sbV4 * (0f - num33) * 0.5f);
					}
				}
				num26++;
			}
		}
		ContactNodes = num26;
	}

	internal void PrepareFrame(float[] skin, SbV3 gravityWorld, float unitsPerMeter, float dt)
	{
		if (fwd == null || fwd.Length != N * 9)
		{
			fwd = new float[N * 9];
		}
		if (worldPrev == null)
		{
			worldPrev = new SbV3[N];
			velFiltered = new SbV3[N];
			accFiltered = new SbV3[N];
			linear = new float[N * 9];
			gravityDir = new SbV3[N];
		}
		bool flag = !history || !(dt > 0f) || dt > 0.25f;
		float num = 0.25f * unitsPerMeter;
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
		float num27 = (flag ? 1f : (1f - (float)Math.Exp((0f - dt) / 0.012f)));
		float num28 = (flag ? 1f : (1f - (float)Math.Exp((0f - dt) / 0.02f)));
		SbV3 sbV3 = GroundSupport(array, sbV2, num23, dt, flag, num27, num28);
		for (int k = 0; k < N; k++)
		{
			SbV3 v = default(SbV3);
			if (!flag)
			{
				SbV3 sbV4 = (array[k] - worldPrev[k]) / dt;
				SbV3 sbV5 = velFiltered[k] + (sbV4 - velFiltered[k]) * num27;
				SbV3 sbV6 = (sbV5 - velFiltered[k]) / dt;
				accFiltered[k] += (sbV6 - accFiltered[k]) * num28;
				velFiltered[k] = sbV5;
				v = accFiltered[k] + sbV3 + impactNow * impactArr[k];
			}
			else
			{
				velFiltered[k] = default(SbV3);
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
					float num32 = num30 * (float)Math.Sqrt(1f - SmoothZeta * SmoothZeta);
					float num33 = (float)Math.Exp((0f - num31) * dt);
					float num34 = (float)Math.Cos(num32 * dt);
					float num35 = (float)Math.Sin(num32 * dt);
					SbV3 sbV7 = accLP2[k] - accel[k];
					SbV3 sbV8 = (accLP1[k] + sbV7 * num31) * (1f / num32);
					accLP2[k] = accel[k] + (sbV7 * num34 + sbV8 * num35) * num33;
					accLP1[k] = ((sbV7 * (0f - num31) + sbV8 * num32) * num34 + (sbV8 * (0f - num31) - sbV7 * num32) * num35) * num33;
				}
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
			Reset();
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
			supportMean = (forceMean = -1f);
			lightTime = 0f;
			impactAge = -1f;
			return default(SbV3);
		}
		SbV3 sbV2 = comVel + ((sbV - comPrev) / dt - comVel) * bv;
		comPrev = sbV;
		comAcc += ((sbV2 - comVel) / dt - comAcc) * ba;
		comVel = sbV2;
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
				impactSize = ImpactGain * Math.Max(0f, 0f - SbV3.Dot(comVel, sbV3));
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
		}
		Array.Clear(edgeRelax, 0, edgeRelax.Length);
	}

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
		dt = Math.Min(dt, 0.05f);
		Steps = SbVolumeCore.CappedSteps(dt, SbPerfTune.LatticeRate(SimulationHz));
		int passes = SbPerfTune.LatticePasses(Iterations);
		float num = dt / (float)Steps;
		float num2 = 1f / (num * num);
		float tone = Tone;
		float num3 = 1f + (Tone - 1f) * (toneWeightFat / Math.Max(0.001f, toneWeightMuscle));
		int num4 = ML * JA;
		SbV3[] u = U;
		SbV3[] velocity = Velocity;
		float[] array = invMass;
		float num5 = 1f - (float)Math.Exp((0f - dt) / Math.Max(0.001f, RelaxTime));
		if (num != factorStep || factorVersion != materialVersion)
		{
			factorStep = num;
			factorVersion = materialVersion;
			for (int i = 0; i < N; i++)
			{
				dampFactor[i] = (float)Math.Exp((0f - damp[i]) * num);
				largeStep[i] = largeGain[i] * num;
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
		for (int k = 0; k < Steps; k++)
		{
			for (int l = 0; l < N; l++)
			{
				old[l] = u[l];
				if (array[l] == 0f)
				{
					u[l] = (velocity[l] = (array5[l] = default(SbV3)));
					continue;
				}
				float num6 = 0f - gainArr[l];
				float num7 = 0f - gainLP[l];
				float num8 = gravityArr[l];
				SbV3 sbV = accLP2[l];
				int pd = l * 3;
				velocity[l].x += ((accel[l].x * num6 + sbV.x * num7) * pushDir[pd] + load[l].x * num8) * num;
				velocity[l].y += ((accel[l].y * num6 + sbV.y * num7) * pushDir[pd + 1] + load[l].y * num8) * num;
				velocity[l].z += ((accel[l].z * num6 + sbV.z * num7) * pushDir[pd + 2] + load[l].z * num8) * num;
				u[l].x += velocity[l].x * num;
				u[l].y += velocity[l].y * num;
				u[l].z += velocity[l].z * num;
				array4[l * 3] = (array4[l * 3 + 1] = (array4[l * 3 + 2] = 0f));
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
				edgeAlpha[m] = edgeCompliance[m] * num2 / (1f + num15);
				edgeLock[m] = num15;
			}
			for (int n = 0; n < passes; n++)
			{
				for (int num18 = 0; num18 < N; num18++)
				{
					float num19 = array[num18];
					if (num19 != 0f)
					{
						bool flag = num18 < num4;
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
						float num25 = num22 * num22 + num23 * num23 + num24 * num24;
						float num26 = uLim[num18];
						float num27 = ((cap[num18] > 0f) ? (num25 / (cap[num18] * cap[num18])) : 0f);
						float num28 = num27 * num27 * num27 * num27;
						float num29 = num22 * gravityDir[num18].x + num23 * gravityDir[num18].y + num24 * gravityDir[num18].z;
						float num30 = Math.Max(PreloadFloor, (num25 + 2f * preload[num18] * num26 * num29) / (num26 * num26));
						float num31 = ((num30 < 0f) ? (1f + num30) : (1f + (1f - KneeSharp) * num30 + KneeSharp * num30 * num30));
						if (riseStop[num18] > 0f)
						{
							float num32 = Math.Max(0f, (0f - num29) / num26 - preload[num18] - RiseFree);
							num31 *= 1f + riseStop[num18] * num32 * num32;
						}
						float num33 = 1f / (num31 * (1f + CeilStiff * num28) * (flag ? tone : num3));
						float num34 = relaxShare[num18];
						num22 -= array5[num18].x * num34;
						num23 -= array5[num18].y * num34;
						num24 -= array5[num18].z * num34;
						float num35 = 0f;
						float num36 = 0f;
						float num37 = 0f;
						float num38 = num19 + num21;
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
						float num55 = 1f / (num53 + num54);
						SbV3 sbV2 = edgeLambda[num48];
						float num56 = edgeRelaxShare[num48];
						float num57 = u[num49].x - u[num50].x - array6[num48].x * num56;
						float num58 = u[num49].y - u[num50].y - array6[num48].y * num56;
						float num59 = u[num49].z - u[num50].z - array6[num48].z * num56;
						float num66;
						float num67;
						float num68;
						if (dirCoupleOn)
						{
							int num60 = num48 * 3;
							float num61 = edgeCompliance[num48] * num2;
							float num62 = edgeLock[num48];
							float num63 = num61 / (edgeDir[num60] + num62);
							float num64 = num61 / (edgeDir[num60 + 1] + num62);
							float num65 = num61 / (edgeDir[num60 + 2] + num62);
							num66 = (0f - num57 - sbV2.x * num63) / (num53 + num63);
							num67 = (0f - num58 - sbV2.y * num64) / (num53 + num64);
							num68 = (0f - num59 - sbV2.z * num65) / (num53 + num65);
						}
						else
						{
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
					float num75 = bulkCompliance * hexRest[num69] * num2 * supportComplianceN[hex[num71 + 4]];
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
			}
			for (int num80 = 0; num80 < N; num80++)
			{
				if (array[num80] != 0f)
				{
					bool num81 = num80 < JA;
					int num82 = (num81 ? (-1) : (num80 - JA));
					float num83 = (num81 ? 0f : u[num82].x);
					float num84 = (num81 ? 0f : u[num82].y);
					float num85 = (num81 ? 0f : u[num82].z);
					float num86 = u[num80].x - num83;
					float num87 = u[num80].y - num84;
					float num88 = u[num80].z - num85;
					float num89 = num86 * num86 + num87 * num87 + num88 * num88;
					float num90 = cap[num80] * CapEmergency;
					float num91 = CapKnee * num90;
					if (num90 <= 1E-09f)
					{
						u[num80].x = num83;
						u[num80].y = num84;
						u[num80].z = num85;
					}
					else if (!(num89 <= num91 * num91))
					{
						float num92 = (float)Math.Sqrt(num89);
						float num93 = num90 - num91;
						float num94 = (num91 + num93 * (float)Math.Tanh((num92 - num91) / num93)) / num92;
						u[num80].x = num83 + num86 * num94;
						u[num80].y = num84 + num87 * num94;
						u[num80].z = num85 + num88 * num94;
					}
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
							float num100 = (u[num98].x * u[num98].x + u[num98].y * u[num98].y + u[num98].z * u[num98].z) * largeInvRef2[num98];
							num99 /= 1f + largeStep[num98] * num100 / (1f + num100);
						}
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
							float num108 = (num104 * num104 + num105 * num105 + num106 * num106) * largeInvRef2[num102];
							num107 /= 1f + largeStep[num102] * num108 / (1f + num108);
						}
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
		// Rest calming (RestDelay): once the body has been still for a
		// while, what is left of the thigh's swing is braked to a stop.
		// It only takes speed away, so it can never push the flesh.
		stillTime = (LastIntensity < RestQuiet) ? (stillTime + dt) : 0f;
		float calm = Smooth(RestDelay, RestDelay + RestRamp, stillTime);
		if (calm > 0f)
		{
			float brake = RestBrake * calm * dt;
			for (int ci = 0; ci < N; ci++)
			{
				float own = thighOwn[ci];
				if (own > 0f && array[ci] != 0f)
				{
					velocity[ci] = velocity[ci] * (float)Math.Exp((0f - brake) * own);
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
		for (int num129 = 0; num129 < N; num129++)
		{
			num127 = Math.Max(num127, u[num129].Sqr);
			num128 = Math.Max(num128, velocity[num129].Sqr);
		}
		MaxDisplacement = (float)Math.Sqrt(num127);
		MaxSpeed = (float)Math.Sqrt(num128);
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
				float num8 = (num4 * num4 + num5 * num5 + num6 * num6) * largeInvRef2[num];
				num3 += largeC[num] * num8 / (1f + num8);
			}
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

	internal void ComputeSkin(float[] x, float[] y, float[] z)
	{
		SbV3[] u = U;
		int num = SkinVertex.Length;
		float[] part = (!ArmMode && Segment == 0) ? SkinButtShare() : null;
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
			float limit = SkinLimit[i] * skinLimitScale;
			if (part != null)
			{
				float b = part[i];
				float gain = SbStyle.ThighGain + (1f - SbStyle.ThighGain) * b;
				float ceil = SbStyle.ThighCeilGain + (1f - SbStyle.ThighCeilGain) * b;
				num7 *= gain;
				limit *= ceil * (ThighReach + (ButtReach - ThighReach) * b);
			}
			else
			{
				limit *= ThighReach;
			}
			num2 *= num7;
			num3 *= num7;
			num4 *= num7;
			float num8 = SkinClampScale(num2 * num2 + num3 * num3 + num4 * num4, limit);
			x[i] = num2 * num8;
			y[i] = num3 * num8;
			z[i] = num4 * num8;
		}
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
