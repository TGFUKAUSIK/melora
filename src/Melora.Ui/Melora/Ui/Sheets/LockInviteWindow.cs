using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.Win32;
using Melora.Diagnostics;
using Melora.Localization;
using Melora.Platform;
using Melora.Ui.Mini;
using WinRT.Interop;
using Windows.Foundation;
using Windows.Graphics;

namespace Melora.Ui.Sheets;

public sealed class LockInviteWindow : Window
{
	private struct Point
	{
		public int X;

		public int Y;

		public Point(int x, int y)
		{
			X = x;
			Y = y;
		}
	}

	public static readonly Size Size = new Size(400f, 170f);

	private readonly Grid root = new Grid
	{
		Background = Look.Brush(Look.White(1.0))
	};

	private readonly DispatcherTimerLike hideLater;

	private Grid michael;

	private Grid bubble;

	private readonly List<Storyboard> pressing = new List<Storyboard>();

	private double scale = 1.0;

	public bool Shown { get; private set; }

	private static string L(string key)
	{
		return Strings.Get("Invite." + key);
	}

	public LockInviteWindow()
	{
		if (base.AppWindow.Presenter is OverlappedPresenter overlappedPresenter)
		{
			overlappedPresenter.SetBorderAndTitleBar(hasBorder: false, hasTitleBar: false);
			overlappedPresenter.IsResizable = false;
			overlappedPresenter.IsMaximizable = false;
			overlappedPresenter.IsMinimizable = false;
			overlappedPresenter.IsAlwaysOnTop = true;
		}
		base.AppWindow.IsShownInSwitchers = false;
		base.Title = "Melora";
		base.Content = root;
		hideLater = new DispatcherTimerLike(TimeSpan.FromSeconds(150L), ShapedWindow.Guarded("lock invite: time up", Hide));
		DispatcherQueue queue = base.DispatcherQueue;
		SystemEvents.SessionSwitch += delegate(object _, SessionSwitchEventArgs e)
		{
			try
			{
				if (e.Reason == SessionSwitchReason.SessionLock)
				{
					queue.TryEnqueue(Hide);
				}
			}
			catch (Exception ex)
			{
				Log.Warn("ui: lock invite on lock: " + ex.Message);
			}
		};
		App.IslandSeen += delegate(string what)
		{
			ShapedWindow.Guarded("lock invite: Melora lock", delegate
			{
				if (what == "MeloraLock")
				{
					Hide();
				}
			})();
		};
	}

	public void Show(int[]? anchor, bool music, string? keys)
	{
		Build(music, keys);
		MonitorInfo monitorInfo = ((anchor != null) ? (Monitors.All().FirstOrDefault((MonitorInfo m) => m.Bounds.Left <= anchor[0] && anchor[0] < m.Bounds.Right && m.Bounds.Top <= anchor[1] && anchor[1] < m.Bounds.Bottom) ?? Monitors.Primary()) : Monitors.Primary());
		scale = monitorInfo.Scale;
		int num = (int)Math.Round(Size.Width * scale);
		int num2 = (int)Math.Round(Size.Height * scale);
		Native.RECT work = monitorInfo.Work;
		int num3 = Math.Min(((anchor != null) ? (anchor[0] + anchor[2]) : work.Right) + (int)(40.0 * scale), work.Right - (int)(8.0 * scale));
		int y = ((anchor != null && anchor[1] < work.Top + work.Height / 2) ? (work.Top + (int)(4.0 * scale)) : (work.Bottom - num2 - (int)(4.0 * scale)));
		ShapedWindow.Frameless(WindowNative.GetWindowHandle(this));
		base.AppWindow.MoveAndResize(new RectInt32(num3 - num, y, num, num2));
		root.Opacity = 0.0;
		base.AppWindow.Show(activateWindow: false);
		Shown = true;
		Kit.Fade(root, 1.0, 0.3);
		hideLater.Restart();
	}

	public void Hide()
	{
		if (Shown)
		{
			Shown = false;
			hideLater.Stop();
			StopPressing();
			base.AppWindow.Hide();
			((App)Application.Current).WindowClosed();
		}
	}

	private void StopPressing()
	{
		foreach (Storyboard item in pressing)
		{
			item.Stop();
		}
		pressing.Clear();
	}

	private void Build(bool music, string? keys)
	{
		StopPressing();
		root.Children.Clear();
		root.Children.Add(Row(music, keys, ShapedWindow.Guarded("lock invite: not now", Hide), pressing, out michael, out bubble));
		bubble.SizeChanged += delegate
		{
			if (bubble.ActualWidth > 0.0 && michael.ActualWidth > 0.0)
			{
				Shape();
			}
		};
	}

	internal static Grid Posed(bool music, string? keys)
	{
		Grid grid;
		Grid grid2;
		StackPanel item = Row(music, keys, delegate
		{
		}, null, out grid, out grid2);
		grid.CornerRadius = new CornerRadius(13.92);
		return new Grid
		{
			Width = Size.Width,
			Height = Size.Height,
			Children = { (UIElement)item }
		};
	}

