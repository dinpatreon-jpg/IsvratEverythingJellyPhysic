using System;
using System.Collections.Generic;
using UnityEngine;

namespace HS2Studio.SoftBody;

internal sealed class SbHandColliders
{
	internal int Count;

	internal byte[] Kind;

	internal int[] Bone;

	internal SbV3[] Point;

	internal float[] Radius;

	internal bool[] NeedBone;

	internal int Key;

	internal bool[] Arm;

	internal byte[] Limb;

	private static int nextKey = 1;

	private static readonly string[] Fingers = new string[5] { "thumb", "index", "middle", "ring", "little" };

	internal static float FingerFitQ = 0.5f;

	internal static float FingerMaxMm = 8f;

	internal static float PalmFitQ = 0.3f;

	internal static float UpperArmFrom = 0.3f;

	internal static float ArmMinPalms = 1.2f;

	internal static float ForearmMaxPalms = 8f;

	internal static float UpperArmMaxPalms = 9f;

	private static bool ArmLengthOk(float len, float palm, float maxPalms)
	{
		if (palm > 1E-09f)
		{
			if (len >= ArmMinPalms * palm)
			{
				return len <= maxPalms * palm;
			}
			return false;
		}
		return true;
	}

	internal static SbHandColliders Build(Transform[] bones, Matrix4x4[] bind, Vector3[] v, BoneWeight[] bw)
	{
		int nb = bones.Length;
		string[] names = new string[nb];
		for (int j = 0; j < nb; j++)
		{
			names[j] = ((bones[j] != null) ? bones[j].name.ToLowerInvariant() : "");
		}
		Func<string, int> func = delegate(string suffix)
		{
			for (int num23 = 0; num23 < nb; num23++)
			{
				if (names[num23].EndsWith(suffix))
				{
					return num23;
				}
			}
			return -1;
		};
		SbV3[] origin = new SbV3[nb];
		for (int l = 0; l < nb; l++)
		{
			Vector3 vector = bind[l].inverse.MultiplyPoint3x4(Vector3.zero);
			origin[l] = new SbV3(vector.x, vector.y, vector.z);
		}
		List<int>[] array = new List<int>[nb];
		for (int m = 0; m < v.Length; m++)
		{
			BoneWeight boneWeight = bw[m];
			int num = ((boneWeight.weight0 >= boneWeight.weight1 && boneWeight.weight0 >= boneWeight.weight2 && boneWeight.weight0 >= boneWeight.weight3) ? boneWeight.boneIndex0 : ((boneWeight.weight1 >= boneWeight.weight2 && boneWeight.weight1 >= boneWeight.weight3) ? boneWeight.boneIndex1 : ((boneWeight.weight2 >= boneWeight.weight3) ? boneWeight.boneIndex2 : boneWeight.boneIndex3)));
			if (num >= 0 && num < nb)
			{
				if (array[num] == null)
				{
					array[num] = new List<int>();
				}
				array[num].Add(m);
			}
		}
		Func<int, SbV3> P = (int i) => new SbV3(v[i].x, v[i].y, v[i].z);
		float num2 = 0f;
		List<byte> kinds = new List<byte>();
		List<int> bonesOf = new List<int>();
		List<SbV3> pts = new List<SbV3>();
		List<float> radii = new List<float>();
		List<int> list = new List<int>();
		Dictionary<int, byte> dictionary = new Dictionary<int, byte>();
		Action<byte, int[], SbV3[], float> action = delegate(byte k, int[] bs, SbV3[] ps, float r)
		{
			kinds.Add(k);
			for (int num22 = 0; num22 < 4; num22++)
			{
				bonesOf.Add(bs[Math.Min(num22, bs.Length - 1)]);
				pts.Add(ps[Math.Min(num22, ps.Length - 1)]);
			}
			radii.Add(r);
		};
		string[] array2 = new string[2] { "_l", "_r" };
		int[] array3;
		foreach (string text in array2)
		{
			int root = func("hand_s" + text);
			if (root < 0)
			{
				root = func("_hand" + text);
			}
			if (root < 0)
			{
				continue;
			}
			if (num2 == 0f && bones[root] != null)
			{
				Matrix4x4 matrix4x = bones[root].localToWorldMatrix * bind[root];
				float magnitude = new Vector3(matrix4x.m00, matrix4x.m10, matrix4x.m20).magnitude;
				if (magnitude > 1E-09f)
				{
					num2 = SbUnits.U / magnitude;
				}
			}
			float num3 = ((num2 > 0f) ? (num2 * 0.001f) : 0.1f);
			string[] fingers = Fingers;
			foreach (string text2 in fingers)
			{
				int num5 = func(text2 + "01" + text);
				int num6 = func(text2 + "02" + text);
				int num7 = func(text2 + "03" + text);
				if (num5 < 0 || num6 < 0 || num7 < 0)
				{
					continue;
				}
				List<int> list2 = new List<int>();
				array3 = new int[3] { num5, num6, num7 };
				foreach (int num9 in array3)
				{
					if (array[num9] != null)
					{
						list2.AddRange(array[num9]);
					}
				}
				SbV3 sbV = origin[num7] - origin[num6];
				float num10 = (float)Math.Sqrt(sbV.Sqr);
				if (num10 < 1E-09f)
				{
					continue;
				}
				sbV *= 1f / num10;
				float num11 = 0f;
				foreach (int item in list2)
				{
					num11 = Math.Max(num11, SbV3.Dot(P(item) - origin[num7], sbV));
				}
				SbV3 sbV2 = origin[num7] + sbV * Math.Max(num11 * 0.8f, 3f * num3);
				int[] array4 = new int[3] { num5, num6, num7 };
				for (int num12 = 0; num12 < 3; num12++)
				{
					SbV3 a = origin[array4[num12]];
					SbV3 bpt = ((num12 < 2) ? origin[array4[num12 + 1]] : sbV2);
					List<int> list3 = ((array[array4[num12]] != null && array[array4[num12]].Count >= 6) ? array[array4[num12]] : list2);
					float num13 = ((list3.Count > 0) ? Percentile(list3, (int i) => SegDist(P(i), a, bpt), 0.3f) : (4f * num3));
					if (FingerFitQ > 0.3f && list3.Count > 0)
					{
						num13 = Math.Max(num13, Percentile(list3, (int i) => SegDist(P(i), a, bpt), FingerFitQ));
					}
					action(0, (num12 < 2) ? new int[2]
					{
						array4[num12],
						array4[num12 + 1]
					} : new int[2]
					{
						array4[num12],
						array4[num12]
					}, new SbV3[2] { a, bpt }, Clamp(num13, 2f * num3, FingerMaxMm * num3));
				}
			}
			int num14 = func("index01" + text);
			int num15 = func("little01" + text);
			if (num14 >= 0 && num15 >= 0)
			{
				SbV3 sbV3 = (origin[num14] - origin[num15]) * 0.4f;
				SbV3[] quad = new SbV3[4]
				{
					origin[root] + sbV3,
					origin[num14],
					origin[num15],
					origin[root] - sbV3
				};
				List<int> list4 = array[root] ?? new List<int>();
				float v2 = ((list4.Count > 0) ? Percentile(list4, (int i) => QuadDist(P(i), quad), PalmFitQ) : (8f * num3));
				action(1, new int[4] { root, num14, num15, root }, quad, Clamp(v2, 3f * num3, 12f * num3));
			}
			int th = func("thumb01" + text);
			if (th >= 0)
			{
				List<int> list5 = ((array[th] != null && array[th].Count >= 4) ? array[th] : (array[root] ?? new List<int>()));
				float v3 = ((list5.Count > 0) ? Percentile(list5, (int i) => SegDist(P(i), origin[root], origin[th]), Math.Max(0.3f, FingerFitQ)) : (8f * num3));
				action(0, new int[2] { root, th }, new SbV3[2]
				{
					origin[root],
					origin[th]
				}, Clamp(v3, 4f * num3, 12f * num3));
			}
			int fa = func(SbGame.ContactForearmBone(text));
			int num16 = func("middle01" + text);
			float palm = ((num16 >= 0) ? ((float)Math.Sqrt((origin[num16] - origin[root]).Sqr)) : 0f);
			float len = ((fa >= 0) ? ((float)Math.Sqrt((origin[root] - origin[fa]).Sqr)) : 0f);
			if (fa >= 0 && array[fa] != null && array[fa].Count > 0 && ArmLengthOk(len, palm, ForearmMaxPalms))
			{
				List<int> list6 = new List<int>();
				SbV3 b = origin[root] - origin[fa];
				float sqr = b.Sqr;
				for (int num17 = 0; num17 < nb; num17++)
				{
					if (array[num17] == null || !SbGame.ContactIsForearm(names[num17]) || (!names[num17].EndsWith(text) && !names[num17].Contains(text + "_")))
					{
						continue;
					}
					foreach (int item2 in array[num17])
					{
						float num18 = ((sqr > 1E-18f) ? (SbV3.Dot(P(item2) - origin[fa], b) / sqr) : 0f);
						if (num18 >= 0.2f && num18 <= 0.8f)
						{
							list6.Add(item2);
						}
					}
				}
				float v4 = ((list6.Count >= 12) ? Percentile(list6, (int i) => SegDist(P(i), origin[fa], origin[root]), 0.5f) : Percentile(array[fa], (int i) => SegDist(P(i), origin[fa], origin[root]), 0.4f));
				action(0, new int[2] { fa, root }, new SbV3[2]
				{
					origin[fa],
					origin[root]
				}, Clamp(v4, 10f * num3, 45f * num3));
				list.Add(kinds.Count - 1);
				dictionary[kinds.Count - 1] = (byte)((text == "_l") ? 1u : 2u);
			}
			int ua = func(SbGame.ContactUpperArmBone(text));
			int el = func(SbGame.ContactForearmBone(text));
			float len2 = ((ua >= 0 && el >= 0) ? ((float)Math.Sqrt((origin[el] - origin[ua]).Sqr)) : 0f);
			if (ua < 0 || el < 0 || !(UpperArmFrom < 1f) || !ArmLengthOk(len2, palm, UpperArmMaxPalms))
			{
				continue;
			}
			SbV3 sbV4 = origin[ua] + (origin[el] - origin[ua]) * UpperArmFrom;
			SbV3 b2 = origin[el] - origin[ua];
			float sqr2 = b2.Sqr;
			List<int> list7 = new List<int>();
			for (int num19 = 0; num19 < nb; num19++)
			{
				if (array[num19] == null || !SbGame.ContactIsUpperArm(names[num19]) || (!names[num19].EndsWith(text) && !names[num19].Contains(text + "_")))
				{
					continue;
				}
				foreach (int item3 in array[num19])
				{
					float num20 = ((sqr2 > 1E-18f) ? (SbV3.Dot(P(item3) - origin[ua], b2) / sqr2) : 0f);
					if (num20 >= 0.3f && num20 <= 0.8f)
					{
						list7.Add(item3);
					}
				}
			}
			if (list7.Count >= 12)
			{
				float v5 = Percentile(list7, (int i) => SegDist(P(i), origin[ua], origin[el]), 0.5f);
				action(0, new int[2] { ua, el }, new SbV3[2]
				{
					sbV4,
					origin[el]
				}, Clamp(v5, 15f * num3, 60f * num3));
				list.Add(kinds.Count - 1);
				dictionary[kinds.Count - 1] = (byte)((text == "_l") ? 3u : 4u);
			}
		}
		if (kinds.Count == 0)
		{
			return null;
		}
		SbHandColliders sbHandColliders = new SbHandColliders
		{
			Count = kinds.Count,
			Kind = kinds.ToArray(),
			Bone = bonesOf.ToArray(),
			Point = pts.ToArray(),
			Radius = radii.ToArray(),
			NeedBone = new bool[nb],
			Key = nextKey++
		};
		array3 = sbHandColliders.Bone;
		foreach (int num21 in array3)
		{
			if (num21 >= 0 && num21 < nb)
			{
				sbHandColliders.NeedBone[num21] = true;
			}
		}
		sbHandColliders.Arm = new bool[sbHandColliders.Count];
		foreach (int item4 in list)
		{
			sbHandColliders.Arm[item4] = true;
		}
		sbHandColliders.Limb = new byte[sbHandColliders.Count];
		foreach (KeyValuePair<int, byte> item5 in dictionary)
		{
			sbHandColliders.Limb[item5.Key] = item5.Value;
		}
		return sbHandColliders;
	}

