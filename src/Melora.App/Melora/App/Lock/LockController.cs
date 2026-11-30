using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Security;
using System.Threading.Tasks;
using Melora.App.Desktop;
using Melora.Audio;
using Melora.Desktop;
using Melora.Diagnostics;
using Melora.Live;
using Melora.Lock;
using Melora.Media;
using Melora.Platform;
using Melora.Platform.Lock;
using Melora.Rendering;
using Melora.Rendering.Lyrics;
using Melora.ScreenSaver;
using Melora.Settings;
using Melora.Storage;
using Vortice.Direct2D1;
using Windows.System;
using Windows.UI.Composition;

namespace Melora.App.Lock;

internal sealed class LockController : IDisposable
{
	public enum SaverStart
	{
		Shown,
		NotNow,
		Failed
	}

	private readonly Dictionary<LockWindow, DesktopSceneController> lives = new Dictionary<LockWindow, DesktopSceneController>();

	private readonly Dictionary<LockWindow, (LockBackdrop Backdrop, Artwork? Picture, bool Quiet, double Blur)> sides = new Dictionary<LockWindow, (LockBackdrop, Artwork, bool, double)>();

	private Action? liveConditions;

	private LockBackdrop? mainLive;

	private DispatcherQueueTimerHolder? coveredLater;

	private readonly Dictionary<string, Artwork> pictures = new Dictionary<string, Artwork>();

	private int pictureSide = 2048;

	private FxRect? spanBox;

	private string? spanWallpaper;

	private readonly Dictionary<string, string?> wallpaperOn = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

	private readonly HashSet<string> unreadable = new HashSet<string>();

	private DispatcherQueueTimerHolder? windowsPictureLater;

	private string? windowsWallpaper;

	private bool windowsWallpaperRead;

	private readonly Graphics graphics;

	private readonly LockPainter painter;

	private readonly DispatcherQueue queue;

	private readonly Func<MeloraSettings> settings;

	private readonly SessionWatch session = new SessionWatch();

	private readonly InputGuard guard = new InputGuard();

	private readonly ScreenKeeper keeper = new ScreenKeeper();

	private readonly LockSoundRule sounds = new LockSoundRule();

	private readonly DispatcherQueueTimer minuteTimer;

	private readonly DispatcherQueueTimer scrubTimer;

	private readonly DispatcherQueueTimer lineTimer;

	private readonly DispatcherQueueTimer idleTimer;

	private readonly DispatcherQueueTimer tapTimer;

	private LockGesture taps = new LockGesture(500L);

	private readonly List<LockWindow> windows = new List<LockWindow>();

	private LockScene? scene;

	private Hotkey? hotkey;

	private bool sessionLocked;

	private LockMode lastMode;

	private DesktopStyle? lastScene;

	private DesktopSceneController? desktopViews;

	private MonitorInfo? mainMonitor;

	private Track? track;

	private bool hasMusic;

	private Artwork? art;

	private IReadOnlyList<OutputDevice> outputs = Array.Empty<OutputDevice>();

	private string? currentOutput;

	private double volume;

	private LockPipeServer? pipe;

	private readonly LockScreenBackground background = new LockScreenBackground();

	private string tileCoverKey = "";

	public Action? PlayPause;

	public Action? Next;

	public Action? Previous;

	public Action? ToggleShuffle;

	public Action<double>? Seek;

	public Action<double>? SetVolume;

	public Action<string>? PickOutput;

	public Action? SettingsChanged;

	public Action? HotkeyChanged;

	private readonly MeloraParts parts;

	private bool failedThisTime;

	private long activeSince = Environment.TickCount64;

	private bool idleSawLocked;

	private int failedTimes;

	private bool fused;

	private string backgroundKey = "";

	private string iconKey = "";

	private bool asScreenSaver;

	public LiveSupport? Live { get; set; }

	public Func<string?> Licence { get; set; } = () => (string?)null;

	private bool LiveCan => Live?.CanMake ?? false;

	private bool MainCovered
	{
		get
		{
			if (scene != null)
			{
				return LockBackdrops.Covered(scene.BackgroundCovered, scene.SceneView, scene.Quiet);
			}
			return false;
		}
	}

	public Func<double> Position { get; set; } = () => 0.0;

	public Func<bool> Allowed { get; set; } = () => true;

	public Func<string, string?> GetText { get; set; } = (string _) => (string?)null;

	public Action<string, string?> SetText { get; set; } = delegate
	{
	};

	public ILockLyrics? Lyrics { get; set; }

	public Func<double, bool, Artwork?, LyricsFrame?>? WordFrame { get; set; }

	public ILockBeatGlow? Glow { get; set; }

	public Action<bool>? CoversDesktop { get; set; }

	public bool Up
	{
		get
		{
			if (scene == null && windows.Count <= 0)
			{
				return guard.Active;
			}
			return true;
		}
	}

	public Action? Fused { get; set; }

	public bool HotkeyTaken => hotkey?.Taken ?? false;

	public Hotkey? Shortcut => hotkey;

	public string? HotkeyTyping => hotkey?.Typing;

	private bool WordStage
	{
		get
		{
			if (WordFrame != null)
			{
				ILockLyrics lyrics = Lyrics;
				if (lyrics != null && lyrics.WordStyle)
				{
					return lyrics.Status == LockLyricsStatus.Synced;
				}
				return false;
			}
			return false;
		}
	}

	public Func<bool> ScreenSaverOn { get; set; } = () => false;

	public Func<bool> ScreenSaverLocks { get; set; } = () => false;

	public Action<bool>? ScreenSaverGone { get; set; }

	private bool ShownElsewhere { get; set; }

	private LockBackdrop BackdropFor(MeloraSettings s, MonitorInfo m, bool quiet)
	{
		string licence = Licence();
		string text = (spanBox.HasValue ? spanWallpaper : Melora.Platform.Lock.DesktopWallpaper.Path(m.Bounds));
		wallpaperOn[m.Device] = text;
		string lockWallpaper = s.LockWallpaper;
		LockBackgroundKind num = Looks.Background(s);
		bool lockPictureOk = num == LockBackgroundKind.Picture && !string.IsNullOrWhiteSpace(lockWallpaper) && File.Exists(lockWallpaper) && LoadPicture(lockWallpaper) != null;
		LiveSceneKind? desktopLive = ((s.DesktopMonitor == "all" || Monitors.Pick(s.DesktopMonitor).Device == m.Device) ? LockBackdrops.DesktopLive(s, !quiet, Allowed(), licence) : ((LiveSceneKind?)null));
		return LockBackdrops.For(num, !quiet, text, lockWallpaper, lockPictureOk, desktopLive, LockBackdrops.LockScene(s, licence), LiveCan);
	}

	private Artwork? MainBackdrop(LockScene on, LockBackdrop backdrop, double blur, bool draw)
	{
		if (Looks.Background(settings()) == LockBackgroundKind.Cover)
		{
			on.SetBackdrop(LockBackdropKind.Cover, null, blur, fade: true, draw);
			if (backdrop.Kind != LockBackdropKind.Cover)
			{
				return LoadPicture(backdrop.Picture, mainMonitor);
			}
			return null;
		}
		on.SetBackdrop(backdrop.Kind, LoadPicture(backdrop.Picture, mainMonitor), blur, fade: true, draw);
		return null;
	}

	private void PaintSide(LockWindow window, LockBackdrop backdrop, bool quiet, double blur, bool force = false)
	{
		Artwork artwork = ((backdrop.Kind == LockBackdropKind.Cover) ? art : LoadPicture(backdrop.Picture, window.Monitor));
		(LockBackdrop, Artwork, bool, double) tuple = (backdrop, artwork, quiet, blur);
		if (force || !sides.TryGetValue(window, out (LockBackdrop, Artwork, bool, double) value) || !value.Equals(tuple))
		{
			sides[window] = tuple;
			window.Paint(painter, backdrop.Kind, artwork, quiet, blur);
		}
	}

