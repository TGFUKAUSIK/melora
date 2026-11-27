using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Melora.Media;

public static class CoverSources
{
	public const string Site = "https://needlemac.com";

	public static string UserAgent(string version)
	{
		return $"Melora/{version} ( {"https://needlemac.com"} )";
	}

	public static string Store(string? region)
	{
		string text = (region ?? "").Trim().ToLowerInvariant();
		if (text.Length != 2 || !text.All((char c) => c >= 'a' && c <= 'z'))
		{
			return "us";
		}
		return text;
	}

	public static bool Allowed(string? url)
	{
		if (Uri.TryCreate(url, UriKind.Absolute, out Uri result) && result.Scheme == Uri.UriSchemeHttps)
		{
			if (!result.Host.EndsWith(".mzstatic.com", StringComparison.OrdinalIgnoreCase) && !result.Host.EndsWith(".dzcdn.net", StringComparison.OrdinalIgnoreCase))
			{
				return result.Host.Equals("coverartarchive.org", StringComparison.OrdinalIgnoreCase);
			}
			return true;
		}
		return false;
	}

	public static string DeezerUrl(string words)
	{
		return "https://api.deezer.com/search?limit=15&q=" + Uri.EscapeDataString(words);
	}

	public static List<CoverCandidate>? ParseDeezer(string json)
	{
		try
		{
			using JsonDocument jsonDocument = JsonDocument.Parse(json);
			JsonElement rootElement = jsonDocument.RootElement;
			if (rootElement.ValueKind != JsonValueKind.Object || rootElement.TryGetProperty("error", out var _) || !rootElement.TryGetProperty("data", out var value2) || value2.ValueKind != JsonValueKind.Array)
			{
				return null;
			}
			List<CoverCandidate> list = new List<CoverCandidate>();
			HashSet<string> hashSet = new HashSet<string>();
			foreach (JsonElement item in value2.EnumerateArray())
			{
				if (item.ValueKind == JsonValueKind.Object && item.TryGetProperty("album", out var value3) && value3.ValueKind == JsonValueKind.Object)
				{
					string text = Text(value3, "cover_medium");
					string text2 = Text(value3, "cover_xl");
					string text3 = Text(value3, "cover_big");
					if (Allowed(text) && hashSet.Add(text))
					{
						string text4 = (Allowed(text2) ? text2 : (Allowed(text3) ? text3 : null));
						JsonElement value4;
						string artist = ((item.TryGetProperty("artist", out value4) && value4.ValueKind == JsonValueKind.Object) ? Text(value4, "name") : "");
						list.Add(new CoverCandidate(artist, Text(item, "title"), Text(value3, "title"), "", text)
						{
							Source = CoverSource.Deezer,
							BigUrl = text4,
							BigSide = ((text4 != null) ? ((text4 == text2) ? 1000 : 500) : 0)
						});
					}
				}
			}
			return list;
		}
		catch (JsonException)
		{
			return null;
		}
	}

	public static string AppleUrl(string words, string store, bool albums = false)
	{
		return $"https://itunes.apple.com/search?media=music&entity={(albums ? "album" : "song")}&limit=15&country={Store(store)}&term=" + Uri.EscapeDataString(words);
	}

	public static List<CoverCandidate>? ParseApple(string json)
	{
		try
		{
			using JsonDocument jsonDocument = JsonDocument.Parse(json);
			if (jsonDocument.RootElement.ValueKind != JsonValueKind.Object || !jsonDocument.RootElement.TryGetProperty("results", out var value) || value.ValueKind != JsonValueKind.Array)
			{
				return null;
			}
			List<CoverCandidate> list = new List<CoverCandidate>();
			foreach (JsonElement item in value.EnumerateArray())
			{
				if (item.ValueKind == JsonValueKind.Object)
				{
					string text = Text(item, "artworkUrl100");
					string text2 = Sized(text, 1600);
					if (text2 != null)
					{
						list.Add(new CoverCandidate(Text(item, "artistName"), Text(item, "trackName"), Text(item, "collectionName"), Text(item, "collectionArtistName"), text)
						{
							Source = CoverSource.Apple,
							BigUrl = text2,
							BigSide = 1600,
							Various = (Text(item, "collectionType") == "Compilation")
						});
					}
				}
			}
			return list;
		}
		catch (JsonException)
		{
			return null;
		}
	}

