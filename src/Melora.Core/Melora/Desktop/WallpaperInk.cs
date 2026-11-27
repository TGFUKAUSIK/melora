using System;

namespace Melora.Desktop;

public static class WallpaperInk
{
	public readonly record struct InkPatch(double Low, double High, double Mean);

	public const double Contrast = 3.0;

	public const int SampleWidth = 160;

	public const int Hues = 36;

	public const double LeastSaturation = 0.15;

	public const double LeastValue = 0.12;

	public const double LeastColour = 0.01;

	public const double EndShare = 0.1;

	public const int Steps = 100;

	public static Rgb Pick(WallpaperSample s, double left, double top, double right, double bottom)
	{
		InkPatch inkPatch = Patch(s, left, top, right, bottom);
		Rgb? rgb = Dominant(s);
		Rgb ink;
		if (rgb.HasValue)
		{
			Rgb valueOrDefault = rgb.GetValueOrDefault();
			ink = Livelier(valueOrDefault);
		}
		else
		{
			ink = Neutral(inkPatch.Low, inkPatch.High);
		}
		return Readable(ink, inkPatch.Low, inkPatch.High);
	}

	public static Rgb? Dominant(WallpaperSample s)
	{
		if (!s.Valid)
		{
			return null;
		}
		double[] array = new double[36];
		double[] array2 = new double[36];
		double[] array3 = new double[36];
		double[] array4 = new double[36];
		double num = 0.0;
		int num2 = s.Width * s.Height;
		for (int i = 0; i < num2; i++)
		{
			Rgb rgb = Pixel(s.Bgra, i);
			var (num3, num4, num5) = rgb.Hsv();
			if (!(num4 < 0.15) && !(num5 < 0.12))
			{
				double num6 = num4 * num5;
				int num7 = Math.Min(35, (int)(num3 * 36.0));
				array[num7] += num6;
				array2[num7] += rgb.R * num6;
				array3[num7] += rgb.G * num6;
				array4[num7] += rgb.B * num6;
				num += num6;
			}
		}
		if (num < 0.01 * (double)num2)
		{
			return null;
		}
		int num8 = 0;
		double num9 = -1.0;
		for (int j = 0; j < 36; j++)
		{
			double num10 = array[j] + 0.5 * (array[(j + 36 - 1) % 36] + array[(j + 1) % 36]);
			if (num10 > num9)
			{
				num9 = num10;
				num8 = j;
			}
		}
		double num11 = 0.0;
		double num12 = 0.0;
		double num13 = 0.0;
		double num14 = 0.0;
		int[] array5 = new int[3]
		{
			(num8 + 36 - 1) % 36,
			num8,
			(num8 + 1) % 36
		};
		foreach (int num15 in array5)
		{
			num11 += array[num15];
			num12 += array2[num15];
			num13 += array3[num15];
			num14 += array4[num15];
		}
		return new Rgb(num12 / num11, num13 / num11, num14 / num11);
	}

	public static Rgb Livelier(Rgb c)
	{
		var (h, num, val) = c.Hsv();
		return Rgb.FromHsv(h, Math.Clamp(num * 1.35 + 0.1, 0.45, 1.0), Math.Max(val, 0.85));
	}

	public static Rgb Neutral(double low, double high)
	{
		if (!(Worst(1.0, low, high) >= Worst(Luminance(ClockInks.Black), low, high)))
		{
			return ClockInks.Black;
		}
		return Rgb.White;
	}

	public static Rgb Neutral(double under)
	{
		return Neutral(under, under);
	}

	public static double Worst(double luminance, double low, double high)
	{
		return Math.Min(Ratio(luminance, low), Ratio(luminance, high));
	}

	public static Rgb Readable(Rgb ink, double low, double high, double ratio = 3.0)
	{
		if (low > high)
		{
			double num = high;
			high = low;
			low = num;
		}
		double num2 = Worst(Luminance(ink), low, high);
		if (num2 >= ratio)
		{
			return ink;
		}
		bool flag = Worst(1.0, low, high) < ratio && Worst(0.0, low, high) < ratio;
		Rgb other = new Rgb(0.0, 0.0, 0.0);
		Rgb result = ink;
		for (int i = 1; i <= 100; i++)
		{
			double fraction = (double)i / 100.0;
			Rgb rgb = ink.Blend(other, fraction);
			Rgb rgb2 = ink.Blend(Rgb.White, fraction);
			double num3 = Worst(Luminance(rgb), low, high);
			double num4 = Worst(Luminance(rgb2), low, high);
			if (!flag && (num3 >= ratio || num4 >= ratio))
			{
				if (!(num3 >= num4))
				{
					return rgb2;
				}
				return rgb;
			}
			if (num3 > num2)
			{
				result = rgb;
				num2 = num3;
			}
			if (num4 > num2)
			{
				result = rgb2;
				num2 = num4;
			}
		}
		return result;
	}

