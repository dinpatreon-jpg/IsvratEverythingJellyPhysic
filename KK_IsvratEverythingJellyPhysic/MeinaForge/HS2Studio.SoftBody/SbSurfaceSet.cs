using System;
using System.Diagnostics;

namespace HS2Studio.SoftBody;

internal sealed class SbSurfaceSet
{
	internal sealed class PassDepths
	{
		internal readonly float From;

		internal readonly float To;

		internal PassDepths(float f, float t)
		{
			From = f;
			To = ((t > f) ? t : (f + 0.001f));
		}
	}

	private sealed class Occ
	{
		internal SbV3 G0;

		internal float Cell = 1f;

		internal float Inv = 1f;

		internal int X;

		internal int Y;

		internal int Z;

		internal byte[] O = new byte[0];

		internal byte[] Tmp = new byte[0];

		internal bool On;
	}

	internal sealed class Query
	{
		internal readonly float[] ct = new float[48];

		internal readonly float[] cf = new float[48];

		internal readonly float[] cu = new float[48];

		internal readonly float[] cv = new float[48];

		internal readonly int[] ctri = new int[48];

		internal int[] stamp = new int[0];

		internal int[] qStamp = new int[0];

		internal int stampNow;

		internal int qNow;

		internal void EnsureStamp(int tc)
		{
			if (stamp.Length < tc)
			{
				stamp = new int[tc + tc / 2 + 16];
				stampNow = 0;
			}
		}
	}

	internal int VertexCount;

	internal int TriangleCount;

	internal SbV3[] V = new SbV3[0];

	internal int[] T = new int[0];

	internal float[] TShare = new float[0];

	internal float[] TPass = new float[0];

	internal bool[] THand = new bool[0];

	internal bool[] TBlend = new bool[0];

	internal bool[] TNearH = new bool[0];

	internal float[] TPassH = new float[0];

	internal float[] VHand = new float[0];

	internal static float ArmCentreMm = 20f;

	internal static float ArmCentreFadeMm = 10f;

	internal static float ArmMaxEntryMm = 90f;
    private float passMax = 1f;

	private float armPassMax;

	internal SbV3 Lo;

	internal SbV3 Hi;

	internal SbContactParams Cp = SbContactParams.Standard;

	internal readonly PassDepths Pass = new PassDepths(0.028f, 0.045f);

	internal static float ReachM = 0f;

	private int[] srcBody = new int[0];

	private int[] srcVert = new int[0];

	private int[] hitStamp = new int[0];

	private SbV3[] vel = new SbV3[0];

	private SbV3[] nrm = new SbV3[0];

	private int hitNow = 1;

	private SbSurfaceBody[] bodies = new SbSurfaceBody[4];

	private float[][] bodyM = new float[4][];

	private float[][] bodyMp = new float[4][];

	private float[][] bodyML = new float[4][];

	private float[] bodyInv = new float[4];

	private int bodyCount;

	private float[][] bodyLead = new float[4][];

	private int[] map = new int[0];

	private bool[] nearBone = new bool[0];

	private bool[] nearBoneH = new bool[0];

	private readonly Occ rAll = new Occ();

	private readonly Occ rHand = new Occ();

	private bool rSplit;

	private int sphCount = -1;

	private float[] tri9 = new float[0];

	private float[] tsph = new float[0];

	private int[] rng = new int[0];

	private byte[] occ = new byte[0];

	private int ox2;

	private int oy2;

	private int oz2;

	private float cell = 1f;

	private float invCell = 1f;

	private SbV3 g0;

	private int gx;

	private int gy;

	private int gz;

	private int[] cellStart = new int[0];

	private int[] cellCount = new int[0];

	private int[] cellUsed = new int[0];

	private int[] cellTris = new int[0];

	private int[] stamp = new int[0];

	private int nUsed;

	private int stampNow;
    private readonly float[] ct = new float[48];

	private readonly float[] cf = new float[48];

	private readonly float[] cu = new float[48];

	private readonly float[] cv = new float[48];

	private readonly int[] ctri = new int[48];

	private readonly bool[] cLate = new bool[48];

	private float[] sbBox = new float[6];

	private float[] sbAcc = new float[6];

	private bool[] sbChunk = new bool[0];

	private bool[] sbBone = new bool[0];

	internal static double DiagReachMs;

	private bool clipOn;

	private SbV3 clipLo;

	private SbV3 clipHi;

	internal static float ChordFullM = 0.008f;

	internal static float UpM = 0.035f;

	internal static float SatKnee = 0.6f;

	internal static float EntryM = 0.04f;

	private readonly Query shared = new Query();

	internal float PrepGridMs;

	internal float PrepHitMs;

	internal float BuildMs;

	private bool nearBuilt;

	internal int[] TriTag = new int[0];

	internal int BodyCount => bodyCount;

	internal float[] TriSpheres
	{
		get
		{
			if (gx <= 0 || sphCount != TriangleCount || tsph.Length < 4 * TriangleCount)
			{
				return null;
			}
			return tsph;
		}
	}

	internal static float ArmFrontM(float pass)
	{
		return ArmMaxEntryMm * 0.001f + EntryM * Math.Max(0f, pass - 1f);
	}


	internal void Begin()
	{
		sphCount = -1;
		VertexCount = (TriangleCount = 0);
		passMax = 1f;
		armPassMax = 0f;
		if (++hitNow == int.MaxValue)
		{
			Array.Clear(hitStamp, 0, hitStamp.Length);
			hitNow = 1;
		}
		for (int i = 0; i < bodyCount; i++)
		{
			bodies[i] = null;
			bodyM[i] = null;
			bodyMp[i] = null;
			bodyML[i] = null;
		}
		bodyCount = 0;
	}

	internal void RollBack(int vertices, int bodySlots)
	{
		if (vertices >= 0 && vertices < VertexCount)
		{
			VertexCount = vertices;
		}
		for (int i = Math.Max(0, bodySlots); i < bodyCount; i++)
		{
			bodies[i] = null;
			bodyM[i] = null;
			bodyMp[i] = null;
			bodyML[i] = null;
		}
		if (bodySlots >= 0 && bodySlots < bodyCount)
		{
			bodyCount = bodySlots;
		}
	}

	private int AddVertex(SbV3 p, int body, int vert, float hand = 0f)
	{
		if (V.Length <= VertexCount)
		{
			int newSize = VertexCount * 2 + 64;
			Array.Resize(ref V, newSize);
			Array.Resize(ref srcBody, newSize);
			Array.Resize(ref srcVert, newSize);
			Array.Resize(ref hitStamp, newSize);
			Array.Resize(ref vel, newSize);
			Array.Resize(ref nrm, newSize);
			Array.Resize(ref VHand, newSize);
		}
		V[VertexCount] = p;
		srcBody[VertexCount] = body;
		srcVert[VertexCount] = vert;
		hitStamp[VertexCount] = 0;
		VHand[VertexCount] = hand;
		return VertexCount++;
	}

	private void AddTriangle(int a, int b, int c, float share, float pass, bool hand = false, bool blend = false, float passH = 0f, bool nearH = false)
	{
		if (TShare.Length <= TriangleCount)
		{
			int num = TriangleCount * 2 + 64;
			Array.Resize(ref T, num * 3);
			Array.Resize(ref TShare, num);
			Array.Resize(ref TPass, num);
			Array.Resize(ref THand, num);
			Array.Resize(ref TBlend, num);
			Array.Resize(ref TNearH, num);
			Array.Resize(ref TPassH, num);
		}
		int num2 = TriangleCount++;
		T[3 * num2] = a;
		T[3 * num2 + 1] = b;
		T[3 * num2 + 2] = c;
		TShare[num2] = share;
		TPass[num2] = pass;
		THand[num2] = hand;
		if (pass > passMax)
		{
			passMax = pass;
		}
		if (!hand && pass > armPassMax)
		{
			armPassMax = pass;
		}
		TBlend[num2] = blend;
		TPassH[num2] = (blend ? passH : 0f);
		TNearH[num2] = blend && nearH;
		if (blend && nearH && passH > passMax)
		{
			passMax = passH;
		}
	}

	private float HitHand(int t, float u, float v)
	{
		float num = VHand[T[3 * t]] * (1f - u - v) + VHand[T[3 * t + 1]] * u + VHand[T[3 * t + 2]] * v;
		if (!(num <= 0f))
		{
			if (!(num >= 1f))
			{
				return num;
			}
			return 1f;
		}
		return 0f;
	}

	internal void Receiver(SbV3[] pts, int n, float cell, float grow, float handGrow = -1f)
	{
		Occupy(rAll, pts, n, cell, grow);
		rSplit = handGrow >= 0f && handGrow < grow;
		if (rSplit)
		{
			Occupy(rHand, pts, n, cell, handGrow);
		}
	}

	private static void Occupy(Occ o, SbV3[] pts, int n, float cell, float grow)
	{
		o.On = false;
		if (n != 0)
		{
			SbV3 sbV = pts[0];
			SbV3 sbV2 = pts[0];
			for (int i = 1; i < n; i++)
			{
				sbV = Min(sbV, pts[i]);
				sbV2 = Max(sbV2, pts[i]);
			}
			o.G0 = sbV - new SbV3(grow, grow, grow);
			SbV3 sbV3 = sbV2 - sbV + new SbV3(2f * grow, 2f * grow, 2f * grow);
			float num = Math.Max(sbV3.x, Math.Max(sbV3.y, sbV3.z));
			o.Cell = Math.Max(cell, num / 24f);
			o.Inv = 1f / o.Cell;
			float inv = o.Inv;
			int num2 = (o.X = Math.Max(1, (int)Math.Ceiling(sbV3.x * inv)));
			int num3 = (o.Y = Math.Max(1, (int)Math.Ceiling(sbV3.y * inv)));
			int num4 = (o.Z = Math.Max(1, (int)Math.Ceiling(sbV3.z * inv)));
			int num5 = num2 * num3 * num4;
			if (o.O.Length < num5)
			{
				o.O = new byte[num5];
				o.Tmp = new byte[num5];
			}
			else
			{
				Array.Clear(o.O, 0, num5);
			}
			byte[] o2 = o.O;
			SbV3 sbV4 = o.G0;
			for (int j = 0; j < n; j++)
			{
				SbV3 sbV5 = pts[j] - sbV4;
				o2[(Clamp((int)(sbV5.z * inv), num4) * num3 + Clamp((int)(sbV5.y * inv), num3)) * num2 + Clamp((int)(sbV5.x * inv), num2)] = 1;
			}
			int r = (int)Math.Ceiling(grow * inv);
			GrowAxis(o.O, o.Tmp, num2, num3, num4, r, 0);
			GrowAxis(o.Tmp, o.O, num2, num3, num4, r, 1);
			GrowAxis(o.O, o.Tmp, num2, num3, num4, r, 2);
			byte[] o3 = o.O;
			o.O = o.Tmp;
			o.Tmp = o3;
			o.On = true;
		}
	}

	private bool ReceiverNear(float x, float y, float z, float r, bool hand)
	{
		Occ occ = ((hand && rSplit) ? rHand : rAll);
		if (!occ.On)
		{
			return true;
		}
		float inv = occ.Inv;
		int x2 = occ.X;
		int y2 = occ.Y;
		int z2 = occ.Z;
		byte[] o = occ.O;
		float num = x - occ.G0.x;
		float num2 = y - occ.G0.y;
		float num3 = z - occ.G0.z;
		int num4 = (int)Math.Floor((num - r) * inv);
		int num5 = (int)Math.Floor((num + r) * inv);
		int num6 = (int)Math.Floor((num2 - r) * inv);
		int num7 = (int)Math.Floor((num2 + r) * inv);
		int num8 = (int)Math.Floor((num3 - r) * inv);
		int num9 = (int)Math.Floor((num3 + r) * inv);
		if (num5 < 0 || num7 < 0 || num9 < 0 || num4 >= x2 || num6 >= y2 || num8 >= z2)
		{
			return false;
		}
		if (num4 < 0)
		{
			num4 = 0;
		}
		if (num6 < 0)
		{
			num6 = 0;
		}
		if (num8 < 0)
		{
			num8 = 0;
		}
		if (num5 >= x2)
		{
			num5 = x2 - 1;
		}
		if (num7 >= y2)
		{
			num7 = y2 - 1;
		}
		if (num9 >= z2)
		{
			num9 = z2 - 1;
		}
		for (int i = num8; i <= num9; i++)
		{
			for (int j = num6; j <= num7; j++)
			{
				for (int k = num4; k <= num5; k++)
				{
					if (o[(i * y2 + j) * x2 + k] != 0)
					{
						return true;
					}
				}
			}
		}
		return false;
	}

