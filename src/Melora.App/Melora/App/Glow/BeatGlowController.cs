using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Threading;
using Melora.Desktop;
using Melora.Diagnostics;
using Melora.Glow;
using Melora.Island;
using Melora.Live;
using Melora.Lock;
using Melora.Platform;
using Melora.Platform.Audio;
using Melora.Rendering;
using Melora.Rendering.Glow;
using Melora.Settings;
using Windows.System;
using Windows.UI.Composition;
using Windows.UI.Composition.Desktop;

namespace Melora.App.Glow;

internal sealed class BeatGlowController : IDisposable, ILockBeatGlow
{
	private sealed class GlowScreen
	{
		public required GlowWindow Window;

		public required ContainerVisual Root;

		public required DesktopWindowTarget Target;

		public required SpriteVisual Sprite;

		public volatile GlowSurface? Surface;

		public required MonitorInfo Monitor;

		public volatile bool Retired;

		public volatile Func<IslandBody?>? Island;

		public volatile nint IslandWindow;

		public GlowNotch Notch;

		public GlowNotch Shown;

		public double Scale = 1.0;
	}

	private sealed class FramePacer : IDisposable
	{
		private readonly nint timer = CreateWaitableTimerExW(0, null, 2u, 2031619u);

		public void Sleep(double seconds)
		{
			if (timer != 0)
			{
				long due = -(long)(seconds * 10000000.0);
				if (SetWaitableTimer(timer, ref due, 0, 0, 0, resume: false))
				{
					WaitForSingleObject(timer, 1000u);
					return;
				}
			}
			Thread.Sleep(Math.Max(1, (int)Math.Round(seconds * 1000.0)));
		}

		public void Dispose()
		{
			if (timer != 0)
			{
				CloseHandle(timer);
			}
		}

		[DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
		private static extern nint CreateWaitableTimerExW(nint attributes, string? name, uint flags, uint access);

		[DllImport("kernel32.dll")]
		private static extern bool SetWaitableTimer(nint timer, ref long due, int period, nint routine, nint arg, bool resume);

		[DllImport("kernel32.dll")]
		private static extern uint WaitForSingleObject(nint handle, uint ms);

		[DllImport("kernel32.dll")]
		private static extern bool CloseHandle(nint handle);
	}

	private readonly Compositor compositor;

	private readonly DispatcherQueue queue;

	private readonly Func<string, nint> islandOn;

	private readonly Func<IReadOnlyList<string>> islandMonitors;

	private readonly Func<string, Func<IslandBody?>?> islandBody;

	private GlowDevice? device;

	private readonly BeatListener listener = new BeatListener();

	private volatile GlowScreen[] screens = Array.Empty<GlowScreen>();

	private readonly System.Threading.Lock presenting = new System.Threading.Lock();

	private readonly DispatcherQueueTimer hideLater;

	private readonly DispatcherQueueTimer previewEnd;

	private readonly DispatcherQueueTimer rebuildLater;

	private volatile bool shown;

	private volatile bool overLock;

	private volatile MeloraSettings settings = new MeloraSettings();

	private Rgb first = GlowColors.Fallback;

	private Rgb second = GlowColors.Neighbour(GlowColors.Fallback);

	private readonly AutoResetEvent wake = new AutoResetEvent(initialState: false);

	private readonly AutoResetEvent deviceLost = new AutoResetEvent(initialState: false);

	private readonly WaitHandle[] sleepOn;

	private readonly System.Threading.Lock gate = new System.Threading.Lock();

	private readonly List<double> beats = new List<double>();

	private Thread? frames;

	private volatile bool quitting;

	private volatile bool lost;

	private bool fused;

	private int rebuildFailures;

	private long rebuiltAt = -4611686018427387904L;

	private bool active;

	private bool listening;

	private volatile bool previewing;

	private string? aumid;

	private string? app;

	private Rgb? average;

	private bool playing;

	private bool allowed;

	private IReadOnlyList<nint> lockWindows = Array.Empty<nint>();

	private bool away;

	public LiveLevels Levels => listener.Levels;

