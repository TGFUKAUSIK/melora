using System;

namespace Melora.Desktop;

public static class SpanSlice
{
	public static FxRect Of(double pictureW, double pictureH, FxRect box, FxRect monitor)
	{
		if (pictureW <= 0.0 || pictureH <= 0.0 || box.Width <= 0.0 || box.Height <= 0.0)
		{
			return default(FxRect);
		}
		double num = Math.Max(box.Width / pictureW, box.Height / pictureH);
		double num2 = box.X + (box.Width - pictureW * num) / 2.0;
		double num3 = box.Y + (box.Height - pictureH * num) / 2.0;
		double num4 = Math.Max(monitor.X, box.X);
		double num5 = Math.Max(monitor.Y, box.Y);
		double num6 = Math.Min(monitor.Right, box.Right);
		double num7 = Math.Min(monitor.Bottom, box.Bottom);
		if (num6 <= num4 || num7 <= num5)
		{
			return default(FxRect);
		}
		return new FxRect((num4 - num2) / num, (num5 - num3) / num, (num6 - num4) / num, (num7 - num5) / num);
	}

	public static (int X, int Y, int Width, int Height)? Pixels(int pictureW, int pictureH, FxRect box, FxRect monitor)
	{
		FxRect fxRect = Of(pictureW, pictureH, box, monitor);
		if (fxRect.Width <= 0.0 || fxRect.Height <= 0.0)
		{
			return null;
		}
		int num = Math.Clamp((int)Math.Round(fxRect.X), 0, pictureW - 1);
		int num2 = Math.Clamp((int)Math.Round(fxRect.Y), 0, pictureH - 1);
		int num3 = Math.Clamp((int)Math.Round(fxRect.Right), num + 1, pictureW);
		int num4 = Math.Clamp((int)Math.Round(fxRect.Bottom), num2 + 1, pictureH);
		return (num, num2, num3 - num, num4 - num2);
	}
}
