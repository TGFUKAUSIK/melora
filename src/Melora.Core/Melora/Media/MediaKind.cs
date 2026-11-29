using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace Melora.Media;

public static class MediaKind
{
	private static readonly string[] musicApps = new string[29]
	{
		"spotify", "applemusic", "itunes", "amazonmusic", "amazon music", "tidal", "deezer", "pandora", "soundcloud", "zunemusic",
		"foobar2000", "musicbee", "aimp", "winamp", "dopamine", "mediamonkey", "yandex.music", "yandexmusic", "vkmusic", "vk music",
		"vk.music", "youtube-music", "youtubemusic", "ytmdesktop", "ytmusic", "qobuz", "plexamp", "cider", "audirvana"
	};

	private static readonly string[] messageTitles = new string[4] { "Voice message", "Video message", "Голосовое сообщение", "Видеосообщение" };

	public static bool IsMusicApp(string aumid)
	{
		string id = aumid.ToLowerInvariant();
		return musicApps.Any((string m) => id.Contains(m, StringComparison.Ordinal));
	}

	public static string? Decide(string? before, string aumid, string title, string artist, string album, bool video, PlaybackKind type = PlaybackKind.Unknown)
	{
		bool flag = SaysNothing(title, artist);
		if (flag)
		{
			bool flag2 = (uint)(type - 2) <= 1u;
			flag = !flag2;
		}
		if (!flag)
		{
			return NotMusic(aumid, title, artist, album, video, type);
		}
		return before;
	}

	public static bool SaysNothing(string title, string artist)
	{
		if (string.IsNullOrWhiteSpace(title))
		{
			return string.IsNullOrWhiteSpace(artist);
		}
		return false;
	}

	public static bool Settled(bool browser, string title, string artist, string album)
	{
		if (!SaysNothing(title, artist))
		{
			if (browser)
			{
				return !string.IsNullOrWhiteSpace(album);
			}
			return true;
		}
		return false;
	}

	public static bool IsVideo(bool browser, string? notMusic, string title, string artist, bool before)
	{
		if (browser)
		{
			if (notMusic == null)
			{
				return SaysNothing(title, artist) && before;
			}
			return true;
		}
		return false;
	}

	public static string? NotMusic(string aumid, string title, string artist, string album, bool video, PlaybackKind type = PlaybackKind.Unknown)
	{
		bool flag = !string.IsNullOrWhiteSpace(album);
		bool flag2 = !string.IsNullOrWhiteSpace(artist);
		bool flag3 = (uint)(type - 2) <= 1u;
		if (flag3 && !flag)
		{
			return "the player says it's a video";
		}
		if (IsMusicApp(aumid))
		{
			if (!flag2 && !ArtistInTitle().IsMatch(title))
			{
				return "no artist";
			}
			return null;
		}
		if (!flag2)
		{
			return "no artist";
		}
		if (IsMessageStamp(title))
		{
			return "a voice or video message";
		}
		if (IsFileName(title))
		{
			return "a file's name, not a song's";
		}
		if (flag)
		{
			return null;
		}
		if (!video)
		{
			return null;
		}
		return "a video in a browser, no album";
	}

	public static bool IsMessageStamp(string title)
	{
		if (!Stamp().IsMatch(title.Trim()))
		{
			return ((ReadOnlySpan<string>)messageTitles).Contains(title.Trim(), (IEqualityComparer<string>?)StringComparer.OrdinalIgnoreCase);
		}
		return true;
	}

	public static bool IsFileName(string title)
	{
		return FileName().IsMatch(title.Trim());
	}

	private static readonly Regex stamp = new Regex("^[\\p{L}\\p{N} .,'’-]{0,40}\\p{L}[\\p{L}\\p{N} .,'’-]{0,40}\\s\\d{1,2}:\\d{2}(\\s?([AaPp]\\.?[Mm]\\.?))?$");

	private static readonly Regex fileName = new Regex("\\.(mp4|m4v|mov|mkv|webm|avi|wmv|flv|3gp|mpg|mpeg|ts|gif|mp3|m4a|ogg|oga|opus|wav|flac|aac|wma)$", RegexOptions.IgnoreCase);

	private static readonly Regex artistInTitle = new Regex("\\S\\s[-–—]\\s\\S");

	private static Regex Stamp()
	{
		return stamp;
	}

	private static Regex FileName()
	{
		return fileName;
	}

	private static Regex ArtistInTitle()
	{
		return artistInTitle;
	}
}
