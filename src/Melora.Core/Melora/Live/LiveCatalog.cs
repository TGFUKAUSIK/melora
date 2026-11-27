using System;

namespace Melora.Live;

public static class LiveCatalog
{
	public static readonly LiveSceneKind[] All = new LiveSceneKind[12]
	{
		LiveSceneKind.Wall,
		LiveSceneKind.Orb,
		LiveSceneKind.Sea,
		LiveSceneKind.Dream,
		LiveSceneKind.Fall,
		LiveSceneKind.Silk,
		LiveSceneKind.Aurora,
		LiveSceneKind.Shoal,
		LiveSceneKind.Veil,
		LiveSceneKind.Lane,
		LiveSceneKind.Tide,
		LiveSceneKind.City
	};

	public const double ReactionMin = 0.4;

	public const double ReactionMax = 1.6;

	public const double SpeedMin = 0.5;

	public const double SpeedMax = 1.6;

	public static string Raw(LiveSceneKind kind)
	{
		return kind switch
		{
			LiveSceneKind.Orb => "orb", 
			LiveSceneKind.Sea => "sea", 
			LiveSceneKind.Dream => "dream", 
			LiveSceneKind.Fall => "fall", 
			LiveSceneKind.Silk => "silk", 
			LiveSceneKind.Aurora => "aurora", 
			LiveSceneKind.Shoal => "shoal", 
			LiveSceneKind.Veil => "veil", 
			LiveSceneKind.Lane => "lane", 
			LiveSceneKind.Tide => "tide", 
			LiveSceneKind.City => "city", 
			_ => "wall", 
		};
	}

	public static LiveSceneKind Parse(string? raw)
	{
		LiveSceneKind[] all = All;
		foreach (LiveSceneKind liveSceneKind in all)
		{
			if (string.Equals(Raw(liveSceneKind), raw, StringComparison.Ordinal))
			{
				return liveSceneKind;
			}
		}
		return LiveSceneKind.Wall;
	}

	public static string NameKey(LiveSceneKind kind)
	{
		return "Live.Name." + Raw(kind);
	}

	public static string HintKey(LiveSceneKind kind)
	{
		return "Live.Hint." + Raw(kind);
	}

	public static bool Free(LiveSceneKind kind)
	{
		switch (kind)
		{
		case LiveSceneKind.Wall:
		case LiveSceneKind.Orb:
		case LiveSceneKind.Dream:
		case LiveSceneKind.Fall:
		case LiveSceneKind.Silk:
		case LiveSceneKind.Tide:
			return true;
		default:
			return false;
		}
	}

	public static bool AllOpen(string? licenceStatus)
	{
		switch (licenceStatus)
		{
		case null:
		case "activated":
		case "free":
			return true;
		default:
			return false;
		}
	}

	public static bool Allowed(LiveSceneKind kind, string? licenceStatus)
	{
		if (!Free(kind))
		{
			return AllOpen(licenceStatus);
		}
		return true;
	}

	public static bool Locked(LiveSceneKind kind, string? licenceStatus)
	{
		return !Allowed(kind, licenceStatus);
	}

	public static LiveSceneKind Drawn(LiveSceneKind picked, string? licenceStatus)
	{
		if (!Allowed(picked, licenceStatus))
		{
			return LiveSceneKind.Wall;
		}
		return picked;
	}

	public static double BottomLuma(LiveSceneKind kind)
	{
		return kind switch
		{
			LiveSceneKind.Dream => 0.7, 
			LiveSceneKind.Aurora => 0.38, 
			LiveSceneKind.Lane => 0.3, 
			LiveSceneKind.Veil => 0.19, 
			LiveSceneKind.Wall => 0.15, 
			LiveSceneKind.City => 0.15, 
			LiveSceneKind.Shoal => 0.14, 
			LiveSceneKind.Silk => 0.1, 
			LiveSceneKind.Sea => 0.03, 
			LiveSceneKind.Fall => 0.02, 
			LiveSceneKind.Orb => 0.0, 
			LiveSceneKind.Tide => 0.0, 
			_ => 0.12, 
		};
	}

	public static double Reaction(double value)
	{
		if (!double.IsFinite(value))
		{
			return 1.0;
		}
		return Math.Clamp(value, 0.4, 1.6);
	}

	public static double Speed(double value)
	{
		if (!double.IsFinite(value))
		{
			return 1.0;
		}
		return Math.Clamp(value, 0.5, 1.6);
	}
}
