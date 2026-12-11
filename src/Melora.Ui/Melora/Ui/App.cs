using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Runtime;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Markup;
using Microsoft.UI.Xaml.Media;
using Melora.Audio;
using Melora.Diagnostics;
using Melora.Ipc;
using Melora.Platform;
using Melora.Settings;
using Melora.Ui.Gallery;
using Melora.Ui.Sheets;
using Melora.Updates;
using WinRT;

namespace Melora.Ui;

[WinRTRuntimeClassName("Microsoft.UI.Xaml.IApplicationOverrides")]
public partial class App : Application
{
	public static readonly TimeSpan IdleExit = Performance.Best.UiIdleExit;

	public static readonly TimeSpan PrestartExit = Performance.Best.UiPrestartExit;

	private UiPipe? pipe;

	private DispatcherQueue queue;

	private DispatcherQueueTimer idle;

	private MiniWindow? mini;

	private CodeSheet? code;

	private WelcomeSheet? welcome;

	private WhatsNewSheet? whatsNew;

	private LockInviteWindow? invite;

	private UpdateWindow? update;

	private MixerWindow? mixer;

	private WallpaperWindow? wallpapers;

	private JamWindow? jamPlayer;

	private int[]? trayAnchor;

	private bool prestarted;

	private long prestartedAt;

	private readonly TaskCompletionSource firstState = new TaskCompletionSource();

	private readonly Coalescer<UiMessage> latest = new Coalescer<UiMessage>();

	private DispatcherQueueTimer? latestTimer;

	private bool quitting;

	private readonly HashSet<object> watchers = new HashSet<object>();

	private readonly HashSet<object> sheetsUp = new HashSet<object>();

	private static long settingsSeq;

	public static readonly TimeSpan TrimAfter = Performance.Best.UiTrimAfter;

	private DispatcherQueueTimer? trim;

	private int trimFrom;

	private bool trimming;

	public static UiMessage State { get; private set; } = new UiMessage
	{
		Type = "state"
	};

	public static App Current_ => (App)Application.Current;

	internal int SentToMelora { get; private set; }

	private bool AnyWindowShown => ShownCount > 0;

	private int ShownCount => new bool?[9]
	{
		mini?.Shown,
		code?.Shown,
		welcome?.Shown,
		whatsNew?.Shown,
		invite?.Shown,
		update?.Shown,
		mixer?.Shown,
		wallpapers?.Shown,
		jamPlayer?.Shown
	}.Count((bool? s) => s == true);

	public bool MiniShown => mini?.OnScreen ?? false;

	public static event Action<string>? IslandSeen;

	public static event Action? StateChanged;

	public static event Action<IReadOnlyDictionary<string, double>>? PeaksChanged;

	public static event Action<PreviewMessage>? PreviewArrived;

	public App()
	{
		Startup.Mark("app");
		InitializeComponent();
		Startup.Mark("xaml");
		base.UnhandledException += delegate(object _, Microsoft.UI.Xaml.UnhandledExceptionEventArgs e)
		{
			Log.Error("ui: unhandled", e.Exception);
			e.Handled = true;
		};
	}

