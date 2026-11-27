using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;
using Melora.Audio;
using Melora.Displays;
using Melora.Settings;
using Melora.Wallpapers;

namespace Melora.Ipc;

public sealed class UiMessage
{
	[JsonPropertyName("type")]
	public string Type { get; set; } = "";

	[JsonPropertyName("name")]
	public string? Name { get; set; }

	[JsonPropertyName("arg")]
	public double? Arg { get; set; }

	[JsonPropertyName("text")]
	public string? Text { get; set; }

	[JsonPropertyName("anchor")]
	public int[]? Anchor { get; set; }

	[JsonPropertyName("settings")]
	public MeloraSettings? Settings { get; set; }

	[JsonPropertyName("track")]
	public TrackState? Track { get; set; }

	[JsonPropertyName("islandMusic")]
	public bool? IslandMusic { get; set; }

	[JsonPropertyName("artwork")]
	public byte[]? Artwork { get; set; }

	[JsonPropertyName("tint")]
	public uint? Tint { get; set; }

	[JsonPropertyName("update")]
	public UpdateState? Update { get; set; }

	[JsonPropertyName("licence")]
	public LicenceState? Licence { get; set; }

	[JsonPropertyName("seq")]
	public long? Seq { get; set; }

	[JsonPropertyName("mixer")]
	public MixerState? Mixer { get; set; }

	[JsonPropertyName("peaks")]
	public Dictionary<string, double>? Peaks { get; set; }

	[JsonPropertyName("target")]
	public string? Target { get; set; }

	[JsonPropertyName("login")]
	public bool? Login { get; set; }

	[JsonPropertyName("glowDeaf")]
	public bool? GlowDeaf { get; set; }

	[JsonPropertyName("hotkeysTaken")]
	public string[]? HotkeysTaken { get; set; }

	[JsonPropertyName("hotkeysTyping")]
	public Dictionary<string, string>? HotkeysTyping { get; set; }

	[JsonPropertyName("weather")]
	public string? Weather { get; set; }

	[JsonPropertyName("displays")]
	public List<DisplayInfo>? Displays { get; set; }

	[JsonPropertyName("screenSaverBlocked")]
	public string? ScreenSaverBlocked { get; set; }

	[JsonPropertyName("liveTrouble")]
	public string? LiveTrouble { get; set; }

	[JsonPropertyName("wallpaper")]
	public long? Wallpaper { get; set; }

	[JsonPropertyName("wallpaperSet")]
	public OwnWallpaperSet? WallpaperSet { get; set; }

	[JsonPropertyName("wallpaperTarget")]
	public string? WallpaperTarget { get; set; }

	[JsonPropertyName("ms")]
	public double? Ms { get; set; }

	[JsonPropertyName("preview")]
	public PreviewMessage? Preview { get; set; }

	public static bool MusicIn(UiMessage state)
	{
		return state.IslandMusic ?? (state.Track != null);
	}

	public string ToLine()
	{
		return JsonSerializer.Serialize(this, UiJson.Default.UiMessage);
	}

	public static UiMessage? FromLine(string line)
	{
		try
		{
			return JsonSerializer.Deserialize(line, UiJson.Default.UiMessage);
		}
		catch (JsonException)
		{
			return null;
		}
	}
}
