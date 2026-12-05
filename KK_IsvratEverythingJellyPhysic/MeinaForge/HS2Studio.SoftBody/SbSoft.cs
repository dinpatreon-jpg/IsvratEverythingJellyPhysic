using System;
using System.Collections.Generic;
using System.Diagnostics;
using MeinaForge.Compatibility;
using UnityEngine;

namespace HS2Studio.SoftBody;

internal static class SbSoft
{
	private static readonly Dictionary<SkinnedMeshRenderer, SbOriginalMeshData> _originals = new Dictionary<SkinnedMeshRenderer, SbOriginalMeshData>();

	private static readonly Dictionary<SkinnedMeshRenderer, SbMeshOwnership> _ownership = new Dictionary<SkinnedMeshRenderer, SbMeshOwnership>();

	internal static string LastCaptureSource = "(not captured)";

	internal static string LastTopologyChangeReason = "?";
    private static int _refineRestoreSaid;

	private static int _applySaid;

	internal static bool Destroying;

    internal static bool BeginCapture(SkinnedMeshRenderer smr, out SbOriginalMeshData orig)
	{
		orig = null;
		if (smr == null || smr.sharedMesh == null)
		{
			return false;
		}
		Mesh sharedMesh = smr.sharedMesh;
		if (!sharedMesh.isReadable)
		{
			return false;
		}
		if (_originals.TryGetValue(smr, out var value) && value != null && IsForeignMeshInstance(smr, value))
		{
			ScrubOwnDeformation(smr, value);
		}
		Transform[] bones = smr.bones;
		BoneWeight[] boneWeights = sharedMesh.boneWeights;
		Vector3[] vertices = sharedMesh.vertices;
		if (bones == null || boneWeights == null || vertices == null || boneWeights.Length != vertices.Length)
		{
			SbMain.Log.LogInfo("[SoftBody] " + smr.name + " original mesh capture failed (data mismatch)");
			return false;
		}
		SbOriginalMeshData value2;
		bool flag = _originals.TryGetValue(smr, out value2) && value2 != null;
		bool flag2 = flag && value2.Vertices.Length == vertices.Length;
		bool flag3 = flag && IsForeignMeshInstance(smr, value2);
		if (flag && !flag3 && IsRefinedCurrent(smr, value2))
		{
			flag2 = true;
		}
		if (flag2 && !flag3)
		{
			orig = value2;
			LastCaptureSource = "cache (generation=" + value2.Generation + ")";
			return true;
		}
		int generation = (flag ? (value2.Generation + 1) : 0);
		string text = ((!flag) ? "first capture" : (flag3 ? "sharedMesh instance is a different one (a third party replaced it)" : "vertex count change/generation change"));
		Vector3[] normals = sharedMesh.normals;
		bool flag4 = normals != null && normals.Length == vertices.Length;
		Vector4[] tangents = sharedMesh.tangents;
		bool flag5 = tangents != null && tangents.Length == vertices.Length;
		Vector2[] uv = sharedMesh.uv;
		bool flag6 = uv != null && uv.Length == vertices.Length;
		List<int> list = new List<int>(Mathf.Max(64, 3 * sharedMesh.vertexCount));
		for (int i = 0; i < sharedMesh.subMeshCount; i++)
		{
			int[] triangles = sharedMesh.GetTriangles(i);
			if (triangles != null)
			{
				list.AddRange(triangles);
			}
		}
		int blendShapeCount = sharedMesh.blendShapeCount;
		int nonZeroBlendShapes;
		float[] weights;
		Vector3[] array = BlendedVertices(smr, sharedMesh, vertices, out nonZeroBlendShapes, out weights);
		if (nonZeroBlendShapes > 0)
		{
			SbMain.LogDetail("[SoftBody] " + smr.name + " detected non-zero BlendShapes=" + nonZeroBlendShapes + ". Applied to the calculation base (orig.Vertices). The mesh gets the pre-BlendShape vertices + displacement (Unity adds the BlendShapes)");
		}
		else if (blendShapeCount > 0)
		{
			SbMain.LogDetail("[SoftBody] " + smr.name + " BlendShapes=" + blendShapeCount + " (all at weight 0)");
		}
		orig = new SbOriginalMeshData
		{
			SharedOriginalRef = sharedMesh,
			Bones = (Transform[])bones.Clone(),
			Bindposes = (Matrix4x4[])sharedMesh.bindposes.Clone(),
			Weights = (BoneWeight[])boneWeights.Clone(),
			Vertices = array,
			BaseVertices = ((nonZeroBlendShapes > 0) ? vertices : array),
			BlendWeights = weights,
			Normals = (flag4 ? ((Vector3[])normals.Clone()) : new Vector3[vertices.Length]),
			HasNormals = flag4,
			Tangents = (flag5 ? ((Vector4[])tangents.Clone()) : null),
			HasTangents = flag5,
			Uv = (flag6 ? ((Vector2[])uv.Clone()) : null),
			HasUv = flag6,
			Triangles = list.ToArray(),
			Generation = generation
		};
		_originals[smr] = orig;
		SbMeshOwnership orCreateOwnership = GetOrCreateOwnership(smr);
		ReleaseOwnCopy(smr, orCreateOwnership, "re-capture");
		orCreateOwnership.AdoptedForeignMesh = null;
		ForgetRefined(orCreateOwnership);
		LastCaptureSource = "re-captured from mesh (generation=" + orig.Generation + " reason=" + text + ")";
		SbMain.LogDetail("[SoftBody] " + smr.name + " original mesh data captured (vertices=" + orig.Vertices.Length + " bones=" + orig.Bones.Length + " generation=" + orig.Generation + ") orig capture source=" + LastCaptureSource);
		SbMain.LogDetail("[SoftBody] " + smr.name + " transform.lossyScale=" + smr.transform.lossyScale.ToString("F4") + " transform.rotation.eulerAngles=" + smr.transform.rotation.eulerAngles.ToString("F2"));
		return true;
	}

