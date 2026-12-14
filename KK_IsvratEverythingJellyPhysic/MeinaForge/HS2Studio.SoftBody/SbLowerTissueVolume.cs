using System;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;

namespace HS2Studio.SoftBody;

internal sealed class SbLowerTissueVolume : SbVolume
{
	private SbLowerTissue tissue;

	private SbSkinRegion region;

	private SbOriginalMeshData orig;

	private int[] bones;

	private float[] skin;

	private Vector3[] world;

	/// <summary>The skin displacement as the lattice and the bend lay it,
	/// before the contact imprint - what the next frame's push is measured
	/// on (the bend keeps in front of the body: SbLowerTissue.DentOf).</summary>
	private Vector3[] rawWorld;

	/// <summary>The touching bodies' own surfaces near this zone's skin - the
	/// hands, the arms, another character - as the breasts take them: with
	/// them captured the skin lies on the body itself, not on its bone
	/// capsules, so a palm dents as a palm.</summary>
	private SbSurfaceSet surface;

	private SbV3[] surfPts;

	private int[] surfHint;

	/// <summary>How deep a body held each skin vertex inside it last frame
	/// (0: none; SbLowerTissue.ApplyContactSurface): looked for that deep and
	/// SbLowerTissue.SurfaceReachM more every 60th of a second, by the push
	/// and by the imprint.</summary>
	private float[] surfHeld;

	/// <summary>surfHeld holds depths from a surface contact (cleared once
	/// the surface is gone).</summary>
	private bool surfHeldUsed;

	/// <summary>The skin's outward normals in the world this frame (the bind
	/// normals turned by the skinning), for the facing test.</summary>
	private SbV3[] surfNrm;

	/// <summary>The surfaces are in use this frame (captured; a far hand
	/// leaves them empty, and empty they press nothing).</summary>
	private bool surfaceOn;

	/// <summary>The scene's objects' fill scratch (SbObjectFill).</summary>
	private SbObjectScratch objScratch;

	/// <summary>The skin before the contact imprint, this frame (world).</summary>
	private Vector3[] preImprint;

	/// <summary>The imprint as drawn (world, per skin vertex) and its speed:
	/// once a body leaves, the skin follows it back through the zone's jelly
	/// spring (SbMain.ImprintBackHz), not in one frame (ImprintToBind).</summary>
	private Vector3[] impBack;

	/// <summary>The way each skin vertex was last pressed (unit, world): past
	/// its rest on the other side its swing out is capped
	/// (SbLowerTissue.ImprintOverM).</summary>
	private Vector3[] impDir;

	/// <summary>The skin vertices ImprintEdges moved this frame.</summary>
	private bool[] impEdgeHit;

	/// <summary>Passes of ImprintEdges a frame.</summary>
	private const int ImprintEdgePasses = 4;

	/// <summary>How far past Bone guard's limit the imprint is kept as the
	/// dent (GuardImprint): 1.5 x the limit, where the guard draws it at 98 %
	/// of the limit anyway.</summary>
	private const float GuardKeep = 1.5f;

	private Vector3[] impBackV;

	/// <summary>An imprint is still on its way back.</summary>
	private bool impBackOn;

	/// <summary>Each skin vertex's way to the bone under it at rest (bind,
	/// mesh units): to the nearest point of the lattice's axis, the thigh
	/// bone or the spine (BoneGuard).</summary>
	private Vector3[] guardE;

	// The Debug log's contact line (SbRig, every 30 s): peaks since the last
	// line. Written by the solve, read on the main thread - a diagnostic.
	private int diagSoft;

	private int diagSurface;

	private int diagTouch;

	private int diagNodes;

	private int diagTris;

	private float diagDeep;

	private float diagBend;

	private float diagImprint;

	private int[] rowOf;

	private int settingsHash;

	internal float LastMaxMm;

	private float[] bindX;

	private float[] bindY;

	private float[] bindZ;

	private static readonly float unscale = 1f / SbSkin.LowerBindScale;

	internal override bool SolvesAhead => tissue != null;

	internal override bool Touched => tissue != null && (tissue.ContactNodes > 0 || tissue.BendActive || (tissue.Held && !tissue.Asleep));

	internal SbLowerTissueVolume()
	{
		SurfaceCoverage = true;
	}

	protected override bool PrepareOwn(SbBulk bulk, SbShell sh, Vector3[] skinPos, float dt, bool created)
	{
		SbTissueState sbTissueState = bulk.Tissue;
		if (created)
		{
			region = sh.Region;
			tissue = region.LowerTissue;
			orig = SbSoft.GetOriginal(region.Smr);
			world = new Vector3[region.VertIdx.Length];
			if (tissue != null && orig != null)
			{
				HashSet<int> hashSet = new HashSet<int>();
				for (int i = 0; i < tissue.NodeBones.Length; i++)
				{
					if (tissue.NodeBoneWeights[i] > 0f)
					{
						hashSet.Add(tissue.NodeBones[i]);
					}
				}
				bones = new int[hashSet.Count];
				hashSet.CopyTo(bones);
				skin = new float[orig.Bones.Length * 12];
				int num = 0;
				int[] skinVertex = tissue.SkinVertex;
				foreach (int val in skinVertex)
				{
					num = Math.Max(num, val);
				}
				rowOf = new int[num + 1];
				for (int k = 0; k < rowOf.Length; k++)
				{
					rowOf[k] = -1;
				}
				for (int l = 0; l < tissue.SkinVertex.Length; l++)
				{
					rowOf[tissue.SkinVertex[l]] = l;
				}
			}
			Frame = new SbTissueField
			{
				Volume = this,
				Units = SbUnits.U,
				Flow = new SbTissueFlow
				{
					Depth = Math.Max(0.05f, bulk.AnatomicalLengthM),
					Rounded = true
				}
			};
			sh.Volume = this;
			CaptureMain(bulk);
		}
		if (tissue == null || orig == null || rowOf == null)
		{
			return true;
		}
		SbChara owner = bulk.Owner;
		SbLowerParams sbLowerParams = SbRegions.LowerParams(tissue.Calf ? owner.SegmentSettings(tissue.Segment) : owner.Siri);
		SbLowerParams sbLowerParams2 = SbRegions.LowerParams(tissue.Calf ? owner.SegmentSettings(tissue.Segment) : owner.Thigh);
		// Strength from the quick panel and the part's base, on top of the
		// region's own amount (SbLowerTissue.StrengthOf).
		int gainRegion = tissue.Calf ? (tissue.Segment + 2) : 1;
		int gainRegion2 = tissue.Calf ? (tissue.Segment + 2) : 2;
		sbLowerParams.Amount = SbLowerTissue.StrengthOf(sbLowerParams.Amount, owner.MeshGain(gainRegion), gainRegion);
		sbLowerParams2.Amount = SbLowerTissue.StrengthOf(sbLowerParams2.Amount, owner.MeshGain(gainRegion2), gainRegion2);
		int num2 = Hash(sbLowerParams, sbLowerParams2);
		if (created || num2 != settingsHash)
		{
			settingsHash = num2;
			tissue.Configure(sbLowerParams, sbLowerParams2);
		}
		if (sh.NeedsReset)
		{
			tissue.Reset();
		}
		Vector3 physicsGravity = bulk.Pose.PhysicsGravity;
		long tPrep = Stopwatch.GetTimestamp();
		tissue.PrepareFrame(skin, new SbV3(physicsGravity.x, physicsGravity.y, physicsGravity.z), SbUnits.U, dt);
		SbPerfProbe.Add(SbPerfProbe.Lat, 0, tPrep);
		Frame.Origin = bulk.Pose.BonePosition;
		Quaternion boneRotation = bulk.Pose.BoneRotation;
		Frame.AxisX = boneRotation * bulk.MorphAxisXLocal;
		Frame.AxisY = boneRotation * bulk.MorphAxisYLocal;
		Frame.AxisZ = boneRotation * bulk.MorphAxisZLocal;
		Frame.Volume = this;
		sbTissueState.Field = Frame;
		sbTissueState.Ready = true;
		Array.Clear(sh.MorphD, 0, sh.Count);
		sh.MorphActive = false;
		return true;
	}

