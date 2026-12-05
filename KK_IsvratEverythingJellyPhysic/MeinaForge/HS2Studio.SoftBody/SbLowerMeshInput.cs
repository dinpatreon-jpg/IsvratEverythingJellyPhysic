namespace HS2Studio.SoftBody;

internal sealed class SbLowerMeshInput
{
	internal SbV3[] Vertices;

	internal SbV3[] Normals;

	internal int[] BoneIndex;

	internal float[] BoneWeight;

	internal string[] BoneNames;

	internal SbV3[] BoneOrigin;

	internal int[] Triangles;

	internal bool[] LowerBones;
}
