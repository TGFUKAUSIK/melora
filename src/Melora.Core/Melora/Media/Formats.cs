using System;
using System.Collections.Generic;
using System.Linq;

namespace Melora.Media;

public static class Formats
{
	public static string Time(double seconds)
	{
		int num = Math.Max(0, (int)seconds);
		if (num >= 3600)
		{
			return $"{num / 3600}:{num / 60 % 60:00}:{num % 60:00}";
		}
		return $"{num / 60}:{num % 60:00}";
	}

	public static double TimeWidth(double duration, double baseWidth)
	{
		if (!(duration >= 3600.0))
		{
			if (!(duration >= 600.0))
			{
				return baseWidth;
			}
			return baseWidth + 6.0;
		}
		return baseWidth + 16.0;
	}

	public static string TimerLength(double seconds)
	{
		int num = (int)Math.Round(seconds);
		List<string> list = (from p in new(int, string)[3]
			{
				(num / 3600, "h"),
				(num / 60 % 60, "m"),
				(num % 60, "s")
			}
			where p.Item1 > 0
			select $"{p.Item1}{p.Item2}").ToList();
		if (list.Count != 0)
		{
			return string.Join(" ", list);
		}
		return "0s";
	}
}
