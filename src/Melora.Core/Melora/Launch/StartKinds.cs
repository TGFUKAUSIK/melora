using System;
using System.Collections.Generic;
using System.Linq;

namespace Melora.Launch;

public static class StartKinds
{
	public const string LoginArg = "--login";

	public const string UpdatedArg = "--updated";

	public static readonly TimeSpan OpenAfter = TimeSpan.FromSeconds(0.9);

	public static StartKind Of(IReadOnlyList<string> args, bool restartedByUpdater = false)
	{
		if (Has("--screen-saver-host"))
		{
			return StartKind.ScreenSaverHost;
		}
		if (Has("--quit") || Has("--audio-probe") || Has("--lyrics") || Has("--screen-saver-settings") || args.Any((string a) => a.StartsWith("--render-", StringComparison.OrdinalIgnoreCase) || a.StartsWith("--veloapp-", StringComparison.OrdinalIgnoreCase)))
		{
			return StartKind.Tool;
		}
		if (restartedByUpdater || Has("--updated"))
		{
			return StartKind.UpdateRestart;
		}
		if (Has("--login"))
		{
			return StartKind.Login;
		}
		return StartKind.Manual;
		bool Has(string flag)
		{
			return args.Any((string a) => string.Equals(a, flag, StringComparison.OrdinalIgnoreCase));
		}
	}

	public static bool Opens(StartKind kind)
	{
		return kind == StartKind.Manual;
	}

	public static string Opening(bool allowed, bool welcomed)
	{
		if (allowed)
		{
			if (welcomed)
			{
				return "mini.show";
			}
			return "welcome";
		}
		return "code";
	}
}
