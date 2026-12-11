using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Numerics;
using Melora.Animation;
using Melora.Desktop;
using Melora.Diagnostics;
using Melora.Island;
using Melora.Live;
using Melora.Localization;
using Melora.Media;
using Melora.Platform;
using Melora.Platform.Desktop;
using Melora.Rendering;
using Melora.Rendering.Desktop;
using Melora.Settings;
using Melora.Taskbar;
using Vortice.Direct2D1;
using Vortice.Mathematics;
using Windows.System;
using Windows.UI;
using Windows.UI.Composition;
using Windows.UI.Composition.Desktop;

namespace Melora.App.Desktop;

internal sealed class DesktopSceneController : IDisposable
{
	private sealed class Fading
	{
		public required CompositionSurfaceBrush Picture;

		public CompositionEffectBrush? Blend;

		public CompositionBrush? Old;

		public SpriteVisual? Top;
	}

	private sealed class FillLine
	{
		public required SpriteVisual Caster;

		public required ShapeVisual Shape;

		public required CompositionRoundedRectangleGeometry Bar;

		public SceneRect Line;

		public ProgressFill Plan;

		public long Started;
	}

	private readonly Graphics g;

	private readonly Fonts fonts;

	private readonly DispatcherQueue queue;

	private readonly Compositor c;

	private readonly ScenePaint paint;

	private readonly HackFuse fuse;

	private readonly Action<bool> rememberLyrics;

	private readonly SceneState state = new SceneState();

	private SceneWindow? window;

	private CoverCatcher? catcher;

	private ContainerVisual? frame;

	private ContainerVisual? root;

	private ContainerVisual? styleLayer;

	private Visual? guest;

	private DesktopLive? live;

	private readonly LiveSupport? liveSupport;

	private bool onLayer;

	private MeloraSettings? settingsNow;

	private string? licenceStatus;

	private DesktopWindowTarget? target;

	private DesktopLayer layer;

	private MonitorInfo? monitor;

	private readonly Dictionary<string, (SpriteVisual Visual, string Key, PiecePose Pose)> visuals = new Dictionary<string, (SpriteVisual, string, PiecePose)>();

	private readonly HashSet<Visual> creepingArms = new HashSet<Visual>();

	private readonly HashSet<Visual> spinners = new HashSet<Visual>();

	private double driftSeconds;

	private long driftMark;

	private double spinSeconds;

	private long spinMark;

	private IDesktopWords? words;

	private readonly DesktopCovered covered;

	private readonly DispatcherQueueTimer tick;

	private readonly DispatcherQueueTimer drift;

	private readonly DispatcherQueueTimer spin;

	private readonly DispatcherQueueTimer settle;

	private readonly DispatcherQueueTimer hideDone;

	private readonly DispatcherQueueTimer reattach;

	private readonly DispatcherQueueTimer nextLine;

	private Func<DateTimeOffset, double> positionAt = (DateTimeOffset _) => 0.0;

	private bool shown;

	private bool isOn;

	private bool hasMusic;

	private bool allowed;

	private bool playChanged;

	private bool drawFailing;

	private AuraLyricsColumn? auraLyrics;

	private readonly DispatcherQueueTimer lyricsRest;

	private double laidDensity = 1.0;

	private readonly Dictionary<SpriteVisual, FillLine> fills = new Dictionary<SpriteVisual, FillLine>();

	private bool lyricsGoing;

	private bool lyricsFailing;

	private (Vector2 Fraction, float Zoom) liveShift = (Fraction: Vector2.Zero, Zoom: 1f);

	private readonly LiveCoverSong coverSong = new LiveCoverSong();

	private readonly ContainerVisual? host;

	private readonly MonitorInfo? hostMonitor;

	private double clockTop;

	private double clockBottom;

	private bool underLock;

	private bool coverFade;

	private bool stale;

	private string laidArt = "";

	private readonly Dictionary<SpriteVisual, Fading> fading = new Dictionary<SpriteVisual, Fading>();

	private int explorerTries;

	private const int ExplorerTries = 3;

	public bool Showing => shown;

	public bool ShowingOnMain
	{
		get
		{
			if (shown)
			{
				return monitor?.Primary ?? false;
			}
			return false;
		}
	}

	public double? BottomLuma
	{
		get
		{
			if (!shown)
			{
				return null;
			}
			return TaskbarBackdrop.Scene(state.Style, live?.Drawing);
		}
	}

	public Action? BackdropChanged { get; set; }

	internal AuraLyricsColumn? AuraColumn => auraLyrics;

	private bool LiveSeen
	{
		get
		{
			DesktopLive desktopLive = live;
			if (desktopLive != null && desktopLive.HasStage && shown && (onLayer || HostedLive) && Seen)
			{
				return liveSupport?.ScreenSeen ?? false;
			}
			return false;
		}
	}

	private bool HostedLive
	{
		get
		{
			if (host != null)
			{
				return liveSupport != null;
			}
			return false;
		}
	}

	public bool HoldsLive
	{
		get
		{
			if (host == null && liveSupport != null && state.Style == DesktopStyle.Live)
			{
				if (!onLayer)
				{
					return reattach.IsRunning;
				}
				return true;
			}
			return false;
		}
	}

	public bool LiveDrawn
	{
		get
		{
			if (HoldsLive && onLayer && shown)
			{
				return live?.Drawing.HasValue ?? false;
			}
			return false;
		}
	}

	public Action? LayerChanged { get; set; }

	public Visual? Guest
	{
		get
		{
			return guest;
		}
		set
		{
			if ((object)value == guest)
			{
				return;
			}
			if (guest != null && frame != null)
			{
				try
				{
					frame.Children.Remove(guest);
				}
				catch (Exception ex) when (((ex is ObjectDisposedException || ex is ArgumentException) ? 1 : 0) != 0)
				{
				}
			}
			guest = value;
			if (guest != null && frame != null)
			{
				frame.Children.InsertAtTop(guest);
			}
		}
	}

	public DesktopStyle HostStyle { get; set; }

	public bool HostOn { get; set; }

	public string? HostLiveScene { get; set; }

	public double HostTop { get; set; }

	public nint WindowHandle => window?.Handle ?? 0;

	public bool HasWindow => window != null;

	public Action? Attached { get; set; }

	private bool excludedNow;

	private bool Seen
	{
		get
		{
			if (excludedNow)
			{
				return false;
			}
			if (!covered.Covered)
			{
				return !underLock;
			}
			return false;
		}
	}

	public DesktopStyle Style => state.Style;

	public string MonitorChoice { get; set; } = "primary";

	public string Device => monitor?.Device ?? "";

	public DesktopSceneController(Graphics graphics, Fonts fonts, DispatcherQueue queue, HackFuse fuse, bool lyricsShown, Action<bool> rememberLyrics, LiveSupport? liveSupport = null)
	{
		g = graphics;
		this.fonts = fonts;
		this.queue = queue;
		c = graphics.Compositor;
		paint = new ScenePaint(graphics, fonts);
		this.fuse = fuse;
		this.rememberLyrics = rememberLyrics;
		this.liveSupport = liveSupport;
		state.LyricsShown = lyricsShown;
		tick = Timer(TimeSpan.FromSeconds(1L), Refresh, repeating: true);
		drift = Timer(TimeSpan.FromSeconds(1.0 / 30.0), DriftStep, repeating: true);
		// A forever composition animation recomposes the whole desktop on every refresh,
		// even though a record at 33 rpm only needs 30 tiny steps a second.
		spin = Timer(TimeSpan.FromSeconds(1.0 / 30.0), SpinStep, repeating: true);
		settle = Timer(DesktopLayout.SettleDelay, delegate
		{
			if (shown)
			{
				state.Settled = true;
				Layout(DesktopLayout.Settle);
			}
		});
		hideDone = Timer(DesktopLayout.FadeOut, Park);
		reattach = Timer(TimeSpan.FromSeconds(2L), delegate
		{
			if (shown)
			{
				Detach();
				shown = false;
				SetShown(show: true);
			}
			else
			{
				LayerChanged?.Invoke();
			}
		});
		nextLine = Timer(TimeSpan.FromSeconds(1L), delegate
		{
			Layout(DesktopLayout.LyricsGlide);
		});
		lyricsRest = Timer(TimeSpan.FromSeconds(AuraLyricsMotion.Duration(DesktopLayout.LyricsToggle)) + AuraLyricsMotion.InDelay, delegate
		{
			state.LyricsResting = true;
			if (shown && state.Style == DesktopStyle.Aura && state.LyricsShown)
			{
				Layout(null);
			}
		});
		state.LiveFill = true;
		covered = new DesktopCovered(queue)
		{
			Changed = delegate
			{
				Safely("covered", delegate
				{
					if (shown)
					{
						words?.SetShown(Seen);
					}
					UpdateLive();
				});
			}
		};
	}

