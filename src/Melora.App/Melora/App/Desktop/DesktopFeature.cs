using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.Json;
using Melora.App.Glow;
using Melora.App.Lock;
using Melora.Desktop;
using Melora.Diagnostics;
using Melora.Island;
using Melora.Localization;
using Melora.Media;
using Melora.Platform;
using Melora.Rendering;
using Melora.Settings;
using Melora.Weather;
using Windows.System;

namespace Melora.App.Desktop;

internal sealed class DesktopFeature : IDisposable
{
	private sealed class Owned(PlayerView? view, LockPainter painter) : IDisposable
	{
		public void Dispose()
		{
			view?.Dispose();
			painter.Dispose();
		}
	}

	private ArrangeLayer? arrange;

	private readonly Graphics graphics;

	private readonly Fonts fonts;

	private readonly DispatcherQueue queue;

	private readonly SettingsStore store;

	private readonly List<DesktopSceneController> scenes = new List<DesktopSceneController>();

	private readonly BeatGlowController glow;

	private readonly List<DesktopClockController> clocks = new List<DesktopClockController>();

	private readonly Dictionary<DesktopClockController, DesktopSceneController> sceneOf = new Dictionary<DesktopClockController, DesktopSceneController>();

	private readonly List<DesktopPlayerController> players = new List<DesktopPlayerController>();

	private bool wasOn;

	private readonly HackFuse fuse;

	private readonly LiveSupport live;

	private readonly WallpaperEffects effects;

	private string? clocksFor;

	private bool clockMonitorsChanged;

	private PlayerCommands? commands;

	private string? playersFor;

	private bool playerMonitorsChanged;

	private Artwork? art;

	private SceneLyrics? lyrics;

	private (MeloraSettings Settings, Track? Track, Func<DateTimeOffset, double> PositionAt, bool HasMusic, bool Allowed, string? Licence)? last;

	private string? arrangedFor;

	private bool monitorsChanged;

	private bool underLock;

	public Action<Action<MeloraSettings>>? SaveSettings { get; set; }

	public BeatGlowController Glow => glow;

	public LiveSupport LiveSupport => live;

	public string? LiveTrouble => live.Trouble;

	public double? MainSceneLuma => (from s in scenes
		where s.ShowingOnMain
		select s.BottomLuma).FirstOrDefault((double? l) => l.HasValue);

	public bool ScreenSeen => live.ScreenSeen;

	public PlayerCommands? PlayerCommands
	{
		get
		{
			return commands;
		}
		set
		{
			commands = value;
			foreach (DesktopPlayerController player in players)
			{
				player.Commands = value;
			}
		}
	}

	public event Action? LiveTroubleChanged
	{
		add
		{
			live.TroubleChanged += value;
		}
		remove
		{
			live.TroubleChanged -= value;
		}
	}

	public event Action? MainSceneChanged;

	public event Action? ScreenChanged
	{
		add
		{
			live.Changed += value;
		}
		remove
		{
			live.Changed -= value;
		}
	}

	private bool Arranging(ArrangeKind kind, string device)
	{
		ArrangeLayer arrangeLayer = arrange;
		if (arrangeLayer != null && arrangeLayer.Kind == kind)
		{
			return string.Equals(arrangeLayer.Device, device, StringComparison.OrdinalIgnoreCase);
		}
		return false;
	}

