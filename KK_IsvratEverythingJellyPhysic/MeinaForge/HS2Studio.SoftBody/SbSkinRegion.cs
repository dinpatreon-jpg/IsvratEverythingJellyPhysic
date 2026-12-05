using System;
using System.Collections.Generic;
using UnityEngine;

namespace HS2Studio.SoftBody;

internal sealed class SbSkinRegion
{
	internal Vector3[] ContactBindNormal;

	internal Vector3[] ContactBindNormalWide;

	internal int[] ContactWeldOf;

	internal int[] ContactWeldStart;

	internal int[] ContactWeldNbr;

	internal SbContactSkin ContactSkin;

	internal SbContactSkin SoftPrefetched;

	private SbContactProxy contactProxy;

	private SbContactSkin contactProxyOf;

	private readonly object contactProxyLock = new object();

	internal volatile SbContactFineShown FineShown;

	internal static int ContactNormalPasses = 25;

	internal static int ContactNormalPassesWide = 120;

	internal SbLowerTissue LowerTissue;

	internal SbClothRows ClothRows;

	internal SbBulk Bulk;

	/// <summary>Self-test: solve time of this region so far, ms, and how often.</summary>
	internal double PerfSolveMs;

	internal int PerfSolves;

	internal SbSoftMesh Mesh;

	internal SbShell Shell;

	internal SkinnedMeshRenderer Smr;

	internal bool IsCloth;

	internal int[] VertIdx;

	internal BoneWeight[] VertWeight;

	internal Dictionary<int, int> VertToLocalIdx;

	internal bool[] IsCoreRegionVertex;

	internal Vector3[] RestWorldPos;

	internal Vector3[] RestWorldNormal;

	internal Vector3[] RestBindPos;

	internal Vector3[] RestBindNormal;

	internal Matrix4x4 BindToWorldRest = Matrix4x4.identity;

	internal float LegacyBindToWorldScaleForDiag = 1f;

	internal int RepBoneIdx = -1;

	internal int[] LocalToApplier;

	internal int BoundVertexCount;

	internal Vector3[] VerifyPureSkinPos;

	internal int[] SeedVertIdx;

	internal int[] TriIndices;

	internal int[] UsedBoneIndices;

	internal int[] BoneIdxToCacheSlotArr;

	internal Matrix4x4[] SkinMatCache;

	internal Vector3[] PureSkinPosCache;

	internal Vector3[] PureSkinNormalCache;

	internal Matrix4x4[] AskinCache;

	internal Matrix4x4[] AskinInvCache;

	internal bool[] SkinNormalNeeded;

	internal SbShell SkinNormalShell;

	internal SbChartResult PendingChart;

	internal int[] ClothFollowLocalIdx;

	internal int[] ClothFollowBodyVert0;

	internal int[] ClothFollowBodyVert1;

	internal int[] ClothFollowBodyVert2;

	internal float[] ClothFollowW0;

	internal float[] ClothFollowW1;

	internal float[] ClothFollowW2;

	internal float[] ClothFollowT;

	internal bool[] ClothFollowSkip;

	internal float[] ClothFollowGap0;

	internal float ClothFollowDistance;

	internal float[] ClothArmKeep;

	internal int[] ClothNbrStart;

	/// <summary>The body parts a proximity-bound cloth region follows: 0 the
	/// breasts, 1 butt, thighs and calves (skirts, tights, shorts, trousers),
	/// 2 the arms (sleeves, 1.0.16). One region of each kind per garment.</summary>
	internal int ClothSpatialKind;

	internal int[] ClothNbrVert;

	internal float[] ClothNbrW;

	internal float[] ClothCoverage;

	internal float[] ClothTight;

	internal float[] ClothFollowS0;

	internal float ClothFollowNSign;

	internal int[] ClothPushSample;

	internal int[] ClothPushStart;

	internal int[] ClothPushRef;

	internal Vector3[] ClothPushRaw;

	internal float[] ClothPushW;

	internal int[] ClothNodeStart;

	internal int[] ClothNodeVert;

	internal int[] ClothNodeRowStart;

	internal int[] ClothNodeRowRef;

	internal float[] ClothNodeW;

	internal float[] ClothNodeRowW;

	internal Vector3[] ClothNodeDisp;

	internal Vector3[] ContactNodeDisp;

