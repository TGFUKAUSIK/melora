using System;
using System.Collections.Generic;
using System.Linq;

namespace Melora.Launch;

public static class MiniAppWindow
{
	public const int Width = 620;

	public const int Height = 540;

	public const long JustInFrontMs = 500L;

	public const double CaptionButtonWidth = 46.0;

	public const double CaptionHeight = 48.0;

	public static MiniWindowState StateOf(bool shown, bool minimised, bool active, long sinceDeactivatedMs)
	{
		if (shown)
		{
			if (!minimised)
			{
				if (!active && sinceDeactivatedMs >= 500)
				{
					return MiniWindowState.Behind;
				}
				return MiniWindowState.InFront;
			}
			return MiniWindowState.Minimised;
		}
		return MiniWindowState.Closed;
	}

	public static MiniOpenStep Decide(MiniWindowState state, bool toggle, bool trialOver)
	{
		return state switch
		{
			MiniWindowState.Closed => MiniOpenStep.Show, 
			MiniWindowState.Minimised => (!trialOver) ? MiniOpenStep.Restore : MiniOpenStep.Code, 
			MiniWindowState.Behind => MiniOpenStep.Front, 
			_ => toggle ? MiniOpenStep.Close : MiniOpenStep.Front, 
		};
	}

	public static bool CodeOnRestore(string? licenceStatus)
	{
		return licenceStatus == "trialOver";
	}

	public static (int X, int Y, int W, int H) Centred(int workLeft, int workTop, int workRight, int workBottom, double scale, double gapPt = 12.0)
	{
		if (scale <= 0.0)
		{
			scale = 1.0;
		}
		int num = (int)Math.Round(gapPt * scale);
		int num2 = workRight - workLeft;
		int num3 = workBottom - workTop;
		int num4 = Math.Max(1, Math.Min((int)Math.Round(620.0 * scale), num2 - 2 * num));
		int num5 = Math.Max(1, Math.Min((int)Math.Round(540.0 * scale), num3 - 2 * num));
		return (X: workLeft + (num2 - num4) / 2, Y: workTop + (num3 - num5) / 2, W: num4, H: num5);
	}

	public static (int Height, int Inset) TitleRow(int heightPx, int rightInsetPx, double scale)
	{
		if (scale <= 0.0)
		{
			scale = 1.0;
		}
		return (Height: Math.Max(heightPx, (int)Math.Round(48.0 * scale)), Inset: (rightInsetPx > 0) ? rightInsetPx : ((int)Math.Round(138.0 * scale)));
	}

	public static List<(int X, int Y, int W, int H)> CaptionRects(int clientWidthPx, int rowPx, int insetPx, IEnumerable<(double X, double Y, double W, double H)> keep, double scale)
	{
		if (scale <= 0.0)
		{
			scale = 1.0;
		}
		int num = clientWidthPx - Math.Max(0, insetPx);
		if (num <= 0 || rowPx <= 0)
		{
			return new List<(int, int, int, int)>();
		}
		List<(int X0, int Y0, int X1, int Y1)> list = keep.Where(((double X, double Y, double W, double H) tuple) => tuple.W > 0.0 && tuple.H > 0.0).Select(delegate((double X, double Y, double W, double H) tuple)
		{
			int item = (int)Math.Floor(tuple.X * scale);
			int item2 = (int)Math.Floor(tuple.Y * scale);
			return (X0: item, Y0: item2, X1: (int)Math.Ceiling((tuple.X + tuple.W) * scale), Y1: (int)Math.Ceiling((tuple.Y + tuple.H) * scale));
		}).ToList();
		List<(int X0, int Y0, int X1, int Y1)> source = new List<(int X0, int Y0, int X1, int Y1)> { (0, 0, num, rowPx) };
		foreach (var k in list)
		{
			source = source.SelectMany<(int X0, int Y0, int X1, int Y1), (int X0, int Y0, int X1, int Y1)>((p) => Without(p, k)).ToList();
		}
		return (from p in source
			where p.X1 > p.X0 && p.Y1 > p.Y0
			select (X0: p.X0, Y0: p.Y0, p.X1 - p.X0, p.Y1 - p.Y0)).ToList();
	}

	public static List<(int X, int Y, int W, int H)> KeptRects(int clientWidthPx, int rowPx, int insetPx, IEnumerable<(double X, double Y, double W, double H)> keep, double scale)
	{
		if (scale <= 0.0)
		{
			scale = 1.0;
		}
		int num = clientWidthPx - Math.Max(0, insetPx);
		if (num <= 0 || rowPx <= 0)
		{
			return new List<(int, int, int, int)>();
		}
		List<(int, int, int, int)> list = new List<(int, int, int, int)>();
		foreach (var item in keep)
		{
			if (item.W > 0.0 && item.H > 0.0 && double.IsFinite(item.X) && double.IsFinite(item.Y))
			{
				int num2 = Math.Max(0, (int)Math.Floor(item.X * scale));
				int num3 = Math.Max(0, (int)Math.Floor(item.Y * scale));
				int num4 = Math.Min(num, (int)Math.Ceiling((item.X + item.W) * scale));
				int num5 = Math.Min(rowPx, (int)Math.Ceiling((item.Y + item.H) * scale));
				if (num4 > num2 && num5 > num3)
				{
					list.Add((num2, num3, num4 - num2, num5 - num3));
				}
			}
		}
		return list;
	}

	public static (int W, int H) MinimumClient(int workLeft, int workTop, int workRight, int workBottom, double scale)
	{
		(int X, int Y, int W, int H) tuple = Centred(workLeft, workTop, workRight, workBottom, scale);
		int item = tuple.W;
		int item2 = tuple.H;
		return (W: item, H: item2);
	}

	public static (int X, int Y, int W, int H) Framed((int X, int Y, int W, int H) client, int left, int top, int right, int bottom)
	{
		return (X: client.X - left, Y: client.Y - top, W: client.W + left + right, H: client.H + top + bottom);
	}

	private static IEnumerable<(int X0, int Y0, int X1, int Y1)> Without((int X0, int Y0, int X1, int Y1) a, (int X0, int Y0, int X1, int Y1) b)
	{
		if (b.X0 >= a.X1 || b.X1 <= a.X0 || b.Y0 >= a.Y1 || b.Y1 <= a.Y0)
		{
			yield return a;
			yield break;
		}
		int top = Math.Max(a.Y0, b.Y0);
		int bottom = Math.Min(a.Y1, b.Y1);
		if (b.Y0 > a.Y0)
		{
			yield return (X0: a.X0, Y0: a.Y0, X1: a.X1, Y1: b.Y0);
		}
		if (b.Y1 < a.Y1)
		{
			yield return (X0: a.X0, Y0: b.Y1, X1: a.X1, Y1: a.Y1);
		}
		if (b.X0 > a.X0)
		{
			yield return (X0: a.X0, Y0: top, X1: b.X0, Y1: bottom);
		}
		if (b.X1 < a.X1)
		{
			yield return (X0: b.X1, Y0: top, X1: a.X1, Y1: bottom);
		}
	}
}