	internal static Vector3[] BlendedVertices(SkinnedMeshRenderer smr, Mesh mesh, Vector3[] srcVerts, out int nonZeroBlendShapes, out float[] weights)
	{
		Vector3[] array = (Vector3[])srcVerts.Clone();
		int blendShapeCount = mesh.blendShapeCount;
		nonZeroBlendShapes = 0;
		weights = ((blendShapeCount > 0) ? new float[blendShapeCount] : null);
		if (blendShapeCount > 0)
		{
			Vector3[] array2 = new Vector3[srcVerts.Length];
			Vector3[] deltaNormals = new Vector3[srcVerts.Length];
			Vector3[] deltaTangents = new Vector3[srcVerts.Length];
			Vector3[] array3 = null;
			for (int i = 0; i < blendShapeCount; i++)
			{
				float blendShapeWeight = smr.GetBlendShapeWeight(i);
				weights[i] = blendShapeWeight;
				if (Mathf.Approximately(blendShapeWeight, 0f))
				{
					continue;
				}
				nonZeroBlendShapes++;
				int blendShapeFrameCount = mesh.GetBlendShapeFrameCount(i);
				if (blendShapeFrameCount <= 0)
				{
					continue;
				}
				int j;
				for (j = 0; j + 1 < blendShapeFrameCount && mesh.GetBlendShapeFrameWeight(i, j + 1) < blendShapeWeight; j++)
				{
				}
				float blendShapeFrameWeight = mesh.GetBlendShapeFrameWeight(i, j);
				mesh.GetBlendShapeFrameVertices(i, j, array2, deltaNormals, deltaTangents);
				if (j + 1 < blendShapeFrameCount && blendShapeWeight > blendShapeFrameWeight)
				{
					float blendShapeFrameWeight2 = mesh.GetBlendShapeFrameWeight(i, j + 1);
					if (array3 == null)
					{
						array3 = new Vector3[srcVerts.Length];
					}
					mesh.GetBlendShapeFrameVertices(i, j + 1, array3, deltaNormals, deltaTangents);
					float num = ((blendShapeFrameWeight2 > blendShapeFrameWeight) ? ((blendShapeWeight - blendShapeFrameWeight) / (blendShapeFrameWeight2 - blendShapeFrameWeight)) : 1f);
					for (int k = 0; k < array.Length; k++)
					{
						array[k] += array2[k] + (array3[k] - array2[k]) * num;
					}
					continue;
				}
				float num2 = ((!Mathf.Approximately(blendShapeFrameWeight, 0f)) ? (blendShapeWeight / blendShapeFrameWeight) : 0f);
				if (num2 != 0f)
				{
					for (int l = 0; l < array.Length; l++)
					{
						array[l] += array2[l] * num2;
					}
				}
			}
		}
		return array;
	}

	internal static bool IsForeignMeshInstance(SkinnedMeshRenderer smr, SbOriginalMeshData orig)
	{
		if (smr == null || orig == null)
		{
			return false;
		}
		Mesh sharedMesh = smr.sharedMesh;
		if (sharedMesh == null)
		{
			return false;
		}
		if (sharedMesh == orig.SharedOriginalRef)
		{
			return false;
		}
		if (_ownership.TryGetValue(smr, out var value) && value != null)
		{
			if (value.OwnCopy != null && sharedMesh == value.OwnCopy)
			{
				return false;
			}
			if (value.AdoptedForeignMesh != null && sharedMesh == value.AdoptedForeignMesh)
			{
				return false;
			}
		}
		return true;
	}

	internal static void NoteAffected(SkinnedMeshRenderer smr, int[] affected)
	{
		if (!(smr == null) && affected != null)
		{
			GetOrCreateOwnership(smr).AffectedVerts = affected;
		}
	}

	private static SbMeshOwnership GetOrCreateOwnership(SkinnedMeshRenderer smr)
	{
		if (!_ownership.TryGetValue(smr, out var value) || value == null)
		{
			value = new SbMeshOwnership();
			_ownership[smr] = value;
		}
		return value;
	}

	internal static SbOriginalMeshData GetOriginal(SkinnedMeshRenderer smr)
	{
		if (smr == null)
		{
			return null;
		}
		_originals.TryGetValue(smr, out var value);
		return value;
	}

