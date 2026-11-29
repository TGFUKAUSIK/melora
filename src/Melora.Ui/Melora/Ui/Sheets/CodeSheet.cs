using System;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Microsoft.UI.Xaml.Shapes;
using Melora.Ipc;using Melora.Localization;
using Melora.Ui.Mini;
using Windows.Foundation;
using Windows.System;

namespace Melora.Ui.Sheets;

public sealed class CodeSheet
{
	private static string Normalized(string typed)
	{
		return (typed ?? string.Empty).Trim().ToUpperInvariant().Replace(" ", string.Empty);
	}
	public static readonly Size Size = new Size(360f, 464f);

	private readonly NotchSheetWindow? window;

	private readonly Border body = new Border();

	private string shownKey = "";

	private string typed = "";

	private bool problemHidden;

	private bool opening;

	private string? shownStatus;

	private string? offeredCode;

	public bool Shown => window?.Shown ?? false;

	private static string L(string key)
	{
		return Strings.Get("Code." + key);
	}

	public CodeSheet()
	{
		window = new NotchSheetWindow(Size);
		window.SetContent(body);
		window.Closed_ += delegate
		{
			((App)Application.Current).WindowClosed();
		};
		App.StateChanged += ShapedWindow.Guarded("code: state", Update);
	}

	internal CodeSheet(string typed)
	{
		this.typed = typed;
		opening = true;
		App.StateChanged += Update;
	}

	internal UIElement Posed()
	{
		Update();
		return body;
	}

	public void Open(int[]? anchor)
	{
		opening = !Shown;
		problemHidden = !ProblemIsTheOfferedCodes(App.State.Licence);
		shownKey = "";
		Update();
		window?.Open(anchor);
	}

	private bool ProblemIsTheOfferedCodes(LicenceState? lic)
	{
		string code = default(string);
		bool flag;
		if ((object)lic != null && !(lic.Status == "activated"))
		{
			code = lic.Code;
			if (code != null)
			{
				string problem = lic.Problem;
				if (problem == "MacCode" || problem == "TooManyDevices")
				{
					flag = true;
					goto IL_0046;
				}
			}
		}
		flag = false;
		goto IL_0046;
		IL_0046:
		if (!flag)
		{
			return false;
		}
		string text = Normalized(typed);
		if (!(text == Normalized(code)))
		{
			if (text.Length == 0)
			{
				return code != offeredCode;
			}
			return false;
		}
		return true;
	}

	private void Update()
	{
		LicenceState licenceState = App.State.Licence ?? new LicenceState("trial", 2, null, null);
		string text = $"{licenceState.Status}|{licenceState.DaysLeft}|{licenceState.Code}|{licenceState.Problem}|{licenceState.Working}";
		if (text == shownKey)
		{
			return;
		}
		if (shownKey.Length > 0 && !licenceState.Working)
		{
			problemHidden = false;
		}
		shownKey = text;
		if (licenceState.Status != "activated")
		{
			string code = licenceState.Code;
			if (code != null && code != offeredCode)
			{
				offeredCode = code;
				if (Normalized(typed).Length == 0)
				{
					typed = code;
				}
			}
		}
		bool num = shownStatus != null && shownStatus != licenceState.Status;
		shownStatus = licenceState.Status;
		UIElement uIElement = ((licenceState.Status == "activated") ? Yours(licenceState.Code ?? "") : EnterCode(licenceState));
		body.Child = uIElement;
		if (num)
		{
			uIElement.Opacity = 0.0;
			Kit.Fade(uIElement, 1.0, 0.3);
		}
	}

	private static string Title(LicenceState lic)
	{
		return lic.Code ?? String.Empty;
	}