	private void UpdateLive()
	{
		if (liveSupport != null)
		{
			bool liveSeen = LiveSeen;
			live?.SetShown(liveSeen);
			live?.SetLowPower(liveSupport.LowPower);
			liveSupport.Seen(this, liveSeen);
		}
	}

	public void LiveConditionsChanged()
	{
		Safely("live conditions", UpdateLive);
	}

	public void ShiftLive((Vector2 Fraction, float Zoom) shift)
	{
		if (shift.Fraction == liveShift.Fraction && shift.Zoom == liveShift.Zoom)
		{
			return;
		}
		Safely("live parallax", delegate
		{
			liveShift = shift;
			if (host == null)
			{
				live?.Shift(shift.Fraction, shift.Zoom);
			}
		});
	}

	private void ApplyLive()
	{
		if (live == null)
		{
			return;
		}
		MeloraSettings MeloraSettings = settingsNow;
		if (MeloraSettings != null)
		{
			LiveSceneKind kind = LiveCatalog.Drawn(LiveCatalog.Parse(HostLiveScene ?? MeloraSettings.LiveScene), licenceStatus);
			live.Apply(kind, LiveCatalog.Reaction(MeloraSettings.LiveReaction), LiveCatalog.Speed(MeloraSettings.LiveSpeed));
			if (liveSupport != null)
			{
				live.SetPalette(liveSupport.PaletteOf(state.Art));
			}
			live.SetCover(state.Art);
		}
	}

	public DesktopSceneController(Graphics graphics, Fonts fonts, DispatcherQueue queue, ContainerVisual host, MonitorInfo monitor, bool lyricsShown, LiveSupport? liveSupport = null)
		: this(graphics, fonts, queue, new HackFuse(1, () => 0, delegate
		{
		}), lyricsShown, delegate
		{
		}, liveSupport)
	{
		this.host = host;
		hostMonitor = monitor;
	}

	public void SetClockBand(double top, double bottom)
	{
		Safely("clock band", delegate
		{
			if (!(host != null) && (!(Math.Abs(top - clockTop) < 0.5) || !(Math.Abs(bottom - clockBottom) < 0.5)))
			{
				clockTop = top;
				clockBottom = bottom;
				if (shown)
				{
					Layout(DesktopLayout.Settle);
					PlaceCatcher();
				}
			}
		});
	}

	private void WatchCovered()
	{
		covered.Watch((host == null && shown && (words != null || live != null) && monitor != null) ? monitor.Handle : 0);
	}

	public void UnderLock(bool up)
	{
		Safely("under Melora lock", delegate
		{
			if (!(host != null) && up != underLock)
			{
				underLock = up;
				if (shown)
				{
					words?.SetShown(Seen);
				}
				UpdateLive();
				if (up)
				{
					nextLine.Stop();
					foreach (Visual creepingArm in creepingArms)
					{
						creepingArm.StopAnimation("RotationAngleInDegrees");
					}
					creepingArms.Clear();
					StopFills();
				}
				else if (shown)
				{
					Layout(null);
				}
				Ticking();
				Spinning();
			}
		});
	}

	private DispatcherQueueTimer Timer(TimeSpan interval, Action action, bool repeating = false)
	{
		DispatcherQueueTimer t = queue.CreateTimer();
		t.Interval = interval;
		t.IsRepeating = repeating;
		t.Tick += delegate
		{
			if (!repeating)
			{
				t.Stop();
			}
			Safely("timer", action);
		};
		return t;
	}

	private static void Safely(string what, Action action)
	{
		Guard.Run("desktop scene: " + what, action);
	}

	public bool Shows(Native.POINT point)
	{
		if (shown)
		{
			MonitorInfo monitorInfo = monitor;
			if ((object)monitorInfo != null && point.X >= monitorInfo.Bounds.Left && point.X < monitorInfo.Bounds.Right && point.Y >= monitorInfo.Bounds.Top)
			{
				return point.Y < monitorInfo.Bounds.Bottom;
			}
		}
		return false;
	}

	public void ShowLyrics(bool on)
	{
		Safely("lyrics shown", delegate
		{
			if (state.LyricsShown != on)
			{
				state.LyricsShown = on;
				if (shown)
				{
					ToggleLyrics();
					PlaceCatcher();
				}
			}
		});
	}

	public void Update(MeloraSettings s, Track? track, Func<DateTimeOffset, double> position, bool music, bool licenceAllowed, string? licence = null)
	{
		Safely("update", delegate
		{
			Apply(s, track, position, music, licenceAllowed, licence);
		});
	}

	private DesktopStyle Effective(MeloraSettings s, DesktopStyle style)
	{
		if (host != null || !s.DesktopLyricsFallback)
		{
			return style;
		}
		if (style != DesktopStyle.Aura && style != DesktopStyle.Words)
		{
			return style;
		}
		SceneLyricsStatus status = state.Lyrics.Status;
		if (status != SceneLyricsStatus.NotFound && status != SceneLyricsStatus.Unavailable)
		{
			return style;
		}
		DesktopStyle fallback = DesktopStyles.Parse(s.DesktopFallbackStyle);
		if (fallback == DesktopStyle.Aura || fallback == DesktopStyle.Words || fallback == DesktopStyle.Live)
		{
			return DesktopStyle.Turntable;
		}
		return fallback;
	}

	private void Apply(MeloraSettings s, Track? track, Func<DateTimeOffset, double> position, bool music, bool licenceAllowed, string? licence)
	{
		settingsNow = s;
		licenceStatus = licence;
		positionAt = position;
		DesktopStyle desktopStyle = ((host != null) ? HostStyle : Effective(s, DesktopStyles.Parse(s.DesktopStyle)));
		bool flag = desktopStyle != state.Style;
		bool flag2 = track?.Title != state.Track?.Title || track?.Playing != state.Track?.Playing || track?.Duration != state.Track?.Duration;
		playChanged = track?.Title == state.Track?.Title && track?.Playing != state.Track?.Playing;
		int num = state.Lyrics.Current(state.Position, state.Track?.Duration ?? 0.0, LeadNow());
		state.Track = track;
		coverSong.Song(track);
		state.Position = position(DateTimeOffset.Now);
		words?.SetTrack(track, position);
		isOn = ((host != null) ? HostOn : s.DesktopTurntable);
		hasMusic = music;
		allowed = licenceAllowed;
		bool flag3 = DesktopScenes.Shows(isOn, desktopStyle, host == null && s.LiveAlways, hasMusic, allowed);
		if (flag)
		{
			state.Style = desktopStyle;
			if (shown && flag3)
			{
				ChangeStyle();
			}
		}
		SetShown(flag3);
		if (shown && !flag && flag2)
		{
			Layout(DesktopLayout.ArmLift);
		}
		else if (shown && !flag && state.Style == DesktopStyle.Aura && state.LyricsShown)
		{
			if (state.Lyrics.Current(state.Position, track?.Duration ?? 0.0, LeadNow()) != num)
			{
				Layout(DesktopLayout.LyricsGlide);
			}
			else
			{
				PlanNextLine();
			}
		}
		playChanged = false;
		Ticking();
		ApplyLive();
	}

	public void SetArtwork(Artwork? art)
	{
		SetArtwork(art, state.Track);
	}