	internal void Fill(SbSurfaceBody body, float[] M, float[] Mp, float invDt, SbV3 lo, SbV3 hi, float[] share, float slack, float[] lead = null, SbV3[] handBox = null, SbV3[] keep = null)
	{
		if (body == null || body.Count == 0 || M == null)
		{
			return;
		}
		if (bodyCount == bodies.Length)
		{
			Array.Resize(ref bodies, bodyCount * 2);
			Array.Resize(ref bodyM, bodyCount * 2);
			Array.Resize(ref bodyMp, bodyCount * 2);
			Array.Resize(ref bodyML, bodyCount * 2);
			Array.Resize(ref bodyInv, bodyCount * 2);
		}
		if (bodyLead.Length < bodies.Length)
		{
			Array.Resize(ref bodyLead, bodies.Length);
		}
		int num = bodyCount++;
		bodies[num] = body;
		bodyM[num] = M;
		bodyMp[num] = Mp;
		bodyInv[num] = invDt;
		if (lead != null && lead[12] > 0f && Mp != null && Mp.Length == M.Length)
		{
			float[] array = bodyLead[num];
			if (array == null || array.Length < M.Length)
			{
				array = (bodyLead[num] = new float[M.Length]);
			}
			bodyML[num] = array;
			float num2 = lead[12];
			for (int i = 0; i + 11 < M.Length; i += 12)
			{
				for (int j = 0; j < 3; j++)
				{
					float num3 = lead[4 * j];
					float num4 = lead[4 * j + 1];
					float num5 = lead[4 * j + 2];
					for (int k = 0; k < 4; k++)
					{
						float num6 = num3 * Mp[i + k] + num4 * Mp[i + 4 + k] + num5 * Mp[i + 8 + k] + ((k == 3) ? lead[4 * j + 3] : 0f);
						int num7 = i + 4 * j + k;
						array[num7] = M[num7] + num2 * (M[num7] - num6);
					}
				}
			}
			M = array;
		}
		else
		{
			bodyML[num] = M;
		}
		SbSkinBound bound = body.Bound;
		if (keep != null && handBox == null && bound != null && bound.Bones == body.BoneCount && bound.TriChunk.Length == body.Tri.Length / 3 && M.Length >= 12 * body.BoneCount)
		{
			FillBounded(body, M, num, share, keep[0], keep[1], bound);
			return;
		}
		int boneCount = body.BoneCount;
		if (nearBone.Length < boneCount)
		{
			nearBone = new bool[boneCount];
			nearBoneH = new bool[boneCount];
		}
		for (int l = 0; l < boneCount; l++)
		{
			nearBone[l] = (nearBoneH[l] = false);
			SbV3 sbV = body.BoneLo[l];
			if (sbV.x != float.MaxValue)
			{
				SbV3 sbV2 = body.BoneHi[l];
				int num8 = 12 * l;
				float num9 = (sbV.x + sbV2.x) * 0.5f;
				float num10 = (sbV.y + sbV2.y) * 0.5f;
				float num11 = (sbV.z + sbV2.z) * 0.5f;
				float num12 = (sbV2.x - sbV.x) * 0.5f;
				float num13 = (sbV2.y - sbV.y) * 0.5f;
				float num14 = (sbV2.z - sbV.z) * 0.5f;
				float num15 = M[num8] * num9 + M[num8 + 1] * num10 + M[num8 + 2] * num11 + M[num8 + 3];
				float num16 = M[num8 + 4] * num9 + M[num8 + 5] * num10 + M[num8 + 6] * num11 + M[num8 + 7];
				float num17 = M[num8 + 8] * num9 + M[num8 + 9] * num10 + M[num8 + 10] * num11 + M[num8 + 11];
				float num18 = Math.Abs(M[num8]) * num12 + Math.Abs(M[num8 + 1]) * num13 + Math.Abs(M[num8 + 2]) * num14;
				float num19 = Math.Abs(M[num8 + 4]) * num12 + Math.Abs(M[num8 + 5]) * num13 + Math.Abs(M[num8 + 6]) * num14;
				float num20 = Math.Abs(M[num8 + 8]) * num12 + Math.Abs(M[num8 + 9]) * num13 + Math.Abs(M[num8 + 10]) * num14;
				nearBone[l] = num15 + num18 >= lo.x && num15 - num18 <= hi.x && num16 + num19 >= lo.y && num16 - num19 <= hi.y && num17 + num20 >= lo.z && num17 - num20 <= hi.z;
				if (handBox != null)
				{
					SbV3 sbV3 = handBox[0];
					SbV3 sbV4 = handBox[1];
					nearBoneH[l] = num15 + num18 >= sbV3.x && num15 - num18 <= sbV4.x && num16 + num19 >= sbV3.y && num16 - num19 <= sbV4.y && num17 + num20 >= sbV3.z && num17 - num20 <= sbV4.z;
				}
			}
		}
		if (map.Length < body.Count)
		{
			map = new int[body.Count];
		}
		for (int m = 0; m < body.Count; m++)
		{
			map[m] = -1;
		}
		float[] array2 = ((body.Hand != null && body.Hand.Length == body.Count && body.Count > 0) ? body.Hand : null);
		for (int n = 0; n < boneCount; n++)
		{
			if (!nearBone[n])
			{
				continue;
			}
			float num21 = SbSurfaceBody.MaxStretch2(M, 12 * n);
			num21 = ((num21 > 1.0002f) ? ((float)Math.Sqrt(num21)) : 1f);
			for (int num22 = body.BoneTriStart[n]; num22 < body.BoneTriStart[n + 1]; num22++)
			{
				int num23 = body.BoneTris[num22];
				int num24 = body.Tri[3 * num23];
				int num25 = body.Tri[3 * num23 + 1];
				int num26 = body.Tri[3 * num23 + 2];
				float num27 = share[body.Part[num24]];
				if (num27 <= 0f)
				{
					continue;
				}
				float num28 = ((array2 != null) ? array2[num24] : 0f);
				float num29 = ((array2 != null) ? array2[num25] : 0f);
				float num30 = ((array2 != null) ? array2[num26] : 0f);
				bool flag = ((array2 == null) ? (body.Part[num24] == 0) : (num28 >= 1f && num29 >= 1f && num30 >= 1f));
				bool flag2 = array2 != null && !flag && (num28 > 0f || num29 > 0f || num30 > 0f);
				SbV3 sbV5 = lo;
				SbV3 sbV6 = hi;
				if (flag && handBox != null)
				{
					if (!nearBoneH[n])
					{
						continue;
					}
					sbV5 = handBox[0];
					sbV6 = handBox[1];
				}
				if (map[num24] < 0)
				{
					SbV3 sbV7 = body.Bind[num24];
					int num31 = 12 * body.Main[num24];
					float num32 = ((num21 == 1f) ? body.TriReach[num23] : (body.TriReach[num23] * num21)) + slack;
					float num33 = M[num31] * sbV7.x + M[num31 + 1] * sbV7.y + M[num31 + 2] * sbV7.z + M[num31 + 3];
					float num34 = M[num31 + 4] * sbV7.x + M[num31 + 5] * sbV7.y + M[num31 + 6] * sbV7.z + M[num31 + 7];
					float num35 = M[num31 + 8] * sbV7.x + M[num31 + 9] * sbV7.y + M[num31 + 10] * sbV7.z + M[num31 + 11];
					if (num33 + num32 < sbV5.x || num33 - num32 > sbV6.x || num34 + num32 < sbV5.y || num34 - num32 > sbV6.y || num35 + num32 < sbV5.z || num35 - num32 > sbV6.z || !ReceiverNear(num33, num34, num35, num32, flag))
					{
						continue;
					}
				}
				int num36 = Skin(body, num24, M, num);
				int num37 = Skin(body, num25, M, num);
				int num38 = Skin(body, num26, M, num);
				SbV3 sbV8 = V[num36];
				SbV3 sbV9 = V[num37];
				SbV3 sbV10 = V[num38];
				if (Math.Max(sbV8.x, Math.Max(sbV9.x, sbV10.x)) < sbV5.x || Math.Min(sbV8.x, Math.Min(sbV9.x, sbV10.x)) > sbV6.x || Math.Max(sbV8.y, Math.Max(sbV9.y, sbV10.y)) < sbV5.y || Math.Min(sbV8.y, Math.Min(sbV9.y, sbV10.y)) > sbV6.y || Math.Max(sbV8.z, Math.Max(sbV9.z, sbV10.z)) < sbV5.z || Math.Min(sbV8.z, Math.Min(sbV9.z, sbV10.z)) > sbV6.z)
				{
					continue;
				}
				if (keep != null)
				{
					SbV3 sbV11 = keep[0];
					SbV3 sbV12 = keep[1];
					if (Math.Max(sbV8.x, Math.Max(sbV9.x, sbV10.x)) < sbV11.x || Math.Min(sbV8.x, Math.Min(sbV9.x, sbV10.x)) > sbV12.x || Math.Max(sbV8.y, Math.Max(sbV9.y, sbV10.y)) < sbV11.y || Math.Min(sbV8.y, Math.Min(sbV9.y, sbV10.y)) > sbV12.y || Math.Max(sbV8.z, Math.Max(sbV9.z, sbV10.z)) < sbV11.z || Math.Min(sbV8.z, Math.Min(sbV9.z, sbV10.z)) > sbV12.z)
					{
						continue;
					}
				}
				bool nearH = false;
				if (flag2)
				{
					nearH = true;
					if (handBox != null)
					{
						SbV3 sbV13 = handBox[0];
						SbV3 sbV14 = handBox[1];
						float r = ((num21 == 1f) ? body.TriReach[num23] : (body.TriReach[num23] * num21)) + slack;
						nearH = nearBoneH[n] && Math.Max(sbV8.x, Math.Max(sbV9.x, sbV10.x)) >= sbV13.x && Math.Min(sbV8.x, Math.Min(sbV9.x, sbV10.x)) <= sbV14.x && Math.Max(sbV8.y, Math.Max(sbV9.y, sbV10.y)) >= sbV13.y && Math.Min(sbV8.y, Math.Min(sbV9.y, sbV10.y)) <= sbV14.y && Math.Max(sbV8.z, Math.Max(sbV9.z, sbV10.z)) >= sbV13.z && Math.Min(sbV8.z, Math.Min(sbV9.z, sbV10.z)) <= sbV14.z && ReceiverNear(sbV8.x, sbV8.y, sbV8.z, r, hand: true);
					}
				}
				AddTriangle(num36, num37, num38, num27, flag ? Cp.HandPass : Cp.ArmPass, flag, flag2, Cp.HandPass, nearH);
			}
		}
	}

