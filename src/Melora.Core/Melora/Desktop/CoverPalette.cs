using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;

namespace Melora.Desktop;

public sealed record CoverPalette(Rgb Accent, Rgb Deep, bool Colourful)
{
	public Rgb Vinyl
	{
		get
		{
			if (!Colourful)
			{
				return Rgb.Gray(0.04);
			}
			var (h, num, _) = Accent.Hsv();
			return Rgb.FromHsv(h, Math.Min(1.0, num * 1.05), 0.36);
		}
	}

	public const int Side = 24;

	public static readonly CoverPalette Plain = new CoverPalette(Rgb.FromHsv(0.62, 0.45, 0.88), Rgb.FromHsv(0.62, 0.45, 0.14), Colourful: false);

	public static CoverPalette Of(byte[]? bgra, int width, int height)
	{
		if (bgra == null || width <= 0 || height <= 0)
		{
			return Plain;
		}
		return From(Shrink(bgra, width, height));
	}

	public static Rgb[] Shrink(byte[] bgra, int width, int height)
	{
		Rgb[] array = new Rgb[576];
		for (int i = 0; i < 24; i++)
		{
			for (int j = 0; j < 24; j++)
			{
				int num = j * width / 24;
				int num2 = Math.Max(num + 1, (j + 1) * width / 24);
				int num3 = i * height / 24;
				int num4 = Math.Max(num3 + 1, (i + 1) * height / 24);
				double num5 = 0.0;
				double num6 = 0.0;
				double num7 = 0.0;
				int num8 = 0;
				for (int k = num3; k < num4; k++)
				{
					for (int l = num; l < num2; l++)
					{
						int num9 = (k * width + l) * 4;
						num7 += (double)(int)bgra[num9];
						num6 += (double)(int)bgra[num9 + 1];
						num5 += (double)(int)bgra[num9 + 2];
						num8++;
					}
				}
				array[i * 24 + j] = new Rgb(num5 / (double)num8 / 255.0, num6 / (double)num8 / 255.0, num7 / (double)num8 / 255.0);
			}
		}
		return array;
	}

	public static CoverPalette From(Rgb[] pixels)
	{
		double[] array = new double[12];
		double[] array2 = new double[12];
		double[] array3 = new double[12];
		double[] array4 = new double[12];
		for (int i = 0; i < pixels.Length; i++)
		{
			Rgb rgb = pixels[i];
			double num = Math.Max(rgb.R, Math.Max(rgb.G, rgb.B));
			double num2 = Math.Min(rgb.R, Math.Min(rgb.G, rgb.B));
			double num3 = ((num == 0.0) ? 0.0 : ((num - num2) / num));
			if (!(num3 <= 0.18) && !(num <= 0.18))
			{
				double num4 = num3 * num3 * num;
				int num5 = Math.Min(11, (int)(rgb.Hsv().H * 12.0));
				array[num5] += num4;
				array2[num5] += rgb.R * num4;
				array3[num5] += rgb.G * num4;
				array4[num5] += rgb.B * num4;
			}
		}
		double num6 = pixels.Length;
		int num7 = 0;
		for (int j = 1; j < 12; j++)
		{
			if (array[j] > array[num7])
			{
				num7 = j;
			}
		}
		bool flag = array[num7] > num6 * 0.012;
		(double H, double S, double V) tuple = (flag ? new Rgb(array2[num7] / array[num7], array3[num7] / array[num7], array4[num7] / array[num7]) : new Rgb(pixels.Average((Rgb p) => p.R), pixels.Average((Rgb p) => p.G), pixels.Average((Rgb p) => p.B))).Hsv();
		double item = tuple.H;
		double item2 = tuple.S;
		double item3 = tuple.V;
		Rgb accent = Rgb.FromHsv(item, flag ? Math.Min(0.95, Math.Max(item2, 0.5) * 1.08) : (item2 * 0.5), Math.Min(0.96, Math.Max(item3, 0.82)));
		List<Rgb> source = pixels.OrderBy((Rgb p) => Math.Max(p.R, Math.Max(p.G, p.B))).Take(pixels.Length / 4).ToList();
		Rgb rgb2 = new Rgb(source.Average((Rgb p) => p.R), source.Average((Rgb p) => p.G), source.Average((Rgb p) => p.B));
		(double H, double S, double V) tuple2 = rgb2.Hsv();
		double item4 = tuple2.H;
		double item5 = tuple2.S;
		double item6 = tuple2.V;
		Rgb deep = ((item5 > 0.2) ? Rgb.FromHsv(item4, Math.Min(0.8, item5 * 1.1), Math.Min(0.17, Math.Max(item6, 0.1))) : Rgb.FromHsv(item, flag ? 0.35 : 0.08, 0.13));
		return new CoverPalette(accent, deep, flag);
	}

	[CompilerGenerated]
	private CoverPalette(CoverPalette original)
	{
		Accent = original.Accent;
		Deep = original.Deep;
		Colourful = original.Colourful;
	}
}