	public void SetArtwork(Artwork? art, Track? song)
	{
		Safely("artwork", delegate
		{
			if (art != state.Art)
			{
				bool sameSong = coverSong.Cover(art != null, song);
				state.Art = art;
				words?.SetArtwork(art);
				if (live != null && liveSupport != null)
				{
					live.SetPalette(liveSupport.PaletteOf(art));
					live.SetCover(art, sameSong);
				}
				if (shown)
				{
					coverFade = true;
					if (!underLock)
					{
						Layout(null);
					}
					else
					{
						stale = true;
					}
				}
			}
		});
	}

	public void SetLyrics(SceneLyrics lyrics)
	{
		Safely("lyrics", delegate
		{
			state.Lyrics = lyrics;
			MeloraSettings? s = settingsNow;
			if (s != null)
			{
				DesktopStyle desktopStyle = ((host != null) ? HostStyle : Effective(s, DesktopStyles.Parse(s.DesktopStyle)));
				if (desktopStyle != state.Style)
				{
					state.Style = desktopStyle;
					bool flag = DesktopScenes.Shows(isOn, desktopStyle, host == null && s.LiveAlways, hasMusic, allowed);
					if (shown && flag)
					{
						ChangeStyle();
					}
					SetShown(flag);
					return;
				}
			}
			if (shown)
			{
				Layout(null);
			}
		});
	}

	public void Landed(Native.POINT point)
	{
		Safely("landing", delegate
		{
			if (window != null && !(monitor == null) && shown)
			{
				MonitorInfo monitorInfo = monitor;
				state.Landing = new Vector2((float)((double)(point.X - monitorInfo.Bounds.Left) / monitorInfo.Scale), (float)((double)(point.Y - monitorInfo.Bounds.Top) / monitorInfo.Scale));
				Layout(null);
				queue.TryEnqueue(delegate
				{
					Safely("landing", delegate
					{
						state.Landing = null;
						Layout(DesktopLayout.Landing);
					});
				});
			}
		});
	}

	private void SetShown(bool show)
	{
		if (show == shown)
		{
			return;
		}
		shown = show;
		if (show)
		{
			hideDone.Stop();
			try
			{
				Appear();
			}
			catch (Exception e)
			{
				Log.Error("desktop scene: showing", e);
				shown = false;
			}
		}
		else if (root != null)
		{
			settle.Stop();
			nextLine.Stop();
			catcher?.Park();
			Fade(root, 0.0, DesktopLayout.FadeOut);
			hideDone.Start();
		}
		Ticking();
		Spinning();
		UpdateLive();
	}

	public void DisplayChanged()
	{
		Safely("display change", delegate
		{
			if (shown && window != null)
			{
				Detach();
				shown = false;
				SetShown(show: true);
			}
		});
	}

	public Native.RECT? WallpaperChanged()
	{
		Native.RECT? stepped = null;
		Safely("wallpaper change", delegate
		{
			if (window != null)
			{
				Log.Info("desktop scene: the wallpaper changed — out of explorer's way, back in a moment");
				Native.RECT? rECT = monitor?.Bounds;
				Detach();
				SceneWindow sceneWindow = window;
				WindowLost();
				try
				{
					sceneWindow.Dispose();
				}
				catch (Exception ex)
				{
					Log.Warn("desktop scene: letting go of the window (" + ex.Message + ")");
				}
				stepped = rECT;
			}
		});
		return stepped;
	}

	public bool ExplorerRestarted()
	{
		bool moves = false;
		Safely("explorer restarted", delegate
		{
			if (!(host != null) && window != null && onLayer)
			{
				if (DesktopLayerHost.Orphaned(window.Handle, layer))
				{
					Log.Info($"desktop scene: explorer restarted and the window stayed on its old desktop ({layer}) — back on the new one in a moment");
					moves = true;
					SceneWindow? sceneWindow = window;
					WindowLost();
					explorerTries = 3;
					sceneWindow.Abandon();
				}
				else if (layer == DesktopLayer.Bottom && !fuse.Blown && !reattach.IsRunning)
				{
					Log.Info("desktop scene: explorer is back — the desktop layer tried again in a moment");
					moves = true;
					explorerTries = 1;
					reattach.Start();
				}
			}
		});
		return moves;
	}

	private void AfterExplorer()
	{
		if (explorerTries > 0)
		{
			if (layer == DesktopLayer.Bottom && !fuse.Blown)
			{
				explorerTries--;
				Log.Info("desktop scene: explorer's new desktop isn't ready yet — at the bottom for now, tried again in a moment");
				reattach.Start();
			}
			else
			{
				explorerTries = 0;
			}
		}
	}

	private void WindowLost()
	{
		window = null;
		onLayer = false;
		catcher?.Park();
		words?.Dispose();
		words = null;
		DropLive();
		covered.Watch(0);
		if (guest != null && frame != null)
		{
			try
			{
				frame.Children.Remove(guest);
			}
			catch (Exception ex) when (((ex is ObjectDisposedException || ex is ArgumentException) ? 1 : 0) != 0)
			{
			}
		}
		try
		{
			target?.Dispose();
		}
		catch (Exception)
		{
		}
		target = null;
		frame = null;
		root = null;
		styleLayer = null;
		visuals.Clear();
		TakeColumn()?.Dispose();
		fading.Clear();
		fills.Clear();
		spinners.Clear();
		creepingArms.Clear();
		reattach.Start();
	}

	private void Appear()
	{
		MonitorInfo? obj = hostMonitor ?? Monitors.Pick(MonitorChoice);
		MonitorInfo monitorInfo = obj;
		monitor = obj;
		MonitorInfo monitorInfo2 = monitorInfo;
		state.Width = (double)monitorInfo2.Bounds.Width / monitorInfo2.Scale;
		state.Height = (double)monitorInfo2.Bounds.Height / monitorInfo2.Scale;
		state.Settled = false;
		state.Landing = null;
		if (host != null)
		{
			if (root == null)
			{
				root = c.CreateContainerVisual();
				host.Children.InsertAtTop(root);
			}
			root.Size = new Vector2((float)state.Width, (float)state.Height);
			root.Opacity = 0f;
			state.Settled = true;
			BuildStyle();
			Fade(root, 1.0, DesktopLayout.FadeIn);
			return;
		}
		if (window == null)
		{
			SceneWindow made = new SceneWindow();
			made.Lost = delegate
			{
				queue.TryEnqueue(delegate
				{
					Safely("window lost", delegate
					{
						if (window == made)
						{
							WindowLost();
						}
					});
				});
			};
			window = made;
			frame = c.CreateContainerVisual();
			root = c.CreateContainerVisual();
			frame.Children.InsertAtBottom(root);
			if (guest != null)
			{
				frame.Children.InsertAtTop(guest);
			}
			target = CompositionHost.Attach(c, window.Handle, frame);
		}
		layer = DesktopLayerHost.Attach(window.Handle, monitorInfo2.Bounds, fuse);
		window.Bottom = layer == DesktopLayer.Bottom;
		onLayer = true;
		AfterExplorer();
		frame.Size = new Vector2(monitorInfo2.Bounds.Width, monitorInfo2.Bounds.Height);
		root.Size = new Vector2(monitorInfo2.Bounds.Width, monitorInfo2.Bounds.Height);
		root.Scale = new Vector3((float)monitorInfo2.Scale, (float)monitorInfo2.Scale, 1f);
		root.Opacity = 0f;
		BuildStyle();
		Fade(root, 1.0, DesktopLayout.FadeIn);
		settle.Interval = DesktopLayout.SettleDelay;
		settle.Start();
		PlaceCatcher();
		Attached?.Invoke();
		UpdateLive();
		LayerChanged?.Invoke();
	}

	private void Park()
	{
		if (shown)
		{
			return;
		}
		Detach();
		explorerTries = 0;
		state.Settled = false;
		foreach (Visual creepingArm in creepingArms)
		{
			creepingArm.StopAnimation("RotationAngleInDegrees");
		}
		creepingArms.Clear();
		StopFills();
		DropLive();
		LayerChanged?.Invoke();
	}

