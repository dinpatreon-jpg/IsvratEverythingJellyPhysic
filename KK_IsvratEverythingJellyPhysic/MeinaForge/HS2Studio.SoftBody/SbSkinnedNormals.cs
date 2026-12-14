using System;
using System.Collections.Generic;
using UnityEngine;

namespace HS2Studio.SoftBody;

internal sealed class SbSkinnedNormals
{
	private readonly int[] topology;

	private readonly int[] support;

	private int[] fallbackVertices;

	private int[] usedBones;

	private int bodySignature = int.MinValue;

	/// <summary>Snapshot took the bones; the skin matrices of the
	/// fallback vertices (and their inverses) are still to be made - by the
	/// stages, on the thread that runs them.</summary>
	private bool fallbackPending;

	private readonly Matrix4x4[] boneMatrices;

	private readonly Matrix4x4[] skin;

	private readonly Matrix4x4[] inverse;

	private readonly Vector3[] native;

	private readonly Vector3[] deformed;

	private readonly Vector3[] nativeFaces;

	private readonly Vector3[] deformedFaces;

	private readonly bool[] moved;

	private readonly bool[] activeFaces;

	private bool[] dentLi;

	private Vector3[] sumB;

	private Vector3[] sumA;

	private bool anyDent;

	private readonly SbSkinRegion[] matrixRegion;

	private readonly int[] matrixLocal;

	private static readonly Action<int> skinChunk = SkinDispatch;

	private static readonly Action<int> faceChunk = FaceDispatch;

	private static readonly Action<int> sumChunk = SumDispatch;

	private static readonly Action<int> normalChunk = NormalDispatch;

	private static SbSkinnedNormals activeJob;

	private SbSkinApplier jobApplier;

	private SbOriginalMeshData jobOriginal;

	private bool jobTangents;

	private bool workerStuck;

	private int chunks;

	internal int ParallelStages;

	internal SbSkinnedNormals(SbSkinApplier ap, SbOriginalMeshData orig)
	{
		topology = ap.AffectedTriVerts;
		HashSet<int> hashSet = new HashSet<int>(topology);
		support = new int[hashSet.Count];
		hashSet.CopyTo(support);
		Array.Sort(support);
		boneMatrices = new Matrix4x4[Math.Min(orig.Bones.Length, orig.Bindposes.Length)];
		int num = orig.Vertices.Length;
		matrixRegion = new SbSkinRegion[num];
		matrixLocal = new int[num];
		RefreshSources(ap, orig);
		skin = new Matrix4x4[num];
		inverse = new Matrix4x4[num];
		native = new Vector3[num];
		deformed = new Vector3[num];
		moved = new bool[num];
		nativeFaces = new Vector3[topology.Length / 3];
		deformedFaces = new Vector3[nativeFaces.Length];
		activeFaces = new bool[nativeFaces.Length];
	}

