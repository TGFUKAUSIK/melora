using System;

namespace Melora.Animation;

public sealed class SpringValue
{
	private double y0;

	private double v0;

	private double start;

	private Spring spring = new Spring(0.3, 1.0);

	public double Target { get; private set; }

	public SpringValue(double value)
	{
		Target = value;
	}

	public double Value(double now)
	{
		return Target + spring.At(Math.Max(0.0, now - start), y0, v0).Offset;
	}

	public double Velocity(double now)
	{
		return spring.At(Math.Max(0.0, now - start), y0, v0).Velocity;
	}

	public void Retarget(double to, Spring with, double now)
	{
		double num = Value(now);
		double num2 = Velocity(now);
		Target = to;
		y0 = num - to;
		v0 = num2;
		start = now;
		spring = with;
	}

	public void Set(double to)
	{
		Target = to;
		y0 = 0.0;
		v0 = 0.0;
	}

	public double Remaining(double now)
	{
		if (y0 == 0.0 && v0 == 0.0)
		{
			return 0.0;
		}
		return Math.Max(0.0, spring.SettleTime(y0, v0) - Math.Max(0.0, now - start));
	}

	public SpringValue Copy()
	{
		return (SpringValue)MemberwiseClone();
	}
}
