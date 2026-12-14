using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
#if KKS
using UnityEngine.Rendering;
#endif

namespace MeinaForge.Compatibility;

internal static class MfUnity
{

	internal static string CollisionReuse => "unavailable (Unity 5.6)";

	private static readonly Dictionary<int, int> vertexWrites = new Dictionary<int, int>();

	/// <summary>Whether this plugin can read and write the mesh's data. A
	/// mesh imported with Read/Write off refuses its arrays to scripts.
	/// Koikatsu Sunshine's Unity keeps a skinned mesh's data in memory all
	/// the same and refuses in its managed layer only: there such a mesh is
	/// read and written through the engine's own channel calls (LockedOpen),
	/// and so is this plugin's copy of it. Koikatsu's Unity refuses inside
	/// the engine: there such a mesh stays out (a garment does not follow
	/// the flesh).</summary>
	internal static bool Readable(Mesh mesh)
	{
		if (mesh == null)
		{
			return false;
		}
		if (mesh.isReadable)
		{
			return true;
		}
#if KKS
		return LockedOpen(mesh);
#else
		return false;
#endif
	}

	internal static Vector3[] Vertices(Mesh mesh)
	{
#if KKS
		if (!mesh.isReadable)
		{
			return (LockedRead(mesh, VertexAttribute.Position, 3) as Vector3[]) ?? new Vector3[0];
		}
#endif
		return mesh.vertices;
	}

	internal static Vector3[] Normals(Mesh mesh)
	{
#if KKS
		if (!mesh.isReadable)
		{
			return (LockedRead(mesh, VertexAttribute.Normal, 3) as Vector3[]) ?? new Vector3[0];
		}
#endif
		return mesh.normals;
	}

	internal static Vector4[] Tangents(Mesh mesh)
	{
#if KKS
		if (!mesh.isReadable)
		{
			return (LockedRead(mesh, VertexAttribute.Tangent, 4) as Vector4[]) ?? new Vector4[0];
		}
#endif
		return mesh.tangents;
	}

	internal static Vector2[] Uv(Mesh mesh)
	{
#if KKS
		if (!mesh.isReadable)
		{
			return (LockedRead(mesh, VertexAttribute.TexCoord0, 2) as Vector2[]) ?? new Vector2[0];
		}
#endif
		return mesh.uv;
	}

	internal static void SetUv(Mesh mesh, Vector2[] values)
	{
#if KKS
		if (!mesh.isReadable)
		{
			LockedWrite(mesh, VertexAttribute.TexCoord0, 2, values, (values != null) ? values.Length : 0);
			return;
		}
#endif
		mesh.uv = values;
	}

	internal static int[] Triangles(Mesh mesh, int submesh)
	{
#if KKS
		if (!mesh.isReadable)
		{
			if (!LockedOpen(mesh) || submesh < 0 || submesh >= mesh.subMeshCount || mesh.GetTopology(submesh) != MeshTopology.Triangles)
			{
				return new int[0];
			}
			return readTriangles(mesh, submesh, true) ?? new int[0];
		}
#endif
		return mesh.GetTriangles(submesh);
	}

#if KKS
	private delegate Array ReadChannel(Mesh mesh, VertexAttribute channel, VertexAttributeFormat format, int dim);

	private delegate void WriteChannel(Mesh mesh, VertexAttribute channel, VertexAttributeFormat format, int dim, Array values, int arraySize, int valuesStart, int valuesCount);

	private delegate int[] ReadTriangles(Mesh mesh, int submesh, bool applyBaseVertex);

	private static ReadChannel readChannel;

	private static WriteChannel writeChannel;

	private static ReadTriangles readTriangles;

	private static bool lockedTried;

	/// <summary>Per mesh (instance id) with Read/Write off: whether its data
	/// came out whole through the engine's channel call.</summary>
	private static readonly Dictionary<int, bool> lockedOpen = new Dictionary<int, bool>();

