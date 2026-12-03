using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using Melora.Displays;
using Melora.Island;

namespace Melora.Platform;

public static class Monitors
{
	private static readonly object cacheGate = new object();

	private static readonly TimeSpan CacheLife = TimeSpan.FromSeconds(5L);

	private static List<MonitorInfo>? cache;

	private static long cacheAt;

	public static void Forget()
	{
		lock (cacheGate)
		{
			cache = null;
		}
	}

	public unsafe static IReadOnlyList<MonitorInfo> All()
	{
		lock (cacheGate)
		{
			if (cache != null && Stopwatch.GetElapsedTime(cacheAt) < CacheLife)
			{
				return cache;
			}
		}
		List<nint> list = new List<nint>();
		Native.EnumDisplayMonitors(0, 0, delegate(nint m, nint _, Native.RECT* _, nint _)
		{
			list.Add(m);
			return 1;
		}, 0);
		List<MonitorInfo> list2 = list.Select(Describe).ToList();
		lock (cacheGate)
		{
			cache = list2;
			cacheAt = Stopwatch.GetTimestamp();
		}
		return list2;
	}

	public static MonitorInfo Primary()
	{
		IReadOnlyList<MonitorInfo> readOnlyList = All();
		foreach (MonitorInfo item in readOnlyList)
		{
			if (item.Primary)
			{
				return item;
			}
		}
		return (readOnlyList.Count > 0) ? readOnlyList[0] : Describe(Native.MonitorFromPoint(default(Native.POINT), 1u));
	}

	public static MonitorInfo UnderCursor()
	{
		Native.GetCursorPos(out var p);
		foreach (MonitorInfo item in All())
		{
			if (p.X >= item.Bounds.Left && p.X < item.Bounds.Right && p.Y >= item.Bounds.Top && p.Y < item.Bounds.Bottom)
			{
				return item;
			}
		}
		return Describe(Native.MonitorFromPoint(p, 2u));
	}

	public unsafe static (string Device, Native.RECT Bounds) PlaceUnderCursor()
	{
		Native.GetCursorPos(out var p);
		Native.MONITORINFOEX mi = new Native.MONITORINFOEX
		{
			cbSize = sizeof(Native.MONITORINFOEX)
		};
		if (!Native.GetMonitorInfo(Native.MonitorFromPoint(p, 2u), ref mi))
		{
			return (Device: "", Bounds: default(Native.RECT));
		}
		return (Device: new string(mi.szDevice).TrimEnd('\0'), Bounds: mi.rcMonitor);
	}

	public static MonitorInfo Pick(string setting)
	{
		switch (setting)
		{
		default:
			if (setting.Length != 0)
			{
				break;
			}
			goto case "primary";
		case "cursor":
			return UnderCursor();
		case "primary":
			return Primary();
		case null:
			break;
		}
		return Resolve(setting).FirstOrDefault() ?? Primary();
	}

	public static IReadOnlyList<MonitorInfo> Resolve(string? choice, IReadOnlyList<string>? island = null)
	{
		IReadOnlyList<MonitorInfo> all = All();
		if (all.Count == 0)
		{
			return new global::_003C_003Ez__ReadOnlySingleElementList<MonitorInfo>(Primary());
		}
		bool named = DisplayChoice.IsMonitor(choice) && !all.Any((MonitorInfo m) => string.Equals(m.Device, choice, StringComparison.OrdinalIgnoreCase));
		return (from id in DisplayChoice.Resolve(choice, Listed(all, named), (choice == "cursor") ? UnderCursor().Device : null, island)
			select all.First((MonitorInfo m) => string.Equals(m.Device, id, StringComparison.OrdinalIgnoreCase))).ToList();
	}

	public static List<DisplayInfo> Displays()
	{
		return Listed(All(), named: true);
	}

	private static List<DisplayInfo> Listed(IReadOnlyList<MonitorInfo> all, bool named)
	{
		if (!named)
		{
			return all.Select(Plain).ToList();
		}
		IReadOnlyDictionary<string, DisplayNames.Name> names = DisplayNames.Read();
		DisplayNames.Name value;
		return all.Select((MonitorInfo m) => (!names.TryGetValue(m.Device, out value)) ? Plain(m) : Plain(m)with
		{
			Name = value.Friendly,
			BuiltIn = value.BuiltIn,
			Key = value.Key
		}).ToList();
	}

	private static DisplayInfo Plain(MonitorInfo m)
	{
		return new DisplayInfo(m.Device, "", m.Bounds.Left, m.Bounds.Top, m.Bounds.Width, m.Bounds.Height, Math.Round(m.Scale, 2), m.Primary);
	}

	private unsafe static MonitorInfo Describe(nint m)
	{
		Native.MONITORINFOEX mi = new Native.MONITORINFOEX
		{
			cbSize = sizeof(Native.MONITORINFOEX)
		};
		Native.GetMonitorInfo(m, ref mi);
		Native.GetDpiForMonitor(m, 0, out var dpiX, out var _);
		string text = new string(mi.szDevice);
		int num = mi.rcWork.Top - mi.rcMonitor.Top;
		if (num == 0 && AutoHideBarAtTop(m, mi.rcMonitor))
		{
			num = 2;
		}
		return new MonitorInfo(m, text.TrimEnd('\0'), mi.rcMonitor, mi.rcWork, (dpiX == 0) ? 1.0 : ((double)dpiX / 96.0), (mi.dwFlags & 1) != 0, num);
	}