	public void OpenArrange(string what)
	{
		Guard.Run("arrange", delegate
		{
			(MeloraSettings, Track, Func<DateTimeOffset, double>, bool, bool, string)? tuple = last;
			if (tuple.HasValue)
			{
				(MeloraSettings Settings, Track? Track, Func<DateTimeOffset, double> PositionAt, bool HasMusic, bool Allowed, string? Licence) u = tuple.GetValueOrDefault();
				string text = what;
				ArrangeKind? arrangeKind = ((text == "clock") ? new ArrangeKind?(ArrangeKind.Clock) : ((!(text == "player")) ? ((ArrangeKind?)null) : new ArrangeKind?(ArrangeKind.Player)));
				ArrangeKind? arrangeKind2 = arrangeKind;
				if (arrangeKind2.HasValue)
				{
					ArrangeKind k = arrangeKind2.GetValueOrDefault();
					if (!underLock)
					{
						EndArrange();
						MeloraSettings item = u.Settings;
						MonitorInfo monitor = ((k == ArrangeKind.Clock) ? Monitors.Pick(clocks.FirstOrDefault()?.MonitorChoice ?? "primary") : PlayerMonitor(item));
						(double Width, double Height, SceneRect Work) tuple2 = Geometry(monitor);
						double item2 = tuple2.Width;
						double item3 = tuple2.Height;
						SceneRect item4 = tuple2.Work;
						LockPainter lockPainter = new LockPainter(graphics, fonts);
						PlayerView playerView = null;
						ArrangeView arrangeView = null;
						try
						{
							string text2 = ((k == ArrangeKind.Clock) ? "Clock" : "Player");
							arrangeView = new ArrangeView(lockPainter, item2, item3, item4, monitor.Scale, Strings.Get("Arrange." + text2 + "Hint"), Strings.Get("Arrange.Keys"), Strings.Get("Arrange.Done"), Strings.Get("Arrange.Cancel"));
							if (k == ArrangeKind.Clock)
							{
								DesktopClockController desktopClockController = clocks.FirstOrDefault((DesktopClockController x) => Same(Monitors.Pick(x.MonitorChoice).Device, monitor.Device));
								ClockState s = new ClockState
								{
									Look = ClockLook.From(item)with
									{
										On = true
									},
									Width = item2,
									Height = item3,
									Work = item4,
									Now = DateTime.Now,
									Region = CultureInfo.CurrentCulture,
									Art = art,
									Place = DesktopPlaces.Clock(item),
									Wallpaper = desktopClockController?.Wallpaper
								};
								arrangeView.ShowClock(ClockPieces.For(s, lockPainter));
							}
							else
							{
								(double Left, double Top, double Unit) obj = DesktopPlayerLayout.Place(clock: (item.DesktopClock ? clocks.FirstOrDefault((DesktopClockController x) => Same(Monitors.Pick(x.MonitorChoice).Device, monitor.Device)) : null)?.Block, width: item2, height: item3, work: item4, underClock: DesktopPlaces.PlayerUnderClock(item), own: DesktopPlaces.Player(item), size: Looks.DesktopPlayerSize(item));
								double item5 = obj.Left;
								double item6 = obj.Top;
								double item7 = obj.Unit;
								playerView = new PlayerView(lockPainter)
								{
									Still = true,
									Position = () => u.PositionAt(DateTimeOffset.Now)
								};
								playerView.SetTrack(u.Track);
								playerView.SetArtwork(art);
								playerView.Layout(item7, (float)monitor.Scale, Looks.DesktopPlayerOpacity(item));
								arrangeView.ShowPlayer(playerView, item5, item6, item7);
							}
							Owned owned = new Owned(playerView, lockPainter);
							arrange = new ArrangeLayer(graphics, queue, monitor, k, arrangeView, delegate(ClockPlace place)
							{
								Keep(k, place);
							}, Arranged, owned);
						}
						catch
						{
							arrangeView?.Dispose();
							playerView?.Dispose();
							lockPainter.Dispose();
							throw;
						}
						UpdateClocks();
						UpdatePlayers();
					}
				}
				else
				{
					Log.Info("arrange: asked for \"" + what + "\" (not something to move)");
				}
			}
		});
	}

	private MonitorInfo PlayerMonitor(MeloraSettings s)
	{
		object obj = players.FirstOrDefault()?.MonitorChoice;
		if (obj == null)
		{
			string text = DesktopPlayerRules.Choice(s);
			obj = ((text != "all") ? text : "primary");
		}
		return Monitors.Pick((string)obj);
	}

	private static (double Width, double Height, SceneRect Work) Geometry(MonitorInfo m)
	{
		return (Width: (double)m.Bounds.Width / m.Scale, Height: (double)m.Bounds.Height / m.Scale, Work: new SceneRect((double)(m.Work.Left - m.Bounds.Left) / m.Scale, (double)(m.Work.Top - m.Bounds.Top) / m.Scale, (double)m.Work.Width / m.Scale, (double)m.Work.Height / m.Scale));
	}

