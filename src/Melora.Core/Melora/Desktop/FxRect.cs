using System;
using System.Collections.Generic;

namespace Melora.Desktop;

public readonly record struct FxRect(double X, double Y, double Width, double Height)
{
	public double Right => X + Width;

	public double Bottom => Y + Height;

	public static FxRect Around(IEnumerable<FxRect> rects)
	{
		double num = double.MaxValue;
		double num2 = double.MaxValue;
		double num3 = double.MinValue;
		double num4 = double.MinValue;
		foreach (FxRect rect in rects)
		{
			num = Math.Min(num, rect.X);
			num2 = Math.Min(num2, rect.Y);
			num3 = Math.Max(num3, rect.Right);
			num4 = Math.Max(num4, rect.Bottom);
		}
		if (!(num > num3))
		{
			return new FxRect(num, num2, num3 - num, num4 - num2);
		}
		return default(FxRect);
	}
}
