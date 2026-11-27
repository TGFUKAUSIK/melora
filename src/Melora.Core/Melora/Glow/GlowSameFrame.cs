using System;
using Melora.Desktop;

namespace Melora.Glow;

public static class GlowSameFrame
{
	public const double Points = 0.05;

	public const double Level = 0.001;

	public const double Along = 1E-05;

	public const double Clock = 0.0001;

	public static GlowFrameStep Next(bool skipSame, GlowFrame? onScreen, bool onScreenSettled, in GlowFrame frame, bool settled)
	{
		if (!skipSame || !onScreen.HasValue || !LooksSame(onScreen.GetValueOrDefault(), in frame))
		{
			return GlowFrameStep.Present;
		}
		if (onScreenSettled && settled)
		{
			return GlowFrameStep.Sleep;
		}
		if (!settled)
		{
			return GlowFrameStep.LeaveOut;
		}
		return GlowFrameStep.Present;
	}

	public static bool LooksSame(in GlowFrame a, in GlowFrame b)
	{
		if (a.Style == b.Style && Near(a.Wash, b.Wash, 0.001) && Near(a.Reach, b.Reach, 0.05) && Near(a.Strength, b.Strength, 0.001) && Same(a.First, b.First) && Same(a.Second, b.Second))
		{
			return Rim(a.Rim, b.Rim);
		}
		return false;
	}

	private static bool Rim(in GlowRimLook a, in GlowRimLook b)
	{
		if (Same(a.Primary, b.Primary) && Same(a.Secondary, b.Secondary) && Near(a.Stroke, b.Stroke, 0.05) && Near(a.Reach, b.Reach, 0.05) && Near(a.Power, b.Power, 0.001) && Near(a.Phase, b.Phase, 1E-05) && Near(a.Arc, b.Arc, 1E-05) && Near(a.Time, b.Time, 0.0001) && Near(a.Corner, b.Corner, 0.05) && Near(a.NotchWidth, b.NotchWidth, 0.05) && Near(a.NotchHeight, b.NotchHeight, 0.05) && Near(a.NotchRound, b.NotchRound, 0.05))
		{
			return Near(a.NotchJoin, b.NotchJoin, 0.05);
		}
		return false;
	}

	private static bool Same(Rgb a, Rgb b)
	{
		if (a.R == b.R && a.G == b.G)
		{
			return a.B == b.B;
		}
		return false;
	}

	private static bool Near(double a, double b, double within)
	{
		return Math.Abs(a - b) <= within;
	}
}