	public ClockPlace? PlayerUnderClockNow()
	{
		(MeloraSettings, Track, Func<DateTimeOffset, double>, bool, bool, string)? tuple = last;
		if (!tuple.HasValue)
		{
			return null;
		}
		var (MeloraSettings, _, _, _, _, _) = tuple.GetValueOrDefault();
		if (!MeloraSettings.DesktopClock || !DesktopPlaces.PlayerUnderClock(MeloraSettings))
		{
			return null;
		}
		MonitorInfo monitor = PlayerMonitor(MeloraSettings);
		ClockBlock? clockBlock = clocks.FirstOrDefault((DesktopClockController x) => Same(Monitors.Pick(x.MonitorChoice).Device, monitor.Device))?.Block;
		if (clockBlock.HasValue)
		{
			ClockBlock valueOrDefault = clockBlock.GetValueOrDefault();
			var (width, height, work) = Geometry(monitor);
			var (left, top, unit) = DesktopPlayerLayout.Place(width, height, work, underClock: true, DesktopPlaces.Player(MeloraSettings), valueOrDefault, Looks.DesktopPlayerSize(MeloraSettings));
			return DesktopPlayerLayout.Middle(width, height, left, top, unit);
		}
		return null;
	}

	private void Arranged()
	{
		arrange = null;
		UpdateClocks();
		UpdatePlayers();
	}

	private void EndArrange()
	{
		arrange?.Cancel();
	}

	private void Keep(ArrangeKind kind, ClockPlace place)
	{
		(double, double) tuple = DesktopPlaces.Keep(place);
		double x = tuple.Item1;
		double y = tuple.Item2;
		arrange = null;
		Action<Action<MeloraSettings>> saveSettings = SaveSettings;
		if (saveSettings != null)
		{
			saveSettings(Change);
			return;
		}
		(MeloraSettings, Track, Func<DateTimeOffset, double>, bool, bool, string)? tuple2 = last;
		if (tuple2.HasValue)
		{
			Change(tuple2.GetValueOrDefault().Item1);
		}
		void Change(MeloraSettings s)
		{
			if (kind == ArrangeKind.Clock)
			{
				MeloraSettings MeloraSettings = s;
				double? desktopClockX = x;
				double? desktopClockY = y;
				s.DesktopClockX = desktopClockX;
				MeloraSettings.DesktopClockY = desktopClockY;
			}
			else
			{
				MeloraSettings MeloraSettings = s;
				double? desktopClockY = x;
				double? desktopClockX = y;
				s.DesktopPlayerX = desktopClockY;
				MeloraSettings.DesktopPlayerY = desktopClockX;
				s.DesktopPlayerUnderClock = false;
			}
		}
	}

	public DesktopFeature(Graphics graphics, Fonts fonts, DispatcherQueue queue, SettingsStore store, Func<string, nint> islandOn, Func<IReadOnlyList<string>> islandMonitors, Func<string, Func<IslandBody?>?> islandBody)
	{
		this.graphics = graphics;
		this.fonts = fonts;
		this.queue = queue;
		this.store = store;
		fuse = new HackFuse(3, () => Int("desktopLayerFailures"), delegate(int v)
		{
			Put("desktopLayerFailures", v);
		});
		glow = new BeatGlowController(graphics.Compositor, queue, islandOn, islandMonitors, islandBody);
		live = new LiveSupport(queue, () => glow.Levels);
		live.Changed += delegate
		{
			foreach (DesktopSceneController scene in scenes)
			{
				scene.LiveConditionsChanged();
			}
		};
		live.Changed += delegate
		{
			foreach (DesktopPlayerController player in players)
			{
				player.ScreenSeen(live.ScreenSeen);
			}
		};
		effects = new WallpaperEffects(graphics, queue, fuse, live);
		live.Changed += delegate
		{
			Guard.Run("wallpaper effects: the screen", effects.ScreenChanged);
		};
		effects.ParallaxMoved += delegate
		{
			foreach (DesktopSceneController scene2 in scenes)
			{
				scene2.ShiftLive(effects.LiveShift(scene2.Device));
			}
		};
		effects.LiveOver = (string device) => scenes.Any((DesktopSceneController s) => s.LiveDrawn && Same(s.Device, device));
		LockScene.WeatherHook = effects.LockLayer;
		scenes.Add(Make("primary"));
		wasOn = UsesLayer(store.Current);
		if (!wasOn)
		{
			fuse.Reset();
		}
	}