	private void FillBounded(SbSurfaceBody body, float[] M, int bi, float[] share, SbV3 kl, SbV3 kh, SbSkinBound sbd)
	{
		int boneCount = body.BoneCount;
		int chunks = sbd.Chunks;
		float[] infBox = sbd.InfBox;
		float[] array = sbBox;
		float[] array2 = sbAcc;
		bool any = false;
		bool flag = false;
		Open(array2);
		for (int i = 0; i < boneCount; i++)
		{
			if (!(infBox[6 * i] > infBox[6 * i + 3]))
			{
				if (!SbSkinBound.Carry(M, i, infBox, 6 * i, array, 0))
				{
					flag = true;
				}
				Join(array2, array);
				any = true;
			}
		}
		if (!flag && !sbd.Wild)
		{
			SbSkinBound.Scale(any, array2, sbd.SumLo, sbd.SumHi);
			if (!SbSkinBound.Meets(array2, kl, kh))
			{
				return;
			}
		}
		bool flag2 = (!flag && SbSkinBound.Inside(array2, kl, kh)) || sbd.Wild;
		if (sbBone.Length < boneCount)
		{
			sbBone = new bool[boneCount];
		}
		if (sbChunk.Length < chunks)
		{
			sbChunk = new bool[chunks];
		}
		bool flag3 = flag2;
		int[] chunkStart = sbd.ChunkStart;
		int[] chunkBone = sbd.ChunkBone;
		float[] chunkBox = sbd.ChunkBox;
		float[] chunkS = sbd.ChunkS;
		for (int j = 0; j < chunks; j++)
		{
			if (flag2)
			{
				sbChunk[j] = true;
				continue;
			}
			bool any2 = false;
			bool flag4 = false;
			Open(array2);
			for (int k = chunkStart[j]; k < chunkStart[j + 1]; k++)
			{
				if (!(chunkBox[6 * k] > chunkBox[6 * k + 3]))
				{
					if (!SbSkinBound.Carry(M, chunkBone[k], chunkBox, 6 * k, array, 0))
					{
						flag4 = true;
					}
					Join(array2, array);
					any2 = true;
				}
			}
			bool flag5 = flag4;
			if (!flag4)
			{
				SbSkinBound.Scale(any2, array2, chunkS[2 * j], chunkS[2 * j + 1]);
				flag5 = SbSkinBound.Meets(array2, kl, kh);
			}
			sbChunk[j] = flag5;
			flag3 = flag3 || flag5;
		}
		if (!flag3)
		{
			return;
		}
		int[] boneChunkStart = sbd.BoneChunkStart;
		int[] boneChunks = sbd.BoneChunks;
		for (int l = 0; l < boneCount; l++)
		{
			bool flag6 = false;
			for (int m = boneChunkStart[l]; m < boneChunkStart[l + 1]; m++)
			{
				if (flag6)
				{
					break;
				}
				flag6 = sbChunk[boneChunks[m]];
			}
			sbBone[l] = flag6;
		}
		if (map.Length < body.Count)
		{
			map = new int[body.Count];
		}
		for (int n = 0; n < body.Count; n++)
		{
			map[n] = -1;
		}
		float[] array3 = ((body.Hand != null && body.Hand.Length == body.Count && body.Count > 0) ? body.Hand : null);
		int[] triChunk = sbd.TriChunk;
		for (int num = 0; num < boneCount; num++)
		{
			if (!sbBone[num])
			{
				continue;
			}
			for (int num2 = body.BoneTriStart[num]; num2 < body.BoneTriStart[num + 1]; num2++)
			{
				int num3 = body.BoneTris[num2];
				if (!sbChunk[triChunk[num3]])
				{
					continue;
				}
				int num4 = body.Tri[3 * num3];
				int num5 = body.Tri[3 * num3 + 1];
				int num6 = body.Tri[3 * num3 + 2];
				float num7 = share[body.Part[num4]];
				if (!(num7 <= 0f))
				{
					float num8 = ((array3 != null) ? array3[num4] : 0f);
					float num9 = ((array3 != null) ? array3[num5] : 0f);
					float num10 = ((array3 != null) ? array3[num6] : 0f);
					bool flag7 = ((array3 == null) ? (body.Part[num4] == 0) : (num8 >= 1f && num9 >= 1f && num10 >= 1f));
					bool flag8 = array3 != null && !flag7 && (num8 > 0f || num9 > 0f || num10 > 0f);
					int num11 = Skin(body, num4, M, bi);
					int num12 = Skin(body, num5, M, bi);
					int num13 = Skin(body, num6, M, bi);
					SbV3 sbV = V[num11];
					SbV3 sbV2 = V[num12];
					SbV3 sbV3 = V[num13];
					if (!(Math.Max(sbV.x, Math.Max(sbV2.x, sbV3.x)) < kl.x) && !(Math.Min(sbV.x, Math.Min(sbV2.x, sbV3.x)) > kh.x) && !(Math.Max(sbV.y, Math.Max(sbV2.y, sbV3.y)) < kl.y) && !(Math.Min(sbV.y, Math.Min(sbV2.y, sbV3.y)) > kh.y) && !(Math.Max(sbV.z, Math.Max(sbV2.z, sbV3.z)) < kl.z) && !(Math.Min(sbV.z, Math.Min(sbV2.z, sbV3.z)) > kh.z))
					{
						AddTriangle(num11, num12, num13, num7, flag7 ? Cp.HandPass : Cp.ArmPass, flag7, flag8, Cp.HandPass, flag8);
					}
				}
			}
		}
	}

	private static void Open(float[] U)
	{
		U[0] = (U[1] = (U[2] = float.MaxValue));
		U[3] = (U[4] = (U[5] = float.MinValue));
	}

	private static void Join(float[] U, float[] C)
	{
		for (int i = 0; i < 3; i++)
		{
			if (C[i] < U[i])
			{
				U[i] = C[i];
			}
			if (C[3 + i] > U[3 + i])
			{
				U[3 + i] = C[3 + i];
			}
		}
	}

	private int Skin(SbSurfaceBody body, int j, float[] M, int bi)
	{
		if (map[j] >= 0)
		{
			return map[j];
		}
		SbV3 sbV = body.Bind[j];
		float num = 0f;
		float num2 = 0f;
		float num3 = 0f;
		for (int i = 0; i < 4; i++)
		{
			float num4 = body.Bw[4 * j + i];
			int num5 = body.Bi[4 * j + i];
			if (!(num4 <= 0f) && num5 >= 0)
			{
				int num6 = 12 * num5;
				num += num4 * (M[num6] * sbV.x + M[num6 + 1] * sbV.y + M[num6 + 2] * sbV.z + M[num6 + 3]);
				num2 += num4 * (M[num6 + 4] * sbV.x + M[num6 + 5] * sbV.y + M[num6 + 6] * sbV.z + M[num6 + 7]);
				num3 += num4 * (M[num6 + 8] * sbV.x + M[num6 + 9] * sbV.y + M[num6 + 10] * sbV.z + M[num6 + 11]);
			}
		}
		float[] hand = body.Hand;
		int num7 = AddVertex(new SbV3(num, num2, num3), bi, j, (hand != null && j < hand.Length) ? hand[j] : ((float)((body.Part[j] == 0) ? 1 : 0)));
		map[j] = num7;
		return num7;
	}

	internal void LoadRaw(SbV3[] v, SbV3[] n, SbV3[] vl, int nv, int[] t, float[] share, float[] pass, int nt, float[] vHand = null, byte[] tFlags = null, float[] passH = null)
	{
		int vertexCount = VertexCount;
		for (int i = 0; i < nv; i++)
		{
			int num = AddVertex(v[i], -3, i, (vHand != null) ? vHand[i] : 0f);
			nrm[num] = n[i];
			vel[num] = vl[i];
		}
		for (int j = 0; j < nt; j++)
		{
			if (tFlags != null)
			{
				AddTriangle(vertexCount + t[3 * j], vertexCount + t[3 * j + 1], vertexCount + t[3 * j + 2], share[j], pass[j], (tFlags[j] & 1) != 0, (tFlags[j] & 2) != 0, passH[j], (tFlags[j] & 4) != 0);
			}
			else
			{
				AddTriangle(vertexCount + t[3 * j], vertexCount + t[3 * j + 1], vertexCount + t[3 * j + 2], share[j], pass[j], pass[j] > 1.3f);
			}
		}
	}

	internal byte HandFlags(int k)
	{
		return (byte)((THand[k] ? 1u : 0u) | (TBlend[k] ? 2u : 0u) | (TNearH[k] ? 4u : 0u));
	}

	internal void ExportHits(SbV3[] n, SbV3[] vl)
	{
		for (int i = 0; i < VertexCount; i++)
		{
			Hit(i);
			n[i] = nrm[i];
			vl[i] = vel[i];
		}
	}

	private void Hit(int v)
	{
		if (hitStamp[v] == hitNow)
		{
			return;
		}
		if (srcBody[v] == -3)
		{
			hitStamp[v] = hitNow;
			return;
		}
		if (srcBody[v] == -2)
		{
			vel[v] = default(SbV3);
			hitStamp[v] = hitNow;
			return;
		}
		if (srcBody[v] < 0)
		{
			nrm[v] = default(SbV3);
			vel[v] = default(SbV3);
			hitStamp[v] = hitNow;
			return;
		}
		int num = srcBody[v];
		int num2 = srcVert[v];
		SbSurfaceBody sbSurfaceBody = bodies[num];
		float[] array = bodyM[num];
		float[] array2 = bodyMp[num];
		float[] array3 = bodyML[num];
		float num3 = bodyInv[num];
		SbV3 sbV = sbSurfaceBody.Bind[num2];
		SbV3 sbV2 = sbSurfaceBody.BindN[num2];
		float num4 = 0f;
		float num5 = 0f;
		float num6 = 0f;
		float num7 = 0f;
		float num8 = 0f;
		float num9 = 0f;
		float num10 = 0f;
		float num11 = 0f;
		float num12 = 0f;
		for (int i = 0; i < 4; i++)
		{
			float num13 = sbSurfaceBody.Bw[4 * num2 + i];
			int num14 = sbSurfaceBody.Bi[4 * num2 + i];
			if (!(num13 <= 0f) && num14 >= 0)
			{
				int num15 = 12 * num14;
				num7 += num13 * (array3[num15] * sbV2.x + array3[num15 + 1] * sbV2.y + array3[num15 + 2] * sbV2.z);
				num8 += num13 * (array3[num15 + 4] * sbV2.x + array3[num15 + 5] * sbV2.y + array3[num15 + 6] * sbV2.z);
				num9 += num13 * (array3[num15 + 8] * sbV2.x + array3[num15 + 9] * sbV2.y + array3[num15 + 10] * sbV2.z);
				if (array2 != null)
				{
					num4 += num13 * (array2[num15] * sbV.x + array2[num15 + 1] * sbV.y + array2[num15 + 2] * sbV.z + array2[num15 + 3]);
					num5 += num13 * (array2[num15 + 4] * sbV.x + array2[num15 + 5] * sbV.y + array2[num15 + 6] * sbV.z + array2[num15 + 7]);
					num6 += num13 * (array2[num15 + 8] * sbV.x + array2[num15 + 9] * sbV.y + array2[num15 + 10] * sbV.z + array2[num15 + 11]);
					num10 += num13 * (array[num15] * sbV.x + array[num15 + 1] * sbV.y + array[num15 + 2] * sbV.z + array[num15 + 3]);
					num11 += num13 * (array[num15 + 4] * sbV.x + array[num15 + 5] * sbV.y + array[num15 + 6] * sbV.z + array[num15 + 7]);
					num12 += num13 * (array[num15 + 8] * sbV.x + array[num15 + 9] * sbV.y + array[num15 + 10] * sbV.z + array[num15 + 11]);
				}
			}
		}
		float num16 = (float)Math.Sqrt(num7 * num7 + num8 * num8 + num9 * num9);
		nrm[v] = ((num16 > 1E-12f) ? new SbV3(num7 / num16, num8 / num16, num9 / num16) : default(SbV3));
		vel[v] = ((array2 != null && num3 > 0f) ? new SbV3((num10 - num4) * num3, (num11 - num5) * num3, (num12 - num6) * num3) : default(SbV3));
		hitStamp[v] = hitNow;
	}

	internal void Build(float cellSize, float units, int maxCells, bool near, SbContactPar par, SbV3 clipLo, SbV3 clipHi)
	{
		this.clipLo = clipLo;
		this.clipHi = clipHi;
		clipOn = true;
		try
		{
			Build(cellSize, units, maxCells, near, par);
		}
		finally
		{
			clipOn = false;
		}
	}

