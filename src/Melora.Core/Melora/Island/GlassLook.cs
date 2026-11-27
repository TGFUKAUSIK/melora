using System;

namespace Melora.Island;

public static class GlassLook
{
	public const double BottomFloor = 0.6;

	public const int LensBuild = 22000;

	public const double RimFrost = 16.0;

	public static (double Middle, double Bottom) Shade(double tint)
	{
		double num = (double.IsFinite(tint) ? Math.Clamp(tint, 0.0, 1.0) : 0.3);
		return (Middle: 1.0 - 0.6 * Math.Exp(-2.2 * num), Bottom: Math.Max(0.6, 1.0 - 0.62 * Math.Exp(-2.34 * num)));
	}

	public static bool LensOn(int windowsBuild, bool transparencyEffects, bool saving)
	{
		if (windowsBuild >= 22000 && transparencyEffects)
		{
			return !saving;
		}
		return false;
	}
}