	private void LiveFor(LockWindow window, ContainerVisual? host, MonitorInfo m, LockBackdrop backdrop)
	{
		if (window.Main)
		{
			mainLive = backdrop;
		}
		if (backdrop.Kind != LockBackdropKind.Live)
		{
			if (lives.TryGetValue(window, out DesktopSceneController value))
			{
				value.HostOn = false;
				value.Update(settings(), track, (DateTimeOffset _) => Position(), music: true, Allowed(), Licence());
			}
			return;
		}
		LiveSupport live = Live;
		if (live == null || host == null)
		{
			return;
		}
		if (!lives.TryGetValue(window, out DesktopSceneController value2))
		{
			value2 = new DesktopSceneController(graphics, painter.Fonts, queue, host, m, lyricsShown: false, live)
			{
				HostStyle = DesktopStyle.Live
			};
			value2.SetArtwork(art, track);
			lives[window] = value2;
			Log.Info($"Melora lock: a live background on {m.Device} ({LiveCatalog.Raw(backdrop.Scene)})");
		}
		if (liveConditions == null)
		{
			liveConditions = delegate
			{
				Safely(delegate
				{
					foreach (DesktopSceneController value3 in lives.Values)
					{
						value3.LiveConditionsChanged();
					}
				});
			};
			live.Changed += liveConditions;
		}
		value2.HostLiveScene = LiveCatalog.Raw(backdrop.Scene);
		value2.HostOn = !window.Main || !MainCovered;
		value2.Update(settings(), track, (DateTimeOffset _) => Position(), music: true, Allowed(), Licence());
	}

	private void RefreshBackdrops(bool quiet)
	{
		if (scene == null || mainMonitor == null)
		{
			return;
		}
		MeloraSettings s = settings();
		double blur = Looks.LockBlur(s);
		PictureSize(s);
		foreach (LockWindow window in windows)
		{
			MonitorInfo monitor = window.Monitor;
			LockBackdrop backdrop = BackdropFor(s, monitor, quiet);
			if (window.Main)
			{
				Artwork wallpaperPicture = MainBackdrop(scene, backdrop, blur, quiet == scene.Quiet);
				if (quiet != scene.Quiet)
				{
					scene.SetQuiet(quiet, track, wallpaperPicture);
				}
				LiveFor(window, scene.LiveLayer, monitor, backdrop);
			}
			else
			{
				PaintSide(window, backdrop, quiet, blur);
				LiveFor(window, window.LiveHost, monitor, backdrop);
			}
		}
	}

	private void DesktopViewCameOrWent(bool came, bool faded)
	{
		coveredLater?.Stop();
		if (came && faded)
		{
			if (coveredLater == null)
			{
				coveredLater = new DispatcherQueueTimerHolder(queue);
			}
			coveredLater.Once(TimeSpan.FromSeconds(0.7), delegate
			{
				Safely(MainCoveredChanged);
			});
		}
		else
		{
			MainCoveredChanged();
		}
	}

	private void MainCoveredChanged()
	{
		if (scene == null || mainMonitor == null)
		{
			return;
		}
		LockBackdrop? lockBackdrop = mainLive;
		if (!lockBackdrop.HasValue)
		{
			return;
		}
		LockBackdrop valueOrDefault = lockBackdrop.GetValueOrDefault();
		if (valueOrDefault.Kind == LockBackdropKind.Live)
		{
			LockWindow lockWindow = windows.FirstOrDefault((LockWindow w) => w.Main);
			if (lockWindow != null)
			{
				LiveFor(lockWindow, scene.LiveLayer, mainMonitor, valueOrDefault);
			}
		}
	}

	private void DropLives()
	{
		coveredLater?.Stop();
		mainLive = null;
		List<DesktopSceneController> list = lives.Values.ToList();
		lives.Clear();
		sides.Clear();
		if (liveConditions != null && Live != null)
		{
			Live.Changed -= liveConditions;
		}
		liveConditions = null;
		foreach (DesktopSceneController item in list)
		{
			item.Dispose();
		}
	}

	private void PictureSize(MeloraSettings s)
	{
		double num = LockBackdrops.BlurRadius(Looks.LockBlur(s));
		int val = 2048;
		IReadOnlyList<MonitorInfo> readOnlyList = Monitors.All();
		int num2 = 4;
		foreach (MonitorInfo item in readOnlyList)
		{
			float num3 = (float)((double)item.Bounds.Width / item.Scale);
			float num4 = (float)((double)item.Bounds.Height / item.Scale);
			double sigmaPixels = num / 2.0 * LockLayout.Zoom(num3, num4) * item.Scale;
			num2 = Math.Min(num2, LockBackdrops.Divisor(sigmaPixels));
			val = Math.Max(val, LockBackdrops.PictureSide(LockBackdrops.Divisor(sigmaPixels), Math.Max(item.Bounds.Width, item.Bounds.Height)));
		}
		spanBox = ((readOnlyList.Count > 1 && Melora.Platform.DesktopWallpaper.Spanned()) ? new FxRect?(FxRect.Around(readOnlyList.Select((MonitorInfo m) => new FxRect(m.Bounds.Left, m.Bounds.Top, m.Bounds.Width, m.Bounds.Height)))) : ((FxRect?)null));
		FxRect? fxRect = spanBox;
		if (fxRect.HasValue)
		{
			FxRect valueOrDefault = fxRect.GetValueOrDefault();
			val = Math.Max(val, LockBackdrops.PictureSide(num2, (int)Math.Max(valueOrDefault.Width, valueOrDefault.Height)));
		}
		spanWallpaper = (spanBox.HasValue ? Melora.Platform.Lock.DesktopWallpaper.Path(Monitors.Primary().Bounds) : null);
		pictureSide = val;
	}

	private Artwork? LoadPicture(string? path, MonitorInfo? on)
	{
		Artwork artwork = LoadPicture(path);
		if (artwork != null && !(on == null))
		{
			FxRect? fxRect = spanBox;
			if (fxRect.HasValue)
			{
				FxRect valueOrDefault = fxRect.GetValueOrDefault();
				if (path != null && wallpaperOn.TryGetValue(on.Device, out string value) && string.Equals(value, path, StringComparison.OrdinalIgnoreCase))
				{
					(int, int, int, int)? tuple = SpanSlice.Pixels(artwork.Width, artwork.Height, valueOrDefault, new FxRect(on.Bounds.Left, on.Bounds.Top, on.Bounds.Width, on.Bounds.Height));
					if (tuple.HasValue)
					{
						(int, int, int, int) valueOrDefault2 = tuple.GetValueOrDefault();
						string key = $"{pictureSide}|{path}|{valueOrDefault2.Item1},{valueOrDefault2.Item2},{valueOrDefault2.Item3}x{valueOrDefault2.Item4}";
						if (pictures.TryGetValue(key, out Artwork value2))
						{
							return value2;
						}
						Artwork artwork2 = ArtworkCut.Cut(artwork, valueOrDefault2.Item1, valueOrDefault2.Item2, valueOrDefault2.Item3, valueOrDefault2.Item4) ?? artwork;
						pictures[key] = artwork2;
						return artwork2;
					}
					return artwork;
				}
			}
		}
		return artwork;
	}

	private Artwork? LoadPicture(string? path)
	{
		if (path == null)
		{
			return null;
		}
		string text = $"{pictureSide}|{path}";
		if (pictures.TryGetValue(text, out Artwork value))
		{
			return value;
		}
		if (unreadable.Contains(text))
		{
			return null;
		}
		try
		{
			byte[] bytes = File.ReadAllBytes(path);
			int side = pictureSide;
			Task<Artwork> task = Task.Run(() => Artwork.DecodeAsync(bytes, "wallpaper:" + path, side));
			if (task.Wait(TimeSpan.FromSeconds(3L)))
			{
				Artwork result = task.Result;
				if (result != null)
				{
					pictures[text] = result;
					return result;
				}
			}
			Log.Warn("Melora lock: a picture for the background couldn't be read in time, or isn't one");
		}
		catch (Exception ex)
		{
			Log.Warn("Melora lock: a picture for the background (" + ex.Message + ")");
		}
		unreadable.Add(text);
		return null;
	}

