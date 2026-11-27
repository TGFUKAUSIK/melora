using System;

namespace Melora.Desktop;

public readonly record struct ProgressFill(double From, double Seconds, bool Running)
{
	public static ProgressFill Plan(double position, double? duration, bool playing)
	{
		double num = Math.Max(duration.GetValueOrDefault(), 1.0);
		double num2 = Math.Clamp(position, 0.0, num);
		bool flag = playing && duration > 0.0 && num2 < num;
		return new ProgressFill(num2 / num, flag ? (num - num2) : 0.0, flag);
	}

	public double At(double elapsed)
	{
		if (!Running || !(Seconds > 0.0))
		{
			return From;
		}
		return Math.Min(1.0, From + (1.0 - From) * Math.Clamp(elapsed / Seconds, 0.0, 1.0));
	}

	public bool Continues(ProgressFill now, double elapsed, double width)
	{
		if (Running == now.Running && Math.Abs(At(elapsed) - now.From) * width < 0.25)
		{
			if (Running)
			{
				return Math.Abs(Seconds - elapsed - now.Seconds) < 0.25;
			}
			return true;
		}
		return false;
	}
}