	internal int[] SkinUnderTri;

	internal int[] SkinUnderNbr;

	internal int[] SkinUnderCornerStart;

	internal int[] SkinUnderCornerTri;

	internal int[] SkinUnderCloth;

	internal int[] SkinUnderBody;

	internal int[] SkinUnderCur;

	internal int[] SkinUnderWasAt;

	internal int[] SkinUnderWasTri;

	internal int[] SkinUnderWasMask;

	internal int SkinUnderCall = int.MinValue;

	internal int SkinUnderPrevCall = int.MinValue;

	internal Vector3[] ClothTightNormal;

	internal float[] SkinUnderKeep;

	internal float[] SkinUnderPlane;

	internal Vector3[] SkinUnderPure;

	internal Vector3[] SkinUnderShown;

	internal volatile Vector3[] FineContain;

	internal SbFineContain FineContainState;

	internal Dictionary<int, int> SkinUnderBodyIndex;

	internal int[] SkinUnderBodyIndexOf;

	internal List<SbUnderPairs> UnderPairs;

	internal HashSet<SbSkinRegion> UnderTried;

	internal bool UnderGone;

	internal Vector3[] UnderPure;

	internal int[] UnderPureClock;

	internal volatile bool DentShading;

	internal SbContactProxy ProxyFor(SbContactSkin skin)
	{
		if (!SbContactProxy.Dense(skin))
		{
			return null;
		}
		lock (contactProxyLock)
		{
			if (contactProxyOf != skin)
			{
				contactProxyOf = skin;
				contactProxy = null;
				try
				{
					contactProxy = SbContactProxy.Build(skin);
				}
				catch (Exception ex)
				{
					SbMain.Log.LogInfo("[SoftBody] contact: the dense skin's stand-in failed (" + skin.Count + " points): " + ex.Message);
				}
			}
			return contactProxy;
		}
	}

