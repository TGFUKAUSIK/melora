using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Microsoft.UI;
using Microsoft.UI.Composition;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Hosting;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Melora.Diagnostics;
using Melora.Localization;
using Melora.Platform;
using Melora.Taskbar;
using Melora.Ui.Mini;
using WinRT.Interop;
using Windows.Foundation;
using Windows.Graphics;
using Windows.System;

namespace Melora.Ui;

public sealed class MixerWindow : Window
{
	public const double Width = 320.0;

	private const double MaxHeight = 560.0;

	private readonly Grid root;

	private readonly MixerView view;

	private readonly StackPanel body;

	private int[]? anchor;

	private long hiddenByClickAt = -10000L;

	private PointInt32 slideFrom;

	private PointInt32 slideTo;

	private long slideStart;

	private bool sliding;

	public bool Shown { get; private set; }

	private bool MenuOpen
	{
		get
		{
			XamlRoot xamlRoot = root.XamlRoot;
			if ((object)xamlRoot != null)
			{
				return VisualTreeHelper.GetOpenPopupsForXamlRoot(xamlRoot).Count > 0;
			}
			return false;
		}
	}

	public MixerWindow()
	{
		if (base.AppWindow.Presenter is OverlappedPresenter overlappedPresenter)
		{
			overlappedPresenter.SetBorderAndTitleBar(hasBorder: true, hasTitleBar: false);
			overlappedPresenter.IsResizable = false;
			overlappedPresenter.IsMaximizable = false;
			overlappedPresenter.IsMinimizable = false;
			overlappedPresenter.IsAlwaysOnTop = true;
		}
		base.AppWindow.IsShownInSwitchers = false;
		base.Title = Strings.Get("Mixer.Title");
		PerformanceBackdrop.Follow(this, () => "glass");
		(Grid, MixerView, StackPanel) tuple = Body(Hide);
		root = tuple.Item1;
		view = tuple.Item2;
		body = tuple.Item3;
		base.Content = root;
		root.IsTabStop = true;
		root.UseSystemFocusVisuals = false;
		root.KeyDown += delegate(object _, KeyRoutedEventArgs e)
		{
			if (e.Key == VirtualKey.Escape && Shown)
			{
				e.Handled = true;
				Hide();
			}
		};
		base.Activated += delegate(object _, WindowActivatedEventArgs e)
		{
			if (e.WindowActivationState == WindowActivationState.Deactivated)
			{
				if (Shown && !MenuOpen)
				{
					Hide();
					hiddenByClickAt = Environment.TickCount64;
				}
			}
			else if (Shown)
			{
				root.Focus(FocusState.Programmatic);
				Raise();
			}
		};
		view.MenuClosed += delegate
		{
			base.DispatcherQueue.TryEnqueue(Microsoft.UI.Dispatching.DispatcherQueuePriority.Low, delegate
			{
				if (Shown && Native.GetForegroundWindow() != WindowNative.GetWindowHandle(this))
				{
					Hide();
					hiddenByClickAt = Environment.TickCount64;
				}
			});
		};
		base.AppWindow.Closing += delegate(AppWindow _, AppWindowClosingEventArgs e)
		{
			e.Cancel = true;
			Hide();
		};
		App.StateChanged += StateArrived;
		body.SizeChanged += delegate(object _, SizeChangedEventArgs e)
		{
			if (Shown)
			{
				Place(slide: false, e.NewSize.Height);
			}
		};
	}