	private void DropLive()
	{
		if (live != null)
		{
			try
			{
				styleLayer?.Children.Remove(live.Root);
			}
			catch (Exception ex) when (((ex is ObjectDisposedException || ex is ArgumentException) ? 1 : 0) != 0)
			{
			}
			live.Dispose();
			live = null;
			UpdateLive();
			liveSupport?.Seen(this, seen: false);
		}
	}

	private void Detach()
	{
		catcher?.Park();
		if (window != null)
		{
			DesktopLayerHost.Detach(window.Handle, layer);
		}
		onLayer = false;
		words?.SetShown(shown: false);
		UpdateLive();
		covered.Watch(0);
	}

	private void BuildStyle()
	{
		if (root == null)
		{
			return;
		}
		ContainerVisual old = styleLayer;
		styleLayer = c.CreateContainerVisual();
		root.Children.InsertAtTop(styleLayer);
		visuals.Clear();
		AuraLyricsColumn oldLyrics = TakeColumn();
		fading.Clear();
		fills.Clear();
		state.LyricsResting = true;
		lyricsRest.Stop();
		spinners.Clear();
		creepingArms.Clear();
		words?.Dispose();
		words = null;
		if (live != null)
		{
			try
			{
				old?.Children.Remove(live.Root);
			}
			catch (Exception ex) when (((ex is ObjectDisposedException || ex is ArgumentException) ? 1 : 0) != 0)
			{
			}
			live.Dispose();
			live = null;
		}
		if (state.Style == DesktopStyle.Words)
		{
			Func<object, IDesktopWords> factory = DesktopWords.Factory;
			if (factory != null)
			{
				words = factory(g);
				words.Resize(state.Width, state.Height);
				words.SetArtwork(state.Art);
				words.SetTrack(state.Track, positionAt);
				if (words.Root is Visual newChild)
				{
					styleLayer.Children.InsertAtTop(newChild);
				}
				goto IL_02f9;
			}
		}
		if (state.Style == DesktopStyle.Live && liveSupport != null && (host == null || HostedLive))
		{
			live = new DesktopLive(c, queue, liveSupport, monitor.Device)
			{
				StageChanged = delegate
				{
					Safely("live stage", delegate
					{
						UpdateLive();
						BackdropChanged?.Invoke();
					});
				}
			};
			styleLayer.Children.InsertAtBottom(live.Root);
			ApplyLive();
			live.Resize(state.Width, state.Height, monitor.Bounds.Width, monitor.Bounds.Height);
			if (host == null)
			{
				live.Shift(liveShift.Fraction, liveShift.Zoom);
			}
		}
		else if (state.Style != DesktopStyle.Live)
		{
			Layout(null);
		}
		goto IL_02f9;
		IL_02f9:
		WatchCovered();
		words?.SetShown(Seen);
		UpdateLive();
		if (old != null)
		{
			Fade(old, 0.0, DesktopLayout.StyleFade);
			Timer(DesktopLayout.StyleFade, delegate
			{
				oldLyrics?.Dispose();
				root?.Children.Remove(old);
				Release(old);
			}).Start();
			styleLayer.Opacity = 0f;
			Fade(styleLayer, 1.0, DesktopLayout.StyleFade);
		}
		else
		{
			oldLyrics?.Dispose();
		}
		PlaceCatcher();
	}

	private void ChangeStyle()
	{
		state.Settled = host != null;
		BuildStyle();
		settle.Stop();
		if (host == null)
		{
			settle.Interval = DesktopLayout.SettleAfterStyle;
			settle.Start();
		}
		LayerChanged?.Invoke();
	}

	private void Layout(Spring? spring)
	{
		if (styleLayer == null || monitor == null || words != null || state.Style == DesktopStyle.Live)
		{
			return;
		}
		state.Position = positionAt(DateTimeOffset.Now);
		bool flag = stale;
		stale = false;
		string artNow = state.Art?.Key ?? "";
		string artWas = laidArt;
		bool flag2 = coverFade && !flag && artNow != artWas;
		coverFade = false;
		laidArt = artNow;
		double num = ((state.Style == DesktopStyle.Aura) ? DesktopLayout.AuraDrawScale(state.LyricsShown, state.LyricsResting) : 1.0);
		bool flag3 = num != laidDensity;
		laidDensity = num;
		List<ScenePiece> list = ScenePieces.For(state, paint, (string key) => Strings.Get(key));
		HashSet<string> seen = new HashSet<string>();
		Visual visual = null;
		foreach (ScenePiece item4 in list)
		{
			seen.Add(item4.Name);
			PiecePose piecePose = ScenePieces.Snapped(item4, ScenePieces.Below(item4, ScenePieces.Pose(item4, state), state, (host != null) ? HostTop : clockTop, (host != null) ? 0.0 : clockBottom), monitor.Scale);
			bool flag4 = item4.Name == "lyrics" && state.Style == DesktopStyle.Aura;
			string text = (flag4 ? $"aura-lyrics|{item4.Width:F2}|{item4.Height:F2}" : item4.Key);
			bool entering = false;
			if (!visuals.TryGetValue(item4.Name, out (SpriteVisual, string, PiecePose) value) || value.Item2 != text)
			{
				SpriteVisual spriteVisual = value.Item1 ?? c.CreateSpriteVisual();
				try
				{
					if (flag4)
					{
						NewColumn(spriteVisual, item4);
					}
					else if (flag2 && value.Item1 != null && FromCover(value.Item2, item4.Key))
					{
						DrawFading(spriteVisual, item4, DesktopLayout.CoverFade);
					}
					else
					{
						bool flag5 = flag3 && value.Item1 != null;
						if (flag5)
						{
							string name = item4.Name;
							bool flag6 = ((name == "cover" || name == "caption") ? true : false);
							flag5 = flag6;
						}
						if (flag5)
						{
							DrawFading(spriteVisual, item4, DesktopLayout.SharpenFade);
						}
						else
						{
							Draw(spriteVisual, item4);
						}
					}
					drawFailing = false;
				}
				catch (Exception e)
				{
					if (!drawFailing)
					{
						Log.Error("desktop scene: drawing " + item4.Name, e);
					}
					drawFailing = true;
				}
				if (value.Item1 == null)
				{
					if (visual == null)
					{
						styleLayer.Children.InsertAtBottom(spriteVisual);
					}
					else
					{
						styleLayer.Children.InsertAbove(spriteVisual, visual);
					}
					Set(spriteVisual, piecePose);
					if (item4.Spins)
					{
						Spin(spriteVisual);
						spinners.Add(spriteVisual);
					}
					if (item4.Drift >= 0)
					{
						DriftNow(spriteVisual, item4.Drift);
					}
					if (item4.Name == "lyrics" && spring.HasValue)
					{
						LyricsIn(spriteVisual, piecePose, spring.Value);
						entering = true;
					}
				}
				visuals[item4.Name] = (spriteVisual, text, (value.Item1 == null) ? piecePose : value.Item3);
				value = visuals[item4.Name];
			}
			if (!value.Item3.Equals(piecePose))
			{
				Spring? spring2 = ((!playChanged) ? spring : (PlaySpring(item4.Name) ?? spring));
				string name = item4.Name;
				if ((name == "arm" || name == "arm-shadow") ? true : false)
				{
					Arm(value.Item1, value.Item3, piecePose, spring2);
				}
				else if (item4.Drift < 0)
				{
					Visual item = value.Item1;
					PiecePose item2 = value.Item3;
					PiecePose to = piecePose;
					Spring? spring3 = spring2;
					name = item4.Name;
					bool flag5 = lyricsGoing;
					if (flag5)
					{
						string name2 = item4.Name;
						bool flag6 = ((name2 == "cover" || name2 == "caption") ? true : false);
						flag5 = flag6;
					}
					Move(item, item2, to, spring3, name, flag5 ? AuraLyricsMotion.CoverAfterOut : default(TimeSpan));
				}
				visuals[item4.Name] = (value.Item1, value.Item2, piecePose);
			}
			else
			{
				string name = item4.Name;
				bool flag5 = ((name == "arm" || name == "arm-shadow") ? true : false);
				if (flag5 && spring.HasValue)
				{
					Arm(value.Item1, piecePose, piecePose, null);
				}
			}
			if (item4.Name == "caption")
			{
				Fill(value.Item1, item4);
			}
			if (flag4)
			{
				try
				{
					auraLyrics?.Show(state.Lyrics, state.Lyrics.Current(state.Position, state.Track?.Duration ?? 0.0, LeadNow()), spring.HasValue, entering);
					lyricsFailing = false;
				}
				catch (Exception e2)
				{
					if (!lyricsFailing)
					{
						Log.Error("desktop scene: the aura's lyrics", e2);
					}
					lyricsFailing = true;
				}
			}
			(visual, _, _) = value;
		}
		foreach (string item5 in visuals.Keys.Where((string k) => !seen.Contains(k)).ToList())
		{
			(SpriteVisual, string, PiecePose) tuple2 = visuals[item5];
			SpriteVisual v = tuple2.Item1;
			PiecePose item3 = tuple2.Item3;
			TimeSpan timeSpan = TimeSpan.FromSeconds(0.35);
			if (item5 == "lyrics" && spring.HasValue)
			{
				timeSpan = LyricsOut(v, item3, spring.Value);
			}
			else
			{
				Fade(v, 0.0, timeSpan);
			}
			AuraLyricsColumn col = ((item5 == "lyrics") ? TakeColumn() : null);
			Timer(timeSpan + TimeSpan.FromSeconds(0.05), delegate
			{
				col?.Dispose();
				styleLayer?.Children.Remove(v);
				Release(v);
			}).Start();
			fading.Remove(v);
			fills.Remove(v);
			visuals.Remove(item5);
		}
		Spinning();
		PlanNextLine();
		bool FromCover(string oldKey, string newKey)
		{
			if (artWas.Length <= 0 || !oldKey.Contains(artWas, StringComparison.Ordinal))
			{
				if (artNow.Length > 0)
				{
					return newKey.Contains(artNow, StringComparison.Ordinal);
				}
				return false;
			}
			return true;
		}
	}

