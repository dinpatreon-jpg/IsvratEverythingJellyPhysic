namespace HS2Studio.SoftBody;

internal sealed class SbObjectScratch
{
	internal int[] Tris = new int[256];

	internal int[] Stack = new int[256];

	internal int[] Map = new int[0];

	internal int[] Stamp = new int[0];

	internal int Now;

	internal SbV3[] V = new SbV3[256];

	internal SbV3[] N = new SbV3[256];

	internal SbV3[] VV = new SbV3[256];

	internal int[] T = new int[768];

	internal float[] Sh = new float[256];

	internal float[] Ps = new float[256];

	internal float[] VH = new float[256];

	internal float[] PH = new float[256];

	internal byte[] F = new byte[256];

	internal readonly float[] Led = new float[12];

	internal readonly SbV3[] Keep = new SbV3[2];

	internal int Objects;

	internal int Triangles;

	internal int Skinned;
}
