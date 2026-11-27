using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Runtime.InteropServices;
using Melora.Diagnostics;
using Melora.Lock;
using Melora.Platform;
using Melora.Rendering;
using Vortice.Direct2D1;
using Windows.UI;
using Windows.UI.Composition;
using Windows.UI.Composition.Desktop;

namespace Melora.App.Lock;

internal sealed class LockWindow : NativeWindow
{
	private readonly LockController owner;

	private readonly MonitorInfo monitor;

	private DesktopWindowTarget? target;

	private ContainerVisual? root;

	private ContainerVisual? painted;

	private ContainerVisual? over;

	private ContainerVisual? frame;

	private bool holding;

	private bool tracking;

	private const uint WM_CAPTURECHANGED = 533u;

	private const uint TME_LEAVE = 2u;

	public bool Main { get; }

	public MonitorInfo Monitor => monitor;

	public ContainerVisual? LiveHost { get; private set; }

	public double PixelsPerPoint { get; set; }

	public LockWindow(LockController owner, bool main, MonitorInfo monitor)
	{
		this.owner = owner;
		this.monitor = monitor;
		Main = main;
		PixelsPerPoint = monitor.Scale;
		Create(main ? "Melora.Lock" : "Melora.LockSide", 136315016u, 2147483648u, monitor.Bounds.Left, monitor.Bounds.Top, monitor.Bounds.Width, monitor.Bounds.Height, "Melora Lock");
	}

	public void Attach(Compositor compositor, ContainerVisual visual)
	{
		root = visual;
		target = CompositionHost.Attach(compositor, base.Handle, visual);
	}

	public void Paint(LockPainter painter, LockBackdropKind kind, Artwork? picture, bool quiet, double blur = 1.0)
	{
		float num = (float)monitor.Scale;
		float w = (float)monitor.Bounds.Width / num;
		float h = (float)monitor.Bounds.Height / num;
		Compositor compositor = painter.Compositor;
		if (frame == null)
		{
			frame = compositor.CreateContainerVisual();
			frame.Size = new Vector2(w, h);
			frame.Scale = new Vector3(num, num, 1f);
			LiveHost = compositor.CreateContainerVisual();
			LiveHost.Size = new Vector2(w, h);
			frame.Children.InsertAtTop(LiveHost);
			if (target == null)
			{
				Attach(compositor, frame);
			}
			else
			{
				target.Root = frame;
			}
		}
		bool live = kind == LockBackdropKind.Live;
		double darken = LockBackdrops.Darken(quiet);
		double num2 = LockBackdrops.BlurRadius(blur) * LockLayout.Zoom(w, h);
		SpriteVisual spriteVisual = compositor.CreateSpriteVisual();
		spriteVisual.Size = new Vector2(w, h);
		if (picture == null)
		{
			spriteVisual.Brush = compositor.CreateColorBrush(Color.FromArgb(byte.MaxValue, 0, 0, 0));
		}
		else
		{
			ID2D1Bitmap1 backdrop = painter.Backdrop(picture, w, h, num, num2, LockBackdrops.Saturation(kind, quiet), 0.16, live && painter.Frosts(num2));
			try
			{
				spriteVisual.Brush = painter.Brush(new Vector2(w, h), num, delegate(ID2D1DeviceContext ctx)
				{
					LockPainter.DrawBackdrop(ctx, backdrop, w, h, live ? 0.0 : darken);
				});
			}
			finally
			{
				if ((object)backdrop != null)
				{
					((IDisposable)backdrop).Dispose();
				}
			}
		}
		ContainerVisual containerVisual = compositor.CreateContainerVisual();
		containerVisual.Size = new Vector2(w, h);
		containerVisual.Children.InsertAtTop(spriteVisual);
		if (live)
		{
			frame.Children.InsertAtBottom(containerVisual);
		}
		else
		{
			frame.Children.InsertAtTop(containerVisual);
		}
		ContainerVisual containerVisual2 = null;
		if (live)
		{
			containerVisual2 = compositor.CreateContainerVisual();
			containerVisual2.Size = new Vector2(w, h);
			SpriteVisual spriteVisual2 = painter.Frost(new Vector2(w, h), num2);
			if ((object)spriteVisual2 != null)
			{
				containerVisual2.Children.InsertAtTop(spriteVisual2);
			}
			SpriteVisual spriteVisual3 = compositor.CreateSpriteVisual();
			spriteVisual3.Size = new Vector2(w, h);
			spriteVisual3.Brush = compositor.CreateColorBrush(Color.FromArgb((byte)Math.Round(darken * 255.0), 0, 0, 0));
			containerVisual2.Children.InsertAtTop(spriteVisual3);
			frame.Children.InsertAtTop(containerVisual2);
		}
		root = frame;
		Takeout(painted);
		Takeout(over);
		painted = containerVisual;
		over = containerVisual2;
	}

