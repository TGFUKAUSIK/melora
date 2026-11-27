using System;
using System.Numerics;

namespace Melora.Rendering.Live;

public static class LiveMath
{
	public static Vector4 V4(Vector3 v, float w)
	{
		return new Vector4(v, w);
	}

	public static void Follow(ref float now, float heard, float fall, float frames)
	{
		now = ((heard > now) ? (now + (heard - now) * MathF.Min(1f, 0.6f * frames)) : (now * MathF.Pow(fall, frames)));
	}

	public static float Saturate(float x)
	{
		return Math.Clamp(x, 0f, 1f);
	}

	public static float Mix(float a, float b, float t)
	{
		return a + (b - a) * t;
	}

	public static float Smoothstep(float a, float b, float x)
	{
		float num = Saturate((x - a) / (b - a));
		return num * num * (3f - 2f * num);
	}
}
