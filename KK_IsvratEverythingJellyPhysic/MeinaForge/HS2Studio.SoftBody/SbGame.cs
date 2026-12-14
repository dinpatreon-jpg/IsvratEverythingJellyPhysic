using System;
using System.Collections.Generic;
using UnityEngine;

namespace HS2Studio.SoftBody;

internal static class SbGame
{
	private sealed class BoneWeightEntry
	{
		internal float[] Per;

		/// <summary>Last asked for (entries unused for 30 s are dropped).</summary>
		internal float Time;

		/// <summary>The mesh's vertex count when its weights were read: a mesh
		/// rewritten to another shape is read again.</summary>
		internal int VertexCount;
	}

	internal static readonly string[] BreastAccessoryNodes = new string[2] { "a_n_nip_L", "a_n_nip_R" };

	/// <summary>Accessory nodes on the limbs (bracelets, armbands, garters,
	/// anklets). They ride the ring of flesh around the accessory: the node
	/// moves by the mean shift of the skin there.</summary>
	internal static readonly string[] LimbAccessoryNodes = new string[12]
	{
		"a_n_arm_L", "a_n_arm_R", "a_n_elbo_L", "a_n_elbo_R", "a_n_wrist_L", "a_n_wrist_R",
		"a_n_leg_L", "a_n_leg_R", "a_n_knee_L", "a_n_knee_R", "a_n_ankle_L", "a_n_ankle_R"
	};

	internal static readonly string[] FollowedAccessoryNodes = Concat(BreastAccessoryNodes, LimbAccessoryNodes);

	private static string[] Concat(string[] a, string[] b)
	{
		string[] array = new string[a.Length + b.Length];
		a.CopyTo(array, 0);
		b.CopyTo(array, a.Length);
		return array;
	}

	internal static bool IsLimbAccessoryNode(string name)
	{
		return Array.IndexOf(LimbAccessoryNodes, name) >= 0;
	}

	private static readonly List<SkinnedMeshRenderer> _clothSmrs = new List<SkinnedMeshRenderer>();

	private static readonly List<ChaAccessoryComponent> _accessories = new List<ChaAccessoryComponent>();

	private static readonly List<SkinnedMeshRenderer> _accessorySmrs = new List<SkinnedMeshRenderer>();

	private static readonly HashSet<Transform> _bodyBones = new HashSet<Transform>();

	private static SkinnedMeshRenderer _bodyBonesOf;
    private static readonly Dictionary<Mesh, BoneWeightEntry> _boneWeightOf = new Dictionary<Mesh, BoneWeightEntry>();

	private static readonly List<Mesh> _boneWeightDrop = new List<Mesh>();

	internal static string GroupKey(DynamicBone_Ver02 db)
	{
		if (db == null || db.Bones == null)
		{
			return "";
		}
		foreach (Transform bone in db.Bones)
		{
			if (!(bone == null))
			{
				switch (bone.name)
				{
				case "cf_j_bust01_L":
					return "Mune_L";
				case "cf_j_bust01_R":
					return "Mune_R";
				case "cf_j_siri_L":
					return "Siri_L";
				case "cf_j_siri_R":
					return "Siri_R";
				}
			}
		}
		return "";
	}

	internal static string BoneName(string logicalHs2Name)
	{
		return logicalHs2Name.Replace("cf_J_Mune00_t", "cf_d_bust01").Replace("cf_J_Mune_Nip01_t", "cf_d_bnip01").Replace("cf_J_Spine", "cf_j_spine")
			.Replace("cf_J_Neck", "cf_j_neck")
			.Replace("cf_J_Kosi", "cf_j_waist")
			.Replace("cf_J_LegUp", "cf_j_thigh");
	}

	internal static string BindBonePrefix(string name)
	{
		return BoneName(name).Replace("cf_j_", "cf_s_").Replace("thigh00", "thigh01");
	}

	internal static bool IsInside(DynamicBoneCollider collider)
	{
		return collider.m_Bound == DynamicBoneCollider.Bound.Inside;
	}

	private static readonly Dictionary<SkinnedMeshRenderer, Transform[]> bonesNow = new Dictionary<SkinnedMeshRenderer, Transform[]>();

	private static int bonesFrame = -1;

