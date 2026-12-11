using System;

namespace Melora.Jam;

/// <summary>
/// Wire shapes and the pure sync decision for Jam-lite rooms. The transport
/// (Melora.App's JamService) owns sockets; everything here is deterministic
/// logic that can be unit-checked without a network.
/// </summary>
public sealed class JamTrack
{
	public string Title { get; set; } = "";
	public string Artist { get; set; } = "";
	public string Album { get; set; } = "";
	public double Duration { get; set; }
}

/// <summary>One shared-YouTube queue entry. Audio comes from YouTube itself on
/// every client; only this metadata travels.</summary>
public sealed class JamYtItem
{
	public string VideoId { get; set; } = "";
	public string Title { get; set; } = "";
	public double Duration { get; set; }
	public string AddedBy { get; set; } = "";
}

public sealed class JamMessage
{
	/// <summary>hello | state | queue | welcome | error | leave | yt</summary>
	public string T { get; set; } = "";

	/// <summary>For T="yt": sync | play | pause | seek | add | remove | next | prev | jump | ended | meta | report | hello</summary>
	public string? Action { get; set; }

	public string? VideoId { get; set; }

	public JamYtItem[]? YtItems { get; set; }

	public int YtVersion { get; set; }

	public double Dur { get; set; }

	public string? Title { get; set; }

	public string? Code { get; set; }

	public string? Name { get; set; }

	public JamTrack? Track { get; set; }

	public double Position { get; set; }

	public bool Playing { get; set; }

	public long SentAt { get; set; }

	public int Seq { get; set; }

	public string? Message { get; set; }

	public JamTrack[]? Items { get; set; }

	public int Index { get; set; }
}

public enum JamActionKind
{
	None,
	Play,
	Pause,
	Seek,
	Mismatch
}

public readonly record struct JamAction(JamActionKind Kind, double Seconds);

public static class JamSync
{
	public static string KeyOf(string? title, string? artist)
	{
		if (string.IsNullOrWhiteSpace(title))
		{
			return "";
		}
		return (title.Trim() + "|" + (artist ?? "").Trim()).ToLowerInvariant();
	}

	/// <summary>
	/// What a follower should do to agree with the leader's state. Position is
	/// extrapolated by how long ago the leader sent it (LAN clocks are close
	/// enough for the 2-second seek threshold; a skew larger than that just
	/// seeks once and re-measures). Play/pause mirroring only toggles when the
	/// local state actually disagrees, so a toggle command is always correct.
	/// </summary>
	public static JamAction Decide(string? localKey, double localPosition, bool localPlaying, JamMessage remote, long nowMs, bool mirrorPlayPause)
	{
		if (remote.Track == null)
		{
			return new JamAction(JamActionKind.None, 0.0);
		}
		string remoteKey = KeyOf(remote.Track.Title, remote.Track.Artist);
		if (remoteKey.Length == 0 || localKey != remoteKey)
		{
			return new JamAction(JamActionKind.Mismatch, 0.0);
		}
		if (mirrorPlayPause && remote.Playing != localPlaying)
		{
			return new JamAction(remote.Playing ? JamActionKind.Play : JamActionKind.Pause, 0.0);
		}
		double remotePosition = remote.Position;
		if (remote.Playing)
		{
			remotePosition += Math.Max(0.0, (nowMs - remote.SentAt) / 1000.0);
		}
		double drift = remotePosition - localPosition;
		if (Math.Abs(drift) > 2.0)
		{
			return new JamAction(JamActionKind.Seek, Math.Max(0.0, remotePosition));
		}
		return new JamAction(JamActionKind.None, 0.0);
	}
}
