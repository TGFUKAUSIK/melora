using System;

namespace Melora.Hardware;

public static class CpuLoad
{
	public static double? Percent(CpuTimes before, CpuTimes after)
	{
		if (after.Idle < before.Idle || after.Kernel < before.Kernel || after.User < before.User)
		{
			return null;
		}
		ulong val = after.Idle - before.Idle;
		ulong num = after.Kernel - before.Kernel + (after.User - before.User);
		if (num == 0L)
		{
			return null;
		}
		return Math.Clamp(100.0 * (double)(num - Math.Min(val, num)) / (double)num, 0.0, 100.0);
	}
}
