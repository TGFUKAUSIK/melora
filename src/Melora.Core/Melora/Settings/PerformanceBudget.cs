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

	// The stage's own surface is scaled too. A live wallpaper is a soft, moving picture; asking
	// the desktop compositor to blend 1080p when the scene is already drawn at three quarters of
	// that only costs the cursor. The scene keeps its render resolution: LiveDrawSize no longer
	// applies LiveScale a second time.
	public (int Width, int Height) LiveStageSize(int width, int height)
	{
		(int Width, int Height) tuple = Performance.LiveCapped(width, height);
		double num = Math.Clamp(LiveScale, 0.5, 1.0);
		return (Width: Math.Max(16, (int)Math.Round((double)tuple.Width * num)), Height: Math.Max(16, (int)Math.Round((double)tuple.Height * num)));
	}

	public (int Width, int Height) LiveDrawSize(int width, int height, double lookScale)
	{
		(int Width, int Height) tuple = Performance.LiveCapped(width, height);
		double num = Math.Clamp(double.IsFinite(lookScale) ? lookScale : 1.0, 0.5, 1.0);
		return (Width: Math.Max(16, (int)Math.Round((double)tuple.Width * num)), Height: Math.Max(16, (int)Math.Round((double)tuple.Height * num)));
	}

	// A lyrics fps of 0 means "at the display's refresh rate" (the Max stop): the
	// stage then presents on every refresh instead of taking a fixed interval.
	public bool LyricsAtRefresh => LyricsWordsFps <= 0;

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
