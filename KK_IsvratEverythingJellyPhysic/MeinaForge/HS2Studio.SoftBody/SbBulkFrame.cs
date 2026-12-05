using UnityEngine;

namespace HS2Studio.SoftBody;

internal static class SbBulkFrame
{
	internal static bool Build(SbBulk bulk, SbBindContext bind)
	{
		if (bulk.DrivenBone == null || bulk.Anchor == null)
		{
			return false;
		}
		if (!bulk.HasBindMatrices)
		{
			SbMain.Log.LogInfo("[SoftBody] " + bulk.GroupKey + " bind matrix unresolved; not building bulk joint");
			return false;
		}
		Vector3 boneOriginBind = bulk.BoneOriginBind;
		Vector3 vector = ((!bulk.HasCenterVertex) ? (boneOriginBind - bulk.AnchorOriginBind) : (bulk.CenterVertexBind - boneOriginBind));
		if (vector.sqrMagnitude < 1E-12f)
		{
			vector = Vector3.forward;
		}
		vector.Normalize();
		Vector3 obj = ((bind != null && bind.UpAnatBind.sqrMagnitude > 1E-08f) ? bind.UpAnatBind.normalized : Vector3.up);
		Vector3 vector2 = obj - Vector3.Dot(obj, vector) * vector;
		if (vector2.sqrMagnitude < 1E-06f)
		{
			vector2 = Vector3.Cross(vector, Vector3.right);
		}
		vector2.Normalize();
		Vector3 normalized = Vector3.Cross(vector2, vector).normalized;
		Matrix4x4 bindToWorldRest = bulk.BindToWorldRest;
		Vector3 x = BindDirToWorld(bindToWorldRest, normalized);
		Vector3 y = BindDirToWorld(bindToWorldRest, vector2);
		Vector3 z = BindDirToWorld(bindToWorldRest, vector);
		Orthonormalize(ref x, ref y, ref z);
		float num = 0f;
		bool flag = bind?.HasForward ?? false;
		if (flag)
		{
			Vector3 rhs = BindDirToWorld(bindToWorldRest, bind.ForwardAnatBind);
			num = Vector3.Dot(z, rhs);
			bulk.AnatZSign = ((num >= 0f) ? 1f : (-1f));
		}
		else
		{
			bulk.AnatZSign = (bulk.IsMune ? 1f : (-1f));
		}
		Vector3 x2 = WorldDirToBoneLocal(bulk.DrivenBone, x);
		Vector3 y2 = WorldDirToBoneLocal(bulk.DrivenBone, y);
		Vector3 z2 = WorldDirToBoneLocal(bulk.DrivenBone, z);
		Orthonormalize(ref x2, ref y2, ref z2);
		bulk.MorphAxisXLocal = x2;
		bulk.MorphAxisYLocal = y2;
		bulk.MorphAxisZLocal = z2;
		bulk.Built = true;
		SbMain.LogDetail("[SoftBody] " + bulk.GroupKey + " region basis built: driven=" + bulk.DrivenBone.name + " anchor=" + bulk.Anchor.name + " bindMatrix=" + bulk.BindMatrixSource + " AnatZSign=" + ((bulk.AnatZSign > 0f) ? "+" : "-") + (flag ? ("(dot=" + num.ToString("F3") + ")") : "(trunk forward unavailable; default)"));
		return true;
	}

	internal static Vector3 BindDirToWorld(Matrix4x4 bindToWorldRest, Vector3 dirBind)
	{
		Vector3 vector = bindToWorldRest.MultiplyVector(dirBind);
		if (!(vector.sqrMagnitude > 1E-12f))
		{
			return Vector3.forward;
		}
		return vector.normalized;
	}

	internal static Vector3 WorldDirToBoneLocal(Transform bone, Vector3 dirWorld)
	{
		if (bone == null)
		{
			if (!(dirWorld.sqrMagnitude > 1E-12f))
			{
				return Vector3.forward;
			}
			return dirWorld.normalized;
		}
		Vector3 vector = Quaternion.Inverse(bone.rotation) * dirWorld;
		if (!(vector.sqrMagnitude > 1E-12f))
		{
			return Vector3.forward;
		}
		return vector.normalized;
	}

