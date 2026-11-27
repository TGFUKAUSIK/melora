using System;

namespace Melora.Island;

public static class FullScreenRule
{
	public const int Busy = 2;

	public const int Direct3D = 3;

	public const int Presentation = 4;

	public const uint EventForeground = 3u;

	public const uint EventLocationChange = 32779u;

	private const int ObjectWindow = 0;

	private const int ChildSelf = 0;

	public static readonly TimeSpan SecondLook = TimeSpan.FromMilliseconds(400L);

	public static bool InFront(int? notificationState, bool foregroundCovers)
	{
		switch (notificationState)
		{
		case 3:
			return true;
		case 2:
		case 4:
			return foregroundCovers;
		default:
			return false;
		}
	}

	public static bool Covers(string windowClass, long style, (int L, int T, int R, int B) window, (int L, int T, int R, int B) monitor)
	{
		bool flag;
		switch (windowClass)
		{
		case "Progman":
		case "WorkerW":
		case "Shell_TrayWnd":
		case "Shell_SecondaryTrayWnd":
			flag = true;
			break;
		default:
			flag = false;
			break;
		}
		if (flag)
		{
			return false;
		}
		if ((style & 0x1000000) != 0L && (style & 0xC00000) == 12582912)
		{
			return false;
		}
		if (window.L <= monitor.L && window.T <= monitor.T && window.R >= monitor.R)
		{
			return window.B >= monitor.B;
		}
		return false;
	}

	public static bool Matters(uint ev, nint hwnd, int idObject, int idChild, nint foreground)
	{
		return ev switch
		{
			3u => true, 
			32779u => hwnd != 0 && hwnd == foreground && idObject == 0 && idChild == 0, 
			_ => false, 
		};
	}
}
