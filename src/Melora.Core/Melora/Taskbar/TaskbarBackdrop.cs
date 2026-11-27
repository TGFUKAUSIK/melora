using System;
using Melora.Desktop;
using Melora.Live;

namespace Melora.Taskbar;

public static class TaskbarBackdrop
{
	public const double SceneLuma = 0.12;

	public static double? Scene(DesktopStyle style, LiveSceneKind? live)
	{
		if (style == DesktopStyle.Live)
		{
			if (live.HasValue)
			{
				LiveSceneKind valueOrDefault = live.GetValueOrDefault();
				return LiveCatalog.BottomLuma(valueOrDefault);
			}
			return null;
		}
		return 0.12;
	}

	public static WallpaperFit Fit(string? style, string? tile)
	{
		return style?.Trim() switch
		{
			"0" => (tile?.Trim() == "1") ? WallpaperFit.Tile : WallpaperFit.Center, 
			"2" => WallpaperFit.Stretch, 
			"6" => WallpaperFit.Fit, 
			"22" => WallpaperFit.Span, 
			_ => WallpaperFit.Fill, 
		};
	}

	public static WallpaperStrip? Under(double imageW, double imageH, double screenW, double screenH, double bar, WallpaperFit fit)
	{
		if (!(imageW > 0.0) || !(imageH > 0.0) || !(screenW > 0.0) || !(screenH > 0.0) || !double.IsFinite(bar))
		{
			return null;
		}
		bar = Math.Clamp(bar, 1.0, screenH);
		double num3;
		double num4;
		double num5;
		double num6;
		switch (fit)
		{
		case WallpaperFit.Stretch:
			return new WallpaperStrip(1.0 - bar / screenH, 1.0, 0.0);
		case WallpaperFit.Tile:
		{
			double num8 = (screenH - bar) % imageH;
			double num9 = num8 + bar;
			if (!(num9 <= imageH))
			{
				return new WallpaperStrip(0.0, 1.0, 0.0);
			}
			return new WallpaperStrip(num8 / imageH, num9 / imageH, 0.0);
		}
		case WallpaperFit.Center:
			num3 = 1.0;
			goto IL_010a;
		case WallpaperFit.Fit:
			num3 = Math.Min(screenW / imageW, screenH / imageH);
			goto IL_010a;
		default:
			{
				double num = Math.Max(screenW / imageW, screenH / imageH);
				double num2 = (imageH - screenH / num) / 2.0;
				return new WallpaperStrip((num2 + (screenH - bar) / num) / imageH, (num2 + screenH / num) / imageH, 0.0);
			}
			IL_010a:
			num4 = num3;
			num5 = imageH * num4;
			num6 = (screenH - num5) / 2.0;
			if (num6 >= bar)
			{
				return new WallpaperStrip(0.0, 1.0, 1.0);
			}
			if (num6 <= 0.0)
			{
				double num7 = (0.0 - num6) / num4;
				return new WallpaperStrip((num7 + (screenH - bar) / num4) / imageH, (num7 + screenH / num4) / imageH, 0.0);
			}
			return new WallpaperStrip((num5 - (bar - num6)) / num4 / imageH, 1.0, num6 / bar);
		}
	}

	public static double Luma(byte r, byte g, byte b)
	{
		return (0.299 * (double)(int)r + 0.587 * (double)(int)g + 0.114 * (double)(int)b) / 255.0;
	}

	public static double? ColourLuma(string? rgb)
	{
		string[] array = rgb?.Split(' ', StringSplitOptions.RemoveEmptyEntries);
		if (array == null || array.Length != 3)
		{
			return null;
		}
		if (!byte.TryParse(array[0], out var result) || !byte.TryParse(array[1], out var result2) || !byte.TryParse(array[2], out var result3))
		{
			return null;
		}
		return Luma(result, result2, result3);
	}

	public static double? Mix(WallpaperStrip strip, double? picture, double? colour)
	{
		if (strip.Colour >= 1.0)
		{
			return colour;
		}
		if (strip.Colour <= 0.0)
		{
			return picture;
		}
		if (picture.HasValue)
		{
			double valueOrDefault = picture.GetValueOrDefault();
			double value;
			if (colour.HasValue)
			{
				double valueOrDefault2 = colour.GetValueOrDefault();
				value = valueOrDefault * (1.0 - strip.Colour) + valueOrDefault2 * strip.Colour;
			}
			else
			{
				value = valueOrDefault;
			}
			return value;
		}
		return colour;
	}
}
