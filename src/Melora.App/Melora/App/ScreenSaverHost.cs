using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using Melora.App.Glow;
using Melora.App.Lock;
using Melora.Audio;
using Melora.Desktop;
using Melora.Diagnostics;
using Melora.Island;
using Melora.Lyrics;
using Melora.Media;
using Melora.Platform;
using Melora.Platform.Audio;
using Melora.Platform.Lock;
using Melora.Rendering;
using Melora.ScreenSaver;
using Melora.Settings;
using Windows.System;
using Windows.UI.Composition;

namespace Melora.App;

internal sealed class ScreenSaverHost
{
	private sealed class DisplayWatch : NativeWindow
	{
		public Action? Changed { get; init; }

		public DisplayWatch()
		{
			Create("Melora.ScreenSaverHost", 0u, 0u, 0, 0, 0, 0, "Melora screen saver");
		}

		protected override nint? OnMessage(uint msg, nint wParam, nint lParam)
		{
			if ((msg == 126 || msg == 736) ? true : false)
			{
				Changed?.Invoke();
			}
			return null;
		}
	}

	private readonly int scrPid;

	private readonly MeloraSettings settings;

	private readonly MeloraParts parts;

	private readonly global::Melora.Licence.Licence licence;

	private readonly DispatcherQueue queue;

	private readonly Graphics graphics;

	private readonly Fonts fonts;

	private readonly LyricsHost lyrics;

	private readonly LockLyricsFeed lockLyrics;

	private readonly NowPlayingModel model = new NowPlayingModel();

	private readonly MediaSessionSource source;

	private readonly IAudioOutputs? outputs;

	private readonly BeatGlowController? glow;

	private readonly LockController MeloraLock;

	private readonly ScreenSaverSignals signals = new ScreenSaverSignals();

	private readonly DispatcherQueueTimer pauseEnd;

	private readonly DisplayWatch displays;

	private readonly bool windowsLocksAfter;

	private readonly long locksFrom;

	private Process? scr;

	private string artworkKey = "";

	private bool ended;

	public static void Run(int scrPid)
	{
		Log.FileName = "Melora-screensaver";
		string text = ScreenSaverLink.ThisDesktop() ?? "?";
		Log.Info($"screen saver host: Melora {typeof(Program).Assembly.GetName().Version} for Melora.scr {scrPid}, on the \"{text}\" desktop");
		AppDomain.CurrentDomain.UnhandledException += delegate(object _, UnhandledExceptionEventArgs e2)
		{
			Log.Error("screen saver host: unhandled", e2.ExceptionObject as Exception);
		};
		if (scrPid > 0 && !ScreenSaverSignals.Alive(scrPid))
		{
			Log.Info($"screen saver host: Melora.scr {scrPid} has already ended — nothing to show");
			return;
		}
		ScreenSaverHost screenSaverHost = null;
		try
		{
			screenSaverHost = new ScreenSaverHost(scrPid, ScreenSaverProtocol.IsScreenSaverDesktop(text));
			screenSaverHost.Live();
		}
		catch (Exception e)
		{
			Log.Error("screen saver host: failed", e);
			if (screenSaverHost != null)
			{
				screenSaverHost.End(failed: true, "it failed");
			}
			else
			{
				using ScreenSaverSignals screenSaverSignals = new ScreenSaverSignals();
				screenSaverSignals.Gone();
				ScreenSaverLink.Tell(5);
			}
		}
		finally
		{
			screenSaverHost?.TearDown();
		}
		MemorySound.LetFinish(TimeSpan.FromSeconds(1L));
		Log.Info("screen saver host: ends");
	}

