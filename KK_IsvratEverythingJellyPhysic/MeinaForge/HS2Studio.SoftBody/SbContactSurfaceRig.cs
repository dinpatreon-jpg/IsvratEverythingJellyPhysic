using System;
using System.Collections.Generic;
using UnityEngine;

namespace HS2Studio.SoftBody;

internal sealed class SbContactSurfaceRig
{
	internal sealed class Frame
	{
		internal SbContactSurfaceRig Rig;

		internal float InvDt;

		internal float[] M = new float[0];

		internal float[] Mp = new float[0];

		internal int At = -1;

		internal float[] LimbCap = new float[5];

		/// <summary>The body as drawn: per rig vertex, this frame's and the
		/// last frame's displacement of its mesh vertex by this plugin (mesh
		/// space, x y z) - a breast dented by the contact, a lattice's flesh.
		/// Without it a surface would be the undented body, so two characters'
		/// breasts pressed together would each give way to the other's full
		/// shape and a gap of both dents would stand between them.</summary>
		internal float[] D = new float[0];

		internal float[] Dp = new float[0];

		internal bool HasD;

		/// <summary>This body's breasts give way (Contact and their Soft
		/// contact on): another body goes only halfway out of them, and
		/// sees them undented (SbSurfaceSnapshot.Shares, SbSurfaceSet.Skin).</summary>
		internal bool BreastSoft;

		/// <summary>Takes another frame's values into this one's own rows (a
		/// job's copy: SbCapsuleSnapshot.CopyFrom).</summary>
		internal void CopyFrom(Frame s)
		{
			Rig = s.Rig;
			InvDt = s.InvDt;
			At = s.At;
			HasD = s.HasD;
			BreastSoft = s.BreastSoft;
			M = Rows(M, s.M);
			Mp = Rows(Mp, s.Mp);
			D = Rows(D, s.D);
			Dp = Rows(Dp, s.Dp);
			LimbCap = Rows(LimbCap, s.LimbCap);
		}

		private static float[] Rows(float[] mine, float[] from)
		{
			if (mine.Length != from.Length)
			{
				mine = new float[from.Length];
			}
			Array.Copy(from, mine, from.Length);
			return mine;
		}
	}

	internal Mesh Mesh;

	internal int BoneCount;

	internal SkinnedMeshRenderer Renderer;

	internal SbOriginalMeshData Orig;

	internal bool Stale;

	internal Transform[] Bones = new Transform[0];

	internal Matrix4x4[] BindPoses = new Matrix4x4[0];

	internal readonly SbSurfaceBody Body = new SbSurfaceBody();

	internal SbHandColliders Hands;

	internal string Note;

	private static readonly Dictionary<SbChara, SbContactSurfaceRig> rigs = new Dictionary<SbChara, SbContactSurfaceRig>();
    internal readonly int[][] LimbProbe = new int[5][];

	internal readonly byte[][] LimbProbeBin = new byte[5][];

	internal readonly float[] LimbBind = new float[5];

	internal readonly float[] LimbMm = new float[5];

	internal readonly float[] LimbRatio = new float[5];

	private readonly float[] limbMmT = new float[5];

	private readonly float[] limbRatioT = new float[5];

	private readonly SbV3[] limbAxis = new SbV3[5];

	internal static float ThickEverySec = 0.5f;

	internal static float ThickSmoothSec = 1f;

	/// <summary>The limb measure's clock (MeasureLimbs): game time, so a
	/// recording measures and eases the limbs as live play does.</summary>
	private float limbClock;

	private float limbAt = -1f;

	private float limbSmoothAt = -1f;

	private readonly SbV3[] limbPts = new SbV3[24];

	private readonly float[] limbD = new float[24];

	private readonly SbV3[] limbCen = new SbV3[6];

	private readonly int[] limbCnt = new int[6];

	private readonly Frame[] frames = new Frame[3]
	{
		new Frame(),
		new Frame(),
		new Frame()
	};

	internal int Count => Body.Count;

	internal int TriCount => Body.TriCount;

