using System;

namespace Melora.Taskbar;

public static class TrayFlyout
{
	public const double Slide = 10.0;

	public static readonly TimeSpan Duration = TimeSpan.FromMilliseconds(170L);

	public static double Gap(int windowsBuild)
	{
		return (windowsBuild >= 22000) ? 12 : 0;
	}

	public unsafe static (int X, int Y, int FromX, int FromY) Place(TrayScreen screen, int[]? anchor, int w, int h, int gap, int slide)
	{
		char c = TrayAnchor.Edge(screen);
		if (c == ' ')
		{
			c = ((((anchor != null && anchor.Length == 4) ? (anchor[1] + anchor[3] / 2) : screen.Bottom) < (screen.Top + screen.Bottom) / 2) ? 't' : 'b');
		}
		int item = screen.WorkRight - w - gap;
		int num = screen.WorkBottom - h - gap;
		int item2 = screen.WorkLeft + gap;
		int num2 = screen.WorkTop + gap;
		if (TrayAnchor.Edge(screen) == ' ' && anchor != null && anchor.Length == 4)
		{
			if (c == 'b')
			{
				num = Math.Min(num, anchor[1] - h - gap);
			}
			else
			{
				num2 = Math.Max(num2, anchor[1] + anchor[3] + gap);
			}
		}
		object obj = c switch
		{
			't' => (item, num2, 0, -slide), 
			'l' => (item2, num, -slide, 0), 
			'r' => (item, num, slide, 0), 
			_ => (item, num, 0, slide), 
		};
		int item3 = ((ValueTuple<int, int, int, int>*)(&obj))->Item1;
		int item4 = ((ValueTuple<int, int, int, int>*)(&obj))->Item2;
		int item5 = ((ValueTuple<int, int, int, int>*)(&obj))->Item3;
		int item6 = ((ValueTuple<int, int, int, int>*)(&obj))->Item4;
		item3 = Math.Clamp(item3, screen.WorkLeft, Math.Max(screen.WorkLeft, screen.WorkRight - w));
		item4 = Math.Clamp(item4, screen.WorkTop, Math.Max(screen.WorkTop, screen.WorkBottom - h));
		return (X: item3, Y: item4, FromX: item3 + item5, FromY: item4 + item6);
	}

	public static double Ease(double t)
	{
		return 1.0 - Math.Pow(1.0 - Math.Clamp(t, 0.0, 1.0), 3.0);
	}
}