	protected override async void OnLaunched(LaunchActivatedEventArgs args)
	{
		Startup.Mark("launched");
		string[] argv = Environment.GetCommandLineArgs();
		(string, string)? tuple = RenderCli.Job(argv);
		if (tuple.HasValue)
		{
			(string, string) valueOrDefault = tuple.GetValueOrDefault();
			Log.ConsoleOnly = true;
			await RenderCli.Run(valueOrDefault.Item1, valueOrDefault.Item2);
			return;
		}
		queue = DispatcherQueue.GetForCurrentThread();
		idle = queue.CreateTimer();
		idle.Interval = IdleExit;
		idle.IsRepeating = false;
		idle.Tick += delegate
		{
			if (!AnyWindowShown)
			{
				Quit(prestarted ? "started ahead of a click that never came" : "idle");
			}
		};
		string show = Arg(argv, "--show");
		bool ahead = ((ReadOnlySpan<string>)argv).Contains("--prestart");
		bool aheadOfMini = Arg(argv, "--prestart") == "mini";
		string pipeName = Arg(argv, "--pipe");
		if (pipeName == null)
		{
			Quit("no --pipe: not started by Melora.exe");
			return;
		}
		Task<UiPipe> task = Task.Run(async delegate
		{
			UiPipe obj = await UiPipe.ConnectAsync(Post, pipeName, 5000, delegate(UiPipe p)
			{
				pipe = p;
				p.Received += Handle;
				p.Disconnected += delegate
				{
					Quit("Melora.exe went");
				};
			});
			obj.Send(new UiMessage
			{
				Type = "hello"
			});
			return obj;
		});
		string text = show;
		bool flag = ((text == "mini" || text == "mini.show") ? true : false);
		if (flag || aheadOfMini)
		{
			Mini();
		}
		UiPipe uiPipe;
		try
		{
			uiPipe = await task;
		}
		catch (Exception e)
		{
			Log.Error("ui: Melora isn't running", e);
			Quit("no Melora.exe");
			return;
		}
		Startup.Mark("connected");
		int? num = uiPipe.ServerProcessId();
		if (num.HasValue)
		{
			int server = num.GetValueOrDefault();
			try
			{
				Process processById = Process.GetProcessById(server);
				processById.EnableRaisingEvents = true;
				processById.Exited += delegate
				{
					queue.TryEnqueue(delegate
					{
						Quit($"Melora.exe {server} ended");
					});
				};
				if (processById.HasExited)
				{
					Quit($"Melora.exe {server} ended");
				}
			}
			catch (ArgumentException)
			{
				Quit($"Melora.exe {server} ended");
			}
			catch (Exception ex2) when (((ex2 is InvalidOperationException || ex2 is Win32Exception) ? 1 : 0) != 0)
			{
				Log.Warn($"ui: can't watch Melora.exe {server} ({ex2.Message}); the pipe will tell");
			}
		}
		if (show != null)
		{
			bool flag2;
			switch (show)
			{
			case "mini":
			case "mini.show":
			case "wallpapers":
				flag2 = true;
				break;
			default:
				flag2 = false;
				break;
			}
			if (flag2)
			{
				await FirstState(TimeSpan.FromMilliseconds(250L));
			}
			Show(show, ParseAnchor(argv), Arg(argv, "--text"));
		}
		else if (ahead)
		{
			prestarted = true;
			prestartedAt = Environment.TickCount64;
			ArmPrestartExit();
			bool flag2 = aheadOfMini;
			if (flag2)
			{
				flag2 = await FirstState(TimeSpan.FromSeconds(2L));
			}
			if (flag2 && !AnyWindowShown)
			{
				Mini().Prepare();
			}
		}
	}

	private void Post(Action a)
	{
		queue.TryEnqueue(delegate
		{
			try
			{
				a();
			}
			catch (Exception ex)
			{
				Log.Error("ui: a message failed at " + ex.StackTrace?.Split('\n').FirstOrDefault()?.Trim(), ex);
			}
		});
	}

	private void ArmPrestartExit()
	{
		if (prestarted && !(idle == null) && !AnyWindowShown)
		{
			TimeSpan timeSpan = Performance.For(State.Settings).UiPrestartExit - TimeSpan.FromMilliseconds(Environment.TickCount64 - prestartedAt);
			idle.Stop();
			idle.Interval = ((timeSpan > TimeSpan.FromMilliseconds(1L)) ? timeSpan : TimeSpan.FromMilliseconds(1L));
			idle.Start();
		}
	}

	private async Task<bool> FirstState(TimeSpan most)
	{
		if (!firstState.Task.IsCompleted)
		{
			await Task.WhenAny(firstState.Task, Task.Delay(most));
		}
		return firstState.Task.IsCompleted;
	}

	private static string? Arg(string[] argv, string name)
	{
		int num = Array.IndexOf(argv, name);
		if (num < 0 || num + 1 >= argv.Length || argv[num + 1].StartsWith("--", StringComparison.Ordinal))
		{
			return null;
		}
		return argv[num + 1];
	}

	private static int[]? ParseAnchor(string[] argv)
	{
		int num = Array.IndexOf(argv, "--anchor");
		if (num < 0 || num + 1 >= argv.Length)
		{
			return null;
		}
		int result;
		int[] array = (from s in argv[num + 1].Split(',')
			select int.TryParse(s, out result) ? result : 0).ToArray();
		if (array.Length != 4)
		{
			return null;
		}
		return array;
	}

