using System;
using System.Collections.Generic;
using System.Linq;

namespace Melora.Media;

public sealed class SessionHold
{
	public static readonly TimeSpan For = TimeSpan.FromSeconds(5L);

	private readonly Dictionary<string, (MediaSession Last, DateTimeOffset Shown, DateTimeOffset Until)> held = new Dictionary<string, (MediaSession, DateTimeOffset, DateTimeOffset)>();

	public DateTimeOffset? Next
	{
		get
		{
			if (held.Count != 0)
			{
				return held.Values.Min<(MediaSession, DateTimeOffset, DateTimeOffset), DateTimeOffset>(((MediaSession Last, DateTimeOffset Shown, DateTimeOffset Until) h) => h.Until);
			}
			return null;
		}
	}

	public static bool Worth(MediaSession? last)
	{
		if ((object)last != null && last.Kind == PlayerKind.Browser)
		{
			Track track = last.Track;
			if ((object)track != null && !track.Video)
			{
				string title = track.Title;
				if (title != null)
				{
					return title.Length > 0;
				}
			}
		}
		return false;
	}

	public bool Gone(MediaSession? last, DateTimeOffset shown, DateTimeOffset now)
	{
		if (last == null || !Worth(last))
		{
			return false;
		}
		held[last.Aumid] = (last, shown, now + For);
		return true;
	}

	public void Back(string aumid)
	{
		held.Remove(aumid);
	}

	public bool Holds(string aumid, DateTimeOffset now)
	{
		if (held.TryGetValue(aumid, out (MediaSession, DateTimeOffset, DateTimeOffset) value))
		{
			return now < value.Item3;
		}
		return false;
	}

	public List<MediaSession> At(DateTimeOffset now)
	{
		foreach (string item in (from h in held
			where now >= h.Value.Until
			select h.Key).ToList())
		{
			held.Remove(item);
		}
		return held.Values.Select<(MediaSession, DateTimeOffset, DateTimeOffset), MediaSession>(((MediaSession Last, DateTimeOffset Shown, DateTimeOffset Until) h) => Moved(h.Last, h.Shown, now)).ToList();
	}

	private static MediaSession Moved(MediaSession s, DateTimeOffset shown, DateTimeOffset now)
	{
		if (!s.Track.Playing)
		{
			return s;
		}
		double num = s.Track.Position + Math.Max(0.0, (now - shown).TotalSeconds);
		if (s.Track.Duration > 0.0)
		{
			num = Math.Min(num, s.Track.Duration);
		}
		return s with
		{
			Track = s.Track with
			{
				Position = num
			},
			LastPlayed = now
		};
	}
}