	private void RefreshSources(SbSkinApplier ap, SbOriginalMeshData orig)
	{
		bodySignature = ap.AskinTableSignature;
		Array.Clear(matrixRegion, 0, matrixRegion.Length);
		int[] clothFollowLocalIdx;
		for (int i = 0; i < ap.Regions.Count; i++)
		{
			SbSkinRegion sbSkinRegion = ap.Regions[i];
			if (ap.IsCloth)
			{
				if (sbSkinRegion.ClothFollowLocalIdx != null)
				{
					clothFollowLocalIdx = sbSkinRegion.ClothFollowLocalIdx;
					foreach (int num in clothFollowLocalIdx)
					{
						int num2 = sbSkinRegion.VertIdx[num];
						matrixRegion[num2] = sbSkinRegion;
						matrixLocal[num2] = num;
					}
				}
			}
			else if (ap.RegionEnabled != null && ap.RegionEnabled[i])
			{
				for (int k = 0; k < sbSkinRegion.VertIdx.Length; k++)
				{
					int num3 = sbSkinRegion.VertIdx[k];
					matrixRegion[num3] = sbSkinRegion;
					matrixLocal[num3] = k;
				}
			}
		}
		List<int> list = new List<int>();
		HashSet<int> hashSet = new HashSet<int>();
		clothFollowLocalIdx = support;
		foreach (int num4 in clothFollowLocalIdx)
		{
			if (matrixRegion[num4] == null)
			{
				list.Add(num4);
				BoneWeight boneWeight = orig.Weights[num4];
				int num5 = boneMatrices.Length;
				if (boneWeight.weight0 > 0f && boneWeight.boneIndex0 >= 0 && boneWeight.boneIndex0 < num5)
				{
					hashSet.Add(boneWeight.boneIndex0);
				}
				if (boneWeight.weight1 > 0f && boneWeight.boneIndex1 >= 0 && boneWeight.boneIndex1 < num5)
				{
					hashSet.Add(boneWeight.boneIndex1);
				}
				if (boneWeight.weight2 > 0f && boneWeight.boneIndex2 >= 0 && boneWeight.boneIndex2 < num5)
				{
					hashSet.Add(boneWeight.boneIndex2);
				}
				if (boneWeight.weight3 > 0f && boneWeight.boneIndex3 >= 0 && boneWeight.boneIndex3 < num5)
				{
					hashSet.Add(boneWeight.boneIndex3);
				}
			}
		}
		fallbackVertices = list.ToArray();
		usedBones = new int[hashSet.Count];
		hashSet.CopyTo(usedBones);
	}

	internal bool Matches(SbSkinApplier ap)
	{
		return topology == ap.AffectedTriVerts;
	}

	private static void Add(ref Matrix4x4 a, Matrix4x4[] bones, int i, float weight)
	{
		if (!(weight <= 0f) && i >= 0 && i < bones.Length)
		{
			Matrix4x4 matrix4x = bones[i];
			a.m00 += matrix4x.m00 * weight;
			a.m01 += matrix4x.m01 * weight;
			a.m02 += matrix4x.m02 * weight;
			a.m03 += matrix4x.m03 * weight;
			a.m10 += matrix4x.m10 * weight;
			a.m11 += matrix4x.m11 * weight;
			a.m12 += matrix4x.m12 * weight;
			a.m13 += matrix4x.m13 * weight;
			a.m20 += matrix4x.m20 * weight;
			a.m21 += matrix4x.m21 * weight;
			a.m22 += matrix4x.m22 * weight;
			a.m23 += matrix4x.m23 * weight;
		}
	}

	private static Vector3 Rotate(Vector3 value, Vector3 axis, float factor, bool halfTurn)
	{
		if (halfTurn)
		{
			return axis * (2f * Vector3.Dot(axis, value)) - value;
		}
		Vector3 vector = Vector3.Cross(axis, value);
		return value + vector + Vector3.Cross(axis, vector) * factor;
	}

	private void Accum(SbSkinApplier ap, int li, ref Vector3 before, ref Vector3 after, ref bool active)
	{
		for (int i = ap.TriAdjStart[li]; i < ap.TriAdjStart[li + 1]; i++)
		{
			int num = ap.TriAdjBase[i] / 3;
			before += nativeFaces[num];
			after += deformedFaces[num];
			active |= activeFaces[num];
		}
	}

	internal void Update(SbSkinApplier ap, SbOriginalMeshData orig, bool tangents)
	{
		TryUpdate(ap, orig, tangents, parallel: false);
	}

	internal bool TryUpdate(SbSkinApplier ap, SbOriginalMeshData orig, bool tangents, bool parallel)
	{
		Snapshot(ap, orig);
		return RunStages(ap, orig, tangents, parallel);
	}

