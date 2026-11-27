using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Melora.Diagnostics;
using Melora.Keys;
using Melora.Platform;
using Melora.Rendering;
using Melora.Rendering.M9;
using Vortice.Direct2D1;
using Windows.UI.Composition;

namespace Melora.App;

internal sealed class BuddyWindow : NativeWindow
{
	private const string ClassName = "Melora.Buddy";

	private const nuint HoldTimer = 1u;

	private const nuint GlideTimer = 2u;

	private const nuint PartyTimer = 3u;

	private const uint HoldMs = 180u;

	private const double GlideSeconds = 0.2;

	private const uint WM_CAPTURECHANGED = 533u;

	private readonly Graphics graphics;

	private readonly Sketch sketch;

	private readonly TypingSpeedModel model;

	private readonly Func<double> clock;

	private readonly ContainerVisual root;

	private readonly SpriteVisual picture;

	private CompositionTarget? target;

	private double scale = 1.0;

	private bool shown;

	private bool pressing;

	private bool lifted;

	private Native.POINT downAt;

	private Native.POINT grab;

	private Native.RECT at;

	private bool placing;

	private string region = "";

	private (double x, double y) glideFrom;

	private (double x, double y) glideTo;

	private bool gliding;

	private double glideStart;

	private double partyStart = double.NaN;

	public Action<double[]>? Moved { get; set; }

	public double Now => clock();

	public bool Shown => shown;

	public BuddyWindow(Graphics graphics, Fonts fonts, TypingSpeedModel model, Func<double> clock)
	{
		this.graphics = graphics;
		this.model = model;
		this.clock = clock;
		sketch = new Sketch(graphics, fonts);
		Compositor compositor = graphics.Compositor;
		root = compositor.CreateContainerVisual();
		picture = compositor.CreateSpriteVisual();
		picture.Size = BuddyPainter.Size;
		root.Children.InsertAtTop(picture);
		Create("Melora.Buddy", 136315016u, 2147483648u, 0, 0, 1, 1);
	}

	public void Show(double[]? origin)
	{
		if (shown && (pressing || gliding))
		{
			Draw(pressed: false);
			return;
		}
		IReadOnlyList<MonitorInfo> source = Monitors.All();
		MonitorInfo monitorInfo = null;
		(double, double) tuple = default((double, double));
		if (origin != null && origin.Length == 2)
		{
			double[] o = origin;
			monitorInfo = source.FirstOrDefault((MonitorInfo s) => BuddyPlace.Fits(o[0], o[1], ToBox(s.Work), s.Scale));
			tuple = (o[0], o[1]);
		}
		if (monitorInfo == null)
		{
			monitorInfo = Monitors.Primary();
			tuple = BuddyPlace.Corner(ToBox(monitorInfo.Work), monitorInfo.Scale);
		}
		Place(monitorInfo.Scale, tuple.Item1, tuple.Item2);
		if ((object)target == null)
		{
			target = CompositionHost.Attach(graphics.Compositor, base.Handle, root);
		}
		Draw(pressed: false);
		if (!shown)
		{
			Native.ShowWindow(base.Handle, 4);
			shown = true;
		}
	}

	public void Hide()
	{
		if (shown)
		{
			StopTimers();
			if (pressing)
			{
				pressing = false;
				lifted = false;
				model.Lifted = false;
				Native.ReleaseCapture();
			}
			Native.ShowWindow(base.Handle, 0);
			shown = false;
		}
	}

	public void Redraw(bool pressed = false)
	{
		if (shown)
		{
			Draw(pressed);
		}
	}

	public void Celebrate()
	{
		if (shown)
		{
			partyStart = Now;
			SetTimer(base.Handle, 3u, 16u, 0);
			Draw(pressed: false);
		}
	}

	private void Draw(bool pressed)
	{
		float jump = (double.IsNaN(partyStart) ? 0f : ((float)BuddyHop.At(Now - partyStart)));
		BuddyPainter.Frame frame = new BuddyPainter.Frame(pressed, jump);
		sketch.Scale = (float)scale;
		try
		{
			UpdateRegion();
			CompositionSurfaceBrush compositionSurfaceBrush = picture.Brush as CompositionSurfaceBrush;
			picture.Brush = sketch.Brush(BuddyPainter.Size, delegate(ID2D1DeviceContext ctx)
			{
				BuddyPainter.Draw(ctx, sketch, model, Now, frame);
			});
			if (compositionSurfaceBrush != null)
			{
				try
				{
					(compositionSurfaceBrush.Surface as IDisposable)?.Dispose();
					compositionSurfaceBrush.Dispose();
					return;
				}
				catch (Exception)
				{
					return;
				}
			}
		}
		catch (Exception e)
		{
			Log.Error("buddy: draw", e);
		}
	}

