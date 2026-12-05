using System.Collections.Generic;
using UnityEngine;

namespace HS2Studio.SoftBody;

internal sealed class SbSkinPipe
{
	internal volatile bool Ready;

	internal bool InFlight;

	internal SbSkinApplier Body;

	internal SbOriginalMeshData BodyOrig;

	internal bool Par;

	internal bool DoTangents;

	internal bool BodyWritten;

	internal bool Applied;

	internal SbSkinRegion[] Regions = new SbSkinRegion[8];

	internal int RegionCount;

	internal float TransferMs;

	internal float NormalsMs;

	internal float ClothMs;

	internal bool FrameJob;

	internal bool ClothSkinned;

	internal bool BodyNormalsSnapped;

	internal float SkinMs;

	internal readonly List<SbSkinApplier> ClothAppliers = new List<SbSkinApplier>();

	internal readonly List<SkinnedMeshRenderer> ClothSmrs = new List<SkinnedMeshRenderer>();

	internal readonly List<SbOriginalMeshData> ClothOrigs = new List<SbOriginalMeshData>();

	internal readonly List<SbSkinRegion> ClothRegions = new List<SbSkinRegion>();

	internal readonly List<SbOriginalMeshData> ClothRegionOrigs = new List<SbOriginalMeshData>();

	internal bool[] ClothPar = new bool[8];

	internal float[] ClothGarmentMs = new float[8];

	internal bool ClothParWorkers;

	internal bool ClothNormals;

	internal bool ClothActive;

	internal void ClearCloth()
	{
		ClothAppliers.Clear();
		ClothSmrs.Clear();
		ClothOrigs.Clear();
		ClothRegions.Clear();
		ClothRegionOrigs.Clear();
		ClothActive = false;
		ClothSkinned = false;
	}
}