	private static Spring? PlaySpring(string piece)
	{
		switch (piece)
		{
		case "arm":
		case "arm-shadow":
			return DesktopLayout.ArmLift;
		case "disc":
		case "disc-label":
		case "disc-dot":
			return DesktopLayout.RecordSlide;
		case "cover":
			return DesktopLayout.CoverPause;
		default:
			return null;
		}
	}

	private void LyricsIn(Visual v, PiecePose pose, Spring spring)
	{
		PiecePose piecePose = pose with
		{
			Position = pose.Position + new Vector2((float)(60.0 * state.K), 0f),
			Opacity = 0.0
		};
		Set(v, piecePose);
		Move(v, piecePose, pose with
		{
			Opacity = 0.0
		}, spring, "lyrics", AuraLyricsMotion.InDelay);
		FadeFrom(v, 0f, (float)pose.Opacity, AuraLyricsMotion.InFade, c.CreateCubicBezierEasingFunction(new Vector2(0f, 0f), new Vector2(0.58f, 1f)), AuraLyricsMotion.InDelay);
	}

	private TimeSpan LyricsOut(Visual v, PiecePose pose, Spring spring)
	{
		PiecePose to = pose with
		{
			Position = pose.Position + new Vector2((float)(60.0 * state.K), 0f)
		};
		Move(v, pose, to, spring, "lyrics");
		FadeFrom(v, null, 0f, AuraLyricsMotion.OutFade, c.CreateCubicBezierEasingFunction(new Vector2(0.42f, 0f), new Vector2(1f, 1f)), TimeSpan.Zero);
		return AuraLyricsMotion.OutFade;
	}

	private void NewColumn(SpriteVisual v, ScenePiece piece)
	{
		TakeColumn()?.Dispose();
		SceneRect sceneRect = DesktopLayout.AuraLyrics(state.Width, state.Height);
		auraLyrics = new AuraLyricsColumn(c, queue, paint, Picture, (string key) => Strings.Get(key), v, state.K, sceneRect.Width, sceneRect.Height, (piece.Width - sceneRect.Width) / 2.0, monitor.Scale);
	}

	private AuraLyricsColumn? TakeColumn()
	{
		AuraLyricsColumn? result = auraLyrics;
		auraLyrics = null;
		return result;
	}

	// The sync lead for the track on screen: its own remembered trim when it has
	// one, else the global slider value (see LyricsOffset).
	private double LeadNow()
	{
		return (settingsNow != null) ? LyricsOffset.For(settingsNow, state.Track?.Title, state.Track?.Artist) : 0.15;
	}

	private void PlanNextLine()
	{
		nextLine.Stop();
		SceneLyrics lyrics = state.Lyrics;
		if (shown && !underLock && state.Style == DesktopStyle.Aura && state.LyricsShown && state.Playing && lyrics.Status == SceneLyricsStatus.Synced)
		{
			double num = positionAt(DateTimeOffset.Now);
			double lead = LeadNow();
			int num2 = lyrics.Current(num, state.Track?.Duration ?? 0.0, lead);
			if (num2 + 1 < lyrics.Lines.Count)
			{
				double num3 = lyrics.Lines[num2 + 1].Time - lead - num;
				nextLine.Interval = TimeSpan.FromSeconds(Math.Clamp(num3 + 0.01, 0.02, 3600.0));
				nextLine.Start();
			}
		}
	}

	private void Draw(SpriteVisual v, ScenePiece piece)
	{
		EndFade(v);
		CompositionSurfaceBrush brush = Picture(piece);
		CompositionBrush brush2 = v.Brush;
		v.Brush = brush;
		Release(brush2);
		Place(v, piece);
		v.CenterPoint = Vector3.Zero;
	}

	private void Place(SpriteVisual v, ScenePiece piece)
	{
		double scale = Density(piece);
		Vector2 vector = (v.Size = (piece.MaxPixels.HasValue ? new Vector2((float)piece.Width, (float)piece.Height) : new Vector2((float)PixelGrid.SpriteDips(piece.Width, scale), (float)PixelGrid.SpriteDips(piece.Height, scale))));
		v.AnchorPoint = new Vector2(piece.Anchor.X / vector.X, piece.Anchor.Y / vector.Y);
	}

	private void DrawFading(SpriteVisual v, ScenePiece piece, TimeSpan duration)
	{
		if (v.Brush == null || Math.Abs((double)v.Size.X - piece.Width) * monitor.Scale > 1.5 || Math.Abs((double)v.Size.Y - piece.Height) * monitor.Scale > 1.5)
		{
			Draw(v, piece);
			return;
		}
		CompositionSurfaceBrush compositionSurfaceBrush = Picture(piece);
		EndFade(v);
		Place(v, piece);
		CompositionScopedBatch compositionScopedBatch = c.CreateScopedBatch(CompositionBatchTypes.Animation);
		ScalarKeyFrameAnimation scalarKeyFrameAnimation = c.CreateScalarKeyFrameAnimation();
		scalarKeyFrameAnimation.InsertKeyFrame(0f, 0f);
		scalarKeyFrameAnimation.InsertKeyFrame(1f, 1f, c.CreateCubicBezierEasingFunction(new Vector2(0.42f, 0f), new Vector2(0.58f, 1f)));
		scalarKeyFrameAnimation.Duration = duration;
		CompositionEffectFactory compositionEffectFactory = CrossFadeEffect.Factory(c);
		Fading f;
		if ((object)compositionEffectFactory != null && v.Brush is CompositionSurfaceBrush compositionSurfaceBrush2)
		{
			CompositionEffectBrush compositionEffectBrush = compositionEffectFactory.CreateBrush();
			compositionEffectBrush.SetSourceParameter("a", compositionSurfaceBrush2);
			compositionEffectBrush.SetSourceParameter("b", compositionSurfaceBrush);
			compositionEffectBrush.Properties.InsertScalar("Fade.Weight", 0f);
			v.Brush = compositionEffectBrush;
			compositionEffectBrush.StartAnimation("Fade.Weight", scalarKeyFrameAnimation);
			f = new Fading
			{
				Picture = compositionSurfaceBrush,
				Blend = compositionEffectBrush,
				Old = compositionSurfaceBrush2
			};
		}
		else
		{
			SpriteVisual spriteVisual = c.CreateSpriteVisual();
			spriteVisual.RelativeSizeAdjustment = Vector2.One;
			spriteVisual.Brush = compositionSurfaceBrush;
			spriteVisual.Opacity = 0f;
			v.Children.InsertAtBottom(spriteVisual);
			spriteVisual.StartAnimation("Opacity", scalarKeyFrameAnimation);
			f = new Fading
			{
				Picture = compositionSurfaceBrush,
				Top = spriteVisual
			};
		}
		fading[v] = f;
		compositionScopedBatch.End();
		compositionScopedBatch.Completed += delegate
		{
			Safely("cover fade", delegate
			{
				if (fading.TryGetValue(v, out Fading value) && value == f)
				{
					EndFade(v);
				}
			});
		};
	}

