using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Melora.Live;

public readonly record struct LivePalette(Vector3 Deep, Vector3 Base, Vector3 Second, Vector3 Light, Vector3 Sky)
{
	public static readonly LivePalette Plain = Make(new(double, double)[2]
	{
		(0.58, 0.55),
		(0.78, 0.45)
	}, 0.62, colourful: true);

	private static LivePalette Make((double H, double S)[] hues, double deepHue, bool colourful)
	{
		if (!colourful)
		{
			return new LivePalette(new Vector3(0.05f, 0.05f, 0.06f), new Vector3(0.62f, 0.64f, 0.68f), new Vector3(0.42f, 0.43f, 0.47f), new Vector3(1.05f, 1.05f, 1.08f), new Vector3(0.03f, 0.03f, 0.035f));
		}
		(double, double) tuple = hues[0];
		(double, double) tuple2 = ((hues.Length > 1) ? hues[1] : ((tuple.Item1 + 0.09) % 1.0, tuple.Item2 * 0.9));
		return new LivePalette(Rgb(deepHue, 0.6, 0.1), Rgb(tuple.Item1, Math.Min(1.0, Math.Max(0.5, tuple.Item2)), 0.78), Rgb(tuple2.Item1, Math.Min(1.0, Math.Max(0.45, tuple2.Item2)), 0.8), Rgb(tuple.Item1, Math.Max(0.3, tuple.Item2 * 0.55), 1.0) * 1.15f, Rgb(deepHue, 0.55, 0.06));
	}

	public static Vector3 Rgb(double h, double s, double v)
	{
		h = (h % 1.0 + 1.0) % 1.0 * 6.0;
		int num = (int)Math.Floor(h) % 6;
		double num2 = h - Math.Floor(h);
		double num3 = v * (1.0 - s);
		double num4 = v * (1.0 - s * num2);
		double num5 = v * (1.0 - s * (1.0 - num2));
		var (num6, num7, num8) = num switch
		{
			0 => (v, num5, num3), 
			1 => (num4, v, num3), 
			2 => (num3, v, num5), 
			3 => (num3, num4, v), 
			4 => (num5, num3, v), 
			_ => (v, num3, num4), 
		};
		return new Vector3((float)num6, (float)num7, (float)num8);
	}

	public static (double H, double S, double V) Hsv(double r, double g, double b)
	{
		double num = Math.Max(r, Math.Max(g, b));
		double num2 = Math.Min(r, Math.Min(g, b));
		double num3 = num - num2;
		return (H: ((num3 == 0.0) ? 0.0 : ((num == r) ? (((g - b) / num3 % 6.0 + 6.0) % 6.0) : ((num == g) ? ((b - r) / num3 + 2.0) : ((r - g) / num3 + 4.0)))) / 6.0, S: (num == 0.0) ? 0.0 : (num3 / num), V: num);
	}

	public static LivePalette Of(byte[]? bgra, int width, int height)
	{
		if (bgra == null || width <= 0 || height <= 0 || bgra.Length < width * height * 4)
		{
			return Plain;
		}
		double[] weight = new double[12];
		double[] sat = new double[12];
		double[] hueX = new double[12];
		double[] hueY = new double[12];
		for (int i = 0; i < 32; i++)
		{
			for (int j = 0; j < 32; j++)
			{
				int num = j * width / 32;
				int num2 = Math.Max(num + 1, (j + 1) * width / 32);
				int num3 = i * height / 32;
				int num4 = Math.Max(num3 + 1, (i + 1) * height / 32);
				double num5 = 0.0;
				double num6 = 0.0;
				double num7 = 0.0;
				int num8 = 0;
				for (int k = num3; k < num4 && k < height; k++)
				{
					for (int l = num; l < num2 && l < width; l++)
					{
						int num9 = (k * width + l) * 4;
						num7 += (double)(int)bgra[num9];
						num6 += (double)(int)bgra[num9 + 1];
						num5 += (double)(int)bgra[num9 + 2];
						num8++;
					}
				}
				if (num8 != 0)
				{
					num5 = Math.Round(num5 / (double)num8) / 255.0;
					num6 = Math.Round(num6 / (double)num8) / 255.0;
					num7 = Math.Round(num7 / (double)num8) / 255.0;
					var (num10, num11, num12) = Hsv(num5, num6, num7);
					if (num11 > 0.2 && num12 > 0.2)
					{
						double num13 = num11 * num11 * num12;
						int num14 = Math.Min(11, (int)(num10 * 12.0));
						weight[num14] += num13;
						sat[num14] += num11 * num13;
						hueX[num14] += Math.Cos(num10 * 2.0 * Math.PI) * num13;
						hueY[num14] += Math.Sin(num10 * 2.0 * Math.PI) * num13;
					}
				}
			}
		}
		int[] array = (from num17 in Enumerable.Range(0, 12)
			orderby weight[num17] descending
			select num17).ToArray();
		int num15 = array[0];
		if (!(weight[num15] > 10.24))
		{
			return Make(new(double, double)[1] { (0.0, 0.0) }, 0.0, colourful: false);
		}
		List<(double, double)> list = new List<(double, double)> { Hue(num15) };
		foreach (int item in array.Skip(1))
		{
			int num16 = Math.Abs(item - num15);
			if (Math.Min(num16, 12 - num16) >= 1 && weight[item] > weight[num15] * 0.15)
			{
				list.Add(Hue(item));
				break;
			}
		}
		return Make(list.ToArray(), list[0].Item1, colourful: true);
		(double H, double S) Hue(int num18)
		{
			double num17 = Math.Atan2(hueY[num18], hueX[num18]) / (Math.PI * 2.0);
			if (num17 < 0.0)
			{
				num17 += 1.0;
			}
			return (H: num17, S: sat[num18] / weight[num18]);
		}
	}

	public LivePalette Ease(LivePalette other, float k)
	{
		return new LivePalette(Deep + (other.Deep - Deep) * k, Base + (other.Base - Base) * k, Second + (other.Second - Second) * k, Light + (other.Light - Light) * k, Sky + (other.Sky - Sky) * k);
	}
}
