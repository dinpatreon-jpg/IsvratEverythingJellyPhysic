using System;
using UnityEngine;

namespace HS2Studio.SoftBody;

internal sealed class SbContactFineShown
{
	internal readonly Vector3[] OrigBind;

	internal readonly Vector3[] NewBind;

	internal readonly bool[] OrigOn;

	internal int N0;

	internal int N;

	internal bool Any;

	internal SbContactFineShown(int locals, int n0, int n)
	{
		OrigBind = new Vector3[locals];
		OrigOn = new bool[locals];
		NewBind = new Vector3[Math.Max(0, n - n0)];
		N0 = n0;
		N = n;
	}
}