	internal void EnsureContactNormals()
	{
		if (ContactBindNormal != null && ContactWeldOf != null && VertIdx != null && ContactBindNormal.Length == VertIdx.Length)
		{
			return;
		}
		SbOriginalMeshData original = SbSoft.GetOriginal(Smr);
		if (original == null || original.Vertices == null || original.Triangles == null || VertIdx == null)
		{
			return;
		}
		Vector3[] vertices = original.Vertices;
		int[] triangles = original.Triangles;
		int num = vertices.Length;
		Dictionary<long, int> dictionary = new Dictionary<long, int>();
		int[] array = new int[num];
		List<Vector3> list = new List<Vector3>();
		for (int i = 0; i < num; i++)
		{
			Vector3 vector = vertices[i];
			long key = ((long)Mathf.RoundToInt(vector.x * 100000f) * 73856093L) ^ ((long)Mathf.RoundToInt(vector.y * 100000f) * 19349663L) ^ ((long)Mathf.RoundToInt(vector.z * 100000f) * 83492791L);
			if (!dictionary.TryGetValue(key, out var value))
			{
				value = (dictionary[key] = list.Count);
				list.Add(Vector3.zero);
			}
			array[i] = value;
		}
		Vector3[] array2 = list.ToArray();
		for (int j = 0; j + 2 < triangles.Length; j += 3)
		{
			int num2 = triangles[j];
			int num3 = triangles[j + 1];
			int num4 = triangles[j + 2];
			if (num2 < num && num3 < num && num4 < num)
			{
				Vector3 vector2 = Vector3.Cross(vertices[num3] - vertices[num2], vertices[num4] - vertices[num2]);
				array2[array[num2]] += vector2;
				array2[array[num3]] += vector2;
				array2[array[num4]] += vector2;
			}
		}
		for (int k = 0; k < array2.Length; k++)
		{
			array2[k] = array2[k].normalized;
		}
		Dictionary<int, int> dictionary2 = new Dictionary<int, int>();
		List<int> list2 = new List<int>();
		int[] vertIdx = VertIdx;
		foreach (int num5 in vertIdx)
		{
			if (num5 >= 0 && num5 < num && !dictionary2.ContainsKey(array[num5]))
			{
				dictionary2[array[num5]] = list2.Count;
				list2.Add(array[num5]);
			}
		}
		List<int>[] array3 = new List<int>[list2.Count];
		for (int m = 0; m < array3.Length; m++)
		{
			array3[m] = new List<int>(8);
		}
		for (int n = 0; n + 2 < triangles.Length; n += 3)
		{
			for (int num6 = 0; num6 < 3; num6++)
			{
				int num7 = triangles[n + num6];
				int num8 = triangles[n + (num6 + 1) % 3];
				if (num7 < num && num8 < num && dictionary2.TryGetValue(array[num7], out var value2) && dictionary2.TryGetValue(array[num8], out var value3) && value2 != value3 && !array3[value2].Contains(value3))
				{
					array3[value2].Add(value3);
					array3[value3].Add(value2);
				}
			}
		}
		Vector3[] array4 = new Vector3[list2.Count];
		Vector3[] array5 = new Vector3[list2.Count];
		for (int num9 = 0; num9 < array4.Length; num9++)
		{
			array4[num9] = array2[list2[num9]];
		}
		Vector3[] array6 = null;
		for (int num10 = 0; num10 < ContactNormalPassesWide; num10++)
		{
			for (int num11 = 0; num11 < array4.Length; num11++)
			{
				Vector3 vector3 = array4[num11];
				List<int> list3 = array3[num11];
				for (int num12 = 0; num12 < list3.Count; num12++)
				{
					vector3 += array4[list3[num12]];
				}
				array5[num11] = vector3.normalized;
			}
			Vector3[] array7 = array4;
			array4 = array5;
			array5 = array7;
			if (num10 + 1 == ContactNormalPasses)
			{
				array6 = new Vector3[VertIdx.Length];
				for (int num13 = 0; num13 < array6.Length; num13++)
				{
					int num14 = VertIdx[num13];
					array6[num13] = ((num14 >= 0 && num14 < num && dictionary2.TryGetValue(array[num14], out var value4)) ? array4[value4] : Vector3.up);
				}
			}
		}
		Vector3[] array8 = new Vector3[VertIdx.Length];
		for (int num15 = 0; num15 < array8.Length; num15++)
		{
			int num16 = VertIdx[num15];
			array8[num15] = ((num16 >= 0 && num16 < num && dictionary2.TryGetValue(array[num16], out var value5)) ? array4[value5] : Vector3.up);
		}
		int[] array9 = new int[VertIdx.Length];
		int count2 = list2.Count;
		for (int num17 = 0; num17 < array9.Length; num17++)
		{
			int num18 = VertIdx[num17];
			array9[num17] = ((num18 >= 0 && num18 < num && dictionary2.TryGetValue(array[num18], out var value6)) ? value6 : count2++);
		}
		int[] array10 = new int[count2 + 1];
		List<int> list4 = new List<int>();
		for (int num19 = 0; num19 < count2; num19++)
		{
			array10[num19] = list4.Count;
			if (num19 < array3.Length)
			{
				list4.AddRange(array3[num19]);
			}
		}
		array10[count2] = list4.Count;
		ContactWeldOf = array9;
		ContactWeldStart = array10;
		ContactWeldNbr = list4.ToArray();
		ContactBindNormalWide = array8;
		ContactBindNormal = array6 ?? array8;
		ContactSkin = BuildContactSkin(vertices, triangles, array, dictionary2, list2, count2, array10, ContactWeldNbr, array2);
	}

