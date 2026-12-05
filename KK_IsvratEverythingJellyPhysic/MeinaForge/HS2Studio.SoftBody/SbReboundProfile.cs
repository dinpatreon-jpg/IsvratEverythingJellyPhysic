using System;

namespace HS2Studio.SoftBody;

internal sealed class SbReboundProfile
{
	internal readonly float[] Coordinate;

	internal readonly float[] Gain;

	private readonly float[] values = new float[5] { 1f, 1f, 1f, 1f, 1f };

	private readonly float[] target = new float[5] { 1f, 1f, 1f, 1f, 1f };

	private bool initialized;

	internal SbReboundProfile(SbVolumeCage cage)
	{
		int num = cage.Points.Length;
		Coordinate = new float[num];
		Gain = new float[num];
		SbV3 sbV = cage.Points[0];
		SbV3 b = cage.Points[2 * num / 3] - sbV;
		float num2 = Math.Max(1E-08f, b.Sqr);
		for (int i = 0; i < num; i++)
		{
			Coordinate[i] = ((cage.ProfileCoordinate != null) ? cage.ProfileCoordinate[i] : SbVolumeMaterial.Clamp(SbV3.Dot(cage.Points[i] - sbV, b) / num2, 0f, 1f));
			Gain[i] = 1f;
		}
	}

	internal void Configure(bool on, float a, float b, float c, float d, float e)
	{
		target[0] = (on ? SbVolumeMaterial.Clamp(a, 0f, 1.5f) : 1f);
		target[1] = (on ? SbVolumeMaterial.Clamp(b, 0f, 1.5f) : 1f);
		target[2] = (on ? SbVolumeMaterial.Clamp(c, 0f, 1.5f) : 1f);
		target[3] = (on ? SbVolumeMaterial.Clamp(d, 0f, 1.5f) : 1f);
		target[4] = (on ? SbVolumeMaterial.Clamp(e, 0f, 1.5f) : 1f);
	}

	internal void Reset()
	{
		Array.Copy(target, values, 5);
		initialized = true;
		Sample();
	}

	internal void Advance(float dt)
	{
		if (!initialized)
		{
			Reset();
			return;
		}
		bool flag = false;
		float num = 1f - (float)Math.Exp((double)(0f - Math.Max(0f, dt)) / 0.08);
		for (int i = 0; i < 5; i++)
		{
			if (values[i] != target[i])
			{
				float num2 = target[i] - values[i];
				values[i] = ((Math.Abs(num2) < 1E-05f) ? target[i] : (values[i] + num2 * num));
				flag = true;
			}
		}
		if (flag)
		{
			Sample();
		}
	}

	private void Sample()
	{
		for (int i = 0; i < Gain.Length; i++)
		{
			Gain[i] = Evaluate(Coordinate[i], values[0], values[1], values[2], values[3], values[4]);
		}
	}

	private static float Tangent(float left, float right)
	{
		if (!(left * right <= 0f))
		{
			return 2f * left * right / (left + right);
		}
		return 0f;
	}

	internal static float Evaluate(float x, float a, float b, float c, float d, float e)
	{
		x = SbVolumeMaterial.Clamp(x, 0f, 1f) * 4f;
		int num = Math.Min(3, (int)x);
		float num2 = x - (float)num;
		float num3 = num switch
		{
			2 => c, 
			1 => b, 
			0 => a, 
			_ => d, 
		};
		float num4 = num switch
		{
			2 => d, 
			1 => c, 
			0 => b, 
			_ => e, 
		};
		float num5 = num switch
		{
			2 => Tangent(c - b, d - c), 
			1 => Tangent(b - a, c - b), 
			0 => 0f, 
			_ => Tangent(d - c, e - d), 
		};
		float num6 = num switch
		{
			2 => Tangent(d - c, e - d), 
			1 => Tangent(c - b, d - c), 
			0 => Tangent(b - a, c - b), 
			_ => 0f, 
		};
		float num7 = num2 * num2;
		float num8 = num7 * num2;
		return (2f * num8 - 3f * num7 + 1f) * num3 + (num8 - 2f * num7 + num2) * num5 + (-2f * num8 + 3f * num7) * num4 + (num8 - num7) * num6;
	}

	internal float[] Save()
	{
		return new float[6]
		{
			values[0],
			values[1],
			values[2],
			values[3],
			values[4],
			initialized ? 1 : 0
		};
	}

	internal void Restore(float[] state)
	{
		Array.Copy(state, values, 5);
		initialized = state[5] != 0f;
		Sample();
	}
}