	public bool Deaf { get; private set; }

	public event Action? DeafChanged;

	public BeatGlowController(Compositor compositor, DispatcherQueue queue, Func<string, nint> islandOn, Func<IReadOnlyList<string>> islandMonitors, Func<string, Func<IslandBody?>?> islandBody)
	{
		BeatGlowController beatGlowController = this;
		this.compositor = compositor;
		this.queue = queue;
		this.islandOn = islandOn;
		this.islandMonitors = islandMonitors;
		this.islandBody = islandBody;
		sleepOn = new WaitHandle[2] { wake, deviceLost };
		IslandVisual.BodyMoved += IslandMoved;
		IslandWindow.Raised += IslandRaised;
		listener.Beat += delegate(double strength)
		{
			BeatSignal.Raise(strength, BeatSignal.Now);
			if (beatGlowController.shown && !beatGlowController.previewing)
			{
				using (beatGlowController.gate.EnterScope())
				{
					beatGlowController.beats.Add(strength);
				}
				beatGlowController.wake.Set();
			}
		};
		listener.DeafChanged += delegate(bool deaf)
		{
			queue.TryEnqueue(delegate
			{
				Safely("deaf", delegate
				{
					beatGlowController.Deaf = deaf;
					beatGlowController.DeafChanged?.Invoke();
				});
			});
		};
		BeatSignal.WantsChanged += delegate
		{
			queue.TryEnqueue(delegate
			{
				Safely("listening", beatGlowController.Listen);
			});
		};
		hideLater = queue.CreateTimer();
		hideLater.IsRepeating = false;
		hideLater.Interval = TimeSpan.FromSeconds(0.45);
		hideLater.Tick += delegate
		{
			beatGlowController.hideLater.Stop();
			Safely("hiding", delegate
			{
				if (!beatGlowController.shown)
				{
					beatGlowController.Park();
				}
			});
		};
		previewEnd = queue.CreateTimer();
		previewEnd.IsRepeating = false;
		previewEnd.Interval = TimeSpan.FromSeconds(2.2);
		previewEnd.Tick += delegate
		{
			beatGlowController.previewEnd.Stop();
			beatGlowController.previewing = false;
			Safely("preview", beatGlowController.Apply);
		};
		rebuildLater = queue.CreateTimer();
		rebuildLater.IsRepeating = false;
		rebuildLater.Interval = TimeSpan.FromSeconds(1L);
		rebuildLater.Tick += delegate
		{
			beatGlowController.rebuildLater.Stop();
			Safely("rebuilding", beatGlowController.Rebuild);
		};
	}

	private static void Safely(string what, Action action)
	{
		Guard.Run("beat glow: " + what, action);
	}

	public void Update(MeloraSettings s, bool isPlaying, bool licenceAllowed, string? sessionId, string? player)
	{
		Safely("update", delegate
		{
			Apply(s, isPlaying, licenceAllowed, sessionId, player);
		});
	}

	private void Apply(MeloraSettings s, bool isPlaying, bool licenceAllowed, string? sessionId, string? player)
	{
		settings = s;
		playing = isPlaying;
		allowed = licenceAllowed;
		if (sessionId != aumid || player != app)
		{
			aumid = sessionId;
			app = player;
			if (listening)
			{
				listener.Stop();
				listening = false;
			}
		}
		Colours();
		Apply();
	}

	public void SetArtwork(Artwork? art)
	{
		Safely("artwork", delegate
		{
			average = ((art == null) ? ((Rgb?)null) : new Rgb?(new Rgb((double)(int)art.Average.R / 255.0, (double)(int)art.Average.G / 255.0, (double)(int)art.Average.B / 255.0)));
			Colours();
		});
	}

	private void Colours()
	{
		var (rgb, rgb2) = GlowColors.Pick(settings.GlowOwnColors, settings.GlowFirst, settings.GlowSecond, average);
		using (gate.EnterScope())
		{
			first = rgb;
			second = rgb2;
		}
		wake.Set();
	}

