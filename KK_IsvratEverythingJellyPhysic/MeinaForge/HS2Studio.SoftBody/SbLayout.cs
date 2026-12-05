using System.Collections.Generic;
using UnityEngine;

namespace HS2Studio.SoftBody;

internal static class SbLayout
{
	internal static SbChartResult BuildChart(bool isMune, int[] regionVerts, Vector3[] restBindPos, Vector3[] restBindNormal, int[] triangles, Dictionary<int, int> vertToLocal, Vector3 boneOriginBind, Vector3 axisHintBind, bool hasAxisHint, bool[] isCenterCandidate, Vector3 upAnatBind, float bindToWorldScale, string groupKeyForLog)
	{
		SbChartResult sbChartResult = new SbChartResult();
		sbChartResult.BindToWorldScale = ((bindToWorldScale > 1E-09f) ? bindToWorldScale : 1f);
		int num = ((regionVerts != null) ? regionVerts.Length : 0);
		if (num < 16 || restBindPos == null)
		{
			return sbChartResult;
		}
		Vector3 zero = Vector3.zero;
		for (int i = 0; i < num; i++)
		{
			zero += restBindPos[i];
		}
		zero /= (float)num;
		Vector3 vector = (hasAxisHint ? (axisHintBind - boneOriginBind) : (zero - boneOriginBind));
		if (vector.sqrMagnitude < 1E-08f)
		{
			vector = zero - boneOriginBind;
		}
		if (vector.sqrMagnitude < 1E-08f)
		{
			return sbChartResult;
		}
		vector.Normalize();
		int num2 = -1;
		float num3 = float.MinValue;
		for (int j = 0; j < num; j++)
		{
			if (isCenterCandidate == null || isCenterCandidate[j])
			{
				float num4 = Vector3.Dot(restBindPos[j] - boneOriginBind, vector);
				if (num4 > num3)
				{
					num3 = num4;
					num2 = j;
				}
			}
		}
		if (num2 < 0)
		{
			for (int k = 0; k < num; k++)
			{
				float num5 = Vector3.Dot(restBindPos[k] - boneOriginBind, vector);
				if (num5 > num3)
				{
					num3 = num5;
					num2 = k;
				}
			}
		}
		if (num2 < 0)
		{
			return sbChartResult;
		}
		sbChartResult.CenterLocalIdx = num2;
		float eps = 0.0001f / Mathf.Max(1E-06f, sbChartResult.BindToWorldScale);
		int weldedCount;
		int[] array = BuildWeldMap(restBindPos, num, eps, out weldedCount);
		sbChartResult.WeldedVertexCount = weldedCount;
		float[] array2 = Dijkstra(BuildAdjacency(triangles, vertToLocal, num, array), restBindPos, array[num2], num);
		float[] array3 = new float[num];
		int num6 = 0;
		for (int l = 0; l < num; l++)
		{
			array3[l] = array2[array[l]];
			if (array3[l] < float.MaxValue)
			{
				num6++;
			}
		}
		sbChartResult.ReachRatio = ((num > 0) ? ((float)num6 / (float)num) : 0f);
		if (sbChartResult.ReachRatio < 0.9f)
		{
			sbChartResult.UsedEuclideanFallback = true;
			Vector3 b = restBindPos[num2];
			for (int m = 0; m < num; m++)
			{
				array3[m] = Vector3.Distance(restBindPos[m], b);
			}
		}
		float num7 = 0f;
		for (int n = 0; n < num; n++)
		{
			if (array3[n] < float.MaxValue && array3[n] > num7)
			{
				num7 = array3[n];
			}
		}
		if (num7 <= 0f)
		{
			return sbChartResult;
		}
		sbChartResult.MaxGeodesic = num7;
		sbChartResult.MaxGeodesicWorldMm = SbUnits.LenToMm(num7 * sbChartResult.BindToWorldScale);
		sbChartResult.Geo = array3;
		Vector3 vector2 = upAnatBind - Vector3.Dot(upAnatBind, vector) * vector;
		if (vector2.sqrMagnitude < 1E-06f)
		{
			vector2 = Vector3.Cross(vector, Vector3.right);
		}
		if (vector2.sqrMagnitude < 1E-12f)
		{
			vector2 = Vector3.Cross(vector, Vector3.forward);
		}
		vector2.Normalize();
		Vector3 vector3 = Vector3.Cross(vector2, vector);
		vector3 -= Vector3.Dot(vector3, vector) * vector;
		if (vector3.sqrMagnitude < 1E-08f)
		{
			vector3 = Vector3.Cross(vector, vector2);
		}
		vector3.Normalize();
		Vector3 vector4 = restBindPos[num2];
		float[] array4 = new float[num];
		for (int num8 = 0; num8 < num; num8++)
		{
			Vector3 lhs = restBindPos[num8] - vector4;
			lhs -= Vector3.Dot(lhs, vector) * vector;
			array4[num8] = ((lhs.sqrMagnitude > 1E-16f) ? Mathf.Atan2(Vector3.Dot(lhs, vector3), Vector3.Dot(lhs, vector2)) : 0f);
		}
		sbChartResult.Theta = array4;
		sbChartResult.Valid = true;
		sbChartResult.DiagText = groupKeyForLog + " v4 chart layer: method=" + (sbChartResult.UsedEuclideanFallback ? "Euclidean (bind straight-line distance)" : "geodesic (Dijkstra/bind)") + " reach=" + (sbChartResult.ReachRatio * 100f).ToString("F1") + "% (region vertices=" + num + ", welded duplicate vertices=" + sbChartResult.WeldedVertexCount + ") R_max=" + num7.ToString("F5") + "(bind)/" + sbChartResult.MaxGeodesicWorldMm.ToString("F1") + "mm (world) center localIdx=" + num2 + " bind->world ratio=" + sbChartResult.BindToWorldScale.ToString("F4");
		SbMain.LogDetail("[SoftBody] " + sbChartResult.DiagText);
		return sbChartResult;
	}