	private void Place(double newScale, double x, double y)
	{
		scale = newScale;
		int num = (int)Math.Ceiling((double)BuddyPainter.Size.X * scale);
		int num2 = (int)Math.Ceiling((double)BuddyPainter.Size.Y * scale);
		int num3 = (int)Math.Round(x);
		int num4 = (int)Math.Round(y);
		at = new Native.RECT
		{
			Left = num3,
			Top = num4,
			Right = num3 + num,
			Bottom = num4 + num2
		};
		root.Scale = new Vector3((float)scale, (float)scale, 1f);
		region = "";
		placing = true;
		try
		{
			Native.SetWindowPos(base.Handle, Native.HWND_TOPMOST, num3, num4, num, num2, 16u);
		}
		finally
		{
			placing = false;
		}
	}

	private void MoveTo(double x, double y)
	{
		int num = (int)Math.Round(x);
		int num2 = (int)Math.Round(y);
		at = new Native.RECT
		{
			Left = num,
			Top = num2,
			Right = num + at.Width,
			Bottom = num2 + at.Height
		};
		Native.SetWindowPos(base.Handle, Native.HWND_TOPMOST, num, num2, 0, 0, 17u);
	}

	private void UpdateRegion()
	{
		IReadOnlyList<(float, float, float, float)> readOnlyList = BuddyPainter.Parts(model, BuddyPainter.LabelWidth(sketch, model));
		string text = string.Join(";", readOnlyList.Select<(float, float, float, float), string>(((float l, float t, float r, float b) p) => $"{p.l:0},{p.t:0},{p.r:0},{p.b:0}")) + "@" + scale.ToString("0.###", CultureInfo.InvariantCulture);
		if (text == region)
		{
			return;
		}
		region = text;
		nint num = CreateRectRgn(0, 0, 0, 0);
		foreach (var item5 in readOnlyList)
		{
			float item = item5.Item1;
			float item2 = item5.Item2;
			float item3 = item5.Item3;
			float item4 = item5.Item4;
			nint num2 = CreateRectRgn((int)Math.Floor((double)item * scale), (int)Math.Floor((double)item2 * scale), (int)Math.Ceiling((double)item3 * scale), (int)Math.Ceiling((double)item4 * scale));
			CombineRgn(num, num, num2, 2);
			Native.DeleteObject(num2);
		}
		if (Native.SetWindowRgn(base.Handle, num, redraw: true) == 0)
		{
			Native.DeleteObject(num);
		}
	}

	protected override nint? OnMessage(uint msg, nint wParam, nint lParam)
	{
		switch (msg)
		{
		case 33u:
			return 3;
		case 513u:
			StopGlide();
			pressing = true;
			lifted = false;
			Native.GetCursorPos(out downAt);
			Native.SetCapture(base.Handle);
			SetTimer(base.Handle, 1u, 180u, 0);
			return 0;
		case 512u:
		{
			if (!pressing)
			{
				break;
			}
			Native.GetCursorPos(out var p);
			if (!lifted)
			{
				double num = p.X - downAt.X;
				double num2 = p.Y - downAt.Y;
				if (Math.Sqrt(num * num + num2 * num2) <= 3.0 * scale)
				{
					return 0;
				}
				Lift();
			}
			MoveTo(p.X - grab.X, p.Y - grab.Y);
			return 0;
		}
		case 514u:
			if (pressing)
			{
				Drop();
				Native.ReleaseCapture();
				return 0;
			}
			break;
		case 533u:
			if (pressing)
			{
				Drop();
				return 0;
			}
			break;
		case 275u:
			OnTimer((nuint)wParam);
			return 0;
		case 736u:
		{
			double num3 = (double)(wParam & 0xFFFF) / 96.0;
			if (placing || num3 <= 0.0 || Math.Abs(num3 - scale) < 0.001)
			{
				return 0;
			}
			if (lifted)
			{
				grab = new Native.POINT
				{
					X = (int)Math.Round((double)grab.X * num3 / scale),
					Y = (int)Math.Round((double)grab.Y * num3 / scale)
				};
			}
			Place(num3, at.Left, at.Top);
			if (shown)
			{
				Draw(pressed: false);
			}
			return 0;
		}
		case 126u:
			if (shown && !pressing)
			{
				Box box = new Box(at.Left, at.Top, at.Right, at.Bottom);
				if (!Monitors.All().Any((MonitorInfo m) => ToBox(m.Bounds).Intersects(box)))
				{
					Show(null);
				}
			}
			return null;
		}
		return null;
	}

