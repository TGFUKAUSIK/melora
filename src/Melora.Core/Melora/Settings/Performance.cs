using System;
using System.Threading;

namespace Melora.Settings;

public static class Performance
{
	public static readonly PerformanceStop[] Stops = new PerformanceStop[3]
	{
		PerformanceStop.Best,
		PerformanceStop.Balanced,
		PerformanceStop.Light
	};

	public static readonly PerformanceBudget Best = new PerformanceBudget(PerformanceStop.Best, 60, SkipSameFrames: false, 30, 60, 30, StartUiAhead: true, TimeSpan.FromSeconds(30L), TimeSpan.FromMinutes(2L), TimeSpan.FromSeconds(5L), AcrylicOnlyWhereSeen: false, MicaForGlass: false, 30, 0.75, 4);

	public static readonly PerformanceBudget Balanced = new PerformanceBudget(PerformanceStop.Balanced, 60, SkipSameFrames: true, 60, 30, 30, StartUiAhead: true, TimeSpan.FromSeconds(10L), TimeSpan.FromMinutes(1L), TimeSpan.FromSeconds(2L), AcrylicOnlyWhereSeen: true, MicaForGlass: false, 30, 0.6, 2);

	public static readonly PerformanceBudget Light = new PerformanceBudget(PerformanceStop.Light, 30, SkipSameFrames: true, 30, 20, 20, StartUiAhead: false, TimeSpan.FromSeconds(10L), TimeSpan.FromSeconds(30L), TimeSpan.FromSeconds(1L), AcrylicOnlyWhereSeen: true, MicaForGlass: true, 24, 0.5, 1);

	public static readonly PerformanceBudget LiveSoftware = Light with
	{
		LiveFps = 15,
		LiveScale = 0.5,
		LiveSamples = 1
	};

	public const int LiveMaxPixels = 3686400;

	private static PerformanceBudget current = Best;

	public static PerformanceBudget Current => Volatile.Read(in current);

	public static (int Width, int Height) LiveCapped(int width, int height)
	{
		width = Math.Max(1, width);
		height = Math.Max(1, height);
		double num = (double)width * (double)height;
		if (num <= 3686400.0)
		{
			return (Width: width, Height: height);
		}
		double num2 = Math.Sqrt(3686400.0 / num);
		return (Width: Math.Max(1, (int)Math.Floor((double)width * num2)), Height: Math.Max(1, (int)Math.Floor((double)height * num2)));
	}

	public static PerformanceStop Parse(string? raw)
	{
		if (!(raw == "balanced"))
		{
			if (raw == "light")
			{
				return PerformanceStop.Light;
			}
			return PerformanceStop.Best;
		}
		return PerformanceStop.Balanced;
	}

	public static string Raw(PerformanceStop stop)
	{
		return stop switch
		{
			PerformanceStop.Balanced => "balanced", 
			PerformanceStop.Light => "light", 
			_ => "best", 
		};
	}

	public static PerformanceBudget For(PerformanceStop stop)
	{
		return stop switch
		{
			PerformanceStop.Balanced => Balanced, 
			PerformanceStop.Light => Light, 
			_ => Best, 
		};
	}

	public static PerformanceBudget For(MeloraSettings? s)
	{
		return For(Parse(s?.Performance));
	}

	public static double Position(PerformanceStop stop)
	{
		return (double)stop / 2.0;
	}

	public static PerformanceStop Nearest(double position)
	{
		return (PerformanceStop)Math.Clamp((int)Math.Round(Math.Clamp(position, 0.0, 1.0) * 2.0), 0, 2);
	}

	public static void Use(MeloraSettings? s)
	{
		Volatile.Write(ref current, For(s));
	}
}