	internal override void CaptureMain(SbBulk bulk)
	{
		if (bones == null || orig == null || skin == null)
		{
			return;
		}
		for (int i = 0; i < bones.Length; i++)
		{
			int num = bones[i];
			Transform transform = orig.Bones[num];
			if (!(transform == null))
			{
				Matrix4x4 matrix4x = transform.localToWorldMatrix * orig.Bindposes[num];
				int num2 = num * 12;
				float num3 = unscale;
				skin[num2] = matrix4x.m00 * num3;
				skin[num2 + 1] = matrix4x.m01 * num3;
				skin[num2 + 2] = matrix4x.m02 * num3;
				skin[num2 + 3] = matrix4x.m03;
				skin[num2 + 4] = matrix4x.m10 * num3;
				skin[num2 + 5] = matrix4x.m11 * num3;
				skin[num2 + 6] = matrix4x.m12 * num3;
				skin[num2 + 7] = matrix4x.m13;
				skin[num2 + 8] = matrix4x.m20 * num3;
				skin[num2 + 9] = matrix4x.m21 * num3;
				skin[num2 + 10] = matrix4x.m22 * num3;
				skin[num2 + 11] = matrix4x.m23;
			}
		}
	}

	private static int Hash(SbLowerParams b, SbLowerParams t)
	{
		return Hash(b) * 486187739 + Hash(t);
	}

	private static int Hash(SbLowerParams p)
	{
		return (((((((((((((((((((((((((p.Enabled ? 1 : 0) * 31 + p.Follow.GetHashCode()) * 31 + p.Speed.GetHashCode()) * 31 + p.Amount.GetHashCode()) * 31 + p.Impact.GetHashCode()) * 31 + p.Bounce.GetHashCode()) * 31 + p.Brace.GetHashCode()) * 31 + p.Smooth.GetHashCode()) * 31 + p.Depth.GetHashCode()) * 31 + p.Tone.GetHashCode()) * 31 + p.Gravity.GetHashCode()) * 31 + p.Vertical.GetHashCode()) * 31 + p.Lateral.GetHashCode()) * 31 + p.Forward.GetHashCode()) * 31 + p.Softness.GetHashCode()) * 31 + p.Mobility.GetHashCode()) * 31 + p.Visco.GetHashCode()) * 31 + p.Aniso.GetHashCode()) * 31 + p.MidPos.GetHashCode()) * 31 + p.A0.GetHashCode()) * 31 + p.A1.GetHashCode()) * 31 + p.A2.GetHashCode()) * 31 + p.B0.GetHashCode()) * 31 + p.B1.GetHashCode()) * 31 + p.B2.GetHashCode()) * 31 + p.B3.GetHashCode() + (p.Style * 31 + p.Inward.GetHashCode()) * 977 + p.Reach.GetHashCode() * 7919;
	}

	/// <summary>The swing's motion in along the skin's own normal (bind
	/// space) is held at the tissue's inward depth (SbLowerTissue.SkinInShare)
	/// by the skin ceiling's knee: free up to the knee, then bending into the
	/// depth, never a stop. The vertex's whole swing is shortened by that
	/// share, its direction kept - never pushed back out along the normal
	/// (SkinInShare says why). The bend and a touch's dent are the touching
	/// body's and stay whole.</summary>
	private void InwardHeld(float[] butt, Vector3[] normal, int n)
	{
		if (normal == null || SbLowerTissue.SkinInShare <= 0f)
		{
			return;
		}
		n = Math.Min(n, Math.Min(normal.Length, tissue.SkinRadius.Length));
		if (butt != null)
		{
			n = Math.Min(n, butt.Length);
		}
		float[] touch = (tissue.SkinTouchOn && tissue.SkinTouch != null && tissue.SkinTouch.Length >= n) ? tissue.SkinTouch : null;
		SbV3[] bend = ((tissue.SkinBendOn && tissue.SkinBend != null && tissue.SkinBend.Length >= n) ? tissue.SkinBend : null);
		for (int i = 0; i < n; i++)
		{
			float deep = tissue.SkinInDepth(i, (butt != null) ? butt[i] : 0f) * unscale;
			if (deep <= 0f)
			{
				continue;
			}
			Vector3 nrm = normal[i];
			float sx = bindX[i];
			float sy = bindY[i];
			float sz = bindZ[i];
			if (bend != null)
			{
				// The swing's own part: the bend is in the lattice's units.
				SbV3 b = bend[i];
				sx -= b.x * unscale;
				sy -= b.y * unscale;
				sz -= b.z * unscale;
			}
			float goesIn = 0f - (sx * nrm.x + sy * nrm.y + sz * nrm.z);
			if (goesIn <= SbLowerTissue.SkinKnee * deep)
			{
				continue;
			}
			float cut = 1f - SbLowerTissue.SkinClampScale(goesIn * goesIn, deep);
			if (touch != null)
			{
				cut *= 1f - touch[i];
			}
			bindX[i] -= sx * cut;
			bindY[i] -= sy * cut;
			bindZ[i] -= sz * cut;
		}
	}

	/// <summary>The butt's inward share of its own motion (along the skin's
	/// own normal, in bind space) is kept at the tissue's ButtInward (by
	/// style). Where a touch drives the lattice (SkinTouch) the dent is the
	/// touching body's and stays whole, as on the thighs.</summary>
	private void ButtInwardLess(float[] butt, Vector3[] normal, int n)
	{
		if (butt == null || normal == null)
		{
			return;
		}
		n = Math.Min(n, Math.Min(butt.Length, normal.Length));
		float cut = 1f - tissue.ButtInward;
		float[] touch = (tissue.SkinTouchOn && tissue.SkinTouch != null && tissue.SkinTouch.Length >= n) ? tissue.SkinTouch : null;
		SbV3[] bend = ((tissue.SkinBendOn && tissue.SkinBend != null && tissue.SkinBend.Length >= n) ? tissue.SkinBend : null);
		for (int i = 0; i < n; i++)
		{
			float share = butt[i];
			if (touch != null)
			{
				share *= 1f - touch[i];
			}
			if (share <= 0f)
			{
				continue;
			}
			Vector3 nrm = normal[i];
			float d = bindX[i] * nrm.x + bindY[i] * nrm.y + bindZ[i] * nrm.z;
			if (d < 0f)
			{
				float k = d * cut * share;
				bindX[i] -= nrm.x * k;
				bindY[i] -= nrm.y * k;
				bindZ[i] -= nrm.z * k;
				if (bend != null)
				{
					// The bend's share of the cut, so SkinBend stays what of
					// the drawn skin is the bend's (BoneGuard). The bend is in
					// the lattice's units, d in the mesh's (bindX is unscaled).
					SbV3 b = bend[i];
					float bd = b.x * nrm.x + b.y * nrm.y + b.z * nrm.z;
					if (bd < 0f)
					{
						float kb = Math.Max(bd * unscale, d) * cut * share / unscale;
						bend[i] = new SbV3(b.x - nrm.x * kb, b.y - nrm.y * kb, b.z - nrm.z * kb);
					}
				}
			}
		}
	}

