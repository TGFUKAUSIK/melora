using System;
using System.Collections.Generic;

namespace Melora.Imaging;

public static class SoftImage
{
	public static Pixels Resize(Pixels src, int w, int h)
	{
		w = Math.Max(1, w);
		h = Math.Max(1, h);
		byte[] array = new byte[w * h * 4];
		double num = (double)src.Width / (double)w;
		double num2 = (double)src.Height / (double)h;
		for (int i = 0; i < h; i++)
		{
			int num3 = (int)((double)i * num2);
			int num4 = Math.Max(num3 + 1, Math.Min(src.Height, (int)Math.Ceiling((double)(i + 1) * num2)));
			for (int j = 0; j < w; j++)
			{
				int num5 = (int)((double)j * num);
				int num6 = Math.Max(num5 + 1, Math.Min(src.Width, (int)Math.Ceiling((double)(j + 1) * num)));
				int num7 = 0;
				int num8 = 0;
				int num9 = 0;
				int num10 = 0;
				int num11 = 0;
				for (int k = Math.Min(num3, src.Height - 1); k < num4; k++)
				{
					for (int l = Math.Min(num5, src.Width - 1); l < num6; l++)
					{
						int num12 = (k * src.Width + l) * 4;
						num7 += src.Bgra[num12];
						num8 += src.Bgra[num12 + 1];
						num9 += src.Bgra[num12 + 2];
						num10 += src.Bgra[num12 + 3];
						num11++;
					}
				}
				int num13 = (i * w + j) * 4;
				array[num13] = (byte)(num7 / num11);
				array[num13 + 1] = (byte)(num8 / num11);
				array[num13 + 2] = (byte)(num9 / num11);
				array[num13 + 3] = (byte)(num10 / num11);
			}
		}
		return new Pixels(w, h, array);
	}

	public static Pixels Crop(Pixels src, int x, int y, int w, int h)
	{
		w = Math.Max(1, w);
		h = Math.Max(1, h);
		byte[] array = new byte[w * h * 4];
		for (int i = 0; i < h; i++)
		{
			int num = Math.Clamp(y + i, 0, src.Height - 1);
			for (int j = 0; j < w; j++)
			{
				int num2 = Math.Clamp(x + j, 0, src.Width - 1);
				Buffer.BlockCopy(src.Bgra, (num * src.Width + num2) * 4, array, (i * w + j) * 4, 4);
			}
		}
		return new Pixels(w, h, array);
	}

	public static Pixels Blur(Pixels src, double sigma)
	{
		if (sigma < 0.5)
		{
			return src;
		}
		byte[] array = (byte[])src.Bgra.Clone();
		byte[] array2 = new byte[array.Length];
		foreach (int item in Boxes(sigma, 3))
		{
			int r = (item - 1) / 2;
			BoxPass(array, array2, src.Width, src.Height, r, horizontal: true);
			BoxPass(array2, array, src.Width, src.Height, r, horizontal: false);
		}
		return new Pixels(src.Width, src.Height, array);
	}

	private static IEnumerable<int> Boxes(double sigma, int n)
	{
		double d = Math.Sqrt(12.0 * sigma * sigma / (double)n + 1.0);
		int wl = (int)Math.Floor(d);
		if (wl % 2 == 0)
		{
			wl--;
		}
		int wu = wl + 2;
		double a = (12.0 * sigma * sigma - (double)(n * wl * wl) - (double)(4 * n * wl) - (double)(3 * n)) / (double)(-4 * wl - 4);
		int m = (int)Math.Round(a);
		for (int i = 0; i < n; i++)
		{
			yield return (i < m) ? wl : wu;
		}
	}

	private static void BoxPass(byte[] src, byte[] dst, int w, int h, int r, bool horizontal)
	{
		int num = (horizontal ? h : w);
		int length = (horizontal ? w : h);
		int step = (horizontal ? 4 : (w * 4));
		double num2 = 1.0 / (double)(2 * r + 1);
		for (int i = 0; i < num; i++)
		{
			int first = (horizontal ? (i * w * 4) : (i * 4));
			int c;
			for (c = 0; c < 4; c++)
			{
				double num3 = 0.0;
				for (int j = -r; j <= r; j++)
				{
					num3 += (double)Px(j);
				}
				for (int k = 0; k < length; k++)
				{
					dst[first + k * step + c] = (byte)Math.Round(num3 * num2);
					num3 += (double)(Px(k + r + 1) - Px(k - r));
				}
			}
			int Px(int value)
			{
				return src[first + Math.Clamp(value, 0, length - 1) * step + c];
			}
		}
	}

	public static Pixels Saturate(Pixels src, double amount)
	{
		byte[] array = (byte[])src.Bgra.Clone();
		for (int i = 0; i + 3 < array.Length; i += 4)
		{
			double num = (int)array[i];
			double num2 = (int)array[i + 1];
			double num3 = (int)array[i + 2];
			double num4 = 0.2126 * num3 + 0.7152 * num2 + 0.0722 * num;
			int num5 = array[i + 3];
			array[i] = (byte)Math.Clamp(Math.Round(num4 + (num - num4) * amount), 0.0, num5);
			array[i + 1] = (byte)Math.Clamp(Math.Round(num4 + (num2 - num4) * amount), 0.0, num5);
			array[i + 2] = (byte)Math.Clamp(Math.Round(num4 + (num3 - num4) * amount), 0.0, num5);
		}
		return new Pixels(src.Width, src.Height, array);
	}
}