	private ScreenSaverHost(int scrPid, bool onScreenSaverDesktop)
	{
		this.scrPid = scrPid;
		settings = new SettingsStore(SettingsStore.DefaultPath, readOnly: true).Load();
		parts = MeloraRun.ScreenSaverHost(settings.BeatGlow, settings.GlowOnLock);
		windowsLocksAfter = onScreenSaverDesktop && new ScreenSaverSystem().Live().Secure;
		locksFrom = ScrStartedAt(scrPid) + (long)ScreenSaverProtocol.LockHold(windowsLocksAfter ? ScreenSaverLink.GracePeriod() : null).TotalMilliseconds;
		licence = App.MakeLicence(settings, readOnly: true);
		licence.Refresh();
		CompositionHost.EnsureDispatcherQueue();
		queue = DispatcherQueue.GetForCurrentThread();
		SynchronizationContext.SetSynchronizationContext(new VisualCapture.QueueContext(queue));
		UiStalls.WatchThisThread();
		lyrics = new LyricsHost(queue, () => settings, demo: false);
		Compositor compositor = new Compositor();
		graphics = new Graphics(compositor);
		fonts = new Fonts(graphics.DWrite);
		if (parts.Has(MeloraParts.Outputs))
		{
			outputs = new CoreAudioOutputs();
		}
		MeloraLock = new LockController(graphics, fonts, queue, () => settings, parts)
		{
			Position = () => model.PositionAt(DateTimeOffset.Now),
			PlayPause = PlayPause,
			Next = delegate
			{
				Skip(forward: true);
			},
			Previous = delegate
			{
				Skip(forward: false);
			},
			Seek = Seek,
			ToggleShuffle = ToggleShuffle,
			PickOutput = delegate(string id)
			{
				outputs?.SetDefault(id);
			},
			SetVolume = delegate(double level)
			{
				outputs?.SetVolume(level);
			},
			SettingsChanged = delegate
			{
				Log.Info("screen saver host: a setting changed on Melora Lock — kept for this time only");
			},
			Allowed = () => licence.Allowed,
			ScreenSaverOn = () => true,
			ScreenSaverLocks = () => windowsLocksAfter && Environment.TickCount64 >= locksFrom,
			ScreenSaverGone = delegate(bool failed)
			{
				End(failed, failed ? "Melora Lock went after a failure" : "Melora Lock went");
			}
		};
		DesktopWords.Factory = (object g) => new DesktopLyricsWords((Graphics)g, fonts, lyrics, () => settings);
		lockLyrics = new LockLyricsFeed(lyrics, queue, () => settings);
		lockLyrics.Changed += MeloraLock.LyricsChanged;
		MeloraLock.Lyrics = lockLyrics;
		MeloraLock.WordFrame = lockLyrics.Frame;
		if (parts.Has(MeloraParts.BeatGlow))
		{
			glow = new BeatGlowController(compositor, queue, (string _) => 0, () => Array.Empty<string>(), (string _) => (Func<IslandBody?>?)null);
			MeloraLock.Glow = glow;
		}
		if (outputs != null)
		{
			outputs.OutputsChanged += delegate
			{
				OnUi(Audio);
			};
			outputs.VolumeChanged += delegate
			{
				OnUi(Audio);
			};
			Audio();
		}
		pauseEnd = queue.CreateTimer();
		pauseEnd.IsRepeating = false;
		pauseEnd.Tick += delegate
		{
			pauseEnd.Stop();
			Guard.Run("screen saver host: the long pause", UpdateMusic);
		};
		source = new MediaSessionSource(queue, sharperCovers: true, askForCovers: false);
		source.Changed += delegate
		{
			Guard.Run("screen saver host: music", MusicChanged);
		};
		displays = new DisplayWatch
		{
			Changed = delegate
			{
				Guard.Run("screen saver host: monitors changed", MeloraLock.DisplayChanged);
			}
		};
		Log.Info($"screen saver host: ready ({parts}){(windowsLocksAfter ? ", Windows locks after it" : "")}");
	}

