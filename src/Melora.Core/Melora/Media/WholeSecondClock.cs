using System;
using System.Collections.Generic;

namespace Melora.Media;

public sealed class WholeSecondClock
{
	public readonly record struct Profile(bool LowerEdge, double Behind);

	public static readonly Profile Plain = new Profile(LowerEdge: false, 0.0);

	public static readonly Profile AppleMusic = new Profile(LowerEdge: true, 0.95);

	private readonly Profile profile;

	public const int Learn = 3;

	public static readonly TimeSpan LearnSpan = TimeSpan.FromSeconds(1.5);

	public const double Slack = 0.001;

	public const int Kept = 64;

	public static readonly TimeSpan Stale = TimeSpan.FromSeconds(10L);

	public const double LearnWidth = 0.35;

	private readonly List<(DateTimeOffset At, double Seconds)> run = new List<(DateTimeOffset, double)>();

	private (string Track, double Position, DateTimeOffset Updated, bool Playing, double Rate)? last;

	private string runTrack = "";

	private double runRate = 1.0;

	private bool learned;

	// The sub-second part of an app's clock when it reports a whole second.
	// Learned once per media session and carried across track changes, so a
	// new song starts on the phase we already know instead of the 0.5 guess.
	// Curated by kausik.
	private double phase = 0.5;

	private bool phaseKnown;

	private (string Track, double Position)? paused;

	private (DateTimeOffset At, double Paused)? resumed;

	public bool Learned => learned;

	public WholeSecondClock(Profile? profile = null)
	{
		this.profile = profile ?? Plain;
	}

	public static WholeSecondClock For(string aumid)
	{
		return new WholeSecondClock(AppleMusicSeek.IsAppleMusic(aumid) ? AppleMusic : Plain);
	}

	public double Position(string track, double position, DateTimeOffset updated, bool playing, double rate, DateTimeOffset now)
	{
		bool flag = updated.Year > 2000;
		(string, double, DateTimeOffset, bool, double) tuple = (track, position, updated, playing, rate);
		(string, double, DateTimeOffset, bool, double)? tuple2 = last;
		(string, double, DateTimeOffset, bool, double) tuple3 = tuple;
		bool hasValue = tuple2.HasValue;
		if (!hasValue)
		{
			goto IL_00aa;
		}
		if (hasValue)
		{
			(string, double, DateTimeOffset, bool, double) valueOrDefault = tuple2.GetValueOrDefault();
			if (valueOrDefault.Item1 != tuple3.Item1 || valueOrDefault.Item2 != tuple3.Item2 || valueOrDefault.Item3 != tuple3.Item3 || valueOrDefault.Item4 != tuple3.Item4 || valueOrDefault.Item5 != tuple3.Item5)
			{
				goto IL_00aa;
			}
		}
		goto IL_00c4;
		IL_00aa:
		last = tuple;
		Take(track, position, updated, playing, rate, flag);
		goto IL_00c4;
		IL_00c4:
		double num = ((playing && flag) ? (Math.Max(0.0, (now - updated).TotalSeconds) * rate) : 0.0);
		if (!playing || !flag || !learned)
		{
			return position + num;
		}
		(DateTimeOffset, double)? tuple4 = resumed;
		if (tuple4.HasValue)
		{
			(DateTimeOffset, double) valueOrDefault2 = tuple4.GetValueOrDefault();
			if (valueOrDefault2.Item1 == updated)
			{
				return valueOrDefault2.Item2 + Fraction() + profile.Behind + num;
			}
		}
		if (run.Count != 0)
		{
			List<(DateTimeOffset At, double Seconds)> list = run;
			(DateTimeOffset, double) tuple5 = list[list.Count - 1];
			DateTimeOffset dateTimeOffset = updated;
			if (!(tuple5.Item1 != dateTimeOffset) && tuple5.Item2 == position)
			{
				var (num2, num3) = Window();
				double num4 = profile.LowerEdge ? num2 : ((num2 + num3) / 2.0);
				// Prefer the phase from earlier songs while it still agrees
				// with this song's window; the window wins if the app moved.
				if (phaseKnown && !profile.LowerEdge)
				{
					double num5 = position + phase;
					if (num5 >= num2 - Slack && num5 <= num3 + Slack)
					{
						num4 = num5;
					}
				}
				num4 = Math.Clamp(num4, position, position + 1.0);
				if (!profile.LowerEdge && num3 - num2 <= LearnWidth)
				{
					phase = Math.Clamp(num4 - position, 0.0, 1.0);
					phaseKnown = true;
				}
				return num4 + profile.Behind + num;
			}
		}
		return position + profile.Behind + num;
	}

	private void Take(string track, double position, DateTimeOffset updated, bool playing, double rate, bool valid)
	{
		resumed = null;
		if (!playing || !valid || rate <= 0.0)
		{
			run.Clear();
			paused = ((!playing && valid && IsWhole(position)) ? new(string, double)?((track, position)) : (((string, double)?)null));
			return;
		}
		(string, double)? tuple = paused;
		paused = null;
		if (!IsWhole(position))
		{
			learned = false;
			run.Clear();
			return;
		}
		if (learned && tuple.HasValue)
		{
			(string, double) valueOrDefault = tuple.GetValueOrDefault();
			if (valueOrDefault.Item1 == track && Math.Abs(position - (valueOrDefault.Item2 + 1.0)) < 1E-06)
			{
				run.Clear();
				resumed = (updated, valueOrDefault.Item2);
				return;
			}
		}
		if (!(track != runTrack) && rate == runRate)
		{
			if (run.Count <= 0)
			{
				goto IL_0171;
			}
			List<(DateTimeOffset At, double Seconds)> list = run;
			if (!(updated <= list[list.Count - 1].At))
			{
				List<(DateTimeOffset At, double Seconds)> list2 = run;
				if (!(updated - list2[list2.Count - 1].At > Stale))
				{
					goto IL_0171;
				}
			}
		}
		run.Clear();
		goto IL_0171;
		IL_0171:
		runTrack = track;
		runRate = rate;
		run.Add((updated, position));
		if (run.Count > 64)
		{
			run.RemoveAt(0);
		}
		while (run.Count > 1 && !Steady())
		{
			run.RemoveAt(0);
		}
		if (run.Count >= 3)
		{
			List<(DateTimeOffset At, double Seconds)> list3 = run;
			if (list3[list3.Count - 1].At - run[0].At >= LearnSpan)
			{
				learned = true;
			}
		}
	}

	private double Fraction()
	{
		if (phaseKnown && !profile.LowerEdge)
		{
			return phase;
		}
		return profile.LowerEdge ? 0.0 : 0.5;
	}

	private (double lo, double hi) Window()
	{
		List<(DateTimeOffset At, double Seconds)> list = run;
		DateTimeOffset item = list[list.Count - 1].At;
		double num = double.MinValue;
		double num2 = double.MaxValue;
		foreach (var item4 in run)
		{
			DateTimeOffset item2 = item4.At;
			double item3 = item4.Seconds;
			double num3 = (item - item2).TotalSeconds * runRate;
			num = Math.Max(num, item3 + num3);
			num2 = Math.Min(num2, item3 + 1.0 + num3);
		}
		return (lo: num, hi: num2);
	}

	private bool Steady()
	{
		var (num, num2) = Window();
		return num < num2 + 0.001;
	}

	public static bool IsWhole(double seconds)
	{
		return Math.Abs(seconds - Math.Round(seconds)) < 1E-06;
	}
}
