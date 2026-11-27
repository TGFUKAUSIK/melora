using System;
using Melora.Lock;
using Melora.Settings;

namespace Melora.Desktop;

public static class DesktopPlayerLayout
{
	public const double ClockGap = 1.2;

	public const double PhotoScale = 1.5;

	public const double LeastScale = 0.4;

	public static double Unit(double width, double height, double size)
	{
		double num = LockLayout.Zoom(width, height);
		return LockLayout.Fit(width / num, height / num).U * num * 1.5 * Looks.Size(size);
	}

	public static (double Width, double Height) CardSize(double u)
	{
		return (Width: LockLayout.BareCardSize.Width * u, Height: LockLayout.BareCardSize.Height * u);
	}

	public static (double Left, double Top, double Unit) Place(double width, double height, SceneRect work, DesktopPlayerPlace place, ClockBlock? clock, double size)
	{
		return Place(width, height, work, place == DesktopPlayerPlace.UnderClock, DesktopPlaces.OfPosition(place), clock, size);
	}

	public static (double Left, double Top, double Unit) Place(double width, double height, SceneRect work, bool underClock, ClockPlace own, ClockBlock? clock, double size)
	{
		double num = Unit(width, height, size);
		var (num2, num3) = CardSize(num);
		if (underClock && clock.HasValue)
		{
			ClockBlock valueOrDefault = clock.GetValueOrDefault();
			(double, double, double)? tuple2 = Under(width, height, work, valueOrDefault, num2, num3, 0.4);
			if (tuple2.HasValue)
			{
				(double, double, double) valueOrDefault2 = tuple2.GetValueOrDefault();
				return (Left: valueOrDefault2.Item1, Top: valueOrDefault2.Item2, Unit: num * valueOrDefault2.Item3);
			}
			ClockPosition[] array = new ClockPosition[2]
			{
				ClockPosition.Bottom,
				ClockPosition.Top
			};
			foreach (ClockPosition position in array)
			{
				var (item, num4, num5) = ClockLayout.Place(width, height, work, ClockPositions.Place(position), num2, num3);
				if (num4 + num3 * num5 <= valueOrDefault.Top || num4 >= valueOrDefault.Bottom)
				{
					return (Left: item, Top: num4, Unit: num * num5);
				}
			}
			tuple2 = Under(width, height, work, valueOrDefault, num2, num3, 0.0);
			if (tuple2.HasValue)
			{
				(double, double, double) valueOrDefault3 = tuple2.GetValueOrDefault();
				return (Left: valueOrDefault3.Item1, Top: valueOrDefault3.Item2, Unit: num * valueOrDefault3.Item3);
			}
		}
		var (item2, item3, num6) = ClockLayout.Place(width, height, work, own, num2, num3);
		return (Left: item2, Top: item3, Unit: num * num6);
	}

	public static ClockPlace Middle(double width, double height, double left, double top, double unit)
	{
		var (num, num2) = CardSize(unit);
		return ArrangeRules.Share(width, height, left + num / 2.0, top + num2 / 2.0);
	}

	private static (double Left, double Top, double Scale)? Under(double width, double height, SceneRect work, ClockBlock c, double cw, double ch, double least)
	{
		double num = 0.04 * Math.Min(width, height);
		double num2 = 1.2 * c.Cap;
		double num3 = work.Y + num;
		double num4 = work.Y + work.Height - num;
		double num5 = c.Bottom + num2;
		double num6 = num4 - num5;
		double num7 = c.Top - num2;
		double num8 = num7 - num3;
		double num9 = Math.Min(1.0, (work.Width - 2.0 * num) / Math.Max(1.0, cw));
		bool flag;
		if (ch * num9 <= num6)
		{
			flag = true;
		}
		else if (ch * num9 <= num8)
		{
			flag = false;
		}
		else
		{
			flag = num6 >= num8;
			num9 = Math.Min(num9, Math.Max(num6, num8) / ch);
			if (num9 < least || num9 <= 0.0)
			{
				return null;
			}
		}
		double num10 = cw * num9;
		double num11 = ch * num9;
		return (Math.Clamp((c.Left + c.Right) / 2.0 - num10 / 2.0, work.X + num, Math.Max(work.X + num, work.X + work.Width - num - num10)), flag ? num5 : (num7 - num11), num9);
	}
}