	internal static bool CheckTopologyChanged(SkinnedMeshRenderer smr)
	{
		if (smr == null || smr.sharedMesh == null)
		{
			return false;
		}
		if (!_originals.TryGetValue(smr, out var value))
		{
			return false;
		}
		int vertexCount = smr.sharedMesh.vertexCount;
		bool flag = value.Vertices.Length != vertexCount;
		bool flag2 = IsForeignMeshInstance(smr, value);
		if (flag && !flag2 && IsRefinedCurrent(smr, value))
		{
			return false;
		}
		if (flag && flag2 && AdoptRefinedClone(smr, value))
		{
			return false;
		}
		if (!flag && !flag2)
		{
			return false;
		}
		int num = value.Vertices.Length;
		if (!flag && flag2)
		{
			SbMeshOwnership orCreateOwnership = GetOrCreateOwnership(smr);
			float unscaledTime = Time.unscaledTime;
			if (orCreateOwnership.ForeignWindowStartUnscaled < 0f || unscaledTime - orCreateOwnership.ForeignWindowStartUnscaled > 10f)
			{
				orCreateOwnership.ForeignWindowStartUnscaled = unscaledTime;
				orCreateOwnership.ForeignCountInWindow = 0;
			}
			orCreateOwnership.ForeignCountInWindow++;
			if (orCreateOwnership.ForeignCountInWindow > 3)
			{
				// Written in place only if no other renderer draws it.
				if (DrawnByOthers(smr, orCreateOwnership, smr.sharedMesh, unscaledTime))
				{
					Yield(smr, orCreateOwnership, unscaledTime, "a third party keeps swapping in a mesh another renderer draws too (" + smr.sharedMesh.name + ")");
					LastTopologyChangeReason = "(left alone: the mesh is drawn by others)";
					return false;
				}
				orCreateOwnership.ForceInPlace = true;
				orCreateOwnership.AdoptedForeignMesh = smr.sharedMesh;
				if (unscaledTime - orCreateOwnership.LastForeignSuppressLogTime > 10f)
				{
					orCreateOwnership.LastForeignSuppressLogTime = unscaledTime;
					SbMain.Log.LogInfo("[SoftBody] " + smr.name + " sharedMesh instance swap detections, window=" + 10f.ToString("F0") + "s, count>" + 3 + "x exceeded (count=" + orCreateOwnership.ForeignCountInWindow + "). Stopped rebuilding, switching to ForceInPlace (keep the current build + write directly to the current mesh)(known limitation: when MeshDeformer etc. fully writes the same mesh every frame,the conflict is not solved in 1a = each overwrites the other's deformation)");
				}
				LastTopologyChangeReason = "(no generation change due to the rate limit)";
				return false;
			}
		}
		string text = (LastTopologyChangeReason = (flag ? ("vertex count change (old " + num + " -> new " + vertexCount + ")") : ("sharedMesh instance swapped (a third party assigned another mesh. Vertex count unchanged at " + vertexCount + ")|known limitation: per-frame full-write conflicts with MeshDeformer etc. on the same mesh are not handled")));
		if (!flag)
		{
			ScrubOwnDeformation(smr, value);
		}
		ResetCachesForNewGeneration(smr);
		SbMain.Log.LogInfo("[SoftBody] " + smr.name + " generation change detected (" + text + "). Reset immediately (old-generation data is not applied to the new mesh)");
		return true;
	}

	private static void ResetCachesForNewGeneration(SkinnedMeshRenderer smr)
	{
		SbMeshOwnership orCreateOwnership = GetOrCreateOwnership(smr);
		ReleaseOwnCopy(smr, orCreateOwnership, "generation change");
		orCreateOwnership.AdoptedForeignMesh = null;
		ForgetRefined(orCreateOwnership);
		_originals.Remove(smr);
	}

	private static Mesh ResolveWritableMesh(SkinnedMeshRenderer smr, SbOriginalMeshData orig)
	{
		Mesh sharedMesh = smr.sharedMesh;
		SbMeshOwnership value = GetOrCreateOwnership(smr);
		float now = Time.unscaledTime;
		if (value.YieldUntil > now)
		{
			return null;
		}
		// The shared asset itself is never written: every character with
		// the same body may draw it. Only our own copy, or a mesh no other
		// renderer draws, is written.
		if (sharedMesh == orig.SharedOriginalRef)
		{
			if (value.OwnCopy == null)
			{
				Stopwatch stopwatch = Stopwatch.StartNew();
				value.OwnCopy = UnityEngine.Object.Instantiate(orig.SharedOriginalRef);
				value.OwnCopy.name = orig.SharedOriginalRef.name + "_SbOwn";
				value.OwnCopy.MarkDynamic();
				SbMain.LogDetail("[SoftBody] " + smr.name + " was assigned to the shared asset itself, so a new working copy of our own was created (the shared asset is not mutated) " + stopwatch.Elapsed.TotalMilliseconds.ToString("F0") + "ms (blend shapes=" + value.OwnCopy.blendShapeCount + ")");
				smr.sharedMesh = value.OwnCopy;
				return value.OwnCopy;
			}
			if (value.RevertWindowStart < 0f || now - value.RevertWindowStart > 10f)
			{
				value.RevertWindowStart = now;
				value.RevertCount = 0;
			}
			value.RevertCount++;
			if (value.RevertCount > 3)
			{
				Yield(smr, value, now, "a third party keeps putting the shared mesh back");
				return null;
			}
			smr.sharedMesh = value.OwnCopy;
			MfNodesFollow.MeshSwapped(smr);
			SbRenderSync.SyncForBody(smr);
			SbMain.LogDetail("[SoftBody] " + smr.name + " a third party put the shared mesh back: our working copy is on again (the shared mesh is not written)");
			// A refined copy has more vertices than this write: it is
			// written from the next update on.
			if (value.OwnCopy.vertexCount != orig.Vertices.Length)
			{
				return null;
			}
			return value.OwnCopy;
		}
		if (value.OwnCopy != null && sharedMesh == value.OwnCopy)
		{
			return sharedMesh;
		}
		if (value.ForceInPlace || (value.AdoptedForeignMesh != null && sharedMesh == value.AdoptedForeignMesh))
		{
			if (DrawnByOthers(smr, value, sharedMesh, now))
			{
				Yield(smr, value, now, "its mesh (" + sharedMesh.name + ") is drawn by another renderer too");
				return null;
			}
			return sharedMesh;
		}
		return null;
	}

	/// <summary>Whether a renderer other than this one draws the mesh
	/// (cached a few seconds - it walks every renderer).</summary>
	private static bool DrawnByOthers(SkinnedMeshRenderer smr, SbMeshOwnership own, Mesh mesh, float now)
	{
		if (mesh == null)
		{
			return false;
		}
		if (own.OthersCheckedMesh == mesh && now - own.OthersCheckedTime < 5f)
		{
			return own.OthersDrawIt;
		}
		bool drawn = false;
		SkinnedMeshRenderer[] all = Resources.FindObjectsOfTypeAll<SkinnedMeshRenderer>();
		for (int i = 0; i < all.Length; i++)
		{
			SkinnedMeshRenderer r = all[i];
			if (r != null && r != smr && r.sharedMesh == mesh)
			{
				drawn = true;
				break;
			}
		}
		own.OthersCheckedMesh = mesh;
		own.OthersCheckedTime = now;
		own.OthersDrawIt = drawn;
		return drawn;
	}

