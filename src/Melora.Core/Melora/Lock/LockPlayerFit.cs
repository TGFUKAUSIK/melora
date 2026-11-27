using System;
using Melora.Settings;

namespace Melora.Lock;

public static class LockPlayerFit
{
	public const double BottomGap = 22.0;

	public static double Room(double width, double height, double clockSize = 1.0)
	{
		double item = LockLayout.Fit(width, height, clockSize).Top;
		return Math.Max(0.1, Math.Min(width / LockLayout.Window.Width, (height - item - 22.0) / LockLayout.Window.Height));
	}

	public static (double U, double Top) Sized(double width, double height, double size, double clockSize = 1.0)
	{
		(double U, double Top) tuple = LockLayout.Fit(width, height, clockSize);
		double item = tuple.U;
		double item2 = tuple.Top;
		double num = Looks.Size(size);
		if (num == 1.0)
		{
			return (U: item, Top: item2);
		}
		return (U: Math.Max(0.1, Math.Min(item * num, Math.Max(item, Room(width, height, clockSize)))), Top: item2);
	}
}
