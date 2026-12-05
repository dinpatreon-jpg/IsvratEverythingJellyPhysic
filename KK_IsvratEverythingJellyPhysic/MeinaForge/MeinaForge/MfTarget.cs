namespace MeinaForge;

/// <summary>What the window shows: the character selected in the Workspace.</summary>
internal sealed class MfTarget
{
	internal MfTargetKind Kind;

	internal ChaControl Character;

	internal string Name = "";
}

internal enum MfTargetKind
{
	None,
	Character
}
