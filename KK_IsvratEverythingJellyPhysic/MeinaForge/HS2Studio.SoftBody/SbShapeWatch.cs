using System.Collections.Generic;
using UnityEngine;

namespace HS2Studio.SoftBody;

internal sealed class SbShapeWatch
{
	private Transform[] bones = new Transform[0];

	private bool[] scaleOnly = new bool[0];

	private Vector3[] seenPos = new Vector3[0];

	private Vector3[] seenScl = new Vector3[0];

	private Vector3[] builtPos = new Vector3[0];

	private Vector3[] builtScl = new Vector3[0];

	private Quaternion[] seenRot = new Quaternion[0];

	private Quaternion[] builtRot = new Quaternion[0];

	internal int StableUpdates;

	internal bool HasBuilt;

	internal int Count => bones.Length;

	internal void Clear()
	{
		bones = new Transform[0];
		scaleOnly = new bool[0];
		StableUpdates = 0;
		HasBuilt = false;
	}

	internal void Collect(List<Transform[]> driven, List<Transform> anchors, Transform[] skin, Transform top)
	{
		List<Transform> list = new List<Transform>();
		List<bool> list2 = new List<bool>();
		HashSet<Transform> hashSet = new HashSet<Transform>();
		HashSet<Transform> hashSet2 = new HashSet<Transform>();
		HashSet<Transform> hashSet3 = new HashSet<Transform>();
		for (int i = 0; i < driven.Count; i++)
		{
			for (int j = 0; j < driven[i].Length; j++)
			{
				if (driven[i][j] != null)
				{
					hashSet2.Add(driven[i][j]);
				}
			}
		}
		if (skin != null)
		{
			for (int k = 0; k < skin.Length; k++)
			{
				if (skin[k] != null)
				{
					hashSet3.Add(skin[k]);
				}
			}
		}
		for (int l = 0; l < driven.Count; l++)
		{
			Transform transform = ((l < anchors.Count) ? anchors[l] : null);
			for (int m = 0; m < driven[l].Length; m++)
			{
				Transform transform2 = driven[l][m];
				if (transform2 == null)
				{
					continue;
				}
				if (hashSet.Add(transform2))
				{
					list.Add(transform2);
					list2.Add(item: true);
				}
				if (transform != null && transform2.IsChildOf(transform))
				{
					Transform parent = transform2.parent;
					while (parent != null && parent != transform)
					{
						if (!hashSet2.Contains(parent) && hashSet.Add(parent))
						{
							list.Add(parent);
							list2.Add(item: false);
						}
						parent = parent.parent;
					}
				}
				Below(transform2, hashSet2, hashSet3, hashSet, list, list2);
			}
			int num = 0;
			Transform transform3 = transform;
			while (transform3 != null && num < 64)
			{
				if (hashSet.Add(transform3))
				{
					list.Add(transform3);
					list2.Add(item: true);
				}
				if (transform3 == top)
				{
					break;
				}
				transform3 = transform3.parent;
				num++;
			}
		}
		bones = list.ToArray();
		scaleOnly = list2.ToArray();
		int num2 = bones.Length;
		seenPos = new Vector3[num2];
		seenScl = new Vector3[num2];
		seenRot = new Quaternion[num2];
		builtPos = new Vector3[num2];
		builtScl = new Vector3[num2];
		builtRot = new Quaternion[num2];
		for (int n = 0; n < num2; n++)
		{
			seenPos[n] = bones[n].localPosition;
			seenScl[n] = bones[n].localScale;
			seenRot[n] = bones[n].localRotation;
		}
		StableUpdates = 0;
		HasBuilt = false;
	}