	public void Preview()
	{
		Safely("preview", delegate
		{
			previewing = true;
			previewEnd.Stop();
			previewEnd.Start();
			Apply();
			foreach (var item2 in new double[3] { 1.0, 0.55, 0.85 }.Index())
			{
				int item = item2.Index;
				double strength = item2.Item;
				DispatcherQueueTimer t = queue.CreateTimer();
				t.IsRepeating = false;
				t.Interval = TimeSpan.FromSeconds(0.12 + (double)item * 0.5);
				t.Tick += delegate
				{
					t.Stop();
					Safely("preview beat", delegate
					{
						using (gate.EnterScope())
						{
							beats.Add(strength);
						}
						wake.Set();
					});
				};
				t.Start();
			}
		});
	}

	public void MeloraLock(IReadOnlyList<nint> windows)
	{
		Safely("Melora Lock", delegate
		{
			lockWindows = windows;
			overLock = windows.Count > 0;
			Apply();
			wake.Set();
			if (active)
			{
				GlowScreen[] array = screens;
				foreach (GlowScreen glowScreen in array)
				{
					nint num = ((windows.Count > 0) ? 0 : islandOn(glowScreen.Monitor.Device));
					Native.SetWindowPos(glowScreen.Window.Handle, (num != 0) ? num : Native.HWND_TOPMOST, 0, 0, 0, 0, 19u);
				}
			}
		});
	}

	private void IslandMoved()
	{
		if (shown)
		{
			wake.Set();
		}
	}

	public void Away(bool on)
	{
		Safely("away", delegate
		{
			if (away != on)
			{
				away = on;
				Apply();
			}
		});
	}

	private void Apply()
	{
		bool flag = !fused && !away && ((settings.BeatGlow && playing && allowed && (lockWindows.Count == 0 || settings.GlowOnLock)) || previewing);
		if (flag != active)
		{
			active = flag;
			if (flag)
			{
				Show();
			}
			else
			{
				Hide();
			}
		}
		Listen();
	}

	private void Listen()
	{
		bool flag = playing && ((active && settings.BeatGlow && GlowStyles.ParseMotion(settings.GlowMotion) == GlowMotion.Music) || BeatSignal.Wanted);
		if (flag != listening)
		{
			listening = flag;
			if (flag)
			{
				listener.Start(aumid, app);
			}
			else
			{
				listener.Stop();
			}
		}
	}

	private IReadOnlyList<MonitorInfo> Wanted()
	{
		return Monitors.Resolve(settings.GlowMonitor, islandMonitors());
	}

	private void Show()
	{
		try
		{
			hideLater.Stop();
			Arrange(Wanted());
			GlowScreen[] array = screens;
			foreach (GlowScreen obj in array)
			{
				MonitorInfo monitor = obj.Monitor;
				nint num = ((lockWindows.Count > 0) ? 0 : islandOn(monitor.Device));
				Native.SetWindowPos(obj.Window.Handle, (num != 0) ? num : Native.HWND_TOPMOST, monitor.Bounds.Left, monitor.Bounds.Top, monitor.Bounds.Width, monitor.Bounds.Height, 80u);
				obj.Root.StopAnimation("Opacity");
				obj.Root.Opacity = 1f;
			}
			using (gate.EnterScope())
			{
				beats.Clear();
			}
			shown = true;
			if (frames == null)
			{
				frames = new Thread(FrameLoop)
				{
					IsBackground = true,
					Name = "Melora glow frames"
				};
				frames.Start();
			}
			wake.Set();
		}
		catch (Exception e)
		{
			Log.Error("beat glow: showing", e);
		}
	}

