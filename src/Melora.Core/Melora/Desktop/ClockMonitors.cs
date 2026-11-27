using System;
using System.Collections.Generic;
using System.Linq;
using Melora.Displays;
using Melora.Settings;

namespace Melora.Desktop;

public static class ClockMonitors
{
	private static bool Same(string a, string b)
	{
		return string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
	}

	public static string Choice(MeloraSettings s)
	{
		string desktopClockMonitor = s.DesktopClockMonitor;
		if (desktopClockMonitor == null || desktopClockMonitor.Length <= 0)
		{
			string desktopMonitor = s.DesktopMonitor;
			if (desktopMonitor == null || desktopMonitor.Length <= 0)
			{
				return "primary";
			}
			return desktopMonitor;
		}
		return desktopClockMonitor;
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
		return displays.FirstOrDefault((DisplayInfo d) => Same(d.Id, ids[0]));
	}
}
