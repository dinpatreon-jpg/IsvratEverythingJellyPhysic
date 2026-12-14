using System;
using System.Collections.Generic;
using UnityEngine;

namespace HS2Studio.SoftBody;

internal static class SbShellBuilder
{
	internal static float CfgSpacingMm
	{
		get
		{
			if (SbMain.CfgShellSpacingMm == null)
			{
				return 7f;
			}
			return SbMain.CfgShellSpacingMm.Value;
		}
	}

	internal static int CfgMaxParticles
	{
		get
		{
			if (SbMain.CfgShellMaxParticles == null)
			{
				return 2000;
			}
			return SbMain.CfgShellMaxParticles.Value;
		}
	}

	/// <summary>Where a point's binding weight starts to fade toward the
	/// edge of a part, as a share of its radius (0 at the edge). It decides
	/// the binding's reach only: the drawn motion comes from the volume's
	/// own blend.</summary>
	internal const float CfgEnvelopeStart = 0.6f;

	internal static SbShell Build(SbBulk bulk, SbSkinRegion region, SbChartResult chart, SbOriginalMeshData orig, SbSoftMesh mesh)
	{
		if (chart == null || !chart.Valid || region == null || orig == null)
		{
			return null;
		}
		int num = region.VertIdx.Length;
		float maxGeodesic = chart.MaxGeodesic;
		if (maxGeodesic <= 1E-09f)
		{
			return null;
		}
		Vector2[] array = new Vector2[num];
		float[] geo = chart.Geo;
		float[] theta = chart.Theta;
		for (int i = 0; i < num; i++)
		{
			float num2 = geo[i];
			if (num2 >= float.MaxValue)
			{
				array[i] = new Vector2(float.MaxValue, float.MaxValue);
			}
			else
			{
				array[i] = new Vector2(num2 * Mathf.Cos(theta[i]), num2 * Mathf.Sin(theta[i]));
			}
		}
		List<int> list = new List<int>(num * 4);
		double num3 = 0.0;
		int num4 = 0;
		if (orig.Triangles != null)
		{
			int[] triangles = orig.Triangles;
			for (int j = 0; j + 2 < triangles.Length; j += 3)
			{
				if (region.VertToLocalIdx.TryGetValue(triangles[j], out var value) && region.VertToLocalIdx.TryGetValue(triangles[j + 1], out var value2) && region.VertToLocalIdx.TryGetValue(triangles[j + 2], out var value3) && !(geo[value] >= float.MaxValue) && !(geo[value2] >= float.MaxValue) && !(geo[value3] >= float.MaxValue))
				{
					list.Add(value);
					list.Add(value2);
					list.Add(value3);
					num3 += (double)(region.RestBindPos[value] - region.RestBindPos[value2]).magnitude;
					num3 += (double)(region.RestBindPos[value2] - region.RestBindPos[value3]).magnitude;
					num3 += (double)(region.RestBindPos[value3] - region.RestBindPos[value]).magnitude;
					num4 += 3;
				}
			}
		}
		if (list.Count < 3)
		{
			SbMain.Log.LogInfo("[SoftBody] " + bulk.GroupKey + " could not build chart triangles (0 region triangles)");
			return null;
		}
		float num5 = ((num4 > 0) ? ((float)(num3 / (double)num4)) : (maxGeodesic * 0.05f));
		SbChartLocator sbChartLocator = SbChartLocator.Build(array, list, num5 * 2f);
		if (sbChartLocator == null)
		{
			return null;
		}
		float num6 = Mathf.Max(1f, CfgSpacingMm);
		int num7 = Mathf.Max(64, CfgMaxParticles);
		float num8 = SbUnits.Len(num6 * 0.001f) / Mathf.Max(1E-09f, chart.BindToWorldScale);
		int num9 = 0;
		int num10 = 0;
		int[] array2 = null;
		for (int k = 0; k < 24; k++)
		{
			if (num8 <= 1E-09f)
			{
				num8 = maxGeodesic / 8f;
			}
			int num11 = Mathf.Max(4, Mathf.CeilToInt(Mathf.Sqrt((float)num7 / (float)Math.PI)) * 4);
			num9 = Mathf.Clamp(Mathf.CeilToInt(maxGeodesic / num8), 1, num11);
			if ((float)num9 * num8 < maxGeodesic - 1E-09f)
			{
				num8 = maxGeodesic / (float)num11 * 1.02f;
				continue;
			}
			array2 = new int[num9 + 1];
			array2[0] = 1;
			num10 = 1;
			for (int l = 1; l <= num9; l++)
			{
				float num12 = (float)l * num8;
				int num13 = (array2[l] = Mathf.Max(8, Mathf.RoundToInt((float)Math.PI * 2f * num12 / num8)));
				num10 += num13;
			}
			if (num10 <= num7)
			{
				break;
			}
			num8 *= Mathf.Sqrt((float)num10 / (float)num7) * 1.02f;
		}
		if (array2 == null || num10 < 9)
		{
			return null;
		}
		SbShell sbShell = new SbShell
		{
			Region = region,
			Mesh = mesh,
			IsMune = bulk.IsMune,
			GroupKey = bulk.GroupKey,
			Count = num10,
			MaxGeodesicBind = maxGeodesic,
			SpacingBind = num8,
			SpacingMmUsed = SbUnits.LenToMm(num8 * chart.BindToWorldScale),
			RingCount = num9
		};
		AllocateGeometry(sbShell, num10);
		Vector2[] array3 = new Vector2[num10];
		int[] array4 = new int[num9 + 1];
		int num14 = 0;
		array4[0] = 0;
		sbShell.Pd[0] = 0f;
		sbShell.PTheta[0] = 0f;
		sbShell.PRing[0] = 0;
		array3[0] = Vector2.zero;
		num14 = 1;
		for (int m = 1; m <= num9; m++)
		{
			array4[m] = num14;
			int num15 = array2[m];
			float num16 = (float)m * num8;
			for (int n = 0; n < num15; n++)
			{
				float num17 = (float)Math.PI * 2f * (float)n / (float)num15;
				if (num17 > (float)Math.PI)
				{
					num17 -= (float)Math.PI * 2f;
				}
				sbShell.Pd[num14] = num16;
				sbShell.PTheta[num14] = num17;
				sbShell.PRing[num14] = m;
				array3[num14] = new Vector2(num16 * Mathf.Cos(num17), num16 * Mathf.Sin(num17));
				num14++;
			}
		}
		for (int num18 = 0; num18 < num10; num18++)
		{
			sbShell.PRNorm[num18] = Mathf.Clamp01(sbShell.Pd[num18] / maxGeodesic);
		}
		List<int> list2 = new List<int>(num10 * 6);
		int num19 = array2[1];
		int num20 = array4[1];
		for (int num21 = 0; num21 < num19; num21++)
		{
			list2.Add(0);
			list2.Add(num20 + num21);
			list2.Add(num20 + (num21 + 1) % num19);
		}
		for (int num22 = 2; num22 <= num9; num22++)
		{
			int num23 = array2[num22 - 1];
			int num24 = array2[num22];
			int num25 = array4[num22 - 1];
			int num26 = array4[num22];
			int num27 = 0;
			int num28 = 0;
			while (num27 < num23 || num28 < num24)
			{
				bool flag = num27 < num23 && (num28 >= num24 || (float)(num27 + 1) / (float)num23 <= (float)(num28 + 1) / (float)num24);
				int item = num25 + num27 % num23;
				int item2 = num26 + num28 % num24;
				if (flag)
				{
					list2.Add(item);
					list2.Add(item2);
					list2.Add(num25 + (num27 + 1) % num23);
					num27++;
				}
				else
				{
					list2.Add(item);
					list2.Add(item2);
					list2.Add(num26 + (num28 + 1) % num24);
					num28++;
				}
			}
		}
		sbShell.ShellTri = list2.ToArray();
		sbShell.TriCount = sbShell.ShellTri.Length / 3;
		int num29 = 0;
		for (int num30 = 0; num30 < num10; num30++)
		{
			float b;
			float b2;
			float b3;
			bool inside;
			int num31 = sbChartLocator.Query(array3[num30], out b, out b2, out b3, out inside);
			if (num31 < 0)
			{
				sbShell.B0[num30] = (sbShell.B1[num30] = (sbShell.B2[num30] = chart.CenterLocalIdx));
				sbShell.W0[num30] = 1f;
				sbShell.W1[num30] = (sbShell.W2[num30] = 0f);
				sbShell.PBindPos[num30] = region.RestBindPos[chart.CenterLocalIdx];
				num29++;
				continue;
			}
			sbChartLocator.TriVerts(num31, out var i2, out var i3, out var i4);
			sbShell.B0[num30] = i2;
			sbShell.B1[num30] = i3;
			sbShell.B2[num30] = i4;
			sbShell.W0[num30] = b;
			sbShell.W1[num30] = b2;
			sbShell.W2[num30] = b3;
			if (!inside)
			{
				num29++;
			}
			sbShell.PBindPos[num30] = region.RestBindPos[i2] * b + region.RestBindPos[i3] * b2 + region.RestBindPos[i4] * b3;
		}
		BuildEdges(sbShell);
		float num32 = chart.BindToWorldScale * chart.BindToWorldScale;
		int[] shellTri = sbShell.ShellTri;
		for (int num33 = 0; num33 + 2 < shellTri.Length; num33 += 3)
		{
			Vector3 vector = sbShell.PBindPos[shellTri[num33]];
			Vector3 vector2 = sbShell.PBindPos[shellTri[num33 + 1]];
			float num34 = Vector3.Cross(rhs: sbShell.PBindPos[shellTri[num33 + 2]] - vector, lhs: vector2 - vector).magnitude * 0.5f * num32;
			if (float.IsNaN(num34) || float.IsInfinity(num34) || num34 < 0f)
			{
				num34 = 0f;
			}
			float num35 = num34 / 3f;
			sbShell.PArea[shellTri[num33]] += num35;
			sbShell.PArea[shellTri[num33 + 1]] += num35;
			sbShell.PArea[shellTri[num33 + 2]] += num35;
		}
		sbShell.BindToWorldScale = chart.BindToWorldScale;
		SbChartLocator sbChartLocator2 = SbChartLocator.Build(array3, list2, num8 * 2f);
		float num36 = Mathf.Clamp01(CfgEnvelopeStart);
		float num37 = (float)num9 * num8;
		float d = num37;
		float d2 = num36 * num37;
		int num38 = 0;
		int num39 = 0;
		for (int num40 = 0; num40 < num; num40++)
		{
			sbShell.VtxP0[num40] = (sbShell.VtxP1[num40] = (sbShell.VtxP2[num40] = -1));
			float num41 = geo[num40];
			if (num41 >= float.MaxValue || num41 > num37)
			{
				continue;
			}
			float num42 = Envelope(num41, d2, d);
			if (num42 <= 1E-05f || sbChartLocator2 == null)
			{
				continue;
			}
			float b4;
			float b5;
			float b6;
			bool inside2;
			int num43 = sbChartLocator2.Query(array[num40], out b4, out b5, out b6, out inside2);
			if (num43 < 0)
			{
				int num44 = NearestParticle(sbShell, array[num40]);
				if (num44 >= 0)
				{
					sbShell.VtxP0[num40] = num44;
					sbShell.VtxP1[num40] = num44;
					sbShell.VtxP2[num40] = num44;
					sbShell.VtxW0[num40] = num42;
					sbShell.VtxW1[num40] = 0f;
					sbShell.VtxW2[num40] = 0f;
					sbShell.VtxRescued[num40] = true;
					num38++;
					num39++;
				}
			}
			else
			{
				sbChartLocator2.TriVerts(num43, out var i5, out var i6, out var i7);
				sbShell.VtxP0[num40] = i5;
				sbShell.VtxP1[num40] = i6;
				sbShell.VtxP2[num40] = i7;
				sbShell.VtxW0[num40] = num42 * b4;
				sbShell.VtxW1[num40] = num42 * b5;
				sbShell.VtxW2[num40] = num42 * b6;
				num38++;
			}
		}
		sbShell.BoundVertexCount = num38;
		if (sbShell.Count > 0)
		{
			sbShell.MorphD = new Vector3[sbShell.Count];
		}
		sbShell.PActive = new bool[num10];
		sbShell.PActiveScratch = new bool[num10];
		sbShell.BuildDiagText = bulk.GroupKey + " shell generation: particles=" + num10 + "(rings=" + num9 + " center 1 + outer=" + array2[num9] + ") triangles=" + sbShell.TriCount + " edges=" + sbShell.EdgeCount + " neighbour links=" + ((sbShell.NbrList != null) ? sbShell.NbrList.Length : 0) + " spacing used=" + sbShell.SpacingMmUsed.ToString("F2") + "mm (target " + CfgSpacingMm.ToString("F1") + "mm) R_max=" + chart.MaxGeodesicWorldMm.ToString("F1") + "mm | chart triangles=" + sbChartLocator.TriangleCount + " inverted (sign(den) in minority)=" + sbChartLocator.InvertedTriangleCount + "(" + (sbChartLocator.InvertedRatio * 100f).ToString("F2") + "%) degenerate=" + sbChartLocator.DegenerateTriangleCount + " / inverted shell triangles=" + (sbChartLocator2?.InvertedTriangleCount ?? (-1)) + " | shell->body: particles outside the chart projected to nearest=" + num29 + " / body->shell: bound vertices=" + num38 + "/" + num + "(of which rescued by nearest particle=" + num39 + ")(envelope e(d)=smootherstep 1->0 over d in [" + num36.ToString("F2") + "xR_shell, R_shell]. R_shell=actual outer ring radius=" + SbUnits.LenToMm(num37 * chart.BindToWorldScale).ToString("F1") + "mm)";
		SbMain.LogDetail("[SoftBody] " + sbShell.BuildDiagText);
		return sbShell;
	}