	private void Arrange(IReadOnlyList<MonitorInfo> want)
	{
		bool flag = settings.Island && settings.IslandShape != "floating";
		IReadOnlyList<string> source = islandMonitors();
		GlowDevice glowDevice = device;
		if (glowDevice != null && glowDevice.Removed)
		{
			Log.Warn("beat glow: the graphics device was lost while the glow was hidden; making it again");
			DropSurfaces();
		}
		List<GlowScreen> kept = new List<GlowScreen>();
		foreach (MonitorInfo m in want)
		{
			try
			{
				GlowScreen glowScreen = screens.FirstOrDefault((GlowScreen x) => Same(x.Monitor.Device, m.Device) && !kept.Contains(x)) ?? Make(m);
				kept.Add(glowScreen);
				bool flag2 = flag && source.Any((string d) => Same(d, m.Device));
				glowScreen.Island = (flag2 ? islandBody(m.Device) : null);
				glowScreen.IslandWindow = (flag2 ? islandOn(m.Device) : 0);
				glowScreen.Scale = m.Scale;
				bool flag3 = glowScreen.Monitor.Bounds.Width != m.Bounds.Width || glowScreen.Monitor.Bounds.Height != m.Bounds.Height;
				glowScreen.Monitor = m;
				if (glowScreen.Surface == null)
				{
					Resurface(glowScreen);
				}
				else if (flag3)
				{
					using (presenting.EnterScope())
					{
						glowScreen.Surface.Resize(m.Bounds.Width, m.Bounds.Height);
					}
				}
			}
			catch (Exception e)
			{
				Log.Error("beat glow: on " + m.Device, e);
			}
		}
		List<GlowScreen> list = screens.Where((GlowScreen x) => !kept.Contains(x)).ToList();
		screens = kept.ToArray();
		foreach (GlowScreen item in list)
		{
			Retire(item);
		}
	}

	private void Resurface(GlowScreen sc)
	{
		using (presenting.EnterScope())
		{
			if (device == null)
			{
				device = new GlowDevice(deviceLost);
			}
			sc.Surface = new GlowSurface(compositor, device, sc.Monitor.Bounds.Width, sc.Monitor.Bounds.Height);
			sc.Sprite.Brush = sc.Surface.Brush;
		}
	}

	private static bool Same(string a, string b)
	{
		return string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
	}

	private GlowScreen Make(MonitorInfo m)
	{
		GlowWindow glowWindow = new GlowWindow();
		ContainerVisual containerVisual = null;
		DesktopWindowTarget desktopWindowTarget = null;
		SpriteVisual spriteVisual = null;
		try
		{
			containerVisual = compositor.CreateContainerVisual();
			desktopWindowTarget = CompositionHost.Attach(compositor, glowWindow.Handle, containerVisual);
			spriteVisual = compositor.CreateSpriteVisual();
			GlowScreen glowScreen = new GlowScreen
			{
				Window = glowWindow,
				Root = containerVisual,
				Target = desktopWindowTarget,
				Sprite = spriteVisual,
				Monitor = m
			};
			Resurface(glowScreen);
			spriteVisual.RelativeSizeAdjustment = Vector2.One;
			containerVisual.RelativeSizeAdjustment = Vector2.One;
			containerVisual.Children.InsertAtTop(spriteVisual);
			Log.Info($"beat glow: on {m.Device} ({m.Bounds.Width}x{m.Bounds.Height})");
			return glowScreen;
		}
		catch
		{
			try
			{
				spriteVisual?.Dispose();
				containerVisual?.Dispose();
				desktopWindowTarget?.Dispose();
			}
			catch (Exception)
			{
			}
			glowWindow.Dispose();
			throw;
		}
	}

	private void Retire(GlowScreen sc)
	{
		using (presenting.EnterScope())
		{
			sc.Retired = true;
			GlowSurface surface = sc.Surface;
			sc.Surface = null;
			try
			{
				surface?.Dispose();
			}
			catch (Exception)
			{
			}
		}
		try
		{
			sc.Sprite.Brush = null;
			sc.Sprite.Dispose();
			sc.Root.Dispose();
			sc.Target.Dispose();
		}
		catch (Exception ex2)
		{
			Log.Warn("beat glow: letting go of " + sc.Monitor.Device + "'s visuals: " + ex2.Message);
		}
		sc.Window.Dispose();
		Log.Info("beat glow: let go of " + sc.Monitor.Device);
	}

