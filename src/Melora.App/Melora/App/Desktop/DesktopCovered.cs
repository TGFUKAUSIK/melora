using System;
using Melora.Platform.Taskbar;
using Windows.System;

namespace Melora.App.Desktop;

internal sealed class DesktopCovered : IDisposable
{
	private readonly TaskbarScan scan = new TaskbarScan();

	private readonly DispatcherQueueTimer settle;

	private nint monitor;

	public bool Covered { get; private set; }

	public Action<bool>? Changed { get; set; }

	public DesktopCovered(DispatcherQueue queue)
	{
		settle = queue.CreateTimer();
		settle.Interval = TimeSpan.FromMilliseconds(30L);
		settle.IsRepeating = false;
		settle.Tick += delegate
		{
			settle.Stop();
			Guard.Run("desktop covered", Look);
		};
		scan.Changed += delegate
		{
			if (monitor != 0 && !settle.IsRunning)
			{
				settle.Start();
			}
		};
	}

	public void Watch(nint monitorHandle)
	{
		if (monitorHandle != monitor)
		{
			monitor = monitorHandle;
			if (monitor == 0)
			{
				settle.Stop();
				scan.Watch(on: false, moves: false);
				Covered = false;
			}
			else
			{
				scan.Watch(on: true, moves: true);
				Look();
			}
		}
	}

	private void Look()
	{
		if (monitor != 0)
		{
			(bool, bool) value;
			bool flag = !TaskbarScan.DesktopInFront() && scan.Look().Monitors.TryGetValue(monitor, out value) && value.Item2;
			if (flag != Covered)
			{
				Covered = flag;
				Changed?.Invoke(flag);
			}
		}
	}

	public void Dispose()
	{
		settle.Stop();
		scan.Dispose();
	}
}
