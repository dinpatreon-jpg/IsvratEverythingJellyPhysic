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
}
