using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.UI;
using Microsoft.UI.Composition;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Documents;
using Microsoft.UI.Xaml.Hosting;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Xaml.Media.Imaging;
using Microsoft.UI.Xaml.Shapes;
using Melora.Animation;
using Melora.Desktop;
using Melora.Diagnostics;
using Melora.Displays;
using Melora.Glow;
using Melora.Ipc;
using Melora.Keys;
using Melora.Live;
using Melora.Localization;
using Melora.Lock;
using Melora.Lyrics;
using Melora.Platform;
using Melora.Platform.Display;
using Melora.Platform.Taskbar;
using Melora.ScreenSaver;
using Melora.Settings;
using Melora.Taskbar;
using Melora.Ui.Mini;
using WinRT;
using Windows.Foundation;
using Windows.Media.Core;
using Windows.ApplicationModel.DataTransfer;
using Windows.Media.Playback;
using Windows.Storage.Streams;
using Windows.System;
using Windows.UI;
using Windows.UI.ViewManagement;

namespace Melora.Ui;

[WinRTRuntimeClassName("Microsoft.UI.Xaml.IUIElementOverrides")]
public sealed class MiniShell : UserControl
{
	public enum Page
	{
		Home,
		Island,
		LockScreen,
		Desktop,
		Lyrics,
		Sound,
		Taskbar,
		BeatGlow,
		Keys,
		Displays,
		General,
		WallpaperEffects
	}

	private sealed record TourStep(string? Spot, string Text, Melora.Ui.Mini.BuddyMood Mood = Melora.Ui.Mini.BuddyMood.Resting, string? Action = null, string? Done = null, Page? On = null);

	private sealed record Slot(Func<MeloraSettings, string> Mode, Action<MeloraSettings, string> SetMode, Func<MeloraSettings, string> Color, Action<MeloraSettings, string> SetColor);

	private Microsoft.UI.Dispatching.DispatcherQueueTimer? colorSend;

	private string? colorPending;

	private static readonly string[] DesktopStyles = new string[5] { "turntable", "sleeve", "aura", "words", "live" };

	private static readonly string[] GlowStyles = new string[4] { "rim", "edges", "corners", "sides" };

	private static readonly (double Spread, double Alpha)[] PickedShadow = new(double, double)[5]
	{
		(1.0, 0.05),
		(2.0, 0.045),
		(3.5, 0.03),
		(5.0, 0.017),
		(7.0, 0.008)
	};

	private static readonly (double Spread, double Alpha)[] PlainShadow = new(double, double)[3]
	{
		(1.0, 0.042),
		(2.0, 0.023),
		(3.5, 0.01)
	};

	private static readonly Color LyricsAccent = Look.Rgba(0.8, 0.32, 0.86);

	private const double LyricsWidth = 375.0;

	private LyricsPreview? lyricsPreview;

	private Border? aboutRecord;

	private double vinylOut = double.NaN;

	private static readonly Spring VinylSpring = new Spring(0.6, 0.8);

	private const double SongCover = 68.0;

	private const double SongRecord = 62.0;

	private const double SongSleeve = 104.0;

	private const double RecordOutPlaying = 38.0;

	private const double RecordOutPaused = 24.0;

	private StackPanel? playerControls;

	private PlayerButton? backButton;

	private PlayerButton? playButton;

	private PlayerButton? onButton;

	private Action? commitCity;

	private MixerView? mixer;

	private static readonly Color KeysAccent = Look.Rgba(0.56, 0.38, 1.0);

	private Microsoft.UI.Dispatching.DispatcherQueueTimer? trialClock;

	private Action? trialTick;

	public const double Side = 204.0;

	internal const double PageWidth = 375.0;

	private MeloraSettings s = new MeloraSettings();

	private Look look = new Look(dark: true);

	private string theme = "";

	private Page page;

	private readonly List<Action> binds = new List<Action>();

	private readonly List<Action> listBinds = new List<Action>();

	private readonly Grid root = new Grid();

	private readonly Grid backdrop = new Grid();

	private Grid sidebar;

	private Grid highlight;

	private readonly TranslateTransform highlightAt = new TranslateTransform();

	private readonly Dictionary<Page, (Grid item, TextBlock title)> items = new Dictionary<Page, (Grid, TextBlock)>();

	private readonly List<Grid> sideRows = new List<Grid>();

	private StackPanel pageStack;

	private ScrollViewer scroller;

	private Border logo;

	private Border? homeCard;

	private readonly Microsoft.UI.Dispatching.DispatcherQueueTimer clock;

	private Action? tick;

	private TrackState? track;

	private string artKey = "";

	private BitmapImage? art;

	private BitmapImage? wash;

	private Color tint = Look.White(0.85);

	private bool wasShown;

	private readonly UISettings uiSettings = new UISettings();

	private StackPanel? listTop;

	private Grid? displaysRow;

	private const double LeastListRow = 24.0;

	private static readonly string[] PageSpots = new string[14]
	{
		"nowPlaying", "tiles", "look", "islandPages", "shape", "generalSound", "generalScreenSaver", "taskbarWhen", "keySounds", "buddy",
		"islandScreen", "displaysLock", "lockGlass", "clockPosition"
	};

	private static readonly Spring PageSpring = new Spring(0.36, 0.86);

	private int pagesBuilt;

	internal static bool? PosedDark;

	private static readonly HashSet<string> SpotsFromTop = new HashSet<string> { "livePicker" };

	private const double GroupAspect = 2.2;

	private string query = "";

	private TextBox searchBox;

	private FrameworkElement searchCross;

	private StackPanel listRows;

	private StackPanel listBottom;

	private StackPanel results;

	private readonly Dictionary<Page, (Grid item, TextBlock title)> resultItems = new Dictionary<Page, (Grid, TextBlock)>();

	private Page? builtPage;

	private sealed record CachedPage(StackPanel Stack, List<Action> Binds, Dictionary<string, FrameworkElement> Spots, Border? HomeCard, StackPanel? PlayerControls, MixerView? Mixer, Action? Tick, Border? AboutRecord);

	private readonly Dictionary<Page, CachedPage> cachedPages = new Dictionary<Page, CachedPage>();

	private readonly List<Page> cacheOrder = new List<Page>();

	private const int KeptPages = 12;

	private long pagesEpoch;

	private long builtEpoch;

	private string settingsSeen = "";

	private string pageWorldSeen = "";

	private string pageLicenceSeen = "";

	private static readonly Dictionary<string, string> RowGroups = new Dictionary<string, string>
	{
		["Mini.Lock.Glass"] = "lockPlayer",
		["Mini.Lock.PlayerSize"] = "lockPlayer",
		["Mini.Lock.ClockGlass"] = "lockClock",
		["Mini.Lock.ClockSize"] = "lockClock"
	};

	private Border pageIcon;

	private TextBlock pageTitle;

	private Grid? pageHeader;

	private FrameworkElement? sideName;

	private double rowHeight = 48.0;

	private double rowInset = 138.0;

	private Border wayBack;

	private TextBlock wayBackLabel;

	internal readonly Grid TitleBarRow = new Grid
	{
		VerticalAlignment = VerticalAlignment.Top,
		Height = 48.0,
		Margin = new Thickness(0.0, 0.0, 138.0, 0.0),
		IsHitTestVisible = false
	};

	private static readonly bool Picturing = Environment.GetCommandLineArgs().Any((string a) => a.StartsWith("--render-", StringComparison.Ordinal) && !a.StartsWith("--render-timing", StringComparison.Ordinal) && a != "--render-soft-edge");

	private SpriteVisual? edge;

	private readonly Dictionary<string, FrameworkElement> spots = new Dictionary<string, FrameworkElement>();

	private readonly Grid tourLayer = new Grid();

	private List<TourStep>? tour;

	private int tourStep;

	private bool tourDone;

	private Microsoft.UI.Dispatching.DispatcherQueueTimer? typing;

	private Storyboard? bob;

	private (int step, bool done)? typedFor;

	private int typedCount;

	private bool tourClosedPending;

	private int checkedStep = -1;

	private bool michaelHopped;

	private Microsoft.UI.Dispatching.DispatcherQueueTimer? tourSettle;

	private static readonly Spring HopSpring = new Spring(0.45, 0.55);

	internal static IReadOnlyList<string>? PosedConflicts;

	private static readonly Slot BaseSlot = new Slot((MeloraSettings x) => x.Taskbar.Mode, delegate(MeloraSettings x, string v)
	{
		x.Taskbar.Mode = v;
	}, (MeloraSettings x) => x.Taskbar.Color, delegate(MeloraSettings x, string v)
	{
		x.Taskbar.Color = v;
	});

	private static readonly Color[] TaskbarSwatches = new Color[8]
	{
		Look.Rgba(0.0, 0.0, 0.0),
		Look.Rgba(1.0, 1.0, 1.0),
		Look.Rgba(0.2, 0.2, 0.22),
		Look.Blue,
		Look.Pink,
		Look.Orange,
		Look.Rgba(0.1, 0.74, 0.74),
		Look.Rgba(0.62, 0.4, 1.0)
	};

	internal Grid? LockClockPreviewSlot { get; private set; }

	private static DateTime ClockSample => (PosedDark.HasValue ? new DateTime(2026, 11, 18) : DateTime.Today).AddHours(9.0).AddMinutes(41.0);

	private bool LockPictureRefused
	{
		get
		{
			Dictionary<string, JsonElement>? other = s.Other;
			JsonElement value;
			return LockPictureRefusal.Holds((other != null && other.TryGetValue("lockScreenPictureRefused", out value) && value.ValueKind == JsonValueKind.String) ? value.GetString() : null, LockPictureRefusal.Here);
		}
	}

	private static IReadOnlyList<DisplayInfo> Screens => DisplayChoice.Ordered(App.State.Displays ?? new List<DisplayInfo>());

	private static bool ManyDisplays => (App.State.Displays?.Count ?? 0) >= 2;

	private LyricsStyle LyricsStyleNow => LyricsLook.Style(s.LyricsStyle);

	private LyricsBackdrop LyricsBackdropNow => LyricsLook.Effective(LyricsStyleNow, LyricsLook.Backdrop(s.LyricsBackdrop));

	private string City => s.WeatherCity ?? "";

	private static bool NoLocation => App.State.Weather == "noLocation";

	private string TintDetail
	{
		get
		{
			if (!(s.GlassTint < 0.1))
			{
				if (!(s.GlassTint < 0.45))
				{
					if (!(s.GlassTint > 0.85))
					{
						return L("Glass.Tinted");
					}
					return L("Glass.Dark");
				}
				return L("Glass.Light");
			}
			return L("Glass.Clear");
		}
	}

	private static string AbbreviatedDate
	{
		get
		{
			string longDatePattern = CultureInfo.CurrentCulture.DateTimeFormat.LongDatePattern;
			longDatePattern = Regex.Replace(longDatePattern, "dddd[,.]?\\s*", "").Replace("MMMM", "MMM").Trim();
			if (longDatePattern.Length <= 0)
			{
				return "MMM d, yyyy";
			}
			return longDatePattern;
		}
	}

	private static bool CanHideSystemVolume => SystemVolumeHider.Supported;

	internal static LinearGradientBrush KeysGradient => AccentGradient(KeysAccent);

	private static string? SaverBlocked => App.State.ScreenSaverBlocked;

	private string? SaverFuse
	{
		get
		{
			Dictionary<string, JsonElement>? other = s.Other;
			if (other == null || !other.TryGetValue("screenSaverFuse", out var value) || value.ValueKind != JsonValueKind.String)
			{
				return null;
			}
			return value.GetString();
		}
	}

	internal Task Taking { get; private set; } = Task.CompletedTask;

	private bool DesktopOn => s.DesktopTurntable;

	private static double MainAspect => Aspect(App.State.Displays?.FirstOrDefault((DisplayInfo d) => d.Main));

	private bool Searching => query.Trim().Length > 0;

	internal bool PoseSearchFocused
	{
		get
		{
			if (base.XamlRoot != null)
			{
				return FocusManager.GetFocusedElement(base.XamlRoot) == searchBox;
			}
			return false;
		}
	}

	internal bool Dark => look.Dark;

	internal bool CaptionFree => tourLayer.Visibility != Visibility.Visible;

	internal double PoseScrolled => scroller.VerticalOffset;

	internal bool PoseEdgeOn => edge?.IsVisible ?? false;

	internal double PoseRowHeight => rowHeight;

	private static bool TourSeen
	{
		get
		{
			MeloraSettings? settings = App.State.Settings;
			JsonElement value = default(JsonElement);
			if (settings != null && settings.Other?.TryGetValue("miniTourSeen", out value) == true)
			{
				return value.ValueKind == JsonValueKind.True;
			}
			return false;
		}
	}

	private string? SpanFuse
	{
		get
		{
			Dictionary<string, JsonElement>? other = s.Other;
			if (other == null || !other.TryGetValue("wallpaperSpanFuse", out var value) || value.ValueKind != JsonValueKind.String)
			{
				return null;
			}
			return value.GetString();
		}
	}

	private bool WeatherMissing
	{
		get
		{
			bool flag = !s.Weather;
			if (!flag)
			{
				string weather = App.State.Weather;
				bool flag2 = ((weather == "noLocation" || weather == "failed") ? true : false);
				flag = flag2;
			}
			return flag;
		}
	}

	private static bool TaskbarOffered
	{
		get
		{
			// A missing XAML part no longer hides the page: the accent engine drives
			// the taskbar tint as a fallback (see TaskbarController.EffectiveEngine).
			return TaskbarSupport.Reason(Environment.OSVersion.Version.Build) == null;
		}
	}

	private bool FuseTripped => Bool("taskbarFuse");

	private Color? CoverColor
	{
		get
		{
			if (!(art != null))
			{
				return null;
			}
			return Color.FromArgb(byte.MaxValue, tint.R, tint.G, tint.B);
		}
	}

	public event Action? MenuClosed;

	private event Action<bool>? WindowSeen;

	public event Action? CloseAsked;

	public event Action? CaptionChanged;

	public event Action<bool>? LookChanged;

	private StackPanel LockBackgroundGroup()
	{
		LockBackgroundKind[] kinds = new LockBackgroundKind[4]
		{
			LockBackgroundKind.Cover,
			LockBackgroundKind.Desktop,
			LockBackgroundKind.Picture,
			LockBackgroundKind.Live
		};
		StackPanel stackPanel = ChoiceRow(L("Lock.Source"), "photo.on.rectangle.angled", () => Array.IndexOf(kinds, Looks.Background(s)), delegate(int i)
		{
			s.LockBackground = Looks.Key(kinds[i]);
		}, kinds.Select((LockBackgroundKind k) => (L("Lock.Source." + Looks.Key(k)), L("Lock.Source." + Looks.Key(k) + "About"))).ToArray());
		StackPanel stackPanel2 = SliderRow(L("Lock.Blur"), "drop.fill", () => Looks.LockBlur(s), () => $"{Math.Round(Looks.LockBlur(s) * 100.0)}%", delegate(double t)
		{
			Change(delegate(MeloraSettings x)
			{
				x.LockBlur = Math.Round(Math.Clamp(t, 0.0, 1.0), 2);
			});
		}, L("Lock.BlurSharp"), L("Lock.BlurSoft"));
		Border control = Kit.Button(look, L("Lock.ChooseInGallery"), delegate
		{
			Command("open", null, "wallpapers");
		});
		TextBlock pictureWords;
		Grid e = Kit.Row(look, L("Lock.Picture"), PictureWords(), "photo.fill", control, out pictureWords);
		binds.Add(delegate
		{
			pictureWords.Text = PictureWords();
		});
		Grid item = LiveCards((LiveSceneKind kind) => Is(LockBackgroundKind.Live) && LiveCatalog.Parse(s.LockLiveScene) == kind, delegate(LiveSceneKind kind)
		{
			Change(delegate(MeloraSettings x)
			{
				x.LockLiveScene = LiveCatalog.Raw(kind);
			});
		});
		StackPanel stackPanel3 = new StackPanel();
		stackPanel3.Children.Add(LiveTroubleLine());
		stackPanel3.Children.Add(item);
		StackPanel group = Kit.Group(look, L("Lock.Background"), L("Lock.BackgroundCaption"), GroupExample("lock", "background", "lockBackgroundPreview"), stackPanel, Kit.Divider(look), stackPanel2, ShownWhen(Kit.Divider(look), () => Is(LockBackgroundKind.Picture)), ShownWhen(e, () => Is(LockBackgroundKind.Picture)), ShownWhen(Kit.Divider(look), () => Is(LockBackgroundKind.Live)), ShownWhen(stackPanel3, () => Is(LockBackgroundKind.Live)));
		spots["lockBackground"] = group;
		group.Unloaded += delegate
		{
			if (spots.TryGetValue("lockBackground", out FrameworkElement value) && (object)value == group)
			{
				spots.Remove("lockBackground");
			}
		};
		return group;
		bool Is(LockBackgroundKind kind)
		{
			return Looks.Background(s) == kind;
		}
	}

	private string PictureWords()
	{
		string lockWallpaper = s.LockWallpaper;
		if (string.IsNullOrWhiteSpace(lockWallpaper))
		{
			return L("Lock.PictureNone");
		}
		string fileName = System.IO.Path.GetFileName(lockWallpaper);
		if (!PosedDark.HasValue && !File.Exists(lockWallpaper))
		{
			return string.Format(L("Lock.PictureMissing"), fileName);
		}
		return fileName;
	}

	private StackPanel LockClockGroup()
	{
		Grid grid = (LockClockPreviewSlot = new Grid());
		grid.Children.Add(LockClockExample());
		ClockFaceTiles tiles = new ClockFaceTiles(look, Picked(), LockText.Time(ClockSample), ClockText.Day(ClockSample))
		{
			Margin = new Thickness(12.0, 2.0, 12.0, 12.0)
		};
		tiles.Changed += delegate(int i)
		{
			Change(delegate(MeloraSettings x)
			{
				x.LockClockFont = LockClockFonts.Key(LockClockFonts.All[i]);
			});
		};
		binds.Add(delegate
		{
			tiles.Set(Picked());
		});
		StackPanel stackPanel = new StackPanel();
		stackPanel.Children.Add(Kit.Row(look, L("Lock.ClockStyle"), null, "textformat", null));
		stackPanel.Children.Add(tiles);
		Grid grid3 = SwitchRow(L("Lock.ClockGlass"), L("Lock.ClockGlassDetail"), "drop.halffull", () => s.LockClockGlass, delegate(bool v)
		{
			s.LockClockGlass = v;
		});
		StackPanel stackPanel2 = SliderRow(L("Lock.ClockSize"), "arrow.up.left.and.arrow.down.right", () => (LockClockLook.ClockSize(s) - 0.5) / 1.0, () => $"{Math.Round(LockClockLook.ClockSize(s) * 100.0)}%", delegate(double t)
		{
			Change(delegate(MeloraSettings x)
			{
				x.LockClockSize = Math.Round(0.5 + Math.Clamp(t, 0.0, 1.0) * 1.0, 2);
			});
		}, L("Clock.Smaller"), L("Clock.Larger"));
		StackPanel group = Kit.Group(look, L("Lock.Clock"), L("Lock.ClockCaption"), grid, stackPanel, Kit.Divider(look), grid3, Kit.Divider(look), stackPanel2);
		spots["lockClock"] = group;
		group.Unloaded += delegate
		{
			if (spots.TryGetValue("lockClock", out FrameworkElement value) && (object)value == group)
			{
				spots.Remove("lockClock");
			}
		};
		return group;
		int Picked()
		{
			return Array.IndexOf(LockClockFonts.All, LockClockFonts.Parse(s.LockClockFont));
		}
	}

	private StackPanel LockScreenPage()
	{
		StackPanel stackPanel = new StackPanel
		{
			Spacing = 14.0
		};
		stackPanel.Children.Add(PageSwitch(L("LockScreen.Switch"), L("LockScreen.SwitchDetail"), "lock.fill", () => s.LockScreen, delegate(bool v)
		{
			s.LockScreen = v;
		}));
		stackPanel.Children.Add(LockExample());
		stackPanel.Children.Add(LockBackgroundGroup());
		stackPanel.Children.Add(LockClockGroup());
		stackPanel.Children.Add(Kit.Group(look, L("Lock.Sounds"), null, SoundRow(L("Lock.LockSound"), L("Lock.LockSoundDetail"), "lock.fill", locked: true, () => s.LockSounds, delegate(bool v)
		{
			s.LockSounds = v;
		}), Kit.Divider(look), SoundRow(L("Lock.UnlockSound"), L("Lock.UnlockSoundDetail"), "lock.open.fill", locked: false, () => s.UnlockSound, delegate(bool v)
		{
			s.UnlockSound = v;
		})));
		stackPanel.Children.Add(LockPlayerGroup());
		stackPanel.Children.Add(Kit.Group(look, L("Lock.Tips"), null, Kit.Row(look, L("Lock.TipCover"), L("Lock.TipCoverDetail"), "hand.tap.fill", null), Kit.Divider(look), Kit.Row(look, L("Lock.TipAgain"), L("Lock.TipAgainDetail"), "quote.bubble.fill", null)));
		stackPanel.Children.Add(meloraLockGroup());
		stackPanel.Children.Add(ShownWhen(Notice("exclamationmark.circle.fill", L("Lock.WindowsPictureRefused"), null), () => LockPictureRefused));
		return stackPanel;
	}

	private Grid WindowsPictureRow()
	{
		Grid row = SwitchRow(L("Lock.WindowsPicture"), Detail(), "photo.fill", () => s.LockScreenCover && !LockPictureRefused, delegate(bool v)
		{
			s.LockScreenCover = v;
		}, Detail);
		Grey();
		binds.Add(Grey);
		return row;
		string Detail()
		{
			if (Looks.Background(s) != LockBackgroundKind.Cover)
			{
				return L("Lock.WindowsPictureOwnDetail");
			}
			return L("Lock.WindowsPictureDetail");
		}
		void Grey()
		{
			bool lockPictureRefused = LockPictureRefused;
			row.IsHitTestVisible = !lockPictureRefused;
			row.Opacity = (lockPictureRefused ? 0.45 : 1.0);
		}
	}

	private string Glass()
	{
		string lockGlass = s.LockGlass;
		if ((!(lockGlass == "frosted") && !(lockGlass == "dark")) || 1 == 0)
		{
			return "liquid";
		}
		return s.LockGlass;
	}