	private void EndFade(SpriteVisual v)
	{
		if (fading.Remove(v, out Fading value))
		{
			CompositionBrush? o = value.Old ?? v.Brush;
			v.Brush = value.Picture;
			if (value.Top != null)
			{
				value.Top.Brush = null;
				value.Top.StopAnimation("Opacity");
				v.Children.Remove(value.Top);
				value.Top.Dispose();
			}
			if (value.Blend != null)
			{
				value.Blend.StopAnimation("Fade.Weight");
				value.Blend.Dispose();
			}
			Release(o);
		}
	}

	private double Density(ScenePiece piece)
	{
		double num = monitor.Scale * piece.Density;
		double? maxPixels = piece.MaxPixels;
		if (maxPixels.HasValue)
		{
			double valueOrDefault = maxPixels.GetValueOrDefault();
			num = Math.Min(num, valueOrDefault / Math.Max(piece.Width, piece.Height));
		}
		return num;
	}

	private CompositionSurfaceBrush Picture(ScenePiece piece)
	{
		double scale = Density(piece);
		Vector2 pixels = new Vector2(PixelGrid.SurfacePixels(piece.Width, scale), PixelGrid.SurfacePixels(piece.Height, scale));
		CompositionDrawingSurface surface = g.Surface(pixels, delegate(ID2D1DeviceContext ctx)
		{
			Vector2 position = ctx.Transform.Translation / (float)scale;
			ctx.Dpi = new Vortice.Mathematics.Size((float)(96.0 * scale), (float)(96.0 * scale));
			ctx.Transform = Matrix3x2.CreateTranslation(position);
			TextAntialiasMode textAntialiasMode = ctx.TextAntialiasMode;
			ctx.TextAntialiasMode = TextAntialiasMode.Grayscale;
			try
			{
				piece.Paint(ctx);
			}
			finally
			{
				ctx.TextAntialiasMode = textAntialiasMode;
			}
		}, "DesktopSceneController");
		CompositionSurfaceBrush compositionSurfaceBrush = c.CreateSurfaceBrush(surface);
		compositionSurfaceBrush.Stretch = CompositionStretch.Fill;
		return compositionSurfaceBrush;
	}

	internal static void Release(CompositionObject? o)
	{
		try
		{
			if (!(o is CompositionSurfaceBrush compositionSurfaceBrush))
			{
				if (!(o is CompositionEffectBrush compositionEffectBrush))
				{
					if (!(o is SpriteVisual spriteVisual))
					{
						if (!(o is ContainerVisual containerVisual))
						{
							return;
						}
						foreach (Visual item in containerVisual.Children.ToList())
						{
							Release(item);
						}
						containerVisual.Dispose();
						return;
					}
					foreach (Visual item2 in spriteVisual.Children.ToList())
					{
						Release(item2);
					}
					Release(spriteVisual.Brush);
					spriteVisual.Dispose();
				}
				else
				{
					Release(compositionEffectBrush.GetSourceParameter("a"));
					Release(compositionEffectBrush.GetSourceParameter("b"));
					compositionEffectBrush.Dispose();
				}
			}
			else
			{
				(compositionSurfaceBrush.Surface as IDisposable)?.Dispose();
				compositionSurfaceBrush.Dispose();
			}
		}
		catch (Exception ex)
		{
			Log.Warn("desktop scene: letting a picture go: " + ex.Message);
		}
	}

	private static void Set(Visual v, PiecePose p)
	{
		v.Offset = new Vector3(p.Position, 0f);
		v.RotationAngleInDegrees = (float)p.Rotation;
		v.Scale = new Vector3((float)p.Scale, (float)p.Scale, 1f);
		v.Opacity = (float)p.Opacity;
	}

	private void Move(Visual v, PiecePose from, PiecePose to, Spring? spring, string name, TimeSpan delay = default(TimeSpan))
	{
		bool flag = spinners.Contains(v);
		if (spring.HasValue)
		{
			Spring valueOrDefault = spring.GetValueOrDefault();
			double num = Math.Min(valueOrDefault.SettleTime(1.0, 0.0), 3.0);
			LinearEasingFunction easingFunction = c.CreateLinearEasingFunction();
			Vector3KeyFrameAnimation vector3KeyFrameAnimation = c.CreateVector3KeyFrameAnimation();
			ScalarKeyFrameAnimation scalarKeyFrameAnimation = c.CreateScalarKeyFrameAnimation();
			Vector3KeyFrameAnimation vector3KeyFrameAnimation2 = c.CreateVector3KeyFrameAnimation();
			for (int i = 0; i <= 60; i++)
			{
				float num2 = (float)(1.0 + valueOrDefault.At(num * (double)i / 60.0, -1.0, 0.0).Offset);
				float normalizedProgressKey = (float)i / 60f;
				vector3KeyFrameAnimation.InsertKeyFrame(normalizedProgressKey, new Vector3(Vector2.Lerp(from.Position, to.Position, num2), 0f), easingFunction);
				scalarKeyFrameAnimation.InsertKeyFrame(normalizedProgressKey, (float)(from.Rotation + (to.Rotation - from.Rotation) * (double)num2), easingFunction);
				float num3 = (float)(from.Scale + (to.Scale - from.Scale) * (double)num2);
				vector3KeyFrameAnimation2.InsertKeyFrame(normalizedProgressKey, new Vector3(num3, num3, 1f), easingFunction);
			}
			KeyFrameAnimation[] array = new KeyFrameAnimation[3] { vector3KeyFrameAnimation, scalarKeyFrameAnimation, vector3KeyFrameAnimation2 };
			foreach (KeyFrameAnimation obj in array)
			{
				obj.Duration = TimeSpan.FromSeconds(num);
				obj.DelayTime = delay;
				obj.DelayBehavior = AnimationDelayBehavior.SetInitialValueBeforeDelay;
			}
			v.StartAnimation("Offset", vector3KeyFrameAnimation);
			if (from.Rotation != to.Rotation && !flag)
			{
				v.StartAnimation("RotationAngleInDegrees", scalarKeyFrameAnimation);
			}
			v.StartAnimation("Scale", vector3KeyFrameAnimation2);
			if (from.Opacity != to.Opacity)
			{
				Fade(v, to.Opacity, (name == "caption") ? DesktopLayout.CaptionFade : TimeSpan.FromSeconds(0.3));
			}
			v.Offset = new Vector3(to.Position, 0f);
			v.Scale = new Vector3((float)to.Scale, (float)to.Scale, 1f);
			if (!flag)
			{
				v.RotationAngleInDegrees = (float)to.Rotation;
			}
		}
		else if (!flag)
		{
			Set(v, to);
		}
		else
		{
			v.Offset = new Vector3(to.Position, 0f);
			v.Scale = new Vector3((float)to.Scale, (float)to.Scale, 1f);
			v.Opacity = (float)to.Opacity;
		}
	}