	internal void Build(float cellSize, float units, int maxCells = 32, bool near = true, SbContactPar par = null)
	{
		long timestamp = Stopwatch.GetTimestamp();
		if (TriangleCount == 0)
		{
			gx = (gy = (gz = 0));
			return;
		}
		float num = float.MaxValue;
		float num2 = float.MaxValue;
		float num3 = float.MaxValue;
		float num4 = float.MinValue;
		float num5 = float.MinValue;
		float num6 = float.MinValue;
		for (int i = 0; i < VertexCount; i++)
		{
			SbV3 sbV = V[i];
			if (sbV.x < num)
			{
				num = sbV.x;
			}
			if (sbV.x > num4)
			{
				num4 = sbV.x;
			}
			if (sbV.y < num2)
			{
				num2 = sbV.y;
			}
			if (sbV.y > num5)
			{
				num5 = sbV.y;
			}
			if (sbV.z < num3)
			{
				num3 = sbV.z;
			}
			if (sbV.z > num6)
			{
				num6 = sbV.z;
			}
		}
		Lo = new SbV3(num, num2, num3);
		Hi = new SbV3(num4, num5, num6);
		if (clipOn)
		{
			Lo = new SbV3(Math.Max(num, clipLo.x), Math.Max(num2, clipLo.y), Math.Max(num3, clipLo.z));
			Hi = new SbV3(Math.Max(Lo.x, Math.Min(num4, clipHi.x)), Math.Max(Lo.y, Math.Min(num5, clipHi.y)), Math.Max(Lo.z, Math.Min(num6, clipHi.z)));
		}
		float num7 = ReachM * units;
		g0 = Lo - new SbV3(num7, num7, num7);
		SbV3 sbV2 = Hi - Lo + new SbV3(2f * num7, 2f * num7, 2f * num7);
		float num8 = Math.Max(sbV2.x, Math.Max(sbV2.y, sbV2.z));
		cell = Math.Max(cellSize, num8 / (float)maxCells);
		invCell = 1f / cell;
		gx = Math.Max(1, (int)Math.Ceiling(sbV2.x * invCell + 0.0001f));
		gy = Math.Max(1, (int)Math.Ceiling(sbV2.y * invCell + 0.0001f));
		gz = Math.Max(1, (int)Math.Ceiling(sbV2.z * invCell + 0.0001f));
		int num9 = gx * gy * gz;
		if (cellCount.Length < num9)
		{
			cellCount = new int[num9 + num9 / 4];
			cellStart = new int[cellCount.Length];
			nUsed = 0;
		}
		else
		{
			for (int j = 0; j < nUsed; j++)
			{
				cellCount[cellUsed[j]] = 0;
			}
			nUsed = 0;
		}
		if (tri9.Length < 9 * TriangleCount)
		{
			tri9 = new float[9 * TriangleCount + 288];
			rng = new int[6 * TriangleCount + 192];
		}
		if (tsph.Length < 4 * TriangleCount)
		{
			tsph = new float[4 * TriangleCount + 128];
		}
		sphCount = TriangleCount;
		float ox = g0.x;
		float oy = g0.y;
		float oz = g0.z;
		float ic = invCell;
		int gxx = gx;
		int gyy = gy;
		int gzz = gz;
		SbContactPar.For(par, 0, TriangleCount, 128, delegate(int k0, int k1, int w)
		{
			for (int num51 = k0; num51 < k1; num51++)
			{
				SbV3 sbV3 = V[T[3 * num51]];
				SbV3 sbV4 = V[T[3 * num51 + 1]];
				SbV3 sbV5 = V[T[3 * num51 + 2]];
				int num52 = 9 * num51;
				float num53 = (sbV3.x + sbV4.x + sbV5.x) * (1f / 3f);
				float num54 = (sbV3.y + sbV4.y + sbV5.y) * (1f / 3f);
				float num55 = (sbV3.z + sbV4.z + sbV5.z) * (1f / 3f);
				float val7 = (sbV3.x - num53) * (sbV3.x - num53) + (sbV3.y - num54) * (sbV3.y - num54) + (sbV3.z - num55) * (sbV3.z - num55);
				float val8 = (sbV4.x - num53) * (sbV4.x - num53) + (sbV4.y - num54) * (sbV4.y - num54) + (sbV4.z - num55) * (sbV4.z - num55);
				float val9 = (sbV5.x - num53) * (sbV5.x - num53) + (sbV5.y - num54) * (sbV5.y - num54) + (sbV5.z - num55) * (sbV5.z - num55);
				int num56 = 4 * num51;
				tsph[num56] = num53;
				tsph[num56 + 1] = num54;
				tsph[num56 + 2] = num55;
				tsph[num56 + 3] = 1.0001f * (float)Math.Sqrt(Math.Max(val7, Math.Max(val8, val9)));
				tri9[num52] = sbV3.x;
				tri9[num52 + 1] = sbV3.y;
				tri9[num52 + 2] = sbV3.z;
				tri9[num52 + 3] = sbV4.x - sbV3.x;
				tri9[num52 + 4] = sbV4.y - sbV3.y;
				tri9[num52 + 5] = sbV4.z - sbV3.z;
				tri9[num52 + 6] = sbV5.x - sbV3.x;
				tri9[num52 + 7] = sbV5.y - sbV3.y;
				tri9[num52 + 8] = sbV5.z - sbV3.z;
				float num57 = ((sbV3.x < sbV4.x) ? ((sbV3.x < sbV5.x) ? sbV3.x : sbV5.x) : ((sbV4.x < sbV5.x) ? sbV4.x : sbV5.x));
				float num58 = ((sbV3.x > sbV4.x) ? ((sbV3.x > sbV5.x) ? sbV3.x : sbV5.x) : ((sbV4.x > sbV5.x) ? sbV4.x : sbV5.x));
				float num59 = ((sbV3.y < sbV4.y) ? ((sbV3.y < sbV5.y) ? sbV3.y : sbV5.y) : ((sbV4.y < sbV5.y) ? sbV4.y : sbV5.y));
				float num60 = ((sbV3.y > sbV4.y) ? ((sbV3.y > sbV5.y) ? sbV3.y : sbV5.y) : ((sbV4.y > sbV5.y) ? sbV4.y : sbV5.y));
				float num61 = ((sbV3.z < sbV4.z) ? ((sbV3.z < sbV5.z) ? sbV3.z : sbV5.z) : ((sbV4.z < sbV5.z) ? sbV4.z : sbV5.z));
				float num62 = ((sbV3.z > sbV4.z) ? ((sbV3.z > sbV5.z) ? sbV3.z : sbV5.z) : ((sbV4.z > sbV5.z) ? sbV4.z : sbV5.z));
				int num63 = Clamp((int)((num57 - ox) * ic), gxx);
				int num64 = Clamp((int)((num58 - ox) * ic), gxx);
				int num65 = Clamp((int)((num59 - oy) * ic), gyy);
				int num66 = Clamp((int)((num60 - oy) * ic), gyy);
				int num67 = Clamp((int)((num61 - oz) * ic), gzz);
				int num68 = Clamp((int)((num62 - oz) * ic), gzz);
				int num69 = 6 * num51;
				rng[num69] = num63;
				rng[num69 + 1] = num64;
				rng[num69 + 2] = num65;
				rng[num69 + 3] = num66;
				rng[num69 + 4] = num67;
				rng[num69 + 5] = num68;
			}
		});
		for (int l = 0; l < TriangleCount; l++)
		{
			int num10 = 6 * l;
			int num11 = rng[num10];
			int num12 = rng[num10 + 1];
			int num13 = rng[num10 + 2];
			int num14 = rng[num10 + 3];
			int num15 = rng[num10 + 4];
			int num16 = rng[num10 + 5];
			for (int m = num15; m <= num16; m++)
			{
				for (int n = num13; n <= num14; n++)
				{
					int num17 = (m * gy + n) * gx;
					for (int num18 = num11; num18 <= num12; num18++)
					{
						if (cellCount[num17 + num18]++ == 0)
						{
							if (nUsed == cellUsed.Length)
							{
								Array.Resize(ref cellUsed, Math.Max(256, 2 * nUsed));
							}
							cellUsed[nUsed++] = num17 + num18;
						}
					}
				}
			}
		}
		int num19 = 0;
		for (int num20 = 0; num20 < nUsed; num20++)
		{
			int num21 = cellUsed[num20];
			num19 += cellCount[num21];
			cellStart[num21] = num19;
		}
		if (cellTris.Length < num19)
		{
			cellTris = new int[num19 + num19 / 4 + 16];
		}
		for (int num22 = TriangleCount - 1; num22 >= 0; num22--)
		{
			int num23 = 6 * num22;
			int num24 = rng[num23];
			int num25 = rng[num23 + 1];
			int num26 = rng[num23 + 2];
			int num27 = rng[num23 + 3];
			int num28 = rng[num23 + 4];
			int num29 = rng[num23 + 5];
			for (int num30 = num28; num30 <= num29; num30++)
			{
				for (int num31 = num26; num31 <= num27; num31++)
				{
					int num32 = (num30 * gy + num31) * gx;
					for (int num33 = num24; num33 <= num25; num33++)
					{
						cellTris[--cellStart[num32 + num33]] = num22;
					}
				}
			}
		}
		if (stamp.Length < TriangleCount)
		{
			stamp = new int[TriangleCount + TriangleCount / 2 + 16];
			stampNow = 0;
		}
		long timestamp3 = Stopwatch.GetTimestamp();
		nearBuilt = near;
		if (!near)
		{
			BuildMs = (float)((double)(Stopwatch.GetTimestamp() - timestamp) * 1000.0 / (double)Stopwatch.Frequency);
			return;
		}
		ox2 = 2 * gx;
		oy2 = 2 * gy;
		oz2 = 2 * gz;
		int num34 = ox2 * oy2 * oz2;
		if (occ.Length < num34)
		{
			occ = new byte[num34];
		}
		else
		{
			Array.Clear(occ, 0, num34);
		}
		float num35 = 2f * invCell;
		for (int num36 = 0; num36 < TriangleCount; num36++)
		{
			int num37 = 9 * num36;
			float num38 = tri9[num37];
			float num39 = tri9[num37 + 1];
			float num40 = tri9[num37 + 2];
			float val = num38 + tri9[num37 + 3];
			float val2 = num39 + tri9[num37 + 4];
			float val3 = num40 + tri9[num37 + 5];
			float val4 = num38 + tri9[num37 + 6];
			float val5 = num39 + tri9[num37 + 7];
			float val6 = num40 + tri9[num37 + 8];
			int num41 = Clamp((int)((Math.Min(num38, Math.Min(val, val4)) - ox) * num35), ox2);
			int num42 = Clamp((int)((Math.Max(num38, Math.Max(val, val4)) - ox) * num35), ox2);
			int num43 = Clamp((int)((Math.Min(num39, Math.Min(val2, val5)) - oy) * num35), oy2);
			int num44 = Clamp((int)((Math.Max(num39, Math.Max(val2, val5)) - oy) * num35), oy2);
			int num45 = Clamp((int)((Math.Min(num40, Math.Min(val3, val6)) - oz) * num35), oz2);
			int num46 = Clamp((int)((Math.Max(num40, Math.Max(val3, val6)) - oz) * num35), oz2);
			for (int num47 = num45; num47 <= num46; num47++)
			{
				for (int num48 = num43; num48 <= num44; num48++)
				{
					int num49 = (num47 * oy2 + num48) * ox2;
					for (int num50 = num41; num50 <= num42; num50++)
					{
						occ[num49 + num50] = 1;
					}
				}
			}
		}
		DiagReachMs += (double)(Stopwatch.GetTimestamp() - timestamp3) * 1000.0 / (double)Stopwatch.Frequency;
		BuildMs = (float)((double)(Stopwatch.GetTimestamp() - timestamp) * 1000.0 / (double)Stopwatch.Frequency);
	}