	internal static SbContactSurfaceRig For(SbChara c)
	{
		if (c == null || c.ChaControl == null)
		{
			return null;
		}
		SkinnedMeshRenderer skinnedMeshRenderer = SbGame.BodyRenderer(c.ChaControl);
		SbOriginalMeshData sbOriginalMeshData = ((skinnedMeshRenderer != null) ? SbSoft.GetOriginal(skinnedMeshRenderer) : null);
		Mesh mesh = ((sbOriginalMeshData != null && sbOriginalMeshData.SharedOriginalRef != null) ? sbOriginalMeshData.SharedOriginalRef : ((skinnedMeshRenderer != null) ? skinnedMeshRenderer.sharedMesh : null));
		Transform[] array = SbGame.BonesNow(skinnedMeshRenderer);
		if (rigs.TryGetValue(c, out var value) && value != null && skinnedMeshRenderer != null && !value.Stale && (object)value.Renderer == skinnedMeshRenderer && value.Orig == sbOriginalMeshData && value.Mesh == mesh && value.BoneCount == array.Length && value.SameBones(array))
		{
			return value;
		}
		if (skinnedMeshRenderer == null || mesh == null)
		{
			return value;
		}
		try
		{
			value = Build(skinnedMeshRenderer, mesh, sbOriginalMeshData);
		}
		catch (Exception e)
		{
			SbMain.LogThrottledException("SbContactSurfaceRig.Build", e);
			value = new SbContactSurfaceRig
			{
				Mesh = mesh,
				BoneCount = array.Length
			};
		}
		value.Renderer = skinnedMeshRenderer;
		value.Orig = sbOriginalMeshData;
		List<SbChara> list = null;
		foreach (SbChara key in rigs.Keys)
		{
			if (key == null)
			{
				(list ?? (list = new List<SbChara>())).Add(key);
			}
		}
		if (list != null)
		{
			foreach (SbChara item in list)
			{
				rigs.Remove(item);
			}
		}
		rigs[c] = value;
		SbMain.LogDetail("[SoftBody] contact: " + c.name + " visible body surface " + value.Count + " vertices / " + value.TriCount + " faces" + ((value.Note != null) ? (" (" + value.Note + ")") : ""));
		return value;
	}

	internal static void Forget(SbChara c)
	{
		rigs.Remove(c);
	}

	private bool SameBones(Transform[] source)
	{
		if (source == null || source.Length < Bones.Length)
		{
			return false;
		}
		for (int i = 0; i < Bones.Length; i++)
		{
			if ((object)source[i] != Bones[i])
			{
				return false;
			}
		}
		return true;
	}

	internal static SbContactPart PartOf(string name)
	{
		if (string.IsNullOrEmpty(name))
		{
			return SbContactPart.Other;
		}
		string text = name.ToLowerInvariant();
		if (SbGame.ContactBonePart(text, out var part))
		{
			return part;
		}
		if (text.Contains("hand") || text.Contains("thumb") || text.Contains("index") || text.Contains("middle") || text.Contains("ring") || text.Contains("little") || text.Contains("_te_") || text.Contains("yubi") || text.Contains("finger"))
		{
			return SbContactPart.Hand;
		}
		if (text.Contains("armup") || text.Contains("armlow") || text.Contains("armelbo") || text.Contains("_arm") || text.Contains("elbo") || text.Contains("forearm") || text.Contains("wrist"))
		{
			return SbContactPart.Arm;
		}
		if (text.Contains("legup") || text.Contains("legknee") || text.Contains("leg_up") || text.Contains("thigh"))
		{
			return SbContactPart.Thigh;
		}
		if (text.Contains("leglow") || text.Contains("leg_low") || text.Contains("calf"))
		{
			return SbContactPart.Calf;
		}
		if (text.Contains("foot") || text.Contains("toe") || text.Contains("ankle"))
		{
			return SbContactPart.Foot;
		}
		if (text.Contains("mune") || text.Contains("bust") || text.Contains("nip"))
		{
			return SbContactPart.Breast;
		}
		if (text.Contains("siri") || text.Contains("butt"))
		{
			return SbContactPart.Butt;
		}
		if (text.Contains("head") || text.Contains("neck") || text.Contains("face"))
		{
			return SbContactPart.Head;
		}
		if (text.Contains("kosi") || text.Contains("waist") || text.Contains("kokan") || text.Contains("ana"))
		{
			return SbContactPart.Pelvis;
		}
		return SbContactPart.Torso;
	}

