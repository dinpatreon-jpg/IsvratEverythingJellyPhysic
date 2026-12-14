using System;

namespace HS2Studio.SoftBody;

internal sealed class SbMotionProfile
{
	internal readonly float[] Coordinate;

	internal readonly float[] Gain;

	private readonly float[] values = new float[10] { 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f };

	private readonly float[] target = new float[10] { 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f };

	private readonly float[] referenceInvMass;

	private readonly float[] massScale;

	private readonly SbV3[] amountChange;

	private readonly float referenceDensity;

	private readonly SbVolumeCore core;

	internal bool AmountActive;

	internal bool InertiaNeutral = true;

	private bool initialized;

	internal SbMotionProfile(SbVolumeCage cage, SbVolumeCore c)
	{
		core = c;
		Coordinate = new SbReboundProfile(cage).Coordinate;
		Gain = new float[c.Rest.Length];
		for (int i = 0; i < Gain.Length; i++)
		{
			Gain[i] = 1f;
		}
		amountChange = new SbV3[c.Rest.Length];
		massScale = new float[c.Rest.Length];
		referenceInvMass = (float[])c.InvMass.Clone();
		referenceDensity = c.Density;
	}

	internal void Configure(bool on, float a, float b, float c, float d, float e, float f, float g, float h, float j, float k)
	{
		target[0] = Clamp(on ? a : 1f, 0f, 2f);
		target[1] = Clamp(on ? b : 1f, 0f, 2f);
		target[2] = Clamp(on ? c : 1f, 0f, 2f);
		target[3] = Clamp(on ? d : 1f, 0f, 2f);
		target[4] = Clamp(on ? e : 1f, 0f, 2f);
		target[5] = Clamp(on ? f : 1f, 0.5f, 2f);
		target[6] = Clamp(on ? g : 1f, 0.5f, 2f);
		target[7] = Clamp(on ? h : 1f, 0.5f, 2f);
		target[8] = Clamp(on ? j : 1f, 0.5f, 2f);
		target[9] = Clamp(on ? k : 1f, 0.5f, 2f);
	}

	private static float Clamp(float x, float min, float max)
	{
		if (!float.IsNaN(x) && !float.IsInfinity(x))
		{
			return Math.Max(min, Math.Min(max, x));
		}
		return 1f;
	}

	internal bool Advance(float dt)
	{
		bool flag = false;
		bool flag2 = false;
		float num = (initialized ? (1f - (float)Math.Exp((0f - Math.Max(0f, Math.Min(SbClock.LongestSpan, dt))) / 0.12f)) : 1f);
		for (int i = 0; i < 10; i++)
		{
			if (values[i] != target[i])
			{
				float num2 = target[i] - values[i];
				values[i] = ((Math.Abs(num2) < 1E-05f) ? target[i] : (values[i] + num2 * num));
				if (i < 5)
				{
					flag = true;
				}
				else
				{
					flag2 = true;
				}
			}
		}
		initialized = true;
		if (flag)
		{
			SampleAmount();
		}
		if (flag2)
		{
			ApplyMass();
		}
		return flag2;
	}

	private void SampleAmount()
	{
		AmountActive = false;
		for (int i = 0; i < 5; i++)
		{
			AmountActive |= values[i] != 1f;
		}
		for (int j = 0; j < Gain.Length; j++)
		{
			Gain[j] = SbReboundProfile.Evaluate(Coordinate[j], values[0], values[1], values[2], values[3], values[4]);
		}
	}

	private void ApplyMass()
	{
		InertiaNeutral = true;
		for (int i = 5; i < 10; i++)
		{
			InertiaNeutral &= values[i] == 1f;
		}
		float num = referenceDensity / core.Density;
		for (int j = 0; j < Gain.Length; j++)
		{
			float num2 = SbReboundProfile.Evaluate(Coordinate[j], values[5], values[6], values[7], values[8], values[9]);
			massScale[j] = num2 * num2;
			core.InvMass[j] = referenceInvMass[j] * num / (num2 * num2);
		}
		core.InertiaProfile = (InertiaNeutral ? null : massScale);
	}

	internal bool ApplyAmount(SbV3[] positions, SbV3[] rest, SbCurvatureGradient continuity)
	{
		if (!AmountActive)
		{
			return false;
		}
		for (int i = 0; i < positions.Length; i++)
		{
			amountChange[i] = (core.Pinned[i] ? default(SbV3) : ((positions[i] - rest[i]) * (Gain[i] - 1f)));
		}
		continuity?.RelaxRebound(amountChange);
		for (int j = 0; j < positions.Length; j++)
		{
			if (!core.Pinned[j])
			{
				positions[j] += amountChange[j];
			}
		}
		return true;
	}

	internal bool ProtectFold(SbVolumeCore pose)
	{
		if ((!AmountActive && InertiaNeutral) || pose.Inverted == 0)
		{
			return false;
		}
		for (int i = 0; i < Gain.Length; i++)
		{
			amountChange[i] = pose.X[i] - core.X[i];
		}
		float num = 0f;
		float num2 = 1f;
		for (int j = 0; j < 14; j++)
		{
			float num3 = (num + num2) * 0.5f;
			for (int k = 0; k < Gain.Length; k++)
			{
				pose.X[k] = core.X[k] + amountChange[k] * num3;
			}
			bool flag = true;
			SbVolumeCore.Tet[] tets = pose.Tets;
			for (int l = 0; l < tets.Length; l++)
			{
				ref SbVolumeCore.Tet reference = ref tets[l];
				SbV3 a = pose.X[reference.B] - pose.X[reference.A];
				SbV3 a2 = pose.X[reference.C] - pose.X[reference.A];
				SbV3 b = pose.X[reference.D] - pose.X[reference.A];
				if (reference.Sign * SbV3.Dot(a, SbV3.Cross(a2, b)) <= 0.06f * reference.Volume)
				{
					flag = false;
					break;
				}
			}
			if (flag)
			{
				num = num3;
			}
			else
			{
				num2 = num3;
			}
		}
		for (int m = 0; m < Gain.Length; m++)
		{
			pose.X[m] = core.X[m] + amountChange[m] * (num * 0.999f);
		}
		return true;
	}

	internal float[] Save()
	{
		float[] array = new float[21];
		Array.Copy(values, array, 10);
		Array.Copy(target, 0, array, 10, 10);
		array[20] = (initialized ? 1 : 0);
		return array;
	}

	internal void Restore(float[] state)
	{
		Array.Copy(state, values, 10);
		Array.Copy(state, 10, target, 0, 10);
		initialized = state[20] != 0f;
		SampleAmount();
		ApplyMass();
	}
}