	private StackPanel EnterCode(LicenceState lic)
	{
		StackPanel stackPanel = new StackPanel
		{
			Spacing = 14.0,
			Padding = new Thickness(32.0, 0.0, 32.0, 0.0)
		};
		Image image = AppIcon();
		image.Margin = new Thickness(0.0, 14.0, 0.0, 0.0);
		stackPanel.Children.Add(image);
		stackPanel.Children.Add(Centered(Kit.Text(Title(lic), 19.0, Kit.Semibold, Look.Brush(Colors.White))));
		string text = L("Once");
		stackPanel.Children.Add(Centered(Kit.Text((lic.Status == "trialOver") ? (L("Paused") + " " + text) : text, 12.5, Kit.Regular, Look.Brush(Look.White(0.65)), wrap: true)));
		TextBox field = new TextBox
		{
			Text = typed,
			PlaceholderText = "MLRA-XXXX-XXXX-XXXX-XXXX",
			FontFamily = new FontFamily("ms-appx:///Assets/Fonts/JetBrainsMono.ttf#JetBrains Mono"),
			FontSize = 14.0,
			TextAlignment = TextAlignment.Center,
			Height = 40.0,
			CornerRadius = new CornerRadius(12.0),
			Padding = new Thickness(14.0, 11.0, 14.0, 0.0),
			Margin = new Thickness(0.0, 4.0, 0.0, 0.0),
			IsSpellCheckEnabled = false,
			IsTextPredictionEnabled = false,
			IsTextScaleFactorEnabled = false
		};
		SolidColorBrush value = Look.Brush(Look.White(0.12));
		string[] array = new string[3] { "TextControlBackground", "TextControlBackgroundPointerOver", "TextControlBackgroundFocused" };
		foreach (string key in array)
		{
			field.Resources[key] = value;
		}
		array = new string[3] { "TextControlForeground", "TextControlForegroundPointerOver", "TextControlForegroundFocused" };
		foreach (string key2 in array)
		{
			field.Resources[key2] = Look.Brush(Colors.White);
		}
		field.PlaceholderForeground = Look.Brush(Look.White(0.3));
		field.Resources["TextControlBorderThemeThickness"] = new Thickness(0.0);
		field.Resources["TextControlBorderThemeThicknessFocused"] = new Thickness(0.0);
		stackPanel.Children.Add(field);
		bool flag = lic.Problem != null && !problemHidden;
		FrameworkElement hint = Centered(Kit.Text(flag ? Strings.Get("Licence.Problem." + lic.Problem) : L("Already"), 11.5, Kit.Regular, flag ? Look.Brush(Look.Rgba(1.0, 0.4, 0.4)) : Look.Brush(Look.White(0.45)), wrap: true));
		hint.MinHeight = 30.0;
		stackPanel.Children.Add(hint);
		Border activate = SheetButton(lic.Working ? L("Checking") : L("Activate"), filled: true, Activate);
		Enable();
		Dim();
		field.TextChanged += delegate
		{
			typed = field.Text;
			if (!problemHidden && lic.Problem != null)
			{
				problemHidden = true;
				((TextBlock)hint).Text = L("Already");
				((TextBlock)hint).Foreground = Look.Brush(Look.White(0.45));
			}
			Enable();
			Dim();
		};
		field.KeyDown += delegate(object _, KeyRoutedEventArgs e)
		{
			if (e.Key == VirtualKey.Enter)
			{
				e.Handled = true;
				ShapedWindow.Guarded("code: enter", Activate)();
			}
		};
		field.Loaded += delegate
		{
			if (Find(field, "DeleteButton") is FrameworkElement frameworkElement)
			{
				frameworkElement.MinWidth = 0.0;
				frameworkElement.MaxWidth = 0.0;
				frameworkElement.Width = 0.0;
				frameworkElement.Opacity = 0.0;
				frameworkElement.IsHitTestVisible = false;
			}
			field.Focus(FocusState.Programmatic);
			if (opening)
			{
				field.SelectAll();
			}
			else
			{
				field.SelectionStart = field.Text.Length;
			}
			opening = false;
		};
		stackPanel.Children.Add(activate);
		stackPanel.Children.Add(SheetButton(L("BuyButton"), filled: false, delegate
		{
			Send("buy");
			window?.Close_();
		}));
		return stackPanel;
		void Dim()
		{
			activate.Opacity = (activate.IsHitTestVisible ? 1.0 : 0.45);
		}
		void Enable()
		{
			activate.IsHitTestVisible = !lic.Working && Normalized(typed).Length > 0;
		}
	}

