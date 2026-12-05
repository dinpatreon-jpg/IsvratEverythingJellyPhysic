using UnityEngine;

namespace HS2Studio.SoftBody;

internal sealed class SbTissueState
{
	internal bool Ready;

	internal Vector3 PreviousPoint;

	internal Quaternion PreviousRotation;

	internal Vector3 Displacement;

	internal Vector3 Velocity;

	internal SbTissueField Field;

	internal float Frequency;

	internal float PeakMm;

	internal int CageRefusals;

	internal string CageNote;
}
