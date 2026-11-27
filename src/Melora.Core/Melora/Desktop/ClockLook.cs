using System;
using Melora.Settings;

namespace Melora.Desktop;

public readonly record struct ClockLook(bool On, bool Date, bool Time, ClockInk Ink, Rgb Custom, double Size, bool Glow, bool Transparent)
{
	public double Opacity
	{
		get
		{
			if (!Transparent)
			{
				return 1.0;
			}
			return 0.55;
		}
	}

	public const double SizeMin = 0.5;

	public const double SizeMax = 1.6;

	public const double TransparentOpacity = 0.55;

	public static readonly ClockLook Default = new ClockLook(On: true, Date: true, Time: true, ClockInk.White, ClockInks.CustomDefault, 1.0, Glow: true, Transparent: false);

	public static ClockLook From(MeloraSettings s)
	{
		return new ClockLook(s.DesktopClock, s.DesktopClockDate, s.DesktopClockTime, ClockInks.Parse(s.DesktopClockColor), ClockInks.Hex(s.DesktopClockCustomColor) ?? ClockInks.CustomDefault, double.IsFinite(s.DesktopClockSize) ? Math.Clamp(s.DesktopClockSize, 0.5, 1.6) : 1.0, s.DesktopClockGlow, s.DesktopClockTransparent);
	}
}
