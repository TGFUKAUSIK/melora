using System;

namespace Melora.Settings;

public static class LockClockLook
{
	public const double SizeMin = 0.5;

	public const double SizeMax = 1.5;

	public static double Size(double v)
	{
		if (!double.IsFinite(v))
		{
			return 1.0;
		}
		return Math.Clamp(v, 0.5, 1.5);
	}

	public static double ClockSize(MeloraSettings s)
	{
		return Size(s.LockClockSize);
	}
}
