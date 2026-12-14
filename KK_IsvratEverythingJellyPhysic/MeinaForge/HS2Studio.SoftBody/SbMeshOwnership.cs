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

	// A third party putting the shared mesh back: our working copy goes
	// on again, a few times in a window; past that the renderer is left
	// alone for a while (YieldUntil) - nothing is written meanwhile.
	internal float RevertWindowStart = -1f;

	internal int RevertCount;

	internal float YieldUntil = -1f;

	internal float LastYieldLogTime = -999f;

	// Whether another renderer draws the mesh written in place (checked
	// now and then, it walks every renderer).
	internal Mesh OthersCheckedMesh;

	internal float OthersCheckedTime = -999f;

	internal bool OthersDrawIt;

	internal int[] AffectedVerts;

	// A third party's copy of the working mesh taken as the original
	// (SbSoft.TakeShapeCopy): how many times, and whether the physics'
	// shape of the body is still to be blended anew (SbSoft.Reblend).
	internal int ShapesTaken;

	internal bool ShapesDirty;

	// A garment: ShapesTaken at the last check (SbSoft.TakeSettledEdit).
	internal int EditSeen = -1;

	internal int RefinedN0;

	internal Vector3[] RefinedRestV;

	internal Vector3[] RefinedRestN;

	internal Vector4[] RefinedRestT;

	internal ulong RefinedTriHash;

	internal int RefinedSubs;

	internal ulong RefinedParkHash;
}
