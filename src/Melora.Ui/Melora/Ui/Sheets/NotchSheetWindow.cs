using System;
using System.Linq;
using Microsoft.UI;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Melora.Animation;
using Melora.Platform;
using Melora.Ui.Mini;
using WinRT.Interop;
using Windows.Foundation;
using Windows.Graphics;
using Windows.System;

namespace Melora.Ui.Sheets;

public sealed class NotchSheetWindow : Window
{
	private static readonly Spring Grow = new Spring(0.5, 0.84);

	private readonly Grid root = new Grid
	{
		Background = new SolidColorBrush(Colors.Black)
	};

	private readonly ContentControl keys = new ContentControl
	{
		Background = new SolidColorBrush(Colors.Black),
		IsTabStop = true,
		UseSystemFocusVisuals = false,
		HorizontalContentAlignment = HorizontalAlignment.Stretch,
		VerticalContentAlignment = VerticalAlignment.Stretch
	};

	private Microsoft.UI.Dispatching.DispatcherQueueTimer? hiding;

	private readonly Border sheet;

	private readonly Grid inside;

	private readonly ScaleTransform insideScale = new ScaleTransform();

	private Size size;

	private Size notch = new Size(185f, 32f);

	private int[]? anchor;

	private double scale = 1.0;

	private DateTime movingUntil;

	private bool shaping;

	private bool shown;

	public bool Shown
	{
		get
		{
			return shown;
		}
		private set
		{
			shown = value;
			(Application.Current as App)?.NotchSheetUp(this, value);
		}
	}

	private nint Hwnd => WindowNative.GetWindowHandle(this);

	public event Action? Closed_;

	public NotchSheetWindow(Size size)
	{
		this.size = size;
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
		sheet = new Border
		{
			Background = new SolidColorBrush(Colors.Black),
			HorizontalAlignment = HorizontalAlignment.Center,
			VerticalAlignment = VerticalAlignment.Top
		};
		inside = new Grid
		{
			HorizontalAlignment = HorizontalAlignment.Center,
			VerticalAlignment = VerticalAlignment.Top,
			RenderTransform = insideScale,
			RenderTransformOrigin = new Point(0.5, 0.0)
		};
		root.RequestedTheme = ElementTheme.Dark;
		root.Children.Add(sheet);
		root.Children.Add(inside);
		Action close = ShapedWindow.Guarded("sheet: close", Close_);
		keys.KeyDown += delegate(object _, KeyRoutedEventArgs e)
		{
			if (e.Key == VirtualKey.Escape)
			{
				e.Handled = true;
				close();
			}
		};
		keys.Content = root;
		base.Content = keys;
		base.AppWindow.Closing += delegate(AppWindow _, AppWindowClosingEventArgs e)
		{
			e.Cancel = true;
			close();
		};
	}

	public void SetContent(UIElement content)
	{
		inside.Children.Clear();
		inside.Children.Add(Column(content, size, notch.Height, Close_));
	}

	private static Grid Column(UIElement content, Size size, double notchHeight, Action close)
	{
		Grid obj = new Grid
		{
			Width = size.Width,
			Height = size.Height,
			RowDefinitions = 
			{
				new RowDefinition
				{
					Height = GridLength.Auto
				},
				new RowDefinition
				{
					Height = new GridLength(1.0, GridUnitType.Star)
				}
			}
		};
		Border e = new Border
		{
			Width = 24.0,
			Height = 24.0,
			CornerRadius = new CornerRadius(12.0),
			Background = Look.Brush(Look.White(0.12)),
			HorizontalAlignment = HorizontalAlignment.Right,
			Margin = new Thickness(0.0, notchHeight + 8.0, 18.0, 0.0),
			Child = Kit.Icon("xmark", 10.0, Look.Brush(Look.White(0.7)))
		};
		obj.Children.Add(Kit.Tap(e, ShapedWindow.Guarded("sheet: close", close)));
		Grid.SetRow((FrameworkElement)content, 1);
		obj.Children.Add(content);
		return obj;
	}

	internal static Grid Posed(UIElement content, Size size)
	{
		return new Grid
		{
			Width = size.Width,
			Height = size.Height,
			HorizontalAlignment = HorizontalAlignment.Center,
			VerticalAlignment = VerticalAlignment.Top,
			RequestedTheme = ElementTheme.Dark,
			Children = 
			{
				(UIElement)new Border
				{
					Background = new SolidColorBrush(Colors.Black),
					CornerRadius = new CornerRadius(0.0, 0.0, 42.0, 42.0)
				},
				(UIElement)Column(content, size, 32.0, delegate
				{
				})
			}
		};
	}

