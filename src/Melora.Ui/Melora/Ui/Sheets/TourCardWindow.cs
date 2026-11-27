using System;
using System.CodeDom.Compiler;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Microsoft.UI;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Xaml.Shapes;
using Melora.Island;
using Melora.Localization;
using Melora.Platform;
using Melora.Settings;
using Melora.Ui.Mini;
using WinRT.Interop;
using Windows.Foundation;
using Windows.Graphics;
using Windows.UI;

namespace Melora.Ui.Sheets;

public sealed class TourCardWindow : Window
{
	public static readonly Windows.Foundation.Size Size = new Windows.Foundation.Size(320f, 236f);

	private static readonly Color Green = Look.Rgba(0.2, 0.84, 0.4);

	private const double Above = 48.0;

	private const double TabWidth = 44.0;

	private const double TabHeight = 26.0;

	private const double TabTop = 45.0;

	private const double ChevronTop = 34.0;

	private readonly WelcomeSheet welcome;

	private readonly Grid root = new Grid
	{
		Background = Look.Brush(Look.Black(1.0))
	};

	private readonly Grid card = new Grid
	{
		Height = Size.Height,
		VerticalAlignment = VerticalAlignment.Top,
		Margin = new Thickness(0.0, 48.0, 0.0, 0.0)
	};

	private readonly TranslateTransform bob = new TranslateTransform();

	private Storyboard? bobbing;

	private Grid? tab;

	private nint hwnd;

	private int width;

	private int height;

	private double scale = 1.0;

	private (bool ready, WelcomeSheet.Step step, bool done)? built;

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

	private static string L(string key)
	{
		return Strings.Get("Welcome." + key);
	}

	public TourCardWindow(WelcomeSheet welcome)
	{
		this.welcome = welcome;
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
		root.RequestedTheme = ElementTheme.Dark;
		root.Children.Add(card);
		base.Content = root;
		base.AppWindow.Closing += delegate(AppWindow _, AppWindowClosingEventArgs e)
		{
			e.Cancel = true;
			ShapedWindow.Guarded("tour card: close", welcome.CloseAll)();
		};
	}

	public void Open(int[]? anchor)
	{
		MonitorInfo monitorInfo = ((anchor != null) ? (Monitors.All().FirstOrDefault((MonitorInfo m) => m.Bounds.Left <= anchor[0] && anchor[0] < m.Bounds.Right && m.Bounds.Top <= anchor[1] && anchor[1] < m.Bounds.Bottom) ?? Monitors.Primary()) : Monitors.Primary());
		scale = monitorInfo.Scale;
		width = (int)Math.Round(Size.Width * scale);
		height = (int)Math.Round((Size.Height + 48.0) * scale);
		int num = ((anchor != null) ? (anchor[0] + anchor[2] / 2) : (monitorInfo.Bounds.Left + monitorInfo.Bounds.Width / 2));
		int[]? array = anchor;
		int num2 = ((array != null) ? array[3] : ((int)Math.Round(32.0 * scale)));
		MeloraSettings settings = App.State.Settings;
		double num3 = Melora.Island.Island.OpenHeight(settings?.IslandBig ?? false, settings?.IslandScaleClamped ?? 1.0);
		int[]? array2 = anchor;
		int y = ((array2 != null) ? array2[1] : monitorInfo.Bounds.Top) + num2 + (int)Math.Round((num3 + 24.0 + 30.0 - 48.0) * scale);
		hwnd = WindowNative.GetWindowHandle(this);
		ShapedWindow.Frameless(hwnd);
		base.AppWindow.MoveAndResize(new RectInt32(num - width / 2, y, width, height));
		built = null;
		Update();
		root.Opacity = 0.0;
		base.AppWindow.Show(activateWindow: false);
		ShapedWindow.Frameless(hwnd);
		Shown = true;
		Kit.Fade(root, 1.0, 0.3);
	}

	public void Hide()
	{
		if (Shown)
		{
			Shown = false;
			bobbing?.Stop();
			built = null;
			base.AppWindow.Hide();
		}
	}

	public void Update()
	{
		bool hasMusic = welcome.HasMusic;
		WelcomeSheet.Step currentStep = welcome.CurrentStep;
		bool stepDone = welcome.StepDone;
		(bool, WelcomeSheet.Step, bool)? tuple = built;
		bool flag = hasMusic;
		WelcomeSheet.Step step = currentStep;
		bool flag2 = stepDone;
		bool hasValue = tuple.HasValue;
		if (hasValue)
		{
			if (!hasValue)
			{
				return;
			}
			(bool, WelcomeSheet.Step, bool) valueOrDefault = tuple.GetValueOrDefault();
			if (valueOrDefault.Item1 == flag && valueOrDefault.Item2 == step && valueOrDefault.Item3 == flag2)
			{
				return;
			}
		}
		built = (hasMusic, currentStep, stepDone);
		Fill(card, hasMusic, currentStep, stepDone, welcome.SkipStep);
		Pointing(currentStep != WelcomeSheet.Step.Drag && hasMusic && !stepDone);
	}

