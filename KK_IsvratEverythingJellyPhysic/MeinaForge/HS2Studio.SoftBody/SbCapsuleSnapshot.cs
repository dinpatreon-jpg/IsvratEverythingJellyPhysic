using System;
using System.Collections.Generic;
using UnityEngine;

namespace HS2Studio.SoftBody;

internal sealed class SbCapsuleSnapshot
{
	internal int Count;

	internal Vector3[] P0 = new Vector3[0];

	internal Vector3[] P1 = new Vector3[0];

	internal float[] Radius = new float[0];

	internal Vector3[] V0 = new Vector3[0];

	internal Vector3[] V1 = new Vector3[0];

	internal Vector3[] Lo = new Vector3[0];

	internal Vector3[] Hi = new Vector3[0];

	internal bool[] IsHand = new bool[0];

	internal int[] Mask = new int[0];

	internal int[] Half = new int[0];

	internal readonly SbSurfaceSnapshot Surfaces = new SbSurfaceSnapshot();

	private Collider[] _src = new Collider[0];

	private readonly List<SbContactSurfaceRig.Frame> frameCopies = new List<SbContactSurfaceRig.Frame>();

	private Vector3[] _prevP0 = new Vector3[0];

	private Vector3[] _prevP1 = new Vector3[0];

	private void Ensure(int n)
	{
		if (P0.Length < n)
		{
			int newSize = Mathf.Max(n, P0.Length * 2 + 8);
			Array.Resize(ref P0, newSize);
			Array.Resize(ref P1, newSize);
			Array.Resize(ref Radius, newSize);
			Array.Resize(ref V0, newSize);
			Array.Resize(ref V1, newSize);
			Array.Resize(ref Lo, newSize);
			Array.Resize(ref Hi, newSize);
			Array.Resize(ref IsHand, newSize);
			Array.Resize(ref Mask, newSize);
			Array.Resize(ref Half, newSize);
			Array.Resize(ref _src, newSize);
			Array.Resize(ref _prevP0, newSize);
			Array.Resize(ref _prevP1, newSize);
		}
	}

	internal void CopyFrom(SbCapsuleSnapshot src)
	{
		if (src == null)
		{
			Count = 0;
			return;
		}
		int count = src.Count;
		Ensure(Mathf.Max(1, count));
		Array.Copy(src.P0, P0, count);
		Array.Copy(src.P1, P1, count);
		Array.Copy(src.Radius, Radius, count);
		Array.Copy(src.V0, V0, count);
		Array.Copy(src.V1, V1, count);
		Array.Copy(src.Lo, Lo, count);
		Array.Copy(src.Hi, Hi, count);
		Array.Copy(src.IsHand, IsHand, count);
		Array.Copy(src.Mask, Mask, count);
		Array.Copy(src.Half, Half, count);
		// The job reads its own copy of each surface frame: a rig's frames
		// are a ring of three written in place, and a job may still run
		// three frames on (FrameRateFirst) while other characters capture.
		Surfaces.Begin();
		for (int i = 0; i < src.Surfaces.Frames.Count; i++)
		{
			if (frameCopies.Count <= i)
			{
				frameCopies.Add(new SbContactSurfaceRig.Frame());
			}
			SbContactSurfaceRig.Frame copy = frameCopies[i];
			copy.CopyFrom(src.Surfaces.Frames[i]);
			Surfaces.Add(copy, src.Surfaces.Own[i]);
		}
		Surfaces.Objects = src.Surfaces.Objects;
		Surfaces.Receiver = src.Surfaces.Receiver;
		Count = count;
	}

	internal void Begin()
	{
		Count = 0;
	}

	internal void Add(Vector3 p0, Vector3 p1, float r, Vector3 v0, Vector3 v1, int mask, int half, bool hand)
	{
		Ensure(Count + 1);
		int num = Count++;
		P0[num] = p0;
		P1[num] = p1;
		Radius[num] = r;
		V0[num] = v0;
		V1[num] = v1;
		Mask[num] = mask;
		Half[num] = half;
		IsHand[num] = hand;
		_src[num] = null;
		Lo[num] = new Vector3(Mathf.Min(p0.x, p1.x) - r, Mathf.Min(p0.y, p1.y) - r, Mathf.Min(p0.z, p1.z) - r);
		Hi[num] = new Vector3(Mathf.Max(p0.x, p1.x) + r, Mathf.Max(p0.y, p1.y) + r, Mathf.Max(p0.z, p1.z) + r);
	}
}