	public void Open(int[]? anchor)
	{
		Open(anchor, activate: true);
	}

	internal void Open(int[]? anchor, bool activate)
	{
		this.anchor = anchor;
		if (Shown)
		{
			if (activate)
			{
				Activate();
			}
			return;
		}
		Microsoft.UI.Dispatching.DispatcherQueueTimer? dispatcherQueueTimer = hiding;
		if ((object)dispatcherQueueTimer != null && dispatcherQueueTimer.IsRunning)
		{
			hiding.Stop();
			Place();
			Activate();
			Native.SetForegroundWindow(Hwnd);
			Shown = true;
			HoldKeys();
			Animate(expanded: true);
			return;
		}
		Place();
		sheet.Width = notch.Width;
		sheet.Height = notch.Height;
		sheet.CornerRadius = new CornerRadius(0.0, 0.0, notch.Height * 0.45, notch.Height * 0.45);
		inside.Opacity = 0.0;
		ScaleTransform scaleTransform = insideScale;
		double scaleX = (insideScale.ScaleY = 0.5);
		scaleTransform.ScaleX = scaleX;
		Shape(notch.Width, notch.Height, notch.Height * 0.45);
		base.AppWindow.Show(activate);
		ShapedWindow.Frameless(Hwnd);
		if (activate)
		{
			Activate();
			Native.SetForegroundWindow(Hwnd);
		}
		Shown = true;
		HoldKeys();
		Animate(expanded: true);
	}

	private void HoldKeys()
	{
		if (!(root.XamlRoot != null) || !(FocusManager.GetFocusedElement(root.XamlRoot) is DependencyObject dependencyObject) || !(dependencyObject != keys))
		{
			keys.Focus(FocusState.Programmatic);
		}
	}

	public void Close_()
	{
		if (!Shown)
		{
			return;
		}
		Shown = false;
		Animate(expanded: false);
		if (hiding == null)
		{
			hiding = base.DispatcherQueue.CreateTimer();
			hiding.Interval = TimeSpan.FromSeconds(0.45);
			hiding.IsRepeating = false;
			hiding.Tick += delegate
			{
				ShapedWindow.Guarded("sheet: hide", delegate
				{
					hiding.Stop();
					if (!Shown)
					{
						base.AppWindow.Hide();
						this.Closed_?.Invoke();
					}
				})();
			};
		}
		hiding.Stop();
		hiding.Start();
	}

	public void KeepOnTop(bool on)
	{
		if (base.AppWindow.Presenter is OverlappedPresenter overlappedPresenter && overlappedPresenter.IsAlwaysOnTop != on)
		{
			overlappedPresenter.IsAlwaysOnTop = on;
		}
	}

	public void Resize(Size to)
	{
		bool flag = to.Height >= size.Height && to.Width >= size.Width;
		size = to;
		if (inside.Children.FirstOrDefault() is Grid grid)
		{
			grid.Width = to.Width;
			grid.Height = to.Height;
		}
		if (!Shown)
		{
			return;
		}
		if (flag)
		{
			Place();
		}
		Spring(sheet, "Width", sheet.ActualWidth, to.Width);
		Spring(sheet, "Height", sheet.ActualHeight, to.Height);
		Moving();
		if (!flag)
		{
			Microsoft.UI.Dispatching.DispatcherQueueTimer later = base.DispatcherQueue.CreateTimer();
			later.Interval = TimeSpan.FromSeconds(0.45);
			later.IsRepeating = false;
			later.Tick += delegate
			{
				later.Stop();
				Place();
			};
			later.Start();
		}
	}

	private void Animate(bool expanded)
	{
		double to = (expanded ? size.Width : notch.Width);
		double to2 = (expanded ? size.Height : notch.Height);
		sheet.CornerRadius = (expanded ? new CornerRadius(0.0, 0.0, 42.0, 42.0) : new CornerRadius(0.0, 0.0, notch.Height * 0.45, notch.Height * 0.45));
		Spring(sheet, "Width", double.IsNaN(sheet.Width) ? notch.Width : sheet.ActualWidth, to);
		Spring(sheet, "Height", double.IsNaN(sheet.Height) ? notch.Height : sheet.ActualHeight, to2);
		Spring(insideScale, "ScaleX", insideScale.ScaleX, expanded ? 1.0 : 0.5);
		Spring(insideScale, "ScaleY", insideScale.ScaleY, expanded ? 1.0 : 0.5);
		Spring(inside, "Opacity", inside.Opacity, expanded ? 1 : 0, clamp: true);
		Moving();
	}

