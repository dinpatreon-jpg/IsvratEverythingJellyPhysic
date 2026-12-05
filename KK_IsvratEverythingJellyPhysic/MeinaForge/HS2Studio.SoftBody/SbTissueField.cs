using System;
using UnityEngine;

namespace HS2Studio.SoftBody;

internal struct SbTissueField
{
	internal SbVolume Volume;

	internal Vector3 Origin;

	internal Vector3 AxisX;

	internal Vector3 AxisY;

	internal Vector3 AxisZ;

	internal float Units;

	internal float LeanX;

	internal float LeanY;

	internal float Inset;

	internal float CenterX;

	internal float CenterY;

	internal SbTissueFlow Flow;

	internal Vector3 DisplacementAtVertex(int id, Vector3 world)
	{
		if (Volume == null)
		{
			return DisplacementAt(world);
		}
		return Volume.DisplacementAtVertex(id);
	}

	internal float BlendWeightAtVertex(int id, Vector3 world)
	{
		if (Volume == null)
		{
			return BlendWeightAt(world);
		}
		return Volume.BlendAtVertex(id);
	}

	internal float BlendWeightAt(Vector3 world)
	{
		Vector3 lhs = (world - Origin) / Units;
		double num = Vector3.Dot(lhs, AxisX) - LeanX * Vector3.Dot(lhs, AxisZ) - CenterX;
		double num2 = 2.4 * num / Flow.RadiusX;
		return (float)Math.Exp(-2.0 * num2 * num2);
	}

	internal Vector3 DisplacementAt(Vector3 world)
	{
		if (Volume != null)
		{
			return Volume.DisplacementAt(world);
		}
		Vector3 lhs = (world - Origin) / Units;
		double num = Vector3.Dot(lhs, AxisZ);
		double num2 = (double)Vector3.Dot(lhs, AxisX) - (double)LeanX * num - (double)CenterX;
		double num3 = (double)Vector3.Dot(lhs, AxisY) - (double)LeanY * num - (double)CenterY;
		double num4 = num - (double)Inset;
		Flow.Map(num2, num3, num4, out var ox, out var oy, out var oz);
		return Units * (AxisX * (float)(ox - num2 + (double)LeanX * (oz - num4)) + AxisY * (float)(oy - num3 + (double)LeanY * (oz - num4)) + AxisZ * (float)(oz - num4));
	}
}
