using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Threading;
using System.Threading.Tasks;
using Melora.Desktop;
using Melora.Diagnostics;
using Melora.Platform;
using Melora.Platform.Desktop;
using Melora.Platform.Input;
using Melora.Platform.Taskbar;
using Melora.Rendering;
using Melora.Rendering.WallpaperFx;
using Melora.Settings;
using Melora.Weather;
using Windows.System;
using Windows.UI.Composition;
using Windows.UI.Composition.Desktop;

namespace Melora.App.Desktop;

internal sealed class WallpaperEffects : IDisposable
{
	private sealed class View(MonitorInfo monitor)
	{
		public FxWindow? Window;

		public DesktopWindowTarget? Target;

		public ContainerVisual? Root;

		public ContainerVisual? WeatherHost;

		public SpriteVisual? Picture;

		public CompositionSurfaceBrush? PictureBrush;

		public string? PictureKey;

		public FxRect PictureFrame;

		public FxRect Aimed;

		public WeatherField? Weather;

		public DesktopLayer Layer;

		public bool OnLayer;

		public bool Running;

		public MonitorInfo Monitor { get; } = monitor;

		public FxRect Bounds { get; } = new FxRect(monitor.Bounds.Left, monitor.Bounds.Top, monitor.Bounds.Width, monitor.Bounds.Height);
	}

	private sealed class LockField(WallpaperEffects fx, ContainerVisual host, Vector2 size) : IDisposable
	{
		private WeatherField? field;

		private bool gone;

		public void Update()
		{
			if (gone)
			{
				return;
			}
			if (fx.Falls)
			{
				if (field == null || field.Precip != fx.Falling)
				{
					field?.Leave();
					field = new WeatherField(fx.g, host, size, fx.Falling);
				}
			}
			else
			{
				field?.Leave();
				field = null;
			}
			field?.Run(fx.live.ScreenSeen);
		}

		public void Dispose()
		{
			if (!gone)
			{
				gone = true;
				field?.Dispose();
				field = null;
				fx.lockFields.Remove(this);
			}
		}
	}

	private sealed class ParallaxPointer : IDisposable
	{
		private readonly PointerPacing pacing = new PointerPacing();

		private readonly object gate = new object();

		private readonly RawMouse.Listener listener;

		private readonly Action moved;

		private volatile bool lowPower;

		public bool On
		{
			set
			{
				lock (gate)
				{
					if (pacing.On == value)
					{
						return;
					}
					pacing.Set(value);
				}
				listener.Sync();
			}
		}

		public bool LowPower
		{
			set
			{
				lowPower = value;
			}
		}

		public ParallaxPointer(Action moved)
		{
			this.moved = moved;
			listener = RawMouse.Shared.Listen(Report, delegate
			{
				lock (gate)
				{
					return pacing.Listening;
				}
			});
		}

		private void Report()
		{
			lock (gate)
			{
				if (!pacing.Report())
				{
					return;
				}
			}
			Look(first: true);
		}

		private void Look(bool first)
		{
			if (!Native.GetCursorPos(out var p))
			{
				lock (gate)
				{
					pacing.EndRest();
				}
				listener.Sync();
				return;
			}
			bool flag;
			bool resting;
			lock (gate)
			{
				flag = (first ? pacing.Looked(p.X, p.Y) : pacing.Rested(p.X, p.Y));
				resting = pacing.Resting;
			}
			if (flag)
			{
				moved();
			}
			if (resting && !listener.After(lowPower ? Parallax.LowPowerRest : Parallax.Rest, delegate
			{
				Look(first: false);
			}))
			{
				lock (gate)
				{
					pacing.Rested(p.X, p.Y);
				}
			}
			listener.Sync();
		}

		public void Dispose()
		{
			listener.Dispose();
		}
	}

	private sealed class CoveredMonitors : IDisposable
	{
		private readonly TaskbarScan scan = new TaskbarScan();

		private readonly DispatcherQueueTimer settle;

		private HashSet<nint> watched = new HashSet<nint>();

		private HashSet<nint> now = new HashSet<nint>();

		public Action? Changed { get; set; }

