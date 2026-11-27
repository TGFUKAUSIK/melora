using System;
using System.Text;

namespace Melora.Diary;

public static class CoverColors
{
	public static Rgb Average(ReadOnlySpan<byte> bgra)
	{
		double num = 0.0;
		double num2 = 0.0;
		double num3 = 0.0;
		double num4 = 0.0;
		for (int i = 0; i + 3 < bgra.Length; i += 4)
		{
			num3 += (double)(int)bgra[i];
			num2 += (double)(int)bgra[i + 1];
			num += (double)(int)bgra[i + 2];
			num4 += (double)(int)bgra[i + 3];
		}
		if (num4 == 0.0)
		{
			return new Rgb(1.0, 1.0, 1.0);
		}
		var (h, num5, val) = Hsv(num / num4, num2 / num4, num3 / num4);
		return FromHsv(h, Math.Min(1.0, num5 * 1.35), Math.Max(0.22, val));
	}

	public static Rgb Fallback(string key)
	{
		int num = 0;
		foreach (Rune item in key.EnumerateRunes())
		{
			num = (num + item.Value) % 360;
		}
		return FromHsv(num, 0.45, 0.55);
	}

	public static (double h, double s, double v) Hsv(double r, double g, double b)
	{
		double num = Math.Max(r, Math.Max(g, b));
		double num2 = Math.Min(r, Math.Min(g, b));
		double num3 = num - num2;
		return (h: (((num3 == 0.0) ? 0.0 : ((num == r) ? ((g - b) / num3 % 6.0) : ((num == g) ? ((b - r) / num3 + 2.0) : ((r - g) / num3 + 4.0)))) * 60.0 + 360.0) % 360.0, s: (num == 0.0) ? 0.0 : (num3 / num), v: num);
	}

	public static Rgb FromHsv(double h, double s, double v)
	{
		h = (h % 360.0 + 360.0) % 360.0;
		double num = v * s;
		double num2 = num * (1.0 - Math.Abs(h / 60.0 % 2.0 - 1.0));
		double num3 = v - num;
		var (num4, num5, num6) = ((h < 60.0) ? (num, num2, 0.0) : ((h < 120.0) ? (num2, num, 0.0) : ((h < 180.0) ? (0.0, num, num2) : ((h < 240.0) ? (0.0, num2, num) : ((!(h < 300.0)) ? (num, 0.0, num2) : (num2, 0.0, num))))));
		return new Rgb(num4 + num3, num5 + num3, num6 + num3);
	}
}
