using System;
using System.Globalization;
using System.Linq;

namespace Melora.ScreenSaver;

public static class ScreenSaverChoices
{
	public static readonly int[] Minutes = new int[7] { 1, 2, 3, 5, 10, 15, 30 };

	public const int DefaultMinutes = 5;

	public static int Effective(int minutes)
	{
		if (!((ReadOnlySpan<int>)Minutes).Contains(minutes))
		{
			return 5;
		}
		return minutes;
	}

	public static int FromWindows(ScreenSaverValues before)
	{
		if (before.Active?.Trim() != "1" || string.IsNullOrWhiteSpace(before.Exe) || ScreenSaverKeeper.IsOurs(before.Exe) || !int.TryParse(before.TimeOut?.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var seconds) || seconds <= 0)
		{
			return 5;
		}
		return Minutes.OrderBy((int m) => Math.Abs(m * 60 - seconds)).First();
	}
}
