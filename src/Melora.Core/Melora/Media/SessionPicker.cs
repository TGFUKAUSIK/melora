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
		IEnumerable<MediaSession> source2 = source.Where((MediaSession s) => s.Kind == PlayerKind.Music);
		MediaSession mediaSession = (from s in source2
			where s.Track.Playing
			orderby s.Priority, s.LastPlayed descending
			select s).FirstOrDefault();
		if (mediaSession != null)
		{
			return mediaSession;
		}
		MediaSession mediaSession2 = (from s in source
			where s.Kind == PlayerKind.Browser
			orderby s.Track.Playing descending, s.LastPlayed descending
			select s).FirstOrDefault((MediaSession v) => v.Track.Playing || now - v.LastPlayed < PausedVideoMemory);
		if (mediaSession2 != null)
		{
			return mediaSession2;
		}
		return (from s in source2
			orderby s.LastPlayed descending, s.Priority
			select s).FirstOrDefault();
	}
}
