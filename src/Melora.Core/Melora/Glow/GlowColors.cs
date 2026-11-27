using System;
using Melora.Desktop;

namespace Melora.Glow;

public static class GlowColors
{
	public static readonly Rgb[] Inks = new Rgb[10]
	{
		new Rgb(1.0, 1.0, 1.0),
		new Rgb(0.0, 0.0, 0.0),
		new Rgb(1.0, 0.84, 0.4),
		new Rgb(1.0, 0.58, 0.2),
		new Rgb(1.0, 0.27, 0.3),
		new Rgb(1.0, 0.42, 0.68),
		new Rgb(0.68, 0.48, 1.0),
		new Rgb(0.33, 0.6, 1.0),
		new Rgb(0.3, 0.86, 0.8),
		new Rgb(0.47, 0.9, 0.42)
	};

	public static readonly Rgb Fallback = new Rgb(0.55, 0.6, 1.0);

	public static Rgb Of(Rgb? average)
	{
		if (!average.HasValue)
		{
			return Fallback;
		}
		var (h, num, val) = average.GetValueOrDefault().Hsv();
		return Rgb.FromHsv(h, Math.Min(1.0, num * 1.35 + 0.1), Math.Max(val, 0.85));
	}

	public static Rgb Neighbour(Rgb c)
	{
		var (num, s, v) = c.Hsv();
		return Rgb.FromHsv((num + 0.09) % 1.0, s, v);
	}

	public static (Rgb First, Rgb Second) Pick(bool own, int first, int second, Rgb? average)
	{
		if (own && first >= 0 && first < Inks.Length && second >= 0 && second < Inks.Length)
		{
			return (First: Inks[first], Second: Inks[second]);
		}
		Rgb rgb = Of(average);
		return (First: rgb, Second: Neighbour(rgb));
	}
}
