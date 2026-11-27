using System;
using System.Collections.Generic;
using System.Linq;
using Melora.Storage;

namespace Melora.Wallpapers;

public static class WallpaperSets
{
	public static string? OneForAll(IReadOnlyDictionary<string, string> pictures, IReadOnlyList<(string Monitor, string To)> sets)
	{
		if (sets.Count == 0 || pictures.Count == 0)
		{
			return null;
		}
		string to = sets[0].To;
		if (string.IsNullOrWhiteSpace(to) || sets.Any<(string, string)>(((string Monitor, string To) s) => !MeloraData.Same(s.To, to)))
		{
			return null;
		}
		foreach (KeyValuePair<string, string> picture in pictures)
		{
			var (monitor, path) = picture;
			if (!sets.Any<(string, string)>(((string Monitor, string To) s) => string.Equals(s.Monitor, monitor, StringComparison.OrdinalIgnoreCase)) && !MeloraData.Same(path, to))
			{
				return null;
			}
		}
		return to;
	}
}