	internal static void Orthonormalize(ref Vector3 x, ref Vector3 y, ref Vector3 z)
	{
		z = ((z.sqrMagnitude > 1E-12f) ? z.normalized : Vector3.forward);
		y -= Vector3.Dot(y, z) * z;
		if (y.sqrMagnitude < 1E-10f)
		{
			y = Vector3.Cross(z, Vector3.right);
			if (y.sqrMagnitude < 1E-10f)
			{
				y = Vector3.Cross(z, Vector3.up);
			}
		}
		y.Normalize();
		x = Vector3.Cross(y, z);
		x = ((x.sqrMagnitude > 1E-12f) ? x.normalized : Vector3.right);
	}

	internal static bool TryResolveBindToBoneLocal(Transform bone, SbOriginalMeshData orig, int repBoneIdx, out Matrix4x4 bindToBoneLocal, out string how)
	{
		bindToBoneLocal = Matrix4x4.identity;
		how = "?";
		if (bone == null || orig == null || orig.Bones == null || orig.Bindposes == null)
		{
			return false;
		}
		for (int i = 0; i < orig.Bones.Length && i < orig.Bindposes.Length; i++)
		{
			if (!(orig.Bones[i] != bone))
			{
				bindToBoneLocal = orig.Bindposes[i];
				how = "bindpose(" + bone.name + ")";
				return true;
			}
		}
		if (repBoneIdx >= 0 && repBoneIdx < orig.Bones.Length && repBoneIdx < orig.Bindposes.Length && orig.Bones[repBoneIdx] != null)
		{
			Matrix4x4 matrix4x = orig.Bones[repBoneIdx].localToWorldMatrix * orig.Bindposes[repBoneIdx];
			bindToBoneLocal = bone.worldToLocalMatrix * matrix4x;
			how = "via skin matrix of representative bone " + orig.Bones[repBoneIdx].name + " (" + bone.name + " is not in the SMR bone array)";
			return true;
		}
		return false;
	}

	internal static Vector3 BoneOriginInBind(Matrix4x4 bindToBoneLocal)
	{
		return bindToBoneLocal.inverse.MultiplyPoint3x4(Vector3.zero);
	}

	internal static void RestoreDrivenBonesToRestLocal(SbBulk bulk)
	{
		if (bulk == null || bulk.AllBones == null || bulk.RestBoneLocalPos == null || bulk.RestBoneLocalRot == null)
		{
			return;
		}
		int num = Mathf.Min(bulk.AllBones.Length, Mathf.Min(bulk.RestBoneLocalPos.Length, bulk.RestBoneLocalRot.Length));
		for (int i = 0; i < num; i++)
		{
			Transform transform = bulk.AllBones[i];
			if (!(transform == null))
			{
				transform.localPosition = bulk.RestBoneLocalPos[i];
				transform.localRotation = bulk.RestBoneLocalRot[i];
			}
		}
	}

	internal static void Suspend(SbBulk bulk, out Vector3 savedAnchorPos, out Quaternion savedAnchorRot, out Vector3[] savedPos, out Quaternion[] savedRot)
	{
		savedAnchorPos = Vector3.zero;
		savedAnchorRot = Quaternion.identity;
		int num = ((bulk.AllBones != null) ? bulk.AllBones.Length : 0);
		savedPos = new Vector3[num];
		savedRot = new Quaternion[num];
		bulk.Suspended = true;
		if (bulk.Anchor != null)
		{
			savedAnchorPos = bulk.Anchor.localPosition;
			savedAnchorRot = bulk.Anchor.localRotation;
			bulk.Anchor.localPosition = bulk.RestAnchorLocalPos;
			bulk.Anchor.localRotation = bulk.RestAnchorLocalRot;
		}
		for (int i = 0; i < num; i++)
		{
			Transform transform = bulk.AllBones[i];
			if (!(transform == null))
			{
				savedPos[i] = transform.localPosition;
				savedRot[i] = transform.localRotation;
				transform.localPosition = bulk.RestBoneLocalPos[i];
				transform.localRotation = bulk.RestBoneLocalRot[i];
			}
		}
	}

	internal static void Resume(SbBulk bulk, Vector3 savedAnchorPos, Quaternion savedAnchorRot, Vector3[] savedPos, Quaternion[] savedRot)
	{
		if (bulk.Anchor != null)
		{
			bulk.Anchor.localPosition = savedAnchorPos;
			bulk.Anchor.localRotation = savedAnchorRot;
		}
		int num = ((bulk.AllBones != null) ? bulk.AllBones.Length : 0);
		for (int i = 0; i < num && i < savedPos.Length; i++)
		{
			Transform transform = bulk.AllBones[i];
			if (!(transform == null))
			{
				transform.localPosition = savedPos[i];
				transform.localRotation = savedRot[i];
			}
		}
		bulk.Suspended = false;
	}
}