	/// <summary>
	/// The skin where a body touches it lies on that body's surface, exactly:
	/// every skin vertex inside a touching capsule is put on its surface (the
	/// lattice under it was pushed and keeps its own motion; this is the
	/// imprint on top). Deep inside fades out - passing through, as in the
	/// game: full up to 5/7 of Contact > Passes through at, gone at 9/7
	/// (5 and 9 cm at its standard 7 cm). The capsule form, for a frame
	/// without the bodies' surfaces; ImprintSurface takes the surfaces.
	/// Plain arrays only (worker threads).
	/// </summary>
	private static void Imprint(SbCapsuleSnapshot caps, int bits, Vector3[] pure, Vector3[] disp, int n, float units, float[] gate)
	{
		if (pure == null || pure.Length < n || disp.Length < n || n <= 0)
		{
			return;
		}
		Vector3 vector = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
		Vector3 vector2 = new Vector3(float.MinValue, float.MinValue, float.MinValue);
		for (int i = 0; i < n; i++)
		{
			Vector3 rhs = pure[i] + disp[i];
			vector = Vector3.Min(vector, rhs);
			vector2 = Vector3.Max(vector2, rhs);
		}
		float num = 0.0015f * units;
		float deep = SbLowerTissue.LowerDeepM;
		float num2 = deep * (5f / 7f) * units;
		float num3 = deep * (9f / 7f) * units;
		// Contact > Starts at is in every capsule's radius (SbChara.AddSources):
		// the depth that fades is the body's own.
		float startM = SbMain.ContactStartM * units;
		for (int j = 0; j < caps.Count; j++)
		{
			if ((caps.Mask[j] & bits) == 0)
			{
				continue;
			}
			Vector3 vector3 = caps.Lo[j];
			Vector3 vector4 = caps.Hi[j];
			if (vector4.x < vector.x || vector3.x > vector2.x || vector4.y < vector.y || vector3.y > vector2.y || vector4.z < vector.z || vector3.z > vector2.z)
			{
				continue;
			}
			Vector3 vector5 = caps.P0[j];
			Vector3 vector6 = caps.P1[j] - vector5;
			float sqrMagnitude = vector6.sqrMagnitude;
			float num4 = caps.Radius[j] + num;
			for (int k = 0; k < n; k++)
			{
				Vector3 vector7 = pure[k] + disp[k];
				float num5 = ((sqrMagnitude > 1E-12f) ? Mathf.Clamp01(Vector3.Dot(vector7 - vector5, vector6) / sqrMagnitude) : 0f);
				Vector3 vector8 = vector7 - (vector5 + vector6 * num5);
				float sqrMagnitude2 = vector8.sqrMagnitude;
				if (!(sqrMagnitude2 < num4 * num4) || !(sqrMagnitude2 > 1E-12f))
				{
					continue;
				}
				float num6 = Mathf.Sqrt(sqrMagnitude2);
				float num7 = num4 - num6;
				float own = num7 - startM;
				float num8 = ((own <= num2) ? 1f : ((own >= num3) ? 0f : (1f - (own - num2) / (num3 - num2))));
				if (gate != null && k < gate.Length)
				{
					num8 *= gate[k];
				}
				if (!(num8 <= 0f))
				{
					disp[k] += vector8 * (num7 * num8 / num6);
				}
			}
		}
	}

	/// <summary>The skin where a body touches it gives way under that
	/// body's own surface: every skin vertex inside it (its nearest surface
	/// point within SbLowerTissue.SurfaceReachM - as deep as the push held
	/// it and that much more every 60th of a second where a body held it,
	/// held - or past a hand's middle the nearest that faces the skin, as
	/// far) goes straight in along its own normal until it clears that
	/// surface, the skin's thickness off it; deep inside fades out as in
	/// Imprint. The dent stays a relief of the skin's own surface: its
	/// vertices keep their places across it. Put on the nearest point of
	/// the body instead, each vertex would go its own way - neighbours to
	/// different fingers, a vertex past a finger's side out across the skin
	/// - and a deep press would leave the skin a tangle. Plain arrays
	/// only.</summary>
	private static void ImprintSurface(SbSurfaceSet surface, int[] hint, SbV3[] skinNormal, float[] held, Vector3[] pure, Vector3[] disp, int n, float units, float[] gate, float dt)
	{
		if (surface == null || surface.TriangleCount == 0 || hint == null || hint.Length < n || skinNormal == null || skinNormal.Length < n || pure == null || pure.Length < n || disp.Length < n || n <= 0)
		{
			return;
		}
		// The skin's thickness off the surface (Contact > Starts at moves the
		// surface itself: SbSurfaceSet.Skin).
		float num = 0.0015f * units;
		float deep = SbLowerTissue.LowerDeepM;
		float num2 = deep * (5f / 7f) * units;
		float num3 = deep * (9f / 7f) * units;
		float num4 = SbLowerTissue.SurfaceReachM * units;
		float far = num3 + Math.Max(0f, SbMain.ContactStartM * units);
		float heldMore = SbLowerTissue.HeldMore(num4, dt);
		float steepMore = SbLowerTissue.ImprintSteepMoreM * units;
		if (held != null && held.Length < n)
		{
			held = null;
		}
		SbV3 lo = surface.Lo - new SbV3(num4, num4, num4);
		SbV3 hi = surface.Hi + new SbV3(num4, num4, num4);
		for (int i = 0; i < n; i++)
		{
			// A vertex a body held is followed as deep as the push held it and
			// SurfaceReachM more every 60th of a second (the push's own search:
			// SbLowerTissue.ApplyContactSurface).
			float heldDepth = (held != null) ? held[i] : 0f;
			bool hold = heldDepth > 0f;
			Vector3 vector = pure[i] + disp[i];
			if (!hold && (vector.x < lo.x || vector.x > hi.x || vector.y < lo.y || vector.y > hi.y || vector.z < lo.z || vector.z > hi.z))
			{
				continue;
			}
			SbV3 sbV = new SbV3(vector.x, vector.y, vector.z);
			float reach = hold ? Math.Min(far, heldDepth + heldMore) : num4;
			if (!surface.Closest(sbV, reach, hint[i], out var gap, out var point, out var normal, out var tri))
			{
				continue;
			}
			hint[i] = tri;
			float num5 = num - gap;
			if (num5 <= 0f)
			{
				continue;
			}
			// Past the middle of a hand or a finger: laid on the palm it went
			// in through, not on the back (SbLowerTissue.ApplyContactSurface).
			if (!SbLowerTissue.FacesSkin(normal, skinNormal[i]) && (!surface.ClosestFacing(sbV, reach, skinNormal[i], out gap, out point, out normal, out tri) || (num5 = num - gap) <= 0f))
			{
				continue;
			}
			// The body's own depth fades (Contact > Starts at moved the surface).
			float own = num5 - surface.StartAt(tri);
			float num6 = ((own <= num2) ? 1f : ((own >= num3) ? 0f : (1f - (own - num2) / (num3 - num2))));
			if (gate != null && i < gate.Length)
			{
				num6 *= gate[i];
			}
			if (!(num6 <= 0f))
			{
				SbV3 sn = skinNormal[i];
				SbV3 sbV2;
				if (sn.Sqr > 0.25f)
				{
					// Straight in along the vertex's own normal, as far as clears
					// the body's surface there (more where that surface runs
					// steep to the skin: at most twice the depth and
					// ImprintSteepMoreM past it).
					float steep = num5 / Math.Max(SbLowerTissue.ImprintSteepMin, 0f - SbV3.Dot(sn, normal));
					sbV2 = sn * (0f - Math.Min(steep, num5 + steepMore));
				}
				else
				{
					sbV2 = point + normal * num - sbV;
				}
				disp[i] += new Vector3(sbV2.x, sbV2.y, sbV2.z) * num6;
			}
		}
	}

