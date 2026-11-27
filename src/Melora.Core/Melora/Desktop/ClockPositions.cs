using System;
using Melora.Settings;

namespace Melora.Desktop;

public static class ClockPositions
{
	public static readonly ClockPosition[] All = new ClockPosition[3]
	{
		ClockPosition.Top,
		ClockPosition.Center,
		ClockPosition.Bottom
	};

	public const double TopY = 0.25;

	public const double CenterY = 0.473;

	public const double BottomY = 0.8;

	public static double Y(ClockPosition position)
	{
		return position switch
		{
			ClockPosition.Top => 0.25, 
			ClockPosition.Bottom => 0.8, 
			_ => 0.473, 
		};
	}

	public static ClockPlace Place(ClockPosition position)
	{
		return new ClockPlace(0.5, Y(position));
	}

	public static string Key(ClockPosition position)
	{
		return position switch
		{
			ClockPosition.Top => "top", 
			ClockPosition.Bottom => "bottom", 
			_ => "center", 
		};
	}

	public static ClockPosition Parse(string? key)
	{
		if (!(key == "top"))
		{
			if (key == "bottom")
			{
				return ClockPosition.Bottom;
			}
			return ClockPosition.Center;
		}
		return ClockPosition.Top;
	}

	public static ClockPosition Of(MeloraSettings s)
	{
		return Parse(s.DesktopClockPosition);
	}

	public static ClockPosition Nearest(double y)
	{
		if (!double.IsFinite(y))
		{
			return ClockPosition.Center;
		}
		ClockPosition clockPosition = ClockPosition.Center;
		ClockPosition[] all = All;
		foreach (ClockPosition clockPosition2 in all)
		{
			if (Math.Abs(Y(clockPosition2) - y) < Math.Abs(Y(clockPosition) - y))
			{
				clockPosition = clockPosition2;
			}
		}
		return clockPosition;
	}
}