	private void Arm(Visual v, PiecePose from, PiecePose to, Spring? spring)
	{
		v.Offset = new Vector3(to.Position, 0f);
		int num;
		if (state.Playing && state.Settled)
		{
			Track track = state.Track;
			if ((object)track != null && track.Duration > 0.0)
			{
				num = ((!underLock) ? 1 : 0);
				goto IL_0060;
			}
		}
		num = 0;
		goto IL_0060;
		IL_0060:
		bool flag = (byte)num != 0;
		double num2 = ((!spring.HasValue) ? 0.0 : Math.Min(spring.GetValueOrDefault().SettleTime(1.0, 0.0), 3.0));
		if (flag && num2 == 0.0 && creepingArms.Contains(v))
		{
			return;
		}
		if (flag)
		{
			creepingArms.Add(v);
		}
		else
		{
			creepingArms.Remove(v);
		}
		if (!flag && num2 == 0.0)
		{
			v.StopAnimation("RotationAngleInDegrees");
			v.RotationAngleInDegrees = (float)to.Rotation;
			return;
		}
		double num3 = (flag ? Math.Max(0.0, state.Track.Duration - state.Position) : 0.0);
		double num4 = (flag ? DesktopLayout.TonearmAngle(armDown: true, hasTrack: true, 1.0) : to.Rotation);
		double num5 = num2 + num3;
		if (num5 <= 0.0)
		{
			v.RotationAngleInDegrees = (float)to.Rotation;
			return;
		}
		ScalarKeyFrameAnimation scalarKeyFrameAnimation = c.CreateScalarKeyFrameAnimation();
		LinearEasingFunction easingFunction = c.CreateLinearEasingFunction();
		scalarKeyFrameAnimation.InsertKeyFrame(0f, (float)((num2 > 0.0) ? from.Rotation : to.Rotation), easingFunction);
		if (num2 > 0.0)
		{
			for (int i = 1; i <= 40; i++)
			{
				double num6 = num2 * (double)i / 40.0;
				double num7 = 1.0 + spring.Value.At(num6, -1.0, 0.0).Offset;
				scalarKeyFrameAnimation.InsertKeyFrame((float)(num6 / num5), (float)(from.Rotation + (to.Rotation - from.Rotation) * num7), easingFunction);
			}
		}
		if (num3 > 0.0)
		{
			scalarKeyFrameAnimation.InsertKeyFrame(1f, (float)num4, easingFunction);
		}
		scalarKeyFrameAnimation.Duration = TimeSpan.FromSeconds(Math.Max(num5, 0.01));
		v.StartAnimation("RotationAngleInDegrees", scalarKeyFrameAnimation);
	}

	private void Fill(SpriteVisual v, ScenePiece piece)
	{
		SceneRect? fill = piece.Fill;
		if (fill.HasValue)
		{
			SceneRect valueOrDefault = fill.GetValueOrDefault();
			if (!fills.TryGetValue(v, out FillLine value))
			{
				CompositionRoundedRectangleGeometry compositionRoundedRectangleGeometry = c.CreateRoundedRectangleGeometry();
				CompositionSpriteShape compositionSpriteShape = c.CreateSpriteShape(compositionRoundedRectangleGeometry);
				compositionSpriteShape.FillBrush = c.CreateColorBrush(Windows.UI.Color.FromArgb((byte)Math.Round(216.75), byte.MaxValue, byte.MaxValue, byte.MaxValue));
				ShapeVisual shapeVisual = c.CreateShapeVisual();
				shapeVisual.Shapes.Add(compositionSpriteShape);
				SpriteVisual spriteVisual = c.CreateSpriteVisual();
				spriteVisual.Brush = c.CreateColorBrush(Windows.UI.Color.FromArgb(0, 0, 0, 0));
				DropShadow dropShadow = c.CreateDropShadow();
				dropShadow.Color = Windows.UI.Color.FromArgb(byte.MaxValue, 0, 0, 0);
				dropShadow.Opacity = 0.2125f;
				dropShadow.Offset = Vector3.Zero;
				spriteVisual.Shadow = dropShadow;
				ExpressionAnimation expressionAnimation = c.CreateExpressionAnimation("bar.Size");
				expressionAnimation.SetReferenceParameter("bar", compositionRoundedRectangleGeometry);
				spriteVisual.StartAnimation("Size", expressionAnimation);
				v.Children.InsertAtTop(spriteVisual);
				v.Children.InsertAtTop(shapeVisual);
				Dictionary<SpriteVisual, FillLine> dictionary = fills;
				FillLine obj = new FillLine
				{
					Caster = spriteVisual,
					Shape = shapeVisual,
					Bar = compositionRoundedRectangleGeometry,
					Line = default(SceneRect),
					Plan = new ProgressFill(-1.0, 0.0, Running: false)
				};
				value = obj;
				dictionary[v] = obj;
			}
			if (value.Line != valueOrDefault)
			{
				value.Line = valueOrDefault;
				SpriteVisual caster = value.Caster;
				Vector3 offset = (value.Shape.Offset = new Vector3((float)valueOrDefault.X, (float)valueOrDefault.Y, 0f));
				caster.Offset = offset;
				value.Shape.Size = new Vector2((float)valueOrDefault.Width, (float)valueOrDefault.Height);
				if (value.Caster.Shadow is DropShadow dropShadow2)
				{
					dropShadow2.BlurRadius = (float)(10.0 * valueOrDefault.Height / 3.0);
				}
				value.Bar.CornerRadius = new Vector2((float)(valueOrDefault.Height / 2.0), (float)(valueOrDefault.Height / 2.0));
				value.Plan = new ProgressFill(-1.0, 0.0, Running: false);
			}
			ProgressFill progressFill = ProgressFill.Plan(positionAt(DateTimeOffset.Now), state.Track?.Duration, state.Playing && !underLock);
			double totalSeconds = Stopwatch.GetElapsedTime(value.Started).TotalSeconds;
			if (!value.Plan.Continues(progressFill, totalSeconds, valueOrDefault.Width) || !(totalSeconds < 0.9))
			{
				value.Plan = progressFill;
				value.Started = Stopwatch.GetTimestamp();
				Vector2 vector2 = new Vector2((float)(valueOrDefault.Width * progressFill.From), (float)valueOrDefault.Height);
				if (!progressFill.Running)
				{
					value.Bar.StopAnimation("Size");
					value.Bar.Size = vector2;
					return;
				}
				Vector2KeyFrameAnimation vector2KeyFrameAnimation = c.CreateVector2KeyFrameAnimation();
				LinearEasingFunction easingFunction = c.CreateLinearEasingFunction();
				vector2KeyFrameAnimation.InsertKeyFrame(0f, vector2, easingFunction);
				vector2KeyFrameAnimation.InsertKeyFrame(1f, new Vector2((float)valueOrDefault.Width, (float)valueOrDefault.Height), easingFunction);
				vector2KeyFrameAnimation.Duration = TimeSpan.FromSeconds(Math.Max(progressFill.Seconds, 0.01));
				value.Bar.Size = vector2;
				value.Bar.StartAnimation("Size", vector2KeyFrameAnimation);
			}
		}
		else
		{
			if (!fills.Remove(v, out FillLine value2))
			{
				return;
			}
			Visual[] array = new Visual[2] { value2.Caster, value2.Shape };
			foreach (Visual visual in array)
			{
				try
				{
					v.Children.Remove(visual);
				}
				catch (Exception ex) when (((ex is ObjectDisposedException || ex is ArgumentException) ? 1 : 0) != 0)
				{
				}
				Release(visual);
			}
		}
	}

	private void StopFills()
	{
		foreach (FillLine value in fills.Values)
		{
			value.Bar.StopAnimation("Size");
			value.Plan = new ProgressFill(-1.0, 0.0, Running: false);
		}
	}

	private void FadeFrom(Visual v, float? from, float to, TimeSpan duration, CompositionEasingFunction ease, TimeSpan delay)
	{
		ScalarKeyFrameAnimation scalarKeyFrameAnimation = c.CreateScalarKeyFrameAnimation();
		if (from.HasValue)
		{
			float valueOrDefault = from.GetValueOrDefault();
			scalarKeyFrameAnimation.InsertKeyFrame(0f, valueOrDefault);
		}
		scalarKeyFrameAnimation.InsertKeyFrame(1f, to, ease);
		scalarKeyFrameAnimation.Duration = duration;
		scalarKeyFrameAnimation.DelayTime = delay;
		scalarKeyFrameAnimation.DelayBehavior = AnimationDelayBehavior.SetInitialValueBeforeDelay;
		v.StartAnimation("Opacity", scalarKeyFrameAnimation);
		v.Opacity = to;
	}

