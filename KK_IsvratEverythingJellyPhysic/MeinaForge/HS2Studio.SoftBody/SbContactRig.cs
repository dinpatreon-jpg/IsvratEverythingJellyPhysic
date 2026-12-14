using System;
using System.Collections.Generic;
using UnityEngine;

namespace HS2Studio.SoftBody;

internal sealed class SbContactRig
{
	internal readonly List<SbContactSource> Game = new List<SbContactSource>();

	internal Mesh Mesh;

	internal int Bones;

	internal string Note;

	private static readonly Dictionary<SbChara, SbContactRig> rigs = new Dictionary<SbChara, SbContactRig>();

	internal static SbContactRig For(SbChara c)
	{
		if (c == null || c.ChaControl == null)
		{
			return null;
		}
		SkinnedMeshRenderer skinnedMeshRenderer = SbGame.BodyRenderer(c.ChaControl);
		if (rigs.TryGetValue(c, out var value) && value != null && skinnedMeshRenderer != null && value.Mesh == skinnedMeshRenderer.sharedMesh && value.Bones == SbGame.BonesNow(skinnedMeshRenderer).Length)
		{
			return value;
		}
		if (skinnedMeshRenderer == null)
		{
			return value;
		}
		try
		{
			value = Build(c, skinnedMeshRenderer);
		}
		catch (Exception e)
		{
			SbMain.LogThrottledException("SbContactRig.Build", e);
			value = new SbContactRig
			{
				Mesh = skinnedMeshRenderer.sharedMesh,
				Bones = skinnedMeshRenderer.bones.Length
			};
		}
		rigs[c] = value;
		SbMain.LogDetail("[SoftBody] contact: " + c.name + " has " + value.Game.Count + " game colliders" + ((value.Note != null) ? (" (" + value.Note + ")") : ""));
		return value;
	}

	internal static void Forget(SbChara c)
	{
		rigs.Remove(c);
	}

	private static SbContactRig Build(SbChara c, SkinnedMeshRenderer body)
	{
		SbContactRig sbContactRig = new SbContactRig
		{
			Mesh = body.sharedMesh,
			Bones = body.bones.Length
		};
		DynamicBoneCollider[] componentsInChildren = c.ChaControl.GetComponentsInChildren<DynamicBoneCollider>(includeInactive: true);
		foreach (DynamicBoneCollider dynamicBoneCollider in componentsInChildren)
		{
			if (!(dynamicBoneCollider == null) && !SbGame.IsInside(dynamicBoneCollider))
			{
				int side;
				SbContactPart sbContactPart = SbGame.ContactPart(dynamicBoneCollider.name, out side);
				if (sbContactPart != SbContactPart.Other)
				{
					sbContactRig.Game.Add(new SbContactSource
					{
						Db = dynamicBoneCollider,
						Part = sbContactPart,
						Side = side
					});
				}
			}
		}
		return sbContactRig;
	}
}
