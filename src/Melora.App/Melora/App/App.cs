using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Melora.Animation;
using Melora.App.Desktop;
using Melora.App.Lock;
using Melora.App.Preview;
using Melora.Audio;
using Melora.Desktop;
using Melora.Diagnostics;
using Melora.Displays;
using Melora.Glow;
using Melora.Hardware;
using Melora.Headphones;
using Melora.Ipc;
using Melora.Island;
using Melora.Keys;
using Melora.Launch;
using Melora.Licence;
using Melora.Localization;
using Melora.Lock;
using Melora.Lyrics;
using Melora.Media;
using Melora.Platform;
using Melora.Platform.Audio;
using Melora.Platform.Display;
using Melora.Platform.Input;
using Melora.Platform.Lock;
using Melora.Platform.M9;
using Melora.Rendering;
using Melora.Rendering.M9;
using Melora.ScreenSaver;
using Melora.Settings;
using Melora.Storage;
using Melora.Taskbar;
using Melora.Updates;
using Melora.Wallpapers;
using Melora.Weather;
using Windows.System;
using Windows.UI;
using Windows.UI.Composition;

namespace Melora.App;

internal sealed class App
{
	private sealed record OwnFiles(bool Exe, bool Hooks, IReadOnlyList<string> Bad, IReadOnlyList<string> Unreadable)
	{
		public bool Tampered
		{
			get
			{
				if (!Exe && !Hooks)
				{
					return Bad.Count > 0;
				}
				return true;
			}
		}
	}

	private sealed class SettingsMemory(App app) : IScreenSaverMemory
	{
		public ScreenSaverBefore? Before
		{
			get
			{
				return Kept(app.settings);
			}
			set
			{
				MeloraSettings settings = app.settings;
				if (settings.Other == null)
				{
					Dictionary<string, JsonElement> dictionary = (settings.Other = new Dictionary<string, JsonElement>());
				}
				if (value == null)
				{
					if (!app.settings.Other.Remove("screenSaverBefore"))
					{
						return;
					}
				}
				else
				{
					app.settings.Other["screenSaverBefore"] = value.ToJson();
				}
				app.store.Replace(app.settings);
			}
		}
	}

	private sealed class KeptMemory(MeloraSettings s) : IScreenSaverMemory
	{
		public ScreenSaverBefore? Before
		{
			get
			{
				return Kept(s);
			}
			set
			{
			}
		}
	}

	private sealed class SpanMemory(App app) : ISpanMemory
	{
		public WallpaperPosition? Before
		{
			get
			{
				return WallpaperSpanKeeper.Kept(app.settings.Other);
			}
			set
			{
				JsonElement? value2;
				if (value.HasValue)
				{
					WallpaperPosition valueOrDefault = value.GetValueOrDefault();
					value2 = WallpaperSpanKeeper.ToJson(valueOrDefault);
				}
				else
				{
					value2 = null;
				}
				Keep("wallpaperSpanBefore", value2);
			}
		}

		public SpanPictures? Pictures
		{
			get
			{
				return WallpaperSpanKeeper.KeptPictures(app.settings.Other);
			}
			set
			{
				JsonElement? value2;
				if ((object)value != null)
				{
					value2 = WallpaperSpanKeeper.ToJson(value);
				}
				else
				{
					value2 = null;
				}
				Keep("wallpaperSpanPictures", value2);
			}
		}

		private void Keep(string key, JsonElement? value)
		{
			MeloraSettings settings = app.settings;
			if (settings.Other == null)
			{
				Dictionary<string, JsonElement> dictionary = (settings.Other = new Dictionary<string, JsonElement>());
			}
			if (value.HasValue)
			{
				JsonElement valueOrDefault = value.GetValueOrDefault();
				app.settings.Other[key] = valueOrDefault;
			}
			else if (!app.settings.Other.Remove(key))
			{
				return;
			}
			app.store.Replace(app.settings);
		}
	}

	private sealed class KeptSpanMemory(MeloraSettings s) : ISpanMemory
	{
		public WallpaperPosition? Before
		{
			get
			{
				return WallpaperSpanKeeper.Kept(s.Other);
			}
			set
			{
			}
		}

		public SpanPictures? Pictures
		{
			get
			{
				return WallpaperSpanKeeper.KeptPictures(s.Other);
			}
			set
			{
			}
		}
	}

	private DispatcherQueueTimer? lookPreviewEnd;

	private bool lookPreview;

	private WeatherModel? weather;

	private DispatcherQueueTimer? weatherTimer;

	private DispatcherQueueTimer? timerEnd;

	private DispatcherQueueTimer? headphonesEnd;

	private DispatcherQueueTimer? burstEnd;

	private DispatcherQueueTimer? dozeOff;

	private DispatcherQueueTimer? celebrateEnd;

	private DispatcherQueueTimer? pressUp;

	private DispatcherQueueTimer? batteryTimer;

	private IslandTimer? islandTimer;

	private KeyboardHook? keyHook;

	private KeySoundPlayer? keyPlayer;

	private IReadOnlyList<KeySet> keySets = KeySet.MadeSets;

	private KeySet keySet = KeySet.MadeSets[0];

	private readonly TypingSpeedModel speed = new TypingSpeedModel();

	private BuddyWindow? buddy;

	private PowerWatcher? power;

	private HashSet<string>? knownOutputs;

	private readonly Stopwatch keyClock = Stopwatch.StartNew();

	private string? publishedWeather;

	private DispatcherQueueTimer? taskSweep;

	private DispatcherQueueTimer? timerNoticeEnd;

	private TimerDucker? ducker;

	private DispatcherQueueTimer? duckStep;

	private DispatcherQueueTimer? headphonesClear;

	private bool headphonesLeaving;

	private static readonly (double at, KeyKind kind)[] PreviewKeys = new(double, KeyKind)[7]
	{
		(0.0, KeyKind.Letter),
		(0.13, KeyKind.Letter),
		(0.24, KeyKind.Letter),
		(0.42, KeyKind.Space),
		(0.58, KeyKind.Letter),
		(0.69, KeyKind.Letter),
		(0.95, KeyKind.Wide)
	};

	private static readonly TimeSpan OwnFilesAfter = TimeSpan.FromSeconds(45L);

	private static readonly TimeSpan OwnFilesAgain = TimeSpan.FromSeconds(60L);

	private PreviewMaker? previews;

	private Artwork? previewCover;

	private ScreenSaverKeeper? saver;

	private static readonly string ScrPath = Path.Combine(AppContext.BaseDirectory, "Melora.scr");

	private bool scrThere;

	private Process? saverHost;

	private const string MixerIconHiddenKey = "mixerTrayIconHidden";

	private const string TrayTipKey = "trayIconsTipShown";

	private static readonly TimeSpan[] TrayLooks = new TimeSpan[3]
	{
		TimeSpan.FromSeconds(3L),
		TimeSpan.FromSeconds(8L),
		TimeSpan.FromSeconds(20L)
	};

	private DispatcherQueueTimer? trayLook;

	private int trayLooks;

	private WallpaperSpanKeeper? span;

	private bool? spanApplied;

	private readonly StartupClock boot = new StartupClock();

	private bool shownOnce;

	private readonly SettingsStore store = new SettingsStore(SettingsStore.DefaultPath);

	private MeloraSettings settings;

	private readonly DispatcherQueue queue;

	private readonly IslandState state;

	private readonly Islands island;

	private readonly MediaSessionSource source;

	private readonly NowPlayingModel model = new NowPlayingModel();

	private readonly LyricsHost lyrics;

	private LockLyricsFeed? lockLyrics;

	private readonly Graphics graphics;

	private readonly Fonts fonts;

	private readonly DispatcherQueueTimer pauseEnd;

	private readonly DispatcherQueueTimer saveSoon;

	private string artworkKey = "";

	private readonly bool demo;

	private bool graphicsRestartWaits;

	internal static bool RestartAfterQuit { get; private set; }

	private UiHost ui;

	private string sentArtworkKey = "";

	private byte[]? artworkBytes;

	private string artworkBytesKey = "";

	private Color? artTint;

	private string iconFor = "";

	private bool lastWanted;

	private readonly IAudioOutputs outputs;

	private readonly IAppMixer mixer;

	private readonly IBrightness brightness;

	private readonly SystemVolumeHider systemVolume = new SystemVolumeHider();

	private Hotkey? hotkey;

	private TrayIcon? tray;

	private TaskbarController? taskbar;

	private JamService? jam;

	private IReadOnlyList<LyricsLookup.Candidate> lyricFixResults = Array.Empty<LyricsLookup.Candidate>();

	private string lyricFixFor = "";

	private readonly LockController MeloraLock;

	private readonly DispatcherQueueTimer hudEnd;

	private readonly DispatcherQueueTimer hudClear;

	private bool hudLeaving;

	private readonly DispatcherQueueTimer peaksTimer;

	private readonly DispatcherQueueTimer mixerSoon;

	private readonly global::Melora.Licence.Licence licence;

	private readonly Updater updater;

	private readonly DesktopFeature desktop;

	private readonly DispatcherQueueTimer licenceTimer;

	private static readonly HttpClient http = new HttpClient();

	private long settingsSeq;

	private long wallpaperChanges;

	private OwnWallpaperSet? ownWallpaperSet;

	private List<DisplayInfo> displays = new List<DisplayInfo>();

	public bool ScreenSaverSettingsAtStart { get; init; }

	private bool MixerIconHidden
	{
		get
		{
			Dictionary<string, JsonElement>? other = settings.Other;
			if (other != null && other.TryGetValue("mixerTrayIconHidden", out var value))
			{
				return value.ValueKind == JsonValueKind.True;
			}
			return false;
		}
	}

	public StartKind Start { get; init; }

	private bool Welcomed
	{
		get
		{
			Dictionary<string, JsonElement>? other = settings.Other;
			if (other != null && other.TryGetValue("welcomed", out var value))
			{
				return value.ValueKind == JsonValueKind.True;
			}
			return false;
		}
	}

	private void Arrange(string? what)
	{
		DesktopFeature desktopFeature = desktop;
		if (desktopFeature.SaveSettings == null)
		{
			Action<Action<MeloraSettings>> action = (desktopFeature.SaveSettings = delegate(Action<MeloraSettings> change)
			{
				Guard.Run("arrange: keeping the place", delegate
				{
					change(settings);
					Persist();
					UpdateVisibility();
				});
			});
		}
		desktop.OpenArrange(what ?? "");
	}

	private void LetPlayerGo(MeloraSettings incoming)
	{
		Guard.Run("desktop player: under the clock turned off", delegate
		{
			if (DesktopPlaces.LetGo(settings, incoming))
			{
				ClockPlace? clockPlace = desktop.PlayerUnderClockNow();
				if (clockPlace.HasValue)
				{
					ClockPlace valueOrDefault = clockPlace.GetValueOrDefault();
					MeloraSettings MeloraSettings = incoming;
					MeloraSettings meloraSettings2 = incoming;
					(double, double) tuple = DesktopPlaces.Keep(valueOrDefault);
					double? desktopPlayerX = tuple.Item1;
					double? desktopPlayerY = tuple.Item2;
					MeloraSettings.DesktopPlayerX = desktopPlayerX;
					meloraSettings2.DesktopPlayerY = desktopPlayerY;
					Log.Info($"desktop player: off the clock, kept where it stood ({valueOrDefault.X:0.###}, {valueOrDefault.Y:0.###})");
				}
			}
		});
	}

	private static void KeepDesktopFallback(MeloraSettings incoming, MeloraSettings kept)
	{
		Dictionary<string, JsonElement>? other = incoming.Other;
		if (other == null)
		{
			return;
		}
		string[] keys = new string[2] { "desktopLyricsFallback", "desktopFallbackStyle" };
		foreach (string key in keys)
		{
			if (other.TryGetValue(key, out JsonElement value))
			{
				if (kept.Other == null)
				{
					kept.Other = new Dictionary<string, JsonElement>();
				}
				kept.Other[key] = value;
			}
		}
	}

	private bool IslandWanted(bool music, HeadphonesInfo? without = null)
	{
		if (!settings.Island)
		{
			return false;
		}
		if (!true)
		{
			return false;
		}
		bool flag = state.Headphones != null && !headphonesLeaving && (object)state.Headphones != without;
		if (!(music || (state.Hud != null && !hudLeaving) || state.TimerNotice.HasValue || state.Lock == LockIndicator.Locked || flag) && !state.HeadphonesFirst && !state.WeatherFirst && (!state.BigStyle || !settings.IslandBig) && !lookPreview)
		{
			return !state.BigStyle;
		}
		return true;
	}

	private void PreviewLook()
	{
		if (!settings.Island || !true || state.Lock != LockIndicator.None || MeloraLock.Up)
		{
			return;
		}
		TimeSpan timeSpan = TimeSpan.FromSeconds(2.5);
		IslandPage page = ((!state.HasMusic && !state.BigShown) ? ((state.Weather != null) ? IslandPage.Weather : IslandPage.Timer) : IslandPage.Home);
		lookPreview = true;
		UpdateVisibility();
		island.HoldOpenOn(page, timeSpan);
		if ((object)lookPreviewEnd == null)
		{
			lookPreviewEnd = Timer(timeSpan, repeat: false, delegate
			{
				lookPreview = false;
				UpdateVisibility();
			});
		}
		lookPreviewEnd.Stop();
		lookPreviewEnd.Start();
	}

	private void PreviewScale()
	{
		state.Scale = settings.IslandScaleClamped;
		island.Rescaled();
		if (settings.Island && true && state.Lock == LockIndicator.None && !MeloraLock.Up)
		{
			state.CompactPreview = true;
			PreviewLook();
		}
	}

