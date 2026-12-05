using System.Collections.Generic;
using UnityEngine;

namespace HS2Studio.SoftBody;

internal sealed class SbFineContain
{
	internal SbRefine Rf;

	internal int[] Rep;

	internal int[] Roots;

	internal int[] Under;

	internal Vector3[] B;

	internal Vector3[] S;

	internal Vector3[] W;

	internal Vector3[] Dl;

	internal Vector3[] C;

	internal Vector3[] P;

	internal Vector3[] Pull;

	internal Vector3[] BufA;

	internal Vector3[] BufB;

	internal Matrix4x4[] M;

	internal BoneWeight[] Bw;

	internal bool[] Ok;

	internal bool Active;

	internal bool UseA;

	internal bool[] Hold;

	internal float[] E;

	internal int[] Lv;

	internal readonly Dictionary<SbSkinRegion, SbFineCur> Cur = new Dictionary<SbSkinRegion, SbFineCur>();

	internal int Frame;

	internal int[] By;

	internal int[] Redo;

	internal int[] Marked;

	internal int MarkedN;
}