	/// <summary>The engine's own calls behind Mesh.vertices and its
	/// siblings: the public ones ask Mesh.canAccess first, these do not.</summary>
	private static bool ResolveLocked()
	{
		if (lockedTried)
		{
			return readChannel != null;
		}
		lockedTried = true;
		try
		{
			BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
			MethodInfo read = typeof(Mesh).GetMethod("GetAllocArrayFromChannelImpl", flags, null, new Type[3] { typeof(VertexAttribute), typeof(VertexAttributeFormat), typeof(int) }, null);
			MethodInfo write = typeof(Mesh).GetMethod("SetArrayForChannelImpl", flags, null, new Type[7] { typeof(VertexAttribute), typeof(VertexAttributeFormat), typeof(int), typeof(Array), typeof(int), typeof(int), typeof(int) }, null);
			MethodInfo tris = typeof(Mesh).GetMethod("GetTrianglesImpl", flags, null, new Type[2] { typeof(int), typeof(bool) }, null);
			if (read != null && write != null && tris != null)
			{
				ReadChannel r = (ReadChannel)Delegate.CreateDelegate(typeof(ReadChannel), read);
				WriteChannel w = (WriteChannel)Delegate.CreateDelegate(typeof(WriteChannel), write);
				ReadTriangles t = (ReadTriangles)Delegate.CreateDelegate(typeof(ReadTriangles), tris);
				writeChannel = w;
				readTriangles = t;
				readChannel = r;
			}
		}
		catch (Exception)
		{
			readChannel = null;
		}
		return readChannel != null;
	}

	private static bool LockedOpen(Mesh mesh)
	{
		int id = mesh.GetInstanceID();
		bool open;
		if (lockedOpen.TryGetValue(id, out open))
		{
			return open;
		}
		open = false;
		try
		{
			int n = mesh.vertexCount;
			if (n > 0 && ResolveLocked() && mesh.HasVertexAttribute(VertexAttribute.Position))
			{
				Vector3[] probe = readChannel(mesh, VertexAttribute.Position, VertexAttributeFormat.Float32, 3) as Vector3[];
				open = probe != null && probe.Length == n;
			}
		}
		catch (Exception)
		{
			open = false;
		}
		if (lockedOpen.Count > 4096)
		{
			lockedOpen.Clear();
		}
		lockedOpen[id] = open;
		return open;
	}

	private static Array LockedRead(Mesh mesh, VertexAttribute channel, int dim)
	{
		if (!LockedOpen(mesh) || !mesh.HasVertexAttribute(channel))
		{
			return null;
		}
		return readChannel(mesh, channel, VertexAttributeFormat.Float32, dim);
	}

	private static void LockedWrite(Mesh mesh, VertexAttribute channel, int dim, Array values, int count)
	{
		if (LockedOpen(mesh))
		{
			writeChannel(mesh, channel, VertexAttributeFormat.Float32, dim, values, count, 0, count);
		}
	}
#endif

	internal static void SetVertices(Mesh mesh, Vector3[] values, bool fast = true)
	{
#if KKS
		if (!mesh.isReadable)
		{
			LockedWrite(mesh, VertexAttribute.Position, 3, values, (values != null) ? values.Length : 0);
		}
		else
#endif
		mesh.vertices = values;
		int id = mesh.GetInstanceID();
		int n;
		vertexWrites.TryGetValue(id, out n);
		vertexWrites[id] = n + 1;
	}

	/// <summary>How many times this plugin wrote the mesh's vertices (an
	/// upload may be skipped only if nothing else wrote it since).</summary>
	internal static int VertexWrites(Mesh mesh)
	{
		int n;
		return (mesh != null && vertexWrites.TryGetValue(mesh.GetInstanceID(), out n)) ? n : (-1);
	}

	internal static void SetNormals(Mesh mesh, Vector3[] values, bool fast = true)
	{
#if KKS
		if (!mesh.isReadable)
		{
			LockedWrite(mesh, VertexAttribute.Normal, 3, values, (values != null) ? values.Length : 0);
			return;
		}
#endif
		mesh.normals = values;
	}

	internal static void SetTangents(Mesh mesh, Vector4[] values, bool fast = true)
	{
#if KKS
		if (!mesh.isReadable)
		{
			LockedWrite(mesh, VertexAttribute.Tangent, 4, values, (values != null) ? values.Length : 0);
			return;
		}
#endif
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