	private DesktopClockController MakeClock(string monitor)
	{
		DesktopClockController clock = new DesktopClockController(graphics, fonts, queue, fuse)
		{
			MonitorChoice = monitor
		};
		clock.BlockChanged = delegate
		{
			Guard.Run("desktop clock: its block moved", delegate
			{
				if (sceneOf.TryGetValue(clock, out DesktopSceneController value))
				{
					value.SetClockBand(clock.SceneTop, clock.SceneBottom);
				}
				UpdatePlayers();
			});
		};
		if (art != null)
		{
			clock.SetArtwork(art);
		}
		if (underLock)
		{
			clock.UnderLock(up: true);
		}
		return clock;
	}

	private void Pair()
	{
		sceneOf.Clear();
		Dictionary<string, DesktopSceneController> dictionary = new Dictionary<string, DesktopSceneController>(StringComparer.OrdinalIgnoreCase);
		foreach (DesktopSceneController scene2 in scenes)
		{
			scene2.Attached = null;
			dictionary.TryAdd(Monitors.Pick(scene2.MonitorChoice).Device, scene2);
		}
		foreach (DesktopClockController clock in clocks)
		{
			if (dictionary.Remove(Monitors.Pick(clock.MonitorChoice).Device, out var scene))
			{
				sceneOf[clock] = scene;
				clock.SceneWindow = () => scene.WindowHandle;
				scene.Attached = delegate
				{
					clock.RaiseAbove(scene.WindowHandle);
				};
				clock.RaiseAbove(scene.WindowHandle);
			}
			else
			{
				clock.SceneWindow = null;
			}
		}
		foreach (DesktopSceneController value in dictionary.Values)
		{
			value.SetClockBand(0.0, 0.0);
		}
	}

	public void SetForecast(Forecast? forecast)
	{
		Guard.Run("wallpaper effects: the forecast", delegate
		{
			effects.SetForecast(forecast);
		});
	}

	public void WeatherDemo()
	{
		Guard.Run("wallpaper effects: the weather demo", effects.WeatherDemo);
	}

	private DesktopSceneController Make(string monitor)
	{
		DesktopSceneController desktopSceneController = new DesktopSceneController(graphics, fonts, queue, fuse, Bool("auraLyrics"), Remember, live)
		{
			MonitorChoice = monitor
		};
		desktopSceneController.BackdropChanged = delegate
		{
			this.MainSceneChanged?.Invoke();
			Guard.Run("wallpaper effects: a live scene", effects.LiveChanged);
		};
		desktopSceneController.LayerChanged = delegate
		{
			Guard.Run("desktop clock: the scene's layer", delegate
			{
				UpdateClocks();
				UpdatePlayers();
				effects.LiveChanged();
			});
		};
		if (art != null)
		{
			desktopSceneController.SetArtwork(art);
		}
		if (lyrics != null)
		{
			desktopSceneController.SetLyrics(lyrics);
		}
		if (underLock)
		{
			desktopSceneController.UnderLock(up: true);
		}
		(MeloraSettings, Track, Func<DateTimeOffset, double>, bool, bool, string)? tuple = last;
		if (tuple.HasValue)
		{
			(MeloraSettings, Track, Func<DateTimeOffset, double>, bool, bool, string) valueOrDefault = tuple.GetValueOrDefault();
			desktopSceneController.Update(valueOrDefault.Item1, valueOrDefault.Item2, valueOrDefault.Item3, valueOrDefault.Item4, valueOrDefault.Item5, valueOrDefault.Item6);
		}
		return desktopSceneController;
	}