	/// <summary>A renderer's bones as they are this frame, read once a frame
	/// (each read of SkinnedMeshRenderer.bones makes a new array; both
	/// contact rigs check a body's bones for every character that ticks).
	/// Main thread only; the array is read, never written.</summary>
	internal static Transform[] BonesNow(SkinnedMeshRenderer smr)
	{
		if (smr == null)
		{
			return null;
		}
		int frameCount = Time.frameCount;
		if (frameCount != bonesFrame)
		{
			bonesNow.Clear();
			bonesFrame = frameCount;
		}
		if (!bonesNow.TryGetValue(smr, out var value))
		{
			value = smr.bones;
			bonesNow[smr] = value;
		}
		return value;
	}

	internal static SkinnedMeshRenderer BodyRenderer(ChaControl cc)
	{
		if (!(cc != null))
		{
			return null;
		}
		return cc.rendBody as SkinnedMeshRenderer;
	}

	internal static bool BodyShown(ChaControl cc)
	{
		if (cc != null)
		{
			if (!Drawn(cc.rendBody))
			{
				return Drawn(cc.rendSimpleBody);
			}
			return true;
		}
		return false;
	}

	private static bool Drawn(Renderer r)
	{
		if (r != null && r.enabled)
		{
			return r.gameObject.activeInHierarchy;
		}
		return false;
	}

	internal static Transform BodyBoneRoot(ChaControl cc)
	{
		if (!(cc != null) || !(cc.objBodyBone != null))
		{
			return null;
		}
		return cc.objBodyBone.transform;
	}

	internal static int ClothSlot(ChaControl cc, SkinnedMeshRenderer smr)
	{
		if (cc == null || smr == null || cc.objClothes == null)
		{
			return -1;
		}
		Transform transform = smr.transform;
		for (int i = 0; i < cc.objClothes.Length; i++)
		{
			GameObject gameObject = cc.objClothes[i];
			if (gameObject != null && transform.IsChildOf(gameObject.transform))
			{
				return i;
			}
		}
		return -1;
	}

	internal static void CollectClothes(ChaControl cc, HashSet<SkinnedMeshRenderer> result)
	{
		if (!(cc == null))
		{
			Collect(cc.cusClothesCmp, result);
			Collect(cc.cusClothesSubCmp, result);
			if (BodyBonesOf(cc))
			{
				CollectUnlisted(cc.cusClothesCmp, result);
				CollectUnlisted(cc.cusClothesSubCmp, result);
			}
			CollectAccessoryGarments(cc, result);
			result.RemoveWhere(ClothSimHolds);
		}
	}

	/// <summary>The garment carries ClothSim's simulated mesh (its name ends
	/// in "_cloth", skinned to one bone that ClothSim moves): ClothSim draws
	/// it, so it is not followed here.</summary>
	private static bool ClothSimHolds(SkinnedMeshRenderer smr)
	{
		Mesh mesh = (smr != null) ? smr.sharedMesh : null;
		return mesh != null && mesh.name != null && mesh.name.EndsWith("_cloth", StringComparison.Ordinal);
	}

	private static void CollectUnlisted(ChaClothesComponent[] components, HashSet<SkinnedMeshRenderer> result)
	{
		if (components == null)
		{
			return;
		}
		foreach (ChaClothesComponent chaClothesComponent in components)
		{
			if (chaClothesComponent == null)
			{
				continue;
			}
			chaClothesComponent.GetComponentsInChildren(includeInactive: true, _clothSmrs);
			foreach (SkinnedMeshRenderer clothSmr in _clothSmrs)
			{
				if (clothSmr != null && clothSmr.sharedMesh != null && !result.Contains(clothSmr) && SkinnedToBody(clothSmr))
				{
					result.Add(clothSmr);
				}
			}
		}
		_clothSmrs.Clear();
	}

	private static bool BodyBonesOf(ChaControl cc)
	{
		SkinnedMeshRenderer skinnedMeshRenderer = BodyRenderer(cc);
		if (skinnedMeshRenderer == null)
		{
			return false;
		}
		if ((object)_bodyBonesOf != skinnedMeshRenderer)
		{
			_bodyBones.Clear();
			Transform[] bones = skinnedMeshRenderer.bones;
			foreach (Transform transform in bones)
			{
				if (transform != null)
				{
					_bodyBones.Add(transform);
				}
			}
			_bodyBonesOf = skinnedMeshRenderer;
		}
		return true;
	}

