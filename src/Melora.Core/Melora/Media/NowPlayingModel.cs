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

	private (DateTimeOffset Until, bool Sticky)? expectedSeek;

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
		(DateTimeOffset, bool)? tuple2 = expectedSeek;
		if (tuple2.HasValue)
		{
			(DateTimeOffset, bool) valueOrDefault3 = tuple2.GetValueOrDefault();
			bool flag = chosen != null && Math.Abs(chosen.Position - num) <= 2.0;
			if (chosen == null || now > valueOrDefault3.Item1 || !SameSong(chosen, track) || (flag && !valueOrDefault3.Item2))
			{
				expectedSeek = null;
			}
			else if (!flag)
			{
				chosen = chosen with
				{
					Position = num
				};
			}
		}
		(double, DateTimeOffset)? tuple3 = carried;
		if (tuple3.HasValue)
		{
			(double, DateTimeOffset) valueOrDefault4 = tuple3.GetValueOrDefault();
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
		DateTimeOffset dateTimeOffset;
		DateTimeOffset valueOrDefault5;
		if ((object)chosen != null && !chosen.Playing)
		{
			DateTimeOffset? pausedSince = PausedSince;
			valueOrDefault5 = pausedSince.GetValueOrDefault();
			if (!pausedSince.HasValue)
			{
				if ((object)track != null)
				{
					Track track2 = track;
					if (track2.Video || (track2.Playing && track2.App != chosen.App))
					{
						dateTimeOffset = DateTimeOffset.MinValue;
						goto IL_0364;
					}
				}
				dateTimeOffset = now;
				goto IL_0364;
			}
		}
		else
		{
			PausedSince = null;
		}
		return num2;
		IL_0364:
		valueOrDefault5 = dateTimeOffset;
		DateTimeOffset? pausedSince2 = valueOrDefault5;
		PausedSince = pausedSince2;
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

	public void BeginSeek(double seconds, DateTimeOffset now, TimeSpan? hold = null)
	{
		anchorPosition = Math.Max(0.0, seconds);
		anchorDate = now;
		(DateTimeOffset, bool) value;
		if (hold.HasValue)
		{
			TimeSpan valueOrDefault = hold.GetValueOrDefault();
			value = (now + valueOrDefault, true);
		}
		else
		{
			value = (now + Expectation, false);
		}
		expectedSeek = value;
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