	private static bool Limb(SbContactPart p)
	{
		if (p != SbContactPart.Arm)
		{
			return p == SbContactPart.Hand;
		}
		return true;
	}

	internal static int SideOf(string name)
	{
		if (string.IsNullOrEmpty(name))
		{
			return 0;
		}
		string text = name.ToLowerInvariant();
		if (!text.EndsWith("_l") && !text.Contains("_l_"))
		{
			if (!text.EndsWith("_r") && !text.Contains("_r_"))
			{
				return 0;
			}
			return -1;
		}
		return 1;
	}

	private static SbContactSurfaceRig Build(SkinnedMeshRenderer smr, Mesh mesh, SbOriginalMeshData orig)
	{
		SbContactSurfaceRig sbContactSurfaceRig = new SbContactSurfaceRig
		{
			Mesh = mesh,
			BoneCount = smr.bones.Length
		};
		Transform[] array = smr.bones;
		Matrix4x4[] array2 = ((orig != null && orig.Bindposes != null) ? orig.Bindposes : mesh.bindposes);
		BoneWeight[] array3 = ((orig != null && orig.Weights != null) ? orig.Weights : mesh.boneWeights);
		Vector3[] array4 = ((orig != null && orig.Vertices != null) ? orig.Vertices : mesh.vertices);
		int[] array5 = ((orig != null && orig.Triangles != null) ? orig.Triangles : mesh.triangles);
		if (array3 == null || array3.Length != array4.Length || array2 == null || array == null || array2.Length == 0 || array2.Length > array.Length)
		{
			sbContactSurfaceRig.Note = "no skinning data";
			return sbContactSurfaceRig;
		}
		if (array.Length > array2.Length)
		{
			Transform[] array6 = new Transform[array2.Length];
			Array.Copy(array, array6, array2.Length);
			array = array6;
		}
		int num = array.Length;
		SbContactPart[] array7 = new SbContactPart[num];
		bool[] array8 = new bool[num];
		for (int i = 0; i < num; i++)
		{
			array8[i] = array[i] == null;
			array7[i] = ((!array8[i]) ? PartOf(array[i].name) : SbContactPart.Other);
		}
		int num2 = 0;
		int num3 = array4.Length;
		SbContactPart[] array9 = new SbContactPart[num3];
		bool[] array10 = new bool[num3];
		int[] array11 = new int[num3];
		bool[] array12 = new bool[num3];
		float[] array13 = new float[num3];
		float[] array14 = new float[16];
		for (int j = 0; j < num3; j++)
		{
			Array.Clear(array14, 0, array14.Length);
			BoneWeight boneWeight = array3[j];
			int[] array15 = new int[4] { boneWeight.boneIndex0, boneWeight.boneIndex1, boneWeight.boneIndex2, boneWeight.boneIndex3 };
			float[] array16 = new float[4] { boneWeight.weight0, boneWeight.weight1, boneWeight.weight2, boneWeight.weight3 };
			float num4 = -1f;
			int num5 = -1;
			int num6 = 0;
			float num7 = 0f;
			bool flag = false;
			for (int k = 0; k < 4; k++)
			{
				if (array16[k] <= 0f)
				{
					continue;
				}
				if (array15[k] < 0 || array15[k] >= num || array8[array15[k]])
				{
					flag = true;
					continue;
				}
				array14[(uint)array7[array15[k]]] += array16[k];
				num7 += array16[k];
				if (array16[k] > num4)
				{
					num4 = array16[k];
					num5 = array15[k];
				}
			}
			if (flag)
			{
				array9[j] = SbContactPart.Other;
				array11[j] = -1;
				num2++;
				continue;
			}
			for (int l = 1; l < array14.Length; l++)
			{
				if (array14[l] > array14[num6])
				{
					num6 = l;
				}
			}
			array9[j] = (SbContactPart)num6;
			array11[j] = num5;
			SbContactPart sbContactPart = (SbContactPart)num6;
			bool flag2 = sbContactPart == SbContactPart.Hand || sbContactPart == SbContactPart.Arm || sbContactPart == SbContactPart.Thigh || sbContactPart == SbContactPart.Calf || sbContactPart == SbContactPart.Foot || sbContactPart == SbContactPart.Breast || sbContactPart == SbContactPart.Torso || sbContactPart == SbContactPart.Pelvis || sbContactPart == SbContactPart.Butt || sbContactPart == SbContactPart.Head;
			array10[j] = flag2 && num5 >= 0 && num7 > 0f && array14[num6] >= 0.9f * num7;
			array12[j] = array10[j];
			array13[j] = ((array10[j] && sbContactPart == SbContactPart.Hand) ? 1 : 0);
			float num8 = array14[1] + array14[0];
			if (!array10[j] && (sbContactPart == SbContactPart.Arm || sbContactPart == SbContactPart.Hand) && num5 >= 0 && num7 > 0f && num8 >= 0.9f * num7)
			{
				array10[j] = true;
				float num9 = (array14[0] / num8 - 0.1f) / 0.8f;
				array13[j] = ((num9 <= 0f) ? 0f : ((num9 >= 1f) ? 1f : num9));
			}
		}
		if (num2 > 0)
		{
			sbContactSurfaceRig.Note = num2 + " vertices weighted to missing bones left out";
		}
		List<int> list = new List<int>();
		int[] array17 = new int[num3];
		for (int m = 0; m < num3; m++)
		{
			array17[m] = -1;
		}
		List<int> list2 = new List<int>();
		for (int n = 0; n + 2 < array5.Length; n += 3)
		{
			int num10 = array5[n];
			int num11 = array5[n + 1];
			int num12 = array5[n + 2];
			if (num10 >= num3 || num11 >= num3 || num12 >= num3 || !array10[num10] || !array10[num11] || !array10[num12] || ((array9[num10] != array9[num11] || array9[num10] != array9[num12]) && (!Limb(array9[num10]) || !Limb(array9[num11]) || !Limb(array9[num12]))))
			{
				continue;
			}
			int[] array18 = new int[3] { num10, num11, num12 };
			foreach (int num14 in array18)
			{
				if (array17[num14] < 0)
				{
					array17[num14] = list2.Count;
					list2.Add(num14);
				}
				list.Add(array17[num14]);
			}
		}
		int count = list2.Count;
		SbSurfaceBody body = sbContactSurfaceRig.Body;
		body.Count = count;
		body.Bind = new SbV3[count];
		body.Part = new byte[count];
		body.Bi = new int[4 * count];
		body.Bw = new float[4 * count];
		body.Main = new int[count];
		body.Hand = new float[count];
		body.Pure = new bool[count];
		for (int num15 = 0; num15 < count; num15++)
		{
			int num16 = list2[num15];
			body.Bind[num15] = new SbV3(array4[num16].x, array4[num16].y, array4[num16].z);
			body.Part[num15] = (byte)array9[num16];
			body.Main[num15] = array11[num16];
			BoneWeight boneWeight2 = array3[num16];
			body.Hand[num15] = array13[num16];
			body.Pure[num15] = array12[num16];
			body.Bi[4 * num15] = boneWeight2.boneIndex0;
			body.Bi[4 * num15 + 1] = boneWeight2.boneIndex1;
			body.Bi[4 * num15 + 2] = boneWeight2.boneIndex2;
			body.Bi[4 * num15 + 3] = boneWeight2.boneIndex3;
			body.Bw[4 * num15] = boneWeight2.weight0;
			body.Bw[4 * num15 + 1] = boneWeight2.weight1;
			body.Bw[4 * num15 + 2] = boneWeight2.weight2;
			body.Bw[4 * num15 + 3] = boneWeight2.weight3;
		}
		body.Tri = list.ToArray();
		body.Src = list2.ToArray();
		body.Index(num);
		sbContactSurfaceRig.Bones = array;
		sbContactSurfaceRig.BindPoses = array2;
		try
		{
			sbContactSurfaceRig.BuildLimbs();
		}
		catch (Exception e)
		{
			SbMain.LogThrottledException("SbContactSurfaceRig.BuildLimbs", e);
		}
		try
		{
			sbContactSurfaceRig.Hands = SbHandColliders.Build(array, array2, array4, array3);
		}
		catch (Exception e2)
		{
			SbMain.LogThrottledException("SbHandColliders.Build", e2);
		}
		return sbContactSurfaceRig;
	}