	private Grid SoundRow(string title, string detail, string sf, bool locked, Func<bool> get, Action<bool> set)
	{
		MacSwitch toggle = new MacSwitch(look, get(), mini: true);
		toggle.Toggled += delegate(bool on)
		{
			Change(delegate
			{
				set(on);
			});
			if (on)
			{
				Command("lock.sound", locked ? 1 : 0);
			}
		};
		Border border = new Border
		{
			Width = 24.0,
			Height = 20.0,
			CornerRadius = new CornerRadius(10.0),
			Background = look.PrimaryBrush(0.1),
			Child = Kit.Icon("play.fill", 10.0, look.Label)
		};
		ToolTipService.SetToolTip(border, L("Lock.Play"));
		Kit.Tap(border, delegate
		{
			Command("lock.sound", locked ? 1 : 0);
		});
		StackPanel stackPanel = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			Spacing = 10.0
		};
		stackPanel.Children.Add(border);
		stackPanel.Children.Add(toggle);
		binds.Add(delegate
		{
			toggle.Set(get(), animate: true);
		});
		return Kit.Row(look, title, detail, sf, stackPanel);
	}

	private StackPanel LockPlayerGroup()
	{
		string[] glasses = new string[3] { "liquid", "frosted", "dark" };
		Look obj = look;
		string title = L("Lock.Player");
		string caption = L("Lock.PlayerCaption");
		UIElement[] obj2 = new UIElement[8]
		{
			GroupExample("lock", "player", "lockPlayerPreview"),
			SwitchRow(L("Lock.Record"), null, "opticaldisc.fill", () => s.LockRecord, delegate(bool v)
			{
				s.LockRecord = v;
			}, () => (!s.LockRecord) ? L("Lock.RecordOff") : L("Lock.RecordOn")),
			Kit.Divider(look),
			null,
			null,
			null,
			null,
			null
		};
		FrameworkElement frameworkElement = (spots["lockGlass"] = ChoiceRow(L("Lock.Glass"), "rectangle.fill", () => Array.IndexOf(glasses, Glass()), delegate(int i)
		{
			s.LockGlass = glasses[i];
		}, glasses.Select((string g) => (L("Lock.Glass." + g), L("Lock.Glass." + g + "About"))).ToArray()));
		obj2[3] = frameworkElement;
		obj2[4] = Kit.Divider(look);
		obj2[5] = OpacityRow(L("Lock.PlayerOpacity"), () => Looks.LockPlayerOpacity(s), delegate(double v)
		{
			s.LockPlayerOpacity = v;
		});
		obj2[6] = Kit.Divider(look);
		obj2[7] = PlayerSizeRow(L("Lock.PlayerSize"), () => Looks.LockPlayerSize(s), delegate(double v)
		{
			s.LockPlayerSize = v;
		});
		StackPanel group = Kit.Group(obj, title, caption, obj2);
		spots["lockPlayer"] = group;
		group.Unloaded += delegate
		{
			if (spots.TryGetValue("lockPlayer", out FrameworkElement value) && (object)value == group)
			{
				spots.Remove("lockPlayer");
			}
		};
		return group;
	}

	private StackPanel meloraLockGroup()
	{
		int[] idle = meloraLockOptions.IdleMinutes;
		List<UIElement> list = new List<UIElement>
		{
			HotkeyRow(L("Lock.Shortcut"), L("Lock.ShortcutDetail"), "keyboard.fill", "lock", () => s.meloraLockHotkey, delegate(MeloraSettings x, string keys)
			{
				x.meloraLockHotkey = keys;
			}),
			Kit.Divider(look),
			PickRow(L("Lock.Idle"), () => (!s.ScreenSaver || SaverBlocked != null) ? null : L("Lock.IdleScreenSaver"), "moon.fill", 196.0, () => Math.Max(0, Array.IndexOf(idle, s.meloraLockIdle)), delegate(int i)
			{
				s.meloraLockIdle = idle[i];
			}, idle.Select((int m) => (m != 0) ? string.Format(L("Lock.Minutes"), m) : L("Lock.Off")).ToArray()),
			Kit.Divider(look),
			WindowsPictureRow()
		};
		return Kit.Group(look, L("Lock.MeloraLock"), L("Lock.Honest"), list.ToArray());
	}

	private StackPanel ClockGroup()
	{
		Grid grid = SwitchRow(L("Clock.Switch"), L("Clock.SwitchDetail"), "clock", () => s.DesktopClock, delegate(bool v)
		{
			s.DesktopClock = v;
		});
		StackPanel stackPanel = new StackPanel();
		stackPanel.Children.Add(SwitchRow(L("Clock.Date"), null, "calendar", () => s.DesktopClockDate, delegate(bool v)
		{
			s.DesktopClockDate = v;
		}));
		stackPanel.Children.Add(Kit.Divider(look));
		stackPanel.Children.Add(SwitchRow(L("Clock.Time"), null, "timer", () => s.DesktopClockTime, delegate(bool v)
		{
			s.DesktopClockTime = v;
		}));
		stackPanel.Children.Add(Kit.Divider(look));
		stackPanel.Children.Add(ClockColorRow());
		stackPanel.Children.Add(Kit.Divider(look));
		stackPanel.Children.Add(SwitchRow(L("Clock.Glow"), L("Clock.GlowDetail"), "sparkles", () => s.DesktopClockGlow, delegate(bool v)
		{
			s.DesktopClockGlow = v;
		}));
		stackPanel.Children.Add(Kit.Divider(look));
		stackPanel.Children.Add(PickRow(L("Clock.Opacity"), null, "drop.halffull", 190.0, () => s.DesktopClockTransparent ? 1 : 0, delegate(int i)
		{
			s.DesktopClockTransparent = i == 1;
		}, L("Clock.Solid"), L("Clock.Transparent")));
		stackPanel.Children.Add(Kit.Divider(look));
		stackPanel.Children.Add(SliderRow(L("Clock.Size"), "arrow.up.left.and.arrow.down.right", SizeAt, () => $"{Math.Round(Math.Clamp(s.DesktopClockSize, 0.5, 1.6) * 100.0)}%", delegate(double t)
		{
			Change(delegate(MeloraSettings x)
			{
				x.DesktopClockSize = Math.Round(0.5 + t * 1.1, 2);
			});
		}, L("Clock.Smaller"), L("Clock.Larger")));
		StackPanel group = Kit.Group(look, L("Clock.Group"), L("Clock.Caption"), new Border
		{
			Padding = new Thickness(10.0, 10.0, 10.0, 6.0),
			Child = DesktopClockExample()
		}, grid, Kit.Divider(look), ClockPosition(), ShownWhen(Rows(Kit.Divider(look), stackPanel), () => s.DesktopClock));
		spots["desktopClock"] = group;
		group.Unloaded += delegate
		{
			if (spots.TryGetValue("desktopClock", out FrameworkElement value) && (object)value == group)
			{
				spots.Remove("desktopClock");
			}
		};
		return group;
		double SizeAt()
		{
			return (Math.Clamp(s.DesktopClockSize, 0.5, 1.6) - 0.5) / 1.1;
		}
	}

	private static StackPanel Rows(params UIElement[] rows)
	{
		StackPanel stackPanel = new StackPanel();
		foreach (UIElement item in rows)
		{
			stackPanel.Children.Add(item);
		}
		return stackPanel;
	}

	private Color ClockInkColor(ClockInk ink)
	{
		switch (ink)
		{
		case ClockInk.Black:
			return Look.Rgba(ClockInks.Black.R, ClockInks.Black.G, ClockInks.Black.B);
		case ClockInk.Cover:
			return Color.FromArgb(byte.MaxValue, tint.R, tint.G, tint.B);
		case ClockInk.Custom:
		{
			Rgb? rgb = ClockInks.Hex(s.DesktopClockCustomColor);
			Color result;
			if (rgb.HasValue)
			{
				Rgb valueOrDefault = rgb.GetValueOrDefault();
				result = Look.Rgba(valueOrDefault.R, valueOrDefault.G, valueOrDefault.B);
			}
			else
			{
				result = Look.Rgba(ClockInks.CustomDefault.R, ClockInks.CustomDefault.G, ClockInks.CustomDefault.B);
			}
			return result;
		}
		default:
			return Look.White(1.0);
		}
	}

	private Grid ClockColorRow()
	{
		StackPanel stackPanel = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			Spacing = 6.0
		};
		ClockInk[] all = ClockInks.All;
		foreach (ClockInk ink in all)
		{
			Ellipse dot = new Ellipse
			{
				Width = 18.0,
				Height = 18.0,
				StrokeThickness = 0.5,
				Stroke = look.PrimaryBrush(0.3)
			};
			FrameworkElement child = dot;
			if (ink == ClockInk.Wallpaper)
			{
				FrameworkElement frameworkElement = Kit.Icon("photo.fill", 9.0, Look.Brush(Look.White(0.95)));
				frameworkElement.HorizontalAlignment = HorizontalAlignment.Center;
				frameworkElement.VerticalAlignment = VerticalAlignment.Center;
				frameworkElement.IsHitTestVisible = false;
				child = new Grid
				{
					Width = 18.0,
					Height = 18.0,
					Children = 
					{
						(UIElement)dot,
						(UIElement)frameworkElement
					}
				};
				dot.Fill = new LinearGradientBrush
				{
					StartPoint = new Point(0f, 0f),
					EndPoint = new Point(1f, 1f),
					GradientStops = 
					{
						new GradientStop
						{
							Color = Look.Rgba(0.42, 0.6, 0.95),
							Offset = 0.0
						},
						new GradientStop
						{
							Color = Look.Rgba(0.62, 0.5, 0.86),
							Offset = 0.5
						},
						new GradientStop
						{
							Color = Look.Rgba(0.98, 0.64, 0.5),
							Offset = 1.0
						}
					}
				};
			}
			Border ring = new Border
			{
				Width = 26.0,
				Height = 26.0,
				CornerRadius = new CornerRadius(13.0),
				BorderThickness = new Thickness(2.0),
				Child = child
			};
			string value = L("Clock.Color" + ClockInks.Key(ink));
			ToolTipService.SetToolTip(ring, value);
			AutomationProperties.SetName(ring, value);
			binds.Add(delegate
			{
				bool flag = ClockInks.Parse(s.DesktopClockColor) == ink;
				ring.BorderBrush = (flag ? Look.Brush(look.Accent) : Look.Brush(Look.Rgba(0.0, 0.0, 0.0, 0.0)));
				if (ink != ClockInk.Wallpaper)
				{
					dot.Fill = ((ink == ClockInk.Cover && track == null) ? ((Brush)new LinearGradientBrush
					{
						StartPoint = new Point(0f, 0f),
						EndPoint = new Point(1f, 1f),
						GradientStops = 
						{
							new GradientStop
							{
								Color = Look.Rgba(1.0, 0.62, 0.45),
								Offset = 0.0
							},
							new GradientStop
							{
								Color = Look.Rgba(0.75, 0.45, 1.0),
								Offset = 1.0
							}
						}
					}) : ((Brush)Look.Brush(ClockInkColor(ink))));
				}
			});
			Kit.Tap(ring, delegate
			{
				if (ink == ClockInk.Custom)
				{
					PickClockColor(ring);
				}
				if (ClockInks.Parse(s.DesktopClockColor) != ink)
				{
					Change(delegate(MeloraSettings x)
					{
						x.DesktopClockColor = ClockInks.Key(ink);
					});
				}
			});
			stackPanel.Children.Add(ring);
		}
		return Kit.Row(look, L("Clock.Color"), null, "paintpalette.fill", stackPanel);
	}

	private void PickClockColor(FrameworkElement at)
	{
		Rgb rgb = ClockInks.Hex(s.DesktopClockCustomColor) ?? ClockInks.CustomDefault;
		ColorPicker colorPicker = new ColorPicker
		{
			Color = Look.Rgba(rgb.R, rgb.G, rgb.B),
			IsAlphaEnabled = false,
			IsMoreButtonVisible = false,
			IsColorSliderVisible = true,
			IsColorChannelTextInputVisible = false,
			IsHexInputVisible = true,
			ColorSpectrumShape = ColorSpectrumShape.Ring,
			Width = 260.0
		};
		if (colorSend == null)
		{
			colorSend = base.DispatcherQueue.CreateTimer();
			colorSend.Interval = TimeSpan.FromMilliseconds(100L);
			colorSend.IsRepeating = false;
			colorSend.Tick += delegate
			{
				SendClockColor();
			};
		}
		colorPicker.ColorChanged += delegate(ColorPicker _, ColorChangedEventArgs e)
		{
			colorPending = $"#{e.NewColor.R:X2}{e.NewColor.G:X2}{e.NewColor.B:X2}";
			if (!colorSend.IsRunning)
			{
				colorSend.Start();
			}
		};
		Flyout flyout = new Flyout();
		flyout.Content = colorPicker;
		flyout.Placement = FlyoutPlacementMode.Bottom;
		flyout.Closed += delegate
		{
			colorSend.Stop();
			SendClockColor();
		};
		flyout.ShowAt(at);
	}

	private void SendClockColor()
	{
		string hex = colorPending;
		if (hex != null)
		{
			colorPending = null;
			Change(delegate(MeloraSettings x)
			{
				x.DesktopClockCustomColor = hex;
				x.DesktopClockColor = ClockInks.Key(ClockInk.Custom);
			});
		}
	}

	private StackPanel ClockPosition()
	{
		StackPanel stackPanel = new StackPanel();
		stackPanel.Children.Add(ShownWhen(Rows(ClockShowOnRow(), Kit.Divider(look)), () => ManyDisplays));
		stackPanel.Children.Add(MoveRow(L("Clock.Position"), L("Clock.MoveDetail"), L("Clock.Move"), "clock"));
		spots["clockPosition"] = stackPanel;
		return stackPanel;
	}

	private Grid MoveRow(string title, string detail, string button, string what)
	{
		return Kit.Row(look, title, detail, "location.fill", Kit.Button(look, button, delegate
		{
			Native.AllowSetForegroundWindow(-1);
			Command("desktop.arrange", null, what);
		}));
	}

	private Grid ClockShowOnRow()
	{
		TextBlock label = Kit.Text("", 11.5, Kit.Regular, look.Label);
		label.MaxWidth = 150.0;
		label.TextTrimming = TextTrimming.CharacterEllipsis;
		Border pill = PopUp(label);
		Grid result = Kit.Row(look, L("Clock.ShowOn"), null, "display", pill);
		Kit.Tap(pill, delegate
		{
			IReadOnlyList<DisplayInfo> screens = Screens;
			IReadOnlyList<string> readOnlyList = ScreenNames(screens);
			bool flag = All();
			DisplayInfo displayInfo = (flag ? null : ClockMonitors.Shown(s, screens));
			MenuFlyout menu = new MenuFlyout();
			for (int i = 0; i < screens.Count; i++)
			{
				Item(DisplayChoice.ValueOf(screens[i]), readOnlyList[i], (object)screens[i] == displayInfo, menu);
			}
			menu.Items.Add(new MenuFlyoutSeparator());
			Item("all", L("Displays.All"), flag, menu);
			menu.Closed += delegate
			{
				this.MenuClosed?.Invoke();
			};
			menu.ShowAt(pill);
		});
		binds.Add(delegate
		{
			TextBlock textBlock = label;
			object text;
			if (!All())
			{
				DisplayInfo displayInfo = ClockMonitors.Shown(s, Screens);
				text = (((object)displayInfo != null) ? (ScreenName(displayInfo.Id) ?? "") : L("Island.MonitorMain"));
			}
			else
			{
				text = L("Displays.All");
			}
			textBlock.Text = (string)text;
		});
		return result;
		bool All()
		{
			return ClockMonitors.Choice(s) == "all";
		}
		void Item(string value, string text, bool ticked, MenuFlyout menu)
		{
			ToggleMenuFlyoutItem toggleMenuFlyoutItem = new ToggleMenuFlyoutItem
			{
				Text = text,
				IsChecked = ticked
			};
			toggleMenuFlyoutItem.Click += delegate
			{
				if (!ticked)
				{
					Change(delegate(MeloraSettings x)
					{
						x.DesktopClockMonitor = value;
					});
				}
			};
			menu.Items.Add(toggleMenuFlyoutItem);
		}
	}

	private StackPanel DesktopPage()
	{
		StackPanel stackPanel = new StackPanel
		{
			Spacing = 14.0
		};
		stackPanel.Children.Add(PageSwitch(L("Desktop.Switch"), L("Desktop.SwitchDetail"), "opticaldisc.fill", () => s.DesktopTurntable, delegate(bool v)
		{
			s.DesktopTurntable = v;
		}));
		Grid grid = new Grid
		{
			Padding = new Thickness(0.0, 12.0, 0.0, 12.0)
		};
		for (int num = 0; num < DesktopStyles.Length; num++)
		{
			ColumnDefinition column = new ColumnDefinition();
			grid.ColumnDefinitions.Add(column);
			StackPanel choice = DesktopStyleChoice(DesktopStyles[num]);
			Grid.SetColumn(choice, num);
			grid.Children.Add(choice);
			if (DesktopStyles[num] != "live")
			{
				continue;
			}
			spots["liveStyle"] = choice;
			choice.Unloaded += delegate
			{
				if (spots.TryGetValue("liveStyle", out FrameworkElement value) && (object)value == choice)
				{
					spots.Remove("liveStyle");
				}
			};
			Offer();
			binds.Add(Offer);
			void Offer()
			{
				bool flag = App.State.LiveTrouble != "unsupported" || s.DesktopStyle == "live";
				if (flag != (choice.Visibility == Visibility.Visible))
				{
					choice.Visibility = ((!flag) ? Visibility.Collapsed : Visibility.Visible);
					column.Width = new GridLength(flag ? 1 : 0, GridUnitType.Star);
				}
			}
		}
		stackPanel.Children.Add(Kit.Group(look, L("Desktop.Style"), null, grid));
		stackPanel.Children.Add(Kit.Group(look, L("Desktop.Fallback"), L("Desktop.FallbackCaption"), SwitchRow(L("Desktop.LyricsFallback"), L("Desktop.LyricsFallbackDetail"), "textformat.size", () => s.DesktopLyricsFallback, delegate(bool v)
		{
			s.DesktopLyricsFallback = v;
		}), ShownWhen(Kit.Divider(look), () => s.DesktopLyricsFallback), ShownWhen(PickRow(L("Desktop.FallbackStyle"), null, "opticaldisc", 190.0, () => (s.DesktopFallbackStyle == "sleeve") ? 1 : 0, delegate(int i)
		{
			s.DesktopFallbackStyle = ((i == 1) ? "sleeve" : "turntable");
		}, L("DesktopStyle.turntable"), L("DesktopStyle.sleeve")), () => s.DesktopLyricsFallback)));
		stackPanel.Children.Add(LiveGroup());
		stackPanel.Children.Add(ClockGroup());
		stackPanel.Children.Add(Kit.Group(look, null, null, WallpaperFxLink()));
		stackPanel.Children.Add(DesktopPlayerGroup());
		return stackPanel;
	}

	private StackPanel DesktopStyleChoice(string style)
	{
		Color color = style switch
		{
			"turntable" => Look.Orange, 
			"sleeve" => Look.Blue, 
			"aura" => Look.Rgba(0.75, 0.35, 1.0), 
			"live" => Look.Rgba(0.2, 0.72, 0.8), 
			_ => Look.Pink, 
		};
		string sf = style switch
		{
			"turntable" => "opticaldisc", 
			"sleeve" => "square.on.circle", 
			"aura" => "sparkles", 
			"live" => Melora.Desktop.DesktopStyles.Symbol(DesktopStyle.Live), 
			_ => "textformat.size", 
		};
		StackPanel stackPanel = new StackPanel
		{
			Spacing = 5.0,
			HorizontalAlignment = HorizontalAlignment.Center
		};
		if (style == "live")
		{
			ToolTipService.SetToolTip(stackPanel, L("DesktopStyle.liveHint"));
		}
		Border tile = new Border
		{
			Width = 40.0,
			Height = 40.0,
			CornerRadius = new CornerRadius(11.0),
			HorizontalAlignment = HorizontalAlignment.Center
		};
		stackPanel.Children.Add(tile);
		TextBlock name = Kit.Text(L("DesktopStyle." + style), 11.0, Kit.Regular, look.Label);
		name.HorizontalAlignment = HorizontalAlignment.Center;
		stackPanel.Children.Add(name);
		binds.Add(delegate
		{
			bool flag = s.DesktopStyle == style;
			bool flag2 = flag && s.DesktopTurntable;
			tile.Background = (flag2 ? ((Brush)new LinearGradientBrush
			{
				StartPoint = new Point(0.5, 0.0),
				EndPoint = new Point(0.5, 1.0),
				GradientStops = 
				{
					new GradientStop
					{
						Color = Mix(color, Colors.White, 0.15),
						Offset = 0.0
					},
					new GradientStop
					{
						Color = color,
						Offset = 1.0
					}
				}
			}) : ((Brush)look.PrimaryBrush(flag ? 0.16 : 0.07)));
			tile.Child = Kit.Icon(sf, 15.0, flag2 ? Look.Brush(Colors.White) : look.PrimaryBrush(0.8));
			name.FontWeight = (flag ? Kit.Semibold : Kit.Regular);
			name.Foreground = (flag ? look.Label : look.Secondary);
		});
		return Kit.Tap(stackPanel, delegate
		{
			if (s.DesktopStyle != style || !s.DesktopTurntable)
			{
				Change(delegate(MeloraSettings x)
				{
					x.DesktopStyle = style;
					x.DesktopTurntable = true;
				});
			}
			if (style == "live")
			{
				TourSaw("live");
			}
		});
	}

	private static Color Mix(Color a, Color b, double t)
	{
		return Color.FromArgb((byte)((double)(int)a.A + (double)(b.A - a.A) * t), (byte)((double)(int)a.R + (double)(b.R - a.R) * t), (byte)((double)(int)a.G + (double)(b.G - a.G) * t), (byte)((double)(int)a.B + (double)(b.B - a.B) * t));
	}

	private StackPanel BeatGlowPage()
	{
		StackPanel stackPanel = new StackPanel
		{
			Spacing = 14.0
		};
		stackPanel.Children.Add(PageSwitch(L("BeatGlow.Switch"), L("BeatGlow.SwitchDetail"), "waveform", () => s.BeatGlow, delegate(bool v)
		{
			s.BeatGlow = v;
		}));
		stackPanel.Children.Add(ShownWhen(DeafHint(), () => s.BeatGlow && App.State.GlowDeaf == true));
		Grid grid = new Grid
		{
			ColumnSpacing = 10.0,
			Padding = new Thickness(12.0)
		};
		for (int num = 0; num < GlowStyles.Length; num++)
		{
			grid.ColumnDefinitions.Add(new ColumnDefinition());
			StackPanel stackPanel2 = GlowChoice(GlowStyles[num]);
			Grid.SetColumn(stackPanel2, num);
			grid.Children.Add(stackPanel2);
		}
		stackPanel.Children.Add(Kit.Group(look, L("BeatGlow.Style"), L("BeatGlow.StyleCaption"), grid));
		stackPanel.Children.Add(GlowLight());
		TextBlock textBlock = Kit.Text(L("BeatGlow.Listens"), 10.5, Kit.Regular, look.Secondary, wrap: true);
		textBlock.Margin = new Thickness(6.0, 0.0, 6.0, 0.0);
		stackPanel.Children.Add(textBlock);
		return stackPanel;
	}

	private StackPanel GlowChoice(string style)
	{
		StackPanel obj = new StackPanel
		{
			Spacing = 5.0
		};
		Grid grid = new Grid
		{
			Height = 64.0
		};
		grid.Children.Add(new Border
		{
			CornerRadius = new CornerRadius(9.0),
			Child = GlowPicture(style, Look.Pink)
		});
		Border edge = new Border
		{
			CornerRadius = new CornerRadius(9.0)
		};
		grid.Children.Add(edge);
		obj.Children.Add(grid);
		TextBlock name = Kit.Text(L("GlowStyle." + style), 11.5, Kit.Regular, look.Label);
		obj.Children.Add(name);
		TextBlock textBlock = Kit.Text(L("GlowStyle." + style + "About"), 10.0, Kit.Regular, look.Secondary, wrap: true);
		textBlock.MaxLines = 2;
		textBlock.TextTrimming = TextTrimming.CharacterEllipsis;
		obj.Children.Add(textBlock);
		binds.Add(delegate
		{
			bool flag = s.BeatGlowStyle == style;
			edge.BorderBrush = (flag ? Look.Brush(Look.Pink) : look.PrimaryBrush(0.14));
			edge.BorderThickness = new Thickness(flag ? 2.0 : 0.5);
			name.FontWeight = (flag ? Kit.Semibold : Kit.Regular);
		});
		return Kit.Tap(obj, delegate
		{
			if (s.BeatGlowStyle != style)
			{
				Change(delegate(MeloraSettings x)
				{
					x.BeatGlowStyle = style;
				});
			}
			Command("glow.preview");
		});
	}

	private static Grid GlowPicture(string style, Color tint)
	{
		Grid grid = new Grid
		{
			Background = Look.Brush(Look.Gray(0.1))
		};
		switch (style)
		{
		case "rim":
		{
			(double, double)[] array = new(double, double)[3]
			{
				(8.0, 0.08),
				(5.0, 0.1),
				(2.5, 0.14)
			};
			for (int num = 0; num < array.Length; num++)
			{
				var (uniformLength, a) = array[num];
				grid.Children.Add(new Border
				{
					CornerRadius = new CornerRadius(5.0),
					BorderThickness = new Thickness(uniformLength),
					BorderBrush = Look.Brush(T(a))
				});
			}
			grid.Children.Add(new Border
			{
				CornerRadius = new CornerRadius(5.0),
				BorderThickness = new Thickness(1.4),
				BorderBrush = Look.Brush(tint)
			});
			Border notch = new Border
			{
				VerticalAlignment = VerticalAlignment.Top,
				HorizontalAlignment = HorizontalAlignment.Center,
				CornerRadius = new CornerRadius(0.0, 0.0, 5.0, 5.0),
				Background = Look.Brush(Look.Gray(0.04)),
				BorderBrush = Look.Brush(tint),
				BorderThickness = new Thickness(1.4, 0.0, 1.4, 1.4)
			};
			grid.SizeChanged += delegate(object _, SizeChangedEventArgs e)
			{
				notch.Width = e.NewSize.Width * 0.2;
				notch.Height = e.NewSize.Height * 0.13 + 1.4;
			};
			grid.Children.Add(notch);
			break;
		}
		case "edges":
		{
			Rectangle top = new Rectangle
			{
				VerticalAlignment = VerticalAlignment.Top,
				Fill = Linear(0.5, 0.0, 0.5, 1.0)
			};
			Rectangle bottom = new Rectangle
			{
				VerticalAlignment = VerticalAlignment.Bottom,
				Fill = Linear(0.5, 1.0, 0.5, 0.0)
			};
			Rectangle left2 = new Rectangle
			{
				HorizontalAlignment = HorizontalAlignment.Left,
				Fill = Linear(0.0, 0.5, 1.0, 0.5)
			};
			Rectangle right2 = new Rectangle
			{
				HorizontalAlignment = HorizontalAlignment.Right,
				Fill = Linear(1.0, 0.5, 0.0, 0.5)
			};
			grid.SizeChanged += delegate(object _, SizeChangedEventArgs e)
			{
				double num2 = Math.Min(e.NewSize.Width, e.NewSize.Height) * 0.32;
				Rectangle rectangle2 = top;
				Rectangle rectangle3 = bottom;
				Rectangle rectangle4 = left2;
				double num3 = (right2.Width = num2);
				double num5 = (rectangle4.Width = num3);
				double height = (rectangle3.Height = num5);
				rectangle2.Height = height;
			};
			grid.Children.Add(top);
			grid.Children.Add(bottom);
			grid.Children.Add(left2);
			grid.Children.Add(right2);
			break;
		}
		case "corners":
		{
			List<(Rectangle r, double x, double y)> glows = new List<(Rectangle, double, double)>();
			(double, double)[] array = new(double, double)[4]
			{
				(0.0, 0.0),
				(1.0, 0.0),
				(0.0, 1.0),
				(1.0, 1.0)
			};
			for (int num = 0; num < array.Length; num++)
			{
				(double, double) tuple = array[num];
				double item = tuple.Item1;
				double item2 = tuple.Item2;
				Rectangle rectangle = new Rectangle();
				glows.Add((rectangle, item, item2));
				grid.Children.Add(rectangle);
			}
			grid.SizeChanged += delegate(object _, SizeChangedEventArgs e)
			{
				double width = e.NewSize.Width;
				double height = e.NewSize.Height;
				double num2 = Math.Min(width, height) * 0.75;
				foreach (var item6 in glows)
				{
					Rectangle item3 = item6.r;
					double item4 = item6.x;
					double item5 = item6.y;
					RadialGradientBrush radialGradientBrush = new RadialGradientBrush
					{
						MappingMode = BrushMappingMode.Absolute,
						Center = new Point(item4 * width, item5 * height),
						GradientOrigin = new Point(item4 * width, item5 * height),
						RadiusX = num2,
						RadiusY = num2
					};
					foreach (GradientStop item7 in Stops())
					{
						radialGradientBrush.GradientStops.Add(new GradientStop
						{
							Color = item7.Color,
							Offset = item7.Offset
						});
					}
					item3.Fill = radialGradientBrush;
				}
			};
			break;
		}
		default:
		{
			Grid left = new Grid
			{
				HorizontalAlignment = HorizontalAlignment.Left
			};
			left.Children.Add(new Rectangle
			{
				Fill = Linear(0.0, 0.5, 1.0, 0.5)
			});
			left.Children.Add(new Rectangle
			{
				Width = 2.5,
				HorizontalAlignment = HorizontalAlignment.Left,
				Fill = Look.Brush(tint)
			});
			Grid right = new Grid
			{
				HorizontalAlignment = HorizontalAlignment.Right
			};
			right.Children.Add(new Rectangle
			{
				Fill = Linear(1.0, 0.5, 0.0, 0.5)
			});
			right.Children.Add(new Rectangle
			{
				Width = 2.5,
				HorizontalAlignment = HorizontalAlignment.Right,
				Fill = Look.Brush(tint)
			});
			grid.SizeChanged += delegate(object _, SizeChangedEventArgs e)
			{
				Grid grid2 = left;
				double width = (right.Width = Math.Min(e.NewSize.Width, e.NewSize.Height) * 0.34);
				grid2.Width = width;
			};
			grid.Children.Add(left);
			grid.Children.Add(right);
			Color color = Look.Gray(0.1);
			Color color2 = Look.Gray(0.1, 0.0);
			grid.Children.Add(new Rectangle
			{
				Fill = new LinearGradientBrush
				{
					StartPoint = new Point(0.5, 0.0),
					EndPoint = new Point(0.5, 1.0),
					GradientStops = 
					{
						new GradientStop
						{
							Color = color,
							Offset = 0.0
						},
						new GradientStop
						{
							Color = color2,
							Offset = 0.3
						},
						new GradientStop
						{
							Color = color2,
							Offset = 0.7
						},
						new GradientStop
						{
							Color = color,
							Offset = 1.0
						}
					}
				}
			});
			break;
		}
		}
		return grid;
		LinearGradientBrush Linear(double x0, double y0, double x1, double y1)
		{
			return new LinearGradientBrush
			{
				StartPoint = new Point(x0, y0),
				EndPoint = new Point(x1, y1),
				GradientStops = Stops()
			};
		}
		GradientStopCollection Stops()
		{
			GradientStopCollection gradientStopCollection = new GradientStopCollection();
			(double, double)[] array2 = new(double, double)[4]
			{
				(0.95, 0.0),
				(0.45, 0.2),
				(0.18, 0.45),
				(0.0, 1.0)
			};
			for (int i = 0; i < array2.Length; i++)
			{
				var (a2, offset) = array2[i];
				gradientStopCollection.Add(new GradientStop
				{
					Color = T(a2),
					Offset = offset
				});
			}
			return gradientStopCollection;
		}
		Color T(double num2)
		{
			return Color.FromArgb((byte)(255.0 * num2), tint.R, tint.G, tint.B);
		}
	}

	private StackPanel GlowLight()
	{
		Grid grid = PickRow(L("BeatGlow.Motion"), null, "waveform.path", 160.0, () => (s.GlowMotion == "steady") ? 1 : 0, delegate(int i)
		{
			s.GlowMotion = ((i == 1) ? "steady" : "music");
			After(0.05, delegate
			{
				Command("glow.preview");
			});
		}, L("GlowMotion.music"), L("GlowMotion.steady"));
		Grid grid2 = PickRow(L("BeatGlow.Colors"), null, "paintpalette.fill", 206.0, () => s.GlowOwnColors ? 1 : 0, delegate(int i)
		{
			s.GlowOwnColors = i == 1;
			After(0.05, delegate
			{
				Command("glow.preview");
			});
		}, L("BeatGlow.FromAlbum"), L("BeatGlow.MyOwn"));
		StackPanel stackPanel = new StackPanel
		{
			Spacing = 8.0,
			Padding = new Thickness(12.0, 10.0, 12.0, 10.0)
		};
		stackPanel.Children.Add(Swatches(L("BeatGlow.First"), () => s.GlowFirst, delegate(int i)
		{
			s.GlowFirst = i;
		}));
		stackPanel.Children.Add(Swatches(L("BeatGlow.Second"), () => s.GlowSecond, delegate(int i)
		{
			s.GlowSecond = i;
		}));
		StackPanel stackPanel2 = Kit.Group(look, L("BeatGlow.Light"), MotionAbout(), GlowSlider(L("BeatGlow.Thickness"), () => s.GlowThickness, delegate(double v)
		{
			s.GlowThickness = v;
		}), Kit.Divider(look), GlowSlider(L("BeatGlow.Brightness"), () => s.GlowBrightness, delegate(double v)
		{
			s.GlowBrightness = v;
		}), Kit.Divider(look), grid, Kit.Divider(look), grid2, ShownWhen(Kit.Divider(look), () => s.GlowOwnColors), ShownWhen(stackPanel, () => s.GlowOwnColors), Kit.Divider(look), SwitchRow(L("BeatGlow.OnLock"), L("BeatGlow.OnLockDetail"), "lock.fill", () => s.GlowOnLock, delegate(bool v)
		{
			s.GlowOnLock = v;
		}));
		UIElementCollection children = stackPanel2.Children;
		UIElement uIElement = children[children.Count - 1];
		TextBlock caption = uIElement as TextBlock;
		if ((object)caption != null)
		{
			binds.Add(delegate
			{
				caption.Text = MotionAbout();
			});
		}
		return stackPanel2;
	}

	private string MotionAbout()
	{
		return L((s.GlowMotion == "steady") ? "GlowMotion.steadyAbout" : "GlowMotion.musicAbout");
	}

	private Grid GlowSlider(string title, Func<double> get, Action<double> set)
	{
		Grid obj = new Grid
		{
			MinHeight = 34.0,
			Padding = new Thickness(12.0, 0.0, 12.0, 0.0),
			ColumnSpacing = 12.0,
			ColumnDefinitions = 
			{
				new ColumnDefinition
				{
					Width = new GridLength(74.0)
				},
				new ColumnDefinition
				{
					Width = new GridLength(1.0, GridUnitType.Star)
				}
			}
		};
		TextBlock textBlock = Kit.Text(title, 12.5, Kit.Regular, look.Label);
		textBlock.VerticalAlignment = VerticalAlignment.Center;
		obj.Children.Add(textBlock);
		MacSlider slider = new MacSlider(look, double.NaN, get())
		{
			VerticalAlignment = VerticalAlignment.Center
		};
		slider.Changed += delegate(double v)
		{
			Change(delegate
			{
				set(Math.Round(v, 3));
			});
		};
		slider.AddHandler(UIElement.PointerReleasedEvent, (PointerEventHandler)delegate
		{
			Command("glow.preview");
		}, handledEventsToo: true);
		Grid.SetColumn(slider, 1);
		obj.Children.Add(slider);
		binds.Add(delegate
		{
			if (!slider.Dragging && Math.Abs(slider.Value - get()) > 0.002)
			{
				slider.Set(get());
			}
		});
		return obj;
	}

	private StackPanel Swatches(string title, Func<int> get, Action<int> set)
	{
		StackPanel stackPanel = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			Spacing = 6.0
		};
		TextBlock textBlock = Kit.Text(title, 11.5, Kit.Regular, look.Label);
		textBlock.Width = 48.0;
		textBlock.VerticalAlignment = VerticalAlignment.Center;
		stackPanel.Children.Add(textBlock);
		for (int i = 0; i < GlowColors.Inks.Length; i++)
		{
			int index = i;
			Rgb rgb = GlowColors.Inks[i];
			Grid grid = new Grid
			{
				Width = 23.0,
				Height = 23.0
			};
			grid.Children.Add(new Ellipse
			{
				Width = 18.0,
				Height = 18.0,
				Fill = Look.Brush(Look.Rgba(rgb.R, rgb.G, rgb.B)),
				Stroke = look.PrimaryBrush(0.2),
				StrokeThickness = 0.5
			});
			Ellipse ring = new Ellipse
			{
				StrokeThickness = 1.5
			};
			grid.Children.Add(ring);
			binds.Add(delegate
			{
				ring.Stroke = look.PrimaryBrush((get() == index) ? 0.85 : 0.0);
			});
			stackPanel.Children.Add(Kit.Tap(grid, delegate
			{
				Change(delegate
				{
					set(index);
				});
				Command("glow.preview");
			}));
		}
		return stackPanel;
	}

	private Border DeafHint()
	{
		Grid grid = new Grid
		{
			ColumnSpacing = 10.0
		};
		grid.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = GridLength.Auto
		});
		grid.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = new GridLength(1.0, GridUnitType.Star)
		});
		Border border = Kit.SettingIcon(look, "waveform.slash", 26.0);
		border.VerticalAlignment = VerticalAlignment.Top;
		border.Child = SlashedWave(12.48, look.Dark ? Look.White(0.92) : Look.Black(0.72));
		grid.Children.Add(border);
		StackPanel stackPanel = new StackPanel
		{
			Spacing = 4.0
		};
		stackPanel.Children.Add(Kit.Text(L("BeatGlow.Deaf"), 12.0, Kit.Semibold, look.Label));
		stackPanel.Children.Add(Kit.Text(L("BeatGlow.DeafDetail"), 10.5, Kit.Regular, look.Secondary, wrap: true));
		Grid.SetColumn(stackPanel, 1);
		grid.Children.Add(stackPanel);
		return Kit.Card(look, grid, new Thickness(10.0), tint: true);
	}

	private static Grid SlashedWave(double size, Color color)
	{
		double num = size * 1.15;
		Grid grid = new Grid
		{
			Width = num,
			Height = num,
			HorizontalAlignment = HorizontalAlignment.Center,
			VerticalAlignment = VerticalAlignment.Center
		};
		StackPanel stackPanel = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			Spacing = num * 0.1,
			HorizontalAlignment = HorizontalAlignment.Center,
			VerticalAlignment = VerticalAlignment.Center
		};
		double[] array = new double[5] { 0.35, 0.7, 1.0, 0.6, 0.3 };
		foreach (double num2 in array)
		{
			stackPanel.Children.Add(new Rectangle
			{
				Width = num * 0.1,
				Height = num * 0.8 * num2,
				RadiusX = num * 0.05,
				RadiusY = num * 0.05,
				Fill = Look.Brush(color),
				VerticalAlignment = VerticalAlignment.Center
			});
		}
		grid.Children.Add(stackPanel);
		grid.Children.Add(new Line
		{
			X1 = num * 0.1,
			Y1 = num * 0.1,
			X2 = num * 0.9,
			Y2 = num * 0.9,
			Stroke = Look.Brush(color),
			StrokeThickness = num * 0.1,
			StrokeStartLineCap = PenLineCap.Round,
			StrokeEndLineCap = PenLineCap.Round
		});
		return grid;
	}

	private StackPanel LiveGroup()
	{
		Grid grid = LiveCards((LiveSceneKind kind) => Melora.Desktop.DesktopStyles.Parse(s.DesktopStyle) == DesktopStyle.Live && LiveCatalog.Parse(s.LiveScene) == kind, delegate(LiveSceneKind kind)
		{
			Change(delegate(MeloraSettings x)
			{
				x.LiveScene = LiveCatalog.Raw(kind);
				x.DesktopStyle = Melora.Desktop.DesktopStyles.Raw(DesktopStyle.Live);
				x.DesktopTurntable = true;
			});
		});
		StackPanel stackPanel = SliderRow(L("Live.Reaction"), "waveform", ReactionAt, () => $"{Math.Round(LiveCatalog.Reaction(s.LiveReaction) * 100.0)}%", delegate(double t)
		{
			Change(delegate(MeloraSettings x)
			{
				x.LiveReaction = Math.Round(0.4 + t * 1.2000000000000002, 2);
			});
		}, L("Live.Calm"), L("Live.Strong"));
		StackPanel stackPanel2 = SliderRow(L("Live.Speed"), "timer", SpeedAt, () => $"{Math.Round(LiveCatalog.Speed(s.LiveSpeed) * 100.0)}%", delegate(double t)
		{
			Change(delegate(MeloraSettings x)
			{
				x.LiveSpeed = Math.Round(0.5 + t * 1.1, 2);
			});
		}, L("Live.Slower"), L("Live.Faster"));
		Grid grid2 = SwitchRow(L("Desktop.LiveAlways"), L("Desktop.LiveAlwaysDetail"), "photo.fill", () => s.LiveAlways, delegate(bool v)
		{
			s.LiveAlways = v;
			if (v)
			{
				s.DesktopTurntable = true;
			}
		});
		grid2.Padding = new Thickness(12.0, 5.0, 12.0, 5.0);
		StackPanel group = Kit.Group(look, L("Live.Group"), L("Live.Caption"), grid2, Kit.Divider(look), LiveTroubleLine(), grid, Kit.Divider(look), stackPanel, Kit.Divider(look), stackPanel2);
		spots["livePicker"] = group;
		group.Unloaded += delegate
		{
			if (spots.TryGetValue("livePicker", out FrameworkElement value) && (object)value == group)
			{
				spots.Remove("livePicker");
			}
		};
		return ShownWhen(group, () => Melora.Desktop.DesktopStyles.Parse(s.DesktopStyle) == DesktopStyle.Live);
		double ReactionAt()
		{
			return (LiveCatalog.Reaction(s.LiveReaction) - 0.4) / 1.2000000000000002;
		}
		double SpeedAt()
		{
			return (LiveCatalog.Speed(s.LiveSpeed) - 0.5) / 1.1;
		}
	}

	private Grid LiveCards(Func<LiveSceneKind, bool> picked, Action<LiveSceneKind> pick)
	{
		Grid grid = new Grid
		{
			ColumnSpacing = 10.0,
			RowSpacing = 14.0,
			Padding = new Thickness(12.0, 12.0, 12.0, 14.0)
		};
		for (int i = 0; i < 3; i++)
		{
			grid.ColumnDefinitions.Add(new ColumnDefinition());
		}
		for (int j = 0; j < (LiveCatalog.All.Length + 2) / 3; j++)
		{
			grid.RowDefinitions.Add(new RowDefinition
			{
				Height = GridLength.Auto
			});
		}
		for (int k = 0; k < LiveCatalog.All.Length; k++)
		{
			LiveSceneKind kind = LiveCatalog.All[k];
			FrameworkElement frameworkElement = LiveCard(kind, () => picked(kind), delegate
			{
				pick(kind);
			});
			Grid.SetColumn(frameworkElement, k % 3);
			Grid.SetRow(frameworkElement, k / 3);
			grid.Children.Add(frameworkElement);
		}
		return grid;
	}

	private TextBlock LiveTroubleLine()
	{
		TextBlock trouble = Kit.Text("", 11.0, Kit.Regular, look.Secondary, wrap: true);
		trouble.Margin = new Thickness(12.0, 12.0, 12.0, 0.0);
		binds.Add(delegate
		{
			trouble.Text = LiveTroubleText() ?? "";
		});
		trouble.Text = LiveTroubleText() ?? "";
		return ShownWhen(trouble, () => LiveTroubleText() != null);
	}

	private static string? LiveTroubleText()
	{
		return App.State.LiveTrouble switch
		{
			"software" => L("Live.TroubleSoftware"), 
			"unsupported" => L("Live.TroubleUnsupported"), 
			"failing" => L("Live.TroubleFailing"), 
			_ => null, 
		};
	}

	private static string LivePreview(LiveSceneKind kind, string ext)
	{
		InlineArray5<string> buffer = default(InlineArray5<string>);
		global::_003CPrivateImplementationDetails_003E.InlineArrayElementRef<InlineArray5<string>, string>(ref buffer, 0) = AppContext.BaseDirectory;
		global::_003CPrivateImplementationDetails_003E.InlineArrayElementRef<InlineArray5<string>, string>(ref buffer, 1) = "Assets";
		global::_003CPrivateImplementationDetails_003E.InlineArrayElementRef<InlineArray5<string>, string>(ref buffer, 2) = "Live";
		global::_003CPrivateImplementationDetails_003E.InlineArrayElementRef<InlineArray5<string>, string>(ref buffer, 3) = "Previews";
		global::_003CPrivateImplementationDetails_003E.InlineArrayElementRef<InlineArray5<string>, string>(ref buffer, 4) = LiveCatalog.Raw(kind) + "." + ext;
		return System.IO.Path.Combine(global::_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<InlineArray5<string>, string>(in buffer, 5));
	}

	private static Grid CardShadow((double Spread, double Alpha)[] layers)
	{
		Grid grid = new Grid
		{
			IsHitTestVisible = false
		};
		for (int i = 0; i < layers.Length; i++)
		{
			var (num, a) = layers[i];
			grid.Children.Add(new Border
			{
				CornerRadius = new CornerRadius(10.0 + num),
				Margin = new Thickness(0.0 - num, 2.0 - num, 0.0 - num, -2.0 - num),
				Background = Look.Brush(Look.Black(a))
			});
		}
		return grid;
	}

	private FrameworkElement LiveCard(LiveSceneKind kind, Func<bool> picked, Action pick)
	{
		string name = Strings.Get(LiveCatalog.NameKey(kind));
		string hint = Strings.Get(LiveCatalog.HintKey(kind));
		BitmapImage bitmapImage = (File.Exists(LivePreview(kind, "jpg")) ? new BitmapImage(new Uri(LivePreview(kind, "jpg")))
		{
			DecodePixelWidth = 360
		} : null);
		Grid picture = new Grid
		{
			Background = Look.Brush(Look.Gray(0.0)),
			CornerRadius = new CornerRadius(10.0)
		};
		Border item = new Border
		{
			CornerRadius = new CornerRadius(10.0),
			Background = ((bitmapImage != null) ? ((Brush)new ImageBrush
			{
				ImageSource = bitmapImage,
				Stretch = Stretch.UniformToFill
			}) : ((Brush)Look.Brush(Look.Gray(0.05))))
		};
		picture.Children.Add(item);
		Grid loopHolder = new Grid
		{
			CornerRadius = new CornerRadius(10.0),
			IsHitTestVisible = false,
			Opacity = 0.0,
			OpacityTransition = new ScalarTransition
			{
				Duration = TimeSpan.FromSeconds(0.25)
			}
		};
		picture.Children.Add(loopHolder);
		Border edge = new Border
		{
			CornerRadius = new CornerRadius(10.0),
			IsHitTestVisible = false
		};
		picture.Children.Add(edge);
		Border check = new Border
		{
			Width = 16.0,
			Height = 16.0,
			CornerRadius = new CornerRadius(8.0),
			Margin = new Thickness(6.0),
			HorizontalAlignment = HorizontalAlignment.Right,
			VerticalAlignment = VerticalAlignment.Top,
			Background = Look.Brush(Look.White(1.0)),
			IsHitTestVisible = false,
			Child = Kit.Icon("checkmark", 9.0, Look.Brush(Look.Gray(0.0)))
		};
		picture.Children.Add(check);
		Border locked = new Border
		{
			Height = 20.0,
			CornerRadius = new CornerRadius(10.0),
			Margin = new Thickness(6.0),
			Padding = new Thickness(6.0, 0.0, 6.0, 0.0),
			HorizontalAlignment = HorizontalAlignment.Right,
			VerticalAlignment = VerticalAlignment.Top,
			Background = Look.Brush(Look.Rgba(0.0, 0.0, 0.0, 0.6)),
			IsHitTestVisible = false,
			Child = Kit.Icon("lock.fill", 11.0, Look.Brush(Look.White(0.95)))
		};
		picture.Children.Add(locked);
		picture.SizeChanged += delegate(object _, SizeChangedEventArgs e)
		{
			if (e.NewSize.Width > 0.0)
			{
				picture.Height = Math.Round(e.NewSize.Width / 1.54, 1);
			}
		};
		Grid shadowPicked = CardShadow(PickedShadow);
		Grid shadowPlain = CardShadow(PlainShadow);
		Grid item2 = new Grid
		{
			Children = 
			{
				(UIElement)shadowPlain,
				(UIElement)shadowPicked,
				(UIElement)picture
			}
		};
		TextBlock label = Kit.Text(name, 12.0, Kit.Medium, look.Label);
		label.Margin = new Thickness(2.0, 0.0, 0.0, 0.0);
		label.MaxLines = 1;
		label.TextTrimming = TextTrimming.CharacterEllipsis;
		StackPanel stack = new StackPanel
		{
			Spacing = 6.0
		};
		stack.Children.Add(item2);
		stack.Children.Add(label);
		bool hovered = false;
		bool playing = false;
		MediaPlayer player = null;
		Microsoft.UI.Dispatching.DispatcherQueueTimer fadeOut = null;
		string tipShown = null;
		stack.SizeChanged += delegate(object _, SizeChangedEventArgs e)
		{
			stack.CenterPoint = new Vector3((float)e.NewSize.Width / 2f, (float)e.NewSize.Height / 2f, 0f);
		};
		stack.ScaleTransition = new Vector3Transition
		{
			Duration = TimeSpan.FromSeconds(0.18)
		};
		binds.Add(Show);
		stack.PointerEntered += delegate
		{
			hovered = true;
			SeenIfShown();
			Show();
		};
		stack.PointerExited += delegate
		{
			hovered = false;
			Show();
		};
		stack.PointerCanceled += delegate
		{
			hovered = false;
			Show();
		};
		bool watching = false;
		stack.Loaded += delegate
		{
			if (!watching)
			{
				WindowSeen += WindowCame;
				watching = true;
			}
			SeenIfShown();
			Show();
		};
		stack.Unloaded += delegate
		{
			if (watching)
			{
				WindowSeen -= WindowCame;
				watching = false;
			}
			Stop();
		};
		return Kit.Tap(stack, delegate
		{
			if (Locked())
			{
				Command("open", null, "code");
			}
			else if (!Picked())
			{
				pick();
			}
		});
		bool Locked()
		{
			return LiveCatalog.Locked(kind, App.State.Licence?.Status);
		}
		void Loop(bool play)
		{
			if (PosedDark.HasValue || !wasShown)
			{
				play = false;
			}
			if (play != playing)
			{
				playing = play;
				if (!play)
				{
					loopHolder.Opacity = 0.0;
					if (!(player == null))
					{
						if (fadeOut == null)
						{
							fadeOut = base.DispatcherQueue.CreateTimer();
							fadeOut.IsRepeating = false;
							fadeOut.Interval = TimeSpan.FromSeconds(0.25);
							fadeOut.Tick += delegate
							{
								fadeOut.Stop();
								if (!playing)
								{
									Release();
								}
							};
						}
						fadeOut.Stop();
						fadeOut.Start();
					}
				}
				else
				{
					fadeOut?.Stop();
					if (player != null)
					{
						player.Play();
						loopHolder.Opacity = 1.0;
					}
					else if (File.Exists(LivePreview(kind, "mp4")))
					{
						MediaPlayer obj = new MediaPlayer
						{
							IsLoopingEnabled = true,
							IsMuted = true,
							AutoPlay = true,
							Source = MediaSource.CreateFromUri(new Uri(LivePreview(kind, "mp4")))
						};
						MediaPlayer mediaPlayer = obj;
						player = obj;
						MediaPlayer made = mediaPlayer;
						made.CommandManager.IsEnabled = false;
						made.MediaOpened += delegate
						{
							base.DispatcherQueue.TryEnqueue(delegate
							{
								if (playing && (object)player == made)
								{
									loopHolder.Opacity = 1.0;
								}
							});
						};
						MediaPlayerElement mediaPlayerElement = new MediaPlayerElement
						{
							Stretch = Stretch.UniformToFill,
							AreTransportControlsEnabled = false,
							IsHitTestVisible = false
						};
						mediaPlayerElement.SetMediaPlayer(made);
						loopHolder.Children.Add(mediaPlayerElement);
					}
				}
			}
		}
		bool Picked()
		{
			return picked();
		}
		void Release()
		{
			fadeOut?.Stop();
			if (!(player == null))
			{
				MediaPlayer mediaPlayer = player;
				player = null;
				mediaPlayer.Pause();
				foreach (MediaPlayerElement item3 in loopHolder.Children.OfType<MediaPlayerElement>())
				{
					item3.SetMediaPlayer(null);
				}
				loopHolder.Children.Clear();
				mediaPlayer.Dispose();
			}
		}
		void Show()
		{
			bool flag = Picked();
			bool flag2 = Locked();
			edge.BorderBrush = Look.Brush(Look.White(flag ? 0.9 : 0.1));
			edge.BorderThickness = new Thickness(flag ? 2.0 : 0.5);
			check.Visibility = ((!flag || flag2) ? Visibility.Collapsed : Visibility.Visible);
			locked.Visibility = ((!flag2) ? Visibility.Collapsed : Visibility.Visible);
			shadowPicked.Visibility = ((!flag) ? Visibility.Collapsed : Visibility.Visible);
			shadowPlain.Visibility = (flag ? Visibility.Collapsed : Visibility.Visible);
			label.FontWeight = (flag ? Kit.Semibold : Kit.Medium);
			label.Foreground = (flag ? look.Label : look.PrimaryBrush(0.7));
			stack.Scale = ((hovered && !flag) ? new Vector3(1.025f, 1.025f, 1f) : Vector3.One);
			string text = (flag ? string.Format(L("Live.LockedPicked"), Strings.Get(LiveCatalog.NameKey(LiveSceneKind.Wall))) : L("Live.Locked"));
			string text2 = (flag2 ? (hint + "\n" + text) : hint);
			if (text2 != tipShown)
			{
				tipShown = text2;
				ToolTipService.SetToolTip(stack, text2);
				AutomationProperties.SetName(stack, flag2 ? (name + ", " + L("Live.Locked")) : name);
			}
			Loop(flag || hovered);
		}
		void Stop()
		{
			hovered = false;
			playing = false;
			loopHolder.Opacity = 0.0;
			Release();
		}
		void WindowCame(bool seen)
		{
			if (!seen)
			{
				Stop();
			}
			Show();
		}
	}

	private StackPanel DesktopPlayerGroup()
	{
		Grid grid = SwitchRow(L("DesktopPlayer.Switch"), L("DesktopPlayer.SwitchDetail"), "play.circle.fill", () => s.DesktopPlayer, delegate(bool v)
		{
			s.DesktopPlayer = v;
		});
		StackPanel e = Rows(Kit.Divider(look), OpacityRow(L("DesktopPlayer.Opacity"), () => Looks.DesktopPlayerOpacity(s), delegate(double v)
		{
			s.DesktopPlayerOpacity = v;
		}), Kit.Divider(look), PlayerSizeRow(L("DesktopPlayer.Size"), () => Looks.DesktopPlayerSize(s), delegate(double v)
		{
			s.DesktopPlayerSize = v;
		}));
		StackPanel group = Kit.Group(look, L("DesktopPlayer.Group"), L("DesktopPlayer.Caption"), GroupExample("desktop", "player", "desktopPlayerPreview"), grid, Kit.Divider(look), PlayerPosition(), ShownWhen(e, () => s.DesktopPlayer));
		spots["desktopPlayer"] = group;
		group.Unloaded += delegate
		{
			if (spots.TryGetValue("desktopPlayer", out FrameworkElement value) && (object)value == group)
			{
				spots.Remove("desktopPlayer");
			}
		};
		return group;
	}

	private StackPanel OpacityRow(string title, Func<double> get, Action<double> set)
	{
		return SliderRow(title, "drop.halffull", get, () => $"{Math.Round(get() * 100.0)}%", delegate(double t)
		{
			Change(delegate
			{
				set(Math.Round(t, 2));
			});
		}, L("DesktopPlayer.NoCard"), L("DesktopPlayer.FullCard"));
	}

	private StackPanel PlayerSizeRow(string title, Func<double> get, Action<double> set)
	{
		return SliderRow(title, "arrow.up.left.and.arrow.down.right", () => (get() - 0.6) / 1.0, () => $"{Math.Round(get() * 100.0)}%", delegate(double t)
		{
			Change(delegate
			{
				set(Math.Round(0.6 + t * 1.0, 2));
			});
		}, L("Clock.Smaller"), L("Clock.Larger"));
	}

	private StackPanel PlayerPosition()
	{
		StackPanel stackPanel = new StackPanel();
		stackPanel.Children.Add(ShownWhen(Rows(PlayerShowOnRow(), Kit.Divider(look)), () => ManyDisplays));
		stackPanel.Children.Add(SwitchRow(L("DesktopPlayer.UnderClock"), L("DesktopPlayer.UnderClockDetail"), "clock", () => DesktopPlaces.PlayerUnderClock(s), delegate(bool v)
		{
			DesktopPlaces.SetPlayerUnderClock(s, v);
		}));
		stackPanel.Children.Add(Kit.Divider(look));
		stackPanel.Children.Add(MoveRow(L("DesktopPlayer.Position"), L("DesktopPlayer.MoveDetail"), L("DesktopPlayer.Move"), "player"));
		return stackPanel;
	}

	private Grid PlayerShowOnRow()
	{
		TextBlock label = Kit.Text("", 11.5, Kit.Regular, look.Label);
		label.MaxWidth = 150.0;
		label.TextTrimming = TextTrimming.CharacterEllipsis;
		Border pill = PopUp(label);
		Grid result = Kit.Row(look, L("DesktopPlayer.ShowOn"), null, "display", pill);
		Kit.Tap(pill, delegate
		{
			IReadOnlyList<DisplayInfo> screens = Screens;
			IReadOnlyList<string> readOnlyList = ScreenNames(screens);
			bool flag = All();
			DisplayInfo displayInfo = (flag ? null : DesktopPlayerRules.Shown(s, screens));
			MenuFlyout menu = new MenuFlyout();
			for (int i = 0; i < screens.Count; i++)
			{
				Item(DisplayChoice.ValueOf(screens[i]), readOnlyList[i], (object)screens[i] == displayInfo, menu);
			}
			menu.Items.Add(new MenuFlyoutSeparator());
			Item("all", L("Displays.All"), flag, menu);
			menu.Closed += delegate
			{
				this.MenuClosed?.Invoke();
			};
			menu.ShowAt(pill);
		});
		binds.Add(delegate
		{
			TextBlock textBlock = label;
			object text;
			if (!All())
			{
				DisplayInfo displayInfo = DesktopPlayerRules.Shown(s, Screens);
				text = (((object)displayInfo != null) ? (ScreenName(displayInfo.Id) ?? "") : L("Island.MonitorMain"));
			}
			else
			{
				text = L("Displays.All");
			}
			textBlock.Text = (string)text;
		});
		return result;
		bool All()
		{
			return DesktopPlayerRules.Choice(s) == "all";
		}
		void Item(string value, string text, bool ticked, MenuFlyout menu)
		{
			ToggleMenuFlyoutItem toggleMenuFlyoutItem = new ToggleMenuFlyoutItem
			{
				Text = text,
				IsChecked = ticked
			};
			toggleMenuFlyoutItem.Click += delegate
			{
				if (!ticked)
				{
					Change(delegate(MeloraSettings x)
					{
						x.DesktopPlayerMonitor = value;
					});
				}
			};
			menu.Items.Add(toggleMenuFlyoutItem);
		}
	}

	private IReadOnlyList<string> ScreenNames(IReadOnlyList<DisplayInfo> screens)
	{
		return DisplayChoice.Labels(screens, L("Displays.BuiltIn"), L("Displays.Numbered"));
	}

	private string? ScreenName(string id)
	{
		IReadOnlyList<DisplayInfo> screens = Screens;
		IReadOnlyList<string> readOnlyList = ScreenNames(screens);
		DisplayInfo displayInfo = DisplayChoice.Find(id, screens);
		for (int i = 0; i < screens.Count; i++)
		{
			if ((object)screens[i] == displayInfo)
			{
				return readOnlyList[i];
			}
		}
		return null;
	}

	private StackPanel DisplaysPage()
	{
		StackPanel stackPanel = new StackPanel
		{
			Spacing = 14.0
		};
		stackPanel.Children.Add(Kit.Group(look, L("Displays.Connected"), null, Arrangement()));
		stackPanel.Children.Add(Kit.Group(look, L("Displays.ShowOn"), L("Displays.ShowOnCaption"), ChoiceRow(L("Page.Island"), "capsule.fill", () => s.IslandMonitor, delegate(string v)
		{
			s.IslandMonitor = v;
		}, new string[2] { "primary", "cursor" }, all: true, delegate(string v)
		{
			if (v == "cursor")
			{
				return L("Displays.IslandMouse");
			}
			return (v == "all") ? L("Displays.IslandAll") : Where(v, "Displays.IslandMain", "Displays.IslandOne");
		}), Kit.Divider(look), ChoiceRow(L("Desktop.Switch"), "opticaldisc.fill", () => s.DesktopMonitor, delegate(string v)
		{
			s.DesktopMonitor = v;
		}, new string[1] { "primary" }, all: true, (string v) => (!(v == "all")) ? Where(v, "Displays.DesktopMain", "Displays.DesktopOne") : L("Displays.DesktopAll")), Kit.Divider(look), ChoiceRow(L("Page.BeatGlow"), "waveform", () => s.GlowMonitor, delegate(string v)
		{
			s.GlowMonitor = v;
		}, new string[1] { "island" }, all: true, delegate(string v)
		{
			if (v == "island")
			{
				return L("Displays.GlowIsland");
			}
			return (v == "all") ? L("Displays.GlowAll") : Where(v, "Displays.GlowMain", "Displays.GlowOne");
		})));
		TextBlock control = Kit.Text(L("Displays.All"), 11.5, Kit.Regular, look.Secondary);
		UIElementCollection children = stackPanel.Children;
		FrameworkElement item = (spots["displaysLock"] = Kit.Group(look, null, L("Displays.LockCaption"), Kit.Row(look, L("Lock.MeloraLock"), L("Displays.LockDetail"), "lock.fill", control)));
		children.Add(item);
		return stackPanel;
	}

	private string Where(string choice, string mainKey, string oneKey)
	{
		if (!DisplayChoice.IsMonitor(choice))
		{
			return L(mainKey);
		}
		string text = ScreenName(choice);
		if (text == null)
		{
			return L("Displays.Unplugged");
		}
		return string.Format(L(oneKey), text);
	}

	private string ChoiceTitle(string value)
	{
		if (!(value == "primary") && (value == null || value.Length != 0))
		{
			return value switch
			{
				"cursor" => L("Island.MonitorMouse"), 
				"island" => L("Displays.WithIsland"), 
				"all" => L("Displays.All"), 
				_ => ScreenName(value) ?? L("Displays.Away"), 
			};
		}
		return L("Island.MonitorMain");
	}

	private Grid ChoiceRow(string title, string sf, Func<string> get, Action<string> set, string[] words, bool all, Func<string, string> detail)
	{
		TextBlock label = Kit.Text(ChoiceTitle(get()), 11.5, Kit.Regular, look.Label);
		label.MaxWidth = 150.0;
		Border pill = PopUp(label);
		TextBlock detailText;
		Grid result = Kit.Row(look, title, detail(get()), sf, pill, out detailText);
		string now = get();
		MenuFlyout menu = new MenuFlyout();
		bool picked = false;
		Kit.Tap(pill, delegate
		{
			string[] array = words;
			foreach (string value in array)
			{
				Item(value, ChoiceTitle(value));
			}
			menu.Items.Add(new MenuFlyoutSeparator());
			IReadOnlyList<DisplayInfo> screens = Screens;
			IReadOnlyList<string> readOnlyList = ScreenNames(screens);
			DisplayInfo displayInfo = (DisplayChoice.IsMonitor(now) ? DisplayChoice.Find(now, screens) : null);
			for (int j = 0; j < screens.Count; j++)
			{
				Item(DisplayChoice.ValueOf(screens[j]), readOnlyList[j], (object)screens[j] == displayInfo);
			}
			if (!picked && DisplayChoice.IsMonitor(now))
			{
				menu.Items.Add(new ToggleMenuFlyoutItem
				{
					Text = L("Displays.Away"),
					IsChecked = true,
					IsEnabled = false
				});
			}
			if (all)
			{
				menu.Items.Add(new MenuFlyoutSeparator());
				Item("all", L("Displays.All"));
			}
			menu.Closed += delegate
			{
				this.MenuClosed?.Invoke();
			};
			menu.ShowAt(pill);
		});
		binds.Add(delegate
		{
			label.Text = ChoiceTitle(get());
			detailText.Text = detail(get());
		});
		return result;
		void Item(string value, string text, bool? isOn = null)
		{
			bool flag = isOn ?? string.Equals(value, now, StringComparison.OrdinalIgnoreCase);
			picked |= flag;
			ToggleMenuFlyoutItem toggleMenuFlyoutItem = new ToggleMenuFlyoutItem
			{
				Text = text,
				IsChecked = flag
			};
			toggleMenuFlyoutItem.Click += delegate
			{
				if (!string.Equals(value, get(), StringComparison.OrdinalIgnoreCase))
				{
					Change(delegate
					{
						set(value);
					});
				}
			};
			menu.Items.Add(toggleMenuFlyoutItem);
		}
	}

	private Border PopUp(TextBlock label)
	{
		label.VerticalAlignment = VerticalAlignment.Center;
		StackPanel stackPanel = new StackPanel
		{
			Spacing = -3.5,
			VerticalAlignment = VerticalAlignment.Center
		};
		stackPanel.Children.Add(Kit.Icon("chevron.up", 6.5, look.Secondary));
		stackPanel.Children.Add(Kit.Icon("chevron.down", 6.5, look.Secondary));
		StackPanel stackPanel2 = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			Spacing = 6.0
		};
		stackPanel2.Children.Add(label);
		stackPanel2.Children.Add(stackPanel);
		return new Border
		{
			Height = 20.0,
			Padding = new Thickness(8.0, 0.0, 6.0, 0.0),
			CornerRadius = new CornerRadius(6.0),
			Background = look.PrimaryBrush(look.Dark ? 0.1 : 0.06),
			BorderBrush = look.PrimaryBrush(look.Dark ? 0.06 : 0.08),
			BorderThickness = new Thickness(0.5),
			Child = stackPanel2
		};
	}

	private StackPanel Arrangement()
	{
		StackPanel stackPanel = new StackPanel();
		Grid picture = new Grid
		{
			Height = 118.0,
			Padding = new Thickness(12.0, 14.0, 12.0, 12.0)
		};
		StackPanel list = new StackPanel();
		stackPanel.Children.Add(picture);
		stackPanel.Children.Add(list);
		string drawn = "";
		binds.Add(delegate
		{
			IReadOnlyList<DisplayInfo> screens = Screens;
			string text = string.Join("|", screens) + $"|{s.IslandMonitor}|{s.DesktopMonitor}|{s.GlowMonitor}";
			if (!(text == drawn))
			{
				drawn = text;
				picture.Children.Clear();
				picture.Children.Add(Desk(screens));
				list.Children.Clear();
				IReadOnlyList<string> readOnlyList = ScreenNames(screens);
				for (int i = 0; i < screens.Count; i++)
				{
					list.Children.Add(Kit.Divider(look));
					list.Children.Add(ScreenRow(i + 1, readOnlyList[i], screens[i]));
				}
			}
		});
		return stackPanel;
	}

	private Grid ScreenRow(int number, string name, DisplayInfo d)
	{
		Grid grid = new Grid
		{
			MinHeight = 42.0,
			Padding = new Thickness(12.0, 0.0, 12.0, 0.0),
			ColumnSpacing = 10.0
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
		Border border = Kit.SettingIcon(look, "");
		border.VerticalAlignment = VerticalAlignment.Center;
		TextBlock textBlock = Kit.Text(number.ToString(CultureInfo.InvariantCulture), 11.0, Kit.Semibold, look.Label);
		textBlock.HorizontalAlignment = HorizontalAlignment.Center;
		textBlock.VerticalAlignment = VerticalAlignment.Center;
		border.Child = textBlock;
		grid.Children.Add(border);
		StackPanel stackPanel = new StackPanel
		{
			Spacing = 1.0,
			VerticalAlignment = VerticalAlignment.Center,
			Margin = new Thickness(0.0, 0.0, 6.0, 0.0)
		};
		stackPanel.Children.Add(Kit.Text(name, 12.5, Kit.Regular, look.Label));
		stackPanel.Children.Add(Kit.Text(string.Format(CultureInfo.CurrentCulture, L("Displays.Size"), d.Width, d.Height, Math.Round(d.Scale * 100.0)), 10.5, Kit.Regular, look.Secondary));
		Grid.SetColumn(stackPanel, 1);
		grid.Children.Add(stackPanel);
		if (d.Main)
		{
			Border border2 = Kit.Badge(look, L("Displays.MainBadge"));
			Grid.SetColumn(border2, 2);
			grid.Children.Add(border2);
		}
		return grid;
	}

	private FrameworkElement Desk(IReadOnlyList<DisplayInfo> screens)
	{
		Canvas canvas = new Canvas
		{
			HorizontalAlignment = HorizontalAlignment.Center,
			VerticalAlignment = VerticalAlignment.Center
		};
		if (screens.Count == 0)
		{
			return canvas;
		}
		DeskFit deskFit = DeskLayout.Fit(DeskLayout.Rects(screens), 320.0, 92.0);
		canvas.Width = deskFit.Width;
		canvas.Height = deskFit.Height;
		IReadOnlyList<string> readOnlyList = On(s.IslandMonitor);
		string choice = ((s.GlowMonitor == "island") ? s.IslandMonitor : s.GlowMonitor);
		IReadOnlyList<string> readOnlyList2 = On(choice);
		IReadOnlyList<string> readOnlyList3 = On(s.DesktopMonitor);
		for (int i = 0; i < screens.Count; i++)
		{
			DisplayInfo d = screens[i];
			SceneRect sceneRect = deskFit.Places[i];
			double x = sceneRect.X;
			double y = sceneRect.Y;
			double width = sceneRect.Width;
			double height = sceneRect.Height;
			Grid grid = new Grid
			{
				Width = Math.Max(1.0, width - 3.0),
				Height = Math.Max(1.0, height - 3.0)
			};
			Canvas.SetLeft(grid, x + 1.5);
			Canvas.SetTop(grid, y + 1.5);
			grid.Children.Add(new Border
			{
				CornerRadius = new CornerRadius(5.0),
				Background = Look.Brush(look.Dark ? Look.White(0.07) : Look.White(0.75)),
				BorderBrush = look.PrimaryBrush((!d.Main) ? (look.Dark ? 0.18 : 0.14) : (look.Dark ? 0.45 : 0.35)),
				BorderThickness = new Thickness(d.Main ? 1.0 : 0.75)
			});
			double num = Strength(choice, readOnlyList2);
			if (num > 0.0)
			{
				grid.Children.Add(new Border
				{
					CornerRadius = new CornerRadius(5.0),
					BorderThickness = new Thickness(1.6),
					Opacity = num,
					BorderBrush = new LinearGradientBrush
					{
						StartPoint = new Point(0f, 0f),
						EndPoint = new Point(1f, 1f),
						GradientStops = 
						{
							new GradientStop
							{
								Color = Look.MeloraViolet,
								Offset = 0.0
							},
							new GradientStop
							{
								Color = Look.MeloraPink,
								Offset = 1.0
							}
						}
					}
				});
			}
			double num2 = Strength(s.IslandMonitor, readOnlyList);
			if (num2 > 0.0)
			{
				grid.Children.Add(new Border
				{
					Width = Math.Clamp(width * 0.2, 12.0, 28.0),
					Height = 5.0,
					CornerRadius = new CornerRadius(2.5),
					Margin = new Thickness(0.0, 3.0, 0.0, 0.0),
					HorizontalAlignment = HorizontalAlignment.Center,
					VerticalAlignment = VerticalAlignment.Top,
					Background = Look.Brush(Look.Black(0.92)),
					BorderBrush = Look.Brush(look.Dark ? Look.White(0.22) : Look.Black(0.0)),
					BorderThickness = new Thickness(look.Dark ? 0.5 : 0.0),
					Opacity = num2
				});
			}
			if (Has(readOnlyList3))
			{
				FrameworkElement frameworkElement = Kit.Icon("opticaldisc.fill", Math.Clamp(height * 0.2, 7.0, 12.0), look.PrimaryBrush(0.55));
				frameworkElement.HorizontalAlignment = HorizontalAlignment.Left;
				frameworkElement.VerticalAlignment = VerticalAlignment.Bottom;
				frameworkElement.Margin = new Thickness(5.0, 0.0, 0.0, 5.0);
				grid.Children.Add(frameworkElement);
			}
			TextBlock textBlock = Kit.Text((i + 1).ToString(CultureInfo.InvariantCulture), Math.Clamp(height * 0.26, 11.0, 17.0), Kit.Semibold, look.PrimaryBrush(d.Main ? 0.75 : 0.5));
			textBlock.HorizontalAlignment = HorizontalAlignment.Center;
			textBlock.VerticalAlignment = VerticalAlignment.Center;
			grid.Children.Add(textBlock);
			canvas.Children.Add(grid);
			bool Has(IReadOnlyList<string> on)
			{
				return on.Any((string id) => string.Equals(id, d.Id, StringComparison.OrdinalIgnoreCase));
			}
			double Strength(string? choice2, IReadOnlyList<string> on)
			{
				if (!Follows(choice2))
				{
					return Has(on) ? 1 : 0;
				}
				return 0.35;
			}
		}
		return canvas;
		static bool Follows(string? text)
		{
			return text == "cursor";
		}
		IReadOnlyList<string> On(string? choice2)
		{
			return DisplayChoice.Resolve(choice2, screens);
		}
	}

	private static string LyricsText(string key)
	{
		return Strings.Get("Mini.Lyrics." + key);
	}

	private static LinearGradientBrush AccentGradient()
	{
		return new LinearGradientBrush
		{
			StartPoint = new Point(0.0, 0.0),
			EndPoint = new Point(1.0, 1.0),
			GradientStops = 
			{
				new GradientStop
				{
					Color = Look.MeloraViolet,
					Offset = 0.0
				},
				new GradientStop
				{
					Color = Look.MeloraPink,
					Offset = 1.0
				}
			}
		};
	}

	private StackPanel LyricsPage()
	{
		StackPanel stackPanel = new StackPanel
		{
			Spacing = 14.0
		};
		stackPanel.Children.Add(LyricsPreviewBox());
		stackPanel.Children.Add(Kit.Group(look, LyricsText("Style"), LyricsText("StyleCaption"), StyleChoices()));
		stackPanel.Children.Add(Kit.Group(look, LyricsText("Timing"), LyricsText("TimingCaption"), SyncSlider()));
		stackPanel.Children.Add(LyricsFixGroup());
		stackPanel.Children.Add(ShownWhen(LyricsLookGroups(), () => LyricsStyleNow != LyricsStyle.Lines));
		stackPanel.Children.Add(Kit.Group(look, LyricsText("Where"), null, SwitchRow(LyricsText("OpenOnLock"), LyricsText("OpenOnLockDetail"), "lock.fill", () => s.LyricsOpenOnLock, delegate(bool v)
		{
			s.LyricsOpenOnLock = v;
		}), Kit.Divider(look), SwitchRow(LyricsText("OnDesktop"), LyricsText("OnDesktopDetail"), "macwindow", () => s.DesktopTurntable && s.DesktopStyle == "words", delegate(bool v)
		{
			if (v)
			{
				s.DesktopStyle = "words";
				s.DesktopTurntable = true;
			}
			else
			{
				s.DesktopTurntable = false;
			}
		}), Kit.Divider(look), SwitchRow(LyricsText("KeepScreenOn"), LyricsText("KeepScreenOnDetail"), "sun.max.fill", () => s.LyricsKeepScreenOn, delegate(bool v)
		{
			s.LyricsKeepScreenOn = v;
		})));
		return stackPanel;
	}

	private Grid LyricsPreviewBox()
	{
		double height = 187.5;
		LyricsPreview preview = new LyricsPreview(Copy(s))
		{
			Height = height
		};
		lyricsPreview = preview;
		preview.Unloaded += delegate
		{
			if (lyricsPreview == preview)
			{
				lyricsPreview = null;
			}
		};
		binds.Add(delegate
		{
			preview.Update(Copy(s));
		});
		Grid grid = new Grid
		{
			Height = height
		};
		grid.Children.Add(new Border
		{
			CornerRadius = new CornerRadius(14.0),
			Child = preview,
			Background = Look.Brush(Colors.Black)
		});
		grid.Children.Add(new Border
		{
			CornerRadius = new CornerRadius(14.0),
			BorderBrush = look.PrimaryBrush(0.14),
			BorderThickness = new Thickness(0.5),
			IsHitTestVisible = false
		});
		if (PosedDark.HasValue)
		{
			((Border)grid.Children[0]).Background = look.PrimaryBrush(0.0);
		}
		return grid;
	}

	private Grid StyleChoices()
	{
		Grid grid = new Grid
		{
			Padding = new Thickness(0.0, 12.0, 0.0, 12.0),
			ColumnSpacing = 6.0,
			RowSpacing = 10.0
		};
		LyricsStyle[] styles = LyricsLook.Styles;
		int columns = 4;
		for (int i = 0; i < columns; i++)
		{
			grid.ColumnDefinitions.Add(new ColumnDefinition());
		}
		for (int i = 0; i < (styles.Length + columns - 1) / columns; i++)
		{
			grid.RowDefinitions.Add(new RowDefinition
			{
				Height = GridLength.Auto
			});
		}
		for (int i = 0; i < styles.Length; i++)
		{
			LyricsStyle style = styles[i];
			StackPanel obj = new StackPanel
			{
				Spacing = 5.0,
				HorizontalAlignment = HorizontalAlignment.Stretch
			};
			Border tile = new Border
			{
				Width = 42.0,
				Height = 42.0,
				CornerRadius = new CornerRadius(12.0),
				HorizontalAlignment = HorizontalAlignment.Center
			};
			Border shadow = new Border
			{
				Width = 42.0,
				Height = 42.0,
				CornerRadius = new CornerRadius(12.0),
				HorizontalAlignment = HorizontalAlignment.Center,
				Translation = new Vector3(0f, 2f, 0f)
			};
			Grid item = new Grid
			{
				Children = 
				{
					(UIElement)shadow,
					(UIElement)tile
				}
			};
			obj.Children.Add(item);
			TextBlock name = Kit.Text(LyricsText("Style." + style.Key()), 10.5, Kit.Regular, look.Secondary);
			name.HorizontalAlignment = HorizontalAlignment.Center;
			name.TextTrimming = TextTrimming.CharacterEllipsis;
			obj.Children.Add(name);
			binds.Add(delegate
			{
				bool flag = LyricsStyleNow == style;
				tile.Background = (flag ? ((Brush)AccentGradient()) : ((Brush)look.PrimaryBrush(0.07)));
				tile.Child = Kit.Icon(style.Symbol(), 15.0, flag ? Look.Brush(Colors.White) : look.PrimaryBrush(0.72));
				shadow.Background = Look.Brush(flag ? Color.FromArgb(45, LyricsAccent.R, LyricsAccent.G, LyricsAccent.B) : Colors.Transparent);
				name.FontWeight = (flag ? Kit.Semibold : Kit.Regular);
				name.Foreground = (flag ? look.Label : look.Secondary);
			});
			StackPanel stackPanel = Kit.Tap(obj, delegate
			{
				if (LyricsStyleNow != style)
				{
					Change(delegate(MeloraSettings x)
					{
						x.LyricsStyle = style.Key();
					});
				}
			});
			Grid.SetColumn(stackPanel, i % columns);
			Grid.SetRow(stackPanel, i / columns);
			grid.Children.Add(stackPanel);
		}
		return grid;
	}

	private StackPanel LyricsLookGroups()
	{
		StackPanel stackPanel = new StackPanel
		{
			Spacing = 14.0
		};
		Grid grid = new Grid
		{
			ColumnSpacing = 6.0,
			Padding = new Thickness(10.0)
		};
		LyricsBackdrop[] backdrops = LyricsLook.Backdrops;
		for (int i = 0; i < backdrops.Length; i++)
		{
			grid.ColumnDefinitions.Add(new ColumnDefinition());
			LyricsBackdrop kind = backdrops[i];
			TextBlock label = Kit.Text(LyricsText("Backdrop." + kind.Key()), 11.5, Kit.Regular, look.Label);
			label.HorizontalAlignment = HorizontalAlignment.Center;
			label.VerticalAlignment = VerticalAlignment.Center;
			Border chip = new Border
			{
				Height = 28.0,
				CornerRadius = new CornerRadius(8.0),
				Child = label
			};
			binds.Add(delegate
			{
				bool flag = LyricsBackdropNow == kind;
				chip.Background = (flag ? ((Brush)AccentGradient()) : ((Brush)look.PrimaryBrush(0.08)));
				label.FontWeight = (flag ? Kit.Semibold : Kit.Regular);
				label.Foreground = (flag ? Look.Brush(Colors.White) : look.Label);
				Border border = chip;
				bool flag2 = LyricsStyleNow == LyricsStyle.Terminal;
				if (flag2)
				{
					LyricsBackdrop lyricsBackdrop = kind;
					bool flag3 = (uint)(lyricsBackdrop - 2) <= 1u;
					flag2 = flag3;
				}
				border.Visibility = (flag2 ? Visibility.Collapsed : Visibility.Visible);
			});
			Grid.SetColumn(chip, i);
			grid.Children.Add(Kit.Tap(chip, delegate
			{
				Change(delegate(MeloraSettings x)
				{
					x.LyricsBackdrop = kind.Key();
				});
			}));
		}
		StackPanel stackPanel2 = Kit.Group(look, LyricsText("Background"), LyricsText("BackdropAbout." + LyricsBackdropNow.Key()), grid);
		UIElementCollection children = stackPanel2.Children;
		TextBlock caption = (TextBlock)children[children.Count - 1];
		binds.Add(delegate
		{
			caption.Text = LyricsText("BackdropAbout." + LyricsBackdropNow.Key());
		});
		stackPanel.Children.Add(stackPanel2);
		stackPanel.Children.Add(Kit.Group(look, LyricsText("TextColor"), null, Swatches()));
		StackPanel stackPanel3 = new StackPanel();
		stackPanel3.Children.Add(LyricsSlider(LyricsText("Scatter"), LyricsText("ScatterDetail"), () => s.LyricsScatter, delegate(double v)
		{
			s.LyricsScatter = v;
		}));
		stackPanel3.Children.Add(ShownWhen(Kit.Divider(look), () => LyricsStyleNow != LyricsStyle.Stars));
		stackPanel3.Children.Add(ShownWhen(LyricsSlider(LyricsText("Tilt"), LyricsText("TiltDetail"), () => s.LyricsTilt, delegate(double v)
		{
			s.LyricsTilt = v;
		}), () => LyricsStyleNow != LyricsStyle.Stars));
		stackPanel3.Children.Add(ShownWhen(Kit.Divider(look), () => LyricsStyleNow == LyricsStyle.Lens));
		stackPanel3.Children.Add(ShownWhen(LyricsSlider(LyricsText("Glass"), LyricsText("GlassDetail"), () => s.LyricsBulge, delegate(double v)
		{
			s.LyricsBulge = v;
		}), () => LyricsStyleNow == LyricsStyle.Lens));
		stackPanel3.Children.Add(Kit.Divider(look));
		Border reset = new Border
		{
			Padding = new Thickness(0.0, 8.0, 0.0, 8.0)
		};
		binds.Add(delegate
		{
			Border border = Kit.Button(look, LyricsText("Reset"), Reset, !LyricsLook.MovementIsRecommended(s.LyricsScatter, s.LyricsTilt, s.LyricsBulge));
			border.HorizontalAlignment = HorizontalAlignment.Center;
			reset.Child = border;
		});
		stackPanel3.Children.Add(reset);
		stackPanel3.Children.Add(ShownWhen(Kit.Divider(look), () => LyricsStyleNow != LyricsStyle.Stars));
		stackPanel3.Children.Add(ShownWhen(SwitchRow(LyricsText("Pictures"), LyricsText("PicturesDetail"), "star.fill", () => s.LyricsPictures, delegate(bool v)
		{
			s.LyricsPictures = v;
		}), () => LyricsStyleNow != LyricsStyle.Stars));
		stackPanel3.Children.Add(ShownWhen(Kit.Divider(look), Plain));
		stackPanel3.Children.Add(ShownWhen(SwitchRow(LyricsText("CoverInside"), LyricsText("CoverInsideDetail"), "textformat.alt", () => s.LyricsCoverInWords, delegate(bool v)
		{
			s.LyricsCoverInWords = v;
		}), Plain));
		stackPanel.Children.Add(ShownWhen(Kit.Group(look, LyricsText("Movement"), null, stackPanel3), () => LyricsStyleNow.UsesEngine()));
		return stackPanel;
		bool Plain()
		{
			LyricsBackdrop lyricsBackdropNow = LyricsBackdropNow;
			if ((uint)lyricsBackdropNow <= 1u)
			{
				return true;
			}
			return false;
		}
		void Reset()
		{
			Change(delegate(MeloraSettings x)
			{
				x.LyricsScatter = 0.35;
				x.LyricsTilt = 0.15;
				x.LyricsBulge = 0.55;
			});
		}
	}

	private StackPanel Swatches()
	{
		StackPanel stackPanel = new StackPanel
		{
			Padding = new Thickness(12.0, 10.0, 12.0, 10.0),
			Spacing = 2.0
		};
		StackPanel stackPanel2 = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			Spacing = 6.0
		};
		for (int i = -1; i < LyricsLook.Inks.Length; i++)
		{
			int ink = i;
			Brush fill = ((ink < 0) ? ((Brush)Wheel()) : ((Brush)Look.Brush(Look.Rgba(LyricsLook.Inks[ink].R, LyricsLook.Inks[ink].G, LyricsLook.Inks[ink].B))));
			Grid grid = new Grid
			{
				Width = 25.0,
				Height = 25.0
			};
			grid.Children.Add(new Ellipse
			{
				Width = 20.0,
				Height = 20.0,
				Fill = fill
			});
			grid.Children.Add(new Ellipse
			{
				Width = 20.0,
				Height = 20.0,
				Stroke = look.PrimaryBrush(0.2),
				StrokeThickness = 0.5
			});
			Ellipse ring = new Ellipse
			{
				Width = 25.0,
				Height = 25.0,
				StrokeThickness = 1.5
			};
			grid.Children.Add(ring);
			binds.Add(delegate
			{
				ring.Stroke = look.PrimaryBrush((s.LyricsInk == ink || (ink < 0 && s.LyricsInk < 0)) ? 0.85 : 0.0);
			});
			stackPanel2.Children.Add(Kit.Tap(grid, delegate
			{
				Change(delegate(MeloraSettings x)
				{
					x.LyricsInk = ink;
				});
			}));
		}
		stackPanel.Children.Add(stackPanel2);
		TextBlock meaning = Kit.Text("", 10.0, Kit.Regular, look.Secondary);
		binds.Add(delegate
		{
			meaning.Text = LyricsText((s.LyricsInk < 0) ? "FromAlbum" : "YourColor");
		});
		stackPanel.Children.Add(meaning);
		return stackPanel;
	}

	private static LinearGradientBrush Wheel()
	{
		LinearGradientBrush linearGradientBrush = new LinearGradientBrush
		{
			StartPoint = new Point(0f, 0f),
			EndPoint = new Point(1f, 1f)
		};
		Color[] array = new Color[6]
		{
			Look.Rgba(1.0, 0.23, 0.19),
			Look.Rgba(1.0, 0.58, 0.0),
			Look.Rgba(1.0, 0.8, 0.0),
			Look.Rgba(0.2, 0.78, 0.35),
			Look.Rgba(0.0, 0.48, 1.0),
			Look.Rgba(0.69, 0.32, 0.87)
		};
		for (int i = 0; i < array.Length; i++)
		{
			linearGradientBrush.GradientStops.Add(new GradientStop
			{
				Color = array[i],
				Offset = (double)i / (double)(array.Length - 1)
			});
		}
		return linearGradientBrush;
	}

	private StackPanel LyricsSlider(string title, string detail, Func<double> get, Action<double> set)
	{
		StackPanel obj = new StackPanel
		{
			Spacing = 4.0,
			Padding = new Thickness(12.0, 9.0, 12.0, 9.0)
		};
		Grid grid = new Grid
		{
			ColumnDefinitions = 
			{
				new ColumnDefinition
				{
					Width = GridLength.Auto
				},
				new ColumnDefinition()
			},
			Children = { (UIElement)Kit.Text(title, 12.5, Kit.Regular, look.Label) }
		};
		TextBlock textBlock = Kit.Text(detail, 10.5, Kit.Regular, look.Secondary);
		textBlock.HorizontalAlignment = HorizontalAlignment.Right;
		textBlock.VerticalAlignment = VerticalAlignment.Bottom;
		textBlock.Margin = new Thickness(6.0, 0.0, 0.0, 0.0);
		Grid.SetColumn(textBlock, 1);
		grid.Children.Add(textBlock);
		obj.Children.Add(grid);
		MacSlider slider = new MacSlider(look, double.NaN, get());
		slider.Changed += delegate(double v)
		{
			Change(delegate
			{
				set(Math.Round(v, 3));
			});
		};
		binds.Add(delegate
		{
			if (Math.Abs(slider.Value - get()) > 0.002)
			{
				slider.Set(get());
			}
		});
		obj.Children.Add(slider);
		return obj;
	}

	private string OtherText(string key, string fallback)
	{
		Dictionary<string, JsonElement>? other = s.Other;
		if (other != null && other.TryGetValue(key, out var value) && value.ValueKind == JsonValueKind.String)
		{
			return value.GetString() ?? fallback;
		}
		return fallback;
	}

	private string JamQueueText()
	{
		string queue = OtherText("jamQueue", "");
		if (queue.Length == 0)
		{
			return L("Jam.QueueEmpty");
		}
		int index = -1;
		Dictionary<string, JsonElement>? other = s.Other;
		if (other != null && other.TryGetValue("jamQueueIndex", out var value) && value.ValueKind == JsonValueKind.Number)
		{
			value.TryGetInt32(out index);
		}
		string[] lines = queue.Split('\n');
		System.Text.StringBuilder sb = new System.Text.StringBuilder();
		for (int i = 0; i < lines.Length; i++)
		{
			if (i > 0)
			{
				sb.Append('\n');
			}
			sb.Append(i == index ? "› " : "  ").Append(lines[i]);
		}
		return sb.ToString();
	}

	private FrameworkElement ExcludedGroup()
	{
		TextBox field = new TextBox
		{
			PlaceholderText = L("Desktop.ExcludedPlaceholder"),
			FontSize = 12.0,
			FontFamily = Kit.Inter,
			BorderThickness = new Thickness(0.5),
			BorderBrush = look.PrimaryBrush(0.08),
			Background = look.PrimaryBrush(0.07),
			CornerRadius = new CornerRadius(8.0),
			Padding = new Thickness(10.0, 7.0, 10.0, 5.0),
			MinHeight = 32.0,
			Text = OtherText("excludedApps", "")
		};
		field.LostFocus += delegate
		{
			string value = field.Text.Trim();
			if (value != OtherText("excludedApps", ""))
			{
				Change(delegate(MeloraSettings x)
				{
					x.Other ??= new Dictionary<string, JsonElement>();
					x.Other["excludedApps"] = JsonSerializer.SerializeToElement(value);
				});
			}
		};
		binds.Add(delegate
		{
			if (field.FocusState == FocusState.Unfocused)
			{
				field.Text = OtherText("excludedApps", "");
			}
		});
		StackPanel inner = new StackPanel
		{
			Padding = new Thickness(12.0, 8.0, 12.0, 8.0)
		};
		inner.Children.Add(field);
		return Kit.Group(look, L("Desktop.ExcludedTitle"), L("Desktop.ExcludedDetail"), inner);
	}

	private FrameworkElement JamGroup()
	{
		TextBlock status = Kit.Text(OtherText("jamStatus", L("Jam.Off")), 11.0, Kit.Regular, look.Secondary, wrap: true);
		TextBlock membersText = Kit.Text("", 11.0, Kit.Regular, look.Secondary, wrap: true);
		TextBlock queueText = Kit.Text("", 11.0, Kit.Regular, look.Secondary, wrap: true);
		TextBox codeField = new TextBox
		{
			PlaceholderText = L("Jam.CodePlaceholder"),
			FontSize = 12.0,
			FontFamily = Kit.Inter,
			BorderThickness = new Thickness(0.5),
			BorderBrush = look.PrimaryBrush(0.08),
			Background = look.PrimaryBrush(0.07),
			CornerRadius = new CornerRadius(8.0),
			Padding = new Thickness(10.0, 7.0, 10.0, 5.0),
			MinHeight = 32.0,
			Width = 130.0
		};
		StackPanel hostRow = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			Spacing = 8.0
		};
		hostRow.Children.Add(Kit.Button(look, L("Jam.HostBtn"), delegate
		{
			Command("jam.host");
		}));
		hostRow.Children.Add(ShownWhen(Kit.Button(look, L("Jam.LeaveBtn"), delegate
		{
			Command("jam.leave");
		}), () => OtherText("jamRole", "").Length > 0));
		hostRow.Children.Add(ShownWhen(Kit.Button(look, L("Jam.SuggestBtn"), delegate
		{
			Command("jam.vote");
		}), () => OtherText("jamRole", "") == "follower"));
		StackPanel joinRow = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			Spacing = 8.0
		};
		joinRow.Children.Add(codeField);
		joinRow.Children.Add(Kit.Button(look, L("Jam.JoinBtn"), delegate
		{
			Command("jam.join", null, codeField.Text.Trim().ToUpperInvariant());
		}));
		StackPanel queueRow = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			Spacing = 8.0
		};
		queueRow.Children.Add(Kit.Button(look, L("Jam.AddCurrent"), delegate
		{
			Command("jam.queue.add");
		}));
		queueRow.Children.Add(Kit.Button(look, L("Jam.NextBtn"), delegate
		{
			Command("jam.queue.next");
		}));
		StackPanel playerRow = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			Spacing = 8.0
		};
		playerRow.Children.Add(Kit.Button(look, L("Jam.OpenPlayer"), delegate
		{
			App.Current_.OpenJamPlayer();
		}));
		binds.Add(delegate
		{
			status.Text = OtherText("jamStatus", L("Jam.Off"));
			string members = OtherText("jamMembers", "");
			membersText.Text = members;
			membersText.Visibility = (members.Length > 0) ? Visibility.Visible : Visibility.Collapsed;
			queueText.Text = JamQueueText();
			queueRow.Visibility = (OtherText("jamRole", "") == "leader") ? Visibility.Visible : Visibility.Collapsed;
		});
		StackPanel inner = new StackPanel
		{
			Spacing = 10.0,
			Padding = new Thickness(12.0, 8.0, 12.0, 8.0)
		};
		inner.Children.Add(status);
		inner.Children.Add(membersText);
		inner.Children.Add(hostRow);
		inner.Children.Add(joinRow);
		inner.Children.Add(playerRow);
		inner.Children.Add(ShownWhen(queueRow, () => OtherText("jamRole", "") == "leader"));
		inner.Children.Add(queueText);
		return Kit.Group(look, L("Jam.Title"), L("Jam.Caption"), inner);
	}

	// Moves every lyric surface by the same lead, in seconds: the platform's
	// clock can run ahead or behind, so the words meet the beat anyway.
	// Added by kausik.
	private FrameworkElement LyricsFixGroup()
	{
		TextBlock status = Kit.Text("", 11.0, Kit.Regular, look.Secondary, wrap: true);
		StackPanel rows = new StackPanel
		{
			Spacing = 6.0
		};
		TextBlock[] rowTexts = new TextBlock[8];
		StackPanel[] rowPanels = new StackPanel[8];
		for (int i = 0; i < 8; i++)
		{
			TextBlock rowText = Kit.Text("", 12.0, Kit.Regular, look.Label, wrap: true);
			StackPanel rowPanel = new StackPanel
			{
				Children = { (UIElement)rowText },
				Visibility = Visibility.Collapsed
			};
			int captured = i;
			Kit.Tap(rowPanel, delegate
			{
				Command("lyrics.fix.pick", (double)captured);
			});
			rowTexts[i] = rowText;
			rowPanels[i] = rowPanel;
			rows.Children.Add(rowPanel);
		}
		StackPanel inner = new StackPanel
		{
			Spacing = 10.0,
			Padding = new Thickness(12.0, 8.0, 12.0, 8.0)
		};
		// The switch row carries its own 12-point inset, so it sits outside the
		// padded stack below - padding it again put its icon 24 points in while
		// every other row in the app sits at 12.
		StackPanel outer = new StackPanel();
		outer.Children.Add(SwitchRow(LyricsText("Translate"), LyricsText("TranslateDetail"), "globe", () => s.TranslateLyrics, delegate(bool v)
		{
			s.Other ??= new Dictionary<string, JsonElement>();
			s.Other["translateLyrics"] = JsonSerializer.SerializeToElement(v);
		}));
		outer.Children.Add(Kit.Divider(look));
		outer.Children.Add(inner);
		inner.Children.Add(ShownWhen(Kit.Button(look, L("LyricsFix.SearchBtn"), delegate
		{
			Command("lyrics.fix.search");
		}), () => track != null));
		inner.Children.Add(status);
		inner.Children.Add(rows);
		inner.Children.Add(ShownWhen(Kit.Button(look, L("LyricsFix.ClearBtn"), delegate
		{
			Command("lyrics.fix.clear");
		}), () => track != null && LyricsPins.Has(s, track.Track.Title, track.Track.Artist)));
		binds.Add(delegate
		{
			string state = OtherText("lyricFixState", "");
			string forKey = OtherText("lyricFixFor", "");
			string currentKey = (track != null) ? LyricsFeed.KeyOf(track.Track) : "";
			bool applies = forKey.Length > 0 && forKey == currentKey;
			status.Text = !applies ? "" : (state switch
			{
				"searching" => L("LyricsFix.Searching"),
				"none" => L("LyricsFix.None"),
				"picked" => L("LyricsFix.Picked"),
				"error" => L("LyricsFix.Error"),
				_ => ""
			});
			string[] lines = applies ? OtherText("lyricFixResults", "").Split('\n') : Array.Empty<string>();
			for (int i = 0; i < 8; i++)
			{
				bool has = i < lines.Length && lines[i].Length > 0;
				rowPanels[i].Visibility = has ? Visibility.Visible : Visibility.Collapsed;
				if (has)
				{
					string[] parts = lines[i].Split('|');
					string title = (parts.Length > 0) ? parts[0] : "";
					string artist = (parts.Length > 1) ? parts[1] : "";
					string album = (parts.Length > 2) ? parts[2] : "";
					string durText = "";
					if (parts.Length > 3 && int.TryParse(parts[3], out int secs) && secs > 0)
					{
						durText = " · " + TimeSpan.FromSeconds(secs).ToString(@"m\:ss");
					}
					string synced = (parts.Length > 4 && parts[4] == "1") ? " · synced" : "";
					rowTexts[i].Text = title + " — " + artist + (album.Length > 0 ? " · " + album : "") + durText + synced;
				}
			}
		});
		return Kit.Group(look, L("LyricsFix.Title"), L("LyricsFix.Caption"), outer);
	}

	private StackPanel SyncSlider()
	{
		double min = MeloraSettings.LyricsSyncMin;
		double max = MeloraSettings.LyricsSyncMax;
		StackPanel obj = new StackPanel
		{
			Spacing = 4.0,
			Padding = new Thickness(12.0, 9.0, 12.0, 9.0)
		};
		Grid grid = new Grid
		{
			ColumnDefinitions = 
			{
				new ColumnDefinition
				{
					Width = GridLength.Auto
				},
				new ColumnDefinition()
			},
			Children = { (UIElement)Kit.Text(LyricsText("Sync"), 12.5, Kit.Regular, look.Label) }
		};
		double shownSync = LyricsOffset.For(s, track?.Track.Title, track?.Track.Artist);
		TextBlock value = Kit.Text(SyncText(shownSync), 10.5, Kit.Regular, look.Secondary);
		value.HorizontalAlignment = HorizontalAlignment.Right;
		value.VerticalAlignment = VerticalAlignment.Bottom;
		value.Margin = new Thickness(6.0, 0.0, 0.0, 0.0);
		Grid.SetColumn(value, 1);
		grid.Children.Add(value);
		obj.Children.Add(grid);
		MacSlider slider = new MacSlider(look, double.NaN, (Math.Clamp(shownSync, min, max) - min) / (max - min));
		slider.Changed += delegate(double v)
		{
			double seconds = Math.Round(min + v * (max - min), 2);
			value.Text = SyncText(seconds);
			Change(delegate(MeloraSettings x)
			{
				x.LyricsSync = seconds;
			});
		};
		binds.Add(delegate
		{
			double effective = LyricsOffset.For(s, track?.Track.Title, track?.Track.Artist);
			double unit = (Math.Clamp(effective, min, max) - min) / (max - min);
			if (Math.Abs(slider.Value - unit) > 0.002)
			{
				slider.Set(unit);
			}
			value.Text = SyncText(effective) + (LyricsOffset.Has(s, track?.Track.Title, track?.Track.Artist) ? " · this song" : "");
		});
		obj.Children.Add(slider);
		return obj;
	}

	private static string SyncText(double seconds)
	{
		return ((seconds >= 0.0) ? "+" : "") + seconds.ToString("0.00", CultureInfo.InvariantCulture) + " s";
	}

	// Everything a bug report needs, on the clipboard in one tap: version,
	// build, the shape of the settings, what's playing, and the log tail.
	private void CopyDiagnostics()
	{
		try
		{
			System.Text.StringBuilder sb = new System.Text.StringBuilder();
			sb.AppendLine("Melora " + (App.State.Update?.Current ?? "?"));
			sb.AppendLine("Windows " + Environment.OSVersion.Version);
			sb.AppendLine($"Performance: {s.Performance}  Desktop: {s.DesktopStyle}  Lyrics: {s.LyricsStyle}/{s.LyricsBackdrop}  Sync: {s.LyricsSync:0.00}s");
			TrackState? now = track;
			sb.AppendLine(now != null ? $"Now: {now.Track.Title} - {now.Track.Artist} ({now.Track.App}) playing={now.Track.Playing}" : "Now: nothing");
			sb.AppendLine("--- log (tail) ---");
			string log = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Melora.Data", "logs", "Melora.log");
			if (System.IO.File.Exists(log))
			{
				string[] lines = System.IO.File.ReadAllLines(log);
				int skip = Math.Max(0, lines.Length - 80);
				for (int i = skip; i < lines.Length; i++)
				{
					sb.AppendLine(lines[i]);
				}
			}
			DataPackage package = new DataPackage();
			package.SetText(sb.ToString());
			Clipboard.SetContent(package);
		}
		catch (Exception)
		{
		}
	}

	private StackPanel AboutHeader()
	{
		StackPanel obj = new StackPanel
		{
			Spacing = 5.0,
			HorizontalAlignment = HorizontalAlignment.Center,
			Margin = new Thickness(0.0, 2.0, 0.0, 4.0)
		};
		aboutRecord = new Border
		{
			Width = 66.0,
			Height = 66.0
		};
		Grid item = new Grid
		{
			Width = 66.0,
			Height = 66.0,
			Margin = new Thickness(0.0, 0.0, 0.0, 5.0),
			HorizontalAlignment = HorizontalAlignment.Center,
			Children = 
			{
				(UIElement)Art.CoverShadow(66.0, 33.0, 8.0),
				(UIElement)aboutRecord
			}
		};
		ShowAboutRecord();
		obj.Children.Add(item);
		TextBlock textBlock = Kit.Text(Strings.Get("App.Name"), 18.0, Kit.Bold, look.Label);
		textBlock.CharacterSpacing = -20;
		textBlock.HorizontalAlignment = HorizontalAlignment.Center;
		obj.Children.Add(textBlock);
		TextBlock words = Kit.Text("", 12.0, Kit.Regular, look.Secondary);
		words.HorizontalAlignment = HorizontalAlignment.Center;
		obj.Children.Add(words);
		binds.Add(delegate
		{
			words.Text = Strings.Format("Mini.About.Version", App.State.Update?.Current ?? "1.0.0");
		});
		return obj;
	}

	private void ShowAboutRecord()
	{
		if (!(aboutRecord == null))
		{
			aboutRecord.Child = Art.Mark(66.0);
		}
	}

	private Border PageSwitch(string title, string detail, string sf, Func<bool> get, Action<bool> set)
	{
		Grid grid = new Grid
		{
			ColumnSpacing = 11.0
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
		Border icon = Kit.LitIcon(look, sf, 34.0, 15.0, 9.0, get());
		grid.Children.Add(icon);
		StackPanel stackPanel = new StackPanel
		{
			Spacing = 1.0,
			VerticalAlignment = VerticalAlignment.Center,
			Margin = new Thickness(0.0, 0.0, 6.0, 0.0)
		};
		stackPanel.Children.Add(Kit.Text(title, 13.0, Kit.Semibold, look.Label));
		stackPanel.Children.Add(Kit.Text(detail, 11.0, Kit.Regular, look.Secondary, wrap: true));
		Grid.SetColumn(stackPanel, 1);
		grid.Children.Add(stackPanel);
		MacSwitch toggle = new MacSwitch(look, get())
		{
			VerticalAlignment = VerticalAlignment.Center
		};
		toggle.Toggled += delegate(bool on)
		{
			Change(delegate
			{
				set(on);
			});
		};
		Grid.SetColumn(toggle, 2);
		grid.Children.Add(toggle);
		Border card = Kit.Card(look, grid, new Thickness(11.0), get());
		binds.Add(delegate
		{
			bool flag = get();
			Kit.SetLit(look, icon, flag, 0.15);
			Kit.SetTint(look, card, flag, 0.15);
			toggle.Set(flag, animate: true);
		});
		return card;
	}

	private Grid SwitchRow(string title, string? detail, string sf, Func<bool> get, Action<bool> set, Func<string?>? liveDetail = null, bool command = false)
	{
		MacSwitch toggle = new MacSwitch(look, get(), mini: true);
		toggle.Toggled += delegate(bool on)
		{
			if (command)
			{
				set(on);
			}
			else
			{
				Change(delegate
				{
					set(on);
				});
			}
		};
		TextBlock detailText;
		Grid result = Kit.Row(look, title, detail, sf, toggle, out detailText);
		binds.Add(delegate
		{
			toggle.Set(get(), animate: true);
			if (liveDetail != null)
			{
				detailText.Text = liveDetail() ?? "";
			}
		});
		return result;
	}

	private Grid PickRow(string title, Func<string?>? detail, string sf, double width, Func<int> get, Action<int> set, params string[] names)
	{
		Segmented pick = new Segmented(look, width, get(), names);
		pick.Changed += delegate(int i)
		{
			Change(delegate
			{
				set(i);
			});
		};
		TextBlock detailText;
		Grid result = Kit.Row(look, title, detail?.Invoke(), sf, pick, out detailText);
		binds.Add(delegate
		{
			if (pick.Picked != get())
			{
				pick.Set(get());
			}
			if (detail != null)
			{
				string text = detail();
				detailText.Text = text ?? "";
				detailText.Visibility = (string.IsNullOrEmpty(text) ? Visibility.Collapsed : Visibility.Visible);
			}
		});
		return result;
	}

	private StackPanel ChoiceRow(string title, string sf, Func<int> get, Action<int> set, params (string Label, string? Hint)[] choices)
	{
		ChoiceTiles tiles = new ChoiceTiles(look, get(), choices)
		{
			Margin = new Thickness(12.0, 2.0, 12.0, 12.0)
		};
		tiles.Changed += delegate(int i)
		{
			Change(delegate
			{
				set(i);
			});
		};
		binds.Add(delegate
		{
			tiles.Set(get());
		});
		return new StackPanel
		{
			Children = 
			{
				(UIElement)Kit.Row(look, title, null, sf, null),
				(UIElement)tiles
			}
		};
	}

	private StackPanel SliderRow(string title, string sf, Func<double> at, Func<string> value, Action<double> moved, string low, string high)
	{
		TextBlock amount = Kit.Text(value(), 12.5, Kit.Semibold, look.Label);
		Typography.SetNumeralAlignment(amount, FontNumeralAlignment.Tabular);
		MacSlider slider = new MacSlider(look, double.NaN, at())
		{
			Margin = new Thickness(12.0, 0.0, 12.0, 0.0)
		};
		slider.Changed += moved;
		Grid grid = new Grid
		{
			Margin = new Thickness(12.0, 3.0, 12.0, 11.0)
		};
		grid.Children.Add(Kit.Text(low, 10.5, Kit.Regular, look.Secondary));
		TextBlock textBlock = Kit.Text(high, 10.5, Kit.Regular, look.Secondary);
		textBlock.HorizontalAlignment = HorizontalAlignment.Right;
		grid.Children.Add(textBlock);
		binds.Add(delegate
		{
			amount.Text = value();
			if (!slider.Dragging && Math.Abs(slider.Value - at()) > 0.002)
			{
				slider.Set(at());
			}
		});
		return new StackPanel
		{
			Children = 
			{
				(UIElement)Kit.Row(look, title, null, sf, amount),
				(UIElement)slider,
				(UIElement)grid
			}
		};
	}

	private Border ControlTile(string title, Func<string> detail, string sf, Func<bool> get, Action<bool> set)
	{
		Grid grid = new Grid
		{
			ColumnSpacing = 9.0
		};
		grid.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = GridLength.Auto
		});
		grid.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = new GridLength(1.0, GridUnitType.Star)
		});
		Border icon = Kit.LitIcon(look, sf, 30.0, 13.0, 15.0, get());
		grid.Children.Add(icon);
		StackPanel stackPanel = new StackPanel
		{
			VerticalAlignment = VerticalAlignment.Center
		};
		stackPanel.Children.Add(Kit.Text(title, 12.0, Kit.Semibold, look.Label));
		TextBlock detailText = Kit.Text(detail(), 10.5, Kit.Regular, look.Secondary);
		stackPanel.Children.Add(detailText);
		Grid.SetColumn(stackPanel, 1);
		grid.Children.Add(stackPanel);
		Border card = Kit.Card(look, grid, new Thickness(9.0), get());
		Kit.Tap(card, delegate
		{
			Change(delegate
			{
				set(!get());
			});
			TourSaw("tile");
		});
		binds.Add(delegate
		{
			bool flag = get();
			Kit.SetLit(look, icon, flag, 0.18);
			Kit.SetTint(look, card, flag, 0.18);
			detailText.Text = detail();
		});
		return card;
	}

	private T ShownWhen<T>(T e, Func<bool> when) where T : UIElement
	{
		e.Visibility = ((!when()) ? Visibility.Collapsed : Visibility.Visible);
		binds.Add(delegate
		{
			bool flag = when();
			if (flag != (e.Visibility == Visibility.Visible))
			{
				e.Visibility = ((!flag) ? Visibility.Collapsed : Visibility.Visible);
				if (flag)
				{
					e.Opacity = 0.0;
					Kit.Fade(e, 1.0);
				}
			}
		});
		return e;
	}

	private StackPanel HomePage()
	{
		StackPanel obj = new StackPanel
		{
			Spacing = 10.0
		};
		homeCard = new Border
		{
			Child = NowPlayingCard()
		};
		spots["nowPlaying"] = homeCard;
		obj.Children.Add(homeCard);
		obj.Children.Add(JamGroup());
		Grid tiles = new Grid
		{
			ColumnSpacing = 8.0,
			RowSpacing = 8.0
		};
		tiles.ColumnDefinitions.Add(new ColumnDefinition());
		tiles.ColumnDefinitions.Add(new ColumnDefinition());
		tiles.RowDefinitions.Add(new RowDefinition());
		tiles.RowDefinitions.Add(new RowDefinition());
		Put(ControlTile(L("Tile.LockScreen"), () => L("Tile.LockScreenDetail"), "lock.fill", () => s.LockScreen, delegate(bool v)
		{
			s.LockScreen = v;
		}), 0, 0);
		Put(ControlTile(L("Tile.BeatGlow"), () => L("Tile.BeatGlowDetail"), "waveform", () => s.BeatGlow, delegate(bool v)
		{
			s.BeatGlow = v;
		}), 0, 1);
		Put(ControlTile(L("Tile.Island"), () => (!s.IslandBig) ? L("Compact") : L("Big"), "capsule.fill", () => s.Island, delegate(bool v)
		{
			s.Island = v;
		}), 1, 0);
		Put(ControlTile(L("Tile.Desktop"), () => L("DesktopStyle." + s.DesktopStyle), "opticaldisc.fill", () => s.DesktopTurntable, delegate(bool v)
		{
			s.DesktopTurntable = v;
		}), 1, 1);
		spots["tiles"] = tiles;
		obj.Children.Add(tiles);
		obj.Children.Add(ShownWhen(DeafHint(), () => s.BeatGlow && App.State.GlowDeaf == true));
		return obj;
		void Put(UIElement e, int r, int c)
		{
			Grid.SetRow((FrameworkElement)e, r);
			Grid.SetColumn((FrameworkElement)e, c);
			tiles.Children.Add(e);
		}
	}

	private UIElement NowPlayingCard()
	{
		if (track != null)
		{
			return SongCard(track);
		}
		playerControls = null;
		return IdleCard();
	}

	private Border IdleCard()
	{
		StackPanel stackPanel = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			Spacing = 12.0
		};
		stackPanel.Children.Add(new Border
		{
			Width = 42.0,
			Height = 42.0,
			CornerRadius = new CornerRadius(10.0),
			Background = look.PrimaryBrush(0.08),
			Child = Kit.Icon("music.note", 17.0, look.Secondary)
		});
		StackPanel stackPanel2 = new StackPanel
		{
			Spacing = 2.0,
			VerticalAlignment = VerticalAlignment.Center
		};
		stackPanel2.Children.Add(Kit.Text(L("NotPlaying"), 13.5, Kit.Semibold, look.Label));
		stackPanel2.Children.Add(Kit.Text(L("PlaySomething"), 11.5, Kit.Regular, look.Secondary));
		stackPanel.Children.Add(stackPanel2);
		return Kit.Card(look, stackPanel, new Thickness(10.0));
	}

	private Border SongCard(TrackState t)
	{
		bool playing = t.Track.Playing;
		StackPanel stackPanel = new StackPanel
		{
			Spacing = 10.0
		};
		Grid grid = new Grid
		{
			ColumnSpacing = 12.0
		};
		grid.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = new GridLength(104.0)
		});
		grid.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = new GridLength(1.0, GridUnitType.Star)
		});
		Grid grid2 = new Grid
		{
			Width = 104.0,
			Height = 68.0
		};
		Grid grid3 = Art.Vinyl(art, 62.0, playing);
		grid3.HorizontalAlignment = HorizontalAlignment.Left;
		TranslateTransform translateTransform = new TranslateTransform();
		Grid grid4 = new Grid
		{
			HorizontalAlignment = HorizontalAlignment.Left,
			VerticalAlignment = VerticalAlignment.Center,
			RenderTransform = translateTransform
		};
		grid4.Children.Add(grid3);
		grid2.Children.Add(grid4);
		grid2.Children.Add(Art.CoverShadow(68.0, 10.0));
		Border border = Art.Cover(look, art, 68.0, 10.0);
		border.HorizontalAlignment = HorizontalAlignment.Left;
		grid2.Children.Add(border);
		double num = (playing ? 38.0 : 24.0);
		if (double.IsNaN(vinylOut) || vinylOut == num)
		{
			translateTransform.X = num;
		}
		else
		{
			Slide(translateTransform, vinylOut, num);
		}
		vinylOut = num;
		grid.Children.Add(grid2);
		StackPanel stackPanel2 = new StackPanel
		{
			Spacing = 2.0,
			VerticalAlignment = VerticalAlignment.Center
		};
		stackPanel2.Children.Add(Kit.Text(t.Track.Title, 14.5, Kit.Semibold, look.Label));
		stackPanel2.Children.Add(Kit.Text(t.Track.Artist, 12.0, Kit.Regular, look.Secondary));
		Grid.SetColumn(stackPanel2, 1);
		grid.Children.Add(stackPanel2);
		stackPanel.Children.Add(grid);
		stackPanel.Children.Add(Progress(t));
		stackPanel.Children.Add(PlayerControls(t));
		return Kit.Card(look, stackPanel, new Thickness(12.0));
	}

	private StackPanel PlayerControls(TrackState t)
	{
		bool video = t.Track.Video;
		string sf = (video ? "gobackward.15" : "backward.fill");
		string sf2 = (t.Track.Playing ? "pause.fill" : "play.fill");
		string sf3 = (video ? "goforward.15" : "forward.fill");
		if (playerControls == null || backButton == null || playButton == null || onButton == null)
		{
			backButton = new PlayerButton(look, sf, 17.0, delegate
			{
				Command("previous");
			});
			playButton = new PlayerButton(look, sf2, 25.0, delegate
			{
				Command("playpause");
			});
			onButton = new PlayerButton(look, sf3, 17.0, delegate
			{
				Command("next");
			});
			playerControls = new StackPanel
			{
				Orientation = Orientation.Horizontal,
				Spacing = 38.0,
				HorizontalAlignment = HorizontalAlignment.Center
			};
			playerControls.Children.Add(backButton.View);
			playerControls.Children.Add(playButton.View);
			playerControls.Children.Add(onButton.View);
		}
		else
		{
			if (playerControls.Parent is Panel panel)
			{
				panel.Children.Remove(playerControls);
			}
			backButton.Show(sf);
			playButton.Show(sf2);
			onButton.Show(sf3);
		}
		bool flag = !t.Track.Controls;
		playerControls.Opacity = (flag ? 0.35 : 1.0);
		playerControls.IsHitTestVisible = !flag;
		return playerControls;
	}

	internal void PoseSkip()
	{
		onButton?.Bounce();
	}

	private static void Slide(TranslateTransform shift, double from, double to)
	{
		DoubleAnimationUsingKeyFrames doubleAnimationUsingKeyFrames = new DoubleAnimationUsingKeyFrames();
		double y = from - to;
		double num = Math.Min(VinylSpring.SettleTime(y, 0.0), 1.5);
		for (double num2 = 0.0; num2 <= num; num2 += 1.0 / 60.0)
		{
			doubleAnimationUsingKeyFrames.KeyFrames.Add(new LinearDoubleKeyFrame
			{
				KeyTime = TimeSpan.FromSeconds(num2),
				Value = to + VinylSpring.At(num2, y, 0.0).Offset
			});
		}
		doubleAnimationUsingKeyFrames.KeyFrames.Add(new LinearDoubleKeyFrame
		{
			KeyTime = TimeSpan.FromSeconds(num + 1.0 / 60.0),
			Value = to
		});
		Storyboard.SetTarget(doubleAnimationUsingKeyFrames, shift);
		Storyboard.SetTargetProperty(doubleAnimationUsingKeyFrames, "X");
		Storyboard storyboard = new Storyboard();
		storyboard.Children.Add(doubleAnimationUsingKeyFrames);
		storyboard.Begin();
	}

	private StackPanel Progress(TrackState t)
	{
		StackPanel obj = new StackPanel
		{
			Spacing = 4.0
		};
		Grid bar = new Grid
		{
			Height = 14.0,
			Margin = new Thickness(0.0, -5.0, 0.0, -5.0),
			Background = new SolidColorBrush(Colors.Transparent)
		};
		Border line = new Border
		{
			Height = 4.0,
			CornerRadius = new CornerRadius(2.0),
			VerticalAlignment = VerticalAlignment.Center,
			Background = look.PrimaryBrush(0.14)
		};
		Border fill = new Border
		{
			Height = 4.0,
			CornerRadius = new CornerRadius(2.0),
			HorizontalAlignment = HorizontalAlignment.Left,
			VerticalAlignment = VerticalAlignment.Center,
			Background = (look.Dark ? Look.Brush(tint) : look.PrimaryBrush(0.65))
		};
		bar.Children.Add(line);
		bar.Children.Add(fill);
		obj.Children.Add(bar);
		Grid grid = new Grid
		{
			IsHitTestVisible = false
		};
		TextBlock gone = Clock(look);
		TextBlock left = Clock(look);
		left.HorizontalAlignment = HorizontalAlignment.Right;
		grid.Children.Add(gone);
		grid.Children.Add(left);
		obj.Children.Add(grid);
		double? scrub = null;
		bar.PointerPressed += delegate(object _, PointerRoutedEventArgs e)
		{
			if ((track ?? t).Track.Controls && !(bar.ActualWidth <= 0.0) && bar.CapturePointer(e.Pointer))
			{
				scrub = Spot(e);
				Held(held: true);
				Show();
				e.Handled = true;
			}
		};
		bar.PointerMoved += delegate(object _, PointerRoutedEventArgs e)
		{
			if (scrub.HasValue)
			{
				scrub = Spot(e);
				Show();
			}
		};
		bar.PointerReleased += delegate(object _, PointerRoutedEventArgs e)
		{
			if (scrub.HasValue)
			{
				double num = Spot(e) * Math.Max((track ?? t).Track.Duration, 1.0);
				scrub = null;
				bar.ReleasePointerCaptures();
				if (track != null)
				{
					track = track with
					{
						Position = num,
						AtUnixMs = DateTimeOffset.Now.ToUnixTimeMilliseconds()
					};
				}
				Command("seek", num);
				Held(held: false);
				Show();
				e.Handled = true;
			}
		};
		bar.PointerCaptureLost += delegate
		{
			if (scrub.HasValue)
			{
				scrub = null;
				Held(held: false);
				Show();
			}
		};
		tick = Show;
		bar.SizeChanged += delegate
		{
			Show();
		};
		Show();
		return obj;
		void Held(bool held)
		{
			Border[] array = new Border[2] { line, fill };
			foreach (Border target in array)
			{
				DoubleAnimation doubleAnimation = new DoubleAnimation
				{
					To = (held ? 6 : 4),
					Duration = TimeSpan.FromSeconds(0.15),
					EnableDependentAnimation = true,
					EasingFunction = new QuadraticEase
					{
						EasingMode = EasingMode.EaseOut
					}
				};
				Storyboard.SetTarget(doubleAnimation, target);
				Storyboard.SetTargetProperty(doubleAnimation, "Height");
				Storyboard storyboard = new Storyboard();
				storyboard.Children.Add(doubleAnimation);
				storyboard.Begin();
			}
			TextBlock textBlock = gone;
			Brush foreground = (left.Foreground = (held ? look.Label : look.Secondary));
			textBlock.Foreground = foreground;
		}
		void Show()
		{
			TrackState trackState = track ?? t;
			double num = Math.Max(trackState.Track.Duration, 1.0);
			double value = trackState.Position + (trackState.Track.Playing ? ((double)(DateTimeOffset.Now.ToUnixTimeMilliseconds() - trackState.AtUnixMs) / 1000.0) : 0.0);
			double num2;
			if (scrub.HasValue)
			{
				double valueOrDefault = scrub.GetValueOrDefault();
				num2 = valueOrDefault * num;
			}
			else
			{
				num2 = Math.Clamp(value, 0.0, num);
			}
			double num3 = num2;
			fill.Width = Math.Max((!scrub.HasValue) ? 4 : 6, bar.ActualWidth * num3 / num);
			gone.Text = Formats(num3);
			left.Text = "−" + Formats(num - num3);
		}
		double Spot(PointerRoutedEventArgs e)
		{
			if (!(bar.ActualWidth > 0.0))
			{
				return 0.0;
			}
			return Math.Clamp(e.GetCurrentPoint(bar).Position.X / bar.ActualWidth, 0.0, 1.0);
		}
	}

	private static TextBlock Clock(Look look)
	{
		TextBlock textBlock = Kit.Text("", 10.0, Kit.Medium, look.Secondary);
		Typography.SetNumeralAlignment(textBlock, FontNumeralAlignment.Tabular);
		return textBlock;
	}

	private static string Formats(double seconds)
	{
		int num = (int)Math.Floor(seconds);
		return $"{num / 60}:{num % 60:00}";
	}

	private StackPanel IslandPage()
	{
		StackPanel stackPanel = new StackPanel
		{
			Spacing = 14.0
		};
		stackPanel.Children.Add(PageSwitch(L("Island.Switch"), L("Island.SwitchDetail"), "capsule.fill", () => s.Island, delegate(bool v)
		{
			s.Island = v;
		}));
		StackPanel rest = new StackPanel
		{
			Spacing = 14.0
		};
		rest.Children.Add(Kit.Group(look, L("Island.Style"), null, ChoiceRow(L("Island.Size"), "rectangle.topthird.inset.filled", () => s.IslandBig ? 1 : 0, delegate(int i)
		{
			s.IslandBig = i == 1;
		}, (L("Compact"), L("Island.SizeCompact")), (L("Big"), L("Island.SizeBig"))), ShownWhen(Kit.Divider(look), () => !s.IslandBig), ShownWhen(ScaleRow(), () => !s.IslandBig)));
		UIElementCollection children = rest.Children;
		Look obj = look;
		string title = L("Island.GlassGroup");
		UIElement[] array = new UIElement[3];
		FrameworkElement frameworkElement = (spots["look"] = ChoiceRow(L("Island.Look"), "drop.fill", () => (s.IslandLook == "glass") ? 1 : 0, delegate(int i)
		{
			s.IslandLook = ((i == 1) ? "glass" : "black");
			After(0.05, delegate
			{
				PreviewIsland();
				TourSaw("look");
			});
		}, (L("Look.Black"), L("Island.LookBlack")), (L("Look.Glass"), L("Island.LookGlass"))));
		array[0] = frameworkElement;
		array[1] = ShownWhen(Kit.Divider(look), () => s.IslandLook == "glass");
		array[2] = ShownWhen(GlassRow(), () => s.IslandLook == "glass");
		children.Add(Kit.Group(obj, title, null, array));
		Grid grid = new Grid
		{
			ColumnSpacing = 8.0,
			Padding = new Thickness(12.0)
		};
		grid.ColumnDefinitions.Add(new ColumnDefinition());
		grid.ColumnDefinitions.Add(new ColumnDefinition());
		StackPanel item = ShapeChoice("classic");
		StackPanel stackPanel2 = ShapeChoice("floating");
		Grid.SetColumn(stackPanel2, 1);
		grid.Children.Add(item);
		grid.Children.Add(stackPanel2);
		UIElementCollection children2 = rest.Children;
		frameworkElement = (spots["shape"] = Kit.Group(look, L("Island.Shape"), null, grid));
		children2.Add(frameworkElement);
		UIElementCollection children3 = rest.Children;
		frameworkElement = (spots["islandPages"] = Kit.Group(look, L("Island.Pages"), L("Island.PagesCaption"), SwitchRow(L("Island.Weather"), L("Island.WeatherDetail"), "cloud.sun.fill", () => s.Weather, delegate(bool v)
		{
			s.Weather = v;
		}), ShownWhen(Kit.Divider(look), () => s.Weather), ShownWhen(PlaceRow(), () => s.Weather), ShownWhen(Kit.Divider(look), () => s.Weather), ShownWhen(SwitchRow(L("Island.IdleWeather"), L("Island.IdleWeatherDetail"), "pause.fill", () => s.IdleWeather, delegate(bool v)
		{
			s.IdleWeather = v;
		}), () => s.Weather), Kit.Divider(look), SwitchRow(L("Island.Timer"), L("Island.TimerDetail"), "timer", () => s.TimerPage, delegate(bool v)
		{
			s.TimerPage = v;
		}), Kit.Divider(look), SwitchRow(L("Island.Notes"), L("Island.NotesDetail"), "note.text", () => s.NotesPage, delegate(bool v)
		{
			s.NotesPage = v;
		})));
		children3.Add(frameworkElement);
		rest.Children.Add(Kit.Group(look, L("Island.Videos"), L("Island.VideosCaption"), SwitchRow(L("Island.BrowserVideos"), L("Island.BrowserVideosDetail"), "play.rectangle.fill", () => s.BrowserVideos, delegate(bool v)
		{
			s.BrowserVideos = v;
		})));
		rest.Children.Add(Kit.Group(look, L("Island.Moments"), L("Island.MomentsCaption"), SwitchRow(L("Island.Levels"), L("Island.LevelsDetail"), "speaker.wave.2.fill", () => s.Levels, delegate(bool v)
		{
			s.Levels = v;
		}), Kit.Divider(look), SwitchRow(L("Island.Charging"), L("Island.ChargingDetail"), "bolt.fill", () => s.Charging, delegate(bool v)
		{
			s.Charging = v;
		})));
		UIElementCollection children4 = rest.Children;
		frameworkElement = (spots["islandScreen"] = Kit.Group(look, L("Island.Screen"), null, PickRow(L("Island.Monitor"), IslandPickedElsewhere, "display", 196.0, delegate
		{
			string islandMonitor = s.IslandMonitor;
			switch (islandMonitor)
			{
			default:
				if (islandMonitor.Length != 0)
				{
					break;
				}
				goto case "primary";
			case "cursor":
				return 1;
			case "primary":
				return 0;
			case null:
				break;
			}
			return -1;
		}, delegate(int i)
		{
			s.IslandMonitor = ((i == 1) ? "cursor" : "primary");
		}, L("Island.MonitorMain"), L("Island.MonitorMouse")), Kit.Divider(look), SwitchRow(L("Island.FullScreen"), L("Island.FullScreenDetail"), "arrow.up.left.and.arrow.down.right", () => s.HideInFullScreen, delegate(bool v)
		{
			s.HideInFullScreen = v;
		})));
		children4.Add(frameworkElement);
		binds.Add(delegate
		{
			rest.IsHitTestVisible = s.Island;
			rest.Opacity = (s.Island ? 1.0 : 0.45);
		});
		stackPanel.Children.Add(rest);
		return stackPanel;
	}

	private string? IslandPickedElsewhere()
	{
		string islandMonitor = s.IslandMonitor;
		bool flag;
		switch (islandMonitor)
		{
		default:
			if (islandMonitor.Length == 0)
			{
				goto case "cursor";
			}
			goto case null;
		case "cursor":
		case "primary":
			flag = true;
			break;
		case null:
			flag = false;
			break;
		}
		if (!flag)
		{
			return ChoiceTitle(s.IslandMonitor);
		}
		return null;
	}

	private Grid PlaceRow()
	{
		TextBox field = new TextBox
		{
			Text = City,
			MinWidth = 0.0,
			MinHeight = 0.0,
			Padding = new Thickness(0.0, 0.0, 2.0, 0.0),
			Margin = new Thickness(0.0, 2.0, 0.0, 0.0),
			VerticalAlignment = VerticalAlignment.Center,
			FontFamily = Kit.Inter,
			FontSize = 12.0,
			TextAlignment = TextAlignment.Right,
			BorderThickness = new Thickness(0.0),
			Background = new SolidColorBrush(Colors.Transparent),
			Foreground = look.Label,
			PlaceholderForeground = look.Tertiary,
			IsSpellCheckEnabled = false,
			IsTextPredictionEnabled = false,
			IsTextScaleFactorEnabled = false,
			UseSystemFocusVisuals = false
		};
		Plain(field, look.Tertiary);
		field.KeyDown += delegate(object _, KeyRoutedEventArgs e)
		{
			if (e.Key == VirtualKey.Enter)
			{
				e.Handled = true;
				Commit();
			}
		};
		field.LostFocus += delegate
		{
			Commit();
		};
		commitCity = Commit;
		field.Unloaded += delegate
		{
			if ((Delegate?)commitCity == (Delegate?)new Action(Commit))
			{
				commitCity = null;
			}
		};
		binds.Add(delegate
		{
			field.PlaceholderText = ((NoLocation && City.Length == 0) ? L("Island.PlaceType") : L("Island.PlaceHere"));
		});
		field.PlaceholderText = L("Island.PlaceHere");
		Grid cross = Kit.Tap(new Grid
		{
			Width = 14.0,
			Height = 14.0,
			Margin = new Thickness(4.0, 0.0, 0.0, 0.0),
			VerticalAlignment = VerticalAlignment.Center,
			Background = new SolidColorBrush(Colors.Transparent),
			Children = { (UIElement)Kit.Icon("xmark.circle.fill", 12.0, look.Tertiary) }
		}, delegate
		{
			field.Text = "";
			Commit();
		});
		ToolTipService.SetToolTip(cross, L("Island.PlaceClear"));
		Grid.SetColumn(cross, 1);
		field.TextChanged += delegate
		{
			ShowCross();
		};
		ShowCross();
		Grid grid = new Grid
		{
			Width = 150.0,
			VerticalAlignment = VerticalAlignment.Center
		};
		grid.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = new GridLength(1.0, GridUnitType.Star)
		});
		grid.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = GridLength.Auto
		});
		grid.Children.Add(field);
		grid.Children.Add(cross);
		return Kit.Row(look, L("Island.Place"), null, "location.fill", grid);
		void Commit()
		{
			string typed = field.Text.Trim();
			if (typed != City)
			{
				Change(delegate(MeloraSettings x)
				{
					x.WeatherCity = typed;
				});
			}
		}
		void ShowCross()
		{
			cross.Visibility = ((field.Text.Length <= 0) ? Visibility.Collapsed : Visibility.Visible);
		}
	}

	private void Plain(TextBox field, Brush hint)
	{
		field.PlaceholderForeground = hint;
		SolidColorBrush value = new SolidColorBrush(Colors.Transparent);
		string[] array = new string[6] { "TextControlBackground", "TextControlBackgroundPointerOver", "TextControlBackgroundFocused", "TextControlBorderBrush", "TextControlBorderBrushPointerOver", "TextControlBorderBrushFocused" };
		foreach (string key in array)
		{
			field.Resources[key] = value;
		}
		array = new string[3] { "TextControlForeground", "TextControlForegroundPointerOver", "TextControlForegroundFocused" };
		foreach (string key2 in array)
		{
			field.Resources[key2] = look.Label;
		}
		array = new string[3] { "TextControlPlaceholderForeground", "TextControlPlaceholderForegroundPointerOver", "TextControlPlaceholderForegroundFocused" };
		foreach (string key3 in array)
		{
			field.Resources[key3] = hint;
		}
		field.Resources["TextControlBorderThemeThickness"] = new Thickness(0.0);
		field.Resources["TextControlBorderThemeThicknessFocused"] = new Thickness(0.0);
		field.Loaded += delegate
		{
			HideWinUisCross();
		};
		field.SizeChanged += delegate
		{
			HideWinUisCross();
		};
		field.GotFocus += delegate
		{
			HideWinUisCross();
		};
		void HideWinUisCross()
		{
			if (Find(field, "DeleteButton") is FrameworkElement { IsHitTestVisible: not false } frameworkElement)
			{
				frameworkElement.MaxWidth = 0.0;
				frameworkElement.Opacity = 0.0;
				frameworkElement.IsHitTestVisible = false;
				if (frameworkElement is Control control)
				{
					control.IsTabStop = false;
				}
			}
		}
	}

	private static DependencyObject? Find(DependencyObject root, string name)
	{
		for (int i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
		{
			DependencyObject child = VisualTreeHelper.GetChild(root, i);
			if (child is FrameworkElement { Name: var name2 } && name2 == name)
			{
				return child;
			}
			DependencyObject dependencyObject = Find(child, name);
			if ((object)dependencyObject != null)
			{
				return dependencyObject;
			}
		}
		return null;
	}

	private StackPanel GlassRow()
	{
		return SliderRow(L("Island.Glass"), "drop.halffull", () => s.GlassTint, () => TintDetail, delegate(double v)
		{
			Change(delegate(MeloraSettings x)
			{
				x.GlassTint = Math.Round(v, 3);
			});
			PreviewIsland();
		}, L("Glass.ClearEnd"), L("Glass.DarkEnd"));
	}

	private StackPanel ScaleRow()
	{
		return SliderRow(L("Island.Scale"), "arrow.up.left.and.arrow.down.right", () => (s.IslandScaleClamped - 0.85) / 0.35, () => string.Format(L("Island.ScaleValue"), (int)Math.Round(s.IslandScaleClamped * 100.0)), delegate(double t)
		{
			Change(delegate(MeloraSettings x)
			{
				x.IslandScale = Math.Round(0.85 + t * 0.35, 3);
			});
			PreviewIsland();
		}, L("Island.ScaleSmaller"), L("Island.ScaleLarger"));
	}

	private StackPanel ShapeChoice(string shape)
	{
		StackPanel obj = new StackPanel
		{
			Spacing = 5.0
		};
		ShapePicture shapePicture = new ShapePicture(shape == "floating");
		Border item = new Border
		{
			Height = 70.0,
			CornerRadius = new CornerRadius(9.0),
			Child = shapePicture
		};
		long? wallpaperSeen = App.State.Wallpaper;
		binds.Add(delegate
		{
			if (App.State.Wallpaper != wallpaperSeen)
			{
				wallpaperSeen = App.State.Wallpaper;
				shapePicture.WallpaperChanged();
			}
		});
		Border edge = new Border
		{
			Height = 70.0,
			CornerRadius = new CornerRadius(9.0)
		};
		Grid item2 = new Grid
		{
			Children = 
			{
				(UIElement)item,
				(UIElement)edge
			}
		};
		obj.Children.Add(item2);
		TextBlock name = Kit.Text(L("Shape." + shape), 11.5, Kit.Regular, look.Label);
		obj.Children.Add(name);
		obj.Children.Add(Kit.Text(L("Shape." + shape + "About"), 10.0, Kit.Regular, look.Secondary, wrap: true));
		binds.Add(delegate
		{
			bool flag = s.IslandShape == shape;
			edge.BorderBrush = (flag ? Look.Brush(look.Accent) : look.PrimaryBrush(0.14));
			edge.BorderThickness = new Thickness(flag ? 2.0 : 0.5);
			name.FontWeight = (flag ? Kit.Semibold : Kit.Regular);
		});
		return Kit.Tap(obj, delegate
		{
			if (!(s.IslandShape == shape))
			{
				Change(delegate(MeloraSettings x)
				{
					x.IslandShape = shape;
				});
				After(0.2, PreviewIsland);
			}
		});
	}

	private void PreviewIsland()
	{
		((App)Application.Current).SendLatest("island.preview", new UiMessage
		{
			Type = "command",
			Name = "island.preview"
		});
	}

	private StackPanel GeneralPage()
	{
		StackPanel stackPanel = new StackPanel
		{
			Spacing = 14.0
		};
		stackPanel.Children.Add(AboutHeader());
		Grid grid = new Grid
		{
			ColumnSpacing = 8.0,
			Padding = new Thickness(12.0)
		};
		string[] array = new string[4] { "album", "black", "white", "glass" };
		for (int num = 0; num < array.Length; num++)
		{
			grid.ColumnDefinitions.Add(new ColumnDefinition());
			StackPanel stackPanel2 = ThemeChoice(array[num]);
			Grid.SetColumn(stackPanel2, num);
			grid.Children.Add(stackPanel2);
		}
		stackPanel.Children.Add(Kit.Group(look, L("General.Look"), L("General.LookCaption"), grid));
		stackPanel.Children.Add(Kit.Group(look, L("General.Startup"), null, SwitchRow(L("General.Login"), L("General.LoginDetail"), "power", () => App.State.Login == true, delegate(bool on)
		{
			Command("login", on ? 1 : 0);
		}, null, command: true)));
		stackPanel.Children.Add(ScreenSaverGroup());
		stackPanel.Children.Add(PerformanceGroup());
		stackPanel.Children.Add(Kit.Group(look, L("General.Motion"), null, SwitchRow(L("General.ReduceMotion"), L("General.ReduceMotionDetail"), "moon.fill", () => s.ReduceMotion, delegate(bool v)
		{
			s.Other ??= new Dictionary<string, JsonElement>();
			s.Other["reduceMotion"] = JsonSerializer.SerializeToElement(v);
		})));
		List<UIElement> list = new List<UIElement> { ShortcutRow() };
		if (CanHideSystemVolume)
		{
			list.Add(Kit.Divider(look));
			list.Add(SwitchRow(L("General.HideSystemVolume"), L("General.HideSystemVolumeDetail"), "speaker.slash.fill", () => s.HideSystemVolume, delegate(bool v)
			{
				s.HideSystemVolume = v;
			}));
		}
		UIElementCollection children = stackPanel.Children;
		FrameworkElement item2 = (spots["generalSound"] = Kit.Group(look, L("General.Sound"), null, list.ToArray()));
		children.Add(item2);
		stackPanel.Children.Add(Kit.Group(look, L("General.Help"), null, Kit.LinkRow(look, L("General.HowToUse"), L("General.HowToUseDetail"), "sparkles", delegate
		{
			Command("open", null, "welcome");
		}), Kit.Divider(look), Kit.LinkRow(look, L("General.CopyDiagnostics"), L("General.CopyDiagnosticsDetail"), "gearshape.fill", delegate
		{
			CopyDiagnostics();
		})));
		stackPanel.Children.Add(UpdateGroup());
		StackPanel stackPanel3 = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			Spacing = 6.0,
			HorizontalAlignment = HorizontalAlignment.Center,
			VerticalAlignment = VerticalAlignment.Center
		};
		stackPanel3.Children.Add(Kit.Icon("power", 12.0, look.Secondary));
		stackPanel3.Children.Add(Kit.Text(L("General.Quit"), 12.0, Kit.Medium, look.Secondary));
		Border e = Kit.Card(look, new Grid
		{
			Height = 32.0,
			Children = { (UIElement)stackPanel3 }
		}, new Thickness(0.0));
		stackPanel.Children.Add(Kit.Tap(e, delegate
		{
			Command("quit");
		}));
		return stackPanel;
	}

	private StackPanel UpdateGroup()
	{
		Func<UpdateState> u = () => App.State.Update ?? new UpdateState("idle", "1.0.0", null, 0L, 0L, null, null, AutoCheck: true);
		Border slot = new Border();
		TextBlock status;
		Grid grid = Kit.Row(look, string.Format(L("Updates.Melora"), u().Current), " ", "arrow.down.circle.fill", slot, out status);
		FrameworkElement check = Kit.Icon("checkmark.circle.fill", 9.5, Look.Brush(Look.Green));
		check.Margin = new Thickness(0.0, 0.0, 4.0, 0.0);
		Panel panel = grid.Children.OfType<Panel>().FirstOrDefault((Panel p) => p.Children.Contains(status));
		if ((object)panel != null)
		{
			int index = panel.Children.IndexOf(status);
			panel.Children.RemoveAt(index);
			Grid grid2 = new Grid();
			grid2.ColumnDefinitions.Add(new ColumnDefinition
			{
				Width = GridLength.Auto
			});
			grid2.ColumnDefinitions.Add(new ColumnDefinition
			{
				Width = new GridLength(1.0, GridUnitType.Star)
			});
			grid2.Children.Add(check);
			Grid.SetColumn(status, 1);
			grid2.Children.Add(status);
			panel.Children.Insert(index, grid2);
		}
		string shown = "";
		binds.Add(delegate
		{
			UpdateState updateState = u();
			string text = $"{updateState.Phase}|{updateState.Release?.Version}|{updateState.Received * 100 / Math.Max(1L, updateState.Total)}|{updateState.Problem}|{updateState.LastCheckedMs}";
			if (!(text == shown))
			{
				shown = text;
				status.Foreground = look.Secondary;
				status.FontWeight = Kit.Regular;
				FrameworkElement frameworkElement = check;
				string phase = updateState.Phase;
				bool flag = ((phase == "upToDate" || phase == "idle") ? true : false);
				frameworkElement.Visibility = ((!flag || !updateState.LastCheckedMs.HasValue) ? Visibility.Collapsed : Visibility.Visible);
				switch (updateState.Phase)
				{
				case "checking":
					status.Text = L("Updates.Checking");
					break;
				case "available":
					status.Text = string.Format(L("Updates.Ready"), updateState.Release?.Version);
					status.Foreground = Look.Brush(Look.Blue);
					status.FontWeight = Kit.Medium;
					break;
				case "downloading":
					status.Text = ((updateState.Total > 0) ? string.Format(L("Updates.Downloading"), updateState.Received * 100 / updateState.Total) : L("Updates.DownloadingPlain"));
					break;
				case "installing":
					status.Text = L("Updates.Installing");
					break;
				case "failed":
					status.Text = updateState.Problem ?? "";
					status.Foreground = Look.Brush(Look.Red);
					break;
				default:
				{
					TextBlock textBlock = status;
					long? lastCheckedMs = updateState.LastCheckedMs;
					string text2;
					if (lastCheckedMs.HasValue)
					{
						long valueOrDefault = lastCheckedMs.GetValueOrDefault();
						string format = L((updateState.Phase == "upToDate" && updateState.Problem != null) ? "Updates.NoFeed" : "Updates.Newest");
						DateTimeOffset dateTimeOffset = DateTimeOffset.FromUnixTimeMilliseconds(valueOrDefault).ToLocalTime();
						text2 = string.Format(format, (dateTimeOffset.Date == DateTime.Today) ? dateTimeOffset.ToString("t", CultureInfo.CurrentCulture) : dateTimeOffset.ToString(AbbreviatedDate, CultureInfo.CurrentCulture));
					}
					else
					{
						text2 = L("Updates.NotYet");
					}
					textBlock.Text = text2;
					break;
				}
				}
				switch (updateState.Phase)
				{
				case "checking":
				case "downloading":
				case "installing":
					flag = true;
					break;
				default:
					flag = false;
					break;
				}
				bool flag2 = flag;
				if (!flag2 || !(slot.Child is Grid grid3) || !(grid3.Tag is string text3) || !(text3 == "spinner"))
				{
					Border border = slot;
					phase = updateState.Phase;
					UIElement child = (((phase == "available" || phase == "failed") && updateState.Release != null) ? Kit.Button(look, L("Updates.Update"), delegate
					{
						Command("open", null, "update");
					}) : ((!flag2) ? ((FrameworkElement)Kit.Button(look, L("Updates.Check"), delegate
					{
						Command("update.check");
					})) : ((FrameworkElement)Spinner())));
					border.Child = child;
				}
			}
		});
		return Kit.Group(look, L("Updates.Title"), null, grid, Kit.Divider(look), SwitchRow(L("Updates.Auto"), L("Updates.AutoDetail"), "clock.arrow.circlepath", () => u().AutoCheck, delegate(bool on)
		{
			Command("update.auto", on ? 1 : 0);
		}, null, command: true), Kit.Divider(look), Kit.LinkRow(look, L("Updates.WhatsNew"), string.Format(L("Updates.WhatsNewDetail"), u().Current), "sparkles", delegate
		{
			Command("open", null, "whatsnew");
		}));
	}

	private Grid Spinner()
	{
		Grid grid = Kit.Spinner(!look.Dark);
		grid.Tag = "spinner";
		return grid;
	}

	private StackPanel ThemeChoice(string name)
	{
		StackPanel obj = new StackPanel
		{
			Spacing = 5.0
		};
		Grid grid = new Grid
		{
			Height = 58.0
		};
		grid.Children.Add(new Border
		{
			CornerRadius = new CornerRadius(9.0),
			Child = ThemePicture(name)
		});
		Border edge = new Border
		{
			CornerRadius = new CornerRadius(9.0)
		};
		grid.Children.Add(edge);
		obj.Children.Add(grid);
		TextBlock label = Kit.Text(L("Theme." + name), 11.5, Kit.Regular, look.Label);
		obj.Children.Add(label);
		binds.Add(delegate
		{
			bool flag = s.MiniTheme == name;
			edge.BorderBrush = (flag ? Look.Brush(look.Accent) : look.PrimaryBrush(0.14));
			edge.BorderThickness = new Thickness(flag ? 2.0 : 0.5);
			label.FontWeight = (flag ? Kit.Semibold : Kit.Regular);
		});
		return Kit.Tap(obj, delegate
		{
			if (s.MiniTheme != name)
			{
				Change(delegate(MeloraSettings x)
				{
					x.MiniTheme = name;
				});
			}
		});
	}

	private Grid ThemePicture(string name)
	{
		bool dark = name != "white";
		Grid grid = new Grid();
		switch (name)
		{
		case "album":
			if (wash != null)
			{
				grid.Children.Add(new Image
				{
					Source = wash,
					Stretch = Stretch.UniformToFill
				});
				grid.Children.Add(new Rectangle
				{
					Fill = Look.Brush(Look.Black(0.45))
				});
			}
			else
			{
				grid.Background = Diagonal(Look.Rgba(0.75, 0.3, 0.4), Look.Rgba(0.25, 0.3, 0.7));
				grid.Children.Add(new Rectangle
				{
					Fill = Look.Brush(Look.Black(0.4))
				});
			}
			break;
		case "black":
			grid.Background = Look.Brush(Look.Gray(0.075));
			break;
		case "white":
			grid.Background = Look.Brush(Look.Gray(0.975));
			break;
		case "glass":
			grid.Background = Diagonal(Look.Rgba(0.45, 0.6, 0.75), Look.Rgba(0.8, 0.55, 0.45));
			grid.Children.Add(new Rectangle
			{
				Fill = Look.Brush(Look.Black(0.32))
			});
			break;
		}
		Grid grid2 = new Grid
		{
			ColumnSpacing = 4.0
		};
		grid2.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = new GridLength(26.0)
		});
		grid2.ColumnDefinitions.Add(new ColumnDefinition());
		StackPanel stackPanel = new StackPanel
		{
			Spacing = 3.0,
			Padding = new Thickness(5.0),
			Background = Look.Brush(dark ? Look.Black(0.18) : Look.White(0.6))
		};
		for (int i = 0; i < 4; i++)
		{
			stackPanel.Children.Add(new Border
			{
				Width = 14.0,
				Height = 3.0,
				CornerRadius = new CornerRadius(1.5),
				HorizontalAlignment = HorizontalAlignment.Left,
				Background = Look.Brush(ink((i == 1) ? 0.5 : 0.22))
			});
		}
		grid2.Children.Add(stackPanel);
		StackPanel stackPanel2 = new StackPanel
		{
			Spacing = 4.0,
			Padding = new Thickness(0.0, 6.0, 6.0, 6.0)
		};
		double a = ((name == "white") ? 0.06 : 0.1);
		stackPanel2.Children.Add(new Border
		{
			Height = 14.0,
			CornerRadius = new CornerRadius(3.0),
			Background = Look.Brush(ink(a))
		});
		stackPanel2.Children.Add(new Border
		{
			Height = 20.0,
			CornerRadius = new CornerRadius(3.0),
			Background = Look.Brush(ink(a))
		});
		Grid.SetColumn(stackPanel2, 1);
		grid2.Children.Add(stackPanel2);
		grid.Children.Add(grid2);
		if (name == "glass")
		{
			grid.Children.Add(new Border
			{
				CornerRadius = new CornerRadius(9.0),
				BorderThickness = new Thickness(1.0),
				BorderBrush = new LinearGradientBrush
				{
					StartPoint = new Point(0f, 0f),
					EndPoint = new Point(1f, 1f),
					GradientStops = 
					{
						new GradientStop
						{
							Color = Look.White(0.6),
							Offset = 0.0
						},
						new GradientStop
						{
							Color = Look.White(0.1),
							Offset = 0.5
						},
						new GradientStop
						{
							Color = Look.White(0.3),
							Offset = 1.0
						}
					}
				}
			});
		}
		return grid;
		static LinearGradientBrush Diagonal(Color color, Color b)
		{
			return new LinearGradientBrush
			{
				StartPoint = new Point(0f, 0f),
				EndPoint = new Point(1f, 1f),
				GradientStops = 
				{
					new GradientStop
					{
						Color = color,
						Offset = 0.0
					},
					new GradientStop
					{
						Color = b,
						Offset = 1.0
					}
				}
			};
		}
		Color ink(double a2)
		{
			if (!dark)
			{
				return Look.Black(a2);
			}
			return Look.White(a2);
		}
	}

	private Grid ShortcutRow()
	{
		return HotkeyRow(L("General.MixerHotkey"), L("General.MixerHotkeyDetail"), "keyboard.fill", "mixer", () => s.MixerHotkey, delegate(MeloraSettings x, string keys)
		{
			x.MixerHotkey = keys;
		});
	}

	internal Grid HotkeyRow(string title, string detail, string sf, string name, Func<string> get, Action<MeloraSettings, string> set)
	{
		ShortcutField field = new ShortcutField(look, get());
		field.Picked += delegate(string keys)
		{
			Change(delegate(MeloraSettings x)
			{
				set(x, keys);
			});
		};
		TextBlock detailText;
		Grid result = Kit.Row(look, title, detail, sf, field, out detailText);
		binds.Add(delegate
		{
			field.Show(get());
			string text = Typed(name, get());
			bool flag = text != null || Taken(name, get());
			field.Taken = flag;
			detailText.Text = ((text != null) ? Kit.NoLoneWord(Strings.Format("Mini.General.HotkeyTypes", text)) : (flag ? Kit.NoLoneWord(L("General.HotkeyTaken")) : detail));
			detailText.Foreground = (flag ? Look.Brush(Look.Red) : look.Secondary);
			detailText.TextWrapping = ((!flag) ? TextWrapping.NoWrap : TextWrapping.Wrap);
		});
		return result;
	}

	internal static bool Taken(string name, string keys)
	{
		if (keys.Trim().Length > 0)
		{
			string[]? hotkeysTaken = App.State.HotkeysTaken;
			if (hotkeysTaken == null)
			{
				return false;
			}
			return ((ReadOnlySpan<string>)hotkeysTaken).Contains(name + ":" + keys.Trim());
		}
		return false;
	}

	internal static string? Typed(string name, string keys)
	{
		if (keys.Trim().Length > 0)
		{
			Dictionary<string, string>? hotkeysTyping = App.State.HotkeysTyping;
			if (hotkeysTyping != null && hotkeysTyping.TryGetValue(ShortcutTyping.Key(name, keys), out string value))
			{
				return value;
			}
		}
		return null;
	}

	internal static string? UsableShortcut(string name, string keys)
	{
		if (keys.Trim().Length != 0 && !Taken(name, keys) && Typed(name, keys) == null)
		{
			return keys.Trim();
		}
		return null;
	}

	private MixerView SoundPage()
	{
		MixerView view = new MixerView(look, compact: false);
		view.Update(App.State.Mixer);
		binds.Add(delegate
		{
			view.Update(App.State.Mixer);
		});
		view.MenuClosed += delegate
		{
			this.MenuClosed?.Invoke();
		};
		mixer = view;
		return view;
	}

	private StackPanel LaterPage(string? title, string? detail, string? sf, Func<bool>? get, Action<bool>? set)
	{
		StackPanel stackPanel = new StackPanel
		{
			Spacing = 14.0
		};
		if (title != null && detail != null && sf != null && get != null && set != null)
		{
			stackPanel.Children.Add(PageSwitch(title, detail, sf, get, set));
		}
		TextBlock content = Kit.Text(L("Later"), 11.0, Kit.Regular, look.Secondary, wrap: true);
		stackPanel.Children.Add(Kit.Card(look, content, new Thickness(12.0)));
		return stackPanel;
	}

	private static Color Hex(uint v)
	{
		return Color.FromArgb(byte.MaxValue, (byte)(v >> 16), (byte)(v >> 8), (byte)v);
	}

	private static Keycap.Colors CapColors(KeycapColor c)
	{
		return new Keycap.Colors(Hex(c.Shine), Hex(c.Top), Hex(c.Side), Hex(c.Legend));
	}

	private static IReadOnlyList<KeySet> KeySets()
	{
		return KeySet.All(KeySet.Recorded(KeySetFolders.All()));
	}

	private StackPanel KeysPage()
	{
		StackPanel stackPanel = new StackPanel
		{
			Spacing = 10.0
		};
		IReadOnlyList<KeySet> sets = KeySets();
		Border border = KeysSwitch(sets);
		spots["keySounds"] = border;
		stackPanel.Children.Add(border);
		Grid grid = new Grid
		{
			ColumnSpacing = 8.0,
			RowSpacing = 8.0
		};
		for (int i = 0; i < 3; i++)
		{
			grid.ColumnDefinitions.Add(new ColumnDefinition
			{
				Width = new GridLength(1.0, GridUnitType.Star)
			});
		}
		for (int j = 0; j < (sets.Count + 2) / 3; j++)
		{
			grid.RowDefinitions.Add(new RowDefinition
			{
				Height = GridLength.Auto
			});
		}
		for (int k = 0; k < sets.Count; k++)
		{
			Border border2 = SetCard(sets[k], sets);
			Grid.SetColumn(border2, k % 3);
			Grid.SetRow(border2, k / 3);
			grid.Children.Add(border2);
		}
		KeyVolumeLine volume = new KeyVolumeLine(look, s.KeyVolume)
		{
			VerticalAlignment = VerticalAlignment.Center
		};
		volume.Changed += delegate(double v)
		{
			Change(delegate(MeloraSettings x)
			{
				x.KeyVolume = v;
			});
		};
		volume.Released += delegate
		{
			Command("keys.preview", null, KeySet.Find(s.KeyProfile, sets).Id);
		};
		binds.Add(delegate
		{
			if (!volume.Dragging)
			{
				volume.Set(s.KeyVolume);
			}
		});
		Grid grid2 = new Grid
		{
			ColumnSpacing = 8.0
		};
		grid2.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = GridLength.Auto
		});
		grid2.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = new GridLength(1.0, GridUnitType.Star)
		});
		grid2.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = GridLength.Auto
		});
		FrameworkElement frameworkElement = Kit.Icon("speaker.fill", 9.0, look.Secondary);
		frameworkElement.VerticalAlignment = VerticalAlignment.Center;
		grid2.Children.Add(frameworkElement);
		Grid.SetColumn(volume, 1);
		grid2.Children.Add(volume);
		FrameworkElement frameworkElement2 = Kit.Icon("speaker.wave.3.fill", 9.0, look.Secondary);
		frameworkElement2.VerticalAlignment = VerticalAlignment.Center;
		Grid.SetColumn(frameworkElement2, 2);
		grid2.Children.Add(frameworkElement2);
		StackPanel stackPanel2 = new StackPanel
		{
			Spacing = 12.0,
			Padding = new Thickness(10.0)
		};
		stackPanel2.Children.Add(grid);
		stackPanel2.Children.Add(grid2);
		stackPanel.Children.Add(ShownWhen(Kit.Group(look, L("Keys.Sound"), null, stackPanel2, Kit.Divider(look), SwitchRow(L("Keys.Release"), null, "arrow.up", () => s.KeyRelease, delegate(bool v)
		{
			s.KeyRelease = v;
		})), () => s.KeySounds));
		Border border3 = MichaelCard();
		spots["buddy"] = border3;
		stackPanel.Children.Add(border3);
		TextBox field = new TextBox
		{
			PlaceholderText = L((s.KeySounds || s.SpeedShown) ? "Keys.Try" : "Keys.TryOff"),
			FontSize = 12.0,
			FontFamily = Kit.Inter,
			BorderThickness = new Thickness(0.0),
			Background = new SolidColorBrush(Colors.Transparent),
			Padding = new Thickness(12.0, 7.0, 12.0, 5.0),
			MinHeight = 32.0
		};
		binds.Add(delegate
		{
			field.PlaceholderText = L((s.KeySounds || s.SpeedShown) ? "Keys.Try" : "Keys.TryOff");
		});
		StackPanel stackPanel3 = new StackPanel
		{
			Spacing = 6.0
		};
		stackPanel3.Children.Add(Kit.Card(look, field, new Thickness(0.0)));
		stackPanel3.Children.Add(Kit.Text(L("Keys.Privacy"), 10.5, Kit.Regular, look.Secondary, wrap: true));
		stackPanel3.Children.Add(Kit.Text(L("Keys.Elevated"), 10.5, Kit.Regular, look.Secondary, wrap: true));
		List<string> list = (from x in sets
			where x.Credit != null
			select x.Name + ": " + x.Credit).ToList();
		if (list.Count > 0)
		{
			stackPanel3.Children.Add(Kit.Text(string.Format(L("Keys.Credits"), string.Join(" · ", list)), 9.5, Kit.Regular, look.Tertiary, wrap: true));
		}
		stackPanel.Children.Add(stackPanel3);
		return stackPanel;
	}

	private Border KeysSwitch(IReadOnlyList<KeySet> sets)
	{
		Grid grid = new Grid
		{
			ColumnSpacing = 10.0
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
		Border icon = new Border
		{
			Width = 36.0,
			Height = 36.0,
			CornerRadius = new CornerRadius(10.0)
		};
		grid.Children.Add(icon);
		StackPanel stackPanel = new StackPanel
		{
			Spacing = 1.0,
			VerticalAlignment = VerticalAlignment.Center
		};
		stackPanel.Children.Add(Kit.Text(L("Keys.Sounds"), 13.0, Kit.Semibold, look.Label));
		TextBlock detail = Kit.Text("", 11.0, Kit.Regular, look.Secondary);
		stackPanel.Children.Add(detail);
		Grid.SetColumn(stackPanel, 1);
		grid.Children.Add(stackPanel);
		MacSwitch toggle = new MacSwitch(look, s.KeySounds)
		{
			VerticalAlignment = VerticalAlignment.Center
		};
		toggle.Toggled += delegate(bool on)
		{
			Change(delegate(MeloraSettings x)
			{
				x.KeySounds = on;
				if (on)
				{
					After(0.3, delegate
					{
						TourSaw("keySounds");
					});
				}
			});
		};
		Grid.SetColumn(toggle, 2);
		grid.Children.Add(toggle);
		Border card = Kit.Card(look, grid, new Thickness(12.0), s.KeySounds);
		Show();
		binds.Add(Show);
		return card;
		void Show()
		{
			bool keySounds = s.KeySounds;
			icon.Background = (keySounds ? ((Brush)AccentGradient(KeysAccent)) : ((Brush)look.PrimaryBrush(0.1)));
			icon.Child = Kit.Icon("keyboard.fill", 15.0, keySounds ? Look.Brush(Colors.White) : look.PrimaryBrush(0.8));
			detail.Text = (keySounds ? string.Format(L("Keys.SoundsOn"), KeySet.Find(s.KeyProfile, sets).Name) : L("Keys.SoundsDetail"));
			Kit.SetTint(look, card, keySounds);
			toggle.Set(keySounds, animate: true);
		}
	}

	private static LinearGradientBrush AccentGradient(Color c)
	{
		return new LinearGradientBrush
		{
			StartPoint = new Point(0.5, 0.0),
			EndPoint = new Point(0.5, 1.0),
			GradientStops = 
			{
				new GradientStop
				{
					Color = Color.FromArgb(byte.MaxValue, (byte)((double)(int)c.R + (double)(255 - c.R) * 0.16), (byte)((double)(int)c.G + (double)(255 - c.G) * 0.16), (byte)((double)(int)c.B + (double)(255 - c.B) * 0.16)),
					Offset = 0.0
				},
				new GradientStop
				{
					Color = c,
					Offset = 1.0
				}
			}
		};
	}

	private Border SetCard(KeySet set, IReadOnlyList<KeySet> sets)
	{
		Border circle = new Border
		{
			Width = 30.0,
			Height = 30.0,
			CornerRadius = new CornerRadius(15.0),
			HorizontalAlignment = HorizontalAlignment.Center
		};
		TextBlock textBlock = Kit.Text(set.Name, 11.0, Kit.Semibold, look.Label);
		textBlock.HorizontalAlignment = HorizontalAlignment.Center;
		textBlock.TextTrimming = TextTrimming.CharacterEllipsis;
		StackPanel stackPanel = new StackPanel
		{
			Spacing = 5.0,
			Padding = new Thickness(0.0, 8.0, 0.0, 8.0)
		};
		stackPanel.Children.Add(circle);
		stackPanel.Children.Add(textBlock);
		Border card = new Border
		{
			CornerRadius = new CornerRadius(12.0),
			BorderThickness = new Thickness(1.0),
			Child = stackPanel
		};
		ToolTipService.SetToolTip(card, set.Detail);
		Show();
		binds.Add(Show);
		Kit.Tap(card, delegate
		{
			Change(delegate(MeloraSettings x)
			{
				x.KeyProfile = set.Id;
			});
			Command("keys.preview", null, set.Id);
		});
		return card;
		bool Picked()
		{
			return KeySet.Find(s.KeyProfile, sets).Id == set.Id;
		}
		void Show()
		{
			bool flag = Picked();
			circle.Background = (flag ? ((Brush)AccentGradient(KeysAccent)) : ((Brush)look.PrimaryBrush(0.1)));
			circle.Child = Kit.Icon(set.Symbol, 13.0, flag ? Look.Brush(Colors.White) : look.PrimaryBrush(0.8));
			card.Background = (flag ? Look.Brush(Color.FromArgb(45, KeysAccent.R, KeysAccent.G, KeysAccent.B)) : look.PrimaryBrush(0.05));
			card.BorderBrush = (flag ? Look.Brush(Color.FromArgb(178, KeysAccent.R, KeysAccent.G, KeysAccent.B)) : new SolidColorBrush(Colors.Transparent));
		}
	}

	private Border MichaelCard()
	{
		KeycapColor keycapColor = KeycapColor.Find(s.SpeedColor);
		StackPanel stackPanel = new StackPanel
		{
			Spacing = 10.0
		};
		Grid grid = new Grid
		{
			ColumnSpacing = 10.0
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
		Border capHolder = new Border
		{
			Width = 34.0,
			Height = 34.0
		};
		grid.Children.Add(capHolder);
		StackPanel stackPanel2 = new StackPanel
		{
			Spacing = 1.0,
			VerticalAlignment = VerticalAlignment.Center
		};
		TextBlock title = Kit.Text(keycapColor.Buddy, 13.0, Kit.Semibold, look.Label);
		TextBlock subtitle = Kit.Text("", 11.0, Kit.Regular, look.Secondary, wrap: true);
		stackPanel2.Children.Add(title);
		stackPanel2.Children.Add(subtitle);
		Grid.SetColumn(stackPanel2, 1);
		grid.Children.Add(stackPanel2);
		MacSwitch toggle = new MacSwitch(look, s.SpeedShown)
		{
			VerticalAlignment = VerticalAlignment.Center
		};
		toggle.Toggled += delegate(bool on)
		{
			Change(delegate(MeloraSettings x)
			{
				x.SpeedShown = on;
			});
			if (on)
			{
				After(0.3, delegate
				{
					TourSaw("buddy");
				});
			}
		};
		Grid.SetColumn(toggle, 2);
		grid.Children.Add(toggle);
		stackPanel.Children.Add(grid);
		StackPanel stackPanel3 = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			Spacing = 6.0
		};
		foreach (KeycapColor c in KeycapColor.All)
		{
			Border frame = new Border
			{
				Padding = new Thickness(1.0),
				CornerRadius = new CornerRadius(9.0),
				BorderThickness = new Thickness(1.5),
				HorizontalAlignment = HorizontalAlignment.Center,
				Child = Keycap.Make(CapColors(c), 26.0, Melora.Ui.Mini.BuddyMood.Resting)
			};
			TextBlock label = Kit.Text(c.Buddy, 9.5, Kit.Regular, look.Secondary);
			label.HorizontalAlignment = HorizontalAlignment.Center;
			label.TextTrimming = TextTrimming.CharacterEllipsis;
			StackPanel stackPanel4 = new StackPanel
			{
				Spacing = 3.0,
				Width = 40.0
			};
			stackPanel4.Children.Add(frame);
			stackPanel4.Children.Add(label);
			ToolTipService.SetToolTip(stackPanel4, c.Buddy + " · " + c.Name);
			binds.Add(delegate
			{
				bool flag = s.SpeedColor == c.Id;
				frame.BorderBrush = (flag ? Look.Brush(KeysAccent) : new SolidColorBrush(Colors.Transparent));
				label.FontWeight = (flag ? Kit.Semibold : Kit.Regular);
				label.Foreground = (flag ? look.Label : look.Secondary);
			});
			stackPanel3.Children.Add(Kit.Tap(stackPanel4, delegate
			{
				Change(delegate(MeloraSettings x)
				{
					x.SpeedColor = c.Id;
				});
			}));
		}
		Grid grid2 = new Grid();
		grid2.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = new GridLength(1.0, GridUnitType.Star)
		});
		grid2.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = GridLength.Auto
		});
		TextBlock hint = Kit.Text("", 10.5, Kit.Regular, look.Secondary, wrap: true);
		grid2.Children.Add(hint);
		bool confirm = false;
		TextBlock reset = Kit.Text(L("Keys.ResetRecord"), 11.0, Kit.Regular, look.Secondary);
		Grid.SetColumn(reset, 1);
		grid2.Children.Add(Kit.Tap(reset, delegate
		{
			if (confirm)
			{
				Command("speed.reset");
				confirm = false;
			}
			else
			{
				confirm = true;
				After(3.0, delegate
				{
					confirm = false;
					Refresh();
				});
			}
			Refresh();
		}));
		StackPanel stackPanel5 = new StackPanel
		{
			Spacing = 10.0
		};
		stackPanel5.Children.Add(stackPanel3);
		stackPanel5.Children.Add(grid2);
		stackPanel.Children.Add(ShownWhen(stackPanel5, () => s.SpeedShown));
		binds.Add(delegate
		{
			KeycapColor keycapColor2 = KeycapColor.Find(s.SpeedColor);
			capHolder.Child = Keycap.Make(CapColors(keycapColor2), 34.0, s.SpeedShown ? Melora.Ui.Mini.BuddyMood.Typing : Melora.Ui.Mini.BuddyMood.Sleepy);
			title.Text = keycapColor2.Buddy;
			subtitle.Text = ((!s.SpeedShown) ? L("Keys.MichaelDetail") : ((s.SpeedBest > 0) ? string.Format(L("Keys.Record"), s.SpeedBest) : L("Keys.NoRecord")));
			hint.Text = string.Format(L("Keys.Move"), keycapColor2.Buddy);
			reset.Visibility = ((s.SpeedBest <= 0) ? Visibility.Collapsed : Visibility.Visible);
			reset.Text = L(confirm ? "Keys.Confirm" : "Keys.ResetRecord");
			reset.Foreground = (confirm ? Look.Brush(look.Dark ? Look.Rgba(1.0, 0.27, 0.23) : Look.Rgba(1.0, 0.23, 0.19)) : look.Secondary);
			toggle.Set(s.SpeedShown, animate: true);
		});
		return Kit.Card(look, stackPanel, new Thickness(12.0));
	}

	private StackPanel PerformanceGroup()
	{
		// 216 wide for a 168 slider: 24 of slack each side, centred, so the stop
		// labels below can overhang the track into the slack instead of being
		// clipped by the card edge (the old 168 box cut "Light" off at the rim).
		StackPanel stackPanel = new StackPanel
		{
			Spacing = 1.0,
			Width = 216.0
		};
		MacSlider slider = new MacSlider(look, 168.0, Performance.Position(Performance.Parse(s.Performance)));
		slider.HorizontalAlignment = HorizontalAlignment.Center;
		slider.Changed += delegate(double v)
		{
			string raw = Performance.Raw(Performance.Nearest(v));
			if (raw != s.Performance)
			{
				Change(delegate(MeloraSettings x)
				{
					x.Performance = raw;
				});
			}
		};
		slider.AddHandler(UIElement.PointerReleasedEvent, (PointerEventHandler)delegate
		{
			slider.Set(Performance.Position(Performance.Parse(s.Performance)));
		}, handledEventsToo: true);
		slider.PointerCaptureLost += delegate
		{
			slider.Set(Performance.Position(Performance.Parse(s.Performance)));
		};
		stackPanel.Children.Add(slider);
		Grid grid = new Grid();
		// Centre each label on its stop's knob position. The slider is 168 wide with a
		// 15-wide knob, centred in the 216-wide box, so the knob centre travels
		// 24 + 7.5 .. 24 + 160.5 and the four stops sit at 31.5 + i * 51. Equal columns
		// put the labels at 21/63/105/147 instead - the uneven spacing that made the
		// row look wrong. Each label gets a 60-wide box centred on its stop; the end
		// boxes overhang the track into the box's slack (1.5 .. 214.5 of 216), so
		// nothing reaches the card edge any more.
		string[] stopKeys = new string[4] { "Performance.max", "Performance.best", "Performance.balanced", "Performance.light" };
		for (int i = 0; i < stopKeys.Length; i++)
		{
			double centre = 31.5 + (double)i * (168.0 - 15.0) / 3.0;
			TextBlock label = Kit.Text(L(stopKeys[i]), 9.5, Kit.Regular, look.Secondary);
			label.Width = 60.0;
			label.TextAlignment = TextAlignment.Center;
			label.HorizontalAlignment = HorizontalAlignment.Left;
			label.Margin = new Thickness(centre - 30.0, 2.0, 0.0, 0.0);
			grid.Children.Add(label);
		}
		stackPanel.Children.Add(grid);
		TextBlock detail;
		Grid grid2 = Kit.Row(look, L("General.Effects"), L("Performance." + Stop()), "bolt.fill", stackPanel, out detail);
		StackPanel stackPanel2 = Kit.Group(look, L("General.Performance"), L("Performance." + Stop() + "Caption"), grid2);
		UIElementCollection children = stackPanel2.Children;
		TextBlock caption = (TextBlock)children[children.Count - 1];
		binds.Add(delegate
		{
			detail.Text = L("Performance." + Stop());
			caption.Text = Kit.NoLoneWord(L("Performance." + Stop() + "Caption"));
			if (!slider.Dragging)
			{
				slider.Set(Performance.Position(Performance.Parse(s.Performance)));
			}
		});
		return stackPanel2;
		string Stop()
		{
			return Performance.Raw(Performance.Parse(s.Performance));
		}
	}

	private StackPanel ScreenSaverGroup()
	{
		MacSwitch toggle = new MacSwitch(look, Live(), mini: true);
		toggle.Toggled += delegate(bool on)
		{
			Change(delegate(MeloraSettings x)
			{
				x.ScreenSaver = on;
			});
		};
		TextBlock detail;
		Grid grid = Kit.Row(look, L("General.ScreenSaver"), L("General.ScreenSaverDetail"), "display", toggle, out detail);
		binds.Add(delegate
		{
			bool flag = SaverBlocked == null;
			toggle.Set(Live(), animate: true);
			toggle.IsHitTestVisible = flag;
			toggle.Opacity = (flag ? 1.0 : 0.45);
			string text = ((!s.ScreenSaver && flag) ? SaverFuse : null);
			TextBlock textBlock = detail;
			string saverBlocked = SaverBlocked;
			string text2 = ((saverBlocked == "policy") ? L("General.ScreenSaverPolicy") : ((!(saverBlocked == "missing")) ? (text switch
			{
				"start" => L("General.ScreenSaverFuseStart"), 
				"register" => L("General.ScreenSaverFuseRegister"), 
				"changed" => L("General.ScreenSaverChanged"), 
				_ => L("General.ScreenSaverDetail"), 
			}) : L("General.ScreenSaverMissing")));
			textBlock.Text = Kit.NoLoneWord(text2);
			textBlock = detail;
			bool flag2 = ((text == "start" || text == "register") ? true : false);
			textBlock.Foreground = (flag2 ? Look.Brush(Look.Red) : look.Secondary);
		});
		StackPanel stackPanel = new StackPanel();
		stackPanel.Children.Add(Kit.Divider(look));
		stackPanel.Children.Add(StartAfterRow());
		stackPanel.Children.Add(Kit.Divider(look));
		stackPanel.Children.Add(SwitchRow(L("General.ScreenSaverPassword"), L("General.ScreenSaverPasswordDetail"), "lock.fill", () => s.ScreenSaverPassword, delegate(bool v)
		{
			s.ScreenSaverPassword = v;
		}));
		StackPanel stackPanel2 = Kit.Group(look, L("General.ScreenSaverGroup"), L("General.ScreenSaverCaption"), grid, ShownWhen(stackPanel, Live));
		spots["generalScreenSaver"] = stackPanel2;
		return stackPanel2;
		bool Live()
		{
			if (s.ScreenSaver)
			{
				return SaverBlocked == null;
			}
			return false;
		}
	}

	private Grid StartAfterRow()
	{
		TextBlock label = Kit.Text(Words(ScreenSaverChoices.Effective(s.ScreenSaverMinutes)), 11.5, Kit.Regular, look.Label);
		Border pill = PopUp(label);
		Grid result = Kit.Row(look, L("General.ScreenSaverAfter"), null, "timer", pill);
		Kit.Tap(pill, delegate
		{
			int num = ScreenSaverChoices.Effective(s.ScreenSaverMinutes);
			MenuFlyout menuFlyout = new MenuFlyout();
			int[] minutes = ScreenSaverChoices.Minutes;
			foreach (int m in minutes)
			{
				ToggleMenuFlyoutItem toggleMenuFlyoutItem = new ToggleMenuFlyoutItem
				{
					Text = Words(m),
					IsChecked = (m == num)
				};
				toggleMenuFlyoutItem.Click += delegate
				{
					if (s.ScreenSaverMinutes != m)
					{
						Change(delegate(MeloraSettings x)
						{
							x.ScreenSaverMinutes = m;
						});
					}
				};
				menuFlyout.Items.Add(toggleMenuFlyoutItem);
			}
			menuFlyout.Closed += delegate
			{
				this.MenuClosed?.Invoke();
			};
			menuFlyout.ShowAt(pill);
		});
		binds.Add(delegate
		{
			label.Text = Words(ScreenSaverChoices.Effective(s.ScreenSaverMinutes));
		});
		return result;
		static string Words(int m)
		{
			return string.Format(L("Lock.Minutes"), m);
		}
	}

	internal void GoTo(Page target)
	{
		if (scroller == null)
		{
			page = target;
		}
		else if (page != target)
		{
			ShowPage(target, animate: false);
		}
	}


	private void TrialSeen(bool shown)
	{
		if (shown && homeCard != null)
		{
			trialTick?.Invoke();
		}
		else
		{
			trialClock?.Stop();
		}
	}

	private Border TrialCard(out TextBlock caption, out TextBlock countdown)
	{
		Grid grid = Columns();
		grid.Children.Add(AccentTile("gift.fill", Look.Violet));
		StackPanel stackPanel = new StackPanel
		{
			VerticalAlignment = VerticalAlignment.Center
		};
		caption = Kit.Text(L("Trial.EndsIn"), 11.0, Kit.Medium, look.Secondary);
		countdown = Kit.Text("", 16.0, Kit.Semibold, look.Label);
		Typography.SetNumeralAlignment(countdown, FontNumeralAlignment.Tabular);
		stackPanel.Children.Add(caption);
		stackPanel.Children.Add(countdown);
		Grid.SetColumn(stackPanel, 1);
		grid.Children.Add(stackPanel);
		Border border = Pill(L("Trial.Buy"), Look.Violet, delegate
		{
			Command("buy");
		});
		Grid.SetColumn(border, 2);
		grid.Children.Add(border);
		return Washed(Kit.Card(look, grid, new Thickness(11.0)), Look.Violet);
	}

	private Border OverCard()
	{
		Grid grid = Columns();
		grid.Children.Add(AccentTile("pause.circle.fill", Look.Red));
		StackPanel stackPanel = new StackPanel
		{
			Spacing = 1.0,
			VerticalAlignment = VerticalAlignment.Center
		};
		stackPanel.Children.Add(Kit.Text(L("Code.Ended"), 13.0, Kit.Semibold, look.Label));
		stackPanel.Children.Add(Kit.Text(L("Code.EndedDetail"), 11.0, Kit.Regular, look.Secondary, wrap: true));
		Grid.SetColumn(stackPanel, 1);
		grid.Children.Add(stackPanel);
		StackPanel stackPanel2 = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			Spacing = 6.0,
			VerticalAlignment = VerticalAlignment.Center
		};
		stackPanel2.Children.Add(Pill(L("Code.Enter"), null, delegate
		{
			Command("open", null, "code");
		}));
		stackPanel2.Children.Add(Pill(L("Trial.Buy"), Look.Violet, delegate
		{
			Command("buy");
		}));
		Grid.SetColumn(stackPanel2, 2);
		grid.Children.Add(stackPanel2);
		return Washed(Kit.Card(look, grid, new Thickness(11.0)), Look.Red);
	}

	private static Grid Columns()
	{
		return new Grid
		{
			ColumnSpacing = 11.0,
			ColumnDefinitions = 
			{
				new ColumnDefinition
				{
					Width = GridLength.Auto
				},
				new ColumnDefinition
				{
					Width = new GridLength(1.0, GridUnitType.Star)
				},
				new ColumnDefinition
				{
					Width = GridLength.Auto
				}
			}
		};
	}

	private static Border AccentTile(string sf, Color accent)
	{
		return new Border
		{
			Width = 34.0,
			Height = 34.0,
			CornerRadius = new CornerRadius(9.0),
			VerticalAlignment = VerticalAlignment.Center,
			Background = Look.Brush(accent),
			Child = Kit.Icon(sf, 15.0, Look.Brush(Look.White(1.0)))
		};
	}

	private Border Pill(string title, Color? accent, Action action)
	{
		TextBlock textBlock = Kit.Text(title, 11.5, Kit.Semibold, accent.HasValue ? Look.Brush(Look.White(1.0)) : look.Label);
		textBlock.VerticalAlignment = VerticalAlignment.Center;
		Border obj = new Border
		{
			Height = 26.0,
			Padding = new Thickness(12.0, 0.0, 12.0, 0.0),
			CornerRadius = new CornerRadius(13.0),
			VerticalAlignment = VerticalAlignment.Center
		};
		SolidColorBrush background;
		if (accent.HasValue)
		{
			Color valueOrDefault = accent.GetValueOrDefault();
			background = Look.Brush(valueOrDefault);
		}
		else
		{
			background = look.PrimaryBrush(look.Dark ? 0.14 : 0.07);
		}
		obj.Background = background;
		obj.BorderBrush = (accent.HasValue ? null : look.PrimaryBrush(look.Dark ? 0.08 : 0.1));
		obj.BorderThickness = new Thickness(accent.HasValue ? 0.0 : 0.5);
		obj.Child = textBlock;
		return Kit.Tap(obj, action);
	}

	private Border Washed(Border card, Color accent)
	{
		Border obj = (Border)((Grid)card.Child).Children[0];
		double num = (look.Dark ? 0.26 : 0.16);
		double num2 = (look.Dark ? 0.05 : 0.03);
		obj.Background = new LinearGradientBrush
		{
			StartPoint = new Point(0.0, 0.5),
			EndPoint = new Point(1.0, 0.5),
			GradientStops = 
			{
				new GradientStop
				{
					Color = Color.FromArgb((byte)Math.Round(255.0 * num), accent.R, accent.G, accent.B),
					Offset = 0.0
				},
				new GradientStop
				{
					Color = Color.FromArgb((byte)Math.Round(255.0 * num2), accent.R, accent.G, accent.B),
					Offset = 1.0
				}
			}
		};
		return card;
	}

	private static string L(string key)
	{
		return Strings.Get("Mini." + key);
	}

	public MiniShell()
	{
		base.Content = root;
		clock = Microsoft.UI.Dispatching.DispatcherQueue.GetForCurrentThread().CreateTimer();
		clock.Interval = TimeSpan.FromSeconds(1L);
		clock.Tick += delegate
		{
			tick?.Invoke();
		};
		App.StateChanged += StateArrived;
		uiSettings.ColorValuesChanged += SystemColorsChanged;
		tourLayer.RegisterPropertyChangedCallback(UIElement.VisibilityProperty, delegate
		{
			this.CaptionChanged?.Invoke();
		});
		root.SizeChanged += delegate
		{
			TourResized();
		};
		root.SizeChanged += delegate(object _, SizeChangedEventArgs e)
		{
			if (e.NewSize.Height != e.PreviousSize.Height)
			{
				FitListRows();
			}
		};
		Taking = TakeState();
	}

	private void StateArrived()
	{
		Taking = TakeState();
	}

	internal void PoseChange(Action<MeloraSettings> edit)
	{
		Change(edit);
	}

	public void Seen(bool shown)
	{
		bool flag = shown && !wasShown;
		bool flag2 = !shown && wasShown;
		wasShown = shown;
		if (flag2)
		{
			commitCity?.Invoke();
		}
		if (shown)
		{
			if (tour == null)
			{
				TourIfDue();
			}
			else if (flag)
			{
				typedFor = null;
				After(0.1, ShowTourStep);
			}
		}
		if (shown)
		{
			TrackState? trackState = track;
			if ((object)trackState != null && trackState.Track.Playing && tick != null)
			{
				clock.Start();
				goto IL_00b1;
			}
		}
		clock.Stop();
		goto IL_00b1;
		IL_00b1:
		if (flag || flag2)
		{
			ShowAboutRecord();
		}
		if (flag2)
		{
			backButton?.Unhover();
			playButton?.Unhover();
			onButton?.Unhover();
		}
		TrialSeen(shown);
		lyricsPreview?.Seen(shown);
		if (flag || flag2)
		{
			this.WindowSeen?.Invoke(shown);
		}
		tick?.Invoke();
		bool flag3 = shown && mixer != null;
		((App)Application.Current).WatchPeaks(this, flag3);
		if (!flag3)
		{
			mixer?.Quiet();
		}
	}

	private void SeenIfShown()
	{
		if (!wasShown && !PosedDark.HasValue && ((App)Application.Current).MiniShown)
		{
			Seen(shown: true);
		}
	}

	private async Task TakeState()
	{
		UiMessage m = App.State;
		if (m.Settings != null)
		{
			string text = JsonSerializer.Serialize(m.Settings);
			if (text != settingsSeen)
			{
				settingsSeen = text;
				DropPages();
			}
			s = JsonSerializer.Deserialize<MeloraSettings>(text) ?? new MeloraSettings();
		}
		string text2 = World();
		string text3 = App.State.Licence?.Status ?? "";
		if (text2 != pageWorldSeen || text3 != pageLicenceSeen)
		{
			pageWorldSeen = text2;
			pageLicenceSeen = text3;
			DropPages();
		}
		if (TourSeen)
		{
			tourClosedPending = false;
		}
		TrackState before = track;
		track = m.Track;
		if (m.Artwork != null && (m.Track?.ArtworkKey ?? "") != artKey)
		{
			artKey = m.Track?.ArtworkKey ?? "";
			try
			{
				(art, wash) = await Decode(m.Artwork);
			}
			catch (Exception ex)
			{
				Log.Warn("mini: cover not readable (" + ex.GetType().Name + ")");
				art = (wash = null);
			}
		}
		else if (m.Track == null || (m.Track.ArtworkKey != artKey && m.Artwork == null && m.Track.ArtworkKey.Length == 0))
		{
			artKey = m.Track?.ArtworkKey ?? "";
			art = (wash = null);
		}
		MiniShell miniShell = this;
		uint? num = m.Tint;
		Color color;
		if (num.HasValue)
		{
			uint valueOrDefault = num.GetValueOrDefault();
			color = Color.FromArgb((byte)(valueOrDefault >> 24), (byte)(valueOrDefault >> 16), (byte)(valueOrDefault >> 8), (byte)valueOrDefault);
		}
		else
		{
			color = Look.White(0.85);
		}
		miniShell.tint = color;
		if (s.MiniTheme != theme)
		{
			Build();
		}
		else
		{
			if (before?.Track.Title != track?.Track.Title || before?.Track.Playing != track?.Track.Playing || before?.ArtworkKey != track?.ArtworkKey || before == null != (track == null))
			{
				TrackChanged();
			}
			Refresh();
		}
		Seen(((App)Application.Current).MiniShown);
	}

	private static MeloraSettings Copy(MeloraSettings x)
	{
		return JsonSerializer.Deserialize<MeloraSettings>(JsonSerializer.Serialize(x)) ?? new MeloraSettings();
	}

	private static async Task<(BitmapImage full, BitmapImage tiny)> Decode(byte[] bytes)
	{
		Task<BitmapImage> task = Load(124);
		return new ValueTuple<BitmapImage, BitmapImage>(item2: await Load(16), item1: await task);
		async Task<BitmapImage> Load(int width)
		{
			BitmapImage b = new BitmapImage
			{
				DecodePixelWidth = width,
				DecodePixelType = DecodePixelType.Logical
			};
			using InMemoryRandomAccessStream stream = new InMemoryRandomAccessStream();
			await stream.WriteAsync(bytes.AsBuffer());
			stream.Seek(0uL);
			await b.SetSourceAsync(stream);
			return b;
		}
	}

	private void Change(Action<MeloraSettings> edit)
	{
		edit(s);
		((App)Application.Current).SendSettings(s);
		if (s.MiniTheme != theme)
		{
			Build();
		}
		else
		{
			Refresh();
		}
	}

	private void Command(string name, double? arg = null)
	{
		((App)Application.Current).Send(new UiMessage
		{
			Type = "command",
			Name = name,
			Arg = arg
		});
	}

	private void Refresh()
	{
		foreach (Action listBind in listBinds)
		{
			listBind();
		}
		foreach (Action bind in binds)
		{
			bind();
		}
	}

	private bool SystemDark()
	{
		bool? posedDark = PosedDark;
		if (posedDark.HasValue)
		{
			return posedDark == true;
		}
		Color colorValue = uiSettings.GetColorValue(UIColorType.Background);
		return colorValue.R + colorValue.G + colorValue.B < 384;
	}

	private void SystemColorsChanged(UISettings sender, object args)
	{
		base.DispatcherQueue.TryEnqueue(delegate
		{
			if (theme == "album" && SystemDark() != look.Dark)
			{
				Build();
			}
		});
	}

	private void Build()
	{
		theme = s.MiniTheme;
		bool flag;
		switch (theme)
		{
		case "black":
		case "glass":
			flag = true;
			break;
		case "white":
			flag = false;
			break;
		default:
			flag = SystemDark();
			break;
		}
		bool flag2 = flag;
		look = new Look(flag2);
		base.RequestedTheme = ((!flag2) ? ElementTheme.Light : ElementTheme.Dark);
		root.Children.Clear();
		binds.Clear();
		listBinds.Clear();
		items.Clear();
		sideRows.Clear();
		spots.Clear();
		builtPage = null;
		DropPages();
		root.Children.Add(backdrop);
		Backdrop(animate: false);
		Grid grid = new Grid();
		grid.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = new GridLength(216.0)
		});
		grid.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = new GridLength(0.5)
		});
		grid.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = new GridLength(1.0, GridUnitType.Star)
		});
		sidebar = Sidebar();
		grid.Children.Add(sidebar);
		Rectangle rectangle = new Rectangle
		{
			Fill = look.PrimaryBrush(flag2 ? 0.1 : 0.08)
		};
		Grid.SetColumn(rectangle, 1);
		grid.Children.Add(rectangle);
		Grid grid2 = new Grid();
		grid2.RowDefinitions.Add(new RowDefinition
		{
			Height = GridLength.Auto
		});
		grid2.RowDefinitions.Add(new RowDefinition
		{
			Height = new GridLength(1.0, GridUnitType.Star)
		});
		grid2.Children.Add(PageHeader());
		scroller = new ScrollViewer
		{
			VerticalScrollBarVisibility = ScrollBarVisibility.Hidden,
			HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
		};
		Grid grid3 = new Grid
		{
			Children = { (UIElement)scroller }
		};
		Grid.SetRow(grid3, 1);
		grid2.Children.Add(grid3);
		SoftTopEdge(grid3, scroller);
		Grid.SetColumn(grid2, 2);
		grid.Children.Add(grid2);
		root.Children.Add(grid);
		tourLayer.Visibility = Visibility.Collapsed;
		root.Children.Add(tourLayer);
		root.Children.Add(TitleBarRow);
		this.LookChanged?.Invoke(flag2);
		ShowPage(page, animate: false);
		Refresh();
	}

	internal bool ScrollByKey(VirtualKey key)
	{
		if (scroller == null)
		{
			return false;
		}
		double num = Math.Max(40.0, scroller.ViewportHeight - 40.0);
		double verticalOffset = scroller.VerticalOffset;
		double? num2 = key switch
		{
			VirtualKey.PageDown => verticalOffset + num, 
			VirtualKey.PageUp => verticalOffset - num, 
			VirtualKey.Down => verticalOffset + 40.0, 
			VirtualKey.Up => verticalOffset - 40.0, 
			VirtualKey.Home => 0.0, 
			VirtualKey.End => scroller.ScrollableHeight, 
			_ => null, 
		};
		if (num2.HasValue)
		{
			double valueOrDefault = num2.GetValueOrDefault();
			scroller.ChangeView(null, Math.Clamp(valueOrDefault, 0.0, scroller.ScrollableHeight), null, disableAnimation: false);
			return true;
		}
		return false;
	}

	private void Backdrop(bool animate)
	{
		switch (theme)
		{
		case "black":
			backdrop.Children.Clear();
			backdrop.Background = Look.Brush(Look.Gray(0.075));
			return;
		case "white":
			backdrop.Children.Clear();
			backdrop.Background = Look.Brush(Look.Gray(0.975));
			return;
		case "glass":
			backdrop.Children.Clear();
			backdrop.Background = Look.Brush(Look.Black(0.3));
			backdrop.Children.Add(new Rectangle
			{
				Fill = new LinearGradientBrush
				{
					StartPoint = new Point(0f, 0f),
					EndPoint = new Point(0f, 1f),
					GradientStops = 
					{
						new GradientStop
						{
							Color = Look.White(0.1),
							Offset = 0.0
						},
						new GradientStop
						{
							Color = Look.White(0.02),
							Offset = 0.3
						},
						new GradientStop
						{
							Color = Look.White(0.0),
							Offset = 0.6
						}
					}
				}
			});
			return;
		}
		bool dark = look.Dark;
		if (!animate || backdrop.Children.Count == 0)
		{
			backdrop.Children.Clear();
			backdrop.Background = new LinearGradientBrush
			{
				StartPoint = new Point(0f, 0f),
				EndPoint = new Point(0f, 1f),
				GradientStops = 
				{
					new GradientStop
					{
						Color = (dark ? Look.Gray(0.2) : Look.Gray(0.96)),
						Offset = 0.0
					},
					new GradientStop
					{
						Color = (dark ? Look.Gray(0.12) : Look.Gray(0.9)),
						Offset = 1.0
					}
				}
			};
			backdrop.Children.Add(new Rectangle
			{
				Fill = Look.Brush(dark ? Look.Black(0.52) : Look.White(0.5))
			});
		}
		UIElementCollection children = backdrop.Children;
		UIElement veil = children[children.Count - 1];
		foreach (UIElement item in backdrop.Children.Where((UIElement c) => c != veil).ToList())
		{
			if (!animate)
			{
				backdrop.Children.Remove(item);
				continue;
			}
			Kit.Fade(item, 0.0, 0.6);
			RemoveLater(item, 0.65);
		}
		if (wash != null)
		{
			Image image = new Image
			{
				Source = wash,
				Stretch = Stretch.UniformToFill,
				RenderTransformOrigin = new Point(0.5, 0.5),
				RenderTransform = new ScaleTransform
				{
					ScaleX = 1.4,
					ScaleY = 1.4
				},
				Opacity = ((!animate) ? 1 : 0)
			};
			backdrop.Children.Insert(backdrop.Children.Count - 1, image);
			if (animate)
			{
				Kit.Fade(image, 1.0, 0.6);
			}
		}
	}

	private async Task RemoveLater(UIElement e, double seconds)
	{
		await Task.Delay(TimeSpan.FromSeconds(seconds));
		backdrop.Children.Remove(e);
	}

	private void TrackChanged()
	{
		logo.Child = Art.Mark(26.0);
		ShowAboutRecord();
		if (theme == "album")
		{
			Backdrop(animate: true);
		}
		if (homeCard != null)
		{
			homeCard.Child = NowPlayingCard();
		}
		if (tour != null)
		{
			After(0.1, ShowTourStep);
		}
	}

	private Grid Sidebar()
	{
		Grid grid = new Grid
		{
			Padding = new Thickness(10.0, 0.0, 10.0, 10.0),
			Background = Look.Brush(look.Dark ? Look.Black(0.16) : Look.White(0.28))
		};
		grid.RowDefinitions.Add(new RowDefinition
		{
			Height = GridLength.Auto
		});
		grid.RowDefinitions.Add(new RowDefinition
		{
			Height = new GridLength(1.0, GridUnitType.Star)
		});
		grid.RowDefinitions.Add(new RowDefinition
		{
			Height = GridLength.Auto
		});
		highlight = new Grid
		{
			Height = 30.0,
			VerticalAlignment = VerticalAlignment.Top,
			RenderTransform = highlightAt,
			Opacity = 0.0
		};
		if (!look.Dark)
		{
			(double, double, double, double, double)[] array = new(double, double, double, double, double)[3]
			{
				(0.006, -1.0, 0.0, -3.0, 9.0),
				(0.006, -0.5, 0.5, -2.0, 8.5),
				(0.008, 0.0, 1.0, -1.0, 8.0)
			};
			for (int i = 0; i < array.Length; i++)
			{
				var (a, num, top, bottom, uniformRadius) = array[i];
				highlight.Children.Add(new Border
				{
					CornerRadius = new CornerRadius(uniformRadius),
					Margin = new Thickness(num, top, num, bottom),
					Background = Look.Brush(Look.Black(a))
				});
			}
		}
		highlight.Children.Add(new Border
		{
			CornerRadius = new CornerRadius(8.0),
			Background = Look.Brush(look.AccentTint(look.Dark ? 0.22 : 0.13))
		});
		highlight.Children.Add(new Border
		{
			Width = 3.0,
			Margin = new Thickness(3.0, 7.0, 0.0, 7.0),
			CornerRadius = new CornerRadius(1.5),
			Background = Look.Brush(look.Accent),
			HorizontalAlignment = HorizontalAlignment.Left
		});
		Grid.SetRowSpan(highlight, 3);
		grid.Children.Add(highlight);
		StackPanel stackPanel = (listTop = new StackPanel
		{
			Spacing = 2.0
		});
		StackPanel stackPanel2 = new StackPanel
		{
			Spacing = 1.0,
			Padding = new Thickness(8.0, 0.0, 8.0, 0.0),
			Margin = new Thickness(0.0, 10.0, 0.0, 10.0),
			VerticalAlignment = VerticalAlignment.Center
		};
		Grid brand = new Grid
		{
			ColumnSpacing = 10.0,
			VerticalAlignment = VerticalAlignment.Center
		};
		brand.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = GridLength.Auto
		});
		brand.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = new GridLength(1.0, GridUnitType.Star)
		});
		logo = new Border
		{
			Width = 26.0,
			Height = 26.0,
			VerticalAlignment = VerticalAlignment.Center,
			Child = Art.Mark(26.0)
		};
		brand.Children.Add(logo);
		TextBlock textBlock = Kit.Text(Strings.Get("App.Name"), 15.0, Kit.Bold, look.Label);
		textBlock.CharacterSpacing = -30;
		textBlock.VerticalAlignment = VerticalAlignment.Center;
		Grid.SetColumn(textBlock, 1);
		brand.Children.Add(textBlock);
		stackPanel2.Children.Add(brand);
		TextBlock tagline = Kit.Text(Strings.Get("Mini.Tagline"), 9.5, Kit.Regular, look.Secondary);
		tagline.Margin = new Thickness(36.0, 0.0, 0.0, 0.0);
		stackPanel2.Children.Add(tagline);
		stackPanel.Children.Add(stackPanel2);
		UIElementCollection children = stackPanel.Children;
		FrameworkElement item = (spots["search"] = SearchField());
		children.Add(item);
		listRows = new StackPanel
		{
			Spacing = 2.0
		};
		stackPanel.Children.Add(listRows);
		listRows.Children.Add(Item(Page.Home, L("Page.Home"), "music.note", null));
		UIElementCollection children2 = listRows.Children;
		item = (spots["island"] = Item(Page.Island, L("Page.Island"), "capsule.fill", () => !s.Island));
		children2.Add(item);
		listRows.Children.Add(Item(Page.LockScreen, L("Page.LockScreen"), "lock.fill", () => !s.LockScreen));
		UIElementCollection children3 = listRows.Children;
		item = (spots["desktop"] = Item(Page.Desktop, L("Page.Desktop"), "opticaldisc.fill", () => !DesktopOn));
		children3.Add(item);
		listRows.Children.Add(Item(Page.Lyrics, L("Page.Lyrics"), "quote.bubble.fill", null));
		UIElementCollection children4 = listRows.Children;
		item = (spots["sound"] = Item(Page.Sound, L("Page.Sound"), "slider.vertical.3", null));
		children4.Add(item);
		listRows.Children.Add(Item(Page.BeatGlow, L("Page.BeatGlow"), "waveform", () => !s.BeatGlow));
		UIElementCollection children5 = listRows.Children;
		item = (spots["pages"] = Item(Page.Keys, L("Page.Keys"), "keyboard.fill", () => !s.KeySounds && !s.SpeedShown));
		children5.Add(item);
		results = new StackPanel
		{
			Spacing = 2.0,
			Visibility = Visibility.Collapsed
		};
		stackPanel.Children.Add(results);
		grid.Children.Add(stackPanel);
		StackPanel stackPanel3 = new StackPanel
		{
			Spacing = 2.0,
			Margin = new Thickness(0.0, 8.0, 0.0, 0.0)
		};
		stackPanel3.Children.Add(Opener(L("Wallpapers"), "photo.on.rectangle.angled", "NEW", delegate
		{
			Command("open", null, "wallpapers");
		}));
		Grid displays = Item(Page.Displays, L("Page.Displays"), "display", null);
		displays.Visibility = Visibility.Collapsed;
		displaysRow = displays;
		stackPanel3.Children.Add(displays);
		listBinds.Add(delegate
		{
			DisplaysListed(displays);
		});
		stackPanel3.Children.Add(Item(Page.General, L("Page.General"), "gearshape.fill", null));
		spots["links"] = stackPanel3;
		Grid.SetRow(stackPanel3, 2);
		grid.Children.Add(stackPanel3);
		listBottom = stackPanel3;
		ShowSearch(layout: false);
		grid.Loaded += delegate
		{
			MoveHighlight(animate: false);
		};
		sideName = stackPanel2;
		return grid;
	}

	private void Command(string name, double? arg, string text)
	{
		((App)Application.Current).Send(new UiMessage
		{
			Type = "command",
			Name = name,
			Arg = arg,
			Text = text
		});
	}

	private bool Bool(string key)
	{
		Dictionary<string, JsonElement>? other = s.Other;
		if (other != null && other.TryGetValue(key, out var value))
		{
			return value.ValueKind == JsonValueKind.True;
		}
		return false;
	}

	private Grid Item(Page target, string title, string sf, Func<bool>? off)
	{
		Grid grid = new Grid
		{
			Height = 30.0,
			Padding = new Thickness(7.0, 0.0, 7.0, 0.0),
			ColumnSpacing = 8.0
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
		Border border = Kit.SettingIcon(look, sf, 20.0);
		border.VerticalAlignment = VerticalAlignment.Center;
		grid.Children.Add(border);
		TextBlock textBlock = Kit.Text(title, 12.5, Kit.Regular, look.Label);
		textBlock.VerticalAlignment = VerticalAlignment.Center;
		Grid.SetColumn(textBlock, 1);
		grid.Children.Add(textBlock);
		if (off != null)
		{
			TextBlock label = Kit.Text(L("Off"), 10.5, Kit.Regular, look.Tertiary);
			label.VerticalAlignment = VerticalAlignment.Center;
			Grid.SetColumn(label, 2);
			grid.Children.Add(label);
			listBinds.Add(delegate
			{
				label.Visibility = ((!off()) ? Visibility.Collapsed : Visibility.Visible);
			});
		}
		items[target] = (grid, textBlock);
		sideRows.Add(grid);
		Kit.Tap(grid, delegate
		{
			if (page != target)
			{
				ShowPage(target, animate: true);
			}
		});
		return grid;
	}

	private void DisplaysListed(Grid row)
	{
		bool manyDisplays = ManyDisplays;
		if (manyDisplays == (row.Visibility == Visibility.Visible))
		{
			return;
		}
		row.Visibility = ((!manyDisplays) ? Visibility.Collapsed : Visibility.Visible);
		double height = (manyDisplays ? 28 : 30);
		foreach (Grid sideRow in sideRows)
		{
			sideRow.Height = height;
		}
		highlight.Height = height;
		if (!manyDisplays && page == Page.Displays)
		{
			ShowPage(Page.Home, animate: false);
		}
		else
		{
			base.DispatcherQueue.TryEnqueue(Microsoft.UI.Dispatching.DispatcherQueuePriority.Low, delegate
			{
				MoveHighlight(animate: false);
			});
		}
		base.DispatcherQueue.TryEnqueue(Microsoft.UI.Dispatching.DispatcherQueuePriority.Low, FitListRows);
	}

	private void FitListRows()
	{
		if (listTop == null || listBottom.Visibility != Visibility.Visible)
		{
			return;
		}
		double num = LayoutInformation.GetLayoutSlot(sidebar).Height - sidebar.Padding.Top - sidebar.Padding.Bottom;
		List<Grid> list = sideRows.Where((Grid r) => r.Visibility == Visibility.Visible).ToList();
		if (num <= 0.0 || list.Count == 0)
		{
			return;
		}
		double height = list[0].Height;
		double num2 = listTop.DesiredSize.Height + listBottom.DesiredSize.Height - (double)list.Count * height;
		Grid? grid = displaysRow;
		double max = (((object)grid != null && grid.Visibility == Visibility.Visible) ? 28 : 30);
		double num3 = Math.Clamp(Math.Floor((num - num2) / (double)list.Count), 24.0, max);
		if (num3 == height)
		{
			return;
		}
		foreach (Grid sideRow in sideRows)
		{
			sideRow.Height = num3;
		}
		highlight.Height = num3;
		base.DispatcherQueue.TryEnqueue(Microsoft.UI.Dispatching.DispatcherQueuePriority.Low, delegate
		{
			MoveHighlight(animate: false);
		});
	}

	private Grid Opener(string title, string sf, string? badge, Action action)
	{
		Grid grid = new Grid
		{
			Height = 30.0,
			Padding = new Thickness(7.0, 0.0, 7.0, 0.0)
		};
		sideRows.Add(grid);
		grid.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = new GridLength(1.0, GridUnitType.Star)
		});
		grid.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = GridLength.Auto
		});
		grid.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = GridLength.Auto
		});
		StackPanel stackPanel = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			Spacing = 6.0
		};
		Border border = Kit.SettingIcon(look, sf, 20.0);
		border.Margin = new Thickness(0.0, 0.0, 2.0, 0.0);
		stackPanel.Children.Add(border);
		TextBlock textBlock = Kit.Text(title, 12.5, Kit.Regular, look.Label);
		textBlock.VerticalAlignment = VerticalAlignment.Center;
		stackPanel.Children.Add(textBlock);
		if (badge != null)
		{
			stackPanel.Children.Add(Kit.Badge(look, badge));
		}
		stackPanel.VerticalAlignment = VerticalAlignment.Center;
		grid.Children.Add(stackPanel);
		FrameworkElement frameworkElement = Kit.Icon("arrow.up.right", 8.5, look.Tertiary);
		Grid.SetColumn(frameworkElement, 2);
		grid.Children.Add(frameworkElement);
		return Kit.Tap(grid, action);
	}

	private void MoveHighlight(bool animate)
	{
		Page? page = ParentOf(this.page);
		Page num;
		if (page.HasValue)
		{
			Page valueOrDefault = page.GetValueOrDefault();
			if (!Searching)
			{
				num = valueOrDefault;
				goto IL_002f;
			}
		}
		num = this.page;
		goto IL_002f;
		IL_002f:
		Page page2 = num;
		Page key;
		(Grid, TextBlock) value;
		foreach (KeyValuePair<Page, (Grid, TextBlock)> item in items)
		{
			item.Deconstruct(out key, out value);
			(Grid, TextBlock) tuple = value;
			Page page3 = key;
			tuple.Item2.FontWeight = ((page3 == page2) ? Kit.Semibold : Kit.Regular);
		}
		foreach (KeyValuePair<Page, (Grid, TextBlock)> resultItem in resultItems)
		{
			resultItem.Deconstruct(out key, out value);
			(Grid, TextBlock) tuple2 = value;
			Page page4 = key;
			tuple2.Item2.FontWeight = ((page4 == page2) ? Kit.Semibold : Kit.Regular);
		}
		if (!(Searching ? resultItems : items).TryGetValue(page2, out (Grid, TextBlock) value2))
		{
			if (Searching)
			{
				highlight.Opacity = 0.0;
			}
		}
		else
		{
			if (value2.Item1.ActualHeight == 0.0)
			{
				return;
			}
			double num2 = value2.Item1.TransformToVisual(sidebar).TransformPoint(new Point(0f, 0f)).Y - sidebar.Padding.Top;
			highlight.Opacity = 1.0;
			if (!animate)
			{
				highlightAt.Y = num2;
				return;
			}
			DoubleAnimationUsingKeyFrames doubleAnimationUsingKeyFrames = new DoubleAnimationUsingKeyFrames
			{
				EnableDependentAnimation = false
			};
			double y = highlightAt.Y - num2;
			double num3 = Math.Min(PageSpring.SettleTime(y, 0.0), 1.2);
			for (double num4 = 0.0; num4 <= num3; num4 += 1.0 / 60.0)
			{
				doubleAnimationUsingKeyFrames.KeyFrames.Add(new LinearDoubleKeyFrame
				{
					KeyTime = TimeSpan.FromSeconds(num4),
					Value = num2 + PageSpring.At(num4, y, 0.0).Offset
				});
			}
			doubleAnimationUsingKeyFrames.KeyFrames.Add(new LinearDoubleKeyFrame
			{
				KeyTime = TimeSpan.FromSeconds(num3 + 1.0 / 60.0),
				Value = num2
			});
			Storyboard.SetTarget(doubleAnimationUsingKeyFrames, highlightAt);
			Storyboard.SetTargetProperty(doubleAnimationUsingKeyFrames, "Y");
			Storyboard storyboard = new Storyboard();
			storyboard.Children.Add(doubleAnimationUsingKeyFrames);
			storyboard.Begin();
		}
	}

	private void ShowPage(Page target, bool animate)
	{
		page = target;
		MoveHighlight(animate);
		ShowHeader(target);
		if (!animate)
		{
			BuildPage(target, animate: false);
			return;
		}
		int built = pagesBuilt;
		Startup.NextFrame(delegate
		{
			Startup.NextFrame(delegate
			{
				if (page == target && pagesBuilt == built)
				{
					BuildPage(target, animate: true);
				}
			});
		});
	}

	private void BuildPage(Page target, bool animate)
	{
		pagesBuilt++;
		bool canKeep = !Picturing && tour == null;
		if (canKeep && builtPage.HasValue && builtPage.Value != target && builtEpoch == pagesEpoch)
		{
			KeepPage(builtPage.Value);
		}
		if (canKeep && cachedPages.TryGetValue(target, out CachedPage kept))
		{
			cachedPages.Remove(target);
			cacheOrder.Remove(target);
			binds.Clear();
			binds.AddRange(kept.Binds);
			spots.Clear();
			foreach (KeyValuePair<string, FrameworkElement> spot in kept.Spots)
			{
				spots[spot.Key] = spot.Value;
			}
			pageStack = kept.Stack;
			homeCard = kept.HomeCard;
			playerControls = kept.PlayerControls;
			mixer = kept.Mixer;
			tick = kept.Tick;
			aboutRecord = kept.AboutRecord;
		}
		else
		{
			binds.Clear();
			string[] pageSpots = PageSpots;
			foreach (string key in pageSpots)
			{
				spots.Remove(key);
			}
			homeCard = null;
			playerControls = null;
			mixer = null;
			tick = null;
			aboutRecord = null;
			pageStack = new StackPanel
			{
				Padding = new Thickness(20.0, 10.0, 20.0, 20.0)
			};
			UIElementCollection children = pageStack.Children;
			children.Add(target switch
			{
				Page.Home => HomePage(),
				Page.Island => IslandPage(),
				Page.General => GeneralPage(),
				Page.Sound => SoundPage(),
				Page.Taskbar => TaskbarPage(),
				Page.Lyrics => LyricsPage(),
				Page.BeatGlow => BeatGlowPage(),
				Page.LockScreen => LockScreenPage(),
				Page.Keys => KeysPage(),
				Page.Desktop => DesktopAndTaskbar(),
				Page.Displays => DisplaysPage(),
				Page.WallpaperEffects => WallpaperEffectsPage(),
				_ => LaterPage(null, null, null, null, null),
			});
		}
		builtPage = target;
		builtEpoch = pagesEpoch;
		scroller.Content = pageStack;
		scroller.ChangeView(null, 0.0, null, disableAnimation: true);
		if (animate)
		{
			pageStack.Opacity = 0.0;
			Kit.Fade(pageStack, 1.0);
		}
		Refresh();
		if (tour != null)
		{
			switch (target)
			{
			case Page.Island:
				TourSaw("openIsland");
				break;
			case Page.Desktop:
				TourSaw("openDesktop");
				break;
			case Page.Sound:
				TourSaw("openSound");
				break;
			case Page.Keys:
				TourSaw("keys");
				break;
			}
			After(0.25, ShowTourStep);
		}
		Seen(((App)Application.Current).MiniShown);
	}

	private void KeepPage(Page kept)
	{
		if (cachedPages.Remove(kept))
		{
			cacheOrder.Remove(kept);
		}
		cachedPages[kept] = new CachedPage(pageStack, new List<Action>(binds), new Dictionary<string, FrameworkElement>(spots), homeCard, playerControls, mixer, tick, aboutRecord);
		cacheOrder.Add(kept);
		while (cacheOrder.Count > KeptPages)
		{
			Page oldest = cacheOrder[0];
			cacheOrder.RemoveAt(0);
			cachedPages.Remove(oldest);
		}
	}

	private void DropPages()
	{
		cachedPages.Clear();
		cacheOrder.Clear();
		pagesEpoch++;
	}

	internal void Pose(Page target, string? spot = null)
	{
		ShowPage(target, animate: false);
		if (spot == null || !spots.TryGetValue(spot, out FrameworkElement part))
		{
			return;
		}
		After(0.2, delegate
		{
			if (SpotsFromTop.Contains(spot) && scroller.Content is UIElement visual)
			{
				double y = part.TransformToVisual(visual).TransformPoint(new Point(0f, 0f)).Y;
				scroller.ChangeView(null, Math.Clamp(y - 12.0, 0.0, scroller.ScrollableHeight), null, disableAnimation: true);
			}
			else
			{
				part.StartBringIntoView(new BringIntoViewOptions
				{
					VerticalAlignmentRatio = 0.5,
					AnimationDesired = false
				});
			}
		});
	}

	internal void PoseTour(int step, bool music = true)
	{
		tour = TourSteps(music);
		tourStep = Math.Clamp(step, 0, tour.Count - 1);
		tourDone = false;
		typedFor = (tourStep, false);
		typedCount = int.MaxValue;
		checkedStep = -1;
		michaelHopped = true;
		ShowTourStep();
	}

	internal bool PoseTourTakes(double x, double y)
	{
		return VisualTreeHelper.FindElementsInHostCoordinates(new Point(x, y), tourLayer).Any();
	}

	internal void PoseTourEnd()
	{
		tour = null;
		tourLayer.Children.Clear();
		tourLayer.Visibility = Visibility.Collapsed;
	}

	internal void Unhook()
	{
		App.StateChanged -= StateArrived;
		uiSettings.ColorValuesChanged -= SystemColorsChanged;
		((App)Application.Current).WatchPeaks(this, on: false);
		clock.Stop();
		typing?.Stop();
		bob?.Stop();
		tourSettle?.Stop();
	}

	private StackPanel DesktopAndTaskbar()
	{
		StackPanel obj = new StackPanel
		{
			Spacing = 14.0,
			Children = { (UIElement)DesktopPage() }
		};
		obj.Children.Add(ExcludedGroup());
		TextBlock textBlock = Kit.Text(L("Page.Taskbar"), 19.0, Kit.Bold, look.Label);
		textBlock.Margin = new Thickness(2.0, 10.0, 0.0, 0.0);
		obj.Children.Add(textBlock);
		obj.Children.Add(TaskbarPage());
		return obj;
	}

	private static double Aspect(DisplayInfo? d)
	{
		if ((object)d == null || d.Width <= 0 || d.Height <= 0)
		{
			return 1.7777777777777777;
		}
		return (double)d.Width / (double)d.Height;
	}

	private static string World()
	{
		List<DisplayInfo> displays = App.State.Displays;
		string value = ((displays != null) ? string.Join(",", displays.Select((DisplayInfo d) => $"{d.Id}:{d.Left},{d.Top},{d.Width}x{d.Height}@{d.Scale}{(d.Main ? "*" : "")}")) : "");
		return $"{App.State.Wallpaper}|{App.State.WallpaperSet?.Path}|{value}";
	}

	private string Song()
	{
		TrackState trackState = track;
		if ((object)trackState == null)
		{
			return "";
		}
		return $"{trackState.ArtworkKey}|{trackState.Track.Title}|{trackState.Track.Artist}|{trackState.Track.Playing}";
	}

	private PreviewPicture Example(string kind, string? part, double width, double height, string spot, Func<string>? extra = null)
	{
		bool song = kind != "wallpaperFx";
		PreviewPicture picture = new PreviewPicture(look, kind, part, width, height, () => $"{PreviewSignature.Of(s, kind)}|{World()}|{(song ? Song() : "")}|{App.State.Licence?.Status}|{extra?.Invoke()}", () => ((App)Application.Current).MiniShown)
		{
			Minutely = Previews.ShowsClock(kind, part)
		};
		binds.Add(picture.Refresh);
		Action<bool> seen = delegate
		{
			picture.Refresh();
		};
		bool watching = false;
		picture.Loaded += delegate
		{
			if (!watching)
			{
				WindowSeen += seen;
				watching = true;
			}
		};
		picture.Unloaded += delegate
		{
			if (watching)
			{
				WindowSeen -= seen;
				watching = false;
			}
		};
		spots[spot] = picture;
		picture.Unloaded += delegate
		{
			if (spots.TryGetValue(spot, out FrameworkElement value) && (object)value == picture)
			{
				spots.Remove(spot);
			}
		};
		return picture;
	}

	private Border GroupExample(string kind, string part, string spot)
	{
		double num = 355.0;
		return new Border
		{
			Padding = new Thickness(10.0, 10.0, 10.0, 6.0),
			Child = Example(kind, part, num, Math.Round(num / 2.2), spot)
		};
	}

	private PreviewPicture LockExample()
	{
		PreviewPicture picture = Example("lock", null, 375.0, Math.Round(375.0 / MainAspect), "lockPreview");
		binds.Add(delegate
		{
			picture.SetBox(375.0, Math.Round(375.0 / MainAspect));
		});
		return picture;
	}

	private Border LockClockExample()
	{
		return GroupExample("lock", "clock", "lockClockPreview");
	}

	private PreviewPicture DesktopClockExample()
	{
		double width = 355.0;
		PreviewPicture picture = Example("desktop", "clock", width, Height(), "desktopClockPreview");
		binds.Add(delegate
		{
			picture.SetBox(width, Height());
		});
		return picture;
		double Height()
		{
			return Math.Round(width / Aspect(ClockMonitors.Shown(s, Screens)));
		}
	}

	private PreviewPicture WallpaperFxExample()
	{
		PreviewPicture picture = Example("wallpaperFx", null, 375.0, Height(), "wallpaperFxPreview", () => App.State.Weather ?? "");
		picture.Fixture = delegate
		{
			if (!s.WallpaperSpan || (App.State.Displays?.Count ?? 0) <= 1)
			{
				return "wallpaperFx";
			}
			return ((App.State.Displays?.Count ?? 0) <= 2) ? ((!(FxMonitors.Choice(s) == "all")) ? "wallpaperFx-span-one" : "wallpaperFx-span") : "wallpaperFx-span3";
		};
		binds.Add(delegate
		{
			picture.SetBox(375.0, Height());
		});
		return picture;
		double Height()
		{
			List<DisplayInfo> list = App.State.Displays ?? new List<DisplayInfo>();
			double num = ((s.WallpaperSpan && list.Count > 1) ? DeskLayout.Aspect(DeskLayout.Rects(list)) : ((list.Count > 1) ? Aspect(FxMonitors.Shown(s, list)) : MainAspect));
			return Math.Round(Math.Max(375.0 / num, 93.75));
		}
	}

	private Border SearchField()
	{
		searchBox = new TextBox
		{
			Text = query,
			PlaceholderText = L("Search"),
			MinWidth = 0.0,
			MinHeight = 0.0,
			Padding = new Thickness(0.0),
			VerticalAlignment = VerticalAlignment.Center,
			FontFamily = Kit.Inter,
			FontSize = 12.5,
			BorderThickness = new Thickness(0.0),
			Background = new SolidColorBrush(Colors.Transparent),
			Foreground = look.Label,
			IsSpellCheckEnabled = false,
			IsTextPredictionEnabled = false,
			IsTextScaleFactorEnabled = false,
			UseSystemFocusVisuals = false
		};
		Plain(searchBox, look.Secondary);
		searchBox.TextChanged += delegate
		{
			if (!(searchBox.Text == query))
			{
				query = searchBox.Text;
				ShowSearch(layout: true);
			}
		};
		searchBox.PreviewKeyDown += delegate(object _, KeyRoutedEventArgs e)
		{
			if (e.Key == VirtualKey.Escape)
			{
				e.Handled = true;
				if (query.Length > 0)
				{
					ClearSearch();
				}
				else
				{
					this.CloseAsked?.Invoke();
				}
			}
			else if (e.Key == VirtualKey.Enter)
			{
				e.Handled = true;
				SettingsSearch.Hit hit = Found().FirstOrDefault();
				if ((object)hit != null)
				{
					OpenResult(hit);
				}
			}
		};
		FrameworkElement frameworkElement = Kit.Icon("magnifyingglass", 11.0, look.Secondary);
		frameworkElement.VerticalAlignment = VerticalAlignment.Center;
		searchCross = Kit.Tap(new Grid
		{
			Width = 16.0,
			Height = 16.0,
			VerticalAlignment = VerticalAlignment.Center,
			Background = new SolidColorBrush(Colors.Transparent),
			Children = { (UIElement)Kit.Icon("xmark.circle.fill", 11.0, look.Tertiary) }
		}, delegate
		{
			ClearSearch();
			searchBox.Focus(FocusState.Pointer);
		});
		ToolTipService.SetToolTip(searchCross, L("SearchClear"));
		searchCross.Visibility = ((query.Length <= 0) ? Visibility.Collapsed : Visibility.Visible);
		Grid grid = new Grid
		{
			ColumnSpacing = 6.0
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
		grid.Children.Add(frameworkElement);
		Grid.SetColumn(searchBox, 1);
		grid.Children.Add(searchBox);
		Grid.SetColumn(searchCross, 2);
		grid.Children.Add(searchCross);
		Border border = new Border();
		border.Height = 28.0;
		border.CornerRadius = new CornerRadius(8.0);
		border.Padding = new Thickness(9.0, 0.0, 6.0, 0.0);
		border.Margin = new Thickness(0.0, 0.0, 0.0, 8.0);
		border.Background = Look.Brush(look.Dark ? Look.White(0.08) : Look.Black(0.05));
		border.Child = grid;
		border.PointerPressed += delegate(object _, PointerRoutedEventArgs e)
		{
			e.Handled = true;
			searchBox.Focus(FocusState.Pointer);
		};
		return border;
	}

	private IReadOnlyList<SettingsSearch.Hit> Found()
	{
		if (Searching)
		{
			List<SettingsSearch.Hit> list = new List<SettingsSearch.Hit>();
			list.AddRange(SettingsSearch.Find(query).Where(delegate(SettingsSearch.Hit h)
			{
				bool flag = h.Place == "Wallpapers";
				if (!flag)
				{
					Page result;
					bool flag2 = Enum.TryParse<Page>(h.Place, out result) && (result != Page.Displays || ManyDisplays);
					if (flag2)
					{
						string row = h.Row;
						bool flag3 = ((row == "Mini.WallpaperFx.Span" || row == "Mini.WallpaperFx.Displays") ? true : false);
						flag2 = !flag3 || ManyDisplays || s.WallpaperSpan;
					}
					flag = flag2 && (!(h.Row == "Mini.WallpaperFx.ShowOn") || ManyDisplays);
				}
				return flag;
			}));
			return new global::_003C_003Ez__ReadOnlyList<SettingsSearch.Hit>(list);
		}
		return Array.Empty<SettingsSearch.Hit>();
	}

	private void ShowSearch(bool layout)
	{
		searchCross.Visibility = ((query.Length <= 0) ? Visibility.Collapsed : Visibility.Visible);
		bool searching = Searching;
		StackPanel stackPanel = listRows;
		Visibility visibility = (listBottom.Visibility = (searching ? Visibility.Collapsed : Visibility.Visible));
		stackPanel.Visibility = visibility;
		results.Visibility = ((!searching) ? Visibility.Collapsed : Visibility.Visible);
		results.Children.Clear();
		resultItems.Clear();
		if (searching)
		{
			IReadOnlyList<SettingsSearch.Hit> readOnlyList = Found();
			if (readOnlyList.Count == 0)
			{
				TextBlock textBlock = Kit.Text(L("NoResults"), 12.0, Kit.Regular, look.Tertiary);
				textBlock.HorizontalAlignment = HorizontalAlignment.Center;
				textBlock.Margin = new Thickness(0.0, 14.0, 0.0, 0.0);
				results.Children.Add(textBlock);
			}
			foreach (SettingsSearch.Hit item in readOnlyList)
			{
				results.Children.Add(ResultRow(item));
			}
		}
		if (layout && !(sidebar == null))
		{
			sidebar.UpdateLayout();
			if (!searching)
			{
				FitListRows();
			}
			MoveHighlight(animate: false);
		}
	}

	private Grid ResultRow(SettingsSearch.Hit hit)
	{
		bool flag = hit.Place == "Wallpapers";
		Page page = ((!flag) ? Enum.Parse<Page>(hit.Place) : Page.Home);
		Grid grid = new Grid
		{
			Height = highlight.Height,
			Padding = new Thickness(7.0, 0.0, 7.0, 0.0),
			ColumnSpacing = 8.0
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
		Border border = Kit.SettingIcon(look, flag ? "photo.on.rectangle.angled" : PageSymbol(page), 20.0);
		border.VerticalAlignment = VerticalAlignment.Center;
		grid.Children.Add(border);
		TextBlock textBlock = Kit.Text(flag ? L("Wallpapers") : L("Page." + page), 12.5, Kit.Regular, look.Label);
		textBlock.VerticalAlignment = VerticalAlignment.Center;
		Grid.SetColumn(textBlock, 1);
		grid.Children.Add(textBlock);
		if (flag)
		{
			FrameworkElement frameworkElement = Kit.Icon("arrow.up.right", 8.5, look.Tertiary);
			Grid.SetColumn(frameworkElement, 2);
			grid.Children.Add(frameworkElement);
		}
		else
		{
			resultItems[page] = (grid, textBlock);
		}
		return Kit.Tap(grid, delegate
		{
			OpenResult(hit);
		});
	}

	private void ClearSearch()
	{
		if (query.Length != 0)
		{
			query = "";
			searchBox.Text = "";
			ShowSearch(layout: true);
		}
	}

	internal bool SearchEscape()
	{
		if (query.Length == 0)
		{
			return false;
		}
		ClearSearch();
		return true;
	}

	private void OpenResult(SettingsSearch.Hit hit)
	{
		ClearSearch();
		if (base.IsTabStop)
		{
			Focus(FocusState.Programmatic);
		}
		if (hit.Place == "Wallpapers")
		{
			Command("open", null, "wallpapers");
			return;
		}
		Page page = Enum.Parse<Page>(hit.Place);
		if (this.page != page)
		{
			ShowPage(page, animate: true);
		}
		if (hit.Row != null)
		{
			RevealRow(page, hit.Row, 0);
		}
	}

	private void RevealRow(Page target, string key, int tries)
	{
		After((tries == 0) ? 0.12 : 0.1, delegate
		{
			if (page == target)
			{
				DependencyObject dependencyObject = ((builtPage == target) ? pageStack : null);
				if (dependencyObject != null && RowGroups.TryGetValue(key, out string value) && spots.TryGetValue(value, out FrameworkElement value2))
				{
					dependencyObject = value2;
				}
				TextBlock textBlock = ((dependencyObject != null) ? FindLabel(dependencyObject, SettingsSearch.Normalize(Strings.Get(key))) : null);
				if (textBlock == null || textBlock.ActualHeight == 0.0)
				{
					if (tries < 8)
					{
						RevealRow(target, key, tries + 1);
					}
				}
				else
				{
					var (grid, margin, corner) = RowOf(textBlock);
					((UIElement)(((object)grid) ?? ((object)textBlock))).StartBringIntoView(new BringIntoViewOptions
					{
						VerticalAlignmentRatio = 0.3,
						AnimationDesired = !Picturing
					});
					if (grid != null)
					{
						Flash(grid, margin, corner);
					}
				}
			}
		});
	}

	private static TextBlock? FindLabel(DependencyObject root, string wanted)
	{
		if (root is UIElement { Visibility: Visibility.Collapsed })
		{
			return null;
		}
		if (root is TextBlock textBlock && SettingsSearch.Normalize(textBlock.Text) == wanted)
		{
			return textBlock;
		}
		for (int i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
		{
			TextBlock textBlock2 = FindLabel(VisualTreeHelper.GetChild(root, i), wanted);
			if ((object)textBlock2 != null)
			{
				return textBlock2;
			}
		}
		return null;
	}

	private (Grid? Lit, Thickness Margin, double Corner) RowOf(TextBlock label)
	{
		if (VisualTreeHelper.GetParent(label) is StackPanel stackPanel)
		{
			int num = stackPanel.Children.IndexOf(label);
			if (num >= 0 && num + 1 < stackPanel.Children.Count && stackPanel.Children[num + 1] is Border { Child: Grid child })
			{
				return (Lit: child, Margin: new Thickness(0.0), Corner: 16.0);
			}
		}
		DependencyObject parent = VisualTreeHelper.GetParent(label);
		while (parent != null && parent != pageStack)
		{
			if (parent is Grid grid && grid.Background is SolidColorBrush)
			{
				return (Lit: grid, Margin: new Thickness(0.0 - grid.Padding.Left + 4.0, 2.0, 0.0 - grid.Padding.Right + 4.0, 2.0), Corner: 10.0);
			}
			if (parent is Border { Child: Grid child2, CornerRadius: { TopLeft: >=12.0 } } border2)
			{
				return (Lit: child2, Margin: new Thickness(0.0), Corner: border2.CornerRadius.TopLeft);
			}
			parent = VisualTreeHelper.GetParent(parent);
		}
		return (Lit: null, Margin: default(Thickness), Corner: 0.0);
	}

	private void Flash(Grid host, Thickness margin, double corner)
	{
		Color accent = look.Accent;
		Border glow = new Border
		{
			CornerRadius = new CornerRadius(corner),
			Margin = margin,
			Background = Look.Brush(Color.FromArgb((byte)Math.Round(255.0 * (look.Dark ? 0.24 : 0.14)), accent.R, accent.G, accent.B)),
			IsHitTestVisible = false,
			Opacity = 0.0
		};
		Grid.SetRowSpan(glow, Math.Max(1, host.RowDefinitions.Count));
		Grid.SetColumnSpan(glow, Math.Max(1, host.ColumnDefinitions.Count));
		Canvas.SetZIndex(glow, 100);
		host.Children.Add(glow);
		Kit.Fade(glow, 1.0, 0.2);
		After(1.4, delegate
		{
			Kit.Fade(glow, 0.0, 0.6);
			After(0.7, delegate
			{
				host.Children.Remove(glow);
			});
		});
	}

	internal bool PoseFocusSearch()
	{
		return searchBox.Focus(FocusState.Programmatic);
	}

	internal void PoseSearch(string typed, bool open = false)
	{
		query = typed;
		searchBox.Text = typed;
		ShowSearch(layout: true);
		if (open)
		{
			SettingsSearch.Hit hit = Found().FirstOrDefault();
			if ((object)hit != null)
			{
				OpenResult(hit);
			}
		}
	}

	private Grid PageHeader()
	{
		Grid grid = (pageHeader = new Grid
		{
			ColumnSpacing = 9.0,
			Margin = new Thickness(0.0, 0.0, 0.0, 8.0)
		});
		grid.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = GridLength.Auto
		});
		grid.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = new GridLength(1.0, GridUnitType.Star)
		});
		Grid grid2 = new Grid
		{
			VerticalAlignment = VerticalAlignment.Center
		};
		pageIcon = new Border
		{
			Width = 30.0,
			Height = 30.0,
			CornerRadius = new CornerRadius(9.0),
			Background = Look.Brush(look.AccentTint(look.Dark ? 0.22 : 0.11)),
			BorderBrush = Look.Brush(look.AccentTint(look.Dark ? 0.2 : 0.08)),
			BorderThickness = new Thickness(0.5),
			VerticalAlignment = VerticalAlignment.Center
		};
		grid2.Children.Add(pageIcon);
		grid2.Children.Add(BackButton());
		grid.Children.Add(grid2);
		pageTitle = Kit.Text("", 22.0, Kit.Bold, look.Label);
		Viewbox viewbox = new Viewbox
		{
			Stretch = Stretch.Uniform,
			StretchDirection = StretchDirection.DownOnly,
			HorizontalAlignment = HorizontalAlignment.Left,
			VerticalAlignment = VerticalAlignment.Center,
			Child = pageTitle
		};
		Grid.SetColumn(viewbox, 1);
		grid.Children.Add(viewbox);
		grid.SizeChanged += delegate
		{
			if (wayBack.Visibility == Visibility.Visible)
			{
				this.CaptionChanged?.Invoke();
			}
		};
		FitTitleRow();
		return grid;
	}

	internal static Page? ParentOf(Page p)
	{
		if (p == Page.WallpaperEffects)
		{
			return Page.Desktop;
		}
		return null;
	}

	private Border BackButton()
	{
		StackPanel stackPanel = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			Spacing = 4.0,
			VerticalAlignment = VerticalAlignment.Center
		};
		stackPanel.Children.Add(Kit.Icon("chevron.left", 10.5, look.Label));
		wayBackLabel = Kit.Text("", 12.5, Kit.Semibold, look.Label);
		wayBackLabel.VerticalAlignment = VerticalAlignment.Center;
		stackPanel.Children.Add(wayBackLabel);
		SolidColorBrush rest = look.PrimaryBrush(look.Dark ? 0.1 : 0.06);
		SolidColorBrush hover = look.PrimaryBrush(look.Dark ? 0.16 : 0.1);
		wayBack = new Border
		{
			Height = 28.0,
			Padding = new Thickness(7.0, 0.0, 10.0, 0.0),
			CornerRadius = new CornerRadius(8.0),
			Background = rest,
			BorderBrush = look.PrimaryBrush(look.Dark ? 0.06 : 0.08),
			BorderThickness = new Thickness(0.5),
			VerticalAlignment = VerticalAlignment.Center,
			Visibility = Visibility.Collapsed,
			Child = stackPanel
		};
		wayBack.PointerEntered += delegate
		{
			wayBack.Background = hover;
		};
		wayBack.PointerExited += delegate
		{
			wayBack.Background = rest;
		};
		wayBack.SizeChanged += delegate
		{
			this.CaptionChanged?.Invoke();
		};
		return Kit.Tap(wayBack, delegate
		{
			GoBack();
		});
	}

	internal bool GoBack()
	{
		Page? page = ParentOf(this.page);
		if (page.HasValue)
		{
			Page valueOrDefault = page.GetValueOrDefault();
			ShowPage(valueOrDefault, animate: true);
			return true;
		}
		return false;
	}

	internal IReadOnlyList<(double X, double Y, double W, double H)> TitleKept()
	{
		Border border = wayBack;
		if ((object)border == null || border.Visibility != Visibility.Visible || !(border.ActualWidth > 0.0) || border.XamlRoot == null)
		{
			return Array.Empty<(double, double, double, double)>();
		}
		try
		{
			Rect rect = BoundsIn(border);
			return new global::_003C_003Ez__ReadOnlySingleElementList<(double, double, double, double)>((rect.X, rect.Y, rect.Width, rect.Height));
		}
		catch (ArgumentException)
		{
			return Array.Empty<(double, double, double, double)>();
		}
	}

	internal void FitTitleRow(double height, double inset)
	{
		if (!(Math.Abs(height - rowHeight) < 0.01) || !(Math.Abs(inset - rowInset) < 0.01))
		{
			rowHeight = height;
			rowInset = inset;
			FitTitleRow();
		}
	}

	private void FitTitleRow()
	{
		if (pageHeader != null)
		{
			pageHeader.Height = rowHeight;
			pageHeader.Padding = new Thickness(22.0, 0.0, rowInset + 8.0, 0.0);
		}
		if (sideName != null)
		{
			sideName.Height = rowHeight;
		}
		TitleBarRow.Height = rowHeight;
		TitleBarRow.Margin = new Thickness(0.0, 0.0, rowInset, 0.0);
		if (listTop != null)
		{
			base.DispatcherQueue.TryEnqueue(Microsoft.UI.Dispatching.DispatcherQueuePriority.Low, FitListRows);
		}
	}

	private void ShowHeader(Page target)
	{
		pageTitle.Text = L("Page." + target);
		pageIcon.Child = Kit.Icon(PageSymbol(target), 16.0, Look.Brush(look.Accent));
		Page? page = ParentOf(target);
		bool hasValue = page.HasValue;
		if (page.HasValue)
		{
			Page valueOrDefault = page.GetValueOrDefault();
			wayBackLabel.Text = L("Page." + valueOrDefault);
			AutomationProperties.SetName(wayBack, string.Format(L("BackTo"), L("Page." + valueOrDefault)));
		}
		bool flag = wayBack.Visibility == Visibility.Visible;
		wayBack.Visibility = ((!hasValue) ? Visibility.Collapsed : Visibility.Visible);
		pageIcon.Visibility = (hasValue ? Visibility.Collapsed : Visibility.Visible);
		if (hasValue != flag)
		{
			base.DispatcherQueue.TryEnqueue(Microsoft.UI.Dispatching.DispatcherQueuePriority.Low, delegate
			{
				this.CaptionChanged?.Invoke();
			});
		}
	}

	private static string PageSymbol(Page p)
	{
		return p switch
		{
			Page.Home => "music.note", 
			Page.Island => "capsule.fill", 
			Page.LockScreen => "lock.fill", 
			Page.Desktop => "opticaldisc.fill", 
			Page.Lyrics => "quote.bubble.fill", 
			Page.Sound => "slider.vertical.3", 
			Page.Taskbar => "dock.rectangle", 
			Page.BeatGlow => "waveform", 
			Page.Keys => "keyboard.fill", 
			Page.Displays => "display", 
			Page.WallpaperEffects => "photo.fill", 
			_ => "gearshape.fill", 
		};
	}

	private void SoftTopEdge(Grid host, ScrollViewer cards)
	{
		edge = null;
		if (Picturing)
		{
			return;
		}
		try
		{
			Visual visual = ElementCompositionPreview.GetElementVisual(cards);
			Compositor compositor = visual.Compositor;
			CompositionVisualSurface surface = compositor.CreateVisualSurface();
			ExpressionAnimation expressionAnimation = compositor.CreateExpressionAnimation("v.Size");
			expressionAnimation.SetReferenceParameter("v", visual);
			surface.StartAnimation("SourceSize", expressionAnimation);
			CompositionSurfaceBrush compositionSurfaceBrush = compositor.CreateSurfaceBrush(surface);
			compositionSurfaceBrush.Stretch = CompositionStretch.None;
			compositionSurfaceBrush.HorizontalAlignmentRatio = 0f;
			compositionSurfaceBrush.VerticalAlignmentRatio = 0f;
			CompositionLinearGradientBrush compositionLinearGradientBrush = compositor.CreateLinearGradientBrush();
			compositionLinearGradientBrush.MappingMode = CompositionMappingMode.Absolute;
			compositionLinearGradientBrush.StartPoint = new Vector2(0f, 0f);
			compositionLinearGradientBrush.EndPoint = new Vector2(0f, 10f);
			compositionLinearGradientBrush.ColorStops.Add(compositor.CreateColorGradientStop(0f, Color.FromArgb(0, 0, 0, 0)));
			compositionLinearGradientBrush.ColorStops.Add(compositor.CreateColorGradientStop(1f, Color.FromArgb(byte.MaxValue, 0, 0, 0)));
			CompositionMaskBrush compositionMaskBrush = compositor.CreateMaskBrush();
			compositionMaskBrush.Source = compositionSurfaceBrush;
			compositionMaskBrush.Mask = compositionLinearGradientBrush;
			SpriteVisual sprite = compositor.CreateSpriteVisual();
			sprite.RelativeSizeAdjustment = Vector2.One;
			sprite.Brush = compositionMaskBrush;
			sprite.IsVisible = false;
			ElementCompositionPreview.SetElementChildVisual(host, sprite);
			edge = sprite;
			bool broken = false;
			cards.ViewChanged += delegate
			{
				bool flag = cards.VerticalOffset > 0.0 && !InView(lyricsPreview, cards);
				if (broken || flag == sprite.IsVisible)
				{
					return;
				}
				try
				{
					if (flag)
					{
						surface.SourceVisual = visual;
					}
					sprite.IsVisible = flag;
					visual.Opacity = ((!flag) ? 1 : 0);
					if (!flag)
					{
						surface.SourceVisual = null;
					}
				}
				catch (Exception ex2)
				{
					broken = true;
					sprite.IsVisible = false;
					visual.Opacity = 1f;
					Log.Warn("mini: the soft edge under the title stopped (" + ex2.GetType().Name + ")");
				}
			};
		}
		catch (Exception ex)
		{
			Log.Warn("mini: no soft edge under the title (" + ex.GetType().Name + ")");
		}
	}

	private static bool InView(FrameworkElement? e, ScrollViewer cards)
	{
		if (e == null || e.ActualHeight <= 0.0)
		{
			return false;
		}
		try
		{
			Rect rect = e.TransformToVisual(cards).TransformBounds(new Rect(0.0, 0.0, e.ActualWidth, e.ActualHeight));
			return rect.Bottom > 0.0 && rect.Top < cards.ViewportHeight;
		}
		catch (Exception)
		{
			return true;
		}
	}

	internal void PoseScroll(double y)
	{
		scroller.ChangeView(null, y, null, disableAnimation: true);
	}

	internal Rect PoseCards()
	{
		return scroller.TransformToVisual(this).TransformBounds(new Rect(0.0, 0.0, scroller.ActualWidth, scroller.ActualHeight));
	}

	internal Rect PoseTitle()
	{
		return BoundsIn(pageTitle);
	}

	internal Rect PoseSideName()
	{
		FrameworkElement frameworkElement = sideName;
		if ((object)frameworkElement == null)
		{
			return default(Rect);
		}
		return BoundsIn(frameworkElement);
	}

	private Rect BoundsIn(FrameworkElement e)
	{
		return e.TransformToVisual(this).TransformBounds(new Rect(0.0, 0.0, e.ActualWidth, e.ActualHeight));
	}

	private static string T(string key)
	{
		return Strings.Get("Tour." + key);
	}

	private List<TourStep> TourSteps(bool music)
	{
		List<TourStep> list = new List<TourStep>
		{
			new TourStep(null, T("Hi"), Melora.Ui.Mini.BuddyMood.Typing),
			new TourStep("nowPlaying", music ? T("Song") : T("SongIdle")),
			new TourStep("tiles", T("Tiles"), Melora.Ui.Mini.BuddyMood.Resting, "tile", T("TilesDone")),
			new TourStep("island", T("Island"), Melora.Ui.Mini.BuddyMood.Resting, "openIsland", T("IslandDone")),
			new TourStep("look", T("Look"), Melora.Ui.Mini.BuddyMood.Resting, "look", T("LookDone"), Page.Island),
			new TourStep("islandPages", T("IslandPages"), Melora.Ui.Mini.BuddyMood.Resting, null, null, Page.Island),
			new TourStep("desktop", TaskbarOffered ? T("Desktop") : T("DesktopNoTaskbar"), Melora.Ui.Mini.BuddyMood.Resting, "openDesktop", T("DesktopDone"))
		};
		if ((App.State.LiveTrouble != "unsupported" || s.DesktopStyle == "live") && App.State.Licence?.Status != "trialOver")
		{
			list.Add(new TourStep("liveStyle", (App.State.Licence?.Status == "trial") ? T("LiveTrial") : T("Live"), Melora.Ui.Mini.BuddyMood.Resting, "live", T("LiveDone"), Page.Desktop));
		}
		list.AddRange(new global::_003C_003Ez__ReadOnlyArray<TourStep>(new TourStep[6]
		{
			new TourStep("sound", T("Sound"), Melora.Ui.Mini.BuddyMood.Resting, "openSound", Bool("mixerTrayIconHidden") ? T("SoundDonePlain") : T("SoundDone")),
			new TourStep("links", (SaverBlocked == null) ? T("Links") : T("LinksNoSaver")),
			new TourStep("pages", T("Keys"), Melora.Ui.Mini.BuddyMood.Resting, "keys", T("KeysDone")),
			new TourStep("keySounds", T("KeySounds"), Melora.Ui.Mini.BuddyMood.Resting, "keySounds", T("KeySoundsDone"), Page.Keys),
			new TourStep("buddy", T("Buddy"), Melora.Ui.Mini.BuddyMood.Record, "buddy", T("BuddyDone"), Page.Keys),
			new TourStep("search", T("End"), Melora.Ui.Mini.BuddyMood.Celebrating)
		}));
		return list;
	}

	private void TourIfDue()
	{
		if (tour != null || TourSeen || tourClosedPending || App.State.Settings == null)
		{
			return;
		}
		if (page != Page.Home)
		{
			ShowPage(Page.Home, animate: false);
		}
		bool music = track != null;
		After(0.6, delegate
		{
			if (tour == null && !TourSeen && !tourClosedPending && ((App)Application.Current).MiniShown)
			{
				StartTour(music);
			}
		});
	}

	private void StartTour(bool music)
	{
		ClearSearch();
		tour = TourSteps(music);
		tourStep = 0;
		tourDone = false;
		typedFor = null;
		checkedStep = -1;
		michaelHopped = false;
		ShowTourStep();
	}

	private void TourSaw(string action)
	{
		if (tour == null || tourDone || tour[tourStep].Action != action)
		{
			return;
		}
		int index = tourStep;
		tourDone = true;
		ShowTourStep();
		After(1.8, delegate
		{
			if (tour != null && tourStep == index && tourDone)
			{
				NextTourStep();
			}
		});
	}

	private void NextTourStep()
	{
		if (tour != null)
		{
			tourDone = false;
			if (tourStep + 1 < tour.Count)
			{
				tourStep++;
				ShowTourStep();
			}
			else
			{
				FinishTour();
				((App)Application.Current).TourEnded(track != null);
			}
		}
	}

	private void FinishTour()
	{
		tour = null;
		tourClosedPending = true;
		typedFor = null;
		typing?.Stop();
		bob?.Stop();
		tourLayer.Children.Clear();
		tourLayer.Visibility = Visibility.Collapsed;
		((App)Application.Current).Send(new UiMessage
		{
			Type = "command",
			Name = "flag",
			Text = "miniTourSeen",
			Arg = 1.0
		});
	}

	private void ShowTourStep()
	{
		if (tour == null)
		{
			return;
		}
		TourStep step = tour[tourStep];
		if (checkedStep != tourStep)
		{
			Page? page = step.On;
			if (page.HasValue)
			{
				Page valueOrDefault = page.GetValueOrDefault();
				if (this.page != valueOrDefault)
				{
					ShowPage(valueOrDefault, animate: true);
					return;
				}
			}
		}
		bool num = checkedStep != tourStep;
		checkedStep = tourStep;
		bool flag = num && !tourDone;
		if (flag)
		{
			flag = step.Action switch
			{
				"openIsland" => this.page == Page.Island, 
				"openDesktop" => this.page == Page.Desktop, 
				"live" => s.DesktopStyle == "live" && s.DesktopTurntable, 
				"openSound" => this.page == Page.Sound, 
				"keys" => this.page == Page.Keys, 
				"keySounds" => s.KeySounds, 
				"buddy" => s.SpeedShown, 
				_ => false, 
			};
		}
		if (flag)
		{
			tourDone = true;
		}
		if (step.Spot != null && spots.TryGetValue(step.Spot, out FrameworkElement part) && part.XamlRoot != null)
		{
			part.StartBringIntoView(new BringIntoViewOptions
			{
				VerticalAlignmentRatio = 0.5,
				AnimationDesired = true
			});
			After(0.35, delegate
			{
				DrawTour(step, part);
			});
		}
		else
		{
			DrawTour(step, null);
		}
	}

	private void TourResized()
	{
		if (tour == null || tourLayer.Visibility != Visibility.Visible)
		{
			return;
		}
		TourStep tourStep = tour[this.tourStep];
		DrawTour(tourStep, (tourStep.Spot != null && spots.TryGetValue(tourStep.Spot, out FrameworkElement value) && value.XamlRoot != null) ? value : null);
		if (tourSettle == null)
		{
			tourSettle = Microsoft.UI.Dispatching.DispatcherQueue.GetForCurrentThread().CreateTimer();
			tourSettle.Interval = TimeSpan.FromSeconds(0.3);
			tourSettle.IsRepeating = false;
			tourSettle.Tick += delegate(Microsoft.UI.Dispatching.DispatcherQueueTimer t, object _)
			{
				t.Stop();
				ShowTourStep();
			};
		}
		tourSettle.Stop();
		tourSettle.Start();
	}

	private void DrawTour(TourStep step, FrameworkElement? part)
	{
		SolidColorBrush clear;
		if (tour != null)
		{
			double actualWidth = root.ActualWidth;
			double actualHeight = root.ActualHeight;
			tourLayer.Children.Clear();
			tourLayer.Visibility = Visibility.Visible;
			Rect? rect = null;
			if (part != null)
			{
				Rect rect2 = part.TransformToVisual(root).TransformBounds(new Rect(0.0, 0.0, part.ActualWidth, part.ActualHeight));
				rect = new Rect(rect2.X - 6.0, rect2.Y - 6.0, rect2.Width + 12.0, rect2.Height + 12.0);
			}
			GeometryGroup geometryGroup = new GeometryGroup
			{
				FillRule = FillRule.EvenOdd
			};
			geometryGroup.Children.Add(new RectangleGeometry
			{
				Rect = new Rect(0.0, 0.0, actualWidth, actualHeight)
			});
			if (rect.HasValue)
			{
				Rect valueOrDefault = rect.GetValueOrDefault();
				geometryGroup.Children.Add(RoundedRect(valueOrDefault, 18.0));
			}
			tourLayer.Children.Add(new Microsoft.UI.Xaml.Shapes.Path
			{
				Data = geometryGroup,
				Fill = Look.Brush(Look.Black(0.55)),
				IsHitTestVisible = false
			});
			clear = Look.Brush(Colors.Transparent);
			if (rect.HasValue)
			{
				Rect valueOrDefault2 = rect.GetValueOrDefault();
				double bw = Math.Max(0.0, valueOrDefault2.X);
				double num = Math.Max(0.0, valueOrDefault2.Y);
				double num2 = Math.Min(actualWidth, valueOrDefault2.X + valueOrDefault2.Width);
				double num3 = Math.Min(actualHeight, valueOrDefault2.Y + valueOrDefault2.Height);
				Band(0.0, 0.0, actualWidth, num);
				Band(0.0, num3, actualWidth, actualHeight - num3);
				Band(0.0, num, bw, num3 - num);
				Band(num2, num, actualWidth - num2, num3 - num);
			}
			else
			{
				Band(0.0, 0.0, actualWidth, actualHeight);
			}
			Canvas canvas = new Canvas();
			if (rect.HasValue)
			{
				Rect valueOrDefault3 = rect.GetValueOrDefault();
				Border border = new Border
				{
					Width = valueOrDefault3.Width,
					Height = valueOrDefault3.Height,
					CornerRadius = new CornerRadius(18.0),
					BorderBrush = Look.Brush(Look.White(tourDone ? 0.95 : 0.7)),
					BorderThickness = new Thickness(tourDone ? 2.5 : 1.5),
					IsHitTestVisible = false
				};
				Canvas.SetLeft(border, valueOrDefault3.X);
				Canvas.SetTop(border, valueOrDefault3.Y);
				canvas.Children.Add(border);
			}
			int num4;
			if (rect.HasValue)
			{
				Rect valueOrDefault4 = rect.GetValueOrDefault();
				num4 = ((valueOrDefault4.Y + valueOrDefault4.Height / 2.0 < actualHeight / 2.0) ? 1 : 0);
			}
			else
			{
				num4 = 1;
			}
			bool flag = (byte)num4 != 0;
			double num5 = Math.Max(0.0, Math.Min(actualWidth - 28.0, 390.0));
			double length = ((!rect.HasValue) ? ((actualWidth - num5) / 2.0) : Math.Min(Math.Max(rect.GetValueOrDefault().X - 4.0, 14.0), actualWidth - num5 - 14.0));
			Grid grid = MichaelSays(step, rect.HasValue && flag, num5);
			grid.Measure(new Size(num5, actualHeight));
			double height = grid.DesiredSize.Height;
			double num6;
			if (rect.HasValue)
			{
				Rect valueOrDefault5 = rect.GetValueOrDefault();
				num6 = (flag ? (valueOrDefault5.Y + valueOrDefault5.Height + 10.0) : (valueOrDefault5.Y - 10.0 - height));
			}
			else
			{
				num6 = (actualHeight - height) / 2.0;
			}
			double value = num6;
			Canvas.SetLeft(grid, length);
			Canvas.SetTop(grid, Math.Clamp(value, 8.0, Math.Max(8.0, actualHeight - height - 8.0)));
			canvas.Children.Add(grid);
			tourLayer.Children.Add(canvas);
		}
		void Band(double x, double y, double num7, double bh)
		{
			if (!(num7 <= 0.0) && !(bh <= 0.0))
			{
				tourLayer.Children.Add(new Rectangle
				{
					Width = num7,
					Height = bh,
					Fill = clear,
					HorizontalAlignment = HorizontalAlignment.Left,
					VerticalAlignment = VerticalAlignment.Top,
					Margin = new Thickness(x, y, 0.0, 0.0)
				});
			}
		}
	}

	private Grid MichaelSays(TourStep step, bool lookUp, double width)
	{
		bool flag = tourStep == tour.Count - 1;
		bool flag2 = step.Action != null && !tourDone;
		string text = (tourDone ? (step.Done ?? step.Text) : step.Text);
		Grid grid = new Grid
		{
			Width = width,
			ColumnSpacing = 8.0
		};
		grid.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = GridLength.Auto
		});
		grid.ColumnDefinitions.Add(new ColumnDefinition());
		Grid item = Keycap.Make(Keycap.Graphite, 54.0, tourDone ? Melora.Ui.Mini.BuddyMood.Celebrating : step.Mood, new Point(1.2, lookUp ? (-1.2) : 0.6));
		Grid glow = new Grid
		{
			Width = 54.0,
			Height = 54.0
		};
		(double, double)[] array = new(double, double)[3]
		{
			(4.5, 0.035),
			(3.0, 0.06),
			(1.5, 0.09)
		};
		for (int i = 0; i < array.Length; i++)
		{
			var (num, a) = array[i];
			glow.Children.Add(new Border
			{
				Margin = new Thickness(0.0 - num),
				CornerRadius = new CornerRadius(12.959999999999999 + num),
				Background = Look.Brush(Look.White(a))
			});
		}
		glow.Children.Add(item);
		TranslateTransform translateTransform = new TranslateTransform();
		glow.RenderTransform = translateTransform;
		Grid grid2 = new Grid
		{
			VerticalAlignment = VerticalAlignment.Bottom,
			Children = { (UIElement)glow }
		};
		bool num2 = !michaelHopped;
		michaelHopped = true;
		grid.Children.Add(grid2);
		bob?.Stop();
		DoubleAnimation a2 = new DoubleAnimation
		{
			From = 0.0,
			To = (tourDone ? (-6) : (-2)),
			Duration = TimeSpan.FromSeconds(Math.PI / (tourDone ? 7.0 : 2.4) / 2.0),
			AutoReverse = true,
			RepeatBehavior = RepeatBehavior.Forever,
			EasingFunction = new SineEase
			{
				EasingMode = EasingMode.EaseOut
			}
		};
		Storyboard.SetTarget(a2, translateTransform);
		Storyboard.SetTargetProperty(a2, "Y");
		Storyboard bobbing = new Storyboard();
		bobbing.Children.Add(a2);
		bob = bobbing;
		if (!num2)
		{
			bobbing.Begin();
		}
		else
		{
			HopIn(grid2, delegate
			{
				if (!(bob != bobbing))
				{
					TranslateTransform translateTransform2 = new TranslateTransform();
					glow.RenderTransform = translateTransform2;
					Storyboard.SetTarget(a2, translateTransform2);
					bobbing.Begin();
				}
			});
		}
		StackPanel stackPanel = new StackPanel
		{
			Spacing = 9.0,
			Padding = new Thickness(12.0)
		};
		if (flag2)
		{
			stackPanel.Children.Add(Mark(T("TryIt"), "hand.point.up.left.fill", KeysAccent, 0.14));
		}
		else if (tourDone)
		{
			stackPanel.Children.Add(Mark(T("Done"), "checkmark.circle.fill", Look.Rgba(0.2, 0.84, 0.4), 0.16));
		}
		TextBlock words = Kit.Text("", 12.5, Kit.Regular, Look.Brush(Look.Black(0.85)), wrap: true);
		TextBlock item2 = Kit.Text(text, 12.5, Kit.Regular, Look.Brush(Colors.Transparent), wrap: true);
		Grid grid3 = new Grid();
		grid3.Children.Add(item2);
		grid3.Children.Add(words);
		stackPanel.Children.Add(grid3);
		Grid grid4 = new Grid
		{
			ColumnSpacing = 8.0
		};
		grid4.ColumnDefinitions.Add(new ColumnDefinition());
		grid4.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = GridLength.Auto
		});
		grid4.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = GridLength.Auto
		});
		TextBlock textBlock = Kit.Text(string.Format(T("Of"), tourStep + 1, tour.Count), 10.5, Kit.Medium, Look.Brush(Look.Black(0.4)));
		textBlock.VerticalAlignment = VerticalAlignment.Center;
		Typography.SetNumeralAlignment(textBlock, FontNumeralAlignment.Tabular);
		grid4.Children.Add(textBlock);
		if (!flag)
		{
			TextBlock textBlock2 = Kit.Text(T("SkipTour"), 11.0, Kit.Regular, Look.Brush(Look.Black(0.45)));
			textBlock2.VerticalAlignment = VerticalAlignment.Center;
			Border border = Kit.Tap(new Border
			{
				Child = textBlock2
			}, FinishTour);
			Grid.SetColumn(border, 1);
			grid4.Children.Add(border);
		}
		TextBlock textBlock3 = Kit.Text(flag ? T("LetsGo") : (flag2 ? T("SkipStep") : T("Next")), 12.0, Kit.Semibold, flag2 ? Look.Brush(Look.Black(0.6)) : Look.Brush(Colors.White));
		textBlock3.VerticalAlignment = VerticalAlignment.Center;
		Border border2 = Kit.Tap(new Border
		{
			Height = 26.0,
			Padding = new Thickness(14.0, 0.0, 14.0, 0.0),
			CornerRadius = new CornerRadius(13.0),
			Background = Look.Brush(Look.Black(flag2 ? 0.08 : 0.85)),
			Child = textBlock3
		}, NextTourStep);
		Grid.SetColumn(border2, 2);
		grid4.Children.Add(border2);
		stackPanel.Children.Add(grid4);
		Grid grid5 = new Grid
		{
			VerticalAlignment = VerticalAlignment.Bottom
		};
		grid5.Children.Add(Bubble());
		grid5.Children.Add(stackPanel);
		Grid.SetColumn(grid5, 1);
		grid.Children.Add(grid5);
		typing?.Stop();
		(int, bool) tuple2 = (tourStep, tourDone);
		(int, bool)? tuple3 = typedFor;
		(int, bool) tuple4 = tuple2;
		bool hasValue = tuple3.HasValue;
		if (!hasValue)
		{
			goto IL_07d5;
		}
		if (hasValue)
		{
			(int, bool) valueOrDefault = tuple3.GetValueOrDefault();
			if (valueOrDefault.Item1 != tuple4.Item1 || valueOrDefault.Item2 != tuple4.Item2)
			{
				goto IL_07d5;
			}
		}
		int num3 = Math.Min(typedCount, text.Length);
		goto IL_07ee;
		IL_07ee:
		int shown = num3;
		typedFor = tuple2;
		typedCount = shown;
		words.Text = text.Substring(0, shown);
		typing = Microsoft.UI.Dispatching.DispatcherQueue.GetForCurrentThread().CreateTimer();
		typing.Interval = TimeSpan.FromMilliseconds(16L);
		typing.Tick += delegate(Microsoft.UI.Dispatching.DispatcherQueueTimer t, object _)
		{
			shown = Math.Min(text.Length, shown + 1);
			typedCount = shown;
			words.Text = text.Substring(0, shown);
			if (shown >= text.Length)
			{
				t.Stop();
			}
		};
		if (shown < text.Length)
		{
			typing.Start();
		}
		return grid;
		IL_07d5:
		num3 = 0;
		goto IL_07ee;
	}

	private static Border Mark(string title, string sf, Color color, double wash)
	{
		StackPanel stackPanel = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			Spacing = 4.0
		};
		stackPanel.Children.Add(Kit.Icon(sf, 9.0, Look.Brush(color)));
		stackPanel.Children.Add(Kit.Text(title, 10.0, Kit.Bold, Look.Brush(color)));
		return new Border
		{
			CornerRadius = new CornerRadius(8.0),
			Padding = new Thickness(7.0, 2.5, 7.0, 2.5),
			Background = Look.Brush(Color.FromArgb((byte)Math.Round(wash * 255.0), color.R, color.G, color.B)),
			HorizontalAlignment = HorizontalAlignment.Left,
			Child = stackPanel
		};
	}

	private static void HopIn(FrameworkElement e, Action? up = null)
	{
		CompositeTransform t = new CompositeTransform();
		e.RenderTransform = t;
		e.RenderTransformOrigin = new Point(0.5, 1.0);
		double settle = Math.Min(HopSpring.SettleTime(1.0, 0.0), 1.6);
		Pose(1.0);
		Stopwatch clock = Stopwatch.StartNew();
		Microsoft.UI.Dispatching.DispatcherQueueTimer dispatcherQueueTimer = Microsoft.UI.Dispatching.DispatcherQueue.GetForCurrentThread().CreateTimer();
		dispatcherQueueTimer.Interval = TimeSpan.FromMilliseconds(16L);
		dispatcherQueueTimer.IsRepeating = true;
		dispatcherQueueTimer.Tick += delegate(Microsoft.UI.Dispatching.DispatcherQueueTimer tm, object _)
		{
			double num = clock.Elapsed.TotalSeconds - 0.15;
			if (num < settle)
			{
				Pose(Left(num));
			}
			else
			{
				tm.Stop();
				e.RenderTransform = null;
				e.Opacity = 1.0;
				up?.Invoke();
			}
		};
		dispatcherQueueTimer.Start();
		static double Left(double s)
		{
			if (!(s <= 0.0))
			{
				return HopSpring.At(s, 1.0, 0.0).Offset;
			}
			return 1.0;
		}
		void Pose(double left)
		{
			CompositeTransform compositeTransform = t;
			double scaleX = (t.ScaleY = 1.0 - 0.8 * left);
			compositeTransform.ScaleX = scaleX;
			t.TranslateY = 30.0 * left;
			e.Opacity = Math.Clamp(1.0 - left, 0.0, 1.0);
		}
	}

	private static PathGeometry RoundedRect(Rect r, double radius)
	{
		double num = Math.Min(radius, Math.Min(r.Width, r.Height) / 2.0);
		Size size = new Size(num, num);
		PathFigure pathFigure = new PathFigure
		{
			StartPoint = new Point(r.X + num, r.Y),
			IsClosed = true,
			IsFilled = true
		};
		pathFigure.Segments.Add(new LineSegment
		{
			Point = new Point(r.X + r.Width - num, r.Y)
		});
		pathFigure.Segments.Add(new ArcSegment
		{
			Point = new Point(r.X + r.Width, r.Y + num),
			Size = size,
			SweepDirection = SweepDirection.Clockwise
		});
		pathFigure.Segments.Add(new LineSegment
		{
			Point = new Point(r.X + r.Width, r.Y + r.Height - num)
		});
		pathFigure.Segments.Add(new ArcSegment
		{
			Point = new Point(r.X + r.Width - num, r.Y + r.Height),
			Size = size,
			SweepDirection = SweepDirection.Clockwise
		});
		pathFigure.Segments.Add(new LineSegment
		{
			Point = new Point(r.X + num, r.Y + r.Height)
		});
		pathFigure.Segments.Add(new ArcSegment
		{
			Point = new Point(r.X, r.Y + r.Height - num),
			Size = size,
			SweepDirection = SweepDirection.Clockwise
		});
		pathFigure.Segments.Add(new LineSegment
		{
			Point = new Point(r.X, r.Y + num)
		});
		pathFigure.Segments.Add(new ArcSegment
		{
			Point = new Point(r.X + num, r.Y),
			Size = size,
			SweepDirection = SweepDirection.Clockwise
		});
		return new PathGeometry
		{
			Figures = { pathFigure }
		};
	}

	public static Grid Bubble()
	{
		return new Grid
		{
			Children = 
			{
				(UIElement)new Border
				{
					CornerRadius = new CornerRadius(14.0),
					Background = Look.Brush(Colors.White)
				},
				(UIElement)new Polygon
				{
					Points = 
					{
						new Point(2f, 0f),
						new Point(-7f, 13f),
						new Point(9f, 10f)
					},
					Fill = Look.Brush(Colors.White),
					VerticalAlignment = VerticalAlignment.Bottom,
					HorizontalAlignment = HorizontalAlignment.Left,
					Margin = new Thickness(0.0, 0.0, 0.0, 9.0),
					Height = 13.0
				}
			}
		};
	}

	private void After(double seconds, Action action)
	{
		Microsoft.UI.Dispatching.DispatcherQueueTimer t = Microsoft.UI.Dispatching.DispatcherQueue.GetForCurrentThread().CreateTimer();
		t.Interval = TimeSpan.FromSeconds(seconds);
		t.IsRepeating = false;
		t.Tick += delegate
		{
			t.Stop();
			action();
		};
		t.Start();
	}

	private StackPanel WallpaperEffectsPage()
	{
		StackPanel stackPanel = new StackPanel
		{
			Spacing = 14.0
		};
		stackPanel.Children.Add(WallpaperFxExample());
		Grid grid = SwitchRow(L("WallpaperFx.Parallax"), L("WallpaperFx.ParallaxDetail"), "cursorarrow.motionlines", () => s.WallpaperParallax, delegate(bool v)
		{
			s.WallpaperParallax = v;
		});
		StackPanel stackPanel2 = SliderRow(L("WallpaperFx.Amount"), "arrow.up.left.and.arrow.down.right", () => Looks.ParallaxAmount(s), () => $"{Math.Round(Looks.ParallaxAmount(s) * 100.0)}%", delegate(double t)
		{
			Change(delegate(MeloraSettings x)
			{
				x.WallpaperParallaxAmount = Math.Round(Math.Clamp(t, 0.0, 1.0), 2);
			});
		}, L("WallpaperFx.Subtle"), L("WallpaperFx.Strong"));
		StackPanel motion = Kit.Group(look, L("WallpaperFx.Motion"), L("WallpaperFx.MotionCaption"), grid, ShownWhen(Rows(Kit.Divider(look), stackPanel2), () => s.WallpaperParallax));
		stackPanel.Children.Add(motion);
		spots["wallpaperFx"] = motion;
		motion.Unloaded += delegate
		{
			if (spots.TryGetValue("wallpaperFx", out FrameworkElement value) && (object)value == motion)
			{
				spots.Remove("wallpaperFx");
			}
		};
		Grid grid2 = SwitchRow(L("WallpaperFx.Weather"), L("WallpaperFx.WeatherDetail"), "cloud.rain.fill", () => s.WallpaperWeather, delegate(bool v)
		{
			s.WallpaperWeather = v;
		});
		TextBlock note = Kit.Text("", 11.0, Kit.Regular, look.Secondary, wrap: true);
		note.Margin = new Thickness(12.0, 9.0, 12.0, 4.0);
		binds.Add(delegate
		{
			note.Text = ((!s.Weather) ? L("WallpaperFx.WeatherOff") : L("WallpaperFx.WeatherUnknown"));
		});
		Grid grid3 = Kit.LinkRow(look, L("WallpaperFx.WeatherLink"), null, "cloud.sun.fill", delegate
		{
			ShowPage(Page.Island, animate: true);
			RevealRow(Page.Island, "Mini.Island.Weather", 0);
		});
		stackPanel.Children.Add(Kit.Group(look, L("WallpaperFx.WeatherGroup"), null, grid2, ShownWhen(Rows(Kit.Divider(look), note, grid3), () => s.WallpaperWeather && WeatherMissing)));
		Grid grid4 = SwitchRow(L("WallpaperFx.Span"), L("WallpaperFx.SpanDetail"), "display", () => s.WallpaperSpan, delegate(bool v)
		{
			s.WallpaperSpan = v;
		}, delegate
		{
			string text = (s.WallpaperSpan ? null : SpanFuse);
			string text2 = ((text == "set") ? L("WallpaperFx.SpanFuse") : ((!(text == "changed")) ? L("WallpaperFx.SpanDetail") : L("WallpaperFx.SpanChanged")));
			return Kit.NoLoneWord(text2);
		});
		StackPanel displays = Kit.Group(look, L("WallpaperFx.Displays"), null, ShownWhen(Rows(FxShowOnRow(), Kit.Divider(look)), () => ManyDisplays), grid4);
		stackPanel.Children.Add(ShownWhen(displays, () => ManyDisplays || s.WallpaperSpan));
		spots["wallpaperFxDisplays"] = displays;
		displays.Unloaded += delegate
		{
			if (spots.TryGetValue("wallpaperFxDisplays", out FrameworkElement value) && (object)value == displays)
			{
				spots.Remove("wallpaperFxDisplays");
			}
		};
		return stackPanel;
	}

	private Grid FxShowOnRow()
	{
		TextBlock label = Kit.Text("", 11.5, Kit.Regular, look.Label);
		label.MaxWidth = 150.0;
		label.TextTrimming = TextTrimming.CharacterEllipsis;
		Border pill = PopUp(label);
		Grid result = Kit.Row(look, L("WallpaperFx.ShowOn"), L("WallpaperFx.ShowOnDetail"), "display", pill);
		Kit.Tap(pill, delegate
		{
			IReadOnlyList<DisplayInfo> screens = Screens;
			IReadOnlyList<string> readOnlyList = ScreenNames(screens);
			bool flag = All();
			DisplayInfo displayInfo = (flag ? null : FxMonitors.Shown(s, screens));
			MenuFlyout menu = new MenuFlyout();
			for (int i = 0; i < screens.Count; i++)
			{
				Item(DisplayChoice.ValueOf(screens[i]), readOnlyList[i], (object)screens[i] == displayInfo, menu);
			}
			menu.Items.Add(new MenuFlyoutSeparator());
			Item("all", L("Displays.All"), flag, menu);
			menu.Closed += delegate
			{
				this.MenuClosed?.Invoke();
			};
			menu.ShowAt(pill);
		});
		binds.Add(delegate
		{
			TextBlock textBlock = label;
			object text;
			if (!All())
			{
				DisplayInfo displayInfo = FxMonitors.Shown(s, Screens);
				text = (((object)displayInfo != null) ? (ScreenName(displayInfo.Id) ?? "") : L("Island.MonitorMain"));
			}
			else
			{
				text = L("Displays.All");
			}
			textBlock.Text = (string)text;
		});
		return result;
		bool All()
		{
			return FxMonitors.Choice(s) == "all";
		}
		void Item(string value, string text, bool ticked, MenuFlyout menu)
		{
			ToggleMenuFlyoutItem toggleMenuFlyoutItem = new ToggleMenuFlyoutItem
			{
				Text = text,
				IsChecked = ticked
			};
			toggleMenuFlyoutItem.Click += delegate
			{
				if (!ticked)
				{
					Change(delegate(MeloraSettings x)
					{
						x.WallpaperFxMonitor = value;
					});
				}
			};
			menu.Items.Add(toggleMenuFlyoutItem);
		}
	}

	private Grid WallpaperFxLink()
	{
		return Kit.LinkRow(look, L("Desktop.WallpaperFx"), L("Desktop.WallpaperFxDetail"), "photo.fill", delegate
		{
			ShowPage(Page.WallpaperEffects, animate: true);
		});
	}

	private static string TB(string key)
	{
		return Strings.Get("Taskbar." + key);
	}

	private static Slot StateSlot(Func<MeloraSettings, TaskbarLookSetting> pick)
	{
		return new Slot((MeloraSettings x) => pick(x).Mode, delegate(MeloraSettings x, string v)
		{
			pick(x).Mode = v;
		}, (MeloraSettings x) => pick(x).Color, delegate(MeloraSettings x, string v)
		{
			pick(x).Color = v;
		});
	}

	private StackPanel TaskbarPage()
	{
		int build = Environment.OSVersion.Version.Build;
		TaskbarEngine taskbarEngine = TaskbarSupport.EngineFor(build);
		if (taskbarEngine == TaskbarEngine.Xaml && !XamlTaskbar.DllPresent)
		{
			// Fall back to the accent engine (see TaskbarController): the options stay
			// usable; only XAML-only touches (hide-line below) drop out.
			taskbarEngine = TaskbarEngine.Accent;
		}
		bool flag = PosedConflicts != null || PosedDark.HasValue;
		string text = TaskbarSupport.Reason(build);
		string reason = (text != null) ? Strings.Get(text) : null;
		IReadOnlyList<string> readOnlyList = PosedConflicts;
		if (readOnlyList == null)
		{
			if (reason != null || flag)
			{
				IReadOnlyList<string> readOnlyList2 = Array.Empty<string>();
				readOnlyList = readOnlyList2;
			}
			else
			{
				readOnlyList = TaskbarConflicts.Find();
			}
		}
		IReadOnlyList<string> readOnlyList3 = readOnlyList;
		bool flag2 = TaskbarSupport.CanHideLine(build) && XamlTaskbar.DllPresent;
		StackPanel stackPanel = new StackPanel
		{
			Spacing = 14.0
		};
		Border border = PageSwitch(TB("Switch"), TB("SwitchDetail"), "dock.rectangle", () => s.Taskbar.Enabled, delegate(bool v)
		{
			s.Taskbar.Enabled = v;
		});
		stackPanel.Children.Add(border);
		if (reason != null)
		{
			border.IsHitTestVisible = false;
			border.Opacity = 0.45;
			stackPanel.Children.Add(Notice("exclamationmark.circle.fill", reason, null));
		}
		stackPanel.Children.Add(ShownWhen(Notice("checkmark.shield.fill", TB("FuseNote"), Look.Orange), () => FuseTripped && !s.Taskbar.Enabled));
		if (taskbarEngine == TaskbarEngine.Xaml)
		{
			stackPanel.Children.Add(ShownWhen(Notice("exclamationmark.circle.fill", TB("DarkOnLight11"), null), () => s.Taskbar.Enabled && DarkLookOnLightWindows()));
		}
		else
		{
			stackPanel.Children.Add(ShownWhen(Notice("exclamationmark.triangle.fill", TB("DarkOnLight"), Look.Orange), () => s.Taskbar.Enabled && DarkLookOnLightWindows()));
		}
		stackPanel.Children.Add(ShownWhen(Notice("exclamationmark.triangle.fill", TB("CantChange"), Look.Orange), () => Bool("taskbarCantChange") && s.Taskbar.Enabled));
		if (readOnlyList3.Count > 0)
		{
			TextBlock detailText;
			Grid grid = Kit.Row(look, "", null, "exclamationmark.triangle.fill", null, out detailText);
			StackPanel obj = (StackPanel)grid.Children[1];
			obj.Children.Clear();
			obj.Children.Add(Kit.Text(string.Format(TB("Conflict"), string.Join(", ", readOnlyList3)), 12.0, Kit.Regular, look.Label, wrap: true));
			obj.Margin = new Thickness(0.0, 9.0, 6.0, 9.0);
			stackPanel.Children.Add(Kit.Group(look, null, null, grid, Kit.Divider(look), SwitchRow(TB("UseAnyway"), TB("UseAnywayDetail"), "checkmark.seal", () => s.Taskbar.AllowWithMods, delegate(bool v)
			{
				s.Taskbar.AllowWithMods = v;
			})));
		}
		StackPanel rest = new StackPanel
		{
			Spacing = 14.0
		};
		TaskbarPreview preview = new TaskbarPreview(96.0, flag2, !flag);
		rest.Children.Add(Kit.Card(look, preview, new Thickness(6.0)));
		binds.Add(delegate
		{
			preview.Show(TaskbarModes.Parse(s.Taskbar.Mode), TaskbarColor.Parse(s.Taskbar.Color), CoverColor, s.Taskbar.HideLine);
		});
		long? wallpaperSeen = App.State.Wallpaper;
		binds.Add(delegate
		{
			if (App.State.Wallpaper != wallpaperSeen)
			{
				wallpaperSeen = App.State.Wallpaper;
				preview.WallpaperChanged();
			}
		});
		List<UIElement> list = new List<UIElement> { ModeTiles() };
		list.AddRange(TintRows(BaseSlot, () => true));
		if (flag2)
		{
			list.Add(Kit.Divider(look));
			list.Add(SwitchRow(TB("HideLine"), TB("HideLineDetail"), "minus", () => s.Taskbar.HideLine, delegate(bool v)
			{
				s.Taskbar.HideLine = v;
			}));
		}
		rest.Children.Add(Kit.Group(look, TB("Look"), TB("LookCaption"), list.ToArray()));
		(TaskbarState, string, Func<MeloraSettings, TaskbarLookSetting>)[] obj2 = new(TaskbarState, string, Func<MeloraSettings, TaskbarLookSetting>)[5]
		{
			(TaskbarState.VisibleWindow, "macwindow.on.rectangle", (MeloraSettings x) => x.Taskbar.VisibleWindow),
			(TaskbarState.MaximisedWindow, "rectangle.inset.filled", (MeloraSettings x) => x.Taskbar.MaximisedWindow),
			(TaskbarState.Start, "square.grid.2x2.fill", (MeloraSettings x) => x.Taskbar.Start),
			(TaskbarState.Search, "magnifyingglass", (MeloraSettings x) => x.Taskbar.Search),
			(TaskbarState.TaskView, "rectangle.stack.fill", (MeloraSettings x) => x.Taskbar.TaskView)
		};
		List<UIElement> list2 = new List<UIElement>();
		(TaskbarState, string, Func<MeloraSettings, TaskbarLookSetting>)[] array = obj2;
		for (int num = 0; num < array.Length; num++)
		{
			TaskbarState taskbarState;
			string sf;
			Func<MeloraSettings, TaskbarLookSetting> pick;
			(taskbarState, sf, pick) = array[num];
			if (list2.Count > 0)
			{
				list2.Add(Kit.Divider(look));
			}
			string text2 = "State." + char.ToLowerInvariant(taskbarState.ToString()[0]) + taskbarState.ToString().Substring(1);
			list2.Add(SwitchRow(TB(text2), TB(text2 + "Detail"), sf, () => pick(s).Enabled, delegate(bool v)
			{
				pick(s).Enabled = v;
			}));
			Slot slot = StateSlot(pick);
			Func<bool> when = () => pick(s).Enabled;
			list2.Add(ShownWhen(StateModes(slot), when));
			foreach (UIElement item2 in TintRows(slot, when))
			{
				list2.Add(item2);
			}
		}
		UIElementCollection children = rest.Children;
		FrameworkElement item = (spots["taskbarWhen"] = Kit.Group(look, TB("When"), (taskbarEngine == TaskbarEngine.Xaml) ? TB("WhenCaptionOne") : TB("WhenCaption"), list2.ToArray()));
		children.Add(item);
		rest.Children.Add(Kit.Group(look, TB("Safety"), null, Kit.Row(look, TB("Fuse"), TB("FuseDetail"), "checkmark.shield.fill", Kit.Icon("checkmark", 11.0, look.Secondary))));
		binds.Add(delegate
		{
			bool flag3 = s.Taskbar.Enabled && reason == null;
			rest.IsHitTestVisible = reason == null;
			rest.Opacity = (flag3 ? 1.0 : 0.45);
		});
		stackPanel.Children.Add(rest);
		return stackPanel;
	}

	private bool DarkLookOnLightWindows()
	{
		if (!TaskbarPreview.LightTaskbar())
		{
			return false;
		}
		TaskbarMode taskbarMode = TaskbarModes.Parse(s.Taskbar.Mode);
		if ((taskbarMode == TaskbarMode.Normal || (uint)(taskbarMode - 5) <= 1u) ? true : false)
		{
			return false;
		}
		uint num = TaskbarColor.Parse(s.Taskbar.Color);
		byte num2 = ((taskbarMode == TaskbarMode.Opaque) ? byte.MaxValue : TaskbarColor.A(num));
		double num3 = (0.299 * (double)(int)(byte)(num >> 16) + 0.587 * (double)(int)(byte)(num >> 8) + 0.114 * (double)(int)(byte)num) / 255.0;
		if (num2 >= 128)
		{
			return num3 < 0.5;
		}
		return false;
	}

	private Border Notice(string sf, string text, Color? alert)
	{
		Grid grid = new Grid
		{
			ColumnSpacing = 10.0
		};
		grid.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = GridLength.Auto
		});
		grid.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = new GridLength(1.0, GridUnitType.Star)
		});
		SolidColorBrush color;
		if (alert.HasValue)
		{
			Color valueOrDefault = alert.GetValueOrDefault();
			color = Look.Brush(valueOrDefault);
		}
		else
		{
			color = look.Secondary;
		}
		FrameworkElement frameworkElement = Kit.Icon(sf, 14.0, color);
		frameworkElement.VerticalAlignment = VerticalAlignment.Top;
		frameworkElement.Margin = new Thickness(0.0, 1.0, 0.0, 0.0);
		grid.Children.Add(frameworkElement);
		TextBlock textBlock = Kit.Text(text, 11.5, Kit.Regular, look.Label, wrap: true);
		Grid.SetColumn(textBlock, 1);
		grid.Children.Add(textBlock);
		return Kit.Card(look, grid, new Thickness(12.0, 10.0, 12.0, 10.0), tint: false, alert);
	}

	private Grid ModeTiles()
	{
		Grid grid = new Grid
		{
			ColumnSpacing = 8.0,
			RowSpacing = 8.0,
			Padding = new Thickness(12.0)
		};
		for (int i = 0; i < 4; i++)
		{
			grid.ColumnDefinitions.Add(new ColumnDefinition());
		}
		grid.RowDefinitions.Add(new RowDefinition());
		grid.RowDefinitions.Add(new RowDefinition());
		for (int j = 0; j < TaskbarModes.All.Length; j++)
		{
			TaskbarMode mode = TaskbarModes.All[j];
			StackPanel stackPanel = ModeTile(mode);
			Grid.SetRow(stackPanel, j / 4);
			Grid.SetColumn(stackPanel, j % 4);
			grid.Children.Add(stackPanel);
		}
		return grid;
	}

	private StackPanel ModeTile(TaskbarMode mode)
	{
		StackPanel obj = new StackPanel
		{
			Spacing = 4.0
		};
		Grid grid = new Grid
		{
			Height = 40.0,
			Background = TaskbarPreview.Fallback()
		};
		Grid grid2 = new Grid
		{
			Height = 12.0,
			VerticalAlignment = VerticalAlignment.Bottom
		};
		Rectangle blur = new Rectangle
		{
			Fill = Look.Brush(Look.White(0.16))
		};
		Rectangle fill = new Rectangle();
		grid2.Children.Add(blur);
		grid2.Children.Add(fill);
		grid2.Children.Add(TaskbarPreview.Buttons(12.0));
		grid.Children.Add(grid2);
		Grid grid3 = new Grid
		{
			Children = { (UIElement)new Border
			{
				CornerRadius = new CornerRadius(8.0),
				Child = grid
			} }
		};
		Border edge = new Border
		{
			CornerRadius = new CornerRadius(8.0),
			IsHitTestVisible = false
		};
		grid3.Children.Add(edge);
		obj.Children.Add(grid3);
		TextBlock name = Kit.Text(TB("Mode." + TaskbarModes.Name(mode)), 11.0, Kit.Regular, look.Label);
		obj.Children.Add(name);
		binds.Add(delegate
		{
			bool flag = TaskbarModes.Parse(s.Taskbar.Mode) == mode;
			uint argb = TaskbarColor.Parse(s.Taskbar.Color);
			if (TaskbarColor.A(argb) < 64 && mode != TaskbarMode.Clear)
			{
				argb = TaskbarColor.WithAlpha(argb, 102);
			}
			var (fill2, flag2, _) = TaskbarPreview.Paint(mode, argb, CoverColor ?? Look.Rgba(0.85, 0.45, 0.4));
			fill.Fill = fill2;
			blur.Opacity = (flag2 ? 1 : 0);
			edge.BorderBrush = (flag ? Look.Brush(look.Accent) : look.PrimaryBrush(0.14));
			edge.BorderThickness = new Thickness(flag ? 2.0 : 0.5);
			name.FontWeight = (flag ? Kit.Semibold : Kit.Regular);
		});
		return Kit.Tap(obj, delegate
		{
			if (TaskbarModes.Parse(s.Taskbar.Mode) != mode)
			{
				Change(delegate(MeloraSettings x)
				{
					x.Taskbar.Mode = TaskbarModes.Name(mode);
					uint argb = TaskbarColor.Parse(x.Taskbar.Color);
					TaskbarMode taskbarMode = mode;
					bool flag = (uint)(taskbarMode - 3) <= 3u;
					if (flag && TaskbarColor.A(argb) == 0)
					{
						x.Taskbar.Color = TaskbarColor.Format(TaskbarColor.WithAlpha(argb, 102));
					}
				});
			}
		});
	}

	private Border StateModes(Slot slot)
	{
		TaskbarMode[] modes = new TaskbarMode[5]
		{
			TaskbarMode.Normal,
			TaskbarMode.Opaque,
			TaskbarMode.Clear,
			TaskbarMode.Blur,
			TaskbarMode.Acrylic
		};
		Segmented pick = new Segmented(look, 292.0, Index(), modes.Select((TaskbarMode m) => TB("Mode." + TaskbarModes.Name(m))).ToArray());
		pick.Changed += delegate(int i)
		{
			Change(delegate(MeloraSettings x)
			{
				slot.SetMode(x, TaskbarModes.Name(modes[i]));
			});
		};
		binds.Add(delegate
		{
			if (pick.Picked != Index())
			{
				pick.Set(Index());
			}
		});
		pick.HorizontalAlignment = HorizontalAlignment.Left;
		return new Border
		{
			Padding = new Thickness(44.0, 0.0, 12.0, 8.0),
			Child = pick
		};
		int Index()
		{
			return Math.Max(0, Array.IndexOf(modes, TaskbarModes.Parse(slot.Mode(s))));
		}
	}

	private IEnumerable<UIElement> TintRows(Slot slot, Func<bool> when)
	{
		StackPanel swatches = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			Spacing = 3.0
		};
		List<(Ellipse ring, Color c)> rings = new List<(Ellipse, Color)>();
		Color[] taskbarSwatches = TaskbarSwatches;
		for (int i = 0; i < taskbarSwatches.Length; i++)
		{
			Color c = taskbarSwatches[i];
			Grid grid = new Grid
			{
				Width = 17.0,
				Height = 17.0
			};
			grid.Children.Add(new Ellipse
			{
				Fill = Look.Brush(c),
				Stroke = look.PrimaryBrush(0.2),
				StrokeThickness = 0.5,
				Margin = new Thickness(2.0)
			});
			Ellipse ellipse = new Ellipse
			{
				StrokeThickness = 1.5,
				Stroke = Look.Brush(look.Accent)
			};
			grid.Children.Add(ellipse);
			rings.Add((ellipse, c));
			swatches.Children.Add(Kit.Tap(grid, delegate
			{
				Change(delegate(MeloraSettings x)
				{
					uint argb = TaskbarColor.Parse(slot.Color(x));
					byte a = (byte)((TaskbarColor.A(argb) == 0) ? 102 : TaskbarColor.A(argb));
					slot.SetColor(x, TaskbarColor.Format(TaskbarColor.From(a, c.R, c.G, c.B)));
				});
			}));
		}
		TextBlock colorDetail;
		Grid colorRow = Kit.Row(look, TB("Color"), TB("ColorDetail"), "paintpalette.fill", swatches, out colorDetail);
		MacSlider slider = new MacSlider(look, 140.0, (double)(int)TaskbarColor.A(Argb()) / 255.0);
		slider.Changed += delegate(double v)
		{
			Change(delegate(MeloraSettings x)
			{
				slot.SetColor(x, TaskbarColor.Format(TaskbarColor.WithAlpha(TaskbarColor.Parse(slot.Color(x)), (byte)Math.Round(v * 255.0))));
			});
		};
		TextBlock percent;
		Grid opacityRow = Kit.Row(look, TB("Opacity"), "", "drop.halffull", slider, out percent);
		binds.Add(delegate
		{
			uint argb = Argb();
			foreach (var item3 in rings)
			{
				Ellipse item = item3.ring;
				Color item2 = item3.c;
				item.Opacity = ((TaskbarColor.Rgb(argb) == TaskbarColor.Rgb(TaskbarColor.From(byte.MaxValue, item2.R, item2.G, item2.B)) && !Album()) ? 1 : 0);
			}
			swatches.Visibility = (Album() ? Visibility.Collapsed : Visibility.Visible);
			colorDetail.Text = (Album() ? TB("ColorAlbum") : TB("ColorDetail"));
			percent.Text = string.Format(TB("Percent"), (int)Math.Round((double)(int)TaskbarColor.A(argb) / 2.55));
			if (!slider.Dragging && Math.Abs(slider.Value - (double)(int)TaskbarColor.A(argb) / 255.0) > 0.003)
			{
				slider.Set((double)(int)TaskbarColor.A(argb) / 255.0);
			}
		});
		yield return ShownWhen(Kit.Divider(look), Tinted);
		yield return ShownWhen(colorRow, Tinted);
		yield return ShownWhen(Kit.Divider(look), Tinted);
		yield return ShownWhen(opacityRow, Tinted);
		bool Album()
		{
			return TaskbarModes.Parse(slot.Mode(s)) == TaskbarMode.Album;
		}
		uint Argb()
		{
			return TaskbarColor.Parse(slot.Color(s));
		}
		bool Tinted()
		{
			if (when())
			{
				return TaskbarModes.Parse(slot.Mode(s)) != TaskbarMode.Normal;
			}
			return false;
		}
	}
}
