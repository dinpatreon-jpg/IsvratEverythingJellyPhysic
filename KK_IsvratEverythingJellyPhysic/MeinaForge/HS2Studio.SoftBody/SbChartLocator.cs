using System;
using System.Collections.Generic;
using UnityEngine;

namespace HS2Studio.SoftBody;

internal sealed class SbChartLocator
{
	private Vector2[] _pts;

	private int[] _tri;

	private int _triCount;

	private float _cell;

	private Vector2 _min;

	private int _nx;

	private int _ny;

	private int[] _cellStart;

	private int[] _cellItems;

	private sbyte[] _triSign;

	private sbyte _majoritySign = 1;

	private int _invertedCount;

	private int _degenerateCount;

	private int[] _seen;

	private int _query;

	private float[] _boxMinX;

	private float[] _boxMinY;

	private float[] _boxMaxX;

	private float[] _boxMaxY;

	internal int TriangleCount => _triCount;

	internal int InvertedTriangleCount => _invertedCount;

	internal int DegenerateTriangleCount => _degenerateCount;

	internal float InvertedRatio
	{
		get
		{
			if (_triCount <= 0)
			{
				return 0f;
			}
			return (float)_invertedCount / (float)_triCount;
		}
	}

	internal static SbChartLocator Build(Vector2[] pts, List<int> triFlat, float cellHint)
	{
		if (pts == null || triFlat == null || triFlat.Count < 3)
		{
			return null;
		}
		SbChartLocator sbChartLocator = new SbChartLocator();
		sbChartLocator._pts = pts;
		sbChartLocator._tri = triFlat.ToArray();
		sbChartLocator._triCount = sbChartLocator._tri.Length / 3;
		Vector2 vector = new Vector2(float.MaxValue, float.MaxValue);
		Vector2 vector2 = new Vector2(float.MinValue, float.MinValue);
		for (int i = 0; i < sbChartLocator._tri.Length; i++)
		{
			Vector2 vector3 = pts[sbChartLocator._tri[i]];
			if (vector3.x < vector.x)
			{
				vector.x = vector3.x;
			}
			if (vector3.y < vector.y)
			{
				vector.y = vector3.y;
			}
			if (vector3.x > vector2.x)
			{
				vector2.x = vector3.x;
			}
			if (vector3.y > vector2.y)
			{
				vector2.y = vector3.y;
			}
		}
		float num = Mathf.Max(1E-06f, vector2.x - vector.x);
		float num2 = Mathf.Max(1E-06f, vector2.y - vector.y);
		float num3 = ((cellHint > 1E-09f) ? cellHint : (Mathf.Max(num, num2) / 32f));
		int num4 = Mathf.Clamp(Mathf.CeilToInt(num / num3) + 1, 1, 192);
		int num5 = Mathf.Clamp(Mathf.CeilToInt(num2 / num3) + 1, 1, 192);
		num3 = Mathf.Max(num / (float)num4, num2 / (float)num5) * 1.0001f;
		if (num3 <= 1E-09f)
		{
			num3 = 1E-09f;
		}
		sbChartLocator._min = vector - new Vector2(num3, num3);
		sbChartLocator._nx = num4 + 2;
		sbChartLocator._ny = num5 + 2;
		sbChartLocator._cell = num3;
		sbChartLocator._triSign = new sbyte[sbChartLocator._triCount];
		int num6 = 0;
		int num7 = 0;
		int num8 = 0;
		for (int j = 0; j < sbChartLocator._triCount; j++)
		{
			Vector2 vector4 = pts[sbChartLocator._tri[j * 3]];
			Vector2 vector5 = pts[sbChartLocator._tri[j * 3 + 1]];
			Vector2 vector6 = pts[sbChartLocator._tri[j * 3 + 2]];
			Vector2 vector7 = vector5 - vector4;
			Vector2 vector8 = vector6 - vector4;
			float num9 = vector7.x * vector8.y - vector8.x * vector7.y;
			if (float.IsNaN(num9) || Mathf.Abs(num9) < 1E-16f)
			{
				sbChartLocator._triSign[j] = 0;
				num8++;
			}
			else if (num9 > 0f)
			{
				sbChartLocator._triSign[j] = 1;
				num6++;
			}
			else
			{
				sbChartLocator._triSign[j] = -1;
				num7++;
			}
		}
		sbChartLocator._majoritySign = (sbyte)((num7 <= num6) ? 1 : (-1));
		sbChartLocator._boxMinX = new float[sbChartLocator._triCount];
		sbChartLocator._boxMinY = new float[sbChartLocator._triCount];
		sbChartLocator._boxMaxX = new float[sbChartLocator._triCount];
		sbChartLocator._boxMaxY = new float[sbChartLocator._triCount];
		for (int k = 0; k < sbChartLocator._triCount; k++)
		{
			Vector2 vector9 = pts[sbChartLocator._tri[k * 3]];
			Vector2 vector10 = pts[sbChartLocator._tri[k * 3 + 1]];
			Vector2 vector11 = pts[sbChartLocator._tri[k * 3 + 2]];
			sbChartLocator._boxMinX[k] = Math.Min(vector9.x, Math.Min(vector10.x, vector11.x));
			sbChartLocator._boxMaxX[k] = Math.Max(vector9.x, Math.Max(vector10.x, vector11.x));
			sbChartLocator._boxMinY[k] = Math.Min(vector9.y, Math.Min(vector10.y, vector11.y));
			sbChartLocator._boxMaxY[k] = Math.Max(vector9.y, Math.Max(vector10.y, vector11.y));
		}
		sbChartLocator._invertedCount = ((sbChartLocator._majoritySign > 0) ? num7 : num6);
		sbChartLocator._degenerateCount = num8;
		int num10 = sbChartLocator._nx * sbChartLocator._ny;
		int[] array = new int[num10];
		for (int l = 0; l < 2; l++)
		{
			if (l == 1)
			{
				sbChartLocator._cellStart = new int[num10 + 1];
				int num11 = 0;
				for (int m = 0; m < num10; m++)
				{
					sbChartLocator._cellStart[m] = num11;
					num11 += array[m];
				}
				sbChartLocator._cellStart[num10] = num11;
				sbChartLocator._cellItems = new int[num11];
				Array.Clear(array, 0, num10);
			}
			for (int n = 0; n < sbChartLocator._triCount; n++)
			{
				Vector2 vector12 = pts[sbChartLocator._tri[n * 3]];
				Vector2 vector13 = pts[sbChartLocator._tri[n * 3 + 1]];
				Vector2 vector14 = pts[sbChartLocator._tri[n * 3 + 2]];
				sbChartLocator.CellOf(new Vector2(Mathf.Min(vector12.x, Mathf.Min(vector13.x, vector14.x)), Mathf.Min(vector12.y, Mathf.Min(vector13.y, vector14.y))), out var x, out var y);
				sbChartLocator.CellOf(new Vector2(Mathf.Max(vector12.x, Mathf.Max(vector13.x, vector14.x)), Mathf.Max(vector12.y, Mathf.Max(vector13.y, vector14.y))), out var x2, out var y2);
				for (int num12 = y; num12 <= y2; num12++)
				{
					for (int num13 = x; num13 <= x2; num13++)
					{
						int num14 = num12 * sbChartLocator._nx + num13;
						if (l == 0)
						{
							array[num14]++;
						}
						else
						{
							sbChartLocator._cellItems[sbChartLocator._cellStart[num14] + array[num14]++] = n;
						}
					}
				}
			}
		}
		return sbChartLocator;
	}