	private IReadOnlyList<MenuItem> Menu()
	{
		if (!true)
		{
			return new global::_003C_003Ez__ReadOnlyArray<MenuItem>(new MenuItem[3]
			{
				new MenuItem(Strings.Get("Menu.EnterCode"), delegate
				{
					ui?.Show("code", island.SheetAnchor());
				}),
				new MenuItem(Strings.Get("Menu.CheckForUpdates"), CheckForUpdates),
				new MenuItem(Strings.Get("Menu.Quit"), delegate
				{
					Quitting.Now("tray menu");
				})
			});
		}
		Track track = model.Track;
		LicenceStatus status = LicenceStatus.Activated;
		bool flag = (uint)(status - 1) <= 1u;
		bool flag2 = flag;
		List<MenuItem> list = new List<MenuItem>();
		list.Add(new MenuItem((track != null) ? Strings.Format("Menu.NowPlaying", track.Title, track.Artist, track.App) : Strings.Get("Menu.NotPlaying")));
		list.Add(MenuItem.Separator);
		list.Add(new MenuItem(Strings.Get("Menu.Wallpapers"), OpenWallpapers));
		list.Add(new MenuItem(Strings.Get("Menu.DesktopScene"), ToggleDesktopScene, settings.DesktopTurntable));
		list.Add(new MenuItem(Strings.Get("Menu.BigIsland"), ToggleBigIsland, state.BigStyle));
		list.Add(new MenuItem(Strings.Get("Menu.Mixer") + Shortcut(hotkey), OpenMixer));
		list.AddRange((!MixerIconHidden) ? ((IEnumerable<MenuItem>)Array.Empty<MenuItem>()) : ((IEnumerable<MenuItem>)new MenuItem[1]
		{
			new MenuItem(Strings.Get("Menu.ShowMixerIcon"), delegate
			{
				ShowMixerIcon(on: true);
			})
		}));
		list.AddRange((!settings.LockScreen) ? ((IEnumerable<MenuItem>)Array.Empty<MenuItem>()) : ((IEnumerable<MenuItem>)new MenuItem[1]
		{
			new MenuItem(Strings.Get("Menu.LockWithMelora") + Shortcut(MeloraLock.Shortcut), delegate
			{
				MeloraLock.Show("tray");
			})
		}));
		list.AddRange(HeadphonesMenu());
		list.Add(MenuItem.Separator);
		list.AddRange((!flag2) ? ((IEnumerable<MenuItem>)Array.Empty<MenuItem>()) : ((IEnumerable<MenuItem>)new MenuItem[1]
		{
			new MenuItem(Strings.Get("Menu.EnterCode"), delegate
			{
				ui?.Show("code", island.SheetAnchor());
			})
		}));
		list.Add(new MenuItem(Strings.Get("Menu.CheckForUpdates"), CheckForUpdates));
		list.Add(new MenuItem(Strings.Get("Menu.HowToUse"), delegate
		{
			ui?.Show("welcome", island.SheetAnchor());
		}));
		list.Add(new MenuItem(Strings.Get("Menu.Quit"), delegate
		{
			Quitting.Now("tray menu");
		}));
		return new global::_003C_003Ez__ReadOnlyList<MenuItem>(list);
	}

	private static string Shortcut(Hotkey? key)
	{
		if (key != null && key.Registered)
		{
			string current = key.Current;
			if (current != null && current.Length > 0)
			{
				return "\t" + current;
			}
		}
		return "";
	}

	private void ToggleDesktopScene()
	{
		settings.DesktopTurntable = !settings.DesktopTurntable;
		Persist();
		UpdateVisibility();
	}

	private void CoverDropped(Native.POINT at)
	{
		Log.Info("the cover was let go over the desktop: the desktop scene comes on there");
		if (!settings.DesktopTurntable)
		{
			settings.DesktopTurntable = true;
			Persist();
		}
		UpdateVisibility();
		desktop.Landed(at);
		ui?.Tell(new UiMessage
		{
			Type = "island",
			Name = "drop"
		});
	}

	private void ToggleBigIsland()
	{
		settings.IslandBig = !settings.IslandBig;
		state.BigStyle = settings.IslandBig;
		state.Open = false;
		state.Hovered = false;
		state.ShowDevices = false;
		Persist();
		if (state.BigStyle)
		{
			RefreshBig();
		}
		island.Update();
		UpdateVisibility();
	}

	private static Action Guarded(string what, Action a)
	{
		return delegate
		{
			Guard.Run(what, a);
		};
	}

	private DispatcherQueueTimer Timer(TimeSpan every, bool repeat, Action tick)
	{
		DispatcherQueueTimer t = queue.CreateTimer();
		t.Interval = every;
		t.IsRepeating = repeat;
		t.Tick += delegate
		{
			if (!repeat)
			{
				t.Stop();
			}
			Guard.Run("m9 timer", tick);
		};
		return t;
	}

	private void StartM9()
	{
		island.OnCommand = IslandCommand;
		islandTimer = new IslandTimer(() => DateTimeOffset.Now);
		islandTimer.Restore(settings.IslandTimer);
		islandTimer.Changed += ArmTimer;
		state.Timer = islandTimer;
		state.AlarmSoundsHere = AlarmSounds.Available((string n) => File.Exists(TimerAlarm.FileOf(n)));
		state.AlarmSound = AlarmSounds.Pick(settings.TimerSound, state.AlarmSoundsHere);
		state.AlarmVolume = Math.Clamp(settings.TimerVolume, 0.0, 1.0);
		ducker = new TimerDucker(mixer, new DuckFile(DuckFile.DefaultFile), () => DateTimeOffset.Now);
		duckStep = Timer(TimeSpan.FromMilliseconds(16L), repeat: false, delegate
		{
			Guard.Run("timer: duck", delegate
			{
				DuckNext(ducker.Step());
			});
		});
		ducker.Recover();
		timerEnd = Timer(TimeSpan.FromSeconds(1L), repeat: false, delegate
		{
			if (islandTimer.CheckFinished())
			{
				TimerFinished();
			}
			else
			{
				ArmTimer();
			}
		});
		state.Shelf = new LeyShelf(LeyShelf.DefaultFile);
		state.Shelf.Changed += delegate
		{
			LeyPictures.Want(state.LeyFiles, queue, island.LeyChanged);
			island.LeyChanged();
		};
		LeyPictures.Want(state.LeyFiles, queue, island.LeyChanged);
		state.Notes = settings.IslandNotes;
		if (TaskTicks.Ticked(settings.IslandTasks).Count > 0)
		{
			settings.IslandTasks = TaskTicks.Unticked(settings.IslandTasks);
			Persist();
		}
		state.Tasks = settings.IslandTasks;
		AirPodsSheet.LoadAsync();
		try
		{
			power = new PowerWatcher
			{
				Plugged = delegate(double level)
				{
					OnUi(Guarded("charging", delegate
					{
						ShowCharging(level);
					}));
				}
			};
		}
		catch (Exception e)
		{
			Log.Error("power", e);
		}
		outputs.OutputsChanged += delegate
		{
			OnUi(Guarded("headphones", HeadphonesChanged));
		};
		HeadphonesChanged();
		string soundOutput = outputs.DefaultId;
		outputs.OutputsChanged += delegate
		{
			OnUi(Guarded("keys: output", delegate
			{
				if (!(outputs.DefaultId == soundOutput))
				{
					soundOutput = outputs.DefaultId;
					keyPlayer?.Reset();
				}
			}));
		};
		source.Changed += Guarded("michael: music", BuddyMusic);
		
		weatherTimer = Timer(WeatherModel.Every, repeat: true, delegate
		{
			weather?.Refresh();
		});
		ApplyM9Settings();
	}

	private void StopM9()
	{
		DispatcherQueueTimer[] array = new DispatcherQueueTimer[9] { weatherTimer, timerEnd, headphonesEnd, batteryTimer, burstEnd, dozeOff, celebrateEnd, pressUp, duckStep };
		for (int i = 0; i < array.Length; i++)
		{
			array[i]?.Stop();
		}
		TimerAlarm.Stop();
		ducker?.PutBackNow();
		taskSweep?.Stop();
		if (TaskTicks.Ticked(settings.IslandTasks).Count > 0)
		{
			settings.IslandTasks = TaskTicks.Unticked(settings.IslandTasks);
			Persist();
		}
		keyHook?.Dispose();
		keyHook = null;
		keyPlayer?.Dispose();
		buddy?.Dispose();
		power?.Dispose();
	}

	private void ApplyM9Settings()
	{
		state.TimerPageOn = settings.TimerPage;
		state.NotesPageOn = settings.NotesPage;
		state.IdleWeather = settings.IdleWeather;
		state.Widget = BigWidgets.Parse(settings.IslandWidget);
		state.Face = CircleFace.Hardware;
		state.Readout = Readouts.Parse(settings.IslandReadout);
		bool islandBig = settings.IslandBig;
		bool num = state.BigStyle != islandBig;
		state.BigStyle = islandBig;
		if (settings.Weather)
		{
			if (weather == null)
			{
				weather = new WeatherModel(new WeatherPlatform(http), () => DateTimeOffset.Now)
				{
					UserAgent = $"Melora/{MeloraRelease()} (Windows; {"melora@melora.app"})",
					Save = WeatherPlatform.SaveCache
				};
				weather.Changed += delegate
				{
					OnUi(Guarded("weather", WeatherChanged));
				};
				weather.Restore(WeatherPlatform.LoadCache());
				weather.City = settings.WeatherCity;
				weather.Refresh();
			}
			else if (weather.City != settings.WeatherCity)
			{
				weather.CityChanged(settings.WeatherCity);
			}
			DispatcherQueueTimer dispatcherQueueTimer = weatherTimer;
			if ((object)dispatcherQueueTimer != null && !dispatcherQueueTimer.IsRunning)
			{
				weatherTimer.Start();
			}
		}
		else
		{
			weatherTimer?.Stop();
			weather = null;
		}
		WeatherChanged();
		ApplyKeys();
		if (num)
		{
			island.Update();
		}
		UpdateVisibility();
	}

	private static string MeloraRelease()
	{
		Version version = typeof(Program).Assembly.GetName().Version;
		if ((object)version == null)
		{
			return "1.0.0";
		}
		return $"{version.Major}.{version.Minor}.{version.Build}";
	}

	private void WeatherChanged()
	{
		string text = WeatherNow();
		if (text != publishedWeather)
		{
			publishedWeather = text;
			ui?.Publish();
		}
		Forecast forecast = ((!settings.Weather) ? null : weather?.Forecast);
		desktop.SetForecast(forecast);
		WeatherStatus? weatherStatus = ((!settings.Weather) ? ((WeatherStatus?)null) : weather?.Status);
		if ((object)forecast != state.Weather || weatherStatus != state.WeatherState)
		{
			state.Weather = forecast;
			state.WeatherState = weatherStatus;
			island.Update();
			UpdateVisibility();
		}
	}

	private string? WeatherNow()
	{
		if (!settings.Weather || weather == null)
		{
			return null;
		}
		return WeatherNames.Of(weather.Status);
	}

	private void M9FullScreenChanged()
	{
		if (keyHook != null)
		{
			keyHook.Paused = Monitors.FullScreenInFront();
		}
	}

	private void IslandCommand(string what)
	{
		switch (what)
		{
		case "style":
			settings.IslandBig = state.BigStyle;
			Persist();
			if (state.BigStyle)
			{
				RefreshBig();
			}
			return;
		case "opened":
			if (state.Mode == IslandMode.Big)
			{
				RefreshBig();
			}
			return;
		case "widget":
			settings.IslandWidget = BigWidgets.Key(state.Widget);
			Persist();
			RefreshBig();
			return;
		case "timer.1":
			this.islandTimer?.Set(60.0);
			break;
		case "timer.5":
			this.islandTimer?.Set(300.0);
			break;
		case "timer.play":
		{
			IslandTimer islandTimer = this.islandTimer;
			if (islandTimer != null && islandTimer.Running)
			{
				this.islandTimer.Pause();
			}
			else
			{
				this.islandTimer?.Start();
			}
			break;
		}
		case "timer.reset":
			this.islandTimer?.Reset();
			break;
		case "alarm.sound":
		case "alarm.volume":
			settings.TimerSound = state.AlarmSound;
			settings.TimerVolume = state.AlarmVolume;
			Persist();
			TimerAlarm.Ring(state.AlarmSound, state.AlarmVolume);
			return;
		case "notes":
			settings.IslandNotes = state.Notes;
			Persist();
			return;
		case "tasks.clear":
			settings.IslandTasks = TaskTicks.Unticked(settings.IslandTasks);
			state.Tasks = settings.IslandTasks;
			Persist();
			ArmTaskSweep();
			return;
		case "trial.code":
		case "trial.close":
		case "trial.buy":
			return;
		case "calendar.today":
			state.CalendarDay = DateTime.Today;
			LoadCalendar();
			return;
		case "calendar.show":
			LoadCalendar(ask: true);
			return;
		case "circle":
			settings.IslandCircle = Readouts.FaceKey(state.Face);
			settings.IslandReadout = Readouts.Key(state.Readout);
			Persist();
			return;
		}
		int result;
		if (what.StartsWith("timer.", StringComparison.Ordinal))
		{
			settings.IslandTimer = this.islandTimer?.Duration ?? settings.IslandTimer;
			Persist();
			island.UpdateTimerTick();
		}
		else if (what.StartsWith("task.add:", StringComparison.Ordinal))
		{
			MeloraSettings MeloraSettings = settings;
			IslandTaskItem islandTaskItem = new IslandTaskItem
			{
				Title = what.Substring("task.add:".Length)
			};
			List<IslandTaskItem> islandTasks = settings.IslandTasks;
			int num = 1 + islandTasks.Count;
			List<IslandTaskItem> list = new List<IslandTaskItem>(num);
			CollectionsMarshal.SetCount(list, num);
			Span<IslandTaskItem> span = CollectionsMarshal.AsSpan(list);
			int num2 = 0;
			span[num2] = islandTaskItem;
			num2++;
			Span<IslandTaskItem> span2 = CollectionsMarshal.AsSpan(islandTasks);
			span2.CopyTo(span.Slice(num2, span2.Length));
			num2 += span2.Length;
			MeloraSettings.IslandTasks = list;
			state.Tasks = settings.IslandTasks;
			Persist();
			island.Redraw();
		}
		else if (what.StartsWith("task.tick.", StringComparison.Ordinal))
		{
			settings.IslandTasks = TaskTicks.Toggle(settings.IslandTasks, what.Substring("task.tick.".Length), DateTimeOffset.Now);
			state.Tasks = settings.IslandTasks;
			Persist();
			island.Redraw();
			ArmTaskSweep();
		}
		else if (what.StartsWith("calendar.day.", StringComparison.Ordinal) && int.TryParse(what.Substring("calendar.day.".Length), out result))
		{
			state.CalendarDay = state.CalendarDay.AddDays(result);
			LoadCalendar();
		}
	}

	private void ArmTaskSweep()
	{
		TimeSpan? timeSpan = TaskTicks.Wait(settings.IslandTasks, DateTimeOffset.Now);
		if (timeSpan.HasValue)
		{
			TimeSpan valueOrDefault = timeSpan.GetValueOrDefault();
			if ((object)taskSweep == null)
			{
				taskSweep = Timer(TaskTicks.Linger, repeat: false, SweepTasks);
			}
			taskSweep.Stop();
			taskSweep.Interval = ((valueOrDefault > TimeSpan.FromMilliseconds(1L)) ? valueOrDefault : TimeSpan.FromMilliseconds(1L));
			taskSweep.Start();
		}
		else
		{
			taskSweep?.Stop();
		}
	}

	private void SweepTasks()
	{
		IReadOnlyList<string> readOnlyList = TaskTicks.Due(settings.IslandTasks, DateTimeOffset.Now);
		if (readOnlyList.Count > 0)
		{
			settings.IslandTasks = TaskTicks.Without(settings.IslandTasks, readOnlyList);
			state.Tasks = settings.IslandTasks;
			Persist();
			island.TasksGone(readOnlyList);
		}
		ArmTaskSweep();
	}

	private void Persist()
	{
		store.Replace(settings, save: false);
		saveSoon.Stop();
		saveSoon.Start();
		ui?.Publish();
	}

	private void RefreshBig()
	{
		state.Shelf?.Refresh();
		if (state.Widget == BigWidget.Calendar && state.CalendarAccess == CalendarAccess.Granted)
		{
			LoadCalendar();
		}
		else
		{
			island.Redraw();
		}
	}