	private bool ArrangeClocks(string choice)
	{
		choice = (string.IsNullOrEmpty(choice) ? "primary" : choice);
		if (choice == clocksFor && !clockMonitorsChanged)
		{
			return false;
		}
		clocksFor = choice;
		clockMonitorsChanged = false;
		List<string> list;
		if (!(choice == "all"))
		{
			int num = 1;
			list = new List<string>(num);
			CollectionsMarshal.SetCount(list, num);
			CollectionsMarshal.AsSpan(list)[0] = choice;
		}
		else
		{
			list = (from m in Monitors.Resolve("all")
				select m.Device).ToList();
		}
		List<string> want = list;
		List<DesktopClockController> kept = new List<DesktopClockController>();
		foreach (string monitor in want)
		{
			DesktopClockController desktopClockController = clocks.FirstOrDefault((DesktopClockController x) => !kept.Contains(x) && Same(x.MonitorChoice, monitor)) ?? clocks.FirstOrDefault((DesktopClockController x) => !kept.Contains(x) && !want.Any((string w) => Same(w, x.MonitorChoice)));
			if (desktopClockController == null)
			{
				desktopClockController = MakeClock(monitor);
			}
			else if (!Same(desktopClockController.MonitorChoice, monitor))
			{
				desktopClockController.MonitorChoice = monitor;
				desktopClockController.DisplayChanged();
			}
			kept.Add(desktopClockController);
		}
		foreach (DesktopClockController item in clocks.Where((DesktopClockController x) => !kept.Contains(x)).ToList())
		{
			Log.Info("desktop clock: let go of a monitor's clock");
			item.Dispose();
		}
		clocks.Clear();
		clocks.AddRange(kept);
		return true;
	}

	private void UpdateClocks()
	{
		(MeloraSettings, Track, Func<DateTimeOffset, double>, bool, bool, string)? tuple = last;
		if (!tuple.HasValue)
		{
			return;
		}
		(MeloraSettings, Track, Func<DateTimeOffset, double>, bool, bool, string) valueOrDefault = tuple.GetValueOrDefault();
		MeloraSettings item = valueOrDefault.Item1;
		ClockLook look = ClockLook.From(item);
		ClockPlace at = DesktopPlaces.Clock(item);
		foreach (DesktopClockController clock in clocks)
		{
			DesktopSceneController value;
			bool flag = sceneOf.TryGetValue(clock, out value) && value.Showing;
			DesktopSceneController desktopSceneController = ((value != null && value.HoldsLive) ? value : null);
			int num;
			if (valueOrDefault.Item5 && (!flag || desktopSceneController != null))
			{
				num = ((!Arranging(ArrangeKind.Clock, Monitors.Pick(clock.MonitorChoice).Device)) ? 1 : 0);
				if (num != 0)
				{
					goto IL_00bb;
				}
			}
			else
			{
				num = 0;
			}
			clock.Update(look, art, allowed: false, at);
			goto IL_00bb;
			IL_00bb:
			clock.DrawIn(desktopSceneController);
			if (num != 0)
			{
				clock.Update(look, art, allowed: true, at);
			}
			value?.SetClockBand(clock.SceneTop, clock.SceneBottom);
		}
	}

	private DesktopPlayerController MakePlayer(string monitor)
	{
		DesktopPlayerController desktopPlayerController = new DesktopPlayerController(graphics, fonts, queue, fuse)
		{
			MonitorChoice = monitor,
			Commands = commands
		};
		desktopPlayerController.ScreenSeen(live.ScreenSeen);
		if (art != null)
		{
			desktopPlayerController.SetArtwork(art);
		}
		if (underLock)
		{
			desktopPlayerController.UnderLock(up: true);
		}
		return desktopPlayerController;
	}

	private void ArrangePlayers(MeloraSettings s)
	{
		if (!s.DesktopPlayer || Looks.DesktopPlayerOpacity(s) <= 0.001)
		{
			if (players.Count > 0)
			{
				foreach (DesktopPlayerController player in players)
				{
					player.Dispose();
				}
				players.Clear();
				playersFor = null;
			}
			return;
		}
		string text = DesktopPlayerRules.Choice(s);
		if (text == playersFor && !playerMonitorsChanged)
		{
			return;
		}
		playersFor = text;
		playerMonitorsChanged = false;
		List<string> list;
		if (!(text == "all"))
		{
			int num = 1;
			list = new List<string>(num);
			CollectionsMarshal.SetCount(list, num);
			CollectionsMarshal.AsSpan(list)[0] = text;
		}
		else
		{
			list = (from m in Monitors.Resolve("all")
				select m.Device).ToList();
		}
		List<string> want = list;
		List<DesktopPlayerController> kept = new List<DesktopPlayerController>();
		foreach (string monitor in want)
		{
			DesktopPlayerController desktopPlayerController = players.FirstOrDefault((DesktopPlayerController x) => !kept.Contains(x) && Same(x.MonitorChoice, monitor)) ?? players.FirstOrDefault((DesktopPlayerController x) => !kept.Contains(x) && !want.Any((string w) => Same(w, x.MonitorChoice)));
			if (desktopPlayerController == null)
			{
				desktopPlayerController = MakePlayer(monitor);
			}
			else if (!Same(desktopPlayerController.MonitorChoice, monitor))
			{
				desktopPlayerController.MonitorChoice = monitor;
				desktopPlayerController.DisplayChanged();
			}
			kept.Add(desktopPlayerController);
		}
		foreach (DesktopPlayerController item in players.Where((DesktopPlayerController x) => !kept.Contains(x)).ToList())
		{
			Log.Info("desktop player: let go of a monitor's player");
			item.Dispose();
		}
		players.Clear();
		players.AddRange(kept);
	}

