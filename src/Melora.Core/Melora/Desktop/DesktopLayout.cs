using System;
using System.Numerics;
using Melora.Animation;

namespace Melora.Desktop;

public static class DesktopLayout
{
	public const double DesignWidth = 1470.0;

	public const double DesignHeight = 956.0;

	public const double DeckWidth = 600.0;

	public const double DeckHeight = 470.0;

	public static readonly Vector2 Spindle = new Vector2(240f, 235f);

	public const double PlatterRadius = 200.0;

	public const double RecordRadius = 190.0;

	public const double LabelRadius = 62.0;

	public static readonly Vector2 Pivot = new Vector2(520f, 110f);

	public const double ArmLength = 300.0;

	public const double ArmFrameWidth = 90.0;

	public const double ArmFrameHeight = 410.0;

	public static readonly Vector2 ArmPivot = new Vector2(45f, 62f);

	public static readonly double OuterAngle = ArmAngle(186.0);

	public static readonly double InnerAngle = ArmAngle(72.0);

	public const double LiftedCover = 76.0;

	public const double TurntableLandingScale = 0.19095477386934673;

	public static readonly TimeSpan FadeIn = TimeSpan.FromSeconds(0.7);

	public static readonly TimeSpan FadeOut = TimeSpan.FromSeconds(0.6);

	public static readonly TimeSpan SettleDelay = TimeSpan.FromSeconds(0.9);

	public static readonly TimeSpan SettleAfterStyle = TimeSpan.FromSeconds(0.8);

	public static readonly TimeSpan StyleFade = TimeSpan.FromSeconds(0.6);

	public static readonly TimeSpan CaptionFade = TimeSpan.FromSeconds(0.8);

	public static readonly Spring Settle = new Spring(1.1, 0.85);

	public static readonly Spring Landing = new Spring(0.8, 0.82);

	public static readonly Spring RecordSlide = new Spring(1.1, 0.86);

	public static readonly Spring LyricsToggle = new Spring(0.65, 0.86);

	public static readonly Spring Hover = new Spring(0.35, 0.7);

	public static readonly Spring CoverPause = new Spring(0.55, 0.78);

	public static readonly Spring ArmLift = new Spring(0.6, 0.9);

	public static readonly Spring LyricsGlide = new Spring(0.6, 0.88);

	public static readonly TimeSpan CoverFade = TimeSpan.FromSeconds(0.45);

	public static readonly TimeSpan SharpenFade = TimeSpan.FromSeconds(0.2);

	public const double DegreesPerSecond = 200.0;

	public const double BackdropSigma = 45.0;

	public const int BackdropShrink = 4;

	public static double Scale(double width, double height)
	{
		return Math.Min(width / 1470.0, height / 956.0);
	}

	public static double ArmAngle(double radius)
	{
		double num;
		for (num = 0.0; num < 90.0; num += 0.05)
		{
			double num2 = num * Math.PI / 180.0;
			double num3 = (double)Pivot.X - 300.0 * Math.Sin(num2);
			double num4 = (double)Pivot.Y + 300.0 * Math.Cos(num2);
			if (Math.Sqrt((num3 - (double)Spindle.X) * (num3 - (double)Spindle.X) + (num4 - (double)Spindle.Y) * (num4 - (double)Spindle.Y)) <= radius)
			{
				return num;
			}
		}
		return num;
	}

	public static double TonearmAngle(bool armDown, bool hasTrack, double progress)
	{
		if (!(armDown && hasTrack))
		{
			return 0.0;
		}
		return OuterAngle + (InnerAngle - OuterAngle) * Math.Clamp(progress, 0.0, 1.0);
	}

	public static double Progress(double position, double duration)
	{
		if (!(duration > 0.0))
		{
			return 0.0;
		}
		return Math.Min(1.0, Math.Max(0.0, position / duration));
	}

	public static Vector2 PlinthCenter(double width, double height)
	{
		double num = Scale(width, height);
		return new Vector2((float)(width / 2.0 + 174.5 * num), (float)(height / 2.0 + 10.0 * num));
	}

