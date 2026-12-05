using UnityEngine;

namespace HS2Studio.SoftBody;

internal static class SbTissue
{
	internal static void Bake(SbBulk bulk, SbShell shell, Vector3[] skin, float dt)
	{
		if (shell != null && shell.MorphD != null && skin != null && SbRegions.Volume(bulk.RegionId) && bulk.Pose.Valid)
		{
			SbVolume.Prepare(bulk, shell, skin, dt);
		}
	}
}
