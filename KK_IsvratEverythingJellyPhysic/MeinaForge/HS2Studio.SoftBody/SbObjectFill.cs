using System;

namespace HS2Studio.SoftBody;

internal static class SbObjectFill
{
	internal static float SheetHalfMm = 2f;

	internal static float SkinSlackM = 0.1f;

	internal static readonly float[] Shares = MakeShares();

	private static float[] MakeShares()
	{
		return new float[16]
		{
			0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f,
			0f, 1f, 0f, 0f, 0f, 0f
		};
	}

	internal static int Fill(SbObjectFrame f, SbSurfaceSet set, SbV3 lo, SbV3 hi, int receiver, float[] lead, float pass, float units, SbObjectScratch s)
	{
		s.Objects = (s.Triangles = (s.Skinned = 0));
		if (f == null || set == null)
		{
			return 0;
		}
		int triangleCount = set.TriangleCount;
		for (int i = 0; i < f.Count; i++)
		{
			SbObjectFrame.Item item = f.Items[i];
			if (item == null || (item.Owner != 0 && item.Owner == receiver && !item.OwnOk))
			{
				continue;
			}
			bool flag = lead != null && lead[12] > 0f;
			if (item.Mesh != null && !flag && (item.Lo.x > hi.x || item.Hi.x < lo.x || item.Lo.y > hi.y || item.Hi.y < lo.y || item.Lo.z > hi.z || item.Hi.z < lo.z))
			{
				continue;
			}
			int triangleCount2 = set.TriangleCount;
			if (item.Mesh != null)
			{
				if (Rigid(item, set, lo, hi, lead, pass, units, s) > 0)
				{
					s.Objects++;
				}
			}
			else if (item.Body != null)
			{
				int triangleCount3 = set.TriangleCount;
				int vertexCount = set.VertexCount;
				int bodyCount = set.BodyCount;
				float num = SkinSlackM * units;
				s.Keep[0] = lo;
				s.Keep[1] = hi;
				set.Fill(item.Body, item.M, item.Mp, item.InvDt, new SbV3(lo.x - num, lo.y - num, lo.z - num), new SbV3(hi.x + num, hi.y + num, hi.z + num), Shares, num, lead, null, s.Keep);
				if (set.TriangleCount > triangleCount3)
				{
					s.Objects++;
					s.Skinned++;
				}
				else
				{
					set.RollBack(vertexCount, bodyCount);
				}
			}
			if (set.TriangleCount > triangleCount2)
			{
				set.TagFrom(triangleCount2, (item.Id != 0) ? item.Id : (i + 1));
			}
		}
		s.Triangles = set.TriangleCount - triangleCount;
		return s.Triangles;
	}