	private void Takeout(ContainerVisual? holder)
	{
		if (!(holder == null))
		{
			try
			{
				frame?.Children.Remove(holder);
			}
			catch (Exception ex) when (((ex is ObjectDisposedException || ex is ArgumentException) ? 1 : 0) != 0)
			{
			}
			Release(holder);
		}
	}

	private static void Release(ContainerVisual? holder)
	{
		if (holder == null)
		{
			return;
		}
		List<Visual> list;
		try
		{
			list = holder.Children.ToList();
		}
		catch (ObjectDisposedException)
		{
			return;
		}
		foreach (Visual item in list)
		{
			if (item is SpriteVisual { Brush: { } brush } spriteVisual)
			{
				try
				{
					spriteVisual.Brush = null;
				}
				catch (ObjectDisposedException)
				{
				}
				ICompositionSurface obj = (brush as CompositionSurfaceBrush)?.Surface;
				Let(brush);
				Let(obj as IDisposable);
			}
			Let(item);
		}
		Let(holder);
		static void Let(IDisposable? piece)
		{
			try
			{
				piece?.Dispose();
			}
			catch (ObjectDisposedException)
			{
			}
			catch (Exception ex4)
			{
				Log.Warn("Melora lock: letting go of a side picture (" + ex4.Message + ")");
			}
		}
	}

	public void Show()
	{
		Native.SetWindowPos(base.Handle, Native.HWND_TOPMOST, monitor.Bounds.Left, monitor.Bounds.Top, monitor.Bounds.Width, monitor.Bounds.Height, 80u);
		Native.ShowWindow(base.Handle, 4);
	}

	public (double X, double Y) ToDips(int x, int y)
	{
		return (X: (double)(x - monitor.Bounds.Left) / PixelsPerPoint, Y: (double)(y - monitor.Bounds.Top) / PixelsPerPoint);
	}

	protected override nint? OnMessage(uint msg, nint wParam, nint lParam)
	{
		switch (msg)
		{
		case 33u:
			return 3;
		case 513u:
			if (owner.Click(this, (double)Native.LoWord(lParam) / PixelsPerPoint, (double)Native.HiWord(lParam) / PixelsPerPoint, monitor.Bounds.Left + Native.LoWord(lParam), monitor.Bounds.Top + Native.HiWord(lParam)) && base.Handle != 0)
			{
				holding = true;
				Native.SetCapture(base.Handle);
			}
			return 0;
		case 512u:
			if (!tracking && base.Handle != 0)
			{
				Native.TRACKMOUSEEVENT e = new Native.TRACKMOUSEEVENT
				{
					cbSize = Marshal.SizeOf<Native.TRACKMOUSEEVENT>(),
					dwFlags = 2u,
					hwndTrack = base.Handle
				};
				tracking = Native.TrackMouseEvent(ref e);
			}
			owner.Moved(this, (double)Native.LoWord(lParam) / PixelsPerPoint, (double)Native.HiWord(lParam) / PixelsPerPoint);
			return 0;
		case 675u:
			tracking = false;
			if (!holding)
			{
				owner.Moved(this, null, null);
			}
			return 0;
		case 514u:
			if (holding)
			{
				holding = false;
				owner.Released(this, (double)Native.LoWord(lParam) / PixelsPerPoint, (double)Native.HiWord(lParam) / PixelsPerPoint);
				Native.ReleaseCapture();
			}
			return 0;
		case 533u:
			if (holding)
			{
				holding = false;
				owner.Released(this, null, null);
			}
			return 0;
		default:
			return null;
		}
	}

	public override void Dispose()
	{
		try
		{
			target?.Dispose();
		}
		catch (Exception ex)
		{
			Log.Warn("Melora lock: a window's picture (" + ex.Message + ")");
		}
		finally
		{
			target = null;
			root = null;
			Takeout(painted);
			Takeout(over);
			painted = (over = null);
			if (frame != null)
			{
				try
				{
					frame.Children.RemoveAll();
					LiveHost?.Dispose();
					frame.Dispose();
				}
				catch (ObjectDisposedException)
				{
				}
				frame = null;
				LiveHost = null;
			}
			base.Dispose();
		}
	}
}
