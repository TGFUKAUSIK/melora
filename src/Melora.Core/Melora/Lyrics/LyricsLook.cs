using System;
using System.Linq;

namespace Melora.Lyrics;

public static class LyricsLook
{
	public static readonly LyricsStyle[] Styles = Enum.GetValues<LyricsStyle>();

	public static readonly LyricsBackdrop[] Backdrops = Enum.GetValues<LyricsBackdrop>();

	public static readonly Ink[] Inks = new Ink[10]
	{
		new Ink(1.0, 1.0, 1.0),
		new Ink(0.0, 0.0, 0.0),
		new Ink(1.0, 0.84, 0.4),
		new Ink(1.0, 0.58, 0.2),
		new Ink(1.0, 0.27, 0.3),
		new Ink(1.0, 0.42, 0.68),
		new Ink(0.68, 0.48, 1.0),
		new Ink(0.33, 0.6, 1.0),
		new Ink(0.3, 0.86, 0.8),
		new Ink(0.47, 0.9, 0.42)
	};

	public const double RecommendedScatter = 0.35;

	public const double RecommendedTilt = 0.15;

	public const double RecommendedBulge = 0.55;

	public const double Lead = 0.15;

	public static string Key(this LyricsStyle s)
	{
		return s switch
		{
			LyricsStyle.Lines => "lines", 
			LyricsStyle.BigWords => "bigWords", 
			LyricsStyle.Lens => "lens", 
			LyricsStyle.Stars => "stars", 
			_ => "terminal", 
		};
	}

	public static string Key(this LyricsBackdrop b)
	{
		return b switch
		{
			LyricsBackdrop.White => "white", 
			LyricsBackdrop.Cover => "cover", 
			LyricsBackdrop.Aura => "aura", 
			_ => "black", 
		};
	}

	public static LyricsStyle Style(string? key)
	{
		return Styles.FirstOrDefault((LyricsStyle s) => s.Key() == key, LyricsStyle.BigWords);
	}

	public static LyricsBackdrop Backdrop(string? key)
	{
		return Backdrops.FirstOrDefault((LyricsBackdrop b) => b.Key() == key, LyricsBackdrop.Black);
	}

	public static bool UsesEngine(this LyricsStyle s)
	{
		if ((uint)(s - 1) <= 2u)
		{
			return true;
		}
		return false;
	}

	public static string Symbol(this LyricsStyle s)
	{
		return s switch
		{
			LyricsStyle.Lines => "text.alignleft", 
			LyricsStyle.BigWords => "textformat.size", 
			LyricsStyle.Lens => "camera.aperture", 
			LyricsStyle.Stars => "sparkles", 
			_ => "terminal.fill", 
		};
	}

	public static LyricsBackdrop Effective(LyricsStyle style, LyricsBackdrop backdrop)
	{
		if (style != LyricsStyle.Terminal || backdrop == LyricsBackdrop.White)
		{
			return backdrop;
		}
		return LyricsBackdrop.Black;
	}

	public static bool MovementIsRecommended(double scatter, double tilt, double bulge)
	{
		if (Math.Abs(scatter - 0.35) < 0.005 && Math.Abs(tilt - 0.15) < 0.005)
		{
			return Math.Abs(bulge - 0.55) < 0.005;
		}
		return false;
	}
}
