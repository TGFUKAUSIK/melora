using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Melora.Diagnostics;
using Melora.Glow;
using Melora.Platform;
using Melora.Platform.Taskbar;
using Melora.Taskbar;
using Windows.System;
using Windows.UI;

namespace Melora.App;

public sealed class TaskbarController : IDisposable
{
	private sealed class ShellWindow : NativeWindow
	{
		private static readonly uint TaskbarCreated = Native.RegisterWindowMessage("TaskbarCreated");

		private readonly TaskbarController owner;

		public ShellWindow(TaskbarController owner)
		{
			this.owner = owner;
			Create("Melora.Taskbar", 0u, 0u, 0, 0, 0, 0, "Melora taskbar");
		}

		protected override nint? OnMessage(uint msg, nint wParam, nint lParam)
		{
			if (msg == TaskbarCreated)
			{
				owner.Changed(explorerBack: true);
				return 0;
			}
			if (msg <= 126)
			{
				if (msg != 21)
				{
					if (msg != 26)
					{
						if (msg != 126)
						{
							goto IL_0083;
						}
					}
					else if (wParam != 20)
					{
						goto IL_006c;
					}
				}
				owner.Changed(explorerBack: false, backdrop: true);
				return null;
			}
			if (msg == 736 || msg == 794 || msg == 800)
			{
				goto IL_006c;
			}
			goto IL_0083;
			IL_0083:
			return null;
			IL_006c:
			owner.Changed(explorerBack: false);
			return null;
		}
	}

	public const string FuseKey = "taskbarFuse";

	public const string CantChangeKey = "taskbarCantChange";

	public Action<bool>? CantChange;

	private Action<bool?>? trayThemeChanged;

	private bool? trayTheme;

	private bool xamlWorks = true;

	private readonly DispatcherQueue queue;

	private readonly Action fuseTripped;

	private readonly TaskbarFuse fuse = new TaskbarFuse();

	private readonly TaskbarScan scan = new TaskbarScan();

	private readonly ShellWindow window;

	private readonly DispatcherQueueTimer settle;

	private readonly DispatcherQueueTimer frames;

	private readonly DispatcherQueueTimer reload;

	private readonly int build = Environment.OSVersion.Version.Build;

	private TaskbarSettings settings;

	private ITaskbarEngine? engine;

	private TaskbarSnapshot? snapshot;

	private Process? explorer;

	private IReadOnlyList<string> conflicts = Array.Empty<string>();

	private uint? cover;

	private uint coverFrom;

	private long easeStart = -1L;

	private double beat;

	private double? sceneLuma;

	private double? wallpaperLuma;

	private int wallpaperReads;

	private bool allowed;

	private double lastBeat = -1.0;

	public Action<bool?>? TrayTheme
	{
		get
		{
			return trayThemeChanged;
		}
		set
		{
			trayThemeChanged = value;
			value?.Invoke(trayTheme);
		}
	}

	private double? Behind => sceneLuma ?? wallpaperLuma;

	// The XAML part (Melora.TaskbarXaml.dll) is what lets Windows 11's taskbar be
	// restyled deeply (hide-line, tray theme). It is not present in every install,
	// and when it is missing the accent engine still tints the taskbar window on
	// Windows 11 - verified on build 26300 - so fall back to it instead of leaving
	// the options dead. Only the XAML-only touches drop out in that case.
	public TaskbarEngine Engine => EffectiveEngine(build);

	private static TaskbarEngine EffectiveEngine(int build)
	{
		TaskbarEngine preferred = TaskbarSupport.EngineFor(build);
		if (preferred == TaskbarEngine.Xaml && !XamlTaskbar.DllPresent)
		{
			return (build >= TaskbarSupport.AccentMinBuild) ? TaskbarEngine.Accent : TaskbarEngine.None;
		}
		return preferred;
	}

	public bool WantsBeat
	{
		get
		{
			if (engine != null)
			{
				return UsesMode(TaskbarMode.Beat);
			}
			return false;
		}
	}

	private void TellTrayTheme(bool? dark)
	{
		if (dark != trayTheme)
		{
			trayTheme = dark;
			TrayTheme?.Invoke(dark);
		}
	}

	public void SetScene(double? luma)
	{
		if (luma != sceneLuma)
		{
			sceneLuma = luma;
			Apply();
		}
	}