	private void Hide()
	{
		shown = false;
		wake.Set();
		if (screens.Length != 0)
		{
			GlowScreen[] array = screens;
			foreach (GlowScreen obj in array)
			{
				ScalarKeyFrameAnimation scalarKeyFrameAnimation = compositor.CreateScalarKeyFrameAnimation();
				scalarKeyFrameAnimation.InsertKeyFrame(1f, 0f);
				scalarKeyFrameAnimation.Duration = TimeSpan.FromSeconds(0.4);
				obj.Root.StartAnimation("Opacity", scalarKeyFrameAnimation);
			}
			hideLater.Start();
		}
	}

	private void Park()
	{
		GlowScreen[] array = screens;
		for (int i = 0; i < array.Length; i++)
		{
			Native.ShowWindow(array[i].Window.Handle, 0);
		}
	}

	public void DisplayChanged()
	{
		Safely("display change", delegate
		{
			if (active && shown)
			{
				Show();
			}
			else
			{
				IReadOnlyList<MonitorInfo> connected = Monitors.All();
				List<GlowScreen> stale = screens.Where((GlowScreen x) => !connected.Any((MonitorInfo m) => Same(m.Device, x.Monitor.Device) && m.Bounds.Equals(x.Monitor.Bounds))).ToList();
				if (stale.Count != 0)
				{
					screens = screens.Where((GlowScreen x) => !stale.Contains(x)).ToArray();
					foreach (GlowScreen item in stale)
					{
						Retire(item);
					}
				}
			}
		});
	}

	public void Rearrange()
	{
		Safely("rearranging", delegate
		{
			if (active && shown)
			{
				Show();
			}
		});
	}

	private void Rebuild()
	{
		if (quitting || fused)
		{
			return;
		}
		long tickCount = Environment.TickCount64;
		if (device != null && tickCount - rebuiltAt < 10000)
		{
			rebuildFailures++;
		}
		else if (device != null)
		{
			rebuildFailures = 0;
		}
		if (rebuildFailures >= 2)
		{
			Fuse();
			return;
		}
		GlowDevice glowDevice = null;
		try
		{
			glowDevice = new GlowDevice(deviceLost);
			using (presenting.EnterScope())
			{
				GlowScreen[] array = screens;
				foreach (GlowScreen glowScreen in array)
				{
					GlowSurface surface = glowScreen.Surface;
					glowScreen.Surface = new GlowSurface(compositor, glowDevice, glowScreen.Monitor.Bounds.Width, glowScreen.Monitor.Bounds.Height);
					glowScreen.Sprite.Brush = glowScreen.Surface.Brush;
					try
					{
						surface?.Dispose();
					}
					catch (Exception)
					{
					}
				}
				try
				{
					device?.Dispose();
				}
				catch (Exception)
				{
				}
				device = glowDevice;
				glowDevice = null;
			}
			rebuiltAt = tickCount;
			Log.Info("beat glow: the graphics device was made again");
			lost = false;
			wake.Set();
		}
		catch (Exception e)
		{
			Log.Error("beat glow: making the graphics device again", e);
			DropSurfaces();
			try
			{
				glowDevice?.Dispose();
			}
			catch (Exception)
			{
			}
			if (++rebuildFailures >= 2)
			{
				Fuse();
			}
			else
			{
				rebuildLater.Start();
			}
		}
	}

	private void DropSurfaces()
	{
		using (presenting.EnterScope())
		{
			GlowScreen[] array = screens;
			foreach (GlowScreen obj in array)
			{
				GlowSurface surface = obj.Surface;
				obj.Surface = null;
				obj.Sprite.Brush = null;
				try
				{
					surface?.Dispose();
				}
				catch (Exception)
				{
				}
			}
			try
			{
				device?.Dispose();
			}
			catch (Exception)
			{
			}
			device = null;
		}
	}

	private void Fuse()
	{
		Log.Warn("beat glow: the graphics device keeps failing; the glow stays off until Melora starts again");
		fused = true;
		DropSurfaces();
		lost = false;
		wake.Set();
		Apply();
	}