		public CoveredMonitors(DispatcherQueue queue)
		{
			settle = queue.CreateTimer();
			settle.Interval = TimeSpan.FromMilliseconds(30L);
			settle.IsRepeating = false;
			settle.Tick += delegate
			{
				settle.Stop();
				Guard.Run("wallpaper effects: covered", Look);
			};
			scan.Changed += delegate
			{
				if (watched.Count > 0 && !settle.IsRunning)
				{
					settle.Start();
				}
			};
		}

		public bool Covered(nint monitor)
		{
			return now.Contains(monitor);
		}

		public void Watch(IEnumerable<nint> monitors)
		{
			HashSet<nint> hashSet = monitors.Where((nint m) => m != 0).ToHashSet();
			if (hashSet.SetEquals(watched))
			{
				return;
			}
			bool flag = watched.Count > 0;
			watched = hashSet;
			if (hashSet.Count == 0)
			{
				settle.Stop();
				scan.Watch(on: false, moves: false);
				now = new HashSet<nint>();
				return;
			}
			if (!flag)
			{
				scan.Watch(on: true, moves: true);
			}
			Look();
		}

		private void Look()
		{
			if (watched.Count == 0)
			{
				return;
			}
			HashSet<nint> hashSet = new HashSet<nint>();
			if (!TaskbarScan.DesktopInFront())
			{
				TaskbarSnapshot taskbarSnapshot = scan.Look();
				foreach (nint item in watched)
				{
					if (taskbarSnapshot.Monitors.TryGetValue(item, out (bool, bool) value) && value.Item2)
					{
						hashSet.Add(item);
					}
				}
			}
			if (!hashSet.SetEquals(now))
			{
				now = hashSet;
				Changed?.Invoke();
			}
		}

		public void Dispose()
		{
			settle.Stop();
			scan.Dispose();
		}
	}

	private readonly Graphics g;

	private readonly Compositor c;

	private readonly DispatcherQueue queue;

	private readonly HackFuse fuse;

	private readonly LiveSupport live;

	private readonly List<View> views = new List<View>();

	private readonly CoveredMonitors covered;

	private readonly DispatcherQueueTimer comeBack;

	private readonly DispatcherQueueTimer nextHour;

	private readonly DispatcherQueueTimer demoNext;

	private readonly List<LockField> lockFields = new List<LockField>();

	private readonly Dictionary<string, CompositionDrawingSurface> surfaces = new Dictionary<string, CompositionDrawingSurface>();

	private readonly HashSet<string> decoding = new HashSet<string>();

	private ParallaxPointer? pointer;

	private int pointerQueued;

	private ImplicitAnimationCollection? slide;

	private bool parallaxOn;

	private bool weatherOn;

	private bool spanOn;

	private bool allowed = true;

	private bool underLock;

	private bool unavailable;

	private bool disposed;

	private double amount = 0.5;

	private Forecast? forecast;

	private Precip precip = Precip.Dry;

	private WallpaperLayout? layout;

	private (int X, int Y)? pointerAt;

	private int leaving;

	private int generation;

	private string monitorChoice = "all";

	private FxRect desk;

	private Precip? demo;

	private int demoPart;

	private static readonly TimeSpan ComeBackAfter = TimeSpan.FromSeconds(2L);

	private static readonly TimeSpan DemoPart = TimeSpan.FromSeconds(15L);

	private int explorerTries;

	private const int ExplorerTries = 3;

	public Func<string, bool>? LiveOver { get; set; }

	private bool Falls
	{
		get
		{
			if (allowed)
			{
				if (!(demo != null))
				{
					if (weatherOn)
					{
						return precip.Falling;
					}
					return false;
				}
				return true;
			}
			return false;
		}
	}

	private Precip Falling => demo ?? precip;

	private bool Wanted
	{
		get
		{
			if (!disposed && !unavailable)
			{
				if ((!allowed || !parallaxOn) && !Falls)
				{
					return leaving > 0;
				}
				return true;
			}
			return false;
		}
	}

	public event Action? ParallaxMoved;

