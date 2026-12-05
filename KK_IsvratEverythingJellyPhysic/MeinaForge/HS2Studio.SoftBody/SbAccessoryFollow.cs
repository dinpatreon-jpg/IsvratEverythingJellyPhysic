using System;
using System.Collections.Generic;
using UnityEngine;

namespace HS2Studio.SoftBody;

internal static class SbAccessoryFollow
{
	private struct M34
	{
		internal float a00;

		internal float a01;

		internal float a02;

		internal float a03;

		internal float a10;

		internal float a11;

		internal float a12;

		internal float a13;

		internal float a20;

		internal float a21;

		internal float a22;

		internal float a23;
	}

	private sealed class Anchor
	{
		internal Transform Node;

		internal int T0;

		internal int T1;

		internal int T2;

		internal float B0;

		internal float B1;

		internal float B2;

		internal int[] Twist;

		internal float[] Ux;

		internal float[] Uy;

		internal float[] Uz;

		internal float[] W;

		internal float U00;

		internal float U01;

		internal float U02;

		internal float U10;

		internal float U11;

		internal float U12;

		internal float U20;

		internal float U21;

		internal float U22;

		internal float Ubx;

		internal float Uby;

		internal float Ubz;

		internal int[] Bones;

		internal Matrix4x4[] Skin;

		internal int[] Slot;

		internal float[] SlotW;

		internal Vector3 BasePos;

		internal Vector3 LastPos;

		internal Quaternion BaseRot;

		internal Quaternion LastRot;

		internal bool Written;

		internal bool Ring;

		internal int[] RingV;

		internal float[] RingW;

		internal int[] RingSlot;

		internal int[] RingBones;

		internal Matrix4x4[] RingSkin;

		internal float RingSum;

		/// <summary>Share of the flesh motion the accessory takes: less when the
		/// nearest moving flesh is further away than the skin under it.</summary>
		internal float RingAtt = 1f;

		/// <summary>Per ring sample: the outward direction from the ring's
		/// centre, across the limb, in bind space (null: unknown).</summary>
		internal Vector3[] RingN;
	}

	private sealed class Body
	{
		internal SbOriginalMeshData Orig;

		internal int Generation;

		internal Anchor[] Anchors;

		internal RingHost[] Hosts = new RingHost[0];

		internal string Chara = "";

		internal SkinnedMeshRenderer Smr;
	}

	/// <summary>A limb accessory node (a_n_wrist_L...). Every accessory hung on
	/// it gets its own ring of skin (two bracelets on one wrist sit at different
	/// heights), re-read when the accessories on the node change.</summary>
	private sealed class RingHost
	{
		internal Transform Node;

		internal int Side;

		internal string[] Allow;

		internal int Sig = int.MinValue;

		internal int CheckFrame = -1000;

		internal Anchor[] Kids = new Anchor[0];

		internal float MaxMoved;

		internal float BoundAt;

		internal bool Reported;

		internal float LastLog = -1000f;
	}

	private static readonly Dictionary<SkinnedMeshRenderer, Body> _bodies = new Dictionary<SkinnedMeshRenderer, Body>();

	private static readonly List<SkinnedMeshRenderer> _dead = new List<SkinnedMeshRenderer>();

	private static Matrix4x4[] _m = new Matrix4x4[0];

	internal static void BodyWritten(SkinnedMeshRenderer smr, SbOriginalMeshData orig, Vector3[] vertices, Vector3[] normals)
	{
		try
		{
			if (!_bodies.TryGetValue(smr, out var value) || value.Orig != orig || value.Generation != orig.Generation)
			{
				if (value != null)
				{
					Restore(value);
				}
				value = Bind(smr, orig);
				_bodies[smr] = value;
			}
			for (int i = 0; i < value.Anchors.Length; i++)
			{
				Follow(value.Anchors[i], orig, vertices, normals);
			}
			for (int j = 0; j < value.Hosts.Length; j++)
			{
				FollowHost(value, value.Hosts[j], orig, vertices);
			}
		}
		catch (Exception e)
		{
			SbMain.LogThrottledException("SbAccessoryFollow", e);
		}
	}

	internal static bool Binds(Transform node)
	{
		if (node == null)
		{
			return false;
		}
		foreach (Body value in _bodies.Values)
		{
			for (int i = 0; i < value.Anchors.Length; i++)
			{
				if (value.Anchors[i].Node == node)
				{
					return true;
				}
			}
		}
		return false;
	}

	internal static bool BasePose(Transform node, out Vector3 localPos, out Quaternion localRot)
	{
		localPos = Vector3.zero;
		localRot = Quaternion.identity;
		if (node == null)
		{
			return false;
		}
		foreach (Body value in _bodies.Values)
		{
			for (int i = 0; i < value.Anchors.Length; i++)
			{
				Anchor anchor = value.Anchors[i];
				if (!(anchor.Node != node))
				{
					bool flag = anchor.Written && node.localPosition == anchor.LastPos && node.localRotation == anchor.LastRot;
					localPos = (flag ? anchor.BasePos : node.localPosition);
					localRot = (flag ? anchor.BaseRot : node.localRotation);
					return true;
				}
			}
		}
		return false;
	}

	internal static void Release(SkinnedMeshRenderer smr)
	{
		try
		{
			if ((object)smr != null && _bodies.TryGetValue(smr, out var value))
			{
				_bodies.Remove(smr);
				Restore(value);
			}
		}
		catch (Exception e)
		{
			SbMain.LogThrottledException("SbAccessoryFollow.Release", e);
		}
	}

	private static void Restore(Body body)
	{
		for (int j = 0; j < body.Hosts.Length; j++)
		{
			Anchor[] kids = body.Hosts[j].Kids;
			for (int k = 0; k < kids.Length; k++)
			{
				PutBack(kids[k]);
			}
		}
		for (int i = 0; i < body.Anchors.Length; i++)
		{
			Anchor anchor = body.Anchors[i];
			if (!(anchor.Node == null) && anchor.Written)
			{
				if (anchor.Node.localPosition == anchor.LastPos && anchor.Node.localRotation == anchor.LastRot)
				{
					anchor.Node.localPosition = anchor.BasePos;
					anchor.Node.localRotation = anchor.BaseRot;
				}
				anchor.Written = false;
			}
		}
	}