	private void ReadWallpaper()
	{
		if (!(engine is XamlTaskbar))
		{
			return;
		}
		int read = ++wallpaperReads;
		MonitorInfo main = Monitors.Primary();
		Guard.RunAsync("taskbar: the wallpaper's shade", async delegate
		{
			double? num = await TaskbarWallpaper.LumaUnderBarAsync(main);
			if (read == wallpaperReads && engine is XamlTaskbar)
			{
				if (num != wallpaperLuma)
				{
					object obj;
					if (num.HasValue)
					{
						double valueOrDefault = num.GetValueOrDefault();
						obj = ((valueOrDefault < 0.5) ? "dark" : "light") + $" ({valueOrDefault:F2})";
					}
					else
					{
						obj = "unknown";
					}
					Log.Info("taskbar: the wallpaper under the bar is " + (string?)obj);
				}
				wallpaperLuma = num;
				Apply();
			}
		});
	}

	public TaskbarController(DispatcherQueue queue, TaskbarSettings settings, Action fuseTripped, bool allowed = true)
	{
		this.queue = queue;
		this.settings = settings;
		this.fuseTripped = fuseTripped;
		this.allowed = allowed;
		settle = OneShot(TimeSpan.FromMilliseconds(30L), delegate
		{
			snapshot = null;
			Apply();
		});
		reload = OneShot(TimeSpan.FromSeconds(2L), ExplorerBack);
		frames = queue.CreateTimer();
		frames.Interval = TimeSpan.FromMilliseconds(33L);
		frames.IsRepeating = true;
		frames.Tick += delegate
		{
			Guard.Run("taskbar: frame", Frame);
		};
		scan.Changed += Soon;
		window = new ShellWindow(this);
		Log.Info($"taskbar: Windows build {build}, engine {Engine}{((TaskbarSupport.EngineFor(build) == TaskbarEngine.Xaml && !XamlTaskbar.DllPresent) ? " (Melora.TaskbarXaml.dll missing, accent fallback)" : "")}");
		if (Engine == TaskbarEngine.Xaml)
		{
			Task.Run(() => XamlTaskbar.CleanCopies());
		}
		Update(settings, null);
	}

	private DispatcherQueueTimer OneShot(TimeSpan after, Action action)
	{
		DispatcherQueueTimer t = queue.CreateTimer();
		t.Interval = after;
		t.IsRepeating = false;
		t.Tick += delegate
		{
			t.Stop();
			Guard.Run("taskbar timer", action);
		};
		return t;
	}

	public void Update(TaskbarSettings next, Dictionary<string, JsonElement>? other)
	{
		bool flag = next.Enabled && !settings.Enabled;
		settings = next;
		if (flag)
		{
			fuse.Reset();
			other?.Remove("taskbarFuse");
		}
		bool flag2 = allowed && next.Enabled && Engine != TaskbarEngine.None;
		if (flag2 && (engine == null || flag))
		{
			conflicts = TaskbarConflicts.Find();
			if (conflicts.Count > 0)
			{
				Log.Info("taskbar: found " + string.Join(", ", conflicts) + (next.AllowWithMods ? " — on anyway, as allowed" : " — not turning on"));
			}
		}
		if (flag2 && conflicts.Count > 0 && !next.AllowWithMods)
		{
			flag2 = false;
		}
		if (!flag2)
		{
			Stop();
			return;
		}
		if (engine == null)
		{
			Start();
		}
		scan.Watch(on: true, next.VisibleWindow.Enabled || next.MaximisedWindow.Enabled);
		snapshot = null;
		Apply();
	}

	public void SetAllowed(bool now)
	{
		if (now != allowed)
		{
			allowed = now;
			Log.Info("taskbar: " + (now ? "allowed again (a code is in)" : "stops: the free days are over"));
			Update(settings, null);
		}
	}

	private void Start()
	{
		try
		{
			ITaskbarEngine taskbarEngine2;
			if (Engine != TaskbarEngine.Xaml)
			{
				ITaskbarEngine taskbarEngine = new AccentTaskbar();
				taskbarEngine2 = taskbarEngine;
			}
			else
			{
				ITaskbarEngine taskbarEngine = new XamlTaskbar();
				taskbarEngine2 = taskbarEngine;
			}
			engine = taskbarEngine2;
			Log.Info($"taskbar: on ({Engine})");
			WatchExplorer();
			if (engine is XamlTaskbar)
			{
				Load();
			}
			ReadWallpaper();
		}
		catch (Exception e)
		{
			Log.Error("taskbar: start", e);
			engine = null;
		}
	}

