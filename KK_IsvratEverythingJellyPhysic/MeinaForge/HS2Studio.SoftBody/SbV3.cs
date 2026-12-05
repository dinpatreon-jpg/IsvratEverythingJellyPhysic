using System.Runtime.CompilerServices;

namespace HS2Studio.SoftBody;

internal struct SbV3
{
	internal float x;

	internal float y;

	internal float z;

	internal float Sqr => x * x + y * y + z * z;

	[MethodImpl((MethodImplOptions)256)]
	internal SbV3(float a, float b, float c)
	{
		x = a;
		y = b;
		z = c;
	}

	[MethodImpl((MethodImplOptions)256)]
	public static SbV3 operator +(SbV3 a, SbV3 b)
	{
		return new SbV3(a.x + b.x, a.y + b.y, a.z + b.z);
	}

	[MethodImpl((MethodImplOptions)256)]
	public static SbV3 operator -(SbV3 a, SbV3 b)
	{
		return new SbV3(a.x - b.x, a.y - b.y, a.z - b.z);
	}

	[MethodImpl((MethodImplOptions)256)]
	public static SbV3 operator *(SbV3 a, float b)
	{
		return new SbV3(a.x * b, a.y * b, a.z * b);
	}

	[MethodImpl((MethodImplOptions)256)]
	public static SbV3 operator /(SbV3 a, float b)
	{
		return a * (1f / b);
	}

	[MethodImpl((MethodImplOptions)256)]
	internal static float Dot(SbV3 a, SbV3 b)
	{
		return a.x * b.x + a.y * b.y + a.z * b.z;
	}

	[MethodImpl((MethodImplOptions)256)]
	internal static SbV3 Cross(SbV3 a, SbV3 b)
	{
		return new SbV3(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x);
	}
}