	private void Handle(UiMessage m)
	{
		switch (m.Type)
		{
		case "state":
			if (!quitting)
			{
				bool num = !firstState.Task.IsCompleted;
				if (State.Settings == null)
				{
					Startup.Mark("state");
				}
				if (m.Artwork == null && State.Artwork != null && m.Track?.ArtworkKey == State.Track?.ArtworkKey)
				{
					m.Artwork = State.Artwork;
				}
				if (m.Seq.GetValueOrDefault() < settingsSeq && State.Settings != null)
				{
					m.Settings = State.Settings;
				}
				if ((object)m.Mixer == null)
				{
					MixerState mixerState = (m.Mixer = State.Mixer);
				}
				State = m;
				Performance.Use(m.Settings);
				App.StateChanged?.Invoke();
				firstState.TrySetResult();
				if (num)
				{
					ArmPrestartExit();
				}
			}
			break;
		case "show":
			if (!quitting)
			{
				Show(m.Name ?? "mini", m.Anchor, m.Text);
			}
			break;
		case "peaks":
			if (m.Peaks != null && !quitting)
			{
				App.PeaksChanged?.Invoke(m.Peaks);
			}
			break;
		case "island":
			if (m.Name != null)
			{
				App.IslandSeen?.Invoke(m.Name);
			}
			break;
		case "preview":
			if (!quitting)
			{
				PreviewMessage previewMessage = Previews.Answered(m);
				if (previewMessage != null)
				{
					App.PreviewArrived?.Invoke(previewMessage);
				}
			}
			break;
		case "bye":
			Quit("bye");
			break;
		}
	}

	public void Send(UiMessage m)
	{
		foreach (UiMessage item in latest.Flush(Environment.TickCount64))
		{
			SendNow(item);
		}
		SendNow(m);
	}

	private void SendNow(UiMessage m)
	{
		SentToMelora++;
		pipe?.Send(m);
	}

	public void SendLatest(string key, UiMessage m)
	{
		foreach (UiMessage item in latest.Offer(key, m, Environment.TickCount64))
		{
			SendNow(item);
		}
		if (!latest.Holding)
		{
			return;
		}
		if (latestTimer == null)
		{
			latestTimer = DispatcherQueue.GetForCurrentThread().CreateTimer();
			latestTimer.Interval = TimeSpan.FromMilliseconds(33L);
			latestTimer.IsRepeating = true;
			latestTimer.Tick += delegate
			{
				foreach (UiMessage item2 in latest.Due(Environment.TickCount64))
				{
					SendNow(item2);
				}
				if (!latest.Holding)
				{
					latestTimer.Stop();
				}
			};
		}
		if (!latestTimer.IsRunning)
		{
			latestTimer.Start();
		}
	}

	private void Quit(string why)
	{
		Log.Info("ui: closing (" + why + ")");
		foreach (UiMessage item in latest.Flush(Environment.TickCount64))
		{
			SendNow(item);
		}
		if (!quitting)
		{
			SendNow(new UiMessage
			{
				Type = "going"
			});
		}
		pipe?.Flush(TimeSpan.FromMilliseconds(250L));
		if (!quitting)
		{
			quitting = true;
			try
			{
				mini?.ForgetIdentity();
			}
			catch (Exception ex)
			{
				Log.Warn("ui: the mini app's identity stayed (" + ex.Message + ")");
			}
			mixer?.Unhook();
			try
			{
				jamPlayer?.Close_();
			}
			catch (Exception ex)
			{
				Log.Warn("ui: the jam player's mode stayed on (" + ex.Message + ")");
			}
			try
			{
				Exit();
			}
			catch (Exception e)
			{
				Log.Error("ui: exit", e);
			}
			Task.Run(async delegate
			{
				await Task.Delay(2000);
				Log.Info("ui: still up 2 s after Exit — ended");
				Process.GetCurrentProcess().Kill();
			});
		}
	}

	internal static void Pose(UiMessage m)
	{
		State = m;
		Performance.Use(m.Settings);
		App.StateChanged?.Invoke();
	}

	internal static void PosePeaks(Dictionary<string, double> peaks)
	{
		App.PeaksChanged?.Invoke(peaks);
	}

	public void WatchPeaks(object who, bool on)
	{
		bool flag = watchers.Count > 0;
		if (on)
		{
			watchers.Add(who);
		}
		else
		{
			watchers.Remove(who);
		}
		bool flag2 = watchers.Count > 0;
		if (flag2 != flag)
		{
			Send(new UiMessage
			{
				Type = "command",
				Name = "mixer.watch",
				Arg = (flag2 ? 1 : 0)
			});
		}
	}

