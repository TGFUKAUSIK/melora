using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Documents;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Melora.Audio;
using Melora.Ipc;
using Melora.Localization;
using Melora.Symbols;
using Melora.Ui.Mini;
using WinRT;

namespace Melora.Ui;

[WinRTRuntimeClassName("Microsoft.UI.Xaml.IUIElementOverrides")]
public sealed class MixerView : StackPanel
{
	private readonly Look look;

	private readonly bool compact;

	private readonly Action? done;

	private MixerState? state;

	private string shape = "\0";

	private readonly List<Action<MixerState>> binds = new List<Action<MixerState>>();

	private readonly List<PeakBar> peaks = new List<PeakBar>();

	private readonly Dictionary<ISlide, long> touched = new Dictionary<ISlide, long>();

	private static readonly Glyph NoIcon = new Glyph(61732, Filled: true);

	public event Action? MenuClosed;

	private static string L(string key)
	{
		return Strings.Get("Mixer." + key);
	}

	public MixerView(Look look, bool compact, Action? done = null)
	{
		this.look = look;
		this.compact = compact;
		this.done = done;
		base.Spacing = ((!compact) ? 14 : 0);
		base.Loaded += delegate
		{
			App.PeaksChanged -= PeaksArrived;
			App.PeaksChanged += PeaksArrived;
		};
		base.Unloaded += delegate
		{
			App.PeaksChanged -= PeaksArrived;
		};
		Build(null);
	}

	public void Update(MixerState? m)
	{
		state = m;
		if (Shape(m) != shape)
		{
			Build(m);
		}
		if (!(m != null))
		{
			return;
		}
		foreach (Action<MixerState> bind in binds)
		{
			bind(m);
		}
	}

	private static string Shape(MixerState? m)
	{
		if (m == null)
		{
			return "";
		}
		StringBuilder stringBuilder = new StringBuilder();
		foreach (OutputDevice output in m.Outputs)
		{
			stringBuilder.Append(output.Id).Append('\u0001').Append(output.Name)
				.Append('\u0001')
				.Append(output.Kind)
				.Append('\u0002');
		}
		stringBuilder.Append('|');
		foreach (AppAudio app in m.Apps)
		{
			stringBuilder.Append(app.Key).Append('\u0001').Append(app.Name)
				.Append('\u0001')
				.Append(app.IconPath)
				.Append('\u0002');
		}
		stringBuilder.Append('|').Append(m.PerAppOutput).Append('|')
			.Append(m.Brightness.HasValue);
		return stringBuilder.ToString();
	}

	private void Send(UiMessage m)
	{
		m.Type = "command";
		((App)Application.Current).Send(m);
	}

	private void SendLatest(UiMessage m)
	{
		m.Type = "command";
		((App)Application.Current).SendLatest(m.Name + "|" + m.Text, m);
	}

	private void Build(MixerState? m)
	{
		shape = Shape(m);
		base.Children.Clear();
		binds.Clear();
		peaks.Clear();
		touched.Clear();
		if (m == null)
		{
			TextBlock textBlock = Kit.Text(L("Unavailable"), 11.0, Kit.Regular, look.Secondary, wrap: true);
			base.Children.Add(compact ? Pad(textBlock, new Thickness(2.0, 6.0, 2.0, 6.0)) : Kit.Card(look, textBlock, new Thickness(12.0)));
		}
		else if (compact)
		{
			BuildCompact(m);
		}
		else
		{
			BuildPage(m);
		}
	}

	private static Border Pad(UIElement e, Thickness t)
	{
		return new Border
		{
			Padding = t,
			Child = e
		};
	}

	private void BuildPage(MixerState m)
	{
		List<UIElement> list = new List<UIElement>();
		foreach (OutputDevice output in m.Outputs)
		{
			if (list.Count > 0)
			{
				list.Add(Kit.Divider(look));
			}
			list.Add(OutputRow(output));
		}
		if (list.Count > 0)
		{
			list.Add(Kit.Divider(look));
		}
		list.Add((m.Outputs.Count > 0) ? MasterRow() : NoOutput());
		base.Children.Add(Kit.Group(look, L("Output"), null, list.ToArray()));
		if (m.Brightness.HasValue)
		{
			base.Children.Add(Kit.Group(look, L("Display"), null, BrightnessRow()));
		}
		List<UIElement> list2 = new List<UIElement>();
		foreach (AppAudio app in m.Apps)
		{
			if (list2.Count > 0)
			{
				list2.Add(Kit.Divider(look));
			}
			list2.Add(AppRow(app, m.PerAppOutput));
		}
		if (list2.Count == 0)
		{
			list2.Add(NoApps());
		}
		base.Children.Add(Kit.Group(look, L("Apps"), L("AppsCaption"), list2.ToArray()));
	}

