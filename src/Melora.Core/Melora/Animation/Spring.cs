using System;

namespace Melora.Animation;

public readonly record struct Spring(double Response, double DampingFraction)
{
	public double Omega => Math.PI * 2.0 / Response;

	public (double Offset, double Velocity) At(double t, double y0, double v0)
	{
		double omega = Omega;
		double dampingFraction = DampingFraction;
		if (dampingFraction < 1.0)
		{
			double num = omega * Math.Sqrt(1.0 - dampingFraction * dampingFraction);
			double num2 = (v0 + dampingFraction * omega * y0) / num;
			double num3 = Math.Exp((0.0 - dampingFraction) * omega * t);
			double num4 = Math.Cos(num * t);
			double num5 = Math.Sin(num * t);
			return (Offset: num3 * (y0 * num4 + num2 * num5), Velocity: num3 * ((0.0 - dampingFraction) * omega * (y0 * num4 + num2 * num5) + num * (num2 * num4 - y0 * num5)));
		}
		if (dampingFraction == 1.0)
		{
			double num6 = v0 + omega * y0;
			double num7 = Math.Exp((0.0 - omega) * t);
			return (Offset: (y0 + num6 * t) * num7, Velocity: (num6 - omega * (y0 + num6 * t)) * num7);
		}
		double num8 = Math.Sqrt(dampingFraction * dampingFraction - 1.0);
		double num9 = (0.0 - omega) * (dampingFraction - num8);
		double num10 = (0.0 - omega) * (dampingFraction + num8);
		double num11 = (v0 - num9 * y0) / (num10 - num9);
		double num12 = y0 - num11;
		double num13 = Math.Exp(num9 * t);
		double num14 = Math.Exp(num10 * t);
		return (Offset: num12 * num13 + num11 * num14, Velocity: num12 * num9 * num13 + num11 * num10 * num14);
	}

	public double SettleTime(double y0, double v0)
	{
		double num = Math.Max(Math.Abs(y0), 1.0) * 0.0005;
		double num2 = 0.0;
		for (double num3 = 0.0; num3 < 10.0; num3 += 1.0 / 240.0)
		{
			var (value, value2) = At(num3, y0, v0);
			if (Math.Abs(value) > num || Math.Abs(value2) > num * 10.0)
			{
				num2 = num3;
			}
		}
		return num2 + 1.0 / 240.0;
	}
}
