using KK_BellyThighPhysics;

namespace MeinaForge;

/// <summary>The bone engine's side of the window: the controller of the
/// character on screen.</summary>
internal static class JellyUI
{
	internal static bool EngineReady => BellyThighPhysicsPlugin.Instance != null && BellyThighPhysicsPlugin.Groups != null;

	internal static BellyThighPhysicsController CtrlOf(MfTarget target)
	{
		if (!EngineReady || target == null || target.Kind != MfTargetKind.Character || target.Character == null)
		{
			return null;
		}
		BellyThighPhysicsController c = target.Character.GetComponent<BellyThighPhysicsController>();
		if (c != null)
		{
			BellyThighPhysicsPlugin.SelectedChar = c;
		}
		return c;
	}
}