	internal static (Grid root, MixerView view, StackPanel body) Body(Action close)
	{
		Look look = new Look(dark: true);
		Grid obj = new Grid
		{
			RequestedTheme = ElementTheme.Dark,
			Children = 
			{
				(UIElement)new Rectangle
				{
					Fill = Look.Brush(Look.Black(0.32))
				},
				(UIElement)new Rectangle
				{
					Fill = new LinearGradientBrush
					{
						StartPoint = new Point(0f, 0f),
						EndPoint = new Point(0f, 1f),
						GradientStops = 
						{
							new GradientStop
							{
								Color = Look.White(0.09),
								Offset = 0.0
							},
							new GradientStop
							{
								Color = Look.White(0.02),
								Offset = 0.35
							},
							new GradientStop
							{
								Color = Look.White(0.0),
								Offset = 0.7
							}
						}
					}
				}
			}
		};
		MixerView mixerView = new MixerView(look, compact: true);
		StackPanel stackPanel = new StackPanel
		{
			Padding = new Thickness(12.0, 12.0, 12.0, 8.0),
			VerticalAlignment = VerticalAlignment.Top
		};
		stackPanel.Children.Add(mixerView);
		stackPanel.Children.Add(new Rectangle
		{
			Height = 0.5,
			Fill = look.PrimaryBrush(0.12),
			Margin = new Thickness(2.0, 6.0, 2.0, 4.0)
		});
		Grid settings = new Grid
		{
			Height = 28.0,
			Padding = new Thickness(5.0, 0.0, 6.0, 0.0),
			ColumnSpacing = 8.0,
			CornerRadius = new CornerRadius(7.0)
		};
		settings.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = new GridLength(1.0, GridUnitType.Star)
		});
		settings.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = GridLength.Auto
		});
		TextBlock textBlock = Kit.Text(Strings.Get("Mixer.SoundSettings"), 11.5, Kit.Regular, look.Secondary);
		textBlock.VerticalAlignment = VerticalAlignment.Center;
		settings.Children.Add(textBlock);
		FrameworkElement frameworkElement = Kit.Icon("arrow.up.right", 8.5, look.Tertiary);
		Grid.SetColumn(frameworkElement, 1);
		settings.Children.Add(frameworkElement);
		settings.PointerEntered += delegate
		{
			settings.Background = look.PrimaryBrush(0.07);
		};
		settings.PointerExited += delegate
		{
			settings.Background = new SolidColorBrush(Colors.Transparent);
		};
		stackPanel.Children.Add(Kit.Tap(settings, delegate
		{
			Launcher.LaunchUriAsync(new Uri("ms-settings:sound"));
			close();
		}));
		ScrollViewer item = new ScrollViewer
		{
			Content = stackPanel,
			VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
			HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
		};
		obj.Children.Add(item);
		mixerView.Update(App.State.Mixer);
		return (root: obj, view: mixerView, body: stackPanel);
	}

	internal static (UIElement content, double height) Posed()
	{
		var (item, _, stackPanel) = Body(delegate
		{
		});
		stackPanel.Measure(new Size(320.0, double.PositiveInfinity));
		return (content: item, height: Math.Min(560.0, Math.Ceiling(stackPanel.DesiredSize.Height)));
	}

	internal void Unhook()
	{
		App.StateChanged -= StateArrived;
	}

	private void StateArrived()
	{
		view.Update(App.State.Mixer);
	}

	public void Toggle(int[]? at)
	{
		if (Shown)
		{
			Hide();
		}
		else if (Environment.TickCount64 - hiddenByClickAt >= 500)
		{
			anchor = at;
			view.Update(App.State.Mixer);
			var (to, pointInt) = Place(slide: true);
			base.AppWindow.Show(activateWindow: true);
			Activate();
			Native.SetForegroundWindow(WindowNative.GetWindowHandle(this));
			Shown = true;
			Raise();
			root.Focus(FocusState.Programmatic);
			((App)Application.Current).WatchPeaks(this, on: true);
			SlideIn(pointInt, to);
		}
	}

	private void Raise()
	{
		if (Shown)
		{
			Native.SetWindowPos(WindowNative.GetWindowHandle(this), Native.HWND_TOPMOST, 0, 0, 0, 0, 19u);
		}
	}

	public void Hide()
	{
		StopSlide();
		base.AppWindow.Hide();
		Shown = false;
		((App)Application.Current).WatchPeaks(this, on: false);
		view.Quiet();
		((App)Application.Current).WindowClosed();
	}

	private (PointInt32 To, PointInt32 From) Place(bool slide, double? laidOut = null)
	{
		List<TrayScreen> list = (from m in Monitors.All()
			select new TrayScreen(m.Bounds.Left, m.Bounds.Top, m.Bounds.Right, m.Bounds.Bottom, m.Work.Left, m.Work.Top, m.Work.Right, m.Work.Bottom, m.Scale, m.Primary)).ToList();
		int[] array = TrayAnchor.Check(anchor, list);
		int cx = array[0] + array[2] / 2;
		int cy = array[1] + array[3] / 2;
		int num = list.FindIndex((TrayScreen s) => cx >= s.Left && cx < s.Right && cy >= s.Top && cy < s.Bottom);
		TrayScreen screen = ((num >= 0) ? list[num] : list.FirstOrDefault((TrayScreen s) => s.Primary));
		double num2 = ((screen.Scale > 0.0) ? screen.Scale : (root.XamlRoot?.RasterizationScale ?? 1.0));
		int num3 = (int)Math.Round(320.0 * num2);
		(int W, int H) tuple = Frame();
		int item = tuple.W;
		int item2 = tuple.H;
		double width = ((root.ActualWidth > 0.0) ? root.ActualWidth : ((double)(num3 - item) / num2));
		if (!laidOut.HasValue || !(laidOut.GetValueOrDefault() > 0.0))
		{
			body.Measure(new Size(width, double.PositiveInfinity));
		}
		int num4 = (int)Math.Round(Math.Min(560.0, Math.Ceiling((laidOut.HasValue && laidOut.GetValueOrDefault() > 0.0) ? laidOut.Value : body.DesiredSize.Height)) * num2) + item2;
		int gap = (int)Math.Round(TrayFlyout.Gap(Environment.OSVersion.Version.Build) * num2);
		int slide2 = (int)Math.Round(10.0 * num2);
		(int X, int Y, int FromX, int FromY) tuple2 = TrayFlyout.Place(screen, array, num3, num4, gap, slide2);
		int item3 = tuple2.X;
		int item4 = tuple2.Y;
		int item5 = tuple2.FromX;
		int item6 = tuple2.FromY;
		PointInt32 position = (slide ? new PointInt32(item5, item6) : new PointInt32(item3, item4));
		if (!slide)
		{
			StopSlide();
		}
		base.AppWindow.Move(position);
		base.AppWindow.MoveAndResize(new RectInt32(position.X, position.Y, num3, num4));
		return (To: new PointInt32(item3, item4), From: new PointInt32(item5, item6));
	}

	private (int W, int H) Frame()
	{
		try
		{
			SizeInt32 size = base.AppWindow.Size;
			SizeInt32 clientSize = base.AppWindow.ClientSize;
			if (clientSize.Width <= 0 || clientSize.Height <= 0)
			{
				return (W: 0, H: 0);
			}
			return (W: Math.Clamp(size.Width - clientSize.Width, 0, 40), H: Math.Clamp(size.Height - clientSize.Height, 0, 40));
		}
		catch (Exception)
		{
			return (W: 0, H: 0);
		}
	}

	private void SlideIn(PointInt32 from, PointInt32 to)
	{
		try
		{
			Visual elementVisual = ElementCompositionPreview.GetElementVisual(root);
			Compositor compositor = elementVisual.Compositor;
			ScalarKeyFrameAnimation scalarKeyFrameAnimation = compositor.CreateScalarKeyFrameAnimation();
			scalarKeyFrameAnimation.InsertKeyFrame(0f, 0f);
			scalarKeyFrameAnimation.InsertKeyFrame(1f, 1f, compositor.CreateCubicBezierEasingFunction(new Vector2(0.1f, 0.9f), new Vector2(0.2f, 1f)));
			scalarKeyFrameAnimation.Duration = TrayFlyout.Duration;
			elementVisual.StartAnimation("Opacity", scalarKeyFrameAnimation);
		}
		catch (Exception ex)
		{
			Log.Warn("mixer: fade (" + ex.Message + ")");
		}
		if (from.X != to.X || from.Y != to.Y)
		{
			slideFrom = from;
			slideTo = to;
			slideStart = Environment.TickCount64;
			if (!sliding)
			{
				CompositionTarget.Rendering += SlideStep;
			}
			sliding = true;
		}
	}

	private void SlideStep(object? sender, object e)
	{
		if (!Shown)
		{
			StopSlide();
			return;
		}
		double num = (double)(Environment.TickCount64 - slideStart) / TrayFlyout.Duration.TotalMilliseconds;
		double num2 = TrayFlyout.Ease(num);
		try
		{
			base.AppWindow.Move(new PointInt32((int)Math.Round((double)slideFrom.X + (double)(slideTo.X - slideFrom.X) * num2), (int)Math.Round((double)slideFrom.Y + (double)(slideTo.Y - slideFrom.Y) * num2)));
		}
		catch (Exception ex)
		{
			Log.Warn("mixer: slide (" + ex.Message + ")");
			num = 1.0;
		}
		if (num >= 1.0)
		{
			StopSlide();
		}
	}

	private void StopSlide()
	{
		if (!sliding)
		{
			return;
		}
		sliding = false;
		CompositionTarget.Rendering -= SlideStep;
		if (Shown)
		{
			try
			{
				base.AppWindow.Move(slideTo);
			}
			catch (Exception)
			{
			}
			Raise();
		}
	}
}
