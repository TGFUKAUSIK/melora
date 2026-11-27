using System;

namespace Melora.Live;

public static class LivePacing
{
	public static (long Refreshes, long NextIdeal) Next(long shown, long ideal, long period, long interval)
	{
		period = Math.Max(1L, period);
		if (ideal == 0L || shown - ideal > period)
		{
			ideal = shown;
		}
		long num = ideal + Math.Max(1L, interval);
		return (Refreshes: Math.Max(1L, (long)Math.Ceiling(((double)num - (double)period / 2.0 - (double)shown) / (double)period)), NextIdeal: num);
	}
}