	private static bool Below(Transform t, HashSet<Transform> drivenSet, HashSet<Transform> skinSet, HashSet<Transform> seen, List<Transform> list, List<bool> only)
	{
		bool result = false;
		for (int i = 0; i < t.childCount; i++)
		{
			Transform child = t.GetChild(i);
			if (child == null)
			{
				continue;
			}
			bool num = skinSet.Contains(child) || drivenSet.Contains(child);
			int count = list.Count;
			bool flag = !seen.Contains(child);
			if (flag)
			{
				list.Add(child);
				only.Add(drivenSet.Contains(child));
			}
			bool flag2 = Below(child, drivenSet, skinSet, seen, list, only);
			if (num || flag2)
			{
				if (flag)
				{
					seen.Add(child);
				}
				result = true;
			}
			else if (flag)
			{
				list.RemoveRange(count, list.Count - count);
				only.RemoveRange(count, only.Count - count);
			}
		}
		return result;
	}

	internal bool Poll(float posTol)
	{
		bool flag = false;
		int num = bones.Length;
		for (int i = 0; i < num; i++)
		{
			Transform transform = bones[i];
			if (transform == null)
			{
				Clear();
				return true;
			}
			Vector3 localScale = transform.localScale;
			if (Differs(localScale, seenScl[i], 0.0001f))
			{
				seenScl[i] = localScale;
				flag = true;
			}
			if (!scaleOnly[i])
			{
				Vector3 localPosition = transform.localPosition;
				Quaternion localRotation = transform.localRotation;
				if (Differs(localPosition, seenPos[i], posTol))
				{
					seenPos[i] = localPosition;
					flag = true;
				}
				if (Differs(localRotation, seenRot[i]))
				{
					seenRot[i] = localRotation;
					flag = true;
				}
			}
		}
		StableUpdates = ((!flag) ? (StableUpdates + 1) : 0);
		return flag;
	}

	internal void MarkBuilt()
	{
		int num = bones.Length;
		for (int i = 0; i < num; i++)
		{
			builtPos[i] = seenPos[i];
			builtScl[i] = seenScl[i];
			builtRot[i] = seenRot[i];
		}
		HasBuilt = true;
	}

	internal Transform ChangedSinceBuilt(float posTol, out string what)
	{
		what = null;
		if (!HasBuilt)
		{
			return null;
		}
		int num = bones.Length;
		for (int i = 0; i < num; i++)
		{
			// Rebuild only for a real shape change. 0.01 % (the old limit) is the
			// noise of other plugins nudging cf_d_siri - every rebuild of that
			// noise was a visible jump of the whole mesh.
			if (Differs(seenScl[i], builtScl[i], 0.003f))
			{
				what = "scale " + builtScl[i].ToString("F4") + " -> " + seenScl[i].ToString("F4");
				return bones[i];
			}
			if (!scaleOnly[i])
			{
				if (Differs(seenPos[i], builtPos[i], posTol * 50f))
				{
					what = "position " + builtPos[i].ToString("F4") + " -> " + seenPos[i].ToString("F4");
					return bones[i];
				}
				if (Differs(seenRot[i], builtRot[i]))
				{
					what = "rotation";
					return bones[i];
				}
			}
		}
		return null;
	}

	private static bool Differs(Vector3 a, Vector3 b, float tol)
	{
		float num = a.x - b.x;
		float num2 = a.y - b.y;
		float num3 = a.z - b.z;
		if (!(num > tol) && !(num < 0f - tol) && !(num2 > tol) && !(num2 < 0f - tol) && !(num3 > tol))
		{
			return num3 < 0f - tol;
		}
		return true;
	}

	private static bool Differs(Quaternion a, Quaternion b)
	{
		float num = ((!(a.x * b.x + a.y * b.y + a.z * b.z + a.w * b.w < 0f)) ? 1 : (-1));
		float num2 = a.x - num * b.x;
		float num3 = a.y - num * b.y;
		float num4 = a.z - num * b.z;
		float num5 = a.w - num * b.w;
		if (!(num2 > 1E-05f) && !(num2 < -1E-05f) && !(num3 > 1E-05f) && !(num3 < -1E-05f) && !(num4 > 1E-05f) && !(num4 < -1E-05f) && !(num5 > 1E-05f))
		{
			return num5 < -1E-05f;
		}
		return true;
	}
}