	private static int NearestParticle(SbShell sh, Vector2 p)
	{
		int result = -1;
		float num = float.MaxValue;
		for (int i = 0; i < sh.Count; i++)
		{
			float num2 = sh.Pd[i];
			float f = sh.PTheta[i];
			float num3 = num2 * Mathf.Cos(f) - p.x;
			float num4 = num2 * Mathf.Sin(f) - p.y;
			float num5 = num3 * num3 + num4 * num4;
			if (num5 < num)
			{
				num = num5;
				result = i;
			}
		}
		return result;
	}

	internal static float Envelope(float d, float d0, float d1)
	{
		if (d <= d0)
		{
			return 1f;
		}
		if (d >= d1)
		{
			return 0f;
		}
		float num = (d - d0) / Mathf.Max(1E-09f, d1 - d0);
		return 1f - num * num * num * (num * (num * 6f - 15f) + 10f);
	}

	internal static void AllocateGeometry(SbShell sh, int n)
	{
		sh.Pd = new float[n];
		sh.PTheta = new float[n];
		sh.PRing = new int[n];
		sh.PRNorm = new float[n];
		sh.PBindPos = new Vector3[n];
		sh.B0 = new int[n];
		sh.B1 = new int[n];
		sh.B2 = new int[n];
		sh.W0 = new float[n];
		sh.W1 = new float[n];
		sh.W2 = new float[n];
		sh.X = new Vector3[n];
		sh.Vel = new Vector3[n];
		sh.T = new Vector3[n];
		sh.TPrev = new Vector3[n];
		sh.NT = new Vector3[n];
		sh.Disp = new Vector3[n];
		sh.PArea = new float[n];
		int num = ((sh.Region != null && sh.Region.VertIdx != null) ? sh.Region.VertIdx.Length : 0);
		sh.VtxP0 = new int[num];
		sh.VtxP1 = new int[num];
		sh.VtxP2 = new int[num];
		sh.VtxW0 = new float[num];
		sh.VtxW1 = new float[num];
		sh.VtxW2 = new float[num];
		sh.VtxRescued = new bool[num];
	}