	public static (Vector2 Center, double Side) TurntableSleeve(double width, double height)
	{
		double num = Scale(width, height);
		Vector2 vector = PlinthCenter(width, height);
		return (Center: new Vector2(vector.X - (float)(450.0 * num), vector.Y + (float)(25.0 * num)), Side: 398.0 * num);
	}

	public static double LandingScale(double side)
	{
		return 76.0 / side;
	}

	public static (Vector2 Home, double Side, double Disc, double Span) SleeveScene(double width, double height)
	{
		double num = Scale(width, height);
		double num2 = 430.0 * num;
		double num3 = 410.0 * num;
		double num4 = num2 / 2.0 + num2 * 0.6 + num3 / 2.0;
		return (Home: new Vector2((float)(width / 2.0 - num4 / 2.0 + num2 / 2.0), (float)(height / 2.0 - 52.0 * num)), Side: num2, Disc: num3, Span: num4);
	}

	public static double RecordOut(bool settled, bool playing)
	{
		if (settled)
		{
			if (!playing)
			{
				return 0.47;
			}
			return 0.6;
		}
		return 0.0;
	}

	public static Vector2 SleeveCaptionCenter(double width, double height)
	{
		double num = Scale(width, height);
		var (vector, num2, _, num3) = SleeveScene(width, height);
		return new Vector2((float)((double)vector.X - num2 / 2.0 + num3 / 2.0), (float)((double)vector.Y + num2 / 2.0 + 44.0 * num + 60.0 * num));
	}

	public static SceneRect AuraCover(double width, double height, bool lyrics)
	{
		double num = Scale(width, height);
		double num2 = (double)(lyrics ? 300 : 360) * num;
		double num3 = (lyrics ? (width / 2.0 - 315.0 * num) : (width / 2.0));
		return new SceneRect(Y: (lyrics ? (height / 2.0 - 56.0 * num) : (height / 2.0 - 62.0 * num)) - num2 / 2.0, X: num3 - num2 / 2.0, Width: num2, Height: num2);
	}

	public static (Vector2 TopCenter, double Scale) AuraCaption(double width, double height, bool lyrics)
	{
		double num = Scale(width, height);
		SceneRect sceneRect = AuraCover(width, height, lyrics);
		double num2 = sceneRect.Width / (360.0 * num);
		double num3 = sceneRect.MidY + sceneRect.Width / 2.0 + 44.0 * num * num2 + 60.0 * num;
		return (TopCenter: new Vector2((float)sceneRect.MidX, (float)(num3 - 60.0 * num)), Scale: num2);
	}

	public static SceneRect AuraLyrics(double width, double height)
	{
		double num = Scale(width, height);
		double num2 = 560.0 * num;
		double num3 = 540.0 * num;
		double num4 = width / 2.0 + 185.0 * num;
		return new SceneRect(Y: height / 2.0 + 4.0 * num - num3 / 2.0, X: num4 - num2 / 2.0, Width: num2, Height: num3);
	}

	public static double AuraDrawScale(bool lyrics, bool resting)
	{
		if (!(lyrics && resting))
		{
			return 1.0;
		}
		return 5.0 / 6.0;
	}

	public static double AuraCoverScale(bool playing, bool landing, bool hovered)
	{
		return ((playing || landing) ? 1.0 : 0.92) * (hovered ? 1.03 : 1.0);
	}

	public static string Clock(double seconds)
	{
		int num = Math.Max(0, (int)Math.Round(seconds, MidpointRounding.AwayFromZero));
		return $"{num / 60}:{num % 60:00}";
	}

	public static (string Gone, string Left, double Fraction) CaptionTimes(double position, double? duration)
	{
		double num = Math.Max(duration.GetValueOrDefault(), 1.0);
		double num2 = Math.Min(position, num);
		return (Gone: Clock(num2), Left: "-" + Clock(num - num2), Fraction: num2 / num);
	}

	public static (int Width, int Height) BackdropPixels(double width, double height, double scale)
	{
		return (Width: Math.Max(8, (int)Math.Ceiling(width * scale / 4.0 - 1E-06)), Height: Math.Max(8, (int)Math.Ceiling(height * scale / 4.0 - 1E-06)));
	}

	public static double BackdropPixelSigma(double scale)
	{
		return 45.0 * scale / 4.0;
	}
}
