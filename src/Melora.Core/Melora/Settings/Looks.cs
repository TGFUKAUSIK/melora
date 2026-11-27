using System;

namespace Melora.Settings;

public static class Looks
{
	public const double SizeMin = 0.6;

	public const double SizeMax = 1.6;

	public const string SpanBeforeKey = "wallpaperSpanBefore";

	public static double Unit(double v, double fallback)
	{
		if (!double.IsFinite(v))
		{
			return fallback;
		}
		return Math.Clamp(v, 0.0, 1.0);
	}

	public static double Size(double v)
	{
		if (!double.IsFinite(v))
		{
			return 1.0;
		}
		return Math.Clamp(v, 0.6, 1.6);
	}

	public static LockBackgroundKind Background(MeloraSettings s)
	{
		return ParseBackground(s.LockBackground);
	}

	public static double LockBlur(MeloraSettings s)
	{
		return Unit(s.LockBlur, 1.0);
	}

	public static double LockPlayerOpacity(MeloraSettings s)
	{
		return Unit(s.LockPlayerOpacity, 1.0);
	}

	public static double LockPlayerSize(MeloraSettings s)
	{
		return Size(s.LockPlayerSize);
	}

	public static double DesktopPlayerOpacity(MeloraSettings s)
	{
		return Unit(s.DesktopPlayerOpacity, 0.0);
	}

	public static double DesktopPlayerSize(MeloraSettings s)
	{
		return Size(s.DesktopPlayerSize);
	}

	public static DesktopPlayerPlace PlayerPlace(MeloraSettings s)
	{
		return ParsePlace(s.DesktopPlayerPosition);
	}

	public static double ParallaxAmount(MeloraSettings s)
	{
		return Unit(s.WallpaperParallaxAmount, 0.5);
	}

	public static LockBackgroundKind ParseBackground(string? key)
	{
		return key switch
		{
			"desktop" => LockBackgroundKind.Desktop, 
			"picture" => LockBackgroundKind.Picture, 
			"live" => LockBackgroundKind.Live, 
			_ => LockBackgroundKind.Cover, 
		};
	}

	public static string Key(LockBackgroundKind kind)
	{
		return kind switch
		{
			LockBackgroundKind.Desktop => "desktop", 
			LockBackgroundKind.Picture => "picture", 
			LockBackgroundKind.Live => "live", 
			_ => "cover", 
		};
	}

	public static DesktopPlayerPlace ParsePlace(string? key)
	{
		return key switch
		{
			"top" => DesktopPlayerPlace.Top, 
			"center" => DesktopPlayerPlace.Center, 
			"bottom" => DesktopPlayerPlace.Bottom, 
			_ => DesktopPlayerPlace.UnderClock, 
		};
	}

	public static string Key(DesktopPlayerPlace place)
	{
		return place switch
		{
			DesktopPlayerPlace.Top => "top", 
			DesktopPlayerPlace.Center => "center", 
			DesktopPlayerPlace.Bottom => "bottom", 
			_ => "underClock", 
		};
	}
}