	private void FrameLoop()
	{
		GlowDynamics dynamics = new GlowDynamics();
		Stopwatch clock = Stopwatch.StartNew();
		FramePacer pacer = new FramePacer();
		double stepped;
		double frameStart;
		bool cleared;
		GlowFrame? onScreen;
		GlowScreen[] onScreenOf;
		bool onScreenSettled;
		try
		{
			stepped = 0.0;
			frameStart = 0.0;
			cleared = false;
			onScreen = null;
			onScreenOf = null;
			onScreenSettled = false;
			while (!quitting)
			{
				try
				{
					Frame();
				}
				catch (Exception e)
				{
					Log.Error("beat glow: frame thread", e);
					Thread.Sleep(500);
				}
			}
		}
		finally
		{
			if (pacer != null)
			{
				((IDisposable)pacer).Dispose();
			}
		}
		void Frame()
		{
			MeloraSettings MeloraSettings = settings;
			PerformanceBudget performanceBudget = Performance.For(MeloraSettings);
			double num = performanceBudget.GlowFrameSeconds - (clock.Elapsed.TotalSeconds - frameStart);
			if (num > 0.0005)
			{
				pacer.Sleep(num);
			}
			frameStart = clock.Elapsed.TotalSeconds;
			if (!shown && !cleared)
			{
				ClearAll();
				cleared = true;
				dynamics.Intensity = 0.0;
				onScreen = null;
			}
			GlowStyle glowStyle = GlowStyles.Parse(MeloraSettings.BeatGlowStyle);
			bool flag = !shown || (dynamics.Dark(glowStyle) && GlowStyles.ParseMotion(MeloraSettings.GlowMotion) == GlowMotion.Music);
			using (gate.EnterScope())
			{
				if (beats.Count > 0)
				{
					flag = !shown;
				}
			}
			if (flag)
			{
				if (shown && !cleared)
				{
					ClearAll();
					cleared = true;
					onScreen = null;
				}
				wake.WaitOne();
				stepped = clock.Elapsed.TotalSeconds;
			}
			else
			{
				cleared = false;
				using (gate.EnterScope())
				{
					foreach (double beat in beats)
					{
						dynamics.Beat(beat);
					}
					beats.Clear();
				}
				double totalSeconds = clock.Elapsed.TotalSeconds;
				int num2 = Math.Clamp((int)Math.Round((totalSeconds - stepped) * 60.0), 1, 6);
				stepped = totalSeconds;
				Rgb rgb;
				Rgb rgb2;
				using (gate.EnterScope())
				{
					rgb = first;
					rgb2 = second;
				}
				GlowMotion motion = GlowStyles.ParseMotion(MeloraSettings.GlowMotion);
				GlowFrame frame = default(GlowFrame);
				for (int i = 0; i < num2; i++)
				{
					frame = dynamics.Tick(glowStyle, motion, MeloraSettings.GlowThickness, MeloraSettings.GlowBrightness, rgb, rgb2);
				}
				GlowScreen[] array = screens;
				if (!AnySurface(array))
				{
					wake.WaitOne();
				}
				else
				{
					bool flag2 = dynamics.Settled(motion);
					bool num3 = glowStyle == GlowStyle.Rim && Notches(array);
					GlowFrameStep glowFrameStep = GlowSameFrame.Next(performanceBudget.SkipSameFrames, (array == onScreenOf) ? onScreen : ((GlowFrame?)null), onScreenSettled, in frame, flag2);
					switch ((!num3) ? glowFrameStep : GlowFrameStep.Present)
					{
					case GlowFrameStep.LeaveOut:
						break;
					case GlowFrameStep.Sleep:
						if (SleepSettled())
						{
							Lost("the graphics device was lost while the settled glow slept");
						}
						stepped = clock.Elapsed.TotalSeconds;
						break;
					default:
						try
						{
							GlowScreen[] array2 = array;
							foreach (GlowScreen glowScreen in array2)
							{
								using (presenting.EnterScope())
								{
									if (!glowScreen.Retired)
									{
										GlowSurface surface = glowScreen.Surface;
										if (surface != null)
										{
											surface.Present(frame with
											{
												Rim = frame.Rim.Dipping(in glowScreen.Notch)
											}, glowScreen.Scale);
											glowScreen.Shown = glowScreen.Notch;
										}
									}
								}
							}
							onScreen = frame;
							onScreenOf = array;
							onScreenSettled = flag2;
							break;
						}
						catch (GlowDeviceLostException ex)
						{
							Lost(ex.Message);
							break;
						}
						catch (Exception ex2)
						{
							Log.Warn("beat glow: frame: " + ex2.Message);
							Thread.Sleep(500);
							break;
						}
					}
				}
			}
		}
		void Lost(string why)
		{
			Log.Warn("beat glow: " + why + "; making it again");
			lost = true;
			onScreen = null;
			if (!queue.TryEnqueue(delegate
			{
				Safely("rebuilding", Rebuild);
			}))
			{
				lost = false;
			}
			while (lost && !quitting)
			{
				wake.WaitOne();
			}
			stepped = clock.Elapsed.TotalSeconds;
		}
	}