	private static StackPanel Row(bool music, string? keys, Action notNow, List<Storyboard>? pressing, out Grid michael, out Grid bubble)
	{
		StackPanel obj = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			Spacing = 10.0,
			HorizontalAlignment = HorizontalAlignment.Right,
			VerticalAlignment = VerticalAlignment.Bottom,
			Margin = new Thickness(0.0, 0.0, 12.0, 0.0)
		};
		michael = new Grid
		{
			Background = Look.Brush(Keycap.Graphite.Side),
			VerticalAlignment = VerticalAlignment.Bottom
		};
		michael.Children.Add(Keycap.Make(Keycap.Graphite, 58.0, BuddyMood.Celebrating, new Windows.Foundation.Point(1.2, -0.3)));
		obj.Children.Add(michael);
		StackPanel stackPanel = new StackPanel
		{
			Spacing = 8.0,
			Padding = new Thickness(14.0),
			Width = 290.0
		};
		stackPanel.Children.Add(Kit.Text(L("Title"), 13.0, Kit.Semibold, Look.Brush(Look.Black(0.85))));
		string key = ((keys != null) ? (music ? "Music" : "NoMusic") : (music ? "Tray" : "TrayNoMusic"));
		stackPanel.Children.Add(Kit.Text(L(key), 12.5, Kit.Regular, Look.Brush(Look.Black(0.75)), wrap: true));
		Grid grid = new Grid();
		if (keys != null)
		{
			grid.Children.Add(ShortcutKeys(keys.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries), pressing));
		}
		TextBlock textBlock = Kit.Text(L("NotNow"), 11.5, Kit.Regular, Look.Brush(Look.Black(0.45)));
		textBlock.VerticalAlignment = VerticalAlignment.Center;
		grid.Children.Add(Kit.Tap(new Border
		{
			Child = textBlock,
			HorizontalAlignment = HorizontalAlignment.Right
		}, notNow));
		stackPanel.Children.Add(grid);
		bubble = new Grid
		{
			VerticalAlignment = VerticalAlignment.Bottom
		};
		bubble.Children.Add(MiniShell.Bubble());
		bubble.Children.Add(stackPanel);
		obj.Children.Add(bubble);
		return obj;
	}

	private static StackPanel ShortcutKeys(string[] keys, List<Storyboard>? pressing)
	{
		StackPanel stackPanel = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			Spacing = 5.0,
			Padding = new Thickness(0.0, 0.0, 0.0, 2.5)
		};
		for (int i = 0; i < keys.Length; i++)
		{
			TextBlock textBlock = Kit.Text(keys[i], (keys[i].Length > 1) ? 12 : 14, Kit.Semibold, Look.Brush(Look.Black(0.75)));
			textBlock.FontFamily = new FontFamily("ms-appx:///Assets/Fonts/Nunito.ttf#Nunito");
			textBlock.HorizontalAlignment = HorizontalAlignment.Center;
			textBlock.VerticalAlignment = VerticalAlignment.Center;
			TranslateTransform translateTransform = new TranslateTransform();
			Grid grid = new Grid
			{
				Width = ((keys[i].Length > 1) ? 40 : 30),
				Height = 27.0
			};
			grid.Children.Add(new Border
			{
				CornerRadius = new CornerRadius(6.0),
				Background = Look.Brush(Look.Gray(0.68)),
				Margin = new Thickness(0.0, 2.5, 0.0, -2.5)
			});
			Border item = new Border
			{
				Height = 27.0,
				VerticalAlignment = VerticalAlignment.Top,
				CornerRadius = new CornerRadius(6.0),
				Background = new LinearGradientBrush
				{
					StartPoint = new Windows.Foundation.Point(0f, 0f),
					EndPoint = new Windows.Foundation.Point(0f, 1f),
					GradientStops = 
					{
						new GradientStop
						{
							Color = Look.Gray(0.97),
							Offset = 0.0
						},
						new GradientStop
						{
							Color = Look.Gray(0.9),
							Offset = 1.0
						}
					}
				},
				RenderTransform = translateTransform,
				Child = textBlock
			};
			grid.Children.Add(item);
			stackPanel.Children.Add(grid);
			if (pressing == null)
			{
				continue;
			}
			DoubleAnimationUsingKeyFrames doubleAnimationUsingKeyFrames = new DoubleAnimationUsingKeyFrames
			{
				RepeatBehavior = RepeatBehavior.Forever,
				Duration = TimeSpan.FromSeconds(2.6)
			};
			doubleAnimationUsingKeyFrames.KeyFrames.Add(new DiscreteDoubleKeyFrame
			{
				KeyTime = TimeSpan.Zero,
				Value = 0.0
			});
			doubleAnimationUsingKeyFrames.KeyFrames.Add(new DiscreteDoubleKeyFrame
			{
				KeyTime = TimeSpan.FromSeconds((double)i * 0.22),
				Value = 0.0
			});
			doubleAnimationUsingKeyFrames.KeyFrames.Add(new EasingDoubleKeyFrame
			{
				KeyTime = TimeSpan.FromSeconds((double)i * 0.22 + 0.09),
				Value = 2.0,
				EasingFunction = new BackEase
				{
					Amplitude = 0.3
				}
			});
			doubleAnimationUsingKeyFrames.KeyFrames.Add(new DiscreteDoubleKeyFrame
			{
				KeyTime = TimeSpan.FromSeconds(1.3),
				Value = 2.0
			});
			doubleAnimationUsingKeyFrames.KeyFrames.Add(new EasingDoubleKeyFrame
			{
				KeyTime = TimeSpan.FromSeconds(1.39),
				Value = 0.0,
				EasingFunction = new BackEase
				{
					Amplitude = 0.3
				}
			});
			Storyboard.SetTarget(doubleAnimationUsingKeyFrames, translateTransform);
			Storyboard.SetTargetProperty(doubleAnimationUsingKeyFrames, "Y");
			Storyboard sb = new Storyboard();
			sb.Children.Add(doubleAnimationUsingKeyFrames);
			pressing.Add(sb);
			grid.Loaded += delegate
			{
				if (pressing.Contains(sb))
				{
					sb.Begin();
				}
			};
		}
		return stackPanel;
	}

	private void Shape()
	{
		nint windowHandle = WindowNative.GetWindowHandle(this);
		ShapedWindow.Frameless(windowHandle);
		Rect value = michael.TransformToVisual(root).TransformBounds(new Rect(0.0, 0.0, michael.ActualWidth, michael.ActualHeight));
		Rect value2 = bubble.TransformToVisual(root).TransformBounds(new Rect(0.0, 0.0, bubble.ActualWidth, bubble.ActualHeight));
		nint num = CreateRoundRectRgn(P(value.Left), P(value.Top), P(value.Right), P(value.Bottom), P(27.84), P(27.84));
		nint num2 = CreateRoundRectRgn(P(value2.Left), P(value2.Top), P(value2.Right) + 1, P(value2.Bottom) + 1, P(28.0), P(28.0));
		CombineRgn(num, num, num2, 2);
		DeleteObject(num2);
		nint num3 = CreatePolygonRgn(new Point[3]
		{
			new Point(P(value2.Left + 2.0), P(value2.Bottom - 22.0)),
			new Point(P(value2.Left - 7.0), P(value2.Bottom - 9.0)),
			new Point(P(value2.Left + 9.0), P(value2.Bottom - 12.0))
		}, 3, 1);
		CombineRgn(num, num, num3, 2);
		DeleteObject(num3);
		int num4 = SetWindowRgn(windowHandle, num, redraw: true);
		if (num4 == 0)
		{
			DeleteObject(num);
		}
		Log.Info($"ui: lock invite shaped: michael {value}, bubble {value2}, window {base.AppWindow.Position.X},{base.AppWindow.Position.Y} {base.AppWindow.Size.Width}x{base.AppWindow.Size.Height}, region set {num4}, visible {base.AppWindow.IsVisible}");
		int P(double v)
		{
			return (int)Math.Round(v * scale);
		}
	}

	[DllImport("gdi32.dll", ExactSpelling = true)]
	private static extern nint CreateRoundRectRgn(int left, int top, int right, int bottom, int widthEllipse, int heightEllipse);

	[SkipLocalsInit]
	private unsafe static nint CreatePolygonRgn([In] Point[] points, int count, int fillMode)
	{
		nint result;
		fixed (Point* ptr = &ArrayMarshaller<Point, Point>.ManagedToUnmanagedIn.GetPinnableReference(points))
		{
			void* _points_native = ptr;
			result = __PInvoke((Point*)_points_native, count, fillMode);
		}
		return result;
		[DllImport("gdi32.dll", EntryPoint = "CreatePolygonRgn", ExactSpelling = true)]
		static extern unsafe nint __PInvoke(Point* __points_native, int __count_native, int __fillMode_native);
	}

	[DllImport("gdi32.dll", ExactSpelling = true)]
	private static extern int CombineRgn(nint dest, nint a, nint b, int mode);

	[SkipLocalsInit]
	[return: MarshalAs(UnmanagedType.Bool)]
	private static bool DeleteObject(nint handle)
	{
		return __PInvoke(handle) != 0;
		[DllImport("gdi32.dll", EntryPoint = "DeleteObject", ExactSpelling = true)]
		static extern int __PInvoke(nint __handle_native);
	}

	[SkipLocalsInit]
	private static int SetWindowRgn(nint hwnd, nint region, [MarshalAs(UnmanagedType.Bool)] bool redraw)
	{
		int _redraw_native = (redraw ? 1 : 0);
		return __PInvoke(hwnd, region, _redraw_native);
		[DllImport("user32.dll", EntryPoint = "SetWindowRgn", ExactSpelling = true)]
		static extern int __PInvoke(nint __hwnd_native, nint __region_native, int __redraw_native);
	}
}
