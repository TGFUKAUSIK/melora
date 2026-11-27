using System;
using System.Collections.Generic;

namespace Melora.Media;

public static class CoverEnlargement
{
	public readonly record struct Part(int X, int Y, int W, int H, int ReadX, int ReadY, int ReadW, int ReadH)
	{
		public (int X, int Y) Skip => (X: (X - ReadX) * 4, Y: (Y - ReadY) * 4);
	}

	public const int Factor = 4;

	public const int MaxInput = 400;

	public const int MinInput = 48;

	public const int Piece = 200;

	public const int Margin = 16;

	public const int JpegQuality = 92;

	public static bool Worth(int w, int h)
	{
		if (Math.Min(w, h) >= 48)
		{
			return Math.Max(w, h) < 600;
		}
		return false;
	}

	public static (int W, int H) Input(int w, int h)
	{
		if (w <= 0 || h <= 0)
		{
			return (W: 0, H: 0);
		}
		int num = Math.Max(w, h);
		if (num <= 400)
		{
			return (W: w, H: h);
		}
		double num2 = 400.0 / (double)num;
		return (W: Math.Max(1, (int)Math.Round((double)w * num2)), H: Math.Max(1, (int)Math.Round((double)h * num2)));
	}

	public static (int W, int H) Output(int w, int h)
	{
		var (num, num2) = Input(w, h);
		return (W: num * 4, H: num2 * 4);
	}

	public static List<Part> Parts(int w, int h, int piece = 200, int margin = 16)
	{
		List<Part> list = new List<Part>();
		if (w <= 0 || h <= 0 || piece <= 0)
		{
			return list;
		}
		List<(int, int)> list2 = Split(w, piece);
		foreach (var (num, num2) in Split(h, piece))
		{
			foreach (var item3 in list2)
			{
				int item = item3.Item1;
				int item2 = item3.Item2;
				int num3 = Math.Max(0, item - margin);
				int num4 = Math.Max(0, num - margin);
				int num5 = Math.Min(w, item + item2 + margin);
				int num6 = Math.Min(h, num + num2 + margin);
				list.Add(new Part(item, num, item2, num2, num3, num4, num5 - num3, num6 - num4));
			}
		}
		return list;
	}

	private static List<(int Start, int Length)> Split(int length, int piece)
	{
		int num = (length + piece - 1) / piece;
		List<(int, int)> list = new List<(int, int)>(num);
		int num2 = 0;
		for (int i = 0; i < num; i++)
		{
			int num3 = (int)((long)length * (long)(i + 1) / num);
			list.Add((num2, num3 - num2));
			num2 = num3;
		}
		return list;
	}
}