	public void NotchSheetUp(object who, bool up)
	{
		bool flag = sheetsUp.Count > 0;
		if (up)
		{
			sheetsUp.Add(who);
		}
		else
		{
			sheetsUp.Remove(who);
		}
		bool flag2 = sheetsUp.Count > 0;
		if (flag2 != flag)
		{
			Send(new UiMessage
			{
				Type = "command",
				Name = "island.sheet",
				Arg = (flag2 ? 1 : 0)
			});
		}
	}

	public void SendSettings(MeloraSettings changed)
	{
		MeloraSettings meloraSettings = JsonSerializer.Deserialize<MeloraSettings>(JsonSerializer.Serialize(changed)) ?? new MeloraSettings();
		State.Settings = meloraSettings;
		Performance.Use(meloraSettings);
		SendLatest("settings", new UiMessage
		{
			Type = "settings",
			Settings = meloraSettings,
			Seq = (settingsSeq += 1L)
		});
		App.StateChanged?.Invoke();
	}

	private void Show(string name, int[]? anchor, string? text = null)
	{
		idle.Stop();
		prestarted = false;
		idle.Interval = IdleExit;
		bool flag = false;
		switch (name)
		{
		case "wallpapers":
			if (wallpapers == null)
			{
				wallpapers = new WallpaperWindow();
				wallpapers.Hidden += ShapedWindow.Guarded("welcome: gallery gone", delegate
				{
					welcome?.GalleryHidden();
				});
			}
			wallpapers.Open();
			break;
		case "update":
			if ((object)update == null)
			{
				update = new UpdateWindow();
			}
			update.Closed_ -= WindowClosed;
			update.Closed_ += WindowClosed;
			update.Open();
			break;
		case "invite":
			trayAnchor = anchor ?? trayAnchor;
			TourEnded(State.Track != null);
			break;
		case "whatsnew":
		{
			MeloraRelease meloraRelease = MeloraRelease.Bundled();
			if ((object)meloraRelease != null)
			{
				if (whatsNew == null)
				{
					whatsNew = new WhatsNewSheet(meloraRelease);
				}
				whatsNew.Open(anchor);
			}
			break;
		}
		case "welcome":
		{
			if (welcome == null)
			{
				welcome = new WelcomeSheet();
			}
			MiniWindow? miniWindow = mini;
			if ((object)miniWindow != null && miniWindow.Shown)
			{
				mini.Hide();
			}
			welcome.Open(anchor);
			break;
		}
		case "jam":
			OpenJamPlayer();
			break;
		case "mixer":
			trayAnchor = anchor ?? trayAnchor;
			if ((object)mixer == null)
			{
				mixer = new MixerWindow();
			}
			mixer.Toggle(anchor ?? trayAnchor);
			break;
		case "code":
		{
			if (code == null)
			{
				code = new CodeSheet();
			}
			MiniWindow? miniWindow2 = mini;
			if ((object)miniWindow2 != null && miniWindow2.Shown)
			{
				mini.Hide();
			}
			if (State.Licence?.Status == "trialOver")
			{
				welcome?.Dismiss();
			}
			code.Open(anchor);
			break;
		}
		case "mini.show":
			trayAnchor = anchor ?? trayAnchor;
			if (text == "general")
			{
				Mini().Shell.GoTo(MiniShell.Page.General);
			}
			Mini().Open(Drawn);
			flag = true;
			break;
		default:
			trayAnchor = anchor ?? trayAnchor;
			Mini().Toggle(Drawn);
			flag = true;
			break;
		}
		if (!AnyWindowShown)
		{
			WindowClosed();
		}
		else if (!flag)
		{
			Startup.NextFrame(Drawn);
		}
		void Drawn()
		{
			Send(new UiMessage
			{
				Type = "shown",
				Name = name,
				Ms = Startup.Now
			});
		}
	}

	internal MiniWindow PoseMini()
	{
		return Mini();
	}

	public void OpenJamPlayer()
	{
		try
		{
			idle.Stop();
			prestarted = false;
			idle.Interval = IdleExit;
			jamPlayer ??= new JamWindow();
			jamPlayer.Closed_ -= WindowClosed;
			jamPlayer.Closed_ += WindowClosed;
			jamPlayer.Open();
			Send(new UiMessage
			{
				Type = "shown",
				Name = "jam",
				Ms = Startup.Now
			});
		}
		catch (Exception e)
		{
			Log.Error("ui: jam player", e);
		}
	}

