using System;
using System.Globalization;

namespace Melora.Lock;

public static class LockText
{
	public static string Date(DateTime when, CultureInfo? region = null)
	{
		if (region == null)
		{
			region = CultureInfo.CurrentCulture;
		}
		CultureInfo cultureInfo = CultureInfo.GetCultureInfo("en-US");
		string abbreviatedDayName = cultureInfo.DateTimeFormat.GetAbbreviatedDayName(when.DayOfWeek);
		string abbreviatedMonthName = cultureInfo.DateTimeFormat.GetAbbreviatedMonthName(when.Month);
		if (MonthFirst(region))
		{
			return $"{abbreviatedDayName} {abbreviatedMonthName} {when.Day}";
		}
		return $"{abbreviatedDayName} {when.Day} {abbreviatedMonthName}";
	}

	public static string Time(DateTime when, CultureInfo? region = null)
	{
		if (region == null)
		{
			region = CultureInfo.CurrentCulture;
		}
		string shortTimePattern = region.DateTimeFormat.ShortTimePattern;
		if (shortTimePattern.Contains('h') && !shortTimePattern.Contains('H'))
		{
			int num = when.Hour % 12;
			return $"{((num == 0) ? 12 : num)}:{when.Minute:00}";
		}
		if (shortTimePattern.Contains("HH"))
		{
			return $"{when.Hour:00}:{when.Minute:00}";
		}
		return $"{when.Hour}:{when.Minute:00}";
	}

	public static bool MonthFirst(CultureInfo region)
	{
		string shortDatePattern = region.DateTimeFormat.ShortDatePattern;
		int num = shortDatePattern.IndexOf('M');
		int num2 = shortDatePattern.IndexOf('d');
		if (num >= 0 && num2 >= 0)
		{
			return num < num2;
		}
		return false;
	}

	public static TimeSpan UntilNextMinute(DateTime now)
	{
		return TimeSpan.FromTicks(600000000 - now.Ticks % 600000000) + TimeSpan.FromMilliseconds(20L);
	}
}
