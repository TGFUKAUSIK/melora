using System;

namespace Melora.Desktop;

public static class Parallax
{
	public const double MaxZoom = 0.06;

	public static readonly TimeSpan Ease = TimeSpan.FromSeconds(0.45);

	public static readonly (float X1, float Y1, float X2, float Y2) Curve = (X1: 0.22f, Y1: 1f, X2: 0.36f, Y2: 1f);

	public static readonly TimeSpan Rest = TimeSpan.FromMilliseconds(33L);

	public static readonly TimeSpan LowPowerRest = TimeSpan.FromMilliseconds(66L);

	public const long SurfacePixels = 12000000L;

	public const int SurfaceSide = 8192;

	public static double Zoom(double amount)
	{
		return 1.0 + 0.06 * Unit(amount);
	}

	public static (double X, double Y) Pointer(FxRect frame, double x, double y)
	{
		if (frame.Width <= 0.0 || frame.Height <= 0.0)
		{
			return (X: 0.0, Y: 0.0);
		}
		double v = (x - (frame.X + frame.Width / 2.0)) / (frame.Width / 2.0);
		return new ValueTuple<double, double>(item2: Math.Clamp(Finite((y - (frame.Y + frame.Height / 2.0)) / (frame.Height / 2.0)), -1.0, 1.0), item1: Math.Clamp(Finite(v), -1.0, 1.0));
	}

	public static (double X, double Y) Offset(FxRect frame, double amount, (double X, double Y) pointer)
	{
		double num = (Zoom(amount) - 1.0) / 2.0;
		return (X: (0.0 - Math.Clamp(pointer.X, -1.0, 1.0)) * num * frame.Width, Y: (0.0 - Math.Clamp(pointer.Y, -1.0, 1.0)) * num * frame.Height);
	}

	public static FxRect Frame(bool span, FxRect monitor, FxRect desktop)
	{
		if (!span || !(desktop.Width > 0.0) || !(desktop.Height > 0.0))
		{
			return monitor;
		}
		return desktop;
	}

	public static FxRect Placed(FxRect frame, FxRect monitor, double amount, (double X, double Y) offset)
	{
		double num = Zoom(amount);
		double num2 = frame.Width * num;
		double num3 = frame.Height * num;
		return new FxRect(frame.X - monitor.X - (num2 - frame.Width) / 2.0 + offset.X, frame.Y - monitor.Y - (num3 - frame.Height) / 2.0 + offset.Y, num2, num3);
	}

	public static FxRect Aim(FxRect frame, FxRect monitor, double amount, double x, double y)
	{
		return Placed(frame, monitor, amount, Offset(frame, amount, Pointer(frame, x, y)));
	}

	public static bool Moved(FxRect from, FxRect to)
	{
		if (!(Math.Abs(from.X - to.X) >= 0.5) && !(Math.Abs(from.Y - to.Y) >= 0.5) && !(Math.Abs(from.Width - to.Width) >= 0.5))
		{
			return Math.Abs(from.Height - to.Height) >= 0.5;
		}
		return true;
	}

	public static (int Width, int Height) Surface(double width, double height)
	{
		double num = Math.Max(1.0, width * 1.06);
		double num2 = Math.Max(1.0, height * 1.06);
		double num3 = Math.Min(1.0, Math.Min(Math.Sqrt(12000000.0 / (num * num2)), 8192.0 / Math.Max(num, num2)));
		return (Width: Math.Max(1, (int)Math.Round(num * num3)), Height: Math.Max(1, (int)Math.Round(num2 * num3)));
	}

	public static (int Width, int Height) FillDecode(int pictureW, int pictureH, int frameW, int frameH)
	{
		if (pictureW <= 0 || pictureH <= 0)
		{
			return (Width: 0, Height: 0);
		}
		double num = Math.Min(1.0, Math.Max((double)frameW / (double)pictureW, (double)frameH / (double)pictureH));
		return (Width: Math.Max(1, (int)Math.Ceiling((double)pictureW * num)), Height: Math.Max(1, (int)Math.Ceiling((double)pictureH * num)));
	}

	private static double Unit(double v)
	{
		if (!double.IsFinite(v))
		{
			return 0.5;
		}
		return Math.Clamp(v, 0.0, 1.0);
	}

	private static double Finite(double v)
	{
		if (!double.IsFinite(v))
		{
			return 0.0;
		}
		return v;
	}
}