	internal static int LimbOf(string name)
	{
		if (string.IsNullOrEmpty(name))
		{
			return 0;
		}
		string text = name.ToLowerInvariant();
		int num = SideOf(text);
		if (num == 0)
		{
			return 0;
		}
		int num2 = ((num <= 0) ? 1 : 0);
		if (text.Contains("hand") || text.Contains("elbo") || text.Contains("knee") || text.Contains("foot") || text.Contains("toe") || text.Contains("ankle"))
		{
			return 0;
		}
		if (text.Contains("armlow") || text.Contains("forearm") || text.Contains("wrist"))
		{
			return 1 + num2;
		}
		if (text.Contains("armup") || text.Contains("_arm"))
		{
			return 3 + num2;
		}
		return 0;
	}

	private void BuildLimbs()
	{
		SbSurfaceBody body = Body;
		int count = body.Count;
		List<int>[] array = new List<int>[5];
		for (int i = 0; i < 5; i++)
		{
			array[i] = new List<int>();
		}
		for (int j = 0; j < count; j++)
		{
			if (body.Part[j] != 1 || (body.Pure.Length == count && !body.Pure[j]))
			{
				continue;
			}
			int num = body.Main[j];
			if (num >= 0 && num < Bones.Length && !(Bones[num] == null))
			{
				int num2 = LimbOf(Bones[num].name);
				if (num2 > 0)
				{
					array[num2].Add(j);
				}
			}
		}
		for (int k = 1; k < 5; k++)
		{
			List<int> list = array[k];
			LimbProbe[k] = null;
			LimbProbeBin[k] = null;
			LimbBind[k] = 0f;
			if (list.Count < 24)
			{
				continue;
			}
			SbV3[] array2 = new SbV3[list.Count];
			for (int l = 0; l < list.Count; l++)
			{
				array2[l] = body.Bind[list[l]];
			}
			Axis(array2, array2.Length, default(SbV3), out var c, out var ax);
			float num3 = float.MaxValue;
			float num4 = float.MinValue;
			for (int m = 0; m < array2.Length; m++)
			{
				float num5 = SbV3.Dot(array2[m] - c, ax);
				if (num5 < num3)
				{
					num3 = num5;
				}
				if (num5 > num4)
				{
					num4 = num5;
				}
			}
			if (!(num4 - num3 > 1E-06f))
			{
				continue;
			}
			SbV3 b = SbV3.Cross(ax, (Math.Abs(ax.x) < 0.9f) ? new SbV3(1f, 0f, 0f) : new SbV3(0f, 1f, 0f));
			b *= 1f / (float)Math.Sqrt(b.Sqr);
			SbV3 b2 = SbV3.Cross(ax, b);
			int[] array3 = new int[24];
			float[] array4 = new float[24];
			for (int n = 0; n < 24; n++)
			{
				array3[n] = -1;
				array4[n] = float.MaxValue;
			}
			for (int num6 = 0; num6 < array2.Length; num6++)
			{
				SbV3 a = array2[num6] - c;
				float num7 = (SbV3.Dot(a, ax) - num3) / (num4 - num3);
				if (!(num7 < 0.2f) && !(num7 > 0.8f))
				{
					float num8 = (float)Math.Atan2(SbV3.Dot(a, b2), SbV3.Dot(a, b));
					if (num8 < 0f)
					{
						num8 += (float)Math.PI * 2f;
					}
					int num9 = Math.Min(5, (int)((num7 - 0.2f) / 0.1f));
					int num10 = Math.Min(3, (int)(num8 / ((float)Math.PI / 2f)));
					int num11 = 4 * num9 + num10;
					float num12 = (num7 - (0.25f + 0.1f * (float)num9)) / 0.1f;
					float num13 = (num8 - (0.25f + 0.5f * (float)num10) * (float)Math.PI) / ((float)Math.PI / 2f);
					float num14 = num12 * num12 + num13 * num13;
					if (num14 < array4[num11])
					{
						array4[num11] = num14;
						array3[num11] = num6;
					}
				}
			}
			List<int> list2 = new List<int>(24);
			List<byte> list3 = new List<byte>(24);
			for (int num15 = 0; num15 < 24; num15++)
			{
				if (array3[num15] >= 0)
				{
					list2.Add(list[array3[num15]]);
					list3.Add((byte)(num15 / 4));
				}
			}
			if (list2.Count >= 8)
			{
				int[] array5 = list2.ToArray();
				byte[] array6 = list3.ToArray();
				for (int num16 = 0; num16 < array5.Length; num16++)
				{
					limbPts[num16] = body.Bind[array5[num16]];
				}
				SbV3 axis = ax;
				float num17 = ProbeRadius(limbPts, array6, array5.Length, ref axis);
				if (num17 > 0f)
				{
					LimbBind[k] = num17;
					LimbProbe[k] = array5;
					LimbProbeBin[k] = array6;
				}
			}
		}
	}