	private static void CollectAccessoryGarments(ChaControl cc, HashSet<SkinnedMeshRenderer> result)
	{
		if (!BodyBonesOf(cc))
		{
			return;
		}
		cc.GetComponentsInChildren(includeInactive: true, _accessories);
		if (_accessories.Count == 0)
		{
			return;
		}
		foreach (ChaAccessoryComponent accessory in _accessories)
		{
			if (accessory == null)
			{
				continue;
			}
			accessory.GetComponentsInChildren(includeInactive: true, _accessorySmrs);
			foreach (SkinnedMeshRenderer accessorySmr in _accessorySmrs)
			{
				if (accessorySmr != null && accessorySmr.sharedMesh != null && !result.Contains(accessorySmr) && SkinnedToBody(accessorySmr))
				{
					result.Add(accessorySmr);
				}
			}
		}
		_accessories.Clear();
		_accessorySmrs.Clear();
	}

	private static bool SkinnedToBody(SkinnedMeshRenderer smr)
	{
		Transform[] bones = smr.bones;
		bool flag = false;
		Transform[] array = bones;
		foreach (Transform transform in array)
		{
			if (!(transform == null))
			{
				if (Array.IndexOf(FollowedAccessoryNodes, transform.name) >= 0)
				{
					return false;
				}
				if (_bodyBones.Contains(transform))
				{
					flag = true;
				}
			}
		}
		if (!flag)
		{
			return false;
		}
		float[] array2 = BoneWeightOf(smr.sharedMesh);
		if (array2 == null)
		{
			return true;
		}
		float num = 0f;
		float num2 = 0f;
		for (int j = 0; j < array2.Length; j++)
		{
			num2 += array2[j];
			if (j < bones.Length && bones[j] != null && _bodyBones.Contains(bones[j]))
			{
				num += array2[j];
			}
		}
		if (num2 > 0f)
		{
			return num * 2f >= num2;
		}
		return true;
	}

	private static float[] BoneWeightOf(Mesh mesh)
	{
		float realtimeSinceStartup = Time.realtimeSinceStartup;
		// A mesh's weights stay what they were read as while it keeps its
		// vertices: the garment check every half second (SbCloth) reads them
		// once for as long as the mesh stands.
		if (_boneWeightOf.TryGetValue(mesh, out var value) && value.VertexCount == mesh.vertexCount)
		{
			value.Time = realtimeSinceStartup;
			return value.Per;
		}
		if (value == null && _boneWeightOf.Count > 256)
		{
			foreach (KeyValuePair<Mesh, BoneWeightEntry> item in _boneWeightOf)
			{
				if (item.Key == null || realtimeSinceStartup - item.Value.Time >= 30f)
				{
					_boneWeightDrop.Add(item.Key);
				}
			}
			foreach (Mesh item2 in _boneWeightDrop)
			{
				_boneWeightOf.Remove(item2);
			}
			_boneWeightDrop.Clear();
			if (_boneWeightOf.Count > 1024)
			{
				_boneWeightOf.Clear();
			}
		}
		float[] array = null;
		if (MeinaForge.Compatibility.MfUnity.Readable(mesh))
		{
			BoneWeight[] boneWeights = mesh.boneWeights;
			int num = -1;
			BoneWeight[] array2 = boneWeights;
			for (int i = 0; i < array2.Length; i++)
			{
				BoneWeight boneWeight = array2[i];
				num = Math.Max(num, Math.Max(Math.Max(boneWeight.boneIndex0, boneWeight.boneIndex1), Math.Max(boneWeight.boneIndex2, boneWeight.boneIndex3)));
			}
			array = new float[num + 1];
			array2 = boneWeights;
			for (int i = 0; i < array2.Length; i++)
			{
				BoneWeight boneWeight2 = array2[i];
				if (boneWeight2.boneIndex0 >= 0)
				{
					array[boneWeight2.boneIndex0] += boneWeight2.weight0;
				}
				if (boneWeight2.boneIndex1 >= 0)
				{
					array[boneWeight2.boneIndex1] += boneWeight2.weight1;
				}
				if (boneWeight2.boneIndex2 >= 0)
				{
					array[boneWeight2.boneIndex2] += boneWeight2.weight2;
				}
				if (boneWeight2.boneIndex3 >= 0)
				{
					array[boneWeight2.boneIndex3] += boneWeight2.weight3;
				}
			}
		}
		if (value == null)
		{
			value = (_boneWeightOf[mesh] = new BoneWeightEntry());
		}
		value.Per = array;
		value.Time = realtimeSinceStartup;
		value.VertexCount = mesh.vertexCount;
		return array;
	}