	/// <summary>Leave the renderer alone for a while: nothing is written
	/// into it meanwhile, then it is tried again.</summary>
	private static void Yield(SkinnedMeshRenderer smr, SbMeshOwnership own, float now, string why)
	{
		own.YieldUntil = now + 30f;
		own.RevertWindowStart = -1f;
		own.RevertCount = 0;
		own.OthersCheckedTime = -999f;
		if (now - own.LastYieldLogTime > 30f)
		{
			own.LastYieldLogTime = now;
			SbMain.Log.LogInfo("[SoftBody] " + smr.name + " left alone for 30 s: " + why + " (a mesh other characters may draw is never written)");
		}
	}

	private static void ScrubOwnDeformation(SkinnedMeshRenderer smr, SbOriginalMeshData orig)
	{
		if (smr == null || orig == null || !_ownership.TryGetValue(smr, out var value) || value == null || value.OwnCopy == null)
		{
			return;
		}
		Mesh sharedMesh = smr.sharedMesh;
		if (sharedMesh == null || sharedMesh == value.OwnCopy || sharedMesh == orig.SharedOriginalRef || !sharedMesh.isReadable)
		{
			return;
		}
		int num = orig.BaseVertices.Length;
		if (sharedMesh.vertexCount != num || value.OwnCopy.vertexCount != num)
		{
			return;
		}
		Vector3[] vertices = sharedMesh.vertices;
		Vector3[] vertices2 = value.OwnCopy.vertices;
		Vector3[] baseVertices = orig.BaseVertices;
		int num2 = 0;
		int num3 = 0;
		for (int i = 0; i < num; i++)
		{
			if (!Same(vertices2[i], baseVertices[i]))
			{
				num2++;
				if (Same(vertices[i], vertices2[i]))
				{
					num3++;
				}
			}
		}
		int[] array = null;
		SbSkinApplier applier = SbSkin.GetApplier(smr);
		if (applier != null && applier.AffectedVertList != null && applier.AffectedVertList.Length != 0)
		{
			array = applier.AffectedVertList;
		}
		else if (value.AffectedVerts != null && value.AffectedVerts.Length != 0)
		{
			array = value.AffectedVerts;
		}
		bool[] array2 = null;
		if (array != null)
		{
			array2 = new bool[num];
			int[] array3 = array;
			foreach (int num4 in array3)
			{
				if (num4 >= 0 && num4 < num)
				{
					array2[num4] = true;
				}
			}
		}
		int num5 = 0;
		if (array2 != null)
		{
			for (int k = 0; k < num; k++)
			{
				if (array2[k] && !Same(vertices[k], baseVertices[k]))
				{
					num5++;
				}
			}
			string name = value.OwnCopy.name;
			bool flag = (!string.IsNullOrEmpty(name) && sharedMesh.name != null && sharedMesh.name.StartsWith(name, StringComparison.Ordinal)) || (num2 > 0 && num3 * 2 >= num2);
			if (num5 == 0 || !flag)
			{
				return;
			}
		}
		else if (num2 == 0 || num3 * 2 < num2)
		{
			return;
		}
		int num6 = 0;
		int num7 = 0;
		int num8 = 0;
		for (int l = 0; l < num; l++)
		{
			bool num9;
			if (array2 == null)
			{
				if (Same(vertices2[l], baseVertices[l]))
				{
					continue;
				}
				num9 = Same(vertices[l], vertices2[l]);
			}
			else
			{
				if (!array2[l])
				{
					continue;
				}
				num9 = !Same(vertices[l], baseVertices[l]);
			}
			if (num9)
			{
				vertices[l] = baseVertices[l];
				num6++;
			}
		}
		try
		{
			MfUnity.SetVertices(sharedMesh, vertices, fast: false);
			if (orig.HasNormals)
			{
				Vector3[] normals = sharedMesh.normals;
				Vector3[] normals2 = value.OwnCopy.normals;
				Vector3[] normals3 = orig.Normals;
				if (normals != null && normals2 != null && normals.Length == num && normals2.Length == num)
				{
					for (int m = 0; m < num; m++)
					{
						bool num10;
						if (array2 == null)
						{
							if (Same(normals2[m], normals3[m]))
							{
								continue;
							}
							num10 = Same(normals[m], normals2[m]);
						}
						else
						{
							if (!array2[m])
							{
								continue;
							}
							num10 = !Same(normals[m], normals3[m]);
						}
						if (num10)
						{
							normals[m] = normals3[m];
							num7++;
						}
					}
					if (num7 > 0)
					{
						MfUnity.SetNormals(sharedMesh, normals, fast: false);
					}
				}
			}
			if (orig.HasTangents && orig.Tangents != null)
			{
				Vector4[] tangents = sharedMesh.tangents;
				Vector4[] tangents2 = value.OwnCopy.tangents;
				Vector4[] tangents3 = orig.Tangents;
				if (tangents != null && tangents2 != null && tangents.Length == num && tangents2.Length == num)
				{
					for (int n = 0; n < num; n++)
					{
						bool num11;
						if (array2 == null)
						{
							if (Same(tangents2[n], tangents3[n]))
							{
								continue;
							}
							num11 = Same(tangents[n], tangents2[n]);
						}
						else
						{
							if (!array2[n])
							{
								continue;
							}
							num11 = !Same(tangents[n], tangents3[n]);
						}
						if (num11)
						{
							tangents[n] = tangents3[n];
							num8++;
						}
					}
					if (num8 > 0)
					{
						MfUnity.SetTangents(sharedMesh, tangents, fast: false);
					}
				}
			}
			MfUnity.SetBounds(sharedMesh, vertices);
		}
		catch (Exception ex)
		{
			SbMain.Log.LogInfo("[SoftBody] " + smr.name + " exception during ScrubOwnDeformation: " + ex.Message);
			return;
		}
		SbMain.Log.LogInfo("[SoftBody] " + smr.name + " assigned mesh " + sharedMesh.name + " was a duplicate of a SoftBody working copy. Reverted the leftover deformation (vertices " + num6 + "/" + num2 + ", normals " + num7 + ", tangents " + num8 + ((array2 != null) ? (", movable vertices differing from the original " + num5 + ", identical to the working copy " + num3) : "") + ")");
	}