	private static void Axis(SbV3[] p, int n, SbV3 start, out SbV3 c, out SbV3 ax)
	{
		double num = 0.0;
		double num2 = 0.0;
		double num3 = 0.0;
		for (int i = 0; i < n; i++)
		{
			num += (double)p[i].x;
			num2 += (double)p[i].y;
			num3 += (double)p[i].z;
		}
		num /= (double)n;
		num2 /= (double)n;
		num3 /= (double)n;
		c = new SbV3((float)num, (float)num2, (float)num3);
		double num4 = 0.0;
		double num5 = 0.0;
		double num6 = 0.0;
		double num7 = 0.0;
		double num8 = 0.0;
		double num9 = 0.0;
		for (int j = 0; j < n; j++)
		{
			double num10 = (double)p[j].x - num;
			double num11 = (double)p[j].y - num2;
			double num12 = (double)p[j].z - num3;
			num4 += num10 * num10;
			num5 += num10 * num11;
			num6 += num10 * num12;
			num7 += num11 * num11;
			num8 += num11 * num12;
			num9 += num12 * num12;
		}
		double num13 = ((start.Sqr > 0f) ? start.x : 1f);
		double num14 = ((start.Sqr > 0f) ? start.y : 1f);
		double num15 = ((start.Sqr > 0f) ? start.z : 1f);
		for (int k = 0; k < 24; k++)
		{
			double num16 = num4 * num13 + num5 * num14 + num6 * num15;
			double num17 = num5 * num13 + num7 * num14 + num8 * num15;
			double num18 = num6 * num13 + num8 * num14 + num9 * num15;
			double num19 = Math.Sqrt(num16 * num16 + num17 * num17 + num18 * num18);
			if (!(num19 > 1E-30))
			{
				num13 = (num14 = (num15 = 0.0));
				break;
			}
			num13 = num16 / num19;
			num14 = num17 / num19;
			num15 = num18 / num19;
		}
		ax = new SbV3((float)num13, (float)num14, (float)num15);
	}