	private static void GrowAxis(byte[] src, byte[] dst, int gx, int gy, int gz, int r, int axis)
	{
		int num = axis switch
		{
			1 => gy, 
			0 => gx, 
			_ => gz, 
		};
		int num2 = axis switch
		{
			1 => gx, 
			0 => 1, 
			_ => gx * gy, 
		};
		int num3 = ((axis == 0) ? gy : gx);
		int num4 = ((axis == 2) ? gy : gz);
		for (int i = 0; i < num4; i++)
		{
			for (int j = 0; j < num3; j++)
			{
				int num5 = axis switch
				{
					1 => i * gx * gy + j, 
					0 => (i * gy + j) * gx, 
					_ => i * gx + j, 
				};
				int num6 = 0;
				for (int k = 0; k < Math.Min(num, r); k++)
				{
					num6 += src[num5 + k * num2];
				}
				for (int l = 0; l < num; l++)
				{
					if (l + r < num)
					{
						num6 += src[num5 + (l + r) * num2];
					}
					if (l - r - 1 >= 0)
					{
						num6 -= src[num5 + (l - r - 1) * num2];
					}
					dst[num5 + l * num2] = ((num6 > 0) ? ((byte)1) : ((byte)0));
				}
			}
		}
	}

	private static int Clamp(int i, int n)
	{
		if (i >= 0)
		{
			if (i < n)
			{
				return i;
			}
			return n - 1;
		}
		return 0;
	}

	private static SbV3 Min(SbV3 a, SbV3 b)
	{
		return new SbV3(Math.Min(a.x, b.x), Math.Min(a.y, b.y), Math.Min(a.z, b.z));
	}

	private static SbV3 Max(SbV3 a, SbV3 b)
	{
		return new SbV3(Math.Max(a.x, b.x), Math.Max(a.y, b.y), Math.Max(a.z, b.z));
	}

	internal bool Near(SbV3 c, float r)
	{
		if (TriangleCount == 0 || gx == 0)
		{
			return false;
		}
		if (!nearBuilt)
		{
			return true;
		}
		SbV3 sbV = c - g0;
		float num = 2f * invCell;
		int num2 = (int)Math.Floor((sbV.x - r) * num);
		int num3 = (int)Math.Floor((sbV.x + r) * num);
		int num4 = (int)Math.Floor((sbV.y - r) * num);
		int num5 = (int)Math.Floor((sbV.y + r) * num);
		int num6 = (int)Math.Floor((sbV.z - r) * num);
		int num7 = (int)Math.Floor((sbV.z + r) * num);
		if (num3 < 0 || num5 < 0 || num7 < 0 || num2 >= ox2 || num4 >= oy2 || num6 >= oz2)
		{
			return false;
		}
		if (num2 < 0)
		{
			num2 = 0;
		}
		if (num4 < 0)
		{
			num4 = 0;
		}
		if (num6 < 0)
		{
			num6 = 0;
		}
		if (num3 >= ox2)
		{
			num3 = ox2 - 1;
		}
		if (num5 >= oy2)
		{
			num5 = oy2 - 1;
		}
		if (num7 >= oz2)
		{
			num7 = oz2 - 1;
		}
		for (int i = num6; i <= num7; i++)
		{
			for (int j = num4; j <= num5; j++)
			{
				for (int k = num2; k <= num3; k++)
				{
					if (occ[(i * oy2 + j) * ox2 + k] != 0)
					{
						return true;
					}
				}
			}
		}
		return false;
	}

	internal bool NearCells(SbV3 c, float r)
	{
		if (TriangleCount == 0 || gx == 0)
		{
			return false;
		}
		SbV3 sbV = c - g0;
		int num = (int)Math.Floor((sbV.x - r) * invCell);
		int num2 = (int)Math.Floor((sbV.x + r) * invCell);
		int num3 = (int)Math.Floor((sbV.y - r) * invCell);
		int num4 = (int)Math.Floor((sbV.y + r) * invCell);
		int num5 = (int)Math.Floor((sbV.z - r) * invCell);
		int num6 = (int)Math.Floor((sbV.z + r) * invCell);
		if (num2 < 0 || num4 < 0 || num6 < 0 || num >= gx || num3 >= gy || num5 >= gz)
		{
			return false;
		}
		if (num < 0)
		{
			num = 0;
		}
		if (num3 < 0)
		{
			num3 = 0;
		}
		if (num5 < 0)
		{
			num5 = 0;
		}
		if (num2 >= gx)
		{
			num2 = gx - 1;
		}
		if (num4 >= gy)
		{
			num4 = gy - 1;
		}
		if (num6 >= gz)
		{
			num6 = gz - 1;
		}
		for (int i = num5; i <= num6; i++)
		{
			for (int j = num3; j <= num4; j++)
			{
				for (int k = num; k <= num2; k++)
				{
					int num7 = (i * gy + j) * gx + k;
					if (cellCount[num7] > 0)
					{
						return true;
					}
				}
			}
		}
		return false;
	}

	internal bool Ray(SbV3 p, SbV3 n, float dmax, float units, float ahead, out float depth, out float fade, out SbV3 entry, out SbV3 normal, out SbV3 velocity, out float share)
	{
		depth = 0f;
		fade = 1f;
		entry = (normal = (velocity = default(SbV3)));
		share = 1f;
		if (TriangleCount == 0 || gx == 0)
		{
			return false;
		}
		if (++stampNow == int.MaxValue)
		{
			Array.Clear(stamp, 0, stamp.Length);
			stampNow = 1;
		}
		int m = 0;
		float num = Math.Min(dmax, WalkM(units));
		Walk(p, n, 0f - num, ahead, ref m);
		bool flag = false;
		bool flag2 = false;
		for (int i = 0; i < m; i++)
		{
			if (cf[i] >= 0f || ct[i] >= ahead)
			{
				continue;
			}
			flag = true;
			bool flag3 = false;
			for (int j = 0; j < m; j++)
			{
				if (cf[j] > 0f && ct[j] > ct[i])
				{
					flag3 = true;
					break;
				}
			}
			if (!flag3)
			{
				flag2 = true;
			}
		}
		if (!flag)
		{
			return false;
		}
		bool num2 = OpenArm(m, ct, cf, ctri, ahead);
		if (flag2)
		{
			Walk(p, n, ahead, dmax, ref m);
		}
		int num3 = m;
		float num4 = dmax;
		if (num2)
		{
			num4 = Math.Max(Math.Max(ahead, dmax), ArmMaxEntryMm * 0.001f * units);
			if (++stampNow == int.MaxValue)
			{
				Array.Clear(stamp, 0, stamp.Length);
				stampNow = 1;
			}
			Walk(p, n, ahead, num4, ref m);
		}
		if (m == 0)
		{
			return false;
		}
		for (int k = 0; k < m; k++)
		{
			cLate[k] = k >= num3;
		}
		for (int l = 1; l < m; l++)
		{
			float num5 = ct[l];
			float num6 = cf[l];
			float num7 = cu[l];
			float num8 = cv[l];
			int num9 = ctri[l];
			bool flag4 = cLate[l];
			int num10 = l - 1;
			while (num10 >= 0 && ct[num10] > num5)
			{
				ct[num10 + 1] = ct[num10];
				cf[num10 + 1] = cf[num10];
				cu[num10 + 1] = cu[num10];
				cv[num10 + 1] = cv[num10];
				ctri[num10 + 1] = ctri[num10];
				cLate[num10 + 1] = cLate[num10];
				num10--;
			}
			ct[num10 + 1] = num5;
			cf[num10 + 1] = num6;
			cu[num10 + 1] = num7;
			cv[num10 + 1] = num8;
			ctri[num10 + 1] = num9;
			cLate[num10 + 1] = flag4;
		}
		PassDepths pass = Pass;
		float from = pass.From;
		float to = pass.To;
		float num11 = float.MinValue;
		float num12 = 1f;
		int num13 = -1;
		float num14 = from * units;
		float num15 = to * units;
		for (int num16 = 0; num16 < m; num16++)
		{
			if (cf[num16] >= 0f || ct[num16] >= ahead)
			{
				continue;
			}
			float num17 = TPass[ctri[num16]];
			bool flag5 = !THand[ctri[num16]];
			float num18 = (flag5 ? num4 : dmax);
			for (int num19 = num16 + 1; num19 < m; num19++)
			{
				if (cf[num19] > 0f && (flag5 || !cLate[num19]))
				{
					num18 = ct[num19];
					break;
				}
			}
			float num26;
			if (TBlend[ctri[num16]])
			{
				float num20 = HitHand(ctri[num16], cu[num16], cv[num16]);
				float num21 = TPassH[ctri[num16]];
				float num22 = dmax;
				for (int num23 = num16 + 1; num23 < m; num23++)
				{
					if (cf[num23] > 0f && !cLate[num23])
					{
						num22 = ct[num23];
						break;
					}
				}
				float fade2;
				float num24 = ((num20 < 1f && GateArm(0f - ct[num16], 0f - num18, num17, units, out fade2)) ? fade2 : 0f);
				float num25 = ((num20 > 0f && TNearH[ctri[num16]] && 0f - ct[num16] <= EntryM * units * num21) ? MidFade(-0.5f * (ct[num16] + num22), num14, num15, num21) : 0f);
				num26 = (1f - num20) * num24 + num20 * num25;
				if (!(num26 > 0f))
				{
					continue;
				}
			}
			else
			{
				float fade3 = 1f;
				if (flag5)
				{
					if (!Gate(ctri[num16], 0f - ct[num16], 0f - num18, num17, units, out fade3))
					{
						continue;
					}
				}
				else if (0f - ct[num16] > EntryM * units * num17)
				{
					continue;
				}
				num26 = 1f;
				if (!flag5)
				{
					num26 = (-0.5f * (ct[num16] + num18) - num14 * num17) / ((num15 - num14) * num17);
					num26 = ((num26 <= 0f) ? 1f : ((num26 >= 1f) ? 0f : (1f - num26 * num26 * (3f - 2f * num26))));
				}
				num26 *= fade3;
			}
			float num27 = ((ct[num16] < 0f) ? ((0f - ct[num16]) * num26) : (0f - ct[num16]));
			if (num27 > num11 && (ct[num16] >= 0f || num26 > 0f))
			{
				num11 = num27;
				num12 = num26;
				num13 = num16;
			}
		}
		if (num13 < 0)
		{
			return false;
		}
		int num28 = ctri[num13];
		int num29 = T[3 * num28];
		int num30 = T[3 * num28 + 1];
		int num31 = T[3 * num28 + 2];
		float num32 = cu[num13];
		float num33 = cv[num13];
		float num34 = 1f - num32 - num33;
		depth = 0f - ct[num13];
		fade = num12;
		entry = p + n * ct[num13];
		Hit(num29);
		Hit(num30);
		Hit(num31);
		SbV3 sbV = nrm[num29] * num34 + nrm[num30] * num32 + nrm[num31] * num33;
		float num35 = (float)Math.Sqrt(sbV.Sqr);
		normal = ((num35 > 1E-09f) ? (sbV / num35) : (n * -1f));
		velocity = vel[num29] * num34 + vel[num30] * num32 + vel[num31] * num33;
		share = TShare[num28];
		return true;
	}