	private void TrimPictures()
	{
		unreadable.Clear();
		foreach (string item in pictures.Keys.Where((string k) => !k.StartsWith(2048 + "|", StringComparison.Ordinal)).ToList())
		{
			pictures.Remove(item);
		}
		while (pictures.Count > 3)
		{
			pictures.Remove(pictures.Keys.First());
		}
	}

	private LockBackdrop? WindowsPictureNow(MeloraSettings s, bool coverWanted)
	{
		LockBackgroundKind lockBackgroundKind = Looks.Background(s);
		if (lockBackgroundKind == LockBackgroundKind.Cover)
		{
			return LockBackdrops.WindowsPicture(lockBackgroundKind, coverWanted, null, null, lockPictureOk: false, LiveSceneKind.Wall);
		}
		string lockWallpaper = s.LockWallpaper;
		bool flag = !string.IsNullOrWhiteSpace(lockWallpaper) && File.Exists(lockWallpaper);
		string wallpaper = ((lockBackgroundKind == LockBackgroundKind.Picture && flag) ? null : WindowsWallpaper());
		return LockBackdrops.WindowsPicture(lockBackgroundKind, coverWanted, wallpaper, lockWallpaper, flag, LockBackdrops.LockScene(s, Licence()));
	}

	private string? WindowsWallpaper()
	{
		if (windowsWallpaperRead)
		{
			return windowsWallpaper;
		}
		windowsWallpaper = Melora.Platform.Lock.DesktopWallpaper.Path(Monitors.Primary().Bounds);
		windowsWallpaperRead = true;
		return windowsWallpaper;
	}

	public void WallpaperChanged()
	{
		windowsWallpaperRead = false;
		UpdateBackground();
	}