	private async Task LoadCalendar(bool ask = false)
	{
		if (state.CalendarAccess != CalendarAccess.Granted && !ask)
		{
			island.Redraw();
			return;
		}
		var (access, calendarEvents) = await CalendarSource.DayAsync(state.CalendarDay);
		state.CalendarAccess = ((access == CalendarSource.Access.Granted) ? CalendarAccess.Granted : CalendarAccess.Denied);
		state.CalendarEvents = calendarEvents;
		if (ask && access != CalendarSource.Access.Granted)
		{
			CalendarSource.OpenCalendar();
		}
		island.Redraw();
	}

	private void ArmTimer()
	{
		if (!(timerEnd == null) && islandTimer != null)
		{
			timerEnd.Stop();
			DateTimeOffset? endsAt = islandTimer.EndsAt;
			if (endsAt.HasValue)
			{
				DateTimeOffset valueOrDefault = endsAt.GetValueOrDefault();
				TimeSpan timeSpan = valueOrDefault - DateTimeOffset.Now;
				timerEnd.Interval = ((timeSpan < TimeSpan.FromMilliseconds(50L)) ? TimeSpan.FromMilliseconds(50L) : timeSpan);
				timerEnd.Start();
			}
			island.Redraw();
		}
	}

	private void TimerFinished()
	{
		Log.Info("timer: time's up");
		TimeSpan? sound = TimerAlarm.Ring(state.AlarmSound, state.AlarmVolume);
		if (ducker != null)
		{
			DuckNext(ducker.Ring(mixer.KeyForProcess(Environment.ProcessId), state.AlarmVolume, TimerDuck.Hold(sound)));
		}
		if (!MeloraLock.Up)
		{
			state.TimerNotice = TimeSpan.FromSeconds(islandTimer?.Duration ?? 0.0);
			island.Update(open: true);
			UpdateVisibility();
			if ((object)timerNoticeEnd == null)
			{
				timerNoticeEnd = Timer(Melora.Island.Island.TimerSeconds, repeat: false, EndTimerNotice);
			}
			timerNoticeEnd.Stop();
			timerNoticeEnd.Start();
		}
	}

	private void DuckNext(TimeSpan? next)
	{
		duckStep?.Stop();
		if (next.HasValue)
		{
			TimeSpan valueOrDefault = next.GetValueOrDefault();
			if (!(duckStep == null))
			{
				duckStep.Interval = ((valueOrDefault < TimeSpan.FromMilliseconds(1L)) ? TimeSpan.FromMilliseconds(1L) : valueOrDefault);
				duckStep.Start();
			}
		}
	}

	private void DuckAppsChanged()
	{
		TimerDucker timerDucker = ducker;
		if (timerDucker != null && timerDucker.Waiting)
		{
			ducker.Recover();
		}
	}

	private void EndTimerNotice()
	{
		timerNoticeEnd?.Stop();
		if (state.TimerNotice.HasValue)
		{
			state.TimerNotice = null;
			island.Update();
			UpdateVisibility();
		}
	}

	private void CaptionClicked()
	{
		if (state.TimerNotice.HasValue)
		{
			TimerAlarm.Stop();
			if (ducker != null)
			{
				DuckNext(ducker.Release());
			}
			islandTimer?.Reset();
			EndTimerNotice();
		}
	}

	private void ShowCharging(double level)
	{
		if (settings.Island && settings.Charging && !state.Open)
		{
			bool flag = state.Hud == null || hudLeaving;
			hudLeaving = false;
			hudClear.Stop();
			state.Hud = new LevelHud(LevelKind.Charging, Math.Clamp(level, 0.0, 1.0), Muted: false, "bolt.fill");
			island.Apply(flag ? Melora.Island.Island.Open : new Spring(0.25, 0.9));
			if (!flag)
			{
				island.RedrawLayer();
			}
			UpdateVisibility();
			hudEnd.Stop();
			hudEnd.Interval = TimeSpan.FromSeconds(3L);
			hudEnd.Start();
		}
	}

	private void HeadphonesChanged()
	{
		List<OutputDevice> list = outputs.Outputs.ToList();
		OutputDevice outputDevice = list.FirstOrDefault((OutputDevice d) => d.Kind == OutputKind.Bluetooth && Symbol(d) != null);
		HashSet<string> hashSet = list.Select((OutputDevice d) => d.Id).ToHashSet();
		HashSet<string> hashSet2 = knownOutputs;
		knownOutputs = hashSet;
		state.HeadphonesPlaying = outputDevice != null && outputDevice.Id == outputs.DefaultId;
		if (outputDevice == null)
		{
			if (state.IdleHeadphones != null)
			{
				state.IdleHeadphones = null;
				state.PinnedHeadphones = false;
				state.ForceHeadphones = false;
				batteryTimer?.Stop();
				island.Update();
				UpdateVisibility();
			}
			return;
		}
		string symbol = Symbol(outputDevice);
		if (state.IdleHeadphones?.Name != outputDevice.Name)
		{
			state.IdleHeadphones = new HeadphonesInfo(outputDevice.Name, symbol);
			ReadBattery(outputDevice.Name, symbol, moment: false);
			if ((object)batteryTimer == null)
			{
				batteryTimer = Timer(TimeSpan.FromSeconds(120L), repeat: true, delegate
				{
					HeadphonesInfo idleHeadphones = state.IdleHeadphones;
					if ((object)idleHeadphones != null)
					{
						ReadBattery(idleHeadphones.Name, idleHeadphones.Symbol, moment: false, retry: false);
					}
				});
			}
			batteryTimer.Stop();
			batteryTimer.Start();
		}
		if (hashSet2 != null && !hashSet2.Contains(outputDevice.Id) && settings.HeadphonesMoment && true)
		{
			ShowHeadphones(outputDevice.Name, symbol);
		}
		static string? Symbol(OutputDevice d)
		{
			OutputKind kind = d.Kind;
			bool flag = (uint)(kind - 1) <= 1u;
			if (flag && !d.Name.Contains("speaker", StringComparison.OrdinalIgnoreCase))
			{
				object obj = AppleProximity.SymbolForName(d.Name);
				if (obj == null)
				{
					if (d.Kind != OutputKind.Bluetooth)
					{
						return null;
					}
					obj = "headphones";
				}
				return (string?)obj;
			}
			return null;
		}
	}

	private void ShowHeadphones(string name, string symbol)
	{
		if (state.Mode != IslandMode.Player)
		{
			Log.Info("headphones: " + symbol + " connected");
			state.Headphones = new HeadphonesInfo(name, symbol);
			island.Update(open: true);
			UpdateVisibility();
			EndHeadphones(Melora.Island.Island.DeviceSeconds + TimeSpan.FromSeconds(6L));
			ReadBattery(name, symbol, moment: true);
		}
	}

	private void EndHeadphones(TimeSpan after)
	{
		if ((object)headphonesEnd == null)
		{
			headphonesEnd = Timer(after, repeat: false, HeadphonesLeave);
		}
		headphonesClear?.Stop();
		headphonesLeaving = false;
		headphonesEnd.Stop();
		headphonesEnd.Interval = after;
		headphonesEnd.Start();
	}

	private void HeadphonesLeave()
	{
		HeadphonesInfo headphones = state.Headphones;
		if ((object)headphones == null)
		{
			return;
		}
		if (IslandWanted(true && model.HasMusic(DateTimeOffset.Now), headphones))
		{
			state.Headphones = null;
			island.Update();
			UpdateVisibility();
			return;
		}
		headphonesLeaving = true;
		island.SetVisible(show: false);
		if ((object)headphonesClear == null)
		{
			headphonesClear = Timer(Melora.Island.Island.FadeDuration + TimeSpan.FromSeconds(0.05), repeat: false, delegate
			{
				if (!(state.Headphones == null) && headphonesLeaving)
				{
					headphonesLeaving = false;
					state.Headphones = null;
					island.Apply(Melora.Island.Island.Close);
					UpdateVisibility();
				}
			});
		}
		headphonesClear.Stop();
		headphonesClear.Start();
	}

	private async Task ReadBattery(string name, string symbol, bool moment, bool retry = true)
	{
		bool apple = symbol.StartsWith("airpods", StringComparison.Ordinal) || name.Contains("beats", StringComparison.OrdinalIgnoreCase);
		HeadphoneDetails d = null;
		double[] pauses = ((!retry) ? new double[1] : new double[4] { 0.0, 1.5, 1.5, 2.0 });
		for (int i = 0; i < pauses.Length; i++)
		{
			HeadphoneDetails headphoneDetails = d;
			if ((object)headphoneDetails != null && headphoneDetails.Battery.HasValue)
			{
				break;
			}
			if (pauses[i] > 0.0)
			{
				await Task.Delay(TimeSpan.FromSeconds(pauses[i]));
			}
			d = (await HeadphonesBattery.ReadAsync(name, apple && i == 0)) ?? d;
		}
		if (d == null)
		{
			return;
		}
		OnUi(Guarded("headphones: battery", delegate
		{
			HeadphonesInfo idleHeadphones = state.IdleHeadphones;
			if ((object)idleHeadphones != null && idleHeadphones.Name == name)
			{
				state.IdleHeadphones = With(idleHeadphones);
			}
			HeadphonesInfo headphones = state.Headphones;
			if ((object)headphones != null && headphones.Name == name)
			{
				state.Headphones = With(headphones);
				if (moment && d.Battery.HasValue)
				{
					EndHeadphones(Melora.Island.Island.DeviceSeconds);
				}
			}
			island.RedrawLayer();
		}));
		HeadphonesInfo With(HeadphonesInfo h)
		{
			return h with
			{
				Symbol = (d.Symbol ?? h.Symbol),
				Battery = (d.Battery ?? h.Battery),
				Left = (d.Left ?? h.Left),
				Right = (d.Right ?? h.Right),
				Case = (d.Case ?? h.Case)
			};
		}
	}

	private void HeadphonesFromTray()
	{
		if (!(state.IdleHeadphones == null) && state.Lock == LockIndicator.None)
		{
			if ((state.PinnedHeadphones && state.HasMusic) || state.Mode == IslandMode.HeadphonesOpen)
			{
				state.PinnedHeadphones = false;
				state.ForceHeadphones = false;
				state.Open = false;
				state.ShowDevices = false;
				island.Update();
				UpdateVisibility();
			}
			else
			{
				state.PinnedHeadphones = state.HasMusic;
				state.ForceHeadphones = true;
				state.ShowDevices = false;
				state.Page = IslandPage.Home;
				state.Hovered = true;
				state.Open = true;
				UpdateVisibility();
				island.Update(open: true);
				island.HoldOpen(TimeSpan.FromSeconds(5L));
				ReadBattery(state.IdleHeadphones.Name, state.IdleHeadphones.Symbol, moment: false);
			}
		}
	}

	private IEnumerable<MenuItem> HeadphonesMenu()
	{
		HeadphonesInfo idleHeadphones = state.IdleHeadphones;
		if ((object)idleHeadphones != null)
		{
			string text = Strings.Get("M9.Menu.ShowHeadphones");
			int? battery = idleHeadphones.Battery;
			object obj;
			if (battery.HasValue)
			{
				int valueOrDefault = battery.GetValueOrDefault();
				obj = $" ({idleHeadphones.Name}, {valueOrDefault}%)";
			}
			else
			{
				obj = " (" + idleHeadphones.Name + ")";
			}
			yield return new MenuItem(text + (string?)obj, HeadphonesFromTray);
		}
	}

	private void ApplyKeys()
	{
		bool num = settings.KeySounds && true;
		bool flag = settings.SpeedShown && true;
		if (num)
		{
			keySets = KeySet.All(KeySet.Recorded(KeySetFolders.All()));
			this.keySet = KeySet.Find(settings.KeyProfile, keySets);
			if (keyPlayer == null)
			{
				keyPlayer = new KeySoundPlayer();
			}
			keyPlayer.SetLoudness(settings.KeyVolume);
			KeySoundPlayer keySoundPlayer = keyPlayer;
			KeySet keySet = this.keySet;
			KeySet set = keySet;
			KeySoundPlayer player = keySoundPlayer;
			Task.Run(delegate
			{
				player.Warm(set);
			});
		}
		if (num || flag)
		{
			if (keyHook == null)
			{
				keyHook = new KeyboardHook();
			}
			keyHook.Listen("keys", OnKey);
			keyHook.Paused = Monitors.FullScreenInFront();
		}
		else if (keyHook != null)
		{
			keyHook.Listen("keys", null);
		}
		speed.ColorId = settings.SpeedColor;
		speed.Best = settings.SpeedBest;
		if (flag)
		{
			if (buddy == null)
			{
				buddy = new BuddyWindow(graphics, fonts, speed, () => keyClock.Elapsed.TotalSeconds);
				buddy.Moved = delegate(double[] xy)
				{
					settings.BuddyOrigin = xy;
					Persist();
				};
				dozeOff = Timer(TimeSpan.FromSeconds(120L), repeat: false, delegate
				{
					speed.Sleepy = true;
					buddy?.Redraw();
				});
				burstEnd = Timer(TimeSpan.FromSeconds(2.0), repeat: false, BurstEnded);
				celebrateEnd = Timer(TimeSpan.FromSeconds(4L), repeat: false, delegate
				{
					speed.NewBest = false;
					buddy?.Redraw();
				});
				pressUp = Timer(TimeSpan.FromMilliseconds(70L), repeat: false, delegate
				{
					buddy?.Redraw();
				});
			}
			speed.Music = state.HasMusic && (model.Track?.Playing ?? false);
			buddy.Show(settings.BuddyOrigin);
			dozeOff.Start();
		}
		else if (buddy != null)
		{
			buddy.Hide();
			speed.Stop();
			speed.NewBest = false;
			DispatcherQueueTimer[] array = new DispatcherQueueTimer[4] { dozeOff, burstEnd, celebrateEnd, pressUp };
			for (int num2 = 0; num2 < array.Length; num2++)
			{
				array[num2]?.Stop();
			}
		}
	}

	private void OnKey(KeyStroke k)
	{
		if (settings.KeySounds && keyPlayer != null)
		{
			KeyKind kind = KeyKinds.Of(k.Vk);
			if (k.Down)
			{
				keyPlayer.Press(kind, keySet, settings.KeyVolume);
			}
			else if (settings.KeyRelease)
			{
				keyPlayer.Release(kind, keySet, settings.KeyVolume);
			}
		}
		if (!k.Down || k.Shortcut || !settings.SpeedShown)
		{
			return;
		}
		StrokeKind? strokeKind = SpeedCounter.KindOf(k.Vk);
		if (!strokeKind.HasValue)
		{
			return;
		}
		StrokeKind stroke = strokeKind.GetValueOrDefault();
		double at = keyClock.Elapsed.TotalSeconds;
		queue.TryEnqueue(delegate
		{
			Guard.Run("michael: key", delegate
			{
				Stroke(stroke, at);
			});
		});
	}

