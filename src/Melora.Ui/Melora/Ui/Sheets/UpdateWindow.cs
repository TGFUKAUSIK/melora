using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Microsoft.UI;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Documents;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Melora.Ipc;
using Melora.Localization;
using Melora.Platform;
using Melora.Ui.Mini;
using Melora.Updates;
using WinRT.Interop;
using Windows.Foundation;
using Windows.Graphics;
using Windows.System;
using Windows.UI;

namespace Melora.Ui.Sheets;

public sealed class UpdateWindow : Window
{
	public const double Width = 400.0;

	private static readonly Color Cream = Look.Rgba(0.96, 0.9, 0.82);

	private static readonly Color CardColor = Look.Rgba(0.11, 0.105, 0.1);

	private static readonly Color Green = Look.Rgba(0.2, 0.84, 0.4);

	private readonly Grid root = new Grid
	{
		Background = Look.Brush(Look.Rgba(0.11, 0.105, 0.1))
	};

	private readonly StackPanel body = new StackPanel
	{
		Padding = new Thickness(26.0),
		Width = 400.0
	};

	private readonly ContentControl keys = new ContentControl
	{
		IsTabStop = true,
		UseSystemFocusVisuals = false,
		HorizontalContentAlignment = HorizontalAlignment.Stretch,
		VerticalContentAlignment = VerticalAlignment.Stretch
	};

	private string shownKey = "";

	private double scale = 1.0;

	public bool Shown { get; private set; }

	private UpdateState State => App.State.Update ?? new UpdateState("idle", "1.0.0", null, 0L, 0L, null, null, AutoCheck: true);

	public event Action? Closed_;

	private static string L(string key)
	{
		return Strings.Get("Update." + key);
	}

