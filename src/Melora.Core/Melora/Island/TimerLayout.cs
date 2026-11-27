using System;

namespace Melora.Island;

public static class TimerLayout
{
	public const double Column = 40.0;

	public const double ColumnGap = 6.0;

	public const double Badge = 20.0;

	public const double Slop = 4.0;

	public static Rect Reset => new Rect(-4.0, 2.0, 20.0, 20.0);

	public static Rect ResetHit => Reset.Inflate(4.0);

	public static double BandWidth(double width)
	{
		return width - 6.0 - 40.0;
	}

	public static Rect Gear(double width)
	{
		return new Rect(BandWidth(width) + 4.0 - 20.0, 2.0, 20.0, 20.0);
	}

	public static Rect GearHit(double width)
	{
		Rect rect = Gear(width).Inflate(4.0);
		double num = Math.Min(rect.Right, OneMinute(width, 0.0).X - 1.0);
		return rect with
		{
			Width = num - rect.X
		};
	}

	public static double ColumnTop(double height)
	{
		return (height - 116.0) / 2.0;
	}

	public static Rect OneMinute(double width, double height)
	{
		return new Rect(width - 40.0 + 4.0, ColumnTop(height), 32.0, 32.0);
	}

	public static Rect FiveMinutes(double width, double height)
	{
		return new Rect(width - 40.0 + 4.0, ColumnTop(height) + 38.0, 32.0, 32.0);
	}

	public static Rect Play(double width, double height)
	{
		return new Rect(width - 40.0, ColumnTop(height) + 76.0, 40.0, 40.0);
	}
}