	private bool SleepSettled()
	{
		bool flag;
		using (presenting.EnterScope())
		{
			flag = device?.Watched ?? false;
		}
		WaitHandle.WaitAny(sleepOn, flag ? (-1) : 5000);
		using (presenting.EnterScope())
		{
			return device?.Removed ?? false;
		}
	}

	private static bool AnySurface(GlowScreen[] on)
	{
		for (int i = 0; i < on.Length; i++)
		{
			if (on[i].Surface != null)
			{
				return true;
			}
		}
		return false;
	}

	private bool Notches(GlowScreen[] on)
	{
		long timestamp = Stopwatch.GetTimestamp();
		bool result = false;
		bool flag = !overLock;
		foreach (GlowScreen glowScreen in on)
		{
			nint islandWindow = glowScreen.IslandWindow;
			GlowNotch notch;
			if (flag && islandWindow != 0)
			{
				IslandBody islandBody = glowScreen.Island?.Invoke();
				if (islandBody != null && islandBody.Classic && GlowWindow.Showing(islandWindow))
				{
					notch = Round(islandBody, timestamp);
					goto IL_0076;
				}
			}
			notch = default(GlowNotch);
			goto IL_0076;
			IL_0076:
			glowScreen.Notch = notch;
			if (!glowScreen.Notch.LooksSame(in glowScreen.Shown))
			{
				result = true;
			}
		}
		return result;
		static GlowNotch Round(IslandBody body, long now)
		{
			var (width, height, flare, corner) = body.At(now);
			return GlowNotch.Island(width, height, flare, corner, body.Top);
		}
	}

	private void ClearAll()
	{
		GlowScreen[] array = screens;
		foreach (GlowScreen glowScreen in array)
		{
			using (presenting.EnterScope())
			{
				if (!glowScreen.Retired)
				{
					try
					{
						glowScreen.Surface?.Clear();
					}
					catch (Exception)
					{
					}
				}
			}
		}
	}

	private void IslandRaised(nint island)
	{
		Safely("island raised", delegate
		{
			if (shown && lockWindows.Count <= 0)
			{
				GlowScreen[] array = screens;
				foreach (GlowScreen glowScreen in array)
				{
					if (islandOn(glowScreen.Monitor.Device) == island)
					{
						Native.SetWindowPos(glowScreen.Window.Handle, island, 0, 0, 0, 0, 19u);
					}
				}
			}
		});
	}

	public void Dispose()
	{
		IslandVisual.BodyMoved -= IslandMoved;
		IslandWindow.Raised -= IslandRaised;
		quitting = true;
		shown = false;
		wake.Set();
		frames?.Join(1000);
		listener.Dispose();
		hideLater.Stop();
		previewEnd.Stop();
		rebuildLater.Stop();
		GlowScreen[] array = screens;
		screens = Array.Empty<GlowScreen>();
		GlowScreen[] array2 = array;
		foreach (GlowScreen sc in array2)
		{
			Retire(sc);
		}
		device?.Dispose();
		device = null;
	}
}