	private void Stroke(StrokeKind kind, double at)
	{
		if (buddy != null)
		{
			speed.Sleepy = false;
			speed.Music = state.HasMusic && (model.Track?.Playing ?? false);
			speed.Stroke(kind, at);
			buddy.Redraw(pressed: true);
			pressUp?.Stop();
			pressUp?.Start();
			burstEnd?.Stop();
			burstEnd?.Start();
			dozeOff?.Stop();
			dozeOff?.Start();
		}
	}

	private void BurstEnded()
	{
		if (speed.BurstEnded(keyClock.Elapsed.TotalSeconds))
		{
			Log.Info($"michael: a new record, {speed.Best} wpm");
			settings.SpeedBest = speed.Best;
			Persist();
			celebrateEnd?.Stop();
			celebrateEnd?.Start();
			buddy?.Celebrate();
		}
		else
		{
			if (settings.SpeedBest != speed.Best)
			{
				settings.SpeedBest = speed.Best;
				Persist();
			}
			buddy?.Redraw();
		}
	}

	private void BuddyMusic()
	{
		bool flag = state.HasMusic && (model.Track?.Playing ?? false);
		if (speed.Music != flag)
		{
			speed.Music = flag;
			buddy?.Redraw();
		}
	}

	private void M9Command(UiMessage m)
	{
		switch (m.Name)
		{
		case "keys.preview":
		{
			string text = m.Text;
			if (text == null)
			{
				break;
			}
			KeySet set = KeySet.Find(text, KeySet.All(KeySet.Recorded(KeySetFolders.All())));
			if (keyPlayer == null)
			{
				keyPlayer = new KeySoundPlayer();
			}
			keyPlayer.SetLoudness(settings.KeyVolume);
			KeySoundPlayer player = keyPlayer;
			double volume = settings.KeyVolume;
			List<(double at, bool press, KeyKind kind)> steps = (from k in PreviewKeys.SelectMany(((double at, KeyKind kind) k) => new (double at, bool press, KeyKind kind)[2]
				{
					(k.at, true, k.kind),
					(k.at + 0.075, false, k.kind)
				})
				orderby k.at
				select k).ToList();
			Task.Run(async delegate
			{
				Stopwatch started = Stopwatch.StartNew();
				foreach (var item2 in steps)
				{
					double item = item2.at;
					bool press = item2.press;
					KeyKind kind = item2.kind;
					TimeSpan timeSpan = TimeSpan.FromSeconds(item) - started.Elapsed;
					if (timeSpan > TimeSpan.Zero)
					{
						await Task.Delay(timeSpan);
					}
					if (press)
					{
						player.Press(kind, set, volume);
					}
					else
					{
						player.Release(kind, set, volume);
					}
				}
			});
			break;
		}
		case "speed.reset":
			speed.Best = 0;
			settings.SpeedBest = 0;
			Persist();
			buddy?.Redraw();
			break;
		case "desktop.arrange":
			Arrange(m.Text);
			break;
		}
	}

	private void AskedForPreview(UiMessage m)
	{
		PreviewMessage previewMessage = Previews.Asked(m);
		if (previewMessage == null)
		{
			Log.Info($"preview: a question that can't be answered ({m.Preview?.Kind}/{m.Preview?.Part})");
			return;
		}
		if (previews == null)
		{
			previews = new PreviewMaker(graphics, fonts, PreviewWorldNow, delegate(UiMessage a)
			{
				ui?.Tell(a);
			});
		}
		previews.Ask(previewMessage);
	}

	private PreviewWorld PreviewWorldNow()
	{
		DateTimeOffset now = DateTimeOffset.Now;
		object obj;
		if (state.HasMusic)
		{
			Track track = model.Track;
			if ((object)track != null)
			{
				obj = track with
				{
					Position = model.PositionAt(now)
				};
				goto IL_003d;
			}
		}
		obj = null;
		goto IL_003d;
		IL_003d:
		Track track2 = (Track)obj;
		return new PreviewWorld(settings, track2, (track2 == null) ? null : previewCover, LicenceNow().Status, (!settings.Weather) ? null : weather?.Forecast, desktop.LiveSupport.CanMake);
	}

	private static ScreenSaverBefore? Kept(MeloraSettings s)
	{
		Dictionary<string, JsonElement>? other = s.Other;
		if (other == null || !other.TryGetValue("screenSaverBefore", out var value))
		{
			return null;
		}
		return ScreenSaverBefore.FromJson(value);
	}

	private void StartScreenSaver(TrayIcon tray)
	{
		scrThere = File.Exists(ScrPath);
		saver = new ScreenSaverKeeper(new ScreenSaverSystem(), new SettingsMemory(this));
		tray.ScreenSaverAsked = delegate(nint what, nint pid)
		{
			Guard.Run("screen saver: asked", delegate
			{
				ScreenSaverAsked((int)what, (int)pid);
			});
		};
		tray.SessionEnding = delegate
		{
			Guard.Run("screen saver: the session ends", delegate
			{
				ScreenSaverKeeper? screenSaverKeeper = saver;
				if (screenSaverKeeper != null && screenSaverKeeper.Restore(broadcast: false) == ScreenSaverRestore.Replaced)
				{
					MarkScreenSaverOff("changed");
				}
			});
		};
		MeloraLock.ScreenSaverOn = () => saver?.Registered ?? false;
		licence.Changed += delegate
		{
			Guard.Run("screen saver: the licence", ApplyScreenSaver);
		};
		ApplyScreenSaver();
		if (ScreenSaverSettingsAtStart)
		{
			queue.TryEnqueue(delegate
			{
				Guard.Run("screen saver: its settings", OpenScreenSaverSettings);
			});
		}
	}

	private void ApplyScreenSaver()
	{
		if (saver == null)
		{
			return;
		}
		bool registered = saver.Registered;
		ScreenSaverOutcome screenSaverOutcome = saver.Apply(new ScreenSaverWish(settings.ScreenSaver, settings.ScreenSaverMinutes, settings.ScreenSaverPassword, true, ScrPath, scrThere));
		int? pickedMinutes = saver.PickedMinutes;
		if (pickedMinutes.HasValue)
		{
			int valueOrDefault = pickedMinutes.GetValueOrDefault();
			if (settings.ScreenSaverMinutes <= 0)
			{
				settings.ScreenSaverMinutes = valueOrDefault;
				store.Replace(settings);
				ui?.Publish();
			}
		}
		if ((uint)(screenSaverOutcome - 3) <= 1u)
		{
			TripScreenSaver(saver.Problem ?? "register");
		}
		else if (registered != saver.Registered)
		{
			MeloraLock.Apply();
		}
	}

	private void TripScreenSaver(string why)
	{
		MarkScreenSaverOff(why);
		ApplyScreenSaver();
		MeloraLock.Apply();
		ui?.Publish();
	}

	private void MarkScreenSaverOff(string why)
	{
		string text = ((why == "start") ? "screen saver: Melora Lock didn't come twice ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Â ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã¢â‚¬Â¦Ãƒâ€šÃ‚Â¡ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬Ãƒâ€¦Ã‚Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â the switch is off" : ((!(why == "changed")) ? "screen saver: Windows refused Melora's twice ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Â ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã¢â‚¬Â¦Ãƒâ€šÃ‚Â¡ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬Ãƒâ€¦Ã‚Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â the switch is off" : "screen saver: another one was picked in Windows ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Â ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã¢â‚¬Â¦Ãƒâ€šÃ‚Â¡ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬Ãƒâ€¦Ã‚Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â the switch is off"));
		Log.Warn(text);
		settings.ScreenSaver = false;
		MeloraSettings MeloraSettings = settings;
		if (MeloraSettings.Other == null)
		{
			Dictionary<string, JsonElement> dictionary = (MeloraSettings.Other = new Dictionary<string, JsonElement>());
		}
		settings.Other["screenSaverFuse"] = JsonSerializer.SerializeToElement(why);
		store.Replace(settings);
	}

	private void ScreenSaverIncoming(MeloraSettings s)
	{
		bool flag = settings.Other?.ContainsKey("screenSaverFuse") ?? false;
		if (TaskbarFuse.KeepOff(s.ScreenSaver, s.Other?.ContainsKey("screenSaverFuse") ?? false, settings.ScreenSaver, flag))
		{
			s.ScreenSaver = false;
		}
		if (s.ScreenSaver && !settings.ScreenSaver)
		{
			if (flag)
			{
				settings.Other.Remove("screenSaverFuse");
			}
			saver?.Reset();
		}
	}

	private void ScreenSaverAsked(int what, int pid)
	{
		switch (what)
		{
		case 2:
			OpenScreenSaverSettings();
			return;
		case 3:
			HostShown(pid);
			return;
		case 4:
			HostGone(pid, failed: false);
			return;
		case 5:
			HostGone(pid, failed: true);
			return;
		}
		Log.Info($"screen saver: an ask Melora doesn't know ({what})");
	}

	private void HostShown(int pid)
	{
		Process process = null;
		try
		{
			process = Process.GetProcessById(pid);
			process.Exited += delegate
			{
				queue.TryEnqueue(delegate
				{
					Guard.Run("screen saver: the host ended", delegate
					{
						HostGone(pid, failed: false, ended: true);
					});
				});
			};
			process.EnableRaisingEvents = true;
		}
		catch (Exception ex) when (((ex is ArgumentException || ex is InvalidOperationException || ex is Win32Exception) ? 1 : 0) != 0)
		{
			Log.Info($"screen saver: Melora Lock from Melora.exe {pid} ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Â ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã¢â‚¬Â¦Ãƒâ€šÃ‚Â¡ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬Ãƒâ€¦Ã‚Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â that process is gone already ({ex.GetType().Name})");
			process?.Dispose();
			return;
		}
		ForgetHost();
		saverHost = process;
		Log.Info($"screen saver: Melora Lock is up in Melora.exe {pid} ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Â ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã¢â‚¬Â¦Ãƒâ€šÃ‚Â¡ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬Ãƒâ€¦Ã‚Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â this Melora's stays away meanwhile");
		MeloraLock.ScreenSaverElsewhere(up: true);
		desktop.Glow.Away(on: true);
	}

	private void HostGone(int pid, bool failed, bool ended = false)
	{
		if (saverHost != null && SameProcess(saverHost, pid))
		{
			Log.Info(ended ? $"screen saver: Melora.exe {pid} ended ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Â ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã¢â‚¬Â¦Ãƒâ€šÃ‚Â¡ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬Ãƒâ€¦Ã‚Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â this Melora goes on" : $"screen saver: Melora Lock in Melora.exe {pid} has gone ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Â ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã¢â‚¬Â¦Ãƒâ€šÃ‚Â¡ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬Ãƒâ€¦Ã‚Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â this Melora goes on");
			ForgetHost();
			MeloraLock.ScreenSaverElsewhere(up: false);
			desktop.Glow.Away(on: false);
		}
		if (!failed)
		{
			return;
		}
		Log.Info($"screen saver: Melora Lock couldn't come in Melora.exe {pid}");
		if (settings.ScreenSaver)
		{
			ScreenSaverKeeper? screenSaverKeeper = saver;
			if (screenSaverKeeper != null && screenSaverKeeper.StartFailed())
			{
				TripScreenSaver(saver.Problem ?? "start");
			}
		}
	}

	private static bool SameProcess(Process p, int pid)
	{
		try
		{
			return p.Id == pid;
		}
		catch (InvalidOperationException)
		{
			return false;
		}
	}

	private void ForgetHost()
	{
		Process process = saverHost;
		saverHost = null;
		if (process != null)
		{
			try
			{
				process.EnableRaisingEvents = false;
			}
			catch (InvalidOperationException)
			{
			}
			process.Dispose();
		}
	}

	private void OpenScreenSaverSettings()
	{
		
		if (!true)
		{
			ui.Show("code", island.SheetAnchor());
		}
		else
		{
			ui.Show("mini.show", tray?.IconRect(), "general");
		}
	}

	private void StopScreenSaver()
	{
		try
		{
			ScreenSaverKeeper? screenSaverKeeper = saver;
			if (screenSaverKeeper != null && screenSaverKeeper.Restore(broadcast: true) == ScreenSaverRestore.Replaced)
			{
				MarkScreenSaverOff("changed");
			}
		}
		catch (Exception e)
		{
			Log.Error("screen saver: Windows' own not put back at quit", e);
		}
		ForgetHost();
	}

	internal static void RestoreScreenSaverForUninstall()
	{
		try
		{
			MeloraSettings s = new SettingsStore(SettingsStore.DefaultPath, readOnly: true).Load();
			ScreenSaverRestore value = new ScreenSaverKeeper(new ScreenSaverSystem(), new KeptMemory(s)).Restore(broadcast: true);
			Log.Info($"uninstall: the screen saver ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Â ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã¢â‚¬Â¦Ãƒâ€šÃ‚Â¡ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬Ãƒâ€¦Ã‚Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â {value}");
		}
		catch (Exception e)
		{
			Log.Error("uninstall: the screen saver", e);
		}
	}

	private void SetUpTrayIcons(TrayIcon tray)
	{
		tray.MixerGlyph = (int size, bool light) => TrayGlyphs.MusicNote(graphics, fonts, size, light);
		tray.MixerTip = Strings.Get("Tray.MixerTip");
		tray.MixerClick = OpenMixer;
		tray.MixerHover = delegate
		{
			ui.Prestart(mini: false);
		};
		tray.BuildMixerMenu = () => new global::_003C_003Ez__ReadOnlyArray<MenuItem>(new MenuItem[2]
		{
			new MenuItem(Strings.Get("Mixer.SoundSettings"), OpenSoundSettings),
			new MenuItem(Strings.Get("Tray.HideMixerIcon"), delegate
			{
				ShowMixerIcon(on: false);
			})
		});
		tray.MixerShown = !MixerIconHidden;
		trayLook = queue.CreateTimer();
		trayLook.IsRepeating = false;
		trayLook.Tick += delegate
		{
			trayLook.Stop();
			Guard.Run("tray: icons on the taskbar", LookAtTrayIcons);
		};
		LookAgain(restart: true);
	}

	private void ShowMixerIcon(bool on)
	{
		if (tray != null)
		{
			SetFlag("mixerTrayIconHidden", !on);
			tray.MixerShown = on;
			Log.Info("tray: the mixer's icon " + (on ? "shown" : "hidden"));
			if (on)
			{
				LookAgain(restart: true);
			}
		}
	}

	private void LookAgain(bool restart)
	{
		if (!(trayLook == null))
		{
			if (restart)
			{
				trayLooks = 0;
			}
			if (trayLooks < TrayLooks.Length)
			{
				trayLook.Interval = TrayLooks[trayLooks];
				trayLook.Start();
			}
		}
	}

	private void LookAtTrayIcons()
	{
		if (tray == null)
		{
			return;
		}
		int num = trayLooks++;
		int num2 = ((!tray.MixerShown) ? 1 : 2);
		if (TrayPromote.Supported)
		{
			string processPath = Environment.ProcessPath;
			if (processPath != null)
			{
				if (TrayPromote.Promote(processPath) >= num2)
				{
					return;
				}
				if (trayLooks < TrayLooks.Length)
				{
					LookAgain(restart: false);
					return;
				}
				Log.Info("tray: Windows 11 doesn't list Melora's icons ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Â ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã¢â‚¬Â¦Ãƒâ€šÃ‚Â¡ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬Ãƒâ€¦Ã‚Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â the tip instead");
				goto IL_0075;
			}
		}
		if (num == 0)
		{
			LookAgain(restart: false);
			return;
		}
		goto IL_0075;
		IL_0075:
		TipOnce();
	}

