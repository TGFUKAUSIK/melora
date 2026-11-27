using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;

namespace Melora.Wallpapers;

public static class WallpaperRescue
{
	public sealed record Plan(IReadOnlyList<(string From, string To)> Copies, IReadOnlyList<(string Monitor, string To)> Sets);

	public static string KeepFolder
	{
		get
		{
			return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Microsoft", "Windows", "Themes", "Melora");
		}
	}

	public static Plan For(IReadOnlyDictionary<string, string> pictures, IEnumerable<string> roots, string keep)
	{
		List<string> source = roots.Where((string r) => !string.IsNullOrWhiteSpace(r)).ToList();
		List<(string, string)> list = new List<(string, string)>();
		List<(string, string)> list2 = new List<(string, string)>();
		Dictionary<string, string> dictionary = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
		HashSet<string> hashSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		foreach (KeyValuePair<string, string> item2 in pictures.OrderBy<KeyValuePair<string, string>, string>((KeyValuePair<string, string> p) => p.Key, StringComparer.Ordinal))
		{
			var (item, picture) = item2;
			if (!string.IsNullOrWhiteSpace(picture) && source.Any((string f) => Inside(picture, f)))
			{
				string text3 = Full(picture);
				if (!dictionary.TryGetValue(text3, out var value))
				{
					value = FreeName(keep, Path.GetFileName(text3), hashSet);
					hashSet.Add(value);
					dictionary[text3] = value;
					list.Add((text3, value));
				}
				list2.Add((item, value));
			}
		}
		return new Plan(list, list2);
	}

	public static bool Inside(string path, string folder)
	{
		if (string.IsNullOrWhiteSpace(path) || string.IsNullOrWhiteSpace(folder))
		{
			return false;
		}
		try
		{
			string value = Path.TrimEndingDirectorySeparator(Full(folder)) + Path.DirectorySeparatorChar;
			return Full(path).StartsWith(value, StringComparison.OrdinalIgnoreCase);
		}
		catch (Exception ex) when (((ex is ArgumentException || ex is NotSupportedException || ex is PathTooLongException) ? 1 : 0) != 0)
		{
			return false;
		}
	}

	private static string Full(string path)
	{
		return Path.GetFullPath(path.Trim());
	}

	private static string FreeName(string keep, string name, HashSet<string> taken)
	{
		string text = Path.Combine(keep, name);
		int num = 2;
		while (taken.Contains(text))
		{
			text = Path.Combine(keep, $"{Path.GetFileNameWithoutExtension(name)} ({num}){Path.GetExtension(name)}");
			num++;
		}
		return text;
	}
}