	private void OnTimer(nuint id)
	{
		ulong num = id;
		ulong num2 = num - 1;
		if (num2 > 2)
		{
			return;
		}
		switch (num2)
		{
		case 0uL:
			KillTimer(base.Handle, 1u);
			if (pressing && !lifted)
			{
				Lift();
			}
			break;
		case 1uL:
		{
			double num3 = Math.Min(1.0, (Now - glideStart) / 0.2);
			double num4 = ((num3 < 0.5) ? (2.0 * num3 * num3) : (1.0 - Math.Pow(-2.0 * num3 + 2.0, 2.0) / 2.0));
			MoveTo(glideFrom.x + (glideTo.x - glideFrom.x) * num4, glideFrom.y + (glideTo.y - glideFrom.y) * num4);
			if (num3 >= 1.0)
			{
				StopGlide();
			}
			break;
		}
		case 2uL:
			if (Now - partyStart > 1.35)
			{
				KillTimer(base.Handle, 3u);
				partyStart = double.NaN;
			}
			if (shown)
			{
				Draw(pressed: false);
			}
			break;
		}
	}

	private void Lift()
	{
		KillTimer(base.Handle, 1u);
		if (!lifted)
		{
			Native.GetCursorPos(out var p);
			grab = new Native.POINT
			{
				X = p.X - at.Left,
				Y = p.Y - at.Top
			};
			lifted = true;
			model.Lifted = true;
			Draw(pressed: false);
		}
	}

	private void Drop()
	{
		if (!pressing)
		{
			return;
		}
		KillTimer(base.Handle, 1u);
		pressing = false;
		if (lifted)
		{
			lifted = false;
			model.Lifted = false;
			Draw(pressed: false);
			Box box = new Box(at.Left, at.Top, at.Right, at.Bottom);
			(double x, double y) centre = (x: (box.Left + box.Right) / 2.0, y: (box.Top + box.Bottom) / 2.0);
			IReadOnlyList<MonitorInfo> source = Monitors.All();
			MonitorInfo monitorInfo = source.FirstOrDefault((MonitorInfo m) => centre.x >= (double)m.Bounds.Left && centre.x < (double)m.Bounds.Right && centre.y >= (double)m.Bounds.Top && centre.y < (double)m.Bounds.Bottom) ?? source.OrderBy((MonitorInfo m) => Distance(ToBox(m.Bounds), centre)).FirstOrDefault() ?? Monitors.Primary();
			(double, double) tuple = BuddyPlace.Clamp(at.Left, at.Top, ToBox(monitorInfo.Work), scale);
			if (Math.Abs(tuple.Item1 - (double)at.Left) >= 1.0 || Math.Abs(tuple.Item2 - (double)at.Top) >= 1.0)
			{
				glideFrom = (x: at.Left, y: at.Top);
				glideTo = (x: tuple.Item1, y: tuple.Item2);
				glideStart = Now;
				gliding = true;
				SetTimer(base.Handle, 2u, 16u, 0);
			}
			Moved?.Invoke(new double[2]
			{
				Math.Round(tuple.Item1),
				Math.Round(tuple.Item2)
			});
		}
	}

	private void StopGlide()
	{
		if (gliding)
		{
			gliding = false;
			KillTimer(base.Handle, 2u);
			MoveTo(glideTo.x, glideTo.y);
		}
	}

	private void StopTimers()
	{
		KillTimer(base.Handle, 1u);
		StopGlide();
		KillTimer(base.Handle, 3u);
		partyStart = double.NaN;
	}

	private static Box ToBox(Native.RECT r)
	{
		return new Box(r.Left, r.Top, r.Right, r.Bottom);
	}

	private static double Distance(Box b, (double x, double y) p)
	{
		double num = Math.Max(0.0, Math.Max(b.Left - p.x, p.x - b.Right));
		double num2 = Math.Max(0.0, Math.Max(b.Top - p.y, p.y - b.Bottom));
		return num * num + num2 * num2;
	}

	public override void Dispose()
	{
		if (base.Handle != 0)
		{
			StopTimers();
		}
		base.Dispose();
	}

	[DllImport("gdi32.dll", ExactSpelling = true)]
	private static extern nint CreateRectRgn(int l, int t, int r, int b);

	[DllImport("gdi32.dll", ExactSpelling = true)]
	private static extern int CombineRgn(nint dest, nint a, nint b, int mode);

	[DllImport("user32.dll", ExactSpelling = true)]
	private static extern nuint SetTimer(nint hwnd, nuint id, uint ms, nint proc);

	[SkipLocalsInit]
	[return: MarshalAs(UnmanagedType.Bool)]
	private static bool KillTimer(nint hwnd, nuint id)
	{
		return __PInvoke(hwnd, id) != 0;
		[DllImport("user32.dll", EntryPoint = "KillTimer", ExactSpelling = true)]
		static extern int __PInvoke(nint __hwnd_native, nuint __id_native);
	}
}
