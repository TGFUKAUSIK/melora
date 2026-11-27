namespace Melora.Island;

public static class LevelPanel
{
	public static bool Shows(LevelKind kind)
	{
		if ((uint)kind <= 1u)
		{
			return true;
		}
		return false;
	}

	public static string Symbol(LevelKind kind, double level, bool muted)
	{
		if (kind == LevelKind.Brightness)
		{
			return (level < 0.5) ? "sun.min.fill" : "sun.max.fill";
		}
		if (muted || level < 0.005)
		{
			return "speaker.slash.fill";
		}
		if (level < 1.0 / 3.0)
		{
			return "speaker.fill";
		}
		if (level < 2.0 / 3.0)
		{
			return "speaker.wave.1.fill";
		}
		return "speaker.wave.2.fill";
	}

	public static bool Covers(IslandMode under, LevelHud hud, bool pickerOpen, bool fileDrag)
	{
		if (!Shows(hud.Kind) || fileDrag)
		{
			return false;
		}
		if (!IsOpen(under))
		{
			return true;
		}
		if (hud.OverOpen)
		{
			if (under == IslandMode.Player && pickerOpen)
			{
				return hud.Kind != LevelKind.Volume;
			}
			return true;
		}
		return false;
	}

	private static bool IsOpen(IslandMode mode)
	{
		if (mode == IslandMode.Player || mode == IslandMode.HeadphonesOpen || (uint)(mode - 11) <= 3u)
		{
			return true;
		}
		return false;
	}
}
