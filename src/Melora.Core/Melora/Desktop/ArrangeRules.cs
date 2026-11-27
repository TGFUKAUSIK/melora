using System;

namespace Melora.Desktop;

public static class ArrangeRules
{
	public const double SnapDistance = 8.0;

	public static readonly double[] Heights = new double[4] { 0.5, 0.25, 0.473, 0.8 };

	public static ArrangeSnap Snap(double width, double height, SceneRect work, double blockW, double blockH, double x, double y)
	{
		(double X, double Y) tuple = Held(width, height, work, blockW, blockH, x, y);
		double num = tuple.X;
		double num2 = tuple.Y;
		bool vertical = false;
		double? horizontal = null;
		double num3 = width / 2.0;
		if (Math.Abs(num - num3) <= 8.0 && Fits(width, height, work, blockW, blockH, num3, num2))
		{
			num = num3;
			vertical = true;
		}
		double num4 = 8.0;
		double[] heights = Heights;
		for (int i = 0; i < heights.Length; i++)
		{
			double num5 = heights[i] * height;
			double num6 = Math.Abs(num2 - num5);
			if (num6 <= num4 && Fits(width, height, work, blockW, blockH, num, num5))
			{
				num4 = num6;
				horizontal = num5;
			}
		}
		if (horizontal.HasValue)
		{
			double valueOrDefault = horizontal.GetValueOrDefault();
			num2 = valueOrDefault;
		}
		return new ArrangeSnap(num, num2, vertical, horizontal);
	}

	public static (double X, double Y) Held(double width, double height, SceneRect work, double blockW, double blockH, double x, double y)
	{
		var (num, num2, num3) = ClockLayout.Place(width, height, work, Share(width, height, x, y), blockW, blockH);
		return (X: num + blockW * num3 / 2.0, Y: num2 + blockH * num3 / 2.0);
	}

	public static ClockPlace Share(double width, double height, double x, double y)
	{
		return new ClockPlace(x / Math.Max(1.0, width), y / Math.Max(1.0, height)).Clamped;
	}

	private static bool Fits(double width, double height, SceneRect work, double blockW, double blockH, double x, double y)
	{
		var (num, num2) = Held(width, height, work, blockW, blockH, x, y);
		if (Math.Abs(num - x) < 0.01)
		{
			return Math.Abs(num2 - y) < 0.01;
		}
		return false;
	}

	public static double Nudge(bool shift)
	{
		return (!shift) ? 1 : 10;
	}
}