	private MiniWindow Mini()
	{
		if (mini != null)
		{
			return mini;
		}
		mini = new MiniWindow();
		Startup.Mark("window");
		return mini;
	}

	public void TourEnded(bool music)
	{
		mini?.Hide();
		MeloraSettings settings = State.Settings;
		if (settings == null || !settings.LockScreen || State.Licence?.Status == "trialOver")
		{
			Log.Info("ui: tour ended, no lock invite (Melora Lock off or the free days over)");
			return;
		}
		try
		{
			if ((object)invite == null)
			{
				invite = new LockInviteWindow();
			}
			invite.Show(trayAnchor, music, MiniShell.UsableShortcut("lock", settings.meloraLockHotkey));
			int[] array = trayAnchor;
			Log.Info("ui: lock invite by " + ((array != null) ? string.Join(',', array) : "the screen's corner"));
		}
		catch (Exception e)
		{
			Log.Error("ui: lock invite", e);
		}
	}

	public void WindowClosed()
	{
		TrimSoon();
		if (!AnyWindowShown && idle != null)
		{
			idle.Stop();
			PerformanceBudget performanceBudget = Performance.For(State.Settings);
			idle.Interval = (prestarted ? performanceBudget.UiPrestartExit : performanceBudget.UiIdleExit);
			idle.Start();
		}
	}

	private void TrimSoon()
	{
		if (trim == null)
		{
			trim = DispatcherQueue.GetForCurrentThread().CreateTimer();
			trim.Interval = TrimAfter;
			trim.IsRepeating = false;
			trim.Tick += delegate
			{
				Trim();
			};
		}
		trimFrom = ShownCount;
		trim.Interval = Performance.For(State.Settings).UiTrimAfter;
		trim.Stop();
		trim.Start();
	}

	private async Task Trim()
	{
		int open = ShownCount;
		UiTrim uiTrim = UiTrims.For(trimFrom, open);
		if (uiTrim == UiTrim.Skip || trimming || quitting)
		{
			return;
		}
		trimming = true;
		try
		{
			long before = PrivateMegabytes();
			await TrimMemory(() => ShownCount <= open && !quitting, uiTrim == UiTrim.Full);
			Log.Info($"ui: memory given back{((open > 0) ? $" with {open} window(s) open" : "")}: private {before} → {PrivateMegabytes()} MB");
		}
		catch (Exception ex)
		{
			Log.Warn("ui: memory not trimmed (" + ex.Message + ")");
		}
		finally
		{
			trimming = false;
		}
	}

	private static long PrivateMegabytes()
	{
		using Process process = Process.GetCurrentProcess();
		return process.PrivateMemorySize64 / 1048576;
	}

	internal static async Task TrimMemory(Func<bool> stillClosed, bool workingSet = true)
	{
		GC.Collect();
		GC.WaitForPendingFinalizers();
		GC.Collect();
		await XamlFrames(5, TimeSpan.FromSeconds(1L));
		if (!stillClosed())
		{
			return;
		}
		GCSettings.LargeObjectHeapCompactionMode = GCLargeObjectHeapCompactionMode.CompactOnce;
		GC.Collect(2, GCCollectionMode.Aggressive, blocking: true, compacting: true);
		if (!workingSet)
		{
			return;
		}
		using Process process = Process.GetCurrentProcess();
		if (!SetProcessWorkingSetSize(process.Handle, -1, -1))
		{
			Log.Warn($"ui: memory not trimmed ({Marshal.GetLastWin32Error()})");
		}
	}

	private static async Task XamlFrames(int count, TimeSpan most)
	{
		TaskCompletionSource enough = new TaskCompletionSource();
		int seen = 0;
		try
		{
			CompositionTarget.Rendering += Frame;
		}
		catch (Exception ex)
		{
			Log.Warn("ui: no frames to let go of memory (" + ex.Message + ")");
			return;
		}
		try
		{
			await Task.WhenAny(enough.Task, Task.Delay(most));
		}
		finally
		{
			CompositionTarget.Rendering -= Frame;
		}
		void Frame(object? sender, object e)
		{
			if (++seen >= count)
			{
				enough.TrySetResult();
			}
		}
	}

	[DllImport("kernel32.dll", SetLastError = true)]
	private static extern bool SetProcessWorkingSetSize(nint process, nint min, nint max);

}
