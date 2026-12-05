namespace HS2Studio.SoftBody;

internal sealed class SbChartResult
{
	internal bool Valid;

	internal int CenterLocalIdx = -1;

	internal float[] Geo;

	internal float[] Theta;

	internal float MaxGeodesic;

	internal float BindToWorldScale = 1f;

	internal float MaxGeodesicWorldMm;

	internal float ReachRatio = 1f;

	internal bool UsedEuclideanFallback;

	internal int WeldedVertexCount;

	internal string DiagText = "";
}
