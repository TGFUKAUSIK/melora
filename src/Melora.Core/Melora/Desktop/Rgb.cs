using System;

namespace Melora.Desktop;

public readonly record struct Rgb(double R, double G, double B)
{
	public static Rgb White => new Rgb(1.0, 1.0, 1.0);

	public (double H, double S, double V) Hsv()
	{
		double num = Math.Max(R, Math.Max(G, B));
		double num2 = Math.Min(R, Math.Min(G, B));
		double num3 = num - num2;
		double num4 = 0.0;
		if (num3 > 0.0)
		{
			num4 = ((num == R) ? ((G - B) / num3 % 6.0) : ((num == G) ? ((B - R) / num3 + 2.0) : ((R - G) / num3 + 4.0)));
			num4 /= 6.0;
			if (num4 < 0.0)
			{
				num4 += 1.0;
			}
		}
		return (H: num4, S: (num == 0.0) ? 0.0 : (num3 / num), V: num);
	}

	public static Rgb FromHsv(double h, double s, double v)
	{
		h = (h % 1.0 + 1.0) % 1.0 * 6.0;
		double num = v * s;
		double num2 = num * (1.0 - Math.Abs(h % 2.0 - 1.0));
		double num3 = v - num;
		var (num4, num5, num6) = ((h < 1.0) ? (num, num2, 0.0) : ((h < 2.0) ? (num2, num, 0.0) : ((h < 3.0) ? (0.0, num, num2) : ((h < 4.0) ? (0.0, num2, num) : ((!(h < 5.0)) ? (num, 0.0, num2) : (num2, 0.0, num))))));
		return new Rgb(num4 + num3, num5 + num3, num6 + num3);
	}

	public Rgb Blend(Rgb other, double fraction)
	{
		return new Rgb(R + (other.R - R) * fraction, G + (other.G - G) * fraction, B + (other.B - B) * fraction);
	}

	public static Rgb Gray(double w)
	{
		return new Rgb(w, w, w);
	}
}
