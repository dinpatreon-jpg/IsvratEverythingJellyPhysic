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

	internal bool Update(float invDt)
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
		bool flag = hasLast && invDt > 0f && (time - lastT) * invDt < 1.5f;
		V0 = (flag ? ((p - P0) * invDt) : Vector3.zero);
		V1 = (flag ? ((p2 - P1) * invDt) : Vector3.zero);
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
