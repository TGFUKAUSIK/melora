using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;

namespace Melora.Desktop;

public sealed record SceneLyrics(SceneLyricsStatus Status, IReadOnlyList<SceneLyricLine> Lines)
{
	public string? MessageKey
	{
		get
		{
			switch (Status)
			{
			case SceneLyricsStatus.Instrumental:
				return "Lyrics.Instrumental";
			case SceneLyricsStatus.None:
			case SceneLyricsStatus.NotFound:
				return "Lyrics.NoLyrics";
			case SceneLyricsStatus.Unavailable:
				return "Lyrics.Unavailable";
			default:
				return null;
			}
		}
	}

	public static readonly SceneLyrics None = new SceneLyrics(SceneLyricsStatus.None, Array.Empty<SceneLyricLine>());

	public static SceneLyrics Placeholder(double now)
	{
		return new SceneLyrics(SceneLyricsStatus.Synced, (from i in Enumerable.Range(0, 16)
			select new SceneLyricLine(i, now + (double)(i - 4) * 4.0, $"Placeholder lyric line {i + 1}")).ToList());
	}

	public int Current(double position, double duration, double lead = 0.15)
	{
		if (Lines.Count == 0)
		{
			return -1;
		}
		if (Status == SceneLyricsStatus.Synced)
		{
			int result = -1;
			for (int i = 0; i < Lines.Count; i++)
			{
				if (Lines[i].Time <= position + lead)
				{
					result = i;
				}
			}
			return result;
		}
		return Math.Min(Lines.Count - 1, (int)(position / Math.Max(duration, 1.0) * (double)Lines.Count));
	}

	[CompilerGenerated]
	private SceneLyrics(SceneLyrics original)
	{
		Status = original.Status;
		Lines = original.Lines;
	}
}
