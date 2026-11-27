using System;
using System.Globalization;

namespace Melora.Desktop;

public static class ClockText
{
	public static bool TwelveHour(CultureInfo region)
	{
		string shortTimePattern = region.DateTimeFormat.ShortTimePattern;
		if (shortTimePattern.Contains('h'))
		{
			return !shortTimePattern.Contains('H');
		}
		return false;
	}

	public static string Time(DateTime when, CultureInfo region)
	{
		if (TwelveHour(region))
		{
			int num = when.Hour % 12;
			return $"{((num == 0) ? 12 : num)}:{when.Minute:00}";
		}
		return (region.DateTimeFormat.ShortTimePattern.Contains("HH") ? $"{when.Hour:00}" : $"{when.Hour}") + $":{when.Minute:00}";
	}

	public static string Day(DateTime when)
	{
		return CultureInfo.InvariantCulture.DateTimeFormat.GetDayName(when.DayOfWeek).ToUpperInvariant();
	}

	public static string Date(DateTime when)
	{
		return $"{when.Day} {CultureInfo.InvariantCulture.DateTimeFormat.GetMonthName(when.Month).ToUpperInvariant()}, {when.Year}.";
	}

	public static string TimeLine(DateTime when, CultureInfo region)
	{
		return "- " + Time(when, region) + " -";
	}
}