	internal void Snapshot(SbSkinApplier ap, SbOriginalMeshData orig)
	{
		if (!ap.IsCloth && bodySignature != ap.AskinTableSignature)
		{
			RefreshSources(ap, orig);
		}
		int[] array = usedBones;
		foreach (int num in array)
		{
			boneMatrices[num] = ((orig.Bones[num] != null) ? (orig.Bones[num].localToWorldMatrix * orig.Bindposes[num]) : Matrix4x4.identity);
		}
		// Only the bones on the main thread. The per-vertex skin
		// matrix and its inverse of every fallback vertex (the ring around
		// the simulated skin, the parts of a garment that do not follow) is
		// left to the stages: with a jacket over the mesh breasts that is
		// thousands of 4x4 inverses, too many for the main thread.
		fallbackPending = true;
	}

	/// <summary>The skin matrix and its inverse of every fallback vertex, from
	/// the bones Snapshot took - on the thread that runs the stages.</summary>
	private void SkinFallback(SbOriginalMeshData orig)
	{
		if (!fallbackPending)
		{
			return;
		}
		fallbackPending = false;
		int[] array = fallbackVertices;
		foreach (int num2 in array)
		{
			BoneWeight boneWeight = orig.Weights[num2];
			Matrix4x4 a = default(Matrix4x4);
			Add(ref a, boneMatrices, boneWeight.boneIndex0, boneWeight.weight0);
			Add(ref a, boneMatrices, boneWeight.boneIndex1, boneWeight.weight1);
			Add(ref a, boneMatrices, boneWeight.boneIndex2, boneWeight.weight2);
			Add(ref a, boneMatrices, boneWeight.boneIndex3, boneWeight.weight3);
			a.m33 = 1f;
			skin[num2] = a;
			AffineInverse(ref a, ref inverse[num2]);
		}
	}

	/// <summary>Inverse of an affine matrix (last row 0 0 0 1) in managed
	/// code - safe off the main thread. A singular one gives zero, as
	/// Matrix4x4.inverse does.</summary>
	private static void AffineInverse(ref Matrix4x4 m, ref Matrix4x4 r)
	{
		float c00 = m.m11 * m.m22 - m.m12 * m.m21;
		float c01 = m.m12 * m.m20 - m.m10 * m.m22;
		float c02 = m.m10 * m.m21 - m.m11 * m.m20;
		float det = m.m00 * c00 + m.m01 * c01 + m.m02 * c02;
		if (det > -1E-12f && det < 1E-12f)
		{
			r = default(Matrix4x4);
			return;
		}
		float k = 1f / det;
		float i00 = c00 * k;
		float i01 = (m.m02 * m.m21 - m.m01 * m.m22) * k;
		float i02 = (m.m01 * m.m12 - m.m02 * m.m11) * k;
		float i10 = c01 * k;
		float i11 = (m.m00 * m.m22 - m.m02 * m.m20) * k;
		float i12 = (m.m02 * m.m10 - m.m00 * m.m12) * k;
		float i20 = c02 * k;
		float i21 = (m.m01 * m.m20 - m.m00 * m.m21) * k;
		float i22 = (m.m00 * m.m11 - m.m01 * m.m10) * k;
		r.m00 = i00;
		r.m01 = i01;
		r.m02 = i02;
		r.m03 = 0f - (i00 * m.m03 + i01 * m.m13 + i02 * m.m23);
		r.m10 = i10;
		r.m11 = i11;
		r.m12 = i12;
		r.m13 = 0f - (i10 * m.m03 + i11 * m.m13 + i12 * m.m23);
		r.m20 = i20;
		r.m21 = i21;
		r.m22 = i22;
		r.m23 = 0f - (i20 * m.m03 + i21 * m.m13 + i22 * m.m23);
		r.m30 = 0f;
		r.m31 = 0f;
		r.m32 = 0f;
		r.m33 = 1f;
	}

