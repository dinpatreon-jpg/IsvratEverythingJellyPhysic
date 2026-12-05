using UnityEngine;

namespace HS2Studio.SoftBody;

internal sealed class SbSoftMesh
{
	internal SbBulk Bulk;

	internal bool IsMune;

	internal bool IsLeft;

	internal SbShell Shell;

	internal bool Active = true;

	internal bool PendingReset;

	internal static void SetActive(SbSoftMesh mesh, bool on)
	{
		if (mesh == null)
		{
			return;
		}
		mesh.Active = on;
		if (!on && mesh.Shell != null)
		{
			SbShell shell = mesh.Shell;
			for (int i = 0; i < shell.Count; i++)
			{
				shell.Disp[i] = Vector3.zero;
			}
			shell.Initialized = false;
			shell.NeedsReset = true;
		}
	}
}
