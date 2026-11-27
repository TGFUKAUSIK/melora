using System;

namespace Melora.Settings;

public sealed record PerformanceBudget(PerformanceStop Stop, int GlowFps, bool SkipSameFrames, int LyricsWordsFps, int LyricsBackdropFps, int LyricsStandingFps, bool StartUiAhead, TimeSpan UiPrestartExit, TimeSpan UiIdleExit, TimeSpan UiTrimAfter, bool AcrylicOnlyWhereSeen, bool MicaForGlass, int LiveFps = 60, double LiveScale = 1.0, int LiveSamples = 4)
{
	public double GlowFrameSeconds => 1.0 / (double)GlowFps;

	public int LiveFrameRate(bool onBattery)
	{
		if (!onBattery)
		{
			return LiveFps;
		}
		return Math.Min(LiveFps, 30);
	}

	public (int Width, int Height) LiveDrawSize(int width, int height, double lookScale)
	{
		(int Width, int Height) tuple = Performance.LiveCapped(width, height);
		int item = tuple.Width;
		int item2 = tuple.Height;
		double num = LiveScale * Math.Clamp(double.IsFinite(lookScale) ? lookScale : 1.0, 0.5, 1.0);
		return (Width: Math.Max(16, (int)Math.Round((double)item * num)), Height: Math.Max(16, (int)Math.Round((double)item2 * num)));
	}

	public double LyricsFrameSeconds(LyricsMotion motion)
	{
		int num = motion switch
		{
			LyricsMotion.Words => LyricsWordsFps, 
			LyricsMotion.Backdrop => LyricsBackdropFps, 
			_ => LyricsStandingFps, 
		};
		if (num > 0)
		{
			return 1.0 / (double)num;
		}
		return 0.0;
	}

	public bool Acrylic(string? miniTheme)
	{
		if (!(miniTheme == "glass"))
		{
			return !AcrylicOnlyWhereSeen;
		}
		return !MicaForGlass;
	}
}