	private static long Stamp(string? path)
	{
		if (string.IsNullOrWhiteSpace(path))
		{
			return 0L;
		}
		try
		{
			return File.GetLastWriteTimeUtc(path).Ticks;
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException || ex is NotSupportedException) ? 1 : 0) != 0)
		{
			return 0L;
		}
	}

	private void WindowsPictureSoon(LockBackdrop picture, string key, double blur, int pw, int ph)
	{
		if (windowsPictureLater == null)
		{
			windowsPictureLater = new DispatcherQueueTimerHolder(queue);
		}
		windowsPictureLater.Once(TimeSpan.FromSeconds(1L), delegate
		{
			Guard.RunAsync("lock screen picture: the background", () => WindowsPicture(picture, key, blur, pw, ph));
		});
	}

	private async Task WindowsPicture(LockBackdrop want, string key, double blur, int pw, int ph)
	{
		if (backgroundKey != key)
		{
			return;
		}
		Artwork artwork = null;
		if (want.Kind == LockBackdropKind.Live && LiveCan)
		{
			LiveSceneKind scene = want.Scene;
			artwork = await Task.Run(() => LockLiveStill.Picture(scene, pw, ph, LivePalette.Plain));
		}
		if (artwork == null)
		{
			artwork = await Read(want.Picture, Math.Max(pw, ph));
		}
		if (artwork == null)
		{
			artwork = await Read(Melora.Platform.Lock.DesktopWallpaper.Path(Monitors.Primary().Bounds), Math.Max(pw, ph));
		}
		if (backgroundKey != key)
		{
			return;
		}
		if (artwork == null)
		{
			Log.Warn("lock screen picture: nothing to show for the background picked — Windows' own stays");
			return;
		}
		ID2D1Bitmap1 blurred = painter.Backdrop(artwork, pw, ph, 1f, LockBackdrops.BlurRadius(blur), 1.0);
		try
		{
			byte[] pixels = painter.Snapshot(pw, ph, delegate(ID2D1DeviceContext ctx)
			{
				LockPainter.DrawBackdrop(ctx, blurred, pw, ph, LockBackdrops.Darken(quiet: true));
			});
			byte[] png = await new Artwork
			{
				Key = key,
				Width = pw,
				Height = ph,
				Pixels = pixels
			}.EncodePngAsync();
			if (!(backgroundKey != key))
			{
				await background.Show(png, key);
			}
		}
		finally
		{
			if ((object)blurred != null)
			{
				((IDisposable)blurred).Dispose();
			}
		}
	}

	private static async Task<Artwork?> Read(string? path, int side)
	{
		if (string.IsNullOrWhiteSpace(path))
		{
			return null;
		}
		try
		{
			return await Artwork.DecodeAsync(await File.ReadAllBytesAsync(path), "lock-picture:" + path, side);
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException || ex is SecurityException) ? 1 : 0) != 0)
		{
			Log.Warn("lock screen picture: a picture couldn't be read (" + ex.Message + ")");
			return null;
		}
	}

	private bool Has(MeloraParts part)
	{
		return parts.Has(part);
	}

	public LockController(Graphics graphics, Fonts fonts, DispatcherQueue queue, Func<MeloraSettings> settings, MeloraParts parts = MeloraParts.SingleInstance | MeloraParts.TrayIcons | MeloraParts.Island | MeloraParts.Hotkeys | MeloraParts.Taskbar | MeloraParts.Updater | MeloraParts.UiProcess | MeloraParts.DesktopScene | MeloraParts.Mixer | MeloraParts.LicenceWrites | MeloraParts.SettingsWrites | MeloraParts.ScreenSaverSetup | MeloraParts.RestoreAtExit | MeloraParts.LockScreenPicture | MeloraParts.SignInTile | MeloraParts.IdleLock | MeloraParts.SessionSounds | MeloraParts.MediaSessions | MeloraParts.Covers | MeloraParts.Lyrics | MeloraParts.Outputs | MeloraParts.MeloraLock | MeloraParts.LockSounds | MeloraParts.BeatGlow)
	{
		LockController lockController = this;
		this.parts = parts;
		this.graphics = graphics;
		painter = new LockPainter(graphics, fonts);
		this.queue = queue;
		this.settings = settings;
		minuteTimer = OneShot(Minute);
		scrubTimer = queue.CreateTimer();
		scrubTimer.Interval = TimeSpan.FromSeconds(0.5);
		scrubTimer.IsRepeating = true;
		scrubTimer.Tick += delegate
		{
			lockController.Safely(delegate
			{
				lockController.scene?.UpdateScrub();
			});
		};
		lineTimer = OneShot(NextLine);
		idleTimer = OneShot(IdleCheck);
		tapTimer = OneShot(TapWaitOver);
		guard.Touched = delegate
		{
			queue.TryEnqueue(delegate
			{
				lockController.Safely(lockController.Touched);
			});
		};
		guard.Tapped = delegate(long at)
		{
			queue.TryEnqueue(delegate
			{
				lockController.Safely(delegate
				{
					lockController.Tap(LockTapKind.Space, at);
				});
			});
		};
		guard.Wheel = delegate(nint window, int x, int y, int delta)
		{
			queue.TryEnqueue(delegate
			{
				lockController.Safely(delegate
				{
					lockController.Wheel(window, x, y, delta);
				});
			});
		};
		session.Locked = SessionLocked;
		session.Unlocked = SessionUnlocked;
		session.Ending = SessionEnding;
		background.GetOriginal = () => MeloraData.Locate(lockController.GetText("lockScreenOriginal"), File.Exists);
		background.SetOriginal = delegate(string? path)
		{
			lockController.SetText("lockScreenOriginal", path);
		};
		background.GetChanged = () => lockController.GetText("lockScreenChanged") == "1";
		background.SetChanged = delegate(bool on)
		{
			lockController.SetText("lockScreenChanged", on ? "1" : null);
		};
		background.GetRefused = () => lockController.GetText("lockScreenPictureRefused");
		background.SetRefused = delegate(string? where)
		{
			lockController.SetText("lockScreenPictureRefused", where);
		};
		background.Refused = delegate
		{
			queue.TryEnqueue(delegate
			{
				lockController.SettingsChanged?.Invoke();
			});
		};
		background.GetTook = () => lockController.GetText("lockScreenPictureTook");
		background.SetTook = delegate(string? where)
		{
			lockController.SetText("lockScreenPictureTook", where);
		};
		Apply();
	}

	private DispatcherQueueTimer OneShot(Action tick)
	{
		DispatcherQueueTimer t = queue.CreateTimer();
		t.IsRepeating = false;
		t.Tick += delegate
		{
			t.Stop();
			Safely(tick);
		};
		return t;
	}

	private void Safely(Action a)
	{
		if (!Guard.Run("Melora lock", a) && Up)
		{
			failedThisTime = true;
			Guard.Run("Melora lock: leaving after a failure", delegate
			{
				Leave(ownerLetIn: false, quiet: true);
			});
		}
	}

	private TimeSpan IdleNow()
	{
		return TimeSpan.FromMilliseconds(Math.Min(LockNative.IdleTime().TotalMilliseconds, Environment.TickCount64 - activeSince));
	}

	public void RetryHotkey()
	{
		try
		{
			hotkey?.Recheck();
		}
		catch (Exception e)
		{
			Log.Error("Melora lock: shortcut", e);
		}
	}

	public void Apply()
	{
		MeloraSettings MeloraSettings = settings();
		try
		{
			if (Has(MeloraParts.Hotkeys))
			{
				if (hotkey == null)
				{
					hotkey = new Hotkey
					{
						Pressed = delegate
						{
							Show("shortcut");
						},
						Changed = delegate
						{
							HotkeyChanged?.Invoke();
						}
					};
				}
				hotkey.Set(MeloraSettings.LockScreen ? MeloraSettings.meloraLockHotkey : "");
			}
		}
		catch (Exception e)
		{
			Log.Error("Melora lock: shortcut", e);
		}
		ScheduleIdle();
		if (pipe == null && Has(MeloraParts.SignInTile) && LockPipeServer.Installed())
		{
			try
			{
				pipe = new LockPipeServer
				{
					Command = delegate(string c)
					{
						queue.TryEnqueue(delegate
						{
							Safely(delegate
							{
								TileCommand(c);
							});
						});
					}
				};
				SendTile();
			}
			catch (Exception e2)
			{
				Log.Error("lock tile pipe", e2);
			}
		}
		windowsWallpaperRead = false;
		UpdateBackground();
		if (scene != null && (scene.ClockSize != LockClockLook.ClockSize(MeloraSettings) || scene.PlayerSize != Looks.LockPlayerSize(MeloraSettings)))
		{
			Log.Info($"Melora lock: the clock at {LockClockLook.ClockSize(MeloraSettings):0.##}, the player at {Looks.LockPlayerSize(MeloraSettings):0.##} — made again");
			Rebuild();
			return;
		}
		if (scene != null)
		{
			scene.SetClock(LockClockFonts.Parse(MeloraSettings.LockClockFont), MeloraSettings.LockClockGlass);
		}
		if (scene != null)
		{
			Safely(delegate
			{
				RefreshBackdrops(scene.Quiet);
			});
		}
		scene?.SetCardOpacity(Looks.LockPlayerOpacity(MeloraSettings));
	}

	public void SetTrack(Track? song, bool music)
	{
		track = song;
		hasMusic = music;
		if (scene != null)
		{
			Safely(delegate
			{
				bool flag = !music || song == null;
				if (flag != scene.Quiet)
				{
					MusicCameOrWent(flag);
				}
				if (scene != null)
				{
					scrubTimer.Stop();
					if (!flag)
					{
						scene.SetTrack(song);
						if (song.Playing)
						{
							scrubTimer.Start();
						}
					}
					if (scene.LyricsShowing)
					{
						scene.UpdateLyrics(animated: true);
					}
					ScheduleLine();
					Keep();
					UpdateDesktopViews();
				}
			});
		}
		SendTile();
		UpdateBackground();
	}

	private void MusicCameOrWent(bool quiet)
	{
		if (scene != null)
		{
			Log.Info(quiet ? "Melora lock: nothing plays now — the wallpaper" : "Melora lock: music again — the player");
			RefreshBackdrops(quiet);
		}
	}

	public void SetArtwork(Artwork? picture)
	{
		art = picture;
		Track? obj = track;
		if ((object)obj != null && obj.NotMusic && picture != null)
		{
			iconKey = picture.Key;
		}
		if (scene != null)
		{
			Safely(delegate
			{
				scene.SetArtwork(picture);
				desktopViews?.SetArtwork(picture);
				foreach (DesktopSceneController value2 in lives.Values)
				{
					value2.SetArtwork(picture, track);
				}
				(LockBackdrop, Artwork, bool, double) value;
				if (!scene.Quiet)
				{
					foreach (LockWindow item in windows.Where((LockWindow w) => !w.Main && sides.TryGetValue(w, out value) && value.Item1.Kind == LockBackdropKind.Cover))
					{
						PaintSide(item, LockBackdrop.Cover, quiet: false, sides[item].Blur);
					}
				}
			});
		}
		SendTile();
		UpdateBackground();
	}

	public void SetAudio(IReadOnlyList<OutputDevice> list, string? current, double level)
	{
		outputs = list;
		currentOutput = current;
		volume = level;
		if (scene != null)
		{
			Safely(delegate
			{
				scene.SetOutputs(list, current, level, Native.HasBattery());
			});
		}
	}

	public void LyricsChanged()
	{
		if (scene != null)
		{
			Safely(delegate
			{
				scene.LyricsChanged();
				desktopViews?.SetLyrics(SceneLyricsOf(Lyrics));
				ScheduleLine();
				Keep();
			});
		}
	}

	public void Show(string why)
	{
		session.Register();
		if (sessionLocked && LockNative.SessionIsLocked() == false)
		{
			sessionLocked = false;
		}
		if (Up || sessionLocked)
		{
			Log.Info($"Melora lock ({why}): not now ({(Up ? "already up" : "Windows is locked")})");
			return;
		}
		if (ShownElsewhere)
		{
			Log.Info("Melora lock (" + why + "): not now (Windows' screen saver shows it)");
			return;
		}
		MeloraSettings MeloraSettings = settings();
		if (!MeloraSettings.LockScreen && !asScreenSaver)
		{
			Log.Info("Melora lock (" + why + "): Lock Screen is off in the mini app");
			return;
		}
		if (fused)
		{
			Log.Info("Melora lock (" + why + "): off after its failures until Melora starts again");
			return;
		}
		failedThisTime = false;
		if (!Allowed())
		{
			Log.Info("Melora lock (" + why + "): the free days are over — not shown");
			return;
		}
		bool flag = !hasMusic || this.track == null;
		Log.Info("Melora lock comes (" + why + (flag ? ", nothing plays" : "") + ")");
		tapTimer.Stop();
		taps = NewTaps();
		guard.Start();
		if (!guard.Hooked)
		{
			Log.Warn("Melora lock: the keyboard and mouse can't be heard — not shown");
			guard.Stop();
			return;
		}
		try
		{
			Build(flag);
		}
		catch (Exception e)
		{
			Log.Error("Melora lock: drawing", e);
			failedThisTime = true;
			Leave(ownerLetIn: false, quiet: true);
			return;
		}
		guard.SetWindows(windows.Select((LockWindow w) => w.Handle));
		ScheduleMinute();
		Track track = this.track;
		if ((object)track != null && track.Playing && !flag)
		{
			scrubTimer.Start();
		}
		ScheduleLine();
		Keep();
		if (sounds.meloraLockShown(DateTimeOffset.Now) && MeloraSettings.LockSounds && Allowed())
		{
			MemorySound.Play(LockSounds.LockWav);
		}
		try
		{
			Glow?.MeloraLock(windows.Select((LockWindow w) => w.Handle).ToList());
		}
		catch (Exception e2)
		{
			Log.Error("Melora lock: glow", e2);
		}
		try
		{
			CoversDesktop?.Invoke(obj: true);
		}
		catch (Exception e3)
		{
			Log.Error("Melora lock: the desktop scene", e3);
		}
	}

	private void Build(bool quiet, bool rebuilt = false)
	{
		MeloraSettings MeloraSettings = settings();
		MonitorInfo monitorInfo = Monitors.Primary();
		double blur = Looks.LockBlur(MeloraSettings);
		PictureSize(MeloraSettings);
		foreach (MonitorInfo item in Monitors.All())
		{
			bool flag = item.Device == monitorInfo.Device;
			LockWindow lockWindow = new LockWindow(this, flag, item);
			windows.Add(lockWindow);
			LockBackdrop backdrop = BackdropFor(MeloraSettings, item, quiet);
			if (flag)
			{
				mainMonitor = item;
				float monitorScale = (float)item.Scale;
				float width = (float)((double)item.Bounds.Width / item.Scale);
				float height = (float)((double)item.Bounds.Height / item.Scale);
				scene = new LockScene(painter, width, height, monitorScale, still: false, Looks.LockPlayerSize(MeloraSettings), Looks.LockPlayerOpacity(MeloraSettings), LockClockLook.ClockSize(MeloraSettings))
				{
					Position = Position,
					WordFrame = WordFrame,
					LyricLead = MeloraSettings.LyricsSyncSeconds
				};
				scene.BackgroundCoveredChanged = delegate
				{
					Safely(MainCoveredChanged);
				};
				Artwork wallpaperPicture = MainBackdrop(scene, backdrop, blur, draw: false);
				Log.Info($"Melora lock: {item.Device} {item.Bounds.Width}x{item.Bounds.Height} x{item.Scale:0.##} zoom {scene.Zoom:0.##}");
				lockWindow.PixelsPerPoint = scene.RootScale;
				scene.HintsSeen = delegate(bool cover, bool flag3)
				{
					MeloraSettings meloraSettings2 = settings();
					if (meloraSettings2.LockCoverHintSeen != cover || meloraSettings2.LockLyricsHintSeen != flag3)
					{
						meloraSettings2.LockCoverHintSeen = cover;
						meloraSettings2.LockLyricsHintSeen = flag3;
						SettingsChanged?.Invoke();
					}
				};
				scene.SetOutputs(outputs, currentOutput, volume, Native.HasBattery());
				scene.Set(quiet ? null : track, art, LockClockFonts.Parse(MeloraSettings.LockClockFont), MeloraSettings.LockClockGlass, MeloraSettings.LockRecord, MeloraSettings.LockGlass, MeloraSettings.LockCoverHintSeen, MeloraSettings.LockLyricsHintSeen, Lyrics, wallpaperPicture);
				if (!quiet && track != null)
				{
					scene.SetTrack(track);
				}
				scene.Root.Scale = new Vector3(scene.RootScale, scene.RootScale, 1f);
				lockWindow.Attach(graphics.Compositor, scene.Root);
				if (!quiet && lastMode != LockMode.Normal)
				{
					scene.Go(lastMode, animated: false);
				}
				int num;
				if (!quiet && !rebuilt)
				{
					ILockLyrics lyrics = Lyrics;
					num = ((lyrics != null && lyrics.OpenOnLock && lyrics.Status == LockLyricsStatus.Synced) ? 1 : 0);
				}
				else
				{
					num = 0;
				}
				bool flag2 = (byte)num != 0;
				if (flag2 && scene.Mode != LockMode.Lyrics)
				{
					scene.Go(LockMode.Lyrics, animated: false);
				}
				if (!quiet && !flag2)
				{
					DesktopStyle? desktopStyle = lastScene;
					if (desktopStyle.HasValue)
					{
						DesktopStyle valueOrDefault = desktopStyle.GetValueOrDefault();
						ShowDesktopView(valueOrDefault, animated: false);
					}
				}
				LiveFor(lockWindow, scene.LiveLayer, item, backdrop);
			}
			else
			{
				PaintSide(lockWindow, backdrop, quiet, blur, force: true);
				LiveFor(lockWindow, lockWindow.LiveHost, item, backdrop);
			}
		}
		foreach (LockWindow item2 in windows.OrderBy((LockWindow w) => w.Main))
		{
			item2.Show();
		}
	}

	private void Touched()
	{
		if (Up)
		{
			Log.Info("Melora lock: a touch");
			Leave(ownerLetIn: true);
		}
	}

	private static LockGesture NewTaps()
	{
		try
		{
			uint dpi = (uint)Math.Round(Monitors.Primary().Scale * 96.0);
			return new LockGesture(LockNative.GetDoubleClickTime(), Native.GetSystemMetricsForDpi(36, dpi), Native.GetSystemMetricsForDpi(37, dpi));
		}
		catch (Exception ex)
		{
			Log.Warn("Melora lock: the double-click settings (" + ex.Message + ")");
			return new LockGesture(500L);
		}
	}

	private void Tap(LockTapKind kind, long at, int x = 0, int y = 0, bool acted = false)
	{
		if (!Up)
		{
			return;
		}
		switch (taps.Tap(kind, at, x, y, acted))
		{
		case LockGestureResult.Leave:
			Log.Info("Melora lock: double (" + ((kind == LockTapKind.Space) ? "Space" : "a click") + ")");
			tapTimer.Stop();
			Leave(ownerLetIn: true);
			return;
		case LockGestureResult.Switch:
			SwitchView();
			if (!Up)
			{
				return;
			}
			break;
		}
		WaitForTap();
	}

	private void WaitForTap()
	{
		tapTimer.Stop();
		long? due = taps.Due;
		if (due.HasValue)
		{
			long valueOrDefault = due.GetValueOrDefault();
			tapTimer.Interval = TimeSpan.FromMilliseconds(Math.Max(1L, valueOrDefault - Environment.TickCount64));
			tapTimer.Start();
		}
	}

	private void TapWaitOver()
	{
		if (Up)
		{
			if (taps.Elapsed(Environment.TickCount64) == LockGestureResult.Switch)
			{
				SwitchView();
			}
			if (Up)
			{
				WaitForTap();
			}
		}
	}

	private void SwitchView()
	{
		LockView lockView = ((scene == null) ? new LockView(LockMode.Normal) : new LockView(scene.Mode, scene.SceneView));
		LockScene lockScene = scene;
		LockView? lockView2 = ((lockScene == null || lockScene.Quiet) ? ((LockView?)null) : LockViews.Next(lockView, DesktopStyles.Parse(settings().DesktopStyle), art != null, LockModes.HasWords(Lyrics?.Status ?? LockLyricsStatus.None, Lyrics?.Lines.Count ?? 0), WordStage));
		if (scene != null && lockView2.HasValue)
		{
			LockView valueOrDefault = lockView2.GetValueOrDefault();
			Log.Info($"Melora lock: switch ({lockView} → {valueOrDefault})");
			DesktopStyle? desktopStyle = valueOrDefault.Scene;
			if (desktopStyle.HasValue)
			{
				DesktopStyle valueOrDefault2 = desktopStyle.GetValueOrDefault();
				ShowDesktopView(valueOrDefault2);
			}
			else if (scene.SceneView.HasValue)
			{
				scene.Go(valueOrDefault.Mode, animated: false);
				HideDesktopView();
			}
			else
			{
				scene.Go(valueOrDefault.Mode);
			}
			ScheduleLine();
			Keep();
		}
		else
		{
			Log.Info("Melora lock: switch — nothing to switch to, it goes");
			Leave(ownerLetIn: true);
		}
	}

	private void ShowDesktopView(DesktopStyle style, bool animated = true)
	{
		if (scene != null && !(mainMonitor == null))
		{
			if (desktopViews == null)
			{
				desktopViews = MakeDesktopViews(scene, mainMonitor);
			}
			desktopViews.HostStyle = style;
			desktopViews.HostOn = true;
			UpdateDesktopViews();
			scene.ShowScene(style, animated);
			DesktopViewCameOrWent(came: true, animated);
		}
	}

	private void HideDesktopView()
	{
		if (desktopViews != null)
		{
			desktopViews.HostOn = false;
			UpdateDesktopViews();
		}
		scene?.ShowScene(null);
		DesktopViewCameOrWent(came: false, faded: true);
	}

	private DesktopSceneController MakeDesktopViews(LockScene on, MonitorInfo monitor)
	{
		DesktopSceneController desktopSceneController = new DesktopSceneController(graphics, painter.Fonts, queue, on.SceneLayer, monitor, DesktopFeature.AuraLyrics(settings()));
		desktopSceneController.HostTop = LockFace.At(on.ClockSize).Below * (double)on.Zoom;
		desktopSceneController.SetArtwork(art);
		desktopSceneController.SetLyrics(SceneLyricsOf(Lyrics));
		return desktopSceneController;
	}

	private void UpdateDesktopViews()
	{
		if (desktopViews != null)
		{
			desktopViews.Update(settings(), track, (DateTimeOffset _) => Position(), hasMusic && track != null, Allowed());
		}
	}

	private static SceneLyrics SceneLyricsOf(ILockLyrics? l)
	{
		if (l != null)
		{
			return new SceneLyrics(Enum.Parse<SceneLyricsStatus>(l.Status.ToString()), l.Lines.Select((LockLyricLine x) => new SceneLyricLine(x.Id, x.Time, x.Text)).ToList());
		}
		return SceneLyrics.None;
	}

	private void DropDesktopViews()
	{
		DesktopSceneController? desktopSceneController = desktopViews;
		desktopViews = null;
		desktopSceneController?.Dispose();
	}

	private bool CoverTap(long at, int x, int y)
	{
		Tap(LockTapKind.Click, at, x, y, acted: true);
		return scene == null;
	}

	public void Leave(bool ownerLetIn, bool quiet = false)
	{
		bool flag = Up || windows.Count > 0;
		Step("timers", delegate
		{
			minuteTimer.Stop();
			scrubTimer.Stop();
			lineTimer.Stop();
			tapTimer.Stop();
			taps.Reset();
		});
		Step("input", guard.Stop);
		Step("screen keeper", delegate
		{
			keeper.Set(keep: false);
		});
		LockScene oldScene = scene;
		scene = null;
		Step("mode", delegate
		{
			if (oldScene != null && !oldScene.Quiet)
			{
				LockScene lockScene = oldScene;
				lastMode = lockScene.Mode;
				lastScene = lockScene.SceneView;
			}
		});
		Step("desktop views", DropDesktopViews);
		Step("live backgrounds", DropLives);
		Step("pictures", TrimPictures);
		Step("scene", delegate
		{
			oldScene?.Dispose();
		});
		List<LockWindow> list = windows.ToList();
		windows.Clear();
		foreach (LockWindow item in list)
		{
			Step("window", item.Dispose);
		}
		Step("glow", delegate
		{
			Glow?.MeloraLock(Array.Empty<nint>());
		});
		Step("desktop scene", delegate
		{
			CoversDesktop?.Invoke(obj: false);
		});
		activeSince = Environment.TickCount64;
		if (flag)
		{
			Log.Info(ownerLetIn ? "Melora lock goes: the owner" : "Melora lock goes");
			Step("sound", delegate
			{
				if (sounds.meloraLockGone(ownerLetIn, DateTimeOffset.Now) && !quiet && settings().UnlockSound && Allowed() && !ScreenSaverLocksAfter())
				{
					MemorySound.Play(LockSounds.UnlockWav);
				}
			});
			Step("idle", ScheduleIdle);
		}
		Step("screen saver", ScreenSaverEnded);
		if (!failedThisTime)
		{
			return;
		}
		failedThisTime = false;
		if (++failedTimes >= 2 && !fused)
		{
			fused = true;
			Log.Warn("Melora lock: failed twice — off until Melora starts again");
			Step("fuse", delegate
			{
				Fused?.Invoke();
			});
		}
	}

	private void Step(string what, Action a)
	{
		try
		{
			a();
		}
		catch (Exception e)
		{
			failedThisTime = true;
			Log.Error("Melora lock: leaving (" + what + ")", e);
		}
	}

	private void SessionLocked()
	{
		sessionLocked = true;
		if (Up)
		{
			Leave(ownerLetIn: false, quiet: true);
		}
		if (sounds.SessionLocked(DateTimeOffset.Now) && settings().LockSounds && Allowed() && Has(MeloraParts.SessionSounds))
		{
			MemorySound.Play(LockSounds.LockWav);
		}
		idleTimer.Stop();
	}

	private void SessionUnlocked()
	{
		sessionLocked = false;
		activeSince = Environment.TickCount64;
		if (Up)
		{
			Leave(ownerLetIn: false, quiet: true);
		}
		if (LockSoundRule.SessionUnlocked() && settings().UnlockSound && Allowed() && Has(MeloraParts.SessionSounds))
		{
			MemorySound.Play(LockSounds.UnlockWav);
		}
		ScheduleIdle();
	}

	internal bool Click(LockWindow window, double x, double y, int screenX, int screenY)
	{
		long at = Environment.TickCount64;
		if (scene == null || !window.Main)
		{
			Safely(delegate
			{
				Tap(LockTapKind.Click, at, screenX, screenY);
			});
			return false;
		}
		bool hold = false;
		Safely(delegate
		{
			var (lockHit, num) = scene.HitTest(x, y);
			scene.Press(lockHit, x, y);
			bool flag;
			switch (lockHit)
			{
			case LockHit.Previous:
			case LockHit.PlayPause:
			case LockHit.Next:
			case LockHit.Scrub:
			case LockHit.Volume:
				flag = true;
				break;
			default:
				flag = false;
				break;
			}
			hold = flag;
			switch (lockHit)
			{
			case LockHit.Cover:
				if (!CoverTap(at, screenX, screenY))
				{
					scene.Go(LockModes.AfterCoverClick(scene.Mode));
					ScheduleLine();
					Keep();
				}
				return;
			case LockHit.Vinyl:
				if (!CoverTap(at, screenX, screenY))
				{
					scene.Go(LockMode.Normal);
					Keep();
				}
				return;
			case LockHit.PlayPause:
				PlayPause?.Invoke();
				return;
			case LockHit.Next:
				Next?.Invoke();
				return;
			case LockHit.Previous:
				Previous?.Invoke();
				return;
			case LockHit.Shuffle:
				ToggleShuffle?.Invoke();
				return;
			case LockHit.Output:
				scene.ToggleDevices();
				return;
			case LockHit.Device:
				if (num < outputs.Count)
				{
					PickOutput?.Invoke(outputs[num].Id);
					DispatcherQueueTimer dispatcherQueueTimer = OneShot(delegate
					{
						scene?.ToggleDevices(false);
					});
					dispatcherQueueTimer.Interval = TimeSpan.FromSeconds(0.35);
					dispatcherQueueTimer.Start();
					return;
				}
				break;
			case LockHit.Volume:
				scene.HoldVolume(on: true);
				SetVolume?.Invoke((double)num / 1000.0);
				return;
			case LockHit.Scrub:
				if (track != null)
				{
					scene.HoldScrub((double)num / 1000.0);
					return;
				}
				break;
			case LockHit.FontButton:
				scene.ToggleFonts();
				return;
			case LockHit.FontTile:
				settings().LockClockFont = LockClockFonts.Key(LockClockFonts.All[num]);
				SettingsChanged?.Invoke();
				scene.SetClock(LockClockFonts.All[num], settings().LockClockGlass);
				return;
			case LockHit.ClockGlass:
				settings().LockClockGlass = !settings().LockClockGlass;
				SettingsChanged?.Invoke();
				scene.SetClock(LockClockFonts.Parse(settings().LockClockFont), settings().LockClockGlass);
				return;
			case LockHit.Inert:
				return;
			}
			Tap(LockTapKind.Click, at, screenX, screenY);
		});
		return hold;
	}

	internal void Moved(LockWindow window, double? x, double? y)
	{
		if (scene == null || !window.Main)
		{
			return;
		}
		Safely(delegate
		{
			if (x.HasValue)
			{
				double valueOrDefault = x.GetValueOrDefault();
				if (y.HasValue)
				{
					double valueOrDefault2 = y.GetValueOrDefault();
					if (scene.ScrubHeld)
					{
						scene.HoldScrub(scene.ScrubFractionAt(valueOrDefault, valueOrDefault2));
						return;
					}
					if (scene.VolumeHeld)
					{
						SetVolume?.Invoke(scene.VolumeFractionAt(valueOrDefault, valueOrDefault2));
						return;
					}
				}
			}
			scene.Hover(x, y);
		});
	}

	internal void Released(LockWindow window, double? x, double? y)
	{
		if (scene == null || !window.Main)
		{
			return;
		}
		Safely(delegate
		{
			scene.Unpress();
			if (x.HasValue)
			{
				double valueOrDefault = x.GetValueOrDefault();
				if (y.HasValue)
				{
					double valueOrDefault2 = y.GetValueOrDefault();
					if (scene.ScrubHeld)
					{
						scene.HoldScrub(scene.ScrubFractionAt(valueOrDefault, valueOrDefault2));
					}
				}
			}
			double? num = scene.ReleaseScrub();
			if (num.HasValue)
			{
				double valueOrDefault3 = num.GetValueOrDefault();
				if (x.HasValue && track != null)
				{
					Seek?.Invoke(valueOrDefault3 * Math.Max(track.Duration, 1.0));
				}
			}
			scene.HoldVolume(on: false);
		});
	}

	private void Wheel(nint window, int x, int y, int delta)
	{
		if (scene != null)
		{
			LockWindow lockWindow = windows.FirstOrDefault((LockWindow w) => w.Main);
			if (lockWindow != null && lockWindow.Handle == window)
			{
				var (x2, y2) = lockWindow.ToDips(x, y);
				scene.Wheel(x2, y2, delta);
			}
		}
	}

	private void ScheduleMinute()
	{
		minuteTimer.Stop();
		minuteTimer.Interval = LockText.UntilNextMinute(DateTime.Now);
		minuteTimer.Start();
	}

	private void Minute()
	{
		if (scene != null)
		{
			scene.Minute();
			ScheduleMinute();
		}
	}

	private void ScheduleLine()
	{
		lineTimer.Stop();
		LockScene lockScene = scene;
		if (lockScene != null && lockScene.LyricsShowing)
		{
			TimeSpan? timeSpan = scene.UntilNextLine();
			if (timeSpan.HasValue)
			{
				TimeSpan valueOrDefault = timeSpan.GetValueOrDefault();
				lineTimer.Interval = valueOrDefault;
				lineTimer.Start();
			}
		}
	}

	private void NextLine()
	{
		scene?.UpdateLyrics(animated: true);
		ScheduleLine();
	}

	private void Keep()
	{
		ScreenKeeper screenKeeper = keeper;
		LockScene lockScene = scene;
		if (lockScene == null)
		{
			goto IL_0037;
		}
		if (!lockScene.LyricsShowing)
		{
			DesktopStyle? sceneView = lockScene.SceneView;
			if (!sceneView.HasValue || sceneView != DesktopStyle.Words)
			{
				goto IL_0037;
			}
		}
		bool flag = true;
		goto IL_0039;
		IL_0039:
		int num;
		if (flag)
		{
			Track track = this.track;
			if ((object)track != null && track.Playing)
			{
				num = ((Lyrics?.KeepScreenOn ?? true) ? 1 : 0);
				goto IL_0066;
			}
		}
		num = 0;
		goto IL_0066;
		IL_0094:
		bool flag2;
		screenKeeper.Set(flag2);
		return;
		IL_0066:
		flag2 = (byte)num != 0;
		bool flag3;
		if (flag2)
		{
			ILockLyrics lyrics = Lyrics;
			if (lyrics != null)
			{
				LockLyricsStatus status = lyrics.Status;
				if ((uint)(status - 2) <= 1u)
				{
					flag3 = true;
					goto IL_0090;
				}
			}
			flag3 = false;
			goto IL_0090;
		}
		goto IL_0094;
		IL_0037:
		flag = false;
		goto IL_0039;
		IL_0090:
		flag2 = flag3;
		goto IL_0094;
	}

	private void ScheduleIdle()
	{
		idleTimer.Stop();
		if (Has(MeloraParts.IdleLock))
		{
			MeloraSettings MeloraSettings = settings();
			session.Register();
			if (sessionLocked && LockNative.SessionIsLocked() == false)
			{
				sessionLocked = false;
			}
			if (MeloraSettings.LockScreen && MeloraSettings.meloraLockIdle > 0 && !Up && !sessionLocked && !ScreenSaverOn())
			{
				TimeSpan? timeSpan = IdleSchedule.Next(IdleNow(), TimeSpan.FromMinutes(MeloraSettings.meloraLockIdle));
				idleTimer.Interval = timeSpan ?? TimeSpan.FromSeconds(1L);
				idleTimer.Start();
			}
		}
	}

	private void IdleCheck()
	{
		MeloraSettings MeloraSettings = settings();
		if (MeloraSettings.meloraLockIdle <= 0 || Up || ScreenSaverOn())
		{
			return;
		}
		TimeSpan timeSpan = TimeSpan.FromMinutes(MeloraSettings.meloraLockIdle);
		session.Register();
		bool? flag = LockNative.SessionIsLocked();
		if (flag == false)
		{
			sessionLocked = false;
		}
		if (sessionLocked || flag == true)
		{
			idleSawLocked = true;
			idleTimer.Interval = timeSpan;
			idleTimer.Start();
			return;
		}
		if (idleSawLocked)
		{
			idleSawLocked = false;
			activeSince = Environment.TickCount64;
		}
		if (IdleNow() < timeSpan)
		{
			ScheduleIdle();
			return;
		}
		if (Monitors.FullScreenInFront())
		{
			idleTimer.Interval = timeSpan;
			idleTimer.Start();
			return;
		}
		Show("idle");
		if (!Up)
		{
			idleTimer.Interval = timeSpan;
			idleTimer.Start();
		}
	}

	private void TileCommand(string command)
	{
		Log.Info("lock tile: " + command);
		switch (command)
		{
		case "playpause":
			PlayPause?.Invoke();
			break;
		case "next":
			Next?.Invoke();
			break;
		case "previous":
			Previous?.Invoke();
			break;
		}
	}

	private void SendTile()
	{
		if (pipe == null)
		{
			return;
		}
		pipe.Song(track?.Playing ?? false, (!hasMusic) ? "" : track?.Title, (!hasMusic) ? "" : track?.Artist);
		string text = ((!hasMusic) ? "" : (art?.Key ?? ""));
		if (!(text == tileCoverKey))
		{
			tileCoverKey = text;
			if (text.Length == 0 || art == null)
			{
				pipe.Cover(192, null);
				return;
			}
			byte[] bgra = LockPipe.Square(art.Pixels, art.Width, art.Height);
			pipe.Cover(192, bgra);
		}
	}

	private async Task UpdateBackground()
	{
		if (!Has(MeloraParts.LockScreenPicture))
		{
			return;
		}
		try
		{
			MeloraSettings MeloraSettings = settings();
			int num;
			if (hasMusic)
			{
				Track? obj = track;
				if (((object)obj == null || !obj.NotMusic) && art != null)
				{
					num = ((iconKey.Length == 0 || art.Key != iconKey) ? 1 : 0);
					goto IL_009c;
				}
			}
			num = 0;
			goto IL_009c;
			IL_009c:
			bool coverWanted = (byte)num != 0;
			LockBackdrop? lockBackdrop = ((MeloraSettings.LockScreen && MeloraSettings.LockScreenCover && background.Supported) ? WindowsPictureNow(MeloraSettings, coverWanted) : ((LockBackdrop?)null));
			if (lockBackdrop.HasValue)
			{
				LockBackdrop valueOrDefault = lockBackdrop.GetValueOrDefault();
				MonitorInfo monitorInfo = Monitors.Primary();
				int pw = Math.Min(monitorInfo.Bounds.Width, 2560);
				int ph = (int)Math.Round((double)pw * (double)monitorInfo.Bounds.Height / (double)monitorInfo.Bounds.Width);
				if (valueOrDefault.Kind != LockBackdropKind.Cover)
				{
					double blur = Looks.LockBlur(MeloraSettings);
					string text = LockBackdrops.Key(valueOrDefault, null, blur, pw, ph, (valueOrDefault.Kind == LockBackdropKind.Picture) ? Stamp(valueOrDefault.Picture) : 0);
					if (!(text == backgroundKey))
					{
						backgroundKey = text;
						WindowsPictureSoon(valueOrDefault, text, blur, pw, ph);
					}
					return;
				}
				windowsPictureLater?.Stop();
				if (art.Key == backgroundKey)
				{
					return;
				}
				backgroundKey = art.Key;
				Artwork picture = art;
				ID2D1Bitmap1 blurred = painter.Backdrop(picture, pw, ph, 1f);
				try
				{
					byte[] pixels = painter.Snapshot(pw, ph, delegate(ID2D1DeviceContext ctx)
					{
						LockPainter.DrawBackdrop(ctx, blurred, pw, ph, 0.2);
					});
					byte[] png = await new Artwork
					{
						Key = picture.Key,
						Width = pw,
						Height = ph,
						Pixels = pixels
					}.EncodePngAsync();
					if (backgroundKey != picture.Key)
					{
						return;
					}
					await background.Show(png, picture.Key);
				}
				finally
				{
					if ((object)blurred != null)
					{
						((IDisposable)blurred).Dispose();
					}
				}
			}
			else
			{
				windowsPictureLater?.Stop();
				if (backgroundKey.Length > 0 || background.Pending)
				{
					backgroundKey = "";
					await background.Restore();
				}
			}
		}
		catch (Exception e)
		{
			Log.Error("lock screen picture", e);
		}
	}

	public void DisplayChanged()
	{
		windowsWallpaperRead = false;
		UpdateBackground();
		if (Up)
		{
			Rebuild();
		}
	}

	private void Rebuild()
	{
		Safely(delegate
		{
			LockScene lockScene = scene;
			if (lockScene != null && !lockScene.Quiet)
			{
				lastMode = lockScene.Mode;
				lastScene = lockScene.SceneView;
			}
			bool quiet = !hasMusic || track == null;
			DesktopSceneController oldViews = desktopViews;
			desktopViews = null;
			List<KeyValuePair<LockWindow, DesktopSceneController>> list = lives.ToList();
			List<KeyValuePair<LockWindow, (LockBackdrop, Artwork, bool, double)>> list2 = sides.ToList();
			lives.Clear();
			sides.Clear();
			LockScene oldScene = scene;
			List<LockWindow> list3 = windows.ToList();
			scene = null;
			windows.Clear();
			LockWindow key;
			DesktopSceneController value;
			try
			{
				Build(quiet, rebuilt: true);
			}
			catch
			{
				foreach (LockWindow window in windows)
				{
					Step("new window", window.Dispose);
				}
				windows.Clear();
				windows.AddRange(list3);
				scene = oldScene;
				DropDesktopViews();
				desktopViews = oldViews;
				foreach (DesktopSceneController value5 in lives.Values)
				{
					Step("new live background", value5.Dispose);
				}
				lives.Clear();
				sides.Clear();
				foreach (KeyValuePair<LockWindow, DesktopSceneController> item in list)
				{
					item.Deconstruct(out key, out value);
					LockWindow key2 = key;
					DesktopSceneController value2 = value;
					lives[key2] = value2;
				}
				foreach (KeyValuePair<LockWindow, (LockBackdrop, Artwork, bool, double)> item2 in list2)
				{
					item2.Deconstruct(out key, out var value3);
					LockWindow key3 = key;
					(LockBackdrop, Artwork, bool, double) value4 = value3;
					sides[key3] = value4;
				}
				throw;
			}
			guard.SetWindows(windows.Select((LockWindow w) => w.Handle));
			Step("old desktop views", delegate
			{
				oldViews?.Dispose();
			});
			foreach (KeyValuePair<LockWindow, DesktopSceneController> item3 in list)
			{
				item3.Deconstruct(out key, out value);
				DesktopSceneController desktopSceneController = value;
				Step("old live background", desktopSceneController.Dispose);
			}
			Step("old scene", delegate
			{
				oldScene?.Dispose();
			});
			foreach (LockWindow item4 in list3)
			{
				Step("old window", item4.Dispose);
			}
			try
			{
				Glow?.MeloraLock(windows.Select((LockWindow w) => w.Handle).ToList());
			}
			catch (Exception e)
			{
				Log.Error("Melora lock: glow", e);
			}
		});
	}

	private void RestoreBackgroundNow()
	{
		if (!Has(MeloraParts.LockScreenPicture) || (backgroundKey.Length == 0 && !background.Pending))
		{
			return;
		}
		backgroundKey = "";
		try
		{
			if (!Task.Run(() => background.RestoreForExit()).Wait(TimeSpan.FromSeconds(4L)))
			{
				Log.Warn("lock screen picture: the restore didn't finish in 4 s");
			}
		}
		catch (Exception e)
		{
			Log.Error("lock screen picture: restore", e);
		}
	}

	private void SessionEnding()
	{
		Log.Info("session ends: Windows' lock-screen picture as it was");
		RestoreBackgroundNow();
	}

	public void Dispose()
	{
		if (Up)
		{
			Leave(ownerLetIn: false, quiet: true);
		}
		idleTimer.Stop();
		windowsPictureLater?.Stop();
		hotkey?.Dispose();
		pipe?.Dispose();
		RestoreBackgroundNow();
		guard.Dispose();
		session.Dispose();
		painter.Dispose();
	}

	public SaverStart ShowAsScreenSaver()
	{
		if (Up)
		{
			asScreenSaver = true;
			Log.Info("Melora lock: already up — it's the screen saver now");
			return SaverStart.Shown;
		}
		asScreenSaver = true;
		Show("screen saver");
		if (Up)
		{
			return SaverStart.Shown;
		}
		asScreenSaver = false;
		if (!sessionLocked && Allowed())
		{
			return SaverStart.Failed;
		}
		return SaverStart.NotNow;
	}

	private bool ScreenSaverLocksAfter()
	{
		if (asScreenSaver)
		{
			return ScreenSaverLocks();
		}
		return false;
	}

	private void ScreenSaverEnded()
	{
		if (asScreenSaver)
		{
			asScreenSaver = false;
			Log.Info(failedThisTime ? "Melora lock: the screen saver ends with it (after a failure)" : "Melora lock: the screen saver ends with it");
			ScreenSaverGone?.Invoke(failedThisTime);
		}
	}

	public void ScreenSaverElsewhere(bool up)
	{
		if (up == ShownElsewhere)
		{
			return;
		}
		ShownElsewhere = up;
		DateTimeOffset now = DateTimeOffset.Now;
		if (up)
		{
			if (Up)
			{
				Log.Info("Melora lock: Windows' screen saver shows its own — this one goes");
				Leave(ownerLetIn: false, quiet: true);
			}
			sounds.meloraLockShown(now);
			idleTimer.Stop();
		}
		else
		{
			sounds.meloraLockGone(ownerLetIn: false, now);
			activeSince = Environment.TickCount64;
			ScheduleIdle();
		}
		try
		{
			CoversDesktop?.Invoke(up);
		}
		catch (Exception e)
		{
			Log.Error("Melora lock: the desktop scene", e);
		}
	}
}
