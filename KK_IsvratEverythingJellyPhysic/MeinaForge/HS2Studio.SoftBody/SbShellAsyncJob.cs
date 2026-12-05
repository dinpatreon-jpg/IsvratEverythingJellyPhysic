using System;
using MeinaForge.Compatibility;

namespace HS2Studio.SoftBody;

internal sealed class SbShellAsyncJob
{
	internal SbSkinRegion[] Regions = new SbSkinRegion[8];

	internal int Count;

	/// <summary>Release 1.0: the regions that may be solved in parallel (cage
	/// volumes: breast volumes, leg and arm lattices), and the shared counter
	/// the lane and its helpers take the next one from.</summary>
	internal int[] ParIdx = new int[8];

	internal bool[] IsPar = new bool[8];

	internal int ParCount;

	internal int NextPar;

	internal SbCapsuleSnapshot Caps;

	internal float Dt;

	internal readonly LegacySignal Done = new LegacySignal(initial: true, 0);

	internal volatile bool Pending;

	internal Exception Error;

	internal float SolveMs;

	internal Action<SbShellAsyncJob> AfterSolve;

	internal SbChara Owner;

	internal Action<SbShellAsyncJob> BeforeSolve;

	internal SbRegionPrepare PrepareRegion;

	internal float QueueMs;

	internal float BeforeMs;

	internal float SolvePhaseMs;

	internal float AfterMs;

	internal long DispatchTicks;

	internal bool IsDone => Done.IsSet;
}
