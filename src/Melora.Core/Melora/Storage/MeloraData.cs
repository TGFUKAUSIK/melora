using System;
using System.Collections.Generic;
using System.IO;

namespace Melora.Storage;

public static class MeloraData
{
	public const string FolderName = "Melora.Data";

	public const string OldFolderName = "Melora";

	public const string Logs = "logs";

	public const string Wallpapers = "Wallpapers";

	public const string Cache = "Cache";

	public const string Lyrics = "Lyrics";

	public const string KeySounds = "KeySounds";

	public const string LockScreen = "LockScreen";

	public const string LicenceState = ".state";

	public const string Weather = "weather.json";

	public static readonly IReadOnlyList<string> Items = new global::_003C_003Ez__ReadOnlyArray<string>(new string[8] { "logs", "Wallpapers", "Cache", "Lyrics", "KeySounds", "LockScreen", ".state", "weather.json" });

	public static string Root => In(LocalAppData);

	public static string OldRoot => OldIn(LocalAppData);

	public static string LogsFolder => Path.Combine(Root, "logs");

	public static string LyricsFolder => Path.Combine(Root, "Lyrics");

	public static string CoversFolder => Path.Combine(Root, "Cache", "covers");

	public static string PreviewsFolder => Path.Combine(Root, "Cache", "Previews");

	public static string KeySoundsFolder => Path.Combine(Root, "KeySounds");

	public static string LockScreenFolder => Path.Combine(Root, "LockScreen");

	public static string LicenceStateFile => Path.Combine(Root, ".state");

	public static string WeatherFile => Path.Combine(Root, "weather.json");

	private static string LocalAppData => Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

	public static string In(string localAppData)
	{
		return Path.Combine(localAppData, "Melora.Data");
	}

	public static string OldIn(string localAppData)
	{
		return Path.Combine(localAppData, "Melora");
	}

	public static string Follow(string path, string? oldRoot = null, string? root = null)
	{
		if (string.IsNullOrWhiteSpace(path))
		{
			return path;
		}
		if (oldRoot == null)
		{
			oldRoot = OldRoot;
		}
		if (root == null)
		{
			root = Root;
		}
		foreach (string item in Items)
		{
			string folder = Path.Combine(oldRoot, item);
			if (Same(path, folder))
			{
				return Path.Combine(root, item);
			}
			if (Below(path, folder, out string rest))
			{
				return Path.Combine(root, item, rest);
			}
		}
		return path;
	}

	public static string? Locate(string? path, Func<string, bool> exists, string? oldRoot = null, string? root = null)
	{
		if (string.IsNullOrWhiteSpace(path) || exists(path))
		{
			return path;
		}
		string text = Follow(path, oldRoot, root);
		if (!(text != path) || !exists(text))
		{
			return path;
		}
		return text;
	}

	public static string? ItemHolding(string? path, string? root = null)
	{
		if (string.IsNullOrWhiteSpace(path))
		{
			return null;
		}
		if (root == null)
		{
			root = Root;
		}
		foreach (string item in Items)
		{
			string folder = Path.Combine(root, item);
			if (Same(path, folder) || Below(path, folder, out string _))
			{
				return item;
			}
		}
		return null;
	}

	internal static bool Same(string path, string folder)
	{
		if (TryFull(path, out string full) && TryFull(folder, out string full2))
		{
			return string.Equals(Path.TrimEndingDirectorySeparator(full), Path.TrimEndingDirectorySeparator(full2), StringComparison.OrdinalIgnoreCase);
		}
		return false;
	}

	internal static bool Below(string path, string folder, out string rest)
	{
		rest = "";
		if (!TryFull(path, out string full) || !TryFull(folder, out string full2))
		{
			return false;
		}
		string text = Path.TrimEndingDirectorySeparator(full2) + Path.DirectorySeparatorChar;
		if (!full.StartsWith(text, StringComparison.OrdinalIgnoreCase) || full.Length == text.Length)
		{
			return false;
		}
		rest = full.Substring(text.Length);
		return true;
	}

	private static bool TryFull(string path, out string full)
	{
		full = "";
		if (string.IsNullOrWhiteSpace(path))
		{
			return false;
		}
		try
		{
			full = Path.GetFullPath(path.Trim());
			return Path.IsPathFullyQualified(full);
		}
		catch (Exception ex) when (((ex is ArgumentException || ex is NotSupportedException || ex is PathTooLongException) ? 1 : 0) != 0)
		{
			return false;
		}
	}
}