	private void TipOnce()
	{
		if (tray == null)
		{
			return;
		}
		Dictionary<string, JsonElement>? other = settings.Other;
		if (other == null || !other.TryGetValue("trayIconsTipShown", out var value) || value.ValueKind != JsonValueKind.True)
		{
			bool num = !tray.OnTaskbar(1u) || (tray.MixerShown && !tray.OnTaskbar(2u));
			SetFlag("trayIconsTipShown", on: true);
			if (!num)
			{
				Log.Info("tray: the icons are on the taskbar already ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Â ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã¢â‚¬Â¦Ãƒâ€šÃ‚Â¡ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬Ãƒâ€¦Ã‚Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â no tip");
				return;
			}
			bool flag = Environment.OSVersion.Version.Build >= 22000;
			Log.Info("tray: the icons are under ^ ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Â ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã¢â‚¬Â¦Ãƒâ€šÃ‚Â¡ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬Ãƒâ€¦Ã‚Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â the tip");
			tray.Notify(Strings.Get("Tray.KeepTitle"), Strings.Get(flag ? "Tray.KeepText11" : "Tray.KeepText10"), warning: false);
		}
	}

	private static void OpenSoundSettings()
	{
		try
		{
			Process.Start(new ProcessStartInfo("ms-settings:sound")
			{
				UseShellExecute = true
			})?.Dispose();
		}
		catch (Exception e)
		{
			Log.Error("tray: sound settings", e);
		}
	}

	private void SheetShown(string name)
	{
		bool flag;
		switch (name)
		{
		case "code":
		case "welcome":
		case "whatsnew":
			flag = true;
			break;
		default:
			flag = false;
			break;
		}
	}

	private void StartSpan()
	{
		Melora.Platform.DesktopWallpaper windows = new Melora.Platform.DesktopWallpaper();
		span = new WallpaperSpanKeeper(windows, windows, new SpanMemory(this))
		{
			Changing = delegate
			{
				if (desktop.StepAside().Count > 0)
				{
					Log.Info("wallpaper span: Melora's windows out of explorer's way while Windows changes the picture");
				}
			}
		};
		licence.Changed += delegate
		{
			Guard.Run("wallpaper span: the licence", delegate
			{
				ApplySpan(byHand: false);
			});
		};
		TrayIcon trayIcon = tray;
		if (trayIcon != null)
		{
			Action desktopsOwn = trayIcon.ExplorerRestarted;
			trayIcon.ExplorerRestarted = delegate
			{
				desktopsOwn?.Invoke();
				queue.TryEnqueue(delegate
				{
					Guard.Run("wallpaper span: explorer back", delegate
					{
						if (!spanApplied.HasValue)
						{
							ApplySpan(byHand: false);
						}
					});
				});
			};
		}
		ApplySpan(byHand: false);
	}

	private bool SpanIncoming(MeloraSettings s)
	{
		bool flag = settings.Other?.ContainsKey("wallpaperSpanFuse") ?? false;
		if (TaskbarFuse.KeepOff(s.WallpaperSpan, s.Other?.ContainsKey("wallpaperSpanFuse") ?? false, settings.WallpaperSpan, flag))
		{
			s.WallpaperSpan = false;
		}
		if (!s.WallpaperSpan || settings.WallpaperSpan)
		{
			return false;
		}
		if (flag)
		{
			settings.Other.Remove("wallpaperSpanFuse");
		}
		span?.Reset();
		return true;
	}

	private void ApplySpan(bool byHand)
	{
		if (span == null)
		{
			return;
		}
		bool flag = settings.WallpaperSpan && true;
		if (flag == spanApplied && !byHand)
		{
			return;
		}
		SpanOutcome spanOutcome = span.Apply(flag, byHand);
		spanApplied = ((spanOutcome == SpanOutcome.NotYet) ? ((bool?)null) : new bool?(flag));
		bool flag2 = (uint)(spanOutcome - 3) <= 1u;
		if (flag2 && settings.WallpaperSpan)
		{
			MarkSpanOff(span.Problem ?? "set");
			spanApplied = false;
			ui?.Publish();
			if (spanOutcome == SpanOutcome.Tripped)
			{
				tray?.Notify(Strings.Get("Wallpapers.SpanFuseTitle"), Strings.Get("Wallpapers.SpanFuseText"));
			}
		}
	}

	private void MarkSpanOff(string why)
	{
		Log.Warn((why == "changed") ? "wallpaper span: another position was picked in Windows ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Â ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã¢â‚¬Â¦Ãƒâ€šÃ‚Â¡ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬Ãƒâ€¦Ã‚Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â the switch is off" : "wallpaper span: Windows refused Span twice ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Â ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã¢â‚¬Â¦Ãƒâ€šÃ‚Â¡ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬Ãƒâ€¦Ã‚Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â the switch is off");
		settings.WallpaperSpan = false;
		MeloraSettings MeloraSettings = settings;
		if (MeloraSettings.Other == null)
		{
			Dictionary<string, JsonElement> dictionary = (MeloraSettings.Other = new Dictionary<string, JsonElement>());
		}
		settings.Other["wallpaperSpanFuse"] = JsonSerializer.SerializeToElement(why);
		store.Replace(settings);
	}

	private void StopSpan()
	{
		if (span == null)
		{
			return;
		}
		try
		{
			if (span.PutBack() == SpanRestore.LeftAsIs && settings.WallpaperSpan)
			{
				MarkSpanOff("changed");
			}
		}
		catch (Exception e)
		{
			Log.Error("wallpaper span: Windows' position not put back at quit", e);
		}
	}

	internal static void RestoreSpanForUninstall()
	{
		try
		{
			MeloraSettings s = new SettingsStore(SettingsStore.DefaultPath, readOnly: true).Load();
			Melora.Platform.DesktopWallpaper windows = new Melora.Platform.DesktopWallpaper();
			SpanRestore value = new WallpaperSpanKeeper(windows, windows, new KeptSpanMemory(s)).PutBack();
			Log.Info($"uninstall: the wallpaper's span ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Â ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã¢â‚¬Â¦Ãƒâ€šÃ‚Â¡ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã†â€™Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬Ãƒâ€¦Ã‚Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â {value}");
		}
		catch (Exception e)
		{
			Log.Error("uninstall: the wallpaper's span", e);
		}
	}

	public App(bool demo = false)
	{
		App app = this;
		this.demo = demo;
		settings = store.Load();
		if (!demo)
		{
			try
			{
				string text = LoginItem.Follow(LoginItem.StartPath());
				if (text != null)
				{
					Log.Info("login item: was " + text + ", now this Melora");
				}
			}
			catch (Exception e)
			{
				Log.Error("login item: follow", e);
			}
		}
		boot.Lap("settings");
		licence = Melora.Licence.Licence.Instance;
		
		CompositionHost.EnsureDispatcherQueue();
		queue = DispatcherQueue.GetForCurrentThread();
		SynchronizationContext.SetSynchronizationContext(new VisualCapture.QueueContext(queue));
		UiStalls.WatchThisThread();
		lyrics = new LyricsHost(queue, () => app.settings, demo);
		Compositor compositor = new Compositor();
		graphics = new Graphics(compositor);
		fonts = new Fonts(graphics.DWrite);
		boot.Lap("graphics");
		state = new IslandState
		{
			BigStyle = settings.IslandBig,
			BigVinyl = settings.IslandBigVinyl,
			Scale = settings.IslandScaleClamped,
			TimerPageOn = settings.TimerPage,
			NotesPageOn = settings.NotesPage
		};
		island = new Islands(graphics, fonts, state)
		{
			Shape = ((settings.IslandShape == "floating") ? IslandShapeChoice.Floating : IslandShapeChoice.Classic),
			MonitorChoice = settings.IslandMonitor,
			HideInFullScreen = settings.HideInFullScreen,
			PositionAt = (double _) => app.model.PositionAt(DateTimeOffset.Now)
		};
		island.SetLook(settings.IslandLook == "glass", settings.GlassTint);
		island.OnPlayPause = PlayPause;
		island.OnNext = delegate
		{
			app.Skip(forward: true);
		};
		island.OnPrevious = delegate
		{
			app.Skip(forward: false);
		};
		island.OnSeek = Seek;
		island.OnCoverChanged = delegate
		{
			app.settings.IslandBigVinyl = app.state.BigVinyl;
			app.store.Save();
			app.ui?.Publish();
		};
		island.VisibilityChanged = delegate
		{
			app.UpdateVisibility();
			app.M9FullScreenChanged();
		};
		island.Seen = delegate(string what)
		{
			app.ui?.Tell(new UiMessage
			{
				Type = "island",
				Name = what
			});
		};
		island.OnCoverDropped = CoverDropped;
		island.Place();
		boot.Lap("island");
		IAudioOutputs audioOutputs2;
		if (!demo)
		{
			IAudioOutputs audioOutputs = new CoreAudioOutputs();
			audioOutputs2 = audioOutputs;
		}
		else
		{
			IAudioOutputs audioOutputs = new DemoOutputs();
			audioOutputs2 = audioOutputs;
		}
		outputs = audioOutputs2;
		IAppMixer appMixer2;
		if (!demo)
		{
			IAppMixer appMixer = new CoreAudioMixer();
			appMixer2 = appMixer;
		}
		else
		{
			IAppMixer appMixer = new DemoMixer();
			appMixer2 = appMixer;
		}
		mixer = appMixer2;
		state.Portable = Native.HasBattery();
		island.OnPickOutput = delegate(string id)
		{
			app.outputs.SetDefault(id);
		};
		island.OnSetVolume = delegate(double level)
		{
			app.outputs.SetVolume(level);
		};
		island.OnSetAppVolume = delegate(string key, double level)
		{
			app.mixer.SetVolume(key, level);
		};
		IslandAudio();
		boot.Lap("audio");
		IBrightness obj;
		if (!demo)
		{
			IBrightness brightness = new SystemBrightness();
			obj = brightness;
		}
		else
		{
			IBrightness brightness = new DemoBrightness();
			obj = brightness;
		}
		this.brightness = obj;
		systemVolume.Enabled = settings.HideSystemVolume && true;
		hudEnd = queue.CreateTimer();
		hudEnd.IsRepeating = false;
		hudEnd.Tick += delegate
		{
			Guard.Run("island: the level going", app.EndLevel);
		};
		hudClear = queue.CreateTimer();
		hudClear.IsRepeating = false;
		hudClear.Tick += delegate
		{
			Guard.Run("island: the level gone", delegate
			{
				app.hudClear.Stop();
				if (app.hudLeaving)
				{
					app.state.Hud = null;
					app.hudLeaving = false;
					app.island.Apply(Melora.Island.Island.Close);
				}
			});
		};
		peaksTimer = queue.CreateTimer();
		peaksTimer.IsRepeating = true;
		peaksTimer.Interval = TimeSpan.FromMilliseconds(33L);
		peaksTimer.Tick += delegate
		{
			Guard.Run("mixer: peaks", app.SendPeaks);
		};
		mixerSoon = queue.CreateTimer();
		mixerSoon.IsRepeating = false;
		mixerSoon.Interval = TimeSpan.FromMilliseconds(40L);
		mixerSoon.Tick += delegate
		{
			app.mixerSoon.Stop();
			Guard.Run("mixer: to the ui", delegate
			{
				app.ui?.Publish();
			});
		};
		WireLevels();
		boot.Lap("levels");
		MeloraLock = new LockController(graphics, fonts, queue, () => app.settings, MeloraParts.SingleInstance | MeloraParts.TrayIcons | MeloraParts.Island | MeloraParts.Hotkeys | MeloraParts.Taskbar | MeloraParts.Updater | MeloraParts.UiProcess | MeloraParts.DesktopScene | MeloraParts.Mixer | MeloraParts.LicenceWrites | MeloraParts.SettingsWrites | MeloraParts.ScreenSaverSetup | MeloraParts.RestoreAtExit | MeloraParts.LockScreenPicture | MeloraParts.SignInTile | MeloraParts.IdleLock | MeloraParts.SessionSounds | MeloraParts.MediaSessions | MeloraParts.Covers | MeloraParts.Lyrics | MeloraParts.Outputs | MeloraParts.MeloraLock | MeloraParts.LockSounds | MeloraParts.BeatGlow)
		{
			Position = () => app.model.PositionAt(DateTimeOffset.Now),
			PlayPause = PlayPause,
			Next = delegate
			{
				app.Skip(forward: true);
			},
			Previous = delegate
			{
				app.Skip(forward: false);
			},
			Seek = Seek,
			ToggleShuffle = delegate
			{
				bool? flag = app.model.Track?.Shuffle;
				if (flag.HasValue)
				{
					bool valueOrDefault = flag == true;
					app.model.BeginShuffle(DateTimeOffset.Now);
					if (!demo)
					{
						app.source?.SetShuffle(!valueOrDefault);
					}
					app.island.SetTrack(app.model.Track);
					app.UpdateVisibility();
				}
			},
			PickOutput = delegate(string id)
			{
				app.outputs.SetDefault(id);
			},
			SetVolume = delegate(double level)
			{
				app.outputs.SetVolume(level);
			},
			SettingsChanged = delegate
			{
				app.store.Save();
				app.ui?.Publish();
			},
			HotkeyChanged = HotkeyChanged,
			Allowed = () => true,
			GetText = Text,
			SetText = SetText
		};
		IslandAudio();
		boot.Lap("Melora lock");
		source = new MediaSessionSource(queue)
		{
			BrowserVideos = settings.BrowserVideos
		};
		source.Changed += MusicChanged;
		desktop = new DesktopFeature(graphics, fonts, queue, store, island.HandleOn, () => app.island.Monitors, island.BodyOn);
		desktop.PlayerCommands = new PlayerCommands(PlayPause, delegate
		{
			app.Skip(forward: true);
		}, delegate
		{
			app.Skip(forward: false);
		}, delegate
		{
			app.MeloraLock.ToggleShuffle?.Invoke();
		}, Seek);
		desktop.Glow.DeafChanged += delegate
		{
			app.ui?.Publish();
		};
		desktop.LiveTroubleChanged += delegate
		{
			app.ui?.Publish();
		};
		desktop.MainSceneChanged += delegate
		{
			app.taskbar?.SetScene(app.desktop.MainSceneLuma);
		};
		boot.Lap("desktop");
		island.MonitorsChanged += desktop.Glow.Rearrange;
		displays = ReadDisplays();
		pauseEnd = queue.CreateTimer();
		pauseEnd.IsRepeating = false;
		pauseEnd.Tick += delegate
		{
			app.pauseEnd.Stop();
			Guard.Run("island: the long pause", app.UpdateVisibility);
		};
		saveSoon = queue.CreateTimer();
		saveSoon.IsRepeating = false;
		saveSoon.Interval = TimeSpan.FromSeconds(0.4);
		saveSoon.Tick += delegate
		{
			app.saveSoon.Stop();
			Guard.Run("settings: saving", delegate
			{
				app.store.Save();
			});
		};
		WireSeams();
		boot.Lap("lyrics");
		updater = new Updater(queue, Text, SetText);
		Updater obj2 = updater;
		obj2.Changed = (Action)Delegate.Combine(obj2.Changed, (Action)delegate
		{
			app.queue.TryEnqueue(delegate
			{
				Guard.Run("update: to the ui", delegate
				{
					app.ui?.Publish();
				});
			});
		});
		Updater obj3 = updater;
		obj3.Found = (Action)Delegate.Combine(obj3.Found, (Action)delegate
		{
			app.queue.TryEnqueue(delegate
			{
				Guard.Run("update: found", delegate
				{
					app.ui?.Show("update");
				});
			});
		});
		WatchGraphics();
		island.OnCaptionClicked = CaptionClicked;
	}

