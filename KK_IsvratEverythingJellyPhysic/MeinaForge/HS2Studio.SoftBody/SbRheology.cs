using System;
using System.Collections.Generic;

namespace HS2Studio.SoftBody;

internal sealed class SbRheology
{
	private readonly SbVolumeCore core;

	private readonly int[] a;

	private readonly int[] b;

	private readonly float[] length;

	private readonly float[] volume;

	private readonly double[] memory;

	private readonly double[] lambda;

	private readonly double[] slowMemory;

	private readonly double[] effectiveMemory;

	private readonly double[] compliance;

	private readonly double[] fastRetention;

	private readonly double[] slowRetention;

	internal readonly float[] MaterialScale;

	internal readonly float[] TimeScale;

	internal readonly float[] FastTime;

	internal readonly float[] SlowTime;

	internal readonly float[] SlowFraction;

	internal bool Distributed;

	internal float Modulus;

	internal float RelaxationTime = 0.08f;

	internal float MaxStrain;

	internal float MaxStress;

	internal SbRheology(SbVolumeCore c)
	{
		core = c;
		int num = c.Edges.Length / 2;
		a = new int[num];
		b = new int[num];
		length = new float[num];
		volume = new float[num];
		memory = new double[num];
		lambda = new double[num];
		MaterialScale = new float[num];
		TimeScale = new float[num];
		for (int i = 0; i < num; i++)
		{
			MaterialScale[i] = (TimeScale[i] = 1f);
		}
		slowMemory = new double[num];
		effectiveMemory = new double[num];
		compliance = new double[num];
		fastRetention = new double[num];
		slowRetention = new double[num];
		FastTime = new float[num];
		SlowTime = new float[num];
		SlowFraction = new float[num];
		for (int j = 0; j < num; j++)
		{
			FastTime[j] = 0.02f;
			SlowTime[j] = 0.14f;
			SlowFraction[j] = 0.5f;
		}
		Dictionary<long, int> dictionary = new Dictionary<long, int>();
		for (int k = 0; k < num; k++)
		{
			a[k] = c.Edges[2 * k];
			b[k] = c.Edges[2 * k + 1];
			dictionary[((long)a[k] << 32) | (uint)b[k]] = k;
		}
		SbVolumeCore.Tet[] tets = c.Tets;
		for (int l = 0; l < tets.Length; l++)
		{
			SbVolumeCore.Tet tet = tets[l];
			int[] array = new int[4] { tet.A, tet.B, tet.C, tet.D };
			for (int m = 0; m < 4; m++)
			{
				for (int n = m + 1; n < 4; n++)
				{
					int num2 = Math.Min(array[m], array[n]);
					int num3 = Math.Max(array[m], array[n]);
					volume[dictionary[((long)num2 << 32) | (uint)num3]] += tet.Volume / 6f;
				}
			}
		}
		Refit();
	}

	internal void SetMaterialProfile(float[] region, float amount)
	{
		for (int i = 0; i < a.Length; i++)
		{
			MaterialScale[i] = (float)Math.Exp(1.4 * (double)amount * (double)(region[i] - 0.5f));
			TimeScale[i] = (float)Math.Exp(1.2 * (double)amount * (double)(region[i] - 0.5f));
		}
		NormalizeMaterial();
	}

	internal void NormalizeMaterial()
	{
		double num = 0.0;
		double num2 = 0.0;
		for (int i = 0; i < a.Length; i++)
		{
			if (core.InvMass[a[i]] + core.InvMass[b[i]] != 0f)
			{
				num += (double)(volume[i] * MaterialScale[i]);
				num2 += (double)volume[i];
			}
		}
		float num3 = ((num2 > 0.0) ? ((float)(num / num2)) : 1f);
		for (int j = 0; j < a.Length; j++)
		{
			MaterialScale[j] /= num3;
		}
	}

	internal void Refit()
	{
		for (int i = 0; i < a.Length; i++)
		{
			length[i] = (float)Math.Sqrt((core.Rest[b[i]] - core.Rest[a[i]]).Sqr);
		}
	}

	internal void Reset()
	{
		Array.Clear(memory, 0, memory.Length);
		Array.Clear(slowMemory, 0, slowMemory.Length);
		Array.Clear(lambda, 0, lambda.Length);
	}

	internal double[] Save()
	{
		double[] array = new double[memory.Length * 2];
		Array.Copy(memory, array, memory.Length);
		Array.Copy(slowMemory, 0, array, memory.Length, memory.Length);
		return array;
	}

	internal void Restore(double[] state)
	{
		Array.Copy(state, memory, memory.Length);
		Array.Copy(state, memory.Length, slowMemory, 0, memory.Length);
	}

	internal static double Retention(double strain, float h, float relaxationTime)
	{
		double num = strain * strain;
		double num2 = Math.Max(0.005, relaxationTime) * (1.0 + 4.0 * num / (num + 0.04));
		return Math.Exp((double)(0f - h) / num2);
	}

	internal static double StrainCoordinate(double strain, out double derivative)
	{
		double num = strain * strain;
		double num2 = num + 0.04;
		derivative = 0.1 + 0.9 * num / num2 + 0.072 * num / (num2 * num2);
		return strain * (0.1 + 0.9 * num / num2);
	}

