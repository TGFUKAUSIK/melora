using System;
using System.Collections.Generic;
using System.Linq;

namespace Melora.Media;

public static class SessionPicker
{
	public static readonly TimeSpan PausedVideoMemory = TimeSpan.FromSeconds(20L);

	public static MediaSession? Pick(IEnumerable<MediaSession> sessions, DateTimeOffset now)
	{
		List<MediaSession> source = sessions.Where((MediaSession s) => s.Track.Title.Length > 0 || (s.Track.Playing && s.Priority < 5)).ToList();
		IEnumerable<MediaSession> source2 = source.Where((MediaSession s) => !IsVideo(s));
		MediaSession mediaSession = source2.Where((MediaSession s) => s.Track.Playing).OrderBy(Rank).ThenByDescending((MediaSession s) => s.LastPlayed)
			.FirstOrDefault();
		if (mediaSession != null)
		{
			return mediaSession;
		}
		MediaSession mediaSession2 = (from s in source.Where(IsVideo)
			orderby s.Track.Playing descending, s.LastPlayed descending
			select s).FirstOrDefault((MediaSession v) => v.Track.Playing || now - v.LastPlayed < PausedVideoMemory);
		if (mediaSession2 != null)
		{
			return mediaSession2;
		}
		return source2.OrderByDescending((MediaSession s) => s.LastPlayed).ThenBy(Rank).FirstOrDefault();
	}

	private static bool IsVideo(MediaSession s)
	{
		if (s.Kind == PlayerKind.Browser)
		{
			return s.Track.Video;
		}
		return false;
	}

	private static int Rank(MediaSession s)
	{
		if (s.Kind != PlayerKind.Browser)
		{
			return s.Priority;
		}
		return 5;
	}
}
