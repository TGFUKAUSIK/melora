using System;
using Melora.Desktop;
using Melora.Live;
using Melora.Settings;

namespace Melora.Lock;

public static class LockBackdrops
{
	public const double Radius = 70.0;

	public const int MostPixels = 4096;

	public const int SoftSide = 2048;

	public static double BlurRadius(double blur)
	{
		return 70.0 * Math.Clamp(double.IsFinite(blur) ? blur : 1.0, 0.0, 1.0);
	}

	public static double Darken(bool quiet)
	{
		if (!quiet)
		{
			return 0.2;
		}
		return 0.12;
	}

	public static double Saturation(LockBackdropKind kind, bool quiet)
	{
		if (kind != LockBackdropKind.Cover || quiet)
		{
			return 1.0;
		}
		return 1.25;
	}

	public static int Divisor(double sigmaPixels)
	{
		if (!(sigmaPixels >= 8.0))
		{
			if (!(sigmaPixels >= 4.0))
			{
				return 1;
			}
			return 2;
		}
		return 4;
	}

	public static int PictureSide(int divisor, int longSide)
	{
		return Math.Clamp((int)Math.Ceiling((double)Math.Max(1, longSide) / (double)Math.Max(1, divisor)), 2048, 4096);
	}

	public static LiveSceneKind? DesktopLive(MeloraSettings s, bool music, bool allowed, string? licence)
	{
		if (!(s.DesktopTurntable && music && allowed) || DesktopStyles.Parse(s.DesktopStyle) != DesktopStyle.Live)
		{
			return null;
		}
		return LiveCatalog.Drawn(LiveCatalog.Parse(s.LiveScene), licence);
	}

	public static LiveSceneKind LockScene(MeloraSettings s, string? licence)
	{
		return LiveCatalog.Drawn(LiveCatalog.Parse(s.LockLiveScene), licence);
	}

	public static LockBackdrop For(LockBackgroundKind source, bool music, string? wallpaper, string? lockPicture, bool lockPictureOk, LiveSceneKind? desktopLive, LiveSceneKind lockScene, bool liveCan)
	{
		switch (source)
		{
		case LockBackgroundKind.Desktop:
			if (liveCan && desktopLive.HasValue)
			{
				LiveSceneKind valueOrDefault = desktopLive.GetValueOrDefault();
				return LockBackdrop.Moving(valueOrDefault, wallpaper);
			}
			return LockBackdrop.Still(wallpaper);
		case LockBackgroundKind.Picture:
			return LockBackdrop.Still(PictureOrWallpaper(lockPicture, lockPictureOk, wallpaper));
		case LockBackgroundKind.Live:
			if (liveCan)
			{
				return LockBackdrop.Moving(lockScene, wallpaper);
			}
			return LockBackdrop.Still(wallpaper);
		default:
			return music ? LockBackdrop.Cover : LockBackdrop.Still(wallpaper);
		}
	}

	public static bool Covered(bool wordStage, DesktopStyle? view, bool quiet)
	{
		if (!wordStage)
		{
			if (view.HasValue)
			{
				return !quiet;
			}
			return false;
		}
		return true;
	}

	public static string? PictureOrWallpaper(string? lockPicture, bool lockPictureOk, string? wallpaper)
	{
		if (!(!string.IsNullOrWhiteSpace(lockPicture) && lockPictureOk))
		{
			return wallpaper;
		}
		return lockPicture;
	}

	public static LockBackdrop? WindowsPicture(LockBackgroundKind source, bool coverWanted, string? wallpaper, string? lockPicture, bool lockPictureOk, LiveSceneKind lockScene)
	{
		LockBackdrop? result = source switch
		{
			LockBackgroundKind.Cover => coverWanted ? new LockBackdrop?(LockBackdrop.Cover) : ((LockBackdrop?)null), 
			LockBackgroundKind.Live => LockBackdrop.Moving(lockScene, wallpaper), 
			LockBackgroundKind.Picture => LockBackdrop.Still(PictureOrWallpaper(lockPicture, lockPictureOk, wallpaper)), 
			_ => LockBackdrop.Still(wallpaper), 
		};
		if (result.HasValue)
		{
			LockBackdrop valueOrDefault = result.GetValueOrDefault();
			if (valueOrDefault.Kind == LockBackdropKind.Picture && valueOrDefault.Picture == null)
			{
				return null;
			}
		}
		return result;
	}

	public static string Key(LockBackdrop picture, string? coverKey, double blur, int width, int height, long stamp = 0L)
	{
		return picture.Kind switch
		{
			LockBackdropKind.Cover => coverKey ?? "", 
			LockBackdropKind.Live => $"live:{LiveCatalog.Raw(picture.Scene)}|{Math.Round(blur, 2)}|{width}x{height}", 
			_ => $"picture:{picture.Picture}|{stamp}|{Math.Round(blur, 2)}|{width}x{height}", 
		};
	}
}
