using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace HS2Studio.SoftBody;

internal static class SbAuthoredShape
{
	private static readonly FieldInfo Particles = AccessTools.Field(typeof(DynamicBone_Ver02), "Particles");

	private static readonly Action<DynamicBone_Ver02> Init = (Action<DynamicBone_Ver02>)Delegate.CreateDelegate(typeof(Action<DynamicBone_Ver02>), AccessTools.Method(typeof(DynamicBone_Ver02), "InitTransforms"));

	private static readonly Action<DynamicBone_Ver02> ApplyParticles = (Action<DynamicBone_Ver02>)Delegate.CreateDelegate(typeof(Action<DynamicBone_Ver02>), AccessTools.Method(typeof(DynamicBone_Ver02), "ApplyParticlesToTransforms"));

	private static SbV3 V(Vector3 value)
	{
		return new SbV3(value.x, value.y, value.z);
	}

	internal static void Apply(SbBulk bulk)
	{
		DynamicBone_Ver02 source = bulk.Source;
		if (!(Particles.GetValue(source) is List<DynamicBone_Ver02.Particle> { Count: not 0 } list))
		{
			return;
		}
		Init(source);
		int count = list.Count;
		// The game's own gravity, elasticity and stiffness (another plugin's
		// in the DynamicBone are for when it runs: the part off here).
		SbBreastPhysicsController.GameValues(bulk, list);
		float[] elasticity = bulk.GameElasticity;
		float[] stiffness = bulk.GameStiffness;
		SbAuthoredShapeState sbAuthoredShapeState = bulk.AuthoredShape;
		if (sbAuthoredShapeState == null || sbAuthoredShapeState.Position.Length != count)
		{
			SbAuthoredShapeState sbAuthoredShapeState2 = sbAuthoredShapeState;
			// Another chain of bones starts the tissue again; taking the part
			// over from the game's own pose (an empty state) does not. The
			// game's values in the DynamicBone (gravity, force, elasticity,
			// stiffness, weight) are not a reason: they only change the shape
			// at rest below, which the tissue follows as it follows the body.
			// A Timeline track on them (KKPE's breast gravity or force)
			// changes them every frame: a start again on each change would
			// hold the breast still and its contact empty while it plays.
			if ((sbAuthoredShapeState2 == null || sbAuthoredShapeState2.Position.Length != 0) && bulk.Tissue != null)
			{
				bulk.Tissue.Ready = false;
			}
			sbAuthoredShapeState = new SbAuthoredShapeState
			{
				Position = new Vector3[count],
				SavedPosition = new Vector3[count],
				SavedPrevious = new Vector3[count],
				Rest = new Vector3[count],
				Offset = new Vector3[count],
				Matrix = new Matrix4x4[count],
				Inverse = new Matrix4x4[count],
				Length = new float[count]
			};
			if (sbAuthoredShapeState2 != null)
			{
				sbAuthoredShapeState.GameOwned = sbAuthoredShapeState2.GameOwned;
				sbAuthoredShapeState.OwnerChanges = sbAuthoredShapeState2.OwnerChanges;
			}
			bulk.AuthoredShape = sbAuthoredShapeState;
		}
		if (sbAuthoredShapeState.GameOwned)
		{
			sbAuthoredShapeState.GameOwned = false;
			sbAuthoredShapeState.OwnerChanges++;
		}
		sbAuthoredShapeState.ReferenceOrigin = bulk.DrivenBone.position;
		sbAuthoredShapeState.ReferenceRotation = bulk.DrivenBone.rotation;
		sbAuthoredShapeState.NativeGravity = Vector3.zero;
		sbAuthoredShapeState.TipEdit = Vector3.zero;
		SbGroupSettings groupSettings = bulk.Owner.GetGroupSettings(bulk.IsMune);
		bool flag2 = SbRegions.Volume(bulk.RegionId) && !SbRestShape.Neutral(groupSettings.ShapeLiftDeg, groupSettings.ShapeOutDeg, groupSettings.ShapeDepthPct);
		bool flag3 = source.GetWeight() > 0f;
		if (!flag3 && !flag2)
		{
			return;
		}
		Vector3 position = list[0].Transform.position;
		float num = ((source.Root != null) ? Mathf.Abs(source.Root.lossyScale.x) : 1f);
		Vector3 vector = (flag3 ? bulk.GameGravity : Vector3.zero);
		sbAuthoredShapeState.NativeGravity = ((num > 1E-08f) ? vector : Vector3.zero);
		Quaternion rotation = bulk.DrivenBone.rotation;
		Vector3 bx = rotation * bulk.MorphAxisXLocal;
		Vector3 by = rotation * bulk.MorphAxisYLocal;
		Vector3 bz = rotation * bulk.MorphAxisZLocal;
		vector *= num;
		float weight = source.GetWeight();
		for (int i = 0; i < count; i++)
		{
			DynamicBone_Ver02.Particle particle = list[i];
			if (particle.Transform != null)
			{
				Matrix4x4 localToWorldMatrix = particle.Transform.localToWorldMatrix;
				localToWorldMatrix.m03 -= position.x;
				localToWorldMatrix.m13 -= position.y;
				localToWorldMatrix.m23 -= position.z;
				sbAuthoredShapeState.Matrix[i] = localToWorldMatrix;
				sbAuthoredShapeState.Inverse[i] = localToWorldMatrix.inverse;
				sbAuthoredShapeState.Rest[i] = new Vector3(localToWorldMatrix.m03, localToWorldMatrix.m13, localToWorldMatrix.m23);
			}
			else
			{
				sbAuthoredShapeState.Rest[i] = sbAuthoredShapeState.Matrix[particle.ParentIndex].MultiplyPoint3x4(particle.EndOffset);
			}
			sbAuthoredShapeState.Position[i] = sbAuthoredShapeState.Rest[i];
			if (particle.ParentIndex >= 0)
			{
				sbAuthoredShapeState.Length[i] = ((particle.Transform != null) ? (sbAuthoredShapeState.Rest[i] - sbAuthoredShapeState.Rest[particle.ParentIndex]).magnitude : (particle.EndOffset.magnitude * num));
				sbAuthoredShapeState.Offset[i] = sbAuthoredShapeState.Matrix[particle.ParentIndex].MultiplyVector((particle.Transform != null) ? particle.LocalPosition : particle.EndOffset);
			}
		}
		if (!flag3)
		{
			sbAuthoredShapeState.ResidualMm = 0f;
			ShapeAndPose(bulk, sbAuthoredShapeState, source, list, count, position, groupSettings, bx, by, bz, flag2);
			return;
		}
		float num3 = 0f;
		for (int j = 0; j < 256; j++)
		{
			num3 = 0f;
			for (int k = 1; k < count; k++)
			{
				DynamicBone_Ver02.Particle particle2 = list[k];
				int parentIndex = particle2.ParentIndex;
				if (parentIndex >= 0)
				{
					Vector3 vector2 = sbAuthoredShapeState.Position[k];
					Vector3 vector3 = vector2 + vector;
					Vector3 vector4 = sbAuthoredShapeState.Position[parentIndex] + sbAuthoredShapeState.Offset[k];
					float num4 = Mathf.Lerp(1f, stiffness[k], weight);
					vector3 += (vector4 - vector3) * elasticity[k];
					float maxLength = sbAuthoredShapeState.Length[k] * (1f - num4) * 2f;
					if (num4 > 0f)
					{
						vector3 = vector4 + Vector3.ClampMagnitude(vector3 - vector4, maxLength);
					}
					Vector3 vector5 = sbAuthoredShapeState.Position[parentIndex] - vector3;
					float magnitude = vector5.magnitude;
					if (magnitude > 0f)
					{
						float num5 = (magnitude - sbAuthoredShapeState.Length[k]) / magnitude;
						vector3 += vector5 * (num5 - Mathf.Clamp(num5, particle2.KeepLengthLimitMin, particle2.KeepLengthLimitMax));
					}
					if (particle2.Transform != null && particle2.IsMoveLimit)
					{
						Vector3 v = sbAuthoredShapeState.Inverse[k].MultiplyVector(vector3 - vector4);
						v.x = Mathf.Clamp(v.x, particle2.MoveLimitMin.x, particle2.MoveLimitMax.x);
						v.y = Mathf.Clamp(v.y, particle2.MoveLimitMin.y, particle2.MoveLimitMax.y);
						v.z = Mathf.Clamp(v.z, particle2.MoveLimitMin.z, particle2.MoveLimitMax.z);
						vector3 = vector4 + sbAuthoredShapeState.Matrix[k].MultiplyVector(v);
					}
					num3 = Mathf.Max(num3, (vector3 - vector2).sqrMagnitude);
					sbAuthoredShapeState.Position[k] = vector3;
				}
			}
			if (j >= 7 && num3 < 1E-12f)
			{
				break;
			}
		}
		sbAuthoredShapeState.ResidualMm = SbUnits.LenToMm(Mathf.Sqrt(num3));
		ShapeAndPose(bulk, sbAuthoredShapeState, source, list, count, position, groupSettings, bx, by, bz, flag2);
	}

