using System;
using System.Collections.Generic;

namespace HS2Studio.SoftBody;

internal static class SbBoundaryWeights
{
	private struct Edge
	{
		internal int To;

		internal float Length;

		internal Edge(int to, float length)
		{
			To = to;
			Length = length;
		}
	}

	internal static float[] Build(float[] xyz, int[] triangles, int[] representative, bool[] bound, float width)
	{
		int num = bound.Length;
		List<Edge>[] array = new List<Edge>[num];
		for (int i = 0; i + 2 < triangles.Length; i += 3)
		{
			for (int j = 0; j < 3; j++)
			{
				int num2 = representative[triangles[i + j]];
				int num3 = representative[triangles[i + (j + 1) % 3]];
				if (num2 != num3)
				{
					int num4 = num2 * 3;
					int num5 = num3 * 3;
					float num6 = xyz[num4] - xyz[num5];
					float num7 = xyz[num4 + 1] - xyz[num5 + 1];
					float num8 = xyz[num4 + 2] - xyz[num5 + 2];
					float length = (float)Math.Sqrt(num6 * num6 + num7 * num7 + num8 * num8);
					if (array[num2] == null)
					{
						array[num2] = new List<Edge>();
					}
					if (array[num3] == null)
					{
						array[num3] = new List<Edge>();
					}
					array[num2].Add(new Edge(num3, length));
					array[num3].Add(new Edge(num2, length));
				}
			}
		}
		float[] array2 = new float[num];
		bool[] array3 = new bool[num];
		Queue<int> queue = new Queue<int>();
		for (int k = 0; k < num; k++)
		{
			array2[k] = (bound[k] ? width : 0f);
			if (representative[k] == k && !bound[k] && array[k] != null)
			{
				queue.Enqueue(k);
				array3[k] = true;
			}
		}
		while (queue.Count > 0)
		{
			int num9 = queue.Dequeue();
			array3[num9] = false;
			List<Edge> list = array[num9];
			if (list == null)
			{
				continue;
			}
			for (int l = 0; l < list.Count; l++)
			{
				int to = list[l].To;
				float num10 = array2[num9] + list[l].Length;
				if (!(num10 >= array2[to]))
				{
					array2[to] = num10;
					if (!array3[to])
					{
						queue.Enqueue(to);
						array3[to] = true;
					}
				}
			}
		}
		float[] array4 = new float[num];
		for (int m = 0; m < num; m++)
		{
			float val = ((width > 0f) ? (array2[representative[m]] / width) : (bound[m] ? 1f : 0f));
			val = Math.Max(0f, Math.Min(1f, val));
			array4[m] = val * val * (3f - 2f * val);
		}
		return array4;
	}

	internal static float[] Paths(float[] xyz, int[] triangles, int[] representative, bool[] bound, out int[] parent, out float[] parentLength, out int[] deeper, out float[] deeperLength)
	{
		int num = bound.Length;
		List<Edge>[] array = new List<Edge>[num];
		for (int i = 0; i + 2 < triangles.Length; i += 3)
		{
			for (int j = 0; j < 3; j++)
			{
				int num2 = representative[triangles[i + j]];
				int num3 = representative[triangles[i + (j + 1) % 3]];
				if (num2 != num3)
				{
					int num4 = num2 * 3;
					int num5 = num3 * 3;
					float num6 = xyz[num4] - xyz[num5];
					float num7 = xyz[num4 + 1] - xyz[num5 + 1];
					float num8 = xyz[num4 + 2] - xyz[num5 + 2];
					float length = (float)Math.Sqrt(num6 * num6 + num7 * num7 + num8 * num8);
					if (array[num2] == null)
					{
						array[num2] = new List<Edge>();
					}
					if (array[num3] == null)
					{
						array[num3] = new List<Edge>();
					}
					array[num2].Add(new Edge(num3, length));
					array[num3].Add(new Edge(num2, length));
				}
			}
		}
		float[] array2 = new float[num];
		parent = new int[num];
		parentLength = new float[num];
		deeper = new int[num];
		deeperLength = new float[num];
		bool[] array3 = new bool[num];
		Queue<int> queue = new Queue<int>();
		for (int k = 0; k < num; k++)
		{
			array2[k] = (bound[k] ? float.MaxValue : 0f);
			parent[k] = -1;
			deeper[k] = -1;
			if (representative[k] == k && !bound[k] && array[k] != null)
			{
				queue.Enqueue(k);
				array3[k] = true;
			}
		}
		while (queue.Count > 0)
		{
			int num9 = queue.Dequeue();
			array3[num9] = false;
			List<Edge> list = array[num9];
			if (list == null)
			{
				continue;
			}
			for (int l = 0; l < list.Count; l++)
			{
				int to = list[l].To;
				float num10 = array2[num9] + list[l].Length;
				if (!(num10 >= array2[to]))
				{
					array2[to] = num10;
					parent[to] = num9;
					parentLength[to] = list[l].Length;
					if (!array3[to])
					{
						queue.Enqueue(to);
						array3[to] = true;
					}
				}
			}
		}
		for (int m = 0; m < num; m++)
		{
			List<Edge> list2 = array[m];
			if (list2 == null || !bound[m])
			{
				continue;
			}
			float num11 = -1f;
			for (int n = 0; n < list2.Count; n++)
			{
				int to2 = list2[n].To;
				if (bound[to2] && array2[to2] != float.MaxValue && !(array2[to2] <= num11))
				{
					num11 = array2[to2];
					deeper[m] = to2;
					deeperLength[m] = list2[n].Length;
				}
			}
		}
		return array2;
	}
}