	private float ProbeRadius(SbV3[] pts, byte[] bins, int n, ref SbV3 axis)
	{
		for (int i = 0; i < 6; i++)
		{
			limbCen[i] = default(SbV3);
			limbCnt[i] = 0;
		}
		for (int j = 0; j < n; j++)
		{
			int num = bins[j];
			limbCen[num] += pts[j];
			limbCnt[num]++;
		}
		int num2 = 0;
		for (int k = 0; k < 6; k++)
		{
			if (limbCnt[k] > 0)
			{
				limbCen[num2++] = limbCen[k] * (1f / (float)limbCnt[k]);
			}
		}
		if (num2 < 3)
		{
			return -1f;
		}
		SbV3 start = limbCen[num2 - 1] - limbCen[0];
		if (!(start.Sqr > 0f))
		{
			start = axis;
		}
		Axis(limbCen, num2, start, out var c, out var ax);
		if (!(ax.Sqr > 0.5f))
		{
			return -1f;
		}
		if (axis.Sqr > 0f && SbV3.Dot(ax, axis) < 0f)
		{
			ax *= -1f;
		}
		axis = ax;
		for (int l = 0; l < n; l++)
		{
			SbV3 sbV = pts[l] - c;
			SbV3 sbV2 = sbV - ax * SbV3.Dot(sbV, ax);
			limbD[l] = (float)Math.Sqrt(sbV2.Sqr);
		}
		Array.Sort(limbD, 0, n);
		return limbD[n / 2];
	}

