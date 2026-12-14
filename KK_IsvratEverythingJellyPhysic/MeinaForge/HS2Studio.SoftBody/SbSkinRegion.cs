using System;
using System.Collections.Generic;
using UnityEngine;

namespace HS2Studio.SoftBody;

internal sealed class SbSkinRegion
{
	internal Vector3[] ContactBindNormal;

	internal int[] ContactWeldOf;

	internal int[] ContactWeldStart;

	internal int[] ContactWeldNbr;

	internal SbContactSkin ContactSkin;

	internal SbContactSkin SoftPrefetched;

	private SbContactProxy contactProxy;

	private SbContactSkin contactProxyOf;

	private readonly object contactProxyLock = new object();

	internal volatile SbContactFineShown FineShown;

	/// <summary>How wide the skin is read for a point's contact normal: this
	/// share of the square root of the region's area (about 2 cm on a
	/// breast), measured in distance. The normal is the part's shape at
	/// that size whatever the mesh's density: a dense nipple, a fold or a
	/// seam of a few millimetres does not turn it, so every point of such
	/// a detail looks for a body the way the skin around it does.</summary>
	internal static float ContactNormalReach = 0.1f;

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
	/// 2 the arms (sleeves). One region of each kind per garment.</summary>
	internal int ClothSpatialKind;

	internal int[] ClothNbrVert;

	internal float[] ClothNbrW;

	internal float[] ClothCoverage;

	internal float[] ClothTight;

	internal float[] ClothFollowS0;

	/// <summary>Per follow row, the part of its skin ride (SbSkin.ClothBoundShare)
	/// a row keeps near a garment edge that spans more skin than its own
	/// length - cloth bridging a cleavage or lying in a fold: 0 at such an
	/// edge, 1 from 2.5 cm away. Null: the garment has no such edge.</summary>
	internal float[] ClothBoundFade;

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
		Vector3[] areaVec = (Vector3[])array2.Clone();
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
		Vector3[] narrow;
		ShapeNormals(vertices, array, areaVec, list2, out narrow);
		Vector3[] array6 = new Vector3[VertIdx.Length];
		for (int num15 = 0; num15 < array6.Length; num15++)
		{
			int num16 = VertIdx[num15];
			if (num16 >= 0 && num16 < num && dictionary2.TryGetValue(array[num16], out var value5))
			{
				array6[num15] = narrow[value5];
			}
			else
			{
				array6[num15] = Vector3.up;
			}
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
		ContactBindNormal = array6;
		ContactSkin = BuildContactSkin(vertices, triangles, array, dictionary2, list2, count2, array10, ContactWeldNbr, array2);
	}