	private void BuildCompact(MixerState m)
	{
		base.Children.Add(Heading(L("Output"), 0.0));
		foreach (OutputDevice output in m.Outputs)
		{
			base.Children.Add(OutputRow(output));
		}
		base.Children.Add((m.Outputs.Count > 0) ? MasterRow() : NoOutput());
		if (m.Brightness.HasValue)
		{
			base.Children.Add(BrightnessRow());
		}
		base.Children.Add(Rule());
		base.Children.Add(Heading(L("Apps"), 4.0));
		foreach (AppAudio app in m.Apps)
		{
			base.Children.Add(AppRow(app, m.PerAppOutput));
		}
		if (m.Apps.Count == 0)
		{
			base.Children.Add(NoApps());
		}
	}

	private TextBlock Heading(string title, double top)
	{
		TextBlock textBlock = Kit.Text(title.ToUpperInvariant(), 9.5, Kit.Semibold, look.Secondary);
		textBlock.CharacterSpacing = 50;
		textBlock.Margin = new Thickness(4.0, top, 0.0, 4.0);
		return textBlock;
	}

	private Rectangle Rule()
	{
		return new Rectangle
		{
			Height = 0.5,
			Fill = look.PrimaryBrush(0.12),
			Margin = new Thickness(2.0, 8.0, 2.0, 6.0)
		};
	}

	private UIElement NoApps()
	{
		return Note("NoApps");
	}

	private UIElement NoOutput()
	{
		return Note("NoOutput");
	}

	private UIElement Note(string key)
	{
		return Pad(Kit.Text(L(key), compact ? 11.0 : 11.5, Kit.Regular, look.Secondary, wrap: true), compact ? new Thickness(4.0, 4.0, 4.0, 6.0) : new Thickness(12.0, 11.0, 12.0, 11.0));
	}

