using System.Collections.Generic;
using System.Globalization;

namespace Melora.ScreenSaver;

public static class ScreenSaverArgs
{
	public static ScreenSaverAsk Parse(IReadOnlyList<string> args)
	{
		if (args.Count == 0)
		{
			return new ScreenSaverAsk(ScreenSaverKind.Configure, 0L);
		}
		string text = args[0].Trim();
		bool flag = text.Length < 2;
		if (!flag)
		{
			char c = text[0];
			bool flag2 = ((c == '-' || c == '/') ? true : false);
			flag = !flag2;
		}
		if (flag)
		{
			return new ScreenSaverAsk(ScreenSaverKind.Unknown, 0L);
		}
		string text2 = text.Substring(2).TrimStart(':', '=', ' ');
		if (text2.Length == 0 && args.Count > 1)
		{
			text2 = args[1].Trim();
		}
		long result;
		long window = (long.TryParse(text2, NumberStyles.None, CultureInfo.InvariantCulture, out result) ? result : 0);
		switch (char.ToLowerInvariant(text[1]))
		{
		case 's':
			return new ScreenSaverAsk(ScreenSaverKind.Show, 0L);
		case 'l':
		case 'p':
			return new ScreenSaverAsk(ScreenSaverKind.Preview, window);
		case 'c':
			return new ScreenSaverAsk(ScreenSaverKind.Configure, window);
		case 'a':
			return new ScreenSaverAsk(ScreenSaverKind.Password, window);
		default:
			return new ScreenSaverAsk(ScreenSaverKind.Unknown, 0L);
		}
	}
}
