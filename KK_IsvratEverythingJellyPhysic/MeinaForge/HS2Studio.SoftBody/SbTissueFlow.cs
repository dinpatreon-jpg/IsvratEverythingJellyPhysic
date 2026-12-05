using System;

namespace HS2Studio.SoftBody;

internal struct SbTissueFlow
{
	internal double Depth;

	internal double RadiusX;

	internal double RadiusY;

	internal double X;

	internal double Y;

	internal double Z;

	internal double LagX;

	internal double LagY;

	internal double Support;

	internal int Steps;

	internal bool Rounded;

	internal int RequiredSteps()
	{
		double num = Math.Abs(X) + Math.Abs(LagX);
		double num2 = Math.Abs(Y) + Math.Abs(LagY);
		double num3 = Math.Sqrt(num * num + num2 * num2 + Z * Z) / Math.Min(Depth, Math.Min(RadiusX, RadiusY));
		return Math.Max(2, Math.Min(8, 1 + (int)Math.Ceiling(2.0 * num3)));
	}

	internal static void Window(double z, double depth, double support, out double w, out double dw, out double integral, out double delayed, out double delayedIntegral)
	{
		double num = Math.Max(0.0, Math.Min(1.0, z / depth));
		double num2 = num * num;
		double num3 = num2 * num;
		double num4 = num3 * num;
		double num5 = num4 * num;
		double num6 = num5 * num;
		w = num3 * (10.0 + num * (-15.0 + 6.0 * num));
		dw = 30.0 * num2 * (1.0 - num) * (1.0 - num) / depth;
		integral = depth * (2.5 * num4 - 3.0 * num5 + num6) + Math.Max(0.0, z - depth);
		delayed = num4 * (5.0 - 4.0 * num);
		delayedIntegral = depth * (num5 - 2.0 / 3.0 * num6) + Math.Max(0.0, z - depth);
		if (!(support <= 0.0))
		{
			double num7 = Math.Max(0.0, Math.Min(1.0, support));
			double num8 = w * w;
			double num9 = delayed * delayed;
			double num10 = num5 * num5;
			double num11 = num10 * num3;
			double num12 = depth * num10 * (100.0 + num * (-409.09090909090907 + num * (712.5 + num * (-675.0 + num * (366.42857142857144 + num * (-108.0 + 13.5 * num)))))) + Math.Max(0.0, z - depth);
			double num13 = depth * num11 * (9.615384615384615 + num * (-21.428571428571427 + num * (16.0 - 4.0 * num))) + Math.Max(0.0, z - depth);
			dw *= 1.0 - num7 + 3.0 * num7 * num8;
			w *= 1.0 - num7 + num7 * num8;
			delayed *= 1.0 - num7 + num7 * num9;
			integral += (num12 - integral) * num7;
			delayedIntegral += (num13 - delayedIntegral) * num7;
		}
	}

	private void Footprint(double x, double radius, out double e, out double de)
	{
		double num = x / radius;
		if (num <= -1.0 || num >= 1.0)
		{
			e = (de = 0.0);
			return;
		}
		double num2 = num * num;
		double num3 = (Rounded ? (1.0 - num2) : (1.0 - num2 * num2));
		e = num3 * num3 * num3;
		de = (Rounded ? (-6.0 * num * num3 * num3 / radius) : (-12.0 * num2 * num * num3 * num3 / radius));
	}

	internal void Velocity(double x, double y, double z, out double vx, out double vy, out double vz)
	{
		if (z <= 0.0)
		{
			vx = (vy = (vz = 0.0));
			return;
		}
		Window(z, Depth, Support, out var w, out var dw, out var integral, out var delayed, out var delayedIntegral);
		Footprint(x, RadiusX, out var e, out var de);
		Footprint(y, RadiusY, out var e2, out var de2);
		vx = (X * w + LagX * delayed) * e * e2;
		vy = (Y * w + LagY * delayed) * e * e2;
		vz = (0.0 - (X * integral + LagX * delayedIntegral)) * de * e2 - (Y * integral + LagY * delayedIntegral) * e * de2;
		double num = x * x / (RadiusX * RadiusX) + y * y / (RadiusY * RadiusY);
		if (num < 1.0)
		{
			double num2 = 1.0 - num;
			double num3 = num2 * num2 * num2;
			double num4 = num3 * num2;
			vx -= 0.5 * Z * dw * num4 * x;
			vy -= 0.5 * Z * dw * num4 * y;
			vz += Z * w * num3 * (1.0 - 5.0 * num);
		}
	}

	internal void Map(double x, double y, double z, out double ox, out double oy, out double oz)
	{
		ox = x;
		oy = y;
		oz = z;
		if (!(z <= 0.0) && !(Math.Abs(x) >= RadiusX) && !(Math.Abs(y) >= RadiusY))
		{
			int num = ((Steps > 0) ? Steps : RequiredSteps());
			double num2 = 1.0 / (double)num;
			for (int i = 0; i < num; i++)
			{
				Velocity(ox, oy, oz, out var vx, out var vy, out var vz);
				Velocity(ox + 0.5 * num2 * vx, oy + 0.5 * num2 * vy, oz + 0.5 * num2 * vz, out var vx2, out var vy2, out var vz2);
				Velocity(ox + 0.5 * num2 * vx2, oy + 0.5 * num2 * vy2, oz + 0.5 * num2 * vz2, out var vx3, out var vy3, out var vz3);
				Velocity(ox + num2 * vx3, oy + num2 * vy3, oz + num2 * vz3, out var vx4, out var vy4, out var vz4);
				ox += num2 * (vx + 2.0 * vx2 + 2.0 * vx3 + vx4) / 6.0;
				oy += num2 * (vy + 2.0 * vy2 + 2.0 * vy3 + vy4) / 6.0;
				oz += num2 * (vz + 2.0 * vz2 + 2.0 * vz3 + vz4) / 6.0;
			}
		}
	}
}