	internal static void GamePose(SbBulk bulk)
	{
		if (!(bulk.DrivenBone == null))
		{
			SbAuthoredShapeState sbAuthoredShapeState = bulk.AuthoredShape;
			if (sbAuthoredShapeState == null)
			{
				sbAuthoredShapeState = (bulk.AuthoredShape = new SbAuthoredShapeState
				{
					Position = new Vector3[0],
					SavedPosition = new Vector3[0],
					SavedPrevious = new Vector3[0],
					Rest = new Vector3[0],
					Offset = new Vector3[0],
					Matrix = new Matrix4x4[0],
					Inverse = new Matrix4x4[0],
					Length = new float[0]
				});
			}
			if (!sbAuthoredShapeState.GameOwned)
			{
				sbAuthoredShapeState.GameOwned = true;
				sbAuthoredShapeState.OwnerChanges++;
			}
			sbAuthoredShapeState.ReferenceOrigin = bulk.DrivenBone.position;
			sbAuthoredShapeState.ReferenceRotation = bulk.DrivenBone.rotation;
			sbAuthoredShapeState.NativeGravity = Vector3.zero;
			sbAuthoredShapeState.TipEdit = Vector3.zero;
			sbAuthoredShapeState.ResidualMm = 0f;
		}
	}

	private static void ShapeAndPose(SbBulk bulk, SbAuthoredShapeState s, DynamicBone_Ver02 db, List<DynamicBone_Ver02.Particle> particles, int n, Vector3 origin, SbGroupSettings g, Vector3 bx, Vector3 by, Vector3 bz, bool shaped)
	{
		if (shaped)
		{
			float side = OutwardSide(bulk, s, bx);
			for (int i = 1; i < n; i++)
			{
				SbV3 sbV = SbRestShape.Edit(V(s.Rest[i]), V(bx), V(by), V(bz), g.ShapeLiftDeg, g.ShapeOutDeg, g.ShapeDepthPct, side);
				Vector3 vector = new Vector3(sbV.x, sbV.y, sbV.z);
				s.Position[i] += vector;
				if (i == n - 1)
				{
					s.TipEdit = vector;
				}
			}
		}
		for (int j = 0; j < n; j++)
		{
			s.SavedPosition[j] = particles[j].Position;
			s.SavedPrevious[j] = particles[j].PrevPosition;
			particles[j].Position = origin + s.Position[j];
		}
		try
		{
			ApplyParticles(db);
		}
		finally
		{
			for (int k = 0; k < n; k++)
			{
				particles[k].Position = s.SavedPosition[k];
				particles[k].PrevPosition = s.SavedPrevious[k];
			}
		}
	}

	private static float OutwardSide(SbBulk bulk, SbAuthoredShapeState s, Vector3 bx)
	{
		SbRegionUnit sbRegionUnit = ((bulk.Owner != null) ? bulk.Owner.MuneUnit : null);
		SbBulk sbBulk = ((sbRegionUnit == null) ? null : ((sbRegionUnit.Left == bulk) ? sbRegionUnit.Right : ((sbRegionUnit.Right == bulk) ? sbRegionUnit.Left : null)));
		if (sbBulk != null && sbBulk.Source != null && sbBulk.Source.Root != null && bulk.Source.Root != null)
		{
			float num = Vector3.Dot(bx, bulk.Source.Root.position - sbBulk.Source.Root.position);
			if (Mathf.Abs(num) > 1E-05f * SbUnits.U)
			{
				s.OutwardSign = ((num > 0f) ? 1f : (-1f));
			}
		}
		if (s.OutwardSign == 0f)
		{
			if (!bulk.IsLeft)
			{
				return 1f;
			}
			return -1f;
		}
		return s.OutwardSign;
	}
}
