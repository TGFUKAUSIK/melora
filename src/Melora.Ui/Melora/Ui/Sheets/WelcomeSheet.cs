using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Microsoft.UI.Xaml.Shapes;
using Melora.Desktop;
using Melora.Displays;
using Melora.Ipc;
using Melora.Keys;
using Melora.Localization;
using Melora.Settings;
using Melora.Ui.Mini;
using Melora.Wallpapers;
using Windows.Foundation;
using Windows.UI;

namespace Melora.Ui.Sheets;

public sealed class WelcomeSheet
{
	public enum Page
	{
		Hello,
		Music,
		Tour,
		Lock,
		Desktop,
		More,
		Done
	}

	public enum Step
	{
		Point,
		Click,
		Drag
	}

	private static readonly Color Green = Look.Rgba(0.2, 0.84, 0.4);

	private readonly NotchSheetWindow window;

	private readonly Grid body = new Grid();

	private TourCardWindow? card;

	private Page page;

	private Step step;

	private bool stepDone;

	private bool openAtLogin = true;

	private bool moving;

	private int[]? anchor;

	private bool dismissed;

	private bool openedForDrag;

	private const double DesktopHeight = 665.0;

	private const double DesktopWrap = 180.0;


	private static int? originals;

	private const double ExampleW = 300.0;

	private const double ExampleH = 120.0;

	public bool Shown
	{
		get
		{
			if (!window.Shown)
			{
				return card?.Shown ?? false;
			}
			return true;
		}
	}

	private static bool Welcomed
	{
		get
		{
			MeloraSettings? settings = App.State.Settings;
			JsonElement value = default(JsonElement);
			if (settings != null && settings.Other?.TryGetValue("welcomed", out value) == true)
			{
				return value.ValueKind == JsonValueKind.True;
			}
			return false;
		}
	}

	public Step CurrentStep => step;

	public bool StepDone => stepDone;

	public bool HasMusic => MusicNow;

	internal static bool MusicNow => UiMessage.MusicIn(App.State);

	private static string L(string key)
	{
		return Strings.Get("Welcome." + key);
	}

	public WelcomeSheet()
	{
		window = new NotchSheetWindow(Size(Page.Hello));
		window.SetContent(body);
		window.Closed_ += ShapedWindow.Guarded("welcome: closed", delegate
		{
			body.Children.Clear();
			if (dismissed)
			{
				dismissed = false;
				((App)Application.Current).WindowClosed();
			}
			else if (page != Page.Tour)
			{
				Finished();
			}
		});
		App.StateChanged += ShapedWindow.Guarded("welcome: state", delegate
		{
			if (page == Page.Tour)
			{
				card?.Update();
				OpenForDrag();
			}
		});
		App.IslandSeen += delegate(string what)
		{
			ShapedWindow.Guarded("welcome: island", delegate
			{
				Saw(what);
			})();
		};
	}

	internal WelcomeSheet(Page posed)
	{
		window = null;
		page = posed;
		Show();
	}

	internal (UIElement body, Size size) Posed()
	{
		return (body: body, size: Size(page));
	}

	internal static Size Size(Page p)
	{
		return p switch
		{
			Page.Hello => new Size(360f, 470f), 
			Page.Music => new Size(360f, 400f), 
			Page.More => new Size(360f, 455f), 
			Page.Lock => new Size(360f, (App.State.ScreenSaverBlocked == null) ? 520 : 470), 
			Page.Desktop => new Size(360.0, 665.0), 
			_ => new Size(360f, 430f), 
		};
	}