	private static DependencyObject? Find(DependencyObject parent, string name)
	{
		for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
		{
			DependencyObject child = VisualTreeHelper.GetChild(parent, i);
			if (child is FrameworkElement frameworkElement && frameworkElement.Name == name)
			{
				return frameworkElement;
			}
			DependencyObject dependencyObject = Find(child, name);
			if ((object)dependencyObject != null)
			{
				return dependencyObject;
			}
		}
		return null;
	}

	private void Activate()
	{
		if (Normalized(typed).Length != 0)
		{
			problemHidden = false;
			Send("activate", typed);
		}
	}

	private StackPanel Yours(string code)
	{
		StackPanel obj = new StackPanel
		{
			Spacing = 14.0,
			Padding = new Thickness(32.0, 0.0, 32.0, 0.0)
		};
		Grid grid = new Grid
		{
			Width = 64.0,
			Height = 64.0,
			Margin = new Thickness(0.0, 40.0, 0.0, 0.0),
			HorizontalAlignment = HorizontalAlignment.Center
		};
		grid.Children.Add(AppIcon());
		Grid grid2 = new Grid
		{
			Width = 26.0,
			Height = 26.0,
			HorizontalAlignment = HorizontalAlignment.Right,
			VerticalAlignment = VerticalAlignment.Bottom,
			Margin = new Thickness(0.0, 0.0, -6.0, -6.0)
		};
		grid2.Children.Add(new Ellipse
		{
			Fill = Look.Brush(Colors.Black)
		});
		grid2.Children.Add(new Ellipse
		{
			Width = 18.0,
			Height = 18.0,
			Fill = Look.Brush(Colors.White)
		});
		grid2.Children.Add(Kit.Icon("checkmark.circle.fill", 22.0, Look.Brush(Look.Rgba(0.2, 0.84, 0.4))));
		grid.Children.Add(grid2);
		obj.Children.Add(grid);
		obj.Children.Add(Centered(Kit.Text(L("Yours"), 19.0, Kit.Semibold, Look.Brush(Colors.White))));
		obj.Children.Add(Centered(Kit.Text(L("Thanks"), 12.5, Kit.Regular, Look.Brush(Look.White(0.65)), wrap: true)));
		TextBlock textBlock = Kit.Text(code, 12.0, Kit.Regular, Look.Brush(Look.White(0.45)));
		textBlock.FontFamily = new FontFamily("ms-appx:///Assets/Fonts/JetBrainsMono.ttf#JetBrains Mono");
		obj.Children.Add(Centered(textBlock));
		obj.Children.Add(new Border
		{
			Height = 40.0
		});
		obj.Children.Add(SheetButton(L("Done"), filled: true, delegate
		{
			window?.Close_();
		}));
		return obj;
	}

	private static void Send(string command, string? text = null)
	{
		((App)Application.Current).Send(new UiMessage
		{
			Type = "command",
			Name = command,
			Text = text
		});
	}

	private static FrameworkElement Centered(TextBlock t)
	{
		t.TextAlignment = TextAlignment.Center;
		t.HorizontalAlignment = HorizontalAlignment.Center;
		return t;
	}

	public static Image AppIcon()
	{
		return new Image
		{
			Source = new BitmapImage(new Uri("ms-appx:///Assets/Melora.png"))
			{
				DecodePixelWidth = 128
			},
			Width = 64.0,
			Height = 64.0,
			HorizontalAlignment = HorizontalAlignment.Center
		};
	}

	public static Border SheetButton(string title, bool filled, Action action)
	{
		TextBlock textBlock = Kit.Text(title, 14.0, Kit.Semibold, Look.Brush(filled ? Colors.Black : Colors.White));
		textBlock.HorizontalAlignment = HorizontalAlignment.Center;
		textBlock.VerticalAlignment = VerticalAlignment.Center;
		return Kit.Tap(new Border
		{
			Height = 40.0,
			CornerRadius = new CornerRadius(20.0),
			Background = Look.Brush(filled ? Colors.White : Look.White(0.14)),
			Child = textBlock
		}, ShapedWindow.Guarded("sheet: " + title, action));
	}
}
