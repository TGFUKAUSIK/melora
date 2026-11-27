using System;

namespace Melora.Lyrics;

public readonly record struct Ink(double R, double G, double B)
{
	public double Lightness => 0.2126 * R + 0.7152 * G + 0.0722 * B;

	public (double H, double S, double V) Hsv
	{
		get
		{
			double num = Math.Max(R, Math.Max(G, B));
			double num2 = Math.Min(R, Math.Min(G, B));
			double num3 = num - num2;
			double num4 = 0.0;
			if (num3 > 0.0)
			{
				num4 = ((num == R) ? ((G - B) / num3 % 6.0) : ((num != G) ? ((R - G) / num3 + 4.0) : ((B - R) / num3 + 2.0)));
				num4 /= 6.0;
				if (num4 < 0.0)
				{
					num4 += 1.0;
				}
			}
			return (H: num4, S: (num == 0.0) ? 0.0 : (num3 / num), V: num);
		}
	}

	public static readonly Ink White = new Ink(1.0, 1.0, 1.0);

	public static readonly Ink Black = new Ink(0.0, 0.0, 0.0);

	public static Ink Grey(double w)
	{
		return new Ink(w, w, w);
	}

	public Ink Mix(Ink other, double amount)
	{
		return new Ink(R + (other.R - R) * amount, G + (other.G - G) * amount, B + (other.B - B) * amount);
	}

	public Ink Lowered(double lightness)
	{
		if (!(Lightness > lightness))
		{
			return this;
		}
		return Mix(Black, 1.0 - lightness / Lightness);
	}

	public Ink Lifted(double lightness)
	{
		if (!(Lightness < lightness))
		{
			return this;
		}
		return Mix(White, (lightness - Lightness) / (1.0 - Lightness));
	}

	public static Ink FromHsv(double h, double s, double v)
	{
		h = (h % 1.0 + 1.0) % 1.0 * 6.0;
		double num = v * s;
		double num2 = num * (1.0 - Math.Abs(h % 2.0 - 1.0));
		double num3 = v - num;
		var (num4, num5, num6) = ((h < 1.0) ? (num, num2, 0.0) : ((h < 2.0) ? (num2, num, 0.0) : ((h < 3.0) ? (0.0, num, num2) : ((h < 4.0) ? (0.0, num2, num) : ((!(h < 5.0)) ? (num, 0.0, num2) : (num2, 0.0, num))))));
		return new Ink(num4 + num3, num5 + num3, num6 + num3);
	}
}
