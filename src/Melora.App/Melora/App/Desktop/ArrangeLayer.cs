using System;
using System.Numerics;
using System.Runtime.InteropServices;
using Melora.Desktop;
using Melora.Diagnostics;
using Melora.Platform;
using Melora.Rendering;
using Windows.System;
using Windows.UI.Composition.Desktop;

namespace Melora.App.Desktop;

internal sealed class ArrangeLayer : IDisposable
{
	private readonly MonitorInfo monitor;

	private readonly ArrangeView view;

	private readonly ArrangeWindow window;

	private readonly DesktopWindowTarget target;

	private readonly Action<ClockPlace> keep;

	private readonly Action ended;

	private readonly IDisposable? owned;

	private bool over;

	private Vector2? grab;

	private ArrangeHit pressed;

	public ArrangeKind Kind { get; }

	public string Device => monitor.Device;

	public ArrangeLayer(Graphics g, DispatcherQueue queue, MonitorInfo monitor, ArrangeKind kind, ArrangeView view, Action<ClockPlace> keep, Action ended, IDisposable? owned)
	{
		ArrangeLayer arrangeLayer = this;
		Kind = kind;
		this.monitor = monitor;
		this.view = view;
		this.keep = keep;
		this.ended = ended;
		this.owned = owned;
		window = new ArrangeWindow();
		try
		{
			target = CompositionHost.Attach(g.Compositor, window.Handle, view.Root);
		}
		catch
		{
			window.Dispose();
			throw;
		}
		window.Down = delegate(int x, int y)
		{
			Safely("press", delegate
			{
				arrangeLayer.Down(arrangeLayer.Dip(x), arrangeLayer.Dip(y));
			});
		};
		window.Moved = delegate(int x, int y)
		{
			Safely("drag", delegate
			{
				arrangeLayer.Drag(arrangeLayer.Dip(x), arrangeLayer.Dip(y));
			});
		};
		window.Up = delegate(int? x, int? y)
		{
			Safely("let go", delegate
			{
				ArrangeLayer arrangeLayer2 = arrangeLayer;
				double? x2;
				if (x.HasValue)
				{
					int valueOrDefault = x.GetValueOrDefault();
					x2 = arrangeLayer.Dip(valueOrDefault);
				}
				else
				{
					x2 = null;
				}
				double? y2;
				if (y.HasValue)
				{
					int valueOrDefault2 = y.GetValueOrDefault();
					y2 = arrangeLayer.Dip(valueOrDefault2);
				}
				else
				{
					y2 = null;
				}
				arrangeLayer2.Up(x2, y2);
			});
		};
		window.Key = delegate(int k)
		{
			Safely("key", delegate
			{
				arrangeLayer.Key(k);
			});
		};
		window.Cursor = delegate(int x, int y)
		{
			switch (view.Hit(arrangeLayer.Dip(x), arrangeLayer.Dip(y)))
			{
			case ArrangeHit.Block:
				return 32646;
			case ArrangeHit.Done:
			case ArrangeHit.Cancel:
				return 32649;
			default:
				return 32512;
			}
		};
		window.Close = delegate
		{
			Safely("close", arrangeLayer.Cancel);
		};
		window.Lost = delegate
		{
			queue.TryEnqueue(delegate
			{
				Safely("window lost", arrangeLayer.Cancel);
			});
		};
		Native.RECT bounds = monitor.Bounds;
		Native.SetWindowPos(window.Handle, Native.HWND_TOPMOST, bounds.Left, bounds.Top, bounds.Width, bounds.Height, 64u);
		Native.SetForegroundWindow(window.Handle);
		Log.Info("arrange: the " + ((kind == ArrangeKind.Clock) ? "clock" : "player") + " on " + monitor.Device);
	}

	private double Dip(int px)
	{
		return (double)px / monitor.Scale;
	}

	private static void Safely(string what, Action action)
	{
		Guard.Run("arrange: " + what, action);
	}

