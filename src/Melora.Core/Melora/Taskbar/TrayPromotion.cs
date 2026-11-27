using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Melora.Taskbar;

public static class TrayPromotion
{
	public const string Absent = "absent";

	public static IReadOnlyList<(string Key, string Before)> ToPromote(IEnumerable<NotifyIconEntry> entries, string exe, IReadOnlySet<string> done, Func<Guid, string?> knownFolder)
	{
		List<(string, string)> list = new List<(string, string)>();
		list.AddRange(from e in entries
			where !done.Contains(e.Key) && IsMelora(e.ExecutablePath, exe, knownFolder)
			select (Key: e.Key, Remember(e.IsPromoted)));
		return new _003C_003Ez__ReadOnlyList<(string, string)>(list);
	}

	public static int CountMelora(IEnumerable<NotifyIconEntry> entries, string exe, Func<Guid, string?> knownFolder)
	{
		return entries.Count((NotifyIconEntry e) => IsMelora(e.ExecutablePath, exe, knownFolder));
	}

	public static string Remember(int? isPromoted)
	{
		return isPromoted?.ToString(CultureInfo.InvariantCulture) ?? "absent";
	}

	public static int? Before(string remembered)
	{
		if (!int.TryParse(remembered, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result))
		{
			return null;
		}
		return result;
	}

	public static bool IsMelora(string? stored, string exe, Func<Guid, string?> knownFolder)
	{
		if (string.IsNullOrWhiteSpace(stored) || string.IsNullOrWhiteSpace(exe))
		{
			return false;
		}
		string text = stored.Trim().Trim('"');
		if (text.StartsWith('{'))
		{
			int num = text.IndexOf('}');
			if (num >= 0 && Guid.TryParse(text.Substring(0, num + 1), out var result))
			{
				string text2 = knownFolder(result);
				if (text2 != null)
				{
					text = text2.TrimEnd('\\', '/') + text.Substring(num + 1);
					goto IL_007c;
				}
			}
			return false;
		}
		goto IL_007c;
		IL_007c:
		return string.Equals(Normal(text), Normal(exe), StringComparison.OrdinalIgnoreCase);
	}

	private static string Normal(string p)
	{
		return p.Replace('/', '\\').TrimEnd('\\');
	}
}
