using System;

namespace Melora.Desktop;

public static class ClockTiming
{
	public static readonly TimeSpan Lead = TimeSpan.FromMilliseconds(20L);

	public static readonly TimeSpan Longest = TimeSpan.FromHours(1);

	public static DateTime NextMinute(DateTime utcNow)
	{
		return new DateTime((utcNow.Ticks / 600000000 + 1) * 600000000, DateTimeKind.Utc);
	}

	public static TimeSpan Wait(DateTime utcNow, DateTime localNow, bool time)
	{
		if (time)
		{
			return NextMinute(utcNow) - utcNow + Lead;
		}
		TimeSpan timeSpan = localNow.Date.AddDays(1.0) - localNow;
		if (timeSpan <= TimeSpan.Zero)
		{
			timeSpan = TimeSpan.FromMinutes(1L);
		}
		return ((timeSpan < Longest) ? timeSpan : Longest) + Lead;
	}
}
