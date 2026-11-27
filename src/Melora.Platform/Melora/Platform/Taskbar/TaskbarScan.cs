using System;
using System.Collections.Generic;
using Melora.Taskbar;

namespace Melora.Platform.Taskbar;

public sealed class TaskbarScan : IDisposable
{
	private readonly List<nint> hooks = new List<nint>();

	private nint moveHook;

	private readonly Native.WinEventProc proc;

	private readonly Dictionary<uint, string> exes = new Dictionary<uint, string>();

	public event Action? Changed;

	public TaskbarScan()
	{
		proc = OnEvent;
	}

	public void Watch(bool on, bool moves)
	{
		if (!on)
		{
			Unhook();
			return;
		}
		if (hooks.Count == 0)
		{
			(uint, uint)[] array = new(uint, uint)[5]
			{
				(3u, 3u),
				(11u, 11u),
				(22u, 23u),
				(32769u, 32771u),
				(32791u, 32792u)
			};
			for (int i = 0; i < array.Length; i++)
			{
				(uint, uint) tuple = array[i];
				uint item = tuple.Item1;
				uint item2 = tuple.Item2;
				nint num = Native.SetWinEventHook(item, item2, 0, proc, 0u, 0u, 2u);
				if (num != 0)
				{
					hooks.Add(num);
				}
			}
		}
		if (moves && moveHook == 0)
		{
			moveHook = Native.SetWinEventHook(32779u, 32779u, 0, proc, 0u, 0u, 2u);
		}
		else if (!moves && moveHook != 0)
		{
			Native.UnhookWinEvent(moveHook);
			moveHook = 0;
		}
	}

	private void OnEvent(nint hook, uint ev, nint hwnd, int obj, int child, uint thread, uint time)
	{
		if (obj == 0 && child == 0 && hwnd != 0)
		{
			bool flag = ((ev - 32769 <= 2 || ev == 32779) ? true : false);
			if (!flag || TaskbarNative.GetAncestor(hwnd, 2u) == hwnd)
			{
				this.Changed?.Invoke();
			}
		}
	}

	public unsafe TaskbarSnapshot Look()
	{
		IReadOnlyList<TaskbarBar> bars = Bars();
		Dictionary<nint, (bool, bool)> monitors = new Dictionary<nint, (bool, bool)>();
		bool start = false;
		bool search = false;
		bool taskView = false;
		uint self = (uint)Environment.ProcessId;
		TaskbarNative.EnumWindows(delegate(nint h, nint _)
		{
			if (!TaskbarNative.IsWindowVisible(h))
			{
				return 1;
			}
			string text = TaskbarNative.ClassOf(h);
			TaskbarNative.GetWindowThreadProcessId(h, out var processId);
			bool flag;
			switch (text)
			{
			case "Windows.UI.Core.CoreWindow":
			case "MultitaskingViewFrame":
			case "XamlExplorerHostIslandWindow":
				flag = true;
				break;
			default:
				flag = false;
				break;
			}
			string exe = (flag ? Exe(processId) : "");
			TaskbarNative.GetWindowRect(h, out var rect);
			nint num = TaskbarNative.MonitorFromWindow(h, 2u);
			bool coversMonitor = false;
			Native.MONITORINFOEX mi = new Native.MONITORINFOEX
			{
				cbSize = sizeof(Native.MONITORINFOEX)
			};
			if (Native.GetMonitorInfo(num, ref mi))
			{
				coversMonitor = rect.Left <= mi.rcMonitor.Left && rect.Top <= mi.rcMonitor.Top && rect.Right >= mi.rcMonitor.Right && rect.Bottom >= mi.rcMonitor.Bottom;
			}
			long num2 = Native.GetWindowLongPtr(h, -20);
			WindowFacts w = new WindowFacts(text, exe, Visible: true, TaskbarNative.Cloaked(h), TaskbarNative.IsIconic(h), TaskbarNative.IsZoomed(h), (num2 & 0x80) != 0, (num2 & 0x8000000) != 0, processId == self, rect.Width, rect.Height, coversMonitor);
			switch (ShellSurfaces.Classify(in w))
			{
			case ShellSurface.Start:
				start = true;
				return 1;
			case ShellSurface.Search:
				search = true;
				return 1;
			case ShellSurface.TaskView:
				taskView = true;
				return 1;
			default:
			{
				if (!ShellSurfaces.CountsAsWindow(in w))
				{
					return 1;
				}
				monitors.TryGetValue(num, out var value);
				monitors[num] = (true, value.Item2 || ShellSurfaces.CountsAsMaximised(in w));
				return 1;
			}
			}
		}, 0);
		if (exes.Count > 256)
		{
			exes.Clear();
		}
		return new TaskbarSnapshot
		{
			Bars = bars,
			Monitors = monitors,
			Start = start,
			Search = search,
			TaskView = taskView
		};
	}

	private string Exe(uint pid)
	{
		if (exes.TryGetValue(pid, out string value))
		{
			return value;
		}
		return exes[pid] = TaskbarNative.ExeOf(pid);
	}

	public static IReadOnlyList<TaskbarBar> Bars()
	{
		List<TaskbarBar> list = new List<TaskbarBar>();
		nint num = Native.FindWindow("Shell_TrayWnd", null);
		if (num != 0)
		{
			list.Add(new TaskbarBar(num, TaskbarNative.MonitorFromWindow(num, 2u), Primary: true));
		}
		TaskbarNative.EnumWindows(delegate(nint h, nint _)
		{
			if (TaskbarNative.ClassOf(h) == "Shell_SecondaryTrayWnd")
			{
				list.Add(new TaskbarBar(h, TaskbarNative.MonitorFromWindow(h, 2u), Primary: false));
			}
			return 1;
		}, 0);
		return list;
	}

	public static bool DesktopInFront()
	{
		nint foregroundWindow = Native.GetForegroundWindow();
		bool flag = foregroundWindow != 0;
		if (flag)
		{
			string text = TaskbarNative.ClassOf(foregroundWindow);
			bool flag2 = ((text == "Progman" || text == "WorkerW") ? true : false);
			flag = flag2;
		}
		return flag;
	}

	public static int ExplorerPid()
	{
		nint num = Native.FindWindow("Shell_TrayWnd", null);
		if (num == 0)
		{
			return 0;
		}
		TaskbarNative.GetWindowThreadProcessId(num, out var processId);
		return (int)processId;
	}

	private void Unhook()
	{
		foreach (nint hook in hooks)
		{
			Native.UnhookWinEvent(hook);
		}
		hooks.Clear();
		if (moveHook != 0)
		{
			Native.UnhookWinEvent(moveHook);
		}
		moveHook = 0;
	}

	public void Dispose()
	{
		Unhook();
	}
}