	private void UpdatePlayers()
	{
		(MeloraSettings, Track, Func<DateTimeOffset, double>, bool, bool, string)? tuple = last;
		if (!tuple.HasValue)
		{
			return;
		}
		(MeloraSettings, Track, Func<DateTimeOffset, double>, bool, bool, string) valueOrDefault = tuple.GetValueOrDefault();
		if (players.Count == 0)
		{
			return;
		}
		MeloraSettings item = valueOrDefault.Item1;
		List<(DesktopSceneController, string)> source = scenes.Select((DesktopSceneController x) => (Scene: x, Device: Monitors.Pick(x.MonitorChoice).Device)).ToList();
		List<(DesktopClockController, string)> source2 = (List<(DesktopClockController, string)>)(item.DesktopClock ? ((IList)clocks.Select((DesktopClockController x) => (Clock: x, Device: Monitors.Pick(x.MonitorChoice).Device)).ToList()) : ((IList)new List<(DesktopClockController, string)>()));
		foreach (DesktopPlayerController player in players)
		{
			string device = player.Device;
			DesktopClockController item2 = source2.FirstOrDefault<(DesktopClockController, string)>(((DesktopClockController Clock, string Device) x) => Same(x.Device, device)).Item1;
			DesktopSceneController item3 = source.FirstOrDefault<(DesktopSceneController, string)>(((DesktopSceneController Scene, string Device) x) => Same(x.Device, device)).Item1;
			bool sceneShows = item3 != null && item3.Showing && !item3.HoldsLive;
			bool flag = Arranging(ArrangeKind.Player, device) || (Arranging(ArrangeKind.Clock, device) && DesktopPlaces.PlayerUnderClock(item));
			player.Update(item, valueOrDefault.Item2, valueOrDefault.Item3, valueOrDefault.Item4, valueOrDefault.Item5 && !flag, item2?.Block, sceneShows);
		}
	}

	private void Remember(bool on)
	{
		Put("auraLyrics", on);
		foreach (DesktopSceneController scene in scenes)
		{
			scene.ShowLyrics(on);
		}
	}

	public void Update(MeloraSettings s, Track? track, Func<DateTimeOffset, double> positionAt, bool hasMusic, bool allowed, string? sessionId, string? licence = null)
	{
		bool flag = UsesLayer(s);
		if (flag && !wasOn && fuse.Count > 0)
		{
			fuse.Reset();
		}
		wasOn = flag;
		last = (s, track, positionAt, hasMusic, allowed, licence);
		if (Arrange(s.DesktopMonitor) | ArrangeClocks(ClockMonitors.Choice(s)))
		{
			Pair();
		}
		foreach (DesktopSceneController scene in scenes)
		{
			scene.Update(s, track, positionAt, hasMusic, allowed, licence);
		}
		UpdateClocks();
		ArrangePlayers(s);
		UpdatePlayers();
		glow.Update(s, track?.Playing ?? false, allowed, sessionId, track?.App);
		Guard.Run("wallpaper effects", delegate
		{
			effects.Update(s, allowed);
		});
	}

	private static bool UsesLayer(MeloraSettings s)
	{
		if (!s.DesktopTurntable && !s.DesktopClock && !s.DesktopPlayer && !s.WallpaperParallax)
		{
			return s.WallpaperWeather;
		}
		return true;
	}