	private SbContactSkin BuildContactSkin(Vector3[] v, int[] tri, int[] weld, Dictionary<int, int> mine, List<int> ids, int count, int[] start, int[] nbr, Vector3[] weldNormal)
	{
		int num = v.Length;
		SbV3[] array = new SbV3[count];
		float[] array2 = new float[count];
		bool[] array3 = new bool[count];
		SbV3[] array4 = new SbV3[count];
		for (int i = 0; i < ids.Count; i++)
		{
			Vector3 vector = weldNormal[ids[i]];
			array4[i] = new SbV3(vector.x, vector.y, vector.z);
		}
		int[] array5 = new int[ids.Count];
		for (int j = 0; j < array5.Length; j++)
		{
			array5[j] = -1;
		}
		for (int k = 0; k < num; k++)
		{
			if (mine.TryGetValue(weld[k], out var value) && array5[value] < 0)
			{
				array5[value] = k;
				array[value] = new SbV3(v[k].x, v[k].y, v[k].z);
			}
		}
		for (int l = ids.Count; l < count; l++)
		{
			array3[l] = true;
		}
		List<int> list = new List<int>();
		for (int m = 0; m + 2 < tri.Length; m += 3)
		{
			int num2 = tri[m];
			int num3 = tri[m + 1];
			int num4 = tri[m + 2];
			if (num2 >= num || num3 >= num || num4 >= num)
			{
				continue;
			}
			int value2;
			bool flag = mine.TryGetValue(weld[num2], out value2);
			int value3;
			bool flag2 = mine.TryGetValue(weld[num3], out value3);
			int value4;
			bool flag3 = mine.TryGetValue(weld[num4], out value4);
			if (flag && flag2 && flag3)
			{
				float num5 = Vector3.Cross(v[num3] - v[num2], v[num4] - v[num2]).magnitude / 6f;
				array2[value2] += num5;
				array2[value3] += num5;
				array2[value4] += num5;
				if (value2 != value3 && value3 != value4 && value2 != value4)
				{
					list.Add(value2);
					list.Add(value3);
					list.Add(value4);
				}
			}
			else
			{
				if (flag)
				{
					array3[value2] = true;
				}
				if (flag2)
				{
					array3[value3] = true;
				}
				if (flag3)
				{
					array3[value4] = true;
				}
			}
		}
		float bindPerMeter = SbUnits.U;
		Vector3[] pureSkinPosCache = PureSkinPosCache;
		if (pureSkinPosCache != null && VertIdx != null && pureSkinPosCache.Length == VertIdx.Length)
		{
			int[] array6 = new int[ids.Count];
			for (int n = 0; n < array6.Length; n++)
			{
				array6[n] = -1;
			}
			for (int num6 = 0; num6 < VertIdx.Length; num6++)
			{
				int num7 = VertIdx[num6];
				if (num7 >= 0 && num7 < num && mine.TryGetValue(weld[num7], out var value5) && array6[value5] < 0)
				{
					array6[value5] = num6;
				}
			}
			double num8 = 0.0;
			double num9 = 0.0;
			for (int num10 = 0; num10 < ids.Count; num10++)
			{
				for (int num11 = start[num10]; num11 < start[num10 + 1]; num11++)
				{
					int num12 = nbr[num11];
					if (num12 < ids.Count && array6[num10] >= 0 && array6[num12] >= 0)
					{
						num8 += Math.Sqrt((array[num10] - array[num12]).Sqr);
						num9 += (double)(pureSkinPosCache[array6[num10]] - pureSkinPosCache[array6[num12]]).magnitude;
					}
				}
			}
			if (num8 > 0.0 && num9 > 0.0)
			{
				bindPerMeter = (float)((double)SbUnits.U * num8 / num9);
			}
		}
		SbContactSkin sbContactSkin = SbContactSkin.Build(count, start, nbr, array, array2, array3, bindPerMeter, array4, new SbV3(0f, 1f, 0f));
		sbContactSkin.Pos = array;
		sbContactSkin.Tri = list.ToArray();
		return sbContactSkin;
	}

	internal Vector3 ContactNormal(int i)
	{
		return ContactNormal(i, ContactBindNormal);
	}

	internal Vector3 ContactNormalWide(int i)
	{
		return ContactNormal(i, ContactBindNormalWide);
	}

	private Vector3 ContactNormal(int i, Vector3[] n)
	{
		Matrix4x4[] askinCache = AskinCache;
		if (n == null || askinCache == null || i >= n.Length || i >= askinCache.Length)
		{
			if (PureSkinNormalCache == null || i >= PureSkinNormalCache.Length)
			{
				return Vector3.up;
			}
			return PureSkinNormalCache[i];
		}
		Vector3 vector = n[i];
		ref Matrix4x4 reference = ref askinCache[i];
		Vector3 vector2 = new Vector3(reference.m00 * vector.x + reference.m01 * vector.y + reference.m02 * vector.z, reference.m10 * vector.x + reference.m11 * vector.y + reference.m12 * vector.z, reference.m20 * vector.x + reference.m21 * vector.y + reference.m22 * vector.z);
		float magnitude = vector2.magnitude;
		if (!(magnitude > 1E-12f))
		{
			return Vector3.up;
		}
		return vector2 / magnitude;
	}
}