	internal bool RunStages(SbSkinApplier ap, SbOriginalMeshData orig, bool tangents, bool parallel)
	{
		jobApplier = ap;
		jobOriginal = orig;
		jobTangents = tangents && orig.HasTangents && ap.WorkTangents != null;
		workerStuck = false;
		ParallelStages = 0;
		activeJob = this;
		try
		{
			SkinFallback(orig);
			PrepareDent(ap);
			if (!RunStage(support.Length, skinChunk, parallel))
			{
				return false;
			}
			if (!RunStage(nativeFaces.Length, faceChunk, parallel))
			{
				return false;
			}
			if (anyDent && !RunStage(ap.AffectedVertList.Length, sumChunk, parallel))
			{
				return false;
			}
			if (!RunStage(ap.AffectedVertList.Length, normalChunk, parallel))
			{
				return false;
			}
			ap.LastNormalTriangles = topology.Length / 3;
			ap.LastTangentTriangles = 0;
			return true;
		}
		finally
		{
			if (!workerStuck)
			{
				jobApplier = null;
				jobOriginal = null;
				activeJob = null;
			}
		}
	}

	internal bool AllSerial(SbSkinApplier ap)
	{
		if (support.Length < 1500 && nativeFaces.Length < 1500)
		{
			return ap.AffectedVertList.Length < 1500;
		}
		return false;
	}

	internal void RunSerial(SbSkinApplier ap, SbOriginalMeshData orig, bool tangents)
	{
		jobApplier = ap;
		jobOriginal = orig;
		jobTangents = tangents && orig.HasTangents && ap.WorkTangents != null;
		workerStuck = false;
		ParallelStages = 0;
		chunks = 1;
		try
		{
			SkinFallback(orig);
			PrepareDent(ap);
			SkinChunk(0);
			FaceChunk(0);
			if (anyDent)
			{
				SumChunk(0);
			}
			NormalChunk(0);
			ap.LastNormalTriangles = topology.Length / 3;
			ap.LastTangentTriangles = 0;
		}
		finally
		{
			jobApplier = null;
			jobOriginal = null;
		}
	}

	private bool RunStage(int count, Action<int> action, bool parallel)
	{
		if (parallel && count >= 1500 && SbWorkers.Available)
		{
			chunks = Math.Min(SbWorkers.ParallelWidth * 4, Math.Max(1, (count + 255) / 256));
			if (SbWorkers.Run(action, chunks, out var error, out var hang))
			{
				ParallelStages++;
				return true;
			}
			workerStuck = hang;
			SbSkin.HandleBatchResult("pose-space shading", ok: false, error, hang);
			if (hang)
			{
				return false;
			}
		}
		chunks = 1;
		action(0);
		return true;
	}

	private static void SkinDispatch(int chunk)
	{
		activeJob.SkinChunk(chunk);
	}

	private static void FaceDispatch(int chunk)
	{
		activeJob.FaceChunk(chunk);
	}

	private static void NormalDispatch(int chunk)
	{
		activeJob.NormalChunk(chunk);
	}

	private static void SumDispatch(int chunk)
	{
		activeJob.SumChunk(chunk);
	}

	private void PrepareDent(SbSkinApplier ap)
	{
		anyDent = false;
		if (ap.IsCloth || ap.Regions == null || ap.AskinRegionOfVert == null || ap.VertToLocalIdxArr == null)
		{
			return;
		}
		for (int i = 0; i < ap.Regions.Count; i++)
		{
			SbSkinRegion sbSkinRegion = ap.Regions[i];
			if (sbSkinRegion != null && sbSkinRegion.DentShading)
			{
				anyDent = true;
				break;
			}
		}
		if (anyDent)
		{
			int num = ap.AffectedVertList.Length;
			if (dentLi == null || dentLi.Length != num)
			{
				dentLi = new bool[num];
				sumB = new Vector3[num];
				sumA = new Vector3[num];
			}
			int[] askinRegionOfVert = ap.AskinRegionOfVert;
			bool flag = false;
			for (int j = 0; j < num; j++)
			{
				int num2 = ((j < askinRegionOfVert.Length) ? askinRegionOfVert[j] : (-1));
				SbSkinRegion sbSkinRegion2 = ((num2 >= 0 && num2 < ap.Regions.Count) ? ap.Regions[num2] : null);
				dentLi[j] = sbSkinRegion2 != null && sbSkinRegion2.DentShading;
				flag |= dentLi[j];
			}
			anyDent = flag;
		}
	}