	private static long ScrStartedAt(int pid)
	{
		long tickCount = Environment.TickCount64;
		if (pid <= 0)
		{
			return tickCount;
		}
		try
		{
			using Process process = Process.GetProcessById(pid);
			long num = (long)(DateTime.Now - process.StartTime).TotalMilliseconds;
			return (num >= 0 && num < 60000) ? (tickCount - num) : tickCount;
		}
		catch (Exception ex) when (((ex is ArgumentException || ex is InvalidOperationException || ex is Win32Exception || ex is NotSupportedException) ? 1 : 0) != 0)
		{
			return tickCount;
		}
	}

	private void Live()
	{
		WatchScr();
		queue.TryEnqueue(delegate
		{
			Guard.RunAsync("screen saver host: starting", StartAsync);
		});
		NativeWindow.RunLoop();
	}

	private async Task StartAsync()
	{
		try
		{
			Task start = source.StartAsync();
			start.ContinueWith(delegate(Task t)
			{
				Log.Error("screen saver host: media sessions", t.Exception?.GetBaseException());
			}, CancellationToken.None, TaskContinuationOptions.OnlyOnFaulted, TaskScheduler.Default);
			if (await Task.WhenAny(start, Task.Delay(ScreenSaverProtocol.MusicWait)) != start)
			{
				Log.Info($"screen saver host: the media sessions not read in {ScreenSaverProtocol.MusicWait.TotalSeconds:F0} s — Melora Lock comes, the song joins later");
			}
			Show();
		}
		catch (Exception e)
		{
			Log.Error("screen saver host: starting Melora Lock", e);
			End(failed: true, "Melora Lock couldn't start");
		}
	}

	private void Show()
	{
		if (!ended)
		{
			UpdateMusic();
			LockController.SaverStart saverStart = MeloraLock.ShowAsScreenSaver();
			Log.Info($"screen saver host: Melora Lock — {saverStart}");
			if (saverStart == LockController.SaverStart.Shown)
			{
				signals.Shown();
				ScreenSaverLink.Tell(3);
				return;
			}
			End(saverStart == LockController.SaverStart.Failed, $"Melora Lock didn't come ({saverStart})");
		}
	}

	private void End(bool failed, string why)
	{
		if (!ended)
		{
			ended = true;
			signals.Gone();
			ScreenSaverLink.Tell(failed ? 5 : 4);
			Quitting.Now("screen saver host: " + why);
		}
	}

	private void WatchScr()
	{
		if (scrPid <= 0)
		{
			Log.Info("screen saver host: no Melora.scr to watch (started by hand) — it ends with its Melora Lock");
			return;
		}
		try
		{
			scr = Process.GetProcessById(scrPid);
			scr.Exited += delegate
			{
				queue.TryEnqueue(delegate
				{
					Guard.Run("screen saver host: Melora.scr ended", delegate
					{
						End(failed: false, "Melora.scr ended");
					});
				});
				Thread.Sleep(ScreenSaverProtocol.HostEndWait);
				Log.Warn("screen saver host: Melora.scr ended and this host didn't follow — ended");
				TerminateProcess(GetCurrentProcess(), 0u);
			};
			scr.EnableRaisingEvents = true;
		}
		catch (Exception ex) when (((ex is ArgumentException || ex is InvalidOperationException || ex is Win32Exception) ? 1 : 0) != 0)
		{
			Log.Info($"screen saver host: Melora.scr {scrPid} is gone ({ex.GetType().Name})");
			queue.TryEnqueue(delegate
			{
				Guard.Run("screen saver host: Melora.scr gone", delegate
				{
					End(failed: false, "Melora.scr is gone");
				});
			});
		}
	}

	private void TearDown()
	{
		Step("Melora lock", MeloraLock.Dispose);
		if (glow != null)
		{
			Step("glow", glow.Dispose);
		}
		Step("media sessions", source.Dispose);
		if (outputs != null)
		{
			Step("outputs", outputs.Dispose);
		}
		Step("monitors", displays.Dispose);
		Step("Melora.scr", delegate
		{
			if (scr != null)
			{
				scr.EnableRaisingEvents = false;
				scr.Dispose();
			}
		});
		Step("signals", delegate
		{
			signals.Gone();
			signals.Dispose();
		});
		static void Step(string what, Action a)
		{
			try
			{
				a();
			}
			catch (Exception e)
			{
				Log.Error("screen saver host: letting go (" + what + ")", e);
			}
		}
	}

