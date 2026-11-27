using System;

namespace Melora.Lock;

public static class LockLayout
{
	public const double ScreenWidth = 1180.0;

	public const double ScreenHeight = 738.0;

	public static readonly LockSize Window = new LockSize(1000.0, 424.0);

	public const double Cx = 500.0;

	public const double ClockGap = 30.0;

	public const double SignInTop = 164.7;

	public const double MaxScale = 1.46;

	public static readonly LockSize Reference = new LockSize(1920.0, 1080.0);

	public const double VinylSize = 120.0;

	public static readonly LockPoint VinylCenter = new LockPoint(500.0, 202.0);

	public const double CardZoom = 1.1;

	public static readonly LockSize CardBase = new LockSize(204.0, 87.0);

	public const double CardCorner = 19.0;

	public static readonly LockInsets CardPadding = new LockInsets(8.0, 10.0, 7.0, 10.0);

	public static readonly LockSize BareCardBase = new LockSize(204.0, 103.0);

	public const double BareCardScale = 1.13;

	public const double BareCardTop = 273.0;

	public const double BareCardCorner = 15.0;

	public const double BareCoverBase = 36.0;

	public static readonly LockInsets BarePadding = new LockInsets(12.0, 10.0, 15.0, 10.0);

	public const double CoverBase = 34.0;

	public const double CardTop = 286.0;

	public const double BigCover = 220.0;

	public static readonly LockPoint BigCoverCenter = new LockPoint(500.0, 172.0);

	public const double CardScale = 0.96;

	public const double CardDrop = 22.0;

	public const double LyricsColumnX = 223.0;

	public const double LyricsCover = 305.0;

	public static readonly LockPoint LyricsCoverCenter = new LockPoint(223.0, 171.5);

	public const double LyricsCardScale = 0.84;

	public const double StageCover = 40.0;

	public static readonly (double X1, double Y1, double X2, double Y2) Ease = (X1: 0.32, Y1: 0.72, X2: 0.0, Y2: 1.0);

	public const double EaseSeconds = 0.65;

	public static LockSize BareCardSize => new LockSize(BareCardBase.Width * 1.1 * 1.13, BareCardBase.Height * 1.1 * 1.13);

	public static double BareCover => 44.748;

	public static LockPoint BareCoverCenter
	{
		get
		{
			double num = 1.2429999999999999;
			return new LockPoint(500.0 - BareCardSize.Width / 2.0 + (BarePadding.Leading + 18.0) * num, 273.0 + (BarePadding.Top + 18.0) * num);
		}
	}

	public static LockSize CardSize => new LockSize(CardBase.Width * 1.1, CardBase.Height * 1.1);

	public static double CoverSize => 37.400000000000006;

	public static LockPoint CoverCenter => new LockPoint(500.0 - CardSize.Width / 2.0 + 11.0 + CoverSize / 2.0, 294.8 + CoverSize / 2.0);

	public static LockPoint SlotWhenEnlarged => new LockPoint(500.0 + (CoverCenter.X - 500.0) * 0.96, 308.0 + (CoverCenter.Y - 286.0) * 0.96);

	public static double LyricsCardTop => LyricsCoverCenter.Y + 152.5 + 19.0;

	public static LockPoint SlotWhenLyrics => new LockPoint(223.0 + (CoverCenter.X - 500.0) * 0.84, LyricsCardTop + (CoverCenter.Y - 286.0) * 0.84);

	public static double LyricsTop => LyricsCoverCenter.Y - 152.5;

	public static double LyricsBottom => LyricsCardTop + CardSize.Height * 0.84;

	public static LockSize LyricsSize => new LockSize(320.0, LyricsBottom - LyricsTop);

	public static LockPoint LyricsCenter => new LockPoint(516.0 + LyricsSize.Width / 2.0, (LyricsTop + LyricsBottom) / 2.0);

	public static LockPoint StageCoverCenter => new LockPoint(Window.Width - 44.0, Window.Height - 30.0);

	public static (double U, double Top) Fit(double screenWidth, double screenHeight, double clockSize = 1.0)
	{
		double num = LockFace.At(clockSize).TimeBaseline + 30.0;
		double num2 = screenHeight - 164.7 - num;
		return (U: Math.Max(0.1, Math.Min(Math.Min(screenWidth / 1180.0, num2 / Window.Height), 1.46)), Top: num);
	}

	public static double Zoom(double screenWidth, double screenHeight)
	{
		return Math.Max(1.0, Math.Min(screenWidth / Reference.Width, screenHeight / Reference.Height));
	}

	public static LockPlacement Place(LockMode mode, bool record, bool stage, bool showDevices)
	{
		bool flag = mode != LockMode.Normal;
		bool flag2 = mode == LockMode.Lyrics;
		bool flag3 = !record && mode == LockMode.Normal;
		double num = (flag2 ? 0.84 : (flag ? 0.96 : 1.0));
		double cardTop = (flag2 ? LyricsCardTop : (flag ? 308.0 : (flag3 ? 273.0 : 286.0)));
		double cardGrowth = (flag3 ? 1.13 : 1.0);
		double cardHeight = (flag3 ? BareCardSize.Height : CardSize.Height);
		double cardWidth = (flag3 ? BareCardSize.Width : CardSize.Width);
		double cardCenterX = (flag2 ? 223.0 : 500.0);
		double vinylSize = (flag ? (CoverSize * num) : 120.0);
		LockPoint vinylCenter = (flag2 ? SlotWhenLyrics : (flag ? SlotWhenEnlarged : VinylCenter));
		double coverSize = mode switch
		{
			LockMode.Normal => flag3 ? BareCover : CoverSize, 
			LockMode.Enlarged => 220.0, 
			_ => stage ? 40.0 : 305.0, 
		};
		LockPoint coverCenter = mode switch
		{
			LockMode.Normal => flag3 ? BareCoverCenter : CoverCenter, 
			LockMode.Enlarged => BigCoverCenter, 
			_ => stage ? StageCoverCenter : LyricsCoverCenter, 
		};
		double coverRadius = (stage ? 9 : (flag ? 20 : 6));
		return new LockPlacement(flag3, cardCenterX, cardTop, cardWidth, cardHeight, num, cardGrowth, (!stage) ? 1 : 0, vinylCenter, vinylSize, (!((flag && showDevices) || flag3 || stage)) ? 1 : 0, coverCenter, coverSize, coverRadius, !flag, (!(!flag && showDevices)) ? 1 : 0, (flag2 && !stage) ? 1 : 0);
	}

	public static double HintY(LockMode mode, LockPlacement p)
	{
		if (mode != LockMode.Normal)
		{
			return 308.0 + CardSize.Height * 0.96 + 14.0;
		}
		return p.CardTop + p.CardHeight + 18.0;
	}
}