	internal int World(float[] M, float[] Mp, float[] lead, float[] rows, int[] keys, int at, bool[] arm = null, float[] limbCap = null)
	{
		for (int i = 0; i < Count; i++)
		{
			int num = 14 * (at + i);
			rows[num] = (int)Kind[i];
			for (int j = 0; j < 4; j++)
			{
				int num2 = 12 * Bone[4 * i + j];
				SbV3 sbV = Point[4 * i + j];
				float num3 = M[num2] * sbV.x + M[num2 + 1] * sbV.y + M[num2 + 2] * sbV.z + M[num2 + 3];
				float num4 = M[num2 + 4] * sbV.x + M[num2 + 5] * sbV.y + M[num2 + 6] * sbV.z + M[num2 + 7];
				float num5 = M[num2 + 8] * sbV.x + M[num2 + 9] * sbV.y + M[num2 + 10] * sbV.z + M[num2 + 11];
				if (lead != null && Mp != null)
				{
					float num6 = Mp[num2] * sbV.x + Mp[num2 + 1] * sbV.y + Mp[num2 + 2] * sbV.z + Mp[num2 + 3];
					float num7 = Mp[num2 + 4] * sbV.x + Mp[num2 + 5] * sbV.y + Mp[num2 + 6] * sbV.z + Mp[num2 + 7];
					float num8 = Mp[num2 + 8] * sbV.x + Mp[num2 + 9] * sbV.y + Mp[num2 + 10] * sbV.z + Mp[num2 + 11];
					float num9 = lead[0] * num6 + lead[1] * num7 + lead[2] * num8 + lead[3];
					float num10 = lead[4] * num6 + lead[5] * num7 + lead[6] * num8 + lead[7];
					float num11 = lead[8] * num6 + lead[9] * num7 + lead[10] * num8 + lead[11];
					float num12 = lead[12];
					num3 += (num3 - num9) * num12;
					num4 += (num4 - num10) * num12;
					num5 += (num5 - num11) * num12;
				}
				rows[num + 1 + 3 * j] = num3;
				rows[num + 2 + 3 * j] = num4;
				rows[num + 3 + 3 * j] = num5;
			}
			int num13 = 12 * Bone[4 * i];
			float num14 = (float)Math.Sqrt(M[num13] * M[num13] + M[num13 + 4] * M[num13 + 4] + M[num13 + 8] * M[num13 + 8]);
			if (limbCap != null && Limb != null && i < Limb.Length && Limb[i] > 0 && Limb[i] < limbCap.Length && limbCap[Limb[i]] > 0f)
			{
				num14 = limbCap[Limb[i]];
			}
			rows[num + 13] = Radius[i] * num14;
			keys[at + i] = Key * 64 + i;
			if (arm != null)
			{
				arm[at + i] = Arm != null && i < Arm.Length && Arm[i];
			}
		}
		return Count;
	}

