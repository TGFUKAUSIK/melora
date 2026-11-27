using System;

namespace Melora.Lock;

public static class IdleSchedule
{
	public static TimeSpan? Next(TimeSpan idle, TimeSpan timeout)
	{
		if (timeout <= TimeSpan.Zero)
		{
			return TimeSpan.MaxValue;
		}
		if (idle >= timeout)
		{
			return null;
		}
		TimeSpan timeSpan = timeout - idle;
		return (timeSpan < TimeSpan.FromSeconds(1L)) ? TimeSpan.FromSeconds(1L) : timeSpan;
	}
}