	/// <summary>The touching bodies' surfaces within 4 cm of this zone's skin,
	/// built as the breasts build theirs (receiver grid 3 cm, cells 1.2 cm).
	/// Own body: the hands and arms only; another character: all of it; the
	/// scene's objects (Objects) as the breasts take them.</summary>
	private void BuildSurface(SbCapsuleSnapshot caps, Vector3[] pure, Vector3[] disp)
	{
		if (surface == null)
		{
			surface = new SbSurfaceSet();
		}
		surface.Begin();
		int num = Math.Min(tissue.SkinVertex.Length, Math.Min(pure.Length, disp.Length));
		if (num <= 0)
		{
			return;
		}
		int num2 = Math.Max(num, world.Length);
		if (surfPts == null || surfPts.Length < num2)
		{
			surfPts = new SbV3[num2];
			surfHint = new int[num2];
			surfHeld = new float[num2];
			surfNrm = new SbV3[num2];
			for (int i = 0; i < num2; i++)
			{
				surfHint[i] = -1;
			}
		}
		float units = SbUnits.U;
		Vector3 vector = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
		Vector3 vector2 = -vector;
		for (int j = 0; j < num; j++)
		{
			Vector3 vector3 = pure[j] + disp[j];
			surfPts[j] = new SbV3(vector3.x, vector3.y, vector3.z);
			vector = Vector3.Min(vector, vector3);
			vector2 = Vector3.Max(vector2, vector3);
		}
		Vector3[] restBindNormal = region.RestBindNormal;
		Matrix4x4[] askinCache = region.AskinCache;
		int num3 = Math.Min(num, Math.Min((restBindNormal != null) ? restBindNormal.Length : 0, (askinCache != null) ? askinCache.Length : 0));
		for (int l = 0; l < num; l++)
		{
			surfNrm[l] = default(SbV3);
			if (l < num3)
			{
				Vector3 vector5 = restBindNormal[l];
				ref Matrix4x4 reference = ref askinCache[l];
				float x = reference.m00 * vector5.x + reference.m01 * vector5.y + reference.m02 * vector5.z;
				float y = reference.m10 * vector5.x + reference.m11 * vector5.y + reference.m12 * vector5.z;
				float z = reference.m20 * vector5.x + reference.m21 * vector5.y + reference.m22 * vector5.z;
				float num4 = (float)Math.Sqrt(x * x + y * y + z * z);
				if (num4 > 1E-06f)
				{
					surfNrm[l] = new SbV3(x / num4, y / num4, z / num4);
				}
			}
		}
		surface.Receiver(surfPts, num, 0.03f * units, 0.04f * units);
		Vector3 vector4 = new Vector3(0.04f * units, 0.04f * units, 0.04f * units);
		vector -= vector4;
		vector2 += vector4;
		SbSurfaceSnapshot surfaces = caps.Surfaces;
		for (int k = 0; k < surfaces.Frames.Count; k++)
		{
			SbContactSurfaceRig.Fill(surfaces.Frames[k], surface, vector, vector2, surfaces.Own[k] ? SbSurfaceSnapshot.LowerOwn : SbSurfaceSnapshot.LowerOther);
		}
		// The scene's objects: the items and their colliders, the other
		// characters' accessories (SbObjectScene). An own accessory never
		// presses its own character (Owner, OwnOk).
		if (surfaces.Objects != null && surfaces.Objects.Count > 0)
		{
			if (objScratch == null)
			{
				objScratch = new SbObjectScratch();
			}
			SbObjectFill.Fill(surfaces.Objects, surface, new SbV3(vector.x, vector.y, vector.z), new SbV3(vector2.x, vector2.y, vector2.z), surfaces.Receiver, null, SbMain.ContactDeepM, units, objScratch);
		}
		surface.Build(0.012f * units, units);
	}

	/// <summary>Soft contact of this lattice's zone: the butt's or the thighs'
	/// switch for the thigh lattice (each takes its own skin: SoftGate), the belly's for the belly. Calves and
	/// arms take no mesh contact - the bone zones press for them (Contact).</summary>
	private bool SoftContact()
	{
		SbChara owner = (region != null && region.Bulk != null) ? region.Bulk.Owner : null;
		if (owner == null || tissue == null || tissue.ArmMode)
		{
			return false;
		}
		if (!tissue.Calf)
		{
			return (owner.Siri != null && owner.Siri.ContactOn) || (owner.Thigh != null && owner.Thigh.ContactOn);
		}
		return tissue.Segment == SbGame.BellySegment && owner.Belly != null && owner.Belly.ContactOn;
	}

	/// <summary>Each character's Touch for this lattice's zones - the butt's
	/// and the thighs', the belly's for both on the belly - into the lattice
	/// (SbLowerTissue.TouchBend / TouchBulge / Grip / GripReleaseMs).</summary>
	private void TouchFromSettings()
	{
		SbChara owner = (region != null && region.Bulk != null) ? region.Bulk.Owner : null;
		if (owner == null || tissue == null)
		{
			return;
		}
		SbGroupSettings butt = tissue.Calf ? owner.SegmentSettings(tissue.Segment) : owner.Siri;
		SbGroupSettings thigh = tissue.Calf ? butt : owner.Thigh;
		if (butt == null)
		{
			butt = thigh;
		}
		if (thigh == null)
		{
			thigh = butt;
		}
		if (butt == null)
		{
			return;
		}
		tissue.TouchBendButt = SbMain.MovesAway(butt.ContactYield);
		tissue.TouchBendThigh = SbMain.MovesAway(thigh.ContactYield);
		tissue.TouchBulgeButt = Math.Max(0f, butt.ContactPar.SqueezeOut);
		tissue.TouchBulgeThigh = Math.Max(0f, thigh.ContactPar.SqueezeOut);
		tissue.GripButt = Math.Max(0f, butt.ContactPar.Grip);
		tissue.GripThigh = Math.Max(0f, thigh.ContactPar.Grip);
		tissue.GripReleaseButtMs = Math.Max(0f, butt.ContactPar.GripReleaseMs);
		tissue.GripReleaseThighMs = Math.Max(0f, thigh.ContactPar.GripReleaseMs);
	}

	private float[] softGate;

	private float[] softGateButt;

	private bool softGateButtOn;

	/// <summary>Per skin vertex, the share of Soft contact this lattice's
	/// skin takes: one lattice carries butt and thigh, so the butt's share
	/// (SkinButtShare) goes by the butt's switch and the rest by the thighs'.
	/// Null where every vertex takes it whole: both on, or a lattice with a
	/// single switch (belly, calves).</summary>
	private float[] SoftGate()
	{
		SbChara owner = (region != null && region.Bulk != null) ? region.Bulk.Owner : null;
		if (owner == null || tissue == null || tissue.Calf || tissue.ArmMode)
		{
			return null;
		}
		bool butt = owner.Siri != null && owner.Siri.ContactOn;
		bool thigh = owner.Thigh != null && owner.Thigh.ContactOn;
		if (butt == thigh)
		{
			return null;
		}
		float[] share = tissue.SkinButtShare();
		if (softGate == null || softGate.Length != share.Length || softGateButt != share || softGateButtOn != butt)
		{
			if (softGate == null || softGate.Length != share.Length)
			{
				softGate = new float[share.Length];
			}
			for (int i = 0; i < share.Length; i++)
			{
				softGate[i] = butt ? share[i] : (1f - share[i]);
			}
			softGateButt = share;
			softGateButtOn = butt;
		}
		return softGate;
	}