	private static float Percentile(List<int> ids, Func<int, float> f, float q)
	{
		float[] array = new float[ids.Count];
		for (int i = 0; i < array.Length; i++)
		{
			array[i] = f(ids[i]);
		}
		Array.Sort(array);
		if (array.Length != 0)
		{
			return array[Math.Min(array.Length - 1, (int)(q * (float)(array.Length - 1) + 0.5f))];
		}
		return 0f;
	}

	private static float SegDist(SbV3 p, SbV3 a, SbV3 b)
	{
		SbV3 sbV = b - a;
		float sqr = sbV.Sqr;
		float num = ((sqr < 1E-18f) ? 0f : (SbV3.Dot(p - a, sbV) / sqr));
		num = ((num < 0f) ? 0f : ((num > 1f) ? 1f : num));
		return (float)Math.Sqrt((p - (a + sbV * num)).Sqr);
	}

	private static float QuadDist(SbV3 p, SbV3[] q)
	{
		float[] array = new float[14]
		{
			1f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f,
			0f, 0f, 0f, 0f
		};
		for (int i = 0; i < 4; i++)
		{
			array[1 + 3 * i] = q[i].x;
			array[2 + 3 * i] = q[i].y;
			array[3 + 3 * i] = q[i].z;
		}
		SbContactSolid.Closest(array, 0, p.x, p.y, p.z, out var qx, out var qy, out var qz);
		return (float)Math.Sqrt((p.x - qx) * (p.x - qx) + (p.y - qy) * (p.y - qy) + (p.z - qz) * (p.z - qz));
	}

	private static float Clamp(float v, float a, float b)
	{
		if (!(v < a))
		{
			if (!(v > b))
			{
				return v;
			}
			return b;
		}
		return a;
	}
}
