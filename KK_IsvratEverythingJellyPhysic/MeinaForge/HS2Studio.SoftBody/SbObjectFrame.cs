using System;

namespace HS2Studio.SoftBody;

internal sealed class SbObjectFrame
{
	internal sealed class Item
	{
		internal SbObjectMesh Mesh;

		internal SbSurfaceBody Body;

		internal float[] M = new float[12];

		internal float[] Mp = new float[12];

		internal float InvDt;

		internal SbV3 Lo;

		internal SbV3 Hi;

		internal int Owner;

		internal bool OwnOk;

		internal int Id;
	}

	internal int Count;

	internal Item[] Items = new Item[8];

	internal Item Next()
	{
		if (Count == Items.Length)
		{
			Array.Resize(ref Items, Count * 2);
		}
		Item result = Items[Count] ?? (Items[Count] = new Item());
		Count++;
		return result;
	}
}