	internal bool Closest(SbV3 p, float r, int hint, out float gap, out SbV3 point, out SbV3 normal, out int tri, Query qr = null)
	{
		Query query = qr ?? shared;
		gap = 0f;
		point = (normal = default(SbV3));
		tri = -1;
		if (TriangleCount == 0 || gx == 0 || float.IsNaN(r))
		{
			return false;
		}
		if (query.qStamp.Length < TriangleCount)
		{
			query.qStamp = new int[TriangleCount + TriangleCount / 2 + 16];
			query.qNow = 0;
		}
		if (++query.qNow == int.MaxValue)
		{
			Array.Clear(query.qStamp, 0, query.qStamp.Length);
			query.qNow = 1;
		}
		int[] qStamp = query.qStamp;
		int qNow = query.qNow;
		float best = r * r;
		float bu = 0f;
		float bv = 0f;
		{
			if (hint >= 0 && hint < TriangleCount)
			{
				float u;
				float v;
				float num = PointTri(p, hint, out u, out v);
				qStamp[hint] = qNow;
				if (num < best)
				{
					best = num;
					tri = hint;
					bu = u;
					bv = v;
				}
			}
			float num2 = (float)Math.Sqrt(best);
			SbV3 sbV = p - g0;
			float num3 = ((tri < 0) ? Math.Min(num2, Math.Max(cell, 0.25f * num2)) : num2);
			while (true)
			{
				if (!(sbV.x + num3 < 0f) && !(sbV.y + num3 < 0f) && !(sbV.z + num3 < 0f) && !(sbV.x - num3 > (float)gx * cell) && !(sbV.y - num3 > (float)gy * cell) && !(sbV.z - num3 > (float)gz * cell))
				{
					int num4 = Clamp((int)Math.Floor((sbV.x - num3) * invCell), gx);
					int num5 = Clamp((int)Math.Floor((sbV.x + num3) * invCell), gx);
					int num6 = Clamp((int)Math.Floor((sbV.y - num3) * invCell), gy);
					int num7 = Clamp((int)Math.Floor((sbV.y + num3) * invCell), gy);
					int num8 = Clamp((int)Math.Floor((sbV.z - num3) * invCell), gz);
					int num9 = Clamp((int)Math.Floor((sbV.z + num3) * invCell), gz);
					float[] array = tsph;
					float num10 = (float)Math.Sqrt(best);
					for (int i = num8; i <= num9; i++)
					{
						float num11 = g0.z + (float)i * cell - p.z;
						num11 = ((num11 > 0f) ? num11 : (p.z - (g0.z + (float)(i + 1) * cell)));
						if (num11 < 0f)
						{
							num11 = 0f;
						}
						for (int j = num6; j <= num7; j++)
						{
							float num12 = g0.y + (float)j * cell - p.y;
							num12 = ((num12 > 0f) ? num12 : (p.y - (g0.y + (float)(j + 1) * cell)));
							if (num12 < 0f)
							{
								num12 = 0f;
							}
							for (int k = num4; k <= num5; k++)
							{
								float num13 = g0.x + (float)k * cell - p.x;
								num13 = ((num13 > 0f) ? num13 : (p.x - (g0.x + (float)(k + 1) * cell)));
								if (num13 < 0f)
								{
									num13 = 0f;
								}
								if (num13 * num13 + num12 * num12 + num11 * num11 > best)
								{
									continue;
								}
								int num14 = (i * gy + j) * gx + k;
								int l = cellStart[num14];
								for (int num15 = l + cellCount[num14]; l < num15; l++)
								{
									int num16 = cellTris[l];
									if (qStamp[num16] == qNow)
									{
										continue;
									}
									qStamp[num16] = qNow;
									int num17 = 4 * num16;
									float num18 = p.x - array[num17];
									float num19 = p.y - array[num17 + 1];
									float num20 = p.z - array[num17 + 2];
									float num21 = num10 + array[num17 + 3];
									if (!(num18 * num18 + num19 * num19 + num20 * num20 > num21 * num21))
									{
										float u2;
										float v2;
										float num22 = PointTri(p, num16, out u2, out v2);
										if (num22 < best)
										{
											best = num22;
											num10 = (float)Math.Sqrt(best);
											tri = num16;
											bu = u2;
											bv = v2;
										}
									}
								}
							}
						}
					}
				}
				if ((tri >= 0 && best <= num3 * num3) || num3 >= num2)
				{
					break;
				}
				num3 = Math.Min(num2, 2f * num3);
			}
		}
		if (tri < 0)
		{
			return false;
		}
		int num23 = 9 * tri;
		point = new SbV3(tri9[num23] + tri9[num23 + 3] * bu + tri9[num23 + 6] * bv, tri9[num23 + 1] + tri9[num23 + 4] * bu + tri9[num23 + 7] * bv, tri9[num23 + 2] + tri9[num23 + 5] * bu + tri9[num23 + 8] * bv);
		int num24 = T[3 * tri];
		int num25 = T[3 * tri + 1];
		int num26 = T[3 * tri + 2];
		Hit(num24);
		Hit(num25);
		Hit(num26);
		SbV3 sbV2 = nrm[num24] * (1f - bu - bv) + nrm[num25] * bu + nrm[num26] * bv;
		float num27 = (float)Math.Sqrt(sbV2.Sqr);
		if (num27 > 1E-09f)
		{
			normal = sbV2 * (1f / num27);
		}
		else
		{
			SbV3 sbV3 = new SbV3(tri9[num23 + 4] * tri9[num23 + 8] - tri9[num23 + 5] * tri9[num23 + 7], tri9[num23 + 5] * tri9[num23 + 6] - tri9[num23 + 3] * tri9[num23 + 8], tri9[num23 + 3] * tri9[num23 + 7] - tri9[num23 + 4] * tri9[num23 + 6]);
			float num28 = (float)Math.Sqrt(sbV3.Sqr);
			normal = ((num28 > 1E-20f) ? (sbV3 * (1f / num28)) : new SbV3(0f, 0f, 1f));
		}
		gap = SbV3.Dot(p - point, normal);
		return true;
	}

	internal bool LineNeed(SbV3 p, SbV3 n, float dmax, float units, float faceZero, float faceFull, out float need, out float depth, Query qr = null)
	{
		Query query = qr ?? shared;
		need = 0f;
		depth = 0f;
		if (TriangleCount == 0 || gx == 0)
		{
			return false;
		}
		if (query.stamp.Length < TriangleCount)
		{
			query.stamp = new int[TriangleCount + TriangleCount / 2 + 16];
			query.stampNow = 0;
		}
		if (++query.stampNow == int.MaxValue)
		{
			Array.Clear(query.stamp, 0, query.stamp.Length);
			query.stampNow = 1;
		}
		float[] array = query.ct;
		float[] array2 = query.cf;
		float[] array3 = query.cu;
		float[] array4 = query.cv;
		int[] array5 = query.ctri;
		int m = 0;
		float num = WalkM(units);
		WalkQ(p, n, 0f - num, 0f, ref m, query);
		if (m == 0)
		{
			return false;
		}
		if (++query.stampNow == int.MaxValue)
		{
			Array.Clear(query.stamp, 0, query.stamp.Length);
			query.stampNow = 1;
		}
		float num2 = UpM * units;
		WalkQ(p, n, 0f, num2, ref m, query);
		float num3 = num2;
		if (OpenArm(m, array, array2, array5, 0f))
		{
			num3 = Math.Max(num2, ArmMaxEntryMm * 0.001f * units);
			if (++query.stampNow == int.MaxValue)
			{
				Array.Clear(query.stamp, 0, query.stamp.Length);
				query.stampNow = 1;
			}
			WalkQ(p, n, num2, num3, ref m, query);
		}
		for (int i = 1; i < m; i++)
		{
			float num4 = array[i];
			float num5 = array2[i];
			float num6 = array3[i];
			float num7 = array4[i];
			int num8 = array5[i];
			int num9 = i - 1;
			while (num9 >= 0 && array[num9] > num4)
			{
				array[num9 + 1] = array[num9];
				array2[num9 + 1] = array2[num9];
				array3[num9 + 1] = array3[num9];
				array4[num9 + 1] = array4[num9];
				array5[num9 + 1] = array5[num9];
				num9--;
			}
			array[num9 + 1] = num4;
			array2[num9 + 1] = num5;
			array3[num9 + 1] = num6;
			array4[num9 + 1] = num7;
			array5[num9 + 1] = num8;
		}
		PassDepths pass = Pass;
		float from = pass.From;
		float to = pass.To;
		float num10 = from * units;
		float num11 = to * units;
		float num12 = 0f;
		float num13 = 0f;
		for (int j = 0; j < m; j++)
		{
			if (array2[j] >= 0f || array[j] >= 0f)
			{
				continue;
			}
			float num14 = TPass[array5[j]];
			float num15 = 0f - array[j];
			bool flag = !THand[array5[j]];
			float num16 = (flag ? num3 : num2);
			for (int k = j + 1; k < m; k++)
			{
				if (array2[k] > 0f)
				{
					num16 = array[k];
					break;
				}
			}
			float num17 = num16;
			if (!flag && num16 > num2)
			{
				num16 = num2;
			}
			float num18 = 1f;
			bool flag2 = TBlend[array5[j]];
			float fade3;
			if (flag2)
			{
				float num19 = HitHand(array5[j], array3[j], array4[j]);
				float pk = TPassH[array5[j]];
				float num20 = ((num17 > num2) ? num2 : num17);
				float fade;
				float num21 = ((num19 < 1f && GateArm(num15, 0f - num17, num14, units, out fade)) ? (fade * Chord(num17 - array[j], units)) : 0f);
				float fade2;
				float num22 = ((num19 > 0f && TNearH[array5[j]] && GateHand(num15, pk, units, out fade2)) ? (fade2 * MidFade(-0.5f * (array[j] + num20), num10, num11, pk) * Chord(num20 - array[j], units)) : 0f);
				fade3 = (1f - num19) * num21 + num19 * num22;
				if (!(fade3 > 0f))
				{
					continue;
				}
			}
			else
			{
				if (!Gate(array5[j], num15, 0f - num16, num14, units, out fade3))
				{
					continue;
				}
				if (!flag)
				{
					num18 = (-0.5f * (array[j] + num16) - num10 * num14) / ((num11 - num10) * num14);
					num18 = ((num18 <= 0f) ? 1f : ((num18 >= 1f) ? 0f : (1f - num18 * num18 * (3f - 2f * num18))));
				}
			}
			int num23 = array5[j];
			int num24 = T[3 * num23];
			int num25 = T[3 * num23 + 1];
			int num26 = T[3 * num23 + 2];
			float num27 = array3[j];
			float num28 = array4[j];
			float num29 = 1f - num27 - num28;
			Hit(num24);
			Hit(num25);
			Hit(num26);
			SbV3 sbV = nrm[num24] * num29 + nrm[num25] * num27 + nrm[num26] * num28;
			float num30 = (float)Math.Sqrt(sbV.Sqr);
			float num31 = ((num30 > 1E-09f) ? ((0f - (sbV.x * n.x + sbV.y * n.y + sbV.z * n.z)) / num30) : 1f);
			num31 = (num31 - faceZero) / (faceFull - faceZero);
			num31 = ((num31 <= 0f) ? 0f : ((num31 >= 1f) ? 1f : (num31 * num31 * (3f - 2f * num31))));
			float num32 = 1f;
			if (!flag2)
			{
				num32 = (num16 - array[j]) / (ChordFullM * units);
				num32 = ((num32 >= 1f) ? 1f : ((num32 <= 0f) ? 0f : (num32 * num32 * (3f - 2f * num32))));
			}
			float num33 = Sat(num15, dmax) * num18 * num31 * num32 * fade3;
			if (num33 > num12)
			{
				num12 = num33;
				num13 = num15;
			}
		}
		need = num12;
		depth = num13;
		return num12 > 0f;
	}

	internal float LineDepth(float units)
	{
		return WalkM(units);
	}

	private float WalkM(float units)
	{
		float num = EntryM * units * passMax;
		if (armPassMax > 0f)
		{
			float num2 = ArmFrontM(armPassMax) * units;
			if (num2 > num)
			{
				num = num2;
			}
		}
		return num;
	}

	private bool Gate(int t, float d, float back, float pk, float units, out float fade)
	{
		if (THand[t])
		{
			return GateHand(d, pk, units, out fade);
		}
		return GateArm(d, back, pk, units, out fade);
	}

	private static bool GateHand(float d, float pk, float units, out float fade)
	{
		fade = 0f;
		float num = EntryM * units * pk;
		if (d >= num)
		{
			return false;
		}
		float num2 = (num - d) / (0.25f * num);
		fade = ((num2 >= 1f) ? 1f : (num2 * num2 * (3f - 2f * num2)));
		return true;
	}

