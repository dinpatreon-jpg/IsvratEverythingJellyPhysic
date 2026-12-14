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

	/// <summary>When the watched bones last moved (or the watch started over).</summary>
	private float changedAt;

	/// <summary>How long the watched bones have held still, in seconds (0
	/// while they move): the same wait at any frame rate.</summary>
	internal float StableSeconds => (StableUpdates > 0) ? (Time.unscaledTime - changedAt) : 0f;

	internal bool HasBuilt;

	internal int Count => bones.Length;

	/// <summary>A nipple bone (cf_s_bnip*, cf_d_bnip*): left out of the
	/// watch. The game moves and scales them for the nipples' stand - a
	/// state of the body like an expression, which Studio's slider and a
	/// Timeline track change at any time - and the soft parts follow them
	/// every frame as they are. Watched, every stand change would build
	/// the breasts again once it held still: a hitch, with their motion
	/// and contact started over.</summary>
	private static bool Nipple(Transform t)
	{
		return t.name.IndexOf("bnip", System.StringComparison.Ordinal) >= 0;
	}

	internal void Clear()
	{
		bones = new Transform[0];
		scaleOnly = new bool[0];
		StableUpdates = 0;
		changedAt = Time.unscaledTime;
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
				if (transform2 == null || Nipple(transform2))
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
		changedAt = Time.unscaledTime;
		HasBuilt = false;
	}

	private static bool Below(Transform t, HashSet<Transform> drivenSet, HashSet<Transform> skinSet, HashSet<Transform> seen, List<Transform> list, List<bool> only)
	{
		bool result = false;
		for (int i = 0; i < t.childCount; i++)
		{
			Transform child = t.GetChild(i);
			if (child == null || Nipple(child))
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
		if (flag)
		{
			changedAt = Time.unscaledTime;
		}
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
			// Rebuild only for a shape edit: a scale more than ShapeEditShare
			// off the built one (the maker's or Studio's size, ABMX). Less is a
			// squash or a jiggle another plugin plays on the shape bones with
			// the animation (a few %, e.g. cf_d_siri while a Timeline plays):
			// the bones carry it into the skin every frame, and a rebuild for
			// it, once it holds still at a Timeline's stop, is a hitch with
			// every soft part's motion started over.
			if (DiffersShare(seenScl[i], builtScl[i], ShapeEditShare))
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

	/// <summary>How far a watched bone's scale may be off the built one
	/// before the soft parts are built again: 5 % of it.</summary>
	private const float ShapeEditShare = 0.05f;

	/// <summary>A component of a off b's by more than share of b's size.</summary>
	private static bool DiffersShare(Vector3 a, Vector3 b, float share)
	{
		return Mathf.Abs(a.x - b.x) > share * Mathf.Max(Mathf.Abs(b.x), 0.01f) || Mathf.Abs(a.y - b.y) > share * Mathf.Max(Mathf.Abs(b.y), 0.01f) || Mathf.Abs(a.z - b.z) > share * Mathf.Max(Mathf.Abs(b.z), 0.01f);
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
