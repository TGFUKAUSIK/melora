using System;

namespace Melora.Keys;

public sealed class TypingSpeedModel
{
	private readonly SpeedCounter counter = new SpeedCounter();

	private int burstBest;

	private double shownAt = double.NegativeInfinity;

	public int Best { get; set; }

	public int? Wpm { get; private set; }

	public bool Typing { get; private set; }

	public bool OnPace { get; private set; }

	public bool NewBest { get; set; }

	public int Presses { get; private set; }

	public bool Lifted { get; set; }

	public bool Music { get; set; }

	public bool Sleepy { get; set; }

	public (double X, double Y) Look { get; set; }

	public double? CelebratedAt { get; private set; }

	public string ColorId { get; set; } = "graphite";

	public KeycapColor Color => KeycapColor.Find(ColorId);

	public BuddyMood Mood
	{
		get
		{
			if (Lifted)
			{
				return BuddyMood.Lifted;
			}
			if (NewBest)
			{
				return BuddyMood.Celebrating;
			}
			if (OnPace)
			{
				return BuddyMood.Record;
			}
			if (Typing)
			{
				int num = ((Best > 0) ? Math.Max(30, Best * 85 / 100) : 70);
				if (Wpm.GetValueOrDefault() < num)
				{
					return BuddyMood.Typing;
				}
				return BuddyMood.Fast;
			}
			if (!Sleepy)
			{
				return BuddyMood.Resting;
			}
			return BuddyMood.Sleepy;
		}
	}

	public void Pose(int? wpm, int best, bool typing = false, bool onPace = false, bool newBest = false, bool lifted = false, bool music = false, bool sleepy = false, double lookX = 0.0, double lookY = 0.0, double? celebratedAt = null, string? color = null)
	{
		bool typing2 = typing;
		bool onPace2 = onPace;
		bool newBest2 = newBest;
		bool lifted2 = lifted;
		bool music2 = music;
		bool sleepy2 = sleepy;
		(double, double) look = (lookX, lookY);
		Wpm = wpm;
		Best = best;
		Typing = typing2;
		OnPace = onPace2;
		NewBest = newBest2;
		Lifted = lifted2;
		Music = music2;
		Sleepy = sleepy2;
		Look = look;
		CelebratedAt = celebratedAt;
		if (color != null)
		{
			ColorId = color;
		}
	}

	public void Stroke(StrokeKind kind, double time)
	{
		counter.Add(kind, time);
		Presses++;
		Typing = true;
		Sleepy = false;
		int? num;
		if (time - shownAt >= 0.4)
		{
			num = counter.Current();
			if (num.HasValue)
			{
				int valueOrDefault = num.GetValueOrDefault();
				Wpm = valueOrDefault;
				shownAt = time;
			}
		}
		num = counter.Sustained();
		if (!num.HasValue)
		{
			return;
		}
		int valueOrDefault2 = num.GetValueOrDefault();
		if (valueOrDefault2 > burstBest)
		{
			burstBest = valueOrDefault2;
			if (Best > 0 && valueOrDefault2 > Best)
			{
				OnPace = true;
			}
		}
	}

	public bool BurstEnded(double time)
	{
		Typing = false;
		int? num = counter.Current();
		if (num.HasValue)
		{
			int valueOrDefault = num.GetValueOrDefault();
			Wpm = valueOrDefault;
		}
		bool result = false;
		if (burstBest > Best)
		{
			bool num2 = Best == 0;
			Best = burstBest;
			if (!num2)
			{
				result = true;
				NewBest = true;
				CelebratedAt = time;
			}
		}
		OnPace = false;
		burstBest = 0;
		counter.Reset();
		return result;
	}

	public void Stop()
	{
		counter.Reset();
		Typing = false;
		OnPace = false;
		burstBest = 0;
	}

	public static (double X, double Y)? LookTowards(double dx, double dy)
	{
		double num = Math.Sqrt(dx * dx + dy * dy);
		if (num <= 1.0)
		{
			return null;
		}
		double num2 = Math.Min(1.0, num / 240.0) * 1.5;
		return (Step(dx / num * num2), Step(dy / num * num2));
		static double Step(double v)
		{
			return Math.Round(v * 4.0, MidpointRounding.AwayFromZero) / 4.0;
		}
	}
}
