using System;

namespace Melora.Headphones;

public static class SpinFrames
{
	public const int Count = 180;

	public const int Columns = 12;

	public const int Width = 84;

	public const int Height = 64;

	public const double Fps = 30.0;

	public const double QuickTurn = 1.3;

	public const int Still = 36;

	public static int At(double elapsed)
	{
		double num2;
		if (elapsed < 1.3)
		{
			double num = elapsed / 1.3;
			num2 = ((num < 0.5) ? (2.0 * num * num) : (1.0 - Math.Pow(-2.0 * num + 2.0, 2.0) / 2.0)) * 180.0;
		}
		else
		{
			num2 = 180.0 + (elapsed - 1.3) * 30.0;
		}
		return (int)num2 % 180;
	}
}
