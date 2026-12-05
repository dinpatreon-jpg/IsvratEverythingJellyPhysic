using UnityEngine;

namespace HS2Studio.SoftBody;

internal sealed class SbOriginalMeshData
{
	internal Mesh SharedOriginalRef;

	internal Transform[] Bones;

	internal Matrix4x4[] Bindposes;

	internal BoneWeight[] Weights;

	internal Vector3[] Vertices;

	internal Vector3[] BaseVertices;

	internal float[] BlendWeights;

	internal Vector3[] Normals;

	internal bool HasNormals;

	internal Vector4[] Tangents;

	internal bool HasTangents;

	internal Vector2[] Uv;

	internal bool HasUv;

	internal int[] Triangles;

	internal int Generation;
}
