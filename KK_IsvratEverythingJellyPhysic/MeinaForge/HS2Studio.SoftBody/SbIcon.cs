using MeinaForge;
using UnityEngine;

namespace HS2Studio.SoftBody;

/// <summary>The mesh engine's icon: the plugin's own drop (MfIcon).</summary>
internal static class SbIcon
{
	internal static Texture2D CreateLogo()
	{
		return MfIcon.Mark(64);
	}
}
