using System;
using System.Linq;
using Melora.Animation;

namespace Melora.Island;

public static class Island
{
	public const double Wing = 38.0;

	public const double CaptionPad = 16.0;

	public const double OpenWidth = 345.0;

	public const double PlayerHeight = 141.0;

	public const double PageScale = 1.15;

	public const double PageInset = 17.25;

	public static readonly TimeSpan TimerSeconds = TimeSpan.FromSeconds(10L);

	public const double PeekGrowth = 7.0;

	public static readonly TimeSpan DeviceSeconds = TimeSpan.FromSeconds(4L);

	public const double HudGrowth = 14.0;

	public const double HudLine = 30.0;

	public static readonly TimeSpan HudSeconds = TimeSpan.FromSeconds(1.6);

	public const double LevelHeight = 42.0;

	public const double LevelInset = 24.0;

	public const double LevelIcon = 16.0;

	public const double LevelGap = 19.0;

	public const double LevelRight = 18.0;

	public const double LevelBar = 10.0;

	public const double NoticeHeight = 107.0;

	public static readonly Spring LevelStep = new Spring(0.25, 0.9);

	public const double HeadphonesHeight = 128.0;

	public const double WeatherHeight = 136.0;

	public const double TimerHeight = 150.0;

	public const double NotesHeight = 136.0;

	public static readonly TimeSpan PeekDelay = TimeSpan.FromSeconds(0.05);

	public static readonly TimeSpan CloseDelay = TimeSpan.FromSeconds(0.2);

	public static readonly TimeSpan OpenCloseDelay = TimeSpan.FromSeconds(2.5);

	public static readonly Spring Peek = new Spring(0.3, 0.68);

	public static readonly Spring Open = new Spring(0.55, 0.84);

	public static readonly Spring Close = new Spring(0.42, 0.9);

	public static readonly Spring Ease = new Spring(0.45, 0.86);

	public static readonly TimeSpan FadeDuration = TimeSpan.FromSeconds(0.35);

	public static readonly TimeSpan UnlockSwing = TimeSpan.FromSeconds(0.24);

	public static readonly TimeSpan UnlockHold = TimeSpan.FromSeconds(1.45);

	public static readonly TimeSpan UnlockFade = TimeSpan.FromSeconds(0.5);

	public const double DeviceRow = 18.5;

	public static readonly Size NeedSize = new Size(680.0, 152.0);

	public static readonly Size LeySize = new Size(450.0, 176.0);

	public static readonly Size WindowRoom = new Size(760.0, 240.0);

	public static readonly TimeSpan ContentInDelay = TimeSpan.FromSeconds(0.14);

	public static readonly TimeSpan ContentIn = TimeSpan.FromSeconds(0.25);

	public static readonly TimeSpan ContentOut = TimeSpan.FromSeconds(0.06);

	public static double CaptionIslandWidth(double notchWidth, double row)
	{
		return Math.Max(notchWidth + 76.0, Math.Min(row + 32.0, 345.0));
	}

	public static TimeSpan CloseAfter(bool open)
	{
		if (!open)
		{
			return CloseDelay;
		}
		return OpenCloseDelay;
	}

	public static double PickerExtraHeight(int pickerRows)
	{
		return 0.0;
	}

	public static double ClampScale(double scale)
	{
		if (!double.IsFinite(scale))
		{
			return 1.0;
		}
		return Math.Clamp(scale, 0.85, 1.2);
	}

	public static Size Size(Size notch, IslandMode mode, int pickerRows = 0, BigTab bigTab = BigTab.Need, bool bare = false, double scale = 1.0, double captionRow = 0.0)
	{
		double width = notch.Width;
		double height = notch.Height;
		double num = ClampScale(scale);
		double width2 = Math.Max(width + 76.0 + 36.0, 345.0 * num);
		switch (mode)
		{
		case IslandMode.Closed:
			if (bare)
			{
				return notch;
			}
			goto case IslandMode.Lock;
		case IslandMode.Peek:
			if (bare)
			{
				return new Size(width + 26.0, height + 3.5);
			}
			goto case IslandMode.HeadphonesPeek;
		case IslandMode.Lock:
		case IslandMode.Headphones:
		case IslandMode.Weather:
			return new Size(width + 76.0, height);
		case IslandMode.HeadphonesPeek:
		case IslandMode.WeatherPeek:
			return new Size(width + 90.0, height + 3.5);
		case IslandMode.Big:
			return BigSize(notch, bigTab);
		case IslandMode.HeadphonesOpen:
			return new Size(width2, height + 128.0 * num);
		case IslandMode.WeatherOpen:
			return new Size(width2, height + 136.0 * num);
		case IslandMode.TimerOpen:
			return new Size(width2, height + 150.0 * num);
		case IslandMode.NotesOpen:
			return new Size(width2, height + 136.0 * num);
		case IslandMode.Device:
		case IslandMode.Hud:
			return new Size(width + 104.0, height);
		case IslandMode.Level:
			return new Size(width2, Math.Max(height, 42.0 * num) + 6.0 * num);
		case IslandMode.Notice:
			return new Size(width2, Math.Max(height, 107.0 * num));
		case IslandMode.Caption:
			return new Size(CaptionIslandWidth(width, captionRow), height);
		case IslandMode.Player:
			return new Size(width2, height + (141.0 + PickerExtraHeight(pickerRows)) * num);
		default:
			throw new ArgumentOutOfRangeException("mode");
		}
	}

