using System;
using System.Collections.Generic;
using System.Text.Json;

namespace Melora.Settings;

/// <summary>
/// Per-track lyric source pins, set by the wrong-lyrics picker: when the
/// automatic match fetched the wrong version, the chosen candidate's
/// name/artist/duration is remembered here (extension data, host-owned) and
/// the fetcher uses it instead of the player's metadata next time.
/// </summary>
public static class LyricsPins
{
	public sealed record Pin(string Name, string Artist, double Duration);

	private const string OtherKey = "lyricPins";

	public static Pin? Get(MeloraSettings settings, string? title, string? artist)
	{
		string key = LyricsOffset.Key(title, artist);
		if (key.Length == 0)
		{
			return null;
		}
		Dictionary<string, JsonElement>? other = settings.Other;
		if (other == null || !other.TryGetValue(OtherKey, out var value) || value.ValueKind != JsonValueKind.Object)
		{
			return null;
		}
		if (!value.TryGetProperty(key, out var pin) || pin.ValueKind != JsonValueKind.Object)
		{
			return null;
		}
		string name = pin.TryGetProperty("n", out var n) && n.ValueKind == JsonValueKind.String ? n.GetString() ?? "" : "";
		string pinArtist = pin.TryGetProperty("a", out var a) && a.ValueKind == JsonValueKind.String ? a.GetString() ?? "" : "";
		double duration = pin.TryGetProperty("d", out var d) && d.ValueKind == JsonValueKind.Number && d.TryGetDouble(out double seconds) ? seconds : 0.0;
		return name.Length > 0 ? new Pin(name, pinArtist, duration) : null;
	}

	public static bool Has(MeloraSettings settings, string? title, string? artist)
	{
		return Get(settings, title, artist) != null;
	}

	public static void Set(MeloraSettings settings, string? title, string? artist, string name, string pinArtist, double duration)
	{
		string key = LyricsOffset.Key(title, artist);
		if (key.Length == 0)
		{
			return;
		}
		Dictionary<string, JsonElement> other = (settings.Other ??= new Dictionary<string, JsonElement>());
		Dictionary<string, JsonElement> pins = ReadAll(other);
		pins[key] = JsonSerializer.SerializeToElement(new Dictionary<string, object>
		{
			["n"] = name,
			["a"] = pinArtist,
			["d"] = duration
		});
		other[OtherKey] = JsonSerializer.SerializeToElement(pins);
	}

	public static void Clear(MeloraSettings settings, string? title, string? artist)
	{
		string key = LyricsOffset.Key(title, artist);
		Dictionary<string, JsonElement>? other = settings.Other;
		if (key.Length == 0 || other == null)
		{
			return;
		}
		Dictionary<string, JsonElement> pins = ReadAll(other);
		if (pins.Remove(key))
		{
			other[OtherKey] = JsonSerializer.SerializeToElement(pins);
		}
	}

	private static Dictionary<string, JsonElement> ReadAll(Dictionary<string, JsonElement> other)
	{
		Dictionary<string, JsonElement> pins = new Dictionary<string, JsonElement>();
		if (other.TryGetValue(OtherKey, out var value) && value.ValueKind == JsonValueKind.Object)
		{
			foreach (JsonProperty prop in value.EnumerateObject())
			{
				pins[prop.Name] = prop.Value.Clone();
			}
		}
		return pins;
	}
}