	private bool DentFace(SbSkinApplier ap, int a, int b, int c)
	{
		int[] vertToLocalIdxArr = ap.VertToLocalIdxArr;
		int num = vertToLocalIdxArr.Length;
		int num2 = ((a < num) ? vertToLocalIdxArr[a] : (-1));
		int num3 = ((b < num) ? vertToLocalIdxArr[b] : (-1));
		int num4 = ((c < num) ? vertToLocalIdxArr[c] : (-1));
		if ((num2 < 0 || num2 >= dentLi.Length || !dentLi[num2]) && (num3 < 0 || num3 >= dentLi.Length || !dentLi[num3]))
		{
			if (num4 >= 0 && num4 < dentLi.Length)
			{
				return dentLi[num4];
			}
			return false;
		}
		return true;
	}

	private void SumChunk(int chunk)
	{
		SbSkinApplier sbSkinApplier = jobApplier;
		SbWorkers.ChunkRange(sbSkinApplier.AffectedVertList.Length, chunks, chunk, out var start, out var end);
		for (int i = start; i < end; i++)
		{
			Vector3 before = Vector3.zero;
			Vector3 after = Vector3.zero;
			bool active = false;
			int num = ((sbSkinApplier.SeamGroupOfVert != null) ? sbSkinApplier.SeamGroupOfVert[i] : (-1));
			if (num >= 0)
			{
				int[] array = sbSkinApplier.SeamGroups[num];
				foreach (int li in array)
				{
					Accum(sbSkinApplier, li, ref before, ref after, ref active);
				}
			}
			else
			{
				Accum(sbSkinApplier, i, ref before, ref after, ref active);
			}
			float magnitude = before.magnitude;
			float magnitude2 = after.magnitude;
			sumB[i] = ((magnitude > 1E-12f) ? (before / magnitude) : Vector3.zero);
			sumA[i] = ((magnitude2 > 1E-12f) ? (after / magnitude2) : Vector3.zero);
		}
	}

	private void DentSmooth(SbSkinApplier ap, int i, ref Vector3 before, ref Vector3 after)
	{
		int[] vertToLocalIdxArr = ap.VertToLocalIdxArr;
		int n = vertToLocalIdxArr.Length;
		Vector3 b = Vector3.zero;
		Vector3 a = Vector3.zero;
		int num = ((ap.SeamGroupOfVert != null) ? ap.SeamGroupOfVert[i] : (-1));
		if (num >= 0)
		{
			int[] array = ap.SeamGroups[num];
			foreach (int li in array)
			{
				DentSmoothOne(ap, li, vertToLocalIdxArr, n, ref b, ref a);
			}
		}
		else
		{
			DentSmoothOne(ap, i, vertToLocalIdxArr, n, ref b, ref a);
		}
		if (b.sqrMagnitude > 1E-12f && a.sqrMagnitude > 1E-12f)
		{
			before = b;
			after = a;
		}
	}

	private void DentSmoothOne(SbSkinApplier ap, int li, int[] m, int n, ref Vector3 b, ref Vector3 a)
	{
		for (int i = ap.TriAdjStart[li]; i < ap.TriAdjStart[li + 1]; i++)
		{
			int num = ap.TriAdjBase[i];
			int num2 = num / 3;
			for (int j = 0; j < 3; j++)
			{
				int num3 = topology[num + j];
				int num4 = ((num3 < n) ? m[num3] : (-1));
				if (num4 >= 0 && num4 < sumB.Length)
				{
					b += sumB[num4];
					a += sumA[num4];
				}
				else
				{
					b += nativeFaces[num2];
					a += deformedFaces[num2];
				}
			}
		}
	}

