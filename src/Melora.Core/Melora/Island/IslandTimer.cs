using System;

namespace Melora.Island;

public sealed class IslandTimer(Func<DateTimeOffset> now)
{
	public double Duration { get; private set; } = 300.0;

	public DateTimeOffset? EndsAt { get; private set; }

	public double? PausedWith { get; private set; }

	public bool Finished { get; private set; }

	public bool Running => EndsAt.HasValue;

	public bool Started
	{
		get
		{
			if (!EndsAt.HasValue)
			{
				return PausedWith.HasValue;
			}
			return true;
		}
	}

	public event Action? Changed;

	public double Remaining(DateTimeOffset at)
	{
		DateTimeOffset? endsAt = EndsAt;
		if (endsAt.HasValue)
		{
			DateTimeOffset valueOrDefault = endsAt.GetValueOrDefault();
			return Math.Max(0.0, (valueOrDefault - at).TotalSeconds);
		}
		return PausedWith ?? Duration;
	}

	public void Restore(double seconds)
	{
		if (seconds > 0.0)
		{
			Duration = Math.Min(seconds, 86399.0);
		}
	}

	public void Set(double seconds)
	{
		Reset(notify: false);
		Duration = Math.Clamp(seconds, 0.0, 86399.0);
		this.Changed?.Invoke();
	}

	public void Start()
	{
		if (!((PausedWith ?? Duration) < 1.0))
		{
			Finished = false;
			EndsAt = now().AddSeconds(PausedWith ?? Duration);
			PausedWith = null;
			this.Changed?.Invoke();
		}
	}

	public void Pause()
	{
		PausedWith = Remaining(now());
		EndsAt = null;
		this.Changed?.Invoke();
	}

	public void Reset(bool notify = true)
	{
		EndsAt = null;
		PausedWith = null;
		Finished = false;
		if (notify)
		{
			this.Changed?.Invoke();
		}
	}

	public bool CheckFinished()
	{
		DateTimeOffset? endsAt = EndsAt;
		if (endsAt.HasValue)
		{
			DateTimeOffset valueOrDefault = endsAt.GetValueOrDefault();
			if (!(valueOrDefault > now()))
			{
				EndsAt = null;
				PausedWith = null;
				Finished = true;
				this.Changed?.Invoke();
				return true;
			}
		}
		return false;
	}

	public void Turn(int unitSeconds, int range, int steps)
	{
		if (!Running && steps != 0)
		{
			int num = (int)Math.Ceiling(Remaining(now()));
			int num2 = num / unitSeconds % range;
			int num3 = ((num2 + steps) % range + range) % range;
			Set(num + (num3 - num2) * unitSeconds);
		}
	}
}