	private void Stop()
	{
		scan.Watch(on: false, moves: false);
		frames.Stop();
		settle.Stop();
		reload.Stop();
		TellTrayTheme(null);
		wallpaperLuma = null;
		wallpaperReads++;
		if (engine != null)
		{
			try
			{
				engine.Dispose();
			}
			catch (Exception e)
			{
				Log.Error("taskbar: restore", e);
			}
			engine = null;
			explorer?.Dispose();
			explorer = null;
			Log.Info("taskbar: off, Windows' own look back");
		}
	}

	private async Task Load(int attempt = 0)
	{
		ITaskbarEngine taskbarEngine = engine;
		XamlTaskbar xaml = taskbarEngine as XamlTaskbar;
		if (xaml == null)
		{
			return;
		}
		int pid = TaskbarScan.ExplorerPid();
		if (pid == 0)
		{
			return;
		}
		int hr = await xaml.LoadInto(pid);
		if (hr < 0)
		{
			Log.Warn($"taskbar: the XAML part couldn't be loaded into explorer (0x{hr:X8})");
		}
		Apply();
		OneShot(TimeSpan.FromSeconds(5L), delegate
		{
			if (engine is XamlTaskbar xamlTaskbar && xamlTaskbar == xaml)
			{
				Log.Info($"taskbar: XAML part status {xamlTaskbar.Status}, {xamlTaskbar.FoundCount} background part(s) found");
				if (xamlTaskbar.FoundCount == 0 && attempt < 5 && TaskbarScan.ExplorerPid() == pid)
				{
					Load(attempt + 1);
				}
				else
				{
					xamlWorks = hr >= 0 && xamlTaskbar.FoundCount != 0;
					CantChange?.Invoke(!xamlWorks);
					Apply();
				}
			}
		}).Start();
	}

	public void SetCover(Color? average)
	{
		uint? obj;
		if (average.HasValue)
		{
			Color valueOrDefault = average.GetValueOrDefault();
			obj = TaskbarColor.From(byte.MaxValue, valueOrDefault.R, valueOrDefault.G, valueOrDefault.B);
		}
		else
		{
			obj = null;
		}
		uint? num = obj;
		if (num != cover)
		{
			coverFrom = CoverNow() ?? num.GetValueOrDefault();
			cover = num;
			easeStart = ((cover.HasValue && UsesMode(TaskbarMode.Album)) ? Environment.TickCount64 : (-1));
			if (easeStart >= 0 && !frames.IsRunning)
			{
				frames.Start();
			}
			Apply();
		}
	}

	public void FeedBeat(double level)
	{
		beat = (double.IsFinite(level) ? Math.Clamp(level, 0.0, 1.0) : 0.0);
		if (engine != null && UsesMode(TaskbarMode.Beat) && !frames.IsRunning)
		{
			frames.Start();
		}
	}

	private void Frame()
	{
		bool flag = easeStart >= 0 && (double)(Environment.TickCount64 - easeStart) < TaskbarLooks.AlbumEase.TotalMilliseconds;
		if (easeStart >= 0 && !flag)
		{
			easeStart = -1L;
		}
		if (UsesMode(TaskbarMode.Beat))
		{
			beat = Math.Clamp(BeatSignal.LevelNow, 0.0, 1.0);
		}
		bool flag2 = UsesMode(TaskbarMode.Beat) && Math.Abs(beat - lastBeat) > 0.004;
		if (!flag && !flag2)
		{
			frames.Stop();
			Apply();
		}
		else
		{
			lastBeat = beat;
			Apply();
		}
	}

	private uint? CoverNow()
	{
		uint? num = cover;
		if (num.HasValue)
		{
			uint valueOrDefault = num.GetValueOrDefault();
			if (easeStart < 0)
			{
				return valueOrDefault;
			}
			double t = (double)(Environment.TickCount64 - easeStart) / TaskbarLooks.AlbumEase.TotalMilliseconds;
			return TaskbarLooks.Mix(coverFrom, valueOrDefault, TaskbarLooks.EaseInOut(t));
		}
		return null;
	}

