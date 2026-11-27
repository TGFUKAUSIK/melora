using System;
using Melora.Desktop;

namespace Melora.Glow;

public sealed class GlowDynamics
{
	public const double ReachQuiet = 110.0;

	public const double ReachStrong = 230.0;

	public const double FrameSeconds = 1.0 / 60.0;

	public const double SteadyLevel = 0.7;

	public const double SettledWithin = 1E-05;

	public double Intensity { get; set; }

	public double Phase { get; set; }

	public double WaveTime { get; set; }

	public void Beat(double strength)
	{
		Intensity = Math.Max(Intensity, 0.55 + 0.45 * strength);
	}

	public bool Dark(GlowStyle style)
	{
		if (style != GlowStyle.Rim)
		{
			return Intensity == 0.0;
		}
		return false;
	}

	public bool Settled(GlowMotion motion)
	{
		if (motion == GlowMotion.Steady)
		{
			return Math.Abs(0.7 - Intensity) <= 1E-05;
		}
		return false;
	}

	public GlowFrame Tick(GlowStyle style, GlowMotion motion, double thickness, double brightness, Rgb first, Rgb second, double notchWidth = 0.0, double notchHeight = 0.0, double corner = 0.0)
	{
		bool flag = motion == GlowMotion.Steady;
		if (flag)
		{
			Intensity += (0.7 - Intensity) * 0.06;
		}
		else
		{
			Intensity = ((Intensity < 0.01) ? 0.0 : (Intensity * 0.88));
		}
		double num = 0.45 + 1.65 * thickness;
		double num2 = brightness / 0.6;
		double reach = (110.0 + 120.0 * Intensity) * num;
		double wash = Math.Min(1.0, Intensity * 1.15 * num2);
		double waveTime = WaveTime;
		if (style == GlowStyle.Rim && !flag)
		{
			WaveTime += 1.0 / 60.0;
			double num3 = 0.18 + 0.28 * Intensity + 0.1 * Math.Sin(waveTime * 2.1) + 0.07 * Math.Sin(waveTime * 5.3 + 1.0);
			Phase -= num3 / 60.0;
		}
		double num4 = 0.045 * Math.Sin(waveTime * 3.9) + 0.03 * Math.Sin(waveTime * 9.7 + 1.0);
		double num5 = 0.05 * Math.Sin(waveTime * 4.7 + 2.0) + 0.028 * Math.Sin(waveTime * 10.9);
		double num6 = (flag ? 0.85 : (0.94 + 0.06 * Intensity));
		GlowRimLook rim = new GlowRimLook(first, second, 4.0 + 16.0 * thickness, (10.0 + 30.0 * thickness) * (0.6 + 0.8 * brightness), Math.Min(1.0, (0.1 + 1.05 * brightness) * num6), flag ? 0.0 : (Phase + num4), flag ? 1.0 : (0.48 + num5 - num4), waveTime, corner, notchWidth, notchHeight);
		return new GlowFrame(style, wash, reach, Intensity, rim, first, second);
	}
}