	internal void Begin(float h)
	{
		Array.Clear(lambda, 0, lambda.Length);
		MaxStrain = (MaxStress = 0f);
		if (Distributed)
		{
			if (Modulus <= 0f)
			{
				return;
			}
			for (int i = 0; i < a.Length; i++)
			{
				if (!(length[i] < 1E-06f) && core.InvMass[a[i]] + core.InvMass[b[i]] != 0f)
				{
					double num = FastTime[i] / (FastTime[i] + h);
					double num2 = SlowTime[i] / (SlowTime[i] + h);
					fastRetention[i] = num;
					slowRetention[i] = num2;
					double num3 = (double)(1f - SlowFraction[i]) * num;
					double num4 = (double)SlowFraction[i] * num2;
					effectiveMemory[i] = (num3 * memory[i] + num4 * slowMemory[i]) / (num3 + num4);
					compliance[i] = ((Modulus > 0f) ? (1.0 / ((double)(Modulus * MaterialScale[i] * volume[i]) * (num3 + num4))) : 0.0);
				}
			}
			return;
		}
		for (int j = 0; j < a.Length; j++)
		{
			if (!(length[j] < 1E-06f) && core.InvMass[a[j]] + core.InvMass[b[j]] != 0f)
			{
				float num5 = core.X[b[j]].x - core.X[a[j]].x;
				float num6 = core.X[b[j]].y - core.X[a[j]].y;
				float num7 = core.X[b[j]].z - core.X[a[j]].z;
				double num8 = Math.Sqrt(num5 * num5 + num6 * num6 + num7 * num7) / (double)length[j] - 1.0;
				double derivative;
				double num9 = ((core.ModalDecayRate >= 0f) ? StrainCoordinate(num8, out derivative) : num8);
				memory[j] = ((Modulus <= 0f) ? num9 : (num9 + (memory[j] - num9) * Retention(num8, h, RelaxationTime * TimeScale[j])));
				MaxStrain = Math.Max(MaxStrain, (float)Math.Abs(num8));
				MaxStress = Math.Max(MaxStress, (float)((double)(Modulus * MaterialScale[j]) * Math.Abs(num9 - memory[j])));
			}
		}
	}


	internal static double DistributedCoordinate(double strain, out double derivative)
	{
		double num = strain * strain;
		double num2 = num + 0.16;
		derivative = 1.0 + 0.6 * num / num2 + 0.192 * num / (num2 * num2);
		return strain * (1.0 + 0.6 * num / num2);
	}

	internal void End()
	{
		if (!Distributed)
		{
			return;
		}
		for (int i = 0; i < a.Length; i++)
		{
			if (!(length[i] < 1E-06f) && core.InvMass[a[i]] + core.InvMass[b[i]] != 0f)
			{
				double num = Math.Sqrt((core.X[b[i]] - core.X[a[i]]).Sqr) / (double)length[i] - 1.0;
				double derivative;
				double num2 = DistributedCoordinate(num, out derivative);
				memory[i] = ((Modulus > 0f) ? (num2 + (memory[i] - num2) * fastRetention[i]) : num2);
				slowMemory[i] = ((Modulus > 0f) ? (num2 + (slowMemory[i] - num2) * slowRetention[i]) : num2);
				MaxStrain = Math.Max(MaxStrain, (float)Math.Abs(num));
				MaxStress = Math.Max(MaxStress, (float)((double)(Modulus * MaterialScale[i]) * Math.Abs((double)(1f - SlowFraction[i]) * (num2 - memory[i]) + (double)SlowFraction[i] * (num2 - slowMemory[i]))));
			}
		}
	}

	internal void Project(float h)
	{
		if (Modulus <= 0f)
		{
			return;
		}
		for (int i = 0; i < a.Length; i++)
		{
			int num = a[i];
			int num2 = b[i];
			float num3 = core.InvMass[num];
			float num4 = core.InvMass[num2];
			float num5 = num3 + num4;
			float num6 = length[i];
			if (num5 != 0f && !(num6 < 1E-06f))
			{
				float num7 = core.X[num2].x - core.X[num].x;
				float num8 = core.X[num2].y - core.X[num].y;
				float num9 = core.X[num2].z - core.X[num].z;
				double num10 = Math.Sqrt(num7 * num7 + num8 * num8 + num9 * num9);
				if (!(num10 < 1E-08))
				{
					double derivative = 1.0;
					double num11 = num10 / (double)num6 - 1.0;
					double num12 = (Distributed ? DistributedCoordinate(num11, out derivative) : ((core.ModalDecayRate >= 0f) ? StrainCoordinate(num11, out derivative) : num11)) - (Distributed ? effectiveMemory[i] : memory[i]);
					double num13 = (Distributed ? (compliance[i] / (double)(h * h)) : ((double)(1f / (Modulus * MaterialScale[i] * volume[i] * h * h))));
					double num14 = (0.0 - num12 - num13 * lambda[i]) / ((double)num5 * derivative * derivative / (double)(num6 * num6) + num13);
					lambda[i] += num14;
					float num15 = (float)(num14 * derivative / (num10 * (double)num6));
					core.X[num].x -= num7 * num3 * num15;
					core.X[num].y -= num8 * num3 * num15;
					core.X[num].z -= num9 * num3 * num15;
					core.X[num2].x += num7 * num4 * num15;
					core.X[num2].y += num8 * num4 * num15;
					core.X[num2].z += num9 * num4 * num15;
				}
			}
		}
	}

}