	private Grid OutputRow(OutputDevice o)
	{
		Grid row = new Grid
		{
			ColumnSpacing = (compact ? 8 : 10)
		};
		row.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = GridLength.Auto
		});
		row.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = new GridLength(1.0, GridUnitType.Star)
		});
		row.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = GridLength.Auto
		});
		FrameworkElement frameworkElement;
		if (compact)
		{
			row.Height = 28.0;
			row.Padding = new Thickness(4.0, 0.0, 6.0, 0.0);
			frameworkElement = new Grid
			{
				Width = 18.0,
				Children = { (UIElement)Kit.Icon(OutputGlyph(o.Kind), 11.5, look.Label) }
			};
		}
		else
		{
			row.MinHeight = 34.0;
			row.Padding = new Thickness(12.0, 0.0, 12.0, 0.0);
			frameworkElement = Tile(Kit.Icon(OutputGlyph(o.Kind), 10.5, Look.Brush(look.Dark ? Look.White(0.92) : Look.Black(0.72))));
		}
		frameworkElement.VerticalAlignment = VerticalAlignment.Center;
		row.Children.Add(frameworkElement);
		TextBlock name = Kit.Text(o.Name, compact ? 12.0 : 12.5, Kit.Regular, look.Label);
		name.VerticalAlignment = VerticalAlignment.Center;
		Grid.SetColumn(name, 1);
		row.Children.Add(name);
		FrameworkElement check = Kit.Icon("checkmark", compact ? 9.5 : 10.0, compact ? look.Label : Look.Brush(look.Accent));
		if (check is FontIcon fontIcon)
		{
			fontIcon.FontWeight = Kit.Bold;
		}
		Grid.SetColumn(check, 2);
		row.Children.Add(check);
		Show(o.Id == state?.DefaultId);
		binds.Add(delegate(MixerState m)
		{
			Show(o.Id == m.DefaultId);
		});
		if (compact)
		{
			Hover(row);
		}
		Kit.Tap(row, delegate
		{
			if (!(state?.DefaultId == o.Id))
			{
				Send(new UiMessage
				{
					Name = "mixer.default",
					Text = o.Id
				});
				if (state != null)
				{
					Update(state with
					{
						DefaultId = o.Id
					});
				}
				done?.Invoke();
			}
		});
		return row;
		void Show(bool picked)
		{
			name.FontWeight = (picked ? Kit.Semibold : Kit.Regular);
			check.Visibility = ((!picked) ? Visibility.Collapsed : Visibility.Visible);
			if (compact)
			{
				row.Opacity = (picked ? 1.0 : 0.75);
			}
		}
	}

	private Grid MasterRow()
	{
		ISlide slide = Slider(state?.Volume ?? 0.0);
		PeakBar meter = new PeakBar(look, compact)
		{
			Key = ""
		};
		peaks.Add(meter);
		TextBlock level = Percent();
		Border speaker = new Border();
		FrameworkElement button = MuteButton(speaker, compact, delegate
		{
			bool flag = !(state?.Muted ?? false);
			Send(new UiMessage
			{
				Name = "mixer.mute",
				Arg = (flag ? 1 : 0)
			});
			if (state != null)
			{
				Update(state with
				{
					Muted = flag
				});
			}
		});
		if (state != null)
		{
			Show(state.Volume, state.Muted);
		}
		binds.Add(delegate(MixerState m)
		{
			Show(m.Volume, m.Muted);
		});
		slide.Changed += delegate(double v)
		{
			Touch(slide);
			SendLatest(new UiMessage
			{
				Name = "mixer.volume",
				Arg = Math.Round(v, 3)
			});
			if (state != null)
			{
				Show(v, state.Muted);
			}
		};
		return LevelRow(button, slide, meter, level, compact ? null : L("Volume"));
		void Show(double v, bool muted)
		{
			if (!Held(slide))
			{
				slide.Set(v);
			}
			((UIElement)slide).Opacity = (muted ? 0.45 : 1.0);
			level.Text = (muted ? L("Muted") : Pct(slide.Value));
			meter.Muted = muted;
			meter.Volume = slide.Value;
			speaker.Child = Kit.Icon(muted ? "speaker.slash.fill" : ((slide.Value < 0.34) ? "speaker.fill" : ((slide.Value < 0.67) ? "speaker.wave.2.fill" : "speaker.wave.3.fill")), compact ? 12.0 : 10.5, compact ? look.Label : Look.Brush(look.Dark ? Look.White(0.92) : Look.Black(0.72)));
			AutomationName(button, muted ? L("Unmute") : L("Mute"));
		}
	}

	private Grid BrightnessRow()
	{
		ISlide slide = Slider((state?.Brightness).GetValueOrDefault());
		TextBlock level = Percent();
		Border border = new Border
		{
			Child = Kit.Icon("sun.max.fill", compact ? 12.0 : 10.5, compact ? look.Label : Look.Brush(look.Dark ? Look.White(0.92) : Look.Black(0.72)))
		};
		double? num = state?.Brightness;
		if (num.HasValue)
		{
			double valueOrDefault = num.GetValueOrDefault();
			Show(valueOrDefault);
		}
		binds.Add(delegate(MixerState m)
		{
			double? brightness = m.Brightness;
			if (brightness.HasValue)
			{
				double valueOrDefault2 = brightness.GetValueOrDefault();
				Show(valueOrDefault2);
			}
		});
		slide.Changed += delegate(double v)
		{
			Touch(slide);
			SendLatest(new UiMessage
			{
				Name = "brightness",
				Arg = Math.Round(v, 3)
			});
			level.Text = Pct(v);
		};
		FrameworkElement lead = (compact ? ((FrameworkElement)new Grid
		{
			Width = 24.0,
			Height = 24.0,
			Children = { (UIElement)border }
		}) : ((FrameworkElement)Tile(border)));
		return LevelRow(lead, slide, null, level, compact ? null : L("Brightness"));
		void Show(double v)
		{
			if (!Held(slide))
			{
				slide.Set(v);
			}
			level.Text = Pct(slide.Value);
		}
	}

	private Grid LevelRow(FrameworkElement lead, ISlide slide, PeakBar? meter, TextBlock level, string? title)
	{
		Grid grid = new Grid
		{
			ColumnSpacing = (compact ? 8 : 10)
		};
		grid.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = GridLength.Auto
		});
		grid.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = new GridLength(1.0, GridUnitType.Star)
		});
		grid.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = new GridLength(compact ? 36 : 40)
		});
		if (compact)
		{
			grid.Height = 34.0;
			grid.Padding = new Thickness(1.0, 0.0, 4.0, 0.0);
		}
		else
		{
			grid.MinHeight = ((title != null) ? 50 : 42);
			grid.Padding = new Thickness(12.0, 6.0, 12.0, 6.0);
		}
		lead.VerticalAlignment = VerticalAlignment.Center;
		grid.Children.Add(lead);
		StackPanel stackPanel = new StackPanel
		{
			VerticalAlignment = VerticalAlignment.Center,
			Spacing = ((!compact) ? 2 : 0)
		};
		if (title != null)
		{
			stackPanel.Children.Add(Kit.Text(title, 12.5, Kit.Regular, look.Label));
		}
		stackPanel.Children.Add((UIElement)slide);
		if (meter != null)
		{
			stackPanel.Children.Add(meter);
		}
		Grid.SetColumn(stackPanel, 1);
		grid.Children.Add(stackPanel);
		level.VerticalAlignment = VerticalAlignment.Center;
		if (title != null)
		{
			level.Margin = new Thickness(0.0, 14.0, 0.0, 0.0);
		}
		Grid.SetColumn(level, 2);
		grid.Children.Add(level);
		return grid;
	}

	private Grid AppRow(AppAudio a, bool perAppOutput)
	{
		Grid grid = new Grid
		{
			ColumnSpacing = (compact ? 8 : 10)
		};
		grid.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = GridLength.Auto
		});
		grid.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = new GridLength(1.0, GridUnitType.Star)
		});
		grid.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = GridLength.Auto
		});
		if (compact)
		{
			grid.Height = 48.0;
			grid.Padding = new Thickness(1.0, 0.0, 0.0, 0.0);
		}
		else
		{
			grid.MinHeight = 54.0;
			grid.Padding = new Thickness(12.0, 7.0, 8.0, 7.0);
		}
		double side = (compact ? 22 : 24);
		FrameworkElement icon = AppIcon(a.IconPath, side);
		icon.VerticalAlignment = VerticalAlignment.Center;
		grid.Children.Add(icon);
		StackPanel stackPanel = new StackPanel
		{
			VerticalAlignment = VerticalAlignment.Center,
			Spacing = (compact ? 1 : 2)
		};
		Grid grid2 = new Grid
		{
			ColumnSpacing = 6.0
		};
		grid2.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = new GridLength(1.0, GridUnitType.Star)
		});
		grid2.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = GridLength.Auto
		});
		TextBlock name = Kit.Text(a.Name, compact ? 11.5 : 12.5, compact ? Kit.Medium : Kit.Regular, look.Label);
		name.VerticalAlignment = VerticalAlignment.Center;
		grid2.Children.Add(name);
		TextBlock where = null;
		if (perAppOutput)
		{
			Border border = OutputPill(a.Key, out where);
			Grid.SetColumn(border, 1);
			grid2.Children.Add(border);
		}
		stackPanel.Children.Add(grid2);
		ISlide slide = Slider(a.Volume);
		stackPanel.Children.Add((UIElement)slide);
		PeakBar meter = new PeakBar(look, compact)
		{
			Key = a.Key
		};
		peaks.Add(meter);
		stackPanel.Children.Add(meter);
		Grid.SetColumn(stackPanel, 1);
		grid.Children.Add(stackPanel);
		Border speaker = new Border();
		FrameworkElement button = MuteButton(speaker, bare: true, delegate
		{
			AppAudio appAudio = Find(a.Key);
			bool to = !(appAudio?.Muted ?? false);
			Send(new UiMessage
			{
				Name = "mixer.app.mute",
				Text = a.Key,
				Arg = (to ? 1 : 0)
			});
			if (state != null && appAudio != null)
			{
				MixerView mixerView = this;
				List<AppAudio> list = new List<AppAudio>();
				list.AddRange(state.Apps.Select((AppAudio x) => (!(x.Key == a.Key)) ? x : x with
				{
					Muted = to
				}));
				MixerState mixerState = state with { Apps = list };
				mixerView.Update(mixerState);			}
		});
		button.VerticalAlignment = VerticalAlignment.Center;
		Grid.SetColumn(button, 2);
		grid.Children.Add(button);
		Show(a);
		binds.Add(delegate(MixerState m)
		{
			AppAudio appAudio = m.Apps.FirstOrDefault((AppAudio x) => x.Key == a.Key);
			if ((object)appAudio != null)
			{
				Show(appAudio);
			}
		});
		slide.Changed += delegate(double v)
		{
			Touch(slide);
			meter.Volume = v;
			SendLatest(new UiMessage
			{
				Name = "mixer.app.volume",
				Text = a.Key,
				Arg = Math.Round(v, 3)
			});
		};
		return grid;
		void Show(AppAudio x)
		{
			if (!Held(slide))
			{
				slide.Set(x.Volume);
			}
			((UIElement)slide).Opacity = (x.Muted ? 0.45 : 1.0);
			meter.Muted = x.Muted;
			meter.Volume = slide.Value;
			speaker.Child = Kit.Icon(x.Muted ? "speaker.slash.fill" : "speaker.wave.2.fill", compact ? 11.0 : 11.5, x.Muted ? look.Label : look.Secondary);
			AutomationName(button, x.Muted ? L("Unmute") : L("Mute"));
			name.Opacity = (x.Active ? 1.0 : 0.6);
			icon.Opacity = (x.Active ? 1.0 : 0.6);
			if (where != null)
			{
				where.Text = OutputName(x.OutputId);
			}
		}
	}

	private AppAudio? Find(string key)
	{
		return state?.Apps.FirstOrDefault((AppAudio x) => x.Key == key);
	}

	private Border OutputPill(string key, out TextBlock text)
	{
		StackPanel stackPanel = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			Spacing = 4.0
		};
		text = Kit.Text(L("Default"), compact ? 9.5 : 10.0, Kit.Regular, look.Secondary);
		text.MaxWidth = (compact ? 110 : 130);
		text.VerticalAlignment = VerticalAlignment.Center;
		stackPanel.Children.Add(text);
		stackPanel.Children.Add(Kit.Icon("chevron.down", 6.5, look.Secondary));
		Border pill = new Border
		{
			CornerRadius = new CornerRadius(8.0),
			Padding = new Thickness(6.0, 1.5, 5.0, 1.5),
			Background = look.PrimaryBrush(look.Dark ? 0.1 : 0.06),
			VerticalAlignment = VerticalAlignment.Center,
			Child = stackPanel
		};
		AutomationName(pill, L("PlaysOn"));
		return Kit.Tap(pill, delegate
		{
			PickOutput(pill, key);
		});
	}

	private string OutputName(string? id)
	{
		object obj;
		if (id != null)
		{
			obj = state?.Outputs.FirstOrDefault((OutputDevice o) => o.Id == id)?.Name;
			if (obj == null)
			{
				return L("Default");
			}
		}
		else
		{
			obj = L("Default");
		}
		return (string)obj;
	}

	private void PickOutput(FrameworkElement at, string key)
	{
		if (state == null)
		{
			return;
		}
		string current = Find(key)?.OutputId;
		MenuFlyout menu = new MenuFlyout();
		Item(L("DefaultOutput"), null);
		menu.Items.Add(new MenuFlyoutSeparator());
		foreach (OutputDevice output in state.Outputs)
		{
			Item(output.Name, output.Id);
		}
		menu.Closed += delegate
		{
			this.MenuClosed?.Invoke();
		};
		menu.ShowAt(at);
		void Item(string title, string? id)
		{
			ToggleMenuFlyoutItem toggleMenuFlyoutItem = new ToggleMenuFlyoutItem
			{
				Text = title,
				IsChecked = (id == current)
			};
			toggleMenuFlyoutItem.Click += delegate
			{
				Send(new UiMessage
				{
					Name = "mixer.app.output",
					Text = key,
					Target = id
				});
				if (state != null)
				{
					MixerView mixerView = this;
					List<AppAudio> list = new List<AppAudio>();
					list.AddRange(state.Apps.Select((AppAudio x) => (!(x.Key == key)) ? x : x with
					{
						OutputId = id
					}));
					MixerState mixerState = state with { Apps = list };
					mixerView.Update(mixerState);				}
			};
			menu.Items.Add(toggleMenuFlyoutItem);
		}
	}

	private Border Tile(UIElement symbol)
	{
		return new Border
		{
			Width = 22.0,
			Height = 22.0,
			CornerRadius = new CornerRadius(5.94),
			Background = Look.Brush(look.Dark ? Look.White(0.12) : Look.Black(0.06)),
			BorderBrush = Look.Brush(look.Dark ? Look.White(0.1) : Look.Black(0.06)),
			BorderThickness = new Thickness(0.5),
			Child = symbol
		};
	}

	private FrameworkElement MuteButton(Border speaker, bool bare, Action toggle)
	{
		return Kit.Tap(bare ? ((FrameworkElement)new Grid
		{
			Width = 24.0,
			Height = 24.0,
			Children = { (UIElement)speaker }
		}) : ((FrameworkElement)Tile(speaker)), toggle);
	}

	private ISlide Slider(double value)
	{
		ISlide slide2;
		if (!compact)
		{
			ISlide slide = new MacSlider(look, double.NaN, value);
			slide2 = slide;
		}
		else
		{
			ISlide slide = new CapsuleBar(look, value);
			slide2 = slide;
		}
		ISlide s = slide2;
		if (compact)
		{
			((UIElement)s).PointerWheelChanged += delegate(object o, PointerRoutedEventArgs e)
			{
				int mouseWheelDelta = e.GetCurrentPoint((UIElement)o).Properties.MouseWheelDelta;
				double num = Math.Clamp(Math.Round((s.Value + (double)mouseWheelDelta / 120.0 * 0.02) * 100.0) / 100.0, 0.0, 1.0);
				e.Handled = true;
				if (!(Math.Abs(num - s.Value) < 0.001))
				{
					s.Set(num);
					((CapsuleBar)s).Raise(num);
				}
			};
		}
		return s;
	}

	private void Touch(ISlide s)
	{
		touched[s] = Environment.TickCount64;
	}

	private bool Held(ISlide s)
	{
		if (!s.Dragging)
		{
			if (touched.TryGetValue(s, out var value))
			{
				return Environment.TickCount64 - value < 600;
			}
			return false;
		}
		return true;
	}

	private TextBlock Percent()
	{
		TextBlock textBlock = Kit.Text("", compact ? 10.5 : 11.0, Kit.Regular, look.Secondary);
		textBlock.HorizontalAlignment = HorizontalAlignment.Right;
		textBlock.TextAlignment = TextAlignment.Right;
		Typography.SetNumeralAlignment(textBlock, FontNumeralAlignment.Tabular);
		return textBlock;
	}

	private static string Pct(double v)
	{
		return string.Format(L("Percent"), (int)Math.Round(v * 100.0));
	}

	private static void AutomationName(DependencyObject e, string name)
	{
		AutomationProperties.SetName(e, name);
	}

	private void Hover(Grid row)
	{
		row.CornerRadius = new CornerRadius(7.0);
		row.Background = new SolidColorBrush(Colors.Transparent);
		row.PointerEntered += delegate
		{
			row.Background = look.PrimaryBrush(0.07);
		};
		row.PointerExited += delegate
		{
			row.Background = new SolidColorBrush(Colors.Transparent);
		};
	}

	private void PeaksArrived(IReadOnlyDictionary<string, double> p)
	{
		foreach (PeakBar peak in peaks)
		{
			peak.Take(p.TryGetValue(peak.Key, out var value) ? value : 0.0);
		}
	}

	public void Quiet()
	{
		foreach (PeakBar peak in peaks)
		{
			peak.Take(0.0, at: true);
		}
	}

	public static Glyph OutputGlyph(OutputKind kind)
	{
		return kind switch
		{
			OutputKind.Headphones => new Glyph(62582, Filled: true), 
			OutputKind.Bluetooth => new Glyph(63240, Filled: true), 
			OutputKind.Hdmi => new Glyph(60867, Filled: true), 
			OutputKind.DisplayPort => new Glyph(62298, Filled: true), 
			OutputKind.Usb => new Glyph(60253, Filled: true), 
			_ => new Glyph(60236, Filled: true), 
		};
	}

	private FrameworkElement AppIcon(string? path, double side)
	{
		Grid grid = new Grid
		{
			Width = side,
			Height = side
		};
		grid.Children.Add(Kit.Icon(NoIcon, side * 0.62, look.Secondary));
		if (path != null)
		{
			Fill(grid, path, side);
		}
		return grid;
	}

	private static async Task Fill(Grid holder, string path, double side)
	{
		ImageSource imageSource = await AppIconCache.Get(path);
		if (!(imageSource == null))
		{
			holder.Children.Clear();
			holder.Children.Add(new Image
			{
				Source = imageSource,
				Width = side,
				Height = side,
				Stretch = Stretch.Uniform
			});
		}
	}
}
