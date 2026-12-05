using UnityEngine;

namespace HS2Studio.SoftBody;

internal sealed class SbMeshOwnership
{
	internal Mesh OwnCopy;

	internal bool ForceInPlace;

	internal float ForeignWindowStartUnscaled = -1f;

	internal int ForeignCountInWindow;

	internal float LastForeignSuppressLogTime = -999f;

	internal Mesh AdoptedForeignMesh;

	internal int[] AffectedVerts;

	internal int RefinedN0;

	internal Vector3[] RefinedRestV;

	internal Vector3[] RefinedRestN;

	internal Vector4[] RefinedRestT;

	internal ulong RefinedTriHash;

	internal int RefinedSubs;

	internal ulong RefinedParkHash;
}