	private static int Rigid(SbObjectFrame.Item it, SbSurfaceSet set, SbV3 lo, SbV3 hi, float[] lead, float pass, float units, SbObjectScratch s)
	{
		SbObjectMesh mesh = it.Mesh;
		float[] m = it.M;
		float[] mp = it.Mp;
		float[] array = m;
		if (lead != null && lead[12] > 0f)
		{
			array = s.Led;
			float num = lead[12];
			for (int i = 0; i < 3; i++)
			{
				float num2 = lead[4 * i];
				float num3 = lead[4 * i + 1];
				float num4 = lead[4 * i + 2];
				for (int j = 0; j < 4; j++)
				{
					float num5 = num2 * mp[j] + num3 * mp[4 + j] + num4 * mp[8 + j] + ((j == 3) ? lead[4 * i + 3] : 0f);
					int num6 = 4 * i + j;
					array[num6] = m[num6] + num * (m[num6] - num5);
				}
			}
		}
		double num7 = array[0];
		double num8 = array[1];
		double num9 = array[2];
		double num10 = array[4];
		double num11 = array[5];
		double num12 = array[6];
		double num13 = array[8];
		double num14 = array[9];
		double num15 = array[10];
		double num16 = num11 * num15 - num12 * num14;
		double num17 = 0.0 - (num10 * num15 - num12 * num13);
		double num18 = num10 * num14 - num11 * num13;
		double num19 = num7 * num16 + num8 * num17 + num9 * num18;
		if (!(Math.Abs(num19) > 1E-30))
		{
			return 0;
		}
		double num20 = 1.0 / num19;
		double num21 = num16 * num20;
		double num22 = (0.0 - (num8 * num15 - num9 * num14)) * num20;
		double num23 = (num8 * num12 - num9 * num11) * num20;
		double num24 = num17 * num20;
		double num25 = (num7 * num15 - num9 * num13) * num20;
		double num26 = (0.0 - (num7 * num12 - num9 * num10)) * num20;
		double num27 = num18 * num20;
		double num28 = (0.0 - (num7 * num14 - num8 * num13)) * num20;
		double num29 = (num7 * num11 - num8 * num10) * num20;
		bool flag = num19 < 0.0;
		float num30 = ((mesh.Sheets > 0) ? (SheetHalfMm * 0.001f * units) : 0f);
		float num31 = (mesh.Lo.x + mesh.Hi.x) * 0.5f;
		float num32 = (mesh.Lo.y + mesh.Hi.y) * 0.5f;
		float num33 = (mesh.Lo.z + mesh.Hi.z) * 0.5f;
		float num34 = (mesh.Hi.x - mesh.Lo.x) * 0.5f;
		float num35 = (mesh.Hi.y - mesh.Lo.y) * 0.5f;
		float num36 = (mesh.Hi.z - mesh.Lo.z) * 0.5f;
		float num37 = array[0] * num31 + array[1] * num32 + array[2] * num33 + array[3];
		float num38 = array[4] * num31 + array[5] * num32 + array[6] * num33 + array[7];
		float num39 = array[8] * num31 + array[9] * num32 + array[10] * num33 + array[11];
		float num40 = Math.Abs(array[0]) * num34 + Math.Abs(array[1]) * num35 + Math.Abs(array[2]) * num36 + num30;
		float num41 = Math.Abs(array[4]) * num34 + Math.Abs(array[5]) * num35 + Math.Abs(array[6]) * num36 + num30;
		float num42 = Math.Abs(array[8]) * num34 + Math.Abs(array[9]) * num35 + Math.Abs(array[10]) * num36 + num30;
		if (num37 - num40 > hi.x || num37 + num40 < lo.x || num38 - num41 > hi.y || num38 + num41 < lo.y || num39 - num42 > hi.z || num39 + num42 < lo.z)
		{
			return 0;
		}
		float num43 = ((mesh.Sheets > 0) ? (SheetHalfMm * 0.001f * units) : 0f);
		SbV3 lo2 = new SbV3(float.MaxValue, float.MaxValue, float.MaxValue);
		SbV3 hi2 = new SbV3(float.MinValue, float.MinValue, float.MinValue);
		for (int k = 0; k < 8; k++)
		{
			double num44 = ((((uint)k & (true ? 1u : 0u)) != 0) ? (hi.x + num43) : (lo.x - num43)) - array[3];
			double num45 = ((((uint)k & 2u) != 0) ? (hi.y + num43) : (lo.y - num43)) - array[7];
			double num46 = ((((uint)k & 4u) != 0) ? (hi.z + num43) : (lo.z - num43)) - array[11];
			float val = (float)(num21 * num44 + num22 * num45 + num23 * num46);
			float val2 = (float)(num24 * num44 + num25 * num45 + num26 * num46);
			float val3 = (float)(num27 * num44 + num28 * num45 + num29 * num46);
			lo2 = new SbV3(Math.Min(lo2.x, val), Math.Min(lo2.y, val2), Math.Min(lo2.z, val3));
			hi2 = new SbV3(Math.Max(hi2.x, val), Math.Max(hi2.y, val2), Math.Max(hi2.z, val3));
		}
		int num47 = mesh.Query(lo2, hi2, ref s.Tris, s.Stack);
		if (num47 == 0)
		{
			return 0;
		}
		if (s.Map.Length < mesh.VertCount)
		{
			s.Map = new int[mesh.VertCount + mesh.VertCount / 4 + 16];
			s.Stamp = new int[s.Map.Length];
			s.Now = 0;
		}
		if (++s.Now == int.MaxValue)
		{
			Array.Clear(s.Stamp, 0, s.Stamp.Length);
			s.Now = 1;
		}
		int nv = 0;
		int num48 = 0;
		float half = SheetHalfMm * 0.001f * units;
		SbV3[] v = mesh.V;
		SbV3[] n = mesh.N;
		SbV3[] off = mesh.Off;
		int[] t = mesh.T;
		float invDt = it.InvDt;
		for (int l = 0; l < num47; l++)
		{
			int num49 = s.Tris[l];
			int j2 = t[3 * num49];
			int j3 = t[3 * num49 + 1];
			int j4 = t[3 * num49 + 2];
			int num50 = Vert(j2, ref nv, array, mp, m, v, n, off, half, invDt, num21, num22, num23, num24, num25, num26, num27, num28, num29, s);
			int num51 = Vert(j3, ref nv, array, mp, m, v, n, off, half, invDt, num21, num22, num23, num24, num25, num26, num27, num28, num29, s);
			int num52 = Vert(j4, ref nv, array, mp, m, v, n, off, half, invDt, num21, num22, num23, num24, num25, num26, num27, num28, num29, s);
			SbV3 sbV = s.V[num50];
			SbV3 sbV2 = s.V[num51];
			SbV3 sbV3 = s.V[num52];
			if (!(Math.Max(sbV.x, Math.Max(sbV2.x, sbV3.x)) < lo.x) && !(Math.Min(sbV.x, Math.Min(sbV2.x, sbV3.x)) > hi.x) && !(Math.Max(sbV.y, Math.Max(sbV2.y, sbV3.y)) < lo.y) && !(Math.Min(sbV.y, Math.Min(sbV2.y, sbV3.y)) > hi.y) && !(Math.Max(sbV.z, Math.Max(sbV2.z, sbV3.z)) < lo.z) && !(Math.Min(sbV.z, Math.Min(sbV2.z, sbV3.z)) > hi.z))
			{
				if (s.T.Length < 3 * (num48 + 1))
				{
					int num53 = Math.Max(2 * s.T.Length, 3 * (num48 + 1) + 96);
					Array.Resize(ref s.T, num53);
					Array.Resize(ref s.Sh, num53 / 3 + 1);
					Array.Resize(ref s.Ps, num53 / 3 + 1);
					Array.Resize(ref s.F, num53 / 3 + 1);
					Array.Resize(ref s.PH, num53 / 3 + 1);
				}
				s.T[3 * num48] = num50;
				s.T[3 * num48 + 1] = (flag ? num52 : num51);
				s.T[3 * num48 + 2] = (flag ? num51 : num52);
				s.Sh[num48] = 1f;
				s.Ps[num48] = pass;
				s.F[num48] = 0;
				s.PH[num48] = 0f;
				num48++;
			}
		}
		if (num48 == 0)
		{
			return 0;
		}
		set.LoadRaw(s.V, s.N, s.VV, nv, s.T, s.Sh, s.Ps, num48, s.VH, s.F, s.PH);
		return num48;
	}

