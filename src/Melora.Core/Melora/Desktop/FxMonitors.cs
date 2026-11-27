using System;
using System.Collections.Generic;
using System.Linq;
using Melora.Displays;
using Melora.Settings;

namespace Melora.Desktop;

public static class FxMonitors
{
	public static string Choice(MeloraSettings s)
	{
		string wallpaperFxMonitor = s.WallpaperFxMonitor;
		if (!(wallpaperFxMonitor == "primary"))
		{
			if (wallpaperFxMonitor != null && DisplayChoice.IsMonitor(wallpaperFxMonitor))
			{
				return wallpaperFxMonitor;
			}
			return "all";
		}
		return "primary";
	}

	public static IReadOnlyList<string> Resolve(MeloraSettings s, IReadOnlyList<DisplayInfo> displays)
	{
		return DisplayChoice.Resolve(Choice(s), displays);
	}

	public static DisplayInfo? Shown(MeloraSettings s, IReadOnlyList<DisplayInfo> displays)
	{
		IReadOnlyList<string> ids = Resolve(s, displays);
		if (ids == null || ids.Count <= 0)
		{
			return null;
		}
		return displays.FirstOrDefault((DisplayInfo d) => string.Equals(d.Id, ids[0], StringComparison.OrdinalIgnoreCase));
	}

	public static IReadOnlyList<(bool Covered, FxRect Picture)> Desk(IReadOnlyList<FxRect> monitors, IReadOnlyList<bool> covered, bool span, bool parallax, double amount, double x, double y)
	{
		FxRect desktop = FxRect.Around(monitors);
		List<(bool, FxRect)> list = new List<(bool, FxRect)>(monitors.Count);
		for (int i = 0; i < monitors.Count; i++)
		{
			FxRect monitor = monitors[i];
			bool flag = i < covered.Count && covered[i];
			FxRect frame = Parallax.Frame(span, monitor, desktop);
			list.Add((flag, (flag && parallax) ? Parallax.Aim(frame, monitor, amount, x, y) : Parallax.Placed(frame, monitor, 0.0, (X: 0.0, Y: 0.0))));
		}
		return list;
	}
}
