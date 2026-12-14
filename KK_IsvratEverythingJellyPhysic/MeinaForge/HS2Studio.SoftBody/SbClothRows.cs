using UnityEngine;

namespace HS2Studio.SoftBody;

internal sealed class SbClothRows
{
	internal SbSkinApplier Body;

	internal int[] V2L;

	internal int Signature;

	internal int DispLength;

	internal int RegionCount;

	internal int[] NbrStart;

	internal int[] NbrLocal;

	internal float[] NbrW;

	internal int[] NodeStart;

	internal int[] NodeLocal;

	internal float[] NodeW;

	internal int[] AnchorRegion;

	internal int[] AnchorLocal;

	internal Vector3[][] Caches;

	internal volatile bool AnyPush;

	internal bool[] Pushes;

	/// <summary>Each row's body field (ClothRowsField) and what takes it to
	/// the skin the row is bound to (ClothBoundDelta), made once a frame by
	/// the garment field stage (SbSkin.RunClothField) for the push-out and
	/// the follow.</summary>
	internal Vector3[] Field;

	internal Vector3[] Delta;

	/// <summary>The body areas each row reads, one bit per area
	/// (SbSkinApplier.ClothAreaOf).</summary>
	internal ulong[] Areas;

	/// <summary>The area table Areas was made from.</summary>
	internal byte[] AreasOf;

	/// <summary>Field and Delta hold this frame's values.</summary>
	internal bool Ready;

	/// <summary>Field and Delta hold the values of the stage run LastRun, so
	/// a row whose areas did not change since may keep them.</summary>
	internal bool Primed;

	internal int LastRun;

	/// <summary>Delta was made with the contact on.</summary>
	internal bool DeltaOn;
}