	private static void Collect(ChaClothesComponent[] components, HashSet<SkinnedMeshRenderer> result)
	{
		if (components == null)
		{
			return;
		}
		foreach (ChaClothesComponent chaClothesComponent in components)
		{
			if (!(chaClothesComponent == null))
			{
				Add(chaClothesComponent.rendNormal01, result);
				Add(chaClothesComponent.rendNormal02, result);
				Add(chaClothesComponent.rendNormal03, result);
			}
		}
	}

	private static void Add(Renderer[] renderers, HashSet<SkinnedMeshRenderer> result)
	{
		if (renderers == null)
		{
			return;
		}
		for (int i = 0; i < renderers.Length; i++)
		{
			SkinnedMeshRenderer skinnedMeshRenderer = renderers[i] as SkinnedMeshRenderer;
			if (skinnedMeshRenderer != null && skinnedMeshRenderer.sharedMesh != null)
			{
				result.Add(skinnedMeshRenderer);
			}
		}
	}

	internal static bool IsRegionBone(string name, bool breast, bool left)
	{
		if (!name.EndsWith(left ? "_L" : "_R", StringComparison.Ordinal))
		{
			return false;
		}
		if (!breast)
		{
			return name.StartsWith("cf_s_siri", StringComparison.Ordinal);
		}
		if (!name.StartsWith("cf_s_bust", StringComparison.Ordinal) && !name.StartsWith("cf_s_bnip", StringComparison.Ordinal))
		{
			return name.StartsWith("cf_j_bnip", StringComparison.Ordinal);
		}
		return true;
	}

	internal static bool IsTipBone(string name, bool left)
	{
		return name == (left ? "cf_j_bnip02_L" : "cf_j_bnip02_R");
	}

	internal static bool IsLowerBodyBone(string name)
	{
		if (!name.StartsWith("cf_s_waist", StringComparison.Ordinal) && !name.StartsWith("cf_s_siri", StringComparison.Ordinal) && !name.StartsWith("cf_s_thigh", StringComparison.Ordinal) && !name.StartsWith("cf_s_kneeB", StringComparison.Ordinal) && !name.StartsWith("cf_d_kneeF", StringComparison.Ordinal) && !name.StartsWith("cf_s_leg01", StringComparison.Ordinal) && !name.EndsWith("_ana", StringComparison.Ordinal) && !(name == "cf_j_kokan"))
		{
			return name == "cf_s_spine01";
		}
		return true;
	}

	/// <summary>Skin bones of the belly's mesh region: the navel ring
	/// (cf_s_spine01) and the ring below it (cf_s_waist01). While the belly
	/// region is on, its lattice takes them from the lower-body lattices
	/// (SbSkin.LowerInput) and its garments from theirs (SbSkin.ExtraRegionBone).
	/// The pelvis ring (cf_s_waist02) stays with the lower body: the hips and
	/// the pubis.</summary>
	internal static bool IsBellyBone(string name)
	{
		return name == "cf_s_spine01" || name == "cf_s_waist01";
	}

	/// <summary>The belly as a segment of the lattice model: the thigh's
	/// model on the lower torso, one ring (both sides) from the ribs to the
	/// pelvis, held at both ends like a calf at its joints.</summary>
	internal const int BellySegment = 4;

	/// <summary>Whether a segment's bones come per side (_L / _R): the limbs
	/// do, the belly is one ring.</summary>
	internal static bool SegmentSided(int segment)
	{
		return segment != BellySegment;
	}

