using System;
using System.Linq;
using Melora.Desktop;
using Melora.Settings;

namespace Melora.Lock;

public static class LockFace
{
	public const double DateBaseline = 116.5;

	public const double TimeBaseline = 234.0;

	public const double DateSize = 27.8;

	public const double TimeSize = 138.0;

	public const double Below = 252.0;

	public const double Top = 96.206;

	public const double TimeEms = 3.0;

	public const double WeekdayWidth = 0.35;

	public static double WeekdayBandCap
	{
		get
		{
			double item = ClockLayout.Stack(date: true, time: true).Bottom;
			return 137.79399999999998 / item;
		}
	}

	public static double LongestDay { get; } = Enumerable.Range(0, 7).Max((int i) => ClockFace.Mond.Width(ClockText.Day(new DateTime(2026, 11, 16).AddDays(i)), (char _) => 0.86));

	public static LockClockPlace At(double size)
	{
		double num = LockClockLook.Size(size);
		return new LockClockPlace(num, Scaled(116.5, num), Scaled(234.0, num), 27.8 * num, 138.0 * num, Scaled(252.0, num));
	}

	private static double Scaled(double y, double k)
	{
		if (k != 1.0)
		{
			return 96.206 + (y - 96.206) * k;
		}
		return y;
	}

	public static double WeekdayCap(double width)
	{
		return Math.Max(1.0, Math.Min(WeekdayBandCap, 0.35 * Math.Max(1.0, width) / LongestDay));
	}

	public static WeekdayLines Weekday(double width, double size = 1.0)
	{
		double num = LockClockLook.Size(size);
		double num2 = WeekdayCap(width);
		(double? Date, double? Time, double Bottom) tuple = ClockLayout.Stack(date: true, time: true);
		double? item = tuple.Date;
		double? item2 = tuple.Time;
		double item3 = tuple.Bottom;
		double num3 = 234.0 - item3 * num2;
		return new WeekdayLines(num2 * num, Scaled(num3 + num2, num), 0.32 * num2 * num, Scaled(num3 + (item.Value + 0.32) * num2, num), 0.26 * num2 * num, Scaled(num3 + (item2.Value + 0.26) * num2, num));
	}
}
