using System;

namespace Melora.Glow;

public readonly record struct GlowNotch(double Width, double Height, double Round, double Join)
{
	public const double MacRound = 9.0;

	public const double MacJoin = 11.700000000000001;

	public const double JoinPerFlare = 1.1715729;

	public static GlowNotch Mac(double width, double height)
	{
		return new GlowNotch(width, height, 9.0, 11.700000000000001);
	}

	public static GlowNotch Island(double width, double height, double flare, double corner, double top = 0.0)
	{
		return new GlowNotch(Math.Max(width, 0.0), Math.Max(top + height, 0.0), Math.Max(corner, 0.0), Math.Max(flare * 1.1715729, 0.5));
	}

	public bool LooksSame(in GlowNotch other)
	{
		if (Math.Abs(Width - other.Width) <= 0.05 && Math.Abs(Height - other.Height) <= 0.05 && Math.Abs(Round - other.Round) <= 0.05)
		{
			return Math.Abs(Join - other.Join) <= 0.05;
		}
		return false;
	}
}