	/// <summary>
	/// The region's contact normals (bind pose, one per welded point of
	/// ids): each is the mean of the skin's face normals around it,
	/// weighted by their area and by their distance from the point (a
	/// smooth bump reaching 2.83 widths; the width is ContactNormalReach x
	/// the square root of the region's area). The skin around is every point of the mesh near the
	/// region, taken together cell by cell (a third of the width, eight
	/// facings to a cell), so a dense patch costs what a coarse one does
	/// and a patch that shares no edge with the skin under it is read with
	/// it. Skin that faces away from the point's own side (the chest under
	/// a breast's fold) is left out: the mean is taken three times, each
	/// time with the side the last one found.
	/// </summary>
	private static void ShapeNormals(Vector3[] v, int[] weld, Vector3[] areaVec, List<int> ids, out Vector3[] narrow)
	{
		int n = ids.Count;
		narrow = new Vector3[n];
		Vector3[] wpos = new Vector3[areaVec.Length];
		bool[] wset = new bool[areaVec.Length];
		for (int i = 0; i < v.Length; i++)
		{
			int w = weld[i];
			if (!wset[w])
			{
				wset[w] = true;
				wpos[w] = v[i];
			}
		}
		double area = 0.0;
		Vector3 lo = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
		Vector3 hi = new Vector3(float.MinValue, float.MinValue, float.MinValue);
		for (int i = 0; i < n; i++)
		{
			area += areaVec[ids[i]].magnitude;
			Vector3 p = wpos[ids[i]];
			lo = Vector3.Min(lo, p);
			hi = Vector3.Max(hi, p);
			narrow[i] = areaVec[ids[i]].normalized;
		}
		// A face's cross product is twice its area, and each face gives it
		// to its three points.
		float size = (float)Math.Sqrt(area / 6.0);
		if (!(size > 0f) || n == 0)
		{
			return;
		}
		float reachN = 2.83f * ContactNormalReach * size;
		float cell = Mathf.Max(1E-06f, ContactNormalReach * size / 3f);
		Vector3 pad = new Vector3(reachN, reachN, reachN);
		lo -= pad;
		hi += pad;
		Dictionary<long, int> cellOf = new Dictionary<long, int>();
		List<Vector3> sumVec = new List<Vector3>();
		List<Vector3> sumPos = new List<Vector3>();
		List<float> sumW = new List<float>();
		for (int w = 0; w < areaVec.Length; w++)
		{
			if (!wset[w])
			{
				continue;
			}
			Vector3 a = areaVec[w];
			float m = a.magnitude;
			Vector3 p = wpos[w];
			if (!(m > 0f) || p.x < lo.x || p.y < lo.y || p.z < lo.z || p.x > hi.x || p.y > hi.y || p.z > hi.z)
			{
				continue;
			}
			long cx = (long)Mathf.FloorToInt((p.x - lo.x) / cell);
			long cy = (long)Mathf.FloorToInt((p.y - lo.y) / cell);
			long cz = (long)Mathf.FloorToInt((p.z - lo.z) / cell);
			long facing = ((a.x < 0f) ? 1 : 0) | ((a.y < 0f) ? 2 : 0) | ((a.z < 0f) ? 4 : 0);
			long key = (((cx * 2097152L + cy) * 2097152L + cz) << 3) | facing;
			if (!cellOf.TryGetValue(key, out var at))
			{
				at = (cellOf[key] = sumVec.Count);
				sumVec.Add(Vector3.zero);
				sumPos.Add(Vector3.zero);
				sumW.Add(0f);
			}
			sumVec[at] += a;
			sumPos[at] += p * m;
			sumW[at] += m;
		}
		int count = sumVec.Count;
		Vector3[] aVec = sumVec.ToArray();
		Vector3[] aPos = new Vector3[count];
		Vector3[] aDir = new Vector3[count];
		for (int j = 0; j < count; j++)
		{
			aPos[j] = sumPos[j] / sumW[j];
			aDir[j] = aVec[j].normalized;
		}
		Vector3[] next = new Vector3[n];
		for (int pass = 0; pass < 3; pass++)
		{
			// Three times, each from the side the last one found.
			float over = 1f / (reachN * reachN);
			for (int i = 0; i < n; i++)
			{
				Vector3 p = wpos[ids[i]];
				Vector3 side = narrow[i];
				bool sided = side.sqrMagnitude > 0.25f;
				Vector3 sum = Vector3.zero;
				for (int j = 0; j < count; j++)
				{
					Vector3 d = aPos[j] - p;
					float q = 1f - (d.x * d.x + d.y * d.y + d.z * d.z) * over;
					if (!(q > 0f))
					{
						continue;
					}
					float g = 1f;
					if (sided)
					{
						// Full for skin facing within 72 degrees of the point's
						// side, none past 102.
						g = (side.x * aDir[j].x + side.y * aDir[j].y + side.z * aDir[j].z + 0.2f) * 2f;
						if (!(g > 0f))
						{
							continue;
						}
						g = ((g >= 1f) ? 1f : (g * g * (3f - 2f * g)));
					}
					sum += aVec[j] * (q * q * g);
				}
				float len = sum.magnitude;
				next[i] = ((len > 1E-20f) ? (sum / len) : side);
			}
			Vector3[] swap = narrow;
			narrow = next;
			next = swap;
		}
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
