using UnityEngine;

namespace HS2Studio.SoftBody;

internal sealed class SbContactSource
{
	internal SbContactPart Part;

	internal int Side;

	internal DynamicBoneCollider Db;

	internal Vector3 P0;

	internal Vector3 P1;

	internal Vector3 V0;

	internal Vector3 V1;

	internal float R;

	internal bool Ok;

	private int frame = -1;

	private bool hasLast;

	private float lastT;

	/// <summary>This frame's capsule, once a frame whoever asks; its speed is
	/// the move since the last update by the game time between them.</summary>
	internal bool Update()
	{
		int frameCount = Time.frameCount;
		if (frame == frameCount)
		{
			return Ok;
		}
		frame = frameCount;
		Ok = World(out var p, out var p2, out var r);
		if (!Ok)
		{
			hasLast = false;
			return false;
		}
		float time = Time.time;
		float span = time - lastT;
		bool flag = hasLast && span > 1E-06f && span <= SbClock.Longest;
		float inv = (flag ? (1f / span) : 0f);
		V0 = (flag ? ((p - P0) * inv) : Vector3.zero);
		V1 = (flag ? ((p2 - P1) * inv) : Vector3.zero);
		P0 = p;
		P1 = p2;
		R = r;
		hasLast = true;
		lastT = time;
		return true;
	}

	private bool World(out Vector3 p0, out Vector3 p1, out float r)
	{
		p0 = (p1 = Vector3.zero);
		r = 0f;
		if (Db == null)
		{
			return false;
		}
		Transform transform = Db.transform;
		if (transform == null || !Db.enabled || !Db.gameObject.activeInHierarchy)
		{
			return false;
		}
		SbGame.ColliderShape(Db, out var c, out var c2, out r);
		r *= Mathf.Abs(transform.lossyScale.x);
		p0 = transform.TransformPoint(c);
		p1 = transform.TransformPoint(c2);
		return r > 1E-06f;
	}
}