	protected override bool SolveOwn(SbCapsuleSnapshot caps, float dt)
	{
		long timestamp = Stopwatch.GetTimestamp();
		SbShell sbShell = shell;
		float num = 0f;
		int num2 = -1;
		if (tissue != null && rowOf != null)
		{
			long tc = Stopwatch.GetTimestamp();
			bool soft = SbMain.MeshContact && caps != null && SoftContact();
			float[] gate = soft ? SoftGate() : null;
			tissue.ContactGate = gate;
			if (soft)
			{
				TouchFromSettings();
			}
			Vector3[] skinDisp = ((rawWorld != null && rawWorld.Length == world.Length) ? rawWorld : world);
			surfaceOn = soft && (caps.Surfaces.Frames.Count > 0 || (caps.Surfaces.Objects != null && caps.Surfaces.Objects.Count > 0));
			if (!surfaceOn && surfHeldUsed)
			{
				// No surface any more: what it held goes with it.
				surfHeldUsed = false;
				if (surfHeld != null)
				{
					Array.Clear(surfHeld, 0, surfHeld.Length);
				}
			}
			if (surfaceOn)
			{
				BuildSurface(caps, region.PureSkinPosCache, skinDisp);
				tissue.ApplyContactSurface(surface, surfHint, surfNrm, dt, SbUnits.U, SbLowerTissue.LowerDeepM, region.PureSkinPosCache, skinDisp, surfHeld);
				surfHeldUsed = true;
			}
			else if (soft && caps.Count > 0)
			{
				tissue.ApplyContact(caps, SbContactMask.Lower, dt, SbUnits.U, SbLowerTissue.LowerDeepM, region.PureSkinPosCache, skinDisp);
			}
			else
			{
				tissue.ContactNone();
			}
			SbPerfProbe.Add(SbPerfProbe.Lat, 1, tc);
			long ts = Stopwatch.GetTimestamp();
			bool restMoved = tissue.RestMoved(SbUnits.U);
			if (!tissue.SleepNow(tissue.ContactNodes > 0 || tissue.BendActive || restMoved, dt))
			{
				tissue.Step(dt);
			}
			SbPerfProbe.Add(SbPerfProbe.Lat, 2, ts);
			Matrix4x4[] askinCache = region.AskinCache;
			int num3 = Math.Min(world.Length, askinCache.Length);
			int num4 = tissue.SkinVertex.Length;
			if (bindX == null || bindX.Length != num4)
			{
				bindX = new float[num4];
				bindY = new float[num4];
				bindZ = new float[num4];
			}
			long tk = Stopwatch.GetTimestamp();
			tissue.ComputeSkin(bindX, bindY, bindZ, dt);
			SbPerfProbe.Add(SbPerfProbe.Lat, 3, tk);
			long tw = Stopwatch.GetTimestamp();
			if (unscale != 1f)
			{
				for (int i = 0; i < num4; i++)
				{
					bindX[i] *= unscale;
					bindY[i] *= unscale;
					bindZ[i] *= unscale;
				}
			}
			float[] butt = tissue.ArmMode ? null : tissue.SkinButtShare();
			ButtInwardLess(butt, region.RestBindNormal, num4);
			InwardHeld(butt, region.RestBindNormal, num4);
			if (rawWorld == null || rawWorld.Length != world.Length)
			{
				rawWorld = new Vector3[world.Length];
			}
			SbV3[] skinBend = ((tissue.SkinBendOn && tissue.SkinBend != null && tissue.SkinBend.Length >= num4) ? tissue.SkinBend : null);
			for (int j = 0; j < num3; j++)
			{
				float num5 = bindX[j];
				float num6 = bindY[j];
				float num7 = bindZ[j];
				ref Matrix4x4 reference = ref askinCache[j];
				float x = reference.m00 * num5 + reference.m01 * num6 + reference.m02 * num7;
				float y = reference.m10 * num5 + reference.m11 * num6 + reference.m12 * num7;
				float z = reference.m20 * num5 + reference.m21 * num6 + reference.m22 * num7;
				world[j] = new Vector3(x, y, z);
				// The skin the next contact is measured on: the lattice and the
				// bend, as drawn before the imprint - the bend keeps in front of
				// the body (SbLowerTissue.DentOf), as a breast's surface does.
				rawWorld[j] = world[j];
			}
			bool imprint = surfaceOn || (soft && caps.Count > 0);
			bool back = imprint || impBackOn;
			if (back)
			{
				if (preImprint == null || preImprint.Length != world.Length)
				{
					preImprint = new Vector3[world.Length];
				}
				Array.Copy(world, preImprint, num3);
			}
			if (surfaceOn)
			{
				ImprintSurface(surface, surfHint, surfNrm, surfHeld, region.PureSkinPosCache, world, num3, SbUnits.U, gate, dt);
			}
			else if (soft && caps.Count > 0)
			{
				Imprint(caps, SbContactMask.Lower, region.PureSkinPosCache, world, num3, SbUnits.U, gate);
			}
			float imprintMax = 0f;
			if (back)
			{
				if (imprint)
				{
					GuardImprint(askinCache, Math.Min(num3, num4));
				}
				imprintMax = ImprintToBind(askinCache, Math.Min(num3, num4), dt);
			}
			BoneGuard(askinCache, Math.Min(num3, num4), skinBend, back);
			if (soft)
			{
				NoteContact(skinBend, askinCache, Math.Min(num3, num4), imprintMax);
			}
			for (int k = 0; k < num3; k++)
			{
				Vector3 vector = world[k];
				float num8 = vector.x * vector.x + vector.y * vector.y + vector.z * vector.z;
				if (num8 > num)
				{
					num = num8;
					num2 = k;
				}
			}
			SbPerfProbe.Add(SbPerfProbe.Lat, 4, tw);
		}
		for (int l = 0; l < sbShell.Count; l++)
		{
			int num9 = sbShell.B0[l];
			sbShell.MorphD[l] = ((num9 >= 0 && num9 < world.Length) ? world[num9] : Vector3.zero);
			sbShell.Disp[l] = (sbShell.Vel[l] = Vector3.zero);
			sbShell.X[l] = (sbShell.TPrev[l] = sbShell.T[l]);
		}
		if (num2 >= 0 && sbShell.Count > 0)
		{
			sbShell.MorphD[0] = world[num2];
		}
		sbShell.MorphActive = num > 1E-12f;
		sbShell.MaxDevMm = (LastMaxMm = SbUnits.LenToMm(Mathf.Sqrt(num)));
		sbShell.ContactCountLast = 0;
		sbShell.Initialized = true;
		sbShell.NeedsReset = false;
		sbShell.LastSubsteps = ((tissue != null) ? tissue.Steps : 0);
		sbShell.LastSubstepDtMs = dt * 1000f / (float)Math.Max(1, sbShell.LastSubsteps);
		SbTissueState sbTissueState = sbShell.Region.Bulk.Tissue;
		if (sbTissueState != null)
		{
			sbTissueState.PeakMm = Math.Max(sbTissueState.PeakMm, sbShell.MaxDevMm);
		}
		SolveMs = (float)((double)(Stopwatch.GetTimestamp() - timestamp) * 1000.0 / (double)Stopwatch.Frequency);
		sbShell.TmTotalMs = SolveMs;
		return true;
	}