	private static void BuildEdges(SbShell sh)
	{
		int[] shellTri = sh.ShellTri;
		int triCount = sh.TriCount;
		HashSet<long> edgeSeen = new HashSet<long>();
		List<int> list = new List<int>(triCount * 2);
		List<int> list2 = new List<int>(triCount * 2);
		for (int i = 0; i < triCount; i++)
		{
			int num = shellTri[i * 3];
			int num2 = shellTri[i * 3 + 1];
			int num3 = shellTri[i * 3 + 2];
			AddEdge(num, num2, edgeSeen, list, list2);
			AddEdge(num2, num3, edgeSeen, list, list2);
			AddEdge(num3, num, edgeSeen, list, list2);
		}
		sh.EdgeA = list.ToArray();
		sh.EdgeB = list2.ToArray();
		sh.EdgeCount = list.Count;
		int count = sh.Count;
		int[] array = new int[count];
		for (int j = 0; j < sh.EdgeCount; j++)
		{
			array[sh.EdgeA[j]]++;
			array[sh.EdgeB[j]]++;
		}
		sh.NbrStart = new int[count + 1];
		int num4 = 0;
		for (int k = 0; k < count; k++)
		{
			sh.NbrStart[k] = num4;
			num4 += array[k];
		}
		sh.NbrStart[count] = num4;
		sh.NbrList = new int[num4];
		int[] array2 = new int[count];
		for (int l = 0; l < sh.EdgeCount; l++)
		{
			int num5 = sh.EdgeA[l];
			int num6 = sh.EdgeB[l];
			sh.NbrList[sh.NbrStart[num5] + array2[num5]++] = num6;
			sh.NbrList[sh.NbrStart[num6] + array2[num6]++] = num5;
		}
	}

	private static void AddEdge(int a, int b, HashSet<long> edgeSeen, List<int> ea, List<int> eb)
	{
		if (a != b)
		{
			int num = ((a < b) ? a : b);
			int num2 = ((a < b) ? b : a);
			long item = ((long)num << 32) | (uint)num2;
			if (edgeSeen.Add(item))
			{
				ea.Add(num);
				eb.Add(num2);
			}
		}
	}
}
