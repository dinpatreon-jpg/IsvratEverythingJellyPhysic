using System;

namespace HS2Studio.SoftBody;

internal sealed class SbGuardRows
{
	internal SbV3[] Disp;

	internal SbGuardEntry[] Entries;

	internal int[] Start;

	internal int[] Center;

	internal float[] Scale;

	internal float[] Den;

	internal float[] Sum;

	internal double[] DispWide;

	internal double[] WeightWide;

	internal int[] Id3;

	private int rows;

	private int entries;

	internal SbGuardRows(int nodes, int rowCount)
	{
		Disp = new SbV3[nodes];
		Start = new int[rowCount + 1];
		Center = new int[rowCount];
		Scale = new float[rowCount];
		Den = new float[rowCount];
		Sum = new float[rowCount];
		Entries = new SbGuardEntry[0];
		DispWide = new double[3 * nodes];
		WeightWide = new double[0];
		Id3 = new int[0];
	}

	internal void Add(int[] ids, float[] weights, int center, float scale, float den, float sum)
	{
		if (Entries.Length < entries + ids.Length)
		{
			int newSize = Math.Max(entries + ids.Length, Entries.Length * 2);
			Array.Resize(ref Entries, newSize);
			Array.Resize(ref WeightWide, newSize);
			Array.Resize(ref Id3, newSize);
		}
		for (int i = 0; i < ids.Length; i++)
		{
			Entries[entries + i].Id = ids[i];
			Entries[entries + i].W = weights[i];
			Id3[entries + i] = 3 * ids[i];
			WeightWide[entries + i] = weights[i];
		}
		Start[rows] = entries;
		Center[rows] = center;
		Scale[rows] = scale;
		Den[rows] = den;
		Sum[rows] = sum;
		entries += ids.Length;
		rows++;
		Start[rows] = entries;
	}
}
