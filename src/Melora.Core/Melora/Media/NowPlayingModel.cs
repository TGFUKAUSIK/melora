using System;

namespace Melora.Media;

public sealed class NowPlayingModel
{
	public static readonly TimeSpan LongPause = TimeSpan.FromMinutes(10L);

	public static readonly TimeSpan Expectation = TimeSpan.FromSeconds(1.5);

	public const double SeekAgreement = 2.0;

	public const double CarriedTolerance = 1.5;

	private double anchorPosition;

	private DateTimeOffset anchorDate;

	private (bool value, DateTimeOffset until)? expectedPlaying;

	private (bool value, DateTimeOffset until)? expectedShuffle;

	private DateTimeOffset? expectedSeek;

	private (double duration, DateTimeOffset until)? carried;

	public Track? Track { get; private set; }

	public Track? Latest { get; private set; }

	public DateTimeOffset? PausedSince { get; private set; }

	public bool LengthKnown => !carried.HasValue;

	public bool Apply(Track? chosen, DateTimeOffset now)
	{
		(bool, DateTimeOffset)? tuple = expectedPlaying;
		if (tuple.HasValue)
		{
			(bool, DateTimeOffset) valueOrDefault = tuple.GetValueOrDefault();
			if (now > valueOrDefault.Item2 || chosen?.Playing == valueOrDefault.Item1)
			{
				expectedPlaying = null;
			}
			else if (chosen != null)
			{
				chosen = chosen with
				{
					Playing = valueOrDefault.Item1,
					Position = PositionAt(now)
				};
			}
		}
		tuple = expectedShuffle;
		if (tuple.HasValue)
		{
			(bool, DateTimeOffset) valueOrDefault2 = tuple.GetValueOrDefault();
			if (now > valueOrDefault2.Item2 || chosen?.Shuffle == valueOrDefault2.Item1)
			{
				expectedShuffle = null;
			}
			else if ((object)chosen != null && chosen.Shuffle.HasValue)
			{
				chosen = chosen with
				{
					Shuffle = valueOrDefault2.Item1
				};
			}
		}
		Track track = Track;
		double num = PositionAt(now);
		DateTimeOffset? dateTimeOffset = expectedSeek;
		if (dateTimeOffset.HasValue)
		{
			DateTimeOffset valueOrDefault3 = dateTimeOffset.GetValueOrDefault();
			if (chosen == null || now > valueOrDefault3 || !SameSong(chosen, track) || Math.Abs(chosen.Position - num) <= 2.0)
			{
				expectedSeek = null;
			}
			else
			{
				chosen = chosen with
				{
					Position = num
				};
			}
		}
		(double, DateTimeOffset)? tuple2 = carried;
		if (tuple2.HasValue)
		{
			(double, DateTimeOffset) valueOrDefault4 = tuple2.GetValueOrDefault();
			if (chosen == null || now > valueOrDefault4.Item2 || !SameSong(chosen, track) || chosen.Duration != valueOrDefault4.Item1)
			{
				carried = null;
			}
			else
			{
				chosen = chosen with
				{
					Position = num
				};
			}
		}
		else if (chosen != null && track != null && !SameSong(chosen, track) && chosen.Duration > 0.0 && chosen.Duration == track.Duration && Math.Abs(chosen.Position - num) < 1.5)
		{
			carried = (chosen.Duration, now + Expectation);
			chosen = chosen with
			{
				Position = 0.0
			};
		}
		Latest = chosen;
		bool num2 = !Same(chosen, track);
		if (num2)
		{
			Track = chosen;
		}
		if (chosen != null)
		{
			anchorPosition = chosen.Position;
			anchorDate = now;
		}
		if ((object)chosen != null && !chosen.Playing)
		{
			dateTimeOffset = PausedSince;
			DateTimeOffset valueOrDefault5 = dateTimeOffset.GetValueOrDefault();
			if (!dateTimeOffset.HasValue)
			{
				valueOrDefault5 = (((object)track != null && track.Video && !chosen.Video) ? DateTimeOffset.MinValue : now);
				DateTimeOffset? pausedSince = valueOrDefault5;
				PausedSince = pausedSince;
				return num2;
			}
		}
		else
		{
			PausedSince = null;
		}
		return num2;
	}

	private static bool Same(Track? a, Track? b)
	{
		if (!(a == null) && !(b == null))
		{
			return a with
			{
				Position = 0.0
			} == b with
			{
				Position = 0.0
			};
		}
		return a == b;
	}

	private static bool SameSong(Track a, Track? b)
	{
		if (b != null && a.Title == b.Title && a.Artist == b.Artist && a.App == b.App)
		{
			return a.Video == b.Video;
		}
		return false;
	}

	public double PositionAt(DateTimeOffset now)
	{
		Track track = Track;
		if ((object)track == null)
		{
			return 0.0;
		}
		if (!track.Playing)
		{
			return anchorPosition;
		}
		return Math.Min((track.Duration > 0.0) ? track.Duration : double.MaxValue, anchorPosition + (now - anchorDate).TotalSeconds);
	}

	public bool HasMusic(DateTimeOffset now)
	{
		Track track = Track;
		if ((object)track == null)
		{
			return false;
		}
		if (track.Playing)
		{
			return true;
		}
		if (track.Video)
		{
			return false;
		}
		return now - (PausedSince ?? now) < LongPause;
	}

	public TimeSpan? LongPauseIn(DateTimeOffset now)
	{
		Track track = Track;
		if ((object)track != null && !track.Playing)
		{
			DateTimeOffset? pausedSince = PausedSince;
			if (pausedSince.HasValue)
			{
				DateTimeOffset valueOrDefault = pausedSince.GetValueOrDefault();
				if (!(valueOrDefault == DateTimeOffset.MinValue))
				{
					TimeSpan timeSpan = valueOrDefault + LongPause - now;
					if (!(timeSpan > TimeSpan.Zero))
					{
						return null;
					}
					return timeSpan + TimeSpan.FromSeconds(1L);
				}
			}
		}
		return null;
	}

	public void BeginPlayPause(DateTimeOffset now)
	{
		Track track = Track;
		if ((object)track != null)
		{
			anchorPosition = PositionAt(now);
			anchorDate = now;
			bool flag = !track.Playing;
			Track = track with
			{
				Playing = flag,
				Position = anchorPosition
			};
			PausedSince = (flag ? ((DateTimeOffset?)null) : new DateTimeOffset?(now));
			expectedPlaying = (flag, now + Expectation);
		}
	}

	public void BeginShuffle(DateTimeOffset now)
	{
		Track track = Track;
		if ((object)track == null)
		{
			return;
		}
		bool? shuffle = track.Shuffle;
		if (shuffle.HasValue)
		{
			bool valueOrDefault = shuffle == true;
			if (!track.Video)
			{
				Track = track with
				{
					Shuffle = !valueOrDefault
				};
				expectedShuffle = (!valueOrDefault, now + Expectation);
			}
		}
	}

	public void BeginSeek(double seconds, DateTimeOffset now)
	{
		anchorPosition = Math.Max(0.0, seconds);
		anchorDate = now;
		expectedSeek = now + Expectation;
	}

	public double VideoJump(bool forward, DateTimeOffset now)
	{
		double num = PositionAt(now);
		double num2 = (forward ? 15 : (-15));
		Track track = Track;
		double num3 = Math.Max(0.0, ((object)track != null && track.Duration > 0.0) ? Math.Min(track.Duration, num + num2) : (num + num2));
		BeginSeek(num3, now);
		return num3;
	}
}