	private static bool Same(Vector3 a, Vector3 b)
	{
		if (a.x == b.x && a.y == b.y)
		{
			return a.z == b.z;
		}
		return false;
	}

	internal static bool IsRefinedCurrent(SkinnedMeshRenderer smr, SbOriginalMeshData orig)
	{
		if (smr == null || orig == null || orig.Vertices == null || smr.sharedMesh == null)
		{
			return false;
		}
		if (_ownership.TryGetValue(smr, out var value) && value != null && value.RefinedN0 == orig.Vertices.Length && value.RefinedN0 > 0)
		{
			if (!(value.OwnCopy != null) || !(smr.sharedMesh == value.OwnCopy))
			{
				if (value.AdoptedForeignMesh != null)
				{
					return smr.sharedMesh == value.AdoptedForeignMesh;
				}
				return false;
			}
			return true;
		}
		return false;
	}

	internal static bool InstallRefinedCopy(SkinnedMeshRenderer smr, SbOriginalMeshData orig, Mesh refined, Vector3[] restV, Vector3[] restN, Vector4[] restT)
	{
		if (smr == null || orig == null || refined == null || orig.SharedOriginalRef == null)
		{
			return false;
		}
		if (restV == null || refined.vertexCount != orig.Vertices.Length + restV.Length)
		{
			return false;
		}
		SbMeshOwnership orCreateOwnership = GetOrCreateOwnership(smr);
		if (orCreateOwnership.ForceInPlace)
		{
			return false;
		}
		Mesh sharedMesh = smr.sharedMesh;
		if (sharedMesh != orig.SharedOriginalRef && (orCreateOwnership.OwnCopy == null || sharedMesh != orCreateOwnership.OwnCopy))
		{
			return false;
		}
		Mesh ownCopy = orCreateOwnership.OwnCopy;
		refined.name = orig.SharedOriginalRef.name + "_SbOwn";
		orCreateOwnership.OwnCopy = refined;
		orCreateOwnership.RefinedN0 = orig.Vertices.Length;
		smr.sharedMesh = refined;
		orCreateOwnership.RefinedRestV = restV;
		orCreateOwnership.RefinedRestN = restN;
		orCreateOwnership.RefinedRestT = restT;
		orCreateOwnership.RefinedTriHash = TriHash(refined);
		orCreateOwnership.RefinedSubs = refined.subMeshCount;
		if (ownCopy != null && ownCopy != refined)
		{
			UnityEngine.Object.Destroy(ownCopy);
		}
		SbRenderSync.SyncForBody(smr);
		MfNodesFollow.MeshSwapped(smr);
		return true;
	}

	private static bool AdoptRefinedClone(SkinnedMeshRenderer smr, SbOriginalMeshData orig)
	{
		Mesh sharedMesh = smr.sharedMesh;
		if (!_ownership.TryGetValue(smr, out var value) || value == null || value.RefinedN0 <= 0 || value.RefinedN0 != orig.Vertices.Length)
		{
			return false;
		}
		if (sharedMesh == null || sharedMesh == value.AdoptedForeignMesh || sharedMesh == value.OwnCopy || !sharedMesh.isReadable || value.RefinedRestV == null || sharedMesh.vertexCount != value.RefinedN0 + value.RefinedRestV.Length || sharedMesh.subMeshCount != value.RefinedSubs)
		{
			return false;
		}
		bool flag;
		try
		{
			ulong num = TriHash(sharedMesh);
			flag = value.RefinedParkHash != 0L && num == value.RefinedParkHash && num != value.RefinedTriHash;
			if (num != value.RefinedTriHash && !flag)
			{
				return false;
			}
			if (!PutRefinedRest(orig, value, sharedMesh))
			{
				return false;
			}
		}
		catch (Exception ex)
		{
			SbMain.Log.LogInfo("[SoftBody] " + smr.name + " contact refine: adopting the clone failed: " + ex.Message);
			return false;
		}
		Mesh ownCopy = value.OwnCopy;
		value.OwnCopy = null;
		value.AdoptedForeignMesh = sharedMesh;
		if (ownCopy != null && ownCopy != sharedMesh)
		{
			UnityEngine.Object.Destroy(ownCopy);
		}
		SbContactRefineMesh.Adopted(smr, sharedMesh, flag);
		MfNodesFollow.MeshSwapped(smr);
		SbSkinApplier applier = SbSkin.GetApplier(smr);
		if (applier != null)
		{
			applier.ForceFullWrite = true;
		}
		SbMain.Log.LogInfo("[SoftBody] " + smr.name + " contact refine: a third party cloned the refined body (" + sharedMesh.name + ", blend shapes " + sharedMesh.blendShapeCount + "): adopted, written in place");
		return true;
	}