	private void Down(double x, double y)
	{
		ArrangeHit arrangeHit = view.Hit(x, y);
		if ((uint)(arrangeHit - 2) <= 1u)
		{
			pressed = arrangeHit;
			view.Press(arrangeHit);
		}
		else
		{
			grab = ((arrangeHit == ArrangeHit.Block) ? new Vector2((float)(x - view.X), (float)(y - view.Y)) : Vector2.Zero);
			Drag(x, y);
		}
	}

	private void Drag(double x, double y)
	{
		if (pressed != ArrangeHit.None)
		{
			view.Press((view.Hit(x, y) == pressed) ? pressed : ArrangeHit.None);
			return;
		}
		Vector2? vector = grab;
		if (vector.HasValue)
		{
			Vector2 valueOrDefault = vector.GetValueOrDefault();
			view.MoveTo(ArrangeRules.Snap(view.Width, view.Height, view.Work, view.BlockWidth, view.BlockHeight, x - (double)valueOrDefault.X, y - (double)valueOrDefault.Y));
		}
	}

	private void Up(double? x, double? y)
	{
		ArrangeHit arrangeHit = pressed;
		pressed = ArrangeHit.None;
		view.Press(ArrangeHit.None);
		if (arrangeHit != ArrangeHit.None)
		{
			if (!x.HasValue)
			{
				return;
			}
			double valueOrDefault = x.GetValueOrDefault();
			if (!y.HasValue)
			{
				return;
			}
			double valueOrDefault2 = y.GetValueOrDefault();
			if (view.Hit(valueOrDefault, valueOrDefault2) == arrangeHit)
			{
				if (arrangeHit == ArrangeHit.Done)
				{
					Done();
				}
				else
				{
					Cancel();
				}
			}
		}
		else
		{
			grab = null;
		}
	}

	private void Key(int key)
	{
		switch (key)
		{
		case 13:
			Done();
			break;
		case 27:
			Cancel();
			break;
		case 37:
			Nudge(-1, 0);
			break;
		case 38:
			Nudge(0, -1);
			break;
		case 39:
			Nudge(1, 0);
			break;
		case 40:
			Nudge(0, 1);
			break;
		}
	}

	private void Nudge(int dx, int dy)
	{
		if (!grab.HasValue)
		{
			double num = ArrangeRules.Nudge((GetKeyState(16) & 0x8000) != 0);
			var (x, y) = ArrangeRules.Held(view.Width, view.Height, view.Work, view.BlockWidth, view.BlockHeight, view.X + (double)dx * num, view.Y + (double)dy * num);
			view.MoveTo(new ArrangeSnap(x, y, Vertical: false, null));
		}
	}

	public void Done()
	{
		if (!over)
		{
			ClockPlace place = ArrangeRules.Share(view.Width, view.Height, view.X, view.Y);
			Log.Info($"arrange: the {((Kind == ArrangeKind.Clock) ? "clock" : "player")} kept at {place.X:0.###}, {place.Y:0.###}");
			End(delegate
			{
				keep(place);
			});
		}
	}

	public void Cancel()
	{
		if (!over)
		{
			Log.Info("arrange: cancelled");
			End(null);
		}
	}

	private void End(Action? then)
	{
		over = true;
		Dispose();
		then?.Invoke();
		ended();
	}

	public void Dispose()
	{
		over = true;
		try
		{
			view.Dispose();
		}
		catch (Exception ex)
		{
			Log.Warn("arrange: letting the pictures go (" + ex.Message + ")");
		}
		try
		{
			owned?.Dispose();
		}
		catch (Exception ex2)
		{
			Log.Warn("arrange: letting go (" + ex2.Message + ")");
		}
		try
		{
			target.Dispose();
		}
		catch (ObjectDisposedException)
		{
		}
		if (window.Gone)
		{
			window.Abandon();
		}
		else
		{
			window.Dispose();
		}
	}

	[DllImport("user32.dll", ExactSpelling = true)]
	private static extern short GetKeyState(int key);
}