	private static Body Bind(SkinnedMeshRenderer smr, SbOriginalMeshData orig)
	{
		Body body = new Body
		{
			Orig = orig,
			Generation = orig.Generation,
			Anchors = new Anchor[0]
		};
		if (_bodies.Count > 16)
		{
			Prune();
		}
		SbChara sbChara = null;
		List<SbChara> liveCharas = SbChara.LiveCharas;
		for (int i = 0; i < liveCharas.Count; i++)
		{
			if (liveCharas[i] != null && liveCharas[i].BodySmr == smr)
			{
				sbChara = liveCharas[i];
				break;
			}
		}
		if (sbChara == null || orig.Bones == null || orig.Weights == null || orig.Bindposes == null || orig.Triangles == null)
		{
			return body;
		}
		Transform transform = SbGame.BodyBoneRoot(sbChara.ChaControl);
		if (transform == null)
		{
			return body;
		}
		Transform[] array = new Transform[SbGame.FollowedAccessoryNodes.Length];
		Transform[] componentsInChildren = transform.GetComponentsInChildren<Transform>(includeInactive: true);
		foreach (Transform transform2 in componentsInChildren)
		{
			for (int k = 0; k < array.Length; k++)
			{
				if (array[k] == null && transform2.name == SbGame.FollowedAccessoryNodes[k])
				{
					array[k] = transform2;
				}
			}
		}
		Transform[] bones = orig.Bones;
		Matrix4x4[] bindposes = orig.Bindposes;
		BoneWeight[] weights = orig.Weights;
		Vector3[] vertices = orig.Vertices;
		if (_m.Length < bones.Length)
		{
			_m = new Matrix4x4[bones.Length];
		}
		for (int l = 0; l < bones.Length; l++)
		{
			_m[l] = ((bones[l] != null) ? (bones[l].localToWorldMatrix * bindposes[l]) : Matrix4x4.zero);
		}
		List<Anchor> list = new List<Anchor>();
		List<string> list2 = new List<string>();
		List<RingHost> hosts = new List<RingHost>();
		float num = SbUnits.Len(0.06f);
		float num2 = SbUnits.Len(0.02f);
		float num3 = SbUnits.Len(0.008f);
		foreach (Transform transform3 in array)
		{
			if (transform3 == null)
			{
				continue;
			}
			if (SbGame.IsLimbAccessoryNode(transform3.name))
			{
				hosts.Add(new RingHost
				{
					Node = transform3,
					Side = SideOf(transform3.name),
					Allow = AllowOf(transform3.name)
				});
				continue;
			}
			Vector3 position = transform3.position;
			Dictionary<int, Vector3> dictionary = new Dictionary<int, Vector3>();
			for (int n = 0; n < vertices.Length; n++)
			{
				BoneWeight w = weights[n];
				if (!(w.weight0 <= 0f) && !(bones[w.boneIndex0] == null) && !((_m[w.boneIndex0].MultiplyPoint3x4(vertices[n]) - position).sqrMagnitude > num * num))
				{
					dictionary[n] = SkinPoint(w, vertices[n]);
				}
			}
			float num4 = float.MaxValue;
			int num5 = -1;
			Vector3 vector = Vector3.zero;
			int[] triangles = orig.Triangles;
			for (int num6 = 0; num6 + 2 < triangles.Length; num6 += 3)
			{
				if (dictionary.TryGetValue(triangles[num6], out var value) && dictionary.TryGetValue(triangles[num6 + 1], out var value2) && dictionary.TryGetValue(triangles[num6 + 2], out var value3))
				{
					Vector3 vector2 = Closest(position, value, value2, value3);
					float sqrMagnitude = (vector2.x * value + vector2.y * value2 + vector2.z * value3 - position).sqrMagnitude;
					if (sqrMagnitude < num4)
					{
						num4 = sqrMagnitude;
						num5 = num6;
						vector = vector2;
					}
				}
			}
			if (num5 < 0 || num4 > num2 * num2)
			{
				list2.Add(transform3.name + " not on the skin (" + ((num5 < 0) ? "no skin near it" : (SbUnits.LenToMm(Mathf.Sqrt(num4)).ToString("F1") + " mm")) + ")");
				continue;
			}
			Anchor anchor = new Anchor
			{
				Node = transform3,
				T0 = triangles[num5],
				T1 = triangles[num5 + 1],
				T2 = triangles[num5 + 2],
				B0 = vector.x,
				B1 = vector.y,
				B2 = vector.z
			};
			Vector3 vector3 = vector.x * dictionary[anchor.T0] + vector.y * dictionary[anchor.T1] + vector.z * dictionary[anchor.T2];
			Vector3 vector4 = vector.x * vertices[anchor.T0] + vector.y * vertices[anchor.T1] + vector.z * vertices[anchor.T2];
			List<KeyValuePair<float, int>> list3 = new List<KeyValuePair<float, int>>();
			foreach (KeyValuePair<int, Vector3> item in dictionary)
			{
				float magnitude = (item.Value - vector3).magnitude;
				if (magnitude <= num3)
				{
					list3.Add(new KeyValuePair<float, int>(magnitude, item.Key));
				}
			}
			list3.Sort((KeyValuePair<float, int> x, KeyValuePair<float, int> y) => x.Key.CompareTo(y.Key));
			int num7 = Mathf.Min(256, list3.Count);
			anchor.Twist = new int[num7];
			anchor.Ux = new float[num7];
			anchor.Uy = new float[num7];
			anchor.Uz = new float[num7];
			anchor.W = new float[num7];
			for (int num8 = 0; num8 < num7; num8++)
			{
				KeyValuePair<float, int> keyValuePair = list3[(int)((num7 == list3.Count) ? num8 : ((long)num8 * (long)(list3.Count - 1) / Mathf.Max(1, num7 - 1)))];
				float num9 = keyValuePair.Key / (num3 * 0.5f);
				float num10 = Mathf.Exp(-0.5f * num9 * num9);
				Vector3 vector5 = vertices[keyValuePair.Value] - vector4;
				anchor.Twist[num8] = keyValuePair.Value;
				anchor.Ux[num8] = vector5.x;
				anchor.Uy[num8] = vector5.y;
				anchor.Uz[num8] = vector5.z;
				anchor.W[num8] = num10;
				anchor.U00 += num10 * vector5.x * vector5.x;
				anchor.U01 += num10 * vector5.x * vector5.y;
				anchor.U02 += num10 * vector5.x * vector5.z;
				anchor.U10 += num10 * vector5.y * vector5.x;
				anchor.U11 += num10 * vector5.y * vector5.y;
				anchor.U12 += num10 * vector5.y * vector5.z;
				anchor.U20 += num10 * vector5.z * vector5.x;
				anchor.U21 += num10 * vector5.z * vector5.y;
				anchor.U22 += num10 * vector5.z * vector5.z;
				anchor.Ubx += num10 * vector5.x;
				anchor.Uby += num10 * vector5.y;
				anchor.Ubz += num10 * vector5.z;
			}
			List<int> list4 = new List<int>();
			anchor.Slot = new int[12];
			anchor.SlotW = new float[12];
			int[] array2 = new int[3] { anchor.T0, anchor.T1, anchor.T2 };
			for (int num11 = 0; num11 < 3; num11++)
			{
				BoneWeight boneWeight = weights[array2[num11]];
				int[] array3 = new int[4] { boneWeight.boneIndex0, boneWeight.boneIndex1, boneWeight.boneIndex2, boneWeight.boneIndex3 };
				float[] array4 = new float[4] { boneWeight.weight0, boneWeight.weight1, boneWeight.weight2, boneWeight.weight3 };
				for (int num12 = 0; num12 < 4; num12++)
				{
					int num13 = -1;
					if (array4[num12] > 0f)
					{
						num13 = list4.IndexOf(array3[num12]);
						if (num13 < 0)
						{
							num13 = list4.Count;
							list4.Add(array3[num12]);
						}
					}
					anchor.Slot[num11 * 4 + num12] = num13;
					anchor.SlotW[num11 * 4 + num12] = ((num13 >= 0) ? array4[num12] : 0f);
				}
			}
			anchor.Bones = list4.ToArray();
			anchor.Skin = new Matrix4x4[anchor.Bones.Length];
			anchor.BasePos = transform3.localPosition;
			anchor.BaseRot = transform3.localRotation;
			list.Add(anchor);
			list2.Add(transform3.name + " follows the skin (" + SbUnits.LenToMm(Mathf.Sqrt(num4)).ToString("F1") + " mm from it, twist from " + num7 + " vertices)");
		}
		body.Anchors = list.ToArray();
		body.Hosts = hosts.ToArray();
		body.Chara = sbChara.name;
		body.Smr = smr;
		SbMain.LogDetail("[SoftBody] " + sbChara.name + " accessory nodes: " + string.Join(", ", list2.ToArray()));
		return body;
	}