	private unsafe static bool AutoHideBarAtTop(nint monitor, Native.RECT bounds)
	{
		Native.APPBARDATA data = new Native.APPBARDATA
		{
			cbSize = sizeof(Native.APPBARDATA)
		};
		if ((Native.SHAppBarMessage(4u, ref data) & 1) == 0)
		{
			return false;
		}
		if (Native.SHAppBarMessage(5u, ref data) != 0 && data.uEdge == 1 && AlongTop(data.rc, monitor, bounds))
		{
			return true;
		}
		for (nint num = FindWindowExW(0, 0, "Shell_SecondaryTrayWnd", null); num != 0; num = FindWindowExW(0, num, "Shell_SecondaryTrayWnd", null))
		{
			if (IsWindowVisible(num) && GetWindowRect(num, out var r) && AlongTop(r, monitor, bounds))
			{
				return true;
			}
		}
		return false;
	}

	private static bool AlongTop(Native.RECT r, nint monitor, Native.RECT bounds)
	{
		nint num = Native.MonitorFromPoint(new Native.POINT
		{
			X = (Math.Max(r.Left, bounds.Left) + Math.Min(r.Right, bounds.Right)) / 2,
			Y = r.Top
		}, 0u);
		return TopTaskbar.AlongTop((Left: r.Left, Top: r.Top, Right: r.Right, Bottom: r.Bottom), (Left: bounds.Left, Top: bounds.Top, Right: bounds.Right, Bottom: bounds.Bottom), num != 0 && num != monitor);
	}

	public unsafe static bool FullScreenInFront(nint monitor, string? device = null)
	{
		if (!FullScreenInFront())
		{
			return false;
		}
		if (monitor == 0 || (Native.SHQueryUserNotificationState(out var state) == 0 && state == 3))
		{
			return true;
		}
		nint foregroundWindow = Native.GetForegroundWindow();
		if (foregroundWindow == 0)
		{
			return false;
		}
		nint num = MonitorFromWindow(foregroundWindow, 2u);
		if (num == monitor)
		{
			return true;
		}
		if (string.IsNullOrEmpty(device))
		{
			return false;
		}
		Native.MONITORINFOEX mi = new Native.MONITORINFOEX
		{
			cbSize = sizeof(Native.MONITORINFOEX)
		};
		if (Native.GetMonitorInfo(num, ref mi))
		{
			return string.Equals(new string(mi.szDevice).TrimEnd('\0'), device, StringComparison.OrdinalIgnoreCase);
		}
		return false;
	}

	public static bool FullScreenInFront()
	{
		int state;
		int? num = ((Native.SHQueryUserNotificationState(out state) == 0) ? new int?(state) : ((int?)null));
		bool flag;
		switch (num)
		{
		case 2:
		case 4:
			flag = true;
			break;
		default:
			flag = false;
			break;
		}
		bool foregroundCovers = flag && ForegroundCoversMonitor();
		return FullScreenRule.InFront(num, foregroundCovers);
	}

	private unsafe static bool ForegroundCoversMonitor()
	{
		nint foregroundWindow = Native.GetForegroundWindow();
		if (foregroundWindow == 0 || !GetWindowRect(foregroundWindow, out var r))
		{
			return false;
		}
		char[] array = new char[64];
		string windowClass = new string(array, 0, GetClassNameW(foregroundWindow, array, array.Length));
		long windowLongPtrW = GetWindowLongPtrW(foregroundWindow, -16);
		Native.MONITORINFOEX mi = new Native.MONITORINFOEX
		{
			cbSize = sizeof(Native.MONITORINFOEX)
		};
		if (!Native.GetMonitorInfo(MonitorFromWindow(foregroundWindow, 2u), ref mi))
		{
			return false;
		}
		Native.RECT rcMonitor = mi.rcMonitor;
		return FullScreenRule.Covers(windowClass, windowLongPtrW, (L: r.Left, T: r.Top, R: r.Right, B: r.Bottom), (L: rcMonitor.Left, T: rcMonitor.Top, R: rcMonitor.Right, B: rcMonitor.Bottom));
	}

	[DllImport("user32.dll")]
	private static extern bool GetWindowRect(nint h, out Native.RECT r);

	[DllImport("user32.dll")]
	private static extern bool IsWindowVisible(nint h);

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	private static extern nint FindWindowExW(nint parent, nint after, string? cls, string? name);

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	private static extern int GetClassNameW(nint h, char[] name, int max);

	[DllImport("user32.dll")]
	private static extern long GetWindowLongPtrW(nint h, int index);

	[DllImport("user32.dll")]
	private static extern nint MonitorFromWindow(nint h, uint flags);
}