	private void WatchGraphics()
	{
		GpuBlock.Suspected += delegate(string adapter)
		{
			Guard.RunAsync("graphics: cut off?", async delegate
			{
				Log.Warn($"graphics: a device on {adapter} after ones on the graphics chip - Windows may have cut Melora off it; asked again in {GraphicsRestart.AskAgainAfter.TotalSeconds:F0} s");
				await Task.Delay(GraphicsRestart.AskAgainAfter);
				bool still;
				try
				{
					still = GpuBlock.StillSoftware();
				}
				catch (Exception ex)
				{
					Log.Warn("graphics: no device to ask with (" + ex.Message + "); left as it is");
					return;
				}
				if (!still)
				{
					Log.Info("graphics: the chip is back (a driver update, most likely)");
					GpuBlock.Clear();
				}
				else
				{
					queue.TryEnqueue(delegate
					{
						Guard.Run("graphics: restart", RestartForGraphics);
					});
				}
			});
		};
	}

	private void RestartForGraphics()
	{
		if (demo || RestartAfterQuit)
		{
			return;
		}
		string path = Path.Combine(MeloraData.Root, "graphics-restart.txt");
		DateTimeOffset? last = null;
		try
		{
			if (File.Exists(path))
			{
				last = GraphicsRestart.Read(File.ReadAllText(path));
			}
		}
		catch (Exception ex)
		{
			Log.Warn("graphics: the last restart's time couldn't be read (" + ex.Message + ")");
		}
		DateTimeOffset utcNow = DateTimeOffset.UtcNow;
		if (!GraphicsRestart.May(utcNow, last))
		{
			Log.Warn($"graphics: still drawn by the processor, but Melora restarted for it {(utcNow - last.Value).TotalMinutes:F0} min ago - it stays so until Melora is started again");
			return;
		}
		if (MeloraLock.Up)
		{
			if (!graphicsRestartWaits)
			{
				Log.Info("graphics: the restart waits for Melora Lock to go");
			}
			graphicsRestartWaits = true;
			return;
		}
		graphicsRestartWaits = false;
		try
		{
			File.WriteAllText(path, GraphicsRestart.Write(utcNow));
		}
		catch (Exception ex2)
		{
			Log.Warn("graphics: the restart's note couldn't be written (" + ex2.Message + "); no restart");
			return;
		}
		RestartAfterQuit = true;
		Quitting.Now("graphics: Windows cut Melora off the graphics chip; starting again to get it back");
	}

	private void GraphicsLockGone()
	{
		if (graphicsRestartWaits)
		{
			RestartForGraphics();
		}
	}

	private void WireLevels()
	{
		outputs.VolumeChanged += delegate(double level, bool muted, bool byMelora)
		{
			OnUi(delegate
			{
				systemVolume.VolumeChanged();
				if (!byMelora)
				{
					ShowLevel(LevelKind.Volume, level, muted);
				}
				IslandAudio();
				MixerChanged();
			});
		};
		outputs.OutputsChanged += delegate
		{
			OnUi(delegate
			{
				IslandAudio();
				MixerChanged();
			});
		};
		mixer.AppsChanged += delegate
		{
			OnUi(delegate
			{
				IslandAudio();
				MixerChanged();
				source?.Resync();
				DuckAppsChanged();
			});
		};
		brightness.Changed += delegate(double level, bool byUser)
		{
			OnUi(delegate
			{
				if (byUser)
				{
					ShowLevel(LevelKind.Brightness, level, muted: false);
				}
				MixerChanged();
			});
		};
	}

	private void OnUi(Action a)
	{
		if (queue.HasThreadAccess)
		{
			Guard.Run("ui", a);
			return;
		}
		queue.TryEnqueue(delegate
		{
			Guard.Run("ui", a);
		});
	}

	private void WireSeams()
	{
		DesktopWords.Factory = (object g) => new DesktopLyricsWords((Graphics)g, fonts, lyrics, () => settings);
		lyrics.Changed += delegate
		{
			LyricsSeams.OnUi(queue, "desktop scene: lyrics", delegate
			{
				desktop.SetLyrics(LyricsSeams.Scene(lyrics.Current));
			});
		};
		lockLyrics = new LockLyricsFeed(lyrics, queue, () => settings);
		lockLyrics.Changed += MeloraLock.LyricsChanged;
		MeloraLock.Lyrics = lockLyrics;
		MeloraLock.WordFrame = lockLyrics.Frame;
		MeloraLock.Glow = desktop.Glow;
		MeloraLock.Live = desktop.LiveSupport;
		MeloraLock.Licence = () => LicenceNow().Status;
		MeloraLock.CoversDesktop = delegate(bool up)
		{
			desktop.MeloraLock(up);
			if (up)
			{
				island.MirrorOff("Melora Lock");
			}
			if (up)
			{
				ui?.Tell(new UiMessage
				{
					Type = "island",
					Name = "MeloraLock"
				});
			}
			queue.TryEnqueue(delegate
			{
				Guard.Run("graphics: Melora Lock gone", GraphicsLockGone);
			});
		};
		BeatSignal.Beat += delegate
		{
			queue.TryEnqueue(delegate
			{
				Guard.Run("taskbar: beat", delegate
				{
					taskbar?.FeedBeat(BeatSignal.LevelNow);
				});
			});
		};
	}

	private void WantBeat()
	{
		BeatSignal.Want("taskbar", taskbar?.WantsBeat ?? false);
	}

	private void IslandAudio()
	{
		island.SetAudio(outputs.Outputs.ToList(), outputs.DefaultId, outputs.Volume, mixer.Apps.Where((AppAudio a) => a.Active).ToList());
		MeloraLock?.SetAudio(outputs.Outputs.ToList(), outputs.DefaultId, outputs.Volume);
	}

	private void MixerChanged()
	{
		if (!mixerSoon.IsRunning)
		{
			mixerSoon.Start();
		}
	}

	private void ShowLevel(LevelKind kind, double level, bool muted)
	{
		if (settings.Island && settings.Levels && state.LevelWanted(kind, island.Dragging))
		{
			level = Math.Clamp(level, 0.0, 1.0);
			bool num = state.Hud == null || hudLeaving;
			IslandMode mode = state.Mode;
			hudLeaving = false;
			hudClear.Stop();
			state.Hud = new LevelHud(kind, level, muted, LevelPanel.Symbol(kind, level, muted), state.Open);
			bool flag = num || state.Mode != mode;
			island.Apply(flag ? Melora.Island.Island.Open : Melora.Island.Island.LevelStep);
			if (!flag)
			{
				island.UpdateHud();
			}
			UpdateVisibility();
			hudEnd.Stop();
			hudEnd.Interval = Melora.Island.Island.HudSeconds;
			hudEnd.Start();
		}
	}

	private void EndLevel()
	{
		hudEnd.Stop();
		hudLeaving = true;
		UpdateVisibility();
		if (lastWanted)
		{
			hudLeaving = false;
			state.Hud = null;
			island.Apply(state.Open ? Melora.Island.Island.Open : Melora.Island.Island.Close);
		}
		else
		{
			hudClear.Stop();
			hudClear.Interval = Melora.Island.Island.FadeDuration + TimeSpan.FromSeconds(0.05);
			hudClear.Start();
		}
	}

	private MixerState MixerNow()
	{
		return new MixerState(outputs.Outputs, outputs.DefaultId, outputs.Volume, outputs.Muted, mixer.Apps, mixer.PerAppOutputSupported, brightness.Available ? new double?(brightness.Level) : ((double?)null));
	}

	private void OpenMixer()
	{
		
		if (!true)
		{
			ui.Show("code", island.SheetAnchor());
		}
		else
		{
			ui.Show("mixer", tray?.IconRect());
		}
	}

	private void WatchPeaks(bool on)
	{
		if (on && !peaksTimer.IsRunning)
		{
			peaksTimer.Start();
		}
		else if (!on && peaksTimer.IsRunning)
		{
			peaksTimer.Stop();
		}
	}

	private void SendPeaks()
	{
		if (ui == null)
		{
			WatchPeaks(on: false);
			return;
		}
		Dictionary<string, double> peaks = new Dictionary<string, double>(mixer.ReadPeaks()) { [""] = mixer.ReadMasterPeak() };
		ui.Tell(new UiMessage
		{
			Type = "peaks",
			Peaks = peaks
		});
	}

	private string? Text(string key)
	{
		Dictionary<string, JsonElement>? other = settings.Other;
		if (other == null || !other.TryGetValue(key, out var value))
		{
			return null;
		}
		if (value.ValueKind != JsonValueKind.String)
		{
			return value.ToString();
		}
		return value.GetString();
	}

	private void SetText(string key, string? value)
	{
		MeloraSettings MeloraSettings = settings;
		if (MeloraSettings.Other == null)
		{
			Dictionary<string, JsonElement> dictionary = (MeloraSettings.Other = new Dictionary<string, JsonElement>());
		}
		if (value == null)
		{
			settings.Other.Remove(key);
		}
		else
		{
			settings.Other[key] = JsonSerializer.SerializeToElement(value);
		}
		store.Replace(settings);
	}

	private void CheckForUpdates()
	{
		updater.Check(asked: true);
		ui?.Show("update");
	}

	private void SetFlag(string key, bool on)
	{
		MeloraSettings MeloraSettings = settings;
		if (MeloraSettings.Other == null)
		{
			Dictionary<string, JsonElement> dictionary = (MeloraSettings.Other = new Dictionary<string, JsonElement>());
		}
		settings.Other[key] = JsonSerializer.SerializeToElement(on);
		store.Replace(settings);
		ui?.Publish();
	}

	private void ShowForOpening()
	{
		
		string text = StartKinds.Opening(true, Welcomed);
		ui.Show(text, (!(text == "mini.show")) ? island.SheetAnchor() : tray?.IconRect());
	}

	private void After(TimeSpan wait, string what, Action action)
	{
		DispatcherQueueTimer timer = queue.CreateTimer();
		timer.Interval = wait;
		timer.IsRepeating = false;
		timer.Tick += delegate
		{
			timer.Stop();
			Guard.Run(what, action);
		};
		timer.Start();
	}

	private async Task Activate(string code)
	{
		await Task.CompletedTask;
		
	}

	private async Task Deactivate()
	{
		await Task.CompletedTask;
		
	}

	internal static global::Melora.Licence.Licence MakeLicence(MeloraSettings settings, bool readOnly)
	{
		return global::Melora.Licence.Licence.Instance;
	}
	private LicenceState LicenceNow()
	{
		return new LicenceState("activated", 0, null, null, true, null);
	}