	private static int Vert(int j, ref int nv, float[] L, float[] Mp, float[] M, SbV3[] V, SbV3[] N, SbV3[] Off, float half, float inv, double i00, double i01, double i02, double i10, double i11, double i12, double i20, double i21, double i22, SbObjectScratch s)
	{
		if (s.Stamp[j] == s.Now)
		{
			return s.Map[j];
		}
		SbV3 sbV = V[j];
		float num = L[0] * sbV.x + L[1] * sbV.y + L[2] * sbV.z + L[3];
		float num2 = L[4] * sbV.x + L[5] * sbV.y + L[6] * sbV.z + L[7];
		float num3 = L[8] * sbV.x + L[9] * sbV.y + L[10] * sbV.z + L[11];
		SbV3 sbV2 = N[j];
		float num4 = (float)(i00 * (double)sbV2.x + i10 * (double)sbV2.y + i20 * (double)sbV2.z);
		float num5 = (float)(i01 * (double)sbV2.x + i11 * (double)sbV2.y + i21 * (double)sbV2.z);
		float num6 = (float)(i02 * (double)sbV2.x + i12 * (double)sbV2.y + i22 * (double)sbV2.z);
		float num7 = (float)Math.Sqrt(num4 * num4 + num5 * num5 + num6 * num6);
		if (num7 > 1E-20f)
		{
			num4 /= num7;
			num5 /= num7;
			num6 /= num7;
		}
		else
		{
			num4 = 0f;
			num5 = 1f;
			num6 = 0f;
		}
		SbV3 sbV3 = Off[j];
		if (sbV3.x != 0f || sbV3.y != 0f || sbV3.z != 0f)
		{
			num += num4 * half;
			num2 += num5 * half;
			num3 += num6 * half;
		}
		float a = 0f;
		float b = 0f;
		float c = 0f;
		if (inv > 0f)
		{
			float num8 = M[0] * sbV.x + M[1] * sbV.y + M[2] * sbV.z + M[3];
			float num9 = M[4] * sbV.x + M[5] * sbV.y + M[6] * sbV.z + M[7];
			float num10 = M[8] * sbV.x + M[9] * sbV.y + M[10] * sbV.z + M[11];
			float num11 = Mp[0] * sbV.x + Mp[1] * sbV.y + Mp[2] * sbV.z + Mp[3];
			float num12 = Mp[4] * sbV.x + Mp[5] * sbV.y + Mp[6] * sbV.z + Mp[7];
			float num13 = Mp[8] * sbV.x + Mp[9] * sbV.y + Mp[10] * sbV.z + Mp[11];
			a = (num8 - num11) * inv;
			b = (num9 - num12) * inv;
			c = (num10 - num13) * inv;
		}
		if (s.V.Length <= nv)
		{
			int newSize = Math.Max(2 * s.V.Length, nv + 64);
			Array.Resize(ref s.V, newSize);
			Array.Resize(ref s.N, newSize);
			Array.Resize(ref s.VV, newSize);
			Array.Resize(ref s.VH, newSize);
		}
		s.V[nv] = new SbV3(num, num2, num3);
		s.N[nv] = new SbV3(num4, num5, num6);
		s.VV[nv] = new SbV3(a, b, c);
		s.VH[nv] = 0f;
		s.Stamp[j] = s.Now;
		s.Map[j] = nv;
		return nv++;
	}
}
