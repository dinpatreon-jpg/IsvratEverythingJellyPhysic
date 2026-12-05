using System.Collections.Generic;
using UnityEngine;

namespace MeinaForge.Compatibility;

internal static class MfUnity
{

	internal static string CollisionReuse => "unavailable (Unity 5.6)";

	private static readonly Dictionary<int, int> vertexWrites = new Dictionary<int, int>();

	internal static void SetVertices(Mesh mesh, Vector3[] values, bool fast = true)
	{
		mesh.vertices = values;
		int id = mesh.GetInstanceID();
		int n;
		vertexWrites.TryGetValue(id, out n);
		vertexWrites[id] = n + 1;
	}

	/// <summary>How many times this plugin wrote the mesh's vertices (1.0.7:
	/// an upload may be skipped only if nothing else wrote it since).</summary>
	internal static int VertexWrites(Mesh mesh)
	{
		int n;
		return (mesh != null && vertexWrites.TryGetValue(mesh.GetInstanceID(), out n)) ? n : (-1);
	}

	internal static void SetNormals(Mesh mesh, Vector3[] values, bool fast = true)
	{
		mesh.normals = values;
	}

	internal static void SetTangents(Mesh mesh, Vector4[] values, bool fast = true)
	{
		mesh.tangents = values;
	}

	internal static bool SetBounds(Mesh mesh, IList<Vector3> vertices)
	{
		if (mesh == null || vertices == null)
		{
			return false;
		}
		float num = float.MaxValue;
		float num2 = float.MaxValue;
		float num3 = float.MaxValue;
		float num4 = float.MinValue;
		float num5 = float.MinValue;
		float num6 = float.MinValue;
		bool flag = false;
		int i = 0;
		for (int count = vertices.Count; i < count; i++)
		{
			Vector3 vector = vertices[i];
			if (vector.x >= -1000000f && vector.x <= 1000000f && vector.y >= -1000000f && vector.y <= 1000000f && vector.z >= -1000000f && vector.z <= 1000000f)
			{
				if (vector.x < num)
				{
					num = vector.x;
				}
				if (vector.x > num4)
				{
					num4 = vector.x;
				}
				if (vector.y < num2)
				{
					num2 = vector.y;
				}
				if (vector.y > num5)
				{
					num5 = vector.y;
				}
				if (vector.z < num3)
				{
					num3 = vector.z;
				}
				if (vector.z > num6)
				{
					num6 = vector.z;
				}
				flag = true;
			}
		}
		if (!flag)
		{
			return false;
		}
		Bounds bounds = default(Bounds);
		bounds.SetMinMax(new Vector3(num, num2, num3), new Vector3(num4, num5, num6));
		mesh.bounds = bounds;
		return true;
	}
}
