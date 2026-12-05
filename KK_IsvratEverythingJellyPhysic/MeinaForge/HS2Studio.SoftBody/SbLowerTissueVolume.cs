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

	/// <summary>The lattice's own skin displacement, before the contact
	/// imprint - what the next frame's push is measured on.</summary>
	private Vector3[] rawWorld;

	private int[] rowOf;

	private int settingsHash;

	internal float LastMaxMm;

	private float[] bindX;

	private float[] bindY;

	private float[] bindZ;

	private static readonly float unscale = 1f / SbSkin.LowerBindScale;

	internal override bool SolvesAhead => tissue != null;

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
		// Strength from the quick panel, on top of the region's own amount.
		sbLowerParams.Amount = Mathf.Clamp(sbLowerParams.Amount * owner.MeshGain(tissue.Calf ? (tissue.Segment + 2) : 1), 0f, 5f);
		sbLowerParams2.Amount = Mathf.Clamp(sbLowerParams2.Amount * owner.MeshGain(tissue.Calf ? (tissue.Segment + 2) : 2), 0f, 5f);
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
		tissue.PrepareFrame(skin, new SbV3(physicsGravity.x, physicsGravity.y, physicsGravity.z), SbUnits.U, dt);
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

	/// <summary>The butt's inward share of the motion (along the skin's
	/// own normal, in bind space) is kept at the tissue's ButtInward (by
	/// style).</summary>
	private void ButtInwardLess(float[] butt, Vector3[] normal, int n)
	{
		if (butt == null || normal == null)
		{
			return;
		}
		n = Math.Min(n, Math.Min(butt.Length, normal.Length));
		float cut = 1f - tissue.ButtInward;
		for (int i = 0; i < n; i++)
		{
			float share = butt[i];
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
			}
		}
	}

	/// <summary>
	/// The skin where a body touches it lies on that body's surface, exactly:
	/// every skin vertex inside a touching capsule is put on its surface (the
	/// lattice under it was pushed and keeps its own motion; this is the
	/// imprint on top). Deep inside fades out - passing through, as in the
	/// game: full up to 5/7 of Contact > Passes through at, gone at 9/7
	/// (5 and 9 cm at its standard 7 cm). Plain arrays only (worker threads).
	/// </summary>
	private static void Imprint(SbCapsuleSnapshot caps, int bits, Vector3[] pure, Vector3[] disp, int n, float units, float[] butt = null, float buttInward = 1f)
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
		float deep = SbMain.ContactDeepM;
		float num2 = deep * (5f / 7f) * units;
		float num3 = deep * (9f / 7f) * units;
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
				float num8 = ((num7 <= num2) ? 1f : ((num7 >= num3) ? 0f : (1f - (num7 - num2) / (num3 - num2))));
				if (butt != null && k < butt.Length)
				{
					// The butt takes a shallower imprint.
					num8 *= 1f - (1f - buttInward) * butt[k];
				}
				if (!(num8 <= 0f))
				{
					disp[k] += vector8 * (num7 * num8 / num6);
				}
			}
		}
	}

	protected override bool SolveOwn(SbCapsuleSnapshot caps, float dt)
	{
		long timestamp = Stopwatch.GetTimestamp();
		SbShell sbShell = shell;
		float num = 0f;
		int num2 = -1;
		if (tissue != null && rowOf != null)
		{
			if (SbMain.MeshContact && caps != null && caps.Count > 0)
			{
				tissue.ApplyContact(caps, tissue.ArmMode ? SbContactMask.Arms : SbContactMask.Lower, dt, SbUnits.U, SbMain.ContactDeepM, region.PureSkinPosCache, (rawWorld != null && rawWorld.Length == world.Length) ? rawWorld : world);
			}
			else
			{
				tissue.ContactNodes = 0;
			}
			if (!tissue.SleepNow(tissue.ContactNodes > 0))
			{
				tissue.Step(dt);
			}
			Matrix4x4[] askinCache = region.AskinCache;
			int num3 = Math.Min(world.Length, askinCache.Length);
			int num4 = tissue.SkinVertex.Length;
			if (bindX == null || bindX.Length != num4)
			{
				bindX = new float[num4];
				bindY = new float[num4];
				bindZ = new float[num4];
			}
			tissue.ComputeSkin(bindX, bindY, bindZ);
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
			}
			if (rawWorld == null || rawWorld.Length != world.Length)
			{
				rawWorld = new Vector3[world.Length];
			}
			Array.Copy(world, rawWorld, num3);
			if (SbMain.MeshContact && caps != null && caps.Count > 0)
			{
				Imprint(caps, tissue.ArmMode ? SbContactMask.Arms : SbContactMask.Lower, region.PureSkinPosCache, world, num3, SbUnits.U, butt, tissue.ButtInward);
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
