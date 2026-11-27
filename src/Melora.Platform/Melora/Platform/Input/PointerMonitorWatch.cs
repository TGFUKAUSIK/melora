using System;
using System.Threading;
using Melora.Displays;

namespace Melora.Platform.Input;

public sealed class PointerMonitorWatch : IDisposable
{
	private readonly Action left;

	private RawMouse.Listener? listener;

	private volatile bool want;

	private volatile int[]? bounds;

	private int armed;

	private volatile bool resting;

	private bool disposed;

	public bool On
	{
		get
		{
			return want;
		}
		set
		{
			if (want == value || disposed)
			{
				return;
			}
			want = value;
			if (listener == null)
			{
				listener = RawMouse.Shared.Listen(Report, () => want && !resting);
			}
			listener.Sync();
		}
	}

	public PointerMonitorWatch(Action left)
	{
		this.left = left;
	}

	public void Arm(Native.RECT monitor)
	{
		bounds = new int[4] { monitor.Left, monitor.Top, monitor.Right, monitor.Bottom };
		Volatile.Write(ref armed, 1);
	}

	public void Disarm()
	{
		Volatile.Write(ref armed, 0);
	}

	private void Report()
	{
		if (want && !resting && listener != null)
		{
			Look();
			resting = true;
			if (!listener.After(FollowPointer.Rest, Rested))
			{
				resting = false;
			}
			else
			{
				listener.Sync();
			}
		}
	}

	private void Look()
	{
		int[] array = bounds;
		if (array != null && Native.GetCursorPos(out var p) && FollowPointer.Outside((Left: array[0], Top: array[1], Right: array[2], Bottom: array[3]), p.X, p.Y) && Interlocked.Exchange(ref armed, 0) == 1)
		{
			left();
		}
	}

	private void Rested()
	{
		resting = false;
		if (want)
		{
			Look();
		}
		listener?.Sync();
	}

	public void Dispose()
	{
		if (!disposed)
		{
			disposed = true;
			want = false;
			listener?.Dispose();
			listener = null;
		}
	}
}
