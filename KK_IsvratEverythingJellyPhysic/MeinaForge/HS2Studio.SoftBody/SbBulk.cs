using UnityEngine;

namespace HS2Studio.SoftBody;

internal sealed class SbBulk
{
	internal DynamicBone_Ver02 Source;

	internal string GroupKey;

	internal bool IsMune;

	internal SbGroupSettings SettingsOverride;

	internal float AnatomicalLengthM;

	internal bool IsLeft;

	internal SbChara Owner;

	internal Transform Anchor;

	internal Transform DrivenBone;

	internal Transform[] AllBones;

	internal Vector3 MorphAxisXLocal = Vector3.right;

	internal Vector3 MorphAxisYLocal = Vector3.up;

	internal Vector3 MorphAxisZLocal = Vector3.forward;

	internal SbTissueState Tissue;

	internal SbAuthoredShapeState AuthoredShape;

	internal SbBulkPose Pose;

	internal bool HasBindMatrices;

	internal string BindMatrixSource = "?";

	internal Vector3 BoneOriginBind;

	internal Vector3 AnchorOriginBind;

	internal Matrix4x4 BindToWorldRest = Matrix4x4.identity;

	internal float AnatZSign = 1f;

	internal bool HandlersReady;

	internal Vector3 RestAnchorLocalPos;

	internal Quaternion RestAnchorLocalRot;

	internal Vector3[] RestBoneLocalPos;

	internal Quaternion[] RestBoneLocalRot;

	internal float LastTeleportLogTime = -999f;

	internal bool Built;

	internal bool Suspended;

	internal Vector3 CenterVertexBind;

	internal bool HasCenterVertex;

	internal SbSoftMesh SoftMesh;

	internal int RegionId
	{
		get
		{
			if (SettingsOverride == null)
			{
				return (!IsMune) ? 1 : 0;
			}
			return 2;
		}
	}

	internal SbGroupSettings Settings => SettingsOverride ?? Owner.GetGroupSettings(IsMune);

	internal void CapturePose()
	{
		Transform drivenBone = DrivenBone;
		if (drivenBone == null)
		{
			Pose.Valid = false;
			return;
		}
		Pose.Valid = true;
		Pose.BonePosition = drivenBone.position;
		Pose.BoneRotation = drivenBone.rotation;
		SbAuthoredShapeState authoredShape = AuthoredShape;
		Pose.Origin = authoredShape?.ReferenceOrigin ?? Pose.BonePosition;
		Pose.Rotation = authoredShape?.ReferenceRotation ?? Pose.BoneRotation;
		Pose.PhysicsGravity = Physics.gravity;
		Pose.Gravity = ((Source != null) ? Source.Gravity : Pose.PhysicsGravity);
		Pose.NativeGravity = authoredShape?.NativeGravity ?? Pose.Gravity;
		Pose.ShapeTipEdit = authoredShape?.TipEdit ?? Vector3.zero;
		Pose.OwnerChanges = authoredShape?.OwnerChanges ?? 0;
	}
}
