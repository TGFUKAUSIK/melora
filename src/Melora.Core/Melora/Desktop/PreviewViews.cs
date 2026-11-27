using System;
using Melora.Lock;
using Melora.Settings;

namespace Melora.Desktop;

public static class PreviewViews
{
	public static (int Width, int Height) DecodeFrame(int side, double aspect)
	{
		int num = ((side <= 640) ? 640 : ((side <= 1280) ? 1280 : 1920));
		if (!(aspect > 0.0) || !double.IsFinite(aspect))
		{
			aspect = 1.7777777777777777;
		}
		if (!(aspect >= 1.0))
		{
			return (Width: Math.Max(1, (int)Math.Round((double)num * aspect)), Height: num);
		}
		return (Width: num, Height: Math.Max(1, (int)Math.Round((double)num / aspect)));
	}

	public static SceneRect Fit(SceneRect part, double aspect, SceneRect screen)
	{
		if (!(aspect > 0.0) || !double.IsFinite(aspect))
		{
			aspect = screen.Width / Math.Max(1.0, screen.Height);
		}
		double num = Math.Max(1.0, part.Width);
		double num2 = Math.Max(1.0, part.Height);
		if (num / num2 < aspect)
		{
			num = num2 * aspect;
		}
		else
		{
			num2 = num / aspect;
		}
		double num3 = Math.Min(1.0, Math.Min(screen.Width / num, screen.Height / num2));
		num *= num3;
		num2 *= num3;
		double value = part.MidX - num / 2.0;
		double value2 = part.MidY - num2 / 2.0;
		double x = Math.Clamp(value, screen.X, screen.X + screen.Width - num);
		value2 = Math.Clamp(value2, screen.Y, screen.Y + screen.Height - num2);
		return new SceneRect(x, value2, num, num2);
	}

	public static SceneRect LockPart(string? part, double width, double height, double playerSize, double clockSize, bool record)
	{
		SceneRect result = new SceneRect(0.0, 0.0, width, height);
		switch (part)
		{
		case "background":
			return new SceneRect(width * 0.2, 0.0, width * 0.6, height * 0.6);
		case "clock":
		{
			SceneRect sceneRect2 = ClockRoom(width, 1.5);
			double dateSize = LockFace.At(1.5).DateSize;
			return new SceneRect(sceneRect2.X - 2.0 * dateSize, sceneRect2.Y - dateSize, sceneRect2.Width + 4.0 * dateSize, sceneRect2.Height + 2.0 * dateSize);
		}
		case "player":
		{
			LockPlacement lockPlacement = LockLayout.Place(LockMode.Normal, record, stage: false, showDevices: false);
			(double U, double Top) tuple = LockPlayerFit.Sized(width, height, 1.6, clockSize);
			double item = tuple.U;
			double item2 = tuple.Top;
			double num = (width - LockLayout.Window.Width * item) / 2.0;
			double num2 = lockPlacement.CardWidth * item;
			SceneRect sceneRect = new SceneRect(num + lockPlacement.CardCenterX * item - num2 / 2.0, item2 + lockPlacement.CardTop * item, num2, lockPlacement.CardHeight * item);
			(double U, double Top) tuple2 = LockPlayerFit.Sized(width, height, 0.6, clockSize);
			double item3 = tuple2.U;
			double item4 = tuple2.Top;
			double val = (record ? (item4 + (lockPlacement.VinylCenter.Y - 60.0) * item3) : (item4 + lockPlacement.CardTop * item3));
			val = Math.Min(val, sceneRect.Y);
			return Grow(new SceneRect(sceneRect.X, val, sceneRect.Width, sceneRect.Y + sceneRect.Height - val), 0.12);
		}
		default:
			return result;
		}
	}

	public static SceneRect ClockRoom(double width, double size)
	{
		LockClockPlace lockClockPlace = LockFace.At(size);
		double num = Math.Max(LockFace.LongestDay * LockFace.Weekday(width, size).Cap, 3.0 * lockClockPlace.TimeSize);
		return new SceneRect(width / 2.0 - num / 2.0, 96.206, num, lockClockPlace.TimeBaseline - 96.206);
	}

	public static SceneRect DesktopPlayerPart(double left, double top, double unit, double size)
	{
		(double Width, double Height) tuple = DesktopPlayerLayout.CardSize(unit);
		double item = tuple.Width;
		double item2 = tuple.Height;
		double num = 1.6 / Looks.Size(size);
		double num2 = item * num;
		double num3 = item2 * num;
		double num4 = num2;
		return Grow(new SceneRect(left + item / 2.0 - num4 / 2.0, top + item2 / 2.0 - num3 / 2.0, num4, num3), 0.3);
	}

	private static SceneRect Grow(SceneRect r, double by)
	{
		double num = Math.Min(r.Width, r.Height) * by;
		return new SceneRect(r.X - num, r.Y - num, r.Width + 2.0 * num, r.Height + 2.0 * num);
	}
}
