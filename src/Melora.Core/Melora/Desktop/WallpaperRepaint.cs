using System;
using System.Collections.Generic;
using System.Linq;
using Melora.Wallpapers;

namespace Melora.Desktop;

public sealed class WallpaperRepaint
{
	public static readonly TimeSpan EchoWindow = TimeSpan.FromSeconds(10L);

	private Dictionary<string, string>? shown;

	private long at;

	public void Repainted(IReadOnlyDictionary<string, string> pictures, long now)
	{
		shown = new Dictionary<string, string>(pictures, StringComparer.OrdinalIgnoreCase);
		at = now;
	}

	public bool Recent(long now)
	{
		if (shown != null && now >= at)
		{
			return now - at <= (long)EchoWindow.TotalMilliseconds;
		}
		return false;
	}

	public bool IsEcho(IReadOnlyDictionary<string, string> pictures, long now)
	{
		if (!Recent(now) || shown == null || pictures.Count != shown.Count)
		{
			return false;
		}
		foreach (var (key, b) in pictures)
		{
			if (!shown.TryGetValue(key, out string value) || !string.Equals(value, b, StringComparison.OrdinalIgnoreCase))
			{
				return false;
			}
		}
		return true;
	}

	public static bool PlainPicture(int? kind, bool slideshow, bool span)
	{
		bool flag = ((!kind.HasValue || kind.GetValueOrDefault() == 0) ? true : false);
		if (flag && !slideshow)
		{
			return !span;
		}
		return false;
	}

	public static bool MayRepaint(string? picture)
	{
		if (!string.IsNullOrEmpty(picture) && !picture.Contains("\\IrisService\\", StringComparison.OrdinalIgnoreCase))
		{
			return !WindowsCopy(picture);
		}
		return false;
	}

	public static bool WindowsCopy(string? picture)
	{
		if (!string.IsNullOrEmpty(picture))
		{
			if (!picture.EndsWith("\\Themes\\TranscodedWallpaper", StringComparison.OrdinalIgnoreCase))
			{
				return picture.Contains("\\Themes\\CachedFiles\\", StringComparison.OrdinalIgnoreCase);
			}
			return true;
		}
		return false;
	}

	public static List<(string Monitor, string To)> Sets(IReadOnlyList<RepaintMonitor> monitors, IReadOnlyList<FxRect> areas, Func<string, bool> exists)
	{
		List<(string, string)> list = new List<(string, string)>();
		foreach (RepaintMonitor m in monitors)
		{
			if (areas.Any((FxRect a) => Meets(a, m.Bounds)) && MayRepaint(m.Picture) && exists(m.Picture))
			{
				list.Add((m.Id, m.Picture));
			}
		}
		return list;
	}

	public static string? OneFile(IReadOnlyList<RepaintMonitor> monitors, IReadOnlyList<(string Monitor, string To)> sets)
	{
		Dictionary<string, string> dictionary = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
		foreach (RepaintMonitor monitor in monitors)
		{
			dictionary[monitor.Id] = monitor.Picture;
		}
		return WallpaperSets.OneForAll(dictionary, sets);
	}

	private static bool Meets(FxRect a, FxRect b)
	{
		if (a.X < b.Right && b.X < a.Right && a.Y < b.Bottom)
		{
			return b.Y < a.Bottom;
		}
		return false;
	}
}