	/// <summary>Limb axis in bind space for a limb accessory node (zero when
	/// the bones are not found).</summary>
	private static Vector3 LimbAxisBind(string host, SbOriginalMeshData orig)
	{
		if (host == null || orig.Bones == null || orig.Bindposes == null)
		{
			return Vector3.zero;
		}
		string text = (host.EndsWith("_R") ? "_R" : "_L");
		string text2;
		string text3;
		if (host.StartsWith("a_n_wrist"))
		{
			text2 = "cf_s_forearm01" + text;
			text3 = "cf_s_wrist" + text;
		}
		else if (host.StartsWith("a_n_arm") || host.StartsWith("a_n_elbo"))
		{
			text2 = "cf_s_arm01" + text;
			text3 = "cf_s_forearm01" + text;
		}
		else if (host.StartsWith("a_n_ankle"))
		{
			text2 = "cf_s_leg01" + text;
			text3 = "cf_s_leg03" + text;
		}
		else
		{
			text2 = "cf_s_thigh01" + text;
			text3 = "cf_s_leg01" + text;
		}
		int num = -1;
		int num2 = -1;
		for (int i = 0; i < orig.Bones.Length && i < orig.Bindposes.Length; i++)
		{
			if (!(orig.Bones[i] == null))
			{
				if (orig.Bones[i].name == text2)
				{
					num = i;
				}
				else if (orig.Bones[i].name == text3)
				{
					num2 = i;
				}
			}
		}
		if (num < 0 || num2 < 0)
		{
			return Vector3.zero;
		}
		Vector3 vector = orig.Bindposes[num2].inverse.MultiplyPoint3x4(Vector3.zero) - orig.Bindposes[num].inverse.MultiplyPoint3x4(Vector3.zero);
		if (!(vector.sqrMagnitude > 1E-12f))
		{
			return Vector3.zero;
		}
		return vector.normalized;
	}