	/// <summary>Skin bones of a limb segment (1 calf, 2 upper arm,
	/// 3 forearm) or of the belly (BellySegment). Arms are taken per side.</summary>
	internal static bool IsSegmentBone(int segment, string name, string side)
	{
		switch (segment)
		{
		case 1:
			return name.StartsWith("cf_s_leg0", StringComparison.Ordinal);
		case 2:
			return name.StartsWith("cf_s_arm0", StringComparison.Ordinal) && name.EndsWith("_" + side, StringComparison.Ordinal);
		case 3:
			return name.StartsWith("cf_s_forearm0", StringComparison.Ordinal) && name.EndsWith("_" + side, StringComparison.Ordinal);
		case BellySegment:
			return IsBellyBone(name);
		default:
			return false;
		}
	}

	/// <summary>Start of the segment's axis.</summary>
	internal static string SegmentTopBone(int segment)
	{
		return segment switch
		{
			2 => "cf_s_arm01",
			3 => "cf_s_forearm01",
			BellySegment => "cf_s_spine02",
			_ => "cf_s_leg01",
		};
	}

	/// <summary>Bones that can mark the far end of the axis, best first.</summary>
	internal static string[] SegmentEndBones(int segment)
	{
		return segment switch
		{
			2 => new string[3] { "cf_s_forearm01", "cf_j_forearm01", "cf_s_elbo" },
			3 => new string[5] { "cf_s_wrist", "cf_d_wrist", "cf_j_hand", "cf_s_hand", "cf_d_hand" },
			BellySegment => new string[2] { "cf_s_waist02", "cf_j_waist02" },
			_ => new string[5] { "cf_s_leg03", "cf_j_leg03", "cf_s_foot01", "cf_j_foot", "cf_s_foot02" },
		};
	}

	/// <summary>Second bone of the segment, to extend the axis from when no end
	/// bone exists in the mesh.</summary>
	internal static string SegmentNextBone(int segment)
	{
		return segment switch
		{
			2 => "cf_s_arm02",
			3 => "cf_s_forearm02",
			BellySegment => "cf_s_waist01",
			_ => "cf_s_leg02",
		};
	}

	internal static string SegmentName(int segment)
	{
		return segment switch
		{
			2 => "Upper arms",
			3 => "Forearms",
			BellySegment => "Belly",
			_ => "Calves",
		};
	}

	/// <summary>A garment's bones on one arm part (segment 2 upper arm,
	/// 3 forearm) of one side - what makes a garment a sleeve, so the sleeve
	/// follows the arm's flesh. A sleeve has none of the butt's and thighs'
	/// garment bones (IsLowerClothBone), so the arm parts look for these.</summary>
	internal static bool IsArmClothBone(string name, bool left, int segment)
	{
		if (string.IsNullOrEmpty(name) || !name.EndsWith(left ? "_L" : "_R", StringComparison.Ordinal))
		{
			return false;
		}
		if (name.IndexOf("_elbo", StringComparison.OrdinalIgnoreCase) >= 0)
		{
			return true;
		}
		if (segment == 2)
		{
			return name.IndexOf("_arm", StringComparison.OrdinalIgnoreCase) >= 0;
		}
		return name.IndexOf("forearm", StringComparison.OrdinalIgnoreCase) >= 0 || name.IndexOf("_wrist", StringComparison.OrdinalIgnoreCase) >= 0;
	}

	/// <summary>The arm segment (2 upper arm, 3 forearm) a lower part's group
	/// key names ("Seg2_L"), or 0.</summary>
	internal static int ArmSegmentOf(string groupKey)
	{
		if (groupKey == null)
		{
			return 0;
		}
		if (groupKey.StartsWith("Seg2_", StringComparison.Ordinal))
		{
			return 2;
		}
		if (groupKey.StartsWith("Seg3_", StringComparison.Ordinal))
		{
			return 3;
		}
		return 0;
	}

	internal static string LowerHipBone(string side)
	{
		return "cf_s_thigh01" + (side.StartsWith("_") ? side : ("_" + side));
	}

	internal static string LowerKneeBone(string side)
	{
		return "cf_s_leg01" + (side.StartsWith("_") ? side : ("_" + side));
	}

	internal static bool IsLowerClothBone(string name, bool left)
	{
		if (name.StartsWith("cf_s_waist", StringComparison.Ordinal) || name == "cf_s_spine01" || name.EndsWith("_ana", StringComparison.Ordinal) || name == "cf_j_kokan")
		{
			return true;
		}
		if (!name.EndsWith(left ? "_L" : "_R", StringComparison.Ordinal))
		{
			return false;
		}
		if (!name.StartsWith("cf_s_thigh", StringComparison.Ordinal) && !name.StartsWith("cf_s_siri", StringComparison.Ordinal) && !name.StartsWith("cf_d_thigh", StringComparison.Ordinal))
		{
			return name.StartsWith("cf_d_siri", StringComparison.Ordinal);
		}
		return true;
	}

