using System;
using System.Collections.Generic;
using System.Linq;
using Melora.Displays;
using Melora.Settings;

namespace Melora.Desktop;

public static class DesktopPlayerRules
{
	public static bool Shows(bool on, bool allowed, bool music, bool hasTrack, bool underLock, bool covered, bool sceneShows)
	{
		if (on && allowed && music && hasTrack && !underLock && !covered)
		{
			return !sceneShows;
		}
		return false;
	}

	public static bool Ticks(bool shown, bool playing, bool seen = true)
	{
		return shown && playing && seen;
	}

	public static TimeSpan UntilNextSecond(double position)
	{
		if (!double.IsFinite(position) || position < 0.0)
		{
			position = 0.0;
		}
		double num = Math.Floor(position) + 1.0;
		return TimeSpan.FromSeconds(Math.Max(0.05, num - position + 0.02));
	}

	public static string Choice(MeloraSettings s)
	{
		string desktopPlayerMonitor = s.DesktopPlayerMonitor;
		if (desktopPlayerMonitor == null || desktopPlayerMonitor.Length <= 0)
		{
			return "primary";
		}
		return desktopPlayerMonitor;
	}

	public static DisplayInfo? Shown(MeloraSettings s, IReadOnlyList<DisplayInfo> displays)
	{
		IReadOnlyList<string> ids = DisplayChoice.Resolve(Choice(s), displays);
		if (ids == null || ids.Count <= 0)
		{
			return null;
		}
		return displays.FirstOrDefault((DisplayInfo d) => string.Equals(d.Id, ids[0], StringComparison.OrdinalIgnoreCase));
	}
}
