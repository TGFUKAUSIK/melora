using System;

namespace Melora.Media;

public static class AppIconTile
{
	public const int Side = 512;

	public const double IconShare = 0.5;

	public const double MostEnlarged = 2.0;

	private static readonly (double r, double g, double b) Neutral = (r: 0.17, g: 0.17, b: 0.18);

	public static byte[] Make(int width, int height, byte[]? icon, int side = 512)
	{
		byte[] array = new byte[side * side * 4];
		double r;
		double g;
		double b;
		if (icon == null)
		{
			(r, g, b) = Neutral;
		}
		else
		{
			(r, g, b) = Background(icon);
		}
		Paint(array, side, r, g, b);
		if (icon == null || width <= 0 || height <= 0)
		{
			return array;
		}
		var (sx, sy, num, num2) = Region(width, height, icon);
		if (num <= 0 || num2 <= 0)
		{
			return array;
		}
		int num3 = Math.Max(num, num2);
		double num4 = Math.Min((double)side * 0.5 / (double)num3, 2.0);
		int num5 = Math.Max(1, (int)Math.Round((double)num * num4));
		int num6 = Math.Max(1, (int)Math.Round((double)num2 * num4));
		int ox = (side - num5) / 2;
		int oy = (side - num6) / 2;
		Draw(array, side, ox, oy, num5, num6, icon, width, sx, sy, num, num2);
		return array;
	}

	public static int DrawnSide(int width, int height, byte[] icon, int side = 512)
	{
		(int x, int y, int w, int h) tuple = Region(width, height, icon);
		int item = tuple.w;
		int item2 = tuple.h;
		int num = Math.Max(item, item2);
		if (num > 0)
		{
			return (int)Math.Round((double)num * Math.Min((double)side * 0.5 / (double)num, 2.0));
		}
		return 0;
	}

	public static (double R, double G, double B) Background(byte[] icon)
	{
		double[] array = new double[36];
		(double, double, double)[] array2 = new(double, double, double)[36];
		double num = 0.0;
		double num2 = 0.0;
		for (int i = 0; i + 3 < icon.Length; i += 4)
		{
			int num3 = icon[i + 3];
			if (num3 >= 128)
			{
				double num4 = (double)(int)icon[i] / (double)num3;
				double num5 = (double)(int)icon[i + 1] / (double)num3;
				double num6 = (double)(int)icon[i + 2] / (double)num3;
				(double h, double s, double v) tuple = Hsv(num6, num5, num4);
				double item = tuple.h;
				double item2 = tuple.s;
				double item3 = tuple.v;
				num += 1.0;
				if (!(item2 < 0.25) && !(item3 < 0.2))
				{
					double num7 = item2 * item3;
					int num8 = (int)(item * 36.0) % 36;
					array[num8] += num7;
					array2[num8] = (array2[num8].Item1 + num6 * num7, array2[num8].Item2 + num5 * num7, array2[num8].Item3 + num4 * num7);
					num2 += num7;
				}
			}
		}
		if (num == 0.0 || num2 / num < 0.08)
		{
			return Neutral;
		}
		int num9 = 0;
		double num10 = -1.0;
		for (int j = 0; j < 36; j++)
		{
			double num11 = array[(j + 36 - 1) % 36] + array[j] + array[(j + 1) % 36];
			if (num11 > num10)
			{
				num10 = num11;
				num9 = j;
			}
		}
		if (num10 < num2 * 0.4)
		{
			return Neutral;
		}
		double num12 = 0.0;
		double num13 = 0.0;
		double num14 = 0.0;
		double num15 = 0.0;
		int[] array3 = new int[3]
		{
			(num9 + 36 - 1) % 36,
			num9,
			(num9 + 1) % 36
		};
		foreach (int num16 in array3)
		{
			num12 += array[num16];
			num13 += array2[num16].Item1;
			num14 += array2[num16].Item2;
			num15 += array2[num16].Item3;
		}
		var (h, num17, _) = Hsv(num13 / num12, num14 / num12, num15 / num12);
		return Rgb(h, Math.Min(num17 * 0.8, 0.62), 0.25);
	}

	private static void Paint(byte[] px, int side, double r, double g, double b)
	{
		for (int i = 0; i < side; i++)
		{
			double num = 1.18 - 0.36 * (double)i / (double)Math.Max(1, side - 1);
			byte b2 = Byte(r * num);
			byte b3 = Byte(g * num);
			byte b4 = Byte(b * num);
			int num2 = i * side * 4;
			for (int j = 0; j < side; j++)
			{
				int num3 = num2 + j * 4;
				px[num3] = b4;
				px[num3 + 1] = b3;
				px[num3 + 2] = b2;
				px[num3 + 3] = byte.MaxValue;
			}
		}
	}

	private static (int x, int y, int w, int h) Region(int width, int height, byte[] icon)
	{
		int num = width;
		int num2 = height;
		int num3 = -1;
		int num4 = -1;
		for (int i = 0; i < height; i++)
		{
			for (int j = 0; j < width; j++)
			{
				if (icon[(i * width + j) * 4 + 3] > 8)
				{
					if (j < num)
					{
						num = j;
					}
					if (j > num3)
					{
						num3 = j;
					}
					if (i < num2)
					{
						num2 = i;
					}
					if (i > num4)
					{
						num4 = i;
					}
				}
			}
		}
		if (num3 < 0)
		{
			return (x: 0, y: 0, w: 0, h: 0);
		}
		int num5 = num3 - num + 1;
		int num6 = num4 - num2 + 1;
		if (Math.Max(num5, num6) * 10 >= Math.Max(width, height) * 6)
		{
			return (x: 0, y: 0, w: width, h: height);
		}
		return (x: num, y: num2, w: num5, h: num6);
	}

