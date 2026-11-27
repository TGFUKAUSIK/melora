using System;
using System.Collections.Generic;
using System.Linq;

namespace Melora.Taskbar;

public static class TrayAnchor
{
	public static int[] Check(int[]? rect, IReadOnlyList<TrayScreen> screens)
	{
		if (screens.Count == 0)
		{
			if (rect == null || rect.Length != 4)
			{
				return new int[4] { 0, 0, 1, 1 };
			}
			return rect;
		}
		if (rect != null && rect.Length == 4 && rect[2] > 0 && rect[3] > 0)
		{
			int num = rect[0] + rect[2] / 2;
			int num2 = rect[1] + rect[3] / 2;
			foreach (TrayScreen screen in screens)
			{
				if (num >= screen.Left && num < screen.Right && num2 >= screen.Top && num2 < screen.Bottom && OnTaskbar(screen, num, num2))
				{
					return rect;
				}
			}
		}
		TrayScreen trayScreen = screens.FirstOrDefault((TrayScreen s) => s.Primary);
		if (!screens.Contains(trayScreen))
		{
			trayScreen = screens[0];
		}
		return Corner(trayScreen);
	}

	public static char Edge(TrayScreen s)
	{
		if (s.WorkBottom >= s.Bottom)
		{
			if (s.WorkTop <= s.Top)
			{
				if (s.WorkLeft <= s.Left)
				{
					if (s.WorkRight >= s.Right)
					{
						return ' ';
					}
					return 'r';
				}
				return 'l';
			}
			return 't';
		}
		return 'b';
	}

	private static bool OnTaskbar(TrayScreen s, int x, int y)
	{
		bool flag = x >= s.WorkLeft && x < s.WorkRight && y >= s.WorkTop && y < s.WorkBottom;
		if (Edge(s) != ' ')
		{
			return !flag;
		}
		int num = (int)Math.Round(64.0 * Math.Max(1.0, s.Scale));
		if (s.Bottom - y > num && y - s.Top > num && x - s.Left > num)
		{
			return s.Right - x <= num;
		}
		return true;
	}

	private static int[] Corner(TrayScreen s)
	{
		return Edge(s) switch
		{
			't' => new int[4]
			{
				s.WorkRight - 2,
				s.Top,
				2,
				Math.Max(2, s.WorkTop - s.Top)
			}, 
			'l' => new int[4]
			{
				s.Left,
				s.WorkBottom - 2,
				Math.Max(2, s.WorkLeft - s.Left),
				2
			}, 
			'r' => new int[4]
			{
				s.WorkRight,
				s.WorkBottom - 2,
				Math.Max(2, s.Right - s.WorkRight),
				2
			}, 
			'b' => new int[4]
			{
				s.WorkRight - 2,
				s.WorkBottom,
				2,
				Math.Max(2, s.Bottom - s.WorkBottom)
			}, 
			_ => new int[4]
			{
				s.WorkRight - 2,
				s.Bottom - 2,
				2,
				2
			}, 
		};
	}
}