	public WallpaperEffects(Graphics g, DispatcherQueue queue, HackFuse fuse, LiveSupport live)
	{
		this.g = g;
		c = g.Compositor;
		this.queue = queue;
		this.fuse = fuse;
		this.live = live;
		covered = new CoveredMonitors(queue)
		{
			Changed = delegate
			{
				Guard.Run("wallpaper effects: covered", UpdateRunning);
			}
		};
		comeBack = queue.CreateTimer();
		comeBack.IsRepeating = false;
		comeBack.Interval = ComeBackAfter;
		comeBack.Tick += delegate
		{
			comeBack.Stop();
			Guard.Run("wallpaper effects: back", Refresh);
		};
		nextHour = queue.CreateTimer();
		nextHour.IsRepeating = false;
		nextHour.Tick += delegate
		{
			nextHour.Stop();
			Guard.Run("wallpaper effects: the next hour", Weigh);
		};
		demoNext = queue.CreateTimer();
		demoNext.IsRepeating = false;
		demoNext.Interval = DemoPart;
		demoNext.Tick += delegate
		{
			demoNext.Stop();
			Guard.Run("wallpaper effects: the weather demo", DemoOn);
		};
	}

	public void Update(MeloraSettings s, bool licenceAllows)
	{
		bool flag = parallaxOn;
		bool flag2 = weatherOn;
		bool flag3 = spanOn;
		double num = amount;
		parallaxOn = s.WallpaperParallax && !s.ReduceMotion;
		weatherOn = s.WallpaperWeather;
		spanOn = s.WallpaperSpan;
		amount = Looks.ParallaxAmount(s);
		allowed = licenceAllows;
		if ((parallaxOn && !flag) || (weatherOn && !flag2))
		{
			unavailable = false;
		}
		if (parallaxOn != flag)
		{
			Log.Info("wallpaper effects: parallax " + (parallaxOn ? "on" : "off"));
		}
		if (weatherOn != flag2)
		{
			Log.Info("wallpaper effects: weather " + (weatherOn ? "on" : "off"));
		}
		if (spanOn != flag3)
		{
			layout = null;
		}
		if (weatherOn != flag2)
		{
			Weigh(refresh: false);
		}
		string text = FxMonitors.Choice(s);
		if (text != monitorChoice)
		{
			bool flag4 = ((text == "all" || text == "primary") ? true : false);
			Log.Info("wallpaper effects: shown on " + (flag4 ? text : "one monitor"));
			monitorChoice = text;
			if (views.Count > 0)
			{
				DropViews();
			}
		}
		Refresh();
		if (amount != num || parallaxOn != flag)
		{
			AimAll();
			this.ParallaxMoved?.Invoke();
		}
	}

	public void SetForecast(Forecast? f)
	{
		if ((object)f != forecast)
		{
			forecast = f;
			Weigh();
		}
	}

	public void MeloraLock(bool up)
	{
		underLock = up;
		UpdateRunning();
	}

	public void ScreenChanged()
	{
		UpdateRunning();
	}

	public void LiveChanged()
	{
		Refresh();
	}

	private bool UnderLive(View v)
	{
		return LiveOver?.Invoke(v.Monitor.Device) ?? false;
	}

	public void DisplayChanged()
	{
		if (views.Count != 0)
		{
			DropViews();
			layout = null;
			Refresh();
		}
	}

	public List<Native.RECT> WallpaperChanged()
	{
		layout = null;
		DropSurfaces();
		List<Native.RECT> list = new List<Native.RECT>();
		if (!views.Any((View v) => v.Window != null))
		{
			return list;
		}
		Log.Info("wallpaper effects: the wallpaper changed — out of explorer's way, back in a moment");
		foreach (View view in views)
		{
			if (view.Window != null)
			{
				bool onLayer = view.OnLayer;
				DropWindow(view);
				if (onLayer)
				{
					list.Add(view.Monitor.Bounds);
				}
			}
		}
		comeBack.Stop();
		comeBack.Start();
		return list;
	}

	public void ExplorerRestarted()
	{
		unavailable = false;
		bool flag = false;
		foreach (View view in views)
		{
			if (view.Window != null && view.OnLayer && DesktopLayerHost.Orphaned(view.Window.Handle, view.Layer))
			{
				flag = true;
				FxWindow? window = view.Window;
				Lost(view);
				window.Abandon();
			}
		}
		if (flag)
		{
			Log.Info("wallpaper effects: explorer restarted — back on its new desktop in a moment");
		}
		else if (Wanted && views.Count == 0)
		{
			explorerTries = 1;
			Refresh();
		}
	}

