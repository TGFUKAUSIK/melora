using System;
using System.Globalization;
using Melora.Glow;

namespace Melora.Desktop;

public static class ClockInks
{
	public static readonly ClockInk[] All = new ClockInk[5]
	{
		ClockInk.White,
		ClockInk.Black,
		ClockInk.Cover,
		ClockInk.Custom,
		ClockInk.Wallpaper
	};

	public static readonly Rgb CustomDefault = new Rgb(1.0, 0.56, 0.69);

	public const string CustomDefaultHex = "#FF8FB0";

	public static readonly Rgb Black = new Rgb(0.04, 0.04, 0.05);

	public static string Key(ClockInk ink)
	{
		return ink switch
		{
			ClockInk.Black => "black", 
			ClockInk.Cover => "cover", 
			ClockInk.Custom => "custom", 
			ClockInk.Wallpaper => "wallpaper", 
			_ => "white", 
		};
	}

	public static ClockInk Parse(string? key)
	{
		return key switch
		{
			"black" => ClockInk.Black, 
			"cover" => ClockInk.Cover, 
			"custom" => ClockInk.Custom, 
			"wallpaper" => ClockInk.Wallpaper, 
			_ => ClockInk.White, 
		};
	}

	public static Rgb? Hex(string? s)
	{
		if (string.IsNullOrWhiteSpace(s))
		{
			return null;
		}
		s = s.Trim().TrimStart('#');
		if (s.Length != 6 || !int.TryParse(s, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var result))
		{
			return null;
		}
		return new Rgb((double)((result >> 16) & 0xFF) / 255.0, (double)((result >> 8) & 0xFF) / 255.0, (double)(result & 0xFF) / 255.0);
	}

	public static string Hex(Rgb c)
	{
		return $"#{B(c.R):X2}{B(c.G):X2}{B(c.B):X2}";
		static int B(double x)
		{
			return (int)Math.Round(Math.Clamp(x, 0.0, 1.0) * 255.0);
		}
	}

	public static Rgb Of(ClockLook look, Rgb? average, Rgb? wallpaper = null)
	{
		switch (look.Ink)
		{
		case ClockInk.Black:
			return Black;
		case ClockInk.Custom:
			return look.Custom;
		case ClockInk.Cover:
			if (average.HasValue)
			{
				Rgb valueOrDefault = average.GetValueOrDefault();
				return GlowColors.Of(valueOrDefault).Blend(Rgb.White, 0.25);
			}
			break;
		case ClockInk.Wallpaper:
			if (wallpaper.HasValue)
			{
				return wallpaper.GetValueOrDefault();
			}
			break;
		}
		return Rgb.White;
	}
}