	private void CellOf(Vector2 p, out int x, out int y)
	{
		x = Mathf.Clamp(Mathf.FloorToInt((p.x - _min.x) / _cell), 0, _nx - 1);
		y = Mathf.Clamp(Mathf.FloorToInt((p.y - _min.y) / _cell), 0, _ny - 1);
	}

	internal int Query(Vector2 p, out float b0, out float b1, out float b2, out bool inside)
	{
		b0 = (b1 = (b2 = 0f));
		inside = false;
		if (_triCount <= 0)
		{
			return -1;
		}
		CellOf(p, out var x, out var y);
		int num = -1;
		float num2 = float.MaxValue;
		float num3 = 0f;
		float num4 = 0f;
		float num5 = 0f;
		int num6 = -1;
		float num7 = float.MaxValue;
		float num8 = 0f;
		float num9 = 0f;
		float num10 = 0f;
		int num11 = Mathf.Max(_nx, _ny);
		if (_seen == null || ++_query == int.MaxValue)
		{
			_seen = new int[_triCount];
			_query = 1;
		}
		for (int i = 0; i <= num11 && (num < 0 || !((float)(i - 1) * _cell > num2)); i++)
		{
			int num12 = x - i;
			int num13 = x + i;
			int num14 = y - i;
			int num15 = y + i;
			for (int j = num14; j <= num15; j++)
			{
				if (j < 0 || j >= _ny)
				{
					continue;
				}
				bool flag = j == num14 || j == num15;
				int num16 = ((i == 0 || flag) ? 1 : (num13 - num12));
				if (num16 <= 0)
				{
					num16 = 1;
				}
				for (int k = num12; k <= num13; k += num16)
				{
					if (k < 0 || k >= _nx)
					{
						continue;
					}
					int num17 = j * _nx + k;
					for (int l = _cellStart[num17]; l < _cellStart[num17 + 1]; l++)
					{
						int num18 = _cellItems[l];
						if (_seen[num18] == _query)
						{
							continue;
						}
						_seen[num18] = _query;
						bool flag2 = _triSign[num18] == _majoritySign;
						if (flag2 && Barycentric(p, num18, out var w, out var w2, out var w3) && w >= -1E-05f && w2 >= -1E-05f && w3 >= -1E-05f)
						{
							b0 = Mathf.Max(0f, w);
							b1 = Mathf.Max(0f, w2);
							b2 = Mathf.Max(0f, w3);
							float num19 = b0 + b1 + b2;
							if (num19 > 1E-09f)
							{
								b0 /= num19;
								b1 /= num19;
								b2 /= num19;
							}
							inside = true;
							return num18;
						}
						float num20 = (flag2 ? num2 : num7);
						if (num20 < float.MaxValue)
						{
							double num21 = Math.Max(0.0, Math.Max((double)_boxMinX[num18] - (double)p.x, (double)p.x - (double)_boxMaxX[num18]));
							double num22 = Math.Max(0.0, Math.Max((double)_boxMinY[num18] - (double)p.y, (double)p.y - (double)_boxMaxY[num18]));
							double num23 = Math.Sqrt(num21 * num21 + num22 * num22);
							double num24 = 1E-05 * (Math.Abs((double)p.x) + Math.Abs((double)p.y) + ((double)_boxMaxX[num18] - (double)_boxMinX[num18]) + ((double)_boxMaxY[num18] - (double)_boxMinY[num18])) + 1E-30;
							if (num23 * 0.99999 > (double)num20 + num24)
							{
								continue;
							}
						}
						float num25 = ClosestOnTriangle(p, num18, out w, out w2, out w3);
						if (flag2)
						{
							if (num25 < num2)
							{
								num2 = num25;
								num = num18;
								num3 = w;
								num4 = w2;
								num5 = w3;
							}
						}
						else if (num25 < num7)
						{
							num7 = num25;
							num6 = num18;
							num8 = w;
							num9 = w2;
							num10 = w3;
						}
					}
				}
			}
		}
		if (num >= 0)
		{
			b0 = num3;
			b1 = num4;
			b2 = num5;
			return num;
		}
		if (num6 >= 0)
		{
			b0 = num8;
			b1 = num9;
			b2 = num10;
		}
		return num6;
	}

