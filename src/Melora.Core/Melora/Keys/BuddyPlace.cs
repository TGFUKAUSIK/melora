using System;

namespace Melora.Keys;

public static class BuddyPlace
{
	public const double Width = 112.0;

	public const double Height = 118.0;

	public const double MarginTop = 24.0;

	public const double MarginLeft = 14.0;

	public const double MarginBottom = 22.0;

	public const double MarginRight = 14.0;

	public static (double X, double Y) Corner(Box work, double scale)
	{
		return (X: work.Right - 106.0 * scale, Y: work.Bottom - 102.0 * scale);
	}

	public static (double X, double Y) Clamp(double x, double y, Box work, double scale)
	{
		return (X: Math.Min(Math.Max(x, work.Left - 14.0 * scale), work.Right - 98.0 * scale), Y: Math.Min(Math.Max(y, work.Top - 24.0 * scale), work.Bottom - 96.0 * scale));
	}

	public static bool Fits(double x, double y, Box work, double scale)
	{
		if (x >= work.Left - 30.0 * scale && y >= work.Top - 30.0 * scale && x + 112.0 * scale <= work.Right + 30.0 * scale)
		{
			return y + 118.0 * scale <= work.Bottom + 30.0 * scale;
		}
		return false;
	}
}