	private static bool PutRefinedRest(SbOriginalMeshData orig, SbMeshOwnership own, Mesh m)
	{
		int refinedN = own.RefinedN0;
		Vector3[] refinedRestV = own.RefinedRestV;
		int num = ((refinedRestV != null) ? refinedRestV.Length : (-1));
		if (refinedN <= 0 || num < 0 || m == null || m.vertexCount != refinedN + num || orig.BaseVertices == null || orig.BaseVertices.Length != refinedN)
		{
			return false;
		}
		int num2 = refinedN + num;
		Vector3[] array = new Vector3[num2];
		Array.Copy(orig.BaseVertices, array, refinedN);
		Array.Copy(refinedRestV, 0, array, refinedN, num);
		MfUnity.SetVertices(m, array, fast: false);
		Vector3[] refinedRestN = own.RefinedRestN;
		if (orig.HasNormals && orig.Normals != null && orig.Normals.Length == refinedN && refinedRestN != null && refinedRestN.Length == num)
		{
			Vector3[] array2 = new Vector3[num2];
			Array.Copy(orig.Normals, array2, refinedN);
			Array.Copy(refinedRestN, 0, array2, refinedN, num);
			MfUnity.SetNormals(m, array2, fast: false);
		}
		Vector4[] refinedRestT = own.RefinedRestT;
		if (orig.HasTangents && orig.Tangents != null && orig.Tangents.Length == refinedN && refinedRestT != null && refinedRestT.Length == num)
		{
			Vector4[] array3 = new Vector4[num2];
			Array.Copy(orig.Tangents, array3, refinedN);
			Array.Copy(refinedRestT, 0, array3, refinedN, num);
			MfUnity.SetTangents(m, array3, fast: false);
		}
		MfUnity.SetBounds(m, array);
		return true;
	}

	private static bool PutRefinedRestSafe(SkinnedMeshRenderer smr, SbOriginalMeshData orig, SbMeshOwnership own, Mesh m)
	{
		try
		{
			if (PutRefinedRest(orig, own, m))
			{
				return true;
			}
			SbMain.Log.LogInfo("[SoftBody] " + smr.name + " contact refine restore: " + m.name + " (" + m.vertexCount + " vertices) does not match the refinement - left as it is");
		}
		catch (Exception ex)
		{
			SbMain.Log.LogInfo("[SoftBody] " + ((smr != null) ? smr.name : "?") + " contact refine restore: " + ((_refineRestoreSaid++ < 4) ? ex.ToString() : ex.Message));
		}
		return false;
	}

	private static string ApplyState(SkinnedMeshRenderer smr, Mesh written)
	{
		try
		{
			Mesh sharedMesh = smr.sharedMesh;
			_ownership.TryGetValue(smr, out var value);
			Func<Mesh, string> func = (Mesh m) => ((object)m != null) ? (m.GetInstanceID() + (((object)m == written) ? " (the written object)" : "") + ((m == null) ? " dead" : "")) : "none";
			string text;
			try
			{
				text = "vertexCount " + sharedMesh.vertexCount;
			}
			catch (Exception ex)
			{
				text = "its vertexCount throws " + ex.GetType().Name;
			}
			return "\n  state: written " + func(written) + " | the renderer's now " + func(sharedMesh) + ", " + text + " | own copy " + ((value != null) ? func(value.OwnCopy) : "no ownership") + " | adopted " + ((value != null) ? func(value.AdoptedForeignMesh) : "-") + " | refined n0 " + (value?.RefinedN0 ?? (-1));
		}
		catch (Exception ex2)
		{
			return "\n  state: not read (" + ex2.Message + ")";
		}
	}

	internal static void NoteRefinedTriangles(SkinnedMeshRenderer smr, Mesh m, bool parked)
	{
		if (!parked || m == null || !_ownership.TryGetValue(smr, out var value) || value == null || value.RefinedParkHash != 0L)
		{
			return;
		}
		try
		{
			value.RefinedParkHash = TriHash(m);
		}
		catch (Exception ex)
		{
			SbMain.Log.LogInfo("[SoftBody] " + smr.name + " contact refine: the parked triangles not hashed: " + ex.Message);
		}
	}

	private static void ForgetRefined(SbMeshOwnership own)
	{
		own.RefinedN0 = 0;
		own.RefinedRestV = null;
		own.RefinedRestN = null;
		own.RefinedRestT = null;
		own.RefinedTriHash = 0uL;
		own.RefinedSubs = 0;
		own.RefinedParkHash = 0uL;
	}

	private static ulong TriHash(Mesh m)
	{
		ulong num = 0uL;
		ulong num2 = 0uL;
		for (int i = 0; i < m.subMeshCount; i++)
		{
			int[] triangles = m.GetTriangles(i);
			num2 += (ulong)triangles.Length;
			for (int j = 0; j + 2 < triangles.Length; j += 3)
			{
				uint num3 = (uint)triangles[j];
				uint num4 = (uint)triangles[j + 1];
				uint num5 = (uint)triangles[j + 2];
				num += Tri(num3, num4, num5) + Tri(num4, num5, num3) + Tri(num5, num3, num4);
			}
		}
		return num ^ Mix(num2);
	}

	private static ulong Tri(uint a, uint b, uint c)
	{
		return Mix(Mix(a) ^ (((ulong)b << 32) | c));
	}

	internal static ulong TriSetHash(int[] t)
	{
		ulong num = 0uL;
		for (int i = 0; i + 2 < t.Length; i += 3)
		{
			uint num2 = (uint)t[i];
			uint num3 = (uint)t[i + 1];
			uint num4 = (uint)t[i + 2];
			num += Tri(num2, num3, num4) + Tri(num3, num4, num2) + Tri(num4, num2, num3);
		}
		return num ^ Mix((ulong)t.Length);
	}

	private static ulong Mix(ulong x)
	{
		x ^= x >> 30;
		x *= 13787848793156543929uL;
		x ^= x >> 27;
		x *= 10723151780598845931uL;
		x ^= x >> 31;
		return x;
	}