	public static string? Sized(string url, int size)
	{
		if (!Uri.TryCreate(url, UriKind.Absolute, out Uri result) || result.Scheme != Uri.UriSchemeHttps || !result.Host.EndsWith(".mzstatic.com", StringComparison.OrdinalIgnoreCase) || result.Query.Length > 0)
		{
			return null;
		}
		Match match = SizePart().Match(url);
		if (!match.Success)
		{
			return null;
		}
		return url.Substring(0, match.Index) + $"/{size}x{size}bb.jpg";
	}

	public static string MusicBrainzUrl(string artist, string title)
	{
		string text = "recording:\"" + Phrase(CoverMatch.Bare(title)) + "\"";
		string text2 = CoverMatch.MainArtist(artist);
		if (text2.Length > 0)
		{
			text = text + " AND artist:\"" + Phrase(text2) + "\"";
		}
		return "https://musicbrainz.org/ws/2/recording/?fmt=json&limit=10&query=" + Uri.EscapeDataString(text);
		static string Phrase(string s)
		{
			return s.Replace("\\", "\\\\").Replace("\"", "\\\"");
		}
	}

	public static List<CoverCandidate>? ParseMusicBrainz(string json)
	{
		try
		{
			using JsonDocument jsonDocument = JsonDocument.Parse(json);
			if (jsonDocument.RootElement.ValueKind != JsonValueKind.Object || !jsonDocument.RootElement.TryGetProperty("recordings", out var value) || value.ValueKind != JsonValueKind.Array)
			{
				return null;
			}
			List<CoverCandidate> list = new List<CoverCandidate>();
			HashSet<string> hashSet = new HashSet<string>();
			foreach (JsonElement item in value.EnumerateArray())
			{
				if (item.ValueKind != JsonValueKind.Object || !item.TryGetProperty("releases", out var value2) || value2.ValueKind != JsonValueKind.Array)
				{
					continue;
				}
				string artist = Credit(item);
				string title = Text(item, "title");
				foreach (JsonElement item2 in value2.EnumerateArray())
				{
					if (item2.ValueKind != JsonValueKind.Object || !item2.TryGetProperty("release-group", out var value3) || value3.ValueKind != JsonValueKind.Object)
					{
						continue;
					}
					string text = Text(value3, "id");
					if (Guid.TryParse(text, out var _) && hashSet.Add(text))
					{
						JsonElement value4;
						bool various = value3.TryGetProperty("secondary-types", out value4) && value4.ValueKind == JsonValueKind.Array && value4.EnumerateArray().Any((JsonElement t) => t.ValueKind == JsonValueKind.String && t.GetString() == "Compilation");
						list.Add(new CoverCandidate(artist, title, Text(item2, "title"), Credit(item2), "https://coverartarchive.org/release-group/" + text + "/front-250")
						{
							Source = CoverSource.MusicBrainz,
							BigUrl = "https://coverartarchive.org/release-group/" + text + "/front-1200",
							BigSide = 1200,
							Various = various
						});
					}
				}
			}
			return list;
		}
		catch (JsonException)
		{
			return null;
		}
		static string Credit(JsonElement e)
		{
			if (!e.TryGetProperty("artist-credit", out var value5) || value5.ValueKind != JsonValueKind.Array)
			{
				return "";
			}
			return string.Concat(from c in value5.EnumerateArray()
				where c.ValueKind == JsonValueKind.Object
				select Text(c, "name") + Text(c, "joinphrase")).Trim();
		}
	}

	private static string Text(JsonElement e, string name)
	{
		if (!e.TryGetProperty(name, out var value) || value.ValueKind != JsonValueKind.String)
		{
			return "";
		}
		return value.GetString() ?? "";
	}

 static readonly Regex __r_SizePart = new Regex("/\\d+x\\d+[a-z]*\\.(jpg|jpeg|png|webp)$", RegexOptions.IgnoreCase);
 static Regex SizePart() => __r_SizePart;
}