	private static float MidFade(float mid, float passFrom, float passTo, float pk)
	{
		float num = (mid - passFrom * pk) / ((passTo - passFrom) * pk);
		if (!(num <= 0f))
		{
			if (!(num >= 1f))
			{
				return 1f - num * num * (3f - 2f * num);
			}
			return 0f;
		}
		return 1f;
	}

	private static float Chord(float c, float units)
	{
		float num = c / (ChordFullM * units);
		if (!(num >= 1f))
		{
			if (!(num <= 0f))
			{
				return num * num * (3f - 2f * num);
			}
			return 0f;
		}
		return 1f;
	}

	private static bool GateArm(float d, float back, float pk, float units, out float fade)
	{
		fade = 0f;
		float num = ArmFrontM(pk) * units;
		if (d >= num)
		{
			return false;
		}
		float num2 = (num - d) / (0.25f * num);
		num2 = ((num2 >= 1f) ? 1f : (num2 * num2 * (3f - 2f * num2)));
		float num3 = ArmCentreMm * 0.001f * units + EntryM * units * Math.Max(0f, pk - 1f);
		float num4 = Math.Max(0.0001f, ArmCentreFadeMm * 0.001f * units);
		float num5 = (num3 - 0.5f * (d + back)) / num4;
		if (num5 <= 0f)
		{
			return false;
		}
		num5 = ((num5 >= 1f) ? 1f : (num5 * num5 * (3f - 2f * num5)));
		fade = num2 * num5;
		return fade > 0f;
	}

	private bool OpenArm(int m, float[] ct, float[] cf, int[] ctri, float top)
	{
		for (int i = 0; i < m; i++)
		{
			if (cf[i] >= 0f || ct[i] >= top || THand[ctri[i]])
			{
				continue;
			}
			bool flag = false;
			for (int j = 0; j < m; j++)
			{
				if (cf[j] > 0f && ct[j] > ct[i])
				{
					flag = true;
					break;
				}
			}
			if (!flag)
			{
				return true;
			}
		}
		return false;
	}

	internal static float Sat(float d, float c)
	{
		if (!(c > 0f))
		{
			return 0f;
		}
		float num = SatKnee * c;
		if (d <= num)
		{
			return d;
		}
		float num2 = c - num;
		if (!(num2 > 0f))
		{
			return num;
		}
		return num + num2 * (1f - (float)Math.Exp((0f - (d - num)) / num2));
	}

	private float PointTri(SbV3 p, int t, out float u, out float v)
	{
		int num = 9 * t;
		float[] array = tri9;
		float num2 = array[num];
		float num3 = array[num + 1];
		float num4 = array[num + 2];
		float num5 = array[num + 3];
		float num6 = array[num + 4];
		float num7 = array[num + 5];
		float num8 = array[num + 6];
		float num9 = array[num + 7];
		float num10 = array[num + 8];
		float num11 = p.x - num2;
		float num12 = p.y - num3;
		float num13 = p.z - num4;
		float num14 = num5 * num11 + num6 * num12 + num7 * num13;
		float num15 = num8 * num11 + num9 * num12 + num10 * num13;
		if (num14 <= 0f && num15 <= 0f)
		{
			u = 0f;
			v = 0f;
		}
		else
		{
			float num16 = num11 - num5;
			float num17 = num12 - num6;
			float num18 = num13 - num7;
			float num19 = num5 * num16 + num6 * num17 + num7 * num18;
			float num20 = num8 * num16 + num9 * num17 + num10 * num18;
			if (num19 >= 0f && num20 <= num19)
			{
				u = 1f;
				v = 0f;
			}
			else
			{
				float num21 = num14 * num20 - num19 * num15;
				if (num21 <= 0f && num14 >= 0f && num19 <= 0f)
				{
					u = num14 / (num14 - num19);
					v = 0f;
				}
				else
				{
					float num22 = num11 - num8;
					float num23 = num12 - num9;
					float num24 = num13 - num10;
					float num25 = num5 * num22 + num6 * num23 + num7 * num24;
					float num26 = num8 * num22 + num9 * num23 + num10 * num24;
					if (num26 >= 0f && num25 <= num26)
					{
						u = 0f;
						v = 1f;
					}
					else
					{
						float num27 = num25 * num15 - num14 * num26;
						if (num27 <= 0f && num15 >= 0f && num26 <= 0f)
						{
							u = 0f;
							v = num15 / (num15 - num26);
						}
						else
						{
							float num28 = num19 * num26 - num25 * num20;
							if (num28 <= 0f && num20 - num19 >= 0f && num25 - num26 >= 0f)
							{
								float num29 = (num20 - num19) / (num20 - num19 + (num25 - num26));
								u = 1f - num29;
								v = num29;
							}
							else
							{
								float num30 = 1f / (num28 + num27 + num21);
								u = num27 * num30;
								v = num21 * num30;
							}
						}
					}
				}
			}
		}
		float num31 = num2 + num5 * u + num8 * v - p.x;
		float num32 = num3 + num6 * u + num9 * v - p.y;
		float num33 = num4 + num7 * u + num10 * v - p.z;
		return num31 * num31 + num32 * num32 + num33 * num33;
	}

	private void Walk(SbV3 p, SbV3 n, float from, float to, ref int m)
	{
		float t = from;
		float t2 = to;
		if (!Slab(p.x, n.x, Lo.x, Hi.x, ref t, ref t2) || !Slab(p.y, n.y, Lo.y, Hi.y, ref t, ref t2) || !Slab(p.z, n.z, Lo.z, Hi.z, ref t, ref t2))
		{
			return;
		}
		float num = p.x + n.x * t - g0.x;
		float num2 = p.y + n.y * t - g0.y;
		float num3 = p.z + n.z * t - g0.z;
		int num4 = Clamp((int)(num * invCell), gx);
		int num5 = Clamp((int)(num2 * invCell), gy);
		int num6 = Clamp((int)(num3 * invCell), gz);
		int num7 = ((n.x > 0f) ? 1 : (-1));
		int num8 = ((n.y > 0f) ? 1 : (-1));
		int num9 = ((n.z > 0f) ? 1 : (-1));
		float num10 = Math.Abs(n.x);
		float num11 = Math.Abs(n.y);
		float num12 = Math.Abs(n.z);
		float num13 = ((num10 > 1E-09f) ? (cell / num10) : float.MaxValue);
		float num14 = ((num11 > 1E-09f) ? (cell / num11) : float.MaxValue);
		float num15 = ((num12 > 1E-09f) ? (cell / num12) : float.MaxValue);
		float num16 = ((num10 > 1E-09f) ? (t + ((num7 > 0) ? ((float)(num4 + 1) * cell - num) : (num - (float)num4 * cell)) / num10) : float.MaxValue);
		float num17 = ((num11 > 1E-09f) ? (t + ((num8 > 0) ? ((float)(num5 + 1) * cell - num2) : (num2 - (float)num5 * cell)) / num11) : float.MaxValue);
		float num18 = ((num12 > 1E-09f) ? (t + ((num9 > 0) ? ((float)(num6 + 1) * cell - num3) : (num3 - (float)num6 * cell)) / num12) : float.MaxValue);
		float x = p.x;
		float y = p.y;
		float z = p.z;
		float x2 = n.x;
		float y2 = n.y;
		float z2 = n.z;
		float[] array = tri9;
		int[] array2 = stamp;
		int num19 = stampNow;
		for (int i = 0; i < 4 * (gx + gy + gz) + 8; i++)
		{
			int num20 = (num6 * gy + num5) * gx + num4;
			int j = cellStart[num20];
			for (int num21 = j + cellCount[num20]; j < num21; j++)
			{
				int num22 = cellTris[j];
				if (array2[num22] == num19)
				{
					continue;
				}
				array2[num22] = num19;
				int num23 = 9 * num22;
				float num24 = array[num23 + 3];
				float num25 = array[num23 + 4];
				float num26 = array[num23 + 5];
				float num27 = array[num23 + 6];
				float num28 = array[num23 + 7];
				float num29 = array[num23 + 8];
				float num30 = y2 * num29 - z2 * num28;
				float num31 = z2 * num27 - x2 * num29;
				float num32 = x2 * num28 - y2 * num27;
				float num33 = num24 * num30 + num25 * num31 + num26 * num32;
				if (num33 > -1E-12f && num33 < 1E-12f)
				{
					continue;
				}
				float num34 = 1f / num33;
				float num35 = x - array[num23];
				float num36 = y - array[num23 + 1];
				float num37 = z - array[num23 + 2];
				float num38 = (num35 * num30 + num36 * num31 + num37 * num32) * num34;
				if (num38 < 0f || num38 > 1f)
				{
					continue;
				}
				float num39 = num36 * num26 - num37 * num25;
				float num40 = num37 * num24 - num35 * num26;
				float num41 = num35 * num25 - num36 * num24;
				float num42 = (x2 * num39 + y2 * num40 + z2 * num41) * num34;
				if (!(num42 < 0f) && !(num38 + num42 > 1f))
				{
					float num43 = (num27 * num39 + num28 * num40 + num29 * num41) * num34;
					if (!(num43 < from) && !(num43 > to) && m < 48)
					{
						ct[m] = num43;
						cf[m] = 0f - num33;
						ctri[m] = num22;
						cu[m] = num38;
						cv[m] = num42;
						m++;
					}
				}
			}
			if (num16 <= num17 && num16 <= num18)
			{
				if (num16 > t2)
				{
					break;
				}
				num4 += num7;
				if (num4 < 0 || num4 >= gx)
				{
					break;
				}
				num16 += num13;
			}
			else if (num17 <= num18)
			{
				if (num17 > t2)
				{
					break;
				}
				num5 += num8;
				if (num5 < 0 || num5 >= gy)
				{
					break;
				}
				num17 += num14;
			}
			else
			{
				if (num18 > t2)
				{
					break;
				}
				num6 += num9;
				if (num6 < 0 || num6 >= gz)
				{
					break;
				}
				num18 += num15;
			}
		}
	}

	internal void PrepareQueries(SbContactPar par = null)
	{
		PrepGridMs = (PrepHitMs = 0f);
		if (TriangleCount == 0 || gx == 0)
		{
			return;
		}
		long timestamp = Stopwatch.GetTimestamp();
		SbContactPar.For(par, 0, VertexCount, 512, delegate(int a, int e, int w)
		{
			for (int i = a; i < e; i++)
			{
				Hit(i);
			}
		});
		long timestamp2 = Stopwatch.GetTimestamp();
		double num = 1000.0 / (double)Stopwatch.Frequency;
		PrepHitMs = (float)((double)(timestamp2 - timestamp) * num);
	}