	internal static void UninstallRefinedCopy(SkinnedMeshRenderer smr, Mesh refined)
	{
		if (smr == null)
		{
			return;
		}
		SbOriginalMeshData original = GetOriginal(smr);
		if (!_ownership.TryGetValue(smr, out var value) || value == null || value.OwnCopy == null || value.OwnCopy != refined)
		{
			return;
		}
		Vector3[] v = null;
		Vector3[] n = null;
		Vector4[] t = null;
		if (smr.sharedMesh == refined && original != null && original.SharedOriginalRef != null)
		{
			if (!value.ForceInPlace)
			{
				ShownOriginalPart(refined, original, out v, out n, out t);
			}
			smr.sharedMesh = original.SharedOriginalRef;
		}
		else if (smr.sharedMesh == refined && original != null)
		{
			PutRefinedRestSafe(smr, original, value, refined);
		}
		ReleaseOwnCopy(smr, value, "contact refine off");
		MfNodesFollow.MeshSwapped(smr);
		SbRenderSync.SyncForBody(smr);
		if (v != null && !ApplyVerticesNormalsTangents(smr, original, v, n, t, recalcBounds: true))
		{
			SbMain.Log.LogInfo("[SoftBody] " + smr.name + " contact refine off: the shape shown was not kept (written again at the next update)");
		}
	}

	private static void ShownOriginalPart(Mesh m, SbOriginalMeshData orig, out Vector3[] v, out Vector3[] n, out Vector4[] t)
	{
		v = null;
		n = null;
		t = null;
		int num = ((orig.Vertices != null) ? orig.Vertices.Length : 0);
		try
		{
			if (num <= 0 || m == null || !m.isReadable || m.vertexCount < num)
			{
				return;
			}
			Vector3[] vertices = m.vertices;
			if (vertices == null || vertices.Length < num)
			{
				return;
			}
			Vector3[] array = new Vector3[num];
			Array.Copy(vertices, array, num);
			if (orig.HasNormals)
			{
				Vector3[] normals = m.normals;
				if (normals == null || normals.Length < num)
				{
					return;
				}
				n = new Vector3[num];
				Array.Copy(normals, n, num);
			}
			if (orig.HasTangents)
			{
				Vector4[] tangents = m.tangents;
				if (tangents == null || tangents.Length < num)
				{
					n = null;
					return;
				}
				t = new Vector4[num];
				Array.Copy(tangents, t, num);
			}
			v = array;
		}
		catch (Exception ex)
		{
			v = null;
			n = null;
			t = null;
			SbMain.Log.LogInfo("[SoftBody] contact refine off: the shape shown not read: " + ex.Message);
		}
	}

	private static bool Same(Vector4 a, Vector4 b)
	{
		if (a.x == b.x && a.y == b.y && a.z == b.z)
		{
			return a.w == b.w;
		}
		return false;
	}

	internal static bool ApplyVerticesNormalsTangents(SkinnedMeshRenderer smr, SbOriginalMeshData orig, Vector3[] vertices, Vector3[] normals, Vector4[] tangents, bool recalcBounds)
	{
		if (smr == null || smr.sharedMesh == null || orig == null || vertices == null)
		{
			return false;
		}
		bool flag = IsRefinedCurrent(smr, orig);
		if (!flag && orig.Vertices.Length != smr.sharedMesh.vertexCount)
		{
			SbMain.Log.LogInfo("[SoftBody] " + smr.name + " ApplyVerticesNormalsTangents: original vertex count (" + orig.Vertices.Length + ") and current mesh vertex count (" + smr.sharedMesh.vertexCount + ") do not match. Aborting the apply and requesting a generation reset");
			return false;
		}
		Mesh mesh = ResolveWritableMesh(smr, orig);
		if (mesh == null)
		{
			return false;
		}
		Vector3[] pre = vertices;
		if (flag && !SbContactRefineMesh.Extend(smr, orig, ref vertices, ref normals, ref tangents))
		{
			return false;
		}
		try
		{
			MfUnity.SetVertices(mesh, vertices);
			if (normals != null && orig.HasNormals)
			{
				MfUnity.SetNormals(mesh, normals);
			}
			if (tangents != null && orig.HasTangents)
			{
				MfUnity.SetTangents(mesh, tangents);
			}
			if (recalcBounds)
			{
				MfUnity.SetBounds(mesh, vertices);
			}
			SbRenderSync.SyncForBody(smr);
		}
		catch (Exception ex)
		{
			SbMain.Log.LogInfo("[SoftBody] " + smr.name + " ApplyVerticesNormalsTangents: exception while applying (requesting a generation reset): " + ((_applySaid++ < 3) ? (ex?.ToString() + ApplyState(smr, mesh)) : ex.Message));
			return false;
		}
		SbAccessoryFollow.BodyWritten(smr, orig, vertices, normals);
		MfNodesFollow.BodyWritten(smr, orig, pre, vertices);
		return true;
	}

	internal static void RestoreOriginal(SkinnedMeshRenderer smr)
	{
		try
		{
			RestoreOriginalInner(smr);
			SbAccessoryFollow.Release(smr);
			MfNodesFollow.Released(smr);
			SbRenderSync.SyncForBody(smr);
		}
		catch (Exception ex)
		{
			SbMain.Log.LogInfo("[SoftBody] " + ((smr != null) ? smr.name : "?") + " exception in RestoreOriginal as a whole (ignored, continuing): " + ex.Message);
		}
	}