	public static Rgb Readable(Rgb ink, double under)
	{
		return Readable(ink, under, under);
	}

	public static InkPatch Patch(WallpaperSample s, double left, double top, double right, double bottom)
	{
		if (!s.Valid)
		{
			return default(InkPatch);
		}
		int num = Cell(left, s.Width);
		int val = Math.Max(num + 1, (int)Math.Ceiling(Clamp01(right) * (double)s.Width));
		int num2 = Cell(top, s.Height);
		int val2 = Math.Max(num2 + 1, (int)Math.Ceiling(Clamp01(bottom) * (double)s.Height));
		val = Math.Min(val, s.Width);
		val2 = Math.Min(val2, s.Height);
		double[] array = new double[(val - num) * (val2 - num2)];
		int num3 = 0;
		double num4 = 0.0;
		for (int i = num2; i < val2; i++)
		{
			for (int j = num; j < val; j++)
			{
				double num5 = Luminance(Pixel(s.Bgra, i * s.Width + j));
				array[num3++] = num5;
				num4 += num5;
			}
		}
		if (num3 == 0)
		{
			return default(InkPatch);
		}
		Array.Sort(array, 0, num3);
		return new InkPatch(Percentile(array, num3, 0.1), Percentile(array, num3, 0.9), num4 / (double)num3);
	}

	public static double Under(WallpaperSample s, double left, double top, double right, double bottom)
	{
		return Patch(s, left, top, right, bottom).Mean;
	}

	private static double Percentile(double[] sorted, int count, double share)
	{
		double num = Math.Clamp(share, 0.0, 1.0) * (double)(count - 1);
		int num2 = (int)Math.Floor(num);
		int num3 = Math.Min(num2 + 1, count - 1);
		return sorted[num2] + (sorted[num3] - sorted[num2]) * (num - (double)num2);
	}

	public static double Luminance(Rgb c)
	{
		return 0.2126 * Linear(c.R) + 0.7152 * Linear(c.G) + 0.0722 * Linear(c.B);
	}

	public static double Ratio(double a, double b)
	{
		return (Math.Max(a, b) + 0.05) / (Math.Min(a, b) + 0.05);
	}

	private static double Linear(double v)
	{
		v = Clamp01(v);
		if (!(v <= 0.04045))
		{
			return Math.Pow((v + 0.055) / 1.055, 2.4);
		}
		return v / 12.92;
	}

	private static Rgb Pixel(byte[] bgra, int i)
	{
		return new Rgb((double)(int)bgra[4 * i + 2] / 255.0, (double)(int)bgra[4 * i + 1] / 255.0, (double)(int)bgra[4 * i] / 255.0);
	}

	private static int Cell(double share, int count)
	{
		return Math.Clamp((int)Math.Floor(Clamp01(share) * (double)count), 0, count - 1);
	}

	private static double Clamp01(double v)
	{
		if (!double.IsFinite(v))
		{
			return 0.0;
		}
		return Math.Clamp(v, 0.0, 1.0);
	}

	public static WallpaperSample? Slice(byte[] bgra, int pictureW, int pictureH, FxRect frame, FxRect monitor, int width = 160)
	{
		if (pictureW <= 0 || pictureH <= 0 || bgra.Length < pictureW * pictureH * 4 || frame.Width <= 0.0 || frame.Height <= 0.0 || monitor.Width <= 0.0 || monitor.Height <= 0.0 || width <= 0)
		{
			return null;
		}
		int num = Math.Max(1, (int)Math.Round((double)width * monitor.Height / monitor.Width));
		double num2 = Math.Max(frame.Width / (double)pictureW, frame.Height / (double)pictureH);
		double num3 = frame.X + (frame.Width - (double)pictureW * num2) / 2.0;
		double num4 = frame.Y + (frame.Height - (double)pictureH * num2) / 2.0;
		byte[] array = new byte[width * num * 4];
		for (int i = 0; i < num; i++)
		{
			int num5 = Math.Clamp((int)Math.Floor((monitor.Y + ((double)i + 0.5) * monitor.Height / (double)num - num4) / num2), 0, pictureH - 1);
			for (int j = 0; j < width; j++)
			{
				int num6 = Math.Clamp((int)Math.Floor((monitor.X + ((double)j + 0.5) * monitor.Width / (double)width - num3) / num2), 0, pictureW - 1);
				Buffer.BlockCopy(bgra, 4 * (num5 * pictureW + num6), array, 4 * (i * width + j), 4);
			}
		}
		return new WallpaperSample(array, width, num);
	}

	public static (int Width, int Height) DecodeFor(FxRect frame, FxRect monitor)
	{
		double num = 320.0 / Math.Max(1.0, monitor.Width);
		return (Width: Math.Max(1, (int)Math.Ceiling(frame.Width * num)), Height: Math.Max(1, (int)Math.Ceiling(frame.Height * num)));
	}
}