	private bool Arrange(string? choice)
	{
		choice = (string.IsNullOrEmpty(choice) ? "primary" : choice);
		if (choice == arrangedFor && !monitorsChanged)
		{
			return false;
		}
		arrangedFor = choice;
		monitorsChanged = false;
		List<string> list;
		if (!(choice == "all"))
		{
			int num = 1;
			list = new List<string>(num);
			CollectionsMarshal.SetCount(list, num);
			CollectionsMarshal.AsSpan(list)[0] = choice;
		}
		else
		{
			list = (from m in Monitors.Resolve("all")
				select m.Device).ToList();
		}
		List<string> want = list;
		List<DesktopSceneController> kept = new List<DesktopSceneController>();
		foreach (string monitor in want)
		{
			DesktopSceneController desktopSceneController = scenes.FirstOrDefault((DesktopSceneController x) => !kept.Contains(x) && Same(x.MonitorChoice, monitor)) ?? scenes.FirstOrDefault((DesktopSceneController x) => !kept.Contains(x) && !want.Any((string w) => Same(w, x.MonitorChoice)));
			if (desktopSceneController == null)
			{
				desktopSceneController = Make(monitor);
			}
			else if (!Same(desktopSceneController.MonitorChoice, monitor))
			{
				desktopSceneController.MonitorChoice = monitor;
				desktopSceneController.DisplayChanged();
			}
			kept.Add(desktopSceneController);
		}
		foreach (DesktopSceneController item in scenes.Where((DesktopSceneController x) => !kept.Contains(x)).ToList())
		{
			Log.Info("desktop scene: let go of " + ((item.Device.Length > 0) ? item.Device : item.MonitorChoice));
			item.Dispose();
		}
		scenes.Clear();
		scenes.AddRange(kept);
		return true;
	}

	private static bool Same(string a, string b)
	{
		return string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
	}

	public void DisplayChanged()
	{
		EndArrange();
		monitorsChanged = (clockMonitorsChanged = (playerMonitorsChanged = true));
		(MeloraSettings, Track, Func<DateTimeOffset, double>, bool, bool, string)? tuple = last;
		if (tuple.HasValue)
		{
			(MeloraSettings, Track, Func<DateTimeOffset, double>, bool, bool, string) valueOrDefault = tuple.GetValueOrDefault();
			Arrange(valueOrDefault.Item1.DesktopMonitor);
			ArrangeClocks(ClockMonitors.Choice(valueOrDefault.Item1));
			Pair();
			ArrangePlayers(valueOrDefault.Item1);
		}
		foreach (DesktopSceneController scene in scenes)
		{
			scene.DisplayChanged();
		}
		foreach (DesktopClockController clock in clocks)
		{
			clock.DisplayChanged();
		}
		foreach (DesktopPlayerController player in players)
		{
			player.DisplayChanged();
		}
		UpdateClocks();
		UpdatePlayers();
		glow.DisplayChanged();
		Guard.Run("wallpaper effects: the monitors", effects.DisplayChanged);
	}

	public void WallpaperChanged()
	{
		if (DesktopWallpaper.RepaintEcho())
		{
			Log.Info("desktop: the wallpaper change is Melora's own repaint coming back — left alone");
			return;
		}
		List<Native.RECT> stepped = StepAside();
		if (stepped.Count > 0)
		{
			Guard.Run("wallpaper: repaint", delegate
			{
				DesktopWallpaper.Repaint(stepped);
			});
		}
	}

	public List<Native.RECT> StepAside()
	{
		List<Native.RECT> stepped = new List<Native.RECT>();
		Guard.Run("wallpaper effects: the wallpaper", delegate
		{
			stepped.AddRange(effects.WallpaperChanged());
		});
		foreach (DesktopClockController clock in clocks)
		{
			Native.RECT? rECT = clock.WallpaperChanged();
			if (rECT.HasValue)
			{
				Native.RECT valueOrDefault = rECT.GetValueOrDefault();
				stepped.Add(valueOrDefault);
			}
		}
		foreach (DesktopSceneController scene in scenes)
		{
			Native.RECT? rECT = scene.WallpaperChanged();
			if (rECT.HasValue)
			{
				Native.RECT valueOrDefault2 = rECT.GetValueOrDefault();
				stepped.Add(valueOrDefault2);
			}
		}
		return stepped;
	}