	/// <summary>
	/// Binds a limb node to the ring of skin around the accessory hung on it:
	/// skin vertices about as far from the accessory's centre as the nearest
	/// skin, on the same side of the body, weighted by how close they are to
	/// that ring. Uses the bone matrices in _m (current pose).
	/// </summary>
	private static bool BindRing(Anchor a, SbOriginalMeshData orig, int side, string[] allow, bool[] driven, string host, out string note)
	{
		note = "";
		a.RingV = new int[0];
		a.RingW = new float[0];
		a.RingSlot = new int[0];
		a.RingBones = new int[0];
		a.RingSkin = new Matrix4x4[0];
		a.RingSum = 0f;
		Transform node = a.Node;
		int sig;
		Vector3 vector = RingCenter(node, out sig);
		Transform[] bones = orig.Bones;
		BoneWeight[] weights = orig.Weights;
		Vector3[] vertices = orig.Vertices;
		if (bones == null || weights == null || vertices == null)
		{
			note = " not bound (no mesh data)";
			return false;
		}
		int num = side;
		bool[] array = new bool[bones.Length];
		for (int i = 0; i < bones.Length; i++)
		{
			array[i] = bones[i] != null && (num == 0 || SideOf(bones[i].name) != -num) && Allowed(bones[i].name, allow);
		}
		float num2 = SbUnits.Len(0.16f);
		List<KeyValuePair<float, int>> list = new List<KeyValuePair<float, int>>();
		float num3 = float.MaxValue;
		for (int j = 0; j < vertices.Length && j < weights.Length; j++)
		{
			BoneWeight w = weights[j];
			if (w.weight0 <= 0f || w.boneIndex0 >= bones.Length || !array[w.boneIndex0])
			{
				continue;
			}
			if ((_m[w.boneIndex0].MultiplyPoint3x4(vertices[j]) - vector).sqrMagnitude > num2 * num2 * 1.5f)
			{
				continue;
			}
			float magnitude = (SkinPoint(w, vertices[j]) - vector).magnitude;
			if (!(magnitude > num2))
			{
				list.Add(new KeyValuePair<float, int>(magnitude, j));
				if (magnitude < num3)
				{
					num3 = magnitude;
				}
			}
		}
		if (list.Count == 0)
		{
			note = " not on a limb (no skin near it)";
			return false;
		}
		// Only skin the mesh actually moves can carry the accessory. Right at
		// the wrist the lattice holds the skin still (1.7 bound 103 vertices
		// there and they never moved - the bracelet stood still while the
		// forearm above it swung): take the nearest moving flesh instead, a
		// little weaker the further it is from the skin under the accessory.
		float num3s = num3;
		if (driven != null)
		{
			float num3d = float.MaxValue;
			for (int jd = 0; jd < list.Count; jd++)
			{
				int vd = list[jd].Value;
				if (vd < driven.Length && driven[vd] && list[jd].Key < num3d)
				{
					num3d = list[jd].Key;
				}
			}
			if (num3d == float.MaxValue)
			{
				note = " not bound - no moving flesh within " + SbUnits.LenToMm(num2).ToString("F0") + " mm";
				return false;
			}
			list.RemoveAll((KeyValuePair<float, int> p) => p.Value >= driven.Length || !driven[p.Value]);
			num3 = num3d;
		}
		a.RingAtt = Mathf.Exp((0f - Mathf.Max(0f, num3 - num3s - SbUnits.Len(0.01f))) / SbUnits.Len(0.04f));
		// Wide ring, soft weights: right at the wrist the lattice holds the
		// skin still and the flesh that moves is a few centimetres up the
		// forearm. FollowRing then averages only the skin that moves.
		float num4 = num3 + SbUnits.Len(0.08f);
		float num5 = SbUnits.Len(0.03f);
		list.RemoveAll((KeyValuePair<float, int> p) => p.Key > num4);
		list.Sort((KeyValuePair<float, int> x, KeyValuePair<float, int> y) => x.Key.CompareTo(y.Key));
		int num6 = Mathf.Min(256, list.Count);
		a.RingV = new int[num6];
		a.RingW = new float[num6];
		a.RingSlot = new int[num6];
		a.RingN = new Vector3[num6];
		Vector3 limbAxis = LimbAxisBind(host, orig);
		Dictionary<int, Matrix4x4> inverses = new Dictionary<int, Matrix4x4>();
		List<int> list2 = new List<int>();
		float num7 = 0f;
		for (int k = 0; k < num6; k++)
		{
			KeyValuePair<float, int> keyValuePair = list[(num6 == list.Count) ? k : ((int)((long)k * (long)(list.Count - 1) / Mathf.Max(1, num6 - 1)))];
			float num8 = (keyValuePair.Key - num3) / num5;
			float num9 = Mathf.Exp(-0.5f * num8 * num8);
			int boneIndex = weights[keyValuePair.Value].boneIndex0;
			int num10 = list2.IndexOf(boneIndex);
			if (num10 < 0)
			{
				num10 = list2.Count;
				list2.Add(boneIndex);
			}
			a.RingV[k] = keyValuePair.Value;
			a.RingW[k] = num9;
			a.RingSlot[k] = num10;
			num7 += num9;
			if (!inverses.TryGetValue(boneIndex, out var value))
			{
				value = _m[boneIndex].inverse;
				inverses[boneIndex] = value;
			}
			Vector3 vector9 = orig.Vertices[keyValuePair.Value] - value.MultiplyPoint3x4(vector);
			if (limbAxis != Vector3.zero)
			{
				vector9 -= limbAxis * Vector3.Dot(vector9, limbAxis);
			}
			a.RingN[k] = ((vector9.sqrMagnitude > 1E-12f) ? vector9.normalized : Vector3.zero);
		}
		a.RingBones = list2.ToArray();
		a.RingSkin = new Matrix4x4[a.RingBones.Length];
		a.RingSum = num7;
		note = " rides the limb (" + num6 + " moving skin vertices, " + SbUnits.LenToMm(num3s).ToString("F0") + " mm to the skin, moving flesh " + SbUnits.LenToMm(num3).ToString("F0") + " mm away, strength x" + a.RingAtt.ToString("F2") + ")";
		return num7 > 0f;
	}

	private static readonly List<Renderer> _ringRenderers = new List<Renderer>();

	private static Vector3[] _ringDisp = new Vector3[0];

	/// <summary>Centre of what hangs on the node (a bracelet's ring centre)
	/// and a signature that changes when the accessory changes or moves.</summary>
	private static Vector3 RingCenter(Transform node, out int sig)
	{
		Vector3 position = node.position;
		Vector3 vector = Vector3.zero;
		int num = 0;
		node.GetComponentsInChildren(false, _ringRenderers);
		for (int i = 0; i < _ringRenderers.Count; i++)
		{
			Renderer renderer = _ringRenderers[i];
			if (!(renderer == null) && renderer.enabled && !(renderer is ParticleSystemRenderer))
			{
				Bounds bounds = renderer.bounds;
				if (!(bounds.size.sqrMagnitude <= 0f))
				{
					vector += bounds.center;
					num++;
				}
			}
		}
		_ringRenderers.Clear();
		if (num > 0)
		{
			Vector3 vector2 = vector / num - position;
			float num2 = SbUnits.Len(0.2f);
			if (vector2.magnitude > num2)
			{
				vector2 = vector2.normalized * num2;
			}
			position += vector2;
		}
		Vector3 vector3 = ((node.parent != null) ? node.parent.InverseTransformPoint(position) : position);
		float num3 = 1f / Mathf.Max(1E-05f, SbUnits.Len(0.02f));
		sig = num * 7919 + Mathf.RoundToInt(vector3.x * num3) * 31 + Mathf.RoundToInt(vector3.y * num3) * 131 + Mathf.RoundToInt(vector3.z * num3) * 1031;
		return position;
	}

