using UnityEngine;

namespace HS2Studio.SoftBody;

internal sealed class SbAnchorSnapshot
{
	internal Vector3 PrevPos;

	internal Vector3 CurrPos;

	internal Quaternion PrevRot;

	internal Quaternion CurrRot;

	internal bool Init;

	internal int StepsExpected = 1;

	internal int LastCaptureFrame = -1;

	internal bool TeleportPending;

	internal float TeleportSpeedMps;

	internal float TeleportAngSpeedDps;

	/// <summary>Game time the anchor has stood exactly still since it last
	/// moved (SbRig.CaptureAnchorSnapshot).</summary>
	internal float HeldSec;
}