	public void ExplorerRestarted()
	{
		int num = 0;
		foreach (DesktopClockController clock in clocks)
		{
			if (clock.ExplorerRestarted())
			{
				num++;
			}
		}
		foreach (DesktopSceneController scene in scenes)
		{
			if (scene.ExplorerRestarted())
			{
				num++;
			}
		}
		Guard.Run("wallpaper effects: explorer", effects.ExplorerRestarted);
		foreach (DesktopPlayerController player in players)
		{
			if (player.ExplorerRestarted())
			{
				num++;
			}
		}
		if (num == 0)
		{
			Log.Info("desktop: explorer's tray came back, and the desktop's windows are where they were");
		}
	}

	public void ClockChanged()
	{
		CultureInfo.CurrentCulture.ClearCachedData();
		TimeZoneInfo.ClearCachedData();
		foreach (DesktopClockController clock in clocks)
		{
			clock.TimeChanged();
		}
	}

	public void SetLyrics(SceneLyrics l)
	{
		lyrics = l;
		foreach (DesktopSceneController scene in scenes)
		{
			scene.SetLyrics(l);
		}
	}

	public void Landed(Native.POINT point)
	{
		(scenes.FirstOrDefault((DesktopSceneController x) => x.Shows(point)) ?? scenes[0]).Landed(point);
	}

	public void SetArtwork(Artwork? a)
	{
		art = a;
		foreach (DesktopSceneController scene in scenes)
		{
			scene.SetArtwork(a);
		}
		foreach (DesktopClockController clock in clocks)
		{
			clock.SetArtwork(a);
		}
		foreach (DesktopPlayerController player in players)
		{
			player.SetArtwork(a);
		}
		glow.SetArtwork(a);
	}

	public void PreviewGlow()
	{
		glow.Preview();
	}

	public void MeloraLock(bool up)
	{
		if (up)
		{
			EndArrange();
		}
		underLock = up;
		foreach (DesktopSceneController scene in scenes)
		{
			scene.UnderLock(up);
		}
		foreach (DesktopClockController clock in clocks)
		{
			clock.UnderLock(up);
		}
		Guard.Run("wallpaper effects: Melora lock", delegate
		{
			effects.MeloraLock(up);
		});
		foreach (DesktopPlayerController player in players)
		{
			player.UnderLock(up);
		}
	}

	public static bool AuraLyrics(MeloraSettings s)
	{
		Dictionary<string, JsonElement>? other = s.Other;
		if (other != null && other.TryGetValue("auraLyrics", out var value))
		{
			return value.ValueKind == JsonValueKind.True;
		}
		return false;
	}

	private int Int(string key)
	{
		Dictionary<string, JsonElement>? other = store.Current.Other;
		if (other == null || !other.TryGetValue(key, out var value) || !value.TryGetInt32(out var value2))
		{
			return 0;
		}
		return value2;
	}

	private bool Bool(string key)
	{
		Dictionary<string, JsonElement>? other = store.Current.Other;
		if (other != null && other.TryGetValue(key, out var value))
		{
			return value.ValueKind == JsonValueKind.True;
		}
		return false;
	}

	private void Put<T>(string key, T value)
	{
		MeloraSettings current;
		MeloraSettings MeloraSettings = (current = store.Current);
		if (current.Other == null)
		{
			Dictionary<string, JsonElement> dictionary = (current.Other = new Dictionary<string, JsonElement>());
		}
		MeloraSettings.Other[key] = JsonSerializer.SerializeToElement(value);
		try
		{
			store.Save();
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
		{
			Log.Warn("settings: " + ex.Message);
		}
	}

	public void Dispose()
	{
		arrange?.Dispose();
		arrange = null;
		foreach (DesktopPlayerController player in players)
		{
			player.Dispose();
		}
		players.Clear();
		foreach (DesktopClockController clock in clocks)
		{
			clock.Dispose();
		}
		clocks.Clear();
		sceneOf.Clear();
		glow.Dispose();
		foreach (DesktopSceneController scene in scenes)
		{
			scene.Dispose();
		}
		scenes.Clear();
		LockScene.WeatherHook = null;
		effects.Dispose();
		live.Dispose();
	}
}