	internal static Grid Posed(bool ready, WelcomeSheet.Step step, bool done)
	{
		Grid grid = new Grid
		{
			Width = Size.Width,
			Height = Size.Height,
			RequestedTheme = ElementTheme.Dark
		};
		Grid item = new Grid
		{
			CornerRadius = new CornerRadius(26.0),
			Background = Look.Brush(Colors.Black)
		};
		Fill(item, ready, step, done, delegate
		{
		});
		grid.Children.Add(item);
		if (step != WelcomeSheet.Step.Drag && ready && !done)
		{
			grid.Children.Add(Tab(Chevron(), -45.0));
		}
		return grid;
	}

	private void Shape(bool pointing)
	{
		if (hwnd != 0)
		{
			int top = (int)Math.Round(48.0 * scale);
			int num = (int)Math.Round(26.0 * scale);
			nint num2 = CreateRoundRectRgn(0, top, width + 1, height + 1, 2 * num, 2 * num);
			if (pointing)
			{
				int num3 = (int)Math.Round(44.0 * scale);
				int num4 = (int)Math.Round(26.0 * scale);
				int num5 = (width - num3) / 2;
				int num6 = (int)Math.Round(3.0 * scale);
				nint num7 = CreateRoundRectRgn(num5, num6, num5 + num3 + 1, num6 + num4 + 1, num4, num4);
				CombineRgn(num2, num2, num7, 2);
				DeleteObject(num7);
			}
			if (SetWindowRgn(hwnd, num2, redraw: true) == 0)
			{
				DeleteObject(num2);
			}
		}
	}