	private void SkinChunk(int chunk)
	{
		SbWorkers.ChunkRange(support.Length, chunks, chunk, out var start, out var end);
		SbSkinApplier sbSkinApplier = jobApplier;
		SbOriginalMeshData sbOriginalMeshData = jobOriginal;
		for (int i = start; i < end; i++)
		{
			int num = support[i];
			SbSkinRegion sbSkinRegion = matrixRegion[num];
			Matrix4x4 matrix4x;
			if (sbSkinRegion != null)
			{
				int num2 = matrixLocal[num];
				matrix4x = sbSkinRegion.AskinCache[num2];
				inverse[num] = sbSkinRegion.AskinInvCache[num2];
			}
			else
			{
				matrix4x = skin[num];
			}
			skin[num] = matrix4x;
			native[num] = ((sbSkinRegion != null && !sbSkinRegion.IsCloth) ? sbSkinRegion.PureSkinPosCache[matrixLocal[num]] : matrix4x.MultiplyPoint3x4(sbOriginalMeshData.Vertices[num]));
			Vector3 v = sbSkinApplier.WorkVerts[num] - sbOriginalMeshData.BaseVertices[num];
			deformed[num] = native[num] + matrix4x.MultiplyVector(v);
			moved[num] = v.x != 0f || v.y != 0f || v.z != 0f;
		}
	}

	/// <summary>Faces the deformation turned over (their deformed normal
	/// against their own), summed over frames until the log reads them
	/// (SbSkin's tears line).</summary>
	internal static int FoldedFaces;

	private void FaceChunk(int chunk)
	{
		SbWorkers.ChunkRange(nativeFaces.Length, chunks, chunk, out var start, out var end);
		int folded = 0;
		for (int i = start; i < end; i++)
		{
			int num = i * 3;
			int num2 = topology[num];
			int num3 = topology[num + 1];
			int num4 = topology[num + 2];
			Vector3 vector = Vector3.Cross(native[num3] - native[num2], native[num4] - native[num2]);
			Vector3 vector2 = Vector3.Cross(deformed[num3] - deformed[num2], deformed[num4] - deformed[num2]);
			bool flag = vector.sqrMagnitude > 1E-20f && vector2.sqrMagnitude > 1E-20f;
			nativeFaces[i] = (flag ? (vector / (float)Math.Sqrt(vector.sqrMagnitude)) : Vector3.zero);
			deformedFaces[i] = (flag ? (vector2 / (float)Math.Sqrt(vector2.sqrMagnitude)) : Vector3.zero);
			if (flag && Vector3.Dot(vector, vector2) < 0f)
			{
				folded++;
			}
			if (flag && anyDent && DentFace(jobApplier, num2, num3, num4))
			{
				float num5 = Vector3.Dot(nativeFaces[i], deformedFaces[i]);
				if (num5 < 0.2f)
				{
					float num6 = ((num5 > 0f) ? (num5 / 0.2f) : 0f);
					deformedFaces[i] = nativeFaces[i] + (deformedFaces[i] - nativeFaces[i]) * num6;
				}
			}
			else if (flag && Vector3.Dot(nativeFaces[i], deformedFaces[i]) < 0f)
			{
				deformedFaces[i] = nativeFaces[i];
			}
			activeFaces[i] = moved[num2] || moved[num3] || moved[num4];
		}
		if (folded > 0)
		{
			System.Threading.Interlocked.Add(ref FoldedFaces, folded);
		}
	}

