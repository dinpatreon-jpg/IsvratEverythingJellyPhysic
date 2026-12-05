using UnityEngine;

namespace HS2Studio.SoftBody;

internal sealed class SbShell
{
	internal SbSkinRegion Region;

	internal SbSoftMesh Mesh;

	internal bool IsMune;

	internal SbVolume Volume;

	internal bool VolumeActive;

	internal string GroupKey = "?";

	internal int Count;

	internal float[] Pd;

	internal float[] PTheta;

	internal int[] PRing;

	internal float[] PRNorm;

	internal Vector3[] PBindPos;

	internal int[] B0;

	internal int[] B1;

	internal int[] B2;

	internal float[] W0;

	internal float[] W1;

	internal float[] W2;

	internal int[] VtxP0;

	internal int[] VtxP1;

	internal int[] VtxP2;

	internal float[] VtxW0;

	internal float[] VtxW1;

	internal float[] VtxW2;

	internal bool[] VtxRescued;

	internal float BindToWorldScale = 1f;

	internal int BoundVertexCount;

	internal int[] EdgeA;

	internal int[] EdgeB;

	internal int[] NbrStart;

	internal int[] NbrList;

	internal int[] ShellTri;

	internal int EdgeCount;

	internal int TriCount;

	internal Vector3[] X;

	internal Vector3[] Vel;

	internal Vector3[] T;

	internal Vector3[] TPrev;

	internal Vector3[] NT;

	internal Vector3[] Disp;

	internal float[] PArea;

	internal Vector3[] MorphD;

	internal bool MorphActive;

	internal bool[] PActive;

	internal bool[] PActiveScratch;

	internal bool AnyActive = true;

	internal bool ContactShown;

	internal bool Initialized;

	internal bool NeedsReset = true;

	internal bool SolvedThisFrame;

	internal bool TargetsReady;

	internal float MaxGeodesicBind;

	internal float SpacingBind;

	internal float SpacingMmUsed;

	internal int RingCount;

	internal int LastSubsteps;

	internal float LastSubstepDtMs;

	internal float MaxDevMm;

	internal int ContactCountLast;

	internal int ResetCountInWindow;

	internal float SolveMsInWindow;

	internal int SolveFramesInWindow;

	internal string BuildDiagText = "";

	internal float TmTargetMs;

	internal float TmTotalMs;

	internal float WinTargetMs;

	internal float WinTotalMs;

	internal int WinFrames;

	internal void ClearStageTimes()
	{
		TmTargetMs = (TmTotalMs = 0f);
	}

	internal void AccumulateStageWindow()
	{
		WinTargetMs += TmTargetMs;
		WinTotalMs += TmTotalMs;
		WinFrames++;
	}

	internal void ResetStageWindow()
	{
		WinTargetMs = (WinTotalMs = 0f);
		WinFrames = 0;
	}
}