	private static void Draw(byte[] px, int side, int ox, int oy, int dw, int dh, byte[] icon, int iw, int sx, int sy, int sw, int sh)
	{
		double num = (double)sw / (double)dw;
		double num2 = (double)sh / (double)dh;
		int num3 = Math.Max(1, (int)Math.Ceiling(num));
		int num4 = Math.Max(1, (int)Math.Ceiling(num2));
		int ih = icon.Length / 4 / iw;
		for (int i = 0; i < dh; i++)
		{
			int num5 = oy + i;
			if (num5 < 0 || num5 >= side)
			{
				continue;
			}
			for (int j = 0; j < dw; j++)
			{
				int num6 = ox + j;
				if (num6 < 0 || num6 >= side)
				{
					continue;
				}
				double num7 = 0.0;
				double num8 = 0.0;
				double num9 = 0.0;
				double num10 = 0.0;
				for (int k = 0; k < num4; k++)
				{
					for (int l = 0; l < num3; l++)
					{
						double u = (double)sx + ((double)j + ((double)l + 0.5) / (double)num3) * num - 0.5;
						double v = (double)sy + ((double)i + ((double)k + 0.5) / (double)num4) * num2 - 0.5;
						(double, double, double, double) tuple = Sample(icon, iw, ih, sx, sy, sw, sh, u, v);
						num7 += tuple.Item1;
						num8 += tuple.Item2;
						num9 += tuple.Item3;
						num10 += tuple.Item4;
					}
				}
				int num11 = num3 * num4;
				num7 /= (double)num11;
				num8 /= (double)num11;
				num9 /= (double)num11;
				num10 /= (double)num11;
				int num12 = (num5 * side + num6) * 4;
				double num13 = 1.0 - num10 / 255.0;
				px[num12] = Byte((num7 + (double)(int)px[num12] * num13) / 255.0);
				px[num12 + 1] = Byte((num8 + (double)(int)px[num12 + 1] * num13) / 255.0);
				px[num12 + 2] = Byte((num9 + (double)(int)px[num12 + 2] * num13) / 255.0);
			}
		}
	}

	private static (double b, double g, double r, double a) Sample(byte[] icon, int iw, int ih, int sx, int sy, int sw, int sh, double u, double v)
	{
		u = Math.Clamp(u, sx, sx + sw - 1);
		v = Math.Clamp(v, sy, sy + sh - 1);
		int num = (int)Math.Floor(u);
		int num2 = (int)Math.Floor(v);
		int x = Math.Min(num + 1, Math.Min(sx + sw - 1, iw - 1));
		int y = Math.Min(num2 + 1, Math.Min(sy + sh - 1, ih - 1));
		double num3 = u - (double)num;
		double num4 = v - (double)num2;
		double B = 0.0;
		double G = 0.0;
		double R = 0.0;
		double A = 0.0;
		Add(num, num2, (1.0 - num3) * (1.0 - num4));
		Add(x, num2, num3 * (1.0 - num4));
		Add(num, y, (1.0 - num3) * num4);
		Add(x, y, num3 * num4);
		return (b: B, g: G, r: R, a: A);
		void Add(int num7, int num6, double w)
		{
			int num5 = (num6 * iw + num7) * 4;
			B += (double)(int)icon[num5] * w;
			G += (double)(int)icon[num5 + 1] * w;
			R += (double)(int)icon[num5 + 2] * w;
			A += (double)(int)icon[num5 + 3] * w;
		}
	}

	private static byte Byte(double v)
	{
		return (byte)Math.Clamp(Math.Round(v * 255.0), 0.0, 255.0);
	}

	private static (double h, double s, double v) Hsv(double r, double g, double b)
	{
		double num = Math.Max(r, Math.Max(g, b));
		double num2 = Math.Min(r, Math.Min(g, b));
		double num3 = num - num2;
		double item = 0.0;
		if (num3 > 1E-09)
		{
			item = ((num == r) ? (((g - b) / num3 + 6.0) % 6.0) : ((num != g) ? ((r - g) / num3 + 4.0) : ((b - r) / num3 + 2.0)));
			item /= 6.0;
		}
		return (h: item, s: (num <= 0.0) ? 0.0 : (num3 / num), v: num);
	}

	private static (double r, double g, double b) Rgb(double h, double s, double v)
	{
		double num = v * s;
		double num2 = h * 6.0;
		double num3 = num * (1.0 - Math.Abs(num2 % 2.0 - 1.0));
		double num4 = v - num;
		var (num5, num6, num7) = ((num2 < 1.0) ? (num, num3, 0.0) : ((num2 < 2.0) ? (num3, num, 0.0) : ((num2 < 3.0) ? (0.0, num, num3) : ((num2 < 4.0) ? (0.0, num3, num) : ((!(num2 < 5.0)) ? (num, 0.0, num3) : (num3, 0.0, num))))));
		return (r: num5 + num4, g: num6 + num4, b: num7 + num4);
	}
}