	/// <summary>
	/// The imprint, drawn: the mesh takes this zone's skin from
	/// DisplacementAtVertex, which builds it again from bindX with the
	/// skinning of the frame it is drawn in - so the imprint, laid on the
	/// world skin (ImprintSurface, Imprint), goes into bindX as well, through
	/// the inverse of each vertex's skinning. Left in world[] alone, the skin
	/// drawn under a hand would be the lattice's own, its room and its
	/// ceiling, and the hand would sink into the flesh. A body pressing at
	/// least as deep as the imprint drawn is followed at once (the skin lies
	/// on it). Free of it, the skin springs back toward its rest through the
	/// zone's jelly spring (SbMain.ImprintBackHz, Bounce's wobble), stiffer
	/// the deeper the dent (SbLowerTissue.BackPace), past its rest no further
	/// out than SbLowerTissue.ImprintOverM, so the dent comes back
	/// as the flesh does, not in one frame and not at one pace; a body still
	/// in the dent holds the skin on its surface (no further back than c,
	/// along c) and the skin leaves with it as fast as it goes; neighbours
	/// across an edge no further apart than ImprintEdges lets them. Returns
	/// the largest imprint (world).
	/// </summary>
	private float ImprintToBind(Matrix4x4[] askin, int n, float dt)
	{
		if (impBack == null || impBack.Length != world.Length)
		{
			impBack = new Vector3[world.Length];
			impBackV = new Vector3[world.Length];
			impDir = new Vector3[world.Length];
		}
		float t = Math.Min(Math.Max(dt, 0f), SbClock.Longest);
		float w = 2f * (float)Math.PI * SbMain.ImprintBackHz;
		float zeta = SbMain.LatticeBackZeta;
		float over = SbLowerTissue.ImprintOverM * SbUnits.U;
		float tiny = 5E-05f * SbUnits.U;
		float tiny2 = tiny * tiny;
		float slow = 0.001f * SbUnits.U;
		float slow2 = slow * slow;
		bool any = false;
		float big = 0f;
		bool moved = false;
		for (int j = 0; j < n; j++)
		{
			Vector3 c = world[j] - preImprint[j];
			Vector3 r = impBack[j];
			Vector3 v = impBackV[j];
			float c2 = c.x * c.x + c.y * c.y + c.z * c.z;
			float r2 = r.x * r.x + r.y * r.y + r.z * r.z;
			if (c2 < 1E-14f && r2 < 1E-14f && v.x * v.x + v.y * v.y + v.z * v.z < 1E-14f)
			{
				continue;
			}
			if (c2 >= r2 || t <= 0f)
			{
				r = c;
				v = Vector3.zero;
				if (c2 > 1E-14f)
				{
					impDir[j] = c / (float)Math.Sqrt(c2);
				}
			}
			else
			{
				float cl = (float)Math.Sqrt(c2);
				Vector3 cn = (cl > 1E-07f) ? (c / cl) : Vector3.zero;
				float along0 = Vector3.Dot(r, cn);
				int steps = SbLowerTissue.BackSteps(w, SbLowerTissue.BackReach((float)Math.Sqrt(r2), v.magnitude, w), t);
				float h = t / (float)steps;
				bool onBody = false;
				for (int k = 0; k < steps; k++)
				{
					float we = w * SbLowerTissue.BackPace(r.magnitude);
					v += (r * (0f - we * we) - v * (2f * zeta * we)) * h;
					r += v * h;
					onBody = false;
					if (cl > 1E-07f)
					{
						float a = Vector3.Dot(r, cn);
						if (a < cl)
						{
							r += cn * (cl - a);
							float va = Vector3.Dot(v, cn);
							if (va < 0f)
							{
								v -= cn * va;
							}
							onBody = true;
						}
					}
					else
					{
						// Past the rest, the other way from the press: no further
						// out than ImprintOverM, and no speed further out.
						Vector3 dir = impDir[j];
						float back = -Vector3.Dot(r, dir);
						if (back > over)
						{
							r += dir * (back - over);
							float vb = -Vector3.Dot(v, dir);
							if (vb > 0f)
							{
								v += dir * vb;
							}
						}
					}
				}
				// On the body at the frame's end: the skin leaves with it, at
				// its speed along c - this frame's way over this frame's time,
				// never faster than the skin came back on its own.
				if (onBody)
				{
					float bodyV = Math.Min(0f, (cl - along0) / t);
					v += cn * (bodyV - Vector3.Dot(v, cn));
				}
				if (c2 < 1E-14f && r.sqrMagnitude < tiny2 && v.sqrMagnitude < slow2)
				{
					r = Vector3.zero;
					v = Vector3.zero;
				}
				if (!(r.sqrMagnitude < 1E+30f) || !(v.sqrMagnitude < 1E+30f))
				{
					r = c;
					v = Vector3.zero;
				}
			}
			impBack[j] = r;
			impBackV[j] = v;
			world[j] = preImprint[j] + r;
			if (r.x != 0f || r.y != 0f || r.z != 0f)
			{
				moved = true;
			}
		}
		if (moved)
		{
			ImprintEdges(n);
		}
		for (int j = 0; j < n; j++)
		{
			Vector3 d = impBack[j];
			float d2 = d.x * d.x + d.y * d.y + d.z * d.z;
			if (d2 < 1E-14f)
			{
				continue;
			}
			world[j] = preImprint[j] + d;
			any = true;
			if (d2 > big)
			{
				big = d2;
			}
			ref Matrix4x4 m = ref askin[j];
			float c00 = m.m11 * m.m22 - m.m12 * m.m21;
			float c01 = m.m02 * m.m21 - m.m01 * m.m22;
			float c02 = m.m01 * m.m12 - m.m02 * m.m11;
			float c10 = m.m12 * m.m20 - m.m10 * m.m22;
			float c11 = m.m00 * m.m22 - m.m02 * m.m20;
			float c12 = m.m02 * m.m10 - m.m00 * m.m12;
			float c20 = m.m10 * m.m21 - m.m11 * m.m20;
			float c21 = m.m01 * m.m20 - m.m00 * m.m21;
			float c22 = m.m00 * m.m11 - m.m01 * m.m10;
			float det = m.m00 * c00 + m.m01 * c10 + m.m02 * c20;
			if (Math.Abs(det) < 1E-12f)
			{
				continue;
			}
			float inv = 1f / det;
			bindX[j] += (c00 * d.x + c01 * d.y + c02 * d.z) * inv;
			bindY[j] += (c10 * d.x + c11 * d.y + c12 * d.z) * inv;
			bindZ[j] += (c20 * d.x + c21 * d.y + c22 * d.z) * inv;
		}
		impBackOn = any;
		return (float)Math.Sqrt(big);
	}

