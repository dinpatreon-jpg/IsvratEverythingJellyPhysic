using System;

namespace HS2Studio.SoftBody;

internal sealed class SbSurfaceBody
{
	internal int Count;

	internal int BoneCount;

	internal int TriCount;

	internal SbV3[] Bind = new SbV3[0];

	internal SbV3[] BindN = new SbV3[0];

	internal byte[] Part = new byte[0];

	internal int[] Bi = new int[0];

	internal int[] Main = new int[0];

	/// <summary>Per vertex: its index in the body mesh (the drawn vertex it
	/// is), for the frame's deformation.</summary>
	internal int[] Src = new int[0];

	internal float[] Bw = new float[0];

	internal float[] Hand = new float[0];

	internal bool[] Pure = new bool[0];

	internal int[] Tri = new int[0];

	internal int[] BoneTriStart = new int[1];

	internal int[] BoneTris = new int[0];

	internal float[] TriReach = new float[0];

	internal SbV3[] BoneLo = new SbV3[0];

	internal SbV3[] BoneHi = new SbV3[0];

	internal bool[] BoneUsed = new bool[0];

	internal SbSkinBound Bound;

	internal static float MaxStretch2(float[] M, int o)
	{
		double num = 0.0;
		double num2 = 0.0;
		double num3 = 0.0;
		double num4 = 0.0;
		double num5 = 0.0;
		double num6 = 0.0;
		for (int i = 0; i < 3; i++)
		{
			double num7 = M[o + 4 * i];
			double num8 = M[o + 4 * i + 1];
			double num9 = M[o + 4 * i + 2];
			num += num7 * num7;
			num2 += num7 * num8;
			num3 += num7 * num9;
			num4 += num8 * num8;
			num5 += num8 * num9;
			num6 += num9 * num9;
		}
		double num10 = num2 * num2 + num3 * num3 + num5 * num5;
		if (num10 < 1E-30)
		{
			return (float)Math.Max(num, Math.Max(num4, num6));
		}
		double num11 = (num + num4 + num6) / 3.0;
		double num12 = Math.Sqrt(((num - num11) * (num - num11) + (num4 - num11) * (num4 - num11) + (num6 - num11) * (num6 - num11) + 2.0 * num10) / 6.0);
		if (num12 < 1E-15)
		{
			return (float)num11;
		}
		double num13 = (num - num11) / num12;
		double num14 = (num4 - num11) / num12;
		double num15 = (num6 - num11) / num12;
		double num16 = num2 / num12;
		double num17 = num3 / num12;
		double num18 = num5 / num12;
		double num19 = (num13 * (num14 * num15 - num18 * num18) - num16 * (num16 * num15 - num18 * num17) + num17 * (num16 * num18 - num14 * num17)) / 2.0;
		double d = ((num19 <= -1.0) ? (Math.PI / 3.0) : ((num19 >= 1.0) ? 0.0 : (Math.Acos(num19) / 3.0)));
		return (float)(num11 + 2.0 * num12 * Math.Cos(d));
	}

	internal void Index(int bones)
	{
		BoneCount = bones;
		TriCount = Tri.Length / 3;
		BoneLo = new SbV3[bones];
		BoneHi = new SbV3[bones];
		for (int i = 0; i < bones; i++)
		{
			BoneLo[i] = new SbV3(float.MaxValue, float.MaxValue, float.MaxValue);
			BoneHi[i] = new SbV3(float.MinValue, float.MinValue, float.MinValue);
		}
		BoneUsed = new bool[bones];
		for (int j = 0; j < Count; j++)
		{
			for (int k = 0; k < 4; k++)
			{
				int num = Bi[4 * j + k];
				if (num >= 0 && num < bones && Bw[4 * j + k] > 0f)
				{
					BoneUsed[num] = true;
				}
			}
		}
		for (int l = 0; l < Count; l++)
		{
			int num2 = Main[l];
			SbV3 sbV = Bind[l];
			BoneLo[num2] = new SbV3(Math.Min(BoneLo[num2].x, sbV.x), Math.Min(BoneLo[num2].y, sbV.y), Math.Min(BoneLo[num2].z, sbV.z));
			BoneHi[num2] = new SbV3(Math.Max(BoneHi[num2].x, sbV.x), Math.Max(BoneHi[num2].y, sbV.y), Math.Max(BoneHi[num2].z, sbV.z));
		}
		BoneTriStart = new int[bones + 1];
		for (int m = 0; m < TriCount; m++)
		{
			BoneTriStart[Main[Tri[3 * m]] + 1]++;
		}
		for (int n = 0; n < bones; n++)
		{
			BoneTriStart[n + 1] += BoneTriStart[n];
		}
		BoneTris = new int[TriCount];
		int[] array = (int[])BoneTriStart.Clone();
		for (int num3 = 0; num3 < TriCount; num3++)
		{
			BoneTris[array[Main[Tri[3 * num3]]]++] = num3;
		}
		TriReach = new float[TriCount];
		for (int num4 = 0; num4 < TriCount; num4++)
		{
			SbV3 sbV2 = Bind[Tri[3 * num4]];
			TriReach[num4] = (float)Math.Sqrt(Math.Max((Bind[Tri[3 * num4 + 1]] - sbV2).Sqr, (Bind[Tri[3 * num4 + 2]] - sbV2).Sqr));
		}
		BindN = new SbV3[Count];
		for (int num5 = 0; num5 < TriCount; num5++)
		{
			int num6 = Tri[3 * num5];
			int num7 = Tri[3 * num5 + 1];
			int num8 = Tri[3 * num5 + 2];
			SbV3 sbV3 = SbV3.Cross(Bind[num7] - Bind[num6], Bind[num8] - Bind[num6]);
			BindN[num6] += sbV3;
			BindN[num7] += sbV3;
			BindN[num8] += sbV3;
		}
		for (int num9 = 0; num9 < Count; num9++)
		{
			float num10 = (float)Math.Sqrt(BindN[num9].Sqr);
			BindN[num9] = ((num10 > 1E-12f) ? (BindN[num9] / num10) : default(SbV3));
		}
	}
}
