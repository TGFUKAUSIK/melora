using System;
using System.Collections.Generic;
using System.Linq;

namespace Melora.Wallpapers;

public static class WallpaperMonitors
{
	public static IReadOnlyList<WallpaperMonitor> MainFirst(IReadOnlyList<WallpaperMonitor> monitors)
	{
		int main = -1;
		for (int i = 0; i < monitors.Count; i++)
		{
			if (monitors[i].Main)
			{
				main = i;
				break;
			}
		}
		if (main <= 0)
		{
			return monitors;
		}
		List<WallpaperMonitor> list = new List<WallpaperMonitor>();
		list.Add(monitors[main]);
		list.AddRange(monitors.Where((WallpaperMonitor _, int num) => num != main));
		return new _003C_003Ez__ReadOnlyList<WallpaperMonitor>(list);
	}

	public static IReadOnlyList<WallpaperMonitor> Ordered(IEnumerable<WallpaperMonitor> monitors)
	{
		return (from m in monitors
			where m.Width > 0 && m.Height > 0
			group m by (Left: m.Left, Top: m.Top, Width: m.Width, Height: m.Height) into g
			select g.First() into m
			orderby m.Left, m.Top
			select m).ThenBy<WallpaperMonitor, string>((WallpaperMonitor m) => m.Id, StringComparer.OrdinalIgnoreCase).ToList();
	}
}