	internal void TriVerts(int t, out int i0, out int i1, out int i2)
	{
		i0 = _tri[t * 3];
		i1 = _tri[t * 3 + 1];
		i2 = _tri[t * 3 + 2];
	}

	private bool Barycentric(Vector2 p, int t, out float w0, out float w1, out float w2)
	{
		Vector2 vector = _pts[_tri[t * 3]];
		Vector2 vector2 = _pts[_tri[t * 3 + 1]];
		Vector2 vector3 = _pts[_tri[t * 3 + 2]];
		Vector2 vector4 = vector2 - vector;
		Vector2 vector5 = vector3 - vector;
		Vector2 vector6 = p - vector;
		float num = vector4.x * vector5.y - vector5.x * vector4.y;
		w0 = (w1 = (w2 = 0f));
		if (Mathf.Abs(num) < 1E-16f)
		{
			return false;
		}
		float num2 = 1f / num;
		w1 = (vector6.x * vector5.y - vector5.x * vector6.y) * num2;
		w2 = (vector4.x * vector6.y - vector6.x * vector4.y) * num2;
		w0 = 1f - w1 - w2;
		if (!float.IsNaN(w0) && !float.IsNaN(w1))
		{
			return !float.IsNaN(w2);
		}
		return false;
	}

	private float ClosestOnTriangle(Vector2 p, int t, out float w0, out float w1, out float w2)
	{
		Vector2 vector = _pts[_tri[t * 3]];
		Vector2 vector2 = _pts[_tri[t * 3 + 1]];
		Vector2 vector3 = _pts[_tri[t * 3 + 2]];
		float best = float.MaxValue;
		Vector2 bestP = vector;
		ClosestOnSegment(p, vector, vector2, ref best, ref bestP);
		ClosestOnSegment(p, vector2, vector3, ref best, ref bestP);
		ClosestOnSegment(p, vector3, vector, ref best, ref bestP);
		if (!Barycentric(bestP, t, out var w3, out var w4, out var w5))
		{
			w3 = 1f;
			w4 = 0f;
			w5 = 0f;
		}
		w3 = Mathf.Max(0f, w3);
		w4 = Mathf.Max(0f, w4);
		w5 = Mathf.Max(0f, w5);
		float num = w3 + w4 + w5;
		if (num > 1E-09f)
		{
			w3 /= num;
			w4 /= num;
			w5 /= num;
		}
		else
		{
			w3 = 1f;
			w4 = 0f;
			w5 = 0f;
		}
		w0 = w3;
		w1 = w4;
		w2 = w5;
		return best;
	}

	private static void ClosestOnSegment(Vector2 p, Vector2 a, Vector2 b, ref float best, ref Vector2 bestP)
	{
		Vector2 vector = b - a;
		float sqrMagnitude = vector.sqrMagnitude;
		float num = ((sqrMagnitude > 1E-16f) ? Mathf.Clamp01(Vector2.Dot(p - a, vector) / sqrMagnitude) : 0f);
		Vector2 vector2 = a + vector * num;
		float magnitude = (vector2 - p).magnitude;
		if (magnitude < best)
		{
			best = magnitude;
			bestP = vector2;
		}
	}
}