	private void MeasureLimbs(float[] M, float dt)
	{
		limbClock += Math.Max(0f, dt);
		float now = limbClock;
		if (limbAt < 0f || now - limbAt >= ThickEverySec)
		{
			limbAt = now;
			SbSurfaceBody body = Body;
			for (int i = 1; i < 5; i++)
			{
				int[] array = LimbProbe[i];
				if (array == null || !(LimbBind[i] > 0f))
				{
					continue;
				}
				int num = array.Length;
				for (int j = 0; j < num; j++)
				{
					int num2 = array[j];
					SbV3 sbV = body.Bind[num2];
					float num3 = 0f;
					float num4 = 0f;
					float num5 = 0f;
					for (int k = 0; k < 4; k++)
					{
						float num6 = body.Bw[4 * num2 + k];
						int num7 = body.Bi[4 * num2 + k];
						if (!(num6 <= 0f) && num7 >= 0 && 12 * num7 + 11 < M.Length)
						{
							int num8 = 12 * num7;
							num3 += num6 * (M[num8] * sbV.x + M[num8 + 1] * sbV.y + M[num8 + 2] * sbV.z + M[num8 + 3]);
							num4 += num6 * (M[num8 + 4] * sbV.x + M[num8 + 5] * sbV.y + M[num8 + 6] * sbV.z + M[num8 + 7]);
							num5 += num6 * (M[num8 + 8] * sbV.x + M[num8 + 9] * sbV.y + M[num8 + 10] * sbV.z + M[num8 + 11]);
						}
					}
					limbPts[j] = new SbV3(num3, num4, num5);
				}
				float num9 = ProbeRadius(limbPts, LimbProbeBin[i], num, ref limbAxis[i]);
				if (num9 > 0f && !float.IsNaN(num9))
				{
					limbMmT[i] = num9 / SbUnits.U * 1000f;
					limbRatioT[i] = num9 / LimbBind[i];
					if (!(LimbMm[i] > 0f))
					{
						LimbMm[i] = limbMmT[i];
						LimbRatio[i] = limbRatioT[i];
					}
				}
			}
		}
		float num10 = ((limbSmoothAt < 0f) ? 0f : Math.Min(1f, Math.Max(0f, now - limbSmoothAt)));
		limbSmoothAt = now;
		float num11 = 1f - (float)Math.Exp((0f - num10) / Math.Max(0.01f, ThickSmoothSec));
		for (int l = 1; l < 5; l++)
		{
			if (limbMmT[l] > 0f)
			{
				LimbMm[l] += (limbMmT[l] - LimbMm[l]) * num11;
				LimbRatio[l] += (limbRatioT[l] - LimbRatio[l]) * num11;
			}
		}
	}