	public void Run()
	{
		TrayIcon tray = new TrayIcon
		{
			DisplayChanged = delegate
			{
				Guard.Run("monitors changed", DisplaysChanged);
			},
			WallpaperChanged = WallpaperChanged,
			ExplorerRestarted = delegate
			{
				queue.TryEnqueue(delegate
				{
					Guard.Run("explorer restarted: the desktop", desktop.ExplorerRestarted);
				});
			},
			ClockChanged = delegate
			{
				Guard.Run("clock changed", desktop.ClockChanged);
			},
			BuildMenu = Menu
		};
		try
		{
			this.tray = tray;
			ui = new UiHost(queue, StateMessage);
			ui.Request += UiRequest;
			ui.Showing += SheetShown;
			ui.Disconnected += delegate
			{
				WatchPeaks(on: false);
				island.SheetUp = false;
				UpdateVisibility();
				previews?.Rest();
			};
			tray.MiddleClick = OpenMixer;
			SetUpTrayIcons(tray);
			boot.Lap("tray");
			MeloraLock.Fused = delegate
			{
				tray.Notify(Strings.Get("Lock.FuseTitle"), Strings.Get("Lock.FuseText"));
			};
			StartScreenSaver(tray);
			
			taskbar = new TaskbarController(queue, settings.Taskbar, delegate
			{
				settings.Taskbar.Enabled = false;
				SetFlag("taskbarFuse", on: true);
				WantBeat();
				tray.Notify(Strings.Get("Taskbar.FuseTitle"), Strings.Get("Taskbar.FuseText"));
			}, true);
			taskbar.SetScene(desktop.MainSceneLuma);
			taskbar.TrayTheme = delegate(bool? dark)
			{
				tray.TaskbarDark = dark;
			};
			taskbar.CantChange = delegate(bool cant)
			{
				Dictionary<string, JsonElement>? other2 = settings.Other;
				if ((other2 != null && other2.TryGetValue("taskbarCantChange", out var value3) && value3.ValueKind == JsonValueKind.True) != cant)
				{
					SetFlag("taskbarCantChange", cant);
				}
			};
			jam = new JamService(queue, delegate
			{
				Track? t = model.Track;
				return new JamService.Local(t?.Title ?? "", t?.Artist ?? "", t?.Album ?? "", t?.Duration ?? 0.0, (t == null) ? 0.0 : model.PositionAt(DateTimeOffset.Now), t?.Playing ?? false);
			}, delegate
			{
				PlayPause();
			}, delegate(double seconds)
			{
				Seek(seconds);
			}, () => settings, delegate
			{
				ui?.Publish();
			});
			if (settings.Other != null)
			{
				settings.Other.Remove("lyricFixState");
				settings.Other.Remove("lyricFixFor");
				settings.Other.Remove("lyricFixResults");
			}
			try
			{
				hotkey = new Hotkey
				{
					Pressed = OpenMixer,
					Changed = HotkeyChanged
				};
				if (!hotkey.Set(settings.MixerHotkey) && ((ReadOnlySpan<string>)MeloraSettings.MixerHotkeyDefaults).Contains(settings.MixerHotkey))
				{
					string typing = hotkey.Typing;
					string value = ((typing != null) ? ("types \"" + typing + "\" on a keyboard layout here") : "is taken");
					string was = settings.MixerHotkey;
					string text = MeloraSettings.MixerHotkeyDefaults.Where((string k) => k != was && k != "Ctrl+Alt+M").FirstOrDefault(hotkey.Set);
					if (text != null)
					{
						Log.Info($"hotkey: the mixer's {was} {value}, {text} instead");
						settings.MixerHotkey = text;
						Persist();
					}
					else
					{
						hotkey.Set(settings.MixerHotkey);
					}
				}
			}
			catch (Exception e)
			{
				Log.Error("hotkey", e);
			}
			boot.Lap("taskbar, hotkeys");
			StartSpan();
			WantBeat();
			tray.LeftClick = delegate
			{
				
				ui.Show(true ? "mini" : "code", true ? tray.IconRect() : island.SheetAnchor());
			};
			tray.Hover = delegate
			{
				ui.Prestart(true);
			};
			tray.WokenUp = ShowForOpening;
			tray.WeatherDemo = desktop.WeatherDemo;
			
			Guard.RunAsync("licence: the free days, from the helper", async delegate
			{
				await licence.RebindIfDueAsync();
				await licence.AskTrialIfDueAsync();
				
			});
			if (!demo)
			{
				updater.Start();
			}
			bool welcomed = Welcomed;
			Version version = typeof(Program).Assembly.GetName().Version;
			string text2 = (((object)version != null) ? $"{version.Major}.{version.Minor}.{version.Build}" : "0");
			Dictionary<string, JsonElement>? other = settings.Other;
			JsonElement value2;
			string text3 = ((other != null && other.TryGetValue("lastRunVersion", out value2) && value2.ValueKind == JsonValueKind.String) ? value2.GetString() : null);
			if (text3 != text2 && !demo)
			{
				MeloraSettings MeloraSettings = settings;
				if (MeloraSettings.Other == null)
				{
					Dictionary<string, JsonElement> dictionary = (MeloraSettings.Other = new Dictionary<string, JsonElement>());
				}
				settings.Other["lastRunVersion"] = JsonSerializer.SerializeToElement(text2);
				store.Replace(settings);
			}
			bool flag = welcomed && !demo && true && Melora.Updates.MeloraRelease.ShowsWhatsNew(text3, text2, welcomed, Melora.Updates.MeloraRelease.Bundled());
			if (flag)
			{
				After(TimeSpan.FromSeconds(1.5), "what's new", delegate
				{
					if (true)
					{
						ui.Show("whatsnew", island.SheetAnchor());
					}
				});
			}
			if (!welcomed && true && !demo)
			{
				After(TimeSpan.FromSeconds(1.5), "welcome", delegate
				{
					if (true)
					{
						ui.Show("welcome", island.SheetAnchor());
					}
				});
			}
			else if (!flag && !demo && StartKinds.Opens(Start))
			{
				After(StartKinds.OpenAfter, "opening", ShowForOpening);
			}
			queue.TryEnqueue(delegate
			{
				Guard.RunAsync("music: starting", async delegate
				{
					if (demo)
					{
						Log.Info("demo: Golden Hour by Nova Lane plays");
						model.Apply(Track.Demo, DateTimeOffset.Now);
						island.SetTrack(model.Track);
						lyrics.Follow(model.Track);
						Artwork artwork = DemoCover.Make(graphics, fonts);
						island.SetArtwork(artwork);
						desktop.SetArtwork(artwork);
						MeloraLock.SetArtwork(artwork);
						artworkKey = Track.Demo.ArtworkKey;
						artTint = artwork.Tint;
						taskbar?.SetCover(artwork.Average);
						byte[] array = await artwork.EncodePngAsync();
						artworkBytes = array;
						artworkBytesKey = Track.Demo.ArtworkKey;
						UpdateVisibility();
						ui?.Publish();
						return;
					}
					try
					{
						await source.StartAsync();
					}
					catch (Exception e2)
					{
						Log.Error("media sessions", e2);
					}
				});
			});
			boot.Lap("licence, updates");
			StartM9();
			boot.Lap("m9");
			Log.Info("startup: " + boot.Summary());
			NativeWindow.RunLoop();
			StopM9();
			if (saveSoon.IsRunning)
			{
				saveSoon.Stop();
				store.Save();
			}
			peaksTimer.Stop();
			mixerSoon.Stop();
			hudEnd.Stop();
			hudClear.Stop();
			ui.Dispose();
			Guard.Run("preview: clearing", delegate
			{
				previews?.Clear();
			});
			taskbar?.Dispose();
			jam?.Dispose();
			systemVolume.Dispose();
			hotkey?.Dispose();
			MeloraLock.Dispose();
			StopScreenSaver();
			StopSpan();
			mixer.Dispose();
			outputs.Dispose();
			brightness.Dispose();
			this.tray = null;
			desktop.Dispose();
			island.Dispose();
		}
		finally
		{
			if (tray != null)
			{
				((IDisposable)tray).Dispose();
			}
		}
	}

	private void WallpaperChanged()
	{
		Guard.Run("wallpaper: the UI", delegate
		{
			wallpaperChanges++;
			ui.Publish();
		});
		Guard.Run("wallpaper: the desktop", desktop.WallpaperChanged);
		Guard.Run("wallpaper: Melora lock", MeloraLock.WallpaperChanged);
	}

	private UiMessage StateMessage()
	{
		DateTimeOffset now = DateTimeOffset.Now;
		string text = model.Track?.ArtworkKey ?? "";
		UiMessage obj = new UiMessage
		{
			Type = "state",
			Settings = settings
		};
		Track track = model.Track;
		obj.Track = (((object)track != null) ? new TrackState(track, model.PositionAt(now), now.ToUnixTimeMilliseconds(), text) : null);
		obj.IslandMusic = state.HasMusic && !(model.Track?.NotMusic ?? false);
		obj.Licence = LicenceNow();
		obj.Login = LoginItem.IsOn();
		obj.Seq = settingsSeq;
		obj.Update = updater.State;
		Color? color = artTint;
		uint? tint;
		if (color.HasValue)
		{
			Color valueOrDefault = color.GetValueOrDefault();
			if (text.Length > 0 && text == artworkBytesKey)
			{
				tint = (uint)((valueOrDefault.A << 24) | (valueOrDefault.R << 16) | (valueOrDefault.G << 8) | valueOrDefault.B);
				goto IL_0156;
			}
		}
		tint = null;
		goto IL_0156;
		IL_0156:
		obj.Tint = tint;
		obj.Mixer = MixerNow();
		obj.GlowDeaf = desktop.Glow.Deaf;
		obj.HotkeysTaken = HotkeysTaken();
		obj.HotkeysTyping = HotkeysTyping();
		obj.Weather = WeatherNow();
		obj.Displays = displays;
		obj.ScreenSaverBlocked = saver?.Blocked;
		obj.LiveTrouble = desktop.LiveTrouble;
		obj.Wallpaper = wallpaperChanges;
		obj.WallpaperSet = ownWallpaperSet;
		UiMessage uiMessage = obj;
		if (text != sentArtworkKey && (text.Length == 0 || text == artworkBytesKey))
		{
			uiMessage.Artwork = ((text.Length > 0) ? artworkBytes : null);
			sentArtworkKey = text;
		}
		return uiMessage;
	}

	private void UiRequest(UiMessage m)
	{
		switch (m.Type)
		{
		case "hello":
			sentArtworkKey = "";
			WatchPeaks(on: false);
			island.SheetUp = false;
			UpdateVisibility();
			settingsSeq = 0L;
			RetryHotkeys();
			ApplyScreenSaver();
			break;
		case "settings":
		{
			MeloraSettings MeloraSettings = m.Settings;
			if (MeloraSettings == null)
			{
				break;
			}
			settingsSeq = Math.Max(settingsSeq, m.Seq.GetValueOrDefault());
			try
			{
				if (TaskbarFuse.KeepOff(MeloraSettings.Taskbar.Enabled, MeloraSettings.Other?.ContainsKey("taskbarFuse") ?? false, settings.Taskbar.Enabled, settings.Other?.ContainsKey("taskbarFuse") ?? false))
				{
					MeloraSettings.Taskbar.Enabled = false;
				}
				ScreenSaverIncoming(MeloraSettings);
				bool byHand = SpanIncoming(MeloraSettings);
				LetPlayerGo(MeloraSettings);
				KeepDesktopFallback(MeloraSettings, settings);
				// UI-owned feature toggles live in Other; the host's Other wins for
				// everything else (fuse flags, jam status), so merge just these.
				if (MeloraSettings.Other != null)
				{
					settings.Other ??= new Dictionary<string, JsonElement>();
					foreach (string key in new string[4] { "reduceMotion", "excludedApps", "translateLyrics", "translateLang" })
					{
						if (MeloraSettings.Other.TryGetValue(key, out var merged))
						{
							settings.Other[key] = merged;
						}
					}
				}
				// A sync-slider move while a song plays is that song's trim, not the
				// global one: remember it per track (host-side Other survives the
				// UI's settings round-trips, and is carried over just below).
				if (MeloraSettings.TranslateLyrics && !settings.TranslateLyrics)
				{
					lyrics.RefreshTranslations();
				}
				if (model.Track != null && Math.Abs(MeloraSettings.LyricsSync - settings.LyricsSync) > 0.0005)
				{
					LyricsOffset.Set(settings, model.Track.Title, model.Track.Artist, MeloraSettings.LyricsSyncSeconds);
				}
				MeloraSettings.Other = settings.Other;
				taskbar?.Update(MeloraSettings.Taskbar, MeloraSettings.Other);
				WantBeat();
				int num;
				int num2;
				if (!(MeloraSettings.IslandShape != settings.IslandShape))
				{
					num = ((MeloraSettings.IslandMonitor != settings.IslandMonitor) ? 1 : 0);
					if (num == 0 && !(MeloraSettings.GlowMonitor != settings.GlowMonitor))
					{
						num2 = ((MeloraSettings.Island != settings.Island) ? 1 : 0);
						goto IL_01a7;
					}
				}
				else
				{
					num = 1;
				}
				num2 = 1;
				goto IL_01a7;
				IL_01a7:
				bool flag = (byte)num2 != 0;
				if (MeloraSettings.MixerHotkey != settings.MixerHotkey)
				{
					hotkey?.Set(MeloraSettings.MixerHotkey);
				}
				RetryHotkeys();
				systemVolume.Enabled = MeloraSettings.HideSystemVolume && true;
				store.Replace(MeloraSettings, save: false);
				saveSoon.Stop();
				saveSoon.Start();
				bool num3 = MeloraSettings.IslandLook != settings.IslandLook || MeloraSettings.GlassTint != settings.GlassTint;
				bool flag2 = MeloraSettings.IslandScaleClamped != settings.IslandScaleClamped;
				bool browserVideos = MeloraSettings.BrowserVideos != settings.BrowserVideos;
				settings = MeloraSettings;
				if (browserVideos)
				{
					source.BrowserVideos = MeloraSettings.BrowserVideos;
					source.Resync();
				}
				ApplyScreenSaver();
				ApplySpan(byHand);
				if (num3)
				{
					island.SetLook(MeloraSettings.IslandLook == "glass", MeloraSettings.GlassTint);
				}
				ApplyM9Settings();
				if (flag2)
				{
					PreviewScale();
				}
				state.BigVinyl = MeloraSettings.IslandBigVinyl;
				island.HideInFullScreen = MeloraSettings.HideInFullScreen;
				island.Refresh();
				MeloraLock.Apply();
				if (num != 0)
				{
					island.Shape = ((MeloraSettings.IslandShape == "floating") ? IslandShapeChoice.Floating : IslandShapeChoice.Classic);
					island.MonitorChoice = MeloraSettings.IslandMonitor;
					island.Place();
				}
				UpdateVisibility();
				if (flag)
				{
					desktop.Glow.Rearrange();
				}
				break;
			}
			finally
			{
				ui?.Publish();
			}
		}
		case "command":
			switch (m.Name)
			{
			case "playpause":
				PlayPause();
				break;
			case "jam.host":
				jam?.Host();
				break;
			case "jam.join":
				if (m.Text != null)
				{
					jam?.Join(m.Text);
				}
				break;
			case "jam.leave":
				jam?.Leave();
				break;
			case "jam.queue.add":
				jam?.QueueAddCurrent();
				break;
			case "jam.queue.next":
				jam?.QueueNext();
				break;
			case "jam.vote":
				jam?.Vote();
				break;
			case "jam.yt":
			{
				// The Jam player window's bridge: JSON {action, videoId, title,
				// duration, index, position, playing}. "mode" toggles the
				// YouTube room (SMTC mirror pauses while it is on); "report" is
				// the once-a-second player heartbeat; everything else is a
				// control anyone in the room may send.
				try
				{
					if (m.Text != null && jam != null)
					{
						using JsonDocument doc = JsonDocument.Parse(m.Text);
						JsonElement root = doc.RootElement;
						string action = root.TryGetProperty("action", out var actionElement) && actionElement.ValueKind == JsonValueKind.String ? actionElement.GetString() ?? "" : "";
						if (action == "mode")
						{
							jam.SetYtMode(m.Arg != 0.0);
						}
						else if (action == "report")
						{
							jam.YtReport(
								root.TryGetProperty("videoId", out var idElement) && idElement.ValueKind == JsonValueKind.String ? idElement.GetString() : null,
								root.TryGetProperty("position", out var posElement) && posElement.ValueKind == JsonValueKind.Number ? posElement.GetDouble() : 0.0,
								root.TryGetProperty("playing", out var playElement) && playElement.ValueKind == JsonValueKind.True,
								root.TryGetProperty("duration", out var durElement) && durElement.ValueKind == JsonValueKind.Number ? durElement.GetDouble() : 0.0,
								root.TryGetProperty("title", out var titleElement) && titleElement.ValueKind == JsonValueKind.String ? titleElement.GetString() : null);
						}
						else if (action.Length > 0)
						{
							jam.YtControl(action,
								root.TryGetProperty("videoId", out var idElement2) && idElement2.ValueKind == JsonValueKind.String ? idElement2.GetString() : null,
								root.TryGetProperty("title", out var titleElement2) && titleElement2.ValueKind == JsonValueKind.String ? titleElement2.GetString() : null,
								root.TryGetProperty("duration", out var durElement2) && durElement2.ValueKind == JsonValueKind.Number ? durElement2.GetDouble() : 0.0,
								root.TryGetProperty("index", out var indexElement) && indexElement.ValueKind == JsonValueKind.Number ? indexElement.GetInt32() : -1,
								root.TryGetProperty("position", out var posElement2) && posElement2.ValueKind == JsonValueKind.Number ? posElement2.GetDouble() : 0.0);
						}
					}
				}
				catch (Exception ex)
				{
					Log.Warn("jam.yt: " + ex.Message);
				}
				break;
			}
			case "lyrics.fix.search":
			{
				Track? fixTrack = model.Track;
				if (fixTrack != null)
				{
					lyricFixFor = LyricsFeed.KeyOf(fixTrack);
					PublishLyricFix("searching");
					Track captured = fixTrack;
					_ = Task.Run(async delegate
					{
						try
						{
							IReadOnlyList<LyricsLookup.Candidate> results = await lyrics.SearchFor(captured);
							queue.TryEnqueue(delegate
							{
								lyricFixResults = results;
								PublishLyricFix(results.Count > 0 ? "results" : "none");
							});
						}
						catch (Exception)
						{
							queue.TryEnqueue(delegate { PublishLyricFix("error"); });
						}
					});
				}
				break;
			}
			case "lyrics.fix.pick":
			{
				double? pickArg = m.Arg;
				if (pickArg.HasValue && model.Track != null)
				{
					int pickIndex = (int)pickArg.GetValueOrDefault();
					if (pickIndex >= 0 && pickIndex < lyricFixResults.Count && lyricFixFor == LyricsFeed.KeyOf(model.Track))
					{
						lyrics.PinFor(model.Track, lyricFixResults[pickIndex]);
					}
					PublishLyricFix("picked");
				}
				break;
			}
			case "lyrics.fix.clear":
				if (model.Track != null)
				{
					lyrics.ClearPinFor(model.Track);
				}
				PublishLyricFix("none");
				break;
			case "next":
				Skip(forward: true);
				break;
			case "previous":
				Skip(forward: false);
				break;
			case "seek":
			{
				double? arg = m.Arg;
				if (arg.HasValue)
				{
					double valueOrDefault2 = arg.GetValueOrDefault();
					Seek(valueOrDefault2);
					break;
				}
				goto default;
			}
			case "mixer.watch":
				WatchPeaks(m.Arg > 0.0);
				break;
			case "island.sheet":
				island.SheetUp = m.Arg > 0.0;
				UpdateVisibility();
				break;
			case "island.tour":
				if (m.Arg > 0.0)
				{
					island.OpenForTour();
				}
				else
				{
					island.CloseForTour();
				}
				break;
			case "mixer.default":
			{
				string text = m.Text;
				if (text != null)
				{
					outputs.SetDefault(text);
					break;
				}
				goto default;
			}
			case "mixer.volume":
			{
				double? arg = m.Arg;
				if (arg.HasValue)
				{
					double valueOrDefault4 = arg.GetValueOrDefault();
					outputs.SetVolume(Math.Clamp(valueOrDefault4, 0.0, 1.0));
					break;
				}
				goto default;
			}
			case "mixer.mute":
			{
				double? arg = m.Arg;
				if (arg.HasValue)
				{
					double valueOrDefault3 = arg.GetValueOrDefault();
					outputs.SetMuted(valueOrDefault3 > 0.0);
					break;
				}
				goto default;
			}
			case "mixer.app.volume":
			{
				string text5 = m.Text;
				if (text5 != null)
				{
					double? arg = m.Arg;
					if (arg.HasValue)
					{
						double valueOrDefault9 = arg.GetValueOrDefault();
						mixer.SetVolume(text5, Math.Clamp(valueOrDefault9, 0.0, 1.0));
						break;
					}
				}
				goto default;
			}
			case "mixer.app.mute":
			{
				string text4 = m.Text;
				if (text4 != null)
				{
					double? arg = m.Arg;
					if (arg.HasValue)
					{
						double valueOrDefault7 = arg.GetValueOrDefault();
						mixer.SetMuted(text4, valueOrDefault7 > 0.0);
						break;
					}
				}
				goto default;
			}
			case "mixer.app.output":
			{
				string text2 = m.Text;
				if (text2 != null)
				{
					mixer.SetOutput(text2, m.Target);
					break;
				}
				goto default;
			}
			case "brightness":
			{
				double? arg = m.Arg;
				if (arg.HasValue)
				{
					double valueOrDefault5 = arg.GetValueOrDefault();
					brightness.Set(Math.Clamp(valueOrDefault5, 0.0, 1.0));
					MixerChanged();
					break;
				}
				goto default;
			}
			case "quit":
				Quitting.Now("the mini app's Quit");
				break;
			case "wallpaper.set":
			{
				WallpaperSetRoute wallpaperSetRoute = WallpaperTargets.Route(m);
				Log.Info("wallpaper: set from the gallery for " + WallpaperTargets.Key(wallpaperSetRoute.Target));
				OwnWallpaperSet own = wallpaperSetRoute.Own;
				if ((object)own != null)
				{
					ownWallpaperSet = own;
					Melora.Platform.DesktopWallpaper.OwnSet = own;
				}
				if (wallpaperSetRoute.DesktopChanged)
				{
					WallpaperChanged();
				}
				break;
			}
			case "glow.preview":
				desktop.PreviewGlow();
				break;
			case "island.preview":
				PreviewLook();
				break;
			case "lock.sound":
			{
				double? arg = m.Arg;
				if (arg.HasValue)
				{
					double valueOrDefault = arg.GetValueOrDefault();
					MemorySound.Play((valueOrDefault > 0.0) ? LockSounds.LockWav : LockSounds.UnlockWav);
					break;
				}
				goto default;
			}
			case "login":
			{
				double? arg = m.Arg;
				if (arg.HasValue)
				{
					double valueOrDefault8 = arg.GetValueOrDefault();
					try
					{
						LoginItem.Set(valueOrDefault8 > 0.0, LoginItem.StartPath());
					}
					catch (Exception e)
					{
						Log.Error("login item", e);
					}
					ui?.Publish();
					break;
				}
				goto default;
			}
			case "update.check":
				updater.Check(asked: true);
				break;
			case "update.install":
				updater.Install();
				break;
			case "update.cancel":
				updater.Cancel();
				break;
			case "update.later":
				updater.PutOff();
				break;
			case "update.auto":
			{
				double? arg = m.Arg;
				if (arg.HasValue)
				{
					double valueOrDefault6 = arg.GetValueOrDefault();
					updater.AutoCheck = valueOrDefault6 > 0.0;
					break;
				}
				goto default;
			}
			case "open":
				if (m.Text == "update")
				{
					ui?.Show("update");
				}
				else if (m.Text == "whatsnew")
				{
					ui?.Show("whatsnew", island.SheetAnchor());
				}
				else if (m.Text == "welcome")
				{
					ui?.Show("welcome", island.SheetAnchor());
				}
				else if (m.Text == "code")
				{
					ui?.Show("code", island.SheetAnchor());
				}
				else if (m.Text == "wallpapers")
				{
					OpenWallpapers();
				}
				else
				{
					Log.Info("ui asks to open " + m.Text + " (not there)");
				}
				break;
			case "welcomed":
				SetFlag("welcomed", on: true);
				break;
			case "flag":
				if (m.Text == "miniTourSeen")
				{
					SetFlag(m.Text, m.Arg > 0.0);
					break;
				}
				goto default;
			case "preview":
				AskedForPreview(m);
				break;
			default:
				M9Command(m);
				break;
			}
			break;
		}
	}