	private void Moving()
	{
		movingUntil = DateTime.UtcNow + TimeSpan.FromSeconds(1.25);
		if (!shaping)
		{
			shaping = true;
			CompositionTarget.Rendering += FollowSheet;
		}
	}

	private void FollowSheet(object? sender, object e)
	{
		double bottomLeft = sheet.CornerRadius.BottomLeft;
		Shape(sheet.ActualWidth, sheet.ActualHeight, bottomLeft);
		if (!(DateTime.UtcNow < movingUntil))
		{
			CompositionTarget.Rendering -= FollowSheet;
			shaping = false;
		}
	}

	private void Shape(double w, double h, double corner)
	{
		if (!(w <= 0.0) && !(h <= 0.0))
		{
			int num = (int)Math.Round(size.Width * scale);
			int num2 = (int)Math.Round(w * scale);
			int num3 = (int)Math.Round(h * scale);
			int num4 = (int)Math.Round(corner * scale);
			int num5 = (num - num2) / 2;
			ShapedWindow.SetRegion(Hwnd, ShapedWindow.CreateRoundRectRgn(num5, -2 * num4 - 2, num5 + num2 + 1, num3 + 1, 2 * num4, 2 * num4));
		}
	}

	private static void Spring(DependencyObject target, string property, double from, double to, bool clamp = false)
	{
		DoubleAnimationUsingKeyFrames doubleAnimationUsingKeyFrames = new DoubleAnimationUsingKeyFrames
		{
			EnableDependentAnimation = true
		};
		double y = from - to;
		double num = Math.Min(Grow.SettleTime(y, 0.0), 1.2);
		for (double num2 = 0.0; num2 <= num; num2 += 1.0 / 60.0)
		{
			double num3 = to + Grow.At(num2, y, 0.0).Offset;
			doubleAnimationUsingKeyFrames.KeyFrames.Add(new LinearDoubleKeyFrame
			{
				KeyTime = TimeSpan.FromSeconds(num2),
				Value = (clamp ? Math.Clamp(num3, 0.0, 1.0) : num3)
			});
		}
		doubleAnimationUsingKeyFrames.KeyFrames.Add(new LinearDoubleKeyFrame
		{
			KeyTime = TimeSpan.FromSeconds(num + 1.0 / 60.0),
			Value = to
		});
		Storyboard.SetTarget(doubleAnimationUsingKeyFrames, target);
		Storyboard.SetTargetProperty(doubleAnimationUsingKeyFrames, property);
		Storyboard storyboard = new Storyboard();
		storyboard.Children.Add(doubleAnimationUsingKeyFrames);
		storyboard.Begin();
	}

	private void Place()
	{
		PointInt32 at = ((anchor != null) ? new PointInt32(anchor[0] + anchor[2] / 2, anchor[1]) : new PointInt32(0, 0));
		MonitorInfo monitorInfo = Monitors.All().FirstOrDefault((MonitorInfo m) => m.Bounds.Left <= at.X && at.X < m.Bounds.Right && m.Bounds.Top <= at.Y && at.Y < m.Bounds.Bottom) ?? Monitors.Primary();
		scale = monitorInfo.Scale;
		if (anchor != null)
		{
			notch = new Size((double)anchor[2] / scale, (double)anchor[3] / scale);
		}
		int num = (int)Math.Round(size.Width * scale);
		int height = (int)Math.Round(size.Height * scale);
		int num2 = ((anchor != null) ? (anchor[0] + anchor[2] / 2) : (monitorInfo.Bounds.Left + monitorInfo.Bounds.Width / 2));
		int y = ((anchor != null) ? anchor[1] : (monitorInfo.Bounds.Top + monitorInfo.TopTaskbar));
		ShapedWindow.Frameless(Hwnd);
		base.AppWindow.MoveAndResize(new RectInt32(num2 - num / 2, y, num, height));
	}
}