	private bool UsesMode(TaskbarMode mode)
	{
		if (TaskbarModes.Parse(settings.Mode) == mode)
		{
			return true;
		}
		return settings.States.Any<(TaskbarState, TaskbarLookSetting)>(((TaskbarState State, TaskbarLookSetting Look) s) => s.Look.Enabled && TaskbarModes.Parse(s.Look.Mode) == mode);
	}

	private void Soon()
	{
		if (engine != null && !settle.IsRunning)
		{
			settle.Start();
		}
	}

	private void Apply()
	{
		if (engine == null)
		{
			return;
		}
		try
		{
			if (snapshot == null)
			{
				snapshot = scan.Look();
			}
			uint? num = CoverNow();
			List<(TaskbarBar, TaskbarAppearance)> list = new List<(TaskbarBar, TaskbarAppearance)>();
			TaskbarAppearance? taskbarAppearance = null;
			foreach (TaskbarBar bar in snapshot.Bars)
			{
				TaskbarScene scene = ((engine is XamlTaskbar) ? snapshot.PrimaryScene() : snapshot.SceneFor(bar));
				(TaskbarState State, TaskbarMode Mode, uint Argb) tuple = TaskbarLooks.Pick(settings, scene);
				TaskbarMode item = tuple.Mode;
				uint item2 = tuple.Argb;
				list.Add((bar, TaskbarLooks.Resolve(item, item2, num, beat)));
				if (bar.Primary)
				{
					taskbarAppearance = TaskbarLooks.Resolve(item, item2, num, 0.0);
				}
			}
			bool? obj;
			if (taskbarAppearance.HasValue)
			{
				TaskbarAppearance valueOrDefault = taskbarAppearance.GetValueOrDefault();
				obj = TaskbarLooks.DarkFor(valueOrDefault, Behind);
			}
			else
			{
				obj = null;
			}
			bool? flag = obj;
			engine.Apply(list, settings.HideLine && Engine == TaskbarEngine.Xaml, flag);
			TellTrayTheme((engine is XamlTaskbar && xamlWorks) ? flag : ((bool?)null));
		}
		catch (Exception e)
		{
			Log.Error("taskbar: apply", e);
		}
	}

	private void WatchExplorer()
	{
		int num = TaskbarScan.ExplorerPid();
		if (num == 0)
		{
			return;
		}
		Process? process = explorer;
		if (process != null && process.Id == num)
		{
			return;
		}
		explorer?.Dispose();
		try
		{
			Process p = Process.GetProcessById(num);
			p.EnableRaisingEvents = true;
			p.Exited += delegate
			{
				queue.TryEnqueue(delegate
				{
					Guard.Run("taskbar: explorer ended", delegate
					{
						ExplorerExited(p);
					});
				});
			};
			explorer = p;
		}
		catch (Exception ex)
		{
			Log.Warn("taskbar: can't watch explorer: " + ex.Message);
		}
	}

	private void ExplorerExited(Process p)
	{
		int num = 0;
		try
		{
			num = p.ExitCode;
		}
		catch (InvalidOperationException)
		{
		}
		bool flag = engine?.Applied ?? false;
		Log.Info($"taskbar: explorer ended (0x{num:X8}){(flag ? " with Melora's look on" : "")}");
		if (fuse.ExplorerExited(num, flag))
		{
			Log.Warn($"taskbar: explorer crashed {2} times with Melora's look on — turning the taskbar off");
			settings.Enabled = false;
			Stop();
			fuseTripped();
		}
	}

	private void ExplorerBack()
	{
		if (engine != null)
		{
			WatchExplorer();
			snapshot = null;
			if (engine is XamlTaskbar)
			{
				Load();
			}
			else
			{
				Apply();
			}
		}
	}

	private void Changed(bool explorerBack, bool backdrop = false)
	{
		if (engine != null)
		{
			if (explorerBack)
			{
				reload.Stop();
				reload.Start();
			}
			if (backdrop)
			{
				ReadWallpaper();
			}
			Soon();
		}
	}

	public void Dispose()
	{
		Stop();
		scan.Dispose();
		window.Dispose();
	}
}