	private void Fade(Visual v, double to, TimeSpan duration)
	{
		ScalarKeyFrameAnimation scalarKeyFrameAnimation = c.CreateScalarKeyFrameAnimation();
		scalarKeyFrameAnimation.InsertKeyFrame(1f, (float)to, c.CreateCubicBezierEasingFunction(new Vector2(0.42f, 0f), new Vector2(0.58f, 1f)));
		scalarKeyFrameAnimation.Duration = duration;
		v.StartAnimation("Opacity", scalarKeyFrameAnimation);
		v.Opacity = (float)to;
	}

	private void Spin(Visual v)
	{
		v.StopAnimation("RotationAngleInDegrees");
		v.RotationAngleInDegrees = (float)(spinSeconds * (360.0 / 1.8) % 360.0);
	}

	private void SpinStep()
	{
		if (spinners.Count == 0)
		{
			spin.Stop();
			spinMark = 0;
			return;
		}
		long now = Stopwatch.GetTimestamp();
		double dt = ((spinMark == 0) ? (1.0 / 30.0) : ((double)(now - spinMark) / (double)Stopwatch.Frequency));
		spinMark = now;
		spinSeconds += Math.Clamp(dt, 0.0, 0.25);
		float angle = (float)(spinSeconds * (360.0 / 1.8) % 360.0);
		foreach (Visual spinner in spinners)
		{
			spinner.RotationAngleInDegrees = angle;
		}
	}

	private void DriftNow(Visual v, int i)
	{
		v.Offset = new Vector3(ScenePieces.Orbit(i, driftSeconds, state.Width, state.Height), 0f);
		v.RotationAngleInDegrees = (float)ScenePieces.DriftAngle(i, driftSeconds);
	}

	// The aura's layers drift at their own pace rather than off the compositor's clock: full-screen copies
	// at 60 a second leave the desktop compositor no room for the cursor, and these move slowly enough
	// that 30 a second looks the same.
	private void DriftStep()
	{
		long now = Stopwatch.GetTimestamp();
		double dt = ((driftMark == 0) ? (1.0 / 30.0) : ((double)(now - driftMark) / (double)Stopwatch.Frequency));
		driftMark = now;
		driftSeconds += Math.Clamp(dt, 0.0, 0.25);
		for (int i = 0; i < ScenePieces.Drifts.Length; i++)
		{
			if (visuals.TryGetValue($"aura-{i}", out var value))
			{
				DriftNow(value.Visual, i);
			}
		}
	}

	private void Spinning()
	{
		bool flag = state.Playing && shown && !underLock;
		if (flag && spinners.Count > 0 && !spin.IsRunning)
		{
			spinMark = 0;
			spin.Start();
		}
		else if ((!flag || spinners.Count == 0) && spin.IsRunning)
		{
			spin.Stop();
			spinMark = 0;
		}
		bool flag2 = visuals.ContainsKey("aura-0");
		if (flag && flag2 && !drift.IsRunning)
		{
			driftMark = 0;
			drift.Start();
		}
		else if ((!flag || !flag2) && drift.IsRunning)
		{
			drift.Stop();
			driftMark = 0;
		}
	}

	private void Ticking()
	{
		bool flag = shown && state.Playing && words == null && state.Style != DesktopStyle.Live && !underLock;
		if (flag && !tick.IsRunning)
		{
			tick.Start();
		}
		else if (!flag && tick.IsRunning)
		{
			tick.Stop();
		}
	}

	private void Refresh()
	{
		excludedNow = ForegroundExcluded();
		words?.SetShown(Seen);
		Layout(null);
	}

	private bool ForegroundExcluded()
	{
		string[] excluded = settingsNow?.ExcludedApps ?? Array.Empty<string>();
		if (excluded.Length == 0)
		{
			return false;
		}
		try
		{
			nint hwnd = Native.GetForegroundWindow();
			if (hwnd == 0)
			{
				return false;
			}
			Native.GetWindowThreadProcessId(hwnd, out int pid);
			if (pid == 0 || pid == Environment.ProcessId)
			{
				return false;
			}
			using System.Diagnostics.Process proc = System.Diagnostics.Process.GetProcessById((int)pid);
			string name = proc.ProcessName;
			foreach (string app in excluded)
			{
				if (string.Equals(app, name, StringComparison.OrdinalIgnoreCase))
				{
					return true;
				}
			}
		}
		catch (Exception)
		{
		}
		return false;
	}

	private void ToggleLyrics()
	{
		lyricsGoing = !state.LyricsShown;
		state.LyricsResting = false;
		lyricsRest.Stop();
		if (state.LyricsShown)
		{
			lyricsRest.Start();
		}
		try
		{
			Layout(DesktopLayout.LyricsToggle);
		}
		finally
		{
			lyricsGoing = false;
		}
	}

	private void PlaceCatcher()
	{
		if (!shown || state.Style != DesktopStyle.Aura || monitor == null || window == null)
		{
			catcher?.Park();
			if (state.CoverHovered)
			{
				state.CoverHovered = false;
				Layout(DesktopLayout.Hover);
			}
			return;
		}
		if (catcher == null)
		{
			catcher = new CoverCatcher();
			catcher.Clicked = delegate
			{
				state.LyricsShown = !state.LyricsShown;
				rememberLyrics(state.LyricsShown);
				ToggleLyrics();
				PlaceCatcher();
			};
			catcher.Hover = delegate(bool inside)
			{
				state.CoverHovered = inside;
				Layout(DesktopLayout.Hover);
			};
		}
		MonitorInfo monitorInfo = monitor;
		SceneRect sceneRect = DesktopLayout.AuraCover(state.Width, state.Height, state.LyricsShown);
		var (vector, num) = ScenePieces.Room(state.Width, state.Height, clockTop, clockBottom);
		if (num < 1.0)
		{
			double num2 = vector.X;
			double num3 = vector.Y;
			sceneRect = new SceneRect(num2 + (sceneRect.X - num2) * num, num3 + (sceneRect.Y - num3) * num, sceneRect.Width * num, sceneRect.Height * num);
		}
		Native.RECT rect = new Native.RECT
		{
			Left = monitorInfo.Bounds.Left + (int)(sceneRect.X * monitorInfo.Scale),
			Top = monitorInfo.Bounds.Top + (int)(sceneRect.Y * monitorInfo.Scale),
			Right = monitorInfo.Bounds.Left + (int)((sceneRect.X + sceneRect.Width) * monitorInfo.Scale),
			Bottom = monitorInfo.Bounds.Top + (int)((sceneRect.Y + sceneRect.Height) * monitorInfo.Scale)
		};
		DesktopWindows desktopWindows = DesktopLayerHost.Look();
		nint iconsHolder = layer switch
		{
			DesktopLayer.Classic => (nint)desktopWindows.IconsWorkerW, 
			DesktopLayer.Raised => (nint)desktopWindows.Progman, 
			_ => window.Handle, 
		};
		catcher.Place(rect, iconsHolder);
	}

	public void Dispose()
	{
		DispatcherQueueTimer[] array = new DispatcherQueueTimer[8] { tick, drift, spin, settle, hideDone, reattach, nextLine, lyricsRest };
		for (int i = 0; i < array.Length; i++)
		{
			array[i].Stop();
		}
		Detach();
		words?.Dispose();
		DropLive();
		Guest = null;
		covered.Dispose();
		catcher?.Dispose();
		target?.Dispose();
		window?.Dispose();
		if (host != null && root != null)
		{
			try
			{
				host.Children.Remove(root);
			}
			catch (ObjectDisposedException)
			{
			}
			Release(root);
			root = null;
			styleLayer = null;
			visuals.Clear();
			TakeColumn()?.Dispose();
			fading.Clear();
			fills.Clear();
			spinners.Clear();
			creepingArms.Clear();
		}
	}
}
