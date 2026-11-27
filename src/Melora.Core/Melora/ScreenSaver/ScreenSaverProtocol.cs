using System;
using System.Collections.Generic;
using System.Globalization;

namespace Melora.ScreenSaver;

public static class ScreenSaverProtocol
{
	public const string TrayWindowClass = "Melora.Tray";

	public const string Message = "Melora.ScreenSaver";

	public const int Configure = 2;

	public const int HostShown = 3;

	public const int HostGone = 4;

	public const int HostFailed = 5;

	public const string HostArg = "--screen-saver-host";

	public const string SettingsArg = "--screen-saver-settings";

	public const string HostLog = "Melora-screensaver";

	public static readonly TimeSpan HostWait = TimeSpan.FromSeconds(15L);

	public static readonly TimeSpan HostEndWait = TimeSpan.FromSeconds(3L);

	public static readonly TimeSpan MusicWait = TimeSpan.FromSeconds(2L);

	public const string GraceKey = "SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion\\Winlogon";

	public const string GraceValue = "ScreenSaverGracePeriod";

	public static TimeSpan LockHold(object? grace)
	{
		long result;
		long value = ((grace is int num) ? num : ((!(grace is string text) || !long.TryParse(text.Trim(), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out result)) ? 5 : result));
		return TimeSpan.FromSeconds(Math.Clamp(value, 0L, 600L) + 1);
	}

	public static string ShownEvent(string userSid)
	{
		return "Local\\Melora.ScreenSaver.Shown." + userSid;
	}

	public static string GoneEvent(string userSid)
	{
		return "Local\\Melora.ScreenSaver.Gone." + userSid;
	}

	public static int? HostPid(IReadOnlyList<string> args)
	{
		for (int i = 0; i < args.Count; i++)
		{
			int result;
			if (string.Equals(args[i], "--screen-saver-host", StringComparison.OrdinalIgnoreCase))
			{
				return (i + 1 < args.Count && int.TryParse(args[i + 1], NumberStyles.None, CultureInfo.InvariantCulture, out result)) ? result : 0;
			}
		}
		return null;
	}

	public static string? DesktopPath(string? station, string? desktop)
	{
		if (!string.IsNullOrEmpty(station) && !string.IsNullOrEmpty(desktop) && !station.Contains('\\') && !desktop.Contains('\\'))
		{
			return station + "\\" + desktop;
		}
		return null;
	}

	public static bool IsScreenSaverDesktop(string? desktopName)
	{
		if (!string.Equals(desktopName, "Screen-saver", StringComparison.OrdinalIgnoreCase))
		{
			return string.Equals(desktopName, "ScreenSaver", StringComparison.OrdinalIgnoreCase);
		}
		return true;
	}
}
