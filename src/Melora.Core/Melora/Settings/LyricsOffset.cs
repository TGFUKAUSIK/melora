using System;
using System.Collections.Generic;
using System.Text.Json;

namespace Melora.Settings;

/// <summary>
/// Per-track lyric timing trims, kept in settings' extension data ("lyricOffsets")
/// so the global sync slider keeps working as the default while a song the person
/// has trimmed remembers its own value. Keys are "title|artist" (lower-cased),
/// matching LyricsFeed.KeyOf's shape. The host records a trim when the sync slider
/// moves while that track is current (see App's settings handler).
/// </summary>
public static class LyricsOffset
{
	private const string OtherKey = "lyricOffsets";

	private static readonly object Gate = new object();

	private static MeloraSettings? cachedFor;

	private static Dictionary<string, double> cached = new Dictionary<string, double>();

	public static string Key(string? title, string? artist)
	{
		if (string.IsNullOrWhiteSpace(title))
		{
			return "";
		}
		return (title.Trim() + "|" + (artist ?? "").Trim()).ToLowerInvariant();
	}

	public static double For(MeloraSettings settings, string? title, string? artist)
	{
		return ForKey(settings, Key(title, artist));
	}

	public static double ForKey(MeloraSettings settings, string? key)
	{
		if (string.IsNullOrEmpty(key))
		{
			return settings.LyricsSyncSeconds;
		}
		string normalized = key.Trim().ToLowerInvariant();
		lock (Gate)
		{
			Dictionary<string, double> map = MapLocked(settings);
			return map.TryGetValue(normalized, out var value)
				? Math.Clamp(value, MeloraSettings.LyricsSyncMin, MeloraSettings.LyricsSyncMax)
				: settings.LyricsSyncSeconds;
		}
	}

	public static bool Has(MeloraSettings settings, string? title, string? artist)
	{
		string key = Key(title, artist);
		if (key.Length == 0)
		{
			return false;
		}
		lock (Gate)
		{
			return MapLocked(settings).ContainsKey(key);
		}
	}

	public static void Set(MeloraSettings settings, string? title, string? artist, double seconds)
	{
		string key = Key(title, artist);
		if (key.Length == 0)
		{
			return;
		}
		lock (Gate)
		{
			Dictionary<string, double> map = Parse(settings);
			map[key] = Math.Clamp(seconds, MeloraSettings.LyricsSyncMin, MeloraSettings.LyricsSyncMax);
			settings.Other ??= new Dictionary<string, JsonElement>();
			settings.Other[OtherKey] = JsonSerializer.SerializeToElement(map);
			cachedFor = settings;
			cached = map;
		}
	}

	private static Dictionary<string, double> MapLocked(MeloraSettings settings)
	{
		if (!ReferenceEquals(cachedFor, settings))
		{
			cached = Parse(settings);
			cachedFor = settings;
		}
		return cached;
	}

	private static Dictionary<string, double> Parse(MeloraSettings settings)
	{
		Dictionary<string, double> map = new Dictionary<string, double>();
		Dictionary<string, JsonElement>? other = settings.Other;
		if (other != null && other.TryGetValue(OtherKey, out var value) && value.ValueKind == JsonValueKind.Object)
		{
			foreach (JsonProperty prop in value.EnumerateObject())
			{
				if (prop.Value.ValueKind == JsonValueKind.Number && prop.Value.TryGetDouble(out double seconds))
				{
					map[prop.Name] = seconds;
				}
			}
		}
		return map;
	}
}
