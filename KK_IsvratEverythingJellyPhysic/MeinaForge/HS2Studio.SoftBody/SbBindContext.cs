using UnityEngine;

namespace HS2Studio.SoftBody;

internal sealed class SbBindContext
{
	internal Vector3 UpAnatBind = Vector3.up;

	internal Vector3 RightAnatBind = Vector3.right;

	internal Vector3 ForwardAnatBind = Vector3.forward;

	internal bool HasUp;

	internal bool HasForward;

	internal string Debug = "";
}