	public static Size Largest(Size notch)
	{
		double scale = 1.2;
		Size[] source = new Size[4]
		{
			Size(notch, IslandMode.Player, 2, BigTab.Need, bare: false, scale),
			Size(notch, IslandMode.TimerOpen, 0, BigTab.Need, bare: false, scale),
			BigSize(notch, BigTab.Need),
			BigSize(notch, BigTab.Ley)
		};
		return new Size(source.Max((Size s) => s.Width), source.Max((Size s) => s.Height));
	}

	public static double OpenHeight(bool big, double scale)
	{
		if (!big)
		{
			return 141.0 * ClampScale(scale);
		}
		return NeedSize.Height;
	}

	public static Size BigSize(Size notch, BigTab tab)
	{
		Size size = ((tab == BigTab.Need) ? NeedSize : LeySize);
		return new Size(Math.Max(size.Width, notch.Width + 260.0), notch.Height + size.Height);
	}

	public static Size? TabHold(Size before, Size after)
	{
		if (!(after.Width < before.Width) && !(after.Height < before.Height))
		{
			return null;
		}
		return new Size(Math.Max(before.Width, after.Width), Math.Max(before.Height, after.Height));
	}

	public static double Corner(IslandMode mode, bool hasNotch, double height, double scale = 1.0)
	{
		if (!hasNotch)
		{
			bool flag;
			switch (mode)
			{
			case IslandMode.Closed:
			case IslandMode.Peek:
			case IslandMode.Caption:
			case IslandMode.Lock:
			case IslandMode.Device:
			case IslandMode.Headphones:
			case IslandMode.HeadphonesPeek:
			case IslandMode.Weather:
			case IslandMode.WeatherPeek:
			case IslandMode.Hud:
				flag = true;
				break;
			default:
				flag = false;
				break;
			}
			if (!flag)
			{
				return 26.0;
			}
			return height / 2.0;
		}
		switch (mode)
		{
		case IslandMode.Closed:
		case IslandMode.Caption:
		case IslandMode.Lock:
		case IslandMode.Headphones:
		case IslandMode.Weather:
			return 12.0;
		case IslandMode.Peek:
		case IslandMode.HeadphonesPeek:
		case IslandMode.WeatherPeek:
			return 13.0;
		case IslandMode.Player:
		case IslandMode.HeadphonesOpen:
		case IslandMode.WeatherOpen:
		case IslandMode.TimerOpen:
		case IslandMode.NotesOpen:
		case IslandMode.Level:
		case IslandMode.Notice:
			return Math.Min(28.0, Math.Max(20.0, 24.0 * ClampScale(scale)));
		case IslandMode.Big:
			return 26.0;
		case IslandMode.Device:
		case IslandMode.Hud:
			return 12.0;
		default:
			throw new ArgumentOutOfRangeException("mode");
		}
	}

	public static double Flare(IslandMode mode, bool hasNotch)
	{
		if (!hasNotch)
		{
			return 0.0;
		}
		int num;
		switch (mode)
		{
		case IslandMode.Big:
			num = 12;
			break;
		case IslandMode.Player:
		case IslandMode.HeadphonesOpen:
		case IslandMode.WeatherOpen:
		case IslandMode.TimerOpen:
		case IslandMode.NotesOpen:
		case IslandMode.Level:
		case IslandMode.Notice:
			num = 10;
			break;
		case IslandMode.Peek:
		case IslandMode.Device:
		case IslandMode.HeadphonesPeek:
		case IslandMode.WeatherPeek:
		case IslandMode.Hud:
			num = 9;
			break;
		case IslandMode.Lock:
			num = 0;
			break;
		default:
			num = 8;
			break;
		}
		return num;
	}
}
