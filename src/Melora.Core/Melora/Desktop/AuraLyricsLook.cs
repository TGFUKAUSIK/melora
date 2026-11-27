using System;

namespace Melora.Desktop;

public static class AuraLyricsLook
{
	public const double Row = 58.0;

	public const double FontSize = 30.0;

	public static readonly (double Location, double Alpha)[] Mask = new(double, double)[4]
	{
		(0.0, 0.0),
		(0.16, 1.0),
		(0.8, 1.0),
		(1.0, 0.0)
	};

	public static double Scale(int distance)
	{
		if (distance != 0)
		{
			return 0.94;
		}
		return 1.0;
	}

	public static double Opacity(int distance)
	{
		if (distance != 0)
		{
			if (distance >= 0)
			{
				return 0.45;
			}
			return 0.28;
		}
		return 1.0;
	}

	public static double Blur(int distance)
	{
		if (distance <= 0)
		{
			return 0.0;
		}
		return (double)Math.Min(distance, 3) * 0.7;
	}

	public static double Offset(double height, int current, double k)
	{
		return height * 0.42 - ((double)Math.Max(current, 0) + 0.5) * 58.0 * k;
	}
}
