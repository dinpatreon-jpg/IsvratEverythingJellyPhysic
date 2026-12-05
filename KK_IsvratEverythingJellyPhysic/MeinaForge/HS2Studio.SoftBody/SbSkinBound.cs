using System;
using System.Collections.Generic;
using System.Text;

namespace HS2Studio.SoftBody;

internal sealed class SbSkinBound
{

	internal int Bones;

	internal int Chunks;

	internal bool Wild;

	internal float[] InfBox;

	internal float SumLo;

	internal float SumHi;

	internal int[] TriChunk;

	internal int[] ChunkStart;

	internal int[] ChunkBone;

	internal float[] ChunkBox;

	internal float[] ChunkS;

	internal int[] BoneChunkStart;

	internal int[] BoneChunks;

	internal long Bytes => 4L * (long)(InfBox.Length + TriChunk.Length + ChunkStart.Length + ChunkBone.Length + ChunkBox.Length + ChunkS.Length + BoneChunkStart.Length + BoneChunks.Length);

	internal static SbSkinBound Of(SbSurfaceBody b)
	{
		int count = b.Count;
		int boneCount = b.BoneCount;
		int num = b.Tri.Length / 3;
		SbSkinBound sbSkinBound = new SbSkinBound
		{
			Bones = boneCount,
			InfBox = new float[6 * boneCount],
			TriChunk = new int[num]
		};
		float[] infBox = sbSkinBound.InfBox;
		for (int i = 0; i < boneCount; i++)
		{
			Empty(infBox, 6 * i);
		}
		float[] array = new float[count];
		for (int j = 0; j < count; j++)
		{
			SbV3 p = b.Bind[j];
			double num2 = 0.0;
			for (int k = 0; k < 4; k++)
			{
				float num3 = b.Bw[4 * j + k];
				int num4 = b.Bi[4 * j + k];
				if (!(num3 <= 0f) && num4 >= 0 && num4 < boneCount)
				{
					if (!(Math.Abs(p.x) <= float.MaxValue) || !(Math.Abs(p.y) <= float.MaxValue) || !(Math.Abs(p.z) <= float.MaxValue))
					{
						sbSkinBound.Wild = true;
					}
					num2 += (double)num3;
					Grow(infBox, 6 * num4, p);
				}
			}
			array[j] = (float)num2;
		}
		Dictionary<string, int> dictionary = new Dictionary<string, int>();
		StringBuilder stringBuilder = new StringBuilder();
		int[] array2 = new int[12];
		List<int[]> list = new List<int[]>();
		List<List<int>> list2 = new List<List<int>>();
		float num5 = float.MaxValue;
		float num6 = float.MinValue;
		for (int l = 0; l < num; l++)
		{
			int num7 = 0;
			for (int m = 0; m < 3; m++)
			{
				int num8 = b.Tri[3 * l + m];
				if (num8 < 0 || num8 >= count)
				{
					continue;
				}
				if (array[num8] < num5)
				{
					num5 = array[num8];
				}
				if (array[num8] > num6)
				{
					num6 = array[num8];
				}
				for (int n = 0; n < 4; n++)
				{
					float num9 = b.Bw[4 * num8 + n];
					int num10 = b.Bi[4 * num8 + n];
					if (num9 <= 0f || num10 < 0 || num10 >= boneCount)
					{
						continue;
					}
					bool flag = false;
					for (int num11 = 0; num11 < num7; num11++)
					{
						if (array2[num11] == num10)
						{
							flag = true;
							break;
						}
					}
					if (!flag)
					{
						array2[num7++] = num10;
					}
				}
			}
			Array.Sort(array2, 0, num7);
			stringBuilder.Length = 0;
			for (int num12 = 0; num12 < num7; num12++)
			{
				stringBuilder.Append(array2[num12]).Append(',');
			}
			string key = stringBuilder.ToString();
			if (!dictionary.TryGetValue(key, out var value))
			{
				value = (dictionary[key] = list.Count);
				int[] array3 = new int[num7];
				Array.Copy(array2, array3, num7);
				list.Add(array3);
				list2.Add(new List<int>());
			}
			list2[value].Add(l);
		}
		if (num5 > num6)
		{
			num5 = (num6 = 0f);
		}
		sbSkinBound.SumLo = num5;
		sbSkinBound.SumHi = num6;
		List<int> list3 = new List<int>();
		List<int> list4 = new List<int>();
		List<float> list5 = new List<float>();
		List<float> list6 = new List<float>();
		Stack<int[]> stack = new Stack<int[]>();
		float[] array4 = new float[6];
		for (int num13 = 0; num13 < list.Count; num13++)
		{
			stack.Push(list2[num13].ToArray());
			while (stack.Count > 0)
			{
				int[] array5 = stack.Pop();
				if (array5.Length > 64)
				{
					float num14 = float.MaxValue;
					float num15 = float.MaxValue;
					float num16 = float.MaxValue;
					float num17 = float.MinValue;
					float num18 = float.MinValue;
					float num19 = float.MinValue;
					float[] array6 = new float[array5.Length];
					for (int num20 = 0; num20 < array5.Length; num20++)
					{
						SbV3 sbV = Centre(b, array5[num20]);
						num14 = Math.Min(num14, sbV.x);
						num15 = Math.Min(num15, sbV.y);
						num16 = Math.Min(num16, sbV.z);
						num17 = Math.Max(num17, sbV.x);
						num18 = Math.Max(num18, sbV.y);
						num19 = Math.Max(num19, sbV.z);
					}
					int num21 = ((!(num17 - num14 >= num18 - num15) || !(num17 - num14 >= num19 - num16)) ? ((num18 - num15 >= num19 - num16) ? 1 : 2) : 0);
					for (int num22 = 0; num22 < array5.Length; num22++)
					{
						SbV3 sbV2 = Centre(b, array5[num22]);
						array6[num22] = num21 switch
						{
							1 => sbV2.y, 
							0 => sbV2.x, 
							_ => sbV2.z, 
						};
						if (array6[num22] != array6[num22])
						{
							array6[num22] = 0f;
						}
					}
					Array.Sort(array6, array5);
					int num23 = array5.Length / 2;
					int[] array7 = new int[num23];
					int[] array8 = new int[array5.Length - num23];
					Array.Copy(array5, 0, array7, 0, num23);
					Array.Copy(array5, num23, array8, 0, array8.Length);
					stack.Push(array8);
					stack.Push(array7);
					continue;
				}
				int num24 = list6.Count / 2;
				list3.Add(list4.Count);
				float num25 = float.MaxValue;
				float num26 = float.MinValue;
				int[] array9 = list[num13];
				foreach (int num28 in array9)
				{
					Empty(array4, 0);
					int[] array10 = array5;
					foreach (int num30 in array10)
					{
						for (int num31 = 0; num31 < 3; num31++)
						{
							int num32 = b.Tri[3 * num30 + num31];
							if (num32 < 0 || num32 >= count)
							{
								continue;
							}
							for (int num33 = 0; num33 < 4; num33++)
							{
								if (b.Bi[4 * num32 + num33] == num28 && b.Bw[4 * num32 + num33] > 0f)
								{
									Grow(array4, 0, b.Bind[num32]);
									break;
								}
							}
						}
					}
					list4.Add(num28);
					for (int num34 = 0; num34 < 6; num34++)
					{
						list5.Add(array4[num34]);
					}
				}
				array9 = array5;
				foreach (int num35 in array9)
				{
					sbSkinBound.TriChunk[num35] = num24;
					for (int num36 = 0; num36 < 3; num36++)
					{
						int num37 = b.Tri[3 * num35 + num36];
						if (num37 >= 0 && num37 < count)
						{
							if (array[num37] < num25)
							{
								num25 = array[num37];
							}
							if (array[num37] > num26)
							{
								num26 = array[num37];
							}
						}
					}
				}
				if (num25 > num26)
				{
					num25 = (num26 = 0f);
				}
				list6.Add(num25);
				list6.Add(num26);
			}
		}
		list3.Add(list4.Count);
		sbSkinBound.Chunks = list6.Count / 2;
		sbSkinBound.ChunkStart = list3.ToArray();
		sbSkinBound.ChunkBone = list4.ToArray();
		sbSkinBound.ChunkBox = list5.ToArray();
		sbSkinBound.ChunkS = list6.ToArray();
		sbSkinBound.BoneChunkStart = new int[boneCount + 1];
		List<int> list7 = new List<int>();
		int[] array11 = new int[sbSkinBound.Chunks];
		for (int num38 = 0; num38 < sbSkinBound.Chunks; num38++)
		{
			array11[num38] = -1;
		}
		for (int num39 = 0; num39 < boneCount; num39++)
		{
			sbSkinBound.BoneChunkStart[num39] = list7.Count;
			if (num39 + 1 >= b.BoneTriStart.Length)
			{
				continue;
			}
			for (int num40 = b.BoneTriStart[num39]; num40 < b.BoneTriStart[num39 + 1]; num40++)
			{
				int num41 = sbSkinBound.TriChunk[b.BoneTris[num40]];
				if (array11[num41] != num39)
				{
					array11[num41] = num39;
					list7.Add(num41);
				}
			}
		}
		sbSkinBound.BoneChunkStart[boneCount] = list7.Count;
		sbSkinBound.BoneChunks = list7.ToArray();
		return sbSkinBound;
	}