	private static void Fill(Grid root, bool ready, WelcomeSheet.Step step, bool done, Action skipStep)
	{
		root.Children.Clear();
		root.Children.Add(new Border
		{
			CornerRadius = new CornerRadius(26.0),
			Background = Look.Brush(Look.Black(0.88)),
			BorderBrush = Look.Brush(Look.White(0.1)),
			BorderThickness = new Thickness(0.5)
		});
		StackPanel stackPanel = new StackPanel
		{
			Spacing = 12.0,
			Padding = new Thickness(0.0, 16.0, 0.0, 16.0),
			HorizontalAlignment = HorizontalAlignment.Center,
			VerticalAlignment = VerticalAlignment.Center
		};
		StackPanel stackPanel2 = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			Spacing = 5.0,
			HorizontalAlignment = HorizontalAlignment.Center,
			Margin = new Thickness(0.0, 2.0, 0.0, 0.0)
		};
		WelcomeSheet.Step[] values = Enum.GetValues<WelcomeSheet.Step>();
		foreach (WelcomeSheet.Step step2 in values)
		{
			bool flag = step2 < step || (step2 == step && done);
			stackPanel2.Children.Add(new Border
			{
				Width = ((step2 == step) ? 22 : 12),
				Height = 5.0,
				CornerRadius = new CornerRadius(2.5),
				Background = Look.Brush(flag ? Green : Look.White((step2 == step) ? 0.85 : 0.25))
			});
		}
		stackPanel.Children.Add(stackPanel2);
		Grid grid = new Grid
		{
			Height = 50.0
		};
		if (done)
		{
			grid.Children.Add(Kit.Icon("checkmark.circle.fill", 44.0, Look.Brush(Green)));
		}
		else
		{
			grid.Children.Add(Kit.Icon(ready ? Symbol(step) : "play.circle.fill", 40.0, Look.Brush(Look.White(1.0))));
		}
		stackPanel.Children.Add(grid);
		StackPanel stackPanel3 = new StackPanel
		{
			Spacing = 4.0,
			Padding = new Thickness(22.0, 0.0, 22.0, 0.0)
		};
		stackPanel3.Children.Add(Center(Kit.Text(ready ? L("Step." + step) : L("PlayFirst"), 17.0, Kit.Bold, Look.Brush(Colors.White))));
		stackPanel3.Children.Add(Center(Kit.Text(ready ? L("Step." + step.ToString() + ".How") : L("PlayFirstHow"), 12.5, Kit.Regular, Look.Brush(Look.White(0.65)), wrap: true)));
		stackPanel.Children.Add(stackPanel3);
		TextBlock textBlock = Kit.Text((step == WelcomeSheet.Step.Drag) ? L("Skip") : L("SkipStep"), 12.5, Kit.Medium, Look.Brush(Look.White(0.7)));
		textBlock.VerticalAlignment = VerticalAlignment.Center;
		Border e = new Border
		{
			Height = 30.0,
			Padding = new Thickness(16.0, 0.0, 16.0, 0.0),
			CornerRadius = new CornerRadius(15.0),
			Background = Look.Brush(Look.White(0.12)),
			HorizontalAlignment = HorizontalAlignment.Center,
			Child = textBlock
		};
		stackPanel.Children.Add(Kit.Tap(e, ShapedWindow.Guarded("tour card: skip", skipStep)));
		root.Children.Add(stackPanel);
	}

	private void Pointing(bool on)
	{
		bobbing?.Stop();
		if (tab != null)
		{
			root.Children.Remove(tab);
		}
		tab = null;
		Shape(on);
		if (on)
		{
			FrameworkElement frameworkElement = Chevron();
			frameworkElement.RenderTransform = bob;
			tab = Tab(frameworkElement, 3.0);
			root.Children.Add(tab);
			DoubleAnimation doubleAnimation = new DoubleAnimation
			{
				From = 0.0,
				To = -5.0,
				Duration = TimeSpan.FromSeconds(0.6041524333826525),
				AutoReverse = true,
				RepeatBehavior = RepeatBehavior.Forever,
				EasingFunction = new SineEase
				{
					EasingMode = EasingMode.EaseOut
				}
			};
			Storyboard.SetTarget(doubleAnimation, bob);
			Storyboard.SetTargetProperty(doubleAnimation, "Y");
			bobbing = new Storyboard();
			bobbing.Children.Add(doubleAnimation);
			bobbing.Begin();
		}
	}

	private static Grid Tab(FrameworkElement chevron, double top)
	{
		Grid obj = new Grid
		{
			Width = 44.0,
			Height = 26.0,
			CornerRadius = new CornerRadius(13.0),
			Background = Look.Brush(Colors.Black),
			HorizontalAlignment = HorizontalAlignment.Center,
			VerticalAlignment = VerticalAlignment.Top,
			Margin = new Thickness(0.0, top, 0.0, 0.0)
		};
		chevron.HorizontalAlignment = HorizontalAlignment.Center;
		chevron.VerticalAlignment = VerticalAlignment.Top;
		chevron.Margin = new Thickness(0.0, 11.0, 0.0, 0.0);
		obj.Children.Add(chevron);
		return obj;
	}

	private static FrameworkElement Chevron()
	{
		return new Polyline
		{
			Points = new PointCollection
			{
				new Point(2f, 7f),
				new Point(13.5, 2.0),
				new Point(25f, 7f)
			},
			Stroke = Look.Brush(Look.White(0.85)),
			StrokeThickness = 4.0,
			StrokeStartLineCap = PenLineCap.Round,
			StrokeEndLineCap = PenLineCap.Round,
			StrokeLineJoin = PenLineJoin.Round,
			Width = 27.0,
			Height = 9.0
		};
	}

	private static string Symbol(WelcomeSheet.Step step)
	{
		return step switch
		{
			WelcomeSheet.Step.Point => "cursorarrow.motionlines", 
			WelcomeSheet.Step.Click => "cursorarrow.click.2", 
			_ => "hand.draw.fill", 
		};
	}

	private static TextBlock Center(TextBlock t)
	{
		t.TextAlignment = TextAlignment.Center;
		t.HorizontalAlignment = HorizontalAlignment.Center;
		return t;
	}

	[SkipLocalsInit]
	private unsafe static int DwmSetWindowAttribute(nint hwnd, int attribute, ref int value, int size)
	{
		int result;
		fixed (int* _value_native = &value)
		{
			result = __PInvoke(hwnd, attribute, _value_native, size);
		}
		return result;
		[DllImport("dwmapi.dll", EntryPoint = "DwmSetWindowAttribute", ExactSpelling = true)]
		static extern unsafe int __PInvoke(nint __hwnd_native, int __attribute_native, int* __value_native, int __size_native);
	}

	[DllImport("gdi32.dll", ExactSpelling = true)]
	private static extern nint CreateRoundRectRgn(int left, int top, int right, int bottom, int widthEllipse, int heightEllipse);

	[DllImport("gdi32.dll", ExactSpelling = true)]
	private static extern int CombineRgn(nint destination, nint source1, nint source2, int mode);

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
