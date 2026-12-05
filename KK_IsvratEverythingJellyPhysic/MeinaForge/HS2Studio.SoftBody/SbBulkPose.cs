using UnityEngine;

namespace HS2Studio.SoftBody;

internal struct SbBulkPose
{
	internal bool Valid;

	internal Vector3 Origin;

	internal Vector3 BonePosition;

	internal Quaternion Rotation;

	internal Quaternion BoneRotation;

	internal Vector3 Gravity;

	internal Vector3 NativeGravity;

	internal Vector3 PhysicsGravity;

	internal Vector3 ShapeTipEdit;

	internal int OwnerChanges;
}