	public void WeatherDemo()
	{
		if (!disposed)
		{
			demoPart = 0;
			unavailable = false;
			Log.Info($"wallpaper effects: the weather demo — rain for {DemoPart.TotalSeconds:0} s, then snow for {DemoPart.TotalSeconds:0} s{(allowed ? "" : " (not shown: the licence doesn't allow the effects)")}");
			DemoOn();
		}
	}

	private void DemoOn()
	{
		if (!disposed)
		{
			demoNext.Stop();
			demoPart++;
			demo = demoPart switch
			{
				1 => new Precip(PrecipKind.Rain, 0.7, Thunder: false), 
				2 => new Precip(PrecipKind.Snow, 0.7, Thunder: false), 
				_ => null, 
			};
			if (demo != null)
			{
				demoNext.Start();
			}
			else
			{
				demoPart = 0;
				Log.Info("wallpaper effects: the weather demo is over — back to the real weather (" + (Falls ? $"{precip.Kind}" : "nothing falls") + ")");
			}
			Refresh();
		}
	}

	public IDisposable? LockLayer(ContainerVisual host, Vector2 size)
	{
		if (disposed)
		{
			return null;
		}
		LockField lockField = new LockField(this, host, size);
		lockFields.Add(lockField);
		Guard.Run("wallpaper effects: Melora lock", lockField.Update);
		return lockField;
	}

	private void Weigh()
	{
		Weigh(refresh: true);
	}

	private void Weigh(bool refresh)
	{
		DateTimeOffset now = DateTimeOffset.Now;
		Precip precip = (weatherOn ? Precipitation.Now(forecast, now) : Precip.Dry);
		nextHour.Stop();
		if (weatherOn)
		{
			DateTimeOffset? dateTimeOffset = Precipitation.NextLook(forecast, now);
			if (dateTimeOffset.HasValue)
			{
				DateTimeOffset valueOrDefault = dateTimeOffset.GetValueOrDefault();
				TimeSpan timeSpan = valueOrDefault - now + TimeSpan.FromSeconds(2L);
				nextHour.Interval = ((timeSpan < TimeSpan.FromMinutes(1L)) ? TimeSpan.FromMinutes(1L) : ((timeSpan > TimeSpan.FromHours(3)) ? TimeSpan.FromHours(3) : timeSpan));
				nextHour.Start();
			}
		}
		if (!(precip == this.precip))
		{
			Log.Info("wallpaper effects: the weather now " + (precip.Falling ? $"{precip.Kind} {precip.Intensity:0.##}{(precip.Thunder ? " with thunder" : "")}" : "dry"));
			this.precip = precip;
			if (refresh)
			{
				Refresh();
			}
		}
	}

	private void Refresh()
	{
		if (disposed)
		{
			return;
		}
		if (!Wanted)
		{
			if (!unavailable)
			{
				foreach (View view in views)
				{
					if (view.Weather != null)
					{
						Leave(view.Weather);
						view.Weather = null;
					}
				}
			}
			if (!Wanted)
			{
				DropViews();
				{
					foreach (LockField item in lockFields.ToList())
					{
						item.Update();
					}
					return;
				}
			}
		}
		if (views.Count == 0)
		{
			IReadOnlyList<MonitorInfo> readOnlyList = Monitors.All();
			desk = FxRect.Around(readOnlyList.Select((MonitorInfo m) => new FxRect(m.Bounds.Left, m.Bounds.Top, m.Bounds.Width, m.Bounds.Height)));
			foreach (MonitorInfo item2 in Monitors.Resolve(monitorChoice))
			{
				views.Add(new View(item2));
			}
			Log.Info($"wallpaper effects: on {string.Join(", ", views.Select((View v) => $"{v.Monitor.Device} at {v.Monitor.Bounds.Left},{v.Monitor.Bounds.Top}"))} (of {readOnlyList.Count})");
		}
		if (!comeBack.IsRunning)
		{
			foreach (View item3 in views.ToList())
			{
				if (item3.Window == null)
				{
					Appear(item3);
				}
				if (unavailable)
				{
					DropViews();
					return;
				}
				if (comeBack.IsRunning)
				{
					break;
				}
			}
		}
		UpdatePictures();
		UpdateWeather();
		UpdateRunning();
	}

	private void Appear(View v)
	{
		FxWindow made = new FxWindow();
		made.Lost = delegate
		{
			queue.TryEnqueue(delegate
			{
				Guard.Run("wallpaper effects: window lost", delegate
				{
					if (v.Window == made)
					{
						Lost(v);
					}
				});
			});
		};
		v.Window = made;
		v.Root = c.CreateContainerVisual();
		v.Root.Size = new Vector2((float)v.Bounds.Width, (float)v.Bounds.Height);
		v.Target = CompositionHost.Attach(c, made.Handle, v.Root);
		v.Layer = DesktopLayerHost.Attach(made.Handle, v.Monitor.Bounds, fuse);
		if (v.Layer == DesktopLayer.Bottom)
		{
			DesktopLayerHost.Detach(made.Handle, v.Layer);
			DropWindow(v);
			if (explorerTries > 0 && !fuse.Blown)
			{
				explorerTries--;
				Log.Info("wallpaper effects: explorer's new desktop isn't ready yet — tried again in a moment");
				comeBack.Stop();
				comeBack.Start();
			}
			else
			{
				Log.Warn("wallpaper effects: the desktop layer can't be had here — not shown (until a switch is turned on again or explorer restarts)");
				explorerTries = 0;
				unavailable = true;
			}
		}
		else
		{
			explorerTries = 0;
			DesktopLayerHost.Lowest(made.Handle, v.Layer);
			v.OnLayer = true;
			covered.Watch(from x in views
				where x.OnLayer
				select x.Monitor.Handle);
		}
	}

	private void DropWindow(View v)
	{
		v.Weather?.Dispose();
		v.Weather = null;
		DropPicture(v);
		if (v.Window != null && v.OnLayer)
		{
			DesktopLayerHost.Detach(v.Window.Handle, v.Layer);
		}
		v.OnLayer = false;
		v.Running = false;
		try
		{
			v.Target?.Dispose();
		}
		catch (Exception)
		{
		}
		v.Target = null;
		try
		{
			v.Root?.Dispose();
		}
		catch (ObjectDisposedException)
		{
		}
		v.Root = (v.WeatherHost = null);
		FxWindow window = v.Window;
		v.Window = null;
		try
		{
			window?.Dispose();
		}
		catch (Exception ex3)
		{
			Log.Warn("wallpaper effects: letting go of a window (" + ex3.Message + ")");
		}
	}

	private void Lost(View v)
	{
		v.Window = null;
		v.OnLayer = false;
		DropWindow(v);
		explorerTries = 3;
		comeBack.Stop();
		comeBack.Start();
	}

	private void DropViews()
	{
		comeBack.Stop();
		explorerTries = 0;
		foreach (View view in views)
		{
			DropWindow(view);
		}
		views.Clear();
		DropSurfaces();
		covered.Watch(Array.Empty<nint>());
		if (pointer != null)
		{
			pointer.On = false;
		}
	}

	private void UpdatePictures()
	{
		if (!parallaxOn || !allowed)
		{
			foreach (View view in views)
			{
				DropPicture(view);
			}
			DropSurfaces();
			return;
		}
		if ((object)layout == null)
		{
			layout = DesktopWallpaper.Layout();
		}
		if (layout == null)
		{
			return;
		}
		bool span = spanOn || layout.Span;
		FxRect desktop = desk;
		foreach (View view2 in views)
		{
			if (!view2.OnLayer || view2.Root == null)
			{
				continue;
			}
			string text = PathFor(view2, layout, span);
			if (text.Length == 0 || (view2.Picture == null && UnderLive(view2)))
			{
				DropPicture(view2);
				continue;
			}
			FxRect fxRect = Parallax.Frame(span, view2.Bounds, desktop);
			string text2 = $"{text}|{fxRect.X},{fxRect.Y},{fxRect.Width},{fxRect.Height}";
			if (!(view2.PictureKey == text2))
			{
				DropPicture(view2);
				view2.PictureKey = text2;
				view2.PictureFrame = fxRect;
				if (surfaces.TryGetValue(text2, out CompositionDrawingSurface value))
				{
					ShowPicture(view2, value);
				}
				else
				{
					Load(text, fxRect, text2);
				}
			}
		}
		foreach (string item in surfaces.Keys.Where((string k) => !views.Any((View v) => v.PictureKey == k)).ToList())
		{
			try
			{
				surfaces[item].Dispose();
			}
			catch (ObjectDisposedException)
			{
			}
			surfaces.Remove(item);
		}
	}

	private static string PathFor(View v, WallpaperLayout layout, bool span)
	{
		if (span)
		{
			return (from m in layout.Monitors
				where m.Bounds.Left == 0 && m.Bounds.Top == 0
				select m.Path).FirstOrDefault((string p) => p.Length > 0) ?? layout.Monitors.Select<(Native.RECT, string), string>(((Native.RECT Bounds, string Path) m) => m.Path).FirstOrDefault((string p) => p.Length > 0) ?? "";
		}
		foreach (var (rECT, result) in layout.Monitors)
		{
			if (rECT.Left == v.Monitor.Bounds.Left && rECT.Top == v.Monitor.Bounds.Top && rECT.Right == v.Monitor.Bounds.Right && rECT.Bottom == v.Monitor.Bounds.Bottom)
			{
				return result;
			}
		}
		if (layout.Monitors.Count != 1)
		{
			return "";
		}
		return layout.Monitors[0].Path;
	}

	private void Load(string path, FxRect frame, string key)
	{
		if (!decoding.Add(key))
		{
			return;
		}
		(int, int) tuple = Parallax.Surface(frame.Width, frame.Height);
		int w = tuple.Item1;
		int h = tuple.Item2;
		int mine = generation;
		WallpaperPicture.DecodeFillSizedAsync(path, w, h).ContinueWith((Task<(Artwork Art, int FileWidth, int FileHeight)?> t) => queue.TryEnqueue(delegate
		{
			Guard.Run("wallpaper effects: the picture", delegate
			{
				decoding.Remove(key);
				(Artwork, int, int)? tuple2 = ((Artwork, int, int)?)(t.IsCompletedSuccessfully ? ((ValueType)t.Result) : ((ValueType)((Artwork, int, int)?)null));
				if (!disposed && mine == generation && tuple2.HasValue)
				{
					(Artwork, int, int) valueOrDefault = tuple2.GetValueOrDefault();
					if (views.Any((View v) => v.PictureKey == key))
					{
						Artwork item = valueOrDefault.Item1;
						CompositionDrawingSurface compositionDrawingSurface = WallpaperPicture.Surface(g, item, w, h);
						surfaces[key] = compositionDrawingSurface;
						Log.Info($"wallpaper effects: the picture ({valueOrDefault.Item2}×{valueOrDefault.Item3}, decoded at {item.Width}×{item.Height}) drawn at {w}×{h} for {frame.X:0},{frame.Y:0} {frame.Width:0}×{frame.Height:0}");
						foreach (View item2 in views.Where((View v) => v.PictureKey == key && v.Picture == null))
						{
							ShowPicture(item2, compositionDrawingSurface);
						}
						UpdateRunning();
					}
				}
			});
		}), TaskScheduler.Default);
	}

	private void ShowPicture(View v, CompositionDrawingSurface surface)
	{
		if (!(v.Root == null))
		{
			v.PictureBrush = c.CreateSurfaceBrush(surface);
			v.PictureBrush.Stretch = CompositionStretch.Fill;
			SpriteVisual spriteVisual = c.CreateSpriteVisual();
			spriteVisual.Brush = v.PictureBrush;
			v.Picture = spriteVisual;
			v.Aimed = Target(v);
			spriteVisual.Offset = new Vector3((float)v.Aimed.X, (float)v.Aimed.Y, 0f);
			spriteVisual.Size = new Vector2((float)v.Aimed.Width, (float)v.Aimed.Height);
			spriteVisual.ImplicitAnimations = Slide();
			v.Root.Children.InsertAtBottom(spriteVisual);
			spriteVisual.Opacity = 0f;
			ScalarKeyFrameAnimation scalarKeyFrameAnimation = c.CreateScalarKeyFrameAnimation();
			scalarKeyFrameAnimation.InsertKeyFrame(1f, 1f);
			scalarKeyFrameAnimation.Duration = TimeSpan.FromSeconds(0.4);
			spriteVisual.StartAnimation("Opacity", scalarKeyFrameAnimation);
			scalarKeyFrameAnimation.Dispose();
		}
	}

	private void DropPicture(View v)
	{
		v.PictureKey = null;
		if (!(v.Picture == null))
		{
			try
			{
				v.Root?.Children.Remove(v.Picture);
			}
			catch (Exception ex) when (((ex is ObjectDisposedException || ex is ArgumentException) ? 1 : 0) != 0)
			{
			}
			try
			{
				v.Picture.Dispose();
			}
			catch (ObjectDisposedException)
			{
			}
			try
			{
				v.PictureBrush?.Dispose();
			}
			catch (ObjectDisposedException)
			{
			}
			v.Picture = null;
			v.PictureBrush = null;
		}
	}

	private void DropSurfaces()
	{
		generation++;
		decoding.Clear();
		foreach (CompositionDrawingSurface value in surfaces.Values)
		{
			try
			{
				value.Dispose();
			}
			catch (ObjectDisposedException)
			{
			}
		}
		surfaces.Clear();
		foreach (View view in views)
		{
			DropPicture(view);
		}
	}

	private ImplicitAnimationCollection Slide()
	{
		if (slide != null)
		{
			return slide;
		}
		slide = c.CreateImplicitAnimationCollection();
		CubicBezierEasingFunction easingFunction = c.CreateCubicBezierEasingFunction(new Vector2(Parallax.Curve.X1, Parallax.Curve.Y1), new Vector2(Parallax.Curve.X2, Parallax.Curve.Y2));
		Vector3KeyFrameAnimation vector3KeyFrameAnimation = c.CreateVector3KeyFrameAnimation();
		vector3KeyFrameAnimation.Target = "Offset";
		vector3KeyFrameAnimation.InsertExpressionKeyFrame(1f, "this.FinalValue", easingFunction);
		vector3KeyFrameAnimation.Duration = Parallax.Ease;
		slide["Offset"] = vector3KeyFrameAnimation;
		Vector2KeyFrameAnimation vector2KeyFrameAnimation = c.CreateVector2KeyFrameAnimation();
		vector2KeyFrameAnimation.Target = "Size";
		vector2KeyFrameAnimation.InsertExpressionKeyFrame(1f, "this.FinalValue", easingFunction);
		vector2KeyFrameAnimation.Duration = Parallax.Ease;
		slide["Size"] = vector2KeyFrameAnimation;
		return slide;
	}

	private FxRect Target(View v)
	{
		var (num, num2) = pointerAt ?? ((int)(v.PictureFrame.X + v.PictureFrame.Width / 2.0), (int)(v.PictureFrame.Y + v.PictureFrame.Height / 2.0));
		return Parallax.Aim(v.PictureFrame, v.Bounds, amount, num, num2);
	}

	private void Aim(View v)
	{
		if (!(v.Picture == null) && v.Running && !UnderLive(v))
		{
			FxRect fxRect = Target(v);
			if (Parallax.Moved(v.Aimed, fxRect))
			{
				v.Aimed = fxRect;
				v.Picture.Offset = new Vector3((float)fxRect.X, (float)fxRect.Y, 0f);
				v.Picture.Size = new Vector2((float)fxRect.Width, (float)fxRect.Height);
			}
		}
	}

	private void AimAll()
	{
		foreach (View view in views)
		{
			Aim(view);
		}
	}

	private void PointerMoved(int x, int y)
	{
		if (!disposed && parallaxOn)
		{
			pointerAt = (x, y);
			AimAll();
			this.ParallaxMoved?.Invoke();
		}
	}

	public (Vector2 Fraction, float Zoom) LiveShift(string device)
	{
		View view = views.FirstOrDefault((View x) => string.Equals(x.Monitor.Device, device, StringComparison.OrdinalIgnoreCase));
		if (parallaxOn && allowed && view != null && view.Running)
		{
			(int, int)? tuple = pointerAt;
			if (tuple.HasValue)
			{
				(int, int) valueOrDefault = tuple.GetValueOrDefault();
				if (!(view.Bounds.Width <= 0.0) && !(view.Bounds.Height <= 0.0))
				{
					var (num, num2) = Parallax.Offset(view.Bounds, amount, Parallax.Pointer(view.Bounds, valueOrDefault.Item1, valueOrDefault.Item2));
					return (Fraction: new Vector2((float)(num / view.Bounds.Width), (float)(num2 / view.Bounds.Height)), Zoom: (float)Parallax.Zoom(amount));
				}
			}
		}
		return (Fraction: Vector2.Zero, Zoom: 1f);
	}

	private void UpdateWeather()
	{
		bool falls = Falls;
		foreach (View view2 in views)
		{
			if (!view2.OnLayer || view2.Root == null)
			{
				continue;
			}
			if (falls)
			{
				if (view2.Weather == null || !(view2.Weather.Precip == Falling))
				{
					Leave(view2.Weather);
					View view = view2;
					if ((object)view.WeatherHost == null)
					{
						view.WeatherHost = WeatherHost(view2);
					}
					Vector2 size = new Vector2((float)(view2.Bounds.Width / view2.Monitor.Scale), (float)(view2.Bounds.Height / view2.Monitor.Scale));
					view2.Weather = new WeatherField(g, view2.WeatherHost, size, Falling);
				}
			}
			else if (view2.Weather != null)
			{
				Leave(view2.Weather);
				view2.Weather = null;
			}
		}
		foreach (LockField item in lockFields.ToList())
		{
			item.Update();
		}
	}

	private ContainerVisual WeatherHost(View v)
	{
		ContainerVisual containerVisual = c.CreateContainerVisual();
		containerVisual.Size = new Vector2((float)(v.Bounds.Width / v.Monitor.Scale), (float)(v.Bounds.Height / v.Monitor.Scale));
		containerVisual.Scale = new Vector3((float)v.Monitor.Scale, (float)v.Monitor.Scale, 1f);
		v.Root.Children.InsertAtTop(containerVisual);
		return containerVisual;
	}

	private void Leave(WeatherField? field)
	{
		if (field == null || field.Leaving)
		{
			return;
		}
		leaving++;
		field.Leave(delegate
		{
			queue.TryEnqueue(delegate
			{
				Guard.Run("wallpaper effects: the weather gone", delegate
				{
					leaving--;
					if (leaving == 0 && !Wanted)
					{
						Refresh();
					}
				});
			});
		});
	}

	private void UpdateRunning()
	{
		if (disposed)
		{
			return;
		}
		bool screenSeen = live.ScreenSeen;
		foreach (View view in views)
		{
			bool flag = view.OnLayer && FxGate.Runs(on: true, allowed, screenSeen, windowsLocked: false, underLock, covered.Covered(view.Monitor.Handle));
			bool num = flag && !view.Running;
			bool flag2 = UnderLive(view);
			view.Running = flag;
			view.Weather?.Run(flag && !flag2);
			if (num && (view.Picture != null || flag2) && Native.GetCursorPos(out var p))
			{
				pointerAt = (p.X, p.Y);
				Aim(view);
			}
		}
		foreach (LockField item in lockFields.ToList())
		{
			item.Update();
		}
		AimAll();
		bool flag3 = parallaxOn && allowed && views.Any((View v) => v.Running && (v.Picture != null || UnderLive(v)));
		if (flag3 && pointer == null)
		{
			pointer = new ParallaxPointer(delegate
			{
				if (Interlocked.Exchange(ref pointerQueued, 1) != 0)
				{
					return;
				}
				if (!queue.TryEnqueue(delegate
				{
					Volatile.Write(ref pointerQueued, 0);
					Guard.Run("wallpaper effects: the pointer", delegate
					{
						if (Native.GetCursorPos(out var p))
						{
							PointerMoved(p.X, p.Y);
						}
					});
				}))
				{
					Volatile.Write(ref pointerQueued, 0);
				}
			});
		}
		if (pointer != null)
		{
			pointer.LowPower = live.LowPower;
			pointer.On = flag3;
		}
		this.ParallaxMoved?.Invoke();
	}

	public void Dispose()
	{
		if (disposed)
		{
			return;
		}
		foreach (LockField item in lockFields.ToList())
		{
			item.Dispose();
		}
		DropViews();
		disposed = true;
		comeBack.Stop();
		nextHour.Stop();
		demoNext.Stop();
		demo = null;
		pointer?.Dispose();
		pointer = null;
		covered.Dispose();
		slide?.Dispose();
	}
}
