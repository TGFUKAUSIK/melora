using System;
using System.Collections.Generic;

namespace Melora.Weather;

public static class WeatherParticles
{
	private struct SplitMix
	{
		private ulong s;

		public SplitMix(ulong state)
		{
			s = state;
		}

		public double Next()
		{
			ulong num = (s += 11400714819323198485uL);
			long num2 = (long)(num ^ (num >> 30)) * -4658895280553007687L;
			long num3 = (num2 ^ (num2 >>> 27)) * -7723592293110705685L;
			return (double)((ulong)(num3 ^ (num3 >>> 31)) >> 11) * 1.1102230246251565E-16;
		}
	}

	public const double Loop = 600.0;

	public const double Fps = 30.0;

	public const double Slant = 0.2;

	public const int RainPerScreen = 190;

	public const int SnowPerScreen = 220;

	public static double RainAngle => (0.0 - Math.Atan(0.2)) * 180.0 / Math.PI;

	public static double Frame(double t)
	{
		return Math.Floor(t * 30.0) / 30.0;
	}

	public static (int Rain, int Snow) Count(Precip p, double width, double height)
	{
		if (!p.Falling || width <= 0.0 || height <= 0.0)
		{
			return (Rain: 0, Snow: 0);
		}
		double num = Math.Min(width * height / 2073600.0, 4.0);
		double num2 = Math.Clamp(p.Intensity, 0.0, 1.0);
		int num3 = (int)Math.Round(190.0 * num2 * num);
		int num4 = (int)Math.Round(220.0 * num2 * num);
		return p.Kind switch
		{
			PrecipKind.Rain => (Rain: Math.Clamp(num3, 12, 400), Snow: 0), 
			PrecipKind.Snow => (Rain: 0, Snow: Math.Clamp(num4, 12, 320)), 
			PrecipKind.Sleet => (Rain: Math.Clamp((int)Math.Round((double)num3 * 0.6), 8, 260), Snow: Math.Clamp((int)Math.Round((double)num4 * 0.45), 6, 160)), 
			_ => (Rain: 0, Snow: 0), 
		};
	}

	public static IReadOnlyList<Particle> Make(Precip p, double width, double height, int seed = 1)
	{
		(int Rain, int Snow) tuple = Count(p, width, height);
		int item = tuple.Rain;
		int item2 = tuple.Snow;
		List<Particle> list = new List<Particle>(item + item2);
		SplitMix splitMix = new SplitMix((ulong)(seed * -7046029254386353131L + 7));
		for (int i = 0; i < item; i++)
		{
			double num = splitMix.Next();
			double num2 = 14.0 + 26.0 * num;
			double num3 = (1100.0 + 900.0 * num) * (0.85 + 0.3 * p.Intensity);
			double num4 = height + num2;
			list.Add(new Particle(Flake: false, splitMix.Next() * (width + 0.2 * num4) - 0.2 * num4, splitMix.Next(), Whole(num3 / num4), num2, 1.0 + 1.2 * num, 0.2 + 0.38 * num, 0.0, 0.0, 0.0));
		}
		for (int j = 0; j < item2; j++)
		{
			double num5 = splitMix.Next();
			double num6 = 5.0 + 10.0 * num5 * Math.Sqrt(num5);
			double num7 = 34.0 + 70.0 * num5;
			list.Add(new Particle(Flake: true, splitMix.Next() * width, splitMix.Next(), Whole(num7 / (height + num6)), num6, 0.0, 0.55 + 0.4 * num5, 6.0 + 18.0 * num5, Whole(1.0 / (2.6 + 2.4 * splitMix.Next())), splitMix.Next()));
		}
		return list;
	}

	public static (double X, double Y) At(Particle q, double t, double height)
	{
		if (!q.Flake)
		{
			double num = height + q.Length;
			double num2 = Fraction(q.Phase + t * q.Rate);
			return (X: q.X0 + 0.2 * num2 * num, Y: num2 * num - q.Length);
		}
		double num3 = height + q.Length;
		double num4 = Fraction(q.Phase + t * q.Rate);
		double num5 = q.Sway * Math.Sin(Math.PI * 2.0 * (t * q.SwayRate + q.SwayPhase));
		return (X: q.X0 + num5 - q.Length / 2.0, Y: num4 * num3 - q.Length);
	}

	public static double Whole(double perSecond)
	{
		return Math.Max(1.0, Math.Round(perSecond * 600.0)) / 600.0;
	}

	private static double Fraction(double v)
	{
		return v - Math.Floor(v);
	}
}
