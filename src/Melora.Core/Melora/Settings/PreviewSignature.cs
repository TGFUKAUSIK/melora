using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;

namespace Melora.Settings;

public static class PreviewSignature
{
	private static readonly Dictionary<string, string[]> Starts = new Dictionary<string, string[]>
	{
		["lock"] = new string[4] { "lock", "desktopStyle", "desktopTurntable", "liveScene" },
		["desktop"] = new string[3] { "desktopClock", "desktopPlayer", "desktopMonitor" },
		["wallpaperFx"] = new string[2] { "wallpaper", "weather" }
	};

	private static readonly HashSet<string> Ignored = new HashSet<string> { "lockSounds", "lockCoverHintSeen", "lockLyricsHintSeen", "lockScreenCover", "weatherCity" };

	public static string Of(MeloraSettings s, string kind)
	{
		if (!Starts.TryGetValue(kind, out string[] value))
		{
			return "";
		}
		JsonElement jsonElement = JsonSerializer.SerializeToElement(s, SettingsJson.Default.MeloraSettings);
		StringBuilder stringBuilder = new StringBuilder();
		foreach (JsonProperty p in jsonElement.EnumerateObject())
		{
			if (!Ignored.Contains(p.Name) && value.Any((string x) => p.Name.StartsWith(x, StringComparison.Ordinal)))
			{
				stringBuilder.Append(p.Name).Append('=').Append(p.Value.GetRawText())
					.Append(';');
			}
		}
		return stringBuilder.ToString();
	}
}
