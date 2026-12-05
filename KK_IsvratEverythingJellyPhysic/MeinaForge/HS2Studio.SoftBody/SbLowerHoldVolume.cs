using System;
using UnityEngine;

namespace HS2Studio.SoftBody;

internal sealed class SbLowerHoldVolume : SbVolume
{
	internal override bool SolvesAhead => true;

	internal override bool Trivial => true;

	internal SbLowerHoldVolume()
	{
		SurfaceCoverage = true;
	}

	protected override bool PrepareOwn(SbBulk bulk, SbShell sh, Vector3[] skinPos, float dt, bool created)
	{
		if (created)
		{
			Frame = new SbTissueField
			{
				Volume = this,
				Units = SbUnits.U,
				Flow = new SbTissueFlow
				{
					Depth = 0.1,
					Rounded = true
				}
			};
			sh.Volume = this;
		}
		Frame.Origin = bulk.Pose.BonePosition;
		Frame.Volume = this;
		bulk.Tissue.Field = Frame;
		bulk.Tissue.Ready = true;
		Array.Clear(sh.MorphD, 0, sh.Count);
		sh.MorphActive = false;
		return true;
	}

	protected override bool SolveOwn(SbCapsuleSnapshot caps, float dt)
	{
		SbShell sbShell = shell;
		for (int i = 0; i < sbShell.Count; i++)
		{
			sbShell.MorphD[i] = (sbShell.Disp[i] = (sbShell.Vel[i] = Vector3.zero));
			sbShell.X[i] = (sbShell.TPrev[i] = sbShell.T[i]);
		}
		sbShell.MorphActive = true;
		sbShell.MaxDevMm = 0f;
		sbShell.ContactCountLast = 0;
		sbShell.Initialized = true;
		sbShell.NeedsReset = false;
		SolveMs = 0f;
		sbShell.TmTotalMs = 0f;
		return true;
	}

	internal override Vector3 DisplacementAtVertex(int id)
	{
		return Vector3.zero;
	}

	internal override float BlendAtVertex(int id)
	{
		return 0f;
	}
}