	/// <summary>The imprint's neighbours across each skin edge of the zone
	/// no further apart than SbLowerTissue.ImprintSlope x the edge's length
	/// (both ends moved half-way, ImprintEdgePasses passes, the seam's rows
	/// together after): a vertex the body missed under a deep press - its
	/// nearest face turned away, a finger's side instead of the palm - is
	/// carried down with its neighbours instead of standing up out of the
	/// dent, and neighbours released at different depths come back
	/// together. A light touch's neighbours are far closer than that: it is
	/// not changed. Plain arrays only.</summary>
	private void ImprintEdges(int n)
	{
		int[] fa = tissue?.FoldA;
		int[] fb = tissue?.FoldB;
		Vector3[] pure = region?.PureSkinPosCache;
		if (fa == null || fb == null || pure == null || fa.Length != fb.Length)
		{
			return;
		}
		n = Math.Min(n, pure.Length);
		if (impEdgeHit == null || impEdgeHit.Length != impBack.Length)
		{
			impEdgeHit = new bool[impBack.Length];
		}
		float k2 = SbLowerTissue.ImprintSlope * SbLowerTissue.ImprintSlope;
		bool hit = false;
		for (int pass = 0; pass < ImprintEdgePasses; pass++)
		{
			bool flag = false;
			for (int l = 0; l < fa.Length; l++)
			{
				int a = fa[l];
				int b = fb[l];
				if (b < 0 || a >= n || b >= n)
				{
					continue;
				}
				Vector3 ra = impBack[a];
				Vector3 rb = impBack[b];
				float dx = ra.x - rb.x;
				float dy = ra.y - rb.y;
				float dz = ra.z - rb.z;
				float d2 = dx * dx + dy * dy + dz * dz;
				if (d2 < 1E-14f)
				{
					continue;
				}
				Vector3 e = pure[a] - pure[b];
				float lim2 = k2 * (e.x * e.x + e.y * e.y + e.z * e.z);
				if (d2 <= lim2)
				{
					continue;
				}
				float dl = (float)Math.Sqrt(d2);
				float f = 0.5f * (dl - (float)Math.Sqrt(lim2)) / dl;
				Vector3 m = new Vector3(dx * f, dy * f, dz * f);
				impBack[a] = ra - m;
				impBack[b] = rb + m;
				impEdgeHit[a] = true;
				impEdgeHit[b] = true;
				flag = true;
			}
			if (!flag)
			{
				break;
			}
			hit = true;
			int[] wa = tissue.WeldA;
			int[] wb = tissue.WeldB;
			if (wa != null && wb != null)
			{
				for (int w = 0; w < wa.Length && w < wb.Length; w++)
				{
					int a = wa[w];
					int b = wb[w];
					if (a < n && b < n)
					{
						Vector3 mid = (impBack[a] + impBack[b]) * 0.5f;
						impBack[a] = mid;
						impBack[b] = mid;
					}
				}
			}
		}
		if (!hit)
		{
			return;
		}
		for (int j = 0; j < n; j++)
		{
			if (!impEdgeHit[j])
			{
				continue;
			}
			impEdgeHit[j] = false;
			// A vertex carried down by its neighbours swings back no further
			// out than its own press would (ImprintOverM, along its dent).
			Vector3 r = impBack[j];
			if (impDir[j] == Vector3.zero && r.sqrMagnitude > 1E-14f)
			{
				impDir[j] = r.normalized;
			}
		}
	}

	/// <summary>The imprint as the dent keeps it (ImprintToBind's spring
	/// starts from it): no deeper along the bone's way, with the flesh's own
	/// move, than GuardKeep x Bone guard's limit there, and no further across
	/// it than GuardKeep x that limit - where BoneGuard draws it at 98 % of
	/// its limit anyway, so the skin drawn stays within 2 % of the guard's.
	/// A body pushed through the whole limb leaves a dent of the depth the
	/// flesh can take to spring back from, not its own (a dent kept at 166 mm on a thigh drawn at 40 would
	/// snap through its rest in a frame while its neighbours take three). Only
	/// the imprint is cut, never past its rest. Plain arrays only.</summary>
	private void GuardImprint(Matrix4x4[] askin, int n)
	{
		float g = SbMain.BoneGuard;
		if (g <= 0f || preImprint == null || preImprint.Length < n || !GuardAxes(ref n))
		{
			return;
		}
		float inShare = GuardKeep * (1f - SbLowerTissue.GuardIn * g);
		float sideShare = GuardKeep * SbLowerTissue.GuardSide / g;
		for (int j = 0; j < n; j++)
		{
			Vector3 d = world[j];
			Vector3 c = d - preImprint[j];
			if (c.x == 0f && c.y == 0f && c.z == 0f)
			{
				continue;
			}
			Vector3 e = guardE[j];
			ref Matrix4x4 m = ref askin[j];
			Vector3 ew = new Vector3(m.m00 * e.x + m.m01 * e.y + m.m02 * e.z, m.m10 * e.x + m.m11 * e.y + m.m12 * e.z, m.m20 * e.x + m.m21 * e.y + m.m22 * e.z);
			float t2 = ew.x * ew.x + ew.y * ew.y + ew.z * ew.z;
			if (t2 < 1E-12f)
			{
				continue;
			}
			float t0 = (float)Math.Sqrt(t2);
			Vector3 dir = ew / t0;
			Vector3 corr = Vector3.zero;
			float cs = c.x * dir.x + c.y * dir.y + c.z * dir.z;
			Vector3 ct = c - dir * cs;
			float side2 = ct.x * ct.x + ct.y * ct.y + ct.z * ct.z;
			float maxSide = t0 * sideShare;
			if (side2 > maxSide * maxSide)
			{
				corr = ct * (maxSide / (float)Math.Sqrt(side2) - 1f);
			}
			float s = d.x * dir.x + d.y * dir.y + d.z * dir.z;
			float maxIn = t0 * inShare;
			if (s > maxIn && cs > 0f)
			{
				corr += dir * Math.Max(maxIn - s, 0f - cs);
			}
			if (corr.x != 0f || corr.y != 0f || corr.z != 0f)
			{
				world[j] = d + corr;
			}
		}
	}

	/// <summary>Each skin vertex's way to the bone under it at rest (guardE,
	/// bind space), built once; n cut to the rows that have one.</summary>
	private bool GuardAxes(ref int n)
	{
		if (tissue == null || region == null || region.RestBindPos == null)
		{
			return false;
		}
		n = Math.Min(n, region.RestBindPos.Length);
		if (guardE == null || guardE.Length != n)
		{
			guardE = new Vector3[n];
			Vector3 a = new Vector3(tissue.Hip.x, tissue.Hip.y, tissue.Hip.z) * unscale;
			Vector3 ab = new Vector3(tissue.Knee.x, tissue.Knee.y, tissue.Knee.z) * unscale - a;
			float l2 = ab.sqrMagnitude;
			for (int i = 0; i < n; i++)
			{
				Vector3 p = region.RestBindPos[i];
				float u = (l2 > 1E-12f) ? Mathf.Clamp01(Vector3.Dot(p - a, ab) / l2) : 0f;
				guardE[i] = a + ab * u - p;
			}
		}
		return true;
	}

