using System;
using Melora.Settings;

namespace Melora.Desktop;

public static class DesktopPlaces
{
	public static ClockPlace Clock(MeloraSettings s)
	{
		return Read(s.DesktopClockX, s.DesktopClockY) ?? ClockPositions.Place(ClockPositions.Of(s));
	}

	public static ClockPlace Player(MeloraSettings s)
	{
		return Read(s.DesktopPlayerX, s.DesktopPlayerY) ?? OfPosition(Looks.PlayerPlace(s));
	}

	public static bool PlayerUnderClock(MeloraSettings s)
	{
		if (Read(s.DesktopPlayerX, s.DesktopPlayerY).HasValue)
		{
			return s.DesktopPlayerUnderClock;
		}
		return Looks.PlayerPlace(s) == DesktopPlayerPlace.UnderClock;
	}

	public static DeskPlaces Of(MeloraSettings s)
	{
		return new DeskPlaces(Clock(s), PlayerUnderClock(s), Player(s));
	}

	public static void SetPlayerUnderClock(MeloraSettings s, bool on)
	{
		if (!Read(s.DesktopPlayerX, s.DesktopPlayerY).HasValue)
		{
			(double, double) tuple = Keep(Player(s));
			double? desktopPlayerX = tuple.Item1;
			double? desktopPlayerY = tuple.Item2;
			s.DesktopPlayerX = desktopPlayerX;
			s.DesktopPlayerY = desktopPlayerY;
		}
		s.DesktopPlayerUnderClock = on;
	}

	public static bool LetGo(MeloraSettings before, MeloraSettings after)
	{
		if (PlayerUnderClock(before) && !PlayerUnderClock(after))
		{
			return !HasOwnPlace(before);
		}
		return false;
	}

	public static bool HasOwnPlace(MeloraSettings s)
	{
		return Read(s.DesktopPlayerX, s.DesktopPlayerY).HasValue;
	}

	public static ClockPlace OfPosition(DesktopPlayerPlace position)
	{
		return position switch
		{
			DesktopPlayerPlace.Top => ClockPositions.Place(ClockPosition.Top), 
			DesktopPlayerPlace.Bottom => ClockPositions.Place(ClockPosition.Bottom), 
			_ => ClockPositions.Place(ClockPosition.Center), 
		};
	}

	private static ClockPlace? Read(double? x, double? y)
	{
		if (x.HasValue)
		{
			double valueOrDefault = x.GetValueOrDefault();
			if (y.HasValue)
			{
				double valueOrDefault2 = y.GetValueOrDefault();
				if (double.IsFinite(valueOrDefault) && double.IsFinite(valueOrDefault2))
				{
					return new ClockPlace(valueOrDefault, valueOrDefault2).Clamped;
				}
			}
		}
		return null;
	}

	public static (double X, double Y) Keep(ClockPlace place)
	{
		ClockPlace clamped = place.Clamped;
		return (X: Math.Round(clamped.X, 4), Y: Math.Round(clamped.Y, 4));
	}
}
