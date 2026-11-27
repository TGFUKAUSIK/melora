using System;

namespace Melora.Desktop;

public static class ClockLayout
{
	public const double Cap = 0.07;

	public const double DateCap = 0.32;

	public const double DateGap = 0.55;

	public const double TimeCap = 0.26;

	public const double TimeGap = 0.75;

	public const double Edge = 0.04;

	public static double DayCap(double height, double size)
	{
		return 0.07 * height * size;
	}

	public static (double? Date, double? Time, double Bottom) Stack(bool date, bool time)
	{
		double num = 1.0;
		double? item = null;
		double? item2 = null;
		if (date)
		{
			num += 0.55;
			item = num;
			num += 0.32;
		}
		if (time)
		{
			num += (date ? 0.75 : 0.55);
			item2 = num;
			num += 0.26;
		}
		return (Date: item, Time: item2, Bottom: num);
	}

	public static (double Left, double Top, double Scale) Place(double width, double height, SceneRect work, ClockPlace place, double blockW, double blockH)
	{
		place = place.Clamped;
		double num = 0.04 * Math.Min(width, height);
		double num2 = Math.Max(1.0, work.Width - 2.0 * num);
		double num3 = Math.Max(1.0, work.Height - 2.0 * num);
		double num4 = Math.Min(1.0, Math.Min(num2 / Math.Max(1.0, blockW), num3 / Math.Max(1.0, blockH)));
		double num5 = blockW * num4;
		double num6 = blockH * num4;
		double num7 = Within(place.X * width, work.X + num + num5 / 2.0, work.X + work.Width - num - num5 / 2.0);
		return new ValueTuple<double, double, double>(item2: Within(place.Y * height, work.Y + num + num6 / 2.0, work.Y + work.Height - num - num6 / 2.0) - num6 / 2.0, item1: num7 - num5 / 2.0, item3: num4);
	}

	private static double Within(double v, double lo, double hi)
	{
		if (!(lo <= hi))
		{
			return (lo + hi) / 2.0;
		}
		return Math.Clamp(v, lo, hi);
	}

	public static double SceneTop(double width, double height, double left, double right, double top, double bottom, double cap)
	{
		if (!(top + bottom <= height) || !OverTheMiddle(width, left, right))
		{
			return 0.0;
		}
		return bottom + 0.35 * cap;
	}

	public static double SceneBottom(double width, double height, double left, double right, double top, double bottom, double cap)
	{
		if (SceneTop(width, height, left, right, top, bottom, cap) != 0.0 || !OverTheMiddle(width, left, right))
		{
			return 0.0;
		}
		return Math.Max(0.0, top - 0.35 * cap);
	}

	private static bool OverTheMiddle(double width, double left, double right)
	{
		if (right > 0.2 * width)
		{
			return left < 0.8 * width;
		}
		return false;
	}
}