	internal static SbContactPart ContactPart(string name, out int side)
	{
		string text = name.ToLowerInvariant();
		side = (text.EndsWith("_l", StringComparison.Ordinal) ? 1 : (text.EndsWith("_r", StringComparison.Ordinal) ? (-1) : 0));
		if (text.IndexOf("hand", StringComparison.Ordinal) >= 0)
		{
			return SbContactPart.Hand;
		}
		if (text.IndexOf("arm", StringComparison.Ordinal) >= 0 || text.IndexOf("elbo", StringComparison.Ordinal) >= 0)
		{
			return SbContactPart.Arm;
		}
		if (text.IndexOf("legup", StringComparison.Ordinal) >= 0 || text.IndexOf("thigh", StringComparison.Ordinal) >= 0)
		{
			return SbContactPart.Thigh;
		}
		if (text.IndexOf("leglow", StringComparison.Ordinal) >= 0 || text.IndexOf("knee", StringComparison.Ordinal) >= 0 || text.IndexOf("leg", StringComparison.Ordinal) >= 0)
		{
			return SbContactPart.Calf;
		}
		if (text.IndexOf("foot", StringComparison.Ordinal) >= 0 || text.IndexOf("toe", StringComparison.Ordinal) >= 0)
		{
			return SbContactPart.Foot;
		}
		if (text.IndexOf("mune", StringComparison.Ordinal) >= 0 || text.IndexOf("bust", StringComparison.Ordinal) >= 0)
		{
			return SbContactPart.Breast;
		}
		if (text.IndexOf("siri", StringComparison.Ordinal) >= 0)
		{
			return SbContactPart.Butt;
		}
		if (text.IndexOf("kosi", StringComparison.Ordinal) >= 0 || text.IndexOf("waist", StringComparison.Ordinal) >= 0)
		{
			return SbContactPart.Pelvis;
		}
		if (text.IndexOf("spine", StringComparison.Ordinal) >= 0)
		{
			return SbContactPart.Torso;
		}
		if (text.IndexOf("face", StringComparison.Ordinal) >= 0 || text.IndexOf("head", StringComparison.Ordinal) >= 0 || text.IndexOf("neck", StringComparison.Ordinal) >= 0)
		{
			return SbContactPart.Head;
		}
		if (text.IndexOf("root", StringComparison.Ordinal) >= 0)
		{
			return SbContactPart.Floor;
		}
		return SbContactPart.Other;
	}

	internal static void ColliderShape(DynamicBoneCollider db, out Vector3 c0, out Vector3 c1, out float radius)
	{
		radius = db.m_Radius;
		float num = db.m_Height * 0.5f - db.m_Radius;
		c0 = (c1 = db.m_Center);
		if (!(num <= 0f))
		{
			switch (db.m_Direction)
			{
			case DynamicBoneCollider.Direction.X:
				c0.x -= num;
				c1.x += num;
				break;
			case DynamicBoneCollider.Direction.Y:
				c0.y -= num;
				c1.y += num;
				break;
			default:
				c0.z -= num;
				c1.z += num;
				break;
			}
		}
	}

	internal static string ContactForearmBone(string side)
	{
		return "_s_forearm01" + side;
	}

	internal static string ContactUpperArmBone(string side)
	{
		return "_s_arm01" + side;
	}

	internal static bool ContactIsForearm(string n)
	{
		return n.Contains("forearm");
	}

	internal static bool ContactIsUpperArm(string n)
	{
		if (!n.Contains("_s_arm0"))
		{
			return n.Contains("_d_arm0");
		}
		return true;
	}

	internal static bool ContactBonePart(string n, out SbContactPart part)
	{
		part = SbContactPart.Other;
		if (n.Contains("knee"))
		{
			part = SbContactPart.Thigh;
			return true;
		}
		if (n.Contains("_leg0") || n.Contains("_s_leg_") || n.Contains("_d_leg_"))
		{
			part = SbContactPart.Calf;
			return true;
		}
		return false;
	}
}
