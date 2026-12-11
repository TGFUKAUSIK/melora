using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Melora.Storage;

namespace Melora.Lyrics;

public sealed class LyricsCache(string folder)
{
	internal sealed class Entry
	{
		public sealed class Line
		{
			[JsonPropertyName("t")]
			public double T { get; set; }

			[JsonPropertyName("x")]
			public string X { get; set; } = "";
		}

		[JsonPropertyName("status")]
		public string Status { get; set; } = "";

		[JsonPropertyName("lines")]
		public List<Line> Lines { get; set; } = new List<Line>();

		[JsonPropertyName("saved")]
		public double Saved { get; set; }
	}

	public const int Limit = 4000;

	public static readonly TimeSpan MissingFor = TimeSpan.FromDays(7);

	public const string KeptStep = "kept on this PC";

	private static readonly DateTimeOffset Reference = new DateTimeOffset(2001, 1, 1, 0, 0, 0, TimeSpan.Zero);

	public string Folder { get; } = folder;

	public static string DefaultFolder => MeloraData.LyricsFolder;

	public static string FileName(string title, string artist)
	{
		string s = title.ToLowerInvariant() + "|" + artist.ToLowerInvariant();
		return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(s)).AsSpan(0, 16)) + ".json";
	}

	private string File_(string title, string artist)
	{
		return Path.Combine(Folder, FileName(title, artist));
	}

	public LyricsLookup.Result? Load(string title, string artist, DateTimeOffset? at = null)
	{
		DateTimeOffset dateTimeOffset = at ?? DateTimeOffset.UtcNow;
		string path = File_(title, artist);
		Entry entry;
		try
		{
			entry = JsonSerializer.Deserialize(File.ReadAllBytes(path), CacheJson.Default.Entry);
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException || ex is JsonException) ? 1 : 0) != 0)
		{
			return null;
		}
		if (entry == null)
		{
			return null;
		}
		LyricsStatus status;
		switch (entry.Status)
		{
		case "synced":
			status = LyricsStatus.Synced;
			break;
		case "plain":
			status = LyricsStatus.Plain;
			break;
		case "instrumental":
			status = LyricsStatus.Instrumental;
			break;
		case "notFound":
			if (dateTimeOffset - Reference.AddSeconds(entry.Saved) < MissingFor)
			{
				status = LyricsStatus.NotFound;
				break;
			}
			goto default;
		default:
			return null;
		}
		try
		{
			File.SetLastWriteTimeUtc(path, dateTimeOffset.UtcDateTime);
		}
		catch (Exception ex2) when (((ex2 is IOException || ex2 is UnauthorizedAccessException) ? 1 : 0) != 0)
		{
		}
		List<LyricLine> list = new List<LyricLine>(entry.Lines.Count);
		foreach (Entry.Line line in entry.Lines)
		{
			string text = Lrc.WithoutWordTags(line.X);
			if (text.Length == 0 && line.X.Length > 0)
			{
				if (line.T < 0.0)
				{
					continue;
				}
				text = "♪";
			}
			list.Add(new LyricLine(list.Count, line.T, text));
		}
		return new LyricsLookup.Result(list, status, "kept on this PC");
	}

	public void Save(LyricsLookup.Result result, string title, string artist, DateTimeOffset? at = null)
	{
		string status;
		switch (result.Status)
		{
		default:
			return;
		case LyricsStatus.Synced:
			status = "synced";
			break;
		case LyricsStatus.Plain:
			status = "plain";
			break;
		case LyricsStatus.Instrumental:
			status = "instrumental";
			break;
		case LyricsStatus.NotFound:
			status = "notFound";
			break;
		}
		Entry value = new Entry
		{
			Status = status,
			Lines = result.Lines.Select((LyricLine l) => new Entry.Line
			{
				T = l.Time,
				X = l.Text
			}).ToList(),
			Saved = ((at ?? DateTimeOffset.UtcNow) - Reference).TotalSeconds
		};
		try
		{
			Directory.CreateDirectory(Folder);
			string text = File_(title, artist);
			string text2 = text + ".tmp";
			File.WriteAllBytes(text2, JsonSerializer.SerializeToUtf8Bytes(value, CacheJson.Default.Entry));
			File.Move(text2, text, overwrite: true);
			Trim();
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
		{
		}
	}

	public void Delete(string title, string artist)
	{
		try
		{
			File.Delete(File_(title, artist));
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
		{
		}
	}

	private void Trim()
	{
		string[] files = Directory.GetFiles(Folder, "*.json");
		if (files.Length <= 4000)
		{
			return;
		}
		foreach (string item in files.OrderBy(File.GetLastWriteTimeUtc).Take(files.Length - 4000 + 400))
		{
			try
			{
				File.Delete(item);
			}
			catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
			{
			}
		}
	}
}