	internal Frame Capture(float dt)
	{
		if (Stale)
		{
			return null;
		}
		int frameCount = Time.frameCount;
		Frame frame = frames[frameCount % 3];
		if (frame.At == frameCount && frame.Rig == this)
		{
			return frame;
		}
		Frame frame2 = frames[(frameCount + 2) % 3];
		int num = Bones.Length;
		if (frame.M.Length != 12 * num)
		{
			frame.M = new float[12 * num];
			frame.Mp = new float[12 * num];
		}
		for (int i = 0; i < num; i++)
		{
			if ((i < Body.BoneUsed.Length && Body.BoneUsed[i]) || (Hands != null && Hands.NeedBone[i]))
			{
				Transform transform = Bones[i];
				if (transform == null)
				{
					Stale = true;
					return null;
				}
				Matrix4x4 matrix4x = transform.localToWorldMatrix * BindPoses[i];
				int num2 = 12 * i;
				float[] m = frame.M;
				m[num2] = matrix4x.m00;
				m[num2 + 1] = matrix4x.m01;
				m[num2 + 2] = matrix4x.m02;
				m[num2 + 3] = matrix4x.m03;
				m[num2 + 4] = matrix4x.m10;
				m[num2 + 5] = matrix4x.m11;
				m[num2 + 6] = matrix4x.m12;
				m[num2 + 7] = matrix4x.m13;
				m[num2 + 8] = matrix4x.m20;
				m[num2 + 9] = matrix4x.m21;
				m[num2 + 10] = matrix4x.m22;
				m[num2 + 11] = matrix4x.m23;
			}
		}
		if (frame2.At == frameCount - 1 && frame2.M.Length == frame.M.Length)
		{
			Array.Copy(frame2.M, frame.Mp, frame.M.Length);
		}
		else
		{
			Array.Copy(frame.M, frame.Mp, frame.M.Length);
		}
		// The body as drawn (Frame.D): the vertices this plugin last laid on
		// the mesh, less the mesh's own.
		int cnt = Body.Count;
		int[] src = Body.Src;
		Vector3[] cur = SbSoft.LastApplied(Renderer);
		Vector3[] bas = (Orig != null) ? Orig.Vertices : null;
		bool hasD = cur != null && bas != null && src != null && src.Length == cnt && cur.Length == bas.Length;
		if (hasD)
		{
			if (frame.D.Length != 3 * cnt)
			{
				frame.D = new float[3 * cnt];
				frame.Dp = new float[3 * cnt];
			}
			float[] d = frame.D;
			for (int v = 0; v < cnt; v++)
			{
				int s = src[v];
				if (s < 0 || s >= cur.Length)
				{
					d[3 * v] = (d[3 * v + 1] = (d[3 * v + 2] = 0f));
					continue;
				}
				Vector3 e = cur[s] - bas[s];
				d[3 * v] = e.x;
				d[3 * v + 1] = e.y;
				d[3 * v + 2] = e.z;
			}
			if (frame2.At == frameCount - 1 && frame2.HasD && frame2.D.Length == frame.D.Length)
			{
				Array.Copy(frame2.D, frame.Dp, frame.D.Length);
			}
			else
			{
				Array.Copy(frame.D, frame.Dp, frame.D.Length);
			}
		}
		frame.HasD = hasD;
		frame.Rig = this;
		frame.At = frameCount;
		// The motion M - Mp (and D - Dp) is one frame's: by that frame's time,
		// as the scene objects' (SbObjectScene.Capture) - not by the asking
		// part's solve span, which takes in frames it skipped.
		float frameDt = Time.deltaTime;
		frame.InvDt = ((frameDt > 1E-06f) ? (1f / frameDt) : 0f);
		try
		{
			MeasureLimbs(frame.M, frameDt);
		}
		catch (Exception e)
		{
			SbMain.LogThrottledException("SbContactSurfaceRig.MeasureLimbs", e);
		}
		for (int j = 0; j < 5; j++)
		{
			frame.LimbCap[j] = LimbRatio[j];
		}
		return frame;
	}

	internal static void Fill(Frame f, SbSurfaceSet set, Vector3 lo, Vector3 hi, float[] share, float[] lead = null, SbV3[] handBox = null)
	{
		if (f != null && f.Rig != null)
		{
			int br = (int)SbContactPart.Breast;
			if (!f.BreastSoft && share != null && br < share.Length && share[br] > 0f && share[br] < 1f)
			{
				share = SbSurfaceSnapshot.BreastOtherFirm;
			}
			set.Fill(f.Rig.Body, f.M, f.Mp, f.InvDt, new SbV3(lo.x, lo.y, lo.z), new SbV3(hi.x, hi.y, hi.z), share, 0.015f * SbUnits.U, lead, handBox, null, f.HasD ? f.D : null, f.HasD ? f.Dp : null);
		}
	}
}
