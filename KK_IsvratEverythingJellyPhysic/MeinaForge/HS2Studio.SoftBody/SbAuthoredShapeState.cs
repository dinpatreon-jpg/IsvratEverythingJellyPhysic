using UnityEngine;

namespace HS2Studio.SoftBody;

internal sealed class SbAuthoredShapeState
{
	internal Vector3[] Position;

	internal Vector3[] SavedPosition;

	internal Vector3[] SavedPrevious;

	internal Vector3[] Rest;

	internal Vector3[] Offset;

	internal Matrix4x4[] Matrix;

	internal Matrix4x4[] Inverse;

	internal float[] Length;

	internal float ResidualMm;

	internal float ParameterKey = float.NaN;

	internal Vector3 ReferenceOrigin;

	internal Quaternion ReferenceRotation;

	internal Vector3 NativeGravity;

	internal Vector3 TipEdit;

	internal float OutwardSign;

	internal bool GameOwned;

	internal int OwnerChanges;
}