	private void MusicChanged()
	{
		DateTimeOffset now = DateTimeOffset.Now;
		Track track = source.Current?.Track;
		if (model.Apply(track, now))
		{
			island.SetTrack(model.Track);
			Track track2 = model.Track;
			string text = (((object)track2 != null && track2.Video) ? track2.App : "");
			if (text != iconFor)
			{
				iconFor = text;
				AppIcons.Icon icon = ((text.Length > 0) ? AppIcons.ForBrowser(text, 64) : null);
				island.SetAppIcon((icon == null) ? null : new Artwork
				{
					Key = "icon:" + text,
					Width = icon.Size,
					Height = icon.Size,
					Pixels = icon.Pixels
				});
			}
		}
		else
		{
			island.Refresh();
		}
		lyrics.Follow(model.Track, model.LengthKnown);
		string text2 = track?.ArtworkKey ?? "";
		if (text2 != artworkKey)
		{
			artworkKey = text2;
			artworkBytes = null;
			previewCover = null;
			artTint = null;
			artworkBytesKey = "";
			byte[] artwork = source.Artwork;
			if (artwork != null && text2.Length > 0)
			{
				LoadArtwork(artwork, text2);
			}
			else if (track == null || text2.Length == 0)
			{
				island.SetArtwork(null);
				taskbar?.SetCover(null);
				desktop.SetArtwork(null);
				MeloraLock.SetArtwork(null);
			}
		}
		UpdateVisibility();
		ui?.Publish();
	}

	private async Task LoadArtwork(byte[] bytes, string key)
	{
		Artwork art = await Artwork.DecodeCoverAsync(bytes, key);
		if (!(key != artworkKey))
		{
			artworkBytes = bytes;
			artworkBytesKey = key;
			artTint = art?.Tint;
			taskbar?.SetCover(art?.Average);
			island.SetArtwork(art);
			previewCover = art;
			ui?.Publish();
			if (art != null)
			{
				await art.Prepared;
			}
			if (!(key != artworkKey))
			{
				desktop.SetArtwork(art);
				MeloraLock.SetArtwork(art);
			}
		}
	}

	private static List<DisplayInfo> ReadDisplays()
	{
		try
		{
			return Monitors.Displays();
		}
		catch (Exception ex)
		{
			Log.Warn("monitors: " + ex.Message);
			return new List<DisplayInfo>();
		}
	}

	private void DisplaysChanged()
	{
		Monitors.Forget();
		island.Place();
		MeloraLock.DisplayChanged();
		desktop.DisplayChanged();
		taskbar?.SetScene(desktop.MainSceneLuma);
		List<DisplayInfo> a = ReadDisplays();
		if (!DisplayChoice.SameList(a, displays))
		{
			displays = a;
			Log.Info("monitors: " + string.Join(", ", a.Select((DisplayInfo d) => $"{d.Id} {d.Width}x{d.Height}{(d.Main ? " main" : "")}")));
			ui?.Publish();
		}
	}

	private void UpdateVisibility()
	{
		DateTimeOffset now = DateTimeOffset.Now;
		bool music = true && (model.HasMusic(now) || (island.SheetUp && model.Track != null));
		if (state.HasMusic != music)
		{
			state.HasMusic = music;
			Guard.Run("island: the music came or went", delegate
			{
				island.Apply(Melora.Island.Island.Ease);
			});
			Guard.Run("ui: the island's music", delegate
			{
				ui?.Publish();
			});
		}
		Guard.Run("island: the long pause's timer", delegate
		{
			pauseEnd.Stop();
			if (music)
			{
				TimeSpan? timeSpan = model.LongPauseIn(now);
				if (timeSpan.HasValue)
				{
					TimeSpan valueOrDefault = timeSpan.GetValueOrDefault();
					pauseEnd.Interval = valueOrDefault;
					pauseEnd.Start();
				}
			}
		});
		Guard.Run("island: shown or hidden", delegate
		{
			bool flag = IslandWanted(music);
			if (flag != lastWanted)
			{
				string value = ((flag && !shownOnce) ? $" ({boot.SinceProcessStart:F0} ms after the start)" : "");
				shownOnce = shownOnce || flag;
				DefaultInterpolatedStringHandler defaultInterpolatedStringHandler = new DefaultInterpolatedStringHandler(9, 3);
				defaultInterpolatedStringHandler.AppendLiteral("island ");
				defaultInterpolatedStringHandler.AppendFormatted(flag ? "shows" : "steps aside");
				defaultInterpolatedStringHandler.AppendLiteral(": ");
				Track track = model.Track;
				defaultInterpolatedStringHandler.AppendFormatted(((object)track != null) ? ((track.Playing ? "playing" : "paused") + " in " + track.App) : "nothing plays");
				defaultInterpolatedStringHandler.AppendFormatted(value);
				Log.Info(defaultInterpolatedStringHandler.ToStringAndClear());
			}
			lastWanted = flag;
			if (state.Lock != LockIndicator.Unlocking)
			{
				island.SetVisible(flag);
			}
		});
		Guard.Run("desktop: the music", delegate
		{
			desktop.Update(settings, model.Track, model.PositionAt, music, true, source.Current?.Aumid, LicenceNow().Status);
		});
		Guard.Run("taskbar: the scene under it", delegate
		{
			taskbar?.SetScene(desktop.MainSceneLuma);
		});
		Guard.Run("Melora lock: the music", delegate
		{
			MeloraLock.SetTrack(model.Track, music);
			if (lockLyrics != null)
			{
				lockLyrics.Song = LyricsFeed.KeyOf(model.Track);
			}
		});
	}

	private void PublishLyricFix(string state)
	{
		try
		{
			settings.Other ??= new Dictionary<string, JsonElement>();
			settings.Other["lyricFixState"] = JsonSerializer.SerializeToElement(state);
			settings.Other["lyricFixFor"] = JsonSerializer.SerializeToElement(lyricFixFor);
			settings.Other["lyricFixResults"] = JsonSerializer.SerializeToElement(string.Join("\n", lyricFixResults.Select((LyricsLookup.Candidate c) => $"{c.TrackName}|{c.ArtistName}|{c.AlbumName}|{(int)Math.Round(c.Duration)}|{(c.Synced ? 1 : 0)}")));
		}
		catch (Exception)
		{
		}
		ui?.Publish();
	}

	private void PlayPause()
	{
		Log.Info("command: play/pause (" + model.Track?.App + ")");
		model.BeginPlayPause(DateTimeOffset.Now);
		island.SetTrack(model.Track);
		if (!demo)
		{
			source.PlayPause();
		}
		UpdateVisibility();
	}

	private void Skip(bool forward)
	{
		Log.Info($"command: {(forward ? "next" : "previous")} ({model.Track?.App})");
		Track? track = model.Track;
		if ((object)track != null && track.Video)
		{
			source.Seek(model.VideoJump(forward, DateTimeOffset.Now));
			island.Refresh();
		}
		else if (!demo)
		{
			if (forward)
			{
				source.Next();
			}
			else
			{
				source.Previous();
			}
		}
	}

	private void Seek(double seconds)
	{
		model.BeginSeek(seconds, DateTimeOffset.Now, demo ? ((TimeSpan?)null) : source.SeekHold);
		if (!demo)
		{
			source.Seek(seconds);
		}
		island.Refresh();
		UpdateVisibility();
		ui?.Publish();
	}

	private void RetryHotkeys()
	{
		hotkey?.Recheck();
		MeloraLock?.RetryHotkey();
	}

	private void HotkeyChanged()
	{
		Guard.Run("hotkey: to the ui", delegate
		{
			ui?.Publish();
		});
	}

	private string[]? HotkeysTaken()
	{
		List<string> list = new List<string>(2);
		Hotkey hotkey = this.hotkey;
		if (hotkey != null && hotkey.Taken)
		{
			list.Add("mixer:" + hotkey.Current);
		}
		LockController lockController = MeloraLock;
		if (lockController != null && lockController.HotkeyTaken)
		{
			list.Add("lock:" + settings.meloraLockHotkey.Trim());
		}
		if (list.Count <= 0)
		{
			return null;
		}
		return list.ToArray();
	}

	private Dictionary<string, string>? HotkeysTyping()
	{
		Dictionary<string, string> dictionary = new Dictionary<string, string>(2);
		Hotkey hotkey = this.hotkey;
		if (hotkey != null)
		{
			string typing = hotkey.Typing;
			if (typing != null)
			{
				dictionary[ShortcutTyping.Key("mixer", this.hotkey.Current)] = typing;
			}
		}
		string text = MeloraLock?.HotkeyTyping;
		if (text != null)
		{
			dictionary[ShortcutTyping.Key("lock", settings.meloraLockHotkey)] = text;
		}
		if (dictionary.Count <= 0)
		{
			return null;
		}
		return dictionary;
	}

	private void OpenWallpapers()
	{
		
		if (!true)
		{
			ui.Show("code", island.SheetAnchor());
		}
		else
		{
			ui.Show("wallpapers");
		}
	}
}
