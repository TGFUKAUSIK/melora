using System;

namespace Melora.Lock;

public static class CardLook
{
	public const double Gone = 0.005;

	public const double SoftGone = 0.001;

	public static double Clamp(double opacity)
	{
		if (!double.IsFinite(opacity))
		{
			return 1.0;
		}
		return Math.Clamp(opacity, 0.0, 1.0);
	}

	public static bool HasCard(double opacity)
	{
		return Clamp(opacity) > 0.005;
	}

	public static double CardShadow(double opacity)
	{
		return 0.16 * Clamp(opacity);
	}

	public static (double Radius, double Y, double Alpha) Soft(double opacity)
	{
		double num = 1.0 - Clamp(opacity);
		return (Radius: 7.0, Y: 1.0, Alpha: 0.5 * num);
	}

	public static double LiftRoom(double opacity)
	{
		(double Radius, double Y, double Alpha) tuple = Soft(opacity);
		var (num, num2, _) = tuple;
		if (!(tuple.Alpha <= 0.001))
		{
			return Math.Max(3.5, 3.0 * num / 2.0 + num2);
		}
		return 3.5;
	}

	public static (double Radius, double Alpha) CoverShadow(double opacity)
	{
		double num = 1.0 - Clamp(opacity);
		return (Radius: 3.0 + 5.0 * num, Alpha: 0.25 + 0.2 * num);
	}
}
