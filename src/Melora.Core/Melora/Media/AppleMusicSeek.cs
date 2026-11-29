using System;

namespace Melora.Media;

public static class AppleMusicSeek
{
	public const string ScrubberId = "LCDScrubber";

	public const double LengthTolerance = 3.0;

	public const double ArrivedTolerance = 2.0;

	public static readonly TimeSpan ArrivalWait = TimeSpan.FromSeconds(2L);

	public static readonly TimeSpan Settle = TimeSpan.FromMilliseconds(400L);

	public const int MaxMoves = 3;

	public static readonly TimeSpan Hold = TimeSpan.FromSeconds(3L);

	public const double SameSongLength = 0.5;

	public static bool IsAppleMusic(string aumid)
	{
		if (!aumid.Contains("AppleInc.AppleMusicWin", StringComparison.OrdinalIgnoreCase) && !aumid.Equals("AppleMusic.exe", StringComparison.OrdinalIgnoreCase))
		{
			return aumid.EndsWith("\\AppleMusic.exe", StringComparison.OrdinalIgnoreCase);
		}
		return true;
	}

	public static bool ThroughScrubber(string aumid, bool positionEnabled)
	{
		if (!positionEnabled)
		{
			return IsAppleMusic(aumid);
		}
		return false;
	}

	public static double? Target(double seconds, double minimum, double maximum, bool readOnly, double length)
	{
		if (readOnly || !double.IsFinite(seconds) || !double.IsFinite(minimum) || !double.IsFinite(maximum) || maximum <= minimum)
		{
			return null;
		}
		if (!(length > 0.0) || Math.Abs(maximum - length) > 3.0)
		{
			return null;
		}
		return Math.Clamp(seconds, minimum, maximum);
	}

	public static SeekCheck Check(double target, DateTimeOffset movedAt, double position, DateTimeOffset updated, bool playing, DateTimeOffset now)
	{
		if (now - movedAt < Settle)
		{
			return SeekCheck.Wait;
		}
		bool flag = updated > movedAt;
		if (!flag && !playing && position <= target && target < position + 1.0)
		{
			return SeekCheck.Arrived;
		}
		bool flag2 = flag && Math.Abs(position - (target + (playing ? (updated - movedAt).TotalSeconds : 0.0))) <= 2.0;
		if ((flag && (!playing || updated - movedAt >= Settle)) || now - movedAt >= ArrivalWait)
		{
			if (!flag2)
			{
				return SeekCheck.Missed;
			}
			return SeekCheck.Arrived;
		}
		return SeekCheck.Wait;
	}

	public static double Again(double target, bool playing, TimeSpan since)
	{
		return target + (playing ? Math.Max(0.0, since.TotalSeconds) : 0.0);
	}

	public static bool MayResend(double target, double length, double readingLength, bool playing, TimeSpan since)
	{
		if (Math.Abs(readingLength - length) <= 0.5)
		{
			if (playing)
			{
				return Again(target, playing: true, since) < length - 2.0;
			}
			return true;
		}
		return false;
	}
}