	public void Open(int[]? anchor)
	{
		this.anchor = anchor;
		if (!window.Shown && page != Page.Tour)
		{
			TourCardWindow? tourCardWindow = card;
			if ((object)tourCardWindow == null || !tourCardWindow.Shown)
			{
				page = Page.Hello;
				step = Step.Point;
				stepDone = false;
				moving = false;
				dismissed = false;
				((App)Application.Current).Send(new UiMessage
				{
					Type = "command",
					Name = "flag",
					Text = "miniTourSeen",
					Arg = 0.0
				});
				openAtLogin = App.State.Login == true || !Welcomed;
				Show();
				window.Open(anchor);
				return;
			}
		}
		if (window.Shown)
		{
			window.KeepOnTop(on: true);
			window.Open(anchor);
		}
	}

	private void Show()
	{
		body.Children.Clear();
		Size to = Size(this.page);
		StackPanel stackPanel = this.page switch
		{
			Page.Hello => Hello(), 
			Page.Music => Music(), 
			Page.Lock => Lock(), 
			Page.Desktop => Desktop(), 
			Page.More => More(), 
			Page.Done => Done(), 
			_ => new StackPanel(), 
		};
		body.Children.Add(stackPanel);
		StackPanel stackPanel2 = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			Spacing = 6.0,
			HorizontalAlignment = HorizontalAlignment.Center,
			VerticalAlignment = VerticalAlignment.Bottom,
			Margin = new Thickness(0.0, 0.0, 0.0, 22.0)
		};
		Page[] values = Enum.GetValues<Page>();
		foreach (Page page in values)
		{
			stackPanel2.Children.Add(new Border
			{
				Width = ((page == this.page) ? 16 : 6),
				Height = 6.0,
				CornerRadius = new CornerRadius(3.0),
				Background = Look.Brush(Look.White((page == this.page) ? 0.9 : 0.25))
			});
		}
		body.Children.Add(stackPanel2);
		body.Height = to.Height - 64.0;
		stackPanel.Opacity = 0.0;
		Kit.Fade(stackPanel, 1.0, 0.3);
		window?.Resize(to);
		window?.KeepOnTop(on: true);
	}

	private void Next()
	{
		if (moving || window == null)
		{
			return;
		}
		switch (page)
		{
		case Page.Hello:
			page = Page.Music;
			Show();
			break;
		case Page.Music:
			Send("login", openAtLogin ? 1 : 0);
			step = Step.Point;
			stepDone = false;
			page = Page.Tour;
			moving = true;
			openedForDrag = false;
			window.Close_();
			After(0.5, delegate
			{
				moving = false;
				if (page == Page.Tour)
				{
					if ((object)card == null)
					{
						card = new TourCardWindow(this);
					}
					card.Open(anchor);
				}
			});
			break;
		case Page.Tour:
			card?.Hide();
			IslandFree();
			page = Page.Lock;
			moving = true;
			After(0.5, delegate
			{
				moving = false;
				if (page == Page.Lock)
				{
					Show();
					window.Open(anchor);
				}
			});
			break;
		case Page.Lock:
			page = Page.Desktop;
			Show();
			break;
		case Page.Desktop:
			page = Page.More;
			Show();
			break;
		case Page.More:
			page = Page.Done;
			Send("welcomed");
			Show();
			break;
		case Page.Done:
			window.Close_();
			break;
		}
	}

	public void Dismiss()
	{
		if (!window.Shown)
		{
			TourCardWindow? tourCardWindow = card;
			if (((object)tourCardWindow == null || !tourCardWindow.Shown) && !moving)
			{
				return;
			}
		}
		card?.Hide();
		IslandFree();
		page = Page.Hello;
		moving = false;
		if (window.Shown)
		{
			dismissed = true;
			window.Close_();
		}
		else
		{
			((App)Application.Current).WindowClosed();
		}
	}

	private void Finished()
	{
		Send("welcomed");
		card?.Hide();
		moving = false;
		((App)Application.Current).WindowClosed();
	}

	private void After(double seconds, Action action)
	{
		DispatcherQueueTimer timer = window.DispatcherQueue.CreateTimer();
		timer.Interval = TimeSpan.FromSeconds(seconds);
		timer.IsRepeating = false;
		timer.Tick += delegate
		{
			timer.Stop();
			ShapedWindow.Guarded("welcome: later", action)();
		};
		timer.Start();
	}

	private void Saw(string what)
	{
		Step? step = what switch
		{
			"hover" => Step.Point, 
			"open" => Step.Click, 
			"drop" => Step.Drag, 
			_ => null, 
		};
		if (page != Page.Tour || stepDone || !step.HasValue)
		{
			return;
		}
		Step s = step.GetValueOrDefault();
		if (s < this.step)
		{
			return;
		}
		this.step = s;
		stepDone = true;
		card?.Update();
		After(1.1, delegate
		{
			if (page == Page.Tour && this.step == s && stepDone)
			{
				Advance();
			}
		});
	}

	public void SkipStep()
	{
		if (page == Page.Tour && !moving)
		{
			Advance();
		}
	}

	private void Advance()
	{
		stepDone = false;
		if (step < Step.Drag)
		{
			step++;
			card?.Update();
			OpenForDrag();
		}
		else
		{
			Next();
		}
	}

	private void OpenForDrag()
	{
		if (page == Page.Tour && step == Step.Drag && !stepDone && !openedForDrag && MusicNow)
		{
			openedForDrag = true;
			Send("island.tour", 1.0);
		}
	}

	private void IslandFree()
	{
		if (openedForDrag || page == Page.Tour)
		{
			openedForDrag = false;
			Send("island.tour", 0.0);
		}
	}

	public void CloseAll()
	{
		card?.Hide();
		IslandFree();
		page = Page.Done;
		Finished();
	}

	private StackPanel Hello()
	{
		StackPanel obj = new StackPanel
		{
			Spacing = 18.0
		};
		Grid grid = new Grid
		{
			Height = 190.0
		};
		grid.Children.Add(new Ellipse
		{
			Width = 240.0,
			Height = 240.0,
			Margin = new Thickness(0.0, -25.0, 0.0, -25.0),
			Fill = new RadialGradientBrush
			{
				GradientStops = 
				{
					new GradientStop
					{
						Color = Look.White(0.14),
						Offset = 1.0 / 3.0
					},
					new GradientStop
					{
						Color = Look.White(0.0),
						Offset = 1.0
					}
				}
			}
		});
		grid.Children.Add(Art.Vinyl(null, 150.0, spinning: true));
		obj.Children.Add(grid);
		StackPanel stackPanel = new StackPanel
		{
			Spacing = 3.5
		};
		stackPanel.Children.Add(Center(Kit.Text(L("Title"), 24.0, Kit.Bold, White(1.0))));
		TextBlock textBlock = Center(Kit.Text(L("Line"), 13.5, Kit.Regular, White(0.65), wrap: true));
		textBlock.Margin = new Thickness(36.0, 0.0, 36.0, 0.0);
		stackPanel.Children.Add(textBlock);
		obj.Children.Add(stackPanel);
		Border border = CodeSheet.SheetButton(L("GetStarted"), filled: true, Next);
		border.Margin = new Thickness(44.0, 4.0, 44.0, 0.0);
		obj.Children.Add(border);
		return obj;
	}

	private StackPanel Music()
	{
		StackPanel obj = new StackPanel
		{
			Spacing = 14.0,
			Padding = new Thickness(30.0, 0.0, 30.0, 0.0),
			Children = 
			{
				(UIElement)Badge("music.note"),
				(UIElement)Center(Kit.Text(L("MusicTitle"), 20.0, Kit.Bold, White(1.0))),
				(UIElement)Center(Kit.Text(L("MusicLine"), 12.5, Kit.Regular, White(0.65), wrap: true))
			}
		};
		MacSwitch macSwitch = new MacSwitch(new Look(dark: true), openAtLogin);
		macSwitch.Toggled += delegate(bool on)
		{
			openAtLogin = on;
		};
		obj.Children.Add(Card(Feature(SettingIcon("power"), L("Login"), L("LoginLine"), macSwitch, beta: false, 52.0, 13.5, medium: true)));
		Border border = CodeSheet.SheetButton(L("Continue"), filled: true, Next);
		border.Margin = new Thickness(0.0, 4.0, 0.0, 0.0);
		obj.Children.Add(border);
		return obj;
	}

	private StackPanel Lock()
	{
		MeloraSettings MeloraSettings = App.State.Settings ?? new MeloraSettings();
		StackPanel obj = new StackPanel
		{
			Spacing = 12.0,
			Padding = new Thickness(26.0, 0.0, 26.0, 0.0),
			Children = 
			{
				(UIElement)Center(Kit.Text(L("LockTitle"), 20.0, Kit.Bold, White(1.0))),
				(UIElement)Center(Kit.Text(L("LockLine"), 12.5, Kit.Regular, White(0.6), wrap: true))
			}
		};
		StackPanel stackPanel = new StackPanel();
		bool lockScreen = MeloraSettings.LockScreen;
		UIElementCollection children = stackPanel.Children;
		string text = MiniShell.UsableShortcut("lock", MeloraSettings.meloraLockHotkey);
		children.Add((text != null) ? Feature(SettingIcon("keyboard.fill"), string.Format(L("LockKeys"), text), L(lockScreen ? "LockKeysLine" : "LockKeysLineOff"), null) : Feature(SettingIcon("keyboard.fill"), L("LockTray"), L(lockScreen ? "LockTrayLine" : "LockTrayLineOff"), null));
		if (App.State.ScreenSaverBlocked == null)
		{
			stackPanel.Children.Add(Divider());
			stackPanel.Children.Add(Feature(SettingIcon("display"), L("LockSaver"), L("LockSaverLine"), null));
		}
		stackPanel.Children.Add(Divider());
		stackPanel.Children.Add(Feature(SettingIcon("hand.tap.fill"), L("LockSwitch"), L("LockSwitchLine"), null));
		stackPanel.Children.Add(Divider());
		stackPanel.Children.Add(Feature(SettingIcon("lock.open.fill"), L("LockLeave"), L("LockLeaveLine"), null));
		stackPanel.Children.Add(Divider());
		stackPanel.Children.Add(Feature(SettingIcon("paintpalette.fill"), L("LockLook"), L("LockLookLine"), null));
		obj.Children.Add(Card(stackPanel));
		Border border = CodeSheet.SheetButton(L("Continue"), filled: true, Next);
		border.Margin = new Thickness(0.0, 2.0, 0.0, 0.0);
		obj.Children.Add(border);
		return obj;
	}

	private StackPanel Desktop()
	{
		MeloraSettings MeloraSettings = App.State.Settings ?? new MeloraSettings();
		Look look = new Look(dark: true);
		StackPanel obj = new StackPanel
		{
			Spacing = 10.0,
			Padding = new Thickness(26.0, 0.0, 26.0, 0.0),
			Children = 
			{
				(UIElement)Center(Kit.Text(L("DesktopTitle"), 20.0, Kit.Bold, White(1.0))),
				(UIElement)Center(Kit.Text(L("DesktopLine"), 12.5, Kit.Regular, White(0.6), wrap: true)),
				(UIElement)DesktopExample(look)
			}
		};
		StackPanel stackPanel = new StackPanel
		{
			Children = 
			{
				(UIElement)Feature(SettingIcon("clock"), Strings.Get("Mini.Clock.Switch"), L("DesktopClockLine"), SettingSwitch(look, MeloraSettings.DesktopClock, delegate(MeloraSettings x, bool v)
				{
					x.DesktopClock = v;
				}), beta: false, 50.0, 13.0, medium: false, 180.0),
				(UIElement)Divider(),
				(UIElement)Feature(SettingIcon("play.circle.fill"), Strings.Get("Mini.DesktopPlayer.Switch"), L("DesktopPlayerLine"), SettingSwitch(look, MeloraSettings.DesktopPlayer, delegate(MeloraSettings x, bool v)
				{
					x.DesktopPlayer = v;
				}), beta: false, 50.0, 13.0, medium: false, 180.0),
				(UIElement)Divider(),
				(UIElement)Feature(SettingIcon("cursorarrow.motionlines"), Strings.Get("Mini.WallpaperFx.Parallax"), L("DesktopParallaxLine"), SettingSwitch(look, MeloraSettings.WallpaperParallax, delegate(MeloraSettings x, bool v)
				{
					x.WallpaperParallax = v;
				}), beta: false, 50.0, 13.0, medium: false, 180.0),
				(UIElement)Divider(),
				(UIElement)Feature(SettingIcon("cloud.rain.fill"), Strings.Get("Mini.WallpaperFx.Weather"), L("DesktopWeatherLine"), SettingSwitch(look, MeloraSettings.WallpaperWeather, delegate(MeloraSettings x, bool v)
				{
					x.WallpaperWeather = v;
				}), beta: false, 50.0, 13.0, medium: false, 180.0),
				(UIElement)Divider()
			}
		};
		int valueOrDefault = originals.GetValueOrDefault();
		int num;
		if (!originals.HasValue)
		{
			valueOrDefault = BundledWallpapers.ShippedCount();
			originals = valueOrDefault;
			num = valueOrDefault;
		}
		else
		{
			num = valueOrDefault;
		}
		int num2 = num;
		stackPanel.Children.Add(Feature(SettingIcon("photo.on.rectangle.angled"), (num2 > 0) ? string.Format(L("Originals"), num2) : Strings.Get("Mini.Wallpapers"), L("OriginalsLine"), GalleryButton()));
		obj.Children.Add(Card(stackPanel));
		TextBlock textBlock = Center(Kit.Text(L("DesktopMore"), 11.5, Kit.Regular, White(0.45), wrap: true));
		textBlock.Margin = new Thickness(0.0, -4.0, 0.0, 0.0);
		obj.Children.Add(textBlock);
		Border border = CodeSheet.SheetButton(L("Continue"), filled: true, Next);
		border.Margin = new Thickness(0.0, 2.0, 0.0, 0.0);
		obj.Children.Add(border);
		return obj;
	}

	private FrameworkElement DesktopExample(Look look)
	{
		(double W, double H) tuple = Box();
		double item = tuple.W;
		double item2 = tuple.H;
		PreviewPicture picture = new PreviewPicture(look, "desktop", null, item, item2, DesktopSignature, () => window?.Shown ?? false)
		{
			Minutely = Previews.ShowsClock("desktop", null),
			HorizontalAlignment = HorizontalAlignment.Center,
			VerticalAlignment = VerticalAlignment.Center,
			Fixture = delegate
			{
				MeloraSettings settings = App.State.Settings;
				return (settings == null || (!settings.DesktopClock && !settings.DesktopPlayer)) ? "desktop-clock-off" : "desktop-clock";
			}
		};
		Action changed = ShapedWindow.Guarded("welcome: example", Changed);
		bool hearing = false;
		picture.Loaded += delegate
		{
			if (!hearing)
			{
				App.StateChanged += changed;
				hearing = true;
			}
		};
		picture.Unloaded += delegate
		{
			if (hearing)
			{
				App.StateChanged -= changed;
				hearing = false;
			}
		};
		return new Grid
		{
			Height = 120.0,
			Children = { (UIElement)picture }
		};
		static (double W, double H) Box()
		{
			DisplayInfo displayInfo = ClockMonitors.Shown(App.State.Settings ?? new MeloraSettings(), App.State.Displays ?? new List<DisplayInfo>());
			double num = (((object)displayInfo != null && displayInfo.Width > 0 && displayInfo.Height > 0) ? ((double)displayInfo.Width / (double)displayInfo.Height) : 1.7777777777777777);
			if (!(num >= 2.5))
			{
				return (W: Math.Round(120.0 * num), H: 120.0);
			}
			return (W: 300.0, H: Math.Round(300.0 / num));
		}
		void Changed()
		{
			var (width, height) = Box();
			picture.SetBox(width, height);
			picture.Refresh();
		}
	}

	private static string DesktopSignature()
	{
		UiMessage state = App.State;
		List<DisplayInfo> displays = state.Displays;
		string value = ((displays != null) ? string.Join(",", displays.Select((DisplayInfo d) => $"{d.Id}:{d.Left},{d.Top},{d.Width}x{d.Height}@{d.Scale}{(d.Main ? "*" : "")}")) : "");
		TrackState track = state.Track;
		string value2 = (((object)track != null) ? $"{track.ArtworkKey}|{track.Track.Title}|{track.Track.Artist}|{track.Track.Playing}" : "");
		return $"{PreviewSignature.Of(state.Settings ?? new MeloraSettings(), "desktop")}|{state.Wallpaper}|{value}|{value2}|{state.Licence?.Status}";
	}

	private Border GalleryButton()
	{
		TextBlock textBlock = Kit.Text(L("OpenGallery"), 11.5, Kit.Semibold, White(1.0));
		textBlock.VerticalAlignment = VerticalAlignment.Center;
		return Kit.Tap(new Border
		{
			Height = 24.0,
			Padding = new Thickness(10.0, 0.0, 10.0, 0.0),
			CornerRadius = new CornerRadius(12.0),
			Background = White(0.14),
			Child = textBlock
		}, ShapedWindow.Guarded("welcome: gallery", delegate
		{
			window?.KeepOnTop(on: false);
			((App)Application.Current).Send(new UiMessage
			{
				Type = "command",
				Name = "open",
				Text = "wallpapers"
			});
		}));
	}

	public void GalleryHidden()
	{
		NotchSheetWindow notchSheetWindow = window;
		if ((object)notchSheetWindow != null && notchSheetWindow.Shown)
		{
			window.KeepOnTop(on: true);
		}
	}

	private static MacSwitch SettingSwitch(Look look, bool on, Action<MeloraSettings, bool> set)
	{
		MacSwitch macSwitch = new MacSwitch(look, on, mini: true);
		macSwitch.Toggled += delegate(bool v)
		{
			MeloraSettings MeloraSettings = App.State.Settings ?? new MeloraSettings();
			set(MeloraSettings, v);
			((App)Application.Current).SendSettings(MeloraSettings);
		};
		return macSwitch;
	}

	private StackPanel More()
	{
		MeloraSettings MeloraSettings = App.State.Settings ?? new MeloraSettings();
		Look look = new Look(dark: true);
		StackPanel obj = new StackPanel
		{
			Spacing = 12.0,
			Padding = new Thickness(26.0, 0.0, 26.0, 0.0),
			Children = 
			{
				(UIElement)Center(Kit.Text(L("MoreTitle"), 20.0, Kit.Bold, White(1.0))),
				(UIElement)Center(Kit.Text(L("MoreLine"), 12.5, Kit.Regular, White(0.6), wrap: true))
			}
		};
		StackPanel stackPanel = new StackPanel
		{
			Children = 
			{
				(UIElement)Feature(SettingIcon("lock.fill"), L("LockScreen"), L("LockScreenLine"), Switch(MeloraSettings.LockScreen, delegate(MeloraSettings x, bool v)
				{
					x.LockScreen = v;
				})),
				(UIElement)Divider(),
				(UIElement)Feature(SettingIcon("waveform"), L("BeatGlow"), L("BeatGlowLine"), Switch(MeloraSettings.BeatGlow, delegate(MeloraSettings x, bool v)
				{
					x.BeatGlow = v;
				})),
				(UIElement)Divider(),
				(UIElement)Feature(SettingIcon("keyboard.fill"), L("KeySounds"), L("KeySoundsLine"), Switch(MeloraSettings.KeySounds, delegate(MeloraSettings x, bool v)
				{
					x.KeySounds = v;
				})),
				(UIElement)Divider()
			}
		};
		KeycapColor keycapColor = KeycapColor.Find(MeloraSettings.SpeedColor);
		Keycap.Colors colours = new Keycap.Colors(Hex(keycapColor.Shine), Hex(keycapColor.Top), Hex(keycapColor.Side), Hex(keycapColor.Legend));
		Border cap = new Border
		{
			Child = Keycap.Make(colours, 30.0, MeloraSettings.SpeedShown ? Melora.Ui.Mini.BuddyMood.Typing : Melora.Ui.Mini.BuddyMood.Resting)
		};
		MacSwitch macSwitch = Switch(MeloraSettings.SpeedShown, delegate(MeloraSettings x, bool v)
		{
			x.SpeedShown = v;
		});
		macSwitch.Toggled += delegate(bool on)
		{
			cap.Child = Keycap.Make(colours, 30.0, on ? Melora.Ui.Mini.BuddyMood.Typing : Melora.Ui.Mini.BuddyMood.Resting);
		};
		stackPanel.Children.Add(Feature(cap, keycapColor.Buddy, L("BuddyLine"), macSwitch, beta: false, 50.0, 13.0, medium: false, 176.0));
		obj.Children.Add(Card(stackPanel));
		Border border = CodeSheet.SheetButton(L("Continue"), filled: true, Next);
		border.Margin = new Thickness(0.0, 2.0, 0.0, 0.0);
		obj.Children.Add(border);
		return obj;
		MacSwitch Switch(bool on, Action<MeloraSettings, bool> set)
		{
			return SettingSwitch(look, on, set);
		}
	}

	private StackPanel Done()
	{
		StackPanel obj = new StackPanel
		{
			Spacing = 14.0,
			Children = 
			{
				(UIElement)Ring(),
				(UIElement)Center(Kit.Text(L("DoneTitle"), 20.0, Kit.Bold, White(1.0)))
			}
		};
		StackPanel stackPanel = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			Spacing = 6.0,
			HorizontalAlignment = HorizontalAlignment.Center
		};
		stackPanel.Children.Add(Kit.Text(L("SettingsUnder"), 13.0, Kit.Regular, White(0.7)));
		stackPanel.Children.Add(new Border
		{
			CornerRadius = new CornerRadius(10.0),
			Padding = new Thickness(7.0, 3.0, 7.0, 3.0),
			Background = White(0.16),
			Child = new Image
			{
				Source = new BitmapImage(new Uri("ms-appx:///Assets/Melora.png"))
				{
					DecodePixelWidth = 32
				},
				Width = 14.0,
				Height = 14.0
			}
		});
		stackPanel.Children.Add(Kit.Text(L("InTheTray"), 13.0, Kit.Regular, White(0.7)));
		obj.Children.Add(stackPanel);
		obj.Children.Add(Center(Kit.Text(L("TourThere"), 11.5, Kit.Regular, White(0.45), wrap: true)));
		Border border = CodeSheet.SheetButton(L("Start"), filled: true, Next);
		border.Margin = new Thickness(44.0, 4.0, 44.0, 0.0);
		obj.Children.Add(border);
		return obj;
	}

	private static Color Hex(uint v)
	{
		return Color.FromArgb(byte.MaxValue, (byte)(v >> 16), (byte)(v >> 8), (byte)v);
	}

	private static Grid Ring()
	{
		Grid grid = new Grid
		{
			Width = 170.0,
			Height = 170.0,
			HorizontalAlignment = HorizontalAlignment.Center
		};
		for (int i = 0; i < 36; i++)
		{
			Rectangle item = new Rectangle
			{
				Width = 4.0,
				Height = 16.0,
				RadiusX = 2.0,
				RadiusY = 2.0,
				Fill = Look.Brush(Green),
				VerticalAlignment = VerticalAlignment.Top,
				Margin = new Thickness(0.0, 12.0, 0.0, 0.0),
				RenderTransformOrigin = new Point(0.5, 4.5625),
				RenderTransform = new RotateTransform
				{
					Angle = 360.0 * (double)i / 36.0
				}
			};
			grid.Children.Add(item);
		}
		grid.Children.Add(Kit.Icon("checkmark", 40.0, Look.Brush(Green)));
		return grid;
	}

	private static SolidColorBrush White(double a)
	{
		return Look.Brush(Look.White(a));
	}

	private static TextBlock Center(TextBlock t)
	{
		t.TextAlignment = TextAlignment.Center;
		t.HorizontalAlignment = HorizontalAlignment.Center;
		return t;
	}

	private static Border Badge(string sf)
	{
		return new Border
		{
			Width = 54.0,
			Height = 54.0,
			CornerRadius = new CornerRadius(27.0),
			Background = White(0.1),
			HorizontalAlignment = HorizontalAlignment.Center,
			Margin = new Thickness(0.0, 6.0, 0.0, 0.0),
			Child = Kit.Icon(sf, 22.0, White(1.0))
		};
	}

	private static Border SettingIcon(string sf)
	{
		return Kit.SettingIcon(new Look(dark: true), sf, 30.0);
	}

	private static Border Card(UIElement content)
	{
		return new Border
		{
			CornerRadius = new CornerRadius(14.0),
			Background = White(0.08),
			Child = content
		};
	}

	private static Rectangle Divider()
	{
		return new Rectangle
		{
			Height = 0.5,
			Fill = White(0.1),
			Margin = new Thickness(54.0, 0.0, 0.0, 0.0)
		};
	}

	private static Grid Feature(FrameworkElement icon, string title, string how, UIElement? control, bool beta = false, double height = 50.0, double titleSize = 13.0, bool medium = false, double wrapAt = 150.0)
	{
		Grid grid = new Grid
		{
			MinHeight = height,
			Padding = new Thickness(12.0, 0.0, 12.0, 0.0),
			ColumnSpacing = 12.0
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
		icon.VerticalAlignment = VerticalAlignment.Center;
		grid.Children.Add(icon);
		StackPanel stackPanel = new StackPanel
		{
			Spacing = 1.0,
			VerticalAlignment = VerticalAlignment.Center,
			HorizontalAlignment = HorizontalAlignment.Left,
			Margin = new Thickness(0.0, 0.0, 6.0, 0.0)
		};
		if (control != null && !medium)
		{
			stackPanel.MaxWidth = wrapAt;
		}
		StackPanel stackPanel2 = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			Spacing = 5.0
		};
		stackPanel2.Children.Add(Kit.Text(title, titleSize, medium ? Kit.Medium : Kit.Semibold, White(1.0)));
		if (beta)
		{
			stackPanel2.Children.Add(Kit.Badge(new Look(dark: true), "BETA"));
		}
		stackPanel.Children.Add(stackPanel2);
		TextBlock textBlock = Kit.Text(how, 11.0, Kit.Regular, White(medium ? 0.5 : 0.55), wrap: true);
		if (!medium)
		{
			textBlock.MaxLines = 2;
			textBlock.TextTrimming = TextTrimming.CharacterEllipsis;
		}
		stackPanel.Children.Add(textBlock);
		Grid.SetColumn(stackPanel, 1);
		grid.Children.Add(stackPanel);
		if (control is FrameworkElement frameworkElement)
		{
			frameworkElement.VerticalAlignment = VerticalAlignment.Center;
			Grid.SetColumn(frameworkElement, 2);
			grid.Children.Add(frameworkElement);
		}
		return grid;
	}

	private static void Send(string command, double? arg = null)
	{
		((App)Application.Current).Send(new UiMessage
		{
			Type = "command",
			Name = command,
			Arg = arg
		});
	}
}
