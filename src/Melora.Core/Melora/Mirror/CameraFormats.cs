using System;
using System.Collections.Generic;

namespace Melora.Mirror;

public static class CameraFormats
{
	public const double MaxFps = 30.0;

	public static int Pick(IReadOnlyList<CameraFormat> formats, int circlePx)
	{
		int need = 2 * Math.Max(1, circlePx);
		int num = -1;
		for (int i = 0; i < formats.Count; i++)
		{
			if (formats[i].Width > 0 && formats[i].Height > 0 && (num < 0 || Better(formats[i], formats[num], need)))
			{
				num = i;
			}
		}
		return num;
	}

	private static bool Better(CameraFormat a, CameraFormat b, int need)
	{
		bool flag = Math.Min(a.Width, a.Height) >= need;
		bool flag2 = Math.Min(b.Width, b.Height) >= need;
		if (flag != flag2)
		{
			return flag;
		}
		bool flag3 = FpsOk(a.Fps);
		bool flag4 = FpsOk(b.Fps);
		if (flag3 != flag4)
		{
			return flag3;
		}
		long num = (long)a.Width * (long)a.Height;
		long num2 = (long)b.Width * (long)b.Height;
		if (num != num2)
		{
			if (!flag)
			{
				return num > num2;
			}
			return num < num2;
		}
		int num3 = Rank(a.Subtype);
		int num4 = Rank(b.Subtype);
		if (num3 != num4)
		{
			return num3 < num4;
		}
		return Math.Abs(a.Fps - 30.0) < Math.Abs(b.Fps - 30.0);
	}

	private static bool FpsOk(double fps)
	{
		if (fps >= 14.5)
		{
			return fps <= 30.5;
		}
		return false;
	}

	public static int Rank(string subtype)
	{
		switch (subtype.ToUpperInvariant())
		{
		case "NV12":
			return 0;
		case "BGRA8":
		case "ARGB32":
		case "RGB32":
			return 1;
		case "YUY2":
			return 2;
		case "MJPG":
			return 3;
		default:
			return 4;
		}
	}

	public static (int Width, int Height) OutputSize(int width, int height, int circlePx)
	{
		if (width <= 0 || height <= 0)
		{
			return (Width: Even(circlePx), Height: Even(circlePx));
		}
		int num = Math.Min(width, height);
		double num2 = (double)Math.Min(Math.Max(2, circlePx), num) / (double)num;
		return (Width: Math.Min(Even((int)Math.Round((double)width * num2)), width & -2), Height: Math.Min(Even((int)Math.Round((double)height * num2)), height & -2));
	}

	private static int Even(int v)
	{
		return Math.Max(2, (v + 1) & -2);
	}
}