	private static void Empty(float[] B, int o)
	{
		B[o] = (B[o + 1] = (B[o + 2] = float.MaxValue));
		B[o + 3] = (B[o + 4] = (B[o + 5] = float.MinValue));
	}

	private static void Grow(float[] B, int o, SbV3 p)
	{
		if (p.x < B[o])
		{
			B[o] = p.x;
		}
		if (p.y < B[o + 1])
		{
			B[o + 1] = p.y;
		}
		if (p.z < B[o + 2])
		{
			B[o + 2] = p.z;
		}
		if (p.x > B[o + 3])
		{
			B[o + 3] = p.x;
		}
		if (p.y > B[o + 4])
		{
			B[o + 4] = p.y;
		}
		if (p.z > B[o + 5])
		{
			B[o + 5] = p.z;
		}
	}

	private static SbV3 Centre(SbSurfaceBody b, int t)
	{
		int count = b.Count;
		SbV3 sbV = default(SbV3);
		int num = 0;
		for (int i = 0; i < 3; i++)
		{
			int num2 = b.Tri[3 * t + i];
			if (num2 >= 0 && num2 < count)
			{
				sbV += b.Bind[num2];
				num++;
			}
		}
		if (num <= 0)
		{
			return sbV;
		}
		return sbV * (1f / (float)num);
	}