	private void NormalChunk(int chunk)
	{
		SbSkinApplier sbSkinApplier = jobApplier;
		SbOriginalMeshData sbOriginalMeshData = jobOriginal;
		bool flag = jobTangents;
		SbWorkers.ChunkRange(sbSkinApplier.AffectedVertList.Length, chunks, chunk, out var start, out var end);
		for (int i = start; i < end; i++)
		{
			int num = sbSkinApplier.AffectedVertList[i];
			bool active = false;
			Vector3 before = Vector3.zero;
			Vector3 after = Vector3.zero;
			int num2 = ((sbSkinApplier.SeamGroupOfVert != null) ? sbSkinApplier.SeamGroupOfVert[i] : (-1));
			if (num2 >= 0)
			{
				int[] array = sbSkinApplier.SeamGroups[num2];
				foreach (int li in array)
				{
					Accum(sbSkinApplier, li, ref before, ref after, ref active);
				}
			}
			else
			{
				Accum(sbSkinApplier, i, ref before, ref after, ref active);
			}
			if (anyDent && dentLi[i])
			{
				DentSmooth(sbSkinApplier, i, ref before, ref after);
			}
			bool flag2 = active && (!sbSkinApplier.HasExclusions || !sbSkinApplier.ExcludedVert[i]) && before.sqrMagnitude > 1E-12f && after.sqrMagnitude > 1E-12f;
			sbSkinApplier.NormalDeformed[i] = flag2;
			if (flag)
			{
				sbSkinApplier.TangentDeformed[i] = flag2;
			}
			if (!flag2)
			{
				sbSkinApplier.WorkNormals[num] = sbOriginalMeshData.Normals[num];
				if (flag)
				{
					sbSkinApplier.WorkTangents[num] = sbOriginalMeshData.Tangents[num];
				}
				continue;
			}
			before.Normalize();
			after.Normalize();
			if (before.x == after.x && before.y == after.y && before.z == after.z)
			{
				sbSkinApplier.WorkNormals[num] = sbOriginalMeshData.Normals[num];
				if (flag)
				{
					sbSkinApplier.WorkTangents[num] = sbOriginalMeshData.Tangents[num];
				}
				continue;
			}
			float num3 = Mathf.Clamp(Vector3.Dot(before, after), -1f, 1f);
			if (num3 < 0.258819f)
			{
				Vector3 vector = after - before * num3;
				if (vector.sqrMagnitude < 1E-12f)
				{
					sbSkinApplier.WorkNormals[num] = sbOriginalMeshData.Normals[num];
					if (flag)
					{
						sbSkinApplier.WorkTangents[num] = sbOriginalMeshData.Tangents[num];
					}
					continue;
				}
				after = before * 0.258819f + vector.normalized * 0.9659258f;
				num3 = 0.258819f;
			}
			bool flag3 = num3 < -0.99999f;
			Vector3 axis = (flag3 ? Vector3.Cross(before, (Mathf.Abs(before.x) < 0.7071f) ? Vector3.right : Vector3.up).normalized : Vector3.Cross(before, after));
			float factor = (flag3 ? 0f : (1f / (1f + num3)));
			Vector3 v = Rotate(skin[num].MultiplyVector(sbOriginalMeshData.Normals[num]), axis, factor, flag3);
			Vector3 vector2 = inverse[num].MultiplyVector(v);
			if (vector2.sqrMagnitude > 1E-12f)
			{
				sbSkinApplier.WorkNormals[num] = vector2.normalized;
			}
			else
			{
				sbSkinApplier.WorkNormals[num] = sbOriginalMeshData.Normals[num];
			}
			if (flag)
			{
				Vector4 vector3 = sbOriginalMeshData.Tangents[num];
				Vector3 value = skin[num].MultiplyVector(new Vector3(vector3.x, vector3.y, vector3.z));
				value = Rotate(value, axis, factor, flag3);
				value = inverse[num].MultiplyVector(value).normalized;
				sbSkinApplier.WorkTangents[num] = new Vector4(value.x, value.y, value.z, vector3.w);
			}
		}
	}
}