	private static int[] BuildWeldMap(Vector3[] pos, int m, float eps, out int weldedCount)
	{
		int[] array = new int[m];
		for (int i = 0; i < m; i++)
		{
			array[i] = i;
		}
		weldedCount = 0;
		if (eps <= 0f)
		{
			return array;
		}
		float num = 1f / eps;
		Dictionary<long, List<int>> dictionary = new Dictionary<long, List<int>>(m);
		float num2 = eps * eps;
		for (int j = 0; j < m; j++)
		{
			int num3 = Mathf.FloorToInt(pos[j].x * num);
			int num4 = Mathf.FloorToInt(pos[j].y * num);
			int num5 = Mathf.FloorToInt(pos[j].z * num);
			int num6 = -1;
			for (int k = -1; k <= 1; k++)
			{
				if (num6 >= 0)
				{
					break;
				}
				for (int l = -1; l <= 1; l++)
				{
					if (num6 >= 0)
					{
						break;
					}
					for (int n = -1; n <= 1; n++)
					{
						if (num6 >= 0)
						{
							break;
						}
						if (!dictionary.TryGetValue(CellKey(num3 + k, num4 + l, num5 + n), out var value))
						{
							continue;
						}
						for (int num7 = 0; num7 < value.Count; num7++)
						{
							if ((pos[value[num7]] - pos[j]).sqrMagnitude <= num2)
							{
								num6 = value[num7];
								break;
							}
						}
					}
				}
			}
			if (num6 >= 0)
			{
				array[j] = array[num6];
				weldedCount++;
				continue;
			}
			long key = CellKey(num3, num4, num5);
			if (!dictionary.TryGetValue(key, out var value2))
			{
				value2 = (dictionary[key] = new List<int>(2));
			}
			value2.Add(j);
		}
		return array;
	}

	private static long CellKey(int x, int y, int z)
	{
		return ((long)(x & 0x1FFFFF) << 42) | ((long)(y & 0x1FFFFF) << 21) | (long)(z & 0x1FFFFF);
	}

	private static List<int>[] BuildAdjacency(int[] triangles, Dictionary<int, int> vertToLocal, int m, int[] weldRoot)
	{
		List<int>[] array = new List<int>[m];
		for (int i = 0; i < m; i++)
		{
			array[i] = new List<int>();
		}
		if (triangles == null)
		{
			return array;
		}
		for (int j = 0; j + 2 < triangles.Length; j += 3)
		{
			if (vertToLocal.TryGetValue(triangles[j], out var value) && vertToLocal.TryGetValue(triangles[j + 1], out var value2) && vertToLocal.TryGetValue(triangles[j + 2], out var value3))
			{
				value = weldRoot[value];
				value2 = weldRoot[value2];
				value3 = weldRoot[value3];
				AddEdge(array, value, value2);
				AddEdge(array, value2, value3);
				AddEdge(array, value3, value);
			}
		}
		return array;
	}

	private static void AddEdge(List<int>[] adj, int a, int b)
	{
		if (a != b)
		{
			if (!adj[a].Contains(b))
			{
				adj[a].Add(b);
			}
			if (!adj[b].Contains(a))
			{
				adj[b].Add(a);
			}
		}
	}

	private static float[] Dijkstra(List<int>[] adj, Vector3[] pos, int start, int m)
	{
		float[] array = new float[m];
		bool[] array2 = new bool[m];
		for (int i = 0; i < m; i++)
		{
			array[i] = float.MaxValue;
		}
		array[start] = 0f;
		for (int j = 0; j < m; j++)
		{
			int num = -1;
			float num2 = float.MaxValue;
			for (int k = 0; k < m; k++)
			{
				if (!array2[k] && array[k] < num2)
				{
					num2 = array[k];
					num = k;
				}
			}
			if (num < 0)
			{
				break;
			}
			array2[num] = true;
			List<int> list = adj[num];
			for (int l = 0; l < list.Count; l++)
			{
				int num3 = list[l];
				if (!array2[num3])
				{
					float num4 = array[num] + Vector3.Distance(pos[num], pos[num3]);
					if (num4 < array[num3])
					{
						array[num3] = num4;
					}
				}
			}
		}
		return array;
	}
}