	/// <summary>Skin of the limb segment only: the static hand under a
	/// bracelet or the hip under a garter would water the motion down.</summary>
	private static string[] AllowOf(string node)
	{
		if (node.StartsWith("a_n_wrist"))
		{
			return new string[2] { "forearm", "wrist" };
		}
		if (node.StartsWith("a_n_arm") || node.StartsWith("a_n_elbo"))
		{
			return new string[2] { "arm", "elbo" };
		}
		if (node.StartsWith("a_n_leg"))
		{
			return new string[1] { "thigh" };
		}
		if (node.StartsWith("a_n_knee"))
		{
			return new string[3] { "thigh", "knee", "leg01" };
		}
		if (node.StartsWith("a_n_ankle"))
		{
			return new string[2] { "leg0", "ankle" };
		}
		return null;
	}

	private static bool Allowed(string bone, string[] allow)
	{
		if (allow == null)
		{
			return true;
		}
		for (int i = 0; i < allow.Length; i++)
		{
			if (bone.IndexOf(allow[i], StringComparison.OrdinalIgnoreCase) >= 0)
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>Changes when an accessory on the node comes, goes, is shown or
	/// hidden. Not its position: that is what this code moves.</summary>
	private static int HostSignature(Transform node)
	{
		int num = node.childCount * 7919;
		for (int i = 0; i < node.childCount; i++)
		{
			Transform child = node.GetChild(i);
			if (!(child == null))
			{
				child.GetComponentsInChildren(false, _ringRenderers);
				int count = _ringRenderers.Count;
				_ringRenderers.Clear();
				num = num * 31 + child.GetInstanceID() * (child.gameObject.activeInHierarchy ? 1 : 3) + count * 131;
			}
		}
		return num;
	}

	private static void RebuildHost(Body body, RingHost h, SbOriginalMeshData orig)
	{
		for (int i = 0; i < h.Kids.Length; i++)
		{
			PutBack(h.Kids[i]);
		}
		h.Kids = new Anchor[0];
		h.Sig = HostSignature(h.Node);
		if (orig.Bones == null || orig.Weights == null || orig.Vertices == null || orig.Bindposes == null)
		{
			return;
		}
		LoadSkinMatrices(orig);
		bool[] driven = DrivenVertices(body.Smr, orig.Vertices.Length);
		List<Anchor> list = new List<Anchor>();
		List<string> list2 = new List<string>();
		for (int j = 0; j < h.Node.childCount; j++)
		{
			Transform child = h.Node.GetChild(j);
			if (child == null || !child.gameObject.activeInHierarchy)
			{
				continue;
			}
			child.GetComponentsInChildren(false, _ringRenderers);
			int count = _ringRenderers.Count;
			_ringRenderers.Clear();
			if (count == 0)
			{
				continue;
			}
			Anchor anchor = new Anchor
			{
				Node = child,
				Ring = true,
				BasePos = child.localPosition,
				BaseRot = child.localRotation
			};
			string note;
			if (BindRing(anchor, orig, h.Side, h.Allow, driven, h.Node.name, out note))
			{
				list.Add(anchor);
			}
			list2.Add(child.name + note);
		}
		h.Kids = list.ToArray();
		if (list2.Count > 0 && Time.unscaledTime - h.LastLog > 30f)
		{
			h.LastLog = Time.unscaledTime;
			h.MaxMoved = 0f;
			h.BoundAt = Time.unscaledTime;
			h.Reported = false;
			SbMain.Log.LogInfo("[SoftBody] " + body.Chara + " " + h.Node.name + ": " + string.Join(", ", list2.ToArray()));
		}
	}

	/// <summary>Body vertices some soft region writes (null: unknown).</summary>
	private static bool[] DrivenVertices(SkinnedMeshRenderer smr, int count)
	{
		SbSkinApplier applier = SbSkin.GetApplier(smr);
		if (applier == null || applier.Regions == null)
		{
			return null;
		}
		bool[] array = new bool[count];
		int num = 0;
		foreach (SbSkinRegion region in applier.Regions)
		{
			if (region == null || region.IsCloth || region.VertIdx == null)
			{
				continue;
			}
			int[] vertIdx = region.VertIdx;
			foreach (int num2 in vertIdx)
			{
				if (num2 >= 0 && num2 < count)
				{
					array[num2] = true;
					num++;
				}
			}
		}
		return (num > 0) ? array : null;
	}

	private static void FollowHost(Body body, RingHost h, SbOriginalMeshData orig, Vector3[] vertices)
	{
		if (h.Node == null)
		{
			return;
		}
		if (!SbMain.AccessoryFollow)
		{
			for (int k = 0; k < h.Kids.Length; k++)
			{
				PutBack(h.Kids[k]);
			}
			return;
		}
		int frameCount = Time.frameCount;
		if (frameCount - h.CheckFrame >= 45 || frameCount < h.CheckFrame)
		{
			h.CheckFrame = frameCount;
			if (HostSignature(h.Node) != h.Sig)
			{
				RebuildHost(body, h, orig);
			}
		}
		for (int i = 0; i < h.Kids.Length; i++)
		{
			Anchor anchor = h.Kids[i];
			FollowRing(anchor, orig, vertices);
			if (anchor.Written && anchor.Node != null)
			{
				float magnitude = (anchor.Node.parent.TransformPoint(anchor.LastPos) - anchor.Node.parent.TransformPoint(anchor.BasePos)).magnitude;
				if (magnitude > h.MaxMoved)
				{
					h.MaxMoved = magnitude;
				}
			}
		}
		// One line per bind, ~8 s later: how far the accessories really rode.
		if (!h.Reported && h.Kids.Length > 0 && Time.unscaledTime - h.BoundAt > 30f)
		{
			h.Reported = true;
			SbMain.Log.LogInfo("[SoftBody] " + body.Chara + " " + h.Node.name + ": accessories moved with the flesh by up to " + SbUnits.LenToMm(h.MaxMoved).ToString("F1") + " mm in the first 30 s");
		}
	}

	private static int SideOf(string name)
	{
		if (name == null)
		{
			return 0;
		}
		if (name.EndsWith("_L"))
		{
			return 1;
		}
		if (name.EndsWith("_R"))
		{
			return -1;
		}
		return 0;
	}

	private static void LoadSkinMatrices(SbOriginalMeshData orig)
	{
		Transform[] bones = orig.Bones;
		Matrix4x4[] bindposes = orig.Bindposes;
		if (_m.Length < bones.Length)
		{
			_m = new Matrix4x4[bones.Length];
		}
		for (int i = 0; i < bones.Length; i++)
		{
			_m[i] = ((bones[i] != null && i < bindposes.Length) ? (bones[i].localToWorldMatrix * bindposes[i]) : Matrix4x4.zero);
		}
	}

	private static void PutBack(Anchor a)
	{
		if (a.Written && a.Node != null)
		{
			a.Node.localPosition = a.BasePos;
			a.Node.localRotation = a.BaseRot;
		}
		a.Written = false;
	}

	/// <summary>Limb node: moved by the weighted mean shift of the skin ring
	/// around it (mesh-space shifts taken to world space by each vertex's
	/// main bone). Rotation is left alone.</summary>
	private static void FollowRing(Anchor a, SbOriginalMeshData orig, Vector3[] vertices)
	{
		Transform node = a.Node;
		if (node == null || node.parent == null)
		{
			return;
		}
		Vector3[] baseVertices = orig.BaseVertices;
		if (baseVertices == null || vertices.Length < baseVertices.Length)
		{
			return;
		}
		Vector3 localPosition = node.localPosition;
		Quaternion localRotation = node.localRotation;
		if (a.Written ? (localPosition != a.LastPos || localRotation != a.LastRot) : (localPosition != a.BasePos || localRotation != a.BaseRot))
		{
			a.BasePos = localPosition;
			a.BaseRot = localRotation;
			a.Written = false;
		}
		if (a.RingSum <= 0f || a.RingV == null)
		{
			PutBack(a);
			return;
		}
		Transform[] bones = orig.Bones;
		Matrix4x4[] bindposes = orig.Bindposes;
		for (int i = 0; i < a.RingBones.Length; i++)
		{
			Transform transform = bones[a.RingBones[i]];
			if (transform == null)
			{
				PutBack(a);
				return;
			}
			a.RingSkin[i] = transform.localToWorldMatrix * bindposes[a.RingBones[i]];
		}
		Vector3 zero = Vector3.zero;
		bool flag = false;
		float wMoved = 0f;
		if (_ringDisp.Length < a.RingV.Length)
		{
			_ringDisp = new Vector3[a.RingV.Length];
		}
		for (int j = 0; j < a.RingV.Length; j++)
		{
			int num = a.RingV[j];
			Vector3 vector = vertices[num] - baseVertices[num];
			if (vector.x != 0f || vector.y != 0f || vector.z != 0f)
			{
				flag = true;
				wMoved += a.RingW[j];
				Vector3 vector2 = a.RingSkin[a.RingSlot[j]].MultiplyVector(vector);
				_ringDisp[j] = vector2;
				zero += a.RingW[j] * vector2;
			}
			else
			{
				_ringDisp[j] = Vector3.zero;
			}
		}
		if (!flag)
		{
			PutBack(a);
			return;
		}
		zero *= a.RingAtt / Mathf.Max(wMoved, a.RingSum * 0.25f);
		// A rigid ring: skin near it that moved outward further than the ring
		// has pushes it (a one-sided bulge averaged to almost nothing above,
		// and the flesh went straight through the bracelet).
		if (a.RingN != null)
		{
			for (int k = 0; k < 3; k++)
			{
				float num2 = 0f;
				Vector3 vector3 = Vector3.zero;
				for (int l = 0; l < a.RingV.Length; l++)
				{
					if (a.RingW[l] < 0.3f || a.RingN[l] == Vector3.zero)
					{
						continue;
					}
					Vector3 vector4 = _ringDisp[l];
					if (vector4 == Vector3.zero)
					{
						continue;
					}
					Vector3 vector5 = a.RingSkin[a.RingSlot[l]].MultiplyVector(a.RingN[l]);
					float magnitude = vector5.magnitude;
					if (!(magnitude < 1E-06f))
					{
						vector5 /= magnitude;
						if (!(Vector3.Dot(vector4, vector5) <= 0f))
						{
							float num3 = Vector3.Dot(vector4 - zero, vector5);
							if (num3 > num2)
							{
								num2 = num3;
								vector3 = vector5;
							}
						}
					}
				}
				if (num2 <= SbUnits.Len(1E-05f))
				{
					break;
				}
				zero += vector3 * num2;
			}
			float num4 = SbUnits.Len(0.03f);
			if (zero.magnitude > num4)
			{
				zero = zero.normalized * num4;
			}
		}
		Transform parent = node.parent;
		node.localPosition = parent.InverseTransformPoint(parent.TransformPoint(a.BasePos) + zero);
		node.localRotation = a.BaseRot;
		a.LastPos = node.localPosition;
		a.LastRot = node.localRotation;
		a.Written = true;
	}

	private static void Follow(Anchor a, SbOriginalMeshData orig, Vector3[] vertices, Vector3[] normals)
	{
		if (a.Ring)
		{
			FollowRing(a, orig, vertices);
			return;
		}
		Transform node = a.Node;
		if (node == null || node.parent == null)
		{
			return;
		}
		Vector3[] baseVertices = orig.BaseVertices;
		if (baseVertices == null || vertices.Length < baseVertices.Length)
		{
			return;
		}
		Vector3 localPosition = node.localPosition;
		Quaternion localRotation = node.localRotation;
		bool num;
		if (!a.Written)
		{
			if (!(localPosition != a.BasePos))
			{
				num = localRotation != a.BaseRot;
				goto IL_0084;
			}
		}
		else if (!(localPosition != a.LastPos))
		{
			num = localRotation != a.LastRot;
			goto IL_0084;
		}
		goto IL_0086;
		IL_0086:
		a.BasePos = localPosition;
		a.BaseRot = localRotation;
		a.Written = false;
		goto IL_009b;
		IL_0084:
		if (num)
		{
			goto IL_0086;
		}
		goto IL_009b;
		IL_009b:
		if (!Moved(a.T0, vertices, baseVertices) && !Moved(a.T1, vertices, baseVertices) && !Moved(a.T2, vertices, baseVertices))
		{
			if (a.Written)
			{
				node.localPosition = a.BasePos;
				node.localRotation = a.BaseRot;
				a.Written = false;
			}
			return;
		}
		float num2 = 0f;
		float num3 = 0f;
		float num4 = 0f;
		float num5 = 0f;
		float num6 = 0f;
		float num7 = 0f;
		float num8 = 0f;
		float num9 = 0f;
		float num10 = 0f;
		int[] twist = a.Twist;
		float[] ux = a.Ux;
		float[] uy = a.Uy;
		float[] uz = a.Uz;
		float[] w = a.W;
		for (int i = 0; i < twist.Length; i++)
		{
			int num11 = twist[i];
			Vector3 vector = vertices[num11];
			Vector3 vector2 = baseVertices[num11];
			float num12 = vector.x - vector2.x;
			float num13 = vector.y - vector2.y;
			float num14 = vector.z - vector2.z;
			if (num12 != 0f || num13 != 0f || num14 != 0f)
			{
				float num15 = w[i];
				float num16 = num15 * ux[i];
				float num17 = num15 * uy[i];
				float num18 = num15 * uz[i];
				num2 += num16 * num12;
				num3 += num16 * num13;
				num4 += num16 * num14;
				num5 += num17 * num12;
				num6 += num17 * num13;
				num7 += num17 * num14;
				num8 += num18 * num12;
				num9 += num18 * num13;
				num10 += num18 * num14;
			}
		}
		Transform[] bones = orig.Bones;
		Matrix4x4[] bindposes = orig.Bindposes;
		Vector3[] vertices2 = orig.Vertices;
		for (int j = 0; j < a.Bones.Length; j++)
		{
			Transform transform = bones[a.Bones[j]];
			if (transform == null)
			{
				return;
			}
			a.Skin[j] = transform.localToWorldMatrix * bindposes[a.Bones[j]];
		}
		M34 m = Blend(a, 0);
		M34 m2 = Blend(a, 1);
		M34 m3 = Blend(a, 2);
		Vector3 vector3 = a.B0 * Point(ref m, vertices2[a.T0]) + a.B1 * Point(ref m2, vertices2[a.T1]) + a.B2 * Point(ref m3, vertices2[a.T2]);
		Vector3 vector4 = a.B0 * (vertices[a.T0] - baseVertices[a.T0]) + a.B1 * (vertices[a.T1] - baseVertices[a.T1]) + a.B2 * (vertices[a.T2] - baseVertices[a.T2]);
		Vector3 vector5 = vector3 + a.B0 * Dir(ref m, vertices[a.T0] - baseVertices[a.T0]) + a.B1 * Dir(ref m2, vertices[a.T1] - baseVertices[a.T1]) + a.B2 * Dir(ref m3, vertices[a.T2] - baseVertices[a.T2]);
		Quaternion quaternion = Quaternion.identity;
		Vector3 vector6 = Vector3.zero;
		Vector3[] normals2 = orig.Normals;
		if (orig.HasNormals && normals2 != null)
		{
			Vector3[] array = ((normals != null && normals.Length >= normals2.Length) ? normals : normals2);
			vector6 = a.B0 * Dir(ref m, normals2[a.T0]) + a.B1 * Dir(ref m2, normals2[a.T1]) + a.B2 * Dir(ref m3, normals2[a.T2]);
			Vector3 toDirection = a.B0 * Dir(ref m, array[a.T0]) + a.B1 * Dir(ref m2, array[a.T1]) + a.B2 * Dir(ref m3, array[a.T2]);
			if (vector6.sqrMagnitude > 0f && toDirection.sqrMagnitude > 0f)
			{
				vector6.Normalize();
				toDirection.Normalize();
				quaternion = Quaternion.FromToRotation(vector6, toDirection);
			}
			else
			{
				vector6 = Vector3.zero;
			}
		}
		float angle = 0f;
		if (vector6 != Vector3.zero)
		{
			float c = a.U00 + num2 - a.Ubx * vector4.x;
			float c2 = a.U01 + num3 - a.Ubx * vector4.y;
			float c3 = a.U02 + num4 - a.Ubx * vector4.z;
			float c4 = a.U10 + num5 - a.Uby * vector4.x;
			float c5 = a.U11 + num6 - a.Uby * vector4.y;
			float c6 = a.U12 + num7 - a.Uby * vector4.z;
			float c7 = a.U20 + num8 - a.Ubz * vector4.x;
			float c8 = a.U21 + num9 - a.Ubz * vector4.y;
			float c9 = a.U22 + num10 - a.Ubz * vector4.z;
			Vector3 vector7 = a.B0 * new Vector3(m.a00, m.a10, m.a20) + a.B1 * new Vector3(m2.a00, m2.a10, m2.a20) + a.B2 * new Vector3(m3.a00, m3.a10, m3.a20);
			Vector3 vector8 = a.B0 * new Vector3(m.a01, m.a11, m.a21) + a.B1 * new Vector3(m2.a01, m2.a11, m2.a21) + a.B2 * new Vector3(m3.a01, m3.a11, m3.a21);
			Vector3 vector9 = a.B0 * new Vector3(m.a02, m.a12, m.a22) + a.B1 * new Vector3(m2.a02, m2.a12, m2.a22) + a.B2 * new Vector3(m3.a02, m3.a12, m3.a22);
			Quaternion quaternion2 = Quaternion.Inverse(quaternion);
			Vector3 s = Flat(quaternion2 * vector7, vector6);
			Vector3 s2 = Flat(quaternion2 * vector8, vector6);
			Vector3 s3 = Flat(quaternion2 * vector9, vector6);
			Vector3 u = Flat(vector7, vector6);
			Vector3 u2 = Flat(vector8, vector6);
			Vector3 u3 = Flat(vector9, vector6);
			double dot = 0.0;
			double crs = 0.0;
			Acc(ref dot, ref crs, u, s, c, vector6);
			Acc(ref dot, ref crs, u, s2, c2, vector6);
			Acc(ref dot, ref crs, u, s3, c3, vector6);
			Acc(ref dot, ref crs, u2, s, c4, vector6);
			Acc(ref dot, ref crs, u2, s2, c5, vector6);
			Acc(ref dot, ref crs, u2, s3, c6, vector6);
			Acc(ref dot, ref crs, u3, s, c7, vector6);
			Acc(ref dot, ref crs, u3, s2, c8, vector6);
			Acc(ref dot, ref crs, u3, s3, c9, vector6);
			if (dot * dot + crs * crs > 0.0)
			{
				angle = (float)(Math.Atan2(crs, dot) * (180.0 / Math.PI));
			}
		}
		Quaternion quaternion3 = quaternion * Quaternion.AngleAxis(angle, (vector6 != Vector3.zero) ? vector6 : Vector3.up);
		Transform parent = node.parent;
		Vector3 position = vector5 + quaternion3 * (parent.TransformPoint(a.BasePos) - vector3);
		Quaternion quaternion4 = quaternion3 * (parent.rotation * a.BaseRot);
		node.localPosition = parent.InverseTransformPoint(position);
		node.localRotation = Quaternion.Inverse(parent.rotation) * quaternion4;
		a.LastPos = node.localPosition;
		a.LastRot = node.localRotation;
		a.Written = true;
	}

	private static Vector3 Flat(Vector3 v, Vector3 n)
	{
		float num = v.x * n.x + v.y * n.y + v.z * n.z;
		return new Vector3(v.x - num * n.x, v.y - num * n.y, v.z - num * n.z);
	}

	private static void Acc(ref double dot, ref double crs, Vector3 u, Vector3 s, float c, Vector3 n)
	{
		if (c != 0f)
		{
			dot += c * (u.x * s.x + u.y * s.y + u.z * s.z);
			crs += c * ((u.y * s.z - u.z * s.y) * n.x + (u.z * s.x - u.x * s.z) * n.y + (u.x * s.y - u.y * s.x) * n.z);
		}
	}

	private static M34 Blend(Anchor a, int k)
	{
		M34 result = default(M34);
		for (int i = k * 4; i < k * 4 + 4; i++)
		{
			int num = a.Slot[i];
			if (num >= 0)
			{
				float num2 = a.SlotW[i];
				Matrix4x4[] skin = a.Skin;
				result.a00 += num2 * skin[num].m00;
				result.a01 += num2 * skin[num].m01;
				result.a02 += num2 * skin[num].m02;
				result.a03 += num2 * skin[num].m03;
				result.a10 += num2 * skin[num].m10;
				result.a11 += num2 * skin[num].m11;
				result.a12 += num2 * skin[num].m12;
				result.a13 += num2 * skin[num].m13;
				result.a20 += num2 * skin[num].m20;
				result.a21 += num2 * skin[num].m21;
				result.a22 += num2 * skin[num].m22;
				result.a23 += num2 * skin[num].m23;
			}
		}
		return result;
	}

	private static Vector3 Point(ref M34 m, Vector3 p)
	{
		return new Vector3(m.a00 * p.x + m.a01 * p.y + m.a02 * p.z + m.a03, m.a10 * p.x + m.a11 * p.y + m.a12 * p.z + m.a13, m.a20 * p.x + m.a21 * p.y + m.a22 * p.z + m.a23);
	}

	private static Vector3 Dir(ref M34 m, Vector3 d)
	{
		return new Vector3(m.a00 * d.x + m.a01 * d.y + m.a02 * d.z, m.a10 * d.x + m.a11 * d.y + m.a12 * d.z, m.a20 * d.x + m.a21 * d.y + m.a22 * d.z);
	}

	private static bool Moved(int v, Vector3[] vertices, Vector3[] bases)
	{
		Vector3 vector = vertices[v];
		Vector3 vector2 = bases[v];
		if (vector.x == vector2.x && vector.y == vector2.y)
		{
			return vector.z != vector2.z;
		}
		return true;
	}

	private static Vector3 SkinPoint(BoneWeight w, Vector3 p)
	{
		Vector3 result = w.weight0 * _m[w.boneIndex0].MultiplyPoint3x4(p);
		if (w.weight1 > 0f)
		{
			result += w.weight1 * _m[w.boneIndex1].MultiplyPoint3x4(p);
		}
		if (w.weight2 > 0f)
		{
			result += w.weight2 * _m[w.boneIndex2].MultiplyPoint3x4(p);
		}
		if (w.weight3 > 0f)
		{
			result += w.weight3 * _m[w.boneIndex3].MultiplyPoint3x4(p);
		}
		return result;
	}

	private static Vector3 Closest(Vector3 p, Vector3 a, Vector3 b, Vector3 c)
	{
		Vector3 lhs = b - a;
		Vector3 lhs2 = c - a;
		Vector3 rhs = p - a;
		float num = Vector3.Dot(lhs, rhs);
		float num2 = Vector3.Dot(lhs2, rhs);
		if (num <= 0f && num2 <= 0f)
		{
			return new Vector3(1f, 0f, 0f);
		}
		Vector3 rhs2 = p - b;
		float num3 = Vector3.Dot(lhs, rhs2);
		float num4 = Vector3.Dot(lhs2, rhs2);
		if (num3 >= 0f && num4 <= num3)
		{
			return new Vector3(0f, 1f, 0f);
		}
		float num5 = num * num4 - num3 * num2;
		if (num5 <= 0f && num >= 0f && num3 <= 0f)
		{
			float num6 = num / (num - num3);
			return new Vector3(1f - num6, num6, 0f);
		}
		Vector3 rhs3 = p - c;
		float num7 = Vector3.Dot(lhs, rhs3);
		float num8 = Vector3.Dot(lhs2, rhs3);
		if (num8 >= 0f && num7 <= num8)
		{
			return new Vector3(0f, 0f, 1f);
		}
		float num9 = num7 * num2 - num * num8;
		if (num9 <= 0f && num2 >= 0f && num8 <= 0f)
		{
			float num10 = num2 / (num2 - num8);
			return new Vector3(1f - num10, 0f, num10);
		}
		float num11 = num3 * num8 - num7 * num4;
		if (num11 <= 0f && num4 - num3 >= 0f && num7 - num8 >= 0f)
		{
			float num12 = (num4 - num3) / (num4 - num3 + (num7 - num8));
			return new Vector3(0f, 1f - num12, num12);
		}
		float num13 = 1f / (num11 + num9 + num5);
		float num14 = num9 * num13;
		float num15 = num5 * num13;
		return new Vector3(1f - num14 - num15, num14, num15);
	}

	private static void Prune()
	{
		_dead.Clear();
		foreach (SkinnedMeshRenderer key in _bodies.Keys)
		{
			if (key == null)
			{
				_dead.Add(key);
			}
		}
		for (int i = 0; i < _dead.Count; i++)
		{
			_bodies.Remove(_dead[i]);
		}
		_dead.Clear();
	}
}