	private static void RestoreOriginalInner(SkinnedMeshRenderer smr)
	{
		if (smr == null || !_originals.TryGetValue(smr, out var value))
		{
			return;
		}
		Mesh sharedMesh = smr.sharedMesh;
		_ownership.TryGetValue(smr, out var value2);
		if (!Destroying && sharedMesh != null && value2 != null && value2.RefinedN0 > 0 && sharedMesh != value2.AdoptedForeignMesh && sharedMesh != value2.OwnCopy && sharedMesh.vertexCount != value.Vertices.Length)
		{
			AdoptRefinedClone(smr, value);
		}
		bool flag = value2?.ForceInPlace ?? false;
		bool flag2 = value2 != null && value2.OwnCopy != null && sharedMesh == value2.OwnCopy;
		// Written back in place only into a mesh we may write: never the
		// shared asset, never a mesh another renderer draws.
		bool inPlaceOk = flag && sharedMesh != null && sharedMesh != value.SharedOriginalRef && !DrawnByOthers(smr, value2, sharedMesh, Time.unscaledTime);
		if (sharedMesh != null && value2 != null && value2.RefinedN0 > 0 && sharedMesh == value2.AdoptedForeignMesh)
		{
			if (!Destroying)
			{
				PutRefinedRestSafe(smr, value, value2, sharedMesh);
				SbContactRefineMesh.ParkAdopted(smr);
			}
		}
		else if (sharedMesh != null && !flag2 && !flag && sharedMesh != value.SharedOriginalRef)
		{
			if (!Destroying)
			{
				ScrubOwnDeformation(smr, value);
			}
		}
		else if (sharedMesh != null && (inPlaceOk || (flag2 && !Destroying)))
		{
			if (value.Vertices.Length == sharedMesh.vertexCount)
			{
				try
				{
					MfUnity.SetVertices(sharedMesh, value.BaseVertices, fast: false);
					if (value.HasNormals)
					{
						MfUnity.SetNormals(sharedMesh, value.Normals, fast: false);
					}
					if (value.HasTangents && value.Tangents != null)
					{
						MfUnity.SetTangents(sharedMesh, value.Tangents, fast: false);
					}
					MfUnity.SetBounds(sharedMesh, value.BaseVertices);
				}
				catch (Exception ex)
				{
					SbMain.Log.LogInfo("[SoftBody] " + smr.name + " exception during RestoreOriginal: " + ex.Message);
				}
			}
			else if (flag2 && value2.RefinedN0 > 0)
			{
				PutRefinedRestSafe(smr, value, value2, sharedMesh);
			}
			else
			{
				SbMain.Log.LogInfo("[SoftBody] " + smr.name + " RestoreOriginal: original vertex count (" + value.Vertices.Length + ") and current mesh vertex count (" + sharedMesh.vertexCount + ") do not match. Skipped writing back (current mesh left at its defaults)");
			}
		}
		if (value2 != null && value2.OwnCopy != null)
		{
			string text = ((!flag2) ? null : ((value.SharedOriginalRef == null) ? "the original mesh from capture time had been destroyed by a third party" : ((!Destroying && ThirdPartyEdited(value2.OwnCopy, value)) ? "a third party had rewritten the working copy's bone weights/bind poses" : null)));
			if (text != null && flag2 && value2.RefinedN0 > 0 && value.SharedOriginalRef != null)
			{
				text = null;
			}
			if (flag2 && text == null)
			{
				smr.sharedMesh = value.SharedOriginalRef;
			}
			ReleaseOwnCopy(smr, value2, text ?? "restore original");
		}
		SbMain.LogDetail("[SoftBody] " + smr.name + " restore to original (RestoreOriginal) done");
	}

	private static void ReleaseOwnCopy(SkinnedMeshRenderer smr, SbMeshOwnership own, string reason)
	{
		if (own == null || own.OwnCopy == null)
		{
			return;
		}
		Mesh ownCopy = own.OwnCopy;
		own.OwnCopy = null;
		ForgetRefined(own);
		if (smr != null && smr.sharedMesh == ownCopy)
		{
			if (ownCopy.name.EndsWith("_SbOwn", StringComparison.Ordinal))
			{
				ownCopy.name = ownCopy.name.Substring(0, ownCopy.name.Length - "_SbOwn".Length);
			}
			SbMain.Log.LogInfo("[SoftBody] " + smr.name + " working copy is in use by the renderer, so it was not destroyed and was left as the renderer's mesh (" + reason + ")");
		}
		else
		{
			UnityEngine.Object.Destroy(ownCopy);
		}
	}

	private static bool ThirdPartyEdited(Mesh copy, SbOriginalMeshData orig)
	{
		BoneWeight[] boneWeights = copy.boneWeights;
		BoneWeight[] weights = orig.Weights;
		if (boneWeights == null || weights == null || boneWeights.Length != weights.Length)
		{
			return true;
		}
		for (int i = 0; i < boneWeights.Length; i++)
		{
			BoneWeight boneWeight = boneWeights[i];
			BoneWeight boneWeight2 = weights[i];
			if (boneWeight.boneIndex0 != boneWeight2.boneIndex0 || boneWeight.boneIndex1 != boneWeight2.boneIndex1 || boneWeight.boneIndex2 != boneWeight2.boneIndex2 || boneWeight.boneIndex3 != boneWeight2.boneIndex3 || boneWeight.weight0 != boneWeight2.weight0 || boneWeight.weight1 != boneWeight2.weight1 || boneWeight.weight2 != boneWeight2.weight2 || boneWeight.weight3 != boneWeight2.weight3)
			{
				return true;
			}
		}
		Matrix4x4[] bindposes = copy.bindposes;
		Matrix4x4[] bindposes2 = orig.Bindposes;
		if (bindposes == null || bindposes2 == null || bindposes.Length != bindposes2.Length)
		{
			return true;
		}
		for (int j = 0; j < bindposes.Length; j++)
		{
			if (bindposes[j] != bindposes2[j])
			{
				return true;
			}
		}
		return false;
	}

	internal static void ReleaseAllForSmr(SkinnedMeshRenderer smr)
	{
		if ((object)smr != null)
		{
			SbMeshOwnership value;
			if (smr != null)
			{
				RestoreOriginal(smr);
			}
			else if (_ownership.TryGetValue(smr, out value) && value != null && value.OwnCopy != null)
			{
				UnityEngine.Object.Destroy(value.OwnCopy);
			}
			_originals.Remove(smr);
			_ownership.Remove(smr);
		}
	}
}