	public UpdateWindow()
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
		root.RequestedTheme = ElementTheme.Dark;
		root.Children.Add(new Border
		{
			CornerRadius = new CornerRadius(24.0),
			BorderBrush = Look.Brush(Look.White(0.12)),
			BorderThickness = new Thickness(1.0)
		});
		root.Children.Add(body);
		Action close = ShapedWindow.Guarded("update: close", Close_);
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
		App.StateChanged += ShapedWindow.Guarded("update: state", delegate
		{
			if (Shown)
			{
				Update();
			}
		});
	}

	public void Open()
	{
		Update(force: true);
		if (!Shown)
		{
			root.Opacity = 0.0;
			base.AppWindow.Show(activateWindow: true);
			ShapedWindow.Frameless(WindowNative.GetWindowHandle(this));
			Activate();
			Native.SetForegroundWindow(WindowNative.GetWindowHandle(this));
			Shown = true;
			keys.Focus(FocusState.Programmatic);
			Kit.Fade(root, 1.0, 0.25);
		}
		else
		{
			Activate();
		}
	}

	public void Close_()
	{
		if (Shown)
		{
			switch (State.Phase)
			{
			case "downloading":
				Send("update.cancel");
				Send("update.later");
				break;
			case "available":
			case "failed":
				Send("update.later");
				break;
			}
			Shown = false;
			base.AppWindow.Hide();
			this.Closed_?.Invoke();
		}
	}

	private void Update(bool force = false)
	{
		UpdateState state = State;
		string text = $"{state.Phase}|{state.Release?.Version}|{state.Received * 50 / Math.Max(1L, state.Total)}|{state.Problem}";
		if (!(text == shownKey) || force)
		{
			shownKey = text;
			Build(body, state, Close_);
			body.Measure(new Size(400.0, double.PositiveInfinity));
			Fit(body.DesiredSize.Height);
		}
	}

	internal static Grid Posed(UpdateState s)
	{
		Grid obj = new Grid
		{
			Width = 400.0,
			CornerRadius = new CornerRadius(24.0),
			Background = Look.Brush(CardColor),
			RequestedTheme = ElementTheme.Dark,
			Children = { (UIElement)new Border
			{
				CornerRadius = new CornerRadius(24.0),
				BorderBrush = Look.Brush(Look.White(0.12)),
				BorderThickness = new Thickness(1.0)
			} }
		};
		StackPanel item = new StackPanel
		{
			Padding = new Thickness(26.0),
			Width = 400.0
		};
		Build(item, s, delegate
		{
		});
		obj.Children.Add(item);
		return obj;
	}

	private static void Build(StackPanel body, UpdateState s, Action close)
	{
		body.Children.Clear();
		string phase = s.Phase;
		bool flag = ((phase == "upToDate" || phase == "idle") ? true : false);
		bool flag2 = flag;
		switch (s.Phase)
		{
		case "available":
		case "downloading":
		case "installing":
			flag = true;
			break;
		default:
			flag = false;
			break;
		}
		MeloraRelease MeloraRelease = ((flag || (s.Phase == "failed" && s.Release != null)) ? s.Release : null);
		Grid grid = new Grid
		{
			ColumnSpacing = 15.0
		};
		grid.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = GridLength.Auto
		});
		grid.ColumnDefinitions.Add(new ColumnDefinition());
		Grid grid2 = new Grid
		{
			Width = 58.0,
			Height = 58.0
		};
		Image image = CodeSheet.AppIcon();
		double width = (image.Height = 58.0);
		image.Width = width;
		grid2.Children.Add(image);
		Grid grid3 = new Grid
		{
			Width = 23.0,
			Height = 23.0,
			HorizontalAlignment = HorizontalAlignment.Right,
			VerticalAlignment = VerticalAlignment.Bottom,
			Margin = new Thickness(0.0, 0.0, -4.0, -4.0)
		};
		grid3.Children.Add(new Ellipse
		{
			Fill = Look.Brush(CardColor)
		});
		grid3.Children.Add(new Ellipse
		{
			Width = 13.0,
			Height = 13.0,
			Fill = Look.Brush(Colors.Black)
		});
		grid3.Children.Add(Kit.Icon(flag2 ? "checkmark.circle.fill" : "arrow.down.circle.fill", 19.0, Look.Brush(flag2 ? Green : Cream)));
		grid2.Children.Add(grid3);
		grid.Children.Add(grid2);
		StackPanel stackPanel = new StackPanel
		{
			Spacing = 5.0,
			VerticalAlignment = VerticalAlignment.Center
		};
		stackPanel.Children.Add(Kit.Text(L("Title." + s.Phase), 21.0, Kit.Bold, Look.Brush(Colors.White)));
		StackPanel stackPanel2 = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			Spacing = 7.0
		};
		stackPanel2.Children.Add(Mono((MeloraRelease == null) ? string.Format(L("Version"), s.Current) : s.Current, Look.White((MeloraRelease == null) ? 0.6 : 0.45)));
		if (MeloraRelease != null)
		{
			stackPanel2.Children.Add(Kit.Icon("arrow.right", 9.5, Look.Brush(Look.White(0.3))));
			stackPanel2.Children.Add(Mono(MeloraRelease.Version, Cream));
		}
		stackPanel.Children.Add(stackPanel2);
		Grid.SetColumn(stackPanel, 1);
		grid.Children.Add(stackPanel);
		body.Children.Add(grid);
		flag = MeloraRelease != null;
		if (flag)
		{
			bool flag3;
			switch (s.Phase)
			{
			case "available":
			case "downloading":
			case "installing":
				flag3 = true;
				break;
			default:
				flag3 = false;
				break;
			}
			flag = flag3;
		}
		if (flag)
		{
			body.Children.Add(new Rectangle
			{
				Height = 1.0,
				Fill = Look.Brush(Look.White(0.1)),
				Margin = new Thickness(0.0, 20.0, 0.0, 0.0)
			});
			body.Children.Add(Changes(MeloraRelease));
		}
		else
		{
			string phase2 = s.Phase;
			phase = ((phase2 == "failed") ? (s.Problem ?? L("Unreachable")) : ((!(phase2 == "checking")) ? (s.Problem ?? L("Newest")) : L("Asking")));
			TextBlock textBlock = Kit.Text(phase, 13.5, Kit.Regular, Look.Brush(Look.White(0.6)), wrap: true);
			textBlock.Margin = new Thickness(0.0, 16.0, 0.0, 0.0);
			body.Children.Add(textBlock);
		}
		FrameworkElement frameworkElement = Bottom(s, MeloraRelease, close);
		frameworkElement.Margin = new Thickness(0.0, 22.0, 0.0, 0.0);
		body.Children.Add(frameworkElement);
		switch (s.Phase)
		{
		case "available":
		case "downloading":
		case "installing":
			flag = true;
			break;
		default:
			flag = false;
			break;
		}
		TextBlock textBlock2 = Kit.Text(flag ? L("FootInstall") : L("FootFrom"), 11.0, Kit.Regular, Look.Brush(Look.White(0.35)), wrap: true);
		textBlock2.Margin = new Thickness(0.0, 14.0, 0.0, 0.0);
		body.Children.Add(textBlock2);
	}

	private static StackPanel Changes(MeloraRelease release)
	{
		List<string> list = release.Changes.ToList();
		StackPanel stackPanel = new StackPanel
		{
			Spacing = 10.5,
			Margin = new Thickness(0.0, 16.0, 0.0, 0.0)
		};
		stackPanel.Children.Add(Kit.Text(string.Format(L("WhatsNewIn"), release.Version), 12.0, Kit.Semibold, Look.Brush(Look.White(0.5))));
		foreach (string item in list.Take(6))
		{
			Grid grid = new Grid
			{
				ColumnSpacing = 10.0
			};
			grid.ColumnDefinitions.Add(new ColumnDefinition
			{
				Width = GridLength.Auto
			});
			grid.ColumnDefinitions.Add(new ColumnDefinition());
			grid.Children.Add(new Ellipse
			{
				Width = 5.0,
				Height = 5.0,
				Fill = Look.Brush(Cream),
				VerticalAlignment = VerticalAlignment.Top,
				Margin = new Thickness(0.0, 9.0, 0.0, 0.0)
			});
			TextBlock textBlock = Markdown(item);
			Grid.SetColumn(textBlock, 1);
			grid.Children.Add(textBlock);
			stackPanel.Children.Add(grid);
		}
		if (list.Count > 6)
		{
			TextBlock textBlock2 = Kit.Text((list.Count - 6 == 1) ? L("OneMore") : string.Format(L("More"), list.Count - 6), 12.0, Kit.Regular, Look.Brush(Look.White(0.4)));
			textBlock2.Margin = new Thickness(15.0, 0.0, 0.0, 0.0);
			stackPanel.Children.Add(textBlock2);
		}
		return stackPanel;
	}

	private static TextBlock Markdown(string line)
	{
		TextBlock textBlock = Kit.Text("", 13.5, Kit.Regular, Look.Brush(Look.White(0.88)), wrap: true);
		string[] array = line.Split("**");
		for (int i = 0; i < array.Length; i++)
		{
			if (array[i].Length > 0)
			{
				textBlock.Inlines.Add(new Run
				{
					Text = array[i],
					FontWeight = ((i % 2 == 1) ? Kit.Bold : Kit.Regular)
				});
			}
		}
		return textBlock;
	}

	private static FrameworkElement Bottom(UpdateState s, MeloraRelease? found, Action close)
	{
		return s.Phase switch
		{
			"available" => Buttons((L("Later"), false, close), (L("Install"), true, delegate
			{
				Send("update.install");
			})), 
			"downloading" => Progress((s.Total > 0) ? ((double)s.Received / (double)s.Total) : 0.0, (s.Total > 0) ? string.Format(L("Of"), Mb(s.Received), Mb(s.Total)) : Mb(s.Received)), 
			"installing" => Progress(1.0, L("Putting")), 
			"failed" => Buttons(((found == null) ? L("Close") : L("Later"), false, close), (L("TryAgain"), true, delegate
			{
				Send((found == null) ? "update.check" : "update.install");
			})), 
			"checking" => Progress(null, ""), 
			_ => Buttons((L("Done"), true, close)), 
		};
	}

	private static StackPanel Buttons(params (string title, bool filled, Action action)[] buttons)
	{
		StackPanel stackPanel = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			Spacing = 10.0,
			HorizontalAlignment = HorizontalAlignment.Right
		};
		for (int i = 0; i < buttons.Length; i++)
		{
			(string title, bool filled, Action action) tuple = buttons[i];
			string item = tuple.title;
			bool item2 = tuple.filled;
			Action item3 = tuple.action;
			TextBlock textBlock = Kit.Text(item, 13.5, Kit.Semibold, Look.Brush(item2 ? Colors.Black : Colors.White));
			textBlock.VerticalAlignment = VerticalAlignment.Center;
			stackPanel.Children.Add(Kit.Tap(new Border
			{
				Height = 34.0,
				Padding = new Thickness(18.0, 0.0, 18.0, 0.0),
				CornerRadius = new CornerRadius(17.0),
				Background = Look.Brush(item2 ? Cream : Look.White(0.1)),
				Child = textBlock
			}, ShapedWindow.Guarded("update: " + item, item3)));
		}
		return stackPanel;
	}

	private static StackPanel Progress(double? fraction, string label)
	{
		StackPanel obj = new StackPanel
		{
			Spacing = 8.0,
			Height = 36.0
		};
		Grid grid = new Grid
		{
			Height = 5.0
		};
		grid.Children.Add(new Border
		{
			CornerRadius = new CornerRadius(2.5),
			Background = Look.Brush(Look.White(0.12))
		});
		Border fill = new Border
		{
			CornerRadius = new CornerRadius(2.5),
			Background = Look.Brush(Cream),
			HorizontalAlignment = HorizontalAlignment.Left,
			Opacity = ((!fraction.HasValue) ? 0.5 : 1.0)
		};
		grid.SizeChanged += delegate(object _, SizeChangedEventArgs e)
		{
			fill.Width = Math.Max(6.0, e.NewSize.Width * (fraction ?? 0.3));
		};
		grid.Children.Add(fill);
		obj.Children.Add(grid);
		obj.Children.Add(Mono(label, Look.White(0.5), 11.5));
		return obj;
	}

	private static TextBlock Mono(string text, Color color, double size = 13.0)
	{
		TextBlock textBlock = Kit.Text(text, size, Kit.Medium, Look.Brush(color));
		textBlock.FontFamily = new FontFamily("ms-appx:///Assets/Fonts/JetBrainsMono.ttf#JetBrains Mono");
		return textBlock;
	}

	private static string Mb(long bytes)
	{
		return string.Format(CultureInfo.InvariantCulture, "{0:0.0} MB", (double)bytes / 1000000.0);
	}

	private static void Send(string command)
	{
		((App)Application.Current).Send(new UiMessage
		{
			Type = "command",
			Name = command
		});
	}

	private void Fit(double height)
	{
		MonitorInfo monitorInfo = Monitors.Primary();
		scale = monitorInfo.Scale;
		int num = (int)Math.Round(400.0 * scale);
		int num2 = (int)Math.Round(height * scale);
		Native.RECT work = monitorInfo.Work;
		int x = work.Left + (work.Right - work.Left - num) / 2;
		int y = work.Top + (work.Bottom - work.Top - num2) / 2 - (int)((double)(work.Bottom - work.Top) * 0.04);
		nint windowHandle = WindowNative.GetWindowHandle(this);
		ShapedWindow.Frameless(windowHandle);
		base.AppWindow.MoveAndResize(new RectInt32(x, y, num, num2));
		int num3 = (int)Math.Round(24.0 * scale);
		ShapedWindow.SetRegion(windowHandle, ShapedWindow.CreateRoundRectRgn(0, 0, num + 1, num2 + 1, 2 * num3, 2 * num3));
	}
}
