using System;
using System.Linq;

namespace Melora.Media;

public static class Players
{
	private static readonly (string match, string name, PlayerKind kind, int priority)[] known = new(string, string, PlayerKind, int)[22]
	{
		("spotify", "Spotify", PlayerKind.Music, 0),
		("applemusic", "Apple Music", PlayerKind.Music, 1),
		("itunes", "iTunes", PlayerKind.Music, 1),
		("amazonmusic", "Amazon Music", PlayerKind.Music, 2),
		("tidal", "TIDAL", PlayerKind.Music, 2),
		("deezer", "Deezer", PlayerKind.Music, 2),
		("pandora", "Pandora", PlayerKind.Music, 2),
		("soundcloud", "SoundCloud", PlayerKind.Music, 2),
		("zunemusic", "Media Player", PlayerKind.Music, 3),
		("foobar2000", "foobar2000", PlayerKind.Music, 3),
		("musicbee", "MusicBee", PlayerKind.Music, 3),
		("aimp", "AIMP", PlayerKind.Music, 3),
		("vlc", "VLC", PlayerKind.Music, 4),
		("msedge", "Edge", PlayerKind.Browser, 0),
		("chrome", "Chrome", PlayerKind.Browser, 0),
		("firefox", "Firefox", PlayerKind.Browser, 0),
		("brave", "Brave", PlayerKind.Browser, 0),
		("opera", "Opera", PlayerKind.Browser, 0),
		("vivaldi", "Vivaldi", PlayerKind.Browser, 0),
		("thebrowsercompany", "Arc", PlayerKind.Browser, 0),
		("arc.exe", "Arc", PlayerKind.Browser, 0),
		("yandex", "Yandex", PlayerKind.Browser, 0)
	};

	public const int UnknownPriority = 5;

	public static (string App, PlayerKind Kind, int Priority) Classify(string aumid)
	{
		string text = aumid.ToLowerInvariant();
		(string, string, PlayerKind, int)[] array = known;
		for (int i = 0; i < array.Length; i++)
		{
			var (value, item, item2, item3) = array[i];
			if (text.Contains(value, StringComparison.Ordinal))
			{
				return (App: item, Kind: item2, Priority: item3);
			}
		}
		if (aumid.Length == 16 && aumid.All(char.IsAsciiHexDigit))
		{
			return (App: "Firefox", Kind: PlayerKind.Browser, Priority: 0);
		}
		string text2 = aumid.Split('!')[0];
		if (text2.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
		{
			string text3 = text2;
			text2 = text3.Substring(0, text3.Length - 4);
		}
		int num = text2.IndexOf('_');
		if (num > 0)
		{
			text2 = text2.Substring(0, num);
		}
		return (App: text2.Split('.').Last(), Kind: PlayerKind.Music, Priority: 5);
	}
}