	private void WalkQ(SbV3 p, SbV3 n, float from, float to, ref int m, Query q)
	{
		float t = from;
		float t2 = to;
		if (!Slab(p.x, n.x, Lo.x, Hi.x, ref t, ref t2) || !Slab(p.y, n.y, Lo.y, Hi.y, ref t, ref t2) || !Slab(p.z, n.z, Lo.z, Hi.z, ref t, ref t2))
		{
			return;
		}
		float num = p.x + n.x * t - g0.x;
		float num2 = p.y + n.y * t - g0.y;
		float num3 = p.z + n.z * t - g0.z;
		int num4 = Clamp((int)(num * invCell), gx);
		int num5 = Clamp((int)(num2 * invCell), gy);
		int num6 = Clamp((int)(num3 * invCell), gz);
		int num7 = ((n.x > 0f) ? 1 : (-1));
		int num8 = ((n.y > 0f) ? 1 : (-1));
		int num9 = ((n.z > 0f) ? 1 : (-1));
		float num10 = Math.Abs(n.x);
		float num11 = Math.Abs(n.y);
		float num12 = Math.Abs(n.z);
		float num13 = ((num10 > 1E-09f) ? (cell / num10) : float.MaxValue);
		float num14 = ((num11 > 1E-09f) ? (cell / num11) : float.MaxValue);
		float num15 = ((num12 > 1E-09f) ? (cell / num12) : float.MaxValue);
		float num16 = ((num10 > 1E-09f) ? (t + ((num7 > 0) ? ((float)(num4 + 1) * cell - num) : (num - (float)num4 * cell)) / num10) : float.MaxValue);
		float num17 = ((num11 > 1E-09f) ? (t + ((num8 > 0) ? ((float)(num5 + 1) * cell - num2) : (num2 - (float)num5 * cell)) / num11) : float.MaxValue);
		float num18 = ((num12 > 1E-09f) ? (t + ((num9 > 0) ? ((float)(num6 + 1) * cell - num3) : (num3 - (float)num6 * cell)) / num12) : float.MaxValue);
		float x = p.x;
		float y = p.y;
		float z = p.z;
		float x2 = n.x;
		float y2 = n.y;
		float z2 = n.z;
		float[] array = tri9;
		int[] array2 = q.stamp;
		int num19 = q.stampNow;
		float[] array3 = q.ct;
		float[] array4 = q.cf;
		float[] array5 = q.cu;
		float[] array6 = q.cv;
		int[] array7 = q.ctri;
		for (int i = 0; i < 4 * (gx + gy + gz) + 8; i++)
		{
			int num20 = (num6 * gy + num5) * gx + num4;
			int j = cellStart[num20];
			for (int num21 = j + cellCount[num20]; j < num21; j++)
			{
				int num22 = cellTris[j];
				if (array2[num22] == num19)
				{
					continue;
				}
				array2[num22] = num19;
				int num23 = 9 * num22;
				float num24 = array[num23 + 3];
				float num25 = array[num23 + 4];
				float num26 = array[num23 + 5];
				float num27 = array[num23 + 6];
				float num28 = array[num23 + 7];
				float num29 = array[num23 + 8];
				float num30 = y2 * num29 - z2 * num28;
				float num31 = z2 * num27 - x2 * num29;
				float num32 = x2 * num28 - y2 * num27;
				float num33 = num24 * num30 + num25 * num31 + num26 * num32;
				if (num33 > -1E-12f && num33 < 1E-12f)
				{
					continue;
				}
				float num34 = 1f / num33;
				float num35 = x - array[num23];
				float num36 = y - array[num23 + 1];
				float num37 = z - array[num23 + 2];
				float num38 = (num35 * num30 + num36 * num31 + num37 * num32) * num34;
				if (num38 < 0f || num38 > 1f)
				{
					continue;
				}
				float num39 = num36 * num26 - num37 * num25;
				float num40 = num37 * num24 - num35 * num26;
				float num41 = num35 * num25 - num36 * num24;
				float num42 = (x2 * num39 + y2 * num40 + z2 * num41) * num34;
				if (!(num42 < 0f) && !(num38 + num42 > 1f))
				{
					float num43 = (num27 * num39 + num28 * num40 + num29 * num41) * num34;
					if (!(num43 < from) && !(num43 > to) && m < 48)
					{
						array3[m] = num43;
						array4[m] = 0f - num33;
						array7[m] = num22;
						array5[m] = num38;
						array6[m] = num42;
						m++;
					}
				}
			}
			if (num16 <= num17 && num16 <= num18)
			{
				if (num16 > t2)
				{
					break;
				}
				num4 += num7;
				if (num4 < 0 || num4 >= gx)
				{
					break;
				}
				num16 += num13;
			}
			else if (num17 <= num18)
			{
				if (num17 > t2)
				{
					break;
				}
				num5 += num8;
				if (num5 < 0 || num5 >= gy)
				{
					break;
				}
				num17 += num14;
			}
			else
			{
				if (num18 > t2)
				{
					break;
				}
				num6 += num9;
				if (num6 < 0 || num6 >= gz)
				{
					break;
				}
				num18 += num15;
			}
		}
	}

	internal void TagFrom(int t0, int tag)
	{
		if (TriTag.Length < TriangleCount)
		{
			Array.Resize(ref TriTag, TriangleCount + TriangleCount / 2 + 16);
		}
		for (int i = t0; i < TriangleCount; i++)
		{
			TriTag[i] = tag;
		}
	}

	internal int TagOf(int tri)
	{
		if (tri < 0 || tri >= TriangleCount || tri >= TriTag.Length)
		{
			return 0;
		}
		return TriTag[tri];
	}

	internal bool FirstExit(SbV3 p, SbV3 d, float maxT, Query q, int only, out float t, out SbV3 point, out SbV3 normal, out bool entered, out int tag)
	{
		t = 0f;
		point = (normal = default(SbV3));
		entered = false;
		tag = 0;
		if (TriangleCount == 0 || gx == 0 || !(maxT > 0f))
		{
			return false;
		}
		float t2 = 0f;
		float t3 = maxT;
		if (!Slab(p.x, d.x, Lo.x, Hi.x, ref t2, ref t3) || !Slab(p.y, d.y, Lo.y, Hi.y, ref t2, ref t3) || !Slab(p.z, d.z, Lo.z, Hi.z, ref t2, ref t3))
		{
			return false;
		}
		q.EnsureStamp(TriangleCount);
		if (++q.stampNow == int.MaxValue)
		{
			Array.Clear(q.stamp, 0, q.stamp.Length);
			q.stampNow = 1;
		}
		float num = p.x + d.x * t2 - g0.x;
		float num2 = p.y + d.y * t2 - g0.y;
		float num3 = p.z + d.z * t2 - g0.z;
		int num4 = Clamp((int)(num * invCell), gx);
		int num5 = Clamp((int)(num2 * invCell), gy);
		int num6 = Clamp((int)(num3 * invCell), gz);
		int num7 = ((d.x > 0f) ? 1 : (-1));
		int num8 = ((d.y > 0f) ? 1 : (-1));
		int num9 = ((d.z > 0f) ? 1 : (-1));
		float num10 = Math.Abs(d.x);
		float num11 = Math.Abs(d.y);
		float num12 = Math.Abs(d.z);
		float num13 = ((num10 > 1E-09f) ? (cell / num10) : float.MaxValue);
		float num14 = ((num11 > 1E-09f) ? (cell / num11) : float.MaxValue);
		float num15 = ((num12 > 1E-09f) ? (cell / num12) : float.MaxValue);
		float num16 = ((num10 > 1E-09f) ? (t2 + ((num7 > 0) ? ((float)(num4 + 1) * cell - num) : (num - (float)num4 * cell)) / num10) : float.MaxValue);
		float num17 = ((num11 > 1E-09f) ? (t2 + ((num8 > 0) ? ((float)(num5 + 1) * cell - num2) : (num2 - (float)num5 * cell)) / num11) : float.MaxValue);
		float num18 = ((num12 > 1E-09f) ? (t2 + ((num9 > 0) ? ((float)(num6 + 1) * cell - num3) : (num3 - (float)num6 * cell)) / num12) : float.MaxValue);
		float x = p.x;
		float y = p.y;
		float z = p.z;
		float x2 = d.x;
		float y2 = d.y;
		float z2 = d.z;
		float[] array = tri9;
		int[] array2 = q.stamp;
		int num19 = q.stampNow;
		int num20 = -1;
		float num21 = float.MaxValue;
		float num22 = 0f;
		float num23 = 0f;
		float num24 = float.MaxValue;
		bool flag = only != 0 && TriTag.Length >= TriangleCount;
		for (int i = 0; i < 4 * (gx + gy + gz) + 8; i++)
		{
			int num25 = (num6 * gy + num5) * gx + num4;
			int j = cellStart[num25];
			for (int num26 = j + cellCount[num25]; j < num26; j++)
			{
				int num27 = cellTris[j];
				if (array2[num27] == num19)
				{
					continue;
				}
				array2[num27] = num19;
				if (flag && TriTag[num27] != only)
				{
					continue;
				}
				int num28 = 9 * num27;
				float num29 = array[num28 + 3];
				float num30 = array[num28 + 4];
				float num31 = array[num28 + 5];
				float num32 = array[num28 + 6];
				float num33 = array[num28 + 7];
				float num34 = array[num28 + 8];
				float num35 = y2 * num34 - z2 * num33;
				float num36 = z2 * num32 - x2 * num34;
				float num37 = x2 * num33 - y2 * num32;
				float num38 = num29 * num35 + num30 * num36 + num31 * num37;
				if (num38 > -1E-12f && num38 < 1E-12f)
				{
					continue;
				}
				float num39 = 1f / num38;
				float num40 = x - array[num28];
				float num41 = y - array[num28 + 1];
				float num42 = z - array[num28 + 2];
				float num43 = (num40 * num35 + num41 * num36 + num42 * num37) * num39;
				if (num43 < 0f || num43 > 1f)
				{
					continue;
				}
				float num44 = num41 * num31 - num42 * num30;
				float num45 = num42 * num29 - num40 * num31;
				float num46 = num40 * num30 - num41 * num29;
				float num47 = (x2 * num44 + y2 * num45 + z2 * num46) * num39;
				if (num47 < 0f || num43 + num47 > 1f)
				{
					continue;
				}
				float num48 = (num32 * num44 + num33 * num45 + num34 * num46) * num39;
				if (num48 < 0f || num48 > maxT)
				{
					continue;
				}
				if (0f - num38 > 0f)
				{
					if (num48 < num21)
					{
						num21 = num48;
						num20 = num27;
						num22 = num43;
						num23 = num47;
					}
				}
				else if (num48 < num24)
				{
					num24 = num48;
				}
			}
			float num49 = Math.Min(num16, Math.Min(num17, num18));
			if (num20 >= 0 && num49 > num21)
			{
				break;
			}
			if (num16 <= num17 && num16 <= num18)
			{
				if (num16 > t3)
				{
					break;
				}
				num4 += num7;
				if (num4 < 0 || num4 >= gx)
				{
					break;
				}
				num16 += num13;
			}
			else if (num17 <= num18)
			{
				if (num17 > t3)
				{
					break;
				}
				num5 += num8;
				if (num5 < 0 || num5 >= gy)
				{
					break;
				}
				num17 += num14;
			}
			else
			{
				if (num18 > t3)
				{
					break;
				}
				num6 += num9;
				if (num6 < 0 || num6 >= gz)
				{
					break;
				}
				num18 += num15;
			}
		}
		if (num20 < 0)
		{
			return false;
		}
		entered = num24 < num21;
		tag = TagOf(num20);
		int num50 = T[3 * num20];
		int num51 = T[3 * num20 + 1];
		int num52 = T[3 * num20 + 2];
		Hit(num50);
		Hit(num51);
		Hit(num52);
		SbV3 sbV = nrm[num50] * (1f - num22 - num23) + nrm[num51] * num22 + nrm[num52] * num23;
		float num53 = (float)Math.Sqrt(sbV.Sqr);
		int num54 = 9 * num20;
		SbV3 sbV2 = new SbV3(tri9[num54 + 4] * tri9[num54 + 8] - tri9[num54 + 5] * tri9[num54 + 7], tri9[num54 + 5] * tri9[num54 + 6] - tri9[num54 + 3] * tri9[num54 + 8], tri9[num54 + 3] * tri9[num54 + 7] - tri9[num54 + 4] * tri9[num54 + 6]);
		float num55 = (float)Math.Sqrt(sbV2.Sqr);
		SbV3 sbV3 = ((num53 > 1E-09f) ? (sbV * (1f / num53)) : ((num55 > 1E-20f) ? (sbV2 * (1f / num55)) : d));
		if (SbV3.Dot(sbV3, d) <= 0f)
		{
			sbV3 = ((num55 > 1E-20f) ? (sbV2 * (1f / num55)) : d);
		}
		t = num21;
		point = p + d * num21;
		normal = sbV3;
		return true;
	}

	private static bool Slab(float p, float d, float lo, float hi, ref float t0, ref float t1)
	{
		if (Math.Abs(d) < 1E-09f)
		{
			if (p >= lo)
			{
				return p <= hi;
			}
			return false;
		}
		float num = (lo - p) / d;
		float num2 = (hi - p) / d;
		if (num > num2)
		{
			float num3 = num;
			num = num2;
			num2 = num3;
		}
		if (num > t0)
		{
			t0 = num;
		}
		if (num2 < t1)
		{
			t1 = num2;
		}
		return t0 <= t1;
	}
}
