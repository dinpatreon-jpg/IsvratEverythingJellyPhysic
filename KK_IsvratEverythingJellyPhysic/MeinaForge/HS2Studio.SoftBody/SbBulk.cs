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

	/// <summary>The game's own gravity (with Source's Force on top, as the
	/// game adds the two) and per-particle elasticity and stiffness of
	/// Source, for the rest shape and gravity: what it holds, or the game's
	/// values BreastPhysicsController keeps while it has its own in it
	/// (SbBreastPhysicsController.GameValues, every Apply).</summary>
	internal Vector3 GameGravity;

	internal float[] GameElasticity = new float[0];

	internal float[] GameStiffness = new float[0];

	/// <summary>A sum of what Source held at the last read (GameValues
	/// reads again only when it changes).</summary>
	internal float HeldKey;

	internal bool HeldKeyValid;

	/// <summary>BreastPhysicsController has its own values in Source.</summary>
	internal bool BpcOwn;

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
		Pose.Gravity = ((Source != null) ? (HeldKeyValid ? GameGravity : (Source.Gravity + Source.Force)) : Pose.PhysicsGravity);
		Pose.NativeGravity = authoredShape?.NativeGravity ?? Pose.Gravity;
		Pose.ShapeTipEdit = authoredShape?.TipEdit ?? Vector3.zero;
		Pose.OwnerChanges = authoredShape?.OwnerChanges ?? 0;
	}
}
