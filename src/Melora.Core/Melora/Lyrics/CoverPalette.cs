using System;
using System.Collections.Generic;
using System.Linq;

namespace Melora.Lyrics;

public readonly record struct CoverPalette(Ink Accent, Ink Deep, bool Colourful)
{
	public static readonly CoverPalette Plain = new CoverPalette(Ink.FromHsv(0.62, 0.45, 0.88), Ink.FromHsv(0.62, 0.45, 0.14), Colourful: false);

	public const int Side = 24;

	public static CoverPalette From(ReadOnlySpan<byte> px, bool bgra)
	{
		(double, double, double, double)[] array = new(double, double, double, double)[12];
		List<(double, double, double, double)> list = new List<(double, double, double, double)>(576);
		for (int i = 0; i < 576; i++)
		{
			double num = (double)(int)px[i * 4 + (bgra ? 2 : 0)] / 255.0;
			double num2 = (double)(int)px[i * 4 + 1] / 255.0;
			double num3 = (double)(int)px[i * 4 + ((!bgra) ? 2 : 0)] / 255.0;
			double num4 = Math.Max(num, Math.Max(num2, num3));
			double num5 = Math.Min(num, Math.Min(num2, num3));
			list.Add((num4, num, num2, num3));
			double num6 = ((num4 == 0.0) ? 0.0 : ((num4 - num5) / num4));
			if (num6 > 0.18 && num4 > 0.18)
			{
				double item = new Ink(num, num2, num3).Hsv.H;
				double num7 = num6 * num6 * num4;
				int num8 = Math.Min(11, (int)(item * 12.0));
				array[num8].Item1 += num7;
				array[num8].Item2 += num * num7;
				array[num8].Item3 += num2 * num7;
				array[num8].Item4 += num3 * num7;
			}
		}
		double num9 = 576.0;
		(double, double, double, double) tuple = array[0];
		(double, double, double, double)[] array2 = array;
		for (int j = 0; j < array2.Length; j++)
		{
			(double, double, double, double) tuple2 = array2[j];
			if (tuple2.Item1 > tuple.Item1)
			{
				tuple = tuple2;
			}
		}
		bool flag = tuple.Item1 > num9 * 0.012;
		(double H, double S, double V) hsv = (flag ? new Ink(tuple.Item2 / tuple.Item1, tuple.Item3 / tuple.Item1, tuple.Item4 / tuple.Item1) : new Ink(list.Sum<(double, double, double, double)>(((double v, double r, double g, double b) p) => p.r) / num9, list.Sum<(double, double, double, double)>(((double v, double r, double g, double b) p) => p.g) / num9, list.Sum<(double, double, double, double)>(((double v, double r, double g, double b) p) => p.b) / num9)).Hsv;
		double item2 = hsv.H;
		double item3 = hsv.S;
		double item4 = hsv.V;
		Ink accent = Ink.FromHsv(item2, flag ? Math.Min(0.95, Math.Max(item3, 0.5) * 1.08) : (item3 * 0.5), Math.Min(0.96, Math.Max(item4, 0.82)));
		List<(double, double, double, double)> list2 = list.OrderBy<(double, double, double, double), double>(((double v, double r, double g, double b) p) => p.v).Take(144).ToList();
		double num10 = list2.Count;
		(double H, double S, double V) hsv2 = new Ink(list2.Sum<(double, double, double, double)>(((double v, double r, double g, double b) p) => p.r) / num10, list2.Sum<(double, double, double, double)>(((double v, double r, double g, double b) p) => p.g) / num10, list2.Sum<(double, double, double, double)>(((double v, double r, double g, double b) p) => p.b) / num10).Hsv;
		double item5 = hsv2.H;
		double item6 = hsv2.S;
		double item7 = hsv2.V;
		Ink deep = ((item6 > 0.2) ? Ink.FromHsv(item5, Math.Min(0.8, item6 * 1.1), Math.Min(0.17, Math.Max(item7, 0.1))) : Ink.FromHsv(item2, flag ? 0.35 : 0.08, 0.13));
		return new CoverPalette(accent, deep, flag);
	}

	public static byte[] Shrink(ReadOnlySpan<byte> px, int width, int height)
	{
		byte[] array = new byte[2304];
		for (int i = 0; i < 24; i++)
		{
			for (int j = 0; j < 24; j++)
			{
				int num = j * width / 24;
				int val = Math.Max(num + 1, (j + 1) * width / 24);
				int num2 = i * height / 24;
				int val2 = Math.Max(num2 + 1, (i + 1) * height / 24);
				double num3 = 0.0;
				double num4 = 0.0;
				double num5 = 0.0;
				double num6 = 0.0;
				double num7 = 0.0;
				for (int k = num2; k < Math.Min(val2, height); k++)
				{
					for (int l = num; l < Math.Min(val, width); l++)
					{
						int num8 = (k * width + l) * 4;
						num3 += (double)(int)px[num8];
						num4 += (double)(int)px[num8 + 1];
						num5 += (double)(int)px[num8 + 2];
						num6 += (double)(int)px[num8 + 3];
						num7 += 1.0;
					}
				}
				int num9 = (i * 24 + j) * 4;
				if (num7 != 0.0)
				{
					array[num9] = (byte)Math.Round(num3 / num7);
					array[num9 + 1] = (byte)Math.Round(num4 / num7);
					array[num9 + 2] = (byte)Math.Round(num5 / num7);
					array[num9 + 3] = (byte)Math.Round(num6 / num7);
				}
			}
		}
		return array;
	}
}