	private void MusicChanged()
	{
		Track track = source.Current?.Track;
		model.Apply(track, DateTimeOffset.Now);
		lyrics.Follow(model.Track, model.LengthKnown);
		string key = track?.ArtworkKey ?? "";
		if (key != artworkKey)
		{
			artworkKey = key;
			byte[] bytes = source.Artwork;
			if (bytes != null && key.Length > 0)
			{
				Guard.RunAsync("screen saver host: the cover", () => LoadArtwork(bytes, key));
			}
			else if (track == null || key.Length == 0)
			{
				MeloraLock.SetArtwork(null);
				glow?.SetArtwork(null);
			}
		}
		UpdateMusic();
	}

	private async Task LoadArtwork(byte[] bytes, string key)
	{
		Artwork art = await Artwork.DecodeCoverAsync(bytes, key);
		if (!(key != artworkKey))
		{
			glow?.SetArtwork(art);
			if (art != null)
			{
				await art.Prepared;
			}
			if (!(key != artworkKey))
			{
				MeloraLock.SetArtwork(art);
			}
		}
	}

	private void UpdateMusic()
	{
		DateTimeOffset now = DateTimeOffset.Now;
		bool flag = licence.MusicAllowed && model.HasMusic(now);
		pauseEnd.Stop();
		if (flag)
		{
			TimeSpan? timeSpan = model.LongPauseIn(now);
			if (timeSpan.HasValue)
			{
				TimeSpan valueOrDefault = timeSpan.GetValueOrDefault();
				pauseEnd.Interval = valueOrDefault;
				pauseEnd.Start();
			}
		}
		MeloraLock.SetTrack(model.Track, flag);
		lockLyrics.Song = LyricsFeed.KeyOf(model.Track);
		glow?.Update(settings, model.Track?.Playing ?? false, licence.Allowed, source.Current?.Aumid, model.Track?.App);
	}

	private void Audio()
	{
		if (outputs != null)
		{
			MeloraLock.SetAudio(outputs.Outputs.ToList(), outputs.DefaultId, outputs.Volume);
		}
	}

	private void OnUi(Action a)
	{
		if (queue.HasThreadAccess)
		{
			Guard.Run("screen saver host", a);
			return;
		}
		queue.TryEnqueue(delegate
		{
			Guard.Run("screen saver host", a);
		});
	}

	private void PlayPause()
	{
		Log.Info("screen saver host: play/pause (" + model.Track?.App + ")");
		model.BeginPlayPause(DateTimeOffset.Now);
		source.PlayPause();
		UpdateMusic();
	}

	private void Skip(bool forward)
	{
		Track? track = model.Track;
		if ((object)track != null && track.Video)
		{
			source.Seek(model.VideoJump(forward, DateTimeOffset.Now));
		}
		else if (forward)
		{
			source.Next();
		}
		else
		{
			source.Previous();
		}
	}

	private void Seek(double seconds)
	{
		model.BeginSeek(seconds, DateTimeOffset.Now, source.SeekHold);
		source.Seek(seconds);
		UpdateMusic();
	}

	private void ToggleShuffle()
	{
		bool? flag = model.Track?.Shuffle;
		if (flag.HasValue)
		{
			bool valueOrDefault = flag == true;
			model.BeginShuffle(DateTimeOffset.Now);
			source.SetShuffle(!valueOrDefault);
			UpdateMusic();
		}
	}

	[DllImport("kernel32.dll")]
	private static extern nint GetCurrentProcess();

	[DllImport("kernel32.dll")]
	private static extern bool TerminateProcess(nint process, uint code);
}