	/// <summary>
	/// Contact > Bone guard: the body keeps its shape under a touch. What a
	/// touch adds to a skin vertex (the bend with the grip, skinBend, and the
	/// imprint, world - preImprint) is measured against its way to the bone
	/// under it at rest (guardE: the nearest point of the lattice's axis -
	/// the thigh bone from the hip to the knee, the spine under the belly),
	/// turned with its skinning. Along that way a touch presses the vertex in
	/// until its drawn displacement stands at (1 - 0.45 x guard) of that
	/// depth, and carries it out until 0.6 / guard of it; across the bone -
	/// sideways - it carries it no further than 0.6 / guard of that depth
	/// either, so a touch moves the flesh on its bone but never off it. Each
	/// is rounded off over its last 30 % so the flesh flattens against the
	/// limit instead of stopping at an edge: a leg does not fold or slide off
	/// its bone where it has no joint and a belly does not go through to the
	/// back. The flesh's own swing is left whole, along the way and across
	/// it: it is one smooth field over the part, and a hold on each vertex's
	/// own way would stop the leading and the trailing side of a strong swing
	/// at their limits while the flanks pass on, and the part would stand
	/// out flat and angular. Where the swing alone stands past a limit, a
	/// touch adds nothing further that way. 0 = no guard. Plain arrays only
	/// (worker threads).
	/// </summary>
	private void BoneGuard(Matrix4x4[] askin, int n, SbV3[] skinBend, bool imprinted)
	{
		float g = SbMain.BoneGuard;
		if (g <= 0f || !GuardAxes(ref n))
		{
			return;
		}
		float inShare = 1f - SbLowerTissue.GuardIn * g;
		float outShare = 0.6f / g;
		float sideShare = SbLowerTissue.GuardSide / g;
		bool bendOn = skinBend != null;
		bool imprintOn = imprinted && preImprint != null && preImprint.Length >= n;
		for (int j = 0; j < n; j++)
		{
			Vector3 e = guardE[j];
			ref Matrix4x4 m = ref askin[j];
			Vector3 ew = new Vector3(m.m00 * e.x + m.m01 * e.y + m.m02 * e.z, m.m10 * e.x + m.m11 * e.y + m.m12 * e.z, m.m20 * e.x + m.m21 * e.y + m.m22 * e.z);
			float t2 = ew.x * ew.x + ew.y * ew.y + ew.z * ew.z;
			if (t2 < 1E-12f)
			{
				continue;
			}
			float t0 = (float)Math.Sqrt(t2);
			Vector3 dir = ew / t0;
			Vector3 d = world[j];
			Vector3 corr = Vector3.zero;
			// What the touch adds.
			Vector3 c = imprintOn ? (d - preImprint[j]) : Vector3.zero;
			if (bendOn && j < skinBend.Length)
			{
				SbV3 bb = skinBend[j];
				c.x += (m.m00 * bb.x + m.m01 * bb.y + m.m02 * bb.z) * unscale;
				c.y += (m.m10 * bb.x + m.m11 * bb.y + m.m12 * bb.z) * unscale;
				c.z += (m.m20 * bb.x + m.m21 * bb.y + m.m22 * bb.z) * unscale;
			}
			if (c.x == 0f && c.y == 0f && c.z == 0f)
			{
				continue;
			}
			// Across the bone.
			float cs = c.x * dir.x + c.y * dir.y + c.z * dir.z;
			Vector3 ct = c - dir * cs;
			float side2 = ct.x * ct.x + ct.y * ct.y + ct.z * ct.z;
			float maxSide = t0 * sideShare;
			if (side2 > 0.49f * maxSide * maxSide)
			{
				float side = (float)Math.Sqrt(side2);
				corr = ct * (GuardRound(side, maxSide) / side - 1f);
			}
			// Along the bone's way: the room the swing leaves of the limit.
			float free = d.x * dir.x + d.y * dir.y + d.z * dir.z - cs;
			if (cs > 0f)
			{
				corr += dir * (GuardRoom(cs, t0 * inShare - free) - cs);
			}
			else if (cs < 0f)
			{
				corr += dir * (0f - GuardRoom(0f - cs, t0 * outShare + free) - cs);
			}
			if (corr.x == 0f && corr.y == 0f && corr.z == 0f)
			{
				continue;
			}
			world[j] = d + corr;
			float c00 = m.m11 * m.m22 - m.m12 * m.m21;
			float c01 = m.m02 * m.m21 - m.m01 * m.m22;
			float c02 = m.m01 * m.m12 - m.m02 * m.m11;
			float c10 = m.m12 * m.m20 - m.m10 * m.m22;
			float c11 = m.m00 * m.m22 - m.m02 * m.m20;
			float c12 = m.m02 * m.m10 - m.m00 * m.m12;
			float c20 = m.m10 * m.m21 - m.m11 * m.m20;
			float c21 = m.m01 * m.m20 - m.m00 * m.m21;
			float c22 = m.m00 * m.m11 - m.m01 * m.m10;
			float det = m.m00 * c00 + m.m01 * c10 + m.m02 * c20;
			if (Math.Abs(det) < 1E-12f)
			{
				continue;
			}
			float inv = 1f / det;
			bindX[j] += (c00 * corr.x + c01 * corr.y + c02 * corr.z) * inv;
			bindY[j] += (c10 * corr.x + c11 * corr.y + c12 * corr.z) * inv;
			bindZ[j] += (c20 * corr.x + c21 * corr.y + c22 * corr.z) * inv;
		}
	}

	/// <summary>s held under max, smoothly over its last 30 % (s > 0.7 max).</summary>
	/// <summary>What a touch adds along the bone's way (s, above 0), held
	/// within the room the swing leaves of the limit: whole up to 70 % of
	/// the room, rounded off into it past that, nothing where there is no
	/// room.</summary>
	private static float GuardRoom(float s, float room)
	{
		if (!(room > 0f))
		{
			return 0f;
		}
		return (s > 0.7f * room) ? GuardRound(s, room) : s;
	}

	private static float GuardRound(float s, float max)
	{
		float k = 0.7f * max;
		float room = max - k;
		if (room <= 1E-09f)
		{
			return Math.Min(s, max);
		}
		return k + room * (1f - (float)Math.Exp((0f - (s - k)) / room));
	}

	/// <summary>This frame into the Debug log's contact peaks.</summary>
	private void NoteContact(SbV3[] skinBend, Matrix4x4[] askin, int n, float imprintMax)
	{
		diagSoft++;
		if (surfaceOn)
		{
			diagSurface++;
			diagTris = Math.Max(diagTris, surface.TriangleCount);
		}
		if (tissue.ContactNodes > 0)
		{
			diagTouch++;
			diagNodes = Math.Max(diagNodes, tissue.ContactNodes);
			diagDeep = Math.Max(diagDeep, tissue.LastDeepest);
		}
		diagImprint = Math.Max(diagImprint, imprintMax);
		if (skinBend != null)
		{
			float big = 0f;
			for (int j = 0; j < n; j++)
			{
				SbV3 b = skinBend[j];
				ref Matrix4x4 m = ref askin[j];
				float x = (m.m00 * b.x + m.m01 * b.y + m.m02 * b.z) * unscale;
				float y = (m.m10 * b.x + m.m11 * b.y + m.m12 * b.z) * unscale;
				float z = (m.m20 * b.x + m.m21 * b.y + m.m22 * b.z) * unscale;
				big = Math.Max(big, x * x + y * y + z * z);
			}
			diagBend = Math.Max(diagBend, (float)Math.Sqrt(big));
		}
	}

	/// <summary>The Debug log's contact line of this lattice since the last
	/// one (null while its Soft contact was off), and a fresh window.</summary>
	internal string TakeContactDiag()
	{
		if (diagSoft == 0)
		{
			return null;
		}
		string key = (region != null && region.Bulk != null) ? region.Bulk.GroupKey : "?";
		string line = key + " soft " + diagSoft + "f surface " + diagSurface + "f (" + diagTris + " tris) touched " + diagTouch + "f, " + diagNodes + " nodes, deepest " + SbUnits.LenToMm(diagDeep).ToString("F1") + " mm, bend " + SbUnits.LenToMm(diagBend).ToString("F1") + " mm, imprint " + SbUnits.LenToMm(diagImprint).ToString("F1") + " mm";
		diagSoft = (diagSurface = (diagTouch = (diagNodes = (diagTris = 0))));
		diagDeep = (diagBend = (diagImprint = 0f));
		return line;
	}

	internal override Vector3 DisplacementAtVertex(int id)
	{
		if (rowOf == null || id < 0 || id >= rowOf.Length)
		{
			return Vector3.zero;
		}
		int num = rowOf[id];
		if (num < 0 || bindX == null || num >= bindX.Length)
		{
			return Vector3.zero;
		}
		Matrix4x4[] askinCache = region.AskinCache;
		if (askinCache == null || num >= askinCache.Length)
		{
			return world[num];
		}
		ref Matrix4x4 reference = ref askinCache[num];
		float num2 = bindX[num];
		float num3 = bindY[num];
		float num4 = bindZ[num];
		return new Vector3(reference.m00 * num2 + reference.m01 * num3 + reference.m02 * num4, reference.m10 * num2 + reference.m11 * num3 + reference.m12 * num4, reference.m20 * num2 + reference.m21 * num3 + reference.m22 * num4);
	}

	internal override float BlendAtVertex(int id)
	{
		return (rowOf != null && id >= 0 && id < rowOf.Length && rowOf[id] >= 0) ? 1 : 0;
	}
}