	internal static bool Carry(float[] M, int k, float[] B, int i, float[] o6, int o)
	{
		int num = 12 * k;
		bool result = true;
		for (int j = 0; j < 3; j++)
		{
			int num2 = num + 4 * j;
			double num3 = M[num2 + 3];
			double num4 = num3;
			double num5 = Math.Abs((double)M[num2 + 3]);
			for (int l = 0; l < 3; l++)
			{
				double num6 = M[num2 + l];
				double num7 = num6 * (double)B[i + l];
				double num8 = num6 * (double)B[i + 3 + l];
				if (num7 <= num8)
				{
					num3 += num7;
					num4 += num8;
				}
				else
				{
					num3 += num8;
					num4 += num7;
				}
				num5 += Math.Abs(num6) * Math.Max(Math.Abs((double)B[i + l]), Math.Abs((double)B[i + 3 + l]));
			}
			double num9 = 3.999999989900971E-06 * num5 + 1E-30;
			num3 -= num9;
			num4 += num9;
			if (!(num3 >= -3.4028234663852886E+38) || !(num4 <= 3.4028234663852886E+38) || !(num5 < 8.5070586659632215E+37))
			{
				result = false;
			}
			o6[o + j] = (float)num3;
			o6[o + 3 + j] = (float)num4;
		}
		return result;
	}

	internal static void Scale(bool any, float[] b6, float s0, float s1)
	{
		if (!any)
		{
			for (int i = 0; i < 6; i++)
			{
				b6[i] = 0f;
			}
		}
		else if (s0 != 1f || s1 != 1f)
		{
			double num = Math.Min((double)s0 * (double)b6[0], (double)s1 * (double)b6[0]);
			double num2 = Math.Min((double)s0 * (double)b6[1], (double)s1 * (double)b6[1]);
			double num3 = Math.Min((double)s0 * (double)b6[2], (double)s1 * (double)b6[2]);
			double num4 = Math.Max((double)s0 * (double)b6[3], (double)s1 * (double)b6[3]);
			double num5 = Math.Max((double)s0 * (double)b6[4], (double)s1 * (double)b6[4]);
			double num6 = Math.Max((double)s0 * (double)b6[5], (double)s1 * (double)b6[5]);
			double num7 = Math.Max(Math.Max(Math.Max(Math.Abs(num), Math.Abs(num4)), Math.Max(Math.Abs(num2), Math.Abs(num5))), Math.Max(Math.Abs(num3), Math.Abs(num6)));
			if (!(num7 < 8.5070586659632215E+37))
			{
				b6[0] = (b6[1] = (b6[2] = float.MinValue));
				b6[3] = (b6[4] = (b6[5] = float.MaxValue));
				return;
			}
			double num8 = 3.999999989900971E-06 * num7 + 1E-30;
			b6[0] = (float)(num - num8);
			b6[1] = (float)(num2 - num8);
			b6[2] = (float)(num3 - num8);
			b6[3] = (float)(num4 + num8);
			b6[4] = (float)(num5 + num8);
			b6[5] = (float)(num6 + num8);
		}
	}

	internal static bool Meets(float[] b6, SbV3 kl, SbV3 kh)
	{
		if (!(b6[3] < kl.x) && !(b6[0] > kh.x) && !(b6[4] < kl.y) && !(b6[1] > kh.y) && !(b6[5] < kl.z))
		{
			return !(b6[2] > kh.z);
		}
		return false;
	}

	internal static bool Inside(float[] b6, SbV3 kl, SbV3 kh)
	{
		if (b6[0] >= kl.x && b6[1] >= kl.y && b6[2] >= kl.z && b6[3] <= kh.x && b6[4] <= kh.y)
		{
			return b6[5] <= kh.z;
		}
		return false;
	}
}
